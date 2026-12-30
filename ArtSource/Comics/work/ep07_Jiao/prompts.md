# ep07〈蛟人・長角了！〉GPT 出圖紀錄

- 設定圖＋四格都在同一個對話「生成角色立繪」：https://chatgpt.com/g/g-p-6a2fa318887c819192c646ad555298a8-ran-deng-jie/c/6b349bc2-4994-83ec-a440-cf1978a47a3f

（完整 prompt 在上面的對話裡，這裡記重點。）參考圖 `ref_Jiao.jpg` 只在第一則上傳。共 10 張：設定圖 1、第 1 格 2、第 2 格 2、第 3 格 2＋重畫 1、第 4 格 1＋換背景 1。

| 檔案 | 內容 | 重點 |
|---|---|---|
| `gpt/lineup.png` | 並排設定圖：蛟人正面、蛟人背影、爸爸、媽媽 | 爸媽同族但**都沒有角**；背影先在這裡定好，第 4 格才有依據。腫包畫得像紅珠子，後面各格改寫法 |
| `gpt/p1.png` → `p1_zh.png` | 晚上趴在湖邊照水面、摸頭頂 | 寫明這格 `NO bump`。GPT 出兩版：第一版人物大但**多畫了一隻手**（趴著、撐下巴、摸頭共三隻），作者審稿才抓到；改用第二版，`prep.py` 裁切放大 |
| `gpt/p2.png` → `p2_red.png` | 早上摸到腫包 | 腫包寫法：`dome of swollen SKIN growing out of the scalp ... NOT a ball, NOT a cherry, NOT a horn, not glassy`；採第二版 |
| `gpt/p3.png` → `p3_red.png` | 在城裡跳起來歡呼 | 第一版是站著指腫包，跟第 2 格幾乎一樣，作者要求改。重畫寫明 `BOTH arms thrown wide ... NO hand touches his head`、`eyes squeezed shut`、`ANATOMY CHECK: exactly two arms`；背景改城鎮，`softer, paler, lower-contrast` 才不搶人物 |
| `gpt/p4.png` → `p4_red.png` | 前景爸媽對話，後方蛟人背影 | 爸媽 `turned toward EACH OTHER`，臉才看得到；後來只換背景：`keep ALL CHARACTERS EXACTLY THE SAME ... Only two changes`，人物沒有跑掉 |

本機小修（`prep.py`）：第 1 格裁切放大；第 2～4 格腫包偏膚色、縮圖看不清楚，只把腫包加紅並調成同色；第 3 格下移 2.5%。

英文版底圖（`prep.py`）：`p1_en.png` 同一張圖改裁低一點，倒影不被旁白蓋到；`p3_en.png` 上移 6.5%，底部石板拉長補滿。第 2、4 格共用中文版底圖。
