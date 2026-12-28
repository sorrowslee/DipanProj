# 燃燈記憶 · 天使（系列 11）

> 自動產生：`python3 tools/memory/export_artsource.py 11`。要改內容請改來源（`MemoryBloodlineTable.csv`／`MemoryLayoutTable.csv`／`readme/BURNING_LAMP_MEMORY.md`／Resources 的圖）後重跑。

## 基本

- 版型：`Angelborn`；背景：`UI/BurningLampMemory/Backgrounds/Angelborn`；天空色 #3A2E3A → #140F16
- 第一階 **神諭者**：`Oracle`
- 第二階 **戰天使**：`Angel`
- 第三階 **路西法**：`Lucifer`

## 設計（作者決定與原因）

**天使（2026-12-17）**：背景＝天穹被撕裂：右半天堂（白玉金天門、右上光束、右前白玉平台與階梯，台面約 y600~690、x1220~1920）、左半深紅紫裂隙（落黑羽、左側斷岩台面約 y600~620、x260~750）、中間雲海由暗轉亮；背景圖頂端已壓暗。**神諭者在天門前平台高舉十字杖仰望祈禱**；**戰天使在中間雲海上展翼懸停，頭朝左（禦敵方向）伸掌禁止通行、劍尖朝下**（作者指定朝左；原圖直接左右翻轉）；**路西法在左側斷岩上：身體 3/4 朝左、背對天門，雙手抱胸，只轉頭斜瞄天門冷笑；黑翼、白翼分屬身體兩側、從背上往左右分開成 V 字**（作者逐點指定，見 §6.1 翅膀一條；綠底去背）。路西法高 520（作者嫌 620 太大隻）

## 三階位置（MemoryLayoutTable）

| 元素 | X | Y | H | Order | 備註 |
|---|---|---|---|---|---|
| Stage1 | 1600 | 650 | 360 | 3 | 右：天堂白玉平台、天門前，高舉十字杖仰望祈禱（朝左） |
| Stage2 | 1075 | 470 | 400 | 2 | 中：雲海上空展翼懸停、朝左（禦敵方向）伸掌禁止通行、劍尖朝下（原圖左右翻轉） |
| Stage3 | 520 | 625 | 520 | 1 | 左：天穹裂隙斷岩上，身體 3/4 朝左背對天門、雙手抱胸、轉頭斜瞄天門冷笑；黑白雙翼左右分開（綠底去背） |

## 表備註（MemoryBloodlineTable）

天使（2026-12-17：天穹撕裂——右天堂白玉天門、左深紅裂隙斷岩；神諭者天門前平台高舉十字杖祈禱、戰天使雲海上展翼懸停朝左伸掌禁行（原圖左右翻轉）、路西法斷岩上背對天門抱胸回頭冷笑、黑白雙翼左右分開（綠底去背）；背景上緣壓暗；剪影 make_silhouette --dark #15131A --light #4A4458）

## 檔案

- `Background.png`
- `1_Oracle.png`
- `1_Oracle_sil.png`
- `2_Angel.png`
- `2_Angel_sil.png`
- `3_Lucifer.png`
- `3_Lucifer_sil.png`
- `Preview_Awakened.png`
- `Preview_Unawakened.png`
