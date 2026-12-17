# UI 系統底層 (UI Framework)

> 返回 [文件總覽](README.md)

玩家面向 UI 的底層框架（背包、設定、地圖…的共同地基）。採 **uGUI（Canvas）+ 全程式建構（code-driven）**，跨場景常駐、零手動接線。背包等具體面板是建在這套地基上的「第一個 panel」，本文件只談地基；背包自己的設計另開文件。

技術選型理由：uGUI 是玩家面向 2D 遊戲最穩的 runtime UI；面板全用程式建（不靠 prefab / Inspector 接線），與本專案既有風格一致（VfxManager / LaserBeam 也是全程式建構）。

---

## 核心元件

| 檔案（`Assets/Scripts/UI/`） | 角色 |
|---|---|
| `UIManager.cs` | **大腦**：跨場景常駐單例（`DontDestroyOnLoad`）。開關任何 UI 的唯一入口；管分層 Canvas、視窗堆疊、暫停、輸入閘門、遮罩。 |
| `UIPanel.cs` | **所有面板的抽象基底**：生命週期 + 面板特性旗標 + 淡入淡出。 |
| `UILayer.cs` | 分層列舉：`HUD / Window / Popup / Overlay / System`（各一個 Canvas）。sortingOrder 依序 0 / 100 / 200 / 300，**`System` 例外＝700**（見下方「分層與排序」）。 |
| `UIBuilder.cs` | **程式建構助手**：`Image / Text / Button / SolidPanel / InputField`（2026-06-23 加 InputField）+ RectTransform 錨點/拉伸 + Resources 載圖 + 內建字型。 |
| `UIBootstrap.cs` | `RuntimeInitializeOnLoadMethod` 在開場前自動生出 UIManager，零手動接線。 |
| `Panels/UIDemoPanel.cs` ＋ `UIDemoLauncher.cs` | 測試/範例面板（按 `U` 開關），驗證底層用，背包做好後可刪。 |

### 共用 slot 拖放/搬運系統（2026-06-23）

讓「背包」與「倉庫」用同一套格子互動程式（跨面板拖放互通）。見 [STORAGE.md](STORAGE.md)、[INVENTORY.md](INVENTORY.md)。

| 檔案（`Assets/Scripts/UI/`） | 角色 |
|---|---|
| `ISlotView.cs` | 所有可拖放格子的共同抽象（背包道具格/裝備欄、倉庫格都實作）：`Grid/GridIndex/IsEquip/Equip/DragIcon()/Rt`。 |
| `SlotDragController.cs` | 全域拖曳＋懸浮 ghost；放開時讀 `eventData.pointerDrag` 上的 `ISlotView` → **跨面板（背包↔倉庫）拖放天生互通**。 |
| `InventoryActions.cs` | 純搬運規則（與 UI 無關）：格↔格 放入/合併/交換、格↔裝備欄 裝備/卸下/交換、點擊快速搬。 |
| `ItemSlotWidget.cs` | 通用格子（倉庫頁與任何 `IItemGrid` 用），實作 `ISlotView`＋點擊/拖放/hover。 |
| `StorageBagCoordinator.cs` | 開場自動生成：K 開倉庫、B 開背包；只開一個置中、兩個都開並排（呼叫各面板 `SetPairedLayout`）。 |

### 共用視覺元件（2026-08-07）

| 檔案（`Assets/Scripts/UI/`） | 角色 |
|---|---|
| `ItemTooltip.cs` | **物品浮動 tooltip 的唯一一份**（背包／倉庫／鍛造共用）。大圖預覽＋名稱（品質色）＋功能＋三區（基礎屬性／特殊能力／鑲嵌，2026-11-17）＋劇情、品質色細外框、一律開在游標上方並夾在畫面內。**掛在 `UILayer.Popup` 層、不掛在面板底下**——掛面板底下的話兩個面板同開時會被另一個蓋住（[PROBLEMS.md](PROBLEMS.md) **E34**）。新面板要 tooltip 一律用它，不要自己再建一個。 |
| `HoverTip.cs` | **通用文字小提示（hover tip）的唯一一份**（2026-11-09）：滑鼠停在 UI 元件上 0.3 秒，元件正上方浮出一行字（深石底＋細古金框）。用法一行 `HoverTip.Attach(go, 語言表id)`（或 `Attach(go, () => "動態字")`）；移開／按下／元件停用（面板關閉）自動收，**面板不用在 OnClose 收**。掛 `UILayer.Popup`、本體 raycast 全關。與 `ItemTooltip` 分工：物品說明用 ItemTooltip，一行短字用這個。字串放語言表 **9001–9099**。目前使用者：倉庫與背包的重整鈕（9001「重新整理」）、背包金錢牌（9002「通用貨幣」）。**不接事件的元件**（底圖畫的牌子、純 Text）要先疊一塊全透明 `raycastTarget=true` 的 Image 當感應區再 Attach（範例：`InventoryPanel` 的 `MoneyHover`）。 |
| `ItemIcons.cs` | **畫物品圖示的唯一入口**（背包/倉庫/鍛造/結算/抽選/HUD/地上掉落物）。處理能力珠的兩層疊圖與血統藥劑的三層疊圖（血瓶＋系列圖騰＋階級星星，見 [BLOODLINE.md](BLOODLINE.md) §3），並在裡面呼叫 `IconFit`。**不要繞過它直接讀 `data.Icon`**。 |
| `IconFit.cs` ＋ `IconFitBox.cs` | **icon 大小正規化**：用 `Sprite.vertices`（Tight 網格頂點）量出不透明內容的外接框，反推 Image 的大小與偏移，讓「看得見的那塊」塞滿呼叫端給的內容框。不需要貼圖開 Read/Write。`IconFitBox` 是掛在 icon 上的小元件，記住呼叫端最初給的框（否則每次重算會越畫越大）。 |
| `SlotOutline.cs` | **格子外框高亮**：四條細線圍一圈、不填滿。錨點各貼一邊，所以貼滿任何大小的格子都成立、線粗不變。背包與倉庫的 hover 高亮、以及「可放這格」的呼吸外框都用它。 |

> 這兩個都是為了同一類問題而生：**AI 產的素材四周留白比例天差地遠、而 uGUI 對齊的是整張圖**（[PROBLEMS.md](PROBLEMS.md) E9/E10），以及**本專案是 Linear 色彩空間、大面積半透明比直覺重一倍**（[PROBLEMS.md](PROBLEMS.md) E11）。

---

## 怎麼開關 UI

```csharp
using Dipan.UI;

UIManager.Instance.Open<InventoryPanel>();     // 開（已開則聚焦）
UIManager.Instance.Close<InventoryPanel>();    // 關
UIManager.Instance.Toggle<InventoryPanel>();   // 切換（背包鍵最常用）
UIManager.Instance.CloseTop();                 // 關堆疊最上層（= ESC 的程式版）
bool open = UIManager.Instance.IsOpen<InventoryPanel>();
```

面板**按型別**取用，UIManager 會自動建立一次並快取重用（之後開關只是顯示/隱藏）。

---

## 怎麼寫一個新面板

繼承 `UIPanel`，覆寫想要的特性旗標，在 `OnBuild()` 用 `UIBuilder` 把版面拼出來。範例見 `UIDemoPanel.cs`。

```csharp
public class InventoryPanel : UIPanel
{
    public override UILayer Layer => UILayer.Window;
    public override bool PausesGame => true;        // 開背包暫停遊戲（可改）
    public override bool ShowBackdrop => true;       // 背後鋪遮罩

    protected override void OnBuild()   // 只會被呼叫一次
    {
        var box = UIBuilder.SolidPanel(transform, "Box", new Color(0.1f,0.1f,0.13f,0.97f));
        UIBuilder.Center(box.rectTransform, 900, 600);
        // …用 UIBuilder.Image / Text / Button 繼續拼…
    }

    protected override void OnOpen()  { /* 刷新資料、訂閱事件 */ }
    protected override void OnClose() { /* 退訂事件 */ }
}
```

### 面板特性旗標（在 `UIPanel` 覆寫）

| 旗標 | 預設 | 作用 |
|---|---|---|
| `Layer` | `Window` | 屬於哪層 Canvas |
| `PausesGame` | `false` | 開啟時 `Time.timeScale=0`（**視面板而定**：背包可暫停、HUD 不暫停、商店可不暫停） |
| `BlocksGameplayInput` | `true` | 開啟時擋住玩家移動/射擊（HUD 類請設 `false`） |
| `CloseOnEscape` | `true` | ESC 是否關本面板（僅作用於堆疊最上層） |
| `ShowBackdrop` | `false` | 背後是否鋪半透明遮罩（擋下方點擊、聚焦本視窗） |
| `InStack` | Window/Popup 才 true | 是否納入視窗堆疊（影響 ESC 逐層關閉、最上層判定） |
| `KeepOpenOnSceneChange` | `false` | 切 Unity 場景時是否保留開啟 |
| `FadeDuration` | `0.12` | 淡入淡出秒數（unscaled，暫停時仍會播） |

### 分層與排序（要加新層或手寫 sortingOrder 前先看這張表）

| 排序值 | 誰 | 備註 |
|---|---|---|
| 0 / 100 / 200 / 300 | `HUD` / `Window` / `Popup` / `Overlay` | `UIManager.BuildLayers` 依 `i * 100` 產生 |
| 450 / 460 / 500 | TutorialBlockerPanel / TutorialHintPanel / GuideFingerPanel | 面板**自己**用 `overrideSorting` 硬寫，為了蓋過視窗 |
| **700** | **`System`**（`AlertPanel` 系統訊息 toast） | `UIManager.SystemLayerSortingOrder`。刻意跳號：照 `i*100` 會是 400，反而被上面那三個蓋住 |
| 1000 / 1100 / 1200 / 1300 / 5000 | Intro 漫畫·墜落 / 漫畫上層 / 穿隧道 / 影片 / 劇情演出 | 全螢幕接管的演出，**在系統訊息之上**（影片播到一半浮出 toast 比訊息被吃掉更糟） |
| **5100** | **劇情演出的 Skip 覆蓋層**（`CutsceneDirector`） | 要壓在置中漫畫(5000)之上、也要在對話面板(Window=100)之上——**播對話時也得按得到** |
| 30000 | `ScreenFader` 黑幕 | 蓋過一切 |

- **`System` 層是給「絕對不能被吃掉的回饋」用的**，目前只有 `AlertPanel`。放進去的東西**一律 `raycastTarget = false`**——它蓋在所有視窗之上，會擋掉底下的點擊。
- **在可點擊的介面元件上按下左鍵＝這一下不開火**（2026-11-07，PROBLEMS **F43**）：`PlayerController` 在左鍵按下時看游標最上層是不是按鈕／會接點擊的元件（或介面正擋著輸入），是的話這次按住到放開都不算開火。新的按鈕不用自己處理。
- **道具獲得提示 `AlertPanel.ToastItem(itemId, count)`**（2026-11-07）：一般 toast 的另一種樣式——文字「獲得 名稱 ×數量」（語言表 8002）上方多一個 96px 道具圖示（走 `ItemIcons.Apply`），停 3 秒（一般訊息 1.6 秒）後淡出；**滑鼠移到圖示上**＝跳出全遊戲共用的 `ItemTooltip`，期間訊息不消失，移開後再撐 0.6 秒才淡出。hover **不靠 raycast**（本層一律 `raycastTarget=false`），每幀用 `RectangleContainsScreenPoint` 判斷游標；tooltip 用 `ItemTooltip.Create(parent, UILayer.System)` 掛在同一層，否則會被 toast 的深色底壓住。觸發鏈 `giveItem` 勾「道具圖示提示」就走這個。
  ⚠ **hover 時不會自己消失，所以「要離開這裡」的流程一定要收掉它**：`AlertPanel.DismissItemToasts()`——目前在 `GameFlowManager` 卍字離場開始時與 `LoadSceneRoutine` 開頭呼叫；換圖（`MapManager.IsLoading` 或 `CurrentMapId` 變了）由提示自己每幀偵測。新增別的「離開」流程時記得也叫一次（2026-11-07 作者實測：看著說明時倒數到了，提示一路掛到邪佛廣場）。
- 這層是 2026-08-22 加的：`AlertPanel` 原本掛在 `HUD`，於是「開著背包點一個不能用的道具」時提示被背包整個蓋住，玩家看到的是「點了沒反應」（見 [PROBLEMS.md](PROBLEMS.md) **E18**）。
- ⚠ `ScreenFxPlayer` 播全螢幕特效時會 `SetLayerVisible(HUD, false)`，**只藏 HUD**；系統訊息現在不在 HUD，所以特效期間照樣看得到。若哪天覺得不該，請一併藏 `System`。

### Skip 的統一樣式（`Dipan.UI.SkipButton`）

「跳過這段」的字樣**全遊戲只有一份實作**：右上角、白色粗體 78px、黑外框、無底板（`Assets/Scripts/UI/SkipButton.cs`）。要改外觀就改那一支，不要在呼叫端各改一份。

| 呼叫端 | 什麼時候出現 | 按下去做什麼 |
|---|---|---|
| `IntroComicController` / `IntroFallController` | 序章漫畫／墜落，**開發階段限定**（`AllowSkip` → `DevSkip.Allowed`） | 兩段式：漫畫中→跳到墜落；墜落中→結束墜落 |
| `TalkPanel` | 劇情觸發點勾了「可略過」（預設勾）**且該群組不只一句** | 關閉整組對話 → 接該 trigger 的 `next`。見 [DRAMA.md](DRAMA.md) |
| `CutsceneDirector` | 該段演出勾了「可略過」（預設勾） | 中止剩餘步驟，**仍執行 `end` 交棒與 `setFlag`**。見 [CUTSCENE_DIRECTOR.md](CUTSCENE_DIRECTOR.md) |

**⚠ 唯一的例外：序章整段**（初始森林 1 → 初始森林 2 → 那段演出 → 墜落動畫 1/2）——**正式版全程不顯示 Skip**，開發階段照跳。**初始洞窟(11) 起就回到上面的一般規則**，之後全遊戲一致。
判斷統一收在 `DevSkip.SkipAllowedHere`（地圖清單＝`SaveConstants.IsNoSkipMap`），三個呼叫端都查它。
> 為什麼寫在程式裡而不是「把那兩張圖的可略過取消勾選」：取消勾選連**開發時也跳不了**，而反覆測後段流程正是最需要跳的時候。這條規則要的是「正式版不給、開發版給」，那是 `DevSkip` 的語意，資料開關表達不了。

- `Create(parent, onClick, clickable)` 建在既有 canvas 上；`CreateOverlay(name, sortingOrder, onClick)` 自帶 Canvas＋Scaler＋Raycaster（給不是 `UIPanel` 的表演用）。
- **建在最後一個 sibling**：uGUI 的點擊給最上層，`TalkPanel` 有一片全螢幕「點擊換下一句」鈕，Skip 排在它之前的話按了只會換頁。
- ⚠ **「能不能跳」由資料決定，不是由 `DevSkip` 決定**（2026-08-22 起）：作者在編輯器逐段勾選的「可略過」是玩家可見的正式功能；`DevSkip` 只留給「作者沒開放、但開發時想硬跳」的路徑。

---

⚠ **`FadeDuration` 的淡出跟「面板關閉」不同步。** `DoClose()` 的順序是
`IsOpen=false` → `OnClose()` → **才**開始淡出。所以掛在 `OnClose` 的收尾動作
（解除暫停、放行回呼）是在**淡出開始的那一刻**執行，不是淡完。
如果你的面板是「消失前玩家不該恢復控制」的表演，就得自己在 `Update` 裡淡
（`BloodlineIntroPanel` 的做法：自己淡到全透明 → `FadeDuration` 此時回 0 → 才 Close）。
見 [PROBLEMS.md](PROBLEMS.md) **D16**。

---

## 防連點工具（`UIPanel` 提供，opt-in）

對話這類「一下就翻過去」的面板，若被猛按會連跳好幾頁。`UIPanel` 基底提供兩支 protected 方法供面板自行套用：

- `BlockInputFor(seconds)` — 在 `OnOpen()` 呼叫，讓面板剛開啟時先擋一段冷卻（避免上一頁的連點慣性吃掉新內容）
- `TryConsumeInput(cooldown = UIPanel.InputCooldown)` — 前進/關閉的入口呼叫，冷卻中回 `false` 就直接 `return`

預設冷卻 `UIPanel.InputCooldown = 0.5f`，用 `Time.unscaledTime`（`PausesGame` 的面板不能用 `Time.time`）。

**基底不會自動套用**——背包、設定那種需要連續操作的面板不該被節流。目前只有 `TalkPanel` 與 `DramaPanel` 使用，詳見 [DRAMA.md](DRAMA.md) 的「防連點」一節。

---

## 設計重點

- **暫停 / 輸入閘門「視面板而定」**：每個面板自己宣告 `PausesGame` / `BlocksGameplayInput`，UIManager 統合——任一開啟面板要求就生效，全部關掉才解除（`Recompute()`）。
- **非面板系統的外部 hold（`SetExternalHold`）**：過場、演出、教學這種「不是面板但要鎖輸入/暫停」的系統，
  掛需求用 `UIManager.SetExternalHold(owner, block, pause)`，與面板的需求一起參與 `Recompute`（任一要求就生效），
  所以**不會被載入頁關閉時的重算覆蓋掉**（直接設 `Time.timeScale` 就會被蓋，這是本作法的重點）。
  - **一定要用帶 `owner` 的多載。** 舊的兩參數多載共用一個預設 key——兩個生命週期重疊的系統一起用，
    先解除的那個會把另一個還在生效的鎖一起清掉（實際踩過，見 [PROBLEMS.md](PROBLEMS.md) **D13**）。
  - 解除是 `SetExternalHold(owner, false, false)`＝只移除**自己那一份**。
  - ⚠ **現況**：已改用具名版的有 `BloodlineTransformFxRunner`（`"BloodlineTransformFx"`）、
    `BloodlineSystem`（`"BloodlinePerformance"`）、`CutsceneDirector`（`"CutsceneDirector"`，2026-08-22
    加上——劇情從「只在載圖時自動播」變成也能被 `playCutscene` 在遊戲中途啟動，會和 `cameraFocus`
    之類的 hold 生命週期重疊）；`TutorialManager` / `EyeOpenController` / `IllusionShatterController` /
    `GameFlowManager` / `TriggerChain` / `MapManager` **仍共用預設 key**，彼此之間還是會踩。
    之後動到那幾支時順手把 owner 補上。
  - **接力型的表演要有一個「橫跨全程」的 hold**。血統變身是「世界演出 → 立繪面板」兩段接力，
    前一段的 `finally` 先解鎖、後一段延一幀才開，中間那一兩幀若沒人壓著就會解除暫停一瞬間。
    做法是讓上層（`BloodlineSystem`）自己掛一份從頭壓到尾，兩段各自的 hold 照舊不動——
    `Recompute` 是 OR，多壓一層不會有副作用。

### 彈窗跟著主介面一起關（2026-11-16 作者定）

Popup 層的面板（兌換詳情、確認彈窗…）開啟時，`UIManager.Open` 把**當下最上層的視窗**記成它的 `OwnerPanel`；
`UIManager.Close(主介面)` 會先關掉名下所有彈窗（遞迴）。所以不管主介面是被熱鍵（例：兌換所開著詳情時按 N）、ESC、按鈕還是劇情流程關掉，彈窗都不會留在畫面上。開啟時底下沒有視窗的彈窗 `OwnerPanel=null`，獨立存在。
面板自己的浮動說明（`ItemTooltip`）不是面板、不走這條——照舊在 `OnClose`（必要時 `OnDisable`）裡 `Hide()`（見 PROBLEMS **E49**）。

### 所有介面都要能 ESC 關（2026-11-16 作者定）

玩家打開的介面（背包、倉庫、鍛造、兌換所、抽選、傳送門、設定、結算…）**一律要支援 ESC**：新做的視窗維持 `CloseOnEscape = true`（基底預設）。
- 有「中途不能關」的狀態時，不要整個關掉 ESC，而是讓 ESC 在那個狀態做合理的事：例 `GachaPanel`——待機＝關閉、表演中＝跳過、十連結算開著＝確定。自己在 `Update` 接 ESC 的面板，同一幀要讓 `CloseOnEscape` 回 false（`_escHandledFrame`），否則 UIManager 會連帶把面板也關掉。
- 不入堆疊（`InStack=false`）的面板 UIManager 的 ESC 不會處理，要自己在 `Update` 接：例 `ResultPanel`＝ESC 返回廣場（與按鈕共用 `RequestReturn`，只送一次）。
- **刻意不能 ESC 的**（作者拍板過的）：`SelectScriptPanel`（邪佛發牌，領取是唯一出路）、`ChoicePanel`（二選一倒數，三條路之外沒有第四條）、標題畫面。HUD、提示、演出類面板不算「介面」。

### ESC 只在「真的沒有東西在進行」時才開設定面板

`UIManager.Update` 的 ESC 有兩個分支：有入堆疊的視窗 → 關最上層；沒有 → 開 `_escapeRootPanel`（設定）。
第二個分支加了 **`!_inputBlocked`** 這個條件。原因是 Overlay 層的演出面板（`BossIntroPanel`、
`BloodlineIntroPanel`）**不入堆疊**，`TopStackPanel()` 看不到它們，於是會落進第二個分支——
玩家按 ESC 就能在不可跳過的演出上面疊一個設定面板。過場、教學這類「非面板但鎖著輸入」的狀態同理。
背包等視窗開著時輸入也是被擋的，但那會走第一個分支，不受影響。

### 玩家選單鎖（`UIManager.SetPlayerMenuLock`，2026-09-23）

鎖「**玩家自己按鍵打開的選單**」：背包 B、倉庫 K、鍛造 Y（`StorageBagCoordinator`）、設定 O（`SettingsLauncher`）、
沒有視窗時按 ESC 開設定（`UIManager.Update` 第二分支）。**劇情主動開的面板（對話、提示、載入頁…）不受影響**。
- 具名持有者（`HashSet<string>`，理由同 `SetExternalHold`）；static，選單啟動器比 UIManager 早跑也查得到。
- 設定面板**已經開著時 O 仍然能關**，免得卡在面板上。
- 目前唯一使用者：新手夢境教學（`DreamTutorialFlow`，owner＝`DreamTutorialFlow`），離開夢境或流程物件銷毀時解鎖。
- 作弊面板（L）、UI Demo（U）是開發工具，**刻意不鎖**。

### 打字中不吃熱鍵（`UIManager.TextInputFocused`，2026-11-15）

游標在任何 `InputField` 裡打字時為真。單鍵熱鍵（背包 B、倉庫 K、鍛造 Y、兌換所 N、燃燈記憶 J〔2026-12-17，`BurningLampMemoryLauncher`〕、設定 O、作弊 L、UI Demo U、效能面板 P 與它的 V/T/F/C/G/M）
都已經查它——兌換所的搜尋框是第一個玩家會在遊戲中打字的地方，沒擋的話搜尋「b」會順便打開背包（[PROBLEMS.md](PROBLEMS.md) **K4**）。
**新寫任何單鍵熱鍵都要加 `!UIManager.TextInputFocused`。**
  - ⚠ `pause` 要不要開，取決於**演出本身吃哪種時間**：用 `Time.deltaTime` 的（玩家動畫、`VfxInstance`、
    雷柱）暫停就會整段凍住，這時 `pause` 必須是 `false`（見 [PROBLEMS.md](PROBLEMS.md) **D14**）。
- **輸入閘門怎麼接到玩家**：`PlayerController.Update` 開頭查一次 `UIManager.IsGameplayInputBlocked`，為真就清掉移動輸入並 return（最小侵入，沒有重構玩家的 input）。**任何之後要在開 UI 時停手的系統，都查這個靜態旗標即可。**
- **多場景**：UIManager + 分層 Canvas 由 bootstrap 建一次、`DontDestroyOnLoad` 跨場景存活；切場景時自動關掉非常駐面板（實例仍快取重用）。現在是單場景、未來加場景，底層不用改。
- **解耦邊界（沿用專案紀律）**：UI 是**純呈現層**，不直接抓遊戲邏輯。資料層與呈現層分開——背包應有 `InventorySystem`（純資料：有什麼、加減、發 `OnChanged` 事件）；`InventoryPanel` 只訂閱事件重繪、操作時回呼 `InventorySystem`。這跟「彈道不算傷害」「GroundEffect 資料 vs 視覺」是同一套設計哲學。
- **美術走 Resources**：拆分小圖放 `Assets/Resources/...`，用 `UIBuilder.LoadSprite("相對路徑")` 載入（與 `WeaponSpritePath` 等同套慣例）。
- **共用遮罩（2026-06-23 改）**：只有一張 `_backdrop`。`UpdateBackdrop` 改成「只要有任一 Window 層面板要遮罩就鋪一張，並 `SetAsFirstSibling()` 放在所有視窗最底層」。因此**不論同時開幾個 Window 視窗（如倉庫＋背包並排），都只有一層遮罩、永遠在全部視窗後面**——不會卡在兩個視窗之間蓋住下面那個、也不會疊加。（早期「鋪在最上層視窗正下方」的寫法在並排時會蓋黑下面那個，見 [PROBLEMS.md](PROBLEMS.md) D5。）
- **程式建 Button 要手動指 `targetGraphic`**：`UIBuilder.Button` 在執行期建立時 Unity 不會自動指定 `targetGraphic`，需 SpriteSwap/讀 `btn.image` 時要補 `btn.targetGraphic = btn.GetComponent<Image>();`（見 [PROBLEMS.md](PROBLEMS.md) D4）。

---

## 怎麼驗證底層能動

1. 開 Unity（會自動編譯新腳本，Console 無紅錯）。
2. 把 `UIDemoLauncher` 掛到場景任一物件上、按 **Play**。
3. 按 **U**：跳出測試面板、背後變暗、遊戲暫停、玩家不能動；按 **ESC** 或「關閉」鈕收起、遊戲恢復。

---

## 待辦（背包階段才做，底層已預留接口）

- `ItemTable.csv` + `InventorySystem`（純資料層，CSV 驅動，仿 WeaponTable）。
- `InventoryPanel`（繼承 `UIPanel`，依使用者提供的設計圖 + 拆分小圖以 UIBuilder 建構）。
- ✅ 拖放（共用 `SlotDragController`）、✅ tooltip（**共用 `ItemTooltip`，背包／倉庫／鍛造同一份**，2026-09-14 抽出）——已完成。
- ✅ HUD（血球/藥水槽，走 `HUD` 層）——已完成，見 [BOTTOM_HUD.md](BOTTOM_HUD.md)。
- 待補：格子堆疊分割。（tooltip 抽共用已於 2026-09-14 完成。）

---

*建立於 2026-06-22：UI 底層框架（uGUI + code-driven，多場景常駐，視面板而定的暫停/輸入閘門）。背包為下一階段，建在本框架上。*
*2026-06-23 更新：加 `UIBuilder.InputField`；新增「共用 slot 拖放/搬運系統」(ISlotView/SlotDragController/InventoryActions/StorageBagCoordinator) 供背包與倉庫互拖；共用遮罩改為鋪在所有視窗最底層（支援並排視窗、不疊加）。見 [STORAGE.md](STORAGE.md)、[INVENTORY.md](INVENTORY.md)。*
*2026-08-07 更新：新增三個共用視覺元件——`IconFit`＋`IconFitBox`（物品 icon 依不透明內容自動正規化大小）與 `SlotOutline`（格子外框高亮，取代整片上色）。兩者都掛在既有的單一入口上（`ItemIcons.Apply` / 各面板的 hover），所以一次改全部生效。另記：**本專案是 Linear 色彩空間**，寫 UI 的半透明數值時要知道「亮色疊暗底比直覺重一倍、暗色疊亮畫面比直覺淡一倍」，見 [PROBLEMS.md](PROBLEMS.md) E11。*
*2026-08-18 更新：`SetExternalHold` 改成**具名持有者**（`Dictionary<owner, (block,pause)>`），舊的兩參數多載保留、共用一個預設 key，既有呼叫端行為不變。見上面「非面板系統的外部 hold」與 [PROBLEMS.md](PROBLEMS.md) D13/D14。*
