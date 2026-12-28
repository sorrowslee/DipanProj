using Dipan.Vfx;
using UnityEngine;

/// <summary>
/// 第三階血統的「潭底龍影」（2026-12-28，應龍重製）——**站定不動幾秒後**，腳下擴開一汪深潭：
/// ① 龍在水底繞著他游：身體有深有淺、時隱時現；水面有波光、漣漪、角色的淡倒影，零星水珠往上飄。
/// ② 站滿 <see cref="FirstEyeDelay"/> 秒：繞圈的龍沉下去，巨大的龍頭正面浮上來（他剛好站在額頭上），金眼睜開、水面盪開大波、水珠噴起，
///    再沉回去、又開始繞圈；之後每 <see cref="EyeIntervalMin"/>～<see cref="EyeIntervalMax"/> 秒再一次。
/// ③ 一走路／攻擊／倒下／過場就在 <see cref="CloseTime"/> 秒內收掉，下次站定重新開始（作者 2026-12-28：走路時不用水塘，跟該隱化血同一套規則）。
/// 只是外觀、不打怪。目前只有雲龍第三階 應龍（表B `DragonPoolStyle` = <c>DragonPool</c>）；應龍血統原本自帶的「應龍水珠」同日移除。
/// 見 readme/BLOODLINE.md §5b〈`DragonPoolStyle`：潭底龍影〉。
///
/// ── 對照模擬 ──
/// 動作與外觀照 tools/art/bloodline_Cloudborn/fx/pool_dragon_sim.py（作者看過 v2 影片定案）；shader Custom/BloodlineDragonPool 是同一套算式。
/// 睜眼那段的秒數（<see cref="EyeCycle"/> 註解）以「開始沉下去」為 0。**改時間軸或 shader 算式要連模擬一起改**。
///
/// ── 沿用既有結論 ──
/// ・獨立物件（parent＝玩家的父節點），大小用 <c>ScaledCharacterHeight</c>（PROBLEMS E14）；位置問影子（<see cref="BlobShadow.TryGetGroundSpot"/>）。
/// ・排序 8＝地面特效層，壓在影子、角色、地上物底下。全部用自己累加的時間，暫停凍住。
/// </summary>
[DisallowMultipleComponent]
public class BloodlineDragonPool : MonoBehaviour
{
    const string ShaderPath = "Shaders/BloodlineDragonPool";
    const string TexDir = "VfxEffects/BloodlineDragonPool/";
    const int MaxDrops = 3;      // shader 陣列大小（改這裡要一起改 shader 的 _Drops[3]）
    const int GroundOrder = 8;   // MapDepthSort 配置表的「地面特效」層

    [Header("出現（秒）")]
    /// <summary>站定（畫面在播 idle）多久才出現。</summary>
    public float IdleDelay = 3f;
    public float OpenTime = 1f;
    /// <summary>走路／攻擊打斷時幾秒內收掉。</summary>
    public float CloseTime = 0.3f;

    [Header("巨龍睜眼（秒）")]
    /// <summary>水潭出現後多久第一次睜眼。</summary>
    public float FirstEyeDelay = 5.6f;
    public float EyeIntervalMin = 20f;
    public float EyeIntervalMax = 30f;

    [Header("大小與位置（× 角色高 H）")]
    public float PoolRadiusX = 1.17f;
    /// <summary>縱半徑＝橫半徑的幾成。</summary>
    public float PoolSquash = 0.47f;
    /// <summary>潭中心從影子再往上抬。</summary>
    public float CenterLift = 0.026f;
    /// <summary>倒影的鏡射線在潭中心下方多少（＝腳底附近）。</summary>
    public float MirrorDrop = 0.031f;

    [Header("繞圈的龍")]
    /// <summary>每秒繞多少弧度。</summary>
    public float SwimSpeed = 0.8f;

    [Header("往上飄的水珠")]
    public float MoteRate = 2.7f;
    /// <summary>睜眼那一下噴幾顆（半秒內）。</summary>
    public int BurstMotes = 60;
    public Color MoteColor = new Color(0.68f, 0.87f, 0.98f, 1f);

    // 睜眼一輪（秒，從繞圈的龍開始沉下去算起）
    const float CSink = 0.9f, CRise0 = 0.7f, CEye = 1.9f, COut = 4.0f, CEnd = 5.2f, CBack0 = 4.9f, CBack1 = 6.2f;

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

    readonly Vector4[] _drops = new Vector4[MaxDrops];
    float _idle, _amt, _show, _nextEye, _dropAcc, _moteAcc, _burstLeft;
    bool _eyeFired;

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
        if (style != "DragonPool")
        {
            Debug.LogWarning($"[BloodlineDragonPool] 不認得的 DragonPoolStyle「{style}」（可用：DragonPool），潭底龍影不顯示。");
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
            Debug.LogWarning($"[BloodlineDragonPool] 找不到 Resources/{ShaderPath}，潭底龍影不顯示。");
            return;
        }
        _mat = new Material(sh) { hideFlags = HideFlags.HideAndDontSave };
        BindTex("_BodyTex", "dragon_body");
        BindTex("_HeadTex", "dragon_head");
        BindTex("_EyeTex", "dragon_eyes");
        BindTex("_NoiseTex", "water_noise");

        if (_quad == null)
        {
            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            var px = new Color32[16];
            for (int i = 0; i < px.Length; i++) px[i] = new Color32(255, 255, 255, 255);
            tex.SetPixels32(px);
            tex.Apply(false, true);
            _quad = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);   // 1×1 世界單位
        }

        // ⚠ 獨立物件、不是玩家子物件（同 BloodlineBloodPool：子物件會被角色 localScale／flipX 二次影響）。
        _root = new GameObject("BloodlineDragonPool");
        _root.transform.SetParent(transform.parent, false);
        _root.transform.position = Vector3.zero;
        var go = new GameObject("Pool");
        go.transform.SetParent(_root.transform, false);
        _groundSr = go.AddComponent<SpriteRenderer>();
        _groundSr.sprite = _quad;
        _groundSr.sharedMaterial = _mat;
        _groundSr.color = Color.white;
        _groundSr.enabled = false;

        _idle = 0f;
        ResetShow();
    }

    void BindTex(string prop, string file)
    {
        var tex = Resources.Load<Texture2D>(TexDir + file);
        if (tex == null) { Debug.LogWarning($"[BloodlineDragonPool] 找不到 Resources/{TexDir}{file}。"); return; }
        _mat.SetTexture(prop, tex);
    }

    void ResetShow()
    {
        _amt = 0f;
        _show = 0f;
        _nextEye = Mathf.Max(0f, FirstEyeDelay);
        _eyeFired = false;
        _dropAcc = _moteAcc = _burstLeft = 0f;
        for (int i = 0; i < MaxDrops; i++) _drops[i] = new Vector4(0f, 0f, -1f, 0f);
        if (_groundSr != null) _groundSr.enabled = false;
    }

    // ───────────────────────── 每幀 ─────────────────────────

    void LateUpdate()
    {
        if (_styleName == null) return;
        if (!_built) { Build(); return; }
        if (_mat == null) return;

        if (_anim == null) _anim = GetComponent<PlayerAnimator>();
        bool visible = !Dipan.Cutscene.PlayerVisibility.IsHidden
                       && (_anim == null || _anim.BodyFxVisible)
                       && (_hostSr == null || _hostSr.enabled);
        if (!visible)   // 倒下／被藏起來：立刻收掉
        {
            _idle = 0f;
            ResetShow();
            return;
        }

        float dt = Time.deltaTime;
        if (dt <= 0f) return;   // 暫停：維持上一幀的樣子（凍住）

        bool still = (_anim == null || _anim.CurrentAnimState == PlayerAnimator.State.Idle)
                     && !Dipan.Cutscene.CutsceneDirector.IsPlaying;
        _idle = still ? _idle + dt : 0f;
        bool open = still && _idle >= IdleDelay;
        if (!open && _amt <= 0f) return;   // 還沒出現（方片本來就關著）

        _amt = Mathf.MoveTowards(_amt, open ? 1f : 0f, dt / Mathf.Max(0.01f, open ? OpenTime : CloseTime));
        if (_amt <= 0f) { ResetShow(); return; }
        _show += dt;

        float H = _pc != null ? _pc.ScaledCharacterHeight : 2f;
        Vector2 center = GroundSpot() + new Vector2(0f, CenterLift * H);
        float rx = PoolRadiusX * H, ry = rx * PoolSquash;
        float fill = Mathf.SmoothStep(0f, 1f, _amt);

        // 睜眼一輪播完：排下一次
        if (_show - _nextEye > CBack1)
        {
            _nextEye = _show + Random.Range(Mathf.Min(EyeIntervalMin, EyeIntervalMax), Mathf.Max(EyeIntervalMin, EyeIntervalMax));
            _eyeFired = false;
        }

        UpdateDrops(dt, fill);
        UpdatePool(center, rx, ry, H, fill);
        UpdateMotes(center, rx * fill, ry * fill, H, dt, open);
    }

    /// <summary>水面零星漣漪：約每 0.42 秒一圈、各活 1.15 秒。</summary>
    void UpdateDrops(float dt, float fill)
    {
        for (int i = 0; i < MaxDrops; i++)
            if (_drops[i].z >= 0f) { _drops[i].z += dt; if (_drops[i].z > 1.15f) _drops[i].z = -1f; }
        _dropAcc += dt;
        if (_dropAcc < 0.42f) return;
        _dropAcc = Random.Range(-0.1f, 0.1f);
        for (int i = 0; i < MaxDrops; i++)
        {
            if (_drops[i].z >= 0f) continue;
            float a = Random.Range(0f, Mathf.PI * 2f), r = (0.3f + 0.55f * Mathf.Sqrt(Random.value)) * fill;
            _drops[i] = new Vector4(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f, 0f);
            break;
        }
    }

    static float SS(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3f - 2f * t); }

    void UpdatePool(Vector2 center, float rx, float ry, float H, float fill)
    {
        // e＝睜眼這一輪走到幾秒（<0＝還沒開始）
        float e = _show - _nextEye;
        float ring = SS(0.5f, 1.5f, _show) * Mathf.Max(1f - SS(0f, CSink, e), SS(CBack0, CBack1, e));
        float big = SS(CRise0, CEye - 0.1f, e) * (1f - SS(COut, CEnd, e));
        float size = 0.74f + 0.26f * SS(0.5f, CEye + 0.1f, e) + 0.03f * Mathf.Sin(_show * 1.7f) - 0.12f * SS(COut, CEnd, e);
        float clear = SS(CEye - 1f, CEye + 0.3f, e) * (1f - SS(COut, CEnd, e));
        float eye = SS(CEye, CEye + 0.16f, e) * (1f - SS(COut + 0.1f, COut + 0.55f, e));
        float dark = SS(0f, 0.8f, e) * (1f - SS(COut + 0.3f, CEnd + 0.4f, e));
        float sinceEye = e >= CEye ? e - CEye : -1f;
        float flash = 1f + (sinceEye >= 0f ? 1.3f * Mathf.Exp(-5f * sinceEye) : 1.3f);

        // 方片：潭最大＝半徑 × 1.21（邊緣蠕動），外面再一圈濕地 0.1
        PlaceQuad(_groundSr, center, new Vector2(rx, ry) * (2f * (fill * 1.21f + 0.1f)));

        _mat.SetVector("_Center", new Vector4(center.x, center.y, 0f, 0f));
        _mat.SetVector("_Radius", new Vector4(rx, ry, H, fill));
        _mat.SetFloat("_FxTime", _show);
        _mat.SetVector("_Ring", new Vector4(ring, 1.1f + SwimSpeed * _show, 0f, 0f));
        _mat.SetVector("_Big", new Vector4(big, size, clear, eye));
        _mat.SetVector("_Pulse", new Vector4(flash, dark, sinceEye, 0f));
        _mat.SetVectorArray("_Drops", _drops);
        BindReflection(center.y - MirrorDrop * H);

        if (_hostSr != null) _groundSr.sortingLayerID = _hostSr.sortingLayerID;
        _groundSr.sortingOrder = GroundOrder;
        _groundSr.enabled = true;
    }

    /// <summary>把角色目前那張圖交給 shader 畫倒影：世界座標 → 貼圖 uv 是一次式（含左右翻面）。</summary>
    void BindReflection(float mirrorY)
    {
        var sp = _hostSr != null ? _hostSr.sprite : null;
        var tex = sp != null ? sp.texture : null;
        if (tex == null) { _mat.SetVector("_HostInfo", Vector4.zero); return; }
        var t = _hostSr.transform;
        Vector3 pos = t.position, sc = t.lossyScale;
        float sx = sc.x * (_hostSr.flipX ? -1f : 1f), sy = sc.y;
        if (Mathf.Abs(sx) < 1e-5f || Mathf.Abs(sy) < 1e-5f) { _mat.SetVector("_HostInfo", Vector4.zero); return; }
        Rect r = sp.rect;
        Vector2 pv = sp.pivot;
        float tw = tex.width, th = tex.height;
        float kx = sp.pixelsPerUnit / sx / tw, ky = sp.pixelsPerUnit / sy / th;   // 每世界單位走多少 uv
        _mat.SetTexture("_HostTex", tex);
        _mat.SetVector("_HostUV", new Vector4((r.x + pv.x) / tw - pos.x * kx, kx, (r.y + pv.y) / th - pos.y * ky, ky));
        _mat.SetVector("_HostRect", new Vector4(r.xMin / tw, r.yMin / th, r.xMax / tw, r.yMax / th));
        _mat.SetVector("_HostInfo", new Vector4(mirrorY, 1f, 0f, 0f));
    }

    /// <summary>水珠：平常零星幾顆往上飄，睜眼那半秒噴一批。前半圈的蓋在角色前面、後半圈的在角色後面。</summary>
    void UpdateMotes(Vector2 center, float rx, float ry, float H, float dt, bool open)
    {
        if (!open || _amt < 0.8f) { _moteAcc = 0f; return; }
        float e = _show - _nextEye;
        if (!_eyeFired && e >= CEye) { _eyeFired = true; _burstLeft = BurstMotes; }

        _moteAcc += dt * MoteRate;
        while (_moteAcc >= 1f) { _moteAcc -= 1f; EmitMote(center, rx, ry, H, false); }
        if (_burstLeft > 0f)
        {
            float before = _burstLeft;
            _burstLeft = Mathf.Max(0f, _burstLeft - dt / 0.5f * BurstMotes);
            for (int n = Mathf.CeilToInt(before) - Mathf.CeilToInt(_burstLeft); n > 0; n--) EmitMote(center, rx, ry, H, true);
        }
    }

    void EmitMote(Vector2 center, float rx, float ry, float H, bool burst)
    {
        float a = Random.Range(0f, Mathf.PI * 2f), r = Mathf.Sqrt(Random.value) * 0.85f;
        var off = new Vector2(Mathf.Cos(a) * r * rx, Mathf.Sin(a) * r * ry);
        var vel = new Vector2(Random.Range(-0.02f, 0.02f), burst ? Random.Range(0.25f, 0.64f) : Random.Range(0.11f, 0.25f)) * H;
        string layer = _hostSr != null ? _hostSr.sortingLayerName : "Default";
        int order = (_hostSr != null ? _hostSr.sortingOrder : 0) + (off.y < 0f ? 2 : -1);
        VfxEmbers.Emit(center + off, vel, MoteColor, Random.Range(0.02f, 0.035f) * H * (burst ? 1.25f : 1f),
                       burst ? Random.Range(1.3f, 2.3f) : Random.Range(1.6f, 2.8f), layer, order);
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
        _idle = _amt = _show = 0f;
        _built = false;
    }

    void OnDisable() { Clear(); }
    void OnDestroy() { Clear(); }
}
