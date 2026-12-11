# 血統變身演出：天雷版（2026-08-18 ～ 2026-12-11）

> ⚠️ **封存檔，不代表現況。** 2026-12-11 作者要求把變身演出中間那段「天雷＋白閃＋煙塵＋環繞電弧」換成血球，
> 現況看 [../BLOODLINE.md](../BLOODLINE.md) §5 與 [../DIPAN_VFX.md](../DIPAN_VFX.md) §4f。
> 下面是當時 BLOODLINE.md §5 從「兩段接力的表演」到「尺寸與定位」的原文照錄，留著是因為裡面有雷柱素材取捨的實測紀錄
> （雷首 1~2px 接 5~17px loop 的接縫、`capFrame` 凍住），以後若有人想把雷柱拿回來用，先看這裡。
> 素材（`Resources/VfxEffects/TransformLightning/`、VfxTable 30 煙塵、31 環繞電弧）都還在、沒刪。

---

1. **世界演出**（`BloodlineTransformFx.Play()`）：倒下 → 天雷 → 煙霧裡換外型 → 爬起。約 6 秒。
2. **立繪揭示**（`BloodlineIntroPanel`）：舊立繪斑駁剝落 → 新立繪浮現 ＋ 血統名。約 4 秒。

`BloodlineTransformFx.Play()` → 自建一個協程宿主 `BloodlineTransformFxRunner`（照 `LevelExitManjiController` 的樣板，跑完自毀）。

### ⚠ 全程遊戲是暫停的（`timeScale = 0`）

**這是刻意的，而且是整段表演最重要的一個前提。** 表演期間玩家被鎖住不能閃避，
不凍住世界的話怪物會照打、玩家可能在變身途中被打死（那會變成「屍體爬起來」，
而且死亡流程和演出的輸入鎖會打架）。

代價是**每一個計時器都必須換成 unscaled**。漏掉任何一項，那一項就會整段凍在第一格：

| 元件 | 開關 |
|---|---|
| 玩家倒下／趴地／爬起 | `PlayerAnimator.UnscaledPose`（只影響姿勢表演，走路待機仍吃 `Time.deltaTime`） |
| 煙塵、環繞電弧 | `VfxInstance.Unscaled` |
| 拼接雷柱 | `SegmentedLightningColumn.Unscaled` |
| 演出協程的等待 | `BloodlineTransformFxRunner.Wait()`（直接寫死 unscaled） |
| 立繪面板 | 整支面板本來就全 unscaled（同 `BossIntroPanel` 慣例） |
| 螢幕震動、白閃 | **本來就是 unscaled**，不用動 |

這幾個 `Unscaled` 旗標**預設都是 false**，所以一般戰鬥特效的行為完全沒變。

> 2026-08-19 之前是反過來的：`SetExternalHold` 的 pause 傳 `false`、全部吃 `Time.deltaTime`。
> 那時的註解會告訴你「pause 必須是 false」——那句話現在是錯的，見 [PROBLEMS.md](PROBLEMS.md) **D15**。

### 橫跨兩段的輸入鎖

世界演出與立繪面板**各自也會鎖自己那一段**，但真正保證「中間不會有一幀鬆手」的是
`BloodlineSystem` 掛的具名 hold `"BloodlinePerformance"`——從 `TryDrink` 成功的那一刻，
一路壓到立繪面板淡出結束為止。

為什麼需要這一層：世界演出的 `finally` 是**先 `ReleaseHold()` 再回呼**，而面板要延一幀才開得起來
（避免 `OnClose` 重入，見 PROBLEMS D8）。中間那一兩幀若沒人壓著，`timeScale` 會彈回 1、
玩家可動、怪物動一下——會看得出來卡一格。

### 時間軸：世界演出（約 6 秒）

| 時間 | 事件 |
|---|---|
| 0.00s | 關掉所有面板 → 掛輸入鎖 **＋ 暫停遊戲**（之後全程 unscaled 計時） |
| 0.00s | 玩家 `dead` **正向**播放，倒下（25 幀 @12fps ≈ 2.08s） |
| 2.08s | 趴地定格；雷柱從畫面外生成 |
| 2.20s | **擊中**：螢幕震動 0.25s + 白閃（0.05 進 / 0.20 退） |
| 2.25s | 煙塵爆開（放大到玩家身高 ×1.6）+ 環繞電弧亮起 |
| 2.58s | 煙最濃 → **換成新血統，仍趴著**（新外型的序列圖與揭示面板立繪在 0.00s 起就由 `BloodlineSystem.PrewarmTransform` 分幀預熱，這一刻只剩建 Sprite，不再卡，見 PROBLEMS E47） |
| 2.95s | 煙塵播完消散，露出新外貌 |
| 2.95s | 電弧殘留繼續繞 0.60s |
| 3.75s | 倒播 `dead`，爬起來（≈ 2.08s） |
| 5.83s | 世界演出結束 → **交棒給立繪揭示面板**（暫停不解除） |

**節奏與外觀常數全部集中在 `BloodlineTransformFxRunner` 檔頭**，要調快慢改那幾個數字就好。

### 素材

| 用途 | 位置 | 幀數 | 來源包 |
|---|---|---|---|
| 雷柱（**整根都用這個**，tileable） | `Resources/VfxEffects/TransformLightning/Loop/Loop_01~08` | 8 | Super Pixel Fantasy FX Pack 2 |
| ~~雷柱頂端雷首~~（**未使用**，留著備用） | `Resources/VfxEffects/TransformLightning/Start/Start_01~02` | 2 | 同上 |
| 煙塵 | `Resources/VfxEffects/TransformSmoke/`（VfxTable **30**） | 10 | Smoke Bursts |
| 環繞電弧 | `Resources/VfxEffects/TransformAura/`（VfxTable **31**） | 22 | Super Pixel Effects Pack 3 |

原始素材包保留在 `DipanProj_Main/血統特效/`（**在 Assets 外面**，不會被 Unity 匯入）。

**雷柱三段素材一個都沒用到頂端，整根都是 `loop`**（2026-08-18 實測後改的）：

- `end` 不用：實測它與 `start` 是**同兩張圖反過來**，而且是「快消散的細電光」。既有的九霄雷獄早就註記過
  「end 會突然收細」。
- `start`（雷首）**也不用**——這是實機看過才發現的。量出來的數字說明一切：

  | | 不透明像素 | **接縫處的邊緣寬度** |
  |---|---|---|
  | `Start` | 193 / 428 | **1~2 px** |
  | `Loop` | 1262~2039 | **5~17 px** |

  一根 1~2px 的髮絲接在 5~17px 的粗電柱上頭，接縫非常明顯。**還有第二個原因**：`capFrame` 的算式是
  `floor(elapsed × fps × 0.35)`，雷首只有 2 張、約 0.15 秒就播到底然後**整段凍住**，
  底下的 loop 卻在跑 8 幀循環——變成一根靜止的髮絲蓋在閃爍的柱子上。

  純 loop 沒有這兩個問題：loop 本身**上下貫穿、可平鋪**，疊起來零接縫；而柱頂本來就延伸到畫面外
  （`topY` 取視窗上緣再往上 12%），所以也不會看到「斷頭」。

  素材都還留在 `Resources/VfxEffects/TransformLightning/Start/`，想試回來只要把 `LightningStyle`
  的第一個參數填回路徑、第三個參數填 2 即可。**九霄雷獄維持原樣**（它節奏短、雷首多半落在畫面外）。

排序層：雷柱 22000 < 電弧 22050 < 煙塵 22100（煙要蓋在最上面，才藏得住換裝那一刻）。⚠ 都必須 ≤ 32767，見 PROBLEMS E4。

### 尺寸與定位

- **一切尺寸都乘上 `max(變身前 BodyScale, 變身後 BodyScale)`**。只用變身前的話，換成更大的血統時，
  煙霧散開前那一段會露出新外型的頭尾。
- 煙霧與電弧的覆蓋高度 = `max(目前實際畫出來的高度, 站立高度 × 體型倍率)`；
  前者反映當下姿勢（趴著時比較矮），後者保證換成更大的血統仍蓋得住。
- **位置一律走 §2「位置要用哪個座標」那三個屬性**：雷擊點用 `PlayerController.FeetWorldPos`
  （對準腳），煙霧與電弧用 `BodyCenterWorldPos`（罩住身體），覆蓋高度用 `VisibleBodyHeight`。
  ⚠ **不要用 `transform.position`**（那是畫布中心，拿它當擊中點電柱會停在胸口／肩膀高度，實測症狀），
  也**不要自己讀 `SpriteRenderer.bounds`**（含不含透明留白沒有保證）。詳見 [PROBLEMS.md](PROBLEMS.md) **E14**。
- ⚠ 倒地期間這三個屬性查的是 **Dead 的幾何**，而 dead 的**第一幀還站著**——2026-11-09 前 Dead 幾何量的是第一幀，身體中心＝站姿半身高，煙塵與電弧就飄在趴著的身體上方（作者回報「爆炸比玩家高一些」；之前換外型會卡一下，這個偏差被卡頓蓋過去沒人注意）。現在 `PlayerAnimator.CacheGeometry` 的 Dead 改量**最後一幀（趴姿）**（`PlayerSpriteLibrary.TryGetVisibleBoxLastFrame` → `MapSpriteLoader.GetFrameAlphaBox`）；sprite 的 pivot 仍用第一幀算，不受影響。

