# ep02〈遊屍・交朋友〉GPT 出圖紀錄

ChatGPT「燃燈劫」專案內對話「殭屍角色設定圖」：
https://chatgpt.com/g/g-p-6a2fa318887c819192c646ad555298a8-ran-deng-jie/c/6b3231ed-63bc-83ec-a725-b727f59f76c0

（各張完整 prompt 都在上面的對話裡，這裡記重點。）參考圖 `ref_Jiangshi.jpg` 只在第一則上傳。共用 6 張：設定圖 2、四格各 1（都一次過）。

| 檔案 | 內容 | 關鍵寫法 |
|---|---|---|
| （未留檔） | 設定圖 v1，作廢 | 凸眼＋襯衫領帶＋缺牙＋掉一隻鞋，像《植物大戰殭屍》 |
| `gpt/lineup.png` | 設定圖 v2，採用 | 兩人並排同一地面線，鎖身高比例（西方殭屍高約 10%）；明列不要的特徵再給新造型：灰藍皮膚、稻草金亂髮、紫白睏眼、小虎牙、縫線臉頰、頭上 OK 繃、芥黃連帽衣、破牛仔褲、紅帆布鞋 |
| `gpt/p1.png` | 沒朋友 | 左三分之一、下 22%、頭頂上方留空；小孩躲右後方墓碑 |
| `gpt/p2.png` | 相遇 | 兩人鏡像伸手；上方四分之一留空。角色偏小，合成時用 `crop` 放大 |
| `gpt/p3.png` | 奔向彼此 | 少女漫畫粉紅背景；`face is STILL completely blank ... NOT smiling, no blush` |
| `gpt/p4.png` | 交到朋友 | 咬的是袖子布料、`NO blood, NO wound`；鼓臉頰、大圓眼、小皺眉 |
| `gpt/p4_blush.png` | 同上，採用 | 程式把臉頰的粉紅加深一點，原圖太淡、縮圖看不到 |

每格都重申：childlike chibi proportions, not older, not taller（避免少年被畫成成人）。

## 第 2 輪（作者：土地佔太多、第 1 格要有跳起來的感覺、小孩太小）

- `gpt/p1_v2.png`：重出第 1 格，小孩放大、遊屍跳起。小孩很好，但地面仍佔約 33%（prompt 寫 20% 沒用），腳離影子也太近。
- 之後不再重抽，改用 `relayout.py`：把人物從 GPT 圖去背，重擺到低地平線（地面約 21%）背景 → `gpt/p1_low.png`、`p2_low.png`、`p4_low.png`（採用）。人物像素沒有重畫，只縮放位移。
- 用法：`python3 relayout.py <gpt 資料夾> <輸出資料夾>`（需要 cv2）。
- 舊版：`gpt/p1_v1_highground.png` 等、`script_v1.json`。

> 2026-12-28 搬到 `ArtSource/Comics/work/`。文中標「作廢」「舊版」的圖（檔名含 `_v1`、第 2 篇的 `gpt/p1.png`、`script_v1.json`）沒有進 git，只留在作者 Mac 的 `TempImage/comic_work/`。

## 第 3 輪（2026-12-29 作者：咬袖子讀者看不懂，改成真的咬到手臂）

- `gpt/p4_bite.png`：第 4 格人物重出，綠幕、只有兩個人物，一次過。關鍵寫法：`sleeve has slid back to the elbow so his BARE forearm is visible`、`mouth clamped around the MIDDLE of the bare forearm`、`the boy's hand sticking out past the zombie's cheek`、`harmless cute nibble like a puppy`、`NO blood, NO wound, NO bite marks`。
- `relayout.py` 第 4 格改成：背景與枯樹取自 `p4_blush.png`，人物取自 `p4_bite.png` → `p4_low.png`。
- 咬袖子版（原圖與成品）只留在 `TempImage/comic_work/ep02_Jiangshi/`。
