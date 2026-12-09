# 資源載入與載入頁 (Resource Loading & Loading Screen)

> 返回 [文件總覽](README.md)｜地圖載入器見 [MAP_LOADER_SETUP.md](MAP_LOADER_SETUP.md)；多圖串接見 [MAP_SYSTEM.md](MAP_SYSTEM.md)；UI 框架見 [UI_SYSTEM.md](UI_SYSTEM.md)。

地圖資源（背景、地磚、地上物、怪物圖）走「執行期從磁碟載 PNG → `Texture2D.LoadImage`」的素材管線（`MapSpriteLoader`）。這是**同步**操作，一次全載會卡住主執行緒。本頁說明把載入改成**分幀 + 載入頁**的做法。

---

## 問題：進場／換圖會凍住一下

原本 `MapManager` 載圖是**同步**的：`LoadMap()` 在同一幀把背景、地磚、每個地上物（逐張讀 PNG、解碼、掃 alpha 算碰撞框）、牆碰撞、怪物全部建完。地上物一多，那一幀就會明顯卡住（進場／換圖凍住數百毫秒～數秒）。

---

## 解法：分幀載入 + 載入頁（兩者一起）

> 重點：**真正解卡的是「分幀」**，載入頁只是遮住過程。只貼載入頁、底下還是同步載，畫面一樣會凍——所以兩者一起做。

### 1. 分幀載入（`MapLoader.LoadMapRoutine`）

`MapLoader` 新增 `LoadMapRoutine(path, onProgress)` 協程版（與同步 `LoadMap` 走同一批建構方法）：

- 階段間 `yield`：背景 → 地磚 → **地上物（分批建）** → 牆碰撞 → 傳送點。
- 地上物是最重的一段（逐張載圖＋alpha 掃描），改成**每幀建 `objectsPerFrame` 個**（預設 8，Inspector 可調）。
- 透過 `onProgress(0~1)` 回報進度；結果寫進 `LastLoadOk`（呼叫端判斷成敗）。
- 同步 `LoadMap` 保留（給 `loadOnAwake` 測試用、向下相容）。

### 2. 載入頁（`LoadingPanel`，UI Overlay 層）

`Assets/Scripts/UI/Panels/LoadingPanel.cs`，建在既有 UI 框架（見 [UI_SYSTEM.md](UI_SYSTEM.md)）上：

- **Overlay 層**：壓在所有 UI（含 HUD）之上。
- `BlocksGameplayInput = true`：載入期間鎖玩家輸入（`PlayerController` 已遵守此旗標）。
- `PausesGame = false`：**不暫停**——分幀載入靠協程逐幀推進，暫停會讓逐幀 `yield` 停擺。
- 顯示**該關卡的載入圖**（`Resources/Loading/<module>.png`，找不到退純黑底）+ 底部進度條 + 百分比。
- **進度條＝美術素材（2026-07-18）**：`Resources/UI/LoadingBarPanel/`（底框蓮花吊飾＋深色軌道、金色填充、金色端蓋），錨在畫面底部中央。進度用 **RectMask2D** 遮罩裁切金色填充＝可見右緣＝遮罩寬度，金色端蓋放在同一個寬度上 → **端蓋一定黏在金條尾巴**（別用 `Image.Filled`，裁切邊會跟算出的端蓋對不上）。兩張素材沒畫在對齊位置（底框軌道 y[52,120]、金填充 y[78,180]），填充要**垂直壓成軌道高(×0.667)＋頂端對齊**才落進軌道。「載入中…XX%」用**預設字型**＋燙金漸層（新增 `UIVerticalGradient` BaseMeshEffect）＋暗描邊。版面常數 `BarWidth`/`BarBottomMargin`(越大越高)/`PercentGap`(越小越低)可調。
- 全程式建構、零 prefab，圖走 `Resources`（同 `UIBuilder` 慣例）。

### 3. 串接與「module 級預載」（`MapManager.LoadMapRoutine`）— 很重要

**設計原則：讀取頁只在「進入新大地圖（module）」時出現；同一個 module 內房間互跳不出讀取頁。**

因為資源是「每張圖用到才載」，若每次換圖都彈讀取頁，RedBridalGown 內房間互跳也讀取＝很怪。改成**依 `module` 分兩條路徑**（`MapManager` 記著 `_loadedModule`，`row.module != _loadedModule` 即為「進入新 module」）：

**A. 跨 module（進入新大地圖，如 Main→RedBridalGown、回 Main、首次進場）：**
1. 開 `LoadingPanel`、`SetModule(row.module)`，**立刻開始載**。載入頁沒有刻意的停留時間（2026-12-08 作者定：原本先固定等 2 秒，已拿掉；載完就關，載得快就一閃而過）。
2. `ClearTransientGameplay()` 清暫態物件。
3. **預載整個 module 資源**：`mapLoader.PreloadModuleRoutine(module, …)`——把 catalog 內屬於該 `module`＋`Main`（共用）、**而且是 `MapLoader` 自己會用的**（背景、地上物）每筆圖先解碼快取。進度 0~0.4。
   ⚠ **怪物序列圖、主角序列圖、立繪（`Talk`）、劇情大圖（`Drama`）不在這裡載**：它們各有自己的 `MapSpriteLoader`、快取不共用，在這裡解等於白做（`MapLoader.IsUsedByMapLoader`，PROBLEMS **E51**）。分幀用時間預算：每幀做滿 `PreloadFrameBudgetMs`（10ms）才讓出。
   **背景另有規則（2026-12-09）**：只載「這個 module 的地圖實際引用到的背景」——`MapManager` 用 `MapTable.RowsOfModule` 列出地圖、`MapLoader.CollectBackgroundIds` 讀各檔的 `backgroundId`（不看背景放在哪個 module 的資料夾；任何一張地圖檔讀不到就退回「module＋Main 的背景全載」）。背景貼圖走 `MapSpriteLoader.GetBackgroundTexture`：不留 CPU 副本、不能讀像素。
3b. **怪物序列圖**：`MonsterSpriteLibrary.PreloadModuleRoutine`——解碼每一幀、算腳底與影子錨點（2026-09-23）。進度 0.4~0.5。
3c. **怪物外觀預熱**：`MonsterSpriteLibrary.PrewarmModuleRoutine`——對每一列「圖屬於本 module」的 MonsterData 走 `MonsterController.PrewarmVisuals`，用**跟生怪完全相同的參數**把各動作 Sprite、碰撞框像素框、外觀元件的共用資源（血衛士的血霧材質）先建好（2026-11-07，PROBLEMS **E45**）。進度 0.5~0.6。
4. 分幀建目標圖 `mapLoader.LoadMapRoutine`。進度 0.6~0.95。
4b. **玩家外型預熱**（2026-12-09）：`MapManager.PrewarmPlayerSkinRoutine`——只有玩家還沒生出來的那一次（開遊戲後第一次進圖）有事做，先載 prefab 預設外型與存檔血統。⚠ 參數要跟 `PlayerController.Start`／`SetBloodline` 傳給 `PlayerAnimator.Setup` 的一致，否則預熱的快取對不上。
5. 放玩家／相機／氛圍／場景特效／怪／觸發點（`PlaceAndSetup`）。
6. `_loadedModule = row.module`；關 `LoadingPanel`。

**B. 同 module（房間互跳）：**
- **不出讀取頁**。因為資源已在進 module 時預載、全在快取，直接**同步** `mapLoader.LoadMap()` 快速建圖（命中快取、很快）→ `PlaceAndSetup` → 即時切換。

`_loading` 旗標擋重入（傳送 watcher 在載入期間又觸發會被忽略）。首次進場（`_loadedModule` 為空）＝跨 module，一定出讀取頁（`UIManager` 由 `UIBootstrap` 在 `BeforeSceneLoad` 就建好）。

> **記憶體取捨**：預載＝把整個 module 的圖解碼常駐記憶體，換到別 module 也不會自動釋放（為了房間互跳零讀取）。若記憶體吃緊，可加「離開 module 時清掉上一包快取」。
>
> **怪物**：貼圖（3b）與 Sprite／碰撞框／外觀共用資源（3c）都在讀取頁做完。⚠ **只解貼圖不夠**——Sprite.Create 預設建「貼合外形」的網格，要讀整張圖的透明度算輪廓，一種怪上百張全擠在牠第一次被生出來的那一幀（第二波才登場的怪種＝換波卡頓）。⚠ 生怪的參數（逐動作倍率、飛行旗標、AttackOffsetX／FootLock…）若改了，`MonsterController.PrewarmVisuals` 要跟著改，否則預熱的快取 key 對不上、又會回到生怪時才建。外觀元件若在第一隻生出來時才 `Resources.Load` 東西，也要在 `PrewarmVisuals` 裡暖（目前只有 `BloodMistVisual.Prewarm`）。

---

## 載入圖怎麼放

- 路徑：`Assets/Resources/Loading/<module>.png`（例：`Loading/Main.png`、`Loading/RedBridalGown.png`）。
- 依**關卡 module 名**命名，`LoadingPanel.SetModule` 自動對應；找不到用純黑底。
- 建議尺寸 **1920×1080（16:9）**，對齊 UI 參考解析度；匯入型別需為 **Sprite**。

---

## 可調參數

| 在哪 | 欄位 | 預設 | 說明 |
|---|---|---|---|
| `MapLoader` | `objectsPerFrame` | 8 | 地上物每幀建幾個（小=每幀更輕但載較久、大=快但每幀較重） |
| `MapLoader` | `PreloadFrameBudgetMs`（程式常數） | 10 | 預載時每幀最多做幾毫秒 |

---

## 覺得讀取變慢時怎麼查

Console 會印兩行秒數：`[MapLoader] 已預載 module…耗時 X 秒（略過：…）` 與 `[MapManager] 進入 module…載入耗時 X 秒`。
預載那行的「筆數」如果突然變多，先懷疑有新的素材分類或新系統的圖被算進來（PROBLEMS **E51**）。

## 會拖慢載入的素材規範（2026-12-08 盤點）

素材是執行期解 PNG，載入時間大致跟**解出來的像素數**成正比。尺寸總表見 [PERF_QUALITY_AUDIT.md](PERF_QUALITY_AUDIT.md) §4，這裡只列跟載入有關的：

- **`Main` 是每次都載的共用包**：只有某關才用的背景、地上物、怪，一律放 `Modules/<module>/`。
- **序列圖畫布**：主角與一般怪 256×256；只有大體型才用 512×512（每幀 4 倍成本）。內容盡量撐滿畫布、少留白。
- **序列圖幀數**：每個動作 ≤25 幀。
- **長寬用 4 的倍數**（256／512／1024…，不要 500、1448×1086）：之後要改成壓縮貼圖時才壓得了。
- **背景**：總像素 ≤25M（§4.1）；背景沒有透明，輸出時不要帶 alpha 通道。

現況與待清的項目在 [TODO.md](TODO.md)〈載入時間〉。

## 之後可做

- **背景只載起始房、其餘進場後非同步載**：血狂之爭 10 張背景 92 Mpx，仍佔它那包的一半以上。同 module 換房是同步建圖、沒有讀取頁，所以不能單純「換房才載」（25M 像素當場解會停一下）；要做得用非同步解碼（例如 `UnityWebRequestTexture`），並保留同步退路。
- **長期：改走 Unity 匯入資產**（AssetBundle／Addressables 的壓縮貼圖、可非同步），執行期解 PNG 是最慢的路。

- **開場 Intro 期間預載**：利用開場漫畫／墜落動畫那段時間，在背景把第一關先載好，進 `MainScene` 就不必當場載（體感最佳）。
- 大底圖 / 大量家具的 `Texture2D.LoadImage` 仍是同步解碼，必要時再做更細的分批或快取策略。

---

## 相關檔案

- `Assets/Scripts/UI/Panels/LoadingPanel.cs` — 載入頁。
- `Assets/Scripts/Map/MapLoader.cs` — `LoadMapRoutine` / `BuildObjectsRoutine` / `PreloadModuleRoutine`（module 預載）/ `LastLoadOk` / `objectsPerFrame`。
- `Assets/Scripts/Map/MapManager.cs` — `LoadMapRoutine`（跨/同 module 分支）/ `PlaceAndSetup` / `_loadedModule` / `_loading`。
- `Assets/Resources/Loading/<module>.png` — 各關卡載入圖。

---

*建立於 2026-06-30：地圖載入改「分幀 + 載入頁」——解決進場／換圖同步建圖造成的凍住。*
*更新於 2026-07-02：改成 **module 級**——跨 module（進大地圖）才出讀取頁並預載整包資源；同 module 房間互跳命中快取、同步快速建圖、不出讀取頁。*
*更新於 2026-12-09：背景只載本 module 地圖用到的、背景不留 CPU 副本、玩家外型進讀取頁預熱。*
*更新於 2026-12-08：預載排除主角序列圖／立繪／劇情圖、拿掉載入頁固定停留 2 秒（`loadingScreenHoldSeconds` 欄位已刪）、分幀改時間預算（PROBLEMS E51）。*
