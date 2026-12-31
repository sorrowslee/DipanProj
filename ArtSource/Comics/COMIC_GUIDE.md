# 燃燈劫 Q 版四格漫畫製作規範

> 宣傳用 Q 版四格漫畫（發在臉書／IG／Threads）。本文件是**做下一篇前必讀**：作者已定的規則、製作流程、工具用法，以及前十一篇〈年・跨年〉〈遊屍・交朋友〉〈覓血者・當血族的真相〉〈狼人・太圓了〉〈石像鬼・姿勢很重要〉〈築基期・萬物皆可為劍〉〈蛟人・長角了！〉〈龍奴・我偏要！〉〈寄生體・兩隻手才做得到的事〉〈鬼差・到底誰帶誰〉〈靈狐・絕對找不到〉（2026-12-28～31）踩過的坑。
> 角色個性見 `ArtSource/Chibi/PERSONALITY.md`，Q 版角色圖見 `ArtSource/Chibi/<系列>/<Key>.png`。

---

## 0. 給新視窗的 AI：先看這裡

1. **討論中不要動工**。劇本、文字、規格全部談完，作者明確說「開始」才出圖、才合成。作者補需求時不要先做。
2. 一次只做一篇：先出劇本給作者審 → 作者說開始 → GPT 出 4 格 → 合成中文版給作者審 → 審過再出英文版。
3. 出圖前先照第 5 節規劃好每格的「放字區」。第 1 篇就是因為沒先留位置，第 1 格得重出一次。
4. 最新的完整範例在 `ArtSource/Comics/work/ep02_Jiangshi/`：`script.json`（腳本表，含雲朵框、中英文分開微調）和 `prompts.md`（出圖重點），照著改最快。同一格要放兩個旁白、或要在 GPT 圖上小修（提亮、去雜物、補地面），看 `work/ep03_Bloodseeker/` 的 `script.json` 和 `prep.py`。
5. 作者說「開始」之後，GPT 出的圖如果造型像現成作品、或做法跟談好的不同，要主動講，不要默默換掉。

---

## 1. 檔案位置（2026-12-28 搬家：全部進 git，都在 `ArtSource/Comics/` 底下）

```
ArtSource/Comics/
├─ COMIC_GUIDE.md                     本規範
├─ original/                           **成品原圖** ep<兩位數編號>_<角色Key>_zh.png／_en.png（例 ep01_Nian_zh.png；約 4MB，當備份，不直接拿去發）
├─ publish/                            **發布用壓縮版**（約 2MB，發文一律用這裡的）；依語言分開，作者 2026-12-30 定
│  ├─ tw/                             中文版 ep…_zh.jpg
│  └─ en/                             英文版 ep…_en.jpg
├─ tools/
│  ├─ compose_comic.py                合成程式（所有篇共用）
│  ├─ export_comic.py                 壓縮程式：原圖 → publish/tw/、publish/en/（看檔名結尾 _zh／_en 自動分）
│  └─ fonts/                          合成用字型 3 個（繁中子集）
└─ work/ep<編號>_<角色Key>/           每篇工作檔
   ├─ ref_<Key>.jpg                   上傳給 GPT 的參考圖
   ├─ gpt/                            採用的 GPT 圖（p1~p4；兩個角色以上另有 lineup.png）
   ├─ script.json                     腳本表（文字、位置、字級）
   └─ prompts.md                      出圖 prompt 紀錄
```

- **舊位置 `TempImage/comic_work/` 已停用**，那裡只剩作廢圖和暫存（不進 git，可整個刪）。看到舊文件或舊對話寫那個路徑，一律改看這裡。
- **最外層只放本規範和四個資料夾**（`original/`、`publish/`、`tools/`、`work/`），圖不要散在外面（作者 2026-12-29 定）。
- **進 git 的只有「重做這一篇需要的東西」**：採用的圖、它的來源圖、腳本表、prompt 紀錄。作廢的試畫、預覽縮圖、比對圖一律放 `TempImage/comic_work/ep<編號>_<Key>/`，不要放進 `work/`。
- 做新的一篇：在 `work/` 開新資料夾，複製上一篇的 `script.json` 來改。**不要複製合成程式**，要加功能就改 `tools/compose_comic.py`，改完把已完成的每一篇重合成一次、確認沒被影響。
- 字型：`tools/fonts/` 是 Noto Sans／Serif CJK TC（SIL OFL 授權，可自由使用散布）的子集，含所有常用與次常用漢字、標點、注音、英數；程式只讀這裡、不找系統字型，每台機器輸出都一樣。出現方框＝遇到子集沒有的極罕用字，再補字型。
- AI 不主動 commit（AGENTS 鐵則），做完提醒作者有新檔案待提交。

---

## 2. 版型

- 正方形 2×2，成品 2100×2100（每格 1000×1000，外框留白 36、格間距 28、格框線 7）。
- **閱讀順序是 Z 字**：左上 1 → 右上 2 → 左下 3 → 右下 4。2026-12-28 統一改成這樣，原本的「左上1→左下2→右上3→右下4」已廢除。理由：台灣、歐美讀者橫書由左往右，看 2×2 都會走 Z 字，舊順序會讓人讀錯格、笑點亂掉。
- 每格右下角有白底黑框的圓形格號（程式畫），格號附近別放字。

---

## 3. 內容規則

- **前 60 篇**＝20 個血統系列 × 3 階，**每個角色一篇專屬介紹篇**：整篇只有這個角色，其他角色不進場（第 1 篇本來想讓饕餮在最後一格出現，作者要拿掉）。60 篇介紹完才做角色串場。
- 例外：作者自己安排的**路人配角**可以進場（第 2 篇的西方殭屍、躲起來的小孩）。有戲份的配角也放姓名牌，只寫名稱（「西方殭屍」／*Zombie*），群眾不放。AI 不要主動加其他血統角色。
- 配角要**原創造型**。第 2 篇西方殭屍第一版（凸眼、襯衫領帶、缺牙、掉一隻鞋）太像《植物大戰殭屍》，換掉了；prompt 要明列「不要的特徵」再給新造型。
- 血統角色在漫畫裡是**獨立角色**，跟主角無關。劇透無所謂。
- 題材從 `PERSONALITY.md` 的「反差」「梗例」挑，反差要一格就看得懂。
- **開工前先查有沒有 Q 版圖**（2026-12-29 清點）：60 個血統角色有 54 個，只缺機甲三階、女妖三階（這兩個血統還沒重製，等重製完再畫）。龍奴 2026-12-30 已照新造型重畫。缺的話先出 Q 版圖給作者看過，才畫四格；個性一併補進 `PERSONALITY.md`。
- **出新 Q 版圖的做法**（第 4 篇狼人）：GPT 附兩張參考——正式基礎圖（決定造型）＋三張已核准 Q 版並排（決定畫風與頭身比）；純綠底，`TempImage/chibi_work/cut_key.py <in> <out> green` 去背（縫隙常殘留綠色；角色本身沒有綠色時，把「綠＞紅、藍較大者」的像素壓回去，再放到紫底上放大檢查；`TempImage/chibi_work/remake8/finish.py <Key>` 把去背、挖暗綠縫隙、置中、出紫底檢查圖一次做完），成品 1254×1254、角色高約 1200，存 `ArtSource/Chibi/<系列>/<Key>.png`。畫風參考要挑同類的：怪物型用毛殭／年／血獸，三階用該隱／饕餮／尼德霍格，一階用築基期／狼人／覓血者。GPT 容易把顏色畫暖（黑髮變棕、白袍變米黃），prompt 直接寫冷色和「not brown」。
- `PERSONALITY.md` 檔頭還有 3 個「待作者決定」沒定（一階長主角臉的梗、同系列三階的關係、三階要不要搞笑）。碰到相關題材時先問作者。

---

## 4. 文字元素（全部由合成程式畫，GPT 不畫任何字）

### 4.1 姓名牌
- 每篇裡，每個角色**第一次出現的那一格**放一個；同篇第二次以後出現就不放。
- 樣式：**黑底白字、直角長方形**（米白細邊）。不用圓角、不用紅底。腳本表寫 `"style": "dark"`。
- 文字：**血統＋階數＋一格空白＋名稱**，例「暴食二階 年」。英文寫成 `<系列英文> Tier <羅馬數字>  <名稱>`，例 `Gluttonborn Tier II  Nian`。名稱太長就縮字級（`size`）。
- 名稱以 `BloodlineTable.csv` 的 `DisplayName`、`tools/memory/promo_en.csv` 為準，**不要拿檔名（Key）當英文名**。2026-12-28 改過三個，避免血統名跟角色名重複：「殭屍一階 遊屍」`Jiangshi Tier I  Wandering Corpse`、「獵魔人一階 守夜人」`Hunterborn Tier I  Nightwatcher`、「天使二階 戰天使」`Angelborn Tier II  War Angel`。
- 位置**不固定**：每格看構圖和文字遮擋決定，**不能遮到圖**。優先放在角色頭頂上方的空背景，所以出圖時頭頂要留空（第 5 節）。
- 試過但被否決的：放在角色右下角（遮到東西）、放格子下方正中間（不好看）、無框描邊白字（作者選了黑底）。

### 4.2 旁白
- **中文版**：直書，米白底黑框直條，放在格子**左上**（字由上往下、欄由右往左，每欄最多 8 字）。兩句話時盡量寫成每句 8 字以內、不加標點，剛好一句一欄，不會斷在怪地方。
- **英文版**：**橫式長方形**，放在格子**下方**，避開右下角格號（下方有不能蓋的重點時，那一格可改放最上方，例：第 9 篇第 1 格），**最多兩行**（程式會自動縮字到兩行內）。**框寬依字數縮**，右邊不留空白（作者 2026-12-28 定，跟中文版一樣）。同一篇裡每格英文旁白都放同一個位置（`narration_box_en: [0.03, 0.985, 0.83]`，貼近下緣才不會蓋到腳和影子；第 1 篇是舊值 0.965）。
- 英文旁白曾經放在左上、做成窄框，作者否決：英文橫書就該是橫的長方形。
- 旁白框跟姓名牌要一眼分得出來：旁白米白底，姓名牌黑底。
- **同一格可以放兩個旁白**（第 3 篇第 1 格，用 `narrations`）：中文左上一個、右側低一點再一個，左高右低才讀得對；英文上方一個、下方一個。英文兩個橫框佔掉上下，圖要另備一張往下移的（`img_en`）。
- 英文單行放得下就寫單行（44 級字約 38 個字母，最大寬 0.87）：兩行框頂在 0.835，會蓋到站著的角色的腳，單行只到 0.89。字被程式縮小時，先改短句子或用 `\n` 指定斷行，不要讓同一篇的旁白有大有小。
- 旁白不需要每格都有，第 1 篇只有第 1、2、4 格有，第 3 格（高潮）沒有。

### 4.3 對話框
- 程式畫的白色橢圓，尾巴指向說話的嘴。尾巴座標可以超出 0~1，代表畫外音（例 倒數聲從格子上方傳來）。
- 樣式：`talk`（一般）、`whisper`（小聲，外觀同 `talk`，原本的內圈灰線 2026-12-28 拿掉）、`shout`（爆炸框）、`think`（**內心話**：雲朵框＋一串小圓點，`tail` 是最小那顆圓點的位置，放在頭旁邊；離雲朵至少約 0.1，不然圓點會擠成一團）。
- **框和尾巴裡面不能有任何線**（作者 2026-12-28 定，之後每篇都要）。程式把框和尾巴當同一個形狀描邊：先全部描黑、再全部填白。改 `draw_bubble` 時不要改回「各畫各的再用白色蓋」，一定會漏線。
- 尾巴尖端停在臉旁邊、指向嘴就好，**不要穿過眼睛或被姓名牌切斷**。
- **不要離旁白太近**。中英文版旁白位置不同，對話框常要分開擺（用 `box_en` / `tail_en`）。
- 不需要的台詞就拿掉。第 1 篇第 2 格原本有「嗯？」，作者拿掉了，只留畫外倒數。

### 4.4 音效字
- 粗黑體加黑描邊，可以斜放、可以自訂顏色（例「砰！」黃、「劈哩啪啦！」紅）。
- 連續音效（例「蹦！蹦！蹦！」）由小到大排開，字不要疊在一起。
- 英文音效字通常比中文長很多（`BOOM!`、`CRACKLE-POP!`），常常會被格子邊緣切掉，要用 `size_en` / `pos_en` 另外縮小、往內移。

### 4.5 英文翻譯
- 翻譯由 AI 負責，作者不審英文用字，但會看版面。
- 注意文化詞：「過年」＝農曆年，英文要寫 **Lunar New Year**（作者選的，比 Chinese New Year 中性），不能只寫 *New Year*，不然外國讀者會以為是元旦。

---

## 5. GPT 出圖規則（重點：先留好放字的位置）

字是後加的，所以**出圖時就要把每個文字元素的位置留成素背景**，不然字一定會遮到重要的東西。第 1 篇的教訓：第 1 格下方是一整排飯菜，英文旁白一放就遮住，只好重出。

### 5.1 每格都要留的區塊

**一格只要有旁白，左邊和下方兩塊都要留**，因為同一張圖要同時給中文版（左直書）和英文版（下橫式）用。

| 這一格有… | 要留的素背景 | prompt 寫法 |
|---|---|---|
| 旁白 | **左邊三分之一**（中文直書）＋**下方約 20% 全寬**（英文橫式；這一條同時就是地面，見 5.4） | `1) LEFT third: plain wooden wall only. 2) LOW HORIZON: the ground is only a thin strip, the lowest 20% of the image, plain and empty, no props; everything above it is background.` |
| 姓名牌（角色第一次出場） | 角色**頭頂上方** | `3) Top area above <角色>'s head: open background.` |
| 對話框 | 依劇本指定一塊（例 右上角） | `Keep the upper-right corner open (night sky) with no objects.` |
| 音效字 | 上方左右兩角 | `Leave open sky in the upper-left and upper-right for sound effects.` |

- 角色和重要道具（例 飯菜、酒桶）要明確寫「畫在留白區外面」，例 `Nian stands in the right two-thirds, his feet standing on the ground strip.`（**不要寫 feet above the bottom strip**，GPT 會把地平線推高，見 5.4），`Move the table with the dishes to the middle ground ... so the food is still visible above the bottom strip.`
- 代價：留白多，角色在畫面裡會變小一點。第 1 篇的新第 1 格，年比舊版小，作者接受了。

### 5.2 固定寫法與注意事項
- **兩個以上角色**：先出一張「並排設定圖」（同一地面線、白底），鎖定造型和身高比例，再畫各格。
- **少年角色**：每格都重申 `childlike chibi proportions, not older, not taller`，GPT 常把少年畫成大人；每張都要對照 Q 版基本圖。
- 表情刻意不變的角色，每格都寫 `face is STILL completely blank, small flat straight mouth, NOT smiling`。
- 一律加 `NO speech bubbles and absolutely no text, letters, numbers or symbols.`。**連空白對話框也不要**：第 1 篇試畫時請 GPT 留空白框，結果框的位置跟旁白搶。
- 每格單張出圖、1:1。第一則訊息上傳角色 Q 版圖當參考（`ArtSource/Chibi/<系列>/<Key>.png` 貼白底、縮到 1024，存成 `ref_<Key>.jpg`），後面幾格在**同一個 GPT 對話**裡接著出，角色比較一致；每則 prompt 都重申 `Same <角色> character exactly as reference`。
- **寫分鏡前先看 Q 版圖確認角色有哪些部位**。第 1 篇分鏡寫「衣櫃露出發抖的尾巴」，但年的設計看不出有尾巴，改成擠在衣櫃門縫裡含淚。
- 角色怕的東西（例 年怕紅色）在不該出現的格子要寫明 `no red decorations`。
- 劇情需要角色變色（例 石化變灰）時，下一格要寫回 `normal colors again, not grey`。
- GPT 圖常自帶細黑框，合成時會自動內縮 1.2% 裁掉（`inset`）。

### 5.3 ChatGPT 操作（Claude in Chrome）
- 在「燃燈劫」專案裡開新對話（專案頁 `https://chatgpt.com/g/g-p-6a2fa318887c819192c646ad555298a8-ran-deng-jie/project`）。參考圖用 file_upload 傳到「附加相片」的 file input；上傳的檔案要放在 `/home/claude` 底下才傳得上去。
- 打完 prompt 按 Enter **有時候不會送出**，要截圖確認，沒送出就點右下角的送出鈕。
- 一張圖大約 1～2 分鐘。GPT 有時會自己挑毛病再畫第二版，要選修正版下載：**打開圖片檢視器逐張看左邊縮圖，不要照順序猜**（第 4 篇第一次就抓到沒修的那張）。自己改的版本不一定比較好用，兩張都看過再選。
- 下載：點圖打開 → 右上角下載鈕 → Esc。檔名是 GPT 自己取的中文名，會進 Mac 的 `~/Downloads`。**其他 Claude 對話也會同時下載東西進來**，一定要 `ls -lt` 看檔名確認是自己這張，再複製成 `gpt/pN.png`。**不要用「最新的一個檔」自動抓**，第 5 篇就抓到別的視窗的角色圖；用檔名指定，並在合成後看圖確認。
- 額度大約 30 張後用完，會顯示重置時間。

### 5.4 地面只留下方約兩成（作者 2026-12-28 定）
- 第 2 篇第一版的地面佔了將近四成：腳下空一大片，角色看起來釘在地上，跳不起來。原因是要求「下方 22% 留空」又要求「腳在留白區上面」，GPT 就把地平線整條推高。
- **地平線放在由上往下約 79% 的位置**，地面本身就是英文旁白的放字區。站著的角色，腳可以踩在地面裡（約 85%）。
- **跳起來的角色**：腳要離地一大段（約 70%），影子縮小留在地上、跟腳分開，旁邊加塵土和弧線。影子貼著腳就會變成站著。
- 背景的配角（例 躲著的小孩）要大到縮圖也看得清表情。
- **要重擺的人物，直接請 GPT 畫純綠幕、只畫人物**（`flat pure chroma green #00FF00, no ground, no shadow, no green on the characters`），背景用做好的，去背最乾淨、地面也不會跑掉。第 2 篇第 4 格第二版就是這樣做，程式在 `relayout.py` 的 `greenkey`。
- GPT 不太聽地平線高度（寫了 20% 還是畫 33%）。人物畫得好、只有地面太高時，**不要一直重抽**：用 `ArtSource/Comics/work/ep02_Jiangshi/relayout.py` 的做法（需要 `cv2`），把人物去背、重擺到低地平線背景（人物像素不重畫，臉不會變）。適用條件是背景單純（素天空＋素地面）；座標是第 2 篇專用，下次要照圖改。

---

## 6. 腳本表 `script.json`

```json
{
  "title": {"zh": "年・跨年", "en": "Nian: New Year's Eve"},
  "panels": {
    "1": {
      "img": "gpt/p1.png",
      "narration": {"zh": "中文旁白", "en": "English caption"},
      "narration_box_en": [0.03, 0.985, 0.83],
      "bubbles": [
        {"text": {"zh": "台詞", "en": "Line"}, "box": [x, y, w, h], "tail": [x, y],
         "box_en": [...], "tail_en": [...], "style": "talk", "size": 60}
      ],
      "sfx": [{"text": {"zh": "砰！", "en": "BOOM!"}, "pos": [x, y], "size": 150, "rotate": 12,
               "color": [255, 226, 70], "size_en": 118, "pos_en": [...]}],
      "nameplate": {"text": {"zh": "暴食二階 年", "en": "Gluttonborn Tier II  Nian"}, "style": "dark",
                    "pos": [x, y], "size": 62, "pos_en": [...], "size_en": 40}
    }
  }
}
```

- 座標都是**格內比例**（0~1），跟圖的解析度無關。`box` 是 `[左, 上, 寬, 高]`；`pos` 是中心點。
- **任何欄位加 `_zh`／`_en` 後綴就只套用在該語言**（例 `pos_en`、`size_en`、`box_en`、`tail_en`），中英文版可以各自微調，互不影響。
- `narration_box_en = [左, 底, 最大寬]`：英文旁白的橫式長方形，由底往上長。
- `crop = [左, 上, 邊長]`：整格局部放大，角色畫太小時用；`crop_en` 可另外指定。
- 台詞換行用 `\n`；**旁白也可以用 `\n`**，中文是指定換欄、英文是指定斷行。
- `narrations`：同一格多個旁白，取代 `narration`。每個是 `{"text": {...}, "pos": [左, 上], "box_en": [左, 底, 最大寬]}`；`pos` 給中文直書用，左邊寫負數＝從右邊界往內算。
- `labels`：**場景裡的字**（價牌、招牌）。`[{"text": {"zh": "十萬靈石", "en": "100,000\nSPIRIT STONES"}, "pos": [x, y], "size": 66, "rotate": 0, "color": [70,40,25]}]`，沒有描邊和框。GPT 那邊要求牌子 `completely BLANK, facing the viewer straight, not tilted`，字一律由程式寫，中英文才能共用一張圖。
- `img_en`：英文版改用另一張圖（例 整張下移讓出旁白位置）。
- 對話框 `inner = [寬, 高]`：文字可用範圍佔框的比例，預設 0.70；只有兩行字時寫 `[0.86, 0.62]`，字可以大一點。爆炸框 `shout` 的字預設偏小，寫 `[0.82, 0.60]`。
- 對話框 `icon = {"img": "gpt/icon_face.png", "scale": 2.15}`：在台詞右邊放一個小圖示（鬼臉、表情），`scale` 是圖示高度佔字級的倍數；文字和圖示會一起置中、一起縮。圖示要大到手機看得清楚（約字高兩倍），做法看 `work/ep08_Thrall/icon.py`。
- 中文標點不會落在行首（程式有避頭點）。

---

## 7. 合成指令

```bash
cd ArtSource/Comics
python3 tools/compose_comic.py work/ep02_Jiangshi/script.json zh original/ep02_Jiangshi_zh.png
python3 tools/compose_comic.py work/ep02_Jiangshi/script.json en original/ep02_Jiangshi_en.png
```

改字、改位置都只改 `script.json` 重跑，**不必重新出圖**。調位置時建議只輸出第 1 格局部來看，比較快：用臨時 json 只放那一格，再裁 `(30, 30, 1042, 1042)`。


**定稿後壓一份發布用的圖**（作者 2026-12-29 定，每篇都要）：

```bash
python3 tools/export_comic.py          # 原圖沒變的會自動略過，直接跑就好
```

- 原圖 `original/ep*.png` 只讀不改，當備份；壓好的中文版在 `publish/tw/`、英文版在 `publish/en/`，程式自動分。**改過圖一定要重跑**，不然發出去的是舊版。
- 自動挑「不超過原圖一半」的最高 JPG 品質（目前都落在 97～98），尺寸不變。測過 256 色 PNG 更小但顏色誤差大很多，不用。
- 不要拿 JPG 回頭修圖，修圖一律改 `script.json`／工作檔重新合成。

---

## 8. 審稿流程與交稿前檢查清單

1. 劇本（每格畫面＋台詞＋旁白＋姓名牌放哪格）→ 作者審 → 作者說「開始」。
2. GPT 出 4 格（照第 5 節留白），中途回報進度。
3. 合成**中文版** → 作者審 → 修改。
4. 中文版審過，合成**英文版** → 作者審。
5. 中英文都定稿後跑 `tools/export_comic.py`，產生 `publish/tw/`、`publish/en/` 的壓縮版（第 7 節）。
6. 存檔：成品原圖進 `ArtSource/Comics/original/`，工作檔（ref、gpt 原圖、script.json、prompts.md）放 `ArtSource/Comics/work/ep<編號>_<Key>/`；作廢圖和預覽圖放 `TempImage/`（第 1 節）。

交稿前自己先檢查：
- [ ] 閱讀順序是 Z 字、格號正確
- [ ] 姓名牌只出現在角色第一次出場那格，格式「血統＋階數 名稱」，沒遮到圖
- [ ] 中文旁白在左上直書；英文旁白在下方橫式、兩行內
- [ ] 文字沒蓋住角色的臉、手勢、劇情道具
- [ ] 對話框沒跟旁白擠在一起
- [ ] 對話框和尾巴裡沒有殘線（放大看接縫）
- [ ] 地面只佔下方約兩成；跳起來的角色跟影子有明顯距離
- [ ] 音效字（尤其英文）沒被格子邊緣切掉
- [ ] 英文文化詞正確（例 Lunar New Year）
- [ ] **逐格放大數手腳**：每個人（含路人、倒影）都是兩手兩腳，尤其是趴著、撐著、摸頭這類姿勢
- [ ] **相鄰兩格的主角姿勢、表情、身體角度明顯不同**
- [ ] 場景有背景交代（城鎮、房間），不要只有素天空＋素地面；背景畫淡，不搶人物
- [ ] 遮住文字只看圖，關鍵動作也看得懂在做什麼
- [ ] 定稿後 `publish/tw/`、`publish/en/` 的壓縮版都有重新產生
- [ ] 縮成手機大小再看一次：表情、笑點、小字都看得懂

---

## 9. 已完成篇章

> 「成品」欄的檔名都在 `original/`；同名 `.jpg` 中文版在 `publish/tw/`、英文版在 `publish/en/`。

| 篇 | 角色 | 題材 | 成品 | 備註 |
|---|---|---|---|---|
| ep01 | 暴食二階 年（`Gluttonborn/Nian`） | 跨年：狂喝酒 → 倒數 → 煙火石化 → 躲衣櫃 | `ep01_Nian_zh.png`、`ep01_Nian_en.png` | GPT 共用 6 張；第 1 格重出過一次（作廢圖沒進 git） |
| ep02 | 殭屍一階 遊屍（`Jiangshi/Jiangshi`） | 交朋友：面無表情沒朋友 → 西方殭屍衝來 → 以為是同伴、夢幻奔向彼此 → 被咬手臂還臉紅 | `ep02_Jiangshi_zh.png`、`ep02_Jiangshi_en.png` | GPT 共用 8 張（設定圖 2、四格 4、第 1、4 格各重出 1）；第 1、2、4 格用 `relayout.py` 降低地面 |
| ep03 | 血族一階 覓血者（`Bloodborn/Bloodseeker`） | 當血族的真相：想像中又強又帥 → 每天餓著找血 → 吃到大蒜中毒 → 白天窗簾被拉開變成灰 | `ep03_Bloodseeker_zh.png`、`ep03_Bloodseeker_en.png` | GPT 共用 4 張，四格都一次過；第 1～3 格用 `prep.py` 小修；中文版作者一次通過 |
| ep04 | 狂族一階 狼人（`Feralborn/Werewolf`） | 太圓了：看到滿月就長嚎 → 對荷包蛋也嚎 → 公園裡拚命忍 → 公車上對大叔的光頭嚎叫 | `ep04_Werewolf_zh.png`、`ep04_Werewolf_en.png` | 先補 Q 版圖；GPT 四格共 5 張（第 2 格 GPT 自己多出一版）；第 1、3、4 格用 `prep.py` 小修並另做英文版底圖 |
| ep05 | 土裔一階 石像鬼（`Gaiaborn/Gargoyle`） | 姿勢很重要：晚上守護 → 天亮變石像、遊客讚嘆 → 半夜放空挖鼻孔 → 忘了恢復姿勢，挖著鼻孔變石像 | `ep05_Gargoyle_zh.png`、`ep05_Gargoyle_en.png` | GPT 共 5 張（第 1 格 GPT 自己多出一版）；四格同場景同鏡位；中英文各有上下移的底圖（`prep.py`）；中文版作者一次通過 |
| ep06 | 靈根一階 築基期（`SpiritRoot/Foundation`） | 萬物皆可為劍：看仙人御劍 → 劍太貴買不起 → 莊嚴地讓掃把浮起來 → 騎著掃把被女巫當成同行 | `ep06_Foundation_zh.png`、`ep06_Foundation_en.png` | 先補 Q 版圖；GPT 四格共 5 張（第 1 格 GPT 自己多出一版）；價牌用 `labels`；中文版作者一次通過 |
| ep07 | 雲龍一階 蛟人（`Cloudborn/Jiao`） | 長角了！：趴在湖邊盼著長角 → 早上摸到頭頂凸起 → 跳起來到處炫耀 → 爸媽在後面說是昨晚撞到頭 | `ep07_Jiao_zh.png`、`ep07_Jiao_en.png` | GPT 共 10 張；第一版被退：第 1 格三隻手、第 3 格跟第 2 格太像、第 3、4 格背景太空；爸媽是原創路人，造型在 `lineup.png` |
| ep08 | 熾龍一階 龍奴（`Blazeborn/Thrall`） | 我偏要！：最討厭被命令 → 婆婆說「不准吃光」他猛扒飯 → 「不准擦藥」他把自己纏成粽子 → 「不准蓋好被子」他裹著棉被快睡著 | `ep08_Thrall_zh.png`、`ep08_Thrall_en.png` | 先重畫 Q 版圖；GPT 共 5 張，四格都一次過；鬼臉用對話框 `icon`；客棧婆婆是原創路人，造型在 `lineup.png` |
| ep09 | 蟲族一階 寄生體（`Swarmborn/Parasite`） | 兩隻手才做得到的事：左手變成大爪子 → 拉拉鍊劃破新外套 → 漢堡被壓扁串在爪尖上 → 合照比愛心嚇到小朋友 → 用爪尖幫貓抓癢，貓咪大排長龍 | `ep09_Parasite_zh.png`、`ep09_Parasite_en.png` | 笑點方向是作者定的（手沒有嘴巴不能吵架，改成雙手做事都出糗）；第 1、2 格因爪子太小重畫；小女孩是原創路人，造型看 `gpt/p3.png` |
| ep10 | 萬魂一階 鬼差（`Soulborn/Warden`） | 到底誰帶誰：冷臉甩鐵鍊超帥 → 小女鬼來問路，他嚇到抱住燈籠柱 → 鐵鍊拉到最長，躲在樹後叫她別過來 → 圓環反過來套在他手上，由小女鬼牽著哭哭的他過奈何橋 | `ep10_Warden_zh.png`、`ep10_Warden_en.png` | 「抓鬼的最怕鬼」是作者給的方向；設定圖和四格都沒有重出；小女鬼是原創路人，造型在 `lineup.png` |
| ep11 | 青丘一階 靈狐（`Qingqiuborn/SpiritFox`） | 絕對找不到：剛學會變身術，跟小朋友玩躲貓貓 → 變成石頭、耳朵尾巴露在外面 → 變成茶壺也一樣 → 他苦想哪裡露餡，小朋友抱著他的大尾巴睡著 | `ep11_SpiritFox_zh.png`、`ep11_SpiritFox_en.png` | 設定圖和四格都一次過；第 3 格妹妹伸手想摸尾巴，是替第 4 格鋪陳；兩個小朋友是原創路人，造型在 `lineup.png` |

ep11 最終文字（中／英）：
- 1：旁白「靈狐剛學會變身術」／*He just learned to shapeshift.*；「這次你們絕對找不到我！」／*You'll never find me this time!*；姓名牌「青丘一階 靈狐」／*Qingqiuborn Tier I  Spirit Fox*
- 2：旁白「他變成了石頭」／*He turned into a rock.*；男孩「找到了」／*Found you.*
- 3：旁白「又變成了茶壺」／*Then into a teapot.*；男孩「……又找到了」／*Found you... again.*
- 4：旁白「他到現在還想不通為什麼會被發現」／*He still has no idea how they knew.*；靈狐「到底是哪裡露餡了？」／*What gave me away?!*；妹妹「軟綿綿～」／*So fluffy~*
- 兩個小朋友是路人，不放姓名牌

ep10 最終文字（中／英）：
- 1：旁白「鬼差的工作是把鬼帶回陰曹地府」／*He escorts ghosts to the underworld.*；「時辰到了，跟我走」／*Time's up. Come with me.*；姓名牌「萬魂一階 鬼差」／*Soulborn Tier I  Warden*
- 2：旁白「但他有一個祕密」／*But he has a secret...*；小女鬼「請問……」／*Excuse me...*；鬼差「有鬼啊啊啊！！」／*GHOOOST!!*
- 3：旁白「就是他……超級怕鬼」／*He's... terrified of ghosts.*；鬼差「你、你不要過來！」／*S-stay away from me!*；小女鬼「可是我們綁在一起耶……」／*But we're chained together...*
- 4：旁白「怕鬼的鬼差，今天也順利地完成工作」／*Scared or not, another job well done.*；小女鬼「不怕不怕，快到了喔」／*There, there. We're almost home.*（第 3、4 格旁白是作者審稿時補上、改寫的）
- 小女鬼是路人，不放姓名牌

ep09 最終文字（中／英）：
- 1：旁白「寄生體的左手變成了一隻大爪子」／*His left hand turned into a giant claw.*；音效「嘶——」／*RIIIP!*；「我的新外套……」／*My new jacket...*；姓名牌「蟲族一階 寄生體」／*Swarmborn Tier I  Parasite*
- 2：旁白「只要用到兩隻手就一定會出事」／*Two-handed jobs always go wrong.*；「我的午餐……」／*My lunch...*
- 3：無旁白；「來，比愛心～」／*Come on, make a heart!*
- 4：旁白「不過有一件事他做得特別好」／*But there's one thing he's great at.*；「好、好，下一位……」／*Okay, okay... Next, please.*
- 小女孩是路人，不放姓名牌

ep08 最終文字（中／英）：
- 1：旁白「龍奴最討厭被人命令」／*He hates taking orders.*；婆婆「小朋友，進來吃飯」／*Little one, come in and eat!*；龍奴「別命令我！」／*Don't boss me around!*；姓名牌「熾龍一階 龍奴」／*Blazeborn Tier I  Dragon Thrall*
- 2：旁白「婆婆很快就抓到訣竅」／*Granny soon figured him out.*；「這些飯，不准吃光喔」／*Don't you dare finish all that rice.*；「我偏要！」／*WATCH ME!*
- 3：無旁白；「你的傷，不准擦藥喔」／*Don't you dare patch yourself up.*；「我偏要！！」／*WATCH ME!!*
- 4：旁白「他今天也沒有聽任何人的話」／*He obeyed no one today, either.*；「不准蓋好被子喔」／*Don't you dare tuck yourself in.*；「我偏要！」＋鬼臉／*Watch me!* ＋鬼臉（作者把原本的「我偏要……」改掉）
- 婆婆是路人，不放姓名牌

ep07 最終文字（中／英）：
- 1：旁白「蛟人要修煉一千年才能變成真正的龍」／*A jiao must train for a thousand years to become a true dragon.*；「什麼時候才能長出角呢」／*When will I finally grow horns?*；姓名牌「雲龍一階 蛟人」／*Cloudborn Tier I  Jiao*
- 2：旁白「這天早上他摸到了一個凸凸的東西」／*The next morning, he felt a bump.*；「難道，我的角要長出來了嗎？」／*Could it be… my horn's coming in?*
- 3：旁白「他開心得不得了到處跑去給人看」／*Overjoyed, he showed everyone.*；「你看，我的角要長出來了！」／*Look! My horn's coming in!*
- 4：無旁白；爸爸「昨晚撞到頭，腫了這麼大一包」／*He bumped his head last night. Look at the size of that lump.*；媽媽「可憐的孩子……」／*My poor baby…*（爸媽、村民不放姓名牌）

ep06 最終文字（中／英）：
- 1：旁白「修仙者築基以後就能御劍飛行」／*Once a cultivator reaches Foundation, he can fly on a sword.*；「我也可以了！」／*My turn!*；姓名牌「靈根一階 築基期」／*Spirit Root Tier I  Foundation*
- 2：旁白「可是一把好劍真的非常貴」／*But a good sword costs a fortune.*；價牌「十萬靈石」／*100,000 SPIRIT STONES*；音效「叮……」／*CLINK…*
- 3：旁白「還好師父說過萬物皆可為劍」／*Luckily, his master once said: anything can be a sword.*；「起！」／*RISE!*
- 4：旁白「只是看起來有點不一樣」／*It just looks a little… different.*；女巫「你也是女巫嗎？」／*Are you a witch too?*；內心「我是修仙的……」／*I'm a cultivator…*（仙人、老闆、女巫都是原創路人，不放姓名牌）

ep05 最終文字（中／英）：
- 1：旁白「石像鬼每天晚上都在守護大家」／*Every night, he guards the town.*；「這裡由我來守護！」／*I'll protect this place!*；姓名牌「土裔一階 石像鬼」／*Gaiaborn Tier I  Gargoyle*
- 2：旁白「只要太陽一出來他就會變成石頭」／*But at sunrise, he turns to stone.*；遊客「好帥的雕像！」／*What a cool statue!*
- 3：旁白「正常來說太陽出來前他會記得恢復成帥氣的姿勢」／*Normally, he remembers to strike a cool pose before the sun comes up.*；音效「挖……挖……」／*DIG… DIG…*
- 4：旁白「只是偶爾也會有忘記的時候」／*But once in a while… he forgets.*；音效「喀嚓！」×2／*CLICK!* ×2；內心「不要拍……」／*No photos…*（遊客是路人，不放姓名牌）
- 設定來源：「白天變石頭」是現代作品帶起來的印象（最有名的是 1990 年代動畫），不是中世紀傳說；傳說裡的石像鬼是教堂排水口與守護者。對外文案不要寫成「古老傳說」。沒用到的備案：下雨時嘴巴一直噴水。

ep04 最終文字（中／英）：
- 1：旁白「狼人只要看到滿月就會仰天長嚎」／*Werewolves howl at the full moon.*；「嗷嗚——！」／*AWOOOO!*；姓名牌「狂族一階 狼人」／*Feralborn Tier I  Werewolf*
- 2：旁白「麻煩的是只要是圓的他都會嚎叫」／*Trouble is, anything round will do.*；「嗷嗚——！」／*AWOOOO!*
- 3：旁白「他知道這樣不禮貌所以很努力忍」／*He knows it's rude, so he tries hard to hold it in.*；內心「忍住……忍住……」／*Hold it… hold it…*
- 4：旁白「但有時候真的忍不住」／*But sometimes, he just can't help it.*；「嗷嗚——！！」／*AWOOOOOO!!*（大叔、小孩是路人，不放姓名牌）

ep03 最終文字（中／英）：
- 1：旁白「大家都覺得當血族很棒」「又強又帥還能變成蝙蝠」／*Everyone thinks being a vampire rocks.* *You're strong, you're handsome, and you can even turn into a bat!*
- 2：旁白「但實際上……每天都要找血喝」／*In reality… you hunt for blood daily.*；音效「咕嚕嚕嚕……」／*GRRROWL…*；姓名牌「血族一階 覓血者」／*Bloodborn Tier I  Bloodseeker*
- 3：旁白「吃義大利麵不能加大蒜」／*You can't have garlic in your spaghetti.*；台詞「是誰……加了大蒜……」／*Who… put… garlic in this…*
- 4：旁白「白天睡覺時如果窗簾被拉開……」／*And if someone opens the curtains during your daytime nap…*；婆婆「該起床囉～～人呢？」＋「？」／*Rise and shine~ Where'd he go?*（婆婆是路人，不放姓名牌）

ep02 最終文字（中／英）：
- 1：旁白「遊屍總是面無表情所以一直沒有朋友」（兩欄各 8 字，不加標點）／*This little Chinese hopping corpse never shows any emotion, so he has no friends.*（英文要點明是中式跳屍，不然讀者會覺得他跟 zombie 是同一種）；姓名牌「殭屍一階 遊屍」／*Jiangshi Tier I  Wandering Corpse*
- 2：旁白「直到某一天」／*Until one day…*；西方殭屍「吼啊啊啊——！」／*GRAAAAH!*；內心「他的手……也舉著……」／*His arms… are up too…*；姓名牌「西方殭屍」／*Zombie*（不寫 Western Zombie，會像西部片）
- 3：內心「是同伴！！」／*One of us!!*；音效「蹦！」×3／*HOP!* ×3
- 4：旁白「終於交到朋友了」／*He finally made a friend.*；內心「他好熱情……」／*So friendly…*；音效「啃啃啃」／*CHOMP CHOMP*

ep01 最終文字（中／英）：
- 1：旁白「年是一隻食量驚人又可愛的怪獸」／*Nian is an adorable monster with an astonishing appetite.*；台詞「酒！再來！今晚喝到天亮！」／*More booze! We're partying till dawn!*；姓名牌「暴食二階 年」／*Gluttonborn Tier II  Nian*
- 2：旁白「他只有一個缺點」／*He has just one weakness…*；畫外「3……2……1……」／*3… 2… 1…*
- 3：音效「砰！」「劈哩啪啦！」／*BOOM!* *CRACKLE-POP!*；年「！！！」
- 4：旁白「就是很怕過年」／*…he's terrified of Lunar New Year.*；年「……新、新年快樂……」／*H-happy… New Year…*

---

## 10. 踩過的坑（總整理）

| 問題 | 後來的做法 |
|---|---|
| 作者還在補需求，AI 就先動工出圖 | 談完、作者說「開始」才動工（第 0 節） |
| 原定閱讀順序「左上→左下→右上→右下」，作者自己讀起來都是 Z 字 | 查過各地習慣後統一改成 Z 字（第 2 節） |
| GPT 留的空白對話框跟旁白搶位置 | GPT 完全不畫框，框由程式畫（第 5.2 節） |
| 分鏡寫了角色沒有的部位（年的尾巴） | 寫分鏡前先看 Q 版圖（第 5.2 節） |
| 姓名牌跟旁白框都是米白框，太像會搞混 | 姓名牌改黑底白字（第 4.1 節） |
| 姓名牌放角色右下角、格子下方中間都不好 | 位置依構圖，放頭頂空背景（第 4.1 節） |
| 台詞框太靠近旁白 | 對話框離開旁白，中英文版可分開擺（第 4.3 節） |
| 英文旁白做成左上窄框，不像英文 | 改成下方橫式長方形、兩行內（第 4.2 節） |
| 英文旁白放下方遮到飯菜 | 出圖時預留左三分之一＋下方約兩成，第 1 格重出（第 5.1 節） |
| 英文姓名牌、音效字太長，超出或蓋到旁白 | `_en` 後綴另外調大小和位置（第 6 節） |
| 「過年」翻成 New Year 會被當成元旦 | 寫 Lunar New Year（第 4.5 節） |
| Mac VM 沒有 Noto Sans CJK Black，合成程式跑不起來 | 字型放進專案 `tools/fonts/`，程式只讀這裡（第 1 節） |
| 中文標點掉到行首（「！」單獨一行） | 程式加避頭點 |
| GPT 圖自帶細黑框，跟格框疊在一起 | 合成時自動內縮裁掉 |
| Enter 沒送出、Downloads 混進別的對話的檔案 | 截圖確認、`ls -lt` 對檔名（第 5.3 節） |
| 【第 2 篇】地面佔近四成，角色跳不起來 | 地面只留約兩成、影子跟腳分開（第 5.4 節） |
| 【第 2 篇】GPT 重出仍把地平線畫太高 | 不重抽，本機把人物去背重擺（`relayout.py`，第 5.4 節） |
| 【第 2 篇】配角撞臉《植物大戰殭屍》 | 列出不要的特徵、換原創造型（第 3 節） |
| 【第 2 篇】背景小孩太小，看不出在害怕 | 放大到佔畫面約三成以上（第 5.4 節） |
| 【第 2 篇】對話框和尾巴接縫有殘線 | 框＋尾巴同一形狀描邊（第 4.3 節） |
| 【第 2 篇】嘶吼框尾巴穿過眼睛、被姓名牌切斷 | 尾巴停在臉旁邊，姓名牌讓開（第 4.3 節） |
| 【第 2 篇】英文旁白框右邊一大塊空白 | 框寬依字數縮（第 4.2 節） |
| 【第 2 篇】臉紅太淡，縮圖看不到 | 重要的小表情在縮圖大小檢查一次，太淡就用程式補色 |
| 【第 2 篇】第 4 格原本咬袖子，隔天重看發現讀者看不懂為什麼咬袖子、笑點不見 | 改成真的咬住露出來的手臂（不見血）。**關鍵動作要畫最直接的版本，不要為了可愛或安全繞一圈**；給沒看過劇本的人也要一眼看懂 |
| 【第 3 篇】黑底剪影在手機上幾乎看不到，蝙蝠也太少 | 本機提亮（只調亮度、不逐色調，不然深紅會變桃紅），再複製原圖的蝙蝠補上；純黑底疊圖沒有接縫 |
| 【第 3 篇】人物腳貼到畫面底部、飛出去的叉子擋住對話框尾巴 | 不重抽，`prep.py` 上移畫面＋拉長地面、用旁邊的木板蓋掉叉子 |
| 【第 3 篇】「吃到大蒜」容易被畫成被辣到 | prompt 寫明 `NOT a spicy reaction: no red face, no fire`，改用臉發青、冒綠紫煙、掐脖子 |
| 【第 4 篇】第 3 格的飛盤斜著飛，作者看不出是什麼 | 移除。**道具單獨遮起來看也要認得出來**，認不出來就換掉或不放；素背景上的小東西用 `prep.py` 補色移除，不必重抽 |
| 【第 4 篇】要求上方留白，GPT 把公車上半部畫成整片天空，像沒有車頂 | 本機補車廂內牆和天花板；室內場景 prompt 要寫明留白區是「牆和天花板」，不要提天空 |
| 【第 4 篇】走路、站在屋頂的人物腳離底太近，英文旁白會蓋到 | 另做英文版底圖 `img_en`：純漸層背景可鏡射補左邊、補長地面（等於鏡頭後退），中文版不動 |
| 【第 5 篇】四格要同一個場景、前後對比 | 照 1 → 4 順序出圖，第 1 格先定場景和鏡位，後面寫 `same camera, same pedestal as panel N`、`EXACTLY the pose of panel N`，幾乎完全對齊 |
| 【第 5 篇】下載時抓「最新的檔」，抓到別的視窗的圖 | 用檔名指定（第 5.3 節） |
| 【第 6 篇】人物的馬尾、髮帶離左上角太近，兩欄旁白會壓到 | 旁白改排成欄數多、每欄短的（三欄各四字），再用 `prep.py` 下移 4% |
| 【第 7 篇】趴著的人畫出三隻手（趴、撐下巴、摸頭），AI 自檢沒看出來，作者審稿才抓到 | prompt 每格加 `ANATOMY CHECK: exactly two arms, two hands, two legs`；交稿前逐格放大數手腳（第 8 節） |
| 【第 7 篇】第 3 格姿勢跟第 2 格幾乎一樣（都是手摸頭、張嘴笑） | 重畫時寫明 `COMPLETELY DIFFERENT pose, body angle and expression`，並指定不能出現的動作（`NO hand touches his head`）；寫分鏡時就先錯開 |
| 【第 7 篇】為了留白，背景只剩素天空，作者要求加城鎮 | 留白區可以有淡色的背景：`softer, paler, lower-contrast colors with thin lines`，上方三分之一只放天空和屋頂 |
| 【第 7 篇】定稿的圖只想換背景 | 同一個對話寫 `keep ALL CHARACTERS EXACTLY THE SAME ... Only two changes`，人物不會跑掉 |
| 【第 7 篇】腫包偏膚色，縮圖看不到 | `prep.py` 只對腫包的連通區加紅，各格調到同一個平均色 |
| 【第 7 篇】英文版補地面用鏡射，石板線變成箭頭形接痕 | 有透視線的地面改用「最下面一小段拉長」補底 |
| 【第 8 篇】新的一篇畫風跟前幾篇對不上（線條偏粗、上色偏平） | 第一則訊息多附一張前一篇的成品格，寫明 `decides ONLY the drawing style`、不要抄裡面的人 |
| 【第 8 篇】兩人對話時，讀者不知道誰先說 | 先說話的人畫在左邊、回話的人在右邊，四格一致；prompt 寫明左右位置 |
| 【第 8 篇】地上的繃帶捲中間有圓筒，看起來像衛生紙 | `prep.py` 把頂面改成螺旋線；prompt 可寫 `solid rolled gauze, no hollow core` |
| 【第 8 篇】姓名牌放在角色和對話框之間，切斷尾巴 | 姓名牌放到最上面，對話框放在它下面 |
| 【第 8 篇】英文版人物上移後，補的石板地有方塊接縫 | 取乾淨的石板左右鏡射鋪滿，上緣羽化接合（`prep.py`） |
| 【第 9 篇】角色的招牌部位（巨爪）被 GPT 越畫越小，笑點變弱 | prompt 每格寫明大小 `ENORMOUS, as big as his whole head`；先定好一格當標準，後面寫 `exactly as huge as in panel 2`；審圖時跟 Q 版圖比大小 |
| 【第 9 篇】設定圖身材畫成三頭半、黑髮變棕色 | 寫明 `only about TWO AND A HALF heads tall`、`BLACK ... NOT brown`；設定圖比例不對就先重出，不要直接畫第 1 格 |
| 【第 9 篇】爪尖貼到圖底，英文旁白放下方會蓋住重點 | 那一格的英文旁白改放最上方整條，姓名牌、對話框排在它下面（其他格仍放下方） |
| 【第 10 篇】第 2 格旁白說「他有一個祕密」，後面沒有交代，作者審稿時補上 | 寫劇本時把旁白單獨從頭唸一遍：前一格埋的話，下一格旁白要接得上 |
| 【第 10 篇】飛起來的帽子擋在喊叫框和人物中間，尾巴會蓋到它 | 喊叫框尾巴縮短，停在帽子和髮帶之間的空隙；頭上有東西飛起來時，上方多留一點 |
| 【第 10 篇】英文旁白框剛好碰到鞋底，像踩在框上 | `prep.py` 切掉頂端 4% 天空、最下面的石板地直向拉長 |
| 【第 11 篇】主角的頭偏左，兩欄長旁白會壓到 | 旁白改成四欄、每欄 3～4 字，變矮變寬，放在頭上方；對話框排在它右邊 |
| 【第 11 篇】為了縮短尾巴把對話框往下移，結果擋到笑點（狐狸尾巴） | 移動對話框後再看一次有沒有蓋到這格的重點；尾巴長一點比擋到重點好 |
