# 燃燈劫 (Burning Lamp: Rebirth of Ruin) — 開發文件總覽

> **遊戲正式名稱**：中文《**燃燈劫**》／英文 **Burning Lamp: Rebirth of Ruin**。（開發代號 Project Dipankara / 燃燈計畫。）

2D 俯視角動作遊戲（Steam）。核心概念啟發自《無限恐怖》：場景中有一尊**燃燈古佛**為守護者，真正的邪惡能量從佛像背後的**隧道**散發。核心戰鬥迴圈與底層架構已完成，採 CSV 資料驅動的配方／武器系統。

> ⚠️ **要產任何圖片素材前，務必先讀 [AI_IMAGE_GEN_GUIDE.md](AI_IMAGE_GEN_GUIDE.md)**（已驗證的產圖流程、去背方式、踩過的雷；產「飛行投射道具」時特別看第 7 節）。
>
> 🧯 **第一次看這專案、或遇到怪問題前，先讀 [PROBLEMS.md](PROBLEMS.md)**（踩過的坑與解法）。**之後每遇到一個新坑，請在那裡新增一則（症狀→原因→解法），避免重複踩。**

## 文件地圖（依任務挑相關的讀，不必整包看完）

| 文件 | 內容 | 什麼時候讀 |
|---|---|---|
| [ARCHITECTURE.md](ARCHITECTURE.md) | 雙模組解耦、邊界規範、物理設定（Layer／Tag／碰撞矩陣）、美術資源架構 | 動到跨模組、Layer、物理、資源結構前 |
| [BALLISTICS.md](BALLISTICS.md) | 彈道系統 `Sorrows.Ballistics`：ProjectileData／BallisticsEngine／BulletInstance／行為介面 | 改子彈生成、飛行、碰撞、彈道行為 |
| [RECIPE_AND_WEAPON.md](RECIPE_AND_WEAPON.md) | CSV 雙表的**程式面**：`CsvTable` 依表頭取值、`WeaponModeSpec` 規格表（單一真相）、`RecipeEntry.FromFields`、Recipe／WeaponManager（含模擬武器覆蓋掛點）、BounceTarget、序列圖、SpriteAngleOffset | 改讀表程式、加新模式／新欄位、接武器效果模擬系統 |
| [ACTORS_AND_COMBAT.md](ACTORS_AND_COMBAT.md) | 玩家控制器、怪物 AI、受擊反應系統（閃爍／擊退／無敵）；**玩家攻擊動畫的出手幀制**（〈攻擊動畫怎麼播〉，2026-12-07） | 改玩家或怪物行為、受擊反應、**玩家攻擊動畫／發射時機** |
| [MONSTER_SETUP.md](MONSTER_SETUP.md) | 怪物量產（route B：程式逐格動畫、地圖素材管線載圖、零 prefab/Animator；idle/walk 必備、attack 可選、防呆；CSV 加 AnimFPS）<br>**CSV 表尾欄位總表**：逐動作顯示倍率（`IdleScale/WalkScale/AttackScale/JumpScale`）、命中幀／放彈幀（`AttackHitFrame`／`ReleaseFrame`）、自爆三欄（`BombDamage/BombRadius/BombFuse`）、踐踏兩欄、**掉落表 `DropTableId`**、**移動拖尾 `MoveTrailFx`** | 量產新怪、換怪物外觀、加怪物動作動畫、**調某隻怪的大小／命中時機／掉落／拖尾** |
| [MONSTER_SPEECH.md](MONSTER_SPEECH.md) | 怪物頭上對話框（CSV 句子1~4＋血量%門檻、發現玩家後隨機說、boss 頻率兩倍、白底黑線泡泡三種形狀：方／圓／尖刺（程式依文字畫外框、字級固定、中文標點斷行）＋避邊） | 加/改怪物台詞、調說話頻率、換對話框底板 |
| [BOSS_MODULE.md](BOSS_MODULE.md) | Boss 戰鬥模組框架（一隻強怪＝一個 Brain 模組：MonsterContext／MonsterWeaponUser seam）＋**§7 撲擊型（狗/狼）`PounceBrain`：觀望→蓄力→直線撲擊→收招；§7.6 有「加一隻新犬類怪」的 SOP**＋**§8 射手型（弓/弩/火槍）`ArcherBrain`：評估「原地射得到嗎」→射不到才移動；§8.4 是怪物投射武器管線 `WeaponCastService`（玩家與怪物共用發射）**＋**§10 近戰追擊 `MeleeChaseBrain`：貼身才揮武器、揮的期間站定把動作做完才能再移動（`ChaseBrain` 會舉著劍追人）**＋**§9 跳躍踐踏型 `LeapSlamBrain`：開場一記躍擊→落地裂地 AOE→之後永久追擊；傷害＝短命 trigger＋既有接觸傷害，裂痕＝程序化 `GroundCrack` shader；騰空靠 `IAirborneVisual` 把影子與 Y 排序扣回地面**＋**§11 自爆型 `SuicideBombBrain`：走到身邊點引信→閃爍預告→一次性爆炸圈＋自毀；進了引信就一定爆、被打死不爆**＋**§12 飛行型 `FlyingBrain`／蝙蝠 `BatBrain`：地面點＋高度（影子留地上）、只有牆擋、繞目標盤旋→從左右兩側 V 字俯衝咬一口→換 walk 拉高；蝙蝠休息時倒吊、失去目標到地圖上方另找棲點**＋**§13 血霧型 `BloodMistBrain`（菁英血衛士）：遠了被紅霧（BossAura 紅色版 shader）吞沒、化成無敵血霧追過去，貼身吹散紅霧現身揮刀；無敵＝換到 Mist 層讓武器穿過**＋**§15 劇本同伴 `CompanionBrain`（所有同伴共用：跟隨／發呆／交戰輪流、每 2 秒 1 傷害；攻擊方式依 CSV `CompanionStyle` 可替換，近戰／旋轉）**＋**§14 夏綠蒂公爵 `DukeCharlotteBrain`（血族頭目）：慢走＋原地旋轉 8 方向血球（配方 SpreadAngle 315）＋跳出畫面再砸下來的跳躍（jumpStart／jumpLanding 兩段、切頭幀藏在鏡頭外）＋50% 起每 10% 一次撞牆反彈的旋轉衝刺大絕**＋**§16 17 聖子・艾爾文 `HolyPrinceElvinBrain`（狂族頭目）：近戰＋每 5 秒跳劈三向貼地衝擊波＋受擊前閃避（子彈預判／受擊攔截、無敵走 Mist 層）；50% 起每 10% 五波隨機扇形血色衝擊波**＋紅嫁衣女殭屍（逃跑＋召喚）＋召喚做成表驅動武器（RecipeTable Mode=Summon＋四欄） | 做/改 boss 與強怪戰鬥模式、加召喚、讓怪物用武器、**加會撲擊的獸型怪**、**加會射東西的遠程怪**、**加會跳躍踐踏的怪**、**做落地裂地那類地面 shader**、**怪「舉著攻擊動作還在移動」**、**加會自爆的怪**、**加飛行怪／蝙蝠**、**做「某段時間打不到」的怪（化霧／虛體）**、**做環狀彈幕／撞牆反彈的衝刺／起跳落地分兩段的跳躍**、**調整劇本同伴的出手方式**、**做會閃避玩家攻擊的怪**、**用「跳起來／身體散開」的序列圖** |
| [COMBAT.md](COMBAT.md) | 戰鬥傷害系統：玩家 HP/MP（CombatStats）、中央傷害結算（DamageInfo/CombatSystem）、武器耗魔（ManaCost）、怪物接觸傷害＋減傷、血/魔 HUD、頭上浮動傷害數字、加成/減傷/DOT 掛勾 | 改傷害結算、加 HP/MP/魔耗、傷害加成/減傷、接觸傷害、血魔條、傷害數字 |
| [SHADOW.md](SHADOW.md) | 角色腳下橢圓影子（BlobShadow，程序生成、自動跟隨、玩家與怪物自動掛）＋**影子錨點表**（每角色每動作一組、Project Tools 自動算＋拼圖檢視＋手改 manual 覆寫；〈手動調整影子〉是作者操作手冊） | 改影子外觀/大小、給新角色加影子、**影子對不準** |
| [CHARACTER_SETUP.md](CHARACTER_SETUP.md) | 主角外型：**已改走路線 B（程式逐格動畫、血統換外型）**——Characters/SequenceImage/<系列>/<血統>/idle·walk·dead、`Bloodline` 欄/`SetBloodline`；下半為舊 Animator 流程（已取代，存參考） | 換主角外型、加血統、加死亡動畫 |
| [ANIMATOR_ADD_STATE.md](ANIMATOR_ADD_STATE.md) | Animator 新增一個狀態的速查（做 clip→加狀態→參數連線→程式觸發→清垃圾，單張/序列圖皆有） | 給角色加新動畫狀態（死亡/攻擊/受傷…） |
| [GROUND_EFFECT.md](GROUND_EFFECT.md) | 地面特效鏈式觸發 AOE ＋ 拋物線型武器 ＋ **背景旋轉符號層（SigilPath，可在任何地面特效的圓上疊一張自轉的法陣／符文，目前無人使用、備用中）** | 改地面特效、拋物線、AOE、想給某個特效加旋轉符號 |
| [LASER.md](LASER.md) | 雷射／連鎖閃電／落雷的行為（LaserBeam 幾何與命中、主遊戲串接）；外觀在 DIPAN_VFX §4d | 改雷射、連鎖、落雷行為 |
| [VFX.md](VFX.md) | 一次性特效：發射特效（玩家身上）＋ 擊中特效（命中點），VfxTable 原語 | 加／改發射或擊中特效 |
| [GROUND_SPIKE.md](GROUND_SPIKE.md) | **地刺**（2026-11-17）：子彈沿路從地底刺出一排尖刺（GroundSpikeTable＋shader `Custom/GroundSpike`＋物件池），石刺／樹根刺兩組圖，每點根數、高度、傾斜、刺出／停留／收回時間全部可調 | 改地刺外觀或手感、做新的「從地裡冒出來」的特效 |
| [DIPAN_VFX.md](DIPAN_VFX.md) | **自製 shader 特效套件 DipanVfx**（2026-11-18；repo 根目錄 `DipanVfx/`，主遊戲＋地圖編輯器共用）：火焰（FlameTable，武器表 `FlameStyleID`：子彈變一團會燒、會拖尾的火）、地上燃燒（GroundFireTable，GroundEffectTable `FireStyleID`：焦土＋火舌＋火星）、爆炸（ExplosionTable，武器表 `HitBurstID`：白光＋火球＋黑煙＋衝擊波圈）、傳送點外型（TeleportFxTable：光池＋光柱＋光點，全程序）、**光束外觀（BeamFxTable，武器表 `BeamFxID`：雷射／鏡光／電光／氣功砲，雷射・連鎖・掃射共用）**、**靈獸（SpiritFxTable，武器表 `SpiritFxID`、`Mode=Spirit`：在畫面亂游的電龍等）**、**血球（BloodSphereTable：喝血統藥劑時包住趴著的玩家、洶湧、縮回的那顆，2026-12-11）**、**雨雲（RainCloudTable，`Mode=RainCloud`：應龍專武「應龍淚」，2026-12-28）**、地刺、火星粒子；**地圖編輯器特效預覽器「自製特效」分頁可即時調表、存回 CSV**；做新 shader 特效的固定流程與驗證方式 | 改火焰／地上燃燒／地刺／光束／靈獸的外觀、**做任何新的 shader 特效**、在編輯器裡調特效 |
| [EFFECT_LIBRARY.md](EFFECT_LIBRARY.md) | 地圖編輯器端「特效素材庫＋預覽器」：原始包(`allEffects/`)→通用整理腳本(`organize_bundle.py`)→`Effects/`→特效預覽器（瀏覽/換色/匯出）；放 Assets 外、不被 sync、挑好再手動貼進遊戲 | 整理/瀏覽買來的特效包、挑特效貼進遊戲前 |
| [EFFECT_WEAPONS.md](EFFECT_WEAPONS.md) | Effects 全庫審閱、特效武器化原則、已實作武器與下一批候選 | 從特效庫設計／擴充武器、查新武器素材來源 |
| [CHARGE_MODE.md](CHARGE_MODE.md) | RecipeTable 集氣模式：按住／放開流程、3 秒倍率、藍紅集氣特效與持續武器互斥規則 | 啟用集氣武器、調整集氣倍率／特效或排查輸入互斥 |
| [RECIPE_DESCRIBE.md](RECIPE_DESCRIBE.md) | **RecipeTable 填表手冊**（2026-11-17 起行為欄填等級 `PierceLv`／`SplitLv`… 、分裂角度改 `SpreadSpacing`＋`SpreadMaxAngle`；2026-08-26 新表：一列一種 `Mode`、50 欄分群（含 2026-08-26 晚加的連擊 2 欄、平行 3 欄）、空白＝預設；2026-09-30 加迴旋模式 `Boomerang`＋`BoomerangCount`；2026-10-01 加浮游模式 `Familiar`（裝備就自動攻擊，本體外觀三欄在 WeaponTable）；模式 × 欄位矩陣、能力珠 × 模式矩陣、GroundEffectID 在各模式的角色、舊表遷移對照） | 填／改配方表、加新模式或新欄位、想知道某顆珠子對某武器有沒有用 |
| [PASSIVE_WEAPON.md](PASSIVE_WEAPON.md) | **被動武器掛載系統**（2026-10-01；**2026-12-03 改成「加裝技能」：被動武器＝GemTable 的一種效果（`PassiveWeaponID`），裝備 `InnateFx` 自帶／血統 `Effects` 自帶／珠子，同種等級相加只出一把、等級＝每次射幾道；下面講的 `PassiveWeaponIds` 是舊掛法**）：「裝備著就自己運作、沒有扳機」的武器（目前＝浮游 `Familiar`）不佔當前武器、可與主武器並存；`ItemTable`／`BloodlineTable` 同名欄 **`PassiveWeaponIds`**（分號分隔）決定誰帶著它；`PassiveWeaponSet` 收集三種來源、每把過珠子容器（珠子影響全身）、`WeaponFamiliar` 一元件管多組 | 做／改應龍水珠這類被動武器、要讓某件裝備或某個血統附帶被動武器、加新的被動型模式 |
| [WEAPON_WORKBENCH.md](WEAPON_WORKBENCH.md) | **武器工坊**（Unity EditorWindow，`Project Tools → 武器工坊`）：選外型／選 Mode／只顯示有效欄／名稱下拉／範圍提示，Play 中改值立刻射出去（`SimulationOverride`），真鑲珠子有效，一鍵存回 CSV | **做／改任何武器或配方時優先用它，不要手改 CSV**；接新欄位／新模式後看視窗有沒有跟上 |
| [PROGRESS.md](PROGRESS.md) | 已完成項目的變更日誌（**倒序，最新在最上**；較舊條目原文封存在 [archive/PROGRESS-archive.md](archive/PROGRESS-archive.md)，檔頭有逐條索引） | 想了解歷史脈絡 |
| [AI_IMAGE_GEN_GUIDE.md](AI_IMAGE_GEN_GUIDE.md) | 產圖流程與規範（Scenario 版） | **任何產圖前** |
| [../tools/art/README.md](../tools/art/README.md) | **美術工具箱總表**：去背、立繪／角色圖對齊、表情差分、轉換面板／對話框模擬、序列圖量測與 dead 修正、影子錨點、UI 圖示換風格——「要做什麼→用哪支」＋開工作夾指令 | 要處理任何圖片前（先找現成工具） |
| [CHATGPT_IMAGE_WORKFLOW.md](CHATGPT_IMAGE_WORKFLOW.md) | **AI 自行操作 ChatGPT 網頁產圖→下載→去背驗證→放進專案**的操作手冊（要先跟作者要的權限、工具、單張迴圈、踩雷表）；⚠️ **開工前先確認 Claude 對話是「自動核准（Auto）」模式，否則無法上傳參考圖** | 作者請你「自己開 GPT 畫圖」時 |
| [ART_DIRECTION.md](ART_DIRECTION.md) | **美術紀律**（畫面經營規則書：色彩劇本、明度階層、邊框剪影、特效語言、全屏質感、接地與生命感、UI 語彙；含給繪圖 AI 的產圖檢核表與截圖自檢表） | **委託產任何素材前**、調場景觀感、覺得「畫面組起來不漂亮」時 |
| [art_direction/](art_direction/README.md) | **美術規範準則資料夾**：8 份分域準則——場景／地上物／角色圖／立繪／UI icon（ChatGPT 繪製域）＋場景特效／氛圍 shader（Claude 域）＋AI 委託工作流程 SOP；索引含分工表 | 委託/動手做任何領域的素材、特效、shader 前 |
| [MapEditor_DESIGN.md](MapEditor_DESIGN.md) | 地圖編輯器設計與 `.dipanmap` 格式 | 改編輯器、看地圖格式 |
| [MAP_LOADER_SETUP.md](MAP_LOADER_SETUP.md) | 主遊戲端地圖載入器(MapLoader)、素材同步、Unity 接線 | 動地圖載入、牆/可走/出生點、素材同步 |
| [MAP_SYSTEM.md](MAP_SYSTEM.md) | 多圖串接（MapsTable／傳送點／MapManager）＋地圖狀態持久化概念 | 串接關卡多張地圖、傳送點、規劃狀態持久化 |
| [DESTRUCTIBLE_OBJECTS.md](DESTRUCTIBLE_OBJECTS.md) | 可破壞地上物 + 破壞特效(VfxTable ID 5) | 改地上物破壞、換破壞特效 |
| [UI_SYSTEM.md](UI_SYSTEM.md) | UI 底層框架（uGUI + 全程式建構、多場景常駐、UIManager/UIPanel/UIBuilder、暫停與輸入閘門、共用拖放與視覺元件 IconFit/SlotOutline） | 做任何 UI（背包/設定/HUD…）、加新面板前 |
| [BOTTOM_HUD.md](BOTTOM_HUD.md) | 底部操控列 HUD（燃燈佛框）＋ 左HP/右MP 液體血球（著色器液體、搖晃、懸停數字、暗場景調色）；取代舊左上角 HudPanel | 改底部 HUD、血球外觀/顏色/亮度/搖晃、血瓶槽位置 |
| [SCENE_TIP.md](SCENE_TIP.md) | **進場表演**：**卍字進場**（§0，2026-09-17；離場卍字的倒放——從天而降、落地吐出主角，整段暫停）＋**場景說明**（進圖後畫面上方淡入一次場景名＋血紅分隔線，整段暫停遊戲）：MapsTable 的 `SceneTip` 欄填 key → 載 `UI/Texts/SceneTipPanel_Text_<key>`；**同一趟關卡同一個 key 只跳一次**（所以整關房間可全填同一個 key）；掛在 `FireEnterTriggersRoutine` 等過場播完才跳 | 加/改場景名字圖、想讓某張圖跳（或不跳）名字、調字級位置節奏、**改進場卍字** |
| [INVENTORY.md](INVENTORY.md) | 背包系統（InventorySystem 資料層 + InventoryPanel、**裝備包/消耗品包雙頁籤＋分頁**、ItemTable.csv、icon 規格與**自動正規化**、格子座標）＋**雙武器（2026-12-03：兩把武器、Q 鍵／頁籤切換、待命那把不算全身、冷卻各自獨立、環繞彈一把一組）** | 改背包、物品、裝備欄、加 icon、動格子提示、**動武器切換／第二把武器** |
| [STORAGE.md](STORAGE.md) | 倉庫系統（StorageSystem + IItemGrid、倉庫+背包並排面板、點擊/拖放搬運、每角色獨立、存檔接線） | 改倉庫、做搬運 UI、套倉庫圖 |
| [GEM_SOCKET.md](GEM_SOCKET.md) | **能力珠鑲嵌系統**（物品實例：表格只是模板、玩家手上那一件另外存；能力容器：攻擊讀容器不讀武器表；GemTable 一種珠子一列；ItemManager 唯一工廠骰孔數/等級；RandomRules 全遊戲機率） | **動武器/裝備/背包/掉落/存檔之前**；加能力珠、改鑲嵌、調孔數機率 |
| [GEM_CATALOG.md](GEM_CATALOG.md) | ⚠ **數值與範例已過期（2026-11-17 改版，待重寫；現行看 EQUIPMENT §4.2）** **能力珠圖鑑**（25 顆珠子每一顆：改哪個欄、對哪些模式有效、三級數值、拿現有武器算的範例、坑、流派搭配）— 企劃／測試看這份，系統原理看 GEM_SOCKET |
| [FORGING.md](FORGING.md) | 鍛造介面（Y 鍵開；鐵砧中央放武器/裝備、左右 6 個鑲嵌孔依裝備孔位數解鎖、底部兩顆按鈕尚未接功能；重用 ISlotView/SlotDragController 拖放地基） | 改鍛造介面、做鑲嵌/拆裝備、接鐵匠 NPC、加裝備孔位數 |
| [INTERACTION.md](INTERACTION.md) | 互動系統（InteractionManager：靠近按 F、道具拾取點、地上掉落物、星星標示、中央 toast） | 改拾取/掉落/觸發點、星星特效、提示 |
| [NPC_SYSTEM.md](NPC_SYSTEM.md) | **NPC 系統**（編輯器 NPC 分頁放置、原地/來回走動、按 F 交談走 DramaTable、對話後開介面 panelId、接觸發鏈；NpcTable.csv 分表、圖沿用 Monsters/SequenceImage、陣營 Neutral＋FactionRelations 單一判定） | 放/改 NPC、加 NPC 種類、做對話商人、未來護送/陣營前 |
| [FACTION.md](FACTION.md) | **陣營系統**（三方陣營劇本：狼人×吸血鬼×主角——和平/開戰/結盟三態、factionWar·joinFaction 鏈動作、演戲傷害 1/100、結盟切 Ally 層打不到；規則單一真相在 FactionRelations.cs） | 做多方陣營劇本、動「誰能傷誰」、加陣營前 |
| [GACHA_SYSTEM.md](GACHA_SYSTEM.md) | **祭壇抽選系統**（邪佛廣場走到祭壇按 F 抽選：四層資料架構讓「武器/裝備/血統/道具」大項可隨時增刪、打通關卡解鎖新內容進池、老虎機表演＋十連結算面板；**金錢改成獨立數字不再是背包道具**、血統藥劑一次性換外型；新觸發 `openPanel`／`unlockRoll`、新條件「最低/最高完成關卡數」＋「條件不成立時」） | 加/改抽選大項或池內容、放新祭壇、改抽選介面表演、動金錢或血統 |
| [EXCHANGE.md](EXCHANGE.md) | **兌換系統（兌換所）**（2026-11-15，⏳ 未實測；2026-11-16 貨幣定案＝**功德值＋B／A／S 劇本證明**，§5）：主神空間式兌換——分類下拉、名稱搜尋、稀有度篩選、只看買得起／收藏、排序、列表／縮圖／大圖三種檢視、詳情兌換彈窗；`ExchangeTable.csv`（價格可多種貨幣）；**稀有度白藍黃紫的全遊戲定義（§2）**；貨幣登記表（銅錢可用、勳章／點數預留） | 改兌換所、定價、**任何要顯示稀有度的地方**、開放新貨幣 |
| [EQUIPMENT.md](EQUIPMENT.md) | **裝備體系**（2026-11-17，分支 `feat/equipment-rarity`；第①階段地基已做、⏳ 待驗收，②～④未動工）：品質＝特殊效果數（一般／良品／珍品／極品）、部位 × 效果類別的有效性、24 種效果三種算法（百分比／純等級／加值）＋全身等級相加、基礎屬性填數值、生成規格 `[q;s;fx;lv]`（寫死或動態骰）、數值尺度 ×10、舊武器遷移、四階段實作 | **動武器／裝備／珠子／掉落／兌換／抽選的數值或品質之前** |
| [STATUS_EFFECT.md](STATUS_EFFECT.md) | **狀態效果 buff／debuff／DoT／控制**（2026-11-18，分支 `feat/status-effect`；六階段，①②已編譯 ⏳ 待驗收）：一張 `StatusEffectTable`、唯一施加入口 `StatusSystem.Apply`、玩家與怪物都掛 `StatusController`（沒狀態時停用）；疊加四種規則、DoT 0.5 秒共用時鐘＋合併數字、狀態 DoT 不觸發無敵／閃白／擊退、乘數跟裝備層相乘、頭目（`Controllable`=0）免疫行動控制含減速、換圖保留離開關卡清空；**效果三分類 攻擊／防禦／輔助 與部位對應**；之後的狀態列、怪物頭上 icon、觸發時機、珠子化的設計 | 做／改任何 buff、debuff、DoT、暈眩冰凍、「持續一段時間」的效果；加頭目；動效果分類或部位 |
| [BLOODLINE.md](BLOODLINE.md) | **血統系統**（系列＝三階段：遊屍→毛殭→旱魃；表A 系列表＋表B 血統表、系列起始藥劑一世一次不可逆、進階藥劑全系列通用且必須逐階、SpriteFolder 同時決定序列圖與立繪、輪迴歸零回人類；**`BodyScale` 體型倍率＝腳底錨點放大、純視覺**；**變身演出**：倒下→血球包住、洶湧→球裡換裝→縮回→爬起（2026-12-11 起，取代天雷）；⚠ 五屬性只存不套用）<br>**也是玩家可見身體幾何的正典**（`FeetWorldPos` / `BodyCenterWorldPos` / `VisibleBodyHeight`） | 加/改血統或系列、動血統藥劑、換角色外型與立繪、改變身演出、**要定位或縮放任何「掛在玩家身上」的特效** |
| [DRAMA.md](DRAMA.md) | 劇情系統（drama 觸發點、DramaTable.csv、DramaPanel 模態檢視介面） | 加/改劇情、做劇情圖文 |
| [LOCALIZATION.md](LOCALIZATION.md) | 多語系／語言表（`Language.GetText(id)` 唯一取用入口、`LanguageTable.csv` id,cn,en、LanguageTableProvider、預設中文支援英文、id 分段慣例） | 加/改玩家可見字串、切語言、做多語系前 |
| [WOODSHED_LAMP_TUTORIAL.md](WOODSHED_LAMP_TUTORIAL.md) | 柴房佛燈強制新手教學（紅嫁衣第一間房：撿佛燈→裝備→強制點亮的 phase 狀態機；地上物 disappearFlag、pickup toRealBag、FireOnly 鎖移動只放行開火、PlayerController.IsAuraActive） | 改柴房教學流程、教學寫死清單、地圖佈置/傳送門門檻 |
| [STOREROOM_POTION_TUTORIAL.md](STOREROOM_POTION_TUTORIAL.md) | 儲藏室 HP 藥水強制新手教學（紅嫁衣第二間房：撿藥水→左鍵放進藥水格→強制按 1 喝；DrinkOnly 鎖、喝完 `TriggerChain.Activate` togglePortal 開傳送點123） | 改藥水教學流程、教學寫死清單、地圖佈置 |
| [TRIGGER_CHAIN.md](TRIGGER_CHAIN.md) | 觸發鏈：trigger 接 trigger（next/startDisabled/旗標條件）、動作型 giveItem/teleportTo/cameraFocus、**進場觸發 onEnter（一進地圖自動觸發、0 格不塗格子）**、傳送點綠幕連動<br>**§3.4b 震退玩家 `pushPlayer` ／ 束縛玩家 `bindPlayer` ／ 場景吞噬 `sceneVanish`（整張地圖被吞成虛空、只剩角色）（＋用 `camZone` 零程式拉遠鏡頭）**、**§3.5b 波次刷怪 `maxWaves`／`waveGroup` 與「全滅之後做什麼」** | 編排「對話→給物品→開門→傳送」這類事件流程、加條件分支、做「一進房間就播對話」、**做一波波湧怪＋清空接鏈**、**把玩家轟回定位／綁住演出**、**讓場景消失只剩角色** |
| [SAVE_SYSTEM.md](SAVE_SYSTEM.md) | 本地存檔系統（persistentDataPath、多角色 roster、統一角色存檔、轉生繼承、JSON+校驗碼、Steam Cloud 預留）＋§14 進度層（周目=generation、完成關卡=clearedModules、金錢、出生點旗標、進度 API） | 做存檔/讀檔、角色建立/轉生、物品持久化、記錄關卡/周目進度前 |
| [TITLE_AND_SAVE_UI.md](TITLE_AND_SAVE_UI.md) | 標題畫面＋三欄存讀檔 UI＋GameFlowManager 總流程（新建/繼續/覆蓋/刪除、進廣場自動存、出生點旗標、in-place 輪迴 API） | 改開場進入流程、存讀檔畫面、標題、輪迴帶物、**加/改「直接進關卡」測試選單** |
| [LEVEL_END_FLOW.md](LEVEL_END_FLOW.md) | 過關/死亡/返回廣場 → 卍字離場特效 → 結算畫面 → 回廣場（clearLevel 觸發＋fireOnFlag＋延時觸發＋倒數＋ResultPanel 美術；EndLevel 三模式） | 改過關/死亡表演、離場特效、結算版面、接 clearLevel |
| [RUN_PROGRESS.md](RUN_PROGRESS.md) | **關卡進度（RunProgress）**：一趟關卡內怪死了不復生／撿過的不再出現／掉落物與血球留原地（跨換圖記憶、離開關卡才重置）＋取得物品統一入口 `GiveItem`（**2026-11-06 起沒有臨時包：撿到即入袋、死亡保留**）＋**劇本開門即消耗與中途離開警告（§10）**＋**血球（§9：怪物 5% 掉＋每條戰鬥鏈結束自動掉 1~2 顆、碰到回最大血魔 20%；常數在 `BloodOrb.cs`）**＋F8 除錯疊層 | 改怪物重生/拾取記憶/掉落物、做掉寶、**調血球機率/回復量/外觀**、**動劇本消耗或離開警告**、加「給玩家東西」的新來源 |
| [CUTSCENE_DIRECTOR.md](CUTSCENE_DIRECTOR.md) | **劇情演出編輯器**：地圖編輯器「劇情」分頁排一段半演出半漫畫的過場（演員走位/對話/**頭上對話框**/運鏡/置中漫畫/淡黑/螢幕特效/交棒/**角色介紹（鏡頭移到角色→立繪＋姓名版＋說明，§10）**，15 種步驟、`parallelNext` 與 `background` 並行、編輯器內預覽）＋**回憶特效**（泛黃＋上下黑邊＋暫時解除場景壓暗）＋**條件旗標/完成寫旗標**（只播一次）＋**隱藏主角/關閉血量HUD**＋**`playCutscene` 鏈動作**；資料存 `.dipanmap` 的 `cutscenes` | 做/改地圖內的劇情演出、開場山道那類過場、要回憶感/頭上對話/用 trigger 觸發劇情、**做角色登場介紹**；**注意與 CUTSCENE_TUNNEL（穿隧道播影片）是兩套** |
| [BURNING_LAMP_MEMORY.md](BURNING_LAMP_MEMORY.md) | **燃燈記憶**（2026-12-17，熱鍵 J）：血統與劇本的畫冊風圖鑑——外殼固定＋**版型讀表**（`MemoryLayoutTable`／`MemoryBloodlineTable`，1920×1080 左上原點、立繪以「看得見的身體」對位）；帳號層紀錄 `saves/memory.json`（喝藥變身過才算）；語言表 14001–14999；預覽工具 `tools/memory/preview_layout.py`；⏳ 劇本分頁未做 | 動燃燈記憶、調某血統頁的版型或背景、寫血統說明文字、做劇本記憶 |
| [../ArtSource/Comics/COMIC_GUIDE.md](../ArtSource/Comics/COMIC_GUIDE.md) | **Q 版四格漫畫製作規範**（宣傳用，發臉書／IG／Threads）：版型、姓名牌／旁白／對話框樣式、GPT 出圖留白與地面比例、腳本表與合成程式、中英文版流程、已完成篇章與踩過的坑；成品、程式、字型、每篇工作檔都在 `ArtSource/Comics/`。角色個性見 [../ArtSource/Chibi/PERSONALITY.md](../ArtSource/Chibi/PERSONALITY.md) | 做下一篇四格漫畫、改已完成篇章的台詞或排版 |
| [SELECT_SCRIPT.md](SELECT_SCRIPT.md) | 選擇劇本面板（邪佛發牌選關 UI；劇本＝背包道具、selectScript 鏈動作、素材依 module 自動載、特殊裂紋框）＋ ⏳ 從第 2 輪起「系統自動 3新+1舊」發牌的設計與前置缺口 | 改選劇本 UI、接邪佛發牌、做/規劃 3新+1舊 系統發牌 |
| [DEPLOY.md](DEPLOY.md) | 打包流程（Project Tools 選單、BuildScript 打包＋驗收、場景順序、打包疑難排解） | 打包、build 出錯時 |
| [ITCH_BUTLER.md](ITCH_BUTLER.md) | **itch.io & butler 手冊**：裝 butler（台灣 DNS 坑）、登入、換機器設定清單、常用指令（`status` 查推送）、PC 用 itch app 取得、費用、itch/butler 疑難排解 | 設定新 Mac、上傳出錯、查推送狀態、**任何 itch/butler 問題** |
| [DISPLAY_SETTINGS.md](DISPLAY_SETTINGS.md) | 效能診斷面板(PerfHud：FPS/CPU·GPU ms/瓶頸/顯卡，按 P) ＋ 上架前玩家畫面設定(VSync/幀率上限/視窗模式)規劃 | 排查幀數/卡頓、做畫面設定選單 |
| [ATMOSPHERE.md](ATMOSPHERE.md) | 場景氛圍後處理＋**角色環境融合**（進圖自動量最終畫面、黑階抬升＋環境色，讓角色不像貼紙）（MapsTable 的 Atmosphere 欄 1~15：正常/幽暗/噩夢/烈日/焦土/沙塵/淺海/深海/深海+恐怖/風雪/強風/細雨/大雨/陰森森林鬼霧/電視雜訊；提燈光圈、熱浪、海洋折射、風絲、雨絲、漂移黑霧、雪花噪訊，地圖驅動、換圖即時切換） | 調某地圖陰森/炎熱/海洋/風雨/鬼霧/雜訊氛圍、做新地圖、改光圈/調色/扭曲 |
| [MAP_ENTER_EFFECT.md](MAP_ENTER_EFFECT.md) | 進場一次性效果（MapsTable `EnterEffect` 欄，進圖播一次就結束）：睜眼醒來（後處理杏眼遮罩＋模糊對焦＋亮度暗角，用在初始洞窟）＋**玩家趴地→起身連動（倒播 dead 幀＝爬起，零新素材）**。與 Atmosphere/SceneEffect 的「持續狀態」分工 | 做進場過場（睜眼/昏迷/暈眩…）、改睜眼節奏、改趴地起身、加新進場效果 |
| [SCENE_EFFECT.md](SCENE_EFFECT.md) | 場景特效（世界端）：① 地圖級 SceneEffect（MapsTable 欄，火雨）②**可放置 SceneFx**（編輯器「場景特效」分頁逐個放、SceneFxTable 驅動、stream 煙/火/冰/毒＋portal 傳送門、編輯器即時預覽）。與 Atmosphere（螢幕後處理）分工互補 | 做煙霧圍巾/噴射/傳送門、加新特效種類、調外觀、火雨、編輯器內預覽 |
| [RESOURCE_LOADING.md](RESOURCE_LOADING.md) | 資源載入與載入頁（地圖改「分幀載入＋LoadingPanel」解決進場/換圖凍住；依關卡 Resources/Loading/<module>.png 顯示載入圖、鎖輸入不暫停；讀取變慢時怎麼查、會拖慢載入的素材規範） | 進場/換圖會卡、做載入頁、放各關載入圖、調分幀批量 |
| [INTRO_COMIC.md](INTRO_COMIC.md) | 序章開場漫畫播放器（獨立 Intro 場景、全程式、`IntroComicController`）：**整頁成品圖＋導讀式鏡頭**——鏡頭平移/縮放對焦每格(Focuses：Area/Zoom/X·YOffset、可綁格)、空白鍵下一格、下墜 13~15 全篇幅 cover、右上角兩段式 Skip、整頁圖放 `Resources/InitialStory`、右鍵帶入預設。播完接墜落、落 `MainScene` 的 Tutorial_Cave | 改開場漫畫、調每格鏡頭框/縮放/位移、Skip、下墜節奏 |
| [INTRO_FALL.md](INTRO_FALL.md) | 序章「持續墜落深淵」程式動畫（獨立 Intro 場景、全程式建構、`IntroFallController`）：側面峽谷岩壁背景無限捲動＋散佈短碎條速度線 → 正面放射速度線＋時空扭曲 shader ＋色調穿越 → 收尾縮小沒入＋淡出載入下一場景 | 改開場墜落動畫、調速度線/山壁/色調/角色大小、接漫畫或進遊戲的串接 |
| [CUTSCENE_TUNNEL.md](CUTSCENE_TUNNEL.md) | 過場鏈「穿隧道→播影片→換圖」（全程式、cutscene 觸發點啟動、一次性）：`CutsceneWatcher`(地圖端串接)＋`TunnelWalkController`(按鍵走出發光拱門、等比放大、白光收尾、Canvas 1200)＋`VideoPlayerOverlay`(StreamingAssets/Video 的 mp4、黑幕先蓋再準備、淡黑換圖、Canvas 1300)；影片放哪/觸發點參數(video/targetMapId)/Unity 接線 | 改穿隧道表演、接/換過場影片、調洞口/步數/晃動、cutscene 觸發點 |
| [SCRIPTING_GUIDE.md](SCRIPTING_GUIDE.md) | **劇本編排手冊**（AI 把口述劇本做成可玩關卡）：分工、工作流程、**模式庫**（分流／選擇／開關門／清場開門／伏擊／首領戰／引路／演出／陣營／過關）、資料落點、`tools/scripting/` 三支工具（驗證、格子圖、函式庫）、坑清單、跟作者協作 | **開新劇本、改任何劇本的觸發／演出／出生點／傳送門前**；從血狂之爭萃取 |
| [bloodfang/](bloodfang/README.md) | **血狂之爭劇本編排資料夾**（2026-10-15：T0–T6 編排完成、⏳ 未全面實測；T8 兩隻頭目未動工）：給接手 AI 的工作方式（AI 寫 `.dipanmap` JSON 與程式、作者擺位置與實測）、逐房間事件表（兩條主線＋隱藏線、旗標表、對話清單）、缺口分析與三個新功能規格（`timedChoice`／編輯器多段演出／兩隻頭目）、分批任務單 T0～T8 | 做血狂之爭劇本、或要把**任何劇本**拆給 AI 做（這是第一個範本） |
| [HANDOFF_WALL_COLLISION.md](HANDOFF_WALL_COLLISION.md) | **交接單（2026-12-23，第 1 步共用彈道已做、待實機；爪陣收窄與撞牆碎開未做；做完就封存）**：子彈在狹窄空間一碰牆就沒——撞牆改小半徑、斜撞沿牆滑、出生點在牆裡往回退（全遊戲共用彈道），加墜神爪爪陣收窄與撞牆碎開 | 接手子彈撞牆問題、或要動 `BulletInstance` 碰撞時 |
| [HANDOFF_HUNTER_BLOODLINE.md](HANDOFF_HUNTER_BLOODLINE.md) | **交接單（2026-12-03，全部未動工；做完就封存）**：第 15 系列「獵魔人 → 凡赫辛 → 維達」、血狂之爭的獵魔人分流（兩族聯手、直接走隱藏線、給 S 級證明）、邪佛發劇本的確認提示與血統台詞；附 2026-12-03 版血統概述單 | 接手獵魔人血統、或要動血狂之爭分流／選劇本確認流程時 |
| [CORE_LOOP_DESIGN.md](CORE_LOOP_DESIGN.md) | **核心迴圈企劃**（設計意圖，非程式規格；**§8＝功德值與劇本證明：任務＋兌換主幹，2026-11-16 定案**）：輪迴為主軸、access／power 兩軸分離、邪佛「3新+1舊」四選一與業障回響、正常 3 輪／上限 4 輪破邪佛、帶物 min(周目,7)、20 關深/標準分層、關卡內收穫「通關才落袋、死亡歸零」 | 想確認玩法方向與已拍板的規則；做任何影響經濟/關卡選擇/輪迴節奏的功能前 |
| [PERF_QUALITY_AUDIT.md](PERF_QUALITY_AUDIT.md) | 效能與畫質稽核（2026-07-05 四大根因與修正：Rigidbody2D Interpolate、60Hz 物理、地圖貼圖 Bilinear+mipmap、UI maxTextureSize；素材尺寸規範；**§4.1 整張背景圖每格 ≥128px 與各地圖現況實測**；**§4.2 背景解析度↔編輯器格數換算（格數比必須等於圖的長寬比，附快查表與階梯表）**） | 排查卡頓/畫面粗糙、訂素材尺寸前、**產或換背景底圖前**、**開新地圖要決定格數時** |
| [PROPS_IMAGEGEN_LIST.md](PROPS_IMAGEGEN_LIST.md) | 地上物產圖清單（A 家具 12／B 裝飾儀式 12／C 庭院 6／D 廚房 7／E 儲藏 6／F 柴房 4／G 場景大物 2，共 49 件，各附提示詞與 credits 估算） | 要產一批地上物素材時挑清單、估成本 |
| [FALLEN_BUDDHA_LIGHT.md](FALLEN_BUDDHA_LIGHT.md) | **墮落佛光實驗存檔**（2026-08-17 試過紫色佛光／旋轉卍字／拿掉照明，全部退回原狀；素材存 `readme/variants/`、機制留在 CSV 欄位，附「怎麼再開回來」）＋ 三條疊色通則摘要 | 想把佛光改色/加符號、動照明範圍、或**疊任何發光效果**之前 |
| [PROBLEMS.md](PROBLEMS.md) | **踩坑記錄與解法**(症狀→原因→解法) | **第一次看文件時必看**；遇到怪問題、或要把新坑記下來時 |
| [TODO.md](TODO.md) | **待補清單**：目前先做到能動但還缺一塊、或暫時做不到之後再補的項目 | 想知道哪些是半成品/暫缺；做到一半得擱置時把缺口記這裡 |
| [DOCS_GUIDE.md](DOCS_GUIDE.md) | **文件維護規範**：各文件職責分工、新內容該寫哪的決策樹、真相階層、PROGRESS 記錄格式、封存規則 | **要新增/修改任何文件前**；不確定「這內容該寫哪」時 |
| [archive/](archive/README.md) | **封存區**：不再代表現況的文件與搬出來的歷史條目（原文照錄，**不作開發依據**） | 查歷史脈絡、找被封存的舊條目 |

## 給接手 AI 的提示
- **先讀專案根目錄的 [AGENTS.md](../AGENTS.md)**：常駐鐵則與「動工前必讀」路由表都在那裡，本頁只是文件地圖。
- 這些文件是把原本單一大 README 拆開的；**依當前任務挑相關的讀**即可，不必全讀。
- **第一次接觸這專案時，先讀 [PROBLEMS.md](PROBLEMS.md)**：裡面是實際踩過的坑與解法，能省下大量重複除錯。
- **遇到新的坑、或解掉一個非顯而易見的問題後，務必到 [PROBLEMS.md](PROBLEMS.md) 新增一則**（格式：症狀 → 原因 → 解法），讓後面的人/AI 不必重踩。
- 跨模組／邊界相關的改動，先讀 [ARCHITECTURE.md](ARCHITECTURE.md) 的「解耦原則與邊界規範」。
- 大多數玩法擴充是「在 CSV 加一列 ＋ 既有系統參數」就能做到；動程式前先確認不能用資料驅動解決。
- **做到一半得擱置、或某功能暫時缺一塊**時，記到 [TODO.md](TODO.md)（缺口清單），別讓半成品的暫缺資訊散落。
