# 待補清單 (TODO)

> 返回 [文件總覽](README.md)
>
> 「目前先做到能動、但還缺一塊」或「暫時做不到、之後再補」的項目集中記在這裡。
> 每補完一項就打勾或移除；新的暫缺項隨手往這裡加。各系統的完整規劃放對應主題文件，這裡只放「缺口」。
>
> **本檔慣例**（維護規則詳見 [DOCS_GUIDE.md](DOCS_GUIDE.md)）：
> - 依「功能模組＋建立日期」分節；**新節一律加在檔案尾端（檔尾＝最新）**。
> - 單項完成打勾 `[x]` 留在節內當脈絡；**整節全部完成時，整節原文照錄搬到
>   [archive/TODO-done.md](archive/TODO-done.md)**（沒有這個檔就建一個），別讓已完成的節堆在正檔。

---

## 設定面板 (SettingsPanel) — 2026-06-24 建立

設定面板已可用（背景 + 兩條音量 slider 可拖曳 + 右上關閉鈕 + 底部離開遊戲鈕 + 離開確認彈窗）。
程式檔：`Assets/Scripts/UI/Panels/SettingsPanel.cs`、`ConfirmPopup.cs`、`Assets/Scripts/UI/SettingsLauncher.cs`。
**測試開啟方式：按 `O` 開/關設定面板**（Esc 或右上角 X 也能關）。

尚缺 / 待補：

- [ ] **音量沒接上實際音訊**：音樂 / 音效 slider 目前只做到「可拖曳」，值先存記憶體（`SettingsPanel` 的靜態欄位 `_musicVol` / `_sfxVol`）。**專案還沒有音訊系統**——之後要先建 AudioManager / AudioMixer，再把這兩個值接到實際音量（音樂群組、音效群組）。
- [ ] **音量沒持久化**：目前關遊戲就回到預設。之後接 [SAVE_SYSTEM.md](SAVE_SYSTEM.md) 的 `settings.json`（全域設定、不綁角色），開場讀入、改動寫回。
- [x] ~~離開確認彈窗 placeholder~~ → **已換成正式美術**（2026-06-24）：`ConfirmPopup` 用 `PopupPanelBG.png` 背板 + LongBtn 當 OK/No 底 + 勾(`PopupPanelOkIcon`)/叉(`PopupPanelNoIcon`) icon。離開鈕也補上門 icon（`SettingPanelExitIcon`）。座標為量測值，實機若偏移微調 `ConfirmPopup.cs` / `SettingsPanel.cs` 上方常數。
- [ ] **開啟入口**：目前按 **ESC** 開設定（沒有其他視窗時；由 UIManager 的「ESC 根面板」機制處理，設定開著時 ESC / 右上 X 關閉），另保留 `O` 備用鍵。之後若要做「暫停選單 / 主選單」按鈕，直接呼叫 `UIManager.Instance.Open<SettingsPanel>()` 即可，`SettingsLauncher` 可再精簡。
- [ ] **座標為量測值**：slider 把手、關閉鈕、離開鈕的位置是照背景圖量的常數（`SettingsPanel.cs` 上方）。實機若有偏移，微調那幾個常數即可（同 InventoryPanel / StoragePanel 的做法）。

---

## 頭像對話 (TalkPanel) — 2026-06-24

劇情「Type 2＝頭像對話」資料層 + 觸發 + 對話介面已可用（DramaTable `Type`/`TalkGroup`、`DramaTalkTable.csv`、`DramaTalkData`/`Database`/`Provider`/`Controller`、`TalkPanel`，見 [DRAMA.md](DRAMA.md)）。

- [x] ~~對話介面 UI~~ → **已做**（2026-06-24）：`TalkPanel`（對話框 `DramaPanelBG` + 姓名牌匾 `DramaPanelNameBG` 依 Side 擺左/右 + 姓名 + 文字 + 點擊/空白鍵換頁，播完關閉）。`DramaTalkController.Play` 改為開啟它。
- [x] ~~頭像載入~~ → **已接**（2026-06-24）：頭像走地圖素材管線（放 `GameAssets/Modules/<module>/Talk/`、`AvatarPath`=catalog id、跑 Sync Map Assets）。`DramaTalkDatabase.ResolveAvatars` 載成 Sprite，TalkPanel 以站姿擺在說話人側。`Talk` 已加進三處同步白名單（見 [PROBLEMS.md](PROBLEMS.md) C3）。
- [ ] **座標 / 立繪大小微調**：TalkPanel 的對話框、文字、姓名牌匾、立繪高度/擺位都是量測值（`TalkPanel.cs` 上方常數）。實機看立繪大小或位置不合再調（`AvatarHeight`、`AvatarSideMargin` 等）。可能也想做「立繪面向內側翻轉」「換情緒立繪（如 `redBridalGown_angry`）由哪欄指定」。

---

## 畫面 / 效能設定（玩家面向）— 來自 [DISPLAY_SETTINGS.md](DISPLAY_SETTINGS.md)

上架前要補的玩家畫面設定（VSync / 幀率上限 / 視窗模式 / 解析度），完整規劃見 [DISPLAY_SETTINGS.md](DISPLAY_SETTINGS.md) 第三、四節。可與上面的設定面板合併成同一個「設定」介面。

- [ ] `GraphicsSettings` 啟動套用器（依設定套 VSync / 幀率上限 / 視窗模式 / 解析度）。
- [ ] 把畫面設定欄位接進 `settings.json`（同音量，一起持久化）。
- [ ] 畫面設定 UI（VSync 開關、幀率上限、視窗模式、解析度），可直接加進設定面板。
- [ ] 出廠預設拍板（建議 VSync 開；若改 VSync 關必附幀率上限，避免 2D 畫面空轉）。

---

## 畫質：UI 去壓縮 + 場景濾波 — 2026-07-01（已定案，已合回 `develop`）

大螢幕「UI 糊、場景粗糙」的處理，詳見 [PROBLEMS.md](PROBLEMS.md) G2 / G3。

- [x] `Resources/UI` 全部 39 張貼圖 Compression 改 None（去糊）。
- [x] `Assets/Editor/UITextureImportSettings.cs`：新 UI 圖自動套不壓縮預設。
- [x] `MapSpriteLoader.SceneFilterMode` 場景濾波可切換，PerfHud（P）加「場景濾波(F)」按鈕/F 鍵即時切。
- [x] 場景濾波定案：~~2026-07-01 曾採 `FilterMode.Point`~~ → **2026-07-05 效能稽核後改為 `Bilinear` + mipmap 為預設**（實測現碼 `MapSpriteLoader.SceneFilterMode = FilterMode.Bilinear`；理由與量測見 [PERF_QUALITY_AUDIT.md](PERF_QUALITY_AUDIT.md)，遊戲中按 P→F 可切回 Point 對比）。
- [ ] （選配，之後有需要再做）想更清晰時照 [AI_IMAGE_GEN_GUIDE.md](AI_IMAGE_GEN_GUIDE.md) 把場景源圖重產得更細緻（顆粒更小）。
- [ ] 回家實體螢幕最終確認 UI 清爽度（遠端桌面看不準，會重壓縮串流）。

---

## 標題／存讀檔／進度流程 — 2026-07-03 建立（見 [TITLE_AND_SAVE_UI.md](TITLE_AND_SAVE_UI.md)、[SAVE_SYSTEM.md](SAVE_SYSTEM.md) §14）

存讀檔進度層（周目＝generation、完成關卡＝clearedModules、金錢、出生點旗標）＋標題／三欄存讀檔 UI＋`GameFlowManager` 總流程（新建/繼續/覆蓋/刪除、進廣場自動存、in-place 輪迴 API）**程式已完成、佔位視覺**，以下為缺口與待接線。

**Unity 端待接（見 [TITLE_AND_SAVE_UI.md](TITLE_AND_SAVE_UI.md) §4）**
- [ ] `Main_Square`（Map 12）在地圖編輯器放兩個具名落點：`caveExit`（下方洞穴出口）、`center`（廣場中央），不填 targetMapId。沒放會退回地圖中心，不會壞。
- [ ] 要新建就播開場鏈 → 把 `Intro.unity` 加進 Build Settings（`MainScene` 保持 scene 0）。沒加則新建直接進廣場。
- [ ] 每個關卡放一個「達成目標」trigger（擊殺 boss／完成囑託／收集道具…），觸發時呼叫 `SaveManager.Instance.MarkModuleCleared("該關 module 名")` 讓完成關卡數 +1（重複進入同關不重算）。

**輪迴 / 邪佛戰（資料層已就緒，玩法流程待做）**
- [ ] 玩家輸給邪佛後「挑選要帶哪幾件」的選物 UI（可帶數＝`min(周目,7)`，`ReincarnateInPlace(carryIds)` 已備）。
- [ ] 觸發輪迴的接線（邪佛戰結果 → 選物 → `ReincarnateInPlace` → 回廣場）。
- [ ] 邪佛戰（第 8 關）＋最終關卡（第 9 關）的流程與關卡本身。
- [ ] 進度「階段」判定（可進關卡／完成 7 關後邪佛要求對決／破最終關後終局刷寶），由 `ClearedModuleCount` + `LevelsToUnlockBoss` + boss/final 旗標推導。
- [ ] **待確認**：輪迴時倉庫（storages）是否也要一起重置？目前 `ReincarnateInPlace` **只清背包、倉庫不動**。

**UI 收尾**
- [ ] 正式建名輸入框（目前新建用預設名「存檔N」；`UIBuilder.InputField` 已可用）。
- [ ] 「遊戲中回標題」鈕放進 `SettingsPanel`（依討論，之後再放）。
- [ ] `TitlePanel` / `SaveSlotPanel` 佔位視覺換正式素材（標題圖、卡片框、按鈕；主標《燃燈劫》、副標 Burning Lamp: Rebirth of Ruin）。

---

*建立於 2026-06-24：設定面板（音量 slider 先可拖曳、未接音訊；離開確認彈窗為暫時 placeholder；開啟用測試鍵 O）。*
*2026-07-03 追加：標題／存讀檔／進度流程的缺口與 Unity 待接線。*

---

## 紅嫁衣「沒殺家人→榕樹妖」劇情分支 — 2026-07-05 規劃

觸發鏈系統已完備（[TRIGGER_CHAIN.md](TRIGGER_CHAIN.md)），邪佛大廳鏈已實裝；紅嫁衣分支尚未實作。

- [ ] **怪物死亡寫旗標掛勾**（唯一要寫程式的部分）：MonsterData.csv 加 `DeathFlag` 欄＋`MonsterController.Die()` 呼叫 `TriggerChain.SetFlag`，家人五怪（8~12）填 `killedFamily`。
- [ ] DramaTable/DramaTalkTable 新增紅嫁衣對話（Group 3、DramaTable ID 4）。
- [ ] 編輯器在紅嫁衣最終房放 `紅嫁衣對話`(drama, requireFlag=`!killedFamily`, next=`送去榕樹妖`) + `送去榕樹妖`(teleportTo, targetMapId=10)。
- [ ] 「殺了家人」的另一條分支內容未定義（作者決定）。

**完整接手步驟見 [TRIGGER_CHAIN.md](TRIGGER_CHAIN.md) §7**（含檔案位置、行號、測試清單）。

---

## 主角攻擊動畫「沒顯示」— 待除錯（2026-07-09）

攻擊動畫已接線（`attack/` 資料夾 + 按住開火播 cast，見 [CHARACTER_SETUP.md](CHARACTER_SETUP.md)、PROGRESS 同日），但實機**攻擊時沒看到攻擊動作**。程式端已就緒，最可能是素材同步/載入沒到位。回家接手時**依序**檢查：

- [ ] **先跑 `Project Tools → Sync Map Assets`（第一嫌疑）**：25 張 cast 幀目前只在 `GameAssets/Main/Characters/SequenceImage/Base/attack/`，遊戲是從 `StreamingAssets/MapAssets/Main/Characters/SequenceImage/Base/attack/` + catalog 載入的，**StreamingAssets 端還沒有 attack**（已確認）。沒同步 → `PlayerSpriteLibrary.GetFrames(血統,"attack")` 回 null → `Has(Attack)=false` → `HandleVisuals` 自動退回 Walk/Idle（所以攻擊時只會走路/發呆，看起來「沒有攻擊動作」）。
- [ ] 同步後確認 `StreamingAssets/MapAssets/Main/Characters/SequenceImage/Base/attack/` 有 25 張圖，且 catalog（`StreamingAssets/MapAssets/…catalog…json`）有 `Base/attack` 這筆（frameCount=25）。
- [ ] 進 Play 看 Console 有無 `[PlayerAnimator] 血統「Base」找不到…` 警告；若仍抓不到 attack，多半是 catalog 沒收到該葉資料夾（檢查 Sync 工具的角色素材白名單有沒有含 `Characters/SequenceImage` 的子資料夾遞迴）。
- [ ] 關了 Domain Reload 時，若同步後第一次沒更新，重進 Play（`PlayModeStaticReset` 會重置 `PlayerSpriteLibrary` 單例重載）。

**確認能顯示後可再調（都在程式常數，非 bug）：**
- [ ] 攻擊播放速度：目前沿用 `PlayerAnimFPS`（與 idle/walk 共用）。要獨立速度 → 給 `PlayerAnimator` 加 per-state 的 attack fps。
- [ ] 觸發方式：目前是「**按住開火鍵**」就播（吃輸入，沒魔力/冷卻中也會擺姿勢）。若要改「**真的射出去那一下**才播」，改成在實際發射點（Shoot/UpdateLaser/UpdateAura）觸發 + 一次性播完。
- [ ] 殘留時間 `AttackAnimLinger`（PlayerController 常數，現 0.12s）。
- [x] ~~大小一致性：attack 幀顯示縮放沿用 idle 可見高度換算；cast 幀主體高度與 idle 差太多會忽大忽小。~~ → **已改成「體積尺度」對齊**（2026-08-27，掃全幀取中位數的 √(高×√面積)，見 [PROBLEMS.md](PROBLEMS.md) **G7**）。⏳ 尚未做：各動作腳底對齊（縮放不同時腳底會偏一點）、怪物端 `MonsterAnimator` 仍是第一幀高度法。

---

## 選擇劇本面板：系統自動發牌 3新+1舊 — 2026-07-15 規劃（見 [SELECT_SCRIPT.md](SELECT_SCRIPT.md)）

初始版（單卡紅嫁衣、`selectScript` 鏈動作、素材依 module 自動載）**程式已完成**。從第 2 輪起「邪佛隨機發 3 新 + 1 舊、roll 一次就固定並存檔、內容由系統算不讓編輯器配置」尚未做——**卡在兩個前置**（要先有其他關卡＋在存檔加「完整通關」判定）。完整設計、roll 規則、實作步驟見 [SELECT_SCRIPT.md](SELECT_SCRIPT.md) §4。

**前置缺口（沒有就做不了）**
- [ ] **完整通關判定（最關鍵）**：`ProgressDTO` 目前只有 `clearedModules` 布林，**沒有「100% 完整通關 vs 通關沒挖乾淨」**——3新+1舊 的第 4 格（業障回響舊關）靠它。待拍板：布林 vs 完成度百分比。
- [ ] **可派發關卡目錄（level pool）**：roll 新關需要「所有可派發關卡」清單（module＋劇本道具 id）。目前只有紅嫁衣，要等多做幾關。
- [ ] **roll 結果存檔**：`ProgressDTO` 加 `currentOffer`（本次發牌清單＋哪張 special）＋「本次已領取」旗標；roll 一次寫存檔、重開同一次不變。schema 版本 +1。

**實作（前置到位後）**
- [ ] 發牌服務 `SelectScriptOffer`（`GetOrRollOffer`/`ConsumeOffer`/`ClearOfferAfterClear`；初始情境回紅嫁衣）。
- [ ] `selectScript` 改**無參數**（拿掉 `scriptIds`/`specialIds`，編輯器 `TriggerType.cs` 同步拿掉）；動作改呼叫發牌服務。
- [ ] 過關流程（`GameFlowManager`/`clearLevel`）接 `ClearOfferAfterClear`；領取回呼接 `ConsumeOffer`。
- [ ] 「完整通關」寫入點（挖乾淨判定，來源＝該關隱藏 boss/分支/綁定獎勵旗標）。

**待拍板決策**：完成度布林 vs 百分比；roll 時機（過關回廣場當下 vs 首次開介面當下）；業障回響權重/保底 v1 要不要做；level pool 來源（劇本道具自動推 vs 另開小表）。

---

## 文件缺口：作弊面板（測試工具）— 2026-07-27 記

`CheatPanel` + `CheatLauncher`（2026-07-23，commit `11a9ed7`）已可用但**沒有專屬文件**。按 **L** 開/關，左側分頁＋右側內容區；開啟時暫停＋擋輸入。程式註解內已寫「如何新增一個作弊分頁」。目前兩個分頁：

- **給道具**：填 ID＋數量 → 直接進真背包（不走臨時包）；一鍵快捷有「獲得 10,000 元」與「**取得所有武器（每種一把）**」（2026-08-07 加）。
- **鑲嵌**：改裝備中武器的孔數、每種能力珠各給一顆 Lv3、給測試防具 501/502。
- **GM 測試武器**（2026-10-27 加，不是分頁、是武器區間）：ID **900～999** 保留給 GM 武器（`GmWeapons.cs`）——打怪物每下扣**目標最大血量 10%**（最少 1；10 下打死，起初是當前血量、作者要求改）、抽選池永遠排除。目前一把：**900 GM測試飛劍**（單發追蹤），「給道具」輸入 900 或「取得所有武器」拿。
- **玩家**（2026-10-27 加）：**無敵**開關＝具名不死保護 `CombatStats.SetDeathGuard("CheatPanel", …)`——**照常被打、閃白、擊退、跳數字、扣血，只是最多扣到 1、不會死**（作者要分得出「怪沒打到」與「打到了」）；進 Play 時清掉、不存檔。

> 「取得所有武器」是從**物品表**列舉 `EquipSlot = Weapon` 的物品，不是從武器表。目前 `WeaponTable.csv` 有 **20** 把武器，其中 **id 14「紅嫁衣召喚家人」是 Boss 專用、沒有對應的玩家物品**，所以按下去會拿到 **19** 把。之後若要讓某把怪物武器也能被玩家拿到，就在 `ItemTable.csv` 補一列（`EquipSlot=Weapon`＋對應的 `WeaponID`）即可，作弊鈕會自動涵蓋、不用改程式。

- [ ] 要不要開一份 `CHEAT_PANEL.md`？（目前判斷：**功能單一＋程式註解已足**，等分頁多起來再開）
- [ ] **測試/除錯按鍵沒有集中清單**，散在各文件與程式裡。目前已知：**L** 作弊面板、**F8** 臨時包除錯疊層、**P** PerfHud（**F** 場景濾波切換、**V** VSync、**T** 目標 FPS、**C** 碰撞範圍疊層）、**O** 設定面板（備用鍵，正式入口是 ESC）、**空白/左鍵** 穿隧道前進、**Esc** 略過劇情演出。建議在 README 或本檔開一小節統一列管。
- [ ] 上架前確認作弊面板要不要以編譯符號（如 `DEVELOPMENT_BUILD`）隔離，避免正式版被玩家按到 L。

---

## 文件缺口：劇情演出編輯器 — 2026-07-27 已補

- [x] ~~`Cutscene` 系統（2026-07-20）完全沒有文件~~ → 已補 [CUTSCENE_DIRECTOR.md](CUTSCENE_DIRECTOR.md)。
- [ ] 一張圖只能有一段演出、沒有條件分支、不能用 trigger 手動啟動——這三項是目前的設計上限，之後若開場以外的關卡要用劇情演出，可能得補「trigger 啟動指定演出」的入口。
- [ ] 編輯器端 `CutsceneData.cs` 的型別註解漏列 `fade` 與 `background`（實作有、註解沒跟上），順手時補一下。

---

## CsvUtil：已備好但尚未啟用 — 2026-07-27

`Assets/Scripts/Data/CsvUtil.cs`（2026-11-18 搬到 `DipanVfx/Runtime/Data/CsvUtil.cs`）已建立（`SplitLine()` 支援雙引號包逗號、`Field/FieldInt/FieldFloat/FieldBool` 防呆取值），但**目前零呼叫**——既有 13 處 CSV 解析刻意一行未改，避免大規模重構的風險。

- [ ] **什麼時候該遷移**：遇到「某張表的某一欄需要能打半形逗號」時，把那**一張表**換成 `CsvUtil.SplitLine()` 即可，不必全面換。目前已知受限的是 `MonsterData` 的「句子1~4」（怪物台詞，見 [MONSTER_SPEECH.md](MONSTER_SPEECH.md)）與 `DramaTalkTable` 的 `Text`。
- [ ] **遷移時要注意**：換過去之後，該 CSV 若原本有**裸露的雙引號**會被當成引號語法解析，要一併檢查既有資料。
- [ ] 已支援引號的兩處（`ItemDatabase`、`Language`）各有一份自己的實作，之後順手時可改成呼叫 `CsvUtil`（純整理，不急）。

---

## 跳過劇情：`VideoPlayerOverlay` 還沒鎖 — 2026-07-27

2026-07-27 已把「ESC 跳過劇情」限制成開發階段專用（`DevSkip.Allowed`，套在 `CutsceneDirector` / `TalkPanel` / `DramaPanel`），開場漫畫與墜落動畫本來就有各自的 `AllowSkip`。**唯一還沒區分開發／正式的跳過入口是過場影片**。

- [ ] **`VideoPlayerOverlay.AllowSkip` 是 Inspector 上的 public bool**（預設 true），打包後玩家可按 ESC 或左鍵跳過過場影片。要不要一併鎖成 `DevSkip.Allowed` 由作者決定——影片跳過的性質和劇情不太一樣（重複看同一段影片很煩，多數遊戲允許跳）。要鎖的話改一行即可。
- [ ] 若之後新增任何「可跳過」的表演，記得套 `DevSkip.Allowed`（見 `Assets/Scripts/DevSkip.cs`）。

---

## 死碼：開場漫畫流程的殘骸 — 2026-07-27 記

開場改走劇情編輯器、`Page_01~03` 也刪掉之後，`GameFlowManager` 裡還留著舊「新建遊戲播漫畫」路線的殘骸。

- [ ] **`GameFlowManager.NewGameIntroRoutine()`（約第 115 行）沒有任何呼叫端**。`StartNewGame` 現在走的是 `NewGameToForestRoutine()`（直接進山道劇情 13）。留著會讓後人以為還有「新建遊戲播漫畫」這條路。確認無誤後可刪。
- [ ] 順帶確認 `Intro` 場景裡 `IntroComicController` 的 `Pages` 清單——前三頁（`Page_01~03`）指向的圖已刪除，雖然 `FallTailOnly` 會把它們濾掉、實際不會載入，但清單留著已失效的項目容易誤導。要清的話在 Intro 場景的 Inspector 刪掉那三筆即可。

---

## 祭壇抽選系統：缺口清單 — 2026-07-28（見 [GACHA_SYSTEM.md](GACHA_SYSTEM.md)）

整套流程已可玩，以下是「先做到能動、內容或素材還沒到位」的部分。

**資料 / 內容**

- [ ] **裝備池是空的**（`BaseArmorRoll.csv` 沒有任何一列）——因為專案目前**根本還沒有任何防具道具**。等有防具了再填。目前走到裝備祭壇按抽選會出「這個祭壇還沒有可抽的東西」。
- [ ] **道具池要不要留**：`GachaPoolTable.csv` 有 `item` 這一列，但地圖上還沒放道具祭壇。要嘛去廣場擺一座，要嘛把那一列刪掉（刪掉不影響其他池）。
- [ ] **血統的 `SpriteFolder` 全部填 `Base`**：`BloodlineTable.csv` 三個血統（人類/野魂/幽靈）都指向唯一存在的那組角色序列圖，所以**現在喝血統藥劑外型不會真的變**（屬性有變）。等各血統的 idle/walk/dead 序列圖產出來，把 `SpriteFolder` 改成各自的資料夾即可，程式不用動。
- [ ] **血統的 `SkillId` 全部留空**：作者說過血統「甚至可能新增技能」。欄位已備好，但目前沒有技能系統可接。
- [ ] **血統藥劑 301/302 用的是暫代 icon**，要正式的藥瓶圖。

**素材**

- [ ] **牌子只有 `rockSlate_weapon.png` 與 `rockSlate_armor.png` 兩張**——血統祭壇、（如果要做的話）道具祭壇還沒有對應的石牌美術，現在只能先借用或不放。`GachaPoolTable.csv` 的 `SlateSprite` 欄已預留。
- [ ] **抽選面板素材的透明留白偏多**（AI 整張畫布輸出，見 [PROBLEMS.md](PROBLEMS.md) E9）。目前用程式端的 `ArtSpec` 量測表補償、不影響顯示，但每張圖都比實際內容大不少，會多吃一點記憶體與載入。之後有空可以把素材裁到內容框再同步更新 `ArtSpec`（**改一邊沒改另一邊會跑位**，所以要一起改；載入時的尺寸不符警告會提醒）。

**程式 / 行為**

- [ ] **`openPanel` 的 `next` 目前不會接**：面板關閉時沒有回頭通知 `TriggerChain`（不像 drama 有 `NotifyDramaClosed`）。所以「抽完 → 接一段對話」這種編排現在做不到。要做的話比照 drama 加一個關閉通知即可。
- [ ] **抽選面板的字串還沒進語言表**：「抽選」「單抽」「十連」「金錢不足」等都是程式裡的中文字面值，還沒走 `Language.GetText(id)`（見 [LOCALIZATION.md](LOCALIZATION.md)）。做多語系時要一起收。
- [ ] **十連結算面板一次最多好看地放 10 筆**（`n<=5` 一列、否則兩列）。如果之後有「二十連」之類的，版面要重排。
- [ ] **抽選沒有保底 / 沒有稀有度**：目前純權重隨機（`Weight` 欄），連抽十次全是同一把也可能發生。要保底或稀有度分層的話再加欄位。

**作者手動要補的（編輯器裡填）**

- [ ] 三座祭壇的 **`panelId` 要重點一次**——編輯器的循環按鈕舊 bug（見 [PROBLEMS.md](PROBLEMS.md) C9）讓它們實際存的是空字串。同時 `最低完成關卡數` 也要重填 `1`（欄位從 `requireClears` 改名成 `requireClearsMin`，舊的鍵已經是死資料）。
- [ ] `邪佛對話` 設 **`最高完成關卡數=0` ＋ `條件不成立時=跳過這顆繼續`**；`初入場景對話` 設 **`最高完成關卡數=0`**。
- [ ] 確認 `給紅嫁衣劇本` 這顆 trigger 還需不需要（第 2 周目起的門要改走「放劇本進傳送門」那條路，見 [TRIGGER_CHAIN.md](TRIGGER_CHAIN.md) §4 的連帶待辦）。

---

## 鍛造介面 (ForgingPanel) — 2026-07-29 建立

版面與拖放已完成（按 **Y** 開啟，強制連背包並排；從背包把武器／裝備拖到鐵砧中央那一格）。
完整說明見 [FORGING.md](FORGING.md)。程式檔：`Assets/Scripts/UI/Panels/ForgingPanel.cs`、
`Assets/Scripts/UI/ForgeSlotWidget.cs`、`Assets/Scripts/Inventory/ForgeSlotGrid.cs`／`ForgeSocketGrid.cs`／`ForgeSockets.cs`。

尚缺 / 待補：

- [ ] **兩顆按鈕沒有功能**：「移除鑲嵌」「拆除裝備」按下去只跳「這個功能還沒做好」toast，事件刻意還沒接。
- [ ] **裝備沒有「孔位數」屬性** → 六個鑲嵌孔永遠全鎖。解鎖鏈路已經做好，接法：`ItemTable.csv` 加一欄 `SocketCount`(0~6)
      → `ItemData` 加欄位、`ItemDatabase` 解析 → 把 `ForgeSockets.Of()` 改成讀它。**面板端一行都不用改。**
      （想先看解鎖的樣子：設 `Dipan.Inventory.ForgeSockets.DebugCount = 4;`）
- [ ] **沒有「寶石」這種道具** → 孔就算開了也放不進東西。做出寶石後把 `ForgingPanel.IsGem(ItemData)` 從 `false` 改成
      `d.Category == "Gem"` 之類即可。
- [x] ~~`ForgingPanel_Btn.png` 沒去背~~ → **已補上透明版**（2026-07-29），`ArtSpec` 已改讀 alpha 邊界框 `(7,66,2388,559)`。
- [ ] **按鈕底板的 `maxTextureSize` 可以調小**：這張原圖 2416px 寬、畫面上只顯示約 240px，匯入時已被 Max Size 壓到 2048 仍是 8~10 倍過取樣。
      依 [PERF_QUALITY_AUDIT.md](PERF_QUALITY_AUDIT.md) 的規範（大按鈕 256~512）改成 512 即可，程式端不用動（見 [PROBLEMS.md](PROBLEMS.md) D12）。
- [ ] **鍛造結果不進存檔**：鐵砧與孔位都是純記憶體，關面板一律退回背包。等鑲嵌真的會改變裝備屬性時，才需要決定
      「鑲好的寶石存在哪」（大概是 `ItemStack` 上加附加資料，屆時 `InventoryDTO` 要一起改）。
- [ ] **開啟方式是熱鍵 Y**，之後要改成鐵匠 NPC 的互動點：走 `openPanel` 觸發填 `panelId=forge`
      （`InteractionManager.BuildKindRegistry()` 已是可註冊的表，參考 [GACHA_SYSTEM.md](GACHA_SYSTEM.md) 的祭壇作法）。
      接上之後 `StorageBagCoordinator.forgeKey` 可以拿掉。
- [ ] **座標為量測值**：七個方框、兩顆按鈕、關閉鈕、標題的位置都是照示意圖量的常數（`ForgingPanel.cs` 上方）。
      實機若有偏移，微調那幾個常數即可（同 InventoryPanel / StoragePanel 的做法）。

---

## 選擇存檔畫面（SaveSlotPanel，2026-08-01 換上正式素材後）

見 [TITLE_AND_SAVE_UI.md](TITLE_AND_SAVE_UI.md) §4.5。版面與資料都通了，剩下的是內容與微調：

- [ ] **卡片上沒有角色名**：`CharacterProfile.name` 有資料，但示意圖沒有這個欄位所以沒放。等正式建名輸入框做出來
      （目前新建一律用預設名「存檔N」）再一起決定要不要顯示、放哪。
- [ ] **「覆蓋（新建）」已移除**：現在要重開一欄必須先「刪除角色」再「新建遊戲」。如果實際玩起來覺得多一步很煩，
      再決定是要把覆蓋加回來，還是在刪除的 ConfirmPopup 上多一顆「直接重開」。
- [ ] **「完成 N 關」「上次遊玩時間」不再顯示**：資料都還在 roster（`clearedModuleCount` / `lastPlayedUtc`），
      純粹是照示意圖精簡掉。之後若想要，卡片右半邊「一周目」下方還有空間。
- [ ] **角色朝向**：素材是 `idle_right`，目前直接用（`ActorFlipX = false`）。實機看起來若該面向另一邊，
      把 `ActorFlipX` 改 `true` 即可（偏移量會跟著鏡射，不用改別的常數）。
- [ ] **素材的 `maxTextureSize`**：`SelectSavePanel_Bg` 是 1672px 寬的滿版底圖沒問題，但
      `SelectSavePanel_Btn`（914×273，畫面上只顯示約 200~300px 寬）與 `SelectSavePanel_Frame`（692×886 → 顯示約 426 寬）
      都有過取樣空間，依 [PERF_QUALITY_AUDIT.md](PERF_QUALITY_AUDIT.md) 的規範可調小，程式端不用動。
- [ ] **座標為量測值**：卡片位置與卡內所有元件的偏移都是照示意圖量出來的常數（`SaveSlotPanel.cs` 上方）。
      卡內元件一律寫成「相對卡片中心的偏移」，三張卡片共用同一組數字，實機有偏移微調那一組即可。
- [ ] **非 16:9 螢幕**：底圖是 16:9，程式用 cover（取 `max(寬比, 高比)`）放大並在後面鋪一層深色底。
      超寬螢幕上左右會被裁掉一些背景（卡片本身留有足夠邊界不會被切），實機確認一下就好。

---

## 能力珠鑲嵌（2026-08-03 主功能完成後）

見 [GEM_SOCKET.md](GEM_SOCKET.md)。整條鏈路（產生 → 掉落 → 鑲嵌 → 生效 → 存檔）已通，以下是刻意留到之後的：

- [ ] **數值上限尚未討論**（最重要）：能力刻意沒有上限，目前只擋住「會把遊戲弄壞」的下限
      （發射間隔 0.02 秒、飛行速度 0.05、DOT 節拍 0.02、單次子彈數 64，寫在 `PlayerAbilities` 的安全夾值區）。
      作者要求等系統完成後**一起確認平衡用的上限並記錄下來**，兩邊都要保持警覺：某些設定過火會讓遊戲直接死掉。
- [ ] **「強化裝備」按鈕**（鍛造介面左）：裝備本身也能強化三次，功能未接（按了跳提示）。
- [ ] **「拆除裝備」按鈕**（鍛造介面中）：功能未接。**語意也還沒定義**——疑似是「把裝備分解、產出能力珠」
      （作者提到珠子的等級「在怪物掉落，或是拆解武器時給予」）。要決定：產出的珠子種類是隨機還是跟裝備有關？
      裝備上原本鑲著的珠子一起還回來還是毀掉？會不會失敗？
- [ ] **「鑲嵌珠強化石」道具**：背包裡對強化石按右鍵 → 對珠子按左鍵 → 該珠升一級。
      **只能對背包裡未滿 Lv3 的珠子用，不能對已經鑲在裝備上的珠子用。**
- [ ] **武器/裝備的「內建能力等級」欄位**：目前武器的基礎值直接來自配方表（過渡期，作者之後會重整武器表與配方表、
      做一批正式的基礎武器）。`PlayerAbilities.Rebuild()` 裡已經留好掛點（`AddBuiltIn` 那一行註解），屆時解析出來丟進 `Add()` 即可。
- [ ] **角色屬性區（`GemTarget.Player`）只累加、還沒有人套用效果**：最大生命／減傷／移速那類珠子已經可以填進 GemTable，
      容器也會正確累加，但還沒接到角色數值上。等屬性系統做出來再接。
- [x] ~~珠子的 icon 是借用的~~ 2026-08-04 正式素材全數到齊：珠身三級 `gemBase_red_lv1~3` + 8 種能力符號
      `gemIcon_bounce/pierce/speed/damage/homing/split/scale/rapid`，都是 500×500。
      疊圖規格（符號 55%、三級各自上移 8/24/14）已驗證八種都不爆框，見 [GEM_SOCKET.md](GEM_SOCKET.md) §6.5。
- [ ] **第二批能力珠（GemID 9~27、ItemTable 409~427）的 icon 是暫借的**（2026-08-26）：`GemTable.Icon` 先填舊的八個 key，作者說之後外型會重製。重製時只要畫 `gemIcon_<key>.png` 丟進 `gemIcons/`、把 `Icon` 欄改成新 key，零程式改動。
- [ ] **測試防具 501/502 的 icon 仍是借用的**（護身符借 `weapon_bronzeMirror`、戒指借 `weapon_talisman`）。
- [ ] **屬性珠的藍色珠身還沒畫**：`Target=Player` 的珠子會去找 `gemBase_blue_lv1~3`，目前不存在
      （只會印 Warning、不會壞）。等真的做屬性珠時再補。
- [ ] **抽選面板顯示珠子時等級固定 Lv1**：面板只拿得到 itemId，實際等級是 `RunProgress.GiveItem` 發獎當下才骰的。
      要顯示正確等級得讓 `GachaService` 改成回傳完整實例。開寶石池之前不影響。
- [ ] **抽選還沒有「寶石池」**：加法見 [GACHA_SYSTEM.md](GACHA_SYSTEM.md) §8，零程式碼
      （`GachaPoolTable.csv` 加一列 + 新建 `BaseGemRoll.csv` + 拖進 `GachaTableProvider` 陣列 + 地圖擺 `openPanel`）。
      ⚠ 最容易漏的是「拖進 provider 陣列」那一步，漏了不會報錯、只會顯示「還沒有可抽的東西」。
- [ ] **孔數機率目前是暫定的平均分配**（0~6 各 14%）。作者說第一周目不該給高孔數，
      `RandomRules.SocketCountWeightsByCycle`（依周目的權重對照表）已經預留，填進去即可，不用改程式。

---

## 怪物出生點「重複產生」— 2026-08-06 建立（見 [TRIGGER_CHAIN.md](TRIGGER_CHAIN.md) §3.5）

重複產生（每隔 N 秒生一波）＋ 怪物 id 陣列已可用。尚缺 / 待確認：

- [x] ~~沒有「停止條件」~~ / ~~不吃通用欄位~~ → **2026-08-06 改用觸發鏈的通用條件欄位解決**：`monsterSpawn` 現在走 `TriggerChain.IsActive`，條件旗標／初始停用＋解鎖旗標／周目上下限／道具／完成關卡數對出生點全部有效。條件旗標是持續判定 → 配「開關(按F)」就是「按 F 開始／再按一次暫停」；填 `!旗標名` 就是「這個旗標一成立就停止湧怪」。見 [TRIGGER_CHAIN.md](TRIGGER_CHAIN.md) §3.5～3.6。
      > 中途曾為此另開一個專屬的 `startFlag`「啟動旗標」欄，**已移除**——通用條件旗標和專屬啟動旗標長得幾乎一樣、擺在同一個面板上，作者第一次用就填到通用欄位去（靜默無效、一進圖就生怪）。教訓：**同一件事不要給兩個入口**。
- [ ] **經濟平衡未定**：重複產生的怪照常掉寶（銅錢＋35% 藥），理論上可以掛機刷錢。等真的擺出第一個「湧怪房」後再回頭看要不要限總量、或改成前 N 隻才掉。
- [ ] **未實機驗證**：程式與編輯器 schema 都改好了，但這台環境跑不了 Unity——第一次用要確認：編輯器面板出現「重複間隔秒／同時存在上限」兩欄、填 3 秒進遊戲會每 3 秒補怪、留空的舊出生點行為完全沒變。

---

## 背包介面重製 — 2026-08-07 建立（見 [INVENTORY.md](INVENTORY.md)）

新美術＋裝備/消耗品雙頁籤＋分頁已完成，同日實機跑過並依回饋微調三輪（版面尺寸 → icon 正規化 → 格子提示）。尚缺 / 待確認：

- [x] ~~未實機驗證~~ 2026-08-07 實機跑過，並依回饋改了三輪：
      ① 裝備欄 icon 放大、頁碼只顯示當前頁、金錢改置左、並排位置改用「看得見的美術」重算；
      ② 物品 icon 依不透明內容自動正規化（`IconFit`）、數量字級依格子大小算＋加陰影；
      ③ hover 高亮改成只描邊不填滿（`SlotOutline`）、「可放這格」改成會呼吸的亮外框。
- [ ] **鍛造格的高亮還是舊的整片上色**（`ForgeSlotWidget` 自己有一份 `_dropHi`，沒接 `SlotOutline`）。背包/倉庫已改，鍛造沒動——實際看過覺得突兀再統一。
- [ ] **`UIManager.backdropColor` 值得回頭看**：寫 0.60，在 Linear 空間下等效只有 0.34，所以開視窗時背景其實沒那麼暗（見 [PROBLEMS.md](PROBLEMS.md) E11 與 2026-08-07 掃出來的半透明數值清單）。同組還有文字陰影 0.85 → 等效 0.58。**不要照清單全改**，看到哪裡不對再查。
- [ ] **消耗品包可能比裝備包先滿**：藥水 + 材料 + 劇本 + 血統藥劑 + 能力珠都擠在消耗品包，而珠子是一顆一格不可疊。真的不夠就把 `InventorySystem.ItemBagCount` 調大（介面會自動多一頁），不用改程式。
- [ ] **背包滿了的溢出處理仍未做**：`RunProgress.SettleIntoBag` 放不下時只印 Warning 就捨棄（既有問題，分包後變成「某一包滿了」）。
- [ ] **頁籤上沒有文字**（只有圖示），照示意圖做。之後若要加「裝備 / 消耗品」字樣，記得走 `Language.GetText` 不要硬寫。
- [ ] **舊存檔第一次載入會重排一次**背包順序（依分類分配到兩包，東西與鑲嵌都不掉）。Console 會印重排幾件，看到不用緊張。
- [ ] **`SaveSlotPanel` 的武器圖還是直接讀 `data.Icon`**（沒走 `ItemIcons`），所以不吃 icon 正規化。那個畫面有自己一套量好的 ArtSpec，動之前要先確認不會歪。
- [ ] **堆疊分割、右鍵快速搬運、稀有度底色、排序規則細化** 仍未做（沿用舊的待辦）。

---

## 血統系統 — 2026-08-18 建立（見 [BLOODLINE.md](BLOODLINE.md)）

系列＝三階段（遊屍→毛殭→旱魃）、兩張表、逐階進階藥劑、外型與立繪切換全部完成。以下是缺口。

**要在 Unity 手動做的（沒做的話功能等於沒上）：**

- [ ] **把 `Assets/Data/BloodlineSeriesTable.csv` 拖進 GameManagers 上 `GachaTableProvider` 的「血統系列表」欄。** 漏拖不會報錯，只會在 Console 印一則指引警告，然後所有進階藥劑都喝不了（找不到系列）。
- [x] ~~跑 `Project Tools → Sync Map Assets`~~ → **已跑**（2026-08-18 確認 catalog 已含 Jiangshi/Maojiang/Hanba 的 SequenceImage 四種動作與 Talk 八種情緒）。⚠ 日後再動這些資料夾要記得重跑，否則換血統後角色會只剩影子。
- [x] ~~進階藥劑的 icon~~ → **已到位**：`bloodline_lvup_middle`（310）、`bloodline_lvup_high`（311），CSV 已指過去。

**功能缺口：**

- [x] ~~變身演出（閃電＋煙霧）~~ → **已做**（2026-08-18，見 [BLOODLINE.md](BLOODLINE.md) §5）：倒下 → 天雷 → 煙霧＋電弧 →（煙裡換裝）→ 爬起，約 6 秒。
- [x] ~~變身時遊戲不暫停、怪物照打~~ → **已改成全程暫停**（2026-08-19，見 [PROBLEMS.md](PROBLEMS.md) **D15**）。演出鏈上所有計時器改吃 unscaled（三個 `Unscaled` 旗標＋協程的 `Wait`）。
- [x] ~~喝完藥沒有「你變成了什麼」的揭示~~ → **已做 `BloodlineIntroPanel`**（2026-08-19，見 [BLOODLINE.md](BLOODLINE.md) §5）：舊立繪斑駁剝落 → 新立繪浮現 ＋ 姓名牌飄入。
- [ ] **進 Unity 後第一次跑要確認 `BloodlineDissolve.shader` 有被匯入**（新檔，Unity 需要重新編譯著色器）。載不到不會壞——面板會退化成 alpha 淡入淡出並在 Console 印一則警告——但那就看不到斑駁效果了。
- [ ] **立繪揭示面板的版面要實機確認**：預設值已依作者給的示意圖算過並用 Python 合成驗證過（見 BLOODLINE.md §5 的版面表），但螢幕上看還是可能要微調。Play 模式中在 `[UIManager] → Layer_Overlay → BloodlineIntroPanel` 直接拉 `底版顯示高度` / `立繪可用區` / `立繪底邊距離` / `姓名底版中心高度` / `名字區域`，重喝一次即時生效；**調完記得回填程式碼預設值**（Play 模式的值不會保存）。
- [ ] **姓名石碑用的是 `BloodlinePanel_NameBg`（866×288 淺色石碑），不是 boss 那張深色牌匾。** 因此 `NameColor` 是深血紅——**日後若換回深色底版，字色一定要同步改回亮色**，否則字會整個看不見。
- [ ] **標題「血統轉換」與立繪在搶同一塊垂直空間**（見 [BLOODLINE.md](BLOODLINE.md) §5 的版面表）：目前立繪頭頂距框頂 150、標題底邊 140，只留 10 的餘裕。調大 `立繪可用區` 的高度、或把標題往下移之前先算一下，不然標題會壓在角色頭上。
- [ ] **標題是靜態的，沒有進場動畫**（隨面板一起淡入）。刻意如此——它是「接下來要發生什麼」的標頭，開場就該讀得到。想加光暈脈動或輕微下墜的話，位置在 `BloodlineIntroPanel.Update`。
- [ ] **「畫成圖的字」一律放 `Resources/UI/Texts/`**（2026-08-19 作者為了未來多語系把標題搬過去的）。目前那裡有 `Text_Gain`、`Text_StageName_RedBridalGown`、`BloodlinePanel_Title`。**新增圖片型文字時別放進各面板自己的素材夾**，否則之後做多語系要翻遍全部資料夾。純美術的框/底版/按鈕底不算，那些不隨語言變。
- [x] ~~圖片型文字的多語系機制~~ → **已做**（2026-08-19，見 [LOCALIZATION.md](LOCALIZATION.md) §圖片型文字）：
  `UI/Texts/tw/` ＋ `UI/Texts/en/`，**同名不同資料夾**（不加 `_tw`/`_en` 尾綴）。
  呼叫端照舊寫邏輯路徑 `UI/Texts/<name>`，由 `Localization/LocalizedArt.ResolveExisting` 解析，
  缺當前語言自動退回繁中母版並提示一次。全專案 7 支 `LoadSprite` ＋ `ItemIcons` 都接上了。
  切語言時 `UIManager` 會把快取的面板全部丟掉重建（不然圖會停在舊語言）。

### 圖片型文字：剩下的事

- [x] ~~英文版 8 張圖~~ → **都畫好了**（2026-08-19）。英文一律**全大寫**（英文遊戲 UI 慣例），
      副標 `Rebirth of Ruin` 例外用 Title Case。
- [x] ~~`GachaPanel.ArtSumTitle` 版面數字寫死~~ → **已修**：新增 `MeasuredSpec()`，
      對 `UI/Texts/` 底下的圖用實際 sprite 重新量內容框（借用 `IconFit.ContentPx`）。
      修之前英文版「REWARDS」會被畫成 352 寬（目標 300），而 `LoadArt` 只比畫布比例、**不會警告**。
      ⚠ 其他圖不要套 `MeasuredSpec`，它們的數字是人工依美術判斷微調過的。
- [ ] **`DEATH` 比 `STAGE CLEAR` 大一號**：實測畫出來的字高 184 vs 165（繁中版是對齊的 164/166）。
      兩張佔同一個位置、玩家交替看到，建議讓 DEATH 用同樣字高、自然短一截。純美術。
- [ ] **英文字的份量比中文輕**（版面吃固定寬度，英文較寬 ⇒ 同寬下較矮；領取→CLAIM −19%、
      紅嫁衣→Red Bridal Gown −23%）。都在容器內、不影響功能。想拉齊**不用重畫**，
      把 en 那幾張畫布上下裁掉一些即可。
- [ ] **還沒有玩家可用的語言切換 UI**：全專案沒有一處呼叫 `SetLanguage`。要測英文改
      `Language.DefaultLanguage` 常數即可（**不要只改 `Current` 初始值**，會被 `ResetForPlayMode` 蓋掉，
      見 [PROBLEMS.md](PROBLEMS.md) **D18**）。正式做的時候要一併決定：記不記進存檔、
      開場要不要先問一次、切換時被關掉的面板要不要重開。
      最省事的測試用做法是在 `CheatPanel` 加一個「語言」分頁（它已經是 `AddSection` 結構）。
- [ ] **⚠ `Language.DefaultLanguage` 目前是 `Lang.EN`**（為了驗英文素材）。**出版本前要改回 `Lang.CN`。**
- [ ] **`VfxEffects/Warnning/symbol_warning_text_001_01..32`（32 幀 WARNING）不走 LocalizedArt**——
      它是 `VfxTable.csv` id 14 的序列圖，走另一條管線。本身是英文素材，所以現在是「中文版沒有中文」。
- [ ] **新檔案的 `.meta`**：`Scripts/Localization/LocalizedArt.cs`、`Resources/UI/Texts/tw`、`.../en`
      是在 Unity 外面建的。Unity 開啟會自動生成，**記得跟程式一起 commit**，否則多台機器 GUID 會分岔。
- [ ] **還有多少中文字串寫死在程式裡沒走語言表**：粗掃 `SaveSlotPanel`(22)、`GachaPanel`(14) 是主要漏網
      （數字含註解，偏高，不能直接當待辦）。要精確盤點得逐檔排除註解與 `Debug.Log`。
      `TitlePanel` 的「開始遊戲」已於 2026-08-19 補進語言表（6001）。

- [ ] **可選：加編輯器檢查**。`Assets/Editor/UIAssetAudit.cs` 已經是「選單一按掃全專案」的工具，可以加一條「`UI/Texts/<語言>/` 以外出現檔名含 Title/Text/Name 的圖就警告」，以後放錯地方會當場被抓到，不用靠人記得。
- [ ] **`Talk/Base/normal.png` 比例與其他三張不同**（1122×1402 vs 1024×1536）。面板已用「等比縮到框內、靠下對齊」吸收，但第一次喝藥（人類 → 遊屍）那一幕人類會比遊屍小一圈。重畫成 1024×1536 就完全對齊。
- [ ] **只用 `normal` 表情**。想讓不同血統用不同表情（例如旱魃用 `happy`），把 `BloodlineIntroPanel.PortraitEmotion` 改成從表B 讀一個新欄位即可。
- [ ] **「只能在邪佛廣場喝血統藥劑」這個方案沒做**（2026-08-19 評估過）。實作成本是 `BloodlineSystem.Plan()` 開頭一行 `CurrentMapId != SaveConstants.HubMapId` ＋ 一句語言表文字，而且三種藥劑目前**只從廣場祭壇抽得到**、對玩家零摩擦。純粹是設計決定：若之後想讓血統藥劑從 boss 掉落，這條限制會變成「得先打完那關帶回廣場」，要一起想。
- [ ] **體型倍率不影響碰撞框**：1.5 倍體型的角色 hitbox 跟 1 倍一樣大。目前刻意保留（動 hitbox 會改手感），但若之後體型差距拉大到影響判讀就要一起處理。
- [ ] **佛光的傷害半徑會跟著體型放大**（作者拍板「看到的就是打得到的」）。半徑 ×1.5 等於面積 ×2.25，而每拍傷害不變 ⇒ 大體型血統的佛光 DPS 實質更高。目前唯一走 `radiusScale` 的就是佛光，之後做平衡時記得這條。
- [ ] **新增「持續掛在玩家身上」的效果時，記得在 `PlayerController.RefreshBodyScaledVisuals()` 補一行**，否則體型改變後它會停在舊尺寸（影子、佛光光環、集氣光圈都是這樣接的）。相關通則見 [PROBLEMS.md](PROBLEMS.md) E14。
- [ ] **`BodyScale` 的數值要實機看過再定**：目前遊屍 1／毛殭 1.5／旱魃 1.2 是憑印象給的。素材量出來的可見高其實差不多（Base 193px／遊屍 174／毛殭 197／旱魃 175／覓血者 174／血伯爵 157／該隱 **138**），差別在姿勢與可見寬，所以只能用眼睛調。**血族三階（20/21/22）目前一律填 1，一次都還沒實機看過**；該隱因為可見高最矮，正規化後會被放大約 1.4 倍，最需要調。改 CSV 即時生效，不用改程式。
- [ ] **變身表演沒有音效**（專案還沒有音訊系統）。雷擊、煙爆、立繪剝落是這遊戲裡最該有聲音的三個瞬間，音訊系統做好後第一個補這裡。呼叫點在 `BloodlineTransformFxRunner` 的階段 ③ ④，以及 `BloodlineIntroPanel` 的溶解起點。
- [ ] **實機看過再調節奏**：總長約 6 秒，其中倒下與爬起各佔 2.08 秒（dead 25 幀 @12fps）。常數在 `BloodlineTransformFxRunner` 檔頭，覺得拖就把 `FallFpsMul` / `WakeFpsMul` 調大。
- [ ] **煙塵放大後可能偏糊**（64px 像素圖放大到玩家身高 ×1.6 的必然）。想改成「沿身體撒 3~4 顆、錯開時間」的話：`SmokeBurstCount` 調 3、`SmokeHeightRatio` 調回 0.9，流程一行不用改。
- [ ] **五個屬性只存不套用**（行走速度/力量/敏捷/魔力/體力）。等角色屬性系統。套用點就在 `BloodlineSystem.ApplyTo()` 的第 2 段註解處。⚠ 在屬性系統做好之前**不要偷偷改 `CombatStats` 或 `MoveSpeed`**——舊版就是這樣搞出兩套來源，已經拿掉一次了。
- [ ] **玩家沒地方「事後」查自己的血統與階段**。喝下去當下有立繪揭示面板，但之後就沒地方看了。之後跟角色資訊面板一起做（`BloodlineSystem.CurrentDisplayName` / `CurrentSeries` / `CurrentStage` 都已備好）。
- [ ] **`SkillId` 仍是死欄**（技能系統不存在，填了只印一則 log）。
- [ ] **目前三個系列（殭屍、血族、狂族）**，素材與資料都齊。再加系列的步驟見 [BLOODLINE.md](BLOODLINE.md) §7（進階藥劑不用動，程式碼一行不用改）；下一個系列的血統 Id 從 40~42 起。
- [ ] **狂族（2026-08-27 加）待實機**：`BodyScale` 狼人 1.2／萊卡翁（原望月者）1.5／芬里爾 1.4 憑印象給的；立繪除 `normal` 外是暫代圖（與旱魃同一張）。
- [x] ~~**狼人的攻擊動畫只播 2 幀、芬里爾只播 3 幀**~~（2026-12-07 改出手幀制後不再有自動判斷：狼人出手幀 7、砍成 14 張；芬里爾 12、整段播）：起播／結束幀演算法拿「跟 idle 的差異」當動作曲線，狼人 idle 直立、attack 整段前傾 ⇒ 第 1 幀就是峰值。修法二選一：重做 attack 讓起手接近 idle；或把結束幀改成看「相對 attack 第 1 幀的差異」曲線（`PlayerSpriteLibrary.ComputeActionRange`）。先跑 `Project Tools → 角色 → 攻擊動畫幀數報告` 確認。

**待觀察 / 之後再決定：**

- [ ] **三階段在一個周目內湊不湊得齊**。輪迴不保留血統 + 三階段各要一瓶藥 ⇒ 每周目都要從人類重爬，而一周目只玩 7 關。目前進階藥劑在道具池（中階權重 3、高階 1）。關卡池只有一關時調了也沒意義，等內容多起來再決定是調權重、還是把進階藥劑改成關卡/boss 獎勵。
- [ ] **抽選面板字串未走語言表**（`GachaPanel` 仍是 `const string`，全面板的既有問題）。血統系統本身的字串已走 `Language.GetText`（2001–2099 段）。

---

## 地上物碰撞貼合圖形 — 2026-08-19 建立（見 [MAP_LOADER_SETUP.md](MAP_LOADER_SETUP.md)、[PROBLEMS.md](PROBLEMS.md) B9）

程式已完成（`ObjectFootprint` / `MapSpriteLoader.GetFootprint` / `MapLoader.BuildObjectCollision` / `MapAssetSyncTool` 烘焙 / `MapObjectRevealer` 收整組碰撞）。
**這台環境跑不了 Unity，以下全部未實機驗證**，第一次進 Unity 請照順序確認。

**必做（不做等於功能沒上）**
- [ ] 跑一次 `Project Tools → Sync Map Assets`。Console 摘要要出現 `佔位遮罩：N/M 筆地上物已烘`，N 應該接近 M。**N=0 代表烘焙整批失敗**（遊戲仍會當場掃、行為正確，但就沒省到載入時間，而且代表 `ObjectFootprint` 出了問題，要查）。

**驗收（照這個順序最省時間）**
- [ ] **紅嫁衣書房**：屏風左下方那塊空白（作者原本卡住的地方）走得過去。
- [ ] 燈籠變成只有桿子擋路，可以貼著走過去；書桌與椅子中間的縫能擠過去。
- [ ] **打得壞**：打一個可破壞的地上物（全專案只有 23 個 `hp>=0`），確認會扣血、會爆、會播破壞特效。**這是「碰撞掛錯地方」唯一會表現出來的症狀。**
- [ ] **貼牆滑動不卡**：貼著書架/屏風的表面斜走，不應該有一格一格頓住的感覺（有的話代表 Composite 沒生效，去看 Console 有沒有例外）。
- [ ] **靠旗標現身的物件**：榕樹妖關打完 boss → 鬼魂與跪拜的紅嫁衣現身，現身**前**走得過去、現身**後**擋得住。
- [ ] **翻轉的地上物碰撞有沒有跟著鏡射**（共 8 個）：書房 `furniture_bookcase1`#4（就在測試那張圖，最快）、儲藏室 `furniture_wood_cabinet4`#3、榕樹妖關的 6 隻鬼魂 #3~#7/#9。
      Composite 幾何是在本地空間生成再吃 transform 的負縮放，理論上會正確鏡射，但沒實機跑過。**若碰撞跑到鏡像的另一邊**：把 `objectSolidFillThreshold` 設 0 可暫時全部退回舊的單框行為，再回頭處理。
- [ ] **邪佛廣場載入時間**（子格解析度 2026-08-19 已從 4 改成 8，見下）：那張圖有 288 個教徒共用同一張圖，是全專案唯一吃到量的地方。
      實測碰撞條總數：一般房間 subdiv4 30~63 條 → subdiv8 100~137 條（無感，牆本來就 324 條）；
      **邪佛廣場 2047 → 3511 條，全部來自那 288 個教徒**。明顯變慢的話，與其調解析度，
      不如在編輯器把教徒勾「可穿越」（碰撞直接歸零，也比較符合「裝飾人群」的語意）。
- [ ] **確認 Inspector 上的「子格解析度」是 8**：這個欄位在 `MainScene.unity` 裡還沒被序列化過，所以吃程式預設（已改 8）。
      但只要在 Unity 存過一次場景，Inspector 的值就會蓋過程式預設——之後再改程式預設就沒用了，要直接改 Inspector。

**之後可以做（不急）**
- [ ] **編輯器顯示碰撞範圍預覽**：遮罩已經在 `catalog.json` 裡，地圖編輯器讀的是同一份 catalog，所以可以在擺物件時直接疊一層顯示實際擋路範圍。
      **這正是這次問題拖到實機才發現的原因**——編輯器端完全看不到遊戲會生成什麼碰撞（掃圖那段程式只存在主遊戲）。要做的話：`DipanProj_MapEditor` 的 `Catalog.cs` 補 `footprint` 欄位 + `ObjectView` 疊一層半透明格。
- [ ] **`Tools/sync_map_assets.sh` 不會烘遮罩**（shell 版是獨立實作，見 [PROBLEMS.md](PROBLEMS.md) C8）。遊戲端有退路所以不會壞，只是用它同步的話載入會慢一點。要嘛補上、要嘛在腳本開頭提示改用選單版。
- [ ] **「立面」問題還在**：高家具（書架、屏風）整片擋住，玩家走不到它後面。目前它們都靠牆、可走層那邊本來就是牆，所以沒差。之後若有「想繞到高櫃子後面」的場景，再加一個「最多只取遮罩底部 N%」的上限，可與貼合併用。

---

## 玩家碰撞圈在胸口不在腳底 — 2026-08-19 發現（尚未處理）

地上物碰撞改成貼合圖形之後，作者實測仍覺得「沒好很多」。量出來的第二個原因與碰撞形狀無關：

**玩家的 `CircleCollider2D` 半徑 0.5 × `PlayerScale` 0.8 = 世界半徑 0.4，`offset` 是 (0,0)，圓心落在 `transform.position` ＝ 貼圖畫布中心。**
角色可見身高 `CharacterWorldHeight 1.95 × 0.8 = 1.56`，所以**圓心在腳底上方約 0.78 格**，圓的最低點也還在腳底上方 0.38 格。

⇒ 玩家要走到「比物件底邊再低 **1.18 格**」才通得過去。在畫面上就是「我明明整個人都在櫃子前面了，還是被擋住」。
這跟地上物碰撞形狀對不對無關——形狀已經對了（用 **P → C** 的碰撞疊層可以直接看到）。

**還沒動，因為這不是單純的 bug 修正，是有玩法後果的設計決定**：同一顆 collider 同時是「移動碰撞」和「被打中的判定」
（`EnemyContactDamage` 的 `Physics2D.Distance`、子彈的 `CircleCast`、AOE 的 `OverlapCircle` 都吃它）。
把它縮到腳底 ⇒ 玩家會變得很難被打中。

- [ ] 決定走哪條路：
      **(a) 整顆往下移**（`offset.y` 調負，圓心壓到腿部）——一個數字、零程式，但受擊判定跟著往下。
      **(b) 拆成兩顆**：移動碰撞（腳底小圓，非 trigger）＋ 受擊框（身體大小，trigger）——正解，但要處理
      「命中判定抓到哪一顆」。⚠ **這是這條路唯一的地雷**：`EnemyContactDamage.DamagePlayerIfTouching` 用
      `p.GetComponent<Collider2D>()` 拿玩家碰撞，那會回傳**元件順序上的第一顆**。多加一顆之後，
      它可能靜默地抓到移動用的小圓 ⇒ 接觸傷害範圍變成腳底那一點，而且**不會有任何錯誤訊息**。
      真要拆的話，玩家身上要開一個明確的「受擊框」欄位/元件讓外部去拿，不能靠 GetComponent 撞運氣。
      同一個問題也要檢查子彈與 AOE 那幾條路（`GetComponentInParent<IDamageable>()` 那些是安全的，
      因為抓的是元件不是 collider）。
      **(c) 不動玩家，改讓地上物碰撞只取底部一段**（原本提過的「底部佔位帶」）——可與貼合併用，
      但高家具的上半部就打不到了。
- [ ] 怪物有同樣問題嗎？`MonsterController` 自己會依不透明像素調 `CircleCollider2D`（見 `MonsterSpriteLibrary`），要一起量。

---

## 9 張地圖沒有放「玩家出生點」— 2026-08-19（見 [PROBLEMS.md](PROBLEMS.md) B10）

`MapManager` 的落點順序是「具名落點 → 玩家出生點 → **地圖中心**」。沒放出生點的圖，只要不是從傳送點進來
（例如用 Project Tools 的測試捷徑直接進關卡），就會被丟到地圖中心——**而地圖中心完全沒有「那裡站得下人」的保證**。

程式端的防呆已做（`MapManager.FreeSpotNear`：被擋住就往外找最近空位並印清楚的 Warning），但那是安全網，不是修好。

- [ ] **紅嫁衣書房（Study）**：地圖中心 (9,-5) **實際被中央書架 `furniture_bookcase3` 擋住**，會卡住。優先補。
- [ ] 其餘 8 張補「玩家出生點」：Main_Square、紅嫁衣的 BridalRoom / Courtyard / Kitchen / LivingRoom1 / LivingRoom2 / ShrineHall / Storeroom。
      這 8 張的中心**目前**是空的，所以還沒出事——但只要哪天把家具往中間挪一點就會複製同一個 bug。
- [ ] 順手可做：`Project Tools` 加一個健檢，掃出「沒有玩家出生點」或「出生點/地圖中心被碰撞擋住」的地圖。
      （地圖驗證工具本來就在待辦裡，見 [MAP_SYSTEM.md](MAP_SYSTEM.md)。）

---

## 「層」設錯造成的遮蔽 — 2026-08-19（見 [PROBLEMS.md](PROBLEMS.md) E16）

`層 +1` 的實際語意是「**永遠畫在角色前面、完全不參與 Y 排序**」（它的排序帶 13000~18999 整個在玩家的 7000~12999 之上）。
只適合「放在別的東西上面、玩家永遠站不到它前面」的**小型桌上物**。

地上物碰撞改成貼合圖形之後玩家能靠得更近，這類設定才開始露餡。

- [ ] **書房的 `furniture_bamboo_screen2`（屏風）層=1 → 改成 0**。它是 2.6 格高的落地家具，不該退出 Y 排序。
      編輯器：選取它 → 面板顯示「層 1」→ 按「下移層」→ 存檔 → 跑 `Sync Map Assets`。
- [ ] 其餘 6 個 `層=1` 的都是正當用途的小型桌上物（客廳1 `decor_vase`；祠堂 `ritual_incense_burner`／
      `ritual_offering_plate`×2／`light_candlestick`×2；柴房 `weapon_sacredLamp`），**先不用動**，
      但玩家現在能靠更近，偶爾會看到同樣的遮蔽感，看到再逐一處理。
- [ ] 之後若這類問題變多，可考慮讓「層 +1」改成「只相對於地上物往前，仍會輸給腳底明顯更低的角色」——
      但那是排序機制的改動，會動到全部 376 個地上物的相對順序，要另外評估。

---

## 移動平滑化 — 2026-08-19 完成，待實機調整

程式已完成（`PlayerController` 的 `ResolveMoveVelocity` / `SideClear` / `Probe` / `SetupMoveProbe`），**未實機驗證**。
全部參數開在 Inspector 的「移動平滑化」那一組，出事把 `Smooth Movement` 關掉就完全回到舊行為。

- [ ] **手感實測**：貼著屏風/書架斜著走順不順、正對長牆按單一方向是否照常卡住（**應該要卡住**，會自動繞就是太積極了）、
      屏風的角能不能只按一個方向就滑過去。
- [ ] **`Corner Max Nudge`（角落校正深度，預設 0.3）**：覺得還是常卡就往上調（0.4~0.5），
      覺得「被系統帶著走」就往下調。它的意義是「能修正的最大卡進去深度」，不是「能繞過多寬的障礙」。
- [ ] **`Corner Nudge Ratio`（橫移速度比，預設 0.6）**：太大會有被拖著走的感覺。
- [ ] **`Wall Slide Keep Speed`（預設開）**：開＝貼牆走不減速（多數動作遊戲的做法）；覺得太滑就關掉試試。
- [ ] **階梯面上會不會有鋸齒**：貼合碰撞的斜面法線會在水平/垂直/凸角斜法線之間跳，
      而 `Keep Speed` 又把切線重新正規化成滿速——理論上可能出現小幅鋸齒路徑。
      真的看得到再加遲滯（進 0.25 / 出 0.18）或對輸出做輕度 Lerp，現在先不加免得多一層輸入延遲。
- [ ] **零摩擦材質的連帶影響**：擊退沿牆刮過去不再被摩擦拖慢（`HitReactionHandler.ClampToWall` 已夾住距離，影響有限），
      實測看看擊退手感有沒有變。

**還沒動的**：玩家碰撞圓在胸口不在腳底（見上面那一節）。等這輪手感確認完再決定要不要處理。

### 移動平滑化對「被擊中」的影響（2026-08-19 查證）

作者問過，這裡記結論免得日後重查：**受擊判定完全沒有改變，而且結構上改不到**。

- 玩家的碰撞元件（半徑/偏移/形狀）一個字都沒動。
- 接觸傷害走 `EnemyContactDamage.Touching` → `Physics2D.Distance(兩顆 collider)`，**純幾何，與速度/摩擦/查詢設定都無關**。
- 玩家身上**沒有任何 `OnCollisionEnter2D` / `OnTriggerEnter2D`**，所以物理材質不可能影響到任何傷害路徑。
- 怪物的碰撞框**全是 isTrigger**，玩家與怪物之間根本不產生物理接觸 ⇒ 零摩擦材質對它們完全無效。

真正有變的只有三件小事：
1. **擊退貼牆時會多滑一點**（少了摩擦力）。擊退距離在 `ClampToWall` 已先夾住、時間也固定，所以上限沒變，只是不會有「撞牆黏住」的頓感。
2. **角落校正可能把玩家推向怪物**：探測只看 Environment/Water，系統在幫忙繞開家具時不知道旁邊有沒有怪。
   觸發條件很窄（前方被地形擋 ＋ 只有一側通 ＋ 那一側剛好有怪），而且橫移只有 0.6 倍速。
   **刻意不把怪物層加進探測**——那會變成「自動閃避」，是比這個更大的平衡問題。
3. **貼牆移動略快**（零摩擦 ＋ 沿牆保持原速），在牆邊風箏怪會稍微好做一點。量很小。

---

## 來自舊 ROADMAP 的殘餘點子 — 2026-08-21 封存 ROADMAP.md 時萃取

舊 [ROADMAP.md](archive/ROADMAP.md)（2026 年 6 月前的規劃）已封存：六大項裡，武器組合已被「CSV 配方／武器表＋能力珠鑲嵌」實質取代（見 [GEM_SOCKET.md](GEM_SOCKET.md)）、玩家接觸傷害已完成（見 [COMBAT.md](COMBAT.md)）、佛像與隧道的場景機制已由核心迴圈與過場系統涵蓋（見 [CORE_LOOP_DESIGN.md](CORE_LOOP_DESIGN.md)）。以下幾點**封存時未逐一對程式碼確認完成度**，留在這裡待確認或待做：

- [ ] **BrainType 字串比對改列舉或工廠模式**（怪物 AI；Brain 模組框架已有，見 [BOSS_MODULE.md](BOSS_MODULE.md)，此條只剩「字串比對防呆」的部分——F 段曾有 BrainType 沒 Trim 的坑）。
- [ ] **更多彈道行為擴充**：透過 `IBulletBehavior` 實作追蹤彈、蛇行彈、延遲爆炸等軌跡（追蹤彈 `HomingTurnSpeed` 已有，其餘待確認）。
- [ ] **地面特效 `OnSpawn` / `OnDeath` 觸發時機**（需在 `BulletInstance` 增設生成／銷毀事件鉤子）與**可疊加／不可疊加策略**（同一格只能有一團火）——現況見 [GROUND_EFFECT.md](GROUND_EFFECT.md)，做之前先確認是否已被涵蓋。

---

## RecipeTable 大改後續 — 2026-08-26

大改本身（`Mode` 單欄、依表頭讀、`WeaponModeSpec`、珠子依模式過濾、鍛造提示不擋）已完成，見 [RECIPE_DESCRIBE.md](RECIPE_DESCRIBE.md)、[PROGRESS.md](PROGRESS.md) 2026-08-26。以下是留下的缺口與下一步：

- [ ] **實機驗證**（Cowork 端開不了 Unity）：Console 應只有「御靈水晶 WeaponSpritePath 對召喚無效」一條 Warning；20 把武器各拿一輪；怪物（紅嫁衣召喚）正常；8 種珠 × 佛光／連鎖／落雷各鑲一次看提示與灰顯；換武器灰顯會變。
- [x] **武器效果模擬系統** → 2026-08-26 同日做成 Unity EditorWindow「武器工坊」（見 [WEAPON_WORKBENCH.md](WEAPON_WORKBENCH.md)；沒做 uGUI 面板，理由見 PROGRESS）。原規劃：新增一張測試地圖（放幾隻靶怪＋可破壞物＋牆）＋仿 L 鍵作弊面板：`Mode` 下拉 → 依 `WeaponModeSpec.EffectiveFields(mode)` 自動長出該模式的輸入欄（型別／預設／範圍都在 `FieldSpec`）→ 組成欄名字典 → `RecipeManager.CreateTransient` ＋ `WeaponManager.CreateTransient` → 設 `WeaponManager.SimulationOverride` → 直接開火。附「載入既有配方來改」（`RecipeManager.All`／`WeaponManager.All`）與「匯出成 CSV 一列到剪貼簿」。掛點都已留好，面板本身零架構改動。
- [ ] **Aura 的 GroundEffect 交叉檢查**：佛光指到的 `GroundEffectTable` 列必須 `Duration=-1`，目前只在 `UpdateAura` 啟動時檢查 `GroundEffectID>0`，沒檢查 Duration；可在 `GroundEffectManager` 載入後對所有 `Mode=Aura` 配方掃一次。
- [ ] **御靈水晶（武器 13）的 `WeaponSpritePath`**：召喚模式不用子彈圖，那一格是歷史殘留，載入會印 Warning。要清掉或留著當圖鑑用，作者決定。
- [ ] **GemTable 的 `Note` 欄**：現在「對哪些模式有效」由程式推導，`Note` 裡手寫的說明（例如「拋物線加了會變慢」）已過時，可改成只寫設計意圖。
- [ ] 平衡用的能力上限（既有項目，見 [GEM_SOCKET.md](GEM_SOCKET.md) §4）——這次沒動。

---

## NPC 系統第一波後續 — 2026-08-28

第一波（編輯器 NPC 分頁、原地/來回、交談、開介面、接鏈）已完成，見 [NPC_SYSTEM.md](NPC_SYSTEM.md)。缺口與下一步：

- [ ] **實機驗證**（Cowork 端開不了 Unity）：見 PROGRESS 2026-08-28 條目的驗收清單；另確認編輯器 NPC 分頁的拖曳/路徑點/Undo。
- [ ] **買賣／兌換介面本體**：NPC 端（panelId/panelArg）與 `InteractionManager.OpenPanelById` 對應表已就緒，介面做好後加一個 case ＋ ShopTable.csv（商品資料驅動）。
- [ ] **護送任務**：`NpcBrain` 加 escort 模式（玩家在半徑內才沿路徑前進）＋頭上血條＋死亡=失敗接鏈；HP/受擊地基已有（NpcTable 的 HP 欄）。
- [x] ~~**多方陣營**~~ → ✅ 2026-08-28 完成第二波（見 [FACTION.md](FACTION.md)）：Werewolf/Vampire、開戰/結盟鏈動作、演戲傷害 1/100、結盟切層。
- [ ] **NPC 鏈的重複規則**：目前 setFlag/next 固定「每次進圖跑第一次」；若之後要「每周目/永久一次」再加欄（可沿用觸發鏈 repeat 的自動旗標作法）。
- [ ] **編輯器預覽大小**與遊戲端 CharacterWorldHeight 正規化不完全一致（沿用劇情演員預覽管線的既有近似），要對到像素級再補。

---

## 陣營系統第二波後續 — 2026-08-28

三方陣營地基（見 [FACTION.md](FACTION.md)）程式完成，缺口：

- [ ] **實機驗證**：照 FACTION.md §3 擺測試劇本（驗收清單在 PROGRESS 2026-08-28 條目）。
- [ ] **兩族戰士的 MonsterData 列與素材**：表還沒加列（作者決定用哪些圖；狂族血統的狼人序列圖在 Characters/SequenceImage，怪物端要放 Monsters/SequenceImage 才載得到）。
- [ ] **選邊後的敵族殲滅／勝負收尾**：兩族互打 1/100 打不死是刻意的；「殲滅敵族過關」的流程（殺完接 watchFlag→結算之類）等劇本具體設計再擺。
- [ ] **關係表資料化**：目前規則寫在 FactionRelations 程式裡（夠用）；陣營種類再變多時改成 CSV 關係表。
- [ ] 開戰演出（鏡頭/音效/雙方吼叫）＝劇情系統既有件組裝，不需新程式。
- [ ] **NPC「出現旗標」**：目前只有消失旗標，開戰後不能讓新 NPC 登場（首領要嘛一直在場、要嘛用 drama 觸發點＋條件旗標替代，見 FACTION.md §5.5）。有劇本需要「中途登場的 NPC」時補 appearFlag（生成端過濾＋旗標成立時補生）。

---

## 角色影子定位資料化 — 2026-09-02（✅ 2026-09-03 完成程式，待實機）

做角色場景融合 POC 時發現的缺口（過程與踩過的坑見 [PROBLEMS.md](PROBLEMS.md) **E28**）。
2026-09-03 改成「影子錨點表」：每角色每動作一組、工具自動算＋手改覆寫（見 [SHADOW.md](SHADOW.md)〈定位：影子錨點表〉）。剩下的：

- [ ] **實機驗證**（Cowork 開不了 Unity）：Project Tools → 角色 → 計算影子錨點 → 看 `TempImage/ShadowAnchors/` 拼圖 → 進遊戲看主角 idle/walk/attack 影子都在腳下、轉身正確、起步/停步影子平滑不跳；怪物與 NPC 同樣。
- [ ] **要作者做一次**：GameManagers 掛 `ShadowAnchorTableProvider`、把 `Assets/Data/ShadowAnchorTable.csv` 拖進去（沒掛：編輯器直接讀檔並印提醒；build 退回自動計算＝沒有手改覆寫）。
- [ ] 看拼圖手改反例（毛殭、旱魃那類披風長袍）。`dead` 已另走「剪影中心＋最後 1/3 幀」；倒下過程那 1~2 秒影子會先跳到躺平位置（只有平滑帶過），嫌的話再做逐幀。
- [ ] 影子寬目前＝各幀可見框寬中位數，attack 揮手時會偏寬；嫌的話改表的 `WidthPx`。

---

## 角色場景融合 POC — 2026-09-02（進行中，未結案）

`Scripts/Diagnostics/CharacterEnvPoc.cs` ＋ `SpriteFlash.shader` 的色彩參數。
遊戲中 **P → G** 切 0 原狀 / 1 色彩（2026-09-03 起只剩兩態，Test C 邊緣融合已砍）。
已驗證有效的部分與數據見 PROGRESS 同日條目；以下是還沒做完的：

- [ ] **對齊 Atmosphere 17 的參數還沒看過實機**：`BlackLift` 從 0.0157 翻到 0.0306（因為 17 的場景亮度是 16 的 1.5 倍）。
      **唯一的風險是褲子發灰**——太灰就把 `TargetDarkRatio` 從 14 往上調（20 約等於回到前一版的力道）。
- [ ] **只在血狂之爭大廳這一張圖驗證過**，其他場景沒試；換場景要照 [PROBLEMS.md](PROBLEMS.md) **E26** 重量 `SceneLuma` 與暗部色。
- [ ] **怪物身上沒看過**：色彩處理的套用範圍是玩家＋怪物（所有掛 `HitReactionHandler` 的角色），但驗證時畫面裡都沒有怪。
- [x] ~~Test C（邊緣融合）去留未定~~ → 2026-09-03 砍除（兩輪數據都在雜訊級）。
- [ ] **模組化成正式的 Character Environment System**：確認有效後才做——每個場景一組 Profile（`SceneLuma`＋暗部色＋沿用該 mode 的 baseTint/litTint），
      取代目前寫死在 `CharacterEnvPoc` 裡的一組常數。
- [ ] ⚠ **兩個已被證偽的假設，不要再走一次**：「角色沒參與 bloom」不成立（白外套本來就有 15.9% 的像素過門檻）；
      「邊緣對比是貼圖感主因」也不成立（Test C 幾乎沒有可量測的貢獻）。**真正有效的是黑階抬升**——以及 2026-09-03 找到的解析度不一致（E29）。

> 拔除方式：刪 `CharacterEnvPoc.cs`，再把 `HitReactionHandler.cs`、`PerfHud.cs`、`SpriteFlash.shader`
> 裡標了【POC】的幾段拿掉即可。shader 參數預設全 0，Mode 0 逐位元等於加這功能之前。

---

## 角色場景融合 — 2026-09-03（過渡期措施已上線，等背景換圖）

- [x] ~~實機驗證 mipMapBias~~ → GuessLobby／InitialScene 作者已換 120~139 px/格 的底圖，M 在這兩張圖 bias=0（正確：永不銳化）。要看 M 的效果得去 MainLobby（45）或紅嫁衣（80）。
- [x] ~~G（黑階抬升）實機看不出差別~~ → 作者拍板 ×1 剛好、×2 太過；目前只在 Atmosphere 17 自動開（`CharacterEnvPoc.OnAtmosphereChanged`）。
- [x] ~~Character Environment Profile~~ → 改成**自動算**（進圖量最終畫面），`CharacterEnvPoc` 轉正為 `Scripts/Atmosphere/CharacterEnvFusion.cs`（見 ATMOSPHERE.md〈角色環境融合〉）。
- [ ] **實機驗證自動算**：抽三張看——大廳（應≈之前的「1 色彩」）、紅嫁衣書房（應≈關）、廣場（介於中間）；P → G 鈕看場景 p50 與 lift 數字合不合理、Shift+G 重量結果穩不穩。
- [ ] 單張圖覆寫欄 `CharLift`（MapsTable，空＝自動）：目前沒加，抽驗有哪張不對再加。
- [ ] 回憶演出（SetBypass 淡掉氛圍）期間不重量，角色抬升維持進圖時的值——若看得出不對再處理。
- [ ] **背景換高解析度**（作者）：各地圖建議尺寸見 [PERF_QUALITY_AUDIT.md](PERF_QUALITY_AUDIT.md) §4.1。**`Main_Square` 已結案（2026-09-07）**——畫布改 48×36＋底圖 5792×4344 ⇒ 121 px/格（見下方〈邪佛廣場改尺寸〉節）。**還沒換的**：18×10 那批（紅嫁衣各房／初始洞窟／初始森林／競技場，皆 80 px/格）與 BloodFang_MainLobby(45)、BrewingRoom(95)。
- [ ] 背景換完 → `CharacterMipBias.DefaultEnabled = false`（或整支刪），再對一次角色/背景。
- [x] ~~POC 色彩處理對齊 17 的參數~~ → 作者拍板 ×1；已轉正成自動算（上一則）。
- [ ] 紀律五（全屏質感層）、腳部接地漸層（sprite 下 35% 往地板色收）都還沒做。

---

## 邪佛廣場改尺寸 — 2026-09-07（轉檔完成，實機驗證中）

畫布 90×50 → 48×36、底圖 1448×1086 → 5792×4344（121 px/格）。做法與踩坑見 [PROGRESS.md](PROGRESS.md) 檔頭那條與 [PROBLEMS.md](PROBLEMS.md) **E30**；轉檔腳本 `resize_main_square.py`（專案根目錄），原檔備份 `DipanProj_MapEditor/Maps/Main/Main_Square.dipanmap.bak_90x50_20260907`。

- [ ] **實機驗收清單**：洞穴進廣場落點（`caveExit`）／關卡回來落點（`center`）／三座祭壇各開對面板（要完成 1 關才出現）／傳送門互動與光效位置／邪佛全貌 camZone 的取景／12 盞火把光暈貼不貼著火把／NPC 巡邏路徑。
- [ ] **可走層 `walkSubdiv` 仍是 4**（子格 360×200 → 192×144，x 方向掉 47%）。提到 **8** 就是 384×288、兩軸都比舊圖細、等於零損失重轉一次；兩端都是資料驅動（`MapData.Subdiv`／`MapModel.Subdiv`），**沒有任何地方寫死 4**，只有新建地圖的預設值是 4 —— 但**編輯器 UI 沒有這一欄，要手改 JSON**。牆碰撞子格會 72,000 → 110,592，B6 的 run-length 合併還在（實測 65,856 格 → 324 條 box），量級無感。**撞到「看起來能走卻卡住」再做。**
- [ ] **`cameraFocus` 的錨點只能手填數字**：`focusX`/`focusY` 已上線（見 [TRIGGER_CHAIN.md](TRIGGER_CHAIN.md)），但沒有傳送點那種「在畫布上拖曳對位」的模式（`TeleportMarkerPreview` + 對位模式鈕）。目前要對準得先去看目標地上物的 X/Y 再抄過來。之後若 cameraFocus 用得多，值得比照做一個。
- [ ] **`CharacterMipBias` 還不能關**：廣場這張的 bias 已降到 +0.04（等於不壓角色細節），但全域仍要留給還沒換圖的地圖（見上一節）。
- [ ] **背景 121 px/格 略低於 §4.1 訂的 128**（要達標得 6144×4608）。目前是 Upscayl 4x 放大 1448 原圖，**真實資訊量只有 30 px/格**——放大不會生出細節，買到的是銳利邊緣＋縮小取樣。要真正達標得重產原圖，另案。

---

## 可走層自動生成／試走 — 2026-09-07（程式完成，未編譯驗證）

做法與實測數字見 [PROGRESS.md](PROGRESS.md) 檔頭那條與 [MapEditor_DESIGN.md](MapEditor_DESIGN.md) §4.4。演算法細節在 `Core/WalkableAutoGen.cs` 檔頭。

- [ ] **在 Unity 開編輯器專案編譯＋實測一輪**（Cowork 這邊跑不了 Unity）。先拿邪佛廣場試：選種子 → 容差拉到 35 附近 → 看預覽形狀對不對 → 套用 → 按「試走」走一圈。
- [ ] **容差預設值 35 只在邪佛廣場校過**。其他圖的最佳值不同（實測落在 20~40），用幾張之後如果發現常要往同一個方向拉，再改 `WalkableAutoGen.DefaultTolerance`。
- [ ] **`ErodeRadius` 目前是寫死的公式** `max(1, min(3, min(FW,FH)/40))`。小地圖（18×10＝72×40 子格）算出來是 1、廣場是 3。如果遇到「窄走廊整條被侵蝕掉、連通塊擴不出去」，就是這個值太大——目前沒開成可調參數，先看實際會不會撞到。
- [ ] **試走沒有做「地上物碰撞」**：主遊戲的家具碰撞是 `MapLoader` 依素材 alpha 烘出來的（`ObjectFootprint`），編輯器沒有那套。所以試走只驗證可走層。要連家具一起驗證的話得把烘焙那段移植過來，工程不小，看實際需求再決定。
- [ ] **試走沒有做地圖切換／傳送點**：走到傳送點不會換圖。單張圖的走位驗證夠用了，之後若要驗證整關動線再說。

---

## 地圖編輯器右側面板改版 — 2026-09-07（作者提出，尚未開工）

作者：「這個視窗我覺得難用很久了，長度不夠，我常常填寫內容後看不到後面的文字，需要用滾輪拉到後面看。」

- [ ] **重新設計右側屬性面板**。已知問題：① 寬度固定 240px（`EditorUI.PaletteW`），欄位一多就得捲；② 參數多的面板（Trigger、劇情、NPC）內容長，填完常看不到後面；③ 面板全部共用 `PanelRect`＝整條右側，沒有分組或摺疊。
  可考慮的方向（未討論）：分頁／可摺疊分組、面板可拖寬、把長說明改成 tooltip、常用欄位固定在頂部不捲走。
- [x] ~~可走面板加了「自動生成」後直接爆版、看不到「③ 套用」鈕~~ → 2026-09-07 已修：補上 `ScrollView`（其他面板本來就有，唯獨可走面板沒有，因為它以前內容短塞得下）＋精簡說明文字。**通則：往任何面板加東西時，先確認那個面板有沒有 ScrollView** —— 沒有的話超出的部分是完全看不到、不是捲得到。


---

## 土裔血統（Gaiaborn）— 2026-09-09（資料完成，未實機）

資料端四張 CSV 已完成，做法見 [PROGRESS.md](PROGRESS.md) 檔頭那條與 [BLOODLINE.md](BLOODLINE.md) §7。

- [x] ~~三階的 attack 只播得到前 2~4 幀~~ → 2026-09-09 已修（[PROBLEMS.md](PROBLEMS.md) **G9**）：加了「曲線沒有可辨識的峰就整段照播」的失效偵測。石像鬼 2→25、泰坦 4→23，順手修好狼人與覓血者（2→25），其餘九個血統一格不動。⏳ **未實機驗證**
- [ ] **表B 的 `WalkSpeed` 數字要重填**：這一欄 2026-09-09 接上了（換血統會真的改移動速度），但表裡現在的數字是屬性系統前的佔位值——人類 5、**其他 12 個血統一律 10** ⇒ 一喝藥就兩倍速。要嘛逐個填成實際想要的速度、要嘛清空該格（＝不改速度）。實機跑過再定。
- [ ] **山嶽巨人的 attack 只播 4 幀，是刻意不動的**：它振幅 52%＝曲線有結構，G9 的保底沒有命中它，所以那 4 幀就是演算法認定的動作長度。實機看了覺得太短的話，是素材的動作幅度問題，不是演算法。
- [ ] **幀數比其他血統少**：石像鬼 idle 15／walk 22、山嶽巨人 idle 22／walk 14、泰坦 idle 24／walk 24／attack 23，其他血統各動作一律 25。程式是逐格播、不影響正確性，只是循環長度不同；若是匯出時掉幀再補。
- [ ] **在 Unity 跑 `Project Tools → Sync Map Assets`**（Cowork 這邊跑不了 Unity）。沒跑的話執行期載不到任何一張圖，角色只剩影子、Console 會報 `[PlayerAnimator] 血統「X」找不到任何外型圖`。
- [ ] **在 Unity 跑 `Project Tools → 角色 → 計算影子錨點`**：`ShadowAnchorTable.csv` 還沒有這三個角色的列。算完看 `TempImage/ShadowAnchors/` 的拼圖，歪的直接改 `AnchorX/AnchorY/WidthPx` 並把 `Source` 改 `manual`（見 [SHADOW.md](SHADOW.md)）。
- [ ] **三階的 `BodyScale` 全是 1，未實機看過**。設定上石像鬼 → 山嶽巨人 → 泰坦是越變越大，但引擎會把每個血統的 idle 可見高正規化成同一個世界高度，體型差別得靠這一欄做出來（改 CSV 即時生效）。
- [ ] **五屬性是佔位值**（力量／體力偏高、敏捷偏低的走向），等角色屬性系統做好再一起校平衡。
- [x] ~~**檢查 attack 的起播／結束幀**~~（2026-12-07 改出手幀制，沒有自動判斷了；改成「每個血統填出手幀、砍多餘的幀」，見 BLOODLINE §2〈`AttackReleaseFrame`〉）：狼人與芬里爾撞過「idle 直立、attack 整段前傾 ⇒ 只播 2~3 幀」的坑（PROBLEMS **G6**、[BLOODLINE.md](BLOODLINE.md) §8）。土裔三階會不會也中，實機看過才知道。


---

## 第三階神格特效 — 2026-09-10（骨架完成，只接了該隱，未實機）

三層元件與資料欄位已完成，做法見 [BLOODLINE.md](BLOODLINE.md) §5b。

- [x] ~~該隱實機看過~~ → 2026-09-10：電光太搶眼已拿掉（`AuraVfxId` 留空）、環從 0.10 加粗到 0.20 並改成平頂環帶。
- [ ] **其餘參數仍是憑推算給的**：圓盤大小（`DiameterRatio` 1.15）、高度（`CenterYRatio` 0.18）、
  轉速（18 度/秒）、殘影濃度（`StartAlpha` 0.40）與間隔（`SpacingRatio` 0.30）。
  全是 `public` 欄位，Play 中選 Player 就能即時調，調到滿意再回填程式碼預設值。
  其中 `RingWidth` 與 `FillAmount` 改了會即時重畫貼圖，可以直接拉滑桿看。
- [ ] **旱魃要不要環繞電光還沒定**（該隱是看過之後決定不要的）。要的話：特效庫 `fx3_lightning_aura` 的
  **orange** 22 張複製進 `Resources/VfxEffects/BloodlineAura/Hanba/`、`VfxTable` 加一列（`Loop=1`、`Duration=-1`）、
  表B 那格填上 id。
- [ ] **`TrailStyle=Dust` 沒有血統在用**（泰坦改用了衝擊環）。**機制已經在了**（2026-09-10 做 `Fire` 時一併補上：
  腳下放一次性 Vfx ＋ 第 18 欄 `TrailVfxId`），所以現在只差**素材**：把特效庫的 `fx3_dust_trail_brown`
  （20 幀）複製進 `Resources/VfxEffects/`、加一列 `VfxTable`，再把 `BloodlineTrail` 的 `dust` 分支
  改成走 `SpawnFootFx`（現在是直接 return）即可。目前填 Dust 只會印一則警告。
- [ ] **規劃 20+ 血統的特效分配（新缺口，2026-09-10）**：作者拍板「一個血統只掛一層」，
  而血統會做到 20 個以上（修真系列的築基／元嬰／化神已進表）。⇒ **辨識度的預算很緊**，
  「換個顏色」已被驗證不夠（旱魃第一版跟該隱撞型）。
  現有庫存：Halo 5 種樣式（Disc／Disk／Cracked／Crescent／Stone）× 身光／頭光兩種尺寸位置、
  環繞特效（特效庫至少 10 種不同的 aura／swirl／shield 動畫可挑）、殘影（Fade／Dust）。
  **建議在填下一批血統之前先做一次盤點與分配表**，避免做到第 10 個才發現撞型。
- [ ] **好幾個機制目前沒有血統在用**，都留給後面的血統（程式與素材都在，填表就能用）：
  `Fade` 殘影、腳步特效的 `Dust` 別名、
  以及泰坦淘汰掉的兩個腳步素材——踏地衝擊環（VfxTable 34）與踏地揚塵（35）。
- [x] ~~四個第三階都填完了~~ → 2026-09-10：該隱 `Disc` 血色身光／旱魃 `Disk` 金色頭光／
  芬里爾 `Step` 火焰腳印／泰坦 `OrbitVfxId` 環繞碎石／化神期 `AuraVfxId` 青雷。
  **五個都還沒實機驗證觀感**（泰坦的碎石與化神期的青雷完全沒看過）。（旱魃 2026-09-10 已填＝`Disk` 金色頭光）。
  ⚠ 填之前先想「輪廓跟已經有的那幾個像不像」——旱魃第一版就是因為跟該隱都是大圓環而被退回。
  芬里爾的 `Crescent`（殘月）與泰坦的 `Stone`（分塊岩輪）輪廓夠不一樣，但兩者目前都設定成**身光尺寸**，
  必要時在 `StyleDefaults` 給它們自己的尺寸位置。。素材幾乎不用做——`fx3_lightning_aura` 有六色，
  各挑一色複製 22 張圖即可；圓盤的 `Cracked`／`Crescent`／`Stone` 三種樣式程式已經寫好，填欄位就能用。
- [ ] **五種樣式都用離線預覽看過形狀了**（`TempImage/BloodlineHalo/halo_all.png`），但只有 `Disc` 進過遊戲。
  Cracked（目前沒有血統在用）／Crescent／Stone 的實機觀感待驗。算式都在 `BloodlineHalo.Shape()` 一個函式裡，
  Python 對應版在對話產出的 `shape3.py`（改算式要兩邊同步，否則預覽會騙人）。
- [ ] **沒有音效**（同變身演出，專案還沒有音訊系統）。


## 蟲族系列（2026-09-14 加）

- [x] ~~**蟲皇的 `dead/` 只有一張圖**~~ → 2026-09-14 已解決：那張其實是 AutoSprite 的合圖，
  被切割工具的舊防呆誤判成「認不出格線」而拒切（[PROBLEMS.md](PROBLEMS.md) **C14**）；
  工具改用跨線率之後切出 25 張，與另外兩階一致。
  ⚠ **切完之後要在 Unity 跑一次 `Project Tools → Sync Map Assets`**——catalog 目前還記著舊的「單張」，
  沒同步的話變身演出仍然是瞬間倒地、瞬間爬起。
- [ ] **蟲族數字還沒實機看過**（2026-12-30 二、三階換正式序列圖：獵殺者 `BodyScale` 1.55、蟲皇 1.32＋`AttackScale` 0.95；看大小、影子、出手那張）：`WalkSpeed` 留空（＝維持 Inspector 的 5）、
  五屬性是佔位值。改 CSV 即時生效。
- [x] ~~蟲皇的神格特效還沒指派~~ → 2026-12-30 蟲龍捲（`SwarmStyle`）。
- [ ] **作者**：實機看蟲皇的蟲龍捲：蟲的大小與數量、盤旋時蓋不蓋得住人、走路打斷時散得夠不夠快；站著演出時留意有沒有掉幀。
- [x] ~~蟲皇專武重做~~ → 2026-12-31「噬界蟲潮」115／116，取代萬蟲巢（說明見 BLOODLINE §5d）。
- [ ] **作者**：實機看噬界蟲潮（作弊面板給道具 **920**＝夢境版、**115**＝玩家版）：蟲有沒有跟著怪跑、咬死後會不會撲向下一隻、咬不死會不會自己鑽回土裡、隔著牆會不會亂傳；怪很多時留意掉幀。
- [ ] **噬界蟲潮數值與售價待作者定**：玩家版每口 12／耗魔 12／冷卻 1.2／傳 1 次、夢境版每口 35／冷卻 1 都是 AI 起手值；還沒放進商店或抽選池。


## 卍字進場（2026-09-17 加）

- [ ] **未編譯、未實機驗證**（`Flow/LevelEnterManjiController.cs`）。第一次實測請看：
  卍字是不是在畫面上緣附近就開始看得見（起始高度＝角色高 ×7.5，太高就把 `DescendDistMul` 調小）、
  落地那一下有沒有「煞住」的感覺、整段 2.2 秒接場景名 1.73 秒會不會太長。
- [ ] **`BloodFang_*`、`Future_*` 整組沒有 `SceneTip`** → 進那些關卡**不會有卍字進場、也不跳場景名**。
  要有就得照 [SCENE_TIP.md](SCENE_TIP.md) §1 畫一張名字圖再填 `SceneTip`（兩件事同一個開關，見 §0.1）。
- [ ] **佛光光環（`CharacterGlow`／持續武器的 aura）沒有納入「藏主角」的處理**。
  血統特效已經在 G11 一併解決，但武器 aura 走的是 `PlayerController._activeAura`、不讀 `BodyFxVisible`。
  若實測發現「卍字還在天上、地上浮著一圈佛光」，就把它也接上 `PlayerVisibility.IsHidden`。
- [ ] **沒有音效**（同離場卍字與變身演出，專案還沒有音訊系統）。


## 跳躍踐踏型 `LeapSlamBrain` ＋ 狂族皇家衛士（2026-09-18 加）

> 完整說明見 [BOSS_MODULE.md](BOSS_MODULE.md) §9。這裡只記缺口。

- [ ] **未編譯、未實機驗證**（`Behaviors/LeapSlamBrain.cs`、`Combat/LeapSlamImpact.cs`、`Map/GroundCrackFx.cs`、
  `Resources/Shaders/GroundCrack.shader`、`MonsterAnimator` 的 one-shot）。第一次實測請看：
  **跳 5.85 單位（＝三個身高）會不會超出攝影機上緣**（會就把 `LeapSlamBrain.HopHeightInBodies` 調到 2.0~2.5）、
  整段（含落地定格 1 秒）**2.18 秒**會不會太拖、裂痕 0.85 秒延伸得夠不夠慢、
  裂痕在實際地板上讀不讀得出來（太淡優先加寬 `_CrackWidth`，**不要加 alpha**，見 PROBLEMS E11）、
  **裂痕直徑 7 單位會不會反而太大**（改 `LeapSlamBrain.CrackRadiusMul`，只影響視覺）。
- [ ] **⚠ 騰空中的接觸傷害還開著**（2026-09-18 提出、未拍板）：怪的碰撞框跟著抬高 1.5 但框高 1.9，
  所以從玩家頭上飛過時仍可能擦到扣血，會稀釋「閃開落點」的意義。
  要做就是騰空期間關掉 `EnemyContactDamage`、落地再開（傷害全交給 `LeapSlamImpact`）。見 BOSS_MODULE §9.10。
- [ ] **Unity 端還沒做**：`Project Tools → 角色 → 計算影子錨點`（會多算一組 jump，四足/大幅度動作常要手改成 `manual`）、
  `Project Tools → Sync Map Assets`（把 jump 的圖與新版 CSV 帶進 StreamingAssets）、
  把 `monsterSpawn` 出生點的 `monsterId` 填 19 擺進測試地圖。
- [ ] **`LeapDamage`／`LeapRadius` 兩欄留空**（＝接觸傷害 ×2 ＝ 24、半徑 1.6）。作者還沒定案實際數值。
  ⚠ 調的時候記得**實際殺傷 ＝ 半徑 ＋ 目標碰撞框半徑**（玩家約 0.5）。
- [ ] **幀號（`TakeoffFrame`/`LandFrame`/`EndFrame`/`TotalFrames`）是全域 const**：
  第二隻跳躍型怪的 jump 幀序不同就得搬進 CSV（見 §9.9 第 2 步）。
- [ ] **跳躍中仍會依目標翻面**：玩家若在 0.46 秒騰空中繞到另一側，怪會在空中轉身。要修就在 one-shot 期間鎖 flipX，
  但那又會讓「跳完面向錯誤」，先觀察再說。
- [ ] **沒有音效**（同專案其他演出，還沒有音訊系統）。落地那一下是最需要音效的地方之一。


## 近戰追擊 `MeleeChaseBrain`（2026-09-18 加）

> 完整說明見 [BOSS_MODULE.md](BOSS_MODULE.md) §10。

- [ ] **未編譯、未實機驗證**。實測看：0.92 秒一刀會不會太慢、`AttackSlack`(0.25) 會不會讓怪貼得太近才揮。
- [ ] **揮劍期間身體還是會轉向**（`HandleVisuals` 的 flipX 每幀跟著目標跑，動作不會停但人會轉）。
  看起來怪的話要連 flipX 一起在 one-shot 期間鎖住。
- [x] ~~傷害仍是接觸式~~ → 2026-09-18 改走**揮擊命中幀**（第 9 幀開一次 `ImpactDamageArea`），
  並把怪身上的接觸傷害關掉（`DisableContactDamage`）。見 BOSS_MODULE §10.4。
- [ ] **揮擊判定是圓形不是扇形**：圈心已往面向方向偏半個身位，但背後仍有一小塊會被打到。
- [x] ~~`HitFrame = 9` 是全域 const~~ → 2026-09-18 搬進 `MonsterData.csv` 的 `AttackHitFrame` 欄
  （量完三隻發現比例從 33% 到 75%，靠不住）。
- [ ] **一次攻擊只結算一個命中幀**：狼人兵其實是左右兩段連擊（attack 幀 8 與 15），目前只認第一段。
  要連擊得讓 `AttackHitFrame` 可以填多個（例如 `8|15`）。
- [ ] **ID 15／16 的 `AnimFPS` 還是 8**：attack 24~25 張 ⇒ **3 秒才揮一刀**，實測應該會覺得很鈍。
  ⚠ `AnimFPS` 是 idle/walk/attack **共用**的，調快攻擊也會讓走路變快（14 左右是其他狼族怪的值）。
  要只讓攻擊變快而不動走路，得把 `MeleeChaseBrain.AttackFpsMul` 改成從 CSV 讀（目前是全域 1.0）。
- [ ] **沒有「被打斷」的概念**：揮到一半被重擊也會揮完。要做破招得另外接 `HitReactionHandler`。
- [ ] **既有的 `BrainType=Chase` 怪沒有換過來**（吸血鬼兵、狼人兵…）。牠們仍是「舉著劍追人」的舊行為——
  這是刻意的（零風險），要換的話把 CSV 的 `BrainType` 從 `Chase` 改成 `MeleeChase` 即可，一隻一隻試。

## 新手夢境教學的夢境武器（2026-09-23）

- [ ] **數值全是起手值、沒實機打過**：八把都是耗魔 0、小怪一兩下死的方向。進夢境後開武器工坊（`Project Tools → 武器工坊`）載入 60~68 號邊射邊調，調完存回 CSV。
- [ ] **效能要看一眼**：化神期（每把劍命中都燒地）與旱魃（每顆火球落地都燒地）在怪很多時會疊不少「焚地」地面，進廣場大波次時按 **P** 看 PerfHud。
- [ ] **怪物身上的「燃燒狀態」不存在**：現在的「起火」是命中點放一塊燒 3 秒的地面。要真的讓怪身上著火、跟著走，得另做狀態效果系統（作者的候選清單裡也有「狀態效果」）。
- [ ] **之後新增的三階血統要填 `DreamWeaponId`**，留空會空手進夢（有警告）。目前 8 個三階都填了。
- [ ] **焚獄炎杖（ItemTable 69）、血鳴古鐘（70）、魔狼爪（71）是正式道具但耗魔 0**：現在只在夢裡用所以沒關係；哪天要放進抽選池或掉落，先把 `ManaCost` 調回正常值（或另做一把一般版）。被換掉的龍息（武器 62）、血月雙爪（63）、天狼焚爪（64，連同 VfxTable 46）已沒人用，留著備查。沒用到的素材資料夾 `Resources/Weapon/animation/iceWolfSlash/`（冰狼爪改成魔狼爪後）可以刪。
- [ ] **血鳴古鐘穿牆**（`BlockedByEnvironment 0`，為了「一路炸到螢幕外」）：在窄的房間裡會看到爆炸出現在牆裡／牆外。夢境廣場是開闊場地沒問題，之後若拿到一般關卡用，考慮改回 1。
- [x] ~~地獄火柱（VfxTable 48）的 pivot 在圖中央~~ → 2026-12-29 整列與素材移除，改用自製火球串（GROUND_SPIKE §5c）。

## 新手夢境教學的瀕死保護（2026-09-23）

- [ ] **瀕死跳結尾時血球幾乎是空的**：不死保護只保證不死，沒有回血。結尾演出期間畫面下方的紅球會停在很低的位置；覺得難看的話，在 `CheckNearDeath` 跳結尾那一刻補滿血即可。
- [ ] **門檻 20% 是起手值**（`DreamTutorialFlow.NearDeathRatio`）：實測看看是否太早／太晚。

## 特效庫第二批武器（2026-09-24，武器 36~48）

- [ ] **12 張 icon 全是代用圖**（`Resources/Weapon/single/weapon_*.png`，左上角標「代用」；檔名清單見 [EFFECT_WEAPONS.md](EFFECT_WEAPONS.md)〈第二批〉）：作者蓋同名檔即可。500px 的圖會被匯入防呆設成 **Point**，縮到 icon 大小會有鋸齒——換正式圖時比照十字弓把 Filter Mode 改回 Bilinear（霹靂火彈的 icon 同時是子彈圖，也要改）。
- [ ] **全部未編譯未實測、數值是起手值**：傷害／耗魔／`BulletScale`／判定 `Radius` 都是推算的，進武器工坊載入 36~48 邊射邊調。特別要看：無間輪（穿牆＋無限穿透，窄房間會在牆外看到它）、八卦護身印（沿用火焰環繞彈 `FireInterval 0.3` 的「按住一直重放」節奏，耗魔可能偏兇）、飛蝗石（0.15 秒連射）。
- [ ] **沒放進抽選池**：要讓玩家抽得到，在 `BaseWeaponRoll.csv` 加列或走 `unlockRoll` 解鎖。
- [ ] **物品名稱沒走 LanguageTable**：沿用 ItemTable 現有寫法直接填中文（全表目前都是這樣），之後統一做英文版時一起處理。

## 迴旋模式 `Boomerang`（2026-09-30，血滴子）

- [ ] **未編譯未實測**：血滴子（武器 36／配方 73）起手值 速度 20（2026-09-30 作者要求由 10 加快一倍）、每趟 5、4 趟，進武器工坊邊丟邊調。
- [ ] **ItemTable 36 的說明文字過期**：還寫「旋轉鋸盤、撞牆反彈、穿透 3」，作者決定新文案後改。
- [ ] **還沒談的搭配**：分裂／散射、平行、連擊、集氣、追蹤、命中附加（地面特效／子武器／軌跡）目前對迴旋是無效欄。要開放時在 `WeaponModeSpec` 的 Boomerang `.Eff(...)` 加欄，並確認程式真的支援（例：平行的 `LaneBehavior` 與迴旋共用同一個 extraBehavior 工廠插座，兩個要能並存得改成組合工廠；分裂要在 `RecipeEntry.FromFields` 讓 Boomerang 也設 `HasSplit`）。
- [ ] **場上可以同時多把**（沒有「接回來才能再丟」的限制）：作者之前被問到還沒回答，實測後再決定。
- [ ] **怪物不能用迴旋武器**：`MonsterWeaponUser` 只認 Normal（會印 Warning）。`WeaponCastService.FireNormal` 本身已支援，怪物端把 Boomerang 也放行、並傳 `ReturnPoint` 即可。
- [ ] **手感參數寫死在 `BoomerangBehavior`**：淚滴寬＝射程 × 0.5（`WidthRatio`，作者拍板先寫死；繞圈橢圓寬由它推出、射程 5 時約 5.4）、繞圈中心跟隨 0.35 秒（`CenterFollowSeconds`）、保險倍率 2、加 0.5 秒、淡出 0.25 秒；一律順時針（左出、右側掠過）。全程等速（沒有迴旋鏢那種出手快、終點慢的變速）。實測後再決定要不要開成配方欄。
- [ ] **穿牆時背後貼著的怪會晚一點才被打到**：彈道核心 `CircleCast` 每幀只取第一個命中物的既有限制（見 BALLISTICS〈BoomerangBehavior〉），迴旋全程穿牆比較常遇到。

## 血月鬼爪重做（2026-09-30）

- [ ] **2026-10-01 作者實測後撤回刀光外觀**，血月鬼爪改回原本爪痕（VfxTable 22，`AnimFPS 40`、`Scale 4.4`）試看看。下面是留下來沒人用的東西：
  - `Resources/Shaders/MeleeSlash.shader`、`Scripts/Combat/MeleeSlashFx.cs`、WeaponTable `SlashStyle` 欄——留著備用；確定不要就整組刪（`ShootMelee` 的 `slash` 分支與 `PlayModeStaticReset` 那一行一起拿掉）。
  - ~~VfxTable 57 與 `Resources/VfxEffects/BloodClawHit/` 沒人引用，可刪~~ → **不能刪**：2026-12-29 查到誅魔之刃（83／84／908）與太歲彈（93／94／913）的 `HitEffectID` 在用。
- [ ] **位置修正還在**（圓心 `MuzzleWorldPos`、判定看怪的身體／碰撞邊緣，PROBLEMS F32）；作者若要連這個也回到舊版再改回 `transform.position`。
- [ ] **作者這次沒選的打擊感**：頓幀（`HitStop.Play` 現成）、震屏（`MapCameraController.AddShake` 現成）、每刀保證擊退。實測後覺得不夠力再開。
- [ ] **`SlashStyle` 只有 1 種（血月）**：`MeleeSlashFx.ApplyStyle` 加 case 即可換色；做其他近戰武器（火焰爪、冰爪）時再加。
- [ ] **配方 63 血月雙爪／64 天狼焚爪（夢境，沒人用）仍是舊行為**：要用的話填 `SlashStyle`，並把 `HitEffectID` 換成命中特效。
- [ ] **`_claude_tmp/`（專案根目錄）**：這次產預覽圖的暫存資料夾，不在 Assets 裡、不影響遊戲，作者可以直接刪。


## 浮游模式 `Familiar`（2026-10-01，應龍水珠）

- [ ] **未編譯未實測**：應龍水珠（武器／道具 72、配方 86）的起手值全是估的（間隔 1.2、子彈速度 9、2 個本體、本體大小 0.8、轉速 60、耗魔 0.5），進武器工坊邊看邊調。
- [ ] **icon 是暫代**：ItemTable 72 的 `IconPath` 暫用子彈圖 `Weapon/single/weapon_waterorb`；作者之後給正式武器 icon 與飛行物圖，換 `IconPath`／`WeaponSpritePath` 即可（或另開新武器列套 `Mode=Familiar`）。
- [ ] **沒有命中特效**：武器 72 的 `HitEffectID` 留空（沒有現成的水花特效）。
- [x] ~~應龍血統＋應龍水珠會有兩組水球~~ 2026-10-01 已解：應龍的神格環繞層清空，三階特效改由血統附帶的被動武器撐。
- [ ] **手感參數寫死在 `WeaponFamiliar` 元件 Inspector**（全浮游武器共用）：軌道壓扁 0.38、軌道高度 0.05×身高、遠近差 0.25、浮動 0.06、只打畫面內的怪、魔不夠 0.25 秒重試、沒怪 0.1 秒重找。要逐武器不同時再開成 WeaponTable 欄。
- [ ] **怪物不能用浮游武器**：`MonsterWeaponUser` 只認 Normal。
- [ ] **還沒談的**：本體會不會擋子彈／被打、本體本身碰到怪有沒有接觸傷害、要不要「瞄滑鼠方向」的手動模式——作者這次選了純自動，以後要再加。


## 被動武器掛載 `PassiveWeaponIds`（2026-10-01，應龍水珠改護身符）

- [ ] **未編譯未實測**：`PassiveWeaponSet`／多組 `WeaponFamiliar`／`PlayerController` 的 `CanFire`／`CanRunPassive` 全是靜態核對過而已。測試步驟見 [PASSIVE_WEAPON.md](PASSIVE_WEAPON.md) §6。
- [ ] **不同組之間不互相錯開**（只在組內錯開）：護身符＋血統各一組時四顆偶爾會同幀出兩發。要全域錯開得在 `WeaponFamiliar` 加跨組的 `_nextShotAt`。
- [ ] **來源沒接 UI**：「這顆水珠是血統給的／護身符給的」只有 `PassiveWeaponSet.Describe()`，背包 tooltip／裝備欄都沒顯示。
- [ ] 上一節〈浮游模式〉的缺口（起手值估的、沒命中特效、怪物不能用、手感參數在 Inspector）仍然成立；其中「icon 是暫代」已解（道具改成 503 應龍護身符、icon `amulet_waterorb`），「武器／道具 72」現在只剩 WeaponTable 72。


## 飛行模組／血蝠（2026-10-11）

- [ ] **未編譯未實測**：`FlyingBrain`／`BatBrain`／`MonsterAnimator`（Hang）／`MonsterController`（`BrainPoseActive`）／`MapNavGrid`（`IsFlyableWorld`）全是靜態核對。實測前要先 `Project Tools → Sync Map Assets`（血蝠的圖還沒進 StreamingAssets），再在地圖編輯器放 `monsterSpawn` 填 **35**。
- [ ] **血蝠 CSV 全是起手估值**：Scale 0.6、Speed 4、AnimFPS 25、咬 8、俯衝間隔 3、驚醒距離 8；盤旋 1.25 人高、倒吊 1.7 人高寫在 Brain 檔頭。
- [ ] **影子錨點**：血蝠先不要跑「計算影子錨點」（飛行幀量到的腳是翅膀尖），目前全部退回 idle 的錨點；實機若影子偏再手填 `manual`。
- [ ] **碰撞框是坐姿量的**：展翅時翅膀尖打不到。
- [ ] **地面 AOE 打不打得到飛行怪**未決定（碰撞框在空中）。
- [ ] **盤旋不會尋路**：目標在牆後時只會在牆這一側繞。
- [ ] **沒有被擊落演出**。


## 血術士 Blood Warlock／血火咒（2026-10-11）

- [ ] **血火咒 icon 是暫代**：`Resources/Weapon/single/weapon_bloodfirecurse.png` 目前是掌心雷 icon 的複本，作者給正式圖後**直接覆蓋同檔名**即可（ItemTable 不用改）。
- [ ] **血火咒還拿不到**：沒進祭壇抽選池、沒有掉落／劇情來源。要測玩家版可用觸發鏈 `giveItem` 49。
- [ ] **沒有施法特效**（法杖蓄力光、腳下法陣）：武器 49 的 `FireEffectID` 留空。
- [ ] **數值是起手估值**：血術士 HP 25、Speed 2.6、`ReleaseFrame 9`、`AnimFPS 14`；血火咒傷害 4、耗魔 2.5、速度 8、反彈 1 次。
- [ ] **影子錨點**：跑一次 `Project Tools → 角色 → 計算影子錨點`（人形，工具應該算得準）。
- [ ] `_claude_tmp/BloodWarlock_sheets/`（專案根目錄）放著切之前的三張精靈圖原檔，作者確認切得沒問題後可刪。
- [ ] **血族士兵（15）影子錨點還沒算**：跑一次 `Project Tools → 角色 → 計算影子錨點`。


## 菁英血衛士／血霧型 `BloodMistBrain`（2026-10-13）

- [ ] **先重跑 `Project Tools → Sync Map Assets`**：mist 序列圖已刪，`StreamingAssets/MapAssets/catalog.json` 還列著它的幀。
- [ ] **未編譯未實測**：`BloodMistBrain`／`BloodMistVisual`／`MistLayer`／`BloodMist.shader`／`MonsterController`（`SetUntargetable`）全是靜態核對。實測：地圖編輯器放 `monsterSpawn` 填 **37**。
- [ ] **確認 Layer 10 = `Mist` 真的生效**：是直接改 `ProjectSettings/TagManager.asset` 加的；Unity 開著時可能沒重讀，到 Project Settings › Tags and Layers 看一眼（沒有就手動在 User Layer 10 填 `Mist`）。沒有這一層時 Console 會印 `[MistLayer]` warning，霧態會退回「子彈打得到但不扣血」。
- [ ] **數值是起手估值**：HP 60、Scale 1.25（2026-10-13 從 1.5 調小）、AttackScale 1.28、揮刀傷害（ContactDamage）15、Speed 3.2、AnimFPS 14、AttackInterval 0.8；化霧距離 2.5、霧態上限 6 秒、湧出 0.35／吹散 0.30 秒（後幾項在 `BloodMistBrain` 檔頭與 `BloodMistVisual` Inspector）。
- [ ] **血霧（BossAura 紅色版）只看過 numpy 靜態預覽**，還沒在 Unity 看會動的樣子；顏色／濃淡／大小／流速都在 shader Properties 與 `BloodMistVisual` Inspector 可調（BOSS_MODULE §13.4 有對照表）。暗場景（Atmosphere 2／3／9）與亮場景各看一次（VFX_GUIDELINE §5）。
- [ ] **本體淡掉時霧薄處會透出人影**（霧最薄約 45% 不透明）；穿幫的話提高 `_FogMinAlpha`。
- [ ] **骨牢在霧態抓到牠會怎樣沒驗證**（Brain 停住會一直是霧＋無敵）；必要時 CSV `Controllable` 填 0。
- [ ] **影子錨點**：idle／walk／attack 跑一次 `Project Tools → 角色 → 計算影子錨點`。
- [ ] `TempImage/_bloodguard_attack.png`、`_bloodguard_mist.png`（專案根目錄、已 gitignore）是量幀用的拼圖，作者看完可刪。

## 血狂之爭劇本（2026-10-15，T0～T2b 完成、T3 起未動工）

> 規劃文件在 [bloodfang/](bloodfang/README.md)；本節記「刻意不在這批做」的缺口（GAP §7），實測後的新缺口由接手 AI 追加。

- [ ] **跟隨型／引路型 NPC**（`NpcBrain` 加 `lead` 行為：玩家在半徑內才前進、太遠就停下等）：第一輪引路用 Cutscene 演出代替，作者看過效果再決定要不要做。
- [ ] **血狂之爭的劇本道具與正式進關途徑**：ItemTable 沒有「劇本-血狂之爭」（`TargetMapId=17`），邪佛發牌也沒接；目前只能靠 `Project Tools → 測試 → 直接進關卡 → 血狂之爭`。
- [ ] **首領素材與 Brain**：38–41 目前是替身（圖借 19／36、Brain 借 LeapSlam／Archer、立繪借士兵 Talk 圖）；T8 寫新 Brain＋AI 自繪序列圖，產圖素材之後再換。
- [ ] **兩族戰士與追兵的平衡數值**：規劃表裡的間隔／上限／波數全是估值。
- [x] ~~Cutscene 一張圖多段~~ → 2026-10-15 T2b 補上編輯器段落 UI。剩：遊戲端 autoStart 只看第 0 段（本劇本不受影響）。
- [ ] **`MonsterData` 補 `Faction` 的副作用**：17/18/19 填 Werewolf、35/36 填 Vampire 後，在競技場等其他地圖它們與一般 Enemy 怪「刻意互不敵對」（FACTION §2）——若之後要混擺要知道這點。
- [ ] 檔名不一致：編輯器 `BloodFang_InitialScene.dipanmap` 內部 `name` 為 `BloodFang_InitialScene2`，主遊戲 StreamingAssets 同時有 `InitialScene.dipanmap` 與 `InitialScene2.dipanmap`（MapsTable 走 Path 所以不影響，但該清一次）。
- [ ] **`ChoicePanel` 美術暫借**：背板與按鈕借 `ConfirmPopup` 的 `PopupPanelBG`／`LongBtn`，版面常數在檔頭；作者給正式圖再換。
- [ ] **trigger 通用 `next` 欄沒有「選」按鈕**（NPC 的接續有）：`isTriggerRef` 已做好，要的話在 `TriggerType.cs` 的通用欄 `next` 加 `isTriggerRef = true` 即可（沒順手改，免得動到既有行為）。
- [ ] **演出 `camera` 有座標時 zoom 無效**（`MapCameraController` 第 154 行：有焦點就強制 zoom 1）：血狂之爭和談演出因此只平移不推近；要推近得改那一行的優先序（會影響所有演出，先問作者）。
- [ ] **（2026-10-27 作者：「獎勵我再想想，先一樣給藥劑」）** 道謝對話已依血統分成三版（bloodfang/SCRIPT.md §3.4b），但獎勵沒分。
- [ ] **血族玩家走血族線，結局給的是 1 階血族藥劑**（他本來就是血族、一世一次不可逆 ⇒ 喝不了）：照作者口述實作，是否改成給進階藥劑或別的獎勵待作者決定。狂族同理。
- [ ] **同伴首領沒有自己的招式**：AllyBrain 只會貼上去揮（接觸傷害 0）；要有施法／躍擊表演得另寫，或等 T8 頭目 Brain 做好後讓同伴版也能用（需讓 Brain 支援「無殺傷力模式」）。
- [ ] **DramaTable 44／45 舊用途已改**：原「逃向西側／東側」改成「偷襲」，群組 41／42 少一句（ID 68、71 已刪除）。
- [x] ~~迎賓大廳回程的南門／北門進圖時會閃一下~~ → 2026-10-15 劇情圖所有傳送點改成初始停用、由劇情開門，已不會閃。

## 夏綠蒂公爵（2026-10-26，程式完成、⏳ 未編譯未實測）

> 設計與調參見 [BOSS_MODULE.md](BOSS_MODULE.md) §14。

- [ ] **先跑 `Project Tools → Sync Map Assets`**（新資料夾 `jumpStart／jumpLanding` 與 CSV 進 StreamingAssets），再跑 **`Project Tools → 角色 → 計算影子錨點`**（會多算 jumpStart／jumpLanding 兩組）。
- [ ] **未編譯**：`DukeCharlotteBrain` 新檔、`MonsterAnimator`／`MonsterSpriteLibrary`／`LeapSlamBrain`／`MonsterWeaponUser`／`MonsterController` 都只做過語法檢查與逐行對 API。
- [ ] **還沒放進任何地圖**：地圖編輯器放 `monsterSpawn` 填 **44** 實測。
- [x] ~~血球外觀待作者選~~ → 2026-10-26 選 B（`pj3_magic_orb` 紅 → `bloodMagicOrb`）。大小（`BulletScale 12`／判定半徑 0.55，2026-10-26 放大一倍）與動畫節奏（`AnimFPS 20`，32 幀＝1.6 秒一輪、球會脹縮）待實測。
- [x] ~~要不要取代 39／41「血族首領・緋夜」的替身~~ → 2026-10-26 已取代（含 42 同伴、和談演員、對話），見 BOSS_MODULE §14.8。
- [ ] **大絕血球（配方 89）反彈 2 次待實測**：分裂出的 8 顆是否真的繼承母彈的反彈設定。
- [ ] **同伴版（42）貼近敵人會循環旋轉**（Chase 不接管攻擊姿勢）：看起來像在放大絕的話，同伴列要另外處理。
- [ ] **血狂之爭的首領戰數值**：39／41 沿用原本 HP 200／120，但行為換成公爵（會跳、會放大絕），難度要重新看。
- [ ] **8 顆沒有一顆正對玩家**（以朝目標為軸對稱）；要的話得讓 `MonsterWeaponUser.TryUse` 吃角度偏移。
- [ ] **實測重點**：① 跳出畫面＋切頭幀有沒有穿幫（地圖邊緣鏡頭被夾住時也看一次）；② 砸落 0.12 秒會不會像瞬移；③ 大絕撞牆反彈在家具多的房間會不會卡在角落來回抖；④ 落地踐踏 2.2 半徑是否太大。
- [ ] **數值全是起手估值**：HP 400、Speed 1.6、Scale 2、AnimFPS 14、接觸 12、血球 6／顆、速度 6、`LeapRadius` 1.1。
- [ ] **鏡頭不是正交時**（目前全專案都是正交）切頭保護不作用（`CutFloorHeight` 回 0）。
- [ ] `DisplayName` 直接寫中文（同 MonsterData 既有慣例，未走 LanguageTable）。
- [x] ~~夏綠蒂對話立繪大小~~ → 2026-10-26 作者確認 `LeftScale 1.3`／`LeftOffsetY −150`，已同步到血狂之爭 18 句。
- [x] ~~`PortraitTable.csv` 沒接線~~ → 2026-10-26 MainScene 已接上；DramaTalkTable 逐句微調欄刪除、夏綠蒂三張搬進來。
- [ ] **PortraitTable 原有列接線後的實機確認**：邪佛（→1.3／0／−130）與榕樹妖兩張（→1.1／−10）已依作者 2026-10-26 實機回饋調整；剩 `redBridalGown_angry`、`Girl_Fear／Girl_Smile`（各往下 50）還沒看，太低就刪掉那幾列。

## 17 聖子・艾爾文（2026-10-27，程式完成、⏳ 未編譯未實測）

> 設計與調參見 [BOSS_MODULE.md](BOSS_MODULE.md) §16。

- [ ] **先跑 `Project Tools → Sync Map Assets`**（新怪資料夾、新 CSV 列進 StreamingAssets），再跑 **`Project Tools → 角色 → 計算影子錨點`**。
- [ ] **未編譯**：`HolyPrinceElvinBrain` 新檔、`MonsterAnimator`／`MonsterSpriteLibrary`／`MapSpriteLoader`／`MonsterWeaponUser`／`MonsterController`／`CombatSystem`／`BulletInstance` 都只做過語法解析與逐行對 API。
- [ ] **競技場實測**：`Future_Arena` 的怪物出生點現在是**夢境教學小兵** `30|31|32|33`（2026-12-28，一波 3 隻、每 5 秒、上限 9），要測艾爾文把 `monsterId` 改成 **45**、`maxAlive` 改成 1。
- [ ] **資料夾名有 en dash「–」**（`17th Holy Prince – Elvin`）：CSV 與演員都照抄了，理論上沒問題；若 Sync 後載不到圖（`[MonsterAnimator] 找不到任何動作圖`），先懷疑這個字元，改成純 ASCII 資料夾名最穩。
- [ ] **2026-10-27 第一輪實測回饋已改（⏳ 待再測）**：出手往前跳＋變大（`AttackOffsetX 27`／`AttackScale 0.92`，G18）、大絕改固定 6 道 30°、閃避改第 1 幀起虛體＋子彈穿過。`AttackOffsetX` 是量軀幹得到的估值，還是覺得會跳就微調（±幾 px）。
- [ ] **2026-10-27 第二輪回饋已改（⏳ 待再測）**：收劍浮起來（`AttackFootLock 1`）、衝擊波判定半徑 1.25→0.6（F41）。0.6 是「行進線左右 1.1」的估值，太好躲就往 0.8 調。
- [ ] **實測重點**：① slash 跳起來那 50px 看起來夠不夠「跳」（不夠可在 Brain 加程式抬升）；② 衝擊波是否貼地、±25° 斜射的兩道傾斜好不好看；③ 判定圓（pivot 0.68、半徑 1.25）和看到的衝擊波是否對得上；④ 子彈預判的時機——閃得太早／太晚調 `PredictWindow`；⑤ 大絕 5 波 × 最多 7 道的密度會不會太滿或太稀。
- [x] ~~頭像沿用狂族兵~~ → 2026-10-27 換成 `Elvin_*`（MonsterData 38／40／43／45＋劇情對話）。
- [ ] **待補立繪**（作者會補，檔名照這個放進 `Modules/BloodFang/Talk/`，再跑 Sync Map Assets）：`Elvin_weak.png`（中毒、敗北）、`Elvin_sad.png`（道歉、拒選時的「對不起」）、`Duke_Charlotte_fear.png`（敗北、認出該隱）。沒補之前那幾句不顯示頭像。新立繪的大小在 PortraitTable 調。
- [x] ~~台詞內容沒改~~ → 2026-10-27 依角色個性重寫（戰鬥喊話＋和談前後全部劇情對話＋引路泡泡），見 bloodfang/SCRIPT.md §6。
- [ ] **同伴版 43**：只換外觀（`CompanionBrain` 近戰），沒有跳劈／閃避。
- [ ] **閃避也會被同伴的攻擊觸發**（受擊攔截不看來源）：血族線夏綠蒂同伴打他會消耗他的閃避冷卻。要的話讓 `CombatSystem` 多帶一個「這一下的來源」給攔截判斷。
- [ ] **擊退參數用了夏綠蒂調過的 40／8**（嘯月原本 10／50，作者對夏綠蒂回報過「太容易被擊退」）。
- [ ] **跳劈與大絕期間轉向**：`HandleVisuals` 每幀照玩家翻面，劈到一半玩家繞到背後，人會轉身但衝擊波方向已在放波那一幀定了（同 §10.5 的已知限制）。
- [ ] **數值全是起手估值**：HP 300、Scale 1（原 2.1，作者嫌太大）、Speed 3.2、近戰 12、衝擊波 10／道、速度 5、`BulletScale 10`、AnimFPS 14。
- [ ] 舊的 `Wolf Royal Guard` 首領／同伴列不再被血狂之爭使用（19 狂族皇家衛士仍是一般怪）；`LeapSlamBrain` 保留。

## 劇情「角色介紹」intro（2026-10-28，程式完成、⏳ 未編譯未實測）

> 設計見 [CUTSCENE_DIRECTOR.md](CUTSCENE_DIRECTOR.md) §10。

- [ ] **未編譯**：兩個專案都要編譯——主遊戲（`CharacterIntroPanel` 新檔、`CutsceneDirector`／`CutsceneActor`／`CutsceneModel`）、地圖編輯器（`LanguageRefTable`／`PortraitThumbs` 新檔、`EditorUI`／`CutsceneData`／`CutscenePreview`）。只做過語法剖析與逐行對 API。
- [ ] **要 Sync Map Assets**：改了 `BloodFang_MainLobby.dipanmap`（和談 `talk` 段插入兩個 intro）。
- [ ] **新字型**：`Resources/Fonts/NotoSerifTC/` 兩個 TTF 各約 9MB，Unity 第一次匯入會久一點；匯入設定用預設（Dynamic）即可。
- [x] ~~版面首版待作者看~~ → 2026-10-28 作者實機：版面「挺棒的」，艾爾文大小正好；只回報夏綠蒂太小、黑幕不夠黑（已改，見下兩條）。版面常數全在 `CharacterIntroPanel.cs` 檔頭。
- [ ] **夏綠蒂寬幅立繪（2026-10-28 重製）**：介紹面板改成跟艾爾文同高 1040、外側最多 4 成超出畫面（作者實機後要求同比例）。切太多就把 `PortraitMaxOffscreen` 調小（人會跟著縮）。對話裡改用 `PortraitTable` 0.9，見 PROBLEMS **E43**。
- [ ] **介紹黑幕**：`BackdropBrightness` 0.17（≈α 0.98）待作者實機確認文字是否夠清楚。
- [ ] **鏡頭對準點**：npc 演員取畫布中心，兩位首領縮放很大（2.95／3.37），偏了就填鏡頭偏移。
- [ ] **`validate_map.py` 還不認得 `intro`**：這次另用一次性腳本確認過 3026–3031 與兩張立繪都存在。要不要把 intro 的檢查（語言表 id、立繪檔、`portraitSide`）正式加進 validate_map.py／dipan.py，待作者決定。
- [ ] **英文欄**：3026–3031 附了英文初稿，`Spaced()` 對英文不加字距；英文名字較長時會自動縮字。

## 頭上對話框改版＋三種形狀（2026-10-28，主遊戲已編譯、方形已實機顯示；圓形／尖刺與編輯器端 ⏳ 未確認）

> 設計見 [MONSTER_SPEECH.md](MONSTER_SPEECH.md)〈三種形狀〉。

- [x] ~~主遊戲未編譯~~ → 2026-10-28 晚編譯通過、實機看到方形白底黑框（外框不顯示的坑見 PROBLEMS **E44**）。
- [ ] **地圖編輯器端未確認編譯**（以下原文保留）：主遊戲（`SpeechBubbleGraphic` 新檔、`MonsterSpeechPanel`、`MonsterSpawner`、`CutsceneModel`／`CutsceneDirector`）與地圖編輯器（`CutsceneData`、`EditorUI`、`CutscenePreview`）都要編譯。只做過語法剖析；外形幾何另用 Python 逐行移植合成驗證過。不用 Sync（MonsterData.csv 直接載入）。
- [ ] **外觀作者還不太滿意，之後再調**（2026-10-28 實機看過方形後；具體哪裡不滿意待作者說）。
- [ ] **實測重點**（方形已看過，**圓形／尖刺還沒在實機看過**）：① 34 級夠不夠大（`FontSize`、`MaxTextWidth`）；② 線條邊緣有沒有鋸齒／尖刺尖端的框線有沒有破（`SpeechBubbleGraphic` 的 `AA`、`MiterLimit`）；③ 單行台詞的圓形／尖刺會偏扁長，看會不會太寬；④ 腳下模式尾巴朝上是否正確；⑤ 怪物台詞的標記分類是否符合作者想像（CSV 直接改）。
- [ ] **可以刪的舊素材**（程式已不用）：`Resources/UI/InGame/InGame_TalkBg1/2.png`、`Resources/UI/SpeechBubble/*.png`（第一版九宮格）。`tools/ui/speech_bubble/*.svg` 留作設計稿或一起刪。
- [ ] **加分項目未做**（作者 2026-10-28 先不做）：尖刺出現時輕微震動／彈出、圓形較柔和的淡入。

## 臨時包移除／劇本消耗／血球（2026-11-06，程式完成、⏳ 未編譯未實測）

> 規格見 [RUN_PROGRESS.md](RUN_PROGRESS.md) §6／§9／§10。

- [ ] **未編譯**：`RunProgress`、`MapManager`、`GameFlowManager`、`InteractionManager`、`MonsterController`、`SettingsPanel` 改動，新檔 `Combat/BloodOrb.cs`、`Flow/QuitGuard.cs`；`LanguageTable.csv` 加 7001／7002。
- [ ] **實測重點**：① 紅嫁衣撿東西後打開背包立刻看得到、死亡回廣場東西還在；② 在傳送門放上劇本按開啟後，劇本 104 立刻從背包消失（關掉面板沒按開啟則退回背包）；③ 劇本中設定面板兩顆鈕的警告文案；④ **打包版**按視窗 X 會跳確認、取消後遊戲繼續；⑤ 血球外觀（大小 0.55、半透明程度——Linear 色彩空間下 alpha 觀感可能跟預期差一倍，見 PROBLEMS **E11**）、滿血滿魔碰到不吸、有損耗碰到回 20%、換房間回來還在。
- [ ] **血球外觀待定**：先用程序生成看效果，作者之後決定續調或給美術圖（放 `Resources/Pickups/BloodOrb.png`）。吸收時目前沒有回復數字。
- [ ] **結算畫面獎勵區**：現在一律顯示「無」。作者之後會加正式的過關獎勵，屆時把獎勵清單傳給 `ResultPanel.Show(..., rewards)`；要不要連「無」字一起藏起來也到時一起定。
- [ ] **邪佛關卡倒數（作者口述 2026-11-06，未動工）**：邪佛顯示剩餘關卡數（例：初始 7 關）；玩家進了劇本，**不管通關、死亡或中途跑掉都扣一關**（「沒玩完就算中途放棄，關卡數無條件 +1」）；回到邪佛面前時重新派發下一輪任務。
  - 掛點：扣關直接掛在劇本消耗那一刻（`ScriptsPanel.OnStartPressed` 按下開門），不必另外判斷是否中途放棄。
  - 要存檔欄位（剩餘關卡數）＋邪佛倒數 UI；「重新派發」就是 [SELECT_SCRIPT.md](SELECT_SCRIPT.md) §4 的 3新+1舊 發牌，前置缺口同那邊。
  - **屆時要拿掉的暫時行為**：`Main_Square` 邪佛對話目前在「第 1 周目、0 通關、身上沒有 104」時會重發紅嫁衣（否則死了沒關可進）；這也讓「劇本已消耗，離開後就無法再進入」的警告文案暫時跟實際不符，且可反覆進出紅嫁衣撿東西。
- [x] ~~**開門後、還沒走進傳送門的空窗**~~ → 2026-11-06 已修（作者同意照建議）：`ScriptsPanel` 開門時寫 `關卡:scriptPortalOpened`、`Main_Square` 邪佛對話加 `requireFlag=!關卡:scriptPortalOpened`、`QuitGuard.InScript` 把它算進劇本中。**要 Sync Map Assets**。原文：劇本按開門就消耗了，但玩家還在廣場。① 這時走回邪佛面前（`邪佛全貌` camZone → `邪佛對話`，條件第 1 周目／0 通關／身上沒有 104）**會再拿到一張紅嫁衣**；② 這時離開遊戲**不會跳警告**（`QuitGuard.InScript` 只看是否已在關卡內），重開後門已關、劇本已沒（第 1 周目會被邪佛重發，所以不會卡死）。可能的修法：傳送門開門時記一顆「關卡單次」旗標（跨 module 就清），邪佛對話加 `!該旗標` 條件、`QuitGuard` 也把它算進「劇本中」。
- [ ] **清場血球（2026-11-06 追加，⏳ 未編譯未實測）**：新檔 `Combat/MapClearReward.cs`。實測：紅嫁衣每張有怪的圖（客廳、廚房、庭院、客廳二、神明廳、兩個 Boss 房）打完最後一隻當下掉 1~2 顆；換圖回來不再掉第二次；F8 疊層顯示「已清場」。之後佈置血狂之爭波次房時，確認最後一波打完才掉（中間不提早掉）。
- [ ] **陣營怪不掉寶也不觸發清場血球**：死亡掉寶只對 `Faction=Enemy` 的怪（既有規則）；狼人／吸血鬼陣營的怪死了不掉寶、不算清場資格。血狂之爭的波次房若用陣營怪，要決定是否放寬。
- [ ] **血球掉落動畫（2026-11-06，⏳ 未編譯未實測）**：看拋物線高度（`DropArcHeight` 1.6）、速度（`DropFlightTime` 0.5）、光環大小是否好看；確認飛行中站在落點碰不到、落定後才回血；殘影／光暈在 Linear 色彩空間下會不會太淡或太重（PROBLEMS **E11**）。

## 血狂之爭劇本道具／場景名（2026-11-07，⏳ 未實測）

> 見 [SCENE_TIP.md](SCENE_TIP.md) §5、[SELECT_SCRIPT.md](SELECT_SCRIPT.md) §2。

- [x] **邪佛發牌作弊要改回**（2026-11-13 已改回 `104`：MapEditor 原檔＋GameAssets＋StreamingAssets 三份）：`DipanProj_MapEditor/Maps/Main/Main_Square.dipanmap` 的 `讓玩家選擇劇本` `scriptIds` 目前 `104|105`，作者看完排版後改回 `104`（新手第一次只給紅嫁衣）→ Sync Map Assets。
- [ ] **道具 105 的 `TipLore`（風味文字）留空**：作者沒給文案，不自行代填（紅嫁衣是「一夜之間，風雲變色」）。
- [ ] **道具名稱／說明的英文版**：ItemTable 全表仍只吃中文（同上方「物品名稱沒走 LanguageTable」），之後統一做英文時一起處理。
- [ ] **icon 匯入 Max Size**：`Script_BloodFang.png` 的 .meta 是 2048（規則值 256、紅嫁衣 128），功能無影響；跑 `Project Tools → 素材 → UI 貼圖設定：套用建議值` 即可。
- [ ] **結算畫面關卡名只有中文**：`GameFlowManager.ModuleDisplayNames` 寫死中文（紅嫁衣也一樣），未接英文。
- [ ] **實測重點**：① 從廣場進血狂之爭有卍字→「血狂之爭」字樣，房間互跳不重播；② 起始圖 17 若有進場自動劇情，應在名字淡出後才開演；③ 選劇本面板兩卡並排版面；④ 背包裡 105 的 icon／名稱／提示；⑤ 105 放進傳送門能開往血狂之爭。

## 演出演員影子（2026-11-07，✅ 作者實測 OK）

> 見 [PROBLEMS.md](PROBLEMS.md) **E46**。

- [x] ~~未編譯~~ → 2026-11-07 作者編譯並實測：艾爾文、血族士兵、狼人、管家演員有影子，血蝠沒有。
- [x] ~~**管家影子錨點過期**~~：作者已跑工具，idle 重算了（16→21）；walk 因張數沒變（12）被跳過、仍是舊 512 畫布值 ⇒ 2026-11-07 已刪掉該列。
- [x] ~~再跑一次錨點工具補回管家 walk~~ → 作者回報管家走路影子正常。
- [ ] **錨點工具不看畫布尺寸**：`Editor/ShadowAnchorTool.cs` 只用幀數判斷換過圖（`framesChanged`），換圖但張數相同就不重算。可改成「幀數或 CanvasW/H 變了」都重算（待作者決定要不要改）。
- [ ] **實測重點**：① 迎賓大廳演出的夏綠蒂、管家腳下有影子；② 演員 despawn（退場）後地上不留影子；③ `spawnAtStart=false` 的演員登場前看不到影子、登場後才出現；④ 血蝠演員維持沒影子；⑤ `exit_vampire`／`exit_werewolf`（勾了 flying 的地面角色）的夏綠蒂、艾爾文有影子。
- [ ] **飛行演員的地面影子（未做）**：要替演員加「離地高度」（`IAirborneVisual`）才能讓影子留在地面，有需要再做。

## 萬魂血統（2026-11-09，⏳ 未在 Unity 實測）

> 見 [BLOODLINE.md](BLOODLINE.md) §8、[PROGRESS.md](PROGRESS.md) 2026-11-09 條。

- [ ] **先跑 `Project Tools → Sync Map Assets`**，否則新立繪與暫代序列圖都載不到（角色只剩影子）。
- [ ] **正式序列圖**：作者用 AutoSprite 以 `TempImage/bloodline_Netherborn/out/{Warden,ZhongKui,Fengdu}_base_1024.png` 產圖，整個覆蓋 `GameAssets/Main/Characters/SequenceImage/Soulborn/<血統>/`（目前是龍奴／尼德霍格／該隱的暫代圖）→ 再跑 Sync Map Assets。
- [ ] **換完正式圖後重算影子**：先刪 `ShadowAnchorTable.csv` 裡 `characters/soulborn/*` 那 12 列（暫代複製值），再跑「計算影子錨點」。⚠ 工具只用幀數判斷換圖，不刪的話幀數相同就不會重算（見本檔〈演出演員影子〉的同一個坑）。
- [ ] **`WalkSpeed`／五屬性**：全是佔位，實機調。（`BodyScale` 已定：鬼差 1、鍾馗 1.7、酆都 1.3，2026-11-09 作者指定；⏳ 未實測體型放大後的影子與碰撞）
- [ ] **神格特效（第三階酆都）＝身後黑霧＋凝結骷髏（`MistStyle`=SoulSkull，2026-11-09 寫好，⏳ 未編譯未實測）**：見 BLOODLINE §5b〈`MistStyle`：身後黑霧〉。實測重點：① 能編譯、Console 沒有「找不到 shader／貼圖」警告；② 霧有沒有從輪廓冒出來而不是蓋住角色；③ 霧在各地圖地板上讀不讀得出來（太紫／太淡調 shader 的 `_RimAmount`／`_GlowColor`）；④ 骷髏約每 4～7 秒一顆、左右輪流、形狀不變形；⑤ 開背包暫停時霧與骷髏都凍住；⑥ 倒下／變身演出時整層隱藏。⏳ 正式序列圖到了要重對 `SkullUv`／`WidthFactor`（目前是用該隱對的）。
- [x] ~~`DreamTutorialFlow.DebugForceBloodlineId` 寫死 92（酆都）~~：2026-11-09 測完已改回 0（隨機）。
- [ ] **酆都夢境台詞**（2026-11-09 加，⏳ 未實測）：drama 83／TalkGroup 80／DramaTalk 225 → `lang:1013`「在夢中，我是幽冥之主，一聲令下，千萬冤魂便隨著我出巡」（英文已附，作者可改）。表A 新欄 `DreamDramaId` 只填萬魂＝83。
- [ ] **酆都專屬夢境武器＝萬魂鬼手 77（2026-11-09 第二版，⏳ 未編譯未實測）**：配方 92（2 波×5 顆、前方 100°、速度 4.5、飄移 35°、只追 5 格內並分散挑目標、追蹤 200、穿透 3、穿牆、飛 4.5 秒）；改了彈道套件（`WanderBehavior` 新檔、`HomingBehavior` 分散模式）。要確認：能編譯、其他追蹤武器（萬劍歸宗、引魂幡、焚獄炎杖…）手感不變（它們沒填 `HomingRadius`＝50＝舊行為）。第三版（同日）：追蹤改只找目標層（修掉「穿牆配方會追牆」的舊 bug，**焚獄炎杖、血鳴古鐘這類穿牆＋追蹤的武器手感可能跟著變好**，要看一下）、咬穿 0.5 秒後可再咬同一隻、拿掉命中特效。實測：夢境抽到酆都能不能用、鬼頭會不會太慢追不到／太密、灰黑鬼頭在暗地板上看不看得清楚（看不清就把 `soulGhostSkull` 換成素材庫其他顏色）、icon 在背包格裡的辨識度。
- [ ] **鍾馗立繪已重繪（2026-11-09，以作者產的母版為準）**：要再跑一次 Sync Map Assets 才會生效；實機看對話與血統揭示面板。（原本想把圖在畫布裡下移 100px 對齊眼線——**無效**：TalkPanel 是量不透明內容框對齊的，圖在畫布裡怎麼移都一樣；要改位置只能填 PortraitTable。）
- [ ] **萬魂三階立繪的 PortraitTable 18 列（2026-11-09）**：三階全部照〈頂端 975 規則〉：鬼差／酆都 `Scale 1.15／OffsetY −139`、鍾馗 `1.35／−255／OuterToScreen 1`（作者 2026-11-09 同意統一）。⏳ 實機確認。原本：鬼差／酆都 `OffsetY -90`（作者嫌頭頂到畫面最上面）、鍾馗 `Scale 1.35／OffsetY -270／OuterToScreen 1`（要放大有威猛感）。⏳ 實機看過再微調，數字都在 PortraitTable.csv 表尾。
- [ ] **立繪偏差待作者實機確認**：鬼差頭身偏修長（頭高約 235px，規範 300，臉會比別人小）；鍾馗刀尖碰畫布頂、angry／fear／hurt 左右較寬（最寬 6～1021）；酆都頭高約 250、左右 35～920。程式用內容框排版，實機看了再決定要不要重畫或在 PortraitTable 補。
- [ ] **鍾馗攻擊動畫倍率 `AttackAnimSpeed`=0.6**（⏳ 未編譯未實測）：實機看劈砍節奏，太慢／太快直接改表B 91 那格。⚠ **2026-12-07 出手幀制後只管收手**（見〈玩家攻擊動畫改成「出手幀」制〉節），下面兩句是舊情況。⚠ 0.6 是在「只播得到 3 格」時調的；2026-11-10 改成 `AttackFrameRange 5-17`（13 格）後，0.6 倍＝每次約 1.8 秒，可能要調回 1（約 1.1 秒）。
- [ ] **直達藥劑 3091／3092 沒進任何池**（同其他系列的既有缺口）。
- [x] ~~第 10 個系列的藥劑編號會撞 310~~ → 2026-11-10 全面改號：系列藥劑 ID＝`3000 + 血統 Id`（舊 29 瓶一併搬遷）（見 BLOODLINE §3）。
- [x] ~~新增血統流程的完整 SOP＋AI 產圖經驗~~ → 2026-11-10 寫進 [CHATGPT_IMAGE_WORKFLOW.md](CHATGPT_IMAGE_WORKFLOW.md) §7（產圖部分；序列圖由作者 AutoSprite 做，不在 AI 流程內）。

## 既有台詞盤查：主角性別稱呼（2026-11-10）

- [ ] 青丘系列第三階「九尾天狐」是第一個女性血統，作者定下規則：主角台詞不分性別（見 [DRAMA.md](DRAMA.md)〈主角台詞不分性別〉）。2026-11-10 之前的台詞（DramaTalkTable、LanguageTable、MonsterData 怪物台詞、NPC）還沒盤查，可能有對主角使用他／她、小夥子、姑娘等稱呼。作者尚未要求盤查，等交辦再做。

## 青丘血統（2026-11-10，⏳ 未在 Unity 實測）

> 見 [BLOODLINE.md](BLOODLINE.md) §8、[PROGRESS.md](PROGRESS.md) 2026-11-10 條。

- [ ] **先跑 `Project Tools → Sync Map Assets`**（立繪、饕餮 dead 有更新）。
- [ ] **正式序列圖**：作者以 `TempImage/bloodline_Qingqiuborn/out/{SpiritFox,MysticFox,NineTailedCelestialFox}_base_1024.png` 用 AutoSprite 產圖，整個覆蓋 `SequenceImage/Qingqiuborn/<血統>/`（目前暫代＝靈根三階）→ 刪 `ShadowAnchorTable` 的 `characters/qingqiuborn/*` 12 列 → 跑「計算影子錨點」→ 再 Sync。
- [x] ~~九尾天狐影子對不準~~ → 2026-11-10 idle／walk／attack 三列手填 manual（X +2、Y 69、寬 60；auto 被尾巴拉到 −20.5）。⏳ 實機確認。
- [ ] **還要作者跑一次「計算影子錨點」**：靈狐 idle、玄狐 attack 兩列暫代已刪（正式圖幀數剛好與暫代相同，工具沒重算），跑一次就會補回正確的 auto 值。
- [ ] **立繪實機確認**（happy～hurt 已換 GPT 版）：PortraitTable 起手值（靈狐／玄狐 1.15／−139、九尾天狐 1.2／−180／OuterToScreen 1）；玄狐 cry 頂端比其他張低 60px、玄狐 angry 法器超過右界到 x=966，實機看會不會大小或位置跳動，跳就單張補 PortraitTable 或重畫。
- [ ] **九尾天狐專屬夢境武器**（幻術／分身／狐火），目前 `DreamWeaponId` 暫借焚獄炎杖 69。神格特效也還沒指派。
- [ ] `BodyScale` 已定（靈狐 1.1／玄狐 1.4／九尾天狐 1.5，作者 2026-11-10）；玄狐 `AttackAnimSpeed` 0.7（⏳ 實測快慢）；`WalkSpeed`（留空）、五屬性（佔位）待定。
- [ ] **血統揭示面板的寬體型立繪**（2026-11-10 改 `BloodlineIntroPanel.LayoutPortrait`，⏳ 未編譯未實測）：喝到九尾天狐，看人物大小是否與其他血統一致、左右裁切（`PortraitClipLeft/Right` 0.225／0.80 對齊內框、柔邊 28px）的位置好不好看、溶解剝落時裁切有沒有正常、標題有沒有被壓到。
- [ ] 直達藥劑 3101／3102 沒進任何池（同其他系列）。
- [ ] 萬魂的鬼差是照錯的參考圖（靈根鍊氣期）畫的，像的不是主角——作者決定要不要重畫（2026-11-10 發現）。


## 經驗值（未來，2026-11-10 作者交代先記下）

- [ ] 遊戲目前沒有經驗值。**未來若加經驗值：出生點勾了「不掉落」（`noLoot`）的怪不能給經驗**——它們是「殺不完、用來逼玩家離開」的無限湧怪（血狂之爭和談大廳 `湧怪-*`），給經驗就變成刷經驗點。判斷點同掉寶：`MonsterController.DropsLoot`（noLoot ⇒ false），經驗值的發放請一起掛在這個判斷底下。

## 天使血統（2026-11-11，⏳ 未在 Unity 實測）

> 見 [BLOODLINE.md](BLOODLINE.md) §8、[PROGRESS.md](PROGRESS.md) 2026-11-11 條。

- [ ] **先跑 `Project Tools → Sync Map Assets`**，否則新立繪與暫代序列圖載不到。
- [ ] **正式序列圖**：作者以 `TempImage/bloodline_Angelborn/out/{Oracle,Angel,Lucifer}_base_1024.png` 用 AutoSprite 產圖，整個覆蓋 `SequenceImage/Angelborn/<血統>/`（暫代＝靈根築基期／血伯爵／該隱）→ 刪 `ShadowAnchorTable` 的 `characters/angelborn/*` 12 列 → 跑「計算影子錨點」→ 再 Sync。⚠ 三張角色圖的長兵器／布擺伸進腳底帶（神諭者杖尾 y≈850、戰天使劍尖 y≈840），影子 auto 可能被拉偏，要用 manual 補。
- [ ] **立繪實機確認**：戰天使、路西法寬體型（1.2／−180／OuterToScreen 1 起手）——戰天使母版畫得偏大（只到膝蓋、兜帽頂 y≈90），翅膀都碰到左右界附近；喝藥揭示面板看大小與左右裁切。神諭者 1.15／−139。
- [ ] **路西法之怒（`Mode=Sweep`，武器 78／配方 93）⏳ 未編譯未實測**：Unity 編譯過（新檔 `Scripts/Weapon/SweepStrike.cs`）→ 夢境教學選天使系列實機看：光束源點高度（1.8 身高）、掃描速度 12、間距 1.2、延遲 0.3、爆炸半徑 1、傷害 8、紅光束粗細 0.25 是否好看；按住時是否真的要等最後一顆爆炸播完才發下一發；撞牆是否停。
  - [x] 爆炸特效：作者挑 `Explosions/stylized_explosion_003` 紅色 → VfxTable **60**（14 張／15fps；作者看過後定 `Scale` 4、`AreaRadius` 2）。
  - [ ] 武器工坊：確認「掃射」模式與 4 個新欄出現、Play 中試射正常。
  - [ ] 之後可考慮：其他光束外觀、首領用掃射（`MonsterWeaponUser` 已接好，填 WeaponId=78 或新武器即可）。
- [ ] 道具 78 路西法之怒（長劍）目前沒進任何掉落／商店／抽卡池，只能作弊面板給；要不要放、放哪由作者決定。
- [ ] 路西法神格特效（六翼緩慢開合、黑白能量流）未指派。
- [ ] `BodyScale`（三階全 1；路西法角色圖比規格小 ~9%，可能要放大）、`WalkSpeed`（留空）、五屬性（佔位）待實機定。
- [ ] 直達藥劑 3111／3112 沒進任何池（同其他系列）。
- [ ] 新工具 `cutout_magenta_keep.py`／`defringe.py`／`fill_small_holes.py`／`fit_manual.py`／`do_portrait.sh` 在 `TempImage/`（gitignore）——要不要搬進 repo（例 `Tools/ai_image/`）作者決定。

## 暴食血統（2026-11-12，⏳ 未在 Unity 實測）

> 見 [BLOODLINE.md](BLOODLINE.md) §8、[PROGRESS.md](PROGRESS.md) 2026-11-12 條。

- [ ] **先跑 `Project Tools → Sync Map Assets`**，否則新立繪與暫代序列圖載不到。
- [x] **正式序列圖**（作者 2026-11-12 15:06 commit `5a693a30`）。饕餮 dead 比 idle 大 26.6% → 25 張以腳底為中心縮 0.79 倍＋下移 3px（PROBLEMS **G23**，原檔備份在 `TempImage/bloodline_Gluttonborn/backup_dead_Taotie/`）；餓鬼／年 dead 只差 2～3%、腳底差 0～1px，不動。
- [x] **立繪負面表情**（2026-11-12）：GPT 一律拒絕 → 作者改請其他 AI 畫（`DipanProj_Main/封存 (1)/`，JPEG、1.645 倍、純黑底）；AI 用 `tools/cutout_black.py`（四邊 flood fill 純黑 T=14＋邊緣 2px 半透明）去背、預乘縮回原尺寸、清碎塊，**happy／angry／cry／fear／hurt 15 張全換成他的版本**（作者選），normal 維持 GPT 版。⚠ 餓鬼、年的 angry 帶暗紅煙霧特效，去背後是硬邊暗紅色塊，作者選照用；舊版留 `portrait/before_other_ai/`。
- [ ] **立繪實機確認**：年寬體型（1.2／−180／OuterToScreen 1 起手；2026-11-12 下午重做的新版母版頂端 y≈5，骨冠比規格 27 高）；餓鬼母版人物偏小（頭頂 y≈236）、饕餮 1.15／−139；饕餮 happy 抬手伸到 x≈980（超過右界 880），看對話框會不會因此偏左。
- [x] ~~`DreamTutorialFlow.DebugForceBloodlineId` 暫時寫死 122（饕餮）~~：2026-11-12 作者測完饕餮印，已改回 0（隨機）。
- [ ] **饕餮專屬武器＝饕餮印（武器／道具 79、配方 94，新模式 `Mode=Overhead` 頭頂投彈，2026-11-12 寫好，⏳ 未編譯未實測）**：取代原本登記的「吞噬之口」與暫借的魔狼爪 71。實測重點：① 能編譯、武器工坊看得到「頭頂投彈」模式與新欄 ② 畫面內每隻怪頭上都有幽靈、炸彈追得到移動中的怪 ③ 大小：`DropperSize` 1.1、炸彈 `BulletScale` 1.5（借武器 4 的炸彈圖）、爆炸半徑 1.2 ④ 怪多時效能（`MaxTargets` 留空＝不限，卡的話填上限）⑤ 新手夢境用它教發射是否順（範圍內沒怪會跳「範圍內沒有目標」）⑥ 怪物版：找一隻怪 `Weapon` 填 79 試，幽靈冒在玩家頭上。
- [ ] **饕餮神格特效＝水墨饕餮幽靈（`GhostStyle`=TaotieInk，2026-11-12 寫好，⏳ 未編譯未實測）**：見 BLOODLINE §5b〈`GhostStyle`：身邊幽靈〉。實測重點：① 能編譯、Console 沒有「找不到 shader／貼圖」警告 ② 兩隻的位置與大小（`SideOffset`／`HeightAboveBody`／`GhostSize`，元件 Inspector 可調）③ 若隱若現的程度（shader `_Opacity`／`_Flicker`）④ 暗紅外圍微光會不會太紅。原本登記的「吞噬領域」（空間扭曲）作者沒印象，已撤掉。
- [ ] **跑「計算影子錨點」**：2026-11-12 刪了 5 列過時錨點（年 attack；饕餮 attack／idle／walk／dead——前四列是暫代時的值，幀數相同或 manual 沒被重算；dead 剛縮過）。
- [ ] `BodyScale`：年 1.4、饕餮 1.5（作者 2026-11-12 實機定），餓鬼仍 1；`WalkSpeed`（留空）、五屬性（佔位）待實機定。
- [ ] **年的立繪位置（待實機確認）**：作者實測後認為不是晃動，是年的身體**突出對話框太多**。2026-11-12 在 PortraitTable 給年六張各自的 OffsetX（normal −154／happy −278／angry −254／cry −93／fear −181／hurt −105），讓六張的圖中心都落在距畫面中心 520（normal 原本 618）；各張值不同是因為內容框寬度不同（happy／angry 爪子張開，原本就被「外側不超出畫面」夾往內推）。⚠ OffsetX 是畫面方向，年若出現在**左側**，這組負值會變成往外推（再被畫面邊緣夾住）——目前只在右側測過。
- [ ] 直達藥劑 3121／3122 沒進任何池（同其他系列）。
- [ ] 餓鬼、年的夢境台詞（作者有給：「在夢中，我是餓鬼，飢火焚身，永無飽足之日」「在夢中，我是年，凶威所至，血肉皆為食糧」）沒有用到——新手夢境只抽三階，留著備用。

## 兌換系統（2026-11-15，⏳ 未編譯、未實測）

> 見 [EXCHANGE.md](EXCHANGE.md)、[PROGRESS.md](PROGRESS.md) 2026-11-15 條。分支 `feat/exchange`、未 commit。

- [ ] **開 Unity 編譯**：新檔 `Scripts/Exchange/*.cs`、`UI/Panels/ExchangePanel.cs`、`ExchangeDetailPopup.cs`、`UI/ExchangeEntryView.cs` 都沒被編譯過（只做過語法剖析與 API 核對）。
- [ ] **實測**（按 N）：三種檢視切換、列表／縮圖 hover tooltip、大圖說明、分類／排序下拉（點清單外會收起）、稀有度複選、只看買得起／收藏、搜尋中文與英文、重設篩選、捲動；點品項 → 數量／最大／合計／兌換後剩餘、買不起時按鈕反灰、兌換後錢包與「持有」即時更新、背包滿時掉腳下。
- [ ] **確認場景的 provider 有掛到兌換表**：`MainScene.unity` 的 `GachaTableProvider` 是 AI 直接改 YAML 加的 `exchangeTableCSV`（GUID 對 `ExchangeTable.csv.meta`）；Console 若出現「找不到 ExchangeTable.csv」就手動拖一次。
- [ ] **打字不吃熱鍵**（PROBLEMS K4）：在搜尋框打 b／k／o／n 確認不會開關其他面板。
- [ ] **版面微調**：座標是照底圖量的，實機可能要調（`ExchangePanel` 檔頭常數；字級、格子大小、FrameScale 1.08）。
- [ ] **定價與稀有度**：118 列全是暫定值；要刪掉不賣的（劇本道具、GM 測試武器 900～999、直達藥劑…）。
- [ ] **新貨幣（勳章＋點數）**：規範定案後在 `ExchangeCurrencies` 補 `Held/TrySpend/Refund`＋圖示；錢包改多組並排、`Subscribe` 接上新貨幣的變動事件（EXCHANGE.md §5）。
- [ ] 正式入口：在邪佛廣場擺兌換點（`openPanel`，`panelId=exchange`）或做兌換 NPC；之後拿掉 N 鍵。
- [ ] 兌換所開著時按 B 會把背包疊在上面（`StorageBagCoordinator` 的並排邏輯不認得兌換所），要不要並排或擋掉待定。


## 功德值與證明（2026-11-16，⏳ 未編譯、未實測）

> 規則見 [CORE_LOOP_DESIGN.md](CORE_LOOP_DESIGN.md) §8；紀錄層架構見 [SAVE_SYSTEM.md](SAVE_SYSTEM.md) §15。分支 `feat/merit-proof`。

**這次做了、待驗收**
- [ ] **開 Unity 編譯**（主遊戲＋地圖編輯器）：新檔 `Scripts/Progress/ScriptRecords.cs`、`ProofTable.cs`；改了 Save／Exchange／ResultPanel／InventoryPanel／TriggerChain／RunProgress 等 17 檔，只做過語法剖析（環境沒有 C# 編譯器）。
- [ ] **Sync Map Assets**：改了 3 張地圖（紅嫁衣新娘房、榕樹妖、血狂之爭迎賓大廳）＋`flags.json`（新增終身旗標 `bfClearedAsVampire`／`bfClearedAsWerewolf`）。
- [ ] **確認場景 provider 掛到證明表**：`MainScene.unity` 的 `GachaTableProvider` 是 AI 直接改 YAML 加的 `proofTableCSV`（GUID 對 `ProofTable.csv.meta`）；Console 出現「找不到 ProofTable.csv」就手動拖一次。
- [ ] **紅嫁衣實測**：① 殺家人、沒看家書 → 打敗新娘 → 結算 B 行播破碎變金「打敗紅嫁衣女殭屍」，A／S 灰 ② 新角色、看家書再打 → A＋B 都播 ③ 不殺家人走榕樹妖 → S＋A＋B 都播 ④ 同角色再進一次 → 已領的那幾行一開始就是金色＋「（已領取）」、不播動畫、錢包張數不增加。
- [ ] **血狂之爭實測**：血族線通關 → B；同角色輪迴後走狂族線 → A（第一世沒輪迴流程可測時，可用作弊面板或手改存檔 `lifetimeFlags` 加 `bfClearedAsVampire=1`）；人類拒選線 → S＋A＋B。
- [ ] **死亡結算**：打倒頭目後故意死 → 結算仍播該行；沒打倒就死 → 全灰。
- [ ] **兌換所錢包**：四組圖示＋數字有沒有擠到關閉鈕、hover 名稱；把某列價格改成 `proofB:1;merit:100` 測扣款與退款、證明不夠時標紅。
- [ ] **背包功德值圖示**：底圖錢幣已擦掉、改程式放 icon（位置 899,938、46px），看大小與位置。
- [ ] **作弊面板給道具 106～108**：應該直接加進錢包、不進背包。
- [ ] 打完頭目後強制關遊戲 → 重開讀檔，證明張數與「領過」紀錄都在。
- [ ] **功德值自動拾取**（2026-11-16 晚追加）：靠近 1.2 單位自動飛過來、頭上跳「功德值 +N」（暖金、一幀多堆合併）；不會再出現「按 F 拾取」；距離與手感不對調 `InteractionManager` 的 `Merit Auto Pickup Radius`。
- [ ] **沒撿的功德值結算補給**：故意留幾堆不撿就過關／死亡／返回廣場，錢包要加上地上剩的；換圖沒回去撿的也算。
- [ ] **結算獎勵區**：列出功德值總額、這一趟新拿到的證明、所有拿到的道具（地上撿的、艾爾文／公爵必掉藥劑、結局贈藥）；東西多於兩排時格子會縮小，看會不會擠出框；滑鼠停在每個圖示上都要跳物品說明（功德值、證明、裝備孔數）。
- [ ] **抽選面板錢條的功德值圖示**（2026-11-16 作者要求換）：方孔銅錢已從底圖擦掉、改程式放 icon，看大小與位置是否置中在圓座裡（`GachaPanel` 的 `CoinSeatX/Y`、`CoinIconSize`）。
- [ ] 證明圖示目前是「無字令牌」（暗銅／棕銅金邊／骨白金框三種），要不要在圖上或程式疊 B／A／S 字母待作者看過再定。

**延後（作者已知、這次不做）**
- [ ] **邪佛發牌服務**：1 新劇本＋2 隨機（掃蕩／迴響）、本輪進過的不再發；需要記「本輪進過哪些劇本」（周目層）。前置缺口同 [SELECT_SCRIPT.md](SELECT_SCRIPT.md) §4。
- [ ] **掃蕩任務地圖**：作者自己做地圖給任務系統用。
- [ ] **重新發牌道具**：使用後邪佛重新發佈任務。
- [ ] **抽選拆解**：抽到不要的拆成碎片（例：血統碎片 ×10 換指定血統）。
- [ ] **數值平衡**：功德值掉落量（現沿用銅錢 30% 掉 1~5）、抽選價格、兌換所價格（證明定價原則見 CORE_LOOP §8.2）。
- [ ] **輪迴選物畫面＋觸發輪迴的流程**：目前遊戲裡沒有任何地方會呼叫 `ReincarnateInPlace`；存檔 API 已支援功德值／證明各算 1 件。**帶血統**另需設計（本世血統存在 `progress.flags`，輪迴會被清）。
- [ ] **成就系統**（帳號層 `achievements.json`，讀 `scriptRecords`＋訂閱 `ScriptRecords.OnProofClaimed`）；會不會給遊戲內獎勵未定。
- [ ] **通關筆記 UI**：翻閱各劇本拿過哪幾級、條件文字、第幾世拿到（資料來源 `ScriptRecords`）。
- [ ] 劇本頭目專屬掉落（例：艾爾文之劍）的 DropTable 與「兌換所不賣」要在定價時一併處理。

## 裝備體系（2026-11-17 起，見 [EQUIPMENT.md](EQUIPMENT.md)；分支 `feat/equipment-rarity`）

- [ ] **第①階段待作者 Play 驗收**：玩起來要跟改版前差不多（×10 後手感不變、舊武器行為不變）；Unity 編譯先看 Console（這個環境沒有編譯器，見 PROBLEMS **I11**）。
- [x] 第②階段 品質系統（2026-11-17 做完，⏳ 未編譯、未實測）：`ItemInstance.affixes`、`ItemSpec` 規格解析、`ItemQuality` 規則、工廠吃規格、能力容器加內建效果、鍛造擋珠、名稱／框／tip 三區／地上標籤／結算、作弊面板規格欄、品名改名。見 EQUIPMENT §15。
- [ ] **第②階段待作者 Play 驗收**：照 EQUIPMENT §15 最後的驗收清單用作弊面板試。
- [ ] 道具獲得提示（`AlertPanel.ToastItem`、giveItem 文字 toast、地上撿取 toast）的名稱改成「品名 名稱」＋品質色——它們目前只拿得到 itemId，要改成傳 ItemStack。抽選、兌換所列表已改好（第③階段）。
- [x] 第③階段（2026-11-17 做完，⏳ 未編譯、未實測）：兌換所重建（`Spec` 欄取代 `Rarity`、65 列）、ItemTable 加 `Rarity`、兌換時才骰、抽選先產生實際那一件再演（單抽與十連）。見 EQUIPMENT §16。
- [ ] **第③階段待作者 Play 驗收**：照 EQUIPMENT §16 最後的驗收清單。
- [x] 第④階段（2026-11-17 做完，⏳ 未編譯、未實測）：三把新武器、紅嫁衣兩個給予點、柴房教學改 10002、榕樹妖必掉珍品枯枝、地圖編輯器 `spec` 欄、GPT 產三張圖。見 EQUIPMENT §10.2、§17。
- [ ] **第④階段待作者 Play 驗收**：照 EQUIPMENT §17 最後的驗收清單。
- [ ] 彈丸子彈大小實機看過再調（WeaponTable 10001 `BulletScale`）；三把新武器的 `TipLore` 是 AI 暫寫。
- [ ] 榕樹妖死後 10 秒自動過關，枯枝沒撿到就沒了——要不要改成直接進背包或延長，等作者實測決定。
- [ ] 鑲嵌教學（回邪佛大廳後，用兒童彈弓的 1 孔＋書房的穿透珠）——之後的工作。
- [x] ~~**⚠ 測試用、看完要還原**：樹妖的枯枝（RecipeTable 10003）暫時加了反彈＋三分散~~（2026-11-17 作者測完，已清空還原）（`SplitLv` 2、`SpreadSpacing` 25、`SpreadMaxAngle` 50、`SplitTiming` OnSpawn、`BounceTarget` Environment、`BounceLv` 3，照地裂刺）。還原＝這 6 格清空（2026-11-17 作者說看完就取消）。
- [ ] **地刺特效重做待作者 Play 驗收**（2026-11-17，見 GROUND_SPIKE.md）：大小、刺出／停留／收回時間是估的；收回不好看就把 GroundSpikeTable 的 `RetractMode` 改 `Fade`。
- [ ] **重寫 [GEM_CATALOG.md](GEM_CATALOG.md)**：數值與範例全部是改版前的（24 種、新曲線、新尺度）。
- [ ] 子彈乘積（分裂 × 平行 × 連擊）的極限測試——體系完成後（EQUIPMENT §13）。
- [ ] ~~防具類效果＋`GemTarget.Player` 的套用~~ → 改由狀態效果系統做（2026-11-18 起分攻擊／防禦／輔助三類，見 [STATUS_EFFECT.md](STATUS_EFFECT.md) 與本檔尾〈狀態效果系統〉）。
- [ ] ⚠ [PROGRESS.md](PROGRESS.md) 已約 260KB，遠超封存門檻（~96KB，DOCS_GUIDE §5），需要把最舊條目搬到 archive（不屬於裝備體系，順手記一下）。

## DipanVfx 火焰重製（2026-11-18）
- [ ] **作者實機看**：火焰環繞彈（3）、焚天火雨（61）的子彈火，火焰拋擲彈等落地的焚地（GroundEffect 8／9）——大小、亮度、甩小火與火星數量都是估的，直接在地圖編輯器「特效預覽器 → 自製特效」調好存回（[DIPAN_VFX.md](DIPAN_VFX.md) §6）。
- [ ] **火焰拋擲彈落地爆炸**（ExplosionTable 1）實機看：火球大小／時長、衝擊波圈、黑煙濃度；確認後 VfxTable 1「爆炸」與 `Resources/VfxEffects/Explosive/` 已無人用，可刪。
- [ ] 確認沒問題後可刪舊序列圖 `Resources/Weapon/animation/fire/`、`Resources/GroundEffect/ScorchedGround/`（目前還被 GroundEffectTable 8／9 的 AniPath 指著，只是不畫；要刪先清那兩格）。
- [ ] **傳送點新外型**實機看（亮度、池身深淺、光柱高度；暗場景 Atmosphere 壓暗後是否仍清楚）；確認後 VfxTable 6 與 `Resources/VfxEffects/Teleport/`（48 張）可刪——刪之前先把 `MapLoader.teleportVfxId` 與編輯器 `TeleportMarkerPreview` 的序列圖退路一起拿掉。
- [ ] 特效巡視清單（2026-11-18，PROGRESS 同日條目）等作者挑要換哪些。
- [ ] **新光束外觀實機看**（2026-11-18，DIPAN_VFX §4d）：雷射追蹤光束 5（氣功砲：粗細、電弧多寡、伸長速度）、鏡界折光 29（反彈光點大小、色散會不會太花）、連鎖閃電 9／雷雨天罰 66（電弧幅度、分岔）、路西法之怒 78（紅色雷射＋源點光球）。亮度與寬度倍率都是 numpy 模擬估的。
- [x] ~~光束測試武器 901～904~~ → 作者驗完已刪（2026-11-18）；其中 903、904 作者喜歡，留到靈根劇本再加，見檔尾〈靈根血統劇本：預定加入的兩把光束武器〉。
- [ ] 光束命中端火花借用 `VfxEmbers`（會往上飄，是火星的動態）；若看起來不像打擊火花，再給 VfxEmbers 加「不上飄」選項。

## 狀態效果系統（buff／debuff／DoT，2026-11-18，分支 `feat/status-effect`，見 [STATUS_EFFECT.md](STATUS_EFFECT.md)）

- [ ] **第①②階段待作者 Play 驗收**：L →「狀態」分頁（玩家／附近怪物、Lv1/3/5/10）；看 DoT 合併數字、移速、傷害數字變化、頭目跳「免疫」、換圖保留、離開關卡清空。
- [ ] **第③階段待作者 Play 驗收**（2026-11-18 已做）：狀態列位置與大小、tip、怪物頭上圖示大小、染色強度（`StatusVisuals.TintStrength` 0.35）、中毒泡數量。（備選圖示：作者 2026-11-18 定**不換**，維持原圖。）
- [ ] **第④階段待作者 Play 驗收**（2026-11-18 已做，見 STATUS_EFFECT §4）：狀態分頁「狀態珠各給一顆」→ 鑲上武器／胸甲／鞋子，看命中上 DoT、發射增傷／疾行、受擊護體／回春（冷卻 8 秒）、作弊面板第一行「觸發效果」；換 Nidhogg 血統看狀態列有沒有增傷；珠子 tooltip 文字。
- [x] 12 顆狀態珠（ItemTable 428–439）的 `Rarity`：作者 2026-11-18 定**一般**（留空即可）。
- [ ] 狀態效果的數值（GemTable 35–39 的機率／冷卻、狀態表強度）都是起手值，待平衡。
- [ ] 受擊時的減益效果沒有對象（`TakeDamage` 拿不到攻擊者）；第一批都是 buff 沒影響。
- [ ] **第⑤階段待作者 Play 驗收**（2026-11-18 已做，見 STATUS_EFFECT §2.8）：作弊面板對附近怪物按暈眩／冰凍（必中）——怪物不動、不打、碰到不痛，冰凍定格、暈眩收招站著；對玩家按——不能走、不能攻擊、按 1 喝藥跳「被控制時不能喝藥」；頭目跳免疫。
- [x] 「控制中不疊、暈眩中被冰凍也不換」：作者 2026-11-18 定**拿掉**——暈眩與冰凍可同時存在、各自計時。
- [ ] 平衡時定**控制機率％上限**（作者 2026-11-18：玩家過強走機率上限，不靠免疫時間）。
- [ ] 被控制的玩家頭上沒有漩渦／冰的圖示（只有狀態列）——要不要加看實測感受。
- [ ] **第⑥階段待作者 Play 驗收**（2026-11-18 已做）：「狀態」分頁「給狀態測試裝備」穿上看三種 buff；「壓測：生 50／100 隻」照 STATUS_EFFECT §8 用「開始記錄／結束記錄」量 Ⓐ～Ⓓ 四組（自動寫 `TempImage/perf_logs/perf_log.csv`），量完跟 AI 說一聲讓它讀檔判斷。
- [x] 第一次壓測（2026-11-18，M2 Pro 編輯器）：100 隻＋掃射平均 3.1 ms、沒有超過 33 ms 的幀 ⇒ 現階段不需要優化，結果見 STATUS_EFFECT §8。
- [ ] （低優先）傷害數字（`DamageNumberManager`）沒有物件池；壓測顯示目前不是瓶頸，怪物數再往上加時再考慮。
- [ ] （低優先）GC：基準 10.5 KB／幀、100 隻多 ~9 KB／幀，有空用 Profiler 的 GC Alloc 欄找來源。
- [ ] （可選）用常駐開關讓 100 隻全程帶狀態再量一次（第一次只有四成的怪身上有狀態）。
- [ ] 已知限制：`PounceBrain` 撲擊被減速時距離變短（截止時間沒乘減速）。

## 靈根血統劇本：預定加入的兩把光束武器（2026-11-18 建立）

作者測過 2026-11-18 雷射外觀重做的測試武器，**903、904 很喜歡，要在做靈根血統（築基期 → 元嬰期 → 化神期，見 [BLOODLINE.md](BLOODLINE.md)）相關劇本時加進遊戲**。測試列已從表裡刪除，以下是當時的完整內容，照抄就能重建。光束外觀規格見 [DIPAN_VFX.md](DIPAN_VFX.md) §4d。

- [ ] **電光反彈雷射**（測試時 ID 903，icon 借 `UI/Icons/Equipment/icon_palmthunder`）：電光套在持續光束上，無限延伸、牆面反彈 3 次。
  - WeaponTable：`Damage=20, RecipeID=42, ManaCost=20, SpriteAngleOffset=0, BeamFxID=3（電光）, BeamWidth=0.4`
  - 配方＝**RecipeTable 42「鏡界折光」**：`Mode=Laser, PierceLv=50, BounceTarget=Environment, BounceLv=3, Range=-1, DotInterval=0.2`
- [ ] **追蹤氣功砲**（測試時 ID 904，icon 借 `UI/Icons/Equipment/icon_baguamirror`）：氣功砲單道追蹤，光束彎著咬敵、雷光繞柱。
  - WeaponTable：`Damage=10, RecipeID=14, ManaCost=10, SpriteAngleOffset=0, BeamFxID=4（氣功砲）, BeamWidth=1`
  - 配方＝**RecipeTable 14「單一雷射追蹤光束」**：`Mode=Laser, PierceLv=50, HomingLv=5, Range=18, DotInterval=0.3`
- ⚠ 兩把都是**借現有配方**：42 是鏡界折光（29）正在用的，14 目前沒有武器用。正式加入時建議複製成新配方 ID，免得之後調鏡界折光的配方連帶改到它；ID、名稱、icon、數值、取得方式（劇本獎勵？）到時候再定。
- ItemTable 當時的寫法（抄 900 GM 測試飛劍的格式）：`<ID>,<名稱>,Weapon,Weapon,<IconPath>,1,<Description>,<TipStats>,<TipLore>,<WeaponID>,,,,,,,,,`

## 靈獸（Mode=Spirit）＋電龍（2026-11-19 建立，見 [DIPAN_VFX.md](DIPAN_VFX.md) §4e）

- [ ] **作者實機看電龍**：頭／身體／爪的大小比例、亮度、游速 4 是否合適、擺動幅度、電弧多寡；往正上／正下游時頭與身體的折角能不能接受（頭傾斜上限 50°）；亮地板會不會太白。
- [ ] **傷害手感**：同一隻怪 0.5 秒被咬一次、每次 5 是測試值；追蹤 Lv3（120°/秒）會不會太黏或太鈍。
- [ ] 測試武器 901～905（WeaponTable＋RecipeTable＋ItemTable；903＝一次 9 條追蹤黑龍、配方 903）驗完要刪，或改成正式武器（作者決定名稱、icon、取得方式）。（2026-11-23 作者要求電龍、黑龍各兩把：單隻追蹤＝902 電龍／905 黑龍，九隻追蹤＝904 電龍／903 黑龍；901 是不追蹤的亂游電龍）
  - **作者決定（2026-11-19）：電龍、黑龍先擺著不動，也不上兌換所**；等真的要出場時才加 `ExchangeTable.csv` 列上架（兌換所只列 ExchangeTable 的列，不會自動帶出 ItemTable 武器）。
- [ ] **黑龍實機看**：暗地板上紫色輪廓光夠不夠、黑氣濃度（0.65）與煙團量（每秒 60 團）、鱗片亮度 1.8；煙團多時（多隻同時在場）效能——903 一次 9 條、每條每秒 60 團，同時約 500 團煙；卡的話先降 PuffRate。9 條追同一隻最近的怪會擠在一起，要分散目標再說。
- [ ] 怪物還不能放靈獸（`MonsterWeaponUser` 會警告）；要的話把 `SpiritStrike` 的目標層與畫面範圍改成參數。
- [ ] 火虎、冰鳳等下一隻：照 §4e〈做下一隻〉產圖＋加表列；不發光的生物身體 shader 要另做（目前純加色）。（鳥類別用目前「圖貼在彎曲網格」的做法：2026-11-19 火鳥試過、作者判定不能用，見 [DIPAN_VFX.md](DIPAN_VFX.md) §4e〈做下一隻〉的註）

## 機甲血統（Machinaborn，系列 13）— 2026-11-24 建立（見 [BLOODLINE.md](BLOODLINE.md) §8）

- [x] ~~作者確認 18 張立繪與成品瓶~~ → **2026-11-24 已裝**（Talk/Machinaborn/*、bloodline_Machinaborn.png）。⚠ 要跑 Sync Map Assets。原文：作者確認 18 張立繪與成品瓶（`TempImage/bloodline_Machinaborn/work/all18.jpg`、`icon/bottle_cmp.jpg`）→ 確認後才裝：`bash tools/install.sh <key> Machinaborn/<角色>`（Talk 資料夾要先建）、成品瓶放 `Resources/UI/Icons/Items/positions/bloodline/bloodline_Machinaborn.png`。
- [x] ~~機偶暴君立繪寬版／直版~~ → 寬版（作者 2026-11-24 同意裝）。原文：機偶暴君立繪寬版／直版：AI 依面板模擬建議寬版（直版在血統轉換框裡上半部空一大塊），等作者拍板。
- [ ] **第三階藥劑文案**：3132 的 TipStats／TipLore 寫的是「墨銀凝成人貌」（GPT 概述，改設計前），墨子定稿是瓷白機械身軀＋墨黑長袍，要不要改由作者決定。
- [x] ~~作者用 AutoSprite 產正式序列圖~~ → **2026-11-24 已到**，影子錨點 12 列 AI 已離線重算（墨子長袍沒黏腳，不用手填）。⚠ 要跑 `Sync Map Assets`。
- [ ] **`BodyScale`／五屬性／出手幀（`AttackReleaseFrame`，2026-12-07 取代 `AttackFrameRange`）實機調**（三階目前都是 1、佔位值）。機偶暴君設定上是巨型機關人，應該要比 1 大。
- [x] ~~墨子專屬夢境武器~~ → **80 墨家機關塔**（2026-11-24，見 BLOODLINE §5d）。
- [ ] **機關塔實機看**：從土裡升起的速度與抖動（`GroundEmerge`）、沙土特效大小、塔的大小（MonsterData 46 `Scale` 1.05）、砲彈大小（武器 81 `BulletScale` 0.45）與命中爆炸（VfxTable 63）、滑鼠點哪生哪（配方 95 `SummonAtCursor`）、放彈時機（`ReleaseFrame` 7＝砲管縮回）、八方砲的射程／傷害／間隔（配方 96、武器 81）、10 秒後沉回土裡；新手夢境抽到墨子時能不能順利打完波次。作弊面板「取得所有武器」可拿 **906 測試・墨家機關塔**在一般關卡測（80 號本身不是道具）。
- [ ] 機關塔強度實機看（2026-11-25 改無敵、傷害 80、間隔 0.65、AnimFPS 28、砲彈 0.55、爆炸 1.3）：跟其他三階專武比還弱／太強就調武器 81 `Damage`、配方 96 `FireInterval`（⚠ 低於 0.6 左右會比 attack 動畫一輪短，要連 MonsterData 46 `AnimFPS` 一起調）。
- [x] ~~墨子神格特效~~ → **肩上的木頭機關鷹**（2026-11-24，`FamiliarStyle`=MoziEagle，見 BLOODLINE §5b〈`FamiliarStyle`：隨從〉）。
- [ ] **機關鷹實機看**：大小（`Size` 0.18）、停在肩上的位置（`PerchOffsetX／Y` 或改 FamiliarAnchorTable 那一幀）、多久飛一次（6～10 秒）、繞圈大小與高度、起飛／降落銜接有沒有跳、攻擊時停在伸出去那隻手臂根部看起來對不對、死亡時飛走、復活後停回肩上。
- [ ] **GameManagers 掛 `FamiliarTableProvider`、把 `FamiliarTable.csv`、`FamiliarAnchorTable.csv` 拖進去**——沒掛時編輯器會直接讀 Assets/Data（印警告），但 **build 裡老鷹不會出現**。
- [ ] 「計算影子錨點」會把 `Machinaborn/Companions/MoziEagle` 的五個動作也算進 ShadowAnchorTable（工具掃全部 SequenceImage）——無害、用不到，要不要排除由作者決定。
- [ ] 這輪新增的兩支工具 `do_diff4.sh`、`fit_feet.py` 目前只在工作夾，要不要收進 `tools/art/art_remake/tools/`（進 git）由作者決定。
- [x] ~~`DreamTutorialFlow.DebugForceBloodlineId` 暫時寫死 132（墨子）／142（克蘇魯）~~：2026-11-25 作者測完，已改回 0（隨機）。

## 獵魔人血統（Hunterborn，系列 15）— 2026-12-03 建立（見 [BLOODLINE.md](BLOODLINE.md) §8）

- [ ] **Unity**：Reimport BloodlineSeriesTable／BloodlineTable／ItemTable／BaseBloodRoll／DramaTable／DramaTalkTable／LanguageTable／ShadowAnchorTable；跑 `Project Tools → Sync Map Assets`（新資料夾 `Talk/Hunterborn`、`SequenceImage/Hunterborn`）；作弊面板給 3150～3152 實喝一輪。
- [x] ~~AutoSprite 正式序列圖~~ → **作者 2026-12-04 換上**；AI 整理（攻擊特效幀、凡赫辛 idle 縮 0.685、維達爾 dead 對齊腳底、維達爾 BodyScale 1.56、影子錨點 12 列重算），見 PROGRESS 同日。
- [ ] **序列圖整理後實機看**：Sync Map Assets → Reimport BloodlineTable／ShadowAnchorTable → 作弊面板 L →「動作」逐一看三階 idle／walk／attack／dead 大小、影子位置；維達爾已依作者要求改 1.872，2026-12-07 晚又撤回成 1.56。
- [x] ~~維達爾影子錨點~~ → 正式序列圖的 idle 劍是扛在肩上（不插地），只有 attack 劍尖會落到腳底帶，那列已手算標 `manual`（2026-12-04，PROBLEMS G28）。
- [ ] **神格特效／擊中特效／自帶效果**：作者依外型再訂。（專屬武器 2026-12-07 已做：誅魔之刃，見下一段）
- [ ] **文案待作者確認**：藥劑 TipLore 三句與夢境台詞 `lang:1019` 都是 AI 擬的；TipStats 二、三階照 GPT 概述（「魔力入骨，鐵印鎖魂」「銀瞳無波，神威鎮邪」），凡赫辛、維達爾改設計後可能對不上。
- [ ] **BodyScale 1／1.2／1.56、五屬性**：五屬性仍是佔位值；維達爾 1.56＝補回劍高度（2026-12-07 晚撤回作者先前要的 ×1.2＝1.872；原指定 2026-12-04），見 PROBLEMS G28。
- [ ] **規範衝突沒解**：`art_direction/CHARACTER_SPRITE_GUIDELINE.md` 寫 4～4.5 頭身像素風，作者核准的二、三階實際是 5.5～6 頭身厚塗，要不要改規範文件作者還沒決定。

## 誅魔之刃（維達爾專武＋正式道具，連鎖飛劍＋黑色閃電）— 2026-12-07

- [ ] **Unity**：Reimport WeaponTable（新欄 `ChainBladeStyle`）／RecipeTable／ItemTable／BloodlineTable；編譯（AI Roslyn 已編過 0 錯誤）；新 shader `Resources/Shaders/ChainBlade.shader`＋`ChainBolt.shader`、新貼圖 `Resources/VfxEffects/ChainBlade/black_sword.png`（月牙劍氣 `black_blade.png` 已退役，移到 `TempImage/weapon_zhumo/retired/`）、新 icon `icon_zhumo.png` 第一次匯入看 Console。
- [ ] **夢境實測**（維達爾，武器 84）：黑劍與黑色閃電在暗地圖看不看得到（劍：`ChainBladeStrike.Styles` 的 `GlowAmount`；閃電：`ChainBolt.shader` 的 `_GlowAmount`、粗細 `BoltHalfWidth`）、劍的大小（武器 `BulletScale` 1.3 × 樣式 `LengthMul` 1.35）、速度（配方 99 `Speed` 10、跳躍段 ×1.2；作者嫌太快已放慢三次：55／×1.6 → 30／×1.4 → 20／×1.2 → 10／×1.2）、每隻插住停多久（`HitDwell` 0.09）、閃電亂竄幅度與殘留時間（`BoltAmp`、`BoltLife`）、半徑 6 夠不夠、首目標鎖定 25°。
- [ ] **競技場看效果**：作弊面板（L）→「給道具」填 **908**（測試・誅魔之刃＝夢境版：一次 3 把、各跳 5 次、速度 20、鎖各自前方 25°、大小 1.3；GM 區間傷害＝每下目標最大血量 10%，怪不會一下全死、方便反覆看）或 **83**（正式版），或按「取得所有武器」兩把一起拿；到背包裝上。
- [x] ~~**新手夢境暫時固定維達爾**：`DreamTutorialFlow.DebugForceBloodlineId` = 152~~：2026-12-07 晚作者測完，已改回 0（隨機）。
- [ ] **3 把會不會撞同一批怪**：3 把各自獨立連鎖（同連鎖閃電的多道規則），扇形 60°＋各自錐形 25° ⇒ 首目標多半錯開，但後面的跳躍可能收斂到同一群。看起來像疊在一起就說，可改成「同一輪 3 把共用已打清單」（每隻一輪只挨一把）。
- [ ] **正式版實測**：道具 83 裝上：只跳 2 次、傷害 40、冷卻 1；裝連鎖珠看跳數有沒有加上去。
- [ ] 正式版要不要進抽選池／掉落、傷害數值，作者再定（目前跟其他專武一樣沒進任何池）。
- 素材原圖與工具：`TempImage/weapon_zhumo/`（GPT 原圖、去背後的劍氣、icon、shader 預覽 `tools/preview_blade.py`（劍本體）＋`tools/preview_bolt.py`（黑色閃電＋飛劍合成）、轉正的劍 `sword/`）。

## 玩家攻擊動畫改成「出手幀」制 — 2026-12-07 完成（⏳ 待 Unity 驗收；見 PROGRESS 同日、交接單已封存 [archive/HANDOFF_ATTACK_FIRE_FRAME.md](archive/HANDOFF_ATTACK_FIRE_FRAME.md)）

- [x] ~~照交接單做~~：2026-12-07 晚完成（作者：中途不用問）。
- [ ] **2026-12-08 第二輪改完要再 Reimport BloodlineTable／ShadowAnchorTable、再跑一次 `Sync Map Assets`**（毛殭、維達爾的攻擊圖被改過內容、毛殭／蟲皇／克蘇魯砍了圖、築基期／元嬰期搬回 4 張）。看 `TempImage/attack_fire_frame/release_overview_1208.jpg`（這次動到的 10 組）；去特效前後對照在 `TempImage/attack_fire_frame/fx/*_check.jpg`。
- [ ] 實機看：寄生體（1～13 張、出手幀 6＝右手伸到最遠）、凡赫辛（出手幀 16＝發射後座那張）、毛殭攻擊大小（`AttackScale` 0.89）、元嬰期／獵殺者／蟲皇放大 1.1 倍後的樣子、築基期／元嬰期合印後停的長度（搬回 4 張，不夠或太長再調）。
- [ ] **Unity**：編譯（AI Roslyn 已編過 0 錯誤）；Reimport BloodlineTable（第 30 欄改名 `AttackReleaseFrame`）、ShadowAnchorTable、FamiliarAnchorTable；**`Sync Map Assets`**（20 個血統的 attack 砍了 225 張，Sync 會把 StreamingAssets 的舊圖清掉；不跑的話遊戲還載得到舊的那幾張）。
- [ ] 跑 `Project Tools → 角色 → 攻擊動畫幀數報告`：46 組都有出手幀、沒有「超過總張數」。
- [ ] **實機**（站著試）：點一下（舉手 → 出手幀發射 → 收手）、按住連射（停在出手幀、不再舉手）、放開（收手）、收手途中又按（跳回出手幀立刻射）、邊走邊射（不等）、舉手到一半開始走（立刻射）、集氣（按下舉手、放開才射）、雷射／佛光（到出手幀才出光束）、Q 換武器打斷、被暈打斷、魔力不足（不舉手）、冷卻中按（跳提示、不舉手）、新手教學「補一發」與柴房佛燈點亮。
- [ ] **舉手時間**：Player 物件 Inspector 的 **Attack Windup Seconds**（先 0.12），Play 中可直接調；定好告訴 AI 改程式預設值。
- [ ] **出手幀逐一看**：總覽 `TempImage/attack_fire_frame/release_overview.jpg`（第 1 張／出手幀〔綠框〕／最後一張）、逐張接觸表 `TempImage/attack_fire_frame/final/`。AI 判斷比較沒把握的（2026-12-08 作者已改過毛殭、築基期、元嬰期、寄生體、玄狐、獵魔人、凡赫辛）：山嶽巨人 6（雙臂張開那張）、應龍 8（袖子揚起前）、酆都大帝 14（雙臂前伸；13 是往下揮）、九尾天狐 13、維達爾 12（第二道刀光；第一道在 10）。不對直接改表B 那格。
- [ ] **砍圖逐一看**：不喜歡就從備份夾 `TempImage/attack_fire_frame/backup_original_20261207/<外型資料夾>/attack/` 把圖連 .meta 搬回去、再 Sync（砍的都在出手幀之後，搬回去出手幀不用改）。石像鬼／山嶽巨人／獵殺者／鬼差／天使是「砍中段、留最後幾張」，接縫看一下順不順。
- [ ] **收手很長的**（出手後一直伸著手，點一下要 1～2 秒才回站姿）：該隱、化神期、路西法、九尾天狐、酆都大帝、凡赫辛、維達爾（2026-12-08 已砍：蟲皇、克蘇魯）。覺得太久就把尾巴砍短（AI 可做）。
- [ ] **鍾馗 `AttackAnimSpeed` 0.6**：現在只管收手（出手後 15 張 ×0.6 速 ≈ 2.1 秒），可能要調回 1；玄狐 0.7 同理。
- [ ] 冷卻長的武器按住時手會定格整段冷卻（規格 3 的已知取捨），實機覺得僵再討論。

## 獵魔人血統改名＋攻擊調整 — 2026-12-07（見 PROGRESS 同日）

- [ ] **Unity**：Reimport BloodlineSeriesTable／BloodlineTable（新欄 `AttackScale`）／ItemTable／BaseBloodRoll／DramaTable／ShadowAnchorTable；編譯（AI Roslyn 已編過 0 錯誤）；**`Sync Map Assets`**（資料夾 `Slayerborn`→`Hunterborn`：Sync 會把 StreamingAssets 的舊資料夾清掉、複製新的；不跑的話新外型只剩影子）；地圖 MainLobby／GuessLobby 觸發點改了名，一起 Sync。
- [ ] **實機**：守夜人／凡赫辛攻擊（⚠ 2026-12-07 改出手幀制：出手幀 8／6、到那張才發射、整段播；下面括號是舊做法）從手舉起那格播到最後（`AttackFrameRange 8-25`／`6-25`；武器飛出時手要已經舉著。守夜人 #8～#13 是單手舉弩、#14 起換雙手，若覺得換手那下怪可改 `14-25`）；維達爾攻擊時人跟站著一樣大（`AttackScale 0.89`），不夠再調這欄。
- 舊存檔不受影響（AI 查過）：存檔記的是血統 **Id**（`BloodlineSystem.CurrentBloodlineId` 存在旗標值），外型資料夾每次由 Id 查表，改資料夾名不會讓舊存檔找不到外型。

## 獵魔人 × 血狂之爭／邪佛發劇本確認 — 2026-12-04 建立（見 [bloodfang/SCRIPT.md](bloodfang/SCRIPT.md) §3.4c、[SELECT_SCRIPT.md](SELECT_SCRIPT.md) §2.5）

- [ ] **Unity**：Reimport ItemTable（新欄 `BuddhaLines`）／LanguageTable／DramaTable／DramaTalkTable；編譯（AI 已用 Roslyn 編過主遊戲兩種＋Editor，0 錯誤）；**重開地圖編輯器**（`selectScript` 多一個勾選「領取不跳確認」）；`Sync Map Assets`（改了 MainLobby／GuessLobby／Main_Square 三張圖）。
- [ ] **血狂之爭實機（獵魔人）**：作弊面板給 3150 喝下 → 進血狂之爭：管家引路 → 和談互嗆到一半察覺獵魔人（drama 94）→ 表態（95）→ **不跳選邊**、直接兩族聯手圍攻 → 長廊伏擊 → 迎賓大廳攔截（98）→ 雙首領 → S 證明。再用 3152（維達爾）跑一次看 96／97／99。也順手用人類跑一次確認原本的選邊沒被弄壞。
- [ ] **邪佛確認實機**：目前正常流程唯一的發牌（新手那次）勾了不確認，**要測得先暫時改圖**：編輯器把 `Main_Square`「讓玩家選擇劇本」的 `scriptIds` 改 `104|105`、取消「領取不跳確認」→ Sync → 用 3150（或血族／狂族藥劑）變身後回廣場（第 1 周目、0 通關、背包沒 104）找邪佛。看：點血狂之爭 → 邪佛講一句 → 確認視窗；按 ✗／ESC 回選卡；再點同一張**不重講**、直接確認；點紅嫁衣只有確認。**測完改回 `104`＋勾回**。要不要在作弊面板加一顆「開選擇劇本面板」的測試鈕，作者決定（AI 沒自己加）。
- [ ] **自動發牌（3 新＋1 舊）做好時**：那邊開面板一律用預設（要確認），不要傳 `confirm=false`／勾 `noConfirm`。
- [ ] **文案待作者看**：血狂之爭獵魔人台詞 3066–3086、邪佛台詞 13011–13016（13015 是作者範例原句）、確認視窗 13001。艾爾文沒有 `fear` 頭像，維達爾版用 `Elvin_weak` 代替。

## 古神血統（Eldritchborn，系列 14）— 2026-11-25 建立（見 [BLOODLINE.md](BLOODLINE.md) §8）

- [ ] **AutoSprite 正式序列圖**：三階目前暫代（機甲化身／年／天使）；到了直接覆蓋 `SequenceImage/Eldritchborn/<角色>/`，刪掉 ShadowAnchorTable 的 12 列暫代後跑「計算影子錨點」。深淵狂徒的定稿角色圖是**正面**站姿（作者選定），走路動畫要實機看。
- [ ] **BodyScale／WalkSpeed／五屬性**：都是佔位，實機看過再定（深淵狂徒是巨軀，BodyScale 應該要大）。
- [ ] **克蘇魯虛空觸手（`TentacleStyle`=EldritchVoid）實機驗收**：變身後 2～4 秒第一次出現、之後每 20～30 秒；六條從背後長出（換正式序列圖後重看根部位置）、甩的力道與速度、半透明程度、左右翻面時整組鏡射、倒地時消失。調參全在 `BloodlineTentacle` Inspector／shader Properties（BLOODLINE §5b）。
- [ ] **古神：跑「計算影子錨點」**（2026-11-25 刪了 5 列暫代殘留：狂眷 attack／dead、深淵狂徒 attack、克蘇魯 walk／attack），補回後實機看克蘇魯 walk／attack 影子是否在正下方。
- [ ] **機偶暴君對話立繪要不要重排**（作者決定）：現行版腳懸空（離畫面底 169～263px）＋腰線以下外側淡掉（PROBLEMS G27）；候選 `TempImage/bloodline_Machinaborn/talk_v4/Machinaborn/AutomatonTyrant/`（`fit_talk_portrait.py --wide --cx 600`，腳貼底、不切）。對照圖 `TempImage/portrait_spec/tyrant_compare.jpg`。
- [ ] **古神黑洞（武器 82／測試 907）實機驗收**：**繞身一圈 6 個是否相鄰、範圍合適**（`CastRingRadius` 4.8）、束縛時原地走路、**被拖向中心（面向不變）**、遠程怪不放彈、第 1 秒扣血、打死的捲入中心、頭目只扣血正常死亡；半徑／傷害／冷卻到武器工坊調；外觀暫借 VoidMaw（要不要換 shader 再說）。
- [ ] **神格特效**：身後揮舞的觸手虛像（程式做，不畫進角色圖）——設計已定、未動工。
- [ ] **二、三階藥劑形貌短句**是 AI 依新設計重寫的，作者可再改。
- [ ] 工作夾新工具 `refit_ravager.py`（巨軀寬版立繪整組重排）要不要收進 `tools/art/art_remake/tools/`，由作者決定。


## 雙武器與珠子改制 — 2026-12-03 建立（見 [INVENTORY.md](INVENTORY.md)〈雙武器〉、[EQUIPMENT.md](EQUIPMENT.md) §2.4）

- [ ] **雙武器實機驗收**：裝兩把 → Q 切換；環繞彈放完切另一把不消失；兩把都環繞時兩圈並存；各自冷卻（長冷卻武器放完切走、切回來時已冷卻好）；雷射／佛光按著切會收掉；集氣中切會取消；存檔讀檔後第二把與鑲嵌都在；舊存檔讀進來第二把是空的；鐵砧放著武器欄那把時切換被擋（toast）；柴房佛燈教學期間切不了。
- [ ] **武器欄新版面實機看**：`inventoryPanel_WeaponBox` 補丁邊緣有沒有接縫、武器 icon 在縮小後的格裡大小是否合適、I／II 頁籤位置與字級（常數 `WeaponTab*`、`EquipCx/Cy/BoxW/BoxH[0]`）。
- [ ] **珠子改制實機驗收**（2026-12-03 程式已改，見 EQUIPMENT §2.4）：鐵砧放護身符／戒指 → 任何現有珠子都鑲不上、跳「護身符與戒指只能鑲珠寶類的珠子」；新拿到的珠寶一律一般品質；武器、胸甲手套、鞋子的鑲嵌不受影響；應龍水珠切武器時發數跟著手上那把的珠子變。
- [ ] **珠寶鑲嵌珠本身**（作者：之後再說）：效果內容、GemTable／ItemTable 的列、珠身顏色與素材、這類效果套用到誰的程式；應龍水珠要不要改定義成珠寶鑲嵌珠。清單在 EQUIPMENT §2.4 最後一段。
- [ ] **上線前**：舊存檔裡珠寶上的攻擊／防禦／輔助類珠子與內建效果沒有處理（照樣生效），作者定「還沒上線不用理」；真要上線時確認沒有這種存檔流出去。
- [ ] **雙武器的顯示與教學**（作者：先不用，之後再做）：HUD 顯示手上是哪一把、切換時的提示、新手教學。
- [ ] 鍛造台目前只能鍛「手上那把」或背包裡的武器；待命那把要先切過來。要不要讓鐵砧直接收待命武器，之後再看。
- [ ] **被動武器改「加裝技能」實機驗收**（2026-12-03，步驟在 [PASSIVE_WEAPON.md](PASSIVE_WEAPON.md) §6）：新給的 503 是「良品」、tooltip 有「應龍水珠 Lv1」；裝備後一組水珠每次一道；（應龍血統 2026-12-28 起不再自帶水珠，不用驗「每次兩道」）；手上武器的平行珠會再加道數、切武器跟著變。⚠ 改版前拿到的舊護身符沒有內建效果、不會有水珠。
- [ ] **應龍水珠的珠子道具還沒出**（效果 40 已是珠寶類，可鑲護身符／戒指）：要出時加 ItemTable 能力珠列＋GemTable 40 的 `Icon`＋珠寶類珠身顏色與素材。
- [ ] 被動武器效果目前**不進隨機骰池**（`ItemQuality.CanRoll`）；要讓隨機掉的珠寶也可能帶水珠，拿掉那一行即可（作者決定）。


## 獵魔人血統＋血狂之爭分流＋邪佛接劇本確認 — 2026-12-03 建立（見 [HANDOFF_HUNTER_BLOODLINE.md](HANDOFF_HUNTER_BLOODLINE.md)）

- [ ] **新血統第 15 系列（獵魔人 → 凡赫辛 → 維達）**：題材已定、角色細節未討論；等作者貼回 GPT 填好的概述單。
- [ ] **血狂之爭：獵魔人血統進場 → 兩族聯手、不跳選邊、直接走隱藏線、給 S 級證明**；一、二階與維達各一組台詞。規則已拍板、未動工（要等新系列的編號）。
- [ ] **邪佛發劇本：接受時跳確認提示（新手教學那一次除外）＋對應血統時邪佛先講一句**。流程已拍板、程式未盤點。

## 化神期身邊藍色電弧 — 2026-12-07

- [ ] **Unity**：編譯；Reimport BloodlineTable（新欄 `ArcStyle`）；新 shader `Resources/Shaders/BloodlineArc.shader` 第一次匯入看 Console。
- [ ] **實測化神期**（喝化神期藥劑，或 `DreamTutorialFlow.DebugForceBloodlineId` 暫改 52）：密度（`BloodlineArc.SpawnPerSec` 6.67、壽命 `LifeMin/Max` 0.36～0.96、閃爍 `Rejag` 5）、離身體多遠（`RadiusX/Y` 0.21／0.50）、粗細（`Width`）、亮度（shader `_GlowAlpha`／程式 `StyleOf` 的 BlueArc）、前後比例（`FrontChance`）。元件欄位是 public，Play 中在 Inspector 調、滿意再告訴 AI 寫回預設。
- [ ] 維達爾要不要掛 `BlackArc`（作者：待會再說）。

## 維達爾夾縫閃爍 — 2026-12-07

- [ ] **Unity**：編譯；`SpriteFlash.shader` 改了（加 `_Rift*`、頂點多傳世界座標），第一次匯入看 Console 有沒有 shader 錯誤；Reimport BloodlineTable（新欄 `RiftStyle`）。
- [ ] **其他角色要完全沒變**（`_RiftOn`=0 整段跳過）：隨便看幾隻怪、受擊白閃、中毒染色、自爆怪引信。
- [ ] **實測維達爾**（新手夢境，變身後 2～4 秒第一次）：站著、走路、攻擊時各看一次帶子穩不穩；節奏（`BloodlineRift` 的 `OutDur`／`Hold`／`InDur`）、閃爍錯位量（`ShiftMax`）、殘留雜訊（`NoiseAlpha`）。Play 中 Inspector 調，滿意再告訴 AI 寫回預設。
- [ ] ⚠ 已知限制：錯位是用貼圖 uv 位移，如果日後角色圖改成打包圖集（atlas），錯位時會取到隔壁的圖——現在角色序列圖是一張張載入，沒有這個問題。

## 三階定時特效要不要改成「只在站著時演」— 2026-12-08 討論，作者：先不做，需要時直接動工

**現況**（2026-12-08 盤點）：下面六個都是「時間到就播、不看動作」——idle／walk／attack 都照演；只有倒下、趴著、起身中、劇情把主角藏起來（`PlayerAnimator.BodyFxVisible` 為 false）時才收掉（A 類與饕餮重新倒數 2～4 秒、墨子的鷹飛走），開面板暫停時跟著凍住。
- A 類定時演出（每 20～30 秒、變身後第一次 2～4 秒；數值**分寫在四個元件各自的 Inspector**）：克蘇魯虛空觸手 `BloodlineTentacle`、維達爾夾縫閃爍 `BloodlineRift`、九尾天狐九尾開屏 `BloodlineFoxTail`、路西法六翼虛影 `BloodlineWingGhost`。
- 短週期循環：饕餮水墨幽靈 `BloodlineGhost`（等 1.5～3.5 秒 → 浮現 → 停 1.6～3.2 秒 → 淡出）、墨子機關鷹 `BloodlineFamiliar`（停 6～10 秒 → 繞一圈 2.8 秒，數值在 `FamiliarTable.csv`；它讀目前動作只是為了查那一幀的肩膀位置，不影響起飛時機）。
- （參考：酆都大帝黑霧的骷髏每 2.5～4.5 秒、化神期電弧每 4.8～12 秒爆一叢，也是時間到就演。）

**考量**：
- 好處：① 路西法的虛影是照 idle 的六片翅膀量的（walk／attack 是側身、白翅膀被擋住，虛影對不上），九尾天狐的尾巴根部也照 idle 抓；② 六翼虛影、九尾開屏展開寬約 2 倍身高，戰鬥中突然張開會蓋住怪物與子彈；③ 最忙的時候不演，對效能有利。
- 壞處：動作遊戲戰鬥中幾乎不會停下來 ⇒ 玩家多半只在廣場、對話、探索空檔看得到，三階神格感在打怪時就消失了。
- AI 建議（作者未決定）：**不要全部統一**，做成每個特效各自的「只在站著時演」開關；只勾路西法、九尾天狐（跟姿勢有關、畫面很大），觸手／夾縫閃爍／幽靈／機關鷹維持現狀。

**之後要做時的作法**（已想好，直接動工）：
- [ ] 開關放哪：各元件 Inspector 加 `bool IdleOnly`（或血統表加一欄，例 `FxIdleOnly`，讓每個血統自己決定）——作者動工時選一個。
- [ ] 規則：計時到了如果角色不是 idle，就**保留這一場不倒數重來**，等角色**連續 idle 約 0.5 秒**才開演（避免腳步停一下就觸發）；判斷用 `PlayerAnimator.CurrentAnimState == State.Idle`（預覽動作 `PreviewState` 開著時要不要算 idle，動工時確認）。
- [ ] 演到一半開始走路或攻擊：**照樣演完**（半途收掉像出錯，虛影／尾巴本來就跟著角色走）；倒下時照舊整個收掉。
- [ ] 順便可考慮：A 類四個的間隔與第一次等待集中到一個共用設定點（現在要改四處）——作者若要「統一調整節奏」再一起做。


## 女妖之嚎（莫莉甘專武＋玩家武器，2026-12-11）

- [ ] **作者**：Reimport `GroundEffectTable`／`RecipeTable`／`WeaponTable`／`ItemTable`／`BloodlineTable`；作弊面板（L）給道具 **911 測試・女妖之嚎**（夢境版：半徑 4、緩速）與 **89 女妖之嚎**（玩家版：半徑 1.5、無緩速）到競技場看：空氣擾動的強度／波數／速度（shader `SoundWaveDistort` 的 Properties）、看不看得出範圍、緩速有沒有上、傷害節拍；shader 先看 Console 有沒有編譯錯。
- [ ] **數值**：傷害（玩家 12／夢境 50〔2～3 下打死新手夢境的怪〕，每 0.3 秒）、半徑（1.5／4，再乘體型）、緩速 Lv5、玩家版耗魔 10／秒都是起手值；外觀參數在 `Resources/Shaders/SoundWaveDistort.shader` 的 Properties。
- [ ] 正式道具 89 目前沒有任何取得途徑（同死氣波 85、慾望地獄 87）。
- [x] 新手夢境鎖定莫莉甘測完，`DreamTutorialFlow.DebugForceBloodlineId` 已改回 0（2026-12-11）。要再測就填 182。

## 女妖血統（Bansheeborn，第 18 系列）— 2026-12-11

- [ ] **作者**：Reimport CSV（BloodlineSeriesTable／BloodlineTable／ItemTable／BaseBloodRoll／DramaTable／DramaTalkTable／LanguageTable／ShadowAnchorTable）＋ **MainScene 的 GameManagers → `FamiliarTableProvider` 把 `Assets/Data/StandTable.csv` 拖進 Stand CSV** ＋ Sync Map Assets；作弊面板給 3180～3182 實喝一輪。
- [ ] **作者實機看替身**（莫莉甘 182）：①大小與位置（`StandTable` 的 `Size` 1／`Lift` 0.2／`OffsetX` 0.3 是 AI 估值；目標「頭比本體高一個頭、在身後」）②半透明 0.55 ③站著開火／走路開火／按著連發／雷射／集氣五種出手同步 ④翻面滑動 `FlipTime` ⑤死亡與變身倒地的消散、站起來的凝聚 ⑥受擊白閃、無敵閃爍、狀態染色有沒有一起變。
- [ ] **作者實機看出手幀**：7／7／13（一階出拳最遠、二階嘶吼爆發、三階「舉手指向前方」手伸到最遠；按著開火時本體指著不動、替身停在嘶吼）；二階 attack 只留 1～15（第 7 張後是持續嘶吼）；替身按著時定格在出手幀（`ComboEnd` 改成 7，作者 2026-12-11 晚）。
- [ ] **`BodyScale`**：1／1.2／1.3 佔位（體型表 lineup_06 有畫），⏳ 實機再調。
- [x] **三階專屬夢境武器**（2026-12-11）：182 `DreamWeaponId`＝90 女妖之嚎(夢境)，見〈女妖之嚎〉。
- [ ] **成品瓶紋章底板**：提示詞要骨白底＋深色浮雕，GPT 畫成金銅色；縮到 40px 仍讀得出來，作者看要不要重畫。
- [ ] **轉換面板**：三階立繪已改回只有莫莉甘（窄版）；報喪女妖用轉換面板專用 `intro.png`（往右上移 40／70 px）——實機看 1→2、2→3 的位置，要再移就改那張圖的平移量。
- [ ] **雜項**：`ArtSource/封存 3` 與 `TempImage/bansheestand_work/compile.tgz`（打包失敗的半成品）AI 刪不掉，作者自行刪除。

## 慾望血統（Succuborn，第 17 系列）— 2026-12-09

- [ ] **作者**：Reimport CSV（BloodlineSeriesTable／BloodlineTable／ItemTable／BaseBloodRoll／DramaTable／DramaTalkTable／LanguageTable／ShadowAnchorTable）＋ `Project Tools → Sync Map Assets`（新的序列圖與立繪資料夾都走 catalog）；作弊面板給 3170～3172 實喝一輪，看背包瓶子、血統轉換面板（三階）、「測試說話npc」六種表情。
- [ ] **作者看立繪**（18 張總覽 `TempImage/bloodline_Succuborn/out/portraits_18.jpg`）：工具 FAIL 0；剩一條 WARN＝魅魔 normal 在轉換面板的頭部右緣 637（窗 635），超出的 2px 是貼在唇邊的手指，臉完整。色慾 fear／hurt 為了跟 normal 頂端對齊各放大約 1%（身體前縮的姿勢頭會比較低）。
- [x] **正式序列圖**（2026-12-10）：12 張合圖照 `SpriteSheetSplitter` 同一演算法切好（暫代移到 `TempImage/bloodline_Succuborn/backup_placeholder_seq_20261210/`）；二階 walk＝fly、attack＝kiss；attack 砍出手後的定格、`AttackReleaseFrame` 4／15／10；大小一致；影子 12 列重算（二階三列手填）；體型表重跑。
- [ ] **作者實機看**：①出手幀 4／15／10（一階＝出拳最遠、二階＝飛吻手伸最遠、三階＝手伸出抬掌那張；按住會停在這張）②一階 attack 第 1 張是正面張手的起手式、跟 idle 不太一樣（舉手段只有 0.12 秒，應該看不出來）③二階飄著走時影子留在地上看起來對不對 ④`BodyScale` 1／1.2／1.3（體型表 lineup_06 看起來合理，實機再調）。
- [ ] `ArtSource/封存 3/` 與 `封存 3.zip` 還在（AI 沒有刪除權限），作者確認後自行刪除或叫 AI 申請刪除。
- [x] **三階專屬夢境武器**（2026-12-10）：慾望地獄 88（夢境：四邊各 3 顆）／87（玩家：1 顆）／910（測試），見 BLOODLINE §5d。擊中特效、自帶效果還沒定。
- [ ] **作者**：Reimport `RecipeTable`／`WeaponTable`／`ItemTable`／`BloodlineTable`／`GroundEffectTable`／`GroundFireTable`（還原成原本一列）／`ExplosionTable`（新圖 `weapon_lustheart`、`icon_lusthell` 讓 Unity 匯入）；作弊面板給 **910 測試・慾望地獄**（夢境版）與 **87 慾望地獄**（玩家版）到競技場試。要看的：①炸彈大小（`BulletScale` 1≈色慾身高 1/4）②從四邊飛進來、落在滑鼠周圍的矩形（寬高＝螢幕 1/4），牆、水裡不會有落點 ③**彈兩下**的距離與高度（`GroundBounceDistance` 1、高度＝距離×0.45）④三色煙塵爆炸（ExplosionTable 2～4，半徑 2）的顏色、大小——可在地圖編輯器「特效預覽器 → 自製特效」直接調、存回 ⑤被炸到的有沒有中 debuff：粉紅緩速／深紅必暈（1 秒）／紫中毒；頭目不吃控制 ⑥數值：夢境 60、玩家 40、半徑 2 ⑦裝廣角珠看矩形有沒有變大。
- [x] **慾望地獄的正式美術**（2026-12-10 晚）：第一版 GPT 灰階卡通炸彈＋三色 icon 作者嫌太像網頁遊戲 → 改成 GPT「哥德式心形鍛造手雷」（綠底去背），炸彈與 icon 用同一張；粉紅／紫羅蘭由 AI 只把寶石核心換色（框、引信不動），地面特效表新欄 `BulletSprite` 指定三色各用哪張。原檔 `TempImage/bloodline_Succuborn/lusthell/grenade_gpt.png`。
- [x] **爆炸的圈**（2026-12-10 改成貼地橢圓＋破碎，作者看預覽說可以）：ExplosionTable 2～4 `RingSquash` 0.55、`RingBreakup` 0.7；可在特效預覽器「自製特效 → 爆炸」直接調。不行就 `RingWidth` 填 0 拿掉。⚠ shader 沒編譯驗證過，Unity 匯入後看 Console 有沒有 shader 錯誤。
- [ ] **作者實機看色慾新攻擊（kiss 第三版）**：Reimport BloodlineTable／ShadowAnchorTable＋Sync Map Assets；看①出手幀 12（手往前送最遠；按住停在這張）②放開後收手（13～25，約 1 秒）③腳底有沒有跳、影子。
- [ ] **作者實機看手雷大小**：2026-12-10 晚依作者放大兩倍（武器表 87／88／910 `BulletScale` 1→2）；`BulletScale` 也會放大爆炸範圍，所以配方 102／103 `AreaRadius` 同時 2→1，爆炸半徑維持 2。

## 鬼母血統（Yomiborn，第 16 系列）— 2026-12-08

- [ ] **作者**：Reimport CSV（BloodlineSeriesTable／BloodlineTable／ItemTable／BaseBloodRoll／DramaTable／DramaTalkTable／LanguageTable／ShadowAnchorTable）＋ Sync Map Assets；作弊面板給 3160～3162 實喝一輪。
- [x] **正式序列圖**（2026-12-08）：20 張合圖照 `SpriteSheetSplitter` 同一演算法切好（暫代已刪、封存 3 已刪）；attack 砍出手後的定格〔一階 14～25、二階 12～25、三階 11～25，備份 `TempImage/bloodline_Yomiborn/backup_attack_original_20261208/`〕、`AttackReleaseFrame` 13／11／10；沒有畫進圖的特效；攻擊大小量過（±1.3% 內，`AttackScale` 不填）；一階 idle 畫太大以腳底縮 0.692（PROBLEMS G23，備份 `backup_idle_original_20261208/`）；影子錨點 12 列重算（拼圖 `work/shadow_check.jpg`）。
- [ ] **作者實機看**：①出手幀 13／11／10（AI 選「刀／手伸到最遠」那張，按住會停在這張）②三階 attack 砍掉的「掌心慢慢翻上」要不要留（備份裡有）③伊邪那美 attack 影子 AnchorX −12（裙襬往左拖，自動算的）。
- [ ] **`BodyScale`**：2026-12-08 AI 並排比過定 1／1.3／1.5（`TempImage/bloodline_Yomiborn/work/lineup_try.jpg`），⏳ 實機再調。
- [ ] **三階專屬夢境武器**：162 `DreamWeaponId` 暫借 84 誅魔之刃（夢境版）。
- [x] **白貓寵物**（2026-12-08）：新的一層 `PetStyle`／`BloodlinePet`（地上跟著走、坐下、睡覺），表B 162 已填 `IzanamiCat`，見 BLOODLINE §5b〈`PetStyle`：寵物〉。
- [ ] **作者實機看白貓**：①大小（`Size` 2026-12-08 依作者 0.24 → 0.48 → 0.38，伊邪那美 BodyScale 1.5 → 1.3；體型表 lineup_06 有畫）②跟隨距離與走／跑切換、有沒有滑步 ③坐下（正面坐 → 側面坐會轉一下，素材差異）、趴下、醒來伸懶腰 ④換地圖、死亡、劇情藏主角後有沒有正常出現。打包前確認 GameManagers 的 FamiliarTableProvider 有 Pet CSV（AI 已直接改場景拖好）。

## 死氣波（伊邪那美專武＋玩家武器，2026-12-08）

- [ ] **作者**：Reimport `RecipeTable`／`WeaponTable`／`ItemTable`／`BloodlineTable`；作弊面板（L）給道具 **909 測試・死氣波**（夢境版 3 道追蹤）與 **85 死氣波** 到競技場看：黑光束在各種地板上讀不讀得出來、死氣煙與外光的量、骷髏大小／多寡／停留時間。外觀參數：shader 材質 Properties（顏色、煙量、外光量、流速）與 `DeathBeamVisual.Styles`（骷髏數量、大小、壽命）。
- [ ] **數值**：傷害（正式 20／0.25 秒、夢境 30／0.2 秒）、長度、寬度都是起手值。新手夢境測完已改回隨機（`DebugForceBloodlineId` 162 → 0，2026-12-09）；要再測伊邪那美就填 162。
- [ ] 正式道具 85 目前沒有任何取得途徑（同誅魔之刃 83，之後放兌換所或劇本）。

## 載入時間（2026-12-08 建立；見 [RESOURCE_LOADING.md](RESOURCE_LOADING.md)、PROBLEMS **E51**）

- [x] ~~實機驗收 E51 的修正~~ → **2026-12-09 作者實測通過**（編輯器整輪測過、速度明顯變快；Windows 打包與發布也正常）。原驗收內容：進一次關卡看 Console 兩行秒數；**每張地圖的背景大小、位置、清晰度跟以前一樣**（背景改走不可讀貼圖＋FullRect 網格）；夢境教學洞窟 → 廣場換房不會停一下；開遊戲後第一次進圖，讀取頁關掉那一刻不再卡；房間互跳、回廣場、對話立繪、變身都照常。
- [x] ~~當前血統外型放進讀取頁預熱~~ → 2026-12-09 已做（`MapManager.PrewarmPlayerSkinRoutine`）。
- [x] ~~背景丟 CPU 副本、不載別的 module 的背景~~ → 2026-12-09 已做。
- [ ] 背景只載起始房、其餘進場後**非同步**載（血狂之爭 10 張 92 Mpx）；不能單純換房才載，理由見 RESOURCE_LOADING〈之後可做〉。
- [ ] `MonsterSpriteLibrary.PreloadModuleRoutine` 也是固定筆數分幀（每 8 張），可比照改時間預算。
- [ ] 素材盤點（2026-12-08 實測，都沒動）：
  - 主角序列圖有 10 個血統共 714 幀是 512×512：Bloodseeker、Cain、BloodBeast（原 Crimson Count）、Lycaon（原 Moonwatcher）、Jiangshi、Maojiang、Fengdu、Warden、ZhongKui、Swarm Emperor。
  - Main 裡每次都載的怪 10 種 401 幀：`Family_*`、`ZhaYu*`、`Butterfly`、`MoziTurret`、`Buddha_Hand`——哪些只屬於某一關、該搬進 `Modules/`，待作者判斷。
  - 長寬不是 4 的倍數：地上物 101 張（500×500 最多）、背景 26 張裡 18 張（1448×1086）。
  - 有幾張地圖引用了 catalog 裡沒有的素材 id（`Modules/Tutorial/Background/Stage_Cave`、`Modules/Tutorial/Environment/fireLight`、`Modules/BloodFang/Background/Stage_BloodFangInitialScene`），是既有狀況、可能是舊地圖檔殘留，未查。
- [ ] 長期：地圖素材改走 Unity 匯入資產（壓縮貼圖、非同步載入）。

## 血統變身：天雷換血球（2026-12-11；見 [BLOODLINE.md](BLOODLINE.md) §5、[DIPAN_VFX.md](DIPAN_VFX.md) §4f）

- [ ] **作者**：Unity 回到前景讓它匯入新檔（`DipanVfx/Runtime/BloodSphere/`、兩支 shader、`Assets/Data/BloodSphereTable.csv`、`Resources/VfxEffects/BloodSphere/blood_flow.png`）；MainScene 的 VfxManager **Blood Sphere CSV** 欄 AI 已直接改場景拖好，確認一下有值。
- [ ] **作者實機看**（作弊面板給一瓶血統藥劑喝）：①血球大小包不包得住趴姿（尤其換成大體型血統時）②洶湧的猛度與節奏 ③換外型那一刻有沒有被看到（預覽器裡人形變色那一刻要被蓋住）④（2026-12-11 第一輪回饋後殘紅預設關；想要的話表的 `TintStrength` 填 0.5 左右看乘色版）⑤高峰的畫面震動量 ⑥演出約 8 秒可不可以。⑧（神化）喝第 3 階藥劑：開始洶湧時有沒有轉金、金色與高光在遊戲背景上好不好看（第 2 列 `GoldSpecular`／金色四色可在預覽器調）⑦（第一輪回饋後）殭屍→毛殭等大體型換血統包不包得住、倒到 40% 冒出會不會太早（還在倒就冒）——太早就調 `BloodlineTransformFxRunner.SphereStartAtFall`。全部可在地圖編輯器「特效預覽器 → 自製特效 → 血球」調、存回表。
- [ ] shader 只做過語法檢查與 numpy 模擬，**Unity 實際編譯／Metal 下的外觀還沒看過**；Console 若有 `Custom/DipanBloodSphere` 的錯誤，記 PROBLEMS。
- [ ] 變身還是**沒有音效**（同 BLOODLINE §8 既有缺口）：血球冒出、洶湧、縮回是最該有聲音的瞬間。

## 夜鴉風暴（三足金烏專武，2026-12-14；見 [DIPAN_VFX.md](DIPAN_VFX.md) §4e〈龍捲風〉）

- [ ] **作者**：Unity 回到前景讓它匯入新檔（`DipanVfx/Runtime/Spirit/ISpiritBody.cs`、`SpiritTornado.cs`、shader `DipanTornado.shader`、`icon_crowstorm.png`）；Reimport `SpiritFxTable`／`RecipeTable`／`WeaponTable`／`ItemTable`。
- [ ] **作者實機看**：作弊面板給道具 **912 測試・夜鴉風暴**（夢境版 3 道；GM 區間傷害＝每下目標最大血量 10%，2026-12-14 作者要求加）或 **91 夜鴉風暴**（正式，1 道）到競技場。看：①漏斗大小、顏色在各種地板上讀不讀得出來 ②烏鴉大小／數量／轉速 ③黑羽量 ④游速與亂竄程度、裝追蹤珠會不會去追怪 ⑤傷害節拍（2026-12-14 修好不扣血）⑥碰到牆會不會提早轉開／沿牆滑、會不會卡在牆角，水／坑與家具是否照樣捲過去；追的怪在牆後時會貼著牆滑，不會繞路（沒有尋路）。外觀都在地圖編輯器「特效預覽器 → 自製特效 → 靈獸」第 3 列調、存回表。
- [ ] shader 只做過 numpy 模擬，**Unity 實際編譯／Metal 下的外觀還沒看過**；Console 若有 `Custom/DipanTornado` 的錯誤，記 PROBLEMS。
- [ ] 加夜鴉血統時：表B 192 `DreamWeaponId` 填 **92**。
- [ ] 正式道具 91 目前沒有取得途徑（之後放兌換所或劇本）。

## 夜鴉血統（2026-12-14 起；角色圖、立繪、成品瓶、專武、序列圖已做，血統表還沒加）

- [x] ~~加進血統表~~ → 2026-12-14 已加（表A 19、表B 190～192、藥劑 3190～3192、血統池、夢境台詞 109、立繪、成品瓶），見 PROGRESS。
- [ ] **作者**：Reimport `BloodlineSeriesTable`／`BloodlineTable`／`ItemTable`／`BaseBloodRoll`／`DramaTable`／`DramaTalkTable`／`LanguageTable`／`ShadowAnchorTable`；`Project Tools → Sync Map Assets`。
- [ ] **作者實機看**（作弊面板 L 給 3190／3191／3192）：①轉換演出與揭示面板立繪（姑獲鳥用 intro.png）②體型 1／1.35／1.25 ③四個動作（「動作」分頁）：一階 walk 有幾張身體轉向鏡頭（AutoSprite 原圖）會不會晃、出手幀 9／7／17 的時機（三階 2026-12-14 換新臉側身序列圖後改 17） ④影子（三階長袍）⑤對話立繪。⑥夢境：**2026-12-14 已依作者要求把 `DreamTutorialFlow.DebugForceBloodlineId` 設成 192**（新手夢境固定三足金烏）→ 看三足金烏＋夜鴉風暴＋台詞，**測完要改回 0**（恢復隨機）。
- [ ] 五屬性是佔位值。
- [ ] **黑日（三階神格特效，2026-12-14）實機看**：Reimport `BloodlineTable`、喝 3192（變身後 2～4 秒先演一次，之後每 20～30 秒）：①太陽大小與高度（角色在畫面上半時頂端會不會被切，必要時降 `EndY`／縮 `SunDiameter`）②日冕亮度在各種地板上（Linear 色彩下可能比模擬亮，調 shader `_CoronaGain`）③金線粗細與描線速度（`LineWidth`／`DrawTime`）④面向左時金烏鏡射 ⑤倒地時收掉。shader 只做過 numpy 模擬，**Unity 編譯／Metal 外觀還沒看過**。
- [ ] 下載資料夾的 12 張合圖 AI 刪不掉（複本在 `TempImage/bloodline_Nightcrowborn/seq/src/`），作者自行處理。

## 肉芝血統（Fleshborn，第 20 系列）— 2026-12-15

- [ ] **作者**：Reimport `BloodlineSeriesTable`／`BloodlineTable`／`ItemTable`／`BaseBloodRoll`／`DramaTable`／`DramaTalkTable`／`LanguageTable`／`ShadowAnchorTable`；`Project Tools → Sync Map Assets`（新 Talk／SequenceImage 資料夾）。
- [ ] **作者實機看**（作弊面板 L 給 3200／3201／3202）：轉換演出與揭示面板立繪、對話立繪（太歲寬版）、成品瓶在背包的大小。
- [x] ~~肉芝人、視肉正式序列圖、太歲 walk~~ → 2026-12-16 已接上（出手幀 5／6、影子重算），見 PROGRESS。
- [x] ~~太歲 idle／attack／dead 正式序列圖~~ → 2026-12-16 已接上（出手幀 11、dead 縮 0.90），見 PROGRESS。
- [ ] 實機調 `BodyScale`（目前 1／1.2／1.56；太歲 2026-12-16 作者已調）。太歲 AutoSprite 攻擊是出拳、肉鞭沒動（概述原想肉鞭抽擊），作者決定要不要重做或靠專武／特效補。視肉 idle 首尾差 1.8 倍，實機看會不會跳。
- [ ] ~~**正式序列圖**：目前是暫代（夜鴉門徒／饕餮／克蘇魯），作者用 `ArtSource/Bloodlines/Fleshborn/` 三張做 AutoSprite 後替換；同時重填表B `AttackReleaseFrame`、重算 `ShadowAnchorTable` 12 列（肉芝人袍尾低於 780，影子大概要手填）、實機調 `BodyScale`、重跑 `bloodline_lineup.py`。太歲六條肉鞭若序列圖畫不穩，作者說改用無觸手版。~~
- [ ] 太歲 `DreamWeaponId` 暫借 79 饕餮印；三階專屬武器與神格特效之後再做。
- [ ] **太歲彈（2026-12-16，Roslyn 0 錯誤、未實機）**：作者 Unity 編譯 → Reimport `RecipeTable`／`WeaponTable`／`ItemTable`／`VfxTable`／`BloodlineTable` → 作弊面板（L）拿 **913 測試・太歲彈**（夢境版）與 **93 太歲彈** 試射。要看：沉重感（速度 6／7）、塵土（ExplosionTable 5，可在地圖編輯器預覽器調；`TrailStep` 0.7／0.45）、爆炸範圍＝球半徑 ×1.1（1.31／0.79）與爆裂特效大小、滾動方向與轉速、殘影會不會太密、撞怪定格會不會卡、爆裂大小是不是剛好蓋滿傷害範圍（VfxTable 64 Scale 0.43）、5 秒是否太長、追蹤 2（每秒 90°，同日從 7 放緩）轉彎半徑合不合適。數值都是起手值，武器工坊可即時調。玩家版有沒有要進抽選池、道具文案（AI 擬）作者再定。
- [x] ~~新手夢境暫時固定太歲（`DreamTutorialFlow.DebugForceBloodlineId` = 202）~~：早已解除，現為 0（隨機）。
- [ ] **太歲蟄伏（2026-12-16，Roslyn 0 錯誤〔同日補編〕、未實機）**：作者 Unity 編譯（改了 `PlayerAnimator`／`PlayerController`／`PlayerSpriteLibrary`，新增 `PlayerDormantBurst.cs`）→ Reimport `ShadowAnchorTable` → `Sync Map Assets`（新資料夾 `dormant_in／dormant_loop／dormant_burst`）→ 變太歲站 5 秒看：idle→變身接縫、漩渦換圖、肉球是否貼地、影子漸變、走一步／開火時爆開位置與翻面（朝左時）、爆開在暗場景的亮度。可調：`PlayerController` **Dormant Idle Seconds**（預設 5）。已知：預約後要等 idle 回第 1 張（太歲 25 張≈2 秒）才開始；被擊退也會解除；作弊面板沒有蟄伏預覽鍵。
- [ ] 五屬性是佔位值。

## 燃燈記憶（2026-12-17 起；外殼與血統頁完成，劇本頁未做）

- [ ] **作者**：開 Unity 確認沒有紅字（Roslyn 已 0 錯誤）→ Play 按 **J** 看血統頁；喝一瓶血統藥劑後再按 J，確認那一階從剪影變成完整立繪。MainScene 的 `GachaTableProvider` 兩個新欄（`Memory Layout Table CSV`／`Memory Bloodline Table CSV`）是直接改場景檔接的，若顯示 None 請手動拖。
- [ ] **實機調半透明**：說明底框、下方／左側壓暗、剪影透明度是照設計稿填的，Linear 色彩空間下會跟預覽有差（PROBLEMS E11），作者看過再調。
- [ ] **劇本分頁**：目前反灰。紅嫁衣的方向是「三件證物依故事順序（全家福→家書→封靈符）＝B／A／S」，下方長文說故事；血狂之爭要放哪三件還沒定。
- [ ] **各系列背景與專屬版型**：一次做一種血統、開工前先給作者看草稿（2026-12-17 作者）。青丘（2026-12-17）：背景月亮移到右上、三階專用圖＋專用剪影、版型 `Qingqiu`（只微調位置），⏳ 等作者看預覽確認。殭屍（2026-12-17）：義莊背景＋三階專用圖＋暗青剪影、版型 `Jiangshi`，作者看示意圖點頭後已放進遊戲（⏳ 未實機）。土裔（2026-12-17）：翠綠山林瀑布背景＋三階專用圖（山嶽巨人正面上半身）＋暖岩灰剪影、版型 `Gaiaborn`，作者點頭後已放進遊戲（⏳ 未實機）。熾龍（2026-12-17）：熔岩龍穴背景＋三階專用圖（尼德霍格托火、龍奴跪地扯鏈、法夫納舉王冠）＋暗紅黑剪影、版型 `Blazeborn`，作者點頭後已放進遊戲（⏳ 未實機）。蟲族（2026-12-17）：廢墟城市＋蟲甲巨爪籠背景、三階專用圖＋暗紫黑剪影、版型 `Swarmborn`；2026-12-31 角色重製後三階換圖、一二階對調（獵殺者右前最大、寄生體左邊樓頂最小），已放進遊戲（⏳ 未實機）。萬魂（2026-12-17）：奈何橋＋酆都城門背景、三階專用圖（鬼差押冤魂、鍾馗佇刀、酆都大帝鬼手托魂）＋墨藍剪影、版型 `Soulborn`，作者點頭後已放進遊戲（⏳ 未實機）。天使（2026-12-17）：天穹撕裂（天堂 vs 裂隙）背景、三階專用圖（神諭者祈禱、天使懸停禁行、路西法背對天門抱胸冷笑）＋暗灰紫剪影、版型 `Angelborn`，作者點頭後已放進遊戲（⏳ 未實機）。暴食（2026-12-17）：被吃光的上古祭殿（饕餮紋青銅鼎）背景、三階專用圖（餓鬼扒食、年席地捧桶灌酒、饕餮盤坐鼎口）＋暗青銅剪影、版型 `Gluttonborn`，作者點頭後已放進遊戲（⏳ 未實機）。古神（2026-12-17）：拉萊耶浮出暴風黑海背景、三階專用圖（狂眷跪拜、深淵狂徒＝海中升起的假神、克蘇魯＝古城高處的藏鏡人）＋暗青綠剪影、版型 `Eldritchborn`，作者點頭後已放進遊戲（⏳ 未實機）。獵魔人（2026-12-17）：北境雪原極光＋芬里爾屍骸背景（重畫加雪堆）、三階專用圖（獵魔人殘牆頂警戒、凡赫辛靠雪堆飲酒、維達爾踩狼牙）＋冷鋼灰剪影、版型 `Hunterborn`，作者點頭後已放進遊戲（⏳ 未實機）。鬼母（2026-12-17）：江戶繪卷三段背景（町家／旅籠／神域）、三階專用圖（鬼乩身＋一家人合成、鬼婆磨刀、伊邪那美抱嬰受拜）＋暗紫剪影、版型 `Yomiborn`，作者點頭後已放進遊戲（⏳ 未實機）。夜鴉（2026-12-18）：扶桑神樹頂背景（黃昏雲海＋黑日）、三階專用圖（三足金烏撫樹、夜鴉門徒持劍守衛、姑獲鳥蹲枝遠眺）＋暗紫灰剪影、版型 `Nightcrowborn`，作者點頭後已放進遊戲（⏳ 未實機）。女妖（18）作者要求先跳過、之後再做。肉芝（2026-12-18）：上古帝陵神道背景、三階專用圖（太歲推開封印陵門＋專用剪影、一二階跪迎）＋暗赤褐剪影、版型 `Fleshborn`，作者點頭後已放進遊戲（⏳ 未實機）。慾望（2026-12-18）：紅絲絨宮殿＋落地鏡背景、三階專用圖（慾奴鏡前伸掌、魅魔為鏡中映像隔鏡掌心相貼、色慾坐心形花窗前王座）＋暗玫瑰紫剪影、版型 `Succuborn`，作者點頭後已放進遊戲（⏳ 未實機）。直排名字背板＋選中角色淡金描邊（2026-12-17，改程式＋新 shader `UISolidFill` ⏳ 未編譯未實機）。每做完一個系列就跑 `tools/memory/export_artsource.py <Id>` 整理進 `ArtSource/BurningLampMemory/`（作者：全部做完時要看每個血統的整理）。血族（2026-12-21）：血蓮聖座＋大血晶柱、三階專用圖＋暗血紅剪影、版型 `Bloodborn`，作者點頭後已放進遊戲、中英文宣傳圖已出（⏳ 未實機）。狂族（2026-12-23）：弒神之日（崩塌英靈殿＋倒下的奧丁神像）、三階專用圖＋藏青剪影、版型 `Feralborn`，作者點頭後已放進遊戲、中英文宣傳圖已出（⏳ 未實機；實機要看虛影狼的狼身有沒有跟背景天空對齊）。靈根（2026-12-24）：渡雷劫（雷夜荒原＋遺跡轉角）、三階專用圖＋深藍剪影、版型 `SpiritRoot`，作者點頭後已放進遊戲、中英文宣傳圖已出（⏳ 未實機；實機要看築基期的手有沒有搭在矮牆頂、化神期手掌有沒有接到雷）。其餘 3 系列（雲龍、機甲、女妖；作者要先重製角色，等他說再做，做法見 BURNING_LAMP_MEMORY〈7. 接手指南〉，做完要出宣傳圖）：每一階都要重畫專用圖、背景依血統特性設計（作者定）。
- [ ] **說明文字**：14111～14306 全是「待撰寫」占位，作者寫。
- [ ] **屬性欄**：等血統屬性系統做出來再接（目前只有「（之後開放）」）。
- [ ] 作弊面板沒有「解鎖燃燈記憶」的按鈕；要測只能真的喝藥（作者需要的話再加）。

## 旱魃重製（2026-12-18 起；早期血統重製的第一個）

- [ ] **作者**：開 Unity 確認沒有紅字（C# 已 Roslyn 0 錯誤；兩支新 shader `BloodlineDroughtGround`／`BloodlineCrackGlow` 沒辦法離線編，要看 Console；熱浪 shader 第二版已刪）→ Reimport `BloodlineTable`（新第 45 欄 `DroughtStyle`）→ 作弊面板變旱魃，站著、走路、走一段再停下、攻擊各看一次（第二版：焦土中心問影子、走路只有裂痕、站定 0.8 秒熱出金光）。
- [ ] **實機調**：岩漿光亮度與乾土覆蓋是照模擬填的，Linear 色彩空間下會跟 GIF 有差（PROBLEMS E11）；焦土大小、往上抬多少（`CenterLift`）、心跳、金光熱起來的秒數都在 `BloodlineDrought` Inspector。身上裂縫在 idle 胸口本來就會亮的那幾幀看會不會過曝。
- [ ] **效能**：焦土足跡 64 點、身上裂縫每像素約 120 次取樣——實機開 PerfHud（P）看一下（熱浪 GrabPass 已拿掉）。
- [ ] **基礎圖像素粗細**：`ArtSource/Bloodlines/Jiangshi/Hanba.png` 是從 500 放大的，比遊屍、毛殭粗；要不要請 GPT 照原設計重繪原生 1024，作者決定。
- [ ] **序列圖**：旱魃是 256 格、遊屍／毛殭是 512 格，還沒談要不要動。
- [ ] **專武岩漿柱（2026-12-18，取代焚天火雨 61；C# 0 錯誤、shader 未編譯、未實機）**：作者 Unity 看 Console（四支新 shader `DipanLava*` 在 DipanVfx）→ Reimport `GroundSpikeTable`／`RecipeTable`／`WeaponTable`／`ItemTable`／`BloodlineTable` → 競技場作弊面板拿 **914 測試・岩漿柱**；或在地圖編輯器特效預覽器「地刺」第 3 列調（鏡頭切「遊戲」）。實機看：柱子大小、速度、亮度（Linear 下會跟模擬有差）、噴濺量、岩漿池冷卻、跟角色的前後遮擋。
- [x] ~~岩漿柱玩家弱化版~~ → 2026-12-18 做了：武器／道具 **96 岩漿柱**（傷害 40、耗魔 10）、配方 111（單道、不追蹤，速度／間距／節奏同專武）、地刺表第 4 列（柱高 1.56、半寬 0.405＝專武一半）。作者定義：專武＝玩家版「裝滿須彌」的樣子，玩家版＝沒裝須彌。
- [x] ~~岩漿柱 96 的 icon~~ → 2026-12-18 作者定名「旱魃印」（玩家 96／夢境 95），GPT 畫印章 `UI/Icons/Equipment/icon_hanbaseal`，96／914 已接。
- [x] ~~須彌珠讓岩漿柱變粗~~ → 2026-12-18 接上：冒地刺／岩漿柱的倍率改吃武器 `BulletScale`（所有地刺共用；現有 6 把地刺武器表上都是 1，沒裝須彌時不變）。待實機：裝須彌看柱子跟判定一起變大。
- [x] ~~須彌珠放大地刺武器的判定半徑~~ → 2026-12-18 作者選「只限沿路冒地刺的子彈」，已做（`radiusScale`）；配方 110 回到基礎 0.405。待實機：96 裝須彌看柱子跟判定一起變大；95 三道分裂後每道判定都還是 0.81。
- [x] ~~夢境教學鎖定旱魃~~ → 2026-12-18 作者宣告旱魃重製結束，`DebugForceBloodlineId` 改回 0（正常隨機）。
- [ ] **岩漿池要不要有傷害**：作者還沒回（目前純視覺）。


## 血族重製：該隱三階「血泊＋化血」（2026-12-20）

- [ ] **作者**：開 Unity 確認沒有紅字（C# 已 Roslyn 0 錯誤；新 shader `BloodlineBloodPool` 沒辦法離線編譯）；跑 **Project Tools → Sync Map Assets**（新增 `SequenceImage/Bloodborn/Cain/dormant_in／dormant_loop／dormant_out／dormant_burst` 四個資料夾）。
- [ ] **實機看**：血泊大小（`PoolRadiusX` 0.56）、中心位置（`CenterLift` −0.045）、血痕濃淡與褪色時間（`TrailDecay` 1.6）；化血 1.5 秒＋停 1 秒＋湧出 1.5 秒的節奏；Linear 色彩空間下血色會比模擬稍亮（PROBLEMS E11）。
- [ ] **太歲被打會醒**（2026-12-20 作者要求，所有蟄伏血統共用）：實機確認肉球被打時噴開正常。

## 血族重製：該隱專武「血花落」（2026-12-21）

- [ ] **作者**：開 Unity 看 Console（新 shader `Custom/DipanBloodLotus` 沒辦法離線編譯；C# 0 錯誤）；MainScene 的 VfxManager 已在 YAML 加 `BloodLotusCSV`，若 Unity 開著場景會跳「外部修改」要重載。
- [ ] **實機看**：花的大小（夢境 BulletScale 2）、虛影透明度（`Cover`／`Gain`）、三段範圍跟畫面對不對得上、旋轉速度與「多轉一秒」的長度、花瓣子彈大小／速度／判定半徑（`PetalHitRadius` 0.35×花瓣長）、玩家版 97 的傷害 40／耗魔 12／冷卻 1.5 是否合理。數值都在 BloodLotusTable（地圖編輯器預覽器可即時調）與武器表。
- [ ] **花瓣子彈不吃穿透／分裂等珠子**（參數由 BloodLotusTable 給、不走配方）：要不要讓珠子影響花瓣，待作者決定。
- [x] ~~夢境教學測完改回 `DreamTutorialFlow.DebugForceBloodlineId = 0`~~ → 2026-12-21 已改回（正常隨機）。
- [ ] **icon** 是 Gemini 產的（ChatGPT 額度用完）；作者覺得跟其他 icon 風格差太多再請 GPT 重畫。

## 狂族重製（2026-12-21 起；一階狼人只修規格，二、三階重新設計，三階沿用「芬里爾」名稱）

- [x] ~~一階狼人基礎圖＋立繪~~ → 2026-12-21 已做（PROGRESS 狂族重製①）：基礎圖 GPT 原生 1024 重繪、六張立繪改成基礎圖配色已裝進遊戲；作者決定序列圖不重出。
- [ ] **作者**：跑 Project Tools → Sync Map Assets（或確認 StreamingAssets 的狼人立繪已是新圖）→ 實機看對話框與喝狼人藥的轉換面板。
- [x] ~~二階基礎圖~~ → 2026-12-21 定為**萊卡翁 Lycaon**，基礎圖 `ArtSource/Bloodlines/Feralborn/Lycaon.png`（PROGRESS 狂族重製②），傳說與設計見 `ArtSource/Bloodlines/Feralborn/LORE.md`。
- [x] ~~二階改名~~ → 2026-12-21 作者：中英文全改（PROGRESS 狂族重製③）。
- [x] ~~二階立繪~~ → 2026-12-21 寬版六張＋`intro.png` 已裝（PROGRESS 狂族重製④）。
- [ ] **作者**：跑 Project Tools → Sync Map Assets（catalog 已手動改，確認一致）→ 實機看萊卡翁對話框與喝藥轉換面板。
- [x] ~~萊卡翁序列圖~~ → 2026-12-22 切割、裁幀、出手幀 6、影子、比例表已做（PROGRESS 狂族重製⑦）。
- [x] ~~三階芬里爾基礎圖~~ → 2026-12-22 定稿（PROGRESS 狂族重製⑤）：赤裸上身、拖地黑鬃大氅、單邊狼爪肩甲；設計與作者否決過的方向見 `LORE.md`。
- [x] ~~芬里爾立繪六張~~ → 2026-12-22 寬版六張已裝（PROGRESS 狂族重製⑥）。
- [ ] **作者**：跑 Project Tools → Sync Map Assets → 實機看芬里爾對話框與喝藥轉換面板（鼻尖靠可見窗右緣；若覺得太擠，可做 `intro.png` 左移）。
- [x] ~~芬里爾序列圖~~ → 2026-12-22 切割、裁幀、出手幀 12、影子（idle／walk／attack 手填）、`StepFrames` 重量、比例表已做（PROGRESS 狂族重製⑦）。
- [ ] **作者**：跑 Project Tools → Sync Map Assets（萊卡翁／芬里爾序列圖檔名換了，catalog 還是舊檔名）→ 實機看：萊卡翁、芬里爾 `BodyScale`（1.5／1.4）、萊卡翁攻擊只留第一拳是否夠、萊卡翁 walk 比 idle 高約 5%（`WalkScale` 沒填）、芬里爾腳步火焰 `StepFrames` 6;11;16;21 是否踩在腳落地、影子位置。
- [x] ~~芬里爾三階特效~~ → 2026-12-22「大氅化狼」＋仰天大吼熱浪已做，火焰腳印移除（PROGRESS 狂族重製⑧）。
- [ ] **作者**：實機看芬里爾大氅化狼——先看 Console 有沒有 shader 錯誤（`Custom/BloodlineWolf`、`Custom/BloodlineRoarHaze` 沒在 Unity 編過）；再看狼的大小／位置（元件 `WolfH` 1.3、`AnchorBack` 0.8）、透明度（shader `_BodyAlpha` 0.8）、熱浪強度（`_Strength` 0.04）、金眼亮度。數值都在 Inspector／材質屬性可直接調。
- [x] ~~芬里爾專武~~ → 2026-12-22「墜神爪」已做（PROGRESS 狂族重製⑨），取代魔狼爪 71。
- [x] ~~新手夢境暫鎖芬里爾（`DreamTutorialFlow.DebugForceBloodlineId`＝32）~~：2026-12-23 作者要求解除，已改回 0（隨機）。
- [x] ~~狼人 dead 序列圖換新~~ → 2026-12-23 已換（PROGRESS 狂族重製⑩）。**作者**：實機看狼人死亡動作與影子。
- [ ] **作者**：實機看墜神爪（拿測試武器 916＝夢境版；玩家版 99）——先看 Console 有沒有 shader 錯誤（`Custom/ClawWaveFin`／`ClawWaveHaze`／`ClawWaveMark`／`ClawWaveBurst`／`ClawWaveDust` 都沒在 Unity 編過）；再看衝擊波大小（夢境版中間那道約 2.3 個芬里爾高、約畫面 2/3——模擬時的「兩倍」在遊戲裡可能太大，旱魃印前例實機後縮了 1/3；改 `ClawWaveShot.FinH／FinL／FinThick` 或武器 `BulletScale`）、射程（0.75 秒約 13 單位）、判定（半徑 0.6×BulletScale）、冷卻 1 秒、傷害 40／120、追蹤時爪陣、餘震與爪痕濃淡。
- [ ] **墜神爪 icon**：目前暫借魔狼爪 `icon_wolfclaw`，要不要畫新的作者決定。
- [ ] **墜神爪命中回饋**（怪受擊定格、擊退、怪身上的爪痕）：預覽時提過，作者說實機後再說。
- [ ] 墜神爪已知取捨：打中才分裂／飛到底才分裂（分裂珠改時機）生出的子彈沒有外觀（只有傷害）；有「發射時分裂」時不排箭形爪陣（退回一般平行彈）。
- [ ] **待作者決定**：`CHARACTER_ART_SPEC.md` §3.3「長袍、披風最低點高於 y780、要露腳」與 §5 基礎圖 prompt 範本同句——作者 2026-12-21：這條不是他定的、每次都被它影響。AI 提議改成「可拖地蓋腳，蓋腳時影子在 ShadowAnchorTable 手動指定」，作者尚未回覆。
- [x] ~~BLOODLINE 狂族 BodyScale 過時那句~~ → 2026-12-21 改名時順手改成現值（1.2／1.5／1.4）。

## 子彈撞牆（2026-12-23，交接單 [HANDOFF_WALL_COLLISION.md](HANDOFF_WALL_COLLISION.md)）

- [ ] **作者**：實機看第 1 步——窄走廊用墜神爪、餓鬼牙符、飛劍；斜射牆看滑起來順不順；貼著上下牆出手；罈子從旁邊掃、正面打；血術士／弓箭手在窄處會不會出手。覺得不對時可調：`WeaponCastService.WallSlideAngle`（30，滑牆角度）、`BulletInstance.WallSkin`（0.15，離牆多近算撞到）。
- [ ] 墜神爪爪陣收窄（第 2 步）。
- [ ] 墜神爪撞牆碎開（第 3 步，先出預覽）。

## 雲龍重製（2026-12-28 起；製作全部完成，等實機驗收）

- [ ] **作者**：實機看應龍淚（作弊面板給道具 **918**＝夢境版、**111**＝玩家版）——先看 Console 有沒有 shader 錯誤（`Custom/DipanRainGround`／`DipanRainWater`／`DipanRainFall`／`DipanRainCloud`／`DipanRainSplash` 沒在 Unity 編過）；MainScene 的 VfxManager 已在 YAML 加 `RainCloudCSV`，Unity 開著會跳「外部修改」要重載。再看：雨區大小、雲會不會擋到後排敵人、雨量、鑲追蹤珠會不會飄去追怪、同時兩片雲順不順。
- [ ] **應龍淚數值與售價待作者定**：玩家版每下 10／耗魔 14、夢境版每下 30、共用冷卻 2 秒、減速 lv5（−40%，預覽影片演的比較慢）都是 AI 起手值；玩家版還沒放進商店或抽選池；玩家版縮小後傷害沒跟著改。
- [x] ~~新手夢境暫鎖應龍（`DreamTutorialFlow.DebugForceBloodlineId`＝62）~~：2026-12-28 作者要求解鎖，已改回 0（隨機）。
- [x] ~~燃燈記憶雲龍頁~~ → 2026-12-28 已放進遊戲、中英文宣傳圖已出（PROGRESS 2026-12-28）；說明文字 14161～14166 待作者撰寫。
- [ ] **作者**：實機按 J 看燃燈記憶雲龍頁——三階位置（蛟人的手抓到岸、應龍站在龍額上、螭吻的水線接得上）、「已覺醒」小字有沒有貼到標題。

## 靈根重製（2026-12-23 起；二階改成元嬰老怪、三階專武重做，做完接燃燈記憶靈根頁）

- [x] ~~新手夢境暫鎖化神期（`DreamTutorialFlow.DebugForceBloodlineId`＝52）~~：2026-12-24 作者測完，已改回 0（隨機）。
- [x] ~~二階元嬰期基礎圖~~ → 2026-12-23 定稿 `ArtSource/Bloodlines/SpiritRoot/Nascent Soul.png`（PROGRESS 靈根重製①）。
- [x] ~~二階立繪六張~~ → 2026-12-23 寬版六張已裝（PROGRESS 靈根重製②）。
- [ ] **作者**：跑 Project Tools → Sync Map Assets（catalog 已手動改，確認一致）→ 實機看元嬰期對話框六種表情與喝 2 階靈根藥的轉換面板。
- [x] ~~二階序列圖~~ → 2026-12-23 切割、裁幀、大小、影子、體型、比例表已做（PROGRESS 靈根重製③）。
- [ ] **作者**：Sync Map Assets 後實機看元嬰期：`BodyScale` 1.5、走路大小（`WalkScale` 0.96）、出手幀 11 按住時停的手訣、死亡倒下瞬間大小有沒有跳、影子。
- [x] ~~三階化神期專武~~ → 2026-12-23「雷神驚蟄」雷電巨掌已做（PROGRESS 靈根重製④），取代萬劍歸宗 60。
- [ ] **作者**：實機看雷神驚蟄（拿測試武器 917＝夢境三連拍；玩家版 109）——先看 Console 有沒有 shader 錯誤（`Custom/DipanPalmHand`／`DipanPalmGround`／`DipanPalmArc`／`DipanPalmGlow` 沒在 Unity 編過）；MainScene 的 VfxManager 已在 YAML 加 `ThunderPalmCSV`，Unity 開著會跳「外部修改」要重載。再看：手的大小、從按下到命中 0.66 秒會不會太慢（ThunderPalmTable `FormTime`）、傷害範圍跟手對不對得上、三連拍時角色攻擊動作接得順不順。數值可在地圖編輯器特效預覽器「雷電巨掌」即時調。
- [ ] **雷神驚蟄數值與售價待作者定**：玩家版傷害 60／耗魔 12／冷卻 1.0、夢境版每掌 120／冷卻 0.6 都是 AI 起手值；玩家版還沒放進商店或抽選池。
- [ ] **待作者決定**：一、三階基礎圖仍是舊規格（487×512、408×612、面向左），要不要比照狼人用原設計重繪 1024；一階立繪偏棕橘、跟基礎圖配色不一致。
- [x] ~~燃燈記憶靈根頁~~ → 2026-12-24 已放進遊戲、中英文宣傳圖已出（PROGRESS 2026-12-24）；說明文字 14151～14156 待作者撰寫。

---

## 熾龍重製（2026-12-28 建立）

- [x] ~~實機看尼德霍格三階特效「焚天龍影」~~ → 2026-12-29 作者實機看過，OK。可調欄位在元件 `BloodlineFireDragon`（說明見 BLOODLINE §5b）。
- [x] ~~實機看尼德霍格之怒夢境版（114）~~ → 2026-12-29 作者實機看過，OK。大小與秒數在特效預覽器「地刺」第 5 列、「爆炸」第 6 列調。
- [ ] **作者**：實機看尼德霍格之怒玩家版（作弊面板給道具 **113**）：單道火焰的手感、裝備圖示。
- [ ] **尼德霍格之怒數值與售價待作者定**：玩家版傷害 30／耗魔 7／冷卻 0.7 是 AI 起手值，作者 2026-12-29：暫時沒問題，之後一起大調整；還沒放進商店或抽選池。
- [ ] **作者**：實機看焚獄炎杖（道具 **69**）換成火球串的樣子：火球有沒有貼地、五道兩波會不會太滿。
- [ ] **妲己 102 專武重製**（作者 2026-12-29：後面再做），之前借用焚獄炎杖 69；方向備註：幻術／分身／狐火。
- [x] ~~尼德霍格攻擊時腳下的熔岩爆~~ → 2026-12-29 移除，由焚天龍影取代；熾龍線已沒有特效包特效。
- [x] ~~新手夢境暫鎖尼德霍格（`DreamTutorialFlow.DebugForceBloodlineId`＝72）~~：2026-12-29 作者測完，已改回 0（隨機）。
- [ ] **作者**：實機看魔狼爪（道具 **71**）打中怪／牆的新火團：大小、五道同時命中會不會太亮。
- [ ] **作者**：法夫納 attack 出手幀手臂擋臉，要不要重出；龍奴走路龍爪變鞋子、尼德霍格走路肩甲尖刺忽有忽無，要不要重出。
- [x] ~~燃燈記憶熾龍頁、宣傳圖換成新造型~~ → 2026-12-29 整頁重做，已放進遊戲、中英文宣傳圖重出。
- [ ] **作者**：實機看燃燈記憶熾龍頁（三個角色疊合的位置、切換選中時的描邊、寬螢幕外圈）。
- [x] ~~Q 版的法夫納還是舊造型~~ → 2026-12-29 照新造型重畫並收錄。

---

## 逐步移除特效包（2026-12-29 建立，作者之後自己安排）

作者 2026-12-29：既然 GPT 圖＋自己的 shader 做得出來，想把特效包的特效慢慢換掉。

**怎麼做**：做法與零件見 [DIPAN_VFX.md](DIPAN_VFX.md)，火焰範例見 [GROUND_SPIKE.md](GROUND_SPIKE.md) §5c。先看**整把武器連發起來**的感覺再重做，不要只看單張圖；先出新舊對照預覽，作者過了再裝。能共用就共用：火系打中可直接填 `HitBurstID`＝6。

**盤點方法**：遊戲裡的圖跟 `DipanProj_MapEditor/Effects/` 逐張比輪廓；武器子彈圖放大過 4 倍、比不出來，改看 [EFFECT_WEAPONS.md](EFFECT_WEAPONS.md) 等文件的來源紀錄。下面的編號沒特別寫都是 VfxTable。

### 已換掉

- [x] 尼德霍格之怒 113／114、焚獄炎杖 69：沿路火焰＋打中火團。
- [x] 魔狼爪 71：打中火團（**子彈本身的焰刃 `magicWolfSlash` 還是特效包 `pj1_slash`**）。
- [x] 39 熔岩爆：尼德霍格不再使用，由焚天龍影取代（天狼焚爪 64 發射時還在用，圖先留著）。
- [x] 40 蟲皇咬擊：2026-12-30 由蟲龍捲取代，沒有人在用了（VfxTable 40 與素材還留著，可以刪，刪前跟作者確認）。
- [x] 48 地獄火柱：表與素材都已移除（素材在專案根 `_to_delete/`）。

### 沒人用、可以直接刪（刪前跟作者確認）

- [ ] **17** 紅色地上火焰 `GroundFire_Red/`：魔狼爪換掉後就沒人用。
- [ ] **30** 變身煙塵 `TransformSmoke/`、**31** 變身電弧 `TransformAura/`、`TransformLightning/`：變身已改血球。
- [ ] **33** 芬里爾火焰腳印 `BloodlineTrail/FenrirFire/`、**37** 化神期青雷 `BloodlineAura/DivineForm/`：都已被新特效取代。
- [ ] **32** 該隱電弧、**34／35** 泰坦踏地：圖早就不在了，只剩表上的空列。
- [ ] **12** 箭頭往上 `ArrowUp/`、**14** 警告 `Warnning/`、**15** 綠色火焰 `GreenFire/`：資料表、地圖、程式常數都沒掃到使用者，刪前再搜一次。
- [ ] **45** 骨牢 `BoneCage/`：已改用正式骨牢圖，只剩 `PlayerBind` 的退路會讀（觸發器參數 `cageVfxId` 有填才走）。
- [ ] `Weapon/animation/iceWolfSlash/`：冰狼爪改名魔狼爪後就沒用。
- [ ] **1** 爆炸：這一列沒人用，但圖 `Explosive/` 跟 **43** 共用，**只能刪列、不能刪圖**。**8** 沙土爆炸 `FloorExplosive/` 也沒人用。兩者來源待確認。

### 武器：打中、沿路、發射

- [ ] **火／爆炸**（最容易，先試 `HitBurstID`＝6 或爆炸表其他列）：**50** 隕石砸地（焚天火雨 61）、**55** 十字爆（霹靂火彈 46）、**58** 血火爆（血火咒 49、夏綠蒂 73／74、艾爾文 76）、**60** 路西法之怒 78、**61** 饕餮印 79、**63** 機關塔炮彈 81。
- [ ] **爪／血／咬**：**22** 血月鬼爪（21、63）、**46** 烈焰狼爪與 **39** 熔岩爆（天狼焚爪 64）、**51** 血花（血滴子 36）、**52** 鬼牙咬合（餓鬼牙符 38）。
- [ ] **雷**：**26** 落雷地爆與雷柱 `SkyLightningColumn/`（九霄雷獄 24、雷雨天罰 66）、**54** 掌心雷電爆 42。
- [ ] **其他**：**23** 幽影突 25、**41** 揚塵（艾爾文 75，另見怪物）、**49** 血鳴碎響（血鳴古鐘 70）、**53** 碎塵（飛蝗石 41）、**56** 骷髏煙（引魂幡 37，跟 7 共用圖）、**59** 屍毒雲（屍毒葫蘆 45，圖在 `GroundEffect/CorpsePoison/`）。

### 武器：子彈圖（`Resources/Weapon/animation/`）

- [ ] 文件有記來源、確定是特效包：血滴子 36、引魂幡 37、餓鬼牙符 38、玄冰針匣 39、柳葉飛刀 40、飛蝗石 41、掌心雷 42＋電弧 48、無間輪 43、落星羅盤 44、屍毒葫蘆 45、八卦護身印 47、血火咒 49（掌心雷重新上色）、魔狼爪 71、夏綠蒂血球 73／74、艾爾文衝擊波 75／76、萬魂鬼手 77。

### 血統

- [ ] **36** 泰坦環繞碎石、**38** 應龍水球（應龍水珠 72 的本體）。

### 怪物、系統、地面法陣

- [ ] **怪物與頭目**：**7** 死亡煙、**10** 召喚煙（武器 13～15 與血牙各房間地圖也用）、**11** 榕樹妖地刺、**13** 箭頭往下（地刺預警）、**16** 紅鬼火、**41** 踐踏揚塵、**42** 自爆火球、**44** 拖行沙塵、**62** 機關塔出場煙。
- [ ] **玩家與場景**：**5** 地上物破壞、**27／28** 集氣藍光與紅光、**29** 喝藥。
- [ ] **地面法陣**（GroundEffectTable）：**3** 虛空吞口與 **11** 古神黑洞（共用 `VoidMaw/`）、**6** 冰封法陣、**7** 死字咒。

### 來源待確認（素材庫比不到，可能是改過色或另外找的圖）

- [ ] **2** 冰凍 `Frozen/`（1、30、32、39 等武器）、**4／47** 火球 `FireBall/`（火焰噴射器 7、龍息 62）、**43** 炮彈爆炸 `Explosive/`（34、44）、**57** 血月鬼爪命中 `BloodClawHit/`（誅魔之刃、太歲彈）、**6** 傳送點舊圖 `Teleport/`（已有 shader 版，只當退路）。
- 不必換：**64** 太歲彈爆裂是 AI 自製；GroundEffect 8／9 焚地是自繪，而且已改用 shader 火。
