# 配方表 (RecipeTable.csv) 欄位說明與使用教學

> 返回 [文件總覽](README.md) ｜ 雙表架構與程式（RecipeManager／WeaponManager）見 [RECIPE_AND_WEAPON.md](RECIPE_AND_WEAPON.md)
>
> **2026-08-26 大改**：51 欄的舊表已換成 **45 欄（同日加連擊 2 欄、平行 3 欄 → 50）、依模式分群**的新表——10 個 `IsXxx` 旗標收成一欄 **`Mode`**，
> 借用欄位改成獨立欄，所有數值欄**空白＝預設**。舊表填法對照見文末[遷移對照](#從舊表遷移對照)。
> **2026-09-30**：加 **`Mode=Boomerang` 迴旋**＋新欄 **`BoomerangCount`**（CSV 現為 56 欄，含之後加的骨牢 4 欄），見 [§3 Boomerang 迴旋](#boomerang-迴旋)。
> **2026-10-01**：加 **`Mode=Familiar` 浮游**（裝備就自動攻擊：本體繞身、各自朝最近的怪射子彈）。**RecipeTable 沒有加欄**（全部沿用 `OrbitalCount`／`OrbitalRadius`／`Range`／`FireInterval`…），本體外觀三欄加在 **WeaponTable**（`FamiliarVfxId`／`FamiliarSize`／`FamiliarSpin`），見 [§3 Familiar 浮游](#familiar-浮游)。
> **2026-11-11**：加 **`Mode=Sweep` 掃射**（巨神兵式：光束劈到腳底再沿地面掃、沿線延遲爆炸）＋新欄 **`SweepSpeed`／`SweepOriginHeight`／`ExplodeSpacing`／`ExplodeDelay`**（CSV 現為 62 欄，加在表頭最後，既有列一律留空），見 [§3 Sweep 掃射](#sweep-掃射)。⏳ 未編譯未實測。
> **2026-11-12**：加 **`Mode=Overhead` 頭頂投彈**（饕餮印：範圍內每個目標頭上冒出投彈者、吐炸彈追著目標落下爆炸，玩家怪物共用）＋RecipeTable 新欄 **`MaxTargets`／`DropStagger`**、WeaponTable 新欄 **`DropperStyle`／`DropperVfxId`／`DropperSize`**（都加在表頭最後，既有列一律留空），見 [§3 Overhead 頭頂投彈](#overhead-頭頂投彈)。⏳ 未編譯未實測。
> **2026-11-19**：加 **`Mode=Spirit` 靈獸**（放出一隻在畫面裡亂游的長條靈獸，第一隻是電龍；整條身體碰到的怪都受傷，有追蹤就去追怪）＋WeaponTable 新欄 **`SpiritFxID`**（指向 DipanVfx 的 SpiritFxTable，加在 `FlameStyleID` 右邊，既有列留空），配方沒有新欄，見 [§3 Spirit 靈獸](#spirit-靈獸)。⏳ 已編譯、未實測。
> **2026-11-17 裝備體系**：行為欄改填**等級**——`PierceLv`／`BounceLv`／`SplitLv`／`HomingLv`／`BurstLv`／`ParallelLv`（換算曲線看 `GemTable.csv`）；分裂角度改成 **`SpreadSpacing`（間距）＋`SpreadMaxAngle`（上限）**，取代 `SpreadAngle`；無限穿透取消（最多 lv50）。CSV 現為 65 欄。能力珠合併成 24 種、全身等級相加。規則、換算與遷移結果見 **[EQUIPMENT.md](EQUIPMENT.md)**。

---

> **2026-12-28**：加 **`Mode=RainCloud` 雨雲**（應龍專武「應龍淚」）＋新欄 **`RainStyleID`**（CSV 現為 82 欄，加在表頭最後，既有列留空），見 [§3 RainCloud 雨雲](#raincloud-雨雲)。⏳ 已編譯、未實測。

## 0. 先懂這五件事

> **不想手填 CSV？用 [武器工坊](WEAPON_WORKBENCH.md)**（Unity `Project Tools → 武器工坊`）：選外型、選模式、只顯示有效欄、名稱下拉、範圍提示，Play 中立刻射出去看，滿意再存回 CSV。本文是欄位的意義與規則，工坊畫的每一欄都從同一份 `WeaponModeSpec` 來。

1. **一列一種模式**：`Mode` 欄決定這列是什麼武器（一般子彈／環繞／拋物線／雷射／佛光／連鎖／落雷／召喚／法陣／近戰／突進／骨牢／迴旋／浮游／掃射／頭頂投彈／靈獸／雨雲），**留空＝一般子彈**。一列只能一種，互斥由結構保證，不會再有「兩個旗標都填 1 看程式先判哪個」的事。
2. **每種模式只吃它那幾欄**：其餘欄位就算填了也**不會被讀**（不只是警告——`RecipeEntry.FromFields` 根本不讀無效欄），Console 會在載入時印 `[RecipeTable] 配方 N：「X」對某模式無效，會被忽略`。哪些欄對哪個模式有效的**唯一真相是程式 `Assets/Scripts/Weapon/WeaponModeSpec.cs`**——本文的表是從它抄出來的；兩者不一致時以程式為準並回來修文件。
3. **空白＝預設值**：不再有必填的數值欄。每欄的預設寫在下面總覽表；只有「本體必填」（佛光／法陣的 `GroundEffectID`、召喚的 `SummonIds`）缺了會印 Error。
4. **欄位依名字讀、不依位置**：解析器讀第一列表頭（括號前的名字），所以欄位可以任意重排、中間插新欄；表頭括號裡的說明隨你改。`#` 開頭整列是註解。
5. **能力珠對模式無效就不套用**：鑲珠子時鍛造介面會提示「這顆對目前武器沒效果」（提示不擋，換把武器就有用），套用時 `PlayerAbilities` 也會跳過。矩陣見[第 4 節](#4-能力珠--模式)；效果屬性對應哪些欄位的單一真相是 `EquipAttributes.cs`。

---

## 1. 欄位總覽（依表頭分群）

| 群組 | 欄位 | 型別 | 預設 | 說明 |
|---|---|---|---|---|
| **通用** | `ID` | 整數 | — | 配方唯一識別碼，武器表用 `RecipeID` 引用 |
| | `Name` | 字串 | — | 只給人看，程式不讀 |
| | `Mode` | 列舉 | Normal | `Normal`／`Orbital`／`Parabolic`／`Laser`／`Aura`／`Chain`／`SkyStrike`／`Summon`／`GroundCast`／`Melee`／`Dash`／`Cage`／`Boomerang`／`Familiar`／`Sweep`／`Overhead`／`Spirit`／`RainCloud`（不分大小寫，也接受中文名） |
| | `FireInterval` | 小數 | 0.3 | 發射間隔（秒）；Laser／Aura 無效（按住就在）；Summon＝召喚冷卻 |
| **子彈本體** | `Speed` | 小數 | 15 | 飛行速度（世界單位/秒）；Orbital＝繞圈的切線速度 |
| | `Radius` | 小數 | 0.1 | 打怪的判定半徑；Laser 改用武器表 `BeamWidth`。**不影響撞牆**（2026-12-23：撞牆看子彈中心；只有會對牆反彈的才用整顆半徑），調大不會讓它在窄處更容易撞牆 |
| | `LifeTime` | 小數 | 3 | 存活秒數；-1＝不因時間消失；Orbital＝整組到期時間 |
| | `RotationSpeed` | 小數 | 0 | 自轉（度/秒），純視覺 |
| | `PierceLv` | 整數 | 0 | 穿透**等級**；0＝碰到就停；lv n＝穿 n 隻（2026-11-17 起沒有無限穿透，最多 lv50） |
| | `BlockedByEnvironment` | 布林 | 1 | 0＝穿過牆（需 `PierceLv > 0`） |
| **多發** | `SplitLv` | 整數 | 0 | 分裂**等級**；0＝不分；lv n＝一發 1＋n 顆／道 |
| | `SpreadSpacing` | 小數 | 15 | 相鄰兩顆的角度（度）；總角度＝間距×（顆數－1） |
| | `SpreadMaxAngle` | 小數 | 90 | 扇形總角度上限（度），超過就壓縮間距；廣角珠加在總角度上。**到 360° 時自動平均分一整圈、首尾不重疊**（不用再填 315 繞路） |
| | `SplitTiming` | 列舉 | OnSpawn | `OnSpawn` 發射時分／`OnHit` 打中才分／`OnDeath` 飛到底才分。**留空＝OnSpawn**（只填 `SplitLv` 就會分裂）。Laser 只認 `OnHit` |
| | `SubRecipeID` | 整數 | — | 分裂子彈用的配方；留空＝繼承自身（不再分裂）；SkyStrike＝落點接連鎖的 Chain 配方 |
| **反彈** | `BounceTarget` | 列舉 | None | `None`／`Environment`（牆）／`Enemy`（怪）／`All`（牆與怪都彈，2026-12-16） |
| | `BounceLv` | 整數 | 0 | 反彈**等級**（lv n＝反彈 n 次）；有填但 `BounceTarget` 留空＝對牆 |
| | `BounceAccel` | 小數 | 1 | 只有 Normal（2026-12-16）：每反彈一次速度乘這個（1.08＝越撞越快），最快到出生速度 2 倍；1＝不變 |
| | `RehitInterval` | 小數 | 0 | 只有 Normal（2026-12-16）：同一隻怪隔幾秒可以再被**同一顆**子彈打一次；0＝一輩子只打一次（舊行為）。冷卻中撞到照樣反彈、只是沒傷害。反彈＋追蹤的子彈會一直回頭撞同一隻，填 0.3 左右 |
| **追蹤** | `HomingLv` | 整數 | 0 | 追蹤**等級**；0＝不追蹤；lv1＝每秒轉 60°、每級 +30°（lv2＝90 慢、lv5＝180 中、lv11＝360 快）；Laser＝光束彎曲 |
| | `HomingRadius` | 小數 | 50 | 追蹤索敵半徑（2026-11-09）：50＝全場鎖最近（舊行為，一群子彈會一起撲同一隻）；**小於 50 時只追這個半徑內的、在最近 3 隻裡隨機挑**——一群子彈分散咬不同的怪。只對 Normal |
| | `WanderAngle` | 小數 | 0 | 飄移幅度（度，2026-11-09）：每顆子彈左右蛇行（各自隨機相位與頻率），長期平均方向不變、追蹤照樣拉得回來；0＝直飛。冤魂、螢火這類「飄」的子彈用。只對 Normal |
| **射程／範圍** | `Range` | 小數 | 20（法陣 8、迴旋 5、掃射 12） | Laser 光束長度（-1＝無限）／Chain 首段射程／GroundCast 施放距離／Boomerang 每趟往外飛多遠（≤0 也當 5）／Familiar 索敵半徑（空＝8，從玩家身上量） |
| | `AreaRadius` | 小數 | 0 | Parabolic 落地爆炸／SkyStrike 落雷 AOE／Melee 扇形半徑／**Normal 結束爆炸**（2026-12-16：子彈撞停或時間到時在原地炸；實際半徑＝這個 × `BulletScale`，同拋物線） |
| | `BlastDamageMul` | 小數 | 1 | 只有 Normal：結束爆炸的傷害＝武器 `Damage` × 這個（碰撞那一下照常是 `Damage`）。外觀＝武器表 `BlastEffectID`（VfxTable，大小＝那一列 Scale × 爆炸半徑） |
| **命中附加** | `GroundEffectID` | 整數 | 0 | 命中／落地時放一個 `GroundEffectTable` 的特效；**Aura／GroundCast 是本體、必填** |
| | `GroundEffectHitTarget` | 列舉 | Enemy | `Enemy`／`Environment`／`Any`／`Ground`（Parabolic 落地專用） |
| | `TrailStep` | 小數 | 0 | >0 時每飛這麼遠沿路種一個武器表 `TrailEffectID` 的特效（地刺、火焰噴射器） |
| | `SubWeaponOnHit` | 整數 | 0 | 命中時在命中點射出這把**武器表 ID** 的武器 |
| | `SubWeaponHitTarget` | 列舉 | Enemy | `Enemy`／`Environment`／`All` |
| **環繞** | `OrbitalRadius` | 小數 | 2 | 軌道半徑（Familiar 也吃，會再乘血統體型） |
| | `OrbitalCount` | 整數 | 3 | 一輪幾顆（Familiar＝本體數量） |
| **拋物線** | `FlightTime` | 小數 | 1 | **飛行秒數**——不論遠近都飛這麼久才落地（原本借用 `Speed`） |
| | `ArcHeight` | 小數 | 2 | 弧頂視覺高度 |
| | `LaunchSource` | 列舉 | Player | `Player`／`Offscreen`（從畫面外隨機一邊飛進來）／`OffscreenEachSide`（上下左右四邊各丟一份：每邊顆數＝一發幾顆，總共 ×4；2026-12-10） |
| | `LandingScatterRadius` | 小數 | 0 | 落點隨機半徑 |
| | `LandingArea` | 列舉 | Mouse | `Mouse`＝落在滑鼠附近（扇形＋並排）；`Screen`＝畫面內隨機各處（離畫面邊緣至少 1.2）；`MouseRect`＝以滑鼠為中心的矩形內隨機（2026-12-10）。Screen／MouseRect 不排扇形，而且**只落在怪物走得到的地方**（`MapNavGrid`；牆、水、家具都不算），整個範圍試 16 次都抽不到就**不丟那一顆** |
| | `LandingRectSize` | 小數 | 0.25 | 只有 `MouseRect`：矩形寬＝螢幕寬×這個、高＝螢幕高×這個。**廣角效果每 +10° 矩形 +10%**（只能放大，沒有縮小的珠子） |
| | `GroundBounces` | 整數 | 0 | 落地後順著飛進來的方向往前彈幾下才炸；**落點仍是最後停下來的點**（第一次觸地點由它往回推）；0＝一落地就炸（2026-12-10） |
| | `GroundBounceDistance` | 小數 | 1 | 第一下彈多遠（世界單位），之後每下減半；高度＝距離×0.45；彈跳總長最多佔整段的 60% |
| | `GroundEffectPool` | 整數清單 | 空 | 用 `\|` 分隔；每顆炸彈各自隨機抽一個地面特效（填了就不看 `GroundEffectID`）；抽到那一列的 `BulletTint` 染子彈、`LandBurstID` 落地時炸（見 [GROUND_EFFECT.md](GROUND_EFFECT.md)〈拋物線隨機池〉） |
| | `FlightTimeJitter` | 小數 | 0 | 飛行秒數亂數幅度：0.2＝每顆在 ±20% 內隨機；0＝同一發全部同時落地 |
| **雷射** | `DotInterval` | 小數 | 0.5 | 傷害節拍（秒） |
| **連鎖** | `ChainCount` | 整數 | 0 | 跳躍次數（總命中＝1＋跳數；原本借用 `MaxBounces`） |
| | `ChainRadius` | 小數 | 4 | 每跳搜尋半徑 |
| | `AimConeAngle` | 小數 | 0 | 首段鎖定錐半角（度）；0＝要正好瞄到；180＝鎖最近任意方向（原本借用 `HomingTurnSpeed`） |
| **落雷** | `SnapRadius` | 小數 | 0 | 落點吸附半徑（世界單位）；0＝不吸附（原本借用 `HomingTurnSpeed`） |
| | `SegmentedColumn` | 布林 | 0 | 1＝從畫面頂鋪到落點的分段雷柱（九霄雷獄）（原 `UseSegmentedSkyStrike`） |
| **召喚** | `SummonIds` | 整數清單 | — | 可召喚怪物 ID，用 `\|` 分隔，每次隨機抽一個；**必填** |
| | `SummonCount` | 整數 | 1 | 每次召喚幾隻 |
| | `SummonMaxAlive` | 整數 | 4 | 同時存在上限 |
| | `SummonRadius` | 小數 | 2 | 生成半徑 |
| | `SummonAtCursor` | 0/1 | 0 | 1＝在**滑鼠點的位置**召喚：落點離施放者超過 `Range`（Summon 空=8）就拉回射程邊緣（同 GroundCast）；第一隻生在那一點，站不住（牆／水）就由近往遠找最近站得住的點，第二隻起才照 `SummonRadius` 環繞；附近全站不住才退回施放者身邊。0＝舊行為（施放者身邊一圈）。墨家機關塔 95 用（2026-11-24） |
| **定點法陣一圈** | `CastRingRadius` | 小數 | 0 | 只有 GroundCast（2026-11-25）：&gt; 0＝**不看滑鼠**，以施放者**腳底**為圓心、這個半徑（× `BulletScale`）排一圈放 `CastCount` 個地面特效；第一個在正上方、其餘平均分開（左右對稱），每個各自結算武器 `Damage`（重疊處吃多次）。0／空＝舊行為（滑鼠處放 1 個） |
| | `CastCount` | 整數 | 1 | 一圈幾個（只在 `CastRingRadius` &gt; 0 時有效） |
| **近戰** | `MeleeAngle` | 小數 | 100 | 扇形總角度 |
| **突進** | `DashDistance` | 小數 | 4 | 突進距離 |
| | `DashWidth` | 小數 | 1 | 掃擊寬度 |
| **骨牢** | `CageSeconds` | 小數 | 5 | 困住幾秒；時間到才崩裂結算傷害 |
| | `CageMaxTargets` | 整數 | 1 | 同時最多關幾隻；關滿就放不出來、也不扣魔。**能力珠可加** |
| | `CageRadius` | 小數 | 8 | 從玩家身上量，此半徑內隨機挑一隻沒被關的怪 |
| | `CageBurstMul` | 小數 | 5 | 崩裂傷害 ＝ 武器 `Damage` × 此值（走一般結算，吃減傷與加成） |
| **集氣** | `ChargeMode` | 布林 | 0 | 1＝按住 3 秒放開才施放（傷害×3、視覺×2）；Laser／Aura 不可（原「集氣模式」） |
| | `ChargeTimeReduction` | 百分比 | 0% | `30%` 縮短 30%、`-20%` 延長 20%（原「集氣時間縮減」）。詳見 [CHARGE_MODE.md](CHARGE_MODE.md) |
| **連擊** | `BurstLv` | 整數 | 0 | 連擊**等級**：lv n＝扣一次扳機多連 n 發（**一份魔力只扣一次**、每發各自分裂）；0＝不連擊；Laser／Aura／Orbital 不可（見 [3.13](#313-連擊burstlv--burstinterval)） |
| | `BurstInterval` | 小數 | 0.1 | 連擊每發之間隔幾秒；`FireInterval` 從最後一發算起 |
| **平行** | `ParallelLv` | 整數 | 0 | 平行**等級**：lv n＝多 n 道並排；0＝不平行；Normal／Parabolic／Familiar（見 [3.14](#314-平行彈parallellv--parallelspacing--parallelmaxwidth)） |
| | `ParallelSpacing` | 小數 | 0.45 | 相鄰兩道的距離（世界單位） |
| | `ParallelMaxWidth` | 小數 | 3 | 整排最寬幾單位；道數多到超過就壓縮間距 |
| **迴旋** | `BoomerangCount` | 整數 | 1 | 趟數：飛出去再回到玩家身上＝1 趟；>1 會穿過玩家往身後再飛（鐘擺）；只有 `Mode=Boomerang`（2026-09-30 新增，見 [§3](#boomerang-迴旋)） |
| **掃射** | `SweepSpeed` | 小數 | 12 | 光束落點沿地面往前推的速度（每秒世界單位）；只有 `Mode=Sweep`（2026-11-11 新增，見 [§3](#sweep-掃射)） |
| | `SweepOriginHeight` | 小數 | 1.8 | 光束源點高度：從施放者腳底往上幾個「可見身高」（1.8≈頭頂上方三四個頭） |
| | `ExplodeSpacing` | 小數 | 1.2 | 掃過的線上每隔多遠排一顆爆炸；掃描距離比間距短時只在終點炸一顆 |
| | `ExplodeDelay` | 小數 | 0.3 | 光束掃過某一點後再過幾秒才在那裡爆炸 |
| **頭頂投彈** | `MaxTargets` | 整數 | 0 | 一發最多打幾個目標（由近到遠）；0／空＝不限（程式另有 64 的效能上限）；只有 `Mode=Overhead`（2026-11-12） |
| | `DropStagger` | 小數 | 0.4 | 各目標頭上的投彈者在 0～此秒數內隨機陸續冒出；0＝同時 |
| **狀態**（所有模式，召喚除外；2026-11-18） | `StatusLv` | 效果清單 | 空 | 狀態效果起點：`名稱:等級;名稱:等級`，查 GemTable 的狀態效果列（例 `燃燒:2;減速:1`、`發射增傷`）；玩家跟裝備內建效果＋珠子全身相加，怪物武器直接用。見 [STATUS_EFFECT.md](STATUS_EFFECT.md) §4 |
| | `StatusDmgCalc` | 列舉 | Percent | DoT 算法：`Percent`＝命中那一下的傷害×狀態表百分比；`Flat`＝狀態表固定值 |

---

## 2. 各模式吃哪些欄（模式 × 欄位矩陣）

✓＝有效　（空）＝不讀　★＝本體必填　括號＝該模式下的意思

| 欄位 | Normal | Orbital | Parabolic | Laser | Aura | Chain | SkyStrike | Summon | GroundCast | Melee | Dash | Cage |
|---|---|---|---|---|---|---|---|---|---|---|---|
| FireInterval | ✓ | ✓ | ✓ | | | ✓ | ✓ | ✓(冷卻) | ✓ | ✓ | ✓ |
| Speed | ✓ | ✓(切線) | | | | | | | | | |
| Radius | ✓ | ✓ | | | | | | | | | |
| LifeTime | ✓ | ✓(整組) | | | | | | | | | |
| RotationSpeed | ✓ | ✓ | ✓ | | | | | | | | |
| PierceLv | ✓ | ✓ | | ✓ | | | | | | | |
| BlockedByEnvironment | ✓ | ✓ | | ✓ | | | | | | | |
| SplitLv／SpreadSpacing／SpreadMaxAngle | ✓ | ✓ | ✓(顆數) | ✓(道數) | | ✓(道數) | ✓(落點數) | | | | |
| SplitTiming | ✓ | ✓ | | ✓(只認 OnHit) | | | | | | | |
| SubRecipeID | ✓ | ✓ | | ✓ | | | ✓(接連鎖) | | | | |
| BounceTarget／BounceLv | ✓ | ✓ | | ✓ | | | | | | | |
| HomingLv | ✓ | ✓ | | ✓(彎曲) | | | | | | | |
| HomingRadius／WanderAngle | ✓ | | | | | | | | | | |
| Range | | | | ✓(長度) | | ✓(首段) | | | ✓(施放距離) | | |
| AreaRadius | ✓(結束爆炸) | | ✓(爆炸) | | | | ✓(AOE) | | | ✓(半徑) | |
| BlastDamageMul／BounceAccel／RehitInterval | ✓ | | | | | | | | | | |
| GroundEffectID | ✓ | ✓ | ✓ | ✓ | ★(本體) | | ✓(留痕) | | ★(本體) | | |
| GroundEffectHitTarget | ✓ | ✓ | ✓(Ground) | ✓ | | | | | | | |
| TrailStep | ✓ | ✓ | ✓ | ✓(火焰柱) | | | | | | | |
| SubWeaponOnHit／HitTarget | ✓ | ✓ | | | | | | | | | |
| OrbitalRadius／OrbitalCount | | ✓ | | | | | | | | | |
| FlightTime／ArcHeight／LaunchSource／LandingScatterRadius／LandingArea／LandingRectSize／GroundBounces／GroundBounceDistance／GroundEffectPool／FlightTimeJitter | | | ✓ | | | | | | | | |
| DotInterval | | | | ✓ | | | | | | | |
| ChainCount／ChainRadius／AimConeAngle | | | | | | ✓ | | | | | |
| SnapRadius／SegmentedColumn | | | | | | | ✓ | | | | |
| SummonIds★／Count／MaxAlive／Radius | | | | | | | | ✓ | | | |
| MeleeAngle | | | | | | | | | | ✓ | |
| DashDistance／DashWidth | | | | | | | | | | | ✓ | |
| CageSeconds／CageMaxTargets／CageRadius／CageBurstMul | | | | | | | | | | | | ✓ |
| ChargeMode／ChargeTimeReduction | ✓ | ✓ | ✓ | | | ✓ | ✓ | | ✓ | ✓ | ✓ |
| BurstLv／BurstInterval | ✓ | | ✓ | | | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ |
| ParallelLv／Spacing／MaxWidth | ✓ | | ✓(落點並排) | | | | | | | | |

**Boomerang（迴旋）** 沒放進上面那張寬表（2026-09-30 新增），它只吃：`FireInterval`／`Speed`（去回同速）／`Radius`／`RotationSpeed`／`Range`（每趟往外距離）／`BoomerangCount`，武器表吃 `Damage`／`HitEffectID`／`HitEffectEnemyOnly`／子彈外觀全組（含 `BulletScale`）。**`PierceLv`／`BlockedByEnvironment`／`LifeTime` 是無效欄**——穿牆、無限穿怪、壽命都由模式本身決定（見 §3）。

**Familiar（浮游）** 也沒放進寬表（2026-10-01 新增）。子彈吃的跟 **Normal 一樣**（`Speed`／`Radius`／`LifeTime`／穿透／反彈／追蹤／分裂／命中附加／平行），另外吃 `Range`（索敵半徑）、`OrbitalRadius`／`OrbitalCount`（本體軌道與數量）；**集氣與連擊無效**（兩者都綁「扣扳機」，這個模式沒有扳機）。武器表多吃本體三欄 `FamiliarVfxId`（**必填**）／`FamiliarSize`／`FamiliarSpin`，其餘同 Normal。

**Spirit（靈獸）** 也沒放進寬表（2026-11-19 新增）。配方只吃 `FireInterval`／`Speed`（游速）／`LifeTime`（游幾秒）／`HomingLv`（追畫面裡最近的怪）／`DotInterval`（同一隻怪多久被咬一次）／`SplitLv`／`SpreadSpacing`／`SpreadMaxAngle`（一次幾隻、扇形出發）；武器表吃 `Damage`／`HitEffectID`／`HitEffectEnemyOnly`／`BulletScale`（大小）／`FireEffectID`，**`SpiritFxID` 必填**。見 [§3 Spirit 靈獸](#spirit-靈獸)。

**RainCloud（雨雲）** 也沒放進寬表（2026-12-28 新增）。配方只吃 `FireInterval`／`LifeTime`（雨下幾秒）／`DotInterval`（傷害節拍）／`HomingLv`／`Range`（施放距離）／通用的 `StatusLv`，**`RainStyleID` 必填**；武器表吃 `Damage`／`HitEffectID`／`BulletScale`／`FireEffectID`。見 [§3 RainCloud 雨雲](#raincloud-雨雲)。

**武器表（WeaponTable）欄位** 也依模式分：`Damage` 除 Summon 外都吃；子彈外觀（`WeaponSpritePath`…`AnimFPS`）只有 Normal／Orbital／Parabolic，`BulletScale`（施放大小）另外也給 Aura／SkyStrike／GroundCast／Melee／Dash（範圍與視覺一起放大）；光束外觀（`BeamFxID`／`BeamWidth`）是 Laser／Chain／SkyStrike／Sweep（Laser 另有 `LaserStyle`＝黑色雷射，有填就不看 BeamFxID，見 [LASER.md](LASER.md)〈黑色雷射 LaserStyle〉）；靈獸外觀 `SpiritFxID` 只有 Spirit（必填）；`TrailEffectID` 是 Normal／Orbital／Parabolic／Laser；`SummonEffectID` 只有 Summon；`ID`／`Name`／`RecipeID`／`ManaCost`／`FireEffectID` 通用。

---

## 3. 各模式說明與範例

下面每節列「這個模式怎麼運作、哪幾欄最重要、一列範例（只列有填的欄）」。範例用 `欄=值` 寫法，實際 CSV 就是把值填進對應欄。

### Normal 一般子彈（`Mode` 留空）
會飛、會撞的子彈，全套彈道行為都吃：穿透／反彈／追蹤／分裂／軌跡／命中迸發／命中放地面特效。
- 分裂：`SplitLv=2, SpreadSpacing=30` 就是一發三顆、扇形 60°（`SplitTiming` 留空＝發射時分）。要「打中才炸開」填 `OnHit`、「飛到底才炸開」填 `OnDeath`。`SubRecipeID` 留空時分裂出來的子彈繼承母彈屬性但不再分裂；指向另一個配方可做「先散射再反彈」。
- 反彈：`BounceLv=3`（`BounceTarget` 留空＝對牆；要彈怪填 `Enemy`）。
- 追蹤：`HomingLv=5`（每秒轉 180°）。
- 軌跡（地刺）：`TrailStep=1.5` ＋ 武器表 `TrailEffectID`，子彈本身可以是隱形的（武器表不填圖）。反彈／分裂／追蹤的軌跡都會跟著折。
- 命中迸發：`SubWeaponOnHit=12`（武器表 ID）＋ `SubWeaponHitTarget=All`——打到東西時在命中點射出那把武器（蜂巢→蜜蜂）。與 `SubRecipeID` 的差別見 §3.12。
- **結束爆炸**（2026-12-16 太歲彈）：`AreaRadius` > 0 ⇒ 子彈**結束**（撞到東西停下來、或 `LifeTime` 到）時在原地炸一次範圍傷害（`Damage × BlastDamageMul`，打到範圍內的怪與可破壞地上物各一次），武器表 `BlastEffectID` 播爆炸。會反彈的子彈要彈完或時間到才算結束。只接玩家射的子彈（怪物的一般子彈不炸）；出生就貼著目標的子彈也會炸（結束通知是在 `BallisticsEngine.Spawn` 裡就掛好的）。
- **墜神爪衝擊波**：武器表 `BulletStyle=ClawWave`（`ClawWaveShot`＋`ClawWaveMotion`，2026-12-22 芬里爾專武）——從腳前貼地衝出的黑色半透明衝擊波（21 片鯊魚鰭疊成，任何角度都對）、出手爆衝＋拉長壓矮、腳前衝擊環、起點地裂、沿實際路徑留黑色爪痕（這一發全部結束後 1.5 秒一起淡掉）、衝擊波經過後 0.08 秒沿爪痕爆餘震；衝擊波與判定半徑吃 `BulletScale`；配方有平行（且沒有發射時分裂）時排成**箭形爪陣**（中間那道領頭、大 1.15 倍，兩側 0.85 倍、每往外一道落後 0.88 單位，整組一起追蹤轉彎）。純外觀＋飛行方式，傷害照一般子彈。見 [BLOODLINE.md](BLOODLINE.md) §5d〈墜神爪〉。
- **噬界蟲潮**：武器表 `BulletStyle=SwarmTide`（`SwarmTideShot`，2026-12-31 蟲皇專武）——腳前湧出一股貼地蟲群，碰到怪就爬上去咬：每 `DotInterval` 秒一口、最多 `BiteSeconds` 秒（這兩欄在 Normal 只有它用），怪照常行動；咬死後撲向附近下一隻，**次數＝`PierceLv`**，有分裂時一次撲兩隻；咬不死就結束。寬度與判定吃 `BulletScale`。`SplitTiming` 請填 `OnSpawn`。見 [BLOODLINE.md](BLOODLINE.md) §5d〈噬界蟲潮〉。
- **貼地滾動的肉球**：武器表 `BulletStyle=FleshBall`（`FleshBallVisual`）——從腳邊出發、依速度滾動、殘影、撞擊壓扁＋撞怪命中定格、影子、依球底 Y 排序；有填 `TrailEffectID`＋`TrailStep` 時血漬落在球底、隨機轉角度；武器表 `TrailBurstID`（ExplosionTable）＋`TrailStep`＝沿路噴 shader 爆炸，只開煙層的列＝揚起的塵土（FleshBall 時從球的後下方冒、大小跟球、依 Y 排序）。純外觀，拿掉照樣一樣打。

```
ID=8 Name=3分裂追蹤彈 FireInterval=0.2 Speed=20 Radius=0.1 LifeTime=3 PierceLv=3 SplitLv=2 SpreadSpacing=30 SpreadMaxAngle=60 HomingLv=5 ChargeMode=1 ChargeTimeReduction=90%
ID=19 Name=地刺 FireInterval=1 Speed=20 Radius=0.3 LifeTime=10 PierceLv=50 SplitLv=2 SpreadSpacing=25 SpreadMaxAngle=50 BounceTarget=Environment BounceLv=3 TrailStep=1.5
ID=24 Name=蜂巢彈      FireInterval=0.6 Speed=12 Radius=0.2 LifeTime=3 RotationSpeed=50 SubWeaponOnHit=12 SubWeaponHitTarget=All
ID=119 Name=噬界蟲潮    FireInterval=1.2 Speed=7.1 Radius=0.5 LifeTime=1.6 PierceLv=1 DotInterval=0.25 BiteSeconds=2   （武器表 BulletStyle=SwarmTide）
ID=109 Name=夢境-太歲彈 FireInterval=0.5 Speed=6 Radius=1.2 LifeTime=5 BounceTarget=All BounceLv=50 BounceAccel=1.08 RehitInterval=0.3 HomingLv=2 AreaRadius=0.218 BlastDamageMul=3 TrailStep=0.7
```

### Orbital 環繞
一組子彈以玩家為圓心繞圈（護盾）。`Speed`＝切線速度（角速度＝Speed÷OrbitalRadius）、`LifeTime`＝整組到期秒數（-1＝直到下次發射）；每次發射先清掉上一輪。其餘行為同一般子彈（穿透就不消失；反彈 Enemy 會脫軌飛出；分裂 OnHit 碰到怪時炸開）。

```
ID=9 Name=火焰環繞彈 Mode=Orbital FireInterval=0.3 Speed=4 Radius=0.1 LifeTime=5 PierceLv=50 BlockedByEnvironment=0 OrbitalRadius=1.5 OrbitalCount=9
```

### Parabolic 拋物線
丟炸彈：飛行中**不撞任何東西**（碰撞遮罩清 0），抵達目標才「落地」。
- `FlightTime`＝飛幾秒落地（不論遠近，所以一發多顆會同時落地）。`ArcHeight` 弧頂假高度。`LaunchSource=Offscreen` 從畫面外隨機方向飛進來（多顆各自重抽）。
- `SplitLv`／`SpreadSpacing`／`SpreadMaxAngle`：以「玩家→滑鼠」為軸，N 顆在扇形上、與滑鼠等距（**不需要 `SplitTiming`**）。`LandingScatterRadius` 再給每顆一個隨機落點誤差。
- 落地：`AreaRadius>0` 以武器 `Damage` 炸一圈（吃怪物無敵時間）；`GroundEffectID` ＋ `GroundEffectHitTarget=Ground` 留一灘火。兩者獨立、可並存。
- `RotationSpeed` 仍有效（翻滾炸彈）。穿透／反彈／追蹤對它無意義。
- **四邊丟入、畫面內隨機、落地彈跳、三色隨機（2026-12-10，慾望地獄）**：
  - `LaunchSource=OffscreenEachSide`：上下左右四邊各丟「一發幾顆」顆，起點在那一邊畫面外 1 單位、沿邊的中段 80% 隨機。
  - `LandingArea=Screen`：落點改成鏡頭範圍內隨機一點（不排扇形、不看滑鼠；`LandingScatterRadius` 仍會再加）。
  - `LandingArea=MouseRect`（慾望地獄用這個）：以滑鼠點為中心、寬高＝螢幕寬高×`LandingRectSize`（0.25）的矩形內隨機；全身廣角效果的角度存在 `RecipeEntry.ExtraSpreadAngle`（`PlayerAbilities.Resolve` 填），矩形 ×（1＋角度÷100）。
  - Screen／MouseRect 的落點都要**怪物走得到**（`MapNavGrid.IsWalkableWorld`），抽 16 次都不行就不丟那一顆（作者：丟進牆裡一定打不到怪）。沒建尋徑格的單場景測試一律算可走。
  - `GroundBounces`／`GroundBounceDistance`：第一次觸地**不炸**，順著飛進來的方向再彈 N 下（每下距離減半、越彈越低），停下來才炸。給的落點就是最後停下來的點。彈跳在彈道套件 `ParabolicBehavior` 裡做，彈跳中同樣不撞東西。
  - `GroundEffectPool`：每顆各抽一列地面特效，那一列自己決定「炸彈換哪張圖（`BulletSprite`）／染什麼色（`BulletTint`）、落地炸哪一種爆炸（`LandBurstID`）、爆炸打到的單位給什麼狀態（`BlastStatus`）、要不要留地面特效（`Duration` 0＝不留）」。子彈圖要畫成**灰階**才染得出顏色。
  - 程式：`PlayerController.ShootParabolic`（迴圈）→ `SpawnParabolicBomb`（抽色、染色、亂數秒數）→ `HandleParabolicLanded`（放抽到的那列＋它的 `LandBurstID`）；`RandomPointInView`、`OffscreenStartOnSide`。

```
ID=12 Name=玩家丟出火焰拋物線彈 Mode=Parabolic FireInterval=0.5 FlightTime=1 ArcHeight=2.5 LandingScatterRadius=3 AreaRadius=1.5 GroundEffectID=8 GroundEffectHitTarget=Ground
ID=13 Name=螢幕外丟出火焰拋物線彈 Mode=Parabolic FireInterval=0.5 SplitLv=9 SpreadSpacing=6.67 SpreadMaxAngle=60 FlightTime=1 ArcHeight=2.5 LaunchSource=Offscreen LandingScatterRadius=3 AreaRadius=1.5
ID=103 Name=夢境-慾望地獄 Mode=Parabolic FireInterval=0.8 SplitLv=2 FlightTime=0.9 ArcHeight=2.5 LaunchSource=OffscreenEachSide LandingArea=MouseRect GroundBounces=2 GroundBounceDistance=1 GroundEffectPool=12|13|14 FlightTimeJitter=0.2 AreaRadius=1（武器 BulletScale 2 ⇒ 爆炸半徑 2）
```

### Laser 雷射（持續型）
按住攻擊鍵維持光束，砲口跟玩家、瞄準跟滑鼠；每 `DotInterval` 秒對掃到的目標各結算一次武器 `Damage`。沒有 `FireInterval`、不吃集氣。
- `Range` 光束長度（`-1`＝無限延伸，見 [LASER.md](LASER.md)）；粗細＝武器表 `BeamWidth`（命中寬度，外觀寬＝它×BeamFxTable 的 `WidthMul`；配方 `Radius` 不用）。
- `PierceLv`：lv n 穿 n 隻（最多 50，等同穿到底）；`0` 打到第一個就停。`BounceTarget`＋`BounceLv`：折線反射。`HomingLv`：光束中段彎曲咬住最近的敵人。
- `SplitLv`／`SpreadSpacing`／`SpreadMaxAngle`：一發 1＋lv 道（每道獨立追蹤／反彈／穿透）。
- `SplitTiming=OnHit`＋`SubRecipeID`：光束掃到敵人時在命中點生成子彈（節流綁 `DotInterval`）。**只認 `OnHit`**，`OnSpawn`／`OnDeath` 對雷射無意義。
- `TrailStep`＋武器表 `TrailEffectID`：火焰噴射器模式——不畫光束，沿路徑每隔 `TrailStep` 鋪一根循環火焰。
- 外觀＝武器表 `BeamFxID`（BeamFxTable 哪一列）＋`BeamWidth`，見 [DIPAN_VFX.md](DIPAN_VFX.md) §4d。

```
ID=14 Name=單一雷射追蹤光束 Mode=Laser PierceLv=50 HomingLv=5 Range=18 DotInterval=0.3
ID=17 Name=三分裂雷射反彈光束 Mode=Laser PierceLv=50 SplitLv=2 SpreadSpacing=30 SpreadMaxAngle=60 BounceTarget=Environment BounceLv=3 Range=40 DotInterval=0.3
ID=20 Name=火焰噴射 Mode=Laser PierceLv=50 SplitLv=2 SpreadSpacing=30 SpreadMaxAngle=60 HomingLv=5 Range=5 TrailStep=1 DotInterval=0.2
ID=42 Name=鏡界折光 Mode=Laser PierceLv=50 BounceTarget=Environment BounceLv=3 Range=-1 DotInterval=0.2
```

### Aura 佛光（持續型）
不發射任何子彈，按住時在玩家身上維持一圈**跟著走**的圓形 AOE。整個圓（半徑／傷害節拍／外觀）由 **`GroundEffectID`（必填）** 指向的 `GroundEffectTable` 列定義，**該列 `Duration` 必須是 -1**（永久，由 `PlayerController` 管生死）；傷害走武器表 `Damage`。其他欄位一律不讀。詳見 [GROUND_EFFECT.md](GROUND_EFFECT.md) 佛光章節、[FALLEN_BUDDHA_LIGHT.md](FALLEN_BUDDHA_LIGHT.md)。

```
ID=21 Name=佛光 Mode=Aura GroundEffectID=2
```

### Chain 連鎖閃電
點一下朝滑鼠射出，命中第一隻後在 `ChainRadius` 內逐跳到還沒打過的最近怪，跳 `ChainCount` 次（總命中＝1＋跳數）；撞牆就停。每跳一樣的武器 `Damage`（也能打可破壞地上物）。
- `Range` 首段射程。`AimConeAngle>0`：首段不必正好瞄到，鎖定「以瞄準方向為軸、半角這麼大的錐內最近」的目標；`180`＝任意方向最近。
- `SplitLv`／`SpreadSpacing`／`SpreadMaxAngle`：一發多道，各自獨立連鎖。
- 外觀＝武器表 `BeamFxID`（3 電光）／`BeamWidth`。
- **連鎖飛劍**（2026-12-07，誅魔之刃）：武器表 **`ChainBladeStyle`** 有填（目前只有 `BlackSword`）⇒ 不瞬發、不畫電光，改成**劍本身飛出去、貫穿一隻後閃到下一隻才結算**（`ChainBladeStrike`），像一道快速的黑色閃電。規則欄位全部同上（跳數、每跳半徑、首目標錐形鎖定、多道），另外讀配方 **`Speed`**（首段飛行速度；跳躍段再乘樣式倍率，`BlackSword`×1.2、最低 6；空＝15）與武器 **`BulletScale`**（大小，1＝長 1.8×樣式倍率，`BlackSword` 約 2.4）。首段撞牆就停、跳躍段**穿牆**；每打中一隻插在身上停 0.09 秒才跳；目標半路死掉就從劍當下位置重找。外觀：劍本體＝`Resources/Shaders/ChainBlade.shader`（墨黑＋極淡暗紅外暈＋殘影）；路徑＝鋸齒**黑色閃電**（`Resources/Shaders/ChainBolt.shader`，每段劍到了 0.22 秒閃爍淡掉；⚠ 不能借 DipanVfx 的電弧，那套是純加色、畫不出黑）。樣式設定在 `ChainBladeStrike.Styles`。⚠ 只有玩家：怪物的 Chain 武器填了也照樣瞬發。

```
ID=22 Name=連鎖閃電 Mode=Chain FireInterval=0.5 SplitLv=2 SpreadSpacing=30 SpreadMaxAngle=60 Range=15 ChainCount=4 ChainRadius=4 AimConeAngle=180
```

### SkyStrike 落雷
點一下從畫面上緣劈到滑鼠點，落地以 `AreaRadius`（留空 1.2）做圓形 AOE、武器 `Damage` 結算一次（怪＋可破壞家具）。
- `SplitLv`／`SpreadSpacing`／`SpreadMaxAngle`：多個落點（扇形分佈，同拋物線）。`SnapRadius>0`：落點吸附到該半徑內最近的可傷害目標。
- `GroundEffectID`：落點留一團地面特效（焦痕／殘電）。
- `SubRecipeID` 指向一個 **Chain** 配方：落點再接一條連鎖閃電（外觀與傷害用「定義該連鎖配方的那把武器」）。
- `SegmentedColumn=1`：全高分段雷柱（九霄雷獄）；否則畫閃電折線（需光束素材）。

```
ID=37 Name=九霄雷獄 Mode=SkyStrike FireInterval=0.9 AreaRadius=1.6 SegmentedColumn=1
```

### Summon 召喚
施放時在身邊生怪，不發射子彈。`SummonIds`（必填，`|` 分隔）每次隨機抽一個；`SummonCount` 每次幾隻、`SummonMaxAlive` 同時上限（滿了不施放也不扣魔）、`SummonRadius` 生成環半徑；冷卻用 `FireInterval`。武器 `Damage` 不用；武器表 `SummonEffectID` 在每個生怪點播特效。目前 boss（紅嫁衣）與玩家（御靈水晶、**墨家機關塔 80**）共用，見 [BOSS_MODULE.md](BOSS_MODULE.md)。⭐ 玩家召喚的怪一律換成跟班大腦（AllyBrain），**`BrainType=Turret` 例外**：不會動的砲台，自己的武器照 MonsterData `Weapon` 開火（2026-11-24，見 [MONSTER_SETUP.md](MONSTER_SETUP.md)）。

```
ID=27 Name=御靈水晶-召喚雜魚 Mode=Summon FireInterval=1.5 SummonIds=1 SummonCount=1 SummonMaxAlive=1 SummonRadius=1.5
```

### GroundCast 定點法陣
點一下在滑鼠位置（距離受 `Range`，留空 8）放一個 `GroundEffectID`（必填）的地面特效（`CastRingRadius` &gt; 0 時改成**以自己腳底為圓心排一圈放 `CastCount` 個**，不看滑鼠——克蘇魯的古神黑洞 97＝半徑 4.8、6 個，黑洞半徑 2.4 剛好相鄰）；半徑／持續／DOT 節拍／動畫走 `GroundEffectTable`，**單次傷害由武器表 `Damage` 覆寫**（不是 GroundEffectTable 的 Damage）。黑洞、冰陣、死字咒都是這個。「出現定身／延時單擊／致死捲入」的黑洞類行為在地面特效表（`SpawnStatus`／`DamageDelay`／`SuckInKill`，見 [GROUND_EFFECT.md](GROUND_EFFECT.md)〈黑洞〉；古神黑洞＝配方 97）。

```
ID=35 Name=虛空吞口 Mode=GroundCast FireInterval=1.2 Range=9 GroundEffectID=3
```

**血蓮花 `LotusStyleID`**（2026-12-21，該隱專武「血花落」配方 112）：&gt; 0＝不放地面特效，改在滑鼠處開一朵 DipanVfx 的血蓮花（BloodLotusTable 那一列，[DIPAN_VFX.md](DIPAN_VFX.md) §4g）：
花苞＋三段綻放各打一次俯視橢圓範圍（武器 `Damage`），開完外圈順轉、中圈逆轉，16 片花瓣一起射成直線子彈（不穿透、不追蹤、撞牆停，命中走一般子彈的命中鏈）。
花的大小、每段範圍、花瓣大小與飛速都 × 武器 `BulletScale`（須彌珠）；有填時 `GroundEffectID` 不用（工坊仍標必填，空著即可）。
```
ID=112 Name=血花落 Mode=GroundCast FireInterval=1.5 Range=9 LotusStyleID=1
```

**雷電巨掌 `PalmStyleID`**（2026-12-23，化神期專武「雷神驚蟄」配方 115／116）：&gt; 0＝不放地面特效，改在滑鼠處從天上拍下一隻 DipanVfx 的雷電巨掌（ThunderPalmTable 那一列，[DIPAN_VFX.md](DIPAN_VFX.md) §4h）：
施放後 0.66 秒拍到地上，那一刻掌下每個目標吃一次武器 `Damage`（雷屬性）。大小與判定都 × 武器 `BulletScale`（須彌珠）；有填時 `GroundEffectID` 不用（工坊仍標必填，空著即可）。
**連擊（`BurstLv`／連擊珠）＝左右手交替連拍**：落點鎖在第一發，第 2 掌往右、第 3 掌往左擺開；`BurstInterval` 填 0.44（太短會疊在一起看不清楚），玩家版沒有連擊也先填好，裝珠時才有對的節奏。
```
ID=115 Name=雷神驚蟄 Mode=GroundCast FireInterval=1.0 Range=9 PalmStyleID=1 BurstInterval=0.44
ID=116 Name=夢境-雷神驚蟄 Mode=GroundCast FireInterval=0.6 Range=9 PalmStyleID=1 BurstLv=2 BurstInterval=0.44
```

### Melee 近身扇形
以自己的**身體中段**（`MuzzleWorldPos`）為圓心、朝滑鼠方向掃一個扇形：`AreaRadius` 半徑（留空 2）、`MeleeAngle` 總角度（留空 100），範圍內的 `IDamageable` 各結算一次武器 `Damage`。
- **判定**：碰撞體與圓重疊，且「怪的可見身體中心」或「碰撞體上離圓心最近的點」任一在扇形角度內就算打到（2026-09-30 起；以前用 `transform.position` 當圓心、用怪的 pivot 判角度，對不準，見 PROBLEMS **F32**）。
- **揮擊視覺看武器表 `SlashStyle`**：
  - **1＝血月三爪**（程序化刀光 `MeleeSlashFx`＋`Resources/Shaders/MeleeSlash.shader`）：三道爪痕沿**判定那個扇形**掃過，範圍＝判定、多大都銳利（須彌珠／集氣放大也不糊）；每一刀掃動方向**左右交替**。節奏 0.10 秒掃過＋0.03 停＋0.12 淡出。此時 **`HitEffectID` 的意思變成「打中時在目標身上播」**（配 `HitEffectEnemyOnly=1` 打家具不噴血、`HitEffectAlignBullet=1` 朝「自己→目標」方向噴）。
  - **留空／0＝舊行為**：`HitEffectID` 當揮擊特效，揮擊時在扇形中段播一次，打中不另外播。
  - 要加新樣式（例如火焰爪）：`MeleeSlashFx.ApplyStyle` 加一個 case 換四個顏色；形狀要不同才需要改 shader。
  - ⚠ **目前沒有武器用 `SlashStyle`**：血月鬼爪 2026-10-01 作者實測後改回舊行為（VfxTable 22 爪痕，`AnimFPS 40`、`Scale 4.4`），刀光留著備用。

```
ID=34 Name=血月鬼爪 Mode=Melee FireInterval=0.55 AreaRadius=2.1 MeleeAngle=110
```

### Cage 骨牢
施放時從 `CageRadius` 內、**且畫面上看得到的**怪裡隨機挑一隻關起來 `CageSeconds` 秒，時間到牢籠崩裂、對牠結算一次 `Damage × CageBurstMul` 的傷害。
- ⚠ **只挑畫面內的**：半徑內隨機本身沒錯，但玩家看不到畫面外發生什麼——按下去沒反應，那一發等於白放。
  （實測時就是隨機挑中畫面外的巨劍兵，看起來像「骨牢對不準畫面上那隻怪」，其實是關在另一隻身上。）
- **關住＝只鎖移動、放行攻擊**（與玩家被 `bindPlayer` 綁住同一套規則）。怪物端的「攻擊」只剩**接觸傷害**：被關那一刻正在揮的那一下會**播完**，之後回 idle 站著等骨牢碎掉、不再起新的一刀、也不轉身（2026-09-23 作者拍板）。被關的怪**照常可以被打**——骨牢是活靶，崩裂傷害是額外的。
- **`MonsterData.csv` 的 `Controllable` 填 0 的怪免疫**（給 boss 與強怪）；自己的召喚物（PlayerAlly）與中立 NPC 一律不會被選中。
- 關滿 `CageMaxTargets` 時再按只會跳提示、不扣魔。這一欄**能力珠可以加**——`GemTable.csv` 加一列 `Field=CageMaxTargets`、`Target=Recipe` 即可，不必改程式。
- 不發射子彈、不需要 `WeaponSpritePath`（同 Summon）。牢籠視覺見 `BoneCageVisual`。
- **牢籠大小調 `BulletScale`（武器表，工坊上叫「牢籠大小」）**：1 ＝ 內徑約為目標**可見身高**的 0.7 倍。
  ⚠ **位置與大小的來源刻意不同**：
  **位置**跟著影子（`BlobShadow.TryGetGroundSpot`）——「角色站在哪一點」專案裡只該有一份答案，
  錨點表已經逐角色逐動作調過了（見 [SHADOW.md](SHADOW.md)）；
  **大小**用可見身高，**不**用影子寬——影子寬量的是「底部 15% 帶的跨距」，
  拿武器的怪會把拖在地上的武器一起算進去（實測 `ZhaYu_HugeSword` 影子寬 3.04 ＞ 牠的身高 2.63）。
  所以骨牢**位置**不準 → 先看那隻角色的影子；**大小**不對 → 調 `BulletScale`。

### Dash 突進斬
往瞄準方向衝 `DashDistance`（撞牆提前停），掃過的膠囊區域（寬 `DashWidth`）內各目標受傷一次。

```
ID=38 Name=幽影突 Mode=Dash FireInterval=0.7 DashDistance=5 DashWidth=1.2
```

### Boomerang 迴旋
（2026-09-30 加，同日第三版軌跡）朝滑鼠丟出去，軌跡分三段、接點連方向帶彎度都連續：
1. **出手**：沿瞄準方向出手、慢慢往**左**彎，橫著繞到終點（瞄準線上、距離 `Range`，留空＝5）。
2. **繞圈**（`BoomerangCount > 1` 才有）：**以主角為中心**的橢圓，前方終點 → 從主角**右側**掠過 → 身後終點 → 從**左側**掠過 → 前方……前後交替（鐘擺感），每半圈＝一趟。**中間幾趟只從主角身旁經過，不穿身體**——主角只是參考點。
3. **收回**：從最後一個終點繞回來，落在主角身體中心＝收回消失。**只有最後一次回到主角身上。**

- 寬度寫死：出手／收回那段總寬＝`Range` 的一半（`BoomerangBehavior.WidthRatio`）；繞圈橢圓的寬由它推出來（射程 5 時約 5.4，掠過主角身旁約 2.7 處）。
- **主角邊跑邊接**：出手段不受主角移動影響；繞圈的中心會平滑跟著主角走；收回段一定回到手上。主角往反方向跑時，繞圈與收回會加速，實際速度不低於 `Speed`。
- **穿牆、無限穿怪**是這個模式的本質：穿透固定無限（`PierceLv` 不讀）、`BlockedByEnvironment` 固定 0（表上填了也不讀）。
  穿過可破壞地上物時照樣造成傷害（牆被放進「可穿透層」，不是被忽略）。反彈欄不吃。
- **每趟都能再打同一隻**：每經過一個終點、以及繞圈時掠過主角身旁，都清空這顆子彈的命中名單 ⇒ `BoomerangCount=N` 時同一隻怪最多被打 2N 次。
- **保險**：每一段（出手／每個半圈／收回）各自計時，上限 ＝ (該段長度 ÷ `Speed`) × 2 ＋ 0.5 秒，超時就淡出 0.25 秒消失（淡出時不再傷人）。血滴子（速度 20、射程 5、4 趟）全程約 2.5 秒。
  分趟計時是刻意的：前一趟被玩家拖久了，不會吃掉後面幾趟。迅捷珠、遠射珠改了數值，上限自動跟著變。
- **場上可以同時有好幾把**（發射間隔照 `FireInterval` 走，不必等收回）。
- 還沒開放（之後再談）：分裂／散射、平行、連擊、集氣、追蹤、命中附加（地面特效／子武器／軌跡）；怪物也還不能用迴旋武器。
- 程式：`BallisticsSystem/Runtime/Behaviors/BoomerangBehavior.cs`（整個飛行邏輯）、`BulletInstance.ClearHitHistory()`；
  發射走一般子彈同一條路（`PlayerController.ShootNormal` → `WeaponCastService.FireNormal`，Boomerang 時多掛一個行為），`CastContext.ReturnPoint` 決定回程飛向哪。

```
ID=73 Name=血滴子-迴旋 Mode=Boomerang FireInterval=0.7 Speed=20 Radius=0.68 BoomerangCount=4   （Range 留空＝5）
```

### Familiar 浮游
> **2026-10-01 起是「被動武器」**（`ModeSpec.Passive`）：**不佔當前武器、可與主武器並存**，**2026-12-03 起由 GemTable 的「被動武器效果」掛載**（舊的 `PassiveWeaponIds` 欄只留相容）
> （道具 **503 應龍護身符**自帶「應龍水珠 lv1」、應龍血統 62 自帶 lv1，等級相加＝每次射幾道；武器型的道具 72 已移除）。掛載機制、多組疊加、珠子怎麼算，見 [PASSIVE_WEAPON.md](PASSIVE_WEAPON.md)；本節只講這一列怎麼填。
> **被動武器不能裝在武器欄**：道具列 `WeaponID` 留空、`EquipSlot` 填護身符／戒指，`WeaponID` 指到浮游武器會被當成空手並印警告。

**裝備就常駐、全自動，不用按攻擊鍵**（左鍵／空白對它沒有作用，按了角色也不轉身）。`OrbitalCount` 個本體繞著玩家轉，射程內有怪就**從本體的位置**朝**離玩家最近的怪**射一發一般子彈。（2026-10-01 新增；作者拍板：裝備就全自動、錯開射、都打最近的。）

- **錯開射擊**：每個本體自己的冷卻＝`FireInterval`；另外任兩發之間至少隔 `FireInterval ÷ 本體數`、本體輪流出手 ⇒ 均勻的「噠、噠、噠」，不會同一幀齊射。每個本體的射速仍是 1÷`FireInterval`（疾發珠照常有感），所以 **本體越多＝總射速越高**。
- **索敵**：`Range`（空＝8）從玩家身上量；只打活著、可控（不是劇情演員）、在玩家子彈打得到的層（結盟方被切到 Ally 層 ⇒ 自動排除）、而且**在畫面內**的怪（不對畫面外空放耗魔）。射程內沒怪時本體只是轉，**不扣冷卻**，怪一進來馬上射。
- **耗魔**：每射一發扣一次 `ManaCost`（填 0＝不耗魔）；魔不夠就暫停，每 0.25 秒再試。
- **本體外觀（WeaponTable）**：`FamiliarVfxId`＝VfxTable ID，**那一列必須 `Loop=1`、`Duration=-1`**（應龍水球＝38 可直接用）；`FamiliarSize`＝單顆高度（世界單位，空＝0.8）；`FamiliarSpin`＝轉速（度/秒，空＝60，負＝順時針）。本體大小、軌道半徑都會再乘血統體型。
- **子彈外觀**照一般子彈：`WeaponSpritePath`／序列圖／`BulletScale`（＝子彈大小，**不影響本體**）。`FireEffectID` 播在**本體**位置（不在玩家身上），而且**不觸發三階血統的攻擊特效**（自動射擊每秒好幾發，會讓血統攻擊特效一直播）。
- 本體的環繞視覺跟血統環繞層（`BloodlineOrbit`）同一套：軌道壓扁、轉到身後排在角色之下、遠近縮放；趴下／倒地時藏起來。共用參數（壓扁比、浮動、遠近差）在 `WeaponFamiliar` 元件 Inspector 上（第一次裝上浮游武器時才掛到玩家身上）。
- 不擺攻擊動作（本體在射、角色沒出招）。背包開著、教學「只能喝藥」那段、禁武地圖都會停火；卸下裝備／換血統或進禁武地圖本體當場收掉。
- 程式：`Scripts/Weapon/PassiveWeaponSet.cs`（誰帶著哪幾把）、`Scripts/Weapon/WeaponFamiliar.cs`（本體＋節奏＋索敵，一元件管多組）、`PlayerController.TickPassiveWeapons`／`FireFamiliarShot`（扣魔＋`WeaponCastService.FireNormal`＋命中鏈 `HandleBulletHit`，所以子彈的分裂／反彈／追蹤／命中迸發都跟一般子彈同一份實作）。

```
ID=86 Name=應龍水珠-浮游射擊 Mode=Familiar FireInterval=1.2 Speed=9 Radius=0.2 LifeTime=2 Range=8 OrbitalRadius=1 OrbitalCount=2
武器 72 應龍水珠：Damage=3 ManaCost=0.5 WeaponSpritePath=Weapon/single/weapon_waterorb BulletScale=2 FamiliarVfxId=38 FamiliarSize=0.8 FamiliarSpin=60
效果 40 應龍水珠（GemTable）：Calc=Level Attribute=PassiveWeapon Target=Jewelry PassiveWeaponID=72   ← 2026-12-03：被動武器＝一種效果，等級＝每次射幾道
道具 503 應龍護身符：EquipSlot=Amulet IconPath=UI/Icons/Equipment/amulet_waterorb InnateFx=40@1   ← 護身符自帶「應龍水珠 lv1」（良品），WeaponID 留空
```

### Sweep 掃射
（2026-11-11 新增，路西法之怒；作者規格：宮崎駿動畫巨神兵的大砲。⏳ 未編譯未實測。）

**一發的流程**：施放者頭頂上方（腳底＋可見身高×`SweepOriginHeight`）有一個源點 → 光束 0.1 秒內**劈到自己腳底** → 落點**沿地面一路掃向瞄準點**（`SweepSpeed`）→ 掃過的線上每隔 `ExplodeSpacing` 排一顆爆炸，光束經過該點 `ExplodeDelay` 秒後炸開。

- **光束本身不傷人**，傷害全在爆炸：每顆爆炸對半徑 `AreaRadius`（空＝1）×`BulletScale` 內的每個目標各結算一次武器 `Damage`；**同一隻怪被好幾顆炸到，每顆都吃**。可破壞地上物也會被炸（走 `IDamageable`）。
- **分裂**：`SplitLv`／`SpreadSpacing`／`SpreadMaxAngle` ＝ 幾道光束（1＋等級）、扇形；全部從同一個源點出發、同時掃，各道各自排爆炸。
- **射程與牆**：朝瞄準方向**固定掃 `Range` 那麼遠**（空＝12，從腳底量；2026-11-11 作者改：只掃到滑鼠位置常常太短）；填 **-1** 才是舊行為「只掃到瞄準點」。每道從腳底朝終點打一條細射線，**撞牆就停在牆前**；配方 `BlockedByEnvironment=0` 則**不檢查牆、直接掃過牆與不可走區域**（路西法之怒是 0）。遠射珠加的就是 `Range`。
- **冷卻**：＝`FireInterval`，**從施放那一刻算**，不等整發播完——上一發還在掃，下一發就能出去，好幾發會疊在一起（2026-11-11 作者改，讓疾發珠有感；原本的「整發播完才能再發」發射鎖已拿掉）。按一下或按住都行。
- **源點跟著人走**（光束上端會隨施放者移動），但地面掃描路徑在施放當下就鎖定。施放者中途死亡／被移除 ⇒ 光束淡出、還沒炸的全部取消。
- **源點光球**：源點有一顆跟光束同色（BeamFxTable 的 `ColorMid`）的能量球（直徑＝可見身高×0.16≈一顆頭，外圈柔光＋偏白亮芯、輕微脈動），光束從它射出；光束掃完時跟著淡出。程式生成、不吃素材，常數在 `SweepStrike` 檔頭（`OrbDiameterRatio` 等）。
- **外觀（WeaponTable）**：光束吃 `BeamFxID`／`BeamWidth`（同雷射，見 [DIPAN_VFX.md](DIPAN_VFX.md) §4d；路西法之怒＝5 紅色雷射）；爆炸特效＝`HitEffectID`；`BulletScale`＝爆炸大小（半徑與特效一起放大，須彌珠）。
- **玩家與怪物共用**：`Scripts/Weapon/SweepStrike.cs`（`SweepStrike.Cast` 回傳整發秒數）。玩家走 `PlayerController.Shoot`（不需要 BulletPrefab），怪物走 `MonsterWeaponUser.TryUse`（擋光束的只有 Environment 層，水不擋）。首領／怪物填 `WeaponId` 指到 Sweep 武器即可。
- 刻意不吃：集氣、連擊（整發本來就長，疊上去發射鎖語意會亂；要開再談）。光束本身用 DipanVfx 的 `BeamVisual` 每幀重餵兩點（`SetPath(pts, BeamFadeSeconds)`，停餵自己淡出）。

```
ID=93 Name=路西法之怒 Mode=Sweep FireInterval=1 BlockedByEnvironment=0 SplitLv=2 SpreadSpacing=15 SpreadMaxAngle=30 Range=18 AreaRadius=2 SweepSpeed=12 SweepOriginHeight=1.15 ExplodeSpacing=1.2 ExplodeDelay=0.3   （Range 18 ≈ 一個畫面寬：正交 size 5 ⇒ 高 10、16:9 寬 17.8）
武器 78 路西法之怒：Damage=8 ManaCost=0 BeamFxID=5（紅色雷射）BeamWidth=0.25 HitEffectID=60（路西法之怒爆炸＝Explosions/stylized_explosion_003 紅，2026-11-11 作者在特效預覽器挑的）
道具 78 路西法之怒（長劍）：EquipSlot=Weapon WeaponID=78 IconPath=UI/Icons/Equipment/icon_luciferwrath
```

### Overhead 頭頂投彈
（2026-11-12 新增，饕餮的專屬武器「饕餮印」；作者規格：範圍內每隻怪頭上出現饕餮鬼魂，從嘴裡吐出炸彈往下掉、掉到怪身上爆炸。⏳ 未編譯未實測。）

**一發的流程**：找出施放者身邊 `Range` 內的目標（**玩家放＝畫面內的敵怪**，友軍與中立 NPC 不算；**怪物放＝玩家與玩家的召喚物**）→ 由近到遠取 `MaxTargets` 個 → 每個目標頭上在 0～`DropStagger` 秒內陸續冒出投彈者（凝結 0.35 秒）→ 從嘴裡吐出炸彈，**`FlightTime` 秒內追著目標落下**（空＝0.35）→ 落在目標身體中心爆炸 → 投彈者停 0.15 秒後散去（尾巴先散）。

- **打得到移動中的怪**：投彈者整段黏在目標頭頂跟著走；炸彈每一幀都對準目標**當下**的位置（吐出時的偏移隨落下縮到 0），怪跑再快也躲不掉。目標中途死掉 ⇒ 落在牠最後的位置。
- **傷害**：每顆炸彈以武器 `Damage` 炸半徑 `AreaRadius`（空＝1）×`BulletScale` 內的每個目標各一次（被追的那隻一定吃到），可破壞地上物也會被炸（玩家放才炸）。陣營由 `CombatSystem` 擋，怪物放的不會炸到自己人。
- **巨大的目標**（佛掌 Scale 6 這類）：距離與「在不在畫面內」都用身體那一條（腳底到頭頂）算，不用身體中心——中心常在畫面外，但身體明明有一段在畫面裡。玩家放的投彈者**一律收進畫面內**（頭頂在畫面外時壓到畫面上緣內側），落點也跟著收在投彈者下方的身體上。
- **不看 `Controllable`**：那是「能不能被骨牢定身」，boss 填 0 是免疫控制、不是打不到（第一版照抄骨牢的篩選，新手夢境的佛掌就被漏掉了）。
- **範圍內沒有目標**：不扣魔、不進冷卻（按著不放，有怪走進範圍就馬上放）；玩家剛按下時跳「範圍內沒有目標」。
- **分裂**（`SplitLv`）＝每個投彈者多吐幾顆（間隔 0.08 秒），`LandingScatterRadius`＝多顆時的落點散開；**連擊**（`BurstLv`／`BurstInterval`）＝**同一批投彈者連吐幾輪**（由 `OverheadDrop` 自己排程，不走玩家的連擊流程、不會重新冒一批）。
- **冷卻**＝`FireInterval`，從施放算起，不等整發播完（多發會疊在一起）。
- **外觀（WeaponTable）**：
  - 投彈者：`DropperStyle`（shader 樣式，有填優先；目前只有 `TaotieInk`＝水墨饕餮幽靈，墨煙溶解＋尾巴擺動，跟饕餮身邊漂浮的那兩隻同一個 shader 與貼圖）或 `DropperVfxId`（任何 VfxTable 序列特效，Loop=1；沒有溶解，散去時直接收掉）；兩個都空＝炸彈憑空出現在頭頂。`DropperSize`＝投彈者高度（世界單位，空＝1.1；饕餮印 1.8）；投彈者底部離頭頂 0.6 × 大小（`OverheadDrop.GapAboveHead`；玩家放的太靠畫面上緣會被壓回畫面內）。新的 shader 樣式加在 `OverheadDrop.StyleTex` 一行。
  - 炸彈：武器自己的子彈圖（`WeaponSpritePath`／`WeaponAniPath`，配方 `RotationSpeed` 讓它翻滾）；大小＝子彈預製物縮放 × `BulletScale` × 施放者體型。
  - 爆炸：`HitEffectID`（大小 × `BulletScale`）。
- **玩家與怪物共用**：`Scripts/Weapon/OverheadDrop.cs`。玩家走 `PlayerController.Shoot`、怪物走 `MonsterWeaponUser.TryUse`（`TryOverhead`）。
- 刻意不吃：集氣、廣角（沒有扇形）、地面特效（怪物放的會變成友傷問題，要開再談）。
- **一般版 vs 專武**：一般拿到的這種武器 `Range` 填小（空＝6，只炸身邊幾隻，遠射珠可以加）；饕餮印填 18（約一個畫面寬）＝全畫面。

```
ID=94 Name=饕餮印 Mode=Overhead FireInterval=1 SplitLv=2 Range=18 AreaRadius=1.2 FlightTime=0.35 LandingScatterRadius=0.7   （MaxTargets、DropStagger 留空＝不限、0.4；SplitLv 2＝每隻幽靈吐 3 顆，2026-11-12 作者要震撼感）
武器 79 饕餮印：Damage=6 ManaCost=0 WeaponSpritePath=Weapon/single/weapon_bomb（借火焰拋擲彈的炸彈）BulletScale=1.5 HitEffectID=61（饕餮印爆炸＝Explosions/stylized_explosion_006 blue＋冷藍套色，2026-11-12 作者在特效預覽器挑的；原本借的 1 號爆炸作者嫌太糟）DropperStyle=TaotieInk DropperSize=1.8（2026-11-12 作者實機：1.1 看不清楚）
道具 79 饕餮印（法印）：EquipSlot=Weapon WeaponID=79 IconPath=UI/Icons/Equipment/icon_taotieseal
```

### RainCloud 雨雲
（2026-12-28 新增，應龍專武「應龍淚」。⏳ 已編譯、未實測）

在滑鼠處（離自己超過 `Range`〔空＝8〕就拉回邊緣）上方聚起一片烏雲，下 `LifeTime` 秒（空＝3）的雨；雨區（俯視橢圓）內的每個目標每 `DotInterval` 秒（空＝**0.3**）各吃一次武器 `Damage`。

- **樣式** `RainStyleID`（必填）＝DipanVfx 的 RainCloudTable（雨區大小、雨勢、聚雲散雲時間，[DIPAN_VFX.md](DIPAN_VFX.md) §4i）。沒填或表裡沒有 ⇒ 按了沒反應（不扣魔、不進冷卻）。
- **變慢**用配方的 `StatusLv`（`減速:5`＝−40%、3 秒，雨裡一直刷新；頭目免疫），不是另外寫的。
- **追蹤**：平常停在原地；`HomingLv`>0（配方或追蹤珠）才飄去追畫面裡最近的活怪，速度＝追蹤轉速 ÷60 × 樣式表 `FollowSpeed`（lv1＝1.2、lv5＝3.6 單位/秒）。雲在天上，不管牆。
- **冷卻**＝`FireInterval`，從施放算起；**同時最多兩片**，再放就讓最舊的提早收雨。
- 能力珠：須彌→雨區與雲、疾發→冷卻與傷害節拍、遠射→雨下更久＋放更遠、追蹤→會追怪、銳利→傷害。刻意不吃：集氣、連擊、分裂。
- 目前只有玩家放（`PlayerController.ShootRainCloud`）。

```
ID=117 Name=應龍淚 Mode=RainCloud FireInterval=2.0 Range=9 StatusLv=減速:5 RainStyleID=1
武器 111 應龍淚：Damage=10 ManaCost=14；112 應龍淚(夢境)／918 測試：Damage=30 ManaCost=0 BulletScale=2.8（同一個配方）
```

### Spirit 靈獸
（2026-11-19 新增，作者規格：「按一下釋放出來、在畫面中游弋，怪物碰到會受傷，有追蹤就去追怪」；電龍是第一隻，之後火虎、冰鳳同一套。⏳ 已編譯、未實測）

**一發的流程**：從施放者身體中心放出 1＋`SplitLv` 隻（多隻時以瞄準方向為中心、照 `SpreadSpacing`／`SpreadMaxAngle` 扇形散開出發）→ 每隻以 `Speed`（空＝4）在畫面裡亂游 `LifeTime` 秒（空＝10）→ 淡出消失。

- **游法**：前進方向用幾個不同頻率的正弦平滑亂轉；靠近畫面邊緣（主相機可見範圍）就往中間轉——**不碰牆、不出畫面**。身體跟著頭走過的軌跡（像貪食蛇），剛放出來時從出生點「長出來」；加一道往尾巴傳的左右擺動。
- **追蹤**：`HomingLv`>0 ⇒ 每 0.25 秒挑一次**畫面裡最近的活怪**，以追蹤等級換算的轉向速度（lv1＝60°/秒，每級 +30°）游過去；沒有怪就照常亂游。
- **傷害**：**整條身體都算**。每 0.1 秒沿身體每隔約 0.5（×`BulletScale`）取一點、用該處身體半寬做圓形判定（頭部大三成）；**同一隻怪每 `DotInterval` 秒（空＝0.5）最多被咬一次**，每次吃武器 `Damage`，有填 `HitEffectID` 就在怪身上播。只打 TargetLayers（玩家放＝怪物層），不打牆與地上物。
- **冷卻**＝`FireInterval`，從施放算起；上一隻還在游也能再放，好幾隻會同時在場。
- **大小**：武器 `BulletScale`（須彌珠）＝身長、粗細、頭爪、判定一起放大。能力珠：速度珠→游速、射程珠→`LifeTime`、攻速珠→`FireInterval` 與 `DotInterval`、追蹤珠→`HomingLv`、分裂珠→隻數。
- **外觀（WeaponTable）**：`SpiritFxID` **必填**，指向 DipanVfx 的 SpiritFxTable（頭圖、無縫身體貼圖、爪、纏身與尾巴電弧、擺動與亂游手感；見 [DIPAN_VFX.md](DIPAN_VFX.md) §4e）。沒填或表裡沒有 ⇒ 按了沒反應（不扣魔、不進冷卻）。
- **龍捲風（2026-12-14 夜鴉風暴）**：外觀表那一列 `Kind=Tornado` 時放出來的是龍捲風（漏斗＋盤旋烏鴉，見 [DIPAN_VFX.md](DIPAN_VFX.md) §4e〈龍捲風〉），游法、追蹤、傷害節拍完全同上；判定改成**貼地中心一點、半徑＝外觀表 `HitRadius`×`BulletScale`**。配方 106（正式：1 道、速度 3、5 秒、每 0.4 秒）、107（夢境：一次 3 道 `SplitLv 2`＋`SpreadSpacing 60`、冷卻 0.8 秒〔2026-12-14 作者：原 2 秒太久，專武要打爽〕、**內建追蹤 `HomingLv` 3**〔同日作者要求，不必裝追蹤珠就會追怪〕、速度 3.5、6 秒、每 0.3 秒）；武器 91 夜鴉風暴（傷害 10、耗魔 12）／92 夜鴉風暴(夢境)（傷害 30、耗魔 0），`SpiritFxID`＝3。
- **目前只有玩家放**：`Scripts/Weapon/SpiritStrike.cs`（遊戲端：施放、追蹤目標、身體判定）＋ DipanVfx `SpiritBeast`（游法與外觀）。怪物拿到這種武器會跳「模式還沒搬進 WeaponCastService」警告。
- 刻意不吃：集氣、連擊（一隻游 10 秒，疊連擊沒意義）、穿透／反彈（不碰牆、本來就整條穿過去）、`Range`、`Radius`（判定粗細看外觀表 `BodyWidth`）。

```
ID=901 Name=測試-電龍（亂游） Mode=Spirit FireInterval=1.5            （Speed、LifeTime、DotInterval 留空＝4、10、0.5）
ID=902 Name=測試-追蹤電龍     Mode=Spirit FireInterval=1.5 HomingLv=3
武器 901／902 測試-電龍：Damage=5 ManaCost=15 SpiritFxID=1（電龍）
ID=903 Name=測試-九條追蹤黑龍 Mode=Spirit FireInterval=1.5 SplitLv=8 SpreadSpacing=45 SpreadMaxAngle=360 HomingLv=3   （一次 9 條、平均分一整圈出發）
武器 903 測試-九條追蹤黑龍：Damage=5 ManaCost=15 RecipeID=903 SpiritFxID=2（黑龍）
道具 901 測試・電龍（icon_palmthunder）、902 測試・追蹤電龍（icon_thunderbomb）：GM 測試武器，不在抽選池；903 測試・黑龍（icon_voidmaw）
ID=904 Name=測試-九條追蹤電龍 Mode=Spirit FireInterval=1.5 SplitLv=8 SpreadSpacing=45 SpreadMaxAngle=360 HomingLv=3   （同 903，換電龍）
ID=905 Name=測試-追蹤黑龍     Mode=Spirit FireInterval=1.5 HomingLv=3   （同 902，換黑龍）
武器 904 測試-九條追蹤電龍：RecipeID=904 SpiritFxID=1；905 測試-追蹤黑龍：RecipeID=905 SpiritFxID=2（Damage 5、ManaCost 15 同上）
道具 904 測試・九條電龍（icon_skylightning）、905 測試・追蹤黑龍（icon_soulbanner）
```

### 3.12 `SubRecipeID` vs `SubWeaponOnHit`（兩個都叫 Sub，別搞混）

| | `SubRecipeID` | `SubWeaponOnHit` |
|---|---|---|
| 指向 | **配方**（只有行為） | **武器**（自帶外型／傷害） |
| 外型 | 仿母武器 | 子武器自己的圖 |
| 觸發 | 配合 `SplitTiming` 由彈道系統分裂 | 子彈命中時由主遊戲在命中點生成（`SubWeaponHitTarget` 過濾） |
| 用途 | 「先散射再反彈」這種純行為組合 | 「打到東西迸出一窩長相不同的新武器」（蜂巢→蜜蜂） |

- 迸發方向沿命中面法線往外（生成點會沿法線推出去，避免生在牆裡被自己的重疊檢查瞬殺，見 PROBLEMS **B5**）。
- 子武器只支援 **Normal** 模式；指向其他模式會印 Warning 並不生成。別接成循環（A 迸 B、B 迸 A）。

### 3.13 連擊（`BurstLv` ／ `BurstInterval`）

**扣一次扳機連射 N 發**——很多遊戲的「三連發」。跟集氣一樣是**附加在任何離散模式上的開關**，不是新的 `Mode`：填 `BurstLv 2`（多連 2 發＝三連發）、`BurstInterval 0.08`，一般子彈就是三連發、近戰就是三連斬、法陣就是連放三個、召喚就是連叫三次、突進是連衝三段（每段重新朝滑鼠）。

怎麼算：第一發跟平常一樣（扣魔、發射特效、攻擊動作），之後每隔 `BurstInterval` 秒自動補一發，**期間不看按鍵也不看冷卻**（放開也會射完）；**魔只在扣扳機那一發扣一次**，後面補的發數不扣（連擊＝「一份魔力連射 N 發」，否則跟按著連射沒差別——作者實測 10 連發耗魔 10 一按就空，拍板改掉）；每發各自分裂／反彈／追蹤；召喚滿了那串就中止。`FireInterval` 冷卻**從最後一發算起**，所以一輪的實際週期＝`BurstLv×BurstInterval + FireInterval`。

- **瞄準鎖定**：整串連擊都朝扣扳機那一刻的方向／落點，中途滑鼠移走後面幾發不跟（作者實測 5 連發第 4 發轉向後拍板）。子彈／近戰／突進／連鎖鎖**方向**（突進會移動玩家，鎖點會歪），法陣／落雷／拋物線鎖**落點**。程式：`AimWorldPoint()`／`AimDirectionToMouse()` 在 `_burstAimLocked` 時回鎖住的值，所有離散發射路徑都走這兩個，**別直接讀 `Input.mousePosition`**。
- 集氣＋連擊：集氣放開的那一發是 ×3 快照，**整串連擊都是 ×3**（拍板：簡單、也符合「蓄力放大招」的直覺；覺得太強就在配方降 `BurstLv`）。
- 換武器／換圖／不能開火時，沒射完的連擊作廢。
- Laser／Aura 沒有「發」的概念、Orbital 每次施放會清掉上一組環（連擊等於白射），所以這三種無效；表上填了載入會 Warning、不會讀。
- 上限：連擊總發數 ≤ 16、`BurstInterval` ≥ 0.02（`PlayerAbilities` 安全夾值）。
- 範例：配方 43「三連擊直線彈」＋武器 30「三連飛劍」（ItemTable 30）——`FireInterval 0.6`、`BurstLv 2`、`BurstInterval 0.08`，扣一次三劍連出、再等 0.6 秒。連擊珠（效果 26）加等級，全身相加。
- 程式：`PlayerController` 的 `_burstRemaining／_burstTimer／_burstWeapon`、`AfterShot()`（冷卻與排程統一在這）、`HandleFiring` 開頭的「連擊進行中」分支。

### 3.14 平行彈（`ParallelLv` ／ `ParallelSpacing` ／ `ParallelMaxWidth`）

**同方向並排 N 道**（弓箭傳說的 Front Arrow）。跟散射不同：散射是扇形攤開、越遠越散；平行是一排等距的直線，遠近一樣寬。只有一般子彈與拋物線吃（拋物線＝落點並排）。

**三個刻意的設計**（都是研究「15 道平行會怎樣」得出的）：
1. **全部從玩家位置出生、飛出去 0.15 秒內散開拉直**（`LaneBehavior`）：不是真的並排出生。真的並排會生在牆裡被 `CheckSpawnOverlap` 瞬殺（走廊裡射 15 道可能 13 道一出生就沒了）。散開走的是速度向量，彈道系統的 CircleCast 碰撞照常生效，貼牆那幾道會正常撞牆／反彈。畫面上是一個小 V 字瞬間展開成一排。
2. **總寬鎖定**：`ParallelSpacing × (N−1)` 超過 `ParallelMaxWidth`（預設 3；畫面高 10）就壓縮間距，道數多了就是一堵密實的劍牆，不會半排生在畫面外。
3. **一次扣扳機總顆數 ≤ 128**（`PlayerController.MaxBulletsPerTrigger`）：平行 × 分裂 × 連擊是相乘的（15×5×5＝375），超過就砍平行道數、印一次 Warning。平行道數本身 ≤ 16。

- 每一道各自吃分裂／反彈／追蹤／軌跡：`OnSpawn` 分裂的子彈由 `BallisticsEngine` 繼承母彈的 `LaneBehavior` 工廠（整排一起散開）；`OnHit`／`OnDeath` 分裂發生在遠處，不繼承。
- 追蹤＋平行：散開的 0.15 秒內追蹤會跟側向速度打架，之後各道各自彎向目標——正常。
- 範例：配方 45「三道平行直線彈」＋武器 32「三道飛劍」（ItemTable 32）。平行珠（效果 27）加等級，全身相加。
- 程式：`BallisticsSystem/Runtime/Behaviors/LaneBehavior.cs`；`BallisticsEngine.Spawn` 多一個 `extraBehavior` 工廠參數、`BulletInstance.SpawnExtraBehavior`／`IsSpawning`；`PlayerController.ParallelOffsets()`、`ShootNormal`／`ShootParabolic` 多一層迴圈。

---

## 4. 能力珠 × 模式

2026-11-17 起效果改成 **24 種**（綿延併入遠射、頻擊併入疾發、粗束併入須彌），而且**全身同種效果的等級相加後查一次表**（規則見 [EQUIPMENT.md](EQUIPMENT.md) §4）。
下表的「有效」由程式自動推導：效果屬性對應哪些欄位寫在 `EquipAttributes.cs`，那些欄位對哪個模式有效寫在 `WeaponModeSpec.cs`——**兩者是單一真相**，本表是抄出來給人看的。

效果對「目前武器的模式」無效時：**`PlayerAbilities` 套用時跳過**；鍛造介面目前是提示不擋（灰顯＋toast＋tooltip，第②階段會改成武器上直接擋）。「目前武器」＝鐵砧上那把（是武器時）或裝備中的武器（珠子鑲在珠寶上時）。

| 效果（屬性） | Normal | Orbital | Parabolic | Laser | Aura | Chain | SkyStrike | Summon | GroundCast | Melee | Dash |
|---|---|---|---|---|---|---|---|---|---|---|---|
| 反彈（Bounce） | ✓ | ✓ | ✗ | ✓ | ✗ | ✗ | ✗ | ✗ | ✗ | ✗ | ✗ |
| 穿透（Pierce） | ✓ | ✓ | ✗ | ✓ | ✗ | ✗ | ✗ | ✗ | ✗ | ✗ | ✗ |
| 迅捷（Speed） | ✓ | ✓ | ✓ 縮短 `FlightTime` | ✗ | ✗ | ✗ | ✗ | ✗ | ✗ | ✗ | ✗ |
| 銳利（Damage） | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ | ✗ | ✓ | ✓ | ✓ |
| 追蹤（Homing） | ✓ | ✓ | ✗ | ✓ | ✗ | ✗ | ✗ | ✗ | ✗ | ✗ | ✗ |
| 分裂（Split） | ✓ | ✓ | ✓ | ✓ | ✗ | ✓ | ✓ | ✗ | ✗ | ✗ | ✗ |
| 須彌（Size：`BulletScale`＋`BeamWidth`） | ✓ | ✓ | ✓ 含爆炸範圍 | ✓ 光束粗細 | ✓ 光圈 | ✓ 光束粗細 | ✓ 範圍＋雷柱 | ✗ | ✓ 半徑＋圖 | ✓ 半徑＋特效 | ✓ 寬度＋特效 |
| 疾發（AttackRate：發射間隔／節拍） | ✓ | ✓ | ✓ | ✓ 節拍 | ✓ 地面特效節拍 | ✓ | ✓ | ✓ 冷卻 | ✓ | ✓ | ✓ |
| 遠射（Range：`LifeTime`／`Range`） | ✓ 存活時間 | ✓ 整組時間 | ✗ | ✓ 光束長（-1 不動） | ✗ | ✓ 首段 | ✗ | ✗ | ✓ 施放距離 | ✗ | ✗ |
| 廣角（SpreadAngle） | ✓ | ✓ | ✓ | ✓ | ✗ | ✓ | ✓ | ✗ | ✗ | ✗ | ✗ |
| 群環（OrbitalCount） | ✗ | ✓ | ✗ | ✗ | ✗ | ✗ | ✗ | ✗ | ✗ | ✗ | ✗ |
| 環距（OrbitalRadius） | ✗ | ✓ | ✗ | ✗ | ✗ | ✗ | ✗ | ✗ | ✗ | ✗ | ✗ |
| 連鎖（ChainCount） | ✗ | ✗ | ✗ | ✗ | ✗ | ✓ | ✗ | ✗ | ✗ | ✗ | ✗ |
| 引雷（ChainRadius） | ✗ | ✗ | ✗ | ✗ | ✗ | ✓ | ✗ | ✗ | ✗ | ✗ | ✗ |
| 鎖敵（AimConeAngle） | ✗ | ✗ | ✗ | ✗ | ✗ | ✓ | ✗ | ✗ | ✗ | ✗ | ✗ |
| 吸落（SnapRadius） | ✗ | ✗ | ✗ | ✗ | ✗ | ✗ | ✓ | ✗ | ✗ | ✗ | ✗ |
| 群召（SummonCount） | ✗ | ✗ | ✗ | ✗ | ✗ | ✗ | ✗ | ✓ | ✗ | ✗ | ✗ |
| 眾生（SummonMaxAlive） | ✗ | ✗ | ✗ | ✗ | ✗ | ✗ | ✗ | ✓ | ✗ | ✗ | ✗ |
| 廣刃（MeleeAngle） | ✗ | ✗ | ✗ | ✗ | ✗ | ✗ | ✗ | ✗ | ✗ | ✓ | ✗ |
| 長驅（DashDistance） | ✗ | ✗ | ✗ | ✗ | ✗ | ✗ | ✗ | ✗ | ✗ | ✗ | ✓ |
| 聚氣（ChargeTime） | ✓ | ✓ | ✓ | ✗ | ✗ | ✓ | ✓ | ✗ | ✓ | ✓ | ✓ |
| 省魔（ManaCost） | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ |
| 連擊（Burst） | ✓ | ✗ | ✓ | ✗ | ✗ | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ |
| 平行（Parallel） | ✓ | ✗ | ✓ 落點並排 | ✗ | ✗ | ✗ | ✗ | ✗ | ✗ | ✗ | ✗ |

- **須彌**＝大小（施放大小＋光束粗細；2026-11-17 合併原「粗束」）：對非子彈模式是「範圍與視覺一起放大」（所見即所得）；雷射／連鎖放大的是光束粗細。
- **疾發**＝攻擊頻率（合併原「頻擊」）：單發型縮短發射間隔、雷射加密節拍、**佛光加密地面特效的節拍**（`GroundEffectInstance.IntervalScale`）。一律用除法 `÷（1＋總和）`，永遠不會歸零。
- **遠射**＝射程（合併原「綿延」）：子彈延長存活時間、雷射與施放類加長 `Range`；浮游兩者一起（子彈飛更遠、索敵更廣）。
- **聚氣**改成百分比除法（集氣時間 ÷（1＋總和）），`ChargeMode=0` 的武器鑲了沒感覺（模式判有效，但集氣沒開）。
- **吸落**是加值（每級 +0.5 單位），因為落雷的吸附半徑起點常是 0，百分比乘 0 等於白鑲。
- 反彈珠對連鎖閃電**不會**增加跳數（跳數是獨立欄 `ChainCount`，用連鎖珠加）——拍板的設計。
- 追蹤珠對連鎖／落雷無效（連鎖的鎖定錐與落雷的吸附各有獨立欄 `AimConeAngle`／`SnapRadius`）。
- **刻意沒做成效果的欄位**：`Radius`（碰撞半徑）、`AreaRadius`、`DashWidth`、`FlightTime` 與須彌／迅捷重疊；`RotationSpeed`／`ArcHeight`／`SpriteAngleOffset` 純視覺；`LandingScatterRadius`／`TrailStep` 加了是變差；`SummonRadius` 只是出生位置；ID／枚舉／開關類（`GroundEffectID`、`SubWeaponOnHit`、`BounceTarget`、`SplitTiming`、`ChargeMode`…）不是「加數值」能疊的，那是另一種「附魔」，之後再談。
- **迴旋（Boomerang，不在上表）**：迅捷、遠射（`Range`＝每趟距離）、銳利、須彌、疾發、省魔有效；反彈、穿透、追蹤、分裂、廣角、聚氣、連擊、平行**無效**（穿透本來就無限、壽命自動算）。
- **浮游（Familiar，不在上表）**：群環（本體數量）、環距、疾發（每個本體的間隔）、銳利、須彌（＝子彈大小，本體不變）、遠射（子彈存活＋索敵半徑），以及一般子彈那一套（反彈、穿透、迅捷、追蹤、分裂、廣角、平行）、省魔都有效；**聚氣、連擊無效**（沒有扳機）。
- **掃射（Sweep，不在上表）**：銳利（每顆爆炸傷害）、須彌（爆炸半徑與特效＋光束粗細）、分裂／廣角（光束道數與扇形）、遠射（最遠掃描距離）、疾發（＝冷卻，從施放算起）、省魔有效；聚氣、連擊無效。
- **頭頂投彈（Overhead，不在上表）**：遠射（索敵半徑，打到幾隻）、銳利、須彌（炸彈＋爆炸半徑與特效）、迅捷（縮短 `FlightTime`＝掉得更快）、分裂（每個投彈者吐幾顆）、連擊（同一批連吐幾輪）、疾發、省魔有效；反彈、穿透、追蹤、廣角、平行、聚氣**無效**。
- 每種效果的白話說明見 [GEM_CATALOG.md](GEM_CATALOG.md)（⚠ 數值與範例是 2026-11-17 改版前的，待重寫；數值以 `GemTable.csv` 為準）。
- **要加新效果**：GemTable 加一列，`Attribute` 填 `EquipAttributes.cs` 認得的屬性，有效性自動推導、不用另外維護。要加**新屬性**才需要改程式（`EquipAttributes.Build` 加一行＋`PlayerAbilities` 寫怎麼套）。

---

## 5. `GroundEffectID` 在各模式的角色（與 GroundEffectTable 的接法）

| 模式 | 角色 | 傷害來源 | 額外要求 |
|---|---|---|---|
| Normal／Orbital／Laser | 命中時附加 | GroundEffectTable 的 `Damage` | `GroundEffectHitTarget` 決定打到什麼才放 |
| Parabolic | 落地附加 | GroundEffectTable 的 `Damage` | `GroundEffectHitTarget=Ground` |
| SkyStrike | 落點留痕 | GroundEffectTable 的 `Damage` | — |
| Aura | **本體（必填）** | **武器表 `Damage`** | 該列 `Duration=-1`、`RenderMode=Glow`/`Single` |
| GroundCast | **本體（必填）** | **武器表 `Damage`** | — |

`GroundEffectTable.csv` 欄位（`ID, Name, Radius, Duration, DamageInterval, Damage, AniPath, AniNumber, AnimFPS, TileSize, RenderMode, SigilPath, LightRadius`）與 tile 鋪圓規則見 [GROUND_EFFECT.md](GROUND_EFFECT.md)。

---

## 6. 常見問題

**Q：填了 `SplitLv=2` 卻只射出 1 顆？**
2026-08-26 起不會了——`SplitTiming` 留空＝發射時分裂。若還是 1 顆，看 Console 有沒有 `[RecipeTable]` 的 Warning（可能 Mode 填錯，或 `SplitLv` 對該模式無效）。

**Q：Console 印「X 對某模式無效，會被忽略」是壞了嗎？**
沒壞，是提醒你這格填了沒用的東西（值不會被讀）。清掉那格就不印。

**Q：我加了一欄，程式要改哪裡？**
`WeaponModeSpec.BuildFields` 加欄位規格、`BuildModes` 把它加進會吃它的模式、`RecipeEntry.FromFields` 讀它、用到它的發射分支讀 `RecipeEntry`／`ProjectileData`。表頭放哪一群都可以（依名字讀）。

**Q：想做「散彈＋反彈」？**
散彈配方 `SplitLv=2, SpreadSpacing=30`，`SubRecipeID` 指向一個有反彈的配方。

**Q：環繞彈的 `Speed` 代表什麼？**
切線速度。角速度＝Speed÷OrbitalRadius；Speed=5、半徑 2 → 約每 2.5 秒轉一圈。

**Q：能力珠鑲上去沒反應？**
先看鍛造介面有沒有跳「對目前武器沒效果」——那顆珠對這種模式本來就無效（第 4 節）。換把武器就有用。

---

## 從舊表遷移對照

> 這節是 **2026-08-26** 那次的對照（歷史紀錄）。**2026-11-17** 行為欄改等級、分裂角度改間距＋上限的對照與遷移結果見 [EQUIPMENT.md](EQUIPMENT.md) §9。

| 舊（2026-08-26 前） | 新 |
|---|---|
| `IsOrbital=1`／`IsParabolic=1`／`IsLaser=1`／`IsAura=1`／`IsChain=1`／`IsSkyStrike=1`／`IsSummon=1`／`IsGroundCast=1`／`IsMelee=1`／`IsDash=1` | `Mode=Orbital`／`Parabolic`／`Laser`／`Aura`／`Chain`／`SkyStrike`／`Summon`／`GroundCast`／`Melee`／`Dash` |
| 拋物線的 `Speed`（＝飛行秒數） | `FlightTime` |
| 連鎖的 `MaxBounces`（＝跳數） | `ChainCount` |
| 連鎖的 `HomingTurnSpeed`（＝錐角） | `AimConeAngle` |
| 落雷的 `HomingTurnSpeed`（＝吸附半徑） | `SnapRadius` |
| `BeamRange` | `Range` |
| `BlastRadius` | `AreaRadius` |
| `UseSegmentedSkyStrike` | `SegmentedColumn` |
| `集氣模式`／`集氣時間縮減` | `ChargeMode`／`ChargeTimeReduction` |
| `GroundEffectTrigger`（只實作過 OnHit） | 刪除 |
| 非子彈模式也得填的 `Radius=0.1, LifeTime=1, SpreadCount=1` 佔位值 | 全部留空 |
| `SpreadCount>1` 必須填 `SplitTiming` | 留空＝`OnSpawn` |

程式側：`RecipeEntry.IsXxx` → `RecipeEntry.Mode == WeaponMode.Xxx`；`BlastRadius` → `AreaRadius`；`IsChargeMode`／`ChargeTimeReductionPercent` → `ChargeMode`／`ChargeTimeReduction`；`ProjectileData.Speed`（拋物線）→ `ProjectileData.FlightTime`。
