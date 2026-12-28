# 燃燈記憶 · 雲龍（系列 6）

> 自動產生：`python3 tools/memory/export_artsource.py 6`。要改內容請改來源（`MemoryBloodlineTable.csv`／`MemoryLayoutTable.csv`／`readme/BURNING_LAMP_MEMORY.md`／Resources 的圖）後重跑。

## 基本

- 版型：`Cloudborn`；背景：`UI/BurningLampMemory/Backgrounds/Cloudborn`；天空色 #212A2B → #07110E
- 第一階 **蛟人**：`Jiao`
- 第二階 **螭吻**：`Chiwen`
- 第三階 **應龍**：`Yinglong`

## 設計（作者決定與原因）

**雲龍（2026-12-28）**：**水照真身**：雨後大湖，水面上是人身、水面下是真身。背景＝暗雲、神光從畫面上方灌下（光源在畫面外，**不畫裂開的雲**，作者定）、左側開小白花的草岸、遠處還有一片草地（看得出湖很大）；**湖面下一顆巨大的龍頭＝應龍的真身**，烘在背景裡（作者：畫一整條看不出氣勢，只要一顆頭，跟應龍望同一個方向）。**應龍**站在龍額頭上方、抬頭望右上的神光、無悲無喜（作者：主角是他，要莊嚴又帥氣；**少年 4.9 頭身，第一版畫成成人被退**）；**蛟人**趴在湖邊草地、手抓岸緣看呆；**螭吻**半身泡水、朝右仰頭張嘴等拋起的魚掉下來。⚠ **三階位置都綁死背景**（手抓的岸、腳下漣漪、水線倒影都烘在背景），三張用 FullRect 匯入，移動角色要改 `ui_art/cloudborn/tools/final.py` 重出

## 三階位置（MemoryLayoutTable）

| 元素 | X | Y | H | Order | 備註 |
|---|---|---|---|---|---|
| Stage1 | 366.5 | 707 | 270 | 3 | 左：趴在湖邊草地、兩手抓著岸緣、瞪大眼張著嘴看水裡的龍看呆（下緣挖成草葉形，手要對準背景的岸，**位置綁定背景**） |
| Stage2 | 1612.5 | 662 | 519 | 2 | 右：半身泡在水裡、仰頭朝右張大嘴等魚掉下來、拋魚的手還舉著（水線與漣漪、倒影烘在背景，**位置綁定背景**） |
| Stage3 | 866.5 | 506 | 448 | 1 | 中：站在水下龍頭的額頭上方、抬頭望向右上的神光、無悲無喜；**少年 4.9 頭身，不可畫成成人**（腳下漣漪烘在背景，**位置綁定背景**） |

## 表備註（MemoryBloodlineTable）

雲龍（2026-12-28：水照真身——雨後大湖、神光從畫面上方灌下罩住應龍；湖面下一顆巨大的龍頭＝應龍的真身，跟他望同一個方向（龍頭烘在背景）；蛟人趴在湖邊草地看呆；螭吻泡在水裡仰頭接魚；陰影、漣漪、倒影都烘進背景；三張角色圖用 FullRect 匯入（位置綁定背景）；剪影 make_silhouette 一階在暗地前要淺 --dark #17324A --light #6FA3BE --rim 0.45 --fade 0.1、二階 --dark #0C2030 --light #3F7C90 --rim 0.4 --fade 0.1、三階 --dark #0D1C30 --light #48708C --rim 0.35 --fade 0.06）

## 檔案

- `Background.png`
- `1_Jiao.png`
- `1_Jiao_sil.png`
- `2_Chiwen.png`
- `2_Chiwen_sil.png`
- `3_Yinglong.png`
- `3_Yinglong_sil.png`
- `Preview_Awakened.png`
- `Preview_Unawakened.png`
