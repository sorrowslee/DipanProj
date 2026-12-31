using System;
using UnityEngine;
using Sorrows.Ballistics;

/// <summary>
/// **不綁擁有者的武器發射服務**（Phase 2 第一階段：Normal 直飛彈）。
///
/// 在這之前，「發射一發子彈」這件事只存在於 <c>PlayerController</c> 裡，整段綁死玩家：
/// 瞄準方向來自滑鼠、出手點來自血統體型、命中層寫死 <c>EnemyLayer</c>、傷害來源寫死 <c>gameObject</c>。
/// 所以怪物想用同一把武器射同一種子彈時無路可走（<see cref="MonsterWeaponUser"/> 舊版只好吐
/// 「投射型武器供怪物使用為 Phase 2」的 warning）。
///
/// 這支把「發射」本身抽出來：**誰射的、從哪射、往哪射、會打到哪一層、命中要做什麼**全部變成參數
/// （<see cref="CastContext"/>），玩家與怪物共用同一份彈道生成程式。
/// 於是「子彈怎麼飛」（分裂／反彈／追蹤／平行／穿透／軌跡）只有一份實作，改一次兩邊同時生效。
///
/// ⚠ **刻意留在呼叫端、沒有一起抽進來的**（它們本來就屬於「誰在射」而不是「怎麼射」）：
///   ‧ 瞄準方向與出手點——玩家是滑鼠＋`MuzzleWorldPos`，怪物是「我面向目標」；
///   ‧ 耗魔、集氣、連擊、能力珠覆寫——這些是玩家的資源系統，怪物沒有；
///   ‧ **命中之後要做什麼**——玩家要結算地面特效／子武器迸發／擊中特效（`HandleBulletHit`），
///     怪物只要對玩家結算傷害。所以 `OnHit` 是 callback 而不是寫死在這裡。
///     這是刻意的 seam：硬把玩家的命中鏈搬進來，會把 `TryTriggerSubWeapon`／`TryTriggerGroundEffect`
///     整串玩家專屬狀態一起拖過來，反而讓這支服務變成第二個 PlayerController。
///
/// **目前只支援 <see cref="WeaponMode.Normal"/>**（直飛彈，含分裂／反彈／追蹤／平行／穿透／軌跡）
/// 與 <see cref="WeaponMode.Boomerang"/>（迴旋：同一條路，只是多掛一個 <c>BoomerangBehavior</c>，見 <see cref="FireNormal"/>）。
/// Laser／Parabolic／SkyStrike／Chain／Orbital／Melee／Dash／GroundCast 仍住在 `PlayerController`，
/// 之後一種一種搬進來；搬的時候照同一個原則：幾何與彈道進來，資源與命中鏈留在呼叫端。
/// </summary>
public static class WeaponCastService
{
    /// <summary>一次扣扳機最多生幾顆子彈（平行 × 分裂）；超過就砍平行道數，遊戲不能因為珠子疊太多而卡死。</summary>
    public const int MaxBulletsPerTrigger = 128;

    /// <summary>平行彈從出生點散開到各自車道要幾秒（<c>LaneBehavior</c> 的側向速度衰減時間）。</summary>
    public const float ParallelFanOutSeconds = 0.15f;

    /// <summary>沿牆滑的角度（度，2026-12-23）：玩家的子彈跟牆面夾角小於這個就沿牆滑、不消失。全遊戲一個值；調大＝更不容易撞牆沒。</summary>
    public const float WallSlideAngle = 30f;

    // 平行道數被砍的 warning 只印一次（原本是 PlayerController 的實例欄位；服務是靜態的，所以改成靜態旗標）。
    private static bool _parallelCapWarned;

    /// <summary>
    /// 一次發射所需的「誰、從哪、往哪、打得到誰」。刻意做成 struct：每發射一次填一份，不留狀態。
    /// </summary>
    public struct CastContext
    {
        /// <summary>誰射的。當成傷害來源（<c>CombatSystem.Apply</c> 的 source）與「不要打到自己」的判斷依據。</summary>
        public GameObject Owner;

        /// <summary>出手點（世界座標）。玩家＝`MuzzleWorldPos`，怪物＝自己的身體中心偏目標方向。</summary>
        public Vector2 Origin;

        /// <summary>射向（不需先正規化）。</summary>
        public Vector2 Direction;

        /// <summary>擁有者的體型倍率，乘進子彈大小。玩家＝`PlayerScale`；怪物填 1 即可（怪物體型不該放大牠的箭）。</summary>
        public float OwnerScale;

        /// <summary>
        /// 這發子彈「會打到」的目標層。玩家射＝怪物層；怪物射＝玩家層。
        /// ⚠ 這一欄就是「怪物的箭不會射到自己人、玩家的劍不會打到自己」的全部秘密——
        /// 不要在命中 callback 裡補判斷，讓 layer 先擋掉才不會每發子彈都做無謂的計算。
        /// </summary>
        public LayerMask TargetLayers;

        /// <summary>環境（牆／障礙物）層。子彈撞牆、以及 `BlockedByEnvironment` 的穿透判定都用它。</summary>
        public LayerMask EnvLayer;

        /// <summary>命中任何東西時的 callback（`BulletInstance`／命中物／`RaycastHit2D`）。</summary>
        public Action<BulletInstance, GameObject, RaycastHit2D> OnHit;

        /// <summary>沿飛行路徑每隔 `TrailStep` 距離觸發一次（地刺武器用；沒有就傳 null）。</summary>
        public Action<BulletInstance, Vector2> OnTrailPoint;

        /// <summary>
        /// 迴旋（<see cref="WeaponMode.Boomerang"/>）回程要飛向的點。玩家＝身體中心（`BodyCenterWorldPos`，
        /// 不是 transform.position——那是腳底，見 PROBLEMS E14）。留 null＝<see cref="Owner"/> 的 position。
        /// 只在 <see cref="Owner"/> 還活著時才會被呼叫。其他模式不讀。
        /// </summary>
        public Func<Vector2> ReturnPoint;
        /// <summary>
        /// 子彈結束（撞停或時間到）時呼叫（2026-12-16 太歲彈的結束爆炸）。沒有就傳 null。
        /// 直接傳進 <c>BallisticsEngine.Spawn</c>——出生就貼著目標的子彈在 Spawn 裡面就結束了，回來才掛會漏掉。
        /// </summary>
        public Action<BulletInstance, Vector2, BulletEndReason> OnEnd;

        /// <summary>
        /// 施放者**站的地方**（碰撞圓中心，一定是空的）。出手點落在牆裡、或中間隔著牆時，往這裡退到牆前再發射。null＝不退。
        /// ⚠ 不要給身體中心：體型大的血統貼著上方牆站時，身體中心自己就在牆裡。
        /// </summary>
        public Vector2? SafeOrigin;
        /// <summary>true＝只有出手點自己在牆裡才退（浮游武器的本體可以飄在桌子另一邊）。</summary>
        public bool PullOnlyIfInside;
        /// <summary>
        /// 玩家射的（2026-12-23）：斜撞會沿牆滑（<see cref="SlideAngleFor"/>）、旁邊掃過的可破壞地上物照樣打。
        /// 怪物的子彈不滑（走廊裡才躲得掉）、不打地上物，只套用「撞牆用中心細線」。
        /// </summary>
        public bool PlayerShot;
    }

    /// <summary>
    /// 這把武器沿牆滑的角度。**撞牆會觸發效果的不滑**（撞牆迸發子武器／放地面特效／打中才分裂）——滑過去就永遠不觸發了。
    /// 會對牆反彈的不用在這裡排除：彈道套件看到會反彈就整顆維持舊判定。
    /// </summary>
    public static float SlideAngleFor(RecipeEntry recipe, ProjectileData data)
    {
        if (recipe != null)
        {
            if (recipe.SubWeaponOnHit > 0 && recipe.SubWeaponHitTarget != SubWeaponHitTarget.Enemy) return 0f;
            bool ground = recipe.GroundEffectID > 0 || (recipe.GroundEffectPool != null && recipe.GroundEffectPool.Length > 0);
            if (ground && (recipe.GroundEffectHitTarget == GroundEffectHitTarget.Environment || recipe.GroundEffectHitTarget == GroundEffectHitTarget.Any)) return 0f;
        }
        if (data != null && data.HasSplit && data.Timing == SplitTiming.OnHit) return 0f;
        return WallSlideAngle;
    }

    /// <summary>
    /// 發射一次 Normal 直飛彈（依配方可能是好幾道平行、每道再分裂成好幾顆）。
    /// 幾何與行為全部由 <paramref name="weapon"/>／<paramref name="recipe"/> 決定，與誰射的無關。
    /// </summary>
    /// <returns>
    /// **這次有沒有真的生出子彈**。呼叫端（尤其是怪物）要據此決定要不要進冷卻／播出手動畫——
    /// 回 false 卻照樣進冷卻、照樣播動畫，畫面上就是「動作演了、東西沒出去」的空砲
    /// （見 readme/PROBLEMS.md **F25**）。
    /// </returns>
    /// <summary>
    /// 武器表 <c>FlameStyleID</c>（2026-11-18，DipanVfx）：子彈身上燒一團 shader 火。
    /// 所有「生出子彈」的地方都呼叫這支（一般／環繞／拋物線／命中迸發／重疊分裂…），規則一致：有填就燒。
    /// 分裂出來的子彈會從母彈複製標記，自己也燒（見 <see cref="Dipan.Vfx.FlameHost"/>）。
    /// <paramref name="ownerScale"/>＝施放者體型；集氣放大另外乘武器的 <c>CastVisualScale</c>。
    /// </summary>
    public static void AttachFlame(WeaponData weapon, BulletInstance bullet, float ownerScale)
    {
        if (weapon == null || bullet == null || weapon.FlameStyleID <= 0) return;
        float visual = weapon.CastVisualScale > 0f ? weapon.CastVisualScale : 1f;
        Dipan.Vfx.FlameHost.Add(bullet.gameObject, weapon.FlameStyleID, (ownerScale > 0f ? ownerScale : 1f) * visual);
    }

    public static bool FireNormal(WeaponData weapon, ProjectileData recipe, in CastContext ctx)
    {
        if (weapon == null || recipe == null || weapon.BulletPrefab == null) return false;

        Vector2 dir = ctx.Direction.sqrMagnitude > 0.0001f ? ctx.Direction.normalized : Vector2.right;

        LayerMask collisionMask = ctx.EnvLayer | ctx.TargetLayers;
        LayerMask pierceableLayers = ResolvePierceableLayers(weapon.Recipe, ctx.TargetLayers, ctx.EnvLayer);
        LayerMask nonBounceLayers = ResolveNonBounceLayers(weapon.Recipe != null ? weapon.Recipe.BounceTarget : BounceTarget.None,
                                                          ctx.TargetLayers, ctx.EnvLayer);

        // 出手點在牆裡／隔著牆 ⇒ 退到牆前（貼牆站、體型大的血統、從腳前出發的招式）。穿牆的配方不用退。
        Vector2 origin = ctx.Origin;
        if (ctx.SafeOrigin.HasValue && (pierceableLayers.value & ctx.EnvLayer.value) == 0)
            origin = BulletInstance.PullOutOfWall(origin, ctx.SafeOrigin.Value, ctx.EnvLayer, ctx.PullOnlyIfInside);

        float ownerScale = ctx.OwnerScale > 0.0001f ? ctx.OwnerScale : 1f;
        Vector3 bulletScale = weapon.BulletPrefab.transform.localScale * ownerScale * weapon.BulletScale;
        // 沿路冒地刺／岩漿柱的武器（TrailSpikeID）：判定半徑跟柱子一起吃 BulletScale（須彌珠；2026-12-18 作者：旱魃印＝基礎版＋須彌等級）。
        // 其他一般子彈維持只看配方 Radius（BulletScale 只縮放子彈物件，判定不變）。
        // 墜神爪（BulletStyle=ClawWave，2026-12-22）同理：衝擊波吃 BulletScale（須彌珠），判定一起放大（夢境版＝玩家版＋須彌）。
        bool clawWave = ClawWaveShot.IsKnownStyle(weapon.BulletStyle);
        // 噬界蟲潮（BulletStyle=SwarmTide，2026-12-31）同理：蟲潮的寬度與判定都吃 BulletScale。
        bool swarmTide = SwarmTideShot.IsKnownStyle(weapon.BulletStyle);
        float radiusScale = (weapon.TrailSpikeID > 0 || clawWave || swarmTide) && weapon.BulletScale > 0f ? weapon.BulletScale : 1f;

        // 平行彈：每一道都從同一個出生點出生（不會生在牆裡），掛 LaneBehavior 讓它飛出去
        // ParallelFanOutSeconds 秒內散開到自己的車道再拉直。
        // 工廠每顆子彈給一個新實例；OnSpawn 分裂出的子彈會由 BallisticsEngine 繼承同一個工廠（整排一起散開）。
        int perLane = (recipe.HasSplit && recipe.Timing == SplitTiming.OnSpawn) ? Mathf.Max(1, recipe.SplitCount) : 1;
        float[] lanes = ParallelOffsets(weapon.Recipe, perLane);
        Vector2 perp = new Vector2(-dir.y, dir.x);

        // 迴旋：每顆子彈掛一個 BoomerangBehavior（有狀態，所以用工廠每顆給新實例）。
        // 迴旋模式的 ParallelCount 是無效欄 ⇒ lanes 只有一道、偏移 0 ⇒ 不會和 LaneBehavior 搶同一個工廠插座。
        // ⚠ lambda 不能捕捉 in 參數，所以先把要用的東西複製成區域變數。
        Func<IBulletBehavior> boomerang = null;
        if (weapon.Recipe != null && weapon.Recipe.Mode == WeaponMode.Boomerang)
        {
            Transform owner = ctx.Owner != null ? ctx.Owner.transform : null;
            if (owner == null) return false;   // 沒有擁有者就沒有地方可以回來
            Func<Vector2> returnPoint = ctx.ReturnPoint;
            float range = recipe.BeamRange > 0f ? recipe.BeamRange : RecipeEntry.BoomerangDefaultRange;   // CSV 的 Range（已套遠射珠）
            int trips = Mathf.Max(1, weapon.Recipe.BoomerangCount);
            boomerang = () => new BoomerangBehavior(owner, returnPoint, range, trips);
        }

        // 墜神爪：一發一個外觀管理（衝擊波／爪痕／出手地裂與衝擊環／餘震）。多道而且沒有「發射時分裂」＝箭形爪陣：
        // 最靠中間那道領頭、先生；其他道跟著領頭走過的路（ClawWaveMotion）。有分裂時退回一般平行彈（各自散開、各自追蹤）。
        ClawWaveShot clawShot = null;
        ClawFormation formation = null;
        int leaderLane = 0;
        float laneSpacing = 0f;
        float clawLift = 0f;
        if (clawWave)
        {
            clawLift = ClawWaveShot.GroundLift(recipe);
            clawShot = ClawWaveShot.Begin(origin - Vector2.up * clawLift, dir, ownerScale, weapon.BulletScale, recipe.LifeTime);
            for (int i = 1; i < lanes.Length; i++) if (Mathf.Abs(lanes[i]) < Mathf.Abs(lanes[leaderLane])) leaderLane = i;
            if (lanes.Length > 1) laneSpacing = Mathf.Abs(lanes[1] - lanes[0]);
            if (lanes.Length > 1 && perLane == 1 && boomerang == null) formation = new ClawFormation { LeaderOffset = lanes[leaderLane] };
        }

        // 噬界蟲潮：一發一個玩法管理（誰被咬、傳染給誰），每顆隱形子彈＝一股蟲潮的頭
        SwarmTideShot swarmShot = swarmTide ? SwarmTideShot.Begin(weapon, recipe, in ctx, origin, radiusScale, lanes.Length * perLane) : null;
        if (swarmTide && swarmShot == null) return false;

        int spawned = 0;
        for (int ii = 0; ii < lanes.Length; ii++)
        {
            int i = formation != null ? (ii == 0 ? leaderLane : (ii <= leaderLane ? ii - 1 : ii)) : ii;   // 爪陣：領頭先生
            Vector2 lateral = perp * lanes[i];
            Func<IBulletBehavior> lane = lanes[i] != 0f
                ? () => new LaneBehavior(lateral, ParallelFanOutSeconds)
                : (Func<IBulletBehavior>)null;
            float laneScale = 1f;
            if (clawWave)
            {
                if (formation != null)
                {
                    float units = laneSpacing > 1e-4f ? Mathf.Abs(lanes[i]) / laneSpacing : 0f;
                    laneScale = ClawWaveMotion.LaneScale(units, lanes.Length);
                    if (i == leaderLane) lane = () => new ClawLaneBehavior(ClawLaneBehavior.Role.Leader, formation);
                    else
                    {
                        float rel = lanes[i] - lanes[leaderLane];
                        float back = laneSpacing > 1e-4f ? ClawWaveMotion.FormationBack * ownerScale * (Mathf.Abs(lanes[i]) - Mathf.Abs(lanes[leaderLane])) / laneSpacing : 0f;
                        lane = () => new ClawLaneBehavior(ClawLaneBehavior.Role.Follower, formation, rel, back);
                    }
                }
                else if (lanes[i] != 0f) lane = () => new ClawLaneBehavior(ClawLaneBehavior.Role.Single, null, 0f, 0f, new LaneBehavior(lateral, ParallelFanOutSeconds));
                else lane = () => new ClawLaneBehavior(ClawLaneBehavior.Role.Single);
            }
            int activeBefore = BulletInstance.Active.Count;

            BulletInstance b = BallisticsEngine.Spawn(recipe, weapon.BulletPrefab, origin, dir,
                collisionMask, pierceableLayers, nonBounceLayers,
                ctx.OnHit,
                weapon.WeaponSprite, weapon.SpriteAngleOffset, bulletScale, weapon.WeaponSprites, weapon.AnimFPS,
                ctx.OnTrailPoint, boomerang ?? lane, weapon.FlipYWhenLeft,
                homingLayers: ctx.TargetLayers,   // 追蹤只找目標層，不追牆（穿牆配方的 PierceableLayers 含牆）
                onEnd: ctx.OnEnd, radiusScale: radiusScale,
                wallLayers: ctx.EnvLayer, slideAngle: ctx.PlayerShot ? SlideAngleFor(weapon.Recipe, recipe) : 0f, sweepBreakables: ctx.PlayerShot);
            if (b != null) { spawned++; AttachFlame(weapon, b, ownerScale); FleshBallVisual.Attach(weapon, b); }
            // 墜神爪：這次 Spawn 生出來的（含發射時分裂出來的子彈）每顆一道外觀
            if (clawShot != null)
                for (int k = activeBefore; k < BulletInstance.Active.Count; k++) clawShot.AddLane(BulletInstance.Active[k], laneScale, clawLift);
            if (swarmShot != null)
                for (int k = activeBefore; k < BulletInstance.Active.Count; k++) swarmShot.AddHead(BulletInstance.Active[k]);
        }
        if (swarmShot != null) swarmShot.EndOpening();
        return spawned > 0;
    }

    /// <summary>
    /// 可穿透的層：目標層永遠可穿（穿透數由 `PierceCount` 決定），
    /// 配方沒勾 `BlockedByEnvironment` 時連牆也一起穿。
    /// </summary>
    public static LayerMask ResolvePierceableLayers(RecipeEntry recipe, LayerMask targetLayers, LayerMask envLayer)
    {
        LayerMask layers = targetLayers;
        if (recipe != null && !recipe.BlockedByEnvironment)
            layers |= envLayer;
        return layers;
    }

    /// <summary>反彈對象以外的層＝碰到就停（不反彈）。</summary>
    public static LayerMask ResolveNonBounceLayers(BounceTarget bounceTarget, LayerMask targetLayers, LayerMask envLayer)
    {
        return bounceTarget switch
        {
            BounceTarget.Environment => targetLayers,
            BounceTarget.Enemy => envLayer,
            BounceTarget.All => 0,   // 牆與怪都彈（2026-12-16 太歲彈）
            _ => envLayer | targetLayers
        };
    }

    /// <summary>
    /// 每一道的側向偏移（世界單位、垂直於射向、置中對稱）。
    /// 總寬超過 `ParallelMaxWidth` 就壓縮間距；道數 × 每道顆數超過上限就砍道數。
    /// </summary>
    public static float[] ParallelOffsets(RecipeEntry r, int bulletsPerLane)
    {
        if (r == null) return new[] { 0f };

        int lanes = Mathf.Clamp(r.ParallelCount, 1, 16);
        int maxLanes = Mathf.Max(1, MaxBulletsPerTrigger / Mathf.Max(1, bulletsPerLane));
        if (lanes > maxLanes)
        {
            if (!_parallelCapWarned)
            {
                _parallelCapWarned = true;
                Debug.LogWarning($"[平行彈] {r.Name}：{lanes} 道 × 每道 {bulletsPerLane} 顆超過一次扣扳機上限 {MaxBulletsPerTrigger}，砍成 {maxLanes} 道。");
            }
            lanes = maxLanes;
        }
        if (lanes <= 1) return new[] { 0f };

        float spacing = r.ParallelSpacing;
        float width = spacing * (lanes - 1);
        if (width > r.ParallelMaxWidth) { width = r.ParallelMaxWidth; spacing = width / (lanes - 1); }

        var offsets = new float[lanes];
        for (int i = 0; i < lanes; i++) offsets[i] = -width * 0.5f + spacing * i;
        return offsets;
    }
}
