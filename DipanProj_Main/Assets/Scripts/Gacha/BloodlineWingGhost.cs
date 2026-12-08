using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 第三階血統的「六翼虛影」——每隔 20～30 秒（隨機），路西法背後六片翅膀（序列圖上左黑三、右白三）各浮現一片半透明虛影，
/// 沿著各自原本朝的方向往外刺出、放大到約 2 倍，停一下之後從翼尖往根崩解成同色羽毛；羽毛像鐘擺一樣搖晃飄落，落到腳邊地面平躺、再淡出。
/// 只是外觀、不打怪。目前只有天使系列第三階 路西法（表B `WingStyle` = <c>LuciferWings</c>）。
/// 見 readme/BLOODLINE.md §5b〈`WingStyle`：六翼虛影〉。
///
/// ── 對照模擬 ──
/// 動作與外觀逐項照 tools/art/bloodline_Angelborn/fx/sim_wings.py（作者 2026-12-08 看過 GIF 定稿）；遊戲版算式另有 port_check.py 逐行翻成 numpy 驗證。
/// 模擬的長度單位是像素、身高 278px；這裡一律換成「× 角色高」（÷278）。**改這裡的算式要連模擬一起改**。
///
/// ── 黑翼怎麼看得見 ──
/// 半透明黑疊在暗地板上幾乎看不出來，所以黑翼外圍一圈紫色輪廓光、白翼一圈白金光暈（光只在輪廓外，不墊在本體底下）；
/// 黑羽毛也一樣：本體用翅膀圖上的深灰棕（不是純黑）＋右半亮面＋外圍柔和紫光暈（第一版只剩紫羽軸一條線，作者說像針葉）。
///
/// ── 骨架同 BloodlineFoxTail ──
/// 獨立物件、每幀重建網格、兩個 renderer（後層 −1＝翅膀虛影＋落點在角色後方的羽毛；前層 +2＝落點在腳前的羽毛，每幀依目前腳底重新分）；
/// 趴著／倒下時整個收掉；Time.deltaTime 累加；面向左時整組鏡射（序列圖鏡射後黑白兩側對調，虛影跟著對調）。
/// 觸發只看時間（作者 2026-12-08：跟天狐一樣），走路、攻擊中也照演——翅膀位置以 idle 的六片為準。
/// </summary>
[DisallowMultipleComponent]
public class BloodlineWingGhost : MonoBehaviour
{
    const string ShaderPath = "Shaders/BloodlineWingGhost";
    const string BlackTexPath = "VfxEffects/BloodlineWingGhost/wing_black";
    const string WhiteTexPath = "VfxEffects/BloodlineWingGhost/wing_white";
    /// <summary>模擬的身高（px），用來把模擬裡的像素量換成「× 角色高」。</summary>
    const float SimH = 278f;

    [Header("出現節奏（秒）")]
    public float IntervalMin = 20f;
    public float IntervalMax = 30f;
    public float FirstDelayMin = 2f;
    public float FirstDelayMax = 4f;

    [Header("刺出放大")]
    public float AppearTime = 0.25f;
    public float ThrustTime = 0.40f;
    /// <summary>六片刺出的先後差。</summary>
    public float ThrustStagger = 0.05f;
    public float ThrustOvershoot = 1.4f;
    public float HoldTime = 0.45f;
    /// <summary>放大到幾倍。</summary>
    public float ScaleTo = 2.0f;
    /// <summary>沿原本方向推出去多遠（× 角色高）。</summary>
    public float Push = 0.22f;

    [Header("崩解")]
    public float DissolveTime = 0.8f;
    public float DissolveStagger = 0.25f;

    [Header("羽毛（× 角色高）")]
    public int FeathersPerWing = 26;
    public float FeatherLength = 0.11f;
    public float LandFadeStart = 0.45f;
    public float LandFadeEnd = 1.3f;

    /// <summary>
    /// 六片翅膀在序列圖上的位置（idle 第 1 張量的；× 角色高，原點＝腳底，x 正＝面向那邊）。
    /// 黑三片在背後（x 負）、白三片在面前那側。⚠ 換了路西法的序列圖要重量。
    /// </summary>
    public Slot[] Slots =
    {
        new Slot { White = false, Root = new Vector2(-0.1223f, 0.8201f), Tip = new Vector2(-0.5108f, 0.9712f) },
        new Slot { White = false, Root = new Vector2(-0.1367f, 0.7266f), Tip = new Vector2(-0.5324f, 0.7410f) },
        new Slot { White = false, Root = new Vector2(-0.1367f, 0.6331f), Tip = new Vector2(-0.4892f, 0.4317f) },
        new Slot { White = true, Root = new Vector2(0.0791f, 0.8201f), Tip = new Vector2(0.5036f, 0.9640f) },
        new Slot { White = true, Root = new Vector2(0.0863f, 0.7266f), Tip = new Vector2(0.5396f, 0.7410f) },
        new Slot { White = true, Root = new Vector2(0.0863f, 0.6331f), Tip = new Vector2(0.5180f, 0.5180f) },
    };

    [System.Serializable]
    public class Slot { public bool White; public Vector2 Root, Tip; }

    const float MaxShowTime = 15f;
    const int BackOffset = -1;
    const int FrontOffset = 2;
    /// <summary>輪廓光半徑（× 角色高）＝模擬的 8px。</summary>
    const float GlowRadius = 8f / SimH;

    // ── 兩張翅膀圖的根點、尖點（貼圖像素，v 往上；離線量的，見 BLOODLINE §5b）──
    static readonly Vector2 BlackRoot = new Vector2(46.9f, 306.5f), BlackTip = new Vector2(719f, 587f);
    static readonly Vector2 WhiteRoot = new Vector2(46.9f, 302.5f), WhiteTip = new Vector2(725f, 582f);

    // 羽毛出生點候選（貼圖 uv x, uv y（v 往上）, 沿根→尖的進度 u）：不透明像素隨機取 64 個，每片翅膀再從中抽 FeathersPerWing 個
    static readonly float[] BlackPts =
    {
        0.495f,0.635f,0.434f, 0.336f,0.717f,0.313f, 0.121f,0.185f,0.000f, 0.652f,0.391f,0.502f, 0.391f,0.274f,0.225f, 0.417f,0.370f,0.279f, 0.365f,0.172f,0.168f, 0.296f,0.534f,0.219f,
        0.829f,0.544f,0.713f, 0.556f,0.810f,0.545f, 0.615f,0.717f,0.570f, 0.447f,0.106f,0.224f, 0.598f,0.714f,0.554f, 0.296f,0.478f,0.201f, 0.675f,0.402f,0.527f, 0.230f,0.529f,0.156f,
        0.484f,0.316f,0.324f, 0.501f,0.707f,0.462f, 0.538f,0.342f,0.381f, 0.270f,0.508f,0.187f, 0.298f,0.519f,0.216f, 0.514f,0.305f,0.348f, 0.219f,0.286f,0.070f, 0.286f,0.249f,0.120f,
        0.289f,0.163f,0.096f, 0.161f,0.584f,0.110f, 0.711f,0.480f,0.584f, 0.154f,0.308f,0.017f, 0.432f,0.261f,0.258f, 0.781f,0.650f,0.702f, 0.905f,0.657f,0.819f, 0.842f,0.618f,0.748f,
        0.127f,0.633f,0.094f, 0.208f,0.108f,0.004f, 0.528f,0.187f,0.324f, 0.484f,0.072f,0.247f, 0.454f,0.135f,0.239f, 0.869f,0.502f,0.737f, 0.326f,0.500f,0.236f, 0.509f,0.251f,0.326f,
        0.153f,0.672f,0.130f, 0.348f,0.596f,0.286f, 0.107f,0.481f,0.029f, 0.563f,0.434f,0.433f, 0.336f,0.705f,0.309f, 0.492f,0.231f,0.305f, 0.271f,0.717f,0.253f, 0.429f,0.453f,0.316f,
        0.239f,0.364f,0.113f, 0.147f,0.593f,0.100f, 0.809f,0.476f,0.673f, 0.631f,0.712f,0.584f, 0.646f,0.567f,0.552f, 0.726f,0.455f,0.590f, 0.554f,0.293f,0.381f, 0.457f,0.103f,0.231f,
        0.054f,0.517f,0.000f, 0.267f,0.758f,0.262f, 0.572f,0.407f,0.434f, 0.217f,0.111f,0.014f, 0.552f,0.453f,0.429f, 0.142f,0.323f,0.011f, 0.105f,0.446f,0.015f, 0.217f,0.714f,0.203f,
    };
    static readonly float[] WhitePts =
    {
        0.559f,0.348f,0.407f, 0.569f,0.180f,0.364f, 0.645f,0.560f,0.551f, 0.181f,0.615f,0.139f, 0.393f,0.815f,0.396f, 0.719f,0.414f,0.575f, 0.636f,0.273f,0.455f, 0.276f,0.396f,0.159f,
        0.569f,0.353f,0.417f, 0.299f,0.630f,0.253f, 0.171f,0.601f,0.125f, 0.509f,0.384f,0.371f, 0.336f,0.037f,0.105f, 0.479f,0.306f,0.320f, 0.254f,0.626f,0.210f, 0.558f,0.667f,0.503f,
        0.779f,0.733f,0.728f, 0.569f,0.837f,0.566f, 0.366f,0.679f,0.329f, 0.150f,0.166f,0.000f, 0.282f,0.173f,0.098f, 0.091f,0.222f,0.000f, 0.269f,0.720f,0.252f, 0.396f,0.243f,0.224f,
        0.370f,0.567f,0.299f, 0.472f,0.683f,0.429f, 0.377f,0.652f,0.331f, 0.516f,0.202f,0.322f, 0.349f,0.742f,0.333f, 0.404f,0.329f,0.258f, 0.704f,0.491f,0.584f, 0.094f,0.351f,0.000f,
        0.653f,0.351f,0.495f, 0.119f,0.621f,0.084f, 0.341f,0.750f,0.329f, 0.447f,0.115f,0.233f, 0.289f,0.194f,0.110f, 0.685f,0.587f,0.596f, 0.332f,0.591f,0.271f, 0.407f,0.767f,0.394f,
        0.280f,0.514f,0.200f, 0.457f,0.492f,0.357f, 0.297f,0.100f,0.089f, 0.629f,0.421f,0.494f, 0.449f,0.762f,0.432f, 0.637f,0.482f,0.520f, 0.453f,0.114f,0.237f, 0.033f,0.548f,0.000f,
        0.310f,0.525f,0.230f, 0.112f,0.508f,0.042f, 0.548f,0.362f,0.401f, 0.353f,0.175f,0.164f, 0.251f,0.628f,0.208f, 0.347f,0.711f,0.322f, 0.274f,0.253f,0.115f, 0.397f,0.567f,0.324f,
        0.196f,0.652f,0.165f, 0.325f,0.450f,0.221f, 0.471f,0.267f,0.300f, 0.326f,0.409f,0.210f, 0.413f,0.645f,0.363f, 0.363f,0.793f,0.362f, 0.216f,0.694f,0.195f, 0.840f,0.616f,0.749f,
    };

    class Wing
    {
        public Slot slot;
        public float delay, disDelay, sway;
        public int[] picks;          // 羽毛出生點（候選表的索引）
        public bool[] spawned;
        // 本幀的變換
        public bool visible, mirror;
        public Vector2 rootW;
        public float ang, scale, appear, d;
    }

    class Feather
    {
        public bool white;
        public Vector2 p, vel;
        public float vt, sw, sf, sp, rock, baseAng, spin, flip, fr, size, gy;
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
    Texture2D _texB, _texW;
    bool _built;

    float _wait;
    float _t = -1f;
    readonly List<Wing> _wings = new List<Wing>();
    readonly List<Feather> _feathers = new List<Feather>();

    readonly List<Vector3> _vB = new List<Vector3>(), _vF = new List<Vector3>();
    readonly List<Vector2> _u0B = new List<Vector2>(), _u0F = new List<Vector2>();
    readonly List<Vector2> _u1B = new List<Vector2>(), _u1F = new List<Vector2>();
    readonly List<Vector2> _u2B = new List<Vector2>(), _u2F = new List<Vector2>();
    readonly List<Vector4> _u3B = new List<Vector4>(), _u3F = new List<Vector4>();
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
        var sh = Resources.Load<Shader>(ShaderPath);   // 專案慣例：Shader.Find 打包後容易是 null
        _texB = LoadTex(BlackTexPath);
        _texW = LoadTex(WhiteTexPath);
        if (sh == null) Debug.LogWarning($"[BloodlineWingGhost] 找不到 Resources/{ShaderPath}，六翼虛影不顯示。");
        else if (_texB == null || _texW == null) Debug.LogWarning($"[BloodlineWingGhost] 找不到翅膀圖 Resources/{BlackTexPath} 或 {WhiteTexPath}，六翼虛影不顯示。");
        else
        {
            _mat = new Material(sh) { hideFlags = HideFlags.HideAndDontSave };
            _mat.SetTexture("_BlackTex", _texB);
            _mat.SetTexture("_WhiteTex", _texW);
        }

        _go = new GameObject("BloodlineWingGhost");
        // ⚠ 獨立物件、不是玩家子物件（同 BloodlineTentacle／BloodlineFoxTail：子物件會被角色 localScale／flipX 二次影響）。
        _go.transform.SetParent(transform.parent, false);
        _go.transform.position = Vector3.zero;
        _meshB = NewMesh("BloodlineWingGhostBack");
        _meshF = NewMesh("BloodlineWingGhostFront");
        _mrB = NewChild("Back", _meshB);
        _mrF = NewChild("Front", _meshF);
    }

    static Texture2D LoadTex(string path)
    {
        var tex = Resources.Load<Texture2D>(path);
        if (tex != null) return tex;
        var spr = Resources.Load<Sprite>(path);
        return spr != null ? spr.texture : null;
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

    float DissolveStart => AppearTime + ThrustTime + ThrustStagger * (Slots.Length - 1) + HoldTime;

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

        UpdateWings(H, feet, facing);
        SpawnFeathers(H, feet, facing);
        StepFeathers(dt, H);

        bool wingsDone = _t > DissolveStart + DissolveStagger + DissolveTime;
        bool allDone = true;
        foreach (var w in _wings) foreach (bool s in w.spawned) if (!s) { allDone = false; break; }
        if (allDone) foreach (var f in _feathers) if (f.landed < 0f || f.alpha > 0f) { allDone = false; break; }
        if ((wingsDone && allDone) || _t > MaxShowTime)
        {
            StopShow();
            _wait = Random.Range(IntervalMin, Mathf.Max(IntervalMin, IntervalMax));
            return;
        }

        BuildMesh(H, feet);
    }

    void StopShow()
    {
        _t = -1f;
        _wings.Clear();
        _feathers.Clear();
        if (_mrB != null) _mrB.enabled = false;
        if (_mrF != null) _mrF.enabled = false;
    }

    void BeginShow()
    {
        _t = 0f;
        _wings.Clear();
        _feathers.Clear();
        int n = Slots.Length;
        var dis = new List<float>();
        for (int i = 0; i < n; i++) dis.Add(n > 1 ? DissolveStagger * i / (n - 1) : 0f);
        for (int i = dis.Count - 1; i > 0; i--) { int k = Random.Range(0, i + 1); (dis[i], dis[k]) = (dis[k], dis[i]); }
        for (int i = 0; i < n; i++)
        {
            int cand = (Slots[i].White ? WhitePts.Length : BlackPts.Length) / 3;
            int m = Mathf.Min(FeathersPerWing, cand);
            var idx = new List<int>(); for (int k = 0; k < cand; k++) idx.Add(k);
            for (int k = idx.Count - 1; k > 0; k--) { int j = Random.Range(0, k + 1); (idx[k], idx[j]) = (idx[j], idx[k]); }
            _wings.Add(new Wing
            {
                slot = Slots[i], delay = ThrustStagger * i, disDelay = dis[i], sway = Random.Range(0f, 6.28f),
                picks = idx.GetRange(0, m).ToArray(), spawned = new bool[m],
            });
        }
    }

    static float SS(float e0, float e1, float x) { x = Mathf.Clamp01((x - e0) / (e1 - e0)); return x * x * (3f - 2f * x); }
    static float EaseOutBack(float u, float k) { u = Mathf.Clamp01(u); float u1 = u - 1f; return 1f + (k + 1f) * u1 * u1 * u1 + k * u1 * u1; }

    static Vector2 ToWorld(Vector2 local, float H, Vector2 feet, float facing) => feet + new Vector2(local.x * facing * H, local.y * H);

    Texture2D TexOf(Wing w) => w.slot.White ? _texW : _texB;
    static Vector2 TexRoot(bool white) => white ? WhiteRoot : BlackRoot;
    static Vector2 TexTip(bool white) => white ? WhiteTip : BlackTip;

    /// <summary>貼圖像素（v 往上、未鏡射）→ 世界座標。</summary>
    Vector2 TexToWorld(Wing w, Vector2 texel)
    {
        var tex = TexOf(w);
        Vector2 root = TexRoot(w.slot.White);
        if (w.mirror) { texel.x = tex.width - texel.x; root.x = tex.width - root.x; }
        Vector2 v = (texel - root) * w.scale;
        float c = Mathf.Cos(w.ang), s = Mathf.Sin(w.ang);
        return w.rootW + new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
    }

    /// <summary>每片虛影本幀的位置、方向、大小、浮現、崩解（＝模擬 wing_xform）。</summary>
    void UpdateWings(float H, Vector2 feet, float facing)
    {
        foreach (var w in _wings)
        {
            float t = _t;
            w.appear = SS(0f, AppearTime, t);
            float u = (t - AppearTime - w.delay) / ThrustTime;
            float k = u > 0f ? EaseOutBack(u, ThrustOvershoot) : 0f;
            Vector2 dirL = w.slot.Tip - w.slot.Root; float lenL = dirL.magnitude; Vector2 dirN = dirL / Mathf.Max(1e-5f, lenL);
            Vector2 rootL = w.slot.Root + dirN * Push * k;
            float lenNow = lenL * (1f + (ScaleTo - 1f) * k);
            Vector2 rootW = ToWorld(rootL, H, feet, facing), tipW = ToWorld(rootL + dirN * lenNow, H, feet, facing);
            w.mirror = tipW.x < rootW.x;     // 翼尖在左邊就用鏡射的貼圖座標（面向左時黑白兩側對調）
            var tex = TexOf(w);
            Vector2 tr = TexRoot(w.slot.White), tt = TexTip(w.slot.White);
            if (w.mirror) { tr.x = tex.width - tr.x; tt.x = tex.width - tt.x; }
            Vector2 texAx = tt - tr;
            Vector2 wAx = tipW - rootW;
            w.ang = Mathf.Atan2(wAx.y, wAx.x) - Mathf.Atan2(texAx.y, texAx.x);
            w.ang += 2f * Mathf.Deg2Rad * Mathf.Sin(2.4f * t + w.sway) * SS(0.3f, 1f, Mathf.Max(u, 0f));   // 停住時輕輕呼吸
            w.scale = wAx.magnitude / Mathf.Max(1e-5f, texAx.magnitude);
            w.rootW = rootW;
            float ud = (t - DissolveStart - w.disDelay) / DissolveTime;
            w.d = 1f - Mathf.Pow(Mathf.Clamp01(ud), 1.3f);
            w.visible = w.appear > 0f && w.d > 0.01f;
        }
    }

    /// <summary>崩解前緣掃過的出生點長出羽毛（＝模擬 spawn_feathers）。</summary>
    void SpawnFeathers(float H, Vector2 feet, float facing)
    {
        float px = H / SimH;
        foreach (var w in _wings)
        {
            if (w.d >= 0.999f) continue;
            float[] pts = w.slot.White ? WhitePts : BlackPts;
            var tex = TexOf(w);
            Vector2 rootSlotW = ToWorld(w.slot.Root, H, feet, facing);
            for (int k = 0; k < w.picks.Length; k++)
            {
                int pi = w.picks[k] * 3;
                if (w.spawned[k] || w.d >= pts[pi + 2]) continue;
                w.spawned[k] = true;
                Vector2 p = TexToWorld(w, new Vector2(pts[pi] * tex.width, pts[pi + 1] * tex.height));
                Vector2 outward = (p - rootSlotW); outward = outward.sqrMagnitude > 1e-8f ? outward.normalized : Vector2.up;
                _feathers.Add(new Feather
                {
                    white = w.slot.White, p = p,
                    vel = (outward * Random.Range(10f, 40f) + new Vector2(Random.Range(-20f, 20f), Random.Range(10f, 45f))) * px,
                    vt = Random.Range(70f, 105f) * px, sw = Random.Range(25f, 55f) * px, sf = Random.Range(0.7f, 1.3f), sp = Random.Range(0f, 6.28f),
                    rock = Random.Range(25f, 45f), baseAng = Random.Range(0f, 360f), spin = Random.Range(-60f, 60f),
                    flip = Random.Range(0f, 6.28f), fr = Random.Range(2f, 4.5f), size = Random.Range(0.75f, 1.2f),
                    gy = feet.y - Random.Range(-0.12f, 0.10f) * H,
                });
            }
        }
    }

    /// <summary>羽毛物理（＝模擬 step_feathers）：慢慢落、左右飄、像鐘擺一樣搖、翻面；落地平躺再淡出。</summary>
    void StepFeathers(float dt, float H)
    {
        float g = 170f / SimH * H;
        foreach (var f in _feathers)
        {
            if (f.landed < 0f)
            {
                f.alpha = Mathf.Min(1f, f.alpha + dt / 0.1f);
                f.vel.y = Mathf.Max(f.vel.y - g * dt, -f.vt);
                f.vel.x *= 1f - 1.2f * dt;
                f.p.x += (f.vel.x + f.sw * Mathf.Sin(6.28f * f.sf * _t + f.sp)) * dt;
                f.p.y += f.vel.y * dt;
                f.baseAng += f.spin * dt;
                f.flip += f.fr * dt;
                if (f.p.y <= f.gy) { f.p.y = f.gy; f.landed = _t; }
            }
            else f.alpha = 1f - SS(LandFadeStart, LandFadeEnd, _t - f.landed);
        }
    }

    // ───────────────────────── 網格 ─────────────────────────

    void BuildMesh(float H, Vector2 feet)
    {
        _vB.Clear(); _u0B.Clear(); _u1B.Clear(); _u2B.Clear(); _u3B.Clear(); _cB.Clear(); _tB.Clear();
        _vF.Clear(); _u0F.Clear(); _u1F.Clear(); _u2F.Clear(); _u3F.Clear(); _cF.Clear(); _tF.Clear();
        _w2l = _go.transform.worldToLocalMatrix;

        // 後層（＝模擬）：後方羽毛 → 六片虛影；前層：腳前的羽毛
        float frontLine = feet.y + 0.02f * H;
        foreach (var f in _feathers) if (f.alpha > 0f && f.gy >= frontLine) AddFeather(f, H, false);
        foreach (var w in _wings) if (w.visible) AddWing(w, H);
        foreach (var f in _feathers) if (f.alpha > 0f && f.gy < frontLine) AddFeather(f, H, true);

        Upload(_meshB, _vB, _u0B, _u1B, _u2B, _u3B, _cB, _tB);
        Upload(_meshF, _vF, _u0F, _u1F, _u2F, _u3F, _cF, _tF);

        float baseY = transform.position.y + (_ysort != null ? _ysort.FeetYOffset : 0f);
        int order = MapDepthSort.Order(baseY, 0);
        if (_hostSr != null) { _mrB.sortingLayerID = _hostSr.sortingLayerID; _mrF.sortingLayerID = _hostSr.sortingLayerID; }
        _mrB.sortingOrder = order + BackOffset;
        _mrF.sortingOrder = order + FrontOffset;
        _mrB.enabled = _vB.Count > 0;
        _mrF.enabled = _vF.Count > 0;
    }

    void AddWing(Wing w, float H)
    {
        var tex = TexOf(w);
        float tw = tex.width, th = tex.height;
        float rTex = GlowRadius * H / Mathf.Max(1e-6f, w.scale);   // 輪廓光半徑（貼圖像素）
        float m = rTex * 1.6f + 2f;                                 // 方片往外多留一圈給輪廓光
        Vector2 root = TexRoot(w.slot.White), tip = TexTip(w.slot.White);
        var rt = new Vector4(root.x, root.y, tip.x, tip.y);
        var col = new Color(rTex / tw, rTex / th, 0f, 1f);
        int b = _vB.Count;
        Vector2[] corners = { new Vector2(-m, -m), new Vector2(tw + m, -m), new Vector2(tw + m, th + m), new Vector2(-m, th + m) };
        foreach (var c in corners)
        {
            _vB.Add(_w2l.MultiplyPoint3x4(TexToWorld(w, c)));
            _u0B.Add(new Vector2(c.x / tw, c.y / th));                // uv 一律是未鏡射的貼圖座標；鏡射由頂點位置做掉
            _u1B.Add(new Vector2(w.d, w.appear));
            _u2B.Add(new Vector2(w.slot.White ? 1f : 0f, 0f));
            _u3B.Add(rt);
            _cB.Add(col);
        }
        _tB.Add(b); _tB.Add(b + 1); _tB.Add(b + 2);
        _tB.Add(b); _tB.Add(b + 2); _tB.Add(b + 3);
    }

    // 羽毛方片的本地座標範圍（含黑羽光暈）
    static readonly Vector2[] FeatherCorners =
    {
        new Vector2(-0.36f, -0.58f), new Vector2(0.42f, -0.58f), new Vector2(0.42f, 0.58f), new Vector2(-0.36f, 0.58f),
    };

    void AddFeather(Feather f, float H, bool front)
    {
        var vs = front ? _vF : _vB; var u0 = front ? _u0F : _u0B; var u1 = front ? _u1F : _u1B;
        var u2 = front ? _u2F : _u2B; var u3 = front ? _u3F : _u3B; var cs = front ? _cF : _cB; var ts = front ? _tF : _tB;
        float ang, sx, sy;
        float wmul = f.white ? 1.0f : 1.35f;          // 黑羽加寬（作者：像一根針）
        float fm = f.white ? 0.45f : 0.65f;           // 翻面時最窄壓到多少
        if (f.landed < 0f)
        {
            ang = f.baseAng + f.rock * Mathf.Sin(6.28f * f.sf * _t + f.sp);
            sx = fm + (1f - fm) * Mathf.Abs(Mathf.Cos(f.flip)); sy = 1f;
        }
        else { ang = f.baseAng; sx = 1f; sy = 0.5f; }  // 平躺在地上（透視壓扁）
        float r = ang * Mathf.Deg2Rad, cr = Mathf.Cos(r), sr = Mathf.Sin(r);
        float L = FeatherLength * H * f.size;
        int b = vs.Count;
        var col = new Color(1f, 1f, 1f, f.alpha);
        foreach (var c in FeatherCorners)
        {
            float x = c.x * sx * wmul * L, y = c.y * L;
            Vector2 wp = f.p + new Vector2(x * cr - y * sr, (x * sr + y * cr) * sy);
            vs.Add(_w2l.MultiplyPoint3x4(wp));
            u0.Add(c);
            u1.Add(Vector2.zero);
            u2.Add(new Vector2(f.white ? 1f : 0f, 1f));
            u3.Add(Vector4.zero);
            cs.Add(col);
        }
        ts.Add(b); ts.Add(b + 1); ts.Add(b + 2);
        ts.Add(b); ts.Add(b + 2); ts.Add(b + 3);
    }

    static void Upload(Mesh m, List<Vector3> v, List<Vector2> u0, List<Vector2> u1, List<Vector2> u2, List<Vector4> u3, List<Color> c, List<int> t)
    {
        m.Clear();
        m.SetVertices(v);
        m.SetUVs(0, u0);
        m.SetUVs(1, u1);
        m.SetUVs(2, u2);
        m.SetUVs(3, u3);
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
        _wings.Clear();
        _feathers.Clear();
        _t = -1f;
        _built = false;
    }

    void OnDisable() { Clear(); }
    void OnDestroy() { Clear(); }
}
