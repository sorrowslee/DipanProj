using System.Collections.Generic;
using UnityEngine;
using Dipan.Inventory;
using Dipan.Localization;
using Dipan.MapRuntime;
using Dipan.Save;
using Dipan.UI;

/// <summary>
/// 觸發鏈（trigger 接 trigger）的大腦：靜態管理器，每次換圖由 MapManager.Setup 重建。
/// 見 readme/TRIGGER_CHAIN.md。
///
/// 核心概念：任何 trigger 都可以填通用欄位 <c>next</c>（同地圖另一個 trigger 的「名稱或 id」）。
/// 一個 trigger 的動作「完成」後（對話關閉、物品入包…），自動啟動 next 指向的 trigger，
/// next 又可以有自己的 next → 無限接下去。啟動語意依目標類型分兩種：
///   - **動作型**（giveItem / teleportTo / drama 類）：被啟動就立即執行（給物品、傳送、播對話）。
///   - **位置型**（teleport / pickup / cutscene）：被啟動 = 「解鎖」（配合 startDisabled 初始停用），
///     之後玩家踩到/按 F 才生效。teleport 解鎖時會連動顯示 linkedFx 綁定的場景特效（綠幕）。
///
/// 通用欄位（全部選填，存在 region.params）：
///   next          完成後啟動的 trigger（名稱優先，找不到再比對 id）
///   startDisabled 初始停用（等鏈解鎖）；重進地圖時若 enableFlag 旗標成立則自動啟用
///   enableFlag    「已解鎖」狀態的存檔旗標名：解鎖時自動寫 1（跨存讀檔記住門開了）
///   requireFlag   旗標成立才可觸發/執行；前綴 "!" 表否定（例 "!killedFamily" = 沒殺過家人）
///   setFlag       動作完成後寫 1 的旗標名
///   linkedFx      （teleport 專用）場景特效 id：trigger 停用時特效隱藏、解鎖時顯示
///
/// 旗標存進角色存檔 progress.flags（跨存讀檔）；無 SaveManager 時（單場景測試）退回 session 記憶體。
/// </summary>
public static class TriggerChain
{
    public const string TypeGiveItem = "giveItem";
    public const string TypeTeleportTo = "teleportTo";
    public const string TypeCameraFocus = "cameraFocus";   // 鏡頭聚焦（鏈動作）：飄鏡頭到錨點（沒設＝自己那格中心）＋黑幕，停留後拉回，再接 next
    public const string TypePlayerHint = "playerHint";     // 玩家提示（鏈動作）：玩家頭上左右各擺一張提示圖，到收起時機（移動/攻擊/任意鍵）自動收，再接 next
    public const string TypePlayCutscene = "playCutscene"; // 播放劇情演出（鏈動作）：播本圖的一段 cutscene（cutsceneId 留空＝第一段），演完才接 next。搭配該段 autoStart=off，就能用觸發鏈的條件旗標/重複規則管「這段劇情能不能播、播幾次」
    public const string TypePlayScreenFx = "playScreenFx"; // 播放螢幕特效（鏈動作）：就地播一次性全螢幕過場特效（依 effectId，如 1=破幻術）、暫停擋操作，播完再接 next（通常＝teleportTo）
    public const string TypeTogglePortal = "togglePortal"; // 開關傳送點（鏈動作）：把 target 指定的傳送點隱藏封鎖(show=false)或顯示解鎖(show=true)，含外型/綠幕，再接 next。Boss 房封門用
    public const string TypeOnEnter = "onEnter";           // 進場觸發（自動）：進圖載入結束後自動觸發，純鏈起點（0 格、不塗格子），見 MapManager.FireEnterTriggersRoutine
    public const string TypeBossIntro = "bossIntro";       // Boss開戰資訊（鏈動作）：暫停＋電視雜訊斷訊＋左滑入頭像＋右滑入姓名牌匾，表演完再接 next（見 BossIntroPanel）
    public const string TypeClearLevel = "clearLevel";     // 過關（鏈動作）：被 next 呼叫到就啟動「延時倒數（玩家可動）→ 卍字離場 → 結算 → 返回廣場」流程並記過關（見 GameFlowManager.EndLevel）。旗標偵測已抽到 watchFlag，這裡純鏈動作
    public const string TypeWatchFlag = "watchFlag";       // 觀察旗標變動（自動）：監聽 fireOnFlag 指定的旗標，該旗標「首次成立(false→true)」時觸發自己的 next。本身不做事，只當「旗標驅動的鏈起點」（同 onEnter，改由旗標驅動）。見 AutoFireOnFlag
    public const string TypeGrantProof = "grantProof";     // 發放劇本證明（鏈動作，2026-11-16）：tier=B/A/S（拿高階連帶低階、已領過的跳過），module 留空＝目前所在劇本。打倒頭目當下就入帳＋存檔，不跳提示（玩家在結算畫面才看到）。見 Dipan.Progress.ScriptRecords、readme/CORE_LOOP_DESIGN.md §8
    public const string TypeUnlockRoll = "unlockRoll";     // 解鎖抽選內容（鏈動作）：把某個物品永久加進某個抽選池（跨輪迴保留）。例：打贏紅嫁衣→血統池+幽靈。pool=池代號(GachaPoolTable 的 PoolId)、entry=物品 id。見 Dipan.Gacha.GachaService
    public const string TypeSelectScript = "selectScript"; // 選擇劇本（鏈動作）：被 next 啟動時開「選擇劇本」面板（邪佛發牌），玩家按領取拿走某張劇本→加進背包→關閉→接 next。取代原本直接 giveItem 給紅嫁衣劇本。scriptIds='|' 分隔可領取劇本道具 id、specialIds='|' 分隔用特殊裂紋框的 id、noConfirm＝領取不跳確認（只給新手教學那一次，2026-12-04）。見 SelectScriptPanel
    public const string TypeFactionPeace = "factionPeace"; // 三方陣營和平（鏈動作）：兩族視同中立——不打人、不被打、玩家武器打不到(切 Ally 層)，再接 next。⚠ 預設是**敵對**，和平是劇本明確要進入的特例（2026-09-17 反轉）。見 FactionRelations / readme/FACTION.md
    public const string TypeFactionWar = "factionWar";     // 三方陣營開戰（鏈動作）＝**結束和平**、回到預設的敵對：兩族開始互咬(演戲傷害1/100；勾 fullDamage＝全額)＋攻擊玩家、切到可被玩家攻擊的層，再接 next。狀態只活在這趟關卡（換 module 自動重置）。見 FactionRelations / readme/FACTION.md
    public const string TypeJoinFaction = "joinFaction";   // 玩家結盟部族（鏈動作）：faction=werewolf/狼人 或 vampire/吸血鬼——該族不再攻擊玩家、玩家武器打不到它(切 Ally 層)，再接 next。典型：首領 NPC 對話 → next 接這顆。見 FactionRelations
    public const string TypePushPlayer = "pushPlayer";      // 震退玩家（鏈動作）：在 seconds 秒內把玩家「推」到自己這格（先快後慢＝被打飛），期間鎖操作＋鏡頭震，到位才接 next。給「把玩家轟回定位再開始演出」用（夢境佛掌、正式邪佛戰）
    public const string TypeMonsterNear = "monsterNear";    // 怪物逼近（鏈動作）：盯著場上指定種類的怪，身體邊緣離玩家 ≤ distance 時才接 next（可順便停住牠）。夢境佛掌「即將壓到玩家前」播對話用
    public const string TypeSceneVanish = "sceneVanish";    // 場景吞噬（鏈動作）：以玩家為中心，整張地圖由外往內被吞成血紅虛空，只剩角色／影子／HUD；**立即接 next**（吞噬在 startDelay 秒後才開始），不會自己復原。夢境佛掌段用
    public const string TypeBindPlayer = "bindPlayer";      // 束縛玩家（鏈動作）：鎖移動、**放行攻擊**（只能原地打），腳下放一個循環特效當牢籠。bind=0 ＝解除束縛。立即接 next
    public const string TypeCompanion = "companion";        // 劇本同伴（鏈動作）：monsterId 的怪以「同伴」身分跟著玩家（跨圖、不受傷、不被當目標、無殺傷力）；show=false＝解散全部。見 CompanionService
    public const string TypeGuideFinger = "guideFinger";    // 引路手指（鏈動作，2026-11-07）：玩家頭上出現引路手指、指尖朝 target 觸發點（例：剛打開的傳送點）；show=false 收起。換圖自動收。立即接 next
    public const string TypeWait = "wait";                  // 等待（鏈動作，2026-11-07）：等 seconds 秒 → 同時啟動 targets 列出的每一顆（逗號分隔）→ 再走自己的完成（setFlag／next）。波次之間停頓＋一次叫醒下一波好幾顆出生點用；換圖作廢
    public const string TypeApplyStatus = "applyStatus";    // 施加狀態（鏈動作，2026-11-18）：target=player（玩家）／monsters（場上所有敵對怪），status＝狀態清單「名稱:等級;…」（例 燃燒:2;減速）。DoT 用固定值；頭目照樣免疫控制。立即接 next。見 readme/STATUS_EFFECT.md §4
    public const string TypeClearStatus = "clearStatus";    // 清除狀態（鏈動作，2026-11-18）：target 同上；status 留空＝全部清掉，填清單＝只清那幾種（等級不看）。立即接 next
    public const string TypeTimedChoice = "timedChoice";    // 二選一倒數（鏈動作）：暫停＋選擇面板（標題/副標/兩個選項/倒數），按 A→nextA、按 B→nextB、歸零→nextTimeout，三條互斥只走一條；通用 next 欄不用。見 ChoicePanel / readme/bloodfang/GAP.md §2

    // ── 位置型 typeId（玩家踩到／按 F 才生效，被鏈啟動＝「解鎖」）──
    // 這些不進 Activate 的 switch，實際行為由 MapLoader / TeleportWatcher / InteractionManager 建點時處理。
    // 收成一份明表，是為了讓 Activate 的 default 分支能分辨「這是位置型」還是「作者新增了動作型卻忘了加 case」——
    // 後者以前會靜默被當成解鎖處理，查半天查不出來（見下方 default 的警告）。
    public const string TypeTeleport = "teleport";
    public const string TypePickup = "pickup";
    public const string TypeCutscene = "cutscene";
    public const string TypePortal = "portal";           // 傳送門互動（靠近按 F 開 ScriptsPanel）
    public const string TypeOpenPanel = "openPanel";     // 開啟 UI 面板（靠近按 F）：panelId 指定要開哪個面板、arg 傳參數。祭壇抽選＝panelId=gacha、arg=池代號
    public const string TypeCamZone = "camZone";
    public const string TypeSwitch = "switch";           // 開關/機關（靠近按 F）：不開任何面板，只切換「切換旗標」＋跑鏈
    public const string TypePlayerSpawn = "playerSpawn";
    public const string TypeMonsterSpawn = "monsterSpawn";

    static readonly HashSet<string> PositionTypes = new HashSet<string>
    {
        TypeTeleport, TypePickup, TypeCutscene, TypePortal, TypeOpenPanel,
        TypeCamZone, TypePlayerSpawn, TypeMonsterSpawn, TypeSwitch,
    };

    // 通用欄位 key
    const string KeyNext = "next";
    const string KeyStartDisabled = "startDisabled";
    const string KeyEnableFlag = "enableFlag";
    const string KeyRequireFlag = "requireFlag";
    const string KeySetFlag = "setFlag";
    const string KeyLinkedFx = "linkedFx";
    const string KeyRequireCycleMax = "requireCycleMax";
    const string KeyRequireCycleMin = "requireCycleMin";
    const string KeyRequireItem = "requireItem";   // 填 itemId=須有；"!itemId"=須無
    const string KeyRequireClearsMin = "requireClearsMin";      // 最低完成關卡數：完成數 ≥ 此值才可觸發（空=不限制）
    const string KeyRequireClearsMax = "requireClearsMax";      // 最高完成關卡數：完成數 ≤ 此值才可觸發（空=不限制；填 0＝只在一關都還沒通時）
    const string KeyRequireClearsScope = "requireClearsScope";  // "lifetime"=看跨輪迴高水位；其餘/空=本周目
    const string KeyConditions = "conditions";   // 通用條件（血統系列/血統/道具/旗標，AND）；格式與求值見 AppearCondition
    const string KeyOnBlocked = "onBlocked";                    // 條件不成立時：空/「中止整條鏈」=停；「跳過這顆繼續」=改跑自己的 next
    const string KeyFireOnFlag = "fireOnFlag";     // 「旗標一成立就自動觸發本 trigger」：填旗標名。與 onEnter（進場自動）同類、改由旗標驅動。用途：boss 死亡設旗標→clearLevel 自動觸發，不需玩家踩點

    static MapData _map;
    static MapManager _manager;
    static Dictionary<string, GameObject> _fxById;          // sceneFx id → 場上物件（MapLoader 提供）
    static Dictionary<string, GameObject> _teleportMarkerById; // teleport region id → 傳送點內建外型 marker（MapLoader 提供，togglePortal 隱藏/恢復用）
    static readonly HashSet<string> _disabled = new HashSet<string>();       // 目前停用中的 region id
    static bool _chainFinger;   // 引路手指是不是觸發鏈叫出來的（只收自己叫的，不動新手教學的手指）
    static readonly HashSet<string> _openedPortals = new HashSet<string>();  // 本圖「進來之後才被打開」的傳送點 id（2026-11-07，劇本同伴催促用；換圖清空）

    /// <summary>
    /// 本圖有沒有傳送點是「進圖之後才被劇情打開、而且現在還開著」（2026-11-07）。
    /// 一進圖就開著的門、讀檔時靠 enableFlag 直接啟用的門都**不算**——要的是「門剛開了」這個事件之後的狀態。
    /// 給劇本同伴改講催促台詞用（<see cref="CompanionSpeech"/>）。
    /// </summary>
    public static bool PortalOpenedThisMap
    {
        get
        {
            foreach (var id in _openedPortals) if (!_disabled.Contains(id)) return true;
            return false;
        }
    }
    static readonly Dictionary<string, string> _memFlags = new Dictionary<string, string>(); // 無存檔時的後備旗標
    static readonly HashSet<string> _levelFlags = new HashSet<string>();                      // 關卡單次旗標（進 module 清、不進存檔）
    static readonly Dictionary<string, (int mapId, string entrance)> _teleportOverride = new Dictionary<string, (int, string)>(); // 傳送門：執行期覆寫目的地（劇本決定）

    static TriggerRegion _pendingDramaRegion;   // 等「對話關閉」才算完成的 region（DramaPanel/TalkPanel 關閉時通知）
    static System.Action _pendingDramaAction;   // 等「對話關閉」才執行的回呼（NPC 交談等**不是 trigger** 的對話來源用）

    /// <summary>換圖後重建：計算每個 trigger 的初始啟用狀態、套用 linkedFx／傳送點外型 顯示/隱藏。由 MapManager 呼叫。</summary>
    public static void Setup(MapData map, MapManager manager, Dictionary<string, GameObject> fxById,
                             Dictionary<string, GameObject> teleportMarkerById = null)
    {
        _map = map;
        _manager = manager;
        _fxById = fxById;
        _teleportMarkerById = teleportMarkerById;
        _disabled.Clear();
        _openedPortals.Clear();      // 換圖 → 「本圖剛開的門」重算
        HideChainFinger();           // 換圖 → 上一張圖的引路手指收掉（它指的是上一張圖的位置）
        _teleportOverride.Clear();   // 换图 → 清掉上一張圖的傳送門目的地覆寫

        // ⚠ 換圖會**清掉未結的對話完成回呼**。這件事本身是對的（上一張圖的鏈不該接到這張圖），
        //   但如果清掉的是「跨換圖還在等」的流程回呼（例：夢境開場在載圖期間就把對話播出去了），
        //   那個流程就會永遠等不到通知。以前是靜默清掉，查了半天才找到（PROBLEMS H2）——現在出聲。
        if (_pendingDramaRegion != null)
            Debug.LogWarning($"[TriggerChain] 換圖時還有未結的對話完成回呼（{_pendingDramaRegion.name}），已清掉——" +
                             "它的 next/setFlag 不會執行。");
        if (_pendingDramaAction != null)
            Debug.LogWarning("[TriggerChain] 換圖時還有未結的對話完成回呼（action），已清掉——" +
                             "等它的流程收不到通知（見 PROBLEMS H2）。");
        _pendingDramaRegion = null;
        _pendingDramaAction = null;

        if (map?.TriggerLayer?.regions == null) return;
        foreach (var r in map.TriggerLayer.regions)
        {
            if (!r.GetBool(KeyStartDisabled, false)) continue;
            // startDisabled：預設停用；但 enableFlag 旗標成立 = 之前解鎖過（存檔記住）→ 直接啟用。
            string ef = r.GetString(KeyEnableFlag);
            bool unlocked = !string.IsNullOrEmpty(ef) && FlagTrue(ef);
            if (!unlocked) _disabled.Add(r.id);
            ApplyTeleportVisual(r, visible: unlocked);   // 綠幕＋傳送點外型都跟著初始狀態顯示/隱藏
        }
    }

    /// <summary>
    /// 進入 Play 模式時把所有可變 static 歸零（已關 Domain Reload，否則上一輪殘留會讓「第二次以後 Play」出錯：
    /// static 事件 <see cref="OnTriggerFired"/> 累積訂閱者＝重複觸發／呼叫到已銷毀物件；抑制集合殘留＝解鎖狀態錯亂）。
    /// 由 <c>PlayModeStaticReset</c> 在每次進 Play 最早期呼叫。build 每次全新程序、本來就乾淨，這段等於無害 no-op。
    /// </summary>
    public static void ResetForPlayMode()
    {
        _map = null;
        _manager = null;
        _fxById = null;
        _teleportMarkerById = null;
        _disabled.Clear();
        _openedPortals.Clear();
        _chainFinger = false;
        _memFlags.Clear();
        _levelFlags.Clear();
        _teleportOverride.Clear();
        _pendingDramaRegion = null;
        _pendingDramaAction = null;
        OnTriggerFired = null;
    }

    // ───────────────────────── 查詢（給各 watcher / InteractionManager 用） ─────────────────────────

    /// <summary>此 trigger 目前是否停用（startDisabled 未解鎖）。停用 = 踩到/按 F 都無反應、不顯示星星。</summary>
    public static bool IsDisabled(TriggerRegion r) => r != null && _disabled.Contains(r.id);

    /// <summary>
    /// 觸發條件是否全部成立（AND）。沒填的條件視為通過。目前支援：
    ///   requireFlag     旗標成立（"!flag" = 否定；旗標名可加 "永久:" 前綴＝終身旗標）
    ///   requireCycleMax 周目 ≤ 值（初始限定填 1）
    ///   requireCycleMin 周目 ≥ 值（老手限定）
    ///   requireClearsMin 最低完成關卡數：完成數 ≥ 值（搭配 requireClearsScope：lifetime=跨輪迴高水位／空=本周目）
    ///   requireClearsMax 最高完成關卡數：完成數 ≤ 值（填 0＝只在「一關都還沒通」時成立，用來擋初次限定的內容）
    ///   requireItem     背包道具：填 itemId=須有；"!itemId"=須無
    ///   conditions      通用條件（血統系列/血統/道具/旗標，"kind:value" 以 | 分隔＝AND，! 前綴＝沒有）；見 AppearCondition
    /// </summary>
    public static bool RequirementMet(TriggerRegion r)
    {
        if (r == null) return true;

        // 1) 旗標
        string req = r.GetString(KeyRequireFlag);
        if (!string.IsNullOrEmpty(req))
        {
            bool neg = req.StartsWith("!");
            string key = neg ? req.Substring(1).Trim() : req.Trim();
            if (!string.IsNullOrEmpty(key) && FlagTrue(key) == neg) return false;
        }

        // 2) 周目（無存檔時視為第 1 周目，讓單場景測試照樣看得到初始劇情）
        int cycle = CurrentCycle();
        string maxS = r.GetString(KeyRequireCycleMax);
        if (!string.IsNullOrEmpty(maxS) && int.TryParse(maxS, out int cMax) && cycle > cMax) return false;
        string minS = r.GetString(KeyRequireCycleMin);
        if (!string.IsNullOrEmpty(minS) && int.TryParse(minS, out int cMin) && cycle < cMin) return false;

        // 3) 完成關卡數（最低／最高）：與地上物的「出現條件（完成 N 關）」是同一個概念與同一組範圍值
        //    （見 MapLoader 的 appearAfterClears / appearScope），故意做成一樣，
        //    這樣「祭壇的圖」和「祭壇的按 F 感應區」可以填一模一樣的條件，不會一個看不見一個按得到。
        //    範圍：lifetime＝跨輪迴曾達到的最高完成關卡數；其餘/空＝本周目完成關卡數。
        //    無存檔（單場景測試）時視為 0，也就是「有填就擋住」——測試時請用測試選單的「1關後」進場。
        string clearsMinS = r.GetString(KeyRequireClearsMin);
        string clearsMaxS = r.GetString(KeyRequireClearsMax);
        if (!string.IsNullOrEmpty(clearsMinS) || !string.IsNullOrEmpty(clearsMaxS))
        {
            var sm = SaveManager.Instance;
            bool lifetime = r.GetString(KeyRequireClearsScope).Trim() == "lifetime";
            int have = sm == null ? 0 : (lifetime ? sm.LifetimeMaxClears : sm.ClearedModuleCount);
            if (!string.IsNullOrEmpty(clearsMinS) && int.TryParse(clearsMinS, out int cMinClear) && have < cMinClear) return false;
            // 最高值的 0 是有意義的值（「一關都還沒通」），所以不能像最低值那樣用 >0 當「有填」的判斷。
            if (!string.IsNullOrEmpty(clearsMaxS) && int.TryParse(clearsMaxS, out int cMaxClear) && have > cMaxClear) return false;
        }

        // 4) 背包道具（無背包系統時 count 視為 0）。"!itemId"＝須無、"itemId"＝須有。
        string itemS = r.GetString(KeyRequireItem);
        if (!string.IsNullOrEmpty(itemS))
        {
            bool mustNotHave = itemS.StartsWith("!");
            string ids = mustNotHave ? itemS.Substring(1).Trim() : itemS.Trim();
            if (int.TryParse(ids, out int iid) && iid > 0)
            {
                bool has = ItemCount(iid) > 0;
                if (has == mustNotHave) return false;   // 須無卻有、或 須有卻無 → 擋
            }
        }

        // 5) 通用條件（血統系列／血統／道具／旗標，AND）——與 NPC、地上物的「出現條件」共用同一支求值器，
        //    所以「血族才出現的 NPC」和「血族才觸發的對話點」可以填一模一樣的條件。見 AppearCondition。
        if (!AppearCondition.Met(r.GetString(KeyConditions))) return false;

        return true;
    }

    /// <summary>目前周目（= SaveManager.Cycle）；無存檔/無角色時退回 1（＝初始進度），讓單場景測試照常。</summary>
    static int CurrentCycle()
    {
        var sm = SaveManager.Instance;
        int c = sm != null ? sm.Cycle : 1;
        return c <= 0 ? 1 : c;
    }

    /// <summary>背包內某 itemId 的數量；無背包系統時回 0。</summary>
    static int ItemCount(int itemId)
    {
        var inv = InventorySystem.Instance;
        return inv != null ? inv.CountOf(itemId) : 0;
    }

    /// <summary>踩踏/互動型 watcher 的統一入口：停用中或條件不成立 → 此 trigger 視同不存在。</summary>
    public static bool IsActive(TriggerRegion r) => !IsDisabled(r) && RequirementMet(r);

    /// <summary>目前地圖的所有 trigger 區域（唯讀；沒載圖回 null）。給「戰鬥鏈」分析用（MapClearReward）。</summary>
    public static IReadOnlyList<TriggerRegion> CurrentRegions => _map?.TriggerLayer?.regions;

    /// <summary>是否有對話正在播（等面板關閉的鏈節點還沒結）。進場觸發依序點火時據此等待，避免兩段對話撞在一起。</summary>
    public static bool DramaPending => _pendingDramaRegion != null || _pendingDramaAction != null;

    // ── 重複規則（repeat）給「進場觸發」用的判定/標記 ──
    // 與 InteractionManager 的互動點用同一套自動旗標格式（"已觸發:"+id；永久加「永久:」前綴）。
    //   每次進場（預設/空值）、每次：不限制（進場觸發本來就一次進圖只點火一次）。
    //   每周目：觸發後寫周目自動旗標（輪迴清空 → 下周目再觸發）。
    //   永久：觸發後寫終身自動旗標（跨輪迴保存，開新角色才會再觸發）。

    /// <summary>依「重複規則」判定這個 trigger 是否還能觸發（每周目/永久 已觸發過 → false）。</summary>
    public static bool RepeatAllows(TriggerRegion r)
    {
        string s = r?.GetString("repeat");
        if (string.IsNullOrEmpty(s)) return true;
        s = s.Trim();
        if (s == "每周目" || s == "cycle") return !FlagTrue("已觸發:" + r.id);
        if (s == "永久" || s == "life") return !FlagTrue(LifePrefix + "已觸發:" + r.id);
        return true;
    }

    /// <summary>觸發當下標記「已觸發」自動旗標（只有 每周目/永久 兩種模式會寫；其他模式無事）。</summary>
    public static void MarkRepeatSeen(TriggerRegion r)
    {
        string s = r?.GetString("repeat");
        if (string.IsNullOrEmpty(s)) return;
        s = s.Trim();
        if (s == "每周目" || s == "cycle") SetFlag("已觸發:" + r.id);
        else if (s == "永久" || s == "life") SetFlag(LifePrefix + "已觸發:" + r.id);
    }

    // ───────────────────────── 完成 → 接鏈 ─────────────────────────

    /// <summary>
    /// 一個 trigger 的動作完成（撿完、對話關了、給完物品…）：寫 setFlag，然後啟動 next。
    /// 各觸發端（InteractionManager / 本類的動作執行）在動作真正結束時呼叫。
    /// </summary>
    /// <summary>任何 trigger 的動作「完成」時廣播它的名字（新手教學等系統可據此反應，例如「初入場景對話」「邪佛全貌」）。</summary>
    public static event System.Action<string> OnTriggerFired;

    public static void OnCompleted(TriggerRegion r)
    {
        if (r == null) return;
        if (!string.IsNullOrEmpty(r.name)) OnTriggerFired?.Invoke(r.name);
        string set = r.GetString(KeySetFlag);
        if (!string.IsNullOrEmpty(set))
        {
            SetFlag(set);
            // 旗標變了 → 本圖可能有 requireFlag 依賴它的互動點要現身/消失，重建一次。
            if (_manager != null) _manager.RefreshTriggers();
        }

        string next = r.GetString(KeyNext);
        if (!string.IsNullOrEmpty(next)) Activate(next.Trim());
    }

    /// <summary>對話型動作：開了 DramaPanel/TalkPanel 後呼叫，等面板關閉才算完成（NotifyDramaClosed）。</summary>
    public static void CompleteAfterDrama(TriggerRegion r)
    {
        if (_pendingDramaRegion != null)
            Debug.LogWarning($"[TriggerChain] 前一個對話完成回呼還沒結（{_pendingDramaRegion.name}），被「{r?.name}」覆蓋。");
        _pendingDramaRegion = r;
    }

    /// <summary>
    /// 對話型動作（**非 trigger 版**）：開了 DramaPanel/TalkPanel 後呼叫，等面板關閉才執行回呼。
    /// 給「不是地圖 trigger 的對話來源」用——目前是 NPC 交談（NpcAgent：對話關閉 → 開介面/接鏈）。
    /// 與 <see cref="CompleteAfterDrama"/> 同一個關閉通知（NotifyDramaClosed），也一樣延後一幀執行。
    /// 換圖（Setup）會清掉未結的回呼，呼叫端自行防呆已銷毀的情況。
    /// </summary>
    public static void CompleteAfterDramaAction(System.Action onClosed)
    {
        if (_pendingDramaAction != null)
            Debug.LogWarning("[TriggerChain] 前一個對話完成回呼（action）還沒結，被新的覆蓋。");
        _pendingDramaAction = onClosed;
    }

    /// <summary>DramaPanel / TalkPanel 關閉時通知（面板 OnClose 呼叫）。無待結 region/回呼時無事。</summary>
    public static void NotifyDramaClosed()
    {
        var r = _pendingDramaRegion;
        var act = _pendingDramaAction;
        _pendingDramaRegion = null;
        _pendingDramaAction = null;
        // 延後一幀再接鏈：此刻面板正在 OnClose，若同步接鏈又去開新對話會重入 → 舊面板把新面板關掉、
        // IsOpen 殘留、遊戲永久暫停（玩家卡死）。等這幀面板完全關乾淨，下一幀再繼續鏈。
        if (r != null) TriggerChainRunner.NextFrame(() => OnCompleted(r));
        if (act != null) TriggerChainRunner.NextFrame(act);
    }

    /// <summary>依名稱（優先）或 id 找到目標 trigger 並啟動：動作型立即執行、位置型解鎖。</summary>
    public static void Activate(string nameOrId)
    {
        var r = Find(nameOrId);
        if (r == null)
        {
            Debug.LogWarning($"[TriggerChain] next=「{nameOrId}」在本地圖找不到對應 trigger（比對名稱與 id 皆無），鏈中止。");
            return;
        }
        if (!RequirementMet(r))
        {
            // 預設：條件不成立＝整條鏈就此中止（維持原本行為）。
            // 但「初次限定的對話」這種節點卡在鏈中間時，中止會把後面該做的事（發劇本…）一起吃掉。
            // 填「條件不成立時＝跳過這顆繼續」就改成：不執行自己、也不寫 setFlag，直接把棒子交給自己的 next。
            string onBlocked = r.GetString(KeyOnBlocked).Trim();
            if (onBlocked == "跳過這顆繼續" || onBlocked == "skip")
            {
                string skipNext = r.GetString(KeyNext);
                if (!string.IsNullOrEmpty(skipNext))
                {
                    Debug.Log($"[TriggerChain] 「{r.name}」條件不成立 → 跳過這顆，繼續跑「{skipNext.Trim()}」。");
                    Activate(skipNext.Trim());
                    return;
                }
            }
            Debug.Log($"[TriggerChain] 「{r.name}」觸發條件不成立，鏈在此中止。");
            return;
        }

        switch (r.typeId)
        {
            case TypeGiveItem: ExecuteGiveItem(r); break;
            case TypeTeleportTo: ExecuteTeleportTo(r); break;
            case TypeCameraFocus: ExecuteCameraFocus(r); break;
            case TypePlayerHint: ExecutePlayerHint(r); break;
            case TypePlayScreenFx: ExecutePlayScreenFx(r); break;
            case TypePlayCutscene: ExecutePlayCutscene(r); break;
            case TypeTogglePortal: ExecuteTogglePortal(r); break;
            case TypeSelectScript: ExecuteSelectScript(r); break;
            case TypeUnlockRoll: ExecuteUnlockRoll(r); break;
            case TypeGrantProof: ExecuteGrantProof(r); break;
            case TypeBossIntro: ExecuteBossIntro(r); break;
            case TypeClearLevel: ExecuteClearLevel(r); break;
            case TypeFactionPeace:                     // 三方陣營和平：切狀態＋刷部族 Layer，立即完成接 next
                FactionRelations.StartPeace();
                OnCompleted(r);
                break;
            case TypeFactionWar:                       // 三方陣營開戰＝結束和平（沒進過和平段也安全，只是重套一次層）；fullDamage 勾＝實戰（兩族互打不打折）
                // united 勾＝兩族聯手對付玩家（互不敵對，2026-11-07 拒選線）；與 fullDamage 各自獨立
                FactionRelations.EndPeace(r.GetBool("fullDamage", false), r.GetBool("united", false));
                OnCompleted(r);
                break;
            case TypeJoinFaction:                      // 玩家結盟部族：faction 參數認不得就警告、仍接 next（別讓鏈卡死）
            {
                var jf = FactionRelations.Parse(r.GetString("faction"));
                if (jf != null && FactionRelations.IsTribe(jf.Value)) FactionRelations.JoinFaction(jf.Value);
                else Debug.LogWarning($"[TriggerChain] joinFaction「{r.name}」的 faction=「{r.GetString("faction")}」認不得（可填 werewolf/狼人、vampire/吸血鬼），未結盟。");
                OnCompleted(r);
                break;
            }
            case TypePushPlayer: ExecutePushPlayer(r); break;
            case TypeBindPlayer: ExecuteBindPlayer(r); break;
            case TypeTimedChoice: ExecuteTimedChoice(r); break;
            case TypeCompanion: ExecuteCompanion(r); break;
            case TypeSceneVanish: ExecuteSceneVanish(r); break;
            case TypeMonsterNear: ExecuteMonsterNear(r); break;
            case TypeWait: ExecuteWait(r); break;
            case TypeGuideFinger: ExecuteGuideFinger(r); break;
            case TypeApplyStatus: ExecuteStatus(r, true); break;
            case TypeClearStatus: ExecuteStatus(r, false); break;
            case TypeWatchFlag: OnCompleted(r); break;   // 觀察旗標變動：被 AutoFireOnFlag 觸發＝純轉接（寫 setFlag、接它的 next）
            case TypeOnEnter: OnCompleted(r); break;   // 進場觸發被鏈到＝純轉接：直接完成（寫 setFlag、接它的 next）
            default:
                if (IsDramaType(r)) ExecuteDrama(r);   // 鏈到劇情點 = 立即播對話（對話→對話）
                else
                {
                    // ⚠ 新增動作型 trigger 卻忘了在上面加 case，會靜默掉到這裡被當成「位置型解鎖」，
                    //    症狀是「鏈跑過去了但什麼都沒發生」，很難查。認不得的 typeId 直接吼一聲。
                    if (!PositionTypes.Contains(r.typeId))
                        Debug.LogWarning($"[TriggerChain] typeId「{r.typeId}」（trigger「{r.name}」）不在已知的位置型清單裡，" +
                                         "也沒有對應的動作 case——先當成位置型解鎖處理。" +
                                         "如果它其實是動作型，請到 TriggerChain.Activate 的 switch 補一個 case；" +
                                         "如果它是位置型，請把 typeId 加進 PositionTypes。");
                    EnableRegion(r);                   // 位置型（teleport/pickup/cutscene…）= 解鎖
                }
                break;
        }
    }

    // ───────────────────────── 動作執行 ─────────────────────────

    // 直接給物品（不用按 F）：進背包＋中央 toast；裝不下的掉玩家腳下。完成後接 next。
    static void ExecuteGiveItem(TriggerRegion r)
    {
        int itemId = r.GetInt("itemId", 0);
        int count = Mathf.Max(1, r.GetInt("count", 1));
        var inv = InventorySystem.Instance;
        if (itemId <= 0 || inv == null)
        {
            Debug.LogWarning($"[TriggerChain] giveItem「{r.name}」itemId 無效或無背包系統，略過（仍接 next）。");
            OnCompleted(r);
            return;
        }

        // 關卡進度：一趟關卡內同一個 giveItem 只給一次（onEnter 會在每次進圖重觸發；不擋住 next）。
        int mapId = MapManager.Instance != null ? MapManager.Instance.CurrentMapId : -1;
        if (RunProgress.Exists && RunProgress.Instance.RunActive
            && RunProgress.Instance.IsTriggerConsumed(mapId, r.id))
        {
            OnCompleted(r);   // 本趟已給過 → 不再給，仍接 next（門/傳送等後續照走）
            return;
        }

        var data = inv.GetData(itemId);
        string display = data != null ? data.Name : $"#{itemId}";
        // 生成規格（2026-11-17 品質系統）：spec＝"q=1;s=1" 這類，寫死品質／孔數／效果／珠子等級；留空＝全隨機。見 readme/EQUIPMENT.md §6
        var spec = ItemSpec.Parse(r.GetString("spec"), $"giveItem「{r.name}」");
        // 一律進真背包（放不下的剩餘回傳，下面掉在玩家腳下）。見 RunProgress。
        int leftover = RunProgress.Instance.GiveItem(itemId, count, false, spec);
        int added = count - leftover;
        if (added > 0)
        {
            // iconToast（2026-11-07）：勾了＝道具圖示提示（圖示在上、滑鼠停在圖示上看說明），重要的獎勵用；沒勾＝原本的純文字。
            if (r.GetBool("iconToast", false)) AlertPanel.ToastItem(itemId, added);
            else AlertPanel.Toast(added > 1 ? $"獲得 {display} ×{added}" : $"獲得 {display}");
        }
        if (leftover > 0 && InteractionManager.Exists)
        {
            var player = GameObject.FindGameObjectWithTag("Player");
            Vector2 pos = player != null ? (Vector2)player.transform.position : Vector2.zero;
            InteractionManager.Instance.DropLoot(itemId, leftover, pos, spec);
            AlertPanel.Toast($"背包已滿，{display} ×{leftover} 掉落地上");
        }
        // 記本趟已給（非 run 期間由 RunProgress 內部忽略）。
        if (RunProgress.Exists) RunProgress.Instance.MarkTriggerConsumed(mapId, r.id);
        OnCompleted(r);
    }

    // 開啟「選擇劇本」面板（邪佛發牌）：擺出卡片，玩家按領取拿走某張劇本→加進背包→關閉→接 next。
    //   scriptIds  ：可領取的劇本道具 id，用 '|' 分隔（初始＝"104" 紅嫁衣）。
    //   specialIds ：其中要用特殊裂紋框的 id（同樣 '|' 分隔；業障回響/紅嫁衣）。
    //   noConfirm  ：勾了＝按領取直接拿（不跳確認、邪佛也不講血統台詞）。**只給新手教學那一次**（Main_Square「讓玩家選擇劇本」），
    //                不是「紅嫁衣就不確認」——紅嫁衣之後在一般發牌裡再出現時照常確認（作者 2026-12-04）。
    // 「加進背包」由面板做（同原本 giveItem 的效果），本動作只負責開面板＋領取後接 next（鏡頭聚焦/傳送門對話…）。
    // scriptIds 為空/無效 → 直接接 next，不卡住鏈。
    static void ExecuteSelectScript(TriggerRegion r)
    {
        var special = ParseIdSet(r.GetString("specialIds"));
        var cards = new List<Dipan.UI.SelectScriptPanel.CardSpec>();
        foreach (int id in ParseIds(r.GetString("scriptIds")))
            cards.Add(new Dipan.UI.SelectScriptPanel.CardSpec(id, special.Contains(id)));

        if (cards.Count == 0)
        {
            Debug.LogWarning($"[TriggerChain] selectScript「{r.name}」scriptIds 為空或無效，直接接 next。");
            OnCompleted(r);
            return;
        }

        // 延一幀開面板（避免與「上一個對話關閉」同幀重入，比照 bossIntro）；領取後（面板已關）再延一幀接 next。
        bool confirm = !r.GetBool("noConfirm", false);
        TriggerChainRunner.NextFrame(() =>
            Dipan.UI.SelectScriptPanel.Open(cards, _ => TriggerChainRunner.NextFrame(() => OnCompleted(r)), confirm));
    }

    // 解鎖抽選內容（鏈動作）：把某個物品永久加進某個抽選池，之後在對應祭壇就抽得到。
    //   pool  ：池代號（GachaPoolTable.csv 的 PoolId，例 blood / weapon）
    //   entry ：要解鎖的物品 id，可用 '|' 分隔一次解鎖多個
    // 典型用法：紅嫁衣 boss 死亡旗標 → watchFlag → next 接這顆（pool=blood、entry=3020 血族 1 階藥劑）。
    // 解鎖寫進存檔頂層（跨輪迴保留），idempotent——重複觸發不會重複加。無效參數也照樣接 next，不卡鏈。
    // 發放劇本證明（鏈動作，2026-11-16）：
    //   tier   ：B／A／S。拿高階會連帶低階（S ⇒ S＋A＋B），這個角色一輩子已領過的那幾級跳過。
    //   module ：留空＝目前所在的劇本（MapsTable 的 Module）；只有「在別的劇本的地圖裡發」才需要填。
    // 典型：boss 死亡（出生點「接續觸發」或 watchFlag）→ 這顆 → 敗北對話 → clearLevel。
    // 條件依劇本而異，用通用條件欄做：例「看過家書才給 A」＝conditions 填 flag:redBridalReadLetter、條件不成立時＝跳過這顆繼續。
    // **不跳任何提示**：玩家在結算畫面才看到（readme/CORE_LOOP_DESIGN.md §8.7）。入帳後立刻存檔（打完頭目閃退也不會少給）。
    // 參數錯也照樣接 next，不卡鏈。
    static void ExecuteGrantProof(TriggerRegion r)
    {
        string tierS = r.GetString("tier");
        if (!Dipan.Progress.ProofTierInfo.TryParse(tierS, out var tier))
        {
            Debug.LogWarning($"[TriggerChain] grantProof「{r.name}」等級「{tierS}」看不懂（要填 B／A／S），不發證明、直接接 next。");
            OnCompleted(r);
            return;
        }
        string module = r.GetString("module").Trim();
        if (string.IsNullOrEmpty(module) && MapManager.Instance != null) module = MapManager.Instance.CurrentModule;
        Dipan.Progress.ScriptRecords.Grant(module, tier);
        OnCompleted(r);
    }

    static void ExecuteUnlockRoll(TriggerRegion r)
    {
        string pool = r.GetString("pool").Trim();
        var ids = ParseIds(r.GetString("entry"));
        var sm = SaveManager.Instance;

        if (string.IsNullOrEmpty(pool) || ids.Count == 0)
        {
            Debug.LogWarning($"[TriggerChain] unlockRoll「{r.name}」pool 或 entry 沒填（pool=「{pool}」、entry=「{r.GetString("entry")}」），直接接 next。");
        }
        else if (sm == null)
        {
            Debug.LogWarning($"[TriggerChain] unlockRoll「{r.name}」沒有 SaveManager（單場景測試？），解鎖不會保存，直接接 next。");
        }
        else
        {
            foreach (int id in ids)
                if (sm.UnlockRollEntry(pool, id))
                    Debug.Log($"[TriggerChain] unlockRoll：抽選池「{pool}」新增可抽物品 {id}");
        }
        OnCompleted(r);
    }

    // 解析 '|' 分隔的道具 id 清單（空/無效略過）。
    static List<int> ParseIds(string s)
    {
        var list = new List<int>();
        if (string.IsNullOrEmpty(s)) return list;
        foreach (var part in s.Split('|'))
            if (int.TryParse(part.Trim(), out int id) && id > 0) list.Add(id);
        return list;
    }

    static HashSet<int> ParseIdSet(string s)
    {
        var set = new HashSet<int>();
        foreach (int id in ParseIds(s)) set.Add(id);
        return set;
    }

    // 直接傳送（不用踩傳送點）。換圖 = 鏈的終點（setFlag 會先寫，next 填了也無意義）。
    /// <summary>
    /// **震退玩家**（鏈動作）：在 `seconds` 秒內把玩家從當下位置推到**自己這格**（沒塗格子就原地不動），
    /// 期間鎖住操作、鏡頭震一下，**到位之後**才接 next。
    ///
    /// <para>為什麼不用 `teleportTo`：那是換圖用的瞬移，看不出「被什麼東西轟回去」。
    /// 這裡要的是過程——先快後慢的位移曲線就是被打飛的手感。</para>
    ///
    /// <para>參數：<c>seconds</c>（推多久，空＝0.45）、<c>shake</c>（鏡頭震幅，空＝0.35，填 0 ＝不震）。
    /// 落點 ＝ 這顆 trigger 塗的格子中心，**請塗在可走的地面上**（位移走 `MovePosition`，撞牆會被擋住）。</para>
    ///
    /// <para>⚠ **一定要等到位才接 next**：不等的話，骨牢／鏡頭拉遠會在玩家還在半空中飛的時候就發生。</para>
    /// </summary>
    static void ExecutePushPlayer(TriggerRegion r)
    {
        var player = GameObject.FindGameObjectWithTag("Player");
        if (player == null)
        {
            Debug.LogWarning($"[TriggerChain] pushPlayer「{r.name}」找不到玩家，直接接 next。");
            OnCompleted(r);
            return;
        }

        if (!RegionCenter(r, out Vector2 target))
        {
            Debug.LogWarning($"[TriggerChain] pushPlayer「{r.name}」沒有塗格子（不知道要把玩家推到哪），直接接 next。");
            OnCompleted(r);
            return;
        }

        float seconds = r.GetFloat("seconds", 0.45f);
        float shake = r.GetFloat("shake", 0.35f);

        if (shake > 0.001f)
        {
            var cam = Object.FindObjectOfType<MapCameraController>();
            if (cam != null) cam.AddShake(Mathf.Min(seconds, 0.5f), shake);
        }

        var shove = player.GetComponent<PlayerShove>();
        if (shove == null) shove = player.AddComponent<PlayerShove>();
        shove.Shove(target, seconds, () => OnCompleted(r));   // 到位才接 next（見上方註解）
    }

    /// <summary>
    /// **束縛玩家**（鏈動作）：鎖移動、**放行攻擊**，腳下放一個循環特效當牢籠。立即接 next。
    ///
    /// <para>參數：<c>bind</c>（1＝綁住／0＝解除，空＝1）、<c>cageVfxId</c>（VfxTable 的**循環**特效 id，空/0＝只鎖不放視覺）、
    /// <c>cageScale</c>（相對那一列 Scale 的倍率，空＝1）。</para>
    ///
    /// <para>⚠ **牢籠特效是 Loop=1、不會自己消失**——一定要有另一顆 `bindPlayer`（`bind=0`）來收。
    /// 忘了收的話，`PlayerBind` 在換圖／死亡時會自己清乾淨，不至於把玩家永久卡住，但畫面上會多一個牢籠。</para>
    ///
    /// <para>⚠ 束縛**刻意不上** `SetExternalHold`：那會把攻擊一起擋掉，而這裡要的正是「只能打、不能跑」。</para>
    /// </summary>
    static void ExecuteBindPlayer(TriggerRegion r)
    {
        var player = GameObject.FindGameObjectWithTag("Player");
        if (player == null)
        {
            Debug.LogWarning($"[TriggerChain] bindPlayer「{r.name}」找不到玩家，直接接 next。");
            OnCompleted(r);
            return;
        }

        var bind = player.GetComponent<PlayerBind>();
        if (bind == null) bind = player.AddComponent<PlayerBind>();

        bool on = r.GetInt("bind", 1) != 0;
        if (on)
        {
            int vfx = r.GetInt("cageVfxId", 0);
            float scale = r.GetFloat("cageScale", 1f);
            bind.Bind(vfx, scale);
            Debug.Log($"[TriggerChain] bindPlayer「{r.name}」：綁住玩家（牢籠特效 {vfx}）。");
        }
        else
        {
            bind.Unbind();
            Debug.Log($"[TriggerChain] bindPlayer「{r.name}」：解除束縛。");
        }
        OnCompleted(r);
    }

    /// <summary>
    /// **場景吞噬**（鏈動作）：見 <see cref="SceneVanish"/>。<c>nextWhen</c> 決定什麼時候接 next：
    /// 空／「開始時」＝**立即接 next**（吞噬在 <c>startDelay</c> 秒後才開始）；「吞完後」＝整張全黑的那一刻才接。
    /// （2026-09-23 夢境改用「吞完後」：作者要先全黑、佛掌再從黑暗裡出現。）
    ///
    /// <para>為什麼是「先接 next、再延遲開始」而不是演完才接：夢境要的是「佛掌先出現、約 1 秒後世界才開始被吞」，
    /// 但佛掌是 <c>monsterSpawn</c> 生的——它的 next 要等**怪全滅**才觸發，佛掌不會死，所以吞噬沒辦法接在它後面。
    /// 反過來把佛掌接在吞噬後面、吞噬立刻交棒，再用 startDelay 讓出那一秒，順序就對了。</para>
    ///
    /// <para>參數：<c>startDelay</c>（秒，空＝1）、<c>seconds</c>（吞完要幾秒，空＝3）、
    /// <c>voidColor</c>／<c>edgeColor</c>（#RRGGBB，空＝預設極暗血紅／血紅燒邊）。</para>
    /// </summary>
    static void ExecuteSceneVanish(TriggerRegion r)
    {
        float delay = r.GetFloat("startDelay", 1f);
        float secs = r.GetFloat("seconds", 3f);
        Color vc = ParseHtmlColor(r.GetString("voidColor"), SceneVanish.DefaultVoidColor, r.name);
        Color ec = ParseHtmlColor(r.GetString("edgeColor"), SceneVanish.DefaultEdgeColor, r.name);
        string when = r.GetString("nextWhen").Trim();
        bool waitDone = when == "吞完後" || when == "done";
        Debug.Log($"[TriggerChain] sceneVanish「{r.name}」：{delay:0.##} 秒後開始吞噬、{secs:0.##} 秒吞完，{(waitDone ? "吞完後" : "立即")}接 next。");
        if (waitDone) SceneVanish.Play(delay, secs, vc, ec, () => OnCompleted(r));
        else { SceneVanish.Play(delay, secs, vc, ec); OnCompleted(r); }
    }

    /// <summary>
    /// **怪物逼近**（鏈動作）：見 <see cref="MonsterNearWatcher"/>。逼近到才接 next。
    /// 參數：<c>monsterId</c>（MonsterData ID，空／0＝任何敵對怪）、<c>distance</c>（身體邊緣之間的空隙，世界單位，空＝1.5）、
    /// <c>freeze</c>（觸發時停住那隻怪，預設開）。
    /// ⚠ 要接在「那隻怪已經生出來／即將生出來」之後：出生點的「接續時機＝生出來時」就是為這個加的。
    /// </summary>
    static void ExecuteMonsterNear(TriggerRegion r)
    {
        int id = r.GetInt("monsterId", 0);
        float dist = r.GetFloat("distance", 1.5f);
        bool freeze = r.GetBool("freeze", true);
        if (!MonsterNearWatcher.Watch(id, dist, freeze, r.name, () => OnCompleted(r)))
        {
            Debug.LogWarning($"[TriggerChain] monsterNear「{r.name}」找不到目前的地圖，直接接 next。");
            OnCompleted(r);
            return;
        }
        Debug.Log($"[TriggerChain] monsterNear「{r.name}」：開始盯怪物 {(id > 0 ? id.ToString() : "（任何敵怪）")}，" +
                  $"逼近到 {dist:0.##} 才接 next{(freeze ? "（觸發時停住牠）" : "")}。");
    }

    // 等待（鏈動作，2026-11-07 血狂之爭多波清場）：
    //   seconds：等幾秒（空＝1）。用**有縮放的時間**——暫停面板（背包、對話…）開著時不會偷偷倒數完。
    //   targets：時間到時「同時啟動」的 trigger 名稱，逗號分隔（編輯器是可多筆欄）。通用 next 只能接一顆，
    //            而一波怪通常是好幾顆出生點，所以另開這欄；每一顆照 Activate 的正常語意（出生點＝解鎖「初始停用」）。
    //   之後照常走自己的完成：寫 setFlag、接 next（兩者都可以留空）。
    // 等待期間換了地圖（_map 換掉）＝整顆作廢：上一張圖的 trigger 不該在新圖被啟動。
    static void ExecuteWait(TriggerRegion r)
    {
        float sec = Mathf.Max(0f, r.GetFloat("seconds", 1f));
        var mapAtStart = _map;
        TriggerChainRunner.After(sec, () =>
        {
            if (_map == null || !ReferenceEquals(_map, mapAtStart))
            {
                Debug.Log($"[TriggerChain] wait「{r.name}」等待期間換了地圖，作廢（不啟動 targets、不接 next）。");
                return;
            }
            string targets = r.GetString("targets");
            if (!string.IsNullOrEmpty(targets))
                foreach (var raw in targets.Split(','))   // 編輯器多筆欄可能留空欄／尾逗號，空的略過
                {
                    string t = raw.Trim();
                    if (t.Length > 0) Activate(t);
                }
            OnCompleted(r);
        });
    }

    // 引路手指（鏈動作，2026-11-07 血狂之爭拒選線：清場開門後「指給玩家看往哪走」）：
    //   target：本圖某個 trigger 的名稱（通常是剛打開的傳送點），手指指向它的格子中心。
    //   show  ：不勾＝收起（只收觸發鏈自己叫出來的手指）。
    // 用的是邪佛廣場新手教學那支 GuideFingerPanel.ShowWorldGuide：手指在玩家頭上、指尖隨時朝目標，太靠近時自動收、走遠又出現。
    // 換圖時 Setup 會收掉（指的是上一張圖的座標）。立即接 next。
    /// <summary>
    /// 施加／清除狀態（applyStatus／clearStatus，2026-11-18）。對象 target：<c>player</c>（玩家，預設）或 <c>monsters</c>（場上所有活著、會攻擊玩家的怪；
    /// 劇本同伴除外）。status 是狀態清單（StatusEffectTable 的名稱／Key／ID），清除時留空＝全部。做完立即接 next。
    /// </summary>
    static void ExecuteStatus(TriggerRegion r, bool apply)
    {
        string who = r.GetString("target").Trim().ToLowerInvariant();
        bool monsters = who == "monsters" || who == "monster" || who == "全部敵怪" || who == "敵怪";
        string raw = r.GetString("status");
        var list = StatusSpec.ParseStatuses(raw, $"{r.typeId}「{r.name}」的 status");
        if (apply && list.Count == 0)
            Debug.LogWarning($"[TriggerChain] applyStatus「{r.name}」status=「{raw}」沒有任何認得的狀態，什麼都沒做（仍接 next）。");

        var targets = new List<GameObject>();
        if (monsters)
        {
            var act = MonsterController.Active;
            for (int i = 0; i < act.Count; i++)
            {
                var mc = act[i];
                if (mc == null || mc.IsDead || mc.IsCompanion || !FactionRelations.AttacksPlayer(mc.Faction)) continue;
                targets.Add(mc.gameObject);
            }
        }
        else
        {
            var player = GameObject.FindGameObjectWithTag("Player");
            if (player != null) targets.Add(player);
        }

        foreach (var go in targets)
        {
            if (apply)
            {
                foreach (var e in list) StatusSystem.Apply(go, e.Id, e.Level, null, 0f, flatDot: true);
                continue;
            }
            var sc = StatusSystem.ControllerOf(go, false);
            if (sc == null) continue;
            if (string.IsNullOrWhiteSpace(raw)) sc.ClearAll();
            else foreach (var e in list) sc.Remove(e.Id);
        }
        Debug.Log($"[TriggerChain] {r.typeId}「{r.name}」：{(monsters ? "敵怪" : "玩家")} {targets.Count} 個，status=「{raw}」。");
        OnCompleted(r);
    }

    static void ExecuteGuideFinger(TriggerRegion r)
    {
        if (!r.GetBool("show", true)) { HideChainFinger(); OnCompleted(r); return; }
        string target = r.GetString("target").Trim();
        var player = GameObject.FindGameObjectWithTag("Player");
        if (player == null || target.Length == 0 || !TryGetRegionCenter(target, out Vector2 c))
        {
            Debug.LogWarning($"[TriggerChain] guideFinger「{r.name}」找不到玩家或目標「{target}」（要填本圖 trigger 名稱、且那顆要有塗格子），略過（仍接 next）。");
            OnCompleted(r);
            return;
        }
        GuideFingerPanel.ShowWorldGuide(player.transform, new Vector3(c.x, c.y, 0f));
        _chainFinger = true;
        OnCompleted(r);
    }

    static void HideChainFinger()
    {
        if (!_chainFinger) return;
        _chainFinger = false;
        GuideFingerPanel.HidePanel();
    }

    static Color ParseHtmlColor(string s, Color fallback, string who)
    {
        if (string.IsNullOrWhiteSpace(s)) return fallback;
        s = s.Trim();
        if (!s.StartsWith("#")) s = "#" + s;
        if (ColorUtility.TryParseHtmlString(s, out var c)) return c;
        Debug.LogWarning($"[TriggerChain] 「{who}」的顏色「{s}」看不懂（要 #RRGGBB），改用預設。");
        return fallback;
    }

    static void ExecuteTeleportTo(TriggerRegion r)
    {
        // 先把 setFlag 寫掉（換圖後本鏈狀態全清，不能等 OnCompleted）。
        string set = r.GetString(KeySetFlag);
        if (!string.IsNullOrEmpty(set)) SetFlag(set);

        int targetMapId = r.GetInt("targetMapId", -1);
        string targetEntrance = r.GetString("targetEntrance");
        if (targetMapId < 0 || _manager == null)
        {
            Debug.LogWarning($"[TriggerChain] teleportTo「{r.name}」targetMapId 無效或無 MapManager，鏈中止。");
            return;
        }
        _manager.GoToMap(targetMapId, targetEntrance);
    }

    // 過關（鏈動作）：被 next 呼叫到就啟動「延時倒數（玩家可動）→ 卍字離場 → 結算 → 返回廣場」流程。
    // 旗標偵測已抽到 watchFlag，這裡是純鏈動作——由 watchFlag（或任何 trigger）的「接續觸發」接進來。
    //   典型：boss 死亡旗標 → watchFlag → next 接對話/動畫/給獎勵…→ 最後接 clearLevel。
    //   也可「踩點過關」：畫格子讓玩家踩到即過關。
    // 延時觸發(delaySeconds) 秒數內玩家可自由操作（撿戰利品等）、上方顯示倒數；仍保留「接續觸發」（可在開始倒數的瞬間再觸發別的）。
    static void ExecuteClearLevel(TriggerRegion r)
    {
        var gf = Dipan.Flow.GameFlowManager.Instance;
        if (gf == null) { Debug.LogWarning($"[TriggerChain] clearLevel「{r.name}」找不到 GameFlowManager，略過。"); return; }
        if (gf.IsEndingLevel) return;   // 已在結束流程中 → 不重複觸發（雙保險：避免對話被重跑）

        float delay = r.GetFloat("delaySeconds", 2f);   // 延時觸發：空/無效＝2 秒
        gf.EndLevel(Dipan.Flow.GameFlowManager.LevelEndKind.Clear, delay);

        // 寫 setFlag（若有）＋ 接續觸發 next（讓「接續觸發」的 boss 對話等鏈在延時期間跑起來）。只在第一次跑。
        OnCompleted(r);
    }

    // 鏡頭聚焦（鏈動作）：飄鏡頭到聚焦點＋壓黑幕、停留、再拉回，全程定住玩家；表演完才接 next。
    //
    // 聚焦點的兩種來源，依序：
    //   ① 錨點 focusX / focusY（世界座標，兩個都填才算）—— 精準對位用。
    //   ② 沒設錨點 → 退回「這個 trigger 畫的格子中心」（舊行為，向下相容）。
    //
    // ★ 為什麼需要錨點：格子中心的解析度只有 ±0.5 格，而**門這類美術是畫在背景圖裡的**、位置任意，
    //   兩者永遠對不齊。傳送點早就為了同一個理由做了 markerX/markerY（見 readme/MapEditor_DESIGN.md §4.5）。
    //   2026-09-07 邪佛廣場改尺寸後這件事被放大：黑幕的洞縮成貼身尺寸之後，0.27 格（1080p 上 26px）
    //   的偏差一眼就看得出來——洞是準確置中的，是鏡頭沒把門放到正中央。
    //   ⚠ 錨點是**世界座標**，所以改地圖畫布尺寸時要跟著換算（同 markerX/markerY，見 resize_main_square.py）。
    static void ExecuteCameraFocus(TriggerRegion r)
    {
        if (!TryFocusAnchor(r, out Vector2 center) && !RegionCenter(r, out center))
        {
            Debug.LogWarning($"[TriggerChain] 鏡頭聚焦「{r.name}」既沒填錨點(focusX/focusY)也沒畫格子，無法決定聚焦中心，直接接 next。");
            OnCompleted(r);
            return;
        }
        var cam = Object.FindObjectOfType<MapCameraController>();
        if (cam == null)
        {
            Debug.LogWarning($"[TriggerChain] 鏡頭聚焦「{r.name}」找不到 MapCameraController，直接接 next。");
            OnCompleted(r);
            return;
        }
        float hold = r.GetFloat("holdSeconds", 1.6f);      // 停留秒數（留空＝1.6）
        string dim = r.GetString("dim");                    // 黑幕樣式："中央留洞"（預設）/"整片全黑"/"無"
        cam.PlayFocus(center, hold,
            onStart: () =>
            {
                UIManager.Instance?.SetExternalHold(true, false);   // 飄鏡頭期間定住玩家（不暫停，鏡頭才會動）
                if (dim == "整片全黑") TutorialDimPanel.ShowFullBlack();
                else if (dim != "無") TutorialDimPanel.ShowSpotlightCenter();   // 空或「中央留洞」→ 中央留洞
            },
            onEnd: () =>
            {
                TutorialDimPanel.Hide();
                UIManager.Instance?.SetExternalHold(false, false);
                OnCompleted(r);   // 聚焦表演結束才接 next（例如接「指引玩家過門」的對話）
            });
    }

    // 播放螢幕特效（鏈動作）：就地播一次性全螢幕過場特效（依 effectId 分派，如 1=破幻術「幻境崩碎回歸現實」；
    // 暫停＋擋操作由各特效控制器自己管），播完才接 next（通常 next = teleportTo，把玩家傳去現實地圖）。
    // 語意例＝玩家親眼看到「當前這張幻境場景」龜裂崩碎、收尾全白，再無縫接跨關載入頁。可填 duration 覆寫特效總長。
    static void ExecutePlayScreenFx(TriggerRegion r)
    {
        int effectId = r.GetInt("effectId", 0);
        float dur = r.GetFloat("duration", -1f);   // 留空 = 用該特效控制器預設總長
        ScreenFxPlayer.Play(effectId, () => OnCompleted(r), dur);   // 未知/為 0 的 id：ScreenFxPlayer 會警告並直接接 next
    }

    // 播放劇情演出（鏈動作）：播這張圖的一段 cutscene（編輯器「劇情」分頁排的那個），演完才接 next。
    //
    // ★ 存在的理由：劇情演出原本**只能「一進圖自動播」**，而自動播沒有任何一次性機制——每次進這張圖都會重播一次。
    //   把該段的 autoStart 關掉、改由這顆 trigger 啟動之後，整套觸發鏈的守門條件就自動生效：
    //   `條件旗標`／`重複規則(關卡單次·每次·每周目·永久)`／`周目上下限`／`完成關卡數` 全都能用來管這段劇情。
    //   典型：走進房間的 camZone → next → playCutscene(重複規則=每周目) → next → 開門。
    //
    // cutsceneId 留空＝播第一段（目前一張圖就只有一段；欄位先留著，之後支援多段時直接填 id）。
    // ⚠ 若該段演出的結尾有 `end` 交棒（換圖/接墜落），鏈就此結束、不會接 next（同 teleportTo 慣例）。
    static void ExecutePlayCutscene(TriggerRegion r)
    {
        string id = r.GetString("cutsceneId");
        // 開不成（找不到那段/沒步驟/已有演出在跑）→ PlayById 會印警告並回 false，這裡直接接 next 不讓鏈卡死。
        if (!Dipan.Cutscene.CutsceneDirector.PlayById(id, () => OnCompleted(r)))
            OnCompleted(r);
    }

    // 開關傳送點（鏈動作）：把 target 指定的**一或多個**傳送點隱藏封鎖或顯示解鎖，含外型/綠幕與踩踏功能，立即完成接 next。
    //   target = 要控制的傳送點名稱（可多筆，編輯器按「＋」加欄，存成以逗號分隔的一個字串；傳送點名稱請勿含逗號）；
    //   show   = true 顯示解鎖（＝EnableRegion，會順便寫該傳送點的 enableFlag 存檔記住）、
    //            false 隱藏封鎖（＝DisableRegion，執行期狀態、不寫存檔，換圖/重進房間重算）。留空 show 預設 false（封門是主要用途）。
    // 典型：Boss 房 onEnter→對話→togglePortal(target=門A,門B, show=false) 進門一次封多個門；打贏後 Boss 死亡旗標鏈接 togglePortal(show=true) 一次復原。
    static void ExecuteTogglePortal(TriggerRegion r)
    {
        string targets = r.GetString("target");
        bool show = r.GetBool("show", false);
        if (string.IsNullOrWhiteSpace(targets))
        {
            Debug.LogWarning($"[TriggerChain] togglePortal「{r.name}」沒填 target（要開關的傳送點名），略過（仍接 next）。");
            OnCompleted(r);
            return;
        }
        foreach (var raw in targets.Split(','))   // 多筆以逗號分隔；單筆＝沒逗號＝一個元素，向下相容
        {
            string name = raw.Trim();
            if (name.Length == 0) continue;
            var tp = Find(name);
            if (tp == null) { Debug.LogWarning($"[TriggerChain] togglePortal「{r.name}」找不到傳送點「{name}」，略過這一個。"); continue; }
            if (show) EnableRegion(tp); else DisableRegion(tp);
        }
        OnCompleted(r);   // 動作型：立即完成、接 next
    }

    // 二選一倒數（鏈動作）：暫停遊戲、開 ChoicePanel（標題/副標/兩個選項/倒數條），三條路互斥只走一條：
    //   按 A → nextA、按 B → nextB、倒數歸零 → nextTimeout（留空＝歸零只關面板）。
    //   參數全是語言表 id：textId 標題、subTextId 副標（空＝無）、optionA／optionB 按鈕字；seconds 倒數秒（空/0＝15）。
    // 通用欄位照常：requireFlag 等條件在 Activate 已查過；setFlag 在「選完」那一刻寫（三條路都寫）。
    // ⚠ 通用的 next 欄**不用**（三條路各有自己的欄），填了印警告並忽略，免得作者以為它會接。
    // 典型：血狂之爭和談大廳「選邊」——nextA=加入血族、nextB=加入狂族、nextTimeout=拒絕選邊。
    static void ExecuteTimedChoice(TriggerRegion r)
    {
        int textId = r.GetInt("textId", 0);
        int subTextId = r.GetInt("subTextId", 0);
        int optionA = r.GetInt("optionA", 0);
        int optionB = r.GetInt("optionB", 0);
        float seconds = r.GetFloat("seconds", 0f);
        string nextA = r.GetString("nextA").Trim();
        string nextB = r.GetString("nextB").Trim();
        string nextTimeout = r.GetString("nextTimeout").Trim();

        if (!string.IsNullOrWhiteSpace(r.GetString(KeyNext)))
            Debug.LogWarning($"[TriggerChain] timedChoice「{r.name}」填了通用的「接續觸發(next)」，這個型別不用它（請改填選A接續／選B接續／逾時接續），已忽略。");
        if (nextA.Length == 0 && nextB.Length == 0 && nextTimeout.Length == 0)
            Debug.LogWarning($"[TriggerChain] timedChoice「{r.name}」三個接續都沒填，選完什麼都不會發生（只是暫停一下）。");
        if (textId <= 0 || optionA <= 0 || optionB <= 0)
            Debug.LogWarning($"[TriggerChain] timedChoice「{r.name}」標題或選項的語言表 id 沒填（textId={textId}, optionA={optionA}, optionB={optionB}），面板上會是空字。");

        // 延一幀再開：上一顆常是對話／演出，避開「面板關閉當幀又開面板」的重入（同 bossIntro）。
        TriggerChainRunner.NextFrame(() => Dipan.UI.ChoicePanel.Show(textId, subTextId, optionA, optionB, seconds, result =>
        {
            string branch = result == Dipan.UI.ChoicePanel.Result.OptionA ? nextA
                          : result == Dipan.UI.ChoicePanel.Result.OptionB ? nextB
                          : nextTimeout;
            CompleteBranch(r, branch, result.ToString());
        }));
    }

    // 劇本同伴（鏈動作）：monsterId＝同伴用的 MonsterData 列（ContactDamage 填 0＝會揮沒有殺傷力）；
    //   show 打勾（預設）＝召喚、不勾＝解散全部同伴；x／y 兩個都填＝生在該世界座標（例：劇情演員剛退場的位置），否則生在玩家身旁。
    // 同伴＝PlayerAlly＋IsCompanion：跟玩家跨圖、不受傷、任何怪都不以它為目標；換關卡自動解散（ClearLevelFlags）。立即完成接 next。
    // 劇本同伴（鏈動作）。2026-11-07 加三個參數（血狂之爭：迎賓大廳暫離／首領死後回來／大門道別）：
    //   vfxId      ：召喚時在同伴身上播的 VfxTable 特效（空/0＝不播）。同出生點的「出生特效」，大小跟著同伴的可見高度。
    //   leave      ：解散（show 不勾）時的退場方式——空/「立即消失」＝原本的直接銷毀、立即接 next；
    //                「說完往下走」＝頭上說 leaveLineId 那句 → 往畫面下方走出去才消失，**全部走掉才接 next**。
    //   leaveLineId：退場台詞的語言表 id（空/0＝不說）。
    static void ExecuteCompanion(TriggerRegion r)
    {
        if (!r.GetBool("show", true))
        {
            string leave = r.GetString("leave").Trim();
            if (leave == "說完往下走" || leave == "walk")
            {
                int lineId = r.GetInt("leaveLineId", 0);
                string line = lineId > 0 ? Language.GetText(lineId) : null;
                CompanionService.LeaveAll(line, () => OnCompleted(r));
                return;
            }
            CompanionService.DismissAll();
            OnCompleted(r);
            return;
        }
        int monsterId = r.GetInt("monsterId", 0);
        if (monsterId <= 0)
        {
            Debug.LogWarning($"[TriggerChain] companion「{r.name}」monsterId 無效，略過（仍接 next）。");
            OnCompleted(r);
            return;
        }
        string xs = r.GetString("x").Trim(), ys = r.GetString("y").Trim();
        Vector2? at = null;
        if (xs.Length > 0 && ys.Length > 0) at = new Vector2(r.GetFloat("x", 0f), r.GetFloat("y", 0f));
        bool spawned = CompanionService.Summon(monsterId, at);
        int vfxId = r.GetInt("vfxId", 0);
        if (spawned && vfxId > 0)
        {
            var mc = CompanionService.Get(monsterId);
            var vfx = Object.FindObjectOfType<VfxManager>();
            if (mc != null && vfx != null) SummonSystem.PlaySpawnVfx(vfx, vfxId, mc.gameObject, mc.transform.position);
        }
        OnCompleted(r);
    }

    // 分支型動作的「完成」：同 OnCompleted（事件＋寫 setFlag），但接續的是呼叫端選好的那一條，而不是通用 next。
    static void CompleteBranch(TriggerRegion r, string branchNext, string label)
    {
        if (r == null) return;
        Debug.Log($"[TriggerChain] 「{r.name}」結果 {label} → 接「{(string.IsNullOrEmpty(branchNext) ? "（無）" : branchNext)}」");
        if (!string.IsNullOrEmpty(r.name)) OnTriggerFired?.Invoke(r.name);
        string set = r.GetString(KeySetFlag);
        if (!string.IsNullOrEmpty(set))
        {
            SetFlag(set);
            if (_manager != null) _manager.RefreshTriggers();
        }
        if (!string.IsNullOrEmpty(branchNext)) Activate(branchNext);
    }

    // Boss 開戰資訊（鏈動作）：暫停遊戲播「左滑入 boss 頭像＋右滑入姓名牌匾」開場表演（BossIntroPanel），
    // 表演結束才接 next。顯示名/頭像資料在 MonsterData.csv 的 DisplayName / PortraitPath 欄，
    // 這裡只填 monsterId（與怪物出生點同一個 ID）。
    // ⚠ 2026-09-04：舊的 WARNING 序列圖前奏已移除（調性不搭），**參數 warnVfxId 停用**——舊地圖填過的值
    //   不會報錯、單純被忽略（不必回頭清資料）。前奏特效目前是空的、待重做，掛點在 BossIntroPanel.Begin 尾端。
    // 延後一幀開面板：此鏈常由對話面板 OnClose 續接，同步開新模態面板會重入卡死（見 PROBLEMS D8）。
    // monsterId 可以填多位（'|' 分隔，2026-11-07 血狂之爭雙首領）：黑霧與「強敵現身」只演一次，
    // 中間依序滑入／滑出每一位的頭像與名牌，最後黑霧才散。見 BossIntroPanel。
    static void ExecuteBossIntro(TriggerRegion r)
    {
        var ids = new List<int>();
        foreach (var part in r.GetString("monsterId").Split('|'))
            if (int.TryParse(part.Trim(), out int id) && id > 0) ids.Add(id);
        if (ids.Count == 0)
        {
            Debug.LogWarning($"[TriggerChain] bossIntro「{r.name}」monsterId 無效（要填 MonsterData.csv 的怪物 ID，多位用 | 分隔），直接接 next。");
            OnCompleted(r);
            return;
        }
        var arr = ids.ToArray();
        TriggerChainRunner.NextFrame(() => Dipan.UI.BossIntroPanel.Show(arr, () => OnCompleted(r)));
    }

    // 玩家提示（鏈動作）：玩家頭上左右各擺一張提示圖，指定張閃爍；到收起時機（移動/攻擊/任意鍵）自動收，收完接 next。
    // 另可填「暫停遊戲」＋「提示文字(語言表 id)」做成強制教學：停住畫面、上方跳一行字，
    // 玩家做出那個動作才解鎖往下（語氣同柴房佛燈／儲藏室藥水教學）。
    static void ExecutePlayerHint(TriggerRegion r)
    {
        var playerGo = GameObject.FindGameObjectWithTag("Player");
        if (playerGo == null)
        {
            Debug.LogWarning($"[TriggerChain] 玩家提示「{r.name}」找不到玩家，直接接 next。");
            OnCompleted(r);
            return;
        }
        Sprite left = LoadHintSprite(r.GetString("leftImage"));
        Sprite right = LoadHintSprite(r.GetString("rightImage"));

        // 提示文字：填 LanguageTable 的 id（留 0／空＝不顯示文字條）。
        // ⚠ 用 Language.Has 判斷，不能用回傳值判斷——查不到時 GetText 回的是佔位字串「[lang:id]」
        //   而不是空字串，直接拿去顯示會在畫面上跳出一行 [lang:1011]。
        int textId = r.GetInt("textId", 0);
        string hintText = null;
        if (textId > 0)
        {
            if (Language.Has(textId)) hintText = Language.GetText(textId);
            else Debug.LogWarning($"[TriggerChain] 玩家提示「{r.name}」的 textId {textId} 在 LanguageTable 查不到，文字條不顯示。");
        }

        // ⚠ 圖與文字**都**沒有才算沒東西可提示（純文字的教學是合法用法，別退回舊的「兩張圖都沒有就跳過」）。
        if (left == null && right == null && string.IsNullOrEmpty(hintText))
        {
            Debug.LogWarning($"[TriggerChain] 玩家提示「{r.name}」左右圖都載不到、也沒有 textId，直接接 next。");
            OnCompleted(r);
            return;
        }
        bool flashLeft = r.GetBool("flashLeft", false);
        bool flashRight = r.GetBool("flashRight", true);
        bool pause = r.GetBool("pause", false);
        var mode = ParseHideMode(r.GetString("hideOn"));
        // 接續時機（nextWhen）：
        //   空／「收起時」＝舊行為：玩家做出收起動作後才 OnCompleted（寫 setFlag＋接 next）＝「做了才往下」的強制教學。
        //   「顯示時」＝提示一跳出來就接 next，提示自己掛著、玩家做了才收（2026-09-23 夢境：對話完怪照常出，
        //   只在上方提示「按左鍵攻擊」，不按就一直被打）。⚠ 這時搭「暫停遊戲」沒有意義（鏈已經往下跑了），會印警告。
        string when = r.GetString("nextWhen").Trim();
        bool nextOnShow = when == "顯示時" || when == "show";
        if (nextOnShow && pause)
            Debug.LogWarning($"[TriggerChain] 玩家提示「{r.name}」接續時機＝顯示時，卻勾了暫停遊戲——鏈會在暫停中照樣往下跑，通常不是你要的。");
        PlayerHintPanel.Show(playerGo.transform, left, flashLeft, right, flashRight, mode, pause, hintText,
                             nextOnShow ? (System.Action)null : () => OnCompleted(r));
        if (nextOnShow) OnCompleted(r);
    }

    // 載提示圖：填檔名（放 Resources/UI/Common/ 下，例 Guide_Wasd）或含「/」的完整 Resources 路徑。
    static Sprite LoadHintSprite(string name)
    {
        if (string.IsNullOrEmpty(name)) return null;
        name = name.Trim();
        var sp = name.Contains("/") ? Resources.Load<Sprite>(name) : Resources.Load<Sprite>("UI/Common/" + name);
        if (sp == null) Debug.LogWarning($"[TriggerChain] 玩家提示圖載不到：「{name}」（放 Resources/UI/Common/ 下、填檔名不含副檔名）。");
        return sp;
    }

    static PlayerHintPanel.HideMode ParseHideMode(string s)
    {
        switch ((s ?? "").Trim())
        {
            case "攻擊": return PlayerHintPanel.HideMode.Attack;
            case "任意鍵": return PlayerHintPanel.HideMode.AnyKey;
            case "E鍵": return PlayerHintPanel.HideMode.KeyE;
            default: return PlayerHintPanel.HideMode.Move;   // 「移動」或留空
        }
    }

    // 鏈到劇情點：立即播對話（不需玩家走過去按 F），對話關閉後接它自己的 next。
    static void ExecuteDrama(TriggerRegion r)
    {
        int dramaId = r.GetInt("dramaId", 0);
        if (dramaId <= 0)
        {
            Debug.LogWarning($"[TriggerChain] 鏈到劇情點「{r.name}」但 dramaId 無效，鏈中止。");
            return;
        }
        CompleteAfterDrama(r);
        var dd = Dipan.Drama.DramaDatabase.Instance.Get(dramaId);
        if (dd != null && dd.Type == 2) Dipan.Drama.DramaTalkController.Play(dd.TalkGroup, r.GetBool("canSkip", true));
        else Dipan.UI.DramaPanel.Show(dramaId);
        // 面板若沒開成（資料缺），關閉事件不會來 → 鏈停在這，Console 已有各面板的警告可查。
    }

    // 解鎖位置型 trigger：移出停用集、寫 enableFlag（存檔記住）、顯示 linkedFx＋傳送點外型、要求 MapManager 重建 watcher。
    static void EnableRegion(TriggerRegion r)
    {
        if (!_disabled.Remove(r.id))
        {
            Debug.Log($"[TriggerChain] 「{r.name}」本來就是啟用狀態，無事。");
            return;
        }
        string ef = r.GetString(KeyEnableFlag);
        if (!string.IsNullOrEmpty(ef)) SetFlag(ef);
        if (r.typeId == TypeTeleport) _openedPortals.Add(r.id);   // 劇本同伴催促用（PortalOpenedThisMap）
        ApplyTeleportVisual(r, visible: true);
        if (_manager != null) _manager.RefreshTriggers();
        Debug.Log($"[TriggerChain] 解鎖 trigger「{r.name}」({r.typeId})。");
    }

    // 隱藏/封鎖位置型 trigger（EnableRegion 的反向；togglePortal show=false 用）：加進停用集、隱藏 linkedFx＋傳送點外型、
    // 要求 MapManager 重建 watcher。**執行期狀態、刻意不寫 enableFlag**——換圖/重進房間會依 startDisabled+enableFlag 重算
    // （所以 Boss 房每次進場靠 onEnter 重新封即可；要「跨存讀檔記住封著」的情境再另設計）。
    static void DisableRegion(TriggerRegion r)
    {
        if (!_disabled.Add(r.id))
        {
            Debug.Log($"[TriggerChain] 「{r.name}」本來就停用中，無事。");
            return;
        }
        ApplyTeleportVisual(r, visible: false);
        if (_manager != null) _manager.RefreshTriggers();
        Debug.Log($"[TriggerChain] 隱藏/封鎖 trigger「{r.name}」({r.typeId})。");
    }

    // ───────────────────────── 旗標（存檔 progress.flags；無存檔時退回記憶體） ─────────────────────────

    // ───────────────────────── 傳送門（放劇本開門）─────────────────────────

    /// <summary>
    /// 傳送門 UI 按下「開啟」時呼叫：把名為 teleportName 的傳送點目的地設成劇本指定的關卡，然後解鎖它（亮綠幕）。
    /// 目的地由劇本決定（hub）→ 存執行期覆寫，TeleportWatcher 踩到時優先讀它。回傳是否成功（找得到傳送點）。
    /// </summary>
    public static bool OpenPortal(string teleportName, int targetMapId, string targetEntrance)
    {
        if (string.IsNullOrEmpty(teleportName))
        {
            Debug.LogWarning("[TriggerChain] OpenPortal：portal 互動點沒填「要開的傳送點名」(linkTeleport)，無法開門。");
            return false;
        }
        var r = Find(teleportName.Trim());
        if (r == null)
        {
            Debug.LogWarning($"[TriggerChain] OpenPortal：本地圖找不到傳送點「{teleportName}」。");
            return false;
        }
        if (targetMapId > 0) _teleportOverride[r.id] = (targetMapId, targetEntrance ?? "");
        EnableRegion(r);   // 解鎖 + 寫 enableFlag + 亮 linkedFx 綠幕 + RefreshTriggers
        return true;
    }

    /// <summary>取某個 trigger 區域的世界中心（各格中心平均）。給新手教學手指指向某個觸發點（邪佛/傳送門）用。</summary>
    public static bool TryGetRegionCenter(string name, out Vector2 center) => RegionCenter(Find(name), out center);

    /// <summary>某 trigger 區域的世界中心（各格中心平均）。沒畫格子回 false。</summary>
    /// <summary>
    /// 鏡頭聚焦的錨點（<c>focusX</c>/<c>focusY</c>，世界座標）。**兩個都填了才算數**——
    /// 留空／填一半／填非數字一律回 false，讓呼叫端退回格子中心（向下相容，舊地圖不受影響）。
    /// 刻意不用 <c>GetFloat</c> 判斷：它填不出來會回 0，而 0 是合法座標，分不出「沒設」與「設成 0」。
    /// </summary>
    static bool TryFocusAnchor(TriggerRegion r, out Vector2 p)
    {
        p = default;
        if (r?.Params == null) return false;
        if (!r.Params.TryGetValue("focusX", out var vx) || !r.Params.TryGetValue("focusY", out var vy)) return false;
        string sx = vx?.ToString(), sy = vy?.ToString();
        if (string.IsNullOrWhiteSpace(sx) || string.IsNullOrWhiteSpace(sy)) return false;
        var st = System.Globalization.NumberStyles.Float;
        var inv = System.Globalization.CultureInfo.InvariantCulture;   // 與 MapModel.GetFloat 同樣走不變文化，避免逗點小數點的地區差異
        if (!float.TryParse(sx, st, inv, out float x) || !float.TryParse(sy, st, inv, out float y)) return false;
        p = new Vector2(x, y);
        return true;
    }

    static bool RegionCenter(TriggerRegion r, out Vector2 center)
    {
        center = default;
        if (r?.cells == null || r.cells.Count == 0) return false;
        Vector2 sum = Vector2.zero; int n = 0;
        foreach (var c in r.cells)
            if (c != null && c.Length >= 2) { sum += MapCoords.CellCenter(c[0], c[1], _map); n++; }
        if (n == 0) return false;
        center = sum / n; return true;
    }

    /// <summary>TeleportWatcher 用：這個傳送點有沒有被傳送門設定過執行期目的地覆寫。</summary>
    public static bool TryGetTeleportOverride(string regionId, out int mapId, out string entrance)
    {
        if (!string.IsNullOrEmpty(regionId) && _teleportOverride.TryGetValue(regionId, out var v))
        {
            mapId = v.mapId; entrance = v.entrance; return true;
        }
        mapId = -1; entrance = ""; return false;
    }

    // 旗標的生命範圍怎麼決定（方案乙），三選一：
    //   1) 名字帶「永久:」前綴 → 終身（給重複規則的自動旗標、與舊資料相容用）。
    //   2) 否則查旗標登記表 flags.json（FlagRegistry）：登記為 life → 終身；level → 關卡單次；否則周目。
    // 終身存 CharacterSave.lifetimeFlags（跨輪迴）；周目存 progress.flags（輪迴清）；
    // **關卡單次存記憶體 _levelFlags（進新 module 時清、不進存檔）**——做「這趟關卡有沒有殺家人（killedFamily）」這種每次進關重算的判定。
    // 無 SaveManager（單場景測試）時，周目退回記憶體 _memFlags；關卡單次一律走 _levelFlags（行為一致）。
    public const string LifePrefix = "永久:";

    /// <summary>
    /// 前綴：強制「關卡單次」範圍（只在記憶體、進新 module 就清）。與 <see cref="LifePrefix"/> 對稱。
    /// 給**程式產生的自動旗標**用——那種 key 作者看不到、也沒辦法在旗標登記表登記，
    /// 沒有前綴就會落到預設的「周目」而寫進存檔（例：互動點的「已開關:&lt;id&gt;」需要每趟關卡重算）。
    /// </summary>
    public const string LevelPrefix = "關卡:";

    enum FlagScope { Cycle, Life, Level }

    // 回傳（範圍, 去掉前綴的存檔用 key）。
    static (FlagScope scope, string name) Resolve(string key)
    {
        if (key.StartsWith(LifePrefix)) return (FlagScope.Life, key.Substring(LifePrefix.Length));
        if (key.StartsWith(LevelPrefix)) return (FlagScope.Level, key.Substring(LevelPrefix.Length));
        if (FlagRegistry.IsLevel(key)) return (FlagScope.Level, key);
        return (FlagRegistry.IsLife(key) ? FlagScope.Life : FlagScope.Cycle, key);
    }

    public static bool FlagTrue(string key)
    {
        if (string.IsNullOrEmpty(key)) return false;
        var (scope, name) = Resolve(key);
        if (scope == FlagScope.Level) return _levelFlags.Contains(name);   // 關卡單次：只查記憶體
        var sm = SaveManager.Instance;
        if (sm != null) return scope == FlagScope.Life ? sm.GetLifetimeFlag(name) : sm.GetFlag(name);
        return _memFlags.TryGetValue(key, out var v) && v == "1";
    }

    public static void SetFlag(string key)
    {
        if (string.IsNullOrEmpty(key)) return;
        var (scope, name) = Resolve(key);
        bool wasSet;   // 設定前是否已成立（用來判斷「首次成立」）
        if (scope == FlagScope.Level)
        {
            wasSet = _levelFlags.Contains(name);
            _levelFlags.Add(name);   // 關卡單次：只寫記憶體
        }
        else
        {
            var sm = SaveManager.Instance;
            if (sm != null)
            {
                wasSet = scope == FlagScope.Life ? sm.GetLifetimeFlag(name) : sm.GetFlag(name);
                if (scope == FlagScope.Life) sm.SetLifetimeFlag(name); else sm.SetFlag(name);
            }
            else
            {
                wasSet = _memFlags.TryGetValue(key, out var v) && v == "1";
                _memFlags[key] = "1";
            }
        }
        // 只在「首次成立」時自動觸發：重複設同一旗標不再重跑 fireOnFlag
        // （否則 clearLevel 等被重複觸發 → 接續的對話會一直彈出）。
        if (!wasSet)
        {
            AutoFireOnFlag(key);
            OnFlagFirstSet?.Invoke(key);   // 通知外部（如 MapObjectRevealer：讓 appearFlag 對上的地上物現身）
        }
    }

    /// <summary>
    /// 某旗標「首次成立」時觸發（只在真正從未成立→成立的那一刻，重複 SetFlag 不會再發）。
    /// 由 <see cref="MapObjectRevealer"/> 訂閱，讓 appearFlag 對上此旗標的地上物中途現身。
    /// 傳入字串＝原始旗標 key（與 fireOnFlag / 地上物 appearFlag 存的裸名字一致）。
    /// </summary>
    public static event System.Action<string> OnFlagFirstSet;

    // 旗標成立就自動觸發：掃目前地圖裡 fireOnFlag 對上此旗標、且未停用的 trigger，延一幀 Activate（避免在 SetFlag 當下重入）。
    // 與 onEnter（進場自動）同一類「自動鏈起點」，只是改由旗標驅動。典型：boss 死亡 deathFlag → clearLevel(fireOnFlag=該旗標) 自動過關。
    static void AutoFireOnFlag(string flagKey)
    {
        if (_map?.TriggerLayer?.regions == null || string.IsNullOrEmpty(flagKey)) return;
        string want = flagKey.Trim();
        foreach (var r in _map.TriggerLayer.regions)
        {
            if (r == null) continue;
            string fof = r.GetString(KeyFireOnFlag);
            if (string.IsNullOrEmpty(fof) || fof.Trim() != want) continue;
            if (IsDisabled(r)) continue;
            string key = !string.IsNullOrEmpty(r.name) ? r.name : r.id;
            TriggerChainRunner.NextFrame(() => Activate(key));
        }
    }

    /// <summary>
    /// 把旗標「取消成立」（三種範圍都支援，與 <see cref="SetFlag"/> 對稱）。
    /// 給「可切換的開關」用（開關 trigger：按一次開、再按一次關）——一般劇情流程仍是只寫不清。
    /// ⚠ 不會觸發 <see cref="OnFlagFirstSet"/>／fireOnFlag（那是「首次成立」專用）；
    ///   之後再 SetFlag 一次會被視為「又一次首次成立」而重跑 fireOnFlag，所以**別對接了 fireOnFlag 的旗標用它**。
    /// </summary>
    public static void ClearFlag(string key)
    {
        if (string.IsNullOrEmpty(key)) return;
        var (scope, name) = Resolve(key);
        if (scope == FlagScope.Level) { _levelFlags.Remove(name); return; }   // 關卡單次：只在記憶體
        var sm = SaveManager.Instance;
        if (sm != null)
        {
            // SaveManager 的旗標是「值 == 1 才算成立」，所以寫 "0" 就是取消（不留孤兒 key 的差異可忽略）。
            if (scope == FlagScope.Life) sm.SetLifetimeFlag(name, "0"); else sm.SetFlag(name, "0");
        }
        else _memFlags[key] = "0";
    }

    /// <summary>清掉所有「關卡單次」旗標。由 MapManager 在進入新 module（換關卡）時呼叫——所以每次進關這類旗標重算。</summary>
    public static void ClearLevelFlags()
    {
        _levelFlags.Clear();
        FactionRelations.ResetScenario();
        CompanionService.DismissAll();       // 劇本同伴＝這一趟關卡：不收的話它會以 PlayerAlly 身分跟到廣場   // 三方陣營劇本狀態（開戰/結盟）＝關卡單次：跟關卡單次旗標同一個時機清
    }

    // ───────────────────────── 內部 ─────────────────────────

    static TriggerRegion Find(string nameOrId)
    {
        if (_map?.TriggerLayer?.regions == null) return null;
        foreach (var r in _map.TriggerLayer.regions)          // 名稱優先（編輯器好讀）；同名取第一個
            if (r.name == nameOrId) return r;
        foreach (var r in _map.TriggerLayer.regions)
            if (r.id == nameOrId) return r;
        return null;
    }

    static bool IsDramaType(TriggerRegion r) => r.typeId == "drama";

    // teleport 的 linkedFx：停用時隱藏綁定的場景特效（綠幕）、解鎖時顯示。
    static void ApplyLinkedFx(TriggerRegion r, bool visible)
    {
        string fxId = r.GetString(KeyLinkedFx);
        if (string.IsNullOrEmpty(fxId) || _fxById == null) return;
        if (_fxById.TryGetValue(fxId.Trim(), out var go) && go != null) go.SetActive(visible);
        else Debug.LogWarning($"[TriggerChain] 「{r.name}」linkedFx=「{fxId}」在本地圖找不到場景特效。");
    }

    // 傳送點「整體視覺」顯示/隱藏：linkedFx 綠幕 ＋ 傳送點內建外型 marker（showMarker）兩條都套，
    // 確保 togglePortal/解鎖/初始停用時「看起來真的消失/出現」，不是只擋踩踏、圖還留著。
    static void ApplyTeleportVisual(TriggerRegion r, bool visible)
    {
        ApplyLinkedFx(r, visible);
        if (_teleportMarkerById != null && !string.IsNullOrEmpty(r.id)
            && _teleportMarkerById.TryGetValue(r.id, out var marker) && marker != null)
            marker.SetActive(visible);
    }
}
