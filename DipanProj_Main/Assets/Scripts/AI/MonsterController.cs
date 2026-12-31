using System.Collections.Generic;
using UnityEngine;

public class MonsterController : MonoBehaviour, IDamageable, ICombatModifiers, IAirborneVisual
{
    private MonsterSensor _sensor;
    // 所有怪一律靠 A* 導航、碰撞框全設 trigger（不做硬碰撞、不會卡在牆/家具上）。
    private BoxCollider2D _bodyCol;
    private BoxCollider2D _feetCol;
    private MonsterActuator _actuator;
    private IMonsterBrain _brain;
    private HitReactionHandler _hitReaction;

    private Animator _animator;          // 舊路線後備：若怪用自帶 Unity Animator 的 prefab 才有
    private MonsterAnimator _monAnim;    // 路線 B：程式逐格動畫（量產怪用這個，零 prefab/Animator）
    private SpriteRenderer _spriteRenderer;
    private Rigidbody2D _rb;

    public string MonsterName;
    public float MaxHealth = 500f;
    public float HitboxPadding = 0.2f;
    [Tooltip("來源序列圖角色面朝右 = true（AutoSprite 輸出，與 PlayerController 同）；面朝左 = false。決定 flipX 對應。")]
    public bool SpriteSourceFacesRight = true;
    public float AnimFPS = 8f;           // 程式動畫播放幀率（CSV: AnimFPS，留空 = 8）
    public float AttackRange = 1.3f;     // 進入此距離且有 attack 圖 → 播攻擊動畫（略大於 ChaseBrain.StopDistance）

    // 逐動作顯示倍率（CSV: IdleScale/WalkScale/AttackScale；0＝留空＝走自動高度對齊）。由 Initialize 從 MonsterData 帶入。
    [HideInInspector] public float IdleScale, WalkScale, AttackScale, JumpScale, HangScale;

    /// <summary>
    /// 飛行怪（BrainType=Flying／Bat，2026-10-11）。由 <see cref="Initialize"/> 依 BrainType 設定，
    /// 影響 <see cref="MonsterAnimator.Setup"/> 的縮放規則（walk/attack 不做自動高度對齊，見那裡的說明）。
    /// 飛行本身（地面點＋高度、空中移動）全在 <see cref="FlyingBrain"/>，這個旗標只管顯示大小。
    /// </summary>
    [HideInInspector] public bool IsFlyer;
    [Tooltip("施放技能（如召喚）後，attack 動畫維持播放的秒數（讓遠距離施法也看得到出手動作）")]
    public float SkillCastAnimSeconds = 0.6f;
    [Tooltip("角色站立顯示高度（世界單位），與主角 PlayerController.CharacterWorldHeight 同一套邏輯：" +
             "依 idle 可見高度自動換算，讓「同一張圖丟主角或怪物資料夾都一樣大」。要某隻怪特別大/小，再用 CSV 的 Scale 當倍率。" +
             "<=0 = 關閉自動換算、沿用原生像素大小。")]
    public float CharacterWorldHeight = DefaultCharacterWorldHeight;
    /// <summary>CharacterWorldHeight 的預設值（讀取頁預熱外觀時用，見 <see cref="PrewarmVisuals"/>）。</summary>
    public const float DefaultCharacterWorldHeight = 1.95f;
    private float _currentHealth;
    private bool _isDead = false;

    [Header("Animation")]
    [Tooltip("走路/發呆判定門檻（世界單位/秒）：以「實際位移速度」判斷是否在移動，超過才播走路、否則發呆。" +
             "改看實際位移（非指令速度 rb.velocity）→ 逃跑被牆/角落卡住而原地不動時不會誤播走路（原地踏步）。")]
    public float MoveAnimThreshold = 0.12f;
    private Vector2 _lastVisualPos;      // 上一幀量測位置（算實際位移速度用）
    private bool _lastVisualPosInit;     // 是否已初始化 _lastVisualPos
    private float _visualSpeedEma;       // 實際位移速度的指數平滑（避免單幀抖動造成走路/發呆閃爍）
    private float _visualVelXEma;        // 實際位移「X 速度」的指數平滑（FaceMovement 面向用；與幀率無關，見 PROBLEMS F46）

    [Header("Hit Reaction")]
    public float InvincibleTimeMs = 0f;
    public float KnockbackThreshold = 0f;
    public float KnockbackPercent = 0f;

    [Header("Combat")]
    public float ContactDamage = 100f;           // 碰到玩家造成的傷害（CSV: MonsterData.ContactDamage）
    public float AttackInterval = 0.5f;          // 接觸攻擊間隔秒＝攻速（CSV: AttackInterval）
    public float DamageReductionPercent = 0f;    // 受擊減傷 %（掛勾；目前 CSV 預設 0，之後接減傷/抗性）

    [Tooltip("揮舞型近戰的命中幀：attack 序列圖的第幾張是「武器揮到位」（CSV: AttackHitFrame）。留空/0 ＝ 張數×0.7 粗估。**一定要逐怪量**，比例靠不住")]
    public int AttackHitFrame = 0;

    [Header("Leap Slam / 跳躍踐踏")]
    [Tooltip("落地踐踏的傷害（CSV: LeapDamage）。留空/0 ＝ 退回 ContactDamage 的 2 倍（見 LeapSlamBrain）。只有 BrainType=LeapSlam 會用到")]
    public float LeapDamage = 0f;
    [Tooltip("落地踐踏的殺傷半徑（世界單位，CSV: LeapRadius）。留空/0 ＝ 退回 1.6。裂痕的視覺大小也吃它")]
    public float LeapRadius = 0f;

    [Header("Archer / 射手型")]
    [Tooltip("射手型的放彈幀：attack 序列圖的第幾張是「武器已舉定、可以射了」（CSV: ReleaseFrame）。留空/0 ＝ 退回 14。**幀號即事件**，改 AnimFPS 時機自動跟著對。只有 BrainType=Archer 會用到")]
    public int ReleaseFrame = 0;

    [Header("Suicide Bomb / 自爆型")]
    [Tooltip("自爆傷害（CSV: BombDamage）。留空/0 ＝ 退回 ContactDamage 的 3 倍。只有 BrainType=SuicideBomb 會用到")]
    public float BombDamage = 0f;
    [Tooltip("自爆殺傷半徑（世界單位，CSV: BombRadius）。留空/0 ＝ 退回 1.8。⚠ 實際殺傷 ＝ 此值 ＋ 目標碰撞框半徑（玩家約 0.5）")]
    public float BombRadius = 0f;
    [Tooltip("引信秒數（CSV: BombFuse）：貼近後站定閃爍幾秒才爆。留空/0 ＝ 退回 0.6。進了引信就一定會爆")]
    public float BombFuse = 0f;

    [Header("Loot / 掉落")]
    [Tooltip("掉落表 ID（CSV: DropTableId）→ DropTable.csv。留空/0 ＝ 完全不掉寶。既有的怪一律填 1 ＝ 原本寫死的那組掉落")]
    public int DropTableId = 0;

    [Header("Move Trail / 移動拖尾")]
    [Tooltip("移動時在身後種的特效（CSV: MoveTrailFx）。格式 vfxId:大小倍率:每秒幾個，多層用 | 分隔。留空 ＝ 不掛")]
    public string MoveTrailFx = "";

    [Header("Control / 控制效果")]
    [Tooltip("可否被骨牢那類定身效果抓住（CSV: Controllable）。留空/1 ＝ 可以；0 ＝ 免疫（給 boss 與強怪）")]
    public bool Controllable = true;

    [Header("Archer / 射手型")]
    [Tooltip("射手型每次站定評估停幾秒（CSV: ObserveTime）。-1（留空）＝ 0.4~0.8 隨機；0 ＝ 不觀察，一進射程就舉槍、且沒有生成後的起手緩衝；正數 ＝ 固定秒數。只有 BrainType=Archer 會用到")]
    public float ObserveTime = -1f;

    [Tooltip("射手型的行為射程（CSV: ShootRange）。0（留空）＝ ArcherBrain 預設 5.25。只有 BrainType=Archer 會用到（Turret 也讀：留空＝7）")]
    public float ShootRange = 0f;

    [Tooltip("召喚物存活秒數（CSV: LifeSeconds）。只有 BrainType=Turret 用；留空/0 ＝ TurretBrain 預設 10 秒")]
    public float LifeSeconds = 0f;
    [Tooltip("召喚者血量比例（CSV: OwnerHpRatio）。>0 時經 SummonSystem 召喚出來，HP 上限＝召喚者最大血量 × 此值；0＝照 HP 欄")]
    public float OwnerHpRatio = 0f;

    [Tooltip("劇本同伴的攻擊方式（CSV: CompanionStyle）。留空＝近戰；Spin＝原地旋轉打周圍。只有 companion 叫出來的同伴會用")]
    public string CompanionStyle = "";
    [HideInInspector] public float AttackOffsetX;   // CSV AttackOffsetX：attack／slash 的水平補償（原圖 px），見 MonsterData
    [HideInInspector] public bool AttackFootLock;   // CSV AttackFootLock：attack 只量第一幀對齊腳底，見 MonsterData

    /// <summary>
    /// 目前被骨牢關著。由 <see cref="MonsterCage"/> 開關——**不要自己設**，
    /// 否則沒有人負責解除，那隻怪會永遠站著不動而且沒有任何錯誤訊息。
    /// </summary>
    [HideInInspector] public bool Caged;

    [Header("Weapon / Skill")]
    [Tooltip("這隻怪使用的武器 = WeaponTable 的 ID（CSV: MonsterData.Weapon 填數字）。Contact/空 = 只近戰接觸傷害、不掛武器。")]
    public int WeaponId = -1;
    // 怪物用武器的統一入口（召喚等技能走這裡；投射武器 Phase 2）。boss 級 Brain 透過 ctx.Self.WeaponUser 施放。
    public MonsterWeaponUser WeaponUser { get; private set; }
    private float _skillCastAnimUntil;   // < Time.time 前都播 attack 動畫（施放技能觸發，見 NotifySkillCast）

    /// <summary>程式逐格動畫器（route B 才有；舊 prefab 怪為 null）。Brain 要自己控動畫（如跳躍的 one-shot）時用。</summary>
    /// <summary>MonsterData.csv 的 ID（出生點填的那個數字）。給「依怪物種類找場上的怪」用（例：鏈動作 monsterNear）。</summary>
    public int DataId { get; private set; }
    public MonsterAnimator Anim => _monAnim;

    /// <summary>這隻怪的體型倍率（＝ `MonsterData.csv` 的 `Scale` 欄，實作上就是 `transform.localScale`）。</summary>
    public float BodyScale => Mathf.Abs(transform.localScale.y);

    /// <summary>
    /// 把「以體型 1 為基準寫在 CSV／常數裡的世界單位半徑」換算成這隻怪**實際**的半徑。
    ///
    /// <para>⭐⭐ <b>怪的所有 AOE 半徑一律走這支</b>（爆炸、踐踏、震波、未來任何範圍技）。
    /// 直接拿 CSV 的數字當世界單位是 PROBLEMS <b>F27</b> 的第一條死因：
    /// <b>寫死的世界單位在怪放大時不會跟著長</b>——怪的碰撞框、圖、連武器都 ×`Scale` 變大了，
    /// 只有那個常數沒有 ⇒ 相對縮水，大到某個體型就完全打不到人，而且**沒有任何錯誤訊息**。</para>
    ///
    /// <para>實例：`ZhaYu_Bomb` 的 `BombRadius` 1.8 固定不變，但引信是用**碰撞框的邊緣距離**判定的、
    /// 會隨體型長大 ⇒ `Scale` 1 時「引信一點著就在殺傷圈內」，放大到 1.5 之後引信觸發距離變成 2.43、
    /// 殺傷只到 2.30 ⇒ **炸了卻炸不到玩家**（作者 2026-09-22 回報）。</para>
    ///
    /// <para>⚠ 所以 CSV 的半徑欄（`BombRadius`／`LeapRadius`）語意是「**體型 1 時的半徑**」，
    /// 不是最終世界單位。填表時照體型 1 去想就好，放大縮小由這裡處理。完整記錄見 readme/PROBLEMS.md <b>F29</b>。</para>
    /// </summary>
    public float ScaledRadius(float baseRadius) => baseRadius * BodyScale;


    // ── 騰空（IAirborneVisual）──
    // 由 LeapSlamBrain 在跳躍期間每幀寫入「這一幀視覺被抬高了多少」，落地歸 0；
    // 飛行怪（FlyingBrain／BatBrain，§12）則**一直**有值（盤旋／倒吊的高度）。
    // BlobShadow 與 YSortByFeet 會把這段高度扣回地面（影子留在地上、排序不會誤判）。見 IAirborneVisual。
    // ⚠ 這是**純視覺**的高度：碰撞、傷害、尋徑全部照 transform 走，不因為「跳起來」而改變。
    [HideInInspector] public float AirborneVisualHeight;
    public float AirborneHeight => AirborneVisualHeight;

    // ── 不可中斷的演出（2026-09-18）──
    // 平常怪被打時的擊退窗口會**整段跳過 Think()**（見 readme/PROBLEMS.md F19），這對絕大多數 Brain 是對的
    // （被打飛的時候本來就不該還在做決策），但對**每幀自己算位移的演出**是致命的：
    // 跳躍踐踏的騰空只有 0.46 秒，玩家連射時擊退窗口首尾相連 ⇒ 那幾幀完全沒有位移 ⇒
    // 畫面上就是「蹲下、動畫演完、人還在原地」（作者 2026-09-18 實機回報「常常準備跳但沒跳出去」）。
    // Brain 在這種演出開始時把它設 true、結束設 false，期間 Think() 照跑。
    // ⚠ 這只讓「決策」不被跳過；擊退的**位移**還是照送（rb.velocity），要不要壓制由 Brain 自己決定
    //   （LeapSlamBrain 每幀直接寫 transform，等於自然壓制）。
    [HideInInspector] public bool SuppressKnockbackInterrupt;

    // ── Brain 接管攻擊姿勢（2026-09-18）──
    // 預設（false）＝既有行為：`HandleVisuals` 只要「目標距離 ≤ AttackRange 且有 attack 幀」就自動播攻擊動畫。
    // 那套的前提是「攻擊動畫純粹是貼身時的裝飾」，所以怪可以**一邊舉著劍一邊追著玩家跑**——
    // 作者 2026-09-18 實機回報「他已經舉起劍了，我躲閃，他竟然還能移動並保持舉劍的動作，太詭異」。
    // Brain 把這個設 true ＝「攻擊姿勢由我用 one-shot 全權控制」，`HandleVisuals` 不再自動判定，
    // 於是「進入攻擊動作 → 站定把動作做完 → 才能再移動」成立（見 MeleeChaseBrain）。
    // ⚠ 設了 true 就**一定**要自己播 attack，否則這隻怪永遠不會有攻擊動畫。
    // NotifySkillCast（召喚等技能的出手動作）不受影響，那條路仍然通。
    [HideInInspector] public bool BrainControlsAttackPose;

    // ── Brain 接管整個姿勢與朝向（2026-10-11，飛行模組）──
    // `HandleVisuals` 平常依「有沒有在位移」切 walk／idle。對飛行怪這是錯的：
    //   ‧ 懸停在空中時位移≈0 ⇒ 被切成 idle ＝ 血蝠的 idle 是「坐在地上」，畫面上就變成半空中坐著。
    //   ‧ 倒吊（Hang）根本不在那套判定的詞彙裡。
    // 所以 Brain 設 BrainPoseActive=true ＋ 每幀寫 BrainPose，`HandleVisuals` 就直接照播（喘息仍優先；one-shot 本來就壓過 SetState）。
    // 走路 fps 此時固定用正常移動速度餵（＝1 倍），振翅節奏不會因為懸停而變慢。
    // BrainFacing：0＝照舊（面向目標／FaceMovement）；+1＝面右；-1＝面左。俯衝時鎖方向用。
    // ⚠ 預設 false／0 ＝ 既有行為，既有怪一個像素都不會變。
    [HideInInspector] public bool BrainPoseActive;
    [HideInInspector] public MonsterAnimator.State BrainPose = MonsterAnimator.State.Walk;
    [HideInInspector] public int BrainFacing;

    // ── 無法被攻擊（虛體）形態（2026-10-13，血霧型）──
    // 菁英血衛士化成血霧追人時**完全無敵**，逼玩家只能在牠現身揮刀的那一段反擊（見 BloodMistBrain／BOSS_MODULE §13）。
    // 兩道防線：① 換到 Mist 層 ⇒ 所有用 LayerMask 找 Enemy 的武器（子彈/雷射/地面 AOE）**直接穿過**，不會撞上霧被吃掉；
    //           ② TakeDamage 開頭擋掉 ⇒ 接住不看層、直接呼叫 TakeDamage 的傷害來源。
    // ⚠ Kill()（自毀）不受影響——那是「怪自己把自己弄死」，不是被打。
    /// <summary>目前是否處於無法被攻擊的虛體形態（由 <see cref="SetUntargetable"/> 切換）。</summary>
    public bool IsUntargetable { get; private set; }
    int _layerBeforeUntargetable = -1;

    /// <summary>
    /// 進入／離開虛體形態。進入時把 GameObject 搬到 <see cref="MistLayer"/>（沒有那一層就不換、只靠 TakeDamage 防線），
    /// 離開時還原成進入前的層（可能是 Enemy，也可能是 Ally——被玩家召喚的友軍）。重複呼叫同一個值不做事。
    /// </summary>
    public void SetUntargetable(bool on)
    {
        if (IsUntargetable == on) return;
        IsUntargetable = on;
        if (on)
        {
            _layerBeforeUntargetable = gameObject.layer;
            if (MistLayer.Layer >= 0) gameObject.layer = MistLayer.Layer;
        }
        else if (_layerBeforeUntargetable >= 0)
        {
            gameObject.layer = _layerBeforeUntargetable;
            _layerBeforeUntargetable = -1;
        }
    }

    /// <summary>
    /// 受擊前攔截（2026-10-27 為聖子艾爾文的 dodge 加）：Brain 掛上這個 callback，**每一下傷害在結算前先問它**，
    /// 回傳 true ＝ 這一下被攔掉（不扣血、不閃白、不擊退、不跳數字）。
    /// <para>用途：子彈之外的攻擊（雷射、近戰、地面 AOE、落雷…）沒有「飛過來」的過程、無法提前預判，
    /// 只能在第一下打到的瞬間改成閃避——看起來一樣是閃掉了。子彈的提前預判在 Brain 自己做。</para>
    /// <para>呼叫順序在「虛體無敵」「劇本同伴」之後：已經無敵或是同伴就不會問。持續傷害（DOT）要不要攔由 Brain 自己看
    /// <c>CombatSystem.CurrentHitIsDot</c> 決定。null＝不攔（所有既有怪）。</para>
    /// </summary>
    [HideInInspector] public System.Func<float, Vector2, bool> DamageInterceptor;

    /// <summary>怪物成功施放一次技能（召喚等）時由 MonsterWeaponUser 呼叫：讓 attack 動畫演一小段，
    /// 即使怪離玩家很遠（如紅嫁衣邊逃邊召）也看得到出手動作。</summary>
    public void NotifySkillCast() => _skillCastAnimUntil = Time.time + SkillCastAnimSeconds;

    private float _pantFrom, _pantUntil;   // 這個區間內播 pant 動畫（大絕後的喘息破綻，見 PlayPant）

    /// <summary>放完大絕後的「喘息」破綻：<paramref name="delay"/> 秒後開始，播 <paramref name="seconds"/> 秒
    /// pant 動畫（優先度壓過攻擊／走路／發呆）。<paramref name="delay"/> 是留給「出手動作」的時間——
    /// pant 壓得過 attack，不延後的話施法動作會被當場蓋掉。
    ///
    /// <para>⚠ <b>刻意做成「呼叫一次就排程好」而不是每幀輪詢</b>：怪被打時的擊退窗口會**整段跳過 Think()**
    /// （見 readme/PROBLEMS.md F19），Brain 那邊「時間到了再切 pant」的寫法會在玩家猛打時延後甚至不觸發。
    /// 起訖時間交給本元件保管，動畫每幀自己判讀，就跟 Brain 有沒有被跳過完全無關。</para>
    ///
    /// <para><b>本方法只管動畫</b>——要不要同時停止行動由 Brain 決定（紅嫁衣是完全停擺）。
    /// 沒有 pant 圖的怪會自動退回 idle（見 MonsterAnimator 的退回規則），所以任何怪都能安全呼叫。</para></summary>
    public void PlayPant(float seconds, float delay = 0f)
    {
        _pantFrom = Time.time + Mathf.Max(0f, delay);
        _pantUntil = _pantFrom + Mathf.Max(0f, seconds);
    }

    /// <summary>目前是否在喘息破綻中（含尚未開始的延遲期間＝false）。</summary>
    public bool IsPanting => Time.time >= _pantFrom && Time.time < _pantUntil;

    // ── 可見身體的幾何（給「要對準腳下 / 要罩住身體」的特效用）──
    // ⚠⚠ **route B 怪物的 pivot 是畫布中心（0.5），不是腳底**——與玩家相反（玩家的 pivot 在腳底，見 BLOODLINE.md §2）。
    //    腳底對齊那套（MonsterSpriteLibrary.GetFrames）只把「各動作」拉到同一條腳底線，
    //    **基準幀的 pivot 刻意維持 0.5**，好讓角色的絕對位置與碰撞框完全不動。
    //    後果：**任何直接畫在 transform.position 的地面特效都會出現在角色半身高的位置**（＝胸口）。
    //    狂族皇家衛士實測：idle 可見底邊在畫布下緣往上 28px、pivot 在 128px ⇒ 差 100px，
    //    換算 PPU 102、再乘 Scale 1.3 ＝ **腳底在 transform 下方 1.27 世界單位**（可見高才 2.54）。
    //    作者 2026-09-18 回報「龜裂在怪物胸口播放而不是腳底」，根因就是這個。
    //    這是玩家版 PROBLEMS **E14** 的怪物版：**別拿 transform.position 當腳底，用下面這三個**。
    float _feetLocalY;        // 腳底相對 transform 的本地 Y（未乘 localScale）
    float _visibleLocalH;     // 可見身體的本地高度（未乘 localScale）
    bool  _geomReady;         // FitVisibleBoxCollider 算過了沒（走 AutoAdjustCollider 後備時為 false）

    /// <summary>可見身體高度（世界單位，已乘體型）。特效要「蓋住這隻怪」時用它當基準。</summary>
    public float VisibleBodyHeight
    {
        get
        {
            float scale = Mathf.Abs(transform.localScale.y);
            if (_geomReady && _visibleLocalH > 0.01f) return _visibleLocalH * scale;
            var col = GetComponent<Collider2D>();          // 後備：用碰撞框（含 HitboxPadding，略大一點）
            return col != null ? col.bounds.size.y : CharacterWorldHeight * scale;
        }
    }

    /// <summary>
    /// 角色**腳下站的位置**（可見身體的底部中心）。裂地、影子、落點標記這類「畫在地上」的東西一律對準這裡。
    /// <para>⚠ 不要用 <c>transform.position</c>——那是畫布中心，會讓特效浮在半身高的位置（見上方註解）。</para>
    /// </summary>
    public Vector2 FeetWorldPos
    {
        get
        {
            Vector3 p = transform.position;
            float scale = Mathf.Abs(transform.localScale.y);
            if (_geomReady) return new Vector2(p.x, p.y + _feetLocalY * scale);
            var col = GetComponent<Collider2D>();          // 後備：碰撞框底邊（再把 padding 的一半補回去）
            if (col != null) return new Vector2(p.x, col.bounds.min.y + HitboxPadding * 0.5f);
            return new Vector2(p.x, p.y);
        }
    }

    /// <summary>可見身體的中心。要「罩住身體」的光環/煙霧對齊這裡。</summary>
    public Vector2 BodyCenterWorldPos
    {
        get
        {
            Vector2 f = FeetWorldPos;
            return new Vector2(f.x, f.y + VisibleBodyHeight * 0.5f);
        }
    }

    [Header("Faction")]
    [Tooltip("陣營：Enemy=一般敵怪/boss/其召喚物(追玩家)；PlayerAlly=玩家召喚的協戰怪(追敵怪)；Neutral=中立 NPC(不打人不被打)。由 MonsterSpawner / NpcSpawner 設定。")]
    public MonsterFaction Faction = MonsterFaction.Enemy;

    [Tooltip("移動時面向「移動方向」而不是玩家（NPC 巡邏用：往右走就面右）。停下時仍面向感測範圍內的玩家。")]
    public bool FaceMovement = false;
    public bool IsDead => _isDead;

    /// <summary>
    /// 劇本同伴（2026-10-15 血狂之爭：選邊後跟著玩家走的首領）。由 <see cref="CompanionService"/> 設定。
    /// ‧ 不受任何傷害（TakeDamage 直接略過）；‧ 任何怪找目標時跳過它（FindNearestEnemy、EnemyContactDamage）；
    /// ‧ 它自己的接觸傷害＝MonsterData 的 ContactDamage（同伴列填 0 ⇒ 會揮、沒有殺傷力）。
    /// </summary>
    public bool IsCompanion { get; set; }
    public float CurrentHealth => _currentHealth;                       // 目前血量（給 boss Brain 判階段用）

    StatusController _status;   // 狀態效果（buff／debuff／DoT），Start 掛上；見 readme/STATUS_EFFECT.md
    /// <summary>身上的狀態效果（沒有狀態時元件是停用的，不花 Update）。</summary>
    public StatusController Status => _status;
    /// <summary>狀態效果的移速倍率（減速／疾行）。走 MonsterActuator 的移動已自動套用；飛行怪那類自己算位移的要自己乘。</summary>
    public float StatusMoveMultiplier => _status != null ? _status.MoveSpeedMultiplier : 1f;
    public float HealthFraction => MaxHealth > 0f ? _currentHealth / MaxHealth : 0f;  // 血量比例 0~1

    [Header("Speech / 說話")]
    // 遊戲中頭上會講的話（CSV: 句子1~句子4）；由 Initialize 從 MonsterData 帶入，有填才在 Start 掛 MonsterSpeech。
    [HideInInspector] public List<MonsterSpeechLine> SpeechLines;
    // 劇本同伴台詞（CSV CompanionLines／CompanionUrgeLines，2026-11-07）：只有 companion 叫出來的同伴會用（見 CompanionSpeech）。
    [HideInInspector] public List<string> CompanionLines;
    [HideInInspector] public List<string> CompanionUrgeLines;
    // 是否已發現玩家（發現後才開口說話）。一旦發現就維持 true（黏著；小房間內玩家不會真的甩開）。
    public bool IsAwareOfPlayer { get; private set; }
    // 是否為 boss（劇情要角）。由 Initialize 的 BrainType 判定；MonsterSpeech 用它把說話頻率加倍、幾乎必說。
    public bool IsBoss { get; private set; }

    // 全場活著的怪物登記表：接觸傷害與友軍找目標都靠它 + Physics2D.Distance，**不用 OverlapCircle**
    // ——專案全域 queriesStartInColliders=false，OverlapCircle 會漏抓「重疊在查詢起點」的貼身目標（見 PROBLEMS）。
    public static readonly List<MonsterController> Active = new List<MonsterController>();
    void OnEnable() { if (!Active.Contains(this)) Active.Add(this); }
    void OnDisable() { Active.Remove(this); }

    // 玩家 transform 快取（友軍跟隨用；玩家是常駐物件，找一次即可）。
    Transform _playerCache;
    public Transform PlayerTransform
    {
        get
        {
            if (_playerCache == null)
            {
                var p = GameObject.FindGameObjectWithTag("Player");
                if (p != null) _playerCache = p.transform;
            }
            return _playerCache;
        }
    }

    /// <summary>換掉決策機（MonsterSpawner 在 PlayerAlly 陣營時改掛 AllyBrain）。</summary>
    public void SetBrain(IMonsterBrain b) { if (b != null) _brain = b; }

    [Header("Death")]
    [Tooltip("死亡時播的特效 = VfxTable 的 ID；0 = 不播。檔名/張數/FPS 都在 VfxTable 那一列設定。")]
    public int DeathVfxId = 7;                    // VfxTable ID 7 = 怪物死亡（暫借爆炸圖）
    [Tooltip("死亡時把此旗標設為 true（給觸發鏈 requireFlag 用，例：殺了家人→killedFamily→新娘生氣分支）。" +
             "由地圖出生點的「死亡觸發旗標」欄填入、每個擺放各自設定；空＝不寫。")]
    public string DeathFlag;                       // 由 MonsterSpawner 從出生點 trigger 的 deathFlag 參數設定
    static VfxManager _vfx;                       // 全場唯一，快取共用（仿 DestructibleObject）

    [Header("Run / 關卡進度")]
    [Tooltip("本張地圖唯一的出生點 key（由 MapLoader 依 monsterSpawn 區域 id + 格座標產生）。有值＝一次性地圖出生的怪，" +
             "死亡時記進 RunProgress『已清』（本趟不再重生）；空＝召喚物、或「重複產生」的出生點，不記進度。")]
    public string SpawnKey;

    [Tooltip("死亡時掉寶（功德值＋機率藥）。由 MonsterSpawner 設定：一次性出生點＝true；重複產生的出生點＝true（但不記進度）；" +
             "召喚物＝false（防無限刷）。")]
    public bool DropsLoot;

    /// <summary>角色環境融合強度（1＝照全域、0＝不融合）。目前只有 NPC 從 NpcTable 的 EnvFusion 欄設定（NpcSpawner）。</summary>
    [HideInInspector] public float EnvFusionScale = 1f;

    [Header("Loot / 暫定掉寶（正式掉寶公式之後換；數值可調）")]
    [Tooltip("必掉功德值數量下限。")] public int lootMoneyMin = 1;
    [Tooltip("必掉功德值數量上限。")] public int lootMoneyMax = 5;
    [Tooltip("機率掉一瓶藥（小回血 201 / 小回魔 202，各半）。0~1。")]
    [Range(0f, 1f)] public float lootPotionChance = 0.35f;

    void Start()
    {
        _animator = GetComponent<Animator>();
        _spriteRenderer = GetComponent<SpriteRenderer>();
        _rb = GetComponent<Rigidbody2D>();
        
        if (_brain == null)
        {
            _currentHealth = MaxHealth;
            _sensor = gameObject.AddComponent<MonsterSensor>();
            _actuator = gameObject.AddComponent<MonsterActuator>();
            _brain = new ChaseBrain();
            AutoAdjustCollider();
        }

        _hitReaction = gameObject.AddComponent<HitReactionHandler>();
        _hitReaction.Configure(_spriteRenderer, _rb,
            InvincibleTimeMs, KnockbackThreshold, KnockbackPercent);
        if (Mathf.Abs(EnvFusionScale - 1f) > 0.0001f) _hitReaction.EnvFusionScale = EnvFusionScale;   // 只有表上有填的角色才動

        // 接觸傷害：碰到玩家就扣血（幾何重疊判定，見 EnemyContactDamage）。ContactDamage 由 Initialize 從 CSV 設定，
        // 手動放置的怪用預設值。Initialize 在 Start 之前由 MonsterSpawner 呼叫，故此時值已就緒。
        var contact = gameObject.AddComponent<EnemyContactDamage>();
        contact.Configure(ContactDamage, Faction, AttackInterval);

        // 狀態效果（buff／debuff／DoT）：每隻都掛，沒有狀態時元件停用、零 Update 成本（見 readme/STATUS_EFFECT.md）
        _status = GetComponent<StatusController>();
        if (_status == null) _status = gameObject.AddComponent<StatusController>();

        // 腳下影子（見 readme/SHADOW.md）
        if (GetComponent<BlobShadow>() == null) gameObject.AddComponent<BlobShadow>();

        // 常駐體光：暗地圖裡讓輪廓浮出來（見 MonsterSpawner.AttachMonsterGlow ／ readme/ATMOSPHERE.md）。
        // ⚠ **這是保險，正規入口在 MonsterSpawner.SpawnMonster**。兩邊都叫、方法自己判重不會掛兩顆。
        //    為什麼要保險：2026-09-04 加體光後，新娘房的 boss 與她的召喚物實機上沒有光，
        //    而走查所有已知生成路徑（地圖出生點／重生器／召喚）都該經過 SpawnMonster——既然對不上，
        //    就在「每隻怪一定會跑到」的這裡補一道，任何漏網的生成路徑都會被接住。
        // ⚠ **NPC 要排除**：NPC 沿用整套怪物地基（NpcSpawner 也 AddComponent<MonsterController>，
        //    連 BlobShadow/YSortByFeet 都是靠上面那幾行掛的），不擋掉的話 NPC 會跟著發鬼光。
        if (GetComponent<NpcAgent>() == null)
            MonsterSpawner.AttachMonsterGlow(gameObject, transform.localScale.y);

        // 依腳底 Y 動態排序，和地上物一起正確交錯遮蔽（見 MapDepthSort / YSortByFeet）。
        if (GetComponent<YSortByFeet>() == null) gameObject.AddComponent<YSortByFeet>();

        // 走路動畫速度跟著實際移動速度（避免腳滑；見 readme/CHARACTER_SETUP.md）。
        // ReferenceSpeed 設成這隻怪的正常移動速度 → 正常追擊時 1×，被放慢時動畫自動變慢。
        if (GetComponent<AnimatorSpeedByVelocity>() == null)
        {
            var asv = gameObject.AddComponent<AnimatorSpeedByVelocity>();
            var act = GetComponent<MonsterActuator>();
            if (act != null) asv.ReferenceSpeed = act.MoveSpeed;
        }

        // 遊戲中說話（見 MonsterSpeech / MonsterSpeechPanel）：CSV 有填句子才掛；發現玩家後才會開口。
        if (SpeechLines != null && SpeechLines.Count > 0 && GetComponent<MonsterSpeech>() == null)
            gameObject.AddComponent<MonsterSpeech>().Configure(this);

        // 路線 B：程式逐格動畫——依怪名載 idle/walk/attack 並播放（見 MonsterAnimator / MonsterSpriteLibrary）。
        // 只在「沒有 Unity Animator ＋ 有怪名」時啟用，避免和舊 prefab 的 Animator 同時搶著換 sprite：
        //   ‧ 量產怪（程式建、無 Animator、Initialize 給了怪名）→ 走這條（route B）。
        //   ‧ 舊 prefab 怪（自帶 Animator）→ 交給 Animator（下方 HandleVisuals 的 isMoving 後備）。
        if (_animator == null && !string.IsNullOrEmpty(MonsterName))
        {
            _monAnim = GetComponent<MonsterAnimator>();
            if (_monAnim == null) _monAnim = gameObject.AddComponent<MonsterAnimator>();
            var actForFps = GetComponent<MonsterActuator>();
            float refSpeed = actForFps != null ? actForFps.MoveSpeed : 3f;

            var lib = MonsterSpriteLibrary.Instance;

            // 顯示大小：與主角完全同一套邏輯——依 idle(取不到改 walk) 可見高度，把幀放大到 CharacterWorldHeight 世界高。
            // 所以「同一張圖丟主角或怪物資料夾，顯示就一樣大」。每隻怪特別的大小差異再用 CSV Scale（transform.localScale）當倍率。
            // CharacterWorldHeight <= 0 → 關閉自動換算（tileSize 1，沿用原生像素大小）。
            float tileSize = ComputeTileSize(lib, MonsterName, CharacterWorldHeight);

            _monAnim.Setup(MonsterName, AnimFPS, refSpeed, tileSize, IdleScale, WalkScale, AttackScale, JumpScale,
                           HangScale, IsFlyer, AttackOffsetX, AttackFootLock);

            // 碰撞框用同一個 tileSize 量 → 與放大後的 sprite 對齊（之後再 × transform.localScale = CSV Scale，一起縮放）。
            Vector2 vSize, vOff;
            if (lib.TryGetVisibleBox(MonsterName, "idle", tileSize, out vSize, out vOff)
                || lib.TryGetVisibleBox(MonsterName, "walk", tileSize, out vSize, out vOff))
                FitVisibleBoxCollider(vSize, vOff);
            else
                AutoAdjustCollider();   // 後備：用整張 sprite bounds（Setup 已指上第 0 幀）
        }
    }

    /// <summary>顯示倍率：依 idle（取不到改 walk）可見高度，把幀放大到 characterWorldHeight 世界高；≤0＝關閉自動換算（1）。生怪與預熱共用。</summary>
    static float ComputeTileSize(MonsterSpriteLibrary lib, string monsterName, float characterWorldHeight)
    {
        float tileSize = 1f;
        if (characterWorldHeight > 0f)
        {
            if (lib.TryGetVisibleBox(monsterName, "idle", 1f, out var vb, out _) && vb.y > 0.0001f)
                tileSize = characterWorldHeight / vb.y;
            else if (lib.TryGetVisibleBox(monsterName, "walk", 1f, out var wb, out _) && wb.y > 0.0001f)
                tileSize = characterWorldHeight / wb.y;
            tileSize = Mathf.Clamp(tileSize, 0.1f, 30f);
        }
        return tileSize;
    }

    /// <summary>
    /// **讀取頁預熱這種怪的外觀**（2026-11-07，PROBLEMS E45）：用跟生怪完全相同的參數（CSV 的 Name／逐動作倍率／
    /// BrainType 決定的飛行旗標／AttackOffsetX／AttackFootLock）把各動作 Sprite 與碰撞框的不透明像素框先建進快取。
    /// 之後這種怪第一次被生出來時就不必在那一幀建上百張 Sprite。⚠ 生怪那邊的參數改了，這裡要跟著改。
    /// </summary>
    public static void PrewarmVisuals(MonsterData d)
    {
        if (d == null || string.IsNullOrEmpty(d.Name)) return;
        var lib = MonsterSpriteLibrary.Instance;
        if (!lib.Has(d.Name, "idle") && !lib.Has(d.Name, "walk")) return;
        float tileSize = ComputeTileSize(lib, d.Name, DefaultCharacterWorldHeight);
        bool flyer = d.BrainType == "Flying" || d.BrainType == "Bat";   // 同 Initialize 裡設 IsFlyer 的兩個 case
        MonsterAnimator.PrewarmFrames(d.Name, tileSize, d.IdleScale, d.WalkScale, d.AttackScale, d.JumpScale, d.HangScale,
                                      flyer, d.AttackOffsetX, d.AttackFootLock);
        lib.TryGetVisibleBox(d.Name, "idle", tileSize, out _, out _);
        lib.TryGetVisibleBox(d.Name, "walk", tileSize, out _, out _);
        // 外觀元件自己的共用資源（第一隻生出來時才 Resources.Load 的那種）也一起暖好
        if (d.BrainType == "BloodMist") BloodMistVisual.Prewarm();
    }

    /// <summary>
    /// 把碰撞框設成貼合「圖的不透明像素」的 BoxCollider2D（size/offset 為 scale 1 的世界單位，
    /// 會隨怪物 transform 的 Scale 一起縮放，與顯示的圖對齊）。整體大小用 MonsterData 的 Scale 調、
    /// 鬆緊用 HitboxPadding 調。
    /// </summary>
    private void FitVisibleBoxCollider(Vector2 visSize, Vector2 visOffset)
    {
        // 身體框（貼合可見像素）：用於「打擊/接觸」幾何判定（玩家攻擊查詢 queriesHitTriggers=1 吃得到、
        // EnemyContactDamage 用 Physics2D.Distance 也吃得到，皆不受 trigger 影響）。
        if (_bodyCol == null)
        {
            var col = GetComponent<Collider2D>();
            _bodyCol = col as BoxCollider2D;
            if (_bodyCol == null)
            {
                if (col != null) Destroy(col);   // 萬一有別型 collider（如舊圓）→ 換成貼合的 Box
                _bodyCol = gameObject.AddComponent<BoxCollider2D>();
            }
        }
        _bodyCol.size = new Vector2(Mathf.Max(0.01f, visSize.x + HitboxPadding),
                                    Mathf.Max(0.01f, visSize.y + HitboxPadding));
        _bodyCol.offset = visOffset;

        // 所有怪一律靠 A* 導航、不做硬碰撞——身體框＋腳底框都設 trigger（只做「被打到／接觸傷害」的幾何判定，
        // `queriesHitTriggers=1`、`Physics2D.Distance` 都吃得到，不擋路）。怪永遠不會頂在牆/家具上卡死，只照 A*
        // 路徑平滑走；牆的迴避由 A*（路徑一定走在有淨空的可走格上）＋ DirectClear 的格視線保證，連通的圖不會穿牆。
        _bodyCol.isTrigger = true;
        if (_feetCol == null) _feetCol = gameObject.AddComponent<BoxCollider2D>();
        float feetH = Mathf.Clamp(visSize.x * 0.35f, 0.1f, 0.3f);
        float baseY = visOffset.y - visSize.y * 0.5f;   // 可見框底 = 腳的位置
        _feetLocalY = baseY;                            // 給 FeetWorldPos 用（見下方「可見身體的幾何」）
        _visibleLocalH = visSize.y;
        _geomReady = true;
        _feetCol.size = new Vector2(Mathf.Max(0.05f, visSize.x * 0.5f), feetH);
        _feetCol.offset = new Vector2(visOffset.x, baseY + feetH * 0.5f);
        _feetCol.isTrigger = true;
    }

    public void Initialize(MonsterData data)
    {
        MonsterName = data.Name;
        DataId = data.ID;
        MaxHealth = data.HP;
        _currentHealth = MaxHealth;

        InvincibleTimeMs = data.InvincibleTimeMs;
        IdleScale = data.IdleScale; WalkScale = data.WalkScale; AttackScale = data.AttackScale; JumpScale = data.JumpScale;
        HangScale = data.HangScale;
        KnockbackThreshold = data.KnockbackThreshold;
        KnockbackPercent = data.KnockbackPercent;

        ContactDamage = data.ContactDamage;
        AttackInterval = data.AttackInterval;
        DamageReductionPercent = data.DamageReduction;
        AnimFPS = data.AnimFPS;
        AttackHitFrame = data.AttackHitFrame;   // 揮舞型近戰的命中幀（留空＝張數×0.7 粗估）
        LeapDamage = data.LeapDamage;     // 跳躍踐踏（BrainType=LeapSlam）專用；其他怪留空＝用不到
        LeapRadius = data.LeapRadius;
        ReleaseFrame = data.ReleaseFrame; // 射手型的放彈幀（留空＝ArcherBrain 退路 14）
        BombDamage = data.BombDamage;     // 自爆型專用；其他怪留空＝用不到
        BombRadius = data.BombRadius;
        BombFuse = data.BombFuse;
        DropTableId = data.DropTableId;   // 掉落表（留空/0 ＝ 不掉寶）
        MoveTrailFx = data.MoveTrailFx;   // 移動拖尾特效（留空 ＝ 不掛）
        Controllable = data.Controllable; // 可否被骨牢那類定身抓住（留空＝可以）
        ObserveTime = data.ObserveTime;   // 射手型觀察秒數（留空＝-1＝原本的隨機；0＝不觀察）
        ShootRange = data.ShootRange;     // 射手型行為射程（留空＝0＝ArcherBrain 預設 5.25）
        OwnerHpRatio = data.OwnerHpRatio; // 召喚者血量比例（>0 ⇒ SummonSystem 生成後呼叫 ApplyOwnerHp）
        LifeSeconds = data.LifeSeconds;   // 召喚物存活秒數（只有 BrainType=Turret 用；留空＝TurretBrain 預設 10）
        AttackOffsetX = data.AttackOffsetX;
        AttackFootLock = data.AttackFootLock;
        CompanionStyle = data.CompanionStyle ?? "";   // 劇本同伴的攻擊方式（留空＝近戰，見 CompanionBrain）
        SpeechLines = data.SpeechLines;   // 遊戲中說話用（見 MonsterSpeech）
        CompanionLines = data.CompanionLines;         // 劇本同伴閒聊（見 CompanionSpeech）
        CompanionUrgeLines = data.CompanionUrgeLines; // 劇本同伴催促（本圖有傳送點被打開之後）

        _sensor = gameObject.GetComponent<MonsterSensor>();
        if (_sensor == null) _sensor = gameObject.AddComponent<MonsterSensor>();
        _sensor.DetectionRange = data.DetectionRange;   // 感測半徑資料化（CSV: DetectionRange）。boss 級 Brain 之後在 Think 內可再覆寫（如紅嫁衣→30）。
        
        _actuator = gameObject.GetComponent<MonsterActuator>();
        if (_actuator == null) _actuator = gameObject.AddComponent<MonsterActuator>();
        _actuator.MoveSpeed = data.Speed;   // 移動速度資料化（CSV: Speed）；走路動畫的 ReferenceSpeed 之後在 Start 自動讀這個值

        switch (data.BrainType)
        {
            case "Chase":
                _brain = new ChaseBrain();
                break;
            case "War":             // 三方陣營劇本的部族戰士：追最近的敵對目標（敵對怪或玩家）貼上互咬（見 WarBrain）
                _brain = new WarBrain();
                break;
            case "Pounce":          // 撲擊型（狗/狼/豹…）：觀望→蓄力→直線撲擊→收招（見 PounceBrain）
                _brain = new PounceBrain();
                break;
            case "MeleeChase":      // 近戰追擊：貼身才揮武器，**揮的期間站定把動作做完**才能再移動（見 MeleeChaseBrain）
                _brain = new MeleeChaseBrain();
                break;
            case "BloodMist":       // 血霧型（菁英血衛士）：遠了就化成無敵的血霧追過去，貼身才現身揮刀（見 BloodMistBrain）
                _brain = new BloodMistBrain();
                break;
            case "LeapSlam":        // 跳躍踐踏型：開場一次跳躍踐踏（落地裂地＋AOE），之後永久轉近戰追擊（見 LeapSlamBrain）
                _brain = new LeapSlamBrain();
                break;
            case "Archer":          // 射手型（弓/弩/火槍…）：評估「原地射得到嗎」→ 射不到才移動（見 ArcherBrain）
                _brain = new ArcherBrain();
                break;
            case "Turret":          // 固定砲台（墨子的機關塔，2026-11-24）：從土裡升起、不移動、射程內有敵怪就開火、時間到沉回土裡（見 TurretBrain）
                _brain = new TurretBrain();
                break;
            case "SuicideBomb":     // 自爆型：追到貼身 → 引信閃爍預告 → 一次性爆炸傷害圈＋自毀（見 SuicideBombBrain）
                _brain = new SuicideBombBrain();
                break;
            case "Flying":          // 飛行怪（泛用）：在出生點上空懸停 → 發現目標就盤旋 → 繞到側面俯衝 V 字攻擊（見 FlyingBrain）
                _brain = new FlyingBrain();
                IsFlyer = true;
                break;
            case "Bat":             // 蝙蝠類：飛行怪＋休息時倒吊在高處（hang），失去目標就飛到地圖上方另找地方倒吊（見 BatBrain）
                _brain = new BatBrain();
                IsFlyer = true;
                break;
            case "RedBridalGown":   // 紅嫁衣女殭屍 boss：逃跑＋召喚（見 RedBridalGownBrain）
                _brain = new RedBridalGownBrain();
                IsBoss = true;
                break;
            case "HolyPrinceElvin": // 聖子艾爾文（狂族頭目）：近戰追擊＋每 5 秒跳劈三向衝擊波＋受擊前閃避（3 秒冷卻）；50% 起每 10% 放一次五波血色衝擊波（見 HolyPrinceElvinBrain／BOSS_MODULE §16）
                _brain = new HolyPrinceElvinBrain();
                IsBoss = true;
                break;
            case "DukeCharlotte":   // 夏綠蒂公爵（血族頭目）：慢走＋原地旋轉射 8 方向血球＋跳躍砸地；50% 起每 10% 放一次旋轉衝刺反彈大絕（見 DukeCharlotteBrain／BOSS_MODULE §14）
                _brain = new DukeCharlotteBrain();
                IsBoss = true;
                break;
            case "BanyanTree":      // 榕樹妖 boss：不可直接打，玩家打牠的地刺反傷本體（見 BanyanTreeBrain）
                _brain = new BanyanTreeBrain();
                DeathVfxId = 0;        // 死亡用臉地上物的自訂燃燒演出（BanyanBossFace），不放一般死亡特效
                IsBoss = true;
                break;
            default:
                _brain = new ChaseBrain();
                break;
        }

        // 武器/技能：MonsterData.Weapon 填「WeaponTable 的 ID」時，掛上 MonsterWeaponUser（Contact/空/非數字 = 不掛）。
        WeaponId = (!string.IsNullOrWhiteSpace(data.Weapon) && int.TryParse(data.Weapon.Trim(), out int wid)) ? wid : -1;
        if (WeaponId > 0)
        {
            WeaponUser = GetComponent<MonsterWeaponUser>();
            if (WeaponUser == null) WeaponUser = gameObject.AddComponent<MonsterWeaponUser>();
            WeaponUser.Configure(this, WeaponId);
        }

        // 攻擊命中時給目標的狀態（MonsterData.ContactStatus，2026-11-18）：有填才掛觸發器（武器配方的 StatusLv 由 MonsterWeaponUser 解析時補）
        if (!string.IsNullOrWhiteSpace(data.ContactStatus))
        {
            var list = StatusSpec.ParseStatuses(data.ContactStatus, $"怪物 {data.ID}「{data.Name}」的 ContactStatus");
            if (list.Count > 0) StatusAttacker.Ensure(gameObject).SetDirectStatuses(list);
        }

        // 移動拖尾（CSV: MoveTrailFx）：填了才掛；解析不出任何一層時元件會自己停用。
        // ⚠ 這裡只 Configure，身寬是在 Update 才讀 collider 的——此刻碰撞框可能還沒量好（Setup 在後）。
        if (!string.IsNullOrWhiteSpace(MoveTrailFx))
        {
            var trail = GetComponent<MonsterMoveTrail>();
            if (trail == null) trail = gameObject.AddComponent<MonsterMoveTrail>();
            trail.Configure(this, MoveTrailFx);
        }

        AutoAdjustCollider();
    }

    private void AutoAdjustCollider()
    {
        SpriteRenderer sr = GetComponentInChildren<SpriteRenderer>();
        if (sr == null || sr.sprite == null) return;

        Collider2D col = GetComponent<Collider2D>();
        if (col == null) col = gameObject.AddComponent<BoxCollider2D>();

        if (col is BoxCollider2D box)
        {
            // 🟢 安全保護：確保 size 不會小於等於 0
            float sizeX = Mathf.Max(0.01f, sr.sprite.bounds.size.x + HitboxPadding);
            float sizeY = Mathf.Max(0.01f, sr.sprite.bounds.size.y + HitboxPadding);
            box.size = new Vector2(sizeX, sizeY);
            box.offset = sr.sprite.bounds.center;
        }
        else if (col is CircleCollider2D circle)
        {
            float maxDim = Mathf.Max(sr.sprite.bounds.size.x, sr.sprite.bounds.size.y);
            // 🟢 安全保護：確保 radius 不會小於等於 0
            circle.radius = Mathf.Max(0.005f, (maxDim / 2f) + (HitboxPadding / 2f));
            circle.offset = sr.sprite.bounds.center;
        }
        if (col != null) col.isTrigger = true;   // 所有怪：無硬碰撞、純 A* 導航
    }

    // 🟢 在編輯器中顯示紅色受擊範圍，方便即時調整
    private void OnDrawGizmosSelected()
    {
        Collider2D col = GetComponent<Collider2D>();
        if (col != null)
        {
            Gizmos.color = Color.red;
            if (col is BoxCollider2D box)
                Gizmos.DrawWireCube(transform.TransformPoint(box.offset), box.size);
            else if (col is CircleCollider2D circle)
                Gizmos.DrawWireSphere(transform.TransformPoint(circle.offset), circle.radius);
        }
    }

    // 上一幀是不是被控制（暈眩／冰凍）：解除的那一幀要把動畫定格解開
    bool _wasControlled;

    void Update()
    {
        if (_isDead) return;

        // ── 被控制（狀態效果：暈眩／冰凍，第⑤階段，readme/STATUS_EFFECT.md §2.8）──
        // 跟骨牢同一個思路：在總入口攔，不進各 Brain。不同的是**連攻擊一起鎖**（Brain 不想、不揮、接觸傷害也停，見 EnemyContactDamage）。
        // ‧ 冰凍：動畫定格在被凍的那一幀（MonsterAnimator.Paused）。
        // ‧ 暈眩：正在揮的那一下當場收掉、站回 idle（看得出「被打斷」）；頭上的漩渦圖示由 StatusVisuals 畫。
        // 速度每幀歸零（擊退也會被吃掉——凍住、暈住的怪原地不動）。Brain 的階段都有時間保底，解除後自己接得回去（同骨牢）。
        // 頭目（Controllable=0）根本不會上身，所以不用另外排除。
        if (_status != null && _status.IsControlled)
        {
            if (_rb != null) _rb.velocity = Vector2.zero;
            bool frozen = _status.IsFrozen;
            if (_monAnim != null)
            {
                _monAnim.Paused = frozen;
                if (!frozen && _monAnim.OneShotPlaying) _monAnim.CancelOneShot();
            }
            if (_status.IsBoundWalk)
            {
                // 束縛中被黑洞往中心拖（PullToward；黑洞每幀叫一次，沒人叫就停）。不轉向：面向維持被束縛那一刻的方向，
                // 所以往左走的怪不管黑洞在前面還是後面，都維持往左走的動作被拖過去（2026-11-25 作者）。
                if (_rb != null && Time.time - _pullStamp < PullKeepAlive) ApplyPull();
                // 束縛（古神黑洞，2026-11-25 作者）：被釘在原地、不能攻擊，但**原地播走路**（遠程怪打得到玩家也一樣）。
                // 不走 HandleVisuals：它看「實際位移」決定走／停，速度歸零後會播 idle。走路 fps 用正常移動速度餵，節奏才自然。
                if (_monAnim != null)
                    _monAnim.SetState(MonsterAnimator.State.Walk,
                        (_actuator != null && _actuator.MoveSpeed > 0.01f) ? _actuator.MoveSpeed : 3f);
            }
            else if (!frozen) HandleVisuals(null);   // 暈眩：不看任何目標：不舉刀、不轉身
            _wasControlled = true;
            return;
        }
        if (_wasControlled)
        {
            _wasControlled = false;
            if (_monAnim != null) _monAnim.Paused = false;
        }

        // ── 被定身（骨牢）：只鎖移動、**放行攻擊**（與玩家端 PlayerController.Bound 同一套規則）──
        // ⚠ 為什麼在這裡而不是在各 Brain 裡：移動是 Brain 透過 Actuator 下的，逐一去改每個 Brain
        //    一定會漏（而且之後每加一個新 Brain 都要記得處理）。在總入口攔一次才是單一真相。
        // ⚠ 2026-09-23 起：被關住時**正在揮的那一下播完就回 idle、不再起新的一刀**（作者拍板，見下方〈動作收尾〉）；
        //    「放行攻擊」剩下的是接觸傷害（EnemyContactDamage，不在這裡）。
        if (Caged)
        {
            if (_rb != null) _rb.velocity = Vector2.zero;
            // 動作收尾（2026-09-23 作者：「讓怪物把動作播完，然後就變回 idle 等待骨牢破碎再行動」）：
            // ‧ Brain 用 one-shot 播的揮砍（MeleeChase／LeapSlam）：Think 被跳過，沒人會來 CancelOneShot
            //   ⇒ 以前會一直定格在最後一幀直到骨牢碎掉。現在播完就由這裡收掉。
            // ‧ HandleVisuals 自動循環的 attack：轉成 one-shot 播到最後一幀，不會揮到一半被砍斷、也不會一直揮。
            // 收完之後 HandleVisuals(null)＝不看玩家：不再自動舉刀、也不轉身（籠心跟著翻面會讓籠子跳一下）。
            // ⚠ 放開後 Brain 自己的「播完了沒」判斷都有時間保底（_phaseUntil／_tEnd），被這裡提前收掉不會卡死。
            // ⚠ 接觸傷害（EnemyContactDamage）不在這裡，被關住貼身照樣會痛。
            if (_monAnim != null)
            {
                _monAnim.FinishAttackCycle();
                if (_monAnim.OneShotFinished) _monAnim.CancelOneShot();
            }
            HandleVisuals(null);
            return;
        }

        // 目標（統一查 FactionRelations）：
        //  ‧ enemyTarget＝最近的敵對怪：PlayerAlly 一直找；部族開戰後找（HasMonsterFoes）；其餘 null。
        //  ‧ playerTarget：PlayerAlly＝玩家本體（跟隨用）；會攻擊玩家的陣營＝感測範圍內的玩家；其餘 null
        //    （Neutral／和平期部族 AttacksPlayer=false → 不追蹤玩家，NPC「平時不看玩家」也靠這條）。
        Transform enemyTarget = FactionRelations.HasMonsterFoes(Faction) ? FindNearestEnemy() : null;
        Transform playerTarget = (Faction == MonsterFaction.PlayerAlly) ? PlayerTransform
                               : (FactionRelations.AttacksPlayer(Faction) ? _sensor.GetTargetPlayer() : null);

        // 發現玩家（或友軍發現敵怪）→ 記住，之後才允許說話（黏著，不再變回未發現）。
        if (!IsAwareOfPlayer && (playerTarget != null || enemyTarget != null)) IsAwareOfPlayer = true;

        // 擊退期間預設不做決策（F19）；但 Brain 正在演「不可中斷的動作」時照跑（見 SuppressKnockbackInterrupt）。
        if (_hitReaction == null || !_hitReaction.IsKnockedBack || SuppressKnockbackInterrupt)
        {
            var ctx = new MonsterContext
            {
                Self = this,
                Actuator = _actuator,
                Sensor = _sensor,
                Player = playerTarget,
                Enemy = enemyTarget,
                DeltaTime = Time.deltaTime,
            };
            _brain.Think(in ctx);
        }

        // 面向/攻擊動畫的對象：
        //  ‧ PlayerAlly（召喚物）：有敵怪就面向它，否則面向玩家（playerTarget 對它是「跟隨對象」，不是攻擊對象）。
        //  ‧ 其他（部族、一般怪）：面向**敵怪與玩家兩者較近的那個**——跟 Brain 選追擊目標的規則一致
        //    （MeleeChase／Pounce／Archer／LeapSlam… 都是 Nearest(ctx.Enemy, ctx.Player)）。
        //    2026-11-07 修：以前一律「有敵怪就面向敵怪」，血狂之爭狂族線的血族士兵追著玩家往左跑、臉卻一直朝右邊遠處的
        //    狂族守軍（倒退著追），等狂族守軍死光才恢復。見 PROBLEMS F42。
        Transform faceTarget;
        if (Faction == MonsterFaction.PlayerAlly || enemyTarget == null || playerTarget == null)
            faceTarget = enemyTarget != null ? enemyTarget : playerTarget;
        else
        {
            Vector2 me = transform.position;
            faceTarget = ((Vector2)enemyTarget.position - me).sqrMagnitude <= ((Vector2)playerTarget.position - me).sqrMagnitude
                ? enemyTarget : playerTarget;
        }
        HandleVisuals(faceTarget);
    }

    // 友軍找最近的敵怪：走登記表(不用 OverlapCircle，避開 queriesStartInColliders 貼身漏抓)。範圍 = 感知器 DetectionRange。
    public Transform FindNearestEnemy()
    {
        float range = (_sensor != null) ? _sensor.DetectionRange : 10f;
        float rangeSq = range * range;
        Transform best = null; float bestSq = float.MaxValue;
        var list = Active;
        for (int i = 0; i < list.Count; i++)
        {
            MonsterController mc = list[i];
            if (mc == null || mc == this || mc.IsDead || !FactionRelations.Hostile(Faction, mc.Faction)) continue;   // 「打得到的才是敵人」統一查 FactionRelations
            if (mc.IsCompanion) continue;   // 劇本同伴不會被任何怪當成目標（否則玩家能拿它當無敵盾牌）
            if (mc.IsUntargetable) continue;   // 虛體（血霧、墨家機關塔）打不到 → 不當目標，免得一群怪圍著它空揮（2026-11-25）
            float sq = ((Vector2)mc.transform.position - (Vector2)transform.position).sqrMagnitude;
            if (sq <= rangeSq && sq < bestSq) { bestSq = sq; best = mc.transform; }
        }
        return best;
    }

    /// <summary>FaceMovement 轉向門檻（世界單位/秒）：平滑後 X 速度超過才依移動方向轉向——擋掉幾乎純上下走時的左右亂翻。</summary>
    const float FaceMoveMinVelX = 0.05f;

    private void HandleVisuals(Transform player)
    {
        if (_spriteRenderer == null) return;

        // 「有沒有在移動」改看『實際位移速度』（每幀真的移動了多少），不看指令速度 _rb.velocity——
        // 逃跑/被卡在牆角時 velocity 仍是滿的 MoveSpeed 但位置沒變，會誤播走路（原地踏步）。
        // 玩家/怪物 Rigidbody2D 已開 Interpolate（見 PROBLEMS E5），transform.position 每幀平滑更新 → 位移量測穩定。
        Vector2 pos = transform.position;
        if (!_lastVisualPosInit) { _lastVisualPos = pos; _lastVisualPosInit = true; }
        float dt = Time.deltaTime;
        float rawSpeed = dt > 0.0001f ? Vector2.Distance(pos, _lastVisualPos) / dt : 0f;
        float moveDx = pos.x - _lastVisualPos.x;   // 本幀實際位移 X（FaceMovement 面向用；在覆寫前取）
        _lastVisualPos = pos;
        // 指數平滑：吃掉單幀抖動（物理步與畫面步不完全對齊時的零位移幀），避免走路/發呆一幀一跳。
        _visualSpeedEma = (dt > 0.0001f)
            ? Mathf.Lerp(_visualSpeedEma, rawSpeed, 1f - Mathf.Exp(-dt / 0.08f))
            : rawSpeed;
        // X 速度同樣平滑（FaceMovement 面向用）：不能看「本幀位移 > 0.002」——慢速 NPC（0.8/s）在高幀率下
        // 每幀位移就低於門檻，整趟都不轉向（F46）。看平滑後的速度＝與幀率無關。
        float rawVelX = dt > 0.0001f ? moveDx / dt : 0f;
        _visualVelXEma = (dt > 0.0001f)
            ? Mathf.Lerp(_visualVelXEma, rawVelX, 1f - Mathf.Exp(-dt / 0.08f))
            : rawVelX;
        float currentSpeed = _visualSpeedEma;
        bool moving = currentSpeed > MoveAnimThreshold;

        // 1. 狀態決策（路線 B）：在攻擊範圍內且有 attack 圖 → 攻擊；否則 移動→走路 / 靜止→發呆。
        //    沒有 attack 圖的怪不會被選到 Attack（Has 防呆），自然只演走路/發呆。
        if (_monAnim != null)
        {
            MonsterAnimator.State st;
            bool casting = Time.time < _skillCastAnimUntil;   // 施放技能中 → 出手動作（不限距離）
            // Brain 接管時不做自動判定（見 BrainControlsAttackPose）——那是「舉著劍追人」的來源。
            bool inAttackRange = !BrainControlsAttackPose && player != null
                && Vector2.Distance(transform.position, player.position) <= AttackRange;
            bool wantAttackPose = casting || inAttackRange;

            if (BrainPoseActive && !IsPanting)
                // Brain 接管姿勢（飛行怪：倒吊／振翅，見 BrainPoseActive）。one-shot 期間 SetState 本來就會被忽略。
                st = BrainPose;
            else if (IsPanting)
                // 喘息破綻最優先：壓過攻擊/走路/發呆。這段期間她就算被打得後退，畫面上也該是喘、不是走路。
                st = MonsterAnimator.State.Pant;
            else if (wantAttackPose && _monAnim.Has(MonsterAnimator.State.Attack))
                st = MonsterAnimator.State.Attack;            // 有 attack 幀 → 播真正的攻擊/施法動作
            else if (casting)
                // 施法但這隻怪沒有 attack 幀（如紅嫁衣的 attack 尚未 Sync 進 StreamingAssets）：
                // 退回播走路當「出手」表演，保留召喚時的動作感（不會像 idle 那樣完全不動）。
                // 只在 0.6s 召喚視窗內，平常靜止仍是 idle——不會回到「原地踏步」的舊 bug。
                st = MonsterAnimator.State.Walk;
            else if (moving) st = MonsterAnimator.State.Walk;
            else st = MonsterAnimator.State.Idle;

            // 走路 fps 平常跟實際位移連動；但「施法退回走路且原地不動」時改用正常移動速度餵，
            // 讓出手表演以正常節奏播（否則實際位移≈0 會被 fps 連動壓到最慢）。
            float animSpeed = currentSpeed;
            if (st == MonsterAnimator.State.Walk && ((casting && !moving) || BrainPoseActive))
                animSpeed = (_actuator != null && _actuator.MoveSpeed > 0.01f) ? _actuator.MoveSpeed : 3f;
            _monAnim.SetState(st, animSpeed);
        }

        // 舊路線後備：若這隻怪用的是自帶 Unity Animator 的 prefab，沿用 isMoving 驅動。
        if (_animator != null) _animator.SetBool("isMoving", moving);

        // 2. 左右翻轉 (Flip)：依玩家位置與「來源圖朝向」決定（與動畫系統無關；同 PlayerController.SetFacing）。
        //    來源朝右(SpriteSourceFacesRight=true)：面右=不翻(flipX=false)、面左=翻(true)；來源朝左：相反。
        //    FaceMovement（NPC 巡邏）：移動中面向「移動方向」（不然往右走、玩家在左，會邊倒退邊走）；
        //    停下時退回下面的「面向玩家」（玩家走近，NPC 轉頭看他）。
        if (BrainFacing != 0)
        {
            // Brain 指定朝向（飛行怪俯衝時鎖住方向，見 BrainFacing）
            _spriteRenderer.flipX = ((BrainFacing > 0) != SpriteSourceFacesRight);
        }
        else if (FaceMovement && moving && Mathf.Abs(_visualVelXEma) > FaceMoveMinVelX)
        {
            bool faceRight = _visualVelXEma > 0f;
            _spriteRenderer.flipX = (faceRight != SpriteSourceFacesRight);
        }
        else if (player != null)
        {
            bool faceRight = player.position.x > transform.position.x;
            _spriteRenderer.flipX = (faceRight != SpriteSourceFacesRight);
        }
    }

    public void TakeDamage(float amount, Vector2 hitDirection)
    {
        if (_isDead) return;
        if (IsUntargetable) return;   // 虛體形態（血霧）：完全無敵，不閃、不退、不跳數字（見 SetUntargetable）
        if (IsCompanion) return;   // 劇本同伴不會受傷（見 CompanionService）
        // 狀態效果 DoT 的一跳：不問閃避、不觸發受擊反應（無敵／閃白／擊退）、不跳一般數字（StatusController 合成一個 DoT 數字）
        bool statusTick = CombatSystem.CurrentHitIsStatusTick;
        if (!statusTick && DamageInterceptor != null && DamageInterceptor(amount, hitDirection)) return;   // Brain 攔下這一下（聖子艾爾文的 dodge）

        if (!statusTick && _hitReaction != null && !_hitReaction.TryHitReaction(amount, hitDirection))
            return;

        _currentHealth -= amount;
        CombatSystem.MarkHitLanded();   // 確實打進去了（狀態效果的「命中給狀態」看這個，見 CombatSystem.Apply）
        if (!CombatSystem.CurrentHitTheatrical && !statusTick)   // 演戲傷害（兩族互打 1/100）：不跳數字、不印 log（30 隻互毆會洗版）；白光閃爍照舊
        {
            DamageNumberManager.Show(gameObject, amount);   // 頭上跳傷害數字（已過無敵判定 = 確實吃到傷害）
            Debug.Log($"{MonsterName} took {amount} damage. HP: {_currentHealth}/{MaxHealth}");
        }

        if (_currentHealth <= 0)
        {
            Die();
        }
    }

    public void TakeDamage(float amount)
    {
        TakeDamage(amount, Vector2.zero);
    }

    /// <summary>
    /// **立刻致死**，略過受擊反應與無敵幀。走的仍然是既有的死亡流程
    /// （死亡特效／掉落／死亡旗標／RunProgress『已清』／召喚回收全部照跑），只是不經過 <see cref="TakeDamage"/>。
    ///
    /// <para>給「怪自己把自己弄死」的機制用——目前是自爆型（<see cref="SuicideBombBrain"/>）。</para>
    ///
    /// <para>⚠ **不要用 `TakeDamage(超大數字)` 代替**：那條路會先問 <c>HitReactionHandler.TryHitReaction</c>，
    /// 怪正處在無敵幀內就直接 return false、一滴血都不扣 ⇒ 變成「爆炸放了、怪沒死」，
    /// 而 Brain 已經進了終結狀態 ⇒ 牠會站在原地不動、不再追人也不再爆。
    /// 目前自爆怪的 `InvincibleTimeMs` 填 0 所以碰不到，但那是 CSV 隨時可以改的值，
    /// 不該讓「自爆會不會成功」取決於另一個欄位（同 PROBLEMS **F19**「無敵時間是一份隱形的行為預算」）。</para>
    /// </summary>
    public void Kill() => Die();

    /// <summary>
    /// 召喚物血量跟召喚者走（<see cref="OwnerHpRatio"/> &gt; 0 才有作用）：上限與目前血量都設成「召喚者最大血量 × 比例」。
    /// 由 <see cref="SummonSystem.Cast"/> 在生成後立刻呼叫（墨家機關塔＝玩家的 1/10，2026-11-24）。
    /// </summary>
    public void ApplyOwnerHp(float ownerMaxHealth)
    {
        if (_isDead || OwnerHpRatio <= 0f || ownerMaxHealth <= 0f) return;
        MaxHealth = Mathf.Max(1f, ownerMaxHealth * OwnerHpRatio);
        _currentHealth = MaxHealth;
    }

    /// <summary>作弊面板壓測用（第⑥階段）：把血量上限與目前血量直接設成指定值。正式流程不要呼叫。</summary>
    public void DebugSetHealth(float hp)
    {
        if (_isDead || hp <= 0f) return;
        MaxHealth = hp;
        _currentHealth = hp;
    }

    /// <summary>回血（狀態效果「回春」用）：不超過上限、死了不回。</summary>
    public void Heal(float amount)
    {
        if (_isDead || amount <= 0f) return;
        _currentHealth = Mathf.Min(MaxHealth, _currentHealth + amount);
    }

    // ── ICombatModifiers：怪物作為攻擊方無加成（1）；作為受擊方套用減傷掛勾（目前 CSV 預設 0 = 不減傷）──
    public float OutgoingDamageMultiplier(in DamageInfo info) => 1f;

    public float IncomingDamageMultiplier(in DamageInfo info)
    {
        float r = Mathf.Clamp(DamageReductionPercent, 0f, 90f);
        return 1f - r / 100f;
    }

    bool _dying;   // 已致死、待本幀 LateUpdate 才真正銷毀

    // ── 捲入死亡（2026-11-25，古神黑洞）──
    // 被「致死捲入」的地面特效打死時，不播一般死亡特效，改成一個旋轉縮小、捲進黑洞中心的殘影（SuckInDeathFx）；
    // 掉寶／功德值／死亡旗標／『已清』照常，只是改掉在黑洞中心（被吸進去了）。頭目（Controllable=0）不適用，照正常死亡。
    bool _suckIn;
    Vector2 _suckInCenter;

    // ── 被黑洞往中心拖（地面特效 PullSpeed，2026-11-25 古神黑洞）──
    // 只在「束縛」中生效（頭目不會被束縛，所以拖不動）。黑洞存在期間每幀呼叫 PullToward 續命；超過 PullKeepAlive 沒人叫就不再拖。
    const float PullKeepAlive = 0.15f;
    Vector2 _pullCenter;
    float _pullSpeed, _pullRadius;
    float _pullStamp = -99f;

    /// <summary>
    /// 這一幀把牠往 <paramref name="center"/>（地上的點）拖：**腳底**往中心走，越靠近越快（離中心 R 時 0.5 倍、到中心 1.5 倍 <paramref name="speed"/>），到了就停。
    /// 只有束縛中才會真的動（在 Update 的控制分支套用），面向不變。
    /// </summary>
    public void PullToward(Vector2 center, float speed, float radius)
    {
        _pullCenter = center; _pullSpeed = speed; _pullRadius = radius; _pullStamp = Time.time;
    }

    void ApplyPull()
    {
        Vector2 feet = FeetWorldPos;
        Vector2 to = _pullCenter - feet;
        float d = to.magnitude;
        if (d < 0.03f) { _rb.velocity = Vector2.zero; return; }
        float near = _pullRadius > 0.01f ? 1f - Mathf.Clamp01(d / _pullRadius) : 0f;
        float v = _pullSpeed * (0.5f + near);
        v = Mathf.Min(v, d / Mathf.Max(Time.deltaTime, 0.001f));   // 不衝過頭
        _rb.velocity = to / d * v;
    }

    /// <summary>
    /// 這一下已經把牠打死（<see cref="IsDead"/>）時，把死法改成「捲進 <paramref name="center"/>」。
    /// 只在致死那一幀、本幀 LateUpdate 之前呼叫才有效（傷害結算之後立刻叫）。頭目一律忽略。
    /// </summary>
    public void MarkSuckInDeath(Vector2 center)
    {
        if (!_isDead || !_dying || !Controllable) return;
        _suckIn = true;
        _suckInCenter = center;
    }

    /// <summary>
    /// 這一下已經把牠打死（<see cref="IsDead"/>）時，把死法改成「被蟲群吃光」（噬界蟲潮，2026-12-31）：不播一般死亡特效，
    /// 屍體溶掉與蟲群炸出來由 <c>SwarmTideField</c> 畫；掉寶／旗標／『已清』照常。頭目（Controllable=0）忽略、照正常死亡。
    /// 傷害結算之後立刻叫（同 <see cref="MarkSuckInDeath"/>）。
    /// </summary>
    public void MarkDevoured()
    {
        if (_isDead && _dying && Controllable) Devoured = true;
    }
    /// <summary>這一次的死法是被蟲群吃光（見 <see cref="MarkDevoured"/>）。</summary>
    public bool Devoured { get; private set; }

    // 致死：只標記，不立刻銷毀。真正的銷毀延到本幀 LateUpdate（所有 Update 跑完之後），
    // 這樣「殺死這隻怪的那一幀」，這隻怪自己的 EnemyContactDamage 仍會執行一次 → **死掉也能還手**。
    // ⇒ 兩隻怪一接觸，不管誰的 Update 先跑、不管攻速差多少，第一下一定雙方互換傷害（玻璃大炮撞上去也會一起受傷）。
    void Die()
    {
        if (_isDead) return;
        _isDead = true;    // 立刻停止行動（Update 提前 return）＋別的怪不再把它當目標（IsDead 過濾）
        _dying = true;     // 實際銷毀延到 LateUpdate

        // 榕樹妖：死亡不是「怪消失」而是一段燃燒演出（臉燒→消失→整棵樹此起彼落燒）。
        if (_brain is BanyanTreeBrain)
        {
            BanyanBossFace.Instance?.PlayDeath();
            BossSpike.CancelAll();   // 地刺立刻停止（含預警中/冒出中），不再傷人
        }

        // 召喚者（boss）死亡：回收還在場上的召喚分身（例：紅嫁衣的家人幽靈）。
        // ⚠ 用 GetComponents（複數）：一隻 boss 可能掛**不只一把**召喚武器——紅嫁衣除了平時那把，
        // 大絕「家人齊聚」另有一把獨立的（獨立名單＝獨立同時上限，見 RedBridalGownBrain）。
        // 只收第一個的話，大絕叫出來的 11 隻會在 boss 死後留在場上繼續追殺玩家（違反 BOSS_MODULE §6.7）。
        var weaponUsers = GetComponents<MonsterWeaponUser>();
        for (int i = 0; i < weaponUsers.Length; i++)
            if (weaponUsers[i] != null) weaponUsers[i].RecallSummons();
    }

    void LateUpdate()
    {
        if (!_dying) return;
        _dying = false;

        // 捲入死亡：先把殘影生出來（用牠此刻的樣子），再把自己搬到黑洞中心——下面的掉寶／清場血球都讀 transform.position，
        // 這樣寶物就落在黑洞中心。飛行怪的 transform 被抬高了 AirborneVisualHeight，搬的時候加回去，地面點才會在中心。
        if (_suckIn)
        {
            SuckInDeathFx.Spawn(_spriteRenderer, _suckInCenter);
            transform.position = new Vector3(_suckInCenter.x, _suckInCenter.y + Mathf.Max(0f, AirborneVisualHeight), transform.position.z);
        }

        // 死亡寫旗標（資料驅動）：例「殺了家人→killedFamily→新娘生氣分支」。旗標為空＝不寫。
        if (!string.IsNullOrEmpty(DeathFlag)) TriggerChain.SetFlag(DeathFlag);

        // 關卡進度＋掉寶：只對「地圖出生的敵怪」且在關卡 run 內處理。兩件事刻意分開判斷：
        //   ‧ 記進 RunProgress『已清』(有 SpawnKey)→ 本趟換圖回來不再重生（Boss 也走這條，死了不復生）。
        //     「重複產生」的出生點刻意不給 SpawnKey——不然第一波死光後就永遠不再生了。
        //   ‧ 掉寶 (DropsLoot)：擲 DropTable（一般小怪表 1 目前只掉錢 30%），掉在屍體位置、按 F 撿進背包（見 DropRunLoot）；另獨立擲一次血球（見 BloodOrb）。
        // 召喚物兩者都沒有，避免無限刷。
        // ⚠ 2026-11-07 修（PROBLEMS F45）：以前整段只認 `Faction == Enemy`，劇本部族（狼人／吸血鬼）死了**什麼都不掉**——
        //   血狂之爭整個模組的錢、首領必掉藥劑、隨機血球、清場血球全部沒有。
        //   現在：『已清』記錄＝任何有 SpawnKey 的地圖怪（召喚物／同伴／NPC 本來就沒有 SpawnKey）；
        //   掉寶＝死的那一刻「會攻擊玩家」的怪（Enemy，或非和平、非玩家結盟的那族）——結盟後我方守軍被殺不掉寶。
        if (Faction != MonsterFaction.PlayerAlly && Faction != MonsterFaction.Neutral
            && RunProgress.Exists && RunProgress.Instance.RunActive)
        {
            if (!string.IsNullOrEmpty(SpawnKey))
            {
                int mapId = MapManager.Instance != null ? MapManager.Instance.CurrentMapId : -1;
                RunProgress.Instance.MarkSpawnKilled(mapId, SpawnKey);
            }
            if (DropsLoot && FactionRelations.AttacksPlayer(Faction))
            {
                DropRunLoot();
                TryDropBloodOrb();
                // 清場血球：這隻若是本圖最後一隻（含波次全部打完）→ 掉 1~2 顆。全自動，見 MapClearReward。
                Vector2 groundPos = transform.position;
                groundPos.y -= Mathf.Max(0f, AirborneVisualHeight);
                MapClearReward.OnEnemyKilled(this, groundPos);
            }
        }

        // 死亡特效（VfxTable 的 DeathVfxId）：獨立 GameObject，不受怪物銷毀影響。捲入死亡不播（換成 SuckInDeathFx）。
        if (DeathVfxId > 0 && !_suckIn && !Devoured)
        {
            if (_vfx == null) _vfx = FindObjectOfType<VfxManager>();
            if (_vfx != null)
            {
                // 特效大小跟著怪物：縮放到「這隻怪的可見高度」（同招喚特效的做法，見 VfxManager.SpawnSizedToHeight）。
                if (_spriteRenderer != null && _spriteRenderer.bounds.size.y > 0.0001f)
                    _vfx.SpawnSizedToHeight(DeathVfxId, _spriteRenderer.bounds.center, _spriteRenderer.bounds.size.y);
                else
                    _vfx.Spawn(DeathVfxId, transform.position, 0f);
            }
            else Debug.LogWarning("[MonsterController] 場景找不到 VfxManager，死亡特效略過。");
        }

        Destroy(gameObject);
    }

    /// <summary>
    /// 掉寶：擲一次這隻怪的 <see cref="DropTableId"/>（<see cref="DropTable"/>），掉在屍體位置。
    /// 透過 InteractionManager.DropLoot 掉落，會自動登記進 RunProgress（沒撿的換圖回來還在）。
    ///
    /// <para>⚠ **`DropTableId` 留空／0 ＝ 完全不掉寶**（作者 2026-09-22 拍板）。
    /// 2026-09-22 之前這裡是寫死的「必掉銅錢 1~5 ＋ 35% 掉一瓶藥（201/202 各半）」，
    /// 現在那組住在 `DropTable.csv` 的 **ID 1**，既有的怪全部填 1 ⇒ 導入本身零行為變化。</para>
    ///
    /// <para>Inspector 上的 `lootMoneyMin/Max`／`lootPotionChance` 已經沒有人讀了，
    /// 留著只是為了不動到既有 prefab 的序列化資料；要調掉落請改 CSV。</para>
    /// </summary>
    // 血球：跟掉寶表互不相干、各擲各的（機率 BloodOrb.DropChancePercent，全域 10%）。
    // 跟掉寶共用同一層資格：DropTableId 留空/0 的怪（夢境教學怪、刻意不給獎勵的關卡）也不掉血球——作者拍板 2026-11-06。
    void TryDropBloodOrb()
    {
        if (!InteractionManager.Exists) return;
        if (DropTableId <= 0) return;
        if (!BloodOrb.RollDrop()) return;
        Vector2 pos = transform.position;
        pos.y -= Mathf.Max(0f, AirborneVisualHeight);   // 同 DropRunLoot：飛行怪掉在地面點
        InteractionManager.Instance.DropBloodOrb(pos);
    }

    void DropRunLoot()
    {
        if (!InteractionManager.Exists) return;
        if (DropTableId <= 0) return;            // 不掉寶（夢境教學怪、以及任何刻意不給獎勵的怪）

        var drops = DropTable.RollWithSpec(DropTableId);   // 帶規格：榕樹妖必掉的枯枝寫死珍品 [q=3]
        if (drops.Count == 0) return;

        var im = InteractionManager.Instance;
        Vector2 pos = transform.position;
        // 飛行怪／騰空中死亡：transform 被抬高了 AirborneHeight，寶物要掉在地面點（影子那裡），不是半空中。
        pos.y -= Mathf.Max(0f, AirborneVisualHeight);
        for (int i = 0; i < drops.Count; i++)
            im.DropLoot(drops[i].itemId, drops[i].count, pos, drops[i].spec);
    }
}