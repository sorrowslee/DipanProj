using System;
using System.Collections.Generic;
using UnityEngine;

namespace Dipan.Vfx
{
    /// <summary>
    /// 一朵血蓮花（2026-12-21，該隱專武「血花落」；說明見 readme/DIPAN_VFX.md §4g，模擬 tools/art/bloodline_Bloodborn/fx/blood_lotus_sim.py）。
    /// <b>純畫面</b>：花苞 → 三段綻放 → 外圈順轉／中圈逆轉 → 脫落躺平 → 直線飛出；剩下的內圈＋蓮蓬淡出。播完自毀，不放池。
    /// 傷害由呼叫端做：<see cref="StageHit"/>（花苞＋三段，各給範圍）、<see cref="PetalsReleased"/>（交接那一刻每片花瓣的位置／方向／速度／判定半徑，
    /// 呼叫端照這些生隱形子彈）；子彈結束時呼叫 <see cref="KillPetal"/> 讓那片花瓣消失（不穿透：打到第一隻就沒了）。
    ///
    /// 做法：花瓣是 GPT 畫的三種「正面直立」花瓣＋蓮蓬（同一張圖集），每片以根部為軸、照俯視投影翻開：
    /// 根部 B＝花心＋r0·(cosφ, −K·sinφ)、根→尖 d＝L·(sinθ·cosφ, −K·sinθ·sinφ ＋ CZ·cosθ)、寬 w＝W·(−sinφ, −K·cosφ)
    /// （φ＝方位角，90°＝朝鏡頭；θ＝傾角，0 直立、90 平躺；K＝Squash、CZ＝√(1−K²)）。d 與 w 不互相垂直＝斜切，
    /// Transform 做不到，所以整朵花是<b>一個動態 Mesh</b>（每片一個四邊形），每幀重算頂點，依前後重排三角形順序當疊放順序。
    /// 疊放：花苞時照前後（前面的蓋後面）；開了以後照層（外→中→內→蓮蓬，內層在上；作者 2026-12-21 第一版只照前後，旋轉的中瓣被外瓣蓋住像在底下另外轉）。
    /// </summary>
    public sealed class BloodLotusFx : MonoBehaviour
    {
        public const string Shader = "Custom/DipanBloodLotus";
        public const string GlowShader = "Custom/DipanAddSprite";

        // 圖集版面（左上原點像素；1024×512），要跟 tools/art/bloodline_Bloodborn/fx/build_lotus_atlas.py 一致
        static readonly RectInt RectOuter = new RectInt(0, 0, 374, 360);
        static readonly RectInt RectMid = new RectInt(384, 0, 204, 360);
        static readonly RectInt RectInner = new RectInt(598, 0, 148, 360);
        static readonly RectInt RectPod = new RectInt(752, 0, 270, 195);
        const float AtlasW = 1024f, AtlasH = 512f;

        /// <summary>交接那一刻一片花瓣的資料（世界座標）。</summary>
        public struct PetalLaunch
        {
            public int Index;           // KillPetal 用
            public Vector2 Center;      // 花瓣中心＝子彈出生點
            public Vector2 Direction;   // 單位向量
            public float Speed;         // 世界單位／秒（已含俯視壓扁）
            public float HitRadius;     // 判定半徑（世界單位）
            public float Life;          // 飛幾秒
            public bool Outer;          // true＝外圈大瓣、false＝中圈
        }

        /// <summary>花苞（stage 0）與三段綻放（1～3）結束時各叫一次：圓心、橫半徑、壓扁比例（判定用俯視橢圓：(dx/r)²＋(dy/(r·squash))² ≤ 1）。</summary>
        public event Action<int, Vector2, float, float> StageHit;
        /// <summary>脫落完成（花瓣躺平）那一刻叫一次。</summary>
        public event Action<PetalLaunch[]> PetalsReleased;

        BloodLotusData _d;
        float _scale = 1f, _t;
        Vector2 _c;
        Mesh _mesh;
        MeshRenderer _mr;
        MeshFilter _mf;
        SpriteRenderer _glow;
        MaterialPropertyBlock _mpb;
        int _nextStage;
        bool _released;
        float _spinA;                   // 實際用的旋轉係數（微調過）
        bool[] _dead;                   // 飛出去的花瓣被打掉了（索引：外圈 0..N-1、中圈 N..）
        float[] _deadAt;

        struct Quad { public float Key; public Vector2 B, D, W; public RectInt R; public float A; public bool Pod; public Vector2 PodC; public float PodW, PodH; }
        readonly List<Quad> _quads = new List<Quad>(48);
        Vector3[] _v; Vector2[] _uv; Color[] _col; int[] _tri;

        public static BloodLotusFx Spawn(int id, Vector2 center, float scale, string sortingLayer)
            => Spawn(BloodLotusDatabase.Get(id), center, scale, sortingLayer);

        public static BloodLotusFx Spawn(BloodLotusData d, Vector2 center, float scale, string sortingLayer)
        {
            if (d == null || d.Atlas == null) return null;
            var mat = VfxAssets.SharedMaterial(Shader);
            if (mat == null) return null;
            var go = new GameObject("BloodLotus");
            go.transform.position = new Vector3(center.x, center.y, 0f);
            var fx = go.AddComponent<BloodLotusFx>();
            fx.Init(d, mat, center, scale > 0f ? scale : 1f, string.IsNullOrEmpty(sortingLayer) ? "Default" : sortingLayer);
            return fx;
        }

        /// <summary>某片飛出去的花瓣被打掉了（子彈結束）：讓它很快淡掉。</summary>
        public void KillPetal(int index)
        {
            if (_dead == null || index < 0 || index >= _dead.Length || _dead[index]) return;
            _dead[index] = true; _deadAt[index] = _t;
        }

        /// <summary>立刻收掉。</summary>
        public void Kill() { if (this != null) Destroy(gameObject); }

        public float Age => _t;
        public BloodLotusData Data => _d;

        // ───────────────────────── 內部 ─────────────────────────

        void Init(BloodLotusData d, Material mat, Vector2 c, float scale, string layer)
        {
            _d = d; _c = c; _scale = scale;
            _mf = gameObject.AddComponent<MeshFilter>();
            _mr = gameObject.AddComponent<MeshRenderer>();
            _mr.sharedMaterial = mat;
            _mr.sortingLayerName = layer;
            _mr.sortingOrder = VfxAssets.OrderForY(c.y, 0);
            _mpb = new MaterialPropertyBlock();
            _mpb.SetTexture("_MainTex", d.Atlas);
            _mpb.SetFloat("_Cover", d.Cover);
            _mpb.SetFloat("_Gain", d.Gain);
            _mr.SetPropertyBlock(_mpb);
            _mesh = new Mesh { name = "BloodLotus" };
            _mesh.MarkDynamic();
            _mf.sharedMesh = _mesh;
            int maxQ = d.OuterCount + d.MidCount + d.InnerCount + 1;
            _v = new Vector3[maxQ * 4]; _uv = new Vector2[maxQ * 4]; _col = new Color[maxQ * 4]; _tri = new int[maxQ * 6];
            _dead = new bool[d.OuterCount + d.MidCount];
            _deadAt = new float[_dead.Length];

            var gm = VfxAssets.SharedMaterial(GlowShader);
            if (gm != null && d.GlowStrength > 0f)
            {
                var g = new GameObject("Glow");
                g.transform.SetParent(transform, false);
                _glow = g.AddComponent<SpriteRenderer>();
                _glow.sprite = VfxAssets.DotSprite;
                _glow.sharedMaterial = gm;
                _glow.sortingLayerName = layer;
                _glow.sortingOrder = _mr.sortingOrder - 1;
            }

            // 旋轉係數微調：放出那一刻（含脫落期間的減速餘轉）總角要是 180°/外圈片數 的整數倍 ⇒ 外圈順、中圈逆轉完仍然錯開 MidPhase，大小瓣平均分開、不會兩兩疊在一起
            float T = Mathf.Max(0.01f, d.SpinEnd - d.SpinStart);
            float P = 0.4f * T + 1.4f * T * T, C = 0.4f + 2.8f * T;
            float k = P + C * d.DetachTime * 0.5f;
            float step = d.OuterCount > 0 ? 180f / d.OuterCount : 22.5f;
            float natural = d.SpinSpeed * k;
            float snapped = Mathf.Max(step, Mathf.Round(natural / step) * step);
            _spinA = d.SpinSpeed > 0f ? snapped / k : 0f;
            BuildTiltKeys();
            Tick(0f);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;   // 暫停凍住
            Tick(dt);
        }

        static float Ease(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }

        // 分段 ease：時間點 ts[i] 走到 vs[i]
        static float Seg(float t, float[] ts, float[] vs)
        {
            if (t <= ts[0]) return vs[0];
            for (int i = 0; i + 1 < ts.Length; i++)
                if (t <= ts[i + 1]) return vs[i] + (vs[i + 1] - vs[i]) * Ease((t - ts[i]) / Mathf.Max(1e-4f, ts[i + 1] - ts[i]));
            return vs[vs.Length - 1];
        }

        float SpinAngle(float t)
        {
            var d = _d;
            float T = d.SpinEnd - d.SpinStart;
            float tt = Mathf.Max(0f, t - d.SpinStart);
            if (t <= d.SpinEnd) return _spinA * (0.4f * tt + 1.4f * tt * tt);
            float w = _spinA * (0.4f + 2.8f * T);          // 放出那一刻的角速度
            float u = Mathf.Min(t - d.SpinEnd, d.DetachTime);
            return _spinA * (0.4f * T + 1.4f * T * T) + w * (u - u * u / (2f * d.DetachTime));   // 脫落期間角速度線性降到 0
        }

        // 根部往外滑的距離（世界單位，未乘 scale）：脫落期間 0 → 加速到飛行速度，之後等速
        float Slide(float tau)
        {
            var d = _d;
            if (tau <= 0f) return 0f;
            if (tau <= d.DetachTime) return d.FlySpeed * tau * tau / (2f * d.DetachTime);
            return d.FlySpeed * d.DetachTime * 0.5f + d.FlySpeed * (tau - d.DetachTime);
        }

        float[][] _tiltT, _tiltV;   // 每圈的傾角關鍵點（Init 算好，免得每幀配置）

        void BuildTiltKeys()
        {
            var d = _d;
            _tiltT = new float[3][]; _tiltV = new float[3][];
            for (int ring = 0; ring < 3; ring++)
            {
                float[] v = ring == 0 ? d.OuterTilt : ring == 1 ? d.MidTilt : d.InnerTilt;
                float lagBud = ring == 0 ? 0f : ring == 1 ? d.MidLag : d.InnerLag;
                float lag = ring == 0 ? -0.02f : ring == 1 ? 0.03f : 0.06f;   // 同模擬：外圈稍早、中圈內圈依序晚一點
                _tiltT[ring] = new[] { 0f, d.BudTime + lagBud, d.Stage1 + lag, d.Stage2 + lag, d.Stage3 + lag };
                _tiltV[ring] = new[] { v[0], v[0], v[1], v[2], v[3] };
            }
        }

        float Tilt(int ring, float t) => Seg(t, _tiltT[ring], _tiltV[ring]);

        void Tick(float dt)
        {
            var d = _d;
            _t += dt;
            float t = _t;
            float K = d.Squash, CZ = Mathf.Sqrt(1f - K * K);
            float s = _scale;

            // ── 傷害時間點（花苞＋三段）──
            float[] stageAt = { d.BudTime, d.Stage1, d.Stage2, d.Stage3 };
            while (_nextStage < 4 && t >= stageAt[_nextStage])
            {
                int k = _nextStage++;
                float r = k == 0 ? d.BudHitRadius * s
                                 : (d.OuterRoot + d.OuterLength * Mathf.Sin(d.OuterTilt[k] * Mathf.Deg2Rad)) * s;
                StageHit?.Invoke(k, _c, r, K);
            }

            float grow = Mathf.Lerp(d.BudFrom, 1f, Ease(t / d.BudTime));
            float appear = Ease(t / 0.2f);
            float rest = t > d.SpinEnd + 0.15f ? 1f - Ease((t - d.SpinEnd - 0.15f) / d.RestFade) : 1f;
            float opn = Ease((t - d.BudTime) / Mathf.Max(0.01f, d.Stage1 - d.BudTime));
            float budNarrow = 1f - (1f - d.BudWidth) * (1f - Ease((t - d.BudTime) / 0.25f));
            float spin = t > d.SpinStart ? SpinAngle(t) : 0f;
            bool flyingPhase = t > d.SpinEnd;
            float tau = t - d.SpinEnd;

            _quads.Clear();
            PetalLaunch[] launches = null;
            bool releaseNow = !_released && t >= d.ReleaseTime;
            if (releaseNow) launches = new PetalLaunch[d.OuterCount + d.MidCount];

            for (int ring = 0; ring < 3; ring++)
            {
                int n = ring == 0 ? d.OuterCount : ring == 1 ? d.MidCount : d.InnerCount;
                float L0 = ring == 0 ? d.OuterLength : ring == 1 ? d.MidLength : d.InnerLength;
                float R0 = ring == 0 ? d.OuterRoot : ring == 1 ? d.MidRoot : d.InnerRoot;
                RectInt rect = ring == 0 ? RectOuter : ring == 1 ? RectMid : RectInner;
                float aspect = (float)rect.width / rect.height;
                float phase0 = ring == 1 ? d.MidPhase : 0f;
                float spinSign = ring == 0 ? 1f : ring == 1 ? -1f : 0f;   // 外圈順轉、中圈逆轉（作者 2026-12-21：上下兩層反向轉、一起射）
                bool flies = ring < 2;
                for (int j = 0; j < n; j++)
                {
                    int idx = ring == 0 ? j : d.OuterCount + j;
                    float a = 1f;
                    if (flies && flyingPhase)
                    {
                        float life = tau - d.DetachTime;
                        if (life > d.FlyLife) continue;
                        if (_dead[idx]) { float k = (t - _deadAt[idx]) / 0.08f; if (k >= 1f) continue; a = 1f - k; }
                        a *= 1f - Ease((life - (d.FlyLife - 0.25f)) / 0.25f);
                    }
                    else if (ring == 2) a = rest;

                    float phi = phase0 + 360f * j / Mathf.Max(1, n) + spinSign * spin;
                    float th = Tilt(ring, t);
                    if (flies && flyingPhase) th += (90f - th) * Ease(tau / d.DetachTime);   // 脫落：躺平
                    float ph = phi * Mathf.Deg2Rad, tr = th * Mathf.Deg2Rad;
                    float L = L0 * s * grow;
                    float W = L * aspect * budNarrow;
                    float r0 = R0 * s * grow + (flies && flyingPhase ? Slide(tau) * s : 0f);
                    float cph = Mathf.Cos(ph), sph = Mathf.Sin(ph);
                    Vector2 B = _c + new Vector2(r0 * cph, -K * r0 * sph);
                    Vector2 D = new Vector2(Mathf.Sin(tr) * cph, -K * Mathf.Sin(tr) * sph + CZ * Mathf.Cos(tr)) * L;
                    Vector2 Wv = new Vector2(-sph, -K * cph) * W;

                    float key = -(B + D * 0.5f - _c).y + opn * ring * 10000f;   // 相對花心（世界座標很大時也不會跟層次的加權打架）
                    if (flies && flyingPhase) key += 50000f;   // 飛出去的蓋在最上面
                    _quads.Add(new Quad { Key = key, B = B, D = D, W = Wv, R = rect, A = a });

                    if (releaseNow && flies)
                    {
                        Vector2 dirv = new Vector2(cph, -K * sph);   // 俯視下的飛行方向（長度＝速度倍率）
                        float mag = dirv.magnitude;
                        launches[idx] = new PetalLaunch
                        {
                            Index = idx,
                            Center = B + D * 0.5f,
                            Direction = mag > 1e-4f ? dirv / mag : Vector2.right,
                            Speed = d.FlySpeed * s * mag,
                            HitRadius = d.PetalHitRadius * L,
                            Life = d.FlyLife,
                            Outer = ring == 0,
                        };
                    }
                }
            }
            // 蓮蓬
            float podOn = Ease((t - 0.5f) / 0.3f) * rest;
            if (podOn > 0f && d.PodSize > 0f)
            {
                float pw = d.PodSize * s * grow, phh = pw * RectPod.height / RectPod.width;
                _quads.Add(new Quad { Key = podOn * 30000f + 1f, Pod = true, PodC = _c + new Vector2(0f, phh * 0.25f), PodW = pw, PodH = phh, R = RectPod, A = podOn });
            }

            BuildMesh(appear);

            // 光暈：包住整朵花（開得越大越寬），跟著淡出
            if (_glow != null)
            {
                float ext = (d.OuterRoot + d.OuterLength) * s * grow * 1.25f;
                float ga = d.GlowStrength * appear * (flyingPhase ? rest : 1f);
                _glow.transform.position = new Vector3(_c.x, _c.y + ext * 0.15f, 0f);
                var spr = _glow.sprite;
                float sw = spr != null ? spr.bounds.size.x : 1f, sh = spr != null ? spr.bounds.size.y : 1f;
                _glow.transform.localScale = new Vector3(2f * ext / sw, 2f * ext * K * 1.6f / sh, 1f);
                var gc = d.GlowColor; gc.a = ga;
                _glow.color = gc;
            }

            if (releaseNow)
            {
                _released = true;
                PetalsReleased?.Invoke(launches);
            }
            if (t >= d.EndTime) Destroy(gameObject);
        }

        void BuildMesh(float appear)
        {
            _quads.Sort((x, y) => x.Key.CompareTo(y.Key));
            int q = _quads.Count;
            Vector3 o = transform.position;
            for (int i = 0; i < q; i++)
            {
                var Q = _quads[i];
                Vector2 p0, p1, p2, p3;   // 左下（根左）、右下、右上（尖右）、左上
                if (Q.Pod)
                {
                    Vector2 hx = new Vector2(Q.PodW * 0.5f, 0f), hy = new Vector2(0f, Q.PodH * 0.5f);
                    p0 = Q.PodC - hx - hy; p1 = Q.PodC + hx - hy; p2 = Q.PodC + hx + hy; p3 = Q.PodC - hx + hy;
                }
                else
                {
                    p0 = Q.B - Q.W * 0.5f; p1 = Q.B + Q.W * 0.5f; p2 = p1 + Q.D; p3 = p0 + Q.D;
                }
                int v = i * 4;
                _v[v] = (Vector3)p0 - o; _v[v + 1] = (Vector3)p1 - o; _v[v + 2] = (Vector3)p2 - o; _v[v + 3] = (Vector3)p3 - o;
                float u0 = Q.R.x / AtlasW, u1 = (Q.R.x + Q.R.width) / AtlasW;
                float vTop = 1f - Q.R.y / AtlasH, vBot = 1f - (Q.R.y + Q.R.height) / AtlasH;
                _uv[v] = new Vector2(u0, vBot); _uv[v + 1] = new Vector2(u1, vBot); _uv[v + 2] = new Vector2(u1, vTop); _uv[v + 3] = new Vector2(u0, vTop);
                var c = new Color(1f, 1f, 1f, Q.A * appear);
                _col[v] = _col[v + 1] = _col[v + 2] = _col[v + 3] = c;
                int ti = i * 6;
                _tri[ti] = v; _tri[ti + 1] = v + 2; _tri[ti + 2] = v + 1;
                _tri[ti + 3] = v; _tri[ti + 4] = v + 3; _tri[ti + 5] = v + 2;
            }
            // 沒用到的四邊形收成退化三角形
            for (int i = q; i < _tri.Length / 6; i++)
            {
                int ti = i * 6;
                for (int k = 0; k < 6; k++) _tri[ti + k] = 0;
            }
            _mesh.Clear(false);
            _mesh.vertices = _v;
            _mesh.uv = _uv;
            _mesh.colors = _col;
            _mesh.triangles = _tri;
            _mesh.RecalculateBounds();
        }

        void OnDestroy()
        {
            if (_mesh != null) Destroy(_mesh);
        }
    }
}
