# 燃燈記憶 · 殭屍（系列 1）

> 自動產生：`python3 tools/memory/export_artsource.py 1`。要改內容請改來源（`MemoryBloodlineTable.csv`／`MemoryLayoutTable.csv`／`readme/BURNING_LAMP_MEMORY.md`／Resources 的圖）後重跑。

## 基本

- 版型：`Jiangshi`；背景：`UI/BurningLampMemory/Backgrounds/Jiangshi`；天空色 #2B2F2A → #121412
- 第一階 **殭屍**：`Jiangshi`
- 第二階 **毛殭**：`Maojiang`
- 第三階 **旱魃**：`Hanba`

## 設計（作者決定與原因）

**殭屍（2026-12-17）**：背景＝義莊內部、後牆中央破口透出焦土烈日（破口約 x680~1290、y140~700）。**旱魃站在破口正中背光走來**（最遠最大，剪影時最有壓迫感）；殭屍在左側**跳在半空**（腳底 Y=560 離地）；毛殭**蹲在右前方掀開的棺材上**（棺頂約 y600，毛殭圖是方形）

## 三階位置（MemoryLayoutTable）

| 元素 | X | Y | H | Order | 備註 |
|---|---|---|---|---|---|
| Stage1 | 470 | 560 | 440 | 2 | 左：跳在半空（腳底離地） |
| Stage2 | 1530 | 605 | 360 | 3 | 右前：蹲在棺材上 |
| Stage3 | 985 | 700 | 560 | 1 | 中：破口裡背光走來 |

## 表備註（MemoryBloodlineTable）

殭屍（2026-12-17：義莊＋後牆破口烈日；剪影 make_silhouette --dark #0E1517 --light #3A4C4E）

## 檔案

- `Background.png`
- `1_Jiangshi.png`
- `1_Jiangshi_sil.png`
- `2_Maojiang.png`
- `2_Maojiang_sil.png`
- `3_Hanba.png`
- `3_Hanba_sil.png`
- `Preview_Awakened.png`
- `Preview_Unawakened.png`
