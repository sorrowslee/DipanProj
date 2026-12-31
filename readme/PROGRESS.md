# 目前進度 (Current Progress)

> 返回 [文件總覽](README.md) ｜ 這是「做過什麼、怎麼演進」的變更日誌；各系統的「現狀說明」請看對應主題文件。
> **本檔一律倒序（最新在最上）**，新條目直接加在這段註記下方。記錄格式與大小封存規則見 [DOCS_GUIDE.md](DOCS_GUIDE.md)。
> 較舊條目（專案初期 ~ 2026-11-17，共 522 條；2026-08-21、2026-08-27、2026-10-01、2026-12-03 四次搬入）已**原文照錄**封存至 [archive/PROGRESS-archive.md](archive/PROGRESS-archive.md)，檔頭附逐條索引；查歷史脈絡去那裡，別當作已遺失。

* [x] **燃燈記憶・蟲族頁換成重製後的角色，一、二階對調（⏳ 未實機）**（2026-12-31，作者選「甲：舉鉗」）
  ① 只換人物，背景與爪籠沒動：獵殺者移到右前方、面向左舉鉗仰天嘶吼、放到最大；寄生體縮小站到左邊遠處樓頂、面向右；蟲皇照新設計重畫（無長爪、蟲翼披風），坐姿與王座不變。設計與踩坑見 [BURNING_LAMP_MEMORY.md](BURNING_LAMP_MEMORY.md) 版型表 `Swarmborn`、§7.12。
  ② 圖檔名與 meta 沿用；改 `MemoryLayoutTable`（位置、名牌）、`MemoryBloodlineTable`（備註）、`promo_en.csv`；`ArtSource/BurningLampMemory/08_Swarmborn/` 與中英文宣傳圖已重出。
  ③ 工作檔與舊版備份在 `TempImage/remake_Swarmborn_memory/`（`readme.txt` 有步驟）。GPT 對話：[獵殺者](https://chatgpt.com/g/g-p-6a2fa318887c819192c646ad555298a8-ran-deng-jie/c/6b35bc97-57dc-83ec-87be-52dfd3d2b6c5)、[蟲皇](https://chatgpt.com/g/g-p-6a2fa318887c819192c646ad555298a8-ran-deng-jie/c/6b35b060-817c-83ec-95b1-da1b0cea4ddc)。

* [x] **Q 版四格漫畫第 11 篇〈靈狐・絕對找不到〉中英文版完成（只動 ArtSource；程式、資料表沒動）**（2026-12-31 作者通過，中英文版都定稿）
  ① 劇情：剛學會變身術的靈狐跟小朋友玩躲貓貓，變成石頭、茶壺都露出耳朵和尾巴，他到最後還想不通為什麼會被發現。
  ② 成品 `ArtSource/Comics/original/ep11_SpiritFox_*.png`，發布用 `publish/tw/`、`publish/en/`，工作檔 `work/ep11_SpiritFox/`；製作規範 `COMIC_GUIDE.md` 已補最終文字與踩坑。

* [x] **Q 版四格漫畫第 10 篇〈鬼差・到底誰帶誰〉中英文版完成（只動 ArtSource；程式、資料表沒動）**（2026-12-31 作者通過，中英文版都定稿）
  ① 劇情：負責抓鬼的鬼差其實超級怕鬼，被問路的小女鬼嚇到抱住燈籠柱，最後反過來由小女鬼牽著他回陰曹地府。「怕鬼」的方向是作者給的，第 3、4 格旁白是作者審稿時補上、改寫的。
  ② 成品 `ArtSource/Comics/original/ep10_Warden_*.png`，發布用 `publish/tw/`、`publish/en/`，工作檔 `work/ep10_Warden/`；製作規範 `COMIC_GUIDE.md` 已補最終文字與踩坑。

* [x] **蟲族重製⑤：蟲皇專武「噬界蟲潮」做進遊戲，取代萬蟲巢（⏳ 未實機）**（2026-12-31，作者選「會傳染的蟲海」，看過預覽並定兩條規則）
  ① **玩法**：腳前湧出貼地蟲群，碰到怪就爬滿全身啃咬、怪照常行動；咬死後破體而出撲向附近下一隻；咬滿 2 秒沒死就鑽回土裡、不再往下傳。說明見 [BLOODLINE.md](BLOODLINE.md) §5d〈噬界蟲潮〉。
  ② **三把**：玩家版 115（配方 119）、夢境版 116（配方 120）、測試 920；表B 82 `DreamWeaponId` 67 → 116。icon `icon_swarmtide`（GPT 產，[對話](https://chatgpt.com/g/g-p-6a2fa318887c819192c646ad555298a8-ran-deng-jie/c/6b35ad83-6870-83ec-9a9e-2e5e345cc227)）。數值都是起手值。
  ③ **新增**：`SwarmTideShot.cs`、`SwarmTideSim.cs`、`SwarmTideField.cs`、`SwarmGnaw.shader`；配方表新欄 `BiteSeconds`（既有列沒補值）。
  ④ **接線**：`WeaponCastService.FireNormal`、`PlayerController`（出手點、`HandleBulletHit`）、`MonsterController.MarkDevoured`（被吃光的死法）、`WeaponModeSpec`／`RecipeEntry`／`WeaponManager`、`PlayModeStaticReset`；蟲龍捲的網格與圖集改成可共用。
  ⑤ **驗證**：真編譯（編輯器版、打包版）0 錯誤；遊戲的蟲群計算＋真正的 shader 在 Unity 外畫過整段。傷害與傳染的程式用到 Unity 物理，只編譯過、沒跑過。備份在 `TempImage/remake_Swarmborn_weapon/backup/`。

* [x] **蟲族重製④：蟲皇三階特效「蟲龍捲」做進遊戲，取代綠色咬擊（⏳ 未實機）**（2026-12-30，作者選四種異形蟲混用那版）
  ① **演出**：站定 3 秒後，四種異形蟲（鐮顎蟲、百節蟲、裂口蟲、魟形蟲，共 880 隻）從土裡鑽出、爬向蟲皇，盤旋成龍捲風包住他，再同種一股一股飛走；每 8～12 秒一次；走路／攻擊就立刻四散。說明與數值見 [BLOODLINE.md](BLOODLINE.md) §5b〈`SwarmStyle`〉。
  ② **新增**：`BloodlineSwarm.cs`、`BloodlineSwarmSim.cs`、`BloodlineSwarm.shader`、`Resources/VfxEffects/BloodlineSwarm/`、表B 第 51 欄 `SwarmStyle`（82 填 `SwarmTornado`）、`BloodlineSystem` 第 ㉓ 段、`PlayModeStaticReset` 一行；工具在 `tools/art/bloodline_Swarmborn/fx/`。
  ③ **移除**：82 的 `HitVfxId` 40（綠色咬擊，特效包）清空；第六層 `BloodlineHitFx` 的程式與 VfxTable 40 留著、目前沒人用。⚠ 萬蟲巢 67／68 本身沒設打中特效，所以現在打中怪沒有特效，等專武重做一起補。
  ④ **預覽過程**：v1 甲蟲（爬行像平移、散場像被打散）→ v2 步態＋自己飛散 → 換蟲：地球上的蟲四款（作者否決：「太沒fu」）→ 異形蟲四款 → 四種全用。影片與素材在 `TempImage/remake_Swarmborn_fx/`。
  ⑤ **驗證**：真編譯（編輯器版、打包版）0 錯誤；在 Unity 外直接執行遊戲的計算程式＋真正的 shader 畫出整段，跟預覽並排一致。修掉兩個只在遊戲會出現的顏色問題（PROBLEMS **E54**）。改之前的檔案備份在 `TempImage/remake_Swarmborn_fx/backup_game/`。

* [x] **Q 版四格漫畫第 9 篇〈寄生體・兩隻手才做得到的事〉中英文版完成（只動 ArtSource；程式、資料表沒動）**（2026-12-30 作者通過，中英文版都定稿）
  ① 劇情：左手變成大爪子的寄生體，拉拉鍊、吃漢堡、比愛心都出糗，最後發現爪尖幫貓抓癢特別厲害，貓咪排了一長排。笑點方向是作者定的。
  ② 成品 `ArtSource/Comics/original/ep09_Parasite_*.png`，發布用 `publish/tw/`、`publish/en/`，工作檔 `work/ep09_Parasite/`；製作規範 `COMIC_GUIDE.md` 已補最終文字與踩坑。

* [x] **蟲族重製③：二階獵殺者、三階蟲皇正式序列圖替換：切割、位置對齊、攻擊挑幀、出手幀、體型、影子、比例表（⏳ 未實機；程式沒改）**（2026-12-30，作者 AutoSprite 合圖 8 張在「下載」資料夾，複本 `TempImage/remake_Swarmborn_seq/src/`）
  ① **切割**：512 格、跨線率 0%。獵殺者四個動作各 25 張；蟲皇 idle 15、walk 22、attack 25、dead 25。檔名 `Ravager2-iso_*`、`Swarm Emperor2-iso_*`。沒有畫進去的特效；雜點只有蟲皇 dead 13 px，已清。⚠ 蟲皇舊圖是 **512 畫布**，這次跟其他重製血統一樣改成 **256**（catalog `pixelSize` 與影子表一起改）。
  ② **對齊**：四個動作的身體原圖就一樣大，不縮放、只平移（256 px）：獵殺者 walk (+2,+6)、attack (+2,+2)、dead (+27,+11)；蟲皇 walk (0,+1)、attack (0,−2)。
  ③ **attack 挑幀**：獵殺者取原圖 1、2、3、4、7、**8**、9、10、12、14、16（第 5、6 張螯揮過背後糊成一團，砍；第 16 張之後幾乎不動，砍）；蟲皇取 1、5、6、7、**8**、18、19、20、22、25（中間停住與第二次小出拳砍掉）。都**重新編號**，粗體是出手那張（螯／拳伸到最遠）。
  ④ **資料**：表B 81 `BodyScale` 1.43 → **1.55**（大角佔掉一截可見高，補回來背部才跟法夫納同級）、`AttackReleaseFrame` 7 → **6**；82 `AttackReleaseFrame` 維持 5、`AttackScale` 留空 → **0.89**（攻擊整段蹲低，自動正規化會放大 1.13 倍）。影子表 8 列：獵殺者四列、蟲皇 attack／dead 手填（自動值被巨螯、大角、頭髮披風、單腳帶偏），蟲皇 idle／walk 自動。`catalog.json` 八筆更新；GA／SA 158 張逐位元一致、無缺檔。比例表已重跑（`lineup_03.jpg`）。
  ⑤ **已知限制**：兩階攻擊原圖沒有畫「收回站姿」，收手後直接接 idle；蟲皇出拳那張是背側面，按住攻擊時看不到臉。要改只能重出 attack。
  <br>**同日蟲皇 attack 換成第二版**（作者：第一版有傾斜的感覺，自己重出）：站直、側身抬手號令。挑幀＝原圖 1、4、6、8、10、12、14、**20**（掌心向上、手伸最遠＝出手，按住停在這張、看得到臉）＋收手倒放 23、16、12、10、8、6、3，共 15 張，檔名 `Swarm Emperor3-iso_*`；平移 (−2,−6)。表B 82 `AttackReleaseFrame` 5 → **8**、`AttackScale` 0.89 → **0.95**（原圖站得比 idle 高約 4%）；影子 attack 手填 (3,63,90)；catalog 15 張。上面⑤的兩個限制對蟲皇不再成立。原圖只看得到一隻腳（另一隻被擋住）。腳本 `tools/install_emp_attack2.py`，第一版的幀在 `backup_old_seq/Swarm Emperor/{GA,SA}/attack_v2_tilt/`，改前的表在 `backup_tables_atk2/`。
  ⑥ 舊幀（含 .meta，GA／SA 各一份）在 `TempImage/remake_Swarmborn_seq/backup_old_seq/`，改前的表與 catalog 在 `backup_tables/`；腳本 `tools/proc_swarm.py`、`install_swarm.py`；預覽 `Ravager_preview.gif`、`Swarm_Emperor_preview.gif`。

* [x] **Q 版四格漫畫第 8 篇〈龍奴・我偏要！〉中英文版＋龍奴 Q 版圖重畫完成（只動 ArtSource；程式、資料表沒動）**（2026-12-30 作者通過，中英文版都定稿）
  ① 劇情：最討厭被命令的龍奴，被客棧婆婆用「不准」哄著吃飯、擦藥、蓋被子。成品 `ArtSource/Comics/original/ep08_Thrall_*.png`，發布用 `publish/tw/`、`publish/en/`，工作檔 `work/ep08_Thrall/`。
  ② 龍奴 Q 版圖照重製後的造型重畫（單手手銬、腳踝皮帶、純黑髮、冷灰膚色），取代 `ArtSource/Chibi/Blazeborn/Thrall.png`；舊圖備份 `TempImage/chibi_work/backup_old/Thrall_before_1230.png`。
  ③ `compose_comic.py` 新增對話框 `icon`（台詞旁的小表情圖示）；前七篇十四張重合成逐位元不變。
  ④ 發布圖資料夾依作者要求分成 `publish/tw/`、`publish/en/`，`export_comic.py` 看檔名結尾自動分。

* [x] **Q 版四格漫畫第 7 篇〈蛟人・長角了！〉中英文版完成（只動 ArtSource；程式、資料表沒動）**（2026-12-30 作者通過，中英文版都定稿）
  ① 劇情：盼著長角 → 早上摸到頭頂凸起 → 跳起來到處炫耀 → 爸媽說是昨晚撞到頭。第 4 格由爸媽說破是作者的構想。
  ② **第一版被退**：第 1 格多畫一隻手（AI 自檢漏看）、第 3 格跟第 2 格姿勢太像、第 3、4 格背景太空。三條都寫進 `COMIC_GUIDE.md` 第 8、10 節的檢查清單。
  ③ 成品 `ArtSource/Comics/original/ep07_Jiao_*.png`，發布用 `publish/tw/ep07_Jiao_zh.jpg`、`publish/en/ep07_Jiao_en.jpg`，工作檔 `work/ep07_Jiao/`。

* [x] **蟲族重製②：蟲皇拿掉雙手長爪、二階獵殺者重新設計（獨角仙大角的混種巨蟲），兩階的基礎圖與六張立繪都已安裝**（2026-12-30；只動 ArtSource 與 Talk 立繪，資料表、程式沒動；⏳ 未實機；序列圖同日換好，見③）
  ① **蟲皇**（作者：左右手的長爪移除，單純的手臂就好；看圖核准）：以重製①的基礎圖為底只改手臂，腕上留一圈素的骨白護腕。基礎圖腳底 863、兩腳中點 512。立繪維持寬版：normal 用核准的 1254 原圖縮放對位；happy 抬手、cry 撫胸、fear 舉掌、hurt 按肋側。angry 第一版咬牙露齒，作者退回（「太醜了，不要做這種很醜的表情」）⇒ 改成**閉嘴的冷怒**：眉壓低、紅眼發亮、握拳。
  ② **獵殺者**（作者：各種蟲類的混合體，看不出東方或西方；再加獨角仙大角）：甲蟲頭＋Y 字大角、六顆橘眼、鍬形蟲大顎、蠍螯、**四指甲殼怪物手**、裂殼透橘光、蜈蚣節腹甲，掛著一階外套的碎片。試過「全身轉 3/4 側面、螯鐮離地」版，作者退回（「根本就是 Q 版的」），選回概念圖的姿勢（身體低、手很長、巨螯垂地）。
  <br>左手原本是螳螂鐮，六張立繪裝好後作者發現每張造型都不一樣（鐮、爪、刺混在一起，結構不清楚，GPT 每次畫法不同）⇒ 改成**大號怪物手**：三粗指＋一拇指，甲環加骨爪。基礎圖與六張立繪全部重出。
  ③ **獵殺者基礎圖**：腳底 864、兩腳中點 512、角頂 159、左右 191～928。⚠ 角與螯佔位，身體比一般角色小，進遊戲要用 BodyScale 補；螯尖落在腳底帶，影子錨點要手動校正（左手最低 y=789，不影響）。
  ④ **獵殺者立繪改寬版**（舊的是窄版 1024×1536；程式看圖片比例自動切換，不用設定）。照基礎圖姿勢直接放，臉會被對話框擋住 ⇒ 上身稍微抬起、頭抬到肩高，駝背與長手不變。倍率 0.93、往右移 140，讓角尖不出畫面、臉落在轉換面板窗內。蟲沒有表情肌，情緒靠大顎開合、眼睛亮度與姿勢。
  ⑤ **踩過**：GPT 畫怪物「開心／憤怒」會自己長出滿口牙的獸嘴、把六顆眼合成兩條縫，畫「害怕」會變卡通大圓眼 ⇒ prompt 要寫明口器、眼睛跟 normal 完全一樣。`cmatch.py` 整張校色會把火焰染成黃綠、紅翅變暗 ⇒ 校色時保護高彩度的橘黃與紅色區（`emp_talk2.py`、`rav_talk4.py`）。怪物手版另外重出三張：happy 巨螯捲成蠍尾、cry 手變小又沒骨爪、fear 最下面那指斷掉 ⇒ **每張都要放大數手指**；手遮在胸前最容易壞，fear 改成左手垂下、巨螯橫在肚子前當盾牌。
  ⑥ **檢查**：`check_bloodline_portraits` 兩階都是 FAIL 0，WARN 看過總表可接受（獵殺者只有角尖略高過螢幕頂線；轉換面板臉完整；蟲皇 happy 往前伸手所以右緣較寬）。
  ⑦ 產圖 33 次（純綠底；其中怪物手版 10 次）。怪物手版對話：[左手改版](https://chatgpt.com/g/g-p-6a2fa318887c819192c646ad555298a8-ran-deng-jie/c/6b34ba62-0118-83ec-b482-f68ab2776d50)、[normal](https://chatgpt.com/g/g-p-6a2fa318887c819192c646ad555298a8-ran-deng-jie/c/6b34e48c-6ce8-83ee-9e06-03bc27ca39f5)、[happy・angry・fear](https://chatgpt.com/g/g-p-6a2fa318887c819192c646ad555298a8-ran-deng-jie/c/6b34e551-1750-83ec-b5a3-29fc0a391bd1)、[cry・hurt](https://chatgpt.com/g/g-p-6a2fa318887c819192c646ad555298a8-ran-deng-jie/c/6b34e587-a5ac-83ec-a296-84c2f8107f45)。先前（鐮刀版與蟲皇）：[獵殺者大角](https://chatgpt.com/g/g-p-6a2fa318887c819192c646ad555298a8-ran-deng-jie/c/6b34a4bc-e318-83ec-b2a9-2c27572e6393)、[獵殺者 normal](https://chatgpt.com/g/g-p-6a2fa318887c819192c646ad555298a8-ran-deng-jie/c/6b34a9ac-c594-83ec-a0d7-fac43228b80d)、[獵殺者 happy・angry](https://chatgpt.com/g/g-p-6a2fa318887c819192c646ad555298a8-ran-deng-jie/c/6b34aad3-4e5c-83ee-bf0a-90426e903aa4)、[獵殺者 cry・hurt・fear](https://chatgpt.com/g/g-p-6a2fa318887c819192c646ad555298a8-ran-deng-jie/c/6b34aaea-4ab0-83ee-b4d3-185e1df613ae)、[蟲皇基礎圖](https://chatgpt.com/g/g-p-6a2fa318887c819192c646ad555298a8-ran-deng-jie/c/6b34a35a-379c-83ec-ba88-0e0b8b7766b2)、[蟲皇 happy・fear](https://chatgpt.com/g/g-p-6a2fa318887c819192c646ad555298a8-ran-deng-jie/c/6b34a503-02c4-83ec-a458-30b07382a43d)、[蟲皇 cry・hurt](https://chatgpt.com/g/g-p-6a2fa318887c819192c646ad555298a8-ran-deng-jie/c/6b34a5bc-0718-83ec-84c1-95ec7a0ad194)、[蟲皇 angry](https://chatgpt.com/g/g-p-6a2fa318887c819192c646ad555298a8-ran-deng-jie/c/6b34a9c6-f148-83ee-a527-8a1d5b854094)。
  ⑧ 備份在 `TempImage/remake_Swarmborn/backup/`：`base/Ravager.png`（最舊）、`base/Ravager_nohorn.png`、`base/Ravager_scythe.png` 與 `talk3_scythe/`（鐮刀版）、`base/Swarm Emperor_blade.png`、`Talk/Ravager/`、`Talk_blade/`（有長爪的蟲皇）。

* [x] **蟲族重製①：一階寄生體、三階蟲皇的 1024 基礎圖重畫＋立繪（寄生體六張、蟲皇五張）重畫並安裝（只動 ArtSource 與 Talk 立繪；序列圖、catalog、資料表、程式都沒動；⏳ 未實機、待作者看圖）**（2026-12-30 作者：一、三階基礎圖都重畫，立繪由 AI 判斷修或重畫；做完再處理二階獵殺者）
  ① **規格檢查**：寄生體、獵殺者舊基礎圖 500×500、面向左、沒對齊；蟲皇 1024 對齊正確但面向左。寄生體立繪是紫眼、咖啡褲，巨爪長在靠鏡頭的手（序列圖是橘眼、炭黑褲、巨爪在遠的那隻手），happy／cry／fear 的骨刃不見。蟲皇除 normal 外五張有純黑殘塊與鋸齒。獵殺者五張也有黑塊，等重製不修。
  ② **寄生體**：以序列圖為準（眼色、哪隻手是巨爪），所以序列圖不用重出。基礎圖 `fit_sprite.py --top 140`：腳底 862、兩腳中點 512。立繪六張動作重新設計，每張都看得到完整骨刃；共用倍率 0.9129、`--top 215`。
  ③ **蟲皇**：設計不動、約 7 頭身維持。基礎圖 `--top 146`：腳底 863、兩腳中點 512。立繪 normal 合格、沿用；其餘五張先試本機清黑塊，邊緣仍毛、還誤挖身體 ⇒ 改成重畫，附 normal 當母版＋舊表情當姿勢參考，一次過。
  ④ **校色**：GPT 重畫偏暖 ⇒ 新工具 `cmatch.py`。踩過：局部色差校正會留色暈；動作差太多的表情自己擬合會校過頭，要共用係數。寄生體立繪的紫比基礎圖偏紅約 18 度，也在本機轉回。
  ⑤ **產圖**：ChatGPT 送出 13 次（純綠底）、重產 0、擋圖 0；蟲皇基礎圖 GPT 自己多出一版，用第一版。
  ⑥ **檢查**：`check_bloodline_portraits` FAIL 0、WARN 3，看過總表可接受：寄生體 hurt 巨爪垂下所以右緣差 101px、低頭頂差 22；蟲皇角尖高度差 12px；蟲皇轉換面板只切到肩甲與角，臉完整（跟舊版相同）。
  ⑦ 舊圖備份 `TempImage/remake_Swarmborn/backup/`（`base/`、`Talk/`、`Talk_SA/`），後製腳本 `par_talk.py`、`emp_talk.py`、`emp_base2.py` 在同一個工作夾。序列圖沒換，角色高度對照表不用重跑。

* [x] **Q 版血統角色補 7 張、重畫法夫納，收錄進 `ArtSource/Chibi/`（只動 ArtSource；程式、資料表沒動）**（2026-12-29 作者看圖通過）
  ① 新增：狂族 `Lycaon`、`Fenrir`；靈根 `NascentSoul`、`DivineForm`；雲龍 `Jiao`、`Chiwen`、`Yinglong`（新資料夾 `Cloudborn/`）。重畫：熾龍 `Fafnir`（舊圖是重製前的帥龍，備份在 `TempImage/chibi_work/remake8/backup_old/`）。
  ② 60 個血統角色現有 54 張，只缺還沒重製的機甲、女妖各三階。龍奴有小差異，先不動。
  ③ `PERSONALITY.md` 補上這 7 個角色的個性（AI 初稿，等作者改），法夫納的定位與造型提醒改成新造型。
  ④ GPT 共 9 次出圖（化神期重出一次修色），對話連結：[萊卡翁・元嬰期・螭吻](https://chatgpt.com/g/g-p-6a2fa318887c819192c646ad555298a8-ran-deng-jie/c/6b3386a9-5dac-83ec-a54b-7281a9db94a6)、[芬里爾・化神期・法夫納](https://chatgpt.com/g/g-p-6a2fa318887c819192c646ad555298a8-ran-deng-jie/c/6b3386d5-48f0-83ee-9779-fe0ab15e681f)、[蛟人・應龍](https://chatgpt.com/g/g-p-6a2fa318887c819192c646ad555298a8-ran-deng-jie/c/6b33870d-e40c-83e8-9327-5ea6a7cc304a)。

* [x] **燃燈記憶熾龍頁重做（角色重製後）放進遊戲，中英文宣傳圖重出**（2026-12-29 作者看圖定稿；⏳ 未實機）
  <br>主題「同一把火」：法夫納放大當坐騎、龍奴趴在他背上緊抓、尼德霍格站在背上單掌推向世界樹的樹根狂笑，背後火龍同方向噴火。
  <br>**改了**：`Resources/UI/BurningLampMemory/Backgrounds/Blazeborn(.png／_Fill.png)`、`Bloodlines/Blazeborn/{Thrall,Fafnir,Nidhogg}(.png／_sil.png)` 換圖（meta 沿用原 guid，六張改 FullRect）；`MemoryLayoutTable.csv` 版型 `Blazeborn` 11 列、`MemoryBloodlineTable.csv` 第 7 系列（天空色、備註）；`tools/memory/promo_en.csv` 第 7 列（系列名改回左上、三個名牌位置）。**程式沒動**。
  <br>**驗證**：用遊戲資料表重畫整頁，跟定稿逐像素比最大差 2 階；兩張表欄數正確、guid 不重複；剪影 0／1／2 階取得狀態、21:9 外圈都看過。
  <br>舊頁備份 `TempImage/burning_lamp_memory/ui_art/blazeborn/remake/backup_old_page/`。踩過的坑見 BURNING_LAMP_MEMORY〈7.11〉。

* [x] **Q 版四格漫畫第 6 篇〈築基期・萬物皆可為劍〉中英文版＋築基期 Q 版圖完成（只動 ArtSource；程式、資料表沒動）**（2026-12-29 作者通過中文版，一次過）
  ① 看仙人御劍 → 劍太貴買不起 → 莊嚴地讓掃把浮起來 → 騎著掃把被女巫當成同行。成品 `ArtSource/Comics/original/ep06_Foundation_zh.png`／`_en.png`，發布用在 `publish/tw/`、`publish/en/`，工作檔 `ArtSource/Comics/work/ep06_Foundation/`。
  ② 先補 Q 版圖 `ArtSource/Chibi/SpiritRoot/Foundation.png`，個性寫進 `PERSONALITY.md`。
  ③ `compose_comic.py` 新增 `labels`（場景裡的字：價牌、招牌）；前五篇十張重合成逐位元不變。

* [x] **Q 版四格漫畫：新增發布用壓縮流程（只動 ArtSource；程式、資料表沒動）**（2026-12-29 作者：成品約 5MB 太大，壓到一半，原圖留備份）
  ① 新工具 `ArtSource/Comics/tools/export_comic.py`：原圖收在 `ArtSource/Comics/original/ep*.png`（同日依作者要求從最外層收進資料夾），壓好的 JPG 放 `ArtSource/Comics/publish/`，發文用這裡的（2026-12-30 起依作者要求分成 `tw/` 中文版、`en/` 英文版，程式看檔名結尾自動分）。
  ② 前五篇中英文 10 張已壓：39.6MB → 18.8MB，尺寸不變，放大比對看不出差別。
  ③ 之後每篇定稿都要跑，寫進 `COMIC_GUIDE.md` 第 1、7、8 節。

* [x] **Q 版四格漫畫第 5 篇〈石像鬼・姿勢很重要〉中英文版完成（只動 ArtSource；程式、資料表沒動）**（2026-12-29 作者通過中文版，一次過）
  ① 晚上守護大家 → 天亮變成帥氣石像 → 半夜放空挖鼻孔 → 忘了恢復姿勢，挖著鼻孔變成石像被遊客拍照。成品 `ArtSource/Comics/original/ep05_Gargoyle_zh.png`／`_en.png`，工作檔 `ArtSource/Comics/work/ep05_Gargoyle/`。
  ② 四格同場景同鏡位，照順序出圖就對得齊；合成程式沒改。
  ③ 「白天變石頭」查過是現代作品的印象、不是古老傳說，註記在 `COMIC_GUIDE.md` 第 9 節與 `PERSONALITY.md`。

* [x] **Q 版四格漫畫第 4 篇〈狼人・太圓了〉中英文版＋狼人 Q 版圖完成（只動 ArtSource；程式、資料表沒動）**（2026-12-29 作者通過，中英文版都定稿）
  ① 看到滿月就長嚎 → 對荷包蛋也嚎 → 公園裡拚命忍 → 公車上對大叔的光頭嚎叫。成品 `ArtSource/Comics/original/ep04_Werewolf_zh.png`／`_en.png`，工作檔 `ArtSource/Comics/work/ep04_Werewolf/`。
  ② 狂族原本沒有 Q 版圖，先補 `ArtSource/Chibi/Feralborn/Werewolf.png`，個性寫進 `PERSONALITY.md`。其餘缺圖清單（14 張＋法夫納要重畫）在 `COMIC_GUIDE.md` 第 3 節。
  ③ 作者看不出第 3 格的飛盤是什麼 ⇒ 移除，只留路燈和氣球。第 4 格補車廂內牆；第 1、3、4 格另做英文版底圖，避免旁白蓋到腳。
  ④ `compose_comic.py` 的 `crop` 可分語言（`crop_en`）；前三篇六張重合成逐位元不變。

* [x] **熾龍重製⑨：移除尼德霍格攻擊時的熔岩爆、新手夢境暫鎖尼德霍格（⏳ 未實機）**（2026-12-29 作者：焚天龍影就是用來取代它的）
  ① 表B 72 的 `AttackVfxId` 39、`AttackFxGap` 1.5 清空。第五層 `BloodlineAttackFx` 程式保留，目前沒有血統用。
  ② VfxTable 39 與素材先留：天狼焚爪 64 發射時還在用。
  ③ `DreamTutorialFlow.DebugForceBloodlineId` 0 → **72**，⚠ 測完要改回 0。
  ④ 備份在 `TempImage/remake_Blazeborn_fx/backup_attackfx/`。

* [x] **魔狼爪 71 打中的特效換成自製火團、移除地獄火柱 VfxTable 48、特效包盤點寫進 TODO（純資料；⏳ 未實機）**（2026-12-29 作者交辦）
  ① 武器 71：`HitEffectID` 17 → 空、`HitBurstID` 空 → **6**（跟尼德霍格之怒、焚獄炎杖同一種火團）。子彈本身的五道焰刃、傷害、配方 72 沒動。
  ② VfxTable **48** 整列刪除（武器、程式、場景、地圖都沒有引用），素材 `VfxEffects/HellfireTrail/` 移到專案根 `_to_delete/`，等作者自己刪。
  ③ VfxTable **17** 紅色地上火焰從此沒人用，作者沒說要刪，先留著。
  ④ **盤點**：拿遊戲裡的圖跟素材庫逐張比輪廓，列出哪些特效還是特效包、誰在用、哪些沒人用 ⇒ TODO〈逐步移除特效包〉；換的工作作者之後進行。
  ⑤ 改前的表與文件備份在 `TempImage/nidhogg_weapon/backup_wolfclaw/`。

* [x] **焚獄炎杖 69 改用自製火焰「火球串」，不再用特效包（只換外觀；C# Roslyn 全專案 0 錯誤；⏳ 未實機）**（2026-12-29 作者：想把特效包的特效慢慢移除，AB 兩案選剩的 A 給焚獄炎杖）
  ① 武器 69：`TrailEffectID` 48 → 空、`TrailSpikeID` 空 → **6**（`HellfireBall`）；`HitEffectID` 17 → 空、`HitBurstID` 空 → **6**（跟尼德霍格之怒同一種火團）。傷害、配方 70、圖示、說明都沒動。
  ② `HellfireFx` 的火球串早一點變暗紅（熄滅的碎屑原本像橘色紙片）；火焰噴射不受影響。
  ③ 妲己仍借用 69，會跟著換；她的專武作者之後重製。備份在 `TempImage/nidhogg_weapon/backup_firestaff/`，新舊對照影片 `out/Firestaff_old_vs_new.mp4`。

* [x] **熾龍重製⑧：尼德霍格之怒從「火柱」改成「火焰噴射」（只換外觀；C# Roslyn 全專案 0 錯誤、shader 在 Unity 外實際畫過；⏳ 未實機）**（2026-12-29 作者從兩案選 B）
  ① **為什麼**：作者看到 ⑦ 的火柱覺得怪——中間那根細的是正在熄滅的火柱，而且原本的感覺是「一顆火球接一顆火球，像火焰噴射」。我只看舊圖單張，誤認成火柱。
  ② **兩案**：A 火球串（從地面冒出來往上散）、B 火焰噴射（往前衝、火舌往後拖）。作者選 **B**，A 保留以後用 ⇒ 地刺表第 5 列改成 `HellfireJet`、新增第 6 列 `HellfireBall`（沒有武器用）。火柱的程式與圖拿掉。
  ③ **細修**：老火球的球心退成帶紋路的橘紅、碎口燒紅、撞牆時截住不穿牆、照先後順序畫。做法見 GROUND_SPIKE §5c。
  ④ **資料**：配方、傷害、速度、射程、武器表都沒動；改的是地刺表第 5、6 列、道具 113／919 說明文字、配方 118 的名稱註記。火柱版備份在 `TempImage/nidhogg_weapon/backup_v1_pillar/`，影片在 `out/`。

* [x] **熾龍重製⑦：尼德霍格專武「尼德霍格之怒」——特效包換成 GPT 手繪火焰＋shader，夢境版＋玩家版＋icon（C# Roslyn 全專案 0 錯誤、shader 在 Unity 外實際畫過；⏳ 未實機）**（2026-12-28 作者交辦、AI 直接做完）
  ① **評估**：可行，而且比三階特效單純——不用烤序列圖，GPT 畫靜態火焰、動作全由 shader 做。ChatGPT 共 3 次送出（四柱、四團、icon），全部一次過、擋圖 0。
  ② **夢境版 114**：照抄焚獄炎杖 69（共用配方 70、傷害 50），沿路火柱與打中怪／牆的火團換成自製（地刺表第 5 列、爆炸表第 6 列，都是 `Style=Hellfire`）。表B 72 `DreamWeaponId` 69 → **114**。**舊武器 69 沒動**（妲己還借用），要退回只要把這一欄改回 69。
  ③ **玩家版 113**：配方 118＝拿掉分裂、追蹤、連擊，其他同 70；傷害 30／耗魔 7／冷卻 0.7（起手值，比照旱魃印每秒 40 傷）。測試 919。
  ④ **做法**見 GROUND_SPIKE §5c：上百根火合成一個網格一次畫完。跟舊版不同的三點：火根貼地（舊圖以中心對齊，會低於路徑）、大小吃須彌珠、顏色由玫紅變橘紅。
  ⑤ **途中修過**：碎掉像碎紙 → 改成外緣先燒掉、縮成亮筋；上百根疊在一起糊成一片橘 → 加「燒越久越暗紅」。
  ⑥ **icon** `icon_nidhoggwrath`：焦黑的世界樹根短杖，玄鐵龍首咬住杖頭、口中噴火，樹根裂縫透熔岩，銅環＋暗紅流蘇；風格錨點用應龍淚那次的六張參考圖。
  ⑦ 改前的程式與表在 `TempImage/nidhogg_weapon/backup/`，GPT 原圖在 `work/`，新舊對照影片在 `out/`。

* [x] **熾龍重製⑥：尼德霍格三階特效「焚天龍影」（新元件＋shader＋烤好的火焰序列圖＋表B 第 50 欄；C# Roslyn 全專案 0 錯誤、shader 在 Unity 外實際畫過；⏳ 未實機）**（2026-12-28 作者三版預覽後定案：「這張可以，幫我做進遊戲中吧」）
  ① **演什麼**：站定 3 秒後火從腳底螺旋捲上身（前半圈在身前、後半圈在身後）→ 頭頂聚成火球 → 爆開成純火焰的龍首 → 仰頭、前撲噴火 → 燒散；每 8～12 秒再來。走路／攻擊就留在原地燒散。攻擊的熔岩爆 39 照舊。
  ② **預覽過程**：展翅火龍（退：太醜）→ 寫實龍首（退：龍頭太具體）→ 純火焰龍首（過）。龍圖 GPT 產、火是流體模擬。
  ③ **做法**見 BLOODLINE §5b〈`FireDragonStyle`〉：流體即時算不動，離線烤 207 格成 4 張單通道圖集，檔案 4.3 MB、記憶體約 7 MB，變身時背景載入、換血統釋放。第一次烤存紅通道，顏色變平 ⇒ 改存綠（PROBLEMS **E53**）。
  ④ **跟預覽不同的地方**：鏡頭跟隨時角色在畫面正中央，原尺寸的龍會被上緣切掉 ⇒ 自動縮到約 0.68，空間夠才用原尺寸。
  ⑤ **資料**：`BloodlineTable.csv` 表頭加 `FireDragonStyle`，只有 72 填 `FireDragon`（並補到 50 欄、`Note` 補一句），其他列沒動。改前的表與三支 .cs 在 `TempImage/remake_Blazeborn_fx/backup_code/`。遊戲構圖影片 `TempImage/remake_Blazeborn_fx/out/Nidhogg_fire_dragon_ingame.mp4`。

* [x] **熾龍重製⑤：二階法夫納正式序列圖替換：切割、大小統一、攻擊挑幀、出手幀、影子、比例表（⏳ 未實機；程式沒改）**（2026-12-28，作者 AutoSprite 合圖 4 張在「下載」資料夾，複本 `TempImage/remake_Blazeborn_seq/src/`）
  ① **切割**：512 格，跨線率 0%；idle 16、walk 25、attack 25、dead 25。檔名 `Fafnir2-iso_*`。idle、walk 尾接首的差異在相鄰兩張的範圍內；沒有雜點，沒有畫進去的特效。
  ② **大小**：idle 比另外三個動作小約 1/6（256 圖高 117 對 140），直接用的話 dead 會放大 1.2 倍 ⇒ idle 從 512 原圖用較大的縮比（×1.197）重新縮圖，比事後放大清楚，四個動作第 1 張等高、腳底與腳中心對齊。自動正規化後 walk 1.016、attack 0.995 ⇒ `WalkScale`／`AttackScale` 留空。
  ③ **attack**：原圖揮兩次，兩次的第一張轉場（第 5、17 張）金爪都糊成一團 ⇒ 砍。採第二次揮擊（第 18 張爪形、第 20 張臉與金爪都比第 6、8 張清楚），順序＝原圖 1、2、15、16、**18**、19、20、21、23、24、13，**重新編號 01～11**，出手幀 **5**。
  ④ **已知限制**：出手幀手臂橫過臉前，按住攻擊會停在看不到臉的這張（兩次揮擊都這樣），而且這幾張前臂不是金色、只有手掌是金色；要改只能重出 attack。
  ⑤ **資料**：表B 71 `AttackReleaseFrame` 11 → **5**，`BodyScale` 維持 1.5（跟螭吻、元嬰期、萊卡翁同級）；`ShadowAnchorTable` idle／walk／attack 手填（自動值把尾巴、伸直的手算進寬度）、dead 自動；`catalog.json` 四筆更新，檔案存在與 GA／SA 一致都驗過。比例表已重跑（`lineup_03.jpg`）。
  ⑥ 舊幀（含 .meta，GA／SA 各一份）在 `TempImage/remake_Blazeborn_seq/backup_old_seq/`，改前的表與 catalog 在 `backup_tables/`；腳本 `tools/proc_fafnir.py`、`install_fafnir.py`；預覽 `Fafnir_preview.gif`。

* [x] **螭吻血統轉換面板位置修正**（2026-12-28 作者實機截圖：只看得到一隻眼、嘴被切掉）：新增 `Talk/Cloudborn/Chiwen/intro.png`（normal 左移 70 px，GA／SA 各一份＋新 GUID meta、`catalog.json` 加一筆），六張對話立繪不動。照作者截圖對準倍率模擬過：左移 0 跟截圖一致，左移 70 露出兩側眉眼與嘴前半；⏳ 未實機。改前 catalog 在 `TempImage/remake_Cloudborn/intro_Chiwen/`。

* [x] **熾龍重製④：一階龍奴窄版立繪六張重畫並安裝（只動 Talk 立繪；catalog、表、序列圖沒動；⏳ 未實機）**（2026-12-28 作者：重繪）
  ① **為什麼**：舊立繪膚色偏粉、小腿纏繃帶、腳像人腳，跟新基礎圖對不上；髮尾與角旁有黑色殘塊，fear 還多一副手銬。
  ② **產圖**：照狼人立繪的前例——新基礎圖決定造型與配色，舊立繪只決定構圖、姿勢、表情。ChatGPT 同一對話一次一張、純綠底，共 6 次送出、擋圖 0（hurt 由 GPT 自己重出一版，採修正版）。prompt 寫死「只有靠鏡頭那隻手有手銬」；hurt 寫成 exhausted, in pain、no liquid，沒被擋。
  ③ **後製**（`TempImage/remake_Blazeborn/tfit.py 1`）：不縮放，六張共用水平位移、各自貼底；清邊緣綠；後五張膚色在 Lab 統一到 normal（原本略紅、略暗）。fear 的拇指被染黃，另外在本機修色（重跑 `tfit.py` 會蓋掉，要再修一次）。
  ④ **檢查**：`check_bloodline_portraits` FAIL 0、WARN 3，看過總表可接受：hurt 彎腰所以頭低 37px、happy／angry 的手張得較開；作者螢幕頂只切到角尖；轉換面板只切到髮尖，臉完整。
  ⑤ 舊圖備份 `TempImage/remake_Blazeborn/backup/Talk/Thrall`、`Talk_SA/Thrall`。龍奴序列圖沒換，走路時龍爪變鞋子的問題還在。

* [x] **Q 版四格漫畫第 3 篇〈覓血者・當血族的真相〉中英文版完成（只動 ArtSource；程式、資料表沒動）**（2026-12-29 作者通過中文版，不用調整）
  ① 想像中又強又帥 → 每天餓著找血 → 義大利麵加了大蒜 → 白天窗簾被婆婆拉開變成灰。成品 `ArtSource/Comics/original/ep03_Bloodseeker_zh.png`／`_en.png`，工作檔 `ArtSource/Comics/work/ep03_Bloodseeker/`。
  ② GPT 四格都一次過，三格在本機小修（剪影提亮補蝙蝠、補地面、去掉叉子），程式 `prep.py`。
  ③ `compose_comic.py` 新增：同一格多個旁白 `narrations`、旁白 `\n` 換欄、英文版專用圖 `img_en`、對話框文字範圍 `inner`；第 1、2 篇四張重合成逐位元不變。用法寫進 `COMIC_GUIDE.md` 第 4.2、6 節。

* [x] **Q 版四格漫畫第 2 篇〈遊屍・交朋友〉中英文版完成；第 1 篇〈年〉中英文版重合成（只動 ArtSource 與 TempImage；程式、資料表沒動）**（2026-12-28 作者通過中文版）
  ① **第 2 篇**：遊屍始終面無表情、沒朋友，把西方殭屍認成同伴。成品 `ArtSource/Comics/original/ep02_Jiangshi_zh.png`／`_en.png`，工作檔 `ArtSource/Comics/work/ep02_Jiangshi/`。
  ② **地面太多就跳不起來**（作者挑出）：第一版地面佔近四成、影子貼腳。GPT 重出仍不聽地平線高度 ⇒ 改用 `relayout.py` 把人物去背、重擺到低地平線。**通則：人物畫對、只有構圖比例不對時，本機重擺比叫 GPT 重畫穩，臉也不會變**。
  ③ **對話框殘線**（作者挑出）：舊程式先畫尾巴再畫框、最後用白色蓋接縫，會漏線 ⇒ `compose_comic.py` 改成框＋尾巴同一形狀描邊，第 1 篇一併重合成（舊成品只留在 `TempImage/comic_work/ep01_Nian/old_bubble/`）。另加內心話雲朵框 `think`、局部放大 `crop`。
  ④ 規則都寫進 `ArtSource/Comics/COMIC_GUIDE.md`（新增 5.4 地面、4.3 對話框、配角規則）。
  ⑤ **搬進 git**：合成程式、字型、兩篇工作檔從 `TempImage/comic_work/`（不進版控）搬到 `ArtSource/Comics/tools/`、`work/`；程式改成只讀專案內附字型（3 套 Noto CJK TC 子集，67MB → 47MB），搬完重合成四張成品逐像素比對零差異。AGENTS 路由表與 README 文件地圖都加了入口。
  ⑥ 2026-12-29 第 2 篇第 4 格改成真的咬住手臂（原本咬袖子，作者重看覺得讀者看不懂）；人物用綠幕重出，中英文版都更新。

* [x] **熾龍重製③：二階法夫納寬版立繪六張＋轉換面板 `intro.png` 重畫並安裝（只動 Talk 立繪與 catalog；⏳ 未實機）**（2026-12-28 作者：基礎圖定稿後接著做立繪）
  ① **姿勢**：照螭吻的做法，立繪比基礎圖稍微挺身、頭在兩腳上方，仍然駝背。normal 冷眼、happy 捧著金爪欣賞、angry 張爪怒吼、cry 垂眼流淚摸項圈、fear 瞪眼把金爪護在胸前、hurt 閉眼按腹。
  ② **產圖**：ChatGPT 同一對話一次一張、純綠底、附基礎圖＋螭吻寬版 normal，共 7 次額度（cry 重畫 1 次）、擋圖 0。cry 第一版又畫成猿猴臉、獠牙不見（雲龍重製⑤ 同一個坑）⇒ 重畫時寫死「跟 normal 同一顆頭、獠牙看得見，難過只用眼皮、眉鱗、眼淚表現」；fear／hurt 一開始就寫進去，一次過。
  ③ **排版**：1536×1024，六張共用 normal 的倍率 0.958 與位移（`TempImage/remake_Blazeborn/pfit.py`），最高點 104、兩腳中點 x 735（比規格 700 往內 35，angry 張開的金爪才不會被作者螢幕邊切掉）。`intro.png`＝normal 左移 170。
  ④ **安裝**：GameAssets／StreamingAssets 各七張、`intro.png.meta` 兩份新 GUID（查過不重複）、`catalog.json` 六筆 `pixelSize` 1024 → 1536 並加 `intro` 一筆。`check_bloodline_portraits` FAIL 0、WARN 2（angry／fear 手張開造成右緣差、面板右側露出翅膀爪尖，看過可接受）。舊圖備份 `TempImage/remake_Blazeborn/backup/Talk`、`Talk_SA`、`catalog.json`。
  ⑤ 序列圖已在「熾龍重製⑤」換新。

* [x] **熾龍重製②：二階法夫納整個重製＋1024 基礎圖定稿＋傳說筆記 `LORE.md`（只動 ArtSource 與文件；立繪、序列圖、資料表、程式都沒動）**（2026-12-28 作者通過；名稱不改）
  ① **為什麼**：舊版抬頭挺胸、細腰腹肌，太帥；二階原則是強悍、甚至醜。新方向＝**被貪婪撐壞的龍**，記憶點是包著熔金、嵌金幣的巨爪，龍奴的鐵項圈勒在脖子上。
  ② **過程**：概念圖（大肚、一長一斷的角、捲尾）作者喜歡，但剪影太像螭吻 ⇒ 出兩版：A 補齊斷角、B 縮肚子加壯＋金爪＋前彎角＋短尾 ⇒ 作者選「身體用 B、角用 A」。
  ③ **接角**：請 GPT 換角時它改用 A 的取景，沒照 B 的構圖 ⇒ 改在本機用 SIFT 對位（縮放 0.844、轉 −1.8°），把 A 的雙角與頭頂鱗片接到 B，後頸缺口用 B 自己的背鱗補。腳本 `TempImage/remake_Blazeborn/join.py`。**通則：同一角色的兩張圖要互換部位，先試對位接合，比叫 GPT 重畫準。**
  ④ `fit_sprite.py --top 114`：腳底 863、兩腳中點 512、左右 97～884。ChatGPT 共 4 次送出、擋圖 0。舊圖備份 `TempImage/remake_Blazeborn/backup/Fafnir.png`。
  ⑤ **待做**：序列圖由作者用這張出，換上後重調 `BodyScale`、重跑角色高度對照表；燃燈記憶熾龍頁、宣傳圖與 Q 版的法夫納還是舊造型。

* [x] **熾龍重製①：一階龍奴、三階尼德霍格 1024 基礎圖定稿（只動 ArtSource；立繪、序列圖、資料表、程式都沒動）**（2026-12-28 作者通過）
  ① **規格檢查**：三階舊基礎圖都是 408×612、面向左。立繪：尼德霍格合格；龍奴大致合格（髮尾與角旁少量純黑殘塊、fear 多一副手銬）；法夫納六張不合格（翅膀頂到畫布左緣被裁掉並淡出、angry／fear／hurt 腋下與腰布被去背挖破、翅膀破洞殘留黑塊）。
  ② **重畫**：ChatGPT 共 3 次送出，純綠底，附「舊基礎圖（鏡像成朝右）／立繪 normal／idle 第一幀」並排＋已核准的同階角色當畫風參考。外型不重新設計，配色以舊基礎圖為準：龍奴灰白膚色、腳踝皮帶、單手手銬。`fit_sprite.py`：龍奴 `--top 110`、尼德霍格 `--top 106`，腳底 863、兩腳中點 512。
  ③ **頭身比**：龍奴一次就對（約 4.7）。尼德霍格第一版 6.6（舊圖 5.7，頭小約 14%），請 GPT 改又變成 4.3 ⇒ 改用第一版，在本機把頭和角以領口為錨點放大 1.18 倍、領子前片蓋回最上層，身體一個像素都不動。**通則：只有頭的大小不對時，本機放大頭比叫 GPT 重畫穩**；腳本 `TempImage/remake_Blazeborn/headscale.py`。
  ④ **還沒做**：龍奴立繪（粉紅膚色、小腿纏繃帶）跟新基礎圖對不上（已在「熾龍重製④」重畫）；尼德霍格走路序列圖的肩甲尖刺會消失又出現、龍奴走路時龍爪變成鞋子；二階法夫納要不要重製待作者決定。
  ⑤ 舊圖備份 `TempImage/remake_Blazeborn/backup/`。序列圖沒換，角色高度對照表不用重跑。

* [x] **三個血統角色改名：遊屍、守夜人、戰天使（只動表、一行註解、英文名表、圖與文件；⏳ 未實機）**（2026-12-28 作者定名）
  ① **原因**：漫畫姓名牌寫「血統＋階數＋名稱」，血統名跟角色名一樣會變成「殭屍一階 殭屍」。
  ② **改名**：殭屍一階「殭屍」→ **遊屍**（出自袁枚《續子不語》，英文 Wandering Corpse）、獵魔人一階「獵魔人」→ **守夜人**（Nightwatcher）、天使二階「天使」→ **戰天使**（War Angel）。英文由 AI 取。
  ③ **改到的地方**：`BloodlineTable` 10／150／111 的 `DisplayName`、`BloodlineSeriesTable`／`BaseBloodRoll`／`MemoryBloodlineTable`／`MemoryLayoutTable` 說明、`LanguageTable` 14114／14215／14254 占位、`promo_en.csv`、`PERSONALITY.md`、`COMIC_GUIDE.md` 與現況文件；PROGRESS、封存檔、PROBLEMS 等歷史紀錄保留舊名。
  ④ **沒改**：血統名、藥劑名、`Key`、資料夾與檔名、紅嫁衣女殭屍、血狂之爭台詞的「獵魔人」（指血統，仍正確）。
  ⑤ **圖**：三頁的中英文宣傳圖、`ArtSource/BurningLampMemory/` 整頁預覽、角色高度對照表都重出；宣傳圖跟改前比對，只有名牌那一塊不同。英文「Wandering Corpse」變寬會碰到腰帶 ⇒ 名牌 X 645 → 675。
  ⑥ 改前備份與改名腳本在 `TempImage/rename_yaoshi_1228/`。

* [x] **燃燈記憶：雲龍頁完成＋中英文宣傳圖（只動表、Resources、英文名表與文件；⏳ 未實機）**（2026-12-28）
  ① **水照真身**：應龍站在湖面、抬頭望神光，水下一顆巨大龍頭是他的真身、望同一個方向；蛟人趴在湖邊草地看呆；螭吻泡在水裡仰頭接魚。
  ② **作者改過**：水下整條龍 → 只留一顆龍頭；神光不必看到裂開的雲、直接從上方罩住應龍；蛟人改在湖邊草原趴著；螭吻改朝右；**應龍第一版畫成成人（AI 提示寫錯）→ 重畫成少年**，頭身比 9 以上 → 4.9（基本圖 4.8），檢查方法寫進 BURNING_LAMP_MEMORY〈7.3〉。
  ③ 新版型 `Cloudborn`（`MemoryLayoutTable.csv` 11 列）、`MemoryBloodlineTable.csv` 第 6 列從 Default 改接背景與三階專用圖／剪影、外圈 `Cloudborn_Fill`；三張角色圖 FullRect 匯入，guid 檢查不重複。`Sub` 直接用 546（靈根頁實機踩過會貼到標題字）。
  ④ 驗證：用遊戲的表重畫，跟作者核准的圖比對，選中三階最大差 3、宣傳圖最大差 1（滿分 255）。
  ⑤ `promo_en.csv` 加第 6 列（Cloudborn／Jiao／Chiwen／Yinglong）；`Promo/06_Cloudborn.png`、`Promo_EN/06_Cloudborn.png`、`ArtSource/BurningLampMemory/06_Cloudborn/` 已出；傳說筆記 `ArtSource/Bloodlines/Cloudborn/LORE.md`。說明文字（語言表 14161～14166）待作者撰寫。改前的表備份在 `TempImage/burning_lamp_memory/ui_art/cloudborn/backup/`。

* [x] **夢境開場應龍台詞換行**（2026-12-28 作者要求）：DramaTalkTable 58 在「執掌雲雨的應龍，」後加 `\n`，後兩句移到第二行，文字不變。

* [x] **競技場1 改出夢境教學小兵**（2026-12-28 作者要求，測應龍淚用；只改地圖資料，⏳ 未實機）：`Future_Arena` 怪物出生點 艾爾文 45 → **`30|31|32|33`**（ZhaYu 一般／巨劍／槍／炸彈，每隻隨機），多塗一格（下方正中 8,7）＝一波 3 隻，間隔 8 → **5** 秒，同時上限 1 → **9**（＝最多疊三輪）。三份地圖檔（MapEditor／GameAssets／StreamingAssets）同步；改前備份在 `TempImage/remake_Cloudborn_fx/backup_arena1/`。要測艾爾文：`monsterId` 填 45、上限填 1。

* [x] **新手夢境暫鎖應龍**（2026-12-28 作者要求）：`DreamTutorialFlow.DebugForceBloodlineId` 0 → **62**（夢境武器＝應龍淚(夢境) 112）。同日作者要求解鎖，已改回 **0**（隨機）。

* [x] **雲龍重製⑪：應龍專武定名「應龍淚」＋武器圖示＋玩家版雨雲縮小（C# Roslyn 0 錯誤、大小在 Unity 外畫過；⏳ 未實機）**（2026-12-28 作者定名與方向）
  ① **定名**：「豪大雨」→ **應龍淚**（武器 111／112／918、道具、配方 117、樣式表、程式註解與文件全改；下面⑨是歷史紀錄沒改）。道具文案改寫成應龍助黃帝斬蚩尤後回不了天上的典故。
  ② **大小**：`RainCloudTable` 橫半徑 3.9 → **1.95**（直徑約兩隻怪寬），夢境版 `BulletScale` 1.4 → **2.8** ⇒ 夢境版實際大小不變（半徑 5.46），還是「玩家版＋須彌」（lv45）。小雲的厚度、高度要一起縮，不然會變成一根柱子。傷害、耗魔、冷卻沒動。
  ③ **圖示** `icon_yinglongtear`：淚滴形深藍寶珠封著烏雲與斜雨，暗銅雕的龍盤繞咬住尖端，吊環＋深藍流蘇。前面三張「龍的正面半臉」作廢：人臉鬼面具 → 太瘦長 → 圓滾滾的 Q 版臉，作者：「跟其他武器差太多、像被 Q 版風格影響」，改由 AI 自己設計。作廢的圖與暫用的烏雲圖示 `icon_stormrain` 在 `TempImage/remake_Cloudborn_fx/icon/`。
  ④ **通則**：武器圖示是「暗銅雕刻的法器、寫實手繪、細節紮實、深輪廓、一個彩色重點」，主角是**物件**不是角色的臉。出圖前先把整批武器圖示排成一張看（`all_weapon_icons.jpg`），參考圖挑同類的六張；**不要寫 simple／few details／bigger eye**，那會把 GPT 推向卡通；交件前把新圖放回整批裡比一次。

* [x] **雲龍重製⑩：二階螭吻 idle 換成作者重做的版本（22 → 20 張；只動圖、catalog、影子表的張數；⏳ 未實機）**（2026-12-28 作者發現舊版首尾沒接上、龍鬚會閃）
  ① **新版**：最後一張跳回第 1 張的差異 3.96 → 2.24（相鄰平均 2.09），循環點不再頓；龍鬚粗細穩定。後製只有兩件：鬚尖黑點換成鬍鬚本色、整組上移 1px 讓腳底跟舊版同高。
  ② **大小**：新 idle 的身體大約 2%，用特徵點比對走路、攻擊、死亡，換上後走路誤差 0.2%、攻擊 1.5%（跟換之前一樣）⇒ `WalkScale`／`AttackScale` 不用填；影子位置不變。
  ③ 舊圖（GA／SA 含 .meta）、catalog、影子表備份在 `TempImage/remake_Cloudborn_seq/backup_idle1/`，安裝腳本 `tools/install_idle2.py`；比例表已重跑。
  ④ **通則**：判斷 idle 接不接得上，要比「末張→首張」跟「相鄰兩張平均」，還要看循環點前後的速度有沒有突然停住；只看首尾兩張像不像會漏。

* [x] **雲龍重製⑨：應龍專武「豪大雨」——新模式「雨雲」，玩家版＋夢境版（取代雷雨天罰 66；C# Roslyn 主遊戲與地圖編輯器 0 錯誤、五支 shader 在 Unity 外實際畫過；⏳ 未實機）**（2026-12-28 作者看過預覽選「小雨版」）
  ① **內容**：滑鼠處上方聚烏雲、斜斜下 3 秒雨，雨區內每 0.3 秒受傷＋減速；平常停在原地，有追蹤才追怪。夢境版＝玩家版＋須彌 lv10，共用配方 117。
  ② **作者改過**：第一版雲裡有龍游過、最後龍臉睜眼＋一波重砸 ⇒「規格太高，會讓其他三階武器失色」，全部拿掉只留雲和雨；雨量也嫌大 ⇒ 密度剩一半、水幕剩三成（左右並排比過）。
  ③ **為什麼是新模式**、不塞進定點法陣：要吃追蹤珠、雨下幾秒、傷害節拍；加進 GroundCast 會讓黑洞、血花落、驚蟄也顯示「追蹤珠有效」。
  ④ **資料**：RecipeTable 新欄 `RainStyleID`（表頭最後，其他列沒動）、配方 117；武器 111／112／918、道具 111／918；新表 `RainCloudTable`；表B 62 `DreamWeaponId` 66 → **112**；icon `icon_stormrain`。改前的檔案在 `TempImage/remake_Cloudborn_fx/backup_rain/`。
  ⑤ 程式：`GroundEllipseHit` 多一個「打中位置」回呼（濺水花用）；`SpiritStrike.FindTarget` 改成公開的 `FindNearestInView` 給雨雲共用（靈獸行為不變）。
  ⑥ 傷害、耗魔、冷卻、減速等級都是 AI 起手值。

* [x] **雲龍重製⑧：應龍三階特效「潭底龍影」（新元件＋shader＋表B 第 49 欄；C# Roslyn 全專案 0 錯誤、shader 在 Unity 外實際畫過；⏳ 未實機）**（2026-12-28 作者選定並看過兩版模擬）
  ① **內容**：站定 3 秒後腳下擴開深潭，龍在水底繞圈游；約 5.6 秒後巨大龍頭正面浮上來睜金眼（他剛好站在額頭上），之後每 20～30 秒一次。**走路、攻擊時沒有水塘**（作者定，同該隱化血的規則）。
  ② **作者改過**：第一版繞圈的龍身體太短、跟頭不成比例 ⇒ 身長約 1.7 倍、頭縮兩成。盤成一圈半的螺旋試過，像蚊香，沒用。
  ③ **做法**見 BLOODLINE §5b〈`DragonPoolStyle`〉。GPT 2 次額度（俯視龍頭、龍身各一）、零重產。
  ③-2 **移除血統自帶的「應龍水珠」**（同日作者：身邊兩顆水球可以拿掉了）：表B 62 `Effects` 清空，應龍不再自動射水珠；應龍護身符 503 不變。
  ④ **資料**：`BloodlineTable.csv` 表頭加 `DragonPoolStyle`，只有 62 填 `DragonPool`，其他列沒動。改前的表與兩支 .cs 在 `TempImage/remake_Cloudborn_fx/backup_code/`。
  ⑤ **通則**：雲端容器裝 `glslang-tools`、`spirv-cross`、`moderngl` 就能用 EGL 直接跑真正的 shader，不必用 numpy 逐行抄 frag；腳本 `tools/art/bloodline_Cloudborn/fx/pool_shader_check.py`。

* [x] **雲龍重製⑦：三階應龍序列圖維持、只清雜點（檔名與張數不變，catalog／表格沒動；⏳ 未實機）**（2026-12-28 作者同意）
  ① **不重出的理由**：造型與立繪一致、沒有翅膀、四動作大小一致、攻擊沒有畫進特效。（先前紀錄寫「等作者重出」是 AI 自己推的，作者沒有要求，③ 已改正。）
  ② **清掉**：肩後與前角根部跟頭髮斷開的碎線（站姿的幀一律拿掉，免得時有時無會閃）、後角尖端死黑、角與尾巴尖端的白／洋紅／藍色雜點。只動細線與邊緣，不碰整片頭髮。
  ③ 78 張可見上下緣都沒變，體型與影子不用重算；GA／SA 一致。
  ④ 原圖備份 `TempImage/remake_Cloudborn_seq/backup_old_yinglong/`，腳本 `tools/clean_yinglong.py`。

* [x] **雲龍重製⑥：二階螭吻正式序列圖替換：切割、去特效、出手幀、體型、影子、比例表（⏳ 未實機；程式沒改）**（2026-12-28，作者 AutoSprite 合圖 4 張在「下載」資料夾，複本 `TempImage/remake_Cloudborn_seq/src/`）
  ① **切割**：256 格，idle 22、walk 25、attack 25、dead 25；檔名 `Chiwen2-iso_*`。22／25 張全留。⚠ **更正（同日作者實看發現）**：這裡原本寫「idle 首尾接得上」是錯的——第 22 張跳回第 1 張的差異是 3.96，相鄰兩張平均只有 2.3、第 1→2 張 1.03，循環點會頓一下；鼻前龍鬚也忽明忽暗、忽粗忽細（原圖就有）。idle 由作者重做，見雲龍重製⑩。
  ② **attack 去特效**：原圖第 10 張整片藍白爆光蓋住手和臉、第 9 張臉手糊成一團帶藍光 ⇒ 砍；第 11、12 張腋下的藍光殘留壓掉藍色保留；第 15 張拳頭與嘴糊在一起 ⇒ 砍；第 24、25 張跟待機重複 ⇒ 砍。剩 **20 張**，出手幀 **9**（原第 11 張，手第一次伸到最遠）。原第 11 張腳底低 1px 已對齊。
  ③ **鬍鬚尖端黑點**：四個動作多數幀的龍鬚尖有 1～18 個近黑像素，播放時會閃 ⇒ 換成同一條鬍鬚的中位色（只動細長結構）。
  ④ **大小**：這次四個動作畫得一樣大。自動正規化 walk 1.018、attack 1.004 ⇒ `WalkScale`／`AttackScale` 留空；dead 第一幀跟 idle 同高，不用補。
  ⑤ **資料**：表B 61 `BodyScale` 1.1 → **1.5**、`AttackReleaseFrame` 8 → **9**；`ShadowAnchorTable` idle／walk／attack 手填（自動值把垂到腳邊的手爪和尾巴算成腳）、dead 自動；`catalog.json` 四筆更新，檔案存在與 GA／SA 一致都驗過。比例表已重跑（`lineup_02.jpg`）。
  ⑥ 舊幀（含 .meta，GA／SA 各一份）在 `TempImage/remake_Cloudborn_seq/backup_old_seq/`，改前的表在 `backup_tables/`；處理腳本 `tools/proc_chiwen.py`。

* [x] **雲龍重製⑤：二階螭吻寬版立繪六張重畫並安裝（只動 Talk 立繪與 catalog；⏳ 未實機）**（2026-12-28 作者：「你畫立繪」）
  ① **姿勢**：基礎圖頭往前伸，照抄的話轉換面板只看得到脖子 ⇒ 立繪改成稍微挺身、頭在兩腳正上方，仍然駝背。normal 低吼、happy 閉眼咧嘴拍肚子、angry 血盆大口、cry 流淚握拳、fear 瞪眼咬牙縮爪、hurt 閉眼按腹。
  ② **產圖**：ChatGPT 同一對話一次一張、洋紅底、附基礎圖＋萊卡翁寬版 normal，共 7 次額度（cry 重畫 1 次）、擋圖 0。
  ③ **排版**：1536×1024、角尖 y 98、中心線 `--cx 600`（眼睛落在轉換面板窗內）。六張原圖腳底位置相同，`fit_talk_portrait.py` 卻各自用身體重心對中線，手一動就左右差約 50px ⇒ 改成六張共用 normal 的倍率與位移，切表情不跳。
  ④ **安裝**：GameAssets／StreamingAssets 六張、`catalog.json` 六筆 `pixelSize` 1024 → 1536。`check_bloodline_portraits` FAIL 0、WARN 1（龍鬚與鼻尖超出面板窗，眼睛與大嘴都在，可接受）。舊圖備份 `TempImage/remake_Cloudborn/backup/Talk/Chiwen`、`Talk_SA/Chiwen`、`catalog_before_chiwen.json`。
  ⑤ **通則**：獸頭角色畫 cry 這類「人類情緒」時，GPT 會把臉畫成猿猴（嘴變小、露皮膚）⇒ prompt 要先鎖頭型（長吻、鱗片蓋到嘴唇、嘴裂到耳後、NOT an ape face），再寫情緒。

* [x] **雲龍重製④：二階螭吻 1024 基礎圖定稿（只動 ArtSource；序列圖由作者用這張重出）**（2026-12-28 作者通過）
  ① **方向**：從人形龍女改成吞脊巨獸：青黑鱗、一長一斷的角、捲眉龍鬚、裂到耳後的大嘴、整排背鰭、上捲魚尾。
  ② **試過不要的**（作者）：背上馱屋脊、背劍、嘴裡藍光。
  ③ `fit_sprite.py --top 242`：頭頂 241、腳底 862、兩腳中點 512、左右 98～862。橫向寬、比其他二階矮，換序列圖時 `BodyScale` 要補大（約 1.5，待實測）。
  ④ 舊圖備份 `TempImage/remake_Cloudborn/backup/Chiwen.png`。

* [x] **雲龍重製③：三階應龍 1024 基礎圖定稿（只動 ArtSource；序列圖維持、不重出，雜點另清，見⑦）**（2026-12-25 作者通過）
  ① 舊圖 408×612、面向左、頭身比立繪高 ⇒ 照現有立繪重繪：約 4.8 頭身（應龍是小孩）、**沒有翅膀**、面向右。
  ② 為了縮成 256 還看得清楚：角加粗、分枝減少，頭髮與尾毛收成大塊。舊序列圖的角斷裂、旁邊有碎點，就是線條太細。
  ③ ChatGPT 1 次額度。`fit_sprite.py --top 110`（角尖 110、頭骨頂約 176、腳底 863、兩腳中點 511）。髮色比立繪略藍、略鮮豔，作者看過沒有要改。
  ④ 舊圖備份 `TempImage/remake_Cloudborn/backup/Yinglong.png`。

* [x] **雲龍重製②：一階蛟人 1024 基礎圖定稿（只動 ArtSource；立繪、序列圖維持）**（2026-12-24 作者通過）
  ① 舊圖 408×612、面向左、頭上有角，跟立繪／序列圖（都沒有角）對不上 ⇒ 照現有立繪重繪，**無角、赤足龍爪**（腳照序列圖；立繪的靴子在對話框與轉換面板都看不到，不改）、面向右。
  ② ChatGPT 1 次額度、純綠底，附「立繪 normal／舊基礎圖的腳／四張已核准一階」。`fit_sprite.py` 對齊：頭頂 176、腳底 864、兩腳中點 512。
  ③ **通則**：藍色角色用綠底，尖端（尾尖、爪尖）會染成青綠，`cutout_green.py` 清不掉（藍通道比綠高，不算溢色）⇒ 去背後再把 G 壓到不超過 (R+B)/2；角色身上有青色配件時只壓邊緣約 20px。
  ④ 舊圖備份 `TempImage/remake_Cloudborn/backup/Jiao.png`。

* [x] **雲龍重製①：應龍立繪改寬版＋清去背殘渣、應龍台詞拿掉翅膀（只動 Talk 立繪、catalog、DramaTalkTable 一句；⏳ 未實機）**（2026-12-24 作者：先把一、三階規格弄完再做二階；應龍不要翅膀、改台詞）
  ① **規格檢查**：蛟人立繪合格、維持。應龍立繪尾尖離畫布左緣只剩 2～8px（規格 64），除 normal 外五張髮尾縫隙有純黑殘塊。
  ② **為什麼改寬版而不是平移**：身體中心比 470 偏左，但右移 64px 後轉換面板會切到額頭；改成 1536×1024、整張 ×2/3、中心線 470 → 700，人物在畫面上的大小與位置完全不變，只多出左右空間，不必重畫。
  ③ **清殘渣**：只在頭髮與尾巴的區域找「寬 3px 以上、近純黑」的塊挖透明，邊緣依亮度過渡；全身都清會在領口、破袖挖出小洞（第一輪踩到，改成限定區域）。清掉的位置逐張標紅看過。
  ④ **安裝**：GameAssets／StreamingAssets 六張、`catalog.json` 六筆 `pixelSize` 1024 → 1536。`check_bloodline_portraits` FAIL 0、WARN 3（角尖高過螢幕頂、表情右緣差、髮尖超窗 3px，都看過可接受）。備份 `TempImage/remake_Cloudborn/backup/`。
  ⑤ **台詞**：DramaTalkTable 58「背生雙翼的應龍，振翅便起…」→「執掌雲雨的應龍，振袖便起四海之雲，所過之處江河改道」。

* [x] **新手夢境暫鎖化神期**（2026-12-24 作者要求）：`DreamTutorialFlow.DebugForceBloodlineId` 0 → **52**（夢境武器＝雷神驚蟄(夢境) 110）。同日作者測完（雷神驚蟄夢境版：沒什麼大問題），已改回 **0**（隨機）。

* [x] **燃燈記憶：靈根頁完成＋中英文宣傳圖（只動表、Resources、英文名表與文件；⏳ 未實機）**（2026-12-24）
  ① **渡雷劫**：元嬰期渡劫快失敗、重傷吐血，化神期單手擋下天雷、踩岩壞笑，築基期縮在遺跡轉角扒著矮牆偷看。作者改過：化神期背影 → 正面、退後露出全身；元嬰期下半身人體重畫；築基期從山洞改到遺跡，牆與符文改成風化殘缺、不發光；化神期名牌往左靠近角色。
  ② 新版型 `SpiritRoot`（`MemoryLayoutTable.csv` 11 列）、`MemoryBloodlineTable.csv` 第 5 列從 Default 改接背景與三階專用圖／剪影、外圈 `SpiritRoot_Fill`；三張角色圖用 FullRect 匯入，新 meta 的 guid 檢查不重複。
  ③ 腳下陰影與手上雷光烘進圖裡（面板不畫）；築基期比定稿再提亮（gain 1.22 → 1.5），因為沒選中時遊戲會再調暗、縮在暗牆邊看不清楚。
  ④ 驗證：用遊戲的表重畫，三個角色跟定稿的位移都不到 1px（築基期 0.2、元嬰期 0.1、化神期 0.6）（圖是重新取樣的，邊緣銳利度略有不同，不是逐像素相同）；全取得選一／二／三階、全未取得都看過。
  ⑤ `promo_en.csv` 加第 5 列（Spirit Root／Foundation／Nascent Soul／Divine Form）；`Promo/05_SpiritRoot.png`、`Promo_EN/05_SpiritRoot.png`、`ArtSource/BurningLampMemory/05_SpiritRoot/` 已出。說明文字（語言表 14151～14156）待作者撰寫。踩過的坑見 BURNING_LAMP_MEMORY〈7.9〉。
  ⑥ **同日修正**：作者發現化神期舉起的手臂畫反（肘尖朝鏡頭、拇指長在外側）⇒ 開新對話重畫手臂（腋窩、二頭肌、肘窩、前臂內側朝鏡頭，拇指靠頭），只取新手臂接回原本的身體（`armmix.py`）；中英文版化神期名牌最後照作者紅框定在髮尾右側（中文 1259,403；英文 1249,413）。
  ⑦ **同日追加**：化神期身上加殘留電絲（作者：身上太乾淨，要有沖散雷電後的殘留感；第一版後再加粗加亮）。程式畫（`arcs.py`），身體上的在角色圖、跳出輪廓的在背景圖，選中的金色描邊才不會沿著電絲亂勾；剪影圖不含電絲。無電絲版備份 `TempImage/burning_lamp_memory/ui_art/spiritroot/game_noarc/`。
  ⑧ 作者實機截圖：「已覺醒 n/3」貼到「根」字底部（Unity 的字比預覽工具低約 15px）⇒ 只有靈根頁的 `Sub` Y 520 → 546，其他頁不動。

* [x] **靈根重製④：化神期專武「雷神驚蟄」——從天上拍下的雷電巨掌，玩家版單掌、夢境版左右手三連拍（取代萬劍歸宗 60；⏳ C# Roslyn 8 組 0 錯誤、shader 在 Unity 外驗過、未實機）**（2026-12-23）
  ① **方向**：作者原想給電龍，因為已有應龍而放棄 → 「由電構築而成的雷電巨掌」。手型三款選「金剛掌的手＋雷神手的掌背雷紋」，網頁預覽一次過，作者定名與「玩家單掌、夢境三連拍、icon 一道閃電掌」。
  ② **做法**：GPT 只畫手（純黑底、不准畫閃電），電全部由程式做；從原圖算一張遮罩（輪廓距離場／沿骨 0→1／雷紋）給 shader 知道電該往哪走。結構、時間軸見 [DIPAN_VFX.md](DIPAN_VFX.md) §4h。
  ③ **三連拍沒有另寫**：就是配方的連擊（`BurstLv` 2）＋每掌自動左右擺開換手 ⇒ 夢境版＝玩家版＋須彌 lv10＋連擊 lv2，玩家裝珠子就能打出一樣的。預覽版左右手擺反（拇指朝外），正式版改成拇指相對。
  ④ **資料**：RecipeTable 新欄 `PalmStyleID`（插在 `LotusStyleID` 後，其他列留空）、配方 115／116；武器 109／110／917、道具 109／917（**100～108 有非武器道具佔用，所以跳到 109**）；新表 `ThunderPalmTable`；表B 52 `DreamWeaponId` 60 → **110**；icon `icon_thunderpalm`（GPT，附四張定稿 icon＋手圖，一次過；護腕皮革跟灰底太接近，去背門檻要從 40 收到 17，不然會挖洞）。
  ⑤ 程式：`BloodLotusAreaHit` 改名 `GroundEllipseHit` 給兩把武器共用（多一個傷害類型參數，血花落行為不變）；預覽器加「雷電巨掌」。
  ⑥ **通則**：把「這一刻長什麼樣」跟「貼到 Renderer」拆開（`ThunderPalmSim`／`ThunderPalmFx`），前者就能在容器裡真的執行；HLSL 用 glslang＋spirv-cross 翻成 WebGL 直接畫圖驗，比用 numpy 照抄一遍可靠，也抓得到貼圖上下顛倒、sRGB 多轉一次這類搬移錯誤。

* [x] **靈根重製③：元嬰期正式序列圖替換：切割、裁攻擊幀、出手幀、走路與死亡大小、體型、影子、比例表（⏳ 未實機；程式沒改）**（2026-12-23，作者 AutoSprite 合圖 4 張在「下載」資料夾，複本 `TempImage/remake_SpiritRoot_seq/src/`）
  ① **切割**：`split_sheet.py` 跨線率全 0%，格子已是 256。idle 22、walk 25、attack 25、dead 25；檔名 `Nascent Soul2-iso_*`。沒有畫進去的特效，葫蘆、令牌、角質手臂每張都在。idle／walk 首尾接得上（walk 是兩個步伐循環，第 13 張≈第 25 張），全留。
  ② **攻擊**：抬手 → 劍指 → 結手訣（9～12）→ 又比劃一輪（13～19）→ 定格（20～25）。留 1～12＋20～23 共 **16 張**（12→20 差 2.88，小於一般相鄰幀的 3～4，看不出接縫），出手幀 **11**（手訣成形、輪廓最清楚；舊版也是合印那張）。
  ③ **大小**：四個動作 AutoSprite 畫得不一樣大。attack 自動正規化後 0.995，不用補；walk 剪影窄（側身、手臂收在身前）⇒ 被放大過頭，頭部比對約大 5% ⇒ 表B `WalkScale` **0.96**；dead 第一幀只有站姿的 0.82（程式不正規化 dead）⇒ `fix_dead_scale.py --scale 1.22`、腳底對齊 idle。
  ④ **資料**：表B 51 `BodyScale` 1.21 → **1.5**（跟萊卡翁、血獸同級；1.21 是舊劍修的值）、`AttackReleaseFrame` 9 → 11、`WalkScale` 0.96；`ShadowAnchorTable` 四列 auto 重算；`catalog.json` 四筆的 path／frameCount／frames 已改成新檔名（JSON 與檔案存在都驗過）。
  ⑤ 舊幀（含 .meta，GameAssets 與 StreamingAssets 各一份）在 `TempImage/remake_SpiritRoot_seq/backup_old_seq/`，改前的表在 `backup_tables/`。比例表已重跑（`lineup_02.jpg`）。
  ⑥ **通則**：`head_scale.py` 對「同姿勢」才準；dead 第一幀與 attack 第一幀常是同一個站姿，直接比身高最可靠。

* [x] **靈根重製②：元嬰期寬版立繪六張重畫並安裝（只動 Talk 立繪與 catalog；⏳ 未實機）**（2026-12-23 作者：立繪開始做、用寬版；**名稱中英文維持「元嬰期／Nascent Soul」不改**）
  ① **產圖**：ChatGPT 新對話、純綠底，附新基礎圖＋萊卡翁／深淵狂徒寬版 normal（構圖錨點）畫 normal，同對話一次一張、每張都寫「based on the FIRST NORMAL portrait as the MASTER」：normal 叉腰獰笑、happy 仰頭狂笑攤手、angry 怒吼舉拳、cry 嚎哭抹淚、fear 後仰推掌（瞪大眼，眼火幾乎熄掉）、hurt 咬牙按住胸口。6 次額度、零重產、擋圖 0。
  ② **後製**（`TempImage/remake_SpiritRoot/tools/port_fix.py`）：GPT 每張膚色略有飄移 ⇒ 六張皮膚的平均亮度、彩度、色相都對到基礎圖；清破布／髮邊綠幕殘色、fear 肘後的綠幕陰影、happy 眼角飄出頭外的火苗；紅腰帶尾端被綠幕染橘的拉回紅。
  ③ **排版**：`fit_talk_portrait.py --wide --top 108 --cx 670`（炸開的髮尖不算頭頂，頭骨約在 y 153；臉在身體中心右邊約 80px，整組左移讓臉落進轉換面板窄窗）；happy 再單獨右移 35px（仰頭後臉偏左，移了臉的位置才跟 normal 一致，攤開的手也不會被作者螢幕切掉）。`check_bloodline_portraits` FAIL 0、WARN 2（伸手的表情右緣不一致；轉換面板髮尖超窗 3px、臉完整），總表看過。
  ④ **安裝**：GameAssets 與 StreamingAssets 六張覆蓋、`catalog.json` 六筆 `pixelSize` 1024 → 1536（JSON 驗過）。舊圖備份 `TempImage/remake_SpiritRoot/backup/Talk/`、`Talk_SA/`，catalog 備份同資料夾。
  ⑤ **通則**：綠幕上的半透明火焰、眼淚會被染色，prompt 要寫「flames stay inside the eyes」；紅布細尖端去背後會偏橘，要另外拉回。

* [x] **靈根重製①：二階元嬰期改成「元嬰老怪」＋1024 基礎圖定稿（只動 ArtSource 與文件；立繪、序列圖、資料表、程式都還沒動）**（2026-12-23 作者：二階必須巨大、怪物、強壯、甚至可怕）
  ① **方向**：舊版是白袍背劍的俊美劍修。AI 先提「腹中元嬰」（會撞年獸腹部的巨口）→ 作者提出「元嬰老怪」、走《凡人修仙傳》蠻鬍子路線，並改定外型描述（眼睛改紅色火焰）。設計重點與避開的撞型見 `ArtSource/Bloodlines/SpiritRoot/LORE.md`。
  ② **基礎圖**：ChatGPT「燃燈劫」專案新對話、純綠底，附三張核准二階（萊卡翁／年／深淵狂徒）當畫風錨點＋靈根一、三階當系列參考。v1 造型一次到位；v2 同對話只改膚色鐵青、黑經脈、焦黑雷疤、眼火；作者：鐵青「像是怪物，元嬰期也還是人類」→ v3 只改成正常古銅膚色，作者定案。共 3 次額度、擋圖 0。
  ③ **程式修色**（`TempImage/remake_SpiritRoot/tools/ns_fix.py`，不進 git）：膚色彩度 ×0.74、亮度 ×0.92（GPT 的古銅偏橘，跟一、三階擺一起太鮮豔）；左膝破洞補回皮膚；破布邊緣去綠幕殘色。`fit_sprite.py --top 145`：腳底 864、兩腳中點 512、左右 202～837。寫入 `ArtSource/Bloodlines/SpiritRoot/Nascent Soul.png`；舊圖（500×500）備份 `TempImage/remake_SpiritRoot/backup/Nascent Soul_old_500.png`。
  ④ **通則**：還是人類的角色，可怕感要靠體型、表情、傷痕，不要靠異色皮膚。叫 GPT「只換膚色」時，衣服破洞裡露出的皮膚常被漏掉或當成布，出圖後每個破洞都要看。

* [x] **新手夢境解除芬里爾鎖定**（2026-12-23 作者要求）：`DreamTutorialFlow.DebugForceBloodlineId` 32 → **0**，恢復隨機抽三階血統。

* [x] **燃燈記憶：狂族頁完成＋中英文宣傳圖（只動表、Resources、英文名表與文件，未實機）**（2026-12-23）：
  ① **弒神之日**：崩塌的英靈殿、倒下的奧丁神像頭橫在正中；芬里爾踩著神像俯視、大氅化成半虛影巨狼，狼人被守衛劈砍舉盾抵擋，萊卡翁在斷柱上一爪掃飛另一個守衛。作者看到第六版定案，再把芬里爾名牌右移（798→838）。
  ② 新版型 `Feralborn`（`MemoryLayoutTable.csv` 11 列）、`MemoryBloodlineTable.csv` 第 3 列從 Default 改接背景與三階專用圖／剪影、外圈 `Feralborn_Fill`；新 meta 的 guid 檢查不重複。三張角色圖用 FullRect 匯入（狼身要跟背景天空逐像素對齊，原因見 BURNING_LAMP_MEMORY〈7.8〉）。
  ③ 驗證：表驅動渲染的「全未取得」與宣傳圖跟核可預覽逐像素相同；選中狀態只有光暈範圍略大（每像素最多差 7/255）。模擬 21:9 外圈沒有重複物件。
  ④ `promo_en.csv` 加第 3 列；`Promo/03_Feralborn.png`、`Promo_EN/03_Feralborn.png` 已出，`export_artsource.py 3` 已匯出 `ArtSource/BurningLampMemory/03_Feralborn/`。三階的剪影短述與詳細說明（語言表 14131～14136）待作者撰寫。

* [x] **子彈在狹窄空間不再一碰牆就沒（第 1 步：全遊戲共用彈道）**（2026-12-23，見 [BALLISTICS.md](BALLISTICS.md)〈撞牆與打怪分開判定〉、[PROBLEMS.md](PROBLEMS.md) **F49**；⏳ Roslyn 5 組 0 錯誤、替身物理模擬過、未實機）：
  ① **撞牆改用子彈中心的細線**（停在牆前 0.15），打怪照舊用 `Radius` 的圓；隔著牆的怪不算打到。會對牆反彈的（血火咒、太歲彈夢境版…）與穿牆的（血滴子…）完全維持舊判定。
  ② **斜撞沿牆滑**（跟牆面夾角 30° 內）：只有玩家的子彈；會反彈的、撞牆會觸發效果的（掌心雷、蜂巢、萬蟲巢、落星羅盤、打中才分裂）不滑。斜牆是 0.25 一階的階梯，另外估一條平滑牆面，不然會被當成正面撞。平行彈往旁邊散開時碰牆 ⇒ 那一道改成靠牆飛，不消失。
  ③ **出手點在牆裡（或隔著牆）退回牆前**：往「碰撞圓中心」退，不是往身體中心——體型大的血統貼著上方牆站時身體中心自己就在牆裡。
  ④ **可破壞的地上物**（作者：能打壞就打壞、打不壞就停）：從旁邊掃到照樣打、不擋子彈；正面撞上打破了而且有穿透力就繼續飛，沒打破就停。沒有穿透力的（飛劍）正面打到照舊停。
  ⑤ 怪物的子彈只吃 ①③（作者：不滑）；弓箭手類的「射不射得到」同步改讀撞牆寬度（`MonsterWeaponUser.ProjectileWallRadius`）。
  ⑥ **為什麼不照交接單用「小一點的圓」**：`queriesStartInColliders=false`＋整張圖的牆是同一顆 Composite ⇒ 圓一貼到牆，整張地圖的牆都被忽略，子彈會直接穿出去（模擬舊程式 4000 發隨機地圖有 119 發陷進或穿過牆；新版只剩 1 發微陷 0.04）。
  ⑦ **驗證**：改前改後跑同一批情境——空曠處 1500 發的命中紀錄完全相同；反彈、穿牆軌跡完全相同；寬 3 的走廊 R1.2 斜射 5°／15°／29° 從飛 3.0／0.7／0.2 變成 21.0／20.4／18.7（飛滿壽命）。替身環境與測試在 `TempImage/wall_collision/wall_sim.tgz`，改前備份 `TempImage/wall_collision/backup/`。
* [x] **新手夢境暫鎖芬里爾**（2026-12-23 作者要求）：`DreamTutorialFlow.DebugForceBloodlineId` 0 → **32**（夢境武器＝墜神爪(夢境) 100）。同日已解除、改回 0。
* [x] **狂族重製⑪：萊卡翁攻擊大小與收手、芬里爾大氅化狼吼叫延長**（2026-12-23 作者實機回報）
  ① **萊卡翁 attack 比其他動作大一點**：攻擊第一張（跟 idle 同姿勢）顯示後比 idle 大 3.2%（高 1.034、面積開根號 1.03）⇒ 表B 31 `AttackScale` **0.97**。
  ② **萊卡翁收手少一幀、不連貫**：12-22 裁幀時留的是原圖 1～9（第一拳）＋17～20（第二拳的收手）；接點 9→17 拳頭又抬回臉前、18 才放下＝作者看到的卡頓。拿掉原圖 17 ⇒ 1～9＋18～20 共 **12 張**（逐格差異找過最順的路徑：9→18→19→20），出手幀 6 不變。GameAssets／StreamingAssets 第 10～12 張換掉、第 13 張連 .meta 搬走；改前備份 `TempImage/remake_Feralborn_seq/backup_attack_cut/Lycaon_before_20261223/`。影子錨點重算值不變（幀數 13→12）。⚠ 張數變了 ⇒ 要 Sync Map Assets。
  ③ **芬里爾大氅化狼吼叫多 1 秒**：`BloodlineWolf` `RoarEnd` 2.85 → 3.85、散去 3.95～4.95；熱浪原本 0.55 秒就衰減光（後面那一秒只剩張嘴不動）⇒ 加 `HazeSustain` 0.35：衰減到 35% 後維持到吼完再收。
* [x] **狂族重製⑩：狼人 dead 序列圖換新**（2026-12-23 作者 AutoSprite 新圖 `Werewolf-iso_custom_dead_right.png`）
  ① 2560×2560 合圖照 Split Sprite Sheets（`split_sheet.py`）切成 5×5、25 張 512 → 縮 256（`seq_down_sheet.py`）；新動作是跪倒、四肢撐地（舊版是整個趴下），角色特徵逐張看過沒問題，沒有畫進去的特效。
  ② 第一幀腳底比 idle 高 12px ⇒ `fix_dead_scale.py` 以腳底為中心 ×1.012、下移 12px，對齊 idle 第一幀（PROBLEMS G23）。
  ③ 檔名、張數跟舊版完全一樣（`Werewolf-iso_custom_dead_right_01～25.png`）⇒ 直接覆蓋 GameAssets 與 StreamingAssets 副本，catalog 不用改；舊圖備份 `TempImage/remake_Feralborn_seq/backup_old_seq/{GA,SA}/Werewolf_dead_20261223/`。
  ④ `ShadowAnchorTable` werewolf/dead 重算：(17.5, 34.2, 155) → (0.0, 45.3, 142)，auto（原本幀數欄誤記 9，改 25）。比例表重跑（只看 idle，沒變）。
* [x] **狂族重製⑨：芬里爾專武「墜神爪」（取代魔狼爪 71；新子彈樣式 `BulletStyle=ClawWave`＋五支 shader；⏳ C# 已編譯、shader 未實機）**（2026-12-22 作者：搭配 attack 由下往上揮爪，三道爪子氣浪往前衝、地上留三道爪痕；參考暗黑 4 術士「恐懼之爪」）
  ① **外型（模擬 19 版定稿）**：`tools/art/bloodline_Feralborn/fx/claw_*.py`（地板＝該隱實機截圖、遊戲大小）。v1～v3 實體刀光被退（「不好看、角度怪」，要能全角度、用 shader 做）→ 作者給「鯊魚鰭從土裡伸出來、不斷波動」→ 表面波動不整片起伏、正面變豎直刀鋒 → 不是扁平刀身而是**數片鯊魚鰭疊成有厚度的半透明衝擊波**（21 片、前緣鯊魚鰭大弧、尾緣波浪）→ 拿掉前緣線與尾緣線 → 爪痕改黑、衝擊波黑色半透明、上濃下淡 → 結束原地淡掉不縮回地下、破土加量、爪痕三道一次全部消失、爪痕忽寬忽窄偶爾斷 → 追蹤時三道一起追（爪陣）→ 箭形：中間最大在前、兩側小一點落後 → 爽快感：出手爆衝＋拉長壓矮、腳前衝擊環、起點地裂、沿爪痕餘震（作者：鏡頭不要震、結束不要炸散直接消失、餘震要緊跟在衝擊波身後）→ **i4 定稿**：衝擊波放大一倍、出手照正常 attack 規則不定格。
  ② **作者定的規格**：武器名「墜神爪」；**玩家版單道、普通大小；夢境版三道、大小同 i4、一次分裂出三道**。照專武原則做成**夢境版＝玩家版＋須彌（`BulletScale` 2）＋平行 lv2**——玩家版裝平行珠＋須彌珠就一模一樣。
  ③ **程式**：`ClawWaveMotion.cs`（出手爆衝：速度＝巡航×(1＋2.74·e^(−t/0.06))；**箭形爪陣**：多道而且沒有發射時分裂 ⇒ 最中間那道領頭，其他道每幀擺到「領頭走過的路往回退 0.88×第幾道、再往側邊偏道距」，追蹤、反彈整組一起轉；領頭先結束時其他道沿原路走完再直飛；有分裂時退回一般平行彈）、`ClawWaveShot.cs`（一發一個：每道衝擊波網格、擾動方片、爪痕帶子、地裂、衝擊環、粒子）。`WeaponCastService.FireNormal` 接上（判定半徑吃 BulletScale、領頭先生、這次 Spawn 生出的子彈含分裂的每顆一道外觀）、`PlayerController.ShootNormal` 從腳前 0.3 個身高出發、方向從腳下看滑鼠。
  ④ **shader**（`Resources/Shaders/`）：`ClawWaveFin`（21 片鰭，切片法換成「1−exp(−NS·∫a ds)」的解析式，任何角度都對）、`ClawWaveHaze`（不具名 GrabPass，每道各抓一次：具名的一幀只抓一次、衝擊波在角色前面會把角色擦掉）、`ClawWaveMark`（沿實際路徑的爪痕）、`ClawWaveBurst`（地裂／衝擊環）、`ClawWaveDust`（塵土／黑霧／碎石粒子）。**驗證**：`port_claw.py` 把三支主要 shader 逐行翻成 numpy、Linear 混色，跟模擬 i4 並排比：第一版濃度差 10～40%——模擬實際用 120 條切片（不是 200）、再加離散校正 0.88、Linear 補償指數 1.7（顏色不是純黑，2.2 會太黑）⇒ 濃度差 2% 內（`TempImage/bloodline_Feralborn_fx/claw/out/port_claw.jpg`）。
  ⑤ **資料**：配方 113（玩家：冷卻 1.0、巡航 14.07、半徑 0.6、0.75 秒、穿透 50、平行間距 1.35）／114（＝113＋`ParallelLv` 2）；武器 **99 墜神爪**（40、耗魔 10）／**100 墜神爪(夢境)**（120、耗魔 0、`BulletScale` 2）／**916 測試**（＝100）；道具 99、916（icon **暫借魔狼爪的 `icon_wolfclaw`**）；表B 32 `DreamWeaponId` 71 → **100**（魔狼爪 71／72 留著不刪）。
  ⑥ Roslyn：Assembly-CSharp／Editor／Player 0 error。shader 沒在 Unity 編過。
* [x] **狂族重製⑧：芬里爾三階特效「大氅化狼」＋移除火焰腳印（新元件＋兩支 shader＋表B 新欄；⏳ C# 已編譯、shader 未實機）**（2026-12-22 作者：要那隻虛幻的狼）
  ① **方向**：AI 評估「黑狼在身上遊弋」（要狼跑步序列圖、繞到前面蓋住人、單張圖滑動像剪紙），提議三案：A 繞身跑的黑狼、**B 大氅化狼**（大氅＝他自己的狼鬃，狼從大氅長出再散回去）、C 影子是狼；作者選 B。
  ② **素材**：ChatGPT「燃燈劫」專案附芬里爾基礎圖畫黑狼靈上半身（胸口以下散成往左下流的鬃毛、低吼、金眼），2 張選炭黑銀灰那張；作者看預覽說「凝聚的過程不錯，但最後要加上大吼才帥」→ **同一對話**改出仰天怒吼版（只改頭頸，胸口以下重疊 99.5%）。`bake_wolf_tex.py` 去背、同框裁成 600×640＋金眼遮罩 → `Resources/VfxEffects/BloodlineWolf/`。
  ③ **模擬**（`tools/art/bloodline_Feralborn/fx/wolf_sim.py`，地板＝該隱實機截圖、遊戲大小）：v2 湧起→金眼→散回；v3 加蓄力＋仰天大吼（往前上衝、震動、吹鬃、金眼爆亮、吼聲波紋）；v4 作者要「熱浪那種擾動、不是報喪女妖那種，要劇烈」→ 加不規則熱浪亂流 ⇒ 作者「加上後就 ok」＝定稿。
  ④ **遊戲版**：`BloodlineWolf.cs`（時間軸逐行照模擬、面向鎖定、走路攻擊中照演）、`Custom/BloodlineWolf`（狼：長出／擺動／吹鬃／散去／壓黑／外緣光／金眼）、`Custom/BloodlineRoarHaze`（GrabPass 熱浪＋吼聲波紋，排序蓋在角色上）。表B 新增第 48 欄 **`WolfStyle`**（`BloodlineTable` 索引 47、`BloodlineSystem` ⑳），32 芬里爾填 `CloakWolf`。
  ⑤ **移除火焰腳印**（作者）：表B 32 `TrailStyle` Step、`TrailVfxId` 33、`StepFrames`（上午才量的 6;11;16;21）清空。
  ⑥ **驗證**：Roslyn 主遊戲（有／無 UNITY_EDITOR）＋Editor 0 錯誤。`port_check.py` 把 C#＋兩支 shader 翻成 numpy、Linear 混色畫關鍵幀（含面向左）：第一版外緣微光漏進狼身、Linear 加色把整隻狼墊成灰白 → 改成只在輪廓外（×(1－alpha)），之後跟模擬一致（`TempImage/bloodline_Feralborn_fx/out/port_check_keys.jpg`）。shader 沒有 Unity 編不了。
  ⑦ 文件：BLOODLINE §5b 欄位表加 `WolfStyle`、〈目前填了誰〉芬里爾列、新段〈`WolfStyle`：大氅化狼〉、〈`StepFrames`〉改成目前沒人填；LORE.md 三階特效方向標為已做。
  ⑧ **還沒做**：實機看狼的大小位置（`WolfH` 1.3／`AnchorBack` 0.8）、透明度（Linear 下 `_BodyAlpha` 0.8 是估的）、熱浪強度、金眼亮度；shader 編譯錯誤要看 Console。

* [x] **狂族重製⑦：萊卡翁、芬里爾正式序列圖替換：切割、裁幀、出手幀、影子、腳步幀（⏳ 未實機；程式沒改）**（2026-12-22，作者 AutoSprite 合圖 8 張在「下載」資料夾，複本 `TempImage/remake_Feralborn_seq/src/`）
  ① **切割**：`split_sheet.py`（Split Sprite Sheets 的 Python 版）跨線率全 0%，格子已是 256、不用縮（編號總覽 `remake_Feralborn_seq/sheets/`）。對應：idle＝`idle_right-trimmed`（萊卡翁 17／芬里爾 14）、walk＝`walk`（25／21）、attack＝`custom_cast`、dead＝`custom_dead`。檔名 `Lycaon-iso_*`／`Fenrir2-iso_*`。
  ② **循環**：四組 idle／walk 首尾都接得上（首尾差 0.5～1.2 倍平常幀差）⇒ 全留。萊卡翁 walk、芬里爾 walk 都是兩個步伐循環（第 14／12 張≈第 1 張），接得上所以不砍。
  ③ **攻擊**：萊卡翁打了兩拳（5～9 第一拳、14～17 第二拳）⇒ 留 1～9＋17～20（第 9 張與第 17 張幾乎同一姿勢，接得上；第 20 張≈第 1 張），重新編號 01～13；第 6 張拳頭最遠（畫了一道紫色殘影，保留）⇒ 表B 31 `AttackReleaseFrame` 5 → **6**（工具建議第 3 張是張手蓄力，不是出拳）。芬里爾＝衝步前刺（第 12 張手伸最遠）→ 第 13 張舉手向天，之後定格 ⇒ 留 1～18，出手幀維持 **12**（表B 原值）。砍掉的在 `backup_attack_cut/`。
  ④ **大小**：`seq_measure.py`：萊卡翁 attack AutoSprite 畫大 1.45 倍（高 209／143），遊戲依體積自動正規化後 1.02；walk 1.055（略高，`WalkScale` 沒填，實機看）。芬里爾 walk／attack 1.00／1.02。dead 第一幀與 idle 等高（143／143、130／129）⇒ 不縮圖。
  ⑤ **替換**：舊幀（含 .meta，GameAssets 與 StreamingAssets 各一份）整批搬到 `TempImage/remake_Feralborn_seq/backup_old_seq/{GA,SA}/`（連接資料夾不能刪檔；萊卡翁的舊圖是 `Moonwatcher_v3-iso_*`、512 畫布）。**作者要跑 Project Tools → Sync Map Assets**（catalog 列的是舊檔名）。
  ⑥ **影子** 8 列重算（畫布 萊卡翁 512→256）：萊卡翁四列 auto。芬里爾 dead auto；**idle／walk／attack 手填**（大氅拖地往左後方，auto X −15～−23、Y 64～69 被大氅拉走）：idle (−0.5, 62)、walk (2, 62)、attack (−6, 58)＝手量兩腳中點與腳底。預覽 `sheets/shadow_preview.jpg`。
  ⑦ **芬里爾 `StepFrames`**（腳步火焰）`4;8;12;16;20;24` → **`6;11;16;21`**：新 walk 21 張走 4 步，量「前腳最右緣」每 5 張到頂一次。
  ⑧ 表B 31 備註拿掉「序列圖與立繪仍是舊望月者圖」；比例表重跑（`lineup_01.jpg` 已是新萊卡翁、新芬里爾）；BLOODLINE〈`StepFrames`〉同步。
  ⑨ **還沒做**：實機看 `BodyScale`（萊卡翁 1.5、芬里爾 1.4）、萊卡翁 walk 是否偏大、芬里爾腳步火焰時機與影子。

* [x] **狂族重製⑥：芬里爾寬版立繪六張重畫並安裝（只動 Talk 立繪與 catalog）**（2026-12-22 作者：寬版；萊卡翁 12-21 已是寬版）
  ① **產圖**：ChatGPT 新對話，附新基礎圖（綠底）＋萊卡翁寬版 normal（同系列錨點）畫 normal（GPT 自評頭頂留白太少、自己出第二版，採第二版）→ 作者核准 → 同對話附處理好的 normal（綠底）當母版，一次一張畫五種：happy 仰頭大笑、一手抬起；angry 露牙冷瞪、肩甲側握拳；cry 低頭、一手掩面、一滴淚；fear 睜眼後仰、舉手擋在胸前；hurt 咬牙瞇一眼、按腹側、胸前暗紅抓痕。7 次額度、擋圖 0。原圖 `TempImage/remake_Fenrir/work/p_*_gpt*.png`。
  ② **排版**：`cutout_green.py` → `fit_talk_portrait.py --wide --cx 490`（K 0.998；拖地大氅讓「下半身中心」偏左，預設 700 會讓身體跑到 x≈910，改 490 後身體中心約 700、臉在轉換面板可見窗內）。`check_bloodline_portraits` FAIL 0、WARN 2：內容框右緣差 84（happy／fear 抬手的動作）、頂差 11（cry／hurt 低頭）；轉換面板頭部右緣 819 超過 810——鼻尖靠邊、臉沒被裁，**沒有另做 `intro.png`**。
  ③ **安裝**：舊六張（舊造型黑毛紅焰狼人、窄版 1024×1536）備份 `TempImage/remake_Fenrir/backup/Talk/Feralborn/Fenrir/`、StreamingAssets 的在 `backup/Talk_SA/`；新圖覆蓋 GameAssets 與 StreamingAssets；`catalog.json` 芬里爾六筆 `pixelSize` 1024 → 1536（JSON 驗過）。**作者仍要跑 Project Tools → Sync Map Assets**。

* [x] **狂族重製⑤：三階芬里爾外型重製＋1024 基礎圖定稿（只動 ArtSource 與文件；立繪、序列圖、資料表、程式都還沒動）**（2026-12-21～22 作者：名稱保留、外型重來，要有血族該隱的水準）
  ① **方向**：GPT 四款概念（A 縛神魔繩、B 黑狼皮大氅＋斷矛、C 冰原狼神、D 影狼）→ 作者選 **B 的身體＋D 的影狼留作三階特效**；B 的大氅**去掉狼頭**（作者：放狼頭變成「弒狼者」不是狼神）→ 大氅改成他自己長出的黑色狼鬃、**拖地蓋腳**（作者：縮短露腳就沒 fu，§3.3「垂掛物高於 y780」不是他定的規格）。
  ② **加狼族特徵（多輪試作，作者逐一否決）**：眼下戰妝、右臂整條狼爪、狼耳＋狼尾／格萊普尼爾魔繩／斷鐵鐐銬／狼化五官、鐵下顎四款、胸口狼頭刺青三輪（結紋、寫實、金符文、水墨 → 拿掉胸前斷矛墜飾後日式、木刻、黑色圖騰 → 粗筆四款 → 照作者參考圖做實心剪影 logo 三款 → 黑色圖騰改填黑眼／空眼）→ 作者改成**赤裸上身＋單邊狼爪肩甲**：先做乾淨底圖（赤裸、無墜飾、無刺青），P1～P4 四款肩甲 → 作者選 P1（黑毛＋暗鐵爪扣肩）→ 加強成 P1-A（爪放大約 1.5 倍、亮鋼爪緣）/P1-B（更大、金線）→ 作者要求「放膽一點」再試 X1～X4（巨狼前肢、爪冠、熔金巨爪、雙向爪）→ **作者最後定 P1-A**。
  ③ **基礎圖**：全部用綠幕 `cutout_green.py`；拖地大氅讓底帶連成一段，`fit_sprite` 拿整段置中 ⇒ 以 v1 量好的變換（`--top 176` 後左移 136px）套到每一版（兩腳中點約 512）。P1-A：頭頂 177、腳底 863、左右 95～686。寫入 **`ArtSource/Bloodlines/Feralborn/Fenrir.png`**；舊圖（500×500 黑毛紅焰狼人）備份 `TempImage/remake_Fenrir/backup/Fenrir_old_base.png`。所有試作原圖與比較圖在 `TempImage/remake_Fenrir/work/`、`out/`（約 50 次額度）。
  ④ 文件：`ArtSource/Bloodlines/Feralborn/LORE.md` 芬里爾一節補「本作設計」與「作者不要的方向」清單、三階特效方向（巨狼影子）。`bloodline_lineup.py` 重跑（用 idle 序列圖，芬里爾序列圖未換，表上仍是舊造型）。
  ⑤ 注意：大氅蓋腳 ⇒ 之後芬里爾序列圖的影子要在 `ShadowAnchorTable` 手動指定。

* [x] **狂族重製④：萊卡翁寬版立繪六張＋轉換面板 `intro.png` 安裝（只動 Talk 立繪與 catalog）**（2026-12-21 作者：先做萊卡翁立繪、用寬版）
  ① **產圖**：ChatGPT 新對話，附已核准寬版立繪錨點（血獸、深淵狂徒；年是近景、腳被切，不當錨點）＋萊卡翁基礎圖（綠底）畫 normal，同對話一次一張畫五種表情：happy 狂妄獰笑、舉起戴王戒的手；cry 垂耳低頭、看著腰前的王戒（GPT 第一版把戒指畫到另一隻手，自己重畫第二版，採用第二版）；hurt 咬牙瞇眼、按住肋側、身上新抓痕；angry 張嘴咆哮、雙爪前舉；fear 耳朵後貼、身體後仰、一臂舉起護臉。prompt 寫死「戒指留在跟 normal 同一隻手（畫面左側那隻）」。7 次額度、擋圖 0。原圖在 `TempImage/remake_Lycaon/work/p_*_gpt.png`。
  ② **排版**：`cutout_green.py`（綠度 >15 殘留 0）→ `fit_talk_portrait.py --wide --top 98`（K 0.921；`--top 66` 時王冠高過作者螢幕頂 1041，94 時耳尖還差 1px）。`check_bloodline_portraits` FAIL 0、WARN 1（頂差 47：cry／hurt／fear 低頭縮身，非人形大動作表情允許）。
  ③ **轉換面板**：駝背前伸的狼頭在可見窗右側外（窗只剩胸口與王冠）⇒ `intro.png`＝normal 左移 120px（試 150 王冠貼窗左緣），臉與王冠都在窗內。補 `intro.png.meta`（照 `normal.png.meta` 換新 GUID）。
  ④ **安裝**：`install.sh` 覆蓋 GameAssets（舊望月者六張備份 `TempImage/remake_Lycaon/backup/Talk/Feralborn/Lycaon/`，StreamingAssets 舊的在 `backup/Talk_SA/`），複製到 StreamingAssets；`catalog.json` 萊卡翁六筆 `pixelSize` 1024 → 1536、新增 `intro` 一筆（JSON 驗過）。正式路徑 check FAIL 0。
  ⑤ 文件與工具：`cutout_green.py` 收進 `tools/art/art_remake/tools/`（README 2.2 補一行）；BLOODLINE〈`intro.png`〉改成列出所有用過的血統與注意事項（原文「目前只有報喪女妖用」已過時）；CHATGPT_IMAGE_WORKFLOW 新增 §7.17。

* [x] **狂族重製③：二階全面改名 望月者 Moonwatcher → 萊卡翁 Lycaon（中文同日由「萊卡翁」改為作者定的「萊卡翁」）（資料表／資料夾／catalog／文件／比例表；未動程式）**（2026-12-21 作者：中文英文全改，ArtSource 的全血統比例表也要改）
  ① **資料表**：表B 31 `Key` Lycaon、`DisplayName` 萊卡翁、`SpriteFolder` `Feralborn/Lycaon`、備註改寫（註明序列圖與立繪仍是舊望月者圖）；表A 系列說明、`BaseBloodRoll` 3030 備註、`LanguageTable` 14135 占位、`ShadowAnchorTable` 四列鍵名 `characters/feralborn/lycaon/*`。
  ② **資料夾**：`GameAssets` 與 `StreamingAssets/MapAssets` 兩邊的 `SequenceImage/Feralborn/` 與 `Talk/Feralborn/` 都 `Moonwatcher` → `Lycaon`（連 `.meta`，GUID 不變）；序列圖檔名仍是 `Moonwatcher_v3-iso_*`（作者出新序列圖時整個覆蓋）。`catalog.json` 92 處路徑手動換掉（JSON 驗過）——**作者仍要跑一次 Project Tools → Sync Map Assets**。
  ③ **ArtSource**：舊基礎圖 `Feralborn/Moonwatcher.png` 移到 `TempImage/remake_Lycaon/backup/Moonwatcher_old_base.png`（新的是 `Lycaon.png`）；**重跑 `bloodline_lineup.py`**，`BloodlineLineup/README.md` 已是「萊卡翁 1.5」（圖仍是舊望月者 idle，等新序列圖再跑）。
  ④ **文件**（現況描述）：BLOODLINE（系列總表、英文 Key、表A／表B 範例、序列圖量測表、體型註記、狂族 `BodyScale` 那句順手改成現值 1.2／1.5／1.4）、TRIGGER_CHAIN、HANDOFF_HUNTER_BLOODLINE、DRAMA、TODO、LORE。歷史紀錄（PROGRESS／PROBLEMS／archive、CHATGPT_IMAGE_WORKFLOW 的踩坑表、工具與 `ShadowAnchorTool.cs` 註解、表B 年那列「暫代＝望月者」）照原樣不改。程式沒有寫死這個名字。

* [x] **狂族重製②：二階「望月者」換成「萊卡翁 Lycaon」＋1024 基礎圖定稿＋傳說紀錄 `LORE.md`（只有美術與文件；資料表、資料夾、程式都還沒改名）**（2026-12-21 作者：二階太普通，名稱外型都重來、要怪物般的存在）
  ① **選題**：作者要「神話傳說裡強悍、怪物外型的狼人生物」→ AI 先列北歐瑪納加爾姆／哈提、熱沃當怪獸、萊卡翁、加姆；作者追問「人形或方便做成人形的」→ 再列狼皮戰士 Úlfheðnar、萊卡翁、瑪納加爾姆（狼形巨人）、斯拉夫 Volkolak；作者選**萊卡翁**（「有傳說在比較好」），指定：不能像普通狼人的體型、要強壯有力；特徵＝王袍被撐破、碎王冠卡在狼耳間、駝背直立、前肢過長、一隻手戴王戒。
  ② **基礎圖**：ChatGPT 新對話，附一階狼人基礎圖＋三張核准二階（血獸／年／深淵狂徒）當畫風錨點，**純綠 #00FF00 底**（紫袍＋灰黑毛，洋紅或灰底都會吃到身體）。GPT 自己出兩版：A 人頭與狼頭並排（像雙頭）、B 同一顆頭上半人臉下半狼吻。作者：**不要半人半狼的臉、直接狼臉，身材與其他特徵 OK、用這版（B）**；王冠碎裂感 AI 提議加強，作者沒要求、維持原樣。同對話附 B 原圖只改頭 → C 版（完整狼頭、紅眼、頸後灰鬃、王冠位置不變，身體只有細紋微差）。
  ③ **去背與對齊**：工作夾新寫 `TempImage/remake_Lycaon/tools/cutout_green.py`（綠度算 alpha、去綠溢色、偏綠邊緣壓回灰暗、清碎塊；需 opencv，Mac 端有 5.1.0）——**沒放進 repo 的 tools/**。牙縫原本有一圈黃綠描邊（綠幕從牙縫透出的混色）→ 加強去溢色後消失；嘴前端張開處透空 → 只補「上下左右都被前景夾住」的 50px，填暗紅口腔色（凸包法會溢出下顎，棄用）。`fit_sprite.py --top 100`（耳尖 118、頭骨約 220；照預設 176 會讓耳朵超過留白線）：scale 0.805、最高點 100、腳底 863、腳中點 512、左右 185～838、底帶腳兩段。寫入 **`ArtSource/Bloodlines/Feralborn/Lycaon.png`**（新檔；舊 `Moonwatcher.png` 先留著等改名）。A／B／C 與 GPT 原圖在 `TempImage/remake_Lycaon/work/`、`out/`；對照 `out/compare_C.jpg`（狼人／萊卡翁／血獸／年）。
  ④ **傳說紀錄**（作者要求，給以後寫燃燈記憶參考）：新增 `ArtSource/Bloodlines/Feralborn/LORE.md`——三階各自的原型與出處（萊卡翁：奧維德《變形記》卷一宴神、雷火焚宮、荒野變狼且保留灰髮與凶眼；保薩尼阿斯的呂凱翁山祭壇與「九年」詛咒；阿波羅多洛斯的五十子；lycanthropy 字源。芬里爾：北歐、格萊普尼爾、吞奧丁、被維達爾所殺——**跟獵魔人三階維達爾連動**）、作者定的設計重點、燃燈記憶可用的故事元素與產圖避坑（人肉宴、人祭別寫進 prompt）。BURNING_LAMP_MEMORY〈7.1〉研究步驟加一句：重製過的系列先讀 `ArtSource/Bloodlines/<系列>/LORE.md`。

* [x] **主角（Base）重製：基礎圖 GPT 原生 1024 重繪＋六張立繪全部重出（normal 換新姿勢表情、五張差分改成有明顯肢體動作）＋Q 版三頭身主角（只動美術：ArtSource 與 Talk 立繪；序列圖、程式、資料表沒動）**（2026-12-21 作者：開發早期 AI 畫不好，趁 Q 版四格順便重做主角，跟其他血統一樣）
  ① **基礎圖**：舊 `ArtSource/Bloodlines/Base/main.png` 是 393×635、面向左、舉拳，OK 繃畫成一團圓。ChatGPT（燃燈劫專案，洋紅底）附舊圖＋殭屍／覓血者／獵魔人／狼人四張核准一階當畫風錨點（獵魔人就是主角臉）；第一版頭髮、背包畫成棕色 → 同對話要求「以第一張為準、只改色：黑髮、黑背包、米白外套、無條紋深棕褲」一次過。`cutout_magenta.py` → `fit_sprite.py --top 150`（刺髮高出頭骨約 25px，讓頭骨落 176）：腳底 863、腳中點 512、左右 348～643、底帶腳兩段、洋紅殘留 0。設計配色照原圖，姿勢改成面向右自然站立（跟序列圖同向）。原檔 `TempImage/remake_Base/backup/main_old_393x635.png`、GPT 原圖 `work/base_gpt{1,2,3}.png`。
  ② **立繪六張**：作者要求 normal 不沿用舊版（「太害怕」），改成正常、稍微微笑 ⇒ 新 normal＝放鬆站姿、單手抓背包帶、輕微笑（附新基礎圖＋舊 normal〔只取構圖〕＋狼人新 normal〔畫風錨點〕）。差分第一輪照「只換表情」做，作者看到 angry 後退件：**主角是情緒充沛的人，原版立繪每種情緒都要有明顯肢體動作，不能只換臉**（血統轉換後的角色可能不同）。第二輪改成動作版，但 angry（大跨步蹲低）、fear（後縮屈膝）、hurt（彎腰捂肋）頭掉到對話框上緣、臉被蓋 ⇒ 第三輪這三張改成「站直、動作靠上半身與手」。定稿：happy 前傾屈膝握拳歡呼、angry 站直舉拳咬牙、cry 低頭垮肩用手臂抹淚、fear 縮肩後仰雙手舉在胸前防備、hurt 側傾一手捂肋一手抓上臂（臉頰擦傷寫 light red scrape，沒被擋）。GPT 每張畫的人物大小會飄（happy／cry 大 8%，第二輪 angry 大 25%）：先用 `work/prescale.py` 以腳底為錨等比縮回 normal 比例（量頭與鞋），再 `fit_talk_portrait.py --tall --top 225`。`check_bloodline_portraits` FAIL 0、WARN 1（happy／cry 頭頂低 129px＝前傾、低頭的動作，臉都在對話框上方）。`install.sh` 覆蓋 GameAssets，並複製到 StreamingAssets；舊六張備份 `TempImage/remake_Base/backup/Talk/Base/`、`backup/StreamingTalk/`；退件稿在 `work/rejected_faceonly/`、`work/rejected_crouch/`。本次約 17 次額度。
  ③ **Q 版三頭身主角**（宣傳用四格漫畫的第一張）：GPT 一次出三版，作者選 v2（頭最大、最 Q）；`cutout.py` 去背 → `ArtSource/Chibi/Base/main.png`（1254×1254，Q 版尚無畫布規格）。三版原圖 `TempImage/chibi_work/gpt/`。
  ④ Base 序列圖沒換：角色高度對照表不用重跑；序列圖要不要照新基礎圖重出由作者決定。

* [x] **狂族重製①：一階狼人基礎圖 GPT 原生 1024 重繪＋六張立繪改成基礎圖配色＋覓血者基礎圖改名（只動美術：ArtSource 與 Talk 立繪；序列圖、程式、資料表沒動）**（2026-12-21 作者：狂族重製開始，一階設計 OK、只修規格；二、三階之後重新設計，三階沿用「芬里爾」名稱、外型重來）
  ① **基礎圖**：原本 483×517 像素風、腳底 y 500、沒對齊。先用 `fit_sprite.py --top 137` 放大對齊（v1，像素比其他一階粗）→ 作者：跟規格不符就重做 ⇒ ChatGPT（燃燈劫專案，洋紅底）附 v1 洋紅底版＋殭屍／覓血者／獵魔人三張核准一階當畫風錨點，照原設計與配色重繪，一次過；`cutout_magenta.py` → `fit_sprite.py --top 137`（GPT 圖頭骨頂 y≈210、刺髮 162）：頭骨約 176、腳底 863、腳中點 512、左右 307～763、底帶腳兩段。跟舊圖差異：整體略亮、手臂毛偏棕灰、前後腳對調、球鞋畫完整；**作者看過、序列圖不重出（差異不大）**。寫入 `ArtSource/Bloodlines/Feralborn/Werewolf.png`；原檔 `TempImage/remake_Werewolf/backup/Werewolf_old_483x517.png`、v1 `backup/Werewolf_upscaled_v1.png`、GPT 原圖 `work/werewolf_gpt.png`、比對 `out/compare_v2.jpg`／`out/detail_old_vs_v2.jpg`。
  ② **立繪六張**（作者：以基礎圖為準，表情與動作盡量維持）：舊立繪是棕髮棕膚、米白外套紅繩、棕褲皮靴，跟基礎圖／序列圖不符。ChatGPT 同一對話：第一張附新基礎圖＋舊 normal（都墊洋紅），要求構圖／姿勢／表情照舊、造型配色照基礎圖；其餘五張每張附舊的那張、以新 normal 為母版（hurt 的血跡寫成 dark crimson stains，沒被擋）。六次額度、零重產。`cutout_magenta.py` → `fit_talk_portrait.py --tall --top 205`（照舊版耳尖高度；K 1.0076）→ 洋紅殘留 0 → `check_bloodline_portraits` FAIL 0、WARN 1（angry 雙拳右緣差 41px＋fear 縮身頂差 12，舊版同型）；舊版「轉換面板頭部超窗」的 WARN 消失（身體中心回到規格 470）。`install.sh` 覆蓋 GameAssets（舊六張備份 `TempImage/remake_Werewolf/backup/Talk/Feralborn/Werewolf/`），並複製到 StreamingAssets。新舊對照 `out/portrait_old_vs_new.jpg`。
  ③ **覓血者基礎圖改名**（作者順便交辦）：`ArtSource/Bloodlines/Bloodborn/Nightborn.png` → `Bloodseeker.png`（系列 2026-08-27 前叫 Nightborn 留下的舊名；全專案沒有引用）。
  ④ 角色高度對照表不用重跑（一階序列圖沒換）；燃燈記憶狂族頁等二、三階重製完再做。

* [x] **燃燈記憶：血族頁完成＋中英文宣傳圖（只動表、Resources、預覽工具設定與文件，未實機）**（2026-12-21）
  血蓮聖座：血池中央血蓮聖座＋天頂聖光＋右側大血晶柱（不畫日蝕，避免撞三足金烏）；該隱在聖座上斜坐、調侃壞笑、伸臂握拳擠血滴進覓血者口中（拳頭後來局部重畫成拳心朝自己）；覓血者半身浸血池、扣住花瓣仰頭接血；血獸攀在血晶柱右側如護法、朝左盯著覓血者。新版型 `Bloodborn`（`MemoryLayoutTable.csv`）、`MemoryBloodlineTable.csv` 第 2 列改接背景與三階專用圖／剪影（天空 `#261814`→`#0B0405`、剪影 `--dark #1A0A10 --light #50202E`）、`make_bg_fill.py Bloodborn`、新 meta 7＋1 資料夾（guid 檢查不重複）；表驅動渲染四種狀態與英文宣傳圖跟核可預覽逐像素相同（maxdiff 0）；`export_artsource.py 2` 已匯出，`Promo/02_Bloodborn.png`、`Promo_EN/02_Bloodborn.png` 已出（`promo_en.csv` 加第 2 列，Blood Beast 斷兩行、Cain 放頭右上；中文／遊戲內的該隱直式名牌作者要求往左貼近頭髮 1420→1372）。素材與過程在 `TempImage/burning_lamp_memory/ui_art/bloodborn/`；這輪的坑見 BURNING_LAMP_MEMORY〈7.7〉、CHATGPT_IMAGE_WORKFLOW〈7.16〉。

* [x] **血族重製⑦：角色高度對照表補跑＋規則寫清楚**（2026-12-21 作者：`ArtSource/BloodlineLineup` 沒有更新這次重製的血族）
  重跑 `bloodline_lineup.py`：`lineup_01` 的血族換成新血獸（蝠翼怪物）、新該隱（血衣尊主），7 張全部重產（20 系列）。AGENTS 路由表與 BLOODLINE〈角色高度對照表〉補上：**完成任何一種血統（新增或重製、換角色圖／序列圖／idle、改 BodyScale）都要重跑、交付前確認是新圖**。

* [x] **血族重製⑥：該隱血泊改成「只有化血時才有」（C# Roslyn 0 錯誤、未實機）**（2026-12-21 作者）
  走路不要血泊也不要血痕；只有 idle 5 秒化血時，血泊跟著身體消失的程度從 0 擴張到 1.3 倍（`PoolMaxScale`），湧出時慢慢縮回 0；一走路／攻擊／被打（蟄伏被打斷）0.1 秒內收掉（`CancelHideTime`）。
  `BloodlineBloodPool`：大小＝`PlayerAnimator.DormantAmount`（抹平速度 `DormantEase` 6），`DormantGrow` 改成 `PoolMaxScale`；走路血痕改成開關 `WalkTrail`（預設關，程式保留）。BLOODLINE §5b 血泊段同步。

* [x] **血族重製⑤：該隱專武「血花落」——滑鼠處開半透明血蓮花、三段綻放傷害、兩層花瓣反向轉後同一片射出（⏳ C# Roslyn 6 組件 0 錯誤、shader 未編譯、未實機）**（2026-12-21）
  ① **設計**（作者）：一株半透明血紅蓮花虛影，花苞碰到扣血、花瓣放下分三階段各扣一次；中途改成在**滑鼠位置**開花（不跟角色走）；開完後「上半部」（內圈＋蓮蓬）不動、花瓣旋轉再射出成遠距離散射；轉、射的是最外圈 8 片大花瓣，再加「上下兩層反向轉、一起射」；射出去的要是**同一片、大小不變**；花要 2～3 個該隱大；最後「多轉一秒再射」。
  ② **模擬五版**（`tools/art/bloodline_Bloodborn/fx/blood_lotus_sim.py`，`TempImage/remake_Cain/lotus/`）：零件是 GPT 畫的三種正面直立花瓣＋蓮蓬，程式以根部為軸照俯視投影翻開、疊成半透明虛影。過程見 DIPAN_VFX §4g〈怎麼做出來的〉（疊放順序、兩圈錯開半格、脫落接力）。
  ③ **畫面**（DipanVfx）：`Runtime/BloodLotus/BloodLotusData.cs`（表 `Assets/Data/BloodLotusTable.csv`，第 1 列數值全留空＝預設＝模擬第五版＋多轉一秒）、`BloodLotusFx.cs`（整朵花一個動態 Mesh；`StageHit`／`PetalsReleased`／`KillPetal`）、shader `Custom/DipanBloodLotus`；圖集 `Resources/VfxEffects/BloodLotus/lotus_atlas.png`（`build_lotus_atlas.py`；.meta 手做成 Bilinear＋mipmap，不吃 VfxEffects 的 Point 預設）。`VfxManager.BloodLotusCSV`（MainScene YAML 已加一行）、`PlayModeStaticReset`。預覽器「血蓮花」一項（大小＝BulletScale、白圈＝每段範圍）。
  ④ **武器端**：配方新欄 `LotusStyleID`（只有 GroundCast；`RecipeEntry`／`WeaponModeSpec`，RecipeTable 表頭加在最後、舊列全留空）；`PlayerController.ShootGroundCast` 有填就走 `ShootBloodLotus`：每段＝俯視橢圓內 `IDamageable` 各吃一次武器 Damage；花瓣躺平那刻每片生一顆隱形子彈（同位置同方向同速度、不穿透不追蹤、撞牆停，命中走 `HandleBulletHit`），子彈結束收掉那片花瓣。
  ⑤ **資料**：配方 112（GroundCast、冷卻 1.5、Range 9、LotusStyleID 1，玩家與夢境共用）；武器 **97 血花落**（40、耗魔 12）／**98 血花落(夢境)**（120、耗魔 0、`BulletScale` 2＝玩家版＋須彌）／**915 測試**（＝98）；道具 97、915（icon `UI/Icons/Equipment/icon_bloodlotus`——ChatGPT 生圖額度用完〔下午 1:34 才重設〕，照作者指示改 Gemini 產，附三張定稿武器 icon＋蓮花零件當參考；灰底去背照 sheet.py 算法、先塗掉右下浮水印，原圖 `TempImage/remake_Cain/icon/`）；表B 22 `DreamWeaponId` 70 → **98**（血鳴古鐘 70／71 留著不刪）。
  ⑥ **夢境教學暫鎖該隱**：`DreamTutorialFlow.DebugForceBloodlineId` 0 → **22**（作者要測）；同日作者測完、改回 **0**（正常隨機）。
  ⑦ 文件：DIPAN_VFX §2／§4g／§6、RECIPE_DESCRIBE〈GroundCast〉、BLOODLINE §5d 該隱列、TODO〈血族重製：該隱專武〉。

* [x] **血族重製④：該隱三階特效「血泊＋化血」，蟄伏加上「自動醒來」與「被打解除」（⏳ C# Roslyn 0 錯誤、shader 未編譯、未實機）**（2026-12-20）
  ① **題目**（作者）：腳底一灘鮮血跟著走；idle 超過 5 秒化成鮮血融入血中，1 秒後再從血中湧出恢復。追問後定：走路留淡血痕／一直站著每 5 秒一次／化到一半被打斷＝瞬間噴血恢復人形／只有外觀，被攻擊馬上恢復、不是 idle 就不化。
  ② **化血方式**：第一版「整個人往下壓扁融化」作者嫌 low；再做「A 沉入血泊（血爬滿全身後沉進液面）／B 化為血雨（由頭頂碎成血滴落下）」並排模擬（`TempImage/remake_Cain/fx/cain_melt_AB_v1.mp4`），AI 推 A，**作者選 B**。
  ③ **序列圖**（程式烘，`tools/art/bloodline_Bloodborn/fx/bake_cain_dormant.py`，對齊 idle 畫布）：`dormant_in` 18 張（血雨）、`dormant_out` 18 張（倒播）、`dormant_loop` 12 張（腳下小鼓包）、`dormant_burst` 10 張（噴血點），放進 `SequenceImage/Bloodborn/Cain/`。影子表加 `cain/dormant_loop`（Y 手填對齊 idle 地線 68.8，auto 會低 7px）。
  ④ **蟄伏擴充**（`PlayerAnimator`／`PlayerSpriteLibrary`／`PlayerController`）：選配第四組 `dormant_out`；表B 新欄 47 `DormantHoldSeconds`（索引 46）＞0 ⇒ 循環滿秒數自動醒來（播 `dormant_out` 再回 idle，不噴）；蟄伏中 idle 計時歸零 ⇒ 醒來後再站 5 秒又化一次；`DormantAmount`（0~1）給影子漸變與地面特效讀；有 `dormant_out` 的噴血門檻 10%（太歲維持 55%）。**被打解除**：`TakeDamage` 過無敵判定就 `CancelDormant(burst:true)`＋計時歸零——**作者追加：太歲也適用**（所有蟄伏血統）。
  ⑤ **血泊**：新元件 `Scripts/Gacha/BloodlineBloodPool.cs`＋shader `Resources/Shaders/BloodlineBloodPool.shader`，表B 新欄 46 `BloodPoolStyle`（索引 45），`BloodlineSystem` 第 ⑲ 段掛。數值照 `cain_fx_sim.py` 的 `render_ground`；frag 逐行 numpy 移植並排比過（`bloodpool_shader_check.py`）。蟄伏中 `BodyFxVisible`＝false 但血泊照畫。
  ⑥ **表B 22 該隱**：`HaloStyle` Disc／`HaloColor` A01018 清空，`BloodPoolStyle`=BloodPool、`DormantHoldSeconds`=1。
  ⑧ **實機第二版：血色**（作者截圖：不夠鮮艷、像污水）：原因是照模擬（sRGB 混）調的暗紅＋0.9 半透明，在專案的 Linear 混色下地板透上來變灰褐（PROBLEMS E11 同一件事）。用截圖地板模擬 Linear 混色重挑（`tools/art/bloodline_Bloodborn/fx/bloodpool_color_check.py`，先確認「現況」那格跟截圖一樣再挑）：血泊改不透明、中間 (0.62,0.01,0.04)／外圈 (0.35,0,0.02)、邊緣內側一圈加深＋最外細亮邊、反光 0.45；血痕另給 `_TrailColor` (0.55,0,0.03)、濃度 0.75。顏色與強度都開成 shader 屬性。
  ⑨ **「化完後血池上有一塊紅色」**（作者實機，兩版都有）＝`dormant_loop` 那個暗紅小鼓包＋反光（第一版為了「人在這裡」畫的），跟血泊不同色像異物 → 重烘成幾乎全透明（腳下一個 alpha 12/255 的淡橢圓，只為了過可見門檻 alpha>10、讓幾何量得到）。
  ⑩ **實機第三版：像鮮血**（作者：第二版夠紅但不像鮮血）：不透明紅色＝紅油漆／果凍。真的血是半透明液體 ⇒ shader 改兩個 Pass：①乘法吸光 地板×exp(−吸收×厚度)（吸收 RGB 1.2／6／6，紅吸得少）——邊緣薄看得到染紅的石紋、中間厚變深紅；輪廓兩層雜訊分瓣、邊緣硬、輪廓外幾滴濺點；血痕也走吸光（地板被染紅一塊）。②加法：少量散射色＋**小而銳利**的兩點反光＋遠側邊緣亮線＋很淡光暈／波紋／泡泡。用截圖地板模擬兩款（A／B 更深），**作者選 A**（`tools/art/bloodline_Bloodborn/fx/bloodpool_real_check.py`）。元件方片餘裕 0.25→0.6（濺點在輪廓外）。第二版 shader 留在 `TempImage/remake_Cain/fx/BloodlineBloodPool_v2_opaque.shader.txt`。
  ⑪ **實機第四版：改用畫的**（作者：第三版比上一版還差、旁邊有雜訊——輪廓外濺點在實際大小只剩 1～3px＝髒點；吸光在暖色地板上變暗沉；硬邊對齊像素格成鋸齒）。根本原因：程式算的血放在手繪畫面裡不像同一個世界。作者同意改用 GPT 照遊戲畫風畫（附地板截圖當參考，透明背景）：血泊兩張作者選第 2 張；再請它畫 4 塊走路血跡。前處理 `tools/art/bloodline_Bloodborn/fx/prep_bloodpool_tex.py`（裁、壓成 2.5:1、320×128、留 6% 透明邊）／`prep_bloodstain_atlas.py`（640×64 四格），成品 `Resources/VfxEffects/BloodlineBloodPool/blood_pool_main.png`／`blood_stains_atlas.png`，GPT 原圖在 `TempImage/remake_Cain/pool_art/src/`。shader 改成貼圖＋UV 輕微蠕動＋畫好的反光被斜光掃過時閃一下＋泡泡；血跡每點隨機一格可翻、0.85×血泊半徑一塊（0.5 會連成管子）、大小 0.38。`CenterLift` −0.065。實際大小預覽 `Cain_bloodpool_v4_preview.png`（對話中給作者）。舊 shader v2／v3 留在 `TempImage/remake_Cain/fx/`。C# Roslyn 0 錯誤、shader 未編譯。
  ⑦ 文件：BLOODLINE〈蟄伏〉加被打解除／自動醒來／該隱做法，§5b 加〈`BloodPoolStyle`：血泊〉與兩欄說明、第三階總表該隱列；TODO 新段〈血族重製：該隱三階〉。

* [x] **血族重製③：該隱（血衣尊主）與血獸正式序列圖替換：切割、裁幀、出手幀、影子（⏳ 未實機；程式沒改）**（2026-12-20，作者 AutoSprite 合圖 8 張在「下載」資料夾，複本 `TempImage/remake_Bloodborn_seq/src/`）
  ① **切割**：`split_sheet.py` 跨線率全 0%，格子全是 512 → `seq_down_sheet.py` 縮 256（編號總覽 `remake_Bloodborn_seq/sheets/`）。對應：該隱 idle＝`idle_right-trimmed`（15）、walk＝`walk`、attack＝`cast`、dead；血獸 idle＝`idle2`、**walk＝`fly`（飛行、腳離地）**、attack＝`cast`、dead。沒有畫進圖的特效。
  ② **循環**：該隱 idle／walk 首尾差 1.1／1.0 倍平常幀差。血獸 idle、walk 都是兩個循環且首尾接不起來（2.5／1.9）⇒ idle 留 1～16（第 17 張≈第 1 張）、walk 留 1～20（兩次振翅，20→1 為 0.8），砍掉的在 `backup_loop_cut/`。
  ③ **攻擊**：該隱是抬手前指（幅度小，上半身右緣 157→162px），第 11 張最遠、之後定格 ⇒ 留 1～15，表B 22 `AttackReleaseFrame` 8 → **11**。血獸揮了兩次爪（4～9 第一揮、15～21 第二揮）⇒ 只留第一揮 1～13（第 13 張≈第 1 張），第 8 張爪子伸最遠 ⇒ 表B 21 出手幀 13 → **8**。砍掉的在 `backup_attack_cut/`。
  ④ **大小**：`seq_measure.py` 顯示 walk／attack 0.999～1.031 倍 idle；dead 第一幀與 idle 等高（該隱 130／130、血獸 133／132）⇒ 不縮圖、`AttackScale`／`WalkScale` 不填（該隱 walk AutoSprite 畫大 1.5 倍，遊戲依體積自動正規化，並排比過一樣大：`sheets/size_compare.jpg`）。
  ⑤ **替換**：舊幀（含 .meta）整批搬到 `TempImage/remake_Bloodborn_seq/backup_old_seq/`（連接資料夾不能刪檔），新幀放進 `SequenceImage/Bloodborn/{Cain,BloodBeast}/{idle,walk,attack,dead}`（檔名 `Cain2-iso_*`／`BloodBeast-iso_*`，舊的 `Crimson Count-iso_*` 已不在）。**作者要跑 Project Tools → Sync Map Assets**（catalog 列的是舊檔名）。
  ⑥ **影子** 8 列重算：該隱四列 auto（長袍一段式，Y 比袍底高約 7px，三動作一致；舊 walk 的 manual 已不適用）；血獸 attack／dead auto；**idle 手填 X −1.5**（auto 32.9 被垂地雙爪拉走，手量兩腳中點）；**walk（飛行）手填 Y 62**＝跟 idle 同一條地面線，影子留在地上、身體看起來浮空（auto 78.2 會讓影子貼著腳）。
  ⑧ **血獸六張寬版立繪＋`intro.png` 安裝**（同日；12-18 畫好，作者這次要求序列圖後完成立繪）：ChatGPT 新對話附天使／路西法／太歲寬版 normal 當錨點＋血獸基礎圖畫 normal，同對話一次一張畫五種表情（開心獰笑／難過垂耳一滴淚／受傷咬牙按肋／憤怒咆哮微張翼／畏懼收翼防禦）。六張原圖同位置 ⇒ **不跑逐張置中**（`fit_talk_portrait` 會把收翼的 fear 推歪 150px），改六張共用同一個變換（K 0.9414、normal 最高點→157、底貼底）。轉換面板可見窗只看得到背上血晶 ⇒ 另放 `intro.png`＝normal 左移 240px（臉移到窗中，同姑獲鳥）。`check_bloodline_portraits` FAIL 0（WARN：內容框隨翅膀／手勢不同、intro 右側超窗的是翅膀）。舊血伯爵六張備份在 `TempImage/remake_CrimsonCount/backup/Talk/Bloodborn/BloodBeast/`。
  ⑨ **血獸立繪重畫成挺身版**（同日作者實機：「太大了，寬版沒問題，但這又超過了寬版」）：低伏姿勢臉在畫布 y≈420、寬版對話框上緣對 y 533 ⇒ **縮不下去**（實測：腳貼底縮 0.75 臉被框擋、頂對齊縮 0.8 腳懸空 FAIL、極限 0.87 下巴壓框）。改畫**立繪專用姿勢**：挺胸直立、頭抬高、雙翼收在背後往上豎（設計不變），人寬 1151 → **464px**、臉 y≈280。同樣六張共用一個變換（K 0.926、最高點 157、腳中點 x 700），臉在框上方、轉換面板直接看得到臉 ⇒ **不再需要 `intro.png`**（已移走）。FAIL 0（WARN：angry 翅膀抬高頂端到 126、內容框差＝手勢）。上一版（低伏）六張＋intro 備份在 `TempImage/remake_CrimsonCount/backup/Talk_v1_crouch/`。⚠ 通則：**低伏的角色，立繪要另畫抬高頭的姿勢**（但別整個站直，會失去角色魅力——見⑩）——對話框靠頭頂線與腰線定位，臉太低就只能放大、縮不下來。
  ⑩ **血獸立繪第三版＝駝背前傾（定案）**（同日作者：挺身版「太挺了，血獸的魅力都消失了」，要的是收斂一點的駝背）：背駝、肩前縮、上半身前傾約 30°、膝微彎、長臂垂到膝高、雙翼收背後上豎；作者看 normal 說「好不少」後畫齊五張。六張共用一個變換（K 0.905、最高點 157、腳中點 x 700），人寬約 500px、臉 y≈340 在框上方；轉換面板臉偏右 ⇒ `intro.png`＝normal 左移 215px。FAIL 0（WARN：內容框隨手勢／翅膀不同）。挺身版六張備份在 `TempImage/remake_CrimsonCount/backup/Talk_v2_upright/`。
  ⑦ **還沒做**：實機看 `BodyScale`（血獸沿用血伯爵 1.5，低伏姿勢頭頂很低；該隱 1.5）、血獸飛行時影子與浮空高度是否自然、該隱攻擊動作幅度小是否夠明顯。

* [x] **血族重製②：二階「血伯爵」整個換成怪物型態「血獸」＋基礎圖定案＋全面改名（資料表／資料夾／文件；未動程式）**（2026-12-18 作者：二階要跟其他系列一樣是怪物外貌，不必沿用舊設定）
  ① **設計**：AI 提四個方向（凝血魔／血晶獸／枯瘦夜行者／血蛭君），GPT 四分頁各出一張示意圖（全過、沒被擋，`TempImage/remake_CrimsonCount/concept/`）。作者選**血晶獸**（灰白皮膚、乾涸的血凝成暗紅血晶從背脊／肩／前臂／腰／頭刺出、血晶長爪）＋**加大型蝙蝠翼**（暗紅翼膜、翼骨末端血晶）→ 定名「**血獸**」。
  ② **基礎圖**：新對話附定稿血統錨點＋概念圖。v1 姿勢太直、作者說少了壓迫感 → v2 照概念壓低（背脊近水平、頭在肩高、長臂垂地、翅膀半收上舉）。GPT 以最低點（垂地爪尖）對地、腳底浮空 → 改以**後腳腳底 864、兩腳中點 512、整體 ×0.94** 重排（翼尖 176、爪尖到 884、左右 272～929）。寫入 `ArtSource/Bloodlines/Bloodborn/BloodBeast.png`，舊圖移到 `TempImage/remake_CrimsonCount/backup/Crimson Count_old_base.png`。
  ③ **改名**（作者：現在都改完）：表B 21 `Key` CrimsonCount → **BloodBeast**、`DisplayName` 血伯爵 → **血獸**、`SpriteFolder` `Bloodborn/Crimson Count` → `Bloodborn/BloodBeast`；`SequenceImage/Bloodborn/` 與 `Talk/Bloodborn/` 兩個資料夾連 `.meta` 改名（GUID 不變）；`ShadowAnchorTable` 四列鍵名同步；表A 系列說明、`BaseBloodRoll` 備註、`LanguageTable` 14125 同步；`StreamingAssets/MapAssets/catalog.json` 先手動換資料夾路徑（JSON 驗過），**作者仍要跑一次 Project Tools → Sync Map Assets**。文件：BLOODLINE（範例列、含空白資料夾的舉例改 `Swarm Emperor`）、TRIGGER_CHAIN、HANDOFF_HUNTER_BLOODLINE、DRAMA、TODO、`ArtSource/BloodlineLineup/README`。歷史紀錄（PROGRESS／PROBLEMS／archive、表B 天使列備註「序列圖暫代＝血伯爵」）照原樣不改。
  ④ **⚠ 現在遊戲裡的序列圖與立繪仍是舊血伯爵**（只換了資料夾名，檔名也還是 `Crimson Count-iso_*.png`）；作者出新序列圖時整個覆蓋 `SequenceImage/Bloodborn/BloodBeast/`。**還沒做**：寬版立繪（1536×1024，翅膀）、序列圖（AutoSprite；低姿勢、長臂垂地要交代清楚；爪子垂到腳邊 → 影子錨點大概要 manual）、`BodyScale`（目前 1.5，壓很低、頭頂約 y 420，實機再定）、二階無三階特效／專武。

* [x] **血族重製①：該隱改成「血衣尊主」＋1024 基礎圖定案（只有美術、沒動程式／資料表）**（2026-12-18 作者：血族二、三階整個重製，一階只小修；先做該隱）
  ① **定調**：作者想保留「神祇的冷酷＋吸血鬼的淡漠」，只是舊圖滿身血絲、下半身腳的問題才重做。不要哥德風、不要傳統吸血鬼特徵、不要披肩。先走了一輪白長袍（基礎圖 v1～v3＋六張立繪，檢查 FAIL 0）→ 做完作者覺得太普通，**白袍版整批作廢、立繪沒裝**（留在 `TempImage/remake_Cain/portrait/`，別裝）。
  ② **重新發想**：GPT 開新對話自由發想四款（冕旒血帝／月之流放者／荒穀之主／血衣尊主），作者選**血衣尊主**再改：銀白散髮、外國人臉、紅眼、拿掉佛珠與頭頂髮包髮飾；**眼睛保留半垂**（作者喜歡這種邪魅感）。定稿概念 `TempImage/remake_Cain/concept2/c4c_blood_sovereign_loose.png`。
  ③ **基礎圖**：單肩深紅長袍＋黑內袍、金項圈／多層項鍊／臂環／腕環、額心印記，長袍拖地蓋住腳。試過收成直筒露赤足（s2）和三款修身剪裁（`concept3/robe_variants_v1.png`，腰臀收了但變成黑袍為主、血衣感沒了），作者最後仍選拖地版 **s1** → `cutout_magenta.py`＋`fit_sprite.py --top 172`（頭頂 172＝蓬髮，頭骨約 176／袍底 863／中點 512／左右 234～793）寫入 `ArtSource/Bloodlines/Bloodborn/Cain.png`。原圖兩份都備份在 `TempImage/remake_Cain/backup/`（舊 408×612、白袍 v3）。
  ⑤ **六張立繪安裝**（同日作者核准）：ChatGPT 新對話附立繪錨點＋s1 基礎圖畫 normal，同對話一次一張畫五種表情（幅度刻意收小：開心＝淺笑加深、難過＝垂眼一滴淚、受傷＝咬牙按肋、憤怒＝睜眼冷瞪握拳、畏懼＝戒備半舉手，不縮身）。六張原圖高度差 ≤6px、不必 align → `cutout_magenta_keep`＋`defringe` → `fit_talk_portrait.py --tall`（K 0.936）→ `check_bloodline_portraits` FAIL 0／WARN 0；拖地袍擺會從對話框下緣兩側露一點（框外照常，屬設計）。`install.sh` 覆蓋 `Talk/Bloodborn/Cain/*.png`，舊六張備份在 `TempImage/remake_Cain/backup/Talk/Bloodborn/Cain/`；白袍版候選移到 `talk_candidate_whiterobe/`（作廢）。
  ④ **還沒做**：序列圖（作者在 AutoSprite 出，256 格；攻擊出手後的格要裁、設 `AttackReleaseFrame`）；**袍子蓋腳 → 要在 `ShadowAnchorTable` 手動設影子錨點**；拖尾寬，走路時下擺會不會太晃待序列圖驗；三階特效（取代 HaloStyle Disc）；專武（現行血鳴古鐘 70／71 不符「玩家版＋須彌」原則，要改）。

* [x] **旱魃重製②：專武改成「岩漿柱」（C# Roslyn 0 錯誤〔DipanVfx／主遊戲兩種／地圖編輯器兩個〕、shader 未編譯、未實機）**（2026-12-18 作者）
  ① **設計**：作者要「從地底衝上地面的岩漿柱」，排法跟地刺一樣沿出拳方向一路冒。先在模擬上調了七輪（`tools/art/bloodline_Jiangshi/fx/lava_pillar_sim.py`）：一版像一排蠟燭 → 柱頂像香菇帽 → 圓頭細頸 → 參差噴口＋暗殼紋；作者要求加強「衝高瞬間頂端炸開」→ 爆光＋岩漿舌（爆光淡出原本留褐色髒雲，改純加色）；再加粗加高、間隔拉大、冒出與前進放慢 → **兩倍角色高、兩倍角色寬**。放大後作者覺得很粗糙——一半是 **GIF 只有 256 色**把大面積漸層抖成顆粒（改看 MP4／PNG），一半是紋路全跟柱寬放大、細節不夠 → 疊兩層固定像素尺度的細紋。
  ② **做法**：做成**地刺表的新樣式 `Style=Lava`**（不動武器表、預覽器自動支援）：`LavaPillarBurst`（DipanVfx）＋四支 shader（柱身／岩漿池／爆光／噴濺）＋共用 cginc；`GroundSpikeBurst.Spawn` 分流；子彈在胸口高度飛，多傳 `groundDrop`（出手點離地高）讓柱底貼地，**只有岩漿柱用**、地刺不變。柱身 frag 翻 numpy（`pillar_port.py`）對過模擬，順手把柱外光暈收小。
  ③ **資料**：地刺表加 7 欄（舊兩列留空）＋第 3 列；配方 110；武器 95「岩漿柱(夢境)」、測試 914＋道具 914（icon 暫借焚獄炎杖）；表B 旱魃 `DreamWeaponId` 61 → 95。見 GROUND_SPIKE §5b、BLOODLINE §5d。
  ⑭ **旱魃重製結束**（同日作者）：`DreamTutorialFlow.DebugForceBloodlineId` 12 → 0，夢境教學恢復隨機。
  ⑬ **夢境版拿掉追蹤**（同日作者）：配方 110 `HomingLv`、`HomingRadius` 清空，三道直線扇形（`SplitLv` 2／`SpreadSpacing` 40 保留）。914 名稱同步。
  ⑫ **須彌也放大地刺武器的判定半徑**（同日作者選「只限沿路冒地刺的子彈」）：彈道套件 `BallisticsEngine.Spawn` 加選填參數 `radiusScale`、`BulletInstance.RadiusScale`（判定半徑＝配方 `Radius` × 倍率，分裂子彈 Instantiate 自母彈所以三道都繼承）；`WeaponCastService.FireNormal` 對 `TrailSpikeID>0` 的武器傳 `BulletScale`，其他一般子彈＝1 不變。配方 110 `Radius` 0.81 → **0.405**（×武器 `BulletScale` 2＝0.81，跟之前一樣）。夢境版至此完全是「玩家版＋須彌 lv25」。Roslyn 6 組件 0 錯誤。
  ⑪ **夢境版改成「玩家版＋須彌」**（同日作者：這是反覆提的原則，不留債）：武器 95／914 `TrailSpikeID` 3 → **4**、`BulletScale` **2**（＝須彌 lv25）；地刺表第 3 列刪除，第 4 列改名「岩漿柱(旱魃印)」成唯一定義。查程式發現**一般子彈判定半徑不吃 `BulletScale`**（配方 `Radius` 直接 CircleCast），所以配方 110 `Radius` 維持 0.81；玩家版裝須彌時柱子會大、判定不會大——待作者決定要不要讓判定也吃須彌。
  ⑩ **須彌珠接上地刺／岩漿柱**（同日作者：先有基礎版、再靠須彌 LV 變粗變大才正確）：`PlayerController.TrySpawnTrailEffect` 的 `SpawnGroundSpikes` 倍率 `CastVisualScale` → `BulletScale`（含須彌；集氣快照已 ×2，集氣效果不變）。原本裝須彌畫面不變。六把地刺武器 `BulletScale` 都是 1 ⇒ 沒裝須彌時零影響。地刺表／`GroundSpikeData` 欄位說明同步。Roslyn 6 組件 0 錯誤。
  ⑨ **定名「旱魃印」＋印章 icon**（同日作者）：武器 95「旱魃印(夢境)」、96「旱魃印」、914 測試同步改名（地刺表的樣式名仍叫岩漿柱）；ChatGPT 燃燈劫專案附四張已定稿武器 icon 當風格錨點，一次過：黑火山石方印、頂上蹲著乾瘦旱魃當印鈕、裂縫與印面刻槽透岩漿橘。去背照 `sheet.py` 同算法 → 500×500 `Resources/UI/Icons/Equipment/icon_hanbaseal.png`（.meta 照 `icon_taisuibomb` 換 guid）；道具 96／914 `IconPath` 改接。原圖 `TempImage/remake_Hanba/icon/hanbaseal_gpt.png`。
  ⑧ **玩家版＋夢境鎖旱魃**（同日作者：單道、沒那麼大＝沒裝須彌的狀態）：武器／道具 96「岩漿柱」（傷害 40、耗魔 10，比照太歲彈 93／夢境 94 約 1/3；icon 暫借焚獄炎杖）、配方 111（照 110 拿掉分裂／追蹤，判定半徑 0.405）、地刺表第 4 列（柱高 1.56、半寬 0.405＝專武一半，其他同第 3 列）。914 名稱與說明改成三道追蹤版。`DreamTutorialFlow.DebugForceBloodlineId` 202 → 12（測完改回 0）。
  ⑦ **內建分裂＋追蹤**（同日作者選）：配方 110 `SplitLv` 2（三道）、`SpreadSpacing` 40、`HomingLv` 2、`HomingRadius` 10（分散追蹤）。分裂／追蹤後的彎折路徑本來就會沿路種柱子（`BulletInstance.OnTrailPoint`），不用改程式。傷害沒動（一發最多三倍），待作者實機。
  ⑥ **畫法 v2**（同日作者：放進遊戲跟其他特效差很多 → 選方案一，保留程序化改畫法）：拿掉黑硬殼鋸齒邊 → 柔邊發光；柱身圓柱明暗＋往上流的塊狀熔岩；新增地面光暈照亮石板；岩漿池改透視橢圓＋暗紅浮板亮縫，冷卻成半透明焦土後淡掉（不留黑污漬）；崩塌改縮回地底。改 `DipanLavaPillar`／`DipanLavaPool`／`LavaPillarBurst`，預覽 `lava_preview_v2.py`。Roslyn 0 錯誤；shader 未離線編譯，待作者實機。
  ⑤ **實機第一輪**（同日作者截圖）：太大 → 柱高 4.68→3.12、半寬 1.21→0.81（縮 1/3），間隔、判定半徑跟著縮；第一根冒出要將近 0.9 秒（子彈速度 4、要先飛滿 3.06 的間隔）→ 速度與節奏恢復成最早版（子彈 6.9、鼓起 0.08／衝高 0.14／維持 0.30／崩塌 0.32），第一根約 0.38 秒。順手修兩個瑕疵：柱底水平直線 → 參差底緣；岩漿舌像平塗紙條 → 橫向明暗＋尾巴淡出。
  ④ **還沒做**：玩家弱化版（作者：專武感覺調好再做，只縮粗細高度）、須彌珠讓岩漿柱變粗、岩漿池要不要有傷害（未定）。

* [x] **旱魃重製①：基礎圖改 1024 規格＋三階特效「旱災」取代金色頭光（C# Roslyn 0 錯誤、shader 未編譯；第二版待實機）**（2026-12-18 作者：早期血統重製，第一個做旱魃；喜歡原設計、不重新設計）
  ① **基礎圖**：`ArtSource/Bloodlines/Jiangshi/Hanba.png` 原本是 500×500、腳貼畫布底、身高大規範三成 → `fit_sprite.py` 對齊成 1024（頭頂 175／腳底 863／腳中點 512），設計不動；原檔備份 `TempImage/remake_Hanba/backup/`。⚠ 像素比殭屍、毛殭粗一倍（從 500 放大），要不要請 GPT 照原設計重繪原生 1024 版，作者未定。
  ② **三階特效**：AI 提「腳下龜裂＋熱浪」「身上裂縫脈動＋火星」兩個方向，作者選**兩個合成一層、一直都在**；先做模擬 GIF（`tools/art/bloodline_Jiangshi/fx/drought_sim.py`，第一版焦土是硬圓盤＋胸口過曝，改成雜訊邊緣＋亮處少加），作者看過定案，走路留焦土。
  ③ **進遊戲**：新元件 `BloodlineDrought`＋三支 shader（焦土 `BloodlineDroughtGround`、熱浪 `BloodlineDroughtHaze`〔GrabPass，借女妖之嚎的寫法；⑤ 已拿掉〕、身上裂縫 `BloodlineCrackGlow`〔子物件抄宿主 sprite，「暗紅＋旁邊有灰白皮膚」才算裂縫，長袍紅邊不會亮〕）＋火星共用 `VfxEmbers`。表B 加第 45 欄 `DroughtStyle`（只有旱魃填 `Drought`），旱魃的 `HaloStyle`／`HaloColor` 清空。焦土 shader 用 `port_check.py` 逐行翻 numpy 對過模擬。見 BLOODLINE §5b〈`DroughtStyle`：旱災〉。
  ⑤ **實機後第二版**（同日作者看截圖）：整圈太下面 → 改問 `BlobShadow.TryGetGroundSpot`（兩腳中點；第一版用 `FeetWorldPos`＝前腳腳尖）＋`CenterLift` 0.05；**走路只有裂痕、站定 0.8 秒後才熱出金光**（金光只看目前腳下、足跡不發光；第一版金光跟著足跡反應慢）；**熱浪整個拿掉**（不明顯又吃效能，shader 已刪）；**焦土的火星也只在站定時冒**（身上的照常）；**裂痕調鬆**（作者嫌太密，四種比較後選 B：龜裂塊 0.0625 → 0.09、細裂紋強度 0.45 → 0.2、大小 0.45 → 0.5，細裂紋兩個數字改成 shader 屬性）。模擬加 `walkstop` 模式。仍是 C# 0 錯誤、shader 未編譯。
  ④ **專武**（焚天火雨 61）：查過現況（只有夢境版、沒有弱化版與測試號；素材庫隕石爆炸跟 shader 火畫風不一），作者說先等——同日改做岩漿柱，見上方旱魃重製②。

* [x] **燃燈記憶：非 16:9 畫面角色跟背景對不上 → 加一張跟 _stage 同座標的對位背景（⏳ 未編譯未實機）**（2026-12-17 作者：遊戲裡九尾的手離月亮很遠）
  原因：背景用 `AspectRatioFitter.EnvelopeParent` 鋪滿全螢幕（取長邊縮放），角色所在的 `_stage` 是短邊貼齊（`FitStage`）；畫面比 16:9 寬時兩者縮放不同（例：1855×924 背景 ×0.966、角色 ×0.855），背景上的月亮、狼牙、雪堆就跟角色錯開，所有靠背景對位的頁都受影響，預覽工具只出 1920×1080 所以看不出來。
  修法：鋪滿那張保留當補邊；新增 `BgStage`（跟 `_stage` 同尺寸、`FitStage` 同步縮放）放同一張背景，疊在鋪滿那張之上、壓暗層之下；交界用 `RectMask2D.softness` 柔邊（只淡多出來那一軸，16:9 時完全重疊不淡）。備份 `/tmp/BLMP5.bak`（裝置上）。

* [x] **燃燈記憶：1px 細線在小畫面會斷掉 → 自動補粗到至少 1 個螢幕像素（⏳ 未編譯未實機）**（2026-12-17 作者：名牌金線常缺一邊）
  原因：名牌金線、說明框、ESC 框、頁籤印章框、名牌吊繩都是 1 設計像素寬的 Image；畫面小於 1920×1080（Editor Game 視窗等）時 CanvasScaler＋`FitStage` 等比縮小，線寬不到 1 個螢幕像素，Unity 只替像素中心被蓋到的像素上色 ⇒ 依小數位置整段消失。
  修法：`Outline()` 改成實例方法並登記到 `_hairlines`；`Update()` 每幀量「每設計像素＝幾個螢幕像素」（`_stage.lossyScale ÷ rootCanvas.lossyScale × scaleFactor`），變了才把所有細線（含吊繩寬）重排成 `max(設計粗細, 1/ppu)`；頁籤重建時銷毀的框自動剔除。1920×1080 以上外觀不變。備份 `/tmp/BLMP4.bak`（裝置上）。

* [x] **燃燈記憶：寬螢幕外圈改模糊背景**（2026-12-19 作者回報夜鴉姑獲鳥那邊兩個太陽）：原因是背景兩層——鋪滿全螢幕那張放大過，畫面比 16:9 寬時靠邊的黑日在旁邊重複出現。新增 `tools/memory/make_bg_fill.py` 產生 14 張 `Backgrounds/<Key>_Fill.png`（模糊壓暗、含 meta），`BurningLampMemoryPanel.ApplyBackground` 外圈改讀 `_Fill`（沒有就退回原圖）。Python 模擬 21:9 驗證 14 頁外圈都沒有重複物件。⏳ 未編譯未實機

* [x] **燃燈記憶：英文版宣傳圖 14 張**（2026-12-18 作者）：`preview_layout.py --promo --lang en`——系列名橫排左上、名牌改橫式；英文名稱與英文版位置放 `tools/memory/promo_en.csv`（不動遊戲表）；14 張逐張看過並微調（殭屍、蟲族、青丘、夜鴉名牌，熾龍系列名改左下），輸出 `ArtSource/BurningLampMemory/Promo_EN/`。作者第二輪再調：天使系列名改左下、石像鬼／龍奴／獵魔人一階／慾奴名牌右移、鬼差名牌放頭上、酆都大帝與妲己左移、夜鴉門徒放左上（只改 promo_en.csv，中文版不受影響）；名牌擺放要點整理進 BURNING_LAMP_MEMORY.md〈7.6〉。英文名是 AI 擬的，作者可直接改 csv 重出。

* [x] **燃燈記憶：四頁名牌拉近角色＋重出宣傳圖**（2026-12-18 作者）：熾龍法夫納 1215,200→1410,180；暴食餓鬼 830,440→640,370、年 1730,330→1650,360；鬼母伊邪那美 1385,190→1455,200（離開金霞分界）；夜鴉姑獲鳥 1380,110→1395,180。只改 `MemoryLayoutTable.csv`；`Promo/` 與 ArtSource 這四個系列已重出。

* [x] **燃燈記憶：肉芝頁完成＋14 張宣傳圖＋接手指南（只動表、Resources、預覽工具與文件，未實機）**（2026-12-18）
  ① 肉芝：上古帝陵神道、太歲推開封印陵門復甦（門畫在第三階圖內、專用剪影只有太歲變黑）、一二階單膝跪迎；表驅動渲染與核可預覽逐像素相同，`export_artsource.py 20` 已匯出。
  ② `preview_layout.py --promo`：網站宣傳圖（只留背景＋三階＋名牌＋系列名，裁 1920×720），14 個血統輸出到 `ArtSource/BurningLampMemory/Promo/`。
  ③ BURNING_LAMP_MEMORY.md 新增〈7. 接手指南〉：流程、故事性版面、三階可重繪、這輪踩過的坑、完成後出宣傳圖。剩下血族、狂族、靈根、雲龍、機甲、女妖等作者重製角色後再做。

* [x] **燃燈記憶：夜鴉頁完成（扶桑神樹頂背景、三階專用圖＋暗紫灰剪影＋版型 `Nightcrowborn`；只動表與 Resources，未實機）**（2026-12-18）
  鏡頭在扶桑樹頂往外看黃昏雲海與黑日；三足金烏依戀撫樹、夜鴉門徒持劍守衛、姑獲鳥蹲枝遠眺。背景改了五輪（山丘感→拉高主幹與配色→粗化樹幹→黑日右移＋打開雲海→石裔配色版，作者最後選回黃昏版）。表驅動渲染與核可預覽逐像素相同；`export_artsource.py 19` 已匯出。女妖（18）作者要求先跳過。

* [x] **燃燈記憶：慾望頁完成（紅絲絨宮殿＋落地鏡背景、三階專用圖＋暗玫瑰紫剪影＋版型 `Succuborn`；只動表與 Resources，未實機）**（2026-12-18）
  一階慾奴站鏡前朝鏡面伸掌、二階魅魔是鏡中映像（`tools/memory/mirror_reflect.py` 新工具：鏡面色調＋反光＋橢圓裁切）、兩人隔鏡掌心相貼；三階色慾坐階梯頂端心形花窗前的玫瑰王座。作者要求兩人表情陶醉、慾奴／魅魔／鏡子縮小約 1/6 後定稿。表驅動渲染與核可預覽逐像素相同；`export_artsource.py 17` 已匯出。

* [x] **燃燈記憶：青丘頁改版（背景重畫＋三階新姿勢；只動表與 Resources，未實機）**（2026-12-17 作者）
  一二階坐在櫻花樹下石桌兩側下圍棋（石桌棋盤畫進背景）；妲己轉頭朝左、手掌平伸托月（背景月亮移到掌上）。表驅動渲染與核可預覽逐像素相同；`export_artsource.py 10` 已重新匯出；舊素材備份在 `TempImage/burning_lamp_memory/ui_art/qingqiu/old_backup/`。

* [x] **燃燈記憶：鬼母頁完成（三段繪卷背景＋三階專用圖＋暗紫剪影＋版型 `Yomiborn`；只動表與 Resources，未實機）**（2026-12-17）
  ① 作者定故事：鬼婆喪子→執念附人成鬼乩身被迫害人→成真正鬼婆磨刀→頓悟成萬物之母；三階是三段不同場景，背景做成江戶繪卷三段＋金霞分隔。
  ② 鬼乩身與一家三口分開畫後合成第一階一張；第一階專用剪影只把鬼乩身變剪影、一家人保持彩色。鬼婆用冷紫月光原版（不要血色）。伊邪那美坐椅抱嬰兒、信徒跪拜、白貓椅下。
  ③ 表驅動渲染與核可預覽逐像素相同；`export_artsource.py 16` 已匯出。

* [x] **燃燈記憶：預設全開（`BurningLampMemoryPanel.RevealAll = true`；⏳ 未編譯未實機）**（2026-12-17 作者）
  面板裡 7 處 `BloodlineMemoryRecords.HasBloodline` 改走 `Has(id)`＝`RevealAll || HasBloodline`：每個血統三階都當作取得過——不出剪影、二三階名字與詳細說明全顯示、副標顯示「已覺醒 3 / 3」、預設選中玩家目前的血統（沒有就第一個系列）。取得紀錄本身不動；改回 `false` 就恢復取得才揭露。

* [x] **燃燈記憶：獵魔人頁完成（三階專用圖＋冷鋼灰剪影＋版型 `Hunterborn`；只動表與 Resources，未實機）**（2026-12-17）
  ① 北境雪原血色極光：左廢教堂與墓園鐵門、右芬里爾巨狼屍骸。
  ② 作者指定構圖：獵魔人縮小在殘牆頂警戒；凡赫辛重畫成坐地單手舉杯飲酒、巨弩擱身旁，背景整張重畫在鐵門前加大雪堆讓他靠著（避免浮空）；維達爾抬腳踩狼下顎左側長牙。標題三字縮 fs125、副標移 y620。
  ③ 表驅動渲染與核可預覽逐像素相同；`export_artsource.py 15` 已匯出。

* [x] **燃燈記憶：古神頁完成（三階專用圖＋暗青綠剪影＋版型 `Eldritchborn`；只動表與 Resources，未實機）**（2026-12-17）
  ① 拉萊耶浮出暴風黑海：左海岬祭壇石圈、右遠方錯亂巨石古城。三張角色都帶粉紫觸手 ⇒ 全部綠底去背。
  ② 作者改構圖（SVG 對過）：深淵狂徒改成從海中升起的假神（腰部以上、下緣程式淡出入海），俯視接受狂眷朝拜；克蘇魯縮小、全身站在古城高處當「真正的藏鏡人」（壓暗加青霧只留眼睛發光，翻轉看向狂眷）；狂眷縮 1/4；深淵狂徒名牌移到他圖的左上角。
  ③ 已用 `export_artsource.py 14` 整理進 `ArtSource/BurningLampMemory/14_Eldritchborn/`。
* [x] **燃燈記憶：暴食頁完成（三階專用圖＋暗青銅剪影＋版型 `Gluttonborn`；只動表與 Resources，未實機）**（2026-12-17）
  ① 被吃光的上古祭殿：左朱漆長供桌、中巨大饕餮紋青銅鼎、右坍塌村門與紅春聯；餓鬼供桌上扒食、饕餮盤坐鼎口拎青銅爵，作者第一眼就過。
  ② 年改最多：人立撲擊版「身體太小、姿勢不知道在幹嘛」⇒ 作者指定席地捧酒桶灌酒；GPT 先畫成單手舉桶（另一手不見）＋自己加桌子 ⇒ 新對話整張重畫、雙手抓桶、不畫桌；最後水平翻轉讓酒桶朝鼎那側倒。年放大到 410，饕餮／餓鬼照作者縮 1/5。
  ③ 定稿已用 `export_artsource.py 12` 整理進 `ArtSource/BurningLampMemory/12_Gluttonborn/`。
* [x] **燃燈記憶：天使頁完成（三階專用圖＋暗灰紫剪影＋版型 `Angelborn`）＋直排名字背板＋選中描邊＋ArtSource 整理（`BurningLampMemoryPanel.cs`、新 shader，未實機、未經 Unity 編譯）**（2026-12-17）
  ① 天穹撕裂：右天堂白玉天門、左深紅裂隙斷岩、中間雲海；神諭者天門前祈禱、天使雲海懸停朝左伸掌禁行、路西法斷岩上背對天門抱胸冷笑。天使第一版朝右 ⇒ 作者：要朝左（禦敵方向），原圖直接翻轉。
  ② 路西法來回最多：姿勢（背對天門＋只轉頭看鏡頭、眼睛瞄天門）用 SVG 對了三次才對上；在原對話改表情後脖子比例怪 ⇒ 整張開新對話重畫；新版兩組翅膀疊在同一側 ⇒ 改 V 字分開、一側黑一側白。最後五版裡只有 C 對（另兩版一個面向城門、一個少一對翅膀），作者指定用 C。也從 620 縮到 520。
  ③ 名字背板：白字常被背景吃掉 ⇒ 每個直排名字後面墊深墨紫籤牌＋金框＋上下菱形吊飾，選中那階金色加亮；程式畫、所有系列共用，預覽工具同步。⚠ 本機沒 Unity 編譯器，交檔前只做人工自檢，進 Unity 先看 Console。
  ④ 選中角色淡金描邊（作者提議、看過預覽點頭）：新 shader `Resources/Shaders/UISolidFill.shader`＋立繪後面 20 份單色偏移複本；預覽工具同步。也試過名字全改金字 ⇒ 作者：選中本來就是金字，維持白字。
  ⑤ 新增 `ArtSource/BurningLampMemory/`：`tools/memory/export_artsource.py` 一鍵把各血統頁定稿圖＋整頁預覽＋NOTES.md 整理進去，已補齊 7 個完成的系列（作者：邊做邊整理）。
* [x] **燃燈記憶：萬魂頁完成（三階專用圖＋墨藍剪影＋版型 `Soulborn`；只動表與 Resources，未實機）**（2026-12-17）
  ① 陰間永夜（奈何橋＋彼岸花＋酆都城門），三階排成一齣戲：鬼差押三冤魂過橋往城門走 → 鍾馗橋頭佇刀監視 → 酆都大帝城門前迎接。全是作者逐張指定的：鬼差原本往左走（作者：應該往城門走、後面跟幾個冤魂）、鍾馗原本舉刀斬鬼（作者：頭朝奈何橋雙手佇刀、像在監視押解；再退到「萬魂」旁）、大帝原本張臂（作者：巨大鬼手是最重要特徵，擺熾龍三階那種托物手勢）。
  ② 鬼差腳落在橋外 ⇒ 作者建議沿欄杆裁掉腳；照背景量的欄杆頂緣曲線把圖下緣挖透明，版型數字依新可見範圍重算。
  ③ 大帝鬼火：洋紅底去背把淡紫漩渦挖光 ⇒ 請 GPT 同圖改綠底、自寫綠幕去背；作者再嫌「一團氣功球太大」⇒ 先用 SVG 模擬「幾縷魂魄」、草稿轉 PNG 當形狀參考，一次畫中。之後作者發現綠底重畫的大帝比另兩張鮮豔很多（飽和度 0.45 vs 0.22/0.36）⇒ 降飽和兩輪定在 0.26。
  ④ 送預覽換過一次同名檔，作者看到的是 App 快取的舊縮圖 ⇒ 之後每版用新檔名（`9_v3`…`9_v9`）。
* [x] **燃燈記憶：蟲族頁完成（三階專用圖＋暗紫黑剪影＋版型 `Swarmborn`；只動表與 Resources，未實機）**（2026-12-17）
  ① 主題「從被寄生的人到統御蟲群的皇」：第一個戶外城市場景（蟲群吞沒的廢墟、黃綠天空）；三階＝坐（蟲皇連骨王座畫在同一張圖）／撲（獵殺者半空）／站（寄生體彎腰抓頭）。
  ② 王座第一版坐在巢塔平台上——作者「不霸氣、像坐在不高的地方，底座做成石爪往上聳立」⇒ AI 用 SVG 拉兩版構圖草稿跟作者確認（王座在爪籠橢圓中間、爪尖快碰到畫面頂、整個爪區放大）→ 草稿轉灰階 PNG 跟原背景一起丟給 GPT，岩石／蟲甲各畫一版，作者選蟲甲；王座再縮到 H250，寬度不超過台面（作者：座位比基座大像要掉下去）。
  ③ 去背：獵殺者的紫色發光囊泡跟洋紅底色太近，`clean_magenta.py --strong-only` 會挖成透明洞（強洋紅 5017 px）⇒ 改成只清透明區往內 6px 邊緣帶的強洋紅（MaxFilter 13 擴張透明遮罩），囊泡完整保留。
* [x] **燃燈記憶：熾龍頁完成（三階專用圖＋暗紅黑剪影＋版型 `Blazeborn`；只動表與 Resources，未實機）**（2026-12-17）
  ① 主題「從鎖鏈下的奴隸到啃食世界樹的龍」：地底熔岩龍穴（左世界樹焦根高台＋熔岩瀑布、中斷鎖樁＋垂鏈、右金山寶藏＝法夫納守財）。**排法換成大的在兩側、一階在正中**（前三頁都是由左到右變大）。
  ② 法夫納改了三次：蹲伏（作者：跟一階動作太像）→ 正面咆哮（作者：不好看，不一定要正面，只要不蹲）→ 同時出「斜躺金山」「站立舉王冠」兩案，作者選站立；GPT 畫成朝右，直接左右翻轉朝左（沒重畫）。
  ③ 尼德霍格作者指定新姿勢：站姿、右手舉到胸前掌心朝上托一團火（作者附公仔圖當姿勢參考，只用文字描述給 GPT、沒上傳）；GPT 把手舉得偏高（火在肩旁），作者看過說就用這版。
* [x] **燃燈記憶：土裔頁完成（三階專用圖＋暖岩灰剪影＋版型 `Gaiaborn`；只動表與 Resources，未實機）**（2026-12-17，作者：一樣考慮血統特色、先給示意圖）
  ① 主題「從一塊石頭長成一座山」：第一版黃昏石峽谷（裂縫發青光、浮石）——作者「荒野太荒涼，要漂亮的山脈、森林、瀑布、綠意盎然」⇒ 請 GPT 照同構圖（石柱／岩台／右側遠山三個落腳點不動）重畫成翠綠山林瀑布。
  ② 山嶽巨人第一版是側身邁步全身——作者「做得更龐大，在正中間宛若一個山脈，改正面、上半身 3/4，比較有壓迫感」⇒ 重畫正面上半身（肩上長樹、肩頭小瀑布），H820、下緣壓到畫面底；泰坦右移 100 讓位。作者另外指定**石像鬼的蹲姿要保留**（沒動）。
  ③ 背景天空太亮、右上頁籤字看不清 ⇒ 只在這張背景圖頂端 170px 疊深色漸層（作者沒選方案，採影響最小的做法，不改程式）。
* [x] **燃燈記憶：青丘、殭屍兩頁完成（專用圖＋專用剪影＋專屬版型；Roslyn 0 錯誤、未實機）**（2026-12-17，作者：每一階都重畫 UI 專用素材，這個介面的重點是好看）
  ① **青丘**：第一版九尾剪影擋住背景月亮；我先把九尾移到月下、說明框縮半——作者「太醜，三階最遠最大象徵強大，要移的是月亮」⇒ 請 GPT 拿原背景把月亮移到右上、平台抬到中段；三階重畫畫冊風全身圖、剪影改專用圖（`tools/memory/make_silhouette.py`，同畫布，面板用原圖量位置換圖不跳）。表新增 `Stage1~3Art`／`Stage1~3Silhouette` 欄。
  ② **殭屍**：第一版照青丘套「左樹右月」被退（「考量血統特性、換主體背景和擺設、三階不用都這樣站」）⇒ 義莊內部、後牆破口透出焦土烈日（旱魃＝大旱），旱魃破口背光走來、殭屍半空跳、毛殭蹲棺材上；新版型 `Jiangshi`。
  ③ 預覽工具加 `--bg/--art/--sil` 覆寫（示意圖階段不寫表）；名字標籤加暗色陰影（面板 `Shadow`、預覽同步）。
* [x] **燃燈記憶：外殼（血統頁）＋帳號層紀錄＋版型表＋預覽工具（Roslyn 5 組件 0 錯誤、未實機；`develop`、未 commit）**（2026-12-16～17，作者交辦：讓玩家回顧血統與劇本的畫冊風介面，見 [BURNING_LAMP_MEMORY.md](BURNING_LAMP_MEMORY.md)）
  ① **設計走了好幾輪才定**：GPT 書本彈窗三版（太像一般遊戲選單、不是全版）→ 四種配色全版（「都不太喜歡」，問出來是「沒有畫冊感」，方向改「山海經博物誌／隨血統變色」）→ **B＝畫冊、配色隨血統變**作者選定。劇本頁我一開始憑空發明了「章」，作者指正「劇本沒有章的概念，你有先翻劇本嗎」——**做劇本相關設計前一定先讀劇本本身**（紅嫁衣的地圖／DramaTable、血狂之爭 SCRIPT.md）。之後作者改口「先做血統，一次一種，外殼先」，並提議**設計稿用 SVG 自己抓、過了再讓 GPT 填內容**：SVG v1（框分段）→ v2（全版文字浮在畫上，作者嫌說明框太小）→ v3（v1 的框＋v2 的全版）→ v4（＋GPT 只畫背景板）定稿。通則：**版位用 SVG／程式畫，GPT 只畫插畫**，版面才控制得住、也能直接換算成程式座標。
  ② **版型讀表**：作者說每個血統版型可能不同（說明框可能在右邊、直的），但元素固定（名稱、說明、數值、背景、三階立繪），而且他不自己調、用講的 ⇒ `MemoryLayoutTable.csv`（1920×1080 左上原點，跟 SVG 一樣）＋`MemoryBloodlineTable.csv`（系列→版型／背景／漸層色／剪影色），**預覽工具 `tools/memory/preview_layout.py` 讀同一份表**直接出圖，改版型不用進 Unity。立繪以「看得見的身體」對位（`IconFit.ContentPx`）。
  ③ **紀錄跟帳號走**：`saves/memory.json`（`BloodlineMemoryRecords`），唯一寫入點 `TryDrink` 成功；檔案不存在時從各角色本世血統補一次。作弊變身、夢境覆寫不算。
  ④ **升階藥劑不再洩漏下一階名字**：語言表 2008／2012＋程式 fallback 改成「下一階」。
  ⑤ 語言表 14001–14017 介面字串＋各血統 120 條占位（14100＋系列×10＋k）；熱鍵 J（沒人用）；兩張表已在 MainScene 的 GachaTableProvider 接好（直接改場景檔）；青丘背景 `Resources/UI/BurningLampMemory/Backgrounds/Qingqiuborn.png`（GPT 把參考圖的翻頁箭頭畫在樹幹上，手動修掉）。
  ⑥ 編譯：`TempImage/_compile_check/build_net8.sh`（容器 apt 裝 dotnet-sdk-8.0、用 net8 參考包取代 mono；Ballistics → DipanVfx → 主遊戲有／無 UNITY_EDITOR → Editor 全 0 錯誤）。
* [x] **太歲走路比站著大 ⇒ 表B 新欄 `WalkScale`（Roslyn 7 組件 0 錯誤、未實機）**（2026-12-16 晚，作者：walk 好像比 idle 大不少）：`seq_measure.py` 量到原圖身高幾乎一樣（中位 142／140），但 walk 側身、肉鞭收在背後，√面積 77 對 idle 90 ⇒ 體積正規化把 walk 放大 1.075 倍、顯示高 1.09 倍（對照圖 `TempImage/bloodline_Fleshborn/weapon/taisui_idle_walk_cmp.jpg`）。跟維達爾攻擊（PROBLEMS G29）同一種坑，縮圖檔沒用；作者問要重出序列圖還是程式修，AI 建議程式修（重出只要還是側身收肉鞭就照樣被放大），作者同意。表B 第 44 欄 `WalkScale`（`BloodlineTable.WalkScaleOf`，`PlayerAnimator.ResolveTiles` 在正規化後乘），只有 202 填 **0.92**，其他列沒補值。見 BLOODLINE〈`WalkScale`〉。
* [x] **太歲彈夢境版加強**（2026-12-16 晚，作者）：威力 ×2＝武器 94／913 `Damage` 40→**80**（碰撞 80、結束爆炸 ×3＝240）；冷卻＝配方 109 `FireInterval` 1→**0.5** 秒。
* [x] **太歲彈：沉重感、塵土、爆炸縮小（⏳ Roslyn 7 組件 0 錯誤、未實機）**（2026-12-16，作者：滾動沒有沉重感、慢一點；後面加塵土（shader）；爆炸特效太大，跟球差不多大、實際範圍＝球的 1.1 倍）：
  ① **慢下來**：夢境 109 速度 9→**6**、玩家 108 速度 11→**7**（飛行 1.1→1.7 秒，射程維持約 12）；滾動轉速跟速度連動。
  ② **碰撞半徑對齊畫出來的球**：量到 `PlayerScale` 是固定 0.8（不是血統體型），球半徑＝圖 0.248×`BulletScale`×0.8 ⇒ 夢境 1.19、玩家 0.71；碰撞 1.8→**1.2**、0.84→**0.7**（之前碰撞比畫面上的球大一圈）。
  ③ **爆炸＝球半徑 ×1.1**：`AreaRadius` 兩把都 **0.218**（×BulletScale 6／3.6＝1.31／0.79）。爆裂特效重烘第二版（球佔 512 畫布的 380、肉塊只噴出球外一點點；`bake_burst_v2.py`，沿用第一版 .meta；第一版備份 `weapon/backup_burst_v1/`），VfxTable 64 Scale 0.43→**0.48**（特效裡的球＝實際的球）。
  ④ **塵土**：不寫新 shader，用 ExplosionTable 的煙層（火球 0 團、白光／衝擊環／火星都關）＝第 5 列「太歲彈滾動塵土」；武器表新欄 `TrailBurstID`（沿 `TrailStep` 噴 ExplosionTable）＝5，配方 `TrailStep` 0.7／0.45；FleshBall 時從球的後下方冒、大小跟球，`VfxManager.SpawnExplosion` 加帶排序的多載讓塵土依 Y 排序。編譯時抓到一個自己改壞的字串引號（`WeaponModeSpec` TrailStep 說明），已修。
* [x] **太歲彈夢境版轉彎放緩**（2026-12-16，作者：路徑很怪，要像受磁力吸引的大鐵球，朝目標靠近但不會直接轉彎；**速度不變、不要加速度**）：配方 109 `HomingLv` 7→**2**（每秒 240°→90°）。轉彎半徑＝速度÷角速度：速度 9 時約 2.1 格 → 5.7 格（越撞越快到 18 時約 11.5 格）。AI 一度提議改成「加速度式磁力」（速度會變、衝過頭再甩回來），作者否決，沒有加進專案。另修「亂滾」的外觀成因：`FleshBallVisual` 的滾動方向原本只看水平速度正負號，轉彎時 v.x 在 0 附近來回跳 ⇒ 順／逆時針每幀瞬間翻轉；改成依水平分量平滑過渡（水平佔速度 35% 以上轉滿、接近垂直時平滑降到 0 再反向）。Roslyn 7 組件 0 錯誤。
* [x] **太歲彈夢境版爆炸放大＋新手夢境鎖定太歲**（2026-12-16，作者）：配方 109 `AreaRadius` 0.42→**1.25**（×`BulletScale` 6＝半徑 7.5，跟球一樣是原本的 3 倍；爆裂特效大小跟半徑連動）。`DreamTutorialFlow.DebugForceBloodlineId` 192（三足金烏）→ **202（太歲）**，⚠ 測完要改回 0。
* [x] **太歲彈調整（作者實機後）**（2026-12-16）：① 沿路血漬不要了 ⇒ 武器 93／94／913 `TrailEffectID`、配方 108／109 `TrailStep` 清空，VfxTable 65 整列拿掉，素材搬到 `TempImage/bloodline_Fleshborn/weapon/removed_stain_20261216/`（程式裡「血漬落在球底、隨機轉角」那段留著，沒填 TrailEffectID 就不會跑）。② 球放大：玩家版一倍（`BulletScale` 1.8→3.6）、夢境版兩倍（2→6）；碰撞半徑同倍數（0.42→0.84、0.6→1.8）；爆炸半徑維持原本的世界大小（`AreaRadius` 0.85→0.425、1.25→0.42，乘 `BulletScale` 後仍是 1.5／2.5）。③ 作者「給得了 93、找不到 94」：作弊面板給的是 ItemTable 的武器道具，夢境武器本來就沒有道具列（同 92、90），測夢境版用 913。
* [x] **太歲彈：太歲專武（夢境 94／玩家 93／測試 913）（⏳ Roslyn 7 組件 0 錯誤〔主遊戲有／無 UNITY_EDITOR〕、未實機；`develop`、未 commit）**（2026-12-16，作者給肉球圖；見 [BLOODLINE.md](BLOODLINE.md) §5d、[RECIPE_DESCRIBE.md](RECIPE_DESCRIBE.md)〈Normal〉）
  ① **作者要的**：夢境版放出肉球在畫面裡追怪滾動，碰到障礙物或怪就反彈、彈完繼續追，結束時爆炸；碰撞有傷害、爆炸範圍傷害很可觀；重點是滾動的速度感、威力感跟最後的爆裂（爆炸用蟄伏解除的爆開）。玩家版＝直線、碰到就爆。作者拍板：1 秒一顆可同時多顆、同一隻怪 0.3 秒冷卻、玩家版撞牆也爆、icon 重畫、速度感全做＋GPT 畫血痕。
  ② **不開新模式**：一般子彈原本就有追蹤、反彈；補的都是通用欄位——彈道套件 `BounceTarget=All`（牆與怪都彈）、`RehitInterval`（同目標再次受傷間隔；原本一顆子彈對同一隻一輩子只打一次）、`BounceAccel`（每彈一次加速，上限 2 倍）、`BulletInstance.OnBounced`／`OnBulletEnded`（**結束通知要在 `BallisticsEngine.Spawn` 裡就掛**：出生就貼著目標的子彈在 Spawn 裡面就結束了）；主遊戲 `AreaRadius`＋`BlastDamageMul` 對 Normal 開放＝結束爆炸（`PlayerController.HandleBulletEnded`），武器表 `BlastEffectID`、`BulletStyle`。開放前確認過既有一般子彈配方沒有人填 `AreaRadius`（原本對 Normal 無效、不讀）。
  ③ **外觀** `FleshBallVisual`（`BulletStyle=FleshBall`）：從腳邊出發、轉速＝速度÷半徑的滾動、`Afterimage` 殘影（越快越密）、撞擊沿法線壓扁＋撞怪 `HitStop`（全域限頻）、結束爆炸較長的定格、自畫柔邊影子、依球底 Y 排序（一般子彈固定 22000）。物件拆成「本體 → Squash → Ball」：壓扁沿世界方向、滾動另外轉。
  ④ **素材**：子彈 `Weapon/single/weapon_taisuibomb`（作者的肉球圖黑底去背）；icon `icon_taisuibomb`（GPT，附夜鴉風暴等三張 icon＋肉球圖，一次過）；爆裂 VfxTable 64 `VfxEffects/TaisuiBurst` 12 張（蟄伏爆開的做法用肉球圖在 512 畫布置中重烘＋衝擊環）；沿路血漬 VfxTable 65 `VfxEffects/TaisuiStain` 10 張（GPT：原句連兩次失敗、第三次回違反暴力政策 ⇒ 作者同意改寫成「暗紅魔物黏液污漬」一次過，見 CHATGPT_IMAGE_WORKFLOW §7.15；排序 8＝角色腳下；程式讓血漬落在球底、隨機轉角度）。`.meta` 照既有同類檔換 guid。烘焙腳本 `TempImage/bloodline_Fleshborn/weapon/bake_assets.py`。
  ⑤ **資料**：配方 108（正式：直線、速度 11、飛 1.1 秒、爆炸 0.85×1.8＝半徑 1.5、×2）／109（夢境：1 秒一顆、速度 9、追蹤 7、牆與怪都彈 50 次、加速 1.08、再擊間隔 0.3、5 秒、爆炸 1.25×2＝半徑 2.5、×3）；武器 93 太歲彈（30、耗魔 10、大小 1.8）／94 太歲彈(夢境)（40、耗魔 0、大小 2）／913 測試；道具 93／913；表B 202 `DreamWeaponId` 79 → **94**。配方表頭加 3 欄、武器表頭加 2 欄，既有列沒補值。
  ⑥ **編譯**：`TempImage/_compile_check/build.sh`（雲端容器 apt 裝 .NET 8＋mono，Roslyn 依序編 Ballistics → DipanVfx → 主遊戲〔有／無 UNITY_EDITOR〕→ 主遊戲 Editor → 地圖編輯器〔＋Editor〕；故意塞錯誤確認會報錯）。上一輪的蟄伏程式也一起編過、0 錯誤。
* [x] **太歲蟄伏：站 5 秒縮成肉球（⏳ Roslyn 0 錯誤〔同日太歲彈時補編〕、未實機；`develop`、未 commit）**（2026-12-16，作者給 AutoSprite 合圖 `Downloads/Taisui-iso_custom_trans_right.png`〔肉鞭包住自己〕＋`Downloads/The flesh ball-spritesheet.png`〔肉球蠕動〕，複本 `TempImage/bloodline_Fleshborn/trans/raw/`；規則見 [BLOODLINE.md](BLOODLINE.md)〈蟄伏〉）
  ① **為什麼難**：兩張合圖各自生成——變身圖的角色在畫格裡是 idle 的 1.43 倍、後半段整個人往上飄 14px（腳底 224→204）、最後是「坐在露出的腳上的暗色線團」；肉球圖是另一顆「淺色網紋包紅肉的正圓球」、塞滿畫格（要縮 0.2 倍）。直接接會跳。
  ② **轉場選型**：先試淡入淡出（中段兩層疊影）、收縮＋溶解；再做 7 種預覽（漩渦／網紋生長／方格翻面／肉塊重組／噪點扭曲／紅光血霧／漩渦＋紅光，`trans/fx/preview_all.gif`）——作者選 **1 漩渦**：線團越扭越緊、最糊時換圖、同方向繼續轉鬆開成肉球的螺旋紋（肉球本身是螺旋紋，接得上）。全部**離線烘成圖**，程式不需要轉場 shader。
  ③ **圖**（`SequenceImage/Fleshborn/Taisui/`，全部對齊 idle 第 1 幀的 256 畫布）：`dormant_in` 37 張（變身 25〔逐格拉回地面線；前 5 格與 idle 第 1 格線性混合〕＋漩渦 12）、`dormant_loop` 25 張（首尾幾乎相同、直接循環；換圖時下沉 10px 貼地）、`dormant_burst` 10 張（肉球沿 voronoi 裂成肉塊往外噴＋紅霧＋開頭一閃）。`ShadowAnchorTable` 加 `dormant_loop` 一列（auto 8.5／64.2／85）。
  ⑤ **同日修「瞬間縮小」**（作者回報：站 5 秒後一開始像縮了一下）：變身圖人比 idle 瘦，原本按可見框高度縮 0.350 ⇒ 改身體比對 **0.358**（左移 2px）；開頭過渡原本插 3 格「疊上去」的交叉（剪影是聯集、比 idle 胖，接回純變身圖面積少 14%）⇒ 改成線性混合、攤在變身前 5 格、不插格（40 → 37 張；多的 3 張與舊版整套備份在 `TempImage/bloodline_Fleshborn/backup_dormant_v1_20261216/`）。肉球、漩渦、爆開照新比例重烘，影子 `dormant_loop` 改 6.5／65.2／87。見 PROBLEMS **G32**。
  ④ **程式**：`PlayerAnimator` 加 `State.Dormant`（預約→等 idle 回第 1 張→`dormant_in`→`dormant_loop`；走路／攻擊／死亡立刻解除並噴爆開；表演／預覽／換血統靜默解除；影子 idle↔肉球漸變）；`PlayerSpriteLibrary.PivotStateOf`（蟄伏三組 pivot 跟 idle，否則體型 1.56 時肉球錯位）＋預熱名單；新元件 `PlayerDormantBurst`（獨立物件播爆開）；`PlayerController.DormantIdleSeconds`＝5 與計時（只在一般操作路徑計時；過場／主角被藏起來靜默解除）。
* [x] **太歲 `BodyScale` 1.3 → 1.56**（2026-12-16，作者：放大 1.2 倍）：表B 202；角色高度對照表重跑（`lineup_07`）。
* [x] **太歲正式序列圖補齊 idle／attack／dead（⏳ 未實機；`develop`、未 commit）**（2026-12-16，作者重新下載三張合圖，複本 `TempImage/bloodline_Fleshborn/seq2/src/`；walk 與上一輪同檔）：idle 256 格 25 張（首尾差 1.4 倍平常幀差）、attack／dead 512 格縮 256。**攻擊**由正面轉側身出拳（AutoSprite 畫成拳擊、六條肉鞭沒有抽擊），11 張起定格 ⇒ 留 1～14（砍 15～25 到 `seq/backup_attack_cut_20261216/Taisui/`），表B 202 出手幀 1 → **11**。**dead** 第一幀比 idle 大 1.11 倍（512 格縮下來的比例不同）⇒ `fix_dead_scale.py` 縮 0.90 對齊（原圖備份 `seq2/backup_dead_before_scale/`）。影子 3 列重算（auto）。克蘇魯暫代圖搬到 `backup_placeholder_seq_20261216/Taisui/`。角色高度對照表重跑。**肉芝系列序列圖至此全部是正式圖。**
* [x] **肉芝血統正式序列圖接上：肉芝人、視肉全套＋太歲 walk（⏳ 未實機；`develop`、未 commit）**（2026-12-16，作者 AutoSprite 合圖 9 張在「下載」資料夾，複本 `TempImage/bloodline_Fleshborn/seq/src/`；**太歲只給了 walk**，idle／attack／dead 仍是克蘇魯暫代）
  ① **切割**：`split_sheet.py` 跨線率全 0%；肉芝人四組與視肉 idle／walk 是 256 格，視肉 attack／dead 與太歲 walk 是 512 格 → `seq_down_sheet.py` 統一縮 256。肉芝人 idle 22／walk 21／attack 25／dead 25，視肉 21／25／25／25，太歲 walk 25。沒有畫進圖的特效。循環首尾差：肉芝人 idle 0.9、walk 1.2，視肉 idle **1.8**（略跳，實機看）、walk 0.9，太歲 walk 0.8 倍平常幀差。
  ② **攻擊**：肉芝人揮了兩拳 ⇒ 只留第一拳 1～10（5～8 打出、10 回架式），出手幀 **5**；視肉 4～9 前衝重拳、第 10 張回架式、11～25 定格 ⇒ 留 1～10，出手幀 **6**（上半身右緣最遠）。砍掉的在 `seq/backup_attack_cut_20261216/`；表B 200／201 `AttackReleaseFrame` 9／4 → 5／6。
  ③ **大小**：`seq_measure.py` walk／attack 0.97～1.06 倍 idle ⇒ 不填 `AttackScale`。
  ④ **影子**：`ShadowAnchorTable` 9 列重算；肉芝人 idle／walk 手填（長袍垂到靴邊、往後飄，auto 被拉偏）、視肉 attack Y 手填 76（弓步）。暫代圖整批搬到 `TempImage/bloodline_Fleshborn/backup_placeholder_seq_20261216/`（連接資料夾不能刪檔）。角色高度對照表重跑（`lineup_07`）。
* [x] **新血統：肉芝 Fleshborn（肉芝人 → 視肉 → 太歲）接進遊戲（⏳ 未實機；`develop`、未 commit；程式沒改；序列圖暫代）**（2026-12-15，作者自畫三張示意圖＋GPT 概述 `TempImage/bloodline_Fleshborn/ref/gpt_overview_20261215.md`；三階特效與專屬武器先不做；見 [BLOODLINE.md](BLOODLINE.md) §8〈肉芝系列〉）
  ① **角色圖**（作者審過「都挺好的」）→ `ArtSource/Bloodlines/Fleshborn/{Fleshling,Shirou,Taisui}.png`：一階＝主角臉＋層疊赤靈芝肩臂＋敞胸破白袍（袍尾照示意圖垂到靴子、低於 780，作者同意）；二階＝斗笠菌冠＋銀白菌斑＋黑褐菌肉，**沒有觸手**（示意圖的觸手是錯的）；三階＝東方帥臉、黑髮帶白、紅肉束＋象牙筋膜、背後六條鐮刀肉鞭（收攏往上後彎）。二階第一版 GPT 畫成 3D 渲染質感，同對話要求「只換成 2D 手繪」一次就好。
  ② **立繪 18 張＋成品瓶**（4 分頁並行，約 20 次額度、擋圖 0）：一、二階窄版洋紅底，**三階寬版灰底**（概述寫寬體型＋六條肉鞭）；`fit_talk_portrait.py`（太歲 `--wide --top 100`：最高點是肉鞭尖，頭約落在 176）；視肉 angry 畫大約 6%，`scale_diff.py 0.94` 後再排。`check_bloodline_portraits.py` 三階 FAIL 0（WARN：大動作表情頂差、太歲 angry 肉鞭尖高過作者螢幕頂、轉換面板頭部右緣＝菌冠／肉鞭，臉都在窗內）。成品瓶 `bloodline_Fleshborn.png`（暗肉紅液＋浮靈芝、靈芝＋六道肉束紋章、靈芝瓶塞；`.meta` 照夜鴉瓶換 guid）。
  ③ **資料（只新增列）**：表A 20（`DreamDramaId` 110）、表B 200～202（`BodyScale` 1／1.2／1.3 先填、五屬性佔位、`WalkSpeed` 留空；`AttackReleaseFrame` 照暫代來源 9／4／1；202 `DreamWeaponId` 暫借 **79 饕餮印**）、ItemTable 3200～3202（TipStats／TipLore 照 GPT 概述）、BaseBloodRoll 3200、DramaTable 110／DramaTalkTable 302（TalkGroup 107）／LanguageTable 1024（「在夢中，我即太歲，血肉不滅，`\n`天地亦不能葬我」，英文 AI 譯）。
  ④ **暫代序列圖**（只複製 png、不帶 .meta）：肉芝人 ← 夜鴉門徒、視肉 ← 饕餮、太歲 ← 克蘇魯；`ShadowAnchorTable` 12 列照抄來源。角色高度對照表重跑（`lineup_07`，序列圖是暫代所以大小沒有參考價值）。
  <br>**作者要做的**：見 TODO〈肉芝血統〉。
* [x] **三足金烏換 walk**（2026-12-15，作者給 `Downloads/ThreeLeggedGoldenCrow2-iso_walk_right-trimmed (1).png`，複本 `TempImage/bloodline_Nightcrowborn/seq3/src/`）：切割 0% 跨線、512 縮 256 → 23 張（原 12）；首尾差 1.2 倍平常幀差；大小 0.987 倍 idle；影子 walk 手填 X −1／Y 66（auto −7 被後飄袍子拉偏）。舊 12 張連 .meta 搬到 `backup_seq_s3_walk12_20261215/`。
* [x] **三足金烏換新臉序列圖（⏳ 未實機）**（2026-12-14 晚，作者用新一般圖重跑 AutoSprite；合圖 `Downloads/ThreeLeggedGoldenCrow2-*`，複本 `TempImage/bloodline_Nightcrowborn/seq2/src/`）
  ① 切割 0% 跨線、512 縮 256（`seq_down_sheet.py`）：idle 23、walk 12（trimmed）、attack 25→20、dead 25。這版 idle／walk／attack 是**側身向右**（舊版 3/4 正面），dead 正面倒下。沒有畫進圖的特效；idle 首尾差 1.4 倍平常幀差、walk 0.9。
  ② **攻擊**：9～14 手臂往前伸到水平 → 15～17 抬手掌心朝前推出 → 停在高處；砍 21～25 定格（`seq2/backup_attack_cut_20261214/`），表B 192 `AttackReleaseFrame` 10 → **17**。attack 這組 AutoSprite 畫大 1.19 倍、腳底較低，`seq_measure` 體積比 1.000（遊戲自動正規化）⇒ 不填 `AttackScale`。
  ③ **影子** 4 列重算；idle X 手填 −1（auto 11.2 被後飄長髮拉偏，踩地 −2.5），其餘 auto。
  ④ 舊序列圖（含 .meta）整批搬到 `TempImage/bloodline_Nightcrowborn/backup_seq_s3_v1_20261214/`（連接資料夾不能刪檔，用搬的）。
* [x] **三足金烏換新臉：一般圖＋六張立繪重畫**（2026-12-14 晚，作者：「三足金烏的臉真的不吸引人」；作者給兩張黑底圖：新一般圖（全身）、新臉特寫）
  ① **一般圖**：`cutout_black.py` 門檻 4 → `holes_black.py`（Mac 沒 scipy，在雲端跑）→ `fit_sprite.py --top 100`（最高 101、腳底 864、腳中點 512）→ 覆蓋 `ArtSource/Bloodlines/Nightcrowborn/ThreeLeggedGoldenCrow.png`；舊檔 `TempImage/bloodline_Nightcrowborn/backup_sprite_s3_20261214/`、作者原圖 `ref/S3_author_v2_*`。⚠ 序列圖還是舊臉的 AutoSprite（要換再請作者重做）。
  ② **立繪**：新 ChatGPT 對話附三張（舊 normal＝只取構圖／大小／畫風、新臉特寫＝臉與神冠、新一般圖＝站姿）先畫新 normal，再用 §8.2 那句一次出五張表情（共 2 次額度）。中途作者澄清：**手可以畫**（上次只是 angry 畫錯）⇒ prompt 改成「有手勢就要畫對：掌心方向、五指、解剖」。`grab_emo.sh` → `fit_talk_portrait.py --tall --top 100`（六張頂端 100～102，不必另外縮放）→ `check_bloodline_portraits.py` FAIL 0（WARN 同前：神冠尖）。六張舊圖（含稍早重產的 angry／hurt）備份 `backup_talk_s3_v1face_20261214/`。
* [x] **夜鴉風暴：畫面上半部打不到怪（DipanVfx／主遊戲／地圖編輯器 Roslyn 0 錯誤）**（2026-12-14 晚，作者截圖：上緣的怪一直打我、龍捲風加追蹤也打不到）：貼地中心被游動範圍限制在畫面下半（上緣扣 0.8 漏斗高＋EdgeMargin 2.2），追蹤又被邊緣轉回抵消 ⇒ 上緣只扣 0.25 漏斗高、SpiritFxTable 3 `EdgeMargin` 0.8、新增 `SpiritBeastMotion.TargetIgnoresEdge`（龍捲風專用）。見 DIPAN_VFX §4e〈龍捲風〉。
* [x] **夜鴉風暴（夢境）冷卻 2 → 0.8 秒**（2026-12-14 晚，作者：冷卻太久、專武就是讓玩家打爽的）：RecipeTable 107 `FireInterval`；測試武器 912 共用同一個配方一起變快；正式版 106（2.5 秒）沒動。同日再加**內建追蹤**：107 `HomingLv` 3（每秒轉 120°，同測試追蹤電龍），不用追蹤珠也會追畫面內最近的怪（碰牆仍照地圖通行繞）；正式版 106 仍是亂竄、靠追蹤珠才追。存活 6 秒不變 ⇒ 連按時場上最多約 7 輪×3＝21 道龍捲風。
* [x] **三足金烏：出手幀 7 → 10、立繪 angry／hurt 重產（不畫手掌）**（2026-12-14 晚，作者回饋）
  ① **出手幀**：作者「還不是正確的攻擊幀、要往後一點」⇒ 放大看第 5～14 張：7～8 手往前伸、9 開始上抬、**10 手掌立起往前推**＝施法那一下、11～14 停住 ⇒ 表B 192 `AttackReleaseFrame` 10。
  ② **立繪**：作者「憤怒的手掌畫顛倒了」⇒（同晚作者澄清：不是不准畫手，只是那張畫錯） 新 ChatGPT 對話附 normal（洋紅底）各產一張 angry、hurt（2 次額度），prompt 明寫雙臂垂下、雙手完全藏在羽袖裡、情緒只在臉上；`grab_emo.sh` 去背 → `fit_talk_portrait.py --tall --top 100`；GPT 這兩張人畫小了約 4.5%（頂端 163／169 vs 其他 100）⇒ 以腳底為不動點放大 1.045／1.049 對齊。`check_bloodline_portraits.py` FAIL 0（WARN 同前：神冠尖）。舊圖備份 `TempImage/bloodline_Nightcrowborn/backup_talk_s3_20261214/`。
* [x] **三足金烏神格特效：黑日（⏳ C# 七組件 Roslyn 0 錯誤、shader 未實機；`develop`、未 commit）**（2026-12-14，作者委託；見 [BLOODLINE.md](BLOODLINE.md) §5b〈`SunStyle`：黑日〉）
  ① **規格**（作者選）：同其他背後異象的觸發（20～30 秒）、背後升起直徑約一身高的黑日到**整顆在頭頂上方**、日全蝕式金色日冕、金線**逐筆描出**三足金烏、描完停 1 秒淡出。全程式產生、不花 GPT 額度。
  ② **金烏造型三版**：簡筆側身鳥 → 作者「太像小孩塗鴉、要古代遺跡符號的感覺」→ 青銅器雲紋版（沒採用）→ 作者給漢畫像石日中鳥拓片「直接做」＝定稿（S 頸細喙、圓身羽紋、揚起的平行長尾、三隻細長腳、胸前斑點）。
  ③ **程式**：新增 `Scripts/Gacha/BloodlineBlackSun.cs`＋`Resources/Shaders/BloodlineBlackSun.shader`（日冕／黑盤／金環／距離貼圖金線）；表B 表頭加第 43 欄 `SunStyle`（只有 192 填 `BlackSun`，其他列沒補逗號）；`BloodlineTable`、`BloodlineSystem.ApplyGodhoodFx` 第 ⑰ 層、`PlayModeStaticReset`。逐筆描出＝每幀把新描到的線段補進距離貼圖（第一版靜態「描線順序」貼圖會讓還沒描的筆吃掉已描筆的光暈，作廢）。模擬與逐行移植比對在 `tools/art/bloodline_Nightcrowborn/fx/`。
  <br>**作者要做的**：Unity 回前景匯入新檔、Reimport `BloodlineTable`；作弊面板給 3192 喝下（變身後 2～4 秒先演第一次）看大小、高度、亮度、描線速度；Console 若有 `Custom/BloodlineBlackSun` 錯誤記 PROBLEMS。
* [x] **新血統：夜鴉 Nightcrowborn（夜鴉門徒 → 姑獲鳥 → 三足金烏）接進遊戲（⏳ 未實機；`develop`、未 commit；程式沒改）**（2026-12-14，作者委託「加入血統表、完善流程讓我可以測試」；見 [BLOODLINE.md](BLOODLINE.md) §8〈夜鴉系列〉）
  ① **資料表（只新增列）**：表A 19（`DreamDramaId` 109）、表B 190～192（`BodyScale` 1／1.35／1.25、五屬性佔位、`AttackReleaseFrame` 9／7／7、192 `DreamWeaponId` 92）、ItemTable 3190～3192、BaseBloodRoll 3190、DramaTable 109／DramaTalkTable 301（TalkGroup 106）／LanguageTable 1023。九張改過的 CSV 欄數與鄰列一致、無重複 ID。
  ② **美術安裝**：立繪 `GameAssets/Main/Characters/Talk/Nightcrowborn/{CrowDisciple,GuhuoBird,ThreeLeggedGoldenCrow}`（6 表情；GuhuoBird 加 `intro.png`），`check_bloodline_portraits.py` 三階 FAIL 0、檢查圖看過；成品瓶 `Resources/UI/Icons/Items/positions/bloodline/bloodline_Nightcrowborn.png`（`.meta` 照女妖瓶、換 guid）。體型對照表重跑（`lineup_06`：姑獲鳥最大、三足金烏與莫莉卡相當）。
  <br>**作者要做的**：Unity Reimport 上述 CSV＋`ShadowAnchorTable`；`Project Tools → Sync Map Assets`（新 Talk／SequenceImage 資料夾）；作弊面板（L）給 3190～3192 實喝看轉換演出、立繪、體型、影子、出手幀；夢境要測就把 `DreamTutorialFlow.DebugForceBloodlineId` 填 192（測完改回 0）。
* [x] **夜鴉血統正式序列圖接上：切割、砍第二拳、出手幀、影子（⏳ 未實機；`develop`、未 commit）**（2026-12-14，作者委託；合圖 12 張在作者的「下載」資料夾，複本 `TempImage/bloodline_Nightcrowborn/seq/src/`）
  ① **切割**：`split_sheet.py`（`Editor/SpriteSheetSplitter.cs` 的 Python 移植）跨線率全 0%；這批格子是 **512**，照既有血統統一縮成 256（預乘 alpha LANCZOS，新工具 `TempImage/bloodline_Nightcrowborn/tools/seq_down_sheet.py` 順便出編號總覽 `seq/sheets/`）→ `SequenceImage/Nightcrowborn/<CrowDisciple｜GuhuoBird｜ThreeLeggedGoldenCrow>/{idle,walk,attack,dead}`（attack＝cast）。idle 13／22／17、walk 21／25／25、dead 各 25。六組循環首尾差 0.8～1.0 倍平常幀差（接得起來）；沒有畫進圖的特效；特徵逐張看過都在。
  ② **攻擊**（作者：一、二階揮了兩次，只留第一次）：一階留 1～14（7～12 第一拳、13～14 收回；15～25 第二拳）、二階留 1～13（第 13 張跟第 1 張只差 1.25，14 起第二記）、三階只有一個抬手動作 ⇒ 照出手幀制砍掉 15～25 的定格尾巴。砍掉的在 `seq/backup_attack_cut_20261214/`。**出手幀（上半身右緣最遠的第一張）一階 9、二階 7、三階 7**——表B 190～192 還沒建，加血統時填 `AttackReleaseFrame`。
  ③ **大小**：`seq_measure.py` 各動作顯示 0.99～1.04 倍 idle、dead 第一幀與 idle 等高 ⇒ 不縮圖、`AttackScale` 不填。
  ④ **影子**：`ShadowAnchorTable` 12 列 `shadow_anchor.py` 算；一階 walk（被往後飄的披風拉到 −9.8／69.5，實際踩地 X 2.5／Y 61）與三階 walk X（長袍拉到 −11）改手填。三階長袍是「一段式」⇒ Y 比腳跟高約 8px，三動作一致、同莫莉卡，保留。
* [x] **夜鴉風暴：三足金烏專武＝烏鴉龍捲風（⏳ DipanVfx／主遊戲／地圖編輯器 Roslyn 0 錯誤、未實機；`develop`、未 commit）**（2026-12-14，作者委託；見 [DIPAN_VFX.md](DIPAN_VFX.md) §4e〈龍捲風〉、[RECIPE_DESCRIBE.md](RECIPE_DESCRIBE.md)〈Spirit 靈獸〉）
  ① **可行性與做法**：之前沒有龍捲風類武器。靈獸模式（電龍）已經有「放出去在畫面亂游、碰到的怪每隔一段時間受傷、有追蹤就追怪、淡出」，龍捲風＝換一種外觀、判定從「整條身體」變成「貼地中心一點」⇒ **不開新模式**：SpiritFxTable 加 `Kind`（`Tornado`）＋龍捲風欄，DipanVfx 新增 `ISpiritBody`／`SpiritBodies`／`SpiritTornado`／shader `Custom/DipanTornado`，`SpiritStrike` 與預覽器改認介面。武器表、WeaponModeSpec、PlayerController 都沒動。
  ② **作者拍板**：亂移動、裝追蹤珠才追；只傷害不吸怪；專武一次 3 個；烏鴉用程式畫的黑色剪影（不花額度）。
  ③ **外觀調法**：Unity 外跑不了 shader，numpy 照抄 frag 模擬（`TempImage/dipanvfx_work/tornado/`）：第一版只有噪聲風帶像一根暗柱子、看不出在轉 ⇒ 加斜向螺旋帶；烏鴉 16 隻 0.42 寬太小 ⇒ 20 隻 0.5 寬。
  ④ **資料**：SpiritFxTable 3「夜鴉風暴」；配方 106（正式 1 道）／107（夢境 3 道）；武器 91 夜鴉風暴（傷害 10、耗魔 12）／92 夜鴉風暴(夢境)（傷害 30、耗魔 0）；道具 91（icon `icon_crowstorm`：GPT 金銅日芒護符框裡黑紫漩渦＋烏鴉、一次過，耗 2 次〔第一次「圖像生成失敗」重試〕）。三足金烏（192）還沒加進血統表 ⇒ `DreamWeaponId`＝92 等加血統時填。
  ⑤ **測試武器**（同日作者要求，武器 92 沒有道具拿不到）：武器 912＋道具 912「測試・夜鴉風暴」＝夢境版（配方 107、一次 3 道），GM 區間自動不進抽選。
  ⑥ **作者實測回饋兩點（同日修，Roslyn 7 組件 0 錯誤）**：(a) 打到怪不扣血 ⇒ `SpiritStrike` 判定要求身體 ≥2 點、龍捲風只有 1 點，改 ≥1；(b) 移動要照地圖通行：牆過不去、水/坑/家具捲得過去 ⇒ `SpiritBeastMotion` 加可選 `Passable`／`Clearance`（前方被擋提早轉開、撞上沿牆滑），只對龍捲風設 `MapNavGrid.IsFlyableWorld`，電龍不變。見 DIPAN_VFX §4e〈龍捲風〉。
* [x] **女妖第三階改名：莫莉甘 → 莫莉卡**（2026-12-11 晚，作者；英文 `Morrigan` 不變）：表B 182 `DisplayName`、表A 說明、DramaTable 108、BaseBloodRoll／GroundEffectTable 15／RecipeTable 105／StandTable 備註、6 支程式的註解。文件較早段落仍用舊名（見 BLOODLINE §8〈改名〉）。
* [x] **女妖之嚎：莫莉甘專武＋玩家武器＋測試武器（⏳ C# 主遊戲三組件 Roslyn 0 錯誤、未實機；`develop`、未 commit）**（2026-12-11，作者委託；見 [GROUND_EFFECT.md](GROUND_EFFECT.md)〈聲波〉、[BLOODLINE.md](BLOODLINE.md) §5d）
  ① **做法**：照佛光（Mode=Aura，按住開火、跟著身體的圓形範圍）。地面特效新增畫法 `RenderMode=SoundWave`＝**空氣擾動**：新檔 `Combat/SoundWaveDistortion.cs`＋shader `Resources/Shaders/SoundWaveDistort.shader`（GrabPass 扭曲圈內畫面、往外推的同心波＋亂流、波峰微亮＋輕微色散、外緣淡到 0 沒有邊線；shader 未經 Unity 編譯）。第一版是程式畫的發光音波環（`SoundWaveRings`），作者退件（要熱浪式的空氣擾動），舊檔移到 `TempImage/bansheestand_work/retired_soundwave_rings_20261211/`。預覽 `TempImage/bloodline_Bansheeborn/work/bansheewail_distort.gif`（AI 用 numpy＋cv2.remap 照抄 shader 公式模擬）。
  ② **資料**：地面特效 15（夢境：半徑 4〔同日由 3 加大〕、Slow:5）；同日第二版擾動紋路變細變快（shader 波數 3.2→7、速度 1.3→3、強度 0.010→0.008）／16（玩家：半徑 1.5、無緩速）；配方 104／105（Aura）；武器 89 女妖之嚎（傷害 12、耗魔 10／秒）、90 女妖之嚎(夢境)（傷害 20 → 同日作者要求調到 50：2～3 下打死新手夢境的怪；耗魔 0）、911 測試；道具 89、911；表B 182 `DreamWeaponId` 86 → 90。
  ③ **icon**：ChatGPT 燃燈劫專案（附既有三張武器 icon＋報喪女妖角色圖，一次過）：青銅護符框裡 3/4 側臉嘶吼的報喪女妖、嘴裡吐出淡紫聲波弧 → `Resources/UI/Icons/Equipment/icon_bansheewail.png`（500×500，`.meta` 照 icon_deathwave、換 guid）。
  ④ **新手夢境鎖定莫莉甘**（作者要求）：`DreamTutorialFlow.DebugForceBloodlineId` 0 → 182（抽選池本來就自動包含所有系列的第三階，女妖不用另外加）；作者測完同日已改回 0（恢復隨機）。
  ⑤ **新手夢境小怪不說話**（作者：「小怪變得特別會說話」）：原因不是程式改動——魚怪 ZhaYu（MonsterData 30，只出現在新手夢境廣場）本來就有 4 句台詞，其中兩句是「血量跌破 30%／10% 就一定喊」；女妖之嚎範圍大、每 0.3 秒一下 50，一圈掃到的魚怪同時跌破門檻、一起喊。作者要求小怪不需要說話 ⇒ 30 的句子1～4 清空（其他夢境小怪 31～33 本來就沒有台詞）。
  <br>**作者要做的**：Reimport 五張 CSV、競技場用 911／89 實測（清單見 TODO〈女妖之嚎〉）。
* [x] **新血統：女妖 Bansheeborn（怨靈 → 報喪女妖 → 莫莉甘）＋第一個雙主體角色（替身）（⏳ C# 五組件 Roslyn 0 錯誤、未實機；`develop`、未 commit）**（2026-12-11，作者委託；見 [BLOODLINE.md](BLOODLINE.md) §5b〈`StandStyle`：替身〉、§8）
  ① **角色圖**（三階都作者審過，`ArtSource/Bloodlines/Bansheeborn/`）：一階照作者設計稿（主角臉、手腳完全侵蝕、半黑半白漸層髮）；二階照作者改版說明（完整雙腿、Boss 級寬版）；三階「莫莉甘」改過六版，定稿是作者設計稿轉規範、看鏡頭。產圖教訓見 [CHATGPT_IMAGE_WORKFLOW.md](CHATGPT_IMAGE_WORKFLOW.md) §7.13。
  ② **序列圖**（作者 AutoSprite，`ArtSource/封存 3` 11 張合圖，`split_sheet.py` 切，跨線率全 0%）：二階 walk＝idle 同一組、attack＝cast；替身不另做動作（`attack_ghost` 暫代資料夾已移走、`dead_ghost` 改程式消散）。attack 砍出手後〔一階只留一拳 1～10（作者要求）、二階 1～15、三階 1～5〕、出手幀 7／7／1；三階 idle 以腳底縮 0.57；備份 `TempImage/bloodline_Bansheeborn/backup_*_20261211/`。
  ③ **資料表**（只新增列；表B 表頭加第 42 欄 `StandStyle`，其他列沒補逗號）：表A 18、表B 180～182、藥劑 3180～3182、血統池 3180、夢境台詞 drama 108／TalkGroup 105／DramaTalk 300／`lang:1022`、`ShadowAnchorTable` 12 列、182 `DreamWeaponId` 暫借 86。
  ④ **立繪**：一階窄版、二階寬版（`--cx 555` 讓轉換面板露臉）、三階雙主體合成寬版（新工具 `compose_stand_portrait.py`，替身半透明 0.55——作者：替身是虛影靈體）＋只有本體的 `intro.png`；`check_bloodline_portraits.py` 三階都 FAIL 0。成品瓶 `bloodline_Bansheeborn.png`。
  ⑤ **程式**：新增 `BloodlineStand`（替身：身後半透明、出手同步、翻面滑動、倒下消散、效果同步）、`StandTable`＋`Data/StandTable.csv`；`PlayerController` 加五個唯讀屬性（`AttackPoseSerial` 在 `TriggerAttackPose` 開頭 +1，走路中也加）；`BloodlineTable` 讀 `StandStyle`；`BloodlineSystem.ApplyGodhoodFx` 第 ⑯ 層；`FamiliarTableProvider.standCSV`；`PlayModeStaticReset`。轉換面板：`DramaTalkDatabase.ResolveIntroPortrait`（有 `intro.png` 就用）→ `BloodlineIntroPanel`、`BloodlineSystem` 預熱改走它。
  ⑥ **作者回饋（同日晚）**：替身按著開火時定格在出手幀不輪播（`StandTable` `ComboEnd` 11→7，嘶吼輪播會抖）；三階立繪撤掉雙主體合成、改回只有莫莉甘（窄版 `--cx 420`）；1→2 階轉換報喪女妖太靠左下 ⇒ 新增轉換面板專用 `Banshee/intro.png`（往右 40、上 70 px，對話框立繪不動）。
  ⑦ ~~莫莉甘攻擊整段循環（`AttackLoop`）~~ **同日撤回**：作者改要「舉手指向前方」的新攻擊、照出手幀制定格 ⇒ 表B 第 43 欄、`PlayerAnimator`／`BloodlineTable` 的 AttackLoop 程式全部拿掉（⚠ 撤回途中 AI 一度把 `BloodlineTable.cs` 截斷，已用編譯樹裡的完整版還原、與 HEAD 比只差 StandStyle 8 行；主遊戲三組件 Roslyn 0 錯誤）。新序列圖 `ArtSource/Morrigan-iso_custom_cast_right.png`（512 格縮 256）切好、砍第 14～25 張、出手幀 13、影子錨點重算；舊叉手版備份 `TempImage/bloodline_Bansheeborn/backup_morrigan_attack_crossarms_20261211/`。
  ⑧ **二階 idle 換成完美循環版**（作者：AutoSprite 預覽有 loop、遊戲裡沒有）：原因是當初給的是 25 張完整版（最後一張跳回第一張差 5.8，是平常每張的 2.7 倍），換成 `ArtSource/Banshee-iso_custom_idle_ghost_right-trimmed.png`（16 張，最後→第一 3.6／平常 2.5），idle 與 walk 一起換（替身待機自動跟著）；大小不變、影子錨點 idle／walk 幀數改 16（手填值量過不變）；25 張版備份 `TempImage/bloodline_Bansheeborn/backup_banshee_idle_full25_20261211/`。
  <br>**作者要做的**：Reimport 八張 CSV、**MainScene GameManagers 的 FamiliarTableProvider 拖 StandTable.csv**、Sync Map Assets、實機看替身與出手幀（清單見 TODO〈女妖血統〉）。
* [x] **血球神化：轉成第 3 階時洶湧轉金（⏳ C# 七組件 Roslyn 0 錯誤、shader 語法通過、numpy 渲染與原型一致、未實機；`develop`、未 commit）**（2026-12-11，見 [DIPAN_VFX.md](DIPAN_VFX.md) §4f、[BLOODLINE.md](BLOODLINE.md) §5）：作者要 2 階→3 階時「一開始還是紅色血球，開始洶湧時變成金色，象徵朝著神明的身份轉換」。先在原型加「一般／2 階→3 階」切換（順便同步成遊戲現在的節奏：小血珠、高峰 1.7s、無殘紅；嵌入 GPT 紋理），作者看過說 ok：轉金 0.9 秒漸變、金色高光 0.6（作者不確定要不要高光，看過接受）。
  <br>**做法**：`BloodSphereTable` 加 `GoldTime`／`GoldSpecular`／金色四色（第 1 列留空＝不轉金），新增第 2 列「神化（金）」只填 `GoldTime` 0.9；shader 加 `_Gold`，色帶四色＋中心光、背光、暗邊、外圈光、縮回閃光、高光顏色全部跟著由紅轉金，高光＝`Specular`＋`_Gold`×`GoldSpecular`；`BloodlineTransformFx.SphereId()` 依 `BloodlineSeriesTable.TryLocate` 的 stage ≥ 3 選第 2 列。
  <br>**紋理改成只取明暗**：第一版是把 GPT 紋理的顏色直接混進去（`TexMix`），轉金後金球會殘留紅紋——改成亮度 ÷ 平均亮度（0.12）當調變，顏色一律由色帶決定（紅色那一列的觀感幾乎不變，原型裡作者兩種都看過）。
  <br>**原型的小修正**：流動時間原本是「時鐘 × 速度倍率」，洶湧強度一變紋理會跳一下（Unity 版一開始就是逐幀累加，沒有這個問題），原型同步改掉。
  <br>**通則**：會「換色」的 shader 特效，貼圖只拿來提供明暗／細節，不要帶顏色；顏色由參數決定，換色才換得乾淨。

* [x] **血球實機回饋第一輪：大小跟著新外型、倒下途中就冒、高峰加長、殘紅拿掉（⏳ C# 七組件 Roslyn 0 錯誤、殘紅 shader 語法通過、未實機；`develop`、未 commit）**（2026-12-11，見 [BLOODLINE.md](BLOODLINE.md) §5、[DIPAN_VFX.md](DIPAN_VFX.md) §4f）：作者實機看了第一版，回報四件事。
  <br>**① 殭屍→毛殭蓋不住**：第一版用「現在的趴姿 × 體型比（1.5）」，但每個血統 dead 素材的趴姿比例、腳底位置都不一樣——殭屍趴著 1.48×0.99、毛殭 2.16×1.80，球頂只到 1.56、毛殭頭頂 1.80；中心也還停在殭屍的身體中心。改成**換過去之前就算出新外型的趴姿框**：`PlayerAnimator` 的幾何算法抽成 `ComputeGeometry`（`CacheGeometry` 與新的 `TryPredictLyingGeometry` 共用同一份），血球包住新舊兩框的聯集（含趴姿的水平偏移 `BodyCenterOffsetX`）；換過去後再用實測 `EnsureCovers` 保一次。半徑公式也從 `1.2×max(…)` 改成橢圓包住矩形四角的 `1.08×√(…)`（舊公式在接近方形的趴姿會露角）。
  <br>**② 縮回時有一層角色形狀的淡紅薄膜**：血球本身沒變淡——是 AI 自己加的「殘紅」：縮回那一刻起在角色上平塗 65% 紅色剪影，把明暗抹平、跟血球連成一片，看起來就像血幕變薄透出人形。作者原描述沒有這層，**預設關**（`TintStrength` 0），shader 改乘色（要用時是「沾了血」而不是一片膜）。
  <br>**③ 趴下後約 1 秒才有血球、看不到小顆血球**：量 5 個血統的 dead 序列圖，人在第 3～10 幀（25 幀）就趴定了，後面是靜止幀，而血球要等整段 2.08 秒播完才冒；小血珠又只有不到 0.1 秒、半透明。改成**倒下播到 40% 就冒**（換外型仍等倒下播完——倒到一半換會被 `RefreshLyingPose` 定格），冒出拆兩段（0.22 倍的小血珠跟著心跳 ~0.5 秒 → 長大），`GrowTime` 0.9→1.4、`GrowOpacity` 0.5→0.85。
  <br>**④ 最激烈的時候加 1 秒**：`SurgeHold` 0.7→1.7、`SwapTime` 1.6→2.0。因為血球提早冒，整段世界演出仍約 8 秒。
  <br>**通則**：要「包住角色」的特效，不能拿目前外型乘體型比去猜下一個外型——各血統素材的姿勢比例不同；能預先跑同一套幾何算法就預先跑。**序列圖的「動作完成」常常比「整段播完」早很多**，接在動作後面的演出要看實際幀內容（量可見框何時穩定），不要等播完。

* [x] **血統變身演出：天雷換成血球（⏳ C# 七組件 Roslyn 0 錯誤、shader 語法檢查通過、未實機；`develop`、未 commit）**（2026-12-11，見 [BLOODLINE.md](BLOODLINE.md) §5、[DIPAN_VFX.md](DIPAN_VFX.md) §4f、[PROBLEMS.md](PROBLEMS.md) **E52**）：作者要喝藥時不要打雷，改成「身體中間冒出血球 → 變大把人整個蓋住 → 洶湧波動 → 平復 → 迅速縮回身體中間消失，縮小時露出新血統外貌」，重點是洶湧要漂亮。倒下（dead 正播）、爬起（dead 倒播）、立繪揭示面板都不動，只換中間那段。
  <br>**先做瀏覽器原型給作者定案**：WebGL 原型（artifact「血統變換・血球原型」，原檔 `TempImage/bloodsphere_work/prototype.html`）用專案裡兩張真的趴姿圖示範換外型，八支滑桿＋可拖時間軸、「停在洶湧高峰」。作者定：洶湧 0.7、濕潤高光 0、其他照原型——**表的預設值就是這組**，`BloodSphereTable` 第 1 列只填紋理。原型階段修掉兩個問題：輪廓起伏是依角度取噪聲，連帶讓球心高度依角度變 → 中心一圈放射條紋（起伏改成只作用在外圈）；表面氣泡太規律像草莓籽（改少量、大小不一、只畫泡膜反光）。
  <br>**GPT 紋理一次成功**：prompt 寫「深緋紅黏稠液體（紅酒＋漆）」不提血、不要光影，沒被擋；2×2 拼接邊界差 2.7/255，不用修。原型已被認可，概念圖省掉。
  <br>**新東西**：DipanVfx `BloodSphereFx`（時間軸／血滴 smooth-min 拉絲／換外型與高峰回呼／殘紅，播完自毀）＋ `Custom/DipanBloodSphere`＋`Custom/DipanSilhouetteTint`（殘紅：照抄角色每一幀疊一層，不動角色材質、不掛子物件）＋表 `BloodSphereTable`；`PlayerAnimator.VisibleWidth`／`PlayerController.VisibleBodyWidth`（血球要用**趴姿的寬**算大小才包得住，原本只有高）；`BloodlineTransformFx` 拿掉雷柱／白閃／煙塵／電弧，換外型時機交給血球（`Swap`），finally 照樣 `DoSwap` 保底；地圖編輯器預覽器加「血球」（人形趴著、換外型那一刻變色）。整段世界演出約 5.8 → 8 秒（`TransformTimeout` 30 秒仍夠）。舊天雷段文件原文封存 `archive/BLOODLINE_TRANSFORM_LIGHTNING.md`，素材都沒刪。
  <br>**搬 shader 的兩個坑（E52）**：原型是 gamma 空間、專案是 Linear——shader 整段照原型在 gamma 算、輸出前轉 Linear，顏色用 `SetVector` 傳原樣（`SetColor` 會多轉一次）、加色項先乘強度再轉；原型為省效能把上色包在 `if` 裡，`tex2D`／`fwidth` 進分支在 Metal 可能編不過 → 拿掉分支。
  <br>**驗證**：Roslyn（.NET 8 參考包取代 mono，I12 補記）DipanVfx → 彈道 → 主遊戲（帶／不帶 `UNITY_EDITOR`）→ 主遊戲 Editor → 地圖編輯器 → 地圖編輯器 Editor 全 0 錯誤；shader `glslangValidator` HLSL 前端兩支都過；numpy 照抄 frag 渲染（`TempImage/bloodsphere_work/render.png`）與原型一致，紋理只多了細紋絡、不改整體觀感。
  <br>**通則**：作者主觀判斷的特效（「要做得漂亮」）先給可調的瀏覽器原型、拿到定案數字再進 Unity，比進 Unity 後來回改省事；搬移時守住色彩空間。

* [x] **改名：九尾天狐 → 妲己、七宗罪－色慾 → 色慾**（2026-12-10 晚，作者）：表B 102／172 `DisplayName`、表A 青丘／慾望說明、DramaTable 84／107、BaseBloodRoll 3100／3170 註解。英文 Key、資料夾、程式註解不動；妲己夢境台詞 lang 1014 作者改成「在夢中，我是讓帝王為之傾倒的絕世佳人\n也是有著九條尾巴的無敵大妖」（英文 AI 譯）；色慾 lang 1021 不改。作者要求**新手夢境的三階自述一律以「在夢中」開頭**，AI 巡過 17 句，補上妲己 1014 與克蘇魯 1018（中英文都補）。

* [x] **色慾攻擊動作換成 kiss 第三版**（2026-12-10 晚）：第二版作者發現**眼罩不見**（AI 驗收只看動作與大小、漏看角色特徵）→ 提示詞最前面加「每一張都戴黑色蕾絲眼罩、不能拿掉、眼睛不可見、服裝配件同參考圖」重產。第三版（`~/Downloads/Lust-iso_custom_kiss_right (2).png`）：25 張頭部放大逐張看過，眼罩都在；動作同第二版結構、第 25 張≈第 1 張；**出手幀 12**（右緣 341/512 最遠）、大小 0.999×idle；`ShadowAnchorTable` lust/attack 重算（−0.8, 60.5, 寬 50）。第二版備份 `backup_attack_cast_20261210b/kiss_v2_no_blindfold/`。**換序列圖的驗收要加一條：角色特徵（眼罩、髮型、服裝配件）每一張都在——頭部放大檢查。**

* [x] **色慾攻擊動作換成 kiss 第二版**（2026-12-10 晚）：第一版出手幀作者要 21（最後的飛吻），但出手前一律壓 0.12 秒、轉身會一閃而過；討論過乒乓播放後作者決定重產序列圖——AI 指出原提示詞寫了色慾沒有的 wings／tail、沒限制原地不轉身、沒說節奏與不畫特效，給了新提示詞與驗收重點（頭尾姿勢一致、不轉身不移動、出手在第 8～12 張左右且清楚、出手前短、不畫特效、大小一致）。第二版（`~/Downloads/Lust-iso_custom_kiss_right (1).png`，512 格）：原地手到唇邊→往前送飛吻→收回，第 25 張≈第 1 張；縮成 256、25 張全留、**出手幀 14**（手最遠）、大小 1.002×idle、沒有特效；`ShadowAnchorTable` lust/attack 重算（−0.8, 60.5, 寬 49, 25 張）。第一版裝上的 21 張備份在 `backup_attack_cast_20261210b/kiss_v1_installed_1-21/`。

* [x] **色慾攻擊動作換成 kiss**（2026-12-10 晚，作者下載新序列圖 `~/Downloads/Lust-iso_custom_kiss_right.png`、要求切圖換掉）：5×5 合圖用 `split_sheet.py` 切（格 256、跨線 0%）；動作＝手送出飛吻（第 10 張手伸最遠）→ 轉身甩披風 → 再舉手飛吻（21～25 定格）。出手幀 AI 原本選 10（第一次送手），作者糾正為 **21**（最後舉手飛吻才是攻擊幀）；AI 提醒舉手段壓在 0.12 秒內、整段轉身會很快，作者說先設 21 看效果；22～25 定格砍掉；新圖 `.meta` 照舊 attack 的設定複製、換 guid。大小 0.979×idle（不必 `AttackScale`）、沒有畫進圖的特效；`ShadowAnchorTable` lust/attack 重算（−0.8, 68.6, 寬 52, 21 張）。原 cast 10 張（連 `.meta`）與砍掉的 4 張備份在 `TempImage/bloodline_Succuborn/backup_attack_cast_20261210b/`。下載資料夾的原圖沒動。

* [x] **慾望地獄改用哥德式圓球炸彈**（2026-12-10 晚，作者：心形手雷縮小後看不出是炸彈也看不出是愛心，要哥德風格但炸彈形狀；心形先保留備用）：GPT 第一次照「一眼看得出是炸彈、寫實厚重」寫被擋（違法活動防範），作者同意改寫法——寫成「暗黑奇幻 RPG 的魔法道具圖示：黑鐵圓球＋青銅鏤空籠架＋頂部麻繩燈芯、非寫實」就過了。新檔 `weapon_lustbomb`（＝`icon_lustbomb`）＋`_pink`／`_violet`（只換紅寶石核心：色相窗收窄到純紅 ±7，金框不被染；右上引信火光排除）；武器表 87／88／910、地面特效表 12～14 `BulletSprite`、道具表 87／910 `IconPath` 都切過去，道具說明拿掉已經不存在的「愛心圈」。心形手雷 `weapon_lustheart*`／`icon_lusthell` 檔案保留。預覽 `TempImage/bloodline_Succuborn/lusthell/bomb2_preview.jpg`。

* [x] **慾望地獄手雷放大兩倍**（2026-12-10 晚，作者：炸彈太小）：武器 87／88／910 `BulletScale` 1→2；因為 `BulletScale` 也乘在爆炸半徑上（`AreaRadius × BulletScale`），配方 102／103 `AreaRadius` 2→1，爆炸範圍維持 2。作者看衝擊波圈預覽後拍板用貼地橢圓＋破碎。

* [x] **爆炸衝擊波圈：貼地橢圓＋破碎（⏳ C# Roslyn 0 錯誤、shader 未編譯、未實機）**（2026-12-10 晚，作者看實機截圖：爆炸旁邊的圓圈太圓、不好看；選「貼地橢圓＋破碎，不行就拿掉」）：ExplosionTable 新欄 `RingSquash`（壓扁）／`RingBreakup`（破碎），`ExplosionBurst` 壓 y、`DipanShockRing.shader` 加 `_Breakup`（角度噪聲：兩通道相減拉對比，決定斷口／粗細／抖動，淡出時斷口變大）。慾望地獄 2～4 填 0.55／0.7、亮度 1.5→1.1、寬 0.07。numpy 預覽 `TempImage/bloodline_Succuborn/lusthell/ring_preview.png`。不喜歡就把這三列 `RingWidth` 填 0（＝拿掉圈）。

* [x] **慾望地獄手雷重畫**（2026-12-10 晚，作者：炸彈不夠有設計感、icon 太像網頁遊戲，要像個武器；icon 跟扔出的炸彈用同一顆、不要三色混在一起）：GPT 重畫成**哥德式心形鍛造手雷**（青銅鏤空框、心形寶石核心、黑玫瑰藤；綠底 #00FF00 去背＋去綠溢色）。深紅原圖＝`weapon_lustheart`＝`icon_lusthell`；粉紅／紫羅蘭＝AI 用 HSV 只把高飽和紅色（寶石核心、玫瑰）轉色，青銅框與引信不動（`_pink`／`_violet`）。地面特效表新欄 **`BulletSprite`**（拋物線隨機池抽到時換子彈圖；`SpawnParabolicBomb` 先換圖再套 `BulletTint`），12～14 改填圖、清掉 `BulletTint`。Roslyn 0 錯誤。預覽 `TempImage/bloodline_Succuborn/lusthell/grenade_preview.jpg`。

* [x] **慾望地獄換上 GPT 美術**（2026-12-10 晚；當天下午 OpenAI 網頁版對話服務異常、Claude 分頁的 ChatGPT `backend-api` 全 403，恢復後補上）：炸彈 `Weapon/single/weapon_lustheart.png`＝GPT 灰階愛心炸彈（洋紅底去背後再轉純灰階，三色染色預覽 `TempImage/bloodline_Succuborn/lusthell/bomb_tinted_preview.jpg`）；icon `UI/Icons/Equipment/icon_lusthell.png`＝GPT 三色愛心炸彈＋粉紫煙（黑底：從四邊連通的暗區 max(rgb)<36 依亮度給半透明，炸彈本體不會被吃透）。同檔名覆蓋、`.meta` 沒動。

* [x] **慾望地獄改版：拿掉地面圈、爆炸直接上 debuff、落點改滑鼠矩形＋避開不可走（⏳ C# Roslyn 編譯 0 錯誤〔DipanVfx → 彈道 → 主遊戲，帶／不帶 `UNITY_EDITOR`〕、未實機；`develop`、未 commit）**（2026-12-10，作者：煙太小被地面圈蓋住→不要圈、爆炸放大、炸到的中 debuff；落點不要全畫面亂丟、改滑鼠為中心 1/4 螢幕的矩形，不可走的地方不要丟；問矩形能不能用珠子調）
  ① **爆炸給狀態**：地面特效新欄 `BlastStatus`，`TryApplyParabolicBlast` 對打到的單位上狀態；隨機池那一列 `Duration` 0＝只當炸彈變體、不放地面特效。GroundEffect 12～14 改成變體（`Slow:6`／`Stun:19`／`Poison:3`），配方 102／103 `AreaRadius` 1.2→2；ExplosionTable 2～4 煙放大（`SmokeSize` 1.5、6 團、`MaxVisualRadius` 3.2）。
  ② **撤回**上一版加在 DipanVfx 地上燃燒的 `ScorchTint`／`EmberColor`／`EmberSize` 與 GroundFireTable 2～4（`git show HEAD:` 還原，沒人用了）；暫代圈圖移到 `TempImage/bloodline_Succuborn/lusthell_removed_20261210/`。
  ③ **落點**：`LandingArea` 多 `MouseRect`＋新欄 `LandingRectSize`（0.25＝螢幕寬高的 1/4）；Screen／MouseRect 只落在 `MapNavGrid` 可走格，試 16 次不行就不丟那一顆。**廣角**效果放大矩形（每 +10° +10%；`RecipeEntry.ExtraSpreadAngle` 由 `PlayerAbilities.Resolve` 填）。沒有能縮小的珠子。
  ④ 美術：ChatGPT 仍失敗（新對話卡「思考中」），炸彈與 icon 還是暫代。文件 RECIPE_DESCRIBE〈Parabolic〉、GROUND_EFFECT〈拋物線隨機池〉、DIPAN_VFX §4、BLOODLINE §5d／§8、TODO。

* [x] **七宗罪－色慾專武「慾望地獄」＋玩家弱版（⏳ C# Roslyn 編譯 0 錯誤〔DipanVfx → 彈道 → 主遊戲，帶／不帶 `UNITY_EDITOR`〕、未實機；美術是暫代；`develop`、未 commit）**（2026-12-10，作者規格：沿用「從畫面外丟炸彈」、上下左右各丟 3 顆三色愛心、落地彈兩下爆炸、同色煙塵＋3 秒同色地面圈，粉紅緩速／深紅暈眩（必暈）／紫中毒；玩家版一次一顆、隨機一邊）
  ① **彈道套件** `ParabolicBehavior`：新增落地彈跳（`ProjectileData.GroundBounces`／`GroundBounceDistance`）——整段拆成「主弧＋N 段彈跳弧」，給的落點＝最後停下來的點；`Initialize` 多一個飛行秒數倍率。
  ② **配方新欄**（RecipeTable 最後五欄、`WeaponModeSpec` 掛在 Parabolic）：`LaunchSource` 多 `OffscreenEachSide`、`LandingArea`（Mouse／Screen）、`GroundBounces`、`GroundBounceDistance`、`GroundEffectPool`、`FlightTimeJitter`。`PlayerController.ShootParabolic` 拆出 `SpawnParabolicBomb`，加 `RandomPointInView`／`OffscreenStartOnSide`；`TryTriggerGroundEffect` 可指定 ID。
  ③ **地面特效新欄** `BulletTint`／`LandBurstID`（只在被隨機池抽到時讀）；GroundEffect 12～14 三色圈（`StatusFx` Slow:6／Stun:19／Poison:3）。
  ④ **DipanVfx 地上燃燒新欄** `ScorchTint`／`EmberColor`／`EmberSize`（沒有火舌也能冒同色光點）；GroundFireTable 2～4、ExplosionTable 2～4（同色煙塵爆炸）。
  ⑤ **資料**：配方 102／103、武器 87／88／910、道具 87／910、表B 172 `DreamWeaponId` 86→88。
  ⑥ **美術**：ChatGPT 連續回「圖像無法使用」（換普通描述、新對話都一樣），先用程式畫暫代：灰階愛心炸彈（染色後三色見 `tools/art/bloodline_Succuborn/lusthell/`）、灰階愛心圈＋發光遮罩、icon。文件 RECIPE_DESCRIBE〈Parabolic〉、GROUND_EFFECT〈拋物線隨機池〉、DIPAN_VFX §4、BLOODLINE §5d／§8。
  <br>**作者要做的**：見 TODO〈慾望血統〉（Reimport 七張 CSV、作弊面板 910／87 到競技場試）。

* [x] **色慾粉霧位置修正（⏳ 未實機）**（2026-12-10，作者實機截圖：粉霧離腳底太遠、腳下很遠都有，頭上反而沒什麼）：`BloodlineMist` 加色慾自己的霧團位置 `LustWidthFactor` 1.5／`LustHeightFactor` 1.55／`LustCenterAboveBody` +0.18（酆都的三個值不動），`ApplyPalette` 加 `_TopFade0` 0.68、`_TopNarrow` 0.70；大／小愛心的 uv 與大小換算成同樣的世界位置。Roslyn 0 錯誤。預覽腳本同步。
* [x] **七宗罪－色慾的三階神格特效：身後半透明粉霧＋愛心（⏳ C# Roslyn 編譯 0 錯誤〔帶／不帶 `UNITY_EDITOR`〕、shader 未編譯、未實機；`develop`、未 commit）**（2026-12-10，作者：跟酆都一樣常態在身後，粉色氣息加愛心）
  作者選：愛心＝**常態小愛心上飄＋偶爾凝結一顆大愛心**、愛心用 **GPT 手繪貼圖**（同骷髏做法）、霧色＝**B 半透明粉色煙**（A／B numpy 預覽並排比過，`TempImage/bloodline_Succuborn/fx/lust_mist_AB.png`）、大小沿用酆都。
  ① **沒有新元件**：`BloodlineMist` 加樣式 `LustHeart`——`ApplyPalette()` 建材質時覆寫顏色與濃淡（SoulSkull 不覆寫，酆都不變）、圖案貼圖換成 `VfxEffects/BloodlineMist/lust_heart.png`（新，開 mipmap）、大愛心沿用骷髏狀態機（`HeartUv`／`HeartSize`）、新增小愛心（最多 4 顆，`TickSmall`）。
  ② **shader** `BloodlineMist.shader`：新 `_SmallHearts[4]`、`_QuadAspect`、`_EmblemGlow`（預設 0.10＝原本寫死的骷髏散射量）；小愛心 4 格不走分支、w=0 不畫。
  ③ **資料**：表B 172 `MistStyle`=LustHeart；`BloodlineTable.cs` 註解。對照預覽腳本 `tools/art/bloodline_Succuborn/fx/preview.py`。文件 BLOODLINE §5b〈`LustHeart`〉、§8。
  <br>**作者要做的**：Reimport `BloodlineTable`，作弊面板變 172 看粉霧（清單見 TODO〈慾望血統〉），順便看一次酆都黑霧有沒有變。

* [x] **慾望血統正式序列圖接上：切割、砍攻擊幀、出手幀、影子（⏳ 未實機；`develop`、未 commit）**（2026-12-10，作者委託；合圖放在 `ArtSource/封存 3`）
  ① **切割**：12 張合圖用 `split_sheet.py`（`Editor/SpriteSheetSplitter.cs` 的 Python 移植；AI 無法點 Unity 選單）切進 `SequenceImage/Succuborn/<角色>/{idle,walk,attack,dead}`，跨線率全 0%。作者指定：**二階 walk 用 fly（飄著走）、attack 用 kiss（飛吻）**；一、三階照慣例（attack＝cast）。暫代圖移到 `TempImage/bloodline_Succuborn/backup_placeholder_seq_20261210/`。
  ② **攻擊**：沒有畫進圖的特效（孤立塊 0）。出手後都是同一個定格 ⇒ 砍：一階 5～25、二階 16～25、三階 11～25（備份 `backup_attack_original_20261210/`）；表B `AttackReleaseFrame` **4／15／10**（量每張上半身右緣最遠；三階同伊邪那美，手伸出後只剩掌心慢慢上抬）。
  ③ **大小**：`seq_measure.py` 各動作顯示大小 0.97～1.01、dead 第一幀與 idle 等高 ⇒ 不必縮圖、`AttackScale` 不填。`BodyScale` 維持 1／1.2／1.3，體型表重跑看過合理。
  ④ **影子**：`ShadowAnchorTable` 12 列用 `shadow_anchor.py` 重算；二階 idle／attack 的 auto 被尾巴尖拉到身後（X −9.5、寬 87）⇒ 手填雙腳中點；walk（fly）手填 Y 61＝地面，讓影子留在地上、腳懸空。
  <br>**作者要做的**：Reimport `BloodlineTable`／`ShadowAnchorTable`、`Sync Map Assets`、實機看出手幀與飄著走；`ArtSource/封存 3` 還在（AI 刪不掉）。

* [x] **慾望血統改名**（2026-12-10，作者：系列中文名「魅魔」→「慾望」，英文 Key `Succuborn` 沿用）：表A DisplayName、三瓶藥劑名稱「N階慾望血統藥劑」、血統池與表B 備註、文件同步改；二階角色名「魅魔 Succubus」不變。

* [x] **新增第 17 個血統系列：慾望血統 Succuborn（慾奴 → 魅魔 → 七宗罪－色慾）（`develop`、未 commit；序列圖暫代）**（2026-12-09，作者：GPT 填概述、AI 主導產圖；三階武器與三階特效這階段不做；「序列圖就先用舊的」）
  ① **角色圖**（三階都作者審過，`ArtSource/Bloodlines/Succuborn/`）：二階先畫成包覆戰甲被退（「像惡魔女戰士」）→ 改照作者請 GPT 畫的示意圖、但只取概念照規範重做 → D1 宮廷魅魔定稿；三階「黑曜聖像」（約 7.5 頭身、作者核准例外）；一階最後改成**性轉過渡**：半紮長髮＋角芽、整套衣服換成「半裙過渡」（四版比較後作者選定），舊一階留作 `DesireThrall_old_tunic.png`。
  ② **立繪 18 張＋成品瓶**：母版三張與瓶子並行（4 分頁），表情差分**一次一張**（開心→難過→受傷→憤怒→畏懼），共約 21 次額度、擋圖 0、生成失敗 2 次（重送就過）。`fit_talk_portrait.py --tall`（魅魔 `--top 221 --cx 442`：羊角高出頭頂、臉偏右）＋ `check_bloodline_portraits.py` FAIL 0／WARN 1（見 TODO）。
  ③ **資料**：表A 17、表B 170～172、藥劑 3170～3172、血統池 3170、夢境 drama 107／TalkGroup 104／DramaTalk 299／`lang:1021`、ShadowAnchorTable 12 列（複製暫代來源）；172 `DreamWeaponId` 暫借 86。角色高度對照表已重跑（lineup_06）。
  <br>**作者要做的**：見 TODO〈慾望血統〉第一項（Reimport 八張 CSV＋Sync Map Assets＋實喝一輪）。

* [x] **讀取頁再瘦一輪：背景只載本 module 用到的＋背景不留 CPU 副本＋玩家外型進讀取頁預熱（⏳ Roslyn 編譯 0 錯誤〔帶／不帶 `UNITY_EDITOR` 各一次〕、未實機；`develop`、未 commit）**（2026-12-09，接前一條；見 [RESOURCE_LOADING.md](RESOURCE_LOADING.md)、[PROBLEMS.md](PROBLEMS.md) **E51**）
  ① **背景清單**：`MapManager` 用 `MapTable.RowsOfModule` 列出這個 module 的地圖，`MapLoader.CollectBackgroundIds` 只讀文字抓各檔的 `backgroundId`，`PreloadModuleRoutine` 的背景只載清單裡的。進關卡不再順便解 Main 的 4 張背景（含 25M 像素的邪佛廣場）：紅嫁衣 103 → 73 Mpx、血狂之爭 193 → 163、競技場 61 → 31；進 Main 不變。
  ② **背景不留 CPU 副本**：`MapSpriteLoader.GetBackgroundTexture／GetBackgroundSprite`（`LoadImage(…, markNonReadable: true)`＋FullRect 網格），`BuildBackground` 改走它。血狂之爭 10 張背景約省 490MB 記憶體。
  ③ **玩家外型預熱**：`MapManager.PrewarmPlayerSkinRoutine`——開遊戲後第一次進圖時，在讀取頁裡先載 prefab 預設外型與存檔血統（同 E47 的 `PlayerSpriteLibrary.PrewarmRoutine`），不再擠在讀取頁關掉的那一兩幀。
  <br>**為什麼不是「只載起始房的背景」**：原規劃是其餘背景換房時再載，但同 module 換房是同步建圖、沒有讀取頁，25M 像素的背景當場解會明顯停一下 ⇒ 改成「整個 module 用到的仍在讀取頁載完，只是不載別人的」。要再省得做非同步解碼，記在 TODO。
  <br>**差點漏掉的**：背景不能單純用「屬於本 module」判斷——夢境教學的兩張地圖借的是 `Main/Background/Stage_Cave`、`Stage_Square`（掃全部地圖才發現）。所以改成讀地圖檔拿清單；任何一張讀不到就退回全載。
  <br>**通則**：不可讀的貼圖要用**獨立的快取鍵**（這裡是 `bg|` 前綴），不要跟可讀的共用——否則哪天同一張圖被另一條路拿去讀像素，會在執行期丟例外。
  <br>**作者要做的**：見 TODO〈載入時間〉第一項。

* [x] **讀取頁變慢：預載只解 `MapLoader` 自己用的圖＋拿掉固定停留 2 秒＋分幀改時間預算（⏳ Roslyn 編譯 0 錯誤〔帶／不帶 `UNITY_EDITOR` 各一次〕、未實機；`develop`、未 commit）**（2026-12-08，作者：最近剛進遊戲不管去競技場、劇本或從頭開始都很慢；見 [RESOURCE_LOADING.md](RESOURCE_LOADING.md)、[PROBLEMS.md](PROBLEMS.md) **E51**）
  只改 `Scripts/Map/MapLoader.cs`（`PreloadModuleRoutine`、新增 `IsUsedByMapLoader`／`PreloadFrameBudgetMs`）與 `Scripts/Map/MapManager.cs`（`LoadMapRoutine` 跨 module 分支；刪掉 `loadingScreenHoldSeconds`／`DevLoadingHoldSecondsOverride`）、`Editor/DevQuickStart.cs`（刪掉設定覆寫的那一行）。載入頁的停留先改成「最短顯示 2 秒」，作者同日決定整個不要：載完就關。預載像素量：Main 953 → 58 Mpx、紅嫁衣 1021 → 103、血狂之爭 1110 → 193、競技場 956 → 61（讀 catalog 與 PNG 檔頭實算）。
  <br>**怎麼找到的**：先懷疑美術太大，但競技場自己只有 3 Mpx 卻一樣慢 ⇒ 問題在每條路都會載的 Main 包；再比對 git 裡各時期的 catalog，Main 的立繪與主角序列圖在 11/06 → 12/08 之間剛好翻倍，跟「最近才變慢」對上。
  <br>**通則**：有自己 `MapSpriteLoader` 的系統都要從 `MapLoader` 預載排除（E51）；「一包每次都載的共用資源」要定期看它長了多少。
  <br>**沒做的**（記在 TODO〈載入時間〉）：當前血統外型放進讀取頁預熱、背景不要整個 module 全載、長期改走 Unity 匯入資產；素材面的盤點（512px 的主角序列圖、非 4 倍數尺寸、Main 裡的關卡專用怪）。
  <br>**作者要做的**：開 Unity 進一次關卡，看 Console 的 `[MapManager] 進入 module…載入耗時` 與 `[MapLoader] 已預載…耗時` 兩行；確認房間互跳、對話立繪、變身照常。

* [x] **血統角色高度對照表（`ArtSource/BloodlineLineup/`，`develop`、未 commit）**（2026-12-08，作者：調不同血統大小時沒有參照物、都憑感覺）
  新工具 `tools/art/art_remake/tools/bloodline_lineup.py`（從鬼母那次的臨時腳本 `TempImage/bloodline_Yomiborn/tools/lineup.py` 擴充）：讀表A／表B 自動排版，每張 Base 打頭＋若干整個系列，張數依最大寬自動決定、各張寬度平均；顯示高＝idle 第一幀可見高（alpha > 10）× `BodyScale`，跟 `PlayerAnimator.ResolveTiles` 同算法。目前 16 系列 48 血統共 6 張，索引 `ArtSource/BloodlineLineup/README.md`。
  規則寫進 BLOODLINE §2〈角色高度對照表〉與 §7 第 4c 步、tools/art README §2.6：**新增血統、改 `BodyScale`、換 idle 圖之後要重跑**。
  <br>**作者要做的**：照圖調 `BodyScale`，調完叫 AI 重跑（或自己跑上面那行）。

* [x] **伊邪那美 angry 立繪換動作**（2026-12-08，作者：伸手那張手掌有問題，換動作不用修手）：GPT 在原立繪對話（「Generate Izanami Portrait」）照 normal 重產。第一版「雙手藏袖、布被風往外翻飛」作者判斷**不像憤怒**（沒有臉時情緒全靠動作：布四散沒有方向性、像被吹或受驚）→ 退回；作者選「握拳為自己鼓勵」：前手屈肘、緊握的拳舉在胸前約肩高，另一手垂在身側也握拳，身體微前傾、兜帽略低、袍子靜止（拳頭寫明「手指全收進掌心、拇指壓在手指上」，一次就對）。去背 `cutout_magenta_keep`→`defringe`→`clean_magenta`，`fit_talk_portrait.py --tall --cx 440`（同整組）。check：FAIL 0、WARN 1（頂差 36＝原本 hurt／fear 就比較低）。被退的兩版留在 `TempImage/bloodline_Yomiborn/work/`（`talk_Izanami_angry_OLD_installed.png` 伸手版、`talk_Izanami_angry_v2_windy_rejected.png` 翻飛版）。`.meta` 沒動。**通則：無臉角色的憤怒要有「朝向目標／蓄力」的方向性，四散的布只會讀成被吹或受驚。**
* [x] **伊邪那美夢境台詞改句**（2026-12-08，作者）：LanguageTable 1020 → 「在夢中，我是萬物之母，`\n`眾生最初的起點，也是最後的歸宿」（「萬物之母，」後換行）；英文照新句改寫、同位置換行。
* [x] **死氣波光束尾端改成收尖＋煙絲啃碎**（2026-12-08，作者實機截圖：結尾節點一刀切的方頭不好看）：`DeathBeam.shader` 新參數 `_TipLen` 2.4／`_TipTaper` 0.08／`_TipBreak` 0.7——最後 2.4 單位整條帶子（黑芯、煙、外光一起）往尾尖收成一點，尾段再被煙絲雜訊啃碎；原本頭尾各 0.35 的線性淡出只留砲口端。numpy 預覽 `TempImage/weapon_deathwave/deathbeam_tip_preview.png`。只改 shader，C# 沒動。
* [x] **新手夢境固定伊邪那美**（2026-12-08，作者）：`DreamTutorialFlow.DebugForceBloodlineId` 0 → **162**（測死氣波／白貓用）；**2026-12-09 作者測完已改回 0（正常隨機）**。
* [x] **死氣波：伊邪那美專武（黑色雷射＋浮出骷髏、三道追蹤）＋玩家武器「死氣波」（⏳ Roslyn 編譯 0 錯誤、未實機；`develop`、未 commit）**（2026-12-08，作者規格：雷射型、黑色基底、黑色雷射旁漂浮骷髏出現消失、追蹤、一次分裂三個＝三階專屬強化版；另做一把玩家裝備用的「死氣波」，特效一樣、沒有追蹤跟分裂）
  ① **新外觀**：武器表新欄 **`LaserStyle`**（只有 Laser 讀；空＝照舊 BeamFxID）。填 `DeathSkull` ⇒ `PlayerController` 改建新元件 **`Scripts/Weapon/DeathBeamVisual.cs`**＋新 shader **`Resources/Shaders/DeathBeam.shader`**（premultiplied：黑芯＋灰黑死氣＋極淡冷灰外光，程序化雜訊）；光束兩側不定時浮出煙霧骷髏（沿用 `VfxEffects/BloodlineMist/soul_skull`，不另產圖）。為什麼另寫：DipanVfx BeamVisual 全是加色、畫不出黑（同誅魔之刃黑色閃電）。改到：`WeaponData`／`WeaponModeSpec`（欄位＋Laser 有效欄，工坊自動跟上）／`WeaponManager`（讀欄、不認得的樣式報問題）／兩處武器拷貝（`PlayerAbilities`、集氣快照）／`MapManager` 換圖收掉／`PlayModeStaticReset`。numpy 照 shader 公式預覽 `TempImage/weapon_deathwave/deathbeam_preview.png`。
  ② **資料**（只新增列＋武器表表頭一欄）：配方 **100**（正式：單道、穿透 50、長 9、DOT 0.25 秒）／**101**（夢境：`SplitLv 2`＋`SpreadSpacing 30`＝3 道扇形 60°、`HomingLv 5`、長 11、DOT 0.2 秒）；武器 **85 死氣波**（傷害 20、寬 0.6）／**86 死氣波(夢境)**（傷害 30、寬 0.8）／**909 測試-死氣波**（＝86，GM 區間）；耗魔 0（同其他專武）；ItemTable **85 死氣波**（正式道具，沒進抽選池）＋**909 測試・死氣波**；表B 162 `DreamWeaponId` 84 → **86**。
  ③ **icon**（ChatGPT 燃燈劫專案，附既有三張武器 icon＋伊邪那美角色圖，一次過）：青銅框裡的白骨骷髏、張口吐出一道黑煙、旁邊兩個小亡魂 → `Resources/UI/Icons/Equipment/icon_deathwave.png`（500×500，`.meta` 照 icon_zhumo、換 guid）。
  <br>**作者要做的**：見 TODO〈死氣波〉。
* [x] **伊邪那美 `BodyScale` 1.5 → 1.3（跟鬼婆一樣）、白貓 `Size` 0.48 → 0.38（約八成）**（2026-12-08，作者）：只改表B 162 與 PetTable 各一格，體型表 `ArtSource/BloodlineLineup/` 重跑。貓的大小以人類身高為準，不受伊邪那美縮放影響。
* [x] **鬼母四件小修：白貓放大兩倍、三階攻擊位移、一階更名鬼乩身、TempImage 還原（⏳ 未實機；`develop`、未 commit）**（2026-12-08，作者委託）
  ① **白貓** `PetTable` `Size` 0.24 → **0.48**；體型表工具 `bloodline_lineup.py` 加畫寵物（表B `PetStyle` → PetTable，畫在主人右邊、高＝Size×K），`ArtSource/BloodlineLineup/` 重跑。
  ② **伊邪那美往右攻擊、放開回 idle 會往右挪**：attack 原圖人物畫在畫布偏左（換算 idle 像素偏後約 7.7px），程式只有 Y 有腳底錨點、X 一律畫布中心 ⇒ attack 10 張整組右移 11px（不重取樣），影子錨點 attack 列 AnchorX −12 → −1。新坑 PROBLEMS **G31**、新工具 `tools/art/art_remake/tools/hcenter.py`；全血統掃過，神諭者 attack 也有同方向偏移，未處理。原圖備份 `TempImage/bloodline_Yomiborn/backup_attack_shift_20261208/`。
  ③ **一階更名**：鬼婆憑依(50%)／OnibabaPossession50 → **鬼乩身／OnibabaVessel**——表B 160（Key、DisplayName、SpriteFolder）、ShadowAnchorTable 4 列、表A／BaseBloodRoll 備註；`SequenceImage/Yomiborn/OnibabaVessel`、`Talk/Yomiborn/OnibabaVessel` 資料夾連 .meta 改名（guid 不變），序列圖檔名前綴也改；`ArtSource/Bloodlines/Yomiborn/OnibabaVessel.png`。StreamingAssets 的舊資料夾交給 Sync Map Assets 清（它會刪 GameAssets 已不存在的圖）。
  ④ **TempImage**：作者誤刪後從垃圾桶還原（因 AI 先建了新的 TempImage 而被改名成「TempImage 下午4.36.15」）；AI 把新建的 `bloodline_Yomiborn/icon_v2` 併回去、刪掉空的新資料夾、改回原名。
  <br>**作者要做的**：Reimport `BloodlineTable`／`BloodlineSeriesTable`／`BaseBloodRoll`／`ShadowAnchorTable`／`PetTable`；**Sync Map Assets**（改名＋攻擊圖平移都要）；實機看伊邪那美攻擊放開還會不會挪、白貓大小。
* [x] **鬼母藥瓶 icon 換紋章（白兜帽 → 二階黑面）**（2026-12-08，作者：原版看起來太像天使）：`Resources/UI/Icons/Items/positions/bloodline/bloodline_Yomiborn.png` 換成 GPT 改圖版——瓶身、框、瓶塞不變，中央紋章改成骨白底上的鬼婆黑頭（長黑髮、全黑無五官、只露一張小尖牙嘴），藥液改成黑墨帶灰煙（第一版全黑在背包深色格裡會消失，第二版定稿）。去背 `cutout_magenta_keep`→`defringe`，內容框對齊其他瓶（y 30～467）。`.meta` 沒動。舊圖與兩版原圖在 `TempImage/bloodline_Yomiborn/icon_v2/`。
* [x] **伊邪那美的白貓寵物（新的一層 `PetStyle`／`BloodlinePet`）（⏳ Roslyn 編譯 0 錯誤、未實機；`develop`、未 commit）**（2026-12-08，作者：進化成伊邪那美後白貓自動出現，除非作弊面板轉換血統或未來的輪迴，否則不會消失）
  ① **程式**：新元件 `Scripts/Gacha/BloodlinePet.cs`（地上跟著走、坐下、趴下睡、醒來）＋`PetTable.cs`（載入 `Assets/Data/PetTable.csv`）；`BloodlineTable` 第 41 欄 `PetStyle`、`BloodlineSystem.ApplyGodhoodFx` 第 ⑮ 層；`FamiliarTableProvider` 加 `petCSV`（`MainScene.unity` 已直接拖好、`PetTable.csv.meta` 自建 guid）；`PlayModeStaticReset` 加 `PetTable.ResetForPlayMode()`。
  ② **跟隨**：沿宿主走過的路（記錄腳底軌跡）⇒ 不穿牆、不必查可走層；速度＝宿主速度＋落後量追趕、平滑加減速，宿主一直走時不會走走停停；落後太遠／換圖／傳送直接出現在身後淡入。
  ③ **休息**：停 3～6 秒坐下（會舔爪子）、再 8～14 秒趴下睡；走開時坐著倒播 sitDown 站起、睡著接 lieDown 倒播＋wakeUp（伸懶腰）。
  ④ **大小**：以人類角色高為準（不乘 BodyScale），站姿可見高 0.24 角色高；各動作大小補正由銜接幀量出（sleep 那組畫大了 ⇒ 0.70）。Python 照抄邏輯跑過一段「走、停、轉彎、睡、回頭」的模擬，狀態切換與距離都正常；大小預覽 `TempImage/bloodline_Yomiborn/work/pet_preview.jpg`。
  ⑤ **資料**：表B 162 `PetStyle`=IzanamiCat（表頭加 `PetStyle`，其他列沒動）。文件 BLOODLINE §5b〈`PetStyle`：寵物〉、§8。
  <br>**作者要做的**：Reimport `BloodlineTable`／`PetTable`、Sync Map Assets（白貓序列圖）、作弊面板變伊邪那美實機看大小／跟隨／坐下睡覺；`Size` 等參數直接改 PetTable.csv。
* [x] **鬼母正式序列圖接上：切割、砍攻擊幀、出手幀、大小、影子（⏳ 未實機；`develop`、未 commit）**（2026-12-08，作者委託）
  ① **切割**：作者 AutoSprite 抓回的 20 張合圖（三階 ×4 動作＋白貓 8 動作）照 `Editor/SpriteSheetSplitter.cs` 同一演算法（Python 移植 `TempImage/bloodline_Yomiborn/tools/split_sheet.py`；AI 無法點 Unity 選單）切進 `SequenceImage/Yomiborn/<角色>/{idle,walk,attack,dead}` 與 `Companions/IzanamiCat/<動作>`，跨線率全 0%；暫代圖與「封存 3」已刪。
  ② **攻擊**（BLOODLINE §7 第 7c 步）：三階都沒有畫進圖的特效（孤立塊、半透明比例都正常）。出手後都是同一個定格 ⇒ 砍：一階 14～25、二階 12～25、三階 11～25（原圖備份 `TempImage/bloodline_Yomiborn/backup_attack_original_20261208/`）；表B `AttackReleaseFrame` **13／11／10**（一、二階是刀揮到身前那張，程式建議的是舉刀最高那張，屬「由上往下劈」常見誤判）。砍完量攻擊大小：顯示時第 1 張相對 idle 0.996／0.987／1.010 ⇒ `AttackScale` 不填。
  ③ **大小**：一階 idle 原圖畫太大（第一幀高 190、其他動作約 130），dead 第一幀只有 idle 的 0.69 ⇒ 用 `fix_dead_scale.py` 以腳底把 idle 縮 0.692、腳底對齊 dead（同凡赫辛，PROBLEMS G23；備份 `backup_idle_original_20261208/`）；二、三階各動作腳底／dead 都在容許內。`BodyScale` 跟其他血統並排比過定 **1／1.3／1.5**（表B 160～162，Note 同步改）。
  ④ **影子**：`ShadowAnchorTable` 12 列暫代改成 `shadow_anchor.py` 依正式圖離線算（auto）。
  <br>**作者要做的**：Reimport `BloodlineTable`／`ShadowAnchorTable`、Sync Map Assets、實機看出手幀與大小；待辦見 TODO〈鬼母血統〉。
* [x] **新血統：鬼母 Yomiborn（鬼婆憑依(50%) → 鬼婆 → 伊邪那美）角色圖＋白貓隨從圖＋立繪＋成品瓶＋資料表（⏳ 未實機；序列圖暫代；`develop`、未 commit）**（2026-12-08，作者委託）
  ① **角色圖**（一階一階審）：一階＝作者自己用 GPT 調的版本（半張老鬼婆臉＋半張咬牙流淚的主角臉、灰紫老人手臂、破布婦人衣、菜刀），AI 只轉規範；二階＝作者設計稿轉規範，追加「只露一張小嘴」（無眼無鼻）、菜刀握法修正（刀口朝外、刀背靠腿）；三階＝作者設計稿轉規範，雙手空、白長手套、不透明布料、裙襬落地不攤開、**腳完全藏在裙裡（無腳角色，作者選 B）**；另設計三階隨從**白貓**（站姿基準圖）。定稿 → `ArtSource/Bloodlines/Yomiborn/{OnibabaPossession50,Onibaba,Izanami,IzanamiCat}.png`。
  ② **資料表**（只新增列）：表A 第 16 列（`DreamDramaId` 106）；表B 160～162（`BodyScale` 全 1、`WalkSpeed` 留空、五屬性佔位；162 `DreamWeaponId` **暫借 84**）；藥劑 3160～3162（TipStats／TipLore 照 GPT 概述）；血統池 3160；夢境台詞 drama 106／TalkGroup 103／DramaTalk 298／`lang:1020`「我是萬物最初的母親，亦是眾生最後的歸宿。」（GPT 概述原句）。
  ③ **立繪**：`Talk/Yomiborn/{OnibabaPossession50,Onibaba,Izanami}/` 各 6 情緒，全部窄版；`fit_talk_portrait.py --tall`，轉換面板要露臉所以整組平移（一階 `--cx 400`、二階 `--cx 360`、三階 `--cx 440`；二階憤怒那張動作太大單獨用 `--cx 430` 免得被畫布切邊）；`check_bloodline_portraits.py` FAIL 0。**作者定的立繪規則**：一階的主角半臉永遠是掙扎表情、情緒全由鬼婆半臉＋肢體表現（normal＝鬼婆冷笑）；二階無五官、只用嘴形＋肢體；三階無臉、只用節制的手勢。meta 照獵魔人、換新 guid。
  ④ **成品瓶** `Resources/UI/Icons/Items/positions/bloodline/bloodline_Yomiborn.png`（黑白交融液、白兜帽黑洞徽章、頸繫灰白粗布）。
  ⑤ **暫代**：序列圖一階←獵魔人 Hunter、二階←凡赫辛、三階←克蘇魯（只複製 png）；`AttackReleaseFrame` 跟著暫代圖填 10／16／1；`ShadowAnchorTable` 照抄 12 列成 `characters/yomiborn/*`——**正式序列圖到了：刪掉 12 列重算、重填出手幀**。
  <br>**這次的坑**（詳見 CHATGPT_IMAGE_WORKFLOW §7.10）：洋紅底滲進黑髮／黑皮膚變成暗紅細條（新工具 `clean_redspill.py`）；角色本身帶紫（一階鬼婆手臂）時去溢色會把手臂洗灰（`clean_magenta.py --strong-only`）；GPT 編輯常常拿錯底圖（指定 v3a 卻改 v3b）；表情差分一次要五張又全畫成開心，改成一次一張就全對。
  <br>**作者要做的**：Unity Reimport 上述 8 張 CSV；`Project Tools → Sync Map Assets`（新的 Talk／SequenceImage 資料夾）；作弊面板給 3160～3162 實喝看立繪揭示與成品瓶；AutoSprite 正式序列圖（白貓八組動作提示詞在對話裡給過）；三階專武、神格特效（白貓隨從的閒晃程式）之後再做。待辦見 TODO〈鬼母血統〉。

* [x] **攻擊序列圖第二輪：去特效、出手幀往後、大小調整（⏳ 未實機；`develop`、未 commit）**（2026-12-08，作者看過總覽後的 7 點）
  ① **去特效**（新規則：序列圖裡有特效，能移除就移除、不能就砍那張或請作者重繪，寫進 BLOODLINE §2、CHARACTER_SETUP、tools/art README）：毛殭第 12 張月牙跟身體分開 ⇒ `strip_fx.py island` 去掉；第 11 張月牙黏在爪子上、白毛跟月牙同色移不乾淨 ⇒ **砍掉**（出手幀 12 → 11＝去過特效的那張）。維達爾第 10、12 張白色刀光 ⇒ `lowsat 0.88 0.06`＋`island`（第一次用 0.7／0.15 把灰色的劍也吃掉了，收緊門檻才保住），出手幀仍 12。原圖備份 `TempImage/attack_fire_frame/backup_original_20261208/`。新工具 `tools/art/attack_release/strip_fx.py`。
  ② **出手幀往後**：築基期 4 → **7**、元嬰期 6 → **9**（手提起來合印那張；兩組各從昨天的備份搬回 4 張合印定格，否則出手後只剩 1 張就跳回站姿）、寄生體 4 → **5**（右手伸出）、玄狐 7 → **10**、獵魔人 8 → **10**、凡赫辛 6 → **10**（弩瞄準好那張）。
  ③ **收手太長**：蟲皇砍 14-25（剩 13 張）、克蘇魯砍 9-25（整段同一個姿勢，剩 8 張）。
  ④ **大小**：毛殭 `AttackScale` **0.89**（attack 整段蹲低、體積正規化放大 1.122 倍，原圖身體其實跟 idle 一樣大）；元嬰期／獵殺者／蟲皇 `BodyScale` ×1.1 ⇒ 1.21／1.43／1.32。砍圖、去特效後量 attack 體積，變化都在 ±0.5% 內。
  ⑤ 影子錨點 attack 列：克蘇魯／築基期／元嬰期 auto 重算，毛殭／維達爾／蟲皇 manual 只改張數。
  ⑥ **同日再校正**（作者：②的寄生體、凡赫辛還是不對）：**寄生體**第三次才對——第 4～5 張是背後觸手的刀刃揮過去，**右手直直伸到最遠是第 6 張**（全段右緣最遠 214px；第二輪的第 17 張是同一個姿勢）。中間試過「改用第二輪 14～23 張、出手幀＝原第 14 張」也是刀刃那張，作者截圖指出放開後播到的伸手姿勢才對 ⇒ 回到第一輪 1～13 張、出手幀 **6**，第二輪 14～23 張留在備份。⚠ 教訓：**「伸手」要看手／爪本體伸多遠，背後觸手、武器刀刃的揮擊不算**——量每張的右緣最遠處比肉眼看縮圖準。**凡赫辛**舉弩瞄準一段（10～15 張）後第 16 張發射、往後震（弩前緣後退 11px）⇒ 出手幀 **16**。寄生體 attack 體積不變、影子錨點 auto 重算。
  <br>**作者要做的**：見 TODO〈玩家攻擊動畫改成「出手幀」制〉（Reimport＋再跑一次 Sync）。

* [x] **路西法三階特效「六翼虛影」（⏳ Roslyn 編譯 0 錯誤〔編輯器＋打包〕、shader 未實機；`develop`、未 commit）**（2026-12-08，作者：背後三對翅膀後面出現對應的虛影，朝各自方向刺出放大、半透明，之後化成黑白羽毛往下飄落；黑翼紫光、白翼白金光；觸發同天狐；素材先請 GPT 畫）
  ① 新元件 **`Scripts/Gacha/BloodlineWingGhost.cs`**＋新 shader **`Resources/Shaders/BloodlineWingGhost.shader`**＋翅膀圖 **`Resources/VfxEffects/BloodlineWingGhost/wing_black.png`／`wing_white.png`**（GPT 1 次額度、洋紅底去背；跟原稿比對夠像，沒改用裁切）。
  ② 表B 新欄 **`WingStyle`**（第 40 欄）只填 112＝`LuciferWings`（其他列沒動）；`BloodlineTable`、`BloodlineSystem.ApplyGodhoodFx`（第 ⑭ 層）。
  ③ 模擬 `tools/art/bloodline_Angelborn/fx/sim_wings.py`（作者看 v1→v2：黑羽從「針葉」改寬、改質感）＋驗證 `port_check_wings.py`（遊戲版逐像素，左右面向都比過；比對時發現黑羽光暈在 Linear 空間太亮，shader 改 ×0.3）。GIF `TempImage/bloodline_Angelborn_fx/`。說明 BLOODLINE §5b〈`WingStyle`：六翼虛影〉。
  <br>**作者要做的**：Unity 編譯（新 shader 看 Console）、Reimport BloodlineTable 與兩張翅膀圖；作弊面板「血統」→ 路西法 → 變身，等 2～4 秒看第一次；左右轉身、邊走邊演都看一下。

* [x] **九尾天狐三階特效「九尾開屏」（⏳ Roslyn 編譯 0 錯誤〔編輯器＋打包〕、shader 未實機；`develop`、未 commit）**（2026-12-08，作者：類似克蘇魯觸手但換成狐尾，像孔雀開屏，開屏後每條尾巴分裂成櫻花瓣落下；定實體尾巴、繞過頭頂的大半圓、淡粉櫻花、落到腳底地面才淡出；看過模擬 GIF 後「如果能做得一樣就太棒了」）
  ① 新元件 **`Scripts/Gacha/BloodlineFoxTail.cs`**＋新 shader **`Resources/Shaders/BloodlineFoxTail.shader`**：九條實體狐尾從後腰開屏成大半圓 → 從尾尖往根崩解（前緣染粉）→ 每條 30 片櫻花瓣飄落、落地平躺淡出；每 20～30 秒一次。尾巴毛色與花瓣形狀全部程式算、不用貼圖；兩個 renderer（後層尾巴＋後方花瓣、前層落在腳前的花瓣）。
  ② 表B 新欄 **`TailStyle`**（第 39 欄）只填 102＝`NineTail`（其他列沒動）；`BloodlineTable`、`BloodlineSystem.ApplyGodhoodFx`（第 ⑬ 層）。
  ③ 模擬 `tools/art/bloodline_Qingqiuborn/fx/sim_tails.py`（GIF `TempImage/bloodline_Qingqiuborn/fx/nine_tails_v1.gif`）＋驗證 `port_check.py`（C#＋shader 翻成 numpy 逐像素光柵化，面向左右都比過，與模擬一致）。說明 BLOODLINE §5b〈`TailStyle`：九尾開屏〉。
  <br>**為什麼這樣做**：作者要「跟模擬一樣」，所以先寫模擬定稿，再把 C# 與 shader 逐行翻回 numpy 畫一次，確認翻成遊戲座標（y 往上、面向鏡射、網格 UV、外框寬）沒有出錯——shader 在 Unity 外編不了，這是交付前唯一能看到「遊戲版長什麼樣」的方法。
  ④ **尾巴造型重做**（同日，作者：櫻花沒問題，但尾巴太像白色的海帶）：改成原圖那叢尾巴的火焰／逗號形——長 1.2、最寬 0.40 身高，32% 處最寬後快速收成尖勾，九條同向順時針捲；拿掉平行毛流、毛溝與波浪邊，改成外亮內暗的體積漸層＋三筆往尾尖收攏的毛束線；扇面前端 8°→20°。元件與 shader 同步改；`port_check.py` 加 `gif` 參數，GIF 直接用遊戲版算式逐像素畫（`TempImage/bloodline_Qingqiuborn/fx/nine_tails_v2.gif`）；`sim_tails.py` 標為過期。Roslyn 重編 0 錯誤。
  ⑤ **加強厚度與毛茸茸**（同日，作者：沒有厚重感、毛茸茸的感覺，看起來是薄薄一片）：毛邊（往尾尖傾斜、成簇、末端漸透的毛尖）＋圓柱體光影＋短毛絲紋理＋尾巴之間的投影帶（網格多一層 kind 2）；拿掉硬外框。GIF `nine_tails_v3.gif`；Roslyn 重編 0 錯誤。
  <br>**作者要做的**：Unity 編譯（新 shader 看 Console 有沒有 shader 錯誤）、Reimport BloodlineTable；作弊面板「血統」→ 九尾天狐 → 變身，等 2～4 秒看第一次；左右轉身、邊走邊演都看一下。

* [x] **作弊面板新增「血統」分頁：任選血統直接變身（⏳ Roslyn 編譯 0 錯誤〔編輯器＋打包兩種〕、未實機；`develop`、未 commit）**（2026-12-08，作者：測血統每次都要等變身動畫＋血統轉移介面，測完一種還得重開編輯器才能測下一種）
  ① **作弊面板**（`UI/Panels/CheatPanel.cs`）新分頁「血統」：下拉選單（人類＋每個系列 1~3 階；清單排成一個系列一列 × 三階三格、超出高度用滾輪捲，綠字＝目前外型、金字＝選中）＋「變身」＋「還原」＋狀態列（目前外型／作弊變身／按還原會回到哪）。
  ② **`BloodlineSystem`**：新增作弊覆寫層 `SetCheatOverride`／`ClearCheatOverride`／`CheatOverrideId`，優先序 作弊 ＞ 夢境 ＞ 存檔；喝藥規則改讀新的 `RuleBloodlineId`（不吃作弊）；`TryDrink` 成功時順手解除作弊。不寫存檔、不播演出。
  ③ 說明 [BLOODLINE.md](BLOODLINE.md) §4〈作弊變身〉。
  <br>**為什麼這樣做**：血統系統是收斂式的（每幀比對存檔血統），直接呼叫 `SetBloodline` 下一幀就被打回去；改存檔又會讓角色定型、測完要重開。照夢境覆寫的模式疊一層，外型以外的東西（血統自帶效果、出手幀、神格特效）也會一起換，測的就是真的那一套。
  <br>**作者要做的**：Unity 編譯後進任一張圖，L →「血統」→ 選血統 →「變身」→ 關面板看；連換幾種、按「還原」、換圖後確認仍保留。

* [x] **玩家攻擊動畫改成「出手幀」制（⏳ Roslyn 編譯 0 錯誤、未實機；`develop`、未 commit）**（2026-12-07 晚，作者：照交接單做、中途不用問）
  ① **規則**：按下 → 第 1 張到出手幀壓縮在 `AttackWindupSeconds`（0.12 秒）內播完 → **出手幀那一刻才發射**；按住停在出手幀、後續發射照冷卻走不再舉手；放開播到最後一張。走路中不等；舉手到一半開始走 ⇒ 立刻射；收手中再按 ⇒ 跳回出手幀立刻射；舉手途中放開 ⇒ 照樣射（持續型作廢）；冷卻中按 ⇒ 跳提示不舉手；換武器／被控制／死亡／開介面／換地圖 ⇒ 這一發作廢。雷射／佛光到出手幀才生；集氣按下就舉手、放開才射。細則 [ACTORS_AND_COMBAT.md](ACTORS_AND_COMBAT.md)〈攻擊動畫怎麼播〉。
  ② **程式**：`PlayerController`（舉手 `BeginWindup`／`TickWindup`／`CancelWindup`、`NeedWindup`、`PreflightShot`〔舉手前先檢查會不會失敗〕、`ReleaseChargeShot`，`TriggerAttackPose`／`HandleVisuals` 改寫；新 Inspector **Attack Windup Seconds**；刪 Attack Anim Repeat While Held／Attack Anim Legacy Mode）、`PlayerAnimator`（`BeginWindup`／`SetWindupProgress`／`EnterRelease`／`AbortWindup`／`HoldAtRelease`／`IsHandUp`；攻擊一律播到最後一張；刪起訖幀與手填覆寫）、`PlayerSpriteLibrary`（`ComputeActionRange` 自動判斷整段刪除，變身預熱少掃一輪）、`BloodlineTable`（第 30 欄改 `AttackReleaseFrame`、`AttackReleaseFrameOf`）、`BloodlineSystem`（不再寫播放範圍）、`Editor/AttackAnimReport`（改印出手幀、標未填／超過總張數）。
  ③ **資料**：表B 第 30 欄 `AttackFrameRange` → **`AttackReleaseFrame`**，46 個血統全部填（AI 逐張看接觸表定）：人類 1、殭屍 3、毛殭 12、旱魃 8、覓血者 6、血伯爵 13、該隱 8、狼人 7、望月者 5、芬里爾 12、石像鬼 4、山嶽巨人 6、泰坦 9、築基期 4、元嬰期 6、化神期 8、蛟人 10、螭吻 8、應龍 8、龍奴 10、法夫納 11、尼德霍格 6、寄生體 4、獵殺者 7、蟲皇 5、鬼差 9、鍾馗 10、酆都大帝 14、靈狐 3、玄狐 7、九尾天狐 13、神諭者 7、天使 10、路西法 11、餓鬼 9、年 6、饕餮 4、機甲化身 8、機偶暴君 10、墨子 5、狂眷 9、深淵狂徒 17、克蘇魯 1、獵魔人 8、凡赫辛 6、維達爾 12。
  ④ **砍圖**（只砍出手幀之後的多餘動作；225 張連 .meta 搬到 `TempImage/attack_fire_frame/backup_original_20261207/`）：人類 8-25、殭屍 9-25、旱魃 17-25、覓血者 14-25、狼人 15-25、望月者 14-25、石像鬼 10-23（留最後兩張回蹲姿）、山嶽巨人 10-15、築基期 9-25、元嬰期 11-25（手訣定格）、尼德霍格 16-25、寄生體 14-23、獵殺者 17-18、鬼差 13-21、天使 11-16、餓鬼 17-25、年 17-25、饕餮 12-25、機甲化身 17-25、墨子 10-25（同一個定格）——多半是第二拳／第二刀／第二次揮擊。其餘 26 組整段保留（出手後是正常收手、或一直伸著手）。
  ⑤ **大小與影子**：砍完量 attack 體積中位數，只有旱魃偏 3.8% ⇒ `AttackScale` **1.04**（其餘 ±1.5% 內）；影子錨點 attack 列 auto 的 18 列用 `shadow_anchor.py` 重算、manual 的 2 列只改張數，尼德霍格重算被尾巴騙到（−34.5）改 manual −2；FamiliarAnchorTable 墨子 attack 點數截到 9。
  ⑥ **工具**：`tools/art/attack_release/attack_contact.py`（逐張接觸表）、`release_overview.py`（全血統總覽，產物 `TempImage/attack_fire_frame/release_overview.jpg`）。
  ⑦ **文件**：ACTORS_AND_COMBAT〈攻擊動畫怎麼播〉改寫、BLOODLINE §2（`AttackReleaseFrame`／`AttackScale`／`AttackAnimSpeed`、§7 7c）、PROBLEMS **G30**（G6／G9／G20 封存留存根）、交接單封存到 `archive/`、tools/art/README §2.7。
  <br>**為什麼難／通則**：發射與動畫要綁同一刻，舉手只能由發射方（PlayerController）推進，動畫元件自己計時會差一兩幀；走路中擺出手姿勢會把走路動畫打回第 0 張，所以走路中只記「按著」、停下才從出手幀接；砍圖會動到 attack 的大小正規化（G29），砍完一定要量。
  <br>**作者要做的**：見 TODO〈玩家攻擊動畫改成「出手幀」制〉（Reimport、Sync、實機清單、AI 沒把握的出手幀）。

* [x] **新手夢境恢復正常隨機＋維達爾夢境台詞換行**（2026-12-07 晚）：`DreamTutorialFlow.DebugForceBloodlineId` 152 → **0**。LanguageTable 1019 改成「在夢中，我是諸神不敢喚名的獵手`\n\n`吞神之獸亦將在我面前歸於沉默。」（作者：句號單獨掉到第二行很醜，要在「獵手」後換行、「吞神之獸」從第三行開始；英文沒動）。

* [x] **維達爾 `BodyScale` 1.872 → 1.56**（2026-12-07 晚，作者：恢復成放大 1.2 倍之前）。只改表B 152 這一格；`AttackScale` 0.89 是正規化之後的倍率、跟 BodyScale 無關，不用動。

* [x] **維達爾三階特效「夾縫閃爍」（⏳ Roslyn 編譯 0 錯誤、shader 未實機；`develop`、未 commit）**（2026-12-07，作者：身體像電視雜訊一條條平行區塊隨機消失、快全沒時再隨機恢復，身在兩個世界的夾縫；比照克蘇魯隔一段時間演一次；numpy 預覽後定粗細一致、走路也要演、閃爍錯位與殘留雜訊都要）
  ① **`Custom/SpriteFlash`** 新增 `_Rift*`（關閉時整段跳過）：身體照世界高度切 16 條等寬帶，消失帶只留零星雜訊點、閃爍帶左右錯位；頂點多傳世界座標。② **`HitReactionHandler.SetRift`／`ClearRift`**（寫進唯一的 MPB 寫入點 `ApplyPropertyBlock`）。③ 新元件 **`Scripts/Gacha/BloodlineRift.cs`**：每 20～30 秒一次，消失 1.2 秒→停 0.3 秒（上下各留一條）→恢復 1.5 秒，閃爍 0.15 秒。④ 表B 新欄 **`RiftStyle`**（第 38 欄）只填 152＝`Rift`；`BloodlineTable`、`BloodlineSystem` 第 ⑫ 層。⑤ 預覽 `TempImage/vidar_glitch/`。說明 BLOODLINE §5b〈`RiftStyle`〉。
  <br>**作者要做的**：Unity 編譯（SpriteFlash shader 會重編，看 Console 有沒有 shader 錯誤）、Reimport BloodlineTable；新手夢境目前固定維達爾，直接進去等 2～4 秒就會演第一次。

* [x] **化神期三階特效換成「身邊藍色電弧」（⏳ Roslyn 編譯 0 錯誤、未實機；`develop`、未 commit）**（2026-12-07，作者：參考圖那種在身邊交織閃現的電弧；本來想給維達爾，作者改成化神期、藍色，原本的特效拿掉）
  ① 新元件 **`Scripts/Gacha/BloodlineArc.cs`**＋新 shader **`Resources/Shaders/BloodlineArc.shader`**：身體橢圓上不斷生成短命鋸齒電弧（繞身弧 75%／往外火花 25%、偶爾分岔），每條 0.06～0.16 秒、閃現→閃爍→淡出，平時每秒 40 條＋每 0.8～2 秒爆一叢，前後兩層。全部程式產生、不用圖。樣式 `BlueArc`（加色藍電）／`BlackArc`（黑芯暗紅，留給維達爾）。
  ② 表B 新欄 **`ArcStyle`**（第 37 欄）：只填 52＝`BlueArc`，其他列留空；52 的 **`AuraVfxId` 37 → 清空**（青雷序列圖與 VfxTable 37 都還在，沒刪）。`BloodlineTable`（欄位＋解析）、`BloodlineSystem.ApplyGodhoodFx`（第 ⑪ 層）。
  ③ numpy 預覽 `tools/art/bloodline_SpiritRoot/fx/preview_arc.py`／`preview_arc.png`（第一版離身體太遠、太長、太稀，調成貼身版）。說明見 BLOODLINE §5b〈`ArcStyle`：身邊電弧〉。
  ④ **放慢到 1/4**（同日，作者：出現太頻繁、閃太快）：每秒生成 40 → 10、壽命 0.06～0.16 → 0.24～0.64 秒、形狀重抽 30 → 7.5 次/秒、爆一叢間隔 0.8～2 → 3.2～8 秒。**再減一半**（作者）：每秒 5 條、壽命 0.48～1.28 秒、重抽 3.75 次/秒、爆一叢 6.4～16 秒。**再加快 1/3**（作者）：每秒 6.67 條、壽命 0.36～0.96 秒、重抽 5 次/秒、爆一叢 4.8～12 秒（＝最初的 1/6）。
  <br>**作者要做的**：Unity 編譯、Reimport BloodlineTable；用化神期看（新手夢境目前固定維達爾，要看化神期就把 `DreamTutorialFlow.DebugForceBloodlineId` 改 52，或在廣場喝化神期藥劑）。

* [x] **誅魔之刃：維達爾專屬武器＋正式道具（連鎖飛劍＋黑色閃電）（⏳ Roslyn 編譯 0 錯誤、未實機；`develop`、未 commit）**（2026-12-07，作者規格：射出一道劍氣在怪物之間連鎖跳躍，夢境版跳 10 次＝共 11 隻、傷害不遞增不遞減、純黑中間一點暗紅、正式道具最初只能跳 2 次沒有其他能力、名稱「誅魔之刃」、GPT 畫 icon）
  ① **新外觀：Chain 模式的「連鎖劍氣」**——武器表新欄 **`ChainBladeStyle`**（只有 Chain 讀；空＝原本的瞬發閃電）。填 `BlackBlade` ⇒ `PlayerController.CastOneChain` 改呼叫新元件 **`Scripts/Weapon/ChainBladeStrike.cs`**：劍氣本體飛出去、打中後飛向半徑內下一隻沒打過的怪才結算（首段撞牆停、跳躍段穿牆、目標半路死了重找、同一隻不打兩次），殘影每 0.02 秒一道。規則欄位全部沿用連鎖閃電（`ChainCount`／`ChainRadius`／`AimConeAngle`／`Range`／多道），所以連鎖珠照樣有效；另讀配方 `Speed`、武器 `BulletScale`。`WeaponModeSpec`（欄位＋Chain 有效欄，工坊自動跟上）、`WeaponData`／`WeaponManager`、兩處武器拷貝（`PlayerAbilities`、集氣快照）、`MapManager` 換圖清掉、`PlayModeStaticReset`。
  ② **新 shader `Resources/Shaders/ChainBlade.shader`**（照 `BloodlineGhost` 的寫法）：墨黑劍氣照貼圖顏色、刃尾黑煙往後流並被煙啃（只啃半透明煙絲，刃尖保留——第一版把月牙上下兩條細長刃尖吃光了）、外圍**極淡**暗紅微光脈動。numpy 照抄預覽 `TempImage/weapon_zhumo/tools/preview_blade.py`。
  ③ **素材（ChatGPT 燃燈劫專案）**：劍氣底圖（洋紅底、黑色月牙劍氣＋一點暗紅）→ 去背用「alpha＝1−藍÷背景藍」、非暗紅像素一律轉無彩（直接扣背景會在黑裡浮出綠色）、四周留透明邊（煙擺動會把貼邊的刃尖推出畫布）→ `Resources/VfxEffects/ChainBlade/black_blade.png`（512×388）；icon（附既有 icon 與維達爾角色圖當參考：黑色鋸齒巨劍、劍格一顆小暗紅寶石）→ `UI/Icons/Equipment/icon_zhumo.png`（500×500）。兩張都「圖像生成失敗」一次，補一句短請求就出來（CHATGPT_IMAGE_WORKFLOW §7.8 的老坑）。
  ④ **資料**：配方 98（正式：跳 2、半徑 5、射程 10、速度 16、冷卻 1）／99（夢境：跳 10、半徑 6、射程 12、速度 18、冷卻 0.8、首目標鎖定 25°）；武器 83「誅魔之刃」（傷害 40、大小 1）／84「誅魔之刃(夢境)」（傷害 80、大小 1.3），擊中特效 57 血濺（只在生物身上播）、耗魔 0（同其他專武）；ItemTable **83 誅魔之刃**（正式道具，沒進抽選池）；表B 152 `DreamWeaponId` 60→**84**。只新增列與表頭欄，其他列沒動。
  ⑤ **外觀改版（同日，作者：「不要半月型的劍氣，用黑劍本身貫穿跳躍，像一道快速的黑色閃電」）**：樣式 `BlackBlade`（月牙劍氣）退役、圖移到 `TempImage/weapon_zhumo/retired/`；新樣式 **`BlackSword`**＝icon 那把黑劍轉水平（PCA 找劍軸、轉 −45.5°）、壓成墨黑、劍格寶石留暗紅 → `Resources/VfxEffects/ChainBlade/black_sword.png`（652×177）。`ChainBladeStrike` 樣式改成設定物件 `Styles`（貼圖、長度倍率 1.35、跳躍速度倍率 1.6、插住停留 0.035 秒、殘影間隔、要不要拉長、要不要畫閃電、shader 參數覆寫）；速度大增（配方 98/99 `Speed` 16/18 → 50/55，跳躍段最低 40）。**黑色閃電**＝新內部類別 `BoltTrail`＋新 shader **`Resources/Shaders/ChainBolt.shader`**（黑芯＋極淡暗紅外圍、premultiplied）：每一段飛行畫主幹＋細副線＋短分岔，頭跟著劍走、到了 0.22 秒閃爍淡掉，形狀每秒重抽 30 次。⚠ 沒借 DipanVfx 的 `BeamVisual` 電弧：那套 shader 純加色（alpha 輸出 0），加黑＝沒加。預覽 `TempImage/weapon_zhumo/tools/preview_bolt.py`。ItemTable 83 說明改「擲出黑劍，如黑色閃電般在敵人之間連鎖貫穿 2 次」。
  ⑥ **競技場測試武器 908「測試・誅魔之刃」**（同日，作者：要在競技場從物品欄裝備看效果，夢境不好細看）：WeaponTable 908 抄 84（配方 99、跳 10 次、BulletScale 1.3、BlackSword）＋ItemTable 908（icon_zhumo）；GM 區間 900～999 ⇒ 不進抽選、傷害＝每下目標最大血量 10%（`GmWeapons`）。拿法：作弊面板（L）給道具 908／83，或「取得所有武器」。ItemTable 83 補齊欄數（比照 907）。
  ⑦ **放慢**（同日，作者實測：太快看不清劍刃穿越）：配方 98／99 `Speed` 50／55 → **28／30**；`BlackSword` 跳躍倍率 1.6 → **1.4**、插住停留 0.035 → **0.06 秒**；跳躍段最低速度 40 → 20。夢境版跳 10 次全程約 0.9 → 1.8 秒。**再放慢一次**（作者：再慢一點）：`Speed` → **18／20**、跳躍倍率 → **1.2**、停留 → **0.09 秒**、最低速度 → 12；全程約 3 秒。
  ⑧ **修「黑劍插在怪身上不跳、一陣子才消失」**（同日，作者回報）：PROBLEMS **B7 再犯**——首段 `CircleCast`／找下一隻 `OverlapCircleAll` 都會略過起點就重疊的怪（`queriesStartInColliders=false`），劍追進鎖定那隻中心原地抖到飛滿射程。`FindNearest` 改成 OverlapCircleAll＋怪物登記表 `ClosestPoint` 兩路合併、首段每幀先貼身檢查、排除已死的怪；**沒下一隻可跳／打完最後一隻 ⇒ 插在怪身上 0.07 秒就消失、不往前滑**（`EndFadeTime`，作者：沒得跳就早點消失；撞牆／飛滿射程仍是 0.18 秒＋前滑）；安全網：單段跳躍超過 1.2 秒就收掉。Roslyn 三組態 0 錯誤。
  ⑨ **再放慢一倍**（同日，作者）：`Speed` 18／20 → **9／10**、跳躍段最低速度 12 → 6；全程拉長後原本的安全上限會誤砍 ⇒ `MaxLife` 6 → 12 秒、單段上限 1.2 → 2 秒。夢境版跳 10 次全程約 5 秒。
  ⑩ **作者定版**（同日）：**基礎武器 83／配方 98 維持跳 2 次、速度 9**（就是剛剛放慢後的手感）；**維達爾專武 84／配方 99（測試 908 同配方）改成一次 3 把、每把跳 5 次、速度 20（基礎的兩倍）**——`SplitLv` 2（＝1＋2 把）、`SpreadSpacing` 30（扇形 60°，讓 3 把各自的 25° 鎖定錐錯開）、`ChainCount` 10 → 5。**新手夢境固定維達爾**：`DreamTutorialFlow.DebugForceBloodlineId` 0 → 152。順手修 `WeaponModeSpec` Speed 標籤殘留的「×1.6」→「×1.2」。
  <br>**作者要做的**：見 TODO〈誅魔之刃〉。

* [x] **「弒魔」系列改名「獵魔人血統」（Key `Slayerborn` → `Hunterborn`）；一、二階攻擊完整播放；維達爾攻擊縮小（⏳ Roslyn 編譯 0 錯誤、未實機；`develop`、未 commit）**（2026-12-07，作者三點委託）
  ① **改名**：系列顯示名 `弒魔`→`獵魔人`、英文 Key `Hunterborn`（`-born` 慣例，字面＝獵魔人血統；作者要 AI 挑）。資料：BloodlineSeriesTable 15、BloodlineTable 150～152 `SpriteFolder`＋備註、ItemTable 3150～3152 名稱（`1階獵魔人血統藥劑`…）、BaseBloodRoll／DramaTable 備註、ShadowAnchorTable 12 列鍵 `characters/hunterborn/*`。資料夾（連 .meta 一起改名、GUID 不變）：`GameAssets/.../SequenceImage/Hunterborn`、`Talk/Hunterborn`、成品瓶 `bloodline_Hunterborn.png`、`ArtSource/Bloodlines/Hunterborn`、工作夾 `TempImage/bloodline_Hunterborn`。地圖：MainLobby／GuessLobby 觸發點名稱裡的「弒魔」改「獵魔人」、演出 `talk_slayer`→`talk_hunter`（validate 0 錯誤）。文件 7 份全面替換。**沒動**：LanguageTable（玩家看得到的台詞本來就沒有「弒魔」）、地圖條件（用編號 `series:15`）、存檔（記 Id）、StreamingAssets（Sync 產生、會自己清舊資料夾）。
  ② **一、二階攻擊完整播**：BloodlineTable 150／151 `AttackFrameRange` 先填 `1-25`，作者回報「武器先飛出去、手才抬起來」（子彈按下當下就生、起點被拉回第 1 格起手）⇒ 改 **`8-25`**／**`6-25`**：起點＝手已舉起對準那格（獵魔人 #8 單手舉弩、凡赫辛 #6 弩端平），一路播到最後。
  ③ **維達爾攻擊縮小**：BloodlineTable 新欄 **`AttackScale`**（第 36 欄，留空＝1；只填 152＝`0.89`）＋`BloodlineTable.AttackScaleOf`＋`PlayerAnimator.ResolveTiles` 乘上去。原因與為什麼縮圖沒用見 [PROBLEMS.md](PROBLEMS.md) **G29**；欄位說明 [BLOODLINE.md](BLOODLINE.md)〈`AttackScale`〉。
  <br>**作者要做的**：見 TODO〈獵魔人血統改名＋攻擊調整〉（Reimport 六張表、編譯、**Sync Map Assets**）。

* [x] **獵魔人三階正式序列圖整理：攻擊特效幀、各動作大小、影子錨點（⏳ 未實機；`develop`、未 commit）**（2026-12-04，作者換上 AutoSprite 正式圖後委託）
  ① **特效幀**：獵魔人 attack #16 擦掉飛走的箭（分離的連通塊）、#15（光痕黏在弩上）改成擦好的 #16；凡赫辛 #15、#16 弩口火光疊在身上擦不掉 → 換成 #14、#17（姿勢幾乎一樣，幀數與節奏不變）；維達爾 #07～#09 劍殘影／劍飛離手 → **整張拿掉**（25→22 幀，舉劍直接接斬下；搬到 `TempImage/bloodline_Hunterborn/seq/removed_vidar_attack/`，連 .meta，要還原搬回去即可）。
  ② **大小**：照遊戲算法量（idle 第一幀定絕對高、walk／attack 對齊 idle 體積、dead 用 idle 倍率）。凡赫辛 idle 畫成其他動作的 1.46 倍、腳底低 36px ⇒ dead 會縮成 0.68 倍、換動作腳底會跳 → idle 以腳底縮 **0.685**、腳底對齊 dead（195）。維達爾 dead 腳底比 idle 高 9px → 下移對齊。獵魔人四個動作本來就一致，沒動。
  ③ **維達爾 `BodyScale` 1.3 → 1.56 → 1.872**（後者＝作者同日實機看後要求「放大 1.2 倍」）：idle 把扛在肩上的巨劍算進身高（169px，人約 141px），不補的話整隻人只有設定的 0.83 倍、比凡赫辛還小（PROBLEMS **G28**，新增）。
  ④ **影子錨點**：刪掉照抄古神的 12 列，用 `shadow_anchor.py` 依整理後的圖重算；維達爾 attack 揮完劍尖落在腳底帶被當成一隻腳（AnchorX +16）→ 遮掉劍重算、標 `manual`。
  ⑤ 原圖整包備份 `TempImage/bloodline_Hunterborn/seq/backup_original_20261204/`；量測／總覽工具 `TempImage/bloodline_Hunterborn/tools/seq_measure.py`、`seq_sheet.py`，模擬圖 `seq/ingame_sim.jpg`。
  <br>**作者要做的**：Sync Map Assets；Reimport BloodlineTable、ShadowAnchorTable；作弊面板 L →「動作」看三階大小與影子（TODO〈獵魔人血統〉）。

* [x] **血狂之爭：獵魔人血統直接走隱藏線＋邪佛發劇本加接受確認與血統台詞（⏳ Roslyn 編譯 0 錯誤、地圖驗證 0 錯誤、未實測；`develop`、未 commit）**（2026-12-04，作者：「你繼續往下做吧，整個做好我一起驗證」＝交接檔 B、C 兩項）
  ① **血狂之爭（B）**：系列 15 進和談大廳 → 互嗆中察覺獵魔人 → 兩族首領聯手 → **不跳選邊**、接現有拒選線（圍攻 → 長廊伏擊 → 雙首領 → S 證明，戰鬥不動）。台詞兩組（一、二階憤怒仇視／維達爾憤怒帶畏懼），三處各兩份：和談察覺（drama 94／96）、表態（95／97，取代「牆頭草」那段 46）、回程攔截（98／99，取代 77）。地圖：MainLobby 加 4 顆觸發＋2 段演出（`talk` 的複本）、改 3 顆條件；GuessLobby 加 2 顆、改 1 顆。字串 3066–3086。細節 [bloodfang/SCRIPT.md](bloodfang/SCRIPT.md) §3.4c。
  ② **邪佛發劇本（C）**：`SelectScriptPanel` 按領取 →（血統對應時）邪佛先講一句 → `ConfirmPopup` 確認；✗／ESC 取消；同一次發牌每張只講一次；新手那次（`Main_Square` 的 `selectScript` 勾新參數 `noConfirm`）照舊按了就領。台詞放在劇本道具 ItemTable 新欄 **`BuddhaLines`**（`條件=dramaId;…`，左邊先比，條件走 `AppearCondition`）——不用新表、Unity 不用另外接線。105 血狂之爭填了六句（三階各自一句：該隱／血族／芬里爾／狂族／維達爾／獵魔人凡赫辛），字串 13001（確認）、13011–13016。細節 [SELECT_SCRIPT.md](SELECT_SCRIPT.md) §2.5。
  ③ **程式**：`SelectScriptPanel`（`OnClickClaim`／`AskConfirm`／`PickBuddhaDrama`／`TryPlayBuddhaTalk`）、`ItemData`／`ItemDatabase`（`BuddhaLines`）、`TriggerChain.ExecuteSelectScript`（讀 `noConfirm`）、地圖編輯器 `TriggerType.cs`＋`triggerTypes.json`（新勾選）。
  ④ **編譯**：Unity dll 取自 `TempImage/cbuild_20261125.tgz`、套件 dll 取 `Library/ScriptAssemblies`（Ballistics／DipanVfx 用 Unity 編好的、沒從原始碼編），主遊戲帶／不帶 `UNITY_EDITOR` 兩次＋Editor，全部 0 錯誤；地圖編輯器沒編（只多一個參數宣告）。
  <br>**交接檔 D4（三階要不要有自己的一句）AI 自己定了「要」**：血狂之爭本身就分三階（該隱／芬里爾有專屬劇情），邪佛也分；作者不要的話把 `BuddhaLines` 裡 `bloodline:` 那幾組刪掉就好。
  <br>**作者要做的**：見 TODO〈獵魔人 × 血狂之爭／邪佛發劇本確認〉（Reimport 四張表、重開地圖編輯器、Sync，實測步驟寫在那裡；邪佛確認要暫時改圖才測得到）。

* [x] **新血統：獵魔人 Hunterborn（獵魔人 → 凡赫辛 → 維達爾）資料表＋立繪＋成品瓶（⏳ 未實機；序列圖暫代；`develop`、未 commit）**（2026-12-03，作者委託、作者不在場時完成後半段）
  ① **角色圖**（作者一階一階審過）：獵魔人 v1、凡赫辛 v6（作者自己的設計稿，約 5.5 頭身厚塗）、維達爾 v4（面具、插地巨劍、狼頭左肩甲）→ `ArtSource/Bloodlines/Hunterborn/`。
  ② **資料表**：表A 第 15 列（`DreamDramaId` 93）；表B 150～152（`BodyScale` 1／1.2／1.3、`WalkSpeed` 留空、五屬性佔位照 GPT 概述；152 `DreamWeaponId` **暫借 60 萬劍歸宗**）；藥劑 3150～3152（TipStats 照 GPT、TipLore 由 AI 依冷鋼灰藍液體改寫）；血統池 3150；夢境台詞 drama 93／TalkGroup 90／DramaTalk 262／`lang:1019`「在夢中，我是諸神不敢喚名的獵手，吞神之獸亦將在我面前歸於沉默。」（AI 擬句，作者可改）。只新增列，既有列沒動。
  ③ **立繪**：`Talk/Hunterborn/{Hunter,VanHelsing,Vidar}/` 各 6 情緒，全部窄版 1024×1536，`fit_talk_portrait.py --tall`；`check_bloodline_portraits.py` FAIL 0、WARN 3（表情動作造成的內容框差，sheet 看過臉都在框上方、沒跳）。meta 照克蘇魯的匯入設定、換新 guid。
  ④ **成品瓶** `Resources/UI/Icons/Items/positions/bloodline/bloodline_Hunterborn.png`（＋meta）。
  ⑤ **暫代**：序列圖三階複製古神（狂眷／深淵狂徒／克蘇魯，沒帶 .meta）；`ShadowAnchorTable` 照抄古神 12 列成 `characters/hunterborn/*`——**正式序列圖到了要刪掉重算**。
  <br>**表情差分這次的坑**：獵魔人補畫四張時 GPT 先畫成 2×2 一張，要它分開後改成一次只給一張；逐張補畫的人物**比原圖小一號**，`align_diff.py` 的恆等保底把縮放擋掉 ⇒ 新工具 `TempImage/bloodline_Hunterborn/tools/scale_diff.py`，用直立姿勢（憤怒）的身高比求共同倍率 1.12 套四張（見 CHATGPT_IMAGE_WORKFLOW §7.9）。
  <br>**作者要做的**：Unity Reimport 上述 CSV（BloodlineSeriesTable／BloodlineTable／ItemTable／BaseBloodRoll／DramaTable／DramaTalkTable／LanguageTable／ShadowAnchorTable）；跑 `Project Tools → Sync Map Assets`（新的 Talk／SequenceImage 資料夾）；作弊面板給 3150～3152 實喝一輪看立繪揭示與成品瓶；AutoSprite 正式序列圖；專屬武器、神格特效之後依外型再訂。待辦見 TODO〈獵魔人血統〉。

* [x] **被動武器改成「加裝技能」：應龍水珠＝GemTable 的一種效果（⏳ Roslyn 編譯 0 錯誤、未實測；`develop`、未 commit）**（2026-12-03，作者定：所有效果都是可拆裝的單位，一件裝備帶某個效果＝裝了那顆珠子；見 [PASSIVE_WEAPON.md](PASSIVE_WEAPON.md) §2）
  ① **作者拍板**：等級＝每次出手射幾道（lv1 一道）；應龍護身符＝護身符＋應龍水珠 lv1，所以算良品；應龍血統也改成自帶 lv1，跟裝備的等級相加（血統＋護身符＝一組水珠射兩道，不再是兩組）。
  ② **資料**：GemTable 表尾新欄 `PassiveWeaponID`＋新列 **40 應龍水珠**（珠寶類、指到 WeaponTable 72）；ItemTable 表尾新欄 **`InnateFx`**（模板自帶的內建效果），503 填 `40@1`、原本的 `PassiveWeaponIds` 清空；BloodlineTable 62 的 `PassiveWeaponIds` 清空、`Effects` 填 `應龍水珠:1`。其他列都沒動、沒補值。
  ③ **程式**：`PassiveWeaponSet` 多一個來源（全身效果等級＋血統 `Effects` 裡的被動武器效果，同種相加只出一把）；道數用 `PlayerAbilities.AddParallelLanes` 加在解析後的拷貝上；`ItemQuality.RollAffixes` 最先放模板自帶的效果（算進品質）；`StatusSpec.ParseEffects` 多一個 `statusOnly` 參數讓血統 `Effects` 能放非狀態效果。
  <br>**道數為什麼直接加、不經平行效果的查表**：作者的定義是「lv n＝n 道」，跟平行珠的曲線無關；而且身上沒有任何效果時 `Resolve` 會回**表格原件**，在那上面改欄位會污染全遊戲（怪物也讀同一份配方）——所以 `AddParallelLanes` 要自己判斷「拿到的是不是原件」再拷貝。
  <br>**被動武器效果刻意不進隨機骰池**：珠寶類現在只有它一種，放進去的話每顆隨機戒指都可能骰到一組水珠。要開放拿掉 `ItemQuality.CanRoll` 那一行。
  <br>**舊欄 `PassiveWeaponIds` 沒刪**：程式照讀（相容），但兩張表都清空了，文件標成不要再用。
  <br>**作者要做的**：Unity 編譯；Reimport GemTable、ItemTable、BloodlineTable；作弊面板**新給一件** 503（舊的那件沒有內建效果、不會有水珠），照 PASSIVE_WEAPON §6 測。

* [x] **雙武器系統：兩把武器、Q 鍵／背包頁籤切換（⏳ Roslyn 編譯 0 錯誤、未實測；`develop`、未 commit）**（2026-12-03，作者委託）
  ① **設計**：不加第二個武器欄，改成「**武器欄永遠是手上那把，另一把在資料層待命，切換＝互換**」（`InventorySystem.SwapWeapon`）——讀武器欄的既有程式（發射、能力容器、被動武器、鍛造鎖、柴房教學、存檔選擇畫面、佛燈光圈）一行都不用改，而且「待命那把的珠子不算全身」自動成立（它不在 `EquippedItems()` 裡）。評估過但沒採用的另一條路是加 `EquipSlot.Weapon2`：`d.EquipSlot == slot` 的比對散在拖放、鍛造、兌換、品質分類各處，每一處都要補「武器也能進 Weapon2」。
  ② **作者拍板**：待命那把的珠子與內建效果不算全身；兩把冷卻各自獨立（待命時照樣倒數）；兩把環繞型並存；HUD 顯示與教學先不做。
  ③ **程式**：`InventorySystem`（待命武器、`SwapWeapon`／`SetActiveWeaponSet`／`GetWeaponOfSet`、存讀檔、`HasAnyItem`／`HasAnywhere`）、`InventoryDTO`（三個新欄，舊存檔相容）、`SaveManager.FindOwnedStack`（補找待命那把）、`PlayerController`（Q 鍵 `TrySwapWeapon`、`_standbyFireTimer`＋`TickFireTimers`、環繞彈改成一把一組 `_orbitalGroups`＋`PruneOrbitalGroups`、切換時連擊與集氣作廢）、`InventoryPanel`（I／II 頁籤、背包開著按 Q、鐵砧借放中擋切換）。語言表 4021、9003、9004。
  ④ **武器欄版面**：底圖的大武器格用補丁 `inventoryPanel_WeaponBox`（280×312）蓋掉，換成等比縮 0.855 倍的格、上方騰出一條放頁籤（頁籤圖沿用裝備／消耗品那兩張）。補丁是 PIL 合成的：暗底基色取四周底圖中位數、紋理取格內乾淨暗底的高頻（第一版直接拼貼格外暗底，帶進低頻漸層變成直條紋；第二版取樣區含到格角裝飾，鏡像平鋪後冒出小菱形殘影）。腳本與模擬圖在 `TempImage/dual_weapon/`。
  ⑤ **順帶的行為改變**：武器被卸下／換掉時，它放出去的環繞彈會跟著收（以前會留到到期）——不收的話 `LifeTime` 留空的環繞武器可以輪流裝上去無限疊。
  ⑥ **編譯**：這次拿不到 Unity 安裝的 dll（`~/Downloads/UnityManaged_*` 申請不到），改用 **`Builds/Windows_Test/DipanProject_Data/Managed/` 裡打包時留下的 dll** 當參考，Roslyn 把主遊戲（不含 Editor 資料夾）＋Ballistics＋DipanVfx 一起編，0 錯誤。⚠ 只編了「沒有 UNITY_EDITOR」這一種；Editor 組件與 `#if UNITY_EDITOR` 區塊沒編到（這次沒改到它們）。包：`TempImage/dual_weapon/cbuild_20261203.tgz`。
  ⑦ **同日作者改制：珠子跟著部位走**——珠寶只能鑲「珠寶類」（新的第四類 `GemTarget.Jewelry`，目前一顆都沒有），攻擊類效果因此只會出現在武器上 ⇒ 每把武器的強度只看它自己，裝備與珠寶不對武器起作用。程式只改「誰能長／鑲什麼」（`ItemQuality.ClassAllows`／`CheckSocket`＋`SocketBlock.WrongClassJewelry`、`ForgingPanel` toast 4022、`GemData.IsJewelryClass`），**能力容器沒動**：原本以為要把 `PlayerAbilities` 改成「攻擊類只看武器自己」，其實入口擋住之後「全身相加」對攻擊類自然就等於手上那把，被動武器（作者確認照舊吃全身）也不用另外處理。舊存檔不處理（作者：還沒上線）。改完再編一次 0 錯誤。
  文件：INVENTORY〈雙武器〉、EQUIPMENT §2.4、GEM_SOCKET §3、PASSIVE_WEAPON、STATUS_EFFECT、ACTORS_AND_COMBAT、SAVE_SYSTEM、AGENTS 路由表、TODO〈雙武器與珠子改制〉。
  **同日順手**（作者要求）：`PROGRESS.md` 第四次封存（322KB → 64KB，217 條搬去 archive、索引補上，逐條 md5 比對過一字未改）。
  <br>**作者要做的**：Unity 編譯（看 Console）；Reimport LanguageTable；新圖 `inventoryPanel_WeaponBox.png` 第一次匯入會自動套 UI 設定；照 TODO〈雙武器與珠子改制〉第一、二條實機驗收。

* [x] **新手夢境：第 3 波清光後等 1.2 秒才開 drama 42**（2026-11-25，作者：怪物明明還沒死卻觸發對話）：其實是被古神黑洞打死的怪——死亡當下就記擊殺、觸發鏈立刻開對話，而對話面板暫停遊戲（timeScale 0），捲入殘影（`SuckInDeathFx`）和黑洞都停在第一格，看起來像怪還站著。`DreamTutorial_Square` 觸發鏈「怪物出生點3 → **等捲入演出**（`wait` 1.2 秒，targets＝打完小怪後對話）→ 打完小怪後對話」；1.2＝黑洞打完還在 1 秒＋捲入 0.6 秒都跑完。三份地圖（GameAssets／MapEditor／StreamingAssets）同步。

* [x] **邪佛手掌 Buddha_Hand（MonsterData 34）`Controllable` → 0**（2026-11-25，作者：新手夢境最後的佛掌會被古神黑洞吸住，好笑）：比照頭目免疫行動控制（骨牢、暈眩、冰凍、減速、束縛／黑洞拖曳），黑洞只扣血。⚠ 這隻怪所有出場處（不只夢境）都一起免疫。Reimport MonsterData。

* [x] **克蘇魯：體型 ×1.1、新手夢境固定克蘇魯、古神黑洞改成繞身一圈 6 個（⏳ Roslyn 編譯 0 錯誤、未實測）**（2026-11-25，作者）
  ① 表B 142 `BodyScale` 1.2 → **1.32**。② `DreamTutorialFlow.DebugForceBloodlineId` 132（墨子）→ **142**（測完要改回 0，見下方 ⚠ 條）。
  ③ 配方新欄 **`CastRingRadius`／`CastCount`**（GroundCast 專用；RecipeTable 插在 SummonAtCursor 之後＝`WeaponModeSpec` 的欄序，其他列留空）：&gt; 0 時不看滑鼠、以施放者腳底為圓心、半徑 × BulletScale 排一圈，第一個在正上方。配方 97 填 **4.8／6**（作者：原尺寸、六個剛好相鄰；每個各自 150）。`PlayerController.ShootGroundCast`、`RecipeEntry`、`WeaponModeSpec`（武器工坊看得到）。測試武器 907 同配方。文件：RECIPE_DESCRIBE、BLOODLINE §5d、GROUND_EFFECT〈黑洞〉。
  <br>**作者要做的**：Unity 編譯；Reimport RecipeTable、BloodlineTable。

* [x] **古神第三階改名：古神之嗣 Eldritch Scion → 克蘇魯 Cthulhu**（2026-11-25，作者）：表B 142 `Key`=Cthulhu／`DisplayName`=克蘇魯／`SpriteFolder`=Eldritchborn/Cthulhu；序列圖、對話立繪、StreamingAssets 三處資料夾（含 .meta）改名、catalog.json 108 筆路徑、ShadowAnchorTable 鍵 `characters/eldritchborn/cthulhu/*`、`ArtSource/Bloodlines/Eldritchborn/Cthulhu.png`；表A 系列說明、BaseBloodRoll 備註、DramaTable 92 名稱、地面特效 11 名稱、程式註解、BLOODLINE／GROUND_EFFECT／TODO 同步。序列圖檔名（`EldritchScion-iso_…`）沒改（程式只看資料夾）；之前的 PROGRESS 條目保留舊名。**作者要做的**：Reimport 改過的表、跑 Sync Map Assets。

* [x] **古神四項修正＋對話立繪規格重寫（窄版／寬版）（⏳ Roslyn 編譯 0 錯誤、未實測；`develop`、未 commit）**（2026-11-25，作者回報）
  ① **深淵狂徒** `BodyScale` 1→**1.4**、`AttackFrameRange`=**1-25**（攻擊沒播完：25 幀＝蓄力 #1-14／撲擊 #15-18／收招 #19-25，自動判斷停在撲擊峰值）。
  ② **深淵狂徒對話立繪右下缺一塊**：AI 修機偶暴君時自訂「腰線以下手腳不能露出對話框」並標成作者規則（作者：從沒定過；寬版本來就常露框外——天使／路西法／年／九尾天狐露約 490px），照它把框外的腳淡掉，又為了「腰對腰線」把人縮小（腳懸空）。重排成「最高點＝頭頂線、**最低點＝畫布底**、不切不淡」（`--cx 630`）。PROBLEMS **G27**；G26 加更正。
  **規格重寫**：CHARACTER_ART_SPEC **§2.0**（窄版／寬版同一套：對齊線、畫面上看得到哪裡〔含作者螢幕 1780×931 的 UI 可見頂 ≈1041〕、框外規則、轉換面板窄窗、寬版要作者指定、表情差分）；BLOODLINE〈主角立繪驗證〉、CHATGPT_IMAGE_WORKFLOW 更正。新工具 `tools/art/art_remake/tools/fit_talk_portrait.py`（照規格重排）、`audit_talk_portraits.py`（全體盤點）；`check_bloodline_portraits.py` 拿掉「露出框外」WARN、加「腳懸空」FAIL／「長版貼畫布邊」WARN、頂端改用作者螢幕可見頂（sheet 畫橘線）。全體盤點只剩機偶暴君懸空（候選圖在 TempImage，待作者決定）。
  ③ **古神之嗣** `BodyScale` 1→**1.2**；**walk／attack 影子往後跑**＝ShadowAnchorTable 換正式圖後幀數相同（25）沒重算、沿用天使（有翅膀）的錨點 ⇒ 刪掉 5 列暫代殘留（狂眷 attack／dead、深淵狂徒 attack、古神之嗣 walk／attack），**作者跑「計算影子錨點」補回**。
  ④ **古神黑洞拖向中心**：地面特效新欄 `PullSpeed`（只填 11＝2）；出現時上了束縛的怪，存在期間腳底被拖向中心（越近越快、到了停），**面向不變、照樣原地播走路**；頭目不會被拖。`GroundEffectInstance.TickPull` → `MonsterController.PullToward`（束縛分支套用）。文件：GROUND_EFFECT〈黑洞〉、STATUS_EFFECT、BLOODLINE §5d／§8。
  <br>**作者要做的**：Unity 編譯；Reimport BloodlineTable、ShadowAnchorTable、GroundEffectTable；跑「計算影子錨點」；Sync Map Assets（立繪換了）。

* [x] **古神之嗣神格特效「虛空觸手」（⏳ Roslyn 編譯 0 錯誤、未實測；`develop`、未 commit）**（2026-11-25，作者委託：「三階角色背後有虛化的章魚觸手往周邊拍打」）
  ① **動作迭代 10 版模擬**（numpy 合成 GIF/MP4，`tools/art/bloodline_Eldritchborn/fx/sim3.py`）：拍地版（v1～v4）→ 作者改成「不用打地面，像活章魚被拿著想掙脫」→ 空中亂舞（v5）→ 「沒有大力甩脫的力道」→ **甩鞭**（v6～v7，角度更大更快）→ 速度放慢一半（v8 定稿）。規格：左右各三條、每 20～30 秒隨機出現、凝結 0.3 秒＋亂甩 3 秒（每次重新亂數）＋從尖端溶解 0.5 秒、只看時間、只是特效。
  ② **觸手皮**：ChatGPT 產左右無縫觸手段（青綠肉＋粉色吸盤），逐欄輪廓去背＋4 週期交叉淡化 ⇒ `Resources/VfxEffects/BloodlineTentacle/tentacle_skin.png`（Wrap U Repeat）。
  ③ **程式**：新元件 `Scripts/Gacha/BloodlineTentacle.cs`（每幀建六條帶子網格＋殘影；甩鞭＝根部角度序列、每節延遲取樣）、新 shader `Resources/Shaders/BloodlineTentacle.shader`（電龍帶子貼皮＋幽靈煙霧密度圖虛化）；表B 新欄 **`TentacleStyle`（索引 34）**，只有 142 填 `EldritchVoid`（其他列不補）；`BloodlineSystem` 掛第 ⑩ 層。文件：BLOODLINE §5b〈`TentacleStyle`：虛空觸手〉、§8。
  <br>**作者要做的**：Unity 編譯、Reimport BloodlineTable；變古神之嗣等 2～4 秒看第一次。

* [x] **古神黑洞：出現束縛、延時單擊、致死捲入（⏳ Roslyn 編譯 0 錯誤、未實測；`develop`、未 commit）**（2026-11-25，作者定規格：一出現拉住附近的怪、原地表演走路不能攻擊；動畫播到一半扣一次血；會死的旋轉變小被吸進去，不會死的扣血後恢復行走；頭目不定住、只扣血、正常死亡）
  ① **新狀態「束縛」**（StatusEffectTable 12，`Attribute=Bind`）：控制類、鎖移動攻擊、怪物原地播 walk（`StatusController.IsBoundWalk`→`MonsterController` 控制分支直接 `SetState(Walk)`）；施加可覆寫時間（`StatusSystem.Apply(..., durationOverride)`）。語言 12012／12032。
  ② **地面特效三個通用欄**（GroundEffectTable 表頭新增，舊列留空）：`SpawnStatus`（出現瞬間給圈內、時間＝特效存在時間）、`DamageDelay`（延時單擊一次）、`SuckInKill`（致死捲入）。新檔 `Combat/SuckInDeathFx.cs`（殘影旋轉縮小 0.6 秒）；`MonsterController.MarkSuckInDeath`＋`LateUpdate` 改掉在中心、跳過死亡特效；頭目排除。
  ③ **資料**：地面特效 11、配方 97、WeaponTable 82（古神之嗣夢境武器，表B 142 `DreamWeaponId` 22→82）＋907（測試）、ItemTable 907「測試・古神黑洞」（不進抽選）。
  ④ 編譯：主遊戲（有／無 UNITY_EDITOR）＋Editor 0 錯誤（包：`TempImage/cbuild_20261125.tgz`）。文件：GROUND_EFFECT〈黑洞〉、STATUS_EFFECT §1／§2.8、BLOODLINE §5d／§8、RECIPE_DESCRIBE。
  <br>**作者要做的**：Unity 編譯、Reimport StatusEffectTable／GroundEffectTable／RecipeTable／WeaponTable／ItemTable／LanguageTable／BloodlineTable；作弊面板給 907 實測（或夢境抽到古神之嗣）。

* [x] **新血統：古神 Eldritchborn（系列 14）——角色圖、18 張立繪、成品瓶、資料表已加，序列圖暫代（⏳ 未在 Unity 實測；`develop`、未 commit）**（2026-11-25，作者：GPT 照 AI 給的表格填概述，美術照專案規範；正式定名 狂眷 Fanatic → 深淵狂徒 Abyssal Ravager → 古神之嗣 Eldritch Scion）
  ① **角色圖**（AI 操作 ChatGPT，約 10 次額度）：狂眷（兜帽版）、深淵狂徒（力量型正面）、古神之嗣（照作者給的設計圖轉規範）。審稿過程與新坑見 [CHATGPT_IMAGE_WORKFLOW.md](CHATGPT_IMAGE_WORKFLOW.md) §7.8。定稿放 `ArtSource/Bloodlines/Eldritchborn/`（給作者做 AutoSprite）。
  ② **18 張立繪**（深淵狂徒寬體型）＋成品瓶 `bloodline_Eldritchborn`（.meta 以 Machinaborn 為範本換 GUID）。`check_bloodline_portraits.py`：FAIL 0，WARN 都對過模擬圖（見 BLOODLINE §8）。
  ③ **資料（只新增列、零程式改動）**：表A 14（`DreamDramaId` 92）；表B 140～142（古神之嗣 `DreamWeaponId` 暫借 22 虛空吞口）；ItemTable 3140～3142；BaseBloodRoll 3140；DramaTable 92／DramaTalk 261（TalkGroup 89）／LanguageTable 1018；ShadowAnchorTable 12 列暫代。`git diff --stat`：8 檔 23 行，全是新增。
  ④ **暫代序列圖**：`SequenceImage/Eldritchborn/{Fanatic,AbyssalRavager,EldritchScion}` 複製自機甲化身／年／天使（只 png）。
  ⑤ 順手修 BLOODLINE.md 落後的地方：§1 系列清單補機甲、§3 藥劑表補暴食／機甲列、瓶數 35→44。
  <br>**作者要做的**：Unity 跑 `Project Tools → Sync Map Assets`、Reimport 改到的 CSV；AutoSprite 用 `ArtSource/Bloodlines/Eldritchborn/*.png`，正式序列圖到了照 BLOODLINE §8 換並重算影子錨點。

* [x] **血統藥劑名稱補上「血統」**（2026-11-25，作者：「機甲藥劑」看不出是什麼）：ItemTable 39 瓶系列藥劑 `N階X藥劑` → **`N階X血統藥劑`**（13 系列 × 3 階；進階藥劑 310／311 本來就叫「血統進階藥劑」不動）。只換正規式 `[123]階<系列名>藥劑`，逐檔核對 diff 只動到藥劑那幾列；只給人看的備註也一起改（BaseBloodRoll、ExchangeTable `Note`、DropTable `Name`）、BLOODLINE §3 表與 §7 第 5 步加命名規則。物品名目前沒有英文欄（ItemTable 只有中文、不經 LanguageTable），英文版之後做多語系時再一起處理。Reimport ItemTable。

* [x] **墨家機關塔同時上限 2 → 4**（2026-11-25，作者）：RecipeTable 95 `SummonMaxAlive` 4（武器 80 與測試 906 共用這個配方，一起變）。Reimport RecipeTable。

* [x] **墨子機關鷹序列圖搬進所屬系列**（2026-11-25，作者慣例：`SequenceImage/` 底下每個資料夾＝一個系列）：`SequenceImage/Companions/` → **`SequenceImage/Machinaborn/Companions/`**（GameAssets 與 StreamingAssets 兩處、含 .meta）；FamiliarTable `Folder`＝`Machinaborn/Companions/MoziEagle`、ShadowAnchorTable 5 列鍵、catalog.json 99 筆路徑、`FamiliarTable.cs` 註解、BLOODLINE §5b〈隨從〉（新規則：隨從放 `<系列>/Companions/<名字>/`）。作者要做的：Reimport FamiliarTable、ShadowAnchorTable，跑 Sync Map Assets。

* [x] **新手夢境恢復正常隨機**（2026-11-25）：測墨子（132）、克蘇魯（142）期間寫死的 `DreamTutorialFlow.DebugForceBloodlineId` 已改回 **0**。

* [x] **墨子體型再放大**（2026-11-25，作者：放大 1.1）：BloodlineTable 132 `BodyScale` 1.3 → **1.43**（×1.1）。老鷹跟著角色高度自動放大、停棲點走 lossyScale，不用改。Reimport BloodlineTable。

* [x] **機偶暴君立繪第三版（⏳ 未實測；未 commit）**（2026-11-25，作者截圖：對話框裡還看得到膝蓋以下，「應該再放大，只到腰際？還是規格寫到腳踝？」——規格是到腰，第二版 0.65 縮太小）
  `tyrant_refit2.py` 倍率 0.65 → **0.80**（原圖腰 y≈600 → 腰線 533；最高點仍＝頭頂線 160），新增 `SIDE_CUT_X 450`：腰線以下、中心線外側淡掉（放大後垂在身側的拳頭會從對話框邊露出；轉換面板只到腹部、看不到）。`check_bloodline_portraits.py` 驗過：FAIL 0；露出框外 ≤12px；轉換面板看得到面罩與胸口。覆蓋 `GameAssets/.../AutomatonTyrant/*.png`（原圖仍在 `ref/tyrant_portrait_before/`）。BLOODLINE〈主角立繪驗證〉清單加「對話框切在腰，不是膝蓋、腳踝」。
  <br>**作者要做的**：`Sync Map Assets` 後再看一次測試說話npc。

* [x] **主角立繪驗證流程＋工具（每個新血統必做）**（2026-11-25，作者：知道問題就把驗證方式與重點寫進文件，每做一次新血統都要驗對話立繪與血統轉換立繪）
  新工具 `tools/art/art_remake/tools/check_bloodline_portraits.py`（repo 根目錄跑，參數照抄 `TalkPanel`／`BloodlineIntroPanel`）：一次產出「六表情×對話框左右＋轉換面板」總表到 `TempImage/portrait_check/`，自動檢查畫布規格、缺表情、人浮在對話框上、轉換面板可見窗空白（FAIL），以及頂端高出頭頂線、腰線以下露出對話框、臉超出轉換面板窗、六張不一致（WARN，要人對圖判斷）；`TALK=` 可先驗候選圖。拿已上線的九尾天狐、靈狐、芬里爾、機甲三階試跑校準門檻（露出框外只提醒不判死：九尾的尾巴是設計）。
  文件：BLOODLINE.md 新小節〈主角立繪驗證〉＋§7 新血統步驟 **4b（必做）**；CHARACTER_ART_SPEC §6 驗收加一條；tools/art/README §2.6 與整套流程；AGENTS.md 美術路由列補一句；PROBLEMS **G26**（機偶暴君兩次錯在哪）。

* [x] **機甲序列圖與機偶暴君立繪第二次修正（⏳ 未實測；`develop`、未 commit）**（2026-11-25，作者：暴君 dead 太大、墨子 dead 太小、墨子 attack 圖太多、暴君 attack 沒播完、暴君立繪在對話框非常有問題）
  ① **dead 大小**（PROBLEMS G23 同一套）：機偶暴君 dead 25 張以腳底縮 0.90（站姿第一幀高 143→idle 129）；墨子 dead 畫布 256→348 後以腳底放大 1.362（站姿高 149→idle 203、腳底距中心與 idle 同為 101px）。ShadowAnchorTable 兩列 dead 用 `shadow_anchor.py` 重算（墨子 CanvasW/H 改 348）。原檔備份 `TempImage/bloodline_Machinaborn/ref/dead_before/`。
  ② **attack 播放範圍**（表B `AttackFrameRange`，作者定的規則）：131 機偶暴君 `3-25`（播到收回完）、132 墨子 `1-9`（伸臂後的定格只留 4 張）。
  ③ **機偶暴君立繪第二版**：第一版只模擬了血統轉換面板、沒模擬對話框，且煙囪伸到頭頂線上方被作者寬螢幕切掉。新工具 `tyrant_refit2.py`：最高點（煙囪頂）＝頭頂線、倍率 0.65、angry／hurt 右移免得腰線以下從對話框邊外露出；用 `sim_talk2.py`（左右兩側、六種表情）＋`sim_intro.py` 驗過才覆蓋 `GameAssets/.../AutomatonTyrant/*.png`。規格補一條「非人形角色：頭頂線＝整隻最高點」（CHARACTER_ART_SPEC §2.0）。
  <br>**作者要做的**：`Sync Map Assets`；Reimport BloodlineTable、ShadowAnchorTable。

* [x] **墨家機關塔第二輪調整（⏳ 已編譯、未實測；`develop`、未 commit）**（2026-11-25，作者：砲彈與爆炸放大一點；改回不能被攻擊；加快射速與威力，現在比其他三階弱太多）
  ① **大小**：武器 81 `BulletScale` 0.45 → 0.55；VfxTable 63 `Scale` 1 → 1.3。
  ② **無敵**：`TurretBrain` 第一次 Think 就 `SetUntargetable(true)`（Mist 層＋TakeDamage 擋掉，同血霧型）；`MonsterController.FindNearestEnemy` 加一條跳過 `IsUntargetable`——敵怪不再把塔（與血霧型怪）當目標。MonsterData 46 `OwnerHpRatio` 0.1 清空（欄位保留）。
  ③ **強度**：武器 81 `Damage` 6 → **80**（其他三階專武 40～100）；配方 96 `FireInterval` 1.5 → **0.65**；MonsterData 46 `AnimFPS` 14 → **28**（attack 一輪 0.82 秒、放彈前 0.21 秒 ⇒ 約 0.86 秒一發、動畫不被切斷；原本約 1.93 秒一發）。單塔對單體約 93 DPS，兩座＋八方向打群怪更多。
  <br>**作者要做的**：Reimport WeaponTable／RecipeTable／MonsterData／VfxTable。

* [x] **機甲血統體型＋機偶暴君立繪重排（⏳ 未實測；`develop`、未 commit）**（2026-11-24，作者：二階體型 ×1.5、三階 ×1.3、老鷹跟三階走；血統轉換的二階立繪有問題）
  ① **體型**：BloodlineTable 131 機偶暴君 `BodyScale` 1 → **1.5**、132 墨子 1 → **1.3**（逐列改，備註同步）。老鷹 `BloodlineFamiliar` 的大小本來就是 `ScaledCharacterHeight × Size`、停棲點走 lossyScale，**不用改程式**就跟著墨子 1.3 倍。
  ② **立繪**：機偶暴君寬版 6 張照「腳貼底、畫滿高」交件，`BloodlineIntroPanel` 規格路徑（頭頂線 157→腹部線 533、中心線 700）放大後窗內只剩胸口木頭、面罩偏到窗右緣外；且 6 張表情的面罩高度從 y304 到 y499 亂跳。用新工具 `TempImage/bloodline_Machinaborn/tools/tyrant_refit.py` 整組縮 0.6、以面罩為錨點對到 (716,223)（angry／hurt 依姿勢略低），頂端蒸汽柔淡 → 覆蓋 `GameAssets/Main/Characters/Talk/Machinaborn/AutomatonTyrant/*.png`；原檔備份在 `TempImage/bloodline_Machinaborn/ref/tyrant_portrait_before/`。一階、三階模擬過沒問題，不動。
  <br>**作者要做的**：`Sync Map Assets`（立繪走 StreamingAssets catalog）；Reimport BloodlineTable。

* [x] **墨家機關塔五項修正（⏳ 已編譯、未實測；`develop`、未 commit）**（2026-11-24，作者回報：本體太小、砲彈比砲管大、命中爆炸太醜、血量要控制、出現位置不吃滑鼠）
  ① **本體**：MonsterData 46 `Scale` 0.7 → **1.05**（放大 0.5 倍）。
  ② **砲彈**：武器 81 `BulletScale` 1.6 → **0.45**——量 idle 圖：正面砲管外徑約 19px／256 畫布，塔 Scale 1.05、PPU 100 ⇒ 砲管約 0.2 世界單位；砲彈圖內容 421px、PPU 100、Bullet prefab 0.1 ⇒ 0.45 時直徑約 0.19，剛好塞得進砲管。
  ③ **命中爆炸**：新 VfxTable **63**「機關塔炮彈命中」＝特效庫 `Super Pixel Explosion FX Pack 1/expfx1_symmetrical_explosion_C` 橘色 11 張（96×96）→ `Resources/VfxEffects/TurretShellBurst/TurretShellBurst_01..11`，20fps、Scale 1；武器 81 `HitEffectID` 43 → 63（43 還有血魔重炮 34、落星羅盤 44 在用，沒動 43）。
  ④ **血量**：MonsterData 新表尾欄 **`OwnerHpRatio`**（索引 49）＝召喚者血量比例；`SummonSystem.Cast` 生怪後呼叫新的 `MonsterController.ApplyOwnerHp(召喚者最大血量)`（玩家看 `CombatStats`、boss 看 `MonsterController`）。46 填 0.1＝玩家的 1/10；`HP` 9999 被覆寫。仍可被敵怪鎖定。
  ⑤ **滑鼠落點**：RecipeTable 新欄 **`SummonAtCursor`**（召喚組，SummonEachOnce 之後；`WeaponModeSpec`／`RecipeEntry` 同步，Summon 模式的 `Range` 預設 8＝最遠施放距離）。`PlayerController` 召喚分支在勾選時把落點算成「滑鼠點，超過 Range 拉回邊緣」（同 GroundCast、連擊中鎖點）；`SummonSystem.Cast` 新參數 `atPoint`：第一隻就生在那一點（新 `FindSpawnPosAt`：站不住由近往遠找最近站得住的點，附近全不行才退回玩家身邊）。配方 95 填 1；其他召喚配方該欄留空（行為不變）。
  <br>**作者要做的**：Reimport MonsterData／WeaponTable／RecipeTable／VfxTable；新特效圖在 `Resources/VfxEffects` 會自動套匯入設定；作弊面板拿 906 實測。

* [x] **墨子專屬夢境武器：墨家機關塔（⏳ 已編譯、未實測；`develop`、未 commit）**（2026-11-24，作者：三階新手教學專屬武器，可以 8 方向發射砲彈的機關塔；作者短時間不在，交代 AI 一路做完）
  ① **美術**：GPT 基礎圖（八角胡桃木塔身、頂部 8 根青銅砲管、青銅齒輪冠）→ `ArtSource/Bloodlines/Machinaborn/MoziTurret.png`；作者 AutoSprite 做 attack 與 deploy。attack 拿掉第 7 張（黃色砲火）與第 8 張（殘留火痕），第 12 張右上角雜點清掉（原檔留在 `_to_delete/MoziTurret_2026-11-24/`）；idle＝attack 第 1 張。**deploy 不用**（AutoSprite 畫面裡沒有地面，只能原地展開、做不出從土裡出來），整組搬到 `_to_delete/`，改由程式做。砲彈 `Resources/Weapon/single/weapon_mohistShell.png`（GPT 產：青銅砲彈＋青綠鉚釘帶）；測試武器 icon `Resources/UI/Icons/Equipment/icon_mohistTurret.png`（基礎圖縮製）。
  ② **程式**：新大腦 `TurretBrain`（BrainType=Turret：不移動、射程內有敵怪→起播 attack→到放彈幀 `MonsterWeaponUser.TryUse`、時間到沉回土裡銷毀）、新元件 `GroundEmerge`（SpriteMask 擋住地面以下＋整隻由下往上推＋抖動＋沙土；沉下反過來）。同日作者實測「沙土特效跟塔的大小位置有落差」⇒ 沙土從 VfxTable 8（以中心為錨的大爆炸，一半在地下、比塔大兩倍）先換成特效庫 fx1_impact_dust 棕色貼地塵浪，作者也覺得不適合，改用作者在特效預覽器挑的 **fanfx1_magic_puff_B 白色**＝**VfxTable 62「機關塔出場煙」**（`Resources/VfxEffects/TurretEmergePuff/`，21 幀；塵浪那版的圖搬到 `_to_delete/TurretEmergeDust_2026-11-24/`）：畫布高＝塔高×1.7、畫布下緣貼地面線，煙從土裡冒出往上蓋過整座塔，塔在煙裡升起；沉回土裡時也放一次；`MonsterSpawner` 讓 PlayerAlly 的 Turret 不被換成 AllyBrain；MonsterData 加表尾第 49 欄 `LifeSeconds`。Roslyn 編譯主遊戲（有／無 UNITY_EDITOR）＋Editor 0 錯誤。
  ③ **資料**：MonsterData 46 `MoziTurret`（Turret、HP 9999、不擊退、Scale 0.7、AnimFPS 14、ReleaseFrame 7、LifeSeconds 10、武器 81）；WeaponTable 80 墨家機關塔（Summon，配方 95：冷卻 1、最多 2 座）、81 機關塔-八方砲（配方 96：8 方向、傷害 6、間隔 1.5、速度 9、飛 0.85 秒、命中 VfxTable 43）；測試武器 906「測試・墨家機關塔」（WeaponTable＋ItemTable，配方共用 95；作者同日要求：非常規武器，所以原本加的 ItemTable 80 拿掉、改成跟電龍一樣的測試武器）；表B 墨子 `DreamWeaponId` 65 → 80。
  <br>**作者要做的**：`Sync Map Assets`；Reimport MonsterData／WeaponTable／RecipeTable／ItemTable／BloodlineTable；作弊面板拿 906「測試・墨家機關塔」實測，或 `DreamTutorialFlow.DebugForceBloodlineId`＝132 測夢境。

* [x] **機甲血統的 18 張立繪與成品瓶裝進專案（`develop`、未 commit）**（2026-11-24，作者：立繪跟藥瓶 icon 都放進去）
  `GameAssets/Main/Characters/Talk/Machinaborn/{MachinaIncarnate,AutomatonTyrant,Mozi}/{normal,happy,cry,hurt,angry,fear}.png`（機偶暴君寬版 1536×1024）＋ `Resources/UI/Icons/Items/positions/bloodline/bloodline_Machinaborn.png`（500×500，內容框對齊既有瓶）。主角血統立繪走半身排法，PortraitTable 不加列。
  <br>**作者要做的**：`Project Tools → Sync Map Assets`（立繪要進 catalog 才讀得到）；喝 3130 看血統轉換面板與背包圖示。

* [x] **墨子的神格特效：肩上的木頭機關鷹＋機甲三階正式序列圖接上（⏳ 已編譯、未實測；`develop`、未 commit）**（2026-11-24，作者：木頭機關老鷹停在墨子裸露的那邊肩膀，時不時飛出去轉一圈再回來，死亡跪下時飛走消失；作者做 idle／takeoff／fly／land／glide 序列圖、AI 對位）
  ① **老鷹設計**（ChatGPT）：停棲圖 v1 → 作者要「更機關一點」→ v2（木環疊成的脖子、嵌在肩關節的齒輪、鉚釘鉸接的木羽片、互咬的胸板）定稿，再出同一隻的展翅圖。基準圖放 `ArtSource/Bloodlines/Machinaborn/MoziEagle_{perch,perch_pad,fly}.png`（pad＝縮 60% 留空給起飛降落展翅）。
  ② **序列圖驗收**：idle 爪子幾乎不動（±2px）通過；takeoff 只播到第 12 幀（後面是原地懸停）；glide 只有第 22～25 張是真的滑翔、其餘搬到 `_to_delete/MoziEagle_2026-11-24/`；land 第 10～15 張（落地後趴下亂拍）同樣搬走。
  ③ **程式**：新元件 `BloodlineFamiliar`（停棲→起飛→繞頭頂一圈→降落；宿主倒下飛走淡出、站起來直接停回肩上；藏起來就隱藏）、`FamiliarTable`／`FamiliarTableProvider`、表B 第 34 欄 `FamiliarStyle`（墨子 132＝`MoziEagle`）、`BloodlineSystem.ApplyGodhoodFx` ⑨、`PlayerAnimator` 加 `CurrentAnimState／CurrentFrameIndex` 兩個唯讀屬性、`PlayModeStaticReset` 補一行。停棲點換算照抄 BlobShadow（吃宿主當下 sprite 的 pivot／PPU／flipX）。Roslyn 編譯主遊戲（有／無 UNITY_EDITOR）＋Editor 0 錯誤。
  ④ **資料**：`FamiliarTable.csv`（大小 0.18、各動作大小補正、爪子位置、起降關鍵幀、繞圈參數）、`FamiliarAnchorTable.csv`（墨子 idle／walk 追蹤、attack 手標的逐幀肩膀點；檢查圖與合成預覽 `TempImage/bloodline_Machinaborn/eagle/anchor/`）。
  ⑤ **機甲三階序列圖**：作者已換上 AutoSprite 正式圖（暫代全清）；`ShadowAnchorTable` 12 列用 `shadow_anchor.py` 離線重算；表B 三列備註改成「正式圖」。⚠ 途中曾用全文取代改備註，誤改到青丘 100／102、天使 110 三列（它們的備註有一樣的字串），**已從 HEAD 還原**、diff 確認只剩機甲三列。
  <br>**作者要做的**：GameManagers 掛 `FamiliarTableProvider` 並拖兩張 CSV；`Project Tools → Sync Map Assets`；Reimport BloodlineTable／ShadowAnchorTable；用墨子實機看老鷹（大小、肩膀位置、繞圈、起降銜接、死亡飛走）。

* [x] **新血統：機甲 Machinaborn（系列 13）——資料表與暫代序列圖已加，立繪／成品瓶待作者確認後安裝（`develop`、未 commit）**（2026-11-24，作者：照 GPT 概述新增血統，美術照專案規範）
  ① **角色圖**（AI 操作 ChatGPT）：機甲化身（四肢榫卯木甲、主角臉）一次過；機偶暴君（木銅巨型機關人、紅色眼縫、青銅發光齒輪）、墨子（瓷白機械身軀、黑長直髮、金額環、單肩墨黑長袍、親切微笑）各改了多輪，審稿過程見 [CHATGPT_IMAGE_WORKFLOW.md](CHATGPT_IMAGE_WORKFLOW.md) §7.7。定稿放 `ArtSource/Bloodlines/Machinaborn/`（給作者做 AutoSprite）。
  ② **18 張立繪**：機甲化身、墨子 1024×1536；機偶暴君寬體型 1536×1024（無臉，表情靠肢體）。這次 §8.2 那句短提示詞兩個角色都回了「五張全開心」，寬版還回了總表，補救方法寫進 §7.7；新工具 `do_diff4.sh`、`fit_feet.py`（工作夾）。**成品瓶** `bloodline_Machinaborn`（琥珀銅液、齒輪＋魯班鎖徽章、青銅齒輪瓶塞）。都在 `TempImage/bloodline_Machinaborn/`，**還沒裝進專案**。
  ③ **資料**：表A 13（`DreamDramaId` 91）；表B 130～132（`BodyScale` 1、`WalkSpeed` 留空、五屬性佔位；墨子 `DreamWeaponId` 暫借 65 山崩地裂）；ItemTable 3130～3132（文案照 GPT 概述）；BaseBloodRoll 3130（權重 10）；DramaTable 91／DramaTalk 260（TalkGroup 88）／LanguageTable 1017 夢境台詞。PortraitTable 不用加（主角血統立繪走半身排法）。
  ④ **暫代序列圖**：`SequenceImage/Machinaborn/{MachinaIncarnate,AutomatonTyrant,Mozi}` 複製自靈根築基期／土裔山嶽巨人／靈根化神期（只 png），`ShadowAnchorTable` 照抄 12 列（Note 標「暫代」）。
  <br>**作者要做的**：看 `all18.jpg`、`bottle_cmp.jpg` 拍板（含機偶暴君寬／直版、第三階藥劑文案）→ AI 安裝立繪與瓶子；之後跑 `Project Tools → Sync Map Assets`、Reimport 改到的 CSV；AutoSprite 正式圖到了照 BLOODLINE §8 換。

* [x] **電龍、黑龍各補一把測試武器（未實測；`develop`、未 commit）**（2026-11-23，作者：電龍、黑龍各要「單隻追蹤」與「九隻分裂追蹤」兩把）
  原本已有 902 追蹤電龍、903 九條追蹤黑龍；新增 904「測試・九條電龍」（配方 904＝抄 903：SplitLv 8、SpreadSpacing 45、SpreadMaxAngle 360、HomingLv 3；SpiritFxID 1、icon_skylightning）與 905「測試・追蹤黑龍」（配方 905＝抄 902：HomingLv 3；SpiritFxID 2、icon_soulbanner）。RecipeTable／WeaponTable／ItemTable 各加兩列，既有列沒動；不上兌換所。
  <br>**作者要做的**：Reimport RecipeTable、WeaponTable、ItemTable；作弊面板給 902～905 實測。

* [x] **火鳥（鳥形靈獸）試做後移除（`develop`、未 commit 的改動已全數還原）**（2026-11-19～11-23，作者：同一種攻擊模組做金黃火鳥）
  試了俯視版（M 字拍翅、翎眼尾翎，進遊戲：頭怪、轉彎時尾翎與身體分家、跟龍的側面不搭）與側面版（GPT 兇鷹頭身＋攤平單翼＋火焰鷹爪、翅膀伸直不拍、飛出畫面換位置飛入）；作者 11-23 實測判定不能用 ⇒ 移除。原因與教訓記在 [DIPAN_VFX.md](DIPAN_VFX.md) §4e〈做下一隻〉的註：圖貼在彎曲網格的做法適合龍身、不適合鳥。被改過的 16 個檔還原成 commit `e2679cd0`，新增的 `SpiritBird`／`SpiritBirdMotion`／`SpiritCreature`／`DipanSpiritFlame` 與 `Resources/VfxEffects/Spirit/FirePhoenix/` 刪除（作者允許刪檔）；Roslyn 全專案編譯 0 錯誤。概念圖與模擬留在 TempImage。

* [x] **第二隻靈獸：黑龍（⏳ 已編譯、未實測；`develop`、未 commit）**（2026-11-19，作者：再做一隻黑龍，身上黑氣奔騰、紅眼；看概念圖後要黑氣再濃一點；見 [DIPAN_VFX.md](DIPAN_VFX.md) §4e〈黑龍〉）：
  ① GPT 同對話產黑龍頭／無縫身體／爪（白底、禁止純白，各一次額度）；從白底反推 alpha；紅眼抽成加色發光層＋頭外緣紫光；numpy 概念圖給作者確認。
  ② DipanVfx：SpiritFxTable 新欄 `Blend`（Additive／Alpha）、`HeadGlow*`、`SmokeAmount／SmokeColor／SmokeSpeed`、`PuffRate／PuffSize／PuffGrow／PuffLife／PuffAlpha／PuffRise`（電龍列全留空＝原樣）；`DipanSpiritBody` 加遮擋模式（外緣輪廓光）與流動黑氣、`DipanAddSprite` 加 `_Opaque`；`SpiritBeast` 加頭部發光層與身後煙團；`VfxAssets.SmokeSprite`（程序煙團）。
  ③ 外觀表第 2 列黑龍；圖 `Resources/VfxEffects/Spirit/BlackDragon/{head,head_glow,body,claw}.png`；測試武器／道具 903（作者同日要求改成一次 9 條＋追蹤：新配方 903＝SplitLv 8、SpreadSpacing 45、SpreadMaxAngle 360、HomingLv 3）。
  ④ 全專案 Roslyn 編譯 0 錯誤。
  <br>**作者要做的**：Reimport SpiritFxTable、WeaponTable、ItemTable 與 `Resources/VfxEffects/Spirit/BlackDragon/`；作弊面板給 903 實測（暗、亮地板都看），或在預覽器「靈獸」分頁選第 2 列調。

* [x] **新攻擊模式「靈獸」＋第一隻電龍（⏳ 已編譯、未實測；`develop`、未 commit）**（2026-11-19，作者：用 903 那種電光做一隻東方電龍，按一下釋放、在畫面中游弋，怪碰到受傷，有追蹤就追怪；重點要漂亮；之後火虎、冰鳳同一類；整條身體都算傷害、不碰牆、一次一條（有散射就多條）、先游 10 秒；見 [DIPAN_VFX.md](DIPAN_VFX.md) §4e、[RECIPE_DESCRIBE.md](RECIPE_DESCRIBE.md)〈Spirit 靈獸〉）：
  ① **概念先行**：GPT 產電龍頭 → numpy 模擬游動 → 作者：頭漂亮、身體像泥鰍 ⇒ GPT 再產無縫龍身段＋龍爪、身體改貼圖平鋪、加粗 ⇒ 爪太長 ⇒ 只取小腿＋爪、縮小 ⇒ 定稿（GPT 共 3 次額度）。
  ② DipanVfx：`SpiritFxData`／`SpiritFxDatabase`（新表 SpiritFxTable，1 列電龍）、`SpiritBeastMotion`（亂游、畫面內、追蹤、軌跡取身體、擺動）、`SpiritBeast`（身體網格＋頭＋爪＋纏身與尾巴電弧＋淡入淡出）、shader `Custom/DipanSpiritBody`（沿身體平鋪貼圖）／`Custom/DipanAddSprite`；`VfxAssets.TextureLoader`／`LoadTexture`。圖：`Resources/VfxEffects/Spirit/ThunderDragon/{head,body,claw}.png`（body＝Default、Repeat、mipmap）。
  ③ 主遊戲：`WeaponMode.Spirit`＋ModeSpec（不吃集氣、連擊）、RecipeEntry 留空預設（Speed 4、LifeTime 10）、武器表新欄 `SpiritFxID`（加在 FlameStyleID 右邊，既有列留空；WeaponData／Manager／兩個複製點／工坊下拉）、`SpiritStrike`（施放、0.25 秒挑一次畫面內最近活怪、每 0.1 秒沿身體圓形判定、同一隻每 DotInterval 一次）、`PlayerController.Shoot` 分派、VfxManager `SpiritFxCSV`（MainScene 已拖）、PlayModeStaticReset。目前只有玩家能放。
  ④ 測試武器 901「測試・電龍」（亂游）、902「測試・追蹤電龍」（HomingLv 3）：配方＋武器＋道具，抄 900 GM 飛劍格式、借現有 icon、不在抽選池。
  ⑤ 地圖編輯器預覽器「自製特效」加「靈獸」：亂游／追人形，可調游速與大小。
  ⑥ 全專案 Roslyn 編譯（DipanVfx、Ballistics、主遊戲有／無 UNITY_EDITOR、主遊戲 Editor、地圖編輯器＋Editor）0 錯誤。
  <br>**作者要做的**：Reimport WeaponTable、RecipeTable、ItemTable、SpiritFxTable 與 `Resources/VfxEffects/Spirit/`；作弊面板給 901／902 實測，或在預覽器「靈獸」分頁調好存回。

* [x] **雷射系外觀重做：鏡光／雷射／電光／氣功砲（⏳ 已編譯、未實測；`develop`、未 commit）**（2026-11-18，作者：雷射從做出來就很粗糙、接口與圖都很廉價；要鏡光／雷射／電光三種感覺、像龜派氣功一直往前推、最好有雷光繞柱；範圍＝持續光束兩把＋連鎖閃電 9，舊系統換完就拆，78、66 也換新外觀再全拆；見 [DIPAN_VFX.md](DIPAN_VFX.md) §4d）：
  ① DipanVfx 新增 `BeamVisual`（連續帶子＋圓頭、反彈點才斷開、LateUpdate 讀路徑不落後一幀）、`BeamFxData`／`BeamFxDatabase`、shader `Custom/DipanBeam`（白核＋流紋往前推＋能量脈衝鼓包＋外鞘翻騰；鏡光加色散與亮紋）、`Custom/DipanArc`（螺旋繞柱／沿路徑鋸齒＋分岔）、`Custom/DipanBeamOrb`（光球＋放射光芒＋十字星芒）；新表 `BeamFxTable` 五列（1 鏡光、2 雷射＝預設、3 電光、4 氣功砲、5 紅色雷射）。
  ② 武器表：加 `BeamFxID`、刪 `BeamStyle`／`BeamColor`／`PixelBeamSet`（只填 5→4、29→1、9→3、66→3、78→5，其他列留空）；`WeaponData`／`WeaponManager`／`WeaponModeSpec`／兩個 WeaponData 複製點／武器工坊（BeamFxID 下拉）跟著改。
  ③ 接線：雷射每道 `BeamVisual.Track(beam.Points)`、放開 `Stop()` 淡出（火焰噴射器不建）；連鎖閃電與 66 落點連鎖改 `BeamVisual.Flash`（`BuildJaggedPath` 刪了，鋸齒交給電弧）；掃射 78 改 `BeamVisual.SetPath(…, BeamFadeSeconds)`、光球取表的 `ColorMid`。`VfxManager.BeamFxCSV`（MainScene 已拖）、`PlayModeStaticReset`。
  ④ **拆除**：`LaserBeam` 的渲染（mesh、光暈、`SetStaticPath`、`DrawBeam`、`BeamStyle` 結構）、`BallisticsEngine.SpawnChainVisual`、`SpawnBeam` 的外觀參數；刪 `BeamStyleLibrary.cs`、`PixelLaserBeamVisual.cs`、`AdditiveBeam.shader`、`Resources/Laser/`、`Resources/VfxEffects/PixelLaserA_Blue/`；`PIXEL_REFLECT_LASER.md` 封存。`AdditiveGlow` 保留（血統光環、掃射光球在用）。
  ⑤ 地圖編輯器特效預覽器「自製特效」加「光束」：掃動／反彈／連鎖／重複發射，可調粗細。
  ⑥ numpy 照 shader 模擬調參（`TempImage/dipanvfx_work/beam_sim/`）；全專案 Roslyn 編譯（DipanVfx、Ballistics、主遊戲有／無 UNITY_EDITOR、主遊戲 Editor、地圖編輯器＋Editor）0 錯誤。
  ⑦ 加 4 把光束測試武器（WeaponTable／ItemTable 901～904，抄 900 GM 飛劍的格式、借現有 icon、不在抽選池）：901 雷射（光束 2，配方 17 三分裂反彈）、902 雷雨天罰（光束 3，複製 66，因 66 只是應龍血統的夢境武器、沒有道具）、903 電光反彈雷射（光束 3＋配方 42 無限反彈）、904 追蹤氣功砲（光束 4＋配方 14 單道追蹤）。作者驗完同日刪除；903、904 留到靈根血統劇本再正式加入，完整欄位記在 TODO 檔尾。
  ⑧ 作者實機調鏡光（同日，見 DIPAN_VFX §4d 表）：金白粗光 → 冷白 → 加寬 → 亮度 0.3 → 平頂寬光帶 → 拿掉一塊一塊的波動；`DipanBeam` 外暈噪聲改跟 `EdgeNoise` 走（≥0.25 同原本）、`BeamVisual` 斷開角 70°→120°。
  <br>**作者要做的**：Reimport WeaponTable、ItemTable、BeamFxTable；作弊面板（L）「給道具」給 5／9／29／78，或按「給全部武器」；也可在預覽器「光束」分頁調好存回。

* [x] **狀態效果系統：作者實測回饋修正（⏳ 已編譯、未實測；`feat/status-effect`、未 commit）**（2026-11-18 晚，作者實測三件護具正常後提出）
  ① **作弊面板狀態鈕改開關**：作者「暈眩只有一秒，關掉面板連 tip 都來不及看」⇒ 按下＝常駐（`StatusController` 新增 Pinned：時間無限、狀態列不轉圈、tip 顯示「常駐（測試用）」語言 12044），按鈕變綠加「●」，再按＝移除。玩家那組看身上實際狀態亮燈；怪物那組記住上到哪些怪，關時連同附近的一起拿掉。被一般命中刷新（例：燃燒換更強的）也維持常駐。
  ② **鞋子疾行改成受擊觸發**：GemTable 39「發射疾行」→「受擊疾行」（OnHurt）；受擊護體／回春／疾行都改 **20% 機率**，冷卻維持 8 秒（疾行比照）。珠子 437～439、測試鞋 506 的文字跟著改。Nidhogg 的發射增傷不變。
  ③ **效能顯示加每幀 GC 配置**（`ProfilerRecorder` 的 GC Allocated In Frame，正式版也拿得到）；STATUS_EFFECT §8 寫了量四組（基準／50／100／100＋機槍）與判斷標準。
  ③b **效能自動記錄**（作者：「你不能幫我記錄嗎？自己記很容易記錯」）：作弊面板「開始記錄／開始記錄（掃射中）／結束記錄（寫檔）」，結束時追加一列統計到 `TempImage/perf_logs/perf_log.csv`（平均／中位／P95／P99／最差、主執行緒、GC、怪物數…），AI 直接讀；效能顯示移到右上角（左上角是既有的 P 鍵 PerfHud）。
  ③c **第一次壓測結果**（作者 M2 Pro 編輯器，自動記錄檔）：0／50／100／100＋掃射＝平均 0.79／1.81／2.75／3.14 ms，最差 12／19／9／10 ms，沒有超過 33 ms 的幀；GC 10.5→19.9 KB／幀。結論：現階段不需要優化（表與判讀見 STATUS_EFFECT §8）。
  ③d **作弊按鈕常常 Ignored**（作者回報）：兩個原因——① 控制類解除後 2 秒免疫用 `Time.time` 計時，**面板開著遊戲暫停、時間不走**，移除暈眩後再按就永遠在免疫期；另外已被暈眩時按冰凍也被擋。② 燃燒「只留最強」，按的比身上弱就不換。改成作弊按鈕（forceChance）略過免疫期、換掉另一種控制、燃燒照換；正常戰鬥的規則不變。結果字改中文。
  ③e **拿掉「控制解除後 2 秒免疫」**（作者：不需要隱性規則，不然未來算難度會遺漏；過強改用機率％上限）。這條是 AI 第⑤階段自己加的、事前沒問。「控制中不疊」那條同樣是 AI 自定，作者決定也拿掉：控制類照表上的 Refresh 走，**暈眩與冰凍可同時存在、各自計時**（同時在時冰凍定格優先）；作弊面板「換掉另一種控制」的特例一併刪除。
  ④ 順手記坑：`device_commit_files` 同一個 stagedPath 第二次上傳送的是舊內容（PROBLEMS I12 補一條）。全專案（含地圖編輯器）編譯 0 錯誤。
  <br>**作者要做的**：Reimport GemTable／ItemTable／LanguageTable；狀態分頁按開關看 tip；照 §8 量四組回報。

* [x] **狀態效果系統第⑥階段：三件測試裝備、壓測工具、效能修正（⏳ 已編譯、實測待作者；`feat/status-effect`、未 commit）**（2026-11-18）
  ① **測試裝備**：ItemTable 504 蓮華鱗甲（胸甲＝受擊護體）、505 青芽護手（手套＝受擊回春）、506 風翎行靴（鞋子＝發射疾行）；作弊面板「狀態」分頁一鍵給（良品、`fx=37@3;s=6` 這類規格寫死 Lv3、6 孔）。圖示：同一個 ChatGPT 對話附上 4 個既有裝備圖當風格參考，一張 3 格（1 次額度），`UI/Icons/Equipment/armor_lotusChest／gloves_jadeSprout／boots_windWing`（.meta 抄 icon_wolfclaw）。沒進任何掉落／兌換／抽選池。
  ② **壓測工具**：「壓測：生 50／100 隻」（2～12 號小怪三圈、血量 10 萬、下一幀上五種狀態含中毒 3 層）、「清掉壓測怪」、`StatusPerfProbe` 左上角效能顯示（平均／最差幀時間、怪物數、有狀態數、被控制數）；`MonsterController.DebugSetHealth`。
  ③ **效能修正**（靜態檢查熱路徑後）：刷新但層數等級沒變就不重算／不重畫／不發事件；DoT／回春數字全場預算（每 0.5 秒 24 個、畫面外不跳、玩家必跳）；`CombatSystem.Apply` 攻擊者只解析一次。
  ④ 發現但沒動的：傷害數字系統沒有物件池（原有系統），記在 TODO 等壓測結果再決定。
  ⑤ 全專案（含地圖編輯器）Roslyn 編譯 0 錯誤。
  <br>**作者要做的**：Reimport ItemTable 與三張裝備圖；穿上測試裝備驗 buff；跑壓測、回報幀時間。

* [x] **狀態效果系統第⑤階段：暈眩、冰凍的行為（⏳ 已編譯、未實測；`feat/status-effect`、未 commit）**（2026-11-18，作者同時定：狀態珠稀有度＝一般、狀態圖示不換備選）
  ① **怪物**：`MonsterController.Update` 總入口攔（同骨牢的做法）——Brain 不想、速度每幀歸零、接觸傷害停（`EnemyContactDamage` 查攻擊者的狀態；揮擊圈靠第④階段的 `Owner` 找回那隻怪）。冰凍＝`MonsterAnimator.Paused` 定格；暈眩＝收掉正在揮的那一下、站回 idle。
  ② **玩家**：`PlayerController.Update` 攔——鎖移動與攻擊，剛被控制那一幀收掉集氣／連擊補射／雷射／佛光；冰凍＝`PlayerAnimator.Paused`。**不能喝藥**：`ItemUse.TryUse` 擋（藥不扣），快捷鍵也改成有訊息就 toast（語言 12043「被控制時不能喝藥」）。
  ③ **防連鎖鎖死**：控制中不疊、不續時間；解除後 2 秒免疫控制（`StatusSystem.ControlImmuneSeconds`）。
  ④ 作弊面板「狀態」分頁放回暈眩、冰凍按鈕（略過機率必中；按鈕改一列 6 個）。表上暈眩／冰凍的備註拿掉「第⑤階段才接」。
  ⑤ 全專案（含地圖編輯器）Roslyn 編譯 0 錯誤。
  <br>**作者要做的**：Reimport LanguageTable／StatusEffectTable／GemTable；L →「狀態」對附近怪物、對自己各按暈眩、冰凍驗收（TODO 有清單）。

* [x] **狀態效果系統第④階段：狀態效果拆成珠子、四種觸發時機、各種施加來源（⏳ 已編譯、未實測；`feat/status-effect`、未 commit）**（2026-11-18，作者選定 Q1～Q5：一欄清單、12 列、金色符號、機率冷卻照提案、觸發鏈對玩家／全部敵怪）
  ① **資料**：GemTable 加 `StatusID／Trigger／Chance／Cooldown` 四欄＋28～39 十二種狀態效果（`Calc=Level`、`Attribute=Status`）；ItemTable 428～439 十二顆珠子＋`UseStatus` 欄；RecipeTable `StatusLv`（效果清單）／`StatusDmgCalc`；MonsterData `ContactStatus`；GroundEffectTable `StatusFx`；BloodlineTable `Effects`——**只有 Nidhogg（72）填 `發射增傷:1`，其他既有列全部留空**。
  ② **清單語法** `StatusSpec`：`名稱:等級;名稱:等級`（CSV 不能有逗號；全形也行）。效果清單查 GemTable、狀態清單查 StatusEffectTable。
  ③ **觸發器** `StatusAttacker`：命中／擊殺由 `CombatSystem.Apply` 通知（目標 `MarkHitLanded` 才算命中；狀態 DoT 一跳不算命中、但打死算擊殺）；發射由玩家 `Shoot`（包一層 `ShootCore`）與持續型扣魔、怪物 `MonsterWeaponUser.TryUse` 通知；受擊由玩家 `TakeDamage`。Buff 給自己、Debuff 給對方；機率＋冷卻每種各自計時。玩家每幀比對「裝備版本／血統／目前武器」才重算（全身相加＝珠子＋內建效果＋配方＋血統）。
  ④ **攻擊者歸屬**：`ImpactDamageArea.Spawn` 加 `owner`（6 個呼叫點），`EnemyContactDamage.Owner` ⇒ 怪物揮擊等傷害圈也吃得到攻擊者的增傷／虛弱、也能給 `ContactStatus`（第②階段的已知限制解掉）。
  ⑤ **其他來源**：地面特效每次傷害順便給、藥劑喝下給、觸發鏈 `applyStatus`／`clearStatus`（地圖編輯器 `TriggerType.cs`＋`triggerTypes.json`、`validate_map.py` 檢查狀態名稱）。
  ⑥ **珠子符號**：同一個 ChatGPT 對話產 2 張金色浮雕表（2 次額度），切成 `gemIcons/gemIcon_<burn…haste>.png`，疊在紅／藍／綠珠身上預覽可讀。珠子 tooltip 顯示「命中增傷 Lv2（命中時 20%，冷卻 5 秒）」。作弊面板「狀態」分頁加「狀態珠各給一顆」＋第一行列出目前生效的觸發效果。
  ⑦ 全專案 Roslyn 編譯 0 錯誤（這次把**地圖編輯器**也加進編譯；打包時 `grep -v Library` 誤排 `EffectLibrary.cs` 的坑記進 PROBLEMS I12）。資料一致性腳本檢查過：12 列 StatusID 都存在、12 顆珠子 GemID 都對得上、圖示都在、各表沒有多出來的欄。
  <br>**作者要做的**：Reimport GemTable／ItemTable／RecipeTable／MonsterData／GroundEffectTable／BloodlineTable 與 12 張 `gemIcon_*.png`；L →「狀態」→「狀態珠各給一顆」鑲上去驗收（STATUS_EFFECT §4、§8）；**12 顆珠子的稀有度要你定**（目前留空＝一般）。

* [x] **狀態效果系統第③階段：圖示、玩家狀態列、怪物頭上圖示、染色、燃燒／中毒身上特效（⏳ 已編譯、未實測；`feat/status-effect`、未 commit）**（2026-11-18，作者說「繼續做」；見 [STATUS_EFFECT.md](STATUS_EFFECT.md) §5）
  ① **圖示**：同一個 ChatGPT 對話延續作者選定的 A 版（純符號）再產 2 張圖示表（2 次額度）：減速＝凍在霜裡的腳印、易傷＝裂盾、虛弱＝下垂的劍、冰凍＝冰晶、增傷＝上揚的劍、護體＝蓮花盾、疾行＝帶速度線的綠腳印、回春＝新芽露珠；另有減速／虛弱／增傷／護體 4 個備選（`TempImage/status_icons/out/icons_preview.png`）。
  ② **合成一張貼圖**：專案沒開 Sprite Atlas 資產，怪物頭上的 SpriteRenderer 要同貼圖才會合批 ⇒ `tools/build_atlas.py` 合成 `Resources/UI/Icons/Status/status_atlas.png`（4×4、128px）＋索引檔，`StatusIcons` 執行期切 Sprite。
  ③ **藍／綠珠身**：沒用 GPT，程式從紅珠身換色（`tools/recolor_gem.py`）。第一版用純色相判斷，lv1／lv2 偏紅褐的外框也被染到；改成「寶石圓盤內放寬色相＋其他地方只換很紅的像素」，外框一像素不動、lv3 框頂小寶石跟著換。
  ④ **玩家狀態列** `StatusBarView`（建在 BottomHudPanel 底下）；**身上** `StatusVisuals`：染色走 SpriteFlash 新參數 `_StatusTint*`（經 `HitReactionHandler.SetStatusTint`，MPB 唯一寫入點；只看減益）、燃燒＝FlameTable 新列 4「身上燃燒」、中毒＝`VfxEmbers` 綠泡；怪物頭上圖示（世界空間、不掛在怪物底下以免被 Scale 放大）。
  ⑤ 全專案 Roslyn 編譯 0 錯誤；用底部 HUD 原圖做了狀態列位置模擬（`out/statusbar_mock.png`）。shader 改動在 Unity 外沒辦法編，要開 Unity 看 Console。
  ⑥ **作者實測修正（同日）**：狀態列沒出現——圖示貼圖的 `.meta` 是拿珠身的當範本，預設平台上限 256 ⇒ 512 的貼圖被縮成 256，`Sprite.Create` 超出範圍丟例外（PROBLEMS **E50**）。上限改 512＋程式照實際匯入尺寸換算。同一個例外還讓**所有怪物的 DoT 都不扣血**（作者在艾爾文身上測到：例外發生在元件被打開之前）⇒ 改成先打開元件、畫面那段包 `try/catch`。
  ⑦ 作者看過：**燃燒不要身上的火、只靠變色**（玩家與怪物都是）⇒ 拿掉 `StatusVisuals` 的火，FlameTable 第 4 列一併刪除（回到改動前）。多種減益同時在身上時只染一種（先上身的），作者說可以。
  <br>**作者要做的**：Reimport `status_atlas.png`、`status_atlas_index.txt`；進關卡用作弊面板「狀態」分頁上狀態，看狀態列、tip、怪物頭上圖示、染色、燃燒的火與中毒的泡；挑不挑備選圖示。

* [x] **狀態效果系統 buff／debuff／DoT：第①②階段（⏳ 已編譯、未實測；`feat/status-effect`、未 commit）**（2026-11-18，作者交辦較大的系統：先研究運作與呈現、討論四輪才開工；見 [STATUS_EFFECT.md](STATUS_EFFECT.md)）
  ① **拍板的設計**（全部寫進 STATUS_EFFECT）：雙向；第一批 11 種；有強度的效果等級加強度、控制類等級加機率；觸發時機屬於效果本身（同一 buff 不同時機＝不同珠子）；頭目免疫行動控制含減速；換圖保留、離開關卡清空；DoT 數字合併；效果分**攻擊／防禦／輔助**三類（手套＝防禦、鞋子＝輔助）。
  ② **第①階段**：開分支（用 `git branch`＋`git symbolic-ref`，不碰 index、不留 lock）；`GemTarget.Support`、`EquipClass.Boots`、鑲嵌擋輔助類（語言 4020；4017／4018 改成「攻擊類」「防禦類」）；MonsterData 芙蓉 13、榕樹妖 14 的 `Controllable` 補 0。**順手修 F48**：浮游武器把 `Controllable` 當「劇情演員」過濾 ⇒ 一直打不到艾爾文／夏綠蒂，補 0 後連芙蓉、榕樹妖也會打不到。
  ③ **第②階段**：新表 `StatusEffectTable`（MainScene `GemTableProvider` 直接改 YAML 掛上）、`Combat/Status/` 三檔、`DamageInfo.IsStatusTick`、CombatSystem 步驟 2b（狀態乘數，跟裝備層相乘）、兩個 `TakeDamage` 遇到狀態 DoT 跳過受擊反應、移速（玩家 FixedUpdate、`MonsterActuator.SpeedMultiplier`、FlyingBrain）、`DamageNumberManager.ShowDot／ShowHeal`、RunProgress 開始／結束一趟清空、作弊面板「狀態」分頁、語言表 12001–12042。
  ④ **為什麼 DoT 要另一個旗標**：原本的 `IsDot`（地面特效）照樣走 `TryHitReaction`——每跳都觸發無敵＋閃白，而且 `TryHitReaction` 一開頭 `StopAllCoroutines` 會打斷正在進行的擊退。燃燒每 0.5 秒一跳的話，玩家的武器會一直撞在 DoT 留下的無敵時間上（燒著的怪反而更難打）。
  ⑤ **GPT 產圖流程測試**（2 次額度，正常）：第一版畫成器物（火盆、毒葫蘆、鈴鐺），縮到 32px 看不出是什麼；作者要純符號 ⇒ 第二版火焰／一攤綠液／漩渦（作者看過，中排 A 版）。工作夾 `TempImage/status_icons/`。
  ⑥ 全專案 Roslyn 編譯（DipanVfx、Ballistics、主遊戲有／無 UNITY_EDITOR、主遊戲 Editor）0 錯誤。
  <br>**作者要做的**：Reimport StatusEffectTable／MonsterData／LanguageTable／GemTable；按 L →「狀態」分頁驗收（STATUS_EFFECT §8）。

* [x] **特效巡視＋傳送點外型重製（⏳ 已編譯、未實測；`develop`、未 commit）**（2026-11-18，作者：巡視有沒有粗製濫造的特效、傳送點不好看要重做（外型差不多、漂亮一點）；見 [DIPAN_VFX.md](DIPAN_VFX.md) §4c）：
  ① **巡視**：VfxTable 53 列＋地面特效抽幀總覽（`TempImage/dipanvfx_work/audit/`），清單已給作者挑、**沒動任何東西**——優先：7 怪物死亡、10 招喚怪物、5 地上物破壞、30 變身煙塵；卡通火 4/47/16/17/48/33；卡通爆炸 43（**血魔重炮、落星羅盤還在用舊爆炸圖**，填 `HitBurstID` 即可換）/26/42/50/55；其他 11/2/44/59、地面特效 3/6；32/34/35 圖資料夾是空的但沒人用。
  ② **傳送點**：DipanVfx 新增 `TeleportMarkerFx`（全程序：深色光池＋流動亮邊＋漣漪＋漩渦絲＋中央光柱＋升起光點，出現時淡入）、shader `Custom/DipanPortalPool`／`Custom/DipanLightBeam`、新表 `TeleportFxTable`（1 列，留空＝預設）；`MapLoader.teleportFxStyleId`（預設 1，沒這列退回 VfxTable 6），`TeleportMarkerById`／togglePortal／冷光照舊；MainScene VfxManager 接表。
  ③ 地圖編輯器「傳送點對位」改掛同一個 `TeleportMarkerFx`（`CustomVfxSource.EnsureDatabases` 不必先開預覽器）；特效預覽器「自製特效」加「傳送點」。④ numpy 模擬調過；全專案 Roslyn 編譯 0 錯誤。
  <br>**作者要做的**：Reimport TeleportFxTable；進有傳送點的地圖看，或在預覽器調。

* [x] **火焰拋擲彈落地爆炸重製（⏳ 已編譯、未實測；`develop`、未 commit）**（2026-11-18，作者：落地爆炸也很糟；見 [DIPAN_VFX.md](DIPAN_VFX.md) §4b）：舊的是 VfxTable 1（8 張卡通像素花朵爆炸，最後一幀跳回第 3 幀）。
  ① DipanVfx 新增 `ExplosionBurst`（白光＋3～5 團火球＋黑煙＋貼地衝擊波圈＋火星）與 shader `Custom/DipanFireball`（依年齡白熱→橘→暗紅、外緣先冷成黑煙、噪聲溶解；黑煙模式共用）、`Custom/DipanShockRing`（程序圈）；新表 `ExplosionTable`（1 列）。
  ② 武器表新欄 **`HitBurstID`**（`HitEffectID` 右邊、universal）：火焰拋擲彈 4 填 1、`HitEffectID` 1 清空；`TrySpawnHitEffect` 多一個 `burstRadius`，拋物線落地傳 `AreaRadius×BulletScale`。`VfxManager.SpawnExplosion`、MainScene 接 ExplosionTable。
  ③ 圖：ChatGPT 同一對話 1 次額度，黑底 6 種火球雲（切圖用連通區塊，GPT 的寬火球跨到隔壁格）。④ 預覽器「自製特效」加「爆炸」（可調範圍半徑）。
  ⑤ **發現**：這把武器的傷害半徑其實是 5（2.5×2），舊圖只畫到 2.5；數值未動，新衝擊波圈畫在 5、火球限制在 2.5 內。⑥ numpy 模擬後把溶解改成前慢後快、冷卻成煙提早。全專案 Roslyn 編譯 0 錯誤。
  ⑦ 作者看過：爆炸被地上燃燒蓋住看不清楚 ⇒ **移除火焰拋擲彈的地面燃燒**：配方 12 `GroundEffectID` 8 → 空（`GroundEffectHitTarget` 的 Ground 留著，沒有 ID 時不作用）；配方 12 只有武器 4 在用。作者確認爆炸 OK 後**加回**（`GroundEffectID` 回到 8，RecipeTable 與改動前相同）。
  <br>**作者要做的**：Reimport WeaponTable／ExplosionTable／RecipeTable。

* [x] **火焰特效重製＋共用特效套件 DipanVfx＋地圖編輯器「自製特效」預覽分頁（⏳ 已編譯、未實測；`develop`、未 commit）**（2026-11-18，作者覺得火焰環繞彈的火、火焰拋擲彈落地的火很難看，要求用 shader＋幾張圖重做，並把 AI 做的 shader 特效（含地刺）都整合進特效預覽器；見 [DIPAN_VFX.md](DIPAN_VFX.md)）：
  ① **舊火為什麼醜**：環繞彈的 6 幀火各畫各的、12fps 一跳一跳，而且子彈圖跟著飛行方向轉 ⇒ 繞圈時火尖朝玩家；焚地是 160px 像素風、一圈正面小火苗貼在地上像貼紙、12 幀幾乎不動、時間到直接消失。
  ② **共用套件** `DipanVfx/`（repo 根目錄，兩個專案 manifest 都 `file:../../DipanVfx`）：地刺的 shader＋程式、`CsvTable`／`CsvUtil`（純 C#）**連 .meta 搬進來、GUID 不變**；取圖與 Y 排序收成 `VfxAssets` 兩個接口（遊戲＝Resources.Load＋MapDepthSort、編輯器＝直接讀主遊戲 png＋.meta）。作者同意的理由：特效只有一份，預覽器看到的＝遊戲裡的。
  ③ **火焰**：shader `Custom/DipanFlame`（靜態圖的 alpha 當熱度 → 兩層往上捲的噪聲扭曲＋侵蝕 → 三段色帶上色；傾斜／起燃／熄滅），`FlameVisual`（跟著子彈但不跟著轉、依速度往後倒＋拉長、甩小火、冒火星）、`FlameHost`（分裂子彈靠 Instantiate 複製標記，自己也燒）。武器表新欄 **`FlameStyleID`**：環繞彈 3→1、焚天火雨 61→2，兩把的舊序列圖三欄清空。主遊戲 5 個生子彈的地方都走 `WeaponCastService.AttachFlame`。
  ④ **地上燃燒**：GroundEffectTable 新欄 **`FireStyleID`**（8、9 填 1）——不畫序列圖，改由 `GroundFireBurst` 畫焦土（`Custom/DipanScorch`：中心往外燒開、裂紋餘燼明滅、由外往內冷卻、焦痕多留 0.8 秒）＋立著且跟角色 Y 排序的火舌（一條條換位置重燃）＋火星（`VfxEmbers`）；傷害照舊。
  ⑤ **圖**：ChatGPT 燃燈劫專案（對話「Generate火焰素材_sheet」，2 次額度）——6 種火焰（**純黑底**，亮度轉 alpha）、俯視焦土（洋紅底，去背後拆焦土本體＋餘燼遮罩）。新表 `FlameTable`（3 列）、`GroundFireTable`（1 列），MainScene VfxManager 已接。
  ⑥ **地圖編輯器**：特效預覽器分「素材庫／自製特效」兩頁；自製特效＝左三張表、中舞台（遊戲同一份程式；格線、1.95 高參考人形、亮地板、地刺模擬子彈／火焰靜止·環繞·墜落／地上燃燒＋傷害圈）、右欄位即改即播、「存回 CSV」只改動過的列。
  ⑦ **驗證**：作者把 Unity Managed 複製到 Downloads 後，容器用 .NET 8 Roslyn 把套件、Ballistics、主遊戲（有／無 UNITY_EDITOR）、兩個 Editor 組件、地圖編輯器全部編過，0 錯誤（PROBLEMS **I12**）；numpy 重現火焰 shader 看形狀，核心過曝 → 預設亮度 1.6→1.35。
  ⑧ **作者實測修正（同日）**：火焰環繞彈結束後一圈火留在原地不消失——`FlameVisual` 用 `_host != null` 判斷「有沒有跟著宿主」，子彈被 Destroy 後 Unity 的 `== null` 成立，連熄滅分支都進不去；改用 `_attached` 旗標（PROBLEMS **F47**），重新編譯 0 錯誤。
  <br>**作者要做的**：開兩個專案讓 Unity 解析新套件；主遊戲 Reimport WeaponTable／GroundEffectTable／FlameTable／GroundFireTable；在編輯器預覽器調到順眼存回。

* [x] **紅嫁衣調整（作者實測回饋）**（2026-11-17）：① 客廳 2 家族合照劇情接 giveItem「家族合照-藥水」（201 小回血瓶 ×3，一趟一次；三份地圖同步）② 兒童彈弓配方 10001 `FireInterval` 留空 → 1.5 → **0.7** 秒（1.5 打起來太痛苦） ③ 芙蓉（MonsterData 13 紅嫁衣）HP 500 → **300**（彈弓打中 30 發）。艾爾文太硬的問題見同日對話：×10 是血量與傷害一起放大、比例沒變，是枯枝輸出（每秒 30）對這隻 boss 太低，待作者決定怎麼平衡。**要 Reimport RecipeTable、MonsterData**。
* [x] **掉寶落在牆裡撿不到（⏳ 未編譯未實測）**（2026-11-18 作者實測：榕樹妖的枯枝掉在樹幹後面）：`InteractionManager.DropStack` 落地前挪到最近的「可走＋玩家走得到」的點。見 [PROBLEMS.md](PROBLEMS.md) K5。
* [x] **結算畫面新證明演出（⏳ 未編譯未實測）**（2026-11-17 作者規格）：有新證明時返回鈕先藏 → 獎勵列表先只排非證明的東西 → 條件字破碎變金 → 證明 B→A→S 一張張接到列表最後（讓位 → 該格閃光 → 淡入）→ 返回鈕淡入；ESC／左鍵跳過。只改 `ResultPanel.cs`，細節見 [LEVEL_END_FLOW.md](LEVEL_END_FLOW.md)〈劇本證明三行〉。
* [x] **HP 血球左緣露出紅色**（2026-11-17）：框圖 `BottomControlPanel_Bg` 本身畫了一顆實心紅球（圓心≈196,355、r≈100），液體圓盤原本放在 (210,350) r115，偏右上，殘血時（圓盤上半是暗玻璃）左緣就露出底圖的紅球。`BottomHudPanel.HpCenter` 改 **(196,355)**、`OrbRadius` 115→**110**（藍球 r≈101，110 仍全蓋住，圓心不動）。
