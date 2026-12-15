using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 第三階血統的「黑日」——每隔 20～30 秒（隨機），三足金烏背後升起一顆黑色太陽（直徑約一個身高、金色日冕）到頭頂上方，
/// 停住後用金線逐筆描出漢代拓片式的三足金烏（S 形長頸、細喙、圓身羽紋、往後揚起的一束平行長尾、三隻細長腳、胸前斑點），描完亮一下、再停一秒，整顆淡出。
/// 只是外觀、不打怪。目前只有夜鴉系列第三階 三足金烏（表B `SunStyle` = <c>BlackSun</c>）。
/// 見 readme/BLOODLINE.md §5b〈`SunStyle`：黑日〉。
///
/// ── 對照模擬 ──
/// 動作與外觀照 tools/art/bloodline_Nightcrowborn/fx/sim.py（2026-12-14 給作者看過 GIF）；線稿筆畫照 crow3.py（漢代拓片版）。
/// 長度單位：H＝角色可見身高（<see cref="PlayerController.ScaledCharacterHeight"/>）、R＝太陽半徑。**改這裡的算式或筆畫要連模擬一起改**。
///
/// ── 做法 ──
/// 一個方片（uv＝以太陽中心為原點、R 為單位的座標）＋ shader Custom/BloodlineBlackSun 算日冕、黑盤、金環；
/// 金烏線稿＝一張 256² 的距離貼圖（R＝離「已經描出來的線」多遠）：描線期間每幀把新描到的那一小段補進去（取最小）再上傳，
/// shader 用距離算金線核心與光暈＝逐筆描出。（第一版用「描線順序＋最近筆畫」的靜態貼圖，筆畫靠近時還沒描的那筆會吃掉已描那筆的光暈，作廢。）
/// 線寬、光暈寬都在 shader 裡即時算，Inspector 可直接調。
///
/// ── 骨架同 BloodlineWingGhost ──
/// 獨立物件（parent＝玩家的父節點）、每幀重擺方片；畫在角色之下（排序 −1）；趴著／倒下時收掉並重新倒數；Time.deltaTime 累加（暫停凍住）。
/// 觸發只看時間（同天狐、路西法），走路、攻擊中也照演；位置每幀跟著腳底走。金烏面向在升起那一刻鎖定（中途轉身不翻面）。
/// </summary>
[DisallowMultipleComponent]
public class BloodlineBlackSun : MonoBehaviour
{
    const string ShaderPath = "Shaders/BloodlineBlackSun";

    [Header("出現節奏（秒）")]
    public float IntervalMin = 20f;
    public float IntervalMax = 30f;
    public float FirstDelayMin = 2f;
    public float FirstDelayMax = 4f;

    [Header("太陽（× 角色高）")]
    /// <summary>太陽直徑。</summary>
    public float SunDiameter = 1.0f;
    /// <summary>升起起點（太陽中心離腳底多高）：身體中段、被角色擋住一部分＝「從背後升起」。</summary>
    public float StartY = 0.45f;
    /// <summary>最後停的高度（太陽中心）：1.52＝底緣約在 1.02H＝整顆在頭頂上方（作者 2026-12-14 選）。</summary>
    public float EndY = 1.52f;
    /// <summary>升起時從幾倍大小長到 1。</summary>
    public float StartScale = 0.75f;

    [Header("時間軸（秒）")]
    public float RiseTime = 1.2f;
    /// <summary>升起開頭淡入多久。</summary>
    public float AppearTime = 0.5f;
    /// <summary>升到頂後停多久才開始描金烏。</summary>
    public float SettleTime = 0.1f;
    public float DrawTime = 1.5f;
    /// <summary>描完後停多久（作者：畫出後再過一秒）。</summary>
    public float HoldTime = 1.0f;
    public float FadeTime = 0.8f;
    /// <summary>描完那一下變亮的衰減時間。</summary>
    public float FlashTime = 0.25f;
    public float FlashGain = 0.7f;

    [Header("金烏線稿（× 太陽半徑 R）")]
    /// <summary>線稿空間 ±1 對應幾 R（0.92＝線稿貼近盤面邊緣但不碰金環）。</summary>
    public float CrowScale = 0.92f;
    /// <summary>金線核心全寬。</summary>
    public float LineWidth = 0.032f;
    /// <summary>金線光暈半徑。</summary>
    public float GlowWidth = 0.10f;

    const float MaxShowTime = 15f;
    const int BackOffset = -1;
    /// <summary>方片半寬（× R）：日冕外圈到這裡已經淡掉。</summary>
    const float Quad = 1.9f;

    // ───────────── 三足金烏線稿（漢代拓片版，2026-12-14 作者給參考：漢畫像石日中鳥拓片，「大概像這種感覺，直接做」）─────────────
    // 由 tools/art/bloodline_Nightcrowborn/fx/crow3.py 產生；單位圓半徑 1、y 往上、面向 +x（參考圖面向左，這裡鏡射）。**改造型改 crow3.py 再重新產生這兩個陣列**。
    // 依序描；Sharp 的筆畫是折線（腳爪尖角），其他用 Catmull-Rom 平滑（每段 10 點）。
    // （之前兩版：簡筆側身鳥被嫌「像小孩塗鴉」；青銅器雲紋版沒採用。）
    static readonly float[][] Strokes =
    {
        // 0 喙上緣＋頭頂＋S 頸背＋背
        new[] { 0.64f,0.56f, 0.5f,0.61f, 0.42f,0.65f, 0.33f,0.65f, 0.27f,0.59f, 0.25f,0.48f, 0.27f,0.37f, 0.22f,0.25f, 0.1f,0.15f, -0.06f,0.1f, -0.2f,0.07f },
        // 1 喙下緣＋喉＋S 頸前＋挺胸＋圓腹
        new[] { 0.64f,0.56f, 0.48f,0.53f, 0.4f,0.49f, 0.37f,0.41f, 0.4f,0.31f, 0.45f,0.18f, 0.45f,0.02f, 0.36f,-0.15f, 0.18f,-0.28f, -0.04f,-0.31f, -0.2f,-0.25f, -0.28f,-0.16f },
        // 2 翅膀外形
        new[] { 0.32f,0.12f, 0.18f,0.05f, 0.02f,-0.04f, -0.14f,-0.11f, -0.26f,-0.14f },
        // 3 翅膀羽紋 1
        new[] { 0.3f,0.03f, 0.18f,-0.01f, 0.06f,-0.04f },
        // 4 翅膀羽紋 2
        new[] { 0.26f,-0.06f, 0.14f,-0.1f, 0.04f,-0.13f },
        // 5 翅膀羽紋 3
        new[] { 0.2f,-0.14f, 0.08f,-0.18f, 0f,-0.21f },
        // 6 翅膀羽紋 4
        new[] { 0.12f,-0.21f, 0f,-0.25f, -0.06f,-0.28f },
        // 7 尾羽 1（最上）
        new[] { -0.14f,0.08f, -0.289f,0.345f, -0.321f,0.604f, -0.28f,0.78f },
        // 8 尾羽 2
        new[] { -0.17f,0.028f, -0.341f,0.282f, -0.383f,0.529f, -0.344f,0.696f },
        // 9 尾羽 3
        new[] { -0.2f,-0.024f, -0.393f,0.219f, -0.446f,0.454f, -0.408f,0.612f },
        // 10 尾羽 4
        new[] { -0.23f,-0.076f, -0.445f,0.155f, -0.508f,0.379f, -0.472f,0.528f },
        // 11 尾羽 5
        new[] { -0.26f,-0.128f, -0.497f,0.092f, -0.571f,0.304f, -0.536f,0.444f },
        // 12 尾羽 6（最下）
        new[] { -0.29f,-0.18f, -0.549f,0.029f, -0.633f,0.229f, -0.6f,0.36f },
        // 13 尾束外緣
        new[] { -0.28f,0.78f, -0.44f,0.72f, -0.57f,0.6f, -0.64f,0.46f, -0.6f,0.36f },
        // 14 左腳（三爪）
        new[] { -0.06f,-0.31f, -0.07f,-0.52f, -0.12f,-0.72f, -0.21f,-0.76f, -0.12f,-0.72f, -0.1f,-0.8f, -0.12f,-0.72f, -0.03f,-0.75f },
        // 15 中腳
        new[] { 0.1f,-0.3f, 0.11f,-0.52f, 0.08f,-0.72f, -0.01f,-0.76f, 0.08f,-0.72f, 0.1f,-0.8f, 0.08f,-0.72f, 0.17f,-0.75f },
        // 16 右腳
        new[] { 0.24f,-0.24f, 0.275f,-0.52f, 0.27f,-0.72f, 0.18f,-0.76f, 0.27f,-0.72f, 0.29f,-0.8f, 0.27f,-0.72f, 0.36f,-0.75f },
        // 17 眼
        new[] { 0.435f,0.58f, 0.425f,0.605f, 0.4f,0.615f, 0.375f,0.605f, 0.365f,0.58f, 0.375f,0.555f, 0.4f,0.545f, 0.425f,0.555f, 0.435f,0.58f },
        // 18 胸前斑點 1
        new[] { 0.385f,0.24f, 0.375f,0.254f, 0.358f,0.249f, 0.358f,0.231f, 0.375f,0.226f, 0.385f,0.24f },
        // 19 斑點 2
        new[] { 0.405f,0.12f, 0.395f,0.134f, 0.378f,0.129f, 0.378f,0.111f, 0.395f,0.106f, 0.405f,0.12f },
        // 20 斑點 3
        new[] { 0.395f,0f, 0.385f,0.014f, 0.368f,0.009f, 0.368f,-0.009f, 0.385f,-0.014f, 0.395f,-0f },
        // 21 斑點 4
        new[] { 0.315f,-0.11f, 0.305f,-0.096f, 0.288f,-0.101f, 0.288f,-0.119f, 0.305f,-0.124f, 0.315f,-0.11f },
        // 22 斑點 5
        new[] { 0.215f,-0.2f, 0.205f,-0.186f, 0.188f,-0.191f, 0.188f,-0.209f, 0.205f,-0.214f, 0.215f,-0.2f },
    };
    static readonly bool[] Sharp = { false, false, false, false, false, false, false, false, false, false, false, false, false, false, true, true, true, false, false, false, false, false, false };
    const int LineTexSize = 256;
    /// <summary>距離貼圖存到多遠（線稿空間）；超過＝沒有線。</summary>
    const float LineDistMax = 0.25f;

    // 全域共用的線稿幾何（平滑後的折線、每段的累積弧長）
    static Vector2[] s_segA, s_segB;
    static float[] s_segS0, s_segS1;
    static float s_totalLen;

    string _style;
    PlayerController _pc;
    PlayerAnimator _anim;
    YSortByFeet _ysort;
    SpriteRenderer _hostSr;

    GameObject _go;
    MeshRenderer _mr;
    Mesh _mesh;
    Material _mat;
    bool _built;

    float _wait;
    float _t = -1f;
    float _sunTime;
    float _facing = 1f;
    readonly Vector3[] _verts = new Vector3[4];

    // 描線用的距離貼圖（每個實例一張）：只存「已經描出來的線」的距離，每幀把新描到的那一小段補進去（取最小）。
    Texture2D _lineTex;
    float[] _dist;
    Color32[] _px;
    float _drawnLen;

    static readonly int IdAlpha = Shader.PropertyToID("_Alpha");
    static readonly int IdSunTime = Shader.PropertyToID("_SunTime");
    static readonly int IdQuad = Shader.PropertyToID("_Quad");
    static readonly int IdPixelR = Shader.PropertyToID("_PixelR");
    static readonly int IdProg = Shader.PropertyToID("_Prog");
    static readonly int IdFlash = Shader.PropertyToID("_Flash");
    static readonly int IdFacing = Shader.PropertyToID("_Facing");
    static readonly int IdCrowScale = Shader.PropertyToID("_CrowScale");
    static readonly int IdLineDistMax = Shader.PropertyToID("_LineDistMax");
    static readonly int IdLineWidth = Shader.PropertyToID("_LineWidth");
    static readonly int IdGlowWidth = Shader.PropertyToID("_GlowWidth");
    static readonly int IdTip = Shader.PropertyToID("_Tip");

    void Awake()
    {
        _pc = GetComponent<PlayerController>();
        _anim = GetComponent<PlayerAnimator>();
        _ysort = GetComponent<YSortByFeet>();
        _hostSr = GetComponent<SpriteRenderer>();
        if (_hostSr == null) _hostSr = GetComponentInChildren<SpriteRenderer>();
    }

    /// <summary>設定樣式；留空 = 關掉這一層。重複傳同樣的值不會重建。目前只有 <c>BlackSun</c>。</summary>
    public void SetStyle(string style)
    {
        style = string.IsNullOrWhiteSpace(style) ? null : style.Trim();
        if (style == null) { _style = null; Clear(); return; }
        if (style == _style && _built) return;
        if (style != "BlackSun") Debug.LogWarning($"[BloodlineBlackSun] 不認得的 SunStyle「{style}」，當成 BlackSun。");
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
        if (sh == null) Debug.LogWarning($"[BloodlineBlackSun] 找不到 Resources/{ShaderPath}，黑日不顯示。");
        else
        {
            _mat = new Material(sh) { hideFlags = HideFlags.HideAndDontSave };
            EnsureLineTex();
            _mat.SetTexture("_LineTex", _lineTex);
        }

        _go = new GameObject("BloodlineBlackSun");
        // ⚠ 獨立物件、不是玩家子物件（同 BloodlineWingGhost：子物件會被角色 localScale／flipX 二次影響）。
        _go.transform.SetParent(transform.parent, false);
        _go.transform.position = Vector3.zero;
        _mesh = new Mesh { name = "BloodlineBlackSun", hideFlags = HideFlags.DontSave };
        _mesh.MarkDynamic();
        _mesh.vertices = _verts;
        _mesh.uv = new[] { new Vector2(-Quad, -Quad), new Vector2(Quad, -Quad), new Vector2(Quad, Quad), new Vector2(-Quad, Quad) };
        _mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
        _go.AddComponent<MeshFilter>().sharedMesh = _mesh;
        _mr = _go.AddComponent<MeshRenderer>();
        if (_mat != null) _mr.sharedMaterial = _mat;
        _mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        _mr.receiveShadows = false;
        _mr.enabled = false;
    }

    float TotalTime => RiseTime + SettleTime + DrawTime + HoldTime + FadeTime;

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
            if (_wait > 0f) { _mr.enabled = false; return; }
            BeginShow();
        }
        else _t += dt;
        _sunTime += dt;

        if (_t > TotalTime || _t > MaxShowTime)
        {
            StopShow();
            _wait = Random.Range(IntervalMin, Mathf.Max(IntervalMin, IntervalMax));
            return;
        }

        float H = _pc != null ? _pc.ScaledCharacterHeight : 2f;
        Vector2 feet = _pc != null ? _pc.FeetWorldPos : (Vector2)transform.position;

        // ── 時間軸（＝sim.py render）──
        float t = _t;
        float k = EaseOutQuad(RiseTime > 0f ? t / RiseTime : 1f);
        float cy = StartY + (EndY - StartY) * k;
        float sc = StartScale + (1f - StartScale) * k;
        float alpha = SS(0f, AppearTime, t) * (1f - SS(TotalTime - FadeTime, TotalTime, t));
        float tDraw = t - (RiseTime + SettleTime);
        float prog = -1f;
        if (tDraw >= 0f)
        {
            float u = DrawTime > 0f ? Mathf.Clamp01(tDraw / DrawTime) : 1f;
            prog = u < 1f ? u * u * (3f - 2f * u) : 1f;
        }
        float flash = tDraw >= DrawTime ? FlashGain * Mathf.Exp(-(tDraw - DrawTime) / Mathf.Max(0.01f, FlashTime)) : 0f;

        if (prog >= 0f) AdvanceLines(prog * s_totalLen);

        float R = 0.5f * SunDiameter * H * sc;
        Vector2 c = feet + new Vector2(0f, cy * H);

        // 方片（世界 → 本物件本地；parent 可能有位移／縮放）
        var w2l = _go.transform.worldToLocalMatrix;
        float q = Quad * R;
        _verts[0] = w2l.MultiplyPoint3x4(new Vector3(c.x - q, c.y - q, 0f));
        _verts[1] = w2l.MultiplyPoint3x4(new Vector3(c.x + q, c.y - q, 0f));
        _verts[2] = w2l.MultiplyPoint3x4(new Vector3(c.x + q, c.y + q, 0f));
        _verts[3] = w2l.MultiplyPoint3x4(new Vector3(c.x - q, c.y + q, 0f));
        _mesh.vertices = _verts;
        _mesh.RecalculateBounds();

        // 材質參數
        var cam = Camera.main;
        float pxPerUnit = cam != null && cam.orthographic ? Screen.height / (2f * cam.orthographicSize) : 100f;
        _mat.SetFloat(IdAlpha, alpha);
        _mat.SetFloat(IdSunTime, _sunTime);
        _mat.SetFloat(IdQuad, Quad);
        _mat.SetFloat(IdPixelR, Mathf.Max(4f, R * pxPerUnit));
        _mat.SetFloat(IdProg, prog);
        _mat.SetFloat(IdFlash, flash);
        _mat.SetFloat(IdFacing, _facing);
        _mat.SetFloat(IdCrowScale, CrowScale);
        _mat.SetFloat(IdLineDistMax, LineDistMax);
        _mat.SetFloat(IdLineWidth, LineWidth);
        _mat.SetFloat(IdGlowWidth, GlowWidth);
        Vector4 tip = Vector4.zero;
        if (prog > 0f && prog < 1f)
        {
            Vector2 tp = PointAt(prog) * CrowScale;
            tip = new Vector4(tp.x * _facing, tp.y, 1f, 0f);
        }
        _mat.SetVector(IdTip, tip);

        float baseY = transform.position.y + (_ysort != null ? _ysort.FeetYOffset : 0f);
        int order = MapDepthSort.Order(baseY, 0);
        if (_hostSr != null) _mr.sortingLayerID = _hostSr.sortingLayerID;
        _mr.sortingOrder = order + BackOffset;
        _mr.enabled = alpha > 0.001f;
    }

    void BeginShow()
    {
        _t = 0f;
        bool faceRight = true;
        if (_hostSr != null && _pc != null) faceRight = _hostSr.flipX != _pc.SpriteSourceFacesRight;
        _facing = faceRight ? 1f : -1f;   // 升起那一刻鎖定
        ResetLines();
    }

    void StopShow()
    {
        _t = -1f;
        if (_mr != null) _mr.enabled = false;
    }

    static float SS(float e0, float e1, float x) { x = Mathf.Clamp01((x - e0) / Mathf.Max(1e-5f, e1 - e0)); return x * x * (3f - 2f * x); }
    static float EaseOutQuad(float u) { u = Mathf.Clamp01(u); return 1f - (1f - u) * (1f - u); }

    // ───────────────────────── 線稿 ─────────────────────────

    static void EnsurePolys()
    {
        if (s_segA != null) return;
        var A = new List<Vector2>(); var B = new List<Vector2>(); var S0 = new List<float>(); var S1 = new List<float>();
        float acc = 0f;
        for (int i = 0; i < Strokes.Length; i++)
        {
            var ctrl = new Vector2[Strokes[i].Length / 2];
            for (int k = 0; k < ctrl.Length; k++) ctrl[k] = new Vector2(Strokes[i][2 * k], Strokes[i][2 * k + 1]);
            var p = Sharp[i] ? ctrl : CatmullRom(ctrl, 10);
            for (int k = 1; k < p.Length; k++)
            {
                float L = (p[k] - p[k - 1]).magnitude;
                A.Add(p[k - 1]); B.Add(p[k]); S0.Add(acc); S1.Add(acc + L);
                acc += L;
            }
        }
        s_segA = A.ToArray(); s_segB = B.ToArray(); s_segS0 = S0.ToArray(); s_segS1 = S1.ToArray();
        s_totalLen = acc;
    }

    /// <summary>＝crow.py catmull：每段取 n 點（不含段尾），最後補最後一點；端點重複當切線控制點。</summary>
    static Vector2[] CatmullRom(Vector2[] P, int n)
    {
        var o = new List<Vector2>((P.Length - 1) * n + 1);
        for (int i = 0; i < P.Length - 1; i++)
        {
            Vector2 p0 = P[Mathf.Max(i - 1, 0)], p1 = P[i], p2 = P[i + 1], p3 = P[Mathf.Min(i + 2, P.Length - 1)];
            for (int s = 0; s < n; s++)
            {
                float t = (float)s / n, t2 = t * t, t3 = t2 * t;
                o.Add(0.5f * (2f * p1 + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3));
            }
        }
        o.Add(P[P.Length - 1]);
        return o.ToArray();
    }

    /// <summary>描線進度 prog（0~1，按總長）走到的點（線稿空間）＝筆尖。</summary>
    static Vector2 PointAt(float prog)
    {
        EnsurePolys();
        float s = Mathf.Clamp01(prog) * s_totalLen;
        for (int i = 0; i < s_segA.Length; i++)
        {
            if (s > s_segS1[i]) continue;
            float L = s_segS1[i] - s_segS0[i];
            return Vector2.Lerp(s_segA[i], s_segB[i], L > 1e-6f ? (s - s_segS0[i]) / L : 0f);
        }
        return s_segB[s_segB.Length - 1];
    }

    void EnsureLineTex()
    {
        EnsurePolys();
        int N = LineTexSize;
        if (_lineTex == null)
        {
            _lineTex = new Texture2D(N, N, TextureFormat.RGBA32, false, true)
            {
                name = "BloodlineBlackSunLines", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave,
            };
            _dist = new float[N * N];
            _px = new Color32[N * N];
        }
        ResetLines();
    }

    /// <summary>清成「沒有線」（每次升起時）。</summary>
    void ResetLines()
    {
        if (_lineTex == null) return;
        for (int i = 0; i < _dist.Length; i++) { _dist[i] = LineDistMax; _px[i] = new Color32(255, 0, 0, 255); }
        _drawnLen = 0f;
        _lineTex.SetPixels32(_px);
        _lineTex.Apply(false, false);
    }

    /// <summary>
    /// 描到弧長 <paramref name="target"/>：把 (_drawnLen, target] 之間的線段逐段補進距離場（取最小），只更新動到的方框再上傳。
    /// 一場下來的總工作量＝整張算一次，攤在描線那一秒多裡。
    /// </summary>
    void AdvanceLines(float target)
    {
        if (_lineTex == null) return;
        target = Mathf.Min(target, s_totalLen);
        if (target <= _drawnLen + 1e-5f) return;
        int N = LineTexSize;
        float texel = 2f / N;
        int dx0 = N, dy0 = N, dx1 = -1, dy1 = -1;
        for (int i = 0; i < s_segA.Length; i++)
        {
            if (s_segS1[i] <= _drawnLen) continue;
            if (s_segS0[i] >= target) break;
            float L = s_segS1[i] - s_segS0[i];
            float u0 = L > 1e-6f ? Mathf.Clamp01((_drawnLen - s_segS0[i]) / L) : 0f;
            float u1 = L > 1e-6f ? Mathf.Clamp01((target - s_segS0[i]) / L) : 1f;
            Vector2 a = Vector2.Lerp(s_segA[i], s_segB[i], u0), b = Vector2.Lerp(s_segA[i], s_segB[i], u1);
            Vector2 ab = b - a;
            float l2 = Mathf.Max(1e-10f, ab.sqrMagnitude);
            int x0 = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(a.x, b.x) - LineDistMax + 1f) / texel));
            int x1 = Mathf.Min(N - 1, Mathf.CeilToInt((Mathf.Max(a.x, b.x) + LineDistMax + 1f) / texel));
            int y0 = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(a.y, b.y) - LineDistMax + 1f) / texel));
            int y1 = Mathf.Min(N - 1, Mathf.CeilToInt((Mathf.Max(a.y, b.y) + LineDistMax + 1f) / texel));
            for (int y = y0; y <= y1; y++)
            {
                float py = (y + 0.5f) * texel - 1f;
                for (int x = x0; x <= x1; x++)
                {
                    float px = (x + 0.5f) * texel - 1f;
                    float t = Mathf.Clamp01(((px - a.x) * ab.x + (py - a.y) * ab.y) / l2);
                    float ex = px - (a.x + ab.x * t), ey = py - (a.y + ab.y * t);
                    float d = Mathf.Sqrt(ex * ex + ey * ey);
                    int idx = y * N + x;
                    if (d < _dist[idx]) _dist[idx] = d;
                }
            }
            if (x0 < dx0) dx0 = x0; if (y0 < dy0) dy0 = y0; if (x1 > dx1) dx1 = x1; if (y1 > dy1) dy1 = y1;
        }
        _drawnLen = target;
        if (dx1 < 0) return;
        for (int y = dy0; y <= dy1; y++)
            for (int x = dx0; x <= dx1; x++)
            {
                int idx = y * N + x;
                _px[idx].r = (byte)Mathf.RoundToInt(Mathf.Clamp01(_dist[idx] / LineDistMax) * 255f);
            }
        _lineTex.SetPixels32(_px);
        _lineTex.Apply(false, false);
    }

    /// <summary>進 Play Mode 時清掉全域快取（Enter Play Mode Options 關掉 Domain Reload 時保險）。</summary>
    public static void ResetForPlayMode()
    {
        s_segA = null; s_segB = null; s_segS0 = null; s_segS1 = null;
        s_totalLen = 0f;
    }

    void Clear()
    {
        if (_go != null) Destroy(_go);
        _go = null; _mr = null;
        if (_mesh != null) { Destroy(_mesh); _mesh = null; }
        if (_mat != null) { Destroy(_mat); _mat = null; }
        if (_lineTex != null) { Destroy(_lineTex); _lineTex = null; }
        _dist = null; _px = null;
        _t = -1f;
        _built = false;
    }

    void OnDisable() { Clear(); }
    void OnDestroy() { Clear(); }
}
