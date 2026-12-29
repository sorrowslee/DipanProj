using System.Collections.Generic;
using System.Globalization;
using Dipan.Vfx;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 第三階血統的「焚天龍影」（2026-12-28，熾龍重製）——**站定不動幾秒後**演一次（約 7.5 秒）：
/// 一道火從腳底竄起、螺旋捲著身體往上（前半圈蓋在身前、後半圈被身體擋住）→ 在頭頂聚成火球 → 爆開成一顆**火焰構成的龍首**，
/// 仰頭、前撲、朝面向噴一口火 → 燒散成火星。之後還站著就每 <see cref="IntervalMin"/>～<see cref="IntervalMax"/> 秒再演一次。
/// 一走路／攻擊／倒下／過場就在 <see cref="CloseTime"/> 秒內燒散（留在原地散，不跟著人跑），下次站定重新計時。
/// 只是外觀、不打怪。目前只有熾龍第三階 尼德霍格（表B `FireDragonStyle` = <c>FireDragon</c>）；取代原本攻擊時的熔岩爆（`AttackVfxId` 39，2026-12-29 移除）。
/// 見 readme/BLOODLINE.md §5b〈`FireDragonStyle`：焚天龍影〉。
///
/// ── 序列圖 ──
/// 火是離線流體模擬烤的（即時算不動）：tools/art/bloodline_Blazeborn/fx/（bake.c → pack_fire.py）→ Resources/VfxEffects/BloodlineFireDragon/
/// 四張單通道圖集＋frames.txt（每格在哪張圖、畫布上的位置）。畫布 960×900、腳底 (390,800)、角色高 225 像素。
/// 捲火 30 格/秒、龍 20 格/秒，shader 在相鄰兩格間淡化。**時間軸常數跟模擬綁在一起，改時間要重烤。**
///
/// ── 龍會依畫面空間縮小 ──
/// 原尺寸的龍首頂端在腳底上方約 3.1 個身高，鏡頭跟隨時角色在畫面正中央、上面只有約 2.5 個身高的空間。
/// 所以火球爆開前量一次「腳底到畫面上緣」，不夠就把龍縮小（<see cref="DragonSizeMin"/>～<see cref="DragonSize"/>），捲在身上的火不縮。
///
/// ── 沿用既有結論 ──
/// ・獨立物件（parent＝玩家的父節點），大小用 <c>ScaledCharacterHeight</c>（PROBLEMS E14）；位置問影子（<see cref="BlobShadow.TryGetGroundSpot"/>）。
/// ・面向在起火那一刻鎖定（同黑日／大氅化狼），演到一半轉身不會整條龍翻面。全部用自己累加的時間，暫停凍住。
/// </summary>
[DisallowMultipleComponent]
public class BloodlineFireDragon : MonoBehaviour
{
    const string ShaderPath = "Shaders/BloodlineFireDragon";
    const string TexDir = "VfxEffects/BloodlineFireDragon/";
    static readonly string[] TexNames = { "spiral_0", "dragon_0", "dragon_1", "dragon_2" };
    const int GroundOrder = 8;   // MapDepthSort 配置表的「地面特效」層

    [Header("什麼時候演（秒）")]
    /// <summary>站定（畫面在播 idle）多久才演第一次。</summary>
    public float IdleDelay = 3f;
    /// <summary>一直站著時，演完到下一次的間隔。</summary>
    public float IntervalMin = 8f;
    public float IntervalMax = 12f;
    /// <summary>走路／攻擊打斷時幾秒內燒散。</summary>
    public float CloseTime = 0.35f;

    [Header("龍的大小（1＝原尺寸，頂端約 3.1 個身高）")]
    public float DragonSize = 1f;
    /// <summary>畫面上方空間不夠時最多縮到多小。</summary>
    public float DragonSizeMin = 0.55f;

    [Header("亮度")]
    public float FireGain = 1f;
    /// <summary>火光照在地板與角色身上的強度（0＝不照）。</summary>
    public float LightGain = 1f;

    [Header("火星")]
    /// <summary>平常（含走路）腳邊每秒飄幾顆。</summary>
    public float FootEmberRate = 2.5f;
    /// <summary>演出時的火星多寡倍率。</summary>
    public float EmberAmount = 1f;
    public Color EmberColor = new Color(1f, 0.42f, 0.09f, 1f);

    // ── 模擬的時間軸（秒）與畫布（像素、y 朝下）。跟 bake.c 的 #define 同一組 ──
    const float T0 = 1.2f, T1 = 2.55f, TBurst = 3.45f, TRoar = 4.95f, THold = 6.25f, TOut = 7.15f, TEnd = 8.35f, TLast = 9.35f;
    const float CanvasFootX = 390f, CanvasFootY = 800f, CanvasH = 225f;
    const float FireTopY = CanvasFootY - CanvasH * 1.36f;   // 火球中心
    const float ScaleY = CanvasFootY - CanvasH;             // 頭頂；龍以這裡為中心縮放（縮小了也貼著頭）
    const float DragonTopH = 3.1f;                          // 龍首頂端離腳底幾個身高
    const float SpiralFps = 30f, SpiralStart = 1.2f, SpiralMax = 2.1f;
    const float DragonFps = 20f, DragonStart = 2.05f, DragonMax = 5f;

    struct Frame { public int tex; public Vector4 rect, uv; }   // rect＝畫布上的 左、上、寬、高（寬 0＝空格）

    static readonly Dictionary<char, List<Frame>> Frames = new Dictionary<char, List<Frame>>();
    static readonly Texture2D[] Tex = new Texture2D[TexNames.Length];
    static int _users;      // 幾個元件在用貼圖：最後一個關掉時才卸載（佔約 7 MB）
    static Sprite _quad;

    /// <summary>停止 Play 時歸零（專案關掉 Domain Reload，static 會殘留；由 PlayModeStaticReset 呼叫）。</summary>
    public static void ResetForPlayMode() { Frames.Clear(); System.Array.Clear(Tex, 0, Tex.Length); _users = 0; }

    static readonly int IdMap = Shader.PropertyToID("_Map"), IdRectA = Shader.PropertyToID("_RectA"), IdUvA = Shader.PropertyToID("_UvA"),
        IdRectB = Shader.PropertyToID("_RectB"), IdUvB = Shader.PropertyToID("_UvB"), IdRange = Shader.PropertyToID("_Range"),
        IdLight = Shader.PropertyToID("_Light"), IdCenter = Shader.PropertyToID("_Center"), IdGain = Shader.PropertyToID("_Gain"),
        IdTexA = Shader.PropertyToID("_TexA"), IdTexB = Shader.PropertyToID("_TexB");

    sealed class Layer { public SpriteRenderer sr; public Material mat; }

    PlayerController _pc;
    PlayerAnimator _anim;
    BlobShadow _shadow;
    SpriteRenderer _hostSr;

    string _styleName;
    bool _built, _using;
    GameObject _root;
    Layer _front, _back, _dragon, _floor, _body;
    readonly ResourceRequest[] _loading = new ResourceRequest[TexNames.Length];
    bool _ready;

    float _idle, _wait, _t, _close, _size, _footAcc, _emberAcc;
    bool _playing, _burstFired;
    float _facing = 1f, _H = 2f;
    Vector2 _foot;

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
        if (style != "FireDragon")
        {
            Debug.LogWarning($"[BloodlineFireDragon] 不認得的 FireDragonStyle「{style}」（可用：FireDragon），焚天龍影不顯示。");
            _styleName = null; Clear(); return;
        }
        Clear();
        _styleName = style;
        Build();
    }

    // ───────────────────────── 建立／載入 ─────────────────────────

    void Build()
    {
        if (_built) return;
        _built = true;

        var sh = Resources.Load<Shader>(ShaderPath);   // 專案慣例：Shader.Find 打包後容易是 null
        if (sh == null) { Debug.LogWarning($"[BloodlineFireDragon] 找不到 Resources/{ShaderPath}，焚天龍影不顯示。"); return; }
        if (!LoadFrames()) return;

        // 貼圖在背景載入（變身那一下不卡）；載好之前只是不演
        _using = true;
        _users++;
        for (int i = 0; i < TexNames.Length; i++) _loading[i] = Resources.LoadAsync<Texture2D>(TexDir + TexNames[i]);

        if (_quad == null)
        {
            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            var px = new Color32[16];
            for (int i = 0; i < px.Length; i++) px[i] = new Color32(255, 255, 255, 255);
            tex.SetPixels32(px);
            tex.Apply(false, true);
            _quad = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);   // 1×1 世界單位
        }

        // ⚠ 獨立物件、不是玩家子物件（同 BloodlineDragonPool：子物件會被角色 localScale／flipX 二次影響）。
        _root = new GameObject("BloodlineFireDragon");
        _root.transform.SetParent(transform.parent, false);
        _root.transform.position = Vector3.zero;
        _floor = NewLayer("FloorLight", sh, 1, BlendMode.DstColor, BlendMode.One);
        _back = NewLayer("SpiralBack", sh, 0, BlendMode.One, BlendMode.OneMinusSrcAlpha);
        _dragon = NewLayer("Dragon", sh, 0, BlendMode.One, BlendMode.OneMinusSrcAlpha);
        _body = NewLayer("BodyLight", sh, 2, BlendMode.One, BlendMode.One);
        _front = NewLayer("SpiralFront", sh, 0, BlendMode.One, BlendMode.OneMinusSrcAlpha);

        _idle = 0f;
        _wait = IdleDelay;
        Stop();
    }

    Layer NewLayer(string name, Shader sh, int mode, BlendMode src, BlendMode dst)
    {
        var go = new GameObject(name);
        go.transform.SetParent(_root.transform, false);
        var l = new Layer { sr = go.AddComponent<SpriteRenderer>(), mat = new Material(sh) { hideFlags = HideFlags.HideAndDontSave } };
        l.mat.SetFloat("_Mode", mode);
        l.mat.SetFloat("_SrcBlend", (float)src);
        l.mat.SetFloat("_DstBlend", (float)dst);
        l.sr.sprite = _quad;
        l.sr.sharedMaterial = l.mat;
        l.sr.enabled = false;
        return l;
    }

    /// <summary>讀影格表（只讀一次、所有元件共用）。</summary>
    static bool LoadFrames()
    {
        if (Frames.Count > 0) return true;
        var ta = Resources.Load<TextAsset>(TexDir + "frames");
        if (ta == null) { Debug.LogWarning($"[BloodlineFireDragon] 找不到 Resources/{TexDir}frames.txt，焚天龍影不顯示。"); return false; }
        foreach (var raw in ta.text.Split('\n'))
        {
            var line = raw.Trim();
            if (line.Length == 0 || line[0] == '#') continue;
            var c = line.Split(',');
            if (c.Length < 12) continue;
            float F(int i) => float.Parse(c[i], CultureInfo.InvariantCulture);
            // 層,第幾格,圖集,x,y,w,h（圖集像素、y 由上往下）,左,上（畫布像素）,縮放,圖集寬,圖集高
            int tex = System.Array.IndexOf(TexNames, c[2]), idx = (int)F(1);
            if (tex < 0) continue;
            if (!Frames.TryGetValue(c[0][0], out var list)) Frames[c[0][0]] = list = new List<Frame>();
            while (list.Count <= idx) list.Add(default);
            float sc = F(9), tw = F(10), th = F(11);
            list[idx] = new Frame
            {
                tex = tex,
                rect = new Vector4(F(7), F(8), F(5) / sc, F(6) / sc),
                uv = new Vector4(F(3) / tw, 1f - F(4) / th, sc / tw, -sc / th),
            };
        }
        return Frames.Count > 0;
    }

    bool TexturesReady()
    {
        if (_ready) return true;
        for (int i = 0; i < _loading.Length; i++) if (_loading[i] == null || !_loading[i].isDone) return false;
        for (int i = 0; i < _loading.Length; i++)
        {
            Tex[i] = _loading[i].asset as Texture2D;
            if (Tex[i] == null) Debug.LogWarning($"[BloodlineFireDragon] 找不到 Resources/{TexDir}{TexNames[i]}。");
            _loading[i] = null;
        }
        return _ready = true;
    }

    // ───────────────────────── 每幀 ─────────────────────────

    void LateUpdate()
    {
        if (_styleName == null) return;
        if (!_built) { Build(); return; }
        if (_root == null) return;

        if (_anim == null) _anim = GetComponent<PlayerAnimator>();
        bool visible = !Dipan.Cutscene.PlayerVisibility.IsHidden
                       && (_anim == null || _anim.BodyFxVisible)
                       && (_hostSr == null || _hostSr.enabled);
        if (!visible)   // 倒下／被藏起來：立刻收掉
        {
            _idle = 0f;
            _wait = IdleDelay;
            Stop();
            return;
        }

        float dt = Time.deltaTime;
        if (dt <= 0f) return;   // 暫停：維持上一幀的樣子（凍住）

        bool ready = TexturesReady();
        bool still = (_anim == null || _anim.CurrentAnimState == PlayerAnimator.State.Idle)
                     && !Dipan.Cutscene.CutsceneDirector.IsPlaying;

        if (!_playing) FootEmbers(dt);
        if (still) _idle += dt;
        else
        {
            _idle = 0f;
            _wait = IdleDelay;
            if (_playing && _close <= 0f) { _close = 1e-4f; ScatterEmbers(); }   // 被打斷：開始燒散
        }

        if (!_playing)
        {
            if (!still || !ready || _idle < _wait) return;
            Begin();
        }

        _t += dt;
        if (_close > 0f) _close += dt / Mathf.Max(0.01f, CloseTime);
        if (_t >= TLast || _close >= 1f)
        {
            Stop();
            _idle = 0f;
            if (still) _wait = Random.Range(Mathf.Min(IntervalMin, IntervalMax), Mathf.Max(IntervalMin, IntervalMax));
            return;
        }

        if (_close <= 0f)   // 被打斷後留在原地散
        {
            _H = _pc != null ? _pc.ScaledCharacterHeight : 2f;
            _foot = GroundSpot();
            PlayEmbers(dt);
        }
        if (_t < TBurst - 0.1f) _size = FitDragonSize();
        Draw();
    }

    void Begin()
    {
        _playing = true;
        _burstFired = false;
        _t = T0;
        _close = 0f;
        _emberAcc = 0f;
        bool faceRight = true;
        if (_hostSr != null && _pc != null) faceRight = _hostSr.flipX != _pc.SpriteSourceFacesRight;
        _facing = faceRight ? 1f : -1f;   // 起火那一刻鎖定
    }

    void Stop()
    {
        _playing = false;
        _close = 0f;
        if (_root == null) return;
        _front.sr.enabled = _back.sr.enabled = _dragon.sr.enabled = _floor.sr.enabled = _body.sr.enabled = false;
    }

    /// <summary>腳底到畫面上緣裝不裝得下龍首；裝不下就縮。</summary>
    float FitDragonSize()
    {
        var cam = Camera.main;
        if (cam == null || !cam.orthographic) return DragonSize;
        float room = (cam.transform.position.y + cam.orthographicSize - _foot.y) / Mathf.Max(0.01f, _H) - 0.05f;
        return Mathf.Clamp((room - 1f) / (DragonTopH - 1f), Mathf.Min(DragonSizeMin, DragonSize), DragonSize);
    }

    static float SS(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3f - 2f * t); }

    /// <summary>火頭捲到哪裡（0＝腳底、1＝頭頂上方，超過 1＝尾巴跟著收上去）。</summary>
    static float Head(float t)
    {
        float x = (t - T0) / (T1 - T0);
        return x < 0f ? 0f : x < 1f ? x * 0.55f + 0.45f * x * x : 1f + (x - 1f) * 2.1f;
    }

    /// <summary>龍那一層目前的縮放：聚火球時照原尺寸（接得上捲火），爆開後才過渡到要縮的大小。</summary>
    float LayerSize => Mathf.Lerp(1f, _size, SS(TBurst - 0.05f, TBurst + 0.35f, _t));

    /// <summary>模擬畫布上的一點 → 世界座標。</summary>
    Vector2 ToWorld(float x, float y, float size)
    {
        float u = _H / CanvasH;
        return new Vector2(_foot.x + _facing * u * size * (x - CanvasFootX),
                           _foot.y + u * (CanvasFootY - ScaleY + (ScaleY - y) * size));
    }

    void Draw()
    {
        int order = _hostSr != null ? _hostSr.sortingOrder : 0;
        float fade = Mathf.Clamp01(_close);
        DrawFire(_back, 'B', (_t - SpiralStart) * SpiralFps, 1f, new Vector4(SpiralMax, 0f, fade, 0f), order - 1);
        DrawFire(_dragon, 'D', (_t - DragonStart) * DragonFps, LayerSize, new Vector4(DragonMax, 0f, fade, 1f), order - 1);
        DrawFire(_front, 'F', (_t - SpiralStart) * SpiralFps, 1f, new Vector4(SpiralMax, 0f, fade, 0f), order + 2);

        // 火光：捲火跟著火頭往上照；火球爆開閃一下、噴火時再亮一段
        float hd = Head(_t);
        float heli = SS(T0, T0 + 0.3f, _t) * (1f - SS(0.5f, 1.7f, hd) * 0.7f) * (1f - SS(1.5f, 2.02f, hd));
        float drag = (SS(T1 - 0.3f, TBurst, _t) * 0.6f + 0.7f * SS(TBurst, TBurst + 0.3f, _t)) * (1f - SS(TOut + 0.3f, TEnd + 0.4f, _t))
                     * (1f + 0.9f * SS(TRoar - 0.05f, TRoar + 0.1f, _t) * (1f - SS(THold - 0.3f, THold + 0.2f, _t))
                           + 1.2f * Mathf.Exp(-Mathf.Abs(_t - TBurst - 0.08f) * 9f));
        float k = LightGain * (1f - fade) * (0.9f + 0.2f * Mathf.PerlinNoise(_t * 7f, 0.3f));
        var light = new Vector4(heli * k, drag * k, Mathf.Clamp(hd * 1.3f, 0f, 1.1f), 0f);
        var center = new Vector4(_foot.x, _foot.y, _H, 0f);

        _floor.mat.SetVector(IdLight, light);
        _floor.mat.SetVector(IdCenter, center);
        PlaceQuad(_floor.sr, _foot, new Vector2(6f, 3f) * _H);
        Show(_floor.sr, GroundOrder);

        // 角色受光：同一張圖、同一個位置再加色疊一次。被打斷後人已經跑開，就不照了
        if (_hostSr != null && _hostSr.sprite != null && _close <= 0f)
        {
            _body.mat.SetVector(IdLight, light);
            _body.mat.SetVector(IdCenter, center);
            _body.sr.sprite = _hostSr.sprite;
            _body.sr.flipX = _hostSr.flipX;
            _body.sr.flipY = _hostSr.flipY;
            Vector3 sc = _hostSr.transform.lossyScale;
            PlaceQuad(_body.sr, _hostSr.transform.position, sc);
            _body.sr.transform.rotation = _hostSr.transform.rotation;
            Show(_body.sr, order + 1);
        }
        else _body.sr.enabled = false;
    }

    /// <summary>畫一層火：f＝第幾格（含小數，小數＝往下一格淡化多少）。</summary>
    void DrawFire(Layer l, char layer, float f, float size, Vector4 range, int order)
    {
        if (!Frames.TryGetValue(layer, out var list)) { l.sr.enabled = false; return; }
        int i = Mathf.FloorToInt(f);
        Frame a = i >= 0 && i < list.Count ? list[i] : default, b = i + 1 >= 0 && i + 1 < list.Count ? list[i + 1] : default;
        if (a.rect.z <= 0f && b.rect.z <= 0f) { l.sr.enabled = false; return; }

        // 方片＝兩格範圍的聯集
        Vector4 ra = a.rect.z > 0f ? a.rect : b.rect, rb = b.rect.z > 0f ? b.rect : a.rect;
        float x0 = Mathf.Min(ra.x, rb.x), y0 = Mathf.Min(ra.y, rb.y), x1 = Mathf.Max(ra.x + ra.z, rb.x + rb.z), y1 = Mathf.Max(ra.y + ra.w, rb.y + rb.w);
        float u = _H / CanvasH * size;
        PlaceQuad(l.sr, ToWorld((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, size), new Vector2((x1 - x0) * u, (y1 - y0) * u));

        // ToWorld 的反函數（一次式）
        float baseY = _foot.y + _H * (CanvasFootY - ScaleY) / CanvasH;
        l.mat.SetVector(IdMap, new Vector4(CanvasFootX - _foot.x * _facing / u, _facing / u, ScaleY + baseY / u, -1f / u));
        range.y = f - i;
        l.mat.SetVector(IdRange, range);
        l.mat.SetVector(IdRectA, a.rect); l.mat.SetVector(IdUvA, a.uv); l.mat.SetTexture(IdTexA, Tex[a.tex]);
        l.mat.SetVector(IdRectB, b.rect); l.mat.SetVector(IdUvB, b.uv); l.mat.SetTexture(IdTexB, Tex[b.tex]);
        l.mat.SetFloat(IdGain, FireGain);
        Show(l.sr, order);
    }

    void Show(SpriteRenderer sr, int order)
    {
        if (_hostSr != null) sr.sortingLayerID = _hostSr.sortingLayerID;
        sr.sortingOrder = order;
        sr.enabled = true;
    }

    // ───────────────────────── 火星 ─────────────────────────

    void FootEmbers(float dt)
    {
        _footAcc += dt * FootEmberRate;
        while (_footAcc >= 1f)
        {
            _footAcc -= 1f;
            float H = _pc != null ? _pc.ScaledCharacterHeight : 2f, a = Random.Range(0f, Mathf.PI * 2f), r = Random.Range(0.12f, 0.3f) * H;
            var off = new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r * 0.35f);
            Emit(GroundSpot() + off, new Vector2(Random.Range(-0.03f, 0.03f), Random.Range(0.1f, 0.24f)) * H, H, Random.Range(0.8f, 1.5f), off.y < 0f);
        }
    }

    void PlayEmbers(float dt)
    {
        if (!_burstFired && _t >= TBurst)   // 火球爆開：四面噴
        {
            _burstFired = true;
            for (int n = Mathf.RoundToInt(55 * EmberAmount); n > 0; n--)
            {
                float a = Random.Range(0f, Mathf.PI * 2f), v = Random.Range(0.7f, 2.4f);
                Emit(ToWorld(CanvasFootX, FireTopY, 1f), new Vector2(Mathf.Cos(a) * v, Mathf.Sin(a) * v * 0.8f + 0.25f) * _H, _H, Random.Range(0.35f, 1.05f), true);
            }
        }

        float hd = Head(_t);
        bool roar = _t > TRoar && _t < THold - 0.25f;
        float rate = _t < T1 + 0.2f ? 70f : _t < TBurst ? 25f : _t < TEnd ? (roar ? 110f : 55f) : 0f;
        _emberAcc += dt * rate * EmberAmount;
        while (_emberAcc >= 1f)
        {
            _emberAcc -= 1f;
            if (_t < TBurst)   // 沿著火頭甩出來
            {
                float s = Mathf.Clamp01(hd - Random.value * 0.12f), th = -2.2f + Mathf.PI * 2f * 2.6f * s;
                float R = (0.44f - 0.07f * s) * (1f - SS(0.8f, 1f, s) * 0.97f) * (0.25f + 0.75f * SS(0f, 0.07f, s));
                var p = _foot + new Vector2(_facing * R * Mathf.Cos(th), 0.018f + 1.27f * Mathf.Pow(s, 1.05f) - 0.15f * R * Mathf.Sin(th)) * _H;
                Emit(p, new Vector2(Random.Range(-0.15f, 0.15f) - _facing * Mathf.Sin(th) * 0.2f, Random.Range(0.09f, 0.5f)) * _H, _H, Random.Range(0.45f, 1.25f), Mathf.Sin(th) > 0f);
            }
            else if (roar && Random.value < 0.55f)   // 跟著噴火衝出去
            {
                float a = -0.53f + Random.Range(-0.35f, 0.35f), v = Random.Range(1.6f, 3.9f) * LayerSize;
                Emit(ToWorld(CanvasFootX + 120f, FireTopY - 133f, LayerSize), new Vector2(_facing * Mathf.Cos(a), Mathf.Sin(a)) * (v * _H), _H, Random.Range(0.35f, 0.95f), true);
            }
            else   // 從龍身往後上方飄
                Emit(ToWorld(CanvasFootX + Random.Range(-230f, 170f), FireTopY + Random.Range(-320f, 70f), LayerSize),
                     new Vector2(-_facing * Random.Range(0.18f, 0.67f), Random.Range(0.27f, 1.1f)) * (_H * LayerSize), _H, Random.Range(0.5f, 1.4f), false);
        }
    }

    /// <summary>被打斷的那一刻：正在燒的地方散出一把火星。</summary>
    void ScatterEmbers()
    {
        for (int n = Mathf.RoundToInt(40 * EmberAmount); n > 0; n--)
        {
            Vector2 p = _t < TBurst
                ? _foot + new Vector2(Random.Range(-0.4f, 0.4f), Random.Range(0f, 1.3f) * Mathf.Clamp01(Head(_t))) * _H
                : ToWorld(CanvasFootX + Random.Range(-200f, 200f), FireTopY + Random.Range(-320f, 70f), LayerSize);
            Emit(p, new Vector2(Random.Range(-0.4f, 0.4f), Random.Range(0.1f, 0.7f)) * _H, _H, Random.Range(0.4f, 1.1f), false);
        }
    }

    void Emit(Vector2 pos, Vector2 vel, float H, float life, bool front)
    {
        string layer = _hostSr != null ? _hostSr.sortingLayerName : "Default";
        int order = (_hostSr != null ? _hostSr.sortingOrder : 0) + (front ? 3 : -1);
        VfxEmbers.Emit(pos, vel, EmberColor, Random.Range(0.018f, 0.034f) * H, life, layer, order);
    }

    // ───────────────────────── 位置／清理 ─────────────────────────

    /// <summary>腳下那一點：問影子（逐動作定版的錨點），拿不到才退回 FeetWorldPos。</summary>
    Vector2 GroundSpot()
    {
        if (_shadow == null) _shadow = GetComponent<BlobShadow>();
        if (_shadow != null && _shadow.TryGetGroundSpot(out var c, out _)) return c;
        return _pc != null ? _pc.FeetWorldPos : (Vector2)transform.position;
    }

    /// <summary>把 1×1 方片擺到世界座標 center、大小 size（父節點有縮放也對）。</summary>
    static void PlaceQuad(SpriteRenderer sr, Vector2 center, Vector2 size)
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
        _root = null;
        foreach (var l in new[] { _front, _back, _dragon, _floor, _body }) if (l != null && l.mat != null) Destroy(l.mat);
        _front = _back = _dragon = _floor = _body = null;
        for (int i = 0; i < _loading.Length; i++) _loading[i] = null;
        if (_using)
        {
            _using = false;
            if (--_users <= 0)   // 沒有人用了：把貼圖還回去
            {
                _users = 0;
                for (int i = 0; i < Tex.Length; i++) { if (Tex[i] != null) Resources.UnloadAsset(Tex[i]); Tex[i] = null; }
            }
        }
        _ready = false;
        _playing = false;
        _idle = _t = _close = 0f;
        _built = false;
    }

    void OnDisable() { Clear(); }
    void OnDestroy() { Clear(); }
}
