# 燃燈記憶 · 獵魔人（系列 15）

> 自動產生：`python3 tools/memory/export_artsource.py 15`。要改內容請改來源（`MemoryBloodlineTable.csv`／`MemoryLayoutTable.csv`／`readme/BURNING_LAMP_MEMORY.md`／Resources 的圖）後重跑。

## 基本

- 版型：`Hunterborn`；背景：`UI/BurningLampMemory/Backgrounds/Hunterborn`；天空色 #2D191C → #181619
- 第一階 **守夜人**：`Hunter`
- 第二階 **凡赫辛**：`VanHelsing`
- 第三階 **維達爾**：`Vidar`

## 設計（作者決定與原因）

**獵魔人（2026-12-17）**：背景＝北境雪原血色極光：左廢教堂（殘牆積雪頂約 y372）＋墓園鐵門、右芬里爾巨狼屍骸（下顎長牙尖約 y568）。**守夜人縮小（100）在殘牆積雪頂單膝端弩警戒**；**凡赫辛（195）背靠鐵門前大雪堆坐著、單手舉銀杯飲酒、巨弩擱身旁**——第一次放上去像浮在半空，作者要求**整張背景重畫加雪堆**（不准另畫雪堆貼上去；GPT 拿原背景＋紅框標示圖重畫，比對殘牆／狼牙／狼頭位移 0）；**維達爾（328）抬起的腳踩在狼下顎左側長牙尖上**、雙手按插地符文巨劍。三人大小都是作者逐次指定（凡赫辛 260→195、維達爾 410→328）。標題三字 ⇒ Title fs125、Sub 移 y620 才不壓到面板

## 三階位置（MemoryLayoutTable）

| 元素 | X | Y | H | Order | 備註 |
|---|---|---|---|---|---|
| Stage1 | 450 | 372 | 100 | 1 | 左上：廢教堂殘牆積雪的頂上單膝跪地端弩、遠遠警戒（作者指定位置，縮小） |
| Stage2 | 545 | 690 | 195 | 3 | 左前：背靠鐵門前的大雪堆坐著歇息、單手舉銀酒杯飲酒、巨大十字弩擱在身旁（作者指定姿勢） |
| Stage3 | 1149 | 626 | 328 | 2 | 右後：站在芬里爾被撕開的下顎尖牙間（巨狼屍體＝背景、狼頭在他右後方露出）、雙手按插地符文巨劍、朝左冷視 |

## 表備註（MemoryBloodlineTable）

獵魔人（2026-12-17：北境雪原血色極光——左廢教堂與墓園鐵門、右芬里爾巨狼屍骸；守夜人＝殘牆積雪頂上單膝端弩遠遠警戒（縮小）、凡赫辛＝背靠鐵門前大雪堆坐著單手舉銀杯飲酒、巨弩擱身旁（背景重畫加雪堆以免浮空）、維達爾＝抬腳踩在狼下顎左側長牙尖上、雙手按插地符文巨劍（作者指定構圖）；標題三字縮 fs125、副標移 y620；剪影 make_silhouette --dark #10141A --light #3A4452）

## 檔案

- `Background.png`
- `1_Hunter.png`
- `1_Hunter_sil.png`
- `2_VanHelsing.png`
- `2_VanHelsing_sil.png`
- `3_Vidar.png`
- `3_Vidar_sil.png`
- `Preview_Awakened.png`
- `Preview_Unawakened.png`
