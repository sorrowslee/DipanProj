using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 黑色雷射的外觀（2026-12-08，伊邪那美專武「死氣波(夢境)」與玩家武器「死氣波」）。武器表 <c>LaserStyle</c> 有填才用它，
/// 否則雷射照舊走 DipanVfx 的 <c>BeamVisual</c>（BeamFxTable）。見 readme/LASER.md〈黑色雷射 LaserStyle〉。
///
/// <para>為什麼不用 BeamVisual：它的 shader 全是加色（alpha 輸出 0），畫不出黑色。這裡照誅魔之刃黑色閃電（ChainBolt）的路數，
/// 自己鋪一條 premultiplied 的帶子（shader <c>Resources/Shaders/DeathBeam.shader</c>：黑芯＋往前流的灰黑死氣＋極淡冷灰外光），
/// 再在光束旁邊不定時浮出煙霧骷髏（沿用酆都大帝霧裡那顆 <c>VfxEffects/BloodlineMist/soul_skull</c>），淡入、飄一下、淡出。</para>
///
/// <para>用法同 BeamVisual：<see cref="Create"/> → <see cref="Track"/>（每個 LateUpdate 讀 <c>LaserBeam.Points</c>）→ 放開時 <see cref="Stop"/>
/// （光束淡出；已經浮出來的骷髏照自己的壽命淡完才整個銷毀）。行為（穿透、追蹤彎曲、分裂、傷害）全在 LaserBeam／PlayerController，這裡只畫。</para>
///
/// <para>骷髏留在世界座標（出現在哪就在哪飄）：玩家掃動光束時骷髏會被留在後面淡掉，像光束甩出來的死氣。</para>
/// </summary>
public class DeathBeamVisual : MonoBehaviour
{
    // ───────────────────────── 樣式 ─────────────────────────

    /// <summary>一種樣式的參數（武器表 LaserStyle 填名字）。新樣式加在 <see cref="Styles"/>。</summary>
    public class Style
    {
        public float WidthMul = 2.6f;          // 帶子全寬 ＝ 命中寬（BeamWidth）× 這個（煙要散出命中寬之外）
        public string SkullPath = "VfxEffects/BloodlineMist/soul_skull";
        public float SkullRate = 0.55f;        // 每秒每單位光束長度浮出幾顆
        public int SkullMax = 7;               // 一條光束同時最多幾顆
        public float SkullSize = 1.25f;        // 骷髏高 ＝ 命中寬 × 這個（再夾在 SkullSizeMin～Max）
        public float SkullSizeMin = 0.5f, SkullSizeMax = 1.2f;
        public float SkullSide = 0.55f, SkullSideMax = 1.25f;   // 離光束中心線多遠（× 帶子半寬）
        public float SkullIn = 0.22f, SkullHoldMin = 0.3f, SkullHoldMax = 0.65f, SkullOut = 0.45f;
        public float SkullAlphaMin = 0.45f, SkullAlphaMax = 0.8f;
        public float SkullDrift = 0.35f;       // 往外飄的速度（世界單位／秒）
        public float SkullRise = 0.25f;        // 往上飄
        public float SkullGrow = 0.18f;        // 一生長大多少（比例）
        public Color SkullTint = new Color(0.85f, 0.92f, 0.9f, 1f);
        public float FadeIn = 0.12f, FadeOut = 0.25f;
    }

    public static readonly Dictionary<string, Style> Styles = new Dictionary<string, Style>(System.StringComparer.OrdinalIgnoreCase)
    {
        { "DeathSkull", new Style() },
    };

    public static bool IsKnownStyle(string name) => !string.IsNullOrEmpty(name) && Styles.ContainsKey(name.Trim());

    const string ShaderPath = "Shaders/DeathBeam";
    const int DefaultSortingOrder = 22000;   // 同 DipanVfx BeamVisual.DefaultSortingOrder

    static Material _mat;
    static readonly Dictionary<string, Sprite> _skullSprites = new Dictionary<string, Sprite>();

    /// <summary>進 Play 時丟掉共用快取（已關 Domain Reload；由 PlayModeStaticReset 呼叫）。</summary>
    public static void ResetForPlayMode()
    {
        _mat = null;
        _skullSprites.Clear();
    }

    // ───────────────────────── 實例 ─────────────────────────

    struct Skull
    {
        public SpriteRenderer Sr;
        public Vector2 Pos, Vel;
        public float Age, Life, Hold, AlphaMax, Size, Rot;
    }

    Style _style;
    float _width;                       // 命中寬
    IReadOnlyList<Vector2> _track;
    readonly List<Vector2> _pts = new List<Vector2>(64);
    readonly List<float> _cum = new List<float>(64);
    float _length;
    float _seed;

    Mesh _mesh;
    MeshRenderer _mr;
    MaterialPropertyBlock _mpb;
    readonly List<Vector3> _v = new List<Vector3>(256);
    readonly List<Vector2> _uv = new List<Vector2>(256);
    readonly List<int> _tri = new List<int>(768);

    readonly List<Skull> _skulls = new List<Skull>(8);
    readonly Stack<SpriteRenderer> _skullPool = new Stack<SpriteRenderer>();
    Sprite _skullSprite;
    float _skullAcc;

    float _fadeIn;
    bool _stopping;
    float _stopT;
    int _order = DefaultSortingOrder;
    string _layer = "Default";

    /// <summary>建一條黑色雷射外觀（還沒有路徑，要接著 <see cref="Track"/>）。</summary>
    /// <param name="style">武器表 LaserStyle（不認得就用 DeathSkull）。</param>
    /// <param name="width">命中寬度（＝武器 BeamWidth × 角色縮放）。</param>
    public static DeathBeamVisual Create(string style, float width, string sortingLayer = "Default", int sortingOrder = DefaultSortingOrder)
    {
        var go = new GameObject("DeathBeamVisual");
        go.transform.position = Vector3.zero;   // 網格頂點用世界座標
        var v = go.AddComponent<DeathBeamVisual>();
        if (!Styles.TryGetValue((style ?? "").Trim(), out v._style)) v._style = Styles["DeathSkull"];
        v._width = Mathf.Max(0.02f, width);
        v._layer = string.IsNullOrEmpty(sortingLayer) ? "Default" : sortingLayer;
        v._order = sortingOrder;
        v.Build();
        return v;
    }

    /// <summary>跟著一份會自己更新的路徑清單（<c>LaserBeam.Points</c>）；每個 LateUpdate 讀一次。</summary>
    public void Track(IReadOnlyList<Vector2> points) => _track = points;

    /// <summary>放開：光束淡出，骷髏照壽命淡完後整個銷毀（重複呼叫無妨）。</summary>
    public void Stop()
    {
        if (_stopping) return;
        _stopping = true;
        _stopT = 0f;
        // 光束物件會被銷毀，路徑先複製一份（淡出時還要畫）
        if (_track != null)
        {
            var copy = new List<Vector2>(_track.Count);
            for (int i = 0; i < _track.Count; i++) copy.Add(_track[i]);
            _track = copy;
        }
    }

    void Build()
    {
        _seed = Random.value * 50f + 1f;
        _mpb = new MaterialPropertyBlock();
        _mesh = new Mesh { name = "DeathBeam", hideFlags = HideFlags.DontSave };
        _mesh.MarkDynamic();
        var body = new GameObject("Body");
        body.transform.SetParent(transform, false);
        body.AddComponent<MeshFilter>().sharedMesh = _mesh;
        _mr = body.AddComponent<MeshRenderer>();
        var mat = SharedMaterial();
        if (mat != null) _mr.sharedMaterial = mat;
        _mr.sortingLayerName = _layer;
        _mr.sortingOrder = _order;
        _mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        _mr.receiveShadows = false;
        _skullSprite = SkullSprite(_style.SkullPath);
    }

    static Material SharedMaterial()
    {
        if (_mat != null) return _mat;
        var sh = Resources.Load<Shader>(ShaderPath);   // 專案慣例：不用 Shader.Find（打包後容易是 null）
        if (sh == null) { Debug.LogWarning($"[DeathBeamVisual] 找不到 Resources/{ShaderPath}.shader，黑色雷射不會顯示。"); return null; }
        _mat = new Material(sh) { hideFlags = HideFlags.HideAndDontSave };
        return _mat;
    }

    static Sprite SkullSprite(string path)
    {
        if (string.IsNullOrEmpty(path)) return null;
        if (_skullSprites.TryGetValue(path, out var cached) && cached != null) return cached;
        Sprite s = Resources.Load<Sprite>(path);
        if (s == null)
        {
            var tex = Resources.Load<Texture2D>(path);
            if (tex != null) s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), tex.height);
        }
        if (s == null) Debug.LogWarning($"[DeathBeamVisual] 找不到骷髏圖 Resources/{path}，光束照畫、不浮骷髏。");
        _skullSprites[path] = s;
        return s;
    }

    void OnDestroy()
    {
        if (_mesh != null) Destroy(_mesh);
    }

    // ───────────────────────── 每幀 ─────────────────────────

    void LateUpdate()
    {
        float dt = Time.deltaTime;
        _fadeIn = Mathf.Min(1f, _fadeIn + dt / Mathf.Max(0.01f, _style.FadeIn));
        float fade = _fadeIn;
        if (_stopping)
        {
            _stopT += dt;
            fade *= 1f - Mathf.Clamp01(_stopT / Mathf.Max(0.01f, _style.FadeOut));
        }

        PreparePath();
        float hv = _width * _style.WidthMul * 0.5f;   // 帶子半寬
        if (_pts.Count >= 2 && fade > 0.001f)
        {
            BuildMesh(hv);
            _mr.enabled = true;
            _mr.GetPropertyBlock(_mpb);
            _mpb.SetFloat("_Length", _length);
            _mpb.SetFloat("_Fade", fade);
            _mpb.SetFloat("_Seed", _seed);
            _mr.SetPropertyBlock(_mpb);
            if (!_stopping) SpawnSkulls(hv, dt);
        }
        else _mr.enabled = false;

        UpdateSkulls(dt);

        if (_stopping && _stopT >= _style.FadeOut && _skulls.Count == 0) Destroy(gameObject);
    }

    void PreparePath()
    {
        _pts.Clear();
        _cum.Clear();
        _length = 0f;
        var src = _track;
        if (src == null) return;
        for (int i = 0; i < src.Count; i++)
        {
            Vector2 p = src[i];
            if (_pts.Count > 0 && (p - _pts[_pts.Count - 1]).sqrMagnitude < 1e-6f) continue;
            if (_pts.Count > 0) _length += Vector2.Distance(_pts[_pts.Count - 1], p);
            _pts.Add(p);
            _cum.Add(_length);
        }
    }

    static Vector2 Perp(Vector2 d) => new Vector2(-d.y, d.x);

    /// <summary>沿折線鋪一條帶子：頭尾各加一個長 hv 的圓頭、中間斜接（同 BeamVisual.AddBodyStrip 的作法）。</summary>
    void BuildMesh(float hv)
    {
        _v.Clear(); _uv.Clear(); _tri.Clear();
        int n = _pts.Count;
        Vector2 d0 = (_pts[1] - _pts[0]).normalized;
        Vector2 d1 = (_pts[n - 1] - _pts[n - 2]).normalized;
        AddPair(_pts[0] - d0 * hv, Perp(d0) * hv, -hv);
        for (int i = 0; i < n; i++)
        {
            Vector2 nrm;
            if (i == 0) nrm = Perp(d0);
            else if (i == n - 1) nrm = Perp(d1);
            else
            {
                Vector2 n0 = Perp((_pts[i] - _pts[i - 1]).normalized);
                Vector2 n1 = Perp((_pts[i + 1] - _pts[i]).normalized);
                Vector2 m = n0 + n1;
                float ml = m.magnitude;
                if (ml < 1e-4f) nrm = n0;
                else { m /= ml; nrm = m / Mathf.Max(0.5f, Vector2.Dot(m, n0)); }   // 斜接長度上限 2 倍
            }
            AddPair(_pts[i], nrm * hv, _cum[i]);
        }
        AddPair(_pts[n - 1] + d1 * hv, Perp(d1) * hv, _length + hv);

        int pairs = _v.Count / 2;
        for (int k = 1; k < pairs; k++)
        {
            int i0 = (k - 1) * 2;
            _tri.Add(i0); _tri.Add(i0 + 1); _tri.Add(i0 + 3);
            _tri.Add(i0); _tri.Add(i0 + 3); _tri.Add(i0 + 2);
        }
        _mesh.Clear();
        _mesh.SetVertices(_v);
        _mesh.SetUVs(0, _uv);
        _mesh.SetTriangles(_tri, 0, false);
        _mesh.RecalculateBounds();
    }

    void AddPair(Vector2 c, Vector2 off, float s)
    {
        _v.Add(c + off); _uv.Add(new Vector2(s, 1f));
        _v.Add(c - off); _uv.Add(new Vector2(s, -1f));
    }

    // ───────────────────────── 骷髏 ─────────────────────────

    void SpawnSkulls(float hv, float dt)
    {
        if (_skullSprite == null || _length < 0.3f) return;
        _skullAcc += _style.SkullRate * _length * dt;
        while (_skullAcc >= 1f)
        {
            _skullAcc -= 1f;
            if (_skulls.Count >= _style.SkullMax) { _skullAcc = 0f; break; }
            // 沿線挑一點（避開砲口那一小段），往左或右推出去
            float s = Random.Range(Mathf.Min(0.6f, _length * 0.15f), _length);
            PointAt(s, out Vector2 p, out Vector2 dir);
            float side = Random.value < 0.5f ? -1f : 1f;
            Vector2 nrm = Perp(dir) * side;
            Vector2 pos = p + nrm * hv * Random.Range(_style.SkullSide, _style.SkullSideMax);

            var sk = new Skull
            {
                Sr = TakeRenderer(),
                Pos = pos,
                Vel = nrm * _style.SkullDrift * Random.Range(0.6f, 1.2f) + dir * Random.Range(-0.1f, 0.25f) + Vector2.up * _style.SkullRise,
                Age = 0f,
                Hold = Random.Range(_style.SkullHoldMin, _style.SkullHoldMax),
                AlphaMax = Random.Range(_style.SkullAlphaMin, _style.SkullAlphaMax),
                Size = Mathf.Clamp(_width * _style.SkullSize, _style.SkullSizeMin, _style.SkullSizeMax) * Random.Range(0.85f, 1.15f),
                Rot = Random.Range(-12f, 12f),
            };
            sk.Life = _style.SkullIn + sk.Hold + _style.SkullOut;
            sk.Sr.flipX = Random.value < 0.5f;
            sk.Sr.sortingOrder = Random.value < 0.5f ? _order - 1 : _order + 1;   // 一半在光束後、一半在前
            _skulls.Add(sk);
        }
    }

    void PointAt(float s, out Vector2 p, out Vector2 dir)
    {
        for (int i = 1; i < _pts.Count; i++)
        {
            if (_cum[i] < s && i < _pts.Count - 1) continue;
            float seg = Mathf.Max(1e-5f, _cum[i] - _cum[i - 1]);
            float u = Mathf.Clamp01((s - _cum[i - 1]) / seg);
            dir = (_pts[i] - _pts[i - 1]) / seg;
            p = Vector2.Lerp(_pts[i - 1], _pts[i], u);
            return;
        }
        p = _pts[0];
        dir = Vector2.right;
    }

    void UpdateSkulls(float dt)
    {
        for (int i = _skulls.Count - 1; i >= 0; i--)
        {
            var sk = _skulls[i];
            sk.Age += dt;
            if (sk.Age >= sk.Life)
            {
                GiveRenderer(sk.Sr);
                _skulls.RemoveAt(i);
                continue;
            }
            sk.Pos += sk.Vel * dt;
            sk.Vel *= 1f - Mathf.Clamp01(dt * 1.2f);   // 慢慢停下（像煙散開）
            float a;
            if (sk.Age < _style.SkullIn) a = sk.Age / _style.SkullIn;
            else if (sk.Age < _style.SkullIn + sk.Hold) a = 1f;
            else a = 1f - (sk.Age - _style.SkullIn - sk.Hold) / Mathf.Max(0.01f, _style.SkullOut);
            a = Mathf.Clamp01(a);
            a = a * a * (3f - 2f * a);
            float grow = 1f + _style.SkullGrow * (sk.Age / sk.Life);
            var c = _style.SkullTint;
            c.a = a * sk.AlphaMax;
            sk.Sr.color = c;
            float h = sk.Size * grow;
            float sh = _skullSprite != null ? _skullSprite.bounds.size.y : 1f;
            float k = h / Mathf.Max(0.001f, sh);
            sk.Sr.transform.localScale = new Vector3(k, k, 1f);
            sk.Sr.transform.position = new Vector3(sk.Pos.x, sk.Pos.y, 0f);
            sk.Sr.transform.rotation = Quaternion.Euler(0f, 0f, sk.Rot);
            _skulls[i] = sk;
        }
    }

    SpriteRenderer TakeRenderer()
    {
        SpriteRenderer sr = _skullPool.Count > 0 ? _skullPool.Pop() : null;
        if (sr == null)
        {
            var go = new GameObject("Skull");
            go.transform.SetParent(transform, false);
            sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _skullSprite;
            sr.sortingLayerName = _layer;
        }
        sr.enabled = true;
        return sr;
    }

    void GiveRenderer(SpriteRenderer sr)
    {
        if (sr == null) return;
        sr.enabled = false;
        _skullPool.Push(sr);
    }
}
