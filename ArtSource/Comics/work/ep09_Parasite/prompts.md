# ep09 寄生體〈兩隻手才做得到的事〉GPT 出圖紀錄（2026-12-30）
同一個 GPT 對話連續出圖。第一則上傳 `ref_Parasite.jpg`（決定造型）＋ep08 第 2 格（只決定畫風）。

## 固定要求（每格都寫）
- 頭髮：`BLACK, very dark neutral charcoal black with soft cool grey highlights, NOT brown`（不寫會變棕色）
- 巨爪：`ENORMOUS, as big as his whole head, thick purple armored forearm, spikes, long fingers with big curved bone tips, long curved bone blade hanging from the wrist`（不寫會縮成小手套，笑點就沒了）；只在左手＝畫面右側
- 比例：`only about TWO AND A HALF heads tall, big round head about 40 percent of his height`（第一張設定圖畫成三頭半，重出一次）
- 上方 36～40% 留素背景、左側約 22% 不放東西（旁白）、背景 softer / paler / lower-contrast
- `ANATOMY CHECK: exactly one normal human hand and exactly one giant claw hand, exactly two legs`、`NO speech bubbles, no text`

## 各格重點
1. 早晨臥室，嶄新米白外套（空白吊牌），右手捏拉鍊，左袖被撐成碎條、骨刃把前襟斜劃開，低頭嚇呆。先出過小爪版，配合第 2 格重畫；用該則第二版。
2. 漢堡店桌後，右手半個漢堡，巨爪高舉、爪尖串著壓扁的另一半，滿臉醬、頭上一片生菜、閉眼含淚。先出小爪版，再請它「only correction: claw far TOO SMALL」。
3. 公園合照，閉眼大笑比愛心：右手是小半顆、巨爪是超大半顆；右邊小女孩（原創：棕短髮、黃星髮夾、藍吊帶裙）後仰嚇到，沒被碰到。
4. 夕陽公園長椅，用一根爪尖輕抓橘貓下巴，骨刃朝外；右邊貓咪排隊到遠處。用該則第二版，合成時 crop [0.10, 0.07, 0.90]。

## 英文版
- 第 1 格：爪尖貼底，旁白改放最上方整條，姓名牌放第二列右側。
- 第 2 格：`prep.py` 產 `gpt/p2_en.png`（頂端切 6%、桌面往下拉長），旁白才不會壓到盤子。
