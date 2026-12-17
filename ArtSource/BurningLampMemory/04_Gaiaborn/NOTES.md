# 燃燈記憶 · 土裔（系列 4）

> 自動產生：`python3 tools/memory/export_artsource.py 4`。要改內容請改來源（`MemoryBloodlineTable.csv`／`MemoryLayoutTable.csv`／`readme/BURNING_LAMP_MEMORY.md`／Resources 的圖）後重跑。

## 基本

- 版型：`Gaiaborn`；背景：`UI/BurningLampMemory/Backgrounds/Gaiaborn`；天空色 #3A3226 → #16120D
- 第一階 **石像鬼**：`Gargoyle`
- 第二階 **山嶽巨人**：`MountainGiant`
- 第三階 **泰坦**：`Titan`

## 設計（作者決定與原因）

**土裔（2026-12-17）**：背景＝翠綠山林＋瀑布（作者：荒野太荒涼，要漂亮的山脈、森林、瀑布）；左前斷石柱頂（約 x270~500、y495）、中段草原岩台＋瀑布口（前緣約 y600）。**石像鬼蹲在石柱頂**（方形圖，作者特別喜歡這個蹲姿）；**山嶽巨人＝正面上半身約 3/4、站正中、下緣壓到畫面底（Y=1080）**，像一座山脈擋在中間，剪影時就是一排山（作者指定，壓迫感）；泰坦右後全身（X=1600），角頂 y≈140 仍高過巨人山頭 y≈260，維持三階最大。背景圖頂端 170px 已壓暗，讓亮天空上的頁籤字看得清楚

## 三階位置（MemoryLayoutTable）

| 元素 | X | Y | H | Order | 備註 |
|---|---|---|---|---|---|
| Stage1 | 390 | 505 | 300 | 3 | 左前：蹲在斷石柱頂 |
| Stage2 | 930 | 1080 | 820 | 2 | 中：正面上半身像山脈擋在中間（下緣藏到畫面底） |
| Stage3 | 1600 | 1040 | 900 | 1 | 右後：從雲海立起，與遠山同高 |

## 表備註（MemoryBloodlineTable）

土裔（2026-12-17：翠綠山林＋瀑布、石像鬼蹲斷石柱、山嶽巨人正面上半身像山脈擋在正中、泰坦右後與遠山同高；背景頂端壓暗 170px 讓頁籤字看得清楚；剪影 make_silhouette --dark #17130F --light #4A4036）

## 檔案

- `Background.png`
- `1_Gargoyle.png`
- `1_Gargoyle_sil.png`
- `2_MountainGiant.png`
- `2_MountainGiant_sil.png`
- `3_Titan.png`
- `3_Titan_sil.png`
- `Preview_Awakened.png`
- `Preview_Unawakened.png`
