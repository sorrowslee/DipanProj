using System.Collections.Generic;
using UnityEngine;
using Sorrows.Ballistics;

/// <summary>
/// 怪物「使用一把武器」的統一入口（模組化 seam）。給 boss／強怪掛：<see cref="Configure"/> 指定
/// WeaponTable 的武器 ID，Brain 每幀呼叫 <see cref="TryUse"/> 決定是否施放；冷卻（配方 FireInterval）
/// 與召喚上限都在這裡結算，Brain 只管「想不想放」。
///
/// 依配方型別分派：
///   ‧ <c>Summon</c>  → 召喚（<see cref="SummonSystem"/>）。
///   ‧ <c>Normal</c>  → **直飛投射彈**（2026-09-17 接上）：走 <see cref="WeaponCastService"/>，
///     與玩家的 <c>ShootNormal</c> 是同一份彈道生成程式，所以分裂／反彈／追蹤／平行／穿透／軌跡
///     這些配方欄位對怪物一樣有效。第一個使用者＝狂族弩手（BrainType=Archer）拿「狂族十字弓」。
///   ‧ 其餘模式（Laser／Parabolic／SkyStrike／Chain／Orbital／Melee／Dash／GroundCast）仍是 Phase 2 的後續，
///     等它們一種一種搬進 WeaponCastService 之後，這裡不必改就會自動支援。
///
/// **怪物的子彈打得到誰**：由 <see cref="TryUse"/> 傳進來的 target 決定——碰撞層取「目標所在的那一層」
/// （射玩家＝Player 層，射敵對怪＝Enemy 層）。所以牠的箭天生不會被自己人擋住、也不會誤傷同伴，
/// 不需要在命中時再補一次陣營判斷。真正的「能不能傷害」仍由 <c>CombatSystem</c> 查 <c>FactionRelations</c> 決定。
///
/// 設計刻意「擁有者無關」：召喚邏輯只依賴 transform 位置與傳入的配方，
/// 未來要讓主角也能召喚，把 <see cref="TrySummon"/> 抽成共用靜態helper、雙方各持一份 alive 清單即可。
/// </summary>
public class MonsterWeaponUser : MonoBehaviour
{
    private MonsterController _owner;
    private int _weaponId = -1;
    private WeaponData _weapon;      // 懶解析：WeaponManager 開場才載好，故第一次 TryUse 時才抓
    private bool _resolved;
    private float _cooldown;         // 剩餘冷卻秒
    private readonly List<GameObject> _summoned = new List<GameObject>();  // 追蹤召喚出的分身（給同時上限用）
    private Collider2D _selfCol;     // 自己的身體框（算出手點用：從框外緣射出，箭才不會疊在身上）
    private VfxManager _vfx;         // 擊中特效用（懶取）
    private bool _vfxLookedUp;
    private int _envMask = -1;       // 障礙層（Environment + Water），與 MonsterActuator 同一份定義
    private bool _noPrefabWarned;
    private float _nextResolveAt;    // 下次可以重試解析的時間（WeaponManager 還沒載好時的節流）
    private bool _noManagerWarned;

    public void Configure(MonsterController owner, int weaponId)
    {
        _owner = owner;
        _weaponId = weaponId;
        _resolved = false;
        _weapon = null;
    }

    void Update()
    {
        if (_cooldown > 0f) _cooldown -= Time.deltaTime;
    }

    /// <summary>
    /// 確保武器已解析。**任何會看 <see cref="Ready"/> 或 <see cref="TryUse"/> 的路徑都要先經過這裡**——
    /// 起手緩衝是在 <see cref="Resolve"/> 裡才寫進 `_cooldown` 的，沒解析就問 Ready 會得到「冷卻是 0＝可以放」的假答案。
    /// （2026-09-17 的空砲 bug 就是這樣來的，見 readme/PROBLEMS.md **F25**。）
    /// </summary>
    private void EnsureResolved()
    {
        if (_resolved) return;
        if (Time.time < _nextResolveAt) return;   // WeaponManager 還沒載好，等一下再試
        Resolve();
    }

    private void Resolve()
    {
        if (_weaponId <= 0) { _resolved = true; return; }

        var wm = FindObjectOfType<WeaponManager>();
        if (wm == null)
        {
            // ⚠ 這是**時序問題**（WeaponManager 開場才載好），不是設定錯誤 ⇒ 不標記已解析、稍後重試。
            //   舊版在這裡就 _resolved = true，萬一怪比 WeaponManager 早一步初始化，牠這輩子都不會再嘗試解析武器。
            //   節流是為了避免每幀 FindObjectOfType。
            _nextResolveAt = Time.time + 0.5f;
            if (!_noManagerWarned)
            {
                _noManagerWarned = true;
                Debug.LogWarning("[MonsterWeaponUser] 場景暫時找不到 WeaponManager，稍後重試（若持續出現才是真的沒放）。");
            }
            return;
        }

        _resolved = true;   // 找得到 WeaponManager 之後才定案：以下失敗都是設定問題，重試也沒用
        _weapon = wm.GetWeapon(_weaponId);
        if (_weapon == null)
        {
            Debug.LogWarning($"[MonsterWeaponUser] 武器 ID {_weaponId} 在 WeaponTable 找不到。");
            return;
        }
        // 武器配方的狀態效果（StatusLv，2026-11-18）：怪物沒有珠子，配方起點就是總等級。有填才掛觸發器。
        var rcp = _weapon.Recipe;
        if (_owner != null && rcp != null && !string.IsNullOrEmpty(rcp.StatusLv))
        {
            var list = StatusSpec.ParseEffects(rcp.StatusLv, $"怪物武器 {_weaponId} 的配方 {rcp.ID} StatusLv");
            if (list.Count > 0)
            {
                var lv = new Dictionary<int, int>();
                foreach (var e in list) { lv.TryGetValue(e.Id, out int n); lv[e.Id] = n + e.Level; }
                var sa = StatusAttacker.Ensure(_owner.gameObject);
                sa.SetEffects(lv);
                sa.DmgFlat = rcp.StatusDmgFlat;
            }
        }
        // 起手緩衝：生成後先等一個冷卻週期才第一次施放，避免一冒出來就立刻出手。
        // 例外：CSV `ObserveTime` 填 0（射手「不觀察」）⇒ 連起手緩衝一起取消，一進射程就能出手（作者 2026-09-23 拍板）。
        //   只看 ==0：留空是 -1、填正數都照舊有緩衝。
        if (_owner != null && _owner.ObserveTime == 0f)
        {
            _cooldown = 0f;
            return;
        }
        float interval = (_weapon.Recipe != null && _weapon.Recipe.Data != null) ? _weapon.Recipe.Data.FireInterval : 1f;
        _cooldown = Mathf.Max(0.1f, interval);
    }

    /// <summary>
    /// 冷卻好了沒。
    /// ⚠ **這個 getter 有副作用：它會先確保武器已解析**。必須如此——起手緩衝是解析時才寫進冷卻的，
    /// 少了這一步，Brain 在怪剛生成時會得到 `Ready == true` 的假答案，
    /// 等它把出手動作演完才在 <see cref="TryUse"/> 裡撞上剛被寫入的冷卻 ⇒ **動作播了、東西沒出去**。
    /// </summary>
    public bool Ready
    {
        get { EnsureResolved(); return _cooldown <= 0f; }
    }

    /// <summary>
    /// 這把武器**實際子彈**的碰撞半徑（配方 `Radius`）。還沒解析好／不是投射武器時回 0。
    /// 給射手型 Brain 判斷「射不射得過去」用——判斷的寬度必須等於子彈真正的寬度（2026-10-11，PROBLEMS F37）。
    /// </summary>
    public float ProjectileRadius
    {
        get
        {
            EnsureResolved();
            return (_weapon != null && _weapon.Recipe != null && _weapon.Recipe.Data != null) ? _weapon.Recipe.Data.Radius : 0f;
        }
    }

    /// <summary>
    /// 這把武器的子彈**撞牆**用多寬判斷（2026-12-23 起跟打怪分開，見 BulletInstance.Walls.cs）：
    /// 一般＝中心細線（<see cref="BulletInstance.WallSkin"/>），會對牆反彈的維持整顆的 <see cref="ProjectileRadius"/>。
    /// 射手型 Brain 的「射不射得過去」讀這個——判斷與實際飛行要用同一把尺（PROBLEMS F37）。
    /// </summary>
    public float ProjectileWallRadius
    {
        get
        {
            float r = ProjectileRadius;
            if (r <= 0f) return 0f;
            var d = _weapon.Recipe.Data;
            bool bouncesOffWall = d.HasBounce && d.MaxBounces > 0
                && (_weapon.Recipe.BounceTarget == BounceTarget.Environment || _weapon.Recipe.BounceTarget == BounceTarget.All);
            return bouncesOffWall ? r : BulletInstance.WallSkin;
        }
    }

    /// <summary>出手點在牆裡時往哪退：碰撞框中心；牠貼著上方牆站、中心也在牆裡時改用腳下。</summary>
    private Vector2 SafeOrigin()
    {
        if (_selfCol == null) _selfCol = GetComponent<Collider2D>();
        Vector2 c = _selfCol != null ? (Vector2)_selfCol.bounds.center : (Vector2)transform.position;
        return (_owner != null && BulletInstance.IsInsideWall(c, _envMask)) ? _owner.FeetWorldPos : c;
    }

    /// <summary>
    /// Brain 呼叫：冷卻好了就依配方型別施放。回傳「這次是否真的施放」。
    /// <paramref name="target"/> 只有投射型武器需要（決定射向與子彈打得到哪一層）；召喚型忽略它。
    /// </summary>
    public bool TryUse(Transform target = null)
    {
        EnsureResolved();
        if (_weapon == null || _weapon.Recipe == null) return false;
        if (_cooldown > 0f) return false;

        RecipeEntry recipe = _weapon.Recipe;
        bool cast = false;

        if (recipe.Mode == WeaponMode.Summon)
            cast = TrySummon(recipe);
        else if (recipe.Mode == WeaponMode.Normal)
            cast = TryFireProjectile(recipe, target);
        else if (recipe.Mode == WeaponMode.Sweep)
            cast = TrySweep(target);
        else if (recipe.Mode == WeaponMode.Overhead)
            cast = TryOverhead(target);
        else
            Debug.LogWarning($"[MonsterWeaponUser] 武器 '{_weapon.Name}' 的模式 {recipe.Mode} 還沒搬進 WeaponCastService（見該檔說明），怪物暫時不能用。");

        if (cast)
        {
            float interval = (recipe.Data != null) ? recipe.Data.FireInterval : 1f;
            _cooldown = Mathf.Max(0.1f, interval);
            if (_owner != null) _owner.NotifySkillCast();   // 施法成功 → 讓怪演 attack 出手動作
            if (_owner != null && _owner.TryGetComponent<StatusAttacker>(out var sa)) sa.NotifyFire();   // 發射時觸發的狀態效果
        }
        return cast;
    }

    /// <summary>
    /// 從**指定的出手點**朝 <paramref name="target"/> 射一輪，可選擇在 Brain 這邊展開成扇形（2026-10-27 為聖子艾爾文加）。
    /// 只支援 <c>Mode=Normal</c>；冷卻規則與 <see cref="TryUse"/> 相同（配方 `FireInterval`）。
    ///
    /// <para><b>扇形</b>：<paramref name="fanCount"/> &gt; 1 時，以「出手點→目標」為中軸對稱展開，
    /// 相鄰兩道相隔 <paramref name="fanSpacingDeg"/> 度（總角度＝間隔 × (道數−1)），每一道各自走一次 <c>FireNormal</c>。
    /// 用途：大絕每一波隨機抽一組「幾道／間隔幾度」，不必每種組合各開一列配方。
    /// 配方本身的分裂欄（`SpreadCount`）仍然有效——兩者疊加，所以拿來做扇形的配方通常不填分裂。</para>
    ///
    /// <para><paramref name="fanRotateDeg"/>：整個扇形再轉幾度（正＝逆時針）。偶數道時中軸上沒有一道（正中是縫），
    /// 轉半個間隔就能讓其中一道正對目標（聖子艾爾文的大絕，2026-10-27）。</para>
    ///
    /// <para><b>出手點</b>：由 Brain 決定（例：劈砍落地那一刀的劍尖、貼地的高度），不走 <see cref="TryUse"/> 的「身體框外緣」。</para>
    ///
    /// <para>⚠ 與 <see cref="TryUse"/> 不同：<b>不呼叫 <c>NotifySkillCast</c></b>。呼叫端（Brain）自己在播出手動作，
    /// 再通知一次會讓 `HandleVisuals` 在 one-shot 收掉之後補演 0.6 秒 attack（劈完多揮一下）。</para>
    /// </summary>
    public bool TryUseAt(Transform target, Vector2 origin, int fanCount = 1, float fanSpacingDeg = 0f, float fanRotateDeg = 0f)
    {
        EnsureResolved();
        if (_weapon == null || _weapon.Recipe == null || target == null) return false;
        if (_cooldown > 0f) return false;
        RecipeEntry recipe = _weapon.Recipe;
        if (recipe.Mode != WeaponMode.Normal)
        {
            Debug.LogWarning($"[MonsterWeaponUser] TryUseAt 只支援 Normal 模式（武器 '{_weapon.Name}' 是 {recipe.Mode}）。");
            return false;
        }
        if (_weapon.BulletPrefab == null) return TryFireProjectile(recipe, target);   // 走原路印同一則警告

        Vector2 baseDir = (Vector2)target.position - origin;
        if (baseDir.sqrMagnitude < 0.0001f) baseDir = (Vector2)target.position - (Vector2)transform.position;
        if (baseDir.sqrMagnitude < 0.0001f) return false;
        baseDir.Normalize();

        if (_envMask == -1) _envMask = LayerMask.GetMask("Environment", "Water");
        int n = Mathf.Clamp(fanCount, 1, 32);
        bool any = false;
        for (int i = 0; i < n; i++)
        {
            float ang = (i - (n - 1) * 0.5f) * fanSpacingDeg + fanRotateDeg;
            Vector2 d = (Vector2)(Quaternion.Euler(0f, 0f, ang) * baseDir);
            var ctx = new WeaponCastService.CastContext
            {
                Owner        = gameObject,
                Origin       = origin,
                Direction    = d,
                OwnerScale   = 1f,
                TargetLayers = 1 << target.gameObject.layer,
                EnvLayer     = _envMask,
                OnHit        = OnProjectileHit,
                OnTrailPoint = null,
                SafeOrigin   = SafeOrigin(),
            };
            if (WeaponCastService.FireNormal(_weapon, recipe.Data, in ctx)) any = true;
        }
        if (any)
        {
            float interval = (recipe.Data != null) ? recipe.Data.FireInterval : 1f;
            _cooldown = Mathf.Max(0.1f, interval);
        }
        return any;
    }

    /// <summary>擁有者（boss）死亡時呼叫：回收所有還活著的召喚分身——boss 死了、招式（召喚物）也該及時撤掉。</summary>
    public void RecallSummons()
    {
        foreach (var go in _summoned)
            if (go != null) Destroy(go);
        _summoned.Clear();
    }

    // ── 投射型：直飛彈 ──────────────────────────────────────────────────────────
    /// <summary>
    /// 朝 <paramref name="target"/> 射一發。彈道／分裂／反彈／追蹤全部交給 <see cref="WeaponCastService"/>，
    /// 這裡只負責「怪物特有」的三件事：出手點、射向、以及命中之後對目標結算傷害。
    /// </summary>
    private bool TryFireProjectile(RecipeEntry recipe, Transform target)
    {
        if (target == null) return false;
        if (_weapon.BulletPrefab == null)
        {
            // BulletPrefab 由 WeaponManager 統一指派；沒有就代表 WeaponManager 的 Inspector 沒設 Bullet Prefab。
            if (!_noPrefabWarned)
            {
                _noPrefabWarned = true;
                Debug.LogWarning($"[MonsterWeaponUser] 武器 '{_weapon.Name}' 沒有 BulletPrefab（檢查場景 WeaponManager 的 Bullet Prefab 欄位），怪物射不出東西。");
            }
            return false;
        }

        Vector2 selfPos = transform.position;
        Vector2 dir = (Vector2)target.position - selfPos;
        if (dir.sqrMagnitude < 0.0001f) return false;
        dir.Normalize();

        if (_envMask == -1) _envMask = LayerMask.GetMask("Environment", "Water");

        // ⭐ 環狀爆發（發射時就分裂、扇形 ≥ 180°，例：夏綠蒂公爵的 8 方向血球 SpreadCount 8／SpreadAngle 315）
        //   要從**身體中心**出手，不是框外緣（2026-10-26）。
        //   分裂是在母彈的位置炸開的，從「朝目標的框外緣」出手 ⇒ 整圈的圓心偏到怪的前方（體型 2 時約 2.8 單位），
        //   看起來是在玩家面前憑空炸開，不是從她身上散開。單發／窄扇形照舊從框外緣出手（箭不該從肚子裡冒出來）。
        var pd = recipe.Data;
        bool radialBurst = pd != null && pd.HasSplit && pd.Timing == SplitTiming.OnSpawn && pd.SpreadAngle >= 180f;

        var ctx = new WeaponCastService.CastContext
        {
            Owner        = gameObject,
            Origin       = radialBurst ? selfPos : selfPos + dir * MuzzleOffset(),
            Direction    = dir,
            OwnerScale   = 1f,                              // 怪物體型不放大牠的箭（箭是武器的，不是牠身體的一部分）
            TargetLayers = 1 << target.gameObject.layer,    // 射玩家＝Player 層；射敵對怪＝Enemy 層
            EnvLayer     = _envMask,
            OnHit        = OnProjectileHit,
            OnTrailPoint = null,                            // 軌跡特效目前只有玩家武器在用
            SafeOrigin   = SafeOrigin(),                    // 貼牆朝牆邊射時，框外緣會落在牆裡
        };
        // ⚠ 回傳 FireNormal 的結果，不要無條件 return true：
        //   recipe.Data 是 null（配方沒建好）或武器沒有子彈圖時，子彈根本沒生成，
        //   無條件回 true 會讓上層以為射出去了 ⇒ 照樣進冷卻、照樣播動畫，變成**沒有任何警告的空砲**。
        return WeaponCastService.FireNormal(_weapon, recipe.Data, in ctx);
    }

    /// <summary>
    /// 出手點要推出自己的身體框，否則箭一生出來就疊在怪身上（看起來像從肚子裡冒出來）。
    /// 用碰撞框的實際大小算，換一隻體型差很多的怪也不必改數字。
    /// </summary>
    private float MuzzleOffset()
    {
        if (_selfCol == null) _selfCol = GetComponent<Collider2D>();
        return _selfCol != null ? _selfCol.bounds.extents.magnitude + 0.1f : 0.4f;
    }

    /// <summary>
    /// 子彈命中：對目標結算傷害＋播擊中特效。
    /// 傷害走中央 <c>CombatSystem</c>（它會查 <c>FactionRelations</c> 決定這一下算不算數、要不要打折），
    /// 所以這裡不做任何陣營判斷；打到牆這種沒有 IDamageable 的東西會自動被略過。
    /// </summary>
    private void OnProjectileHit(BulletInstance bullet, GameObject hitTarget, RaycastHit2D hit)
    {
        if (hitTarget == null || _weapon == null) return;

        // ⚠⚠ **這個 callback 的壽命比「射出它的那隻怪」長**：箭飛在半空中的時候，射手可能已經被打死、
        //    GameObject 已經被 Destroy。Unity 被 destroy 的物件在 C# 端**不是真的 null**（只有覆寫過的
        //    `==` 才看得出來），所以 `_weapon != null` 這種純 C# 欄位的檢查**完全擋不住**——
        //    一碰 `transform` / `gameObject` 就 MissingReferenceException。
        //    實測症狀：一次清掉一群弓箭手時，空中每一顆箭命中都拋一次，Console 整頁紅字（見 readme/PROBLEMS.md **F26**）。
        //    `this == null` 走的是 UnityEngine.Object 覆寫的 ==，這是唯一正確的判斷方式。
        if (this == null) return;

        // 擊退方向用「箭的飛行方向」而不是「從射手到目標」：箭可能已經反彈／追蹤過好幾次，射手也可能離很遠，
        // 沿飛行方向擊退才符合畫面。順帶也少一個對 transform 的依賴。
        Vector2 dir = (bullet != null && bullet.Velocity.sqrMagnitude > 0.0001f)
            ? bullet.Velocity.normalized
            : ((Vector2)hitTarget.transform.position - (Vector2)transform.position).normalized;

        CombatSystem.Apply(gameObject, hitTarget, _weapon.Damage, dir);

        if (_weapon.HitEffectID > 0)
        {
            if (!_vfxLookedUp) { _vfxLookedUp = true; _vfx = FindObjectOfType<VfxManager>(); }
            if (_vfx != null)
            {
                Vector2 at = (hit.point != Vector2.zero) ? hit.point
                           : (bullet != null ? (Vector2)bullet.transform.position : (Vector2)hitTarget.transform.position);
                // ⚠ 倍率用 CastVisualScale（平常 1），與玩家的 TrySpawnHitEffect 同一個規則——
                //   不是 BulletScale：那是「子彈圖」的放大倍率（血火咒 8），乘到擊中特效上會大到蓋住半個畫面（2026-10-11）。
                //   擊中特效的大小由 VfxTable 那一列的 Scale 決定。
                _vfx.Spawn(_weapon.HitEffectID, at, 0f, _weapon.CastVisualScale);
            }
        }
    }

    // ── 掃射（巨神兵式）：委派給玩家／怪物共用的 SweepStrike ─────────────────────
    /// <summary>
    /// 從自己頭頂上方的源點劈到腳底，再沿地面掃向 <paramref name="target"/>。
    /// 冷卻同其他武器＝配方 FireInterval（不等整發播完）。
    /// </summary>
    private bool TrySweep(Transform target)
    {
        if (target == null) return false;
        // 擋光束的只有牆（Environment）；水面不擋——光束是沿地面「照過去」的，不是在地上走。
        int wallMask = LayerMask.GetMask("Environment");

        MonsterController owner = _owner;
        Vector2 feet = owner != null ? owner.FeetWorldPos : (Vector2)transform.position;
        var ctx = new SweepStrike.Context
        {
            Owner        = gameObject,
            Feet         = feet,
            BodyHeight   = owner != null ? owner.VisibleBodyHeight : 1f,
            LiveFeet     = owner != null ? (System.Func<Vector2>)(() => owner.FeetWorldPos) : null,
            AimPoint     = target.position,
            OwnerScale   = 1f,                              // 同箭：光束是武器的，不隨怪物體型放大
            TargetLayers = 1 << target.gameObject.layer,    // 射玩家＝Player 層；射敵對怪＝Enemy 層
            EnvLayer     = wallMask,
        };
        return SweepStrike.Cast(_weapon, in ctx) >= 0f;
    }

    // ── 頭頂投彈（饕餮印）：委派給玩家／怪物共用的 OverheadDrop ─────────────────────
    readonly List<OverheadDrop.Target> _overheadTargets = new List<OverheadDrop.Target>();

    /// <summary>
    /// 範圍（配方 Range，從自己身上量）內的 <paramref name="target"/>（通常是玩家）與玩家的召喚物頭上冒出投彈者、吐炸彈落下。
    /// 範圍內沒有目標 ⇒ 不算施放（不進冷卻）。
    /// </summary>
    private bool TryOverhead(Transform target)
    {
        MonsterController owner = _owner;
        Vector2 center = owner != null ? owner.BodyCenterWorldPos : (Vector2)transform.position;
        float range = (_weapon.Recipe.Data != null) ? _weapon.Recipe.Data.BeamRange : RecipeEntry.OverheadDefaultRange;
        OverheadDrop.CollectFoesOfMonster(center, range, target, _overheadTargets);
        if (_overheadTargets.Count == 0) return false;

        // 打得到的層＝每個目標所在的層（玩家層＋友軍所在層）；陣營再由 CombatSystem 擋一次（不會炸到自己人）
        int mask = 0;
        foreach (var t in _overheadTargets) if (t.Go != null) mask |= 1 << t.Go.layer;
        var ctx = new OverheadDrop.Context
        {
            Owner        = gameObject,
            Center       = center,
            Targets      = _overheadTargets,
            TargetLayers = mask,
            EnvLayer     = 0,      // 怪物放的不炸地上物（同箭）
            OwnerScale   = 1f,     // 炸彈是武器的，不隨怪物體型放大
        };
        return OverheadDrop.Cast(_weapon, in ctx) > 0;
    }

    // 召喚：委派給玩家/怪物共用的 SummonSystem（同時上限用本元件自己的 _summoned 清單追蹤）。
    private bool TrySummon(RecipeEntry recipe)
    {
        int vfxId = (_weapon != null) ? _weapon.SummonEffectID : 0;
        return SummonSystem.Cast(gameObject, transform.position, recipe, _summoned, MonsterFaction.Enemy, vfxId);
    }
}