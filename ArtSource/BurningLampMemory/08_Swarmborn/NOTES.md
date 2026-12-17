# 燃燈記憶 · 蟲族（系列 8）

> 自動產生：`python3 tools/memory/export_artsource.py 8`。要改內容請改來源（`MemoryBloodlineTable.csv`／`MemoryLayoutTable.csv`／`readme/BURNING_LAMP_MEMORY.md`／Resources 的圖）後重跑。

## 基本

- 版型：`Swarmborn`；背景：`UI/BurningLampMemory/Backgrounds/Swarmborn`；天空色 #2C3320 → #10130B
- 第一階 **寄生體**：`Parasite`
- 第二階 **獵殺者**：`Ravager`
- 第三階 **蟲皇**：`SwarmEmperor`

## 設計（作者決定與原因）

**蟲族（2026-12-17）**：背景＝蟲群吞沒的廢墟城市（黃綠病態天空＋紫色菌毯），正中一隻**蟲甲巨爪籠**：一束爪根往上張開四根爪，外側爪尖幾乎碰到畫面頂，爪籠正中一個小台（台面約 x855~1055、y525）。**蟲皇連骨王座畫在同一張圖**、坐在小台上（H250，寬度不能超過台面，作者：座位比基座大會像要掉下去）；獵殺者左側從崩塌大樓撲下（半空）；寄生體右前街上彎腰抓頭。作者回饋：第一版巢塔平台「王座不霸氣、像坐在不高的地方」⇒ 作者口述、AI 用 SVG 拉構圖草稿確認（王座在爪籠橢圓中間、爪子快碰到頂）→ GPT 依灰階構圖草稿＋原背景重畫，岩石／蟲甲兩版，作者選蟲甲

## 三階位置（MemoryLayoutTable）

| 元素 | X | Y | H | Order | 備註 |
|---|---|---|---|---|---|
| Stage1 | 1510 | 730 | 390 | 3 | 右前：街上彎腰抓頭、正在被寄生 |
| Stage2 | 480 | 570 | 300 | 2 | 左：從崩塌大樓邊緣往右下撲（半空） |
| Stage3 | 955 | 532 | 250 | 1 | 中：蟲甲巨爪籠正中的小台上坐骨王座（王座畫在圖裡；寬度不超過台面約 x855~1055） |

## 表備註（MemoryBloodlineTable）

蟲族（2026-12-17：蟲群吞沒的廢墟城市＋正中蟲甲巨爪籠；蟲皇連骨王座坐在爪籠小台上、獵殺者左側撲下、寄生體右前彎腰抓頭；剪影 make_silhouette --dark #150E1A --light #43304F）

## 檔案

- `Background.png`
- `1_Parasite.png`
- `1_Parasite_sil.png`
- `2_Ravager.png`
- `2_Ravager_sil.png`
- `3_SwarmEmperor.png`
- `3_SwarmEmperor_sil.png`
- `Preview_Awakened.png`
- `Preview_Unawakened.png`
