# 地刺（從地底刺出的尖刺）

> 返回 [文件總覽](README.md)
>
> 2026-11-17 建立，取代舊的地刺序列圖（`VfxEffects/EarthSpik`、VfxTable 第 3 列，已刪除）。
> 作者要的感覺：像遁地獸那樣，一整排尖刺沿著前進方向從地底刺出來。

## 1. 怎麼運作

- **傷害不在這裡**：仍是那顆看不見的子彈（配方的穿透／反彈／分裂／追蹤全吃）打的傷害；地刺只是畫面。
- 子彈每飛配方 `TrailStep` 的距離，`BulletInstance.OnTrailPoint` → `PlayerController.TrySpawnTrailEffect` →
  武器表 `TrailSpikeID > 0` 時呼叫 `VfxManager.SpawnGroundSpikes` → `GroundSpikeBurst.Spawn` 在當下位置長一組。
  - 同一個呼叫點也照舊處理 `TrailEffectID`（VfxTable 序列圖），兩欄可以同時填。雷射的火焰柱只看 `TrailEffectID`。
- 一組 ＝ `CountMin`～`CountMax` 根刺（在前進方向的垂直方向散開）＋ 腳下一張裂口 ＋ 破土一團揚塵。
- 每根刺的演出：
  1. **刺出**（`RiseTime`）：沿著刺自己的軸從地平線下往上推，easeOutCubic；同時縱向拉長 `Overshoot`，
  2. 到頂後 0.1 秒彈回原長，**停留** `HoldTime`，
  3. **收尾**（`RetractTime`）：`RetractMode=Retract` 縮回地底（先慢後快）；`Fade` 原地淡出。
  - 一叢裡各根錯開 0～`StaggerTime` 秒冒出。
- 方向：圖預設**往右彎**。子彈往左飛時自動左右翻；幾乎垂直飛時隨機翻。傾斜角 `LeanAngle` 朝前進方向倒，上下飛時自動變小。

## 2. 檔案

| 檔案 | 角色 |
|---|---|
| `Assets/Data/GroundSpikeTable.csv` | 設定表（一列一種刺）。拖在 MainScene 的 `VfxManager` → `Ground Spike CSV`（已拖好；編輯器下沒拖也會直接讀資產） |
| `DipanVfx/Runtime/GroundSpike/GroundSpikeData.cs` | 一列的資料 ＋ `GroundSpikeDatabase`（載入、查詢）。**2026-11-18 搬進共用套件 DipanVfx**（namespace `Dipan.Vfx`），見 [DIPAN_VFX.md](DIPAN_VFX.md) |
| `DipanVfx/Runtime/GroundSpike/GroundSpikeBurst.cs` | 一組的演出 ＋ 物件池（用完 `SetActive(false)` 放回去，不 Destroy） |
| `DipanVfx/Runtime/Resources/Shaders/GroundSpike.shader` | `Custom/GroundSpike`：**世界座標的地平線以下不畫**（`_GroundY`）、貼地那段壓暗（`_GroundShade`／`_ShadeHeight`）、淡出（`_Fade`）、整體壓暗（`_Dim`） |
| `Resources/VfxEffects/GroundSpike/` | 圖：`stone_*`（石刺）、`root_*`（樹根刺），各有 `spike1~4`、`crack`、`dust` |
| `Scripts/Combat/VfxManager.cs` | 載入表、`SpawnGroundSpikes` |
| `Scripts/Weapon/WeaponData.cs`／`WeaponManager.cs`／`WeaponModeSpec.cs` | 武器表新欄 `TrailSpikeID`（在 `TrailEffectID` 右邊）；Normal／環繞／拋物線／浮游有效 |

## 3. GroundSpikeTable 欄位（留空＝預設）

| 欄 | 預設 | 說明 |
|---|---|---|
| `ID`／`Name` | — | 武器表 `TrailSpikeID` 指向 `ID` |
| `Sprites` | — | 尖刺圖的 Resources 路徑，`|` 分隔，隨機挑（一叢裡盡量不重複）。**圖的底邊＝地平線、尖端朝上、往右彎** |
| `CountMin`／`CountMax` | 2／3 | 每個點長幾根。**單根的武器填 1／1** |
| `Height` | 1.4 | **最高那張圖**的高度（世界單位，再乘武器 `BulletScale`＝須彌珠／集氣；2026-12-18 前只乘集氣的 `CastVisualScale`）。同一組圖用同一個縮放，所以矮胖的刺還是比較矮 |
| `HeightJitter` | 0.2 | 每根高度隨機 ±比例 |
| `Spread` | 0.35 | 一叢散開距離（世界單位） |
| `LeanAngle`／`LeanJitter` | 12／8 | 往前進方向傾斜度數／隨機 ±度 |
| `StaggerTime` | 0.06 | 一叢裡各根錯開冒出的最大延遲（秒） |
| `RiseTime` | 0.08 | 刺出秒數 |
| `Overshoot` | 0.08 | 刺出瞬間縱向拉長比例 |
| `HoldTime` | 0.25 | 停留秒數 |
| `RetractMode` | Retract | `Retract`＝縮回地底、`Fade`＝原地淡出 |
| `RetractTime` | 0.15 | 收尾秒數 |
| `CrackSprite`／`CrackSize` | 空／1.2 | 地面裂口（寬度）；空＝不畫 |
| `DustSprite`／`DustSize`／`DustTime` | 空／1.1／0.4 | 揚塵；空＝不畫 |
| `SortingOrder` | 空 | 空＝VfxManager 全域；填小於角色的值畫在腳下（現在兩列都填 5，同舊地刺） |
| `Dim` | 1 | 整體壓暗（暗場景太亮時調低，見 PROBLEMS E11/E12） |

目前兩列：**1 石刺**（地裂刺 6、山崩地裂 65）、**2 樹根刺**（樹妖的枯枝 10003），都填 `Height` 1.5、2～3 根、`Retract`、刺出 0.18 秒、停留 0.3 秒、收回 0.3 秒。

### 3.1「一陣一陣往前刺」的節奏（2026-11-17 作者要求放慢）

往前延伸的速度＝**那顆看不見的子彈的速度**（傷害也是它打的，所以畫面和傷害永遠對得上）；一陣一陣的間隔＝`TrailStep ÷ Speed`。

| 武器（配方） | Speed | TrailStep | 每陣間隔 | 其他 |
|---|---|---|---|---|
| 地裂刺（19） | 20 → **8** | 1.5 → 2 → **1.33** | 0.17 秒 | LifeTime 10 不動（本來就是撞牆才停） |
| 樹妖的枯枝（10003） | 20 → **8** | 1.5 → 2 → **1.33** | 0.17 秒 | 同上 |
| 山崩地裂（65） | 15 → **6** | 1 → 2 → **1.33** | 0.22 秒 | LifeTime 0.8 → **2**，射程維持 12 |

（同日作者再要求「兩根刺之間縮短 1/3」：TrailStep 2 → 1.33。）每一陣從冒出到收完約 0.8 秒，所以畫面上同時會看到 4～5 陣在不同階段（剛冒出／全長／縮回），形成往前推進的波浪。
想要更「一頓一頓」：`TrailStep` 再拉大（間隔變長、每陣更分明）；想要更連續：調小。

## 4. 調手感

> **2026-11-18 起直接在地圖編輯器調**：特效預覽器 →「自製特效（shader）」→ 選石刺／樹根刺，右邊改欄位立刻重播，滿意按「存回 CSV」（見 [DIPAN_VFX.md](DIPAN_VFX.md) §6）。

- 看起來太小／太大：`Height`、`CrackSize`、`DustSize`；整把武器一起放大用武器表 `BulletScale`（須彌珠就是加這個；集氣快照已 ×2）。
- 一排不夠密：配方的 `TrailStep`（地刺 1.5、山崩地裂 1、枯枝 1.5）調小，或 `Spread` 調大。
- 力道不夠：`RiseTime` 調短、`Overshoot` 調大。
- 縮回去不好看：`RetractMode` 改 `Fade`。

## 5. 新增一種刺

1. 圖：照 [CHATGPT_IMAGE_WORKFLOW.md](CHATGPT_IMAGE_WORKFLOW.md)，3×2 圖示表（4 根刺＋裂口＋揚塵）、**洋紅底**、附場景圖＋主角圖當風格錨點；
   prompt 要寫「每根刺底部是乾淨的水平切口、尖端朝上、往右彎、不要地面陰影」。工作檔在 `TempImage/ground_spike/`（`cut_magenta.py` 去背、底部切齊）。
2. 放進 `Resources/VfxEffects/GroundSpike/`，加一列表、武器表填 `TrailSpikeID`。

## 5b. 岩漿柱（`Style=Lava`，2026-12-18 旱魃專武）

作者要「從地底衝上地面的岩漿柱」，跟地刺很像、但要做得漂亮。做法是**地刺表的一種新樣式**，所以武器端完全照地刺：填 `TrailSpikeID`、配方填 `TrailStep`，看不見的子彈打傷害、沿路每隔一段冒一根。
`GroundSpikeBurst.Spawn` 看到 `Style=Lava` 就交給 `DipanVfx/Runtime/GroundSpike/LavaPillarBurst.cs`，不用任何圖，全部程序畫。

| 部件 | 怎麼畫 | shader（`DipanVfx/Runtime/Resources/Shaders/`） |
|---|---|---|
| 柱身 | 一根一張方片：底部外擴往上收、一團團鼓脹往上跑、頂端撕成參差噴口（不做圓頭）；熔岩大流動紋＋縱向暗殼紋（跟柱寬等比）＋**兩層固定像素尺度的細紋**（柱子再大近看都不糊）；邊緣冷殼；柱外一圈柔和橘光。座標對齊「像素格」（`PixelSize`）＝跟角色序列圖一樣的像素感。照柱底 Y 進 Y 排序帶 | `DipanLavaPillar` |
| 岩漿池 | 破土一小灘、崩塌後外擴；溫度 1＝流動熔岩，冷卻成龜裂黑殼（裂縫透一點紅），整組最後 0.6 秒淡掉。貼地（表的 `SortingOrder`） | `DipanLavaPool` |
| 頂端爆光 | 衝到頂那一下，一團白黃光球 0.18 秒內脹大、轉橘、消失；**純加色**（淡出不留褐色殘影） | `DipanLavaFlash` |
| 噴濺 | 到頂時炸出 `JetCount` 道岩漿舌（粗、帶拖尾、受重力落下）；破土與崩塌時灑岩漿滴；落地留光點。每幀組成一個網格，全域特效排序 | `DipanLavaSpray` |
| 共用 | 值雜訊、fbm、熔岩色帶（冷殼黑→暗紅→橘→黃→白黃） | `DipanLavaCommon.cginc` |

- **時間軸**（共用地刺的欄位）：鼓起破口 `BulgeTime` → 衝高 `RiseTime`（過衝回彈，到頂 75% 時炸開）→ 維持 `HoldTime` → 崩塌 `RetractTime`（頂先垮、底部外擴）→ 岩漿池冷卻 `PoolCoolTime`。`Height`＝柱高、`Width`＝半寬（兩欄都再乘集氣的 `CastVisualScale`）；`CountMin`／`CountMax`、`Spread`、`HeightJitter` 照舊。
- **柱底貼地**：子彈是在「出手點」的高度飛（胸口），岩漿柱要往下貼回地面：`PlayerController` 把 `MuzzleWorldPos.y − FeetWorldPos.y` 當 `groundDrop` 傳下去，**只有岩漿柱用**，尖刺維持原本的位置。
- **新欄（只有 Lava 才讀；尖刺列留空）**：`Style`、`Width`、`BulgeTime`、`PoolSize`（0＝不留池）、`PoolCoolTime`、`JetCount`、`PixelSize`。
- **目前一列**：**4 岩漿柱(旱魃印)**＝唯一定義（2026-12-18 作者：先有基礎版、再靠須彌變大；原本專武另開的第 3 列已刪）。柱高 1.56、半寬 0.405；夢境 95／測試 914 用武器 `BulletScale` 2（＝須彌 lv25）放大成柱高 3.12、半寬 0.81（作者實機：模擬定的兩倍角色高 4.68／1.21 在遊戲裡太大，縮小 1/3 後的大小）、一點一根、鼓起 0.08／衝高 0.14／維持 0.30／崩塌 0.32（作者：第一根出來太久，恢復成最早那版、像地刺的速度；模擬第六版之後的 0.14／0.24／0.42／0.45 作廢）、池 1.45 倍、冷卻 1.6 秒、岩漿舌 20 道、像素格 0.0133（＝旱魃序列圖一格）。武器：玩家 **96 旱魃印**、夢境 **95 旱魃印(夢境)**、測試 **914**（見 BLOODLINE §5d）。
- **模擬與對照**：`tools/art/bloodline_Jiangshi/fx/lava_pillar_sim.py`（作者審外觀用；**看質感一律看它輸出的 MP4／PNG，GIF 只有 256 色、大面積漸層會被抖成色階顆粒**——2026-12-18 作者被 GIF 誤導以為很粗糙）；`pillar_port.py`＝`DipanLavaPillar` 的 frag 逐行翻 numpy。**改算式要三邊一起改**。
- **預覽器**：地圖編輯器特效預覽器「地刺」那頁選第 4 列就會播（預覽器是基礎大小＝玩家版）（同一條模擬子彈路徑），表上每一欄都能當場調、存回 CSV。柱子很高，鏡頭切「遊戲」。
- ⚠ 噴濺的速度、粗細、重力照「柱子半寬 ÷ 模擬定稿半寬（91 格）」等比（`LavaPillarBurst._kS`），柱子縮小噴濺跟著縮小。
- 實機修的兩個瑕疵（2026-12-18）：柱底原本切成一條水平直線 → 底緣往地下參差 4～10 格；岩漿舌在遊戲裡像平塗的紙條 → `DipanLavaSpray` 橫向中間亮兩邊暗、尾巴淡出（模擬是逐像素畫的才有層次）。
- **大小規則（2026-12-18 作者）**：先有基礎版，再靠須彌珠變粗變大。`PlayerController.TrySpawnTrailEffect` 冒地刺／岩漿柱的倍率＝武器 `BulletScale`（含須彌珠；集氣快照已 ×2），原本只吃集氣的 `CastVisualScale`（裝須彌畫面不變）。旱魃印 96（第 4 列）裝須彌 lv25（+100%）＝專武大小。
  **判定也一起放大**：一般子彈的判定半徑原本只看配方 `Radius`（`BulletScale` 只縮放子彈物件，隱形載體看不到）。2026-12-18 起 `WeaponCastService.FireNormal` 對**有 `TrailSpikeID` 的武器**把 `BulletScale` 當 `radiusScale` 傳給 `BallisticsEngine.Spawn`（判定半徑＝配方 `Radius` × 倍率；分裂子彈 Instantiate 自母彈、繼承 `BulletInstance.RadiusScale`）。所以配方 `Radius` 一律填**基礎版**的值（旱魃印 0.405＝柱子半寬），須彌／武器表 `BulletScale` 會讓柱子與判定一起變大。其他一般子彈不受影響（radiusScale 1）。
- **v2 畫法（2026-12-18 作者實機：「跟其他特效差很多」→ 方案一）**：柱身拿掉外圈黑褐硬殼與鋸齒邊，改柔邊（側 3／頂 5 格）＋柱外橘光；圓柱明暗（中間黃橘、兩側暗紅不到黑、越往上越熱），紋路改成往上流的塊狀熔岩＋暗紅冷殼塊；不再對齊像素格。`DipanLavaPool` 多畫**地面光暈**（加色，半徑＝柱子半寬 × 2.4，強度隨柱高、柱溫、池溫）把周圍石板照橘；池子改清楚的透視橢圓、暗紅浮板＋亮縫（Voronoi 先扭過）；冷卻改成半透明焦土（alpha 0.45）、池溫退到 0.3 以下就淡掉，不留黑污漬。崩塌改成整根往下縮回地底、變細、後段淡出（v1 是往外攤成一條帶黑邊的橫帶）。外觀審查用 `tools/art/bloodline_Jiangshi/fx/lava_preview_v2.py`（新 frag 逐行 numpy，疊在實機截圖地板上、尺寸與節奏已是表上的值）。
- **表才是真相**：縮小與節奏是實機後改的，模擬腳本 `lava_pillar_sim.py` 還是兩倍角色那版；要再用模擬審外觀時先把它的尺寸與時間改成表上的值。
- ⏳ **須彌珠**目前不影響岩漿柱（跟尖刺一樣只吃集氣）；玩家版要做「鑲須彌追上專武粗細」時再接（作者 2026-12-18 拍板方向）。

## 5c. 地獄火（`Style=HellfireJet`／`HellfireBall`，2026-12-28～29 尼德霍格專武）

作者：現有的焚獄炎杖效果 OK，但不想用特效包的圖，改成「GPT 畫基本火焰＋我們的 shader」重做，打到牆的火也要。取代 VfxTable 48（地獄火柱，2026-12-29 已移除）與 17（紅色地上火焰，已沒人用）。

| 部件 | 說明 |
|---|---|
| **火焰噴射**（尼德霍格之怒 113／114） | 地刺表第 **5** 列 `Style=HellfireJet`。火球冒出來後自己再往前衝 1.1 單位，球頭朝前、火舌往後拖，密密疊成一道。子彈每 `TrailStep`（配方 0.8）報一次位置，一點丟 `CountMin/Max` 2 顆、沿來路間隔 `Spread` 0.4 補滿 ⇒ **不用改配方**（配方 70 跟焚獄炎杖 69 共用）。長大 0.12 → 停 0.12 → 碎掉 0.34 秒；`Height` 2.6＝火球連火舌的長度 |
| **火球串**（焚獄炎杖 69） | 第 **6** 列 `Style=HellfireBall`。火球一顆接一顆從地面冒出來往上散，一點一顆。原本是落選的 A 案，2026-12-29 作者指定給焚獄炎杖 |
| 打中的火團（113／114、焚獄炎杖 69、魔狼爪 71） | 爆炸表第 **6** 列 `Style=Hellfire`，武器填 `HitBurstID`，打到怪與牆都播。只看 `Radius`（半個火高，1.12）、`MaxVisualRadius`、`FireballLife`（1.53 秒：燒 55%、散 45%）、`Dim` |
| 圖 | `Resources/VfxEffects/Hellfire/hellfire.png`：1024×512，一列 4 款火球、每格 256×512、球底離格底 16 px；RGB＝手繪原色、A＝濃度。GPT 一次額度（純黑底），`prep_tex.py` 切；隨機挑一款、隨機左右翻 |
| 程式 | `DipanVfx/Runtime/GroundSpike/HellfireFx.cs`：夢境版同時約三百顆 ⇒ **全部合成一個網格一次畫完**，上限 600 |
| shader | `Custom/DipanHellfire`：火舌流動與擺動、剛冒出來燒亮、越燒越暗紅、從外圍碎掉。premultiplied |

- **撞牆不穿過去**：火球會自己往前衝一段，打中東西時 `StopJetsAt` 把正往那裡衝的火球截在那個點。
- **照先後順序畫**（新的疊上面），不要照 Y 排：照 Y 排時往上斜的那幾道會露出一節一節的球底，像毛毛蟲。球底邊緣也用噪聲咬開。
- **白熱的球心要隨著變老退掉**，不然一顆疊一顆會連成一條白帶。
- **顏色直接用手繪原色**，不走「存熱度再上色」（PROBLEMS E53）。
- **大小**：火焰、火團、判定半徑都吃 `BulletScale`（須彌珠，同岩漿柱）；舊的 VfxTable 做法只吃集氣。
- **第一版做成火柱被退**（2026-12-28）：舊圖單張看是往上竄的柱子，但作者看到的是**一顆火球接一顆火球往前噴**；我畫成細腰的火柱，一根根分開站像柵欄。**通則：重做特效包的圖，要看整把武器連發起來的感覺，不要只看單張。**
- **預覽器**：地刺第 5、6 列、爆炸第 6 列。
- **驗證**：`tools/art/bloodline_Blazeborn/weapon/`：`hellfire_shader_check.py`（真 shader 轉 GLSL）→ `hellfire_scene.py`（場景、舊特效）→ `hellfire_preview.py`（HellfireFx 的擺位 1:1）→ `hellfire_record.py`（錄影）。

## 6. 已知限制

- 沒有在 Unity 實機看過（2026-11-17 寫完時沒有編譯器）——大小、時間全部是估的，要作者 Play 後調表。（2026-11-18 已用 Roslyn 編譯通過，見 DIPAN_VFX §7）
- 刺的水平置中用的是圖的外框中心，彎得很厲害的圖根部可能偏一點點。
- 榕樹妖自己的地刺攻擊（VfxTable 11、`VfxEffects/EarthSpik2`）**不是**這個系統，沒動。
