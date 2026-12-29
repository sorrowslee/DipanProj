# DipanVfx——自製 shader 特效套件（主遊戲＋地圖編輯器共用）

> 返回 [文件總覽](README.md)｜地刺細節見 [GROUND_SPIKE.md](GROUND_SPIKE.md)｜序列圖特效見 [VFX.md](VFX.md)｜素材庫預覽器見 [EFFECT_LIBRARY.md](EFFECT_LIBRARY.md)
>
> 2026-11-18 建立。作者覺得火焰環繞彈的火、火焰拋擲彈落地的火很難看，要求用「shader＋幾張圖」重做；
> 同時要求**以後 AI 做的 shader 特效（含之前的地刺）都整合進地圖編輯器的特效預覽器**，統一觀看與調整。

---

## 1. 這是什麼、為什麼是套件

`DipanVfx/`（repo 根目錄，跟 `BallisticsSystem/` 並排、同一個 git）是一個 Unity 本地套件 `com.sorrows.dipanvfx`，
**主遊戲與地圖編輯器的 `Packages/manifest.json` 都用 `file:../../DipanVfx` 參照它**。

特效的 shader 與演出程式只有這一份：

- 主遊戲用它播特效。
- 地圖編輯器的預覽器用**同一份程式**播給作者看。

所以預覽器看到的就是遊戲裡的樣子，不會有兩份程式各改各的。

**鐵則：套件裡的程式不能引用主遊戲的類別**（`PlayerController`、`VfxManager`、`MapDepthSort`、`WeaponData`…；它在自己的 asmdef 裡，引用了也編不過）。
套件裡只放「給位置、方向、大小就自己播完」的**純畫面**；什麼時候生、傷害怎麼算，留在主遊戲呼叫端。
這跟彈道系統「不算傷害」是同一種分法（[ARCHITECTURE.md](ARCHITECTURE.md)）。

兩個專案的差異收在 `VfxAssets` 的幾個接口：

| 接口 | 主遊戲 | 地圖編輯器 |
|---|---|---|
| `VfxAssets.SpriteLoader`（取圖） | 留空＝`Resources.Load<Sprite>` | `CustomVfxSource.LoadSprite`：直接讀 `DipanProj_Main/Assets/Resources/<路徑>.png`，pivot／PPU 讀同名 `.meta` |
| `VfxAssets.TextureLoader`（取一般貼圖，2026-11-19 靈獸身體用） | 留空＝`Resources.Load<Texture2D>` | `CustomVfxSource.LoadTexture`：讀同一個 png，Repeat＋mipmap |
| `VfxAssets.SortOrderForY`（立著的東西怎麼排） | `VfxManager.Awake` 填 `MapDepthSort.Order(y, 0)`＝跟角色一起 Y 排序 | 留空（舞台上沒有角色） |

設定表一律住主遊戲 `Assets/Data/`。主遊戲由 `VfxManager` 的 TextAsset 欄載入；編輯器直接讀寫那份檔案。

---

## 2. 檔案

| 位置 | 內容 |
|---|---|
| `DipanVfx/package.json`、`Runtime/DipanVfx.Runtime.asmdef` | 套件本體（rootNamespace `Dipan.Vfx`，autoReferenced） |
| `Runtime/VfxAssets.cs` | 接口（上表）、共用材質、程序貼圖（可平鋪噪聲、柔邊圓點）、`ParseColor` |
| `Runtime/Data/CsvTable.cs`、`CsvUtil.cs` | **從主遊戲搬來**（純 C#、namespace `Dipan.Data` 不變、.meta 一起搬 GUID 不變）——套件讀表要用；主遊戲照用不必改 |
| `Runtime/GroundSpike/` | 地刺（2026-11-17 做、11-18 搬進來，namespace 改 `Dipan.Vfx`）＋**岩漿柱 `LavaPillarBurst`**、**地獄火 `HellfireFx`**（地刺表／爆炸表 `Style=Hellfire`，尼德霍格之怒，GROUND_SPIKE §5c）（地刺表 `Style=Lava`，2026-12-18 旱魃專武），見 [GROUND_SPIKE.md](GROUND_SPIKE.md) §5b |
| `Runtime/Flame/FlameData.cs`、`FlameVisual.cs`、`FlameHost.cs` | 火焰（§3） |
| `Runtime/GroundFire/GroundFireData.cs`、`GroundFireBurst.cs` | 地上燃燒（§4） |
| `Runtime/Explosion/ExplosionData.cs`、`ExplosionBurst.cs` | 爆炸（§4b） |
| `Runtime/Teleport/TeleportFx.cs` | 傳送點外型（`TeleportFxData`／`TeleportFxDatabase`／`TeleportMarkerFx`，§4c） |
| `Runtime/Beam/BeamFxData.cs`、`BeamVisual.cs` | 光束外觀（雷射／連鎖閃電／掃射，§4d） |
| `Runtime/Spirit/SpiritFxData.cs`、`SpiritBeastMotion.cs`、`SpiritBeast.cs` | 靈獸（電龍等：游法＋外觀，§4e） |
| `Runtime/BloodSphere/BloodSphereData.cs`、`BloodSphereFx.cs` | 血統變身的血球（＋殘紅，§4f） |
| `Runtime/BloodLotus/BloodLotusData.cs`、`BloodLotusFx.cs` | 血蓮花（該隱專武「血花落」，§4g） |
| `Runtime/ThunderPalm/ThunderPalmData.cs`、`ThunderPalmSim.cs`、`ThunderPalmFx.cs`、`ThunderPalmShape.cs` | 雷電巨掌（化神期專武「雷神驚蟄」，§4h）：表／每一刻的計算／貼到 Renderer／手的骨頭與輪廓座標 |
| `Runtime/RainCloud/RainCloudData.cs`、`RainCloudFx.cs` | 雨雲（應龍專武「應龍淚」，§4i） |
| `Runtime/VfxEmbers.cs` | 火星粒子（一個元件管全部，上限 400 顆） |
| `Runtime/Resources/Shaders/` | `GroundSpike`、`DipanFlame`、`DipanScorch`、`DipanGlowDot`、`DipanFireball`、`DipanShockRing`、`DipanPortalPool`、`DipanLightBeam`、`DipanBeam`、`DipanArc`、`DipanBeamOrb`、`DipanSpiritBody`、`DipanAddSprite`、`DipanBloodSphere`、`DipanSilhouetteTint`、`DipanLavaPillar`／`DipanLavaPool`／`DipanLavaFlash`／`DipanLavaSpray`（＋共用 `DipanLavaCommon.cginc`）、`DipanBloodLotus`、`DipanPalmHand`／`DipanPalmGround`／`DipanPalmArc`／`DipanPalmGlow`（＋共用 `DipanPalmCommon.cginc`）、`DipanRainGround`／`DipanRainWater`／`DipanRainFall`／`DipanRainCloud`／`DipanRainSplash`（＋共用 `DipanRainCommon.cginc`）（放 Resources 底下 ⇒ 打包一定帶進去、`Shader.Find` 找得到） |
| 主遊戲 `Assets/Data/FlameTable.csv`、`GroundFireTable.csv`、`GroundSpikeTable.csv`、`ExplosionTable.csv`、`TeleportFxTable.csv`、`BeamFxTable.csv`、`SpiritFxTable.csv`、`BloodSphereTable.csv`、`BloodLotusTable.csv`、`ThunderPalmTable.csv`、`RainCloudTable.csv` | 設定表（MainScene 的 VfxManager 十一欄都已拖好） |
| 主遊戲 `Resources/VfxEffects/Explosion/fireball_1~6.png` | 爆炸火球雲（白色＋alpha＝密度，置中、Full Rect、不壓縮），火球與黑煙共用 |
| 主遊戲 `Resources/VfxEffects/Flame/flame_1~6.png` | 火焰形狀（白色＋alpha＝熱度，pivot＝根部 `(0.5, 0.075)`、Full Rect、不壓縮） |
| 主遊戲 `Resources/VfxEffects/GroundFire/scorch.png`、`scorch_glow.png` | 焦土本體（RGB＋alpha）／裂紋餘燼遮罩（只用 alpha），同尺寸 512 |
| 主遊戲 `Resources/VfxEffects/Spirit/ThunderDragon/head.png`、`claw.png`（Sprite、置中、Full Rect）、`body.png`（**Default 貼圖、Wrap U＝Repeat、有 mipmap**） | 電龍的頭、短爪、左右無縫的身體段；GPT 產、純黑底轉 alpha（rgb＝顏色、a＝亮度） |
| 主遊戲 `Resources/VfxEffects/Spirit/BlackDragon/head.png`、`head_glow.png`、`claw.png`、`body.png`（同上） | 黑龍；GPT 白底產、從白底反推 alpha；`head_glow`＝紅眼＋外緣紫光（加色） |
| 地圖編輯器 `Scripts/Preview/CustomVfxSource.cs`、`CustomVfxPreviewRig.cs`、`Scripts/UI/CustomVfxPanel.cs` | 預覽器「自製特效」分頁（§6） |

---

## 3. 火焰（FlameTable）

**一張靜態圖就能燒**——`Custom/DipanFlame` 做這些事：

1. 火焰圖只用 alpha 當「熱度」。
2. 兩層往上捲動的噪聲扭曲取樣位置，越往上扭越多 ⇒ 火舌一直流動，沒有序列圖一幀一幀跳的問題。
3. 同一組噪聲把熱度「侵蝕」掉一塊塊 ⇒ 火舌尖端會斷開、忽長忽短。
4. 熱度對應三段色帶（外緣→中段→核心）。**同一組圖換三個顏色就是綠火、藍火、血火**，不必重畫。
5. `_Lean` 讓火往一邊倒；`_Ignite` 從根部長出來；`_Fade` 從尖端往下熄。

混合用 premultiplied alpha。`Additive`（0～1）決定「核心發光、外焰遮蓋」的比例：

- 純加色（1）在亮地板上會被洗白，見 PROBLEMS **E11～E13**。
- 預設 0.55。

**`FlameVisual` 兩種用法**：

- `Attach(id, host)`：跟著子彈跑。
  - **火不跟子彈旋轉，永遠往上燒**（舊環繞彈的問題之一就是火被轉成火尖朝玩家）。
  - 改成依移動速度往反方向倒（`LeanPerSpeed`／`LeanMax`）、拉長（`StretchPerSpeed`／`StretchMax`）。
  - 移動時甩出小火（`TrailRate`）、冒火星（`EmberRate`）。
  - 排序＝宿主的 sortingOrder ＋ `SortingOffset`，前後關係跟原本子彈一樣。
  - 宿主被 Destroy 或停用就自己熄滅。
- `Spawn(data, pos, …, life)`：固定位置燒一段時間。地上燃燒的火舌、甩出的小火用這個。

**`FlameHost`**（掛在子彈上的小標記）：彈道系統的分裂子彈是拿母彈 `Instantiate` 出來的，標記會跟著被複製 ⇒ **分裂出來的子彈自己也會燒**，主遊戲不用管分裂發生在哪。

**武器表 `FlameStyleID`**（2026-11-18，在 `TrailSpikeID` 右邊；`WeaponModeSpec` 的 `BulletVisual` 組，凡是會飛子彈的模式都有效）：

- 有填 ⇒ 主遊戲所有生子彈的地方都呼叫 `WeaponCastService.AttachFlame`：一般／環繞／拋物線／重疊分裂／命中迸發／怪物與浮游走的 `FireNormal`，規則一致。
- 大小＝`FlameTable.Size` × 施放者體型 × 武器 `CastVisualScale`（集氣放大會跟著變大）。
- 通常要**把子彈圖留空**（`WeaponSpritePath`／`WeaponAniPath` 都空＝隱形子彈），不然火跟舊圖疊在一起。

| FlameTable 列 | 用在 | 重點設定 |
|---|---|---|
| 1 環繞火團 | 火焰環繞彈（武器 3） | Size 1.3、Anchor 0.45（火包著子彈）、甩小火 10／秒、火星 5／秒 |
| 2 墜火 | 焚天火雨（武器 61） | Size 1.5、亮度 1.5、捲動快 1.8、拉長最多 0.9（墜落像流星）、甩小火 14／秒 |
| 3 地上火舌 | GroundFireTable 1 的火舌 | Size 1、Anchor 0（根部貼地）、起燃 0.35 秒 |

欄位意思都寫在 CSV 表頭括號裡，留空＝預設。

---

## 4. 地上燃燒（GroundFireTable）

**GroundEffectTable 加欄 `FireStyleID`**：

- 填了就**不畫序列圖**，改由 `GroundFireBurst` 畫；傷害照舊由那個 GroundEffect 結算。
- 範圍＝GroundEffect 的 `Radius` × 縮放，時間＝`Duration`。
- 點火在 `GroundEffectInstance` 第一次 Update，才拿得到 `visualScale` 套上去之後的最終大小。
- GroundEffect 被提早砍掉（換圖等）時，`OnDestroy` 會叫火熄。

一團地上燃燒＝三層：

1. **焦土**（`Custom/DipanScorch`）。貼地，排在地面特效層（8）。
   - 起火時從中心往外燒開，邊緣不規則（`IgniteTime`）。
   - 裂紋餘燼一明一暗，明滅相位跟著噪聲走，不會整片同步閃。
   - 結束時餘燼由外往內冷卻（`FadeTime`），火滅後焦痕再留 `ScorchLinger` 秒才淡掉。
2. **火舌**（`FlameVisual`，FlameTable `FlameID` 那一列）。
   - 範圍內散 `CountMin～CountMax` 條（按範圍半徑放大），中心的大、外圈的小。
   - 每條燒 `TongueLife` 秒就換到別處重燃，所以整片火一直在變。
   - **立著、跟角色一起 Y 排序**：角色走進火裡，前後遮擋是對的。
3. **火星**（`VfxEmbers`）：範圍內往上飄。

`GroundFireBurst` 熄滅那段落在 `Duration` 最後 `FadeTime` 秒內，所以畫面跟傷害同時結束；焦痕多留一下，看得出「火剛滅」。

目前 GroundEffect 8（焚地）、9（焚地・大）都填 `FireStyleID` 1。（ExplosionTable 2～4＝慾望地獄的粉紅／深紅／紫羅蘭煙塵爆炸，2026-12-10：共用火球雲圖、改色帶與煙色，煙放大 `SmokeSize` 1.5、`MaxVisualRadius` 3.2。）所以這些武器全部換成新火：

- 火焰拋擲彈（配方 12）
- 火焰直線彈（配方 10）
- 8 分裂追蹤彈（配方 11）
- 落星羅盤（配方 82）
- 焚天火雨（配方 61）

---

## 4b. 爆炸（ExplosionTable，2026-11-18）

> 2026-12-28 起表多一欄 `Style`（第 41 欄）：空＝下面的爆炸；`Hellfire`＝在打中的點燒一團手繪火（第 6 列，尼德霍格之怒），見 [GROUND_SPIKE.md](GROUND_SPIKE.md) §5c。

作者嫌火焰拋擲彈落地的爆炸（VfxTable 1，8 張卡通像素花朵爆炸、最後一幀還跳回第 3 幀）很糟。改成一次爆炸＝五層（`ExplosionBurst`）：

1. **白光**：加色光點瞬間亮一下就收（`FlashSize`／`FlashTime`）。
2. **火球**（`Custom/DipanFireball`）：3～5 團錯開炸開，從 35% 大小 easeOut 膨脹。
   - 依 `_Age` 冷卻：白熱 → 橘 → 暗紅。
   - **外緣比中心先冷成黑煙色**，同時加色比例跟著降，變成會遮住地板的煙。
   - 噪聲由外往內溶掉，邊燒邊往上飄。
3. **黑煙**：火球之後冒出，同一張圖、同一個 shader 的黑煙模式（`_Smoke=1`），慢慢升起散掉。
4. **衝擊波圈**（`Custom/DipanShockRing`，純程序）：貼地（地面特效層 8），從中心擴到**範圍半徑**。
   - 2026-12-10 加兩欄（作者嫌慾望地獄的圈「太圓」）：`RingSquash`＝上下壓扁（程式改 `localScale.y`；斜俯視角填 0.5～0.65 才像貼地，只壓畫面、傷害照舊是圓），`RingBreakup`＝破碎程度 0～1（只看角度的噪聲決定斷口、粗細、內外抖動，淡出時斷口變大）。都留空＝舊樣子，火焰爆炸 1 不受影響。慾望地獄 2～4 填 0.55／0.7（亮度 1.1、寬 0.07）。shader 公式先用 numpy 照抄調過：噪聲**只能跟角度有關**，帶到半徑會在斷口長出放射狀細紋。
5. **火星**：往外噴（`VfxEmbers`）。

**武器表新欄 `HitBurstID`**（在 `HitEffectID` 右邊，`WeaponModeSpec` 設 universal）：命中／落地時炸一次。

- 拋物線落地傳**真正的傷害半徑**（`AreaRadius × BulletScale`，跟 `TryApplyParabolicBlast` 同一個算式），須彌珠放大也會跟著變大。
- 其他模式用表的 `Radius` × 集氣放大。
- 三階血統擊中特效凌駕武器的規則照舊：打到怪且血統有擊中特效時不炸。
- 每次命中都炸，雷射這類每跳都算命中的模式慎用。

火焰拋擲彈（武器 4）填 1，原本的 `HitEffectID` 1 清空（VfxTable 1 全專案只有它用）。

**只開煙層＝塵土**（2026-12-16 太歲彈）：ExplosionTable 5「太歲彈滾動塵土」＝火球 0 團、`FlashSize`／`RingWidth`／`SparkCount` 0、煙 2 團塵土棕 `#7B6A55A0`、低飄（`SmokeRise` 0.18）。由武器表 `TrailBurstID`＋配方 `TrailStep` 沿路噴。塵土要跟角色一起依 Y 排前後，所以 `VfxManager.SpawnExplosion` 加了一個帶 `sortingOrder` 的多載（煙本身再 −10，畫在球後面）；預設的 22000 會蓋在所有人頭上。可以在預覽器「自製特效」分頁直接調這一列。

⚠ **這把的傷害半徑其實是 5**（AreaRadius 2.5 × BulletScale 2）：舊爆炸圖只畫到半徑 2.5，看起來比實際打到的小一半。數值沒動。

- 新爆炸的衝擊波圈畫在 5。
- 火球／黑煙／白光限制在 `MaxVisualRadius`（2.5）以內，大範圍爆炸也不會整個畫面被火蓋住。

圖：ChatGPT 燃燈劫專案同一個對話，**黑底** 6 種翻滾火球雲。切圖時用連通區塊分開（GPT 的寬火球會跨到隔壁格）。

外觀調校（numpy 模擬）：

- 溶解改成前慢後快：`cut = age^1.6 × 1.1`。原本線性的話，age 0.45 就只剩一小團。
- 冷卻成煙的時間提早、外緣更早：`smoothstep(0.2, 0.7, age + (1-dens)×0.45)`。

---

## 4c. 傳送點外型（TeleportFxTable，2026-11-18）

作者覺得傳送點（VfxTable 6，48 幀灰藍色扁平橢圓光盤）不好看，要求外型差不多、但做漂亮一點。這次**全程序、不用圖**：

- **光池**（`Custom/DipanPortalPool`）：畫在全白方塊上，程式壓成橢圓（`Squash`）。
  - 深色池身：像一灘深水，會蓋住地板（`Opacity`）。
  - 發光細邊：亮度沿著邊流動。
  - 漣漪一圈圈往外擴。
  - 緩慢旋轉的漩渦絲。
  - 中心光、外圈柔光暈。
- **中央光柱**（`Custom/DipanLightBeam`）：細核心＋柔光，亮紋往上捲，越高越淡，底邊在池中心。
- **光點**：從池面慢慢升起（`VfxEmbers`）。
- 出現時淡入（`FadeTime`）。**togglePortal 隱藏後再打開也會淡入**（元件 `OnEnable` 重新淡入）。

**接線**：

- `MapLoader.teleportFxStyleId`（預設 1）：TeleportFxTable 有這列就用 `TeleportMarkerFx.Create`，否則退回舊的 `teleportVfxId` 序列圖。
- 回傳的 GameObject 照舊登記進 `TeleportMarkerById`（togglePortal 用 SetActive），照舊掛冷藍 `LightSource`。
- 排序同舊傳送點：地面層 5；光柱 +1、光點 +2。
- 大小對齊舊圖：光池寬 1.75、高寬比 0.38。

**地圖編輯器的「傳送點對位」也改用同一個元件**：`TeleportMarkerPreview` 直接掛 `TeleportMarkerFx`，排在 22000 蓋過地圖物件；勾掉「使用傳送點外型」的照樣畫成 25% 透明。所見即遊戲。

表格沒有新傳送點這列時，編輯器跟遊戲一樣退回序列圖。

外觀先用 numpy 照公式模擬調過：原本中心白一大片、漣漪太搶。改成：

- 中心光縮小。
- 漣漪與漩渦絲改用邊緣色、強度降低。
- 漩渦扭曲加大到 7，看得出旋臂。
- 光池在方塊裡縮到 0.82，留空間給外圈光暈，免得被方塊邊切掉。

---

## 4d. 光束外觀（BeamFxTable，2026-11-18）

作者覺得雷射從做出來就很粗糙：接口（反彈轉角）是一段段四邊形硬疊、光暈是兩張大圖、像素雷射拉起來很廉價；希望有**鏡光／雷射／電光**三種感覺，而且要有「**一直有動力往前推送**、像龜派氣功」的感覺，最好**有雷光繞著氣功柱**。

這次把雷射、連鎖閃電、掃射的外觀**全部**搬進套件，**全程序、不用圖**。舊的 `BeamStyle`／`BeamColor`／`BeamStyleLibrary`、`Custom/AdditiveBeam`、像素雷射（`PixelBeamSet`、`PixelLaserBeamVisual`、`PixelLaserA_Blue` 素材）、`Resources/Laser/` 光暈圖、`LaserBeam` 的渲染與 `BallisticsEngine.SpawnChainVisual` 都拆掉了。`LaserBeam` 現在只算路徑與命中。

### 組成（`BeamVisual`，一個元件畫一條光束）

- **光柱**（`Custom/DipanBeam`）：沿路徑鋪**一條連續帶子**。
  - 緩彎（追蹤彎曲）用斜接，整條沒有接縫。
  - 轉角超過 120°（幾乎折返的反彈）才斷成兩段，各自圓頭收尾、疊在反彈點上——那裡本來就畫反彈光點。一般反彈（120° 以內）也是斜接、整條連續。（原本 70°，寬的鏡光一反彈就斷、兩個圓頭疊出一團白，同日改。）
  - 頭尾是**圓頭**（uv1 的 cap 跟橫向合成半徑），不再平切。
  - 截面：白熱核心＋光柱本體（`Solid` 調實心程度）＋外暈。
  - **往前推的感覺**：流紋（拉長的噪聲）以 `FlowSpeed` 往前流；能量脈衝一團一團以 `PulseSpeed` 往前推，經過處光柱鼓起變亮（`PulseSpacing`／`PulseAmt`）；外鞘噪聲翻騰（`EdgeNoise`）。
  - 鏡光專用：邊緣七彩色散（`Chroma`）、沿光束滑過的強光亮紋（`Shimmer`）。
  - 要整條完全均勻：`StreakAmt`、`EdgeNoise`、`Shimmer`、`Flicker` 都填 0（外暈的噪聲明暗也跟著 `EdgeNoise` 走，≥0.25 時同原本）。
  - `GrowSpeed`：剛發射時光束往前伸長（判定一開始就是全長，只有畫面晚零點幾秒追上）。
- **電弧**（`Custom/DipanArc`），兩種走法：
  - `Helix`（氣功砲的雷光環繞）：一小段一小段電弧（`ArcLength`）繞著光柱轉（`ArcTwist`）、往前竄（`ArcTravel`）、活 `ArcLife` 秒換一段；每段繞的半徑隨機 0.75～1.25 倍，才不會變成規律的彈簧。繞到前面畫在光柱上面、繞到後面畫在光柱底下並變暗（兩個 mesh，排序 ±1）。
  - `Path`（電光／連鎖閃電）：`ArcCount` 條鋸齒從頭連到尾，每秒重抽 `ArcRate` 次；每個節點（連鎖的目標、反彈點）上釘死，中間亂竄；`ArcBranch` 機率長出短分岔。主線最亮，其他條較暗較寬。
- **光球**（`Custom/DipanBeamOrb`）：白熱核心＋光暈＋旋轉放射光芒（`OrbRays`），呼吸（`OrbPulse`）。砲口（`MuzzleSize`）、命中端（`ImpactSize`）、轉角超過 25° 的反彈點（`JointSize`，鏡光再加十字星芒 `OrbStar`）。
- **火花**：命中端往回濺（`VfxEmbers`，`SparkRate`）。

寬度單位：**可見寬＝呼叫端給的寬度（武器 `BeamWidth`，也就是命中寬度）×`WidthMul`**；表裡寫「×半寬」的欄位都乘可見寬的一半。

### 目前五列

| ID | 名稱 | 武器 | 調法重點 |
|---|---|---|---|
| 1 | 鏡光 | 29 鏡界折光 | 「拿一面大鏡子反射出去」的寬光帶：WidthMul 3.2、平頂（Solid 0.9、CoreWidth 0.55、GlowWidth 1.25）、淡（BodyIntensity 0.3）、冷白、淡色散 0.25、**完全不波動**（StreakAmt／Shimmer／EdgeNoise／Flicker 全 0——作者：一塊一塊的波動在別的武器需要、在鏡光怪怪的）、反彈點小十字星芒（JointSize 1.15）、不畫放射光芒。初版金白粗光柱作者覺得不像鏡光，同日改；暖白版＝ColorMid #FFF5E6、ColorEdge #FFD9A8 |
| 2 | 雷射 | 預設（武器沒填 BeamFxID） | 青藍、脈衝間距 1.4 |
| 3 | 電光 | 9 連鎖閃電、66 雷雨天罰 | 光柱只剩淡光暈（BodyIntensity 0.35、Solid 0）、Path 電弧 3 條、分岔 0.18 |
| 4 | 氣功砲 | 5 雷射追蹤光束 | 粗白核、脈衝鼓起 0.25、EdgeNoise 0.45、GrowSpeed 40、Helix 電弧 5 條、命中光球 3 倍寬 |
| 5 | 紅色雷射 | 78 路西法之怒 | 紅、快脈衝、不畫砲口（掃射源點有自己的光球） |

### 接線

- 武器表 `BeamFxID`（留空＝2）＋`BeamWidth`。工坊有下拉。
- **雷射**（`PlayerController.SpawnLaserBeams`）：每道 `LaserBeam` 配一條 `BeamVisual.Create(BeamFxID, 寬)`＋`Track(beam.Points)`。`BeamVisual` 在 LateUpdate 讀路徑 ⇒ 一定是這一幀算好的折線。放開時 `Stop()`，照 `FadeTime` 淡出後自毀。火焰噴射器模式（`TrailEffectID>0`）不建。
- **連鎖閃電**（`RunChain`、打空時）：`BeamVisual.Flash(BeamFxID, 玩家→目標們, 寬, 0.16 秒)`。不再先把折線打成鋸齒（`BuildJaggedPath` 刪了），鋸齒交給電弧。雷雨天罰 66 的落點連鎖走同一條（外觀取 66 自己的 BeamFxID 3）。
- **掃射**（`SweepStrike`）：每道 `BeamVisual.Create`、`ShowMuzzle=false`，每幀 `SetPath(源點→落點, BeamFadeSeconds)`；停餵就自己淡出。光球顏色取該列 `ColorMid`。
- 物件**不放池**，用完自己 Destroy；呼叫端用 Unity 的 `== null` 判斷就好。排序沿用舊雷射：Default 層 22000（電弧後面 −1、前面 +1、光球 +2、火花 +3）。
- `VfxManager.BeamFxCSV`（MainScene 已拖）、`PlayModeStaticReset` 加 `BeamFxDatabase.ResetForPlayMode()`。

### 調參

外觀先用 numpy 照三支 shader 與 `BeamVisual` 的網格／電弧邏輯模擬調過（腳本在 `TempImage/dipanvfx_work/beam_sim/`：`python3 sim_beams.py [mirror laser electric kame red]` → `beams.png`，參數在 `presets.json`，欄名同 BeamFxTable）：

- 鏡光：初版整條白掉 ⇒ 0.85／0.45；作者看了仍覺得太粗太金、鏡光該微弱偏白 ⇒ 改冷白細光；再回饋太細、太快、太亮 ⇒ 寬 ×3、亮紋放慢、亮度 0.3；實機看仍細（截面只有細芯亮、外暈太淡）⇒ 改成平頂寬光帶（見上表），反彈斷開角 70°→120°。
- 氣功砲電弧原本像規律彈簧或三角波 ⇒ 每段半徑隨機、鋸齒 0.28、段長 1.7。

## 4e. 靈獸（SpiritFxTable，2026-11-19）

作者想要一種新攻擊：「按一下釋放出來，在畫面中游弋，怪物碰到會受傷；有追蹤就去追怪」，要漂亮。第一隻是**東方電龍**，之後火虎、冰鳳都用同一套（新模式 `Mode=Spirit`，配方與傷害見 [RECIPE_DESCRIBE.md](RECIPE_DESCRIBE.md)〈Spirit 靈獸〉）。

### 外觀怎麼來的（2026-11-19 概念迭代）

- 第一版身體是光束光柱（`DipanBeam` 截面）＋程序背鰭 ⇒ 作者：「龍頭很漂亮，但像龍頭泥鰍」。
- 第二版改用 **GPT 畫一段左右無縫的龍身**（鱗片＋上緣背鬃＋下緣腹甲）沿身體平鋪，加 **GPT 龍爪**、身體加粗 ⇒ 作者：好看多了，但爪太長。
- 第三版只取爪圖的小腿＋爪（裁掉上臂、接身體那端淡入）、縮到頸寬 0.62 倍 ⇒ 定稿。
- 三張 GPT 圖都在 ChatGPT「燃燈劫」專案同一個對話裡產（龍頭、龍身、龍爪各一次額度、零被擋），prompt 開頭「Same exact style as the dragon head you just made」保持畫風一致；純黑底，程式把亮度轉成 alpha。原圖與模擬腳本在 `TempImage/dipanvfx_work/dragon/`（`dragon_sim.py`）。

### 組成（`SpiritBeast`，一個元件一隻）

- **游法**（`SpiritBeastMotion`，純計算）：等速往前；前進方向用三個不同頻率的正弦疊出平滑亂轉（`Wander`）；越出畫面內框（`EdgeMargin`）就轉回中間——不碰牆、不出畫面。有目標時以追蹤轉速轉向目標、亂轉減到三成。身體＝頭走過的軌跡往回取 `BodyLength`（剛放出來從出生點長出來）＋往尾巴傳的左右擺動（`WaveAmp`／`WaveLength`／`WaveSpeed`）。遊戲端的傷害判定讀同一份 `BodyPoints`／`HalfWidths`。
- **身體**（`Custom/DipanSpiritBody`）：沿中心線鋪帶子，uv.x＝身長 ÷ 一節貼圖長（頸寬 × 貼圖寬高比 × `TileScale`）⇒ 貼圖一節一節無縫接下去、跟著身體走；uv.y 的 +1 一律是背，**往左游時整條翻過來**（背鬃永遠在上方）。頸寬 `BodyWidth`，從 `TaperStart` 收細到 `TailWidth`，從 `TailFade` 淡出；底下一層柔光（`GlowAmount`）。
- **頭**（`Custom/DipanAddSprite`）：側面頭圖，`HeadAnchor` 對準脖子；往左游上下翻（左右翻轉有遲滯，接近垂直時不會一直翻）；傾斜限制在 ±`HeadMaxTilt`（側面頭轉到垂直很難看，身體照實際方向彎）。
- **爪**：`ClawAt` 每處一對——近側畫在身上、遠側畫在身體底下且暗（`ClawFarDim`），跟著划（`ClawSwing`）。
- **電弧**（`Custom/DipanArc`）：一段段繞著身體竄（前半在身上、後半在身下且暗）＋尾端散開幾條；同色共用一個材質。
- 排序：身體 `SortingOrder`（預設 21900，地上物與角色之上、光束之下），遠爪 −1、背面電弧 −2、近爪 +2、正面電弧 +3、頭 +4。
- 物件不放池；時間到（或 `Stop()`）照 `FadeOut` 淡出自毀。

### 接線

- 武器表 `SpiritFxID`（工坊有下拉）；主遊戲 `SpiritStrike`（施放、挑目標、整條身體的傷害判定）掛在 `SpiritBeast` 同一個物件上。
- `VfxManager.SpiritFxCSV`（MainScene 已拖）、`PlayModeStaticReset` 加 `SpiritFxDatabase.ResetForPlayMode()`。
- 地圖編輯器：預覽器「靈獸」分頁（§6）；`VfxAssets.TextureLoader` 接到 `CustomVfxSource.LoadTexture`。
- 測試武器：道具／武器／配方 901「測試・電龍」（亂游）、902「測試・追蹤電龍」（HomingLv 3）。

### 黑龍：遮擋模式、發光層、黑氣（2026-11-19 同日）

作者要「一隻黑龍，身上黑氣奔騰，眼珠子是紅色的」。黑色在加色下看不見，所以外觀表加了幾個功能（電龍那列都留空＝跟原本一樣）：

- **`Blend=Alpha`（遮擋）**：身體、頭、爪會**蓋住地板**（`Custom/DipanSpiritBody`／`Custom/DipanAddSprite` 的 `_Opaque`＝1；預乘混合，輸出 alpha）。`BodyIntensity` 在遮擋模式是「鱗片調亮」（黑龍 1.8，不然只看得到一團黑）。柔光 `GlowColor`／`GlowAmount` 改成**貼著外緣的一圈輪廓光**（黑龍＝紫，暗地板上才看得出輪廓）。
- **`HeadGlow`（頭部發光層）**：跟頭圖同尺寸同裁切的一張加色圖，疊在頭上、會脈動（`HeadGlowIntensity`／`HeadGlowPulse`／`HeadGlowPulseSpeed`）。黑龍的是**紅眼＋頭外緣紫光**：紅眼從 GPT 原圖抽「紅色明顯多於綠藍」的像素再暈開；紫光＝頭的實心輪廓模糊後扣掉本體。
- **`SmokeAmount`（流動黑氣）**：身體 shader 在外緣用兩層噪聲畫往尾巴流的黑氣（`SmokeColor`、`SmokeSpeed`；範圍到 `GlowWidth`），畫在身體底下。
- **`PuffRate`（身後黑煙團）**：沿身體 3～9.5 成處每秒冒幾團煙（程序煙團貼圖 `VfxAssets.SmokeSprite`，遮擋混合），**留在原地**慢慢長大、上飄、旋轉、淡掉（`PuffSize`／`PuffGrow`／`PuffLife`／`PuffAlpha`／`PuffRise`）；排在身體底下。
- **圖怎麼產**：同一個 ChatGPT 對話，prompt 寫「same exact pose, framing and composition as the lightning dragon head you made first」（構圖一致 ⇒ `HeadAnchor` 幾乎不用動，黑龍 `0.58|0.53`）；**白底**、「NO pure white anywhere（牙、角、高光最多淺灰）」。去背＝**從白底反推**：alpha＝1−min(rgb)、顏色＝(原色−(1−alpha))/alpha。煙霧邊緣自然半透明、沒有白邊。三張各一次額度、零被擋。
- 黑龍那列：`ClawWidth 0.75`、`ClawAnchor 0.16|0.2`（這張爪本來就短，不用裁）、`ArcCount 0`／`TailArcs 0`（沒有電弧，尾巴靠淡出＋煙團）、`SmokeAmount 0.65`、`PuffRate 60`、`PuffAlpha 0.7`（作者看概念圖後要黑氣再濃一點）。
- 模擬腳本：`TempImage/dipanvfx_work/blackdragon/black_sim.py`（讀 `../dragon/dragon_sim.py` 的游動軌跡）。

### 做下一隻（火虎、冰鳳…）

1. ChatGPT 同一個流程產三張：**正側面朝右的頭**（脖子在左緣淡出）、**左右無縫的身體段**（橫貫整張、上緣背、下緣腹、左＝頭那側）、**一隻腿**（接身體那端在左上）。發光生物（電、火、冰）用純黑底＋`Blend` 留空；實體／暗色生物用白底＋`Blend=Alpha`（見上一節黑龍）。
2. 去背：黑底＝亮度轉 alpha（rgb＝顏色、a＝max(rgb)，線性空間算）；白底＝從白底反推（見黑龍）；身體段做左右交叉淡化確保無縫（預乘空間）；腿太長就只留小腿＋爪。要發光的部位（眼睛等）另抽一張 `HeadGlow`。
3. 放 `Resources/VfxEffects/Spirit/<名稱>/`，`.meta`：頭爪＝Sprite（置中、Full Rect），身體＝**Default、Wrap U＝Repeat、mipmap 開**。
4. SpiritFxTable 加一列、在預覽器調 `HeadAnchor`／`HeadWidth`／`BodyWidth`／`ClawAt`，武器表 `SpiritFxID` 指過去。

> **鳥類別再試這套（2026-11-19 火鳥，已移除）**：試過俯視版（M 字拍翅＋翎眼尾翎）與側面版（兇鷹頭身＋伸直雙翼＋火焰爪、飛出畫面再換位置飛入），GPT 圖本身好看，但「一張靜態圖貼在程式彎的網格上」對龍身合適、對鳥不行——鳥要靠翅膀姿態變化與逐格動畫才生動，網格變形只能做到「會動」；俯視跟龍的側面也不搭，尾翎跟著軌跡走會在轉彎時跟身體分家。作者實測後判定不能用，程式與資料全數移除（回到電龍／黑龍 commit 的狀態）。真要做鳥，要美術畫逐格或 Spine 拍翅動畫。概念圖、GPT 原圖與模擬留在 `TempImage/dipanvfx_work/phoenix/`、`TempImage/phoenix/`（不進 git）。

---

### 龍捲風（`Kind=Tornado`，2026-12-14 夜鴉風暴）

作者要三足金烏的專武「夜鴉風暴」：**用盤旋的烏鴉做成龍捲風在場地上迴旋**（之前沒有龍捲風類武器）。作者拍板：平常**亂游**、裝了追蹤珠才去追怪；**只造成傷害、不吸怪**；專武一次放 **3 個**；烏鴉用**程式畫的黑色剪影**（不花 GPT 額度）。

- **不是新模式**：龍捲風就是另一種外觀的靈獸。SpiritFxTable 加 `Kind` 欄（空＝`Dragon` 長條生物；`Tornado`＝龍捲風）＋一組 `Tornado*`／`HitRadius`／`Dust*`／`Crow*`／`FeatherRate` 欄（Dragon 不讀；頭、身體、爪、電弧欄 Tornado 不讀）。游法（`Wander`／`EdgeMargin`）、淡入淡出、`SortingOrder`、`Dim` 兩種共用。
- **共用介面**：`ISpiritBody`（DipanVfx）＝遊戲端 `SpiritStrike` 與預覽器唯一認的東西；`SpiritBodies.Spawn` 看 `Kind` 生 `SpiritBeast` 或 `SpiritTornado`。武器表、`WeaponModeSpec`、`PlayerController` 都沒動（`SpiritFxID` 照填）。
- **游法**：直接用 `SpiritBeastMotion` 的「頭」當龍捲風貼地的中心點（亂游、碰畫面邊轉回、有目標就轉向）；畫面上緣多扣一個漏斗高的 0.8 倍，免得頂端出畫面。傷害判定＝貼地中心一點、半徑 `HitRadius`（×BulletScale）。
- **照地圖通行（2026-12-14 作者要求）**：龍捲風貼地走，**牆 `'1'` 過不去、水/坑 `'2'` 與家具捲得過去**（＝飛行怪的 `MapNavGrid.IsFlyableWorld`）。`SpiritBeastMotion` 新增可選的 `Passable`（世界座標→能不能進；`null`＝不限制）＋`Clearance`（中心外圍再查四點的半徑），遊戲端 `SpiritStrike` 只對 `SpiritTornado` 設（淨空＝`TornadoBaseRadius`×大小）；**電龍等長條靈獸維持穿牆亂游**、預覽器沒地圖也不設。做法：前方 `max(0.5, 速度×0.35)`＋淨空處被擋 ⇒ 以 15° 為一格往兩側找空方向、固定往同一邊轉 0.6 秒（免得左右抖）；真的要撞進去 ⇒ 只動 x 或只動 y 沿牆滑，都不行就原地轉 90°。出生時若中心點旁淨空不足（玩家貼牆放），只擋中心點讓它走得出來。Python 模擬（L 型牆＋水塘，40 隻各 20 秒）0 幀進牆、水塘照捲。
- **⚠ 修正（2026-12-14 晚）：畫面上半部打不到**——作者實測：怪站在畫面最上緣，龍捲風（含追蹤）怎樣都打不到。原因：傷害只在貼地中心一點，而游動範圍上緣先扣掉 0.8 個漏斗高（≈2.6）再加 `EdgeMargin` 2.2 的轉回緩衝 ⇒ 貼地中心到不了畫面上面將近一半；追蹤又被「邊緣往中間推」抵消。改：上緣只扣 0.25 個漏斗高（漏斗頂可以超出畫面）、表 3 `EdgeMargin` 0.8、`SpiritBeastMotion.TargetIgnoresEdge`（只有龍捲風設 true：有目標時不做邊緣轉回；目標本來就只挑畫面內的怪）。電龍等長條靈獸行為不變。
- **⚠ 修正（2026-12-14）**：`SpiritStrike.HitAlongBody` 原本 `BodyPoints < 2` 就跳過——龍捲風只有 1 點 ⇒ **完全不扣血**（作者實測發現）。改成 `< 1`。
- **畫面**（`SpiritTornado`＋`Custom/DipanTornado`）：
  - 底部揚塵（`_Mode`=1）：單位圓網格壓成扁橢圓，極座標噪聲繞著轉。
  - 漏斗（`_Mode`=0）：由下往上 28 段橫條，半徑 `TornadoBaseRadius`→`TornadoTopRadius`（`TornadoCurve` 控制張開）、上段左右搖擺（`TornadoSway`）＋跟著移動方向往後倒。橫向當圓柱正面投影（x＝sin φ），**斜向螺旋風帶**＋兩層噪聲沿 φ 捲（`TornadoSpin`）、往上捲（`TornadoRise`），兩側邊緣偏亮（`TornadoColor2`）當輪廓。同一個網格畫兩次：背面（暗、反向捲）在後、正面（較透）在前。
  - 烏鴉：程序剪影 4 格拍翅（近黑＋淡紫邊＋金色小眼；`SpiritTornado.CrowFrames`），沿漏斗螺旋盤升（`CrowClimb`）、越下面轉越快（`CrowSpin`），到頂淡出、底部再冒出；繞到後面（畫面上方）變小變淡、排在正面漏斗之後；永遠面向飛行方向、跟著上升斜一點。
  - 黑羽：從烏鴉身上沿切線往外甩、邊轉邊落、淡掉（`FeatherRate`）。
  - 排序（O＝`SortingOrder`）：揚塵 O−3、背面漏斗 O−2、後面烏鴉 O−1、正面漏斗 O、前面烏鴉 O+1、黑羽 O+2。
- **外觀怎麼定的**：Unity 外跑不了 shader，用 numpy 照抄 frag 與烏鴉幾何模擬（`TempImage/dipanvfx_work/tornado/tornado_sim.py`）。第一版只有噪聲風帶 ⇒ 像一根暗色柱子、看不出在轉；加了斜向螺旋帶（`band`）才像龍捲風；烏鴉 16 隻 0.42 寬偏小 ⇒ 預設改 20 隻、0.5 寬。
- 表列：SpiritFxTable 3「夜鴉風暴」（`Kind=Tornado`、`Wander` 1.3、其餘預設）。⏳ **已編譯（DipanVfx／主遊戲／地圖編輯器 0 錯誤）、未實機**：大小、顏色、烏鴉數都是估的，請在預覽器「靈獸」分頁選第 3 列直接調。

## 4f. 血球（BloodSphereTable，2026-12-11）

喝血統藥劑的變身演出用（取代原本的天雷＋煙塵＋電弧；演出流程見 [BLOODLINE.md](BLOODLINE.md) §5）：
從趴著的身體中心冒出一顆血球 → 長大包住全身 → 洶湧翻騰 → 平復 → 急縮回身體中心消失，縮回時露出的已經是新外型，身上帶一層殘紅慢慢淡掉。
**換外型就在血球完全蓋住的時候**（`SwapTime`）。
**轉成第 3 階時用第 2 列「神化（金）」**：開始洶湧時 0.9 秒內由紅轉金、加上金屬高光，象徵朝神明的身分轉換。

### 怎麼做出來的

1. 作者描述動態 → AI 先做**瀏覽器 WebGL 原型**（artifact「血統變換・血球原型」：趴姿角色換外型、時間軸、八支滑桿）給作者看。
   作者定案：洶湧 0.7、濕潤高光 0，其餘照原型。**表的預設值＝這一組**，所以第 1 列除了紋理全部留空。
2. GPT（ChatGPT「燃燈劫」專案）產一張可平鋪的深紅流體紋理（prompt 寫成「深緋紅黏稠液體／酒＋漆」、不提血，沒被擋；
   2×2 拼接邊界差只有 2.7/255，不用修），縮成 512 放 `Resources/VfxEffects/BloodSphere/blood_flow.png`（一般貼圖、Repeat、有 mipmap）。
3. 原型的 GLSL 照公式移植成 `Custom/DipanBloodSphere`，座標改成以血球半徑為單位，再疊紋理（`TexMix`）。
   紋理**只取明暗**（亮度 ÷ 平均亮度 0.12 當調變），顏色一律由色帶決定——直接混紋理的紅色，神化的金球會殘留紅紋。
4. 同日加「神化」：作者要 2 階→3 階時洶湧轉金；原型加「一般／2 階→3 階」切換、金色高光與亮度滑桿，作者看過定案（轉金 0.9 秒、高光 0.6、亮度 1）。

### 組成

| 層 | 做法 |
|---|---|
| 輪廓 | 橢圓 SDF（`Aspect`，趴姿是寬的）＋依角度的噪聲起伏（洶湧時加大）＋血滴 smooth-min 融合（甩出去拉絲、再融回本體） |
| 立體 | SDF 當高度場（球面），有限差分求法線 → 漫射、Fresnel 暗邊、背光透紅、（`Specular`>0 才有）濕潤高光 |
| 表面 | domain warp 流動花紋＋漩渦（洶湧時更快更扭）× GPT 紋理、暗色紋絡、心臟般的中心紅光、（洶湧時）破掉的小泡 |
| 外圈 | 加色紅光（`Glow`、`ColorGlow`）；縮回最後紅光一閃（`FlashAmt`） |
| 心跳 | 「咚、咚」兩段脈衝，整顆球鼓脹；洶湧時心跳變快 |
| 神化（轉金） | `_Gold` 0→1：色帶四色換成金色四色（`GoldDeep`／`GoldMid`／`GoldHi`／`GoldGlow`），中心光、背光、暗邊、縮回閃光、高光顏色在 shader 裡跟著換；高光＝`Specular`＋`_Gold`×`GoldSpecular`（熔金沒有反光會像黃色顏料）。`GoldTime`＝洶湧開始後幾秒轉完，0＝不轉金 |
| 殘紅（預設關） | `Custom/DipanSilhouetteTint`：照抄目標角色每一幀的 sprite 疊一層**乘色**（`TintColor`／`TintStrength`／`TintFade`），不動角色自己的材質。第一版平塗、預設開，作者看是一層角色形狀的薄膜，改乘色並關掉 |

時間軸（秒，0＝冒出）：`GrowTime` 1.4（前 35% 是一顆 0.22 倍大的小血珠，之後 ease-out-back 長大）→ `SurgeRise` 0.9 → `SurgeHold` 1.7（高峰，呼叫端震畫面 `ShakeAmp`×洶湧強度）→ `SettleTime` 0.7 → `ShrinkTime` 0.3 →（殘紅有開才有）`TintFade` 0.6。
`SwapTime` 2.0，讀表時會被夾在「長完（`GrowTime`）」到「開始縮回前 0.05 秒」之間，填錯會警告。
（同日實機回饋改過：冒出 0.9→1.4 並加小血珠段、`GrowOpacity` 0.5→0.85、高峰 0.7→1.7、`SwapTime` 1.6→2.0、殘紅預設關。）

大小：`Spawn` 給的是「要包住的矩形」；R0＝`Size × 1.08 × √((寬/2 ÷ Aspect)² ＋ (高/2)²)`（橢圓包住矩形四個角）。
`EnsureCovers(中心, 寬, 高)` 可以事後再要求多包一塊（只放大不縮小、平滑撐大）。變身演出傳的是新舊兩個趴姿的聯集，見 BLOODLINE §5〈尺寸與定位〉。

### 接線

- 程式：`DipanVfx/Runtime/BloodSphere/BloodSphereData.cs`（表）、`BloodSphereFx.cs`（一顆血球，播完自毀，不放池）。
  `BloodSphereFx.Spawn(id, 中心, 要包住的寬, 高, 排序層, 排序, 殘紅目標)`；回呼 `Swap`（換外型）、`PeakStarted`（高峰秒數、建議震幅）；`SphereDone`＝球已縮回。
- 主遊戲：`VfxManager.BloodSphereCSV`（MainScene 已拖好）、`PlayModeStaticReset` 清 `BloodSphereDatabase`；呼叫端只有 `BloodlineTransformFx`：一般轉換用 ID 1，新血統是系列第 3 階（`BloodlineSeriesTable.TryLocate` 的 stage）用 ID 2，表裡沒有 2 就退回 1。
- ⚠ **顏色欄是 gamma 值**，程式用 `SetVector` 原樣傳給 shader，shader 照原型在 gamma 空間算、輸出前才轉 Linear（加色項先乘強度再轉，暗背景上的亮度才跟原型一樣）。
  **不要改成 `SetColor`**（會多轉一次，顏色變淡）。殘紅那支 shader 是一般做法，用 `SetColor`。
- ⚠ shader 刻意**沒有**用 `if` 跳過球外的像素：`tex2D`／`fwidth` 這類要算像素梯度的指令放在分支裡，Metal 等平台可能編不過。整塊照算、最後遮掉（畫布只有血球附近、又只播幾秒）。
- 預覽器：參考人形改成趴姿（寬約 1.9、高 0.7），整段播完停 1 秒再播；**換外型那一刻人形變色**——要被血球蓋住才對。

### 驗證（2026-12-11）

C# 照 §7 編譯 0 錯誤（多了 Newtonsoft.Json：它是套件快取裡的預編譯 dll、不在 ScriptAssemblies，要另外帶上）；
shader 用 glslang 的 HLSL 前端（`glslangValidator -V -D`，UnityCG 用替身）確認語法；外觀用 numpy 照抄 frag 渲染（`TempImage/bloodsphere_work/`），跟原型一致。
**仍需作者實機看**：大小、節奏、殘紅、震動量。直接在預覽器調好存回即可。

---

## 4g. 血蓮花（BloodLotusTable，2026-12-21）

該隱專武「血花落」（武器 97 玩家版／98 夢境版／915 測試，配方 112 `Mode=GroundCast`＋`LotusStyleID 1`，見 RECIPE_DESCRIBE〈GroundCast〉、BLOODLINE §5d）。
作者描述：滑鼠處冒出半透明血紅蓮花花苞 → 綻放（花苞與花瓣放下的三個階段各打一次）→ 開完上下兩層花瓣**反向旋轉**、**一起射出**變成遠距離散射；射出去的要是**同一片花瓣、大小不變**。

### 怎麼做出來的

1. 模擬先行（`tools/art/bloodline_Bloodborn/fx/blood_lotus_sim.py`，影片 `TempImage/remake_Cain/lotus/blood_lotus_sim_v1～v5.mp4`）：
   v1 中圈轉 → v2 修疊放順序（外瓣蓋住中瓣、像在底下另外轉）→ v3 改轉外圈 → v4 外圈順轉＋中圈逆轉、一起射（放出時兩圈錯開半格，否則兩兩疊在一起看起來只剩 8 片）
   → v5 射出改成「同一片接力」（脫落 0.12 秒：一邊躺平一邊往外加速滑出，位置、速度連續）。作者看 v5 後只要求「多轉一秒再射」。
2. 零件圖：GPT（ChatGPT 燃燈劫專案，附遊戲地板截圖）畫三種「正面直立、根部朝下」的花瓣＋斜上俯視的蓮蓬，`build_lotus_atlas.py` 拼成 `Resources/VfxEffects/BloodLotus/lotus_atlas.png`（1024×512；.meta 照靈獸 body：Default 貼圖、Bilinear、有 mipmap、Clamp——不放 VfxEffects 的預設 Point，因為花瓣一直在斜切縮放）。

### 組成（`BloodLotusFx`，一朵花一個物件，播完自毀）

| 部分 | 做法 |
|---|---|
| 花瓣 | 外 8／中 8（錯開 22.5°）／內 6 片，每片以根部為軸照俯視投影翻開：根 B＝花心＋r0·(cosφ, −K·sinφ)、根→尖 d＝L·(sinθ·cosφ, −K·sinθ·sinφ＋CZ·cosθ)、寬 w＝W·(−sinφ, −K·cosφ)（K＝`Squash` 0.45、CZ＝√(1−K²)）。d 與 w 不垂直＝斜切，Transform 做不到 ⇒ **整朵花一個動態 Mesh**，每幀重算四邊形、重排三角形順序當疊放 |
| 疊放 | 花苞時照前後；開了以後照層（外→中→內→蓮蓬，內層在上）；飛出去的在最上面 |
| 時間軸 | 花苞 0.35 秒（`BudFrom` 0.35 倍長到 1、花瓣收窄 `BudWidth`）→ 三段綻放到 0.55／0.80／1.05（傾角 `OuterTilt` −18｜30｜58｜80 等，中內圈依序晚一點）→ 1.15 開始轉、2.85 放出（角度＝係數×(0.4t＋1.4t²) 越轉越快；係數會微調讓放出時總角是 180°/外圈片數 的倍數 ⇒ 兩圈仍錯開半格）→ 脫落 0.12 秒 → 飛 0.85 秒；內圈＋蓮蓬射出後 0.15 秒開始、0.7 秒淡完 |
| 外觀 | shader `Custom/DipanBloodLotus`：預乘，rgb＝圖×a×`Gain` 0.82、alpha＝a×`Cover` 0.6（地板透一半上來＝半透明虛影）；外圍暗紅加色光暈（`DotSprite`＋`DipanAddSprite`，`GlowStrength` 0.18） |
| 給呼叫端 | `StageHit(段, 圓心, 橫半徑, 壓扁)`：花苞（`BudHitRadius`×scale）＋三段（外瓣尖投到地上的距離）；`PetalsReleased(PetalLaunch[])`：躺平那一刻每片的中心／方向／速度／判定半徑（`PetalHitRadius`×花瓣長）／壽命；`KillPetal(i)` 收掉被打掉的那片 |

- 大小全部 × `scale`（＝武器 `BulletScale`）：表裡的長度是玩家版（1）；夢境版 2＝作者說的 2～3 個該隱大（完全開約 2.3 個該隱寬）。
- 主遊戲接線：`VfxManager.BloodLotusCSV`（MainScene 已加；沒拖時編輯器會自己讀資產）、`PlayModeStaticReset` 清表；呼叫端 `PlayerController.ShootBloodLotus`：
  `StageHit` ⇒ 俯視橢圓內每個 `IDamageable` 吃一次武器 Damage（同段同隻一次；越靠花心吃越多段）；`PetalsReleased` ⇒ 每片生一顆**隱形子彈**（`BallisticsEngine.Spawn`，同位置同方向同速度、不穿透不追蹤、撞牆停，命中走一般子彈的 `HandleBulletHit`），子彈結束叫 `KillPetal` ⇒ 看到的花瓣就是判定。
- ⚠ 花瓣子彈的穿透／分裂等珠子**目前不吃**（子彈參數是 BloodLotusTable 給的，不走配方）；須彌珠（BulletScale）照吃。
- ⚠ 整朵花（含飛出去的花瓣）是一個 Mesh、用花心的 Y 排序；飛遠的花瓣跟角色的前後關係以花心為準。
- 預覽器：「血蓮花」一項，舞台中央開花、左邊參考人形，「大小」＝BulletScale（預設 2＝夢境版），白圈閃一下＝那一段的傷害範圍。


---

## 4h. 雷電巨掌（ThunderPalmTable，2026-12-23）

化神期專武「雷神驚蟄」（武器 109 玩家版／110 夢境版／917 測試，配方 115／116 `Mode=GroundCast`＋`PalmStyleID 1`，見 RECIPE_DESCRIBE〈GroundCast〉、BLOODLINE §5d）。
作者描述：**由電構築而成的雷電巨掌**，從天上一掌拍在滑鼠處；玩家版一掌、夢境版左右手三連拍。

### 怎麼做出來的

1. 手型：GPT 畫三款（仙人手／金剛掌／雷神手，純黑底、**不准畫閃電**），作者選「金剛掌的手＋雷神手的掌背雷紋」；手裡的細光絲是 AI 加的（光滑的皮膚上雷光沒有線條可以跑）。原圖 `tools/art/bloodline_SpiritRoot/fx/palm_gpt.png`。
2. `prep_palm.py` 從原圖算出**遮罩** `palm_mask.png`（512）：R＝離輪廓的距離（±80 像素）、G＝沿骨頭從手腕到指尖 0→1、B＝雷紋。所有電的走法都靠這張。
3. 網頁預覽（`palm_preview.html`，WebGL）調到作者說好，再搬成 HLSL／C#。**換手圖要重跑 `prep_palm.py`，並重量 `ThunderPalmShape.cs` 的指骨與輪廓**。

### 組成（`ThunderPalmFx`，一掌一個物件，播完自毀）

| 部分 | 做法 |
|---|---|
| 手 | 方片＋`Custom/DipanPalmHand`：雷光沿光絲從腕奔向指尖（遮罩 G 當路程）、體內閃電（扭曲噪聲的等高線，每 1/22 秒換形）、貼著輪廓外側跳的電暈、雷紋隨蓄力變亮；`_Reveal` 從腕往指尖長出來、`_Dissolve` 碎成塊散掉、`_Flash` 命中閃白 |
| 殘影 | 急速拍下時多畫三張舊位置的手；**殘影不跟著閃白**（跟著閃的話命中那一刻糊成一團白，看不出是手） |
| 落點 | 方片＋`Custom/DipanPalmGround`：拍下前很淡的掌形＋一圈細線；拍下後焦黑掌印＋掌紋與雷紋裡的殘電。排序 8（角色腳下） |
| 電弧、火星 | `ThunderPalmSim` 每幀重算的兩個 Mesh（空中一個、貼地一個）＋`Custom/DipanPalmArc`：聚電、手腕接天的雷、沿指骨竄、指尖互跳、往外竄的小分叉、命中後貼地爬開 22 條（路線固定、往外長，本身每 1/20 秒抖一次）。一掌最多約 2100 個頂點 |
| 光與影 | `Custom/DipanPalmGlow`：影子、地面反光、腕光、命中閃光 |
| 時間軸 | 成形 0.44 → 抬高 0.12 → 拍下 0.10 ⇒ **0.66 秒命中** → 按住 0.44 → 散掉 0.42；掌印從命中起留 2.74 秒。**不震鏡頭** |
| 給呼叫端 | `Impact(圓心, 橫半徑, 壓扁)`：拍到地上那一刻叫一次，橢圓半徑＝掌大小×0.43（橫）、再×0.95（直） |

- `ThunderPalmSim` 不碰任何場景物件，**在 Unity 外也能跑**：AI 這次真的執行它、把四支 shader 用 glslang＋spirv-cross 翻成 WebGL，畫出來跟作者看過的預覽一致（`port_*`，檔內路徑是雲端容器的，要用時改掉）。以後 shader 特效可以照這樣拆，比 numpy 照抄 frag 可靠。
- 大小全部 × `scale`（＝武器 `BulletScale`）：表裡的長度是玩家版（1）；夢境版 1.4＝作者看過的預覽大小。
- **三連拍＝配方的連擊**（`BurstLv` 2、`BurstInterval` 0.44），不是特效寫的：每掌各自施放、各自打一次；`ThunderPalmData.ComboPlacement` 決定第 2 掌往右（左手）、第 3 掌往左（右手），之後循環。巨掌的主人在畫面上方面向鏡頭，所以左手落在畫面右邊，兩掌並排時拇指相對（第一版預覽擺反了）。
- 主遊戲接線：`VfxManager.ThunderPalmCSV`（MainScene 已加）＋`SpawnThunderPalm`、`PlayModeStaticReset` 清表；呼叫端 `PlayerController.ShootThunderPalm`，範圍傷害跟血蓮花共用 `GroundEllipseHit`（傷害類型 Lightning）。
- ⚠ 遮罩貼圖照一般圖（sRGB）匯入，shader 裡再轉回來：地圖編輯器直接讀 png、沒有匯入設定可選，兩邊要一致。**不要去勾掉 sRGB**，勾掉輪廓會整個偏掉。
- ⚠ 爬地電弧只有畫面，不另外算傷害。
- 預覽器：「雷電巨掌」一項，「一掌／三連拍」、「大小」＝BulletScale，白圈閃一下＝傷害範圍。

---

## 4i. 雨雲（RainCloudTable，2026-12-28）

應龍專武「應龍淚」（武器 111 玩家版／112 夢境版／918 測試，配方 117 `Mode=RainCloud`＋`RainStyleID 1`，見 RECIPE_DESCRIBE〈RainCloud〉、BLOODLINE §5d）。
作者要的是「上方出現雲層、快速降下大雨籠罩敵人」；**只有雲和雨**——第一版有龍在雲裡游、最後龍臉睜眼加一波重砸與水浪，作者認為規格太高、會讓其他三階武器失色，全部拿掉；雨量也從第一版調小（「小雨版」）。

### 組成（`RainCloudFx`，一片雲一個物件，播完自毀）

| 部分 | 做法 |
|---|---|
| 地面 | 方片＋`Custom/DipanRainGround`（乘法）：雲影把地板壓暗＋積水範圍的地板染深。排序 8 |
| 水面 | `Custom/DipanRainWater`：波光、漣漪、每滴雨落地的水花（會跟著那滴雨的落點）。排序 8 |
| 雨 | `Custom/DipanRainFall`：斜著落的水絲＋整片水幕＋貼地水霧。蓋在角色上（22000） |
| 雲 | `Custom/DipanRainCloud`：同一張烏雲圖疊四團（左右翻、大小不同），聚攏時從兩側滑進來、平常用「兩相位流動」一直往外翻、散去時雜訊從邊緣啃掉。雲心往左偏一點（上風處），雨才會斜著剛好落進雨區 |
| 打中敵人 | `Custom/DipanRainSplash`：14 滴水珠往上拋；呼叫端打到誰就叫 `Splash(位置)`，同時最多 12 朵 |
| 時間軸 | 聚雲 0.55 秒、0.42 秒開始下、0.62 秒第一次傷害、下 `LifeTime` 秒（配方，空＝3）→ 雲散、水退 1.75 秒 |
| 給呼叫端 | `HitTick(圓心, 橫半徑, 壓扁)`：下雨期間每 `tick` 秒叫一次；`Target`＋`MoveSpeed` 有設才會飄過去；`Stop()`＝提早收雨 |

- **雨滴不是粒子**：雨區由後到前切 30 條線、每條線切成格子，每格同時最多一滴，位置由 shader 用時間直接算（`DipanRainCommon.cginc` 的 `RainCell`），雨絲和水花讀同一個函式所以對得上。格子跟著**世界 x** 走，雲追怪時已經落下的雨不會跟著平移。
- 大小：`BulletScale` 只放大雨區與雲，**雨絲粗細不變**（`RainCloudFx.Unit` 是固定的長度單位），密度跟著調。比例以橫半徑 3.9（`RefRadius`，預覽影片的大小）為準：比它大 ⇒ 雲主要往兩旁長、厚度只長一點點，免得蓋住敵人；比它小 ⇒ 雲等比縮、離地低一點（不縮厚度會變成又高又窄的柱子）。
- **玩家版半徑 1.95（直徑約兩隻怪寬）、夢境版 `BulletScale` 2.8＝半徑 5.46**（2026-12-28 作者：玩家版範圍小很多就好）。
- 主遊戲接線：`VfxManager.RainCloudCSV`（MainScene 已加）＋`SpawnRainCloud`、`PlayModeStaticReset` 清表；呼叫端 `PlayerController.ShootRainCloud`，範圍傷害共用 `GroundEllipseHit`。
- 圖：`Resources/VfxEffects/RainCloud/storm_cloud.png`（GPT 一次，白底反推 alpha，`tools/art/bloodline_Cloudborn/fx/bake_rain_cloud.py`）、`rain_noise.png`（同潭底龍影的雜訊）。⚠ 兩張都照一般圖（sRGB）匯入，雜訊在 shader 裡轉回來（理由同 §4h 的遮罩），**不要去勾掉 sRGB**。
- 驗證：`rain_shader_check.py`（同資料夾）把這五支真正的 shader 畫在遊戲截圖上，跟作者核准的預覽四個時間點並排一致；玩家版與夢境版的大小都看過。**改 `RainCloudFx.Apply` 的算式要連這支的 `uni()` 一起改**。
- 雨要大要小：調表的 `Density`／`Bright`／`DropWidth`／`Veil`（第一版大雨＝全部 1）。

---

## 5. 做一個新的 shader 特效（以後的固定流程）

1. **程式與 shader 放進 `DipanVfx/`**：純畫面、不引用主遊戲類別；取圖一律走 `VfxAssets.LoadSprite`，排序用 `VfxAssets.OrderForY`。
2. **設定表放主遊戲 `Assets/Data/`**：表頭寫「欄名(說明/空=預設)」，留空＝預設。讀表用 `CsvTable`（套件裡就有）。Database 要有 `LoadFromText(string)`，**預覽器即時套用就靠它**。
3. **主遊戲接線**：`VfxManager` 加 TextAsset 欄並在 MainScene 拖好；`PlayModeStaticReset` 加物件池與表的 `ResetForPlayMode`（Domain Reload 是關的）；呼叫端只負責「什麼時候生」。
4. **接進預覽器**：在 `CustomVfxPanel.Tables` 加一項（標題、表名、`Apply`＝Database 的 `LoadFromText`），在 `CustomVfxPreviewRig` 加一個 `Kind` 與它的重播方式。
5. **圖**：照 [CHATGPT_IMAGE_WORKFLOW.md](CHATGPT_IMAGE_WORKFLOW.md) 在 ChatGPT「燃燈劫」專案產。**會發光的東西（火、光、魔法）用純黑底**，程式把亮度轉成 alpha——洋紅底去背會把半透明邊緣染成粉紅。不發光的東西照舊用洋紅底。工作夾 `TempImage/dipanvfx_work/`（產圖處理腳本與 `.meta` 產生器 `mkmeta.py`）。
6. **驗證**：見 §7。

---

## 6. 地圖編輯器：特效預覽器 →「自製特效（shader）」分頁

工具列「特效預覽器」→ 上方分頁切到「自製特效（shader）」。

- **左**：十一張表的每一列（地刺／火焰／地上燃燒／爆炸／傳送點／光束／靈獸〔含龍捲風〕／血球／血蓮花／雷電巨掌／雨雲）。「重讀表格與圖」＝從磁碟重讀表和 png，會放棄未存的修改。
- **中**：舞台，用遊戲同一份程式與 shader 即時播。
  - 拍的是遠離地圖的角落 `(5000, 5000)`，有 1 單位格線。
  - 「參考人形」高約 1.95＝遊戲角色可見高度。
  - 鏡頭：近／中／遊戲（orthographicSize 2／3／5）。
  - 「亮地板」用來檢查加色在亮處會不會被洗白。
  - 各種類的重播方式：
    - 地刺：模擬一顆看不見的子彈從左往右飛，可調子彈速度與 TrailStep。
    - 火焰：靜止／環繞（可調半徑、速度、顆數）／墜落。
    - 地上燃燒：可調範圍半徑與秒數，白圈＝傷害範圍；燒完停一下再燒。
    - 爆炸：每 2 秒炸一次，可調範圍半徑（預設 5＝火焰拋擲彈），白圈＝傷害範圍。範圍大時把鏡頭切到「遊戲」才看得到整圈。
    - 傳送點：一直擺著；改欄位立刻重建。地圖上的「傳送點對位」也是同一個元件，存回表後切回地圖就看得到。
    - 光束：四種，可調「粗細」（＝武器表 BeamWidth）。
      - 掃動：從人形手上射出、左右慢慢掃，看流紋、脈衝、電弧。
      - 反彈：固定四折的折線，看轉角接得順不順、反彈光點。
      - 連鎖：每 0.5 秒閃一次（0.16 秒，同遊戲）。
      - 重複發射：每 2.2 秒發一次、1.4 秒後放開，看伸長（GrowSpeed）與淡出（FadeTime）。
    - 靈獸：從參考人形身上放出去，在鏡頭範圍內一直游；「亂游」／「追人形」（看追蹤時的轉向），可調游速（＝配方 Speed）與大小（＝武器 BulletScale，改了會重放）。身長約 7.5＋頭，鏡頭切「遊戲」才看得到整條。
    - 血球：參考人形改成趴姿，整段播完停 1 秒再播；換外型那一刻人形變色（要被血球蓋住才對）。殘紅會染在人形上。
    - 血蓮花：舞台中央開一朵（「大小」＝武器 BulletScale，預設 2＝夢境版，鏡頭切「遊戲」才看得到整朵），白圈閃一下＝花苞／三段的傷害範圍；播完停 0.6 秒再開。
    - 雷電巨掌：舞台中央拍「一掌」或「三連拍」（「大小」＝武器 BulletScale，1 玩家版、1.4 夢境版，鏡頭切「遊戲」），白圈閃一下＝拍到地上那一刻的傷害範圍；掌印淡完再停 0.4 秒重來。
    - 雨雲：舞台中央下一場雨（「大小」＝武器 BulletScale，1 玩家版、2.8 夢境版，鏡頭切「遊戲」），白圈每閃一次＝扣一次；「追人形」看有追蹤時怎麼飄。
- **右**：選到那一列的每一欄都能直接改，**改了立刻重播**。
  - 「存回 CSV」寫回 `DipanProj_Main/Assets/Data/<表>.csv`：只改被動過的列，表頭、註解、其他列一字不動，BOM 有無照原檔。
  - 「放棄修改」重讀檔案。

主遊戲那邊 Unity 回到前景會自動重新匯入表；不放心就對那張 CSV 按 Reimport。

---

## 7. 驗證方式（AI 交付前）

- **編譯**：作者 Mac 上沒有可遠端呼叫的 Unity。2026-11-18 的做法：
  1. 請作者把 `/Applications/Unity/Hub/Editor/2022.3.62f3/Unity.app/Contents/Managed` 複製到 `~/Downloads/UnityManaged_2022.3.62f3`（AI 申請讀 Unity 安裝資料夾會被自動核准擋下）。
  2. 把它連同兩個專案 `Library/ScriptAssemblies` 的套件 dll 與所有 `.cs` 打包，送進雲端容器。
  3. 用 .NET 8 SDK 附的 Roslyn（`csc.dll`，`-langversion:9`、mono 4.7.1-api 參考組件），依序編譯：DipanVfx → Ballistics → 主遊戲 → 主遊戲 Editor → 地圖編輯器 → 地圖編輯器 Editor。主遊戲另外用「沒有 UNITY_EDITOR」再編一次，模擬打包。這次全部 0 錯誤。
- **shader 外觀**：Unity 外沒辦法跑 shader。用 numpy 照抄 frag 的公式（噪聲演算法同 `VfxAssets.NoiseTexture`）渲染幾個時間點看形狀與亮度。這次因此把預設亮度 1.6 調成 1.35，核心色帶起點 0.55 調成 0.65（原本核心一大片白）。
- **仍需作者實機看**：大小、亮度、甩火量都是估的。直接在預覽器調好存回即可。

---

## 8. 已知限制

- 火焰圖必須**單獨一張貼圖、不進圖集、Full Rect**（shader 用 UV 0～1）。
- `LeanMax` 上限 0.45；倒太多會被圖的左右邊切掉。
- 預覽器裡地上燃燒的火舌沒有 Y 排序（舞台沒有角色），遊戲裡有。
- 舊序列圖沒有刪（`Weapon/animation/fire/`、`GroundEffect/ScorchedGround/`）：表上的欄位清空或填 0 就會回到舊畫法。
