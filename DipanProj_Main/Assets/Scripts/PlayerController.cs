using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using Sorrows.Ballistics;
using Dipan.Vfx;

public class PlayerController : MonoBehaviour, IDamageable
{
    public float MoveSpeed = 5f;
    public LayerMask EnvLayer;
    public LayerMask EnemyLayer;

    [Header("Player Size")]
    public float PlayerScale = 1f;

    [Header("Player Stats")]
    public float PlayerMaxHealth = 1000f;   // ×10：2026-11-17 數值尺度放大（readme/EQUIPMENT.md §8）；實際值看 Player.prefab
    public float PlayerMaxMana = 500f;
    public float HealthRegenPerSec = 0f;
    public float ManaRegenPerSec = 50f;

    [Header("Hit Reaction (hardcoded for now)")]
    public float PlayerInvincibleTimeMs = 1000f;
    /// <summary>
    /// **束縛中**（骨牢／擒抱…）：鎖住移動，但**放行攻擊**——玩家只能原地打。
    /// 由 <see cref="PlayerBind"/> 開關，鏈動作 `bindPlayer` 驅動。
    ///
    /// <para>行為與教學的 <c>TutorialManager.FireOnly</c> 完全相同，所以在 <c>Update</c> 裡共用同一個分支。
    /// 另開一個旗標而不是直接沿用 FireOnly，是因為那個屬於教學流程的狀態機、
    /// 會被 <c>TutorialManager</c> 自己的步驟推進覆寫；演出用的束縛不該跟教學狀態糾纏在一起。</para>
    ///
    /// <para>⚠ static：整個遊戲同時只有一個玩家。換場景／讀檔要記得清（<see cref="PlayerBind.ResetForPlayMode"/>）。</para>
    /// </summary>
    public static bool Bound { get; internal set; }

    public float PlayerKnockbackThreshold = 0f;
    public float PlayerKnockbackPercent = 10f;

    private Animator _animator;            // 舊路線：Unity Animator（route B 啟用後會被停用，避免搶著換 sprite）
    private PlayerAnimator _playerAnim;    // 路線 B：程式逐格動畫（血統換外型，見 PlayerAnimator）
    private Rigidbody2D _rb;
    private Vector2 _moveInput;
    private SpriteRenderer _spriteRenderer;
    private WeaponManager _weaponManager;
    private Dipan.Inventory.InventorySystem _inventory;
    private int _lastEquippedWeaponItemId = -1;

    // ── 雙武器（2026-12-03，見 readme/INVENTORY.md〈雙武器〉）──
    /// <summary>切換武器的快捷鍵（手上那把 ↔ 待命那把）。</summary>
    const KeyCode SwapWeaponKey = KeyCode.Q;
    /// <summary>兩次切換之間的最短間隔（秒）：防連按抖動，也讓「切過去→切回來」不能在同一瞬間完成。</summary>
    const float SwapWeaponInterval = 0.2f;
    private int _lastWeaponSet = -1;          // 上次同步時手上是第幾組（-1＝還沒同步過）；變了＝玩家切換了武器
    private float _standbyFireTimer = 0f;     // **待命那把**的冷卻。兩把各自獨立、待命時照樣倒數（作者 2026-12-03 拍板）；切換時與 _fireTimer 互換
    private float _nextSwapTime = 0f;

    /// <summary>玩家的能力容器：身上所有裝備與鑲嵌珠累加出來的加成（見 readme/GEM_SOCKET.md）。</summary>
    private readonly PlayerAbilities _abilities = new PlayerAbilities();
    /// <summary>玩家目前的能力總表（給 UI / 除錯讀）。</summary>
    public PlayerAbilities Abilities => _abilities;
    /// <summary>
    /// 玩家身上的被動武器清單（裝備／血統／武器欄給的 Familiar 等，見 readme/PASSIVE_WEAPON.md）。
    /// 每幀比對簽章、變了才重算（<see cref="SyncPassiveWeapons"/>）。
    /// </summary>
    private readonly PassiveWeaponSet _passives = new PassiveWeaponSet();
    /// <summary>被動武器清單（給 UI / 除錯讀）。</summary>
    public PassiveWeaponSet Passives => _passives;
    private GroundEffectManager _groundEffectManager;
    private VfxManager _vfxManager;
    private HitReactionHandler _hitReaction;
    private CombatStats _stats;            // HP/MP 數值層（血/魔條訂閱它的事件）；見 readme/COMBAT.md
    private StatusController _status;      // 狀態效果（buff／debuff／DoT）；見 readme/STATUS_EFFECT.md
    private bool _wasControlled;           // 上一幀被暈眩／冰凍（剛進入時收招、解除時解開動畫定格）
    /// <summary>身上的狀態效果。</summary>
    public StatusController Status => _status;
    private float _fireTimer = 0f;
    // ── 連擊（RecipeTable BurstCount / BurstInterval）：扣一次扳機連射 N 發。第一發走正常 Shoot，
    //    其餘由 HandleFiring 依 BurstInterval 一發一發補出去（不看按鍵、不看冷卻）；冷卻 FireInterval 從最後一發算起。
    private int _burstRemaining = 0;          // 還沒射出去的發數
    private float _burstTimer = 0f;           // 距離下一發還有幾秒
    private WeaponData _burstWeapon;          // 這串連擊用的武器（集氣放開的 ×3 快照會整串沿用）
    private bool _meleeFlip;                  // 近戰左右爪交替：每揮一刀翻一次（刀光掃動方向鏡像）
    private bool _burstAimLocked;             // 連擊期間瞄準鎖定：整串都朝扣扳機那一刻的方向／落點，中途滑鼠跑掉不跟
    private Vector2 _burstAimPoint;           // 鎖定的滑鼠世界座標（法陣／落雷／拋物線用落點）
    private Vector2 _burstAimDir;             // 鎖定的方向（子彈／近戰／突進／連鎖用方向）
    private float _lastSkillAlertTime = -99f;
    private const float SkillAlertMinInterval = 0.4f;   // 技能提示（冷卻中/召喚已滿）最短間隔（秒），避免連點洗版
    // ── 攻擊動畫：出手幀制（2026-12-07）─────────────────────────────────────────────
    // 規格（作者 2026-12-07，readme/ACTORS_AND_COMBAT.md〈攻擊動畫怎麼播〉）：
    //   ① 按下開火 → 第 1 張到出手幀（表B AttackReleaseFrame）壓縮在 AttackWindupSeconds 內播完，**到出手幀那一刻才發射**；
    //   ② 沒按著（點一下）→ 發射後從出手幀自然播到最後一張、回 idle；
    //   ③ 按著且能射 → **停在出手幀**，後續發射照冷卻走、不再重播舉手（任何武器都一樣：子彈、雷射、佛光、集氣…）；
    //   ④ 走路／死亡直接取代攻擊動作（走路優先）；⑤ 按著一陣子後放開 → 從出手幀播到最後一張。
    //   補充：畫面在播走路時**不等**、立刻發射；舉手到一半開始走 ⇒ 這一發立刻射；收手途中又按 ⇒ 跳回出手幀立刻射；
    //         舉手途中放開 ⇒ 那一發照樣射（持續型武器例外：沒有「這一發」，放開就作廢）；冷卻中按下 ⇒ 跳提示、不舉手；
    //         換武器／被控制／死亡／開介面／換地圖 ⇒ 這一發作廢（CancelWindup）。
    // 2026-08-22～12-07 的舊做法（按下當下就發射、程式從圖猜起播幀／結束幀、按住重播）已整套退役。
    private bool _attackPoseHeld;   // 攻擊姿勢「持有中」：按著開火、而且已經舉手／發射過（放開就解除，動畫會收手播完）
    private bool _fireHeld;         // 本幀是否按著開火（HandleFiring 寫，TriggerAttackPose 讀）

    [Header("攻擊動畫")]
    // ⚠ 這個欄位是從 `MoveOverridesAttackPose`（預設 false）**改名**來的，不是單純改預設值——
    //    Unity 已經把舊欄位的 false 序列化進場景/prefab 了，只改程式裡的預設值不會生效（見 PROBLEMS **G4**）。
    //    換一個新名字＝新的序列化欄位，才會真的吃到這裡的 true。
    [Tooltip("一開始移動就取消攻擊動作（Cancel attack pose when moving）。\n" +
             "true（預設）＝走路優先：一移動就立刻切回走路，攻擊動作沒播完也直接砍掉；站定開火才看得到攻擊動作。\n" +
             "畫面在播走路時開火不等舉手、立刻發射。\n" +
             "false ＝移動中仍把當次攻擊動作完整播完，播完才還給走路。\n" +
             "2D 單張逐格圖沒辦法上下半身分離，移動與攻擊只能擇一顯示。")]
    public bool CancelAttackPoseWhenMoving = true;

    [Tooltip("舉手時間（Attack Windup Seconds）：按下開火後，攻擊序列圖第 1 張到出手幀壓縮在幾秒內播完，播到出手幀才發射。\n" +
             "＝每次按下第一發的發射延遲（按住連射的後續發射不等）。全遊戲一個值，Play 中可直接調。0＝不等、按下立刻發射。\n" +
             "作者 2026-12-07 先定 0.12；12fps 一格約 0.083 秒，低於 0.08 大概看不到舉手、高於 0.2 會覺得武器反應慢。")]
    public float AttackWindupSeconds = 0.12f;

    [Header("蟄伏（idle 一陣子後的特殊動作）")]
    [Tooltip("蟄伏等待秒數（Dormant Idle Seconds）：站著不動、沒在攻擊多少秒後播「蟄伏」。\n" +
             "只有序列圖資料夾有 dormant_in／dormant_loop 的血統才有（2026-12-16 目前只有太歲：縮成肉球）。\n" +
             "一移動或攻擊就立刻解除、原位噴血肉爆開（dormant_burst）。作者 2026-12-16 定 5 秒；≤0＝關閉。")]
    public float DormantIdleSeconds = 5f;
    private float _dormantIdleTimer;
    private bool _dormantAllowedThisFrame;   // 本幀走的是「一般操作」路徑（介面擋輸入／被控制／教學鎖移動都不算站著發呆）

    // 舉手中的這一發（出手幀制）。三種：離散武器的一發、持續型（雷射／佛光）的開啟、集氣武器的按下。
    private enum WindupKind { Discrete, Continuous, Charge }
    private bool _windupActive;
    private WindupKind _windupKind;
    private float _windupLeft, _windupTotal;
    private WeaponData _windupWeapon;
    private bool _windupPressed;        // 這一發是不是「剛按下」（決定失敗時要不要跳提示，同 Shoot 的 pressed）
    private bool _windupChargeRelease;  // 集氣：舉手途中就放開了 ⇒ 舉完那一刻射出

    private bool _continuousFireWasActive;   // 持續武器（雷射/佛光）攻擊動作只在「開始放的那一下」擺一次，用這個記上一幀狀態
    private float _contManaTimer = 0f;     // 持續型武器（雷射/佛光）的每秒耗魔計時器
    private bool _isDead = false;
    /// <summary>玩家是否已死（死亡動畫定格中、所有操作被鎖）。給演出類系統判斷「該中止了」。</summary>
    public bool IsDead => _isDead;
    // 環繞彈：**一把武器一組**，兩把環繞型武器可以並存（作者 2026-12-03 拍板）。
    // Owner＝那把武器的物品實例（兩把同種武器也分得開；WeaponData 每次重新解析都是新拷貝，不能當 key）。
    // 同一把再放一次只換掉自己那組；武器離開兩個武器組（卸下／換掉）時它那組跟著收掉（PruneOrbitalGroups）。
    private sealed class OrbitalGroup
    {
        public object Owner;
        public readonly List<BulletInstance> Bullets = new List<BulletInstance>();
        public float ExpireTime = -1f;   // <0＝不會自己到期
    }
    private readonly List<OrbitalGroup> _orbitalGroups = new List<OrbitalGroup>();
    /// <summary>工坊模擬／劇情武器／沒有實例的武器共用的 Owner（它們不屬於任何一個武器組）。</summary>
    private static readonly object OverrideOrbitalOwner = new object();

    // 持續型雷射光束（按住維持、放開銷毀）
    private readonly List<LaserBeam> _activeBeams = new List<LaserBeam>();
    // 每道光束的外觀（DipanVfx BeamVisual，讀 beam.Points 畫）；火焰噴射器模式沒有（改沿路鋪火焰）。
    private readonly List<BeamVisual> _beamVisuals = new List<BeamVisual>();
    // 武器表 LaserStyle 有填的雷射（黑色雷射，2026-12-08 死氣波）改用這個畫，見 DeathBeamVisual。
    private readonly List<DeathBeamVisual> _deathBeamVisuals = new List<DeathBeamVisual>();
    private readonly List<float> _beamAngleOffsets = new List<float>();
    private WeaponData _activeBeamWeapon;
    // 火焰噴射器：雷射的 TrailEffectID > 0 時，沿光束路徑維護一排循環火焰 Vfx（不畫光束本體）
    private readonly List<GameObject> _flameVfx = new List<GameObject>();
    private static readonly List<Vector2> _flamePosBuffer = new List<Vector2>(64);

    // 佛光：按住維持一個「跟著玩家移動」的 GroundEffect（圓形 AOE），放開/切武器銷毀
    private GroundEffectInstance _activeAura;
    private WeaponData _activeAuraWeapon;

    /// <summary>佛光（Mode=Aura）光環目前是否開著（按住左鍵/空白鍵維持中）。供新手教學偵測「玩家真的點亮佛燈」用。</summary>
    public bool IsAuraActive => _activeAura != null;

    /// <summary>
    /// **持續型武器（雷射／佛光）正在放**。離散武器永遠是 false（它的攻擊是瞬間的）。
    ///
    /// <para>要綁「玩家正在攻擊」的功能請分兩種情況：離散武器走
    /// <see cref="TrySpawnFireEffect"/>（每發都會經過），持續型武器**只有按下的那一幀**會經過它，
    /// 之後按著不放完全不再呼叫 ⇒ 想在持續攻擊期間反覆做事的，要每幀問這個屬性。
    /// （2026-09-13 的 BloodlineAttackFx 就是漏了這一半，症狀是「雷射按著只播第一次」。）</para>
    /// </summary>
    public bool IsContinuousFireActive => _activeBeams.Count > 0 || _activeAura != null;

    // ── 給替身（BloodlineStand，2026-12-11 女妖三階）同步出手用的唯讀狀態 ──
    /// <summary>每次「擺出手姿勢」（<see cref="TriggerAttackPose"/>：真的射出一發、持續型剛開始放、集氣開始／放開）就 +1。
    /// 畫面在播走路時也照加（本體不動、替身照樣出手）。替身看到數字變了就從自己的出手幀出拳一次。</summary>
    public int AttackPoseSerial { get; private set; }
    /// <summary>站著舉手中（出手幀制的 0.12 秒舉手；畫面在播走路時不算）。</summary>
    public bool IsAttackWindingUp => _windupActive && !WalkShown();
    /// <summary>舉手進度 0～1（不在舉手時回 0）。</summary>
    public float AttackWindupProgress => _windupActive && _windupTotal > 0.0001f ? Mathf.Clamp01(1f - _windupLeft / _windupTotal) : 0f;
    /// <summary>按著開火中（手停在出手幀；連發、持續型、集氣都是 true）。</summary>
    public bool IsAttackPoseHeld => _attackPoseHeld;
    /// <summary>集氣武器正在集氣（還沒放開）。</summary>
    public bool IsChargingShot => _isCharging;

    /// <summary>玩家現在能不能開火。兩個條件：**有裝備（主動）武器** ＋ **這張地圖沒禁用武器**（MapsTable 的 NoWeapon 欄）。
    /// 發射 guard 與「按攻擊鍵轉身面向滑鼠」都讀它，確保兩處判斷永遠一致。
    /// <para>當前武器是**被動型**（Familiar 浮游，只會來自工坊模擬／劇情覆寫；武器欄擋在 <see cref="OnInventoryChanged"/>）時視為空手：
    /// 按攻擊鍵沒反應、不轉身；那把武器由 <see cref="PassiveWeapons"/> 那條路運作（2026-10-01 起浮游是被動武器，可與主武器並存）。</para></summary>
    public bool CanFire
    {
        get
        {
            if (_weaponManager == null) return false;
            var w = _weaponManager.GetCurrentWeapon();
            if (w == null) return false;
            if (w.Recipe != null && WeaponModeSpec.IsPassive(w.Recipe.Mode)) return false;
            if (MapManager.Instance != null && MapManager.Instance.WeaponDisabled) return false;
            return true;
        }
    }

    /// <summary>被動武器現在能不能運作：活著 ＋ 這張地圖沒禁用武器。**不要求有主武器**（空手只戴護身符也要有水珠）。
    /// 背包開著時本體仍在、只是不射（發射節奏只在 HandleFiring 推進，與主武器一致）。</summary>
    public bool CanRunPassive
    {
        get
        {
            if (_isDead) return false;
            if (MapManager.Instance != null && MapManager.Instance.WeaponDisabled) return false;
            return true;
        }
    }

    /// <summary>
    /// 現在應該在運作的被動武器清單（<see cref="WeaponMode.Familiar"/> 等被動型）；不能運作（<see cref="CanRunPassive"/>）＝空。
    /// <see cref="WeaponFamiliar"/> 每幀問這個決定本體要不要存在——所以背包開著卸下裝備、進禁武地圖、
    /// 夢境劇情換武器／血統，本體都會當場收掉，不用等 HandleFiring。
    /// 每次呼叫都會先 <see cref="SyncPassiveWeapons"/>（三個值的比對，便宜）。
    /// </summary>
    public IReadOnlyList<WeaponData> PassiveWeapons
    {
        get
        {
            if (!CanRunPassive) return System.Array.Empty<WeaponData>();
            SyncPassiveWeapons();
            return _passives.Weapons;
        }
    }

    /// <summary>
    /// 被動武器清單的重算：背包裝備版本、血統 Id、當前武器參照三者任一變了就重收集。
    /// 刻意用「比對」而不是事件——來源的變動路徑太多（換裝備／改珠子／喝藥／夢境覆寫／讀檔／工坊每幀改值），
    /// 每幀比三個值反而最不會漏。
    /// </summary>
    // ── 狀態效果觸發器（readme/STATUS_EFFECT.md §4）──
    private StatusAttacker _statusAttacker;
    private int _saLoadout = int.MinValue, _saBloodline = int.MinValue;
    private WeaponData _saWeapon;
    private readonly Dictionary<int, int> _saLevels = new Dictionary<int, int>();

    /// <summary>
    /// 重算玩家的狀態效果觸發器：**全身等級相加**＝裝備內建效果＋珠子（<see cref="PlayerAbilities.Levels"/>）
    /// ＋目前武器配方的 <c>StatusLv</c>＋血統的 <c>Effects</c>。同 <see cref="SyncPassiveWeapons"/>，用比對而不是事件。
    /// DoT 算法（百分比／固定值）跟著目前武器的配方 <c>StatusDmgCalc</c>。
    /// </summary>
    private void SyncStatusAttacker()
    {
        if (_statusAttacker == null) return;
        int loadout = _abilities.BuiltVersion;
        int bloodline = Dipan.Gacha.BloodlineSystem.CurrentBloodlineId;
        var weapon = _weaponManager != null ? _weaponManager.GetCurrentWeapon() : null;
        if (loadout == _saLoadout && bloodline == _saBloodline && ReferenceEquals(weapon, _saWeapon)) return;
        var gems = Dipan.Inventory.ItemManager.Gems;
        if (gems == null || !gems.Loaded) return;   // 效果表還沒載入：下一幀再試
        _saLoadout = loadout; _saBloodline = bloodline; _saWeapon = weapon;

        _saLevels.Clear();
        foreach (var kv in _abilities.Levels)
        {
            var g = gems.Get(kv.Key);
            if (g != null && g.IsStatusEffect) AddSaLevel(kv.Key, kv.Value);
        }
        var recipe = weapon != null ? weapon.Recipe : null;
        // 召喚型武器：召喚物用自己的武器，配方上的狀態不給玩家（同 EquipAttributes 的規則）
        if (recipe != null && recipe.Mode != WeaponMode.Summon && !string.IsNullOrEmpty(recipe.StatusLv))
            foreach (var e in StatusSpec.ParseEffects(recipe.StatusLv, $"配方 {recipe.ID}「{recipe.Name}」的 StatusLv")) AddSaLevel(e.Id, e.Level);
        var bl = Dipan.Gacha.BloodlineTable.Get(bloodline);
        // 血統的 Effects 可以放狀態效果，也可以放被動武器效果（2026-12-03，後者由 PassiveWeaponSet 讀）；這裡只收狀態效果。
        if (bl != null && !string.IsNullOrEmpty(bl.Effects))
            foreach (var e in StatusSpec.ParseEffects(bl.Effects, $"血統 {bl.Id}「{bl.DisplayName}」的 Effects", statusOnly: false))
            {
                var g = gems.Get(e.Id);
                if (g == null) continue;
                if (g.IsStatusEffect) AddSaLevel(e.Id, e.Level);
                else if (!g.IsPassiveWeapon)
                    Debug.LogWarning($"[PlayerController] 血統 {bl.Id}「{bl.DisplayName}」的 Effects 寫了「{g.Name}」：血統自帶效果目前只支援狀態效果與被動武器效果，這一項不會有作用。");
            }

        _statusAttacker.SetEffects(_saLevels);
        _statusAttacker.DmgFlat = recipe != null && recipe.StatusDmgFlat;
    }

    private void AddSaLevel(int gemId, int lv)
    {
        _saLevels.TryGetValue(gemId, out int n);
        _saLevels[gemId] = n + lv;
    }

    /// <summary>狀態效果觸發器（作弊面板／除錯讀）。</summary>
    public StatusAttacker StatusTriggers => _statusAttacker;

    private void SyncPassiveWeapons()
    {
        if (_weaponManager == null) return;
        int bloodline = Dipan.Gacha.BloodlineSystem.CurrentBloodlineId;
        var current = _weaponManager.GetCurrentWeapon();
        if (_passives.NeedsRebuild(_inventory, bloodline, current))
            _passives.Rebuild(_inventory, bloodline, current, _weaponManager, _abilities);
    }

    // 被動武器（浮游）的本體與發射節奏（第一次有被動武器時才掛上，見 TickPassiveWeapons）
    private WeaponFamiliar _familiar;

    // 離散武器集氣：按住空白／左鍵，放開才施放。3 秒完成後傷害 ×3、視覺 ×2。
    private const float ChargeRequiredSeconds = 3f;
    private const float ChargeVfxHeightRatio = 1.15f;
    private const int ChargeBlueVfxId = 27;
    private const int ChargeReadyVfxId = 28;
    private bool _isCharging;
    private bool _chargeReady;
    private float _chargeElapsed;
    private WeaponData _chargingWeapon;
    private VfxInstance _chargeVfx;

    // 連鎖閃電：折線緩衝（避免每次發射配置）+ 閃光存活秒數
    private static readonly List<Vector2> _chainPathBuffer = new List<Vector2>(16);

    // 召喚型武器：玩家召喚出的分身追蹤（給同時上限 SummonMaxAlive 用）。與 boss 各持一份，共用 SummonSystem。
    private readonly List<GameObject> _summonAlive = new List<GameObject>();
    private const float ChainFlashDuration = 0.16f;

    // 落雷模式：AreaRadius 留空時的預設 AOE 半徑
    private const float SkyStrikeDefaultBlast = 1.2f;
    // 雷柱圖以中心為 pivot；落雷時依該 VFX 的實際 Sprite 高度×Scale 自動算半高，讓圖片底部精準對齊落點。
    // 無法讀到素材時才用此舊值後備。
    private const float SkyStrikeBoltFallbackYOffset = 1.8f;
    private static readonly HashSet<int> _emptyHitSet = new HashSet<int>(); // 追蹤吸附用的空排除集（FindNearestDamageable 只讀不寫）

    // 命中迸發子武器：生成點沿命中面法線往外推的最小距離（避免生在牆/家具表面內被自己的 CheckSpawnOverlap 瞬殺）
    private const float SubWeaponSpawnOffset = 0.35f;

    public bool isFacingRightByDefault = true;

    [Header("外型 (路線 B：程式逐格動畫，血統換外型)")]
    [Tooltip("對應 GameAssets/Main/Characters/SequenceImage/<Bloodline>/。Base = 預設初始外型；之後由血統/存檔系統呼叫 SetBloodline 切換")]
    public string Bloodline = "Base";
    [Tooltip("體型倍率（以人類 Base 為 1）。由血統表的 BodyScale 欄推進來。" +
             "只影響角色圖的大小、以及『依身體大小』的特效範圍（佛光光環、集氣光圈…）；" +
             "不動碰撞框、不動任何戰鬥數值（擊退距離有特別補償回去）。")]
    public float BodyScale = 1f;
    [Tooltip("idle/walk/dead 的逐格播放幀率（留空走預設 12）")]
    public float PlayerAnimFPS = 12f;
    [Tooltip("角色站立顯示高度（世界單位）。預設 1.95 ≈ 舊 500px 尺寸；系統依 idle 可見高度自動換算縮放，" +
             "換不同解析度的圖（如 256 序列圖）也維持同樣大小。<=0 用 1.95。想整體放大/縮小角色就調這個。")]
    public float CharacterWorldHeight = 1.95f;
    [Tooltip("來源序列圖角色面朝右 = true（AutoSprite 輸出）；面朝左 = false。決定移動/瞄準時的 flipX 對應。")]
    public bool SpriteSourceFacesRight = true;

    void Start()
    {
        transform.localScale = Vector3.one * PlayerScale;

        _animator = GetComponent<Animator>();
        _rb = GetComponent<Rigidbody2D>();
        _spriteRenderer = GetComponent<SpriteRenderer>();

        if (_spriteRenderer == null)
        {
            _spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        SetFacing(isFacingRightByDefault);   // 初始面向（依來源圖朝向換算 flipX）

        // 路線 B：程式逐格動畫（血統換外型）。停用 Unity Animator，改由 PlayerAnimator 驅動 sprite，
        // 避免兩套同時換圖打架（同怪物 route B 的做法）。idle/walk 循環、dead 一次性定格。
        if (_animator != null) _animator.enabled = false;
        _playerAnim = GetComponent<PlayerAnimator>();
        if (_playerAnim == null) _playerAnim = gameObject.AddComponent<PlayerAnimator>();
        _playerAnim.Setup(Bloodline, PlayerAnimFPS, MoveSpeed, ScaledCharacterHeight, BodyScale);

        // HP/MP 數值層：每次進遊戲都以 Inspector 值滿血滿魔初始化（HP/MP 刻意不存檔，方便測試）。見 readme/COMBAT.md §7。
        _stats = gameObject.GetComponent<CombatStats>();
        if (_stats == null) _stats = gameObject.AddComponent<CombatStats>();
        _stats.Init(PlayerMaxHealth, PlayerMaxMana, HealthRegenPerSec, ManaRegenPerSec);
        _stats.OnDeath += Die;

        // 狀態效果（buff／debuff／DoT）：見 readme/STATUS_EFFECT.md。玩家跨圖不重生，所以換圖時狀態自然保留。
        _status = GetComponent<StatusController>();
        if (_status == null) _status = gameObject.AddComponent<StatusController>();
        // 狀態效果觸發器（命中／發射／擊殺／受擊時給狀態）：內容由 SyncStatusAttacker 每幀比對後重算
        _statusAttacker = StatusAttacker.Ensure(gameObject);

        _hitReaction = gameObject.AddComponent<HitReactionHandler>();
        _hitReaction.Configure(_spriteRenderer, _rb,
            PlayerInvincibleTimeMs, PlayerKnockbackThreshold, PlayerKnockbackPercent);

        // 開啟血/魔 HUD（HUD 層、不暫停、不擋輸入）。UIManager 由 UIBootstrap 保證已存在。
        // 例外：開場山道劇情場景(初始森林13/14)不顯示血球 HUD，初始洞窟(11)起才由 MapManager 開起來。
        bool inIntroCutscene = MapManager.Instance != null
            && Dipan.Save.SaveConstants.IsIntroCutsceneMap(MapManager.Instance.CurrentMapId);
        if (Dipan.UI.UIManager.Instance != null && !inIntroCutscene)
            Dipan.UI.UIManager.Instance.Open<Dipan.UI.BottomHudPanel>();

        // 腳下影子（見 readme/SHADOW.md）
        if (GetComponent<BlobShadow>() == null) gameObject.AddComponent<BlobShadow>();

        // 依腳底 Y 動態排序，和地上物一起正確交錯遮蔽（見 MapDepthSort / YSortByFeet）。
        if (GetComponent<YSortByFeet>() == null) gameObject.AddComponent<YSortByFeet>();

        // 移動平滑化（沿牆滑動＋角落校正）與零摩擦材質的一次性準備。
        // 放在這裡是因為它要讀 transform.localScale（上面才剛設成 PlayerScale）與碰撞元件。
        SetupMoveProbe();

        // 走路動畫速度跟著實際移動速度（避免腳滑；見 readme/CHARACTER_SETUP.md）。
        // ReferenceSpeed = 正常移動速度(MoveSpeed) → 正常走就是 1×（動畫滿幀最順）；
        // 只有實際速度低於正常時（之後的減速 debuff／類比半推）動畫才按比例變慢。
        if (GetComponent<AnimatorSpeedByVelocity>() == null)
        {
            var asv = gameObject.AddComponent<AnimatorSpeedByVelocity>();
            asv.ReferenceSpeed = MoveSpeed;
        }

        _weaponManager = FindObjectOfType<WeaponManager>();
        if (_weaponManager == null)
        {
            Debug.LogError("WeaponManager not found in scene!");
        }

        // 能力容器：武器的實際性能 = 武器表基底 + 身上所有裝備/鑲嵌給的能力。
        // 掛成 WeaponManager 的解析器後，八種發射分支（含雷射與佛光）全都自動吃到，不必逐一改。
        // 只作用在「玩家目前的武器」這條路，怪物走 GetWeapon 拿原始資料、不受影響。
        // 見 readme/GEM_SOCKET.md。
        WeaponManager.AbilityResolver = _abilities.Resolve;

        // 背包橋接：裝備武器欄的武器 → 切到該武器。**武器來源只有這一條**（E 鍵循環切換已於 2026-07-27 移除）。
        _inventory = Dipan.Inventory.InventorySystem.Instance;
        _inventory.OnChanged += OnInventoryChanged;
        OnInventoryChanged();   // 初始同步（若一開始就有裝備）

        _groundEffectManager = FindObjectOfType<GroundEffectManager>();
        if (_groundEffectManager == null)
        {
            Debug.LogWarning("GroundEffectManager not found in scene; recipes with GroundEffectID will be ignored.");
        }

        _vfxManager = FindObjectOfType<VfxManager>();
        if (_vfxManager == null)
        {
            Debug.LogWarning("VfxManager not found in scene; weapons with FireEffectID / HitEffectID will be ignored.");
        }
    }

    // ── 左鍵開火閘門（2026-11-07）──
    // 作者實測：演出播頭上泡泡對話時（沒鎖操作）按右上角 Skip，玩家同時開火。原因是開火只看「左鍵按著沒」，
    // 從不管這一下是按在按鈕上。規則：**左鍵是在可點擊的介面元件上按下去、或按下時介面正擋著遊戲輸入**
    // ⇒ 這一次按住到放開都不算開火。空白鍵開火不受影響。
    bool _mouseFireSuppressed;
    bool _mouseFireHeld, _mouseFirePressed;   // 本幀「可以算開火」的左鍵狀態（UpdateMouseFireGate 算好，下面四處共用）
    static readonly List<RaycastResult> _uiHits = new List<RaycastResult>();

    void UpdateMouseFireGate()
    {
        if (Input.GetMouseButtonDown(0))
            _mouseFireSuppressed = Dipan.UI.UIManager.IsGameplayInputBlocked || PressedOnClickableUI();
        bool held = Input.GetMouseButton(0);
        if (!held) _mouseFireSuppressed = false;
        _mouseFireHeld = held && !_mouseFireSuppressed;
        _mouseFirePressed = Input.GetMouseButtonDown(0) && !_mouseFireSuppressed;
    }

    /// <summary>游標最上層的介面元件是不是「點得下去的東西」（按鈕、會接點擊的格子…）。純顯示的圖不算，免得 HUD 圖擋掉開火。</summary>
    static bool PressedOnClickableUI()
    {
        var es = EventSystem.current;
        if (es == null) return false;
        var ped = new PointerEventData(es) { position = Input.mousePosition };
        _uiHits.Clear();
        es.RaycastAll(ped, _uiHits);
        if (_uiHits.Count == 0) return false;
        var top = _uiHits[0].gameObject;   // RaycastAll 已依前後排好，只看最上面那個（被它蓋住的本來就點不到）
        return top != null
            && (top.GetComponentInParent<UnityEngine.UI.Selectable>() != null
                || ExecuteEvents.GetEventHandler<IPointerClickHandler>(top) != null
                || ExecuteEvents.GetEventHandler<IPointerDownHandler>(top) != null);
    }

    void Update()
    {
        // 左鍵開火閘門要每幀都更新（含下面「介面擋輸入」提早 return 的幀），按下那一刻的判斷才不會漏。
        UpdateMouseFireGate();
        _dormantAllowedThisFrame = false;

        // 死亡後鎖住一切操作（移動/攻擊/切武器）；死亡動畫已在 Die() 觸發、Death 狀態定住。
        if (_isDead) { _moveInput = Vector2.zero; return; }

        SyncStatusAttacker();   // 狀態效果觸發器：裝備／血統／武器任一變了才重算（三個值比對，便宜）

        // UI 輸入閘門：開啟背包等視窗時，停止移動/攻擊/切武器（最小侵入；旗標由 UIManager 統合）。
        if (Dipan.UI.UIManager.IsGameplayInputBlocked)
        {
            // 集氣狀態保留，但此分支不累加 _chargeElapsed：轉場 LoadingPanel（不暫停時間）與暫停 UI
            // 都只會凍結集氣，不會中斷，也不會趁 UI 開著偷偷完成。
            _moveInput = Vector2.zero;
            CancelWindup();   // 開介面＝這一發作廢（出手幀制）
            HandleVisuals();
            return;
        }

        // 被控制（狀態效果：暈眩／冰凍，第⑤階段，readme/STATUS_EFFECT.md §2.8）：鎖移動＋鎖攻擊（喝藥由 ItemUse 擋）。
        // 剛被控制的那一幀把進行中的東西全部收掉：集氣、連擊補射、雷射／佛光（不然放開才發現集氣滿了一口氣打出去）。
        // 冰凍：動畫定格；暈眩：站回 idle。發射冷卻照走（解除後不會多等一輪）。
        if (_status != null && _status.IsControlled)
        {
            _moveInput = Vector2.zero;
            if (!_wasControlled)
            {
                _wasControlled = true;
                if (_isCharging) CancelCharge();
                CancelBurst();
                ClearActiveBeams();
                ClearActiveAura();
                CancelWindup();
                _attackPoseHeld = false;
            }
            bool frozen = _status.IsFrozen;
            if (_playerAnim != null) _playerAnim.Paused = frozen;
            TickFireTimers();
            if (!frozen) HandleVisuals();
            return;
        }
        if (_wasControlled)
        {
            _wasControlled = false;
            if (_playerAnim != null) _playerAnim.Paused = false;
        }

        // 教學「鎖移動、只允許開火」：佛燈教學最後一步——玩家不能走（走不掉），但要能按住左鍵/空白鍵開佛光。
        // ⭐ `Bound`（骨牢束縛，2026-09-22）**刻意共用同一個分支**：兩者要的行為一模一樣
        //    （鎖移動、放行攻擊、開火時仍依滑鼠轉身）。共用就不會有「改了一邊忘了另一邊」的漂移。
        if (Dipan.UI.TutorialManager.FireOnly || Bound)
        {
            _moveInput = Vector2.zero;   // 鎖住移動
            // 開火時仍依滑鼠決定朝向（不影響點亮，只是好看）
            // 這裡的轉身條件也要帶 CanFire，與下方一般路徑（isAttacking）保持一致：
            // 不能開火時按攻擊鍵不該有任何反應，包含轉身。目前柴房教學此階段必定已裝備佛燈、
            // 且教學地圖沒設 NoWeapon，所以實務上恆為 true；寫上去是避免未來「禁武地圖 + FireOnly 教學」時行為不一致。
            if (_spriteRenderer != null && Camera.main != null && CanFire
                && (Input.GetKey(KeyCode.Space) || _mouseFireHeld))
            {
                float dx = Camera.main.ScreenToWorldPoint(Input.mousePosition).x - transform.position.x;
                if (dx < 0) SetFacing(false); else if (dx > 0) SetFacing(true);
            }
            TickFireTimers();
            HandleFiring();      // 允許攻擊/佛光（移動已鎖；E 鍵切武器已於 2026-07-27 移除）
            HandleVisuals();
            return;
        }

        // 教學「鎖移動、只允許喝藥」：藥水教學最後一步——玩家不能走，但要能按 1 喝藥。
        // PotionHotkeys 只查 IsGameplayInputBlocked（這步沒 SetExternalHold，故不被擋），照常運作。
        if (Dipan.UI.TutorialManager.DrinkOnly)
        {
            _moveInput = Vector2.zero;   // 鎖住移動（不開火）
            CancelWindup();
            HandleVisuals();
            return;
        }

        // 雙武器：Q 切換手上／待命那把。只在「一般操作」這條路收鍵——介面開著、被控制、教學鎖移動（FireOnly／DrinkOnly）、
        // 束縛中都走不到這裡，所以那些狀態下按 Q 沒反應（柴房教學靠武器欄判斷佛燈有沒有裝上，被切走會卡關）。
        // 打字中不收（PROBLEMS K4）。
        if (Input.GetKeyDown(SwapWeaponKey) && !Dipan.UI.UIManager.TextInputFocused && !Dipan.UI.TutorialManager.HardLock)
            TrySwapWeapon();

        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");
        _moveInput = new Vector2(h, v).normalized;

        if (_spriteRenderer != null)
        {
            // 不能開火時按攻擊鍵不該有任何反應——包含「轉身面向滑鼠」。
            // （否則空手／禁武地圖邊走邊按左鍵，人物朝向會跟移動方向不一致。）
            // （武器欄裝的是浮游等被動型武器時 CanFire 為 false ⇒ 按了也不轉身，否則邊走邊按左鍵，朝向會跟移動方向對不上。）
            bool isAttacking = CanFire && (Input.GetKey(KeyCode.Space) || _mouseFireHeld);
            if (isAttacking)
            {
                Vector3 mousePos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
                float mouseDiffX = mousePos.x - transform.position.x;

                if (mouseDiffX < 0) SetFacing(false);
                else if (mouseDiffX > 0) SetFacing(true);
            }
            else if (Mathf.Abs(h) > 0.01f)
            {
                if (h < 0) SetFacing(false);
                else if (h > 0) SetFacing(true);
            }
        }

        TickFireTimers();

        HandleFiring();

        TickOrbitalExpiry();

        _dormantAllowedThisFrame = true;
        HandleVisuals();
    }

    private void HandleVisuals()
    {
        if (_spriteRenderer == null) return;

        float currentSpeed = (_rb != null) ? _rb.velocity.magnitude : 0f;
        if (_playerAnim == null) return;

        // 作弊面板「動作」預覽中，玩家按 WASD 移動 → 自動結束預覽（攻擊的那一半在 TriggerAttackPose）。
        // 看的是 _moveInput（玩家輸入）而不是速度：被擊退／推開不算「玩家自己動了」。UI 開著、教學鎖移動時它已被清成零。
        if (_moveInput.sqrMagnitude > 0.01f) _playerAnim.EndPreview();

        // 攻擊動畫「只有真的攻擊出去」才擺：
        //  ‧ 離散武器：由 HandleFiring 在每次「實際發射成功」時呼叫 TriggerAttackPose()。
        //  ‧ 持續武器（雷射/佛光）：只在「開始放的那一下」（上升緣）擺**一次**；按住的期間不再重擺（後面一直擺很怪）。
        // 這個「持續 vs 離散」的差別天生來自武器的發射模式——持續武器會產生 _activeBeams/_activeAura、離散走 Shoot——
        // 所以不必寫死武器類型，也不必多一個欄位維護；之後任何新的持續型武器只要走同一套光束/佛光機制就自動生效。
        bool continuousFireActive = IsContinuousFireActive;
        if (continuousFireActive && !_continuousFireWasActive)
            TriggerAttackPose();   // 上升緣＝剛開始放 → 擺一次就好
        _continuousFireWasActive = continuousFireActive;

        // 開火以外的路徑也要能解除持有：這兩條進得來但**不會經過 HandleFiring**
        // （UI 開著、藥水教學），不清的話玩家開背包的瞬間攻擊姿勢會被永久定住。
        if (_attackPoseHeld && (Dipan.UI.UIManager.IsGameplayInputBlocked || !CanFire))
            _attackPoseHeld = false;

        // 路線 B：攻擊→attack；否則 移動→走路 / 靜止→發呆（死亡時 Update 已提前 return，不會蓋掉 Dead 狀態）。
        // 沒有 attack 圖的血統 Has(Attack)=false，SetState 會自動退回 Idle，等同維持舊行為。
        //
        // 【移動優先】2D 單張逐格圖沒辦法上下半身分離，移動與攻擊只能擇一顯示，而**走路贏**：
        // 一開始移動就立刻切回 walk，當次攻擊動作沒播完也直接砍掉（`CancelAttackPoseWhenMoving`，預設開）。
        // 不這樣的話「按住開火邊跑」會變成用施法姿勢滑過地板——那是這遊戲最常見的操作。
        // 停下來時若還按著開火：SetState 從**出手幀**接回攻擊動作（不重新舉手，作者 2026-12-07）。
        bool moving = currentSpeed > 0.1f;
        bool walkShown = CancelAttackPoseWhenMoving && moving;
        bool wantAttack = _playerAnim.Has(PlayerAnimator.State.Attack) && !walkShown
                          && (_windupActive                       // 舉手中
                              || _playerAnim.IsAttackPlaying     // 停在出手幀／收手還沒播完
                              || _attackPoseHeld);               // 按著開火（從走路停下來）

        // 按著＝停在出手幀；放開的那一刻就往後播到最後一張（收手）。每幀重設。
        _playerAnim.HoldAtRelease = _attackPoseHeld && !walkShown;

        if (wantAttack)
            _playerAnim.SetState(PlayerAnimator.State.Attack, currentSpeed);
        else
            _playerAnim.SetState(currentSpeed > 0.1f ? PlayerAnimator.State.Walk : PlayerAnimator.State.Idle, currentSpeed);

        TickDormant(!wantAttack && !moving);
    }

    /// <summary>
    /// 蟄伏計時（2026-12-16）：一般操作路徑下、畫面在播 idle、沒按開火、沒舉手／集氣 ⇒ 累積秒數，滿 <see cref="DormantIdleSeconds"/> 就預約
    /// （<see cref="PlayerAnimator.RequestDormant"/>，等 idle 回到第 1 張才開始）。解除不在這裡：玩家一走／一攻擊，
    /// SetState／BeginWindup／EnterRelease 會自己解除並噴爆開。過場與主角被藏起來時靜默解除、不計時。
    /// </summary>
    private void TickDormant(bool idleShown)
    {
        if (_playerAnim == null) return;
        if (Dipan.Cutscene.CutsceneDirector.IsPlaying || Dipan.Cutscene.PlayerVisibility.IsHidden)
        {
            _dormantIdleTimer = 0f;
            _playerAnim.CancelDormant(burst: false);
            return;
        }
        // 蟄伏中（含自動醒來的過場）不計時、歸零：醒來回到 idle 後才從頭數，站滿秒數再蟄伏一次（該隱化血每 5 秒一次）。
        if (_playerAnim.IsDormant) { _dormantIdleTimer = 0f; return; }
        bool counting = _dormantAllowedThisFrame && idleShown && DormantIdleSeconds > 0f && _playerAnim.HasDormant
                        && !_fireHeld && !_windupActive && !_isCharging
                        && !_playerAnim.IsWakeUpBusy && !PlayerAnimator.PreviewState.HasValue;
        if (!counting) { _dormantIdleTimer = 0f; return; }
        _dormantIdleTimer += Time.deltaTime;
        if (_dormantIdleTimer >= DormantIdleSeconds) _playerAnim.RequestDormant();
    }

    /// <summary>
    /// 擺出「出手」姿勢（真的發射成功、或持續型武器剛開始放時呼叫）：切到出手幀，按著就停在那、放開就收手。
    /// 已經停在出手幀就不動（按住連射）；收手途中又射 ⇒ 跳回出手幀。
    /// **畫面在播走路時不碰動畫**——否則每發都把走路打回第 0 張；停下來時 HandleVisuals 會從出手幀接上。
    /// </summary>
    private void TriggerAttackPose()
    {
        // 作弊面板「動作」預覽中，真的攻擊出去 → 自動結束預覽。
        if (_playerAnim != null) _playerAnim.EndPreview();
        _attackPoseHeld = _fireHeld;
        AttackPoseSerial++;   // 替身（BloodlineStand）看這個數字出拳；走路中也要加，所以放在 WalkShown 判斷之前
        if (_playerAnim == null || WalkShown()) return;
        if (!_playerAnim.IsAtRelease) _playerAnim.EnterRelease();
    }

    /// <summary>畫面現在播的是走路（不是攻擊動作）。與 HandleVisuals 同一個判斷。</summary>
    private bool WalkShown()
        => CancelAttackPoseWhenMoving && _rb != null && _rb.velocity.magnitude > 0.1f;

    /// <summary>
    /// 這一發要不要先舉手（出手幀制）。不用舉手的情況＝立刻發射：舉手時間 0、畫面在播走路、這個血統沒有 attack 圖、
    /// 出手幀＝第 1 張、手還舉著（停在出手幀／收手中 ⇒ 跳回出手幀）、正在演倒地／爬起。
    /// </summary>
    private bool NeedWindup()
    {
        if (AttackWindupSeconds <= 0.001f || _playerAnim == null) return false;
        if (WalkShown()) return false;
        if (!_playerAnim.Has(PlayerAnimator.State.Attack)) return false;
        if (_playerAnim.ReleaseFrame <= 0) return false;
        if (_playerAnim.IsHandUp) return false;
        if (_playerAnim.IsWakeUpBusy) return false;
        return true;
    }

    /// <summary>開始舉手；到出手幀時由 <see cref="TickWindup"/> 完成這一發。</summary>
    private void BeginWindup(WeaponData weapon, WindupKind kind, bool pressed)
    {
        _windupActive = true;
        _windupKind = kind;
        _windupWeapon = weapon;
        _windupPressed = pressed;
        _windupChargeRelease = false;
        _windupTotal = _windupLeft = Mathf.Max(0.001f, AttackWindupSeconds);
        _attackPoseHeld = _fireHeld;
        if (_playerAnim != null)
        {
            _playerAnim.EndPreview();
            _playerAnim.BeginWindup();   // 失敗（極少見）也照樣計時，只是看不到舉手
        }
    }

    /// <summary>
    /// 推進舉手；時間到、或畫面切成走路（舉手到一半開始走）⇒ 完成：離散武器在這一刻發射、集氣若已放開也在這一刻射出、
    /// 持續型只把手擺到出手幀（光束／佛光由同一幀 HandleFiring 後面的分支生出來）。
    /// 換了武器 ⇒ 作廢。
    /// </summary>
    private void TickWindup(WeaponData weapon, bool forcedWindow)
    {
        if (_windupWeapon != weapon) { CancelWindup(); return; }
        _windupLeft -= Time.deltaTime;
        if (_windupLeft > 0f && !WalkShown())
        {
            if (_playerAnim != null) _playerAnim.SetWindupProgress(1f - _windupLeft / _windupTotal);
            return;
        }

        var kind = _windupKind;
        bool pressed = _windupPressed;
        bool chargeRelease = _windupChargeRelease;
        _windupActive = false;
        _windupWeapon = null;
        _windupChargeRelease = false;

        switch (kind)
        {
            case WindupKind.Discrete:
                // 失敗（舉手期間魔力被扣光、召喚滿了…）也擺出手姿勢：按著的話下一幀照舊每幀重試（同改版前）。
                if (Shoot(pressed) && forcedWindow) _forceFireDidFire = true;
                TriggerAttackPose();
                break;
            case WindupKind.Continuous:
                TriggerAttackPose();
                break;
            case WindupKind.Charge:
                if (chargeRelease) ReleaseChargeShot();
                else TriggerAttackPose();
                break;
        }
    }

    /// <summary>這一發作廢（換武器、被控制、死亡、開介面、換地圖、不能開火）。沒在舉手就什麼都不做。</summary>
    private void CancelWindup()
    {
        if (!_windupActive) return;
        _windupActive = false;
        _windupWeapon = null;
        _windupChargeRelease = false;
        if (_playerAnim != null) _playerAnim.AbortWindup();
    }

    /// <summary>
    /// 舉手前先檢查這一發會不會失敗（魔力不足、召喚已滿、骨牢沒目標…），會失敗就不舉手——不然「手舉起來卻沒射」。
    /// 檢查項目與 <see cref="ShootCore"/> 各模式的失敗條件一一對應（提示也一樣只在剛按下時跳）。
    /// 舉手的 0.1 秒內情況變了（目標死了）由 ShootCore 自己再擋一次。
    /// </summary>
    private bool PreflightShot(WeaponData weapon, bool pressed)
    {
        if (weapon == null || weapon.Recipe == null) return false;
        if (_stats != null && weapon.ManaCost > 0f && _stats.Mana < weapon.ManaCost) return false;
        switch (weapon.Recipe.Mode)
        {
            case WeaponMode.Summon:
                if (!SummonSystem.HasRoom(weapon.Recipe, _summonAlive))
                {
                    if (pressed) ShowSkillAlert("召喚數已達上限");
                    return false;
                }
                return true;
            case WeaponMode.Cage:
                if (MonsterCage.ActiveCount >= weapon.Recipe.CageMaxTargets)
                {
                    if (pressed) ShowSkillAlert("骨牢數已達上限");
                    return false;
                }
                if (PickCageVictim(weapon.Recipe.CageRadius) == null)
                {
                    if (pressed) ShowSkillAlert("畫面上沒有可以困住的目標");
                    return false;
                }
                return true;
            case WeaponMode.Sweep:
                return true;
            case WeaponMode.Spirit:
                return weapon.SpiritFxID > 0 && SpiritFxDatabase.Get(weapon.SpiritFxID) != null;
            case WeaponMode.RainCloud:
                return _vfxManager != null && Dipan.Vfx.RainCloudDatabase.Get(weapon.Recipe.RainStyleID) != null;
            case WeaponMode.Overhead:
            {
                float range = weapon.Recipe.Data != null ? weapon.Recipe.Data.BeamRange : RecipeEntry.OverheadDefaultRange;
                OverheadDrop.CollectEnemiesOfPlayer(BodyCenterWorldPos, range, _overheadTargets);
                if (_overheadTargets.Count == 0)
                {
                    if (pressed) ShowSkillAlert("範圍內沒有目標");
                    return false;
                }
                return true;
            }
            default:
                return weapon.BulletPrefab != null;
        }
    }

    // 依「來源圖朝向」把欲面對方向換成 flipX：
    //   來源朝右(SpriteSourceFacesRight=true)：面右=不翻(flipX=false)、面左=翻(true)。
    //   來源朝左：相反。所以換了朝向不同的素材，只要改 SpriteSourceFacesRight 一個旗標。
    private void SetFacing(bool faceRight)
    {
        if (_spriteRenderer != null)
            _spriteRenderer.flipX = (faceRight != SpriteSourceFacesRight);
    }

    private void OnDestroy()
    {
        CancelBurst();
        ClearActiveOrbitalBullets();
        ClearActiveBeams();
        ClearActiveAura();
        CancelCharge();
        if (_inventory != null) _inventory.OnChanged -= OnInventoryChanged;
        if (_stats != null) _stats.OnDeath -= Die;
        // 解析器是 static，玩家消失就要拆掉，否則下一次 Play（關掉 Domain Reload 時）會殘留指向死掉的物件。
        WeaponManager.AbilityResolver = null;
    }

    // 背包武器欄變動時呼叫：裝備哪把武器就切到哪把（用該物品的 WeaponID 對應 WeaponTable）。
    // **卸下（武器欄清空）＝ 切成「沒有武器」**（WeaponID 0）——沒裝備武器就不該能攻擊。
    // 這是玩家武器的唯一來源；Start 訂閱後會立刻呼叫一次做初始同步，讀檔還原也會經 RestoreState 的 Raise() 走到這裡。
    private void OnInventoryChanged()
    {
        if (_weaponManager == null || _inventory == null) return;
        int itemId = _inventory.GetEquipped(Dipan.Inventory.EquipSlot.Weapon);

        // 「武器欄沒變」不代表能力沒變——玩家可能只是換了鑲嵌的珠子（物品 ID 完全一樣）。
        // 所以除了比武器 ID，還要比背包的裝備版本號（裝備欄變動或鑲嵌被改動時會 +1）。
        bool weaponChanged = itemId != _lastEquippedWeaponItemId;
        bool loadoutChanged = _inventory.LoadoutVersion != _abilities.BuiltVersion;
        if (!weaponChanged && !loadoutChanged) return;

        _lastEquippedWeaponItemId = itemId;

        // 雙武器：手上換成另一組了（Q 鍵或背包頁籤）。兩把的冷卻各自獨立 ⇒ 把兩個計時器跟著武器一起互換；
        // 進行中的連擊與集氣屬於原本那把，作廢（否則集氣進度會被新武器接手）。
        // ⚠ 放在 weaponChanged 判斷之外：兩把是**同一種**武器時物品 ID 沒變，但確實換了一把（珠子不同、冷卻也不同）。
        int weaponSet = _inventory.ActiveWeaponSet;
        bool setChanged = _lastWeaponSet >= 0 && weaponSet != _lastWeaponSet;
        _lastWeaponSet = weaponSet;
        if (setChanged)
        {
            float t = _fireTimer; _fireTimer = _standbyFireTimer; _standbyFireTimer = t;
            CancelBurst();
            CancelWindup();
            if (_isCharging) CancelCharge();
        }

        // 先把身上所有裝備與珠子累加成一份能力表，WeaponManager 解析武器時才吃得到。
        if (loadoutChanged) _abilities.Rebuild(_inventory);

        if (weaponChanged)
        {
            var data = itemId > 0 ? _inventory.GetData(itemId) : null;
            int weaponId = (data != null && data.WeaponID > 0) ? data.WeaponID : 0;   // 0 = 沒有武器
            // 被動武器不能當一般武器裝在武器欄（作者 2026-10-01 拍板）：道具列的 WeaponID 指到被動型模式（浮游）
            // 是表填錯——應該 EquipSlot 填護身符／戒指、WeaponID 留空、用 PassiveWeaponIds 掛載。這裡當成空手並提醒。
            if (weaponId > 0)
            {
                var wd = _weaponManager.GetWeapon(weaponId);
                if (wd != null && wd.Recipe != null && WeaponModeSpec.IsPassive(wd.Recipe.Mode))
                {
                    Debug.LogWarning($"[PlayerController] 道具 {itemId}「{data.Name}」的 WeaponID {weaponId} 是被動型武器（{WeaponModeSpec.ModeLabel(wd.Recipe.Mode)}），" +
                                     "被動武器不能裝在武器欄。請把它的 ItemTable 列改成 EquipSlot=Amulet/Ring、WeaponID 留空、PassiveWeaponIds 填這個 ID（見 readme/PASSIVE_WEAPON.md）。暫時視為空手。");
                    weaponId = 0;
                }
            }
            _weaponManager.SwitchWeapon(weaponId);
            CancelBurst();   // 換武器時還沒射完的連擊作廢（別用舊武器補射）
            CancelWindup();  // 舉手中的那一發也作廢

            // 卸下當下若正放著持續型武器或集氣中，立刻收乾淨（不等下一幀 HandleFiring 的 guard）。
            if (weaponId == 0)
            {
                ClearActiveBeams();
                ClearActiveAura();
                if (_isCharging) CancelCharge();
            }
        }
        else
        {
            // 只有鑲嵌變了：重新解析一次目前武器。
            _weaponManager.RefreshLoadout();
            // 光束的參數（穿透/反彈/射程…）是啟動時一次性寫進去的，之後不會重讀 →
            // 正放著雷射/佛光時要先收掉，下一幀按著不放會用新參數重建。
            ClearActiveBeams();
            ClearActiveAura();
        }

        // 武器離開兩個武器組（卸下、換成別把）⇒ 它放出去的環繞彈跟著收掉。只是「切到另一把」不會收。
        PruneOrbitalGroups();
    }

    /// <summary>手上那把與待命那把的冷卻一起倒數（各自獨立，待命時也在走）。</summary>
    private void TickFireTimers()
    {
        float dt = Time.deltaTime;
        if (_fireTimer > 0) _fireTimer -= dt;
        if (_standbyFireTimer > 0) _standbyFireTimer -= dt;
    }

    /// <summary>
    /// **切換武器**（Q 鍵）：手上那把 ↔ 待命那把。實際互換在 <c>InventorySystem.SwapWeapon</c>，
    /// 它會發背包事件 ⇒ <see cref="OnInventoryChanged"/> 接手換武器、換冷卻、收連擊與集氣。
    /// <para>已放出去的東西（環繞彈、子彈、地面特效、召喚物）**不收**——它們記著發射當下那把武器，照舊運作。
    /// 雷射／佛光是「按住才有」，換了武器自然收掉（<see cref="HandleFiring"/> 發現武器不同就清）。</para>
    /// <para>不切的情況：待命是空的（戰鬥中按錯變空手太傷；要切到空的那組請用背包頁籤）、
    /// 工坊模擬或劇情武器覆寫中（當前武器根本不看武器欄，切了畫面上沒變化、玩家會以為壞掉）。</para>
    /// </summary>
    public bool TrySwapWeapon()
    {
        if (_inventory == null || _weaponManager == null || _isDead) return false;
        if (Time.unscaledTime < _nextSwapTime) return false;
        if (_weaponManager.SimulationOverride != null || _weaponManager.ScriptedOverrideId > 0) return false;
        if (_inventory.GetStandbyWeapon() <= 0) return false;
        _nextSwapTime = Time.unscaledTime + SwapWeaponInterval;
        _inventory.SwapWeapon();
        return true;
    }

    /// <summary>
    /// 設定／清除**劇情武器**（0 ＝ 清除，回到背包武器欄那把）。目前的使用者是新手夢境教學：
    /// 進夢依血統裝上 <c>BloodlineDef.DreamWeaponId</c>、醒來清掉（見 <c>DreamTutorialFlow</c>）。
    /// <para>不碰背包、不進存檔（實作在 <see cref="WeaponManager.SetScriptedOverride"/>）。
    /// 這裡多做的是「換武器時的收尾」——與背包換武器同一套：還沒射完的連擊作廢、
    /// 正開著的雷射／佛光／集氣收乾淨，不然舊武器的光束會留在畫面上。</para>
    /// </summary>
    public void SetScriptedWeapon(int weaponId)
    {
        if (_weaponManager == null) _weaponManager = FindObjectOfType<WeaponManager>();
        if (_weaponManager == null)
        {
            Debug.LogWarning("[PlayerController] 場景找不到 WeaponManager，劇情武器沒有套上。");
            return;
        }
        if (_weaponManager.ScriptedOverrideId == Mathf.Max(0, weaponId)) return;
        _weaponManager.SetScriptedOverride(weaponId);
        CancelBurst();
        CancelWindup();
        ClearActiveOrbitalBullets();
        ClearActiveBeams();
        ClearActiveAura();
        if (_isCharging) CancelCharge();
    }

    /// <summary>換地圖時清掉屬於舊地圖的持續武器。集氣狀態刻意保留；MapManager 會清掉舊 VFX，進新圖後若按鍵仍按住會自動重建。</summary>
    public void ClearPersistentWeaponsForMapChange()
    {
        CancelBurst();
        CancelWindup();
        ClearActiveOrbitalBullets();
        ClearActiveBeams();
        ClearActiveAura();
    }

    // ── 「教學補一發」：見 RequestFireOnce ──
    float _forceFireUntil;        // 窗口結束時刻（unscaled；0＝目前沒有）
    bool _forceFirePressedUsed;   // 「按下」的上升緣只給窗口第一幀（不然集氣武器會被重複啟動）
    bool _forceFireDidFire;       // 這個窗口內真的射出去了嗎（給下面的診斷用）
    bool _forceFireWarned;        // 診斷訊息一個窗口只印一次

    /// <summary>
    /// 請求「補一發」：接下來 <paramref name="window"/> 秒內，開火判定一律當成玩家按著開火鍵。
    ///
    /// <para>用途是**暫停型教學**（「按下左鍵發射武器」那種，見 <c>PlayerHintPanel</c> 的暫停模式）：
    /// 教學解除暫停的那一刻玩家往往已經放開左鍵了，而開火判定讀的是 <c>Input.GetMouseButton</c>
    /// ＝「當下按著沒」而不是「剛剛按過」，於是教學過了卻一發都沒射出去。</para>
    ///
    /// <para>⚠ **是一段窗口、不是一幀**（2026-09-22 修）。一幀不夠的兩個理由：
    /// ① **雷射／佛光這種持續型武器不走 <c>Shoot</c>**（走 <c>UpdateLaser</c>／<c>UpdateAura</c> 的持續路徑），
    ///    只給一幀等於開一瞬間又關掉，畫面上根本看不出來有發射；
    /// ② 呼叫端與本 <c>Update</c> 的執行順序不保證誰先誰後，中間還可能卡到載入／面板。</para>
    ///
    /// <para>⚠ 也不能做成「一個永久旗標等著被消費」：若這期間玩家開了背包、被別的面板擋住，
    /// 旗標會一直留著，等他關掉面板才莫名其妙射出一發。所以是**窗口**，過期作廢。</para>
    /// </summary>
    public void RequestFireOnce(float window = 0.35f)
    {
        _forceFireUntil = Time.unscaledTime + Mathf.Max(0.05f, window);
        _forceFirePressedUsed = false;
        _forceFireDidFire = false;
        _forceFireWarned = false;

        // 一則就好：這段路徑失敗時症狀是「什麼都沒發生」，沒有這行就只能用猜的。
        var w = (_weaponManager != null) ? _weaponManager.GetCurrentWeapon() : null;
        string mode = (w != null && w.Recipe != null) ? w.Recipe.Mode.ToString() : "—";
        Debug.Log($"[PlayerController] 教學補一發：武器={(w != null ? w.Name : "（沒有裝備）")}、模式={mode}、" +
                  $"可開火={CanFire}、冷卻剩={_fireTimer:0.00}s、窗口={window:0.00}s。");
    }

    /// <summary>
    /// 補一發時「射不出來」的診斷。**這種失敗以前完全沒有訊息**——教學照樣往下跑、
    /// 玩家只看到暫停解除卻什麼都沒發生，從 Console 也查不到原因。
    /// </summary>
    void ReportForceFireBlocked(WeaponData weapon)
    {
        if (_forceFireWarned) return;
        if (weapon == null || weapon.Recipe == null)
        {
            _forceFireWarned = true;
            Debug.LogWarning("[PlayerController] 教學要求發射武器，但**現在沒有裝備武器**（或那件武器在 RecipeTable 查不到配方）⇒ 不會有任何東西射出去。");
            return;
        }
        if (MapManager.Instance != null && MapManager.Instance.WeaponDisabled)
        {
            _forceFireWarned = true;
            Debug.LogWarning("[PlayerController] 教學要求發射武器，但**這張地圖設了禁用武器**（MapsTable 的 NoWeapon 欄）⇒ 不會有任何東西射出去。");
        }
    }

    // ── 發射總入口：雷射走持續光束路徑，其餘走離散發射 ──
    private void HandleFiring()
    {
        // 被動武器（浮游）：裝備著就自動打，不看按鍵、不看主武器。放在所有 guard 之前——
        // 空手只戴護身符也要射；禁武地圖／死亡由 PassiveWeapons 自己回空清單擋掉。
        TickPassiveWeapons();

        WeaponData weapon = (_weaponManager != null) ? _weaponManager.GetCurrentWeapon() : null;

        // ── 教學「補一發」窗口：這段期間當成玩家按著開火鍵（理由見 RequestFireOnce）──
        bool forced = _forceFireUntil > 0f && Time.unscaledTime <= _forceFireUntil;
        bool forcedPressed = false;
        if (forced)
        {
            forcedPressed = !_forceFirePressedUsed;   // 「按下」只算一次，否則集氣武器會被重複啟動
            _forceFirePressedUsed = true;
            if (!CanFire) ReportForceFireBlocked(weapon);
        }
        else if (_forceFireUntil > 0f)
        {
            // 窗口剛結束：什麼都沒射出去的話講清楚，不要靜默失敗。
            // ⚠ 集氣武器例外：它是「放開才射」，窗口結束那一刻正是放開的瞬間，晚一點才會射出來。
            if (!_forceFireDidFire && !_forceFireWarned && !_isCharging && !_windupActive && CanFire)
                Debug.LogWarning("[PlayerController] 教學要求發射武器，整段窗口都沒射出去——" +
                                 "常見原因是技能還在冷卻中、或魔力不足（兩者都不會有錯誤訊息）。");
            _forceFireUntil = 0f;
        }

        bool firing = forced || Input.GetKey(KeyCode.Space) || _mouseFireHeld;
        bool firePressed = forcedPressed || Input.GetKeyDown(KeyCode.Space) || _mouseFirePressed;

        // 放開開火 → 解除攻擊姿勢的「持有」。⚠ 這只是解除持有，**動畫不會被切斷**：
        // HandleVisuals 還會看 IsAttackPlaying，所以點一下也一定看得到完整的攻擊動作。
        // 刻意放在 CanFire 那道 guard **之前**，換武器/進禁武地圖時也要能解開。
        _fireHeld = firing;
        if (!firing) _attackPoseHeld = false;

        // ── 不能開火（沒裝備武器 / 這張地圖禁用武器）：完全不動作 ──
        // 這道 guard 刻意放在所有分支之前，一處就擋掉雷射／佛光／集氣／離散全部發射路徑：
        // 不發射、不扣魔（耗魔都在 Shoot/UpdateLaser/UpdateAura 內）、也不擺攻擊動作
        // （離散靠下面的 TriggerAttackPose、持續型靠 HandleVisuals 的 _activeBeams/_activeAura，兩者這裡都走不到／已清空）。
        if (!CanFire)
        {
            if (_activeBeams.Count > 0) ClearActiveBeams();
            if (_activeAura != null) ClearActiveAura();
            if (_isCharging) CancelCharge();
            CancelBurst();
            CancelWindup();
            // 刻意「不」跳提示：需求是沒武器時完全沒反應；而且開場劇情到柴房撿佛燈前玩家本來就空手，
            // 提示會一路蹦在那段刻意乾淨的演出畫面上（初始森林 13/14 連血球 HUD 都關掉了）。
            return;
        }

        bool isLaser = weapon.Recipe != null && weapon.Recipe.Mode == WeaponMode.Laser;
        bool isAura = weapon.Recipe != null && weapon.Recipe.Mode == WeaponMode.Aura;

        // 切到非雷射武器、或換了不同雷射武器 → 先清掉舊光束
        if (_activeBeams.Count > 0 && (!isLaser || weapon != _activeBeamWeapon))
            ClearActiveBeams();
        // 切到非佛光武器、或換了不同佛光武器 → 先清掉舊佛光
        if (_activeAura != null && (!isAura || weapon != _activeAuraWeapon))
            ClearActiveAura();

        // ── 舉手（出手幀制）：時間到／開始走路 ⇒ 完成這一發 ──
        if (_windupActive) TickWindup(weapon, forced);

        if (isLaser || isAura)
        {
            // 持續型：沒在放的時候按著 ⇒ 先舉手，到出手幀才生光束／佛光；之後按著不放照舊每幀維持（不再舉手）。
            // 舉手途中放開 ⇒ 作廢（持續型沒有「這一發」可以補射）。
            bool active = isLaser ? _activeBeams.Count > 0 : _activeAura != null;
            bool open = active;
            if (!active)
            {
                if (!firing) { if (_windupActive) CancelWindup(); }
                else if (_windupActive) open = false;
                else if (NeedWindup() && (_stats == null || weapon.ManaCost <= 0f || _stats.Mana >= weapon.ManaCost))
                { BeginWindup(weapon, WindupKind.Continuous, firePressed); open = false; }
                else open = true;
            }
            if (isLaser) UpdateLaser(weapon, firing && open);
            else UpdateAura(weapon, firing && open);
            if (forced && IsContinuousFireActive) _forceFireDidFire = true;   // 持續型不走 Shoot，另外認定
            return;
        }

        // ── 連擊進行中：不看按鍵、不看冷卻，時間到就補下一發（不扣魔）；召喚滿了就中止這串 ──
        if (_burstRemaining > 0)
        {
            _burstTimer -= Time.deltaTime;
            if (_burstTimer <= 0f)
            {
                if (_burstWeapon != null && _burstWeapon.Recipe != null && Shoot(false, _burstWeapon, burstShot: true))
                    TriggerAttackPose();
                else
                    CancelBurst();
            }
            return;
        }

        if (weapon.Recipe != null && weapon.Recipe.ChargeMode)
        {
            UpdateChargeFiring(weapon, firing, firePressed);
            return;
        }

        if (_isCharging) CancelCharge();

        // 舉手中：等到出手幀才發射（TickWindup）；途中放開也照樣射。
        if (_windupActive) return;

        // 離散武器：冷卻好才發射。冷卻中若「按下」攻擊 → 跳提示、不舉手、不扣魔（所有離散武器統一走這裡）。
        // 要舉手 ⇒ 先檢查這一發會不會失敗（會失敗就不舉手），到出手幀才發射；不用舉手（走路中／出手幀＝1／手還舉著）⇒ 立刻發射。
        if (firing && _fireTimer <= 0)
        {
            if (NeedWindup())
            {
                if (PreflightShot(weapon, firePressed)) BeginWindup(weapon, WindupKind.Discrete, firePressed);
            }
            else if (Shoot(firePressed))
            {
                TriggerAttackPose();   // 真的發射出去才擺攻擊動作
                if (forced) _forceFireDidFire = true;
            }
        }
        else if (_fireTimer > 0f && firePressed)
            ShowSkillAlert("技能正在冷卻中");
    }

    private void UpdateChargeFiring(WeaponData weapon, bool firing, bool firePressed)
    {
        if (_isCharging && weapon != _chargingWeapon)
            CancelCharge();

        if (!_isCharging)
        {
            if (!firePressed) return;
            if (_fireTimer > 0f)
            {
                ShowSkillAlert("技能正在冷卻中");
                return;
            }
            _isCharging = true;
            _chargeReady = false;
            _chargeElapsed = 0f;
            _chargingWeapon = weapon;
            SpawnChargeVfx(ChargeBlueVfxId);
            // 出手幀制：按下就舉手到出手幀、集氣期間停在出手幀；放開才射出並收手。
            if (NeedWindup()) BeginWindup(weapon, WindupKind.Charge, true);
            else TriggerAttackPose();
            return;
        }

        if (firing)
        {
            // 只在正常遊戲 Update 路徑累加；Time.timeScale=0 時 deltaTime=0，Loading/UI blocked 時根本不會走到這裡。
            _chargeElapsed += Time.deltaTime;
            if (!_chargeReady && _chargeElapsed >= GetChargeRequiredSeconds(weapon))
            {
                _chargeReady = true;
                SpawnChargeVfx(ChargeReadyVfxId);
            }
            // 換圖會統一 DestroyAllOfType<VfxInstance>；保留的集氣狀態在新圖第一幀依完成狀態補回正確光圈。
            if (_chargeVfx == null)
                SpawnChargeVfx(_chargeReady ? ChargeReadyVfxId : ChargeBlueVfxId);
            if (_chargeVfx != null)
                _chargeVfx.transform.position = BodyCenterWorldPos;
            return;
        }

        // 放開：舉手還沒舉完 ⇒ 等舉完那一刻再射（TickWindup）；否則現在射。
        if (_windupActive && _windupKind == WindupKind.Charge) { _windupChargeRelease = true; return; }
        ReleaseChargeShot();
    }

    /// <summary>集氣放開的那一發（已集滿 ⇒ ×3 快照）。</summary>
    private void ReleaseChargeShot()
    {
        if (!_isCharging) return;
        bool charged = _chargeReady;
        WeaponData releasedWeapon = _chargingWeapon;
        CancelCharge();
        if (releasedWeapon != null && Shoot(true, charged ? CreateChargedWeaponSnapshot(releasedWeapon) : releasedWeapon))
            TriggerAttackPose();
    }

    private void SpawnChargeVfx(int vfxId)
    {
        if (_chargeVfx != null) Destroy(_chargeVfx.gameObject);
        if (_vfxManager == null) { _chargeVfx = null; return; }

        float characterHeight = _spriteRenderer != null ? _spriteRenderer.bounds.size.y : CharacterWorldHeight;
        if (characterHeight <= 0.01f) characterHeight = CharacterWorldHeight > 0f ? CharacterWorldHeight : 1.95f;
        // 對齊可見身體中心而不是 transform（那是畫布中心）：體型放大後身體整個往上長，
        // 釘在 transform 的話光圈會沉到小腿附近。BodyScale=1 時兩者只差 1~2 公分，等於沒變。
        _chargeVfx = _vfxManager.SpawnLoopSizedToHeight(vfxId, BodyCenterWorldPos,
            characterHeight * ChargeVfxHeightRatio, -1f);
    }

    // ── 喝藥特效（一次性、跟角色可見大小同步；不管喝哪種藥都播）。由 HUD 藥水格使用藥劑時呼叫，見 readme/BOTTOM_HUD.md ──
    private const int DrinkPotionVfxId = 29;                 // VfxTable「使用藥劑」
    private const float DrinkPotionVfxHeightRatio = 1.0f;    // 相對玩家可見高度（1 = 與玩家等高）
    private const float DrinkPotionVfxLifeSeconds = 1.6f;    // 播一輪就結束（≈ 24 幀 / 15fps）
    public void PlayDrinkPotionVfx()
    {
        if (_vfxManager == null) return;
        float characterHeight = _spriteRenderer != null ? _spriteRenderer.bounds.size.y : CharacterWorldHeight;
        if (characterHeight <= 0.01f) characterHeight = CharacterWorldHeight > 0f ? CharacterWorldHeight : 1.95f;
        var vfx = _vfxManager.SpawnLoopSizedToHeight(DrinkPotionVfxId, BodyCenterWorldPos,
            characterHeight * DrinkPotionVfxHeightRatio, DrinkPotionVfxLifeSeconds);
        if (vfx != null)
        {
            // ⚠ 一定要 unscaled：喝藥現在也可以「在背包裡對藥水按右鍵」觸發，而背包 PausesGame=true
            //    → timeScale=0。吃 Time.deltaTime 的話動畫與壽命都不會前進，連按五下就是五個定格在
            //    第 0 幀、永遠不消失的特效疊在玩家身上，關掉背包才一起播完（同 PROBLEMS D15 那一家）。
            vfx.Unscaled = true;
            vfx.transform.SetParent(transform, true);   // 跟著玩家移動
        }
    }

    private static float GetChargeRequiredSeconds(WeaponData weapon)
    {
        float reduction = weapon != null && weapon.Recipe != null
            ? weapon.Recipe.ChargeTimeReduction
            : 0f;
        return ChargeRequiredSeconds * Mathf.Max(0.01f, 1f - reduction / 100f);
    }

    private void CancelCharge()
    {
        if (_windupActive && _windupKind == WindupKind.Charge) CancelWindup();   // 集氣作廢 ⇒ 舉手中的那一下也作廢
        if (_chargeVfx != null) Destroy(_chargeVfx.gameObject);
        _chargeVfx = null;
        _isCharging = false;
        _chargeReady = false;
        _chargeElapsed = 0f;
        _chargingWeapon = null;
    }

    private static WeaponData CreateChargedWeaponSnapshot(WeaponData source)
    {
        return new WeaponData
        {
            ID = source.ID, Name = source.Name, Damage = source.Damage * 3f, ManaCost = source.ManaCost,
            RecipeID = source.RecipeID, WeaponSpritePath = source.WeaponSpritePath,
            SpriteAngleOffset = source.SpriteAngleOffset, FlipYWhenLeft = source.FlipYWhenLeft, HitEffectAlignBullet = source.HitEffectAlignBullet, HitEffectEnemyOnly = source.HitEffectEnemyOnly, SlashStyle = source.SlashStyle, WeaponAniPath = source.WeaponAniPath,
            WeaponAniNumber = source.WeaponAniNumber, AnimFPS = source.AnimFPS,
            BulletScale = source.BulletScale * 2f, CastVisualScale = 2f,
            BeamFxID = source.BeamFxID, BeamWidth = source.BeamWidth * 2f,
            FireEffectID = source.FireEffectID, HitEffectID = source.HitEffectID, HitBurstID = source.HitBurstID,
            TrailEffectID = source.TrailEffectID, TrailSpikeID = source.TrailSpikeID, FlameStyleID = source.FlameStyleID, SpiritFxID = source.SpiritFxID, SummonEffectID = source.SummonEffectID,
            FamiliarVfxId = source.FamiliarVfxId, FamiliarSize = source.FamiliarSize, FamiliarSpin = source.FamiliarSpin,
            DropperStyle = source.DropperStyle, DropperVfxId = source.DropperVfxId, DropperSize = source.DropperSize,
            ChainBladeStyle = source.ChainBladeStyle, LaserStyle = source.LaserStyle,
            BlastEffectID = source.BlastEffectID, BulletStyle = source.BulletStyle, TrailBurstID = source.TrailBurstID,
            Recipe = source.Recipe, BulletPrefab = source.BulletPrefab, WeaponSprite = source.WeaponSprite,
            WeaponSprites = source.WeaponSprites
        };
    }

    // ── 佛光：按住攻擊時，在玩家身上維持一個「跟著玩家移動」的 GroundEffect 圓形 AOE ──
    // 圓的半徑/節拍/外觀走配方 GroundEffectID 指向的 GroundEffectTable；傷害走武器表 Damage。
    // 放開攻擊鍵 / 切武器時銷毀整個佛光（仿雷射的群組生命週期）。不發射任何子彈、不碰彈道系統。
    private void UpdateAura(WeaponData weapon, bool firing)
    {
        if (!firing)
        {
            if (_activeAura != null) ClearActiveAura();
            return;
        }

        if (_groundEffectManager == null)
        {
            Debug.LogWarning("GroundEffectManager 不存在，佛光武器無法生效。");
            return;
        }

        if (_activeAura == null)
        {
            int auraId = (weapon.Recipe != null) ? weapon.Recipe.GroundEffectID : 0;
            if (auraId <= 0)
            {
                Debug.LogWarning($"佛光武器 '{weapon.Name}' 的配方沒有設定 GroundEffectID（要指向 GroundEffectTable 的佛光圓）。");
                return;
            }
            // 魔力：啟動佛光先扣一次；不夠就不生成
            if (!DrainContinuousMana(weapon, true)) return;
            // 傷害走武器表 Damage（餵進 GroundEffectInstance 的 damageOverride）。佛光圓用 Duration=-1（永久，由本控制器管理生死）。
            // 半徑乘上體型倍率：佛光是「籠罩己身」的光環，身體變大 1.5 倍而圈不變的話，
            // 光暈會比身體還窄、縮在肚子上（血統二階實測就是這個症狀）。
            // 用 radiusScale 而不是 visualScale——後者只放大視覺、傷害仍是原半徑，畫面會騙人。
            _activeAura = _groundEffectManager.Spawn(auraId, BodyCenterWorldPos, weapon.Damage,
                                                     1f, BodyScale * weapon.BulletScale);   // 須彌珠：光圈半徑與圖一起放大
            // 疾發珠（攻速）：佛光的節拍寫在地面特效表，倍率由能力容器算好放在配方拷貝上
            if (_activeAura != null && weapon.Recipe != null) _activeAura.IntervalScale = weapon.Recipe.AuraIntervalScale;
            _activeAuraWeapon = weapon;
            // 發射特效（可選）：佛光在按下瞬間播一次（持續存在期間不每幀重播）
            TrySpawnFireEffect(weapon, AimDirectionToMouse());
        }
        else if (!DrainContinuousMana(weapon, false))
        {
            // 魔力耗盡：銷毀佛光
            ClearActiveAura();
            return;
        }

        // 每幀把佛光移到玩家身上：GroundEffectInstance 的 tile／單圖是子物件、傷害每拍即時讀 transform.position，
        // 所以只要移動 transform，「視覺圈」與「傷害圈」就會一起跟著玩家（GroundEffect 本身零改動）。
        // 對齊「可見身體中心」而不是 transform：transform 是畫布中心，體型放大後（腳底錨點）
        // 身體會整個往上長，光環還釘在 transform 的話會掉到小腿附近。
        if (_activeAura != null)
            _activeAura.transform.position = BodyCenterWorldPos;
    }

    private void ClearActiveAura()
    {
        if (_activeAura != null) Destroy(_activeAura.gameObject);
        _activeAura = null;
        _activeAuraWeapon = null;
    }

    void FixedUpdate()
    {
        if (_isDead) return;   // 死亡後不再被輸入推動

        if (_hitReaction != null && _hitReaction.IsKnockedBack)
            return;   // 擊退期間完全交給物理，移動平滑化也不介入

        // 狀態效果的移速倍率（減速／疾行）乘在這裡，不改 MoveSpeed 本身——MoveSpeed 同時是動畫的「正常走＝1 倍速」基準（見 SetMoveSpeed），
        // 只乘實際速度的話，減速時走路動畫自然跟著變慢。
        float statusMul = _status != null ? _status.MoveSpeedMultiplier : 1f;
        _rb.velocity = ResolveMoveVelocity(_moveInput * (MoveSpeed * statusMul));
    }

    // ==================== 移動平滑化（沿牆滑動 ＋ 角落校正）====================
    //
    // 為什麼需要：原本這裡只有 `_rb.velocity = 輸入 × 速度`，撞牆完全交給 Box2D。物理上正確，
    // 但有兩個具體症狀：
    //   ① **單軸輸入撞垂直面時切線分量是 0 → 完全停住**。只按「右」撞到屏風的角，就算右下明明通得過，
    //      也得自己再按「下」才過得去。
    //   ② **每個 FixedUpdate 無條件覆寫 velocity**，把 solver 上一步算出的「被牆修正過的切向速度」丟掉，
    //      所以斜推牆是在牆上抖，而不是乾淨地滑過去。
    // 另外地上物碰撞改成貼合圖形後（見 readme/PROBLEMS.md B9），斜的表面是**階梯狀**的，
    // 圓形玩家沿著走會一階一階頓——角落校正剛好也解掉這個（每階只有 tileSize/subdiv 高）。
    //
    // 設計原則是**保守**：只在「一側通、另一側不通」時才介入。正對一面長牆時兩側都不通 → 照常卡住，
    // 不會變成「按右結果角色自己往下走一大段」的自動駕駛。

    [Header("移動平滑化")]
    [Tooltip("總開關。關掉＝完全回到舊行為（只有一行 velocity、撞牆全交給物理）。出事時的緊急退路。")]
    public bool SmoothMovement = true;
    [Tooltip("沿牆滑動：斜推牆時把速度投影到牆面切線，而不是每幀重新塞入完整斜向速度（那會在牆上抖）。")]
    public bool WallSlide = true;
    [Tooltip("沿牆滑動時是否保持原速。開＝貼著牆走不會變慢（多數動作遊戲的做法）；關＝只保留切線分量（較寫實但偏鈍）。")]
    public bool WallSlideKeepSpeed = true;
    [Tooltip("角落校正：正面撞上時，若『只有一側通得過』就輕輕推過去。兩側都通或都不通一律不介入。")]
    public bool CornerCorrection = true;
    [Tooltip("角落校正能修正的最大『卡進去深度』（世界單位）。玩家的碰撞圓陷進轉角超過這個深度就不再幫忙，" +
             "因為那時他其實已經大半個身體在障礙物後面了。建議 0.3（約玩家直徑的 1/3，動作遊戲的常見值），" +
             "也足以跨過貼合碰撞的階梯（每階只有 tileSize/子格解析度 高）。")]
    [Range(0.05f, 1f)] public float CornerMaxNudge = 0.3f;
    [Tooltip("角落校正的橫移速度 = 當前移動速度 × 此比例。太大會有『被系統帶著走』的感覺。")]
    [Range(0.1f, 1f)] public float CornerNudgeRatio = 0.6f;

    // ⚠ **探測圓一定要比實際碰撞圓小一點**，這是這整段最容易錯的地方：
    //    專案全域 `queriesStartInColliders = false`，而**整張地圖的牆是同一顆 CompositeCollider2D**
    //    （MapLoader.BuildCompositeFromCells）。玩家一貼上牆，用「等大的圓」從圓心射出去時起點就算重疊，
    //    **那顆 composite 會被整片忽略**，探測回報「前方淨空」→ 沿牆滑動與角落校正正好在最該生效的那一刻靜默失效，
    //    而且因為接觸間隙只有 0.01，還會逐幀時有時無、比完全不作用更難查。
    //    專案在怪物那邊已經踩過同一個坑並留了註解（AI/MonsterActuator.cs 的 DirectClear：
    //    「圓一碰到牆就會因 queriesStartInColliders=false 整片被忽略而誤判暢通」）。
    //    這裡的解法是把探測圓縮 ProbeInset，再把縮掉的量補回探測距離。
    const float ProbeInset = 0.05f;         // 探測圓比實際碰撞圓小這麼多（要大於 contactOffset 0.01）
    const float ProbeLookAhead = 0.06f;     // 多探一點點，讓修正在真的貼死之前就接手
    const float TangentKeepRatio = 0.25f;   // 切線分量保留超過此比例才算「斜推牆」→ 沿牆滑動；否則視為正面撞上

    int _moveBlockMask;         // 只探測會擋腳的層：Environment / Water
    float _probeRadius;         // 探測圓半徑（＝玩家碰撞圓世界半徑 − ProbeInset，理由見上）
    Vector2 _probeOffset;       // 碰撞圓相對 transform 的世界偏移

    static PhysicsMaterial2D _frictionlessMat;

    /// <summary>
    /// 讀出玩家碰撞圓的實際半徑/偏移、準備探測用的 layer mask，並把摩擦力設成 0。由 Start 呼叫。
    ///
    /// <para>⚠ 探測**只能**吃 Environment/Water：專案的 `queriesHitTriggers` 是開的，而怪物的碰撞框
    /// 全是 isTrigger（見 readme/MONSTER_SETUP.md）。不過濾的話玩家會把怪物當成牆自動繞開，
    /// 那就變成「自動閃避」而不是移動平滑化了。</para>
    ///
    /// <para>零摩擦材質：玩家原本沒有 PhysicsMaterial2D，吃 Unity 預設的 friction 0.4，
    /// 貼著牆走會被摩擦拖慢。用程式建一份共用材質而不是做成 asset——省一個檔案與 GUID，
    /// 而且「玩家不該有摩擦力」這件事寫在程式裡比藏在 Inspector 裡好找。</para>
    /// </summary>
    void SetupMoveProbe()
    {
        _moveBlockMask = LayerMask.GetMask("Environment", "Water");

        var cc = GetComponent<CircleCollider2D>();
        float s = Mathf.Abs(transform.lossyScale.x);
        float r;
        if (cc != null)
        {
            r = cc.radius * s;
            _probeOffset = cc.offset * s;
        }
        else
        {
            // 後備：用任一 collider 的包圍盒短邊當半徑。形狀換掉時至少不會整個失效。
            var any = GetComponent<Collider2D>();
            r = any != null ? Mathf.Min(any.bounds.extents.x, any.bounds.extents.y) : 0.4f;
            _probeOffset = Vector2.zero;
            Debug.LogWarning("[PlayerController] 找不到 CircleCollider2D，移動平滑化改用包圍盒估半徑。" +
                             "之後若把玩家碰撞換成別的形狀，記得回來調整 SetupMoveProbe。");
        }
        _probeRadius = Mathf.Max(0.05f, r - ProbeInset);

        // HideAndDontSave：換場景不會被清掉、也不會混進場景階層。
        // 被清掉時 `== null` 對已銷毀的 UnityEngine.Object 會成立，所以這裡會自動重建
        //（Domain Reload 已關，static 會跨 Play 存活；單一物件的 static 快取是安全的那一類，見 readme/PROBLEMS.md I8）。
        if (_frictionlessMat == null)
            _frictionlessMat = new PhysicsMaterial2D("PlayerFrictionless")
            { friction = 0f, bounciness = 0f, hideFlags = HideFlags.HideAndDontSave };
        // Rigidbody 與 collider 兩邊都指：執行期換材質不保證影響「已建立的接觸配對」，
        // 兩邊都設可以避免只有其中一邊生效。玩家 prefab 原本兩邊都是空的，不會覆蓋任何既有設定。
        if (_rb != null) _rb.sharedMaterial = _frictionlessMat;
        if (cc != null) cc.sharedMaterial = _frictionlessMat;
    }

    /// <summary>
    /// 把「想要的速度」修成「撞到東西時仍然順的速度」。沒撞到東西就原樣回傳（絕大多數幀走這條，只花一次 cast）。
    /// </summary>
    Vector2 ResolveMoveVelocity(Vector2 desired)
    {
        if (!SmoothMovement || _rb == null || _moveBlockMask == 0) return desired;
        float speed = desired.magnitude;
        if (speed < 0.0001f) return desired;

        Vector2 dir = desired / speed;
        // 探測距離要把「探測圓縮掉的量」補回來，否則縮圓等於整體少探 ProbeInset。
        float step = speed * Time.fixedDeltaTime + ProbeInset + ProbeLookAhead;

        var hit = Probe(_rb.position, dir, step);
        if (hit.collider == null) return desired;

        // ① 沿牆滑動：把速度投影到牆面切線。斜推牆時切線分量夠大就走這條。
        if (WallSlide)
        {
            Vector2 slid = desired - Vector2.Dot(desired, hit.normal) * hit.normal;
            // 滑動方向本身也要通——凹角（L 形轉角）時 A 面的切線正好指向 B 面，
            // 不檢查的話速度會在兩個面的切線之間逐幀互換（位置被 solver 壓住不會抖，
            // 但讀 velocity 的動畫速度會在角落抽動）。
            if (slid.magnitude > speed * TangentKeepRatio
                && Probe(_rb.position, slid.normalized, step).collider == null)
                return WallSlideKeepSpeed ? slid.normalized * speed : slid;
        }

        // ② 角落校正：正面撞上（切線幾乎為 0）。往左右各試探一次，**只有一側通得過才推**。
        //    兩側都不通 = 真的是一面牆，就該卡住；兩側都通 = 前方是個窄障礙（兩邊繞都行），
        //    交給玩家自己決定繞哪邊，系統不介入。
        //    ⚠ CornerMaxNudge 的幾何意義是「能修正的最大卡進去深度」：碰撞圓陷進轉角超過它就不再幫忙。
        //      不是「能繞過多寬的障礙」——要完全繞過一個半寬 w 的障礙需要橫移 (半徑 + w)，那不在這個功能的範圍。
        if (!CornerCorrection) return desired;

        Vector2 perp = new Vector2(-dir.y, dir.x);
        bool plus = SideClear(dir, perp, step);
        bool minus = SideClear(dir, -perp, step);
        if (plus == minus) return desired;

        // 用當前 speed 而不是 MoveSpeed：之後若有減速 debuff 或類比半推，
        // 用 MoveSpeed 會讓角落校正變成加速器（總速度超過玩家實際該有的速度）。
        Vector2 nudge = (plus ? perp : -perp) * (speed * CornerNudgeRatio);
        // 保留原本的前進意圖（會被牆吸收），再加上橫移；總速度夾住免得斜著跑比直走快。
        return Vector2.ClampMagnitude(desired + nudge, speed);
    }

    /// <summary>往 side 偏移 CornerMaxNudge 之後前方是否就通了（且橫移本身沒被擋）。</summary>
    bool SideClear(Vector2 dir, Vector2 side, float step)
    {
        // 橫移本身被擋（距離同樣補回 ProbeInset）
        if (Probe(_rb.position, side, CornerMaxNudge + ProbeInset).collider != null) return false;
        // 偏移後前方要通
        return Probe(_rb.position + side * CornerMaxNudge, dir, step).collider == null;
    }

    /// <summary>用玩家碰撞圓的實際大小做一次 CircleCast（只看會擋腳的層）。</summary>
    RaycastHit2D Probe(Vector2 from, Vector2 dir, float dist)
        => Physics2D.CircleCast(from + _probeOffset, _probeRadius, dir, dist, _moveBlockMask);

    // pressed = 這一幀是否「剛按下」攻擊（決定要不要跳技能提示，如召喚已達上限；連按/連射不重複洗版）。
    // 回傳是否「真的發射出去」：魔力不足／召喚已滿 → false（CD 中此函式不會被呼叫）。用來決定要不要擺攻擊動作。
    // burstShot = 這一發是連擊補出來的（不重新排一串連擊、發完最後一發才起冷卻）。
    bool Shoot(bool pressed, WeaponData overrideWeapon = null, bool burstShot = false)
    {
        bool fired = ShootCore(pressed, overrideWeapon, burstShot);
        // 發射時觸發的狀態效果（發射增傷…）：真的射出去才算（魔力不足／召喚已滿不算）。連擊每一發都算。
        if (fired && _statusAttacker != null) _statusAttacker.NotifyFire();
        return fired;
    }

    bool ShootCore(bool pressed, WeaponData overrideWeapon, bool burstShot)
    {
        if (_weaponManager == null) return false;

        WeaponData weapon = overrideWeapon != null ? overrideWeapon : _weaponManager.GetCurrentWeapon();
        if (weapon == null || weapon.Recipe == null) return false;

        // 召喚型武器：不發射子彈、不需要 BulletPrefab。耗魔後直接在玩家周圍生怪（與 boss 共用 SummonSystem）。
        // 注意：召喚出的怪目前走敵人 AI（會追玩家）——玩家召喚的「友軍」faction 尚未做，見 readme/BOSS_MODULE.md。
        if (weapon.Recipe.Mode == WeaponMode.Summon)
        {
            // 召喚滿了（達同時上限）就不動作、也不扣魔（避免「扣了魔卻沒生怪」）；剛按下才跳提示。
            if (!SummonSystem.HasRoom(weapon.Recipe, _summonAlive))
            {
                if (pressed) ShowSkillAlert("召喚數已達上限");
                return false;
            }
            // 連擊補的那幾發不扣魔：「一份魔力連射 N 發」才跟按著連射有差別
            if (!burstShot && _stats != null && !_stats.TrySpendMana(weapon.ManaCost)) return false;
            TrySpawnFireEffect(weapon, AimDirectionToMouse());
            // 在滑鼠處召喚（SummonAtCursor，墨家機關塔）：落點＝滑鼠點，超過 Range 就拉回射程邊緣（同 GroundCast 的算法）；
            // 第一隻就生在那一點，站不住才由 SummonSystem 往外找最近站得住的點。
            Vector3 summonAt = transform.position;
            bool atCursor = weapon.Recipe.SummonAtCursor;
            if (atCursor)
            {
                Vector2 o = transform.position;
                float range = (weapon.Recipe.Data != null && weapon.Recipe.Data.BeamRange > 0f) ? weapon.Recipe.Data.BeamRange : 8f;
                summonAt = o + Vector2.ClampMagnitude(AimWorldPoint() - o, range);   // 連擊中鎖落點
            }
            SummonSystem.Cast(gameObject, summonAt, weapon.Recipe, _summonAlive, MonsterFaction.PlayerAlly, weapon.SummonEffectID, atCursor);
            AfterShot(weapon, burstShot);
            return true;
        }

        // 骨牢：不發射子彈、不需要 BulletPrefab。隨機挑半徑內一隻沒被關的怪關起來，
        // 時間到由 MonsterCage 崩裂並結算傷害（見 MonsterCage）。
        if (weapon.Recipe.Mode == WeaponMode.Cage)
        {
            if (MonsterCage.ActiveCount >= weapon.Recipe.CageMaxTargets)
            {
                if (pressed) ShowSkillAlert("骨牢數已達上限");
                return false;
            }
            MonsterController victim = PickCageVictim(weapon.Recipe.CageRadius);
            if (victim == null)
            {
                if (pressed) ShowSkillAlert("畫面上沒有可以困住的目標");
                return false;
            }
            // 扣魔放在「確定關得住」之後：關不成卻扣了魔，玩家只會覺得武器壞掉（同召喚的處理）。
            if (!burstShot && _stats != null && !_stats.TrySpendMana(weapon.ManaCost)) return false;
            float cageDamage = weapon.Damage * weapon.Recipe.CageBurstMul;
            // ⚠ 這裡要把 BulletScale（武器工坊上的「牢籠大小」）傳下去——
            //    WeaponModeSpec 宣告了 Cage 吃這一欄，程式不讀的話那個旋鈕就是死的（第一版的漏）。
            if (!MonsterCage.Cage(victim, gameObject, weapon.Recipe.CageSeconds, cageDamage, weapon.BulletScale))
            {
                Debug.LogWarning("[Cage] 挑到的目標關不住（狀態在這一幀之間變了？），這次施放取消。");
                return false;
            }
            TrySpawnFireEffect(weapon, AimDirectionToMouse());
            AfterShot(weapon, burstShot);
            return true;
        }

        // 掃射（巨神兵式）：不發射子彈、不需要 BulletPrefab。光束＋沿線排程爆炸全在 SweepStrike（玩家怪物共用）。
        // 冷卻＝FireInterval，從施放算起（2026-11-11 起不再等整發播完；原本的「播完才能再發」發射鎖已拿掉，多發會疊在一起）。
        // 集氣／連擊對這個模式是無效欄（WeaponModeSpec），所以 burstShot 實際上不會是 true。
        if (weapon.Recipe.Mode == WeaponMode.Sweep)
        {
            if (!burstShot && _stats != null && !_stats.TrySpendMana(weapon.ManaCost)) return false;
            TrySpawnFireEffect(weapon, AimDirectionToMouse());
            var sweep = new SweepStrike.Context
            {
                Owner        = gameObject,
                Feet         = FeetWorldPos,
                BodyHeight   = VisibleBodyHeight,
                LiveFeet     = () => FeetWorldPos,
                AimPoint     = AimWorldPoint(),
                OwnerScale   = PlayerScale,
                TargetLayers = EnemyLayer,
                EnvLayer     = EnvLayer,
            };
            SweepStrike.Cast(weapon, in sweep);
            AfterShot(weapon, burstShot);   // 冷卻＝FireInterval，從施放算起（不等整發播完；疾發珠才有感）
            return true;
        }

        // 靈獸（電龍等，2026-11-19）：不發射子彈、不需要 BulletPrefab。放出去在畫面亂游 LifeTime 秒，整條身體碰到的怪都受傷（SpiritStrike）。
        // 冷卻＝FireInterval，從施放算起（上一隻還在游也能再放）。外觀沒填／表裡沒這列 ⇒ 不扣魔、不進冷卻。
        if (weapon.Recipe.Mode == WeaponMode.Spirit)
        {
            if (weapon.SpiritFxID <= 0 || SpiritFxDatabase.Get(weapon.SpiritFxID) == null) return false;
            if (!burstShot && _stats != null && !_stats.TrySpendMana(weapon.ManaCost)) return false;
            TrySpawnFireEffect(weapon, AimDirectionToMouse());
            var spirit = new SpiritStrike.Context
            {
                Owner        = gameObject,
                Origin       = BodyCenterWorldPos,
                AimDir       = AimDirectionToMouse(),
                TargetLayers = EnemyLayer,
            };
            SpiritStrike.Cast(weapon, in spirit);
            AfterShot(weapon, burstShot);
            return true;
        }

        // 雨雲（應龍專武「應龍淚」，2026-12-28）：不發射子彈、不需要 BulletPrefab。冷卻＝FireInterval，從施放算起。
        // 樣式沒填／表裡沒這列 ⇒ 不扣魔、不進冷卻。
        if (weapon.Recipe.Mode == WeaponMode.RainCloud)
        {
            var rainStyle = Dipan.Vfx.RainCloudDatabase.Get(weapon.Recipe.RainStyleID);
            if (rainStyle == null || _vfxManager == null) return false;
            if (!burstShot && _stats != null && !_stats.TrySpendMana(weapon.ManaCost)) return false;
            TrySpawnFireEffect(weapon, AimDirectionToMouse());
            ShootRainCloud(weapon, rainStyle);
            AfterShot(weapon, burstShot);
            return true;
        }

        // 頭頂投彈（饕餮印）：範圍內畫面中的每隻敵怪頭上冒出投彈者、吐炸彈追著牠落下。全在 OverheadDrop（玩家怪物共用）。
        // 範圍內沒有怪 ⇒ 不扣魔、不進冷卻（按著不放會每幀再試，有怪走進來就馬上放）。
        // 連擊（同一批投彈者連吐幾輪）由 OverheadDrop 自己排程，所以這裡不走 AfterShot 的連擊——直接起冷卻。
        if (weapon.Recipe.Mode == WeaponMode.Overhead)
        {
            float range = weapon.Recipe.Data != null ? weapon.Recipe.Data.BeamRange : RecipeEntry.OverheadDefaultRange;
            OverheadDrop.CollectEnemiesOfPlayer(BodyCenterWorldPos, range, _overheadTargets);
            if (_overheadTargets.Count == 0)
            {
                if (pressed) ShowSkillAlert("範圍內沒有目標");
                return false;
            }
            if (!burstShot && _stats != null && !_stats.TrySpendMana(weapon.ManaCost)) return false;
            TrySpawnFireEffect(weapon, AimDirectionToMouse());
            var oh = new OverheadDrop.Context
            {
                Owner        = gameObject,
                Center       = BodyCenterWorldPos,
                Targets      = _overheadTargets,
                TargetLayers = EnemyLayer,
                EnvLayer     = EnvLayer,
                OwnerScale   = PlayerScale,
                ClampToView  = true,
            };
            OverheadDrop.Cast(weapon, in oh);
            CancelBurst();
            _fireTimer = weapon.Recipe.Data != null ? weapon.Recipe.Data.FireInterval : 1f;
            return true;
        }

        if (weapon.BulletPrefab == null) return false;

        ProjectileData recipe = weapon.Recipe.Data;

        if (weapon.Recipe.Mode == WeaponMode.Laser || weapon.Recipe.Mode == WeaponMode.Aura)
        {
            // 雷射／佛光由 HandleFiring → UpdateLaser / UpdateAura 持續路徑處理，不走離散發射
            return false;
        }

        // 魔力：不夠就不發射（不重置 _fireTimer、不播發射特效）。離散武器每次扣扳機扣一次 ManaCost；
        // 連擊補出來的發數（burstShot）不扣——連擊是「一份魔力連射 N 發」，否則跟按著連射沒差別。
        if (!burstShot && _stats != null && !_stats.TrySpendMana(weapon.ManaCost))
            return false;

        // 發射特效：每次離散發射在玩家身上播一次，朝瞄準方向
        TrySpawnFireEffect(weapon, AimDirectionToMouse());

        // 發射模式互斥（RecipeTable 的 Mode 欄，見 WeaponMode / WeaponModeSpec）
        switch (weapon.Recipe.Mode)
        {
            case WeaponMode.Dash:       ShootDash(weapon, recipe); break;
            case WeaponMode.GroundCast: ShootGroundCast(weapon, recipe); break;
            case WeaponMode.Melee:      ShootMelee(weapon, recipe); break;
            case WeaponMode.SkyStrike:  ShootSkyStrike(weapon, recipe); break;
            case WeaponMode.Chain:      ShootChain(weapon, recipe); break;
            case WeaponMode.Orbital:    ShootOrbital(weapon, recipe); break;
            case WeaponMode.Parabolic:  ShootParabolic(weapon, recipe); break;
            default:                    ShootNormal(weapon, recipe); break;
        }

        AfterShot(weapon, burstShot);
        return true;
    }

    /// <summary>每次真的射出去之後統一處理冷卻與連擊排程（一般與召喚路徑共用）。</summary>
    private void AfterShot(WeaponData weapon, bool burstShot)
    {
        float interval = (weapon.Recipe.Data != null) ? weapon.Recipe.Data.FireInterval : 1f;
        if (burstShot)
        {
            _burstRemaining--;
            _burstTimer = weapon.Recipe.BurstInterval;
            if (_burstRemaining <= 0) { CancelBurst(); _fireTimer = interval; }   // 冷卻從最後一發算起
            return;
        }
        _fireTimer = interval;   // 連擊中也先起冷卻（按鍵在連擊期間本來就不會被讀），最後一發再重起一次
        int burst = weapon.Recipe.BurstCount;
        if (burst > 1)
        {
            _burstWeapon = weapon;   // 集氣放開時這裡拿到的是 ×3 快照 → 整串都是集氣彈
            _burstRemaining = burst - 1;
            _burstTimer = weapon.Recipe.BurstInterval;
            // 鎖瞄準：第一發用的方向／落點整串沿用（作者要求：中途滑鼠移走，後面幾發也不能換方向）
            _burstAimPoint = AimWorldPoint();
            _burstAimDir = AimDirectionToMouse();
            _burstAimLocked = true;
        }
    }

    private void CancelBurst()
    {
        _burstRemaining = 0;
        _burstTimer = 0f;
        _burstWeapon = null;
        _burstAimLocked = false;
    }

    // 突進斬：CircleCast 保證不穿牆，OverlapCapsule 覆蓋整段路徑；傷害目標依 GameObject 去重。
    // 使用 Rigidbody2D.position 位移，保留玩家 Rigidbody 的碰撞／後續物理狀態。
    private void ShootDash(WeaponData weapon, ProjectileData recipe)
    {
        Vector2 origin = transform.position;
        Vector2 aim = AimDirectionToMouse();
        float distance = Mathf.Max(0.1f, weapon.Recipe.DashDistance);
        float width = Mathf.Max(0.2f, weapon.Recipe.DashWidth * weapon.BulletScale);   // 須彌珠：掃擊寬度與視覺一起放大

        RaycastHit2D wall = Physics2D.CircleCast(origin, width * 0.45f, aim, distance, EnvLayer);
        float travel = wall.collider != null ? Mathf.Max(0f, wall.distance - width * 0.5f) : distance;
        Vector2 end = origin + aim * travel;
        Vector2 mid = (origin + end) * 0.5f;
        float angle = Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg;

        if (_vfxManager != null && weapon.HitEffectID > 0)
            _vfxManager.Spawn(weapon.HitEffectID, mid, angle, weapon.BulletScale);

        Vector2 capsuleSize = new Vector2(Mathf.Max(width, travel + width), width);
        Collider2D[] hits = Physics2D.OverlapCapsuleAll(mid, capsuleSize, CapsuleDirection2D.Horizontal,
            angle, EnemyLayer | EnvLayer);
        var damaged = new HashSet<int>();
        for (int i = 0; i < hits.Length; i++)
        {
            Collider2D col = hits[i];
            if (col == null) continue;
            IDamageable target = col.GetComponentInParent<IDamageable>();
            Component component = target as Component;
            if (component == null || component.gameObject == gameObject) continue;
            int key = component.gameObject.GetInstanceID();
            if (!damaged.Add(key)) continue;
            Vector2 hitDir = ((Vector2)component.transform.position - origin).normalized;
            CombatSystem.Apply(gameObject, component.gameObject, GmWeapons.DamageAgainst(weapon, component.gameObject), hitDir);
        }

        if (_rb != null) _rb.position = end;
        else transform.position = end;
    }

    // 定點法陣：在滑鼠位置（受 Range 限制）生成 GroundEffect。
    // GroundEffect 的半徑／持續時間／DOT 節拍／動畫走表，單次傷害由武器表覆寫，能重用於黑洞、毒霧、雷獄等。
    private void ShootGroundCast(WeaponData weapon, ProjectileData recipe)
    {
        // 血蓮花（配方 LotusStyleID > 0，2026-12-21 該隱專武「血花落」）：不放地面特效，滑鼠處開一朵花（見 ShootBloodLotus）
        if (weapon.Recipe.LotusStyleID > 0)
        {
            Vector2 o = transform.position;
            float rng = recipe.BeamRange > 0f ? recipe.BeamRange : 8f;
            ShootBloodLotus(weapon, o + Vector2.ClampMagnitude(AimWorldPoint() - o, rng));
            return;
        }

        // 雷電巨掌（配方 PalmStyleID > 0，2026-12-23 化神期專武「雷神驚蟄」）：不放地面特效，滑鼠處從天上拍下一掌（見 ShootThunderPalm）
        if (weapon.Recipe.PalmStyleID > 0)
        {
            Vector2 o = transform.position;
            float rng = recipe.BeamRange > 0f ? recipe.BeamRange : 8f;
            ShootThunderPalm(weapon, o + Vector2.ClampMagnitude(AimWorldPoint() - o, rng));
            return;
        }

        if (_groundEffectManager == null || weapon.Recipe.GroundEffectID <= 0)
        {
            Debug.LogWarning($"定點法陣 '{weapon.Name}' 缺 GroundEffectManager 或 GroundEffectID。");
            return;
        }

        // 繞身一圈（CastRingRadius > 0，2026-11-25 克蘇魯的古神黑洞：以角色為圓心放 6 個）：不看滑鼠，
        // 圓心＝腳底（地面特效畫在地上，PROBLEMS E14），半徑跟著 BulletScale 放大（須彌珠放大法陣時，相鄰的還是相鄰）。
        // 第一個在正上方、其餘平均分開 ⇒ 左右對稱。每個各自結算武器 Damage（重疊處會吃到多個）。
        if (weapon.Recipe.CastRingRadius > 0f)
        {
            int n = Mathf.Max(1, weapon.Recipe.CastCount);
            Vector2 c = FeetWorldPos;
            float r = weapon.Recipe.CastRingRadius * weapon.BulletScale;
            for (int i = 0; i < n; i++)
            {
                float a = (90f + 360f * i / n) * Mathf.Deg2Rad;
                Vector2 p = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                _groundEffectManager.Spawn(weapon.Recipe.GroundEffectID, p, weapon.Damage, 1f, weapon.BulletScale);
                TrySpawnHitEffect(weapon, p);
            }
            return;
        }

        Vector2 origin = transform.position;
        Vector2 delta = AimWorldPoint() - origin;   // 連擊中鎖落點
        float range = recipe.BeamRange > 0f ? recipe.BeamRange : 8f;
        Vector2 target = origin + Vector2.ClampMagnitude(delta, range);
        // 須彌珠／集氣：走 radiusScale 讓傷害半徑與圖一起放大（visualScale 只放大圖，畫面會騙人）
        _groundEffectManager.Spawn(weapon.Recipe.GroundEffectID, target, weapon.Damage, 1f, weapon.BulletScale);
        TrySpawnHitEffect(weapon, target);
    }

    // ── 血蓮花（2026-12-21 該隱專武「血花落」；畫面在 DipanVfx BloodLotusFx，說明 readme/DIPAN_VFX.md §4g、RECIPE_DESCRIBE〈GroundCast〉）──
    // 畫面自己演完；這裡只接兩個時間點：
    //  ① StageHit（花苞＋三段綻放）：俯視橢圓範圍內每個 IDamageable 各吃一次武器 Damage（同一段同一隻只算一次；越靠花心吃越多段）。
    //  ② PetalsReleased（兩層花瓣脫落躺平那一刻）：每片花瓣在同位置、同方向、同速度生一顆**隱形子彈**（不穿透、不追蹤、撞牆停），
    //     子彈結束就叫畫面把那片花瓣收掉 ⇒ 看到的花瓣就是判定（作者：射出去的要是同一片）。命中走一般子彈的 HandleBulletHit。
    private void ShootBloodLotus(WeaponData weapon, Vector2 at)
    {
        string layer = _vfxManager != null ? _vfxManager.SortingLayerName : "Default";
        var fx = Dipan.Vfx.BloodLotusFx.Spawn(weapon.Recipe.LotusStyleID, at, weapon.BulletScale, layer);
        if (fx == null)
        {
            Debug.LogWarning($"血蓮花 '{weapon.Name}'：BloodLotusTable 沒有 {weapon.Recipe.LotusStyleID} 或圖集載不到。");
            return;
        }
        WeaponData firedWeapon = weapon;
        fx.StageHit += (stage, c, r, squash) => GroundEllipseHit(firedWeapon, c, r, squash);
        fx.PetalsReleased += launches => BloodLotusFirePetals(firedWeapon, fx, launches);
    }

    // ── 雷電巨掌（2026-12-23 化神期專武「雷神驚蟄」；畫面在 DipanVfx ThunderPalmFx，說明 readme/DIPAN_VFX.md §4h、RECIPE_DESCRIBE〈GroundCast〉）──
    // 一次施放＝一掌；拍到地上那一刻（ThunderPalmTable 的 ImpactTime）掌下每個目標吃一次武器 Damage。
    // 三連拍不是另外寫的：就是配方的**連擊**（BurstLv 2＝多連 2 發），落點鎖在第一發，這裡只負責把第 2、3 掌往右、往左擺開並換手。
    // 所以玩家版裝連擊珠也會連拍、裝須彌珠也會變大，夢境版＝玩家版＋這兩種等級。
    private void ShootThunderPalm(WeaponData weapon, Vector2 at)
    {
        var style = Dipan.Vfx.ThunderPalmDatabase.Get(weapon.Recipe.PalmStyleID);
        if (style == null || _vfxManager == null) return;   // Get 已經警告過
        int index = _burstRemaining > 0 ? Mathf.Max(0, weapon.Recipe.BurstCount - _burstRemaining) : 0;   // 連擊的第幾掌（第一發還沒排程＝0）
        at += style.ComboPlacement(index, weapon.BulletScale, out bool leftHand);
        var fx = _vfxManager.SpawnThunderPalm(style, at, weapon.BulletScale, leftHand);
        if (fx == null)
        {
            Debug.LogWarning($"雷電巨掌 '{weapon.Name}'：手圖或 shader 載不到，這一掌不會出現也不會造成傷害。");
            return;
        }
        WeaponData firedWeapon = weapon;
        fx.Impact += (c, r, squash) => GroundEllipseHit(firedWeapon, c, r, squash, DamageType.Lightning);
    }

    // ── 雨雲（2026-12-28 應龍專武「應龍淚」；畫面在 DipanVfx RainCloudFx，說明 readme/DIPAN_VFX.md §4i、RECIPE_DESCRIBE〈RainCloud〉）──
    // 下雨期間每 DotInterval 秒，雨區內每個目標吃一次武器 Damage；變慢＝配方 StatusLv（減速），走一般命中的狀態流程。
    // 平常停在原地，配方或珠子有追蹤時才飄去追畫面裡最近的怪（作者 2026-12-28 定，同夜鴉風暴原本的規則）。
    // 同時最多兩片：再放就讓最舊的提早收雨（好幾片疊在一起會看不清楚，也比較吃效能）。
    private const int MaxRainClouds = 2;
    private readonly List<Dipan.Vfx.RainCloudFx> _rainClouds = new List<Dipan.Vfx.RainCloudFx>();

    private void ShootRainCloud(WeaponData weapon, Dipan.Vfx.RainCloudData style)
    {
        ProjectileData recipe = weapon.Recipe.Data;
        Vector2 o = transform.position;
        float rng = recipe.BeamRange > 0f ? recipe.BeamRange : 8f;
        Vector2 at = o + Vector2.ClampMagnitude(AimWorldPoint() - o, rng);
        float seconds = recipe.LifeTime > 0f ? recipe.LifeTime : 3f;
        var fx = _vfxManager.SpawnRainCloud(style, at, weapon.BulletScale, seconds, recipe.DotInterval);
        if (fx == null)
        {
            Debug.LogWarning($"雨雲 '{weapon.Name}'：烏雲圖或 shader 載不到，這一次不會下雨也不會造成傷害。");
            return;
        }

        _rainClouds.RemoveAll(r => r == null || !r.IsRaining);
        while (_rainClouds.Count >= MaxRainClouds) { _rainClouds[0].Stop(); _rainClouds.RemoveAt(0); }
        _rainClouds.Add(fx);

        WeaponData firedWeapon = weapon;
        fx.HitTick += (c, r, squash) =>
        {
            if (this == null) { fx.Stop(); return; }   // 施放者沒了：收雨、不再傷人
            GroundEllipseHit(firedWeapon, c, r, squash, DamageType.Physical, fx.Splash);
        };

        if (!recipe.HasHoming || recipe.HomingTurnSpeed <= 0f) return;
        fx.MoveSpeed = style.FollowSpeed * recipe.HomingTurnSpeed / 60f;
        LayerMask layers = EnemyLayer;
        Transform target = null;
        MonsterController targetMc = null;
        float nextPick = 0f;
        fx.Target = from =>
        {
            if (Time.time >= nextPick)
            {
                nextPick = Time.time + 0.25f;
                target = SpiritStrike.FindNearestInView(from, layers);
                targetMc = target != null ? target.GetComponentInParent<MonsterController>() : null;
            }
            if (target == null || (targetMc != null && targetMc.IsDead)) return null;
            return (Vector2)target.position;
        };
    }

    // 俯視橢圓範圍內每個 IDamageable 各吃一次武器 Damage（血蓮花每一段、雷電巨掌每一掌、雨雲每一跳共用）。
    // onHitAt＝打中時把那個位置回報出去（雨雲拿去濺水花）
    private void GroundEllipseHit(WeaponData weapon, Vector2 c, float r, float squash, DamageType type = DamageType.Physical, System.Action<Vector2> onHitAt = null)
    {
        if (this == null || weapon == null || r <= 0f) return;
        Collider2D[] hits = Physics2D.OverlapCircleAll(c, r, EnemyLayer | EnvLayer);
        var damaged = new HashSet<int>();
        float ry = Mathf.Max(0.01f, r * squash);
        for (int i = 0; i < hits.Length; i++)
        {
            Collider2D col = hits[i];
            if (col == null) continue;
            IDamageable target = col.GetComponentInParent<IDamageable>();
            if (target == null) continue;
            Component component = target as Component;
            if (component == null || component.gameObject == gameObject) continue;
            // 俯視橢圓：碰撞體離圓心最近的一點在橢圓裡就算（花是壓扁畫在地上的，用正圓會打到花上下看不到的地方）
            Vector2 p = col.ClosestPoint(c) - c;
            if ((p.x / r) * (p.x / r) + (p.y / ry) * (p.y / ry) > 1f) continue;
            if (!damaged.Add(component.gameObject.GetInstanceID())) continue;
            MonsterController mc = component as MonsterController;
            if (mc == null) mc = component.GetComponent<MonsterController>();
            Vector2 body = mc != null ? mc.BodyCenterWorldPos : (Vector2)col.bounds.center;
            Vector2 dir = body - c;
            dir = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector2.up;
            CombatSystem.Apply(gameObject, component.gameObject, GmWeapons.DamageAgainst(weapon, component.gameObject), dir, type);
            onHitAt?.Invoke(body);
            if (weapon.HitEffectID > 0)
                TrySpawnHitEffect(weapon, mc != null ? body : col.ClosestPoint(c), IsOnEnemyLayer(component.gameObject), null,
                                  Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
        }
    }

    private void BloodLotusFirePetals(WeaponData weapon, Dipan.Vfx.BloodLotusFx fx, Dipan.Vfx.BloodLotusFx.PetalLaunch[] launches)
    {
        if (this == null || weapon == null || weapon.BulletPrefab == null || launches == null) return;
        LayerMask collisionMask = EnvLayer | EnemyLayer;
        LayerMask pierceable = EnemyLayer;                 // 牆不可穿（撞牆就停）；怪可穿但穿透數 0 ⇒ 打到第一隻就結束
        LayerMask nonBounce = EnvLayer | EnemyLayer;       // 不反彈
        for (int i = 0; i < launches.Length; i++)
        {
            var L = launches[i];
            if (L.Speed <= 0f || L.Life <= 0f) { fx.KillPetal(L.Index); continue; }
            var def = new ProjectileData { Speed = L.Speed, Radius = L.HitRadius, LifeTime = L.Life, PierceCount = 0 };
            int idx = L.Index;
            BallisticsEngine.Spawn(def, weapon.BulletPrefab, L.Center, L.Direction, collisionMask, pierceable, nonBounce,
                (b, t, h) => { HandleBulletHit(weapon, b, t, h); if (fx != null) fx.KillPetal(idx); },
                null, 0f, weapon.BulletPrefab.transform.localScale, null, 0f, null, null, false,
                homingLayers: EnemyLayer,
                onEnd: (b, pos, reason) => { if (fx != null) fx.KillPetal(idx); },
                wallLayers: EnvLayer, sweepBreakables: true);   // 不滑：花瓣的圖自己照直線飛
        }
    }

    // 近身扇形：以玩家為圓心、瞄準方向為軸，對半徑 AreaRadius／總角 MeleeAngle 內的 IDamageable 各結算一次。
    // 視覺只播一次 HitEffect，避免每打到一隻怪就疊一套揮砍動畫。
    private void ShootMelee(WeaponData weapon, ProjectileData recipe)
    {
        // ⚠ 圓心＝身體中段（MuzzleWorldPos），**不是 transform.position**——後者在腳踝附近，
        //   血統體型變大後差更多（PROBLEMS E14）。其他武器早就從 MuzzleWorldPos 出手，只有近戰漏改（2026-09-30 修）。
        Vector2 origin = MuzzleWorldPos;
        Vector2 aim = AimDirectionToMouse();
        // 範圍與視覺一起乘 BulletScale（須彌珠＝施放大小；集氣快照的 BulletScale 已 ×2，所以這裡不再另乘 CastVisualScale）
        float radius = (weapon.Recipe.AreaRadius > 0f ? weapon.Recipe.AreaRadius : 2f) * weapon.BulletScale;
        float halfAngle = Mathf.Clamp(weapon.Recipe.MeleeAngle, 1f, 360f) * 0.5f;
        float visualAngle = Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg;

        _meleeFlip = !_meleeFlip;   // 左右爪交替：每一刀掃動方向鏡像（連擊也照樣一左一右）

        // 揮擊視覺：
        //  ‧ SlashStyle ≥ 1 ⇒ 程序化刀光（MeleeSlashFx），畫在跟判定**同一個**圓心／半徑／扇形上，看到多大就打到多大；
        //    此時 HitEffectID 的語意＝「打中時在目標身上播」（下面迴圈裡）。
        //  ‧ SlashStyle 留空 ⇒ 舊行為：HitEffectID 當揮擊特效、揮擊時在前方播一次（打中不另外播）。
        bool slash = weapon.SlashStyle > 0;
        if (slash)
            MeleeSlashFx.Spawn(origin, visualAngle, radius, halfAngle, weapon.SlashStyle, _meleeFlip);
        else if (_vfxManager != null && weapon.HitEffectID > 0)
            _vfxManager.Spawn(weapon.HitEffectID, origin + aim * (radius * 0.45f), visualAngle, weapon.BulletScale);

        Collider2D[] hits = Physics2D.OverlapCircleAll(origin, radius, EnemyLayer | EnvLayer);
        var damaged = new HashSet<int>();
        for (int i = 0; i < hits.Length; i++)
        {
            Collider2D col = hits[i];
            if (col == null) continue;
            IDamageable target = col.GetComponentInParent<IDamageable>();
            if (target == null) continue;
            Component component = target as Component;
            if (component == null || component.gameObject == gameObject) continue;

            // 「目標在哪」：怪用**可見身體中心**（route B 怪的 pivot 是畫布中心、不是身體，見 PROBLEMS G13）；
            // 可破壞地上物沒有這個概念，用碰撞框中心。
            MonsterController mc = component as MonsterController;
            if (mc == null) mc = component.GetComponent<MonsterController>();
            Vector2 body = mc != null ? mc.BodyCenterWorldPos : (Vector2)col.bounds.center;
            // 扇形判定：身體中心、或碰撞體上離圓心最近的那一點，**任一**在扇形內就算——
            // 以前只看 pivot，大隻的怪「看起來被掃到」卻因為 pivot 在扇形外而打不到。
            if (!InMeleeCone(origin, aim, halfAngle, body) && !InMeleeCone(origin, aim, halfAngle, col.ClosestPoint(origin))) continue;
            int key = component.gameObject.GetInstanceID();
            if (!damaged.Add(key)) continue;

            Vector2 hitDir = body - origin;
            hitDir = hitDir.sqrMagnitude > 0.0001f ? hitDir.normalized : aim;
            bool isEnemy = IsOnEnemyLayer(component.gameObject);
            CombatSystem.Apply(gameObject, component.gameObject, GmWeapons.DamageAgainst(weapon, component.gameObject), hitDir);

            // 命中特效（只有刀光樣式；舊行為已經在揮擊時播過）：在目標身上、朝「從自己指向目標」的方向。
            // HitEffectEnemyOnly／BloodlineHitFx 讓位等規則都在 TrySpawnHitEffect 裡，跟子彈命中同一套。
            if (slash)
                TrySpawnHitEffect(weapon, mc != null ? body : col.ClosestPoint(origin), isEnemy, null,
                                  Mathf.Atan2(hitDir.y, hitDir.x) * Mathf.Rad2Deg);
        }
    }

    /// <summary>點 p 是否在「以 origin 為圓心、朝 aim、半角 halfAngle」的扇形角度內（不管距離；距離由 OverlapCircle 管）。</summary>
    static bool InMeleeCone(Vector2 origin, Vector2 aim, float halfAngle, Vector2 p)
    {
        Vector2 v = p - origin;
        if (v.sqrMagnitude < 0.0001f) return true;   // 貼在圓心上＝一定算
        return Vector2.Angle(aim, v) <= halfAngle;
    }

    // ── 平行彈（RecipeTable ParallelCount / ParallelSpacing / ParallelMaxWidth）──
    // 實作已搬進 WeaponCastService（玩家與怪物共用同一份），這裡只留薄封裝：
    // 拋物線（ShootParabolic）也用它算落點的並排偏移，所以不能直接刪掉這個名字。
    /// <summary>每一道的側向偏移（世界單位、垂直於射向、置中對稱）。見 <see cref="WeaponCastService.ParallelOffsets"/>。</summary>
    private float[] ParallelOffsets(RecipeEntry r, int bulletsPerLane)
        => WeaponCastService.ParallelOffsets(r, bulletsPerLane);

    private void ShootNormal(WeaponData weapon, ProjectileData recipe)
    {
        WeaponData firedWeapon = weapon;

        // 發射本身走「不綁擁有者」的共用服務（WeaponCastService）——怪物弓箭手用的是同一份彈道生成程式，
        // 所以分裂／反彈／追蹤／平行／穿透的行為只有一份實作，改一次兩邊同時生效。
        // 留在這裡的都是玩家專屬的東西：滑鼠瞄準、血統體型的出手點與縮放、以及命中之後的效果鏈
        //（HandleBulletHit 裡的地面特效／子武器迸發／擊中特效）——那些不該跟著搬進服務。
        // 貼地滾動的肉球（武器表 BulletStyle=FleshBall，2026-12-16 太歲彈）從腳邊出發：腳底往上一個碰撞半徑＝球剛好踩在地上。
        bool groundRoll = FleshBallVisual.IsKnownStyle(weapon.BulletStyle);
        Vector2 origin = groundRoll ? FeetWorldPos + Vector2.up * (recipe != null ? recipe.Radius : 0f) : MuzzleWorldPos;
        Vector2 aimDir = AimDirectionToMouse();   // 連擊中鎖方向
        // 墜神爪（BulletStyle=ClawWave，2026-12-22 芬里爾專武）：貼地衝出去的衝擊波——從腳前 0.3 個身高出發（腳底往上一個碰撞半徑，同太歲彈），
        // 方向從腳下看向滑鼠（不是從胸口：地上的東西從胸口瞄會偏）。
        // 噬界蟲潮（BulletStyle=SwarmTide，2026-12-31 蟲皇專武）同一套：蟲從腳前的地裡湧出來。
        bool swarmTide = SwarmTideShot.IsKnownStyle(weapon.BulletStyle);
        if (swarmTide || ClawWaveShot.IsKnownStyle(weapon.BulletStyle))
        {
            Vector2 feet = FeetWorldPos;
            Vector2 d = _burstAimLocked ? _burstAimDir : AimWorldPoint() - feet;
            aimDir = d.sqrMagnitude > 0.0001f ? d.normalized : Vector2.right;
            origin = feet + aimDir * ((swarmTide ? SwarmTideShot.StartAhead : ClawWaveShot.StartAhead) * VisibleBodyHeight) + Vector2.up * ClawWaveShot.GroundLift(recipe);
        }
        var ctx = new WeaponCastService.CastContext
        {
            Owner        = gameObject,
            Origin       = origin,                  // 出手點（高大血統不會從腹部飛出）
            Direction    = aimDir,
            OwnerScale   = PlayerScale,
            TargetLayers = EnemyLayer,
            EnvLayer     = EnvLayer,
            OnHit        = (b, t, h) => HandleBulletHit(firedWeapon, b, t, h),
            OnTrailPoint = (b, pos) => TrySpawnTrailEffect(firedWeapon, pos, b),
            ReturnPoint  = () => BodyCenterWorldPos,   // 迴旋回程飛回身體中心（只有 Mode=Boomerang 會用到）
            OnEnd        = (b, pos, reason) => HandleBulletEnded(firedWeapon, pos),   // 結束爆炸（配方 AreaRadius>0 才炸）
            SafeOrigin   = transform.position,      // 碰撞圓中心＝站的地方：出手點在牆裡就往這裡退
            PlayerShot   = true,
        };
        WeaponCastService.FireNormal(weapon, recipe, in ctx);
    }

    // ── 被動武器（Mode=Familiar 浮游）：本體繞身、各自錯開、自動朝最近的怪射一般子彈 ──
    // 清單來源在 PassiveWeaponSet（裝備／血統／武器欄）、節奏與索敵在 WeaponFamiliar；
    // 這裡只負責「真的射出去那一下」（扣魔／發射特效／彈道／命中鏈）。
    // 教學「補一發」（forced）刻意不算被動的射擊——那個機制是在等玩家「出手」。
    private void TickPassiveWeapons()
    {
        var list = PassiveWeapons;
        if (list.Count == 0 && _familiar == null) return;   // 從沒有過被動武器就不掛元件
        if (_familiar == null)
        {
            _familiar = GetComponent<WeaponFamiliar>();
            if (_familiar == null) _familiar = gameObject.AddComponent<WeaponFamiliar>();
        }
        _familiar.TickFiring(Time.deltaTime, list, FireFamiliarShot);
    }

    /// <summary>從某個浮游本體朝目標射一發。回傳 false＝魔力不夠（呼叫端會稍後再試）。</summary>
    private bool FireFamiliarShot(WeaponData weapon, Vector2 origin, MonsterController target)
    {
        if (weapon == null || weapon.Recipe == null || weapon.BulletPrefab == null || target == null) return false;
        // 每發扣一次 ManaCost（填 0＝不耗魔）。
        if (_stats != null && !_stats.TrySpendMana(weapon.ManaCost)) return false;

        Vector2 dir = target.BodyCenterWorldPos - origin;   // 瞄身體中心，不瞄 transform（怪物 pivot 在畫布中心，PROBLEMS G13）

        // 發射特效播在「本體」上，不是玩家身上。
        // ⚠ 刻意不走 TrySpawnFireEffect：那支會通知 BloodlineAttackFx（三階血統的攻擊特效），
        //   自動射擊每秒好幾發，會讓血統攻擊特效一直播個不停——浮游是本體在射、不是角色在出招。
        if (_vfxManager != null && weapon.FireEffectID > 0)
            _vfxManager.Spawn(weapon.FireEffectID, origin, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg, weapon.CastVisualScale);

        WeaponData firedWeapon = weapon;
        var ctx = new WeaponCastService.CastContext
        {
            Owner        = gameObject,
            Origin       = origin,                 // 從本體的位置射出
            Direction    = dir,
            OwnerScale   = PlayerScale,
            TargetLayers = EnemyLayer,
            EnvLayer     = EnvLayer,
            OnHit        = (b, t, h) => HandleBulletHit(firedWeapon, b, t, h),
            OnTrailPoint = (b, pos) => TrySpawnTrailEffect(firedWeapon, pos, b),
            OnEnd        = (b, pos, reason) => HandleBulletEnded(firedWeapon, pos),
            SafeOrigin   = transform.position,
            PullOnlyIfInside = true,               // 本體飄在桌子另一邊是正常的，只有整顆在牆裡才退
            PlayerShot   = true,
        };
        return WeaponCastService.FireNormal(weapon, weapon.Recipe.Data, in ctx);
        // 不擺攻擊動作：本體在射，角色沒有出招（否則角色會一直卡在攻擊姿勢）。
    }

    /// <summary>收掉**所有**環繞彈（每一把武器的都收）。死亡、換地圖、劇情武器切換用。</summary>
    private void ClearActiveOrbitalBullets()
    {
        for (int i = 0; i < _orbitalGroups.Count; i++) DestroyOrbitalGroup(_orbitalGroups[i]);
        _orbitalGroups.Clear();
    }

    private static void DestroyOrbitalGroup(OrbitalGroup g)
    {
        if (g == null) return;
        for (int i = 0; i < g.Bullets.Count; i++)
        {
            BulletInstance b = g.Bullets[i];
            if (b != null) Destroy(b.gameObject);
        }
        g.Bullets.Clear();
    }

    /// <summary>只收某一把武器的那組環繞彈（同一把再放一次時，先換掉自己那組）。</summary>
    private void ClearOrbitalGroup(object owner)
    {
        for (int i = _orbitalGroups.Count - 1; i >= 0; i--)
        {
            if (!ReferenceEquals(_orbitalGroups[i].Owner, owner)) continue;
            DestroyOrbitalGroup(_orbitalGroups[i]);
            _orbitalGroups.RemoveAt(i);
        }
    }

    /// <summary>現在這一發環繞彈算誰的：武器欄那把的物品實例；工坊模擬／劇情武器（或沒有實例）共用一個 Owner。</summary>
    private object CurrentOrbitalOwner()
    {
        if (_weaponManager != null && (_weaponManager.SimulationOverride != null || _weaponManager.ScriptedOverrideId > 0))
            return OverrideOrbitalOwner;
        object inst = _inventory != null ? _inventory.GetEquippedInstance(Dipan.Inventory.EquipSlot.Weapon) : null;
        return inst ?? OverrideOrbitalOwner;
    }

    /// <summary>到期的環繞彈組收掉（每組各算各的時間）。</summary>
    private void TickOrbitalExpiry()
    {
        for (int i = _orbitalGroups.Count - 1; i >= 0; i--)
        {
            var g = _orbitalGroups[i];
            if (g.ExpireTime > 0f && Time.time >= g.ExpireTime)
            {
                DestroyOrbitalGroup(g);
                _orbitalGroups.RemoveAt(i);
            }
        }
    }

    /// <summary>
    /// 收掉「主人已經不在兩個武器組裡」的環繞彈組（武器被卸下或換掉）。
    /// 沒有這一步的話，配方 LifeTime 留空（不會到期）的環繞武器可以一把一把輪流裝上去無限疊。
    /// </summary>
    private void PruneOrbitalGroups()
    {
        if (_orbitalGroups.Count == 0 || _inventory == null) return;
        object hand = _inventory.GetEquippedInstance(Dipan.Inventory.EquipSlot.Weapon);
        object standby = _inventory.GetStandbyWeaponStack().Inst;
        for (int i = _orbitalGroups.Count - 1; i >= 0; i--)
        {
            object owner = _orbitalGroups[i].Owner;
            if (ReferenceEquals(owner, OverrideOrbitalOwner)) continue;
            if (hand != null && ReferenceEquals(owner, hand)) continue;
            if (standby != null && ReferenceEquals(owner, standby)) continue;
            DestroyOrbitalGroup(_orbitalGroups[i]);
            _orbitalGroups.RemoveAt(i);
        }
    }

    // ── 雷射光束：按住維持一組（依 SpreadCount 扇形）光束，每幀更新砲口與瞄準 ──
    // 持續型武器（雷射/佛光）的耗魔：啟動瞬間扣一次、之後每秒扣一次。回傳 false = 魔力耗盡（呼叫端應停止/銷毀）。
    private bool DrainContinuousMana(WeaponData weapon, bool justStarted)
    {
        if (_stats == null || weapon == null) return true;
        if (justStarted)
        {
            _contManaTimer = 0f;
            bool ok = _stats.TrySpendMana(weapon.ManaCost);
            if (ok && _statusAttacker != null) _statusAttacker.NotifyFire();   // 持續型：開始放＋之後每秒扣魔各算一次「發射」
            return ok;
        }
        _contManaTimer += Time.deltaTime;
        while (_contManaTimer >= 1f)
        {
            _contManaTimer -= 1f;
            if (!_stats.TrySpendMana(weapon.ManaCost)) return false;
            if (_statusAttacker != null) _statusAttacker.NotifyFire();
        }
        return true;
    }

    private void UpdateLaser(WeaponData weapon, bool firing)
    {
        if (!firing)
        {
            if (_activeBeams.Count > 0) ClearActiveBeams();
            return;
        }

        Vector3 mousePos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        mousePos.z = 0f;
        Vector2 origin = MuzzleWorldPos;
        Vector2 baseDir = (Vector2)mousePos - origin;
        baseDir = baseDir.sqrMagnitude > 0.0001f ? baseDir.normalized : Vector2.right;
        float baseAngle = Mathf.Atan2(baseDir.y, baseDir.x) * Mathf.Rad2Deg;

        if (_activeBeams.Count == 0)
        {
            // 魔力：啟動雷射先扣一次；不夠就不開光束
            if (!DrainContinuousMana(weapon, true)) return;
            SpawnLaserBeams(weapon);
            // 發射特效：雷射在按下瞬間播一次砲口特效（持續光束不每幀重播）
            TrySpawnFireEffect(weapon, baseDir);
        }
        else if (!DrainContinuousMana(weapon, false))
        {
            // 魔力耗盡：關閉光束
            ClearActiveBeams();
            return;
        }

        for (int i = 0; i < _activeBeams.Count; i++)
        {
            LaserBeam beam = _activeBeams[i];
            if (beam == null) continue;
            float ang = (baseAngle + _beamAngleOffsets[i]) * Mathf.Deg2Rad;
            beam.Origin = origin;
            beam.AimDirection = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
        }

        // 火焰噴射器：沿光束路徑維護一排循環火焰 Vfx（跟著光束掃）
        if (weapon.TrailEffectID > 0)
            UpdateFlameColumn(weapon);
    }

    // ── 火焰噴射器：把火焰 Vfx 沿所有光束路徑、每隔 TrailStep 鋪一根，每幀重新定位（跟著掃）──
    // 火焰 Vfx 用 Loop=1 + Duration=-1（無限循環），生死由本方法/ClearActiveBeams 管理。
    private void UpdateFlameColumn(WeaponData weapon)
    {
        if (_vfxManager == null || weapon.TrailEffectID <= 0) return;

        float step = (weapon.Recipe != null && weapon.Recipe.Data != null && weapon.Recipe.Data.TrailStep > 0f)
            ? weapon.Recipe.Data.TrailStep : 0.5f;

        // 1) 收集所有光束路徑上、每隔 step 的火焰位置
        _flamePosBuffer.Clear();
        for (int b = 0; b < _activeBeams.Count; b++)
        {
            if (_activeBeams[b] != null)
                SampleAlongPath(_activeBeams[b].Points, step, _flamePosBuffer);
        }

        int need = _flamePosBuffer.Count;

        // 2) 移除多餘的火焰
        while (_flameVfx.Count > need)
        {
            int last = _flameVfx.Count - 1;
            if (_flameVfx[last] != null) Destroy(_flameVfx[last]);
            _flameVfx.RemoveAt(last);
        }

        // 3) 重用現有火焰（重新定位）、不足則補生
        for (int i = 0; i < need; i++)
        {
            if (i < _flameVfx.Count && _flameVfx[i] != null)
            {
                _flameVfx[i].transform.position = _flamePosBuffer[i];
            }
            else
            {
                VfxInstance inst = _vfxManager.Spawn(weapon.TrailEffectID, _flamePosBuffer[i], 0f);
                GameObject go = (inst != null) ? inst.gameObject : null;
                if (i < _flameVfx.Count) _flameVfx[i] = go;
                else _flameVfx.Add(go);
            }
        }
    }

    // 沿折線路徑每隔 step 取樣一個點。供火焰柱沿光束鋪設用。
    // 第一根從砲口前方 step 處開始（不放在砲口/角色身上，避免第一顆火焰被壓在角色身下）。
    // 註：這只影響火焰「視覺」位置；命中判定由 LaserBeam 的 CircleCast + 砲口 OverlapCircle 處理，貼身怪照樣打得到。
    private static void SampleAlongPath(System.Collections.Generic.IReadOnlyList<Vector2> points, float step, List<Vector2> outPositions)
    {
        if (points == null || points.Count < 2 || step <= 0f) return;
        float nextAt = step;   // 跳過起點(角色位置)，第一根火焰在前方 step 處
        float cum = 0f;
        for (int s = 0; s < points.Count - 1; s++)
        {
            Vector2 a = points[s], b = points[s + 1];
            float segLen = Vector2.Distance(a, b);
            if (segLen < 1e-5f) continue;
            Vector2 dir = (b - a) / segLen;
            float segEnd = cum + segLen;
            while (nextAt <= segEnd)
            {
                outPositions.Add(a + dir * (nextAt - cum));
                nextAt += step;
            }
            cum = segEnd;
        }
    }

    private void ClearActiveFlames()
    {
        for (int i = 0; i < _flameVfx.Count; i++)
            if (_flameVfx[i] != null) Destroy(_flameVfx[i]);
        _flameVfx.Clear();
    }

    private void SpawnLaserBeams(WeaponData weapon)
    {
        ProjectileData recipe = weapon.Recipe.Data;
        int count = Mathf.Max(1, recipe.SplitCount);
        float totalSpread = recipe.SpreadAngle;

        LayerMask collisionMask = EnvLayer | EnemyLayer;
        LayerMask pierceableLayers = ResolvePierceableLayers(weapon.Recipe);
        LayerMask nonBounceLayers = ResolveNonBounceLayers(weapon.Recipe.BounceTarget);

        float width = weapon.BeamWidth * PlayerScale;
        WeaponData firedWeapon = weapon;

        _activeBeamWeapon = weapon;
        _beamAngleOffsets.Clear();

        Vector2 origin = MuzzleWorldPos;
        for (int i = 0; i < count; i++)
        {
            float offset = 0f;
            if (count > 1)
            {
                float t = (float)i / (count - 1);
                offset = -totalSpread * 0.5f + totalSpread * t;
            }
            _beamAngleOffsets.Add(offset);

            LaserBeam beam = BallisticsEngine.SpawnBeam(
                recipe, origin, Vector2.right,
                collisionMask, pierceableLayers, nonBounceLayers,
                width, (b, hits) => HandleBeamTick(firedWeapon, b, hits));
            // 環境命中(牆/可破壞地上物)走獨立回呼：只用來扣可破壞物的血，不在牆上噴擊中特效/分裂
            if (beam != null)
            {
                beam.OnBeamEnvironmentTick = (b, envHits) => HandleBeamEnvironment(firedWeapon, envHits);
                // 外觀：TrailEffectID > 0 = 火焰噴射器模式（沿路徑鋪火焰 Vfx，見 UpdateFlameColumn），不畫光束；
                // 其餘依武器 BeamFxID 掛一條 BeamVisual，LateUpdate 讀 beam.Points（2026-11-18，readme/DIPAN_VFX.md §4d）。
                if (weapon.TrailEffectID <= 0)
                {
                    if (!string.IsNullOrEmpty(weapon.LaserStyle))
                    {
                        // 黑色雷射（武器表 LaserStyle，2026-12-08 死氣波）：BeamVisual 是加色畫不出黑，改用 DeathBeamVisual
                        var dv = DeathBeamVisual.Create(weapon.LaserStyle, width);
                        dv.Track(beam.Points);
                        _deathBeamVisuals.Add(dv);
                    }
                    else
                    {
                        var visual = BeamVisual.Create(weapon.BeamFxID, width);
                        visual.Track(beam.Points);
                        _beamVisuals.Add(visual);
                    }
                }
            }
            _activeBeams.Add(beam);
        }
    }

    private void ClearActiveBeams()
    {
        for (int i = 0; i < _activeBeams.Count; i++)
            if (_activeBeams[i] != null) Destroy(_activeBeams[i].gameObject);
        _activeBeams.Clear();
        // 外觀不立刻消失：照 BeamFxTable 的 FadeTime 淡出後自毀（它只讀自己複製的最後一份路徑，光束物件沒了也沒關係）
        for (int i = 0; i < _beamVisuals.Count; i++)
            if (_beamVisuals[i] != null) _beamVisuals[i].Stop();
        _beamVisuals.Clear();
        for (int i = 0; i < _deathBeamVisuals.Count; i++)
            if (_deathBeamVisuals[i] != null) _deathBeamVisuals[i].Stop();
        _deathBeamVisuals.Clear();
        _beamAngleOffsets.Clear();
        _activeBeamWeapon = null;
        ClearActiveFlames();   // 火焰噴射器：放開/切武器時一併清掉火焰柱
    }

    // 光束每 DotInterval 秒回報一次當下命中清單 → 在此結算傷害 / 地面特效 / OnHit 分裂
    private void HandleBeamTick(WeaponData firedWeapon, LaserBeam beam, List<LaserBeam.BeamHit> hits)
    {
        if (firedWeapon == null) return;

        for (int i = 0; i < hits.Count; i++)
        {
            GameObject target = hits[i].Target;
            if (target == null) continue;
            Vector2 point = hits[i].Point;

            int hitLayerBit = 1 << target.layer;
            bool hitEnemy = (hitLayerBit & EnemyLayer.value) != 0;
            bool hitEnv = (hitLayerBit & EnvLayer.value) != 0;

            // 統一傷害（怪物 + 可破壞地上物若混在 _hits 中）；無敵時間由各自 TakeDamage 內部處理
            Vector2 hitDir = ((Vector2)target.transform.position - (Vector2)transform.position).normalized;
            ApplyDamage(target, GmWeapons.DamageAgainst(firedWeapon, target), hitDir);
            if (TargetDodged(target)) continue;   // 被打的瞬間閃開了：不噴擊中特效／不分裂（見 HandleBulletHit）

            TryTriggerGroundEffect(firedWeapon.Recipe, point, hitEnemy, hitEnv, false);
            TrySpawnHitEffect(firedWeapon, point, hitEnemy);
            TrySpawnBeamSplit(firedWeapon, point);
        }
    }

    // 雷射的環境命中回呼：對可破壞地上物扣血（每 DotInterval tick 一次），不噴擊中特效/不分裂
    private void HandleBeamEnvironment(WeaponData firedWeapon, List<LaserBeam.BeamHit> envHits)
    {
        if (firedWeapon == null || envHits == null) return;
        for (int i = 0; i < envHits.Count; i++)
        {
            GameObject target = envHits[i].Target;
            if (target == null) continue;
            Vector2 dir = (envHits[i].Point - (Vector2)transform.position).normalized;
            ApplyDamage(target, GmWeapons.DamageAgainst(firedWeapon, target), dir);
        }
    }

    // 統一傷害入口：所有武器命中都走中央 CombatSystem（玩家加成 → 目標減傷 → 結算）。
    // 來源 = 玩家本身（讓玩家的傷害加成生效）；牆等無 IDamageable 者由 CombatSystem 自動略過。見 readme/COMBAT.md
    readonly List<OverheadDrop.Target> _overheadTargets = new List<OverheadDrop.Target>();   // 頭頂投彈每發重用的目標清單（OverheadDrop.Cast 內部只讀、不留參照）
    /// <summary>骨牢的候選名單（重用，避免每次施放都配置）。</summary>
    readonly System.Collections.Generic.List<MonsterController> _cageCandidates
        = new System.Collections.Generic.List<MonsterController>();

    /// <summary>
    /// 從半徑內隨機挑一隻可以關的怪；沒有就回 null。
    ///
    /// <para>⚠ **不用 <c>Physics2D.OverlapCircle</c>**：專案全域 <c>queriesStartInColliders = false</c>，
    /// 它會略過「重疊在查詢起點」的 collider，貼身的怪反而抓不到（見 PROBLEMS <b>B7</b>）。
    /// 走 <c>MonsterController.Active</c> 登記表才是這個專案的正解。</para>
    ///
    /// <para>排除自己的召喚物（PlayerAlly）與中立（NPC）——關住自家友軍或村民都只會讓人困惑。</para>
    ///
    /// <para>⚠ **只挑畫面內看得到的**（作者 2026-09-23 拍板）：半徑內隨機本身沒錯，但玩家看不到
    /// 畫面外發生了什麼——按下去沒反應，等於這一發是白放的。實測時就是隨機挑中了畫面外的巨劍兵，
    /// 看起來像「骨牢對不準畫面上那隻怪」，其實是關在另一隻身上。</para>
    /// </summary>
    private MonsterController PickCageVictim(float radius)
    {
        Vector2 origin = transform.position;   // 判定對齊碰撞而不是腳底（PROBLEMS B13）
        float r2 = radius * radius;
        var cam = Camera.main;

        _cageCandidates.Clear();
        var all = MonsterController.Active;
        for (int i = 0; i < all.Count; i++)
        {
            var m = all[i];
            if (m == null || m.IsDead) continue;
            if (!m.Controllable || m.Caged) continue;
            if (m.Faction == MonsterFaction.PlayerAlly || m.Faction == MonsterFaction.Neutral) continue;
            if (((Vector2)m.transform.position - origin).sqrMagnitude > r2) continue;
            if (!IsOnScreen(cam, m)) continue;
            _cageCandidates.Add(m);
        }
        if (_cageCandidates.Count == 0) return null;
        return _cageCandidates[Random.Range(0, _cageCandidates.Count)];
    }

    /// <summary>
    /// 這隻怪現在看得到嗎（視埠內，四周留一點邊免得挑到只露半個身體的）。
    /// 取不到相機時一律回 true——寧可放行也不要讓武器整個放不出來。
    /// </summary>
    private static bool IsOnScreen(Camera cam, MonsterController m)
    {
        if (cam == null || m == null) return true;
        const float Margin = 0.04f;   // 視埠比例；約是畫面寬/高的 4%
        Vector3 vp = cam.WorldToViewportPoint(m.BodyCenterWorldPos);
        if (vp.z < 0f) return false;  // 在相機後面
        return vp.x >= Margin && vp.x <= 1f - Margin
            && vp.y >= Margin && vp.y <= 1f - Margin;
    }

    /// <summary>目標是否處在「打不到」的虛體狀態（血霧、閃避…）。命中結算之後再問：受擊攔截會在 TakeDamage 裡把目標切成虛體。</summary>
    private static bool TargetDodged(GameObject target)
    {
        if (target == null) return false;
        var mc = target.GetComponentInParent<MonsterController>();
        return mc != null && mc.IsUntargetable;
    }

    private void ApplyDamage(GameObject target, float damage, Vector2 hitDir)
    {
        CombatSystem.Apply(gameObject, target, damage, hitDir);
    }

    // OnHit 分裂：在命中點依 SpreadCount/SpreadAngle 射出 SubRecipeID 子彈（節流已綁在 DotInterval tick）
    private void TrySpawnBeamSplit(WeaponData firedWeapon, Vector2 point)
    {
        RecipeEntry recipe = firedWeapon.Recipe;
        if (recipe == null) return;
        ProjectileData data = recipe.Data;
        if (data == null || !data.HasSplit || data.Timing != SplitTiming.OnHit || data.SubProjectileData == null)
            return;
        if (firedWeapon.BulletPrefab == null) return;

        int count = Mathf.Max(1, data.SplitCount);
        float totalSpread = data.SpreadAngle;
        Vector2 baseDir = point - (Vector2)transform.position;
        baseDir = baseDir.sqrMagnitude > 0.0001f ? baseDir.normalized : Vector2.right;
        float baseAngle = Mathf.Atan2(baseDir.y, baseDir.x) * Mathf.Rad2Deg;

        ProjectileData sub = data.SubProjectileData;
        GameObject prefab = firedWeapon.BulletPrefab;
        LayerMask collisionMask = EnvLayer | EnemyLayer;
        LayerMask pierceableLayers = EnemyLayer;
        LayerMask nonBounceLayers = EnvLayer | EnemyLayer;
        Vector3 scale = prefab.transform.localScale * PlayerScale * firedWeapon.BulletScale;
        WeaponData fw = firedWeapon;

        for (int i = 0; i < count; i++)
        {
            float ang = baseAngle;
            if (count > 1)
            {
                float t = (float)i / (count - 1);
                ang = baseAngle - totalSpread * 0.5f + totalSpread * t;
            }
            float r = ang * Mathf.Deg2Rad;
            Vector2 dir = new Vector2(Mathf.Cos(r), Mathf.Sin(r));

            BulletInstance sb = BallisticsEngine.Spawn(sub, prefab, point, dir,
                collisionMask, pierceableLayers, nonBounceLayers,
                (b, t2, h) => HandleBulletHit(fw, b, t2, h),
                fw.WeaponSprite, fw.SpriteAngleOffset, scale, fw.WeaponSprites, fw.AnimFPS,
                flipYWhenMovingLeft: fw.FlipYWhenLeft, homingLayers: EnemyLayer,
                wallLayers: EnvLayer, slideAngle: WeaponCastService.SlideAngleFor(fw.Recipe, sub), sweepBreakables: true);
            WeaponCastService.AttachFlame(fw, sb, PlayerScale);
        }
    }

    private void ShootParabolic(WeaponData weapon, ProjectileData recipe)
    {
        Vector2 mouseTarget = AimWorldPoint();   // 連擊中鎖落點
        // 保險：滑鼠世界座標偶爾會是 NaN/Inf（滑鼠在視窗外、相機該幀尚未就緒等）→ 會讓拋物線落點與速度變 NaN、
        // 進而每幀狂洗「transform.position ... is not valid」。異常就退回「玩家前方一格」，讓這發仍打得出去。
        if (float.IsNaN(mouseTarget.x) || float.IsNaN(mouseTarget.y) ||
            float.IsInfinity(mouseTarget.x) || float.IsInfinity(mouseTarget.y))
        {
            mouseTarget = (Vector2)transform.position + Vector2.right;
        }

        int count = Mathf.Max(1, recipe.SplitCount);
        float totalSpreadDeg = recipe.SpreadAngle;
        float scatterRadius = Mathf.Max(0f, recipe.LandingScatterRadius);
        float[] lanes = ParallelOffsets(weapon.Recipe, count);   // 平行彈：落點沿垂直於射向並排

        LaunchSource launchSrc = weapon.Recipe.LaunchSource;

        // 扇形目標永遠以「玩家 → 滑鼠」為基準，即使 LaunchSource = Offscreen 也以玩家視角來分扇形
        Vector2 fanReference = MuzzleWorldPos;   // 出手點
        Vector2 baseDir = mouseTarget - fanReference;
        float distance = baseDir.magnitude;
        if (distance < 0.0001f)
        {
            baseDir = Vector2.right;
            distance = 1f;
        }
        else
        {
            baseDir = baseDir.normalized;
        }
        float baseAngleDeg = Mathf.Atan2(baseDir.y, baseDir.x) * Mathf.Rad2Deg;

        LayerMask collisionMask = EnvLayer | EnemyLayer;
        LayerMask pierceableLayers = 0;
        LayerMask nonBounceLayers = 0;
        Vector3 bulletScale = weapon.BulletPrefab.transform.localScale * PlayerScale * weapon.BulletScale;

        Vector2 basePerp = new Vector2(-baseDir.y, baseDir.x);
        RecipeEntry recipeEntry = weapon.Recipe;
        LandingArea landingArea = recipeEntry.LandingArea;   // 2026-12-10：Screen＝畫面內隨機、MouseRect＝滑鼠矩形內隨機（慾望地獄）
        bool randomLanding = landingArea != LandingArea.Mouse;
        Rect landingRect = landingArea == LandingArea.MouseRect ? MouseLandingRect(mouseTarget, recipeEntry) : ViewRect(ParabolicScreenInset);
        int sides = launchSrc == LaunchSource.OffscreenEachSide ? 4 : 1;        // 上下左右四邊各丟一份
        for (int side = 0; side < sides; side++)
        for (int li = 0; li < lanes.Length; li++)
        for (int i = 0; i < count; i++)
        {
            // 落點隨機誤差（圓盤內均勻分布）
            Vector2 scatter = scatterRadius > 0f ? (Vector2)Random.insideUnitCircle * scatterRadius : Vector2.zero;
            Vector2 finalTarget;
            if (randomLanding)
            {
                // 範圍內隨機一點（不排扇形）；只落在怪走得到的地方，整個範圍抽不到就不丟這一顆（作者：丟進牆裡一定打不到怪）
                if (!TryRandomWalkablePoint(landingRect, out finalTarget)) continue;
                finalTarget += scatter;
            }
            else
            {
                // 計算扇形角度
                float angleDeg = baseAngleDeg;
                if (count > 1)
                {
                    float t = (float)i / (count - 1);
                    angleDeg = baseAngleDeg - totalSpreadDeg * 0.5f + totalSpreadDeg * t;
                }
                float rad = angleDeg * Mathf.Deg2Rad;
                Vector2 spreadDir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
                Vector2 spreadTarget = fanReference + spreadDir * distance + basePerp * lanes[li];
                finalTarget = spreadTarget + scatter;
            }

            // 起點：Player 共用玩家位置；Offscreen 每顆都重抽一個視野外的隨機點；OffscreenEachSide 從第 side 邊的畫面外
            Vector2 startPos = launchSrc == LaunchSource.Offscreen ? ResolveParabolicStartPos(LaunchSource.Offscreen, finalTarget)
                             : launchSrc == LaunchSource.OffscreenEachSide ? OffscreenStartOnSide(side)
                             : fanReference;

            SpawnParabolicBomb(weapon, recipe, startPos, finalTarget, collisionMask, pierceableLayers, nonBounceLayers, bulletScale);
        }
    }

    /// <summary>LandingArea=Screen 的落點離畫面邊緣至少留這麼多（世界單位），炸開的煙與地面圈才不會整個在畫面外。</summary>
    private const float ParabolicScreenInset = 1.2f;

    /// <summary>
    /// 生一顆拋物線炸彈（2026-12-10 從 ShootParabolic 拆出來）。
    /// 配方有 <c>GroundEffectPool</c> 時這顆各自抽一個地面特效：那一列的 <c>BulletTint</c> 染子彈、落地時放那一列、並炸它的 <c>LandBurstID</c>
    /// （慾望地獄：粉紅＝緩速、深紅＝暈眩、紫＝中毒，見 readme/GROUND_EFFECT.md〈隨機池〉）。
    /// </summary>
    private void SpawnParabolicBomb(WeaponData weapon, ProjectileData recipe, Vector2 startPos, Vector2 finalTarget,
                                    LayerMask collisionMask, LayerMask pierceableLayers, LayerMask nonBounceLayers, Vector3 bulletScale)
    {
        WeaponData firedWeapon = weapon;
        RecipeEntry re = weapon.Recipe;

        // 這顆抽到的地面特效（沒有隨機池＝照配方 GroundEffectID，由落地時的 TryTriggerGroundEffect 處理）
        int poolGeId = 0;
        GroundEffectData variant = null;
        if (re.GroundEffectPool != null && re.GroundEffectPool.Length > 0)
        {
            poolGeId = re.GroundEffectPool[Random.Range(0, re.GroundEffectPool.Length)];
            if (_groundEffectManager != null && poolGeId > 0) variant = _groundEffectManager.GetEffect(poolGeId);
        }

        Vector2 fireDir = finalTarget - startPos;
        fireDir = (fireDir.sqrMagnitude < 0.0001f) ? Vector2.right : fireDir.normalized;

        BulletInstance bullet = BallisticsEngine.Spawn(recipe, weapon.BulletPrefab, startPos, fireDir,
            collisionMask, pierceableLayers, nonBounceLayers,
            null, // 拋物線不走 OnHit 流程
            weapon.WeaponSprite, weapon.SpriteAngleOffset, bulletScale, weapon.WeaponSprites, weapon.AnimFPS,
            (b, pos) => TrySpawnTrailEffect(firedWeapon, pos, b), flipYWhenMovingLeft: weapon.FlipYWhenLeft);

        if (bullet == null) return;
        WeaponCastService.AttachFlame(firedWeapon, bullet, PlayerScale);

        // 換圖／染色：抽到的那一列有 BulletSprite 就換成那張（三色各一張，只換核心顏色）；有 BulletTint 再乘顏色（SpriteRenderer.color 是乘法）
        if (variant != null && bullet.TryGetComponent<SpriteRenderer>(out var bulletSr))
        {
            if (variant.BulletSprite != null) bulletSr.sprite = variant.BulletSprite;
            if (variant.HasBulletTint) bulletSr.color = variant.BulletTint;
        }

        float jitter = re.FlightTimeJitter;
        float timeScale = jitter > 0f ? Random.Range(1f - jitter, 1f + jitter) : 1f;
        foreach (var b in bullet.GetBehaviors())
        {
            if (b is ParabolicBehavior parabolic)
            {
                parabolic.Initialize(startPos, finalTarget, timeScale);
                break;
            }
        }

        bullet.OnGroundLanded += (b, landPos) => HandleParabolicLanded(firedWeapon, b, landPos, poolGeId, variant);
    }

    /// <summary>目前鏡頭看得到的範圍，四邊各內縮 <paramref name="inset"/>（太小的畫面就不內縮）。沒有鏡頭時退回玩家身邊 8×8。</summary>
    private Rect ViewRect(float inset)
    {
        Camera cam = Camera.main;
        if (cam == null) return new Rect((Vector2)transform.position - Vector2.one * 4f, Vector2.one * 8f);
        float halfH = cam.orthographicSize;
        float halfW = halfH * cam.aspect;
        float ix = Mathf.Min(inset, halfW * 0.5f), iy = Mathf.Min(inset, halfH * 0.5f);
        Vector2 c = cam.transform.position;
        return Rect.MinMaxRect(c.x - halfW + ix, c.y - halfH + iy, c.x + halfW - ix, c.y + halfH - iy);
    }

    /// <summary>
    /// LandingArea=MouseRect 的落點矩形（2026-12-10，慾望地獄）：以滑鼠點為中心，寬＝螢幕寬 × <c>LandingRectSize</c>、高＝螢幕高 × 同一個比例，
    /// 再乘廣角放大倍率（<see cref="RecipeEntry.LandingRectScale"/>：每 +10° 矩形 +10%）。
    /// </summary>
    private Rect MouseLandingRect(Vector2 center, RecipeEntry recipe)
    {
        Camera cam = Camera.main;
        float halfH = cam != null ? cam.orthographicSize : 5f;
        float halfW = cam != null ? halfH * cam.aspect : halfH * 16f / 9f;
        float k = recipe.LandingRectSize * recipe.LandingRectScale;
        Vector2 half = new Vector2(halfW * k, halfH * k);   // 全寬 2·halfW × k 的一半
        return new Rect(center - half, half * 2f);
    }

    /// <summary>矩形內最多試這麼多次找一個走得到的點（同一發每顆各自找）。</summary>
    private const int LandingTries = 16;

    /// <summary>
    /// 在 <paramref name="area"/> 內隨機找一個**怪物走得到**的點（<see cref="MapNavGrid.IsWalkableWorld"/>：牆、水、家具都算不可走）。
    /// 試 <see cref="LandingTries"/> 次都落在不可走的地方就回 false（呼叫端不丟這顆）。沒建尋徑格（單場景測試）時一律算可走。
    /// </summary>
    private bool TryRandomWalkablePoint(Rect area, out Vector2 point)
    {
        MapNavGrid grid = MapNavGrid.Instance;
        for (int t = 0; t < LandingTries; t++)
        {
            point = new Vector2(Random.Range(area.xMin, area.xMax), Random.Range(area.yMin, area.yMax));
            if (grid == null || grid.IsWalkableWorld(point)) return true;
        }
        point = area.center;
        return false;
    }

    /// <summary>
    /// 畫面外某一邊的隨機起點（0 上、1 下、2 左、3 右）：沿著那一邊在中段 80% 內隨機，再往外推 1 單位。
    /// LaunchSource=OffscreenEachSide 用（上下左右各丟一份）。
    /// </summary>
    private Vector2 OffscreenStartOnSide(int side)
    {
        Camera cam = Camera.main;
        if (cam == null) return (Vector2)transform.position;
        float halfH = cam.orthographicSize;
        float halfW = halfH * cam.aspect;
        Vector2 c = cam.transform.position;
        const float margin = 1f;
        float u = Random.Range(-0.8f, 0.8f);
        switch (side & 3)
        {
            case 0:  return new Vector2(c.x + u * halfW, c.y + halfH + margin);   // 上
            case 1:  return new Vector2(c.x + u * halfW, c.y - halfH - margin);   // 下
            case 2:  return new Vector2(c.x - halfW - margin, c.y + u * halfH);   // 左
            default: return new Vector2(c.x + halfW + margin, c.y + u * halfH);   // 右
        }
    }

    private Vector2 ResolveParabolicStartPos(LaunchSource source, Vector2 targetPos)
    {
        if (source != LaunchSource.Offscreen)
            return (Vector2)transform.position;

        Camera cam = Camera.main;
        if (cam == null) return (Vector2)transform.position;

        // 攝影機視野邊界（orthographic）
        float halfH = cam.orthographicSize;
        float halfW = halfH * cam.aspect;
        Vector2 camCenter = (Vector2)cam.transform.position;

        // 隨機方向，從攝影機中心射出，找出射線出視野的距離 + 1 單位緩衝
        float angle = Random.Range(0f, Mathf.PI * 2f);
        Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));

        const float kEpsilon = 1e-4f;
        float tX = halfW / Mathf.Max(kEpsilon, Mathf.Abs(dir.x));
        float tY = halfH / Mathf.Max(kEpsilon, Mathf.Abs(dir.y));
        float t = Mathf.Min(tX, tY) + 1f; // +1 單位讓起點明確在視野外

        return camCenter + dir * t;
    }

    private void ShootOrbital(WeaponData weapon, ProjectileData recipe)
    {
        // 只換掉「這一把武器」自己的那組；另一把武器放的環繞彈留著（雙武器並存）。
        object owner = CurrentOrbitalOwner();
        ClearOrbitalGroup(owner);
        var group = new OrbitalGroup { Owner = owner };

        int count = recipe.OrbitalCount;
        float radius = recipe.OrbitalRadius;

        LayerMask collisionMask = EnvLayer | EnemyLayer;
        LayerMask pierceableLayers = ResolvePierceableLayers(weapon.Recipe);
        LayerMask nonBounceLayers = ResolveNonBounceLayers(weapon.Recipe.BounceTarget);
        Vector3 bulletScale = weapon.BulletPrefab.transform.localScale * PlayerScale * weapon.BulletScale;
        WeaponData firedWeapon = weapon;

        for (int i = 0; i < count; i++)
        {
            float angle = i * (2f * Mathf.PI / count);
            Vector2 offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
            Vector2 spawnPos = MuzzleWorldPos + offset;   // 環繞圈繞身體中心，不繞腳
            Vector2 tangent = new Vector2(-Mathf.Sin(angle), Mathf.Cos(angle));

            BulletInstance bullet = BallisticsEngine.Spawn(recipe, weapon.BulletPrefab, spawnPos, tangent,
                collisionMask, pierceableLayers, nonBounceLayers,
                (b, t, h) => HandleBulletHit(firedWeapon, b, t, h),
                weapon.WeaponSprite, weapon.SpriteAngleOffset, bulletScale, weapon.WeaponSprites, weapon.AnimFPS,
                (b, pos) => TrySpawnTrailEffect(firedWeapon, pos, b), flipYWhenMovingLeft: weapon.FlipYWhenLeft,
                wallLayers: EnvLayer, sweepBreakables: true);   // 環繞：位置由繞圈決定，不滑

            if (bullet != null)
            {
                WeaponCastService.AttachFlame(firedWeapon, bullet, PlayerScale);
                // 個別子彈不依 LifeTime 自動銷毀，改由 PlayerController 群組到期統一銷毀
                bullet.LifeTime = -1f;
                group.Bullets.Add(bullet);
                foreach (var b in bullet.GetBehaviors())
                {
                    if (b is OrbitalBehavior orbital)
                    {
                        orbital.Initialize(transform, angle);
                        break;
                    }
                }
            }
        }

        if (group.Bullets.Count > 0)
        {
            group.ExpireTime = recipe.LifeTime >= 0f ? Time.time + recipe.LifeTime : -1f;
            _orbitalGroups.Add(group);
        }
    }

    // ── 連鎖閃電：吃配方的散射（SpreadCount/SpreadAngle）→ 一發射出多道扇形分布的連鎖，每道各自獨立連鎖 ──
    // 目標搜尋與傷害全在主遊戲側（守住「彈道系統不算傷害」邊界）；外觀走 DipanVfx 的 BeamVisual.Flash。
    private void ShootChain(WeaponData weapon, ProjectileData recipe)
    {
        Vector2 origin = MuzzleWorldPos;   // 出手點
        Vector2 baseDir = AimDirectionToMouse();   // 連擊中鎖方向
        float baseAngle = Mathf.Atan2(baseDir.y, baseDir.x) * Mathf.Rad2Deg;

        int count = Mathf.Max(1, recipe.SplitCount);   // 散射道數（= SpreadCount 欄）
        float totalSpread = recipe.SpreadAngle;        // 扇形總角度（= SpreadAngle 欄）

        for (int i = 0; i < count; i++)
        {
            float ang = baseAngle;
            if (count > 1)
            {
                float t = (float)i / (count - 1);
                ang = baseAngle - totalSpread * 0.5f + totalSpread * t;
            }
            float rad = ang * Mathf.Deg2Rad;
            Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
            CastOneChain(weapon, recipe, origin, dir);
        }
    }

    // 放一道連鎖閃電：朝 dir 找首節點（AimConeAngle > 0 時用扇形錐 aim-assist）→ 逐跳 → 結算傷害 → 畫鋸齒折線。
    private void CastOneChain(WeaponData weapon, ProjectileData recipe, Vector2 origin, Vector2 dir)
    {
        float reach = recipe.BeamRange;                       // 第一段射程（Range 欄）
        float aimR = Mathf.Max(0.1f, weapon.BeamWidth * 0.5f); // 第一段瞄準容差半徑
        int envMask = EnvLayer.value;        // 環境：牆（不可破壞、擋路）+ 可破壞地上物（有 IDamageable）
        int enemyMask = EnemyLayer.value;
        int damageableMask = enemyMask | envMask; // 連鎖搜尋對象：怪 + 可破壞地上物（牆會被 IDamageable 過濾掉）

        // 連鎖飛劍（2026-12-07，誅魔之刃）：武器表 ChainBladeStyle 有填 ⇒ 不瞬發，改成劍本身飛到每一隻才結算、路徑留黑色閃電（ChainBladeStrike）。
        // 規則欄位全部沿用連鎖閃電（跳數／每跳半徑／首目標錐形鎖定／首段射程），連鎖珠、遠射珠照樣有效。樣式不認得或資源缺 → 退回下面的瞬發閃電。
        if (!string.IsNullOrEmpty(weapon.ChainBladeStyle) && TryLaunchChainBlade(weapon, recipe, origin, dir, reach, aimR, enemyMask, envMask))
            return;

        var hitSet = new HashSet<int>();   // 首目標搜尋的排除集（此處為空）
        Transform firstTarget = null;

        // 首目標自動鎖定(aim-assist)：閃電瞬發、不會飛行轉彎，所以用「錐形鎖定」取代追蹤。
        // AimConeAngle > 0 時首段不必正好瞄到，改鎖定「以 dir 為軸、半角 = AimConeAngle(上限180) 的扇形錐內、reach 內、最近」的目標。
        // 180 = 錐張滿一圈 = 鎖最近任意方向的目標。（目前不檢查中間有沒有牆遮擋，之後可加。）
        if (weapon.Recipe.AimConeAngle > 0f)
        {
            float coneHalf = Mathf.Min(180f, weapon.Recipe.AimConeAngle);
            firstTarget = FindNearestInCone(origin, reach, dir, coneHalf, hitSet, damageableMask);
        }

        // 非追蹤（或追蹤沒鎖到）：朝 dir 直線找第一個目標，環境(牆/家具)會擋住前進；純牆則無首節點。
        if (firstTarget == null)
        {
            RaycastHit2D env = Physics2D.Raycast(origin, dir, reach, envMask);
            float maxDist = (env.collider != null) ? env.distance : reach;
            RaycastHit2D enemyHit = Physics2D.CircleCast(origin, aimR, dir, maxDist, enemyMask);

            if (enemyHit.collider != null && (env.collider == null || enemyHit.distance <= env.distance))
                firstTarget = enemyHit.collider.transform;
            else if (env.collider != null && env.collider.GetComponent<IDamageable>() != null)
                firstTarget = env.collider.transform;   // 擋路的可破壞家具（牆沒有 IDamageable，不會進來）

            // 貼身目標補抓：queriesStartInColliders=false 會略過重疊在起點的目標（同雷射的陷阱）
            if (firstTarget == null)
                firstTarget = FindNearestDamageable(origin, aimR, hitSet, damageableMask);
        }

        if (firstTarget != null)
        {
            // 連鎖行為參數用本武器自己的配方（ChainCount/ChainRadius）
            RunChain(weapon, origin, firstTarget, weapon.Recipe.ChainCount, weapon.Recipe.ChainRadius);
        }
        else
        {
            // 沒命中任何目標：畫一道到牆/射程末端的閃電（純視覺，讓玩家看到有發射出去）
            RaycastHit2D w = Physics2D.Raycast(origin, dir, reach, envMask);
            float md = (w.collider != null) ? w.distance : reach;
            _chainPathBuffer.Clear();
            _chainPathBuffer.Add(origin);
            _chainPathBuffer.Add(origin + dir * md);
            BeamVisual.Flash(weapon.BeamFxID, _chainPathBuffer, weapon.BeamWidth * PlayerScale, ChainFlashDuration);
        }
    }

    // 連鎖飛劍：首目標錐形鎖定（同閃電的 AimConeAngle）→ 交給 ChainBladeStrike 飛；命中時這裡結算傷害與擊中特效（同 RunChain）。
    private bool TryLaunchChainBlade(WeaponData weapon, ProjectileData recipe, Vector2 origin, Vector2 dir,
                                     float reach, float aimR, int enemyMask, int envMask)
    {
        Collider2D first = null;
        if (weapon.Recipe.AimConeAngle > 0f)
        {
            float coneHalf = Mathf.Min(180f, weapon.Recipe.AimConeAngle);
            Transform t = FindNearestInCone(origin, reach > 0f ? reach : 12f, dir, coneHalf, new HashSet<int>(), enemyMask | envMask);
            if (t != null) first = t.GetComponent<Collider2D>();
        }
        float size = 1.8f * Mathf.Max(0.05f, weapon.BulletScale);
        WeaponData w = weapon;   // 閉包抓這一把（集氣快照也是獨立的一份）
        return ChainBladeStrike.Launch(new ChainBladeStrike.Context
        {
            Origin = origin,
            Dir = dir,
            FirstTarget = first,
            Speed = recipe.Speed > 0.01f ? recipe.Speed : 15f,
            Reach = reach > 0f ? reach : 12f,
            Jumps = Mathf.Max(0, weapon.Recipe.ChainCount),
            JumpRadius = weapon.Recipe.ChainRadius > 0.01f ? weapon.Recipe.ChainRadius : 4f,
            HitRadius = Mathf.Max(aimR, size * 0.22f),
            Size = size,
            Style = weapon.ChainBladeStyle,
            EnemyMask = enemyMask,
            EnvMask = envMask,
            Owner = gameObject,
            OnHit = (go, hitDir, at) =>
            {
                if (this == null || go == null) return;   // 玩家已被銷毀（換場景）就不結算
                ApplyDamage(go, GmWeapons.DamageAgainst(w, go), hitDir);
                TrySpawnHitEffect(w, at, IsOnEnemyLayer(go), angleDeg: Mathf.Atan2(hitDir.y, hitDir.x) * Mathf.Rad2Deg);
            },
        });
    }

    // 從 firstTarget 起連鎖：逐跳找最近可傷害目標、結算傷害、畫鋸齒折線。
    // startPoint = 折線起點（玩家位置或落雷點）；用本武器 Damage + 外觀，連鎖次數/半徑由呼叫者傳入。
    // 連鎖閃電武器走自己的配方；落雷模式接 SubRecipeID 時，由雷擊在落點呼叫此方法、傳入 sub-recipe 的次數/半徑。
    private void RunChain(WeaponData weapon, Vector2 startPoint, Transform firstTarget, int chainCount, float chainRadius)
    {
        int dmgMask = EnemyLayer.value | EnvLayer.value;
        var targets = new List<Transform>();
        var hitSet = new HashSet<int>();
        targets.Add(firstTarget);
        hitSet.Add(firstTarget.gameObject.GetInstanceID());

        Vector2 from = firstTarget.position;
        for (int j = 0; j < Mathf.Max(0, chainCount); j++)
        {
            Transform next = FindNearestDamageable(from, chainRadius, hitSet, dmgMask);
            if (next == null) break;
            targets.Add(next);
            hitSet.Add(next.gameObject.GetInstanceID());
            from = next.position;
        }

        Vector2 prev = startPoint;
        for (int i = 0; i < targets.Count; i++)
        {
            Vector2 tp = targets[i].position;
            Vector2 hd = (tp - prev).sqrMagnitude > 0.0001f ? (tp - prev).normalized : Vector2.up;
            ApplyDamage(targets[i].gameObject, GmWeapons.DamageAgainst(weapon, targets[i].gameObject), hd);
            TrySpawnHitEffect(weapon, tp, IsOnEnemyLayer(targets[i].gameObject));
            prev = tp;
        }

        _chainPathBuffer.Clear();
        _chainPathBuffer.Add(startPoint);
        for (int i = 0; i < targets.Count; i++) _chainPathBuffer.Add(targets[i].position);
        // 外觀：BeamFxTable 的電弧自己會在節點之間亂竄、每秒重抽（2026-11-18 起不再先把折線打成鋸齒）
        BeamVisual.Flash(weapon.BeamFxID, _chainPathBuffer, weapon.BeamWidth * PlayerScale, ChainFlashDuration);
    }

    // 從一點找「半徑內、不在排除清單、有 IDamageable、最近」的目標（連鎖閃電每一跳的搜尋）。
    // 用 IDamageable 過濾 → 怪物與可破壞地上物都算，純牆（無 IDamageable）被排除、不會浪費跳躍。
    private static Transform FindNearestDamageable(Vector2 from, float radius, HashSet<int> exclude, int mask)
    {
        Collider2D[] cols = Physics2D.OverlapCircleAll(from, radius, mask);
        float best = float.MaxValue;
        Transform bestT = null;
        for (int i = 0; i < cols.Length; i++)
        {
            if (exclude.Contains(cols[i].gameObject.GetInstanceID())) continue;
            if (cols[i].GetComponent<IDamageable>() == null) continue;   // 牆等無 IDamageable 者排除
            float d = ((Vector2)cols[i].transform.position - from).sqrMagnitude;
            if (d < best) { best = d; bestT = cols[i].transform; }
        }
        return bestT;
    }

    // 連鎖閃電的追蹤(aim-assist)：找「以 axisDir 為軸、半角 halfAngleDeg 的扇形錐內、radius 內、有 IDamageable、最近」的目標。
    // halfAngleDeg = 180 → 錐張滿一圈（等於 FindNearestDamageable，鎖最近任意方向）。
    private static Transform FindNearestInCone(Vector2 from, float radius, Vector2 axisDir, float halfAngleDeg, HashSet<int> exclude, int mask)
    {
        Vector2 axis = axisDir.sqrMagnitude > 1e-4f ? axisDir.normalized : Vector2.right;
        float cosHalf = Mathf.Cos(Mathf.Clamp(halfAngleDeg, 0f, 180f) * Mathf.Deg2Rad);
        Collider2D[] cols = Physics2D.OverlapCircleAll(from, radius, mask);
        float best = float.MaxValue;
        Transform bestT = null;
        for (int i = 0; i < cols.Length; i++)
        {
            if (exclude.Contains(cols[i].gameObject.GetInstanceID())) continue;
            if (cols[i].GetComponent<IDamageable>() == null) continue;
            Vector2 to = (Vector2)cols[i].transform.position - from;
            float sqr = to.sqrMagnitude;
            if (sqr < 1e-6f) return cols[i].transform;          // 重疊在原點，直接取
            if (Vector2.Dot(to / Mathf.Sqrt(sqr), axis) < cosHalf) continue; // 不在扇形錐內
            if (sqr < best) { best = sqr; bestT = cols[i].transform; }
        }
        return bestT;
    }

    // ── 落雷模式：從畫面上緣外劈下到滑鼠所在點，落地以 AreaRadius 做圓形 AOE ──
    // 吃 SpreadCount/SpreadAngle（多道落點，仿拋物線扇形分佈）與 SnapRadius（落點吸附最近怪的搜尋半徑）。
    // 目標搜尋與傷害全在主遊戲側；視覺複用 LaserBeam 折線（垂直鋸齒閃電）。
    private void ShootSkyStrike(WeaponData weapon, ProjectileData recipe)
    {
        Vector2 player = (Vector2)transform.position;
        Vector2 mouse = AimWorldPoint();   // 連擊中鎖落點

        int count = Mathf.Max(1, recipe.SplitCount);   // 落點道數（= SpreadCount 欄）
        float totalSpread = recipe.SpreadAngle;        // 扇形總角度（= SpreadAngle 欄）

        // 落點分佈：以「玩家→滑鼠」為基準軸，N 個落點在 ±SpreadAngle/2 的扇形上、與滑鼠等距（同拋物線）
        Vector2 axis = mouse - player;
        float dist = axis.magnitude;
        float baseAngle;
        if (dist < 0.0001f) { dist = 1f; baseAngle = 90f; }
        else baseAngle = Mathf.Atan2(axis.y, axis.x) * Mathf.Rad2Deg;

        int dmgMask = EnemyLayer.value | EnvLayer.value;

        for (int i = 0; i < count; i++)
        {
            float ang = baseAngle;
            if (count > 1)
            {
                float t = (float)i / (count - 1);
                ang = baseAngle - totalSpread * 0.5f + totalSpread * t;
            }
            float rad = ang * Mathf.Deg2Rad;
            Vector2 target = player + new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * dist;

            // 落點吸附：SnapRadius > 0 時把落點吸附到該半徑內最近的可傷害目標（世界單位）
            if (weapon.Recipe.SnapRadius > 0f)
            {
                Transform near = FindNearestDamageable(target, weapon.Recipe.SnapRadius, _emptyHitSet, dmgMask);
                if (near != null) target = near.position;
            }

            StrikeAt(weapon, target, dmgMask);
        }
    }

    // 在 impact 點劈一道雷：垂直鋸齒閃電視覺 + 圓形 AOE 傷害（武器 Damage，含怪與可破壞家具）+ 可選地面特效。
    private void StrikeAt(WeaponData weapon, Vector2 impact, int dmgMask)
    {
        // 1) 視覺：sprite 雷柱（HitEffectID 指向的雷擊序列圖）。依實際圖高×表格 Scale 算半高，
        //    所以不同武器能各自調雷柱大小，底部仍會落在 impact。
        if (weapon.Recipe != null && weapon.Recipe.SegmentedColumn)
        {
            SegmentedLightningColumn.Spawn(impact, Camera.main, 1.5f * weapon.BulletScale);
            // 分段雷柱的 HitEffectID 專門留給地面爆炸，不再兼任雷柱本體。
            TrySpawnHitEffect(weapon, impact);
        }
        else if (_vfxManager != null && weapon.HitEffectID > 0)
        {
            float boltOffset = SkyStrikeBoltFallbackYOffset;
            VfxData bolt = _vfxManager.GetEffect(weapon.HitEffectID);
            if (bolt != null && bolt.AnimationSprites != null && bolt.AnimationSprites.Length > 0
                && bolt.AnimationSprites[0] != null)
            {
                boltOffset = bolt.AnimationSprites[0].bounds.size.y * bolt.Scale * 0.5f;
            }
            boltOffset *= weapon.BulletScale;
            _vfxManager.Spawn(weapon.HitEffectID, impact + Vector2.up * boltOffset, 0f, weapon.BulletScale);
        }

        // 3) 圓形 AOE：以 AreaRadius（留空用預設）對範圍內 IDamageable（怪 + 可破壞家具）以武器 Damage 結算一次
        float radius = ((weapon.Recipe != null && weapon.Recipe.AreaRadius > 0f) ? weapon.Recipe.AreaRadius : SkyStrikeDefaultBlast) * weapon.BulletScale;   // 須彌珠
        if (weapon.Damage > 0f)
        {
            Collider2D[] hits = Physics2D.OverlapCircleAll(impact, radius, dmgMask);
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i] == null) continue;
                Vector2 hd = ((Vector2)hits[i].transform.position - impact).normalized;
                CombatSystem.Apply(gameObject, hits[i].gameObject, GmWeapons.DamageAgainst(weapon, hits[i].gameObject), hd, DamageType.Lightning);
            }
        }

        // 4) 可選：落點留一團地面特效（GroundEffectID > 0 時），例如焦痕/殘電
        if (_groundEffectManager != null && weapon.Recipe != null && weapon.Recipe.GroundEffectID > 0)
            _groundEffectManager.Spawn(weapon.Recipe.GroundEffectID, impact, -1f, 1f, weapon.BulletScale);

        // 5) SubRecipeID → 連鎖：落點接一條連鎖閃電轟擊旁邊的怪（用本武器 Damage/外觀，sub-recipe 的 ChainCount/ChainRadius）。
        //    首目標 = 落點 ChainRadius 內最近的可傷害目標；找到才連，之後逐跳。
        RecipeEntry sub = (weapon.Recipe != null) ? weapon.Recipe.SubRecipe : null;
        if (sub != null && sub.Mode == WeaponMode.Chain)
        {
            Transform first = FindNearestDamageable(impact, sub.ChainRadius, _emptyHitSet, dmgMask);
            if (first != null)
            {
                // 連鎖的外觀＋傷害＝「定義該連鎖配方的那把武器」（例如連鎖閃電武器，藍/白），找不到才退回本武器（雷擊）。
                // → 雷擊本身與接出來的連鎖可各有顏色/粗細/傷害。
                WeaponData chainWeapon = (_weaponManager != null) ? _weaponManager.GetWeaponByRecipeID(sub.ID) : null;
                if (chainWeapon == null) chainWeapon = weapon;
                RunChain(chainWeapon, impact, first, sub.ChainCount, sub.ChainRadius);
            }
        }
    }

    /// <summary>可穿透的層。實作在 <see cref="WeaponCastService"/>（玩家傳怪物層、怪物傳玩家層）。</summary>
    private LayerMask ResolvePierceableLayers(RecipeEntry recipe)
        => WeaponCastService.ResolvePierceableLayers(recipe, EnemyLayer, EnvLayer);

    /// <summary>反彈對象以外的層（碰到就停）。實作在 <see cref="WeaponCastService"/>。</summary>
    private LayerMask ResolveNonBounceLayers(BounceTarget bounceTarget)
        => WeaponCastService.ResolveNonBounceLayers(bounceTarget, EnemyLayer, EnvLayer);

    void HandleBulletHit(WeaponData firedWeapon, BulletInstance bullet, GameObject target, RaycastHit2D hit)
    {
        if (firedWeapon == null) return;

        int hitLayerBit = 1 << target.layer;
        bool hitEnemy = (hitLayerBit & EnemyLayer.value) != 0;
        bool hitEnv = (hitLayerBit & EnvLayer.value) != 0;

        // 噬界蟲潮（2026-12-31 蟲皇專武）：碰到怪＝蟲爬上去開始咬，傷害、傳染由 SwarmTideShot 一口一口算，這一下不扣血
        if (hitEnemy && SwarmTideShot.HandleHit(bullet, target)) return;

        // 統一傷害：怪物與可破壞地上物都實作 IDamageable;牆等無此元件者自動略過
        Vector2 hitDir = ((Vector2)target.transform.position - (Vector2)transform.position).normalized;
        ApplyDamage(target, GmWeapons.DamageAgainst(firedWeapon, target), hitDir);

        // 目標在被打中的這一瞬間閃開了（聖子艾爾文的 dodge 被受擊攔截觸發）⇒ 這一下不算：子彈穿過去、不噴擊中特效、不觸發地面特效／子武器。
        if (TargetDodged(target)) { if (bullet != null) bullet.PassThroughCurrentHit(); return; }

        Vector2 spawnPos = (hit.point != Vector2.zero) ? hit.point : (Vector2)bullet.transform.position;
        TryTriggerGroundEffect(firedWeapon.Recipe, spawnPos, hitEnemy, hitEnv, false);
        TrySpawnHitEffect(firedWeapon, spawnPos, hitEnemy, bullet);
        TryTriggerSubWeapon(firedWeapon, bullet, hit, spawnPos, hitEnemy, hitEnv);
    }

    // ── 命中迸發子武器：子彈命中（依 SubWeaponHitTarget 過濾）時，在命中點生成「另一把武器」的子彈 ──
    // 與 SubRecipeID 不同：子武器是「武器表上的武器」，自帶外型/傷害/追蹤（蜂巢→自己的蜜蜂圖）。
    private void TryTriggerSubWeapon(WeaponData firedWeapon, BulletInstance bullet, RaycastHit2D hit, Vector2 spawnPos, bool hitEnemy, bool hitEnv)
    {
        RecipeEntry recipe = firedWeapon.Recipe;
        if (recipe == null || recipe.SubWeaponOnHit <= 0 || _weaponManager == null) return;

        bool allowed = recipe.SubWeaponHitTarget switch
        {
            SubWeaponHitTarget.All => hitEnemy || hitEnv,
            SubWeaponHitTarget.Environment => hitEnv,
            _ => hitEnemy   // Enemy / 預設
        };
        if (!allowed) return;

        WeaponData subWeapon = _weaponManager.GetWeapon(recipe.SubWeaponOnHit);
        if (subWeapon == null) return;

        // 迸發基準方向：從命中面法線往外噴（家具/牆會給法線）；沒有法線就用母彈反向速度，再不行就朝上。
        Vector2 baseDir = hit.normal;
        if (baseDir.sqrMagnitude < 0.0001f)
        {
            Vector2 vel = (bullet != null) ? bullet.Velocity : Vector2.zero;
            baseDir = vel.sqrMagnitude > 0.0001f ? -vel.normalized : Vector2.up;
        }
        else baseDir = baseDir.normalized;

        // 把生成點沿法線往外推離命中面：否則子武器生在牆/家具表面內，一生成就被 CheckSpawnOverlap 判定撞到該面而瞬間銷毀
        //（牆是實心永遠在，所以打牆時子武器一生就死＝看起來沒生出來）。推出去的距離至少要蓋過子武器自己的判定半徑。
        float subRadius = (subWeapon.Recipe != null && subWeapon.Recipe.Data != null) ? subWeapon.Recipe.Data.Radius : 0.1f;
        float offset = Mathf.Max(SubWeaponSpawnOffset, subRadius + 0.2f);
        Vector2 spawnAt = spawnPos + baseDir * offset;

        SpawnSubWeaponAt(subWeapon, spawnAt, baseDir);
    }

    // 在 pos 以 baseDir 為基準發射「子武器」一發（吃子武器自己的配方行為：散射/追蹤/反彈…與外型/傷害）。
    // 子武器若是 3 分裂(OnSpawn) 追蹤 → 自動迸成 3 隻會追蹤的「蜜蜂」（用子武器自己的圖）。
    private void SpawnSubWeaponAt(WeaponData subWeapon, Vector2 pos, Vector2 baseDir)
    {
        if (subWeapon == null || subWeapon.BulletPrefab == null || subWeapon.Recipe == null) return;
        ProjectileData subRecipe = subWeapon.Recipe.Data;
        if (subRecipe == null) return;

        // 子武器只支援「會飛的一般子彈」；特殊型(雷射/環繞/拋物線/連鎖/雷擊)不適合當 OnHit 迸發，先擋掉並提示。
        if (subWeapon.Recipe.Mode != WeaponMode.Normal)
        {
            Debug.LogWarning($"SubWeaponOnHit 指向的武器 '{subWeapon.Name}' 是 {WeaponModeSpec.ModeLabel(subWeapon.Recipe.Mode)} 模式，命中迸發目前只支援一般子彈（Normal）。");
            return;
        }

        LayerMask collisionMask = EnvLayer | EnemyLayer;
        LayerMask pierceableLayers = ResolvePierceableLayers(subWeapon.Recipe);
        LayerMask nonBounceLayers = ResolveNonBounceLayers(subWeapon.Recipe.BounceTarget);
        Vector3 scale = subWeapon.BulletPrefab.transform.localScale * PlayerScale * subWeapon.BulletScale;
        WeaponData fired = subWeapon;

        BulletInstance subBullet = BallisticsEngine.Spawn(subRecipe, subWeapon.BulletPrefab, pos, baseDir,
            collisionMask, pierceableLayers, nonBounceLayers,
            (b, t, h) => HandleBulletHit(fired, b, t, h),
            subWeapon.WeaponSprite, subWeapon.SpriteAngleOffset, scale, subWeapon.WeaponSprites, subWeapon.AnimFPS,
            (b, p) => TrySpawnTrailEffect(fired, p, b), flipYWhenMovingLeft: subWeapon.FlipYWhenLeft, homingLayers: EnemyLayer,
            wallLayers: EnvLayer, slideAngle: WeaponCastService.SlideAngleFor(subWeapon.Recipe, subRecipe), sweepBreakables: true);
        WeaponCastService.AttachFlame(fired, subBullet, PlayerScale);
    }

    /// <param name="poolGeId">這顆從配方 GroundEffectPool 抽到的地面特效（0＝沒有隨機池，照配方 GroundEffectID）。</param>
    /// <param name="variant">poolGeId 那一列（有 LandBurstID 就在這裡一起炸）。</param>
    private void HandleParabolicLanded(WeaponData firedWeapon, BulletInstance bullet, Vector2 landPos,
                                       int poolGeId = 0, GroundEffectData variant = null)
    {
        if (firedWeapon == null) return;
        // 拋物線最終落地：飛行中不撞怪，落地才以 AreaRadius 做一次性 AOE 殺傷（可選），再觸發地面特效與擊中特效
        TryApplyParabolicBlast(firedWeapon, landPos, variant);
        // 隨機池那一列 Duration=0＝只當炸彈變體（染色／爆炸／爆炸給的狀態），不放地面特效（慾望地獄，2026-12-10）
        if (variant == null || variant.Duration != 0f)
            TryTriggerGroundEffect(firedWeapon.Recipe, landPos, false, false, true, poolGeId);
        float blastRadius = firedWeapon.Recipe != null ? firedWeapon.Recipe.AreaRadius * firedWeapon.BulletScale : -1f;   // 同 TryApplyParabolicBlast
        // 隨機池那一列自己的爆炸（2026-12-10，三色愛心各炸各色的煙）：半徑同武器 HitBurstID 的拋物線規則
        if (variant != null && variant.LandBurstID > 0 && _vfxManager != null)
            _vfxManager.SpawnExplosion(variant.LandBurstID, landPos, blastRadius > 0f ? blastRadius : -firedWeapon.CastVisualScale);
        TrySpawnHitEffect(firedWeapon, landPos, burstRadius: blastRadius);
    }

    /// <summary>
    /// 一般子彈結束（撞停或時間到）時的爆炸（2026-12-16 太歲彈）：配方 <c>AreaRadius</c> &gt; 0 才炸。
    /// 範圍＝AreaRadius × BulletScale（同拋物線，須彌珠一起放大）；傷害＝武器 Damage × <c>BlastDamageMul</c>（碰撞那一下照常是 Damage），
    /// 打到範圍內的怪與可破壞地上物各一次；外觀＝武器表 <c>BlastEffectID</c>（VfxTable，大小＝表的 Scale × 半徑）。
    /// 怪物射的一般子彈不接這條（MonsterWeaponUser 沒給 OnEnd）。
    /// </summary>
    private void HandleBulletEnded(WeaponData firedWeapon, Vector2 pos)
    {
        if (firedWeapon == null || firedWeapon.Recipe == null || firedWeapon.Recipe.Mode != WeaponMode.Normal) return;
        float radius = firedWeapon.Recipe.AreaRadius * firedWeapon.BulletScale;
        if (radius <= 0f) return;
        float mul = firedWeapon.Recipe.BlastDamageMul;
        if (firedWeapon.Damage > 0f && mul > 0f)
        {
            Collider2D[] hits = Physics2D.OverlapCircleAll(pos, radius, EnemyLayer | EnvLayer);
            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D col = hits[i];
                if (col == null) continue;
                Vector2 dir = ((Vector2)col.transform.position - pos).normalized;
                CombatSystem.Apply(gameObject, col.gameObject, GmWeapons.DamageAgainst(firedWeapon, col.gameObject) * mul, dir);
            }
        }
        if (firedWeapon.BlastEffectID > 0 && _vfxManager != null)
            _vfxManager.Spawn(firedWeapon.BlastEffectID, pos, 0f, radius);
    }

    // 拋物線落地殺傷：AreaRadius > 0 時，對落點半徑內怪物以武器 Damage 炸一次。
    // 與地面火堆（GroundEffect）獨立——可同時「炸傷一次 ＋ 留一灘火延燒」。傷害只結算在怪物上、吃怪物無敵時間、擊退方向由爆心朝外。
    /// <param name="variant">拋物線隨機池抽到的那一列；它的 <c>BlastStatus</c> 給這次爆炸打到的單位（2026-12-10，慾望地獄的三色 debuff）。</param>
    private void TryApplyParabolicBlast(WeaponData firedWeapon, Vector2 landPos, GroundEffectData variant = null)
    {
        if (firedWeapon == null || firedWeapon.Recipe == null) return;
        float radius = firedWeapon.Recipe.AreaRadius * firedWeapon.BulletScale;   // 須彌珠：爆炸範圍跟子彈一起變大
        if (radius <= 0f || firedWeapon.Damage <= 0f) return;
        var blastStatus = (variant != null && !string.IsNullOrWhiteSpace(variant.BlastStatus))
            ? StatusSpec.ParseStatuses(variant.BlastStatus, $"地面特效 {variant.ID}「{variant.Name}」的 BlastStatus") : null;

        // 範圍含怪物與地上物(Environment),兩者都實作 IDamageable
        Collider2D[] hits = Physics2D.OverlapCircleAll(landPos, radius, EnemyLayer | EnvLayer);
        for (int i = 0; i < hits.Length; i++)
        {
            Collider2D col = hits[i];
            if (col == null) continue;
            Vector2 hitDir = ((Vector2)col.transform.position - landPos).normalized;
            float dealt = CombatSystem.Apply(gameObject, col.gameObject, GmWeapons.DamageAgainst(firedWeapon, col.gameObject), hitDir);
            // 爆炸給的狀態：只給真的被打到的單位（StatusSystem 自己略過地上物）；頭目照狀態規則免疫控制
            if (blastStatus != null && dealt > 0f)
                for (int k = 0; k < blastStatus.Count; k++)
                    StatusSystem.Apply(col.gameObject, blastStatus[k].Id, blastStatus[k].Level, gameObject, dealt, flatDot: true);
        }
    }

    // 命中／落地時附加地面特效（配方 GroundEffectID > 0）。觸發時機固定是「命中」——
    // 原本的 GroundEffectTrigger 欄從沒實作過 OnSpawn/OnDeath，2026-08-26 隨表格大改移除。
    /// <param name="overrideId">&gt; 0＝放這一列而不是配方的 GroundEffectID（拋物線隨機池抽到的那一列）。</param>
    private void TryTriggerGroundEffect(RecipeEntry recipe, Vector2 spawnPos, bool hitEnemy, bool hitEnv, bool hitGround, int overrideId = 0)
    {
        if (recipe == null || _groundEffectManager == null) return;
        int geId = overrideId > 0 ? overrideId : recipe.GroundEffectID;
        if (geId <= 0) return;

        // 命中目標 layer 必須符合 GroundEffectHitTarget 設定才觸發
        bool allowed = recipe.GroundEffectHitTarget switch
        {
            GroundEffectHitTarget.Any => hitEnemy || hitEnv,
            GroundEffectHitTarget.Environment => hitEnv,
            GroundEffectHitTarget.Ground => hitGround,
            _ => hitEnemy // Enemy / 預設
        };
        if (!allowed) return;

        _groundEffectManager.Spawn(geId, spawnPos);
    }

    // ── 一次性特效（VFX）：發射特效生在玩家身上、擊中特效生在命中點，皆讀發射快照武器 ──
    /// <summary>瞄準用的世界座標：平常＝滑鼠；連擊進行中＝扣扳機那一刻鎖住的點。所有離散發射路徑都要走這個，別直接讀 Input.mousePosition。</summary>
    private Vector2 AimWorldPoint()
    {
        if (_burstAimLocked) return _burstAimPoint;
        Vector3 mousePos = Camera.main != null ? Camera.main.ScreenToWorldPoint(Input.mousePosition) : transform.position;
        return new Vector2(mousePos.x, mousePos.y);
    }

    /// <summary>瞄準方向：平常＝玩家→滑鼠；連擊進行中＝鎖住的方向（突進會移動玩家，鎖方向而不是鎖點才會整串同向）。</summary>
    private Vector2 AimDirectionToMouse()
    {
        if (_burstAimLocked) return _burstAimDir;
        Vector2 dir = AimWorldPoint() - MuzzleWorldPos;   // 從出手點看向滑鼠，子彈才會真的穿過滑鼠點
        return dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector2.right;
    }

    // 技能無法施放時的中央 toast 提示（冷卻中 / 召喚已達上限…），用既有「獲得道具」的 AlertPanel。連點有節流避免洗版。
    private void ShowSkillAlert(string message)
    {
        if (Time.unscaledTime - _lastSkillAlertTime < SkillAlertMinInterval) return;
        _lastSkillAlertTime = Time.unscaledTime;
        Dipan.UI.AlertPanel.Toast(message);
    }

    // ⚠ 這個方法是**四條發射路徑（離散武器／雷射／召喚／佛光）唯一的共同節點**，
    //   所以「玩家出手了」的通知掛在這裡最前面——刻意放在下面那個 early-return 之前，
    //   否則沒填 FireEffectID 的武器就不會通知。見 BloodlineAttackFx。
    private void TrySpawnFireEffect(WeaponData weapon, Vector2 aimDir)
    {
        if (TryGetComponent<BloodlineAttackFx>(out var bloodlineAtkFx)) bloodlineAtkFx.NotifyAttack();

        if (_vfxManager == null || weapon == null || weapon.FireEffectID <= 0) return;
        float angle = Mathf.Atan2(aimDir.y, aimDir.x) * Mathf.Rad2Deg;
        _vfxManager.Spawn(weapon.FireEffectID, MuzzleWorldPos, angle, weapon.CastVisualScale);   // 發射特效跟著出手點
    }

    /// <summary>
    /// 播武器自己的擊中特效（<c>HitEffectID</c>）。
    /// <paramref name="hitEnemy"/>＝這一次打中的是**怪物**時，若玩家身上掛著三階血統的擊中特效，
    /// 這裡就**讓位**——那一層會由 <see cref="BloodlineHitFx"/> 在怪身上播（2026-09-14 作者拍板：
    /// 三階血統的擊中特效凌駕一般武器，所有三階通用）。
    /// ⚠ 打到牆／地上物、以及「落地爆炸／施放點」這種不是打在怪身上的視覺一律傳 false 照常播——
    /// 那不是「攻擊到怪物」，讓位會讓回饋憑空消失。見 readme/BLOODLINE.md §5c。
    /// </summary>
    /// <param name="angleDeg">沒有子彈可抄角度時（近戰）由呼叫端給的方向；配合 <c>HitEffectAlignBullet</c> 才會用。NaN＝不給。</param>
    private void TrySpawnHitEffect(WeaponData firedWeapon, Vector2 pos, bool hitEnemy = false, BulletInstance bullet = null,
                                   float angleDeg = float.NaN, float burstRadius = -1f)
    {
        if (_vfxManager == null || firedWeapon == null || (firedWeapon.HitEffectID <= 0 && firedWeapon.HitBurstID <= 0)) return;
        // HitEffectEnemyOnly：血花這類圖只該出現在生物身上——打到牆／可破壞地上物不播（牆會流血很怪）。
        // WeaponManager 只在「命中特效播在命中物上」的模式讀這欄（子彈／環繞／迴旋／雷射／連鎖／近戰，呼叫端都有傳 hitEnemy），
        // 落點型（拋物線落地、法陣、落雷）呼叫時不傳 hitEnemy，那些模式這欄一律 false，不會被誤擋。
        if (firedWeapon.HitEffectEnemyOnly && !hitEnemy) return;
        if (hitEnemy && BloodlineHitFx.HasEffect) return;
        // 擊中爆炸（HitBurstID，2026-11-18，DipanVfx）：拋物線落地由呼叫端給真正的傷害半徑；其他用表的 Radius × 集氣放大
        if (firedWeapon.HitBurstID > 0)
        {
            // 負值＝「表的 Radius × 這個倍率」。沿路冒地刺／火柱的武器（TrailSpikeID）：打中的火跟柱子一起吃 BulletScale（須彌珠；集氣已含在內）
            float r = burstRadius > 0f ? burstRadius
                    : -(firedWeapon.TrailSpikeID > 0 && firedWeapon.BulletScale > 0f ? firedWeapon.BulletScale : firedWeapon.CastVisualScale);
            _vfxManager.SpawnExplosion(firedWeapon.HitBurstID, pos, r);
        }
        if (firedWeapon.HitEffectID <= 0) return;
        // HitEffectAlignBullet：命中圖有方向性（餓鬼牙符的咬合）時，照子彈當下的角度與上下翻轉生成，否則永遠朝右。
        // 近戰沒有子彈，改用呼叫端給的方向（angleDeg）。
        bool align = firedWeapon.HitEffectAlignBullet && (bullet != null || !float.IsNaN(angleDeg));
        float angle = !align ? 0f : (bullet != null ? bullet.transform.eulerAngles.z : angleDeg);
        VfxInstance vfx = _vfxManager.Spawn(firedWeapon.HitEffectID, pos, angle, firedWeapon.CastVisualScale);
        if (align && vfx != null && bullet != null)   // 上下翻轉只有子彈可抄（近戰只給角度）
        {
            var bulletSr = bullet.GetComponent<SpriteRenderer>();
            var vfxSr = vfx.GetComponent<SpriteRenderer>();
            if (bulletSr != null && vfxSr != null) vfxSr.flipY = bulletSr.flipY;
        }
    }

    /// <summary>這個物件是不是站在怪物層（連鎖／AOE 的目標可能是怪，也可能是可破壞地上物）。</summary>
    private bool IsOnEnemyLayer(GameObject go)
        => go != null && ((1 << go.layer) & EnemyLayer.value) != 0;

    // 沿子彈飛行路徑每隔 TrailStep 距離種一個特效（地刺武器：載體隱形、靠這個沿路長出尖刺）。
    // 由 BulletInstance.OnTrailPoint 觸發；子彈反彈/分裂/追蹤後的彎折路徑都會跟著種。
    // 地刺（TrailSpikeID，2026-11-17）：要子彈的前進方向決定尖刺往哪邊倒，所以多帶 BulletInstance。
    private void TrySpawnTrailEffect(WeaponData firedWeapon, Vector2 pos, BulletInstance bullet = null)
    {
        if (_vfxManager == null || firedWeapon == null) return;
        if (firedWeapon.TrailEffectID > 0)
        {
            // 貼地滾動的肉球（BulletStyle=FleshBall，2026-12-16 太歲彈）：血漬留在球底下的地上（不是球心），每塊隨機轉個角度，沿路才不會一模一樣地重複。
            if (FleshBallVisual.IsKnownStyle(firedWeapon.BulletStyle))
            {
                float r = bullet != null ? bullet.Radius : 0f;
                _vfxManager.Spawn(firedWeapon.TrailEffectID, pos + Vector2.down * (r * 0.8f), Random.Range(0f, 360f), firedWeapon.CastVisualScale);
            }
            else
                _vfxManager.Spawn(firedWeapon.TrailEffectID, pos, 0f, firedWeapon.CastVisualScale);
        }
        if (firedWeapon.TrailSpikeID > 0)
        {
            Vector2 dir = bullet != null ? bullet.Velocity : Vector2.right;
            // 子彈在出手點的高度飛：岩漿柱（Style=Lava）要往下貼回地面，尖刺不受影響（GroundSpikeBurst 只對岩漿柱用這個值）
            float groundDrop = MuzzleWorldPos.y - FeetWorldPos.y;
            // 大小吃 BulletScale（須彌珠＝施放大小；集氣快照的 BulletScale 已 ×2，所以不再另乘 CastVisualScale）。
            // 2026-12-18 作者：地刺／岩漿柱先有基礎版，再靠須彌珠變粗變大（旱魃印 96 裝須彌 lv25＝專武大小）；原本只吃集氣、裝須彌畫面不變。判定半徑也跟著吃 BulletScale：WeaponCastService.FireNormal 對 TrailSpikeID>0 的武器傳 radiusScale。
            _vfxManager.SpawnGroundSpikes(firedWeapon.TrailSpikeID, pos, dir, firedWeapon.BulletScale > 0f ? firedWeapon.BulletScale : 1f, groundDrop);
        }
        if (firedWeapon.TrailBurstID > 0)
        {
            if (FleshBallVisual.IsKnownStyle(firedWeapon.BulletStyle) && bullet != null)
            {
                // 滾動揚起的塵土（2026-12-16 太歲彈）：從球的後下方冒（貼地、在滾過來的那一側），大小跟球走；
                // 依 Y 排序（MapDepthSort），會被前面的怪擋住、也不會蓋在球上（排在球底那一格的後面一點）。
                float r = bullet.Radius;
                Vector2 back = bullet.Velocity.sqrMagnitude > 0.0001f ? -bullet.Velocity.normalized : Vector2.zero;
                Vector2 at = pos + Vector2.down * (r * 0.75f) + back * (r * 0.55f);
                _vfxManager.SpawnExplosion(firedWeapon.TrailBurstID, at, r * 0.8f, MapDepthSort.Order(at.y, 0) - 2);
            }
            else
                _vfxManager.SpawnExplosion(firedWeapon.TrailBurstID, pos, -firedWeapon.CastVisualScale);
        }
    }

    // IDamageable：玩家受傷統一入口（怪物接觸傷害、未來陷阱/DOT 都走這）。傷害修正已由 CombatSystem 算好，這裡只結算。
    public void TakeDamage(float amount, Vector2 hitDirection)
    {
        if (_isDead) return;

        // 無敵時間 / 白光閃爍 / 擊退由 HitReactionHandler 處理；無敵中回 false → 完全忽略本次傷害
        // 狀態效果 DoT 的一跳：不觸發受擊反應（無敵／閃白／擊退）、不跳一般數字（StatusController 合成一個 DoT 數字）
        bool statusTick = CombatSystem.CurrentHitIsStatusTick;
        if (!statusTick && _hitReaction != null && !_hitReaction.TryHitReaction(amount, hitDirection))
            return;

        if (!statusTick) DamageNumberManager.Show(gameObject, amount);   // 頭上跳傷害數字（已過無敵判定 = 確實吃到傷害）

        // 被打＝解除蟄伏（化成血泊／縮成肉球了就噴開恢復人形），idle 計時歸零（2026-12-20 作者：所有蟄伏血統都適用）。狀態 DoT 的一跳不算。
        if (!statusTick)
        {
            _dormantIdleTimer = 0f;
            if (_playerAnim != null) _playerAnim.CancelDormant(burst: true);
        }

        CombatSystem.MarkHitLanded();   // 確實吃到了（怪物的「命中給狀態」看這個，見 CombatSystem.Apply）
        // 扣血走 CombatStats（血條訂閱其事件重繪）；死亡由 CombatStats.OnDeath → Die() 處理
        if (_stats != null) _stats.ApplyHealthDelta(-amount);

        // 受擊時觸發的狀態效果（受擊護體、受擊回春…）：狀態 DoT 的一跳不算。打我的人目前拿不到（減益類的受擊效果暫時沒有對象）。
        if (!statusTick && !_isDead && _statusAttacker != null) _statusAttacker.NotifyHurt(null);
    }

    private void Die()
    {
        CancelCharge();
        CancelWindup();
        if (_isDead) return;
        _isDead = true;

        // 停止移動
        _moveInput = Vector2.zero;
        if (_rb != null) _rb.velocity = Vector2.zero;

        // 收掉持續型武器（雷射/佛光/環繞彈），免得人死了還在放招
        ClearActiveOrbitalBullets();
        ClearActiveBeams();
        ClearActiveAura();

        // 播死亡動畫（路線 B：一次性，播完停在最後一幀）。Update 偵測到 _isDead 會提前 return，
        // 所以 HandleVisuals 不會把狀態切回 idle/walk，死亡定格得以維持。
        if (_playerAnim != null) _playerAnim.SetState(PlayerAnimator.State.Dead, 0f);

        Debug.Log("Player died!");

        // 死亡流程：卍字離場 → 結算（死亡標題）→ 返回廣場。走與過關同一套。見 GameFlowManager.EndLevel。
        Dipan.Flow.GameFlowManager.Instance?.EndLevel(Dipan.Flow.GameFlowManager.LevelEndKind.Death);
    }

    /// <summary>
    /// 復活/重置：血魔補滿、解除死亡定格、動畫回 idle。由結算「返回廣場」流程在回廣場前呼叫，
    /// 讓死亡後回到廣場的玩家是活的滿血狀態（HP/MP 本來就不存檔、每次滿——見 readme/COMBAT.md）。
    /// </summary>
    public void ReviveFull()
    {
        _isDead = false;
        if (_stats != null) _stats.Init(PlayerMaxHealth, PlayerMaxMana, HealthRegenPerSec, ManaRegenPerSec);
        if (_playerAnim != null) _playerAnim.SetState(PlayerAnimator.State.Idle, 0f);
        _moveInput = Vector2.zero;
    }

    // 給其他系統取用玩家數值（HUD / 回血道具 / debuff…）。
    public CombatStats Stats => _stats;

    /// <summary>
    /// 切換血統外型與體型（路線 B）。傳入血統名（＝ GameAssets/Main/Characters/SequenceImage/&lt;名&gt; 資料夾名），
    /// 重新載入 idle/walk/dead/attack 並立即套用。由 BloodlineSystem 推進來，PlayerController 自己不查血統表。
    /// </summary>
    /// <param name="bodyScale">
    /// 體型倍率（Base = 1）。**只改角色圖畫多大與「依身體大小」的特效範圍，不動碰撞框、不動數值**
    /// （擊退距離本來會被圖寬帶著跑，這裡有補償回去）。
    /// </param>
    public void SetBloodline(string bloodline, float bodyScale = 1f)
    {
        Bloodline = bloodline;
        BodyScale = bodyScale > 0.01f ? bodyScale : 1f;
        if (_playerAnim == null) _playerAnim = gameObject.AddComponent<PlayerAnimator>();
        _playerAnim.Setup(Bloodline, PlayerAnimFPS, MoveSpeed, ScaledCharacterHeight, BodyScale);
        // 擊退距離是「角色圖寬 × 百分比」算的，而圖寬會跟著體型倍率變大——
        // 不補償的話 1.5 倍體型會被擊退 1.5 倍遠，BodyScale 就不再是純視覺了。
        if (_hitReaction != null) _hitReaction.WidthScaleCompensation = BodyScale;

        RefreshBodyScaledVisuals();
    }

    /// <summary>
    /// 換走路速度（血統表的 <c>WalkSpeed</c> 由 <c>BloodlineSystem.ApplyTo</c> 推進來）。
    ///
    /// ⚠ <b>不能只設 <see cref="MoveSpeed"/>。</b>「正常走 ＝ 動畫 1 倍速」這個基準有**兩份**，
    /// 都是在初始化時抄走 MoveSpeed 的：<c>PlayerAnimator.ReferenceSpeed</c>（路線 B 的逐格動畫）
    /// 與 <c>AnimatorSpeedByVelocity.ReferenceSpeed</c>（舊 Animator 那條，目前停用但元件還在）。
    /// 只改 MoveSpeed 的話，速度變兩倍、基準還停在舊值 ⇒ 走路動畫跟著播兩倍速。
    ///
    /// 刻意**不重跑** <c>PlayerAnimator.Setup</c>：那支會重載圖、重算縮放並把 sprite 打回 idle 第 0 幀
    /// （變身演出正趴著的時候被打回站姿，就是 BLOODLINE §5 的坑 2）。基準是 public 欄位，直接設就好。
    ///
    /// <paramref name="speed"/> ≤ 0 一律忽略＝維持 Inspector 值（血統表那一欄留空就是這個意思）。
    /// </summary>
    public void SetMoveSpeed(float speed)
    {
        if (speed <= 0.01f) return;
        if (Mathf.Approximately(MoveSpeed, speed)) return;
        MoveSpeed = speed;
        if (_playerAnim != null) _playerAnim.ReferenceSpeed = MoveSpeed;
        var asv = GetComponent<AnimatorSpeedByVelocity>();
        if (asv != null) asv.ReferenceSpeed = MoveSpeed;
    }

    /// <summary>
    /// 體型（<see cref="BodyScale"/>）改變後，把所有「依身體大小」而且**還活著**的東西重新對齊。
    ///
    /// 為什麼需要這支：多數特效是「生成當下讀 SpriteRenderer.bounds」，所以下次生成自然就跟上了；
    /// 但有三種東西會撐過體型變更——腳下影子（只在 Start 量一次）、佛光光環、集氣光圈——
    /// 不同步的話會停在舊尺寸。**之後再加這類「持續掛在玩家身上的效果」，記得在這裡補一行。**
    /// </summary>
    public void RefreshBodyScaledVisuals()
    {
        var shadow = GetComponent<BlobShadow>();
        if (shadow != null) shadow.Refresh();

        // 佛光光環：半徑跟著體型（視覺與傷害一起）。
        if (_activeAura != null) _activeAura.SetRadiusScale(BodyScale * (_activeAuraWeapon != null ? _activeAuraWeapon.BulletScale : 1f));

        // 集氣光圈：直接砍掉就好。集氣迴圈每幀都會檢查「_chargeVfx == null 就補一顆」，
        // 下一幀自然會用新的體型重生，也會自己挑對藍光/紅光（不必在這裡判斷集氣完成沒）。
        if (_chargeVfx != null)
        {
            Destroy(_chargeVfx.gameObject);
            _chargeVfx = null;
        }

        // 第三階神格特效：環繞電光與背後圓盤的大小都是「生成當下依角色高度算死」的，體型變了要重來一次。
        // （移動殘影不必列在這裡——它每生一個殘影都當場讀 ScaledCharacterHeight，天生會跟。）
        var godAura = GetComponent<BloodlineAura>();
        if (godAura != null) godAura.Rebuild();

        var godHalo = GetComponent<BloodlineHalo>();
        if (godHalo != null) godHalo.Rebuild();

        var godOrbit = GetComponent<BloodlineOrbit>();
        if (godOrbit != null) godOrbit.Rebuild();
    }

    /// <summary>套過體型倍率後的角色顯示高度（世界單位）。特效要「蓋住玩家」時用這個當基準。</summary>
    public float ScaledCharacterHeight => CharacterWorldHeight * (BodyScale > 0.01f ? BodyScale : 1f);

    // ── 可見身體的幾何（給「要蓋住玩家 / 要對準腳下」的特效用）──
    // ⚠ 別自己去讀 SpriteRenderer.bounds：那個含不含四周透明留白，取決於 sprite 的 mesh 型別，
    //   在這條「執行期 Sprite.Create」的管線上並不保證。這裡是 PlayerAnimator 從縮放參數解析算出來的，永遠精確。

    /// <summary>目前姿勢下「可見身體」的高度（世界單位）。趴著時比站著矮。</summary>
    public float VisibleBodyHeight
    {
        get
        {
            float h = _playerAnim != null ? _playerAnim.VisibleHeight : 0f;
            return h > 0.01f ? h : ScaledCharacterHeight;
        }
    }

    /// <summary>目前姿勢下「可見身體」的寬度（世界單位）。取不到時用可見高度兜底。趴著時比站著寬——要「包住整個趴著的人」的特效（血統變身的血球）用它。</summary>
    public float VisibleBodyWidth
    {
        get
        {
            float w = _playerAnim != null ? _playerAnim.VisibleWidth : 0f;
            return w > 0.01f ? w : VisibleBodyHeight;
        }
    }

    /// <summary>角色腳下站的位置（可見身體的底部中心）。雷擊、落點這類要「對準腳」的用它。</summary>
    public Vector2 FeetWorldPos
    {
        get
        {
            Vector3 p = transform.position;
            float dy = _playerAnim != null ? _playerAnim.FeetOffsetY : 0f;
            return new Vector2(p.x, p.y + dy);
        }
    }

    /// <summary>可見身體的中心。要「罩住身體」的光環/煙霧對齊這裡，而不是 transform（那是畫布中心）。</summary>
    public Vector2 BodyCenterWorldPos
    {
        get
        {
            Vector3 p = transform.position;
            float dy = _playerAnim != null ? _playerAnim.BodyCenterOffsetY : 0f;
            return new Vector2(p.x, p.y + dy);
        }
    }

    /// <summary>武器出手點在可見身高的幾成（0＝腳底、1＝頭頂）。0.5＝身體中心；人類體型時與 transform 幾乎重合，所以殭屍看不出差別。</summary>
    public const float MuzzleHeightRatio = 0.5f;

    /// <summary>
    /// 武器出手點：子彈／光束／閃電／環繞圈／發射特效都從這裡出來（可見腳底往上 <see cref="MuzzleHeightRatio"/> × 可見身高）。
    /// 原本全部釘在 transform——那是人類體型的身體中心；毛殭這種 BodyScale＞1 的血統身體往上長、transform 不動，
    /// 劍就變成從腹部飛出（作者 2026-08-26 回報）。近戰／突進／法陣的範圍中心仍用 transform（那是「站的位置」，不是出手點）。
    /// </summary>
    public Vector2 MuzzleWorldPos
    {
        get
        {
            Vector3 p = transform.position;
            float dy = (_playerAnim != null && _playerAnim.VisibleHeight > 0.01f) ? _playerAnim.FeetOffsetY + _playerAnim.VisibleHeight * MuzzleHeightRatio : 0f;
            return new Vector2(p.x, p.y + dy);
        }
    }
}
