# 燃燈記憶 · 熾龍（系列 7）

> 自動產生：`python3 tools/memory/export_artsource.py 7`。要改內容請改來源（`MemoryBloodlineTable.csv`／`MemoryLayoutTable.csv`／`readme/BURNING_LAMP_MEMORY.md`／Resources 的圖）後重跑。

## 基本

- 版型：`Blazeborn`；背景：`UI/BurningLampMemory/Backgrounds/Blazeborn`；天空色 #1C0C09 → #020509
- 第一階 **龍奴**：`Thrall`
- 第二階 **法夫納**：`Fafnir`
- 第三階 **尼德霍格**：`Nidhogg`

## 設計（作者決定與原因）

**熾龍（2026-12-17；**2026-12-29 角色重製後整頁重做**）**：主題「同一把火」：冰封的地底，尼德霍格命火龍去燒世界樹的樹根。背景＝左邊深藍冰柱與冰山（冷）、右邊整片著火的巨大樹根（暖），**火龍與火柱畫在背景裡**（火龍臉約 x1130~1300、y40~230；擊中點約 x1605、y335）。**這頁重點是尼德霍格**（作者）：雙腿張開站在法夫納背上、一掌推向右邊的樹根、另一手垂在身側握拳、狂笑，掌心、火龍、火柱、樹根同一方向（高 480，最醒目）。**法夫納當坐騎**：放大到只露上半身、整顆頭入鏡、仰頭咆哮（頭用程式單獨抬 10°，下巴以下被說明框蓋住；右後翅膀拆出來另外擺）。**龍奴**趴在法夫納背上、手指摳進鱗片縫怕掉下去（不畫手銬鐵鍊）。順序：法夫納 1、龍奴 2、尼德霍格 3。三張圖互相疊合又綁死背景，**FullRect 匯入、不能單獨移動**。名牌：龍奴的壓在翅膀上、貼近他（作者：擋到翅膀沒關係）。腳本 `TempImage/burning_lamp_memory/ui_art/blazeborn/remake/`（`final_v10.tgz` 的 `final2.py`＝合成、`to_game.py`＝放進遊戲；舊頁在 `backup_old_page/`）。踩過的坑見〈7.11〉

## 三階位置（MemoryLayoutTable）

| 元素 | X | Y | H | Order | 備註 |
|---|---|---|---|---|---|
| Stage1 | 497 | 760 | 232 | 2 | 左下：趴在法夫納背上、手指摳進鱗片縫緊抓著怕掉下去（作者定案：不畫手銬鐵鍊） |
| Stage2 | 861 | 928 | 556 | 1 | 下：放大成山一樣的坐騎、只露上半身、仰頭咆哮，下巴以下被說明框蓋住；右後翅膀是拆出來另外擺的 |
| Stage3 | 763 | 500 | 484 | 3 | 上中（這頁重點）：雙腿張開站在法夫納背上、單掌推向右邊的樹根、狂笑，背後火龍跟掌心同方向噴火（**火龍在背景圖裡，三張角色圖與背景位置互相綁死、不能單獨移動**） |

## 表備註（MemoryBloodlineTable）

熾龍（2026-12-29 重做：同一把火——冰封地底、尼德霍格命火龍燒世界樹的樹根；法夫納放大當坐騎只露上半身、龍奴趴在他背上緊抓、尼德霍格站在背上單掌推向樹根狂笑（最醒目）；火龍與樹根大火畫在背景裡；三張角色圖用 FullRect 匯入（互相疊合、位置綁死背景）；剪影 make_silhouette 一階 --dark #4A2420 --light #C08468 --rim 0.55、二階 --dark #26110E --light #94503C --rim 0.4、三階 --dark #0E0505 --light #3E1C15 --rim 0.5，都 --fade 0.05 --alpha 0.95）

## 檔案

- `Background.png`
- `1_Thrall.png`
- `1_Thrall_sil.png`
- `2_Fafnir.png`
- `2_Fafnir_sil.png`
- `3_Nidhogg.png`
- `3_Nidhogg_sil.png`
- `Preview_Awakened.png`
- `Preview_Unawakened.png`
