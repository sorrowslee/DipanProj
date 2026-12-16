# 配方與武器系統 (Recipe & Weapon System)

> 返回 [文件總覽](README.md)

採用 CSV 雙表架構，實現「配方（飛行行為）」與「武器（遊戲屬性／外觀）」的完全分離。

## 配方表 (RecipeTable.csv)
定義子彈的飛行行為配方，存放於 `Assets/Data/RecipeTable.csv`。

> **2026-08-26 大改**：45 欄（同日再加連擊 2 欄、平行 3 欄 → 50）、依模式分群；一列一種 `Mode`；所有數值欄空白＝預設；`#` 開頭整列＝註解。
> **每個欄位的意義、預設、各模式吃哪些欄、範例，全部在 [RECIPE_DESCRIBE.md](RECIPE_DESCRIBE.md)**，這裡只講程式怎麼讀。

### 讀表方式（`Dipan.Data.CsvTable`，`DipanVfx/Runtime/Data/CsvTable.cs`——2026-11-18 搬進共用套件，主遊戲照用）
- **依表頭名稱取值**：先讀第一列表頭（取括號前的名字，不分大小寫），之後 `row.GetFloat("Range")` 這樣取——欄位可以任意重排、中間插新欄、括號裡的說明隨意改。以前 `v[28]` 這種寫死索引的讀法已全面淘汰（RecipeTable／WeaponTable／GemTable／GroundEffectTable／VfxTable 五張表都換了）。
- 空白＝fallback、不丟例外；表頭缺必要欄或重複會進 `Errors` 由呼叫端 `LogError`；表頭有程式不認得的欄名會 `LogWarning` 列出（抓打錯字）。
- 純 C#、不依賴 UnityEngine，可用一般 C# 編譯器跑單元測試（這次大改就是這樣驗的）。

### 規格表（`WeaponModeSpec`，`Assets/Scripts/Weapon/WeaponModeSpec.cs`）——單一真相
每個欄位的型別／預設／範圍／分組／顯示名，以及**每種 `WeaponMode` 吃哪些欄、哪些必填、欄位在該模式叫什麼**，全寫在這一個檔。三處共用：
1. **載入檢查**（`RecipeManager`／`WeaponManager`）：無效欄有值 → Warning；必填缺 → Error。
2. **能力珠有效性**（`PlayerAbilities`／鍛造介面）——見 [GEM_SOCKET.md](GEM_SOCKET.md)。
3. **武器效果模擬系統**（之後做）：選了 Mode 就知道要顯示哪些欄、產什麼輸入框。

**加新欄或新模式只改這個檔**（`BuildFields` 加欄、`BuildModes` 加模式）＋ `RecipeEntry.FromFields` 讀它 ＋ 發射分支用它。

### `RecipeEntry.FromFields`（`Assets/Scripts/Weapon/RecipeEntry.cs`）——唯一的建構入口
「欄名 → 原始字串」進、`RecipeEntry` 出。CSV 走它、之後的模擬面板也走它。**對該模式無效的欄在這裡就不讀**（不只是警告），所以表上填錯不可能改變行為。
彈道系統看得懂的欄位住 `Data`（`ProjectileData`：Speed／Radius／LifeTime／FireInterval／RotationSpeed／PierceCount／Bounce／Homing／Split／Orbital／Parabolic（`FlightTime`）／Laser（`DotInterval`、`BeamRange`＝CSV 的 `Range`）／TrailStep）；主遊戲側自己結算的欄位直接掛在 `RecipeEntry`（`Mode`／`BounceTarget`／`AreaRadius`／`ChainCount`／`ChainRadius`／`AimConeAngle`／`SnapRadius`／`SegmentedColumn`／`GroundEffectID`／`GroundEffectHitTarget`／`SubWeaponOnHit`／`Summon*`／`MeleeAngle`／`Dash*`／`ChargeMode`／`ChargeTimeReduction`／`LaunchSource`／`BlockedByEnvironment`）。
`ProjectileData.IsOrbital／IsParabolic／IsLaser` 是彈道套件內部的組裝旗標，由 `Mode` 推導，主遊戲不要直接讀它們判模式——一律 `recipe.Mode == WeaponMode.Xxx`。

### `BounceTarget` 映射
`PlayerController` 在發射時將語意值轉為 `NonBounceLayers`：`Environment` → `EnemyLayer`；`Enemy` → `EnvLayer`；`None` → `EnvLayer | EnemyLayer`。

## 武器表 (WeaponTable.csv)

定義武器的遊戲屬性，存放於 `Assets/Data/WeaponTable.csv`。2026-08-26 起表頭依用途分群（通用／子彈外觀／光束外觀／特效 ID），欄名不變、依名字讀。

| CSV 欄位 | 說明 |
|----------|------|
| `ID` | 武器唯一識別碼 |
| `Name` | 武器名稱 |
| `Damage` | 傷害數值 |
| `RecipeID` | 對應配方表的 ID |
| `WeaponSpritePath` | 武器圖檔路徑（相對於 `Assets/Resources/`，不含副檔名），與 `WeaponAniPath` 二擇一 |
| `SpriteAngleOffset` | 圖片角度偏移（度），見下方說明 |
| `WeaponAniPath` | 序列圖路徑前綴（相對於 `Assets/Resources/`，不含編號與副檔名），有值時忽略 `WeaponSpritePath` |
| `WeaponAniNumber` | 序列圖張數，系統自動載入 `{WeaponAniPath}_01` ~ `{WeaponAniPath}_NN` |
| `AnimFPS` | 序列圖播放速度（幀/秒），例如 12 = 每秒 12 幀 |
| `BulletScale` | 子彈縮放倍率，預設為 1（留空等同 1），例如 2 = 放大兩倍 |
| `BeamFxID` | 光束外觀 ID（引用 DipanVfx 的 `BeamFxTable`，雷射／連鎖／掃射／落雷接連鎖用）：1 鏡光 2 雷射 3 電光 4 氣功砲 5 紅色雷射；留空 = 2。見 [DIPAN_VFX.md](DIPAN_VFX.md) §4d（2026-11-18 取代 `BeamStyle`／`BeamColor`／`PixelBeamSet`） |
| `BeamWidth` | 光束命中寬度；外觀寬＝這個 × BeamFxTable 的 `WidthMul`；留空 = 0.5 |
| `FireEffectID` | 發射特效 ID（引用 `VfxTable`）：發射時在玩家身上播一次、朝瞄準方向；留空 / 0 = 不觸發。見 [VFX.md](VFX.md) |
| `HitEffectID` | 擊中特效 ID（引用 `VfxTable`）：子彈／光束命中怪物、障礙物、拋物線落地時在命中點播一次；留空 / 0 = 不觸發。見 [VFX.md](VFX.md) |
| `TrailEffectID` | 軌跡特效 ID（引用 `VfxTable`）：沿子彈飛行路徑每隔配方的 `TrailStep` 距離種一個；留空 / 0 = 不觸發。見 [VFX.md](VFX.md) |
| `TrailSpikeID` | 軌跡地刺 ID（引用 `GroundSpikeTable`，2026-11-17）：沿子彈飛行路徑每隔 `TrailStep` 從地底刺出一組尖刺（**地刺類武器**用這個）；留空 / 0 = 不觸發。見 [GROUND_SPIKE.md](GROUND_SPIKE.md) |
| `SpiritFxID` | 靈獸外觀 ID（引用 `SpiritFxTable`，2026-11-19，DipanVfx）：`Mode=Spirit` 必填（1＝電龍）。頭、身體、爪、電弧與游法手感都在那張表。見 [DIPAN_VFX.md](DIPAN_VFX.md) §4e、[RECIPE_DESCRIBE.md](RECIPE_DESCRIBE.md)〈Spirit 靈獸〉 |
| `FlameStyleID` | 子彈火焰 ID（引用 `FlameTable`，2026-11-18，DipanVfx）：子彈身上燒一團 shader 火（不跟子彈旋轉、依速度往後拖，分裂的子彈也有）；通常搭配把子彈圖留空。見 [DIPAN_VFX.md](DIPAN_VFX.md) §3 |
| `BlastEffectID` | 結束爆炸特效 ID（引用 `VfxTable`，2026-12-16 太歲彈）：只有 Normal；配方 `AreaRadius` > 0 的子彈結束（撞停或時間到）時在原地播，大小＝那一列 Scale × 爆炸半徑（Scale 調成「半徑 1 剛好蓋滿」） |
| `TrailBurstID` | 軌跡爆炸 ID（引用 `ExplosionTable`，2026-12-16 太歲彈）：配合配方 `TrailStep` 沿路每隔一段噴一次 shader 爆炸；只開煙層（火球 0 團、`FlashSize`／`RingWidth`／`SparkCount` 0）的列＝揚起的塵土（ExplosionTable 5）。`BulletStyle=FleshBall` 時從球的後下方冒、大小跟球、依 Y 排序（`VfxManager.SpawnExplosion` 帶排序的多載） |
| `BulletStyle` | 子彈外觀樣式（2026-12-16 太歲彈）：只有 Normal；空＝一般子彈；`FleshBall`＝貼地滾動的肉球（`Weapon/FleshBallVisual.cs`：從腳邊出發、依速度滾動、殘影、撞擊壓扁＋命中定格、影子、依球底 Y 排序、血漬落在球底） |
| `HitBurstID` | 擊中爆炸 ID（引用 `ExplosionTable`，2026-11-18，DipanVfx）：命中／落地時炸一次 shader 爆炸；拋物線落地的大小跟傷害半徑（`AreaRadius×BulletScale`）連動。見 [DIPAN_VFX.md](DIPAN_VFX.md) §4b |
| `SummonEffectID` | 召喚特效 ID（引用 `VfxTable`）：**召喚型武器**（`Mode=Summon`）施放時在**每個生怪點**播一次，怪物**同一幀一起出現**（邊播特效邊出現）；留空 / 0 = 不播、無特效直接生怪。見 [VFX.md](VFX.md)、[BOSS_MODULE.md](BOSS_MODULE.md) |

## 序列圖動畫設定說明

武器可以使用多張 PNG 序列圖讓飛行外觀產生動畫效果。

**使用方式**：
1. 將序列圖片放入 `Assets/Resources/` 下的對應目錄，檔名依序為 `{前綴}_01.png`、`{前綴}_02.png`、...
2. 在 CSV 中填寫 `WeaponAniPath`（路徑前綴，不含 `_01` 編號與副檔名）、`WeaponAniNumber`（張數）、`AnimFPS`（播放速度）
3. 此時 `WeaponSpritePath` 可留空，系統會使用序列圖的第一幀作為初始顯示

**範例**：
* `WeaponAniPath = Weapon/weapon_fire`、`WeaponAniNumber = 6`、`AnimFPS = 12`
* 系統載入：`Weapon/weapon_fire_01` ~ `Weapon/weapon_fire_06`，以每秒 12 幀循環播放
* 分裂子彈自動繼承動畫設定

**二擇一規則**：有 `WeaponAniPath` 就用動畫，沒有就用 `WeaponSpritePath` 靜態圖片。

## SpriteAngleOffset 設定說明

武器圖片在飛行時需要朝向正確的方向。`SpriteAngleOffset` 用來補償圖片原始角度與飛行方向之間的差異。

**設定方式**：
1. 想像這張圖片從畫面**正左方射向正右方**（→ 方向）
2. 此時圖片的「攻擊端」（例如劍尖）需要朝右
3. 如果原始圖片的攻擊端不是朝右，就需要旋轉一個角度讓它朝右
4. 這個旋轉角度就是 `SpriteAngleOffset`

**角度方向**（Unity 2D 標準）：
* 正值 = 逆時針旋轉
* 負值 = 順時針旋轉

**範例**：
* 圖片的劍尖原本朝右上 45° → `SpriteAngleOffset = -45`（順時針轉 45° 讓劍尖朝右）
* 圖片的劍尖原本朝上 → `SpriteAngleOffset = -90`
* 圖片本身就朝右（如水平飛彈、弩矢）→ **`SpriteAngleOffset = 360`，不是 0**（見下方警告）

> ⚠ **`0` 不是「補正 0 度」，是「這顆子彈不要旋轉」**（2026-09-17 踩到，見 [PROBLEMS.md](PROBLEMS.md) **E38**）。
> `BallisticsEngine.cs:127`（發射當下）與 `BulletInstance.cs:141`（飛行中每次移動）都寫成
> `if (SpriteAngleOffset != 0f)` 才套 rotation ⇒ 填 0 的子彈**永遠維持圖的原始朝向**，往下射箭頭還是朝右。
> 所以「圖本身已經朝右、數學上剛好不用補」的素材反而掉進這個洞。
> **水平朝右的圖一律填 `360`**（≡ 0 度、且 `!= 0f`，也在武器工坊 `-360~360` 的合法範圍內）；
> 真的想讓圖不旋轉（圓形光球、炸彈）才填 0 或留空。
> 既有武器裡 `SpriteAngleOffset=0` 又有子彈圖的還有 **ID 2 彎刀／4 炸彈／11 蜂巢／13 御靈水晶**，它們目前都不旋轉。

**往左飛會倒立 → `FlipYWhenLeft=1`**（WeaponTable，2026-09-24 新增）：圖跟著飛行角度轉，往左飛＝轉 180°，
有「上下之分」的圖（骷髏鬼頭、人臉…）就會頭下腳上。填 1 時 `BulletInstance.ApplyFacingFlip` 會在水平速度往左時把
`SpriteRenderer.flipY` 打開（x≈0 垂直飛時維持上一次的狀態）；分裂子彈由 `Instantiate` 複製母彈而繼承。
上下對稱的圖（箭、冰錐、飛劍）不用填。需 `SpriteAngleOffset ≠ 0`。目前是武器 37 引魂幡、38 餓鬼牙符。見 PROBLEMS **E40**。

**命中特效也要跟方向 → `HitEffectAlignBullet=1`**（WeaponTable，2026-09-24 新增）：`TrySpawnHitEffect` 預設一律用 0 度生成命中特效
（爆炸、血花這類不分方向的圖本來就該這樣）。有方向性的命中圖（餓鬼牙符的咬合：往哪飛就該往哪咬）填 1，
命中特效就用**子彈當下的 `rotation.z` 與 `flipY`** 生成——跟 `FlipYWhenLeft` 一起填，往左飛時子彈與咬合都是水平鏡像。
只有子彈命中（`HandleBulletHit`）這條路會帶子彈進來；拋物線落地、近戰、落雷等仍是 0 度。

**命中特效只在打到怪時播 → `HitEffectEnemyOnly=1`**（WeaponTable，2026-09-30 新增）：預設打到什麼都播，
但血花這類圖只該出現在生物身上——血滴子打牆會「牆在流血」。填 1 時 `TrySpawnHitEffect` 在 `hitEnemy=false` 就不播
（打到牆、**可破壞地上物**都不播）。**只對子彈／環繞／迴旋／雷射／連鎖／近戰有效**（近戰需 `SlashStyle ≥ 1` 才有「打中時播」）：這幾條路的呼叫端都知道打到的是不是怪；
拋物線落地、法陣、落雷的命中特效播在落點、呼叫端不傳 `hitEnemy`，所以 `WeaponManager` 對那些模式**直接不讀**這欄
（讀進來會變成永遠不播），填了只會在載入時 Warning。目前填 1 的：武器 36 血滴子。

**近戰揮擊刀光 → `SlashStyle`**（WeaponTable，2026-09-30 新增，只有 `Mode=Melee` 讀）：0／空＝不畫刀光、舊行為（`HitEffectID` 在揮擊時播）；
1＝血月三爪（`MeleeSlashFx` 程序化刀光，畫在判定扇形上，`HitEffectID` 改成打中時在目標身上播；`HitEffectAlignBullet` 對近戰＝「朝自己→目標方向」）。
詳見 [RECIPE_DESCRIBE.md](RECIPE_DESCRIBE.md)〈Melee〉、PROBLEMS **F32**。⚠ 目前沒有武器填（血月鬼爪 2026-10-01 改回舊行為）。

設定完成後，無論玩家往哪個方向射擊，武器圖片都會自動旋轉到正確角度，攻擊端永遠指向飛行方向。分裂子彈也會自動繼承此設定。

## WeaponCastService — 不綁擁有者的發射服務（怪物與玩家共用）

`Assets/Scripts/Weapon/WeaponCastService.cs`（2026-09-17 加）。

**在這之前**「發射一發子彈」只存在 `PlayerController` 裡，整段綁死玩家（滑鼠瞄準、血統體型的出手點、
命中層寫死 `EnemyLayer`、傷害來源寫死 `gameObject`），所以怪物想用同一把武器射同一種子彈時無路可走。

現在「發射」本身抽成靜態服務，**誰射的／從哪射／往哪射／打得到哪一層／命中要做什麼**全是參數（`CastContext`）：
`PlayerController.ShootNormal` 與 `MonsterWeaponUser.TryFireProjectile` 呼叫同一份彈道生成程式，
所以分裂／反彈／追蹤／平行／穿透／軌跡只有一份實作。

- **目前只搬了 `Normal`（直飛彈）**；其餘模式仍住在 `PlayerController`，之後一種一種搬。
  **`Boomerang`（迴旋，2026-09-30）也走 `FireNormal`**：同一條生成路，只是多掛一個 `BoomerangBehavior`（工廠插座與平行彈的 `LaneBehavior` 共用，迴旋不吃平行所以不衝突）；`CastContext.ReturnPoint` 是回程飛向的點（玩家傳 `BodyCenterWorldPos`，留 null＝Owner 的 position）。怪物端 `MonsterWeaponUser` 還只認 Normal，怪物暫時不能用迴旋武器。
  **`Familiar`（浮游，2026-10-01）也走 `FireNormal`**：`PlayerController.FireFamiliarShot` 把 `Origin` 換成本體的位置、`Direction` 換成指向最近的怪，其餘與一般子彈完全相同；本體與發射節奏在 `WeaponFamiliar`（見 [RECIPE_DESCRIBE.md](RECIPE_DESCRIBE.md)〈Familiar 浮游〉）。**同日改成被動武器**：不佔 `GetCurrentWeapon()`，由 `PassiveWeaponSet` 從裝備／血統收集、可多把並存（見 [PASSIVE_WEAPON.md](PASSIVE_WEAPON.md)）；`CanFire` 遇到被動型模式回 false。WeaponTable 為它加了 `FamiliarVfxId`／`FamiliarSize`／`FamiliarSpin` 三欄（`WeaponData` 欄位，`CreateChargedWeaponSnapshot` 與 `PlayerAbilities.ShallowCopy` 兩個複製點都已帶上——**之後 WeaponData 再加欄，這兩處一定要一起加**）。
  **`Sweep`（掃射，2026-11-11）不走 `FireNormal`**，另有共用元件 `Scripts/Weapon/SweepStrike.cs`（光束＋排程爆炸；`SweepStrike.Cast(weapon, ctx)` 回傳整發秒數，呼叫端加進冷卻＝發射鎖）。玩家（`PlayerController.Shoot`）與怪物（`MonsterWeaponUser.TryUse` → `TrySweep`）都已接上，見 [RECIPE_DESCRIBE.md](RECIPE_DESCRIBE.md)〈Sweep 掃射〉。
  搬的原則：**幾何與彈道進來，資源（耗魔／集氣／連擊／能力珠）與命中鏈留在呼叫端**。
- `ParallelOffsets`／`ResolvePierceableLayers`／`ResolveNonBounceLayers` 的實作也搬進來了，
  `PlayerController` 只留一行轉呼叫（拋物線等模式還在用這些名字）。
- 怪物端怎麼用、`TargetLayers` 為什麼是「目標所在的那一層」：見 [BOSS_MODULE.md](BOSS_MODULE.md) §8.4。

## RecipeManager
* 在 `Awake()` 時用 `CsvTable` 載入所有配方，每列交給 `RecipeEntry.FromFields`，問題（[Error]/[Warning]）逐條印到 Console（含行號）。
* 二次解析 `SubRecipeID`，將 ID 解析為 `ProjectileData` 物件引用；會分裂但沒指定子配方的自動補一份「繼承母彈、不再分裂」。
* `All`（唯讀字典）與 `CreateTransient(fields, problems)`（用欄名字典臨時建一列、不登記）是給武器效果模擬面板的入口。

## WeaponManager
* 在 `Start()` 時用 `CsvTable` 載入所有武器（`BuildWeapon` 依欄名取值），透過 `RecipeManager` 解析 `RecipeID` 為 `RecipeEntry` 引用；武器表欄位也過 `WeaponModeSpec.Validate`（例：召喚武器填了子彈圖會 Warning）。
* **`SimulationOverride`**：不為 null 時 `GetCurrentWeapon()` 一律回它（**也會過 `AbilityResolver`**，所以真鑲的珠子對模擬武器有效）——[武器工坊](WEAPON_WORKBENCH.md) 靠這個讓所有發射路徑打模擬武器；`All` 與 `CreateTransient` 同 RecipeManager。
* 使用 `PrefabMapping` 序列化列表模式（與 `MonsterSpawner` 一致），在 Inspector 中拖入子彈 Prefab。
* 光束外觀只讀 `BeamFxID`（整數），實際外觀由 `PlayerController`／`SweepStrike` 建 DipanVfx 的 `BeamVisual` 時查 `BeamFxDatabase`（見 [DIPAN_VFX.md](DIPAN_VFX.md) §4d）；2026-11-18 起不再載入任何雷射素材。
* **初始沒有武器**：`Start()` 只載表、**不指派任何初始武器**（`CurrentWeaponID = 0` ＝ 無武器，`GetCurrentWeapon()` 回 null）。實際武器由 `PlayerController` 依背包武器欄呼叫 `SwitchWeapon` 決定。（2026-07-27 改；此前這裡會強制設成最高 ID，導致玩家空手也能攻擊，且會蓋掉背包指定的武器。）
* **沒有循環切換**：`SwitchToPreviousWeapon()`（E 鍵）已於 2026-07-27 移除——武器一律由背包武器欄決定，不再有繞過裝備的切換途徑。`WeaponData` 的欄位另含 `FireEffectID` / `HitEffectID` / `TrailEffectID`（引用 VfxTable，見 [VFX.md](VFX.md)）。

## BounceTarget 映射邏輯
`PlayerController` 在發射時將 `BounceTarget` 語意值轉為 `NonBounceLayers`：
* `Environment`（反彈障礙物）→ `NonBounceLayers = EnemyLayer`
* `Enemy`（反彈怪物）→ `NonBounceLayers = EnvLayer`
* `None`（不反彈）→ `NonBounceLayers = EnvLayer | EnemyLayer`
