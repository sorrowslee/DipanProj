# 燃燈記憶 · 萬魂（系列 9）

> 自動產生：`python3 tools/memory/export_artsource.py 9`。要改內容請改來源（`MemoryBloodlineTable.csv`／`MemoryLayoutTable.csv`／`readme/BURNING_LAMP_MEMORY.md`／Resources 的圖）後重跑。

## 基本

- 版型：`Soulborn`；背景：`UI/BurningLampMemory/Backgrounds/Soulborn`；天空色 #252338 → #0D0C16
- 第一階 **鬼差**：`Warden`
- 第二階 **鍾馗**：`ZhongKui`
- 第三階 **酆都大帝**：`Fengdu`

## 設計（作者決定與原因）

**萬魂（2026-12-17）**：背景＝陰間永夜：正中奈何橋（橋頂欄杆頂緣約 y408~412、x900~1040）、左前彼岸花岸、右側酆都城門＋高台（台面約 y600、x1200~1920）。故事：**鬼差在橋頂提燈往城門走、鐵鏈押著三個冤魂**（作者指定；圖下緣沿欄杆頂緣裁掉，腳藏在欄杆後——作者：腳落在橋外破綻明顯，裁掉假裝被橋柱遮住；裁切後版型數字用新可見範圍重算，畫面位置不變；原圖 `TempImage/…/soulborn/WardenSouls_full.png`）；**鍾馗在橋頭佇刀監視押解**（作者指定，退到「萬魂」標題旁）；**酆都大帝在城門前，巨大鬼手舉在胸前、掌心飄起幾縷骷髏魂魄**（作者：鬼手是最重要的特徵；先嫌一團氣功球太大，AI 用 SVG 模擬「幾縷魂魄」確認後再畫）。鍾馗、大帝圖已左右翻轉朝向畫面中央

## 三階位置（MemoryLayoutTable）

| 元素 | X | Y | H | Order | 備註 |
|---|---|---|---|---|---|
| Stage1 | 870 | 449 | 264 | 2 | 中：奈何橋頂提燈往右（城門）走、拖三個冤魂；圖下緣已沿橋欄杆頂裁掉（腳藏在欄杆後），位置數字是裁切後重算的 |
| Stage2 | 380 | 700 | 430 | 3 | 左前：彼岸花叢裡面朝奈何橋、大刀插地雙手壓刀柄，監視押解 |
| Stage3 | 1650 | 612 | 540 | 1 | 右：酆都城門前高台、巨大鬼手舉在胸前掌心飄起幾縷骷髏魂魄（綠底去背；圖已左右翻轉朝左） |

## 表備註（MemoryBloodlineTable）

萬魂（2026-12-17：陰間永夜、奈何橋＋彼岸花＋酆都城門；鬼差橋頂提燈押三冤魂往城門（腳沿欄杆裁掉）、鍾馗橋頭佇刀監視、酆都大帝城門前巨大鬼手托幾縷骷髏魂（綠底去背、降飽和 0.4）；剪影 make_silhouette --dark #0E0F1C --light #34385A）

## 檔案

- `Background.png`
- `1_Warden.png`
- `1_Warden_sil.png`
- `2_ZhongKui.png`
- `2_ZhongKui_sil.png`
- `3_Fengdu.png`
- `3_Fengdu_sil.png`
- `Preview_Awakened.png`
- `Preview_Unawakened.png`
