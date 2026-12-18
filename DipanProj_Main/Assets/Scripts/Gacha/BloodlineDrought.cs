using System.Collections.Generic;
using UnityEngine;
using Dipan.Vfx;

/// <summary>
/// 第三階血統的「旱災」（2026-12-18，旱魃重製）——**一直都在**的三件事，合成一層：
/// ① 腳下焦土：一圈乾裂的土，邊緣用雜訊打散。**站著不動才會「熱到」裂縫透出岩漿光**（站定後 <see cref="GlowHeatUp"/> 秒淡入，
///    跟一顆心跳 <see cref="PulsePeriod"/> 明暗、熱波由腳往外擴）；**走路時只有裂痕、沒有金光**（作者 2026-12-18：金光跟在後面反應慢、很怪）。
///    走過的地方留下焦土（只有裂痕），約 <see cref="TrailDecay"/> 秒慢慢冷卻（「所過之處赤地千里」）。shader <c>Custom/BloodlineDroughtGround</c>。
/// ② 身上裂縫脈動：子物件每幀抄宿主的 sprite，只讓裂縫像素加色發光，跟①同一顆心跳。shader <c>Custom/BloodlineCrackGlow</c>。
/// ③ 火星：從焦土與身上往上飄（共用 DipanVfx 的 <see cref="VfxEmbers"/>）；**焦土的火星跟金光一樣只有站定才冒**，身上的照常。
/// （第一版還有 GrabPass 熱浪，作者 2026-12-18 實機：不明顯又吃效能，整個拿掉。）
/// 目前只有殭屍系列第三階 旱魃（表B `DroughtStyle` = <c>Drought</c>，取代原本的 `HaloStyle` Disk 金色頭光）。
/// 見 readme/BLOODLINE.md §5b〈`DroughtStyle`：旱災〉。數值照模擬 tools/art/bloodline_Jiangshi/fx/drought_sim.py 調定（改算式要兩邊一起改）。
///
/// ── 沿用的既有結論 ──
/// ・焦土是**獨立物件**（parent＝玩家的父節點），大小用 <c>ScaledCharacterHeight</c>（PROBLEMS E14）。
/// ・**位置問影子**（<see cref="BlobShadow.TryGetGroundSpot"/>＝兩腳中點，逐動作定版的錨點），不是 <c>FeetWorldPos</c>：
///   後者是可見身體最低點，旱魃前後腳錯開時是前腳腳尖，第一版用它整圈偏下（作者 2026-12-18 回報）。
/// ・裂縫發光**刻意做成玩家的子物件**：它就是要跟角色同一個 transform（縮放、位置），flipX 每幀抄。
/// ・<c>PlayerAnimator.BodyFxVisible</c> 為 false（趴下／倒地／劇情隱藏）整層收掉，足跡清空。
/// ・全部用自己累加的時間（Time.deltaTime），開面板暫停時凍住。
/// </summary>
[DisallowMultipleComponent]
public class BloodlineDrought : MonoBehaviour
{
    const string GroundShaderPath = "Shaders/BloodlineDroughtGround";
    const string GlowShaderPath = "Shaders/BloodlineCrackGlow";
    const int MaxStamps = 64;   // shader 陣列大小（改這裡要一起改 shader 的 _Stamps[64]）

    [Header("焦土（× 身高）")]
    public float CrackRadiusX = 0.62f;     // 橫半徑
    public float CrackSquash = 0.45f;      // 縱／橫（俯視壓扁）
    public float CellSize = 0.09f;         // 龜裂塊大小（2026-12-18 作者嫌太密：0.0625 → 0.09；細裂紋強度／大小在 shader 的 _FineWeight／_FineScale）
    public float SpritePixelsPerBody = 176f;   // 一個身高是幾格角色像素（旱魃 idle 可見高）：焦土照這個格子像素化
    public float PulsePeriod = 2.4f;       // 心跳週期（秒），身體裂縫同一顆
    public float RipplePeriod = 1.6f;      // 熱波由腳往外的週期（秒）
    public float CenterLift = 0.05f;       // 焦土中心從影子（兩腳中點）再往上抬（× 身高）

    [Header("金光（只有站著不動才有）")]
    public float GlowHeatUp = 0.8f;        // 站定後金光淡入（秒）
    public float GlowCoolDown = 0.15f;     // 一走動金光熄掉（秒）
    public float MoveSpeedThreshold = 0.15f;   // 腳下每秒移動超過這個（× 身高）就算在走

    [Header("足跡")]
    public float TrailDecay = 1.4f;        // 走過的焦土冷卻時間常數（秒）：強度＝exp(−經過秒數／這個)
    public float StampSpacing = 0.25f;     // 每走多遠（× 焦土橫半徑）蓋一個足跡點
    public float StampCutoff = 0.12f;      // 強度低於這個就丟掉

    [Header("身上裂縫")]
    public float BodyGlowGain = 1f;

    [Header("火星")]
    public float EmberRate = 14f;          // 每秒幾顆
    public float GroundEmberShare = 0.6f;  // 從焦土冒的比例（其餘從身上）；焦土那份再乘金光程度＝走路時不冒

    const int GroundOrder = 8;             // MapDepthSort 配置表的「地面特效」層：壓在地上物、影子、角色底下
    const int GlowOffset = 1;              // 角色 +1
    const int EmberOffset = 2;

    PlayerController _pc;
    PlayerAnimator _anim;
    YSortByFeet _ysort;
    BlobShadow _shadow;
    SpriteRenderer _hostSr;

    string _styleName;
    bool _built;
    GameObject _root;
    SpriteRenderer _groundSr, _glowSr;
    Material _groundMat, _glowMat;
    static Sprite _quad;

    struct Stamp { public Vector2 Pos; public float Age; }
    readonly List<Stamp> _stamps = new List<Stamp>(MaxStamps);
    readonly Vector4[] _stampArr = new Vector4[MaxStamps];
    Vector2 _lastFeet;
    bool _hasLast;
    float _time, _emberAcc, _glowAmt;

    void Awake()
    {
        _pc = GetComponent<PlayerController>();
        _anim = GetComponent<PlayerAnimator>();
        _ysort = GetComponent<YSortByFeet>();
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
        if (style != "Drought")
        {
            Debug.LogWarning($"[BloodlineDrought] 不認得的 DroughtStyle「{style}」（可用：Drought），旱災特效不顯示。");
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

        var gs = Resources.Load<Shader>(GroundShaderPath);   // 專案慣例：Shader.Find 打包後容易是 null
        var cs = Resources.Load<Shader>(GlowShaderPath);
        if (gs == null || cs == null)
        {
            Debug.LogWarning($"[BloodlineDrought] 找不到 Resources/{GroundShaderPath} 或 {GlowShaderPath}，旱災特效不顯示。");
            return;
        }
        _groundMat = new Material(gs) { hideFlags = HideFlags.HideAndDontSave };
        _glowMat = new Material(cs) { hideFlags = HideFlags.HideAndDontSave };

        if (_quad == null)
        {
            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            var px = new Color32[16];
            for (int i = 0; i < px.Length; i++) px[i] = new Color32(255, 255, 255, 255);
            tex.SetPixels32(px);
            tex.Apply(false, true);
            _quad = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);   // 1×1 世界單位
        }

        // ⚠ 焦土是獨立物件、不是玩家子物件（同 BloodlineArc：子物件會被角色 localScale／flipX 二次影響）。
        _root = new GameObject("BloodlineDrought");
        _root.transform.SetParent(transform.parent, false);
        _root.transform.position = Vector3.zero;
        _groundSr = NewQuad("Ground", _root.transform, _groundMat);

        // 裂縫發光：刻意是玩家的子物件（跟角色同一個 transform）
        var g = new GameObject("BloodlineDroughtGlow");
        g.transform.SetParent(transform, false);
        _glowSr = g.AddComponent<SpriteRenderer>();
        _glowSr.sharedMaterial = _glowMat;
        _glowSr.enabled = false;

        _stamps.Clear();
        _hasLast = false;
        _glowAmt = 0f;
    }

    static SpriteRenderer NewQuad(string name, Transform parent, Material mat)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = _quad;
        sr.sharedMaterial = mat;
        sr.color = Color.white;
        sr.enabled = false;
        return sr;
    }

    // ───────────────────────── 每幀 ─────────────────────────

    void LateUpdate()
    {
        if (_styleName == null) return;
        if (!_built) { Build(); return; }
        if (_groundMat == null) return;

        if (_anim == null) _anim = GetComponent<PlayerAnimator>();
        bool visible = (_anim == null || _anim.BodyFxVisible) && (_hostSr == null || _hostSr.enabled);
        if (!visible)
        {
            // 趴下／倒地／隱藏：收掉，足跡清空
            _stamps.Clear();
            _hasLast = false;
            _glowAmt = 0f;
            SetVisible(false);
            return;
        }

        float dt = Time.deltaTime;
        if (dt <= 0f) return;   // 暫停：維持上一幀的樣子（凍住）
        _time += dt;

        float H = _pc != null ? _pc.ScaledCharacterHeight : 2f;
        Vector2 feet = GroundSpot() + new Vector2(0f, CenterLift * H);
        float px = H / Mathf.Max(1f, SpritePixelsPerBody);
        float rx = CrackRadiusX * H, ry = rx * CrackSquash;
        float pulse = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * _time / Mathf.Max(0.05f, PulsePeriod));

        bool moving = _hasLast && (feet - _lastFeet).magnitude / dt > MoveSpeedThreshold * H;
        _glowAmt = moving
            ? Mathf.MoveTowards(_glowAmt, 0f, dt / Mathf.Max(0.01f, GlowCoolDown))
            : Mathf.MoveTowards(_glowAmt, 1f, dt / Mathf.Max(0.01f, GlowHeatUp));

        UpdateStamps(feet, rx, dt, H);
        UpdateGround(feet, rx, ry, px, pulse, H);
        UpdateGlow(pulse);
        EmitEmbers(feet, rx, ry, H, dt);
    }

    void UpdateStamps(Vector2 feet, float rx, float dt, float H)
    {
        // 換地圖／傳送：一幀跳太遠就把舊足跡清掉（不然會在新地圖的同一個座標冒出焦土）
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

        // 走動時每隔一段蓋一個足跡點（最新的一個永遠在 _stamps 尾端）
        float step = Mathf.Max(0.01f, StampSpacing * rx);
        if (_stamps.Count == 0 || (feet - _stamps[_stamps.Count - 1].Pos).sqrMagnitude >= step * step)
        {
            if (_stamps.Count >= MaxStamps - 1) _stamps.RemoveAt(0);   // 留一格給「目前腳下」
            _stamps.Add(new Stamp { Pos = feet, Age = 0f });
        }
    }

    void UpdateGround(Vector2 feet, float rx, float ry, float px, float pulse, float H)
    {
        // [0]＝目前腳下（強度 1），其後＝足跡（強度依冷卻遞減）
        int n = 0;
        _stampArr[n++] = new Vector4(feet.x, feet.y, 1f, 0f);
        Vector2 min = feet, max = feet;
        float decay = Mathf.Max(0.05f, TrailDecay);
        for (int i = 0; i < _stamps.Count && n < MaxStamps; i++)
        {
            var s = _stamps[i];
            _stampArr[n++] = new Vector4(s.Pos.x, s.Pos.y, Mathf.Exp(-s.Age / decay), 0f);
            min = Vector2.Min(min, s.Pos);
            max = Vector2.Max(max, s.Pos);
        }
        for (int i = n; i < MaxStamps; i++) _stampArr[i] = Vector4.zero;

        // 方片蓋住所有足跡的外接框＋邊緣打散的餘裕
        Vector2 pad = new Vector2(rx, ry) * 1.4f;
        min -= pad; max += pad;
        PlaceQuad(_groundSr, (min + max) * 0.5f, max - min);

        _groundMat.SetVectorArray("_Stamps", _stampArr);
        _groundMat.SetFloat("_StampCount", n);
        _groundMat.SetVector("_Radius", new Vector4(rx, ry, 0f, 0f));
        _groundMat.SetVector("_Center", new Vector4(feet.x, feet.y, 0f, 0f));
        _groundMat.SetFloat("_Pulse", pulse);
        _groundMat.SetFloat("_GlowAmount", Mathf.SmoothStep(0f, 1f, _glowAmt));   // 只作用在「目前腳下」那圈，足跡永遠只有裂痕
        _groundMat.SetFloat("_FxTime", _time);
        _groundMat.SetFloat("_RipplePeriod", RipplePeriod);
        _groundMat.SetFloat("_PixelSize", px);
        _groundMat.SetFloat("_CellSize", CellSize * H);

        if (_hostSr != null) _groundSr.sortingLayerID = _hostSr.sortingLayerID;
        _groundSr.sortingOrder = GroundOrder;
        _groundSr.enabled = true;
    }

    void UpdateGlow(float pulse)
    {
        if (_glowSr == null || _hostSr == null || _hostSr.sprite == null) { if (_glowSr != null) _glowSr.enabled = false; return; }
        _glowSr.sprite = _hostSr.sprite;
        _glowSr.flipX = _hostSr.flipX;
        _glowSr.flipY = _hostSr.flipY;
        _glowSr.color = new Color(1f, 1f, 1f, _hostSr.color.a);   // 無敵閃爍／半透明時跟著淡
        _glowMat.SetFloat("_Pulse", pulse);
        _glowMat.SetFloat("_Gain", BodyGlowGain);
        _glowSr.sortingLayerID = _hostSr.sortingLayerID;
        _glowSr.sortingOrder = HostOrder() + GlowOffset;
        _glowSr.enabled = true;
    }

    void EmitEmbers(Vector2 feet, float rx, float ry, float H, float dt)
    {
        _emberAcc += dt * EmberRate;
        if (_emberAcc < 1f) return;
        string layer = _hostSr != null ? _hostSr.sortingLayerName : "Default";
        int order = HostOrder() + EmberOffset;
        var col = new Color(1f, 0.62f, 0.25f, 1f);
        while (_emberAcc >= 1f)
        {
            _emberAcc -= 1f;
            Vector2 p;
            if (Random.value < GroundEmberShare)
            {
                // 焦土的火星跟金光同進退：走路時不冒，站定後隨金光熱起來慢慢變多（作者 2026-12-18）
                if (Random.value >= _glowAmt) continue;
                float ang = Random.Range(0f, Mathf.PI * 2f), rr = Random.Range(0f, 0.8f);
                p = feet + new Vector2(Mathf.Cos(ang) * rr * rx, Mathf.Sin(ang) * rr * ry);
            }
            else
            {
                // 身上：胸口到肩膀一帶（裂縫集中處）
                p = feet + new Vector2(Random.Range(-0.12f, 0.12f) * H, Random.Range(0.5f, 0.78f) * H);
            }
            var vel = new Vector2(Random.Range(-0.02f, 0.02f) * H, Random.Range(0.08f, 0.15f) * H);
            VfxEmbers.Emit(p, vel, col, Random.Range(0.035f, 0.06f), Random.Range(0.9f, 1.7f), layer, order);
        }
    }

    /// <summary>腳下那一點：問影子（兩腳中點、逐動作定版），拿不到才退回 FeetWorldPos。</summary>
    Vector2 GroundSpot()
    {
        if (_shadow == null) _shadow = GetComponent<BlobShadow>();
        if (_shadow != null && _shadow.TryGetGroundSpot(out var c, out _)) return c;
        return _pc != null ? _pc.FeetWorldPos : (Vector2)transform.position;
    }

    /// <summary>角色腳底的 Y 排序（同 BloodlineArc：自己算，不等 YSortByFeet 的 LateUpdate）。</summary>
    int HostOrder()
    {
        float baseY = transform.position.y + (_ysort != null ? _ysort.FeetYOffset : 0f);
        return MapDepthSort.Order(baseY, 0);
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

    void SetVisible(bool on)
    {
        if (_groundSr != null) _groundSr.enabled = on;
        if (_glowSr != null) _glowSr.enabled = on;
    }

    void Clear()
    {
        if (_root != null) Destroy(_root);
        _root = null; _groundSr = null;
        if (_glowSr != null) Destroy(_glowSr.gameObject);
        _glowSr = null;
        if (_groundMat != null) { Destroy(_groundMat); _groundMat = null; }
        if (_glowMat != null) { Destroy(_glowMat); _glowMat = null; }
        _stamps.Clear();
        _hasLast = false;
        _built = false;
    }

    void OnDisable() { Clear(); }
    void OnDestroy() { Clear(); }
}
