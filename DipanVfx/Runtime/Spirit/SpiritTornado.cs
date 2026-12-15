using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Dipan.Vfx
{
    /// <summary>
    /// 龍捲風型靈獸（2026-12-14 夜鴉風暴，DipanVfx；說明見 readme/DIPAN_VFX.md §4e〈龍捲風〉）。
    /// 放出來後在畫面裡亂游（游法與長條靈獸共用 <see cref="SpiritBeastMotion"/>；有追蹤就去追怪），時間到淡出自毀。
    /// 只管「游」跟「畫」，**不做傷害**——遊戲端讀 <see cref="BodyPoints"/>（貼地中心一點）／<see cref="HalfWidths"/>（HitRadius）。
    ///
    /// 組成（外觀全部來自 SpiritFxTable 一列，<c>Kind=Tornado</c>）：
    /// <list type="bullet">
    /// <item>底部揚塵：貼地的扁橢圓，噪聲繞著中心旋轉（<c>Custom/DipanTornado</c> _Mode=1）。</item>
    /// <item>漏斗：由下往上的一疊橫條，下細上粗、上段左右搖擺；同一個網格畫兩次——
    ///   背面（較暗、風帶反方向捲）在後、正面（較透）在前，中間夾著繞到後面的烏鴉（_Mode=0）。</item>
    /// <item>烏鴉：程序畫的側面剪影（4 格拍翅），沿漏斗螺旋往上盤升、到頂淡出再從底部冒出；
    ///   繞到後面變小變淡、排在正面漏斗之後，繞到前面蓋在漏斗上；永遠面向飛行方向。</item>
    /// <item>黑羽：從烏鴉身上沿切線甩出、邊轉邊落、淡掉。</item>
    /// </list>
    /// 排序（以 SortingOrder＝O 為準）：揚塵 O−3、背面漏斗 O−2、後面的烏鴉 O−1、正面漏斗 O、前面的烏鴉 O+1、黑羽 O+2。
    /// </summary>
    public sealed class SpiritTornado : MonoBehaviour, ISpiritBody
    {
        public const int MaxCrows = 48;
        const string TornadoShader = "Custom/DipanTornado";
        const int Slices = 28;          // 漏斗由下往上切幾段
        const float Squash = 0.32f;     // 繞圈壓扁（俯視斜角：橢圓高 ÷ 寬）

        static readonly int IdColor = Shader.PropertyToID("_Color");
        static readonly int IdColor2 = Shader.PropertyToID("_Color2");
        static readonly int IdAlpha = Shader.PropertyToID("_Alpha");
        static readonly int IdSpin = Shader.PropertyToID("_Spin");
        static readonly int IdRise = Shader.PropertyToID("_Rise");
        static readonly int IdSide = Shader.PropertyToID("_Side");
        static readonly int IdMode = Shader.PropertyToID("_Mode");
        static readonly int IdFade = Shader.PropertyToID("_Fade");
        static readonly int IdSeed = Shader.PropertyToID("_Seed");

        // ── 設定 ──
        int _fxId;
        float _scale = 1f;
        float _life = 10f;
        string _layer = "Default";
        float _seed;
        public readonly SpiritBeastMotion Motion = new SpiritBeastMotion();
        public Func<Rect> Bounds;
        public Func<Vector2, Vector2?> Target;

        public SpiritFxData Data => SpiritFxDatabase.Get(_fxId);
        public float Age { get; private set; }
        public bool IsActive => !_stopping;
        public float Scale => _scale;

        readonly List<Vector2> _pts = new List<Vector2>(1);
        readonly List<float> _half = new List<float>(1);
        public IReadOnlyList<Vector2> BodyPoints => _pts;
        public IReadOnlyList<float> HalfWidths => _half;

        SpiritBeastMotion ISpiritBody.Motion => Motion;
        float ISpiritBody.HeadHitScale => 1f;
        Func<Rect> ISpiritBody.Bounds { get => Bounds; set => Bounds = value; }
        Func<Vector2, Vector2?> ISpiritBody.Target { get => Target; set => Target = value; }

        bool _stopping;
        float _stopT;
        float _lean;            // 跟著移動方向往後倒一點（平滑）
        Vector2 _lastGround;

        // ── 繪製 ──
        MeshRenderer _funnelBack, _funnelFront, _dust;
        Mesh _funnelMesh, _dustMesh;
        MaterialPropertyBlock _mpb;
        // 漏斗每一段的中心 x 與半徑（世界座標；烏鴉沿著它繞）
        readonly float[] _cx = new float[Slices + 1];
        readonly float[] _r = new float[Slices + 1];
        float _baseY, _height;

        struct Crow
        {
            public SpriteRenderer Sr;
            public float Theta, H, SpinMul, Size, Flap, Climb;
        }
        Crow[] _crows = new Crow[0];

        struct Feather { public SpriteRenderer Sr; public Vector2 Pos, Vel; public float Age, Life, Rot, RotSpeed, Size; }
        readonly List<Feather> _feathers = new List<Feather>(32);
        readonly Stack<SpriteRenderer> _featherFree = new Stack<SpriteRenderer>();
        float _featherAcc;

        readonly List<Vector3> _v = new List<Vector3>(64);
        readonly List<Vector2> _uv = new List<Vector2>(64);
        readonly List<int> _tri = new List<int>(192);

        // ───────────────────────── 建立 ─────────────────────────

        public static SpiritTornado Spawn(int fxId, Vector2 pos, float headingRad, float scale, float speed, float life,
                                          float turnRate = 180f, string sortingLayer = "Default", Transform parent = null)
        {
            var d = SpiritFxDatabase.Get(fxId);
            if (d == null) return null;
            var go = new GameObject("SpiritTornado " + d.Name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.position = Vector3.zero;
            go.transform.rotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            var st = go.AddComponent<SpiritTornado>();
            st._fxId = fxId;
            st._scale = Mathf.Max(0.05f, scale);
            st._life = Mathf.Max(0.1f, life);
            st._layer = string.IsNullOrEmpty(sortingLayer) ? "Default" : sortingLayer;
            st._seed = Random.value * 100f;
            st.Motion.Speed = Mathf.Max(0.1f, speed);
            st.Motion.TurnRate = turnRate;
            st.Motion.Wander = d.Wander;
            st.Motion.EdgeMargin = d.EdgeMargin;
            st.Motion.Reset(pos, headingRad, 0f, st._seed);
            st._lastGround = pos;
            st._pts.Add(pos);
            st._half.Add(d.HitRadius * st._scale);
            st.Build(d);
            return st;
        }

        public void Stop()
        {
            if (_stopping) return;
            _stopping = true;
            _stopT = 0f;
        }

        public void Kill() { if (this != null) Destroy(gameObject); }

        void Build(SpiritFxData d)
        {
            _mpb = new MaterialPropertyBlock();
            _funnelMesh = NewMesh("Funnel");
            _dustMesh = NewMesh("Dust");
            _dust = NewMeshChild("Dust", _dustMesh, d.SortingOrder - 3);
            _funnelBack = NewMeshChild("FunnelBack", _funnelMesh, d.SortingOrder - 2);
            _funnelFront = NewMeshChild("FunnelFront", _funnelMesh, d.SortingOrder);
            BuildDustMesh();

            int n = Mathf.Clamp(d.CrowCount, 0, MaxCrows);
            _crows = new Crow[n];
            var frames = CrowFrames;
            for (int i = 0; i < n; i++)
            {
                var sr = NewSprite("Crow" + i, d.SortingOrder + 1);
                sr.sprite = frames[0];
                // 均勻散在整個高度上、角度錯開，免得一開始擠成一團
                _crows[i] = new Crow
                {
                    Sr = sr,
                    Theta = Random.value * Mathf.PI * 2f,
                    H = (i + Random.value * 0.8f) / Mathf.Max(1, n),
                    SpinMul = Random.Range(0.8f, 1.2f),
                    Size = Random.Range(0.8f, 1.15f),
                    Flap = Random.value * 4f,
                    Climb = Random.Range(0.75f, 1.3f),
                };
            }
        }

        static Mesh NewMesh(string name)
        {
            var m = new Mesh { name = "SpiritTornado " + name, hideFlags = HideFlags.DontSave };
            m.MarkDynamic();
            return m;
        }

        MeshRenderer NewMeshChild(string name, Mesh mesh, int order)
        {
            var go = new GameObject(name);
            go.layer = gameObject.layer;
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            var mat = VfxAssets.SharedMaterial(TornadoShader);
            if (mat != null) mr.sharedMaterial = mat;
            mr.sortingLayerName = _layer;
            mr.sortingOrder = order;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return mr;
        }

        SpriteRenderer NewSprite(string name, int order)
        {
            var go = new GameObject(name);
            go.layer = gameObject.layer;
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingLayerName = _layer;
            sr.sortingOrder = order;
            sr.enabled = false;
            return sr;
        }

        void OnDestroy()
        {
            if (_funnelMesh != null) Destroy(_funnelMesh);
            if (_dustMesh != null) Destroy(_dustMesh);
        }

        // ───────────────────────── 每幀 ─────────────────────────

        static Rect CameraRect()
        {
            var cam = Camera.main;
            if (cam == null || !cam.orthographic) return default;
            float h = cam.orthographicSize * 2f, w = h * cam.aspect;
            Vector3 c = cam.transform.position;
            return new Rect(c.x - w * 0.5f, c.y - h * 0.5f, w, h);
        }

        void Update()
        {
            var d = Data;
            if (d == null) { Destroy(gameObject); return; }
            float dt = Time.deltaTime;
            Age += dt;
            if (!_stopping && Age >= _life) Stop();
            if (_stopping)
            {
                _stopT += dt;
                if (_stopT >= d.FadeOut) { Destroy(gameObject); return; }
            }

            Motion.Wander = d.Wander;
            Motion.EdgeMargin = d.EdgeMargin * _scale;
            Rect b = Bounds != null ? Bounds() : CameraRect();
            // 漏斗往上長，畫面上緣多留一點，免得頂端被切太多。
            // ⚠ 2026-12-14 由 0.8 個漏斗高降到 0.25：原本加上 EdgeMargin，貼地中心（唯一的傷害判定點）到不了畫面上面將近一半，
            //   站在畫面上緣的怪永遠打不到（作者實測）。現在漏斗頂端可以超出畫面。
            Motion.TargetIgnoresEdge = true;   // 有追蹤目標就直接追過去，不被邊緣推回
            if (b.width > 0f && b.height > 0f)
            {
                float top = Mathf.Min(d.TornadoHeight * _scale * 0.25f, b.height * 0.5f);
                b = new Rect(b.xMin, b.yMin, b.width, Mathf.Max(0.5f, b.height - top));
            }
            Vector2? target = (!_stopping && Target != null) ? Target(Motion.Head) : null;
            Motion.Step(dt, b, target);

            Vector2 g = Motion.Head;
            float vx = dt > 0f ? (g.x - _lastGround.x) / dt : 0f;
            _lastGround = g;
            _lean = Mathf.Lerp(_lean, Mathf.Clamp(-vx * 0.08f, -0.35f, 0.35f), 1f - Mathf.Exp(-dt * 3f));
            _pts[0] = g;
            _half[0] = d.HitRadius * _scale;
        }

        void LateUpdate()
        {
            var d = Data;
            if (d == null) return;
            float dt = Time.deltaTime;
            float fade = Mathf.Clamp01(Age / d.FadeIn);
            if (_stopping) fade *= 1f - Mathf.Clamp01(_stopT / d.FadeOut);
            // 出現時從地上長高、消失時縮回去
            float grow = Mathf.SmoothStep(0.25f, 1f, fade);
            float t = Age + _seed;
            Vector2 g = Motion.Head;

            _baseY = g.y;
            _height = d.TornadoHeight * _scale * grow;
            float rb = d.TornadoBaseRadius * _scale, rt = d.TornadoTopRadius * _scale * Mathf.Lerp(0.6f, 1f, grow);
            float sway = d.TornadoSway * _scale;
            for (int k = 0; k <= Slices; k++)
            {
                float u = (float)k / Slices;
                float w = Mathf.Pow(u, d.TornadoCurve);
                float r = Mathf.Lerp(rb, rt, w) * (1f + 0.07f * Mathf.Sin(t * 5.3f + u * 9f));
                float off = sway * Mathf.Pow(u, 1.3f) * (Mathf.Sin(t * 1.7f + u * 2.4f) + 0.4f * Mathf.Sin(t * 3.1f + u * 5f))
                          + _lean * _height * u * u;
                _cx[k] = g.x + off;
                _r[k] = r;
            }
            BuildFunnelMesh();

            Dim(d, fade);
            TickCrows(d, dt, fade, t);
            TickFeathers(d, dt, fade);

            // 揚塵：貼地的扁橢圓（網格是單位圓，這裡縮放到位）
            if (_dust != null)
            {
                float dr = d.DustRadius * _scale * Mathf.Lerp(0.5f, 1f, grow);
                _dust.enabled = dr > 0.01f;
                _dust.transform.position = new Vector3(g.x, g.y, 0f);
                _dust.transform.localScale = new Vector3(dr, dr * Squash * 1.15f, 1f);
            }
        }

        void Dim(SpiritFxData d, float fade)
        {
            // 背面：暗、風帶反方向；正面：較透，看得到後面的烏鴉
            SetMat(_funnelBack, d, 0f, -1f, d.TornadoAlpha * 0.95f, fade, 0.65f);
            SetMat(_funnelFront, d, 0f, 1f, d.TornadoAlpha * 0.7f, fade, 1f);
            SetMat(_dust, d, 1f, 1f, d.TornadoAlpha, fade, 1f);
        }

        void SetMat(MeshRenderer mr, SpiritFxData d, float mode, float side, float alpha, float fade, float bright)
        {
            if (mr == null) return;
            mr.GetPropertyBlock(_mpb);
            Color c1 = d.TornadoColor * bright; c1.a = 1f;
            Color c2 = d.TornadoColor2 * bright; c2.a = 1f;
            if (mode > 0.5f) { c1 = d.DustColor; c2 = Color.Lerp(d.DustColor, d.TornadoColor2, 0.35f); }
            c1 *= d.Dim; c2 *= d.Dim; c1.a = c2.a = 1f;
            _mpb.SetColor(IdColor, c1);
            _mpb.SetColor(IdColor2, c2);
            _mpb.SetFloat(IdAlpha, alpha);
            _mpb.SetFloat(IdSpin, d.TornadoSpin);
            _mpb.SetFloat(IdRise, d.TornadoRise);
            _mpb.SetFloat(IdSide, side);
            _mpb.SetFloat(IdMode, mode);
            _mpb.SetFloat(IdFade, fade);
            _mpb.SetFloat(IdSeed, _seed);
            mr.SetPropertyBlock(_mpb);
        }

        void BuildFunnelMesh()
        {
            _v.Clear(); _uv.Clear(); _tri.Clear();
            for (int k = 0; k <= Slices; k++)
            {
                float u = (float)k / Slices;
                float y = _baseY + u * _height;
                _v.Add(new Vector3(_cx[k] - _r[k], y, 0f));
                _v.Add(new Vector3(_cx[k] + _r[k], y, 0f));
                _uv.Add(new Vector2(0f, u));
                _uv.Add(new Vector2(1f, u));
                if (k > 0)
                {
                    int a = (k - 1) * 2;
                    _tri.Add(a); _tri.Add(a + 2); _tri.Add(a + 1);
                    _tri.Add(a + 1); _tri.Add(a + 2); _tri.Add(a + 3);
                }
            }
            _funnelMesh.Clear();
            _funnelMesh.SetVertices(_v);
            _funnelMesh.SetUVs(0, _uv);
            _funnelMesh.SetTriangles(_tri, 0);
            _funnelMesh.RecalculateBounds();
        }

        void BuildDustMesh()
        {
            // 單位圓（半徑 1）的扇形網格；uv＝-1~1（shader 用極座標畫旋轉的塵）
            const int N = 32;
            _v.Clear(); _uv.Clear(); _tri.Clear();
            _v.Add(Vector3.zero); _uv.Add(Vector2.zero);
            for (int i = 0; i <= N; i++)
            {
                float a = i * Mathf.PI * 2f / N;
                Vector2 p = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                _v.Add(p); _uv.Add(p);
                if (i > 0) { _tri.Add(0); _tri.Add(i + 1); _tri.Add(i); }
            }
            _dustMesh.Clear();
            _dustMesh.SetVertices(_v);
            _dustMesh.SetUVs(0, _uv);
            _dustMesh.SetTriangles(_tri, 0);
            _dustMesh.RecalculateBounds();
        }

        /// <summary>高度比例 h（0＝地面、1＝頂端）處漏斗的中心 x 與半徑。</summary>
        void FunnelAt(float h, out float cx, out float r)
        {
            float f = Mathf.Clamp01(h) * Slices;
            int k = Mathf.Min(Slices - 1, Mathf.FloorToInt(f));
            float w = f - k;
            cx = Mathf.Lerp(_cx[k], _cx[k + 1], w);
            r = Mathf.Lerp(_r[k], _r[k + 1], w);
        }

        void TickCrows(SpiritFxData d, float dt, float fade, float t)
        {
            var frames = CrowFrames;
            int order = d.SortingOrder;
            for (int i = 0; i < _crows.Length; i++)
            {
                ref Crow c = ref _crows[i];
                if (c.Sr == null) continue;
                // 往上盤升：越下面轉越快（漏斗細、風急）
                c.H += d.CrowClimb * c.Climb * dt;
                if (c.H > 1f) { c.H -= 1f; c.Theta = Random.value * Mathf.PI * 2f; }
                float omega = d.CrowSpin * c.SpinMul * Mathf.Lerp(1.35f, 0.7f, c.H);
                c.Theta += omega * dt;
                c.Flap += d.CrowFlapRate * dt;

                FunnelAt(c.H, out float cx, out float r);
                float orbit = r * d.CrowOrbit + 0.12f * _scale;
                float sn = Mathf.Sin(c.Theta), cs = Mathf.Cos(c.Theta);
                Vector3 pos = new Vector3(cx + orbit * cs, _baseY + c.H * _height + orbit * Squash * sn, 0f);
                bool behind = sn > 0f;   // 往畫面上方＝遠處＝在漏斗後面

                // 飛行方向（畫面上）：繞圈切線＋上升
                float vx = -orbit * sn * omega;
                float vy = orbit * Squash * cs * omega + d.CrowClimb * c.Climb * _height;
                bool faceLeft = vx < 0f;
                float tilt = Mathf.Atan2(vy, Mathf.Max(0.01f, Mathf.Abs(vx))) * Mathf.Rad2Deg * 0.45f;
                tilt = Mathf.Clamp(tilt, -28f, 28f);

                float depth = 1f - 0.22f * sn;            // 後面小一點、前面大一點
                float edge = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 0.12f, c.H))
                           * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.86f, 1f, c.H)));
                float a = fade * edge * (behind ? 0.7f : 1f);

                c.Sr.enabled = a > 0.01f && _height > 0.05f;
                if (!c.Sr.enabled) continue;
                c.Sr.sprite = frames[((int)c.Flap) & 3];
                c.Sr.sortingOrder = behind ? order - 1 : order + 1;
                float w = d.CrowSize * _scale * c.Size * depth;
                var tr = c.Sr.transform;
                tr.position = pos;
                tr.localScale = new Vector3(faceLeft ? -w : w, w, 1f);
                tr.localRotation = Quaternion.Euler(0f, 0f, faceLeft ? -tilt : tilt);
                Color col = d.CrowColor * (behind ? 0.75f : 1f) * d.Dim;
                col.a = a;
                c.Sr.color = col;
            }
        }

        void TickFeathers(SpiritFxData d, float dt, float fade)
        {
            if (!_stopping && d.FeatherRate > 0f && _crows.Length > 0 && _height > 0.3f)
            {
                _featherAcc += d.FeatherRate * dt;
                while (_featherAcc >= 1f)
                {
                    _featherAcc -= 1f;
                    var c = _crows[Random.Range(0, _crows.Length)];
                    if (c.Sr == null || !c.Sr.enabled) continue;
                    FunnelAt(c.H, out _, out float r);
                    float sn = Mathf.Sin(c.Theta), cs = Mathf.Cos(c.Theta);
                    Vector2 tangent = new Vector2(-sn, cs * Squash).normalized;
                    Vector2 outward = new Vector2(cs, sn * Squash).normalized;
                    var sr = _featherFree.Count > 0 ? _featherFree.Pop() : NewSprite("Feather", d.SortingOrder + 2);
                    sr.sprite = FeatherSprite;
                    sr.enabled = true;
                    _feathers.Add(new Feather
                    {
                        Sr = sr,
                        Pos = c.Sr.transform.position,
                        Vel = (tangent * Random.Range(1.2f, 2.4f) + outward * Random.Range(0.6f, 1.4f)) * _scale * Mathf.Max(0.5f, d.CrowSpin / 3f),
                        Life = Random.Range(0.7f, 1.3f),
                        Rot = Random.Range(0f, 360f),
                        RotSpeed = Random.Range(-540f, 540f),
                        Size = d.CrowSize * _scale * Random.Range(0.28f, 0.42f),
                    });
                }
            }

            for (int i = _feathers.Count - 1; i >= 0; i--)
            {
                var f = _feathers[i];
                f.Age += dt;
                if (f.Age >= f.Life || f.Sr == null)
                {
                    if (f.Sr != null) { f.Sr.enabled = false; _featherFree.Push(f.Sr); }
                    _feathers.RemoveAt(i);
                    continue;
                }
                f.Vel *= Mathf.Exp(-dt * 1.6f);
                f.Vel.y -= 1.2f * _scale * dt;          // 慢慢飄落
                f.Pos += f.Vel * dt;
                f.Rot += f.RotSpeed * dt;
                float k = f.Age / f.Life;
                Color col = d.CrowColor * d.Dim;
                col.a = fade * (1f - k * k);
                f.Sr.color = col;
                f.Sr.transform.position = f.Pos;
                f.Sr.transform.localRotation = Quaternion.Euler(0f, 0f, f.Rot);
                f.Sr.transform.localScale = new Vector3(f.Size, f.Size, 1f);
                _feathers[i] = f;
            }
        }

        // ───────────────────────── 程序剪影 ─────────────────────────

        static Sprite[] _crowFrames;
        static Sprite _feather;

        /// <summary>
        /// 側面飛行烏鴉剪影 4 格（拍翅：上揚 → 平 → 下壓 → 平），朝右；1 世界單位寬、樞紐在身體中心。
        /// 近黑帶一點紫邊、金色小眼睛（在漏斗暗色上仍看得出輪廓）。
        /// </summary>
        public static Sprite[] CrowFrames
        {
            get
            {
                if (_crowFrames != null && _crowFrames[0] != null) return _crowFrames;
                _crowFrames = new Sprite[4];
                float[] wing = { 58f, 18f, -32f, 12f };   // 翅膀角度（度，0＝水平往後，正＝往上）
                for (int i = 0; i < 4; i++) _crowFrames[i] = DrawCrow(wing[i], i);
                return _crowFrames;
            }
        }

        const int CW = 64, CH = 48;

        static Sprite DrawCrow(float wingDeg, int frame)
        {
            var tex = new Texture2D(CW, CH, TextureFormat.RGBA32, false)
            {
                name = "DipanVfx Crow " + frame, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave,
            };
            var px = new Color32[CW * CH];
            float wr = wingDeg * Mathf.Deg2Rad;
            // 翅膀從肩膀（31,26）往後上（或下）伸；遠側那隻較短、較低（立體感）
            Vector2 shoulder = new Vector2(31f, 26f);
            Vector2 wdir = new Vector2(-Mathf.Cos(wr) * 0.55f, Mathf.Sin(wr));   // 往後偏一點
            wdir.Normalize();
            Vector2 fdir = new Vector2(-Mathf.Cos(wr * 0.8f) * 0.7f, Mathf.Sin(wr * 0.8f));
            fdir.Normalize();
            for (int y = 0; y < CH; y++)
            for (int x = 0; x < CW; x++)
            {
                Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                // 距離場：負＝在裡面
                float body = SdEllipse(p - new Vector2(29f, 24f), 13f, 5.5f);
                float head = (p - new Vector2(43f, 27f)).magnitude - 5.2f;
                float beak = SdTri(p, new Vector2(46f, 29.5f), new Vector2(46.5f, 24.5f), new Vector2(56f, 26.5f));
                float tail = SdTri(p, new Vector2(18f, 27f), new Vector2(18f, 21f), new Vector2(5f, 22.5f));
                float tail2 = SdTri(p, new Vector2(14f, 25f), new Vector2(7f, 26.5f), new Vector2(6f, 20f));
                float near = SdWing(p, shoulder, wdir, 25f, 6.5f);
                float far = SdWing(p, shoulder + new Vector2(2.5f, 1.5f), fdir, 19f, 5f);
                float sil = Mathf.Min(Mathf.Min(Mathf.Min(body, head), Mathf.Min(beak, tail)), Mathf.Min(Mathf.Min(near, far), tail2));
                float a = Mathf.Clamp01(0.5f - sil);   // 1px 反鋸齒
                if (a <= 0f) { px[y * CW + x] = new Color32(0, 0, 0, 0); continue; }

                // 顏色：近黑；遠側翅膀更暗；外緣一圈淡紫（亮邊）；眼睛金色
                Color c = new Color(0.07f, 0.06f, 0.085f);
                if (far < 0f && near > 0f && body > 0f) c = new Color(0.035f, 0.03f, 0.045f);
                float rim = Mathf.Clamp01(1f - Mathf.Abs(sil + 1.2f) / 1.2f);
                c = Color.Lerp(c, new Color(0.36f, 0.31f, 0.46f), rim * 0.55f);
                float eye = (p - new Vector2(45f, 28.5f)).magnitude;
                if (eye < 1.4f) c = Color.Lerp(c, new Color(0.95f, 0.72f, 0.25f), Mathf.Clamp01(1.4f - eye));
                px[y * CW + x] = new Color32((byte)(c.r * 255f), (byte)(c.g * 255f), (byte)(c.b * 255f), (byte)(a * 255f));
            }
            tex.SetPixels32(px);
            tex.Apply(false, false);
            var s = Sprite.Create(tex, new Rect(0, 0, CW, CH), new Vector2(29f / CW, 24f / CH), CW);
            s.name = tex.name;
            s.hideFlags = HideFlags.DontSave;
            return s;
        }

        /// <summary>一根黑羽（細長、尖頭；1 世界單位寬、置中）。</summary>
        static Sprite FeatherSprite
        {
            get
            {
                if (_feather != null) return _feather;
                const int W = 32, H = 12;
                var tex = new Texture2D(W, H, TextureFormat.RGBA32, false)
                {
                    name = "DipanVfx Feather", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear,
                    hideFlags = HideFlags.DontSave,
                };
                var px = new Color32[W * H];
                for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float u = (x + 0.5f) / W, v = (y + 0.5f - H * 0.5f) / (H * 0.5f);
                    float halfW = Mathf.Sin(Mathf.Clamp01(u) * Mathf.PI) * (0.55f + 0.45f * u);   // 根細、中段寬、尖頭
                    float d = Mathf.Abs(v) - halfW;
                    float a = Mathf.Clamp01(0.5f - d * H * 0.5f);
                    // 羽軸＋一點羽枝紋
                    float shaft = Mathf.Abs(v) < 0.12f ? 0.08f : 0f;
                    float barb = 0.04f * Mathf.Sin(u * 40f + v * 6f);
                    float g = 0.06f + shaft + barb;
                    px[y * W + x] = new Color32((byte)(g * 255f), (byte)(g * 0.9f * 255f), (byte)(g * 1.25f * 255f), (byte)(a * 230f));
                }
                tex.SetPixels32(px);
                tex.Apply(false, false);
                _feather = Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), W);
                _feather.name = tex.name;
                _feather.hideFlags = HideFlags.DontSave;
                return _feather;
            }
        }

        static float SdEllipse(Vector2 p, float a, float b)
        {
            // 近似：縮放成單位圓再乘回較短軸（夠小的剪影用）
            float k = new Vector2(p.x / a, p.y / b).magnitude;
            return (k - 1f) * Mathf.Min(a, b);
        }

        static float SdSegmentT(Vector2 p, Vector2 a, Vector2 b, out float t)
        {
            Vector2 pa = p - a, ba = b - a;
            t = Mathf.Clamp01(Vector2.Dot(pa, ba) / Mathf.Max(1e-5f, ba.sqrMagnitude));
            return (pa - ba * t).magnitude;
        }

        /// <summary>翅膀：從肩膀往 dir 伸 len 長、根部半寬 w0 漸細到尖；後緣加鋸齒（飛羽）。</summary>
        static float SdWing(Vector2 p, Vector2 root, Vector2 dir, float len, float w0)
        {
            Vector2 tip = root + dir * len;
            float dist = SdSegmentT(p, root, tip, out float t);
            float w = Mathf.Lerp(w0, 0.8f, t * t);
            // 飛羽鋸齒：只在翅膀的「後緣」一側（往身體後方那側）
            Vector2 nrm = new Vector2(-dir.y, dir.x);
            float side = Vector2.Dot(p - root, nrm);
            float jag = side < 0f ? 1.6f * Mathf.Abs(Mathf.Sin(t * 18f)) * t : 0f;
            return dist - w + jag;
        }

        static float SdTri(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            // 三角形的有號距離（內部為負）
            Vector2 e0 = b - a, e1 = c - b, e2 = a - c;
            Vector2 v0 = p - a, v1 = p - b, v2 = p - c;
            Vector2 pq0 = v0 - e0 * Mathf.Clamp01(Vector2.Dot(v0, e0) / Vector2.Dot(e0, e0));
            Vector2 pq1 = v1 - e1 * Mathf.Clamp01(Vector2.Dot(v1, e1) / Vector2.Dot(e1, e1));
            Vector2 pq2 = v2 - e2 * Mathf.Clamp01(Vector2.Dot(v2, e2) / Vector2.Dot(e2, e2));
            float s = Mathf.Sign(e0.x * e2.y - e0.y * e2.x);
            Vector2 d0 = new Vector2(pq0.sqrMagnitude, s * (v0.x * e0.y - v0.y * e0.x));
            Vector2 d1 = new Vector2(pq1.sqrMagnitude, s * (v1.x * e1.y - v1.y * e1.x));
            Vector2 d2 = new Vector2(pq2.sqrMagnitude, s * (v2.x * e2.y - v2.y * e2.x));
            Vector2 d = Vector2.Min(Vector2.Min(d0, d1), d2);
            return -Mathf.Sqrt(d.x) * Mathf.Sign(d.y);
        }

        /// <summary>預覽器重讀表時清掉程序剪影（貼圖是 DontSave，不清會一直留著）。</summary>
        public static void ResetForPlayMode()
        {
            _crowFrames = null;
            _feather = null;
        }
    }
}
