# ep03〈覓血者・當血族的真相〉GPT 出圖紀錄

ChatGPT「燃燈劫」專案內對話「Generate Chibi Comic Image」：
https://chatgpt.com/g/g-p-6a2fa318887c819192c646ad555298a8-ran-deng-jie/c/6b331365-18a8-83ec-ae18-59e3e1bd5cc9

（完整 prompt 在上面的對話裡，這裡記重點。）參考圖 `ref_Bloodseeker.jpg` 只在第一則上傳。共用 4 張，四格都一次過。出圖順序 2 → 3 → 4 → 1（先畫有本人的格子定角色）。

| 檔案 | 內容 | 重點 |
|---|---|---|
| `gpt/p2.png` → `p2_ext.png` | 夜晚街上找血 | 腳太貼下緣，`prep.py` 把畫面上移 8%、石板拉長補滿 |
| `gpt/p3.png` → `p3_nofork.png` | 義大利麵中毒 | `NOT a spicy reaction: no red face, no fire`；臉發青、冒綠紫煙。飛出去的叉子擋住對話框尾巴，`prep.py` 用木板蓋掉 |
| `gpt/p4.png` | 婆婆拉窗簾 | 婆婆是原創路人；手抓窗簾、頭轉向床；灰燼＋半透明靈魂；直接採用 |
| `gpt/p1.png` → `p1_bats.png` | 黑色剪影 | 左右各留 25% 純黑放兩個旁白；`prep.py` 提亮並加蝙蝠；英文版用 `p1_bats_en.png`（整張下移 10.5%，讓出上方旁白） |
