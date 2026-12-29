# 燃燈劫 (Project Dipankara) — AI Agent 指南

本檔是這個 repo 的 **AI 工作契約**：只放「每次動工都要遵守的常駐規則」與指路。
細節一律住在 `readme/` 的主題文件裡，**這裡不貼內文、只指過去**——文件架構與維護規則見
[readme/DOCS_GUIDE.md](readme/DOCS_GUIDE.md)。動工前先把本檔看完。

---

## 專案是什麼

《**燃燈劫**》（英文 Burning Lamp: Rebirth of Ruin）：Unity 2D 俯視角動作恐怖遊戲（目標上架 Steam；
Built-in Render Pipeline、Unity 2022.3）。核心迴圈與底層架構已完成，玩法高度 **CSV 資料驅動**。

倉庫內有三塊：

| 目錄 | 角色 |
|---|---|
| `DipanProj_Main/` | 主遊戲 Unity 專案 |
| `DipanProj_MapEditor/` | 地圖編輯器 Unity 專案（產 `.dipanmap`，素材經 Sync Map Assets 同步） |
| `BallisticsSystem/` | 彈道模組 `Sorrows.Ballistics`（與主遊戲解耦） |

模組邊界、Layer／Tag／碰撞矩陣、美術資源架構：[readme/ARCHITECTURE.md](readme/ARCHITECTURE.md)。

---

## 常駐鐵則

- **CSV 資料驅動優先**：大多數玩法擴充是「在 CSV 加一列＋既有系統參數」就能做到；動程式前先確認不能用資料解決。CSV 表統一放 `Assets/Data/`＋provider 載入。
- **玩家可見字串一律走 `Language.GetText(id)`**（`LanguageTable.csv`），不准硬寫；「畫成圖的字」放 `Resources/UI/Texts/<語言>/`（同名不同資料夾）。詳見 [readme/LOCALIZATION.md](readme/LOCALIZATION.md)。
- **左鍵＝搬移／裝備／綁定，永遠不消耗；右鍵＝使用**——右鍵是全遊戲唯一會消耗道具的滑鼠操作。「使用道具」唯一入口是 `Inventory/ItemUse.cs`（見 PROBLEMS **D17**）。
- **git 由作者自己掌控**：AI 不主動 commit／開分支／merge／push，除非作者該次明確要求（講一次做一次）。唯讀查詢一律加 `--no-optional-locks`（如 `git --no-optional-locks status --short`）——Cowork 橋接器刪不掉 `index.lock`，留下會擋住作者（見 PROBLEMS **I** 段）。
- **固定 sortingOrder 的排序層配置表寫在 `Assets/Scripts/Map/MapDepthSort.cs` 檔頭**；地圖編輯器 `ObjectView.cs` 有鏡像——**改一邊要兩邊一起改**。
- **溝通、註解、文件一律繁體中文**；跟作者提 Unity Inspector 上的欄位時要給**英文標籤**（Inspector 標籤是自動生成的英文，給中文他找不到）。
- **主角台詞不分性別**（2026-11-10 作者定）：主角可能是男是女（第十個系列「青丘」第三階是第一個女性血統，之後還會有），對主角說的話、主角自己的話都**不准用指定性別的稱呼**（他／她、小夥子、姑娘、兄弟、公子…）。寫法見 [readme/DRAMA.md](readme/DRAMA.md)〈主角台詞不分性別〉。
- 做完事情**一定要記錄**（見下方「記錄工作流」）——這個專案的文件是接手的命脈。

---

## 動工前必讀路由表（血淚換來的，跳過會重踩）

| 要動的東西 | 先讀 |
|---|---|
| 任何 UI 半透明／alpha 值 | PROBLEMS **E11**（Linear 色彩空間：疊色比直覺重/淡一倍，附診斷公式） |
| 疊任何發光圖層／光暈／改佛光 | PROBLEMS **E12/E13** ＋ [readme/FALLEN_BUDDHA_LIGHT.md](readme/FALLEN_BUDDHA_LIGHT.md)（兩個發光層疊同位置是零和；`_Intensity` ≠ 實際亮度） |
| 掛在**怪物**身上／腳下的特效（定位） | PROBLEMS **G13**——**route B 怪物的 pivot 是畫布中心、不是腳底**（與玩家相反）；用 `MonsterController.FeetWorldPos` / `BodyCenterWorldPos` / `VisibleBodyHeight`，別用 `transform.position`（會差半個身高） |
| 掛在玩家身上的特效（定位／縮放） | PROBLEMS **E14**——用 `PlayerController.FeetWorldPos` / `BodyCenterWorldPos` / `VisibleBodyHeight`，別用 `transform.position` 當身體中心、別用 `SpriteRenderer.bounds` 當可見身體 |
| 跨數秒的演出／輸入鎖 | PROBLEMS **D13/D14**（輸入鎖要用具名 `SetExternalHold(owner,…)`；吃 `Time.deltaTime` 的演出會被任何 `PausesGame` 面板凍住） |
| 地上物擋路／可走層／「看起來能走卻走不過去」 | PROBLEMS **B9** ＋ [readme/MAP_LOADER_SETUP.md](readme/MAP_LOADER_SETUP.md)——**擋路碰撞與可走層是兩份獨立的真相**，塗可走層對地上物零作用 |
| 角色影子對不準／加新角色或換序列圖後影子歪 | [readme/SHADOW.md](readme/SHADOW.md)〈定位：影子錨點表〉——演算法已定版，**單一角色不對一律改表**（〈手動調整影子〉手冊）、不再動演算法；**別再往「程式自動偵測腳」投工**（PROBLEMS **E28**） |
| 畫面軟／角色像貼紙／產或換整張背景圖／**開新地圖決定格數** | PROBLEMS **E29** ＋ [readme/PERF_QUALITY_AUDIT.md](readme/PERF_QUALITY_AUDIT.md) §4.1（背景每格 ≥128px；過渡期 `CharacterMipBias` 換完背景要關）＋ **§4.2（格數比必須＝背景長寬比，否則整張背景被拉扁；`n = floor(W ÷ (128×a))`、格數 =`(a×n)×(b×n)`）**；角色暗部融不進場景 → [readme/ATMOSPHERE.md](readme/ATMOSPHERE.md)〈角色環境融合〉（自動量畫面、只有一顆 `TargetDarkRatio`，別回頭做每氛圍一組參數） |
| 怪「圖還沒碰到就撞到我」／走路時**瞬移**／頭上對話框離圖很遠／換了一批某動作的圖之後變怪 | PROBLEMS **F28**——**先比對「同一隻怪各動作的畫布尺寸是否一致」**（`ls` ＋ 一行 PIL）。不一致會讓那個動作整組上下位移（實測 1.38 世界單位），**症狀全部長得像碰撞問題、成因卻在顯示**；同型的怪只有一隻壞，一律先比素材再改程式 |
| 做任何**範圍技**（爆炸／踐踏／震波）、或動到怪的 `Scale` 之後招式打不到人 | PROBLEMS **F29**——**半徑不能是裸的世界單位常數**，一律走 `MonsterController.ScaledRadius()`（CSV 的半徑欄＝「體型 1 時」的值）；並確認「觸發」與「殺傷」用的是**會同步變動的尺**，否則一定存在某個體型讓它們錯開、而且沒有任何錯誤訊息 |
| 「玩家碰到了沒」的位置判定 | PROBLEMS **B13**——判定對齊碰撞（`transform.position`），特效對齊視覺（腳底）；診斷用碰撞疊層（遊戲中 **P → C**） |
| 填／改 RecipeTable、加武器模式或欄位、動能力珠 | **做武器優先用 [readme/WEAPON_WORKBENCH.md](readme/WEAPON_WORKBENCH.md)（Unity 內的武器工坊，Play 中立刻射出去看）**；欄位意義見 [readme/RECIPE_DESCRIBE.md](readme/RECIPE_DESCRIBE.md)（一列一種 `Mode`、模式 × 欄位矩陣）＋ `Assets/Scripts/Weapon/WeaponModeSpec.cs`（單一真相：加欄／加模式只改它，視窗自動跟上）；珠子有效性見 [readme/GEM_SOCKET.md](readme/GEM_SOCKET.md) |
| 做「裝備著就自動運作」的被動武器（應龍水珠那類）、讓裝備或血統**附帶**武器、加被動型模式 | [readme/PASSIVE_WEAPON.md](readme/PASSIVE_WEAPON.md)——被動武器本身住 WeaponTable／RecipeTable；**掛載＝GemTable 的一種效果**（`PassiveWeaponID` 欄，2026-12-03「加裝技能」）：裝備用 `ItemTable.InnateFx` 自帶、血統用 `BloodlineTable.Effects` 自帶、或做成珠子，**同種效果全身等級相加、只出一把，等級＝每次射幾道**；舊的 `PassiveWeaponIds` 欄不要再填；主動模式（雷射、近戰…）刻意**不能**掛 |
| **雙武器**：武器切換（Q 鍵／背包頁籤）、第二把武器、「誰的珠子算數」 | [readme/INVENTORY.md](readme/INVENTORY.md)〈雙武器〉——**武器欄永遠是手上那把，另一把在資料層待命、切換＝互換**（所以讀武器欄的程式都不用改）；待命那把**不在 `EquippedItems()` 裡**＝珠子不算全身；列舉「玩家擁有的全部東西」時記得另外加 `GetStandbyWeaponStack()`。**珠子跟著部位走**（2026-12-03 改制：武器只鑲攻擊類、珠寶只鑲珠寶類〔目前還沒有任何一顆〕，所以裝備與珠寶不對武器起作用）：[readme/EQUIPMENT.md](readme/EQUIPMENT.md) §2.4 |
| 武器／裝備／背包／掉落／存檔 | [readme/GEM_SOCKET.md](readme/GEM_SOCKET.md)（表格只是模板、物品實例、能力容器）＋ [readme/GEM_CATALOG.md](readme/GEM_CATALOG.md)（每顆珠子的功用與範例，改珠子數值或加珠子要同步更新它）＋ [readme/INVENTORY.md](readme/INVENTORY.md) |
| 做「依血統／背包道具決定**出不出現**或**講哪一句**」 | [readme/TRIGGER_CHAIN.md](readme/TRIGGER_CHAIN.md) **§2.6 通用條件** ——觸發點／NPC／地上物／怪物出生點**共用同一套條件與同一個 UI**（求值器 `Scripts/Map/AppearCondition.cs`）；**「血族」是系列不是血統**（血族＝SeriesId 2，三階都算）；多條一律 AND、**沒有 OR** |
| 怪「**舉著攻擊動作還一邊移動**」、要做「出手就要把動作做完」的近戰 | [readme/BOSS_MODULE.md](readme/BOSS_MODULE.md) **§10**——`ChaseBrain` 的移動與 `HandleVisuals` 的攻擊動畫互不相干，這是天生行為；要改用 `MeleeChase`，並記得 `BrainControlsAttackPose` 不設就等於白做 |
| 加「會跳躍／落地砸地」的怪、做落地裂地那類**地面程序化 shader**、動騰空角色的影子或排序 | [readme/BOSS_MODULE.md](readme/BOSS_MODULE.md) **§9**——跳躍動畫要先**量幀**（一個 `jump/` 資料夾未必只有一次跳躍）、幀號當事件不要寫秒數、傷害走短命 trigger＋既有接觸傷害（**實際殺傷＝半徑＋目標碰撞框半徑**）、騰空一律透過 `IAirborneVisual` 把高度扣回地面 |
| 加「走到玩家身邊**自爆**」的怪、或任何「一定要發生、不能中途取消」的自毀機制 | [readme/BOSS_MODULE.md](readme/BOSS_MODULE.md) **§11**——進了引信就一定爆（同射手型鐵則）、被打死不爆是天生行為不用寫特例；**自毀一律用 `MonsterController.Kill()`，不要用 `TakeDamage(超大數字)`**（會被無敵幀擋掉 ⇒ 爆了卻沒死、站在原地不動） |
| 做「**某段時間打不到**」的怪（化霧、虛體、遁地…）、或任何**身體會散開**的動作序列圖 | [readme/BOSS_MODULE.md](readme/BOSS_MODULE.md) **§13**——無敵一律走 `MonsterController.SetUntargetable`（換到 Mist 層讓所有武器穿過＋TakeDamage 防線），別只擋 TakeDamage（子彈會撞上被吃掉）；變身演出優先用 shader 霧蓋住／吹散（不用序列圖）；真要用「身體會散開」的序列圖，先讀 PROBLEMS **G17**（逐幀腳底對齊會把整團往上推） |
| 做「**會閃避玩家攻擊**」的怪、或任何**跳起來／身體散開**的動作序列圖（跳劈、化風…） | [readme/BOSS_MODULE.md](readme/BOSS_MODULE.md) **§16**——子彈有飛行過程用預判（`BulletInstance.Active`），雷射／近戰／AOE 只能在第一下打到時攔截（`MonsterController.DamageInterceptor`）；預判窗從**無敵真正開始那一幀**算。序列圖載入傳 `alignByFirstFrame`（只量第一幀），否則跳不起來（PROBLEMS **G17**） |
| 加**飛行怪**（蝙蝠、鴉…）、或任何「一直在空中」的角色 | [readme/BOSS_MODULE.md](readme/BOSS_MODULE.md) **§12**——飛行＝**地面點＋高度**（`IAirborneVisual`，transform 被抬高、影子與排序扣回地面）；**不能用 `MonsterActuator`／A***（它拿被抬高的 transform 查格子）；擋路只看牆（`MapNavGrid.IsFlyableWorld`）；姿勢要 `BrainPoseActive` 接管，否則懸停會被切成 idle（＝半空中坐著）；接觸傷害要關 |
| 加「會射東西的遠程怪」時**放彈時機不對** | [readme/BOSS_MODULE.md](readme/BOSS_MODULE.md) **§8.2b** ＋ CSV `ReleaseFrame` 欄——放彈幀是**那套 attack 序列圖的性質**，逐怪量、填進 CSV（留空＝14），不要去改 `ArcherBrain` 的共用常數 |
| 放/改 NPC、NPC 對話/開介面、未來護送 | [readme/NPC_SYSTEM.md](readme/NPC_SYSTEM.md)（NpcTable 分表、圖沿用 Monsters/SequenceImage 角色圖庫；編輯器與主遊戲的 NpcInstance 是鏡像） |
| **做劇本**（把口述流程做成關卡：觸發鏈、旗標、演出、出生點、傳送門、分流）| [readme/SCRIPTING_GUIDE.md](readme/SCRIPTING_GUIDE.md)——AI 直接編 `.dipanmap`，改完**一定跑 `tools/scripting/validate_map.py <模組>`**；劇本地圖的傳送門一律「初始停用、劇情開門」 |
| 陣營/多方互打劇本、動「誰能傷誰」 | [readme/FACTION.md](readme/FACTION.md)（規則單一真相＝`FactionRelations.cs`：敵對/傷害乘數/切層都只改它；擺劇本照 §3 一條龍） |
| 血統／角色外型／立繪／體型 | [readme/BLOODLINE.md](readme/BLOODLINE.md)（表A 唯一真相；`BodyScale` 純視覺；五屬性只存不套用）——**只要改了任何血統的 `BodyScale`（作者要求調體型時）、新增血統、重製血統（換角色圖／序列圖）或換 idle 圖，同一次改動裡一定要重跑 `python3 tools/art/art_remake/tools/bloodline_lineup.py` 更新 `ArtSource/BloodlineLineup/` 的角色高度對照表；完成任何一種血統（新增或重製）交付前都要確認這張表已是新圖**，不用等作者提醒（BLOODLINE〈角色高度對照表〉；2026-12-21 血族重製換了血獸／該隱序列圖卻漏跑、作者提醒） |
| 發光／亮度／光圈／環境亮度 | [readme/ATMOSPHERE.md](readme/ATMOSPHERE.md)＋[readme/SCENE_EFFECT.md](readme/SCENE_EFFECT.md)（同框 12 盞上限寫死在兩處） |
| **裝備體系**：武器數值、能力珠效果、品質稀有度、內建特殊效果、給道具時寫死或動態骰、**任何傷害／血量／魔力數字** | [readme/EQUIPMENT.md](readme/EQUIPMENT.md)（單一真相）——**配方的行為欄填等級**（`PierceLv` 等，換算看 GemTable）；全身同種效果**等級相加**；屬性 → 欄位對應只認 `EquipAttributes.cs`；**2026-11-17 起數值尺度 ×10**，新增任何傷害／血量欄或常數照新尺度填，**CSV「留空時的預設值」也要照新尺度**（最容易漏） |
| 兌換所／**物品稀有度（白藍黃紫）**／新增貨幣 | [readme/EXCHANGE.md](readme/EXCHANGE.md)——稀有度的顏色與名稱只認 `RarityInfo`（`Scripts/Exchange/ExchangeData.cs`），別再各自定義一套 |
| **buff／debuff／DoT／控制**（燃燒、中毒、減速、易傷、增傷、暈眩…）、任何「持續一段時間掛在角色身上」的效果、**加頭目** | [readme/STATUS_EFFECT.md](readme/STATUS_EFFECT.md)——施加一律走 `StatusSystem.Apply`（不要自己寫計時器扣血）；狀態 DoT 帶 `IsStatusTick`，**不觸發無敵／閃白／擊退**；**頭目一律在 MonsterData 填 `Controllable`=0**（免疫行動控制含減速），但它不是「打不到」，索敵別拿它過濾（PROBLEMS **F48**）；效果分攻擊／防禦／輔助三類（武器／胸甲手套／鞋子，珠寶全可） |
| **功德值／劇本證明（B/A/S）**、發證明、劇本的新／迴響／畢業、輪迴帶物、成就 | [readme/CORE_LOOP_DESIGN.md](readme/CORE_LOOP_DESIGN.md) **§8**（規則）＋[readme/SAVE_SYSTEM.md](readme/SAVE_SYSTEM.md) **§15**（紀錄層：一律走 `Dipan.Progress.ScriptRecords`，**成就只讀紀錄、遊戲機制不讀成就**）——證明「領過沒」跟「手上幾張」是兩回事，別混 |
| 新增**單鍵熱鍵**、或做有**輸入框**的 UI | PROBLEMS **K4**——熱鍵判斷要加 `!UIManager.TextInputFocused`，否則玩家在輸入框打字會順便觸發熱鍵 |
| **做／改 shader 特效**（火焰、地上燃燒、地刺、雷射／連鎖的光束外觀、靈獸電龍…）、或要讓特效能在地圖編輯器預覽 | [readme/DIPAN_VFX.md](readme/DIPAN_VFX.md)——特效程式與 shader 一律放共用套件 `DipanVfx/`（主遊戲＋地圖編輯器共用，**不得引用主遊戲類別**），表放主遊戲 `Assets/Data/`，並接進預覽器「自製特效」分頁（§5 固定流程）；**會發光的素材請 GPT 用純黑底** |
| 產任何圖片素材 | [readme/AI_IMAGE_GEN_GUIDE.md](readme/AI_IMAGE_GEN_GUIDE.md) |
| **處理美術圖**（去背、立繪／角色圖對齊、表情差分、模擬轉換面板與對話框、量序列圖大小、修 dead、算影子、UI 圖示換風格） | **先查 [tools/art/README.md](tools/art/README.md)「要做什麼→用哪支」，用現成工具，不要重寫**；**主角血統立繪（新血統或換圖）完成前必跑 `check_bloodline_portraits.py` 並打開總表看**（對話框＋轉換面板兩種排法，見 readme/BLOODLINE.md〈主角立繪驗證〉）；工作夾開在 `TempImage/<任務>/`（不進 git）；美術原始檔（角色基礎圖等）放 `ArtSource/`（進 git、Unity 不讀） |
| 素材風格／場景調色／畫面觀感（「組起來不漂亮」） | [readme/ART_DIRECTION.md](readme/ART_DIRECTION.md)（畫面經營六紀律＋繪圖 AI 檢核表；產圖操作仍看 AI_IMAGE_GEN_GUIDE） |
| 加／改「直接進關卡」測試選單、想換某關卡從哪張圖開始 | [readme/TITLE_AND_SAVE_UI.md](readme/TITLE_AND_SAVE_UI.md)〈測試快捷〉——**關卡入口一律用 module 型 `Set("<module>")`，進哪張由 MapsTable `IsLevelStart` 決定（改 CSV 即可、不用動程式）**；`map:<id>` 只給非模組首圖。踩過見 PROBLEMS **B15** |
| **燃燈記憶**（血統／劇本圖鑑，熱鍵 J）：調某血統頁的擺法、換背景、寫說明文字 | [readme/BURNING_LAMP_MEMORY.md](readme/BURNING_LAMP_MEMORY.md)——**版型讀表、不改程式**（`MemoryLayoutTable.csv`，1920×1080 左上原點；立繪 X／Y／H＝看得見的身體中心／腳底／身高）；**改專屬系列要開新版型、別動 `Default`**；改完跑 `python3 tools/memory/preview_layout.py <系列Id>` 出圖給作者看；面板擺法改了預覽工具要同步改；**做新的血統頁先讀〈7. 接手指南〉**（故事性版面、三階可重繪、踩過的坑、做完出中英文宣傳圖 `--promo`／`--promo --lang en`、名牌擺放要點〈7.6〉；換／加背景要跑 `make_bg_fill.py` 產生外圈模糊版） |
| **Q 版四格漫畫**（做新的一篇、改台詞或排版、出英文版） | [ArtSource/Comics/COMIC_GUIDE.md](ArtSource/Comics/COMIC_GUIDE.md)——先讀第 0、1 節；劇本談完、作者說「開始」才出圖；成品／合成程式／字型／工作檔都在 `ArtSource/Comics/`（舊位置 `TempImage/comic_work/` 已停用） |
| 第一次接觸專案／遇到怪問題 | [readme/PROBLEMS.md](readme/PROBLEMS.md)（檔頭有分類索引；踩過的坑幾乎都在裡面） |

---

## 文件地圖與記錄工作流

- **文件總覽（主題文件地圖）**：[readme/README.md](readme/README.md)。依任務挑相關的讀，不必全讀。
- **做完事情記錄三件套**（格式與封存規則見 [readme/DOCS_GUIDE.md](readme/DOCS_GUIDE.md)）：
  - 完成了什麼 → `readme/PROGRESS.md`（**倒序、最新加最上面**；重點記「為什麼難、試過什麼不行、通則」）。
  - 踩到新坑 → `readme/PROBLEMS.md`（症狀→原因→解法；編號接該分類最大號、**永不重編**）。
  - 半成品／暫缺 → `readme/TODO.md`（**新節加檔尾**）。
  - 改動讓某主題文件過期 → **同一次改動裡把它改對**，不要留給下一個人。
- `readme/archive/` 是封存區：**非當前真相、不作開發依據**，只用來查歷史脈絡。

---

## ChatGPT / Codex 專用規則

- 本節規則只適用於 ChatGPT / Codex，不適用於其他 AI agent；其他 agent 依使用者另外給予的規則行事。
- 使用者在對話中交代給 ChatGPT / Codex 的後續規則，除非使用者明確表示為全專案或全 agent 共用，否則一律只約束 ChatGPT / Codex。
- ChatGPT / Codex 後續進行任何需要修改專案的任務前，統一使用 `feat/gpt` 分支。
- ChatGPT / Codex 開始工作前先確認本地是否已有 `feat/gpt`；若存在，先刪除再重新建立，不沿用上一次任務的分支內容。
- 新的 `feat/gpt` 必須以最新的 `develop` 為起點：先更新 `develop`，再從更新後的 `develop` 建立 `feat/gpt`。
- 刪除／重建分支與更新 `develop` 前，先確認工作樹狀態，避免覆蓋或遺失尚未提交的使用者修改。
- 純閱讀、說明、分析或不修改專案的任務，不必切換或重建分支。
