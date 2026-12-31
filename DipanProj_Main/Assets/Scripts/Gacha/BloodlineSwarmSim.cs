using System;
using UnityEngine;

/// <summary>
/// 「蟲龍捲」的計算核心（<see cref="BloodlineSwarm"/> 用）：880 隻異形蟲從土裡鑽出、爬向中心、起飛盤升、脫隊飛走，每幀算出要畫的方片。
/// 只做數學、不碰 Unity 物件，所以能在 Unity 外直接跑同一份程式驗證（tools/art/bloodline_Swarmborn/fx/）。
///
/// 座標：長度一律以**角色身高 = 1**、原點＝腳底；x 右、z 深度（正＝往鏡頭＝畫面下方）、y 高度。畫面位置＝(x, y − z × <see cref="Squash"/>)。
/// 蟲的圖以「身長 340、中心在原點、頭朝 +x、y 朝下」為單位，<c>_size</c> 是一單位等於幾個身高。
/// 時間軸（秒）：0.7 開始鑽出 → 2.7 起飛 → 4.5 包滿 → 5.7 開始由上往下脫隊 → 約 9.9 飛光。
/// 數字是作者核准的預覽（TempImage/remake_Swarmborn_fx/out/sim4.py）搬過來的，改動請對照那支。
/// </summary>
public sealed class BloodlineSwarmSim
{
    public const float TOn = 0.7f, TUp = 2.7f, TFull = 4.5f, TRel = 5.7f, TMax = 10.6f;
    public const float Squash = 0.40f;          // 地面的俯視壓扁
    public const float ColumnH = 1.55f;         // 蟲柱高度
    const float BodySquash = 0.66f;             // 俯視蟲身的壓扁
    const float Stride = 205f;                  // 一輪步態走多遠（圖單位）
    const int WalkFrames = 12, PathN = 64;
    public const int Big = 120, Small = 760, Count = Big + Small;
    const int Flows = 8;                        // 散場分幾股
    const float TrailTime = 0.17f;
    const int HistN = 8;

    /// <summary>方片種類（shader 用）：0 蟲、1 拖尾、2 影子、3 土洞、4 土粒、5 蟲霧。</summary>
    public const float TypeBug = 0f, TypeTrail = 1f, TypeShadow = 2f, TypeHole = 3f, TypeDirt = 4f, TypeHaze = 5f;

    /// <summary>一格圖：圖集 uv（左、上、寬、高；v 已翻成由下往上，高為負）與在蟲座標裡的範圍（左、上、寬、高）。</summary>
    public struct Frame { public Vector4 uv, rect; }

    /// <summary>頂點格式：位置＋兩組資料（意思見 BloodlineSwarm.shader）。直接整塊送進頂點緩衝，欄位順序不能動。</summary>
    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    public struct Vertex { public Vector3 pos; public Vector4 a, b; }

    /// <summary>一批方片（每個 4 頂點，順序：左上、右上、右下、左下）。</summary>
    public sealed class Quads
    {
        public readonly Vertex[] v;
        public int count;
        public Quads(int max) { v = new Vertex[max * 4]; }
        public int Max => v.Length / 4;

        /// <summary>軸向對齊的方片：a.xy ＝ −ext～+ext（中心為 0，y 朝上）。</summary>
        public void Box(float x, float y, float hx, float hy, float ext, float type, Vector4 data)
        {
            if (count >= Max) return;
            int i = count++ * 4;
            v[i].pos = new Vector3(x - hx, y + hy); v[i + 1].pos = new Vector3(x + hx, y + hy);
            v[i + 2].pos = new Vector3(x + hx, y - hy); v[i + 3].pos = new Vector3(x - hx, y - hy);
            v[i].a = new Vector4(-ext, ext, type, 1f); v[i + 1].a = new Vector4(ext, ext, type, 1f);
            v[i + 2].a = new Vector4(ext, -ext, type, 1f); v[i + 3].a = new Vector4(-ext, -ext, type, 1f);
            v[i].b = v[i + 1].b = v[i + 2].b = v[i + 3].b = data;
        }
    }

    public readonly Quads Ground = new Quads(Count * 2 + Big * 7);          // 土洞、影子、土粒
    public readonly Quads Back = new Quads(Count + 1 + (Big + Small / 3 + 1) * (HistN + 1));   // 角色後面
    public readonly Quads Front = new Quads(Count + 1 + (Big + Small / 3 + 1) * (HistN + 1));  // 角色前面

    /// <summary>圖格：[蟲 0~3][0~3 側飛、4~15 爬行、16~18 俯視飛]。</summary>
    public Frame[][] Frames;

    // ── 給 shader 與受光用（Step 之後讀）──
    public float T { get; private set; }
    public float Spin { get; private set; }
    public float Live { get; private set; }     // 蟲柱的存在感 0~1
    public float Pulse { get; private set; }    // 橘光呼吸
    public float HazeAmount { get; private set; }
    public float HazeTop { get; private set; }
    public bool Done { get; private set; }
    public bool Ready => _prep >= Count;

    enum S : byte { Wait, Crawl, Orbit, Fly, Dead }

    readonly S[] _st = new S[Count];
    readonly byte[] _sp = new byte[Count];
    readonly bool[] _lone = new bool[Count];
    readonly int[] _fk = new int[Count];
    readonly float[] _hs = new float[Count], _size = new float[Count], _phi0 = new float[Count], _rj = new float[Count], _yj = new float[Count],
        _ta = new float[Count], _tau = new float[Count], _te = new float[Count], _tr = new float[Count], _reach = new float[Count],
        _fps = new float[Count], _ph = new float[Count], _gz = new float[Count], _spd = new float[Count], _climb = new float[Count],
        _lane = new float[Count], _laneH = new float[Count], _w1 = new float[Count], _w2 = new float[Count];
    readonly float[,] _wob = new float[Count, 6];
    readonly float[] _px = new float[Count * PathN], _pz = new float[Count * PathN], _pd = new float[Count * PathN], _ph2 = new float[Count * PathN];
    readonly Vector3[] _P = new Vector3[Count], _V = new Vector3[Count], _J = new Vector3[Count];   // 飛走：位置、速度、抖動（x、高度、z）
    // 這一幀的畫面狀態
    readonly float[] _sx = new float[Count], _sy = new float[Count], _sz = new float[Count], _vx = new float[Count], _vy = new float[Count], _v3 = new float[Count];
    readonly float[] _key = new float[Count];
    readonly int[] _idx = new int[Count];
    readonly float[,] _hx = new float[HistN, Count], _hy = new float[HistN, Count];   // 拖尾用的歷史位置（環狀）
    readonly float[] _ht = new float[HistN];
    int _hn;
    int _prep = Count;
    float _rush = -1f;
    uint _rng = 1u;

    // ───────────────────────── 小工具 ─────────────────────────

    float R01() { _rng ^= _rng << 13; _rng ^= _rng >> 17; _rng ^= _rng << 5; return (_rng & 0xFFFFFF) / 16777216f; }
    float R(float a, float b) => a + (b - a) * R01();
    float RN(float s) => s * Mathf.Sqrt(-2f * Mathf.Log(1f - R01())) * Mathf.Cos(6.2831853f * R01());
    static float SS(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3f - 2f * t); }
    static float Wrap(float a) => Mathf.Repeat(a + Mathf.PI, 6.2831853f) - Mathf.PI;
    static float Rad(float h) => 0.375f + 0.03f * h + 0.40f * h * h;

    // 盤旋累積角度（轉速：起步慢 → 包滿最快 → 散場放慢）；1/120 秒一格
    static readonly float[] SpinTab = BuildSpin();
    static float[] BuildSpin()
    {
        var a = new float[(int)(TMax * 120f) + 4];
        float s = 0f;
        for (int i = 0; i < a.Length; i++)
        {
            float t = i / 120f;
            s += (1.2f + 4.3f * SS(TOn + 0.8f, TFull, t) + 2.2f * SS(TFull + 0.1f, TRel - 0.2f, t) - 3f * SS(TRel - 0.1f, TRel + 0.9f, t)) / 120f;
            a[i] = s;
        }
        return a;
    }
    static float SpinAt(float t)
    {
        float f = Mathf.Clamp(t * 120f, 0f, SpinTab.Length - 1.001f);
        int i = (int)f;
        return Mathf.Lerp(SpinTab[i], SpinTab[i + 1], f - i);
    }

    /// <summary>盤旋中的位置：x、高度、z。</summary>
    Vector3 Orbit(int i, float t, float spin)
    {
        float th = _phi0[i] - spin, h = _hs[i] * SS(0f, 1f, (t - _ta[i]) / _tau[i]);
        float r = Rad(h) * _rj[i] * (1f + 0.035f * Mathf.Sin(3.1f * t + _wob[i, 0]));
        float ax = 0.30f * h * h;   // 風柱扭動
        return new Vector3(
            ax * Mathf.Sin(2.6f * h - 3f * t) + r * Mathf.Cos(th),
            h * ColumnH + _yj[i] * (_hs[i] > 1e-4f ? h / _hs[i] : 0f) + 0.05f * Mathf.Min(1f, (t - _ta[i]) * 5f) + 0.022f * Mathf.Sin(4.3f * t + _wob[i, 1]),
            ax * 0.8f * Mathf.Cos(2.2f * h - 2.3f * t) + r * Mathf.Sin(th));
    }

    // ───────────────────────── 準備一場（每場都不一樣）─────────────────────────

    /// <summary>抽好每隻蟲的個性、散場分股與蟲種。爬行路線較花時間，之後用 <see cref="PrepareStep"/> 分幾幀算。</summary>
    public void Prepare(uint seed)
    {
        _rng = seed | 1u;
        for (int k = 0; k < 8; k++) R01();
        for (int i = 0; i < Count; i++)
        {
            bool big = i < Big;
            float hs = Mathf.Pow(big ? (i + R01()) / Big : (i - Big + R01()) / Small, 1.12f);
            _hs[i] = hs;
            _size[i] = (big ? R(0.17f, 0.225f) : R(0.075f, 0.115f)) / 300f;
            bool loose = R01() < 0.20f;   // 兩成不守螺旋帶，免得像彈簧
            _phi0[i] = 5.969f * hs + (int)(R01() * 3f) * 2.0943951f + RN(0.27f) + (loose ? R(-Mathf.PI, Mathf.PI) : 0f);
            float top = Mathf.Clamp01((hs - 0.62f) / 0.38f);
            _rj[i] = (1f + RN(0.07f)) * (loose ? R(0.93f, 1.16f) : 1f) * (1f + top * R(-0.30f, 0.34f));
            _yj[i] = top * RN(0.13f) * ColumnH;
            _ta[i] = TUp + (TFull - TUp) * Mathf.Pow(hs, 0.8f) * R(0.75f, 1f) - 0.1f;
            _tau[i] = Mathf.Max(0.3f, 0.95f * hs);
            for (int k = 0; k < 6; k++) _wob[i, k] = R(0f, 6.28f);
            _fps[i] = R(15f, 20f);
            _ph[i] = R(0f, 4f);
            _te[i] = Mathf.Max(_ta[i] - R(0.95f, 2f) * (big ? 1f : 0.92f), TOn + R01() * 0.45f);
            _reach[i] = R(0.95f, 2.35f);
            _lone[i] = R01() < 0.10f;
            _spd[i] = R(2.5f, 3.7f) * (big ? 0.92f : 1f);
            _lane[i] = RN(0.17f);
            _laneH[i] = RN(0.13f);
            _w1[i] = R(7f, 12f);
            _w2[i] = R(13f, 21f);
            _st[i] = S.Wait;
        }

        // 脫隊時刻：由上往下
        float hMax = 0.01f;
        for (int i = 0; i < Count; i++) hMax = Mathf.Max(hMax, _hs[i] * ColumnH + _yj[i]);
        for (int i = 0; i < Count; i++)
            _tr[i] = TRel + 1.45f * Mathf.Pow(Mathf.Clamp01(1f - Mathf.Max(0f, _hs[i] * ColumnH + _yj[i]) / hMax), 0.9f) + R01() * 0.30f;

        // 八股蟲流：每隻挑脫隊時最順路的一股
        var dir = new float[Flows];
        var rise = new float[Flows];
        var num = new float[Flows];
        for (int f = 0; f < Flows; f++) { dir[f] = Mathf.Repeat((f + R(-0.28f, 0.28f)) / Flows * 6.2831853f, 6.2831853f); rise[f] = R(0.22f, 0.80f); }
        Array.Sort(dir);
        for (int i = 0; i < Count; i++)
        {
            Vector3 d = Orbit(i, _tr[i] + 0.01f, SpinAt(_tr[i] + 0.01f)) - Orbit(i, _tr[i], SpinAt(_tr[i]));
            float az = Mathf.Atan2(d.z, d.x) - 0.35f, best = 1e9f;
            for (int f = 0; f < Flows; f++)
            {
                float c = Mathf.Abs(Wrap(dir[f] - az)) + RN(0.22f);
                if (c < best) { best = c; _fk[i] = f; }
            }
            num[_fk[i]]++;
            _gz[i] = _lone[i] ? R(0f, 6.2831853f) : dir[_fk[i]] + RN(0.05f);
            _climb[i] = (_lone[i] ? R(-0.05f, 0.9f) : rise[_fk[i]] + RN(0.12f)) * 1.05f;
        }

        // 每股一種蟲：對面兩股同種、相鄰必不同種；24 種排法挑四種蟲露臉面積最平均的
        int p0 = 0, p1 = 1, p2 = 2, p3 = 3;
        float bestDev = 1e9f;
        for (int a = 0; a < 4; a++) for (int b = 0; b < 4; b++) for (int c = 0; c < 4; c++)
        {
            if (a == b || a == c || b == c) continue;
            int e = 6 - a - b - c;
            float A = (num[0] + num[4]) * Area(a), B = (num[1] + num[5]) * Area(b), C = (num[2] + num[6]) * Area(c), D = (num[3] + num[7]) * Area(e);
            float m = (A + B + C + D) * 0.25f, dev = Mathf.Abs(A - m) + Mathf.Abs(B - m) + Mathf.Abs(C - m) + Mathf.Abs(D - m);
            if (dev < bestDev) { bestDev = dev; p0 = a; p1 = b; p2 = c; p3 = e; }
        }
        for (int i = 0; i < Count; i++)
        {
            int q = _fk[i] & 3;
            _sp[i] = (byte)(_lone[i] ? (int)(R01() * 4f) & 3 : q == 0 ? p0 : q == 1 ? p1 : q == 2 ? p2 : p3);
            _size[i] *= SpeciesSize(_sp[i]);
        }
        _prep = 0;
    }

    /// <summary>四種蟲的大小倍率：鐮顎蟲、百節蟲（細長，放大）、裂口蟲、魟形蟲。</summary>
    static float SpeciesSize(int s) => s == 0 ? 1.32f : s == 1 ? 1.5f : s == 2 ? 1.2f : 1.25f;
    static float Area(int s) => SpeciesSize(s) * SpeciesSize(s);

    /// <summary>算 n 隻的爬行路線：走走停停、彎彎曲曲，走完剛好接上起飛點。</summary>
    public void PrepareStep(int n)
    {
        for (; n > 0 && _prep < Count; n--) Path(_prep++);
    }

    void Path(int i)
    {
        int o = i * PathN;
        float dur = _ta[i] - _te[i], w0 = R(5f, 9f);
        for (int k = 0; k < PathN; k++) _pd[o + k] = 1f;
        for (float c = R(0.15f, 0.5f); c < dur - 0.12f; c += R(0.26f, 0.62f))   // 停頓：急停急走
        {
            float w = R(0.05f, 0.12f);
            for (int k = 0; k < PathN; k++) { float q = (dur * k / (PathN - 1) - c) / w; q *= q; if (q < 4f) _pd[o + k] *= 1f - 0.93f * Mathf.Exp(-q * q); }
        }
        float sum = 0f, first = 0f;
        for (int k = 0; k < PathN; k++)
        {
            float q = Mathf.Sin(dur * k / (PathN - 1) * w0 + _wob[i, 2]);
            sum += _pd[o + k] * (0.75f + 0.25f * q * q) * (k < 1 ? 0.4f : 1f);
            if (k == 0) first = sum;
            _pd[o + k] = sum;
        }
        float amp = R(0.06f, 0.17f), turn = R(-1.05f, 1.75f), wave = 6.2831853f * R(1.1f, 2.3f), r1 = Rad(0f) * _rj[i], th1 = _phi0[i] - SpinAt(_ta[i]);
        for (int k = 0; k < PathN; k++)
        {
            float s = (_pd[o + k] - first) / (sum - first);
            float r = _reach[i] + (r1 - _reach[i]) * s;
            float th = th1 + (1f - s) * turn + amp * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.PI * s)), 0.7f) * Mathf.Sin(wave * s + _wob[i, 3]);
            _px[o + k] = r * Mathf.Cos(th);
            _pz[o + k] = r * Mathf.Sin(th);
        }
        float dist = 0f, prev = 0f;
        for (int k = 0; k < PathN; k++)
        {
            if (k > 0) { float dx = _px[o + k] - _px[o + k - 1], dz = _pz[o + k] - _pz[o + k - 1]; dist += Mathf.Sqrt(dx * dx + dz * dz); }
            _pd[o + k] = dist;
            int a = o + Mathf.Max(0, k - 2), b = o + Mathf.Min(PathN - 1, k + 2);
            float hd = Mathf.Atan2(_pz[b] - _pz[a], _px[b] - _px[a]);
            prev = k == 0 ? hd : prev + Wrap(hd - prev);
            _ph2[o + k] = prev;
        }
    }

    // ───────────────────────── 演出 ─────────────────────────

    public void Begin()
    {
        PrepareStep(Count);
        T = TOn;
        Done = false;
        _rush = -1f;
        _hn = 0;
        for (int i = 0; i < Count; i++) _st[i] = S.Wait;
    }

    /// <summary>被打斷：在土裡的不出來了，其他全部立刻往外飛散（約一秒內散光）。</summary>
    public void Scatter()
    {
        if (_rush >= 0f) return;
        _rush = T;
        for (int i = 0; i < Count; i++)
        {
            if (_st[i] == S.Wait) _st[i] = S.Dead;
            else if (_st[i] != S.Fly) _tr[i] = T + R01() * 0.16f;
        }
    }

    public void Step(float dt)
    {
        T += dt;
        float t = T, spin = SpinAt(t), spin2 = SpinAt(t + 0.015f);
        Spin = spin;
        float calm = _rush < 0f ? 1f : 1f - SS(0f, 0.3f, t - _rush);
        Live = SS(TUp, TFull, t) * (1f - SS(TRel + 0.2f, TRel + 1.6f, t)) * calm;
        Pulse = (0.35f + 0.65f * SS(TFull, TRel - 0.2f, t) * (0.78f + 0.22f * Mathf.Sin(t * 9f))) * (1f - 0.5f * SS(TRel, TRel + 1f, t));
        HazeAmount = SS(TUp + 0.2f, TFull, t) * (1f - SS(TRel + 0.5f, TRel + 1.7f, t)) * calm;
        HazeTop = SS(TUp, TFull + 0.1f, t) * (1f - 0.85f * SS(TRel, TRel + 1.6f, t));

        int alive = 0;
        int sub = Mathf.Clamp(Mathf.CeilToInt(dt * 60f), 1, 6);
        for (int i = 0; i < Count; i++)
        {
            S st = _st[i];
            if (st == S.Dead) continue;
            alive++;
            if (st == S.Wait) { if (t < _te[i]) continue; st = S.Crawl; }
            if (st == S.Crawl && t >= _ta[i] && _rush < 0f) st = S.Orbit;
            if ((st == S.Orbit || (st == S.Crawl && _rush >= 0f)) && t >= _tr[i])
            {
                Launch(i, st, t, spin);
                st = S.Fly;
            }
            _st[i] = st;

            if (st == S.Crawl)
            {
                float f = Mathf.Clamp01((t - _te[i]) / (_ta[i] - _te[i])) * (PathN - 1);
                int a = Mathf.Min((int)f, PathN - 2), o = i * PathN + a;
                f -= a;
                _sx[i] = Mathf.Lerp(_px[o], _px[o + 1], f);
                _sz[i] = Mathf.Lerp(_pz[o], _pz[o + 1], f);
                _sy[i] = -_sz[i] * Squash;
                _vx[i] = Mathf.Lerp(_ph2[o], _ph2[o + 1], f);   // 爬行時借來放：朝向
                _vy[i] = Mathf.Lerp(_pd[o], _pd[o + 1], f);     // 走了多遠
            }
            else if (st == S.Orbit)
            {
                Vector3 p = Orbit(i, t, spin), v = (Orbit(i, t + 0.015f, spin2) - p) * (1f / 0.015f);
                Project(i, p, v);
            }
            else
            {
                Fly(i, t, dt, sub);
                Project(i, _P[i], _V[i] + _J[i]);
            }
        }
        if (alive == 0 || t >= TMax) Done = true;

        // 拖尾的歷史位置
        if (_hn == 0 || t - _ht[(_hn - 1) % HistN] >= 0.026f)
        {
            int s = _hn % HistN;
            _ht[s] = t;
            for (int i = 0; i < Count; i++) if (_st[i] == S.Orbit) { _hx[s, i] = _sx[i]; _hy[s, i] = _sy[i]; }
            _hn++;
        }
    }

    void Project(int i, Vector3 p, Vector3 v)
    {
        _sx[i] = p.x;
        _sy[i] = p.y - p.z * Squash;
        _sz[i] = p.z;
        _vx[i] = v.x;
        _vy[i] = v.z * Squash - v.y;   // 畫面 y 朝下
        _v3[i] = Mathf.Sqrt(v.x * v.x + v.z * v.z);
    }

    void Launch(int i, S from, float t, float spin)
    {
        if (from == S.Orbit)
        {
            _P[i] = Orbit(i, t, spin);
            _V[i] = (Orbit(i, t + 0.01f, SpinAt(t + 0.01f)) - _P[i]) * 100f;
        }
        else
        {
            _P[i] = new Vector3(_sx[i], 0.06f, _sz[i]);
            _V[i] = new Vector3(Mathf.Cos(_vx[i]), 1.2f, Mathf.Sin(_vx[i])) * 0.5f;
        }
        if (_rush < 0f) return;
        _gz[i] = Mathf.Atan2(_P[i].z, _P[i].x) + RN(0.45f);   // 被打斷：各自往外
        _climb[i] = R(0.1f, 1.1f);
        _lone[i] = true;
        _tr[i] = t;
    }

    void Fly(int i, float t, float dt, int sub)
    {
        bool rush = _rush >= 0f;
        float u = Mathf.Max(0f, t - _tr[i]), run = rush ? 1.7f : 1f;
        float want = (0.55f + 0.45f * SS(0.05f, 0.9f, u)) * _spd[i] * run;   // 起飛先慢再加速，航向緩緩擺
        float g = _gz[i] + 0.45f * Mathf.Sin(1.9f * u + _wob[i, 4]) * SS(0.2f, 0.8f, u);
        float gx = Mathf.Cos(g) * want, gzv = Mathf.Sin(g) * want, gy = _climb[i] * run * SS(0f, 0.6f, u);
        float coh = _lone[i] ? 0f : 3.2f * SS(0.15f, 0.7f, u), resp = (1.2f + 2.6f * SS(0f, 0.5f, u)) * (rush ? 2.2f : 1f);
        float dx = Mathf.Cos(_gz[i]), dz = Mathf.Sin(_gz[i]);
        float amp = (i < Big ? 1f : 1.35f) * 0.42f * SS(0.05f, 0.4f, u);
        float j1 = Mathf.Sin(_w1[i] * t + _wob[i, 0]) * amp, j2 = 0.8f * Mathf.Sin(_w2[i] * t * 0.7f + _wob[i, 1]) * amp;
        Vector3 p = _P[i], v = _V[i];
        dt /= sub;
        for (int k = 0; k < sub; k++)
        {
            float tx = gx, ty = gy, tz = gzv;
            if (coh > 0f)   // 往自己那股蟲流的中線靠
            {
                float el = -p.x * dz + p.z * dx - _lane[i], along = Mathf.Max(0f, p.x * dx + p.z * dz);
                float eh = p.y - (0.95f + 0.10f * Mathf.Sin(_fk[i] * 2.1f) + along * _climb[i] / _spd[i] + _laneH[i]);
                tx += dz * el * coh;
                tz -= dx * el * coh;
                ty -= eh * coh * 0.8f;
            }
            float q = Mathf.Min(1f, resp * dt);
            v.x += (tx - v.x) * q; v.y += (ty - v.y) * q; v.z += (tz - v.z) * q;
            float inv = 1f / (Mathf.Sqrt(v.x * v.x + v.z * v.z) + 0.004f);
            _J[i] = new Vector3(-v.z * inv * j1, j2, v.x * inv * j1);
            p += (v + _J[i]) * dt;
            if (p.y < 0.10f) p.y = 0.10f;
        }
        _P[i] = p;
        _V[i] = v;
    }

    // ───────────────────────── 組方片 ─────────────────────────

    public void Build()
    {
        Ground.count = Back.count = Front.count = 0;
        GroundQuads();
        Layer(Back, false);
        Layer(Front, true);
    }

    void GroundQuads()
    {
        for (int i = 0; i < Count; i++)   // 土洞：身體爬出來後慢慢合起來
        {
            float u = T - _te[i];
            if (_st[i] == S.Wait || _st[i] == S.Dead || u < 0f || u >= 0.9f) continue;
            bool big = i < Big;
            float k = SS(0f, 0.08f, u) * (1f - SS(0.4f, 0.9f, u)) * (big ? 0.85f : 0.55f), r = _size[i] * 120f;
            float hx = _px[i * PathN], hy = -_pz[i * PathN] * Squash;
            Ground.Box(hx, hy, r * 1.7f, r * 1.7f * 0.55f, 1.7f, TypeHole, new Vector4(1f, k, 0f, 0f));
            if (!big || u >= 0.5f) continue;
            for (int j = 0; j < 7; j++)   // 噴出來的土粒
            {
                float s = _wob[i, j % 6] + j;
                float y = hy + r * (2.2f + Mathf.Cos(s * 2.3f)) * u * 3f - r * 18f * u * u, d = (1.3f + j % 3 * 0.5f) / 259f;
                Ground.Box(hx + Mathf.Sin(s * 3.1f) * r * (1f + 6f * u), y, d, d, 1f, TypeDirt, new Vector4(1f, 1f - SS(0.35f, 0.5f, u), 0f, 0f));
            }
        }
        for (int i = 0; i < Count; i++)
        {
            if (_st[i] != S.Crawl) continue;
            float s = _size[i] * 1.04f, r = s * 150f * 1.7f;
            Ground.Box(_sx[i], _sy[i] - s * 18f, r * 0.85f, r * 0.62f, 1.7f, TypeShadow, new Vector4(1f, 0.55f * SS(0f, 0.12f, T - _te[i]), 0f, 0f));
        }
    }

    void Layer(Quads q, bool front)
    {
        Collect(front, true);
        for (int k = 0; k < _n; k++) Crawler(q, _idx[k]);

        if (HazeAmount > 0.001f && q.count < q.Max)   // 蟲柱裡填空隙的暗霧（shader 算）
        {
            const float X = 1.15f, Y0 = -0.42f, Y1 = 2.0f;
            int i = q.count++ * 4;
            var d = new Vector4(front ? 1f : -1f, HazeAmount * (front ? 0.93f : 0.75f), 0f, 0f);
            q.v[i].pos = new Vector3(-X, Y1); q.v[i + 1].pos = new Vector3(X, Y1); q.v[i + 2].pos = new Vector3(X, Y0); q.v[i + 3].pos = new Vector3(-X, Y0);
            for (int k = 0; k < 4; k++) { Vector3 p = q.v[i + k].pos; q.v[i + k].a = new Vector4(p.x, p.y, TypeHaze, 1f); q.v[i + k].b = d; }
        }

        Trails(q, front);
        Collect(front, false);
        for (int k = 0; k < _n; k++) Flyer(q, _idx[k]);
    }

    int _n;
    /// <summary>這一層的蟲，由遠到近排好（crawl＝在地上爬的，否則＝在空中的）。</summary>
    void Collect(bool front, bool crawl)
    {
        _n = 0;
        for (int i = 0; i < Count; i++)
        {
            S st = _st[i];
            if (crawl ? st != S.Crawl : (st != S.Orbit && st != S.Fly)) continue;
            if (_sz[i] >= 0f != front) continue;
            _key[_n] = _sz[i];
            _idx[_n++] = i;
        }
        Array.Sort(_key, _idx, 0, _n);
    }

    void Crawler(Quads q, int i)
    {
        bool big = i < Big;
        float s = _size[i] * 1.04f, walked = _vy[i] / s, gait = walked / Stride + _ph[i], left = _ta[i] - T;
        float hd = _vx[i] + 0.10f * Mathf.Sin(6.2831853f * gait);
        int f = 4 + (int)(Mathf.Repeat(gait, 1f) * WalkFrames) % WalkFrames;
        if (left < 0.12f && _rush < 0f) f = 16 + (int)(T * 22f + _ph[i]) % 3;   // 要起飛了：展翅
        float lift = s * 22f + (1f - Mathf.Clamp01(left / 0.12f)) * s * 60f;
        // 從洞裡爬出來：走了多遠就露出多長
        Put(q, Frames[_sp[i]][f], _sx[i], _sy[i] + lift, TopMatrix(s, Mathf.Atan2(Mathf.Sin(hd) * Squash, Mathf.Cos(hd)), BodySquash),
            big ? 0.92f : 0.50f, 1f, big ? 0.35f : 0.8f, walked < 300f ? walked : -1f);
    }

    void Flyer(Quads q, int i)
    {
        bool big = i < Big, orbit = _st[i] == S.Orbit;
        float dep = Mathf.Clamp(_sz[i] / 0.805f, -1f, 1f), shade = Mathf.Max((0.62f + 0.42f * dep) * (big ? 1f : 0.42f), 0.10f), alpha = 1f;
        float s = _size[i] * (1f + 0.10f * dep), vx = _vx[i], vy = _vy[i];
        float glow = (big ? 0.35f : 0.8f) + (orbit ? (big ? 1.5f : 1.1f) * Pulse : 0f);
        int fr = (int)(T * _fps[i] + _ph[i]);
        if (!orbit)
        {
            float u = T - _tr[i], dy = _sy[i] - 0.6f, far = Mathf.Sqrt(_sx[i] * _sx[i] + dy * dy);
            shade += (0.95f * (big ? 1f : 0.60f) - shade) * SS(0f, 0.4f, u);
            s *= 1f + 0.22f * SS(0f, 1.2f, u) * Mathf.Clamp(_sz[i], -1f, 1f);
            alpha = (1f - SS(4.4f, 5.4f, far)) * (_rush >= 0f ? 1f - SS(0.75f, 1.15f, u) : 1f - SS(2.1f, 2.6f, u));   // 飛出畫面才消失
            if (alpha <= 0.01f) { _st[i] = S.Dead; return; }
            if (Mathf.Abs(vy) > 0.62f * Mathf.Abs(vx) && u > 0.12f)   // 往畫面深處或往前飛：用俯視圖轉向
            {
                int w = fr & 3;
                Put(q, Frames[_sp[i]][16 + (w == 3 ? 1 : w)], _sx[i], _sy[i], TopMatrix(s, Mathf.Atan2(vy, vx) + 0.10f * Mathf.Sin(9f * T + _wob[i, 5]), 0.80f), shade, alpha, glow, -1f);
                return;
            }
        }
        int f = big || (i & 3) == 0 ? fr & 3 : (fr & 1) * 2;
        float ax = Mathf.Abs(vx), thin = Mathf.Clamp(ax / Mathf.Max(_v3[i], 0.004f), orbit ? 0.42f : 0.62f, 1f), flip = vx < 0f ? -1f : 1f;   // 迎面／背對時身體變短
        float ang = Mathf.Clamp(Mathf.Atan2(vy, Mathf.Max(ax, 0.2317f)), -0.7f, 0.7f) * flip, c = Mathf.Cos(ang) * s, n = Mathf.Sin(ang) * s;
        Put(q, Frames[_sp[i]][f], _sx[i], _sy[i], new Vector4(c * flip * thin, -n, n * flip * thin, c), shade, alpha, glow, -1f);
    }

    /// <summary>俯視圖的 2×2 矩陣（y 朝下）：先轉再壓扁。</summary>
    static Vector4 TopMatrix(float s, float ang, float squash)
    {
        float p = Mathf.Atan2(Mathf.Sin(ang) / squash, Mathf.Cos(ang)), c = Mathf.Cos(p) * s, n = Mathf.Sin(p) * s;
        return new Vector4(c, -n, n * squash, c * squash);
    }

    /// <summary>放一隻蟲：m＝(a,b,c,d)，畫面位移（y 朝下）＝(a·x＋b·y, c·x＋d·y)。reveal ≥ 0＝只露出頭往後這麼長。</summary>
    static void Put(Quads q, in Frame f, float x, float y, Vector4 m, float shade, float alpha, float glow, float reveal)
    {
        if (q.count >= q.Max) return;
        int i = q.count++ * 4;
        var data = new Vector4(shade, alpha, glow, 0f);
        for (int k = 0; k < 4; k++)
        {
            float kx = k == 1 || k == 2 ? 1f : 0f, ky = k >= 2 ? 1f : 0f;
            float lx = f.rect.x + f.rect.z * kx, ly = f.rect.y + f.rect.w * ky;
            q.v[i + k].pos = new Vector3(x + m.x * lx + m.y * ly, y - m.z * lx - m.w * ly);
            q.v[i + k].a = new Vector4(f.uv.x + f.uv.z * kx, f.uv.y + f.uv.w * ky, TypeBug, reveal < 0f ? 1f : (lx + reveal) / 6f + 1f);
            q.v[i + k].b = data;
        }
    }

    void Trails(Quads q, bool front)
    {
        float k0 = SS(TUp, TUp + 0.6f, T) * (1f - SS(TRel + 0.1f, TRel + 1.3f, T)) * (front ? 0.75f : 0.30f) * (0.45f + 0.55f * Pulse);
        if (_rush >= 0f) k0 *= 1f - SS(0f, 0.2f, T - _rush);
        if (k0 <= 0.002f || _hn < 2) return;
        for (int i = 0; i < Count; i++)
        {
            bool big = i < Big;
            if (_st[i] != S.Orbit || _sz[i] >= 0f != front || (!big && i % 3 != 0)) continue;
            float back = _vx[i] > 0f ? -24f * _size[i] : 24f * _size[i], hw = big ? 0.046f : 0.030f, g = big ? k0 : k0 * 0.6f;
            float x0 = _sx[i] + back, y0 = _sy[i], g0 = g, nx0 = 0f, ny0 = 0f;
            bool has = false;
            for (int h = 0; h < HistN && h < _hn; h++)
            {
                int s = (_hn - 1 - h) % HistN;
                float age = (T - _ht[s]) / TrailTime;
                if (age < 0.02f) continue;                    // 這一幀剛記的
                if (_ht[s] < _ta[i] || age >= 1.15f) break;
                float x1 = _hx[s, i] + back, y1 = _hy[s, i], dx = x1 - x0, dy = y1 - y0, l = Mathf.Sqrt(dx * dx + dy * dy);
                if (l < 1e-4f) continue;
                float nx = -dy / l * hw, ny = dx / l * hw, g1 = g * Mathf.Pow(Mathf.Max(0f, 1f - age), 1.6f);
                if (!has) { nx0 = nx; ny0 = ny; has = true; }
                if (q.count >= q.Max) return;
                int v = q.count++ * 4;
                q.v[v].pos = new Vector3(x0 + nx0, y0 + ny0); q.v[v + 1].pos = new Vector3(x1 + nx, y1 + ny);
                q.v[v + 2].pos = new Vector3(x1 - nx, y1 - ny); q.v[v + 3].pos = new Vector3(x0 - nx0, y0 - ny0);
                q.v[v].a = q.v[v + 1].a = new Vector4(1f, 0f, TypeTrail, 1f);
                q.v[v + 2].a = q.v[v + 3].a = new Vector4(-1f, 0f, TypeTrail, 1f);
                q.v[v].b = q.v[v + 3].b = new Vector4(g0, 0f, 0f, 0f);
                q.v[v + 1].b = q.v[v + 2].b = new Vector4(g1, 0f, 0f, 0f);
                x0 = x1; y0 = y1; nx0 = nx; ny0 = ny; g0 = g1;
            }
        }
    }
}
