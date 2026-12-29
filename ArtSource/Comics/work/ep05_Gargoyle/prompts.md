# ep05〈石像鬼・姿勢很重要〉GPT 出圖紀錄

ChatGPT「燃燈劫」專案內對話「Generate Comic Image」：
https://chatgpt.com/g/g-p-6a2fa318887c819192c646ad555298a8-ran-deng-jie/c/6b336552-e750-83ee-8dc2-f85c5529631d

（完整 prompt 在上面的對話裡，這裡記重點。）參考圖 `ref_Gargoyle.jpg` 只在第一則上傳。出圖順序 1 → 2 → 3 → 4：**四格同場景時照順序出，第 1 格先定石柱、廣場和鏡位，後面都寫 same camera, same pedestal as panel N**，四格幾乎完全對齊。共 5 張（第 1 格 GPT 自己多出一版）。

| 檔案 | 內容 | 重點 |
|---|---|---|
| `gpt/p1.png` → `p1_zh.png` | 夜晚守護 | 用 GPT 的第二版（上方留白夠、嘴有張開）；`prep.py` 下移 4% 讓出對話框 |
| `gpt/p2.png` → `p2_zh.png` | 白天帥氣石像、遊客讚嘆 | `solid plain light grey carved stone, no blue glow, blank carved eyes`；`prep.py` 下移 4%，中文旁白才不會壓到帽子 |
| `gpt/p3.png` | 深夜放空挖鼻孔 | `the tip of one stone finger is clearly stuck inside one nostril, blank dull stare`；天邊只有一條橘光，太陽不露出 |
| `gpt/p4.png` | 挖鼻孔石像、小孩模仿、鴿子 | `EXACTLY the silly pose of panel 3`、遊客 `same as in panel 2` |

英文版底圖：`p2_en.png`、`p4_en.png` 整張上移 5%（`prep.py`）；第 3 格用 `crop_en`。
