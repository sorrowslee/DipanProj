using System.Collections.Generic;
using UnityEngine;
using Dipan.Data;

namespace Dipan.Gacha
{
    /// <summary>一種血統的定義（BloodlineTable.csv 的一列）。</summary>
    public class BloodlineDef
    {
        public int Id;
        public string Key;            // 英文代號（除錯訊息用）
        public string DisplayName;
        public string SpriteFolder;   // 外型資料夾名，同時決定序列圖與對話立繪的資料夾

        /// <summary>
        /// 體型倍率（以人類 Base 為 1）。**純視覺**：只改角色圖畫多大，不動碰撞框、不動任何數值。
        /// 引擎本來就會把各血統的 idle 可見高度正規化成同一個世界高度，但正規化只看高度不看體積與姿勢，
        /// 瘦長挺立的圖看起來就是比橫向壯碩的圖小一號——這一欄是拿來用眼睛校正那個落差的。
        /// </summary>
        public float BodyScale = 1f;

        // ── 五個角色屬性 ──
        // ⚠ 目前「只存數值、完全不套用」：遊戲裡還沒有角色屬性系統，沒有任何一處會讀它們。
        //   換血統在體感上只有外型與立繪會變，戰力完全不變，這是預期行為。
        //   等屬性系統做好，再決定每個屬性換算成什麼效果（見 readme/BLOODLINE.md）。
        public float WalkSpeed;       // 行走速度
        public float Strength;        // 力量
        public float Agility;         // 敏捷
        public float Magic;           // 魔力
        public float Vitality;        // 體力

        public int SkillId;           // 預留：技能系統還不存在
        public string Note;

        // ── 第三階「神格特效」三層（各自獨立，留空 = 沒有那一層）──
        // 現有 13 列的 CSV 都只有到 Note 為止，CsvUtil.Field 讀不到就回空字串，
        // 所以「沒填 = 完全沒有特效」是天生成立的，舊列一個字都不用動。

        /// <summary>環繞全身的特效（<see cref="BloodlineAura"/>）。VfxTable 的 id，該列必須 Loop=1 且 Duration=-1。0 = 無。</summary>
        public int AuraVfxId;

        /// <summary>背後圓盤樣式（<see cref="BloodlineHalo"/>）：Disc / Cracked / Crescent / Stone。留空 = 無。</summary>
        public string HaloStyle;

        /// <summary>圓盤顏色。⚠ Linear 色彩空間，亮色疊暗底比直覺重一倍，填「感覺值的一半」（PROBLEMS E11）。</summary>
        public Color HaloColor = Color.white;

        /// <summary>移動殘影樣式（<see cref="BloodlineTrail"/>）：Fade / Dust。留空 = 無。</summary>
        public string TrailStyle;

        /// <summary>殘影染色。留空 = 白＝維持角色原色。</summary>
        public Color TrailColor = Color.white;

        /// <summary>
        /// 殘影／腳印用的 VfxTable id。只有「放特效」的樣式（<c>Fire</c>、<c>Dust</c>）需要；
        /// <c>Fade</c> 是複製角色當下那格 sprite，不吃這一欄。0 = 沒有。
        /// </summary>
        public int TrailVfxId;

        /// <summary>
        /// 身體周圍浮空繞行的物件（<see cref="BloodlineOrbit"/>）用的 VfxTable id。
        /// 那一列必須 <c>Loop=1</c>、<c>Duration=-1</c>（常駐）。0 = 沒有這一層。
        /// </summary>
        public int OrbitVfxId;

        /// <summary>
        /// 繞行物件的顆數（<see cref="BloodlineOrbit.Count"/>）。**留空／0 = 用元件預設（4 顆）**。
        /// 泰坦是一圈碎石、應龍是單獨一顆大水球——同一層要做出這兩種，顆數與大小就不能寫死在元件上。
        /// </summary>
        public int OrbitCount;

        /// <summary>
        /// 單顆的高度倍率（<see cref="BloodlineOrbit.SizeRatio"/>，＝角色高度 × 此值）。
        /// **留空／0 = 用元件預設（0.13）**。顆數少的時候要放大才撐得起畫面。
        /// </summary>
        public float OrbitSize;

        /// <summary>
        /// **攻擊時才播一次**的罩身特效（<see cref="BloodlineAttackFx"/>）用的 VfxTable id。
        /// 那一列是**一次性**的（<c>Loop=0</c>、<c>Duration</c> 留空），播放速度用該列的 <c>AnimFPS</c> 調。
        /// 0 = 沒有這一層。
        ///
        /// <para>⚠ 這一層與另外四層的差別是**時機不是輪廓**——它平常看不到，
        /// 所以不佔用「一個血統只掛一層」那條原則的額度。</para>
        /// </summary>
        public int AttackVfxId;

        /// <summary>
        /// 攻擊特效兩次播放之間的最短間隔（秒）。**壓住連射時就是每隔這麼久播一次**；
        /// 單擊之所以每次都播得到，是因為兩次點擊本來就隔得比它久。留空／0 = 用元件預設（3 秒）。
        /// </summary>
        public float AttackFxGap;

        /// <summary>
        /// **擊中怪物時**在那隻怪身上播一次的特效（<see cref="BloodlineHitFx"/>）用的 VfxTable id。
        /// 那一列是**一次性**的（<c>Loop=0</c>、<c>Duration</c> 留空）。0 = 沒有這一層。
        ///
        /// <para>⚠ 這一層**凌駕武器自己的 <c>HitEffectID</c>**（2026-09-14 作者拍板，所有三階血統通用）：
        /// 打到怪物時武器的擊中特效讓位、只播這一個；**打到牆／地上物仍照播武器自己的**
        /// （那不是「攻擊到怪物」，見 readme/BLOODLINE.md §5c）。</para>
        ///
        /// <para>大小跟著**那隻怪**走（<c>SpawnSizedToHeight</c>），所以大怪大特效、小怪小特效；
        /// 與另外五層「跟著玩家身體幾何」不同——這一層的定位基準在目標身上。</para>
        /// </summary>
        public int HitVfxId;

        /// <summary>
        /// 擊中特效的最短間隔（秒），**每隻怪各自計時**。雷射／火焰噴射器每個 DOT tick 都會命中，
        /// 不節流會在同一隻怪身上狂閃；分怪計時則保證「AOE 打中五隻＝五隻身上都有」。
        /// 留空／0 = 用元件預設（0.35 秒）。
        /// </summary>
        public float HitFxGap;

        /// <summary>
        /// 新手夢境教學裡配給這個血統的武器（WeaponTable 的 ID，CSV 第 26 欄 <c>DreamWeaponId</c>，2026-09-23 加）。
        /// 進夢由 <see cref="Dipan.Flow.DreamTutorialFlow"/> 透過 <c>PlayerController.SetScriptedWeapon</c> 直接裝上，
        /// 離開夢境收回——**不進背包、不進存檔**。留空／0 ＝ 夢裡不覆寫（沿用玩家自己裝的）。
        /// </summary>
        public int DreamWeaponId;

        /// <summary>
        /// **被動武器掛載**（第 27 欄，2026-10-01）：升到這個血統就自動帶著的被動武器（WeaponTable ID，被動型模式如 Familiar），
        /// 分號分隔可填多把。與 ItemTable 的同名欄是同一套掛載機制，收集在 <c>PassiveWeaponSet</c>。
        /// 留空 = 沒有。見 readme/PASSIVE_WEAPON.md。
        /// </summary>
        public int[] PassiveWeaponIds = System.Array.Empty<int>();

        /// <summary>
        /// **身後霧**（第 28 欄，2026-11-09，<see cref="BloodlineMist"/>）：<c>SoulSkull</c> = 黑霧＋霧中週期凝結骷髏頭（酆都大帝 92）；
        /// <c>LustHeart</c> = 半透明粉霧＋凝結大愛心＋常態上飄的小愛心（七宗罪－色慾 172，2026-12-10）；
        /// 其他非空值 = 只有黑霧。留空 = 無。見 readme/BLOODLINE.md §5b。
        /// </summary>
        public string MistStyle;

        /// <summary>
        /// **攻擊動畫播放倍率**（第 29 欄，2026-11-09）：&lt;1 = 慢（0.6 ＝ 6 成速）。留空／≤0 = 1。
        /// 只改動畫節奏，不改武器攻速。目前只有鍾馗（91）填。
        /// </summary>
        public float AttackAnimSpeed = 1f;

        /// <summary>
        /// **出手幀**（第 30 欄 <c>AttackReleaseFrame</c>，2026-12-07；這一欄原本是 <c>AttackFrameRange</c>「起-迄」，整欄作廢、改成這個）：
        /// 攻擊序列圖的第幾張是「武器飛出去」的那一刻，**1 起算**（第幾張，不是檔名編號——砍過圖後兩者會不同）。
        /// 按下開火 → 第 1 張到這張壓縮在 <c>PlayerController.AttackWindupSeconds</c> 內播完 → 這張的那一刻才發射 →
        /// 按住定格在這張、放開播到最後一張。**留空＝1**（按下立刻發射，然後整段播完）。
        /// ⭐ 作者 2026-12-07 定：**每個血統都要填**（做血統時由 AI 填）；多餘的幀（第二拳等）直接砍圖，不設「播到第幾張」。
        /// 解析後存 0 起算；超過總張數由 <see cref="PlayerAnimator"/> 夾到最後一張。
        /// </summary>
        public int AttackReleaseFrame;

        /// <summary>
        /// **攻擊動作的大小補正**（第 36 欄 <c>AttackScale</c>，2026-12-07）：自動正規化（attack 的體積尺度對齊 idle，
        /// <see cref="PlayerAnimator.ResolveTiles"/>）**之後**再乘的倍率。留空／0 ＝ 1（不補正）。
        /// ⚠ 為什麼要手填（PROBLEMS G7 原本刻意不加這種欄）：體積尺度把「人身上的大武器」也算進去。維達爾的 idle 把巨劍扛在肩上、
        /// 體積被劍撐大，attack 揮完劍尖落低、體積變小 ⇒ 程式把攻擊放大 1.155 倍，人明顯變大（作者 2026-12-07 回報）。
        /// **縮圖檔沒用**——正規化是比例，圖縮多少程式就放大多少回來，只能在這裡乘。見 PROBLEMS G29。
        /// </summary>
        public float AttackScale = 1f;

        /// <summary>
        /// **走路動作的大小補正**（第 44 欄 <c>WalkScale</c>，2026-12-16，太歲）：跟 <see cref="AttackScale"/> 同一回事、換成 walk——
        /// 自動正規化（walk 的體積尺度對齊 idle）**之後**再乘的倍率。留空／0 ＝ 1（不補正）。
        /// 太歲 idle 正面、背後六條肉鞭張開；walk 側身、肉鞭收在背後 ⇒ 剪影窄、面積少約 15%，程式以為 walk 比較小而放大 1.075 倍，
        /// 走路時比站著高 9%（作者 2026-12-16 回報）。原圖身高其實一樣，**縮圖檔沒用**（正規化是比例），只能在這裡乘。見 PROBLEMS G29。
        /// </summary>
        public float WalkScale = 1f;

        /// <summary>
        /// **腳步特效的踏地幀**（第 31 欄 `StepFrames`，2026-11-10）：走路序列圖裡「腳著地」的那幾幀，**1 起算**、以 <c>;</c> 分隔
        /// （數字＝檔名編號，例 <c>4;8;12;16;20;24</c>）。動畫走到這幾幀時 <see cref="BloodlineTrail"/> 各放一個腳印、左右交替。
        /// 留空 ＝ 舊行為（一個走路循環固定在 25%／75% 放兩個）。
        /// ⚠ 為什麼要手填：舊做法假設「一個循環＝左右各一步」，但芬里爾 25 幀的跑步裡其實跑了 **6 步**（每 4 幀一步），
        /// 每圈只放 2 團火 ⇒ 跟腳步對不上、火又只燒 0.67 秒，畫面上常常只剩一團（作者 2026-11-10 回報「只剩一道」）。
        /// 「腳何時著地」不靠程式猜（PROBLEMS E28 的教訓），由作者／AI 看圖填。解析後存 0 起算；null＝沒填。
        /// </summary>
        public int[] StepFrames;

        /// <summary>
        /// **身邊幽靈**（第 32 欄 `GhostStyle`，2026-11-12，<see cref="BloodlineGhost"/>）：一左一右兩隻若隱若現的幽靈，
        /// 隨機只出左邊／只出右邊／兩隻一起。目前只有一個樣式 <c>TaotieInk</c>（水墨饕餮，饕餮 122）；任何非空值都用同一張貼圖。
        /// 留空 = 無。見 readme/BLOODLINE.md §5b-2。
        /// </summary>
        public string GhostStyle;

        /// <summary>
        /// **血統內建效果**（第 33 欄 `Effects`，2026-11-18，readme/STATUS_EFFECT.md §4）：效果清單「名稱:等級;…」，
        /// 查 GemTable 的效果（目前只用在狀態效果列，例 Nidhogg＝<c>發射增傷:1</c>）。跟裝備、珠子全身等級相加。留空 = 無。
        /// </summary>
        public string Effects = "";

        /// <summary>
        /// **隨從**（第 34 欄 `FamiliarStyle`，2026-11-24，<see cref="BloodlineFamiliar"/>）：停在宿主肩上的小動物，
        /// 不定時起飛繞一圈再飛回來，宿主倒下時飛走。填 FamiliarTable.csv 的 Key（目前只有墨子的 <c>MoziEagle</c>）。
        /// 留空 = 無。見 readme/BLOODLINE.md §5b〈`FamiliarStyle`：隨從〉。
        /// </summary>
        public string FamiliarStyle;

        /// <summary>
        /// **虛空觸手**（第 35 欄 `TentacleStyle`，2026-11-25，<see cref="BloodlineTentacle"/>）：每 20～30 秒背後浮現六條半透明章魚觸手大力亂甩 3 秒。
        /// 目前只有 <c>EldritchVoid</c>（克蘇魯），任何非空值都用同一張皮。留空 = 無。見 readme/BLOODLINE.md §5b〈`TentacleStyle`：虛空觸手〉。
        /// </summary>
        public string TentacleStyle;

        /// <summary>
        /// **身邊電弧**（第 37 欄 `ArcStyle`，2026-12-07，<see cref="BloodlineArc"/>）：角色身邊不斷閃現鋸齒電弧（貼身繞的弧、往外竄的火花、一陣一陣爆一叢）。
        /// <c>BlueArc</c>＝藍色電光（化神期，取代原本的 AuraVfxId 37 青雷序列圖）；<c>BlackArc</c>＝黑芯暗紅（保留給維達爾）。留空 = 無。
        /// 見 readme/BLOODLINE.md §5b〈`ArcStyle`：身邊電弧〉。
        /// </summary>
        public string ArcStyle;

        /// <summary>
        /// **夾縫閃爍**（第 38 欄 `RiftStyle`，2026-12-07，<see cref="BloodlineRift"/>）：每 20～30 秒身體切成水平帶，隨機一條條消失、快全沒時再一條條恢復（電視雜訊感）。
        /// 目前只有維達爾 152（填 <c>Rift</c>），任何非空值都一樣。留空 = 無。見 readme/BLOODLINE.md §5b〈`RiftStyle`：夾縫閃爍〉。
        /// </summary>
        public string RiftStyle;

        /// <summary>
        /// **九尾開屏**（第 39 欄 `TailStyle`，2026-12-08，<see cref="BloodlineFoxTail"/>）：每 20～30 秒九條實體狐尾從背後開屏成大半圓，
        /// 再從尾尖往根崩解成櫻花瓣飄落到腳邊。目前只有九尾天狐 102（填 <c>NineTail</c>），任何非空值都一樣。留空 = 無。
        /// 見 readme/BLOODLINE.md §5b〈`TailStyle`：九尾開屏〉。
        /// </summary>
        public string TailStyle;

        /// <summary>
        /// **六翼虛影**（第 40 欄 `WingStyle`，2026-12-08，<see cref="BloodlineWingGhost"/>）：每 20～30 秒背後六片翅膀各浮現一片半透明虛影，
        /// 沿原方向刺出放大，再崩解成黑白羽毛飄落到腳邊。目前只有路西法 112（填 <c>LuciferWings</c>），任何非空值都一樣。留空 = 無。
        /// 見 readme/BLOODLINE.md §5b〈`WingStyle`：六翼虛影〉。
        /// </summary>
        public string WingStyle;

        /// <summary>
        /// **寵物**（第 41 欄 `PetStyle`，2026-12-08，<see cref="BloodlinePet"/>）：在地上跟著宿主走、停下來會坐下睡覺的小動物，
        /// 只要血統是這一個就一直在（死亡、換地圖都不消失）。填 PetTable.csv 的 Key（目前只有伊邪那美的 <c>IzanamiCat</c>）。留空 = 無。
        /// 見 readme/BLOODLINE.md §5b〈`PetStyle`：寵物〉。
        /// </summary>
        public string PetStyle;

        /// <summary>
        /// **替身**（第 42 欄 `StandStyle`，2026-12-11，<see cref="BloodlineStand"/>）：浮在宿主身後、代替宿主出手的半透明第二主體
        /// （JoJo 式替身；子彈仍從宿主出去，替身純演出、不碰撞、沒有影子）。填 StandTable.csv 的 Key（目前只有莫莉卡 182 的 <c>Banshee</c>）。
        /// 有替身的血統，替身本身就是它的神格特效，表B 其他神格欄留空。留空 = 無。見 readme/BLOODLINE.md §5b〈`StandStyle`：替身〉。
        /// </summary>
        public string StandStyle;

        /// <summary>
        /// **黑日**（第 43 欄 `SunStyle`，2026-12-14，<see cref="BloodlineBlackSun"/>）：每 20～30 秒背後升起一顆黑色太陽（金色日冕）到頭頂上方，
        /// 金線逐筆描出漢代拓片式的三足金烏，停一秒後淡出。目前只有夜鴉三階三足金烏 192 填 <c>BlackSun</c>。留空 = 無。
        /// 見 readme/BLOODLINE.md §5b〈`SunStyle`：黑日〉。
        /// </summary>
        public string SunStyle;

        /// <summary>
        /// **旱災**（第 45 欄 `DroughtStyle`，2026-12-18，<see cref="BloodlineDrought"/>）：一直都在的腳下龜裂焦土（站定才熱出岩漿光、心跳明暗；走路只有裂痕、走過留下會冷卻的焦土）
        /// ＋身上裂縫跟著心跳發光＋火星。目前只有殭屍三階旱魃 12 填 <c>Drought</c>（取代原本的 Disk 金色頭光）。留空 = 無。
        /// 見 readme/BLOODLINE.md §5b〈`DroughtStyle`：旱災〉。
        /// </summary>
        public string DroughtStyle;

        /// <summary>
        /// **血泊**（第 46 欄 `BloodPoolStyle`，2026-12-20，<see cref="BloodlineBloodPool"/>）：一直都在的腳下鮮血（跟著走、走過留下淡淡會褪的血痕；
        /// 化血〔蟄伏〕時血泊擴大、冒泡）。目前只有血族三階該隱 22 填 <c>BloodPool</c>（取代原本的 Disc 血色頭光）。留空 = 無。
        /// 見 readme/BLOODLINE.md §5b〈`BloodPoolStyle`：血泊〉。
        /// </summary>
        public string BloodPoolStyle;

        /// <summary>
        /// **化血停留秒數**（第 47 欄 `DormantHoldSeconds`，2026-12-20）：蟄伏的 dormant_loop 播滿這麼多秒就自動醒來
        /// （有 dormant_out 圖＝倒播湧出，沒有＝直接回 idle），之後照常再站滿 <see cref="PlayerController.DormantIdleSeconds"/> 秒又會蟄伏。
        /// 留空／0 ＝一直蟄伏到玩家動或被打（太歲）。目前該隱 22 填 1。
        /// </summary>
        public float DormantHoldSeconds;

        /// <summary>
        /// **大氅化狼**（第 48 欄 `WolfStyle`，2026-12-22，<see cref="BloodlineWolf"/>）：每 20～30 秒大氅尾端湧起一頭半透明黑狼的上半身，
        /// 金眼點燃、仰天大吼（熱浪擾動＋吼聲波紋），再散回大氅。目前只有狂族第三階 芬里爾（`CloakWolf`）。留空 = 無。
        /// 見 readme/BLOODLINE.md §5b〈`WolfStyle`：大氅化狼〉。
        /// </summary>
        public string WolfStyle;

        /// <summary>
        /// **潭底龍影**（第 49 欄 `DragonPoolStyle`，2026-12-28，<see cref="BloodlineDragonPool"/>）：站定幾秒後腳下擴開一汪深潭，龍在水底繞圈游；
        /// 每隔一陣子巨大的龍頭正面浮上來睜開金眼、水面盪開大波，再沉回去。一走路／攻擊就收掉。目前只有雲龍第三階 應龍 62 填 <c>DragonPool</c>。留空 = 無。
        /// 見 readme/BLOODLINE.md §5b〈`DragonPoolStyle`：潭底龍影〉。
        /// </summary>
        public string DragonPoolStyle;

        /// <summary>
        /// **焚天龍影**（第 50 欄 `FireDragonStyle`，2026-12-28，<see cref="BloodlineFireDragon"/>）：站定幾秒後一道火從腳底螺旋捲上身，
        /// 在頭頂聚成火球、爆開成一顆火焰構成的龍首，朝面向噴火後燒散；之後每隔幾秒再來一次。一走路／攻擊就燒散。目前只有熾龍第三階 尼德霍格 72 填 <c>FireDragon</c>。留空 = 無。
        /// 見 readme/BLOODLINE.md §5b〈`FireDragonStyle`：焚天龍影〉。
        /// </summary>
        public string FireDragonStyle;

        /// <summary>
        /// **蟲龍捲**（第 51 欄 `SwarmStyle`，2026-12-30，<see cref="BloodlineSwarm"/>）：站定幾秒後四種異形蟲從土裡鑽出、四面八方爬過來，
        /// 起飛盤旋成龍捲風把人整個包住，再同種一股一股飛走；之後每隔幾秒再來一次。一走路／攻擊就立刻四散。目前只有蟲族第三階 蟲皇 82 填 <c>SwarmTornado</c>。留空 = 無。
        /// 見 readme/BLOODLINE.md §5b〈`SwarmStyle`：蟲龍捲〉。
        /// </summary>
        public string SwarmStyle;
    }

    /// <summary>
    /// 血統表（表B，Assets/Data/BloodlineTable.csv，由場景上的 <see cref="GachaTableProvider"/> 提供）。
    ///
    /// 血統藥劑是 ItemTable 的一列（Category=Bloodline），用 <c>BloodlineID</c> 欄指到這裡的 Id——
    /// 與「武器道具 ItemTable.WeaponID → WeaponTable」完全同一個模式。
    ///
    /// 「這個血統屬於哪個系列、在第幾階」不在這裡，查 <see cref="BloodlineSeriesTable"/>（表A）。
    /// 兩張表都寫就會對不上，所以隸屬關係只有表A 一個真相。
    /// </summary>
    public static class BloodlineTable
    {
        /// <summary>解析 AttackReleaseFrame（1 起算的第幾張）→ 0 起算。空白 → 0（＝第 1 張）；格式錯印警告並當 0。</summary>
        static int ParseReleaseFrame(string raw, int id)
        {
            if (string.IsNullOrWhiteSpace(raw)) return 0;
            if (int.TryParse(raw.Trim(), out int f) && f >= 1) return f - 1;
            Debug.LogWarning($"[BloodlineTable] 血統 {id} 的 AttackReleaseFrame「{raw}」格式不對（要寫一個 ≥1 的整數＝攻擊序列圖的第幾張），當成 1。" +
                             "（這一欄 2026-12-07 前是 AttackFrameRange「起-迄」，舊格式已作廢。）");
            return 0;
        }

        /// <summary>解析 StepFrames「4;8;12」（1 起算，; 或 , 或空白分隔）→ 0 起算陣列。空白 → null；有壞的數字就整欄不用（印警告）。</summary>
        static int[] ParseStepFrames(string raw, int id)
        {
            if (string.IsNullOrWhiteSpace(raw)) return null;
            var parts = raw.Split(new[] { ';', ',', ' ', '|' }, System.StringSplitOptions.RemoveEmptyEntries);
            var list = new List<int>();
            foreach (var p in parts)
            {
                if (!int.TryParse(p.Trim(), out int f) || f < 1)
                {
                    Debug.LogWarning($"[BloodlineTable] 血統 {id} 的 StepFrames「{raw}」格式不對（要寫 4;8;12 這種 1 起算的幀號），改用舊的相位做法。");
                    return null;
                }
                if (!list.Contains(f - 1)) list.Add(f - 1);
            }
            return list.Count > 0 ? list.ToArray() : null;
        }

        /// <summary>初始外型（人類）的血統 Id。輪迴後回到這個狀態。</summary>
        public const int HumanId = 1;

        static Dictionary<int, BloodlineDef> _byId;

        static bool _warned;

        /// <summary>進 Play 時清快取。由 PlayModeStaticReset 呼叫。</summary>
        public static void ResetForPlayMode() { _byId = null; _warned = false; }

        /// <summary>依 Id 取血統定義；找不到回 null。</summary>
        public static BloodlineDef Get(int id)
        {
            EnsureLoaded();
            if (_byId == null) return null;
            return _byId.TryGetValue(id, out var d) ? d : null;
        }

        /// <summary>
        /// 依「外型資料夾」（<see cref="BloodlineDef.SpriteFolder"/>，＝PlayerController.Bloodline）取攻擊大小補正；
        /// 找不到（人類 Base、表還沒載）回 1。給 <see cref="PlayerAnimator.ResolveTiles"/> 用——它只拿得到資料夾名。
        /// </summary>
        public static float AttackScaleOf(string spriteFolder)
        {
            if (string.IsNullOrWhiteSpace(spriteFolder)) return 1f;
            EnsureLoaded();
            if (_byId == null) return 1f;
            string key = spriteFolder.Trim();
            foreach (var d in _byId.Values)
                if (!string.IsNullOrEmpty(d.SpriteFolder) && string.Equals(d.SpriteFolder.Trim(), key, System.StringComparison.OrdinalIgnoreCase))
                    return d.AttackScale;
            return 1f;
        }

        /// <summary>依「外型資料夾」取走路大小補正（同 <see cref="AttackScaleOf"/>）；找不到回 1。</summary>
        public static float WalkScaleOf(string spriteFolder)
        {
            if (string.IsNullOrWhiteSpace(spriteFolder)) return 1f;
            EnsureLoaded();
            if (_byId == null) return 1f;
            string key = spriteFolder.Trim();
            foreach (var d in _byId.Values)
                if (!string.IsNullOrEmpty(d.SpriteFolder) && string.Equals(d.SpriteFolder.Trim(), key, System.StringComparison.OrdinalIgnoreCase))
                    return d.WalkScale;
            return 1f;
        }

        /// <summary>
        /// 依「外型資料夾」取出手幀（0 起算）；找不到（表還沒載、沒有這個資料夾）回 0＝第 1 張。
        /// 給 <see cref="PlayerAnimator.Setup"/> 用——它只拿得到資料夾名，而且人類 Base 不經過 BloodlineSystem.ApplyTo。
        /// </summary>
        public static int AttackReleaseFrameOf(string spriteFolder)
        {
            if (string.IsNullOrWhiteSpace(spriteFolder)) return 0;
            EnsureLoaded();
            if (_byId == null) return 0;
            string key = spriteFolder.Trim();
            foreach (var d in _byId.Values)
                if (!string.IsNullOrEmpty(d.SpriteFolder) && string.Equals(d.SpriteFolder.Trim(), key, System.StringComparison.OrdinalIgnoreCase))
                    return d.AttackReleaseFrame;
            return 0;
        }

        /// <summary>
        /// 依「外型資料夾」取化血停留秒數（第 47 欄）；找不到／留空回 0＝一直蟄伏。給 <see cref="PlayerAnimator.Setup"/> 用（同 <see cref="AttackReleaseFrameOf"/>）。
        /// </summary>
        public static float DormantHoldSecondsOf(string spriteFolder)
        {
            if (string.IsNullOrWhiteSpace(spriteFolder)) return 0f;
            EnsureLoaded();
            if (_byId == null) return 0f;
            string key = spriteFolder.Trim();
            foreach (var d in _byId.Values)
                if (!string.IsNullOrEmpty(d.SpriteFolder) && string.Equals(d.SpriteFolder.Trim(), key, System.StringComparison.OrdinalIgnoreCase))
                    return d.DormantHoldSeconds;
            return 0f;
        }

        /// <summary>依 Id 取顯示名；找不到回退字串。</summary>
        public static string NameOf(int id, string fallback = "人類")
        {
            var d = Get(id);
            return d != null ? d.DisplayName : fallback;
        }

        /// <summary>
        /// 六位 hex 顏色（<c>A01018</c> 或 <c>#A01018</c> 都收）→ Color；留空或格式不對就回 <paramref name="fallback"/>。
        /// CSV 欄位刻意允許省略 <c>#</c>——整行以 # 開頭會被當註解跳過，省略比較不容易寫錯。
        /// </summary>
        public static Color ParseColor(string s, Color fallback)
        {
            if (string.IsNullOrWhiteSpace(s)) return fallback;
            s = s.Trim();
            if (!s.StartsWith("#")) s = "#" + s;
            return ColorUtility.TryParseHtmlString(s, out var c) ? c : fallback;
        }

        static void EnsureLoaded()
        {
            if (_byId != null) return;

            var ta = GachaTableProvider.BloodlineTableCsv;
            if (ta == null || string.IsNullOrWhiteSpace(ta.text))
            {
                // 不建快取就 return（理由同 GachaPoolTable）：provider 還沒就緒時建了空表會永久黏住。
                if (!_warned)
                {
                    _warned = true;
                    Debug.LogWarning("[BloodlineTable] 找不到 BloodlineTable.csv。" +
                                     "請把 Assets/Data/BloodlineTable.csv 拖進場景上 GachaTableProvider 的「血統表」欄。");
                }
                return;
            }

            _byId = new Dictionary<int, BloodlineDef>();

            var lines = ta.text.Split('\n');
            for (int i = 1; i < lines.Length; i++)
            {
                string line = lines[i].TrimEnd('\r').Trim();
                if (line.Length == 0 || line.StartsWith("#")) continue;

                var v = CsvUtil.SplitLine(line);
                int id = CsvUtil.FieldInt(v, 0, 0);
                if (id <= 0) continue;

                var d = new BloodlineDef
                {
                    Id = id,
                    Key = CsvUtil.Field(v, 1),
                    DisplayName = CsvUtil.Field(v, 2),
                    SpriteFolder = CsvUtil.Field(v, 3),
                    BodyScale = CsvUtil.FieldFloat(v, 4, 1f),
                    WalkSpeed = CsvUtil.FieldFloat(v, 5, 0f),
                    Strength = CsvUtil.FieldFloat(v, 6, 0f),
                    Agility = CsvUtil.FieldFloat(v, 7, 0f),
                    Magic = CsvUtil.FieldFloat(v, 8, 0f),
                    Vitality = CsvUtil.FieldFloat(v, 9, 0f),
                    SkillId = CsvUtil.FieldInt(v, 10, 0),
                    Note = CsvUtil.Field(v, 11),

                    // 第三階神格特效（12~24 欄）。舊列沒有這些欄位 → Field 回空字串 → 那幾層全關／用預設。
                    AuraVfxId = CsvUtil.FieldInt(v, 12, 0),
                    HaloStyle = CsvUtil.Field(v, 13),
                    HaloColor = ParseColor(CsvUtil.Field(v, 14), Color.white),
                    TrailStyle = CsvUtil.Field(v, 15),
                    TrailColor = ParseColor(CsvUtil.Field(v, 16), Color.white),
                    TrailVfxId = CsvUtil.FieldInt(v, 17, 0),
                    OrbitVfxId = CsvUtil.FieldInt(v, 18, 0),

                    // 繞行層的「顆數／單顆大小」（19~20 欄，2026-09-13 加）。留空 = 0 = 用元件預設。
                    OrbitCount = CsvUtil.FieldInt(v, 19, 0),
                    OrbitSize = CsvUtil.FieldFloat(v, 20, 0f),

                    // 攻擊時一次性罩身特效（21~22 欄，2026-09-13 加）。留空 = 沒有這一層。
                    AttackVfxId = CsvUtil.FieldInt(v, 21, 0),
                    AttackFxGap = CsvUtil.FieldFloat(v, 22, 0f),

                    // 擊中怪物時在怪身上播的特效（23~24 欄，2026-09-14 加）。留空 = 沒有這一層。
                    HitVfxId = CsvUtil.FieldInt(v, 23, 0),
                    HitFxGap = CsvUtil.FieldFloat(v, 24, 0f),

                    // 新手夢境教學的配給武器（25 欄，2026-09-23 加）。留空 = 夢裡不覆寫武器。
                    DreamWeaponId = CsvUtil.FieldInt(v, 25, 0),

                    // 被動武器掛載（26 欄，2026-10-01）。分號分隔；留空 = 沒有。ID 的有效性由 PassiveWeaponSet 解析時檢查。
                    PassiveWeaponIds = Dipan.Inventory.ItemDatabase.ParseIdList(CsvUtil.Field(v, 26), $"血統 {id} 的 PassiveWeaponIds"),

                    // 身後黑霧（27 欄，2026-11-09）。留空 = 無。
                    MistStyle = CsvUtil.Field(v, 27),

                    // 攻擊動畫播放倍率（28 欄，2026-11-09）。留空 = 1。
                    AttackAnimSpeed = CsvUtil.FieldFloat(v, 28, 1f),
                };
                if (d.DisplayName.Length == 0) d.DisplayName = d.Key.Length > 0 ? d.Key : $"#{id}";
                // 留空/0/負數一律當 1；上限擋在 5 倍，填錯一個 0 不會讓角色大到蓋滿整個畫面。
                d.BodyScale = d.BodyScale <= 0.01f ? 1f : Mathf.Clamp(d.BodyScale, 0.2f, 5f);
                d.AttackAnimSpeed = d.AttackAnimSpeed <= 0.01f ? 1f : Mathf.Clamp(d.AttackAnimSpeed, 0.1f, 3f);
                d.AttackReleaseFrame = ParseReleaseFrame(CsvUtil.Field(v, 29), id);   // 出手幀（29 欄，2026-12-07；原 AttackFrameRange 作廢）
                d.StepFrames = ParseStepFrames(CsvUtil.Field(v, 30), id);   // 腳步特效踏地幀（30 欄，2026-11-10）
                d.GhostStyle = CsvUtil.Field(v, 31);   // 身邊幽靈（31 欄，2026-11-12）。留空 = 無。
                d.Effects = CsvUtil.Field(v, 32) ?? "";  // 血統內建效果（32 欄，2026-11-18）。留空 = 無。
                d.FamiliarStyle = CsvUtil.Field(v, 33);   // 隨從（33 欄，2026-11-24）。留空 = 無。
                d.TentacleStyle = CsvUtil.Field(v, 34);   // 虛空觸手（34 欄，2026-11-25）。留空 = 無。
                // 攻擊動作大小補正（35 欄，2026-12-07）。留空／0 = 1；夾在 0.3～3，填錯不會讓角色一出手就消失或蓋滿畫面。
                float atkScale = CsvUtil.FieldFloat(v, 35, 1f);
                d.AttackScale = atkScale <= 0.01f ? 1f : Mathf.Clamp(atkScale, 0.3f, 3f);
                d.ArcStyle = CsvUtil.Field(v, 36);   // 身邊電弧（36 欄，2026-12-07）。留空 = 無。
                d.RiftStyle = CsvUtil.Field(v, 37);  // 夾縫閃爍（37 欄，2026-12-07）。留空 = 無。
                d.TailStyle = CsvUtil.Field(v, 38);  // 九尾開屏（38 欄，2026-12-08）。留空 = 無。
                d.WingStyle = CsvUtil.Field(v, 39);  // 六翼虛影（39 欄，2026-12-08）。留空 = 無。
                d.PetStyle = CsvUtil.Field(v, 40);   // 寵物（40 欄，2026-12-08）。留空 = 無。
                d.StandStyle = CsvUtil.Field(v, 41); // 替身（41 欄，2026-12-11，女妖三階莫莉卡）。留空 = 無。
                d.SunStyle = CsvUtil.Field(v, 42);   // 黑日（42 欄，2026-12-14，夜鴉三階三足金烏）。留空 = 無。
                // 走路動作大小補正（43 欄，2026-12-16，太歲）。留空／0 = 1；夾在 0.3～3（同 AttackScale）。
                float walkScale = CsvUtil.FieldFloat(v, 43, 1f);
                d.WalkScale = walkScale <= 0.01f ? 1f : Mathf.Clamp(walkScale, 0.3f, 3f);
                d.DroughtStyle = CsvUtil.Field(v, 44);   // 旱災（44 欄，2026-12-18，殭屍三階旱魃）。留空 = 無。
                d.BloodPoolStyle = CsvUtil.Field(v, 45);   // 血泊（45 欄，2026-12-20，血族三階該隱）。留空 = 無。
                // 化血停留秒數（46 欄，2026-12-20，該隱）。留空／負 = 0＝一直蟄伏到玩家動。
                d.DormantHoldSeconds = Mathf.Max(0f, CsvUtil.FieldFloat(v, 46, 0f));
                d.WolfStyle = CsvUtil.Field(v, 47);        // 大氅化狼（47 欄，2026-12-22，狂族三階芬里爾）。留空 = 無。
                d.DragonPoolStyle = CsvUtil.Field(v, 48);  // 潭底龍影（48 欄，2026-12-28，雲龍三階應龍）。留空 = 無。
                d.FireDragonStyle = CsvUtil.Field(v, 49);  // 焚天龍影（49 欄，2026-12-28，熾龍三階尼德霍格）。留空 = 無。
                d.SwarmStyle = CsvUtil.Field(v, 50);       // 蟲龍捲（50 欄，2026-12-30，蟲族三階蟲皇）。留空 = 無。

                _byId[id] = d;
            }

            Debug.Log($"[BloodlineTable] 載入 {_byId.Count} 種血統。");
        }
    }
}
