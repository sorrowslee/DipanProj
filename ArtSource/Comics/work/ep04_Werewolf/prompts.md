# ep04〈狼人・太圓了〉GPT 出圖紀錄

- Q 版設定圖對話「生成狼人角色…」：https://chatgpt.com/g/g-p-6a2fa318887c819192c646ad555298a8-ran-deng-jie/c/6b334897-b2b4-83ec-8e64-15dd0d3af0d1
- 四格對話「生成第三格月亮公園漫畫」：https://chatgpt.com/g/g-p-6a2fa318887c819192c646ad555298a8-ran-deng-jie/c/6b335333-3c28-83ee-bd57-412fe1b767f0

（完整 prompt 在上面的對話裡，這裡記重點。）參考圖 `ref_Werewolf.jpg` 只在四格對話的第一則上傳。出圖順序 3 → 2 → 4 → 1。

| 檔案 | 內容 | 重點 |
|---|---|---|
| Q 版圖 | `ArtSource/Chibi/Feralborn/Werewolf.png` | 附正式基礎圖＋三張已核准 Q 版當畫風錨點，純綠底去背。GPT 自己改過一版，把露出來的人耳藏進頭髮：**看圖片檢視器的縮圖選修正版，不要抓到第一版** |
| `gpt/p1.png` | 屋頂滿月長嚎 | 一次過；左三分之一夜空、月亮偏右 |
| `gpt/p2.png` | 對荷包蛋嚎叫 | GPT 出兩版：第一版太擠、盤子貼底；採用第二版（人物小但留白夠），`crop` 局部放大 |
| `gpt/p3.png` → `p3_nodisc.png` | 傍晚公園忍耐 | 一次過；飛盤作者看不出是什麼，`prep.py` 移除，只留路燈和氣球；路燈、氣球、飛盤都寫 LARGE round pale yellow, look like full moons |
| `gpt/p4.png` → `p4_zh.png`、`p4_en.png` | 公車上對光頭嚎叫 | 一次過；上方三成多是整片天空，像沒有車頂，`prep.py` 換成車廂內牆＋天花板、補長地板，中英文各裁一張 |

英文版底圖（`prep.py` 產生）：`p1_en.png` 整張上移 5%；`p3_en.png` 左邊與地面各補 16%；`p4_en.png` 裁切位置較低。
