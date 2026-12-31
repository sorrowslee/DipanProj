# 血統系統（Bloodline）

返回 [文件總覽](README.md)

> **一句話**：血統分「系列」，一個系列三階；喝**系列起始藥劑**決定本世走哪一系列（不可逆），
> 之後喝**全系列通用的進階藥劑**逐階往上；輪迴後回到人類重來。
>
> ⚠ **表B 五個屬性裡，目前只有 `WalkSpeed` 真的會套用**（2026-09-09 接上，見 §4）。
> 力量／敏捷／魔力／體力仍然只存不套用——遊戲裡還沒有角色屬性系統。所以換血統在體感上
> **會變的是外型、對話立繪與移動速度**，戰力不變，這是預期行為、不是壞了。
> ⚠ `WalkSpeed` **留空或 ≤0 ＝不套用**，維持 `PlayerController` 的 Inspector 值（預設 5）。

---

## 1. 玩法規則（拍板）

| 規則 | 內容 |
|---|---|
| 系列 | 一個系列 = 三個階段。目前有十四個系列：殭屍系列 **遊屍 → 毛殭 → 旱魃**、血族系列 **覓血者 → 血獸 → 該隱**、狂族系列 **狼人 → 萊卡翁 → 芬里爾**、土裔系列 **石像鬼 → 山嶽巨人 → 泰坦**、靈根系列 **築基期 → 元嬰期 → 化神期**、雲龍系列 **蛟人 → 螭吻 → 應龍**、熾龍系列 **龍奴 → 法夫納 → 尼德霍格**、蟲族系列 **寄生體 → 獵殺者 → 蟲皇**、萬魂系列 **鬼差 → 鍾馗 → 酆都大帝**、青丘系列 **靈狐 → 玄狐 → 九尾天狐**、天使系列 **神諭者 → 戰天使 → 路西法**、暴食系列 **餓鬼 → 年 → 饕餮**、機甲系列 **機甲化身 → 機偶暴君 → 墨子**、古神系列 **狂眷 → 深淵狂徒 → 克蘇魯**（英文：血族系列 **Bloodborn**、第一階 **Bloodseeker**（也是外型資料夾名）；狂族系列 **Feralborn**、三階 `Werewolf`／`Lycaon`／`Fenrir`（2026-08-27 加；二階 2026-12-21 由 `Moonwatcher` 望月者改為萊卡翁）。2026-08-27 前叫「夜裔系列／夜裔／Nightborn」，PROBLEMS／PROGRESS 歷史條目裡的 Nightborn 就是它；土裔系列 **Gaiaborn**、三階 `Gargoyle`／`MountainGiant`／`Titan`（2026-09-09 加）；靈根系列 **SpiritRoot**、三階 `Foundation`／`Nascent Soul`／`Divine Form`（2026-09-10 加，後兩個資料夾名含空白）；雲龍系列 **Cloudborn**、三階 `Jiao`／`Chiwen`／`Yinglong`，熾龍系列 **Blazeborn**、三階 `Thrall`／`Fafnir`／`Nidhogg`（兩個系列 2026-09-13 加）；蟲族系列 **Swarmborn**、三階 `Parasite`／`Ravager`／`Swarm Emperor`（2026-09-14 加，第三階資料夾名含空白）；萬魂系列 **Soulborn**、三階 `Warden`／`ZhongKui`／`Fengdu`（2026-11-09 加；設計討論時暫稱「鬼王血統／Netherborn」，TempImage 工作資料夾仍叫 `bloodline_Netherborn`）；青丘系列 **Qingqiuborn**、三階 `SpiritFox`／`MysticFox`／`NineTailedCelestialFox`（2026-11-10 加；**第一個女性血統**：第三階轉為女性，主角台詞因此不分性別，見 [DRAMA.md](DRAMA.md)〈主角台詞不分性別〉）；天使系列 **Angelborn**、三階 `Oracle`／`Angel`／`Lucifer`（2026-11-11 加；第二、三階立繪都是寬體型 1536×1024）；暴食系列 **Gluttonborn**、三階 `Preta`／`Nian`／`Taotie`（2026-11-12 加；第二階「年」立繪是寬體型）；機甲系列 **Machinaborn**、三階 `MachinaIncarnate`／`AutomatonTyrant`／`Mozi`（2026-11-24 加）；古神系列 **Eldritchborn**、三階 `Fanatic`／`AbyssalRavager`／`EldritchScion`（2026-11-25 加；第二階「深淵狂徒」立繪寬體型；設計討論時第二、三階曾叫「奪心魔／低語者」「不可名物」，已作廢）。⚠ **靈根系列在 2026-09-10 當天曾短暫叫「靈脈／SpiritVein」**，同日全面改名為靈根／SpiritRoot；資料夾、icon、兩張表與文件都已一併更新，專案裡不該再有 SpiritVein 這個字） |
| 起點 | 所有角色從「人類」（血統 Id 1、外型 Base）開始 |
| 選系列 | 喝**系列起始藥劑**（例：血統藥劑・殭屍）→ 變成那瓶藥劑指定的血統。**本世只能選一次，不可逆，不能改吃別的系列** |
| 直達 | 起始藥劑指定的**不一定是第一階**（2026-09-10 起）：`BloodlineID` 指到第 2／3 階的藥劑＝**跳過前面階段直接變成那一階**（例「血統藥劑・旱魃」一口變旱魃）。仍然算「選系列」，所以一樣一世一次、喝完就定型 |
| 升階 | 喝**血統進階藥劑・中階/高階**→ 沿目前系列往上一階。**全系列通用**（不是每個系列各做三瓶） |
| 逐階 | 必須一階一階走。還在第 1 階的人喝高階藥劑會被擋下，並告訴他要先進階為「毛殭」 |
| 不可退 | 已在第 2 階的人喝中階藥劑會被擋（不會退化） |
| 輪迴 | 轉生後**血統歸零回人類**。藥劑本身是道具，可以被輪迴帶物選中留到下一世再喝 |

### ⚠ 已知的節奏隱憂（待關卡內容變多後再調）

輪迴不保留血統 + 三階段各要一瓶藥 ⇒ **每個周目都得重新從人類爬到旱魃，而一個周目只玩 7 關**。
如果三瓶在 7 關內湊不齊，旱魃實質上玩家很難看到。現在刻意不處理（關卡池只有一關，調了也沒意義），
等關卡多起來再決定是調抽選權重、還是把進階藥劑改成關卡獎勵。

---

## 2. 兩張表

### 表A `Assets/Data/BloodlineSeriesTable.csv` — 系列 → 三階段

```
SeriesId,Key,DisplayName,Stage1Id,Stage2Id,Stage3Id,Note,DreamDramaId
1,Jiangshi,殭屍,10,11,12,殭屍系列：遊屍 → 毛殭 → 旱魃
2,Bloodborn,血族,20,21,22,血族系列：覓血者 → 血獸 → 該隱
3,Feralborn,狂族,30,31,32,狂族系列：狼人 → 萊卡翁 → 芬里爾
4,Gaiaborn,土裔,40,41,42,土裔系列：石像鬼 → 山嶽巨人 → 泰坦
5,SpiritRoot,靈根,50,51,52,靈根系列：築基期 → 元嬰期 → 化神期
6,Cloudborn,雲龍,60,61,62,雲龍系列：蛟人 → 螭吻 → 應龍
7,Blazeborn,熾龍,70,71,72,熾龍系列：龍奴 → 法夫納 → 尼德霍格
8,Swarmborn,蟲族,80,81,82,蟲族系列：寄生體 → 獵殺者 → 蟲皇
9,Soulborn,萬魂,90,91,92,萬魂系列：鬼差 → 鍾馗 → 酆都大帝,83
（青丘 10／DreamDramaId 84、天使 11／DreamDramaId 88、暴食 12／DreamDramaId 90 同格式，完整內容以 CSV 為準）
```

`DreamDramaId`（第 8 欄，2026-11-09 加）：新手夢境抽到這個系列時播的 drama id。留空＝舊規則 `31 + SeriesId`（系列 1~8 → drama 32~39）。
⚠ **drama 40 起已被其他夢境對話（初始洞窟、邪佛廣場…）佔用**，所以第 9 個系列起一定要填這欄（萬魂＝83「新手夢境教學-酆都大帝」）。

這是「系列 ↔ 階段 ↔ 血統 Id」的**唯一真相**。`BloodlineSeriesTable.cs` 載入時順便建一份
「血統 Id → (系列, 第幾階)」的反查索引，`TryLocate()` 就是查它。

**血統 Id 慣例**：一個系列吃一個十位段（殭屍 10~12、血族 20~22、狂族 30~32、土裔 40~42、靈根 50~52、雲龍 60~62、熾龍 70~72、蟲族 80~82、萬魂 90~92、下一個系列 100~102…），**Id 1 保留給人類**。

### 表B `Assets/Data/BloodlineTable.csv` — 每種血統的外型與屬性

```
Id,Key,DisplayName,SpriteFolder,BodyScale,WalkSpeed,Strength,Agility,Magic,Vitality,SkillId,Note
1,Human,人類,Base,1,5,5,5,1,1,,初始外型（最基礎數值）
10,Jiangshi,遊屍,Jiangshi,1,10,20,10,5,20,,殭屍系列 第一階
11,Maojiang,毛殭,Maojiang,1.5,10,40,15,15,40,,殭屍系列 第二階
12,Hanba,旱魃,Hanba,1.2,10,60,25,30,60,,殭屍系列 第三階
20,Bloodseeker,覓血者,Bloodseeker,1,10,15,25,20,15,,血族系列 第一階
21,BloodBeast,血獸,BloodBeast,1,10,35,40,40,35,,血族系列 第二階
22,Cain,該隱,Cain,1,10,60,55,60,55,,血族系列 第三階
30,Werewolf,狼人,Werewolf,1,10,25,15,5,20,,狂族系列 第一階
31,Lycaon,萊卡翁,Lycaon,1.3,10,45,25,10,45,,狂族系列 第二階
32,Fenrir,芬里爾,Fenrir,1.5,10,70,40,15,70,,狂族系列 第三階
40,Gargoyle,石像鬼,Gargoyle,1,10,25,8,10,25,,土裔系列 第一階
41,MountainGiant,山嶽巨人,MountainGiant,1,10,50,12,15,50,,土裔系列 第二階
42,Titan,泰坦,Titan,1,10,80,20,25,80,,土裔系列 第三階
50,Foundation,築基期,SpiritRoot/Foundation,1,,15,20,30,15,,靈根系列 第一階
51,NascentSoul,元嬰期,SpiritRoot/Nascent Soul,1,,25,30,55,30,,靈根系列 第二階
52,DivineForm,化神期,SpiritRoot/Divine Form,1,,40,45,85,50,,靈根系列 第三階
（雲龍 60~62、熾龍 70~72、蟲族 80~82、萬魂 90~92 同樣格式，此處略，完整內容以 CSV 為準）
```

⚠ **`SpriteFolder` 允許含空白**（例 `Swarm Emperor`；血族二階原本的 `Crimson Count` 已於 2026-12-18 改名 `BloodBeast`）。catalog 存的是相對路徑、載圖走 `File.ReadAllBytes`，
`PlayerSpriteLibrary` 的鍵只 `Trim()` 前後空白，中間的空白會原樣保留並正確比對——所以 CSV 照資料夾實際名稱填即可，
**不要自作主張把空白去掉**（去掉就對不上資料夾了）。

### `BodyScale`（體型倍率，以人類 Base 為 1）

**純視覺**：只改「角色圖畫多大」（`PlayerController.CharacterWorldHeight × BodyScale` 交給
`PlayerAnimator.Setup` 換算每張圖的縮放），**不動碰撞框、不動任何數值**。留空/≤0 = 1，程式端夾在 0.2~5。

> ⚠ **碰撞框不會跟著變。** 玩家的 collider 是固定的，1.5 倍體型的角色打起來跟 1 倍一樣大。
> 目前是刻意的（動 hitbox 會改變手感），但如果之後體型差距拉大到影響判讀，要一起處理。

**放大是以「可見腳底」為錨點往上長**，不是置中放大。置中 pivot 會讓角色上下同時長，1.5 倍等於腳往下沉
快半格、看起來像陷進地板。實作是依體型倒推 sprite 的 pivot：
`pivotY = fy − (fy − 0.5) / BodyScale`（fy = 可見內容底緣佔畫布高的比例）。
**BodyScale = 1 時剛好回到 0.5**＝專案原本的置中 pivot，所以不放大的血統是位元級零影響。
好處之一：`YSortByFeet` 那套「用 transform.y 當腳底代理」的假設在任何體型下都還成立，遮蔽關係不會跑掉。

### 哪些東西會跟著體型走

| 對象 | 怎麼跟 |
|---|---|
| 角色圖 | `CharacterWorldHeight × BodyScale` → `PlayerAnimator.Setup` |
| 腳下影子 | `BlobShadow.Refresh()` |
| **佛光光環** | `GroundEffectManager.Spawn(..., radiusScale: BodyScale)`，**視覺與傷害一起**放大 |
| 集氣光圈 / 喝藥特效 | 生成當下讀角色高度（本來就會跟），位置改對齊可見身體中心 |
| 變身演出的血球 | 包住變身前後較大的那個體型（§5〈尺寸與定位〉） |
| 提燈照明（`LightRadius`） | **刻意不跟**——照明範圍是「那盞燈」的屬性，不因拿燈的人變大就照得更遠 |
| 子彈大小／雷射寬度／環繞彈半徑 | **不跟**——那些是武器的屬性 |
| 擊退距離 | **刻意補償回去**（`HitReactionHandler.WidthScaleCompensation`）。它本來是「角色圖寬 × 百分比」，不補償的話 1.5 倍體型會被擊退 1.5 倍遠，BodyScale 就不再是純視覺 |

> 🧯 **會撐過體型變更的持續型效果集中在 `PlayerController.RefreshBodyScaledVisuals()`。
> 之後再加這類「持續掛在玩家身上」的效果，記得在那裡補一行**，否則它會停在舊尺寸。
> 相關的坑與通則見 [PROBLEMS.md](PROBLEMS.md) **E14**。

### 位置要用哪個座標

`transform.position` 是**畫布中心**，不是身體中心、也不是腳。體型放大後（腳底錨點）身體整個往上長，
釘在 transform 的東西會沉到小腿附近。也**不要自己讀 `SpriteRenderer.bounds`**——含不含透明留白
在這條「執行期 `Sprite.Create`」的管線上沒有保證。一律用 `PlayerController` 這幾個：

| 屬性 | 用途 |
|---|---|
| `VisibleBodyHeight` | 目前姿勢下可見身體的高度（趴著時比站著矮） |
| `FeetWorldPos` | 腳下站的位置。雷擊、落點這類「要對準腳」的用它 |
| `BodyCenterWorldPos` | 可見身體中心。光環、煙霧這類「要罩住身體」的用它 |
| `VisibleBodyWidth` | 目前姿勢下可見身體的寬度（2026-12-11 加；趴著時比站著寬）。變身血球要包住整個趴著的人用它 |

這三個是 `PlayerAnimator` 在 `Setup` 時從縮放參數**解析算出來**的（不是量貼圖），所以每幀取用零成本、也不受
Unity 怎麼算 bounds 影響。

**為什麼需要這一欄**（引擎明明已經正規化過了）：`PlayerAnimator.Setup` 會依 idle 的**可見像素高度**
把每個血統縮放到同一個世界高度，所以四組素材量出來其實高度差不多——

| 血統 | 畫布 | 可見寬 | 可見高 |
|---|---|---|---|
| Base | 256×256 | 99 | 193 |
| 遊屍 | 256×256 | **65** | 174 |
| 毛殭 | 256×256 | **106** | 197 |
| 旱魃 | 256×256 | 91 | 175 |
| 覓血者 | 256×256 | 78 | 174 |
| 血獸（舊血伯爵圖） | 256×256 | 91 | **157** |
| 該隱 | 256×256 | 73 | **138** |
| 狼人 | 256×256 | 74 | **204** |
| 萊卡翁（舊望月者圖） | 256×256 | 128 | 186 |
| 芬里爾 | 256×256 | 138 | 177 |

但**跨血統的正規化只看高度、不看體積與姿勢**（同一血統內的 walk／attack 則另外用「體積尺度」對齊自己的 idle，
見 [CHARACTER_SETUP.md](CHARACTER_SETUP.md) 顯示高度段、[PROBLEMS.md](PROBLEMS.md) **G7**——那是修「一出手就長大」的，
跟這一欄要解的「不同血統看起來大小不一」是兩件事）：遊屍那張是寬站姿的駝背剪影（可見寬 65 是因為身體側收，但輪廓張得開），
毛殭與旱魃是挺直的瘦長站姿——同樣高度下後兩者看起來就是小一號、也比較難從暗地板上讀出來。

⚠ **血族系列的可見高一階比一階矮**（174 → 157 → **138**），該隱只有 Base 的 71%。正規化是「把可見高拉成同一個世界高度」，
所以該隱那組圖會被**放大約 1.4 倍**才畫出來（其他血統約 1.0~1.1）——像素密度最低、邊緣最容易糊，而且**放得越大、`BodyScale` 再往上加就越糊**。
這三個的 `BodyScale` 目前一律先填 1，實機看過再調（改 CSV 即時生效）。
`BodyScale` 就是拿來用眼睛校正這個落差的，**調到看順眼為止即可，不必追求數學上的等高**。

#### 角色高度對照表（`ArtSource/BloodlineLineup/`，2026-12-08 起）

調 `BodyScale` 時看這組圖當參照物，不要純憑感覺：每張最左邊固定是**人類 Base（黃線＝它的頭頂＝倍率 1）**，後面依 `SeriesId`
排各系列三階（一個系列不拆兩張），左側刻度每 0.5 倍一條；所有張的比例尺相同，跨張也能比。
顯示高跟遊戲**同一套算法**（`PlayerAnimator.ResolveTiles`）：**idle 第一幀的不透明像素框高（alpha > 10）× `BodyScale`**，腳底對齊。
所以舉過頭的武器、頭頂的光環也算進「身高」（該隱的血環、維達爾扛肩的劍、鍾馗的大刀）——這種角色身體看起來會比同倍率的人小，正是要用眼睛補的地方（PROBLEMS **G28**）。

```
python3 tools/art/art_remake/tools/bloodline_lineup.py     # repo 根目錄跑；讀 BloodlineTable／BloodlineSeriesTable，自動排版、覆寫 lineup_NN.jpg 與 README.md
```

⚠ **什麼時候要重跑（作者規定，2026-12-21 重申）**：**完成任何一種血統時都要更新這張表**——新增系列、**重製舊血統**（換角色圖、換序列圖，例如血族重製換了血獸／該隱）、換 idle 圖、改 `BodyScale`、改寵物 `Size`。
同一次改動裡就跑，交付前打開對應那張確認已是新圖，不要等作者提醒（2026-12-20 血族重製換完序列圖漏跑，作者 12-21 發現 `lineup_01` 還是舊的血伯爵／舊該隱）。

⚠ **以下任一件事做完都要重跑、讓對照表跟著表B 走**：新增系列／血統、改任何一列的 `BodyScale`、換某血統的 idle 序列圖。
**作者要求調某隻角色的體型時，改完 `BodyScale` 就在同一次改動裡重跑，不用等作者提醒**（2026-12-08 作者定；AGENTS.md 路由表也有寫）。
圖是腳本產的，**不要手改**；張數變少時多出來的舊 `lineup_NN.jpg` 要手動刪（橋接器刪不掉檔案時請作者刪）。

變身演出的血球會自動包住變身前後**較大**的那個體型（§5〈尺寸與定位〉），不必另外調。
影子也會在換血統時重新量（`BlobShadow.Refresh()`）。

**表B 刻意不存 SeriesId 與 Stage。** 兩張表都寫隸屬關係就會對不上，所以表B 只回答
「這個血統長什麼樣、數值多少」，「它是誰的第幾階」一律問表A。

**`SpriteFolder` 一欄同時決定兩件事**（所以兩邊資料夾必須同名）：

- 動作序列圖 `GameAssets/Main/Characters/SequenceImage/<SpriteFolder>/{idle,walk,dead,attack}/`（選配：`dormant_in`／`dormant_loop`／`dormant_out`／`dormant_burst`＝「蟄伏」，見下方〈蟄伏〉）
- 對話立繪 `GameAssets/Main/Characters/Talk/<SpriteFolder>/<情緒>.png`

> **`SpriteFolder` 是一段「相對路徑」，不是單一資料夾名**（2026-09-09 起）。兩個資料夾都依**系列**分了一層，
> 所以現在填的是 `Feralborn/Werewolf` 這種帶斜線的值；只有人類 `Base` 還在根層（它不屬於任何系列）。
> 系列資料夾名 ＝ 表A 的 `Key`，所以殭屍系列會出現 `Jiangshi/Jiangshi`（系列與第一階同名），這是刻意的——
> 規則統一成「資料夾名就是表A 的 Key」，加系列時不用想。
>
> 為什麼這樣改不會壞：**四處掃描器（`MapAssetSyncTool.cs`、`MapIO.cs`、`Tools/sync_map_assets.sh` 的序列圖／立繪掃描）
> 本來就是遞迴的**（掃到「直接含 PNG 的葉資料夾」為止），而 `PlayerSpriteLibrary` 的鍵是
> `Characters/SequenceImage/` 之後的**整段**尾巴、`DramaTalkDatabase` 是字串串接 —— 所以中間插幾層都對得上。
> **唯一要配合改的是影子錨點工具**（它原本寫死兩層），見 [PROBLEMS.md](PROBLEMS.md) **C12**。

> 🧯 **加了新的血統資料夾，一定要跑 `Project Tools → Sync Map Assets`。**
> 這兩條路都是走 catalog（StreamingAssets），沒同步的話執行期一張圖都載不到，
> 角色會變成**只剩影子**，Console 會有 `[PlayerAnimator] 血統「X」找不到任何外型圖`。

### `AttackReleaseFrame`：出手幀（2026-12-07 加，第 30 欄＝索引 29；原 `AttackFrameRange`「起-迄」整欄作廢）

- 攻擊序列圖的**第幾張**是武器飛出去的那一刻，**1 起算**——是「第幾張」，不是檔名編號（砍過圖的檔名會跳號）。**留空＝1**（按下立刻發射，然後整段播完）。超過總張數會被夾到最後一張（報表會標出來）。規則見 [ACTORS_AND_COMBAT.md](ACTORS_AND_COMBAT.md)〈攻擊動畫怎麼播〉：按下 → 第 1 張到這張壓縮在 0.12 秒內播完 → 這一刻發射 → 按住停在這張、放開播到最後一張。
- ⭐ **每個血統都要填**（作者 2026-12-07 定；做血統時由 AI 填）。每個 attack 動作的製作流程：
  出圖 → **砍掉出手後多餘的幀**（第二拳、第二刀、手放到別處；原圖連 `.meta` 搬到 Assets 外備份）→ **填出手幀**（**一定先砍再填**：砍掉出手幀之前的幀會讓序號錯位；只砍出手幀之後的就沒這問題）→ **量一次攻擊大小**（砍圖會改 attack 全幀的體積中位數，偏差明顯就調 `AttackScale`，PROBLEMS **G29**）→ 重算影子錨點的 attack 列 → `Sync Map Assets`。
- ⭐ **序列圖裡畫了特效（刀光、月牙、火花、光暈…）要處理**（作者 2026-12-08 定，**所有動作的序列圖都適用**，不只 attack）：特效由遊戲自己的特效系統出，畫死在角色圖裡會跟武器特效疊在一起、也會被算進大小正規化與影子錨點。檢查序列圖時看到特效：① **能移除就移除**——`tools/art/attack_release/strip_fx.py`（`island`＝特效跟身體沒黏在一起，只留最大一塊，最乾淨；`lowsat V S`＝白／灰色刀光，從「亮且低飽和」的像素長出整片挖掉，**角色本身也是白／灰色時不能用**），每張都要開它輸出的 `_check.jpg` 看「被挖掉的部分（紅）」有沒有吃到角色或武器；② **移不乾淨就砍掉那張**，出手幀改用下一張；③ 砍了會讓動作斷掉、或整段都是特效 ⇒ **通知作者重繪**。原圖一律先備份到 Assets 外。前例：毛殭第 12 張月牙跟身體分開（island 去掉）、第 11 張月牙黏在爪子上（白毛跟月牙同色，砍掉）；維達爾第 10、12 張白色刀光（lowsat 0.88 0.06＋island，劍保住）。
- ⭐ **換序列圖一定要看角色特徵每一張都在**（2026-12-10，色慾 kiss 第二版整組眼罩不見、AI 只驗動作與大小漏看）：眼罩、髮型、角、服裝配件——把每張的頭部放大排成一張逐張看。動作的驗收重點：第 1 張≈最後一張（回待機不跳）、不轉身不移動、出手那張在前段且清楚、沒有畫進去的特效、大小跟 idle 一致。
- **挑哪一張**：手／武器**伸到最遠**、或特效（刀光、彈丸、火花）**離手**的那一張。工具在 `tools/art/attack_release/`：`attack_contact.py`（逐張接觸表；紅框＝程式建議〔輪廓與站姿的差異第一次到峰值 90%，即舊自動判斷的演算法〕、綠框＝表上的值）、`release_overview.py`（全血統「第 1 張／出手幀／最後一張」總覽，驗收用）。**程式建議只是參考**，「伸手」看的是手／爪本體伸多遠，**背後觸手或武器刀刃揮過去不算**（寄生體 2026-12-08 錯了兩次：第 4～5 張是觸手刀刃，右手伸到最遠是第 6 張）；拿不準就量每張的右緣最遠處。常抓錯的：由上往下劈（鍾馗：舉刀最高時輪廓最大）、整段姿勢都跟 idle 差很多（狼人、石像鬼、饕餮）、幾乎沒動作（克蘇魯）、出手後一直舉著（該隱、墨子）。
- 寫入點：`PlayerAnimator.Setup` 依外型資料夾查表（`BloodlineTable.AttackReleaseFrameOf`）——人類 Base 不經過 `BloodlineSystem.ApplyTo`，所以由 Setup 自己查。格式錯（不是 ≥1 的整數）印警告、當 1。
- 2026-12-07 全部 46 個血統一次填好、22 組砍了多餘的幀，值與砍圖清單見 [PROGRESS.md](PROGRESS.md) 同日條目（數字以表B 為準）。

### `AttackScale`：攻擊動作大小補正（2026-12-07 加，第 36 欄＝索引 35）

- 攻擊動作在自動正規化（attack 體積尺度對齊 idle，[PROBLEMS.md](PROBLEMS.md) **G7**）**之後**再乘的倍率。**留空＝1**；程式夾在 0.3～3。
- 什麼時候填：自動正規化被「身上的大武器」騙到、攻擊時人明顯變大／變小。**縮圖檔沒用**（正規化是比例，圖縮多少程式就放大多少回來），只能填這欄。
- 目前有填：蟲皇（82）`0.95`（2026-12-30 站直號令版：原圖攻擊時比 idle 高約 4%）；毛殭（11）`0.89`（2026-12-08 作者：攻擊比其他動作大——attack 整段蹲低、高度比 idle 矮，體積正規化把它放大 1.122 倍，但原圖身體本來就跟 idle 一樣大〔第 1 張面積 33700 vs idle 33960〕）；旱魃（12）`1.04`（2026-12-07 出手幀制砍掉第二拳後，attack 體積中位數變大 3.8%，補回原本的大小）；維達爾（152）填 `0.89`：idle 扛劍、體積被劍撐大，自動把攻擊放大 1.155 ⇒ 補回讓攻擊時的身體跟 idle 一樣大（[PROBLEMS.md](PROBLEMS.md) **G29**）。
- 寫入點：`PlayerAnimator.ResolveTiles`（`BloodlineTable.AttackScaleOf(外型資料夾)`），Setup 與變身預熱共用。

### `WalkScale`：走路動作大小補正（2026-12-16 加，第 44 欄＝索引 43）

- 同 `AttackScale`、換成 walk：walk 自動對齊 idle 體積**之後**再乘的倍率。**留空＝1**；程式夾在 0.3～3。
- 什麼時候填：idle 與 walk 的**剪影寬窄差很多**（正面張開的肉鞭／翅膀／披風，側身走路時收在背後）⇒ walk 面積小、體積尺度被低估、程式把走路放大，走起來比站著高。**縮圖檔沒用**（同 `AttackScale`）。重出序列圖也只有在新 walk 的剪影寬窄接近 idle 時才有用。
- 目前有填：**太歲（202）`0.92`**（2026-12-16 作者：walk 比 idle 大不少）——原圖身高幾乎一樣（中位 142 對 140），但 walk 側身、肉鞭收起來 √面積 77 對 90 ⇒ 程式放大 1.075 倍、顯示高 1.09 倍；1.09 × 0.92 ≈ 1.00。`seq_measure.py` 印的「顯示」比例**還沒乘這欄**，要自己乘。
- 元嬰期（51）`0.96`（2026-12-23）：同樣是走路側身、剪影變窄，頭部比對約大 5%。
- 寫入點：`PlayerAnimator.ResolveTiles`（`BloodlineTable.WalkScaleOf(外型資料夾)`），Setup 與變身預熱共用。

### `StepFrames`：腳步特效的踏地幀（2026-11-10 加，第 31 欄＝索引 30）

- 走路序列圖裡「腳著地」的幀，**1 起算**、以 `;` 分隔（數字＝檔名編號）。有填 ⇒ `BloodlineTrail`（`Step`／`Ground` 樣式）在動畫**走到**這幾幀時各放一個腳印、左右交替；**留空＝舊做法**（一個循環固定在 `StepPhaseA/B` 25%／75% 放兩個）。
- 目前沒有血統填。曾經：芬里爾（32）舊圖 25 幀跑 6 步填 `4;8;12;16;20;24`（舊做法一圈只放 2 團火，[PROBLEMS.md](PROBLEMS.md) **G22**）；2026-12-22 換新序列圖後量成 `6;11;16;21`，同日作者把火焰腳印整個移除（三階特效改成〈`WolfStyle`：大氅化狼〉），這欄跟著清空。
- 只有 `TrailStyle` 是 `Step`／`Ground` 的血統用得到。換新的走路序列圖時要重新量。格式錯會印警告並退回舊做法。

### `AttackAnimSpeed`：攻擊動畫播放倍率（2026-11-09 加，第 29 欄＝索引 28）

- 只改**動畫**節奏（PlayerAnimator 的 attack 幀率 = `BaseFps` 12 × 倍率），不改武器的實際攻速（那在武器表）。
- 留空／≤0 ＝ 1；夾在 0.1～3。每次套用血統都寫入 `PlayerAnimator.AttackFpsMul`，換回別的血統自動恢復 1。
- ⚠ **2026-12-07 起只影響出手之後（收手）**：舉手（第 1 張 → 出手幀）一律壓縮在 `AttackWindupSeconds` 內，不吃這個倍率。
- 目前只有鍾馗（91）填 **0.6**：他的攻擊是全力由上往下劈的大動作（20 幀），12fps 看起來太急（作者 2026-11-09 回饋）。⏳ 實機再定。

### 舊版三個數值欄已移除

表B 原本有 `MaxHpAdd` / `MoveSpeedMul` / `OutgoingDamageBonusPercent` 三個**會真的生效**的欄位，
那是屬性系統還沒有時的權宜概念。2026-08-18 加入五屬性時一併移除，理由是「行走速度 vs MoveSpeedMul」
概念重疊，留著會在真正的屬性系統做好時變成兩套來源打架。
連帶也解掉了一個既有 bug：`ReviveFull()` 會呼叫 `CombatStats.Init()` 把最大生命打回 Inspector 基礎值，
而 `BloodlineSystem` 因為 `_appliedId` 沒變不會重套 → **死一次回廣場後血統的 HP 修正就消失**。
現在血統不碰數值，這個坑自然不存在；未來接屬性系統時要記得這件事。

---

### 主角立繪驗證（2026-11-25 起每個新血統必做）

> **規格本體＝[CHARACTER_ART_SPEC.md](art_direction/CHARACTER_ART_SPEC.md) §2.0（2026-11-25 窄版／寬版統一重寫）**：對齊線、畫面上看得到哪裡、作者螢幕的可見頂、框外規則都在那裡；本節只講「怎麼驗」。
> ⚠ **框外露出是正常的**（翅膀、尾巴、腳都可以），**不是**問題——以前這裡寫的「腰線以下手腳不能露出對話框」是 AI 誤會、作者從沒定過（PROBLEMS **G27**）。

**為什麼要這一節**：主角立繪會出現在**兩個排法完全不同的地方**，只驗一個就會漏另一個——
- **對話框**（`TalkPanel` 腰部以上排法）：頭頂線 → 畫面 975／1080、腰線 → 對話框上緣、身體中心線 → 畫面中心 ±500，右側立繪水平鏡像。
- **血統轉換面板**（`BloodlineIntroPanel` 規格路徑）：頭頂線 → 框頂下 165、腹部線 → 立繪底線，**只露出框內黑底中心線附近一條窄窗**（直式約 ±160、寬版約 ±105 畫布 px）。

2026-11-24～25 機偶暴君（無臉的巨大木頭機器人，寬版）就是這樣連錯兩次：原圖照「腳貼底、畫滿畫布」交件 → 轉換面板只看得到胸口一塊木頭；第一次修只模擬了轉換面板、把面罩當眼睛對眼線 → 對話框裡煙囪伸出頭頂線被作者的寬螢幕切掉、整隻像立牌。**兩邊都模擬、六張表情都看**才算數。

**步驟**（repo 根目錄 `DipanProj/` 跑；一次可以丟整個系列三階）：

```
python3 tools/art/art_remake/tools/check_bloodline_portraits.py <系列Key>/<階1> <系列Key>/<階2> <系列Key>/<階3>
```

1. **看終端機**：`FAIL` 一定要修（畫布不是 1024×1536／1536×1024、缺表情、內容底端沒蓋過腰線＝人浮在對話框上、**腳懸空**＝框外看得到下半身但最低點沒貼畫布底、轉換面板可見窗幾乎是空的）。`WARN` 是「要人判斷」，**每一條都要對著圖確認**，不能略過：
   - 「內容頂端高過作者螢幕可見頂 1041」（sheet 上的橘線）：高出去的只能是**頭髮尖、角、耳、蒸汽**；**身體**（頭、煙囪、帽子、舉高的拳頭）＝不合格。
   - 「長版內容碰到畫布左／右邊」：長版畫布左右邊落在畫面 ±831，看得到那條切邊——四周留白 ≥ 64，太寬就改寬版（要作者同意）。
   - 「轉換面板頭部右緣超出可見窗」：看臉有沒有被裁。
   - 「六張表情內容框不一致」：人形角色要修（CHARACTER_ART_SPEC §2.5）；非人形大動作表情看臉有沒有跳。
2. **打開 `TempImage/portrait_check/<系列>_<角色>.jpg` 用眼睛看**（工具抓不到「臉在哪」，這步不能省）。左邊 6 格＝六種表情的對話框（每格左右各放一次，右邊是鏡像），右邊＝轉換面板（normal）。逐項打勾：
   - [ ] **轉換面板看得到臉**（不是只有一塊身體／衣服／背景）、臉沒被左右裁掉、人到腰部。
   - [ ] **對話框切在腰**（規格：腰線 800／寬版 533＝對話框上緣），**不是膝蓋、不是腳踝**——看得到大腿以下＝人太小，整組放大。
   - [ ] **對話框頂端沒有身體超過橘線**（作者螢幕可見頂 1041；紅線＝頭頂線 975 只是參考）。
   - [ ] **框外看得到的部分是完整的**：腳站在畫面底（沒懸空）、沒有被切成直線或淡掉一塊。
   - [ ] **六張的頭／臉位置一致**，換表情時不會跳。
   - [ ] 跟同系列另外兩階**大小差不多**（不會一階特別大、一階特別小）。
3. **改圖**：不合格就修圖、不改程式（作者定的規則）。一律用 **`tools/art/art_remake/tools/fit_talk_portrait.py`** 重排（`--wide`／`--tall`；六張共用 normal 的倍率：最高點＝頭頂線、最低點＝畫布底；每張腳貼底；臉偏就 `--cx` 整組水平平移）。**不要**為了「腰對腰線」把人縮小（腳會懸空），**不要**切掉或淡掉框外的部分。改完**重跑步驟 1～2**。想先驗再覆蓋：候選圖放 `TempImage/<任務>/talk/<系列>/<角色>/`，跑工具時加 `TALK=TempImage/<任務>/talk`。
4. **實機**：Sync Map Assets 後，① 換成該血統，到「測試說話npc」（見下一節）把六句對話看完；② 喝藥從前一階轉換到這一階（第一階從 Base 轉），看血統轉換面板。工具的數字是照程式抄的，**實機才是最後一關**。

參數同步：工具裡的排版常數抄自 `TalkPanel`（`WaistUp*`、`BgW/BgH/DisplayWidth/BottomMargin`）與 `BloodlineIntroPanel`（`SpecHeadFromFrameTop`、`PortraitClip*`…）。**改了這兩個面板的版面參數，要同步改工具**（檔頭有列）。

### 新血統素材的實機檢查（2026-11-11）

加完一個血統後，兩個工具可以一輪看完它的所有素材（都依**主角目前血統**，先把主角換成要測的血統）：

- **立繪**：`Maps/Future/Future_Arena.dipanmap` 的「測試說話npc」（DramaTable 89 → DramaTalkTable 群組 86）——6 句對話依序輪播 `Actor_Normal/Happy/Angry/Cry/Fear/Hurt`，主角放右側（會被鏡像）。日後若加第 7 種情緒，要在群組 86 補一句。
- **序列圖動作**：作弊面板（**L**）→「動作」分頁，idle／walk／attack／dead 四顆互斥開關，開一顆主角就一直輪播那個動作（關掉面板觀看；再按亮著的那顆＝全關，玩家用 WASD 移動或真的攻擊出去也會自動關）。dead／attack 播完停 0.6 秒再重播，attack 播**全部幀**；預覽 dead 時影子用 dead 錨點、身上血統特效關閉，跟真的倒地一樣，可順便驗影子錨點。實作：`PlayerAnimator.PreviewState`（static，換血統持續生效、真死會自動關掉、不存檔）；自動關由 `PlayerController` 呼叫 `PlayerAnimator.EndPreview()`——看玩家輸入 `_moveInput` 不看速度（被擊退不算），攻擊看 `TriggerAttackPose`（真的發射成功才算）。

### 蟄伏：idle 一陣子後的特殊動作（2026-12-16，太歲第一個用）

站著不動、沒在攻擊滿 `PlayerController.DormantIdleSeconds`（Inspector **Dormant Idle Seconds**，作者定 5 秒，≤0＝關閉）就播。太歲＝六條肉鞭往前包住自己 → 漩渦收束 → 變成蠕動的肉球。

- **啟用＝放圖，不用填表**：`SequenceImage/<SpriteFolder>/` 底下有 `dormant_in`（進入，播一次）＋`dormant_loop`（循環）就有；`dormant_burst`（解除時的爆開，選配）沒有就不噴。
- **⚠ 三組圖都要離線對齊在 idle 的畫布上**（腳底、中心對 idle 第 1 幀；`dormant_in` 開頭幾張跟 idle 第 1 張**線性混合**過去——縮放要用身體比對、過渡不能用「疊上去」的合成，否則會「瞬間縮一下」，見 PROBLEMS **G32**）。遊戲裡三組一律用 **idle 的顯示縮放與 pivot**（`PlayerSpriteLibrary.PivotStateOf`），**不做** walk／attack 那種體積正規化——變身過程體積一直在變，正規化必錯；pivot 各算各的會讓肉球在體型≠1 時上下錯位。
- **流程**（`PlayerAnimator`，`State.Dormant`）：`RequestDormant` 只是預約，等 idle 循環回到第 1 張才接 `dormant_in`（所以實際是 5～7 秒）；播完接 `dormant_loop` 無限循環。蟄伏中 `HandleVisuals` 每幀塞的 Idle 忽略；**走路／攻擊（`BeginWindup`／`EnterRelease`）／死亡＝立刻解除**、切到要的動作（操作零延遲，作者定），已縮成線團（`dormant_in` 進度 ≥ 55%）或肉球時在原位噴 `dormant_burst`（獨立物件 `PlayerDormantBurst`，抄玩家位置／翻面／材質 MPB、排序 +1，播完自毀）。被擊退產生速度＝走路＝也會解除。過場（`CutsceneDirector.IsPlaying`）、主角被藏起來、姿勢表演（倒下／爬起，喝藥變身）、動作預覽、換血統＝靜默解除。介面擋輸入／被控制／教學鎖移動時**不計時**（已經是肉球就維持）。
- **幾何與特效**：`CurrentGeomState`＝`Dormant`，可見幾何量 `dormant_loop` 第一幀（肉球）；`BodyFxVisible` 白名單不含它 ⇒ 身上的血統特效全程關。影子：表只填 `dormant_loop` 一列，`dormant_in` 期間程式在 idle 錨點 ↔ 肉球錨點之間漸變。
- **被打＝解除**（2026-12-20 作者：所有蟄伏血統都適用，太歲也是）：`PlayerController.TakeDamage` 過了無敵判定就 `CancelDormant(burst: true)`、idle 計時歸零（狀態 DoT 的一跳不算）。
- **自動醒來（選配，2026-12-20 該隱化血第一個用）**：表B 第 47 欄 `DormantHoldSeconds`（索引 46）＞0 ⇒ `dormant_loop` 播滿這麼多秒就醒：有 `dormant_out` 圖＝播完它（通常是 `dormant_in` 倒播）再回 idle，沒有＝直接回 idle；醒來不噴。蟄伏中（含醒來過場）`TickDormant` 把 idle 計時歸零，所以回到 idle 後**再站滿 5 秒又蟄伏一次**。留空＝一直蟄伏到玩家動或被打（太歲）。`dormant_out` 一樣對齊 idle 畫布；醒來途中影子也在兩個錨點間漸變（`PlayerAnimator.DormantAmount`：進入 0→1、循環 1、醒來 1→0，血泊之類的地面特效也讀它）。
- **噴不噴的門檻**：沒有 `dormant_out` 的（太歲）進度 ≥ 55% 才噴；**有 `dormant_out` 的（化血類）≥ 10% 就噴**（頭頂一開始化成血滴就算化了，作者：化到一半被打斷＝瞬間噴血恢復人形）。
- **作弊面板「動作」分頁沒有蟄伏的預覽鍵**（站 5 秒就能看）。
- 該隱「化血」怎麼做的（作者從「沉入血泊／化為血雨」兩個方向選 **B 化為血雨**）：由頭頂往下以雜訊侵蝕、邊緣暗紅光、碎掉的像素變血滴落下；`dormant_out`＝倒播（血滴往上飛回拼成人形）；`dormant_loop` **幾乎全透明**（腳下一個 alpha 12/255 的淡橢圓，只為了過可見門檻、讓幾何量得到；第一版畫了暗紅小鼓包，實機看起來是血池上一塊異色，已拿掉——地上那灘血全由 `BloodPoolStyle` 畫）；`dormant_burst`＝往外噴的血點。全部程式烘：`tools/art/bloodline_Bloodborn/fx/bake_cain_dormant.py`（用 `melt2_sim.py` 的 `rain_seq`），成品先在 `TempImage/remake_Cain/dormant_bake/`。影子表 `dormant_loop` 一列的 Y 手填成跟 idle 同一條地線（auto 會低 7px，化血時血泊會跟著往下滑）。
- 太歲這套怎麼做的（AutoSprite 變身合圖＋另一張肉球合圖，兩顆球長得不一樣 ⇒ 漩渦轉場；後半段整個人往上飄 14px 要逐格拉回地面；肉球在換圖時下沉 10px 貼地）：PROGRESS 2026-12-16〈太歲蟄伏〉，烘焙腳本 `TempImage/bloodline_Fleshborn/trans/bake_dormant.py`／`bake_burst.py`。

## 3. 道具

`ItemTable.csv` 用**兩個互斥的欄位**區分兩種藥劑（新增的 `BloodlineUpgrade` 是第 18 欄 / index 17）：

| 欄位 | 意義 |
|---|---|
| `BloodlineID` | **系列起始藥劑**：指到 BloodlineTable 的 Id。**指哪一階都可以**——第一階＝一般的選系列藥劑；第 2／3 階＝**直達藥劑**，跳過前面階段一口變成那一階（2026-09-10 起） |
| `BloodlineUpgrade` | **進階藥劑**：目標階數（2 = 中階、3 = 高階）。不指定血統，實際變成什麼由表A 決定 |

目前四十四瓶（42 瓶系列藥劑＋2 瓶進階藥劑）。

**ID 編號規則（2026-11-10 改版，作者要求；血統系列預計 20～50 個）：系列藥劑 ID ＝ `3000 + 血統 Id`**
（血統 Id＝`SeriesId×10 + 階−1`，見表A）。所以藥劑 ID 去掉最前面的 3 就是它給的血統 Id。

- 每個系列佔一個十位段：`3SS0` 第一階、`3SS1` 第二階直達、`3SS2` 第三階直達（SS＝系列序）。末位 3～9 保留，給同系列日後的特殊藥劑。
- 容量到第 99 個系列（3990～3992）。例：第 10 系列＝3100／3101／3102，第 50 系列＝3500／3501／3502。
- `310`／`311` 是兩瓶全系列通用的進階藥劑，**維持原號**（不屬於任何系列，不套這條規則）。
- ItemTable 的 ID 段落：1～99 武器、1xx 雜物／劇本、2xx 回復藥、310／311 進階藥劑、4xx 能力珠、5xx 護符、900 GM、**3000～3999 系列血統藥劑**。
- ⚠ **舊號 301～309／321～329／331～339 已全部廢除**（2026-11-10 改號）：同步改了 ItemTable、`BaseBloodRoll.csv`、`DropTable.csv`（血狂之爭兩隻頭目必掉）、血狂之爭 `BloodFang_InitialScene` 的兩個 `giveItem`（編輯器＋主遊戲 GameAssets＋StreamingAssets 三份）。**沒寫存檔遷移**（作者說存檔現在不重要）：改號前的舊存檔若背包裡有血統藥劑，讀檔會找不到那個道具。程式沒有任何地方寫死藥劑 ID。PROGRESS／archive 裡的歷史條目仍是舊號，查歷史時對照：舊 `30k`→`3k0`、`32k`→`3k1`、`33k`→`3k2`（k＝系列序）。

| 系列 | 第一階 | 第二階直達 | 第三階直達 |
|---|---|---|---|
| 殭屍 | 3010 1階殭屍血統藥劑 `=10` | 3011 2階殭屍血統藥劑 `=11` | 3012 3階殭屍血統藥劑 `=12` |
| 血族 | 3020 1階血族血統藥劑 `=20` | 3021 2階血族血統藥劑 `=21` | 3022 3階血族血統藥劑 `=22` |
| 狂族 | 3030 1階狂族血統藥劑 `=30` | 3031 2階狂族血統藥劑 `=31` | 3032 3階狂族血統藥劑 `=32` |
| 土裔 | 3040 1階土裔血統藥劑 `=40` | 3041 2階土裔血統藥劑 `=41` | 3042 3階土裔血統藥劑 `=42` |
| 靈根 | 3050 1階靈根血統藥劑 `=50` | 3051 2階靈根血統藥劑 `=51` | 3052 3階靈根血統藥劑 `=52` |
| 雲龍 | 3060 1階雲龍血統藥劑 `=60` | 3061 2階雲龍血統藥劑 `=61` | 3062 3階雲龍血統藥劑 `=62` |
| 熾龍 | 3070 1階熾龍血統藥劑 `=70` | 3071 2階熾龍血統藥劑 `=71` | 3072 3階熾龍血統藥劑 `=72` |
| 蟲族 | 3080 1階蟲族血統藥劑 `=80` | 3081 2階蟲族血統藥劑 `=81` | 3082 3階蟲族血統藥劑 `=82` |
| 萬魂 | 3090 1階萬魂血統藥劑 `=90` | 3091 2階萬魂血統藥劑 `=91` | 3092 3階萬魂血統藥劑 `=92` |
| 青丘 | 3100 1階青丘血統藥劑 `=100` | 3101 2階青丘血統藥劑 `=101` | 3102 3階青丘血統藥劑 `=102` |
| 天使 | 3110 1階天使血統藥劑 `=110` | 3111 2階天使血統藥劑 `=111` | 3112 3階天使血統藥劑 `=112` |
| 暴食 | 3120 1階暴食血統藥劑 `=120` | 3121 2階暴食血統藥劑 `=121` | 3122 3階暴食血統藥劑 `=122` |
| 機甲 | 3130 1階機甲血統藥劑 `=130` | 3131 2階機甲血統藥劑 `=131` | 3132 3階機甲血統藥劑 `=132` |
| 古神 | 3140 1階古神血統藥劑 `=140` | 3141 2階古神血統藥劑 `=141` | 3142 3階古神血統藥劑 `=142` |

> **命名與文案的規矩**（2026-09-10 作者拍板）：
> - **名稱寫「幾階＋系列」，不寫會變成什麼**：`<階>階<系列>藥劑`（例「2階殭屍血統藥劑」）。
>   系列名照表A 的 `DisplayName`。**不要用階段的血統名當藥劑名**（「血統藥劑・毛殭」那種寫法已作廢）。
> - **`TipStats` 只放形貌描述，不點名、不贅述**：「體生白毛，刀槍不入」——一句話帶過變化後的樣子，
>   讓玩家知道會變強、但不知道會變成誰。`TipLore` 同理，不寫血統名也不寫典故名。
>   **不要加「喝下後，」這種開頭，也不要在後面補「本世不可更改系列」**——喝的時候確認視窗本來就會講，
>   tip 裡再寫一次是贅字（2026-09-10 作者拿掉）。
> - **懸念保留到喝下去為止**：確認視窗用的是 `data.Name`（＝藥劑名，不洩漏），
>   而 `DoneText`（「血脈已定：{0}」）與立繪揭示面板用的是 `def.DisplayName`（＝真正的血統名）——
>   **揭曉點剛好落在變身演出結束的那一刻**，這是既有流程自然給的，不用特別做。

| ID | 名稱 | 欄位 | 取得 |
|---|---|---|---|
| 3SS0（3010～3090） | 各系列第一階（`<1>階<系列>藥劑`） | `BloodlineID`＝該系列 Stage1Id | 血統祭壇（`BaseBloodRoll.csv`，300 元、不連抽，十瓶權重都是 10） |
| 3SS1 / 3SS2 | 第二／三階直達（`<2\|3>階<系列>藥劑`） | `BloodlineID`＝該階的血統 Id | ⏳ **還沒放進任何池**（等作者決定投放方式，見 §8） |
| 310 | 血統進階藥劑・中階 | `BloodlineUpgrade=2` | 道具祭壇（`BaseItemRoll.csv`，權重 3） |
| 311 | 血統進階藥劑・高階 | `BloodlineUpgrade=3` | 道具祭壇（`BaseItemRoll.csv`，權重 1） |

### 背包圖示：成品瓶 ＋ 右下角階級角標（2026-09-14 定；`ItemIcons` 有開關）

icon 都在 `Resources/UI/Icons/Items/positions/bloodline/`，由唯一繪製入口 `Scripts/UI/ItemIcons.cs` 疊出來。
**瓶身有兩種畫法，用 `ItemIcons.BloodlineUseLogoOverlay` 這個常數切換**（作者實機比過再決定留哪個）：

| 畫法 | 開關 | 底層 | 中層 |
|---|---|---|---|
| **成品瓶（現行）** | `false` | `bloodline_<系列Key>` ——一個系列一張畫好的瓶子 | 無 |
| 共用瓶＋圖騰 | `true` | `bloodline_BaseBottle` | `bloodline_Logo_<系列Key>`（白色圖騰，內容寬 ＝ icon 長邊 **38%**、中心低 **7.5%**） |

**兩種畫法都會畫右下角的階級角標**，差別只在瓶身：

| 層 | 素材 | ArtSpec（量自素材，換圖要重量） |
|---|---|---|
| 上 | `inventoryPanel_ItemLv<1\|2\|3>`（Ⅰ／Ⅱ／Ⅲ 角標） | 內容寬 ＝ **32%**，中心在 **(+34%, −31%)** ＝右下角 |

圖騰那條路徑為什麼要往下偏：共用血瓶的方形玻璃量出來是 y 212~429（500 基準），中心比畫布中心低 7.5%；
對齊畫布的話圖騰會浮在液體上緣。角標圖在 `Resources/UI/InventoryPanel/`（與格子 UI 同一批素材）。

⚠ **兩套畫法不要長期並存**：決定之後把開關與沒選上的那條路徑一起刪掉——
留成品瓶就刪 `bloodline_BaseBottle` 與七張 `bloodline_Logo_*`；留疊圖就刪七張成品瓶。

**系列與階數不另存欄位**（兩種畫法共用同一套查表，所以檔名都是用系列 `Key` 組的、切換不必改 CSV）：
`ItemIcons.TryBloodlineArt` 拿 `ItemTable` 的 `BloodlineID` 丟給
`BloodlineSeriesTable.TryLocate` 反查（表A 是「系列 ↔ 階段」的唯一真相，這裡再存一份就會打架），
拿到的 `series.Key`（`Jiangshi`／`Blazeborn`…）**刻意就是 logo 的檔名**，`stage` 就是星星級數。
⇒ **加新系列不必改任何程式**：表A 加一列、丟一張 `bloodline_Logo_<Key>.png` 進去，圖就出來了。
查不到系列（表沒填好）會自動退回該列 CSV 的 `IconPath`，畫面不會開天窗。

⚠ **疊圖的縮放一律以「不透明內容」換算**（`IconFit.ContentPx`），不是以畫布：
七張 logo 的畫布與留白都不同（多數 1254×1254、內容佔 96%，`SpiritRoot` 卻是 500×500、佔 82%），
角標三張也一樣，照畫布縮就會大小不一。這也是為什麼**不能**直接呼叫 `IconFit.Fit` 去擺疊圖——
它會把第一次的 `sizeDelta` 記成基準框，而這裡的基準框會隨底圖正規化後的 rect 改變。

二十四列的 `IconPath` 目前填的是 `bloodline_BaseBottle`（程式不讀它、一律走 `ItemIcons` 用 `Key` 組檔名）。
**選定成品瓶之後，這 21 列應該改回各自的 `bloodline_<系列Key>`**，讓「漏走唯一入口」時也畫得出正確的瓶子。

**兩瓶進階藥劑（310／311）不走這條路**：它們不屬於任何系列（全系列通用、`IsBloodlineUpgrade`），
維持自己的成品圖 `bloodline_lvup_middle`／`bloodline_lvup_high`，也不畫星星。

> **直達藥劑為什麼不用改程式**：`PlanStarter` 只做兩件事——查 `BloodlineID` 在不在表B、以及本世是否已定型；
> **它從來沒有檢查「必須是第一階」**（第一階只是填表的慣例，不是規則）。所以「指到第 3 階的起始藥劑」
> 天生就是合法的，語意剛好就是「跳過前面直接變成那一階」。
>
> ⚠ **喝完直達藥劑之後仍然要逐階**：喝了 3011（毛殭，第 2 階）的人，`PlanUpgrade` 查到目前是第 2 階，
> 再喝 310（中階）會被擋（「已在此之上」），喝 311（高階）才過。這是既有規則自然延伸出來的，沒有特例。

**為什麼進階藥劑放道具池不放血統池**：血統池賣的是「選一個系列」（一世一次的重大決定），
進階是之後的成長消耗品，兩件事分開。高階刻意比中階稀有——血統必須逐階喝，抽到高階但還在第一階
是會卡著的，別讓它太常出現。

`ItemData` 的三個判斷：`IsBloodlineStarter`（有 BloodlineID）、`IsBloodlineUpgrade`（有 BloodlineUpgrade）、
`IsBloodline`（前兩者任一，UI 用這個決定要不要走喝藥流程）。

---

> ⚠ **喝的方式只有一種：在背包裡對藥劑按滑鼠右鍵**（會先跳確認視窗）。
> **左鍵完全沒有動作**——2026-08-19 之前左鍵也會喝，那是誤點就定終身的地雷，已移除。
> 全遊戲的「左鍵搬移／右鍵使用」鐵則見 [INVENTORY.md](INVENTORY.md)，
> 使用的唯一入口是 `Inventory/ItemUse.cs`（血統只是它的其中一個分支）。

---

## 4. 程式結構

```
BloodlineSeriesTable.cs   表A + 反查索引（血統 Id → 系列/階段）
BloodlineTable.cs         表B（外型 + 體型倍率 + 五屬性）
BloodlineSystem.cs        執行期系統：查詢、Plan/TryDrink、套用外型與體型
BloodlineTransformFx.cs   變身演出（§5）＋ 協程宿主 BloodlineTransformFxRunner
GachaTableProvider.cs     兩張表的 TextAsset 由它持有（場景 GameManagers 上）
```

### 唯一入口：`Plan` → `TryDrink`

UI **刻意不懂任何血統規則**。`InventoryPanel` 只做三件事，全部的判斷都在 `BloodlineSystem`：

```csharp
var plan = BloodlineSystem.Plan(itemId);   // 不改變任何狀態
if (!plan.Ok) { AlertPanel.Toast(plan.Reason); return; }   // ← 右鍵當下就擋下並說明
ConfirmPopup.Show(plan.ConfirmText, () => {
    BloodlineSystem.TryDrink(itemId, out string message);   // 成功/失敗的訊息都由它給
    AlertPanel.Toast(message);
});
```

`DrinkPlan` 帶四樣東西：`Ok` / `Reason`（不能喝的說明）/ `ConfirmText` / `DoneText`。
以後改規則、加系列、改文案都只動 `BloodlineSystem`，UI 一行不用改。

> ⚠ **`TryDrink` 內部會自己重新 `Plan` 一次**，不信任 UI 幾秒前算好的結果——
> 確認視窗開著的期間狀態可能變了（東西被搬進倉庫、被別的路徑喝掉）。
> 也因此 **`TryDrink` 的 `out string message` 由它負責填**，呼叫端直接 Toast 就好，
> **不要自己記住文案**——那份會過期。

> ⚠ **成功時刻意不跳 Toast**（2026-09-10 作者要求移除「血脈已定：xxx」）：喝完緊接著就是
> 變身演出 ＋ 立繪揭示面板，那個面板整整四秒都在講「你變成什麼了」，再跳一則 Toast 是重複、
> 而且會壓在演出上面。實作是讓 `TryDrink` **成功時把 message 填成空字串**——
> 照 `ItemUse` 既有的約定「message 為空 ＝ 這次使用不需要對玩家說話」（回血藥本來就是這樣），
> 所以三個呼叫端一行都不用改。
> `DrinkPlan.DoneText` 仍然算出來、語言表 2013/2014 也還在，只是目前沒有人顯示它；要恢復就在呼叫端 Toast 它。
>
> ⚠ **失敗的訊息一定要留**——「不能喝的時候要在按鍵當下就擋下並說明理由」是明確要求的體驗（見下）。

> ⚠ **不能喝的時候一定要在按鍵當下就擋下並說明理由**，不要先跳確認視窗、按完才發現沒反應。
> 這是明確要求的體驗，`Plan` 的 `Reason` 就是為此存在。

### 收斂式套用

`BloodlineSystem` 是常駐單例、自動生成、零接線，每幀比對「存檔裡的血統」與「已套用的血統」，
不一致才動作——所以不管存檔載入、換圖、玩家物件重建的順序如何，最後都會收斂到正確狀態。

`ApplyTo()` 做兩件事：**必要時 `pc.SetBloodline(def.SpriteFolder, def.BodyScale)`**，
然後 **`pc.SetMoveSpeed(def.WalkSpeed)`**（留空／≤0 就跳過）。其餘四個屬性刻意什麼都不做（見開頭的警告）；
技能只印一則 log（技能系統不存在）。

> ⚠ **換速度一定要走 `PlayerController.SetMoveSpeed()`，不能直接寫 `pc.MoveSpeed`。**
> 「正常走 ＝ 走路動畫 1 倍速」的基準有**兩份**，都是初始化時抄走 `MoveSpeed` 的：
> `PlayerAnimator.ReferenceSpeed`（路線 B 的逐格動畫）與 `AnimatorSpeedByVelocity.ReferenceSpeed`
> （舊 Animator 那條，目前停用但元件還在）。只改速度不改基準 ⇒ 速度兩倍、走路動畫也跟著播兩倍速。
> `SetMoveSpeed` 刻意**不重跑** `PlayerAnimator.Setup`——那支會重載圖、重算縮放並把 sprite 打回 idle 第 0 幀，
> 在變身演出正趴著的時候呼叫就是 §5 的坑 2。基準是 public 欄位，直接設就好。

> 🧯 **接魔力／體力之前要先解掉一個坑**：`ReviveFull()` 會呼叫 `CombatStats.Init()`
> 把血魔上限打回 Inspector 基礎值，而 `BloodlineSystem` 因為 `_appliedId` 沒變不會重套
> ⇒ **死一次回廣場，血統的上限修正就消失**。舊版血統加 HP 就是死在這裡（見下方「舊版三個數值欄已移除」）。

> ⚠ 「必要時」的判斷**必須同時比對外型資料夾與體型倍率**
> （`pc.Bloodline != def.SpriteFolder || !Mathf.Approximately(pc.BodyScale, def.BodyScale)`）。
> 只比資料夾名的話，調完 CSV 的 `BodyScale` 重新載入會發現沒反應。

### 作弊變身（作弊面板「血統」分頁，2026-12-08）

測血統用：按 **L** 開作弊面板 →「血統」分頁 → 下拉選任一血統（人類＋每個系列 1~3 階，清單打開時才從表A／表B 現讀，加新系列不用改程式）→「變身」。
**無視血統規則（不必逐階、不會定型）、不播變身演出、不寫存檔**，可以一直換；「還原」＝回到存檔的本世血統。

- 實作＝`BloodlineSystem.SetCheatOverride(id)`／`ClearCheatOverride()`，跟夢境覆寫同一種做法（在收斂式系統上疊一層），**優先序 作弊 ＞ 夢境 ＞ 存檔**。
  因為疊在 `CurrentBloodlineId` 這一層，外型／體型／走速／攻擊倍率／出手幀／神格特效，以及讀 `CurrentBloodlineId` 的
  **血統自帶效果（狀態效果、被動武器）與出現條件（`AppearCondition`）全部跟著作弊血統走**——測的就是真的那一套。
- **喝藥劑的規則不吃這一層**：`Plan` 改用 `RuleBloodlineId`（＝`CurrentBloodlineId` 扣掉作弊、夢境照算），
  所以作弊變身不會讓角色「已定型」，進階藥劑也不會沿著作弊血統的系列走。
- 作弊變身中**真的喝了血統藥劑** ⇒ `TryDrink` 自動解除作弊（不然下一幀收斂又把外型打回作弊血統）；變身演出從畫面上正頂著的外型開始。
- static、不存檔：換圖、死亡回廣場都保留，**重新進 Play 就沒了**。
- 選「人類（主角原型）」＝把外型覆寫成主角原本的樣子（存檔是別的血統時也一樣）；「還原」＝取消覆寫。存檔還沒選血統時兩者看起來一樣。

### 存檔

血統存在 `progress.flags["血統"]`，值 = 血統 Id 的字串（用 `SaveManager.GetFlagValue` 讀，不是 `GetFlag`）。

**刻意放周目層而不是 `lifetimeFlags`**：`ReincarnateInPlace` 會整個換掉 `progress`，
所以輪迴後自動回到人類，**不需要任何額外的重置程式碼**。存檔格式零改動。

**舊存檔救生艇**：存的血統 Id 在表B 找不到時（血統表刪過列——2026-08-18 移除了野魂 2／幽靈 3），
`CurrentBloodlineId` 與 `IsFixedThisCycle` 一律**當成未定型**，玩家可以重新選一次。
若照實回報「已定型成一個不存在的血統」，起始藥劑會被擋（而且訊息會變成自相矛盾的「你的血脈已定為『人類』」）、
進階藥劑也會被擋（找不到所屬系列），本世血統徹底卡死只能靠輪迴。

---

## 5. 變身表演（世界演出 → 立繪揭示）

喝下藥劑之後是**兩段接力的表演**，中間沒有間隙：

1. **世界演出**（`BloodlineTransformFx.Play()`）：倒下 → 身體冒出血球包住全身、洶湧 →（球裡換外型）→ 血球縮回消失 → 爬起。約 8 秒。
2. **立繪揭示**（`BloodlineIntroPanel`）：舊立繪斑駁剝落 → 新立繪浮現 ＋ 血統名。約 4 秒。

> 2026-12-11 前，中間那段是「天雷＋白閃＋煙塵＋環繞電弧」（作者要求換掉，倒下／爬起／立繪面板不動）。
> 舊版的時間軸、素材與雷柱素材取捨的實測紀錄原文封存在 [archive/BLOODLINE_TRANSFORM_LIGHTNING.md](archive/BLOODLINE_TRANSFORM_LIGHTNING.md)；
> 舊素材（`TransformLightning`、VfxTable 30／31）都還在、沒刪。

`BloodlineTransformFx.Play()` → 自建一個協程宿主 `BloodlineTransformFxRunner`（照 `LevelExitManjiController` 的樣板，跑完自毀）。

### ⚠ 全程遊戲是暫停的（`timeScale = 0`）

**這是刻意的，而且是整段表演最重要的一個前提。** 表演期間玩家被鎖住不能閃避，
不凍住世界的話怪物會照打、玩家可能在變身途中被打死（那會變成「屍體爬起來」，
而且死亡流程和演出的輸入鎖會打架）。

代價是**每一個計時器都必須換成 unscaled**。漏掉任何一項，那一項就會整段凍在第一格：

| 元件 | 開關 |
|---|---|
| 玩家倒下／趴地／爬起 | `PlayerAnimator.UnscaledPose`（只影響姿勢表演，走路待機仍吃 `Time.deltaTime`） |
| 血球（含殘紅） | `BloodSphereFx.Unscaled` |
| 演出協程的等待 | `BloodlineTransformFxRunner.Wait()`（直接寫死 unscaled） |
| 立繪面板 | 整支面板本來就全 unscaled（同 `BossIntroPanel` 慣例） |
| 螢幕震動 | **本來就是 unscaled**，不用動 |

這幾個 `Unscaled` 旗標**預設都是 false**，所以其他地方用到這些元件時行為完全沒變。

> 2026-08-19 之前是反過來的：`SetExternalHold` 的 pause 傳 `false`、全部吃 `Time.deltaTime`。
> 那時的註解會告訴你「pause 必須是 false」——那句話現在是錯的，見 [PROBLEMS.md](PROBLEMS.md) **D15**。

### 橫跨兩段的輸入鎖

世界演出與立繪面板**各自也會鎖自己那一段**，但真正保證「中間不會有一幀鬆手」的是
`BloodlineSystem` 掛的具名 hold `"BloodlinePerformance"`——從 `TryDrink` 成功的那一刻，
一路壓到立繪面板淡出結束為止。

為什麼需要這一層：世界演出的 `finally` 是**先 `ReleaseHold()` 再回呼**，而面板要延一幀才開得起來
（避免 `OnClose` 重入，見 PROBLEMS D8）。中間那一兩幀若沒人壓著，`timeScale` 會彈回 1、
玩家可動、怪物動一下——會看得出來卡一格。

### 時間軸：世界演出（約 8 秒）

| 時間 | 事件 |
|---|---|
| 0.00s | 關掉所有面板 → 掛輸入鎖 **＋ 暫停遊戲**（之後全程 unscaled 計時） |
| 0.00s | 玩家 `dead` **正向**播放，倒下（25 幀 @12fps ≈ 2.08s；人大多在第 3～10 幀就趴定，後面是靜止幀） |
| 0.83s | **倒下播到 40%**（`SphereStartAtFall`）：血球從趴著的身體中心冒出——先是一顆小血珠（跟著心跳鼓動）約 0.5s，再長大包住全身約 0.9s（稍微超過再縮回來） |
| 2.23s | 開始洶湧（漸強 0.9s） |
| 2.83s | **換成新血統，仍趴著**（血球完全不透明，看不到；倒下還沒播完的話等播完才換。新外型的序列圖與揭示面板立繪在 0.00s 起就由 `BloodlineSystem.PrewarmTransform` 分幀預熱，見 PROBLEMS E47） |
| 3.13s | 洶湧高峰 **1.7s**：輪廓沸騰鼓包、血滴甩出拉絲再融回去、心跳鼓脹、畫面輕微震動 |
| 4.83s | 平復 0.7s |
| 5.53s | 血球 0.3s 內急縮回身體中心，最後紅光一閃；露出新外型 |
| 5.98s | 停 0.15s 後倒播 `dead`，爬起來 ≈ 2.08s |
| 8.06s | 世界演出結束 → **交棒給立繪揭示面板**（暫停不解除） |

> 2026-12-11 同日實機回饋後改過一輪（第一版：倒下播完才冒、小血珠一閃而過、高峰 0.7s、身上帶殘紅）：
> 作者回報「趴下後大約 1 秒才有血球，沒看到小顆血球」→ 量 dead 序列圖發現人在 40% 前就趴定，改成倒到 40% 就冒、冒出改兩段；
> 「最激烈的時候加 1 秒」→ 高峰 0.7→1.7s；殘紅見下面〈血球〉。

倒下／爬起的速率與前後空拍是 `BloodlineTransformFxRunner` 檔頭的常數；**血球自己的外觀與節奏（冒出、洶湧、平復、縮回的秒數、換外型的時間點、殘紅）在 `BloodSphereTable` 第 1 列**，
地圖編輯器「特效預覽器 → 自製特效 → 血球」可即時看、調、存回，見 [DIPAN_VFX.md](DIPAN_VFX.md) §4f。

### 血球

- **轉成第 3 階＝神化（金）**（2026-12-11 作者：「象徵朝著神明的身份轉換」）：用 `BloodSphereTable` 第 2 列——前半跟一般一樣是紅色血球，**一開始洶湧就在 0.9 秒內由紅轉金**、加上金屬高光，之後平復、縮回、最後的閃光都是金色。判斷＝`BloodlineSeriesTable.TryLocate(新血統 Id)` 的 stage ≥ 3（進階藥劑必須逐階喝，所以就是第 2 階→第 3 階）；表裡沒有第 2 列就退回紅色。
- 外觀：DipanVfx 的 `Custom/DipanBloodSphere`。作者 2026-12-11 先在瀏覽器原型看過動態、定了參數（洶湧 0.7、濕潤高光 0，其餘照原型），
  Unity 版照原型的公式移植、再疊一張 GPT 產的可平鋪血液紋理 `Resources/VfxEffects/BloodSphere/blood_flow.png`。
- **換外型的時間點由血球決定**：`BloodSphereFx.Swap`（表的 `SwapTime`，預設冒出後 2.0 秒，讀表時會夾在「長完（`GrowTime`）」到「開始縮回」之間），
  但 Runner **一定等倒下播完才真的換**（倒下途中換外型，`RefreshLyingPose` 會把還沒趴定的人定格）。
  血球中途被銷毀就不會回呼，所以 Runner 的 `finally` 一定還要 `DoSwap` 保底（`_swapped` 擋重複）。
- 洶湧高峰震畫面：`BloodSphereFx.PeakStarted` → `MapCameraController.AddShake(高峰秒數＋0.2, ShakeAmp × 洶湧強度)`。
- **殘紅（預設關）**：表的 `TintStrength`＞0 時，血球縮回後角色身上染一層紅慢慢淡掉（`Custom/DipanSilhouetteTint`，每幀照抄角色當下那一幀的 sprite
  疊在上面一層**乘色**——不動角色自己的材質與顏色，也**刻意不掛成角色的子物件**，會被掃子物件的系統當成角色的一部分）。
  ⚠ 第一版是**平塗** 65% 紅色剪影、預設開：作者實機看是「血球變淡、後面透出一層角色形狀的紅色薄膜」——血球本身其實沒變淡，是平塗把角色明暗抹平、
  跟血球連成一片。作者原本的描述是「縮小時身體露出來就是新外貌」，殘紅是 AI 自己加的，所以預設關掉、改成乘色（要用再打開，就會是「沾了血」而不是一片膜）。
- 排序：`VfxManager.SortingOrder`（22000）＋100＝22100（要蓋住玩家才藏得住換裝那一刻）。⚠ 必須 ≤ 32767（PROBLEMS E4）。
- 表沒載到（VfxManager 沒拖 `BloodSphereTable`）時血球生不出來：Runner 會警告一次、直接換外型，演出照樣走完。

### 尺寸與定位

- **位置**：`PlayerController.BodyCenterWorldPos`（倒地期間＝趴姿的身體中心）。
- **大小**：包住「**現在的趴姿**」與「**新外型的趴姿**」兩個框的**聯集**（2026-12-11 作者回報殭屍→毛殭蓋不住後改）。
  - 現在的趴姿：`PlayerController.VisibleBodyWidth`／`VisibleBodyHeight`／`FeetWorldPos`＋`PlayerAnimator.BodyCenterOffsetX`（趴姿常偏一邊，翻面取負）。
  - 新外型的趴姿：**換過去之前**用 `PlayerAnimator.TryPredictLyingGeometry(新血統資料夾, CharacterWorldHeight × 新體型, 新體型)` 預先算——
    跟換過去之後 `Setup` 量的是**同一套算法**（`ComputeGeometry`），所以一定相等；算不出來才退回「現在的趴姿以腳底為準乘體型比」。
  - 換過去之後再用實際量到的框 `BloodSphereFx.EnsureCovers` 保一次（只放大不縮小，0.25 秒內撐大；預測正確就不會動）。
  - 為什麼不能只乘體型比：每個血統 dead 素材的趴姿比例、腳底位置都不同。遊屍趴著 1.48×0.99、毛殭 2.16×1.80（同腳底）——
    第一版以遊屍的身體中心為中心、寬高 ×1.5，球頂只到 1.56，毛殭頭頂在 1.80，露出來。
  - 血球基準半徑 R0＝`Size × 1.08 × √((寬/2 ÷ Aspect)² ＋ (高/2)²)`（橢圓包住矩形四個角；第一版的 `1.2 × max(…)` 沒保證四個角）。
- ⚠ **不要用 `transform.position`**（那是畫布中心），也**不要自己讀 `SpriteRenderer.bounds`**（含不含透明留白沒有保證）。詳見 [PROBLEMS.md](PROBLEMS.md) **E14**。
- ⚠ 倒地期間這三個屬性查的是 **Dead 的幾何**，而 dead 的**第一幀還站著**——2026-11-09 起 `PlayerAnimator.CacheGeometry` 的 Dead 改量**最後一幀（趴姿）**（`PlayerSpriteLibrary.TryGetVisibleBoxLastFrame`），寬度同一套。

### 重用的既有機制（都是這次順便補上的通用能力）

| 能力 | 位置 | 說明 |
|---|---|---|
| 拼接雷柱 | `SegmentedLightningColumn.Spawn(impact, cam, Style, …)` | 原本只給九霄雷獄用、素材路徑寫死；改成可指定 `Style`（路徑＋張數＋排序層），快取以路徑為鍵。**舊簽章保留，武器行為零改變**。 |
| 倒下動畫 | `PlayerAnimator.PlayFallDown(onDone, fpsMul)` | `PlayWakeUp` 的鏡像：正播 `dead`，**播完轉成趴地定格**（不是回 Idle）。 |
| 重定趴姿 | `PlayerAnimator.RefreshLyingPose()` | 換裝後必叫，見下面的坑 2。 |
| 中止表演 | `PlayerAnimator.CancelPose()` | 演出被外力打斷時解掉趴姿，否則角色永遠定格。 |
| 螢幕震動 | `MapCameraController.AddShake(秒, 振幅)` / `StopShake()` | **必須做在 MapCameraController 裡**——相機位置每幀由它獨佔寫入，另外掛震屏元件會互相蓋掉。偏移在 `LateUpdate` 最末端、`SmoothDamp` 之後才疊（先疊會被平滑吃掉，變成軟軟地飄一下）。 |
| 全螢幕閃光 | `ScreenFader.Flash(color, in, out)` / `ClearFlash()` | 與黑幕分開的獨立 Image + CanvasGroup，永不擋點擊。 |
| 具名輸入鎖 | `UIManager.SetExternalHold(owner, block, pause)` | 見 PROBLEMS **D13**。舊的兩參數多載共用一個預設 key，**新程式一律帶 owner**。 |
| 影子重量 | `BlobShadow.Refresh()` | 影子只在 `Start` 量一次；換外型／改體型後要重量，否則會停在舊尺寸。 |
| 地面特效半徑倍率 | `GroundEffectManager.Spawn(…, radiusScale)` / `GroundEffectInstance.SetRadiusScale()` | **視覺與傷害一起**縮放（`visualScale` 只縮視覺，畫面會騙人）。見 [GROUND_EFFECT.md](GROUND_EFFECT.md)。 |
| 暫停中仍會動的特效 | `VfxInstance.Unscaled` / `SegmentedLightningColumn.Unscaled` | 兩個都預設 `false`＝行為零改變。`Spawn` 都會回傳實體，生出來直接設旗標即可，不用改任何簽章。 |
| 暫停中仍會動的姿勢動畫 | `PlayerAnimator.UnscaledPose` | 只影響倒下／趴地／爬起三段；走路待機仍吃遊戲時間（暫停時本來就該停）。 |
| ESC 不會插進演出 | `UIManager` 的 ESC 分支加 `!_inputBlocked` | 沒有入堆疊視窗、但輸入被非面板系統鎖住時（過場／教學／演出），ESC 不再開設定面板。**這是全域行為，也保護了 `BossIntroPanel` 與各種過場。** |

### ⚠ 四個踩過的坑（改這段演出前必讀）

1. **暫停播放 ⇒ 每一個計時器都必須是 unscaled。** 見上面那張表。開頭仍然要 `CloseAll()`——背包若開著會整片蓋在演出上面。
2. **換裝會把趴姿打回站姿。** `SetBloodline` 內部重跑 `PlayerAnimator.Setup`，把 sprite 換成新血統的 idle 第 0 幀；但趴地定格旗標還在、`Update` 直接 return 不再更新 → **角色站著定格**。所以 `onSwap` 之後一定要 `RefreshLyingPose()`。
3. **玩家可能在演出中被打死**（演出期間他是被鎖住不能閃避的）。`Alive()` 有查 `PlayerController.IsDead`，死了就中止；而且輸入鎖用**具名持有者**，不會和死亡流程互相清掉對方的鎖（PROBLEMS D13）。
4. **表演期間玩家還是按得到 `B`/`K`/`Y`，也按得到 `ESC`。** 那三個面板會整片蓋在表演上面。`StorageBagCoordinator` 查 **`BloodlineSystem.IsPerforming`**（＝世界演出 ∪ 立繪面板，兩段的單一真相）擋掉；`ESC` 則由 `UIManager` 那邊擋——沒有任何入堆疊的視窗開著、但輸入被非面板系統鎖住時，ESC 不再開設定面板（順便也保護了 `BossIntroPanel` 與各種過場）。⚠ 兩處都**不能**改查 `IsGameplayInputBlocked` 的原始值當熱鍵條件，背包開著時它本來就是 true，那樣 `B` 會關不掉背包（PROBLEMS D14）。

### 收尾：血統揭示面板 `BloodlineIntroPanel`

爬起來之後開的 UI 表演，讓玩家看清楚自己變成了什麼。**不可跳過**（刻意沒有任何按鍵捷徑）。

| 時間 | 事件 |
|---|---|
| 0.00s | 壓黑遮罩 ＋ 破碎框底版 ＋ 頂端標題「血統轉換」隨面板淡入，框內是**變身前**的血統立繪 |
| 1.00s | 舊立繪開始斑駁剝落（`_Cutoff` 0→1，暗紅燒蝕邊） |
| 1.12s | 新血統立繪同步從空白浮現（`_Cutoff` 1→0，**不同亂數種子**＝破法不一樣） |
| 1.25s | 姓名底版從下方飄上來（ease-out） |
| 1.85s | 血統名在牌匾上浮現（扭曲抖動 → 復原＋淡入，借 `NameWarpEffect`） |
| 2.65s | 停 1 秒讓玩家看清楚 |
| 3.65s | 自己淡出 0.4 秒 → **淡完才** Close → 才解除暫停 |

**資料來源全部是既有管線，沒有新的載圖程式**：

| 東西 | 來源 |
|---|---|
| 立繪 | `DramaTalkDatabase.ResolvePortrait("Actor_normal", 血統資料夾)`＝ Talk 立繪同一條 catalog 管線 |
| 血統名 | `BloodlineTable.NameOf(id)` |
| 破碎框底版 | `Resources/UI/BloodlinePanel/BloodlinePanel_Bg`（1024×1536） |
| 姓名底版 | `Resources/UI/BloodlinePanel/BloodlinePanel_NameBg`（866×288＝比例 3.007，**血統專用的淺色石碑**） |
| 頂端標題「血統轉換」 | **`Resources/UI/Texts/BloodlinePanel_Title`**（866×288，與石碑同比例） |

⚠ **標題不在 `UI/BloodlinePanel/`，在共用的 `UI/Texts/`。** 那是全專案「**圖片型文字**」的資料夾。
凡是「畫成圖的字」都放那裡；純美術的框、石碑、按鈕底不算（不隨語言變，留在各自的面板資料夾）。

實體檔案在 **`UI/Texts/tw/BloodlinePanel_Title`**（英文版之後放 `UI/Texts/en/`，**同名**）。
程式裡的 `標題圖` 欄位寫的是**邏輯路徑** `UI/Texts/BloodlinePanel_Title`，
由 `UIBuilder.LoadSprite` → `LocalizedArt.ResolveExisting` 換成當前語言，缺圖退回繁中。
見 [LOCALIZATION.md](LOCALIZATION.md) §圖片型文字。
| 字型 | `Fonts/NotoSerifTC/NotoSerifTC-Bold` 思源宋體粗（同 CharacterIntroPanel 姓名／GachaPanel／ForgingPanel；原為毛筆字 Bakudai） |

**斑駁溶解著色器** `Resources/Shaders/BloodlineDissolve.shader`：uGUI 材質，hash 值噪 2 個八度
（粗塊決定哪一片先掉、細粒讓邊緣毛躁），**不吃任何貼圖**。單一參數 `_Cutoff` 同時做正反兩個方向，
所以兩張立繪各掛一份材質、各推自己的數字就好，不需要 invert 開關。
著色器載不到時面板會**退化成整張圖的 alpha 淡入淡出**，表演節奏一模一樣。

⚠ **三個要知道的點**（改這支面板前必讀）：

1. **收尾淡出是面板自己做的，不是交給 `UIPanel` 的淡出。** `UIPanel.DoClose()` 是「先叫 `OnClose`、
   **再**開始淡出」，把解鎖掛在 `OnClose` 上的話，暫停會在畫面還有八成不透明度時就解除——
   玩家等於在一片幾乎全黑的遮罩後面被丟回戰場。所以流程是「自己淡到全透明 → 才 Close
   （此時 `FadeDuration` 回 0，立刻收）→ 才回呼」。見 [PROBLEMS.md](PROBLEMS.md) **D16**。
2. **立繪比例不保證一致。** `Base` 是 1122×1402（比例 0.80），殭屍三階與血族三階都是 1024×1536（0.667）。
   所以立繪一律「**等比縮到框內的 `PortraitBox` 並靠下對齊**」，不能照高度縮——照高度縮的話
   Base 會比破碎框還寬、直接撐出框外。哪天把 Base 重畫成 1024×1536 就能拿掉這個顧慮。
   **2026-11-13 起**：Base 已重畫成 1024×1536；符合 [CHARACTER_ART_SPEC](art_direction/CHARACTER_ART_SPEC.md) §2.0 標準尺寸
   （1024×1536 或寬版 1536×1024）的立繪改走 **Spec 路徑**（`SpecCrop`），下緣以 `SpecCropSoftness` 柔邊裁在腹部——
   比照作者給的主角範例「放大只切到腹部」。其他尺寸的舊立繪仍走上面的等比縮放。
   **2026-11-13 第三版＝單一規則**（作者：第二版依條件分岔，同一張玄狐 1→2 不裁、2→3 被裁，毛殭全身、其他人半身，測不完）：
   - **遮罩固定**：`PortraitClip` 一律啟用，範圍＝框內黑底（左右 `PortraitClipLeft/Right` 0.225～0.80、上 `PortraitClipTop` 0.12、下 `PortraitBottomInset` 0.13），不看新舊立繪尺寸。
   - **規格立繪固定倍率、固定位置**：頭頂線 235（寬版 ×2/3）→ 框頂下 `SpecHeadFromFrameTop` 165；腹部線 `SpecCropBottom` 800 → 立繪底線；中心線 `SpecCenterX` 470／`SpecCenterXWide` 700 → 破碎框中心。不量內容、不依寬度縮放 ⇒ 每個人頭一樣大、都到腰部。
   - **臉要在中心線上**：視窗只有中心線 −152～+166 畫布 px（直式；寬版 ÷1.5），臉的右緣要 ≤ +120。面向右 3/4 側的角色頭常偏右，**不合格就修圖（整組表情水平平移），不改程式**。2026-11-13 平移過（直式 px，負＝左）：法夫納 −140、望月者（駝背前傾、頭在 y≈400 且偏右，平移救不了 → 作者選擇**換新設計**：挺直站姿、部族彩繪取代血傷，六張表情重畫；遊戲角色圖 `remake/Moonwatcher /Moonwatcher_v2.png` 交作者重做序列圖，舊立繪備份 `backup/moonwatcher_redraw/`）、泰坦（之後改成以臉為中心縮 0.9 倍、頭頂→235、臉→x500：原圖撐滿畫布、頭頂在 115，平移只會讓頭被標題蓋住）、芬里爾 −80、玄狐 −70、山巨人 −60、靈狐 −50、應龍 −40、餓鬼 −40、石像鬼 −30、劫掠者 −30、饕餮 −20、九尾天狐 −27／萬蟲帝 −27（寬版 px）、毛殭 −110（寬版 px，前一輪）；左緣有內容被推出畫布的加 32px 漸層，備份 `TempImage/art_remake/backup/intro_head_shift/`。
   - 驗收：`python3 tools/art/art_remake/tools/sim_intro.py <out.jpg> <立繪>...`（與程式同一規則；全血統總覽 `TempImage/art_remake/work/sim_all/v3_*.jpg`）。**新立繪進來先跑這個，臉被裁就平移圖。**
   - 拿掉了第二版的量寬縮放、GPU 讀回（立繪貼圖被 `CompressAndLock` 鎖成不可讀，執行期量像素本來就不可靠）。
3. **兩張立繪各自一份 `Material`。** `_Cutoff` 是材質參數，共用一份的話兩張會一起溶解。
   材質是 instance 欄位 ＋ `HideAndDontSave`，隨面板生滅（關掉 Domain Reload 後 static 快取
   會拿到上一輪已銷毀的物件，見 PROBLEMS I 系）。
4. **姓名石碑是淺色的 ⇒ 字必須是深色。** `NameColor` 預設深血紅 `(0.30, 0.035, 0.035)`，
   **不是** `BossIntroPanel` 那個暖金色（那張牌匾是深色的）。連帶地，石碑圖萬一載不到，
   後備的純色底也刻意是**淺石色**而不是半透明黑——墊深色底的話字會整個看不見。
   字型與 CharacterIntroPanel 姓名同為思源宋體粗 `Fonts/NotoSerifTC/NotoSerifTC-Bold`（原為毛筆字 Bakudai）。

**版面預設值**（1920×1080 參考解析度；都可在 Inspector 調）：

| 欄位 | 值 | 說明 |
|---|---|---|
| `FrameHeight` / `FrameY` | 880 / +30 | 破碎框（寬依原圖比例＝587） |
| `TitleW` | 370 | 標題（高依原圖比例＝123） |
| `TitleYFromFrameTop` | 78 | 標題中心距框**頂**邊 78px ⇒ 底邊落在距框頂 140px |
| `PortraitBox` | (0.78, 0.70) | 立繪等比縮到「框寬 ×0.78、框高 ×0.70」之內 |
| `WideAspectThreshold` | 1.0 | 寬/高 超過它＝**寬體型立繪**（1536×1024，例：九尾天狐）：改成**只照高度縮**（2026-11-10；照寬度縮時人只剩一半高、被尾巴擠到右下角）。直式與 Base 不受影響 |
| `PortraitClipLeft` / `PortraitClipRight` | 0.225 / 0.80 | 立繪外層 `PortraitClip`（`RectMask2D`）的左右邊界，以框寬比例表示：對齊**框內黑底**（原圖量得 0.217～0.81，左右不對稱），**只裁左右、不裁上下**；**只有新舊立繪裡有寬體型時才啟用**，直式血統排版不變（作者 2026-11-10：先是凸出框外太誇張，改 0.8 置中後又蓋到左邊框）。容器若水平位移，立繪會反向補回、仍以框中心為準。`BloodlineDissolve` shader 本來就支援 `UNITY_UI_CLIP_RECT`，不用改 shader |
| `PortraitClipSoftness` | 28 | 裁切邊的柔邊寬（px），0＝硬切 |
| `PortraitBottomInset` | 0.13 | 立繪底邊距框底 ＝ 框高 ×0.13（114px）。石碑上緣在 165px，所以石碑會蓋住立繪最下面約 50px（與示意圖一致） |
| `PlateW` / `PlateH` | 360 / 120 | 石碑（維持 866:288 ＝ 3.007 的比例，改寬要同步改高） |
| `PlateYFromFrameBottom` | 105 | 石碑中心距框底 105px ⇒ 正好壓在框的下緣裡 |
| `NameArea` | (0.20, 0.255, 0.60, 0.56) | 字在石碑上的區域，避開左右尖刺與上下中央的裝飾。2026-11-11 作者嫌字偏下：量實機截圖，y＝0.22 時字心比石碑淺色區中心低約 3.5px、0.32 時高約 7px（每 0.01 ≈ 1px），取 **0.255** 讓字心對齊淺色區中心 |
| `NameFontSize` | 56 | **上限**，不是固定值——字級會依字數夾成 `min(56, 字區寬 ÷ 字數)`（`FitFontSize`）。字區寬 ＝ `PlateW` × `NameArea.width` ＝ 216px ⇒ 三個字 56（零影響）、四個字 54、五個字 43。不夾的話第 4 個字會被 uGUI 的 `Wrap` 折到第二行（「山嶽巨人」踩到的，見 [PROBLEMS.md](PROBLEMS.md) **E31**） |

⚠ **標題和立繪在搶同一塊空間**：`立繪頭頂距框頂 = 框高 − PortraitBottomInset×框高 − 立繪高`，
而 `標題底邊距框頂 = TitleYFromFrameTop + 標題高 ÷ 2`。前者要大於後者，否則標題會壓在角色頭上。
目前算下來是 **150 vs 140，留 10 的餘裕**——調大 `PortraitBox.y` 或調小 `TitleYFromFrameTop` 之前先算一下。

實際算過：殭屍／毛殭 411×616（頭頂距框頂 150），Base 458×572（距框頂 194，因為它比較寬、被寬度卡住）。

**調表演**：所有節奏／版面／溶解參數都是 `public` 欄位。Play 模式中在 Hierarchy 選
`[UIManager] → Layer_Overlay → BloodlineIntroPanel`（第一次播過後才存在）即可即時調，
重新喝一次藥立刻套用。⚠ Play 模式調的值退出後不會保存，調到滿意要回填程式碼的預設值。

### 保險絲

- `WaitPose` 等表演結束的三個出口：完成 / `IsWakeUpBusy` 變 false（表演被打斷）/ 逾時 6 秒。逾時計時用 **unscaled**，否則 timeScale=0 時連保險絲都凍住。
- `BloodlineSystem.TransformTimeout = 30f`：任一段漏叫回呼時強制解除收斂鎖**與 external hold**（後者更要緊：沒放的話玩家整場不能動而且沒有任何錯誤訊息）。正常世界演出約 8 秒 ＋ 立繪面板約 4 秒，最壞（倒下/爬起各逾時 6 秒、等血球逾時 10 秒）約 27 秒，所以 30 秒。**之後若把整段加長到 25 秒以上，這裡要一起調大。**
- `BloodlineTransformFxRunner.IsPlaying` 與 `BloodlineIntroPanel.IsShowing` 都是 static，**兩個都已註冊 `PlayModeStaticReset`**——殘留會讓下一次 Play 的背包熱鍵全部按不出來。
- `BloodlineSystem.FinishPerformance()` 是 **idempotent** 的（正常路徑一次、保險絲可能再一次）。
- 立繪面板的 `OnDestroy` 也會保底放行回呼（退出 Play／被外力銷毀時走不到 `OnClose`）。

## 5b. 第三階的「神格特效」（2026-09-10）

第三階設定上是神明一般的存在，所以多了三層常駐視覺（目前填了誰見下表）。
**三層各自獨立、由表決定、留空就整層不存在**——所以這一節講的東西對其他九個血統是完全不生效的。

### 三欄開關（表B 尾端五欄）

| 欄位 | 作用 | 留空 |
|---|---|---|
| `AuraVfxId` | 環繞全身的特效，填 `VfxTable` 的 id | 沒有這一層 |
| `HaloStyle` | 背後圓盤樣式：`Disc` / `Disk` / `Cracked` / `Crescent` / `Stone` | 沒有這一層 |
| `HaloColor` | 圓盤顏色，六位 hex（可省略 `#`） | 白 |
| `TrailStyle` | 移動足跡：`Fade`（角色虛影）/ `Step`（腳下放特效，底部貼地）/ `Ground`（腳下放特效，中心對齊） | 沒有這一層 |
| `TrailColor` | 染色。用素材原色就留空 | 白＝不染色 |
| `TrailVfxId` | `Step`／`Ground` 要放的 VfxTable id。`Fade` 不吃這一欄 | 那一層不會有表現（會印警告） |
| `OrbitVfxId` | **身體周圍浮空繞行的物件**用的 VfxTable id（必須 `Loop=1`、`Duration=-1`） | 沒有這一層 |
| `OrbitCount` | 繞幾顆（2026-09-13 加） | 用元件預設（4 顆） |
| `OrbitSize` | 單顆高度 = 角色高 × 此值（2026-09-13 加） | 用元件預設（0.13） |
| `AttackVfxId` | **攻擊時才播一次**的罩身特效 id（2026-09-13 加；那列要 `Loop=0`、`Duration` 留空） | 沒有這一層 |
| `AttackFxGap` | 兩次播放的最短間隔（秒）——壓住連射時就是每隔這麼久播一次 | 用元件預設（3 秒） |
| `MistStyle` | **身後黑霧**（2026-11-09 加，第 28 欄＝索引 27）：`SoulSkull`＝黑霧＋霧中週期凝結骷髏頭；其他非空值＝只有黑霧。見下方〈`MistStyle`：身後黑霧〉 | 沒有這一層 |
| `Effects` | **血統內建效果**（2026-11-18 加，第 33 欄＝索引 32）：效果清單 `名稱:等級;…`，查 GemTable 的效果（**狀態效果**與 **被動武器效果**兩種能放，2026-12-03；其他種類填了會警告、沒作用），跟裝備、珠子全身等級相加。目前 **Nidhogg（72）＝`發射增傷:1`**（應龍 62 的 `應龍水珠:1` 2026-12-28 移除）。Nidhogg 那條（攻擊時每發都給自己增傷；熔岩爆 `AttackVfxId=39` 不動）。見 [STATUS_EFFECT.md](STATUS_EFFECT.md) §4 | 沒有 |
| `GhostStyle` | **身邊幽靈**（2026-11-12 加，第 32 欄＝索引 31）：一左一右兩隻若隱若現的幽靈，隨機只出左／只出右／兩隻一起。目前只有 `TaotieInk`（水墨饕餮），任何非空值都用同一張貼圖。見下方〈`GhostStyle`：身邊幽靈〉 | 沒有這一層 |
| `TentacleStyle` | **虛空觸手**（2026-11-25 加，第 35 欄＝索引 34）：每 20～30 秒背後浮現六條半透明章魚觸手大力亂甩 3 秒。目前只有 `EldritchVoid`（克蘇魯 142），任何非空值都用同一張皮。見下方〈`TentacleStyle`：虛空觸手〉 | 沒有這一層 |
| `ArcStyle` | **身邊電弧**（2026-12-07 加，第 37 欄＝索引 36）：角色身邊不斷閃現鋸齒電弧（貼身繞的弧、往外竄的火花、每 4.8～12 秒爆一叢；前後兩層）。`BlueArc`＝藍色電光（化神期 52）、`BlackArc`＝黑芯暗紅（保留給維達爾，還沒用）。見下方〈`ArcStyle`：身邊電弧〉 | 沒有這一層 |
| `RiftStyle` | **夾縫閃爍**（2026-12-07 加，第 38 欄＝索引 37）：每 20～30 秒身體切成 16 條等寬水平帶，隨機一條條消失、只剩上下兩條時再隨機恢復（電視雜訊感）。改的是角色本身的 shader 參數。目前只有維達爾 152（`Rift`），任何非空值都一樣。見下方〈`RiftStyle`：夾縫閃爍〉 | 沒有這一層 |
| `TailStyle` | **九尾開屏**（2026-12-08 加，第 39 欄＝索引 38）：每 20～30 秒九條實體狐尾從背後開屏成大半圓，再從尾尖往根崩解成櫻花瓣、落到腳邊淡出。目前只有九尾天狐 102（`NineTail`），任何非空值都一樣。見下方〈`TailStyle`：九尾開屏〉 | 沒有這一層 |
| `WingStyle` | **六翼虛影**（2026-12-08 加，第 40 欄＝索引 39）：每 20～30 秒背後六片翅膀各浮現一片半透明虛影（黑翼紫光、白翼白金光），沿原方向刺出放大，再崩解成黑白羽毛飄落到腳邊。目前只有路西法 112（`LuciferWings`），任何非空值都一樣。見下方〈`WingStyle`：六翼虛影〉 | 沒有這一層 |
| `PetStyle` | **寵物**（2026-12-08 加，第 41 欄＝索引 40）：在地上跟著宿主走的小動物，沿宿主走過的路跟隨、停下來會坐下再趴下睡；只要血統沒換就一直在（死亡、換地圖都不消失）。填 `PetTable.csv` 的 Key，目前只有伊邪那美 162（`IzanamiCat`）。見下方〈`PetStyle`：寵物〉 | 沒有這一層 |
| `StandStyle` | **替身**（2026-12-11 加，第 42 欄＝索引 41）：浮在宿主身後、代替宿主出手的半透明第二主體（雙主體角色）。填 `StandTable.csv` 的 Key，目前只有莫莉甘 182（`Banshee`）。有替身的血統，替身就是神格特效、其他神格欄留空。見下方〈`StandStyle`：替身〉 | 沒有這一層 |
| `SunStyle` | **黑日**（2026-12-14 加，第 43 欄＝索引 42）：每 20～30 秒背後升起一顆黑色太陽（金色日冕，直徑約一個身高）到頭頂上方，金線逐筆描出漢代拓片式三足金烏，停一秒後淡出。目前只有三足金烏 192（`BlackSun`）。全程式產生、不用圖。見下方〈`SunStyle`：黑日〉 | 沒有這一層 |
| `DroughtStyle` | **旱災**（2026-12-18 加，第 45 欄＝索引 44）：**一直都在**——腳下一圈龜裂焦土（**站著不動才熱出岩漿光**、跟心跳明暗；走路只有裂痕，走過的地方留下焦土慢慢冷卻）＋身上裂縫跟同一顆心跳發光＋火星。目前只有旱魃 12（`Drought`），其他值會警告、不顯示。見下方〈`DroughtStyle`：旱災〉 | 沒有這一層 |
| `BloodPoolStyle` | **血泊**（2026-12-20 加，第 46 欄＝索引 45）：**一直都在**——腳下一灘鮮血跟著走（液面波紋、反光、邊緣蠕動），走過留下淡淡會褪的血痕；化血（蟄伏）時擴大、冒泡。目前只有該隱 22（`BloodPool`），其他值會警告、不顯示。見下方〈`BloodPoolStyle`：血泊〉 | 沒有這一層 |
| `DormantHoldSeconds` | **化血停留秒數**（2026-12-20 加，第 47 欄＝索引 46）：蟄伏循環播滿這麼多秒就自動醒來（有 `dormant_out` 就倒播湧出）。不是特效欄、跟蟄伏圖一起用；見上方〈蟄伏〉。目前只有該隱 22 填 1 | 一直蟄伏到玩家動或被打 |
| `WolfStyle` | **大氅化狼**（2026-12-22 加，第 48 欄＝索引 47）：每 20～30 秒大氅尾端湧起一頭半透明黑狼上半身（比宿主高），金眼點燃 → 蓄力 → 仰天大吼（換怒吼圖、往前上衝、震動、鬃毛往後炸、嘴前熱浪擾動＋吼聲波紋）→ 由頭往尾散回大氅。目前只有芬里爾 32（`CloakWolf`），其他值會警告、當成 CloakWolf。見下方〈`WolfStyle`：大氅化狼〉 | 沒有這一層 |
| `DragonPoolStyle` | **潭底龍影**（2026-12-28 加，第 49 欄＝索引 48）：站定 3 秒後腳下擴開深潭、龍在水底繞圈，約 5.6 秒後巨龍頭正面浮上來睜金眼，之後每 20～30 秒再一次；一走路／攻擊就收掉。目前只有應龍填 `DragonPool`。見下方〈`DragonPoolStyle`：潭底龍影〉。留空＝無 |
| `FireDragonStyle` | **焚天龍影**（2026-12-28 加，第 50 欄＝索引 49）：站定 3 秒後一道火從腳底螺旋捲上身，在頭頂聚成火球、爆開成火焰構成的龍首，朝面向噴火後燒散（約 7.5 秒），之後每 8～12 秒再一次；一走路／攻擊就燒散。目前只有尼德霍格填 `FireDragon`。見下方〈`FireDragonStyle`：焚天龍影〉 | 沒有這一層 |
| `SwarmStyle` | **蟲龍捲**（2026-12-30 加，第 51 欄＝索引 50）：站定 3 秒後四種異形蟲從土裡鑽出、四面八方爬過來，起飛盤旋成龍捲風把人整個包住，再同種一股一股飛走（約 9 秒），之後每 8～12 秒再一次；一走路／攻擊就立刻四散。目前只有蟲皇填 `SwarmTornado`。見下方〈`SwarmStyle`：蟲龍捲〉 | 沒有這一層 |
| `FamiliarStyle` | **隨從**（2026-11-24 加，第 34 欄＝索引 33）：停在肩上的小動物，不定時繞一圈再回來，宿主倒下時飛走。填 `FamiliarTable.csv` 的 Key，目前只有 **`MoziEagle`**（墨子 132）。見下方〈`FamiliarStyle`：隨從〉 | 沒有這一層 |

⚠ **刻意不在程式裡判斷「是不是第三階」。** 誰有特效由表決定——之後想給二階也加一點光、
或讓某隻 boss 共用同一套，都只要填表，程式一行不用改（專案的 CSV 資料驅動鐵則）。

⚠ **顏色請填「感覺值的一半」**：專案是 Linear 色彩空間，亮色疊暗底比直覺重一倍（[PROBLEMS.md](PROBLEMS.md) **E11**）。

⚠ **現有 12 列刻意留在 12 欄**（沒有補尾逗號）。`CsvUtil.Field` 讀不到就回空字串，所以「舊列＝三層全關」
是天生成立的，不必也不要去幫它們補值。

### 目前填了誰

| 血統 | AuraVfxId | HaloStyle | HaloColor | TrailStyle | TrailColor |
|---|---|---|---|---|---|
| 該隱（22） | （留空） | （留空；2026-12-20 前是 **Disc** 血色頭光 A01018） | — | （留空） | — ／ **`BloodPoolStyle`=BloodPool**（腳下血泊＋淡血痕；加上蟄伏「化血」，2026-12-20 重製；⏳ C# 已編譯、shader 未實機） |
| 旱魃（12） | （留空） | （留空；2026-12-18 前是 **Disk** 金色頭光 C08A1E） | — | （留空） | — ／ **`DroughtStyle`=Drought**（腳下焦土＋身上裂縫心跳＋火星，2026-12-18 重製；⏳ C# 已編譯、shader 未實機） |
| 芬里爾（32） | （留空） | （留空） | — | （留空；2026-12-22 前是 **Step** 33 火焰腳印，作者要求移除） | — ／ **`WolfStyle`=CloakWolf**（大氅化狼＋仰天大吼熱浪，2026-12-22；⏳ C# 已編譯、shader 未實機） |
| 泰坦（42） | （留空） | （留空） | （留空） | （留空） | — ／ **`OrbitVfxId`=36**（環繞碎石） |
| 化神期（52） | （留空；2026-12-07 前是 **37** 青雷序列圖） | （留空） | （留空） | （留空） | — ／ **`ArcStyle`=BlueArc**（身邊藍色電弧，程式產生） |
| 應龍（62） | （留空） | （留空） | — | （留空） | — ／ **`DragonPoolStyle`=DragonPool**（潭底龍影，2026-12-28 重製；⏳ C# 已編譯、shader 已在 Unity 外實際畫過、未實機）。原本由血統自帶的「應龍水珠」撐起（`Effects`，2026-10-01～12-28），同日作者移除；更早是環繞水球 `OrbitVfxId`=38 |
| 尼德霍格（72） | （留空） | （留空） | — | （留空） | — ／ **`FireDragonStyle`=FireDragon**（焚天龍影，2026-12-28 重製，取代攻擊時的熔岩爆 `AttackVfxId` 39；⏳ C# 已編譯、shader 已在 Unity 外實際畫過、未實機） |
| 蟲皇（82） | （留空） | （留空） | — | （留空） | — ／ **`SwarmStyle`=SwarmTornado**（蟲龍捲，2026-12-30 重製，取代擊中咬擊 `HitVfxId` 40；⏳ C# 已編譯、計算與 shader 已在 Unity 外實際跑過畫過、未實機） |
| 酆都大帝（92） | （留空） | （留空） | — | （留空） | — ／ **`MistStyle`=SoulSkull**（身後黑霧＋霧中凝結骷髏，2026-11-09；⏳ 先用該隱的暫代序列圖對位，正式圖到了要重看位置） |
| 饕餮（122） | （留空） | （留空） | — | （留空） | — ／ **`GhostStyle`=TaotieInk**（身邊兩隻水墨饕餮幽靈，2026-11-12；⏳ 未編譯未實測） |
| 墨子（132） | （留空） | （留空） | — | （留空） | — ／ **`FamiliarStyle`=MoziEagle**（肩上的木頭機關鷹，2026-11-24；⏳ 已編譯、未實測） |
| 克蘇魯（142） | （留空） | （留空） | — | （留空） | — ／ **`TentacleStyle`=EldritchVoid**（每 20～30 秒背後六條虛空觸手亂甩 3 秒，2026-11-25；⏳ 已編譯、未實測；序列圖仍是暫代天使，換正式圖後要重看根部位置） |
| 維達爾（152） | （留空） | （留空） | — | （留空） | — ／ **`RiftStyle`=Rift**（夾縫閃爍，2026-12-07） |
| 九尾天狐（102） | （留空） | （留空） | — | （留空） | — ／ **`TailStyle`=NineTail**（九尾開屏＋櫻花崩解，2026-12-08；⏳ 已編譯、未實機） |
| 路西法（112） | （留空） | （留空） | — | （留空） | — ／ **`WingStyle`=LuciferWings**（六翼虛影＋黑白羽毛，2026-12-08；⏳ 已編譯、未實機） |
| 伊邪那美（162） | （留空） | （留空） | — | （留空） | — ／ **`PetStyle`=IzanamiCat**（地上跟著走的白貓，2026-12-08；⏳ 已編譯、未實機） |
| 莫莉甘（182） | （留空） | （留空） | — | （留空） | — ／ **`StandStyle`=Banshee**（身後半透明的報喪女妖替身，代替莫莉甘出手，2026-12-11；⏳ 已編譯、未實機） |
| 三足金烏（192） | （留空） | （留空） | — | （留空） | — ／ **`SunStyle`=BlackSun**（背後升起黑日到頭頂、金線逐筆描出三足金烏，2026-12-14；⏳ C# 已編譯、shader 未實機） |

### ⭐ 一個血統只掛一層（2026-09-10 作者拍板）

**每個血統只給一個獨特特效，不要一個角色身上掛好幾層。**

理由是**產能**：血統最少會做到 20 個以上（目前 13＋修真系列三階已進表），
如果一個角色就吃掉兩三層，特效很快就不夠分，而且到後面每個血統都是「環＋電光＋殘影」的排列組合，
反而每個都長得像。一個角色一個專屬的、一眼認得出來的東西，比堆疊三層有效。

所以該隱與旱魃的 `TrailStyle` 在 2026-09-10 清掉了——**環繞電光與移動殘影兩層現在都沒有血統在用**，
它們是留給後面的血統的（程式與素材都在，填表就能用）。

⚠ **這是原則不是限制**：程式沒有擋，某個特別重要的血統真的需要兩層還是填得下去。
但填之前先問「這個角色非得兩層不可嗎」。

⚠ 連帶的推論：**辨識度的預算變得很緊**。20 個血統要 20 個看得出差別的東西，
而「換個顏色」已經被驗證過不夠（旱魃第一版）。真正拉得開差異的是**輪廓與位置**——
目前的庫存是 Halo 的 5 種樣式 × 身光／頭光兩種尺寸位置，加上環繞特效與殘影兩層各自的變化。
分配要規劃，見 [TODO.md](TODO.md)。

⚠ **旱魃用的是 `Disk`（金色實心頭光）不是 `Cracked`**（2026-09-10 作者實機看過後改的）：
第一版給它 `Cracked` 龜裂赤日輪，作者的評語是「跟該隱太像」——同樣是罩住全身的大圓環，只是換個顏色，
遠看分不出來。改成**只比頭大一圈、貼在腦後的金色實心圓**（佛像頭光那種），象徵旱災之神，
與該隱的血色大環從輪廓上就是兩種東西。`Cracked` 樣式保留在程式裡沒刪，目前沒有血統在用。**2026-12-18 旱魃重製後改用 `DroughtStyle`（旱災），`Disk` 也沒有血統在用了**（程式保留）。

**這帶出一條通則：血統之間的辨識度要靠「輪廓與位置」，不能只靠顏色。**
所以尺寸與位置改成由樣式決定（見下），而不是所有血統共用一組數字。

⚠ **該隱刻意不用環繞電光**（2026-09-10 作者實機看過後決定）：紅色電弧的白色像素太搶眼、蓋過角色本身，
他要的是「只有背後那圈紅環」。`VfxTable` 的 id 32 與那 22 張紅色電弧素材留著沒刪。
**同一組素材的藍色版後來給了化神期**（id 37）——修真題材配青雷，而且藍色比紅色安靜。
要再加就是複製 `fx3_lightning_aura` 的另一個顏色、加一列 VfxTable、填欄位，程式完全不用動。

> ⚠ 上面那段 2026-09-10 的設計方向（旱魃＝龜裂赤日輪、芬里爾＝殘月輪＋冷藍虛影、泰坦＝岩輪＋揚塵）
> **已經全部被實機結果取代**：旱魃改 `Disk`、芬里爾改 `Step` 火焰腳印、泰坦改 `Orbit` 環繞碎石。
> 那三句留著只當歷史脈絡，別照它填。

**應龍＝環繞水球（`OrbitVfxId=38`、`OrbitCount=1`、`OrbitSize=0.4`）**。
`fx2_bubble_loop` 的藍版（7 幀循環），走**繞行層**而不是罩身層：一顆放大的水球繞著應龍轉，
形式與泰坦的環繞碎石相同、但**只有一顆而且大三倍**，所以兩者一眼分得開。

> **這一版是第三次改**（作者實機逐版看過）：
> ① `Fade` 青色殘影 → 「勉強可以，但我要的是水球把它籠罩在裡面」；
> ② `AuraVfxId` 水球罩全身 → 「兩個都不行」，改成縮小、變成繞在身邊的一顆；
> ③ 現在這版。**記錄前兩版不是為了留戀，是因為「罩住全身」與「繞在身邊」聽起來很近、
> 但那是兩個不同的層（`BloodlineAura` / `BloodlineOrbit`）**，下次描述需求時先分清楚是哪一種。

> **2026-12-29 起尼德霍格不再用這一層**：作者以焚天龍影取代，表B 的 `AttackVfxId`／`AttackFxGap` 已清空。
> 第五層的程式還在，目前沒有血統用；以下是當時的紀錄。

**尼德霍格（舊）＝攻擊時腳下竄起的熔岩噴發（`AttackVfxId=39`、`AttackFxGap=3`）**。
`directional_particle_burst_002` 的 red 版（14 幀 96×128，作者在特效預覽器裡挑的；
第一版用的 `stylized_explosion_002` 已移到 `_to_delete/`）。
`Stone` 岩輪與罩全身的 `AuraVfxId` 火爆兩版都被退回，素材已移到專案根的 `_to_delete/`。

### 第五層：`BloodlineAttackFx`（攻擊時才出現）

**與另外四層的差別是「時機」，不是輪廓。** 前四層都是站著就一直在的常駐視覺；這一層平常完全看不到，
**只在出手那一瞬間罩上來一次**。所以它**不佔用「一個血統只掛一層」那條原則的額度**——
已經有常駐層的血統還是可以再掛這一層。

> 2026-09-14 又加了**第六層 `BloodlineHitFx`（打到怪物時在那隻怪身上播）**，同樣不佔額度，見 **§5c**。
> 第五層是「出手就播、罩自己」，第六層是「打中才播、播對方」——描述需求時先分清楚是哪一種。

- **節奏**：單擊＝播一次；**壓住連射不會每發都播**，播一次之後至少隔 `AttackFxGap` 秒才會再播。
  實作就是一個冷卻時間戳；單擊之所以每次都播得到，是因為兩次點擊本來就隔得比冷卻久。
- **播放速度**用 VfxTable 那列的 `AnimFPS` 調（幀數 ÷ FPS ＝ 一輪多長），**不要在元件裡另外做計時**——
  兩邊各自計時就會出現「表格改了幀率、特效長度卻沒跟著變」。尼德霍格是 10 幀 ÷ 8 FPS ≒ **1.25 秒**。
- **怎麼知道玩家攻擊了**：⚠ **要接兩條路，只接一條會漏一半**（[PROBLEMS.md](PROBLEMS.md) **F21**）。
  - **離散武器**：`PlayerController.TrySpawnFireEffect` 是四條發射路徑的共同節點、**每發都會經過**，
    通知掛在那裡的最前面——刻意放在「這把武器有沒有 `FireEffectID`」的 early-return **之前**，
    否則沒填發射特效的武器就不會通知。
  - **持續型武器（雷射／佛光）**：上面那個節點**只有按下的那一幀**會經過，按著不放的期間一次都不再呼叫
    （程式本來就設計成「持續存在期間不每幀重播砲口特效」）。所以另外靠 `BloodlineAttackFx.Update`
    每幀問 `PlayerController.IsContinuousFireActive`。兩條路都走同一個 `NotifyAttack()`，冷卻自然擋掉多餘的。
  - **通則**：「玩家正在攻擊」在這個專案是**兩種東西**——離散是一連串瞬間事件、持續型是一段狀態。
- **錨點要看素材構圖**：`AnchorAtFeet`（元件上，預設打勾）＝特效**底邊對齊腳底**，
  給「從地面往上竄」的素材用——那種圖的底邊就是地面，用身體中心對齊會整個懸空。
  取消勾選則是特效中心對齊 `BodyCenterWorldPos`，給球狀爆炸用。
  `SpawnSizedToHeight` 收的是特效**中心**，所以腳底錨要自己往上推半個高度。
  ⚠ 目前只有一個血統用這一層，所以這個開關還在元件上；**第二個血統需要不同錨點時**，
  照 `OrbitCount`／`OrbitSize` 的方式開成表B 欄位即可。
- ⚠ **這一層的 `SortingOrder` 會生效**（不像 Aura／Orbit 每幀被接管），所以 VfxTable 那列**留空**
  ＝用 VfxManager 全域預設。填 22050 那種表演層的值會讓爆炸浮在柱子與牆的前面。

#### ⚠ 挑「罩住全身」的素材時先量中央的 alpha

火焰類素材幾乎都是**實心的一團**，直接罩上去會把角色糊掉。實測（取中間幀、量中央 36% 區域）：

| 素材 | 中央 alpha | 結果 |
|---|---|---|
| `fx3_lightning_aura`（化神期青雷） | 0 | 完全中空，只有外圍電弧 |
| `fx2_bubble_loop`（應龍水球） | 68 | 半透明，角色看得見 |
| `symmetrical_explosion_004`（尼德霍格火爆） | ≈0 | 中空環狀 |
| `fanfx1_power_up`（往上竄的火柱） | **233** | ✗ 幾乎不透明，角色會被蓋掉 |
| `fanfx2_fire_spell`／`fire_looping_001` | 高（白色核心） | ✗ 同上 |

**整個特效庫裡「中空 ＋ 循環」的罩身素材只有三種**：`fx3_lightning_aura`、`fx2_bubble_loop`、
`scifx*_scan_loop`（科技感、不合本作）。所以**要第四種就得靠 `PulseGap`**——
它讓「一次性的爆發」也能當常駐層（播一輪、留白、再播一輪），尼德霍格就是這樣來的。
挑素材時用「中央 alpha 低、外圈 alpha 高」去篩，比用眼睛翻圖快得多。

⚠ **`VfxTable` 的 `Scale` 欄對這一層不生效**：`BloodlineAura` 走 `SpawnLoopSizedToHeight`，
特效一律被縮放到「角色高 × `HeightRatio`(1.25)」，所以**素材原始尺寸是幾 px 都不影響最終大小**，
Scale 填 1 就好。素材接近正方形時，罩出來就是一顆比角色略大的球。

**加一個血統要做的事**：① 把特效庫 `fx3_lightning_aura` 的對應顏色 22 張複製進
`Resources/VfxEffects/BloodlineAura/<血統>/`（檔名 `_01`~`_22`）② `VfxTable` 加一列（**必須 `Loop=1`、`Duration=-1`**）
③ 表B 那一列填上五欄。**程式不用動。**

### 三個元件

| 元件 | 做什麼 | 掛法 |
|---|---|---|
| `BloodlineAura` | 環繞電光：一顆無限循環的 Vfx 掛在玩家身上 | 玩家的子物件（同變身演出） |
| `BloodlineHalo` | 背後圓盤：**程式畫的**貼圖，自轉＋呼吸 | **獨立物件**（同 BlobShadow／CharacterGlow） |
| `BloodlineTrail` | 移動足跡：複製 sprite 或在腳下放 Vfx | 每個都是獨立物件 |
| `BloodlineOrbit` | 身體周圍浮空繞行的物件 | 玩家的子物件（位置每幀自己算） |

三層都由 `BloodlineSystem.ApplyTo` → `ApplyGodhoodFx` 收斂式套用，與換外型、換速度同一條路，
所以玩家物件重建（換圖、死亡回廣場）之後會自動重掛，沒有額外的補掛程式碼。

### ⚠ 五個踩過／繞過的坑（改這三層前必讀）

1. **常駐特效的排序不能用 `VfxTable` 的 `SortingOrder`。** 那是表演層的固定值（變身電弧 22050），
   短演出無所謂；常駐就會變成「玩家走到柱子後面、電光還飄在柱子前面」。`BloodlineAura` 每幀改成
   **與角色同一條 Y 排序算式**（`MapDepthSort.Order(transform.y + YSortByFeet.FeetYOffset)`）再 +1。
   ⚠ 刻意**不直接讀角色的 `sortingOrder`**——那是 `YSortByFeet` 在 LateUpdate 寫的，同為 LateUpdate 沒有順序保證。
2. **圓盤必須畫在角色之下。** 圓盤與身上的電光都是加色發光，疊在同一位置就是**零和**（**E13**）；
   但圓盤在背後、中央被角色不透明的身體擋住、只露外圈，兩層就不爭同一塊亮度。把 `SortOffset` 改成正值會踩到 E13。
3. **圓盤貼圖是 premultiplied（RGB = alpha）。** 所以透明區 RGB = 0，用 `AdditiveGlow` 才不會疊出一個方塊
   （佛光那個坑，**E12**）。要換成手繪圖的話，那張圖也得符合這個前提，否則要改用 `AuraGlow`。
4. **`Duration=-1` 的特效一定要有人 Destroy。** 這裡是 `BloodlineAura` 負責。而且**表格填錯會變成每幀生一顆**——
   特效播完自毀 → 元件看到不見了補生一顆 → 無限循環。已加防呆（連三次「生出來馬上就沒」就停用該層並印警告）。
5. **環要用平頂的 `Band`、不要用高斯的 `Ring`。** 高斯環在細的時候看起來像一條線，
   但一加粗就整條糊成一團暈——作者要的是「粗的線」不是「暈開的光」（2026-09-10 實機回饋）。
   `Ring` 留給「柔暈」那種本來就沒有明確邊界的層用。
6. **不要用 `Mathf.SmoothStep` 當 GLSL 的 smoothstep。** Unity 那支是「用平滑過的 t 在 from 與 to 之間插值」，
   不是「以 from/to 當門檻對 x 取值」。寫成 `Mathf.SmoothStep(0f, 1f, 已Clamp01的值)` 剛好等價，
   但只要門檻不是 0/1 就會**靜默算錯**。本檔自己寫了 `SStep(e0, e1, x)`，一律用它。見 [PROBLEMS.md](PROBLEMS.md) **E32**。
7. **殘影不能掛在玩家底下**（會跟著玩家走，就不是殘影了），而且要連 `flipX` 與 `lossyScale` 一起複製——
   角色圖是執行期 `Sprite.Create` 出來的（腳底 pivot），只抄 sprite 會得到面向相反或大小不對的殘影。

### 尺寸與位置由樣式決定（`StyleDefaults`）

「身光」（罩住整個身體的大圓）與「頭光」（只比頭大一點、貼在腦後）本來就是兩種東西，
所以直徑與圓心高度是**樣式的一部分**，不是一組全域數字：

| 樣式 | 直徑（×角色高） | 圓心上移（×角色高） | 誰在用 |
|---|---|---|---|
| `Disk` | 0.36 | 0.34 | 旱魃（頭光；2026-12-18 起沒有血統在用） |
| 其餘 | 1.15 | 0.18 | 該隱（身光） |

`Disk` 那兩個數字是**拿實機截圖量出來的**：角色可見高 216px、頭部落在上緣約 75px 內
⇒ 直徑 0.36 ≈ 77px（比頭大一圈）、圓心 0.34 ≈ 頭部中心。

元件上的 `DiameterRatio` / `CenterYRatio` 只在**取消勾選 `UseStyleDefaults`** 時才生效（微調用）。

### 兩個外觀旋鈕（`RingWidth` / `FillAmount`）

`BloodlineHalo.RingWidth` 是主環的粗細：0.10 ≈ 細線、**0.20 = 目前預設**、0.30 以上是厚重的光帶。
主環的半徑會**隨粗細自動往內縮**（`mainR = 0.86 - (w - 0.10) × 0.55`）——不縮的話加粗會讓環的外半部
撞上 r=1 的外緣柔化而被切平。

⚠ 這兩個旋鈕在 `Disk` 樣式下**意義不同**：`RingWidth` 變成「外緣柔化的寬度」、
`FillAmount` 變成「外緣要不要再亮一圈」。實心圓沒有環，自然也沒有環的粗細。

`FillAmount` 是圓盤內部的填充濃度：**0 = 只有環**（乾淨）、**0.35 = 目前預設**、1 = 中間補成一片實心的面。
對 Cracked 的日面、Crescent 的月面、Disc 的中央柔暈統一生效。中央大部分會被角色身體擋住，
所以它實際影響的是「身體兩側露出多少面」。

⚠ 這兩個值都會**重畫整張 512×512 貼圖**。`LateUpdate` 有偵測，所以 **Play 模式中拉滑桿就能即時看到變化**
（只有值真的變了才重畫，平常只是兩次浮點比較）；但別把它們接到每幀變動的東西上。

離線預覽圖在 `TempImage/BloodlineHalo/`（`halo_all.png` 四樣式總覽、`hanba_fill.png` 日面濃淡對照），
是拿同一套算式在 Python 重跑、模擬石板地上的 Linear 加色畫出來的。**改算式後想先看形狀不必進 Unity**，
但要記得把 `Shape()` 的改動同步過去，否則預覽會騙人。

### `Step` / `Ground`：腳下的一次性特效

與 `Fade` 的差別是**放什麼**：`Fade` 複製角色當下那格 sprite 當虛影，這兩種則是在**腳下**
（`FeetWorldPos`）放一個一次性的 Vfx。

**`Step` 與 `Ground` 的差別只有 pivot 怎麼對**：

| 樣式 | 對齊 | 給什麼用 | 誰在用 |
|---|---|---|---|
| `Step` | 底部貼齊腳底 | 立起來的東西（火焰、塵柱） | 芬里爾的火焰腳印 |
| `Ground` | 躺平貼地的東西（衝擊環、塵捲、裂痕） | 同上 | 泰坦的踏地揚塵 |

⚠ **兩者的 pivot 補償實測後是一樣的（都 0.5）。** 原本設計成「`Ground` 中心對齊腳底」，
理由是躺平的環圓心就該在腳的位置——但實機看起來一樣偏下（作者：「太下面了，跟之前芬里爾的狀況差不多」）。
原因是 **`FeetWorldPos` 已經是可見身體的最底緣**，任何往下延伸的東西都會跑到角色前面去，
跟它躺不躺平無關。樣式的區分先留著（語意上仍有意義，也還有 `FootFxYRatioOverride` 可各自覆寫），
但預設值目前相同。

⚠ **樣式決定的是「機制與怎麼對齊」，不是「用什麼素材」**——素材一律由 `TrailVfxId` 指定。
第一版把樣式命名成 `Fire` 是個錯誤：泰坦放的是衝擊環，卻得在表裡填 `Fire`。
（`Fire`／`Dust` 保留為 `Step` 的別名，舊資料不會壞。）

**火本身的一切都寫在 `VfxTable` 那一列**——動畫、幀率、壽命、排序。元件只負責「什麼時候放、放在哪」。
所以**要改火燒多久、多快熄滅，改 CSV 就好，不用動程式**：id 33 目前是 12 幀 @18fps ≈ **0.67 秒**燒完。

三個位置相關的參數在元件上（Play 中即時生效）：

| 欄位 | 預設 | 作用 |
|---|---|---|
| `FootFxSizeRatio` | 0.20 | 特效高度 = 角色高 × 此值 ×「VfxTable 那一列的 `Scale`」。<br>⚠ **每個腳步特效的相對大小調 VfxTable 的 `Scale` 欄**，不要動這個全域值。<br>⚠⚠ 縮放是按**高度**算的，扁素材的寬度會跟著放大好幾倍（泰坦的揚塵是 104×24，`Scale` 0.65 算出來是 0.46 高 × **1.98 寬**）——**看到小於 1 的 Scale 不代表畫出來比較小**，詳見 [VFX.md](VFX.md) |
| `StepPhaseA` / `StepPhaseB` | 0.25 / 0.75 | **腳踏地的兩個相位**。腳步特效跟走路動畫的幀同步，在跨過這兩點時各放一個。⚠ **表B 有填 `StepFrames` 時不用這兩個**，改成走到指定幀才放（一圈不只兩步的序列圖，例：芬里爾 6 步，見 §2） |
| `SpacingRatio` | 0.30 | 每走「角色高 × 此值」放一個。**只有殘影（`Fade`）和「拿不到走路幀」的退路才用它** |
| `FootSpread` | 0.05 | 左右腳相對**行進方向**偏多少。0 = 全部踩在正中線上 |
| `FootFxYRatioOverride` | -1 | **pivot 補償的覆寫**。留 -1 ＝ 依樣式自動（`Step` 0.5／`Ground` 0） |

⚠ **pivot 補償不是可有可無的微調。** `VfxManager` 生出來的 sprite 是**中心 pivot**，
直接擺在 `FeetWorldPos` 的話特效會有一半落在腳底線**以下**，看起來像踩在角色前面的地上而不是腳下
（2026-09-10 實機：作者回報「太下面了」，量出來火高 46px、角色高 213px，中心對齊等於低了 23px）。
**任何「在腳下／地面放特效」的地方都要記得補這半個高度**——但只對「立起來」的特效成立，
躺平的環（`Ground`）反而就是要中心對齊，抬了會往上飄。

⚠ **頻率跟動畫幀走，不跟距離走。** 用「走了多遠放一個」的話，一步會放幾個取決於移動速度——
泰坦 `WalkSpeed` 2、芬里爾 5，差 2.5 倍，調好一邊另一邊必定錯（作者回報泰坦「特效播太快」就是這個）。
改成問 `PlayerAnimator.WalkFrame`／`WalkFrameCount` 算出循環相位，在 `StepPhaseA`／`StepPhaseB`
跨越時各放一個 ⇒ **一個走路循環固定兩個，不管血統跑多快**。拿不到走路幀時才退回距離模式。

⚠ 左右偏移是**垂直於行進方向**算的，不是世界 X 軸——俯視角可以往任意方向走，
用 X 軸偏的話往上下走時腳印會排成一直線。

⚠ 排序走 `VfxTable` 的 `SortingOrder`＝**8**（地面特效那一層：在可走地上物之上、角色與立體地上物之下）。
這一層與環繞電光不同、**不需要每幀接管排序**——腳印是留在地上的一次性特效，本來就該被柱子擋住。

### `BloodlineOrbit`：身體周圍浮空繞行的物件（泰坦的碎石）

第四層，2026-09-10 加。與 `BloodlineAura`（一整張罩住身體的序列圖）的差別是**好幾個離散的小東西各自繞軌道**——
所以它是唯一會出現「東西轉到角色背後、又轉回身前」的層。泰坦的環繞碎石用它。

**三個讓它看起來是「繞著轉」而不是「貼在畫面上畫圈」的細節**：

1. **軌道要壓扁**（`Flatten` 0.38）。俯視角看一個水平圓，投影出來是扁橢圓。不壓扁的話石頭會沿正圓上下跑，
   看起來像在角色臉前面畫圈。
2. **前後要換排序**（關鍵）。轉到畫面**上方**＝身後 ⇒ 排序低於角色；轉到**下方**＝身前 ⇒ 高於角色。
   少了這一步就只是一圈貼在同一平面的東西。
3. **遠近縮放**（`DepthScale` 0.25）。後面的縮小、前面的放大。

可調參數都在元件上、Play 中即時生效：`Count`（顆數 4）、`RadiusRatio`（軌道半徑 0.40）、
`Flatten`、`HeightRatio`（軌道高度 0）、`Speed`（40 度/秒）、`SizeRatio`（單顆大小 0.13）、
`Bob`／`BobHz`（上下浮動）。

⚠ **`Count` 與 `SizeRatio` 兩個可以逐血統覆寫**（2026-09-13 加）：表B 的 `OrbitCount` / `OrbitSize`，
**留空／0 ＝ 用元件上的值**（所以泰坦那一列一格都不用填、行為完全沒變）。
會開這兩欄是因為泰坦是「一圈小碎石」、應龍是「單獨一顆大水球」——同一個元件要同時做出這兩種，
顆數與大小就不能寫死在元件上。其餘參數仍是全血統共用，之後有需要再照同一個方式開。

⚠ 素材那一列的 `SortingOrder` 對這層**不生效**（每幀被接管），與 `BloodlineAura` 同理。

### 環繞電光的間歇播放（`BloodlineAura.PulseGap`）

常駐電弧一直不停地閃會太吵、也把角色本身蓋掉（該隱那次退回的原因之一）。
`PulseGap`（預設 **2.5 秒**）讓它變成「**播一輪 → 留白 → 再播一輪**」；填 0 則維持無限循環。

作法是**播完一輪就讓它自毀，空檔過了再生一顆新的**。
⚠ 刻意**不是**把 renderer 關掉再打開——那樣動畫會在隱藏期間繼續跑，再現身時從播到一半的地方接，
看起來像卡了一下。重生才會每次都從第 0 幀開始。

「一輪多長」是元件從 `VfxTable` 算的（張數 ÷ `AnimFPS`），**改表格的幀率這裡自動跟上**，不必兩邊對。

⚠ 別把這個跟 `AnimFPS` 搞混：`AnimFPS` 是「同一輪播多快」（調它會讓電弧本身變慢，像慢動作），
`PulseGap` 是「兩輪之間隔多久」。要「閃一下、停一會、再閃一下」的是後者。

### 什麼時候顯示（idle / walk / attack 才開）

三層都只在 **idle / walk / attack** 這三種「站著的動作」顯示；一進入 **dead 幀的姿勢就整組關掉**，
回到那三種再開。判斷走 `PlayerAnimator.BodyFxVisible`。

**為什麼不是「對位對準一點」就好**：`dead/` 這組圖是[一圖三用](CHARACTER_SETUP.md)的——死亡、
**血統變身的倒下與爬起**都在用它。趴著的時候「頭」在**水平方向**的某一端，而圓盤的定位是
「從身體中心**往上**偏移」⇒ 往上偏多少都對不到躺著的頭。**這不是參數問題，是定位模型不成立**，
所以正解是關掉而不是硬對。（症狀：喝血統藥劑變身時人倒下了、旱魃的頭光還留在原地。）

判斷條件用的是 `PlayerAnimator.GeomState`——**與那三個幾何屬性（`VisibleHeight` / `FeetOffsetY` /
`BodyCenterOffsetY`）同一個真相來源**。它回 `Dead` 就代表「身體幾何已經換成趴姿」，
正好等於「特效的定位基準已經失效」的那段時間，不必另外定義一套狀態。

⚠ `BodyFxVisible` 是**白名單**（列出可以顯示的三種），不是「不是 Dead 就顯示」。
之後若加新動作（受傷、施法、被抓住…），白名單會讓它**預設關閉**，不會冒出「特效浮在半空」的意外；
確認那個姿勢對得到位再把它加進白名單。

**通則**：**任何「掛在角色身上、靠身體幾何定位」的持續型特效，都要問這個屬性。**
角色的姿勢會換，而「站著」的定位算式在躺著時不成立——這跟 `RefreshBodyScaledVisuals()`
那條（體型會變）是同一類問題的兩面：一個是尺寸會變，一個是姿勢會變。

### 位置與體型

全部走 §2「位置要用哪個座標」那三個屬性：圓盤與電光用 `BodyCenterWorldPos`、大小用 `ScaledCharacterHeight`。
**兩層「撐過體型變更」的效果已登記在 `PlayerController.RefreshBodyScaledVisuals()`**——例如芬里爾、
萊卡翁這類放大過的血統，不重建的話特效會停在舊尺寸（**E14**）。殘影不必登記：它每生一個都當場讀角色高度。
黑霧（`BloodlineMist`）也不必登記：它每幀讀 `ScaledCharacterHeight` 與 `BodyCenterWorldPos`。

### `MistStyle`：身後黑霧（`BloodlineMist`，2026-11-09，酆都大帝）

作者要的是「身上不斷散發黑霧，黑霧能凝結成骷髏頭」。拼法：

| 部件 | 檔案 | 說明 |
|---|---|---|
| 元件 | `Scripts/Gacha/BloodlineMist.cs` | 照 `BloodlineHalo` 的模式：獨立物件（parent＝玩家的父節點）、1×1 白點 sprite 用 localScale 撐成 quad、`SortOffset=-1` 畫在角色之下、`BodyFxVisible` 為 false 時整層關 |
| shader | `Resources/Shaders/BloodlineMist.shader`（`Custom/BloodlineMist`） | **複製 `BloodMist`（血霧衛士）的骨架**，原檔不動。兩張煙霧密度圖 `UI/BossIntroPanel/BossIntroPanel_Smoke1/2` ＋ domain warp；改成往上竄的焰形、整體往上流、本體近黑、只有最外緣一窄條紫色冥光 |
| 骷髏貼圖 | `Resources/VfxEffects/BloodlineMist/soul_skull.png` | 256×256，RGB＝灰階亮度、A＝形狀（ChatGPT 產＋去背；原始檔當時在 `TempImage/bloodline_Netherborn/fx/`（2026-11-13 隨 TempImage 清除，成品即此檔）） |

**骷髏的一輪**（全在元件 Inspector 可調，`Time.deltaTime` 驅動 ⇒ 暫停會凍住）：
等待 `SkullWaitMin`～`SkullWaitMax`（2.5～4.5 秒）→ 凝結 `SkullFormTime` 1.2 秒（shader 拿 SmokeB 當溶解門檻，霧一絲一絲聚成骷髏）
→ 停留 `SkullHoldTime` 1.0 秒 → 散去 `SkullFadeTime` 1.5 秒（上方先散、整顆往上飄 `SkullDrift`）。左右肩後輪流出現。

**大小與位置**（元件欄位，× 角色高度）：quad 寬 `WidthFactor` 1.7、高 `HeightFactor` 1.55、中心 `CenterAboveBody` −0.125（身體中心往下）；
骷髏中心 `SkullUv` (0.37, 0.74)（quad 的 uv，約肩膀高度，另一側自動鏡射）、`SkullDrift` 0.14、大小 `SkullSize` 0.24（佔 quad 寬；shader 用 `_SkullPos.w`＝寬/高修正成正方形）。
最初（高 2.4、中心 +0.30、骷髏 y 0.56）是 2026-11-09 用**該隱 idle** 在 numpy 預覽裡對的；同日放進酆都正式序列圖實機看，霧頂約 1.5 個角色高，作者要約 1.2 ⇒ **底部不動、頂端往下收**成上面的數字（骷髏換算到同樣的世界高度）。⏳ 待作者再看一次。

**顏色與霧的濃淡在 shader 的 Properties**（不在表格——目前只有一個樣式）：`_DeepColor` sRGB(5,3,9)、`_GlowColor` (96,48,156)、`_SkullColor` (140,122,180)、
`_RimAmount` 0.55（輪廓冥光）、`_WispBoost` 0.35（紫色細絲）、`_BodyTint` 0.15、`_DensityLo/Hi` 0.10／0.85、`_FogMinAlpha` 0.55、`_MaxOpacity` 0.95、`_InnerRadius/_OuterRadius` 0.10／0.33。
⚠ 材質是元件執行期 new 出來的，Play 中在 Inspector 調不到 ⇒ 改 shader 檔的預設值後重進 Play。

⚠ 三個調參時踩過的坑（numpy 預覽四輪，照同一套算式＋真密度圖＋該隱合成在暗底上看）：
① **純黑在暗地板上讀不出形狀**——一定要留一窄條紫色勾邊（`_RimAmount`）。② 勾邊一寬、或本體帶太多紫，整團就變成「紫火」，不是黑霧。
③ 骷髏的 uv 要用寬高比修正（quad 是 1.7×2.4，不修會變成長臉）。
對照腳本 `tools/art/bloodline_Netherborn/fx/preview.py`：**改 shader 算式要兩邊一起改**，否則預覽會騙人。

---

#### `LustHeart`：半透明粉霧＋愛心（2026-12-10，七宗罪－色慾 172）

作者要「跟酆都一樣常態在身後的特效，粉色氣息加上愛心」。**同一個元件、同一支 shader**，多一個樣式：

| 部件 | 內容 |
|---|---|
| 霧 | 元件 `ApplyPalette()` 在建材質時覆寫 shader 參數（SoulSkull 不覆寫＝Properties 預設值，酆都外觀完全不變）：`_DeepColor` sRGB(235,125,185)、`_GlowColor` (255,185,225)、`_SkullColor`（愛心亮部）(255,215,235)、`_BodyTint` 0.50、`_WispBoost` 0.20、`_RimAmount` 0.30、`_Scatter` 0.14、`_FogMinAlpha` 0.08、`_MaxOpacity` 0.45、`_DensityLo/Hi` −0.10／1.30（濃淡變化平緩，不像大理石紋）、`_TexScale` 0.8、`_WarpAmount` 0.08（煙紋放大變柔）。顏色由元件自己轉線性、用 `SetVector` 送（E11）。 |
| 大愛心 | 貼圖 `Resources/VfxEffects/BloodlineMist/lust_heart.png`（256×256、RGB＝灰階亮度、A＝形狀；GPT 照骷髏貼圖的畫風產「煙凝成的愛心」，黑底 → 亮度當 alpha；**開了 mipmap**，小愛心才不閃）。走骷髏同一個狀態機與時間（等 2.5～4.5 秒 → 凝結 1.2 → 停 1.0 → 散 1.5，左右肩輪流）；位置 `HeartUv` (0.37, 0.57)、大小 `HeartSize` 0.25（約肩膀高度）；散射加光 `_EmblemGlow` 0.18（骷髏 0.10）。 |
| 小愛心 | 常態從霧裡往上飄：每 `SmallSpawnMin～Max` 0.5～1.1 秒生一顆、同時最多 4 顆（shader `_SmallHearts[4]`，元件每幀用 MPB `SetVectorArray` 餵 xy＝uv、z＝大小、w＝不透明度）；出生在兩側腰到胸口（x 0.22～0.40／0.60～0.78、`SmallSpawnYMin～Max` 0.22～0.42，正中央會被身體擋住所以避開）、往上 `SmallRise` 0.12 uv/秒、左右擺 `SmallSway` 0.025、壽命 2.0～2.8 秒、大小 0.068～0.10 並從 0.85 倍長到 1.15 倍；前 0.3 秒淡入、後 40% 淡出。顏色＝`_GlowColor`→`_SkullColor` 依貼圖亮度。 |

- 作者在 numpy 預覽裡比過兩種色調（A＝暗紫紅本體＋粉邊光、B＝半透明粉煙），**選 B**（2026-12-10，`TempImage/bloodline_Succuborn/fx/lust_mist_AB.png`）。對照腳本 `tools/art/bloodline_Succuborn/fx/preview.py`：**改 shader 算式或 `ApplyPalette` 的數值要兩邊一起改**。
- 小愛心在 shader 裡**不走 if 分支**（4 格都取樣、w=0 的格子乘掉）：取樣放分支外 mipmap 的導數才正確。酆都沒設陣列 ⇒ 全 0 ⇒ 沒影響（只多 4 次取樣）。
- **霧團位置自己一組**（2026-12-10 作者實機截圖：照酆都的排法，粉霧在腳下拖很遠、頭上反而沒有——黑霧在暗地板上看不出腳下那一截，粉霧看得一清二楚）：`LustWidthFactor` 1.5／`LustHeightFactor` 1.55／`LustCenterAboveBody` **+0.18**（酆都 −0.125），整團往上搬 0.3 個角色高、底部收在腳底、頂端蓋過頭頂；`ApplyPalette` 另把 `_TopFade0` 0.55→0.68、`_TopNarrow` 0.55→0.70（頭上留一點氣息）。愛心的 uv 跟著換算，世界位置與大小不變。前後對照 `TempImage/bloodline_Succuborn/fx/lust_mist_layout_cmp.png`。
- ⏳ 未實機。shader 沒辦法離線編譯，只驗了 C#（Roslyn 帶／不帶 `UNITY_EDITOR` 0 錯誤）。

---

### `GhostStyle`：身邊幽靈（`BloodlineGhost`，2026-11-12，饕餮）

作者要的是「水墨饕餮圖那種只有頭、拖著煙尾的幽靈，兩條一左一右在饕餮身邊若隱若現，有時左、有時右、有時一起」。拼法照 `MistStyle` 的骷髏：

| 部件 | 檔案 | 說明 |
|---|---|---|
| 元件 | `Scripts/Gacha/BloodlineGhost.cs` | 兩個獨立物件（`BloodlineGhost_L／_R`，parent＝玩家的父節點），各一個 1×1 白點 quad；`SortOffset=-1` 畫在角色之下；`BodyFxVisible` 為 false 時收掉、爬起來重排一輪 |
| shader | `Resources/Shaders/BloodlineGhost.shader`（`Custom/BloodlineGhost`） | 溶解手法抄 BloodlineMist 的骷髏（煙霧密度圖當門檻）；**離頭越遠 domain warp 越大**＝尾巴像煙一樣擺、臉幾乎不動；外圍一圈暗紅微光（8 點模糊 alpha 減本體）讓墨在暗地板上讀得出輪廓；整隻不透明度緩慢起伏＝若隱若現；散去時尾巴先散、頭最後 |
| 貼圖 | `Resources/VfxEffects/BloodlineGhost/taotie_ghost.png` | 512×512，RGB＝灰階（墨 0、留白 1）、A＝形狀。ChatGPT 產的**原創**水墨饕餮頭（作者給的參考圖是別人的作品，只拿來描述風格）；洋紅底 → 墨的濃度當 alpha、被墨包住的洋紅（眼、牙、雲紋）填成留白。原檔與處理在 `TempImage/bloodline_Gluttonborn/fx/` |

**一輪**（元件 Inspector 可調，`Time.deltaTime` 驅動）：兩隻都散完 → 等 `WaitMin`～`WaitMax`（1.5～3.5 秒）→ 抽這一輪：`BothChance` 0.3 兩隻一起（第二隻晚 `BothStagger` 0.4 秒），其餘左右各半 →
每隻：凝結 `FormTime` 1.0 秒 → 停留 `HoldMin`～`HoldMax`（1.6～3.2 秒，上下浮動 `BobAmount` 0.035、左右晃蕩 `SwayAmount` 0.08／`SwaySpeed` 0.28 趟每秒，兩個頻率疊加、兩隻相位不同；2026-11-12 作者要求加）→ 散去 `FadeTime` 1.3 秒（往上飄 `FadeDrift` 0.10）。

**大小與位置**（× 角色高度）：邊長 `GhostSize` 0.6、離身體中心水平 `SideOffset` 0.56、比身體中心高 `HeightAboveBody` 0.22。貼圖的墨煙往右上飄 ⇒ `TailToLeftInTexture`=false，**左邊那隻鏡射**，兩隻尾巴都往外。
顏色在 shader Properties：墨 sRGB(8,6,8)、留白 (225,216,196)、微光 (112,20,20)；`_Opacity` 0.88、`_Flicker` 0.35、`_HeadUv` (0.5, 0.36)、`_TailStart` 0.26、`_TailWarp` 0.07。
對照腳本 `tools/art/bloodline_Gluttonborn/fx/preview.py`（饕餮 idle 第一幀合成在暗底上）：**改 shader 算式要兩邊一起改**。

### `FamiliarStyle`：隨從（`BloodlineFamiliar`，2026-11-24，墨子）

作者要的是「一隻木頭機關老鷹停在墨子**裸露那邊的肩膀**上，時不時飛出去轉一圈再回來停好；墨子死亡往前跪下時老鷹直接飛走消失」。這是墨子唯一的神格特效（一個血統一層）。⏳ **已用 Roslyn 編譯（主遊戲有／無 UNITY_EDITOR、Editor）0 錯誤，未實機看過。**

| 部件 | 檔案 | 說明 |
|---|---|---|
| 元件 | `Scripts/Gacha/BloodlineFamiliar.cs` | 獨立物件 `BloodlineFamiliar_<Key>`（parent＝玩家的父節點），一個 SpriteRenderer，材質與排序圖層跟宿主一樣；停棲與降落時畫在宿主前面（+1），繞圈的上半圈畫在後面（−1） |
| 表 | `Assets/Data/FamiliarTable.csv`（`FamiliarTable.cs`） | 一列一種隨從：序列圖資料夾、大小、各動作大小補正、爪子位置、起飛／降落的關鍵幀、停多久、繞圈參數。欄位說明在 CSV 檔頭註解 |
| 停棲點 | `Assets/Data/FamiliarAnchorTable.csv` | Key＝`characters/<SpriteFolder>/<動作>`，每幀一組 `X:Y`（座標慣例同影子錨點：X 相對畫布中心、Y 從畫布底）。墨子 idle／walk 是第 1 幀手標＋`TempImage/bloodline_Machinaborn/tools/track_point.py` 追蹤；**attack 是手標**（墨子攻擊時轉身，追蹤會跟丟） |
| 提供者 | `Scripts/Gacha/FamiliarTableProvider.cs` | ⚠ 要掛在 GameManagers、把兩張 CSV 拖進去；沒掛時編輯器直接讀 Assets/Data（會印警告），**build 裡隨從不會出現** |
| 序列圖 | `GameAssets/Main/Characters/SequenceImage/Machinaborn/Companions/MoziEagle/{idle,takeoff,fly,glide,land}/`（2026-11-25 從 `SequenceImage/Companions/` 搬進所屬系列，作者慣例：`SequenceImage/` 底下每個資料夾＝一個系列） | 作者 AutoSprite 做（基準圖 `ArtSource/Bloodlines/Machinaborn/MoziEagle_*.png`）。glide 只留第 22～25 張（前面都在拍翅）、land 刪掉第 10～15 張（落地後趴下亂拍），刪掉的在專案根 `_to_delete/MoziEagle_2026-11-24/` |

**對位**：停棲點換成世界座標照抄 `BlobShadow`——用宿主**當下那張 sprite** 的 rect／pivot／PPU、lossyScale、flipX 換算，所以 `BodyScale`、walk／attack 的體積正規化、翻面都自動跟上。宿主的動作與幀號從 `PlayerAnimator.CurrentAnimState／CurrentFrameIndex` 取（2026-11-24 為了這個加的兩個唯讀屬性）。隨從自己是「爪子」踩在點上，不是圖中心。

**一輪**：停棲（idle，`WaitMin`～`WaitMax` 6～10 秒）→ 起飛（takeoff，第 1～8 幀爪子還釘在肩上，第 9 幀離肩、沿曲線飛到繞圈起點，播到第 12 幀）→ 繞墨子頭頂一圈（扁橢圓，`LapTime` 2.8 秒，半徑 0.75×0.22 角色高、中心在腳底上方 0.95 角色高；這一圈的 30%～65% 播 glide，其餘播 fly；面向右時逆時針、面向左時順時針）→ 降落（land，第 7 幀爪子碰到肩膀）→ 停棲。
**宿主倒下**（死亡、變身倒地、爬起中）→ 往宿主背後上方飛走、`FlyAwayTime` 1.2 秒淡出；**宿主站起來（復活）後直接停回肩上**。主角被藏起來（劇情 hidePlayer 等）→ 立刻隱藏。

**大小**：停棲時可見高＝角色高 × `Size` 0.18（作者 2026-11-24 看示意圖定：比 22% 小一點）。AutoSprite 各動作的鳥大小不一（takeoff／land 用縮到 60% 的停棲圖做、fly／glide 用 80% 的展翅圖做），所以每個動作另有大小補正：takeoff／land 1.65、fly／glide 1.43（由各動作停棲幀與飛行幀的面積比算出）。

**要調什麼改哪裡**：大小 `Size`；停棲點整體偏移 `PerchOffsetX／Y`（× 角色高，X 往面向那邊為正）；某一幀踩歪就改 FamiliarAnchorTable 那一組數字；多久飛一次 `WaitMin／WaitMax`；繞圈大小與高度 `LapRadiusX／Y`、`LapHeight`。改 CSV 後重進 Play 生效。

**加一隻新的隨從**：序列圖放 **`SequenceImage/<系列>/Companions/<名字>/`**（隨從跟著所屬系列走，不要在 `SequenceImage/` 根層另開資料夾），FamiliarTable 的 `Folder` 填 `<系列>/Companions/<名字>` → FamiliarTable 加一列 → 宿主的每個動作在 FamiliarAnchorTable 加停棲點 → 表B 填 `FamiliarStyle`。程式不用改。

### `TentacleStyle`：虛空觸手（`BloodlineTentacle`，2026-11-25，克蘇魯）

作者要的是「三階角色背後有虛化的章魚觸手往周邊甩動」。經過 10 版模擬定稿（2026-11-25 同日）：
- v1～v4 做成「蓄力→拍到左右地面→波紋」⇒ 作者：**不要打地面**，「想像活章魚被人類拿著想掙脫的那種感覺」；也不要固定節奏（「像在打鼓」）。
- v5 改成空中亂舞 ⇒ 「只是在擾動，沒有大力甩脫的力道感」⇒ v6～v7 改成**甩鞭**（根部猛甩、尖端最後甩過去、甩過頭彈回），角度再大再快 ⇒ v8 作者要「速度放慢一半」＝定稿速度。
- 作者定規格：**左右各三條**、**每 20～30 秒隨機出現一次、只看時間**、每次凝結 0.3 秒 → 亂甩 3 秒（每次都重新亂數）→ 從尖端溶解 0.5 秒。**只是特效、不打怪。**

| 部件 | 檔案 | 說明 |
|---|---|---|
| 元件 | `Scripts/Gacha/BloodlineTentacle.cs` | 獨立物件 `BloodlineTentacle`（parent＝玩家的父節點），一個 MeshRenderer，**每幀重建一個網格**（六條帶子＋甩得快時的殘影），`SortOffset=-1` 畫在角色之下、排序圖層跟宿主；`BodyFxVisible` 為 false 時收掉並重新倒數 |
| shader | `Resources/Shaders/BloodlineTentacle.shader`（`Custom/BloodlineTentacle`） | 帶子貼皮＝電龍身體那套（DIPAN_VFX §4e）；虛化＝BloodlineGhost／Mist 的煙霧密度圖（斑駁半透明、凝結門檻、散去尖端先散、外緣往尖端流的暗紫煙絲、青色輪廓光）。premultiplied |
| 觸手皮 | `Resources/VfxEffects/BloodlineTentacle/tentacle_skin.png` | 512×360，左右無縫（4 個吸盤週期）、上緣＝背（青綠肉＋暗紫血管）、下緣＝粉色吸盤；`.meta`＝Default、**Wrap U＝Repeat**、Wrap V＝Clamp、mipmap 開。ChatGPT「燃燈劫」專案產（白底；附克蘇魯圖當配色參考），去背＝**逐欄找上下輪廓、內部全不透明、只有輪廓 2px 用白底反推**（背上有淺灰高光，整張用白底反推會把高光變透明）；原圖 `TempImage/bloodline_Eldritchborn/fx/tentacle_skin_gpt.png`，處理腳本 `tools/art/bloodline_Eldritchborn/fx/make_skin.py` |

**動作**（全在元件 Inspector，數字是定稿值；角度 0＝水平往外、90＝往上，左右各自「往外」，面向改變整組鏡射）：
- **三層**（`Layers`，× 角色高）：肩 根高 0.70／長 1.55／根寬 0.095／角度 −15～118；背中 0.58／1.45／0.088／−50～100；腰 0.46／1.30／0.080／−70～62。根部水平位置在身體輪廓內（背側 −0.06～−0.12、面前側 +0.03～+0.07），被角色蓋住，看起來像從背上長出來。尖端寬＝根寬 × 0.16。
- **甩鞭**：根部方向在那一層的範圍內甩到新方向（跟現在差 ≥ `MinSwing` 100 度）、`SwingTime` 0.16～0.28 秒、ease-out-back `Overshoot` 1.9 甩過頭彈回 → 停 `Hold` 0.04～0.44 秒 → 下一甩；**每一節的角度＝根部「s × lag 秒前」的角度**（`Lag` 0.18～0.26，每條出生時抽）⇒ 鞭子從根傳到尖；甩得越快尾段往反方向拖（`Drag` 0.09／度每秒）。再疊上 Perlin 捲曲（±240°×s^1.6）、沿身體傳的扭動、0.86～1.0 伸縮。
- **透明度**：平常 0.42，甩得越快越實（最多 +0.33）；甩動角速度 > 175 度/秒時多畫一層 0.07 秒前的殘影（最多 0.18）。
- **節奏**：`IntervalMin/Max` 20～30 秒、變身後第一次 `FirstDelay` 2～4 秒；`FormTime` 0.3、`ShowTime` 3、`FadeTime` 0.5；六條凝結先後差 0～0.08 秒。

**顏色**在 shader Properties：`_SkinBright` 2.2（皮本身偏暗，暗地板上要調亮，同黑龍「鱗片調亮」）、輪廓光 sRGB(70,225,210)×0.45、煙絲 (40,22,52)×0.45、`_GlowWidth` 1.6（要跟元件常數一致）。

對照模擬：`tools/art/bloodline_Eldritchborn/fx/sim3.py`（動作，`SKIN=…/tentacle_skin.png SKIN_BRIGHT=2.2 python3 sim3.py out.gif`；需要同資料夾放 `Cthulhu.png`、`BossIntroPanel_Smoke1/2.png`）＋`sim.py`（帶子渲染 `render_tentacle`＝shader 的 numpy 版）。**改 shader 或元件算式要兩邊一起改**，否則預覽會騙人。
⚠ 克蘇魯的序列圖目前還是暫代天使；正式圖到了要實機看一次根部位置（`Layers` 的 `BackX／FrontX／RootY`）。

### `ArcStyle`：身邊電弧（`BloodlineArc`，2026-12-07，化神期）

作者要的是「在身邊交織、不斷閃爍出現的電弧」（參考圖是動畫角色周身纏著電光那種）。原本想給維達爾（黑色），作者看過後改成**化神期、藍色**，並**拿掉化神期原本的環繞特效**（`AuraVfxId` 37「化神期・青雷」序列圖；圖檔 `Resources/VfxEffects/BloodlineAura/DivineForm/` 沒刪，VfxTable 37 也還在）。

- **全部程式產生、不用圖**：`Scripts/Gacha/BloodlineArc.cs`＋`Resources/Shaders/BloodlineArc.shader`。鋸齒網格與亂數做法同誅魔之刃的黑色閃電（`ChainBladeStrike.BoltTrail`）。
- **電弧從哪來**：身體＝腳底往上 0.52×身高為中心、半徑 0.21×／0.50×身高的橢圓；每條在橢圓上挑角度（頭 20%、兩側手臂一帶 45%、下半身 25%、其他 10%）。
  - **繞身弧**（75%）：沿橢圓掃 14°～38°、半徑 0.70～1.08（＜1 的壓在身上）、上下抖＋鋸齒；三成長一根往外的小分岔。
  - **火花**（25%）：從橢圓上往外斜竄 0.08～0.17×身高。
- **節奏**（2026-12-07 作者：出現太頻繁、閃太快 → 減到 1/4 → 再減一半 → 再加快 1/3＝最初的 1/6）：每條活 0.36～0.96 秒（原 0.06～0.16），一出現最亮（閃現）、中間閃爍、最後三成淡掉；形狀每秒重抽 5 次（原 30）。平時每秒生 6.67 條（原 40；同時仍約 4～5 條，因為每條活得久），每 4.8～12 秒再爆一叢 4～6 條（原 0.8～2 秒）。
- **前後兩層**：55% 畫在角色前面（排序 +2）、其餘在後面（-1），才有纏在身上的感覺。
- **樣式**（程式裡 `BloodlineArc.StyleOf`）：`BlueArc`＝白藍細芯＋藍外暈、**純加色**；`BlackArc`＝黑芯＋極淡暗紅外圍、**蓋上去**（加色畫不出黑，同 ChainBolt）。
- 同觸手的慣例：獨立物件（parent＝玩家父節點）、位置大小用 `FeetWorldPos／ScaledCharacterHeight`、趴下倒地整層關、暫停時凍住。
- 預覽：`tools/art/bloodline_SpiritRoot/fx/preview_arc.py`（numpy 照抄算式；改 C# 要兩邊一起改）、`preview_arc.png`。
- **手感都在元件的 public 欄位**（Inspector 可即時調）：`SpawnPerSec`（密度）、`LifeMin/Max`、`Burst*`、`RadiusX/Y`（離身體多遠）、`Width`、`Jag`、`FrontChance`。

### `RiftStyle`：夾縫閃爍（`BloodlineRift`，2026-12-07，維達爾）

作者要的是「身體慢慢消失，像電視雜訊——一條條平行的區塊隨機消失，快要全部消失時又隨機恢復，像身在兩個世界的夾縫」，比照克蘇魯觸手每隔一段時間演一次。numpy 預覽看過後定：**粗細一致**、**走路也要演**、閃爍錯位與殘留雜訊都加。

- **改的是角色本身的圖**：`Custom/SpriteFlash` 新增 `_Rift*` 參數（`_RiftOn`=0 整段跳過，其他角色逐位元不變）＋帶子狀態陣列 `_RiftVis`／`_RiftShift`（16 條，`RIFT_N`）。參數一律經 **`HitReactionHandler.SetRift`／`ClearRift`** 寫——這個 renderer 的 MPB 只有 `ApplyPropertyBlock` 一個寫入點（整包覆蓋的老坑，同充能、狀態染色）。
- **帶子照世界高度切**（腳底＝0、身高＝1，範圍 −0.04～1.10），不照貼圖 uv：序列圖每幀裁切不同，照 uv 切帶子會跟著動畫跳；照身高切，idle、走路、攻擊都穩。shader 頂點多傳一個世界座標。
- **一次表演**（`Scripts/Gacha/BloodlineRift.cs`）：0～1.2 秒每條隨機挑時刻消失 → 停 0.3 秒（只剩上半、下半各一條隨機，免得只剩一把劍浮在空中）→ 1.5 秒隨機恢復。每條消失前／恢復後 0.15 秒快速閃爍（每秒 24 次）＋左右錯位（最多貼圖寬 3.5%）。消失的帶子留零星灰白雜訊點（不透明度 0.18，只長在原本有身體的地方，每秒換 20 次）。
- **節奏**：每 20～30 秒一次，變身後 2～4 秒先演第一次（同觸手）。趴下倒地中止、恢復完整；暫停時凍住。
- 只是外觀：碰撞、受擊、攻擊都不受影響。
- 預覽：`TempImage/vidar_glitch/preview_glitch.py`（numpy 照抄；改算式兩邊一起改）、`vidar_rift_idle.gif`／`vidar_rift_walk.gif`。手感都在元件 public 欄位（Inspector 可即時調）。

---

### `TailStyle`：九尾開屏（`BloodlineFoxTail`，2026-12-08，九尾天狐）

作者要的是「類似克蘇魯觸手，但換成狐狸尾巴：多條尾巴從背後像孔雀開屏一樣展開，開屏後每條尾巴分裂成櫻花瓣落下」。
作者定的四點：**實體尾巴**（不是半透明靈光）、**從背後繞過頭頂排成大半圓**、**淡粉色櫻花**、**花瓣落到腳底地面才淡出**。
先用 numpy 模擬給作者看 GIF，作者回「如果能做得一樣就太棒了」⇒ 遊戲版逐項照模擬。

| 部件 | 檔案 | 說明 |
|---|---|---|
| 元件 | `Scripts/Gacha/BloodlineFoxTail.cs` | 骨架同 `BloodlineTentacle`（獨立物件、每幀重建網格、`BodyFxVisible` 為 false 時整個收掉）。**兩個 renderer**：後層（−1）＝尾巴＋落點在角色後方的花瓣；前層（+2）＝落點在腳底前方的花瓣。花瓣出生後留在世界上，前後層**每幀**依「落點 vs 目前腳底」重新分，角色走開也不穿幫 |
| shader | `Resources/Shaders/BloodlineFoxTail.shader`（`Custom/BloodlineFoxTail`） | 一支畫兩種（`uv2.y`）：尾巴的毛色全部程式算（毛流、兩條毛溝、根部陰影、白尾尖、外框），崩解＝逐像素小格各自碎掉＋前緣染粉；花瓣形狀也是程式算（寬度曲線＋尖端 V 形缺口，三層粉色）。**不用任何貼圖**。顏色用 sRGB 數值算、最後才轉線性（跟模擬一致，PROBLEMS E11 同源） |
| 預覽／驗證 | `tools/art/bloodline_Qingqiuborn/fx/port_check.py` | 把 C#＋shader 逐行翻成 numpy、逐像素光柵化：畫 7 個關鍵時間點（含面向左），加 `gif` 參數輸出整段 GIF（＝遊戲裡的樣子）。**改元件或 shader 的算式要連它一起改** |
| 舊模擬 | `tools/art/bloodline_Qingqiuborn/fx/sim_tails.py` | 第一版的方格快速預覽；尾巴造型已過期，只剩花瓣與時間軸參考價值 |

**動作**（全在元件 Inspector，數字是定稿值；長度單位＝× `ScaledCharacterHeight`，原點＝腳底，面向右為準、面向左整組鏡射）：
- **根部**＝原圖後腰：`RootX` −0.14（樞軸是畫布中心，所以是畫布中心往後 0.14 身高）、`RootY` 0.39。
- **尾巴造型（第二版，同日重做）**＝原圖那叢尾巴的「火焰／逗號」形：`Length` 1.2、`Width` 0.40（最寬處總寬），根部往上鼓到 32% 處最寬（圓肚子）、之後快速收細成細尾尖；**九條都順時針捲**（彎曲集中在後半段，尾尖往上勾，跟原圖同向；面向左時跟著鏡射），外彎側佔寬度 62%、兩撮圓滑毛簇，內彎側 38%、一撮。- **厚度與毛茸茸（第三版，同日再加強）**：作者看了第二版仍說「沒有厚重感、毛茸茸的感覺，看起來是薄薄的一片」，加了四樣：
  ① **毛邊**：網格往外多留 `Fur` 0.24 一圈，shader 在裡面長出一根根往尾尖傾斜、長短亂數、成簇（有的地方蓬、有的地方順）、末端漸透的毛尖；
  ② **圓柱體光影**：把橫向當圓柱法線，光從外彎側＋正面來，內彎側一條陰影帶；
  ③ **短毛絲**：橫向 20 根、沿長度斷成一段段、每段亮度不同（不是整條相連的長條紋）；
  ④ **尾巴之間的投影**：每條尾巴本體之前先畫一條偏右下（`ShadowOffset` 0.018／−0.030）、寬一點（`ShadowWiden` 1.12）的柔和暗帶，把已經畫好、在它後面的尾巴壓暗（濃度＝shader `_ShadowAlpha` 0.45）。另外保留三筆往尾尖收攏的毛束、根部陰影、尾尖偏白。
  ⚠ 毛尖第一版是對稱三角形、密度 55 根，看起來像鋸齒／薊草的刺；改成 30 根、往尾尖傾斜、成簇、末端漸透才像毛。
  ⚠ **第一版被作者退：「太像白色的海帶」**——又細又長（長寬比約 7:1）、幾乎不彎、14 條平行毛流＋兩條毛溝、兩側一整排波浪邊。教訓：狐尾的辨識度在**輪廓**（胖、短、強烈彎曲、尖勾）與**收攏的毛束**，平行長條紋＋均勻波浪邊是海草的語彙。
- **開屏**：九條從 `StartAngle` 128°（原圖那叢尾巴的方向）長出，依序（`OpenStagger` 0.05 秒）甩到 `AngleBack` 172°～`AngleFront` 20° 均分的方向（前端從 8° 提高到 20°：順時針捲之後，太前面的幾條會往下垂），`OpenTime` 0.55 秒、ease-out-back `OpenOvershoot` 1.5 彈一下；沿尾巴傳一點擺動。畫的順序兩側先、中間朝上的最後。
- **展示** `ShowTime` 1.5 秒（角度 ±3° 輕擺）→ **崩解** `DissolveTime` 0.8 秒：前緣從尾尖掃到根（ease-in 1.4 次方），九條開始時間在 0～`DissolveStagger` 0.32 秒間打散。
- **花瓣**：每條 `PetalsPerTail` 30 片，出生位置先抽好、前緣掃過才出生；往外法線推一下＋往上飄一點 → 重力到終端速度、左右飄、自轉、翻面（左右壓扁）；落點＝腳底 ±0.1 身高的地面（有前後深度），落地停住、平躺（上下壓成 0.55）、`LandFadeStart` 0.35 秒起淡出到 `LandFadeEnd` 1.1 秒。
- **節奏**：`IntervalMin/Max` 20～30 秒、變身後第一次 2～4 秒；一場最長 15 秒（保險絲）。

**顏色**在 shader Properties（數值＝模擬的 sRGB）：尾巴暗部 (92,84,82)／根部 (150,139,133)／尾段 (222,211,201)／白尾尖 (240,234,226)／外框 (62,55,55)／崩解染粉 (246,182,202)；花瓣外圈 (236,150,178)／本體 (250,192,210)／中心 (255,226,235)。

### `WingStyle`：六翼虛影（`BloodlineWingGhost`，2026-12-08，路西法）

作者要的是「跟天狐一樣：背後三對翅膀後面出現對應的虛影，朝各自原本的方向刺出並放大（黑色那邊黑色大翅膀、白色那邊白色大翅膀，半透明），之後化成黑白羽毛往下飄落」。
（原本還有「朝鏡頭用力扇一下」，作者看完研究後拿掉。）作者定：黑翼加紫色輪廓光、白翼淡白金光暈；觸發比照天狐（只看時間）；翅膀素材先請 GPT 畫、不像再用原稿裁。

| 部件 | 檔案 | 說明 |
|---|---|---|
| 元件 | `Scripts/Gacha/BloodlineWingGhost.cs` | 骨架同 `BloodlineFoxTail`（獨立物件、每幀重建網格、`BodyFxVisible` 為 false 時整個收掉；後層 −1＝虛影＋落點在角色後方的羽毛、前層 +2＝落點在腳前的羽毛，每幀依目前腳底重分）。六片翅膀的位置寫在 Inspector 的 `Slots`（idle 第 1 張量的根點、尖點，× 角色高）；兩張翅膀圖的根尖點與 64 個羽毛出生點候選是離線算好的常數 |
| shader | `Resources/Shaders/BloodlineWingGhost.shader`（`Custom/BloodlineWingGhost`） | 一支畫兩種（`uv2.y`）：虛影＝貼翅膀圖、從翼尖往根崩解（2D value noise 碎裂帶、前緣泛光色）、輪廓光 24 點取樣**只留輪廓外圍**；羽毛＝形狀全程式算（微彎、根部只有羽軸、右半亮面、裂口、黑羽紫光暈）。premultiplied |
| 翅膀圖 | `Resources/VfxEffects/BloodlineWingGhost/wing_black.png`／`wing_white.png` | ChatGPT「燃燈劫」專案 1 次額度：一張 3:2 洋紅底並排畫黑、白單翼（根在左、往右上展開），附原稿裁下的六片翅膀當參考；整張洋紅色距去背（翅膀沒有紫色，所以全圖做）後左右切開。`.meta`＝Default、Clamp、mipmap 開。原圖 `TempImage/bloodline_Angelborn_fx/work/wings_gpt_v1.png` |
| 模擬 | `tools/art/bloodline_Angelborn/fx/sim_wings.py` | 作者看的那支 GIF |
| 驗證 | `tools/art/bloodline_Angelborn/fx/port_check_wings.py` | C#＋shader 逐行翻成 numpy、逐像素光柵化（線性色彩空間合成），面向左右都比過；加 `gif` 參數輸出整段。**改元件或 shader 的算式要連它一起改** |

**動作**（全在元件 Inspector；長度單位＝× `ScaledCharacterHeight`）：
- **浮現** `AppearTime` 0.25 秒（在序列圖原本翅膀的位置淡入）→ **刺出放大** `ThrustTime` 0.40 秒（沿原方向推 `Push` 0.22、放大到 `ScaleTo` 2 倍，ease-out-back 1.4，六片依序差 `ThrustStagger` 0.05）→ **停** `HoldTime` 0.45 秒（±2° 呼吸）→ **崩解** `DissolveTime` 0.8 秒（翼尖往根，六片開始時間 0～0.25 秒打散）。
- **羽毛**：每片 `FeathersPerWing` 26 根，前緣掃過出生點才出生；往外推一下＋往上一點 → 重力到終端速度（比天狐花瓣慢）、左右飄、**像鐘擺一樣搖**（±25～45°）、翻面；落點腳底 ±0.1 身高的地面，落地平躺（上下壓成 0.5），0.45～1.3 秒淡出。
- **面向**：序列圖鏡射後黑白兩側對調，虛影跟著對調——翼尖在畫面左邊就用鏡射的貼圖座標（uv 不變，頂點位置鏡射）。
- **觸發**：只看時間（20～30 秒、變身後第一次 2～4 秒），走路、攻擊中也照演；翅膀位置以 idle 為準（walk／attack 是側身、白翅膀被身體擋住，虛影會對不上——作者選擇照演）。

**黑色怎麼看得見**（半透明黑疊在暗地板上幾乎看不出來）：
- 虛影：黑翼外圍一圈紫色輪廓光（sRGB 150,70,235）、白翼一圈白金光暈。⚠ 光只能在輪廓**外圍**（× (1 − 本體 alpha)）：第一版墊在整片底下，半透明的黑翼整片變紫。
- 羽毛：⚠ 第一版黑羽只剩紫羽軸一條線，作者說「像針葉樹的一根針」；加寬到 1.6 倍＋紫硬邊又變成「紫色樹葉」。定案＝寬 1.35 倍、本體用翅膀圖上的深灰棕（80,68,74）＋右半亮面、深色外框、外圍**柔和**紫光暈、羽軸壓暗。
- ⚠ 遊戲版黑羽光暈要 ×0.3：模擬是整層模糊（光暈被攤開、峰值只剩一半），而且 Linear 色彩空間疊色比 sRGB 亮（PROBLEMS **E11**）；照模擬數值直接搬會變成一圈亮紫描邊。

### `PetStyle`：寵物（`BloodlinePet`，2026-12-08，伊邪那美）

作者要的是「優雅的白貓，像墨子那樣放一隻在身邊晃」；2026-12-08 補充：**玩家進化成伊邪那美後白貓自動出現，除非用作弊面板轉換血統、或未來的輪迴，否則不會消失**。跟 `FamiliarStyle`（停在肩上會飛的隨從）是兩回事：寵物自己在地上走、坐、睡，不貼在宿主身上。⏳ **已用 Roslyn 編譯（主遊戲有／無 UNITY_EDITOR、Editor）0 錯誤，未實機看過。**

| 部件 | 檔案 | 說明 |
|---|---|---|
| 元件 | `Scripts/Gacha/BloodlinePet.cs` | 獨立物件 `BloodlinePet_<Key>`＋`_Shadow`（parent＝玩家的父節點），材質與排序圖層跟宿主一樣 |
| 表 | `Assets/Data/PetTable.csv`（`Scripts/Gacha/PetTable.cs`） | 一列一種寵物：序列圖資料夾、大小、各動作大小補正、跟隨距離與速度、多久坐下／趴下、醒來的銜接幀。欄位說明在 CSV 檔頭註解 |
| 提供者 | `FamiliarTableProvider.petCSV`（跟隨從共用同一個提供者） | 2026-12-08 已直接改 `MainScene.unity` 把 PetTable.csv 拖好；沒拖時編輯器直接讀 Assets/Data（會印警告），**build 裡寵物不會出現** |
| 序列圖 | `SequenceImage/Yomiborn/Companions/IzanamiCat/{idle,walk,run,sitDown,sitIdle,lieDown,sleep,wakeUp}/`（各 25 張，來源圖朝右） | 作者 AutoSprite 做（基準圖 `ArtSource/Bloodlines/Yomiborn/IzanamiCat.png`） |

**出現／消失**：跟其他神格特效一樣由 `BloodlineSystem.ApplyGodhoodFx` 依表B 掛上／撤下——血統是伊邪那美就在，換成別的血統（作弊面板、輪迴）才 `SetStyle(null)` 拆掉。死亡、變身倒地、換地圖都不拆：宿主倒下時貓只是不動，照樣在旁邊坐下、睡著。第一次出現、劇情藏起主角後重新現身、宿主瞬間移動（換圖、傳送、落後超過 `TeleportDist`）⇒ 直接出現在宿主身後並淡入 `AppearTime` 秒。變身演出期間遊戲暫停（`timeScale 0`），淡入會停在 0，演出結束才淡出來。

**跟隨：沿宿主走過的路**。記錄宿主腳底每走 0.05 角色高的點，貓沿這條路走，停在「沿路落後 `FollowDist`」處——宿主不能穿牆，所以貓也不穿牆，**不查可走層**。宿主繞回貓身邊（路線打結）直接抄近路。速度＝宿主速度＋落後量追趕（每落後 1 單位快 2.5／秒），上限取 `RunSpeed` 與宿主速度×`CatchUpMul` 的大者，加減速平滑——宿主一直走時貓用差不多的速度跟著、不會走走停停；宿主停了、貓追到 `FollowDist` 才停。走／跑動作依實際速度選（有遲滯），播放速度跟著速度微調。停著時落後超過 `StartDist` 才起步。

**休息**：停著 `SitMin`～`SitMax` 秒 → 坐下（sitDown）→ 坐著（sitIdle，會舔爪子）→ 再 `LieMin`～`LieMax` 秒 → 趴下（lieDown）→ 睡（sleep）。宿主走遠：坐著 ⇒ sitDown 倒播站起來；睡著 ⇒ lieDown 倒播到 `WakeLieFrame`（10）接 wakeUp 的 `WakeUpFrame`（7）播到完（兩幀都是趴低的姿勢，伸懶腰站起來）。坐下／趴下播到一半被打斷就從那一幀倒回去。

**大小與定位**：以**人類角色高**（`CharacterWorldHeight`，**不乘宿主 BodyScale**）為準——idle 第一幀（含尾巴）可見高＝角色高 × `Size` **0.38**（2026-12-08 作者：先從 0.24〔真實貓比例、約到人類膝蓋，太小〕放大兩倍成 0.48，再縮成約八成；伊邪那美 BodyScale 1.3，貓不跟著變大）。體型表 `ArtSource/BloodlineLineup/` 會把寵物畫在主人右邊（`bloodline_lineup.py` 讀 PetTable），改 `Size` 後重跑。AutoSprite 各動作畫的貓大小不一，每個動作另乘 `Scale*`：由相鄰動作的銜接幀量出（walk／run 0.98、sitDown 0.99、sitIdle 0.96、lieDown 0.90、**sleep 0.70**〔睡姿那組畫大了約四成〕、wakeUp 1）。貼地點＝各動作第一幀的可見底緣，水平＝畫布中心。排序用宿主同一套 Y 排序（「腳底→宿主排序基準」的同一段位移），所以跟宿主、地上物都正確交錯。影子是程式生成的柔邊橢圓（寬＝該動作可見寬 × `ShadowWidth`）。預覽圖（模擬大小與貼地）：`TempImage/bloodline_Yomiborn/work/pet_preview.jpg`。

**已知的小跳動**：sitDown 結尾是正面坐、sitIdle 是側面坐，換動作那一下會轉一下；wakeUp 第 1 幀的坐姿比 sitIdle 小一點（只有「趴到一半被叫醒」才會從 wakeUp 第 1 幀開始）。都是素材本身的差異。

**要調什麼改哪裡**：大小 `Size`；跟多近 `FollowDist`；多快坐下／睡著 `SitMin／SitMax`、`LieMin／LieMax`；走路滑步 `WalkSpeed`＋`Fps`；跑步 `RunSpeed`＋`RunFps`；坐下趴下的快慢 `TransitionFps`。改 CSV 後重進 Play 生效。

**加一隻新的寵物**：序列圖放 `SequenceImage/<系列>/Companions/<名字>/`（八個動作資料夾，缺的會用相近動作代替並印警告）→ PetTable 加一列（量各動作的 `Scale*`）→ 表B 填 `PetStyle`。程式不用改。

### `StandStyle`：替身（`BloodlineStand`，2026-12-11，莫莉甘）

第一個**雙主體**角色：本體莫莉甘雙手叉胸，所有攻擊由身後的替身報喪女妖負責（JoJo 式替身）。規則是作者 2026-12-11 跟 AI 討論定的，原始紀錄在 `TempImage/bloodline_Bansheeborn/ref/final_revision_20261211.md`〈雙主體規則〉。

- **純演出**：子彈一律從本體出去（`MuzzleWorldPos` 不動）；替身不碰撞、沒有影子、半透明（`Alpha` 0.55，再乘本體的 alpha——無敵閃爍時一起閃）。
- **位置**：永遠在本體面向的反側（身後），本體翻面時用 `FlipTime` 秒從背後滑到另一側；畫在本體後面（sortingOrder −1）。大小／高度／距離＝`Size`／`Lift`／`OffsetX`（都 × 本體角色高，已含 BodyScale）；作者要的是「替身頭比本體高一個頭」，目前是 AI 估值，實機調表即可。
- **出手同步**（`PlayerController` 新增的唯讀屬性：`AttackPoseSerial`／`IsAttackWindingUp`／`AttackWindupProgress`／`IsAttackPoseHeld`／`IsChargingShot`）：

| 情況 | 本體 | 替身 |
|---|---|---|
| 站著按下開火 | 0.12 秒舉手到出手幀（叉手） | 同一段進度播到自己的出手幀 |
| 走路中開火 | 照播 walk | 每發從出手幀出手（`AttackPoseSerial` 走路中也會加） |
| 按著連發 | 定格叉手 | 每發從出手幀播到 `ComboEnd` 停住等下一發 |
| 持續型武器（雷射／佛光） | 定格叉手 | 出手幀～`ComboEnd` 一直循環 |

> 報喪女妖的 `ComboEnd`＝出手幀 7（作者 2026-12-11 晚：嘶吼停在出手幀就好，輪播會一直抖）⇒ 按著／持續型都定格在出手幀。
| 集氣 | 定格 | 停在出手幀前一張，放開才出手 |
| 放開 | 收手回 idle | 從目前這張往後播完、回待機 |
| 死亡／變身倒地 | 播 dead | `FadeOut` 秒往上飄著淡出；站起來後 `FadeIn` 秒凝聚（變身演出 timeScale＝0，淡出改用不受暫停影響的時間） |

- **效果同步**：每幀從本體的 MPB 抄白閃、充能、狀態染色、角色環境融合（只抄這幾個參數，不整包複製；夾縫閃爍固定關）；劇情藏主角（`PlayerVisibility.IsHidden`）時一起藏。
- **序列圖**直接用替身那個血統角色的（`Folder`＝`Bansheeborn/Banshee`，二階報喪女妖本人），不另做；`IdleAnim`／`AttackAnim` 可指定別的動作資料夾。
- **資料**：`Assets/Data/StandTable.csv`，由 `FamiliarTableProvider.standCSV` 提供（⚠ **MainScene 的 GameManagers 要把 StandTable.csv 拖進去**，沒拖時編輯器會直接讀檔並印提醒，build 裡替身不會出現）。
- **立繪只放本體**（作者 2026-12-11 晚：合成版裡的替身不換表情、看起來很詭異 ⇒ 撤掉；合成工具 `tools/art/art_remake/tools/compose_stand_portrait.py` 留著備用，合成版備份在 `TempImage/bloodline_Bansheeborn/backup_morrigan_dual_portrait_20261211/`）。
- **轉換面板專用圖 `intro.png`**：`DramaTalkDatabase.ResolveIntroPortrait`——該血統立繪資料夾有 `intro.png` 就用它、否則 `normal.png`（其他血統不受影響）。用途：只想調轉換面板裡的位置、不想動對話框立繪時。用過的：報喪女妖 181（normal 往右 40、上 70 px，作者嫌 1→2 階轉換時人太靠左下）、姑獲鳥 191（前傾鳥頭左移 175）、血獸 21（左移 215）、萊卡翁 31（2026-12-21，駝背前伸的狼頭左移 120）、法夫納 71（2026-12-28，左移 170）、螭吻 61（2026-12-28，左移 70）。**前傾／駝背的獸型角色臉都會偏右出窗，用 `intro.png` 修、不要動六張對話立繪**；新增的 `intro.png` 要自己補 `.meta`（照同資料夾 `normal.png.meta` 換 GUID）並登記進 `catalog.json`。

**加一個新替身**：StandTable 加一列（Folder 指到替身角色的序列圖）→ 表B 第三階填 `StandStyle`、其他神格欄留空。程式不用改。

### `SunStyle`：黑日（`BloodlineBlackSun`，2026-12-14，三足金烏）

作者要的是「跟其他背後產生異象的三階特效一樣的觸發時間，背後升起一顆蠻大顆的黑色太陽到頭頂，金色邊緣，升起後太陽中心用線條畫出一隻簡易版的三足金烏，畫出後再過一秒淡出」。作者選：**直徑≈1 個身高**、**整顆停在頭頂上方**、**日全蝕式日冕**（亮金環＋往外暈開的柔和金光）、**金線逐筆描出**。
金烏造型改過三版：簡筆側身鳥 ⇒ 作者「太像小孩塗鴉，要古代遺跡符號的感覺」⇒ 青銅器雲紋版（內環、冠羽、肩漩渦）沒採用 ⇒ 作者給**漢畫像石日中鳥拓片**當參考「大概像這種感覺，直接做」＝定稿：S 形長頸、小頭細喙、圓身平行斜線羽紋、往後上方揚起的一束平行長尾、三隻細長腳、胸前斑點（面向右＝參考圖鏡射）。

| 部件 | 檔案 | 說明 |
|---|---|---|
| 元件 | `Scripts/Gacha/BloodlineBlackSun.cs` | 獨立物件（parent＝玩家父節點）、一個方片每幀重擺；排序 −1（角色之下）；`BodyFxVisible` 為 false 時收掉重新倒數；金烏面向在升起那一刻鎖定 |
| shader | `Resources/Shaders/BloodlineBlackSun.shader`（`Custom/BloodlineBlackSun`） | 方片 uv＝以太陽中心為原點、半徑 R 為單位：日冕（指數衰減×角度正弦條紋、慢慢轉；半加色）→ 黑盤（不透明、邊緣內側一點金）→ 金環（加色）→ 金線（讀距離貼圖：核心＋高斯光暈，加色）＋筆尖亮點。顏色用 sRGB 數值算、最後轉線性。premultiplied |
| 線稿 | 元件裡的 `Strokes` 陣列 | 由 `tools/art/bloodline_Nightcrowborn/fx/crow3.py` 產生（23 筆；腳爪是折線、其餘 Catmull-Rom）。**改造型改 crow3.py 再重新產生陣列** |
| 模擬／驗證 | `tools/art/bloodline_Nightcrowborn/fx/sim.py`（作者看的 GIF `blacksun_v3.gif`）、`port_check.py`（C# 距離貼圖＋shader 逐行翻成 numpy，與模擬平均差 2～3/255） | 改元件或 shader 算式要連它們一起改 |

- **時間軸**（元件 Inspector）：升起 `RiseTime` 1.2 秒（中心從腳底上 0.45H 升到 1.52H＝底緣約 1.02H，大小 0.75→1，ease-out，開頭 0.5 秒淡入）→ 停 0.1 → **描線 `DrawTime` 1.5 秒**（smoothstep；作者原說 1 秒左右，筆畫多改 1.5）→ 描完亮一下（`FlashGain` 0.7、0.25 秒衰減）→ **停 `HoldTime` 1 秒** → 淡出 0.8 秒。一輪約 4.6 秒。
- **觸發**：只看時間（20～30 秒、變身後第一次 2～4 秒），走路、攻擊中也照演；位置每幀跟著腳底。
- **逐筆描出怎麼做**：一張 256² 的距離貼圖（R＝離「已經描出來的線」多遠），描線期間每幀把新描到的那一小段補進去（取最小）、只更新動到的方框再上傳；shader 用距離算線寬與光暈。⚠ 第一版用「描線順序＋最近筆畫距離」的靜態貼圖：兩筆靠近時，還沒描的那筆會吃掉已描那筆的光暈（黑缺口、斷線），作廢。
- **手感**都在元件 public 欄位：`SunDiameter`、`StartY`／`EndY`、時間軸各段、`CrowScale`（線稿佔半徑比例 0.92）、`LineWidth` 0.032R、`GlowWidth` 0.10R；shader Properties：日冕強度／衰減、金環亮度寬度、金線亮度、顏色。
- ⚠ 太陽頂端在腳底上約 2H（含日冕更高）：角色在畫面上半時會被切到頂，實機看要不要降 `EndY` 或縮 `SunDiameter`。

### `DroughtStyle`：旱災（`BloodlineDrought`，2026-12-18，旱魃）

旱魃重製（作者：喜歡旱魃的設計、不重新設計，但三階特效與專武要照後期做法重做）。題材照藥劑文案「所過之處赤地千里，滴水不生」。
作者從 AI 提的兩個方向選「**兩個合成一層**」（腳下龜裂為主、身上裂縫脈動＋火星為輔）、「**一直都在**」（不是 20～30 秒演一次）；看過模擬 GIF 後定案，拿掉原本的 `Disk` 金色頭光。
**同日實機後第二版**（作者）：① 整圈太下面 → 改問影子的位置（見下）再往上抬一點；② **走路時只有裂痕、站著不動才熱出金光**（第一版金光跟著足跡走、反應慢跟在後面很怪）；③ **熱浪整個拿掉**（不明顯又吃效能；GrabPass 熱浪 shader 已刪）。

| 部件 | 做法 | 檔案 |
|---|---|---|
| 腳下焦土 | 一張方片蓋住「目前腳下＋還沒冷卻的足跡」外接框。熱度＝所有足跡點（最多 64 個，`_Stamps`）的橢圓蓋章取最大值，邊緣用雜訊打散（不要硬圓盤）→ 乾裂土色淡入 → 世界座標 Voronoi 龜裂（兩種尺度）挖黑。**岩漿光只看目前腳下那一圈**（`_Center`），再乘 `_GlowAmount`（站定程度 0～1）、`_Pulse` 心跳、由腳往外的熱波——所以足跡永遠只有裂痕、走路時腳下也只有裂痕。龜裂與雜訊對齊**角色像素格**（`_PixelSize`＝身高 ÷ `SpritePixelsPerBody` 176），一格一格的像素感、走動時花紋不滑。排序 8（地面特效層：壓在影子、角色、地上物底下）。混合 premultiplied | `Resources/Shaders/BloodlineDroughtGround.shader` |
| 位置 | **問影子**：`BlobShadow.TryGetGroundSpot`（兩腳中點、逐動作定版的影子錨點），再往上抬 `CenterLift` 0.05 個身高。⚠ 第一版用 `FeetWorldPos`（可見身體最低點），旱魃前後腳錯開，那是前腳腳尖 ⇒ 整圈偏下（BlobShadow 的註解本來就寫「腳下的東西一定要問這裡」） | 元件 |
| 站定判斷 | 腳下那一點每秒移動超過 `MoveSpeedThreshold` 0.15 個身高＝在走：`_GlowAmount` 在 `GlowCoolDown` 0.15 秒內降到 0；停下後 `GlowHeatUp` 0.8 秒升到 1（送進 shader 前再 SmoothStep）。原地攻擊算站著 | 元件 |
| 足跡 | 每走 `StampSpacing`（× 焦土橫半徑 0.25）蓋一個點，強度 `exp(−經過秒數 ÷ TrailDecay 1.4)`，低於 `StampCutoff` 0.12 丟掉；一幀跳超過 3 個身高（換圖／傳送）就清空 | 元件 |
| 身上裂縫 | 玩家的**子物件**（刻意：要跟角色同一個 transform），每幀抄宿主的 sprite／flipX，加色疊上去，只有裂縫像素發光：① 亮橘熾熱（胸口十字、眼睛）② 暗紅裂紋**而且 2 格內有灰白皮膚**（肩膀、手臂；長袍紅邊旁邊沒有皮膚，不會亮）＋外圈光暈；跟焦土同一顆心跳（走路時照樣脈動）；原本就亮的像素少加（序列圖本身有胸口發光，避免過曝）；宿主半透明時跟著淡。排在角色 +1。⚠ 專案 Linear、角色貼圖 sRGB：判斷門檻前先 `LinearToGammaSpace`；一律取 mip 0 | `Resources/Shaders/BloodlineCrackGlow.shader` |
| 火星 | `VfxEmbers.Emit`（DipanVfx 共用、全場上限 400），每秒 14 顆，六成從焦土、四成從胸口到肩膀一帶，排在角色 +2。**焦土那份跟金光同進退**（再乘站定程度：走路時不冒、停下後隨金光變多；作者 2026-12-18），身上那份照常 | 元件 |

- **元件**：`Scripts/Gacha/BloodlineDrought.cs`，掛法同其他三階特效（`BloodlineSystem` 第 ⑱ 段）。焦土是獨立物件（parent＝玩家父節點，同 `BloodlineArc`）；`BodyFxVisible` 為 false（趴下／倒地／劇情隱藏）整層收掉、足跡清空；用自己累加的時間，暫停時凍住。
- **手感**都在元件 public 欄位：焦土大小 `CrackRadiusX` 0.62／`CrackSquash` 0.45、`CenterLift`、龜裂塊 `CellSize` 0.09（× 身高；2026-12-18 作者嫌太密，從 0.0625 調大）、心跳 `PulsePeriod` 2.4 秒、熱波 `RipplePeriod` 1.6 秒、金光三欄、足跡三欄、`BodyGlowGain`、火星兩欄。顏色、挖黑、岩漿光亮度、**細裂紋強度 `_FineWeight` 0.2／大小 `_FineScale` 0.5**（原 0.45／0.45）在 shader Properties。
- **模擬／驗證**：`tools/art/bloodline_Jiangshi/fx/drought_sim.py`（`idle`／`walk`／`walkstop`〔走 2 秒再停下，看金光熱起來〕三種，GIF 在 `TempImage/remake_Hanba/fx/`）；`port_check.py`＝焦土 shader 的 frag 逐行翻成 numpy、在 Linear 下疊到同一張假地面（跟模擬幾乎一致，差別是心跳低谷時裂縫仍留一點暗紅）。身上裂縫的 shader 沒有逐行對照，實機看。**改元件或 shader 算式要連模擬一起改**。
- ⚠ **效能**：焦土 shader 每個像素跑最多 64 個足跡點（方片只蓋足跡外接框）；身上裂縫每像素約 120 次取樣（只蓋角色那張 sprite）。都只有玩家一個。
- ⚠ 身上裂縫的判斷門檻是照**旱魃的配色**量的，換別的血統用要重量（`drought_sim.py` 的 `crack_mask`）。

## 5c. 第六層：`BloodlineHitFx`（打到怪物時，在**那隻怪**身上播）

> **一句話**：三階血統的擊中特效**凌駕一般武器**——打到怪物時，武器自己的 `HitEffectID` 讓位，
> 只播血統這一個，而且是播在**被打的那隻怪身上**、大小跟著牠走。

**這是作者 2026-09-14 拍板的通則，不是蟲皇的特例**：以後每個三階血統只要在表B 填了 `HitVfxId`，
它的擊中特效就一律蓋過該武器原本的擊中特效。填表即生效，程式不用再動。

### `BloodPoolStyle`：血泊（`BloodlineBloodPool`，2026-12-20，該隱）

血族重製時該隱的三階特效（作者：腳底一灘鮮血，走到哪血就到哪；idle 超過 5 秒化成鮮血融入血中，1 秒後再從血裡湧出）。作者定的規則：走路留下淡淡的血痕；一直站著每隔 5 秒再一次；化到一半被打斷＝瞬間噴血恢復人形；**只有外觀**，被攻擊馬上恢復、只要不是 idle 就不會化血。化血方式看過兩版模擬後選「化為血雨」（第一版「整個人壓扁融化」作者嫌 low）。
分兩塊做：**人化成血**＝蟄伏序列圖（見上方〈蟄伏〉的自動醒來與該隱段落，表B `DormantHoldSeconds`=1）；**地上的血**＝這一層。原本的 `HaloStyle` Disc 血色大環拿掉。

| 部件 | 做法 |
|---|---|
| 血泊 | 一張方片蓋住「血泊＋還沒褪的血痕」外接框，shader `Custom/BloodlineBloodPool`。腳下橢圓（`PoolRadiusX` 0.56 個身高、`PoolSquash` 0.40），邊緣依角度雜訊＋正弦慢慢蠕動；液面中間稍亮邊緣深、每 `RingPeriod` 2.6 秒一圈由中心往外的細亮環、左上一塊反光、邊緣一圈亮邊。世界座標對齊到角色像素格（`SpritePixelsPerBody` 130＝該隱 idle 可見高），一樣有像素感 |
| 位置 | 問影子 `BlobShadow.TryGetGroundSpot`，再加 `CenterLift` −0.045 個身高（該隱影子比袍底高約 8px，血泊中心壓回袍底上 2px，同模擬） |
| 血痕 | 每走 `StampSpacing`（× 血泊橫半徑 0.25）蓋一個點，小橢圓（血泊的 `TrailRadiusScale` 0.55 倍），濃度 0.55 × `exp(−秒數 ÷ TrailDecay 1.6)`，低於 `StampCutoff` 0.08 丟掉，最多 63 個；一幀跳超過 3 個身高（換圖／傳送）清空 |
| 化血 | 讀 `PlayerAnimator.DormantAmount`（每秒最多變 `DormantEase` 3），血泊放大到 1＋`DormantGrow` 0.30 倍；化到 `BubbleFrom` 0.6 以上每秒冒 `BubbleRate` 6 顆泡泡（同時最多 4 顆、各 0.5 秒，shader `_Bubbles[4]`） |

- **元件**：`Scripts/Gacha/BloodlineBloodPool.cs`，掛法同其他三階特效（`BloodlineSystem` 第 ⑲ 段）。獨立物件（parent＝玩家父節點）、排序 8（地面特效層）。`BodyFxVisible` 為 false 時收掉＋血痕清空，**但蟄伏中照畫**（人都化成血了，血泊正是主角）。自己累加時間，暫停凍住。
- **模擬／驗證**：`tools/art/bloodline_Bloodborn/fx/cain_fx_sim.py`（血泊＋走路血痕＋化血，`render_ground`）、`melt2_sim.py`／`melt2_compose.py`（A 沉入血泊 vs B 化為血雨對照，影片在 `TempImage/remake_Cain/fx/`）；shader 的 frag 逐行 numpy 移植在 `bloodpool_shader_check.py`，跟模擬並排比過一致（`TempImage/remake_Cain/fx/bloodpool_shader_check.png`；血痕邊緣雜訊改用世界座標、省掉迴圈內的 atan2）。
- **2026-12-21 作者改：只有化血時才有**——走路不要血泊、不要血痕（`WalkTrail` 預設關）；血泊大小＝化血程度（`PlayerAnimator.DormantAmount`）×`PoolMaxScale` 1.3：身體一邊化、血泊一邊從 0 長大，湧出時縮回 0；蟄伏被打斷（走路／攻擊／被打）`CancelHideTime` 0.1 秒內收掉。下面講的「一直都在、跟著走、走路留血跡」是之前的行為。
- **第四版（2026-12-20 晚）＝畫的**：前三版程式算的血（污水／紅油漆／吸光＋濺點雜訊）放在手繪畫面裡都不像，改用 GPT 照遊戲畫風畫的血泊（`Resources/VfxEffects/BloodlineBloodPool/blood_pool_main`）與 4 格走路血跡圖集（`blood_stains_atlas`）。shader 只做 UV 輕微蠕動（`_WobbleAmp`）、畫好的反光被一道斜光掃過時閃一下（`_ShimmerGain`／`_ShimmerPeriod`）、泡泡；元件 `PoolRadiusX` 0.56＝可見血泊半寬、`TrailRadiusScale` 0.38、`StampSpacing` 0.85、`CenterLift` −0.065。⚠ 下面「第三版」「顏色要在 Linear 混色下挑」與上方部件表裡的液面／血痕算法都是舊版描述，已被取代（第一～三版的 shader 留在 `TempImage/remake_Cain/fx/`）。⚠ 這兩張圖放在 `VfxEffects/` 底下，匯入會被設成 Sprite＋Point 濾波（`GameEffectTextureImportSettings`）；蠕動時若看到像素抖動，可改 Bilinear。
- **第三版（2026-12-20 晚，作者：第二版像紅油漆）＝半透明吸光**：shader 兩個 Pass——① 乘法 `Blend DstColor Zero`：地板 × exp(−`_Absorb`（1.2／6／6）× 厚度)，厚度由邊緣往內變厚（`_Depth` 1）、邊緣硬、輪廓外濺點（`_DropAmount` 0.28），血痕同一套（`_TrailDepth` 0.25）；② 加法 `Blend One One`：散射色＋兩點銳利反光＋遠側邊緣亮線＋淡光暈／波紋／泡泡。⚠ 下面兩條「血泊不透明」「_TrailColor」是第二版的描述，已被取代。挑色驗證 `bloodpool_real_check.py`（作者選 A）。
- ⚠ **顏色要在 Linear 混色下挑**（2026-12-20 實機第二版，作者：像污水）：模擬是 sRGB 混，照它填的暗紅半透明在遊戲裡被地板透成灰褐。現在血泊不透明、血色提亮，邊緣內側加深＋外緣細亮邊；血痕有自己的 `_TrailColor`。挑色腳本 `bloodpool_color_check.py`（拿遊戲截圖的地板、照 Linear 混）；`cain_fx_sim.py` 裡的顏色已過時，以 shader 為準。
- ⚠ **效能**：每個像素跑最多 63 個血痕點（方片只蓋外接框），只有玩家一個。

### 與第五層 `BloodlineAttackFx` 的差別是「在誰身上」

| | 第五層 `AttackVfxId` | **第六層 `HitVfxId`** |
|---|---|---|
| 觸發 | **出手**就播（有沒有打到都播） | **打中怪物**才播 |
| 位置 | 自己身上（罩身） | **對方身上** |
| 大小基準 | 玩家的 `ScaledCharacterHeight` | **那隻怪的可見高度**（大怪大特效、小怪小特效） |
| 節流 | 全域一個冷卻（`AttackFxGap`） | **每隻怪各自計時**（`HitFxGap`） |

⚠ 第六層是**唯一一層定位基準不在玩家身上**的——另外五層都靠 `FeetWorldPos`／`BodyCenterWorldPos`／
`ScaledCharacterHeight`（PROBLEMS **E14**），這一層讀的是目標的 `SpriteRenderer.bounds`
（同怪物死亡特效 VfxTable 7 的做法，見 [VFX.md](VFX.md)）。

⚠ 與第五層一樣，**這一層不佔用「一個血統只掛一層」的額度**（§5b）——它平常看不到，
只在命中那一瞬間出現，不會和常駐層搶辨識度。

### 兩欄

| 欄位 | 作用 | 留空 |
|---|---|---|
| `HitVfxId` | 擊中特效的 VfxTable id（那一列要 `Loop=0`、`Duration` 留空） | 沒有這一層，武器的 `HitEffectID` 照常運作 |
| `HitFxGap` | **同一隻怪**兩次之間的最短間隔（秒） | 用元件預設（0.35 秒） |

### ⚠ 讓位的邊界：打到怪才讓，打到牆不讓

**「以血統為主」只在打到怪物時成立。** 子彈打到牆、打爆地上物、拋物線落地爆炸、定點法陣的施放點，
一律照播武器自己的 `HitEffectID`——那些都不是「攻擊到怪物」，讓位會讓打牆的回饋憑空消失。

實作在 `PlayerController.TrySpawnHitEffect(weapon, pos, hitEnemy)`：**多收一個 `hitEnemy`**，
只有它為 true 且玩家掛著這一層時才 `return`。六個呼叫點分成兩類：

| 呼叫點 | 傳什麼 | 為什麼 |
|---|---|---|
| 雷射 tick、子彈命中 | 現成的 `hitEnemy` | 本來就分得出打到怪還是環境 |
| 連鎖閃電 | `IsOnEnemyLayer(targets[i])` | 連鎖目標可能是**可破壞地上物**（搜尋遮罩是 `EnemyLayer｜EnvLayer`），不能寫死 true |
| 分段雷柱的地面爆炸、拋物線落地、定點法陣 | `false`（預設） | 這三個播的是**落點／施放點的視覺**，不是打在怪身上的命中回饋 |

⚠ 近戰扇形（`ShootMelee`）與範圍施放那兩處是**直接 `Spawn`、不走這支**，刻意不動——
它們在傷害**之前**播、播的是「揮砍動畫」而不是命中回饋（程式裡本來就註明「視覺只播一次 HitEffect，
避免每打到一隻怪就疊一套揮砍動畫」）。血統咬擊會照樣在被打中的怪身上出現，兩者不衝突。

### 怎麼知道打中了：掛在傷害的單一入口

通知點是 **`CombatSystem.Apply` 的結尾**（傷害真的結算出去之後）。那是全遊戲傷害的唯一入口，
所以子彈／雷射 tick／連鎖閃電／AOE 爆炸四條路一條都不會漏，**之後新增武器模式也不必回來補**。

> 對照第五層的痛：它接的是「玩家有沒有出手」，而出手在這個專案是**兩種東西**
> （離散＝一連串瞬間事件、持續型＝一段狀態），所以得接兩條路，第一版還漏了一半（PROBLEMS **F21**）。
> 第六層接的是「有沒有造成傷害」，那件事只有一個入口，所以天生不會有這個問題。

`BloodlineHitFx.NotifyHit(source, target)` 自己做四道判斷（來源是不是玩家、目標是不是怪物、
有沒有掛這一層、那隻怪的冷卻到了沒），所以 `CombatSystem` 只多一行、不需要知道血統的任何事。
⚠ **來源必須是玩家**——`Apply` 也負責怪打怪（陣營演戲傷害），不擋的話場上互毆會滿場咬擊。

### 節流為什麼是「每隻怪各自計時」

雷射與火焰噴射器**每個 `DotInterval` tick 都會命中同一隻怪**，不節流會在牠身上狂閃；
但全域計時又會讓「AOE 一次打中五隻」只有一隻身上看得到，範圍感整個不見。
分怪計時同時解掉這兩件事。字典鍵是怪的 `InstanceID`，每 10 秒掃一次把過期的丟掉（怪死了鍵會留著）。

### 目前填了誰

| 血統 | HitVfxId | 素材 |
|---|---|---|
| （目前沒有） | — | 蟲皇（82）原本填 **40**＝`fx3_bite` 綠色咬擊（特效包），2026-12-30 作者改用蟲龍捲、清空；程式與 VfxTable 40 還在 |

### 加一個血統要做的事

1. 從特效預覽器挑好顏色／套色，把那組 PNG 複製進 `Resources/VfxEffects/BloodlineHitFx/<血統>/`，
   **檔名改成 `_01`~`_NN` 兩位補零**（原始包是三位數 `_001`，不改的話 `VfxManager` 一張都載不到）
2. `VfxTable` 加一列：`Loop=0`、`Duration` 留空、`SortingOrder` 留空（用全域預設）。
   ⚠ **`AniNumber` 必須與實際張數完全相符**——差一張整個特效就完全不出現（見 [VFX.md](VFX.md)）
3. 表B 那一列填 `HitVfxId`（`HitFxGap` 要調再填）

**程式不用動。**

---

### `WolfStyle`：大氅化狼（`BloodlineWolf`，2026-12-22，芬里爾）

作者 2026-12-22：芬里爾重製後的三階特效，要「一隻虛幻的黑狼」。AI 評估過「黑狼在身邊繞著跑」（狼要跑步序列圖、繞到前面會蓋住人、看起來像剪紙滑動），提議改成**大氅化狼**——他定稿的大氅就是自己的狼鬃，所以狼從大氅裡長出來、再散回去（概念圖 D「身後的巨狼影子」）。作者看預覽：「凝聚的過程不錯，但最後要加上大吼才帥」→ 加仰天大吼；再要「吼叫時加上空氣擾動，**熱浪那種、不是報喪女妖那種**，要劇烈一點，加上後就 ok」＝定稿。同日**火焰腳印（`TrailStyle` Step 33）移除**。

| 部件 | 檔案 | 說明 |
|---|---|---|
| 元件 | `Scripts/Gacha/BloodlineWolf.cs` | 骨架同 `BloodlineBlackSun`（獨立物件、每幀重擺方片、`BodyFxVisible` 為 false 時收掉重新倒數、`Time.deltaTime` 累加）。兩個物件：**狼**（排序 −1，畫在角色之下）、**熱浪**（排序 +3，蓋在角色上，只在怒吼那一秒開）。面向在湧起那一刻鎖定；面向左＝頂點對腳底鏡射、uv 不變 |
| 狼 shader | `Resources/Shaders/BloodlineWolf.shader`（`Custom/BloodlineWolf`） | 生長座標 G＝0.62·v＋0.38·u（0＝左下鬃尾＝大氅端、1＝頭）＋兩層 value noise：**由尾往頭長出**（`_Grow`）、**由頭往尾散去**並往左下流（`_Dis`）；鬃毛擺動（越靠鬃尾越大）；怒吼時頭頸鬃毛往後吹（`_Flare`）；低吼／怒吼兩張圖依 `_Roar` 混；顏色轉回 sRGB 壓黑（`_Gamma` 1.25、`_Dark` 0.8）；輪廓**外**一圈銀灰微光；金眼核心（遮罩貼圖）＋光暈（以眼睛中心算的高斯）。premultiplied |
| 熱浪 shader | `Resources/Shaders/BloodlineRoarHaze.shader`（`Custom/BloodlineRoarHaze`） | **GrabPass**（同 `SoundWaveDistort`，內建管線才有）抓已畫好的畫面（地板＋狼＋芬里爾），取樣點用兩層 value noise 推開＝**不規則熱浪亂流**（不是同心波），紋路順著吼的方向（右上 48°）流、往上飄；範圍＝扇形（半角 62°）×往外推的波前（0.35 秒推到 1.15 H）∪ 嘴邊一圈；強度瞬間起、指數衰減（0.55 秒）到 `HazeSustain` 35% 後維持到吼完（2026-12-23 吼叫延長 1 秒時加：原本衰減光，後面那一秒只剩張嘴）。再加 5 道往外擴散的淡白弧＝吼聲波紋 |
| 貼圖 | `Resources/VfxEffects/BloodlineWolf/wolf_snarl.png`／`wolf_roar.png`／`wolf_eyes.png` | ChatGPT「燃燈劫」專案：附芬里爾基礎圖畫「黑狼靈上半身、胸口以下散成往左下流的鬃毛、低吼、金眼」（2 張選炭黑那張），**同一對話**改成「仰天怒吼」（只改頭頸，胸口以下重疊 99.5% ⇒ 換圖不跳）。洋紅底去背、去溢色、同一個裁切框 600×640；`wolf_eyes` R＝低吼眼、G＝怒吼眼（線性、怒吼圖排除嘴裡的牙舌反光）。`tools/art/bloodline_Feralborn/fx/bake_wolf_tex.py` 產生並印出 `MouthUv`／眼睛中心（寫死在 `BloodlineWolf.cs`，換圖要重填）。GPT 原圖 `TempImage/bloodline_Feralborn_fx/src/` |
| 模擬 | `tools/art/bloodline_Feralborn/fx/wolf_sim.py` | 作者看的那支影片（v4，sRGB 混色、模擬開頭空 0.3 秒） |
| 驗證 | `tools/art/bloodline_Feralborn/fx/port_check.py` | C#＋兩支 shader 逐行翻成 numpy（遊戲貼圖、Linear 混色），畫 10 個關鍵時間點（含面向左）。**改元件或 shader 的算式要連它一起改** |

**時間軸**（元件 Inspector，從湧起開始算，共約 5.05 秒）：湧起長出 0～0.9（整隻從低 0.12 H、0.94 倍浮上來）→ 金眼點燃 0.75～1.05 → 低吼停留 → **蓄力** 1.6～1.85（往後下縮）→ **怒吼** 1.85～3.85（2026-12-23 作者：吼叫階段多 1 秒，原 1.85～2.85；0.1 秒內換怒吼圖；往前 0.05 H、往上 0.04 H、放大 7%，ease-out-back 彈一下；震動 0.35 秒衰減；鬃毛往後吹；金眼爆亮 1.8 倍再收；熱浪＋波紋）→ **散回大氅** 3.95～4.95（金眼 4.4～4.75 熄）。節奏 `IntervalMin/Max` 20～30 秒、變身後第一次 2～4 秒；觸發只看時間（走路、攻擊中也照演）。

**大小與位置**（× H＝角色可見身高）：狼高 `WolfH` 1.30（含貼圖上下留白）；貼圖左下角（鬃尾）在腳底後方 `AnchorBack` 0.80、比腳底高 `Lift` 0.02 ⇒ 狼頭壓在芬里爾頭頂後上方、鬃尾接到大氅拖地那端。熱浪方片半寬 `HazeQuad` 1.45、波前最遠 `HazeReach` 1.15。

⚠ **Linear 色彩空間**：半透明的黑疊在亮地板上會比模擬（sRGB 混）淡（PROBLEMS **E11** 的反方向）⇒ `_BodyAlpha` 0.80（模擬 0.68）；加色（金眼光暈、波紋）反而會更亮 ⇒ 光暈 ×0.6、波紋 ×0.6。⚠ 外緣微光一定要 ×(1－本體 alpha)：第一版沒乘，port_check 看到整隻狼被銀灰色墊成灰白（Linear 空間加色在暗色上很重）。數值都是 AI 估的，**實機再調**。

### `DragonPoolStyle`：潭底龍影（`BloodlineDragonPool`，2026-12-28，應龍）

應龍重製的三階特效。他外表是小孩，腳下的水裡才是真身；也跟旱魃的龜裂焦土成對（傳說裡一個興雨、一個止雨）。作者從三案（潭底龍影／雲海遊龍／行雲布雨）選這個，看過兩版模擬定案（第二版：繞圈的龍身體加長、頭縮小），並定：**走路時不要水塘，idle 幾秒後才出現水塘與表演**（跟該隱化血同一套規則）。

| 部件 | 說明 |
|---|---|
| 元件 | `Scripts/Gacha/BloodlineDragonPool.cs`，掛法同其他三階特效（`BloodlineSystem` 第 ㉑ 段）。獨立物件、排序 8（地面特效層）；位置問影子，再加 `CenterLift` 0.026 H |
| 觸發 | 畫面在播 idle 連續 `IdleDelay` **3** 秒 → `OpenTime` 1 秒擴開；走路／攻擊／過場 → `CloseTime` 0.3 秒收掉；倒下／被藏起來 → 立刻收。下次站定從頭演 |
| 繞圈的龍 | 身長 7.7 弧度（一圈多一點，尾巴收在內側），蛇形擺動往尾巴傳，沿身體有深有淺；`SwimSpeed` 0.8 弧度／秒 |
| 睜眼 | 出現後 `FirstEyeDelay` 5.6 秒第一次，之後每 20～30 秒。以繞圈的龍開始沉為 0：沉 0～0.9 → 巨龍浮上 0.7～1.8 → **1.9 睜眼**（閃光＋四圈大波＋半秒噴 60 顆水珠）→ 4.0 開始沉 → 5.2 沒入 → 4.9～6.2 繞圈的龍回來 |
| shader | `Resources/Shaders/BloodlineDragonPool.shader`，兩個 Pass：① 乘法＝地板透過水（紅吸最多）＋潭邊濕一圈 ② premultiplied＝水色、龍、波光、倒影。龍是「沿極座標中心線取龍身貼圖」，不用網格。倒影直接取角色目前那張圖（元件每幀給 uv 換算） |
| 貼圖 | `Resources/VfxEffects/BloodlineDragonPool/`：`dragon_body`（左右無縫）、`dragon_head`（俯視朝右）＝GPT 各一次，RGB 已預乘；`dragon_eyes`、`water_noise` 是線性遮罩。產生器 `tools/art/bloodline_Cloudborn/fx/bake_pool_tex.py`，GPT 原圖 `TempImage/remake_Cloudborn_fx/src/` |
| 水珠 | `VfxEmbers`（共用、全場上限 400） |

- **模擬／驗證**：`tools/art/bloodline_Cloudborn/fx/pool_dragon_sim.py`（作者看的影片；裡面還有走路時的小水灘，遊戲沒有）；`pool_shader_check.py` 把**真正的 shader** 用 glslang＋spirv-cross 轉成 GLSL 畫出來，跟模擬並排四個時間點一致，亮地板與暗地板都看過。改 shader 算式或時間軸要連模擬一起改。
- ⚠ 地板沒有折射（要 GrabPass，水淺處才看得到，不值得）；龍與倒影有。
- ⚠ 倒影假設角色貼圖沒有旋轉打包（序列圖都是單張）。

### `FireDragonStyle`：焚天龍影（`BloodlineFireDragon`，2026-12-28，尼德霍格）

熾龍重製的三階特效。作者的構想：一道火從腳底螺旋捲著身體往上竄，集結在頭上化成火龍。三版預覽：展翅的火龍（退：太醜）→ 寫實龍首＋烈火（退：龍頭太具體）→ **純火焰聚成的龍首**（定案）。攻擊時的熔岩爆（`AttackVfxId` 39）由它取代，2026-12-29 移除。

| 部件 | 說明 |
|---|---|
| 元件 | `Scripts/Gacha/BloodlineFireDragon.cs`（`BloodlineSystem` 第 ㉒ 段）。獨立物件、五層方片：地板受光（排序 8）、捲火後半圈與龍（角色 −1）、角色受光（+1，同一張圖加色疊一次）、捲火前半圈（+2） |
| 觸發 | 畫面在播 idle 連續 `IdleDelay` **3** 秒 → 演一次（約 7.5 秒）→ 還站著就隔 `IntervalMin`～`IntervalMax` **8～12** 秒再演。走路／攻擊／過場 → 留在原地 `CloseTime` 0.35 秒燒散＋噴火星；倒下／被藏起來 → 立刻收。面向在起火那一刻鎖定 |
| 時間軸（模擬秒） | 1.2 起火 → 2.55 火頭到頂 → 3.45 火球爆開 → 4.15 仰頭 → 4.95 前撲噴火 → 6.25 收 → 7.15 燒散 → 9.35 結束。**跟烤好的序列圖綁在一起，改時間要重烤** |
| 龍的大小 | 原尺寸頂端約 3.1 個身高；鏡頭跟隨時角色在畫面正中央，上面只有約 2.4 個 ⇒ 火球爆開前量「腳底到畫面上緣」，不夠就以頭頂為中心縮龍（平常約 0.68，最小 `DragonSizeMin` 0.55；空間夠就用 `DragonSize` 1）。捲在身上的火不縮 |
| 序列圖 | 流體即時算不動，離線烤成 207 格：捲火 30 格／秒（前後兩層）、龍 20 格／秒，shader 在相鄰兩格間淡化。`Resources/VfxEffects/BloodlineFireDragon/`：4 張單通道圖集（BC4）＋影格表 `frames.txt`；檔案 4.3 MB、記憶體約 7 MB。變身時背景載入（`LoadAsync`），最後一個使用者關掉時卸載 |
| shader | `Resources/Shaders/BloodlineFireDragon.shader`，一支三用（`_Mode`：火／地板受光／角色受光，混合方式由元件設）。貼圖存火的**綠色**強度，紅藍由綠反推（PROBLEMS **E53**） |
| 火星 | `VfxEmbers`（共用、全場上限 400）：沿火頭甩、爆開四散、跟著噴火衝；平常與走路時腳邊每秒約 2.5 顆（`FootEmberRate`） |

- **重烤**（`tools/art/bloodline_Blazeborn/fx/`，雲端容器跑，路徑要改）：`prep2.py`＋`prep3.py`（吃 GPT 龍圖 `dragon3_flame_gpt.png`）→ `bake.c` 編兩次（`-DFPS=30.f` 跑模式 0＝捲火、`-DFPS=20.f` 跑模式 1＝龍）→ `pack_fire.py`。`sim3.c`＝作者看的預覽影片。
- **驗證**：`fire_shader_check.py` 把真正的 shader 轉成 GLSL、照元件同一套擺位畫出來，跟預覽並排八個時間點；左右翻面、縮小、打斷燒散都畫過。
- ⚠ 只是外觀，不打怪；沒有鏡頭震動；走路不留火焰腳印（芬里爾的作者拿掉過）。

### `SwarmStyle`：蟲龍捲（`BloodlineSwarm`，2026-12-30，蟲皇）

蟲族重製的三階特效。作者的構想：蟲從土裡鑽出、四面八方朝蟲皇湧來，環繞他螺旋升高、密到像龍捲風包住他，最後四散、重新露出蟲皇。預覽改過三輪：爬行像平移（→ 俯視蟲＋步態）、散場像被打散（→ 蟲自己脫隊飛走）、蟲的造型怪（→ 不要地球上的蟲，四款異形蟲，作者決定**四種全用**）。

| 部件 | 說明 |
|---|---|
| 元件 | `Scripts/Gacha/BloodlineSwarm.cs`（`BloodlineSystem` 第 ㉓ 段）：觸發、載圖、上傳網格。獨立物件，五次繪製：地板受光（排序 8）、土洞＋影子＋土粒（8）、角色後面的蟲（角色 −1）、角色受光（+1）、角色前面的蟲（+2） |
| 計算 | `Scripts/Gacha/BloodlineSwarmSim.cs`：純數學、不碰 Unity 物件。大蟲 120＋小蟲 760，每場重抽。每幀約 0.7 毫秒（只在演出時算）；爬行路線在等待時分幀先算好 |
| 觸發 | 同焚天龍影：畫面在播 idle 連續 `IdleDelay` **3** 秒 → 演一次 → 還站著就隔 `IntervalMin`～`IntervalMax` **8～12** 秒再演。走路／攻擊／過場 → 蟲群留在原地立刻往外飛散（約 1 秒；還在土裡的不出來）；倒下／被藏起來 → 立刻收 |
| 時間軸（秒） | 0.7 開始鑽出 → 2.7 起飛 → 4.5 包滿 → 5.7 由頂端往下一隻隻脫隊 → 約 10 飛光。常數在 `BloodlineSwarmSim` 開頭 |
| 爬行 | 俯視圖朝移動方向轉；腳步跟走過的距離綁定（不會滑步）；走走停停；從洞裡爬出來時走多遠露多長 |
| 盤旋 | 三條螺旋帶＋兩成亂飛的；柱高 1.55 個身高、上寬下窄、會扭動；大蟲全部與三分之一的小蟲拖橘光；空隙用 shader 算的暗霧填 |
| 散場 | 八股蟲流，**每股一種蟲、相鄰必不同種**；一成是落單亂飛。飛出畫面才消失 |
| 四種蟲 | 鐮顎蟲、百節蟲、裂口蟲、魟形蟲；大小倍率 `SpeciesSize`（1.32／1.5／1.2／1.25） |
| 貼圖 | `Resources/VfxEffects/BloodlineSwarm/swarm_atlas.png`（2048×1024，BC7＋mipmap，約 2.7 MB；每種側飛 4、爬行 12、俯視飛 3 格）＋ `frames.txt`。⚠ 存的是**線性相乘過 alpha 再編 sRGB** 的顏色，匯入要維持 sRGB 開、`alphaIsTransparency` 關 |
| shader | `Resources/Shaders/BloodlineSwarm.shader`：一支畫全部，頂點帶種類（蟲／拖尾／影子／土洞／土粒／暗霧）；`_Mode` 另有地板受光、角色受光。發光的橘色由顏色認出來，不另存遮罩 |

- **重做圖集**（`tools/art/bloodline_Swarmborn/fx/`，雲端容器跑，路徑要改）：`prep8.py`（吃 `TempImage/remake_Swarmborn_fx/work/{reaper,serpent,maw,ray}_gpt.png`）→ `pack_swarm.py`。`sim4.py`＝作者核准的預覽影片。
- **驗證**：`sim_dump.cs.txt`＋`sim_dump_build.sh` 直接執行遊戲那份 `BloodlineSwarmSim`、倒出每幀頂點 → `swarm_shader_check.py` 用真正的 shader 畫（輸出緩衝用 8 位元 sRGB，會照遊戲截亮部），跟預覽並排；包滿時打斷、爬行時打斷都畫過。
- ⚠ 只是外觀，不打怪；沒有鏡頭震動。

## 5d. 夢境武器（`DreamWeaponId`，2026-09-23）

新手夢境教學裡，玩家是隨機一個**三階血統**，手上的武器也跟著血統走。表B 第 26 欄 `DreamWeaponId` 填 WeaponTable 的 ID。

### 怎麼裝、怎麼收

- `DreamTutorialFlow` 等玩家生出來、外觀換好之後，呼叫 `PlayerController.SetScriptedWeapon(DreamWeaponId)`。
- 底層是 `WeaponManager` 的**劇情武器覆寫**（`SetScriptedOverride`）：`GetCurrentWeapon()` 的優先序是
  **工坊模擬 ＞ 劇情覆寫 ＞ 背包武器欄**。所以**不進背包、不進存檔**，清掉覆寫就等於收回，玩家原本裝的那把自動回來。
- 離開夢境地圖（`DreamTutorialFlow.Update`）與流程物件被銷毀（`OnDestroy`）都會收回，重複呼叫無害。
- 夢境期間**玩家選單全鎖**（背包 B／倉庫 K／鍛造 Y／設定 O／ESC 開設定），見 [UI_SYSTEM.md](UI_SYSTEM.md)〈玩家選單鎖〉。
  理由：武器不在背包裡，開背包換裝只會出事。
- 留空 ＝ 不覆寫（印一則警告，沿用玩家自己裝的；新角色通常是空手 ⇒ 打不出東西）。**新增三階血統一定要填**。

### 目前的配給（全部耗魔 0；數值是起手值，實機在武器工坊再調）

| 血統 | 武器（WeaponTable／配方） | 做法 |
|---|---|---|
| 化神期 52 | **雷神驚蟄(夢境)** 110／116（2026-12-23 靈根重製，取代萬劍歸宗 60——跟一般追蹤飛劍太像、也沒有玩家版） | **GroundCast＋`PalmStyleID` 1 雷電巨掌**（DipanVfx ThunderPalmTable，見 [DIPAN_VFX.md](DIPAN_VFX.md) §4h）：滑鼠處（`Range` 9）從天上拍下一隻由電織成的巨掌，0.66 秒後拍到地上，掌下全部受傷一次，電弧貼地四竄、地上留焦黑掌印。**夢境版＝玩家版 109＋須彌 lv10（`BulletScale` 1.4）＋連擊 lv2（左右手三連拍，間隔 0.44 秒、落點左右擺開）**，每掌 120、耗魔 0、最後一掌後 0.6 秒可再放。**玩家版 109「雷神驚蟄」**（配方 115：單掌，傷害 60、耗魔 12、冷卻 1 秒；icon `icon_thunderpalm`；沒進任何抽選池，等作者定價）。競技場測試 **917「測試・雷神驚蟄」**（＝110）。萬劍歸宗 60 仍在表裡、沒有血統在用。⏳ C# 已編譯、shader 只在 Unity 外驗過、未實機 |
| 旱魃 12 | **旱魃印(夢境)** 95／110（2026-12-18 重製，取代 9 月的焚天火雨 61） | **Normal 隱形載體＋地刺表第 4 列 `Style=Lava`，武器 `BulletScale` 2（＝玩家版 96 裝須彌 lv25；作者原則：專武＝基礎版＋須彌等級，不另開大柱子的列）**（見 [GROUND_SPIKE.md](GROUND_SPIKE.md) §5b）：出拳那一下，沿出拳方向每 2.04 單位（`TrailStep`）從地底衝出一根岩漿柱（柱高 3.12、半寬 0.81：模擬定的兩倍角色高寬在遊戲裡太大，2026-12-18 作者實機後縮小 1/3）——鼓起破口 → 衝高（到頂炸開爆光＋20 道岩漿舌）→ 維持 → 崩塌 → 岩漿池冷卻成龜裂黑殼。子彈速度 6.9、柱子鼓起 0.08／衝高 0.14／維持 0.30／崩塌 0.32（作者實機：第一根出來太久，恢復成最早那版、像地刺的速度；第一根約 0.38 秒冒出）、存活 1.85 秒（約 12.8 單位、6 根柱）、判定半徑 0.8（＝柱子半寬）；**玩家版 96「旱魃印」**（icon `icon_hanbaseal` 印章）／配方 111／地刺第 4 列：單道直線、柱子一半大（＝沒裝須彌），傷害 40、耗魔 10；**夢境版內建分裂三道**（2026-12-18 作者定：`SplitLv` 2、`SpreadSpacing` 40°＝張開 80° 扇形，第一根三柱剛好不黏在一起；同日先加了追蹤 `HomingLv` 2，作者看過後拿掉，三道直線扇形）、穿透 50、每 1 秒一發、傷害 120、耗魔 0。作者在模擬上調過七輪（粗細、高度、間隔、速度、頂端爆發、GIF 顆粒誤會、細紋），「專武就是要讓玩家玩爽的，可以誇張一點」。競技場測試 **914「測試・岩漿柱」**（icon 暫借焚獄炎杖）。**玩家能裝的弱化版還沒做**（作者：專武感覺調好後再做，只縮粗細與高度）。舊的焚天火雨 61／配方 61 仍在表裡、沒有血統在用。⏳ 未實機 |
| 尼德霍格 72 | **尼德霍格之怒(夢境)** 114／70（2026-12-28 熾龍重製；彈道、傷害、節奏跟焚獄炎杖 69 完全一樣，只把特效包的圖換成自製火焰） | Normal 隱形載體：5 道 80° 扇形、追蹤 240、穿透 2、扣一次連發 2 波；沿路**噴射火焰**（地刺表 5 `Style=HellfireJet`：火球往前衝、火舌往後拖），打中怪或牆燒一團火（爆炸表 6 `Style=Hellfire`），見 [GROUND_SPIKE.md](GROUND_SPIKE.md) §5c。**玩家版 113「尼德霍格之怒」**（配方 118：一道、不追蹤、不連發，傷害 30、耗魔 7、冷卻 0.7；icon `icon_nidhoggwrath`；沒進任何抽選池，等作者定價）。競技場測試 **919「測試・尼德霍格之怒」**（＝114）。舊的 **焚獄炎杖 69** 保留（妲己 102 暫時借用，她的專武作者之後重製；本身是正式道具、沒進抽選池），2026-12-29 起也不用特效包了：沿路改成火球串（地刺表 6 `HellfireBall`）、打中燒自製火團，彈道與數值不變。⏳ 未實機 |
| 該隱 22 | **血花落(夢境)** 98／112（2026-12-21 血族重製，取代 2026-09-23 的血鳴古鐘 70／71——不符「玩家版＋須彌」原則） | **GroundCast＋`LotusStyleID` 1 血蓮花**（DipanVfx BloodLotusTable，見 [DIPAN_VFX.md](DIPAN_VFX.md) §4g）：滑鼠處（`Range` 9）冒出半透明血紅蓮花花苞，花苞長滿、三段綻放結束各打一次俯視橢圓範圍（越靠花心吃越多下，最多 4 下）；開完外圈 8 片順轉、中圈 8 片逆轉、越轉越快（作者：多轉一秒），兩層花瓣脫落躺平後**同一片**直接變成直線子彈往四周飛出（16 發，不穿透、不追蹤）。**玩家版 97「血花落」**（傷害 40、耗魔 12，ItemTable 97，icon `icon_bloodlotus`＝Gemini 產〔ChatGPT 額度用完〕）；**夢境版 98＝玩家版＋須彌**（同配方 112、`BulletScale` 2＝花大一倍、傷害 120、耗魔 0）；冷卻 1.5 秒。競技場測試 **915「測試・血花落」**（＝98）。血鳴古鐘 70／71 仍在表裡、沒有血統在用。⏳ C# 已編譯、shader 未實機 |
| 芬里爾 32 | **墜神爪(夢境)** 100／114（2026-12-22 狂族重製，取代魔狼爪 71／72——不符「玩家版＋須彌」原則） | **Normal 隱形子彈＋`BulletStyle=ClawWave`**（見下方〈墜神爪〉）：出手那一下從腳前 0.3 個身高貼地衝出黑色半透明衝擊波（21 片鯊魚鰭疊成、任何角度都對），出手爆衝、0.75 秒約 13 單位、穿透 50，地上留黑色爪痕；**夢境版＝玩家版 99＋須彌（`BulletScale` 2：衝擊波與判定大一倍）＋平行 lv2（三道箭形爪陣：中間大且在前、兩側小且落後、一起追蹤）**，傷害 120、耗魔 0、冷卻 1 秒。**玩家版 99「墜神爪」**（配方 113：單道、普通大小，傷害 40、耗魔 10；icon 暫借 `icon_wolfclaw`）。競技場測試 **916「測試・墜神爪」**（＝100）。魔狼爪 71／72 仍在表裡（71 是正式道具），沒有血統在用。⏳ C# 已編譯、shader 未實機 |
| 泰坦 42 | **山崩地裂** 65／65 | Normal 隱形載體：8 道放射（`SplitLv 7`＋`SpreadSpacing 45`＝每 45° 一道）、不追蹤、傷害 8（2026-09-23 從 5 加強）、沿路每 1 單位長地刺（`TrailEffectID 3`）、飛 0.8 秒 |
| 應龍 62 | **應龍淚(夢境)** 112／117（2026-12-28 雲龍重製，取代雷雨天罰 66——其實只有落雷、沒有雲雨，也沒有玩家版） | **RainCloud 雨雲**（新模式，見 [RECIPE_DESCRIBE.md](RECIPE_DESCRIBE.md)〈RainCloud〉、外觀 [DIPAN_VFX.md](DIPAN_VFX.md) §4i）：滑鼠處（`Range` 9）上方聚起一片烏雲、斜斜下 3 秒雨，雨區內每 0.3 秒受傷一次＋減速 lv5（−40%）；停在原地，裝追蹤珠才會追怪；冷卻 2 秒、同時最多兩片。**夢境版＝玩家版 111＋須彌 lv45（`BulletScale` 2.8，雨區半徑 5.46）**，同一個配方 117，每下 30、耗魔 0。**玩家版 111「應龍淚」**（雨區半徑 1.95，約兩隻怪寬；每下 10、耗魔 14；icon `icon_yinglongtear`＝銅龍盤著封住雨雲的淚滴寶珠；沒進任何抽選池）。測試 **918「測試・應龍淚」**（＝112）。⛔ 不要龍：雲裡游的龍、龍臉、最後重砸都試過，作者認為規格太高會讓其他三階失色。雷雨天罰 66／67 仍在表裡、沒人用 |
| 蟲皇 82 | **噬界蟲潮(夢境)** 116／120（2026-12-31 蟲族重製，取代萬蟲巢 67／68——追蹤小飛蟲跟酆都的鬼魂太像，也不符「玩家版＋須彌」原則） | **Normal 隱形子彈＋`BulletStyle=SwarmTide`**（見下方〈噬界蟲潮〉）：腳前湧出貼地蟲群，碰到怪就爬滿全身啃咬（怪照常行動），咬死後破體而出撲向附近下一隻，咬不死就鑽回土裡。**夢境版＝玩家版 115 加分裂 lv2（三股扇形 80°、怪死後每次分成兩股）、穿透 lv10（最多連傳 10 次）、追蹤 lv3、須彌（`BulletScale` 1.3）**，每口 35、耗魔 0、冷卻 1 秒。**玩家版 115「噬界蟲潮」**（配方 119：一股、直線、傳一次，每口 12、耗魔 12、冷卻 1.2；icon `icon_swarmtide`＝甲殼蟲甕；沒進任何抽選池，等作者定價）。競技場測試 **920「測試・噬界蟲潮」**（＝116）。萬蟲巢 67／68 仍在表裡、沒有血統在用。⏳ C# 已編譯、shader 在 Unity 外畫過、未實機 |
| 酆都大帝 92 | **萬魂鬼手** 77／92（2026-11-09，取代暫借的萬蟲巢 67） | Normal「萬鬼追魂」（2026-11-09 第二版）：扣一次 **2 波 × 5 顆**（`BurstLv 1`／間隔 0.25）、**往前 100° 扇形**、**慢速 4.5**、穿透 3、穿牆、飛 4.5 秒、間隔 0.9；**每顆左右飄（`WanderAngle 35`）**、**只追 5 格內的怪且在最近 3 隻裡隨機挑（`HomingRadius 5`，追蹤 200）** ⇒ 鬼魂各自飄著散開、分頭咬不同的怪；咬穿後 0.5 秒清命中名單，繞回來可再咬同一隻（第三版，同時修掉「追蹤會追牆」的舊 bug，見 BALLISTICS.md）。⚠ 第一版（放射 288°＋全場鎖最近）作者退件：往左射卻有鬼頭從右邊出來、5 顆一起慢慢轉向同一隻，像操控不靈的飛彈——這就是加 `WanderAngle`／`HomingRadius` 兩欄（彈道套件 `WanderBehavior`＋`HomingBehavior` 分散模式）的原因。子彈是素材庫 `pj3_death_wave/black`（灰黑鬼頭，刻意不用引魂幡那個紫色版）10 幀，**匯入時放大 4 倍（最近鄰）**存成 `Weapon/animation/soulGhostSkull/`，`BulletScale 5.5`（引魂幡 8.4，第一版照抄太大，第二版縮小）／`SpriteAngleOffset 360`／`FlipYWhenLeft 1` 照引魂幡 37；判定 `Radius 0.5`；**沒有命中特效**（第一版填了 56 骷髏煙，跟怪物死亡特效重複，作者 2026-11-09 要求拿掉）。傷害 4、耗魔 0。**是正式道具**（ItemTable 77，icon `UI/Icons/Equipment/icon_soulhand`，ChatGPT 依酆都鬼手產），沒進抽選池 |
| 饕餮 122 | **饕餮印** 79／94（2026-11-12，取代暫借的魔狼爪 71） | **Overhead 頭頂投彈**（新模式，玩家怪物共用 `OverheadDrop`）：畫面內 `Range` 18 的每隻敵怪頭上冒出水墨饕餮幽靈（`DropperStyle`=TaotieInk），吐出炸彈追著怪落下、爆炸半徑 1.2、傷害 6、冷卻 1、無耗魔；炸彈借火焰拋擲彈的圖；爆炸＝VfxTable 61（stylized_explosion_006 blue＋冷藍套色，作者挑）。icon `icon_taotieseal`（GPT 青銅饕餮紋方印）。⏳ 未編譯未實測。見 RECIPE_DESCRIBE〈Overhead 頭頂投彈〉 |
| 墨子 132 | **墨家機關塔** 80／95（2026-11-24，取代暫借的山崩地裂 65） | **Summon** 召喚友軍怪 46 `MoziTurret`（`BrainType=Turret`）：冷卻 1 秒、同時最多 **4** 座（2026-11-25 作者：2→4）、**滑鼠點哪就從哪升起**（配方 95 `SummonAtCursor=1`；離玩家超過 `Range`（空=8）就拉回射程邊緣、點在牆上就找最近站得住的點，2026-11-24 作者要求）。機關塔**從土裡升起**（`GroundEmerge`：遮罩擋住地面以下、整隻由下往上推 0.6 秒＋抖動＋出場煙 VfxTable 62＝特效庫 fanfx1_magic_puff_B 白色（作者在特效預覽器挑的），煙從地面冒出往上蓋過整座塔，畫布高＝塔高×1.7 自動縮放；先前試過 VfxTable 8 沙土爆炸（太大、一半在地下）與棕色貼地塵浪，都被作者退），不移動，射程 7 內有敵怪就開火：武器 81「機關塔-八方砲」配方 96＝8 方向放射（`SplitLv 7`＋`SpreadSpacing 45`）、每發傷害 **80**、間隔 **0.65** 秒（2026-11-25 作者：太弱、比不上其他三階 → 原 6／1.5；塔 `AnimFPS` 14→28，attack 23 張一輪 0.82 秒，配「冷卻 0.65＋放彈前 0.21」≈ 0.86 秒一輪，動畫不會被下一發切斷）、速度 9、飛 0.85 秒；砲彈 `Weapon/single/weapon_mohistShell`（GPT 產；`BulletScale` 0.55（11-24 先對齊砲管口徑 0.45，11-25 作者要再大一點），原本 1.6 比砲管大三倍）、命中 **VfxTable 63**（Scale 1.3，11-25 放大）（特效庫 expfx1_symmetrical_explosion_C 橘，作者嫌原本 43 炮彈爆炸太醜；43 另有血魔重炮／落星羅盤在用，所以沒改 43、另開新列）；塔本體 `Scale` 1.05（作者：放大 0.5 倍，原 0.7）；**無敵、不會被鎖定**（2026-11-25 作者改回：怪多時塔還沒開火就被拆掉；`TurretBrain` 出生即 `SetUntargetable`＝搬到 Mist 層＋擋 TakeDamage，`FindNearestEnemy` 也跳過虛體。11-24 試過「可被打、血量＝玩家最大血量 × 0.1」，`OwnerHpRatio` 欄與程式保留、46 號該格已清空）；放彈幀＝attack 第 7 張（砲管縮回）。存在 10 秒（MonsterData `LifeSeconds`）後沉回土裡。**不是正式道具**（作者 2026-11-24：非常規武器）：ItemTable 不放 80，測試用另做 **906「測試・墨家機關塔」**（WeaponTable 906 直接用配方 95，icon 暫用 `icon_mohistTurret`＝基礎圖縮製），同電龍 901～905 的格式、不進抽選。⏳ 已編譯、未實測 |
| 克蘇魯 142 | **古神黑洞** 82／97（2026-11-25，取代暫借的虛空吞口 22） | GroundCast 定點法陣＋地面特效 11：**以角色腳底為圓心放一圈 6 個黑洞**（2026-11-25 作者改；配方 `CastRingRadius` 4.8／`CastCount` 6，黑洞半徑 2.4 ⇒ 六個剛好相鄰、涵蓋離角色約 2.4～7.2；每個各自 150，重疊處吃多次；原本是滑鼠位置放 1 個）（每個半徑 2.4、存在 2 秒），**出現瞬間圈內一般怪束縛**（原地走路、不能打，**被拖向黑洞中心**、面向不變；`PullSpeed` 2，2026-11-25 作者加）、**第 1 秒單擊一次 150**、**打死的旋轉縮小捲入中心**（掉寶落在中心）；頭目不束縛、只吃傷害、正常死亡。冷卻 2.5、耗魔 0。外觀暫借 VoidMaw。測試武器 907「測試・古神黑洞」。見 [GROUND_EFFECT.md](GROUND_EFFECT.md)〈黑洞〉。⏳ 已編譯、未實測 |
| 維達爾 152 | **誅魔之刃** 84／99（2026-12-07，取代暫借的萬劍歸宗 60） | **Chain＋連鎖飛劍**（武器表 `ChainBladeStyle=BlackSword`，新外觀，見 [RECIPE_DESCRIBE.md](RECIPE_DESCRIBE.md)〈Chain〉）：**誅魔之刃這把黑劍本身**擲出去（圖示那把黑色鋸齒巨劍轉水平、壓成墨黑、劍格寶石留一點暗紅：`Resources/VfxEffects/ChainBlade/black_sword`，shader `Custom/ChainBlade`：極淡暗紅外暈、殘影），貫穿第一隻後**像一道快速的黑色閃電**閃向半徑 6 內下一隻沒打過的怪，路徑留鋸齒黑電弧（shader `Custom/ChainBolt`）（作者 2026-12-07：不要半月型劍氣，要黑劍本身貫穿跳躍），**一次擲出 3 把**（`SplitLv` 2、間距 30°＝扇形 60°）、**每把跳 5 次＝各打 6 隻**（作者 2026-12-07 改：原本 1 把跳 10 次）、每隻傷害一樣 80（不遞增不遞減）、首目標錐形鎖定 25°、冷卻 0.8、速度 20（跳躍段 ×1.2；作者：基礎版的兩倍）、大小 1.3；擊中特效 57 血濺（只在生物身上播）。**正式道具是另一把 83／98**（ItemTable 83「誅魔之刃」、icon `UI/Icons/Equipment/icon_zhumo`）：只跳 2 次、傷害 40、冷卻 1、沒有首目標鎖定（作者：最初那把只能跳 2 次、沒有其他特殊能力），沒進任何抽選池；競技場測試用另有 **908「測試・誅魔之刃」**（夢境版數值，GM 區間：傷害＝最大血量 10%） |
| 七宗罪－色慾 172 | **慾望地獄(夢境)** 88／103（2026-12-10，取代暫借的死氣波 86） | **Parabolic 四邊丟愛心炸彈**：每按一次，**上下左右畫面外各丟 3 顆**（`LaunchSource=OffscreenEachSide`＋`SplitLv 2`，共 12 顆），落點在**以滑鼠為中心、寬高＝螢幕 1/4 的矩形內隨機**（`LandingArea=MouseRect`；廣角珠每 +10° 矩形 +10%），**只落在怪走得到的地方**（牆、水裡不丟），飛 0.9 秒（±20%），**落地順著飛進來的方向往前彈 2 下**才爆炸（`GroundBounces 2`）。每顆各自隨機一種顏色（`GroundEffectPool 12\|13\|14`，炸彈變體、不留地面圈）：爆炸傷害 60、**半徑 2**＋同色煙塵（ExplosionTable 2～4），**被炸到的直接中 debuff：粉紅＝緩速、深紅＝暈眩（必暈）、紫羅蘭＝中毒**；頭目照規則免疫控制。炸彈＝GPT 畫的**哥德式圓球炸彈**（黑鐵球＋金色鏤空籠架與尖刺、窗格透出紅寶石核心（中間一顆愛心窗）、麻繩引信與火光、黑玫瑰；深紅原圖 `Weapon/single/weapon_lustbomb`，粉紅／紫羅蘭是 AI 只把核心換色的 `_pink`／`_violet`，由地面特效表 `BulletSprite` 指定），`BulletScale` **2**（2026-12-10 晚作者：太小、放大兩倍；配方 `AreaRadius` 同時 2→1，爆炸半徑仍是 1×2＝2）；icon `icon_lustbomb`＝同一張深紅炸彈。前一版「心形鍛造手雷」（`weapon_lustheart*`／`icon_lusthell`）作者嫌縮小後看不出是炸彈也看不出是愛心，檔案留著備用，換回去只要改武器表／地面特效表／道具表的路徑。正式道具（玩家能裝的弱版）**87 慾望地獄**（配方 102：一次只丟 **1 顆**、從畫面外隨機一邊、傷害 40、耗魔 8，落點規則同上）；競技場測試 **910**（＝88）。數值都是起手值。第一版（同日）有 3 秒同色地面圈，作者嫌煙被圈蓋住而拿掉。見 [RECIPE_DESCRIBE.md](RECIPE_DESCRIBE.md)〈Parabolic〉、[GROUND_EFFECT.md](GROUND_EFFECT.md)〈拋物線隨機池〉 |
| 伊邪那美 162 | **死氣波(夢境)** 86／101（2026-12-08，取代暫借的誅魔之刃 84） | **Laser＋黑色雷射**（武器表 `LaserStyle=DeathSkull`，新外觀，見 [LASER.md](LASER.md)〈黑色雷射 LaserStyle〉）：一次 **3 道**（`SplitLv 2`＋`SpreadSpacing 30`＝扇形 60°）、**追蹤彎曲 `HomingLv 5`**、穿透 50、長 11、每 0.2 秒 DOT 30、`BeamWidth` 0.8。黑芯光束＋灰黑死氣，旁邊不定時浮出煙霧骷髏。正式道具（玩家能裝的）是 **85 死氣波**（配方 100：單道、不追蹤、長 9、每 0.25 秒 20、寬 0.6，特效一樣）；競技場測試 **909**（＝86） |
| 莫莉甘 182 | **女妖之嚎(夢境)** 90／105（2026-12-11，取代暫借的死氣波 86） | **Aura 聲波圈**（同佛光：按住開火、跟著身體的圓形範圍；地面特效 15，新畫法 `RenderMode=SoundWave`＝熱浪式空氣擾動、沒有邊線，見 [GROUND_EFFECT.md](GROUND_EFFECT.md)〈聲波〉）：半徑 4（× 體型 1.3；2026-12-11 作者由 3 加大）、每 0.3 秒傷害 **50**（2026-12-11 作者：要 2～3 下打死新手夢境的怪〔50～120 血〕，由 20 調高）、每次順便上 **緩速 Lv5**（−40%）。正式道具 **89 女妖之嚎**（地面特效 16：半徑 1.5、無緩速、傷害 12、耗魔 10／秒），測試 **911**（同夢境版）；icon `icon_bansheewail`（青銅護符裡哭嚎的報喪女妖、嘴裡吐出聲波弧） |
| 三足金烏 192 | **夜鴉風暴(夢境)** 92／107（2026-12-14 專武） | **Spirit 靈獸、`Kind=Tornado` 烏鴉龍捲風**（SpiritFxTable 3，見 [DIPAN_VFX.md](DIPAN_VFX.md) §4e〈龍捲風〉）：一次 **3 道**（`SplitLv 2`＋`SpreadSpacing 60`）往前扇形出發、**內建追蹤 `HomingLv` 3**（2026-12-14 作者要求；原本平常亂竄、裝追蹤珠才追）、冷卻 0.8 秒（原 2 秒）；只傷害不吸怪（每 0.3 秒 30、6 秒）；照地圖通行（牆過不去、水坑家具捲得過去）。正式道具 91（1 道、耗魔 12）、測試 912 |
| 太歲 202 | **太歲彈(夢境)** 94／109（2026-12-16 專武，取代暫借的饕餮印 79） | **Normal 一般子彈＋`BulletStyle=FleshBall` 貼地滾動的肉球**：每 **0.5 秒**滾出一顆（可同時多顆；2026-12-16 晚作者從 1 秒調快），**速度 6**（作者：要有沉重感）、**追怪 `HomingLv` 2**（每秒轉 90°，朝目標緩緩靠過去、不急轉）、**牆與怪都彈**（`BounceTarget=All`、`BounceLv` 50）、每彈一次速度 ×1.08（`BounceAccel`，最快 2 倍）、同一隻怪 **0.3 秒**內只算一次（`RehitInterval`，冷卻中撞到照樣彈）；碰撞傷害 **80**（2026-12-16 晚作者：威力 ×2，原 40），**5 秒後原地爆炸**：範圍＝**球半徑 ×1.1**（`AreaRadius` 0.218 × `BulletScale` 6＝1.31；球半徑＝圖 0.248×BulletScale×`PlayerScale` 0.8＝1.19，碰撞半徑 1.2 對齊）、傷害 ×3＝**240**，爆裂特效 VfxTable 64（第二版：跟球差不多大、肉塊只噴出球外一點點）。速度感／重量感：依速度滾動、殘影、撞擊壓扁、撞到怪命中定格、影子、依球底 Y 排序、**滾動揚起塵土**（武器表 `TrailBurstID` 5＝ExplosionTable 只開煙層的一列、`TrailStep` 0.7，從球後下方冒）。球＝作者給的肉球圖去背（`BulletScale` 6＝作者實機後要求放大兩倍）；icon `icon_taisuibomb`（GPT 照夜鴉風暴的框重畫）。正式道具 **93 太歲彈**（直線、不追不彈，撞到牆或怪、或滾 1.7 秒就爆：速度 7、球 `BulletScale` 3.6〔放大一倍〕、碰撞 30、爆炸＝球半徑 ×1.1、×2；耗魔 10）、測試 **913**（＝94；**94 是夢境武器、沒有道具列，作弊面板拿不到，要測夢境版就拿 913**——其他專武的夢境版也一樣）。同日歷次調整（血痕拿掉、放大、爆炸大小、轉彎）見 PROGRESS。見 [RECIPE_DESCRIBE.md](RECIPE_DESCRIBE.md)〈Normal〉 |

⚠ **放射狀要用 `360 − 360/N`，不要填 360**：分裂角度是「頭尾兩顆各在 ±角度/2」，填 360 會讓第一顆和最後一顆重疊在同一個方向。

---

### 墜神爪（`BulletStyle=ClawWave`，2026-12-22 芬里爾專武）

作者：搭配芬里爾 attack 由下往上揮爪，**三道爪子氣浪往前衝、地上留三道爪痕**（參考暗黑 4 術士「恐懼之爪」）。模擬調了 19 版（`tools/art/bloodline_Feralborn/fx/claw_*.py`，過程見 PROGRESS 狂族重製⑨），定稿＝`claw_impact_anim.py` i4。作者定：**玩家版單道普通大小、夢境版三道、大小＝i4、一次分裂出三道**；名字作者取。

| 東西 | 檔案 | 說明 |
|---|---|---|
| 外觀管理 | `Scripts/Weapon/ClawWaveShot.cs` | 一次扣扳機一個（`WeaponCastService.FireNormal` 開），每顆子彈一道：衝擊波網格（每幀依頭的位置與方向組 21 片）、擾動方片、爪痕帶子（記錄子彈實際走過的路）、起點地裂；一發一個腳前衝擊環；粒子（`ClawWaveDust`，全場共用三個 ParticleSystem）。尺寸常數都在檔頭（× 芬里爾身高 H＝2.925） |
| 飛行方式 | `Scripts/Weapon/ClawWaveMotion.cs` | `ClawLaneBehavior`：出手爆衝（巡航＝配方 `Speed`，前 0.1 秒衝約 1 H）；爪陣領頭記錄路徑、跟隨道照路徑擺位 |
| 衝擊波 | `Resources/Shaders/ClawWaveFin.shader` | 21 片鰭（中間最大、兩側收成橢圓橫切面）；鰭形＝前緣外凸大弧、尾緣往下流的波浪；黑色半透明、上濃下淡；切片法的解析式 |
| 擾動 | `ClawWaveHaze.shader` | 衝擊波後面的背景被推開。**不具名 GrabPass**（每道各抓一次）——具名的一幀只抓一次，衝擊波在角色前面時會抓到還沒畫角色的畫面、把角色擦掉 |
| 爪痕 | `ClawWaveMark.shader` | 黑色的溝，沿路忽寬忽窄、偶爾斷一小段 |
| 地裂／衝擊環 | `ClawWaveBurst.shader` | `_Mode` 0 每道起點放射地裂（0.08 秒裂開）、1 腳前塵土衝擊環（0.45 秒擴散到 1.8 H） |
| 粒子 | `ClawWaveDust.shader` | 塵土（微墜、長大 2.4 倍）、黑霧（往上飄、越飄越慢）、碎石（往上噴再掉） |

- **時間軸**（一道）：從地裡竄出 0.07 秒（稍微衝過頭）；出手拉長最多 2 倍、壓矮到 0.58，0.06 秒最大、約 0.3 秒恢復；子彈結束（時間到或撞停）0.15 秒直接淡掉（作者：不要炸散、直接消失）。爪痕在**這一發所有道都結束後**再留 1.5 秒、0.3 秒**一起**淡掉（地裂跟著）。餘震每 0.16 H 一團，衝擊波經過那一點 0.08 秒後爆（作者：要緊跟在衝擊波身後）。**沒有鏡頭震動**（作者不喜歡）。
- **大小**：衝擊波高 1.00 H、長 1.05 H、厚 0.40 H，× 武器 `BulletScale`（須彌珠）× 施放者 `PlayerScale` × 爪陣大小；判定半徑＝配方 `Radius` × `BulletScale`（同岩漿柱）。爪痕、地裂、衝擊環、粒子**不吃** BulletScale（i4 定稿時作者只放大衝擊波）。
- **箭形爪陣**：配方有平行（`ParallelLv`）而且沒有「發射時分裂」時：最中間那道領頭（大 1.15 倍、照常飛／追蹤／反彈），其他道每幀擺到領頭走過的路往回退 `FormationBack`（0.3 H＝0.88）× 第幾道、再側偏自己的道距（大 0.85 倍）——轉彎時間距不變、不交叉；領頭先結束時其他道沿原路走完再直飛。偶數道時中間兩道都是 1.0 倍。有「發射時分裂」時退回一般平行彈（各自散開、各自追蹤，外觀都 1 倍）。
- **出手點**：`PlayerController.ShootNormal` 對這個樣式改成腳前 0.3 個可見身高、往上抬一個碰撞半徑（同太歲彈），方向從腳下看向滑鼠（地上的東西從胸口瞄會偏）。
- **珠子**：分裂（發射時）、平行、追蹤、反彈、穿透、須彌都吃。⚠ 打中才分裂／飛到底才分裂生出的子彈**沒有外觀**（只有傷害）。
- **Linear 色彩空間**：模擬在 sRGB 疊色，暗色半透明在 Linear 疊會淡很多（PROBLEMS E11）⇒ shader 先照模擬疊完、最後不透明度改 1−(1−a)^γ（衝擊波 1.7、其他 2.0）。`port_claw.py` 把三支主要 shader 逐行翻成 numpy 跟模擬並排比，濃度差 2% 內；**改 shader 算式要連它一起改**。

### 噬界蟲潮（`BulletStyle=SwarmTide`，2026-12-31 蟲皇專武）

作者從三個提案選「會傳染的蟲海」，再定兩條規則：**咬不死就到此為止**（清小兵強、打頭目弱）；**被咬的怪照常行動**（不然太強；要限制移動靠以後的狀態珠）。四種異形蟲與三階特效〈蟲龍捲〉共用同一張圖集。

| 東西 | 檔案 | 說明 |
|---|---|---|
| 玩法 | `Scripts/Weapon/SwarmTideShot.cs` | 一次扣扳機一個（`WeaponCastService.FireNormal` 開）。一顆隱形子彈＝一股蟲潮的頭；`PlayerController.HandleBulletHit` 碰到怪時交給它 |
| 蟲群計算 | `Scripts/Weapon/SwarmTideSim.cs` | 純數學，全場共用一份，最多 1700 隻；夢境版約 800 隻、每幀約 0.4 毫秒 |
| 畫面 | `Scripts/Weapon/SwarmTideField.cs` | 全場共用一個，閒置 30 秒收掉。地上的蟲每 0.5 單位一批，照 `MapDepthSort` 跟角色與地上物排前後；身上的蟲夾在那隻怪前後 |
| shader | `BloodlineSwarm.shader`（蟲、拖尾、影子、土洞、血沫）、`SwarmGnaw.shader`（怪身上被啃的樣子） | 被啃的程度跟著血量：小兵很快露出血肉，頭目只有零星傷口 |

- **流程**：頭碰到怪 → 0.15 秒後開始咬，每 `DotInterval` 秒一口（武器 `Damage`），最多 `BiteSeconds` 秒 → 咬死：屍體 0.22 秒溶掉、蟲炸出來撲向 7 單位內、中間沒牆擋、這一發還沒咬過的怪；咬滿沒死：蟲掉下來鑽回土裡。
- **珠子**：穿透＝傳染次數（不是穿過去）；分裂＝一次幾股，而且怪死後一次分成兩股；平行、連擊照一般子彈；追蹤只管第一股（傳染出去的一定會撲過去）；須彌＝蟲潮寬度與判定；疾發＝冷卻與每口間隔；遠射＝蟲潮跑多遠。
- **狀態珠**：每一口都算命中，緩速、束縛之類的珠子裝上就生效，不用改程式。
- ⚠ 同一發的蟲潮**不會咬同一隻兩次**，其他股從旁邊過去；一發最多咬 30 隻。
- ⚠ 咬的時候刻意關掉擊退：擊退會讓怪停止思考 0.1 秒，每 0.25 秒一口等於偷偷定住牠。
- ⚠ 屍體溶掉只用在一般怪（`MonsterController.MarkDevoured`，不播一般死亡煙）；頭目（`Controllable=0`）照原本的死法，但蟲照樣會傳出去。被別的東西打死時也會傳染。
- ⚠ GM 測試武器每下固定扣最大血量 10%，咬滿也不死，所以這把放大 2.5 倍（每口 25%）。
- 可破壞的地上物、牆：照一般子彈算一下傷害，蟲潮撞到就散掉。
- **驗證**：`tools/art/bloodline_Swarmborn/fx/` 的 `tide_dump.cs.txt`＋`tide_dump_build.sh` 直接執行遊戲那份 `SwarmTideSim`（怪會邊被咬邊走、含一隻咬不死的頭目）→ `tide_scene.py`＋`tide_gdraw.py` 用真正的 shader 畫。⚠ `SwarmTideShot` 用到 Unity 物理，外面跑不了，玩法規則是在 `tide_dump` 裡照著重寫一遍。

## 5e. 血統自帶的被動武器（2026-12-03 起走 `Effects`；舊欄 `PassiveWeaponIds` 只留相容）

升到某個血統就自動帶著被動武器（這個機制還在，但目前沒有血統使用）：在表B 的 **`Effects`** 欄填那個**被動武器效果**（GemTable 裡 `PassiveWeaponID` ＞ 0 的效果），
例 `應龍水珠:1`。它跟裝備內建的、珠子給的**同一種效果等級相加、只出一把**，總等級＝每次出手射幾道——
例如血統（lv1）＋應龍護身符（lv1）＝一組水珠、每次射兩道。輪迴回人類、喝藥進階、夢境覆寫血統，
`PlayerController` 每幀比對血統 Id、變了就重算，本體當場換。完整規則見 [PASSIVE_WEAPON.md](PASSIVE_WEAPON.md)。

目前填了誰：**沒有**。應龍 62 的 `應龍水珠:1`（GemTable 40 ⇒ WeaponTable 72）2026-12-28 作者移除；水珠現在只來自應龍護身符 503。

> 表B 第 27 欄 `PassiveWeaponIds`（2026-10-01 的舊掛法：直接填 WeaponTable ID、每填一次獨立一把、沒有等級）程式還讀，
> 但現在**沒有任何一列填它，新的不要再用**。

應龍原本神格特效的環繞水球（`OrbitVfxId=38`）已於 2026-10-01 拿掉：被動武器的本體也是 VfxTable 38，兩種水球會疊成一堆，
作者當時拍板「靠應龍水珠撐起三階特效」；2026-12-28 重製後三階特效改由 `DragonPoolStyle` 潭底龍影負責，血統自帶的水珠同日移除。

---

## 6. 多語系

血統系統的字串佔 **2001–2099** 段（`LanguageTable.csv`）。取用一律走 `BloodlineSystem` 內的
`Txt(id, fallback)`，語言表還沒補也不會變成 `[lang:2001]`。

| id | 用途 |
|---|---|
| 2001–2005 | 通用擋下（不是藥劑／已定型／表裡找不到／背包沒有／沒載入角色） |
| 2006–2010 | 進階擋下（尚未覺醒／不屬任何系列／尚未成熟／已在此之上／已至頂點） |
| 2011–2012 | 確認視窗文案（起始／進階） |

> ⚠ **進階相關的字串不准說出下一階的名字**（2026-12-17 作者）：下一階要喝下去變身才揭露（燃燈記憶也照這條）。2008「尚未成熟」與 2012「進階確認」都只說「下一階」；2012 只帶 `{0}`＝藥劑名、`{1}`＝目前血統名。
> **`TryDrink` 成功時會記進燃燈記憶的帳號層紀錄**（`BloodlineMemoryRecords.RecordBloodline`，見 [BURNING_LAMP_MEMORY.md](BURNING_LAMP_MEMORY.md) §3）；作弊面板變身與夢境覆寫不寫。
| 2013–2015 | 成功說明（起始／進階）與泛用失敗。⚠ 前兩者**目前沒有人顯示**（成功不跳 Toast），2015 仍在用 |

---

## 7. 怎麼加一個新系列

1. 表A 加一列（Id 接續，例如第六個系列）：`6,<系列Key>,<系列名>,60,61,62,...`
2. 表B 加三列：Id 60/61/62，填 `SpriteFolder`、`BodyScale`（先填 1，實機看過再調）與五屬性
   —— 只填到 `Note`（第 12 欄）就好，後面的光環／拖尾欄**留空不補逗號**，跟現有列一樣
3. 美術：`SequenceImage/<系列Key>/<SpriteFolder>/{idle,walk,dead,attack}/` 與 `Talk/<系列Key>/<SpriteFolder>/<6 種情緒>.png`（normal/happy/angry/cry/fear/hurt）
   —— **兩個資料夾都要開一層系列資料夾**（名字＝表A 的 `Key`），表B 的 `SpriteFolder` 就填 `<系列Key>/<角色資料夾>`
4. **跑 `Project Tools → Sync Map Assets`**
4b. ⭐ **立繪驗證（必做，每個新血統、每次換任何一張主角立繪都要）**：照 §2〈主角立繪驗證〉跑工具＋看圖＋實機各一次，三階都要（不是只看新的那一階）。**沒跑過不准說「立繪好了」。**
4c. **更新角色高度對照表**：序列圖放好、`BodyScale` 填好後跑 `python3 tools/art/art_remake/tools/bloodline_lineup.py`，打開新系列所在那張跟其他血統並排看大小（見 §2〈角色高度對照表〉）；之後實機調 `BodyScale` 也要再跑一次
5. `ItemTable.csv` 加**三瓶**（見 §3 的編號規則：藥劑 ID＝`3000 + 血統 Id`；**名稱一律 `N階<系列名>血統藥劑`**，例「1階機甲血統藥劑」——2026-11-25 作者：少了「血統」兩字，「機甲藥劑」看不出是什麼）：第一階（`BloodlineID` = Stage1Id）、
   第二階直達（= Stage2Id）、第三階直達（= Stage3Id）。例：第 10 系列＝3100／3101／3102。
   三瓶的 `IconPath` 都填共用血瓶 `UI/Icons/Items/positions/bloodline/bloodline_BaseBottle`
5b. 美術（icon）：丟一張 `bloodline_Logo_<系列Key>.png` 進 `Resources/UI/Icons/Items/positions/bloodline/`
   —— 檔名的 `<系列Key>` 必須等於表A 的 `Key`。**程式一行都不用改**，三瓶會自動變成
   「血瓶＋這張圖騰＋一/二/三階星星」（見 §3〈背包圖示〉）
6. `BaseBloodRoll.csv` 加一列（只放第一階那瓶；直達藥劑目前不進池，見 §8）（或做成 `unlockRoll` 觸發解鎖）
7. 第三階那一列填 **`DreamWeaponId`**（新手夢境教學會抽到它，留空＝夢裡空手），見 §5d
7c. **攻擊動畫：去掉畫進圖裡的特效（移不乾淨就砍那張／請作者重繪）→ 砍掉出手後多餘的幀 → 填表B `AttackReleaseFrame`（出手幀，每個血統都要填）→ 量攻擊大小**（見 §2〈`AttackReleaseFrame`〉）
7b. **夢境台詞**：DramaTable 加一列（Type 2、TalkGroup 新號）＋ DramaTalkTable 一句（`Text` 填 `lang:<id>`，字串放 LanguageTable 1011–1099「夢境」段，句型「在夢中，我是……」——⭐ **一律以「在夢中」開頭**，作者 2026-12-10 定；作者給的句子沒寫就幫他補上，英文欄同樣以 “In my dream,” 開頭），再把那個 drama id 填進表A 的 **`DreamDramaId`**——⚠ 不填就走 `31+SeriesId`，第 9 個系列起會撞到既有對話
8. 想讓某一階自動帶被動武器（像以前應龍的水珠）→ 在 **`Effects`** 填那個被動武器效果（`應龍水珠:1`），見 §5e

**進階藥劑不用動**——它是全系列通用的。程式碼一行都不用改。

> 測某個三階血統的夢境：`DreamTutorialFlow.DebugForceBloodlineId` 填它的 id（0＝正常隨機），測完改回 0。

---

## 8. 目前缺口

- **力量／敏捷／魔力／體力仍只存不套用**，等角色屬性系統（`WalkSpeed` 已於 2026-09-09 接上，見 §4）。力量沒有攻擊力欄位可對（傷害在武器表）、敏捷目前遊戲裡沒有任何對應物；魔力／體力要對到 `CombatStats` 的 MaxMana／MaxHealth，得先解掉 §4 那個 `ReviveFull()` 的坑
- **表B 現有的 `WalkSpeed` 數字是屬性系統前的佔位值**（人類 5、其他 12 個血統一律 10），接上之後等於「一喝藥就兩倍速」。要嘛重填成實際想要的速度、要嘛清空該格（＝不改速度），實機調過再定
- **玩家沒地方「事後」查自己的血統與階段**——喝下去當下有立繪揭示面板，但之後就沒地方看了。等角色資訊面板
- `SkillId` 仍是死欄（技能系統不存在）
- 目前二十個系列（肉芝、夜鴉、女妖、慾望、獵魔人、鬼母見下方各自一條；殭屍、血族、狂族、土裔、靈根、雲龍、熾龍、蟲族、萬魂、青丘、天使、暴食、機甲），資料都齊（萬魂、天使的序列圖暫代，見下）；再加系列照 §7 走。**雲龍／熾龍的 `BodyScale` 以鬼差為 1：鍾馗 1.7、酆都 1.3（2026-11-09 作者看過正式序列圖後指定）、`WalkSpeed` 留空、五屬性是佔位值，六個血統都還沒實機看過**；尼德霍格的神格特效已填（§5b）、應龍的神格三層已清空改由被動武器應龍水珠撐（§5e），都還沒實機看過。狂族的立繪除了 `normal` 之外目前是暫代圖（與旱魃同一張），美術到了直接覆蓋檔案即可
- **改名（2026-12-28，作者）**：血統名跟角色名重複，漫畫姓名牌會變成「殭屍一階 殭屍」⇒ 殭屍一階「殭屍」→ **遊屍**（出自袁枚《續子不語》；英文 Wandering Corpse）、獵魔人一階「獵魔人」→ **守夜人**（Nightwatcher）、天使二階「天使」→ **戰天使**（War Angel）。改的是表B 10／150／111 `DisplayName`、表A 說明、BaseBloodRoll 註解、語言表占位、`promo_en.csv`；**系列名（殭屍／獵魔人／天使）、藥劑名、Key、資料夾都不變**。血狂之爭台詞裡的「獵魔人」指的是血統，也不變。較早的文件段落仍用舊名。
- **改名（2026-12-10 晚，作者）**：青丘第三階「九尾天狐」→ **妲己**、慾望第三階「七宗罪－色慾」→ **色慾**（表B 102／172 `DisplayName`、表A 說明、DramaTable 84／107 名稱、BaseBloodRoll 註解；英文 Key、資料夾、`TailStyle`／`MistStyle` 不變）。妲己的夢境台詞 `lang:1014` 作者同時改成「在夢中，我是讓帝王為之傾倒的絕世佳人`\n`也是有著九條尾巴的無敵大妖」（英文 AI 譯）；色慾的 `lang:1021` 不改。文件裡較早的段落仍用舊名。
- **改名（2026-12-11 晚，作者）**：女妖第三階中文名「莫莉甘」→ **莫莉卡**（表B 182 `DisplayName`、表A 說明、DramaTable 108 名稱、BaseBloodRoll／GroundEffect／Recipe／StandTable 的備註、程式註解一起改；英文 Key `Morrigan`、資料夾、檔名不變）。文件裡較早的段落仍用舊名。
- **肉芝系列（2026-12-15 加）目前的狀態**：表A 第 20 列（Key `Fleshborn`、`DreamDramaId`=110）、表B 200～202（肉芝人 Fleshling／視肉 Shirou／太歲 Taisui；`BodyScale` 1／1.2／**1.56**（太歲 2026-12-16 作者：1.3 再放大 1.2 倍；一、二階仍是先填值）、五屬性佔位、`WalkSpeed` 留空；`AttackReleaseFrame` **5／6／11**（2026-12-16 正式序列圖）；202 `DreamWeaponId`＝**94 太歲彈(夢境)**（2026-12-16 專武，見 §5d））、三瓶藥劑 3200～3202（TipStats／TipLore 照 GPT 概述）、血統池 3200、夢境台詞 drama 110／TalkGroup 107／DramaTalk 302（`lang:1024`）。角色圖照作者自畫示意圖＋GPT 概述（`ArtSource/Bloodlines/Fleshborn/`）：二階沒有觸手、三階背後六條肉鞭。立繪一、二階窄版、**三階寬版**；成品瓶 `bloodline_Fleshborn.png`。**序列圖**：三階全部是正式圖（2026-12-16；一、二階攻擊只留第一拳、三階砍定格尾巴；太歲 dead 縮 0.90 對齊 idle；影子重算，肉芝人 idle／walk、視肉 attack 手填）。三階專武＝太歲彈（2026-12-16，見 §5d）；神格特效之後再做。**太歲另有「蟄伏」**（站 5 秒縮成肉球，見〈蟄伏〉）。待辦見 TODO〈肉芝血統〉。
- **夜鴉系列（2026-12-14 加）目前的狀態**：表A 第 19 列（Key `Nightcrowborn`、`DreamDramaId`=109）、表B 190～192（夜鴉門徒 CrowDisciple／姑獲鳥 GuhuoBird／三足金烏 ThreeLeggedGoldenCrow；**`BodyScale` 1／1.35／1.25**〔作者定：二階最大、三階小一點、一階最小〕、五屬性佔位、`WalkSpeed` 留空；`AttackReleaseFrame` **9／7／17**（三階 2026-12-14：7 → 10〔作者：太早〕→ 換新臉側身序列圖後 17＝抬手掌心朝前推出）；192 `DreamWeaponId`＝**92 夜鴉風暴(夢境)**，見 §5d）、三瓶藥劑 3190～3192（TipStats／TipLore 照 GPT 概述；二階短句「長肢垂翼」→「長肢利爪」：定稿沒有翅膀）、血統池 3190、夢境台詞 drama 109／TalkGroup 106／DramaTalk 301（`lang:1023`「在夢中，我曾棲於長夜，`\n`如今連太陽也須向我俯首」）。**性轉血統**；三階**不做三足**（作者：要漂亮帥氣讓人想玩），三階角色圖都是作者自己調整的版本（`ArtSource/Bloodlines/Nightcrowborn/`）。立繪三階窄版（**三階 2026-12-14 晚整組換新臉**：作者給新一般圖與新臉特寫，一般圖與六張立繪都重畫，見 PROGRESS；在那之前 angry／hurt 曾重產：作者說憤怒的手掌畫反了——這兩張雙手藏進羽袖、表情只在臉上（⚠ 作者澄清：**不是**不准畫手，只是那張畫錯了；手可以畫，但要畫對）；舊圖備份 `TempImage/bloodline_Nightcrowborn/backup_talk_s3_20261214/`）、二階另有轉換面板專用 `intro.png`（前傾鳥頭左移 175px），`check_bloodline_portraits.py` 三階 FAIL 0（WARN 只有神冠尖／羽冠高過螢幕頂）；成品瓶 `bloodline_Nightcrowborn.png`。正式序列圖（AutoSprite 512 格縮 256）：攻擊一、二階只留第一拳（作者要求），三階砍定格尾巴；`ShadowAnchorTable` 12 列（一階 walk、三階 walk X 手填）。**神格特效＝黑日 `SunStyle`=BlackSun**（2026-12-14，見 §5b〈`SunStyle`：黑日〉；表B 表頭加第 43 欄）。產圖過程見 [CHATGPT_IMAGE_WORKFLOW.md](CHATGPT_IMAGE_WORKFLOW.md) §7.14、待辦見 TODO〈夜鴉血統〉。
- **女妖系列（2026-12-11 加）目前的狀態**：表A 第 18 列（Key `Bansheeborn`、`DreamDramaId`=108）、表B 180～182（怨靈 Wraith／報喪女妖 Banshee／莫莉甘 Morrigan；`BodyScale` 1／1.2／1.3、五屬性佔位、`WalkSpeed` 留空；182 `DreamWeaponId`＝**90 女妖之嚎(夢境)**（2026-12-11 專武：聲波圈持續傷害＋緩速；正式道具 89、測試 911，見 §5d）；表頭新增第 42 欄 `StandStyle`，只有 182 填 `Banshee`）、三瓶藥劑 3180～3182（TipStats／TipLore 照 GPT 概述）、血統池 3180、夢境台詞 drama 108／TalkGroup 105／DramaTalk 300（`lang:1022`「在夢中，我曾為死亡而哀鳴，`\n`如今死亡亦須聽命於我」）。**第一個雙主體角色**：三階本體莫莉甘雙手叉胸、身後的半透明替身報喪女妖代替出手（見 §5b〈`StandStyle`：替身〉，⏳ 已編譯、未實機）。**立繪與成品瓶已裝**：`Talk/Bansheeborn/Wraith`（窄版）、`Banshee`（寬版，轉換面板 `--cx 555`）、`Morrigan`（只有本體、窄版 `--cx 420`；雙主體合成版作者看過撤掉）；報喪女妖另有轉換面板專用的 `intro.png`；成品瓶 `bloodline_Bansheeborn.png`（淡銀紫霧液、哭嚎女面紋章、深紅頸飾、閉眼羽兜瓶塞）。**正式序列圖已接上**（2026-12-11，作者 AutoSprite；`ArtSource/封存 3` 的 11 張合圖）：二階 walk＝idle 同一組（飄著走；作者說走路版一直畫成用腳走；2026-12-11 晚換成 AutoSprite 完美循環版 `-trimmed` 16 張，25 張完整版頭尾接不起來）、attack＝cast 嘶吼，二階沒有替身專用動作（`attack_ghost`／`dead_ghost` 作者決定不做：替身攻擊沿用嘶吼、消散用程式做）；attack 砍出手後〔一階只留一拳 1～10、二階 1～15；三階 2026-12-11 晚換成「舉手指向前方」1～13〕、`AttackReleaseFrame` **7／7／13**；三階 idle 原圖畫太大，以腳底縮 0.57；`ShadowAnchorTable` 12 列離線算（二階 idle／walk／attack 手填：裙襬鬼爪讓寬度失真）。定稿角色圖在 `ArtSource/Bloodlines/Bansheeborn/`；產圖過程見 [CHATGPT_IMAGE_WORKFLOW.md](CHATGPT_IMAGE_WORKFLOW.md) §7.13、待辦見 TODO〈女妖血統〉。
- **慾望系列（2026-12-09 加）目前的狀態**：表A 第 17 列（Key `Succuborn`、`DreamDramaId`=107）、表B 170～172（慾奴 DesireThrall／魅魔 Succubus／七宗罪－色慾 Lust；`BodyScale` 1／1.2／1.3、五屬性佔位〔一階偏魔力敏捷、二三階魔力型〕、`WalkSpeed` 留空，都待正式序列圖後實機調）、三瓶藥劑 3170～3172（TipStats／TipLore 是 AI 寫的，作者可改）、血統池 3170、夢境台詞 drama 107／TalkGroup 104／DramaTalk 299（`lang:1021`「在夢中，我是七宗罪中的色慾，`\n`我蒙上雙眼，卻看得見眾生心底最深的渴望」，AI 擬句待作者定）。**立繪與成品瓶已裝**（`Talk/Succuborn/{DesireThrall,Succubus,Lust}/` 三階都窄版；成品瓶 `bloodline_Succuborn.png`＝玫瑰紅液、羊角愛心徽章、蝠翼瓶塞）。定稿角色圖在 `ArtSource/Bloodlines/Succuborn/`（`DesireThrall_old_tunic.png` 是改成「半裙過渡」前的舊一階，留著備查）。**正式序列圖已接上**（2026-12-10，作者 AutoSprite；`ArtSource/封存 3` 的 12 張合圖用 `split_sheet.py` 切）：二階 **walk＝fly**（作者要她飄著走）、**attack＝kiss**（飛吻）；一階 attack＝cast；**三階 attack 2026-12-10 晚換成 kiss**：第一版（作者原提示詞）AI 加了一整段轉身甩披風、頭尾接不起來，作者照 AI 建議改提示詞重產第二版（原地、出手在前段、收回到第 1 張的姿勢、不畫特效），第二版眼罩不見、提示詞再加「每一張都戴眼罩」重產第三版＝現行：25 張全留、**出手幀 12**（手往前送最遠），AutoSprite 出的是 512 格，縮成 256 跟其他動作一致；大小 1.002×idle。舊版備份 `TempImage/bloodline_Succuborn/backup_attack_cast_20261210b/`。⚠ 換序列圖後要跑 Sync Map Assets（遊戲讀的是 `StreamingAssets/MapAssets` 的複本；這次 Sync 在換第三版之前跑、夢境裡還是舊圖，AI 直接把新圖複製過去解決）。attack 砍出手後的定格〔一階 5～25、二階 16～25、三階 11～25，備份 `TempImage/bloodline_Succuborn/backup_attack_original_20261210/`〕、`AttackReleaseFrame` **4／15／12**（三階 12＝kiss 第三版）；沒有畫進圖的特效；各動作大小與 dead 都跟 idle 一致（不必縮圖、`AttackScale` 不填）；`ShadowAnchorTable` 12 列重算，二階 idle／walk／attack 因尾巴手填（walk 的影子留在地面，腳懸空）。172 `DreamWeaponId`＝**88 慾望地獄(夢境)**（2026-12-10 專武：上下左右各丟 3 顆三色愛心炸彈到滑鼠周圍的矩形、落地彈兩下爆炸，炸到的中 debuff：粉紅緩速／深紅暈眩／紫中毒；正式道具 87、測試 910，見 §5d）；**神格特效＝`MistStyle` LustHeart**（身後半透明粉霧＋凝結大愛心＋上飄小愛心，2026-12-10，見 §5b〈`LustHeart`〉）；擊中特效、自帶效果未定。設計重點：這是**性轉血統**——一階是主角臉的少年、半紮長髮＋角芽＋臉頰雙愛心＋蕾絲皮項圈，服裝是「半裙過渡」（只蓋一側的半片裙疊在長褲上＝開始往女性轉變）；二階宮廷魅魔、三階黑曜聖像（銀髮蕾絲眼罩，約 7.5 頭身是作者核准的例外）。產圖過程見 [CHATGPT_IMAGE_WORKFLOW.md](CHATGPT_IMAGE_WORKFLOW.md) §7.11、待辦見 TODO〈慾望血統〉。
- **鬼母系列（2026-12-08 加）目前的狀態**：表A 第 16 列（Key `Yomiborn`、`DreamDramaId`=106）、表B 160～162（鬼乩身 OnibabaVessel〔2026-12-08 由「鬼婆憑依(50%)／OnibabaPossession50」更名〕／鬼婆 Onibaba／伊邪那美 Izanami；`BodyScale` 1／1.3／1.3（三階 2026-12-08 作者從 1.5 縮成跟鬼婆一樣）、`WalkSpeed` 留空、五屬性佔位；162 `DreamWeaponId`＝**86 死氣波(夢境)**，見 §5d；正式道具 85 死氣波）、三瓶藥劑 3160～3162、血統池 3160、夢境台詞 drama 106／TalkGroup 103／DramaTalk 298（`lang:1020`）。**立繪與成品瓶已裝**（`Talk/Yomiborn/*` 三階都窄版；成品瓶 `bloodline_Yomiborn.png`）；定稿角色圖與白貓隨從基準圖在 `ArtSource/Bloodlines/Yomiborn/`。**三階神格特效＝白貓寵物**（表B 162 `PetStyle`=IzanamiCat，見 §5b〈`PetStyle`：寵物〉）。**正式序列圖已接上**（2026-12-08；白貓 8 組動作在 `Companions/IzanamiCat/`）：attack 砍出手後的定格、`AttackReleaseFrame` 13／11／10、`AttackScale` 不填；一階 idle 以腳底縮 0.692（G23）；三階 attack 整組右移 11px（人物畫在畫布偏左，放開攻擊回 idle 會往前跳，PROBLEMS **G31**）；`ShadowAnchorTable` 12 列已依正式圖重算。⚠ 伊邪那美是**無腳角色**（裙襬落地）。立繪規則：一階主角半臉固定掙扎、情緒由鬼婆半臉表現；二階只用嘴形＋肢體；三階只用手勢。產圖過程見 [CHATGPT_IMAGE_WORKFLOW.md](CHATGPT_IMAGE_WORKFLOW.md) §7.10、待辦見 TODO〈鬼母血統〉。
- **獵魔人系列（2026-12-03 加；原名「弒魔 Slayerborn」，2026-12-07 作者改名為獵魔人血統、Key `Hunterborn`）目前的狀態**：表A 第 15 列（`DreamDramaId`=93）、表B 150～152（守夜人 Hunter／凡赫辛 VanHelsing／維達爾 Vidar；`BodyScale` 1／1.2／1.3（GPT 概述初值，待實機）、`WalkSpeed` 留空、五屬性佔位照 GPT 概述）、三瓶藥劑 3150～3152（冷鋼灰藍液；TipLore 是 AI 寫的「液體異象」：銀箭鏃指向異類／血絲被鎖鏈勒緊／冰湖倒映下顎被踩碎的巨狼）、血統池 3150、夢境台詞 drama 93／TalkGroup 90／DramaTalk 262（`lang:1019`，AI 擬句待作者定）。**立繪與成品瓶已裝**：`Talk/Hunterborn/{Hunter,VanHelsing,Vidar}/` 各 6 情緒（三階都窄版 1024×1536）、`bloodline_Hunterborn.png`。定稿角色圖在 `ArtSource/Bloodlines/Hunterborn/`（凡赫辛是作者自己的設計稿；維達爾劍尖插在兩腳之間，**影子錨點大概要手動指定**）。**序列圖＝作者 AutoSprite 正式圖（2026-12-04）**，AI 整理過：攻擊特效幀（獵魔人 #15–16 擦掉箭／換乾淨幀、凡赫辛 #15–16 換成前後幀、維達爾 #07–09 劍殘影整張移除，備份 `TempImage/bloodline_Hunterborn/seq/`）、凡赫辛 idle 縮 0.685、維達爾 dead 下移 9px 對齊腳底；**維達爾 `BodyScale` 1.56**（2026-12-07 晚作者要求撤回 ×1.2；先前 1.872＝補 idle 把扛肩的劍算進身高＝1.56，PROBLEMS G28；作者實機看後再放大 1.2 倍）；`ShadowAnchorTable` 12 列已依正式圖重算（維達爾 attack 手算 `manual`）。維達爾 `DreamWeaponId` **84 誅魔之刃（夢境版）**（2026-12-07，見 §5d；正式道具 83）；神格特效、擊中特效、自帶效果作者之後依外型再訂。**劇本互動（2026-12-04）**：血狂之爭裡系列 15 不跳選陣營、直接走隱藏線，台詞分一二階／維達爾兩組（[bloodfang/SCRIPT.md](bloodfang/SCRIPT.md) §3.4c）；邪佛發血狂之爭時先講一句（獵魔人／凡赫辛 drama 104、維達爾 105，[SELECT_SCRIPT.md](SELECT_SCRIPT.md) §2.5）。產圖過程見 [CHATGPT_IMAGE_WORKFLOW.md](CHATGPT_IMAGE_WORKFLOW.md) §7.9、交接 [HANDOFF_HUNTER_BLOODLINE.md](HANDOFF_HUNTER_BLOODLINE.md)。
- **古神系列（2026-11-25 加）目前的狀態**：⚠ **第三階 2026-11-25 改名：古神之嗣 Eldritch Scion → 克蘇魯 Cthulhu**（表B 142 `Key`／`DisplayName`／`SpriteFolder`、序列圖／立繪／StreamingAssets 資料夾 `Eldritchborn/Cthulhu`、ShadowAnchorTable 鍵、`ArtSource/.../Cthulhu.png` 一起改；序列圖檔名仍是 `EldritchScion-iso_…`，程式只看資料夾）。表A 第 14 列（`DreamDramaId`=92）、表B 140～142（狂眷／深淵狂徒／克蘇魯；`BodyScale` 1／**1.4**／**1.32**（2026-11-25 作者看正式序列圖後指定；克蘇魯先 1.2、同日再 ×1.1）；深淵狂徒出手幀 **17**（2026-12-07 出手幀制；原 `AttackFrameRange`=1-25 作廢——作者：攻擊要播完；#1-14 蓄力、#15-18 撲擊、#19-25 收招）、`WalkSpeed` 留空、五屬性佔位＝一、三階偏魔力、二階力量體力型）、三瓶藥劑 3140～3142（一階文案照 GPT 概述；二、三階的形貌短句是 AI 依改版後的設計重寫——「殼首四目，巨軀背生百觸」「活甲覆體，萬觸歸藏其身」，作者可再改）、血統池 3140（權重 10）、夢境台詞 drama 92／TalkGroup 89／DramaTalk 261（`lang:1018`「我是清醒的噩夢，無數人低語的傳頌者」（2026-11-25 作者改句））。**立繪與成品瓶已裝**：`Talk/Eldritchborn/{Fanatic,AbyssalRavager,EldritchScion}/` 各 6 情緒（深淵狂徒寬體型 1536×1024，巨軀；2026-11-25 作者回報「右下角缺一塊」後重排：最高點＝頭頂線、**最低點＝畫布底**、不切不淡，`fit_talk_portrait.py --wide --cx 630`，見 PROBLEMS G27）、成品瓶 `bloodline_Eldritchborn.png`（深墨綠液、縱瞳眼＋四觸手徽章、觸手纏繞瓶塞）。**正式序列圖已放（2026-11-25）**；`ShadowAnchorTable` 原本照抄暫代 12 列，換圖後幀數相同（25）的 5 列沒被重算——克蘇魯 walk／attack 沿用天使（有翅膀）的錨點 X −21.5／−31 ⇒ 作者回報「影子往後跑」——已刪掉 fanatic attack／dead、abyssalravager attack、cthulhu walk／attack，**要跑一次「計算影子錨點」補回**；AutoSprite 用的定稿角色圖在 `ArtSource/Bloodlines/Eldritchborn/`（深淵狂徒是作者選定的**正面**站姿，不是 3/4）。克蘇魯 `DreamWeaponId`＝**82 古神黑洞**（2026-11-25 專武，見 §5d）；神格特效＝`TentacleStyle`=EldritchVoid（虛空觸手，§5b，⏳ 未實測）。產圖過程見 [CHATGPT_IMAGE_WORKFLOW.md](CHATGPT_IMAGE_WORKFLOW.md) §7.8。
- **機甲系列（2026-11-24 加）目前的狀態**：表A 第 13 列（`DreamDramaId`=91）、表B 130～132（機甲化身／機偶暴君／墨子；`BodyScale` 1／**1.5**／**1.43**（2026-11-24 作者定 1／1.5／1.3，11-25 墨子再 ×1.1；墨子肩上的老鷹大小跟 `ScaledCharacterHeight` 走，自動跟著放大）、`WalkSpeed` 留空、五屬性佔位＝力量／體力為主、墨子加魔力，待實機）、三瓶藥劑 3130／3131／3132（TipStats／TipLore 照 GPT 概述；⚠ 第三階那句「墨銀凝成人貌」是改設計前寫的，墨子定稿是瓷白機械身軀，作者決定要不要改）、血統池 3130（權重 10）、夢境台詞 drama 91／TalkGroup 88／DramaTalk 260（`lang:1017`「在夢中，我是所有機關生命的始祖，金屬與齒輪組成了我的血肉（2026-11-25 作者改句）」）。**立繪與成品瓶已裝**（2026-11-24 作者確認）：`Talk/Machinaborn/{MachinaIncarnate,AutomatonTyrant,Mozi}/` 各 6 情緒（機甲化身、墨子 1024×1536；**機偶暴君是寬體型 1536×1024**，無臉、表情靠肢體；2026-11-24 整組縮 0.6、以面罩對齊重排——原圖巨軀畫滿畫布，血統轉換面板只看得到胸口一塊木頭，見 CHATGPT_IMAGE_WORKFLOW §7.7），成品瓶 `Resources/UI/Icons/Items/positions/bloodline/bloodline_Machinaborn.png`（琥珀銅液、齒輪包魯班鎖的徽章、青銅齒輪瓶塞、青玉頸飾）。原檔在 `TempImage/bloodline_Machinaborn/portrait/`、`icon/`。主角血統立繪 2026-11-13 起走半身排法，**PortraitTable 不用加列**。**序列圖已換成作者 AutoSprite 正式圖**（2026-11-24 同日）；`ShadowAnchorTable` 的 `characters/machinaborn/*` 12 列由 AI 用 `shadow_anchor.py`（ShadowAnchorMath 的 Python 移植）離線重算（墨子長袍沒把兩隻靴子黏在一起，自動算就夠）。墨子 `DreamWeaponId`＝**80 墨家機關塔**（2026-11-24 專武，見 §5d；「墨侍」隨從不做——老鷹已經是隨從）；神格特效＝`FamiliarStyle` MoziEagle 肩上的木頭機關鷹（2026-11-24，見 §5b〈`FamiliarStyle`：隨從〉，⏳ 未實測）。產圖過程見 [CHATGPT_IMAGE_WORKFLOW.md](CHATGPT_IMAGE_WORKFLOW.md) §7.7。
- **暴食系列（2026-11-12 加）目前的狀態**：（第二階「年」同日下午重做成石獅型半人獸首＋獠牙骨冠；傍晚正式序列圖已到、`BodyScale` 年 1.4／饕餮 1.5、饕餮 dead 縮 0.79 倍、負面表情立繪改用其他 AI 版——見 PROGRESS，以下為初版紀錄）表A 第 12 列（`DreamDramaId`=90）、表B 120～122（`BodyScale` 三階先填 1、`WalkSpeed` 留空、五屬性佔位＝力量／體力為主，待實機）、三瓶藥劑 3120／3121／3122、血統池 3120（權重 10）、成品瓶 `bloodline_Gluttonborn`（暗紅褐液、古銅饕餮獸面紋章、帶角獸首瓶塞）、三組立繪（**年是寬體型 1536×1024**，PortraitTable 比照天使 1.2／−180／OuterToScreen 1；餓鬼、饕餮 1.15／−139）、夢境台詞 drama 90（`lang:1016`）。⚠ **立繪只有 normal／happy 是真的，angry／cry／fear／hurt 四張暫時複製 normal**——ChatGPT 對「滿身長嘴的角色＋負面情緒」一律以暴力規範拒絕（見 [CHATGPT_IMAGE_WORKFLOW.md](CHATGPT_IMAGE_WORKFLOW.md) §7.6）。⚠ **序列圖是暫代**：`SequenceImage/Gluttonborn/{Preta,Nian,Taotie}` 複製自寄生體／望月者／尼德霍格（只複製 png）；作者用 AutoSprite 以 `TempImage/bloodline_Gluttonborn/out/{Preta,Nian,Taotie}_base_1024.png` 產正式圖後整個覆蓋，**先刪 `ShadowAnchorTable` 的 `characters/gluttonborn/*` 12 列再跑「計算影子錨點」**。饕餮 `DreamWeaponId`＝**79 饕餮印**（2026-11-12 專武，原暫借魔狼爪 71）；神格特效＝身邊兩隻若隱若現的水墨饕餮幽靈（`GhostStyle`=TaotieInk，2026-11-12 作者定，見 §5b〈`GhostStyle`：身邊幽靈〉；原本登記的「吞噬領域」作者沒印象，已撤掉），⏳ 未編譯未實測。
- **天使系列（2026-11-11 加）目前的狀態**：表A 第 11 列（`DreamDramaId`=88）、表B 110～112（`BodyScale` 2026-11-11 作者實機定：神諭者 1.2／戰天使 1.6／路西法 1.5（同日由 1.3／1.5／1.4 再調）；`WalkSpeed` 留空、五屬性佔位，待實機）、三瓶藥劑 3110／3111／3112、血統池 3110（權重 10）、成品瓶 `bloodline_Angelborn`（乳白微金液、雙翼光環紋章、銀白尖頂瓶塞＋金光環）、三組立繪（6 情緒；**戰天使、路西法都是寬體型 1536×1024**，作者 2026-11-11 指定，PortraitTable 比照九尾天狐 1.2／−180／OuterToScreen 1 起手；神諭者 1.15／−139）、夢境台詞 drama 88（`lang:1015`）。（2026-11-11 正式序列圖已到；神諭者 `dead` 原圖人物比 idle 大 19%——dead 不做體積正規化，所以 25 張以腳底為中心縮到 113/134≈0.84 倍，與 idle 等高；天使 `dead` 反而小三成，25 張放大 1.348 倍、畫布加大成 308×308，見 PROBLEMS **G23**。）⚠ 以下為暫代期的原紀錄：**序列圖是暫代**：`SequenceImage/Angelborn/{Oracle,Angel,Lucifer}` 複製自靈根築基期／血伯爵／該隱（只複製 png）；作者用 AutoSprite 以 `TempImage/bloodline_Angelborn/out/{Oracle,Angel,Lucifer}_base_1024.png` 產正式圖後整個覆蓋，**先刪 `ShadowAnchorTable` 的 `characters/angelborn/*` 12 列再跑「計算影子錨點」**。路西法 `DreamWeaponId`＝**78 路西法之怒**（2026-11-11，新模式 `Mode=Sweep` 巨神兵式掃射：紅色光束從頭頂劈到腳底再掃向滑鼠、沿線延遲爆炸，配方 93，見 [RECIPE_DESCRIBE.md](RECIPE_DESCRIBE.md)〈Sweep 掃射〉；⏳ 未編譯未實測；原本暫借雷雨天罰 66）。神格特效（六翼緩慢開合、黑白能量流）待設計。路西法的角色圖因六翼太寬，人物比規格小約 9%，`BodyScale` 實機時可補。產圖過程見 [CHATGPT_IMAGE_WORKFLOW.md](CHATGPT_IMAGE_WORKFLOW.md) §7.5。
- **青丘系列（2026-11-10 加）目前的狀態**：表A 第 10 列（`DreamDramaId`=84）、表B 100～102（五屬性佔位、`BodyScale` 靈狐 1.1／玄狐 1.4／九尾天狐 1.5（作者 2026-11-10 實機後定）、玄狐 `AttackAnimSpeed` 0.7、`WalkSpeed` 留空）、三瓶藥劑 3100／3101／3102、血統池 3100（權重 10）、成品瓶 `bloodline_Qingqiuborn`、三組立繪（6 情緒；**九尾天狐是寬體型 1536×1024**，PortraitTable 比照夏綠蒂 1.2／−180／OuterToScreen 1 起手，另兩階 1.15／−139）、夢境台詞 drama 84（`lang:1014`）。⚠ **序列圖是暫代**：`SequenceImage/Qingqiuborn/*` 複製自靈根三階（築基期／元嬰期／化神期，只複製 png）；作者用 AutoSprite 以 `TempImage/bloodline_Qingqiuborn/out/*_base_1024.png` 產正式圖後整個覆蓋，**先刪 `ShadowAnchorTable` 的 `characters/qingqiuborn/*` 12 列再跑「計算影子錨點」**。⚠ 九尾天狐 `DreamWeaponId` **暫借焚獄炎杖 69**（§5d 規定三階一定要填，否則夢裡空手卡在發射教學），專屬夢境武器（幻術／分身／狐火）待設計；神格特效未指派。產圖過程見 [CHATGPT_IMAGE_WORKFLOW.md](CHATGPT_IMAGE_WORKFLOW.md) §7。
- **萬魂系列（2026-11-09 加）目前的狀態**：兩張表、三瓶藥劑（3090／3091／3092）、血統池 3090（權重 10）、icon 成品瓶 `bloodline_Soulborn`、三組立繪（6 情緒）都齊，⚠ **序列圖是暫代**：`SequenceImage/Soulborn/{Warden,ZhongKui,Fengdu}` 目前是複製自龍奴／尼德霍格／該隱（只複製 png、沒帶 .meta），作者用 AutoSprite 產好正式圖後**整個資料夾覆蓋**即可。影子錨點表那 12 列也是從暫代來源複製的（Source=auto）——⚠ 錨點工具只用幀數判斷換圖，換正式圖後**先刪掉 `characters/soulborn/*` 那 12 列再跑「計算影子錨點」**，否則幀數相同時不會重算。`BodyScale` 以鬼差為 1：鍾馗 1.7、酆都 1.3（2026-11-09 作者看過正式序列圖後指定）、`WalkSpeed` 留空、五屬性是佔位值（鬼差弱、鍾馗力、酆都魔）。神格特效＝`MistStyle`=SoulSkull（身後黑霧＋凝結骷髏，§5b；用該隱對位，⏳ 未實測）、酆都夢境武器＝萬魂鬼手 77（§5d，⏳ 未實測）。
- 萬魂系列的三張 1024 角色圖、立繪、icon 都是 AI 操作 ChatGPT 產的（流程見 [CHATGPT_IMAGE_WORKFLOW.md](CHATGPT_IMAGE_WORKFLOW.md)），工作檔與舊版在 `TempImage/bloodline_Netherborn/`（gitignore）。
- **蟲族系列（2026-09-14 加）目前的狀態**：兩張表、三瓶藥劑（3080／3081／3082）、血統池 3080、icon 成品瓶 `bloodline_Swarmborn` 都齊，素材四個動作與六種情緒立繪也都在。`BodyScale` 1.1／1.55／1.32（二、三階 2026-12-30 換正式序列圖）、`WalkSpeed` 留空（＝不改速度）、五屬性是佔位值（寄生體偏敏捷、蟲皇全面高），**都還沒實機看過**；第三階蟲皇的神格特效已指派＝**第六層擊中特效**（`HitVfxId`=40 咬擊，2026-09-14 加，見 §5c），§5b 那五個常駐層仍全空。
- ~~⚠ 蟲皇的 `dead/` 只有一張圖~~ → **2026-09-14 已解決**：那張其實是 AutoSprite 合圖，被切割工具的舊防呆誤判而拒切（[PROBLEMS.md](PROBLEMS.md) **C14**），工具修好後切出 25 張。⚠ **要在 Unity 跑一次 `Project Tools → Sync Map Assets`**，catalog 目前還記著舊的「單張」。
- **狂族的 `BodyScale`（狼人 1.2／萊卡翁 1.5／芬里爾 1.4）是憑印象給的，實機看過再定**（2026-12-21 起狂族重製中：二階望月者改為萊卡翁，二、三階序列圖到了再定）
- **二十二瓶直達藥劑（各系列的 3SS1／3SS2）還沒放進任何池**，現在只有 `giveItem` 之類的鏈動作拿得到。要決定投放方式：
  放血統池會稀釋「選系列」的意義（池裡會變成 15 瓶、抽到第一階的機率剩三分之一）；比較合理的方向是
  **當關卡獎勵或 `unlockRoll` 解鎖**，或另開一個高價的池。作者決定
- **靈根三階的 `WalkSpeed` 刻意留空**（＝不套用、維持 Inspector 的 5），沒有跟著其他血統填 10——
  因為那些 10 本來就是待重填的佔位值（見上一條）。作者統一決定要填什麼時，靈根這三格也要一起填
- **土裔三階的 `BodyScale` 全是 1、五屬性也是佔位**，都還沒實機看過。設定上石像鬼 → 山嶽巨人 → 泰坦是越變越大，而正規化會把三組圖拉成同高，`BodyScale` 就是拿來把體型差別做出來的那一欄——實機看過再調（改 CSV 即時生效）
- ~~土裔三階的 attack 中了 G6 那個坑~~ → **2026-09-09 已修**（[PROBLEMS.md](PROBLEMS.md) **G9**）：加了「曲線沒有可辨識的峰就整段照播」的失效偵測，石像鬼 2→25 幀、泰坦 4→23 幀，順手也修好了狼人與覓血者（兩個都是 2→25），其餘九個血統一格不動。山嶽巨人維持 4 幀（它曲線有結構，那就是它的動作長度）
- ~~**狼人的攻擊動畫幾乎播不出來（只播 2 幀）**~~（2026-12-07 改出手幀制後已不適用：狼人出手幀 7、砍成 14 張，見 §2〈`AttackReleaseFrame`〉。以下是當時的紀錄）：起播／結束幀演算法（PROBLEMS G6）是拿「跟 idle 站姿的差異」當動作曲線，狼人的 idle 是直立、attack 整段都是前傾寬站姿 ⇒ 第 1 幀就到峰值 100%、結束幀＝第 2 幀。芬里爾也只播 3 幀（第 11~13）。這是演算法的前提（idle 與 attack 起手相似）被素材打破，不是素材壞掉；要嘛重做 attack 讓起手接近 idle，要嘛改成「相對 attack 自己第 1 幀」的曲線。記在 TODO
- **血族三階的 `BodyScale` 全是 1，還沒實機看過**——該隱那張 idle 可見高只有 138px（Base 193），正規化會把它放大約 1.4 倍，是最需要用眼睛校正的一個
- 變身表演**沒有音效**（專案還沒有音訊系統）——雷擊、煙爆、立繪剝落是這個遊戲裡最該有聲音的三個瞬間，音訊系統做好後第一個要補的就是這裡
- **`Talk/Base/normal.png` 是 1122×1402，與其他三張（1024×1536）比例不同**。立繪揭示面板已用「等比縮到框內、靠下對齊」吸收掉，但第一次喝藥（人類 → 殭屍）那一幕人類會比殭屍小一圈。重畫成 1024×1536 就完全對齊
- 立繪揭示只用 `normal` 表情。之後若想讓不同血統用不同表情（例如旱魃用 `happy`），把 `BloodlineIntroPanel.PortraitEmotion` 改成從表B 讀一個新欄位即可
- 抽選面板的字串仍是 `const string`，未走語言表（全 GachaPanel 的既有問題）
- **`BodyScale` 不影響碰撞框**（刻意；動 hitbox 會改手感）。體型差距若拉大到影響判讀要再處理
- **佛光的傷害半徑會跟著體型放大**：半徑 ×1.5 ＝ 面積 ×2.25，而每拍傷害不變 ⇒ 大體型血統的佛光 DPS 實質更高。這是「看到的就是打得到的」帶來的必然結果，做平衡時記得
- `BodyScale` 目前的數字（遊屍 1／毛殭 1.5／旱魃 1.2）是憑印象給的，要實機看過再定；改 CSV 即時生效

---

## 相關文件

- [GACHA_SYSTEM.md](GACHA_SYSTEM.md) — 血統藥劑怎麼被抽出來（祭壇抽選四層資料架構）
- [CHARACTER_SETUP.md](CHARACTER_SETUP.md) — 主角外型的路線 B（程式逐格動畫、血統換外型）
- [DRAMA.md](DRAMA.md) — 對話立繪 `Actor_<情緒>` 依血統自動切資料夾
- [SAVE_SYSTEM.md](SAVE_SYSTEM.md) — `progress.flags` 與 `ReincarnateInPlace`
- [CORE_LOOP_DESIGN.md](CORE_LOOP_DESIGN.md) — 輪迴主軸與 access/power 分軸
