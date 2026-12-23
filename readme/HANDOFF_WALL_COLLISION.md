# 交接單：子彈在狹窄空間一碰牆就沒（2026-12-23；第 1 步已做、待實機，做完就封存）

> 返回 [文件總覽](README.md)。開新對話接手時：先照 `AGENTS.md` 建立概念，再讀這份；動工前把下面「待確認」問作者。

## 0. 進度（2026-12-23）

- [x] **第 1 步：共用彈道**（下面 §3 的 1、2、3）——已做，⏳ 作者實機。做法與本單原案有出入（撞牆用中心細線、不是小圓；退回點用碰撞圓中心、不是身體中心），理由見 PROBLEMS **F49**，現況看 [BALLISTICS.md](BALLISTICS.md)〈撞牆與打怪分開判定〉。
- [ ] **第 2 步：墜神爪爪陣收窄**（§3 的 4）。⚠ 第 1 步之後跟隨道是「中心細線撞牆、不滑」，窄走廊兩側那兩道仍會先消失。
- [ ] **第 3 步：墜神爪撞牆碎開**（§3 的 5）：先出預覽給作者看。
- **作者的決定**：旁邊掃到可破壞的照樣打；地上物能打壞就打壞、打不壞就停（貼地招式也一樣，不另外放行）；玩家的子彈全部滑，會反彈的與撞牆會觸發效果的除外；怪物的子彈不滑；數值全遊戲一組、不加配方欄位。
- 某張桌子要「擋人不擋子彈」不用改程式：地圖編輯器勾「可穿越」＋底下可走層塗「水／坑」（會變打不壞，怪物子彈仍被擋）。

## 1. 起因

作者實機用芬里爾專武「墜神爪(夢境)」（武器 100／配方 114，見 [BLOODLINE.md](BLOODLINE.md) §5d〈墜神爪〉）：**狹窄空間很難用，很容易打到牆就沒了**；作者說這是遊戲的一大問題，蠻多武器都不適合狹窄環境。
AI 提了幾個方向，**作者選：①撞牆用小半徑、②斜撞沿牆滑、④出生點在牆裡往回退，再加墜神爪自己的兩項**（爪陣收窄、撞牆碎開）。③「撞牆也爆一下」沒選（不要做）。

## 2. 現況（AI 查過的事實）

- 彈道是獨立套件 `BallisticsSystem/`（`Packages/manifest.json` 的 `com.sorrows.ballisticssystem`，**玩家與怪物共用**），子彈＝`BallisticsSystem/Runtime/Core/BulletInstance.cs`。
- **撞牆與打怪用同一個半徑**：`BulletInstance.Update` 每幀 `Physics2D.CircleCast(currentPos, Radius, dir, frameDist, CollisionMask)`（約第 200 行），`CollisionMask`＝環境層｜目標層；出生時 `CheckSpawnOverlap` 也用同一個 `Radius` 做 `OverlapCircleAll`（約第 161 行）。⇒ 判定半徑大的子彈離牆還很遠就先撞牆。例：墜神爪夢境版 0.6×`BulletScale` 2＝**1.2**、太歲彈 1.2、餓鬼牙符 1.6（畫面高約 10 單位）。
- `BulletInstance` 身上**沒有「哪些層是牆」的欄位**：只有 `CollisionMask`、`PierceableLayers`、`NonBounceLayers`、`HomingLayers`（＝目標層）。要分開撞牆／打怪得加一個環境層欄位（或用 `CollisionMask & ~HomingLayers` 推，但 HomingLayers 沒給時會退回 PierceableLayers，不可靠——建議發射端明確傳）。
- 已有「背後的牆不算」的處理：`IsBehindOverlap`（PROBLEMS **F31**：大判定子彈貼牆往外射一出生就自爆）。改碰撞時別把它弄壞。
- 反彈在 `Behaviors/BounceBehavior.cs`（撞到時 `OnHit` 回 true＝不銷毀）；沿牆滑可以照它的模式做成行為，或直接寫在 `BulletInstance` 的命中處理。
- 發射入口：`DipanProj_Main/Assets/Scripts/Weapon/WeaponCastService.cs`（`FireNormal`，Normal／Boomerang 共用、怪物也走這裡）；`PlayerController.cs` 還有好幾處直接 `BallisticsEngine.Spawn`（環繞、分裂迸發、子武器、拋物線…，搜 `BallisticsEngine.Spawn`）。發射端的 `CastContext` 有 `EnvLayer`。

## 3. 要做的事

1. **撞牆改用小半徑、打怪維持原半徑**（全遊戲通用，改動集中在 `BulletInstance`）：每幀兩次 cast——對環境層用小半徑（建議 `min(Radius, 0.15)`，做成可調的值）、對目標層用原 `Radius`；兩者取先撞到的。`CheckSpawnOverlap` 同理。⚠ 穿牆配方（`BlockedByEnvironment=0`）、反彈、追蹤（`HomingLayers`）、`PassThroughCurrentHit`、`RehitInterval` 的行為都要保持一樣；拋物線、雷射（`LaserBeam.cs`）各自有判定，確認要不要一起改。代價：大圖子彈貼牆飛時圖會畫進牆一點（作者知情）。
2. **斜撞沿牆滑**：入射角很斜（跟牆面夾角小於某個值，建議起手 30°，做成可調）就不消失，速度去掉法線分量、沿牆繼續飛；正面撞才停。只對「撞到環境層、而且本來會被銷毀」的情況；有反彈的照舊反彈。⚠ 防止卡在牆角無限滑（例如同一幀撞兩面、或速度降到很小就照舊銷毀）。
3. **出生點在牆裡就往回退**：發射前若出生點落在環境碰撞體內，沿「出生點 → 施放者身體中心」往回找到第一個空的點再生。放在發射端（`WeaponCastService.FireNormal`，必要時 `PlayerController` 其他 Spawn 處）或 `BallisticsEngine.Spawn` 都可以，選一個所有路徑都會經過的地方。
4. **墜神爪：爪陣收窄**（`Scripts/Weapon/ClawWaveMotion.cs` 的 `ClawLaneBehavior`）：現在三道各自判定撞牆，走廊一窄兩側那兩道先撞牆消失、只剩中間。改成：跟隨道**不自己撞牆**（只打怪），每幀往兩側探牆（raycast），可用寬度不夠就把側向偏移等比縮小、貼著兩邊牆面跟著領頭走；寬度恢復就慢慢展開回原間距。領頭（中間那道）照常撞牆（套上 1、2 之後應該就不容易撞了）。
5. **墜神爪：撞牆碎開**（`Scripts/Weapon/ClawWaveShot.cs`）：子彈因為撞牆結束時（`OnBulletEnded` 的 `BulletEndReason.Hit` 且撞的是牆），衝擊波不要只是 0.15 秒淡掉，做一下「撞上去碎開」：例如撞擊點噴一團黑霧＋碎石（已有 `ClawWaveDust`）、衝擊波往撞擊方向壓扁再散。⚠ 作者 2026-12-22 說過**時間到的收尾不要炸散、直接消失**、**不要鏡頭震動**——碎開只限撞牆那一下，份量先小，做好給作者看預覽再定。地上爪痕照樣留著。

## 4. 待確認（動工前問作者）

- **地上物（桌子、柱子、木箱）跟牆是不是同一個碰撞層？** 如果是，貼地的衝擊波（墜神爪）、岩漿柱（旱魃印）會被一張桌子擋住。若作者想要「矮的地上物不擋貼地子彈」，要看地圖編輯器怎麼標（`DipanProj_MapEditor`、`MapLoader`／`ObjectFootprint`），範圍會變大，先問。
- 1 的牆半徑、2 的滑牆角度起手值，作者實機再調；要不要做成每把武器可覆寫（配方欄位），還是全遊戲一個值。
- 2 要不要所有武器都滑（含飛劍、箭、魔法彈），還是只有某些（例如貼地的、大判定的）——預設 AI 建議全部，有怪的再排除。

## 5. 規矩提醒

- `BallisticsSystem` 是共用套件，改它＝玩家與怪物一起變；**改完要把怪物的射擊也想一遍**（`MonsterWeaponUser`、弓箭手）。
- 作者自己管 git（不要 commit／開分支）。完成後記 [PROGRESS.md](PROGRESS.md)（最新在最上）、[PROBLEMS.md](PROBLEMS.md)（這個坑值得一條：「判定半徑大的子彈在窄處一出手就撞牆」）、相關主題文件（[BALLISTICS.md](BALLISTICS.md)、[RECIPE_DESCRIBE.md](RECIPE_DESCRIBE.md)），然後把這份交接單封存。
- 編譯檢查：沒有 Unity 時可用 Roslyn（上一個對話的做法：把 `DipanProj_Main/Assets`、`DipanVfx/Runtime`、`BallisticsSystem/Runtime` 的 .cs 打包到容器編 Assembly-CSharp／Editor／Player 三組）。
- 幫作者加新資料欄位時**不要在現有資料列填預設值**（留空＝程式預設）。

## 6. 這個對話留給作者的其他待辦（不屬於本交接，順便提醒）

- 跑 **Project Tools → Sync Map Assets**（萊卡翁／芬里爾序列圖檔名換了、萊卡翁 attack 從 13 張變 12 張；catalog 還是舊的，不跑的話轉換血統後沒有圖）。
- 新手夢境已恢復正常隨機（`DreamTutorialFlow.DebugForceBloodlineId`＝0，2026-12-23 解除芬里爾暫鎖）。
- 墜神爪、大氅化狼的 shader 都還沒實機看過（見 TODO〈狂族重製〉）。
