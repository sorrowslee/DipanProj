# ep08〈龍奴・我偏要！〉GPT 出圖紀錄

- Q 版設定圖重畫對話「Thrall Q版修正」：https://chatgpt.com/g/g-p-6a2fa318887c819192c646ad555298a8-ran-deng-jie/c/6b34abb8-4ed8-83ee-bbca-fd7f2832e429（2 張，採第二版；腳趾甲在本機由紅改回骨白）
- 四格對話「角色設計表生成」：https://chatgpt.com/g/g-p-6a2fa318887c819192c646ad555298a8-ran-deng-jie/c/6b34b55e-5210-83e8-9e38-126f9130e88e

（完整 prompt 在上面的對話裡，這裡記重點。）第一則上傳兩張：`ref_Thrall.jpg`（造型）＋第 7 篇第 3 格 `../ep07_Jiao/gpt/p3.png`（只當畫風範本，線條粗細和上色才會跟前幾篇一致）。出圖順序 設定圖 → 1 → 2 → 3 → 4，共 5 張，四格都一次過。

| 檔案 | 內容 | 重點 |
|---|---|---|
| `gpt/lineup.png` | 設定圖：龍奴正面、背面、客棧婆婆 | 婆婆是原創路人：黃頭巾、圓眼鏡、深綠衣、白圍裙，寫明要跟第 7 篇的賣菜婆婆不同 |
| `gpt/p1.png` | 黃昏客棧門口，回頭大吼 | 兩人對話：先說話的婆婆放左邊、龍奴放右邊，讀起來才順（四格都一樣） |
| `gpt/p2.png` | 猛扒飯 | 左右手各拿什麼都寫明；人物畫得偏小，用 `crop` 放大 |
| `gpt/p3.png` → `p3_fix.png` | 把自己纏滿繃帶 | 寫明 `clean, no blood, no wounds`；地上的繃帶捲像衛生紙，`prep.py` 把筒芯改成螺旋線 |
| `gpt/p4.png` → `p4_fix.png` | 深夜裹棉被、尾巴搖 | `prep.py` 補搖尾巴的動作線 |

每格都重申 `exactly ONE iron cuff on his right wrist`、`exactly four horns` 和 `ANATOMY CHECK`。

英文版底圖（`prep.py`）：`p1_en.png` 人物上移 9%、補石板地。第 2～4 格共用中文版底圖。

第 4 格台詞作者改成「我偏要！」＋做鬼臉：鬼臉是對話框裡的小圖示 `gpt/icon_face.png`，由 `icon.py` 程式畫（龍奴 Q 版吐舌頭），不是改 GPT 的臉。
