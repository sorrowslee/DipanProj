# 踩坑記錄與解法 (Problems & Solutions)

> 返回 [文件總覽](README.md)
>
> **給接手的人/AI:**
> 1. **第一次看這個專案的文件時,先把這份從頭看一遍**——很多「看起來很怪」的問題這裡已經有答案,別重複踩。
> 2. **以後每遇到一個新坑,就在這裡新增一則**,格式:`症狀 → 原因 → 解法`。寫清楚當下的現象,未來的人才搜得到。

每則用同一個格式:**症狀 / 原因 / 解法**。


## 分類索引（找特定編號一律用「搜尋」，例如搜 `E11`）

| 代號 | 分類 | 編號範圍與備註 |
|---|---|---|
| A | 打包與部署 (Build & Deploy) | A1~A10（A3、A9 已淘汰，原文封存、存根在原位） |
| B | 地圖載入 (Map Loader) | B1~B18 |
| C | 地圖編輯器 / 素材同步 | C1~C16（⚠ C6/C7 排在 C1 前面） |
| D | 存檔 / 常駐單例 (Save & Persistent Singletons) | D1~D25 |
| E | 效能 / 顯示 (Performance & Display) | E1~E54（⚠ E21 誤植在 J 段開頭、E31 誤植在 F 段開頭，都維持原位不搬；E36/E37 接在 E31 前面；E38、E39 在 E 段本體結尾；E40~E44 接在 E39 之後、E36 之前；E45 接在 E44 之後；E46 接在 E45 之後；E47 接在 E46 之後；E48 接在 E47 之後；E49 接在 E48 之後；E50 接在 E49 之後；E51 接在 E50 之後；E52 接在 E51 之後；E53、E54 接在 E52 之後） |
| F | 戰鬥 / 傷害 (Combat) | F1~F49（F49 接在 F48 之後；⚠ G 章整段插在 F3 與 F4 之間；**F27 在 G 章之前、F26 之後**；F28 接在 F27 之後。**F28 其實是顯示問題偽裝成碰撞問題**；F29 接在 F28 之後、F30、F31 接在 F29 之後；F32 接在 F31 之後；F33~F37 接在 F32 之後；F38~F40 接在 F37 之後；F41 接在 F40 之後；F42 接在 F41 之後；F43 接在 F42 之後；F44 接在 F43 之後；F45 接在 F44 之後；F46 接在 F45 之後；F47 接在 F46 之後；F48 接在 F47 之後） |
| G | 角色圖像 / 序列化 (Character Visuals & Serialization) | G1~G32（位置在 F3 之後）；**G13 在 F26 之後、H 段標題之前；G14~G18 誤接在 H 段標題之後、H1 之前**（維持原位不搬）；G19 接在 G18 之後；G20 接在 G19 之後；G21、G22 接在 G20 之後；G23 接在 G22 之後；G24 接在 G23 之後；G25 接在 G24 之後；G26 接在 G25 之後；G27 接在 G26 之後；G28 接在 G27 之後；G29 接在 G28 之後；G30 接在 G29 之後；G31 接在 G30 之後；G32 接在 G31 之後。**G6、G9、G20 已淘汰**（2026-12-07 攻擊改出手幀制），原文封存、存根在原位 |
| H | 流程 / 存讀檔 (Game Flow & Save UI) | H1~H2 |
| I | 開發環境 / 工具（Cowork 橋接器） | I1~I12 |
| J | 螢幕特效 / 進場過場 (Screen FX) | J1~J6 |
| K | 互動 / 拾取 (Interaction & Pickup) | K1~K5 |
| L | 資料表 / CSV (Data Tables) | L1~L5 |

> ⚠ 編號**不保證依閱讀順序遞增**（歷史造成，維持現狀）。新增條目：放進所屬分類、編號接該分類目前最大號；**永不重編號、永不重用舊編號**——全專案文件與 PROGRESS 大量引用這些編號。條目淘汰時整則原文搬 [archive/PROBLEMS-archive.md](archive/PROBLEMS-archive.md) 並在原位留存根（規則見 [DOCS_GUIDE.md](DOCS_GUIDE.md)）。

---

## A. 打包與部署 (Build & Deploy)

### A1. Windows 版打包出來 `_Data` 缺核心資料(開遊戲跳 `Data folder not found`)
- **症狀**:`Build and Deploy` 顯示成功、`errors=0`,但 `Builds/Windows_Test/DipanProject_Data` 裡**只有 `Managed / Plugins / Resources / StreamingAssets / app.info / boot.config`**,**沒有 `globalgamemanagers` / `data.unity3d` / `level0` / `resources.assets` / `sharedassets0.assets`**。Windows 端開遊戲跳「Data folder not found」。
- **原因**:**增量打包沿用了舊的不完整資料**。某台第一次打包失敗(例如當時 Windows 模組沒裝好),留下壞的 `_Data` 與被汙染的增量快取 `Library/Bee`;之後 Unity 判定「只有 script 變」→ 做 **script-only / 增量打包,不重建 player data**,一直沿用那份壞資料。log 特徵:`player data was not rebuilt`、`Do a clean build`、`Run script only build`、`2 items updated`。
- **解法**:做一次 **clean build**。手動:關 Unity → 刪 `DipanProj_Main/Builds/Windows_Test` 與 `DipanProj_Main/Library/Bee` → 重 build。**已自動防呆**:`BuildScript` 現在於正常打包後檢查 `_Data`,缺核心資料就**自動清輸出 + `BuildOptions.CleanBuildCache` 重建一次**。

### A2. `Build target 'StandaloneWindows64' not supported`
- **症狀**:打包 Windows 版時 Console/Editor.log 出現此例外(常在 Postprocess 階段);或 `IsBuildTargetSupported` 為 false。
- **原因**:這台 Mac 沒裝(或裝不完整)**Windows Build Support (Mono)** 模組,且必須對「正在開這專案的那個 Unity 版本」安裝。
- **解法**:Unity Hub → Installs → 對 `2022.3.62f3` Add Modules → 勾 **Windows Build Support (Mono)** → **完全關閉再重開** Unity。`BuildScript` 現在會先檢查,沒裝就擋下並提示。

### A3. 部署 `git push` 失敗 / `fatal: not a git repository`（⚠️ 已淘汰情境，原文已封存）
> **2026-07-03 起部署改用 itch.io + butler，build 不再進 git，本坑不再發生**（新流程見 [DEPLOY.md](DEPLOY.md)）。原文照錄於 [archive/PROBLEMS-archive.md](archive/PROBLEMS-archive.md)。編號 A3 保留、永不重用。

### A4. Windows 端「檔案都在、還是跳 Data folder not found」
- **症狀**:`exe` 與 `DipanProject_Data` 看起來都在,仍報錯。
- **原因**:(a) `exe` 與 `_Data` **不在同一層**(解壓多包了一層、或被分到不同層);或 (b) `_Data` 其實不完整(見 A1)。
- **解法**:確保 `DipanProject.exe` 與 `DipanProject_Data/` **平行同層**。用 zip 傳時:Mac 端進資料夾「裡面」全選再壓;Windows 端用 **7-Zip 解到短路徑**(內建解壓器對深路徑/巨量小檔會靜默漏檔)。

### A5. Console 中文變成 `??????`
- **症狀**:`Script Output` 那行的中文顯示成一堆 `?`。
- **原因**:`BuildScript` 用 Process 讀腳本輸出時沒指定編碼(預設非 UTF-8)。
- **解法**:已修——`ProcessStartInfo.StandardOutputEncoding/StandardErrorEncoding = UTF8`。

### A6. 抓不到「這次打包」的 Editor.log
- **症狀**:`grep ~/Library/Logs/Unity/Editor.log` 找不到 build 內容,或內容是別的專案(例如 `DipanProj_MapEditor`)。
- **原因**:`Editor.log` 只留**最近一個 Unity 視窗**的紀錄,會被其他專案/關閉動作覆蓋。
- **解法**:在「正確那個 Unity 視窗」用 Console `⋮ → Open Editor Log` 看這次打包紀錄;若要乾淨完整的 log,可暫時用批次模式 `Unity -batchmode -quit -projectPath <主專案> -executeMethod BuildScript.BuildAndDeploy -logFile <輸出檔>`(注意這會跑完整部署)。

### A7. 終端機貼上多行指令報 `no such file or directory`(路徑明明存在)
- **症狀**:貼上含 `\` 換行或從聊天複製的指令,zsh 把「路徑+參數」當成一個檔名。
- **原因**:複製時混入**不換行空格(non-breaking space)**或行尾 `\` 被破壞。
- **解法**:用**單行指令**,或寫成 `.sh` 檔執行;最保險是「`bash ` 後把檔案**拖進終端機**」讓系統補正確路徑。

### A8. 批次模式 log 出現 licensing 紅字(`Access token is unavailable` / `Pro License: NO`)
- **症狀**:批次模式(`-batchmode`)打包的 log 開頭有授權相關訊息。
- **原因**:批次模式 + Personal 授權的**正常現象**,與打包成敗無關。
- **解法**:忽略。真正的失敗看 BuildStep 與 `_Data` 是否完整。

### A9. `git push` 被拒：`File ... exceeds GitHub's 100 MB limit`（⚠️ 已淘汰情境，原文已封存）
> **2026-07-03 起部署改用 itch.io + butler，build 產物不再進 git，本坑不再發生**（見 [DEPLOY.md](DEPLOY.md)）。原文照錄於 [archive/PROBLEMS-archive.md](archive/PROBLEMS-archive.md)——其中「壓縮 build 貼圖」（Max Size／Crunch、`Resources.Load` 吃匯入設定而 `StreamingAssets` 不吃）仍是縮小 build 體積的有效一般參考。編號 A9 保留、永不重用。

### A10. build 開機直接播漫畫、墜落後全黑（或反過來：完全看不到開場）— 場景順序
> **2026-07-03 更新**：加了「標題流程」後，開機**場景 0 改成 `MainScene`**（不再是 Intro）。以下依新設計。
- **症狀**:
  - **開機直接播開場漫畫、墜落動畫結束後一片黑**（不是從標題開始）→ Intro 被排成場景 0 了。
  - 或反過來：**新建遊戲時看不到開場** → Intro 根本沒包進 build。
- **原因**:build 的**第 0 個場景 = 開機載入的場景**。標題流程要求開機停在 `MainScene`（由 `GameFlowManager` 顯示標題），Intro 只在「新建遊戲」時才被載入。若 Intro 排第 0：開機直接跑 Intro 的漫畫→墜落，墜落後 `LoadScene("MainScene")`，但 `GameFlowBootstrap` 開機已把 `MapManager.SuppressAutoStart` 設 true、又沒經過「新建」流程去解除它 → MainScene 的 MapManager 不啟動 → **全黑**（同 H1 的根因，因開機場景錯而重現）。
- **解法**:`BuildScript.cs` 的 `options.scenes` 要含兩個、且 **`MainScene` 排第 0、`Intro` 第二**：`{ "Assets/Scenes/MainScene.unity", "Assets/Scenes/Intro.unity" }`（`BuildWindows` 與 `BuildMacLocal` 兩個方法都要一致）。Intro→MainScene 是用**場景名稱**載入（非 build index），所以順序不影響開場鏈的接續。

---

## B. 地圖載入 (Map Loader)

### B1. 編輯器顯示可走、遊戲卻走不過去
- **症狀**:編輯器可走疊加是綠的,遊戲裡角色卻被擋。
- **原因**:早期版本用 environment trigger 當「玩家阻擋」來源,與可走層不同步就會打架。
- **解法**:已改為**玩家能不能走一律以可走層為準**。**牆/水的判定**(2026-06-25 更新):可走層改成**三態子格**——`'0'` 可走 / `'1'` 牆(擋＋反彈子彈) / `'2'` 水/坑(擋腳、子彈穿過),直接在編輯器「可走」工具塗。舊的 environment 牆 trigger 已徹底移除(不再有 bitmap＋trigger 兩層不同步的問題)。見 [MAP_LOADER_SETUP.md](MAP_LOADER_SETUP.md)、[MapEditor_DESIGN.md](MapEditor_DESIGN.md)。

### B2. 雷射 / 火焰噴射器打不爆地上物
- **症狀**:子彈能破壞家具,雷射類不行。
- **原因**:彈道系統的 `LaserBeam` 原本只回報「敵人」命中,把 Environment 當不可破壞的牆,不回報傷害。
- **解法**:`LaserBeam` 新增 `OnBeamEnvironmentTick` 環境命中回呼;傷害統一走 `IDamageable`。見 [DESTRUCTIBLE_OBJECTS.md](DESTRUCTIBLE_OBJECTS.md)。

### B3. 改了地圖/素材,遊戲沒更新
- **症狀**:在編輯器存了地圖或加了素材,主遊戲跑起來沒變。
- **原因**:主遊戲 runtime 讀的是 `StreamingAssets/MapAssets`,不是編輯器專案;沒同步就不會更新。
- **解法**:`Project Tools → Sync Map Assets`(會從編輯器拉地圖 + 推素材進 StreamingAssets)。見 [MAP_LOADER_SETUP.md](MAP_LOADER_SETUP.md)。

### B4. 連鎖閃電打地上物卻打不壞(同類:新武器只搜 EnemyLayer 都會中這個)
- **症狀**:連鎖閃電碰到可破壞家具,家具不會壞;閃電把家具當牆擋住、不結算傷害。
- **原因**:`ShootChain` 的目標搜尋只用 `EnemyLayer`,而可破壞地上物在 **Environment 層**,所以根本不會被列為連鎖目標 → 碰到只當牆停住。**任何新武器若自己做目標搜尋、只搜 EnemyLayer,都會犯一樣的錯**(對照規範:任何能造成傷害的武器都要能破壞地上物,見 [DESTRUCTIBLE_OBJECTS.md](DESTRUCTIBLE_OBJECTS.md))。
- **解法**:搜尋遮罩改成 `EnemyLayer | EnvLayer`,再用 **`IDamageable` 過濾**(怪物與可破壞家具都實作它,純牆沒有 → 自動排除、不浪費跳躍)。傷害一律走 `ApplyDamage` → `IDamageable`。已修(`FindNearestDamageable` + 首段擋路家具當首節點)。

### B5. 命中迸發子武器(SubWeaponOnHit):打到牆壁不會生出子武器,打怪/家具卻會
- **症狀**:蜂巢彈打到怪或家具會迸出飛劍,打到**牆壁**卻沒有(看起來沒生出來)。
- **原因**:子武器生成在「命中點」=牆面**表面上**,而每顆子彈一生成會做一次 `CheckSpawnOverlap`(處理「起點卡在 collider 內」)。子武器生在牆面內 → 立刻判定撞到牆 → 不穿透就**當場銷毀**。牆是實心永遠在,所以必中;家具會被母彈炸掉、怪是小圓,子武器剛好閃過或目標已消失,才偶爾正常 → 造成「打牆不會、打怪/家具會」的不一致。**任何「在命中點生成新子彈」的機制都會犯這個雷**。
- **解法**:把子武器生成點**沿命中面法線往外推**一段(至少蓋過子武器自己的判定半徑),生在牆面外的空地就不會被自己的重疊檢查瞬殺。已修(`TryTriggerSubWeapon` 內 `spawnPos + baseDir * max(0.35, subRadius+0.2)`)。同理拋物線/雷射反彈也都用 `point + normal * 偏移` 避開起點重疊。

### B6. 地圖一放大,進這張圖要等數十秒(進場凍住)
- **症狀**:把某張地圖在編輯器放大很多後,進入該圖要等幾十秒才動;小地圖正常。
- **原因**:牆碰撞 `MapLoader.BuildCompositeFromCells` 原本**一個牆「子格」就 `AddComponent<BoxCollider2D>()` 一次**,全掛同一物件再 `CompositeCollider2D.GenerateGeometry()`。子格數 = `width × height × walkSubdiv²`,放大後爆量;且**放大時新增的整片空白區域常被預設塗成牆(`'1'`)**,等於整張圖幾乎全是牆。實測 90×50、subdiv 4 的圖 → 72,000 子格、其中 65,856 格是牆 → 對同一物件連加 6.5 萬個 collider 元件 + 6.5 萬格幾何合併,就是那數十秒。成本與牆格數成正比。
- **解法**:兩條一起。① **資料面**:別把放大出來、玩家到不了的整片區域塗成牆,只描可走區邊界一圈即可。② **程式面**:`BuildCompositeFromCells` 改成**橫向 run-length 合併**——同一列連續的牆格併成一條長 box 再餵 composite。因為 `CompositeCollider2D`(geometryType=Polygons)本來就把相鄰 box 併成同一塊外框,**合併後的物理外形與 `hit.normal`(反彈)與逐格版完全一致**,且專案沒有任何程式引用個別牆 collider,所以零行為變化。實測同圖 box 數 **65,856 → 324(約 203 倍)**。(新增 `AddRunBox` 輔助方法;build 時印 `N 子格 → M 條合併 box` 方便核對。)
- **注意**:此優化只解決「建碰撞」的卡頓,**不縮減底圖過大的資源載入**(背景大圖、家具逐張同步解碼仍是另一塊,見資源載入分析)。

---

### B7. 新的接觸/範圍傷害用 OverlapCircle 找目標，貼身重疊時漏抓（且不對稱：A 打得到 B、B 打不到 A）
- **症狀**：加陣營制後，敵人接觸傷害打得到玩家召喚的友軍，**友軍撞上敵怪卻打不死牠**（明明看起來重疊了）。兩邊用同一支 `EnemyContactDamage`、邏輯對稱，卻只有一方生效。
- **原因**：改用 `Physics2D.OverlapCircle`/`OverlapCircleNonAlloc` 找敵對目標。專案全域 **`queriesStartInColliders = 0`（false）**（`ProjectSettings/Physics2DSettings.asset`），這會讓 overlap/cast 查詢**略過「重疊在查詢起點」的 collider**。兩隻怪深度重疊時，各自的中心可能落在對方 collider 內 → 被對方的查詢排除；因兩者大小/相對位置不同，常常變成「一方抓得到、另一方抓不到」的不對稱漏抓。（同一個雷/同雷射砲口貼身怪打不到，PlayerController 有註解、記於本檔他處。）
- **解法**：接觸/貼身傷害**別用 OverlapCircle 找目標**。改維護一份全場怪物登記表（`MonsterController.Active`，OnEnable/OnDisable 進出），逐一用 **`Physics2D.Distance(colA, colB)`** 判重疊——它是兩個 collider 的直接距離運算，**不受 `queriesStartInColliders` 影響**（這也是原本「敵人打玩家」一直穩定的原因，那段本來就用 `Physics2D.Distance`）。玩家目標用 tag 找、怪物目標用登記表濾陣營。**通則**：本專案任何「貼身/重疊」判定優先用 `Physics2D.Distance` 或既有目標清單，不要用 OverlapCircle 當唯一偵測。（2026-07-09 記）
- **再犯（2026-12-07，誅魔之刃 `ChainBladeStrike`）**：飛行連鎖劍的首段命中用 `CircleCast`、找下一隻用 `OverlapCircleAll`——同一個坑換了形狀。症狀是**黑劍插在怪身上不跳、抖一陣子才消失**：怪貼近（或兩幀之間自己走進劍裡）時起點已重疊，CircleCast 看不到牠，劍一直追鎖定那隻的中心、原地抖到飛滿射程；從這隻中心找下一隻時，跟牠疊在一起的怪也被漏掉。解法：`FindNearest` 改成「`OverlapCircleAll` ＋ `MonsterController.Active` 登記表用 `Collider2D.ClosestPoint` 判距離」兩路合併，首段每幀先做一次貼身檢查；順便排除 `IsDead` 的怪（死亡動畫中碰撞可能還開著）。**放慢飛行速度會讓這個坑變明顯**（劍在怪附近停留的幀數變多）。

### B8. 掛在 MapRoot 下的「每幀做事」元件，跨 module 換圖時會多活好幾秒（東西會跟到下一張圖）
- **症狀**：做「怪物出生點每隔 N 秒生一波」時，離開關卡回廣場，**上一張圖的怪會出現在邪佛廣場**，位置還是舊圖的世界座標（可能卡在牆裡）。明明元件掛在 `MapRoot` 下、換圖會隨之銷毀。
- **原因**：「掛在 MapRoot 下＝換圖自動停」這個直覺**只對同 module 的房間互跳成立**（那條路徑是同一幀跑完 `ClearTransientGameplay()` ＋ `LoadMap()`）。跨 module 是協程、橫跨好幾秒：開讀取頁（`LoadingPanel` 刻意 `PausesGame=false`，所以 **`timeScale` 還是 1、`Update` 照跑、`Time.deltaTime` 照走**）→ 停留 `loadingScreenHoldSeconds`（預設 2 秒）→ `ClearTransientGameplay()` 清光場上的怪 → 分幀預載素材（可達數秒）→ **最後**才 `Teardown()` 銷毀舊 MapRoot。中間那一大段舊元件都還活著；而它生出來的怪是 `Instantiate` 到場景根、**不在 MapRoot 底下**，於是躲過那一次清場，一路跟到新地圖。
- **解法**：這類元件的 `Update` 開頭一律加載入中 guard —— `if (MapManager.Instance != null && MapManager.Instance.IsLoading) return;`（`MapMonsterRespawner` 就是這樣做的，另外也擋 `GameFlowManager.IsEndingLevel`，避免過關倒數／死亡等待那兩段「不暫停」的時間還在冒怪）。**通則：不要用「物件掛在 MapRoot 下」當作『換圖就會停』的保證，讀取頁不暫停遊戲。**（2026-08-06 記）

### B9. 地上物「看起來明明有空隙、卻走不過去」；把素材的邊切掉也沒用
- **症狀**：斜擺的屏風、細桿的燈籠、有椅腳的椅子——圖上明明是透明的地方，玩家一走進去就被擋住。作者把素材的邊「切到不能再切」，那塊簍空處還是照擋。另外在**可走層把那幾格塗回可走也完全沒效果**。
- **原因**：兩件事一起造成的。
  ① **地上物擋路靠的是自己身上的 Collider，不是可走層**。可走層的三態子格位元圖只生成「牆/水」的碰撞與 A* 尋徑格（`MapLoader.BuildCellColliders`）；地上物是另外一顆掛在自己 GameObject 上的碰撞（`MapLoader.BuildOneObject`）。兩套系統彼此不知道對方存在，所以塗可走層對地上物零作用。（A* 那邊反過來：`MapNavGrid` 用「位元圖 ∪ 物理 OverlapCircle」聯集，才把家具補進不可走。）
  ② **那顆碰撞是「整張圖不透明像素的外接矩形」**（`MapSpriteLoader.GetAlphaLocalBox`）。外接矩形只由最外圍那**一個**像素決定，所以**只能縮框、不能挖洞**——切邊永遠救不了簍空。實測 `furniture_bamboo_screen2.png`：355×483、外接框 341×463，但**框內只有 58.9% 的像素是不透明的**，其餘 41% 是空的卻照擋；擺放縮放 1.435 之後那顆框有 1.91 格寬 × 2.60 格高。
- **解法**：2026-08-19 起地上物碰撞改成**貼合圖形**——把素材切成子格逐格判斷「這格有沒有畫東西」（`ObjectFootprint` / `FootprintMask`），同一列連續的格併成一條 box，全部 `usedByComposite` 交給 `CompositeCollider2D` 合併成單一外框。遮罩在 `Project Tools → Sync Map Assets` 時烘進 `catalog.json`（只烘 Environment 分類、動畫物件取第一幀），catalog 沒有時遊戲端當場掃當退路。調整入口在 `MapLoader` 的「地上物碰撞」那一組：子格解析度、實心判定門檻、整體內縮。細節見 [MAP_LOADER_SETUP.md](MAP_LOADER_SETUP.md)。
- **三個一起要注意的地方**（改成多顆碰撞後才會出現，漏掉都是靜默壞掉）：
  ① **碰撞一定要掛在物件本身、不能開子物件**——命中判定有兩種寫法並存（`PlayerController` 有 `GetComponent<IDamageable>()` 也有 `GetComponentInParent<IDamageable>()`），掛到子物件上會讓前者找不到 `DestructibleObject`，症狀是「這個東西打不壞」。
  ② **一定要用 `CompositeCollider2D`**：一堆小方框排在一起會留下內部接縫，圓形的玩家貼著表面滑動時會在接縫上拿到一瞬間的斜法線而卡住，子彈反彈方向也會亂跳。牆本來就是這樣做的（`BuildCompositeFromCells` 的註解已寫明合併後外形與 `hit.normal` 與逐格版一致）。
  ③ **「靠旗標中途現身」的物件要整組開關**：`MapObjectRevealer` 原本只收一顆 `Collider2D`，多顆之後只開關其中一顆會變成「東西還沒現身、路卻已經被擋住」（或反過來）。已改成收 `Collider2D[]`，由 `MapLoader` 傳 `go.GetComponents<Collider2D>()`。
- **實作時自己踩到的兩個**（給之後要動這塊的人）：① **「較粗解析度」只能由烘焙解析度降取樣得到，不可以改成直接在該解析度掃**——降取樣是 OR、直接掃是整格算覆蓋率，同一張圖差 10~38%，混用就會變成「有烘/沒烘的機器擋路範圍不一樣」。② **遮罩的最後一欄／最下一列是被截短的**（`cols = ceil(圖寬/格寬)`），建碰撞條時一定要夾回畫布邊界，否則右邊與下邊會多出隱形牆（實測 91 張素材有 27 張中招，屏風 0.227 格、書架 0.254 格），而且形狀會左右不對稱（左上精確、右下外擴）。
- **通則**：**「碰撞範圍」與「可走層」是兩份獨立的真相，不要假設塗了其中一個另一個會跟著變。** 另外，**外接矩形這種「只記得極值」的表示法，天生無法描述凹形**——遇到「調素材調不出來」時先確認資料結構有沒有辦法表達你要的東西，再繼續調圖。（2026-08-19 記）

### B10. 進某張圖就卡在家具中間動不了（而且「改回舊設定就好了」是假象）
- **症狀**：把地上物碰撞的子格解析度從 4 調到 8 之後，一進紅嫁衣書房，角色就出現在中央書架裡面、完全動不了；調回 4 就正常。看起來像是解析度改壞了。
- **原因**：**跟解析度無關。這張地圖沒有放「玩家出生點」(playerSpawn)。** `MapManager.ResolveSpawnPos` 的順序是「具名落點 → playerSpawn → **地圖中心**」，所以退回了地圖中心 (9,-5)，而那裡正好在 `furniture_bookcase3`（中央書架，擺在 8.29,-5.92）的碰撞範圍裡。
  - 兩種解析度**都是生在書架裡面**（實測 (9,-5) 在 subdiv 4 與 subdiv 8 的碰撞內皆為 true）。差別只在物理推不推得出來：subdiv 4 的外框接近一個大方塊，Box2D 沿最短方向把玩家推出去就沒事了；subdiv 8 的外框是階梯狀、凹角多，圓形的玩家容易被相反方向的接觸法線夾住而出不來。
  - **所以「調回 4 就好了」只是把問題蓋住**，不是修好。這類「換個設定就正常」的假象最容易讓人往錯的方向查。
  - 原本的程式只印一則 `找不到傳送落點與玩家出生點，玩家放在地圖中心。`，**沒有提「地圖中心可能在牆裡」**，所以看到 Console 也不會聯想到這裡。
- **解法**：兩件事一起做。
  - **資料**：在地圖編輯器幫缺的地圖補「玩家出生點」。實測 16 張圖有 **9 張沒有**（Main_Square、紅嫁衣的 BridalRoom/Courtyard/Kitchen/LivingRoom1/LivingRoom2/ShrineHall/Storeroom/Study），其中**目前只有書房的中心真的被擋住**——其餘 8 張是「剛好還沒踩到」，只要哪天把家具往中間挪一點就會複製同一個 bug。
  - **程式（已做）**：`MapManager.FreeSpotNear` —— 三條落點路徑（具名落點／出生點／地圖中心）都會再過一次防呆，若被 Environment/Water 擋住就以 0.25 格為一圈往外找最近的空位（最多 4 格），並把 Warning 寫清楚「多半是沒放玩家出生點」。找不到空位則印 Error。
  - ⚠ 這段**必須暫時打開 `Physics2D.queriesStartInColliders`**（專案全域是 false，見 **B7**）——它會讓 overlap 查詢略過「重疊在查詢起點」的 collider，而我們要問的正好就是「這個點是不是在東西裡面」，不打開就會永遠回答「沒被擋」。另外 `autoSyncTransforms` 也是 false，碰撞剛建好要先 `Physics2D.SyncTransforms()` 才查得到。
- **怎麼快速確認**：效能面板 **P → C** 打開碰撞疊層，看玩家的黃圈是不是壓在綠色（地上物）裡面。
- **通則**：**「退回預設值」型的後備路徑要能自我檢查。** 「找不到就放地圖中心」看起來很安全，但它把一個資料缺口變成了一個隨機的物理 bug；而且因為它只印 Warning 不擋人，缺口可以存在好幾個月都沒人發現。（2026-08-19 記）

### B11. 一進新房間就被彈回上一張圖（被怪擊退到傳送點上）
- **症狀**：從書房往上走進客廳2，畫面有一瞬間過去了，然後又退回書房。
- **原因**：**被擊退算成「踩到傳送點」**。`TeleportWatcher` 的落地防抖是「著陸時未武裝 → 玩家離開所有傳送格才武裝 → 之後再踩才觸發」，這在「玩家自己走」的前提下是對的。但客廳2 的怪物就站在落點旁邊：玩家一進門走離傳送格（武裝）→ 還沒看清楚就被怪打、擊退**推回傳送格** → 判定成「踩到」→ 又被送回書房。
- **解法**：`TeleportWatcher` / `CutsceneWatcher` 都加上「**非自主位移不算踩到**」——玩家 `HitReactionHandler.IsKnockedBack` 為真時踩到觸發點，不觸發，**而且解除武裝**。
  ⚠ **只是「跳過這一幀」是不夠的**：擊退結束時玩家還站在那格上，下一幀照樣觸發，只是延後 0.x 秒。解除武裝＝要玩家自己走出去再走回來，正好複用既有的落地防抖語意。
- **過場點（cutscene）比傳送更該防**：它是一次性的（`_fired`），被擊退誤觸等於白白播掉一段只能看一次的演出。
- **鏡頭區（CameraZoneWatcher）刻意不處理**：被擊退進鏡頭區只是鏡頭跟著變，離開就還原，無害。
- **通則**：**「玩家不是自己走過去的，就不該觸發位置型事件。」** 之後若加拉扯／吹飛／輸送帶之類的非自主位移，記得一起加進 `TeleportWatcher.IsPushedAround()`。
- **順帶一提**：這件事**不該用「把怪物挪遠一點」或「調低怪物可見範圍」來修**——前者只是降低機率（其他地圖照樣會踩到），後者是拿全域戰鬥參數解一個局部擺放問題。挪怪物值得做，但那是關卡體驗的理由（玩家一進門還沒看清楚就挨打本身就不好），不是修這個 bug 的手段。（2026-08-19 記）

### B12. 換房後玩家被丟到地圖外面 ／ 換圖那一幀的物理查詢會查到「上一張地圖的牆」
- **症狀**：書房 ↔ 客廳2 互走，回到書房時玩家被放在傳送點上方、完全動不了。Console：`落點 (9.00, -1.50) 被地上物/牆擋住，已挪到 (9.00, 0.50)`——而 **(9, 0.5) 在地圖外面**（地圖 y 範圍是 0 ~ -10）。書房那個位置實際上是空的（可走層算過，半徑 0.4 的圓一個牆子格都沒碰到）。
- **原因**：**`Destroy()` 延到幀尾才生效，而「同 module 房間互跳」整段在同一幀跑完。**
  `MapManager.LoadMapRoutine` 的 else 分支（同 module）走的是**同步版** `mapLoader.LoadMap(row.path)`：`Teardown()` → 建新圖 → `ResolveSpawnPos()` 全在同一幀。`Teardown` 只呼叫 `Destroy(_root.gameObject)`，物件要等**幀尾**才真的消失 ⇒ 那段時間裡**舊地圖與新地圖的碰撞體同時存在於物理世界**。
  於是落點防呆在書房查 (9,-1.5)，查到的是**還沒被銷毀的客廳2 的牆**（客廳2 只有 10 格寬，(9,-1.5) 在它的座標系裡整片是牆），判定「被擋住」→ 往外找 → 每個候選點都同時被兩張地圖的幾何檢查 → 一路找到兩張圖之外才「乾淨」。
  **跨 module 換圖不會中**：那條路走協程、中間有 `yield`，舊碰撞早就銷毀了。所以症狀只在同 module 房間互跳出現，很容易誤判成別的原因。
- **解法（兩道）**：
  1. **根因**：`MapLoader.Teardown()` 在 `Destroy` 之前先 `_root.gameObject.SetActive(false)`。**停用是立即生效的**，碰撞體當下就退出物理世界。這也一併保護了任何「換圖後立刻做物理查詢」的程式（例如 `MapNavGrid` 用 `OverlapCircle` 建障礙格）。
  2. **防護**：`MapManager.FreeSpotNear` 的候選落點一律**限制在地圖範圍內**（`MapCoords.WorldBounds`）。寧可找不到空位也不要把玩家丟到牆外——那比原本卡住還糟。
- **通則**：**`Destroy()` 不是「馬上不見」。** 只要在同一幀內「拆掉舊東西 → 建新東西 → 做物理查詢」，中間就一定要 `SetActive(false)`（或 `DestroyImmediate`），否則查到的是兩份世界疊在一起，而且完全靜默。（2026-08-19 記）

### B13. 傳送點「我放的位置」跟「實際會傳送的位置」對不齊 —— 以及「改用腳底判定」為什麼是錯的
- **症狀**：傳送點的觸發格跟門的美術對不齊，改成自由擺放的矩形之後，把矩形放在門上又變成**完全不會觸發**（其他傳送點正常）。
- **第一層原因（對不齊）**：傳送點原本是 Trigger 層塗的整格，只有整格精度，而門畫在背景圖裡、位置任意。**解法**：改成 `TeleportAnchor` 的「錨點＋矩形」，位置自由。
- **第二層原因（改腳底之後完全不觸發）——這條才是重點**：當時的推論是「光盤畫在地上，應該用**腳底** `PlayerController.FeetWorldPos` 判定」。看起來更正確，實際上讓**牆邊的傳送點結構上不可能被觸發**：
  - 玩家的碰撞圓在 **`transform.position`（胸口高度）**，腳底在它下方約 **1.0 個世界單位**。
  - 牆是照可走層蓋的，擋的也是那個碰撞圓 ⇒ 玩家頂到牆時**胸口**離牆只剩一個半徑。
  - ⇒ **腳底永遠無法靠近牆壁一格以內。而門就在牆上。**
  - 實測（書房，P→C 疊層讀數）：判定點 (8.71, −1.41)、腳底 (8.71, −2.40)、框 y[−2.17, −1.15] ⇒ 腳底差 0.23 進不去，**而且再怎麼走都進不去**。
- **解法**：判定點改回 **`transform.position`**。矩形位置自由擺放（第一層的修正）保留，那才是原本要解的問題。
- **通則**：**「哪個座標比較正確」是錯的問題；正確的問題是「這個系統其他部分用哪個座標」。** 物理、可走層、地圖擺放、角色 sprite 的 pivot 全都以 `transform.position` 為準，觸發判定單獨換成腳底，就會跟整個系統差一整格——而且差的方向剛好是「靠不近牆」，於是只有**牆邊**的觸發區壞掉，其他地方照常，非常難從症狀反推。
- **與 E14 的關係**：E14 說「定位特效要用 `FeetWorldPos` 不要用 `transform.position`」，那是對的——**特效是畫給人看的，對齊視覺**。這一則說觸發判定要用 `transform.position`——**判定是跟物理較勁的，對齊碰撞**。兩者不衝突，選哪個要看「你在跟誰對齊」。
- **診斷工具**：按 **P** 再按 **C** 開碰撞疊層，會畫出傳送點的踩踏矩形（青綠）、玩家碰撞圓（黃）、腳底十字，畫面底部並列出判定點座標、框範圍、「判定點在框內＝是/否」、「啟用＝是/否」。**任何「明明碰到了卻沒反應」先開這個看。**（2026-08-20 記）

### B14. 劇情剛播完，玩家就被送回上一張圖
- **症狀**：從客廳2 往下走進書房，書房的進場劇情自動開演；演完的瞬間畫面一切，人回到客廳2。像是劇情的 `end` 交棒設錯，但 `end` 的去向其實是空的。
- **原因**：**進圖落點常常就站在「回去的那顆傳送點」上面**——`targetEntrance` 指的就是對面那顆傳送點的錨點（書房的 `Study_north` 就是通回客廳2 的門），所以剛落地時玩家腳下踩的正是回頭路。平常沒事，是因為 `TeleportWatcher` 有落地防抖（著陸時未武裝，要離開再踩回來才算），而玩家一落地就會自己走開。
  **但自動播的劇情會把玩家釘在那個位置十幾秒**，而且如果勾了「隱藏主角」，收尾還會**用程式把玩家搬回開演前的位置**。這段期間只要武裝狀態被翻成 true（玩家被挪動過、位置被程式改寫、或條件式判定讓 `onTeleport` 短暫變 false），下一幀就會判定「踩到傳送點」——而人根本沒動過。
- **解法**（兩道，都照 **B11**「玩家不是自己走過去的，就不該觸發位置型事件」那條規則）：
  1. `TeleportWatcher` / `CutsceneWatcher` 在 `CutsceneDirector.IsPlaying` 期間**一律不觸發，並持續解除武裝**。⚠ 只「跳過這一幀」不夠——演出結束時人還站在那顆傳送點上，下一幀照樣觸發（這點與 B11 的擊退是同一個教訓）。
  2. 任何「用程式把玩家搬過去」之後都要呼叫 `MapManager.DisarmPositionTriggers()`。目前呼叫者是 `PlayerVisibility.Show`（劇情收尾放回原位），而且**只有真的位移時才搬、才解除**。
- **診斷**：`TeleportWatcher` 現在會在每次觸發時印一行「踩到傳送點「X」→ 地圖 N；玩家位置 …」。看到這行卻不記得自己走過去，就是這一類問題。
- **通則**：**「玩家站著不動」不是安全狀態，而是一個會累積風險的狀態。** 位置型觸發的設計前提是「玩家會走開」，任何把玩家長時間釘在原地的機制（演出、教學、對話、暈眩）都會讓落地防抖這種「靠玩家自己離開」的防護失效。做這類機制時要主動問一句：**玩家被釘住的那個位置，本身是不是某個觸發區？**（2026-08-22 記）

### B15. 改了 MapsTable 的 `IsLevelStart`，測試選單「直接進關卡」還是進舊那張圖
- **症狀**：想換某劇本的起始地圖，於是在 `MapsTable.csv` 把新圖的 `IsLevelStart` 改 1、舊圖改 0（module 欄相同），但 `Project Tools → 測試 → 直接進關卡 → <該關>` 進去仍然是舊那張。CSV 沒填錯、地圖檔也同步過了。
- **原因**：`DevQuickStart` 的選單項有**兩種目標型別**，只有其中一種吃 `IsLevelStart`：
  - `Set("<module>")` → `MapManager.DevStartModuleOverride` → `StartLevel` → `MapTable.FindLevelStart(module)`＝**讀 `IsLevelStart`**。
  - `Set("map:<id>")` → `MapManager.DevStartMapId` → `GoToMap(id)`＝**寫死地圖 id，完全繞過 `IsLevelStart`**。這型是給「非模組首圖」的測試地圖用的（邪佛廣場 12、競技場 2），但新關卡照著競技場複製選單項時很容易也做成這型，於是那一關就變成「CSV 怎麼改都沒用」。
  全專案只有 `MapTable.FindLevelStart` 讀 `IsLevelStart`；正式流程（廣場選劇本進關）走的是 module 那條，所以會出現**正式流程已經換圖了、測試選單還進舊圖**的分裂狀態，更難察覺。
- **解法**：關卡類的選單項一律用 `Set("<module>")`（2026-09-02 已把血狂之爭從 `map:17` 改成 `Set("BloodFang")`），之後換起始地圖只改 CSV。`map:<id>` 只留給「該 module 首圖以外」的單張測試地圖。
- **⚠ 改完程式還要再點一次選單**：目前選的是什麼存在 **EditorPrefs**（`Dipan.DevQuickStart.Target`），改常數／改型別**不會**動到已存的舊值。舊值還是 `map:17` 時照樣進舊圖，而且選單上那一項**不會打勾**（驗證函式比對的是新字串）——「選單沒打勾」就是這個狀況的識別特徵，重點一次該項即可。
- **通則**：**同一個入口有兩種語意不同的目標型別時，要能一眼看出某一項是哪一種**——這裡「吃不吃資料表」的差別藏在字串前綴 `map:` 裡，複製貼上時語意不會跟著複製。（2026-09-02 記）

### B16. 召喚出來的怪被生到**牆外／牆裡**——用 `Physics2D.OverlapCircle` 判「這個點是不是牆」根本靠不住
- **症狀**:紅嫁衣放大絕一次召 11 隻,好幾隻直接出現在房間外面的黑色區域(2026-09-16 新娘房實機)。生怪點明明有做「避開牆/水」的檢查。
- **原因**:那個檢查是 `Physics2D.OverlapCircle(p, 0.35f, Environment|Water) == null` ⇒ 沒撞到就當空地。但專案全域 **`queriesStartInColliders = false`**(`ProjectSettings/Physics2DSettings.asset`),查詢起點若落在某個 collider **內部**,那個 collider 會被**整個略過** ⇒ 回 null ⇒ 被判成空地。**點愈深入牆裡愈容易通過檢查**,所以「稍微擦到牆邊」會被擋下、「整個埋進牆中」反而放行,看起來就是被丟到房間外。同一個設定造成的另一種症狀(貼身重疊漏抓、且不對稱)見 **B7**。房間可走區愈小、召喚半徑愈大,踩中的機率愈高——平時一次只召 2 隻、半徑 2 時幾乎遇不到,大絕一次 11 隻、半徑 3.5 就滿場都是。
- **解法**:判「怪站不站得住」一律問 **`MapNavGrid.IsWalkableWorld(p)`**,不要用物理查詢。那份格子已經把**可走層 ＋ 地上物/牆的物理碰撞(`UnionPhysics`)＋ 怪身半徑淨空(`AgentRadius`)** 聯集好了,是全遊戲同一份真相(A* 走的也是它),而且**不受 `queriesStartInColliders` 影響**。`SummonSystem` 已抽成 `IsSpawnSpotOk(nav, p)`,隨機召喚與大絕的定角召喚共用;沒有尋徑格時(單場景測試)才退回物理查詢。
- **通則**:本專案要問「這個世界座標能不能站人」,**先想到 `MapNavGrid`**;`Physics2D` 的 overlap/cast 只適合問「這附近有沒有東西」,不適合問「我是不是在東西裡面」。順帶一提**位置放不下時往外找比往內擠好**——房間小的時候往施放者身邊擠更沒位置,放遠一點沒人在意,出界才是不能接受的。

### B17. 可破壞地上物被打爛之後，怪物**還繞著它原本的輪廓走**、走不過來
- **症狀**：餐廳中間的大餐桌被打爛後，近戰的血族士兵仍沿著桌子原本的輪廓繞行，好像桌子還在，一直打不到玩家。
- **原因**：怪物 A* 用的 `MapNavGrid` **只在進場時建一次**——先讀牆的點陣圖，再用物理 `OverlapCircle` 把家具（Environment 層的 box collider）「蓋」進格子標成不可走。之後家具被 `DestructibleObject.Die` 銷毀，碰撞體沒了，但格子上的標記沒人更新；怪物身上還暫存著舊路徑。
- **解法**（2026-10-11）：① `MapNavGrid` 建格時多存一份「只看牆、未聯集家具」的底圖 `_baseWalk`，新增 `RefreshArea(Bounds)` 局部重算（底圖可走＋沒有其他碰撞體壓著＝可走），並有版本號 `MapNavGrid.Version`；② `DestructibleObject.Die` 銷毀前先**停用自己的碰撞體**（`Destroy` 要到幀尾才生效、物理查詢還看得到它）再呼叫 `RefreshArea`；③ `MonsterActuator` 看到版本變了就丟掉舊路徑重算。飛行怪的 `_fly` 本來就不看家具，不受影響。
- **第二輪**（同日）：上面的版本實測無效。加診斷 log 後看到「解開 0 格、仍被碰撞擋 1115 格，擋住的碰撞體＝`Obj_BloodFang_Diningroom_Table` 自己」——**停用碰撞體之後，同一幀的 `OverlapCircle` 仍打得到它**（桌子是 `CompositeCollider2D`＋一堆 usedByComposite 的 box，形狀的重建是延後的）。改成 `RefreshArea(bounds, removed)`：查詢結果裡屬於「正在消失的那個物件」的碰撞體一律略過，不依賴物理什麼時候更新。
- ⭐ **通則二**：「先停用碰撞體、再在同一幀做物理查詢」不保證查詢看不到它（Composite 尤其如此）。要排除某個物件，就在查詢結果裡**明確過濾掉它**。另外，遇到「邏輯看起來沒錯但實機沒效」時，先加一行印出中間結果的診斷 log 再改——這次一行 log 就把兩小時的猜測縮成一個事實。
- ⭐ **通則**：任何「進場時算一次」的快取（尋徑格、可走層、遮蔽圖），只要場景裡有東西會在執行中消失或出現，就要有對應的失效通知——否則 AI 會對著一個已經不存在的世界做決策。

### B18. `clearLevel` 塗了格子，玩家踩上去**不會過關**（文件說可以「踩點過關」，程式其實沒有）
- **症狀**：照 LEVEL_END_FLOW 的說法把 `clearLevel` 畫成 2×2 讓玩家踩，走上去什麼都沒發生。
- **原因**：`clearLevel` 是**純鏈動作**——只有 `TriggerChain.Activate` 的 case 會執行它；它不在 `PositionTypes`，也沒有任何 watcher 監看它的格子（2026-10-15 查 `MapLoader`／`InteractionManager`／`CameraZoneWatcher` 都沒有）。文件那句「也可踩點過關」是 2026-07-14 拆出 watchFlag 之前的舊描述。
- **解法**：用 **`camZone` 當踩點**——`zoom` 留空（＝立即到位）、塗要踩的格子、掛 `requireFlag`，`next` 接一顆 0 格的 `clearLevel`。`CameraZoneWatcher` 會先查 `TriggerChain.IsActive`（條件旗標不成立就不算踩到），鏡頭到位那一刻 `OnCompleted` 接 next。血狂之爭 17 大門的 `大門-離開 → 大門過關` 就是這樣做的。LEVEL_END_FLOW 已改正。

## C. 地圖編輯器 / 素材同步

### C6. 從 `DipanProj_MapEditor/Effects` 複製 PNG 到遊戲後，VFX／動畫子彈完全隱形，Console 報 `Animation sprite not found`
- **症狀**：檔案確實存在於 `Assets/Resources/Weapon/` 或 `Assets/Resources/VfxEffects/`，路徑、檔名與幀數也正確，但 `Resources.Load<Sprite>` 回傳 null，武器或特效完全看不到。
- **原因**：`Effects/` 在 Unity `Assets` 外，複製進主遊戲時沒有 `.meta`；Unity 第一次匯入若仍是一般 Texture（不是 Sprite），用 `Resources.Load<Sprite>` 就載不到。原專案只有 `Resources/UI` 的自動匯入器，武器／VFX 沒有同等防呆。
- **解法**：已新增 `Assets/Editor/GameEffectTextureImportSettings.cs`；新放進 `Resources/Weapon`、`Resources/VfxEffects`、`Resources/GroundEffect` 的圖片第一次匯入會自動設為 Single Sprite、PPU 100、Point、關 Mipmap、透明、無壓縮。已經生成錯誤 `.meta` 的舊圖需在 Inspector 手動套相同設定或 Reimport；匯入後再確認 `Resources.Load<Sprite>(路徑)` 不為 null。

### C7. 從 Effects 匯入的動畫子彈只剩一個小點，命中特效反而比飛行物清楚
- **症狀**：子彈確實有飛出去，也能命中及播放 HitEffect，但飛行途中小到無法辨識武器外型。
- **原因**：誤把 `WeaponTable.BulletScale` 當成圖片的最終世界縮放。實際生成還會乘 `BulletPrefab.transform.localScale`（目前 **0.1**）與 `PlayerScale`（Player prefab 目前 **0.8**）；因此填 1 的 32px 圖最後只有 `0.32×0.1×0.8=0.0256` 世界單位，幾乎是一個點。舊武器源圖多達數百像素，所以原本填 1～5 沒那麼明顯；Effects 投射物多為 32～96px，必須反算。
- **解法**：用 `目標世界寬 ÷ (原生像素寬/PPU × BulletPrefabScale × PlayerScale)` 算 BulletScale。以目前 PPU100／prefab0.1／玩家0.8，32px 飛行物要約 0.64 格寬就填 25；96px 飛行物要約 1 格寬就填約 13。Effects 動畫子彈必須依原圖尺寸個別反算，不要用命中特效的 Scale 推測子彈 Scale（兩者生成路徑不同）。

### C1. 動畫地上物同步後在「地上物」清單看不到(category 變成資料夾名)
- **症狀**:在 `Environment/<子資料夾>/` 放了多張幀圖、同步素材後,編輯器「地上物」工具的清單裡找不到這個動畫物件。檢查 `catalog.json` 會看到那些幀變成**一張一筆獨立項目、`category` = 子資料夾名**(例如 `Teleport`),而非收成一筆 `category: Environment` 的動畫物件。
- **原因**:**素材同步有兩條路徑,改了一條忘了另一條**。① CLI `Tools/sync_assets.sh`、② Unity 選單 `DipanMapEditor → 同步素材`(`Assets/Editor/AssetSyncTool.cs`)。兩者都會重生 `catalog.json`。舊版兩者都用「遞迴掃所有 PNG + `category = 上層資料夾名`」,所以子資料夾的幀會被當成各自獨立、且 category 變成子資料夾名 → 被物件清單的 `category == Environment` 過濾掉。**只改了其中一條(例如只改 bash)、卻用另一條(Unity 選單)同步,就會中這個雷**。
- **解法**:**兩條同步路徑必須一起維護**。現已都改成:Environment 直接擺的單張 = 靜態;**子資料夾 = 一個動畫物件**(多幀收成一筆,`category` 仍為 Environment、`id` = 資料夾相對路徑,含 `frameCount`/`frames`,依檔名排序)。改動其一時務必同步另一(`sync_assets.sh` 與 `AssetSyncTool.cs`,以及未來遊戲端的 `MapAssetSyncTool.cs` 與 `MapIO.BuildFromGameAssets`)。重新用任一方式同步後即正常顯示。

### C2. IMGUI 選取面板的「＋」按鈕沒反應 / 改完被回退(數值卡在下限)
- **症狀**:物件選取面板裡「－/＋ + 文字框」這種數值控制(動畫 FPS、血量),`－` 正常但 `＋` 按了沒反應;尤其值被 `－` 減到下限後,`＋`/`－` 看起來都失效。
- **原因**:IMGUI 一次 `OnGUI` 由上往下執行。文字框把「當下 buffer」鎖進回傳變數 `sf`,而 `＋` 按鈕排在文字框**之後**且會在按下時同時改 `sel.值` 與 `buffer`;到了結尾那行「`if (sf != buffer) → 視為使用者打字、回寫 sel`」就會用**舊的 `sf`** 把剛剛 `＋` 的改動**回退**掉。`－` 因為排在文字框**之前**,文字框讀到的是新值,所以不受影響——於是只有 `＋`(或所有「在文字框之後又寫 buffer 的按鈕」)壞掉。
- **解法**:① 把「未編輯時 `buffer = sel.值.ToString()`」的同步移到**繪製文字框之前**;② 文字框的回寫**只在真的聚焦該欄位打字時**才做(`editing && sf != buffer`)。這樣 ±按鈕直接讀寫 `sel.值`、不會被回退。已修(`EditorUI.cs` 的 FPS 與血量兩處;X/Y 座標本來就沒在按鈕內動 buffer,故不受影響)。**之後在 IMGUI 加「±＋文字框」控制都照這個寫法。**

### C3. 在 GameAssets 新增一種素材子資料夾(例 `Talk/` 頭像),放了圖、跑了 Sync Map Assets,遊戲卻載不到
- **症狀**:把新素材(例如頭像立繪)放進 `GameAssets/Modules/<module>/Talk/`、跑了 `Project Tools → Sync Map Assets`,但遊戲端載入時找不到(catalog 裡沒有該項目、`catalog.Find(id)` 回 null)。
- **原因**:**素材同步只收「分類白名單」內的資料夾**。三個同步產生器各有一份 `Cats` 白名單(原本 `{ Environment, Tiles, Background, Drama }`),新資料夾名稱不在裡面就**整個被忽略**,根本不會進 catalog / StreamingAssets。同 [C1](#c1-動畫地上物同步後在地上物清單看不到category-變成資料夾名) 的根因家族:**同步有多條路徑、且靠白名單過濾**。
- **解法**:把新分類名稱**同時**加進三處的 `Cats`/`CATS`(漏一個就會「用某條路徑同步時又不見」):
  - `Assets/Editor/MapAssetSyncTool.cs`(Project Tools 選單用)
  - `Assets/Scripts/Map/MapIO.cs`(`BuildFromGameAssets`,編輯器後備)
  - `Tools/sync_map_assets.sh`(CLI)
  加完**重跑 Sync Map Assets**。catalog 用 `category = 上層資料夾名`,但 runtime 是用 **id(= 相對路徑)** `catalog.Find` 取圖,所以 category 叫什麼不影響載入(頭像不進編輯器清單,不必像 Drama 那樣考慮 category 過濾)。已修:`Talk` 已加入三處白名單(頭像對話立繪)。

### C4. 編輯器讀圖後整片空白（格線正確、素材全消失、地磚調色盤說「沒有可畫的地磚」）
- **症狀**:編輯器讀某張圖（例 Main_Square），格線大小正確、也顯示「已讀入」，但背景/地上物/地磚全部沒出現；調色盤顯示「沒有可畫的地磚」。Console 無紅字。
- **原因**:**編輯器的 `StreamingAssets/MapAssets` 是同步拷貝（gitignored、不進版控），不完整就會這樣**。實例：catalog 只剩 RedBridalGown＋Tutorial、`Main/` 整個不見 → Main 的圖檔讀得進（.dipanmap 是資料）、但所有素材 id 都解析不到 → 全部隱形。同步工具是「**先清空目標再重建**」，中途失敗/中斷就會留下半套素材而且**不會報錯**。
- **解法**:重跑同步即可：Unity 選單 `DipanMapEditor → 同步素材（全部 module）`，或 CLI `DipanProj_MapEditor/Tools/sync_assets.sh`（不帶參數 = Main＋全部 module）。跑完重新 Play 讓 bootstrap 重載 catalog。**通則:編輯器「讀得到圖但看不到東西」先查 catalog.json 的 module 分佈是否齊全（python 一行就能數），不是查地圖檔。**

### C5. NPC 立繪放在 Talk 子資料夾（Talk/Buddha/…），對話面板始終不顯示該立繪
- **症狀**:DramaTalkTable 填了 `Main/Talk/Buddha/Buddha_normal`，圖也放在 `GameAssets/Main/Talk/Buddha/`，但對話面板該側立繪永遠空白。Console 有「找不到立繪（catalog id…）」警告。
- **原因**:三條素材同步路徑對一般分類**只收分類資料夾第一層的 PNG**（`TopDirectoryOnly`），子資料夾整個略過（Environment 的子資料夾另有「動畫物件」語意）→ `Talk/Buddha/` 沒進 StreamingAssets 也沒進 catalog，`catalog.Find` 自然 null。另兩個常見疊加雷：CSV 路徑**帶了 `.png` 副檔名**（catalog id 一律不帶）、檔名打錯（本例曾是 `nuddha_normal.png`）。
- **解法**:已把 **Talk 類別改成遞迴收子資料夾**（id=相對路徑去副檔名，例 `Main/Talk/Buddha/Buddha_normal`），三處同步一起改：`Tools/sync_map_assets.sh`、`Assets/Editor/MapAssetSyncTool.cs`、`Assets/Scripts/Map/MapIO.cs`。改完**重跑 Sync**。**通則:立繪/劇情圖欄位填的是 catalog id——不帶副檔名；填完先確認 catalog.json 裡真的有這個 id，沒有就是同步沒收到（白名單/層級/檔名三個方向查）。**

### C8. 要新增／改名一個素材分類時，該去哪裡改（白名單已收斂成單一來源）
- **症狀**：C1／C3／C5／I4／F16 反覆出現的同一個母題——新增一種素材資料夾、或改了同步範圍，結果「有些地方生效、有些沒生效」，而且**漏改不會報錯，只會靜默少同步**，要進遊戲看到東西不見才發現。
- **原因**：「哪些資料夾要同步」這份白名單原本在遊戲端**寫了三次**（`Assets/Scripts/Map/MapIO.cs`、`Assets/Editor/MapAssetSyncTool.cs`、`Tools/sync_map_assets.sh`），三份各自獨立，改一處另外兩處不會跟著動。
- **解法**：2026-07-27 已把**兩份 C# 收斂成單一來源** `Assets/Scripts/Map/MapAssetCategories.cs`（`All` 陣列＋`IsRecursive()`），`MapIO` 與 `MapAssetSyncTool` 都引用它。**現在改分類只有 2 個地方要動**：
  1. `Assets/Scripts/Map/MapAssetCategories.cs` 的 `All`（兩支 C# 自動跟著變）
  2. `Tools/sync_map_assets.sh` 的 `CATS=(...)`（仍是獨立的 shell/python 實作，該行上方已加註解提醒）
- **兩個容易誤會的點**：
  - **`DipanProj_MapEditor` 的 `AssetSyncTool` 只同步 Environment／Tiles／Background 是刻意的**，不是漏的。`Drama`／`Talk` 是遊戲端的劇情大圖與對話立繪，地圖編輯器的調色盤用不到——**不要「順手幫它補上」**（該檔註解已標明）。
  - **分類名稱若拿來當「判斷條件」，一定要用常數不要打字面值**。例如「動畫地上物」的觸發開關是 `cat == MapAssetCategories.Environment`；當初若留成 `cat == "Environment"`，將來改名時 `All` 迴圈會變、這行不會變，動畫地上物會**整批靜默消失**。判斷條件目前已全部收斂，只剩「當輸出標籤用」的字面值（寫錯只是 category 標籤不同，風險低）。
- **順帶**：`Sync Map Assets` 跑完現在會印**同步摘要**（每個分類收了幾筆、其中幾筆是多幀動畫、各 module 幾筆；某分類掛零會跳 Warning）。**懷疑漏同步時第一件事就是看那段摘要**，比進遊戲試快得多。（2026-07-27 記）

### C9. 地圖編輯器的「選項循環按鈕」明明沒設定，卻顯示第一個選項——存進 `.dipanmap` 的其實是空字串
- **症狀**：編輯器 trigger 參數裡那種**點一下換下一個選項**的欄位（例：`面板：gacha`、`條件不成立時：中止整條鏈`），新建的 trigger 一打開就顯示第一個選項，看起來已經設定好了。但**進遊戲該設定沒作用**；而且**點第一下按鈕不會換**（畫面不變），要點第二下才跳到下一個選項。
- **原因**：按鈕的顯示與遞增用同一個 `IndexOf` 結果。值是空字串時 `IndexOf` 回傳 **-1**，顯示端卻 fallback 成 `options[0]`（於是畫面「看起來有值」），遞增端算 `(-1+1) % n = 0` → 又回到 `options[0]`（於是「第一下沒反應」）。兩個症狀是同一個 -1 造成的。**真正的狀態是「未設定」，不是 options[0]**——所以存進 `.dipanmap` 的是空字串，遊戲端讀到空的自然不生效。
- **解法**：把「未設定」當成獨立狀態顯示與處理（`EditorUI.cs`）：
  ```csharp
  bool unset = idx < 0;
  if (GUILayout.Button(unset ? "（未設定）" : cur))
      r.Params[p.key] = p.options[unset ? 0 : (idx + 1) % p.options.Length];
  ```
  這樣未設定會明白寫著「（未設定）」，點第一下就落到 `options[0]`。**通則：任何「用 IndexOf 找目前值」的 UI，-1 要當成第三種狀態顯示出來，不要 fallback 成 [0]——fallback 會讓「沒填」偽裝成「填了預設值」，而且這種錯誤不會報錯、只會讓資料靜默失效。** ⚠️ 修好之前建的 trigger 要**回去重點一次**那些欄位（本例是三座祭壇的 `panelId` 全都是空字串）。（2026-07-28 記）

---

### C10. 編輯器裡剛加的欄位/旗標「進遊戲完全沒生效」——兩份東西要同步，而且漏掉旗標表是靜默錯的
- **症狀**：在地圖編輯器勾了新的劇情選項（例：「演出期間關閉血量 HUD」）、存好檔、進遊戲測試，**完全沒有作用**，看起來像程式沒寫好。
- **原因**：**遊戲讀的不是編輯器那份檔案。** 編輯器存的是 `DipanProj_MapEditor/Maps/…`，主遊戲 runtime 讀的是 `DipanProj_Main/Assets/StreamingAssets/MapAssets/…`；沒跑 `Project Tools → Sync Map Assets` 之前，遊戲讀到的還是舊版（這是 **B3** 的同一個根因，但**新增欄位**的症狀特別容易被誤判成「功能沒做出來」——舊版檔案裡那個欄位根本不存在，反序列化拿到預設值 `false`，一切正常沒有任何錯誤訊息）。
- **⚠ 更陰險的第二半：`flags.json` 是另一份要同步的東西，漏掉是「靜默降級」而不是壞掉。** 旗標的生命週期只存在旗標登記表裡（方案乙，見 [TRIGGER_CHAIN.md](TRIGGER_CHAIN.md) §2.5），編輯器授權檔在 `DipanProj_MapEditor/flags.json`、遊戲讀 `StreamingAssets/MapAssets/flags.json`。`TriggerChain.Resolve` 查不到那個旗標時**不會報錯，直接退回「周目」**。所以新建的「關卡單次」旗標若沒同步過去，遊戲端會把它當周目旗標用——**功能看起來完全正常**（劇情確實只播一次），只是「一趟關卡一次」悄悄變成「一周目一次」，可能好幾天後才發現。
- **解法**：改完編輯器端的地圖或旗標表，**進遊戲測試前先跑 `Project Tools → Sync Map Assets`**。排查時的快速判斷：直接開 `StreamingAssets/MapAssets/` 底下那份 `.dipanmap` 搜尋你新加的欄位名——**沒搜到就是沒同步，不用去看程式**；旗標則比對兩份 `flags.json` 的筆數。
- **通則**：**「編輯器改了、遊戲沒變」永遠先確認遊戲讀的是哪一份檔案，再去懷疑程式。** 另一條更重要：**「查不到就退回預設值」的設計會把「忘記同步」變成一個安靜的行為改變**，而不是一個看得見的錯誤——這種地方值得在退回預設值時印一行 Log。（2026-08-22 記）

### C11. 可走層塗了、也存檔了，重開編輯器卻整張變回全牆（而且進遊戲角色卡死不能動）
- **症狀**：在編輯器塗好可走層 → 存檔 → **不關編輯器**去讀別張圖再讀回來，看起來是對的；但**關掉編輯器重開**再讀，整張變回全紅（全牆）。進遊戲則是角色卡在地圖邊緣完全不能動。
- **原因**：**自動生成的預覽（`EditorUI.AutoPreview`）是記憶體裡一張浮在上面的遮罩，不是地圖資料。** 2026-09-07 加自動生成時做了「預覽中筆刷改預覽本身」，於是作者生成後直接用筆刷修、再存檔 —— **塗的東西全在那張沒套用的遮罩裡，寫進檔案的還是原本的全牆**（實測檔案 6048 子格全是 `'1'`、0 個可走）。
  「讀別張圖再讀回來是對的」是**幻覺**：換地圖時沒清掉預覽，讀到別張圖因尺寸對不上而不顯示、讀回同尺寸的圖預覽又生效了，看到的仍是那張沒存進去的遮罩。
  進遊戲卡死是同一個根因的下游：整張圖沒有任何可走格，`MapManager` 的落點安全機制（`FreeSpotNear`）找不到地方放玩家。**傳送點設定本身完全正常**，查那邊是白查。
- **解法**：三道一起補（少任何一道都還是會遺失）。
  1. **換地圖就清掉自動生成狀態**：`EditorUI.Update` 用 `ReferenceEquals` 比對 `MapSession.Instance.Map` 的物件參考（讀檔/新建/Undo 還原都會換新物件），一變就清預覽、種子與快取。
  2. **預覽中一動筆刷 → 先自動套用預覽再塗**（`WalkableController`）：不再有「看得到但還沒生效」的中間狀態，畫面上的一定就是資料裡的。套用進 Undo，反悔 Cmd/Ctrl+Z。
  3. **存檔前若還有未套用的預覽 → 直接幫他套用**（`EditorUI.DrawSaveDialog`）：最後一道防線，防「生成完直接存檔」。
- **通則**：**任何「預覽／暫存」狀態都必須回答三個問題 —— 換資料時會不會清掉？存檔時會不會被遺漏？使用者的編輯會不會掉進去出不來？** 三個有一個沒答，就會變成「看得到、存不到」的資料遺失。更根本的教訓：**不要讓 UI 上看得到的東西與實際資料不一致**；如果非得有暫態，就讓任何一個「會改資料的動作」自動把它落地。

### C12. 素材資料夾多加一層分類，大部分工具都沒事，只有一個靜默失效——「遞迴」與「寫死兩層」混在同一組管線裡
- **症狀**（2026-09-09 整理血統圖時**事前查出來的**，不是事後補記）：把 `Characters/SequenceImage/<血統>/` 改成 `Characters/SequenceImage/<系列>/<血統>/` 之後，遊戲照常跑、立繪照常出，**但影子錨點表算不出任何一列**——被改動的血統全部從表裡消失，影子退回 runtime 自動算（含三筆作者手改過的 manual 值）。而且不會有錯誤訊息。
- **原因**：同一套素材有**四個掃描器**，三個是遞迴、一個寫死兩層。
  - `MapAssetSyncTool.AddSequenceAnimations` / `MapIO.ScanSequence` / `Tools/sync_map_assets.sh`：都是「遞迴走到底，**沒有直接 PNG 的資料夾就跳過**」——插幾層都對。
  - `ShadowAnchorTool.Scan`：`GetDirectories(seqDir)` 當角色、再 `GetDirectories(nd)` 當動作，**寫死兩層**。加一層之後它把 `Feralborn` 當角色、`Werewolf` 當動作，然後在 `Werewolf/` 下找不到直接的 PNG → `continue` → 整個系列一列都不產生。**失敗方式是「跳過」不是「報錯」**，所以完全靜默。
  - 消費端反而都沒事：`PlayerSpriteLibrary` 的鍵是 `Characters/SequenceImage/` 之後的**整段**尾巴、`DramaTalkDatabase` 是字串串接 `Main/Characters/Talk/{血統}/{情緒}`——它們從來不解析「有幾層」，只要 `BloodlineTable.SpriteFolder` 跟著填成 `Feralborn/Werewolf` 就對上了。
- **解法**：`ShadowAnchorTool.Scan` 改成與 Sync 工具**同一條規則**（`AllDirectories` ＋「沒有直接 PNG 就跳過」），角色名 ＝ 動作資料夾的上層相對 `SequenceImage` 的路徑（新增 `RelDir` 輔助）。連帶 `ShadowAnchorTable.csv` 的 48 個 `characters/*` Key 要補上系列那一段，否則執行期查不到、手改值全部失效。
- **還沒中但同型的一處**：地圖編輯器的 `PreviewSpriteLoader` 用 `Path.Combine(b, "Monsters", "SequenceImage", folder, state)` **寫死兩層**。這次只動 `Characters`，所以沒事；**哪天要把 `Monsters/SequenceImage` 也依關卡或種類分層，記得先改它**（NPC 分頁與劇情演員預覽都靠它）。
- **通則**：**同一份資料被多個掃描器讀時，「支援到什麼形狀」必須是它們的共同契約，不能一個一個各自假設。** 這裡三個遞迴、一個寫死，平常完全看不出差別——只有在資料形狀改變的那一刻才會分岔，而且分岔的那個是靜默跳過。改資料夾結構前，先把「有幾個地方在掃這批檔案」數出來（`grep` 那個資料夾名），一個一個確認它怎麼走目錄，不要只確認「遊戲跑起來有沒有圖」。另一條：**「跳過」是最難查的失敗模式**——`if (files.Count == 0) continue;` 這種防呆在資料正確時是保險，在資料形狀變了時就變成消音器；這類 continue 值得順手加一則 log。

### C13. 用 `Tools/sync_map_assets.sh` 代替 Unity 的 Sync Map Assets：catalog 會**少掉動畫地上物、而且所有 footprint 全丟**
- **症狀**（2026-09-14 加蟲族血統時踩到）：加完素材後在終端機跑 `bash Tools/sync_map_assets.sh`，輸出看起來一切正常、蟲族 30 筆也確實進了 catalog；但 `git diff` 是 **5395 行刪除 / 1200 行新增**。細查 catalog：筆數 469 → 491，其中**消失 8 筆**（`Main/Environment/Buddha`、`Cultist`、`Teleport`、`Torch1`、`Torch2`、`BloodFang_Garden_Pool`、`Ghost_Dog_Idle`、`RedBridalGown_Kneel`），而且**178 筆地上物的 `footprint` 全部不見了**。實體 PNG 一張都沒少，所以檔案面完全看不出問題。
- **原因**：**bash 腳本與 C# 版 `MapAssetSyncTool` 是兩份獨立實作**（腳本自己的檔頭就寫著這個警告，同 C1/C3/C5/I4/F16），而且 bash 版功能是**子集**：
  - 它的序列圖掃描只涵蓋 `Monsters/SequenceImage/` 與 `Characters/SequenceImage/`，**不收 `Environment/` 底下的動畫資料夾** ⇒ 那 8 個會動的地上物（佛像、信徒、傳送門、兩支火把…）直接從 catalog 消失。
  - 它**完全不算 `footprint`**（佔地格數 subdiv/cols/rows）——那是 C# 版才做的。footprint 是地上物擋路的來源之一，178 筆一次全丟。
  - 順帶：單張素材 bash 版省略 `frameCount`、C# 版寫 `1`，353 筆因此有無害的格式差異——但它會把 diff 撐大到看不出真正的損失。
- **解法**：**素材同步一律在 Unity 裡跑 `Project Tools → Sync Map Assets`**。已經誤跑 bash 版的話，`git` 還原 catalog.json 再把新素材那幾筆併回去即可（實體 PNG 是無條件覆蓋、不刪，所以只有 catalog 要救）——這次就是這樣修的：還原 HEAD 版 → 把蟲族 30 筆照舊格式（單張補 `frameCount: 1`）插進 `Main/Characters/` 那一段 → diff 收斂成純新增 526 行、`footprint` 178 筆與那 8 筆動畫地上物都回來了。
- **通則**：**「有兩份獨立實作」的警告要連『它們功能不對等』一起讀。** 腳本檔頭寫的是「改分類時兩邊都要改」，很容易被理解成「兩邊等價、跑哪個都行」；實際上 bash 版是給沒有 Unity 的場合用的**應急子集**。另一條：**驗收同步結果不能只看「新東西有沒有進去」，要看「舊東西有沒有掉」**——`git diff --stat` 出現大量刪除行就是訊號，把兩版 catalog 的 id 集合相減一次比讀 diff 快得多。

### C14. Split Sprite Sheets 對某一張合圖說「認不出格線」——防呆的前提被「倒下」這種橫向撐滿的動作打破了
- **症狀**（2026-09-14，蟲皇 `dead`）：AutoSprite 正常產出的 1280×1280 合圖，三個切割選單都拒切、跳「認不出格線」。同一個角色的 idle／walk／attack 都切得好好的，只有 dead 這一張不行；圖本身目視完全正常。
- **原因**：`SpriteSheetSplitter.GuessGrid` 初版判的是**貼邊率**——「內容有沒有**碰到**格線」，前提是「AutoSprite 每一格的角色四周都留白」。**倒下／展翅這類橫向撐滿整格的動作會打破那個前提**：蟲皇 dead 的第 7~11 幀翅膀張開，內容寬度從站姿的 151~165px 衝到 **249 / 224 / 256 / 212 / 211**（格子就是 256），5 格貼到左右格線 ⇒ 貼邊率 **20%** > 當時的門檻 10% ⇒ **正確的 5×5 被判成切錯，整張拒切**。
  ⚠ 關鍵是**貼邊 ≠ 切穿**：實測那張圖在正解格線上只有 **2 個像素**同時不透明，而且 alpha 只有 2 與 5（抗鋸齒的羽化尾巴），角色一根寒毛都沒被切掉。防呆擋的是一個其實正確的答案。
- **解法**（2026-09-14 改）：判準從「碰到格線」換成「**跨過**格線」——`CrossRatio()` 數的是**內部格線兩側同時為實體像素**（alpha ≥ `SolidAlpha` 16，濾掉羽化）的點數 ÷ 內部格線總長度，門檻 `MaxCrossRatio` 2%。**外框不算**（內容貼著圖的外緣是正常的，那不是切下去的位置）。分離度比舊版更寬：
  | 對象 | 跨線率 |
  |---|---|
  | 正解（蟲皇 dead 5×5） | **0.00%** |
  | 同一張圖的 8×8 / 4×4 / 2×2 | 21% / 29% / 49% |
  | 單張立繪 `ZhaYu/idle`、`Ghost_GrandMa` | 39% / 19% |
  | 已切好的 256 幀 | 24% |
  舊版正解 20% vs 非合圖 31%（差 11 個百分點），新版 0% vs 19%（差 19 個）。
- **⚠ 新版唯一的風險點：`cell` 剛好是正解的倍數時也會零跨線。** 例如 4×6 合圖（1024×1536、cell 256），`cell=512` 的 2×3 排版格線是正解格線的**子集**，實測同樣是 **0.00%**。靠 **「同分取較小的 cell」** 排除（迴圈 `size` 由小到大 ＋ 嚴格 `<`，天然成立）——**改這個迴圈的順序或把 `<` 寫成 `<=` 就會壞，而且壞法是「把 4 幀併成一張切出來」這種不會報錯的形式。**
- **另外兩道守衛**：切出來「有內容的格子」必須 ≥ `MinNonEmptyCells`（2），擋掉「角色只佔一角的單張圖被切成 4 格、實際只輸出 1 張」；以及原有的檔名 `_數字` 與 loneFileGuard。
- **回歸驗證**（改完當場跑的，用 Python 重現同一套算式）：把專案裡 **108 個已切好的動作資料夾**全部拼回合圖 → **0 個誤判**；同一批幀改拼成 4 欄／3 欄／2 欄 → 都切回原排版；整張放大 2×／3× → 一樣切對（`cell` 自動變 512／768）；四個非合圖樣本全部擋下。
- **通則**：**防呆的判準要對準「真正要防的那件事」，不要對準它的代理指標。** 這裡真正要防的是「把角色切成兩半」，而「內容碰到格線」只是它的**代理**——代理在多數素材上等價，卻會在邊界素材上背叛你，失敗方式還是「拒絕正確答案」這種看起來像壞掉的形式。另一條：**演算法只能假設「不變的東西」**。這支工具刻意不假設欄數、列數與圖片尺寸（AutoSprite 的排版會變、素材會被重繪工具放大），但初版不小心假設了「四周有留白」——那同樣是會變的東西。寫防呆時先把「哪些是真的不變」列出來。

### C15. NPC 在編輯器裡看起來超小，把 CSV `Scale` 填大之後遊戲裡變巨人
- **症狀**（2026-09-15，血族士兵／狂族士兵）：新加的兩隻 NPC 在地圖編輯器的預覽裡只有示範村民的 1/4，小到看不出站哪；把 `NpcTable.csv` 的 `Scale` 填到 **3** 編輯器就看起來對了，**進遊戲卻變成三倍高的巨人**（同一張圖裡的示範村民 ZhaYu 兩邊都正常，所以第一直覺會怪那兩張新素材）。
- **原因**：**編輯器與遊戲算「角色多大」的方式根本不同，一直沒對齊。**
  - 遊戲端（`MonsterController.Start`）：量 idle 首幀的**不透明像素高度**，把角色縮放成固定的 `CharacterWorldHeight`＝**1.95 世界高**（等效 PPU ＝ 可見px ÷ 1.95），**與原圖畫布多大無關**；`Scale` 只是在這之上的倍率。
  - 編輯器端（`PreviewSpriteLoader`）：PPU ＝ **256 ÷ tileSize**，等於假設「256px 畫布＝一格」，**角色顯示大小取決於人物在畫布裡佔多少像素**。
  - 實測：ZhaYu 畫布 500×500、可見高 451px → 編輯器 **1.76 格**（湊巧接近遊戲的 1.95，所以這個落差一直被蓋住）；兩隻士兵是 iso 去背圖，畫布 256 但可見高只有 **135px**（血族）／**193px**（狂族）→ 編輯器只有 **0.53／0.75 格**，差 2.6~3.7 倍。照編輯器把 `Scale` 填成 3，遊戲端就是 1.95 × 3 ＝ **5.85 格高**。
- **解法**（2026-09-15）：讓 NPC 預覽走與遊戲相同的公式——`PreviewSpriteLoader.Load` 加 `normalizeHeight` 參數（`NpcView` 傳 1.95），>0 時 PPU ＝ 可見px ÷ normalizeHeight；`Scale` 回填 1。
  ⚠ **劇情演出預覽刻意維持舊模式**（`normalizeHeight` 預設 0）：那邊的演員走位是照舊的畫布基準排好的，一起改會讓既有過場的演員大小全部變掉。要改再一起重看走位。
- **通則**：**同一件事有兩份算法就會有兩份真相**，而且壞法是「一邊對、另一邊錯」這種會誘導你去改資料的形式（這次差點把兩張好素材判成畫錯）。看到「編輯器對、遊戲錯」或反過來，**先懷疑兩邊的換算不同，別急著改資料**。

## D. 存檔 / 常駐單例 (Save & Persistent Singletons)

### C16. 跨模組借來的角色（NPC／演員）**編輯器看不到、遊戲裡看得到**
- **症狀**（2026-10-26，作者回報）：Future_Arena（module＝Future）的 NPC 換成夏綠蒂公爵（圖在 `Modules/BloodFang/...`）之後，地圖編輯器裡那隻 NPC 消失（只剩選取圈），進遊戲卻正常出現。
- **原因**：**兩邊找圖的範圍不一樣**。編輯器 `PreviewSpriteLoader.FrameFiles` 只找「當前 module ＋ Main」底下的 `Monsters/SequenceImage/<資料夾>/`；遊戲端 `MonsterSpriteLibrary` 走同步後的 catalog，依「怪名/動作」索引、**本來就不分模組**。原本擺在 Future 的 NPC（ZhaYu）剛好在 Main，所以一直沒露餡——不是哪次改動弄壞的，是第一次跨模組借角色。
- **解法**：`FrameFiles` 找不到時再依名稱順序找其他 module（同名資料夾仍以「本 module → Main」優先，既有地圖的預覽零變化）。劇情演出預覽共用同一支，一起修好。
- **通則**：同 C15——**同一件事兩份實作，「範圍」也要對齊，不只算法**。症狀「只有一邊壞」時，先比兩邊各自從哪裡找資料。

### D1. 退出 Play 跳「Some objects were not cleaned up when closing the scene. (Did you spawn new GameObjects from OnDestroy?) → [InventorySystem]」
- **症狀**:停止 Play 時 Console 出現上述警告,列出的物件是某個**懶漢常駐單例**(例如 `[InventorySystem]`)。不影響執行,但每次停 Play 都跳。
- **原因**:懶漢單例的 `Instance` getter「找不到就 `new` 一個」。`SaveManager.OnDestroy` 為了退訂事件而呼叫 `InventorySystem.Instance` ——但關場景時 `InventorySystem` 可能**已經先被銷毀**,於是那個 getter 在 **OnDestroy 期間又生出一個新的 `[InventorySystem]`**,正好就是警告問的「Did you spawn new GameObjects from OnDestroy?」。**任何在 `OnDestroy`/`OnDisable`/`OnApplicationQuit` 裡呼叫其他懶漢單例 `Instance` getter 的程式都會中這個雷**。
- **解法**:**在物件生命週期早期(Awake/Start)就把要互動的單例參照快取起來,teardown 時只用快取欄位、絕不呼叫會「找不到就建立」的 getter**。Unity 的 `==` 對已銷毀物件會視為 `null`,所以 `if (_cached != null) _cached.OnChanged -= ...;` 在對方已被銷毀時自動跳過、不會重生。已修(`SaveManager` 加 `_inv` 快取欄位 + `Inv` getter 只在正常流程用;`OnDestroy` 改用 `_inv`)。

### D2. 靜態助手「方法名與型別同名」→ 方法內用 `型別.靜態成員` 報 CS0119
- **症狀**:在 `UIBuilder` 加了 `public static InputField InputField(...)` 後,方法內寫 `InputField.LineType.SingleLine` 編譯報 `CS0119: 'UIBuilder.InputField(...)' is a method, which is not valid in the given context`。但 `AddComponent<InputField>()` 那種「泛型參數位置」卻沒事。
- **原因**:方法名 `InputField` 與型別 `UnityEngine.UI.InputField` **同名**。在「**用簡單名做成員存取**」的位置(`InputField.LineType`),C# 把 `InputField` 解析成**方法群組**而非型別 → 對方法做 `.LineType` 不合法。泛型參數/回傳型別位置因為文法只接受型別,反而能正確解析成型別(所以既有的 `Button`/`Text`/`Image` 助手沒事——它們從不寫 `型別.靜態成員`)。
- **解法**:在這種「方法名 == 型別名」的助手裡,**對型別的靜態成員存取一律用完整命名空間**:`UnityEngine.UI.InputField.LineType.SingleLine`(`AddComponent` 也順手 `<UnityEngine.UI.InputField>` 保險)。已修。**之後在 UIBuilder 加同名助手都照此。**

### D3. DTO 換命名空間後,另一個命名空間的檔案找不到它 (CS0246 / CS0029)
- **症狀**:把 `StorageDTO` 從 `Dipan.Save` 搬到 `Dipan.Inventory`(為守「資料層不依賴存檔」邊界)後,`SaveSystem.cs` 報 `CS0246 找不到 StorageDTO` + `CS0029 List<StorageDTO> 無法轉成 List<Dipan.Inventory.StorageDTO>`。
- **原因**:`SaveSystem.cs` 沒 `using Dipan.Inventory`,裸寫的 `StorageDTO` 解析不到搬走後的型別。
- **解法**:跨命名空間引用 DTO 時,**要嘛在檔案頂端 `using`、要嘛寫完整命名空間**。本專案存檔層刻意「依賴資料層、不反向」,故存檔層碰資料層 DTO 時用 `Dipan.Inventory.XxxDTO` 完整名(`SaveSystem`/`SaveManager` 已照此;`CharacterSave` 因有 `using Dipan.Inventory` 可裸寫)。

### D4. 程式建立的 uGUI `Button` 不會自動指定 `targetGraphic`(SpriteSwap / `btn.image` 失效)
- **症狀**:用程式 `AddComponent<Image>()` + `AddComponent<Button>()` 建按鈕後,設 `transition = SpriteSwap` 沒效果、或讀 `btn.image` 是 null;按下不換圖、也拿不到背景 Image。
- **原因**:Unity 的 `targetGraphic` 只在 **Editor 的 `Reset()`** 時自動指到同物件第一個 `Graphic`。**執行期 `AddComponent<Button>()` 不會自動指**,所以 `targetGraphic`(以及 `btn.image`)是 null,ColorTint/SpriteSwap transition 與 image 存取都失效。點擊本身仍可用(靠 GraphicRaycaster 命中 Image,與 targetGraphic 無關),所以容易以為「按鈕正常」卻只是 transition 壞掉。
- **解法**:程式建按鈕後**手動 `btn.targetGraphic = btn.GetComponent<Image>();`** 再設 transition/spriteState。已在倉庫頁籤與重整鈕照此(`StoragePanel`)。**之後用 `UIBuilder.Button` 又要換圖/讀 image 時都要補這行。**

### D5. 兩個同層視窗並排時,共用遮罩把下面那個蓋黑、且擋住它的 hover/點擊
- **症狀**:倉庫＋背包並排(同 `UILayer.Window`、都 `ShowBackdrop=true`)時,**下面那個面板變黑、滑過去沒有高亮也沒 tooltip**;單獨開其中一個卻正常。
- **原因**:`UIManager` 只有**一張共用半透明黑遮罩**,設計假設「一次一個 modal」——`UpdateBackdrop` 把它鋪在**堆疊最上層那個 backdrop 視窗的正下方**。兩個同層視窗都開時,遮罩就卡在兩者之間,**蓋住下面那個**;遮罩 `raycastTarget=true` 又半透明 → 下面面板變黑 + 滑鼠事件被吃掉(hover/tooltip/點擊全失效)。
- **解法（最終）**:把 `UpdateBackdrop` 改成「只要有任一 Window 層面板要遮罩就鋪一張,並 **`SetAsFirstSibling()` 放在所有視窗最底層**」,而不是「鋪在最上層視窗的正下方」。如此**不論開幾個同層視窗,都只有一張遮罩、永遠在全部視窗後面**——不蓋任何面板、不擋 hover、也不可能疊加(全程只有一張 `_backdrop`)。`ShowBackdrop` 維持單純 `true` 即可。
  - 〔早期權宜做法(已淘汰):並排時把 `ShowBackdrop` 動態關掉 → 雖然不蓋面板,但並排時就完全沒有壓黑遮罩,觀感不佳。最終改用上面 UIManager 的做法,並排時仍有一層在後面。〕

### D6. `Button.rectTransform` 編譯不過(`Selectable` 沒有這個屬性)
- **症狀**:程式建 `Button` 後寫 `btn.rectTransform` 取它的 RectTransform 編譯報錯(找不到成員)。
- **原因**:`rectTransform` 是 **`Graphic`** 的屬性(`Image`/`Text` 有);`Button`/`Selectable` 並非 `Graphic`,沒有這個屬性。容易誤以為所有 uGUI 元件都有 `rectTransform`。
- **解法**:用 **`(RectTransform)btn.transform`** 或 `UIBuilder.Rect(btn)`(專案助手)取得。既有 `StoragePanel` 就是用 `(RectTransform)b.transform`。已在 `DramaPanel` 的整片透明關閉鈕照此。**之後對 `Button` 取 RectTransform 一律這樣寫,別用 `.rectTransform`。**

### D7. 字串插值裡寫三元運算子,整串爆 `CS8076/CS8361/CS1003/CS1525`,**整個專案編不過、所有腳本掛不上(Add Component 搜不到新元件)**
- **症狀**:加了一行 `Debug.LogError($"...（{vp != null ? vp.url : "?"}）...")` 後,Console 一次跳四個錯(`CS8076 Missing close delimiter '}'`、`CS8361 A conditional expression cannot be used directly in a string interpolation`、`CS1003`、`CS1525`)。更要命的是:**只要專案任何一個腳本編譯失敗,整個 Assembly-CSharp 就建不起來,於是「所有」腳本都無法掛上,Add Component 也搜不到新寫的元件**——很容易誤以為是「新腳本沒被 Unity 認得/沒匯入」,其實是別處(或本檔)有編譯錯誤擋住全部。
- **原因**:C# 字串插值 `$"...{運算式}..."` 裡,`:` 是「格式分隔符」(如 `{x:F2}`)。直接寫三元 `a ? b : c`,編譯器把第一個 `:` 當成格式起點,後面整段就解析錯亂。
- **解法**:把三元式**用括號包起來** `{(a ? b : c)}`,或**抽成一行變數**再插入(本專案採後者,最不易再踩):
  ```csharp
  string u = (vp != null) ? vp.url : "?";
  Debug.LogError($"...（{u}）...");
  ```
- **連帶通則**:「Add Component 搜不到某腳本」**第一步永遠先看 Console 有沒有紅字**——任一編譯錯誤都會讓全部腳本掛不上,先清掉編譯錯誤,別急著 Reimport/找新腳本沒被認得的理由。

### D8. 觸發鏈「對話接對話」→ 對話關閉當幀玩家整個卡死（遊戲永久暫停、看不到新對話）
- **症狀**:用觸發鏈把 `對話 → …(giveItem) → 對話 → …` 串起來，跑到「前一段對話結束、要接下一段對話」時，畫面卡住：**玩家不能動、遊戲像被暫停、也沒有任何新對話跳出來**。前一段對話能正常播完、拿到道具的 toast 也有，就是接著卡死。
- **原因**:對話面板（`TalkPanel`/`DramaPanel`）在自己的 `OnClose` 裡**同步**通知觸發鏈接下去（`TriggerChain.NotifyDramaClosed`）。若鏈的下一步又是「開一段新對話」，等於在「面板正在關」的呼叫堆疊裡又去 `Open` 同一個面板 = **重入**。`UIPanel.DoClose` 的順序是先 `IsOpen=false`→`OnClose()`→再 `StartFade(0, deactivate)`：重入時新面板在 `OnClose` 中被 `DoOpen`（`IsOpen` 又設回 true），但控制權回到外層 `DoClose` 後那句 `StartFade(0, deactivate)` 把**剛開好的新面板又淡出停用**，而 `IsOpen` 停在 true → `UIManager.Recompute()` 看到「還有面板開著」持續**暫停＋擋輸入**，但那面板已被停用（看不見、Update 不跑、按鍵無法翻頁）→ 永久卡死。
- **解法**:對話關閉後的接鏈**延後一幀**再跑，等舊面板那一幀完全關乾淨、`Recompute` 已解除暫停，下一幀再開新對話就不會重入。新增常駐小幫手 `Assets/Scripts/Map/TriggerChainRunner.cs`（`NextFrame(Action)`，自動生成、`Update` 不受 timeScale 影響故暫停中仍會跑），`TriggerChain.NotifyDramaClosed` 改成 `TriggerChainRunner.NextFrame(() => OnCompleted(r))`。中間只差一幀、無感。見 [TRIGGER_CHAIN.md](TRIGGER_CHAIN.md) §5。
- **通則**:**永遠不要在一個模態面板的 `OnClose` 裡同步開另一個模態面板**（或任何會 `Open` 面板的邏輯）。要接續就延後一幀。

---

### D9. 背包裡的（測試）道具「時有時無/常常消失」——測試種道具與存檔還原的順序衝突
- **症狀**：某個新加的武器/道具（例：御靈水晶 13）明明進了背包，卻常常又不見了，時好時壞。
- **原因**：`SaveManager`（`[DefaultExecutionOrder(-500)]`，很早）開場會**自動載入活躍角色** → `InventorySystem.RestoreState` **先清空背包再依存檔還原**。若角色存檔是在「還沒有這個道具」時建立的（存檔裡沒有它），還原後背包就沒有它。而測試種道具的 `InventoryLauncher`（執行序 0，跑在 SaveManager 之後）原本寫成「**背包全空才塞**」→ 還原後背包非空 → 跳過不補 → 道具永遠缺；偶爾在全新空存檔時才會出現＝時有時無。
- **解法**：`InventoryLauncher` 改成「**缺哪把就補哪把**」（`for id 1..13: if(!HasAnywhere(id)) AddItem(id)`），因為它跑在 `RestoreState` 之後，就能把舊存檔缺的測試武器補回；補回後進廣場自動存檔會把它寫進存檔、之後就穩定。新增 `InventorySystem.HasAnywhere`（背包格+裝備欄都算，避免已裝備的又被重複補）。**通則**：任何「開場給預設物品」的邏輯要意識到它與存檔還原的先後——還原是清空重建，給道具要嘛在還原之後補、要嘛正式走存檔。（純測試用；正式改走撿道具/掉落系統。）（2026-07-09 記）

### D10. `CS1061 'RectTransform' does not contain a definition for 'SetActive'`
- **症狀**：新寫的面板編不過，錯在 `_summaryRoot.SetActive(true)` 這一行。看起來完全正常的一行。
- **原因**：`SetActive` 是 **`GameObject`** 的方法，不是 `Transform`／`RectTransform` 的。專案裡程式建 UI 的慣例是把 `UIBuilder` 回傳的 `RectTransform` 存成欄位（`RectTransform _summaryRoot`），所以手很自然就打成 `_root.SetActive(...)`——但 `RectTransform` 只有 `gameObject.SetActive(...)`。
- **解法**：`_summaryRoot.gameObject.SetActive(true)`。**通則（給 AI／給沒開 IDE 就大量寫 UI 程式碼的情況）：交檔前的自檢不能只做括號配對。** 這類「型別對不上但語法完全合法」的錯只有編譯器抓得到，所以至少要對常見誤用做一次字串掃描，例如：
  ```
  rg '\b_?[A-Za-z]*(Rect)?Transform[A-Za-z_]*\.SetActive\('
  ```
  同類還有 `Button.rectTransform`（見 D6）、`Image.sprite = Texture2D`、`Transform.position` 當 `RectTransform.anchoredPosition` 用。（2026-07-28 記）

### D11. 把格子「鎖起來」只在 `OnBeginDrag` 裡 return，結果東西照樣被拖走（沒有懸浮圖示，但真的搬了）
- **症狀**：鍛造台把裝備放上鐵砧後，背包來源那一格應該鎖住不能動。格子元件的 `OnBeginDrag` 明明已經 `if (locked) return;`，實測卻還是「拖得動」——把它拖到別格放開，東西真的換位置了（只是拖曳過程中沒有跟著游標的半透明圖示）。
- **原因**：**Unity 的 EventSystem 在滑鼠按下時就把 `eventData.pointerDrag` 設成那個格子了**，跟我們的 `OnBeginDrag` 有沒有做事完全無關。而共用的 `SlotDragController.Drop` 是這樣拿來源的：
  ```csharp
  var src = e.pointerDrag != null ? e.pointerDrag.GetComponent<ISlotView>() : _src;
  ```
  → 就算 `Begin` 從沒被呼叫（`_src` 是 null、也沒建 ghost），放開時 `Drop` 仍從 `pointerDrag` 撿回那個被鎖的來源並執行 `InventoryActions.Resolve`。所以症狀才是「看起來沒在拖、卻真的搬走了」。
- **解法**：**鎖要擋在共用拖放層，不能只擋在格子元件。** `SlotDragController` 新增
  ① `_src == null` 就直接 return（沒經過 `Begin` 的拖曳一律不成立）；
  ② 一個 `IsSlotLocked` 查詢鉤子（面板開啟時掛、關閉時拆），`Begin`／`Drop` 各自檢查來源與目標。
  格子元件那邊的 `if (locked) return;` 保留，但只當「提早收工」，不是唯一防線。
- **通則**：只要是「共用事件基礎設施 + 個別元件想擋掉某些操作」的結構，擋的地方要在**真正執行動作的那一層**；上游元件的 early-return 常常擋不住框架已經填好的狀態。另外 `OnEndDrag` 的收尾（清 ghost、還原 `blocksRaycasts`）**不要跟著 early-return 一起跳過**，否則狀態會殘留。（2026-07-29 記，見 [FORGING.md](FORGING.md) §4）

### D12. 面板一開就洗版「圖的尺寸跟版面表記的不一樣」，但圖根本沒動過（元凶是匯入設定的 Max Size）
- **症狀**：開鍛造面板，Console 一次噴七八條 `[ForgingPanel]「UI/Common/ForgingPanel_Btn」尺寸是 2048x573，但版面表記的是 2416x676`。去看檔案，明明就是 2416×676，沒人動過。
- **原因**：`ArtSpec` 的自檢是拿 `sprite.rect` 跟「PNG 檔案尺寸」比，但 `sprite.rect` 是**匯入之後**的尺寸——`.meta` 的 `maxTextureSize`（本專案預設 **2048**）會把超過的圖**等比縮小**再進遊戲。2416×676 → 2048×573（乘 0.8477）就是這麼來的。
- **解法**：**改成比「畫布比例」而不是像素數**。`PlaceArt` 的算式全是比值（`fullW/bw`、`rectW/fullW`…），等比縮放完全不影響擺放結果，所以那種情況本來就不該報警；真正要抓的是「重新輸出時畫布比例變了 ＝ 內容在畫布裡的相對位置跑掉」。`ForgingPanel` 與 `GachaPanel` 的 `LoadArt` 都已改成比 `w/h`，差 1% 以上才警告。
- **附帶提醒**：反過來說，看到這個警告時要先分辨兩種情況——① 只是 Max Size 縮圖（無害，現在不會再報）；② **真的換了圖**（那就要重量內容邊界框、更新 `ArtSpec`）。這次兩種同時發生：`ForgingPanel_Btn` 是①，`ForgingPanel_ItemFrame` 是②（1360×1210 換成了 1448×1296）。
- **順帶**：`Max Size` 會縮圖也意味著**素材開太大是白費的**。底部長按鈕在畫面上只有 ~240px 寬，卻放了 2416px 的原圖（進遊戲仍是 2048），等於 8~10 倍過取樣。依 [PERF_QUALITY_AUDIT.md](PERF_QUALITY_AUDIT.md) 的規範（大按鈕 256~512），把這張的 `maxTextureSize` 調到 512 就好，記憶體與載入都省。（2026-07-29 記）


### D13. 兩個過場/演出同時進行時，先結束的那個把還在生效中的輸入鎖一起解掉（玩家在不該能動的時候能動）

- **症狀**：血統變身演出（約 6 秒、期間玩家被鎖住不能閃避）中途被怪打死 → 死亡流程 `GameFlowManager.EndLevel` 也掛了自己的輸入鎖，接著變身演出跑完、解除鎖 → **死亡結算等待期間玩家又能走能打**。反過來也會發生：死亡流程先解鎖，把演出的鎖清掉。
- **原因**：`UIManager.SetExternalHold(block, pause)` 舊版是**單一組布林**（`_extBlock` / `_extPause`），沒有「誰掛的」概念，所以任何一方呼叫 `SetExternalHold(false, false)` 都會把全部人的需求一起清空。這與面板的需求不同——面板是逐一列舉 `_panels` 重算的，天生就是「任一要求就生效」。
- **解法**：`_extBlock`/`_extPause` 改成 **`Dictionary<string, (bool block, bool pause)>` 具名持有者**，`Recompute` 一併 OR 進去。舊的兩參數多載保留、內部用一個共用的預設 key（既有呼叫端行為完全不變，它們本來就共用同一組旗標）。**新程式一律用具名版** `SetExternalHold("我的系統名", true, false)`。
- **通則**：只要一個全域狀態可能被「兩個生命週期重疊的系統」同時要求，就不能用單一組布林——不是改計數器就是改持有者表。這個 bug 的可怕之處是它只在「兩件事剛好重疊」時才出現，平常測一百次都不會遇到。

### D14. 演出播到一半整個凍住不動，20 秒後結果才「跳」出來（元凶是某個 `PausesGame` 的面板）

- **症狀**：血統變身演出播到一半玩家按了 `B`（背包），畫面整個凍結——玩家趴著、電弧停在半空、雷柱不動；等很久之後新外型才突然 pop 出來。
- **原因**：兩件事湊在一起。① `InventoryPanel` / `StoragePanel` / `ForgingPanel` 都是 `PausesGame => true`，一開就 `Time.timeScale = 0`。② 演出用到的東西——`PlayerAnimator.Update`、`VfxInstance.Update`、`SegmentedLightningColumn.Update`、以及演出協程自己的等待——**全部吃 `Time.deltaTime`**，timeScale 歸零就整組停擺。最後是 `BloodlineSystem` 的逾時保險絲（用 `unscaledTime`）先到期，強制把外型套上去，所以看起來是「卡住很久然後結果直接跳出來」。
- **解法**：兩層。① 演出開頭 `UIManager.CloseAll()` 關掉已開的面板；② **演出期間鎖住會暫停遊戲的熱鍵**——`StorageBagCoordinator` 查 `BloodlineTransformFxRunner.IsPlaying`。⚠ 不能改成查 `IsGameplayInputBlocked`，因為背包開著時它本來就是 true，那樣按 `B` 會關不掉背包。
- **通則**：**做任何「跨數秒、吃 `Time.deltaTime` 的演出」之前，先問「這段期間玩家能不能開出一個 `PausesGame` 的面板」。** 能的話就得擋。另外，演出自己的「逾時保險絲」一定要用 `unscaledDeltaTime`，否則連保險絲都會被凍住（保險絲的意義就是在事情出錯時仍能跑）。
- **後續（2026-08-19）**：變身演出改成**刻意全程暫停**（見 **D15**），所以「面板把它凍住」這個死法本身已經不存在了。但**熱鍵仍然要擋**——理由從「會凍住」變成「會整片蓋在表演上面」。查詢對象也從 `BloodlineTransformFxRunner.IsPlaying` 換成 `BloodlineSystem.IsPerforming`（世界演出 ∪ 立繪面板）。另外補上 `ESC`：`UIManager` 的「沒有視窗開著就開設定面板」那個分支加了 `!_inputBlocked`，否則不入堆疊的 Overlay 演出面板不會被 `TopStackPanel()` 看到，玩家按 ESC 就能在演出上面疊一個設定面板。
### D15. 把一段演出改成「暫停播放」，結果演出整個不動了（每一個計時器都要跟著換）

- **症狀**：為了讓玩家在變身的 6 秒裡不會被怪打死，把 `SetExternalHold` 的 `pause` 從 `false` 改成 `true`。世界確實凍住了——但演出也一起凍住：角色倒到一半定格、雷柱停在第一幀、煙塵不播，只有螢幕震動和白閃還在動。
- **原因**：`Time.timeScale = 0` 之後，`Time.deltaTime` 恆為 0、`WaitForSeconds` 永遠不會到期。演出鏈上**每一個**吃遊戲時間的東西都會停：`PlayerAnimator` 的姿勢動畫、`VfxInstance` 的動畫與壽命、`SegmentedLightningColumn` 的幀推進、演出協程自己的 `Wait()`。震動與白閃之所以沒事，是因為 `MapCameraController.ConsumeShakeOffset` 與 `ScreenFader` **當初就寫成 unscaled**。
- **解法**：給每個元件一個 **預設 `false` 的 `Unscaled` 旗標**，由演出的持有者在生出它的當下打開；一般戰鬥特效因此行為零改變。
  - `VfxInstance.Unscaled` → 內部一律走 `Dt` 屬性（連 `FlashRoutine` 的 `WaitForSeconds` 也換成 `WaitForSecondsRealtime`，否則暫停中白光會定格在全白、`_flashCo` 永遠不歸 null）
  - `SegmentedLightningColumn.Unscaled`
  - `PlayerAnimator.UnscaledPose`（**只**影響倒下／趴地／爬起；走路待機仍吃遊戲時間，暫停時本來就該停）
  - 演出協程的 `Wait()` 直接寫死 unscaled
  - `Spawn` 系列本來就會回傳實體，所以**一個函式簽章都不用改**，生出來設旗標就好
- **通則**：**「這段演出要不要暫停」是一個會擴散到整條呼叫鏈的決定，不是一個布林。** 決定改之前先把鏈上所有計時器列出來——動畫、特效、協程等待、物理、以及**保險絲**。保險絲尤其容易漏，而它一旦被凍住就等於整個安全網失效。反過來說，若某個元件當初就寫成 unscaled，那多半是前人踩過同一個坑留下的，不要「順手改成 deltaTime 保持一致」。

### D16. 面板淡出還沒開始，遊戲就已經解除暫停了（`UIPanel.DoClose` 是先叫 `OnClose` 再淡出）

- **症狀**：血統揭示面板播完自動關閉，收尾有 0.4 秒淡出。但玩家在淡出**還沒淡多少**的時候就已經被丟回戰場——畫面上還壓著八成不透明度的黑遮罩和立繪，怪物已經在打他了，而他完全看不到場面。
- **原因**：`UIPanel.DoClose()` 的順序是 `IsOpen = false` → **`OnClose()`** → `StartFade(0)`。把「解除暫停」的回呼掛在 `OnClose` 上，等於**淡出開始的那一刻就解鎖**，整段淡出時間玩家都是「能被打、但看不見」。這在 `BossIntroPanel` 上不明顯（開戰資訊淡出時開打反而合理），到了「保護玩家」為目的的表演上就變成 bug。
- **解法**：**不要把收尾淡出交給 `UIPanel`。** 面板自己在 `Update` 裡把 `CanvasGroup.alpha` 淡到 0（unscaled），淡完才呼叫 `UIManager.Close(this)`；同時把 `FadeDuration` 改成「收尾階段回 0」，讓 `DoClose` 立刻收掉、`OnClose` 當場觸發回呼。開場淡入仍然用 `UIPanel` 的那一套。
- **順帶**：`IsShowing` 這種「表演進行中」的旗標也要延到**回呼真正放行的那一刻**才清，不能在 `OnClose` 就清——早一幀清的話「熱鍵解鎖」會比「解除暫停」早，玩家能在暫停狀態下按 B 開背包。
- **通則**：**「面板關閉」和「面板從畫面上消失」是兩個不同的時間點**，中間差一整個淡出。凡是「面板消失前玩家不該恢復控制」的表演，回呼就得綁在後者，而 `OnClose` 給的是前者。

### D17. 同一件事寫在兩個入口，長出一個「沒人打算做」的行為（左鍵也能喝掉不可逆的血統藥劑）

- **症狀**：作者回報「我原本的要求是在背包裡點**右鍵**使用物品，但我測試，點**左鍵**也能使用」。實際上左鍵點血統藥劑會直接跳確認視窗然後喝下去——而血統是**本世不可逆**的，等於一次誤點就定終身。
- **原因**：「使用道具」這件事**沒有唯一入口**，散在三個地方各寫一份：
  ① `InventoryPanel.OnSlotClicked`（左鍵）的 if/else 階梯裡有一條 `IsBloodline → TryDrinkBloodline`；
  ② `InventoryPanel.OnSlotRightClicked`（右鍵）也有一條，兩邊呼叫同一個私有方法；
  ③ `PotionHotkeys.Use` 自己寫了一整套「套效果 → 扣一瓶 → 播特效 → 清快捷格」。
  ①②是不同時期各自加上去的，當時還互相標註「兩邊行為刻意一致」——**那句話本身就是警訊**：兩個入口需要靠註解維持一致，代表它們遲早不一致。而且 `InventorySlotWidget.OnPointerClick` 寫的是 `if (右鍵) … else …`，所以**中鍵、側鍵也會被當成左鍵**。
- **解法**：收成一支非 UI 的 `Inventory/ItemUse.cs`，UI 只負責顯示。
  - `PlanUse(itemId)` 純計算（能不能用／理由／要不要先跳確認視窗），`TryUse(itemId, out message)` 真的用。照 `BloodlineSystem.Plan`／`TryDrink` 的樣板。
  - 立一條**全遊戲的鐵則**：**左鍵＝搬移／裝備／綁定（永不消耗），右鍵＝使用（唯一會消耗的滑鼠操作）**。左鍵那條 if/else 階梯裡從此不准出現任何會消耗東西的分支。
  - 三個把關點一起補齊，不然規則會在別的地方漏水：`InventorySlotWidget` 左右鍵**分別列舉**（不要 `else`）、倉庫的 `ItemSlotWidget` 改成只收左鍵、`SlotDragController.Begin` 只允許左鍵開始拖曳（否則右鍵按住稍微移動就變搬移，同一個手勢差幾像素兩種結果）。
- **通則**：**「兩邊行為刻意一致」是一個要重構的訊號，不是一個可以寫在註解裡的設計。** 只要一件會改變狀態的事有兩個以上的入口，它們就會分岔——不是今天，是下一次有人只改了其中一邊的時候。順帶一提，這次的分岔還不是「行為不同」，而是「**兩邊都能做一件本來只該有一個入口的事**」，這種更難發現：功能看起來完全正常，只是多了一條沒人打算開的門。

### D18. 改了預設值卻沒生效——因為 `ResetForPlayMode` 裡還寫死了第二份

- **症狀**：想臨時測英文版，把 `Language.Current` 的初始值從 `Lang.CN` 改成 `Lang.EN`，進 Play **畫面還是中文**。改對了、也重編譯了，就是沒反應。
- **原因**：`Language.ResetForPlayMode()` 裡有一行 `Current = Lang.CN;`（為了防「上一輪切成英文的殘留帶到下一輪」而加的，本身是對的）。而 `PlayModeStaticReset` 在每次進 Play 最早期就會呼叫它 ⇒ **欄位初始值在那一瞬間就被覆蓋掉**。等於同一個「預設語言」被寫死在兩個地方，改其中一個永遠無效。
- **解法**：抽成一個常數，兩邊都讀它。
  ```csharp
  public const Lang DefaultLanguage = Lang.CN;   // 要改預設語言只改這裡
  public static Lang Current = DefaultLanguage;
  ...
  ResetForPlayMode() { …; Current = DefaultLanguage; }
  ```
- **通則**：**關掉 Domain Reload 之後寫的每一個 `ResetForPlayMode`，都是「這個 static 的初始值」的第二個副本。** 只要它把值寫死，欄位初始值就永遠是死的。凡是 reset 要還原成某個預設，那個預設一定要是常數、不能各寫各的——否則下一個人（或三天後的自己）會盯著一行明明改對的程式碼懷疑人生。這其實就是 **D17** 那條「同一件事不要有兩個入口」在 static 初始化上的變形。

### D19. 為了消除警告而刪掉「留著隨時可切換」的程式碼——`const` 開關造成的 CS0162

- **症狀**：建置時跳 `warning CS0162: Unreachable code detected`，指到的那段程式明明是刻意留著的替代做法（例如「煙塵改成撒 3~4 顆」「角色素材翻面」「關掉火焰特效」）。
- **原因**：那些開關寫成 `const bool` / `const int`。**const 是編譯期常數**，所以 `if (SmokeBurstCount <= 1)` 在編譯時就被判定恆真，另一條分支變成 unreachable。危險的是這個警告會誘導人「把用不到的程式刪掉」——但那段不是死碼，是**下次要調表現時直接改一個數字就能切換的備援路徑**，刪了就得重寫。
- **解法**：把開關從 `const` 改成 `static readonly`。值一樣、行為一樣、效能差異可忽略，但編譯器不再把它當編譯期常數 ⇒ 兩條分支都會編譯（**不會爛掉**）、也沒有警告。
  ```csharp
  static readonly int  SmokeBurstCount = 1;    // BloodlineTransformFxRunner
  static readonly bool ActorFlipX      = false; // SaveSlotPanel
  static readonly bool EnableFireFx    = true;  // TitlePanel
  ```
- **通則**：**`const` 是給「這輩子都不會變的事實」用的**（陣列長度、表格欄位索引、數學常數）。凡是「之後可能想改改看」的旋鈕與開關，一律 `static readonly`——否則你會在某次建置被警告推著去刪掉自己刻意留的後路。判準很簡單：**這個值我未來會不會為了調整而改它？會的話就不要 const。**

### D20. 著色器警告 `use of potentially uninitialized variable (<函式名>)`——條件式 return 的假警告

- **症狀**：`Shader warning in 'Custom/EyeOpen': use of potentially uninitialized variable (blurSample)`。點名的是**函式名**不是變數名，而且那個函式每一條路徑明明都有 return。
- **原因**：著色器編譯器把回傳值當成一個「以函式為名的隱含變數」。函式裡有**提早 return**（`if (r <= 0.00001) return tex2D(...);` 後面還有一段最後才 `return c;`）時，它證明不了每條路徑都寫過那個隱含變數 → 報這個警告。**是假警告**，但每次建置都會跳。
- **解法**：改成**單一出口**——先算好預設值，需要時才在 `if` 裡覆蓋，最後只有一個 `return`。
  ```hlsl
  fixed3 c = tex2D(_MainTex, uv).rgb;   // r 太小就直接是答案
  if (r > 0.00001) { c *= 0.28; c += …; }
  return c;
  ```
- ⚠ 改寫時**要驗權重總和沒變**（這裡是 `0.28 + 8×0.09 = 1.0`），否則畫面亮度會悄悄跑掉。
- **通則**：HLSL/Cg 的函式盡量寫成單一出口。C# 那邊「提早 return 減少巢狀」是好習慣，但在著色器裡會換來這個雜訊警告，而雜訊警告最大的成本是**讓人開始忽略警告視窗**。

### D21. 開演時把 HUD 關掉，HUD 還是在——`Start()` 比「建立它的那支程式」晚跑
- **症狀**：劇情演出勾了「演出期間關閉血量 HUD」，開演時程式確實呼叫了 `Close<BottomHudPanel>()`，**畫面上血球照樣在**。而且只在「進關卡的第一張圖」發生，同 module 房間互跳反而正常。
- **原因**：**血量 HUD 有兩個會主動打開它的來源，其中一個的時機在關閉之後。**
  1. `MapManager.PlaceAndSetup` 依地圖決定開/關——它在呼叫 `CutsceneDirector.MaybeAutoStart` **之前**，所以開演時關掉是有效的；
  2. `PlayerController.Start()` 也會開一次（玩家**初次生成**時）——而 Unity 的 `Start()` 是在「建立這個物件的那支程式跑完之後」才呼叫，**比 `MaybeAutoStart` 晚** ⇒ 把剛關掉的 HUD 又開回來。
  玩家跨圖不重生，所以只有「這趟第一次生成玩家」的那張圖會踩到，其餘房間都正常——症狀有地圖選擇性，極難反推。
- **解法**：**不要只在開演時關一次，改成每幀維持**（`CutsceneDirector.EnforceHudHidden` 在 `Update` 裡呼叫）。這樣不管之後誰去開都蓋不過演出，也不必去修改每一個會開 HUD 的地方（那會變成一份要同步的清單）。同時把「有人想開過」記起來，收尾才知道要還原成開著。
- **通則**：**`Start()` / `Awake()` 不在你以為的位置。** 只要你在某一幀「建立一個物件，然後對全域狀態下指令」，那個物件的 `Start()` 會在你的程式跑完之後才執行，並且可能把你剛設定的狀態改掉。判斷準則：**「這個狀態有幾個來源會去寫它？」**——一旦超過一個，一次性的設定就不可靠，要嘛改成每幀維持（權威式），要嘛讓所有來源查同一個開關。前者省事、後者乾淨，但後者的清單會隨時間腐爛。（2026-08-22 記）

### D22. 「隱藏主角」只有第一次 Play 有效，之後永遠失效（要重開 Unity 才會好）
- **症狀**：劇情勾了「演出期間隱藏主角」，一開始正常，某次之後**主角就再也藏不起來**了——重新 Play 沒用、重進地圖沒用，只有重開 Unity 才恢復。看起來像功能被改壞了。
- **原因**：`PlayerVisibility.IsHidden` 是一個**純 C# 的 static bool**，而本專案已關閉 Domain Reload（見 `PlayModeStaticReset`）⇒ **它不會在每次 Play 歸零**。只要有一次 Play 是在演出播到一半時按停止（測試時很常見），`Show()` 就沒機會執行，`IsHidden` 殘留成 `true`；下一次 Play 進到 `Hide()` 的第一行 `if (IsHidden) return;` 直接返回 —— **從此再也不隱藏，而且完全沒有錯誤訊息**。
- **同一個根因還有第二種觸發方式（build 也會中）**：演出**被換圖打斷**時，`StartCutscene` 直接 `Destroy` 掉還在跑的上一個 director，協程當場中斷、`Cleanup` 永遠不執行 ⇒ 玩家永遠隱形、回憶特效永遠掛著、輸入永遠鎖著。
- **解法**（兩道都要）：
  1. 加 `PlayerVisibility.ResetForPlayMode()` 並註冊進 `PlayModeStaticReset`；`Hide()` 另外加保險——狀態說「藏著」但目標物件已經不在了就視為狀態壞掉、重來一次。
  2. `CutsceneDirector` 把「對全域狀態動過的手」收成一支冪等的 `ReleaseGlobals()`，`Cleanup` 與 **`OnDestroy`** 都會走到，被硬銷毀時至少還原得回來。
- **⚠ 修第 2 點時會踩到 `Destroy()` 的延遲**（同 **B12**）：`StartCutscene` 換演出時若只是 `Destroy(舊 director)`，舊的 `OnDestroy` 會在**幀尾**才跑——那時新演出已經把主角藏好了，安全網當場把它放出來。所以要**先同步呼叫舊的 `ReleaseGlobals()` 再 `Destroy`**，讓幀尾那次變成 no-op。
- **通則**：**任何「進入某狀態 → 之後要還原」的 static 開關，都要同時回答三個問題**：① Play 停止時誰還原（→ `PlayModeStaticReset`）；② 持有者被硬銷毀時誰還原（→ `OnDestroy` 安全網）；③ 還原的動作跟「下一個持有者開始」的順序誰先誰後（→ `Destroy` 是延遲的，要先同步釋放）。少任何一項，症狀都是「用著用著就壞了、而且不會自己好」。同一家族：`BloodlineTransformFxRunner.IsPlaying`、`BloodlineIntroPanel.IsShowing`、`DamageNumberManager._quitting`。（2026-08-22 記）

### D23. static 欄位依「宣告順序」初始化——共用陣列宣告在後面，前面的靜態建構就拿到 null（`TypeInitializationException`）
- **症狀**：`WeaponModeSpec` 第一次被碰到就丟 `TypeInitializationException`，內層是 `NullReferenceException`，發生在 `BuildModes()` 裡把 `BulletVisual` 這類共用欄名陣列 `Eff(...)` 進去的那一行。Unity 裡會變成「所有讀配方的東西全部掛掉」。
- **原因**：C# 的 static 欄位**照原始碼裡的宣告順序**逐一初始化。`_modes = BuildModes()` 宣告在前、`static readonly string[] BulletVisual = {...}` 宣告在後 ⇒ `BuildModes()` 執行時 `BulletVisual` 還是 null。跟 D 段其他 static 坑同一家族，但這條不是「Domain Reload 沒歸零」，是**初始化順序**。
- **解法**：被靜態建構用到的常數／陣列一律宣告在最前面（`WeaponModeSpec` 檔頭有註解）。更保險的寫法是把它們做成 `static readonly` 屬性或在方法裡就地 `new`。（2026-08-26 記，在 Cowork 用 mono 跑單元測試時抓到，Unity 一次都沒跑過就修掉了。）

### D24. 演出開場 `UIManager.CloseAll()` 把底部血球 HUD 一起關掉，之後永遠不再出現（換一張圖又自己好）
- **症狀**：在場景中喝血統藥劑、變身演出播完之後，**底部操控列的血球 HUD 整條不見了，而且不會再出現**——開背包、打怪、喝藥都叫不回來。走一次傳送點換到別張圖，它又自己回來了，所以看起來「時好時壞」。
- **原因**：`BloodlineTransformFxRunner.Run()` 開場呼叫 `UIManager.Instance.CloseAll()`（本意是把背包那類會整片蓋住演出的視窗關掉），但 **`CloseAll()` 是遍歷 `_panels` 全關、不分層**，HUD 層的 `BottomHudPanel` 照樣被關。而全專案只有兩個地方會把它開起來：`PlayerController.Start()`（**只在玩家初次生成那一幀**）與 `MapManager.PlaceAndSetup()`（**只在換圖時**）。喝藥變身既不重生玩家也不換圖，兩條路都跑不到 ⇒ HUD 就此消失，直到下一次換圖才被 `PlaceAndSetup` 補開回來（這也是「換張圖就好了」的來源，正好把真正的原因蓋掉）。**劇情演出踩過一模一樣的坑**，`CutsceneDirector` 用 `_hudWasOpen` 記下再於收尾開回來（見 D21），血統這條當初漏了對應的還原步驟。
- **解法**：還原點放在 **`BloodlineSystem.RestoreHud()`**，由 `FinishPerformance()` 呼叫：① `PlayTransform()` 在叫 `BloodlineTransformFx.Play` **之前**先記 `_hudWasOpen = ui.IsOpen<BottomHudPanel>()`（之後再問就永遠是 false）；② `FinishPerformance()` 解完 hold 後照旗標開回來。選 `FinishPerformance` 是因為它是「世界演出 ＋ 立繪揭示」兩段的**唯一共同出口**（正常結束、玩家中途死掉、保險絲逾時、`OnDestroy` 都會走到）；放在 Fx 的 `finally` 只蓋得住前半段，而且會讓血球在立繪揭示那一段從底下透出來。③ 開回來要加跟 `PlayerController.Start()` 同一條守衛 `!SaveConstants.IsIntroCutsceneMap(CurrentMapId)`，否則會違反「開場山道劇情場景(13/14)不顯示血球」那條規則。
- **通則**：**`CloseAll()` 不分層，任何演出用它清場前都要先記下 HUD 狀態、收尾還原**；而且還原點要挑「所有離開路徑的共同出口」，不要挑其中一段的 `finally`。同一家族：D13（鎖要具名）、D21（HUD 關了又被 `Start()` 開回來）——都是「演出跨系統改了全域狀態卻沒還乾淨」。（2026-09-01 記）

### D25. 改了倉庫每頁格數，**舊存檔一載入就把格數改回去**（UI 只畫得出新格數，資料卻是舊的）
- **症狀**:把 `StorageSystem.DefaultCols/Rows` 由 10×10 改成 5×5,新角色正常;**載入舊存檔的角色**卻會變成「UI 只有 25 格,但那一頁的資料其實還是 100 格」——第 26 格以後的東西**看得到位置卻拿不出來**(其實是連看都看不到,因為根本沒有那些格子的 widget)。
- **原因**:`ItemGridData.RestoreFrom` 第一行是 `if (dto.cols > 0 && dto.rows > 0) { Cols = dto.cols; Rows = dto.rows; }`——**存檔裡存了格數,而且讀檔時會拿它覆寫程式的設定**。原本的用意是「向下相容 / 未來支援每頁不同大小」,但實際效果是**格數的真相跑到存檔裡去了**,改程式改不動它。
- **解法**:把那一行拿掉,格數一律以程式端(`StorageSystem.DefaultCols/Rows`)為準;存檔裡超出新容量的物品會落到下面既有的 `AddStack` 分支、塞回前面的空位。**⚠ 縮小容量時,舊存檔裝得比新容量多的部分會塞不下 ⇒ 那些東西會消失**,動容量前先想一下手上的存檔。
- **通則**:**「版面/容量」這種由程式與美術決定的東西不要存進存檔**,存檔只該存「玩家擁有什麼、放在第幾格」。一旦存了,它就會在讀檔時反過來覆蓋程式,而且症狀是「改了沒反應」這種最難查的形式。背包端沒有這個問題——`InventorySystem` 的容量是純 `const`,存檔裡只有格號。

## E. 效能 / 顯示 (Performance & Display)

### E1. Windows build「幀數低 / 不順」,但 Mac 與 Unity 編輯器都很順
- **症狀**:Windows build 在 PC 上跑覺得幀數低、不流暢;Mac build 與編輯器都很順。**從專案最初(只有四道牆+幾隻怪+主角)就這樣**,內容很少不該卡。
- **原因**:**不是效能問題,是顯示線路 + VSync。** 用效能面板(`PerfHud`,見 [DISPLAY_SETTINGS.md](DISPLAY_SETTINGS.md))實測:GPU 一幀只畫 **~1.5ms**(RTX 3060)、CPU 主緒 **~0.3ms**,引擎能力遠超數百 fps;但 FPS 鎖在 **59.9**、每幀 **16.68ms** 且**最差一幀也是 16.7ms(零掉幀)** → 那 16ms 幾乎全是 **VSync 在等垂直同步**。該遠端 PC 透過 **ATEN 4K HDMI 裝置(KVM/延長器/擷取)**出畫面,其 EDID 只提供 **~59.9Hz**(進階顯示設定只有 59.885/59.940/59.950 可選);而開發用的 Mac 是 **120Hz**,兩邊一比才覺得 Windows「卡」。本質是**顯示線路 60Hz vs Mac 120Hz 的落差**,不是遊戲跑不動。
- **解法**:
  - **先用面板自證**:`PerfHud`(按 **P** 開)→ 看「瓶頸」會顯示「受 VSync 限制」;點 **VSync(V)** 切到「關」→ FPS 立刻飆到數百(伴隨畫面撕裂),證明引擎沒問題、限制在螢幕刷新率。
  - **要高刷體驗**:把支援高刷的螢幕**直接插進顯卡**(繞過 ATEN/KVM 那顆裝置),VSync 維持開著,遊戲會自動跑到螢幕刷新率。
  - **不需要為效能優化任何東西**。一般玩家用自己的螢幕直連顯卡,順暢度=自己螢幕的刷新率,不會碰到這個。上架前要做的是「玩家畫面設定選單」(VSync/幀率上限/視窗模式),見 [DISPLAY_SETTINGS.md](DISPLAY_SETTINGS.md)。
  - **通則**:看到「某平台幀數低」先別急著怪 code——先用 `PerfHud` 看 **GPU ms / CPU ms / 是否被 VSync 鎖在刷新率**,區分「真的算不動」與「只是被顯示同步/線路擋住」。KVM、HDMI 延長器、擷取盒、遠端桌面串流都常把刷新率鎖在 60Hz(甚至 30Hz)。

### E2. 某張地圖左右兩側不是純黑、而是藍色(場景外露出底色)
- **症狀**:某些地圖(例 `RedBridalGown_LivingRoom2`)左右兩側、地圖沒覆蓋到的地方是**藍色**,不是純黑;其他地圖看起來卻是黑的。誤以為是「這張地圖的問題」。
- **原因**:那片顏色是 **Main Camera 的背景(Solid Color clear)色**,不是地圖。場景相機底色原本是藍 `RGB(0.192,0.302,0.475)`(Unity 預設藍)。會不會看到只取決於**地圖有沒有填滿畫面**:整張地圖模式 / 夠大的圖填滿畫面 → 看不到底色;**鏡頭跟隨且地圖比畫面窄**(如關卡起始圖 LivingRoom2)→ 左右露出相機底色 → 看到藍。所以是相機底色問題,與單張地圖無關。
- **解法**:讓相機底色一律純黑。在 `MapCameraController.Apply()` 取得 `_cam` 後**強制** `clearFlags = SolidColor`、`backgroundColor = Color.black`(每次載圖、每種相機模式都套,不依賴場景設定);並把場景 `MainScene.unity` 的 `m_BackGroundColor` 也改成黑(避免載圖前閃藍 / 編輯器預覽一致)。**通則:畫面上「地圖以外」的顏色 = 相機 clear 色,要改去相機,不是去找地圖。**

### E3. 套了某後處理/氛圍(shader)後,整個畫面變成一片洋紅/粉紫
- **症狀**:改了 `Atmosphere.shader`(氛圍後處理)後,Game 視窗整片**洋紅色**(亮粉紫 ≈ `RGB(230,46,243)`)。而且**不管 `Atmosphere` 填哪個 type 都一樣**洋紅,連原本正常的型別也是。
- **原因**:洋紅是 **Unity 的「shader 編譯失敗」錯誤色**(error/magenta shader),不是某個 type 的調色。因為整個效果是**同一個 shader**(`Custom/Atmosphere`,用 `_Mode` 切型別),**只要任何一處編譯錯誤,整支 shader 就掛掉 → 所有 type 全變洋紅**。實際撞到的雷:在 type 15 電視雜訊裡用了 `float line = ...`,而 **`line` 是 HLSL 保留字**(幾何著色器圖元),整支編不過。容易誤判成「指令數太多 / 某個 type 的數值問題」而亂調。
- **解法**:
  - **先看 Console 的紅字**:shader 編譯錯誤會明確寫「哪一行、什麼錯」(例:`undeclared identifier` / `syntax error` / `reserved keyword`)——那是最快的線索,別瞎猜。
  - 本次解法:變數別用保留字,`line` 改名 `ln`。其他易撞的保留字/內建名:`line`、`point`、`triangle`、`vector`、`matrix`、`sample`、`texture`、`sampler`、`in`/`out`/`inout`,以及內建函式名 `cross`/`mul`/`dot`(當區域變數雖可 shadow,但若同段又要呼叫該函式就會出事)。
  - **通則:全螢幕單一純色(尤其洋紅)≈ shader 沒編過**,先去 Console 找編譯錯誤,而不是調該效果的參數。順帶:多型別共用一支 shader 時,所有 `_Mode` 分支會被攤平進同一個 pixel shader,指令量偏大,必要時加 `#pragma target 3.5` 提高上限(但那是「指令過多」的解,與本則的語法錯誤是兩回事)。

### E4. 程式生成的 SpriteRenderer 給大 sortingOrder，物件存在卻整個看不到
- **症狀**:做場景特效(火雨,見 [SCENE_EFFECT.md](SCENE_EFFECT.md))時,Hierarchy 看得到火球物件一直在生,**畫面上卻什麼都沒有**。
- **原因**:`SpriteRenderer.sortingOrder` 雖宣告為 int,**實際是 16-bit(範圍 −32768~32767)**。給超大值(當時填 `2000000`)會**溢位繞回**:`2000000` 繞回後 ≈ **−31616(負)** → 比背景(`sortingOrder = −1000`)還低 → 被不透明背景蓋住、整個看不到。詭異的是地上物用 `1000000` 卻正常——因為 `1000000` 繞回後 ≈ **+16960(正)**,仍在背景之上,看起來沒事。
  > ⚠️ **後續（2026-08-18）：那個「剛好沒事」其實只是還沒踩到。** 地上物的公式是
  > `1000000 + zOrder*10000 + …`，`zOrder = 1` 繞回後會落到 **21960~31960**，正好壓在所有表演層之上。
  > 詳見下面的 **E15**。教訓：**靠溢位繞回「剛好落在對的地方」不是安全，是還沒被觸發的地雷。**
- **解法**:`sortingOrder` 一律用**合法範圍內(≤32767)**的值。火雨改用 `30000`(在合法範圍、又高於地上物繞回後的 ~17000~22000,確保畫在最前)。**通則:任何 runtime 建的 `SpriteRenderer`,sortingOrder 別超過 32767;要「畫在最上層」用接近上限的值(如 30000),不要用上百萬的數字。**

### E5. fps 明明 60(甚至數百)，角色移動仍有規律的微抖動(judder)
- **症狀**:PC 上 VSync 60fps 或解開 VSync 讓 fps 狂升,走路時仍「說不出的不順」;fps 數字完全正常。
- **原因**:兩件事疊加:① 物理 Fixed Timestep 是 0.02(**50Hz**),與 60Hz 螢幕形成拍頻——每 6 幀就有 1 幀物理沒更新或更新兩次;② Player/Monster 的 Rigidbody2D **Interpolate 全關**,角色位置直接吃 50Hz 物理步進 → 每秒約 10 次「跳半格」。相機(LateUpdate+SmoothDamp)是平滑的,角色是抖的,對比下更明顯。**抖動與 fps 高低無關**,所以拉高 fps 沒用;KVM 鎖 60Hz 下 fps>60 根本顯示不出來,只會撕裂(參 E1)。
- **解法**:Player/Monster prefab 的 Rigidbody2D `Interpolate = Interpolate`(m_Interpolate: 1);TimeManager `Fixed Timestep` 改 `0.016666668`(60Hz)。**通則:fps 正常卻不順,先查「物理頻率 vs 螢幕刷新率」與 Rigidbody 內插,不是查效能。**詳見 [PERF_QUALITY_AUDIT.md](PERF_QUALITY_AUDIT.md) §1。

### E6. PC build 畫面粗糙有噪點、鏡頭移動時閃爍,Unity 編輯器裡卻好好的
- **症狀**:1080p PC build 世界畫面「髒、粗糙」,鏡頭移動時整個畫面微微蠕動閃爍;Mac 編輯器 Game view 看不出問題。
- **原因**:地圖素材 256px/格,但相機顯示 10 格高 → 1080p 一格只有 **108px**,素材被**縮小到 0.42 倍**;而 runtime 載圖用 **FilterMode.Point 且無 mipmap**——Point 在「放大」時是像素風,在「縮小」時是災難:每個螢幕像素只隨機挑 1 個原圖像素、丟掉週邊 5 個 → 噪點+移動閃爍。Mac Retina 的 Game view 像素密度接近 1:1 取樣,所以編輯器看不出來(解析度愈低愈慘)。
- **解法**:`MapSpriteLoader` 預設改 `FilterMode.Bilinear`,`new Texture2D(..., mipChain: true)`(LoadImage 會自動生成 mipmap,記憶體 +33%)。遊戲內按 **F** 可即時 A/B 對比 Point/Bilinear。**通則:貼圖會被「縮小」顯示時,必須 Bilinear+mipmap;Point 只適合 ≥1:1 的整數倍放大。**詳見 [PERF_QUALITY_AUDIT.md](PERF_QUALITY_AUDIT.md) §2。

### E7. UI icon/按鈕看起來很髒、顆粒很大,懷疑是美術風格問題
- **症狀**:背包 icon、關閉鈕等 UI 元件顆粒感重、邊緣髒,懷疑黑暗像素風格不適合。
- **原因**:**與風格無關,是縮小倍率**。icon 原圖 256~500px,實際顯示只有 45~70px(= 5~10 倍縮小),匯入又是 Bilinear+無 mipmap+maxTextureSize 2048(不會被縮) → GPU 只取 2×2 texel,等於在 10×10 區域亂抽 4 點 → 顆粒與髒邊。
- **解法**:**不用重畫**,改 .meta 的 `maxTextureSize` 讓匯入器先做高品質縮圖:小 icon → **128**、中型按鈕 → **512**、面板背景不動。**通則:UI 圖的原始尺寸 ≈ 顯示尺寸 × 2 就好,大圖硬塞小格子一定髒。**素材尺寸規範見 [PERF_QUALITY_AUDIT.md](PERF_QUALITY_AUDIT.md) §4。

### E8. 傳送門綠幕「突然消失」，變成門周遭一片綠光
- **症狀**:場景特效的傳送門（SceneFx kind=portal）原本是貼合門洞的一片綠色光幕，某次改版後光幕不見了，只剩門周圍一大片淡淡綠光。
- **原因**:程式生成貼圖的 **PPU 沒跟著解析度改**。`PortalFx.FillSprite()` 把貼圖從 64px 提到 256px（修對角脊線那次），但 `Sprite.Create(..., pixelsPerUnit: 64)` 沒改 → sprite 從 1×1 世界單位變 **4×4**，`localScale=_size` 再乘上去 → 光幕變 4 倍大（3.5×4.5 的門洞矩形變成 14×18 的大綠罩）。門洞內只剩貼圖中央一小塊、整體被攤薄，看起來就是「綠幕消失、周遭泛綠光」。
- **解法**:程式生成 sprite 一律 **PPU = 貼圖邊長**（`Sprite.Create(tex, rect, pivot, n)`），sprite 恆為 1×1 世界單位、由 localScale 控制實際大小。**通則:改程式生成貼圖的解析度時，檢查 `Sprite.Create` 的 pixelsPerUnit 是否跟著改——n 與 PPU 綁死（或抽同一個常數），否則所有用 localScale 定尺寸的物件全部默默變大/變小。**

### E9. AI 產的 UI 素材貼上去「位置怪怪的、周圍一大圈空白」——素材是整張畫布輸出，內容只佔中間一小塊
- **症狀**：拿 AI 產的介面素材（機台、標題條、按鈕底…）照設計稿的尺寸放進 uGUI，結果元件之間的間距全跑掉、對不齊；把 Image 拉到「看起來對」的大小時，實際圖案又太小。用 `preserveAspect` 也救不回來，因為那只保住整張圖的比例。
- **原因**：AI 出圖幾乎都是**固定畫布**（1536×1024、1000×250 這種），實際內容只畫在畫布中間一塊，四周是**透明留白**，而且每張圖的留白比例都不一樣。uGUI 的 `RectTransform` 對齊的是**整張圖**，不是「有顏色的那塊」——所以你以為在對齊機台，其實在對齊一張比機台大 40% 的透明矩形。**這不是匯入設定或 pivot 的問題，重設 pivot 也只是換一個對不準的方式。**
- **解法**：**別去改圖，改成「量一次、程式反推」**。對每張素材量出「內容的 alpha 邊界框」，寫成一張表：
  ```csharp
  struct ArtSpec { public string path; public float fullW, fullH, bx, by, bw, bh; }
  // 例：機台圖畫布 1536×1024，內容框 (350,8) 寬 835 高 978
  ```
  再用一個 `PlaceArt(img, spec, contentH, center)` 由「我希望內容框多高／中心在哪」**反推**整張圖該給多大的 `sizeDelta` 與該偏移多少。版面常數從此全部描述**內容框**，跟畫布留白脫鉤。量邊界框可以用 PIL：`Image.open(p).getchannel('A').getbbox()`。
  **關鍵配套**：`LoadArt` 載入時比對 sprite 的實際尺寸和 `fullW/fullH`，不符就 `Debug.LogWarning`。因為這張表是「量出來的常數」，**素材重出圖／改尺寸時它會默默失效**——有這個警告，重出圖會當場報，而不是進遊戲才發現版面整個歪掉。（2026-07-28 記）

### E10. 同一個格子裡，有的物品 icon 大得剛好、有的小得只剩一半——留白比例不一樣（E9 的物品 icon 版）
- **症狀**：背包格子大小完全一樣、`sizeDelta` 也一樣，畫出來卻是劍塞滿整格、藥水只有格子的三分之一。`preserveAspect` 打開也沒用。
- **原因**：跟 E9 同一個根因，只是發生在**數量會一直增加的物品 icon** 上。2026-08-07 量過 30 張 icon，**不透明內容佔長邊的比例從 41% 到 100%**（`item_hpPosition_s` 是 500×500 的畫布裡只有 146×206，`weapon_sword` 則是整張都畫滿）。uGUI 對齊的是整張圖，所以留白多的那張看起來就小 2.4 倍。
- **為什麼不能照 E9 的解法**：E9 那套「量一次、寫成常數表」對**固定的幾張面板素材**很好用，但物品 icon 會一直加，每加一張就要記得回來量、記得更新表——正是本專案一再踩的那種「改了要記得同步」的坑（見 C 類）。
- **解法**：**改成執行期自動量**。用 `Sprite.vertices`（sprite 的緊貼網格頂點）取內容的外接框，再反推 Image 的 `sizeDelta` 與偏移，讓「看得見的那塊」正好塞滿呼叫端給的內容框。實作在 `UI/IconFit.cs`，並掛在 `ItemIcons.Apply`（畫物品圖示的唯一入口）裡，所以背包／倉庫／鍛造／結算／抽選／HUD 一次全部生效。
  - 這條路**不需要貼圖開 Read/Write**（開了會多一份 CPU 記憶體，而且新圖還得記得勾——又是一個會忘的步驟）。前提是 icon 的匯入設定是 **Mesh Type = Tight**（`spriteMeshType: 1`，本專案的預設就是），Unity 才會依 alpha 產生貼合外形的網格。萬一哪張是 Full Rect，頂點就是四個角 → 自動退回「不縮放」，行為與以前相同、不會炸。
  - 呼叫端給的 `sizeDelta` 語意從此變成**內容框**（看得見的那塊會塞滿它），不再是「整張圖多大」。
  - ⚠ 副作用：留白多的圖，`Image` 的 rect 會被放大到**比格子還大**（例如藥水在 95×92 的格子裡 rect 是 183×183），只是多出來的部分全是透明。icon 是 `raycastTarget=false` 所以不影響點擊；但**若之後要在格子上加 `Mask`／`RectMask2D`，要記得這件事**。
  - 每次畫都要從「呼叫端最初設定的那個框」重算，不能拿「現在的 sizeDelta」當基準（會越畫越大）。原始值存在 `IconFitBox` 這個小元件上。（2026-08-07 記）

### E11. 半透明的 UI 疊色「比調的時候重很多」——專案是 Linear 色彩空間
- **症狀**：滑鼠移到裝備欄上，整格變成一大塊黃色看板。程式裡寫的是 `alpha = 0.22`，照直覺應該只是「微微發亮」。反過來也有：壓黑用的遮罩明明寫 0.6，實際看起來根本沒暗多少。
- **原因**：專案設定是 **Linear 色彩空間**（`ProjectSettings.asset` 的 `m_ActiveColorSpace: 1`）。Linear 的混色是在「線性光」上做的，不是人眼直覺的 sRGB。結果只有一句話：**亮色疊在暗底上比你以為的重很多；暗色疊在亮畫面上比你以為的淡很多。**
  實測：`(1, 0.82, 0.3, α=0.22)` 疊在 RGB(20,20,20) 上——
  Gamma 空間會是 **RGB(73, 62, 32)**，Linear 空間是 **RGB(129, 106, 41)**，
  等於「看起來像 Gamma 的 α≈0.45」，**足足重了一倍**。（作者截圖量出來是 (128, 110, 56)，與 Linear 的預測吻合。）
- **怎麼判斷是不是這個問題**：把畫面上那塊顏色的 RGB 量出來，用 `a*C^2.2 + (1-a)*BG^2.2` 開 1/2.2 次方算一遍。**對得上 = Linear 疊色，不是有兩層疊在一起。** 這招也能反過來排除「是不是不小心兩個高亮同時亮著」——兩層疊起來會明顯更亮。
- **解法**：
  1. **不要照 Gamma 的直覺填 alpha**。深底上的亮色高光，α 大概要填「感覺值的一半」。
  2. **更好的做法是別用大面積半透明**。背包 hover 就是改成**只描邊不填滿**（`UI/SlotOutline.cs`）——格子再大也只是一圈線，跟面積脫鉤，順便把「滑鼠在這裡」和「這格可以放」兩種提示從視覺上分開。
  3. ⚠ **不要拿著清單一次全改**。這些數值當初都是「看畫面調到順眼」定下來的，也就是說**它們本來就已經是 Linear 下看起來對的值**；真正會出事的是「同一個數值後來被套用到大很多的區塊」（背包 hover 就是：舊裝備欄 104×162 → 新的 221×258，面積 3.4 倍）。所以是**看到哪裡不對再回頭查**。
- 全專案寫死的半透明數值清單（含等效 alpha）已掃過一遍，見 2026-08-07 的對話產出；重點是 `UIManager.backdropColor`（0.60 → 等效只有 0.34，視窗背後其實沒那麼暗）、`UIBuilder` 輸入框底（0.10 → 等效 0.30）、三個面板的按鈕 hover/pressed tint（0.16/0.28 → 等效約兩倍）、文字陰影（0.85 → 等效 0.58）。（2026-08-07 記）

### E12. 調加色（Additive）圖層的亮度，`_Intensity` 這個數字騙人
- **症狀**：兩個加色圖層疊在一起，A 的 `_Intensity` 是 1.4、B 是 0.85，照理 A 該亮很多，實際上 B 完全把 A 壓過去、A 等於不存在。怎麼微調 `_Intensity` 都救不回來。
- **原因**：`Custom/AuraGlow` 的算式是
  `col = 貼圖RGB × 貼圖alpha × 顏色rgb × 顏色a × _Intensity`
  **貼圖自身的 alpha 會先乘一刀**，而且兩張圖差很多。實例：佛光 `buddhaLight_01.png` 中心 alpha 只有 **0.549**，卍字 `Manji.png` 是白色去背、筆畫 alpha 是 **1.0**。再乘上佛光的明滅係數（0.45~1.0，中值約 0.7）：
  - 佛光實際量 = 0.55 × 0.7 × 1.4 = **0.42**
  - 卍字實際量 = 1.0 × 0.30(color.a) × 0.85 = **0.43**
  兩者**完全打平**。而卍字是實心筆畫、面積又大 1.85 倍，柔光的佛光自然完敗。
- **解法**：**比較兩個加色圖層的強弱，一定要把「貼圖 alpha × 顏色 a × `_Intensity`」整串算出來，不能只看 `_Intensity`。** 拿 Python/小工具把 PNG 的不透明區平均 alpha 量一下最快。
- **順帶兩條**：
  1. **加色的紫疊在暖色光池上會變粉紅**。加色只能往上加，紫的紅通道加到本來就偏紅的地板 → 粉紅。想在暖光裡還讀得出紫，紅通道要壓低（實測 (0.62,0.30,0.95) → 改 (0.40,0.16,0.98) 才對）。
  2. **不要拿自己合成的暗場景估參數**。實機的提燈光池比想像中亮得多（從截圖量到暖光池中心約 RGB 0.47/0.37/0.27），照合成圖調好的值一進遊戲就被洗掉。**要估疊色參數就拿實機截圖量地板亮度再算。**（2026-08-17 記）

### E13. 兩個「發光」的圖層疊在同一個位置，永遠只看得到其中一個
- **症狀**：想在一個發光的圓上再疊一個發光的符號，讓兩個都看得清楚。把圓調亮 → 符號不見；把符號調實 → 圓不見；中間值 → 兩個都糊。調了三輪 alpha 都無解。
- **原因**：**這是零和的，不是參數問題。** 兩層同位置、同色相、同時出現，而且**都靠「比較亮」被看見**——在加色混合下，亮度是唯一的可辨識維度，一層佔了另一層必然讓位。繼續調 alpha 是在同一個維度裡搬預算，跳不出去。
- **解法**：**讓兩層不要爭同一個維度。** 最有效的是明暗反相——
  - 一層維持**加色發光**（亮）
  - 另一層改成 **alpha 混合的暗色剪影**（吃光）
  在被照亮的地板上，暗剪影的輪廓極清楚，而且完全不跟發光層搶亮度。
  ⚠️ **暗剪影必須畫在光的「上面」**（`sortingOrder` 較大）。畫在下面會被加色光直接填亮而消失。
- **推論**：**加色（`Blend One One`）永遠做不出「不透明」**——它只讓底下變亮，遮不住任何東西。所以「把加色圖層的 alpha 調到 1 讓它變實心」這件事本質上做不到，要實心就得換成 alpha 混合。
- 同一條道理的另一個版本見 [E11](#e11-半透明的-ui-疊色比調的時候重很多專案是-linear-色彩空間)：**優先用明暗對比與描邊，別靠大面積半透明。**（2026-08-17 記）

---


### E14. 角色「可以變大」之後，所有靠 `transform.position` 或 `SpriteRenderer.bounds` 定位／定大小的東西全部要重驗

- **症狀**：血統二階體型 1.5 倍之後，佛光光環縮在肚子上、雷擊劈到肩膀而不是腳、集氣光圈沉到小腿、被打時被擊退得比一階遠。
- **原因**：三個平常成立、角色一變大就同時失效的**隱含假設**。
  1. **`transform.position` ≒ 身體中心**。玩家 sprite 是置中 pivot，所以 transform 一直約等於身體中心，大家就直接拿它當「角色在哪」。改成腳底錨點放大之後，身體整個往上長，transform 變成「腳踝附近」——釘在 transform 上的光環、光圈全部會沉下去。
  2. **`SpriteRenderer.bounds` ≒ 可見身體**。bounds 含不含四周透明留白，取決於 sprite 的 mesh 型別（Tight／FullRect），在「執行期 `Sprite.Create`」這條管線上**沒有保證**。拿它當「腳在哪」會偏低、當「多高」會偏大。
  3. **寫死的世界半徑就是「剛好」**。佛光的 `Radius=1.2` 對 1.95 高的角色剛好罩住，對 2.92 高的就變成比身體還窄——它從來沒看過身體，只是以前身體只有一種高度。
- **解法**：
  - 幾何**不要用 bounds 猜**，改從縮放參數解析算：`PlayerAnimator` 在 `Setup` 時把各動作的「可見高」與「可見腳底相對 transform 的位移」算好存起來，`PlayerController` 對外提供 `VisibleBodyHeight` / `FeetWorldPos` / `BodyCenterWorldPos`。要蓋住身體的用 `BodyCenterWorldPos`，要對準腳的用 `FeetWorldPos`。
  - 會**撐過體型變更**的持續型效果（影子、佛光光環、集氣光圈）集中在 `PlayerController.RefreshBodyScaledVisuals()` 重新對齊；**之後再加這類效果記得在那裡補一行**。
  - 寫死半徑的地面特效改成支援 **per-instance 半徑倍率**（`GroundEffectInstance.Radius = _data.Radius × _radiusScale`）。⚠ 絕對不要就地改 `_data.Radius`——那是 GroundEffectTable 的一列、**全遊戲共用同一個物件**（同 RecipeTable 共用配方的坑）。
  - 被圖寬帶著跑的**數值**要補償回去：擊退距離是「角色圖寬 × 百分比」，圖變大就退更遠；`HitReactionHandler.WidthScaleCompensation` 把體型倍率除掉，維持「體型是視覺、不動數值」。
- **通則**：**引入「同一個角色會有多種顯示大小」這件事，等於把所有寫死的世界單位常數都變成可疑的。** 動手前先全專案搜一遍 `transform.position`（特效生成處）、`bounds`、以及任何以世界單位寫死的半徑／偏移，逐一問「這個數字是不是預設角色只有一種大小」。

### E15. 天上劈下來的落雷，竟然被場景裡的一個燭台／花瓶擋住（表演層被地上物蓋掉）

- **症狀**：血統變身的落雷在紅嫁衣關卡播放時，**一部分電柱從地上物「底下」穿過去**。同一批地圖裡，頭上傷害數字、過關的離場卍字、傳送門特效、變身煙塵也都會被同一個物件蓋住。換到別張圖就正常。
- **原因**：`MapDepthSort` 的舊公式是 `1000000 + zOrder*10000 + round(-Y*100)`，**靠 16-bit 溢位繞回**落到 +16960 那一帶（見 E4）。這在 `zOrder = 0` 時是安全的（11960~21960，剛好在表演層 22000 之下），但 **`zOrder = 1` 會把整帶往上平移 10000 → 21960~31960，直接騎到所有表演層頭上**。
  - `zOrder = 1` 的正當用途是「整層往前」——桌上的花瓶、供桌上的香爐/供盤/燭台、屏風。紅嫁衣的祠堂、書房、柴房、客廳各有幾個，實測 sortingOrder 到 **27131~27409**。
  - 於是：掉落物名稱標籤(20000)、雷柱與大部分特效(22000)、變身電弧/煙塵(22050/22100)、傳送門與傷害數字(24000)、煙火與離場卍字(25000)——**六個表演層全部被一個燭台蓋住**。只有場景火雨(30000) 倖免。
  - 這是**既有的系統性 bug**，不是落雷帶進來的；落雷只是第一個「跨越整個畫面、一定會跟高處物件重疊」的效果，所以最先被看見。
- **解法**：`MapDepthSort` 改成**完全不繞回**——低基底 ＋ 把 Y 的貢獻夾在一個 band 內：
  ```csharp
  SortBase = 7000; BandStep = 6000; MinZOrder = -1; MaxZOrder = 1;
  int y = Mathf.Clamp(Mathf.RoundToInt(-worldY * 100f), 0, BandStep - 1);
  return SortBase + Mathf.Clamp(zOrder, -1, 1) * BandStep + y;
  ```
  世界帶因此固定在 **1000~18999**，全部表演層（20000 起）都在它之上。Y 的貢獻夾住還順便讓「zOrder 大的一定在前面」變成硬保證（舊版在地圖高度 > 100 單位時會失效）。zOrder 超出 ±1 會夾住並印一次警告——放任它往上跑就是重演這個 bug。
  - **驗算過再改**：386 個既有地上物兩兩比較，新舊公式的相對順序**完全一致**（世界內的遮蔽關係零改變），而且低位固定層（背景 -1000、可走地上物 5、地面特效 8、星星 20）仍在世界帶之下。
  - ⚠ `DipanProj_MapEditor` 的 `ObjectView.cs` 有**同一條公式的鏡像**，已一起改。
- **通則**：**排序值的「帶」要當成資源來規劃，不能靠繞回碰運氣。** 任何新的固定層，先看 `MapDepthSort` 檔頭那張配置表確認落點；任何會讓世界帶變寬的改動（加 zOrder 層數、放更高的地圖），先確認帶頂仍低於 20000。
### E16. 角色的頭被地上物蓋住（而且不管站多前面都蓋）
- **症狀**：玩家明明站在屏風的**前面（畫面下方）**，屏風卻畫在他頭上。走到更下面也沒用，永遠被蓋住。
- **原因**：那個地上物的**「層」被設成 +1**。看 [MapDepthSort](../DipanProj_Main/Assets/Scripts/Map/MapDepthSort.cs) 的配置表就懂了——`層 +1` 是 **13000~18999**，而**玩家與怪物永遠在 `層 0` 的 7000~12999**。所以 `層 +1` 的意思實際上是「**永遠畫在角色前面、完全不參與 Y 排序**」。
  實測紅嫁衣書房的 `furniture_bamboo_screen2`：層=1 → sortingOrder 13264；玩家站在 y=-3.5 是 7350，站到地圖最底 y=-10 也才 8000。**怎麼走都贏不了。**
- **`層 +1` 是給什麼用的**：**放在別的東西上面、玩家永遠站不到它前面的小東西**——桌上的花瓶、供桌上的香爐/供盤/燭台。這類物件的 sortKey（放置 Y）比它腳下那張桌子還高，不往前提一層就會被桌子蓋住。**大型落地家具絕對不能設**。
- **解法**：在地圖編輯器選取該物件 → 面板上會顯示「層 1」→ 按一次「**下移層**」變成「層 0」→ 存檔 → 跑 `Sync Map Assets`。
- **編輯器已補強顯示**（2026-08-19）：① 物件面板在「上移層／下移層」上方獨立一行寫出語意並上色（層 +1 橘色警示「⚠ 永遠蓋住角色」）；② **不點選也看得到**——物件工具下，場景上會把所有 `層 ≠ 0` 的物件畫外框常駐標示（橘框＋「＋」= 層 +1、藍框＋「－」= 層 -1，見 `ObjectSelectionOverlay`）。原本只有面板最上面那行結尾小小一個「層 1」，實際上等於看不到。
- **為什麼是現在才發現**：地上物碰撞改成貼合圖形之後（見 **B9**），玩家能走到的範圍變大，才第一次站到「屏風視覺會蓋到人」的那格。**這條 bug 本來就在，只是以前被過大的碰撞框擋著看不到。**
- ⚠ **同一批要留意的還有 6 個**（全專案 `層≠0` 只有 9 個）：客廳1 的 `decor_vase`、祠堂的 `ritual_incense_burner`／`ritual_offering_plate`×2／`light_candlestick`×2、柴房的 `weapon_sacredLamp`。這些都是正當用途的小型桌上物，但**碰撞縮小之後玩家能更靠近，同樣的遮蔽感會偶爾出現**，看到再逐一處理即可。（柴房的 `container_wood_crate` 是 `層 -1`，那是「壓在別人下面」，不受影響。）
- **通則**：**「整層往前/往後」這種全域旗標是逃生口，不是排序工具。** 它會讓該物件退出 Y 排序系統，一旦玩家能站到它附近就露餡。能用位置解決的就不要動層。（2026-08-19 記）

### E17. 編輯器裡想看的 sprite 永遠被半透明疊加層蓋住（GL 疊加層一定畫在 sprite 之上）
- **症狀**：地圖編輯器加了「傳送點對位」預覽（把遊戲真正的傳送點特效以 SpriteRenderer 畫在畫布上）後，那個光盤被 trigger 格子的半透明藍色蓋掉，只看得到一片藍紗，根本分不出外型的實際位置。
- **原因**：編輯器所有的疊加層（`TriggerOverlay` / `WalkableOverlay` / `ObjectSelectionOverlay` / `SceneFxOverlay` / `LightOverlay`）都是在相機的 **`OnPostRender`** 裡用 GL 畫的。`OnPostRender` 顧名思義是**整個場景（含所有 SpriteRenderer）畫完之後**才跑 —— 所以**它畫的東西必然疊在所有 sprite 之上，跟 sortingOrder 完全無關**。sprite 的排序值調到 32766 也一樣被蓋。
- **解法**：**讓那塊不要畫**，而不是調透明度或排序。`TriggerOverlay` 在對位模式下把傳送點的格子從 `GL.QUADS` 填色改成 `GL.LINES` 只畫外框——踩踏功能區照樣看得見，中間完全讓給外型動畫。調 alpha 是無效的：再淡也是一層紗，而且會同時吃掉動畫的顏色。
- **要真的「浮上來」只有一條路**：另開一台 depth 更高的相機、只渲染該圖層（同主遊戲互動星星的 `InteractOverlay` 作法）。編輯器這邊為了一個對位預覽不值得，就用「不畫」解。
- **通則**：**`OnPostRender` 的 GL ＝ 最上層，沒有商量餘地。** 在編輯器裡要讓某個 sprite 看得清楚，能做的只有「叫疊加層讓開」或「另開相機」，改 sortingOrder 是白費力氣。（2026-08-20 記）

### E18. 系統提示「跳了等於沒跳」——開著背包操作，訊息被背包蓋住
- **症狀**：喝過夜裔血統之後，開背包點殭屍血統藥劑，**畫面完全沒反應**；把背包關掉才看到「你的血脈已定為『該隱』，這一世不能再改變」那行提示還停在畫面上。玩家的認知是「這個按鍵壞了」，而不是「有訊息但我沒看到」。
- **原因**：`AlertPanel`（全遊戲系統訊息 toast 的唯一入口，32 處呼叫 `AlertPanel.Toast`）的 `Layer` 是 `UILayer.HUD`＝sortingOrder 0，而背包是 `UILayer.Window`＝100。**訊息確實跳了，只是畫在背包底下。** toast 顯示 1.6 秒 + 淡出 0.4 秒，玩家關背包時多半已經淡完，於是連「有訊息」都不知道。這不是背包獨有——任何 Window 面板（倉庫、鍛造、抽選、劇本、設定）開著時都一樣，而「操作失敗要給理由」這件事**幾乎都發生在面板開著的時候**，等於系統訊息最需要被看到的場合正好全部失效。
- **解法**：新增 `UILayer.System`（2026-08-22），`AlertPanel` 改掛這層。sortingOrder **刻意不照 `i * 100` 排**——那會是 400，反而被 `TutorialHintPanel`(460)、`GuideFingerPanel`(500) 這些自己 `overrideSorting` 的面板蓋住；改成 **700**，卡在「蓋過所有一般 UI 與教學疊層」與「不蓋過全螢幕接管的演出（Intro 1000 / 隧道 1200 / 影片 1300 / 劇情 5000）與黑幕（30000）」之間。完整排序表在 [UI_SYSTEM.md](UI_SYSTEM.md)「分層與排序」。
- **⚠ 放進 System 層的東西一律 `raycastTarget = false`**：它蓋在所有視窗之上，忘記關掉的話會靜默擋住底下面板的點擊——症狀又會變成另一種「點了沒反應」。`AlertPanel` 的底板與文字本來就都是 false（`UIBuilder.Text` 預設關掉），所以這次沒踩到。
- **通則**：**「回饋能不能被看到」跟「回饋有沒有發出」是兩件事，而前者是分層決定的。** 一個訊息系統掛在會被蓋住的層，等於在最需要它的情境下自動關閉；而且失敗是靜默的——程式看起來完全正常，log 也有，只有玩家看不到。另一條：**這種 bug 的症狀會偽裝成「功能壞了」**，先問「是不是根本沒跳」之前，先確認「是不是跳了但看不到」。

### E19. 把角色藏起來，結果影子還留在原地（而且暗場景的光圈也留在原地）
- **症狀**：劇情要「這段戲沒有主角」，於是把玩家 `SetActive(false)`。人是不見了，但**腳下那塊橢圓影子還停在原地**；在幽暗/噩夢氛圍的地圖上，**提燈的光圈也還亮在同一個位置**，空地上浮著一圈沒有主人的光。另外劇情演員走位到那附近會被一個看不見的東西撞開。
- **原因**：三件事各自獨立，共同點是**它們都不住在角色物件的階層裡，或不由角色的 renderer 決定**。
  1. **影子是獨立 GameObject，不是子物件**——`BlobShadow` 刻意把影子生成在角色外面（否則會被角色的 `flipX` 與體型縮放二次影響）。停用角色 → `BlobShadow.LateUpdate` 也跟著停 → 影子**既不跟隨也不消失**，定格在最後一幀的位置。
  2. **氛圍光圈由 `AtmosphereController` 每幀重算**，它讀的是「玩家 transform + 裝備的 `LightRadius`」，跟角色的 `SpriteRenderer` 開不開完全無關。
  3. **碰撞體不會因為看不見就失效**——`Collider2D` 只看 `enabled`，A\* 走位照樣被擋。
- **解法**：**不要停用整個角色物件，改成逐項關掉**。已收成 `Assets/Scripts/Cutscene/PlayerVisibility.cs`（劇情演出的 `hidePlayer` 勾選走這支）：關 `SpriteRenderer`（含子物件）＋ `BlobShadow.SetVisible(false)`（新加的 API）＋ `Collider2D`（含子物件），並由 `PlayerVisibility.IsHidden` 讓 `AtmosphereController.BuildLights` 跳過玩家光源。位置在隱藏時記下來，現身時放回去。
- **通則**：**「把某個東西藏起來」不是一個操作，是一份清單。** 判斷準則是「有哪些系統是**主動去找**這個角色、而不是**掛在**這個角色底下的」——影子（獨立物件）、光照（每幀掃）、物理（獨立的 collider 世界）、AI 目標搜尋、鏡頭跟隨，這些都不會因為 renderer 關掉而停止。之後要藏怪物、藏 NPC 時同一份清單重跑一次。
- **相關**：[SHADOW.md](SHADOW.md)（影子為什麼是獨立物件）、[ATMOSPHERE.md](ATMOSPHERE.md)（光源怎麼收集）、[CUTSCENE_DIRECTOR.md](CUTSCENE_DIRECTOR.md) §7。（2026-08-22 記）

### E20. 同一句台詞，加了 `\n` 手動換行之後字忽然變大一號
- **症狀**：對話框台詞從「這個給你吧，就剩兩張了」改寫成「這個給你吧`\n`就剩兩張了」（只是想控制斷句位置），字**明顯大了一號**。同一段對話裡幾句話字級忽大忽小。
- **原因**：uGUI 的 `resizeTextForBestFit` 是「**在這個框裡找一個塞得下的最大字級**」——它看的是排版結果，不是文字內容。兩行各 5 個字塞得下更大的字，一行 11 個字要折行、只能用小字，所以**作者眼中「同一句話」的兩種寫法，在 best-fit 眼中是兩種完全不同的排版問題**。
- **同一家族的第二個來源（更難發現）**：`MonsterSpeechPanel` 的底板是**兩張水墨泡泡隨機輪流**，而兩張的「奶油內文區」大小不一樣（220×98 vs 200×83）⇒ **同一句台詞每次講都可能是不同字級**，而且沒有規律可循。
- **解法**：不用 best-fit，**自己算字級**（`MonsterSpeechPanel.ComputeFontSize`）：
  ① 用**固定的參考框**（兩張底板取較小的那個奶油區）→ 抽到哪張都一樣大，而且大的那張一定塞得下；
  ② 中日韓字寬 ≈ 1 個字級、ASCII ≈ 0.55、行高 ≈ 字級 × 1.15，從上限往下找第一個塞得下的；
  ③ **有手動 `\n` 時先跑一輪「每段各佔一行」**（尊重作者排的斷句，否則字級會被挑到「那一段還要再自動折一次」的大小，手動的兩行變成三行、斷在作者不要的地方）；
  ④ `verticalOverflow = Overflow` 兜底，估不準時寧可溢出一點也不要被裁掉。
- **通則**：**「自動縮放到剛好塞滿」這類 API 的輸入是排版，不是語意。** 只要作者能用不影響語意的方式（換行、標點、空格）改變排版，同一段內容就會得到不同大小——而作者的心智模型是「這句話有多長」。要一致就得自己定義規則：**先決定「什麼東西應該決定大小」（這裡是字數），再讓其他東西（斷行位置）不影響它。**（2026-08-22 記）

### E22. 暫停中播的鏡頭震動震完不會回位——鏡頭卡在偏掉的地方，等暫停解除才慢慢滑回來
- **症狀**：喝血統藥劑，天雷打下來的那一瞬間**整個畫面偏掉**，之後整段變身演出、連立繪 tip 都維持在偏掉的構圖；tip 關掉之後鏡頭才自己滑回正確位置。看起來像「演出把鏡頭移走了」，但演出裡根本沒有任何運鏡步驟。
- **原因**：`MapCameraController.LateUpdate` 的震動是**最後直接疊在 `_cam.transform.position` 上、而且不寫回 `_vel`／`desired`**，靠「下一幀 SmoothDamp 會把鏡頭拉回基準位置」來保證不累積（原註解就是這樣寫的）。這個假設有一個沒寫出來的前提：**SmoothDamp 要真的在動**。而 `SmoothDamp` 吃 `Time.deltaTime`，**遊戲暫停時（`timeScale = 0`）完全不動**；震動本身卻是 `unscaledDeltaTime`（刻意的，暫停中播的演出要看得到震）。兩者搭在一起就變成「有位移、沒有回復力」——每幀 `position += 隨機偏移` 疊上去，0.25 秒的震動 ≈ 15 幀隨機漫步，震完停在累積的偏移量上。而血統變身**整段（世界演出 ＋ 立繪揭示）都在 `timeScale = 0` 底下**，所以要等 tip 關掉、時間恢復，SmoothDamp 才開始把鏡頭拉回玩家——症狀的時序完全對得上。
- **解法**：讓「不累積」由自己保證，不依賴 SmoothDamp。新增 `_shakeApplied` 記下這一幀疊了多少，**下一幀 `LateUpdate` 開頭先扣掉**再算基準位置（`Vector3 cur = _cam.transform.position - _shakeApplied;`）。這樣不管 `timeScale` 是多少，震動都只是「疊在基準上的一層」，震完立刻回到基準。`Apply()`（換圖，會直接寫 `transform.position`）順手 `StopShake()` ＋ 清 `_shakeApplied`，免得下一幀扣掉一個不存在的偏移。
- **通則**：**「這個偏移之後會被 XX 拉回來」是一種隱性依賴，要問清楚 XX 在暫停時還跑不跑。** 專案裡「演出＝unscaled、遊戲邏輯＝scaled」兩條時間軸並存（見 D15），任何「A 造成位移、B 負責回復」的配對，只要 A 是 unscaled 而 B 是 scaled，暫停時就會單邊生效。判準很簡單：**暫時性的偏移要自己記住、自己還原，不要借別人的收斂行為當還原機制。**（2026-09-01 記）

### E23. 人走到哪、另一邊的燈就整排熄掉（庭院這種全圖一屏的房間）
- **症狀**：四合院庭院（相機「整張地圖」模式）裡，玩家走到左半邊，右半邊的燈籠光池與傳送點冷光全部熄掉；走到右邊換左邊熄。燈籠素材本身還亮著（自發光的圖），熄的是照明光池。
- **原因**：兩個限制疊在一起。① 同框光源上限（當時 12 盞，`AtmosphereController.MaxLights`＝shader `MAX_LIGHTS`），超過的**整盞不餵給 shader**——不是變暗、是消失；② 挑選基準是**離玩家最近**——全圖一屏的房間所有燈同時在畫面上，庭院的門樓燈籠＋側牆燈籠＋六個傳送點冷光＋月光＋玩家體光超過 12 盞，「離玩家最遠的那半邊」就隨走位輪流被踢。相機跟隨的房間看不出來，因為被踢的燈都在畫面外。
- **解法**（2026-08-28）：① 上限 12 → **20**（三處同步：`MaxLights`、shader `MAX_LIGHTS`、編輯器 `LightPreview.GameMaxLights` 警告門檻）；② 挑選基準改**相機中心**——全圖模式相機不動，挑選結果恆定不再隨走位跳燈；跟隨模式相機≒玩家、行為不變。玩家自己的燈（佛燈/體光）永遠佔第一個名額，不受影響。
- **通則**：**「取離 X 最近的 N 個」這種截斷，X 要選「觀察者」而不是「角色」**——決定該不該畫的是畫面，不是玩家腳站在哪。另外編輯器照明預覽的超標警告就是防這個坑的，擺樞紐房照明時開著看盞數。

---

### E24. 踩進「鏡頭區」拉遠時，畫面邊緣露出地圖外的黑邊，約 1~1.5 秒才收回去
- **症狀**：camZone 填 `zoom=1.5`、`offsetY=2`，**從地圖邊緣那一側走進區域**時，畫面某一邊整條露出黑（地圖外），鏡頭像飄出去一樣，過 1~1.5 秒才慢慢收回正常。從地圖中間走進同一個區域則看不出來。
- **原因**：兩個獨立的洞，症狀疊在一起。
  1. **`orthographicSize` 是當幀立刻變大的，相機位置卻要靠 `SmoothDamp` 追，而 `ClampToBounds` 只夾「目標」、從不夾相機的實際位置。** 視窗一放大，相機還停在放大前那個「貼著邊界」的位置就已經超界了——貼邊進區最明顯，因為玩家本來就卡在 clamp 的極限上。更糟的是兩個過渡在互相追逐：`zoneTransitionTime=0.4` 走 `1-exp(-dt/0.2)`，收斂到 `ZoneSettled` 的 2% 容差要 ≈0.78 秒，這期間 zoom 一直變大、合法區間一直內縮，`followSmoothTime=0.12` 的 SmoothDamp 永遠落後半拍 ⇒ 破綻持續 **1~1.5 秒**。
  2. **`offsetX/Y` 加在夾制之外**：`basePos` 夾過邊界，`desired = basePos + _offsetCur` 又把它推出去。`offsetY=2` 等於合法地把鏡頭頂出地圖上緣 2 格，只要玩家靠近該邊就穩定露黑、**而且不會自己恢復**（跟過渡無關）。
  實測數字（24×27 地圖、`followViewHeightTiles=10`、16:9）：正常 halfW≈7、貼右邊界時相機 x≈17；zoom 1.5 後 halfW≈10.5、合法上限降到 13.5 ⇒ 瞬間超界約 3.5 單位，正是畫面右側那條黑帶。
- **解法**：`MapCameraController.LateUpdate` 兩道一起（只在跟隨模式且非 `_focus` 時做——對準點是刻意不夾邊界的，見該處註解）：① `desired` 加完 offset 後再 `ClampToBounds` 一次；② **`SmoothDamp` 之後、疊震動之前，對 `_cam.transform.position`（實際位置）再夾一次**。第二道才是關鍵，它保證「任何一幀」都不越界，過渡中也不例外。
- **代價（要知道）**：貼近地圖邊緣時 `zoom` 與 `offset` 會被夾住打折——想往上多看 2 格，邊緣處只給得出剩下的空間。這是不露黑邊的必然結果（地圖外本來就沒東西可看）。**要真的看到更遠的景，得從資料端解**：地圖那一側多留幾格景，或把 camZone 區域往內挪，讓玩家還沒貼到邊界就開始拉遠。
- **通則**：**「夾制」要夾最終寫進 transform 的值，不能只夾算式中間的目標**——任何在夾制之後才加上去的位移（offset、震動、後續修正）都等於繞過了夾制。另一條：**當「視窗大小」與「視窗位置」由兩套不同速度的過渡各自驅動時，中間態一定會出現不合法的組合**；不要靠「位置追上去就好了」，要在每一幀強制合法。（2026-09-02 記）

### E25. 新增 Atmosphere mode 後，那張圖變成電視雜訊（或畫面偶爾整列水平撕裂）
- **症狀**：在 `MapsTable.csv` 填了新的 `Atmosphere` 值（例如 16），shader 也加了對應分支，進圖卻看到 type 15 的雪花/掃描線；或色調對了、但畫面偶爾有一列水平撕裂。
- **原因**：`Atmosphere.shader` 的 mode 分支是**由大到小的開區間 if-else 鏈**，type 15 的判斷是 `_Mode > 14.5`——**任何比 15 大的編號都會掉進去**。而且這種開區間在檔案裡有**兩處**：frag 主分支段一處，前面「取樣前 UV 位移」段還有一處（雜訊的水平撕裂）。只改主分支、漏掉位移段，就會得到「顏色是新 mode 的、但還在撕裂」這種半套症狀。
- **解法**：新分支一律加在 `_Mode > 14.5` 那行**之前**（用更大的門檻，例如 `_Mode > 15.5`），**兩處都要**。2026-09-02 加室內系 16~19 時，主分支段照此加在前面，位移段那個則改成閉區間 `_Mode > 14.5 && _Mode < 15.5` 並加了註解。
- **順帶**：新 mode 若要吃照明，還得加進 `AtmosphereController.BuildLights()` 的白名單，否則 shader 拿到的 `v` 恆為 0、場上的燈完全沒作用（type 14 當初就漏了這個，症狀是「有照光半徑卻看不出來」）；若是暗場景，`DarknessLevel` 的 switch 也要補一格，血球 HUD 才會跟著收斂。
- **通則**：**開區間的 if-else 鏈對「往上加一個值」是不安全的**——它把「目前最大的編號」偷偷寫成了「以後所有更大的編號」。同一個列舉在檔案裡分散成多段判斷時，加值要先搜出全部的判斷點，不能只改看得見的那一段。（2026-09-02 記）

### E26. 兩個「顏色明明設得不一樣」的後處理 mode，實機看起來幾乎一模一樣
- **症狀**：Atmosphere 16（室內暖光）與 17（莊嚴金輝）的 tint 常數差很多（一個暖、一個冷→金），實機在石材大廳上並排比對卻只差一點點；順帶 16 說好的「柔和 Bloom」也完全看不到。
- **原因**：兩個獨立的原因，都出在「拿沒想清楚的量當權重」。
  1. **色彩內插直接用 `lum` 當權重**。一般場景**大半是中間調**——灰石材 lum≈0.55~0.6，正好落在內插中點。於是 16 的 `lerp(暖, 更暖, 0.55)` 與 17 的 `lerp(冷, 金, 0.55)` 都算到接近中性，兩者差不到 3%。**兩端設得再開，中點都是一樣的**：色調的差異只在曲線兩端，而畫面根本沒有幾個像素走到兩端。
  2. **Bloom 門檻用「亮點溢出」的直覺去定**（0.62）。室內是**亮場景**，整片石材 lum 才 0.55~0.6，沒有任何像素過得了門檻 → bloom 恆為 0。暗場景的 bloom 是「亮點溢出」，亮場景的 bloom 是「光瀰漫」，門檻的量級完全不同。
- **解法**：① 亮度路徑改走 `smoothstep(0.5-split, 0.5+split, lum)`，用 `split` 控制曲線陡度——split 小＝中間調被歸到暗側、只有真正的亮部才轉暖/金（17 用 0.20），split 大＝整張圖同一個調性（16 用 0.35）。② bloom 門檻 0.62 → 0.45、knee 0.30。③ 順手把兩者其他常數也拉開（16 加深暈影 0.50、17 收到 0.15；石材提亮 0.12→0.20）。
- **診斷方法**：懷疑「兩個 mode 太像」時，先估**這張畫面的主要亮度落在哪**，再把那個值代進內插算一次兩邊的實際顏色——通常會發現兩邊算出來根本一樣，那就不是顏色設得不夠飽，是**權重曲線的問題**。
- **第二輪才挖到真正的根因：門檻用錯了色彩空間（E11 的變體）**。上面那次調完，實機**還是差不多**。拿兩張截圖量出來才發現：畫面亮度中位數只有 0.32（截圖值），p99 才 0.49；而專案跑 **Linear 色彩空間**，shader 裡拿到的是 linear 值——截圖上 0.32 的中間灰，`lum` 其實只有 **0.083**。實測該場景 linear 分布：`p25=0.055 / p50=0.083 / p90=0.135 / p99=0.20`，**整張畫面都擠在 0.02~0.20**。於是：
  - `smoothstep(0.5±split)` 的門檻永遠達不到 ⇒ `mixw` 恆為 0 ⇒ **`litTint` 從頭到尾沒有參與、`split` 完全沒作用**，畫面上只有兩個 `baseTint` 的差別（量出來 R−B：16 = +0.093、17 = +0.036）。
  - bloom 門檻 0.62 → 0.45 都遠高於 p99 ⇒ **bloom 兩版都恆為 0**，「柔和 Bloom」始終不存在。
  - 石材提亮的 `smoothstep(0.15, 0.55, mx)` 同理幾乎為 0。
  修正：內插中心改成常數 `pivot = 0.085`（＝中間調中心）、`split` 改 linear 尺度（0.060 涵蓋 p10~p95＝平緩；0.030 只涵蓋 p35~p85＝陡）；bloom 門檻 **0.09**／knee 0.06（貼著中位數，讓「亮於平均的地方」開始溢光）；石材門檻改 `smoothstep(0.06, 0.16, mx)`。
- **第三輪：門檻的量級對了，但 `pivot` 的語意想錯了**。改完 linear 尺度後 bloom 確實生效（量測：p90 0.136→0.185），但**兩個 mode 又撞在一起**（R−B 差距從 +0.057 掉到 −0.007，17 的 R−B 從 +0.036 暴衝到 +0.100、變得跟 16 一樣暖）。兩個原因：
  1. **`pivot` 被當成「中間調中心」設在中位數 0.085**——那代表**一半的畫面在 pivot 之上**，配上陡曲線後那一半直接翻到 `litTint`（金），整片石材變金，當然又跟「暖」分不開。`pivot` 的正確語意是「**顏色從 baseTint 翻成 litTint 的分界**」：要「中間調維持底色、只有亮部才轉色」就得把它放在**中間調之上**（p85~p90 一帶＝0.14）；放中位數只會讓整張圖變成高光色。
  2. **bloom 加回去的是場景原色**，而石材本身偏暖褐 ⇒ bloom 越強畫面越暖，17 的 0.30 把自己的冷調沖掉了。修法：疊加時乘上該 mode 的 `litTint`（光暈的顏色本來就該是該 mode 的高光色），並把 17 收到 0.15。
- **怎麼量（以後定任何亮度門檻都照這個做，別用眼睛估）**：截個圖，把 sRGB 轉回 linear 再取 percentile——
  ```python
  from PIL import Image; import numpy as np
  a = np.asarray(Image.open('shot.png').convert('RGB')).astype(float)/255
  a = a[:int(a.shape[0]*0.75)]                     # 避開 HUD
  lin = np.where(a <= 0.04045, a/12.92, ((a+0.055)/1.055)**2.4)
  lum = (lin*[0.2126, 0.7152, 0.0722]).sum(2)
  print([f'p{p}={np.percentile(lum, p):.3f}' for p in (25, 50, 90, 99)])
  ```
  門檻就定在這組數字之間；**跨過 p99 的門檻等於沒有效果**。
- **通則**：**用「畫面亮度」當後處理的權重時，要先問這張畫面的亮度分布長什麼樣。** 線性權重會把所有中間調壓成同一個結果，而多數場景幾乎全是中間調；要讓差異看得見，得把曲線調陡、把中間調推向某一端。同一家族：AtmoTint 的暗度權重當初從 `smoothstep(0.10,0.60)` 收到 `(0.04,0.42)`，也是為了「別把中間調算進去」（2026-08-28）——**一個要放過中間調、一個要歸類中間調，方向相反，理由同一個：中間調是畫面的大宗。**
- **第三條通則**：**「權重曲線的中心點」要照效果的意圖擺，不是照畫面的統計中心擺。** 分界放在中位數＝把一半畫面判給另一端；
  想要「只有少數地方變色」，分界就要放在那少數地方的門口（p85~p90）。統計數字告訴你刻度在哪，**意圖決定你把刀切在刻度的哪一格**。
  另一條小的：**加法類效果（bloom、光暈）疊回去的是場景原色，會把 mode 自己的調性沖淡**——要嘛染成該 mode 的高光色，要嘛就別給它太大的權重。
- **第二條通則（更貴的那條）**：**shader 裡的每一個亮度門檻都是 Linear 空間的數字，不是你看截圖估的那個亮度。** Linear 專案裡「看起來一半亮」實際只有 0.08 上下，憑直覺填 0.5 的門檻永遠不會觸發，而且**症狀是「效果好像沒做」而不是報錯**，會讓人一直往「顏色不夠飽、強度不夠大」的方向調（這次就白調了一輪）。同一家族：E11（alpha 憑 Gamma 直覺填會重一倍）。順帶印證：AtmoTint 的暗度權重 `smoothstep(0.04, 0.42)` 之所以是這組小數字，正是因為它是實測調出來的 linear 尺度。（2026-09-02 記）

### E27. 全屏 Bloom：一移動就有一片斑紋跟著爬，停下來之後還會再動半秒
- **症狀**：Atmosphere 16（bloom 強）在細節多的場景（石磚縫、環形紋樣）裡，**只要移動就看到一片雜訊般的斑紋跟著跑**；放開按鍵後畫面停下來，斑紋還要再動 0.5 秒左右。氛圍本身沒問題，就是會動的那層很怪。bloom 弱的 mode（17，bloomK 0.15）完全看不出來。
- **原因**：**降採樣的抗鋸齒覆蓋不足**。首版 prefilter 從全解析度直接輸出到 1/4，卻只用 4-tap、offset 半個 texel——等於每個目標像素只平均了中心 2×2，而 1/4 降採樣需要覆蓋 4×4。高頻紋理欠採樣就產生 moiré，再降到 1/8、放大 8 倍加回主畫面，moiré 就變成大塊斑紋；相機一動，取樣格點相對場景移動，斑紋就開始爬。
  **那半秒不是 bloom 有延遲**（它沒有任何時間累積）：是相機 `followSmoothTime = 0.12` 的 SmoothDamp 餘滑——放開按鍵後鏡頭還要滑 0.4~0.5 秒才真的停，畫面還在動、斑紋就還在爬，感覺起來就成了「停下來之後雜訊才跟著動」。
- **解法**：prefilter 改 **9-tap tent、offset 一整個來源 texel**（每個 tap 靠硬體 bilinear 各自平均 2×2，合起來覆蓋約 4×4），模糊 `_Spread` 1.0 → 1.6（更糊＝殘餘斑紋更不可見；在 1/8 解析度上做，幾乎不花錢）。成本從約 0.39 提到約 0.7 次全螢幕取樣，仍然很便宜。
- **第二輪（9-tap 還是不夠）**：改成 9-tap tent 之後斑紋大幅減輕但**沒有消失**——一次從全解析度跳到 1/4，就算塞 9 個 tap，覆蓋也只有 4×4，殘留的 moiré 一移動照樣爬。**正解是逐級 2x 降採樣**：`src →(無材質 Blit) 1/2 →(4-tap box + threshold) 1/4 →(9-tap 模糊) 1/8`，合計覆蓋原始畫面 8×8。
  **而且這樣反而更便宜**：第一級不帶材質，`Graphics.Blit` 縮到一半時硬體 bilinear 本來就會平均 2×2，等於**免費的 box filter**；總取樣量 0.64 次全螢幕，比單級塞 9 個 tap 的 0.7 還低。
  同時把 **threshold 從全解析度那級移到 1/4 那級**：它是非線性運算，直接作用在高頻資料上會把微小亮度差放大成「有／沒有」，自己製造閃爍。
- **通則**：**降採樣的 tap 覆蓋範圍要跟降採樣倍率相稱**——降 N 倍就要平均 N×N 個像素，少了就是欠採樣。這是 **J5**（模糊的 tap 數要跟半徑成比例）的孿生兄弟：J5 少 tap 得到重影，這裡少 tap 得到 moiré，而且 moiré 只有在**畫面移動時**才看得出來，靜態截圖完全正常——**驗收會動的效果一定要動起來看，不能只看截圖**。
- **通則二**：**抗鋸齒要用「多級小步」而不是「一步塞更多 tap」。** 每級 2x 可以白拿硬體 bilinear 的 box filter，
  一次跳 4x 卻要自己用一堆 tap 去補、還補不滿——多級不但效果好，總成本通常更低。
- **通則三**：**非線性運算（threshold、pow、step）要放在資料已經平滑之後**，放在高頻資料上等於自己放大雜訊。
- **診斷小技巧**：「效果的瑕疵在移動停止後還持續一小段」通常不是那個效果有延遲，而是**畫面本身還在動**（相機平滑、慣性）。先問「這半秒裡相機停了沒」，比去找效果裡不存在的時間累積快得多。（2026-09-02 記）

### E28. 「角色影子偏在腳的斜後方」——**其實影子沒偏，是量測的基準選錯了**
- **症狀**：血狂之爭大廳的腳部放大圖看起來，`BlobShadow` 的橢圓中心明顯落在雙腳的斜後方，四種測試模式都一樣。量化之後更嚇人：影子中心與腳中心差 **+57px**（換算 1920 寬）。
- **原因**：**量測時拿「腳的重心」當角色的位置基準**——而角色走路時兩腿前後分開，那個重心會隨姿勢在身體中心兩側擺動數十像素，**每一幀都不一樣**。量到的 57px 幾乎全是腿部擺動，不是定位誤差。
  真正的偏差只有 **12px**（sprite 的不透明區在畫布裡不置中造成的），小到肉眼看不出來。
- **這個誤判的代價：連續改錯三次，每次量出來都「更偏」**——
  ```
  未修            +57px      ← 基準是走路中的腳
  v1 用 bounds 換算 -87px      ← 判定「更糟」，其實 v1 是對的，只移動了 12px
  v2 解析算        -76px      ← 又判定「更糟」，其實 v2 與 v1 數學等價
  v3 改成不修正      0px      ← 繞了一圈回到原點
  ```
  三個數字的差異來自**每次截圖時角色的姿勢不同**，不是程式改動造成的。
- **解法**：**把實際數值印出來**（`rect` / `pivot` / `PPU` / `lossyScale` / `bounds` / 算出的 offset），一次就看清楚：
  ```
  rect=256x256 pivotX=128.0 ppu=99.0 scaleX=0.800
  bounds cx=11.500 minx=10.465 w=2.069 | tf.x=11.500
  中心比例=0.471 → 偏移 (0.471-0.5)×2.069 = -0.060 世界單位 ≈ 螢幕 12px
  ```
  再改用「角色**整體**暗像素中心」當基準重量，得到 **-12.4px**，與理論值 -12.5px 完全吻合。
- **通則（比這個 bug 本身重要得多）**：
  1. **驗證「某個東西的位置對不對」時，基準不能選會隨動畫變動的部位。** 拿走路中的腳去量，量到的是腿部擺動。要用整體、或用靜止姿勢。
  2. **連續兩次「修正」都讓數字變糟時，先懷疑量測方法，不要改第三次程式。** 三次都在同一個假設下打轉，只是把錯誤放大。
  3. **印數值永遠比猜便宜。** 這裡花了三輪往返才做這件事，而它一次就結案了。
- **附帶結論（有用）**：這條管線（`MapSpriteLoader` 依 tileSize 定 PPU ＋ `PlayerSpriteLibrary` 執行期 `Sprite.Create`）的 **renderer bounds 是 FullRect**——`bounds.center.x` 恰等於 `transform.position.x`、寬恰等於 `rect/ppu×lossyScale`。所以影子的**寬度**（`b.size.x × widthFrac`）與**腳底 Y**（`b.min.y + b.size.y × bottomFrac`）這兩個既有算法都是對的，不必動。⚠ 但 [E14](#e14) 那條「mesh 型別沒有保證」仍然成立，所以 X 的偏移還是寫成 rect/pivot/PPU 的解析算，不依賴 mesh 型別。
- **後續（同日）**：把基準改成「只取最底部一帶的水平中心」之後，主角 idle 仍然偏、走路正常——**因為長袍、披風、背包、爪子這些突出物本來就垂到腳邊**，最底部的不透明像素根本不是腳；毛殭那類角色偏得最誇張。至此四種自動算法（整張外框中心／bounds 換算／rect·pivot·PPU 解析算／只取最底部一帶）全部有反例。
- **結論：這件事不該靠程式猜，要走專案的資料驅動鐵則**——每個角色一組偏移值調一次到位。**2026-09-02 的所有影子改動已全部還原**（`BlobShadow.cs` 回到未動過的狀態），資料化的缺口記在 [TODO.md](TODO.md)。
- ⚠ **給後來的人**：不要再往「用程式自動偵測腳在哪」投工。它的症狀是**大部分角色看起來對、少數角色明顯錯**，很難靠抽樣發現，而且每換一種服裝造型就可能多一個反例。（2026-09-02 記）
- **後續（2026-09-03）——已資料化**：量了全部序列圖之後找到「idle 偏、walk 準」的確切機制——AutoSprite 各動作的腳在畫布裡不在同一個位置（主角 idle 最底帶中心固定在中心左 25px、walk 兩腳跨在中心兩側），影子用畫布中心定位就必然如此。
  做法＝「程式先算八成正確的預設值（最底帶中心的全幀中位數）→ 存 `ShadowAnchorTable.csv` → 看拼圖不對的角色手改標 manual」，見 [SHADOW.md](SHADOW.md)〈定位：影子錨點表〉。上面「不要再投工」指的是**想靠程式全中**；算預設值仍然值得，因為它把手工量降到「只修反例」。

### E29. 角色像「貼紙貼在背景上」——背景是全畫面唯一被放大顯示的東西（解析度不一致）
- **症狀**：血狂之爭大廳（Atmosphere 17）角色透視比例都對、色彩處理（黑階抬升）也做了，作者看起來還是「貼在背景上」。放大看：角色邊緣銳利、背景石磚縫軟糊。
- **原因**：整張背景底圖全是 ChatGPT 的輸出尺寸 **1448×1086**，拉伸貼齊整張地圖之後，標準 18×10 房只有 **80 px/格**、血狂之爭 **45~63 px/格**；
  1080p 跟隨模式一格是 108 螢幕 px ⇒ **背景放大 1.35~2.4 倍顯示**（Bilinear 放大＝軟）。角色序列圖約 124 px/格、地上物 250~500 px/格都是**縮小**顯示（銳利）。
  兩種銳利度擺在一起，人眼就是會判定角色不屬於這個空間；色彩再對也沒用。[PERF_QUALITY_AUDIT.md](PERF_QUALITY_AUDIT.md) 當年是以「256px/格地磚」稽核的，改走整張背景圖之後沒人重算過。
  血狂之爭最明顯，正因它的地圖最大、px/格最低（而且作者是在那裡開始做融合 POC 的）。
- **解法**：正解＝背景每格 ≥128px（各地圖建議尺寸見 [PERF_QUALITY_AUDIT.md](PERF_QUALITY_AUDIT.md) §4.1）。過渡期＝`CharacterMipBias`：對角色貼圖設
  `mipMapBias = log2(角色px/格 ÷ 背景px/格)`，讓角色取樣密度先降到跟背景一樣（P → **M** 可即時開關）；背景換完把 `DefaultEnabled` 改 false。
- **通則**：**同一個畫面裡所有素材的「螢幕上每像素幾個貼圖像素」要一致**——有一類被放大、其他被縮小，那一類就會自成一層。
  診斷方法很便宜：每類素材算一次「貼圖像素 ÷ 佔幾格」，跟螢幕 px/格比，看誰 <1。另一條：**管線換了（地磚→整張背景），當年依舊管線做的稽核要重跑**。


### E30. 「聚光燈」黑幕的洞框不準目標——洞寫成螢幕比例，但畫面能看到幾格是隨視窗比例變的
- **症狀**：新手教學 `cameraFocus` 飄鏡頭到傳送門、壓「中央留洞」黑幕，**洞太大**（門在洞裡飄），把洞調小之後換成**門的左右被切掉**、而且門明顯偏在洞的右邊。作者在 1356×968 的視窗實測。
- **原因**：**三件事疊在一起，症狀長得很像但來源完全不同**，只修一個會再撞到下一個。
  1. **洞太大**：`TutorialDimPanel.HoleHalfX/HoleHalfY` 是**螢幕比例**常數、永遠置中，與地圖、與 trigger 位置都無關。2026-09-07 邪佛廣場畫布 90×50→48×36、地上物統一縮 0.72 之後，門從佔螢幕 26%×46% 掉到 19%×33%，洞還是 28%×48% ⇒ 從「比門大 4~8% 的貼身留白」變成「大 45%」。**改地圖尺寸時，世界座標會被轉檔腳本掃到，螢幕比例寫死的 UI 不會。**
  2. **左右被切**：跟隨模式 `orthographicSize` 固定 ⇒ **畫面高永遠 10 格，但畫面寬幾格取決於視窗寬高比**（16:9 是 17.8 格、作者的 1.40 視窗只有 14.0 格）。把半寬寫成「螢幕寬的比例」，在窄視窗框住的世界範圍就少 21%——實測門寬 299px、洞只有 274px，左右各切 12px。**這個 bug 一直都在，只是洞夠大時看不出來。**
  3. **偏移**：`ExecuteCameraFocus` 的聚焦點＝**trigger 格子的中心**，解析度 ±0.5 格；門的美術畫在背景圖裡、位置任意（`27.27`），格子中心只能是 `27.0` 或 `27.5`，怎麼塗都差 0.23~0.27 格（1080p 上約 26px）。洞縮成貼身之後這 26px 就露餡了。
- **解法**：三件分別修。
  1＋2. 洞的大小改用**世界格數** `HoleTilesW`/`HoleTilesH` 定義（現值 3.59×3.46 格，配傳送門的 3.09×2.73 格），`ShowSpotlight()` 內換算成螢幕比例時，高直接除以 `ViewTiles`(10)、**寬要再除以 `Screen.width/Screen.height`** 把視窗比例補回來。這樣任何視窗比例下洞框住的世界範圍都一樣。
  3. 給 `cameraFocus` 加 `focusX`/`focusY` 錨點（世界座標，兩個都填才生效、留空退回格子中心）——與傳送點的 `markerX`/`markerY` 同一個設計。`triggerTypes.json` 是資料驅動的，**加兩個 param 定義編輯器面板就自動長出欄位，不用改編輯器程式**。
- **診斷法（很便宜，別靠目視猜）**：截圖用 PIL 取幾條**穿過地板**（紋理均勻、不受目標物明暗干擾）的水平線印亮度剖面——黑幕是均勻 alpha 疊加，洞內外差 2.5 倍，邊界一眼可見。這次量出洞 = 螢幕 20.6%、精準置中（＝洞是對的），門中心偏右 25px＝0.26 格，才確定要修的是鏡頭不是洞。**直接對整張圖做邊緣偵測會被畫面內容騙**（第一次就抓到門的石框當洞的邊界）。
- **通則**：**「螢幕比例」與「世界大小」在正交投影下只有 Y 軸是穩定對應的**（`orthographicSize` 固定 ⇒ 畫面高恆為 N 格），X 軸還乘了視窗寬高比。凡是要框住／對齊世界物件的 UI，尺寸一律用**世界單位**定義、再換算成螢幕比例，不要反過來。另一條：**改地圖尺寸時要專門盤一次「螢幕比例寫死的表演元素」**，它們不在世界座標裡、腳本掃不到，只能靠肉眼在遊戲裡撞到。

### E32. 程序化畫「一圈線」的兩個陷阱：高斯環一加粗就糊成暈、`Mathf.SmoothStep` 不是 GLSL 的 smoothstep
- **症狀**：① 用程式畫的光環，細的時候是漂亮的一條線，作者說「線粗一點」，把寬度調大之後卻變成一團**暈開的光**，不是粗線。② 自己寫的形狀函式，門檻換成非 0/1 的值之後結果整個不對，但不會報錯、也看不出哪裡錯。
- **原因**：
  ① **高斯環（`exp(-d²)`）沒有平頂**——它的「寬度」同時是「邊緣柔化的距離」。寬度小的時候整條線都在陡峭段所以像線；一加粗，柔化距離跟著等比放大，整條就散開成暈。這是函式形狀的必然，不是參數沒調好。
  ② **`Mathf.SmoothStep(from, to, t)` 的語意與 GLSL 的 `smoothstep(edge0, edge1, x)` 完全不同**。Unity 那支是「把 t 平滑化之後在 from 與 to 之間**插值**」（回傳值落在 from~to），GLSL 那支是「以 edge0/edge1 當**門檻**把 x 映射到 0~1」。寫成 `Mathf.SmoothStep(0f, 1f, Clamp01(x))` 時兩者**剛好等價**（所以很容易一路寫對而不自知），但只要門檻不是 0/1 就靜默算出完全不同的東西。
- **解法**：
  ① **要「粗的線」就用平頂環帶**：`d = |r - c| / (w/2)`，然後 `1 - smoothstep(1-soft, 1, d)`——中間實心，只有邊緣 `soft` 那一段柔化，加粗只會讓實心區變寬。高斯留給「柔暈」那種本來就該沒有邊界的層。
  ② **自己寫一支 GLSL 語意的**，別用 Unity 那支：
    ```csharp
    static float SStep(float e0, float e1, float x)
    {
        float t = Mathf.Clamp01((x - e0) / Mathf.Max(1e-6f, e1 - e0));
        return t * t * (3f - 2f * t);
    }
    ```
- **通則**：**程序化畫圖形時，先想清楚「這個函式的寬度參數控制的是實心區還是柔化距離」。** 要形狀就用有平頂的函式，要氛圍才用高斯。實作在 `BloodlineHalo.Band` / `BloodlineHalo.SStep`，用途見 [BLOODLINE.md](BLOODLINE.md) §5b。（2026-09-10 記）

- **再踩一次（2026-11-06，血球 `BloodOrb.MakeProceduralSprite`）**：寫成 `Mathf.SmoothStep(0.55f, 0.92f, r)`／`1 - Mathf.SmoothStep(0.9f, 1f, r)`，球身 alpha 被算成約 5%，**整顆球幾乎透明、只剩另外算的白色高光一個小點**。作者看到的是「球很小」「球偏在光環左邊」（其實是高光在球心左上方），還因此要求把球放大了兩次。更糟的是我用 Python 驗證時寫的是 GLSL 版 smoothstep，驗證本身就把錯誤藏起來了。**通則：在 C# 裡寫程序圖，一律用自己的 GLSL 語意 `Smooth(e0,e1,x)`；用別的語言模擬 C# 時，要照 C# 實際呼叫的那支函式的語意寫，不要照「心裡以為的語意」。**

### E33. 對話立繪「每換一張就飄一下」——**量的是圖檔外框，不是人物**
- **症狀**：立繪數量變多之後，對話時人物的位置與大小不穩，換一張圖就位移一次；**同一個角色的兩張表情也會跳**。用 `DramaTalkTable.csv` 的 `LeftOffsetX/Y` 之類欄位一句一句補（那 6 欄 2026-10-26 已刪除，現在只維護 PortraitTable），補不完、而且同一張圖出現幾次就要填幾次。
- **原因**：`TalkPanel.SetAvatar` 舊算法量的是**圖檔**——高度固定 `AvatarHeight`、寬度＝高×**圖檔**長寬比、左立繪把**圖檔左緣**貼 `AvatarSideMargin`。但圖檔外框 ≠ 人物：實測 132 張立繪，不透明內容佔畫布 **0.717~1.000**、左右留白 **0~16%**、畫布比例也不統一（1024×1536 之外還有 1122×1402、1149×1369、500×500）。**留白就是誤差**：`Girl_Fear` 右留白 0%、`Girl_Smile` 15.8%，同角色兩張表情在畫面上差約 78px。算下來舊算法的人物內側緣散佈達 **217px**、人物高度散佈 59px。素材尺寸沒有統一規範時，這個誤差只會越積越多。
- **解法**：改成量**不透明內容框**——縮放讓「人物高度」固定、水平讓「人物內側緣」固定、底部讓「人物底緣」固定（`Scripts/Drama/PortraitFit.cs` ＋ `TalkPanel.SetAvatar`）。留白多的圖只是圖檔被放得比較大，**人物一樣大、一樣的位置**。內容框直接用 `MapSpriteLoader.GetAlphaLocalBox`（地上物碰撞用的同一支，有快取），**刻意不另外烘進 catalog.json**：catalog 有四個產生器、只有部分會烘，共用同一支現成掃描才不會出現「同一張圖在不同機器上位置不一樣」。細節見 [DRAMA.md](DRAMA.md)〈立繪自動對齊〉。
- **順帶修掉的設計問題**：微調有兩種，過去混在一起填在**句子**上。一種是補償尺寸誤差（已由自動對齊解掉），另一種是**刻意的構圖選擇**（邪佛要比人大、要更沉）——後者是**那張圖的屬性、不是那句話的屬性**，所以搬進 `PortraitTable.csv`（一張圖一列，設定一次）。原本邪佛那組 `1.1/-130/-130` 在 `DramaTalkTable` 裡重複填了 10 列。
- **通則**：**排版參數要先問「它量的是素材還是內容」**。只要素材的留白／畫布尺寸沒有強制規範，任何「量圖檔外框」的對齊都會隨素材飄，而且症狀會被誤判成「美術畫歪了」。同一個道理在這個專案已經出現過三次：地上物碰撞（**B9**，外接矩形只能縮框不能挖洞）、角色影子（**E28**，量 `SpriteRenderer.bounds` 不是量可見身體），加上這次的立繪。（2026-09-13 記）

### E34. 兩個面板同時開著時，其中一個的 tooltip 被另一個面板整片蓋住
- **症狀**:單開背包時 tooltip 正常;按 K 讓倉庫與背包**並排同時開著**之後,把滑鼠移到背包格子上,tooltip 有一半被倉庫面板壓在下面(2026-09-14 實機)。
- **原因**:tooltip 當時是**掛在自己那個面板底下**的子物件。兩個面板是同一層(`UILayer.Window`)的**兄弟節點**,uGUI 的繪製順序照 hierarchy 走 ⇒ 排在後面的整個面板(含它的背景圖)都畫在前面那個面板的**所有**子物件之上。`SetAsLastSibling()` 在這裡幫不上忙——它只能把 tooltip 排到**自己面板內部**的最後,跨不出去。**任何「浮在面板之上的東西」掛在面板底下都會犯這個錯**(tooltip、拖曳中的圖示、飄字)。
- **解法**:掛到**專門的上層**,不要掛在面板底下。專案的 `UILayer` 早就定義好了:`Popup = 2`（註解原文就是「彈窗：確認框、**提示（tooltip）**。永遠壓在視窗之上」），sortingOrder 200 > Window 的 100。做法是 `UIManager.LayerRoot(UILayer.Popup)` 取那一層的容器當 parent（2026-09-14 為此新增的 API），定位與夾制的基準也跟著換成那個 Canvas 的 rect（全螢幕，比原本以面板 rect 夾制更正確）。
- **⚠ 換層之後多出來的責任**:tooltip 不再是面板的子物件,**面板關閉時它不會自動跟著消失**了。三個用它的面板(背包/倉庫/鍛造)的 `OnClose` 都要呼叫 `Hide()`——本來就有,但改這種掛載位置時一定要回頭確認一遍。

### E35. 火焰噴射器的火被地毯「擋住」——其實火穿過去了，是被地毯**畫在上面蓋掉**
- **症狀**:火焰噴射器朝鋪著地毯的方向噴,火團在地毯邊界被一刀切齊,看起來像撞到隱形牆停住(2026-09-16 新娘房 `RedBridalGown_BridalRoom` 實機)。
- **原因**:兩件事疊起來,**跟碰撞完全無關**。① 火焰噴射器(WeaponTable **ID 7** → RecipeID **20**(Laser 模式)＋ **TrailEffectID 4**)畫面上那些火團是**沿路種的 VfxTable ID 4「火球」,它的 `SortingOrder` 寫死 8**——即排序表的「地面特效」帶,刻意壓在角色腳下。② 那張地毯的擺放勾的是**「可穿越」(`passThrough`) 而不是「可走」(`walkable`)**。`passThrough` **只免掉碰撞,排序照常走 Y 排序帶**(`LayerData.cs` 原話:「不設碰撞(可穿過)但照常 Y-sort 依 Y 前後遮蔽(站立的鬼魂/煙/光用);walkable 則畫在角色腳下」)⇒ `MapDepthSort.Order(-10.69, -1)` = 7000−6000+1069 = **2069 ≫ 8**,整片地毯蓋在火焰之上。碰撞沒參與的佐證:`walkable || passThrough` 兩者都跳過 `BuildObjectCollision`(地毯身上一顆 collider 也沒有),且該圖可走層在地毯那一帶全是 `0`。
- **解法**:**鋪在地上的東西(地毯/木板/蒲團…)一律勾「可走」,不要勾「可穿越」**。「可穿越」是給**站著**的東西用的(榕樹妖場那批 `ghost_*` 鬼魂),它們本來就該跟角色 Y-sort 前後遮蔽。改一筆資料即可,不用動程式。(2026-09-16 診斷完成;作者當下選擇先不改資料,留此則備查。全專案掃過,`passThrough=true` 的 24 筆擺放裡只有 `carpet_phoenix_xi` 這一筆勾錯,其餘都是鬼魂。)
- **⚠ 通則(診斷順序)**:「特效被某個地上物切斷」時**先比排序值,再懷疑碰撞**。而且 **`zOrder` 救不了**——世界帶最低是 1000(`zOrder=-1`),永遠高於腳下特效帶(可走地上物 5、地面特效 8),唯一能把地上物降進腳下帶的開關就是 `walkable`(固定 `WalkableObjectSortingOrder`)。反過來,若某個沿路/腳下特效本來就該蓋過所有地上物,就把它那筆 VfxTable 的 `SortingOrder` **留空**(改用 VfxManager 全域 22000);ID 4 目前只被火焰噴射器一把武器引用,改它零連帶影響。<br>**2026-09-23 追記**:夢境武器「龍息」(WeaponTable 62)也用火團當 `TrailEffectID`,實機火焰被**邪佛手掌蓋住**(手掌是 Y 排序帶 7000+,火是 8)——同一個成因。這次**沒改 ID 4**(那會連火焰噴射器 7 一起變),而是複製一筆 **VfxTable 47「火球(不壓地面)」`SortingOrder` 留空**給龍息用。火焰噴射器 7 仍是舊行為(火在所有角色、地上物之下),要一起改就把它的 `TrailEffectID` 也換成 47。

### E38. 子彈圖不跟著飛行方向轉（往下射，箭頭還是朝右）——`SpriteAngleOffset` 填 `0` ＝「不要轉」
- **症狀**:武器表的 `SpriteAngleOffset` 填 `0`（或留空），子彈飛出去**永遠維持圖的原始朝向**;往上下左右射都一樣,只有圖本身是對稱或圓形的子彈看不出來。以為是「補正值算錯」,把 0 改成 90/180 只會歪掉,轉回 0 又不轉了。
- **原因**:**`0` 在程式裡不是「補正 0 度」,是「這顆子彈不旋轉」的旗標**。兩處都用同一個判斷,都要 `!= 0f` 才會去設 rotation:`BallisticsEngine.cs:127`（發射當下）與 `BulletInstance.cs:141`（飛行途中每次移動,追蹤/反彈轉向後也靠它更新）。所以「圖本身已經朝右、數學上不用補」的素材反而掉進這個洞——補正值正是 0。
- **解法**:**填 `360`**。它 ≡ 0 度（`angle + 360` 與 `angle` 同向）、又滿足 `!= 0f`,而且落在武器工坊給這欄的合法範圍 `-360 ~ 360` 內。**通則:畫成「水平朝右」的子彈素材一律填 360,不要填 0**;要真的「不旋轉」（例如圓形光球、炸彈）才填 0 或留空。<br>⚠ 既有武器裡 `SpriteAngleOffset` 是 0 又有子彈圖的還有 **ID 2 彎刀／4 炸彈／11 蜂巢／13 御靈水晶**,它們現在也都不旋轉——彎刀那種帶方向感又會反彈的圖最容易被看出來,哪天覺得「這把武器的圖怪怪的」就是這條。

## F. 戰鬥 / 傷害 (Combat)

> 系統說明見 [COMBAT.md](COMBAT.md)。



### E39. 第一次生一批怪時畫面**停一下**（夢境教學按下左鍵、四種怪一起上場那一刻）
- **症狀**：夢境教學跳「按左鍵發射」，玩家一按、第一波怪開始產生的那一刻，整個畫面卡頓一瞬間；之後再生同一種怪就不卡。作者 2026-09-23 回報，懷疑是資源問題。
- **原因**：**兩個 `MapSpriteLoader`、快取不共用**。讀取頁的「預載整個 module」（`MapLoader.PreloadModuleRoutine`）把怪物序列圖也解碼了——但解進的是 **MapLoader 自己**的快取，而怪物走的是 `MonsterSpriteLibrary` **另外 new 的**那一個。於是：① 讀取頁白解一份、還多佔一份記憶體；② 每種怪**第一次被生出來**時，牠所有動作的 PNG 在同一幀同步讀檔＋解碼，再加上「逐幀腳底對齊」對每一幀掃一次整張像素。夢境四種 ZhaYu 一起上場 ≈ 兩百多張圖，全擠在按下左鍵的那一幀。
- **解法**（2026-09-23）：新增 `MonsterSpriteLibrary.PreloadModuleRoutine`（分幀，每 8 張 yield 一次），在 `MapManager` 進入新 module 的讀取頁裡跑（進度條 0.4~0.6），連同逐幀腳底 px、腳底基準、影子錨點一起算好；`MapLoader.PreloadModuleRoutine` 改成**跳過**怪物序列圖（不再白解）。
- **通則**：**預載要暖到「真正會被用到的那一份快取」**。同一種素材被好幾個 `new MapSpriteLoader` 各自讀（目前還有 `PlayerSpriteLibrary`、劇情頭像、劇情大圖各一份），在 A 預載對 B 沒有任何幫助，只會多佔記憶體。要查卡頓時，先確認「預載的人」和「使用的人」是不是同一個 loader。

### E40. 子彈往右飛正常、**往左飛上下顛倒**（骷髏頭倒立）
- **症狀**：引魂幡（武器 37）的骷髏鬼頭往右射是正的，往左射變成頭下腳上（2026-09-24 作者截圖）。
- **原因**：`SpriteAngleOffset ≠ 0` 的子彈每幀 `rotation = 飛行角度 + 補正`，往左飛＝轉 180°。上下對稱的圖（箭、冰錐、飛劍）轉 180° 看不出來，**有上下之分的圖**就會倒立。這不是補正角度填錯，換任何角度都一樣。
- **解法**：WeaponTable 新增 `FlipYWhenLeft` 欄（填 1），`BulletInstance.ApplyFacingFlip` 在水平速度往左時開 `SpriteRenderer.flipY`（「轉 180° 再上下翻」＝水平鏡像，正是往左飛該有的樣子）。從 `BallisticsEngine.Spawn` 的 `flipYWhenMovingLeft` 參數傳入；分裂子彈靠 `Instantiate` 複製母彈繼承。見 [RECIPE_AND_WEAPON.md](RECIPE_AND_WEAPON.md)〈SpriteAngleOffset 設定說明〉。
- ⭐ **通則**：從特效庫拿**有臉／有上下之分**的飛行物時，第一次就填 `FlipYWhenLeft=1`。

### E41. 地面特效「播完一次、過一下又播一次」看起來像 bug
- **症狀**：屍毒葫蘆落地，毒雲骷髏冒一次、散掉，過一下又冒一次（2026-09-24）。
- **原因**：`GroundEffectInstance.TickAnimation` 的序列圖是**循環播放**（`% AnimationSprites.Length`），而 `Duration` 比一輪動畫長（17 幀 @10fps＝1.7 秒 < Duration 3 秒）。像毒雲、死字這種「有頭有尾的一次性動畫」一循環就穿幫；火堆、黑洞這種本來就無縫循環的圖才適合長 Duration。
- **解法**：讓 **`Duration` ≤ `AniNumber ÷ AnimFPS`**（略短一點，避免最後一幀剛好繞回第 0 幀）。屍毒雲改 `AnimFPS 8`、`Duration 2.1`（17÷8＝2.125）；想保留總傷害就把 `DamageInterval` 一起縮（0.5→0.35，仍約 6 跳）。死字咒（50÷15＝3.33）本來就是這樣填的。
- ⭐ **通則**：拿一次性動畫當地面特效時，先算「一輪幾秒」再決定 Duration；要更久就得換成可循環的素材，或另做「播完停在最後一幀」的模式（目前沒有）。

### E42. 拋物線落地的地面特效「比落點低一截」，但傷害位置其實是對的
- **症狀**：屍毒葫蘆丟到哪，毒雲卻從落點下方約 2 單位處冒出來（2026-09-24）。
- **原因**：程式端落點完全正確——`ParabolicBehavior` 落地回報的就是滑鼠目標點，落地殺傷（`TryApplyParabolicBlast`）、地面特效（`GroundEffectManager.Spawn`）、擊中特效都用同一個 `landPos`。偏的是**素材**：`fanfx2_poison` 是「從地面冒出來往上升」的動畫，第 1 幀的接地點在 128px 圖的 **y≈110**（圖中心是 64），而 Single 模式把**圖中心**對準落點、再把圖寬縮放成直徑 `2×Radius`（6 單位）⇒ 接地點被畫在落點下方 (110−64)/128×6 ≈ **2.2 單位**。
- **解法**：素材往下補透明邊，讓接地點落在圖中心（128×128 → **128×220**，原圖貼頂，y=110 正好是新圖中心）。Single 模式只看圖**寬**來縮放，所以補高度不影響大小。
- ⭐ **通則**：拿「有接地點」的特效（往上噴的火柱、冒煙、長出來的東西）當地面特效或命中特效時，先量第 1 幀的 bbox，確認接地點在圖中心；不在就補邊，不要去動程式的定位。對照 TODO 的「地獄火柱 pivot 在圖中央」是同一類問題。
- ⚠ 修好之後毒雲本體會在落點**上方**（煙本來就往上飄），而傷害圈仍是以落點為圓心的正圓——落點下方半圈看不到煙但有傷害，這是目前設計的取捨。

### E43. 立繪換成「寬幅全身」之後，對話時人物越過畫面中線、擠到對面角色旁邊
- **症狀**（2026-10-28，夏綠蒂重製）：作者把被切邊的直幅立繪（1024×1536）重畫成完整的寬幅全身（1536×1024，人物寬高比 1.36~1.47）。沿用原本的 `PortraitTable` 1.3 倍時，左側的夏綠蒂權杖一路伸過畫面中線、離右側主角只剩約 30px，頭頂離畫面上緣只剩 29px；角色介紹面板則是左邊超出畫面、右邊壓到姓名版。
- **原因**：兩個面板都是用「人物高度」決定大小，寬度只是跟著比例走。① `TalkPanel` 把人物高度固定 580，**外側緣又不准超出對話框**（[DRAMA.md](DRAMA.md)），所以多出來的寬度全部往畫面中央長：左側的標準位置只有 210~650（寬 440），寬高比 1.36 的人物在 580 高時就有 789 寬。② `CharacterIntroPanel` 首版只考慮直幅立繪，高 1040 時寬達 1416。
- **解法**：① 對話：`PortraitTable` 把夏綠蒂四張縮成 0.9（人物 522 高、權杖停在中線前），拿掉舊圖用的往下沉 −150；`OffsetX` 往外推沒用（會被外緣夾限吃掉）。② 介紹：`CharacterIntroPanel` 加「立繪可用區」——內側緣不得壓到文字欄（`PortraitTextGap`），外側緣可超出畫面最多人物寬的 4 成（`PortraitMaxOffscreen`，作者實機後要求「跟其他角色同比例優先、跑出畫面一點沒關係」；第一版是完全不准出畫面，夏綠蒂被縮到只剩艾爾文的 2/3 高），還放不下才等比縮小（[CUTSCENE_DIRECTOR.md](CUTSCENE_DIRECTOR.md) §10.3）。
- **後續（2026-10-28 晚）**：作者嫌 0.9 太小、沒有壓迫感，可以接受身體被對話框遮住 ⇒ 改成 1.2 倍＋往下沉 90（下擺最寬那段藏進對話框）。但只改表時夾限仍以整個人物寬計算，內側緣會被推到 +197~+274、幾乎貼到右側角色（+310）⇒ `PortraitTable` 新欄 **`OuterToScreen`**：該圖外側緣的界線從對話框外緣放寬到畫面邊緣（`TalkPanel.SetAvatar` 的 `halfLimit`），16:9 下夏綠蒂外緣剛好貼齊畫面左緣、內側緣 −13~+64、頭頂 1053。
- ⭐ **通則**：立繪的排版規則是照「直幅半身」設計的；**換了寬高比完全不同的素材，大小與位置一定要重新算**，不能沿用舊圖的微調值（舊的 1.3／−150 是為了補「被切掉的裙擺」，新圖沒切，同一組值反而錯）。檢查方法：照 `SetAvatar` 的公式在 1920×1080 合成一張（對話框＋兩側立繪），量人物內側緣有沒有越過中線。

### E44. 自己寫的 UI 圖形（自訂 `Graphic`）元件在、沒錯誤、尺寸對，畫面上卻什麼都沒有
- **症狀**（2026-10-28，頭上對話框改成程式畫外框）：泡泡的字照常出現，白底黑框完全看不到。Hierarchy 裡 `Shape` 物件與 `SpeechBubbleGraphic` 元件都在、有啟用，Fill／Line 顏色正確、RectTransform 347×183 合理，Console 0 錯誤。
- **原因**：**`Shape` 物件上沒有 `CanvasRenderer`**。基底的 `Graphic`／`MaskableGraphic` **不會**自動補 CanvasRenderer——`[RequireComponent(typeof(CanvasRenderer))]` 是 `Image`、`Text`、`RawImage` 這些內建子類別各自宣告的（所以同一個泡泡裡的文字有、外框沒有）。少了它，`Graphic.Rebuild` 一看到 `canvasRenderer == null` 就直接 return：**不畫、不報錯**。
- **解法**：`SpeechBubbleGraphic` 類別加 `[RequireComponent(typeof(CanvasRenderer))]`（`AddComponent` 時自動補上）。
- **怎麼查到的**：加暫時診斷 log 讀 `canvasRenderer.cull`，當場丟出 `MissingComponentException: There is no 'CanvasRenderer' attached to the "Shape" game object`——正式程式碼不會碰到這個例外，所以一直看起來「零錯誤」。
- ⚠ **誤診紀錄**：第一輪以為是三角形繞行方向（逆時針被背面剔除）而全部改成順時針——**錯的**：UI 走 `UI/Default`（`Cull Off`），ScreenSpaceOverlay 下方向不影響顯示；況且框線那圈不經過三角化，真的是剔除也至少會剩黑線。「連一個像素都沒有」代表整個 Graphic 沒進渲染，不是幾何問題。順時針保留（跟 Unity 慣例一致，無害）。
- ⭐ **通則**：自訂 `Graphic`（`OnPopulateMesh`）**一律加 `[RequireComponent(typeof(CanvasRenderer))]`**。症狀「元件在、無錯誤、什麼都沒畫」時，先看 Inspector 上**有沒有 CanvasRenderer**，再懷疑幾何／顏色／材質；同一個父物件下內建元件正常、自訂元件不見，就是這個。

### E45. 波次戰鬥換波時明顯卡一下（第二波才登場的怪種）——貼圖預載了，Sprite 沒有
- **症狀**:血狂之爭多波清場，第一波打完、第二波冒出來的那一刻畫面明顯頓一下；進圖那一刻沒感覺。
- **原因**:讀取頁的怪物預載（`MonsterSpriteLibrary.PreloadModuleRoutine`）只**解碼貼圖**、算腳底與影子錨點。真正卡的三件事都在「這種怪**第一次**被生出來」那一幀：① `MonsterAnimator.Setup` 把 10 種動作的每一幀 `Sprite.Create`——預設是貼合外形的網格（Tight），每張都要讀整張圖的透明度算輪廓，一種怪上百張；② 碰撞框的像素框（`MapSpriteLoader.GetAlphaLocalBox`）走 `GetTexture(item)`，跟幀快取不同 key ⇒ **從硬碟重讀、重解碼同一張 PNG** 再逐像素掃；③ 血衛士的 `BloodMistVisual` 第一隻生出來才 `Resources.Load` shader＋兩張煙霧密度圖。第一波進圖就在、混在讀取頁裡看不出來；**第二波才登場的怪種**（血衛士、血術士…）就集中在換波那一幀。
- **解法**(2026-11-07):讀取頁加一段 `MonsterSpriteLibrary.PrewarmModuleRoutine`：每列「圖屬於本 module」的 MonsterData 走 `MonsterController.PrewarmVisuals`——跟生怪**共用同一份**算倍率＋取幀的程式（`MonsterAnimator.LoadFrames`、`MonsterController.ComputeTileSize`），快取 key 保證一致；順便算碰撞框、`BloodMistVisual.Prewarm()`。`GetAlphaLocalBox` 對動畫物件改用幀快取的第一幀（同一張圖，不再重讀）。**通則**：「第一次用到才建／才載」的東西，第一波看不出來，要到「後來才登場」的那一刻才炸——預載要對著**全部會出現的怪種**做，不能只看進圖時場上有誰。


### E46. 劇情演出的演員都沒有影子（怪物、地圖 NPC 都有）
- **症狀**：演出裡的夏綠蒂、管家腳下沒影子；同一個角色當怪物或地圖上擺的 NPC 時卻有。看起來像「某些 NPC 沒影子」，很難歸納。
- **原因**：場上角色有三條生成路徑——怪物（`MonsterSpawner`）、地圖 NPC（`NpcSpawner`，兩者都經 `MonsterController.Start` 掛 `BlobShadow`）、**劇情演員（`CutsceneActor.Npc`）**。演員那條自己掛 `MonsterAnimator`／`YSortByFeet`，**漏了 `BlobShadow`**。截圖裡「沒影子的 NPC」其實全是演員。
- **解法**（2026-11-07）：`CutsceneActor.Npc` 補掛 `BlobShadow`；`SetActive`（spawn／despawn／開演時先藏）同步 `SetVisible`，否則影子定格原地（E19）。**飛行生物（怪物表 BrainType=Flying／Bat，例：血蝠）刻意不掛**：演員沒有離地高度，影子只會貼身下、像貼地滑行。⚠ 第一版用演員的 `flying` 勾選判斷，結果迎賓大廳 `exit_vampire`／`exit_werewolf` 的夏綠蒂、艾爾文沒影子——那顆是「直線移動不被牆擋」，劇本拿來讓地面角色直線離場；改成用 spriteFolder 查怪物表。
- **通則**：角色外觀相關的元件（影子、排序、體光）**不只一條生成路徑**——加或改其中一個時，三條都要看：`MonsterController.Start`、`NpcSpawner`、`CutsceneActor.Npc`。
- **同場另一個坑**：管家 2026-11-06 換新圖（512→256 畫布）後影子錨點表沒重算，影子中心比腳底高約 41px、整個藏在身體後面——換序列圖後要跑 `Project Tools → 角色 → 計算影子錨點`（[SHADOW.md](SHADOW.md)）。⚠ **但工具只在「幀數變了」才重算 auto 列、不看畫布尺寸**：管家 walk 剛好還是 12 張 ⇒ 沒重算，一走路影子又縮回身體後面。當時處置＝刪掉那列讓工具當新的算（沒算前會退回 idle 錨點）。換圖但張數沒變時，要手動刪列或跑「重算所有 auto 影子錨點」。
### E47. 喝血統藥劑變身時，換外型那一刻整個畫面停住
- **症狀**：每次喝血統藥，雷打下來、煙最濃要換成新外型的那一瞬間，畫面明顯停頓（作者 2026-11-09 回報，每次都會）。
- **原因**：換外型（`BloodlineTransformFx` 的 onSwap → `BloodlineSystem.ApplyTo` → `PlayerController.SetBloodline` → `PlayerAnimator.Setup`）是**第一次用到才載**：一個血統 4 個動作（idle／walk／attack／dead）約 80 幀、每幀 **512×512 PNG**，全部在同一幀裡 `File.ReadAllBytes` ＋ `LoadImage`（含產生 mipmap）＋ 好幾輪 `GetPixels32` 全幀掃描（體積尺度 `GetActionSize`、可見框、攻擊起訖幀 `ComputeActionRange` 又把 idle 全部掃一次）。同類問題見 E45（波次怪第一次登場才載）。
- **解法**（2026-11-09）：`PlayerSpriteLibrary.PrewarmRoutine(血統)`——分幀把讀檔解碼（每幀最多 6ms，用真實時間量）與各項統計先做掉，結果進既有快取；`BloodlineSystem.Transform` 開演時 `StartCoroutine(PrewarmTransform)`，趁倒地那 2.5 秒跑完，順便把揭示面板要用的新舊兩張 normal 立繪也載好。演出期間 `timeScale=0`，協程用 `yield return null` 不受影響。沒趕上的部分到 Setup 時照舊同步補做（最壞＝原本的行為）。
- **第二輪**（同日，作者：好一點但還是明顯卡）：還有兩個大頭沒處理——
  ① **`Sprite.Create` 預設產 Tight 網格**（描出不透明輪廓再三角化），512px 圖一張要好幾毫秒，80 張就是幾百毫秒；而且 `BodyScale≠1`（鍾馗 1.7、酆都 1.3…）時 `ApplyFootPivot` 會**整套再建一次**。
  ② **`GetPixels32()` 每次配置 1MB 新陣列**，預熱＋Setup 要掃好幾百次 ⇒ 幾百 MB 垃圾，GC 剛好在換外型附近停頓。
  解法：`PlayerSpriteLibrary.GetFrames` 改成逐幀向 loader 要「已套好腳底 pivot」的 sprite（`MapSpriteLoader.GetFrameSprite(path, tile, pivotY)`，各幀各自快取；輸出跟舊寫法一模一樣，只是不再白建一套置中的）；`PrewarmRoutine` 多一段**分幀建 Sprite**，tileSize 用跟 Setup 共用的 `PlayerAnimator.ResolveTiles`、pivot 用同一支 `FootPivotFor`，目標高度由 `BloodlineSystem` 傳 `CharacterWorldHeight × 新體型`（＝Setup 收到的 ScaledCharacterHeight）⇒ 快取鍵相同、換外型時全部命中；像素掃描改 `PixelsNoAlloc`（`GetPixelData` memcpy 進重複使用的暫存陣列，零垃圾）。
  ⚠ 刻意**沒改成 FullRect 網格**（建得快很多）：玩家有幾處讀 `SpriteRenderer.bounds`／`sprite.bounds`（擊退距離 `HitReactionHandler`、集氣與喝藥特效大小），FullRect 會把透明留白算進去、行為跟著變。
- **通則**：任何「演出中途才換外型／換素材」的地方，都要在演出開頭就分幀預熱，不要等要用的那一幀才載。**預熱要預到最後一步（建 Sprite）**，只預熱讀檔解碼不夠。

### E48. 物品 icon 往右下偏、溢出格子（透明留白多的圖偏最多：能力珠、藥瓶）
- **症狀**：（2026-11-15 兌換所，作者截圖）列表／縮圖／大圖的 icon 整個往右下歪，能力珠與藥瓶甚至溢出格框、壓到下面的名字；武器類（圖幾乎塞滿畫布）看起來只是略偏。
- **原因**：`ItemIcons.Apply` 內建的 `IconFit.Fit` 會把 Image 的 rect 放大成「整張圖」的大小，再用 `anchoredPosition` 把不透明內容拉回方框中心——**這套算式假設 pivot 在中心**。呼叫端用「左上角 pivot」擺 icon 的話，放大出來的部分全部往右下長；留白越多、放大倍率越大，偏得越多。
- **解法**：交給 `ItemIcons.Apply` 的 Image 一律 **pivot (0.5,0.5)**、anchorMin＝anchorMax（`ExchangePanel.PlaceCenter`：同樣給左上角＋寬高，內部換成中心定位）。
- **通則**：**要畫物品 icon 的 Image，pivot 必須在中心**；想用左上角座標排版就包一層容器或用 `PlaceCenter`。

### E49. 結算畫面的物品說明（tooltip）回到邪佛廣場還掛在畫面上、關不掉
- **症狀**：結算畫面滑鼠停在獎勵圖示上跳出說明，按「返回廣場」回到邪佛廣場後，說明框還停在畫面中央，怎麼移滑鼠都不會消失（2026-11-16 作者實測）。
- **原因**：共用 `ItemTooltip` 掛在 **System 層**（結算畫面在 Overlay 層，掛 Popup 會被壓住），所以它**不屬於面板、不會跟著面板消失**。面板關閉時 `OnClose` 有收它，但 `UIPanel.DoClose` 之後還有 0.12 秒淡出，**這段時間面板仍是 active、`Update` 照跑**——hover 判斷看到游標在圖示上，又把 tooltip 打開；淡出結束面板被停用，`Update` 不再跑，從此沒人收它。
- **解法**：`ResultPanel.Update` 開頭加 `if (!IsOpen)` 就收掉並 return；另加 `OnDisable` 保險再收一次。**通則：自己在 `Update` 裡做 hover 判斷、而 tooltip 掛在面板外層（Popup／System）的面板，`Update` 一定要先檢查 `IsOpen`，並在 `OnDisable` 收 tooltip**——關閉後的淡出期間 Update 仍會執行。
### E50. 程式切圖時丟 `Could not create sprite (...) from a 256x256 texture`（拿別張圖的 .meta 當範本，貼圖被縮小）
- **症狀**：狀態列整個沒出現，Console 紅字 `Could not create sprite (128, 384, 128, 128) from a 256x256 texture`（2026-11-18 狀態效果圖示，作者實測）。
- **原因**：AI 新增 png 時複製了珠身的 `.meta` 當範本，裡面**預設平台的 `maxTextureSize` 是 256**——512 的合成貼圖被 Unity 匯入成 256，程式照原始 512 的像素座標 `Sprite.Create` 就超出範圍丟例外，後面的 UI 建置一起中斷。
- **解法**：`.meta` 的 `DefaultTexturePlatform` 上限改 512；`StatusIcons` 讀索引檔的 `size` 行，照**實際匯入尺寸**換算切圖範圍與 PPU（再被縮也只會變糊、不會崩）。
- **連帶災情**：怪物上狀態時會順便建頭上圖示，例外一路往上丟、發生在 `StatusController` 被打開（`enabled = true`）之前 ⇒ 狀態記上了卻永遠不計時 ⇒ **所有怪物的燃燒／中毒都不扣血**（作者在艾爾文身上測到；玩家沒有頭上圖示所以正常）。改成先打開元件再處理畫面，畫面那段 `try/catch` 只印錯誤。
- **通則**：**拿現成 `.meta` 當範本時，檢查每個平台的 `maxTextureSize` ≥ 圖的尺寸**；執行期用像素座標切圖的程式，一律以 `texture.width/height` 換算，不要相信合成時的尺寸。**呈現（圖示、染色、特效）出錯絕不能拖垮邏輯**：先讓邏輯生效，畫面放在最後、包住例外。

### E51. 讀取頁越來越慢（每加一個血統就更慢）——預載把「別人的圖」也解了一份
- **症狀**：剛開遊戲後第一次進任何地方（競技場、劇本、從頭開始）讀取都很久，而且是「最近才開始」（2026-12-08 作者回報）。競技場自己只有 2 張背景，一樣慢。
- **原因**：`MapLoader.PreloadModuleRoutine` 預載「該 module＋Main」的**所有** catalog 項目，只排除了怪物序列圖。但 Main 裡還有兩大類 `MapLoader` 根本不用：主角序列圖（`Characters/SequenceImage/`，走 `PlayerSpriteLibrary`）與立繪（`Talk`，走 `DramaTalkDatabase`），各有各的 `MapSpriteLoader`、快取不共用——解出來的貼圖沒有任何人拿，還常駐記憶體。實算 catalog：Main 非怪物 953 Mpx 裡有 895 Mpx（94%）是這兩類；11/06 是 153 張立繪＋2282 幀，12/08 變成 297 張＋4363 幀，剛好翻倍。**跟 2026-09-23 怪物序列圖是同一個坑，當時只補了怪物那一類。**
  另外兩個小的：① 載入頁先固定乾等 `Loading Screen Hold Seconds`（2 秒）才開始載；② 分幀是「每 3 筆讓一幀」，打包版開 VSync 時每讓一次白等 16.7ms，連全部命中快取都要空轉約 3 秒。
- **解法**：① `MapLoader.IsUsedByMapLoader` 排除主角序列圖／`Talk`／`Drama`（排除法，新分類預設照舊預載）；② 固定停留整個拿掉（2026-12-08 作者定：載得快就讓它一閃而過；`loadingScreenHoldSeconds` 與 `DevLoadingHoldSecondsOverride` 都已刪除）；③ 分幀改時間預算（`PreloadFrameBudgetMs` 10ms）。預載量：Main 953 → 58 Mpx、紅嫁衣 1021 → 103、血狂之爭 1110 → 193、競技場 956 → 61。已核對所有 `.dipanmap` 引用到且在 catalog 裡的 205 筆素材都還在預載範圍內。
- **如果之後想加回「載入圖至少顯示幾秒」**：要等在 `PlaceAndSetup` **之前**。載入頁不暫停遊戲，放完玩家、生完怪才等的話，怪會在載入頁後面先打人。
- **2026-12-09 補（背景）**：進關卡還會順便解 Main 的背景（邪佛廣場一張就 25M 像素），那幾張只有 Main 的地圖才用 ⇒ 背景改成只預載「這個 module 的地圖實際引用到的」（`MapLoader.CollectBackgroundIds` 讀地圖檔拿清單；**不能用「背景屬於哪個 module」判斷，夢境教學的地圖借的是 Main 的背景**）。背景貼圖另外改成不留 CPU 副本（`MapSpriteLoader.GetBackgroundTexture`，快取鍵加 `bg|` 前綴跟可讀的分開）。
- **通則**：**每個有自己 `MapSpriteLoader` 的系統，都要從 `MapLoader` 的預載裡排除**——之後再有新系統自己開 loader（或在 catalog 加新分類）時，回頭檢查 `IsUsedByMapLoader`。「分幀」用時間預算、不要用固定筆數。Console 現在會印預載與整段載入的秒數，覺得變慢時先看那兩行。

### E52. 把瀏覽器 WebGL 原型的 shader 搬進 Unity：顏色變淡、分支裡的取樣（2026-12-11，血統變身血球）
- **症狀**（預防性記錄，搬的時候先想到才沒踩）：作者在瀏覽器原型看過、定案的顏色，照抄常數進 Unity shader 後會整體變亮變淡、加色紅光在暗處變強；
  另外原型為了省效能把整段上色包在 `if (d < 半徑 * 1.2)` 裡，Unity 版照搬的話，裡面的 `tex2D`／`fwidth` 在 Metal 等平台可能編不過或取樣錯亂。
- **原因**：① WebGL canvas 是 gamma 空間，常數就是螢幕上看到的顏色；本專案是 **Linear 色彩空間**（E11），同一個常數在 Linear 裡算完再轉回螢幕會變亮。
  `MaterialPropertyBlock.SetColor` 又會自動把顏色從 gamma 轉成 Linear，跟「原樣 gamma 常數」混在一起更亂。
  ② `tex2D`（自動選 mip）與 `fwidth`／`ddx` 需要鄰近像素一起算，放進每個像素走向不同的分支裡就沒有保證。
- **解法**：① shader 整段照原型在 gamma 空間算，**輸出前才轉 Linear**；顏色參數用 `SetVector` 傳原樣 gamma 值（不要 `SetColor`）；
  取樣到的 sRGB 貼圖先 `LinearToGammaSpace` 再混。**加色項（光暈、閃光）要「先乘強度再轉」**——`lin(顏色 × 強度)`，在暗背景上的亮度才跟原型一樣；
  `lin(顏色) × 強度` 會亮很多。② 拿掉分支，整塊照算、最後用遮罩乘掉（畫布只有特效附近一小塊時代價可接受）。
  驗證：shader 語法用 `glslangValidator -V -D -S frag -e frag`（HLSL 前端，`UnityCG.cginc` 用幾個替身函式），外觀用 numpy 照抄 frag 渲染。
- **通則**：**先做瀏覽器原型給作者定案，再搬進 Unity** 很有效（作者能即時調滑桿），但搬的時候要守住「原型＝gamma」這件事，
  不然作者定案的顏色進遊戲就不是那個顏色。見 [DIPAN_VFX.md](DIPAN_VFX.md) §4f。

### E53. 火焰序列圖烤成單通道再上色：整條火變成一片平的橙色（2026-12-28，尼德霍格焚天龍影）
- **症狀**：為了省記憶體，把彩色的火烤成一個通道、在 shader 裡依強度上色。形狀都對，但深紅→黃白的層次沒了，龍的眼睛也不亮。
- **原因**：存的是「紅」。火的紅通道很早就飽和，暗橙與亮黃的紅幾乎一樣，差別全在綠。
- **解法**：存**綠**（開 2.5 次方根保住暗部），紅與藍用綠反推；容量一樣。係數由原圖統計「同樣的綠對應多少紅、藍」擬合。
- **順帶**：半透明的紅疊在灰藍地板上會變粉紅 ⇒ 用 premultiplied（`One OneMinusSrcAlpha`），讓火的底下壓暗，不要純加色。

### E54. 預覽是漂亮的橘光，照搬進遊戲會變成黃點、腳下偏綠（2026-12-30，蟲皇蟲龍捲）
- **症狀**：同樣的數字，影片裡是橘光；用 8 位元畫面照遊戲畫，發光處變成硬硬的黃點、光帶疊多了發黃、地板受光偏綠。
- **原因**：預覽最後有一道高光壓縮，遊戲沒有，超過 1 的部分直接截掉。橘色的紅先被截在 1、綠還在往上加 ⇒ 變黃；乘法混合（`DstColor`）的**來源**也會被截，紅截掉、綠沒截 ⇒ 偏綠。
- **解法**：在 shader 裡自己壓：發光照最大通道等比例縮（保住色相）；光帶不要純加亮，帶一點 alpha，疊再多也收斂在橘色；地板受光先算 0～1 的強度再乘顏色，不讓任何通道超過 1。
- **通則**：在 Unity 外驗證 shader 時，輸出緩衝用 **8 位元 sRGB**，不要用浮點——浮點不會截，這類問題看不到。

### E36. 大白天每隻怪身上都掛著一圈光，而且一直閃
- **症狀**（2026-09-17，競技場的戰狼）：把怪放進 `Atmosphere=1`、沒壓暗的**亮**地圖，每隻怪身上都有一圈青白光暈；
  而且圖會**一閃一閃**，像貼圖在抖。
- **原因**：**兩個獨立的成因剛好同時出現**。
  ① 怪物常駐體光是**兩層**（見 [ATMOSPHERE.md](ATMOSPHERE.md)〈怪物常駐體光〉）：`LightSource` 走照明系統、
  在亮場景自然無效；但 `CharacterGlow` 是**加色**光暈（`Blend One One`），**不受「這張圖吃不吃照明」限制**，
  所以亮場景照樣亮。`MonsterSpawner` 那段註解寫著「亮場景 shader 根本不讀光源，這盞燈不會有任何副作用」——
  **那句話只對第一層成立**，第二層被漏掉了。
  ② 閃爍是另一回事：`CharacterGlow.LateUpdate` **每幀**用 `_charSr.bounds` 算直徑與中心，而逐格動畫的素材多半是
  **trim 過**的（每幀去完透明邊之後高度都不同）⇒ 光暈直徑與中心每幀跳動。**暗場景其實一直在閃**，
  只是被黑暗蓋掉，直到放進亮場景才看得出來。
- **解法**：① `CharacterGlow` 加 `OnlyInLitAtmosphere`（預設 false＝零行為變化），怪物體光掛的時候設 true，
  查新開的 **`AtmosphereController.LightsEnabled`**（那條判定原本抄在兩處，一併收斂成單一真相）。
  ② 直徑改取「遇過的最大可見高度」（單調不減、動畫跑完一輪就定下來），中心偏移量一次快取，
  X 用 `transform.position.x`（`bounds.center.x` 會被 `flipX` 帶著跳）；體型變了呼叫 `RefreshSize()` 重量。
- **兩條通則**：
  1. **「這個效果在亮場景會不會有副作用」要分層問**——走照明系統的（乘法）自然會被擋掉，**加色的不會**。
     之後做任何「只該在暗場景出現的視覺」，一律查 `AtmosphereController.LightsEnabled`，別自己再抄一份氛圍編號清單。
  2. **不要每幀拿 `SpriteRenderer.bounds` 當尺寸來源**——只要素材是逐格動畫又 trim 過，你算出來的東西就會每幀抖。
     要嘛量一次快取，要嘛取遇過的最大值。同一家族的坑：**E33**（對話立繪量的是圖檔外框不是人物）。

### E37. 程式生成的怪**沒有繼承 prefab 的 Rigidbody2D 設定**——沒開內插，於是「看單幀位移」的判定全部誤判
- **症狀**（2026-09-17，撲擊型的戰狼）：衝刺明明設定成「一路衝到玩家身上」，實機卻**每次只前進約 1.2 單位就停下來咬空氣**，
  玩家站著不動也一樣，要撲三四次才累積到貼身。改了三輪行為邏輯（追蹤目標、動態時限、邊緣距離判定）都沒用。
- **原因**：**兩件事疊在一起，單獨看都不像問題。**
  ① `Monster.prefab` / `Player.prefab` 的 `m_Interpolate` 都是 1，`MonsterController` 的註解也寫著
  「玩家/怪物 Rigidbody2D 已開 Interpolate（見 **E5**）」——但那**只對「CSV 有填 `PrefabPath` 的舊怪」成立**。
  route B（程式量產）的怪是 `new GameObject` ＋ `AddComponent`，`Rigidbody2D.interpolation` 拿到的是
  Unity 預設值 **None**。程式裡從頭到尾沒有任何一行設過它。
  ② 物理是 **60Hz**。沒有內插時，`transform.position` **只在有物理步進的那一幀更新**——
  畫面只要跑得比 60fps 快（120Hz 螢幕、或關掉 VSync），就會有整幀位移是 **0**。
  於是任何「這一幀動了多少」的判定都會週期性拿到 0：
  - `PounceBrain` 的撞牆判定 ⇒ 起跑緩衝一過，第一個「沒動」的幀就把衝刺判成撞牆而中斷。
  - `MonsterActuator.UpdateStuck`（`moved < MoveSpeed × Time.deltaTime × 0.4`）⇒ 怪會莫名其妙側滑解卡、
    累積夠了甚至進「放棄期」站住 0.6 秒。**這一條影響的是全部的怪，不只撲擊型。**
- **解法**：① `MonsterActuator.Awake` 補 `_rb.interpolation = RigidbodyInterpolation2D.Interpolate;`
  （與 prefab、與 E5 的要求一致，順便畫面更順）。② 會因此出錯的判定改成**看一段時間的累積位移**
  （`PounceBrain` 改成每 0.2 秒結算一次），這樣即使哪天有人把內插關掉也不會壞。
- **三條通則**：
  1. **prefab 上的元件設定，程式生成的物件一個字都不會繼承。** 專案同時有「prefab 路線」與「程式量產路線」時，
     凡是 prefab Inspector 上調過的東西（Rigidbody 內插、Layer、物理材質…）都要在程式那條路線補一次，
     否則兩條路線的行為會不一致，而且**只有走程式那條的才壞**。
  2. **不要用「單幀位移」判斷「有沒有在動」。** 渲染幀率與物理步進本來就不同步，單幀位移隨時可能是 0。
     要嘛看累積位移，要嘛看 `Rigidbody2D.velocity`。
  3. **靜態模擬測不出這一類 bug**——模擬裡每一幀都有位移，不存在物理與渲染不同步。模擬能驗「邏輯對不對」，
     驗不了「引擎的時序」。症狀是「模擬說沒問題、實機就是不對」時，先懷疑時序而不是繼續改邏輯。

### E31. 面板上的名字四個字就掉到第二行（三個字都好好的）——字級寫死＋uGUI 預設會自動換行
- **症狀**：血統揭示面板的石碑上，「山嶽巨人」變成兩行；殭屍、毛殭、旱魃、覓血者、該隱、狼人、芬里爾（都是 2~3 字）從來沒出過事。作者 2026-09-09 回報。
- **原因**：算得出來的必然結果，不是偶發。`BloodlineIntroPanel` 的字區寬 ＝ `PlateW`(360) × `NameArea.width`(0.60) ＝ **216px**，字級 `NameFontSize` 寫死 56；毛筆字 Bakudai 是全形等寬 ⇒ 中文一字約一個字級 ⇒ 216 ÷ 56 ＝ **3.86 個字**。而 `UIBuilder.Text` 建出來的 uGUI `Text` 是 `horizontalOverflow = HorizontalWrapMode.Wrap`（那是 UIBuilder 的預設，不是這支面板設的），所以第 4 個字不是擠出去、是**折到第二行**。三個字的資料剛好全部塞得下，把這個上限藏了好幾個月。
- **解法**：設完 `text` 之後依字數夾一次字級——`fontSize = min(NameFontSize, floor(字區寬 ÷ 字數))`（`BloodlineIntroPanel.FitFontSize`）。四個字算出來 54、五個字 43，三個字仍是 56（**位元級零影響**，版面其餘部分都照 `NameFontSize` 算，所以只會讓長名字變小、不會把短名字放大）。**刻意不把 `NameArea` 拉寬**：那一欄當初就是為了避開石碑左右的尖刺裝飾才收到 0.60。
- **通則**：**「寫死的字級 ＋ 會自動換行的容器 ＋ 長度來自資料的字串」＝一顆等資料變長才引爆的地雷。** 三者只要有一個不成立就不會出事，所以它能安靜很久。凡是「文字內容來自 CSV／玩家命名」的固定版面，加資料時順手算一下「這個框放得下幾個字」；框放不下就縮字，不要動為了避開美術裝飾而收窄的邊界。

### F1. 怪物碰到玩家不扣血(用 OnCollision / IsTouching 偵測接觸完全沒反應)
- **症狀**:做「怪物接觸玩家就扣血」,用 `OnCollisionEnter2D` / `OnTriggerEnter2D` / `Collider2D.IsTouching` 偵測,但怪物明明貼在玩家身上卻**從不觸發**。
- **原因**:專案的 **Layer Collision Matrix 把 `Enemy×Player` 關閉**(設計上怪物穿過玩家、不互推,見 [ARCHITECTURE.md](ARCHITECTURE.md))。而 `OnCollision*`、`OnTrigger*`、`IsTouching` **全部依賴物理系統的碰撞配對**——該層對被關掉,就不會產生任何接觸事件/配對,自然偵測不到。**任何「靠物理事件偵測 Enemy↔Player 接觸」的機制都會中這個雷**。
- **解法**:用 **`Physics2D.Distance(colliderA, colliderB)`**(回傳 `ColliderDistance2D`,讀 `isOverlapped` / `distance`)做**幾何重疊判定**——它直接算兩個 collider 的幾何距離,**不經過碰撞矩陣**,所以層對關閉也照算。`EnemyContactDamage` 就是每幀對玩家 collider 做這個判定;反覆接觸由玩家自己的無敵時間(`HitReactionHandler`)節流。同理:任何需要「忽略碰撞矩陣的純幾何查詢」都可用 `Physics2D.Distance` / `OverlapCircle` 這類 query API(它們吃的是 LayerMask 參數,不看矩陣)。

### F2. `[RequireComponent(typeof(Collider2D))]` 用抽象基底類別會出問題
- **症狀**:在元件上標 `[RequireComponent(typeof(Collider2D))]`,執行期 `AddComponent` 該元件時、若物件還沒有任何 collider,Unity 嘗試自動補一個 `Collider2D` 卻失敗(`Collider2D` 是抽象類別,不能實例化)。
- **原因**:`RequireComponent` 會在缺件時嘗試 `AddComponent(該型別)`,但 **`Collider2D` 是抽象基底**(具體的是 `BoxCollider2D` / `CircleCollider2D`…),無法被實例化。
- **解法**:別對抽象基底用 `RequireComponent`。本專案 `EnemyContactDamage` 改成**不標 RequireComponent**,程式內 `GetComponent<Collider2D>()` 取用 + null 檢查即可(怪物的 collider 由 `MonsterController.AutoAdjustCollider` 保證存在)。要強制需求就指定**具體**型別(如 `BoxCollider2D`)。

### F3. Console 狂洗 `transform.position assign attempt for 'Bullet(Clone)' is not valid. Input position is { NaN, NaN, 0 }`
- **症狀**:發射（尤其**拋物線／火焰拋擲彈**）時 Console 每幀噴一堆 `BulletInstance.cs` 的 `transform.position ... NaN` 錯誤。
- **原因**:子彈的**落點/速度被算成 NaN**，之後 `transform.position += Velocity*dt` 每幀寫入 NaN 位置就報錯、且壞彈不會自己消失 → 洗版。拋物線的落點源頭是 `Camera.main.ScreenToWorldPoint(Input.mousePosition)`——滑鼠在遊戲視窗外、或相機該幀尚未就緒時，這個世界座標偶爾會是 NaN/Inf，一路傳進 `ParabolicBehavior` 的 `_arcEnd`，`Lerp` 到 progress>0 後整個變 NaN。
- **解法**:兩層防護。① **來源清洗**：`PlayerController.ShootParabolic` 取得滑鼠世界座標後檢查 NaN/Inf，異常就退回「玩家前方一格」，這發仍打得出去。② **彈道核心安全網**：`BulletInstance.Update` 在寫入位置前檢查位移是否有限，非有限就直接銷毀該彈——**任何來源**的 NaN 彈都會被擋掉、不再洗版（通用防呆）。

---

### F27. 「怪一直揮但打不到我」——**調大怪物 Scale 之後**攻擊範圍悄悄失效
- **症狀**:近戰怪站在玩家旁邊不停揮武器,**玩家完全不掉血**;把 `MonsterData.csv` 的 `Scale` 調小又好了。作者的第一反應是「不能因為我調大小就得再調攻擊範圍啊?」——**這個直覺完全正確**。
- **原因**:自己算「攻擊圈的圓心與半徑」時,踩到兩件事疊在一起:<br>① **寫死的世界單位**:`半徑 = 框半寬 + 0.55`。怪放大時**劍也跟著放大**,但那個 `0.55` 不會 ⇒ 相對變短。<br>② **兩邊的垂直基準不一致,而落差隨 Scale 線性長大**(這才是致命的):攻擊圈以**怪的腳底**為圓心,而**玩家的 `CircleCollider2D` offset 是 0 ⇒ 圓心就在玩家的 transform**。route B 怪物的 pivot 在畫布中心(見 **G13**),腳底離 transform 有**半個身高**,那個差距 **∝ Scale**。<br>實測(狂族皇家衛士):圈邊緣離玩家的圓還差多少才碰到 —— **Scale 1.3 ⇒ 多 0.27、1.5 ⇒ 0.23、2.0 ⇒ 0.12**,再大就是負的 ⇒ 永遠打不到。**Scale 就是那個隱形的開關。**
- **解法**:**命中判定不要自己算圈,改成問「兩個碰撞框的邊緣距離」**(`Physics2D.Distance`),而且要與「決定出手」用**同一個函式**。判定過了,才在**目標的碰撞框中心**開一個半徑很小的傷害圈 ⇒ 必定重疊,不會因為圓心算錯而 miss。範圍 AOE(如踐踏)無法這樣做的,圓心一律用**怪的 transform**,不要用腳底——因為玩家的碰撞圓就是以 transform 為心。
- **通則一**:⭐ **「決定出手」與「判定命中」必須用同一把尺。** 兩者各自獨立設定,就沒有任何東西保證後者涵蓋前者——動作演完了卻沒有人受傷,而且**在某一個體型下剛好會過,換一個體型就不會**。(同一條通則在 §10.2 已經踩過一次:「停止移動」的門檻必須等於傷害判定的門檻。這是第二次。)
- **通則二**:⭐ **凡是「以某個點為圓心開範圍」的判定,先問「對方的碰撞框是以什麼為基準」。** 這個專案裡玩家 pivot 在腳底、route B 怪物 pivot 在畫布中心,**兩邊的 transform 語意不同**;拿其中一邊的「視覺位置」去和另一邊的「碰撞框」比,誤差會隨體型放大。**視覺用腳底、判定用 transform**,兩者刻意不一致。
- **附帶**:所以畫面上「裂痕的圈」與「實際打得到的圈」會差一個半身高的深度。**那不是 bug**,是 pivot 不一致的後果;玩家的圓半徑 0.5 會吸收一部分。真要對齊得改 route B 的 pivot,那會動到碰撞框、影子錨點與顯示大小,不值得。

## G. 角色圖像 / 序列化 (Character Visuals & Serialization)

> 角色立繪／走路動畫的完整設定流程見 [CHARACTER_SETUP.md](CHARACTER_SETUP.md)。
>
> ⚠️ 本章之後會**接回 F 系列（F4 起）**——G 是後來插進來的，編號沒有重排，`### F4` 以後仍屬「F. 戰鬥 / 傷害」。用搜尋找編號即可，別依賴閱讀順序。

### F28. 換了一個**畫布尺寸不同**的動作序列圖 → 那個動作整組上下位移（走路時怪「瞬移」貼到玩家身上、對話框離圖很遠、看起來還沒碰到就被撞）
- **症狀**（2026-09-22 ZhaYu，作者附圖）：怪走過來，**快到時整隻跨越一小段距離貼到玩家身上**，動作變 idle、玩家扣血、怪又「退回去」，然後再瞬移過來，反覆震盪；怪頭上的**對話框離圖很遠**；更早之前還出現過「**圖都還沒碰到就被撞到**」。同樣是 `Chase` 衝撞型，**紅嫁衣那邊的家人幽靈完全正常**。
- **原因**：腳底對齊的 pivot 補償公式 `MapSpriteLoader.GetAnimationFrames` 寫成<br>　`pivotY = (該幀腳底px − (baselineBottomPx − **bp.y** × 0.5) × tileRatio) ÷ bp.y`<br>括號裡那一項要算的是「**基準幀**（idle 第一幀）的腳底離**基準幀**畫布中心多遠」，但 `bp.y` 是**當前這一幀**的畫布高。**兩個不同畫布的像素被混在一起相減。**<br>全部動作同尺寸時 `bp.y == 基準畫布高`，剛好等價 ⇒ **靜默算對**，所以這個 bug 藏了很久。ZhaYu 的 idle 是 **256px** 畫布、walk 換成一批 **500px** 的圖之後就爆了：實測 walk 的 pivot 被算成 **1.0369**（跑到畫布上緣之外），整組 walk 幀**往下位移 1.15 世界單位**（× CSV `Scale` 1.2 ＝ **1.38**，超過半個身高）。
- **於是三個症狀都是同一件事**：① 怪**走路時**圖在下方、**停下切 idle** 圖彈回上方 ⇒ 看起來就是「瞬移過來又退回去」；② 碰撞框是用 idle 建的、固定在 transform，圖卻跑掉 ⇒ **看到的距離不是真實距離**，玩家以為還很遠其實早就重疊（那就是更早那次「還沒碰到就被撞」的真正原因）；③ 對話框掛在 `FeetWorldPos + VisibleBodyHeight`（idle 的幾何），圖偏走了它沒有 ⇒ **框離圖很遠**。
- **解法**：基準的「腳底 px」與「畫布高 px」**必須成對傳、量自同一張圖**。`GetAnimationFrames` 多收一個 `baselineCanvasPx`，公式改成 `baseOffsetPx = baselineBottomPx − baselineCanvasPx × 0.5`；`MonsterSpriteLibrary.BaselineBottomPx` 改回傳 `Vector2Int(腳底px, 畫布高px)`（`GetFrameBottomPx` 本來就兩個都給了，舊版把畫布高丟掉）。修完實測：ZhaYu 的 idle/walk 腳底位移都是 −0.9891（完全對齊），**其餘三隻 ZhaYu 與所有既有怪（全 256px）新舊 pivot 完全相同 ⇒ 零行為變化**。
- ⚠ **這個坑文件早就預告過**：[MONSTER_SETUP.md](MONSTER_SETUP.md) 的碰撞框段落寫著「`GetAlphaLocalBox` 的 `canvas` 欄……**不能假設畫布是 256px**，目前所有角色圖剛好都是 256×256，**漏除會靜默算對，哪天丟一張 512px 的進來才會爆**」。那一天就是 2026-09-22。
- ⭐ **通則一：「同一隻怪的所有動作要同畫布尺寸」不是美觀建議，是硬契約。** 換素材時**先比對畫布尺寸**（`ls` ＋ 一行 PIL 就看得出來），不一致就先統一，不要指望系統補償。
- ⭐⭐ **通則二（這次真正該學的）：兩個素材長得一樣、只有一個出問題時，先比對「素材本身的差異」，不要先去改共用系統。** 這次的直接證據是作者說的「**紅嫁衣那邊的鬼魂一樣是衝撞型，完全正常**」——同樣的 Brain、同樣的碰撞設計，差別只在素材。當時若先 `ls` 一下兩邊的畫布尺寸，五秒就會看到 500 vs 256。**改了兩輪共用的碰撞判定都沒修好，因為根本不在那裡。**
- ⚠ **診斷時「圖在哪」與「碰撞框在哪」要分開驗**：症狀全部長得像碰撞問題（撞到／沒撞到／太早撞到），但成因在**顯示**。把兩者分開量（碰撞框可以用紙筆算；圖的位置要看 pivot）就不會被症狀帶著走。

### F29. 把怪的 `Scale` 調大之後，**範圍技（爆炸／踐踏）就打不到玩家了**
- **症狀**：`ZhaYu_Bomb` 體型 1 時自爆正常，調到 **1.5** 之後「引信照樣點著、火球照樣炸開，**玩家完全不掉血**」。作者 2026-09-22 回報，並指出「這個雷之前踩過，請從根源修正」。
- **原因**：**F27 的第一條死因換個地方又出現了——寫死的世界單位不隨體型長大。**<br>觸發與殺傷用了**兩把會不同步的尺**：<br>‧ **引信**用碰撞框的**邊緣距離**（`Physics2D.Distance`）⇒ 框隨 `Scale` 變大，觸發時的**中心距離跟著變遠**；<br>‧ **殺傷**是 `ImpactDamageArea` 的半徑，直接拿 CSV 的 `BombRadius` 當世界單位 ⇒ **完全不隨體型變**。<br>⇒ 體型一放大，觸發距離追過殺傷距離，就變成「炸了卻炸不到」。實測（`BombRadius` 1.8、對角方向最壞情況）：<br>　`Scale` 1.0 觸發 2.36／殺傷 2.30（**已經是臨界，勉強能中**）、1.2 → 2.66／2.30、**1.5 → 3.11／2.30**、2.0 → 3.86／2.30。<br>⚠ `LeapSlamBrain` 的 `LeapRadius` 是**同一個寫法**，狂族皇家衛士 `Scale` 1.5 ⇒ 踐踏範圍其實一直相對縮水，只是還沒被實測到。
- **解法**（兩層，缺一不可）：
  1. **半徑隨體型縮放**：`MonsterController.ScaledRadius(baseRadius) = baseRadius × BodyScale`。**怪的所有 AOE 半徑一律走這支**。CSV 的半徑欄語意因此是「**體型 1 時的半徑**」，填表照體型 1 去想即可。特效倍率吃的是縮放後的半徑，所以**火球也跟著變大**，不會出現「炸得到卻看不出來」。
  2. **防呆下限「引信點著就一定炸得到」**：`radius ≥ 自身碰撞框半對角 ＋ FuseSlack`。<br>只做第 1 層還會從**另一端**破：引信距離裡有一截**固定量**（`FuseSlack`）不隨體型縮，所以體型**小**到某個程度（實測 `Scale` < 0.47）同一個坑會反向出現。<br>⭐ 這條式子**不必知道玩家多大**——玩家的碰撞半徑在「觸發距離」與「殺傷距離」兩邊都有、自動抵銷。
- ⚠ **既有行為變動**：狂族皇家衛士（`Scale` 1.5）的踐踏半徑 1.6 → **2.4**。這是修正的一部分（大怪本來就該踩得更廣）；想維持原樣就在 `MonsterData.csv` 的 `LeapRadius` 填 **1.067**（＝1.6 ÷ 1.5）。
- ⭐ **通則一：一次攻擊的「觸發」與「殺傷」必須用會同步變動的尺。** 一個吃體型、一個不吃，就一定存在某個體型讓它們錯開——而且**沒有任何錯誤訊息**，`Scale` 就是那個隱形的開關（同 **F27**）。
- ⭐ **通則二：範圍技的半徑不能是裸的世界單位常數。** 凡是寫在 CSV／常數裡的半徑，都要先問「怪放大時它會跟著大嗎」。F27 修掉了近戰揮擊（改成問邊緣距離），但**它明講 AOE 沒辦法這樣做、圓心要用 transform**——那句話等於在 AOE 這邊留了一個洞，這次就是從那個洞掉下去的。**修一類 bug 時，被自己排除掉的那個例外要當場補上。**
- 🔧 **驗算方式**：對每個體型列一張「觸發距離 vs 殺傷距離」的表（兩者都是紙筆算得出來的），看有沒有哪一列反轉。比在遊戲裡一個一個試體型快得多，也才看得出 `Scale` 1.0 其實早就在臨界。

### F30. 拋物線武器的子彈圖放大後，**落地傷害範圍比畫面上的爆炸／毒雲大很多**
- **症狀**：屍毒葫蘆（配方 83）填 `AreaRadius 1.0`、畫面上的毒雲半徑 1.5，實際上站在毒雲外好幾格的怪也被落地那一下炸到。
- **原因**：Parabolic 的落地殺傷是 **`AreaRadius × BulletScale`**（`PlayerController.TryApplyParabolicBlast`，設計上是讓須彌珠「爆炸範圍跟著子彈一起變大」）。但像素飛行物為了看得見，`BulletScale` 常填到 4~9 ⇒ 殺傷半徑跟著被乘了好幾倍。而**擊中特效大小只吃 VfxTable `Scale`（×集氣倍率）、地面特效只吃 GroundEffectTable `Radius`**，三者互不連動，所以畫面上完全看不出來。
- **解法**：`AreaRadius` 填「想要的實際半徑 ÷ `BulletScale`」（屍毒葫蘆：想要 2 ⇒ 2 ÷ 8.4 ≈ **0.24**）。**改拋物線武器的 `BulletScale` 時，要同一次回頭改 `AreaRadius`**；擊中特效／地面特效的大小則要各自到 VfxTable／GroundEffectTable 對。
- ⭐ **通則**：同一把武器的「子彈圖大小／殺傷範圍／命中特效大小」可能分散在三張表、各自吃不同的倍率。調任何一個之前，先確認另外兩個會不會跟著變（Melee／SkyStrike 的半徑也乘 `BulletScale`，Normal 的判定 `Radius` 則**不**乘）。

### F31. 大判定半徑的子彈**貼牆往外射，一出生就撞牆**（當場播命中特效、飛不出去）
- **症狀**：餓鬼牙符（判定 `Radius 1.6`）站在左牆邊往右射，子彈剛生出來就在原地播咬合特效（2026-09-24 作者截圖）。
- **原因**：`BulletInstance.CheckSpawnOverlap` 在出生點做 `OverlapCircle(半徑＝Radius)`，碰到任何東西就算命中並銷毀；`Update` 的 `CircleCast` 起點若已重疊也會回 distance 0 的命中。半徑 1.6 的圓在玩家貼牆時會蓋到**背後**那面牆 ⇒ 往外射也當成撞牆。半徑 0.1~0.4 的一般子彈蓋不到，所以之前沒出現過。
- **解法**（2026-09-24，彈道核心，對所有子彈生效）：新增 `IsBehindOverlap`——重疊物的最近點在子彈**背後或正側邊**（`dot(最近點−位置, 移動方向) ≤ 0`，子彈正在離開它）就不算命中；出生檢查改 `OverlapCircleAll` 取第一個不在背後的，飛行中起點重疊且在背後時改用 `CircleCastAll` 找這一步路上真正擋路的。**子彈中心本身在碰撞體裡**（最近點＝自己）仍照舊算命中。
- ⚠ **行為變動**：以前貼牆往外射的大子彈會自爆，現在會正常飛出；站在怪身上往外射，背後那隻也不會被出生重疊打到。前方的牆／怪、生在牆裡的子彈都跟以前一樣。
- ⭐ **通則**：把子彈判定 `Radius` 調大（跟著視覺放大）時，出生點附近的東西都會被圓圈蓋到——出生重疊檢查一定要看「方向」，不能只看「有沒有碰到」。

### F32. 近戰「位置對不準」：揮擊特效與判定都從**腳踝**出手、大隻的怪看起來掃到卻打不到
- **症狀**：血月鬼爪（`Mode=Melee`）的爪痕與實際打到的範圍對不起來；特效又小又偏低；大隻的怪明明被爪痕蓋到卻沒扣血（或反過來）。血統體型變大後更明顯。
- **原因**（三件事疊在一起）：
  1. `ShootMelee` 的圓心是 `transform.position`——那是**腳踝附近**，不是身體中段（**E14** 的漏網之魚：子彈、雷射、閃電早就改用 `MuzzleWorldPos`，只有近戰沒改）。
  2. 扇形角度判定用怪物的 `transform.position`——route B 怪的 pivot 是**畫布中心**，不是身體（**G13**）；大怪的身體在扇形內、pivot 卻在外面就被排除。
  3. 揮擊特效（64px 序列圖 × 2.2）畫面上只有約 1.4 單位，判定卻是半徑 2.1 的扇形；形狀還是「往前直刺三道」，判定是「110° 橫掃」。看到的與打到的從來不是同一個東西。
- **解法**（2026-09-30）：圓心改 `MuzzleWorldPos`；角度判定改成「怪的 `BodyCenterWorldPos` **或**碰撞體上離圓心最近的點（`ClosestPoint`），任一在扇形內就算」；揮擊視覺改成程序化刀光 `MeleeSlashFx`，**直接畫在判定用的同一個圓心／半徑／扇形上**（WeaponTable `SlashStyle`，見 [RECIPE_DESCRIBE.md](RECIPE_DESCRIBE.md)〈Melee〉）。
- ⭐ **通則**：範圍攻擊的「視覺」與「判定」只要各自取尺寸，就一定會對不上——**讓視覺直接吃判定的參數**（圓心、半徑、角度），不要用序列圖的 `Scale` 去猜一個看起來差不多的大小。

### F33. 飛行怪放了出生點卻**完全看不到**——出生點畫在上方牆上，被抬出地圖外、又卡在牆裡飛不出來
- **症狀**：地圖編輯器在 BloodFang_BrewingRoom 最上排放了 5 個血蝠（`BrainType=Bat`）出生點，進地圖一隻都看不到；圖已同步、catalog 也有、CSV 正確。
- **原因**（兩件事疊在一起，都是程式的錯、不是配置的錯）：
  1. 初版 `FlyingBrain` 把**出生點當地面點（影子）**，再往上抬倒掛高度（1.7 人高 ≈ 3.3）⇒ 出生點已經在最上排（y −1.5），抬完在 y +1.8，**整隻在地圖頂端之外**，鏡頭照不到。
  2. 那一排是牆 `'1'` ⇒ 地面點在牆裡。`FlyTowards` 的規則是「下一步是牆就不走」，而起點本身在牆裡，**每一步都是牆** ⇒ 醒來也永遠飛不出來。
- **解法**（2026-10-11）：① **出生點＝飛行怪在空中的位置**（倒掛／懸停在哪），地面點在它正下方 `RestHeight` 處（`GroundBelow`；那裡若還是牆就往下找第一個飛得到的點）。作者把血蝠畫在上排牆＝「掛在上面那面牆」，這個直覺才是對的。② `FlyTowards`：**目前站在牆裡時不擋**，讓牠自己飛出來。
- ⭐ **通則**：飛行怪的每個「位置」都要先問是空中的還是地面的。編輯器上看到、點下去的永遠是**畫面上的位置**＝空中；只有尋徑、影子、掉寶要地面點。另外，任何「下一步不能是障礙」的移動規則，都要處理「起點已經在障礙裡」的情況，否則一卡就是永久。

### F34. 怪物的子彈命中時，擊中特效**大到蓋住半個畫面**（玩家拿同一把武器卻正常）
- **症狀**：血術士拿血火咒（武器 49）射玩家，命中時的血火爆大到遮住半個畫面；玩家自己裝備同一把武器，擊中特效大小正常。
- **原因**：`MonsterWeaponUser.OnProjectileHit` 播擊中特效時倍率傳的是 **`_weapon.BulletScale`**（子彈圖的放大倍率，血火咒 8），玩家端 `TrySpawnHitEffect` 傳的是 **`CastVisualScale`**（平常 1）。同一個特效被多乘了 8 倍。弩手（武器 33）沒有擊中特效、ZhaYu_Gun 的炮彈爆炸 `BulletScale` 只有 2.5，所以之前沒人發現。
- **解法**（2026-10-11）：怪物端改用 `CastVisualScale`，與玩家同一規則；擊中特效的大小只由 VfxTable 那一列的 `Scale` 決定。⚠ ZhaYu_Gun（武器 34 → Vfx 43）的命中爆炸因此縮小 2.5 倍，回到與玩家版一致。
- ⭐ **通則**：`BulletScale` 是「子彈圖」的倍率，不是「這把武器所有視覺」的倍率。怪物與玩家共用一把武器時，凡是兩邊各自寫一份的視覺邏輯，都要逐項對照有沒有用同一個倍率。

### F35. 大判定半徑的子彈撞牆反彈時**整顆陷進牆裡**，看起來像沒反彈、被牆吃掉
- **症狀**：血火咒（配方 87，`Radius 0.8`、`BounceTarget=Environment`、`MaxBounces 1`）打到牆，作者回報「沒有反彈」。
- **原因**：`BounceBehavior` 反彈時把子彈位置設成 `hit.point + normal × 0.01`。`CircleCast` 的 `hit.point` 是**牆面上的接觸點**，不是圓心 ⇒ 圓心被放到牆面上＝整顆往牆裡陷一個判定半徑。半徑 0.1 的子彈看不出來；半徑 0.8、圖放大 8 倍的血火珠一反彈就整顆鑽進牆裡再出來（同時期擊中特效又被放大 8 倍蓋住畫面，見 F34）。
- **解法**（2026-10-11）：改用 `hit.centroid`（碰到牆那一刻圓心的位置）＋ `normal × 0.01`。小子彈的行為幾乎不變。
- ⭐ **通則**：`CircleCast` 系的命中，「接觸點」與「圓心」是兩個不同的位置——要放置／重定位**子彈本身**用 `centroid`，要在牆上播特效、算反射面才用 `point`。

### F36. 射手型怪隔著長條障礙物（長桌）**原地東晃西晃、一直不攻擊**
- **症狀**：血術士在餐廳長桌左邊、玩家在右邊，距離在射程內，牠卻一直左右小幅移動、從不施法。
- **原因**：`ArcherBrain.BeginStep` 對「距離夠、視線被擋」的處理是**保持距離繞 35~65° 挪 1.2~2.2 單位**，再停下重新評估，且 35% 機率隨機換邊。障礙物比一步長得多時（長桌、整排櫃子），任何一步都還在遮蔽裡 ⇒ 下一輪又判「被擋」⇒ 又挪一小步、偶爾換邊 ⇒ 原地晃，永遠繞不出去。
- **解法**（2026-10-11）：視線被擋時改成**主動搜尋射擊站位**：目標周圍三個半徑圈、每 15° 一個候選點，篩「可走＋射得到」，用 A* 路長挑最近的一路走過去，途中每 0.5 秒重驗、一射得到就停。找不到才退回舊的小側移。詳見 [BOSS_MODULE.md](BOSS_MODULE.md) §8.3。
- **第二輪**（同日）：找到站位後仍「走兩步→停→抖」——站位選在擦過桌角的邊緣（玩家一動就失效）、每次停下都先發呆 0.4~0.8 秒、重找時跳到另一側。改成粗視線＋抗側移的站位、射不到不發呆直接接著走、換站位偏好同側。
- ⭐ **通則**：「挪一小步再重新評估」只適用於**局部**問題（太遠／太近）。「被擋住」是**全域**問題——答案可能在障礙物的另一端，要先搜尋目的地、再用尋徑走過去；小步隨機探索在長障礙物前會退化成原地抖動。

### F37. 遠程怪找到「射得到」的站位、施法了，子彈一出手就**撞上旁邊的椅子／桌緣被消掉**
- **症狀**：血術士站在長桌右上、玩家在下方，牠判定射得到而施法，血火珠一飛出去就撞到椅子消失。
- **原因**：「判斷射不射得到」與「子彈實際飛行」用的是兩把不一樣粗的尺——`ArcherBrain` 的視線半徑 0.18（找站位 0.45），血火咒的子彈碰撞半徑 **0.8**（照抄掌心雷）。另外子彈一出生會做 `CheckSpawnOverlap`，而視線的 `CircleCast` 在全域 `queriesStartInColliders=false` 下**忽略起點就重疊的東西** ⇒ 牠貼著椅子站時，判斷漏掉、子彈照撞。同 **F22**：決策與判定沒有讀同一份幾何。
- **解法**（2026-10-11）：`MonsterWeaponUser.ProjectileRadius`（＝配方 `Radius`）；`ArcherBrain` 的視線寬度一律 `max(0.18, 子彈半徑)`，找站位的「有餘裕」寬度＝子彈半徑＋0.27；視線判斷另查起點那一圈，規則同 `BulletInstance.IsBehindOverlap`（最近點在前方才算擋）。小子彈（弩箭 0.1）行為不變。
- **2026-12-23 更新**：子彈撞牆改用中心細線（**F49**）⇒ `ArcherBrain` 改讀 `MonsterWeaponUser.ProjectileWallRadius`（一般 0.15、會對牆反彈的才是配方 `Radius`）。通則不變：判斷與飛行同一把尺。
- **後續**（同日）：判斷變準之後出現另一種卡死——窄走道裡大顆子彈哪裡都射不出去、也找不到站位，退路「挪一小步」的目標落在家具上 ⇒ 原地發呆。加 **近身模式**（找不到站位、或 5 秒沒出手 ⇒ 走向目標用接觸傷害撞，射得到就立刻回去施法），見 BOSS_MODULE §8.3。**任何 AI 都要有「什麼都做不了時」的退路，退路本身不能是「原地等」。**
- ⭐ **通則**：遠程怪的「射得到嗎」要用**這把武器子彈真正的半徑**、**從子彈真正的出生點**判斷，並且把彈道系統出生時的重疊檢查也算進去。武器表一改半徑，AI 自動跟著對。


### F38. 兩族互打的「演戲傷害」對近戰揮擊無效——揮一刀就是全額傷害
- **症狀**：血狂之爭和談大廳的表演戰（設計上互打傷害為 0、平常為 1/100），血族士兵還是很快被狂族打光。
- **原因**：`CombatSystem.Apply` 只在「來源與目標**身上都有** `MonsterController`」時才查 `FactionRelations.DamageMultiplier`。但近戰揮擊（MeleeChase）、踐踏（LeapSlam）、咬擊（Flying）、自爆都不是用怪物本體去碰，而是另生一顆短命的 `ImpactDamageArea`（掛 `EnemyContactDamage`）——那顆物件沒有 `MonsterController` ⇒ 陣營乘數整個被略過、全額結算。只有「身體貼著」的接觸傷害才吃得到 1/100。
- **解法**（2026-10-15）：來源沒有 `MonsterController` 時，退回讀它的 `EnemyContactDamage.Faction`（新增唯讀屬性）。表演戰的 0 倍與平常的 1/100 從此對所有近戰招式都生效。
- ⭐ **通則**：「誰打的」不要只靠 `GetComponent<MonsterController>()` 判斷——招式常常是另生物件去打。要查陣營就從傷害物件本身帶陣營。

### F39. 怪物的環狀爆發（8 方向彈幕）**整圈偏到怪的前方**，不是從身上散開
- **症狀**（2026-10-26 做夏綠蒂公爵時在審查階段攔下，未實際發生）：配方 `SpreadCount 8／SplitTiming OnSpawn` 給體型 2 的怪用，8 顆血球的圓心會落在怪**朝玩家那一側約 2.8 單位**的地方——看起來是在玩家面前憑空炸開。
- **原因**：`MonsterWeaponUser.TryFireProjectile` 的出手點是「**朝目標方向的身體框外緣**」（`selfPos + dir × 框半對角`），那是為了單發的箭不要從肚子裡冒出來。但 OnSpawn 分裂是**在母彈的位置炸開**的，所以整圈的圓心＝框外緣；框隨體型長大，偏移也跟著長大。
- **解法**：`SplitTiming=OnSpawn` 且 `SpreadAngle ≥ 180`（＝環狀爆發）時，出手點改成身體中心（transform）。單發／窄扇形照舊。現有怪物武器（14／33／34／49）都不符合條件 ⇒ 零變化。
- **附帶（同一次查到的）**：`SpreadAngle` 填 **360** 想繞一整圈，第一顆與最後一顆會重疊（`SplitBehavior` 間隔＝角度÷(顆數−1)）。**全周均分填 `360 − 360/N`**——泰坦「山崩地裂」（配方 65）早就填 315，只是沒寫下原因。
- ⭐ **通則**：「從哪裡出手」對**單發**與**環狀**是兩件事：單發要推到身體外（不然從肚子冒出來），環狀要留在中心（不然圓心跑掉）。寫出手點時先問「這一發會不會在出手點分裂」。

### F40. 子彈**還沒碰到牆就反彈**（把子彈圖放大後特別明顯）
- **症狀**（2026-10-26 夏綠蒂公爵的血球，作者回報）：`BulletScale` 從 6 調到 12、配方 `Radius` 跟著 0.6→1.2 之後，血球離牆還有一段距離就彈回來。
- **原因**：**子彈的判定圈只看配方 `Radius`（世界單位），不吃 `BulletScale`**（`BulletInstance` 直接拿 `Radius` 做 `CircleCast`），而反彈發生在**判定圈的邊緣**碰到牆時。`Radius` 比畫面上的球大多少，就提早多少反彈。
  這次的 0.6 **本來就比可見的球大一倍**（球半徑約 0.27），放大時又「照比例」翻倍 ⇒ 提早 0.65 單位，一眼就看得出來。
- **解法**：`Radius` 照**可見大小**算：`可見直徑(px) ÷ PPU × 子彈 prefab 縮放(0.1) × BulletScale ÷ 2`。bloodMagicOrb：平均 91px ÷ 100 × 0.1 × 12 ÷ 2 ≈ **0.55**。
- ⭐ **通則**：子彈的「看起來多大」與「打起來多大」是兩個欄位，**調其中一個時另一個不會跟著動**。調 `BulletScale` 之後要重算 `Radius`，而且要從量出來的可見像素算，不要照舊值的比例放大——舊值本身可能就不準。（同一類：F30 拋物線的爆炸範圍與畫面不符。）
### F41. 「我明明躲開了還是被打到」——**貼地的投射物**把判定半徑照圖的高度給，判定厚度變成一整個身高
- **症狀**（2026-10-27 聖子艾爾文的衝擊波，作者實測）：不管一般三向還是大絕紅色，常常以為已經閃開了還是被打中。
- **原因**：衝擊波圖高約 2.56 單位，判定 `Radius` 照「看起來的高度」給了 1.25；玩家的碰撞圓 0.5 在**胸口**（B13）
  ⇒ 玩家的腳只要離衝擊波的行進線 **1.75 單位以內**就中——差不多一整個角色的身高。
  但俯視角裡，貼地衝擊波「圖的高度」代表的是**往上竄多高**，不是**在地上佔多寬**；玩家用腳和地面判斷自己有沒有躲開，於是「看起來躲開一個身位、判定上還沒離開」。
- **解法**：`Radius` 縮到 **0.6**（行進線左右 1.1 以內才中）；子彈中心仍抬在腳底上方 1.0，剛好對齊玩家胸口的碰撞圓。
- **通則**：子彈的判定圓同時管「沿行進方向」和「垂直行進方向」兩個寬度。**飛在空中的東西**（球、箭）兩個方向看起來一樣厚，照可見大小給沒問題（F40）；
  **貼地爬的東西**（衝擊波、地刺浪）垂直方向要照「在地上佔多寬」給，通常遠小於圖的高度。

### F42. 部族怪追著玩家跑、臉卻朝反方向（倒退著追），等別的敵對怪死光才恢復
- **症狀**:血狂之爭狂族線開打後，左下角三隻血族士兵追著玩家往左跑，頭卻朝右；玩家繞幾圈後又正常了。
- **原因**:`MonsterController` 的面向規則是「有敵對怪（`enemyTarget`）就面向它，沒有才面向玩家」，但 Brain 選**追擊目標**是 `Nearest(ctx.Enemy, ctx.Player)`（MeleeChase／Pounce／Archer／LeapSlam… 全部一樣）。兩套規則不一致：玩家比較近 ⇒ 追玩家；畫面右邊遠處還有敵對陣營的狂族守軍 ⇒ 臉朝牠。守軍被殺光後 `enemyTarget` 變 null 才面向玩家，所以「多繞幾圈就好了」。
- **解法**(2026-11-07):面向改成同一條規則——**兩者取近的那個**（`MonsterController` 算 `faceTarget` 那段）。`PlayerAlly`（召喚物）例外維持「有敵怪就面向敵怪」：它的 `playerTarget` 是跟隨對象，不是攻擊對象。**通則**：新寫 Brain 若自己選目標的規則不是「取近者」，要自己設 `BrainFacing`（CompanionBrain／FlyingBrain 就是這樣），不要依賴 MonsterController 的預設面向。

### F43. 按畫面上的按鈕（劇情演出的 Skip 等）時，玩家同時開火
- **症狀**:劇情演出播頭上泡泡對話時按右上角 Skip，玩家朝 Skip 那個方向射了一發／一串。按對話框換下一句則不會。
- **原因**:`PlayerController` 開火只看 `Input.GetMouseButton(0)`（左鍵按著沒），**從不管這一下是不是按在介面元件上**。對話面板（TalkPanel／DramaPanel）開著時 `BlocksGameplayInput` 擋住了，所以「點對話換下一句」不會出事；但沒勾「鎖操作」的演出（引路、頭上泡泡）期間遊戲輸入是開著的，演出自己的 Skip 是一個獨立覆蓋層、不經過 UIManager ⇒ 按下 Skip 的那一刻就被當成開火。
- **解法**(2026-11-07):`PlayerController.UpdateMouseFireGate()`（每幀最先跑，含介面擋輸入提早 return 的幀）：左鍵**按下那一刻**若游標最上層是可點擊的介面元件（`Selectable`／`IPointerClickHandler`／`IPointerDownHandler`），或當下介面正擋著遊戲輸入 ⇒ 這一次按住到放開**都不算開火**。純顯示的圖不算（只看 RaycastAll 最上面那一個，而且要真的接點擊），所以 HUD 圖不會擋掉開火。空白鍵與教學「補一發」不受影響。**通則**：新的可點 UI 不必自己處理這件事；但若做了「整片可點、蓋在遊戲畫面上」的元件，玩家在它上面按下去就不會開火——那是預期行為。
### F44. 怪物的投射武器「轉了圈／舉了手卻沒射出東西」——目標是另一隻怪
- **症狀**:血狂之爭雙首領戰，夏綠蒂（`DukeCharlotteBrain`）原地旋轉、動作完整播完，卻一顆血球都沒出現；同一隻在單首領戰正常。
- **原因**:`MonsterWeaponUser.TryUse(target)` 把子彈的 `TargetLayers` 設成**目標的層**。兩族互咬時她的目標是比較近的艾爾文（`Nearest(ctx.Enemy, ctx.Player)`），而兩位首領同在 Enemy 層 ⇒ 子彈一生出來就撞到**她自己的碰撞框**當場消失，看起來像沒射。
- **解法**(2026-11-07):這次的根因是「兩族本來就不該互打」——`factionWar` 新增「兩族聯手對付玩家」（`FactionRelations.TribesUnited`），拒選線勾上之後她的目標變回玩家。⚠ **通則**：怪打怪時只要雙方同層，投射型武器就會撞到自己；若以後真的要做「兩隻同層的怪用飛行道具互射」，要在 `WeaponCastService` 排除施放者自己的碰撞框，不能只靠 TargetLayers。
### F45. 劇本部族怪（狼人／吸血鬼）死了什麼都不掉：錢、必掉道具、血球、清場血球全都沒有
- **症狀**:血狂之爭雙首領的 DropTable 2／3 寫著必掉 1 階藥劑，Sync 過、重玩兩次，地上都沒東西。其實整個血狂之爭模組的怪都不掉錢、不掉血球，最後一波打完也沒有清場血球。
- **原因**:`MonsterController` 死亡時「記已清＋掉寶」那段只認 `Faction == MonsterFaction.Enemy`。地圖出生的怪先以 Enemy 生出，`MonsterSpawner` 再依 CSV 的 Faction 欄改成 `Werewolf`／`Vampire` ⇒ 部族怪永遠走不進那段。這條條件寫在部族陣營出現（2026-09）之前，當時「地圖怪」就等於 Enemy。
- **解法**(2026-11-07):『已清』記錄改成「不是 PlayerAlly／Neutral 且有 SpawnKey」；掉寶（DropTable、隨機血球、`MapClearReward` 清場血球）改成「死的那一刻 `FactionRelations.AttacksPlayer(Faction)`」——Enemy 照舊；部族在非和平、非玩家結盟時才掉（選邊後我方守軍被殺不掉寶）。**通則**：判斷「這是不是敵怪」不要寫 `Faction == Enemy`，用 `FactionRelations` 的查詢。
### F46. 慢速巡邏 NPC 往左走臉卻朝右（第一趟才這樣，走過一輪又好了）
- **症狀**:邪佛廣場的測試 NPC（NpcTable 1，Speed 0.8）初始面右、先往右走正常；折返往左走時臉仍朝右。走過一輪後再往左就正常。
- **原因**:`MonsterController.HandleVisuals` 的 FaceMovement 轉向條件是「本幀實際位移 |dx| > 0.002」。Rigidbody2D 開 Interpolate，位移被攤到每個畫面幀；速度 0.8／秒在 400fps 以上時每幀只走 0.002 以下 ⇒ 整趟都不轉向。何時偶爾過門檻要看當下幀率（掉幀那幾幀才轉得過來），所以看起來像「第一趟錯、之後好」。快的怪（2～3／秒）幀率要上千才會中，所以一直沒發現。
- **解法**(2026-11-07):改看「平滑後的 X 速度」（與走路判定同一套指數平滑，時間常數 0.08s），超過 `FaceMoveMinVelX`=0.05／秒才依方向轉向——與幀率無關。**通則**：任何「移動夠不夠多」的判斷都要換算成速度（÷dt），不要拿每幀位移比固定門檻。

### F47. 跟著子彈的特效，子彈消失了特效卻留在原地（Unity 的 `== null` 陷阱）
- **症狀**：火焰環繞彈時間到，子彈都被清掉了，一圈火卻一直留在原地燒（2026-11-18，DipanVfx 的 `FlameVisual`）。
- **原因**：程式用「`_host != null`」判斷「我是不是跟著某個宿主」，再在裡面檢查宿主是否還在。但宿主被 `Destroy` 之後，Unity 覆寫的 `==` 讓它**等於 null**——外層條件直接變 false，「宿主沒了要熄滅」那段根本進不去。
- **解法**：另外存一個 `bool _attached`（綁上宿主時設 true），用它判斷要不要檢查宿主；宿主 `== null` 或 `!activeInHierarchy` 才熄滅並清掉旗標。
- **通則**：**「曾經有過」要用自己的旗標記，不能拿 Unity 物件參照 `!= null` 代替**——被 Destroy 的物件跟「從來沒指定」長得一模一樣。

### F48. 浮游武器（應龍水珠那類）打不到頭目：把 `Controllable` 當成「劇情演員」過濾
- **症狀**：裝著浮游武器去打艾爾文、夏綠蒂，水珠完全不理頭目、只打小怪（2026-11-18 做 buff／debuff 時讀程式發現；當天把芙蓉、榕樹妖也補成 `Controllable`=0 後會一起中招）。
- **原因**：`WeaponFamiliar` 索敵寫了 `if (!m.Controllable) continue;`，註解說是排除「劇情演員」。但 `Controllable` 的意思是**免疫行動控制**（骨牢；2026-11-18 起還有暈眩、冰凍、減速），頭目一律填 0——等於把所有頭目從目標裡拿掉。跟 2026-11-12 饕餮印打不到新手夢境佛掌（`OverheadDrop`）是**同一個錯**，那次只修了那一支。
- **解法**：`WeaponFamiliar` 拿掉這個條件（照 `OverheadDrop.CollectEnemiesOfPlayer` 的寫法：活著、不是友軍召喚物或中立、在打得到的層）。剩下用到 `Controllable` 的兩處（`PlayerController` 找骨牢目標、`MonsterCage`）都是真的「要不要被控制」，正確。
- **通則**：**`Controllable` 只能用在「能不能被控制」**。選目標、索敵、判斷打不打得到，一律不看它；新寫任何索敵前先 grep 一次 `.Controllable`，確認沒人又拿它當過濾條件。

### F49. 判定半徑大的子彈在窄處一出手就撞牆消失；改小判定時又差點變成「貼牆就穿牆」
- **症狀**：墜神爪(夢境)（判定 1.2）、餓鬼牙符（1.6）在走廊裡很難用，稍微偏一點一出手就沒了（2026-12-23 作者實機）。
- **原因**：`BulletInstance` 撞牆與打怪共用同一個 `Radius`——為了好打中而放大的判定，讓子彈離牆還有 1.2 就先撞牆。
- **解法**（2026-12-23）：兩件事分開。撞牆＝子彈中心的細線、打怪＝原本的圓（跟雷射 `LaserBeam` 同一套）；加上斜撞沿牆滑、出手點在牆裡往回退。程式在 `BulletInstance.Walls.cs`，說明見 [BALLISTICS.md](BALLISTICS.md)〈撞牆與打怪分開判定〉。
- ⚠ **四個會踩的地方**：
  ① **不能只是把撞牆的圓縮小**：`queriesStartInColliders=false`（**B7**／**B16**）＋整張地圖的牆是同一顆 Composite，圓只要起點碰到牆，**整張圖的牆都看不見** ⇒ 貼牆飛的子彈直接穿出去。要用細線，並在查詢期間暫開 `queriesStartInColliders`（中心已在牆裡會回距離 0）。
  ② **撞牆變小、打怪不變 ⇒ 會隔牆打到怪**：以前是先撞牆擋掉的，現在要自己查「中間有沒有牆」。被擋的目標要**記下來每幀再看**——下一幀圓已經跟牠重疊，`CircleCast` 就再也看不到牠（繞過牆角後會漏打）。判斷要看怪的整個框，只看中心會把貼牆站的怪判成打不到。
  ③ **會反彈的不能縮**：會整顆陷進牆裡才彈（**F35**）。
  ④ **退回的安全點要用碰撞圓中心**，不是身體中心（大體型血統貼上方牆站時身體中心在牆裡）。
- ⭐ **通則**：「好不好打中」與「會不會被地形擋」是兩個需求，不要共用一個數字；把其中一個改小時，想一遍「原本靠它順便擋掉的事」有哪些。

### G1. 角色進遊戲變一團黑／剪影，但在 prefab 預覽裡看得到
- **症狀**：主角（或任何角色）放進遊戲後變成全黑剪影、只剩輪廓；但在 Prefab 編輯／預覽視窗裡卻正常（只是偏暗）。換不同角色圖都一樣黑——「從第一個角色就這樣」。
- **原因**：`Player.prefab` 的 **SpriteRenderer 的 `Color`（色調 Tint）被設成很暗的顏色**（實際值 RGB ≈ 0.12 / 0.07 / 0.07，約 10% 亮度的暗褐色）。SpriteRenderer 會把圖片**乘上**這個顏色，等於把整張圖壓暗；再進到本來就昏暗的氛圍地圖（提燈光圈，見 [ATMOSPHERE.md](ATMOSPHERE.md)）就直接變純黑剪影。因為 Tint 綁在 prefab 上、與圖片無關，所以**換哪張角色圖都一樣黑**。材質是 `Sprites-Default`（無光照）本身沒問題，純粹是 Tint。
- **解法**：把該 SpriteRenderer 的 **Color 設回純白**（RGBA 全 255，尤其 **A=255** 別半透明）。Inspector：選 Player → Sprite Renderer → Color 色塊 → 設白。白色 = 不染色 = 顯示圖片原色。改完氛圍地圖裡仍會偏暗有氣氛，但不再是純黑。**通則：角色「整張均勻變暗／變色」先檢查 SpriteRenderer 的 Color，不是圖、不是材質、也不是光。**

### G2. UI（背包/面板）在大螢幕看起來糊糊的、有塊狀髒點
- **症狀**：小的 Game view 或遠端桌面看還好，回家用實體大螢幕全螢幕看，背包 / 面板背景與 icon「糊糊的、說不出哪裡不對」。
- **原因**：`Resources/UI` 下的貼圖匯入時被 **Compressed（BC/DXT，quality 50）**＋ **Bilinear**。壓縮會在有漸層/細節/文字的 UI 圖上留 4×4 塊狀髒點，Bilinear 再糊一層；面板小的時候看不出來，放大到全螢幕就全暴露。與像素風格無關，純粹是匯入設定。
- **解法**：把 UI 貼圖的 **Compression 改 None（未壓縮）**。本次已把 `Resources/UI` 下全部 39 張改掉；並加了 `Assets/Editor/UITextureImportSettings.cs`（`AssetPostprocessor`）——**以後丟進 `Resources/UI/` 的新圖，第一次匯入就自動套「不壓縮／關 Mipmap／Sprite／Max Size≥2048」**，不必手動改（只在首次匯入套，之後手動微調不會被蓋）。**通則：UI 這種要銳利的圖一律不壓縮、關 Mipmap，且畫得 ≥ 顯示尺寸別放大。** VRAM 代價很小（UI 量少），但別對「全遊戲所有圖」無腦套。
- **補充（驗收方式）**：**遠端桌面不能拿來驗收畫質**——遠端會把畫面重新有損壓縮再串流，會同時掩蓋好與壞。像素級的銳利/粗糙一律回本機實體螢幕看。

### G3. 場景在大螢幕顯得「低解析度 / 粗糙」（非整數放大 + 硬像素）
- **症狀**：場景（地磚/家具）在大螢幕看起來顆粒粗、邊緣毛躁，像低解析度；小視窗卻還好。
- **原因**：相機是**固定世界單位**（`MapCameraController` 跟隨模式 orthoSize 固定），畫面永遠顯示同樣多的世界，**視窗越大＝每個源像素被放越大**。加上場景圖用 `FilterMode.Point`（`MapSpriteLoader`）且**沒有 Pixel Perfect Camera**，非整數倍縮放會讓像素大小不均、邊緣閃爍。源圖其實不是低解析度（`TileNativePx = 256`），顆粒感有一部分是 AI「像素風」源圖本身畫進去的。
- **解法**：`MapSpriteLoader` 加了可切換常數 **`SceneFilterMode`**。實驗比較後**定案採 `FilterMode.Point`（硬派像素，預設）**；`Bilinear`（柔化）保留作比較用。執行期可用 **PerfHud（按 P）→「場景濾波(F)」按鈕或按 F** 即時來回切換（`ToggleSceneFilterMode` 會把已載入的貼圖即時重套濾波）——切換是臨時預覽，重開回預設 Point。注意 F 只在 P 面板開著時生效（避免與「靠近按 F 拾取」互動鍵衝突）。**未採 Pixel Perfect Camera**——它要求整數倍縮放與統一 PPU，會跟本專案的 zoom / 整張地圖模式 / 平滑跟隨 / 混雜 PPU 直接衝突，且美術是 AI 生成點陣圖非手排像素，回報低。若之後想更清晰，正解是照 [AI_IMAGE_GEN_GUIDE.md](AI_IMAGE_GEN_GUIDE.md) 把場景源圖重產得更細緻（顆粒更小）。

### G4. 改了程式裡 `public` 欄位的預設值，遊戲卻沒生效（例：VfxManager.SortingOrder）
- **症狀**：把某 MonoBehaviour 的 `public int SortingOrder = 100;` 在程式改成 `= 22000`，進遊戲卻還是舊行為（如冰凍特效仍被地上物蓋住）。
- **原因**：`public`（或 `[SerializeField]`）欄位的值是**序列化在場景 / prefab 檔裡**的。一旦該元件被放進場景（如 `VfxManager` 掛在 MainScene），Unity 讀的是**場景檔存的那個值**，**程式碼裡的預設值只對「還沒序列化過的新實例」有效**（例如純 `AddComponent` 出來的）。所以改預設值不會動到已存在場景/prefab 上的那顆。
- **解法**：改**場景/prefab 上那顆**——在 Inspector 選到該物件把值改掉；或直接改場景/prefab 檔裡序列化的那行（如 MainScene 的 `SortingOrder: 100` → `22000`）。⚠️ 若場景正開著，改檔後要讓 Unity **Reload 場景**才會載入新值；且**別在改檔後又存一次場景**，否則記憶體的舊值會覆寫回去。想「一律吃程式值」可改用 `const`（不序列化，如 `DamageNumberManager.SortingOrder`）或在 `Awake` 內強制指定。


### G5. 玩家「生成的同一幀」對 PlayerAnimator 下指令沒反應（例：進圖立刻趴地失敗）
- **症狀**：進圖時想讓玩家立刻擺出某個逐格動畫姿勢（如睜眼醒來的趴地定格），第一次生成玩家時完全沒效果；但之後換圖再進（玩家已存在）就正常。
- **原因**：`PlayerAnimator.Setup`（載入 idle/walk/dead 逐格幀）是在 `PlayerController.Start()` 呼叫的；而 `MapManager.PlaceAndSetup` 在 Instantiate 玩家後**同一幀同步**繼續往下跑——此時只有 `Awake` 執行過、`Start` 還沒跑，幀陣列全是 null，`HoldLyingPose()` 之類查 `_dead` 的 API 判定「沒圖」直接跳過。之後的進圖玩家早已 `Start` 完，所以「只有第一次會壞」，非常隱蔽。
- **解法**：對「剛生成的物件」要用到其 `Start` 初始化結果時，**至少等一幀**（丟進 coroutine / `TriggerChainRunner.NextFrame`）再下指令。本案把「趴地＋起身」整段搬進 `MapManager.FireEnterTriggersRoutine`（協程，載入頁關閉後才跑，`Start` 必已執行），`PlaceAndSetup` 只記 `_wakeUpWanted` 需求旗標；視覺上趴下前的站姿瞬間被睜眼開頭的全黑（眼皮閉合）蓋住。**通則：Instantiate 後同幀只能依賴 `Awake` 做完的事；依賴 `Start` 的操作要延一幀。**

### G6. 某些血統的攻擊動畫「完全播不出來」，同系列的其他血統卻正常（⚠️ 已淘汰，原文已封存）
> **2026-12-07 攻擊動畫改成出手幀制**（G30），「起播幀自動判斷」整套退役，本坑不再發生。原文照錄於 [archive/PROBLEMS-archive.md](archive/PROBLEMS-archive.md)。編號 G6 保留、永不重用。

### G7. 主角一出手就「長大一圈」、收手又縮回去（attack 幀比 idle 大）——高度已經對齊了還是大
- **症狀**：Base 攻擊時整個角色明顯比站著大一號，攻擊完縮回去；其他血統程度不一。素材是 AutoSprite 產的，各動作的角色大小本來就抓不準。
- **原因**：`PlayerAnimator.Setup` 從 2026-08-18 起就會把 walk/attack 的顯示縮放對齊 idle，**但它量的是「可見高度」、而且只量「第一幀」**，兩個盲點剛好都被 attack 踩中：
  1. **高度對「畫粗了」無感**：Base 的 attack 是微蹲＋出拳，可見高只比 idle 高 4%（201 vs 193px），程式只縮 0.96；但整個人（頭、軀幹、腿）都畫大了一圈，不透明面積開根號是 idle 的 **1.14 倍**。高度對齊之後看到的還是一個頭大一號的角色。
  2. **高度對「蹲下」反而會放大**：Nightborn 的 attack 是蹲姿，高度比 idle 矮 → 被**放大** 1.036，而它的體積已經是 idle 的 1.12 倍。
  3. **第一幀不代表整段**：`TryGetVisibleBox` 走 `GetAlphaLocalBox(item)`，而 catalog 的 `item.path` 是該動作第一張圖。Maojiang attack 第一幀高 190、全段中位數 180，差 5%。
  七組全量測（25 幀取中位數）：Base attack √面積比 1.143、Nightborn 1.121、Jiangshi 1.107，其餘 0.96~1.03；walk 三種指標大致一致，舊高度法本來就對。
- **解法**（2026-08-27）：`PlayerSpriteLibrary.GetActionSize`——每個動作**掃全部幀**，各幀量「可見框高」與「√不透明像素數」各取**中位數**，尺度＝√(高 × √面積)（兩者的幾何平均）；`PlayerAnimator.StateTile` 改成 idle 尺度 ÷ 該動作尺度。√面積對均勻放大是線性的、對「手伸出去」只有小幅影響，補高度的盲點；高度不會被伸出去的手臂／披風騙，補純面積會多縮的問題（Jiangshi attack 身體沒變大、只是手伸很長，純面積會多縮 10%）。結果：Base attack ×0.917、Jiangshi ×0.945、Nightborn ×0.961，其餘 0.99~1.06。`Project Tools → 角色 → 攻擊動畫幀數報告` 會印每個血統 walk/attack 的縮放與原始量測值，換圖後掃一眼：**離 1 很遠代表那組圖大小抓歪了**。
- **刻意不做的**：不加血統表手填欄（同 G6：只跟圖有關的資訊從圖算，不變成人工維護的資料）、不離線縮圖（要放大的血統會撞 256×256 畫布邊、每加一個血統都得記得跑腳本）。跨血統仍只用 idle 高度定絕對顯示高度（`BodyScale` 那條規則不變，見 BLOODLINE §2）。
- **通則**：**「已經正規化過了」要追問「正規化的是哪個量、量的是哪一幀」。** 高度只是大小的一個投影，姿勢一變（蹲、彎腰、出拳）它就跟「這個人有多大」脫鉤；對齊「大小」至少要一個對姿勢不敏感的量（面積）來配。另一條：**代表幀請用整段的中位數，不要用第一幀**——序列圖的第一幀常是起手，剛好是最不典型的那張。


---

### G8. AutoSprite 的 perfect loop 合圖切不了——`Split Sprite Sheet` 說「尺寸不符」
- **症狀**：AutoSprite 除了完整的 25 張，還會輸出它推薦的 **perfect loop** 版（張數較少）。這種合圖丟進 `Project Tools → Split Sprite Sheet` 會直接被擋，跳「尺寸不符」。實例：`Gargoyle/idle/Gargoyle-iso_idle_right-trimmed.png`，**1280×768**。
- **原因**：`SpriteSheetSplitter` 把格數寫死成 `GridCols = GridRows = 5`，檢查是 `寬 % 5 == 0 && 高 % 5 == 0`。**768 % 5 = 3 → 擋下**。但那張圖其實完全正常：依 5 欄算格邊長 ＝ 1280÷5 ＝ 256，高 768 ÷ 256 ＝ **3 列**，5×3 ＝ 15 格，而且（逐格量 alpha 驗過）**15 格全部有內容**。也就是說 **AutoSprite 的 perfect loop 是「列數變少」，不是欄數變少、也不是 25 格的殘缺版**——寫死 5 列的那個假設從一開始就只對「完整版」成立。
- **解法**：**欄數維持固定 5，列數改成從圖反推**——格邊長 ＝ 圖寬 ÷ 5、列數 ＝ 圖高 ÷ 格邊長（AutoSprite 的格子是正方形，所以能這樣反推），再驗兩件事：`高 % 格邊長 == 0`（不然格子不是正方形＝圖被裁過）、列數 ≤ `MaxRows`(10)（誤選超高長圖的防呆）。驗算：1280×1280→5×5、1280×768→5×3、1280×512→5×2、5120×3072→5×3（每格 1024）全部正確。
- **⚠ 欄數刻意不一起改成自動推算**：批次模式（「整包就地切割」）的第二道冪等保險，靠的就是「**已切好的單張幀邊長 256／512／1024 都不是 5 的倍數**」而被寬度那關擋掉。欄數一旦自由推算，正方形的單張幀就會被判成合法的 1×1／2×2 合圖 → 上次切出來的幀被再切一次、改名 + 刪原檔，**整包靜默重排**。所以固定的那一維要留著。
- **相關**：張數不滿 25 對**播放**沒有影響（catalog 記幾張就播幾張），但 `AnimFPS` 是「每秒幾幀」不是「整個動作幾秒」，所以**循環時間 ＝ 張數 ÷ AnimFPS**——換 perfect loop 要把 `AnimFPS` 一起改成新張數，否則動作會變快。見 [MONSTER_SETUP.md](MONSTER_SETUP.md) 的 `AnimFPS` 欄說明。
- **通則**：**寫死的「資料形狀假設」要分清楚哪一維是真的固定、哪一維只是當時剛好都長那樣。** 這裡真正固定的是欄數（AutoSprite 的排版），列數只是「當時只看過 25 張的版本」。把可變的那一維改成從資料反推、固定的那一維留著——而且要先查一下**固定的那一維有沒有兼著別的職責**（這裡兼著批次冪等守衛），否則「全部改成自動」會順手拆掉一道保險，而且拆掉的當下完全沒有症狀。（2026-09-09 記，見 [CHARACTER_SETUP.md](CHARACTER_SETUP.md)）

> **⭐ 2026-09-09 續：連欄數也不再寫死了（素材要高清化，尺寸與格數都保證不了）。**
> 作者接下來會把序列圖高清化（放大 2~4 倍），加上 perfect loop 的張數浮動，**尺寸與格數兩個維度都不固定**，
> 上面那個「固定 5 欄」的解撐不住，所以改成**從圖本身推測格線**。
> **關鍵觀察**：AutoSprite 每一格的角色四周都留白 → **切對時沒有任何一格的內容會碰到格線，切錯就幾乎每格都被攔腰切開。**
> 演算法（`SpriteSheetSplitter.GuessGrid`）：① 候選格邊長 ＝ 圖寬與圖高的**公因數**（格子是正方形），
> 濾掉格邊長 < `MinCell`(32)、格數 < 2 或 > `MaxCells`(64) 的；② 對每個候選算**貼邊率**＝內容碰到格線的格數 ÷ 總格數，取最低；
> ③ 最低仍 > `MaxEdgeRatio`(10%) ＝ 認不出格線，不切並附候選一覽。
> **實測分離度極高、中間完全沒有模糊地帶**：
>
> | 圖 | 最低貼邊率 | 判定 |
> |---|---|---|
> | Gargoyle idle 1280×768（真合圖） | **0%**（5×3） | 切 |
> | 紅嫁衣 walk 1280×1280（真合圖） | **0%**（5×5） | 切 |
> | `ZhaYu/idle` 500×500 單張立繪 | 76%（最低的是 5×5！） | 不切 |
> | `Ghost_GrandMa` 408×612 單張立繪 | 33% | 不切 |
> | 已切好的 256×256 幀 | 31% | 不切 |
>
> ⚠ **注意後三列：光看尺寸的幾何過濾擋不住它們**（500×500 會產生 5×5 候選、256×256 會產生 8×8／4×4／2×2 候選），
> **真正的守門員是貼邊率**。所以推測的信心門檻不是裝飾，是批次模式的安全繩。
> **批次守衛因此改成三道**：① 檔名結尾 `_數字` → 跳過；
> ② **「整包就地切割」限定：同一資料夾內 PNG 超過一張 ＝ 已經切好，跳過**（作者的製程：要切的動作資料夾裡只放一張合圖，
> 要重切就把資料夾清空只留合圖）——**「切到檔名子資料夾」不套用這條**，那個模式的來源資料夾本來就會放好幾張 sheet；
> ③ 認不出格線就不切。單張模式只有第三道（親手選檔＝明確意圖）。
> **通則**：**當「資料的形狀」再也保證不了時，改去找「資料內容裡不變的性質」**——這裡不變的是「格線上不會有像素」，
> 它跟解析度、格數、張數全都無關，所以一次解決了兩個維度的浮動。找這種性質時要挑**分離度大**的
> （0% vs 31%~100%，中間空得很開），分離度小的訊號當守衛遲早會誤判。

### G9. 新血統的攻擊動畫只播得到前 2~4 幀——起播／結束幀自動判斷的前提被素材打破（⚠️ 已淘汰，原文已封存）
> **2026-12-07 攻擊動畫改成出手幀制**（G30），自動判斷與它的保底偵測一起退役。原文照錄於 [archive/PROBLEMS-archive.md](archive/PROBLEMS-archive.md)。編號 G9 保留、永不重用。

### G10. 角色從來不 idle、永遠在走路（資料夾名多打一個字母）
- **症狀**（2026-09-15，狂族士兵）：這隻 NPC 在**編輯器預覽與遊戲裡都是 walk 動作**，站著不動也在走；同一批做的血族士兵正常。編輯器的 NPC 面板沒有「初始動作」可設，所以看起來像程式選錯狀態。
- **原因**：`WerewolfSoldier/idle/` 是**空資料夾**，17 張 idle 圖全在隔壁的 **`idlle/`**（多打一個 `l`）。**遊戲端與編輯器都有「idle 取不到就退回 walk」的 fallback**（`MonsterController` 算 tileSize 時 `idle→walk`、`PreviewSpriteLoader` 的 `res.idle = res.walk`），所以**不會報任何錯**，只是一路退到 walk 當待機。
- **解法**：把圖搬回 `idle/`、刪掉 `idlle/`，再跑 `Project Tools → Sync Map Assets`。
- **檢查點**：資料夾**存在但空**與**根本不存在**的表現完全一樣，都沒有錯誤訊息。**看到角色從不 idle，第一件事是去看 `idle/` 裡到底有沒有檔案**，不要先查動畫狀態機。同理也適用 `walk/`（缺 walk 的怪走路時會卡在 idle）。

### G11. 主角被藏起來了，地上還浮著一圈「沒有主人」的血統光（頭光／光環／繞行／拖尾）
- **症狀**（2026-09-17，做卍字進場時發現）：任何把主角藏起來的演出——劇情的 `hidePlayer`、卍字進場——
  主角本體、影子、碰撞都不見了，**血統特效卻還留在原地繼續轉**。人類血統看不出來，換成有神格特效的血統必現。
- **原因**：`PlayerVisibility.Hide()` 是用 `GetComponentsInChildren` 關掉 SpriteRenderer＋Collider，
  再另外關 `BlobShadow`。但 `BloodlineHalo` / `BloodlineAura` / `BloodlineOrbit` / `BloodlineTrail` /
  `BloodlineAttackFx` 的**視覺全都是獨立 GameObject**（`SetParent(transform.parent)`，刻意不做子物件，
  免得被角色的 `localScale`／`flipX` 二次影響，同 `BlobShadow` / `CharacterGlow` 的既有結論）
  → `GetComponentsInChildren` **根本抓不到它們**，於是關不掉。
  同一個坑 `AtmosphereController` 早就踩過並已處理（它靠 `PlayerVisibility.IsHidden` 跳過玩家的提燈光圈）。
- **解法**：這五層**全部讀同一顆** `PlayerAnimator.BodyFxVisible`（原本只判姿勢是不是 Idle/Walk/Attack），
  所以在那顆屬性加一條 `if (PlayerVisibility.IsHidden) return false;` 就一次擋掉全部。
  **通則：之後再加任何「掛在玩家身上、但做成獨立物件」的持續特效，顯示條件一律接 `BodyFxVisible`，
  不要各自判一次**——否則下一個藏主角的演出又會漏掉它。
  （另一份相關清單：體型改變時要重新對齊的視覺，在 `PlayerController.RefreshBodyScaledVisuals()`。）

### G12. 四足獸「一跑起來就大一圈」——逐動作**高度**正規化對牠們適得其反
- **症狀**（2026-09-17，戰狼）：idle 站著正常，一進 walk 整隻狼明顯變大變長；回 idle 又縮回去。
  以為是 AI 產的素材大小不一，量了全 65 幀才發現**幀間其實很穩**（idle 高度極差 1%）。
- **原因**：`MonsterAnimator.Setup` 從以前就有「逐動作高度正規化」——把 walk/attack 的 `tileSize` 乘上
  `idle可見高 ÷ 該動作可見高`，讓各動作看起來一樣高。對**人型**很有效（站立/走路/出拳都是直立姿勢），
  但**四足獸會反過來**：
  - idle 是 3/4 正面站姿 → 高 143px
  - walk 是側面奔跑、**身體壓低伸長** → 高只有 111px
  ⇒ 正規化倍率 143/111 ＝ **×1.288**，把本來就比較長的奔跑姿勢**再放大 29%**。
  等效寬度 221→**285px**，而 idle 才 181 ⇒ **差 57%**，就是肉眼看到的「一跑起來大一圈」。
  這與 **G7**（主角出拳長大一圈）是同一個病灶的兩面：**高度只是「大小」的一個投影，姿勢一換就跟「這東西有多大」脫鉤**。
- **解法**：`MonsterData.csv` 表尾加三欄 **`IdleScale` / `WalkScale` / `AttackScale`**（`pant` 沿用 `IdleScale`）——
  **留空＝維持原本的自動高度對齊（既有的怪一個像素都不變）**，有填就完全覆寫那個自動值。
  戰狼填 `WalkScale=0.9`：等效寬差距 **57% → 10%**。
- **為什麼是手填而不是換個自動指標**：G7 用的「√(高 × √面積)」對四足獸算出來是 **walk 要放大 20%**，
  跟肉眼相反——因為 walk 雖然長，但矮了 22%、實際畫到的像素還少 10%。
  **這兩個姿勢的長寬比根本不同**（181×143 接近方形 vs 221×111 扁長），**不存在能讓它們「看起來一樣大」的單一縮放**，
  只有取捨。演算法猜不準，作者的眼睛一眼就知道，所以開成手填。
- **通則**：**「視角/姿勢換了」的素材不能用任何單一尺度自動對齊**，只能給人一個旋鈕。
  自動正規化留給「同一視角、只是畫粗一圈」的情況（那才是 G7 要解的）。
  補一句給下一個人：**看到「某個動作特別大」先去看有沒有人在替你正規化**，而不是先怪素材——
  這次的 57% 落差裡，素材只貢獻 22%，另外 35% 是程式自己放大的。

### F4. 紅嫁衣 boss（BrainType=RedBridalGown）還是用追擊、不逃跑不召喚
- **症狀**：怪物有生出來、也會攻擊，但 boss 只會像一般怪一樣追玩家（`RedBridalGownBrain` 的逃跑＋召喚完全沒作用）。
- **原因**：`MonsterSpawner.LoadMonsterData` 讀 `BrainType`/`Weapon` 時**沒有 `.Trim()`**。CSV 欄位值常帶前導空白（例 `13,RedBridalGown,50, RedBridalGown, 14,...` → `BrainType = " RedBridalGown"`），`switch (data.BrainType){ case "RedBridalGown": }` 對不上 → 掉回 `default = new ChaseBrain()`。**其他怪剛好 default 也是 Chase，所以這個 bug 一直被藏著**，直到出現第一個非 Chase 的 BrainType 才爆。（`Weapon` 因為 `MonsterController.Initialize` 讀取時有 `.Trim()` 才沒中招，但 brain 是 Chase、根本不會呼叫 `MonsterWeaponUser`，所以也不召喚。）
- **解法**：`LoadMonsterData` 的 `data.BrainType = values[3].Trim();`、`data.Weapon = values[4].Trim();`（已修，2026-07-09）。**通則**：CSV 欄位拿來做字串比對（switch/等值）前一律先 Trim，別靠來源沒有空白。

### F5. 召喚物 vs 敵怪對打「忽勝忽敗」（有時 1 打 3 全身而退，有時 3 隻打不過 1 隻）
- **症狀**：玩家召喚的協戰怪與敵怪互毆，結果很不穩定、像擲骰子——同樣的隻數有時輕鬆全滅對方、有時反被秒殺。
- **原因**：接觸傷害是 `EnemyContactDamage.Update` **每一幀**對重疊的敵對目標結算一次；而**所有怪 `InvincibleTimeMs = 0`（無無敵時間節流）**，加上 `HP(3~10) ≤ ContactDamage(10)` 幾乎**一擊斃命**。於是「兩隻重疊的那一幀，誰的 `Update` 先被 Unity 呼叫，誰就先把對方打死」——`Update` 在同型元件間的執行順序**不保證**，於是勝負看起來是隨機的。**這套接觸傷害原本只為「怪→玩家」設計**（玩家自己有無敵時間 + `HitReactionHandler` 節流），從沒為「怪→怪」平衡過，陣營制把它暴露出來。
- **解法（資料/平衡，作者決定數值）**：
  1. **給會互毆的怪 `InvincibleTimeMs > 0`**（`MonsterData.csv`，建議先試 300~500）：`HitReactionHandler` 會做無敵時間＋白閃，把接觸傷害從「每幀」節流成「每 N 毫秒一次」，戰鬥就改由 **HP/傷害** 決定、不再靠 Update 順序＝穩定可預期。
  2. **平衡 HP vs ContactDamage**：目前近乎一擊必殺，想要「互毆幾下才分勝負」就拉高 HP 或調低 ContactDamage（例如雜兵 HP 拉到 30、接觸傷害降到 5）。
  3. （備案，若不想逐隻設 InvincibleTimeMs）可在 `EnemyContactDamage` 加「同一攻擊者對同一目標的重擊冷卻(dict 記 nextHitTime)」，但那也會改到「怪打玩家」的節奏，**優先用做法 1**。
- **狀態：✅ 已修（2026-07-09，改用系統機制、不靠調數值）**：關鍵是**「第一擊必互換」由系統保證**，而不是靠平衡數值。
  - **① 致死延後銷毀（核心）**：`MonsterController.Die()` 只標記 `_isDead`，真正 `Destroy` 延到本幀 `LateUpdate`。這樣「殺死這隻怪的那一幀」，這隻怪自己的 `EnemyContactDamage` 仍會執行一次 → **死掉也能還手**。⇒ 兩隻怪一接觸，不管誰的 Update 先跑、不管攻速差多少，第一下一定雙方互換傷害（攻速快/攻高/血少的玻璃大炮撞上去，也一定吃到對方的反擊，不能全程無傷輾壓）。
  - **② 攻速資料化**：接觸「之後多久打一次」＝攻速，做成 `MonsterData.csv` 的 `AttackInterval` 欄（秒，越小越快，空＝0.5），由 `EnemyContactDamage` 每隻怪各自用。第一擊互換（①）與攻速（②）分離：先互換、後看攻速/傷害/血量。
  - **③ 還原**：先前「偷調」的測試怪 HP/ContactDamage 已還原（ZhaYu HP10、幽靈 HP3、接觸傷害 10）。公平性由機制保證，數值單純由作者依設計調。
  - 傷害本身仍走中央 `CombatSystem`（見 [COMBAT.md](COMBAT.md)）；本則只解決「接觸的施加時機/互換」。

### F6. Boss（紅嫁衣）召喚出來的是玩家的怪（ZhaYu），不是她的家人幽靈
- **症狀**：玩家用御靈水晶（武器 13）召喚 ZhaYu；去打紅嫁衣 boss，她也召喚 ZhaYu，而不是家人幽靈——像是「召喚共用同一管道、大家召一樣的東西」。
- **原因**：**不是共用管道**。`SummonSystem.Cast(recipe, ...)` 讀的是**呼叫端各自傳入的 recipe**（玩家 `PlayerController.Shoot` 傳當前武器的配方、boss `MonsterWeaponUser` 傳自己武器的配方），兩邊 SummonIds 本來就各自獨立。真正原因是**資料填錯**：`MonsterData.csv` 的 boss（怪物 13 RedBridalGown）`Weapon` 欄填成 **13**（＝御靈水晶，配方 27、`SummonIds=1` 召喚 ZhaYu），應該是 **14**（紅嫁衣召喚家人，配方 26、`SummonIds=2|3|…|12` 召喚家人幽靈）＝boss 被裝上了玩家的測試水晶。
- **解法**：把 `MonsterData.csv` 怪物 13 的 `Weapon` 改成 `14`。**通則**：boss/怪物「召喚錯東西／用錯技能」先順 `MonsterData.Weapon → WeaponTable 的 RecipeID → RecipeTable 的 SummonIds` 這條資料鏈查是否指錯，多半是資料、不是程式（召喚共用 `SummonSystem` 但吃各自的配方）。

---

### F7. 召喚出來的怪出生在牆裡／不可走區，走不出來
- **症狀**：boss（或玩家）召喚時，怪出生在牆/不可走格（例：boss 逃到房間右邊，召喚環 `SummonRadius` 剛好探進右側牆），怪卡在牆裡動不了。
- **原因**：`SummonSystem.Cast` 原本只在施放者周圍 `SummonRadius` 環上隨機取點，**沒檢查該點可不可走**。
- **解法**：`SummonSystem.FindSpawnPos` 用 `Physics2D.OverlapCircle(p, 0.35, Environment|Water)` 驗證候選點，撞牆就換角度、由外往內縮找空位，都不行退回施放者腳下（一定可走）。**通則**：任何「在某點生實體」的機制（召喚/掉落/傳送落點）都該先驗證該點不在牆/水裡。

### F8. 怪物追一追停在空地不動（避障誤判「被包住」而凍結）
- **症狀**：怪物在可走空地上追玩家，追到某點就完全不動了，即使玩家站到旁邊也追不到。
- **原因**：加了局部避障後，`SteerAround` 在「所有探測方向都被擋」時回 `Vector2.zero` → `Stop()`，一旦誤判（或怪的高碰撞框卡在牆邊）就會每幀凍在原地。
- **解法**：避障**永不回 zero**（一整圈都被擋也仍朝目標推，交給物理/解卡處理）＋新增**解卡**：`MonsterActuator.UpdateStuck` 偵測「想動卻幾乎沒位移超過 0.25s」→ 往側邊滑 0.4s 脫困、換邊重試。**通則**：局部避障不要用「偵測不到出路就停」當唯一手段，會因誤判凍住；改成「永不凍住＋卡住就側滑脫困」。（2026-07-10 記）

### F9. 加了 A* 尋徑，怪物卻在原地「一上一下」震盪、走不到玩家
- **症狀**：召喚出來的怪明明離玩家很近，卻在原地不停上下抖動、完全過不來（尤其紅嫁衣 boss 房，房間中上方有一整塊牆）。
- **原因**：第一版 `MapNavGrid` 用 **`Physics2D.OverlapCircle` 逐格掃牆**來建可走格。但牆是 `MapLoader` 把可走層 `'1'` 格合併成的**一整片 `CompositeCollider2D`**，建格當下（載圖同幀）它常還沒 `SyncTransforms`/query-ready → OverlapCircle 抓不到 → **整張格子被當成全可走**。A* 於是給出一條「直穿中間那塊牆」的直線路徑；怪照著撞進牆、被牆擋住幾乎沒位移 → 觸發解卡側滑（垂直於水平推力＝上下）→ 每 0.4s 換邊 → 看起來就是「一上一下」永遠卡在牆前。（boss 房 `walkSubdiv=4`＝72×40 子格，牆塊在上緣中間，正好夾在怪與玩家之間。）
- **解法**：改用**地圖可走層位元圖**（`MapData.WalkableLayer.blocked`，`'0'` 可走／`'1'` 牆／`'2'` 水）當可走格的**權威來源**——這份資料就是 `MapLoader` 生牆碰撞用的同一份、載圖當下就在記憶體、**與物理時序無關**，不會有 composite 還沒 ready 的坑。再用 `OverlapCircle`（Environment/Water）做**聯集**補上位元圖沒有的「地上物家具」碰撞、順便在牆/家具周圍留 `AgentRadius` 淨空。`EnsureBuilt` 改吃 `MapData`（不再是 `Rect`），`MapManager` 呼叫改成 `MapNavGrid.EnsureBuilt(mapLoader.Map)`。**通則**：需要「格子化的可走資訊」時，優先用**資料層既有的權威位元圖**去建，不要靠「載圖同幀的物理查詢」——尤其牆是 CompositeCollider2D 時，query-ready 有時序風險，會整片誤判。物理查詢只拿來做「補充聯集（家具）＋淨空」這種錯了也只是少留一點餘裕、不會破壞拓撲的用途。（後續「牆淨空過度侵蝕」「家具沒被繞」「怪還是卡在牆/家具上」的演進與最終解，見 F11。）（2026-07-10 記）

### F10. 怪物離玩家遠一點就「發呆」不追（感測半徑 DetectionRange 太小、又沒資料化）
- **症狀**：修好 A* 尋徑格（F9）後，怪離玩家近時會來追，但玩家一站到房間另一頭，怪就杵在原地不動——不是卡住、是**根本沒發現玩家**。（表現和「A* 壞掉」很像，容易混淆：F9 是「發現了但走不到」＝會動會震盪；F10 是「沒發現」＝完全不動。）
- **原因**：Enemy 陣營靠 `MonsterSensor.GetTargetPlayer()`＝`dist <= DetectionRange` 才回傳玩家給 `ChaseBrain`，否則回 null → Brain `Stop()`。而 `DetectionRange` **預設只有 10**，且 `MonsterData.csv` 根本**沒有這個欄位**（只有 boss 的 `RedBridalGownBrain` 在程式裡覆寫成 30），所以召喚出來的家人幽靈全用預設 10。紅嫁衣 boss 房 18×10、對角約 20.6，玩家在對角就超過 10 → 幽靈看不到 → 發呆。
- **解法**：把 `DetectionRange` **資料化**——`MonsterData` 加欄、`MonsterSpawner` 解析第 16 欄（index 15）、`MonsterController.Initialize` 把它套到 `_sensor.DetectionRange`（boss 級 Brain 仍可在 Think 內再覆寫）。`MonsterData.csv` 加 `DetectionRange` 欄，家人幽靈(2–12)與 ZhaYu(1) 設 **25**（涵蓋整個 boss 房對角）、boss(13) 設 30。**通則**：怪「看不看得到玩家」是**每關/每怪都要能調的手感值**，別寫死在程式預設；資料化後不同關卡（大廳 vs 窄房）可各設合適的感測半徑。**除錯提示**：怪不追時先分清是「沒發現（完全不動）」還是「發現了走不到（會動/震盪）」——前者查 `DetectionRange` 與距離，後者查尋徑格（F9）。（2026-07-10 記）

### F11. A* 尋徑對了，怪卻一直「卡在牆/家具上」——最後改成「非 boss 怪純 A* 導航、不做硬碰撞」
- **症狀**：F9 修好尋徑格後，怪還是一關卡過一關：先是紅嫁衣房會頂著牆震盪；修好牆後，換小關卡被一張椅子/桌子擋住繞不過去；再修，換卡在桌角。一路打地鼠。
- **原因（分兩層，花了很多時間才看清）**：
  1. **牆淨空用物理去啃 → 把喉道切斷**。原本除了位元圖，還用 `Physics2D.OverlapCircle(AgentRadius=0.4)` 逐格留淨空，但它會把整片 `CompositeCollider2D` 牆多啃掉一圈，紅嫁衣房兩個房間之間的窄喉道被切斷（可走格 1408→920、A* 找不到路）。→ 改成**只用位元圖把牆膨脹 1 格**（確定性、保證連通，1408→1212），物理只留給「家具」用小半徑聯集。
  2. **真正的根**：怪的碰撞框是**整張圖**（約 0.9×2.2 世界單位，俯視角的圖很高），拿它當「移動碰撞」，怪一走到牆/家具旁邊，高框就頂進去卡死——**A* 算得出路也走不動**。先改成「腳底小框」移動、身體框當 trigger 打擊判定，好了一大半；但家具窄縫仍會卡（腳框再小，桌角還是頂得到、離散格子也很難精準反映窄縫）。
- **最終解（定案）**：**所有怪物（含 boss、含所有招喚物）一律靠 A* 導航、身上碰撞框全設 `isTrigger`（不做硬碰撞，無例外）**。牆/家具的迴避全交給尋徑格（本來就含兩者），怪只照路徑平滑走，**沒有任何實體框去頂／卡**，所以永遠不會卡死；打擊/接觸傷害走 trigger 幾何判定（`queriesHitTriggers=1`、`Physics2D.Distance`）不受影響。連逃跑的紅嫁衣 boss 也拿掉硬碰撞、改用 A* 繞牆逃，「讓玩家追得上」改用把她 `Speed` 調慢達成（不再靠被卡住）。另外把 `DirectClear`（判斷可否直走）也改成用**和 A* 同一份格子的格視線**（`HasLineOfSight`），避免細射線穿過家具淨空而誤判可直走。
- **通則（貴的教訓）**：① 當「A* 路徑是對的、怪卻走不到」時，先懷疑**移動用的物理碰撞**，別再一直修尋徑格——尤其俯視角把「整張高圖」當碰撞框，天生會頂牆。② 若已經有可靠的格子導航（關卡小、家具少、A* 成本可忽略），**讓所有 AI 怪純導航、一律不硬碰撞**是最省事也最不會卡的做法（本專案定為準則，見 ACTORS_AND_COMBAT.md）；連「需要被追上」的逃跑 boss 也是——那用「調慢速度」解決，不要用硬碰撞把她卡住。硬碰撞只留給玩家。③ 別為了「保留既有物理行為」而一路補丁——早點退一步問「這東西到底需不需要硬碰撞」。（2026-07-10 記）

### F12. 移除硬碰撞後，怪被擊退會「飛穿牆再被拉回來」；離牆太近又變成「完全不退」
- **症狀**：怪改成純 A* 導航、碰撞框全 trigger（F11）後，被擊退時因為沒有實體碰撞擋著，會直接**飛穿牆**、再被 A* 拉回來，很怪。第一版修法（照尋徑格夾距離）又出反效果：怪**離牆不夠遠時乾脆完全不退**，應該要退到牆邊才對（紅嫁衣關卡的小怪刻意調得很好推、退很遠，這問題特別明顯）。
- **原因**：① 擊退（`HitReactionHandler.ApplyKnockback`）是直接給 `Rigidbody2D.velocity` 飛一小段，trigger 不擋牆 → 穿牆。② 第一版用 `MapNavGrid` 的**可走格**夾距離，但尋徑格為了「怪身淨空」已經把牆往外**膨脹**一圈——那圈是真地板、卻在格子上標成不可走。怪一站進那圈，夾制就以為「下一步不可走」→ 夾成 0 → 完全不退。
- **解法**：改用**物理射線偵測「真正的牆」**（`Physics2D.Raycast` 打 `Environment`＋`Water`），把擊退距離夾到牆面之前（留 0.15 邊距讓身體別陷進去）。後面沒牆＝照原距離退；後面有牆＝退到牆邊為止（退不夠遠也還是退到能退的最遠處，不會是 0，除非已貼著牆）。**通則**：牽涉「實體要停在牆前」的位移（擊退、擊飛、衝刺），要用**實際碰撞幾何**（physics raycast/cast 打牆層）當基準，**別用尋徑格**——尋徑格是「規劃用、含 agent 淨空的膨脹圖」，拿來當物理邊界會多夾一圈。（2026-07-10 記）

### F13. 移除硬碰撞後，怪追到玩家旁邊「停著不撞」、完全不扣血
- **症狀**：怪靠接觸傷害扣血，但玩家站著不動時，怪會停在身邊一段距離、不再靠近、也不扣血，很好笑。
- **原因**：`ChaseBrain.StopDistance`（追擊停止距離）沿用舊的 **1.0**（原意是「別貼太近、免得硬推玩家」）。但接觸傷害（`EnemyContactDamage`）要**兩個碰撞框重疊**才判定：怪身體框半寬約 0.45 ＋ 玩家框半寬約 0.2 ≈ 0.65，卻停在 1.0 → 永遠差一截碰不到。以前有硬碰撞時「停在 1.0」剛好、現在怪是 trigger 不會推玩家，就該讓牠貼上去重疊。
- **解法**：把 `ChaseBrain.StopDistance` 與 `AllyBrain.AttackStop` 從 1.0 縮到 **0.2**——怪/友軍會貼到目標身上重疊，接觸傷害才吃得到（trigger 不互推，重疊沒問題）。**通則**：接觸傷害＝「碰撞框重疊」；靠接觸傷害的角色，停止距離要**小於「雙方框半寬之和」**才碰得到，別沿用「保持距離」的舊值。（與 F11/F12 同源＝移除硬碰撞的連帶調整）（2026-07-10 記）

### F14. 榕樹妖地刺「看得到卻打不到／站旁邊被打死」——攻擊物碰撞框沒對齊可見圖
- **症狀**：地刺（`BossSpike`）的傷害範圍對不上眼睛看到的刺。放大版大地刺特別明顯：一版站在刺旁邊不受傷（框太小又太高）、改大後又站在**空地**被打死（框罩到圖的空白上半）；一般地刺／地刺浪則是紅框都落在刺的**上半、圈不到根部**。
- **原因**：地刺特效圖（`fanfx2_earth_spikes`，160×128、pivot 置中）是**從底部往上長、實體只佔圖的下半、上半是空的**。舊碰撞框是「**以圖正中心為中心**的固定核心框」（0.9×1.3×scale）：① 中心在圖正中央，但刺的實體在下半 → 框落在刺上半、圈不到基座；② 放大版 scale 一拉大，框跟著往上罩到空白上半 → 站在沒刺的地方也被判定。小 scale 時因為絕對偏差小、勉強能接受，大 scale 就爆開。
- **解法**：碰撞框改成**貼齊「可見地刺」的 base-anchored 框**——冒出當下讀特效顯示邊界（`VfxInstance.WorldBounds`），**框底對齊圖底（地刺基座）往上長**，寬＝可見寬×0.75、高＝可見高×0.60，且**所有地刺共用同一規則**（`BossSpike.Fire` 預設 `hitFillW/H`）。另加**除錯紅框**（`BossSpike.DebugDrawHitbox`，用 LineRenderer 畫在 Game View）方便對照調整。**通則**：當「碰撞判定」要對齊「一張美術圖」時，別用手寫固定框硬猜，去讀該圖的實際顯示邊界來貼合；且要注意**圖的實體不一定置中**（像從地面往上長的東西是底部貼齊），框要 anchor 到實體那一側、不是圖的幾何中心。（2026-07-10 記，見 [BOSS_MODULE.md](BOSS_MODULE.md) §6.2）

### F15. 怪物「原地踏步」——播走路動畫卻沒真的移動（尤其紅嫁衣等會逃跑的 boss）
- **症狀**：玩家沒靠近時，怪物（特別是紅嫁衣 boss）一直播走路動畫，但位置沒有真的改變，像在原地踏步。
- **原因**：`MonsterController.HandleVisuals` 用「**指令速度**」`_rb.velocity.magnitude > 0.1` 判斷是否在動。但**所有怪的碰撞框都是 trigger**（走 A* 導航、不做硬碰撞，見 F11），逃跑被卡在牆角、或 A* 目標點不可達而在原地微調時，`MoveTowards` 仍每幀把 `velocity` 設成滿的 `MoveSpeed`、實際位置卻幾乎沒變 → 指令在動、人沒動 → 誤判成走路。
- **解法**：改看「**實際位移速度**」——每幀量 `transform.position` 的位移 ÷ `Time.deltaTime`（加指數平滑 tau 0.08 吃單幀抖動；玩家/怪物 Rigidbody2D 已開 Interpolate 故量測穩定），超過 `MoveAnimThreshold`（新增欄位，預設 0.12 世界單位/秒）才播走路、否則 idle；此速度也餵 `MonsterAnimator.SetState` 讓走路 fps 跟真實移動連動。通用、對所有怪生效。**通則**：判斷「角色有沒有在動」要看**實際位移**、別看指令速度——尤其「trigger 碰撞（不會被牆擋停）＋外部尋徑」時，指令速度與真實位移會嚴重不一致。（2026-07-13 記，見 [ACTORS_AND_COMBAT.md](ACTORS_AND_COMBAT.md)）
- **⚠ 這一則只解掉一半**：實際位移判定擋得住「完全不動的假走路」，擋不住「在原地小幅來回」。2026-09-08 同一個症狀以另一個成因復發，見 **F18**。

### F16. boss 召喚/攻擊時沒有出手動作（施法時只發呆，或明明畫了 attack 幀卻不播）
- **症狀**：紅嫁衣召喚家人時原本有「施法動作」，修掉 F15 的原地踏步後施法動作消失、變成召喚時站著不動。更一般的情形：某隻 boss/怪明明畫了 `attack` 幀，遊戲裡卻從來不播攻擊動畫。
- **原因**：怪的 `attack` 幀只放在 `GameAssets/.../<怪名>/attack/`，**沒有同步進 `StreamingAssets`**（紅嫁衣的 StreamingAssets 端只有 `idle`/`walk`）。遊戲是從 StreamingAssets 載圖，`MonsterSpriteLibrary.Has(Attack)` 因此是 **false** → `HandleVisuals` 施法時的 Attack 請求被 `Has` 擋掉、掉回「移動→走路」。F15 之前她召喚時剛好被卡在牆角（velocity 滿）→ 播走路，被誤看成「施法動作」；F15 把原地改判成 idle 後，那個假施法走路就沒了。**根因＝boss 的 attack 幀漏 Sync**，與「主角攻擊動畫沒顯示」同源（見 [TODO.md](TODO.md)）。
- **解法**：兩層。**① 程式即時保底**：`HandleVisuals` 在施法視窗（`_skillCastAnimUntil`／`NotifySkillCast`）內若沒有 attack 幀，退回播**走路**當出手表演（只在該 0.6s，平常靜止仍 idle、不回到原地踏步），且原地施法時用 `MoveSpeed` 餵走路 fps 讓節奏正常。**② 治本**：跑 `Project Tools → Sync Map Assets` 把 `RedBridalGown/attack`（及其他怪的 attack）推進 StreamingAssets，`Has(Attack)` 變 true 後就自動改播真正的攻擊動畫（程式已接好、零改動）。**通則**：怪的 `attack`（或任何新動作葉資料夾）加了圖，一定要重跑一次 Sync，否則遊戲端 `Has` 抓不到、靜默退回其他狀態、不報錯，很難察覺。（2026-07-13 記，見 [ACTORS_AND_COMBAT.md](ACTORS_AND_COMBAT.md)、[MONSTER_SETUP.md](MONSTER_SETUP.md)）

---

### F17. 用「和碰撞圓等大的圓」做前方探測，一貼上牆就探不到（沿牆滑動/角落校正靜默失效）
- **症狀**：寫了「撞牆就沿牆滑」「轉角自動推一把」，實機卻幾乎不會觸發；偶爾生效偶爾不生效，找不到規律。
- **原因**：專案全域 **`queriesStartInColliders = false`**，而 **整張地圖的牆是同一顆 `CompositeCollider2D`**（`MapLoader.BuildCompositeFromCells`）。玩家一貼上牆，用**等大的圓**從圓心射出去時「起點重疊」成立，**那顆 composite 會被整片忽略**，探測回報「前方淨空」→ 修正邏輯正好在最該生效的那一刻失效。接觸間隙只有 `contactOffset = 0.01`，所以還會逐幀時有時無。
  更糟的是**牆和地上物是不同的 collider**：貼著屏風、左邊是牆時，屏風被起點重疊吞掉、牆沒有 → 兩側探測結果不對稱 → 角落校正可能往錯的方向推。
- **解法**：**探測圓要比實際碰撞圓小**（`PlayerController.ProbeInset = 0.05`，要大於 contactOffset），並把縮掉的量補回探測距離。`PlayerController.SetupMoveProbe` 就是這樣算 `_probeRadius` 的。
- **這個坑專案踩過兩次**：怪物那邊早就有註解——`AI/MonsterActuator.cs` 的 `DirectClear`：「用細射線（非圓）：牆是單一 CompositeCollider2D，圓一碰到牆就會因 queriesStartInColliders=false 整片被忽略而誤判暢通」。同一家族還有 **B7**（貼身重疊時 `OverlapCircle` 漏抓，解法是改用 `Physics2D.Distance`）。
- **通則**：**在這個專案裡，任何「從角色身上射出去」的圓形查詢都要先想一次 `queriesStartInColliders`。** 要嘛縮小查詢形狀、要嘛改用細射線、要嘛改用 `Physics2D.Distance`／既有登記表。（2026-08-19 記）

### F18. 「原地踏步」復發：紅嫁衣被逼到牆邊時照樣播走路——尋徑把「沒路」偽裝成「有一條長度為零的路」
- **症狀**：F15 修好之後，紅嫁衣女殭屍**背後貼著牆／被逼進角落**時仍然一直播走路動畫，人只在原地小幅來回抖，像在踏步。新娘房場景改大之後反而更常看到（她有空間可跑，於是更常跑到貼牆才停）。
- **原因**：三層疊起來的，缺一層都不會發生。
  1. **決策端沒驗證可走性**：`RedBridalGownBrain` 的逃跑目標點是憑空外推的 `自身位置 + 玩家反方向 × AwayLookahead(2)`，**完全沒問過那個點可不可走**。背後是牆時，這個點就落在牆／家具裡。
  2. **尋徑對不可走終點做了吸附**：`MapNavGrid.TryFindPath` 會把終點 `NearestWalkable()` 到最近的可走格。她貼著牆時，「牆內那點的最近可走格」往往**就是她腳下那格** → `start == goal` → 函式回傳 **true**、路徑只有一個航點＝**她自己的格中心**。也就是說，尋徑回報「找到路了」，而那條路的長度是零。
  3. **移動端設計成永不停下**：`MonsterActuator` 於是以滿速 `MoveSpeed` 朝自己的格中心衝，到了之後方向反轉、路徑 0.35s 才重算；再加上解卡機制每 0.3s 觸發一次 0.4s 的 ±75° 側滑並左右換邊、以及 `SteerAround` 註明的「一整圈都被擋仍朝目標推（不凍住）」——**velocity 永遠是滿的**。這些微幅來回的實際位移剛好高過 `MoveAnimThreshold`(0.12)，所以 **F15 的「看實際位移」判定也擋不住**（它只擋得住完全靜止）。
- **解法**：兩層一起改。
  - **① 決策端「跑之前先確認真的有路」**（`RedBridalGownBrain.TryPickFleeTarget`）：以「玩家反方向」為 0°，依 `FleeScanAngles`（0, ±25, ±50, ±75, ±100, ±125, ±150，**偏離小的優先**）掃描，每個候選要同時滿足 ① 落點 `IsWalkableWorld` ② `HasLineOfSight(自身, 落點)`（和 A* 同一份障礙圖）③ 不會反而更靠近玩家；取第一個可行的當目標，**全都不可行就 `act.Stop()`** → velocity 歸零 → 位移為 0 → 動畫自然回 idle。另加**方向遲滯**（上一幀的角度仍可行就沿用）避免在兩個對稱方向間每幀跳動。⚠ **起點自己嵌在不可走格（貼牆/卡家具）或沒有 nav 時要退回舊行為直接逃**——否則起點不可走會讓所有視線檢查一律 false、掃描永遠找不到路，變成**永久 idle 卡死**。
  - **② 移動端通用「放棄期」**（`MonsterActuator`）：連 `MaxUnstickTries`(2) 次側滑都沒有效位移、**且 A* 確實無解**（`_lastNoPath`）→ 進入 `GiveUpSeconds`(0.6) 的靜止期，velocity 歸零、期滿自動重試。**「且 A* 無解」這個條件很重要**：被玩家或其他怪短暫擋住時路徑是通的，不加這個條件會讓互相推擠的怪動不動就站著發呆。
- **通則**：
  1. **尋徑 API 對「終點不可走」做最近格吸附是善意的預設，但它會把「沒路可走」偽裝成「有一條長度為零的路」**——凡是**憑空算出來**的目標點（逃跑、閃避、亂走、退後），呼叫尋徑之前要自己先驗證可走性，不能只看回傳的 true。
  2. **「看實際位移」只能擋掉完全靜止的假走路，擋不掉原地小幅來回**。假走路要治本得在**決策端**就不要下「跑不動的移動指令」，動畫端的門檻只是保險。
  3. 「絕不凍住」的避障設計（一整圈被擋仍硬推）在**追擊**怪身上是對的（免得站著發呆），但對**逃跑**行為會直接變成原地踏步——兩種行為需要不同的失敗處理。（2026-09-08 記，見 [BOSS_MODULE.md](BOSS_MODULE.md) §2）

### F19. Boss 被打的時候「完全不做決策」——擊退窗口會整段跳過 `Think()`（隱形的行為預算）
- **症狀**：靠近紅嫁衣並持續射擊時，她站著不動、不逃也不閃，**停火之後過一下才突然開始跑**。修掉 F18 的假走路之後才變得明顯。
- **原因**：`MonsterController.Update` 是這樣寫的——`if (_hitReaction == null || !_hitReaction.IsKnockedBack) { … _brain.Think(in ctx); }`，也就是**擊退期間整段跳過 Think()**：不判斷距離、不決定逃不逃、不下移動指令。單次窗口只有 `HitReactionHandler.KNOCKBACK_DURATION = 0.1s`，但**紅嫁衣 `InvincibleTimeMs = 0`（沒有無敵幀）**，每一發命中都會走一次受擊流程、累積傷害跨過 `KnockbackThreshold`(10) 就再開一次擊退 → 連射時窗口首尾相連 → 她大半時間根本沒在做決策。
  **為什麼以前看不出來**：F18 之前，這段「不做決策」的時間裡她的 `velocity` 還殘留著上一次的移動指令、加上擊退本身的來回位移，動畫判定（看實際位移）會認定「她在動」→ 照樣播走路。**F15／F18 那個「原地踏步」有一大部分其實就是這個**。假走路一修掉，同一段停頓就露出本相＝站著不動。**症狀換了樣子，根因一直都在。**
- **解法**：**不要動擊退**——那是共用的受擊反饋，所有怪都吃這條，改了要全面重測。要「跑跑停停」的手感就**自己用明確參數做**：`RedBridalGownBrain` 的 `FleeBurstSeconds`(1.5)／`FleeRestSeconds`(0.8)，跑滿一段就站著喘一段，跟有沒有被打無關。
- **通則**：
  1. **受擊反饋（擊退／硬直）會順便凍結 AI 決策，等於一份「隱形的行為預算」**：怪的 `InvincibleTimeMs`、`KnockbackThreshold` 一改，牠實際能行動的時間就跟著變，而症狀會出現在「牠不做該做的事」這種和受擊八竿子打不著的地方。看到「boss 被打時發呆」先查這條。
  2. **⭐ 好手感如果是 bug 或副作用長出來的，要馬上把它變成參數。** 這次的跑跑停停剛好順眼，但它的長度＝玩家射了多久：換高射速武器她會變沙包、換單發高傷武器她又幾乎不停；更麻煩的是 [BOSS_MODULE.md](BOSS_MODULE.md) §5 有一條待辦要給互毆的怪加 `InvincibleTimeMs`(300~500)（為了修 **F5**），那條一做下去這個節奏就會**無預警消失**，事後幾乎不可能聯想到是它害的。（2026-09-08 記）

### F20. 把 CSV 的 `Speed` 調小，怪卻變成「幾乎不動、偶爾抽動一下」——行為節奏綁了時間就會跟著 Speed 縮水
- **症狀**：把 `MonsterData.csv` 紅嫁衣的 `Speed` 從 3.5 調到 0.5，預期是「一樣的移動模式，只是走得慢」，實際變成**幾乎不移動、偶爾動一下、沒走兩步就停**，和 3.5 時的行為差很多。
- **原因**：boss 的逃跑節奏原本用「**秒**」定義（`FleeBurstSeconds = 1.5` 跑、`FleeRestSeconds = 0.8` 喘）。每一段實際跑的**距離** ＝ `Speed × 秒數`，於是跟著 `Speed` 等比縮水，而喘息的 0.8 秒**不變**：

  | Speed | 每段跑的距離（tileSize=1） | 然後停 |
  |---|---|---|
  | 3.5 | 5.25 格 | 0.8s |
  | 0.5 | **0.75 格**（不到一個身位） | 0.8s |

  時間上的動靜比其實沒變（65:35），變的是每次動作走多遠——挪不到一格就停，看起來就是「偶爾抽動一下」。
- **解法**：**行為節奏改用距離結算**——`FleeBurstDistance`(5 世界單位，≈ Speed 3.5 下跑 1.5 秒的距離) ＋ `FleeBurstMaxSeconds`(6) 當保險上限（速度極慢或一直被擋時仍會給玩家一個攻擊窗口）。累積量**量實際位移**（撞牆原地磨不算進額度），且單幀增量夾在 `MoveSpeed × deltaTime × 1.5` 之內——**擊退／傳送造成的位移不是她自己跑的，不能算數**。改完之後調 `Speed` 只改變她跑多快，不改變行為模式。
- **⚠ 同一類、目前刻意沒修的三個絕對值**（作者已把 Speed 調回 3.5，全場只有紅嫁衣是逃跑型，不值得為此動共用程式；哪天要做慢速怪再回來看這裡）：
  1. `MonsterController.MoveAnimThreshold = 0.12`（判定「有沒有在走」的門檻）是**絕對值**：Speed 3.5 時只佔 3.4%，Speed 0.5 時佔 **24%** → 慢速怪稍有折損（貼牆滑、繞路）就掉到門檻下播 idle，明明在挪卻看起來站著不動。
  2. `MonsterActuator.UnstickSeconds = 0.4`（側滑解卡時長）也是絕對值：Speed 0.5 時側滑只挪 0.2 格，往往不足以脫困 → 更容易踩進放棄期，再多停 0.6 秒。
  3. `RedBridalGownBrain.SafeRange = 6.5` 是絕對距離：Speed 0.5 時她根本拉不開（玩家速度 5），`_fleeing` 會永遠是 true、不再回到「安全了、站著」的狀態。
- **通則**：
  1. **⭐ 每一個「行為節奏」參數都要先問它該綁時間還是綁距離。** 移動類的行為（跑一段、巡邏、後退、衝刺、繞圈）綁**距離**才會隨 `Speed` 正確縮放；綁時間的話，CSV 的 `Speed` 就同時控制了兩件事（跑多快＋每次跑多遠），調一個必壞另一個。非移動類的（冷卻、施法前搖、無敵時間）才綁時間。
  2. **「資料化的速度」和「寫死的絕對值門檻」擺在同一個系統裡，就是一組定時炸彈**：CSV 改一個數字，門檻的相對意義就整個變了，而症狀會出現在完全不相干的地方（動畫在播 idle、怪站著不動），很難聯想回那次 CSV 改動。新增這類門檻時順手想一下「這個值在 Speed 0.5 和 Speed 10 各佔幾 %」。（2026-09-08 記，見 [BOSS_MODULE.md](BOSS_MODULE.md) §2）


### F21. 綁「玩家攻擊」的功能，對持續型武器（雷射／佛光）只會觸發**一次**
- **症狀**：新做的血統攻擊特效，用離散武器連射時每隔幾秒播一次（正確），但**換成雷射／佛光按著左鍵不放，只播了第一次，之後再也沒播**。看起來像冷卻欄位（`AttackFxGap`）沒有作用。
- **原因**：掛的節點是 `PlayerController.TrySpawnFireEffect`——它確實是四條發射路徑（離散／雷射／召喚／佛光）的共同節點，**但兩種武器經過它的次數完全不同**：離散武器是**每發**都經過；持續型武器**只有按下的那一幀**經過（程式裡本來就寫明「佛光在按下瞬間播一次、持續存在期間不每幀重播」「雷射在按下瞬間播一次砲口特效」）。所以按著不放的整段期間一次都不會再通知，冷卻到期了也沒有人來敲門。**冷卻沒壞，是事件source只響了一次。**
- **解法**：兩種情況分開接。離散維持走 `TrySpawnFireEffect`；持續型改成**每幀問狀態**——`PlayerController` 新增 `IsContinuousFireActive`（`_activeBeams.Count > 0 || _activeAura != null`，與攻擊姿勢那段共用同一個判斷、不另立真相），`BloodlineAttackFx.Update` 每幀問一次，兩條路都走同一個 `NotifyAttack()`，冷卻自然把多餘的擋掉。
- **通則**：**「玩家正在攻擊」在這個專案裡不是一個事件，是兩種東西**——離散武器是**一連串瞬間事件**，持續型武器是**一段持續狀態**。任何要綁攻擊的功能（特效、耗魔、集氣、成就計數…）都要問自己「我要的是每一發，還是整段期間」，只接其中一邊必然漏掉另一半，而且**症狀會偽裝成別的地方壞掉**（這次看起來像冷卻欄位失效）。（2026-09-13 記）



### F22. AI「衝過去咬」的動作播了，血一點都沒掉——貼身判定用了**中心距離**
- **症狀**（2026-09-17，撲擊型的戰狼）：狼衝過來、咬的動畫也播了，**但玩家完全不掉血**。
  作者形容「我根本沒移動，牠還是咬不到我」。靜態模擬量出來更難看：**咬中率 0%**（站著不動也一樣）。
- **原因**：Brain 的到達判定寫成「**中心距離** ≤ 1.3 就算貼上、停下來咬」，而傷害結算
  （`EnemyContactDamage`）用的是**碰撞框邊緣距離**（`Physics2D.Distance`，要求重疊或 ≤0.02）。兩把不同的尺：
  - 戰狼身體框半寬 ≈ **0.45**（可見寬 0.70 ＋ `HitboxPadding` 0.2）
  - 玩家 `CircleCollider2D` 半徑 **0.5**
  - ⇒ 中心距離 1.3 時兩個框還差 **0.35** 沒碰到 ⇒ 決策說「到了」、傷害說「沒碰到」。
  **而且這個誤差跟體型綁死**：換一隻大一點或小一點的怪，寫死的 1.3 就又錯一次，錯的方向還不一定。
- **解法**：**AI 的貼身判定與傷害結算用同一個幾何來源**——`Physics2D.Distance(自己的 collider, 目標的 collider)`，
  門檻取與接觸傷害同一條線（`≤0.02`／重疊）。決策用的「算不算貼身」可以放寬一點（0.25）避免邊緣抖動，
  但「衝刺到了沒」一定要用嚴格那條，否則就是這個 bug。
- **通則**：**判定「碰到了沒」的地方超過一處時，它們必須讀同一份幾何**。中心距離只能拿來判遠近
  （要不要開始追、要不要放棄），凡是會導致「出手／結算」的判定一律走 collider。
  同家族：**B7**（貼身判定不要用 `OverlapCircle`，專案全域 `queriesStartInColliders=false` 會漏抓重疊目標）。
- **怎麼提早發現**：這種 bug 在畫面上看起來像「AI 很笨」而不是「判定寫錯」，很容易一路往行為邏輯查下去。
  最快的辨識特徵是「**動作有播、數字沒動**」——那幾乎一定是兩套判定用了不同的尺。


### F23. 「我一攻擊牠，牠就不還手了」——擊退把怪推出牠自己的行為範圍，狀態機卡在原地打轉
- **症狀**（2026-09-17，撲擊型的戰狼）：玩家不開火時狼會正常觀望→撲擊；**一開始射牠，牠就只剩左晃右晃、幾乎不撲**。
- **原因**：**三層疊起來**，每一層單獨看都很合理。
  ① 擊退把怪往外推：距離 ＝ `sprite.bounds.size.x`（**整張圖的寬、含透明邊**）×`KnockbackPercent/100`。
     戰狼 256px / PPU 256 ⇒ 1.0 世界單位，`KnockbackPercent=50` ⇒ **每次推 0.5 單位**。
  ② `InvincibleTimeMs=0` ⇒ 每一發命中都走一次受擊流程，累積傷害跨過 `KnockbackThreshold` 就再推一次
     （見 **F19**：擊退窗口期間 `Think()` 整段不跑）。
  ③ **Brain 的「站定觀望」是絕對靜止的**。於是一段 0.6~1.2 秒的站定會被推 2~3 次＝1~1.5 單位，
     **必定**超出觀望圈的外緣 ⇒ 判定「目標走遠了」回去追 ⇒ 走回來 ⇒ 重新站定 ⇒ 又被推出去……
     而且每次回到觀望圈都重抽「要試探幾輪才撲」，**進度永遠歸零**。
- **解法**：兩處。① 回到觀望圈時**不重抽輪數**（只有「撲完一輪」與「第一次接觸目標」才重抽）。
  ② **「站定」改成「保持距離」**——被推出觀望圈就自己走回來（不中斷觀望、不消耗輪數）；
  正常沒被打時距離遠小於觀望半徑，還是站著不動，節奏感不受影響。
  靜態模擬（玩家站著不動持續開火，60 秒）：擊退每 0.35 秒一次時，撲擊次數 **0.1 → 10.4**。
- **通則**：
  1. **任何「站在原地等」的 AI 狀態，都要想一下「被擊退推出去之後會怎樣」**——受擊反饋是共用的，
     它不知道你的 Brain 有距離門檻。狀態機的距離判定要能分辨「目標走遠了」與「我自己被推走了」，
     最省事的做法就是讓那個狀態**主動維持距離**而不是絕對靜止。
  2. **「進度」類的計數（還要試探幾輪、蓄力到第幾階）不要在狀態切換時無條件重抽**，
     否則任何能打斷狀態的外力（擊退、硬直、換目標）都變成「無限重置」，玩家會覺得這隻怪永遠不出手。
  3. 玩家火力夠猛時**仍然**會壓制住牠（模擬：每 0.2 秒擊退一次 ⇒ 撲擊 0.2 次/分）。這是設計上可接受的
     ——那個 DPS 下戰狼撐不到一秒——真要讓牠在彈雨中還手，調 `InvincibleTimeMs`／`KnockbackThreshold`／
     `KnockbackPercent`，不要再動 Brain。

### F24. 怪物「還沒舉起武器，攻擊就已經打出去了」——攻擊動畫是**出手成功之後**才起播的
- **症狀**:遠程怪的箭/法術已經飛出去了,牠的 attack 動畫才開始播「舉起武器」;看起來像動畫慢半拍,或是「憑空射出東西」。近戰怪不明顯（貼身瞬間出手),有預備動作的遠程怪一眼就看得出來。
- **原因**:`MonsterWeaponUser.TryUse()` 是**施放成功之後**才呼叫 `MonsterController.NotifySkillCast()` 起播 attack 動畫的。對「貼上去就咬」的怪沒差,但只要 Brain 的節奏是「站定 N 秒 → 出手」,彈丸就必然比動畫早。**動畫不是慢,是順序反了。**
- **解法**:**動畫先起播,到指定的那一幀才出手**——由 Brain 在動作開始時自己呼叫 `NotifySkillCast()`,並把出手延遲寫成**序列圖的幀號**而不是秒數:`MonsterAnimator.SetState` 切到 Attack 時幀索引歸零、以 CSV `AnimFPS` 起播,所以第 N 幀出現在 `(N-1) ÷ AnimFPS` 秒 ⇒ **改 AnimFPS 時機自動跟著對**。範例見 `ArcherBrain.BeginDraw`（[BOSS_MODULE.md](BOSS_MODULE.md) §8.2b）。<br>⚠ **順帶要處理動畫「續命」**:`NotifySkillCast()` 只把 attack 姿勢延到 `Time.time + SkillCastAnimSeconds`,而那個欄位**預設只有 0.6 秒**——比多數有預備動作的 attack 序列都短 ⇒ 只呼叫一次,動畫會在出手前就切回 idle。但**也不能每幀無腦續**:最後一次呼叫會多撐 0.6 秒、拖過整套動作結尾,動畫就接著演第二輪前段（看起來像「打完又舉一次武器」）。正解是只在「再續一次也不會超過這套動作的結束時間」時才續（`ArcherBrain.KeepAttackPose`）。<br>**不要改 `SkillCastAnimSeconds` 來解**——那是 `MonsterController` 的 public 欄位、**全怪共用**,為了一隻怪動它會影響所有會施法的怪。
- **通則**:**任何有預備動作的怪物攻擊（拉弓、舉杖、掄石頭）都吃這一條**。做新的遠程/施法 Brain 時,節奏要定成「動畫起播 → 第 K 幀出手 → 收尾與冷卻重疊」,不要定成「等 N 秒 → 出手 → 播動畫」。

### F25. 怪物「出手動作播了、東西沒射出來」,而且**每隻怪只發生在第一次**——事前問 `Ready`,冷卻卻是**執行時才被寫進去**的
- **症狀**:遠程怪拉完弓/舉完杖,動作完整演完,**就是沒有東西飛出去**。Console 出現 `[Archer] … 播了 attack 卻沒射出東西`。看起來像隨機發生,但對照 log 的時間會發現規律:**每次 `[MonsterGlow] 掛上體光：<怪名>`（新怪生成）之後的第一發必定空砲,之後就正常**。
- **原因**:`MonsterWeaponUser` 是**懶解析**——`Resolve()` 只在 `TryUse()` 的第一行被呼叫（因為 `WeaponManager` 要開場才載好）。而「**起手緩衝**」（生成後先等一個冷卻週期,避免一冒出來就出手）**正是在 `Resolve()` 裡才寫進 `_cooldown` 的**。於是:<br>① 怪剛生成 ⇒ `_cooldown = 0`、`_resolved = false`;<br>② Brain 在出手前檢查 `Ready`（`=> _cooldown <= 0f`）⇒ **拿到 `true` 的假答案**,因為 `Ready` 不會觸發 `Resolve()`;<br>③ Brain 放心地把整套出手動作演完（弓箭手是 0.71 秒）;<br>④ `TryUse()` 第一行才 `Resolve()`,**把起手緩衝寫進 `_cooldown`**;<br>⑤ 下一行 `if (_cooldown > 0f) return false;` ⇒ **被自己上一行剛設的冷卻擋掉**。
- **解法**:把解析抽成 `EnsureResolved()`,**讓 `Ready` 也走它**（getter 有副作用,但這個副作用是必要的,已寫在註解裡）。順手把 `Resolve()` 的失敗分成兩種:找不到 `WeaponManager` 是**時序問題** ⇒ 不標記已解析、0.5 秒後重試（舊版在這裡就 `_resolved = true`,萬一怪比 WeaponManager 早初始化,牠**這輩子都不會再嘗試解析武器**);武器 ID 在表裡找不到是**設定問題** ⇒ 定案不重試。
- **通則一（最重要）**:**任何「先問狀態、再執行」的 API,如果那個狀態是在執行路徑上才被初始化的,事前檢查就會拿到假答案。** 懶初始化的元件必須讓「查詢」與「執行」走**同一個** `EnsureXxx()`。這個 bug 的隱蔽之處在於:它不會報錯、不會每次發生,只在「物件剛建立的第一次」出現,所以很容易被當成偶發的手感問題。
- **通則二**:**回傳值要表示「我真的做了」,不是「我試過了」。** 同一次還抓到 `MonsterWeaponUser.TryFireProjectile` 無條件 `return true`,但它呼叫的 `WeaponCastService.FireNormal` 在配方沒建好時其實一顆子彈都沒生 ⇒ 上層以為射出去了、照樣進冷卻、照樣播動畫,變成**連 warning 都不會有的空砲**。已改成 `FireNormal` 回報實際生成數、`TryFireProjectile` 原樣回傳。

### F26. 清掉一群遠程怪 ⇒ Console 被 `MissingReferenceException` 洗版——**子彈的 callback 活得比射它的怪久**
- **症狀**:放一堆弓箭手然後把牠們打死,Console 瞬間刷滿紅字 `MissingReferenceException: The object of type 'MonsterWeaponUser' has been destroyed but you are still trying to access it.`,而且**同一個時間戳重複幾十行**。遊戲不會閃退,但每顆在空中的箭命中時都會拋一次。
- **原因**:子彈的命中 callback 綁的是 `MonsterWeaponUser` 的**實例方法**(`OnHit = OnProjectileHit`),而**子彈的壽命比射出它的怪長**。怪被打死 → `GameObject` 被 `Destroy` → 箭還在飛 → 命中的那一刻 callback 去讀 `transform.position` / `gameObject` ⇒ 炸。<br>⚠ **真正的陷阱在這裡**:**Unity 被 destroy 的物件在 C# 端不是真的 `null`**,只有 `UnityEngine.Object` 覆寫過的 `==` 才看得出來。所以原本那行 `if (hitTarget == null || _weapon == null) return;` **完全擋不住**——`_weapon` 是純 C# 物件(`WeaponData`),元件被 destroy 不會把它變 null,檢查照樣通過,下一行就炸。
- **解法**:callback 第一行加 `if (this == null) return;`（走的是 Unity 覆寫的 `==`,這是唯一正確的判斷方式）。順帶把擊退方向從「射手→目標」改成**箭的飛行方向**(`bullet.Velocity`)——箭可能已經反彈/追蹤過好幾次、射手也可能離很遠,沿飛行方向擊退才符合畫面,而且少一個對 `transform` 的依賴。
- **通則**:**任何「發射後就獨立存在」的東西——子彈、地面特效、召喚物、協程——只要它的 callback 指向發射者的實例方法,發射者死亡之後就會踩這條。** 寫這種 callback 時先問自己一句:**「這個 callback 有沒有可能在擁有者死掉之後才被呼叫?」** 會的話,第一行就要有 `this == null` 的防線。
- **補充**:`PlayerController` 的 `HandleBulletHit` 那七個 callback **沒有**這個風險——玩家是常駐物件,專案裡沒有任何地方 `Destroy` 玩家(2026-09-17 掃過)。這條目前只對怪物成立。
- **已知取捨**:修完之後,**射手死掉時牠已經射出去的箭就不再造成傷害**(整個 callback 提早 return),箭會繼續飛到壽命結束。要讓「死人的箭照樣殺人」,得在**發射當下**就把陣營資訊快照起來,因為 `CombatSystem.Apply` 需要 source `GameObject` 去查 `FactionRelations`,而那個物件已經不存在了。目前沒做。

### G13. 畫在怪腳下的特效跑到**胸口**——route B 怪物的 pivot 是**畫布中心**，不是腳底
- **症狀**:跳躍踐踏的地面龜裂（以及任何「畫在地上」的特效）不是出現在怪的腳下,而是浮在**半身高**的位置,看起來像貼在胸口。角色越大越明顯。
- **原因**:**route B 怪物的 sprite pivot 是 0.5（畫布中心），與玩家相反**（玩家的 pivot 在腳底,見 [BLOODLINE.md](BLOODLINE.md) §2）。`MonsterSpriteLibrary.GetFrames` 的「腳底對齊」只是把**各動作之間**拉到同一條腳底線,**基準幀（idle）的 pivot 刻意維持 0.5**——那是為了讓角色的絕對位置與碰撞框完全不動。<br>所以 `transform.position` ＝ 畫布中心,而畫布中心離腳底有**半個可見身高**那麼遠。狂族皇家衛士實測:idle 的可見像素底邊在畫布下緣往上 28px、pivot 在 128px ⇒ 差 100px;換算 PPU 102、再乘 `Scale` 1.3 ＝ **腳底在 transform 下方 1.27 世界單位**（可見高才 2.54）。
- **解法**:用 `MonsterController.FeetWorldPos`（腳底）/ `BodyCenterWorldPos`（可見身體中心）/ `VisibleBodyHeight`,**不要用 `transform.position`**。三者由 `FitVisibleBoxCollider` 量可見框時一併算好（`_feetLocalY` ＝ 可見框底相對 transform,再乘 `localScale`）,走 `AutoAdjustCollider` 後備時退回碰撞框底邊。
- **通則**:**這是玩家版 E14 的怪物版,而且更隱蔽**——玩家那邊 pivot 就在腳底,所以「用 transform 當腳底」在玩家身上是對的,搬到怪身上就整個偏掉半個身高。**寫任何「掛在角色身上/腳下」的東西之前,先確認那個角色的 pivot 在哪裡**;兩邊的答案不一樣。
- **附帶**:`BlobShadow` 沒有這個問題——它走的是影子錨點（`IShadowAnchorSource`）,本來就把 pivot 換算進去了。所以「影子是對的、特效是歪的」這種組合完全可能出現,**不要因為影子看起來對就以為 transform 是腳底**。

## H. 流程 / 存讀檔 (Game Flow & Save UI)

> 系統說明見 [TITLE_AND_SAVE_UI.md](TITLE_AND_SAVE_UI.md)、[SAVE_SYSTEM.md](SAVE_SYSTEM.md)。

### G14. `WalkScale` / `AttackScale` 填 1.1 想放大，**結果反而變小**
- **症狀**：覺得某個動作的圖偏小，在 `MonsterData.csv` 把 `AttackScale` 填 **1.1**，照理該放大一成，**實際卻縮了**。作者 2026-09-22 在 ZhaYu_HugeSword（`Scale` 1.2）回報。
- **原因**：舊版的手填是「**覆寫**自動高度對齊」而不是「在它之上再乘」——`tile = baseTile × manualScale`，`StateTile` 那條自動對齊整個被跳過。<br>而**自動對齊的倍率本來就不是 1**：它要把這個動作的可見高拉到和 idle 一致，而攻擊／奔跑姿勢通常**比站姿矮**（身體前傾、壓低、劍往側邊掃），所以倍率多半 **> 1**。實測 ZhaYu_HugeSword 的 attack 自動倍率是 **1.252**、戰狼的 walk 是 **1.336**、皇家衛士的 jump 是 1.138。<br>⇒ **手填只要小於自動倍率就會縮**。填 1.1 對 attack 而言是「從 1.252 降到 1.1」＝ 縮小 12%，而且**沒有任何錯誤訊息**。
- **解法**：`MonsterAnimator.Tile()` 改成 `自動對齊結果 × manualScale`（留空／0 ＝ 只做自動對齊，行為不變）。這樣 **1.0 ＝ 跟留空一樣、1.1 ＝ 比平常大一成**，符合「`Scale` 是基準、逐動作欄位在其上微調」的直覺。`jump` 的基準同步改成 `idleTile`（它刻意不走自動對齊，理由見 [BOSS_MODULE.md](BOSS_MODULE.md) §9.7）。
- ⚠ **改語意時既有的手填值必須一起換算**，否則那些怪的顯示會跟著變：**新值 ＝ 舊值 ÷ 該動作的自動倍率**。<br>‧ `IdleScale` **不必換**（idle 對齊自己，自動倍率恆為 1）——WerewolfSoldier／Wolf Archers 的 1.1 原值保留。<br>‧ `JumpScale` **不必換**（不走自動對齊）——皇家衛士的 1.2 原值保留。<br>‧ 需要換的只有走自動對齊的 `WalkScale`／`AttackScale`：戰狼 `WalkScale` **0.98 → 0.733**（0.98 ÷ 1.336）。換算後逐隻驗算顯示高度，全部維持不變。
- **通則**：**一個「留空＝自動、有填＝手動」的欄位，手填值要嘛乘在自動結果上，要嘛就別叫同一個名字。** 「覆寫」型的語意會讓使用者永遠算不準該填多少——他得先知道演算法算出來是幾倍，而那個數字在 CSV 裡看不到、在遊戲裡也看不到。
- 🔧 **想知道某個動作的自動倍率**：`idle 代表幀的可見高 ÷ 該動作代表幀的可見高`（代表幀＝該動作第一張）。一行 PIL 就量得出來，比在 Unity 裡試數字快得多。

### G15. 骨牢（罩住身體的特效）套上去**歪一邊**——影子的 X 是「兩腳中點」，不是「身體中心」
- **症狀**：骨牢關住怪之後，怪看起來不在籠子正中間，**幾乎每隻都偏**：`ZhaYu_HugeSword` 整隻站在籠子左側（偏約 0.6 世界單位）、`ZhaYu_Gun`／`ZhaYu` 偏一點點；怪在原地攻擊、轉頭時籠子還會跟著左右滑。作者 2026-09-23 附四張圖回報。
- **原因**：兩件事疊在一起。
  1. **問錯了問題**：第二、三版的籠心一律問影子（`BlobShadow.TryGetGroundSpot`）。影子錨點的 X 是「底部 15% 帶裡**兩隻腳**的中點」（`ShadowAnchorMath`），回答的是「腳下那灘影子在哪」；籠子要罩的是**整個身體**。一般角色兩者差不多，但拿武器的怪兩腳之間被**拖在地上的武器**佔住——`ZhaYu_HugeSword` idle 的影子 X 在畫布中心 **+43.5px**，軀幹卻在 **−8.7px**（差 52px ≈ 0.6 單位，與截圖量到的偏移吻合）；`ZhaYu_Gun` idle 影子 +3.2 / 軀幹 −8.4。
  2. **錨點逐動作不同**：影子本來就是每個動作一組錨點（`ZhaYu_Gun` idle +3.2、attack −9.8、walk +6.2），籠子每幀跟著影子走，被關的怪「放行攻擊」一揮刀，籠子就滑一下。影子滑沒人發現，實體籠子滑一眼就穿幫。
- **解法**（2026-09-23）：`MonsterAnimator.TryGetCageAnchorLocal` —— **只用 idle、算一次、快取**：X ＝ idle 各幀「可見框上方 60% 的不透明像素欄質心」的中位數（軀幹；下方的腿、拖地武器、衣襬都排除），Y ＝ idle 的影子錨點 Y（地面線不變）。`MonsterCage.BuildCageSpot` 把它套上當下的位置／體型／翻面／離地高度交給 `BoneCageVisual.Spawn(..., anchorSpot)`；取不到（舊 Animator 怪、貼圖不可讀）才退回問影子。玩家端（`PlayerBind`）不變，仍問影子。Console 的 `[BoneCage]` log 會印「籠心與當下影子差多少」，對位再有疑問先看這行。
- ⚠⚠ **第一次實作又踩了一個坑（同日實測四隻全部往左偏 0.6~1.0 單位，比原本更歪）**：量像素時用了 `Sprite.textureRect`。`Sprite.Create` 預設是 **Tight** 網格，Unity 會裁掉四周透明邊，`textureRect` 回傳的是**裁過的框**（左緣往右縮了 `textureRectOffset.x`），量到的 X 因此少算了「左邊透明邊的寬度」——每隻怪透明邊寬度不同，所以偏移量看起來毫無規律。對照驗證：用「真軀幹 X − 左透明邊寬」預測 ZhaYu −59／Gun −90／Bomb −43 px，實測 log 反推 −50／−93／−42，吻合。**改用 `sp.rect`（整張、未裁）**。<br>🔧 **要量 sprite 像素時一律用 `sprite.rect`**，`textureRect` 只在確定要「裁過的實際取樣區」時才用。
- **通則**：**「腳下的東西」對影子、「罩住身體的東西」對軀幹**——兩者是不同問題，不是同一個真相的兩份。凡是實體、會停留的特效（籠子、護盾、冰封），**錨點要取一次固定下來**，不要每幀跟著逐動作變的錨點走。
- ⚠ 反過來，**影子本身**對 `ZhaYu_HugeSword` 也是偏的（寬 2.65 ＞ 身高 2.34，底部帶把武器算進去了）——那是影子錨點表的事，要修就在 `ShadowAnchorTable.csv` 把那幾列改 manual（見 [SHADOW.md](SHADOW.md)〈手動調整影子〉），跟骨牢已無關。

### G16. 夾住角色的前後兩片特效，**後面那片跑到角色前面**（骨牢中間的骨柱畫在怪身上）
- **症狀**：骨牢是 back／front 兩張圖夾住角色（back 在角色後、front 在前）。實測四隻怪只有 `ZhaYu_Gun` 正確，其他三隻**後面那張中間的骨柱**清清楚楚畫在怪物身上——怪看起來像站在籠子後面。作者 2026-09-23 回報。
- **原因**：前後兩片的 `sortingOrder` 只在 Spawn 時抓一次（角色 −1／＋1），但角色的排序值是 `YSortByFeet` **每幀**依腳底 Y 算的，**每 0.01 世界單位就差 1**（`MapDepthSort.SortScale = 100`）。被關的那一幀怪還在往玩家走（Update 裡移動、LateUpdate 才更新排序）⇒ 牠的最終位置比 Spawn 時讀到的更靠上 ⇒ 排序值變小 ⇒ 比 back 還小，back 翻到前面。**`ZhaYu_Gun` 是射手型、站定才開槍，被關時根本沒在動**，所以只有牠對——純看運氣。
- **解法**（2026-09-23）：`BoneCageVisual.SyncSorting` **每幀**把兩片對齊角色當下的排序值（back＝角色−1、front＝角色＋1），並加 `[DefaultExecutionOrder(1000)]` 排在 `YSortByFeet` 之後，讀到的一定是這一幀的值。
- **通則**：**任何要跟 Y-sort 角色「差一階」的東西（夾層、貼身特效），排序都要每幀跟著角色走**，不能 Spawn 時抓一次。差 1 的相對關係，比 0.01 單位的位移還脆弱。

### G17. 「身體會散開」的動作（化霧、爆散…）播起來**整團一路往上飄、最後又往下掉**——逐幀腳底對齊的前提不成立
- **症狀**（2026-10-13 做菁英血衛士時在寫程式前就攔下，未實際發生）：mist 序列圖是「人→血霧→散去」，照既有載圖流程，霧擴散時整團會被往上推約 80px（×顯示倍率），霧散時又往下掉約 38px。
- **原因**：怪物載圖的腳底對齊（`MapSpriteLoader.GetAnimationFrames`，2026-09-17 為了 idle↔walk 不上下跳而做）是**逐幀**量「最低的不透明像素」當腳底，再把那一幀的 pivot 補到同一條線。
  前提是「每一幀最低的像素就是腳」——對站立／走路／揮刀都成立，對**身體會溢出腳底線**的動作完全不成立：血衛士的霧在第 8~19 幀往下溢到畫布底（比腳低 80px），程式以為「腳變低了」就把整張往上抬。
- **解法**（曾實作、後移除）：`GetAnimationFrames`／`MonsterSpriteLibrary.GetFrames` 加 `alignByFirstFrame`——**整個動作只量第一幀、所有幀共用同一個 pivot**（前提：畫布一致、第一幀是站姿）；影子錨點也改沿用 idle 的。
  ⚠ **同日 mist 序列圖被作者淘汰**（改成 idle＋shader 紅霧，見 BOSS_MODULE §13），這段程式隨之移除、目前**程式裡沒有這個選項**。下一次有「身體會散開」的序列圖時照上面的作法加回來。
  ✅ **2026-10-27 加回**（聖子艾爾文的 slash 跳劈、dodge 化風）：`MapSpriteLoader.GetAnimationFrames`／`MonsterSpriteLibrary.GetFrames` 的 `alignByFirstFrame` 參數（預設 false＝逐幀），`MonsterAnimator` 載 slash／dodge 時傳 true；影子不量，借 attack／idle 的錨點。見 [BOSS_MODULE.md](BOSS_MODULE.md) §16.4。
- **通則**：**逐幀自動量測（腳底、可見高、影子錨點）都隱含「每一幀都是同一個完整的身體」**。動作內容本身就是「身體變形／散開／離地」時（化霧、爆散、跳躍騰空 §9.7），一律改用「動作層級一次量定」或沿用 idle 的值。

### G18. 怪一出手**整隻往前跳一下、還變大一圈**（換成 attack 就跳、收招又彈回）——身體在畫布裡左右沒對齊＋背上的武器把 idle 量高了
- **症狀**（2026-10-27 聖子艾爾文，作者實測）：揮劍時人往前位移一點、而且稍微變大；分不清是「變大才像往前」還是真的往前。
- **原因（兩個疊在一起）**：
  1. **左右沒對齊**：持劍素材（attack／slash）的身體在畫布裡比 idle **往右偏約 27px**（劍往左伸出去，AI 產圖把身體往右擠）。逐幀**腳底對齊只補上下**（pivot.y），左右完全沒管 ⇒ 換動作時身體往面向方向跳。
  2. **背上的劍柄把 idle 量高了**：idle 背著劍、劍柄高出頭頂 12px ⇒ 可見高 148px；attack 把劍拿在手上、可見高 136px。自動高度對齊（「把各動作可見高拉成跟 idle 一樣」）於是把 attack 放大 1.088 倍——**但兩組的角色本身一樣高**（耳朵頂→腳底都是 136px）。
- **怎麼查**：把 idle 與 attack 第一幀照遊戲的規則（腳底對齊＋自動倍率）疊在一起看，紅綠兩色一眼就看出偏移；再逐列量「軀幹中段的左右範圍」與「耳朵頂→腳底」，不要用整體 bbox（會被武器帶偏）。
- **第三個（同日第二輪實測）：收劍時浮起來**——attack 第 20~22 幀劍尖往下掃到**腳底線以下**（第 21 幀低 18px），腳其實一直站在同一條線上；
  逐幀腳底對齊把「最低的像素」當腳 ⇒ 整隻往上抬最多 16px。解法同 G17：CSV 新欄 **`AttackFootLock 1`**＝attack 只量第一幀。
- **解法**：CSV 新欄 **`AttackOffsetX`**（原圖 px，attack／slash 共用）→ 載圖時 `pivot.x = 0.5 + px/畫布寬`（`flipX` 繞 pivot 翻，面向左也對）；大小用既有的 `AttackScale` 抵銷（0.92≈136÷148）。
- **通則**：① 自動「可見高對齊」量的是**所有不透明像素**，背上的武器、頭頂的帽子、舉高的手都會被算成身高——只要某個動作多了／少了一個突出物，它就會猜錯（同 G12／G14 家族）。② 腳底對齊只解決上下；**AI 產圖的每個動作連身體的水平位置都可能不同**，加一組新動作時兩個方向都要比。

### G19. 換了 NPC 的序列圖後，**劇情演出裡的那個演員變小**（同一個角色當一般 NPC 站著時大小正常）——演出演員照原生像素畫，倍率是照舊圖調的
- **症狀**：作者把血狂之爭「人族管家」`Housekeeper` 的序列圖換成新版（2026-11-06），引路演出裡的管家明顯比主角矮一截；同一隻在 `InitialScene` 當一般 NPC 站著時卻正常。
- **原因**：兩條路的大小算法不同。① **一般 NPC／怪物**（`NpcSpawner` → `MonsterController`）會依 idle 的**可見高度**換算成 `CharacterWorldHeight`（1.95 格）× Scale，換什麼圖都一樣高。② **劇情演出的 npc 演員**（`CutsceneActor.Npc`）**沒有換算**，照「原生像素 ÷ PPU 256 × 演員 `scale`」畫。舊圖畫布 512、人物 276px，演員 `scale 1.81` 正好＝276/256×1.81＝**1.95**；新圖畫布 256、人物 197px，同樣 1.81 只剩 1.39 ⇒ 變成 0.71 倍。
- **解法**：把 4 張地圖（InitialScene／Gallery／GuessLobby／MainLobby）裡 `spriteFolder=Housekeeper` 的演員 `scale` 改成 **1.95 ÷ (新人物高 px ÷ 256)**＝1.95÷(197/256)＝**2.53**。**通則：換任何會在劇情演出裡當演員的角色序列圖（尤其畫布尺寸變了）時，量一下 idle 第一幀的人物高 px，照這條公式重算所有用到它的演員 `scale`。** 一勞永逸的做法是讓演出演員也走可見高度換算（但既有演員的 scale 全部要跟著重調，還沒做）。
- **附帶：立繪變小**是另一件事——新立繪是畫到膝蓋以下的長身構圖，自動對齊把整個人物塞進同一高度，臉被縮小 ⇒ `PortraitTable.csv` 加 `Housekeeper_normal` 一列（1.3 倍、往下沉 160），見 DRAMA.md〈固定微調〉。
- **附帶：StreamingAssets 裡新舊圖並存**（idle 有 16 張舊 `Housekeeper-iso_*` ＋21 張新 `Housekeeper_v2-*`）：Sync Map Assets 只覆寫、不刪舊檔。**不影響遊戲**——catalog 的幀清單是照來源資料夾（GameAssets，只有新圖）產生的，舊檔只是佔空間。→ **已解決（同日）**：Sync Map Assets 加了自動清理，來源已不存在的 PNG 每次同步自動刪（見 MAP_LOADER_SETUP.md）。當時全副本累積了 212 個這種舊檔。


### G20. 鍾馗的攻擊只播 3 格、刀舉到半空就停（⚠️ 已淘汰，原文已封存）
> **2026-12-07 攻擊動畫改成出手幀制**（G30）：`AttackFrameRange` 作廢，鍾馗出手幀填 10（刀劈下那張）。「由上往下劈的動作，輪廓差最多的那張是舉刀不是出手」這個觀察仍然有效——出圖工具的「建議第幾張」照樣會抓錯這類動作，見 BLOODLINE §2〈`AttackReleaseFrame`〉。原文照錄於 [archive/PROBLEMS-archive.md](archive/PROBLEMS-archive.md)。編號 G20 保留、永不重用。

### G21. 狂族士兵當帶路演員時**走路比站著大一圈**（同一隻當怪物時正常）——演出演員／NPC 沒吃怪物表的逐動作倍率
- **症狀**（2026-11-10 作者回報）：血狂之爭的狂族士兵引路時，一邁步整個人就變大一點，停下來又縮回去。同一隻 `WerewolfSoldier` 當怪物（16）打架時沒這問題。
- **原因**：`MonsterAnimator` 會把每個動作的可見高度自動對齊 idle（G12）。狂族士兵的跑步姿勢比站姿矮（walk 可見高 175px、idle 194px）⇒ walk 被放大 ×1.109。怪物本體靠怪物表 `IdleScale 1.1` 把 idle 一起放大抵銷了；但**劇情演員（`CutsceneActor.Npc`）與地圖 NPC（`NpcSpawner`）呼叫 `Setup` 時完全沒傳逐動作倍率**，只剩自動對齊 ⇒ 走路比站著大 11%。戰狼（`WalkScale 0.733`）、血術士（0.96）在演出裡也一樣。
- **解法**：新增 `MonsterAnimator.RelativeScalesFor(名稱)`：查怪物表同名那列，換算成「**相對 idle**」的倍率（非飛行 `walk=(WalkScale 或 1)÷(IdleScale 或 1)`；飛行怪照抄；jump／hang 照抄），演員與 NPC 都改傳這組。**idle 不動**——演員大小由 `scale` 欄、NPC 由 NpcTable `Scale` 決定，直接傳 `IdleScale` 會讓大門 NPC 換成帶路演員那一刻突然變大。查不到同名怪物（純演出角色）＝照舊。
- **通則**：同一套序列圖有好幾條生成路徑（怪物／NPC／演出演員／召喚物）時，**逐動作倍率要跟著素材走、不能只有其中一條路有**；新開一條生成路徑時記得接 `RelativeScalesFor`。

### G22. 芬里爾的火焰腳印「只剩一道」、跟腳步對不上——腳步特效假設「一個走路循環＝左右各一步」
- **症狀**（2026-11-10 作者回報）：芬里爾跑步時左右兩道火焰足跡變成只看得到一道，火冒出來的時機也跟腳踩地對不上。
- **原因**：`BloodlineTrail` 的 `Step` 樣式在走路循環的 25%／75% 各放一團火（一圈兩個）。但芬里爾的跑步序列圖 25 幀裡其實跑了 **6 步**（每 4 幀一個大跨步：第 4、8、12、16、20、24 張）⇒ 6 步只有 2 步有火、位置也不在著地那一幀；火只燒 0.67 秒，一圈約 1.2 秒才放兩團 ⇒ 畫面上常常只剩一團。素材與程式從 2026-09-10 起都沒變過，是一開始就不合，只是到現在才被看出來。
- **解法**：表B 新欄 **`StepFrames`**（第 31 欄＝索引 30）：腳著地的幀，1 起算、`;` 分隔；有填就「動畫走到這幾幀各放一個、左右交替」，留空＝舊的相位做法（泰坦等不受影響）。芬里爾填 `4;8;12;16;20;24`（量每幀腳部寬度，大跨步每 4 幀一次）。**不做自動偵測**（E28 的教訓：腳何時著地交給人看圖填）。
- **怎麼量**：把 walk 排成編號總表看大跨步那幾格，或量每幀最底下 18px 的不透明寬度——兩腳張開那幾幀會明顯變寬（芬里爾 32→115px）。

### G23. 新血統的 **dead 比其他動作大一截／小一截**（倒地那一下角色突然變大或縮水）——dead 不做體積正規化
- **症狀**（2026-11-11，天使系列）：遊戲裡 idle／walk／attack 一樣大，一死（或作弊面板「動作」→ dead）角色就換一個大小。神諭者 dead 大一圈、天使 dead 小三成。
- **原因**：`PlayerAnimator.ResolveTiles` 只把 **walk／attack** 用「體積尺度」（`PlayerSpriteLibrary.GetActionSize`，全幀中位數的 √(高×√面積)）對齊 idle；**dead 刻意沿用 idle 的縮放、不正規化**——躺姿本來就矮、全幀中位數大多是倒地幀，拿去正規化會把整段放大。所以 dead 素材畫多大，遊戲裡就多大。AutoSprite 各動作的人物大小本來就不穩（同一角色差 2~3 成很常見）。
- **解法**：**修素材，不改程式**。量「dead 第一幀（站姿）」與「idle 第一幀」的體積尺度 √(高×√面積)（門檻 alpha>10，同 `PoseAlphaThreshold`），比值就是倍率；以 dead 第一幀的**腳底（畫布水平中心, 可見底緣）**為中心縮放（RGBa 預乘縮放，避免去背邊發黑）。
  - **縮小**：畫布維持 256×256（神諭者 ×0.84）。
  - **放大**：會撞 256 畫布邊 ⇒ **畫布對稱加大**（天使 ×1.348 → 308×308，四邊各 +26px），水平中心不能動（腳底 pivotX 固定 0.5）。這是安全的：sprite 的 PPU＝`TileNativePx / tileSize` 與畫布大小無關（像素世界大小不變），腳底 pivotY 用 `VisibleBottomFraction`（有除以畫布高），影子錨點表每列自帶 CanvasW/H。
  - 改完跑 **Sync Map Assets** ＋ **計算影子錨點**（dead 的錨點要重算）。
- **檢查習慣**：加新血統時三個動作的 √(高×√面積) 第一幀比值都量一下，dead 偏離 idle 超過一成就照上面修。（2026-11-12 饕餮 dead 1.266 → 縮 0.79 倍＋下移 3px；2026-11-13 血伯爵 dead 太大 → 以腳底縮 0.558 倍＋上移 49px（腳底與 idle 同為中心下 78px），工具 `tools/art/art_remake/tools/fix_dead_scale.py`，備份 `TempImage/art_remake/backup/crimson_dead/`；同一套作法；2026-11-25 機偶暴君 dead 縮 0.90（用站姿高度比；體積比只差 8% 但作者看得出太大）、墨子 dead 放大 1.362（畫布 256→348），備份 `TempImage/bloodline_Machinaborn/ref/dead_before/`；2026-12-04 凡赫辛是 **idle** 畫太大（第一幀高 200、其他動作 134～139）→ 用同一支工具以腳底縮 0.685、對齊 dead 的腳底，維達爾 dead 只下移 9px（`--scale 1`），備份 `TempImage/bloodline_Hunterborn/seq/backup_original_20261204/`；2026-12-08 鬼乩身（當時叫鬼婆憑依(50%)）也是 **idle** 畫太大（第一幀高 190、其他動作約 130）→ 以腳底縮 0.692 對齊 dead，備份 `TempImage/bloodline_Yomiborn/backup_idle_original_20261208/`）
- ⚠ **第一幀不是站姿時別用體積尺度**（2026-11-13）：Base 的 dead 第一幀已經趴著、毛殭第一幀彎腰，√(高×√面積) 會量成 0.69／0.90（其實體型正常）。改用**輪廓面積比**：√(dead 第一幀不透明像素數) ÷ idle 全幀中位數，0.95 以上視為正常。當天依此修：萬蟲帝 0.77→×1.297、寄生 0.85→×1.176、望月者 0.89→×1.121；Base、毛殭只做 G24 平移（`fix_dead_scale.py --scale <倍率>`，`--scale 1`＝只平移）。檢查用作弊面板 **L →「動作」→ dead** 看最快。

### G24. 喝藥變身時，換成新血統那一下**人物往上跳一截**（趴著的新外型浮在空中）——dead 的腳底在畫布裡的位置跟 idle 不一樣
- **症狀**（2026-11-11，神諭者 → 天使）：神諭者倒下、雷打下來、煙裡換成天使的那一刻，天使明顯比神諭者高一截；天使 → 路西法沒有。
- **原因**：每個動作的 sprite pivot 是 `FootPivotY(該動作第一幀的可見底緣, bodyScale)`，體型 1 時就是畫布中心（0.5）——**程式沒有把各動作的腳底對齊到同一點**，腳底離 transform 多遠完全看素材把人畫在畫布哪裡。換算成世界單位：腳底位移 ＝（腳底 px − 畫布高/2）× 角色高 ÷ idle 可見高 px（與 bodyScale 無關）。
  - 天使 dead：腳底在 308 畫布的 89px（中心下 65px），idle 是 256 畫布的 21px（中心下 107px）⇒ 趴著時比站著**高 0.20 個身高**。原始 AutoSprite 的 dead 就畫得偏高；G23 那次以腳底為中心放大、畫布對稱加大，**沒改到這個位移**（G23 文中「pivot 用 VisibleBottomFraction 所以安全」只對「畫布大小」成立，對「腳底位置」不成立）。
  - 神諭者 dead：腳底比 idle **低 10px（0.09 身高）**。兩個加起來，換外型那一下跳了約 0.3 個身高。
  - 路西法 dead／idle 腳底都在 61px，所以天使 → 路西法看不出來（天使當時是往下掉，煙蓋住）。
- **解法**：**修素材，不改程式**。dead 整組 25 張整數像素平移（不重取樣），讓 dead 第一幀腳底距畫布中心的 px ＝ idle 第一幀：天使往下 42px（89→47）、神諭者往上 10px（60→70）。`GameAssets` 與 `StreamingAssets/MapAssets` 兩份都改；`ShadowAnchorTable` 兩列 dead 的 `AnchorY` 同步平移（天使 119→77、神諭者 73→83）。原圖備份在 `TempImage/bloodline_Angelborn/backup_dead_shift/`。
- **檢查習慣**：加新血統時量「dead 第一幀腳底 − 畫布高/2」與 idle 的同一個值，差超過約 0.05 身高就平移 dead。2026-11-11 全血統量過一次並修掉：差 ≥5px（≈0.03 身高）的 11 個 dead 全部往下平移——Ravager 23、Parasite 20、Fafnir 18、Bloodseeker 12、Titan 9、Swarm Emperor 9、Cain 7、Nidhogg 6、Gargoyle 6、MountainGiant 5、Foundation 5（px），影子錨點 dead 那列 `AnchorY` 同步減；1～4px 的看不出來，沒動。備份同上資料夾（`GA_`／`SA_` 前綴）。


### G25. 換了新序列圖（畫布 256→512）之後，**影子跑到腳下很低的地方／太小**，重跑「計算影子錨點」也沒變
- **症狀**（2026-11-13，立繪統一重繪後的角色圖）：殭屍、望月者 attack、覓血者 attack、鍾馗 attack 等影子明顯在腳下方一截；毛殭 idle／walk 影子高低不一、走路時會浮動。
- **原因**：`ShadowAnchorTool` 的「只算新的」**只在幀數變了時才重算**。新圖常常幀數相同、只是畫布從 256 換成 512——表裡留著舊畫布算的 `AnchorY`（像素值），套在新畫布上就整個偏低、寬度也偏小。
- **解法**：工具改成讀 PNG 檔頭（IHDR）比對 `CanvasW/H`，**畫布尺寸變了也算「換過圖」**，auto 列重算、Note 寫「畫布換成新尺寸已重算」；manual 列不覆寫，只在 Console 警告。已過期的列這次用 Python 移植版（`tools/art/art_remake/tools/shadow_anchor.py`，演算法同 `ShadowAnchorMath`）重算；同一角色 idle／walk／attack 高低差明顯的（殭屍、毛殭）改 manual 拉齊 X／寬，Y 各自依腳底。
- **檢查習慣**：換角色圖後一定跑一次「計算影子錨點」，再看 `TempImage/ShadowAnchors/` 拼圖；手改過（manual）的角色換圖要自己回頭改。
### H1. 加了標題流程後，開場墜落動畫結束、進 MainScene 卻一片黑（沒有任何關卡被載入）
- **症狀**：接上「標題→存讀檔」流程後，新建遊戲會正常播開場漫畫＋墜落動畫，但墜落結束載入 MainScene 後**整個畫面全黑、無錯誤訊息**；改流程前墜落後會正常出現在 Main_Cave（地圖 11）。
- **原因**：`GameFlowBootstrap` 在開機（BeforeSceneLoad）把 `MapManager.SuppressAutoStart` 設 true，目的是讓標題畫面蓋在「空的 MainScene」上、不要一進場就自動進關卡。但這個**靜態旗標整場有效**——開場鏈播完由 `IntroFallController` 載入 MainScene 時，那個新的 MapManager 也被壓住，`autoStartLevel` 不會 `StartLevel("Main")`（Main 模組首圖＝Main_Cave 11）→ 沒有任何地圖被建 → 全黑。原本能進 Main_Cave 正是靠這條自動進關卡。
- **解法**：抑制只該作用在「開機當下的空 MainScene」，之後由各流程分支自己決定。`GameFlowManager` 在**新建＋播開場鏈**分支載入 Intro 場景前，把 `MapManager.SuppressAutoStart` 設回 **false**，交還給既有開場流程（Intro→MainScene 自動進 Main_Cave→過場到廣場）；**繼續 / 無開場直接進廣場**分支則維持 **true**、由流程明確 `GoToMap(廣場)`，避免和自動進 Main_Cave 打架。**通則：跨場景的「一次性抑制旗標」別設成整場有效，要在每個流程分支明確設定它的值。**

### H2. 新建角色進夢境：播完「最近，我常常做奇怪的夢」之後畫面一片黑、再也沒下一句
- **症狀**：新建角色 → 夢境開場，開頭那一句正常出現，按下一步之後**什麼都沒有、畫面全黑**，卡在那裡（實際上約兩分鐘後會自己恢復＝ `DramaTimeout` 保險絲）。Console **沒有任何紅字**，只有一行黃字 `[DreamTutorial] 等玩家換好外觀等了 15 秒還沒好，先往下播對話。`——那行就是唯一的線索。
- **原因**：**兩件事各自合理，湊在一起才爆**。
  1. `DreamTutorialFlow.WaitForPlayerReady` 用**一個** 15 秒上限同時等「地圖載完」和「玩家外觀換成該血統」。地圖載多久不是它能控制的——在編輯器裡剛丟進一批新素材時，第一次 Play 會邊玩邊跑 Asset Pipeline Refresh，載圖輕易超過 15 秒。超時後流程**照走**，於是在**載入頁還開著、地圖還在載**的時候就把開場對話播了出去。
  2. 地圖終於載完時會呼叫 `TriggerChain.Setup()`，而它會**清掉所有未結的對話完成回呼**（`_pendingDramaRegion` / `_pendingDramaAction`）。這對換圖來說是對的（上一張圖的鏈不該接到這張圖），但這次被清掉的正是 `PlayDrama` 註冊的那一個。
  結果：玩家按完那一句、`TalkPanel` 關閉、`NotifyDramaClosed()` 照常呼叫，但**已經沒有回呼可以叫**了 → `PlayDrama` 空等到 120 秒保險絲 → 這段期間黑幕（`ShowBlackout`）一直蓋著 ＝ 全黑。
- **解法**：三層都補（2026-09-22）。
  1. **分開計時**：`WaitForPlayerReady` 的 15 秒**只在「地圖已就緒」之後才累計**，地圖那段另給 `MapReadyTimeout = 90s` 的寬鬆硬保險絲。→ 一般情況下根本不會再在載圖期間播對話。
  2. **不要只靠單一格回呼**：`PlayDrama` 改成**同時**盯 `UIManager.IsOpen<TalkPanel/DramaPanel>()`，回呼與面板狀態誰先到都算數；順便補上「面板根本沒開起來就跳過」的路徑（以前 drama 找不到 id 時會空等滿 120 秒）。
  3. **不要靜默丟東西**：`TriggerChain.Setup` 清掉未結回呼時**印警告**。
- **通則**：
  - **「超時就照走」的保險絲，不能把不同性質的等待綁在同一個上限裡**——一個是外部載入（不可控、可以很久），一個是自家狀態切換（幾幀）。綁在一起＝慢的那個會逼快的那個提早放行，然後在「還沒準備好」的狀態下往下跑。
  - **只有一格的完成回呼（`_pendingDramaAction`）＝隨時可能被覆蓋或清空**。跨換圖、跨載入還要存活的流程，必須有第二個獨立訊號可以判定（這裡是面板自己的開關狀態）。
  - **全黑畫面 ＋ Console 沒紅字**，八成是「某個協程停在 `yield` 上、而黑幕是它負責撤的」。先找那支流程的保險絲常數，再反推它在等誰。

---

### G26. 新血統立繪在**血統轉換面板**或**對話框**裡位置／大小不對（只看得到一塊身體、頭頂被切、手腳露出對話框）——兩個面板排法不同，只驗一個
- **症狀**（2026-11-24～25，機偶暴君＝無臉巨大木頭機器人、寬版立繪）：① 轉換面板裡只看得到胸口一塊木頭、看不到臉；② 修過一次後，對話框裡煙囪被畫面頂端切掉、整隻像全身立牌，生氣／受傷兩張的腳和手從對話框邊外露出來。作者：「規格不是都訂好了嗎？為什麼沒辦法一次到位？」
- **原因**：規格（CHARACTER_ART_SPEC §2.0）是照**人形**訂的——頭頂線＝頭頂、眼線在下面一點、臉在中心線附近。① 原圖照「腳貼底、畫滿畫布高」交件，巨軀的臉在身體很上面、身寬 600px，轉換面板固定倍率放大後窄窗內只剩軀幹中段。② 第一次修只模擬了轉換面板、沒模擬對話框，又把面罩當眼睛對眼線 ⇒ 煙囪伸到頭頂線上 54px（畫面 ≈1032／1080），作者的寬螢幕在頭頂線附近以上就切掉了；也沒逐張檢查表情（大動作表情的手腳伸到中心線很外面）。
- ⚠ **2026-11-25 更正（見 G27）**：下面「解法」裡的『腰＝腰線』與 `SIDE_CUT_X`（淡掉框外的拳頭／腳）是錯的——「手腳不能露出對話框外」是 AI 自己歸納、標成作者規則，作者從沒定過；照它做的機偶暴君腳懸空、深淵狂徒缺一塊。現行做法見 G27 與 CHARACTER_ART_SPEC §2.0。
- **解法**：整組同一倍率縮放、**整個角色的最高點（煙囪頂）＝頭頂線、腰＝腰線**（倍率 0.80；第二次只縮到 0.65 ⇒ 對話框切在膝蓋，作者又退一次：「規格是到腰還是到腳踝？」——**規格是到腰**）；垂在身側、腰線以下又在中心線外側的拳頭淡掉（`tyrant_refit2.py` 的 `SIDE_CUT_X`）。並新增 **`tools/art/art_remake/tools/check_bloodline_portraits.py`**：一次產出「六表情×對話框左右＋轉換面板」總表並自動檢查（FAIL／WARN），流程寫進 BLOODLINE.md〈主角立繪驗證〉＝新血統必做步驟 4b。
- **通則**：主角立繪**兩個面板都模擬、六張都看、最後實機**；對話框要**切在腰**；非人形角色的「頭頂線」＝整隻的最高點（只有蒸汽、光效這類能淡出的例外）；工具只能抓位置數字，**臉在哪要人看**。

### G27. 寬版對話立繪「右下角缺一塊」／腳懸在半空——AI 自訂了「手腳不能露出對話框」的規則，把人縮小、把框外的腳淡掉
- **症狀**（2026-11-25，深淵狂徒＝寬版巨軀）：對話時右側立繪的右下角缺一塊（看得到背景，只剩半截淡掉的腿）。作者：「我從來沒有訂過『手腳不能露出對話框外』的規則……現在很多寬版的立繪都會跑到對話框外啊？」
- **原因**：① 修機偶暴君（G26）時，AI 把「生氣／受傷的腳和手從對話框邊露出來」當成問題、寫成「作者規則」，還做了 `SIDE_CUT_X`：腰線以下、中心線外側淡掉。② 同時為了讓「腰剛好對到腰線」把巨軀**縮小**，腳停在畫布 84% 高——框外看得到的下半身本來就會懸空，只是被淡掉遮住。③ 淡掉的切線（畫布 x 450）沒對準作者螢幕上的框邊，留下半截腿 ＝「缺一塊」。實際上現行 40 多組立繪裡天使、路西法、年、九尾天狐的翅膀／尾巴露在框外約 490px，框外露出一直是正常的。
- **解法**：深淵狂徒六張重排成「最高點＝頭頂線、**最低點＝畫布底**」（倍率 0.69→0.854、`--cx 630`），不切不淡——腳站在畫面底、對話框切在上腹。新工具 `tools/art/art_remake/tools/fit_talk_portrait.py` 取代每張手寫的 refit 腳本；`check_bloodline_portraits.py` 拿掉「露出框外」WARN，改成「**腳懸空**」FAIL（框外看得到下半身但最低點沒貼畫布底）、「長版碰到畫布左右邊」WARN、頂端改用作者螢幕可見頂 1041（橘線）。規格整節重寫：CHARACTER_ART_SPEC **§2.0**（窄版／寬版同一套：對齊線、畫面上看得到哪裡、作者螢幕、轉換面板窄窗、什麼時候用寬版）。機偶暴君同樣懸空（離底 169～263px），候選重排圖在 `TempImage/bloodline_Machinaborn/talk_v4/`（`--cx 600`），待作者決定。
- **通則**：
  - **不要把自己歸納的東西寫成「作者規則」**。文件裡標「作者定」的，必須有作者原話；AI 的推論要寫成「AI 判斷」。
  - 立繪規格要寫「畫面上實際看得到哪裡」（含作者螢幕 1780×931 的可見範圍），只給對齊線的話，每次都會在看不到的地方猜。
  - 全身立繪的最低點一定貼畫布底：框外看得到的下半身是畫面的一部分，縮小 = 懸空、切掉 = 缺角。

### G28. 扛著大武器的角色在遊戲裡**整隻人偏小**（比低一階的還小）——idle 第一幀把高過頭頂的武器算進身高
- **症狀**（2026-12-04，維達爾 BodyScale 1.3）：正式序列圖的 idle 把巨劍扛在肩上、劍身高過頭頂；換圖後量到 idle 第一幀可見高 169px，人本身（頭頂到腳）只有約 141px。
- **原因**：`PlayerAnimator.ResolveTiles` 用 **idle 第一幀的可見框高**換算整隻角色的顯示倍率（`tileSize = 目標高 ÷ 可見高`），可見框包含武器 ⇒ 人被縮成 141/169 ≈ 0.83 倍，BodyScale 1.3 實際只有約 1.08，比凡赫辛（1.2）還小。walk／attack 對齊 idle 體積、dead 沿用 idle 倍率，所以**全部動作一起變小**，各動作之間看不出不一致。
- **解法**：修資料不改程式——`BodyScale` 乘回去：想要的倍率 × 可見高 ÷ 人身高（維達爾 1.3 × 169/141 ＝ **1.56**）。量人身高就把 idle 第一幀放大加刻度尺看頭頂（`TempImage/bloodline_Hunterborn/seq/vidar_measure.jpg` 那種），或量 dead 第一幀（站姿、沒舉武器時）。
- **檢查習慣**：加新血統時看 idle 第一幀有沒有**東西高過頭頂**（扛在肩上的武器、舉起的法杖、翅膀尖、旗子）；有就照上面補 BodyScale。同理，維達爾的 attack 揮完劍尖低到腳底帶，影子錨點自動算會把劍當腳（AnchorX +16）——遮掉劍的範圍重算、該列標 `manual`。
- **通則**：程式「用可見框代表身體大小」的地方，可見框裡有不是身體的東西就會偏。G7 處理的是「同一角色各動作之間」，這條是「跨角色的絕對大小」，G7 的體積正規化管不到。

### G29. 攻擊時人**明顯變大**，把攻擊序列圖縮小也沒用——體積正規化把大武器算進去、而且正規化是比例
- **症狀**（2026-12-07，維達爾）：idle／walk 正常，一出手整個人大一圈。
- **原因**：`ResolveTiles` 把 attack 的體積尺度（全幀中位數 √(高×√面積)）對齊 idle（G7）。維達爾 idle 把巨劍扛在肩上、劍佔掉大片面積與高度（體積 119.9），attack 揮完劍尖落低、大部分幀體積 103.8 ⇒ 程式把攻擊放大 **1.155**；原圖攻擊的身體本來就跟 idle 差不多（0.97），放大後人大了約 12%。
  **縮圖檔沒用**：`attackTile = tile × idle體積 ÷ attack體積`，圖縮 s 倍、attack 體積也縮 s 倍，顯示大小一模一樣。
- **解法**：BloodlineTable 新欄 **`AttackScale`**（自動正規化之後再乘，留空＝1），維達爾填 `0.89`＝1/(0.97×1.155)。改 G7「刻意不加手填欄」的決定：自動量測被武器騙到時沒有別的出路（同 `AttackFrameRange` 的理由）。
- **2026-12-16 追記（走路版）**：太歲走路時比站著高 9%——idle 正面肉鞭張開、walk 側身肉鞭收起來，剪影窄、面積少 ⇒ walk 被放大 1.075 倍。同解法，表B 加第 44 欄 **`WalkScale`**（太歲 0.92）。剪影寬窄差很多的角色（肉鞭、翅膀、披風），walk 也要量。
- **通則**：「用比例自動對齊」的系統，改素材的絕對大小一定會被抵銷；要調只能動比例的另一邊（基準動作）或在比例之後加倍率。大武器同時影響 G28（絕對大小）與 G29（動作之間的比例）。

### G30. 攻擊時武器先飛出去、手才抬起來；改成「只播一段」又嫌動作急、雷射看起來粗糙——改成出手幀制（2026-12-07）
- **症狀**：按下左鍵的那一刻武器就飛出去，同時才開始播攻擊動畫；第 1 張手還垂著 ⇒ 武器先飛、手才抬（獵魔人填 `AttackFrameRange 1-25` 時作者回報）。
  舊的補救（G6／G9／G20）是程式從圖猜「起播幀」跳過起手、猜「結束幀」只播到出手後一格：每個血統只播 3～12 張、攻擊很急、雷射這類持續武器看起來粗糙；全血統 attack 1103 張裡 595 張（54%）永遠不播；猜錯的還要逐一手填 `AttackFrameRange`。
- **原因**：發射時機（按下當下）與動畫（從第 1 張播）互不相干，只能靠「跳過動畫前段」去湊，湊的規則又要從圖猜。
- **解法**：反過來讓**發射等動畫**——每個 attack 只設一個數字「出手幀」（表B `AttackReleaseFrame`），按下後第 1 張到出手幀壓縮在 `AttackWindupSeconds`（0.12 秒）內播完、**那一刻才發射**；按住停在出手幀；放開播到最後一張；**多餘的幀直接砍圖**、不設結束幀。細則見 [ACTORS_AND_COMBAT.md](ACTORS_AND_COMBAT.md)〈攻擊動畫怎麼播〉。2026-12-07 全血統填好出手幀、22 組砍掉第二拳等多餘動作（225 張，備份在 `TempImage/attack_fire_frame/backup_original_20261207/`）。
- **取捨**：每次按下的第一發多 0.12 秒延遲（走路中不等）；冷卻長的武器按住時手會定格整段冷卻。換來：動作完整、時機對、每個血統只要填一個數字、不再有「程式猜錯」這類問題。
- **踩到的細節**：① 舉手由 PlayerController 推進、不讓 PlayerAnimator 自己計時——兩邊各計一次會差一兩幀，手到了武器還沒出去。② 畫面在播走路時擺出手姿勢會把走路動畫打回第 0 張，所以走路中只記「按著」、停下來再從出手幀接上。③ 砍圖會改 attack 的體積中位數（G29 那條比例），砍完要量；這次只有旱魃偏 3.8%（補 `AttackScale` 1.04）。④ 砍圖後尼德霍格的影子錨點 auto 重算被尾巴騙到（−34.5），改 manual 對齊 idle／walk。
- **通則**：「發射時機」與「動畫」要綁同一個時間點時，讓**一方等另一方**，不要靠裁動畫去湊；需要逐素材設定的數字，**手填一個明確的值**比「從圖猜＋猜錯再手填覆寫」單純（不會有隱性規則，見設計原則）。

### G31. 攻擊放開回到 idle，角色**往面向那邊前進一小段**（往右打就往右跳、往左打就往左跳）——attack 序列圖的人物畫在畫布不同的水平位置
- **症狀**（2026-12-08，伊邪那美）：面向右攻擊、放開回 idle，人往右挪一點；面向左就往左挪。走路沒有。
- **原因**：所有動作的 sprite 水平 pivot 都是畫布中心（只有 Y 方向有腳底錨點，G24），**程式沒有把各動作的身體水平對齊**。伊邪那美的 attack 是 AutoSprite 另一張大圖做的（人物畫大 1.4 倍、位置偏左），體積正規化把大小縮回來了，但「人在畫布哪裡」沒人管：換算成 idle 像素，attack 的頭與腳都比 idle 偏後約 7.7px（≈0.06 身高）。攻擊時整個人往後縮、回 idle 跳回來，翻面時方向跟著翻，所以永遠是「往面向那邊前進」。
- **解法**：**修素材，不改程式**。量 idle 第一幀與 attack 第一幀的頭（可見框上 20%）與腳底帶（下 10%）的水平中心，attack 的值乘上體積正規化倍率（attack 原圖像素 → idle 像素）後跟 idle 比，差多少就把 attack 整組整數平移（伊邪那美：右移 11px＝7.7 ÷ 0.721），不重取樣；影子錨點 attack 列跟著重算（AnchorX −12 → −1）。原圖備份 `TempImage/bloodline_Yomiborn/backup_attack_shift_20261208/`。工具：`tools/art/art_remake/tools/hcenter.py <SpriteFolder>`（印各動作頭／腳的水平位置，已換算成 idle 像素）。
- **檢查習慣**：加新血統時跑一次 hcenter，**頭與腳兩個值同方向都偏**才是這個問題（只有腳偏通常是攻擊站姿兩腳張開，不用修）；偏超過約 0.03 身高（idle 130px 高時約 4px）就平移。2026-12-08 順便掃了全血統，神諭者（110）attack 第一幀頭／腳也同方向偏後（約 0.12／0.23 身高），未處理、待作者確認。
- **通則**：同一角色的各動作如果不是從同一張圖做的（換過某一組、或 AutoSprite 某動作另外生），大小（G7）、腳底高度（G24）、**水平位置（本條）**三件事都要對一次。

### G32. 從 idle 接進另一組動作時「瞬間縮小一下」——用可見框高度對齊不夠，交叉過渡又用了「疊上去」的合成
- **症狀**（2026-12-16，太歲蟄伏第一版）：站 5 秒後，蟄伏一開始角色像是突然縮小一點，接著才開始播。
- **原因**（兩個疊在一起）：① 變身圖是 AutoSprite 另一張合圖、人畫得比 idle **瘦**（肉鞭收得窄），按「可見框高度相等」縮放，身體實際小約 2.3%。② 開頭 3 張交叉過渡用的是「舊圖淡出＋新圖疊上去」的 alpha 合成，**剪影是兩張的聯集**、比 idle 還胖；過渡一結束接回純變身圖，面積一口氣少 14%＝眼睛看到的「縮一下」。
- **解法**：縮放改用**身體比對**（idle 第 1 格與變身第 1 格，取可見框中段 40% 寬帶，掃比例＋位移找 RGB 差最小，`TempImage/bloodline_Fleshborn/trans/fitscale.py`：0.350 → 0.358）；過渡改成**線性混合**（預乘色與 alpha 都按比例內插，剪影逐格從 idle 收到新圖），而且**攤在新動作開頭人還沒動的那幾格上**、不另外插格（太歲：變身前 5 格）。驗證用 **alpha 加總的面積**（不是 alpha>10 的像素數——後者會把半透明殘影算成實心），逐格要平滑：太歲 7402 → 7309 → … → 7241，沒有跳。
- **試過不好的**：攤到 8 格（新動作已經在張肉鞭，兩層殘影明顯）；OpenCV 光流形變（比線性混合更糊）。
- **通則**：任何「從 idle 接進來」的動作（蟄伏、未來的施法／表情動作）都要量接縫兩格的 alpha 面積；交叉過渡一律用線性混合，不要用 over 合成。

## I. 開發環境 / 工具（Cowork Claude App 橋接器）

> 這節不是遊戲程式的坑，是用 Claude 桌面 App 的 Cowork 開發時、「AI 讀寫本機專案檔」用的橋接器踩到的坑。

### I1. Claude App 橋接器一直失敗 / 看不到專案目錄 / 檔案寫不回硬碟（元凶是 VPN）
- **症狀**：用 Claude 桌面 App 的 Cowork，資料夾明明還連著，AI 卻一直回報「device not connected / 橋接器失敗」——讀不到專案目錄、`device_commit_files` 寫不回本機，所以 `git status` 看不到任何變動（AI 說改好了、硬碟上卻沒東西）。重開 App 偶爾好一下又壞。
- **原因**：**電腦開著 VPN**。實際情境：早上在家待命開了 VPN，之後沒關就帶著同一台（裝著 Claude App 的）電腦回公司接不同網路 → VPN 改了對外網路路徑，Claude App 與雲端 session 之間的橋接連線就一直建立不起來或中途斷掉。**與資料夾有沒有連、Unity、專案程式全都無關。**
- **解法**：**把 VPN 關掉**。實測：一關 VPN，橋接器立刻恢復、AI 讀得到目錄也寫得回檔。若關了還沒好，再重開 Claude App 讓它重連；仍不行就**開一個新對話**（新 session 會綁到當下活著的橋接器，舊對話可能還綁在斷掉的橋接器上），或請 AI 把改好的檔打包成 zip 由你自己 `unzip -o` 覆蓋（不靠橋接也能落地）。
- **通則**：Cowork 橋接器忽然「連不上 / 寫不回」時，**先查網路層變動**（VPN、切換 Wi-Fi/網段、Proxy、公司防火牆）——這類最容易被忽略、卻最常是真兇；其次才是重連 App 或換新對話重綁。（2026-07-09 記）

### I2. 按 Play 進 Play 模式等很久（Domain Reload）＋ 關掉後的 static 殘留保險
- **症狀**：遊戲專案每次按 Play 到真正跑起來要等很久（連只顯示標題也慢），開發很痛苦。
- **原因**：`EditorSettings` 的 **Enter Play Mode Options 沒開**（`m_EnterPlayModeOptionsEnabled: 0`），每次進 Play 都做完整的 **Domain Reload（重載所有腳本組件）＋ Scene Reload**；腳本量一大就明顯慢。
- **解法**：開 **Edit → Project Settings → Editor → Enter Play Mode Settings**（＝把 `m_EnterPlayModeOptionsEnabled` 設 1；選項 `3` = Domain/Scene reload 都停用）→ 進 Play 幾乎瞬間。改過腳本那次仍要重新編譯＋載入，無法避免；沒改程式的 Play 才會秒進。
- **代價與保險（重要）**：關掉 Domain Reload 後 **C# `static` 不會每次 Play 自動歸零**，上一輪殘留會讓「**第二次以後的 Play**」行為異常——最典型是 **static 事件累積訂閱者**（`TriggerChain.OnTriggerFired` → 重複觸發／呼叫到已銷毀物件）與**抑制旗標殘留**（`MapManager.SuppressAutoStart` 沒被重設 → dev 直接進關卡時全黑）。已加 `Assets/Scripts/PlayModeStaticReset.cs`（`[RuntimeInitializeOnLoadMethod(SubsystemRegistration)]`，每次進 Play 最早期統一重置這些 static，並呼叫 `TriggerChain.ResetForPlayMode()` 清集合/事件、`FlagRegistry.Reload()` 清快取）。**之後若又踩到「第二次 Play 才出現」的殘留，把該類別的 static 加進 `PlayModeStaticReset` 清即可。** UnityEngine.Object 的 static 快取（程序生成 sprite 等）靠既有 `if (x==null) x=Build()` 會自動重建（Unity 對已銷毀物件 `==null` 回 true），不必處理。
- **附帶**（⚠ 2026-12-08 已移除，載入頁不再有停留秒數，見 **E51**）：`MapManager` 加 `DevLoadingHoldSecondsOverride`，`DevQuickStart` 在編輯器測試時把載入頁停留秒數設 0（build 沒那支腳本，維持正式秒數讓玩家看載入圖）。（2026-07-09 記）

### I3. 關掉 Domain Reload 後「第二次以後的 Play」角色/怪物只剩影子、劇情圖空白
- **症狀**：開了 Enter Play Mode Options（見 I2）後，**第一次 Play 正常；第二次進同一關，角色本體不見、只剩腳下影子，還能移動**（怪物同理；劇情大圖／對話立繪也可能變空白）。
- **原因**：走「執行期從 StreamingAssets 載入 Texture/Sprite」的**懶漢單例**（`PlayerSpriteLibrary`／`MonsterSpriteLibrary`／`DramaDatabase`／`DramaTalkDatabase`）把載好的 `Sprite[]` 快取在 static 字典，回傳時只查字典、**不檢查 sprite 是否已被銷毀**。關掉 Domain Reload 後，第一次 Play 結束時那些 runtime texture 被 Unity 銷毀，但單例＋快取還在 → 第二次 Play 回傳「已銷毀的 sprite」→ 貼到 `SpriteRenderer` 就是空的。影子還在是因為 `BlobShadow` 是程序生成、用 `if(x==null)重建` 會自動復原（`==null` 對已銷毀物件回 true）。**任何「static 快取 runtime 載入的 UnityEngine.Object、又不做 `==null` 檢查」都會犯這個雷**。
- **解法**：給這四個單例各加 `ResetForPlayMode()`（`_instance = null`，下次存取重載乾淨的圖），由 `Assets/Scripts/PlayModeStaticReset.cs` 在每次進 Play 呼叫。用 `Resources.Load` 的（背包 icon 等）不受影響——那是資產、不會被銷毀。**通則**：關掉 Domain Reload 後，凡是 static 快取「runtime 生成／載入的 sprite／texture／material」的類別，都要在 `PlayModeStaticReset` 丟掉重建。（2026-07-09 記）

### I4. 「Sync Map Assets」沒把 `flags.json` 帶進遊戲 → 旗標範圍變更（如改成關卡單次）在遊戲端沒生效
- **症狀**：在編輯器旗標管理器把某旗標改了範圍（例 `killedFamily` 周目 → 關卡單次）並「儲存」，也跑了 `Project Tools → Sync Map Assets`，但**遊戲行為沒變**——`killedFamily` 依舊被當周目、讀到上次寫進存檔的舊 `true`（明明這趟沒殺家人卻被判成有）。
- **原因**：`MapAssetSyncTool.SyncMapAssets`（＝「Sync Map Assets」選單，也對應 `Tools/sync_assets.sh`）**只**同步地圖 `.dipanmap` 與美術素材（Environment/Tiles/Background/Drama/Talk）＋生 catalog，**從來沒有複製 `flags.json`**。編輯器把 `flags.json` 存在 `DipanProj_MapEditor/flags.json`（專案根），遊戲端 `FlagRegistry` 讀的是 `DipanProj_Main/Assets/StreamingAssets/MapAssets/flags.json`——兩者沒有任何同步橋接，所以遊戲那份一直停在最早手動放的舊版（只有 `hallGateOpen`）。旗標查不到＝`IsLevel`/`IsLife` 都回 false ＝退回預設「周目」→ 去讀存檔 → 讀到殘留值。（文件曾寫「同步會帶 flags.json」，與實作不符。）
- **解法**：`MapAssetSyncTool` 加一步 `PullFlagsFromEditor`——把 `DipanProj_MapEditor/flags.json` 複製進 `StreamingAssets/MapAssets/flags.json`（放在拉地圖之後）。之後每次 Sync 都會帶過去。修完**重跑一次 Sync Map Assets** 才會把目前的 flags.json 推進遊戲。註：關卡單次旗標一旦生效，遊戲只讀記憶體、**不再讀存檔**，所以之前殘留在 `progress.flags` 的舊 `true` 會被無視（無害死資料，不必洗存檔；除非日後又把該旗標改回周目才會被翻出來）。（2026-07-09 記）

### I5. 關掉 Domain Reload 後「第二次以後的 Play」頭上傷害數字不再出現
- **症狀**：開了 Enter Play Mode Options（見 I2）後，怪物／角色被打時**頭上的浮動傷害數字消失了**——之前明明會跳。第一次 Play（或改過腳本、觸發重編譯的那次）正常，第二次以後就不出現；戰鬥、扣血、擊中特效都正常，唯獨數字沒了。
- **原因**：`DamageNumberManager` 是**懶漢單例＋ `_quitting` 守衛**：`Instance` 取用時 `if (_quitting) return null;` 擺在「建立 GameObject」之前，而 `_quitting` 只在 `Awake` 裡被設回 false。編輯器**停止 Play 時 `OnApplicationQuit` 會把 `_quitting` 設成 true**。以前每次 Play 都有 Domain Reload 把 static 歸零所以沒事；關掉之後 `_quitting = true` 殘留到下一次 Play → `Show()` 取 `Instance` 被守衛擋成 null → 直接 return、不生數字。而且因為物件從沒被建立，`Awake` 也沒機會把 `_quitting` 設回 false ＝**死結**。（與 I3 同源＝關 Domain Reload 後的 static 殘留，但這裡卡的是「阻止建立」的旗標而非銷毀的 sprite；`VfxManager` 沒有 `_quitting` 守衛、走 `if(null)重建` 自癒，故擊中特效不受影響——只有傷害數字中招。）
- **解法**：給 `DamageNumberManager` 加 `public static void ResetForPlayMode() { _quitting = false; _instance = null; }`，並在 `Assets/Scripts/PlayModeStaticReset.cs` 每次進 Play 時呼叫（放在其他 `ResetForPlayMode` 旁）。**通則同 I2/I3**：關掉 Domain Reload 後，凡是「用 static 旗標擋住單例建立／或 static 快取 runtime 物件」的類別，都要在 `PlayModeStaticReset` 歸零。打包版每次都是全新程序、本來就乾淨，這段是無害 no-op。（2026-07-09 記）

### I6. Console 跳 `FMOD failed to switch back to normal output ... Cannot call this command after System::init.`（可忽略）
- **症狀**：編輯器 Console 出現一則紅字 `FMOD failed to switch back to normal output … : "Cannot call this command after System::init. " (32)`，戰鬥／畫面／遊戲邏輯全部正常。
- **原因**：這是 **Unity 引擎內建音訊層（底層用 FMOD 驅動 AudioManager）** 的警告，**不是專案程式碼**（本專案目前還沒有音訊系統，這不是遊戲音效）。Unity 想把音訊輸出「切回預設裝置」但 FMOD 已經 `init` 過、不能再切，就印這行。常見觸發＝**音訊輸出裝置變動**：藍牙耳機連/斷、HDMI 螢幕的音訊通道斷開重連、切換遠端桌面、進出 Play 模式時系統音訊焦點跳動。本機走遠端／ATEN 4K HDMI（見 E1），HDMI/遠端桌面的音訊裝置最容易在進 Play 或視窗切換時被系統重新指派而命中此情境。
- **解法**：**可忽略**——單次警告、不會 crash、不影響執行與打包，正式 build 一般不出現。嫌煩按 Console `Clear`；真的常跳就重開一次 Unity、或確認接的音訊輸出裝置穩定不要中途斷。**與角色/怪物/動畫程式無關**（能進 Play 看到它就代表腳本已正常編譯）。（2026-07-13 記）

### I7. 資料表從 `Resources/Data` 搬到 `Assets/Data` 後，字串／特效表變空（`[lang:id]`、睜眼趴地失效、馬賽克秒數讀不到）
- **症狀**：把數個 CSV 從 `Assets/Resources/Data` 移到 `Assets/Data`（統一存放位置）後，明明檔案還在、內容也對，遊戲端卻讀不到——語言字串全變 `[lang:1001]` 這種占位、睜眼特效後玩家不趴地起身、`ScreenFxTable` 整張讀不到。
- **原因**：**兩件事疊在一起**。(a) `Assets/Data` 底下的 CSV **不在 `Resources/`、不會被 `Resources.Load` 找到**，也不會自動打進 build——非 Resources 資產要「有人在場景裡拿著它的序列化參照」才進得了 build。本專案的作法是每張表配一個 **provider MonoBehaviour**（`ItemTableProvider`／`LanguageTableProvider`／`ScreenFxTableProvider`／`SceneFxTableProvider`…）掛在 `MainScene`、Inspector 拖進對應 `TextAsset`，各表 `LoadXxx` 改成**先找 provider、找不到才退回 `Resources.Load`**。搬了表卻**沒把 provider 掛上場景/沒拖 TextAsset**，表就是空的。(b) 就算 provider 後來接好了，**關掉 Domain Reload（見 I2）** 會讓 static 快取殘留——若曾在 provider 接好前 Play 過一次，那張表的 static 已快取成**空**，之後接好也不重載，字串照樣是 `[lang:id]`。
- **解法**：(a) 每張搬到 `Assets/Data` 的表，都要有對應 provider 掛在 `MainScene` 且 TextAsset 已拖進去（漏了就整張空）。(b) 給這些表加 `ResetForPlayMode()`（把 static `_rows`/單例設 null，下次存取重讀），並在 `Assets/Scripts/PlayModeStaticReset.cs` 統一呼叫——目前已納入 `Language` / `SceneFxTable` / `ScreenFxTable`。**通則同 I2/I3/I5**：關掉 Domain Reload 後，凡是 static 快取「provider 載入的資料表」的類別，都要在 `PlayModeStaticReset` 清掉；接好 provider 後**務必重編譯＋重新 Play 一次**讓 `ResetForPlayMode` 生效，別拿殘留空表除錯。（2026-07-22 記）

### I8. 關掉 Domain Reload 後「第二次以後的 Play」某組序列圖整組不見／變白塊（陣列型 static 快取）
- **症狀**：第一次按 Play 一切正常；**停止後再按第二次 Play**，某個用「一組序列圖」畫出來的東西整組消失或變白塊（實例：九霄雷獄的分段落雷柱 `SegmentedLightningColumn`）。Console 不一定報錯，也可能在取 `sprite.bounds` 時才丟 NullReference／MissingReference。單張圖的快取則不會有這問題。
- **原因**：與 I3／I5／I7 同一條線（關掉 Domain Reload 讓 static 殘留），但**多了一個容易漏掉的轉折**。`PlayModeStaticReset.cs` 的既有慣例是「UnityEngine.Object 的 static 快取靠 `if (x == null) x = Load()` 會自動重建」——因為 Unity 對**已銷毀物件**的 `== null` 回 true。**但這條慣例對「陣列／集合型」的快取不成立**：停止 Play 被銷毀的是**容器裡的元素**，而容器本身（`Sprite[]`、`List<Sprite>`、`Dictionary<_, Sprite>`）是**純 C# 物件、永遠不會變 null** → `if (arr == null)` 不會通過 → 快取不重載 → 第二次 Play 拿到一整包已銷毀的 Sprite。
  - 附帶的第二個坑：若 `Load()` 是「先 `new Sprite[n]` 再逐格 `Resources.Load` 填」的寫法，**素材真的缺失時它仍回傳非 null 陣列**，所以連 `arr == null || arr.Length == 0` 這種守衛也攔不到「陣列在、元素全 null」，那句本來要擋下來的警告永遠不會執行，直接一路走到取 `bounds` 時炸掉。
- **解法**：**判「元素還活著沒」，不要只判容器**。兩種寫法擇一：
  - (a) 在該類別自己判，並且**守衛也要用同一個判斷**（順便修掉上面那個攔不到的問題）：
    ```csharp
    static bool IsStale(Sprite[] arr) => arr == null || arr.Length == 0 || arr[0] == null;
    // 載入
    if (IsStale(_start)) _start = Load(StartPath, 2);
    // 守衛（別再寫 _start == null || _start.Length == 0，攔不到全 null 的情況）
    if (camera == null || IsStale(_start) || IsStale(_loop)) { Debug.LogWarning("素材未完整載入"); return; }
    ```
  - (b) 在 `PlayModeStaticReset.cs` 明確把該 static 設回 null。
- **通則（新增任何快取前先看這條）**：**凡是「陣列／集合型的 UnityEngine.Object static 快取」，都不適用 `== null` 自動重建，必須照上面兩種之一處理。** 單一物件的快取（`static Sprite _x`、`static Material _m`）則安全，維持原慣例即可。`PlayModeStaticReset.cs` 的檔頭註解已寫入這條規則。（2026-07-27 記；當時全專案只有 `SegmentedLightningColumn` 一處是陣列型，已修）

### I9. `.git/index.lock` 一直冒出來，每次要下 git 指令前都得先手動刪（AI 在橋接器裡跑 git 造成）
- **症狀**：自己要 `git add` / `git commit` 時被擋，說有另一個 git 程序在跑；去看發現 `.git/index.lock` 又在了。刪掉沒多久又出現，跟 AI 協作的那幾天特別頻繁。
- **原因**：**兩件事相乘**。
  1. **`git status` / `git diff` 不是純唯讀**——它們會順手 refresh index（更新每個檔案的 stat 快取好加速下次比對），為此必須先建立 `.git/index.lock`，用完再 unlink。
  2. **Cowork 橋接器的檔案系統不允許刪除任何檔案**（`rm` / `mv` / `unlink` 一律 `Operation not permitted`，`.git/` 底下也一樣）。
  → git 建了 lock、用完想刪、被拒絕 → **lock 永遠留在原地**，之後任何 git 寫入操作都被它擋住。
  AI 端會看到 `warning: unable to unlink '.../.git/index.lock': Operation not permitted`——**看到這行就代表已經把 lock 留給使用者了**。
  而且 **AI 自己清不掉**（`rm` 和 `mv` 都被拒），只能請使用者手動刪。
- **解法**：**透過橋接器跑的所有 git 一律加 `--no-optional-locks`**（git 專為這種唯讀查詢設計的旗標：不要為了優化去拿鎖）。實測對照：

  | 指令 | 會不會留下 lock |
  |---|---|
  | `git --no-optional-locks status --short` | ✅ 不會 |
  | `git --no-optional-locks diff` / `diff --stat` / `diff --numstat` | ✅ 不會 |
  | `git log` / `git show <ref>:<path>`（純讀 object，不碰 index） | ✅ 不會 |
  | `git status`（不加旗標） | ❌ **會** |
  | `git diff`（不加旗標） | ❌ **會** |

  等效寫法：`GIT_OPTIONAL_LOCKS=0 git status`。
- **通則**：**在橋接器（device_bash）裡把 git 當成「唯讀查詢工具」時，一律帶 `--no-optional-locks`。** 要跟 HEAD 對照舊版內容，用 `git show HEAD:<path>` 讀 object 就好，不必碰 index。已經卡住時只能請使用者手動 `rm .git/index.lock`——AI 在橋接器裡沒有刪檔權限。（2026-07-27 記；此前 AI 每改一批檔案就跑一次 `git status` 驗證，因而反覆製造這個檔案）

### I10. AI 改完 C# 之後 Unity 一開就整排 `CS0103: The name '_xxx' does not exist`（整段刪除時把相鄰的欄位宣告一起刪掉了）
- **症狀**:AI 說「改好了」，但 Unity 一編譯冒出一整排 `CS0103: The name '_highlight' does not exist in the current context`,而且集中在**同一個檔案的好幾行**。2026-09-14 把 tooltip 抽成共用元件時就是這樣:`StoragePanel` 的 8 處 `_highlight` 全部炸掉。
- **原因**:AI 在這個環境裡**沒有 C# 編譯器可用**(Cowork 容器沒有 Unity、也沒有 mono/dotnet),所以改大段程式時是用「找到起始行、找到結束行、整段換掉」的方式做的。而**欄位宣告常常是好幾個擠在一起的**:

  ```csharp
  const float TooltipWidth = 460f;
  RectTransform _highlight;   // ← 和 tooltip 無關，只是剛好排在中間
  RectTransform _tooltip;
  Text _tipName, _tipStats, _tipLore;
  ```

  「從 `TooltipWidth` 刪到 `_tipName` 那行」看起來很合理,卻順手帶走了中間那個**與這次改動無關的欄位**。括號平衡檢查、關鍵字殘留檢查(`grep _tooltip` 回 0)**全都會過**——被刪掉的東西不會留下痕跡,這正是這個錯誤難自己發現的原因。
- **解法**:刪完整段之後,**一定要跑一次「用到但沒宣告」的檢查**,不要只檢查括號與殘留字串。沒有編譯器也做得到——用正規表示式把檔案裡所有 `_xxx` 的**使用**與**宣告**各收一份、相減:

  ```bash
  # 收集使用：(?<![\w.])(_\w+)        收集宣告：型別 _name ;/=/,  ＋ var/out/參數
  # 兩者相減，剩下的就是「用到但沒宣告」的嫌疑名單
  ```

  實作見 2026-09-14 那次的做法(腳本留在對話裡,十幾行 python)。**另一條更根本的預防**:整段刪除前先把要刪的範圍印出來看一眼,確認裡面**只有這次要動的東西**;欄位區尤其危險,它是「一堆不相干的宣告排在一起」的地方。
- **順帶**:`git --no-optional-locks diff` 裡把 `^-        (RectTransform|Text|Image|const|readonly|...)` 這類**被刪掉的宣告行**濾出來看,也能一眼抓到誤刪(這次就是這樣確認另外兩個檔案沒事的)。

### I11. 這個環境沒有 Unity／C# 編譯器：改大量 C# 時怎麼自我檢查（以及「在作者電腦裝套件」會被擋）
- **症狀**：AI 改了二十幾個 C# 檔，自己沒辦法編譯；想在作者電腦（`device_bash` 那台）裝檢查工具，被自動核准擋下（`[Undermining Oversight]`）；連 NuGet／dot.net 都 403。（2026-11-17 裝備體系第①階段）
- **原因**：①`device_bash` 是作者電腦上的 **Linux VM**，不是 macOS——跑不了 Unity、也跑不了 Mac 版 mono；Unity 的參考 dll 在 `/Applications/Unity/...`，不在連線資料夾。②雲端容器與 VM 的網路白名單只放行 pypi／npm 這類套件庫，dotnet、mono 都拿不到。③**在作者的機器安裝 AI 帶進去的二進位套件，本來就該作者點頭**，自動核准擋下是對的——**不要繞**。
- **解法**（四件套，全部在雲端容器做）：
  1. 容器 `pip install tree-sitter tree-sitter-c-sharp`；在 VM 上 `tar czf TempImage/<任務>/src.tgz --exclude='*.meta' <Scripts…>` → `device_stage_files` → 容器解開。
  2. **全專案語法**：每個 `.cs` 的 `root_node.has_error`。
  3. **改動行的「用到但沒宣告」**：收集全專案宣告名稱（類別／方法／欄位／屬性／參數／區域變數／`out var`），只抽「改動過的行」的識別字去比，剩下的人工看（通常只剩 Unity／BCL 名稱與前處理指令）。比 I10 的正規表示式準。
  4. **資料一致性與行為等價**：表頭欄名 vs `WeaponModeSpec` 欄位定義、效果表 vs 程式對應表；資料遷移另寫一支獨立腳本「舊表用舊規則算、新表用新規則算」逐筆比最終數值。
  - 寫回前先比對作者電腦上那些檔的 md5 跟當初快照一致，避免蓋掉作者這段時間的修改。
- **限制**：型別錯誤（呼叫不存在的成員、型別不符）tree-sitter 抓不到，**仍要作者開 Unity 看 Console**——交付時要明講。
- **通則**：沒有編譯器時用「語法＋改動行識別字＋資料一致性＋行為等價比對」四件套；**不在作者電腦安裝 AI 帶入的套件**。

### I12. 其實可以真的編譯：容器 apt 裝 .NET 8 SDK ＋ 作者複製 Unity 的 Managed 資料夾（2026-11-18）
- **症狀**：I11 的四件套抓不到型別錯誤；想讀作者電腦的 `/Applications/Unity/Hub/Editor/<版本>/Unity.app/Contents/Managed`，`device_request_folder_access` 被自動核准擋下（`[Cowork Folder Access]`，沒有跳授權）。
- **原因**：Unity 安裝資料夾不在連線範圍，AI 主動申請系統資料夾會被擋；但雲端容器的 **apt（archive.ubuntu.com）是通的**——NuGet 不通，`apt-get install dotnet-sdk-8.0 mono-devel` 卻可以。
- **解法**：
  1. 請作者在終端機跑一行 `cp -R /Applications/Unity/Hub/Editor/2022.3.62f3/Unity.app/Contents/Managed ~/Downloads/UnityManaged_2022.3.62f3`（`~/Downloads` 是已連線資料夾）。
  2. VM 上把 Managed 的 dll（不要 pdb／xml）、兩個專案 `Library/ScriptAssemblies/*.dll`（套件已編好的 dll）、Newtonsoft（`Library/PackageCache/com.unity.nuget.newtonsoft-json@*/Runtime/`）、全部 `.cs` 打成一包 → stage 進容器。
  3. 容器 `apt-get install -y dotnet-sdk-8.0 mono-devel`，用 `dotnet <sdk>/Roslyn/bincore/csc.dll -nostdlib -noconfig -langversion:9`，參考 mono 的 `4.7.1-api`（mscorlib／System／System.Core／Facades/netstandard）＋ `UnityEngine/UnityEngine.*Module.dll` ＋ `UnityEngine/UnityEditor.*Module.dll`（⚠ **不要同時參考根目錄的 `UnityEditor.dll`**，會跟 CoreModule 撞成 CS0433）。
  4. 依 asmdef 依賴順序逐個編：套件 → Assembly-CSharp（帶 `UNITY_EDITOR` 一次、不帶一次模擬打包）→ Assembly-CSharp-Editor。
  - 指令範本見 [DIPAN_VFX.md](DIPAN_VFX.md) §7。這次 DipanVfx、Ballistics、主遊戲、地圖編輯器（含兩邊 Editor）全部 0 錯誤。
- **通則**：**能真編譯就真編譯**；四件套（I11）留給拿不到 Unity dll 的時候。
- **2026-11-18 補（打包原始碼的坑）**：打包時用 `find … | grep -v Library` 排除 Unity 的 `Library/` 資料夾，會**連檔名含 Library 的原始碼一起排掉**（地圖編輯器 `EffectLibrary.cs`），編譯就報「找不到 EffectLibrary」。要寫 `grep -v "/Library/"`。
  **`device_commit_files` 對同一個 stagedPath 第二次上傳會送舊內容**（2026-11-18 晚：改過 `/mnt/user-data/outputs/X.cs` 再 commit，裝置上還是第一版、回報卻是 written）。改檔後要嘛換一個新檔名再 commit，要嘛直接在 device_bash 裡改；commit 完用 `md5sum` 兩邊對一次。
  地圖編輯器沒有自己的 `Library/ScriptAssemblies`：借主專案的套件 dll＋Newtonsoft，再加 `-r:DipanVfx.Runtime.dll`（它 `file:` 引用 DipanVfx 套件）就能編過。
- **2026-12-11 補**：容器重開後 mono 沒了也不必裝——**.NET 8 SDK 自己的參考包 `packs/Microsoft.NETCore.App.Ref/*/ref/net8.0/*.dll`**（裡面有 `mscorlib`／`netstandard` 轉送組件）可以取代 mono 的 `4.7.1-api`，Unity dll 的型別一樣對得上，七個組件 0 錯誤。⚠ Managed 根目錄的 **`UnityEngine.dll` 也不能跟 `UnityEngine/UnityEngine.*Module.dll` 一起參考**（同 `UnityEditor.dll`，整包＋拆模組會撞成上百個 CS0433）。Newtonsoft 仍要從 `Library/PackageCache` 另外帶（不在 ScriptAssemblies）。編譯腳本留在 `TempImage/bloodsphere_work/build.sh`。

---

## J. 螢幕特效 / 進場過場 (Screen FX)

### E21. 給黑色地上物補光，燈開再大它還是黑的（亮的全是旁邊的地板）
- **症狀**：想讓暗場景裡的近黑書櫃「看得清結構」，在它上面擺一盞獨立光源。半徑/亮度越開越大，書櫃本身幾乎沒變亮，反而整圈地板、甚至半個房間被抬亮，黑重感全失。
- **原因**：這套照明是**乘法還原、不是加光**——shader 是 `col.rgb *= lerp(壓暗值, 1, v)`，把「被氛圍壓暗的畫面」還原回素材原亮度。素材原本就近黑（原亮度 ≈ 0.05），還原到滿也還是 0.05 × 1 ＝近黑；而地板素材原亮度高，一還原就整片亮起來。所以燈的提亮效果永遠落在「原本就亮的東西」上，跟你想照亮的黑素材無關。與 J4 是同一族問題（乘法效果需要底子本來有亮度）。
- **解法**：兩條，看目標選：
  1. **光暈托剪影**（便宜，多數情況夠用）：接受黑素材就是黑的，把光源調小調弱（書櫃實例：半徑 1.8、亮度 0.3、放櫃體中央偏上），讓提亮圈只在物件邊緣漏出一圈光暈——亮地板托黑剪影，結構靠輪廓讀，黑重感保留。
  2. **素材端提亮**（治本）：把該素材重產一版整體明度提一階的（照 [art_direction/SCENE_PROP_GUIDELINE.md](art_direction/SCENE_PROP_GUIDELINE.md) §11 單件風格替換鐵則：只動明度、尺寸結構全鎖），讓它有「可被還原」的亮度。
- **順帶**：擺補光用「照明」分頁的**獨立光源**（純光點、無碰撞）；擺「帶燈的地上物」（火把 prop）會有擋路碰撞，把走道堵住（2026-08-28 實際踩到：書櫃補光第一次用地上物擺，玩家被卡住）。

### J1. 改 `ScreenFxTable.csv` 的 `DurationSeconds` 完全沒反應（被呼叫端的時間 override 蓋掉）
- **症狀**：某螢幕特效（如 id 3「馬賽克清晰」）想調播放時長，改 `ScreenFxTable.csv` 的 `DurationSeconds` 不管填多少都沒用；懷疑「沒吃這個欄位」或「cache 沒清」。
- **原因**：**都不是**——程式路徑完全正確。`ScreenFxTable.csv` 的 `DurationSeconds` **只是「預設值」**：分派入口 `ScreenFxPlayer.Play(id, onDone, duration)` 的第三參數 `duration ≥ 0` 就以它為準、**完全不讀 CSV**；`duration < 0`（`-1`）才回退去讀 CSV。三個入口帶不帶 override 不同：`MapsTable` 的 `EnterEffect` 不帶（`Play(id,null)`）→ **永遠吃 CSV**；**劇情 `screenFx` 步驟**帶「停留秒數」(`seconds > 0 ? seconds : -1`)；**觸發鏈 `playScreenFx`** 帶 `duration` 參數。實際元兇：那個馬賽克是從 `Main_InitialForest1.dipanmap` 的**進場演出（cutscene）第 3 步 `screenFx`** 觸發，而那一步的「停留秒數」被填成 `1.0`，於是 `Play(3, …, 1.0)` 用 1 秒、CSV 的 `DurationSeconds` 根本沒被讀到。
- **解法**：看要哪種行為——要吃 CSV 的秒數，就進地圖編輯器「**劇情**」工具、點那個 `screenFx` 步驟，把「停留秒數」**清成 0**（回退讀 CSV）；要就地各設不同時長，就直接調那個「停留秒數」欄位（此時 CSV 只是沒被用到的預設）。**排查通則**：某螢幕特效改 CSV 秒數沒反應時，先確認它是**從哪個入口觸發**——劇情步驟／`playScreenFx` 觸發器都有各自的時間 override 欄位，填了就以呼叫端為準。（別忘了這類進場演出藏在 `.dipanmap` 的 `cutscene` 區塊、要用編輯器頂端「劇情」工具才看得到，不在觸發器/物件層。）（2026-07-22 記）

### J2. 在開場劇情按 ESC 後，主角莫名其妙播「從地上爬起來」的動畫
- **症狀**：初始森林那段開場劇情，按 ESC 略過對話後，主角突然演出「趴地→爬起」；用滑鼠左鍵正常結束對話則不會。看起來像動畫系統出錯或 `PlayerAnimator` 被誤觸發。
- **原因**：**不是動畫的錯，是一路交棒過去的正常結果。** ESC 同一下被兩處讀到：① `UIManager` 依 `CloseOnEscape` 關掉對話面板；② `CutsceneDirector.Update` 依 `skippable` 設 `_skip=true`。而 `_skip` 的語意是「**中止剩餘步驟，但仍執行最後的 `end` 交棒**」——`Main_InitialForest2` 的 `end` 是 `assetId='fall'`，於是一按 ESC 就：跳完整段劇情 → 接墜落動畫 → 回 `MainScene` 起關到初始洞窟(11) → 洞窟 `MapsTable.EnterEffect=1`（睜眼醒來）→ `ScreenFxTable` 該列 `WakeUpPose=1` → `MapManager.FireEnterTriggersRoutine` 執行 `HoldLyingPose()` + `PlayWakeUp()`。點左鍵不會，是因為左鍵只結束當前那句對話，後面二十幾個步驟照演。
- **解法**：ESC 略過改成**只有開發階段能用**——新增 `Assets/Scripts/DevSkip.cs`（`Allowed => Application.isEditor || Debug.isDebugBuild`），套在 `CutsceneDirector` 的 ESC 判斷與 `TalkPanel`／`DramaPanel` 的 `CloseOnEscape`。正式打包玩家按 ESC 完全沒反應，也就不會誤觸發交棒。
- **⚠ 2026-08-22 更新（規則變了，但這一則的教訓沒變）**：劇情演出的「可略過」已改成**玩家可見的正式功能**（右上角統一樣式的 Skip，ESC 同效），不再受 `DevSkip` 限制——現在是**作者用資料開關逐段決定**能不能跳。`DevSkip` 只留給「作者沒開放、但開發時想硬跳」的路徑（對話面板的 ESC）。
  **「略過＝快轉到結局（仍執行 `end` 交棒與 `setFlag`）」這個語意刻意保留**，因為那正是玩家按 Skip 想要的：跳過表演、流程照走。所以本則的排查通則仍然成立——看到「某個表演莫名其妙被觸發」時，先確認是不是**跳過機制把流程一路推到了別的場景**。
- **排查通則**：**看到「某個表演莫名其妙被觸發」時，先確認是不是「跳過機制把流程一路推到了別的場景」**，而不是去追那個表演本身的程式。`CutsceneDirector` 的略過「會執行 end 交棒」這點特別違反直覺——它不是「停在原地」，而是「快轉到結局」。（2026-07-27 記）

### J3. 想加「整段演出都掛著」的全螢幕效果，卻發現 `ScreenFxTable` 那套裝不下
- **症狀**：要做「回憶畫面」——整段劇情期間畫面泛黃、邊緣柔化。直覺是「照 `MAP_ENTER_EFFECT.md` 的三個維護點加一個 `ScreenFxTable` id 就好」，結果做出來的東西行為完全不對：**遊戲被暫停、HUD 被藏起來、播 N 秒就自己結束**，而劇情還在演。
- **原因**：`ScreenFxPlayer` 那一家（睜眼 1／破幻術 2／馬賽克 3）從設計上就是**一次性過場**——`Play(id, onDone, duration)` 的簽章本身就假設「有總長、播完會回呼」，而且 `ScreenFxPlayer` 統一在開始時 `SetLayerVisible(HUD, false)`、各控制器多半自己 `SetExternalHold` 暫停遊戲。這對「幻境崩碎」那種節點式演出是對的，對「持續狀態」則每一條都是反效果。**專案裡「持續型全螢幕後處理」的正典是 `AtmosphereController`**（常駐 blit、`ApplyMapAtmosphere` 切模式、不暫停不藏 HUD），不是 ScreenFx。
- **解法**：回憶特效做成獨立的常駐 blit `Scripts/MapFx/MemoryFxController.cs`（`Begin()`/`End()` 淡入淡出、`unscaledDeltaTime` 所以對話暫停時照走、`sceneLoaded` 時重掛相機），**沒有**登記進 `ScreenFxTable`。
- **判斷準則（下次要加全螢幕效果時先問這句）**：**「它有沒有一個『結束』的時間點，而且結束前遊戲該不該停？」** 有明確總長＋要停 → `ScreenFxTable` 加一列；由別的東西決定何時開何時關＋期間遊戲照跑 → 仿 `AtmosphereController` 寫一支常駐 blit。**塞錯家族的代價不是不能動，是「行為看起來很怪但每一行程式都對」**，很難反推。
- **順帶**：同一台相機上多個 `OnRenderImage` 依**元件加入順序**串接（氛圍先算、回憶疊在其上）；而所有這類後處理都**碰不到 `ScreenSpaceOverlay` 的 UI**，所以置中漫畫、對話框、HUD 一律不會被染色。（2026-08-22 記）

### J4. 螢幕色調效果在幽暗地圖上「幾乎看不出來」——乘法與壓暗作用在黑色上等於沒做
- **症狀**：做好的「回憶」全螢幕效果（泛黃 ＋ 邊緣柔化 ＋ 邊緣壓暗）在開場山道那種明亮場景看得很清楚，一到紅嫁衣關卡就**幾乎看不出來**。直覺是「強度不夠，調大一點」，但調大之後只有玩家提燈那一圈更黃，其餘還是沒變。
- **原因**：**方向錯了，不是強度不夠。** 紅嫁衣全 10 張圖的 `MapsTable.Atmosphere` 都是 **2（幽暗＋打光）**，除了玩家身上發光裝那一圈之外整張畫面被壓到接近全黑。而那三層全部是**乘法或壓暗**：
  - 泛黃 ＝ 顏色 × 暖褐色 → `0 × 任何值 = 0`，黑的還是黑；
  - 暈影 ＝ 邊緣再乘一個 <1 的係數 → 本來就黑，看不出差別；
  - 柔邊 ＝ 模糊 → 黑色模糊之後還是黑色。
  **所以整套效果在暗場景上是自動失效的**，而且失效得很安靜——每一行程式都在跑、參數也確實有套用。
- **解法**：回憶期間**先把整套場景氛圍淡掉**（`AtmosphereController.SetBypass(0→1)`，在 `Atmosphere.shader` 最後一行與原始畫面內插，所有 mode 一致），讓場景亮回來，色調層才有東西可以染。語意上也對——回憶不是「現在這個黑房間」。另外加**上下黑邊**（`Letterbox`，做在後處理裡）：它是「直接把那一塊塗黑」，**與場景明暗完全無關**，在全黑的地圖上也一眼看得出進入過場。
- **通則**：**問「這個效果在最暗（或最亮）的場景上還成不成立」是全螢幕後處理的必要驗收。** 判準很簡單——**乘法／壓暗類的效果需要畫面本來就有亮度**，在暗場景上必然失效；要在暗場景可靠地被看見，得用**加法（提亮、白霧、發光）或幾何（黑邊、遮罩、輪廓）**。這條對之後任何「中毒發綠」「受傷泛紅」「時間變慢」的畫面效果都適用：先想清楚它會被套在哪幾種 `Atmosphere` 上。
- **相關**：[ATMOSPHERE.md](ATMOSPHERE.md)、[CUTSCENE_DIRECTOR.md](CUTSCENE_DIRECTOR.md) §6、本檔 **E11**（Linear 色彩空間疊色）、**J3**（持續型 vs 一次性）。（2026-08-22 記）

### J5. 回憶特效播放時，畫面左右兩側出現一塊塊「像馬賽克」的東西
- **症狀**：劇情演出勾了 `memoryFx`，畫面左右邊緣（尤其燈籠、柱子、書桌這種硬邊物件）看起來是一塊塊錯位的方塊／重影，作者形容「像馬賽克」。中央正常。
- **原因**：「柔邊」層的模糊是 **4-tap 十字取樣**（中心 40% ＋ 上下左右各 15%），最大半徑 `BlurPx = 6px`。取樣點只有 4 個、彼此相距 6px，這不是模糊、是**把畫面疊成四個錯位 6px 的半透明副本**——硬邊物件就變成四個重影拼在一起，遠看像格子。中央因為半徑趨近 0 所以看不出來，越往邊緣半徑越大、重影越明顯。**取樣點太少的模糊都會這樣**：相鄰取樣點距離超過 2~3px 眼睛就開始把它們分開看。
- **解法**（2026-08-27）：`MemoryFx.shader` 改成 **13-tap 圓盤取樣**（中心 16% ＋ 內圈 6 點×9%@0.5r ＋ 外圈 6 點×5%@1.0r，兩圈錯開 30°、權重近似高斯），半徑 6px 時相鄰點約 3px。加 `#pragma target 3.0`（13 次 `tex2D` 超過 ps_2_x 的指令上限）。`BlurPx` 等常數不動。若之後把 `BlurPx` 調到 10 以上又看到重影，要一起加 tap 數或改成兩 pass 降採樣模糊，不能只調半徑。
- **後續（同日）**：修完作者決定**整個關掉邊緣模糊**（`MemoryFxController.BlurPx = 0`）——劇情 npc 不會只在畫面中央走，走到邊邊整個人被糊掉，這層本來就跟「演員會走到哪」衝突。shader 的圓盤模糊留著備用。⚠ 暈影 `VigPower`（邊緣壓暗）沒動，邊邊的 npc 仍會暗一點，嫌暗再調。
- **通則**：**模糊的 tap 數要跟半徑成比例**——半徑加大而取樣點不變，得到的是重影不是模糊。做任何「越靠邊越糊」的後處理，先在最大半徑處看一個硬邊物件，重影一眼就露餡。另一條：**全螢幕的「邊緣處理」要先問「演出會不會用到邊緣」**——回憶特效的柔邊是照老照片想的，沒想到舞台是整個畫面。
- **相關**：[CUTSCENE_DIRECTOR.md](CUTSCENE_DIRECTOR.md) §6、本檔 **J4**。

### J6. 劇情演出按 Skip 之後，演員留在場上發呆（傳送點照常出現）
- **症狀**：血狂之爭引路演出中按 Skip——鏈照常往下（傳送點出現），但引路的管家站在原地不消失；每一張有引路的圖都一樣。
- **原因**：Skip 會中止剩餘步驟、直接收尾。沒有 `end` 交棒的演出收尾時，npc 演員**留在原地**（CUTSCENE_DIRECTOR §3 的設計，讓演完的人繼續站著）。而「走到門口 → despawn」這兩步正是被 Skip 跳掉的部分，所以演員停在 Skip 當下的位置、也沒消失。同理被跳掉的 `setFlag` 步驟也不會寫。
- **解法**（2026-10-15）：`CutsceneDirector` 在被略過時呼叫 `FastForwardStates`——把整段步驟中**會留下狀態**的效果從第 0 步依序重套到最終值：`move`→瞬移到終點＋抵達朝向、`face`、`spawn`／`despawn`、`setFlag`；說話、等待、鏡頭、漫畫、淡黑、螢幕特效不留狀態、略過。主角傀儡不瞬移（避免把玩家搬到奇怪的位置）。新增 `CutsceneActor.Warp`。
- ⭐ **通則**：「略過＝快轉到結局」要保證**結局狀態**和完整播完一致，不能只是「停在略過那一刻」。

---

## K. 互動 / 拾取 (Interaction & Pickup)

### K1. 走到擋路家具（櫃子/桌子）前，「按 F」提示出不來、撿不到（教學卡在「走過去按 F」）
- **症狀**：pickup 放在櫃子/桌子這種家具上，玩家走過去卻不出現星星／「按 F」提示、撿不到東西；新手教學會卡在「走過去撿」那步永遠不前進。
- **原因**：F 互動是量「玩家 → 該 pickup **最近感應格的中心**」的距離、在 `InteractionManager.pickupRadius`（預設 **1.2** 世界單位）內才算數（`PlayerNearPickup` / `NearestCellSqr`）。若感應格只放在**家具那一格**，而家具是**實心擋路物**（物件 `walkable:false`，有碰撞體），玩家會被擋在家具**前面**、身體中心進不了家具那格中心的 1.2 內 → 永遠不觸發。**跟 `pickupRadius` 調多大關係不大**：感應點在實心物「裡面」，半徑要開到很大才搆得到，還會連帶放寬撿地上物/踩傳送點的距離、手感變鬆。
- **解法**：把該 pickup 的**感應格延伸到家具前方（玩家站得到的地板）那排**——pickup 支援多格，`NearestCellSqr` 取最近格，玩家一走到家具前、最近格就落在 1.2 內。手指指向用的 `center` 是各格平均，仍會落在家具前緣，位置不會跑掉。**通則**：pickup 放在實心家具上 → 感應格務必含**前方可站的地板格**，別只放在家具那格。實例：儲藏室藥水櫃 `furniture_storage_rack` 的 pickup 從單格 `[13,2]` 擴成 3×2 `[12-14, 2-3]`（含櫃子那排＋前方地板那排）。少數「整體互動都想放寬一點」才考慮調大全域 `pickupRadius`。（2026-07-23 記）

### K2. 給鏈「中間那顆」加條件，結果把後面整段一起吞掉（玩家永遠拿不到後面該給的東西＝軟鎖）
- **症狀**：邪佛廣場的鏈是 `看全貌 → 邪佛對話 → 給紅嫁衣劇本 → 劇本開門`。為了讓「打過一關的老玩家不要再看一次初始對話」，在 `邪佛對話` 上加了 `最高完成關卡數 = 0`。結果對話確實不播了，但**劇本也不再發**、傳送門不開，玩家直接卡死在廣場。
- **原因**：`TriggerChain` 的預設語意是「**條件不成立 → 整條鏈在此中止**」。這對「鏈的第一顆」是對的（整段事件不該發生），但對**鏈中間那顆**就變成「跳過一句對話 = 連同後面所有動作一起取消」。`requireFlag`／`requireCycleMax`／`requireItem` 全都是這個行為，只是以前沒有人在鏈中間加條件所以沒踩到。**順帶一提這條鏈本身也有 bug**：原本的守門是 `requireCycleMax=1` ＋ `requireItem=!104`（背包沒劇本才播），但劇本一旦被消耗掉、周目又還是 1，兩個條件就**同時再度成立** → 初始對話與新手教學會重播。所以才需要「完成關卡數」這個維度的條件。
- **解法**：新增通用欄位 **`onBlocked` 條件不成立時**，兩個選項：`中止整條鏈`（預設，＝舊行為）／**`跳過這顆繼續`**（條件不成立時不做自己的事，但**照樣 `Activate(next)`**）。
  ```csharp
  if (!RequirementMet(r)) {
      string onBlocked = r.GetString(KeyOnBlocked).Trim();
      if (onBlocked == "跳過這顆繼續" || onBlocked == "skip") { … Activate(skipNext.Trim()); return; }
      Debug.Log($"[TriggerChain]「{r.name}」觸發條件不成立，鏈在此中止.");  return;
  }
  ```
  本例正解：`邪佛對話` 設 `最高完成關卡數=0` ＋ `條件不成立時=跳過這顆繼續`，`給紅嫁衣劇本` 保留自己的 `requireItem=!104`（已經有劇本就不重複給）。
- **通則**：**在鏈中間加條件前，先問「這顆被擋掉時，後面那些還該不該發生」**——想「整段取消」用預設，想「只跳過這一句」一定要同時設 `條件不成立時=跳過這顆繼續`。另外原本條件不成立是靜默的，現在會印一行 log，排查「鏈莫名其妙斷在中間」時先看 Console。（2026-07-28 記）

### K3. 劇情點（或拾取點）「看完一次就消失，不能再看」——明明和隔壁那顆做法一樣
- **症狀**（2026-09-17，紅嫁衣客廳1 的家書 dramaId=30）：靠近按 F 看完劇情後，**紫色星星消失、也按不動了**；
  同一個模組裡書房那顆封靈符（dramaId=22）卻可以反覆觀看。兩顆的 `dramaId` 之外看起來設得一模一樣，
  DramaTable 兩列也完全同構（`Type=1`、`TalkGroup` 空），所以會直覺懷疑是程式或 CSV 的問題。
- **原因**：差在 trigger 的 **`重複規則`（`repeat`）** 這一欄——**書房那顆填了 `每次`，客廳這顆留空**。
  留空＝`關卡單次`（`InteractionManager.ParseRepeat` 的預設 `RepeatMode.Visit`），觸發後走 `ConsumePoint`：
  移除星星、加進 `_consumed`，**還會寫進 `RunProgress` 的 `consumedTriggers`（跨換圖記憶）**
  ⇒ 同一趟關卡內離開房間再回來也不會復活，要**完整離開關卡**（回廣場／死亡）才重置。
  `repeat=每次`（`RepeatMode.Always`）則在 `ConsumePoint` 第一行就 return，星星與互動點都保留。
  ⚠ 這欄留空**不會有任何警告**，兩顆 trigger 在編輯器裡看起來也幾乎一樣，所以很容易以為是程式壞了。
- **解法**：把那顆 trigger 的 `重複規則` 設成 `每次`（`.dipanmap` 的 `params` 加 `"repeat": "每次"`），
  改完在 Unity 跑 `Project Tools → Sync Map Assets`。**不必清存檔**——`關卡單次` 的記錄是純記憶體，不寫檔。
- **通則**：**「可以反覆閱讀」的東西（家書、告示、族譜、石碑）一律要明寫 `重複規則=每次`**，
  預設值是給「撿一次就沒了」的道具用的。順帶一提：`重複規則` 對**怪物出生點無效**（見 TRIGGER_CHAIN §2.5.1 下方）。

### K4. 在輸入框打字，按到的字母順便觸發了熱鍵（搜尋「b」→ 背包跳出來）
- **症狀**：（2026-11-15 做兌換所搜尋框時預先發現，尚未實測重現）在 uGUI `InputField` 裡打字，B／K／Y／N／O／L／U／P…這些單鍵熱鍵照樣觸發：背包、倉庫、設定面板跟著開關。
- **原因**：各熱鍵腳本直接 `Input.GetKeyDown(KeyCode.X)`，不知道玩家正在打字；`UIManager.IsGameplayInputBlocked` 只擋「玩家移動／射擊」，擋不到選單熱鍵。以前遊戲裡沒有讓玩家在遊玩中打字的地方，所以一直沒事。
- **解法**：`UIManager.TextInputFocused`（EventSystem 目前選取的物件是 `InputField` 且 `isFocused`）。`StorageBagCoordinator`、`SettingsLauncher`、`CheatLauncher`、`UIDemoLauncher`、`PerfHud` 都已在按鍵判斷前查它（PerfHud 只跳過按鍵、量測照跑）。
- **通則**：**新寫任何單鍵熱鍵都要加 `!UIManager.TextInputFocused`**（AGENTS 路由表已登記）。

---

### K5. 打倒頭目後，掉寶落在牆裡／樹幹後面，玩家走不過去、撿不到
- **症狀**：紅嫁衣榕樹妖死後，必掉的「樹妖的枯枝」（和功德值）掉在樹幹後面，玩家怎麼走都過不去。（2026-11-18 作者實測）
- **原因**：怪物掉寶直接掉在怪物 transform 的位置（`MonsterController.DropRunLoot` → `InteractionManager.DropLoot`），**沒檢查落點可不可走**。榕樹妖是不會動的頭目，出生格 `[8, 2]` 本來就在樹幹那幾排**不可走的牆格**上（TreeDemon 地圖可走區從第 4 列才開始），所以東西直接掉進牆裡。血球（`PickOrbSpot`）一開始就有挑可走格，掉寶沒有。
- **解法**：`InteractionManager.DropStack`（所有掉落物共用入口：怪物掉寶、背包溢出、兌換溢出、劇情給物溢出）落地前先過 `ReachableDropSpot`：原地「可走＋玩家 A* 走得到」就原地；否則由近到遠一圈圈找（每圈先試朝玩家的方向），找到後再往外推 0.4 讓東西落在乾淨地板上；散開（`Scatter`）後若又掉回牆裡就用挪好的那點。⚠ `MapNavGrid.IsWalkableWorld` 會把**地圖外的座標夾到邊緣格**，搜尋時一定要先用 `WorldRect.Contains` 限定在格子內，不然東西可能掉到地圖外。
- **注意**：換圖回來重放的掉落物用的是登記時的座標，修正前就掉在牆裡的那件不會自己移出來（重打一次就好）。

## L. 資料表 / CSV (Data Tables)

### L1. CSV 用「第幾欄」讀值：欄位不能重排、插欄靜默讀錯、每加一欄要人工數索引（2026-08-26 已全面改掉）
- **症狀**：RecipeTable 長到 51 欄毫無分組、新欄只能接在最後面；文件跟表對不上時沒有任何錯誤；想把雷射欄位挪到一起分群做不到。
- **原因**：五張表（Recipe／Weapon／Gem／GroundEffect／Vfx）的解析器都是 `v[28]`、`v[42]` 這種寫死索引，加上 `v.Length >= N` 的相容判斷寫了三十幾次。排錯一欄不會報錯，只會**靜默讀到隔壁欄**。
- **解法**：`Dipan.Data.CsvTable`（`Assets/Scripts/Data/CsvTable.cs`；2026-11-18 搬到 `DipanVfx/Runtime/Data/`）——讀第一列表頭建「欄名 → 位置」對照（欄名取括號前、不分大小寫），之後 `row.GetFloat("Range")` 依名字取；空白＝fallback；`#` 開頭整列註解；表頭缺必要欄／重複／有不認得的欄名都會印出來。純 C# 不依賴 UnityEngine，可在 Unity 外跑單元測試。**之後任何新表一律用它**，不要再 `Split(',')` 數索引。
- **通則**：**「靠位置對應」的資料格式，錯了不會報錯只會錯位**；只要資料會被人手改，就要靠名字對應並在載入時把對不上的名字印出來。

### L2. 雷射的 `SpreadCount` 一欄兩用（光束道數＋命中分裂數），`SplitTiming` 對雷射只認 `OnHit`
- **症狀**：想讓「雷射 `SpreadCount=3` 留空 `SplitTiming` 也分裂」（新規則「留空＝OnSpawn」），結果三分裂雷射的行為跟舊表對不上。
- **原因**：雷射的「一發幾道」是 `SpawnLaserBeams` 直接讀 `SplitCount` 展開，**不走** `SplitBehavior`；`HasSplit`＋`Timing=OnHit`＋`SubProjectileData` 才會啟動「光束掃到敵人時在命中點生子彈」（`TrySpawnBeamSplit`），而且用的**也是同一個 `SplitCount`** 當分裂數。所以對雷射而言 `SplitTiming=OnSpawn` 從來沒有意義，`OnHit` 才有；拋物線／連鎖／落雷同樣是直接讀 `SplitCount` 當顆數／道數。
- **解法**：`RecipeEntry.FromFields` 依模式決定 `HasSplit`——Normal／Orbital：`SpreadCount>1` 就分裂（留空＝OnSpawn）；Laser：只有 `SplitTiming=OnHit` 才 `HasSplit`；其他模式一律 false。轉表時雷射列的 `OnSpawn` 全清掉。`WeaponModeSpec` 把 Laser 的 `SplitTiming` 標成「只認 OnHit」。
- **通則**：**「一欄多義」的欄位在改預設值之前，先把每個模式實際讀它的路徑列出來**——同一個欄名在不同分支走的是完全不同的程式，預設值的改動只對其中一條分支是安全的。

### L3. 借用欄位造成能力珠語意錯位：追蹤珠鑲落雷＝整張圖吸附、迅捷珠鑲炸彈＝變慢（2026-08-26 已改獨立欄）
- **症狀**：落雷（九霄雷獄）鑲 Lv3 追蹤珠後，任何落點都會吸到地圖上最近的怪；火焰拋擲彈鑲迅捷珠反而飛更久才落地；連鎖閃電鑲反彈珠會多跳。
- **原因**：落雷借用 `HomingTurnSpeed` 當「吸附搜尋半徑（世界單位）」、連鎖借用它當「錐半角」、拋物線借用 `Speed` 當「飛行秒數」、連鎖借用 `MaxBounces` 當「跳數」。珠子表的 `Field` 只認欄名不認模式，`PlayerAbilities` 又對所有模式無差別套用，於是「+300 度/秒」變成「+300 格半徑」。
- **解法**：拆成獨立欄 `SnapRadius`／`AimConeAngle`／`FlightTime`／`ChainCount`；`PlayerAbilities` 依 `WeaponModeSpec.IsEffective(mode, field)` 過濾；迅捷 × 拋物線特別處理成「+% 縮短 `FlightTime`」（作者拍板，語意「丟更快」成立）；反彈 × 連鎖拍板為無效。
- **通則**：**借用欄位省的是一個欄位，賠的是所有「按欄名操作」的系統**（珠子、模擬面板、文件）——只要有第二個系統會按欄名讀寫它，就不能再讓一個名字裝兩種意思。

### L4. 劇情 Type 2 頭像對話變成跳大圖面板、或同一組對話兩句順序亂跳（DramaTable 說明欄有半形逗號／DramaTalkTable ID 重複）
- **症狀**：① 血狂之爭血族／狂族 1、2 階的六段劇情（DramaTable 62／64／66／69／71／73）不播立繪對話，跳出大圖面板、內文是半句說明；Console 沒有錯誤。② 紅嫁衣恢復對話（群組 10）有兩句可能前後顛倒。2026-11-06 盤點表格時發現，這兩個問題都還沒有人回報過。
- **原因**：① `DramaDatabase` 依**位置**讀欄（L1 的老問題，這張表沒改到 `CsvTable`）。說明欄寫了「(血族1,2階)」又沒加引號，整列多出一欄：`Type` 讀到「2階)」→ 無效值退回 1（大圖）、`TalkGroup` 讀到 0。② `DramaTalkTable` 有兩列 ID 都是 25；`DramaTalkDatabase` 用 `List.Sort` 依（群組, ID）排序，同號時**不保證**維持檔案順序。
- **解法**：說明欄的逗號改成頓號「1、2階」；第二個 25 起到 49 各加 1（ID 50 剛好是空號，51 之後全部不動）。改完驗證：DramaTable 每列 5 欄、77 個 Type 2 都指到存在的群組、沒有孤兒群組；DramaTalkTable 無重複、嚴格遞增、每組播放順序與改前相同。DramaTalkTable 的 ID 只用在排序與除錯 log，**沒有任何程式、地圖或存檔用 ID 引用單句**，重新編號是安全的。
- **通則**：中文說明欄裡最容易混進半形逗號（「1,2階」「A,B」）。依位置讀的 CSV 會靜默錯位，所以說明文字一律用全形標點或頓號；新增劇情後用 Python `csv` 數一下每列欄數。對話 ID 也要接著目前最大號往下編，不要手動插號。

### L5. 全遊戲數值改尺度（例：×10）時，CSV「留空」的列會只剩十分之一
- **症狀**（2026-11-17 改尺度時預先抓到）：CSV 每一格都 ×10 了，但**留空的格子**走的是程式預設值（武器傷害留空＝1、耗魔留空＝1、接觸傷害留空＝10、NPC 血量留空＝50）沒跟著放大 → 那些列實際只剩新尺度的十分之一，怪物變紙、武器不耗魔。
- **原因**：「空白＝預設」的預設值不在 CSV 裡，散在程式的好幾個地方，改 CSV 的腳本看不到。
- **解法**：改尺度時一起普查這七處：①讀表的 fallback（`CsvFieldParse.Float(x, 預設)`、`?: 10f`）②`WeaponModeSpec` 欄位的 `Default` ③類別欄位初值 ④prefab／場景的序列化值（`grep -E '^\s+(MaxHealth|ContactDamage|…): ' *.prefab *.unity`）⑤程式寫死的常數（Brain 的傷害常數、同伴傷害）⑥地圖檔裡的數值（地上物 `hp`，三份地圖都要改）⑦顯示用的門檻（傷害數字的中字／大字）。百分比、倍率、貨幣不動。完整清單見 [EQUIPMENT.md](EQUIPMENT.md) §8。
- **通則**：**任何「預設值」都是資料的一部分**；改資料尺度時，把程式預設值當成資料一起改。
