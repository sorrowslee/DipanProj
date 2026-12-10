using UnityEngine;

/// <summary>
/// 第三階血統的「身後黑霧」——身上不斷往上冒的黑霧，霧裡會週期性凝結出骷髏頭、停一下再散回霧裡。
/// 兩個樣式（表B `MistStyle`）：<c>SoulSkull</c>＝酆都大帝的黑霧＋骷髏；<c>LustHeart</c>＝七宗罪－色慾的半透明粉霧＋愛心
/// （大愛心照骷髏的節奏凝結，另有小愛心常態往上飄）。見 readme/BLOODLINE.md §5b。
///
/// ── 是哪幾條既有結論拼起來的 ──
/// ① **shader 骨架抄 <c>Custom/BloodMist</c>（血霧衛士）**：兩張美術畫的煙霧密度圖
///    （Resources/UI/BossIntroPanel/BossIntroPanel_Smoke1/2）＋ domain warp。⚠ 不要改成純程序 noise
///    （BossAura 檔頭結論：fbm 生不出煙的絲與捲）。新開一支 <c>Custom/BloodlineMist</c>、原 BloodMist 不動。
/// ② **獨立物件＋畫在角色之下＋位置大小用 BodyCenterWorldPos／ScaledCharacterHeight**：完全照
///    <see cref="BloodlineHalo"/>（PROBLEMS E13、E14）。畫在下面 ⇒ 中央被身體擋住，霧只從輪廓冒出來。
/// ③ **趴著／倒下時整層關掉**（<c>PlayerAnimator.BodyFxVisible</c>），同 Halo。
/// ④ 不需要掛進 <c>PlayerController.RefreshBodyScaledVisuals()</c>：本元件每幀讀 ScaledCharacterHeight，體型變了自然會跟。
///
/// ── 骷髏 ──
/// 貼圖 Resources/VfxEffects/BloodlineMist/soul_skull（256×256，RGB＝灰階亮度、A＝形狀，ChatGPT 產＋去背）。
/// 一輪：等待（隨機）→ 凝結（shader 用煙霧密度圖當溶解門檻，霧一絲一絲聚成形）→ 停留 → 上方先散、整顆往上飄。
/// 左右肩後輪流出現。全部用 Time.deltaTime，開面板暫停時跟著凍住（shader 的 _Time 也跟 timeScale 走）。
///
/// ── 樣式的顏色與霧的濃淡 ──
/// SoulSkull 用 shader 的 Properties 預設值（原封不動）；LustHeart 在 <see cref="ApplyPalette"/> 建材質時覆寫。
/// 顏色寫 sRGB、這裡自己轉線性再用 SetVector 送（Linear 色彩空間，E11；不靠 SetColor 的自動轉換，結果才確定）。
/// 數值來自 numpy 預覽（tools/art/bloodline_Succuborn/fx/preview.py 的 B 色調，作者 2026-12-10 選定）——改這裡要兩邊一起改。
/// </summary>
[DisallowMultipleComponent]
public class BloodlineMist : MonoBehaviour
{
    const string ShaderPath = "Shaders/BloodlineMist";
    const string SmokeTexAPath = "UI/BossIntroPanel/BossIntroPanel_Smoke1";   // 厚重霧體
    const string SmokeTexBPath = "UI/BossIntroPanel/BossIntroPanel_Smoke2";   // 細絮煙流
    const string SkullTexPath = "VfxEffects/BloodlineMist/soul_skull";
    const string HeartTexPath = "VfxEffects/BloodlineMist/lust_heart";   // 色慾：煙凝成的手繪愛心（GPT 產，同骷髏做法）
    /// <summary>shader 的小愛心陣列長度（<c>_SmallHearts[4]</c>），兩邊要一致。</summary>
    const int SmallHeartSlots = 4;

    [Header("霧團大小與位置（× 角色高度）")]
    /// <summary>霧的 quad 寬 = 角色高度 × 此值。2026-11-09 用該隱 idle 在 numpy 預覽裡定的。</summary>
    public float WidthFactor = 1.7f;
    /// <summary>霧的 quad 高 = 角色高度 × 此值。2026-11-09 實機：2.4 時霧頂約 1.5 個酆都高，作者要約 1.2 ⇒ 底部不動、頂端往下收成 1.55。</summary>
    public float HeightFactor = 1.55f;
    /// <summary>quad 中心相對可見身體中心往上偏移「角色高度 × 此值」（負＝往下）。與 HeightFactor 一起改，維持 quad 底部在原位。</summary>
    public float CenterAboveBody = -0.125f;
    /// <summary>煙紋跟著世界位置走的比例（移動時霧往後流）。0 = 霧黏在身上。同 BloodMistVisual。</summary>
    public float WorldFlowFollow = 0.35f;

    [Header("色慾（LustHeart）的霧團大小與位置（× 角色高度；取代上面三個）")]
    /// <summary>2026-12-10 作者實機：照酆都的排法，粉霧在腳下拖很遠、頭上反而沒有 ⇒ 整團往上搬、底部收在腳底、頂端蓋過頭頂。</summary>
    public float LustWidthFactor = 1.5f;
    public float LustHeightFactor = 1.55f;
    /// <summary>正＝往上。0.18 ⇒ quad 底部約在腳下 0.1 個角色高（霧本身的底部漸層剛好收在腳底）。</summary>
    public float LustCenterAboveBody = 0.18f;

    float CurWidth => _hearts ? LustWidthFactor : WidthFactor;
    float CurHeight => _hearts ? LustHeightFactor : HeightFactor;
    float CurCenter => _hearts ? LustCenterAboveBody : CenterAboveBody;

    [Header("出現")]
    /// <summary>變身／換血統後霧由下往上長出來的秒數。</summary>
    public float FadeInTime = 0.8f;

    [Header("骷髏（MistStyle = SoulSkull 才有）")]
    public float SkullWaitMin = 2.5f;
    public float SkullWaitMax = 4.5f;
    public float SkullFormTime = 1.2f;
    public float SkullHoldTime = 1.0f;
    public float SkullFadeTime = 1.5f;
    /// <summary>骷髏中心（霧 quad 的 uv）。左肩後；另一側自動鏡射成 1 - x。</summary>
    public Vector2 SkullUv = new Vector2(0.37f, 0.74f);   // 2026-11-09 霧收矮後換算：約在肩膀高度
    /// <summary>骷髏大小（佔 quad 寬的比例；shader 用 _SkullPos.w＝寬/高 修正，世界裡是正方形）。</summary>
    public float SkullSize = 0.24f;
    /// <summary>從停留到散光，整顆往上飄多少（uv）。</summary>
    public float SkullDrift = 0.14f;   // 霧收矮後換算，世界裡的飄移量不變

    [Header("大愛心（MistStyle = LustHeart；節奏同骷髏，用上面的 Skull 時間）")]
    /// <summary>大愛心中心（霧 quad 的 uv）。左肩後；另一側自動鏡射。2026-12-10 預覽定的（比骷髏低一點，免得高出霧頂）。</summary>
    public Vector2 HeartUv = new Vector2(0.37f, 0.57f);   // 2026-12-10 霧團往上搬後換算，世界裡仍在肩膀高度
    /// <summary>大愛心大小（佔 quad 寬）。</summary>
    public float HeartSize = 0.25f;                        // quad 由 1.7 收窄成 1.5 ⇒ ×1.13，世界大小不變

    [Header("小愛心（MistStyle = LustHeart；常態從霧裡往上飄）")]
    /// <summary>兩顆小愛心出生的間隔（秒，隨機）。同時最多 4 顆（shader 陣列長度）。</summary>
    public float SmallSpawnMin = 0.5f;
    public float SmallSpawnMax = 1.1f;
    /// <summary>每顆從出現到散光的秒數（隨機）。</summary>
    public float SmallLifeMin = 2.0f;
    public float SmallLifeMax = 2.8f;
    /// <summary>大小（佔 quad 寬，隨機）；飄的過程從 0.85 倍長到 1.15 倍。</summary>
    public float SmallSizeMin = 0.068f;   // quad 收窄後 ×1.13，世界大小不變
    public float SmallSizeMax = 0.10f;
    /// <summary>出生高度（quad 的 uv，隨機）。2026-12-10 霧團往上搬後換算：世界裡仍在腰到胸口。</summary>
    public float SmallSpawnYMin = 0.22f;
    public float SmallSpawnYMax = 0.42f;
    /// <summary>往上飄的速度（uv／秒）。</summary>
    public float SmallRise = 0.12f;
    /// <summary>左右擺動的幅度（uv）。</summary>
    public float SmallSway = 0.025f;

    /// <summary>相對角色的排序偏移。-1 = 畫在角色之下。⚠ 改成正值霧會蓋住角色（E13 同類問題）。</summary>
    public int SortOffset = -1;

    string _style;
    bool _skulls;    // SoulSkull：骷髏
    bool _hearts;    // LustHeart：大愛心＋小愛心
    bool Emblem => _skulls || _hearts;   // 有沒有「霧中凝結的圖案」（共用同一個狀態機與 shader 的 _SkullTex）

    PlayerController _pc;
    PlayerAnimator _anim;
    YSortByFeet _ysort;

    GameObject _go;
    SpriteRenderer _sr;
    Sprite _sprite;
    Texture2D _quadTex;
    Material _mat;
    MaterialPropertyBlock _mpb;

    float _fade;
    float _seed;

    // 骷髏狀態機
    enum SkullPhase { Wait, Form, Hold, Fade }
    SkullPhase _phase = SkullPhase.Wait;
    float _phaseT;
    float _waitFor;
    bool _rightSide;

    // 小愛心
    struct SmallHeart { public bool Alive; public float X, Y, Size, Age, Life, Phase; }
    readonly SmallHeart[] _small = new SmallHeart[SmallHeartSlots];
    readonly Vector4[] _smallVec = new Vector4[SmallHeartSlots];
    float _smallWait;

    void Awake()
    {
        _pc = GetComponent<PlayerController>();
        _anim = GetComponent<PlayerAnimator>();
        _ysort = GetComponent<YSortByFeet>();
        _mpb = new MaterialPropertyBlock();
        _seed = Random.Range(0f, 10f);
    }

    /// <summary>設定樣式；留空 = 關掉這一層。重複傳同樣的值不會重建。</summary>
    public void SetStyle(string style)
    {
        style = string.IsNullOrWhiteSpace(style) ? null : style.Trim();
        if (style == null) { _style = null; Clear(); return; }
        if (style == _style && _go != null) return;
        _style = style;
        string key = style.ToLowerInvariant();
        _skulls = key == "soulskull";
        _hearts = key == "lustheart";
        _fade = 0f;
        ResetSkull();
        ResetSmall();
        Clear();   // 換樣式要換貼圖與調色盤 ⇒ 整個重建（只在換血統時發生）
        Build();
    }

    void ResetSkull()
    {
        _phase = SkullPhase.Wait;
        _phaseT = 0f;
        _waitFor = Random.Range(0.8f, 1.6f);   // 第一顆來得快一點，變身完馬上看得到
    }

    void ResetSmall()
    {
        for (int i = 0; i < SmallHeartSlots; i++) { _small[i].Alive = false; _smallVec[i] = Vector4.zero; }
        _smallWait = 0.3f;
    }

    void Build()
    {
        if (_go != null) return;
        _go = new GameObject("BloodlineMist");
        // ⚠ 獨立物件、不是玩家子物件（同 BloodlineHalo／BlobShadow：子物件會被角色 localScale 二次影響）。
        _go.transform.SetParent(transform.parent, false);
        _sr = _go.AddComponent<SpriteRenderer>();

        // 1×1 白點、PPU 1 ⇒ 世界尺寸 1×1、uv 0~1；大小全由 localScale 決定（同 BloodMistVisual／GroundCrackFx）。
        _quadTex = new Texture2D(1, 1, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
        _quadTex.SetPixel(0, 0, Color.white);
        _quadTex.Apply();
        _sprite = Sprite.Create(_quadTex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
        _sprite.name = "BloodlineMistQuad";
        _sprite.hideFlags = HideFlags.HideAndDontSave;
        _sr.sprite = _sprite;

        // 走 Resources.Load（專案慣例）——Shader.Find 打包後容易是 null。
        var sh = Resources.Load<Shader>(ShaderPath);
        if (sh == null)
        {
            Debug.LogWarning($"[BloodlineMist] 找不到 Resources/{ShaderPath}，黑霧不顯示。");
            _sr.enabled = false;
            return;
        }
        _mat = new Material(sh) { hideFlags = HideFlags.HideAndDontSave };
        var texA = LoadTex(SmokeTexAPath);
        var texB = LoadTex(SmokeTexBPath);
        if (texA == null || texB == null)
            Debug.LogWarning($"[BloodlineMist] 找不到煙霧密度圖 Resources/{SmokeTexAPath} 或 {SmokeTexBPath}。");
        else { _mat.SetTexture("_SmokeA", texA); _mat.SetTexture("_SmokeB", texB); }
        string emblemPath = _hearts ? HeartTexPath : SkullTexPath;
        var emblem = LoadTex(emblemPath);
        if (emblem != null) _mat.SetTexture("_SkullTex", emblem);
        else if (Emblem) Debug.LogWarning($"[BloodlineMist] 找不到圖案貼圖 Resources/{emblemPath}，只會有霧。");
        ApplyPalette();
        _sr.material = _mat;
    }

    /// <summary>
    /// 依樣式覆寫 shader 參數。SoulSkull 不覆寫（＝shader 預設值，酆都的外觀一點都不變）。
    /// LustHeart＝作者 2026-12-10 在預覽裡選的 B「半透明粉色煙」：本體亮粉、很透、煙紋放大變柔（TexScale／Warp 調小）。
    /// </summary>
    void ApplyPalette()
    {
        if (_mat == null || !_hearts) return;
        _mat.SetVector("_DeepColor", Lin(235, 125, 185));
        _mat.SetVector("_GlowColor", Lin(255, 185, 225));
        _mat.SetVector("_SkullColor", Lin(255, 215, 235));   // 愛心亮部
        _mat.SetFloat("_BodyTint", 0.50f);
        _mat.SetFloat("_WispBoost", 0.20f);
        _mat.SetFloat("_RimAmount", 0.30f);
        _mat.SetFloat("_Scatter", 0.14f);
        _mat.SetFloat("_FogMinAlpha", 0.08f);
        _mat.SetFloat("_MaxOpacity", 0.45f);
        _mat.SetFloat("_DensityLo", -0.10f);   // 比 Range 下限還低是刻意的：讓霧的濃淡變化更平緩（不像大理石紋）
        _mat.SetFloat("_DensityHi", 1.30f);
        _mat.SetFloat("_TexScale", 0.8f);
        _mat.SetFloat("_WarpAmount", 0.08f);
        _mat.SetFloat("_EmblemGlow", 0.18f);
        _mat.SetFloat("_TopFade0", 0.68f);    // 2026-12-10 作者：頭上應該有一點氣息 ⇒ 頂端晚一點才開始散、
        _mat.SetFloat("_TopNarrow", 0.70f);   //   也沒那麼快收窄
    }

    static Vector4 Lin(int r, int g, int b) =>
        new Vector4(Mathf.GammaToLinearSpace(r / 255f), Mathf.GammaToLinearSpace(g / 255f), Mathf.GammaToLinearSpace(b / 255f), 1f);

    // 圖若以 Sprite 匯入，Texture2D 載不到就從 Sprite 拿（同 BossIntroPanel／BloodMistVisual.LoadSmokeTex）
    static Texture2D LoadTex(string path)
    {
        var tex = Resources.Load<Texture2D>(path);
        if (tex != null) return tex;
        var spr = Resources.Load<Sprite>(path);
        return spr != null ? spr.texture : null;
    }

    void LateUpdate()
    {
        if (_style == null) return;
        if (_go == null) { Build(); return; }
        if (_mat == null) return;

        if (_anim == null) _anim = GetComponent<PlayerAnimator>();
        bool visible = _anim == null || _anim.BodyFxVisible;
        if (_sr.enabled != visible) _sr.enabled = visible;
        if (!visible) { _fade = 0f; if (_hearts) ResetSmall(); return; }   // 爬起來後重新由下往上長出來

        float dt = Time.deltaTime;
        _fade = Mathf.MoveTowards(_fade, 1f, dt / Mathf.Max(0.01f, FadeInTime));

        // ── 位置與大小 ──
        float h = _pc != null ? _pc.ScaledCharacterHeight : 2f;
        Vector2 c = _pc != null ? _pc.BodyCenterWorldPos : (Vector2)transform.position;
        float qw = Mathf.Max(0.01f, h * CurWidth), qh = Mathf.Max(0.01f, h * CurHeight);
        _go.transform.position = new Vector3(c.x, c.y + h * CurCenter, 0f);
        _go.transform.localScale = new Vector3(qw, qh, 1f);

        // ── 排序：與角色同一條算式，-1 沉到角色之下 ──
        float baseY = transform.position.y + (_ysort != null ? _ysort.FeetYOffset : 0f);
        _sr.sortingOrder = MapDepthSort.Order(baseY, 0) + SortOffset;

        // ── 骷髏 ──
        float skullT = -1f;
        Vector4 skullPos = Vector4.zero;
        if (Emblem) TickSkull(dt, out skullT, out skullPos);
        if (_hearts) TickSmall(dt);

        Vector2 worldUv = new Vector2(c.x / qw, c.y / qh) * WorldFlowFollow;
        _sr.GetPropertyBlock(_mpb);
        _mpb.SetFloat("_Fade", _fade);
        _mpb.SetFloat("_Seed", _seed);
        _mpb.SetVector("_WorldOffset", new Vector4(worldUv.x, worldUv.y, 0f, 0f));
        _mpb.SetFloat("_SkullT", skullT);
        _mpb.SetVector("_SkullPos", skullPos);
        _mpb.SetFloat("_QuadAspect", qw / qh);
        if (_hearts) _mpb.SetVectorArray("_SmallHearts", _smallVec);   // 長度固定 4（MPB 的陣列長度第一次設定就定死）
        _sr.SetPropertyBlock(_mpb);
    }

    void TickSkull(float dt, out float skullT, out Vector4 pos)
    {
        _phaseT += dt;
        switch (_phase)
        {
            case SkullPhase.Wait:
                if (_phaseT >= _waitFor) { _phase = SkullPhase.Form; _phaseT = 0f; }
                break;
            case SkullPhase.Form:
                if (_phaseT >= SkullFormTime) { _phase = SkullPhase.Hold; _phaseT = 0f; }
                break;
            case SkullPhase.Hold:
                if (_phaseT >= SkullHoldTime) { _phase = SkullPhase.Fade; _phaseT = 0f; }
                break;
            case SkullPhase.Fade:
                if (_phaseT >= SkullFadeTime)
                {
                    _phase = SkullPhase.Wait; _phaseT = 0f;
                    _waitFor = Random.Range(SkullWaitMin, Mathf.Max(SkullWaitMin, SkullWaitMax));
                    _rightSide = !_rightSide;   // 左右肩輪流
                }
                break;
        }

        float drift = 0f;
        switch (_phase)
        {
            case SkullPhase.Form: skullT = _phaseT / Mathf.Max(0.01f, SkullFormTime); break;
            case SkullPhase.Hold:
                skullT = 1f;
                drift = SkullDrift * 0.3f * (_phaseT / Mathf.Max(0.01f, SkullHoldTime));
                break;
            case SkullPhase.Fade:
            {
                float f = _phaseT / Mathf.Max(0.01f, SkullFadeTime);
                skullT = 1f + f;
                drift = SkullDrift * (0.3f + 0.7f * f);
                break;
            }
            default: skullT = -1f; break;
        }

        Vector2 cuv = _hearts ? HeartUv : SkullUv;
        float size = _hearts ? HeartSize : SkullSize;
        float x = _rightSide ? 1f - cuv.x : cuv.x;
        pos = new Vector4(x, cuv.y + drift, size, CurWidth / Mathf.Max(0.01f, CurHeight));
    }

    /// <summary>
    /// 小愛心：在兩側肩膀到腰之間出生（避開身體正中央——反正會被角色擋住），一邊往上飄一邊左右輕擺、長大一點，
    /// 前 0.3 秒淡入、壽命後 40% 淡出。結果寫進 _smallVec（xy＝uv 中心、z＝大小、w＝不透明度；w=0 的格子 shader 不畫）。
    /// </summary>
    void TickSmall(float dt)
    {
        _smallWait -= dt;
        if (_smallWait <= 0f)
        {
            for (int i = 0; i < SmallHeartSlots; i++)
            {
                if (_small[i].Alive) continue;
                bool left = Random.value < 0.5f;
                _small[i] = new SmallHeart
                {
                    Alive = true,
                    X = left ? Random.Range(0.22f, 0.40f) : Random.Range(0.60f, 0.78f),
                    Y = Random.Range(SmallSpawnYMin, Mathf.Max(SmallSpawnYMin, SmallSpawnYMax)),
                    Size = Random.Range(SmallSizeMin, Mathf.Max(SmallSizeMin, SmallSizeMax)),
                    Age = 0f,
                    Life = Random.Range(SmallLifeMin, Mathf.Max(SmallLifeMin, SmallLifeMax)),
                    Phase = Random.Range(0f, 6.283f),
                };
                break;   // 一次只生一顆；滿了就等下一輪
            }
            _smallWait = Random.Range(SmallSpawnMin, Mathf.Max(SmallSpawnMin, SmallSpawnMax));
        }

        for (int i = 0; i < SmallHeartSlots; i++)
        {
            ref SmallHeart h = ref _small[i];
            if (!h.Alive) { _smallVec[i] = Vector4.zero; continue; }
            h.Age += dt;
            float k = h.Age / Mathf.Max(0.01f, h.Life);
            if (k >= 1f) { h.Alive = false; _smallVec[i] = Vector4.zero; continue; }
            h.Y += SmallRise * dt;
            float x = h.X + Mathf.Sin(h.Age * 2.2f + h.Phase) * SmallSway;
            float a = Mathf.Clamp01(h.Age / 0.3f) * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.6f, 1f, k)));
            _smallVec[i] = new Vector4(x, h.Y, h.Size * (0.85f + 0.3f * k), a);
        }
    }

    void Clear()
    {
        if (_sr != null) _sr.sprite = null;
        if (_sprite != null) { Destroy(_sprite); _sprite = null; }
        if (_quadTex != null) { Destroy(_quadTex); _quadTex = null; }
        if (_mat != null) { Destroy(_mat); _mat = null; }
        if (_go != null) { Destroy(_go); _go = null; }
        _sr = null;
    }

    void OnDisable() { Clear(); }
    void OnDestroy() { Clear(); }
}
