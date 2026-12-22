using UnityEngine;

/// <summary>
/// 第三階血統的「大氅化狼」——每隔 20～30 秒（隨機），芬里爾拖地的黑鬃大氅尾端往上湧，在他身後長出一頭半透明黑狼的上半身（狼頭比他高），
/// 金眼點燃、低吼一下、往後蓄力，接著仰天大吼（換怒吼圖、往前上衝、震動、頭頸鬃毛往後炸、金眼爆亮、嘴前熱浪擾動＋吼聲波紋），
/// 吼完由頭往尾散成黑鬃流回大氅，金眼最後熄。只是外觀、不打怪。目前只有狂族第三階 芬里爾（表B `WolfStyle` = <c>CloakWolf</c>）。
/// 見 readme/BLOODLINE.md §5b〈`WolfStyle`：大氅化狼〉。
///
/// ── 對照模擬 ──
/// 動作與外觀照 tools/art/bloodline_Feralborn/fx/wolf_sim.py（2026-12-22 作者看過 v4 影片：「加上〔熱浪〕後就 ok 了」）。
/// 模擬的時間軸整體早 0.3 秒（模擬開頭空 0.3 秒）；長度單位 H＝角色可見身高（<see cref="PlayerController.ScaledCharacterHeight"/>）。
/// **改這裡的時間軸或 shader 算式要連模擬一起改**。
///
/// ── 做法 ──
/// 兩個獨立物件（parent＝玩家的父節點；子物件會被角色 localScale／flipX 二次影響，同 BloodlineBlackSun）：
///   ① 狼：方片＋shader Custom/BloodlineWolf（低吼／怒吼兩張貼圖、生長／散去遮罩、鬃毛擺動、金眼、外緣光），排序 −1＝畫在角色之下。
///   ② 熱浪：嘴前方片＋shader Custom/BloodlineRoarHaze（GrabPass 抓畫面推開取樣點＋吼聲波紋），排序 +3＝蓋在角色上，只在怒吼那兩秒顯示（2026-12-23 延長 1 秒）。
/// 面向在湧起那一刻鎖定（中途轉身不翻面）；位置每幀跟著腳底走；走路、攻擊中也照演（同天狐、路西法、三足金烏）。
/// 趴著／倒下（BodyFxVisible＝false）時收掉並重新倒數；Time.deltaTime 累加（暫停凍住）。
/// </summary>
[DisallowMultipleComponent]
public class BloodlineWolf : MonoBehaviour
{
    const string WolfShaderPath = "Shaders/BloodlineWolf";
    const string HazeShaderPath = "Shaders/BloodlineRoarHaze";
    const string TexDir = "VfxEffects/BloodlineWolf/";

    [Header("出現節奏（秒）")]
    public float IntervalMin = 20f;
    public float IntervalMax = 30f;
    public float FirstDelayMin = 2f;
    public float FirstDelayMax = 4f;

    [Header("狼（× 角色高 H）")]
    /// <summary>狼的高度（貼圖含上下留白的整張高）。</summary>
    public float WolfH = 1.30f;
    /// <summary>狼貼圖左下角（鬃尾那端）在腳底後方多遠（面向右時往左）。</summary>
    public float AnchorBack = 0.80f;
    /// <summary>狼貼圖底邊比腳底高多少。</summary>
    public float Lift = 0.02f;

    [Header("時間軸（秒，從湧起開始算）")]
    public float RiseTime = 0.9f;
    public float EyeOn0 = 0.75f, EyeOn1 = 1.05f;
    /// <summary>往後蓄力開始。</summary>
    public float WindStart = 1.6f;
    /// <summary>怒吼（換圖、往前上衝、熱浪）。</summary>
    public float RoarStart = 1.85f;
    /// <summary>怒吼結束（衝刺收回、熱浪平息）。2026-12-23 作者：吼叫階段多 1 秒（原 2.85，散去跟著往後挪 1 秒）。</summary>
    public float RoarEnd = 3.85f;
    public float DissolveStart = 3.95f;
    public float DissolveEnd = 4.95f;

    [Header("熱浪擾動（× H）")]
    /// <summary>嘴前方片半寬：要蓋住擾動最遠處（Reach 1.15＋邊緣）。</summary>
    public float HazeQuad = 1.45f;
    public float HazeReach = 1.15f;
    public float HazeDecay = 0.55f;
    /// <summary>熱浪衰減到這個比例就不再減（2026-12-23 吼叫延長 1 秒：原本 0.55 秒就衰減光，後面那一秒只剩張嘴不動）。</summary>
    public float HazeSustain = 0.35f;

    const float MaxShowTime = 10f;
    const int BackOffset = -1;
    const int FrontOffset = 3;
    /// <summary>狼方片四邊多留的 uv（鬃毛擺動／往左下流散／外緣光的空間）。</summary>
    const float Pad = 0.18f;
    // 由 tools/art/bloodline_Feralborn/fx/bake_wolf_tex.py 印出（換貼圖要重填）
    const float Aspect = 0.9375f;                                   // 貼圖寬／高
    static readonly Vector2 MouthUv = new Vector2(0.886f, 0.785f);  // 怒吼圖的嘴（uv，原點左下）
    static readonly Vector4 EyeSnarl = new Vector4(0.830f, 0.768f, 0.0079f, 0f);
    static readonly Vector4 EyeRoar = new Vector4(0.770f, 0.917f, 0.0086f, 0f);

    string _style;
    PlayerController _pc;
    PlayerAnimator _anim;
    YSortByFeet _ysort;
    SpriteRenderer _hostSr;

    GameObject _wolfGo, _hazeGo;
    MeshRenderer _wolfMr, _hazeMr;
    Mesh _wolfMesh, _hazeMesh;
    Material _wolfMat, _hazeMat;
    bool _built;

    float _wait;
    float _t = -1f;
    float _wolfTime;
    float _facing = 1f;
    readonly Vector3[] _wv = new Vector3[4];
    readonly Vector3[] _hv = new Vector3[4];

    static readonly int IdAlpha = Shader.PropertyToID("_Alpha");
    static readonly int IdWolfTime = Shader.PropertyToID("_WolfTime");
    static readonly int IdGrow = Shader.PropertyToID("_Grow");
    static readonly int IdDis = Shader.PropertyToID("_Dis");
    static readonly int IdRoar = Shader.PropertyToID("_Roar");
    static readonly int IdFlare = Shader.PropertyToID("_Flare");
    static readonly int IdEye = Shader.PropertyToID("_Eye");
    static readonly int IdEyeA = Shader.PropertyToID("_EyeA");
    static readonly int IdEyeB = Shader.PropertyToID("_EyeB");
    static readonly int IdAspect = Shader.PropertyToID("_Aspect");
    static readonly int IdRimUv = Shader.PropertyToID("_RimUv");
    static readonly int IdQuad = Shader.PropertyToID("_Quad");
    static readonly int IdHazeT = Shader.PropertyToID("_HazeT");
    static readonly int IdEnv = Shader.PropertyToID("_Env");
    static readonly int IdFront = Shader.PropertyToID("_Front");
    static readonly int IdFacing = Shader.PropertyToID("_Facing");
    static readonly int IdPxPerH = Shader.PropertyToID("_PxPerH");

    void Awake()
    {
        _pc = GetComponent<PlayerController>();
        _anim = GetComponent<PlayerAnimator>();
        _ysort = GetComponent<YSortByFeet>();
        _hostSr = GetComponent<SpriteRenderer>();
        if (_hostSr == null) _hostSr = GetComponentInChildren<SpriteRenderer>();
    }

    /// <summary>設定樣式；留空 = 關掉這一層。重複傳同樣的值不會重建。目前只有 <c>CloakWolf</c>。</summary>
    public void SetStyle(string style)
    {
        style = string.IsNullOrWhiteSpace(style) ? null : style.Trim();
        if (style == null) { _style = null; Clear(); return; }
        if (style == _style && _built) return;
        if (style != "CloakWolf") Debug.LogWarning($"[BloodlineWolf] 不認得的 WolfStyle「{style}」，當成 CloakWolf。");
        _style = style;
        _wait = Random.Range(FirstDelayMin, Mathf.Max(FirstDelayMin, FirstDelayMax));
        _t = -1f;
        Build();
    }

    void Build()
    {
        if (_built) return;
        _built = true;
        // 專案慣例：Shader.Find 打包後容易是 null ⇒ Resources.Load
        var wsh = Resources.Load<Shader>(WolfShaderPath);
        var hsh = Resources.Load<Shader>(HazeShaderPath);
        var snarl = Resources.Load<Texture2D>(TexDir + "wolf_snarl");
        var roar = Resources.Load<Texture2D>(TexDir + "wolf_roar");
        var eyes = Resources.Load<Texture2D>(TexDir + "wolf_eyes");
        if (wsh == null || snarl == null || roar == null || eyes == null)
            Debug.LogWarning($"[BloodlineWolf] 找不到 Resources/{WolfShaderPath} 或 {TexDir} 的貼圖，大氅化狼不顯示。");
        else
        {
            _wolfMat = new Material(wsh) { hideFlags = HideFlags.HideAndDontSave };
            _wolfMat.SetTexture("_MainTex", snarl);
            _wolfMat.SetTexture("_RoarTex", roar);
            _wolfMat.SetTexture("_EyeTex", eyes);
            _wolfMat.SetVector(IdEyeA, EyeSnarl);
            _wolfMat.SetVector(IdEyeB, EyeRoar);
            _wolfMat.SetFloat(IdAspect, Aspect);
        }
        if (hsh == null) Debug.LogWarning($"[BloodlineWolf] 找不到 Resources/{HazeShaderPath}，怒吼沒有熱浪擾動。");
        else _hazeMat = new Material(hsh) { hideFlags = HideFlags.HideAndDontSave };

        _wolfGo = MakeQuad("BloodlineWolf", -Pad, 1f + Pad, out _wolfMesh, out _wolfMr, _wolfMat, _wv);
        _hazeGo = MakeQuad("BloodlineWolfHaze", 0f, 1f, out _hazeMesh, out _hazeMr, _hazeMat, _hv);
    }

    GameObject MakeQuad(string name, float uv0, float uv1, out Mesh mesh, out MeshRenderer mr, Material mat, Vector3[] verts)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform.parent, false);
        go.transform.position = Vector3.zero;
        mesh = new Mesh { name = name, hideFlags = HideFlags.DontSave };
        mesh.MarkDynamic();
        mesh.vertices = verts;
        mesh.uv = new[] { new Vector2(uv0, uv0), new Vector2(uv1, uv0), new Vector2(uv1, uv1), new Vector2(uv0, uv1) };
        mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        mr = go.AddComponent<MeshRenderer>();
        if (mat != null) mr.sharedMaterial = mat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
        mr.enabled = false;
        return go;
    }

    float TotalTime => DissolveEnd + 0.1f;

    // ───────────────────────── 每幀 ─────────────────────────

    void LateUpdate()
    {
        if (_style == null) return;
        if (!_built) { Build(); return; }
        if (_wolfMat == null) return;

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
            if (_wait > 0f) { HideAll(); return; }
            BeginShow();
        }
        else _t += dt;
        _wolfTime += dt;

        if (_t > TotalTime || _t > MaxShowTime)
        {
            StopShow();
            _wait = Random.Range(IntervalMin, Mathf.Max(IntervalMin, IntervalMax));
            return;
        }

        float H = _pc != null ? _pc.ScaledCharacterHeight : 2f;
        Vector2 feet = _pc != null ? _pc.FeetWorldPos : (Vector2)transform.position;
        var cam = Camera.main;
        float pxPerUnit = cam != null && cam.orthographic ? Screen.height / (2f * cam.orthographicSize) : 100f;

        // ── 時間軸（＝wolf_sim.py state()；模擬的 t＝這裡的 t＋0.3）──
        float t = _t;
        float p = RiseTime > 0f ? t / RiseTime : 1f;
        float q = (t - DissolveStart) / Mathf.Max(0.01f, DissolveEnd - DissolveStart);
        float s = 0.94f + 0.06f * EaseOutCubic(p);
        float dx = 0f, dy = (1f - EaseOutCubic(p)) * 0.12f;            // dy：往下為正（同模擬）
        float w = SS(WindStart, RoarStart, t) * (1f - SS(RoarStart, RoarStart + 0.12f, t));
        dx -= 0.035f * w; dy += 0.02f * w; s -= 0.025f * w;
        float roar = SS(RoarStart - 0.04f, RoarStart + 0.06f, t);
        float k = t > RoarStart ? Back((t - RoarStart) / 0.28f) * (1f - SS(RoarEnd - 0.25f, RoarEnd + 0.1f, t)) : 0f;
        dx += 0.05f * k; dy -= 0.04f * k; s += 0.07f * k;
        float flare = k;
        float shake = (t > RoarStart && t < RoarEnd) ? Mathf.Exp(-(t - RoarStart) / 0.35f) : 0f;
        float ts = t + 0.3f;
        dx += 0.008f * shake * Mathf.Sin(ts * 97f); dy += 0.006f * shake * Mathf.Sin(ts * 131f + 1f);
        float eye = SS(EyeOn0, EyeOn1, t) * (1f - SS(DissolveStart + 0.45f, DissolveStart + 0.8f, t));
        if (t > RoarStart) eye *= 1f + 0.8f * Mathf.Exp(-(t - RoarStart) / 0.4f);

        // ── 狼方片 ──
        float hw = WolfH * H * s, ww = hw * Aspect;
        float ox = -AnchorBack * H + dx * H;                             // 面向右時貼圖左緣相對腳底
        float oy = Lift * H - dy * H;
        var w2l = _wolfGo.transform.worldToLocalMatrix;
        _wv[0] = w2l.MultiplyPoint3x4(WolfPoint(feet, ox, oy, ww, hw, -Pad, -Pad));
        _wv[1] = w2l.MultiplyPoint3x4(WolfPoint(feet, ox, oy, ww, hw, 1f + Pad, -Pad));
        _wv[2] = w2l.MultiplyPoint3x4(WolfPoint(feet, ox, oy, ww, hw, 1f + Pad, 1f + Pad));
        _wv[3] = w2l.MultiplyPoint3x4(WolfPoint(feet, ox, oy, ww, hw, -Pad, 1f + Pad));
        _wolfMesh.vertices = _wv;
        _wolfMesh.RecalculateBounds();

        _wolfMat.SetFloat(IdAlpha, 1f);
        _wolfMat.SetFloat(IdWolfTime, _wolfTime);
        _wolfMat.SetFloat(IdGrow, p < 1f ? p * 1.3f : 10f);
        _wolfMat.SetFloat(IdDis, q > 0f ? q * 1.35f : -10f);
        _wolfMat.SetFloat(IdRoar, roar);
        _wolfMat.SetFloat(IdFlare, flare);
        _wolfMat.SetFloat(IdEye, eye);
        _wolfMat.SetFloat(IdRimUv, 4f / Mathf.Max(8f, hw * pxPerUnit));   // 外緣光取樣半徑≈螢幕 4px

        float baseY = transform.position.y + (_ysort != null ? _ysort.FeetYOffset : 0f);
        int order = MapDepthSort.Order(baseY, 0);
        if (_hostSr != null) { _wolfMr.sortingLayerID = _hostSr.sortingLayerID; _hazeMr.sortingLayerID = _hostSr.sortingLayerID; }
        _wolfMr.sortingOrder = order + BackOffset;
        _wolfMr.enabled = true;

        // ── 熱浪擾動（只在怒吼那兩秒）──
        float ht = t - RoarStart;
        float hazeLen = (RoarEnd - RoarStart) + 0.2f;
        if (_hazeMat != null && ht >= 0f && ht <= hazeLen)
        {
            Vector3 mouth = WolfPoint(feet, ox, oy, ww, hw, MouthUv.x, MouthUv.y);
            float Q = HazeQuad * H;
            var h2l = _hazeGo.transform.worldToLocalMatrix;
            _hv[0] = h2l.MultiplyPoint3x4(new Vector3(mouth.x - _facing * Q, mouth.y - Q, 0f));
            _hv[1] = h2l.MultiplyPoint3x4(new Vector3(mouth.x + _facing * Q, mouth.y - Q, 0f));
            _hv[2] = h2l.MultiplyPoint3x4(new Vector3(mouth.x + _facing * Q, mouth.y + Q, 0f));
            _hv[3] = h2l.MultiplyPoint3x4(new Vector3(mouth.x - _facing * Q, mouth.y + Q, 0f));
            _hazeMesh.vertices = _hv;
            _hazeMesh.RecalculateBounds();
            float env = Mathf.Clamp01(ht / 0.06f) * (HazeSustain + (1f - HazeSustain) * Mathf.Exp(-ht / HazeDecay)) * (1f - SS(hazeLen - 0.3f, hazeLen, ht));
            _hazeMat.SetFloat(IdQuad, HazeQuad);
            _hazeMat.SetFloat(IdHazeT, ht);
            _hazeMat.SetFloat(IdEnv, env);
            _hazeMat.SetFloat(IdFront, 0.15f + EaseOutCubic(ht / 0.35f) * HazeReach);
            _hazeMat.SetFloat(IdFacing, _facing);
            _hazeMat.SetFloat(IdPxPerH, H * pxPerUnit);
            _hazeMr.sortingOrder = order + FrontOffset;
            _hazeMr.enabled = true;
        }
        else _hazeMr.enabled = false;
    }

    /// <summary>狼貼圖 uv (u,v) 的世界座標；面向左時對腳底鏡射。</summary>
    Vector3 WolfPoint(Vector2 feet, float ox, float oy, float ww, float hw, float u, float v)
        => new Vector3(feet.x + _facing * (ox + u * ww), feet.y + oy + v * hw, 0f);

    void BeginShow()
    {
        _t = 0f;
        bool faceRight = true;
        if (_hostSr != null && _pc != null) faceRight = _hostSr.flipX != _pc.SpriteSourceFacesRight;
        _facing = faceRight ? 1f : -1f;   // 湧起那一刻鎖定
    }

    void HideAll()
    {
        if (_wolfMr != null) _wolfMr.enabled = false;
        if (_hazeMr != null) _hazeMr.enabled = false;
    }

    void StopShow()
    {
        _t = -1f;
        HideAll();
    }

    static float SS(float e0, float e1, float x) { x = Mathf.Clamp01((x - e0) / Mathf.Max(1e-5f, e1 - e0)); return x * x * (3f - 2f * x); }
    static float EaseOutCubic(float u) { u = Mathf.Clamp01(u); float a = 1f - u; return 1f - a * a * a; }
    /// <summary>＝模擬 back()：超過 1 再彈回（ease-out-back，s＝1.7）。</summary>
    static float Back(float u) { const float sv = 1.7f; u = Mathf.Clamp01(u) - 1f; return 1f + (sv + 1f) * u * u * u + sv * u * u; }

    void Clear()
    {
        if (_wolfGo != null) Destroy(_wolfGo);
        if (_hazeGo != null) Destroy(_hazeGo);
        _wolfGo = null; _hazeGo = null; _wolfMr = null; _hazeMr = null;
        if (_wolfMesh != null) { Destroy(_wolfMesh); _wolfMesh = null; }
        if (_hazeMesh != null) { Destroy(_hazeMesh); _hazeMesh = null; }
        if (_wolfMat != null) { Destroy(_wolfMat); _wolfMat = null; }
        if (_hazeMat != null) { Destroy(_hazeMat); _hazeMat = null; }
        _t = -1f;
        _built = false;
    }

    void OnDisable() { Clear(); }
    void OnDestroy() { Clear(); }
}
