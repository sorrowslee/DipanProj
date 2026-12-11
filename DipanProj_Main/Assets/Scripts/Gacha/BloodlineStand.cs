using UnityEngine;

/// <summary>
/// 第三階血統的「替身」——浮在宿主身後、代替宿主出手的半透明第二主體（JoJo 式替身，2026-12-11 女妖三階莫莉卡＋報喪女妖）。
/// 表B `StandStyle` 填 StandTable.csv 的 Key（目前只有 <c>Banshee</c>）。見 readme/BLOODLINE.md §5b〈`StandStyle`：替身〉。
///
/// ── 作者定的規則（TempImage/bloodline_Bansheeborn/ref/final_revision_20261211.md〈雙主體規則〉）──
/// ‧ 只有第三階有替身；替身就是該階的神格特效。
/// ‧ 子彈一律從宿主出去（MuzzleWorldPos 不動）；替身純演出：不碰撞、沒有影子、半透明（虛影靈體）。
/// ‧ 固定在宿主身後（面向的反側）、頭比宿主高一個頭（StandTable 的 Size／Lift／OffsetX）；宿主翻面時從背後滑到另一側。
/// ‧ 出手同步（看 PlayerController 的 AttackPoseSerial／舉手進度／按著／集氣）：
///     站著開火 → 跟宿主同一段舉手進度播到出手幀；走路中開火 → 宿主照播 walk、替身直接從出手幀出手；
///     按著連發 → 每發從出手幀播到 ComboEnd 再停住等下一發；持續型武器 → 出手幀～ComboEnd 一直循環；
///     集氣 → 停在舉手（出手幀前一張），放開才出手；放開開火 → 播完收手回待機。
/// ‧ 宿主倒下（死亡、變身倒地）→ 往上飄著淡出消散（變身時 timeScale＝0，淡出改用不受暫停影響的時間）；站起來後在背後凝聚淡入。
/// ‧ 宿主身上的效果替身都同步：受擊白閃、無敵閃爍（宿主 alpha）、充能發光、狀態染色、角色環境融合；劇情藏主角時一起藏。
///   MPB 只抄這幾個參數（不整包複製——宿主的 block 帶著它自己的 _MainTex）。夾縫閃爍（維達爾專用）不抄。
///
/// ⚠ 獨立 GameObject、不是玩家子物件（同 BloodlineFamiliar／Ghost／Mist：子物件會被角色 localScale 二次影響）。
/// ⚠ 序列圖直接用替身那個血統角色的（Folder＝例 Bansheeborn/Banshee），走 PlayerSpriteLibrary，Sync Map Assets 會收。
/// </summary>
[DisallowMultipleComponent]
public class BloodlineStand : MonoBehaviour
{
    enum Act { Idle, Windup, Strike, ChargeHold }

    static readonly string[] FloatProps = { "_FlashAmount", "_ChargeAmount", "_StatusTintAmount",
                                            "_EnvOn", "_EnvPivot", "_EnvSplit", "_EnvMix", "_BlackLift", "_Sat", "_LumBoost" };
    static readonly string[] VectorProps = { "_ChargeColor", "_StatusTint", "_EnvBase", "_EnvLit", "_LiftTint" };
    static int[] _floatIds, _vectorIds;
    static int _riftOnId;

    string _style;
    StandDef _def;

    PlayerController _pc;
    PlayerAnimator _anim;
    SpriteRenderer _hostSr;

    GameObject _go;
    SpriteRenderer _sr;
    MaterialPropertyBlock _hostMpb, _mpb;
    bool _built;

    // 依宿主角色高建的幀（宿主換體型就重建）
    Sprite[] _idle, _attack;
    float _builtHeight = -1f;
    float _footRel;     // idle 可見腳底相對 transform 的 Y（未縮放的 sprite pivot 置中）
    float _centerRel;   // idle 可見框水平中心相對 transform 的 X（未翻面）
    int _rel, _comboEnd;

    // 狀態
    Act _act = Act.Idle;
    float _actT, _idleT, _floatT;
    int _frame;
    int _lastSerial;
    bool _wasHeld;
    float _presence;            // 0＝消散、1＝完整
    bool _fadingOut;
    bool _snapSide = true;
    float _side = -1f, _sideVel;

    void Awake()
    {
        _pc = GetComponent<PlayerController>();
        _anim = GetComponent<PlayerAnimator>();
        _hostSr = GetComponent<SpriteRenderer>();
        if (_hostSr == null) _hostSr = GetComponentInChildren<SpriteRenderer>();
        if (_floatIds == null)
        {
            _floatIds = new int[FloatProps.Length];
            for (int i = 0; i < FloatProps.Length; i++) _floatIds[i] = Shader.PropertyToID(FloatProps[i]);
            _vectorIds = new int[VectorProps.Length];
            for (int i = 0; i < VectorProps.Length; i++) _vectorIds[i] = Shader.PropertyToID(VectorProps[i]);
            _riftOnId = Shader.PropertyToID("_RiftOn");
        }
    }

    /// <summary>設定樣式（StandTable 的 Key）；留空 = 關掉這一層。重複傳同樣的值不會重建。</summary>
    public void SetStyle(string style)
    {
        style = string.IsNullOrWhiteSpace(style) ? null : style.Trim();
        if (style == null) { _style = null; Clear(); return; }
        if (style == _style && _built) return;
        Clear();
        _style = style;
        Build();
    }

    void Build()
    {
        _built = true;
        if (!StandTable.Instance.TryGetDef(_style, out _def))
        {
            Debug.LogWarning($"[BloodlineStand] StandTable 找不到「{_style}」，替身不顯示。");
            _def = null;
            return;
        }
        if (!PlayerSpriteLibrary.Instance.Has(_def.Folder, _def.IdleAnim))
        {
            Debug.LogWarning($"[BloodlineStand] 「{_def.Folder}/{_def.IdleAnim}」沒有圖（序列圖放了嗎？跑過 Sync Map Assets 嗎？），替身不顯示。");
            _def = null;
            return;
        }
        _go = new GameObject("BloodlineStand_" + _style);
        _go.transform.SetParent(transform.parent, false);
        _sr = _go.AddComponent<SpriteRenderer>();
        if (_hostSr != null)
        {
            _sr.sortingLayerID = _hostSr.sortingLayerID;
            _sr.sharedMaterial = _hostSr.sharedMaterial;   // 跟宿主同一個材質（SpriteFlash：白閃／狀態染色／環境融合才吃得到）
        }
        _sr.enabled = false;
        _hostMpb = new MaterialPropertyBlock();
        _mpb = new MaterialPropertyBlock();
        _builtHeight = -1f;
        _presence = 0f;
        _fadingOut = false;
        _snapSide = true;
        _act = Act.Idle;
        _lastSerial = _pc != null ? _pc.AttackPoseSerial : 0;
    }

    /// <summary>依宿主角色高建替身的幀：idle 第一幀可見高＝宿主角色高 × Size；attack 依體積尺度對齊 idle（同 PlayerAnimator.ResolveTiles）。</summary>
    void BuildFrames(float h)
    {
        _builtHeight = h;
        var lib = PlayerSpriteLibrary.Instance;
        string folder = _def.Folder;
        float target = Mathf.Max(0.05f, h * _def.Size);
        float tile = 1f;
        if (lib.TryGetVisibleBox(folder, _def.IdleAnim, out var vbox, out _) && vbox.y > 0.0001f) tile = target / vbox.y;
        tile = Mathf.Clamp(tile, 0.1f, 30f);
        float idleSize = lib.GetActionSize(folder, _def.IdleAnim).Scale;
        float atkSize = lib.GetActionSize(folder, _def.AttackAnim).Scale;
        float atkTile = (idleSize > 0.0001f && atkSize > 0.0001f) ? Mathf.Clamp(tile * idleSize / atkSize, 0.1f, 30f) : tile;

        _idle = lib.GetFrames(folder, _def.IdleAnim, tile, 1f);
        _attack = lib.GetFrames(folder, _def.AttackAnim, atkTile, 1f);
        if (_attack != null && _attack.Length == 0) _attack = null;
        if (_go != null)
        {
            CharacterMipBias.Register(_idle, _go.transform);
            if (_attack != null) CharacterMipBias.Register(_attack, _go.transform);
        }

        _footRel = 0f; _centerRel = 0f;
        if (lib.TryGetVisibleBox(folder, _def.IdleAnim, out var size, out var offset, out var canvas))
        {
            float fy = PlayerSpriteLibrary.VisibleBottomFraction(size, offset, canvas);
            _footRel = (fy - 0.5f) * tile;      // pivot 置中（GetFrames bodyScale 1）
            _centerRel = offset.x * tile;
        }

        int n = _attack != null ? _attack.Length : 0;
        int rel = _def.ReleaseFrame >= 0 ? _def.ReleaseFrame : Dipan.Gacha.BloodlineTable.AttackReleaseFrameOf(folder);
        _rel = n > 0 ? Mathf.Clamp(rel, 0, n - 1) : 0;
        int ce = _def.ComboEnd >= 0 ? _def.ComboEnd : _rel + 4;
        _comboEnd = n > 0 ? Mathf.Clamp(ce, _rel, n - 1) : 0;
    }

    // ───────────────────────────── 每幀 ─────────────────────────────

    void LateUpdate()
    {
        if (_style == null || _def == null || _sr == null) return;
        if (_anim == null) _anim = GetComponent<PlayerAnimator>();
        if (_pc == null || _anim == null || _hostSr == null) return;

        float h = _pc.ScaledCharacterHeight;
        if (Mathf.Abs(h - _builtHeight) > 0.0005f) BuildFrames(h);
        if (_idle == null || _idle.Length == 0) { _sr.enabled = false; return; }

        if (Dipan.Cutscene.PlayerVisibility.IsHidden || !_hostSr.enabled)
        {
            _sr.enabled = false;
            _presence = 0f;          // 重新現身時從背後凝聚
            _snapSide = true;
            return;
        }

        float dt = Time.deltaTime;
        float fadeDt = Time.timeScale < 0.001f ? Time.unscaledDeltaTime : dt;   // 變身演出 timeScale＝0，消散照樣要動
        bool hostDown = _pc.IsDead || _anim.CurrentGeomState == PlayerAnimator.State.Dead || _anim.IsWakeUpBusy;

        // ── 存在感：倒下消散、站起來凝聚 ──
        if (hostDown)
        {
            if (_presence > 0f) _fadingOut = true;
            _presence = Mathf.Max(0f, _presence - fadeDt / _def.FadeOut);
        }
        else
        {
            _fadingOut = false;
            if (_presence <= 0f) _snapSide = true;   // 從無到有：直接出現在正確的那一側
            _presence = Mathf.Min(1f, _presence + fadeDt / _def.FadeIn);
        }
        if (_presence <= 0.0001f)
        {
            _sr.enabled = false;
            _act = Act.Idle;
            _lastSerial = _pc.AttackPoseSerial;
            return;
        }

        // ── 在宿主背後哪一側（翻面時滑過去）──
        bool hostRight = _hostSr.flipX != _pc.SpriteSourceFacesRight;
        float targetSide = hostRight ? -1f : 1f;
        if (_snapSide || dt <= 0f) { _side = targetSide; _sideVel = 0f; _snapSide = false; }
        else _side = Mathf.SmoothDamp(_side, targetSide, ref _sideVel, _def.FlipTime * 0.5f, Mathf.Infinity, dt);

        // ── 動作 ──
        UpdateAction(hostDown ? 0f : dt);
        bool useAttack = _act != Act.Idle && _attack != null;
        var frames = useAttack ? _attack : _idle;
        var sp = frames[Mathf.Clamp(_frame, 0, frames.Length - 1)];
        if (_sr.sprite != sp) _sr.sprite = sp;
        _sr.flipX = !hostRight;   // 來源圖朝右；替身面向跟宿主一樣

        // ── 位置：可見中心在宿主身後 OffsetX、可見腳底比宿主腳底高 Lift ──
        _floatT += dt;
        float bob = _def.FloatAmp > 0f ? Mathf.Sin(_floatT * Mathf.PI * 2f / _def.FloatPeriod) * _def.FloatAmp * h : 0f;
        float rise = _fadingOut ? (1f - _presence) * _def.FadeRise * h : 0f;
        float cx = _pc.BodyCenterWorldPos.x + _side * _def.OffsetX * h;
        float feetY = _pc.FeetWorldPos.y + _def.Lift * h + bob + rise;
        float centerRel = hostRight ? _centerRel : -_centerRel;
        _go.transform.position = new Vector3(cx - centerRel, feetY - _footRel, transform.position.z);

        // ── 排序：永遠畫在宿主後面 ──
        _sr.sortingLayerID = _hostSr.sortingLayerID;
        _sr.sortingOrder = _hostSr.sortingOrder - 1;
        if (_hostSr.sharedMaterial != null && _sr.sharedMaterial != _hostSr.sharedMaterial) _sr.sharedMaterial = _hostSr.sharedMaterial;

        // ── 顏色與效果同步 ──
        Color c = _hostSr.color;
        c.a *= _def.Alpha * _presence;
        _sr.color = c;
        SyncPropertyBlock();
        _sr.enabled = true;
    }

    void UpdateAction(float dt)
    {
        int serial = _pc.AttackPoseSerial;
        bool newShot = serial != _lastSerial;
        _lastSerial = serial;
        if (_attack == null) { TickIdle(dt); return; }

        bool held = _pc.IsAttackPoseHeld;
        float atkFps = _def.Fps * Mathf.Max(0.05f, _anim.AttackFpsMul);

        // 集氣：停在舉手（出手幀前一張），放開時（AttackPoseSerial 會再 +1）才出手
        if (_pc.IsChargingShot)
        {
            _act = Act.ChargeHold;
            int hold = Mathf.Max(0, _rel - 1);
            _frame = _pc.IsAttackWindingUp ? Mathf.RoundToInt(_pc.AttackWindupProgress * hold) : hold;
            _wasHeld = held;
            return;
        }
        // 站著舉手：跟宿主同一段進度播到出手幀
        if (_pc.IsAttackWindingUp)
        {
            _act = Act.Windup;
            _frame = Mathf.Clamp(Mathf.RoundToInt(_pc.AttackWindupProgress * _rel), 0, _rel);
            _wasHeld = held;
            return;
        }

        if (newShot) { _act = Act.Strike; _actT = 0f; }
        else if (_act == Act.Windup || _act == Act.ChargeHold) { _act = Act.Idle; _idleT = 0f; }   // 舉手被取消（換武器、開介面…）

        if (_act == Act.Strike)
        {
            // 放開的那一刻：從目前這張接著往後播（不要因為按著時累積的時間直接跳到最後）
            if (_wasHeld && !held) _actT = (_frame - _rel) / atkFps;
            _actT += dt;
            int step = Mathf.FloorToInt(_actT * atkFps);
            if (held)
            {
                int span = Mathf.Max(1, _comboEnd - _rel + 1);
                _frame = _pc.IsContinuousFireActive ? _rel + step % span      // 持續型：連打循環
                                                    : _rel + Mathf.Min(step, span - 1);   // 連發：每發播到 ComboEnd 停住等下一發
            }
            else
            {
                int f = _rel + step;
                if (f >= _attack.Length) { _act = Act.Idle; _idleT = 0f; }
                else _frame = f;
            }
        }
        _wasHeld = held;
        if (_act == Act.Idle) TickIdle(dt);
    }

    void TickIdle(float dt)
    {
        _act = Act.Idle;
        _idleT += dt;
        int n = Mathf.Max(1, _idle.Length);
        _frame = Mathf.FloorToInt(_idleT * _def.Fps) % n;
    }

    /// <summary>只抄宿主 MPB 裡跟「效果」有關的參數（白閃、充能、狀態染色、環境融合）；夾縫閃爍固定關。</summary>
    void SyncPropertyBlock()
    {
        _hostSr.GetPropertyBlock(_hostMpb);
        _sr.GetPropertyBlock(_mpb);
        for (int i = 0; i < _floatIds.Length; i++) _mpb.SetFloat(_floatIds[i], _hostMpb.GetFloat(_floatIds[i]));
        for (int i = 0; i < _vectorIds.Length; i++) _mpb.SetVector(_vectorIds[i], _hostMpb.GetVector(_vectorIds[i]));   // 原值照抄，不經 SetColor 的色彩空間轉換
        _mpb.SetFloat(_riftOnId, 0f);
        _sr.SetPropertyBlock(_mpb);
    }

    // ───────────────────────────── 清理 ─────────────────────────────

    void Clear()
    {
        if (_go != null) Destroy(_go);
        _go = null;
        _sr = null;
        _idle = null;
        _attack = null;
        _def = null;
        _built = false;
        _builtHeight = -1f;
        _presence = 0f;
        _act = Act.Idle;
    }

    void OnDisable() { if (_go != null) _go.SetActive(false); }
    void OnEnable() { if (_go != null) _go.SetActive(true); }
    void OnDestroy() { if (_go != null) Destroy(_go); }
}
