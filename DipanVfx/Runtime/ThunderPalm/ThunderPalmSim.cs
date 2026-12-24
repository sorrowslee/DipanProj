using System.Collections.Generic;
using UnityEngine;

namespace Dipan.Vfx
{
    /// <summary>
    /// 雷電巨掌「某一刻長什麼樣」的計算（2026-12-23，說明見 readme/DIPAN_VFX.md §4h）：手在哪、多大、各 shader 參數、每一條電弧的頂點。
    /// <b>不碰任何場景物件</b>——<see cref="ThunderPalmFx"/> 每幀呼叫 <see cref="Step"/> 再把結果貼到 Renderer 上。
    /// 拆開的理由：這一半在 Unity 外也能跑，AI 可以真的執行它、用翻譯過的 shader 算圖來驗（tools/art/bloodline_SpiritRoot/fx/）。
    /// 座標一律以落點（掌心）為原點。電弧是「種子＋第幾格」決定的，同一格內不變、換格就整條跳成別的形狀。
    /// </summary>
    public sealed class ThunderPalmSim
    {
        /// <summary>電弧／火星的頂點。uv＝(橫向 -1..1, 0)；火星 uv＝(橫, 縱)、color.r＝1。color.a＝亮度（可以大於 1）。</summary>
        public sealed class Strip
        {
            public readonly List<Vector3> V = new List<Vector3>(4096);
            public readonly List<Vector2> UV = new List<Vector2>(4096);
            public readonly List<Color> C = new List<Color>(4096);
            public readonly List<int> I = new List<int>(8192);
            public void Clear() { V.Clear(); UV.Clear(); C.Clear(); I.Clear(); }
        }

        /// <summary>一張手（本體或殘影）的擺法。</summary>
        public struct HandQuad { public Vector2 Center; public float Size, Gain; }

        /// <summary>一團柔光（或影子）：中心、橫直半徑、強度。</summary>
        public struct Blob { public Vector2 Center; public Vector2 Half; public float A; }

        public readonly ThunderPalmData D;
        public readonly float K;          // 掌大小（Size × BulletScale）
        public readonly bool LeftHand;
        public readonly int Seed;
        readonly float _u;                // K ÷ 4.6：預覽裡用世界單位寫的小量，跟著掌一起放大

        // ── 這一刻的結果 ──
        public float T;
        public bool HandVisible;
        public HandQuad Hand;
        public readonly HandQuad[] Ghosts = new HandQuad[3];
        public int GhostCount;
        public float Reveal, Dissolve, Flash, Charge;
        public float Pre, Scorch, Ember;
        public Blob Shade, GroundGlow, WristGlow, ImpactGlow;
        public readonly Strip Air = new Strip(), Ground = new Strip();

        readonly List<Vector2> _a = new List<Vector2>(128), _b = new List<Vector2>(128), _path = new List<Vector2>(16);

        public ThunderPalmSim(ThunderPalmData d, float scale, bool leftHand, int seed)
        {
            D = d; K = d.Size * scale; LeftHand = leftHand; Seed = seed; _u = K / 4.6f;
        }

        // ───────────────────────── 小工具 ─────────────────────────

        struct Rng
        {
            uint _s;
            public Rng(int seed)
            {
                unchecked { _s = ((uint)seed ^ 0x5bd1e995u) * 2654435761u; _s = (_s ^ (_s >> 13)) * 3266489917u; }
            }
            public float Next()
            {
                unchecked
                {
                    _s += 0x6D2B79F5u;
                    uint t = (_s ^ (_s >> 15)) * (1u | _s);
                    t = (t + (t ^ (t >> 7)) * (61u | t)) ^ t;
                    return ((t ^ (t >> 14)) & 0xFFFFFFu) / 16777216f;
                }
            }
        }

        static float SS(float a, float b, float x)
        {
            x = b > a ? Mathf.Clamp01((x - a) / (b - a)) : (x >= b ? 1f : 0f);
            return x * x * (3f - 2f * x);
        }

        /// <summary>這一刻手離地多高（0～1，1＝蓄力最高點）與大小倍率（越高看起來越大；拍到地上那一下彈一下）。</summary>
        void Pose(float t, out float h, out float s)
        {
            float tf = D.FormTime, th = tf + D.HangTime, ti = D.ImpactTime;
            if (t < tf) h = Mathf.Lerp(0.625f, 0.75f, SS(0f, tf, t));
            else if (t < th) h = Mathf.Lerp(0.75f, 1f, SS(tf, th, t));
            else if (t < ti) { float k = (t - th) / (ti - th); h = 1f - k * k * k; }
            else h = 0f;
            s = 1f + 0.26f * h;
            if (t >= ti) s *= 1f + 0.09f * Mathf.Exp(-(t - ti) * 16f) * Mathf.Cos((t - ti) * 30f);
        }

        // 手圖像素 → 以落點為原點的世界座標
        struct Map
        {
            public float S, M, H;
            public Vector2 At(Vector2 p) => new Vector2((p.x - ThunderPalmShape.Palm.x) * S * M, H - (p.y - ThunderPalmShape.Palm.y) * S);
        }

        Map MapAt(float t)
        {
            Pose(t, out float h, out float s);
            return new Map { S = K * s / ThunderPalmShape.Px, M = LeftHand ? -1f : 1f, H = h * D.HoverHeight * K };
        }

        Map Rest => new Map { S = K / ThunderPalmShape.Px, M = LeftHand ? -1f : 1f, H = 0f };

        HandQuad QuadAt(float t, float gain)
        {
            var m = MapAt(t);
            return new HandQuad { Center = m.At(new Vector2(ThunderPalmShape.Px * 0.5f, ThunderPalmShape.Px * 0.5f)), Size = m.S * ThunderPalmShape.Px, Gain = gain };
        }

        /// <summary>靜止在地上時的手圖中心（掌印貼這裡）。</summary>
        public Vector2 PrintCenter => Rest.At(new Vector2(ThunderPalmShape.Px * 0.5f, ThunderPalmShape.Px * 0.5f));

        // 中點位移：_a 裡的折線細分 lv 次，變成閃電
        void Jag(float amp, ref Rng r, int lv)
        {
            for (int l = 0; l < lv; l++)
            {
                _b.Clear();
                _b.Add(_a[0]);
                for (int i = 1; i < _a.Count; i++)
                {
                    Vector2 a = _a[i - 1], b = _a[i], d = b - a;
                    float k = (r.Next() - 0.5f) * amp, m = 0.5f + (r.Next() - 0.5f) * 0.24f;
                    _b.Add(new Vector2(a.x + d.x * m - d.y * k, a.y + d.y * m + d.x * k));
                    _b.Add(b);
                }
                _a.Clear(); _a.AddRange(_b);
                amp *= 0.86f;
            }
        }

        // _a 的折線 → 一條帶子（半寬 w、亮度 i0→i1；頭尾淡掉免得看到切口）
        void Emit(Strip s, float w, float i0, float i1)
        {
            int n = _a.Count;
            if (n < 2) return;
            int v0 = s.V.Count;
            for (int i = 0; i < n; i++)
            {
                Vector2 d = _a[Mathf.Min(n - 1, i + 1)] - _a[Mathf.Max(0, i - 1)];
                float len = d.magnitude;
                if (len < 1e-5f) { d = Vector2.right; len = 1f; }
                float t = i / (float)(n - 1), hw = w * (1f - 0.45f * t);
                Vector2 nrm = new Vector2(-d.y, d.x) / len * hw, p = _a[i];
                float br = Mathf.Lerp(i0, i1, t) * Mathf.Min(1f, i / 1.6f) * Mathf.Min(1f, (n - 1 - i) / 1.2f + 0.15f);
                var c = new Color(0f, 0f, 0f, br);
                s.V.Add(p + nrm); s.V.Add(p - nrm);
                s.UV.Add(new Vector2(-1f, 0f)); s.UV.Add(new Vector2(1f, 0f));
                s.C.Add(c); s.C.Add(c);
                if (i == 0) continue;
                int q = v0 + i * 2;
                s.I.Add(q - 2); s.I.Add(q - 1); s.I.Add(q + 1);
                s.I.Add(q - 2); s.I.Add(q + 1); s.I.Add(q);
            }
        }

        void Set(Vector2 a, Vector2 b) { _a.Clear(); _a.Add(a); _a.Add(b); }
        void Set(Vector2 a, Vector2 b, Vector2 c) { _a.Clear(); _a.Add(a); _a.Add(b); _a.Add(c); }
        void Set(in Map m, Vector2[] src, int from, int to)
        {
            _a.Clear();
            for (int i = from; i < to && i < src.Length; i++) _a.Add(m.At(src[i]));
        }

        void Spark(Strip s, Vector2 p, Vector2 vel, float w, float a)
        {
            float l = vel.magnitude;
            Vector2 u = l > 1e-4f ? vel / l : Vector2.up;
            float len = w * (1.6f + l / Mathf.Max(0.01f, _u) * 0.28f);
            Vector2 x = new Vector2(u.y, -u.x) * w, y = u * len;
            int q = s.V.Count;
            var c = new Color(1f, 0f, 0f, a);
            s.V.Add(p - x - y); s.V.Add(p + x - y); s.V.Add(p + x + y); s.V.Add(p - x + y);
            s.UV.Add(new Vector2(-1f, -1f)); s.UV.Add(new Vector2(1f, -1f)); s.UV.Add(new Vector2(1f, 1f)); s.UV.Add(new Vector2(-1f, 1f));
            for (int i = 0; i < 4; i++) s.C.Add(c);
            s.I.Add(q); s.I.Add(q + 1); s.I.Add(q + 2); s.I.Add(q); s.I.Add(q + 2); s.I.Add(q + 3);
        }

        static Vector2 Dir(float a) => new Vector2(Mathf.Cos(a), Mathf.Sin(a));

        // ───────────────────────── 主流程 ─────────────────────────

        public void Step(float t)
        {
            T = t;
            Air.Clear(); Ground.Clear();
            StepGround(t);
            StepAir(t);
        }

        void StepGround(float t)
        {
            float ti = D.ImpactTime, life = ti + D.ScorchTime;
            Pose(t, out float h, out _);
            Pre = t < ti ? SS(0f, 0.3f, t) * (0.75f + 0.25f * Mathf.Sin(t * 38f)) : 0f;
            Scorch = t < ti ? 0f : SS(ti, ti + 0.05f, t) * (1f - SS(life - 0.9f, life, t));
            Ember = t < ti ? 0f : Mathf.Exp(-(t - ti) * 1.15f) * (1f - SS(ti + 1.24f, ti + 1.94f, t));

            // 手的影子：越低越實
            float sk = (t < ti ? SS(0.1f, 0.5f, t) : 1f - SS(ti + 0.4f, ti + 0.8f, t)) * Mathf.Lerp(0.62f, 0.3f, h);
            float sw = K * 0.42f + 0.1f * h * _u;
            Shade = new Blob { Center = new Vector2(0f, -0.025f * sw), Half = new Vector2(sw, sw * 0.825f), A = sk };

            // 雷光照亮地面
            var fr = new Rng(Mathf.FloorToInt(t * 24f) * 7 + Seed);
            float g = t < ti ? 0.10f * SS(0f, 0.4f, t) : 0.62f * Mathf.Exp(-(t - ti) * 5f) + 0.16f * Mathf.Exp(-(t - ti) * 1.4f);
            g *= (0.85f + 0.3f * fr.Next()) * (1f - SS(life - 0.9f, life, t));
            float gw = K * (t < ti ? 0.75f : 1.15f);
            GroundGlow = new Blob { Half = new Vector2(gw, gw * 0.8f), A = g };

            var rest = Rest;
            // 貼地爬開的電弧：每條的路線固定、往外長，本身每 1/20 秒抖一次
            if (t >= ti && t < ti + 1.15f && D.GroundArcs > 0)
            {
                float u = t - ti;
                int tk = Mathf.FloorToInt(t * 20f), n = D.GroundArcs, cn = ThunderPalmShape.Contour.Length;
                const int Seg = 6;
                for (int i = 0; i < n; i++)
                {
                    var r = new Rng(Seed * 31 + i * 977 + 5);
                    Vector2 s = rest.At(ThunderPalmShape.Contour[Mathf.FloorToInt((i + r.Next() * 0.8f) / n * cn) % cn]);
                    float an = Mathf.Atan2(s.y, s.x) + (r.Next() - 0.5f) * 0.7f;
                    float len = K * (0.22f + 0.36f * r.Next()) * D.GroundArcLength, del = r.Next() * 0.07f, dur = 0.45f + 0.6f * r.Next();
                    float grow = SS(0f, 0.16f, u - del), fade = 1f - SS(dur * 0.55f, dur, u - del);
                    // 路線（亂數要抽完，免得長出來的過程中路線一直變）
                    _path.Clear(); _path.Add(s);
                    Vector2 p = s;
                    for (int k = 1; k <= Seg; k++)
                    {
                        an += (r.Next() - 0.5f) * 1.1f;
                        p += new Vector2(Mathf.Cos(an), Mathf.Sin(an) * 0.72f) * (len / Seg);
                        _path.Add(p);
                    }
                    float brPick = r.Next(), brSide = r.Next() < 0.5f ? 1f : -1f, brTurn = 0.7f + r.Next() * 0.5f;
                    if (grow <= 0f || fade <= 0f) continue;
                    var j = new Rng(tk * 131 + i * 17 + Seed);
                    if (j.Next() < 0.22f) continue;   // 閃爍：這一格不亮
                    float br = (0.55f + 0.6f * j.Next()) * fade;
                    int cut = Mathf.Min(_path.Count, Mathf.FloorToInt(Mathf.Max(1f, grow * Seg)) + 1);
                    _a.Clear();
                    for (int k = 0; k < cut; k++) _a.Add(_path[k]);
                    Jag(0.42f, ref j, 2);
                    Emit(Ground, K * 0.030f, br * 1.1f, br * 0.35f);
                    if (cut > 3)
                    {
                        Vector2 b0 = _path[2 + Mathf.FloorToInt(brPick * (cut - 3))];
                        float ba = an + brSide * brTurn, bl = len * 0.38f;
                        Set(b0, b0 + new Vector2(Mathf.Cos(ba) * 0.5f, Mathf.Sin(ba) * 0.36f) * bl,
                                b0 + new Vector2(Mathf.Cos(ba + 0.4f), Mathf.Sin(ba + 0.4f) * 0.72f) * bl);
                        Jag(0.45f, ref j, 2);
                        Emit(Ground, K * 0.021f, br * 0.7f, 0.05f);
                    }
                }
            }
            // 殘電：掌印上偶爾還跳一下
            if (t > ti + 0.75f && t < ti + 2.09f)
            {
                var j = new Rng(Mathf.FloorToInt(t * 16f) * 71 + Seed * 3);
                float k = 1f - SS(ti + 1.04f, ti + 2.09f, t);
                for (int i = 0; i < 2; i++)
                {
                    float roll = j.Next(); int bone = Mathf.FloorToInt(j.Next() * 5f), from = 1 + Mathf.FloorToInt(j.Next() * 2f);
                    if (roll >= 0.5f * k + 0.12f) continue;
                    Set(in rest, ThunderPalmShape.Bones[bone], from, from + 3);
                    Jag(0.5f, ref j, 2);
                    Emit(Ground, K * 0.022f, 0.75f * k, 0.2f * k);
                }
            }
        }

        void StepAir(float t)
        {
            float tf = D.FormTime, th = tf + D.HangTime, ti = D.ImpactTime, end = D.HandEndTime;
            HandVisible = t < end;
            GhostCount = 0;
            WristGlow = default; ImpactGlow = default;
            Reveal = SS(0.02f, tf - 0.02f, t);
            Dissolve = SS(ti + D.HoldTime, end, t);
            Flash = t < ti ? 0f : Mathf.Exp(-(t - ti) * 20f);
            Charge = t < ti ? 0.25f + 0.55f * SS(tf * 0.68f, ti, t) : Mathf.Exp(-(t - ti) * 1.6f) + 0.15f;
            var f = MapAt(t);
            var rest = Rest;
            var bones = ThunderPalmShape.Bones;
            var contour = ThunderPalmShape.Contour;

            if (HandVisible)
            {
                Hand = QuadAt(t, 1f);
                // 急速拍下的殘影
                if (t > th + 0.005f && t < ti + 0.05f)
                {
                    float gap = D.SlamTime / 0.1f, tc = Mathf.Min(t, ti);
                    Ghosts[0] = QuadAt(tc - 0.055f * gap, 0.14f);
                    Ghosts[1] = QuadAt(tc - 0.036f * gap, 0.20f);
                    Ghosts[2] = QuadAt(tc - 0.018f * gap, 0.30f);
                    GhostCount = 3;
                }

                int tk = Mathf.FloorToInt(t * 22f);
                // 聚電：四周的電被吸進手腕
                float gatherEnd = tf - 0.02f;
                if (t < gatherEnd)
                {
                    Vector2 c = f.At(new Vector2(600f, 200f));
                    for (int i = 0; i < 9; i++)
                    {
                        var j = new Rng(tk * 53 + i * 19 + Seed);
                        if (j.Next() < 0.35f) continue;
                        float a = j.Next() * 6.283f, r = K * (0.55f - 0.35f * t / gatherEnd) * (0.6f + 0.6f * j.Next());
                        Vector2 d0 = Dir(a), d1 = Dir(a + 0.3f);
                        Set(c + new Vector2(d0.x * r, d0.y * r * 0.8f), c + new Vector2(d1.x * r * 0.5f, d1.y * r * 0.4f), c);
                        Jag(0.55f, ref j, 3);
                        Emit(Air, K * 0.024f, 0.15f, SS(0f, 0.12f, t));
                    }
                    WristGlow = new Blob { Center = c, Half = new Vector2(K * 0.5f, K * 0.5f), A = 0.55f * SS(0f, 0.15f, t) * (1f - SS(gatherEnd * 0.71f, gatherEnd, t)) };
                }
                // 手腕往上接天的雷
                float up = SS(0f, 0.2f, t) * (1f - SS(ti + 0.25f, ti + 0.6f, t));
                if (up > 0f)
                    for (int i = 0; i < 5; i++)
                    {
                        var j = new Rng(tk * 37 + i * 23 + Seed);
                        if (j.Next() < 0.2f) continue;
                        Vector2 a = f.At(new Vector2(440f + j.Next() * 330f, 170f + j.Next() * 150f));
                        float L = K * (0.55f + 0.35f * j.Next());
                        Set(a, a + new Vector2((j.Next() - 0.5f) * 0.4f * _u, L * 0.45f), a + new Vector2((j.Next() - 0.5f) * 0.8f * _u, L));
                        Jag(0.38f, ref j, 3);
                        Emit(Air, K * 0.027f, up * (0.7f + 0.5f * j.Next()), 0f);
                    }

                // 沿指骨竄的電弧
                var q = new Rng(Mathf.FloorToInt(t * 21f) * 97 + Seed * 7);
                float on = SS(0f, 0.1f, t) * (1f - SS(end - 0.26f, end, t)), br = (0.55f + 0.75f * Charge) * on;
                bool forming = t < gatherEnd;
                for (int i = 0; i < 5; i++)
                {
                    if (q.Next() < (forming ? 0.12f : 0.38f)) continue;
                    int to = forming ? Mathf.Max(2, Mathf.CeilToInt(Reveal * 5f)) : 5;
                    int from = forming ? 0 : Mathf.FloorToInt(q.Next() * 2f);
                    if (to - from < 2) continue;
                    Set(in f, bones[i], from, to);
                    Jag(0.34f, ref q, 3);
                    Emit(Air, K * 0.030f, br * (0.6f + 0.6f * q.Next()), br * 0.75f);
                }
                if (Reveal > 0.5f && q.Next() < 0.55f)
                {
                    int from = Mathf.FloorToInt(q.Next() * 2f), to = 3 + Mathf.FloorToInt(q.Next() * 3f);
                    Set(in f, ThunderPalmShape.Knuckles, from, to);
                    Jag(0.36f, ref q, 3);
                    Emit(Air, K * 0.026f, br * 0.8f, br * 0.8f);
                }
                // 指尖之間互相跳電
                if (Reveal > 0.9f)
                    for (int i = 0; i < 4; i++)
                    {
                        if (q.Next() >= 0.3f) continue;
                        Vector2 a = f.At(bones[i][4]), b = f.At(bones[i + 1][4]);
                        Set(a, (a + b) * 0.5f + new Vector2((q.Next() - 0.5f) * 0.2f * _u, -K * 0.07f * q.Next()), b);
                        Jag(0.45f, ref q, 3);
                        Emit(Air, K * 0.024f, br, br);
                    }
                // 往手外竄的小分叉
                if (Reveal > 0.8f)
                    for (int i = 0; i < 6; i++)
                    {
                        if (q.Next() >= 0.5f) continue;
                        Vector2 a = f.At(contour[Mathf.FloorToInt(q.Next() * contour.Length) % contour.Length]), o = f.At(new Vector2(600f, 560f));
                        float an = Mathf.Atan2(a.y - o.y, a.x - o.x) + (q.Next() - 0.5f) * 1.3f, l = K * (0.05f + 0.1f * q.Next());
                        Set(a, a + Dir(an) * (l * 0.5f), a + Dir(an + 0.5f) * l);
                        Jag(0.6f, ref q, 2);
                        Emit(Air, K * 0.018f, br * 0.9f, 0.05f);
                    }
            }

            // 命中閃光
            if (t >= ti && t < ti + 0.22f)
            {
                float u = (t - ti) / 0.22f, w = K * (0.75f + 0.5f * u);
                ImpactGlow = new Blob { Half = new Vector2(w, w * 0.85f), A = 0.62f * (1f - u) * (1f - u) };
            }
            // 火星：命中往外噴
            if (t >= ti && t < ti + 0.8f)
            {
                float u = t - ti;
                for (int i = 0; i < 46; i++)
                {
                    var r = new Rng(Seed * 13 + i * 61);
                    Vector2 s = rest.At(contour[Mathf.FloorToInt(r.Next() * contour.Length) % contour.Length]);
                    float an = Mathf.Atan2(s.y, s.x) + (r.Next() - 0.5f) * 0.8f, v = (3f + 6f * r.Next()) * _u, li = 0.25f + 0.5f * r.Next();
                    if (u > li) continue;
                    float dec = Mathf.Exp(-u * 4.5f), d = (1f - dec) / 4.5f, vz = 2.5f * r.Next() * _u;
                    var pos = s + new Vector2(Mathf.Cos(an) * v * d, Mathf.Sin(an) * v * d * 0.75f + vz * u - 5f * _u * u * u);
                    var vel = new Vector2(Mathf.Cos(an) * v * dec, Mathf.Sin(an) * v * 0.75f * dec + vz - 10f * _u * u);
                    Spark(Air, pos, vel, K * 0.010f, 1.3f * (1f - u / li));
                }
            }
            // 火星：手散掉時往上飄
            float ds = ti + D.HoldTime - 0.02f;
            if (t > ds && t < ds + 1.1f)
                for (int i = 0; i < 50; i++)
                {
                    var r = new Rng(Seed * 17 + i * 89 + 3);
                    Vector2 b = bones[Mathf.FloorToInt(r.Next() * 5f)][Mathf.FloorToInt(r.Next() * 5f)];
                    Vector2 s = rest.At(b + new Vector2(r.Next() - 0.5f, r.Next() - 0.5f) * 170f);
                    float u = t - (ds + 0.4f * r.Next()), li = 0.35f + 0.35f * r.Next(), vy = (1f + 1.8f * r.Next()) * _u;
                    if (u < 0f || u > li) continue;
                    Spark(Air, s + new Vector2(Mathf.Sin(u * 9f + i) * 0.08f * _u, vy * u), new Vector2(Mathf.Cos(u * 9f + i) * 0.7f * _u, vy), K * 0.008f, 1.2f * (1f - u / li));
                }
        }
    }
}
