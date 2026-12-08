using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 第三階血統的「九尾開屏」——每隔 20～30 秒（隨機），九條實體狐尾從背後依序甩開，排成「從背後水平、繞過頭頂、到身前」的大半圓，
/// 停一下之後，每條尾巴從尾尖往根部崩解成櫻花瓣；花瓣邊翻邊飄落，落到腳底附近的地面平躺、再淡出。只是外觀、不打怪。
/// 目前只有青丘系列第三階 九尾天狐（表B `TailStyle` = <c>NineTail</c>）。見 readme/BLOODLINE.md §5b〈`TailStyle`：九尾開屏〉。
///
/// ── 對照模擬 ──
/// 動作與外觀逐項照 tools/art/bloodline_Qingqiuborn/fx/sim_tails.py（作者 2026-12-08 看過 GIF 定稿：「如果能做得一樣就太棒了」）。
/// 模擬的長度單位是像素、身高 284px；這裡一律換成「× 角色高」（÷284）。**改這裡的算式要連模擬一起改**，否則預覽會騙人。
///
/// ── 沿用克蘇魯觸手（BloodlineTentacle）的骨架 ──
/// ① 獨立物件（parent＝玩家的父節點），頂點算世界座標，位置大小用 <c>FeetWorldPos／ScaledCharacterHeight</c>（PROBLEMS E13、E14）。
/// ② 趴著／倒下時整層收掉（<c>PlayerAnimator.BodyFxVisible</c>），爬起來重新倒數。
/// ③ 用 Time.deltaTime 自己累加，開面板暫停時跟著凍住。
/// ④ 全部在「面向右」的本地座標算（x 往前、y 往上、單位＝角色高、原點＝腳底），最後依面向鏡射。
///
/// ── 兩個 renderer ──
/// 後層（排序 −1，畫在角色之下）：尾巴＋落點在角色後方的花瓣；前層（+2）：落點在角色前方（腳底以下）的花瓣。
/// 花瓣出生後留在世界上（不跟著角色走），前後層**每幀**依「落點 vs 目前腳底」重新分，角色走開也不會穿幫。
/// </summary>
[DisallowMultipleComponent]
public class BloodlineFoxTail : MonoBehaviour
{
    const string ShaderPath = "Shaders/BloodlineFoxTail";
    /// <summary>模擬的身高（px），用來把模擬裡的像素量換成「× 角色高」。</summary>
    const float SimH = 284f;

    [Header("出現節奏（秒）")]
    public float IntervalMin = 20f;
    public float IntervalMax = 30f;
    /// <summary>變身完第一次出現的等待（短一點，看得到）。</summary>
    public float FirstDelayMin = 2f;
    public float FirstDelayMax = 4f;

    [Header("開屏")]
    public int TailCount = 9;
    /// <summary>尾巴根部（× 角色高；x 正＝面向那邊，原點＝腳底）。九尾天狐原圖的後腰。</summary>
    public float RootX = -0.14f;
    public float RootY = 0.39f;
    public float Length = 1.2f;
    /// <summary>最寬處的總寬（外彎側 62%、內彎側 38%）。</summary>
    public float Width = 0.40f;
    /// <summary>扇面兩端的方向（度；0＝往前、90＝往上、180＝往後）。第 0 條在背後端。</summary>
    public float AngleBack = 172f;
    public float AngleFront = 20f;
    /// <summary>尾巴長出來時的起始方向＝原圖那叢尾巴的方向（左上）。</summary>
    public float StartAngle = 128f;
    public float OpenTime = 0.55f;
    /// <summary>相鄰兩條開屏的先後差。</summary>
    public float OpenStagger = 0.05f;
    public float OpenOvershoot = 1.5f;
    public float ShowTime = 1.5f;

    [Header("崩解")]
    public float DissolveTime = 0.8f;
    /// <summary>九條開始崩解的先後差（0～此值，打散分配）。</summary>
    public float DissolveStagger = 0.32f;

    [Header("花瓣（× 角色高）")]
    public int PetalsPerTail = 30;
    public float PetalLength = 0.06f;
    /// <summary>落地後停留多久開始淡出、多久淡完（秒）。</summary>
    public float LandFadeStart = 0.35f;
    public float LandFadeEnd = 1.1f;

    public int Segments = 110;

    const float MaxShowTime = 15f;
    const int BackOffset = -1;   // 角色 −1（同觸手、幽靈）
    const int FrontOffset = 2;   // 角色 +2（同電弧前層）
    /// <summary>網格在可見寬度外多留的一點（× 角色高；＝模擬的 1.6px），給抗鋸齒用。</summary>
    const float OutlineW = 1.6f / SimH;

    [Header("厚度與毛茸茸（2026-12-08 第三版）")]
    /// <summary>毛邊：網格往外多留的比例，shader 在這一圈裡長出一根根往尾尖傾斜的毛尖。</summary>
    public float Fur = 0.24f;
    /// <summary>投影帶：每條尾巴先在「右下偏一點、寬一點」的位置畫一條柔和的暗帶，把它後面那幾條壓暗（× 角色高；x 正＝面向那邊）。</summary>
    public Vector2 ShadowOffset = new Vector2(0.018f, -0.030f);
    public float ShadowWiden = 1.12f;

    class Tail
    {
        public float ang, seed, openDelay, disDelay, swayF, swayP, lscale, curl;
        public bool hasGeom;
        public float d;   // 本幀的崩解前緣
    }

    class Petal
    {
        public int tail;
        public float s, v;
        public bool spawned;
        public Vector2 p, vel;        // 世界座標
        public float vt, sw, sf, sp, rot, spin, flip, fr, size, gy;
        public float landed = -1f, alpha;
    }

    string _style;
    PlayerController _pc;
    PlayerAnimator _anim;
    YSortByFeet _ysort;
    SpriteRenderer _hostSr;

    GameObject _go;
    MeshRenderer _mrB, _mrF;
    Mesh _meshB, _meshF;
    Material _mat;
    bool _built;

    float _wait;
    float _t = -1f;   // 這次演出的時間（<0＝沒在演）
    readonly List<Tail> _tails = new List<Tail>();
    readonly List<Petal> _petals = new List<Petal>();

    // 每條尾巴本幀的幾何（本地座標，× 角色高）
    Vector2[][] _gp, _gn;
    float[][] _gwu, _gwd;
    float[] _S, _theta;

    readonly List<Vector3> _vB = new List<Vector3>(), _vF = new List<Vector3>();
    readonly List<Vector2> _u0B = new List<Vector2>(), _u0F = new List<Vector2>();
    readonly List<Vector2> _u1B = new List<Vector2>(), _u1F = new List<Vector2>();
    readonly List<Vector2> _u2B = new List<Vector2>(), _u2F = new List<Vector2>();
    readonly List<Color> _cB = new List<Color>(), _cF = new List<Color>();
    readonly List<int> _tB = new List<int>(), _tF = new List<int>();
    Matrix4x4 _w2l = Matrix4x4.identity;

    void Awake()
    {
        _pc = GetComponent<PlayerController>();
        _anim = GetComponent<PlayerAnimator>();
        _ysort = GetComponent<YSortByFeet>();
        _hostSr = GetComponent<SpriteRenderer>();
        if (_hostSr == null) _hostSr = GetComponentInChildren<SpriteRenderer>();
    }

    /// <summary>設定樣式；留空 = 關掉這一層。重複傳同樣的值不會重建。</summary>
    public void SetStyle(string style)
    {
        style = string.IsNullOrWhiteSpace(style) ? null : style.Trim();
        if (style == null) { _style = null; Clear(); return; }
        if (style == _style && _built) return;
        _style = style;
        _wait = Random.Range(FirstDelayMin, Mathf.Max(FirstDelayMin, FirstDelayMax));
        _t = -1f;
        Build();
    }

    void Build()
    {
        if (_built) return;
        _built = true;

        // 走 Resources.Load（專案慣例）——Shader.Find 打包後容易是 null。
        var sh = Resources.Load<Shader>(ShaderPath);
        if (sh == null) Debug.LogWarning($"[BloodlineFoxTail] 找不到 Resources/{ShaderPath}，九尾開屏不顯示。");
        else _mat = new Material(sh) { hideFlags = HideFlags.HideAndDontSave };

        _go = new GameObject("BloodlineFoxTail");
        // ⚠ 獨立物件、不是玩家子物件（同 BloodlineTentacle／BloodlineArc：子物件會被角色 localScale／flipX 二次影響）。
        _go.transform.SetParent(transform.parent, false);
        _go.transform.position = Vector3.zero;
        _meshB = NewMesh("BloodlineFoxTailBack");
        _meshF = NewMesh("BloodlineFoxTailFront");
        _mrB = NewChild("Back", _meshB);
        _mrF = NewChild("Front", _meshF);

        int n = Mathf.Max(16, Segments);
        _S = new float[n + 1];
        _theta = new float[n + 1];
        for (int i = 0; i <= n; i++) _S[i] = i / (float)n;
    }

    static Mesh NewMesh(string name)
    {
        var m = new Mesh { name = name, hideFlags = HideFlags.DontSave };
        m.MarkDynamic();
        return m;
    }

    MeshRenderer NewChild(string name, Mesh mesh)
    {
        var go = new GameObject(name);
        go.transform.SetParent(_go.transform, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>();
        if (_mat != null) mr.sharedMaterial = _mat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
        mr.enabled = false;
        return mr;
    }

    // ───────────────────────── 時間軸 ─────────────────────────

    float ShowStart => OpenTime + OpenStagger * (TailCount - 1);        // 全部開好
    float DissolveStart => ShowStart + ShowTime;                       // 開始崩解

    // ───────────────────────── 每幀 ─────────────────────────

    void LateUpdate()
    {
        if (_style == null) return;
        if (!_built) { Build(); return; }
        if (_mat == null) return;

        if (_anim == null) _anim = GetComponent<PlayerAnimator>();
        bool visible = _anim == null || _anim.BodyFxVisible;
        if (!visible)
        {
            // 趴下／倒地：整個收掉（含地上的花瓣），爬起來重新倒數（短一點）
            StopShow();
            _wait = Random.Range(FirstDelayMin, Mathf.Max(FirstDelayMin, FirstDelayMax));
            return;
        }

        float dt = Time.deltaTime;
        if (_t < 0f)
        {
            _wait -= dt;
            if (_wait > 0f) { _mrB.enabled = false; _mrF.enabled = false; return; }
            BeginShow();
        }
        else _t += dt;

        float H = _pc != null ? _pc.ScaledCharacterHeight : 2f;
        Vector2 feet = _pc != null ? _pc.FeetWorldPos : (Vector2)transform.position;
        bool faceRight = true;
        if (_hostSr != null && _pc != null) faceRight = _hostSr.flipX != _pc.SpriteSourceFacesRight;
        float facing = faceRight ? 1f : -1f;

        UpdateTails();
        SpawnPetals(H, feet, facing);
        StepPetals(dt, H);

        // 尾巴全部崩解完、花瓣也全部淡完 ⇒ 這一場結束（保險絲：最長 MaxShowTime 秒，避免哪片花瓣卡住讓這一場永遠不收）
        bool tailsDone = _t > DissolveStart + DissolveStagger + DissolveTime;
        if ((tailsDone && _petals.TrueForAll(p => p.spawned && p.alpha <= 0f && p.landed >= 0f)) || _t > MaxShowTime)
        {
            StopShow();
            _wait = Random.Range(IntervalMin, Mathf.Max(IntervalMin, IntervalMax));
            return;
        }

        BuildMesh(H, feet, facing);
    }

    void StopShow()
    {
        _t = -1f;
        _tails.Clear();
        _petals.Clear();
        if (_mrB != null) _mrB.enabled = false;
        if (_mrF != null) _mrF.enabled = false;
    }

    void BeginShow()
    {
        _t = 0f;
        _tails.Clear();
        _petals.Clear();
        int n = Mathf.Max(1, TailCount);
        // 崩解先後：0～DissolveStagger 等分後打散（模擬的 rng.permutation(linspace)）
        var dis = new List<float>();
        for (int i = 0; i < n; i++) dis.Add(n > 1 ? DissolveStagger * i / (n - 1) : 0f);
        for (int i = dis.Count - 1; i > 0; i--) { int k = Random.Range(0, i + 1); (dis[i], dis[k]) = (dis[k], dis[i]); }
        for (int i = 0; i < n; i++)
        {
            _tails.Add(new Tail
            {
                ang = n > 1 ? AngleBack - i * (AngleBack - AngleFront) / (n - 1) : 90f,
                seed = Random.Range(0f, 100f),
                openDelay = OpenStagger * i,
                disDelay = dis[i],
                swayF = Random.Range(0.55f, 0.8f), swayP = Random.Range(0f, 6.28f),
                lscale = Random.Range(0.94f, 1.04f),
                curl = Random.Range(0.85f, 1.15f),
            });
        }
        _drawOrder.Clear();
        for (int i = 0; i < n; i++) _drawOrder.Add(i);
        float mid = (n - 1) * 0.5f;
        _drawOrder.Sort((a, b) => Mathf.Abs(b - mid).CompareTo(Mathf.Abs(a - mid)) != 0
                                  ? Mathf.Abs(b - mid).CompareTo(Mathf.Abs(a - mid)) : a.CompareTo(b));
        // 花瓣：每條尾巴 PetalsPerTail 片，出生位置（沿尾巴 s、橫向 v）先抽好，崩解前緣掃過時才出生
        for (int ti = 0; ti < n; ti++)
            for (int k = 0; k < PetalsPerTail; k++)
                _petals.Add(new Petal { tail = ti, s = Random.Range(0.08f, 0.99f), v = Random.Range(-0.8f, 0.8f) });

        if (_gp == null || _gp.Length != n)
        {
            _gp = new Vector2[n][]; _gn = new Vector2[n][]; _gwu = new float[n][]; _gwd = new float[n][];
            for (int i = 0; i < n; i++)
            {
                _gp[i] = new Vector2[_S.Length]; _gn[i] = new Vector2[_S.Length];
                _gwu[i] = new float[_S.Length]; _gwd[i] = new float[_S.Length];
            }
        }
    }

    static float SS(float e0, float e1, float x)
    {
        x = Mathf.Clamp01((x - e0) / (e1 - e0)); return x * x * (3f - 2f * x);
    }

    static float EaseOutBack(float u, float k)
    {
        u = Mathf.Clamp01(u); float u1 = u - 1f; return 1f + (k + 1f) * u1 * u1 * u1 + k * u1 * u1;
    }

    /// <summary>圓滑、往右偏的鼓包（0～1 之外為 0，峰值在 2/3 處＝1）。</summary>
    static float Bump(float f) => f < 0f || f > 1f ? 0f : f * f * (1f - f) * 6.75f;

    static float EaseOutCubic(float u) { u = Mathf.Clamp01(u); return 1f - (1f - u) * (1f - u) * (1f - u); }

    /// <summary>每條尾巴本幀的角度、長度、崩解前緣與幾何（本地座標，× 角色高）。＝模擬 tail_state ＋ tail_geom。</summary>
    void UpdateTails()
    {
        float t = _t;
        int n = _S.Length - 1;
        for (int ti = 0; ti < _tails.Count; ti++)
        {
            var tl = _tails[ti];
            float u = (t - tl.openDelay) / OpenTime;
            if (u <= 0f) { tl.hasGeom = false; continue; }
            float ang = StartAngle + (tl.ang - StartAngle) * EaseOutBack(u, OpenOvershoot);
            float lf = 0.12f + 0.88f * EaseOutCubic(u);
            ang += 3f * Mathf.Sin(6.28f * tl.swayF * t + tl.swayP) * SS(0f, 1f, u);
            float ud = (t - DissolveStart - tl.disDelay) / DissolveTime;
            tl.d = 1f - Mathf.Pow(Mathf.Clamp01(ud), 1.4f);
            tl.hasGeom = true;

            // 中心線：九條都往同一個方向（順時針）捲，彎曲集中在後半段＝原圖那叢尾巴「往上勾」的火焰形；再疊一點沿尾巴傳的擺動。
            // （2026-12-08 第二版：第一版又細又長、兩側波浪邊、平行條紋，作者說「太像白色的海帶」。）
            for (int i = 0; i <= n; i++)
            {
                float s = _S[i];
                float bend = -(14f * s + 85f * SS(0.45f, 1f, s)) * tl.curl;
                float wave = 6f * Mathf.Sin(6.28f * (tl.swayF * 1.3f * t) + tl.swayP - 3.0f * s) * s;
                _theta[i] = (ang + bend + wave) * Mathf.Deg2Rad;
            }
            float L = Length * lf * tl.lscale;
            float step = L / n;
            var gp = _gp[ti]; var gn = _gn[ti]; var gu = _gwu[ti]; var gd = _gwd[ti];
            Vector2 p = new Vector2(RootX, RootY);
            for (int i = 0; i <= n; i++)
            {
                float s = _S[i];
                float th = _theta[i];
                gp[i] = p;
                gn[i] = new Vector2(-Mathf.Sin(th), Mathf.Cos(th));
                p += new Vector2(Mathf.Cos(th), Mathf.Sin(th)) * step;
                // 寬度＝「逗號」型：根部往上鼓到 32% 處最寬（圓肚子），之後快速收細成往上勾的細尾尖。
                // 外彎那側（法線那側＝v>0）佔 62%、內彎側 38%；外彎側兩撮、內彎側一撮圓滑的毛簇（往尾尖方向偏）。
                float prof = s < 0.32f ? 0.5f + 0.5f * Mathf.Sin(Mathf.PI * 0.5f * s / 0.32f)
                                       : Mathf.Pow(1f - (s - 0.32f) / 0.68f, 1.5f);
                float w = Width * (0.55f + 0.45f * lf) * prof;
                float tuft = 0.16f * Bump((s - 0.30f) / 0.22f) + 0.13f * Bump((s - 0.50f) / 0.20f);
                float tuftc = 0.12f * Bump((s - 0.38f) / 0.24f);
                gu[i] = w * 0.62f * (1f + tuft);
                gd[i] = w * 0.38f * (1f + tuftc);
            }
        }
    }

    Vector2 ToWorld(Vector2 local, float H, Vector2 feet, float facing)
        => feet + new Vector2(local.x * facing * H, local.y * H);

    /// <summary>崩解前緣掃過的花瓣出生（＝模擬 spawn）。速度是「往外法線推一下＋往上飄一點」。</summary>
    void SpawnPetals(float H, Vector2 feet, float facing)
    {
        int n = _S.Length - 1;
        foreach (var pp in _petals)
        {
            if (pp.spawned) continue;
            var tl = _tails[pp.tail];
            if (!tl.hasGeom || tl.d >= pp.s) continue;
            pp.spawned = true;
            int i = Mathf.Min((int)(pp.s * n), n);
            float ww = pp.v > 0f ? _gwu[pp.tail][i] : _gwd[pp.tail][i];
            Vector2 local = _gp[pp.tail][i] + _gn[pp.tail][i] * ww * pp.v;
            pp.p = ToWorld(local, H, feet, facing);
            Vector2 nrm = new Vector2(_gn[pp.tail][i].x * facing, _gn[pp.tail][i].y);
            float outV = Random.Range(15f, 55f) / SimH * Mathf.Sign(pp.v + 1e-6f);
            pp.vel = (nrm * outV + new Vector2(Random.Range(-25f, 25f), Random.Range(10f, 50f)) / SimH) * H;
            pp.vt = Random.Range(150f, 210f) / SimH * H;
            pp.sw = Random.Range(25f, 55f) / SimH * H;
            pp.sf = Random.Range(1.2f, 2.2f); pp.sp = Random.Range(0f, 6.28f);
            pp.rot = Random.Range(0f, 360f); pp.spin = Random.Range(-260f, 260f);
            pp.flip = Random.Range(0f, 6.28f); pp.fr = Random.Range(4f, 9f);
            pp.size = Random.Range(0.75f, 1.2f);
            pp.gy = feet.y - Random.Range(-0.12f, 0.10f) * H;   // 落點：腳底附近的地面（有前後深度）
            pp.landed = -1f; pp.alpha = 0f;
        }
    }

    /// <summary>花瓣物理（＝模擬 step_petals）：重力到終端速度、左右飄、自轉、翻面；落地停住平躺再淡出。</summary>
    void StepPetals(float dt, float H)
    {
        float g = 260f / SimH * H;
        foreach (var p in _petals)
        {
            if (!p.spawned) continue;
            if (p.landed < 0f)
            {
                p.alpha = Mathf.Min(1f, p.alpha + dt / 0.08f);
                p.vel.y = Mathf.Max(p.vel.y - g * dt, -p.vt);
                p.vel.x *= 1f - 1.5f * dt;
                p.p.x += (p.vel.x + p.sw * Mathf.Sin(6.28f * p.sf * _t + p.sp)) * dt;
                p.p.y += p.vel.y * dt;
                p.rot += p.spin * dt;
                p.flip += p.fr * dt;
                if (p.p.y <= p.gy) { p.p.y = p.gy; p.landed = _t; }
            }
            else p.alpha = 1f - SS(LandFadeStart, LandFadeEnd, _t - p.landed);
        }
    }

    // ───────────────────────── 網格 ─────────────────────────

    void BuildMesh(float H, Vector2 feet, float facing)
    {
        _vB.Clear(); _u0B.Clear(); _u1B.Clear(); _u2B.Clear(); _cB.Clear(); _tB.Clear();
        _vF.Clear(); _u0F.Clear(); _u1F.Clear(); _u2F.Clear(); _cF.Clear(); _tF.Clear();
        _w2l = _go.transform.worldToLocalMatrix;   // 頂點算成世界座標再換回物件座標（父節點有縮放也不會歪）

        // 後層的順序（＝模擬）：後方花瓣 → 尾巴（兩側先、中間朝上的最後）
        float frontLine = feet.y + 0.02f * H;
        foreach (var p in _petals)
            if (p.spawned && p.alpha > 0f && p.gy >= frontLine) AddPetal(p, H, false);

        foreach (int ti in _drawOrder)
            if (_tails[ti].hasGeom) AddTail(ti, H, feet, facing);

        foreach (var p in _petals)
            if (p.spawned && p.alpha > 0f && p.gy < frontLine) AddPetal(p, H, true);

        Upload(_meshB, _vB, _u0B, _u1B, _u2B, _cB, _tB);
        Upload(_meshF, _vF, _u0F, _u1F, _u2F, _cF, _tF);

        float baseY = transform.position.y + (_ysort != null ? _ysort.FeetYOffset : 0f);
        int order = MapDepthSort.Order(baseY, 0);
        if (_hostSr != null) { _mrB.sortingLayerID = _hostSr.sortingLayerID; _mrF.sortingLayerID = _hostSr.sortingLayerID; }
        _mrB.sortingOrder = order + BackOffset;
        _mrF.sortingOrder = order + FrontOffset;
        _mrB.enabled = _vB.Count > 0;
        _mrF.enabled = _vF.Count > 0;
    }

    /// <summary>尾巴的畫法順序（＝模擬）：兩側先畫、中間朝上的最後畫（壓在最上面）。開場排一次。</summary>
    readonly List<int> _drawOrder = new List<int>();

    void AddTail(int ti, float H, Vector2 feet, float facing)
    {
        var tl = _tails[ti];
        if (tl.d <= 0.02f) return;
        int n = _S.Length - 1;
        // 崩解到哪就只鋪到哪（前緣外多鋪一點，給碎裂帶用；shader 會把碎掉的格子挖掉）
        int last = Mathf.Min(n, Mathf.CeilToInt(Mathf.Min(1f, tl.d + 0.1f) * n));
        var gp = _gp[ti]; var gn = _gn[ti]; var gu = _gwu[ti]; var gd = _gwd[ti];
        // 先畫投影帶（kind 2）再畫本體（kind 0）：投影把「已經畫好、在它後面的尾巴」壓暗，前後層次與厚度就出來了。
        for (int pass = 0; pass < 2; pass++)
        {
            bool shadow = pass == 0;
            float kind = shadow ? 2f : 0f;
            Vector2 off = shadow ? ShadowOffset : Vector2.zero;
            int baseIdx = _vB.Count;
            for (int i = 0; i <= last; i++)
            {
                // 兩側半寬不同（毛簇），所以一列四個頂點：下緣、中心線（下半用）、中心線（上半用）、上緣。
                // 中心線拆成兩個，是因為兩半的「可見半寬／網格半寬」不同，各自要一個固定的 vis。
                // v＝該半邊網格半寬的比例（−1＝內彎側、+1＝外彎側）；本體的網格多留 Fur 一圈給毛邊。
                float wu = gu[i], wd = gd[i];
                float mu, md, visU, visD;
                if (shadow) { mu = wu * ShadowWiden; md = wd * ShadowWiden; visU = visD = 1f; }
                else
                {
                    mu = wu * (1f + Fur) + OutlineW; md = wd * (1f + Fur) + OutlineW;
                    visD = wd / Mathf.Max(1e-5f, md); visU = wu / Mathf.Max(1e-5f, mu);
                }
                Vector2 c = gp[i] + off, nrm = gn[i];
                AddTailVert(ToWorld(c - nrm * md, H, feet, facing), _S[i], -1f, tl.d, visD, tl.seed, kind);
                AddTailVert(ToWorld(c, H, feet, facing), _S[i], 0f, tl.d, visD, tl.seed, kind);
                AddTailVert(ToWorld(c, H, feet, facing), _S[i], 0f, tl.d, visU, tl.seed, kind);
                AddTailVert(ToWorld(c + nrm * mu, H, feet, facing), _S[i], 1f, tl.d, visU, tl.seed, kind);
                if (i > 0)
                {
                    int k = baseIdx + (i - 1) * 4;
                    // 下半：k, k+1 → k+4, k+5；上半：k+2, k+3 → k+6, k+7
                    _tB.Add(k); _tB.Add(k + 1); _tB.Add(k + 5);
                    _tB.Add(k); _tB.Add(k + 5); _tB.Add(k + 4);
                    _tB.Add(k + 2); _tB.Add(k + 3); _tB.Add(k + 7);
                    _tB.Add(k + 2); _tB.Add(k + 7); _tB.Add(k + 6);
                }
            }
        }
    }

    void AddTailVert(Vector2 world, float s, float v, float d, float vis, float seed, float kind)
    {
        _vB.Add(_w2l.MultiplyPoint3x4(world));
        _u0B.Add(new Vector2(s, v));
        _u1B.Add(new Vector2(d, vis));
        _u2B.Add(new Vector2(seed, kind));
        _cB.Add(Color.white);
    }

    // 花瓣方片的本地座標範圍（形狀定義域：x 約 ±0.35、y −0.49～0.59，含 1.08 倍外圈）
    static readonly Vector2[] PetalCorners =
    {
        new Vector2(-0.40f, -0.52f), new Vector2(0.40f, -0.52f), new Vector2(0.40f, 0.62f), new Vector2(-0.40f, 0.62f),
    };

    void AddPetal(Petal p, float H, bool front)
    {
        var vs = front ? _vF : _vB; var u0 = front ? _u0F : _u0B; var u1 = front ? _u1F : _u1B;
        var u2 = front ? _u2F : _u2B; var cs = front ? _cF : _cB; var ts = front ? _tF : _tB;
        float sx, sy;
        if (p.landed < 0f) { sx = 0.3f + 0.7f * Mathf.Abs(Mathf.Cos(p.flip)); sy = 1f; }   // 空中：翻面（左右壓扁）
        else { sx = 1f; sy = 0.55f; }                                                      // 地上：平躺（透視壓扁）
        float r = p.rot * Mathf.Deg2Rad, cr = Mathf.Cos(r), sr = Mathf.Sin(r);
        float len = PetalLength * H * p.size;
        int b = vs.Count;
        var col = new Color(1f, 1f, 1f, p.alpha);
        foreach (var c in PetalCorners)
        {
            float x = c.x * sx * len, y = c.y * len;
            Vector2 w = p.p + new Vector2(x * cr - y * sr, (x * sr + y * cr) * sy);
            vs.Add(_w2l.MultiplyPoint3x4(w));
            u0.Add(c);
            u1.Add(Vector2.zero);
            u2.Add(new Vector2(0f, 1f));
            cs.Add(col);
        }
        ts.Add(b); ts.Add(b + 1); ts.Add(b + 2);
        ts.Add(b); ts.Add(b + 2); ts.Add(b + 3);
    }

    static void Upload(Mesh m, List<Vector3> v, List<Vector2> u0, List<Vector2> u1, List<Vector2> u2, List<Color> c, List<int> t)
    {
        m.Clear();
        m.SetVertices(v);
        m.SetUVs(0, u0);
        m.SetUVs(1, u1);
        m.SetUVs(2, u2);
        m.SetColors(c);
        m.SetTriangles(t, 0, false);
        m.RecalculateBounds();
    }

    void Clear()
    {
        if (_go != null) Destroy(_go);
        _go = null; _mrB = null; _mrF = null;
        if (_meshB != null) { Destroy(_meshB); _meshB = null; }
        if (_meshF != null) { Destroy(_meshF); _meshF = null; }
        if (_mat != null) { Destroy(_mat); _mat = null; }
        _tails.Clear();
        _petals.Clear();
        _t = -1f;
        _built = false;
    }

    void OnDisable() { Clear(); }
    void OnDestroy() { Clear(); }
}
