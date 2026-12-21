using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 第三階血統的「血泊」（2026-12-20，該隱重製）——**一直都在**的腳下一灘鮮血：
/// ① 血泊跟著腳走：**畫的**（第四版，2026-12-20 晚：GPT 照遊戲畫風畫，作者選定）——貼圖 <see cref="PoolTexPath"/>，
///    shader 讓它輕微蠕動、畫好的反光被一道光掃過時閃一下。前三版程式算的（污水／紅油漆／吸光）都不像，見 shader 檔頭。
/// ② 走過留下**血跡**：每 <see cref="StampSpacing"/> 蓋一塊畫的小血跡（圖集 <see cref="StainTexPath"/> 4 格隨機、可左右翻），約 <see cref="TrailDecay"/> 秒慢慢褪掉。
/// ③ <b>只有化血時才有</b>（作者 2026-12-21 改：走路不要血泊也不要血痕）：血泊大小跟著 <see cref="PlayerAnimator.DormantAmount"/>——
///    身體一邊化成血滴、血泊一邊從 0 擴張到 <see cref="PoolMaxScale"/> 倍，冒泡；湧出時跟著慢慢縮回 0。
///    一走路／攻擊／被打（蟄伏被打斷）就在 <see cref="CancelHideTime"/> 秒內收掉＝恢復原狀。
///    化血的人那部分是序列圖（dormant_in／loop／out／burst，見 BLOODLINE.md 蟄伏），這裡只畫地上的血。
/// shader <c>Custom/BloodlineBloodPool</c>。目前只有血族第三階 該隱（表B `BloodPoolStyle` = <c>BloodPool</c>，取代原本的 `HaloStyle` Disc 血色頭光）。
/// 見 readme/BLOODLINE.md §5b〈`BloodPoolStyle`：血泊〉。數值照模擬 tools/art/bloodline_Bloodborn/fx/cain_fx_sim.py 調定（改算式要兩邊一起改）。
///
/// ── 沿用 BloodlineDrought 的既有結論 ──
/// ・血泊是**獨立物件**（parent＝玩家的父節點），大小用 <c>ScaledCharacterHeight</c>（PROBLEMS E14）。
/// ・**位置問影子**（<see cref="BlobShadow.TryGetGroundSpot"/>），再加 <see cref="CenterLift"/>（該隱的影子比袍底高約 8px，血泊中心要壓回袍底附近）。
/// ・<c>BodyFxVisible</c> 為 false（趴下／倒地／劇情隱藏）整層收掉、血痕清空——**但蟄伏中照畫**（BodyFxVisible 在蟄伏時是 false，人都化成血了，血泊正是主角）。
/// ・全部用自己累加的時間（Time.deltaTime），開面板暫停時凍住。
/// </summary>
[DisallowMultipleComponent]
public class BloodlineBloodPool : MonoBehaviour
{
    const string ShaderPath = "Shaders/BloodlineBloodPool";
    const string PoolTexPath = "VfxEffects/BloodlineBloodPool/blood_pool_main";     // 320×128，可見血泊約佔 88%（四周 6% 透明邊）
    const string StainTexPath = "VfxEffects/BloodlineBloodPool/blood_stains_atlas"; // 640×64，4 格橫排、每格 160×64
    const float TexVisibleFrac = 0.88f;    // 貼圖裡可見血泊佔的寬度比例（前處理留的透明邊）
    const float PoolTexAspect = 128f / 320f, StainTexAspect = 64f / 160f;
    const int StainCells = 4;
    const int MaxStamps = 64;   // shader 陣列大小（改這裡要一起改 shader 的 _Stamps[64]）
    const int MaxBubbles = 4;   // 同上 _Bubbles[4]

    [Header("血泊（× 身高）")]
    public float PoolRadiusX = 0.56f;          // 可見血泊的橫半徑（貼圖比例照圖，縱向不另外設）
    public float SpritePixelsPerBody = 130f;   // 一個身高是幾格角色像素（該隱 idle 可見高）：泡泡大小用
    public float CenterLift = -0.065f;         // 血泊中心從影子再往上抬（× 身高；負＝往下）。該隱影子比袍底高約 8px，畫的血泊中心要壓到袍底

    [Header("化血（蟄伏）")]
    public float PoolMaxScale = 1.3f;          // 完全化成血時血泊的大小倍率（× PoolRadiusX；沒在化血＝0、看不到）
    public float DormantEase = 6f;             // 跟上化血程度的速度（每秒走多少比例；只是把逐格跳的進度抹平，太小會跟不上身體）
    public float CancelHideTime = 0.1f;        // 蟄伏被打斷（走路／攻擊／被打）時幾秒內收掉
    public bool WalkTrail = false;             // 走路留血痕（2026-12-20 第一版有；2026-12-21 作者拿掉）
    public float BubbleFrom = 0.6f;            // 化到多少開始冒泡
    public float BubbleRate = 6f;              // 每秒幾顆
    public float BubbleLife = 0.5f;            // 一顆泡泡幾秒

    [Header("血痕")]
    public float TrailDecay = 1.6f;            // 強度＝exp(−經過秒數／這個)
    public float TrailRadiusScale = 0.38f;     // 一塊血跡的寬＝血泊寬的幾成（實際大小預覽挑的）
    public float StampSpacing = 0.85f;         // 每走多遠（× 血泊橫半徑）蓋一塊（0.5 會連成一條管子，0.85 一塊一塊分開）
    public float StampCutoff = 0.08f;          // 強度低於這個就丟掉

    const int GroundOrder = 8;                 // MapDepthSort 配置表的「地面特效」層：壓在地上物、影子、角色底下

    PlayerController _pc;
    PlayerAnimator _anim;
    BlobShadow _shadow;
    SpriteRenderer _hostSr;

    string _styleName;
    bool _built;
    GameObject _root;
    SpriteRenderer _groundSr;
    Material _mat;
    static Sprite _quad;

    struct Stamp { public Vector2 Pos; public float Age; public float Variant; }   // Variant＝圖集格子（整數）＋0.5＝左右翻
    readonly List<Stamp> _stamps = new List<Stamp>(MaxStamps);
    readonly Vector4[] _stampArr = new Vector4[MaxStamps];
    readonly Vector4[] _bubbleArr = new Vector4[MaxBubbles];
    Vector2 _lastFeet;
    bool _hasLast;
    float _time, _amt, _bubbleAcc;

    void Awake()
    {
        _pc = GetComponent<PlayerController>();
        _anim = GetComponent<PlayerAnimator>();
        _shadow = GetComponent<BlobShadow>();
        _hostSr = GetComponent<SpriteRenderer>();
        if (_hostSr == null) _hostSr = GetComponentInChildren<SpriteRenderer>();
    }

    /// <summary>設定樣式；留空 = 關掉這一層。重複傳同樣的值不會重建。</summary>
    public void SetStyle(string style)
    {
        style = string.IsNullOrWhiteSpace(style) ? null : style.Trim();
        if (style == null) { _styleName = null; Clear(); return; }
        if (style == _styleName && _built) return;
        if (style != "BloodPool")
        {
            Debug.LogWarning($"[BloodlineBloodPool] 不認得的 BloodPoolStyle「{style}」（可用：BloodPool），血泊特效不顯示。");
            _styleName = null; Clear(); return;
        }
        Clear();
        _styleName = style;
        Build();
    }

    void Build()
    {
        if (_built) return;
        _built = true;

        var sh = Resources.Load<Shader>(ShaderPath);   // 專案慣例：Shader.Find 打包後容易是 null
        if (sh == null)
        {
            Debug.LogWarning($"[BloodlineBloodPool] 找不到 Resources/{ShaderPath}，血泊特效不顯示。");
            return;
        }
        _mat = new Material(sh) { hideFlags = HideFlags.HideAndDontSave };
        var poolTex = LoadTex(PoolTexPath);
        var stainTex = LoadTex(StainTexPath);
        if (poolTex == null || stainTex == null)
            Debug.LogWarning($"[BloodlineBloodPool] 找不到 Resources/{PoolTexPath} 或 {StainTexPath}，血泊／血跡會是空的。");
        if (poolTex != null) _mat.SetTexture("_PoolTex", poolTex);
        if (stainTex != null) _mat.SetTexture("_StainTex", stainTex);
        _mat.SetFloat("_StainCells", StainCells);

        if (_quad == null)
        {
            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            var px = new Color32[16];
            for (int i = 0; i < px.Length; i++) px[i] = new Color32(255, 255, 255, 255);
            tex.SetPixels32(px);
            tex.Apply(false, true);
            _quad = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);   // 1×1 世界單位
        }

        // ⚠ 獨立物件、不是玩家子物件（同 BloodlineDrought／BloodlineArc：子物件會被角色 localScale／flipX 二次影響）。
        _root = new GameObject("BloodlineBloodPool");
        _root.transform.SetParent(transform.parent, false);
        _root.transform.position = Vector3.zero;
        var go = new GameObject("Ground");
        go.transform.SetParent(_root.transform, false);
        _groundSr = go.AddComponent<SpriteRenderer>();
        _groundSr.sprite = _quad;
        _groundSr.sharedMaterial = _mat;
        _groundSr.color = Color.white;
        _groundSr.enabled = false;

        _stamps.Clear();
        _hasLast = false;
        _amt = 0f;
        for (int i = 0; i < MaxBubbles; i++) _bubbleArr[i] = new Vector4(0f, 0f, 0f, -1f);
    }

    // 圖若以 Sprite 匯入（VfxEffects 底下會被 GameEffectTextureImportSettings 設成 Sprite），Texture2D 載不到就從 Sprite 拿（同 BloodlineMist）
    static Texture2D LoadTex(string path)
    {
        var tex = Resources.Load<Texture2D>(path);
        if (tex != null) return tex;
        var spr = Resources.Load<Sprite>(path);
        return spr != null ? spr.texture : null;
    }

    // ───────────────────────── 每幀 ─────────────────────────

    void LateUpdate()
    {
        if (_styleName == null) return;
        if (!_built) { Build(); return; }
        if (_mat == null) return;

        if (_anim == null) _anim = GetComponent<PlayerAnimator>();
        bool dormant = _anim != null && _anim.CurrentAnimState == PlayerAnimator.State.Dormant;
        bool visible = !Dipan.Cutscene.PlayerVisibility.IsHidden
                       && (_anim == null || _anim.BodyFxVisible || dormant)
                       && (_hostSr == null || _hostSr.enabled);
        if (!visible)
        {
            _stamps.Clear();
            _hasLast = false;
            _amt = 0f;
            for (int i = 0; i < MaxBubbles; i++) _bubbleArr[i].w = -1f;
            if (_groundSr != null) _groundSr.enabled = false;
            return;
        }

        float dt = Time.deltaTime;
        if (dt <= 0f) return;   // 暫停：維持上一幀的樣子（凍住）
        _time += dt;

        float H = _pc != null ? _pc.ScaledCharacterHeight : 2f;
        Vector2 feet = GroundSpot() + new Vector2(0f, CenterLift * H);
        float px = H / Mathf.Max(1f, SpritePixelsPerBody);

        // 血泊大小＝化血程度：蟄伏中跟著 DormantAmount（化血 0→1、循環 1、湧出 1→0）；沒在蟄伏（含被打斷）就很快收到 0
        float target = dormant ? _anim.DormantAmount : 0f;
        float rate = dormant ? Mathf.Max(0.01f, DormantEase) : 1f / Mathf.Max(0.01f, CancelHideTime);
        _amt = Mathf.MoveTowards(_amt, target, dt * rate);
        float rx = PoolRadiusX * H, ry = rx * PoolTexAspect;   // 可見血泊的橫／縱半徑（泡泡範圍用）
        if (!WalkTrail) _stamps.Clear();
        if (_amt <= 0.001f && _stamps.Count == 0)
        {
            _hasLast = false;
            for (int i = 0; i < MaxBubbles; i++) _bubbleArr[i].w = -1f;
            if (_groundSr != null) _groundSr.enabled = false;
            return;
        }
        float grow = Mathf.Max(0.001f, PoolMaxScale * Mathf.SmoothStep(0f, 1f, _amt));

        if (WalkTrail) UpdateStamps(feet, rx, dt, H);
        UpdateBubbles(feet, rx * grow, ry * grow, dt);
        UpdateGround(feet, rx, grow, px);
    }

    void UpdateStamps(Vector2 feet, float rx, float dt, float H)
    {
        // 換地圖／傳送：一幀跳太遠就把舊血痕清掉
        if (_hasLast && (feet - _lastFeet).sqrMagnitude > (3f * H) * (3f * H)) _stamps.Clear();
        _lastFeet = feet;
        _hasLast = true;

        float cutAge = -Mathf.Log(Mathf.Clamp(StampCutoff, 0.001f, 0.99f)) * Mathf.Max(0.05f, TrailDecay);
        for (int i = _stamps.Count - 1; i >= 0; i--)
        {
            var s = _stamps[i];
            s.Age += dt;
            if (s.Age > cutAge) { _stamps.RemoveAt(i); continue; }
            _stamps[i] = s;
        }

        float step = Mathf.Max(0.01f, StampSpacing * rx);
        if (_stamps.Count == 0 || (feet - _stamps[_stamps.Count - 1].Pos).sqrMagnitude >= step * step)
        {
            if (_stamps.Count >= MaxStamps - 1) _stamps.RemoveAt(0);   // [0] 留給「目前腳下」
            _stamps.Add(new Stamp { Pos = feet, Age = 0f, Variant = Random.Range(0, StainCells) + (Random.value < 0.5f ? 0.5f : 0f) });
        }
    }

    void UpdateBubbles(Vector2 feet, float rx, float ry, float dt)
    {
        float life = Mathf.Max(0.05f, BubbleLife);
        for (int i = 0; i < MaxBubbles; i++)
            if (_bubbleArr[i].w >= 0f) { _bubbleArr[i].w += dt / life; if (_bubbleArr[i].w > 1f) _bubbleArr[i].w = -1f; }

        if (_amt < BubbleFrom) { _bubbleAcc = 0f; return; }
        _bubbleAcc += dt * BubbleRate;
        while (_bubbleAcc >= 1f)
        {
            _bubbleAcc -= 1f;
            for (int i = 0; i < MaxBubbles; i++)
            {
                if (_bubbleArr[i].w >= 0f) continue;
                _bubbleArr[i] = new Vector4(feet.x + Random.Range(-0.8f, 0.8f) * rx, feet.y + Random.Range(-0.6f, 0.6f) * ry,
                                            Random.Range(2f, 4f), 0f);
                break;   // 滿了就這顆不冒
            }
        }
    }

    void UpdateGround(Vector2 feet, float rx, float grow, float px)
    {
        // 貼圖的半寬／半高（可見血泊只佔 TexVisibleFrac）
        float phx = rx * grow / TexVisibleFrac, phy = phx * PoolTexAspect;
        float thx = rx * TrailRadiusScale / TexVisibleFrac, thy = thx * StainTexAspect;

        int n = 0;
        _stampArr[n++] = new Vector4(feet.x, feet.y, 1f, 0f);   // [0]＝目前腳下（shader 不用，只為了跟足跡同一套排列）
        Vector2 min = feet - new Vector2(phx, phy), max = feet + new Vector2(phx, phy);
        float decay = Mathf.Max(0.05f, TrailDecay);
        for (int i = 0; i < _stamps.Count && n < MaxStamps; i++)
        {
            var s = _stamps[i];
            _stampArr[n++] = new Vector4(s.Pos.x, s.Pos.y, Mathf.Exp(-s.Age / decay), s.Variant);
            min = Vector2.Min(min, s.Pos - new Vector2(thx, thy));
            max = Vector2.Max(max, s.Pos + new Vector2(thx, thy));
        }
        for (int i = n; i < MaxStamps; i++) _stampArr[i] = Vector4.zero;

        // 方片蓋住血泊與所有血跡的外接框（貼圖本身已含透明邊，蠕動幅度很小，留一點餘裕就好）
        Vector2 pad = new Vector2(phx, phy) * 0.05f;
        min -= pad; max += pad;
        PlaceQuad(_groundSr, (min + max) * 0.5f, max - min);

        _mat.SetVectorArray("_Stamps", _stampArr);
        _mat.SetFloat("_StampCount", n);
        _mat.SetVector("_Radius", new Vector4(phx, phy, 0f, 0f));
        _mat.SetVector("_TrailRadius", new Vector4(thx, thy, 0f, 0f));
        _mat.SetVector("_Center", new Vector4(feet.x, feet.y, 0f, 0f));
        _mat.SetVectorArray("_Bubbles", _bubbleArr);
        _mat.SetFloat("_FxTime", _time);
        _mat.SetFloat("_PixelSize", px);

        if (_hostSr != null) _groundSr.sortingLayerID = _hostSr.sortingLayerID;
        _groundSr.sortingOrder = GroundOrder;
        _groundSr.enabled = true;
    }

    /// <summary>腳下那一點：問影子（逐動作定版的錨點），拿不到才退回 FeetWorldPos。</summary>
    Vector2 GroundSpot()
    {
        if (_shadow == null) _shadow = GetComponent<BlobShadow>();
        if (_shadow != null && _shadow.TryGetGroundSpot(out var c, out _)) return c;
        return _pc != null ? _pc.FeetWorldPos : (Vector2)transform.position;
    }

    /// <summary>把 1×1 方片擺到世界座標 center、大小 size（父節點有縮放也對）。</summary>
    void PlaceQuad(SpriteRenderer sr, Vector2 center, Vector2 size)
    {
        var t = sr.transform;
        t.position = new Vector3(center.x, center.y, 0f);
        Vector3 ps = t.parent != null ? t.parent.lossyScale : Vector3.one;
        float sx = Mathf.Abs(ps.x) > 1e-5f ? ps.x : 1f, sy = Mathf.Abs(ps.y) > 1e-5f ? ps.y : 1f;
        t.localScale = new Vector3(size.x / sx, size.y / sy, 1f);
    }

    void Clear()
    {
        if (_root != null) Destroy(_root);
        _root = null; _groundSr = null;
        if (_mat != null) { Destroy(_mat); _mat = null; }
        _stamps.Clear();
        _hasLast = false;
        _built = false;
    }

    void OnDisable() { Clear(); }
    void OnDestroy() { Clear(); }
}
