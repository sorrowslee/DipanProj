using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 「噬界蟲潮」的蟲群計算（<see cref="SwarmTideField"/> 用）：全場所有蟲潮共用一份。每隻蟲獨立——跟著浪頭跑、爬滿怪物全身、
/// 怪死了炸出來匯成新的一股、沒目標就鑽回土裡。只做數學、不碰 Unity 物件，能在 Unity 外直接跑同一份程式驗證（tools/art/bloodline_Swarmborn/fx/）。
///
/// 座標＝世界座標：地面位置 (x, y)、另有高度 h；畫面位置＝(x, y + h)。長度常數以蟲皇身高 <see cref="U"/> 為單位（作者核准的預覽
/// TempImage/remake_Swarmborn_weapon/out/tide.py 同一組數字），蟲的圖以「身長 340、中心在原點、頭朝 +x、y 朝下」為單位。
/// 誰咬誰、傷害、傳給誰全部由 <see cref="SwarmTideShot"/> 決定，這裡只管看起來怎樣。
/// </summary>
public sealed class SwarmTideSim
{
    /// <summary>蟲皇身高（世界單位）＝預覽的長度單位。</summary>
    public const float U = 2.574f;
    const float Squash = 0.40f;             // 地面往深處的壓扁
    const float BodySquash = 0.66f;
    const float Stride = 205f;
    const float TideLen = 1.75f * U, TideWid = 0.52f * U;
    const float Gravity = 10.5f * U;
    public const int Max = 1700;            // 全場最多幾隻（滿了新的就不生）
    const int BodyMax = 36, RingMax = 26;   // 一隻怪身上／腳邊最多幾隻
    const float BinH = 0.5f;                // 深度排序一格多高（世界單位）
    public const int GroupQuads = 480;

    enum M : byte { Tide, Body, Air, Leave, Ring }

    // ── 蟲 ──
    int _n;
    readonly M[] _m = new M[Max];
    readonly byte[] _sp = new byte[Max];
    readonly bool[] _big = new bool[Max];
    readonly int[] _st = new int[Max], _ho = new int[Max];
    readonly float[] _x = new float[Max], _y = new float[Max], _h = new float[Max], _vx = new float[Max], _vy = new float[Max], _vh = new float[Max],
        _s = new float[Max], _w = new float[Max], _hr = new float[Max], _size = new float[Max], _ph = new float[Max], _walk = new float[Max], _hd = new float[Max],
        _u = new float[Max], _v = new float[Max], _next = new float[Max], _born = new float[Max], _w0 = new float[Max], _w1 = new float[Max], _fps = new float[Max],
        _t2 = new float[Max], _rev = new float[Max], _dig = new float[Max];

    sealed class Stream
    {
        public bool used, ended, fromBody;
        public int host = -1, left;         // left＝還有幾隻蟲跟著
        public float t0, scale = 1f, len, endLen, speed;
        public readonly List<Vector2> p = new List<Vector2>();
        public readonly List<float> c = new List<float>();
        public Vector2 dir = Vector2.right;
        public float Total => c.Count > 0 ? c[c.Count - 1] : 0f;
    }

    /// <summary>被咬的一隻怪。</summary>
    public sealed class Host
    {
        public bool used, gone;             // gone＝蟲已經離開（死了或咬不死）
        public Vector2 feet;
        public float height = 1f, hitT, goneT, seed, duration = 2f;
        public readonly List<Vector2> pts = new List<Vector2>();   // 身上的點（x 往右、y 往上，除以身高；腳底 = 0）
    }

    struct Hole { public float x, y, t, r, d; }
    struct Drop { public float x, y, h, vx, vy, vh, r; public bool blood; }
    struct Scar { public float x, y, t, r; }
    struct Stain { public float x, y, t, h; }

    readonly List<Stream> _streams = new List<Stream>();
    readonly List<Host> _hosts = new List<Host>();
    readonly List<Hole> _holes = new List<Hole>();
    readonly List<Drop> _drops = new List<Drop>();
    readonly List<Scar> _scars = new List<Scar>();
    readonly List<Stain> _stains = new List<Stain>();
    Vector2 _lastScar;

    /// <summary>一批要一起畫的方片。host ≥ 0＝某隻怪身上的（back＝在牠背後）；否則是地面上 y 這一帶的。</summary>
    public sealed class Group
    {
        public readonly BloodlineSwarmSim.Quads quads = new BloodlineSwarmSim.Quads(GroupQuads);
        public int host;
        public bool back;
        public float y;
    }

    public readonly BloodlineSwarmSim.Quads Ground = new BloodlineSwarmSim.Quads(Max + 700);
    public readonly List<Group> Groups = new List<Group>();   // 只有前 GroupCount 個有效
    public int GroupCount { get; private set; }
    public BloodlineSwarmSim.Frame[][] Frames;                // 同 BloodlineSwarmSim（同一張圖集）

    public float T { get; private set; }
    public int Count => _n;
    public bool Empty => _n == 0 && _drops.Count == 0 && _holes.Count == 0 && _scars.Count == 0 && _stains.Count == 0 && !AnyStream();
    bool AnyStream() { for (int i = 0; i < _streams.Count; i++) if (_streams[i].used && !_streams[i].ended) return true; return false; }

    readonly int[] _idx = new int[Max];
    readonly float[] _key = new float[Max];
    uint _rng = 2463534242u;

    public SwarmTideSim(uint seed) { _rng = seed | 1u; }

    float R01() { _rng ^= _rng << 13; _rng ^= _rng >> 17; _rng ^= _rng << 5; return (_rng & 0xFFFFFF) / 16777216f; }
    float R(float a, float b) => a + (b - a) * R01();
    float RN(float s) => s * Mathf.Sqrt(-2f * Mathf.Log(1f - R01())) * Mathf.Cos(6.2831853f * R01());
    static float SS(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3f - 2f * t); }
    static float Wrap(float a) => Mathf.Repeat(a + Mathf.PI, 6.2831853f) - Mathf.PI;

    // ───────────────────────── 給玩法層呼叫 ─────────────────────────

    /// <summary>開一股蟲潮。<paramref name="bugs"/>＝帶幾隻從土裡湧出來的蟲（傳染出去的填 0，蟲由 <see cref="Burst"/> 分配）。</summary>
    public int AddStream(Vector2 origin, Vector2 dir, float speed, float scale, int bugs, float delay)
    {
        int id = _streams.FindIndex(q => !q.used);
        if (id < 0) { id = _streams.Count; _streams.Add(new Stream()); }
        var s = _streams[id];
        s.used = true; s.ended = false; s.host = -1; s.left = 0; s.t0 = T + delay; s.scale = scale; s.len = 0f; s.endLen = 0f; s.speed = speed;
        s.fromBody = bugs <= 0;
        s.dir = dir.sqrMagnitude > 1e-6f ? dir.normalized : Vector2.right;
        s.p.Clear(); s.c.Clear();
        s.p.Add(origin); s.c.Add(0f);
        for (int i = 0; i < bugs; i++)
        {
            int b = Spawn(scale);
            if (b < 0) break;
            _st[b] = id; s.left++;
            _rev[b] = -1f;   // 還在土裡
            _x[b] = origin.x; _y[b] = origin.y;
            _s[b] = TideLen * scale * Mathf.Pow(R01(), 1.35f);
        }
        return id;
    }

    /// <summary>蟲潮的頭移到這裡（地面位置）。</summary>
    public void MoveHead(int id, Vector2 pos)
    {
        if (id < 0 || id >= _streams.Count) return;
        var s = _streams[id];
        if (!s.used || s.ended) return;
        Vector2 last = s.p[s.p.Count - 1], d = pos - last;
        float l = d.magnitude;
        if (l < 0.03f) return;
        s.dir = d / l;
        s.p.Add(pos); s.c.Add(s.Total + l);
        s.len = s.Total;
        if ((pos - _lastScar).sqrMagnitude > 0.07f && _scars.Count < 160)
        {
            _lastScar = pos;
            _scars.Add(new Scar { x = pos.x, y = pos.y, t = T, r = R(0.75f, 1.2f) * s.scale });
        }
    }

    /// <summary>蟲潮的頭停了：host ≥ 0＝咬上那隻怪，後面的蟲陸續爬上去；-1＝沒東西了，到了就鑽回土裡。</summary>
    public void EndStream(int id, int host)
    {
        if (id < 0 || id >= _streams.Count) return;
        var s = _streams[id];
        if (!s.used || s.ended) return;
        s.ended = true; s.host = host; s.endLen = s.len = s.Total;
    }

    /// <summary>有一隻怪被咬上了。pts 由呼叫端填（空的就用橢圓身形）。</summary>
    public int AddHost(Vector2 feet, float height, float duration)
    {
        int id = _hosts.FindIndex(q => !q.used);
        if (id < 0) { id = _hosts.Count; _hosts.Add(new Host()); }
        var h = _hosts[id];
        h.used = true; h.gone = false; h.feet = feet; h.height = Mathf.Max(0.2f, height); h.hitT = T; h.seed = R01(); h.duration = duration;
        h.pts.Clear();
        return id;
    }

    public Host GetHost(int id) => id >= 0 && id < _hosts.Count ? _hosts[id] : null;

    /// <summary>沒有輪廓可用時的身形：中間寬、頭腳窄。</summary>
    public void FillDefaultBody(Host h)
    {
        for (int i = 0; i < 72; i++)
        {
            float v = R(0.03f, 0.95f), w = 0.20f * Mathf.Sqrt(Mathf.Max(0.05f, 1f - Mathf.Pow(Mathf.Abs(v - 0.5f) * 1.8f, 2f)));
            h.pts.Add(new Vector2(R(-w, w), v));
        }
    }

    /// <summary>咬不死（或怪不見了）：蟲掉下來、鑽回土裡。</summary>
    public void Release(int host)
    {
        var h = GetHost(host);
        if (h == null || !h.used || h.gone) return;
        h.gone = true; h.goneT = T;
        for (int i = 0; i < _n; i++)
        {
            if (_ho[i] != host || (_m[i] != M.Body && _m[i] != M.Ring)) continue;
            float a = R(0f, 6.2831853f), v = R(0.15f, 0.8f) * U;
            Fly(i, -1, Mathf.Cos(a) * v, Mathf.Sin(a) * v * 0.5f, R(0.1f, 1.1f) * U);
        }
    }

    /// <summary>怪死了：蟲從身體裡炸出來，分給 streams 這幾股撲向下一隻（沒有就四散鑽土）。</summary>
    public void Burst(int host, int[] streams, int perStream)
    {
        var h = GetHost(host);
        if (h == null || !h.used || h.gone) return;
        h.gone = true; h.goneT = T;
        int k = streams != null ? streams.Length : 0, on = 0;
        for (int i = 0; i < _n; i++) if (_ho[i] == host && (_m[i] == M.Body || _m[i] == M.Ring)) on++;
        float scale = k > 0 ? _streams[streams[0]].scale : 1f;
        for (int add = Mathf.Max(20, perStream * k - on); add > 0; add--)   // 從體內再冒出一批：越吃越多
        {
            int b = Spawn(scale);
            if (b < 0) break;
            Vector2 p = Pick(h, 1f);
            _x[b] = h.feet.x + p.x * h.height; _y[b] = h.feet.y; _h[b] = p.y * h.height;
            _m[b] = M.Body; _ho[b] = host;
        }
        for (int i = 0; i < _n; i++)
        {
            if (_ho[i] != host || (_m[i] != M.Body && _m[i] != M.Ring)) continue;
            int to = k > 0 && R01() > 0.10f ? streams[(int)(R01() * k) % k] : -1;
            float a = R(0f, 6.2831853f), v = R(0.25f, 1.5f) * U, vx = Mathf.Cos(a) * v, vy = Mathf.Sin(a) * v * 0.5f;
            if (to >= 0)
            {
                var s = _streams[to];
                float f = R(0.4f, 1.5f) * U;
                vx = vx * 0.55f + s.dir.x * f; vy = vy * 0.55f + s.dir.y * f;
                s.left++;
                _s[i] = TideLen * s.scale * Mathf.Pow(R01(), 1.35f);
            }
            Fly(i, to, vx, vy, R(0.6f, 3.1f) * U * (1f - 0.25f * Mathf.Clamp01(_h[i] / h.height)));
        }
        for (int i = 0; i < 40 && _drops.Count < 260; i++)   // 血沫
        {
            Vector2 p = Pick(h, 1f);
            float a = R(0f, 6.2831853f), v = R(0.3f, 2.2f) * U;
            _drops.Add(new Drop { x = h.feet.x + p.x * h.height, y = h.feet.y, h = p.y * h.height, vx = Mathf.Cos(a) * v, vy = Mathf.Sin(a) * v * 0.25f, vh = R(0.3f, 2.8f) * U, r = R(0.005f, 0.016f) * U, blood = true });
        }
        _stains.Add(new Stain { x = h.feet.x, y = h.feet.y, t = T, h = h.height });
    }

    /// <summary>出手：腳前的地面裂開、土噴起來。</summary>
    public void Erupt(Vector2 at, float scale)
    {
        _holes.Add(new Hole { x = at.x, y = at.y, t = T, r = 0.30f * U * scale, d = 0.75f });
        for (int i = 0; i < 36 && _drops.Count < 260; i++)
            _drops.Add(new Drop { x = at.x + RN(0.12f) * U, y = at.y + RN(0.04f) * U, h = 0.05f, vx = RN(0.7f) * U, vy = RN(0.2f) * U, vh = R(1f, 2.9f) * U, r = R(0.004f, 0.012f) * U });
    }

    /// <summary>這隻怪身上還有幾隻蟲（畫面收尾用）。</summary>
    public bool HostBusy(int host)
    {
        for (int i = 0; i < _n; i++) if (_ho[i] == host) return true;
        for (int i = 0; i < _streams.Count; i++) if (_streams[i].used && _streams[i].host == host) return true;
        return false;
    }

    public void FreeHost(int host) { var h = GetHost(host); if (h != null) h.used = false; }

    public void Clear()
    {
        _n = 0;
        foreach (var s in _streams) s.used = false;
        foreach (var h in _hosts) h.used = false;
        _holes.Clear(); _drops.Clear(); _scars.Clear(); _stains.Clear();
        GroupCount = 0; Ground.count = 0;
    }

    // ───────────────────────── 蟲的生與滅 ─────────────────────────

    int Spawn(float scale)
    {
        if (_n >= Max) return -1;
        int i = _n++;
        bool big = R01() < 0.30f;
        int sp = (int)(R01() * 4f) & 3;
        _big[i] = big; _sp[i] = (byte)sp;
        _size[i] = (big ? R(0.25f, 0.36f) : R(0.13f, 0.19f)) / 300f * U * (sp == 0 ? 1.32f : sp == 1 ? 1.5f : sp == 2 ? 1.2f : 1.25f) * (0.7f + 0.3f * scale);
        _m[i] = M.Tide; _st[i] = -1; _ho[i] = -1;
        _x[i] = _y[i] = _h[i] = _vx[i] = _vy[i] = _vh[i] = _walk[i] = _hd[i] = _u[i] = _v[i] = _next[i] = _t2[i] = 0f;
        _s[i] = 0f;
        _w[i] = Mathf.Clamp(RN(0.50f), -1.7f, 1.7f);
        _hr[i] = big ? R(0.55f, 1f) : R01() * 0.85f;
        _ph[i] = R(0f, 4f); _w0[i] = R(0f, 6.28f); _w1[i] = R(0f, 6.28f); _fps[i] = R(15f, 20f);
        _born[i] = T; _rev[i] = 9999f; _dig[i] = 9999f;
        return i;
    }

    void Remove(int i)
    {
        int l = --_n;
        if (i == l) return;
        _m[i] = _m[l]; _sp[i] = _sp[l]; _big[i] = _big[l]; _st[i] = _st[l]; _ho[i] = _ho[l];
        _x[i] = _x[l]; _y[i] = _y[l]; _h[i] = _h[l]; _vx[i] = _vx[l]; _vy[i] = _vy[l]; _vh[i] = _vh[l];
        _s[i] = _s[l]; _w[i] = _w[l]; _hr[i] = _hr[l]; _size[i] = _size[l]; _ph[i] = _ph[l]; _walk[i] = _walk[l]; _hd[i] = _hd[l];
        _u[i] = _u[l]; _v[i] = _v[l]; _next[i] = _next[l]; _born[i] = _born[l]; _w0[i] = _w0[l]; _w1[i] = _w1[l]; _fps[i] = _fps[l];
        _t2[i] = _t2[l]; _rev[i] = _rev[l]; _dig[i] = _dig[l];
    }

    void Fly(int i, int stream, float vx, float vy, float vh)
    {
        LeaveStream(i);
        _m[i] = M.Air; _st[i] = stream; _ho[i] = -1;
        _vx[i] = vx; _vy[i] = vy; _vh[i] = vh; _h[i] = Mathf.Max(_h[i], 0.05f); _born[i] = T; _rev[i] = 9999f;
        _w[i] = Mathf.Clamp(RN(0.50f), -1.7f, 1.7f);
    }

    void Depart(int i, float wait)
    {
        LeaveStream(i);
        _m[i] = M.Leave; _ho[i] = -1; _t2[i] = T + R01() * wait; _w[i] = R(-Mathf.PI, Mathf.PI);
    }

    void LeaveStream(int i)
    {
        if (_m[i] != M.Tide && _m[i] != M.Air) return;
        int s = _st[i];
        if (s >= 0) _streams[s].left--;
        _st[i] = -1;
    }

    /// <summary>身上的一個點（相對腳底、除以身高）；top＝只挑這個高度以下的。</summary>
    Vector2 Pick(Host h, float top)
    {
        if (h.pts.Count == 0) FillDefaultBody(h);
        for (int k = 0; k < 6; k++) { var p = h.pts[(int)(R01() * h.pts.Count) % h.pts.Count]; if (p.y <= top) return p; }
        return new Vector2(R(-0.12f, 0.12f), R(0f, Mathf.Max(0.05f, top)));
    }

    // ───────────────────────── 每幀 ─────────────────────────

    /// <summary>路徑上走了 l 的那一點與前進方向。</summary>
    static Vector2 At(Stream s, float l, out Vector2 dir)
    {
        int n = s.c.Count;
        dir = s.dir;
        if (n < 2 || l <= 0f) { if (n > 1) dir = (s.p[1] - s.p[0]).normalized; return s.p[0]; }
        if (l >= s.c[n - 1]) return s.p[n - 1];
        int a = 0, b = n - 1;
        while (b - a > 1) { int m = (a + b) >> 1; if (s.c[m] <= l) a = m; else b = m; }
        int d0 = Mathf.Max(0, a - 2), d1 = Mathf.Min(n - 1, b + 1);   // 方向取前後幾點，轉彎才平順
        Vector2 d = s.p[d1] - s.p[d0];
        if (d.sqrMagnitude > 1e-6f) dir = d.normalized;
        return Vector2.Lerp(s.p[a], s.p[b], (l - s.c[a]) / Mathf.Max(1e-5f, s.c[b] - s.c[a]));
    }

    public void Step(float dt)
    {
        if (dt <= 0f) return;
        T += dt;
        float t = T;
        foreach (var s in _streams)
        {
            if (!s.used) continue;
            if (s.ended) { s.len += s.speed * dt; if (s.left <= 0) s.used = false; }
        }

        for (int i = _n - 1; i >= 0; i--)
        {
            float ox = _x[i], oy = _y[i], oh = _h[i], tx = ox, ty = oy, th = oh, k = 14f;
            M mode = _m[i];
            if (mode == M.Tide)
            {
                var s = _st[i] >= 0 ? _streams[_st[i]] : null;
                if (s == null) { Depart(i, 0.5f); continue; }
                if (t < s.t0) { if (_rev[i] < 0f) continue; }
                float aw = Mathf.Abs(_w[i]), sc = s.scale, jit = _w1[i] * 7.3f;
                float off = _s[i] + sc * U * (0.10f + 0.10f * Mathf.Sin(2.1f * t + _w0[i]) + 0.42f * Mathf.Pow(aw, 1.5f) + 0.20f * (jit - Mathf.Floor(jit)) * (jit - Mathf.Floor(jit)));
                float l = s.len - off, f = Mathf.Clamp01(_s[i] / (TideLen * sc));
                float wid = TideWid * sc * (0.55f + 0.75f * SS(0f, 0.16f, f)) * (1f - 0.62f * SS(0.35f, 1f, f));
                float w = (_w[i] + 0.16f * Mathf.Sin(5.3f * t + _w1[i])) * wid * (s.fromBody ? 1f : SS(0f, 0.35f * U, l));
                Vector2 p = At(s, l, out Vector2 d);
                float gz = d.y / Squash, gl = Mathf.Sqrt(d.x * d.x + gz * gz) + 1e-5f;   // 地面上的前進方向（把壓扁還原）→ 垂直方向再壓回來
                tx = p.x - gz / gl * w;
                ty = p.y + d.x / gl * w * Squash;
                float q = (f - 0.13f) / 0.13f, crest = Mathf.Exp(-q * q) * Mathf.Clamp01(1f - 0.6f * aw);   // 浪頭鼓起
                float hop = Mathf.Max(0f, Mathf.Sin(t * (3.2f + _w1[i] * 0.35f) + _w0[i])); hop *= hop; hop = hop * hop * hop * (_hr[i] > 0.45f ? 0.26f : 0f);
                th = U * sc * (0.44f * crest * _hr[i] + 0.07f * _hr[i] + hop * (1f - f * 0.6f)) * SS(0f, 0.4f * U, l);
                k = 20f;
                if (_rev[i] < 0f)
                {
                    if (l <= 0f) continue;
                    _rev[i] = 0f; ox = tx; oy = ty; oh = 0f; th = 0f;   // 從土裡冒出來
                    if (_big[i] && _holes.Count < 90 && R01() < 0.25f) _holes.Add(new Hole { x = tx, y = ty, t = t, r = 0.045f * U, d = 0.5f });
                }
                if (s.ended && l >= s.endLen - 0.16f * U) Arrive(i, s);
            }
            else if (mode == M.Body || mode == M.Ring)
            {
                var h = GetHost(_ho[i]);
                if (h == null || h.gone) { Depart(i, 0.4f); }
                else if (mode == M.Body)
                {
                    if (t >= _next[i])
                    {
                        float c = (t - h.hitT) / Mathf.Max(0.3f, Mathf.Min(0.7f, h.duration * 0.35f)), top = Mathf.Clamp(0.15f + c, 0.1f, 1f);
                        Vector2 best = Pick(h, top);
                        float want = _v[i] + (c < 1f ? 0.18f : 0f), bd = 1e9f;
                        if (c < 1f) for (int q = 0; q < 5; q++)   // 往上蔓延時挑近的點，爬滿後隨便爬
                        {
                            Vector2 g = Pick(h, top);
                            float dd = Mathf.Abs(g.x - _u[i]) + Mathf.Abs(g.y - want);
                            if (dd < bd) { bd = dd; best = g; }
                        }
                        _u[i] = best.x; _v[i] = best.y; _next[i] = t + R(0.10f, 0.32f);
                    }
                    tx = h.feet.x + _u[i] * h.height; ty = h.feet.y; th = _v[i] * h.height; k = 13f;
                }
                else
                {
                    float an = _w0[i] + t * (1.5f + _hr[i]) * (_w1[i] > 3.14f ? 1f : -1f), r = (0.26f + 0.42f * _hr[i]) * Mathf.Min(U, h.height * 1.25f);
                    tx = h.feet.x + r * Mathf.Cos(an); ty = h.feet.y + r * Mathf.Sin(an) * Squash; th = 0f; k = 9f;
                }
            }

            mode = _m[i];
            float nx, ny, nh;
            if (mode == M.Air)
            {
                _vh[i] -= Gravity * dt;
                nx = ox + _vx[i] * dt; ny = oy + _vy[i] * dt; nh = oh + _vh[i] * dt;
                if (nh <= 0f && _vh[i] < 0f)
                {
                    nh = 0f;
                    if (_st[i] >= 0 && _streams[_st[i]].used) _m[i] = M.Tide;
                    else Depart(i, 0.55f);
                }
            }
            else
            {
                if (mode == M.Leave)   // 四散小跑，然後鑽回土裡
                {
                    float an = _w[i] + 0.6f * Mathf.Sin(3f * t + _w0[i]);
                    tx = ox + Mathf.Cos(an) * 0.09f * U; ty = oy + Mathf.Sin(an) * 0.05f * U; th = 0f;
                    k = t < _t2[i] + 0.05f ? 9f : 0.4f;
                    if (t >= _t2[i])
                    {
                        if (_dig[i] > 999f) { _dig[i] = 200f; if (_big[i] && _holes.Count < 90) _holes.Add(new Hole { x = ox, y = oy, t = t, r = 0.045f * U, d = 0.5f }); }
                        _dig[i] -= 560f * dt;
                        if (_dig[i] < -230f) { Remove(i); continue; }
                    }
                }
                float g = 1f - Mathf.Exp(-k * dt), inv = 1f / dt;
                nx = ox + (tx - ox) * g; ny = oy + (ty - oy) * g; nh = oh + (th - oh) * g;
                _vx[i] = (nx - ox) * inv; _vy[i] = (ny - oy) * inv; _vh[i] = (nh - oh) * inv;
            }
            _x[i] = nx; _y[i] = ny; _h[i] = nh;
            bool body = mode == M.Body;
            float ddx = nx - ox, ddy = body ? ny + nh - oy - oh : ny - oy, dist = Mathf.Sqrt(ddx * ddx + ddy * ddy);
            _walk[i] += Mathf.Min(dist / (Stride * _size[i]), 7.5f * dt);
            if (_rev[i] < 999f) _rev[i] += dist / _size[i];
            if (dist > 0.12f * dt) _hd[i] += Wrap(Mathf.Atan2(-ddy, ddx) - _hd[i]) * (1f - Mathf.Exp(-16f * dt));   // 朝向（畫面角度、y 朝下）
        }

        for (int i = _drops.Count - 1; i >= 0; i--)
        {
            var d = _drops[i];
            d.vh -= 9.5f * U * dt; d.x += d.vx * dt; d.y += d.vy * dt; d.h += d.vh * dt;
            if (d.h < 0f) _drops.RemoveAt(i); else _drops[i] = d;
        }
        for (int i = _holes.Count - 1; i >= 0; i--) if (t - _holes[i].t > _holes[i].d + 0.4f) _holes.RemoveAt(i);
        for (int i = _scars.Count - 1; i >= 0; i--) if (t - _scars[i].t > 2.2f) _scars.RemoveAt(i);
        for (int i = _stains.Count - 1; i >= 0; i--) if (t - _stains[i].t > 5f) _stains.RemoveAt(i);
    }

    /// <summary>跑到底了：有怪就爬上去（太多就圍在腳邊或離開），沒有就離開。</summary>
    void Arrive(int i, Stream s)
    {
        var h = GetHost(s.host);
        if (h == null || !h.used || h.gone) { Depart(i, 0.45f); return; }
        int on = 0, ring = 0;
        for (int j = 0; j < _n; j++) if (_ho[j] == s.host) { if (_m[j] == M.Body) on++; else if (_m[j] == M.Ring) ring++; }
        if (R01() < (on < BodyMax ? 0.85f : 0.10f)) { LeaveStream(i); _m[i] = M.Body; _ho[i] = s.host; _u[i] = (_x[i] - h.feet.x) / h.height; _v[i] = 0f; _next[i] = 0f; }
        else if (ring < RingMax) { LeaveStream(i); _m[i] = M.Ring; _ho[i] = s.host; }
        else Depart(i, 0.35f);
    }

    // ───────────────────────── 組方片 ─────────────────────────

    public void Build()
    {
        GroupCount = 0;
        BuildGround();

        // 身上的蟲：每隻怪前後各一批，小的先畫、大的在上面
        for (int h = 0; h < _hosts.Count; h++)
        {
            if (!_hosts[h].used) continue;
            int n = 0;
            for (int i = 0; i < _n; i++) if (_m[i] == M.Body && _ho[i] == h) { _key[n] = _size[i]; _idx[n++] = i; }
            if (n == 0) continue;
            Array.Sort(_key, _idx, 0, n);
            Group front = null, back = null;
            for (int j = 0; j < n; j++)
            {
                bool b = j % 5 == 0;
                if (b) Bug((back ??= Next(h, true, 0f)).quads, _idx[j]); else Bug((front ??= Next(h, false, 0f)).quads, _idx[j]);
            }
        }

        // 地上與空中的：由遠到近排好，每 BinH 一批（排序層跟著 y 走，才會跟角色、怪、地上物正確遮擋）
        int m = 0;
        for (int i = 0; i < _n; i++) if (_m[i] != M.Body && _rev[i] >= 0f) { _key[m] = -_y[i] + 0.16f * U * _hr[i] * 0.4f; _idx[m++] = i; }
        Array.Sort(_key, _idx, 0, m);
        Group g = null;
        int bin = int.MinValue;
        for (int j = 0; j < m; j++)
        {
            int b = Mathf.FloorToInt(_key[j] / BinH);
            if (g == null || b != bin || g.quads.count >= GroupQuads - 1) { bin = b; g = Next(-1, false, -(b + 0.5f) * BinH); }
            int i = _idx[j];
            if (_m[i] == M.Air && (_big[i] || i % 3 == 0)) Trail(g.quads, i);
            Bug(g.quads, i);
        }
        foreach (var d in _drops)   // 土粒與血沫：跟最前面那批一起
        {
            if (g == null) g = Next(-1, false, d.y);
            g.quads.Box(d.x, d.y + d.h, d.r, d.r, 1f, d.blood ? 7f : BloodlineSwarmSim.TypeDirt, new Vector4(1f, 1f, 0f, 0f));
        }
    }

    Group Next(int host, bool back, float y)
    {
        if (GroupCount == Groups.Count) Groups.Add(new Group());
        var g = Groups[GroupCount++];
        g.quads.count = 0; g.host = host; g.back = back; g.y = y;
        return g;
    }

    void BuildGround()
    {
        var q = Ground;
        q.count = 0;
        const float E = 1.7f;
        foreach (var s in _scars) { float u = T - s.t; q.Box(s.x, s.y, 0.30f * U * s.r, 0.15f * U * s.r, E, BloodlineSwarmSim.TypeShadow, new Vector4(1f, 0.17f * SS(0f, 0.15f, u) * (1f - SS(0.9f, 2.2f, u)), 0f, 0f)); }
        foreach (var s in _stains) { float u = T - s.t, r = SS(0f, 0.12f, u) * s.h + 0.02f; q.Box(s.x, s.y, 0.42f * r, 0.17f * r, E, BloodlineSwarmSim.TypeShadow, new Vector4(1f, 0.62f * (1f - SS(3f, 5f, u)), 0f, 0f)); }
        foreach (var h in _holes) { float u = T - h.t; q.Box(h.x, h.y, h.r * E, h.r * E * 0.55f, E, BloodlineSwarmSim.TypeHole, new Vector4(1f, 0.9f * SS(0f, 0.09f, u) * (1f - SS(h.d * 0.6f, h.d + 0.4f, u)), 0f, 0f)); }
        foreach (var s in _streams)   // 浪頭的橘光照地
            if (s.used && !s.ended && T >= s.t0)
            {
                Vector2 p = s.p[s.p.Count - 1] - s.dir * (0.25f * U);
                q.Box(p.x, p.y, 0.95f * U * s.scale, 0.42f * U * s.scale, E, 6f, new Vector4(1f, 0.055f * SS(0f, 0.2f, T - s.t0), 0f, 0f));
            }
        foreach (var h in _hosts)
        {
            if (!h.used) continue;
            float k = h.gone ? 1f - SS(0f, 0.35f, T - h.goneT) : 1f;
            if (k > 0.01f) q.Box(h.feet.x, h.feet.y, 0.9f * h.height, 0.4f * h.height, E, 6f, new Vector4(1f, 0.07f * SS(0f, 0.3f, T - h.hitT) * k, 0f, 0f));
        }
        for (int i = 0; i < _n; i++)
        {
            if (_m[i] == M.Body || _rev[i] < 0f || _dig[i] < 60f) continue;
            float r = _size[i] * 150f * E;
            q.Box(_x[i], _y[i] - _size[i] * 18f, r * 0.85f, r * 0.62f, E, BloodlineSwarmSim.TypeShadow, new Vector4(1f, 0.42f * Mathf.Clamp(1f - _h[i] * 1.2f / U, 0.25f, 1f), 0f, 0f));
        }
    }

    void Bug(BloodlineSwarmSim.Quads q, int i)
    {
        M m = _m[i];
        bool big = _big[i], body = m == M.Body, air = m == M.Air || (m == M.Tide && _h[i] > 0.16f * U && Mathf.Abs(_vh[i]) > 0.35f * U);
        float s = _size[i], crest = m == M.Tide ? Mathf.Clamp01(_h[i] / (0.25f * U)) : 0f;
        float shade = (big ? 1f : body ? 0.55f : 0.36f) * (body ? 0.9f : 0.42f + 0.58f * Mathf.Pow(_hr[i], 1.5f)) * (0.80f + 0.45f * crest);
        float glow = (big ? 0.7f : 0.8f) + (body ? 0.4f : 0f) + (m == M.Air ? 0.9f : 0f), x = _x[i], y = _y[i] + _h[i];
        if (air)
        {
            int fr = (int)(T * _fps[i] + _ph[i]), f = big ? fr & 3 : (fr & 1) * 2;
            float vx = _vx[i], fl = vx < 0f ? -1f : 1f, a = Mathf.Clamp(Mathf.Atan2(-(_vy[i] + _vh[i]), Mathf.Max(Mathf.Abs(vx), 0.4f * U)), -1f, 1f) * fl, c = Mathf.Cos(a) * s, n = Mathf.Sin(a) * s;
            Put(q, Frames[_sp[i]][f], x, y, c * fl, -n, n * fl, c, shade, glow, 9999f, 9999f);
            return;
        }
        float ss = s * 1.04f, sq = body ? 0.92f : BodySquash, p = Mathf.Atan2(Mathf.Sin(_hd[i]) / sq, Mathf.Cos(_hd[i])), co = Mathf.Cos(p) * ss, si = Mathf.Sin(p) * ss;
        int w = 4 + (int)(Mathf.Repeat(_walk[i] + _ph[i], 1f) * 12f) % 12;
        Put(q, Frames[_sp[i]][w], x, y + (body ? 0f : s * 22f), co, -si, si * sq, co * sq, shade, glow, _rev[i], _dig[i]);
    }

    /// <summary>放一隻蟲。reveal＝從頭往後露出多長（爬出土）、dig＝還剩多少在外面（頭先鑽進去）。</summary>
    static void Put(BloodlineSwarmSim.Quads q, in BloodlineSwarmSim.Frame f, float x, float y, float a, float b, float c, float d, float shade, float glow, float reveal, float dig)
    {
        if (q.count >= q.Max) return;
        int i = q.count++ * 4;
        var data = new Vector4(shade, 1f, glow, 0f);
        for (int k = 0; k < 4; k++)
        {
            float kx = k == 1 || k == 2 ? 1f : 0f, ky = k >= 2 ? 1f : 0f, lx = f.rect.x + f.rect.z * kx, ly = f.rect.y + f.rect.w * ky;
            float clip = dig < 999f ? (dig - lx) / 6f + 1f : reveal < 400f ? (lx + reveal) / 6f + 1f : 1f;
            q.v[i + k].pos = new Vector3(x + a * lx + b * ly, y - c * lx - d * ly);
            q.v[i + k].a = new Vector4(f.uv.x + f.uv.z * kx, f.uv.y + f.uv.w * ky, BloodlineSwarmSim.TypeBug, clip);
            q.v[i + k].b = data;
        }
    }

    void Trail(BloodlineSwarmSim.Quads q, int i)
    {
        if (q.count >= q.Max) return;
        float vx = _vx[i], vy = _vy[i] + _vh[i], v = Mathf.Sqrt(vx * vx + vy * vy) + 1e-4f, l = Mathf.Min(v * 0.10f, (T - _born[i]) * v), hw = (_big[i] ? 0.036f : 0.024f) * U;
        float x = _x[i], y = _y[i] + _h[i], nx = -vy / v * hw, ny = vx / v * hw, x1 = x - vx / v * l, y1 = y - vy / v * l;
        const float G = 0.20f;
        int k = q.count++ * 4;
        q.v[k].pos = new Vector3(x + nx, y + ny); q.v[k + 1].pos = new Vector3(x1 + nx, y1 + ny); q.v[k + 2].pos = new Vector3(x1 - nx, y1 - ny); q.v[k + 3].pos = new Vector3(x - nx, y - ny);
        q.v[k].a = q.v[k + 1].a = new Vector4(1f, 0f, BloodlineSwarmSim.TypeTrail, 1f);
        q.v[k + 2].a = q.v[k + 3].a = new Vector4(-1f, 0f, BloodlineSwarmSim.TypeTrail, 1f);
        q.v[k].b = q.v[k + 3].b = new Vector4(G, 0f, 0f, 0f);
        q.v[k + 1].b = q.v[k + 2].b = Vector4.zero;
    }
}
