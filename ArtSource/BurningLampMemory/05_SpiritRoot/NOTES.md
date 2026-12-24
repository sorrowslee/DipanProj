# 燃燈記憶 · 靈根（系列 5）

> 自動產生：`python3 tools/memory/export_artsource.py 5`。要改內容請改來源（`MemoryBloodlineTable.csv`／`MemoryLayoutTable.csv`／`readme/BURNING_LAMP_MEMORY.md`／Resources 的圖）後重跑。

## 基本

- 版型：`SpiritRoot`；背景：`UI/BurningLampMemory/Backgrounds/SpiritRoot`；天空色 #1E2440 → #080D15
- 第一階 **築基期**：`Foundation`
- 第二階 **元嬰期**：`NascentSoul`
- 第三階 **化神期**：`DivineForm`

## 設計（作者決定與原因）

**靈根（2026-12-24）**：**渡雷劫**：元嬰期渡劫快失敗，被化神期單手救下；築基期躲在一旁提心吊膽偷看。背景＝雷夜的裂岩荒原（整片相連的岩台，地平線 y≈640）、正中一道天雷柱（落點約 965,322）、左側**千年遺跡的轉角**（風化石牆＋露出的舊磚；符文＝褪色殘缺的朱砂刻痕、**不發光**，作者嫌第一版整齊發光的「像外星人的科技基地」）。**化神期**在正中平視全身、單手擋雷、一腳踩岩、輕蔑壞笑；**元嬰期**在右側重傷跪地、角質手臂撐地、吐血抬頭；**築基期**蹲在遺跡轉角，雙手扒著崩塌的矮牆頂探頭（矮牆要真的隔在他跟雷之間）。⚠ **一、三階位置綁死背景**（手要搭在牆頂、手掌要接到雷），三張都用 FullRect 匯入；腳下陰影與手上雷光烘在圖裡（遊戲面板不畫這兩樣），移動角色要用 `to_layers.py` 重出

## 三階位置（MemoryLayoutTable）

| 元素 | X | Y | H | Order | 備註 |
|---|---|---|---|---|---|
| Stage1 | 354 | 712 | 274 | 3 | 左：蹲在遺跡轉角的暗處、雙手扒著崩塌的矮牆頂探頭偷看（手要對準背景的牆頂，**位置綁定背景**） |
| Stage2 | 1562 | 704 | 308 | 2 | 右：重傷跪地、角質手臂撐著身體、吐血抬頭望向替他擋雷的化神期 |
| Stage3 | 1047 | 704 | 438 | 1 | 中：單手擋下整道天雷、一腳踩岩、輕蔑壞笑（手掌對準背景雷的落點，**位置綁定背景**；岩石在圖內，專用剪影時岩石保持彩色） |

## 表備註（MemoryBloodlineTable）

靈根（2026-12-24：渡雷劫——雷夜裂岩荒原、左側千年遺跡轉角（風化石牆＋褪色殘缺的朱砂符文、不發光）；元嬰期渡劫將敗、重傷跪地吐血；化神期單手擋下天雷、踩岩壞笑；築基期縮在遺跡轉角扒著矮牆偷看；腳下陰影、手上雷光、化神期身上的殘留電絲都已烘進圖裡；三張角色圖用 FullRect 匯入（位置綁定背景）；剪影 make_silhouette 二三階 --dark #10142C --light #46569A --rim 0.35、一階在暗牆前要淺一點 --dark #2A3766 --light #9FB0EA --rim 0.6，都 --fade 0.12；化神期腳下岩石保持彩色）

## 檔案

- `Background.png`
- `1_Foundation.png`
- `1_Foundation_sil.png`
- `2_NascentSoul.png`
- `2_NascentSoul_sil.png`
- `3_DivineForm.png`
- `3_DivineForm_sil.png`
- `Preview_Awakened.png`
- `Preview_Unawakened.png`
