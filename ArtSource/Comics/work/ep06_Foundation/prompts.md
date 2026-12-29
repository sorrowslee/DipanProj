# ep06〈築基期・萬物皆可為劍〉GPT 出圖紀錄

- Q 版設定圖對話「Generate Chibi Character Image」：https://chatgpt.com/g/g-p-6a2fa318887c819192c646ad555298a8-ran-deng-jie/c/6b336a80-cfb8-83ee-92dd-bd6e69a88974
- 四格對話「生成四格漫画第一格」：https://chatgpt.com/g/g-p-6a2fa318887c819192c646ad555298a8-ran-deng-jie/c/6b336c98-d0e8-83e8-ad37-3a8b2cacc2cc

（完整 prompt 在上面的對話裡，這裡記重點。）參考圖 `ref_Foundation.jpg` 只在第一則上傳。出圖順序 1 → 2 → 3 → 4，共 5 張（第 1 格 GPT 自己多出一版，採用人物較大的第一版）。

| 檔案 | 內容 | 重點 |
|---|---|---|
| `gpt/p1.png` | 仰望御劍仙人 | 仙人是原創路人，限定在右上角、約少年一半大 |
| `gpt/p2.png` | 劍鋪買不起 | 價牌請 GPT 畫成 `completely BLANK ... facing the viewer straight, not tilted`，字由程式 `labels` 加 |
| `gpt/p3.png` → `p3_zh.png` | 掐劍指讓掃把浮起 | `very epic mood, very ordinary broom`；人物畫得偏左，`prep.py` 下移 4%、旁白排三欄讓開馬尾 |
| `gpt/p4.png` → `p4_zh.png` | 騎掃把遇到女巫 | 女巫是原創造型（橘捲髮、紫帽、綠條紋襪、黑貓）；`prep.py` 下移 4% |

英文版底圖（`prep.py`）：`p1_en.png` 鏡頭後退 14%；`p3_en.png` 裁掉上方 10%、補長地面；`p4_en.png` 上移 4%。
