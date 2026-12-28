# 燃燈劫 Q 版四格漫畫製作規範

> 宣傳用 Q 版四格漫畫（發在臉書／IG／Threads）。本文件是**做下一篇前必讀**：作者已定的規則、製作流程、工具用法，以及第 1 篇〈年・跨年〉（2026-12-28）踩過的坑。
> 角色個性見 `ArtSource/Chibi/PERSONALITY.md`，Q 版角色圖見 `ArtSource/Chibi/<系列>/<Key>.png`。

---

## 0. 給新視窗的 AI：先看這裡

1. **討論中不要動工**。劇本、文字、規格全部談完，作者明確說「開始」才出圖、才合成。作者補需求時不要先做。
2. 一次只做一篇：先出劇本給作者審 → 作者說開始 → GPT 出 4 格 → 合成中文版給作者審 → 審過再出英文版。
3. 出圖前先照第 5 節規劃好每格的「放字區」。第 1 篇就是因為沒先留位置，第 1 格得重出一次。
4. 上一篇的完整範例在 `TempImage/comic_work/ep01_Nian/`：`script.json`（腳本表）和 `prompts.md`（每格 GPT prompt），照著改最快。

---

## 1. 檔案位置

| 東西 | 位置 |
|---|---|
| 成品 | `ArtSource/Comics/ep<兩位數編號>_<角色Key>_zh.png`、`..._en.png`（例 `ep01_Nian_zh.png`） |
| 每篇工作檔 | `TempImage/comic_work/ep<編號>_<角色Key>/`：`ref_<Key>.jpg`（上傳給 GPT 的參考圖）、`gpt/p1~p4.png`（GPT 原圖）、`script.json`（腳本表）、`prompts.md`（出圖 prompt 紀錄） |
| 合成程式 | `TempImage/comic_work/compose_comic.py` |
| 字型 | `TempImage/comic_work/fonts/`（專案內附 Noto Sans CJK Black，Mac 的 Linux VM 沒有這個字重，缺了會跑不起來） |
| 本規範 | `ArtSource/Comics/COMIC_GUIDE.md` |

---

## 2. 版型

- 正方形 2×2，成品 2100×2100（每格 1000×1000，外框留白 36、格間距 28、格框線 7）。
- **閱讀順序是 Z 字**：左上 1 → 右上 2 → 左下 3 → 右下 4。2026-12-28 統一改成這樣，原本的「左上1→左下2→右上3→右下4」已廢除。理由：台灣、歐美讀者橫書由左往右，看 2×2 都會走 Z 字，舊順序會讓人讀錯格、笑點亂掉。
- 每格右下角有白底黑框的圓形格號（程式畫），格號附近別放字。

---

## 3. 內容規則

- **前 60 篇**＝20 個血統系列 × 3 階，**每個角色一篇專屬介紹篇**：整篇只有這個角色，其他角色不進場（第 1 篇本來想讓饕餮在最後一格出現，作者要拿掉）。60 篇介紹完才做角色串場。
- 血統角色在漫畫裡是**獨立角色**，跟主角無關。劇透無所謂。
- 題材從 `PERSONALITY.md` 的「反差」「梗例」挑，反差要一格就看得懂。
- 目前只有 15 個系列有 Q 版圖和個性設定（燃燈記憶已完成的那些）。狂族、靈根、雲龍、機甲、女妖 5 個系列輪到之前，要先補 Q 版圖和個性。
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
- **中文版**：直書，米白底黑框直條，放在格子**左上**（字由上往下、欄由右往左，每欄最多 8 字）。
- **英文版**：**橫式長方形**，放在格子**下方**，避開右下角格號，**最多兩行**（程式會自動縮字到兩行內）。同一篇裡每格英文旁白都放同一個位置（`narration_box_en: [0.03, 0.965, 0.83]`）。
- 英文旁白曾經放在左上、做成窄框，作者否決：英文橫書就該是橫的長方形。
- 旁白框跟姓名牌要一眼分得出來：旁白米白底，姓名牌黑底。
- 旁白不需要每格都有，第 1 篇只有第 1、2、4 格有，第 3 格（高潮）沒有。

### 4.3 對話框
- 程式畫的白色橢圓，尾巴指向說話的嘴。尾巴座標可以超出 0~1，代表畫外音（例 倒數聲從格子上方傳來）。
- 樣式：`talk`（一般）、`whisper`（小聲，內圈多一道灰線）、`shout`（爆炸框）。
- **不要離旁白太近**。中英文版旁白位置不同，對話框常要分開擺（用 `box_en` / `tail_en`）。
- 不需要的台詞就拿掉。第 1 篇第 2 格原本有「嗯？」，作者拿掉了，只留畫外倒數。

### 4.4 音效字
- 粗黑體加黑描邊，可以斜放、可以自訂顏色（例「砰！」黃、「劈哩啪啦！」紅）。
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
| 旁白 | **左邊三分之一**（中文直書）＋**下方約 22% 全寬**（英文橫式） | `1) LEFT third: plain wooden wall only. 2) BOTTOM strip (lowest 22% of the image, full width): plain empty floor only, no props.` |
| 姓名牌（角色第一次出場） | 角色**頭頂上方** | `3) Top area above <角色>'s head: open background.` |
| 對話框 | 依劇本指定一塊（例 右上角） | `Keep the upper-right corner open (night sky) with no objects.` |
| 音效字 | 上方左右兩角 | `Leave open sky in the upper-left and upper-right for sound effects.` |

- 角色和重要道具（例 飯菜、酒桶）要明確寫「畫在留白區外面」，例 `Nian stands in the right two-thirds, his feet above the bottom strip.`，`Move the table with the dishes to the middle ground ... so the food is still visible above the bottom strip.`
- 代價：留白多，角色在畫面裡會變小一點。第 1 篇的新第 1 格，年比舊版小，作者接受了。

### 5.2 固定寫法與注意事項
- 一律加 `NO speech bubbles and absolutely no text, letters, numbers or symbols.`。**連空白對話框也不要**：第 1 篇試畫時請 GPT 留空白框，結果框的位置跟旁白搶。
- 每格單張出圖、1:1。第一則訊息上傳角色 Q 版圖當參考（`ArtSource/Chibi/<系列>/<Key>.png` 貼白底、縮到 1024，存成 `ref_<Key>.jpg`），後面幾格在**同一個 GPT 對話**裡接著出，角色比較一致；每則 prompt 都重申 `Same <角色> character exactly as reference`。
- **寫分鏡前先看 Q 版圖確認角色有哪些部位**。第 1 篇分鏡寫「衣櫃露出發抖的尾巴」，但年的設計看不出有尾巴，改成擠在衣櫃門縫裡含淚。
- 角色怕的東西（例 年怕紅色）在不該出現的格子要寫明 `no red decorations`。
- 劇情需要角色變色（例 石化變灰）時，下一格要寫回 `normal colors again, not grey`。
- GPT 圖常自帶細黑框，合成時會自動內縮 1.2% 裁掉（`inset`）。

### 5.3 ChatGPT 操作（Claude in Chrome）
- 在「燃燈劫」專案裡開新對話（專案頁 `https://chatgpt.com/g/g-p-6a2fa318887c819192c646ad555298a8-ran-deng-jie/project`）。參考圖用 file_upload 傳到「附加相片」的 file input；上傳的檔案要放在 `/home/claude` 底下才傳得上去。
- 打完 prompt 按 Enter **有時候不會送出**，要截圖確認，沒送出就點右下角的送出鈕。
- 一張圖大約 1～2 分鐘。GPT 有時會自己挑毛病再畫第二版，要選第二張縮圖下載。
- 下載：點圖打開 → 右上角下載鈕 → Esc。檔名是 GPT 自己取的中文名，會進 Mac 的 `~/Downloads`。**其他 Claude 對話也會同時下載東西進來**，一定要 `ls -lt` 看檔名確認是自己這張，再複製成 `gpt/pN.png`。
- 額度大約 30 張後用完，會顯示重置時間。

---

## 6. 腳本表 `script.json`

```json
{
  "title": {"zh": "年・跨年", "en": "Nian: New Year's Eve"},
  "panels": {
    "1": {
      "img": "gpt/p1.png",
      "narration": {"zh": "中文旁白", "en": "English caption"},
      "narration_box_en": [0.03, 0.965, 0.83],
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
- `narration_box_en = [左, 底, 寬]`：英文旁白的橫式長方形，由底往上長。
- 台詞換行用 `\n`。中文標點不會落在行首（程式有避頭點）。

---

## 7. 合成指令

```bash
cd TempImage/comic_work
python3 compose_comic.py ep01_Nian/script.json zh ../../ArtSource/Comics/ep01_Nian_zh.png
python3 compose_comic.py ep01_Nian/script.json en ../../ArtSource/Comics/ep01_Nian_en.png
```

改字、改位置都只改 `script.json` 重跑，**不必重新出圖**。調位置時建議只輸出第 1 格局部來看，比較快：用臨時 json 只放那一格，再裁 `(30, 30, 1042, 1042)`。

---

## 8. 審稿流程與交稿前檢查清單

1. 劇本（每格畫面＋台詞＋旁白＋姓名牌放哪格）→ 作者審 → 作者說「開始」。
2. GPT 出 4 格（照第 5 節留白），中途回報進度。
3. 合成**中文版** → 作者審 → 修改。
4. 中文版審過，合成**英文版** → 作者審。
5. 存檔：成品進 `ArtSource/Comics/`，工作檔（ref、gpt 原圖、script.json、prompts.md）留在 `TempImage/comic_work/ep<編號>_<Key>/`。

交稿前自己先檢查：
- [ ] 閱讀順序是 Z 字、格號正確
- [ ] 姓名牌只出現在角色第一次出場那格，格式「血統＋階數 名稱」，沒遮到圖
- [ ] 中文旁白在左上直書；英文旁白在下方橫式、兩行內
- [ ] 文字沒蓋住角色的臉、手勢、劇情道具
- [ ] 對話框沒跟旁白擠在一起
- [ ] 音效字（尤其英文）沒被格子邊緣切掉
- [ ] 英文文化詞正確（例 Lunar New Year）

---

## 9. 已完成篇章

| 篇 | 角色 | 題材 | 成品 | 備註 |
|---|---|---|---|---|
| ep01 | 暴食二階 年（`Gluttonborn/Nian`） | 跨年：狂喝酒 → 倒數 → 煙火石化 → 躲衣櫃 | `ep01_Nian_zh.png`、`ep01_Nian_en.png` | GPT 共用 6 張；第 1 格重出過一次（舊圖 `gpt/p1_v1_foodblocked.png`） |

ep01 最終文字（中／英）：
- 1：旁白「年是一隻食量驚人又可愛的怪獸」／*Nian is an adorable monster with an astonishing appetite.*；台詞「酒！再來！今晚喝到天亮！」／*More booze! We're partying till dawn!*；姓名牌「暴食二階 年」／*Gluttonborn Tier II  Nian*
- 2：旁白「他只有一個缺點」／*He has just one weakness…*；畫外「3……2……1……」／*3… 2… 1…*
- 3：音效「砰！」「劈哩啪啦！」／*BOOM!* *CRACKLE-POP!*；年「！！！」
- 4：旁白「就是很怕過年」／*…he's terrified of Lunar New Year.*；年「……新、新年快樂……」／*H-happy… New Year…*

---

## 10. 第 1 篇踩過的坑（總整理）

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
| 英文旁白放下方遮到飯菜 | 出圖時預留左三分之一＋下方 22%，第 1 格重出（第 5.1 節） |
| 英文姓名牌、音效字太長，超出或蓋到旁白 | `_en` 後綴另外調大小和位置（第 6 節） |
| 「過年」翻成 New Year 會被當成元旦 | 寫 Lunar New Year（第 4.5 節） |
| Mac VM 沒有 Noto Sans CJK Black，合成程式跑不起來 | 字型放進 `TempImage/comic_work/fonts/` |
| 中文標點掉到行首（「！」單獨一行） | 程式加避頭點 |
| GPT 圖自帶細黑框，跟格框疊在一起 | 合成時自動內縮裁掉 |
| Enter 沒送出、Downloads 混進別的對話的檔案 | 截圖確認、`ls -lt` 對檔名（第 5.3 節） |
