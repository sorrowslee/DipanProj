using UnityEngine;
using Dipan.Inventory;
using Dipan.Save;
using Dipan.Localization;

namespace Dipan.Gacha
{
    /// <summary>
    /// 血統的執行期系統：把「本世血統」套到玩家身上，並處理喝血統藥劑（含系列起始與逐階進階）。
    ///
    /// 規則（拍板的設計，見 readme/BLOODLINE.md）：
    ///   1. 血統分「系列」，一個系列有三階（例：殭屍系列＝遊屍 → 毛殭 → 旱魃）。系列與階段的對應在
    ///      <see cref="BloodlineSeriesTable"/>（表A）；每一階長什麼樣、數值多少在 <see cref="BloodlineTable"/>（表B）。
    ///   2. **系列起始藥劑**（ItemTable 的 BloodlineID 指到某系列第一階）：本世只能喝一次，
    ///      喝完就鎖死系列，不能再改吃別的系列。
    ///   3. **血統進階藥劑**（ItemTable 的 BloodlineUpgrade = 目標階數）：**全系列通用**，
    ///      沿著目前系列往上走一階。必須逐階——第 1 階的人不能直接喝高階藥劑。
    ///   4. **輪迴後回到人類**。血統藥劑本身是道具，可以被輪迴帶物選中留到下一世再喝——
    ///      所以「本世血統」刻意存在 progress.flags（周目層），ReincarnateInPlace 換掉整個 progress
    ///      時自動失效，不需要任何額外的重置程式碼。
    ///
    /// ⚠ **血統目前不改變任何遊戲數值**。表B 的五個屬性（行走速度/力量/敏捷/魔力/體力）
    ///   只是概念值、沒有任何一處會讀。換血統在體感上只有外型與立繪會變，這是預期行為。
    ///   （舊版這裡會套 MaxHpAdd / MoveSpeedMul / 傷害加成，那是屬性系統還沒有時的權宜做法，
    ///     已於 2026-08-18 拿掉，避免之後與真正的屬性系統打架。）
    ///
    /// 生命週期：常駐單例、自動生成、零接線（同 UIBootstrap / VfxManager 的風格）。
    /// 每幀比對「存檔裡的血統」與「已套用的血統」，不一致才動作——所以不管存檔載入、換圖、
    /// 玩家物件重建的順序如何，最後都會收斂到正確狀態。
    /// </summary>
    public class BloodlineSystem : MonoBehaviour
    {
        static BloodlineSystem _instance;

        /// <summary>進 Play 時歸零（Domain Reload 已關）。由 PlayModeStaticReset 呼叫。</summary>
        public static void ResetForPlayMode() { _instance = null; _dreamOverrideId = 0; _cheatOverrideId = 0; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (_instance != null) return;
            var go = new GameObject("[BloodlineSystem]");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<BloodlineSystem>();
        }

        // ── 已套用的狀態（跟玩家物件綁；玩家換了就重來）──
        PlayerController _pc;
        int _appliedId = -1;

        /// <summary>
        /// 變身表演進行中（世界演出 ＋ 立繪揭示面板，兩段合起來算一段）。
        /// 表演期間停止收斂——不然 Update 會搶在煙霧散開前就把外型換掉，
        /// 玩家會先看到新造型再看到煙霧。
        /// </summary>
        bool _transforming;
        float _transformStartedAt;

        /// <summary>
        /// 表演開始前，底部血球 HUD（<c>BottomHudPanel</c>）是不是開著的——表演收尾要照這個還原。
        ///
        /// ⚠ 為什麼需要這個旗標：<c>BloodlineTransformFxRunner</c> 開場會 <c>UIManager.CloseAll()</c>
        /// （目的是把背包那類會蓋住演出的視窗關掉），但 <c>CloseAll</c> 是**遍歷全部面板、不分層**，
        /// 所以 HUD 層的血球條會被一起關掉。而全專案只有兩個地方會把它開起來——
        /// <c>PlayerController.Start()</c>（只在玩家初次生成那一幀）與 <c>MapManager.PlaceAndSetup()</c>（換圖時）——
        /// 喝藥變身既不重生也不換圖，兩條路都不會跑到 ⇒ **血條就此永久消失，直到玩家換一張圖才回來**。
        /// 症狀是「變身完血球不見了、之後也不再出現」，而且因為換圖會自己修好，看起來時好時壞、極難反推。
        /// 劇情演出（<c>CutsceneDirector</c>）踩過一模一樣的坑，用的也是「記下來、收尾開回去」這個做法。
        /// </summary>
        bool _hudWasOpen;

        /// <summary>
        /// 表演期間掛在 UIManager 的具名 external hold。
        ///
        /// ⚠ <b>為什麼要一個「橫跨兩段」的鎖，而不是讓兩段各自鎖自己。</b>
        /// 世界演出（<c>BloodlineTransformFxRunner</c>）和立繪面板（<c>BloodlineIntroPanel</c>）
        /// 是接力的：前者 finally 先 <c>ReleaseHold()</c> 再回呼，後者要延一幀才開得起來
        /// （避免 OnClose 重入，見 PROBLEMS D8）。中間那一兩幀若沒有人壓著，
        /// <c>timeScale</c> 會彈回 1、玩家可動、怪物動一下——會看得出來卡一格。
        /// 所以這裡從喝下去的那一刻壓到面板關閉為止，全程不放手。
        ///
        /// ⚠ 一定要用**具名**版：玩家若在這段期間死掉，死亡流程也會掛 hold，
        /// 共用預設持有者的話兩邊會互相清掉對方的鎖（見 PROBLEMS D13）。
        /// </summary>
        const string PerformanceHoldOwner = "BloodlinePerformance";

        /// <summary>
        /// 變身表演的保險絲（秒）。超過就強制解除，避免特效寫錯時血統永遠套不上去、
        /// 或是 hold 沒放導致玩家整場不能動。
        /// 30 秒＝「正常世界演出約 6 秒 ＋ 立繪面板約 4 秒 ＋ 最壞情況（倒下/爬起各逾時 6 秒）」再留餘裕。
        /// 調節奏時不用跟著動，但如果之後把整段加長到 25 秒以上，這裡要一起調大。
        /// </summary>
        const float TransformTimeout = 30f;

        /// <summary>
        /// 變身表演進行中（世界演出或立繪面板任一段）。給「會暫停遊戲的東西」查詢用——
        /// 目前是 <c>StorageBagCoordinator</c> 的背包/倉庫/鍛造熱鍵：那三個面板都會蓋在表演上面。
        /// </summary>
        public static bool IsPerforming
            => (_instance != null && _instance._transforming)
            || BloodlineTransformFxRunner.IsPlaying
            || Dipan.UI.BloodlineIntroPanel.IsShowing;

        void Awake()
        {
            if (_instance != null && _instance != this) { Destroy(gameObject); return; }
            _instance = this;
            DontDestroyOnLoad(gameObject);
        }

        void Update()
        {
            if (_transforming)
            {
                // 保險絲：表演應該自己走到 FinishPerformance。萬一哪一段漏叫回呼（或中途換場景被打斷），
                // 這裡強制解除，否則血統會永遠停在舊外型、而且 external hold 不會放
                // ＝玩家整場不能動，完全沒有錯誤訊息。
                if (Time.unscaledTime - _transformStartedAt <= TransformTimeout) return;
                Debug.LogWarning("[BloodlineSystem] 變身表演超過 " + TransformTimeout +
                                 " 秒沒有結束，強制解除。檢查 BloodlineTransformFx.Play 的 onFinished " +
                                 "與 BloodlineIntroPanel.Show 的 onFinished 是否都有被呼叫。");
                FinishPerformance();
            }

            // 玩家還沒生出來（載入中、標題畫面）→ 等。
            if (_pc == null)
            {
                var go = GameObject.FindGameObjectWithTag("Player");
                if (go == null) return;
                _pc = go.GetComponent<PlayerController>();
                if (_pc == null) return;
                _appliedId = -1;              // 新的玩家物件 → 重新套一次
            }

            int want = CurrentBloodlineId;
            if (want == _appliedId) return;
            ApplyTo(_pc, want);
        }

        // ───────────────────────── 夢境覆寫（新手夢境教學專用）─────────────────────────

        static int _dreamOverrideId;

        /// <summary>
        /// 目前的「夢境血統」覆寫 id（0 = 沒有覆寫）。見 <see cref="SetDreamOverride"/>。
        /// </summary>
        public static int DreamOverrideId => _dreamOverrideId;

        /// <summary>
        /// 新手夢境教學用：把「本世血統」**暫時**當成某個血統，**完全不寫存檔**。
        ///
        /// 為什麼需要它：本系統是收斂式的（<see cref="Update"/> 每幀比對存檔血統與已套用的外觀），
        /// 所以直接呼叫 <c>PlayerController.SetBloodline</c> 會在下一幀被打回去。覆寫這一層之後，
        /// 外型／體型／走速／神格特效與「血統偵測條件」（<c>AppearCondition</c> 讀
        /// <see cref="CurrentBloodlineId"/>）全部會跟著夢裡的血統走。
        ///
        /// 刻意**不經存檔**：夢是上一輪的記憶，玩家醒來必須是人類；而且
        /// <see cref="IsFixedThisCycle"/> 讀的是 <see cref="StoredBloodlineId"/>、不吃這層覆寫，
        /// 所以「本世是否已選定系列」不會被夢境誤觸（喝藥劑的規則完全不受影響）。
        ///
        /// ⚠ 離開夢境一定要呼叫 <see cref="ClearDreamOverride"/>，否則玩家醒來還是三階外貌。
        /// <see cref="Dipan.Flow.DreamTutorialFlow"/> 已經備有「離開夢境地圖就自動清」的保險。
        /// </summary>
        public static void SetDreamOverride(int bloodlineId)
        {
            if (BloodlineTable.Get(bloodlineId) == null)
            {
                Debug.LogWarning($"[BloodlineSystem] 夢境覆寫的血統 id {bloodlineId} 在表B 找不到，忽略。");
                return;
            }
            _dreamOverrideId = bloodlineId;
            Debug.Log($"[BloodlineSystem] 夢境覆寫 → {BloodlineTable.NameOf(bloodlineId)}（id {bloodlineId}，不寫存檔）。");
        }

        /// <summary>解除夢境覆寫，回到存檔記著的本世血統（通常＝人類）。沒有覆寫時無事。</summary>
        public static void ClearDreamOverride()
        {
            if (_dreamOverrideId == 0) return;
            Debug.Log("[BloodlineSystem] 夢境覆寫解除 → 回到存檔的本世血統。");
            _dreamOverrideId = 0;
        }

        // ───────────────────────── 作弊覆寫（作弊面板「血統」分頁專用）─────────────────────────

        static int _cheatOverrideId;

        /// <summary>目前的作弊變身血統 id（0 = 沒有作弊變身）。見 <see cref="SetCheatOverride"/>。</summary>
        public static int CheatOverrideId => _cheatOverrideId;

        /// <summary>
        /// 作弊面板的「變身」（2026-12-08，作者：測血統不想每次等變身演出＋立繪面板、測完還得重開編輯器）：
        /// 把外觀**直接**換成任一血統，**無視血統規則、不播演出、完全不寫存檔**。
        ///
        /// 跟 <see cref="SetDreamOverride"/> 同一種做法（收斂式系統上再疊一層覆寫），而且**優先序最高**
        /// （作弊 ＞ 夢境 ＞ 存檔）：外型／體型／走速／攻擊倍率／出手幀／神格特效，以及讀
        /// <see cref="CurrentBloodlineId"/> 的血統自帶效果（狀態效果、被動武器）與出現條件，全部跟著作弊血統走。
        ///
        /// 「喝藥劑的規則」刻意**不吃這層**：<see cref="Plan"/> 用 <see cref="RuleBloodlineId"/> 判斷，
        /// 所以作弊變身不會讓玩家「已定型」，也不會讓進階藥劑沿著作弊血統的系列走。
        /// 真的喝下血統藥劑時，<see cref="TryDrink"/> 會順手解除作弊變身（不然下一幀又被打回作弊外型）。
        ///
        /// 生命週期：static，換圖、死亡回廣場都保留；重新進 Play（<see cref="ResetForPlayMode"/>）就沒了。
        /// </summary>
        public static bool SetCheatOverride(int bloodlineId)
        {
            if (BloodlineTable.Get(bloodlineId) == null)
            {
                Debug.LogWarning($"[BloodlineSystem] 作弊變身的血統 id {bloodlineId} 在表B 找不到，忽略。");
                return false;
            }
            _cheatOverrideId = bloodlineId;
            Debug.Log($"[BloodlineSystem] 作弊變身 → {BloodlineTable.NameOf(bloodlineId)}（id {bloodlineId}，不寫存檔、不播演出）。");
            return true;
        }

        /// <summary>解除作弊變身，回到夢境覆寫／存檔記著的本世血統。沒有作弊變身時無事。</summary>
        public static void ClearCheatOverride()
        {
            if (_cheatOverrideId == 0) return;
            Debug.Log("[BloodlineSystem] 作弊變身解除 → 回到本世血統。");
            _cheatOverrideId = 0;
        }

        // ───────────────────────── 對外查詢 ─────────────────────────

        /// <summary>
        /// 存檔旗標裡記著的血統 Id（沒喝過 = 0）。**不驗證它在不在表B**，只有內部用。
        /// </summary>
        static int StoredBloodlineId
        {
            get
            {
                var sm = SaveManager.Instance;
                string v = sm != null ? sm.GetFlagValue(GachaConstants.BloodlineFlagKey) : null;
                if (!string.IsNullOrEmpty(v) && int.TryParse(v, out int id) && id > 0) return id;
                return 0;
            }
        }

        /// <summary>
        /// 本世血統 Id（沒喝過任何藥劑 = 人類）。存在周目旗標，輪迴自動失效。
        ///
        /// ⚠ 存的 Id 在表B 找不到時**當成人類**。這是給舊存檔的救生艇：
        /// 血統表刪過列（2026-08-18 移除了野魂/幽靈），舊角色身上還記著已經不存在的 Id，
        /// 若照實回報會變成「已定型成一個不存在的血統」——起始藥劑喝不了（說你已定為「人類」，自相矛盾）、
        /// 進階藥劑也喝不了（找不到所屬系列），本世血統徹底卡死只能靠輪迴。
        /// 當成未定型就能重新選一次。
        ///
        /// 表還沒載好時 Get 也會回 null → 暫時回報人類，等表載好下一幀自然收斂（Update 是收斂式的）。
        /// 這段期間也喝不了藥（Plan 一樣查得到 null 會擋下），所以不會有「趁表沒載好偷喝第二瓶」的漏洞。
        /// </summary>
        public static int CurrentBloodlineId
        {
            get
            {
                // 作弊變身：優先序最高，完全不進存檔（見 SetCheatOverride）。
                if (_cheatOverrideId > 0 && BloodlineTable.Get(_cheatOverrideId) != null) return _cheatOverrideId;
                return RuleBloodlineId;
            }
        }

        /// <summary>
        /// 「喝藥劑規則」看到的本世血統＝<see cref="CurrentBloodlineId"/> 扣掉作弊變身那一層（夢境覆寫照舊算）。
        /// <see cref="Plan"/> 一律用它，作弊變身才不會影響「能不能喝、會變成什麼」。
        /// 也是作弊面板「還原」之後會回到的血統（面板狀態列顯示用）。
        /// </summary>
        public static int RuleBloodlineId
        {
            get
            {
                // 新手夢境教學：夢裡的血統覆寫在最前面，且完全不進存檔（見 SetDreamOverride）。
                if (_dreamOverrideId > 0 && BloodlineTable.Get(_dreamOverrideId) != null) return _dreamOverrideId;

                int id = StoredBloodlineId;
                if (id > 0 && BloodlineTable.Get(id) != null) return id;
                return BloodlineTable.HumanId;
            }
        }

        /// <summary>
        /// 本世是否已經選定系列（喝過系列起始藥劑了）。選定後不能再吃別的系列。
        /// 判斷與 <see cref="CurrentBloodlineId"/> 一致：存的 Id 在表B 找不到 = 未定型（見上面的理由）。
        /// </summary>
        public static bool IsFixedThisCycle
        {
            get
            {
                int id = StoredBloodlineId;
                return id > 0 && BloodlineTable.Get(id) != null;
            }
        }

        /// <summary>本世血統的名字（給 UI 顯示）。</summary>
        public static string CurrentDisplayName => BloodlineTable.NameOf(CurrentBloodlineId);

        /// <summary>本世血統所屬的系列；還是人類（或表A 沒登記）時回 null。</summary>
        public static BloodlineSeriesDef CurrentSeries
        {
            get
            {
                BloodlineSeriesTable.TryLocate(CurrentBloodlineId, out var s, out _);
                return s;
            }
        }

        /// <summary>本世血統在系列裡的第幾階（1-based）；還是人類時回 0。</summary>
        public static int CurrentStage
        {
            get
            {
                BloodlineSeriesTable.TryLocate(CurrentBloodlineId, out _, out int stage);
                return stage;
            }
        }

        // ───────────────────────── 喝藥：規劃 ─────────────────────────

        /// <summary>
        /// 「喝這瓶藥會發生什麼事」的規劃結果。
        /// UI 端拿它做三件事：擋下不能喝的（顯示 <see cref="Reason"/>）、
        /// 顯示確認視窗文案（<see cref="ConfirmText"/>）。
        /// （<see cref="DoneText"/> 目前**沒有人顯示**——成功的說明交給立繪揭示面板，見 <see cref="TryDrink"/>。）
        /// </summary>
        public struct DrinkPlan
        {
            public bool Ok;
            public string Reason;        // Ok=false 時的說明（直接拿去 Toast）
            public string ConfirmText;   // 確認視窗文案
            public string DoneText;      // 成功後的說明。⚠ 目前沒有人顯示它（成功不跳 Toast，見 TryDrink）
            public int TargetBloodlineId;
        }

        // 多語系 id（2001–2099 = 血統系統）。用 Txt() 帶 fallback，語言表還沒補也不會變成 [lang:xxxx]。
        const int TxtNotBloodline = 2001;
        const int TxtAlreadyFixed = 2002;
        const int TxtNotInTable = 2003;
        const int TxtNoneInBag = 2004;
        const int TxtNoCharacter = 2005;
        const int TxtNotAwakened = 2006;
        const int TxtNoSeries = 2007;
        const int TxtNotMature = 2008;
        const int TxtAlreadyBeyond = 2009;
        const int TxtAtPeak = 2010;
        const int TxtConfirmStarter = 2011;
        const int TxtConfirmUpgrade = 2012;
        const int TxtDoneStarter = 2013;
        const int TxtDoneUpgrade = 2014;
        const int TxtCannotDrink = 2015;

        static string Txt(int id, string fallback)
        {
            string s = null;
            try { s = Language.GetText(id); } catch { }
            if (string.IsNullOrEmpty(s) || s.StartsWith("[")) return fallback;
            return s;
        }

        /// <summary>
        /// 規劃「喝下這個道具」會發生什麼，但**不改變任何狀態**。
        /// UI 在右鍵當下就呼叫它——不能喝的直接說明理由，不要讓玩家按完確認才發現沒反應。
        /// </summary>
        public static DrinkPlan Plan(int itemId)
        {
            var plan = new DrinkPlan { Ok = false };

            var inv = InventorySystem.Instance;
            var data = inv != null ? inv.GetData(itemId) : null;
            if (data == null || !data.IsBloodline)
            {
                plan.Reason = Txt(TxtNotBloodline, "這不是血統藥劑");
                return plan;
            }
            if (inv.CountOf(itemId) <= 0)
            {
                plan.Reason = Txt(TxtNoneInBag, "背包裡沒有這瓶藥劑");
                return plan;
            }

            // ⚠ 一定要先確認「寫得進存檔」才讓玩家喝。
            // SaveManager.SetFlag 在沒有 active character 時是直接 return 的（不是丟例外），
            // 所以「有 SaveManager 但還沒載入角色」時若照喝，會變成：藥劑消失 → 效果套上去 →
            // 下一幀 Update 讀回存檔發現還是人類 → 立刻還原。玩家看到「喝了、閃一下、變回去、藥沒了」。
            var sm = SaveManager.Instance;
            if (sm == null || !sm.HasActiveCharacter)
            {
                plan.Reason = Txt(TxtNoCharacter, "還沒載入角色，現在不能喝");
                return plan;
            }

            return data.IsBloodlineUpgrade ? PlanUpgrade(data) : PlanStarter(data);
        }

        /// <summary>系列起始藥劑：本世還沒定型才能喝。</summary>
        static DrinkPlan PlanStarter(ItemData data)
        {
            var plan = new DrinkPlan { Ok = false };

            var def = BloodlineTable.Get(data.BloodlineID);
            if (def == null)
            {
                plan.Reason = Txt(TxtNotInTable, "這瓶藥劑的血統在血統表找不到");
                Debug.LogWarning($"[BloodlineSystem] 道具 {data.ID}「{data.Name}」的 BloodlineID={data.BloodlineID} " +
                                 "在 BloodlineTable.csv 找不到。");
                return plan;
            }
            if (IsFixedThisCycle)
            {
                plan.Reason = string.Format(Txt(TxtAlreadyFixed, "你的血脈已定為「{0}」，這一世不能再改變"),
                                            BloodlineTable.NameOf(RuleBloodlineId));
                return plan;
            }

            plan.Ok = true;
            plan.TargetBloodlineId = def.Id;
            plan.ConfirmText = string.Format(
                Txt(TxtConfirmStarter, "喝下「{0}」？\n血統一世只能決定一次，喝下去就不能反悔。"), data.Name);
            plan.DoneText = string.Format(Txt(TxtDoneStarter, "血脈已定：{0}"), def.DisplayName);
            return plan;
        }

        /// <summary>
        /// 進階藥劑：全系列通用，只認「目標階數」。必須逐階，且不能倒退。
        /// </summary>
        static DrinkPlan PlanUpgrade(ItemData data)
        {
            var plan = new DrinkPlan { Ok = false };
            int targetStage = data.BloodlineUpgrade;

            if (!IsFixedThisCycle)
            {
                plan.Reason = Txt(TxtNotAwakened, "你尚未覺醒任何血脈，無法進階");
                return plan;
            }

            int currentId = RuleBloodlineId;   // 不吃作弊變身（見 SetCheatOverride）
            if (!BloodlineSeriesTable.TryLocate(currentId, out var series, out int currentStage))
            {
                // 已定型、但目前的血統不隸屬任何系列（表A 沒登記）→ 資料問題，不是玩家的錯，說清楚。
                plan.Reason = Txt(TxtNoSeries, "你的血脈不屬於任何系列，無法進階");
                Debug.LogWarning($"[BloodlineSystem] 血統 id {currentId} 在 BloodlineSeriesTable.csv 找不到所屬系列，" +
                                 "進階被擋下。請確認表A 有登記它。");
                return plan;
            }

            if (currentStage >= series.StageCount)
            {
                plan.Reason = Txt(TxtAtPeak, "你的血脈已至頂點");
                return plan;
            }
            if (targetStage <= currentStage)
            {
                plan.Reason = Txt(TxtAlreadyBeyond, "你的血脈已在此之上");
                return plan;
            }
            if (targetStage > currentStage + 1)
            {
                // 逐階規則：第 1 階不能直接喝高階藥劑。
                // ⚠ 不准說出下一階的名字（2026-12-17 作者：下一階要喝下去變身才揭露，燃燈記憶也照這條）。
                plan.Reason = Txt(TxtNotMature, "血脈尚未成熟，需先進階到下一階");
                return plan;
            }

            int nextId = series.IdOfStage(targetStage);
            var nextDef = BloodlineTable.Get(nextId);
            if (nextId <= 0 || nextDef == null)
            {
                plan.Reason = Txt(TxtNotInTable, "這瓶藥劑的血統在血統表找不到");
                Debug.LogWarning($"[BloodlineSystem] 系列「{series.DisplayName}」第 {targetStage} 階的血統 id={nextId} " +
                                 "在 BloodlineTable.csv 找不到。");
                return plan;
            }

            plan.Ok = true;
            plan.TargetBloodlineId = nextId;
            // ⚠ 確認視窗只說「進階到下一階」，不准說出下一階的名字（2026-12-17 作者：喝下去變身才揭露）。
            plan.ConfirmText = string.Format(
                Txt(TxtConfirmUpgrade, "喝下「{0}」？\n你的血脈「{1}」將進階到下一階，無法還原。"),
                data.Name, BloodlineTable.NameOf(currentId));
            plan.DoneText = string.Format(Txt(TxtDoneUpgrade, "血脈進化：{0}"), nextDef.DisplayName);
            return plan;
        }

        // ───────────────────────── 喝藥：執行 ─────────────────────────

        /// <summary>
        /// 真的喝下去。成功回 true。
        ///
        /// <paramref name="message"/> **只有失敗才填**（擋下的理由），成功時是空字串——
        /// 照 <c>ItemUse</c> 的約定「message 為空 ＝ 這次使用不需要對玩家說話」。
        ///
        /// ⚠ **成功時刻意不跳 Toast**（2026-09-10 作者要求移除「血脈已定：xxx」）：
        /// 喝完緊接著就是變身演出 ＋ 立繪揭示面板，那個面板整整四秒都在講「你變成什麼了」，
        /// 再跳一則 Toast 是重複，而且會壓在演出上面。<see cref="DrinkPlan.DoneText"/> 仍然算出來，
        /// 只是目前沒有人顯示它——要恢復的話在呼叫端 Toast 它即可。
        ///
        /// 失敗的訊息**一定要留**：「不能喝的時候要在按鍵當下就擋下並說明理由」是明確要求的體驗。
        ///
        /// 內部會重新 <see cref="Plan"/> 一次（確認視窗開著的期間狀態可能變了），
        /// 所以真正發生的事情可能和 UI 幾秒前算出來的不一樣。
        /// </summary>
        public static bool TryDrink(int itemId, out string message)
        {
            var plan = Plan(itemId);
            if (!plan.Ok)
            {
                message = plan.Reason ?? Txt(TxtCannotDrink, "無法飲用");
                return false;
            }

            // 成功不說話：後面的立繪揭示面板會交代得更清楚（見上方註解）。
            message = string.Empty;

            var inv = InventorySystem.Instance;
            var sm = SaveManager.Instance;

            int fromId = CurrentBloodlineId;
            int toId = plan.TargetBloodlineId;

            sm.SetFlag(GachaConstants.BloodlineFlagKey, toId.ToString());
            inv.RemoveItem(itemId, 1);

            // 燃燈記憶（帳號層）：喝藥變身成功＝這一階正式「見過」了。只有這裡會寫，作弊變身／夢境覆寫不算。
            Dipan.Progress.BloodlineMemoryRecords.RecordBloodline(toId);

            // 作弊變身中真的喝了藥：解除作弊，否則下一幀收斂又會把外型打回作弊血統。
            // fromId 刻意在解除前取（＝畫面上正頂著的外型），變身演出才會從看得到的那個外型開始。
            ClearCheatOverride();

            // 立刻套用（不等 Update 那一幀，讓喝下去的回饋是即時的）。
            // 走 PlayTransform 是為了讓「閃電＋煙霧」之後能夾在中間換裝——現在是空實作，等同瞬間換。
            if (_instance != null) _instance.PlayTransform(fromId, toId);

            Debug.Log($"[BloodlineSystem] 血統變更：{BloodlineTable.NameOf(fromId)} → {BloodlineTable.NameOf(toId)}（id {toId}）");
            return true;
        }

        // ───────────────────────── 套用 ─────────────────────────

        /// <summary>
        /// 喝藥造成的血統變更：完整的兩段表演。
        ///   ① 世界演出（<c>BloodlineTransformFxRunner</c>）：倒下 → 天雷 → 煙霧裡換外型 → 爬起。
        ///   ② 立繪揭示（<c>BloodlineIntroPanel</c>）：舊立繪斑駁剝落 → 新立繪浮現 ＋ 血統名。
        /// 兩段之間由 <see cref="PerformanceHoldOwner"/> 這個 hold 接住，中間不會有一幀鬆手。
        /// </summary>
        void PlayTransform(int fromId, int toId)
        {
            if (_pc == null)
            {
                // 玩家還沒生出來（理論上喝不到藥，但保險）：不演出，讓 Update 之後自己收斂。
                _appliedId = -1;
                return;
            }

            // 表演中不再起第二段（理論上進不來：表演期間遊戲暫停、面板全關、操作鎖住）。
            // 真的重入的話兩個 runner 會互搶 PlayerAnimator 的表演回呼與 static 的 IsPlaying，
            // 症狀是角色卡在趴姿、鎖不解。旗標已經寫進存檔了，交給 Update 收斂即可。
            if (_transforming)
            {
                Debug.LogWarning("[BloodlineSystem] 變身表演還沒結束又收到一次變更，略過演出直接收斂。");
                _appliedId = -1;
                return;
            }

            _transforming = true;
            _transformStartedAt = Time.unscaledTime;

            // 從這一刻壓到立繪面板關掉為止。世界演出與面板各自也會鎖自己那一段，
            // 這一層是為了接住兩段之間的縫（見 PerformanceHoldOwner 的說明）。
            var ui = Dipan.UI.UIManager.Instance;
            // ⚠ 一定要在 BloodlineTransformFx.Play 之前問——演出開場的 CloseAll() 會把 HUD 一起關掉，
            //   之後再問就永遠是 false，收尾也就不會還原（見 _hudWasOpen 的說明）。
            _hudWasOpen = ui != null && ui.IsOpen<Dipan.UI.BottomHudPanel>();
            if (ui != null) ui.SetExternalHold(PerformanceHoldOwner, true, true);

            var fromDef = BloodlineTable.Get(fromId);
            var toDef = BloodlineTable.Get(toId);

            // 趁倒地演出那 2.5 秒把新外型與立繪預熱掉，換外型那一幀才不會整個停住（PROBLEMS E47）。
            StartCoroutine(PrewarmTransform(fromDef, toDef));

            BloodlineTransformFx.Play(
                _pc, fromDef, toDef,
                onSwap: () => ApplyTo(_pc, toId),
                onFinished: () => ShowIntro(fromDef, toDef, toId));
        }

        /// <summary>
        /// 變身前的分幀預熱（2026-11-09，PROBLEMS E47）：① 新血統的序列圖（讀檔＋解碼＋統計，見
        /// <see cref="PlayerSpriteLibrary.PrewarmRoutine"/>）——換外型（onSwap，約 2.58 秒）用；
        /// ② 揭示面板的新舊兩張 normal 立繪（1024×1536 解碼＋掃內容框）——演出結束開面板用。
        /// 全程 yield return null（不吃 timeScale，演出中遊戲是暫停的照樣跑）。沒趕上的部分到時候照舊同步做，不會出錯。
        /// </summary>
        System.Collections.IEnumerator PrewarmTransform(BloodlineDef fromDef, BloodlineDef toDef)
        {
            yield return null;   // 讓演出第一幀（關面板、倒地起手）先跑
            if (toDef != null && !string.IsNullOrEmpty(toDef.SpriteFolder))
            {
                // 目標高度＝SetBloodline 傳給 PlayerAnimator.Setup 的 ScaledCharacterHeight（＝CharacterWorldHeight × 新體型），
                // 必須一致，預熱建的 Sprite 才會被命中。
                float scale = toDef.BodyScale > 0.01f ? toDef.BodyScale : 1f;
                float targetH = _pc != null ? _pc.CharacterWorldHeight * scale : 0f;
                yield return PlayerSpriteLibrary.Instance.PrewarmRoutine(toDef.SpriteFolder, targetH, scale);
            }

            var db = Dipan.Drama.DramaTalkDatabase.Instance;
            if (db == null) yield break;
            string toBlood = toDef != null && !string.IsNullOrEmpty(toDef.SpriteFolder) ? toDef.SpriteFolder.Trim() : "Base";
            string fromBlood = fromDef != null && !string.IsNullOrEmpty(fromDef.SpriteFolder) ? fromDef.SpriteFolder.Trim() : "Base";
            db.ResolveIntroPortrait(toBlood);   // 跟 BloodlineIntroPanel 同一支（有 intro.png 用 intro）
            yield return null;
            db.ResolveIntroPortrait(fromBlood);
        }

        /// <summary>世界演出結束 → 開立繪揭示面板。面板收掉才真正還玩家自由。</summary>
        void ShowIntro(BloodlineDef fromDef, BloodlineDef toDef, int toId)
        {
            // 玩家死了／不見了就別演立繪了：死亡流程接著要開結算畫面，兩個模態面板疊在一起會打架。
            // （現在整段是暫停播的，演出中被打死幾乎不可能，但換場景/例外仍會走到這裡。）
            if (_pc == null || _pc.IsDead) { FinishPerformance(); return; }

            Dipan.UI.BloodlineIntroPanel.Show(
                fromDef != null ? fromDef.SpriteFolder : null,
                toDef != null ? toDef.SpriteFolder : null,
                BloodlineTable.NameOf(toId),
                FinishPerformance);
        }

        /// <summary>
        /// 整段表演結束：解除收斂鎖與 external hold。
        /// **可以重複呼叫**（正常路徑走一次、保險絲可能再走一次），第二次以後什麼都不做。
        /// </summary>
        void FinishPerformance()
        {
            if (!_transforming) return;
            _transforming = false;
            var ui = Dipan.UI.UIManager.Instance;
            if (ui != null) ui.SetExternalHold(PerformanceHoldOwner, false, false);
            RestoreHud(ui);
        }

        /// <summary>
        /// 把表演開場被 <c>CloseAll()</c> 連帶關掉的底部血球 HUD 開回來（只在它本來就開著時）。
        ///
        /// 放在 <see cref="FinishPerformance"/> 而不是 <c>BloodlineTransformFxRunner</c> 的 finally，
        /// 是因為這裡是「世界演出 ＋ 立繪揭示」兩段的**唯一共同出口**：正常結束、玩家中途死掉、
        /// 保險絲逾時、OnDestroy 被外力銷毀，全部都會走到，沒有漏網路徑；放在 Fx 那邊只蓋得住前半段。
        ///
        /// ⚠ 守衛跟 <c>PlayerController.Start()</c> 用同一條規則：**開場山道劇情場景(初始森林13/14)不顯示血球**。
        /// 表演中途若換到那種圖（理論上不會，但保險絲與例外路徑會走到這裡），少了守衛就會違反
        /// <c>MapManager.PlaceAndSetup()</c> 那條「劇情場景把 HUD 關起來」的規則、把血球開在劇情畫面上。
        /// </summary>
        void RestoreHud(Dipan.UI.UIManager ui)
        {
            if (!_hudWasOpen) return;
            _hudWasOpen = false;
            if (ui == null) return;
            if (MapManager.Instance != null
                && SaveConstants.IsIntroCutsceneMap(MapManager.Instance.CurrentMapId)) return;
            if (!ui.IsOpen<Dipan.UI.BottomHudPanel>()) ui.Open<Dipan.UI.BottomHudPanel>();
        }

        void OnDestroy()
        {
            // 理論上不會發生（本元件與 UIManager 都是 DontDestroyOnLoad），但萬一被外力銷毀，
            // 沒放的 hold 會讓玩家永遠不能動而且完全沒有錯誤訊息。
            if (_instance == this) FinishPerformance();
        }

        void ApplyTo(PlayerController pc, int bloodlineId)
        {
            if (pc == null) return;

            var def = BloodlineTable.Get(bloodlineId);
            if (def == null)
            {
                // 血統表載不到（provider 沒接好）→ 維持現狀，但不要卡在每幀重試。
                Debug.LogWarning($"[BloodlineSystem] 血統 id {bloodlineId} 在 BloodlineTable 找不到，維持原樣。");
                _appliedId = bloodlineId;
                return;
            }

            // 1) 外型與體型：SpriteFolder 留空就不動外型（避免填了不存在的資料夾害角色只剩影子）。
            //    這一行同時決定對話立繪——DramaTalkDatabase 是拿 pc.Bloodline 去組
            //    Characters/Talk/<血統>/<情緒>，所以序列圖與立繪的資料夾必須同名。
            //    ⚠ 體型倍率也要比對：同一個外型資料夾但 BodyScale 被改過（調表後重新載入）也要重跑 Setup，
            //      只比資料夾名的話改 CSV 不會生效。
            if (!string.IsNullOrEmpty(def.SpriteFolder)
                && (pc.Bloodline != def.SpriteFolder || !Mathf.Approximately(pc.BodyScale, def.BodyScale)))
                pc.SetBloodline(def.SpriteFolder, def.BodyScale);

            // 2) 行走速度：套用表B 的 WalkSpeed（2026-09-09 作者要求接上）。
            //    留空／≤0 ＝不套用、維持 PlayerController 的 Inspector 值，所以不想讓某個血統改速度就把那格清空。
            //    ⚠ 一定要走 SetMoveSpeed()，不能直接寫 pc.MoveSpeed——「正常走＝動畫 1 倍速」的基準有兩份，
            //      只改速度不改基準會讓走路動畫跟著變速，理由寫在 SetMoveSpeed 的註解裡。
            pc.SetMoveSpeed(def.WalkSpeed);

            //    攻擊動畫播放倍率（表B AttackAnimSpeed，留空＝1）。每次套用都寫，所以換回別的血統會自動恢復 1。
            var anim = pc.GetComponent<PlayerAnimator>();
            if (anim != null)
            {
                anim.AttackFpsMul = def.AttackAnimSpeed;
                // 出手幀（表B AttackReleaseFrame）不在這裡寫：PlayerAnimator.Setup 自己依外型資料夾查表
                // （人類 Base 不經過這裡也要吃得到），見 BloodlineTable.AttackReleaseFrameOf。
            }

            //    其餘四個屬性（力量／敏捷／魔力／體力）仍然只存不套用——遊戲裡還沒有對應的東西：
            //    力量沒有攻擊力欄位（傷害在武器表）、敏捷沒有任何對應；魔力／體力若要接到 CombatStats 的
            //    MaxMana／MaxHealth，得先解掉「ReviveFull() 會呼叫 CombatStats.Init() 把上限打回 Inspector 基礎值」
            //    這個坑（舊版血統加 HP 就是死在這，死一次回廣場修正就消失）。等屬性系統一起做。

            // 3) 技能：預留欄位，技能系統還沒做。
            if (def.SkillId > 0)
                Debug.Log($"[BloodlineSystem] 血統「{def.DisplayName}」帶技能 {def.SkillId}，但技能系統尚未實作，先略過。");

            // 4) 神格特效（環繞電光／背後圓盤／移動殘影三層，各自獨立）。
            //    ⚠ 刻意**不在程式裡判斷「是不是第三階」**——誰有特效由血統表決定。
            //      之後想給二階也加一點光、或讓某隻 boss 共用同一套，都只要填表、不必改程式
            //      （專案的「CSV 資料驅動優先」鐵則）。三欄全留空的血統完全不會掛上任何元件。
            ApplyGodhoodFx(pc, def);

            _appliedId = bloodlineId;
        }

        /// <summary>
        /// 套上／撤下神格特效各層。每一層都是「表格留空 ＝ 關掉那一層」，
        /// 所以輪迴回人類、或換到沒填特效的血統時會自動清乾淨，不需要另外寫還原程式碼。
        ///
        /// 元件用 GetComponent + AddComponent 就地掛（同 BlobShadow／YSortByFeet 的慣例）；
        /// 關掉時**只把該層設成 0／null 而不移除元件**，避免調表時反覆 AddComponent／Destroy。
        /// 玩家物件重建（換圖、死亡回廣場）後，外層 Update 的收斂邏輯會重新走一次這裡，
        /// 所以不必為「玩家不見了」寫任何補掛程式碼。
        /// </summary>
        static void ApplyGodhoodFx(PlayerController pc, BloodlineDef def)
        {
            var go = pc.gameObject;

            // ① 環繞電光（VfxTable 那列必須 Loop=1 / Duration=-1）
            var aura = go.GetComponent<BloodlineAura>();
            if (def.AuraVfxId > 0)
            {
                if (aura == null) aura = go.AddComponent<BloodlineAura>();
                aura.SetEffect(def.AuraVfxId);
            }
            else if (aura != null) aura.SetEffect(0);

            // ② 背後圓盤（程序化畫，畫在角色之下）
            var halo = go.GetComponent<BloodlineHalo>();
            if (!string.IsNullOrEmpty(def.HaloStyle))
            {
                if (halo == null) halo = go.AddComponent<BloodlineHalo>();
                halo.SetStyle(def.HaloStyle, def.HaloColor);
            }
            else if (halo != null) halo.SetStyle(null, Color.white);

            // ③ 身體周圍浮空繞行的物件（碎石／骨頭／符咒…）
            var orbit = go.GetComponent<BloodlineOrbit>();
            if (def.OrbitVfxId > 0)
            {
                if (orbit == null) orbit = go.AddComponent<BloodlineOrbit>();
                orbit.SetEffect(def.OrbitVfxId, def.OrbitCount, def.OrbitSize);
            }
            else if (orbit != null) orbit.SetEffect(0);

            // ⑤ 攻擊時才播一次的罩身特效（平常看不到，所以不佔「一個血統一層」的額度）
            var atkFx = go.GetComponent<BloodlineAttackFx>();
            if (def.AttackVfxId > 0)
            {
                if (atkFx == null) atkFx = go.AddComponent<BloodlineAttackFx>();
                atkFx.SetEffect(def.AttackVfxId, def.AttackFxGap);
            }
            else if (atkFx != null) atkFx.SetEffect(0);

            // ⑥ 擊中怪物時在「那隻怪」身上播一次的特效（唯一一層定位基準在目標身上，不是玩家）
            //    ⚠ 它會讓武器自己的 HitEffectID 在打到怪時讓位（見 BloodlineHitFx 檔頭與 BLOODLINE.md §5c）。
            var hitFx = go.GetComponent<BloodlineHitFx>();
            if (def.HitVfxId > 0)
            {
                if (hitFx == null) hitFx = go.AddComponent<BloodlineHitFx>();
                hitFx.SetEffect(def.HitVfxId, def.HitFxGap);
            }
            else if (hitFx != null) hitFx.SetEffect(0);

            // ④ 移動足跡
            var trail = go.GetComponent<BloodlineTrail>();
            if (!string.IsNullOrEmpty(def.TrailStyle))
            {
                if (trail == null) trail = go.AddComponent<BloodlineTrail>();
                trail.SetStyle(def.TrailStyle, def.TrailColor, def.TrailVfxId);
                trail.SetStepFrames(def.StepFrames);   // 表B StepFrames（留空＝null＝舊的 25%／75% 相位）
            }
            else if (trail != null) trail.SetStyle(null, Color.white, 0);

            // ⑦ 身後黑霧（畫在角色之下；SoulSkull 會在霧裡週期凝結骷髏頭）
            var mist = go.GetComponent<BloodlineMist>();
            if (!string.IsNullOrEmpty(def.MistStyle))
            {
                if (mist == null) mist = go.AddComponent<BloodlineMist>();
                mist.SetStyle(def.MistStyle);
            }
            else if (mist != null) mist.SetStyle(null);

            // ⑧ 身邊幽靈（一左一右若隱若現；畫在角色之下）
            var ghost = go.GetComponent<BloodlineGhost>();
            if (!string.IsNullOrEmpty(def.GhostStyle))
            {
                if (ghost == null) ghost = go.AddComponent<BloodlineGhost>();
                ghost.SetStyle(def.GhostStyle);
            }
            else if (ghost != null) ghost.SetStyle(null);

            // ⑨ 隨從（停在肩上的小動物，不定時繞一圈；墨子的機關鷹）。停棲點要照宿主的序列圖逐幀查，所以把 SpriteFolder 一起給它。
            var familiar = go.GetComponent<BloodlineFamiliar>();
            if (!string.IsNullOrEmpty(def.FamiliarStyle))
            {
                if (familiar == null) familiar = go.AddComponent<BloodlineFamiliar>();
                familiar.SetStyle(def.FamiliarStyle, def.SpriteFolder);
            }
            else if (familiar != null) familiar.SetStyle(null, null);

            // ⑩ 虛空觸手（每 20～30 秒背後浮現六條半透明觸手亂甩 3 秒；畫在角色之下；克蘇魯）
            var tentacle = go.GetComponent<BloodlineTentacle>();
            if (!string.IsNullOrEmpty(def.TentacleStyle))
            {
                if (tentacle == null) tentacle = go.AddComponent<BloodlineTentacle>();
                tentacle.SetStyle(def.TentacleStyle);
            }
            else if (tentacle != null) tentacle.SetStyle(null);

            // ⑪ 身邊電弧（角色身邊不斷閃現鋸齒電弧，前後兩層；化神期＝藍色）
            var arc = go.GetComponent<BloodlineArc>();
            if (!string.IsNullOrEmpty(def.ArcStyle))
            {
                if (arc == null) arc = go.AddComponent<BloodlineArc>();
                arc.SetStyle(def.ArcStyle);
            }
            else if (arc != null) arc.SetStyle(null);

            // ⑫ 夾縫閃爍（每 20～30 秒身體切成水平帶、一條條消失再恢復；改的是角色本身的 shader 參數，經 HitReactionHandler 寫；維達爾）
            var rift = go.GetComponent<BloodlineRift>();
            if (!string.IsNullOrEmpty(def.RiftStyle))
            {
                if (rift == null) rift = go.AddComponent<BloodlineRift>();
                rift.SetStyle(def.RiftStyle);
            }
            else if (rift != null) rift.SetStyle(null);

            // ⑬ 九尾開屏（每 20～30 秒九條實體狐尾從背後開屏成大半圓，再崩解成櫻花瓣落到腳邊；畫在角色之下＋前方花瓣一層；九尾天狐）
            var foxTail = go.GetComponent<BloodlineFoxTail>();
            if (!string.IsNullOrEmpty(def.TailStyle))
            {
                if (foxTail == null) foxTail = go.AddComponent<BloodlineFoxTail>();
                foxTail.SetStyle(def.TailStyle);
            }
            else if (foxTail != null) foxTail.SetStyle(null);

            // ⑭ 六翼虛影（每 20～30 秒背後六片翅膀虛影刺出放大，再崩解成黑白羽毛落到腳邊；畫在角色之下＋前方羽毛一層；路西法）
            var wingGhost = go.GetComponent<BloodlineWingGhost>();
            if (!string.IsNullOrEmpty(def.WingStyle))
            {
                if (wingGhost == null) wingGhost = go.AddComponent<BloodlineWingGhost>();
                wingGhost.SetStyle(def.WingStyle);
            }
            else if (wingGhost != null) wingGhost.SetStyle(null);

            // ⑮ 寵物（地上跟著走、停下來坐下睡覺；伊邪那美的白貓）。血統沒換就一直在，死亡／換地圖都不消失。
            var pet = go.GetComponent<BloodlinePet>();
            if (!string.IsNullOrEmpty(def.PetStyle))
            {
                if (pet == null) pet = go.AddComponent<BloodlinePet>();
                pet.SetStyle(def.PetStyle);
            }
            else if (pet != null) pet.SetStyle(null);

            // ⑯ 替身（浮在身後、代替宿主出手的半透明第二主體；莫莉卡的報喪女妖，2026-12-11）。替身本身就是那一階的神格特效。
            var stand = go.GetComponent<BloodlineStand>();
            if (!string.IsNullOrEmpty(def.StandStyle))
            {
                if (stand == null) stand = go.AddComponent<BloodlineStand>();
                stand.SetStyle(def.StandStyle);
            }
            else if (stand != null) stand.SetStyle(null);

            // ⑰ 黑日（每 20～30 秒背後升起黑色太陽到頭頂、金線逐筆描出三足金烏、停一秒淡出；畫在角色之下；三足金烏，2026-12-14）
            var blackSun = go.GetComponent<BloodlineBlackSun>();
            if (!string.IsNullOrEmpty(def.SunStyle))
            {
                if (blackSun == null) blackSun = go.AddComponent<BloodlineBlackSun>();
                blackSun.SetStyle(def.SunStyle);
            }
            else if (blackSun != null) blackSun.SetStyle(null);

            // ⑱ 旱災（一直都在：腳下龜裂焦土〔站定才熱出金光〕＋走過留下會冷卻的焦土、身上裂縫心跳發光、火星；旱魃，2026-12-18）
            var drought = go.GetComponent<BloodlineDrought>();
            if (!string.IsNullOrEmpty(def.DroughtStyle))
            {
                if (drought == null) drought = go.AddComponent<BloodlineDrought>();
                drought.SetStyle(def.DroughtStyle);
            }
            else if (drought != null) drought.SetStyle(null);

            // ⑲ 血泊（一直都在：腳下一灘鮮血跟著走、走過留下淡血痕；化血〔蟄伏〕時擴大冒泡；該隱，2026-12-20）
            var bloodPool = go.GetComponent<BloodlineBloodPool>();
            if (!string.IsNullOrEmpty(def.BloodPoolStyle))
            {
                if (bloodPool == null) bloodPool = go.AddComponent<BloodlineBloodPool>();
                bloodPool.SetStyle(def.BloodPoolStyle);
            }
            else if (bloodPool != null) bloodPool.SetStyle(null);

            // ⑳ 大氅化狼（每 20～30 秒大氅尾端湧起半透明黑狼、金眼、仰天大吼帶熱浪擾動，再散回大氅；狼畫在角色之下、熱浪蓋在上面；芬里爾，2026-12-22）
            var wolf = go.GetComponent<BloodlineWolf>();
            if (!string.IsNullOrEmpty(def.WolfStyle))
            {
                if (wolf == null) wolf = go.AddComponent<BloodlineWolf>();
                wolf.SetStyle(def.WolfStyle);
            }
            else if (wolf != null) wolf.SetStyle(null);

            // ㉑ 潭底龍影（站定幾秒後腳下擴開深潭、龍在水底繞圈，每隔一陣子巨龍浮上來睜金眼；一走路／攻擊就收掉；應龍，2026-12-28）
            var dragonPool = go.GetComponent<BloodlineDragonPool>();
            if (!string.IsNullOrEmpty(def.DragonPoolStyle))
            {
                if (dragonPool == null) dragonPool = go.AddComponent<BloodlineDragonPool>();
                dragonPool.SetStyle(def.DragonPoolStyle);
            }
            else if (dragonPool != null) dragonPool.SetStyle(null);

            // ㉒ 焚天龍影（站定幾秒後火從腳底螺旋捲上身、頭頂聚成火焰龍首噴火再燒散；一走路／攻擊就散；尼德霍格，2026-12-28）
            var fireDragon = go.GetComponent<BloodlineFireDragon>();
            if (!string.IsNullOrEmpty(def.FireDragonStyle))
            {
                if (fireDragon == null) fireDragon = go.AddComponent<BloodlineFireDragon>();
                fireDragon.SetStyle(def.FireDragonStyle);
            }
            else if (fireDragon != null) fireDragon.SetStyle(null);

            // ㉓ 蟲龍捲（站定幾秒後異形蟲從土裡鑽出、爬過來盤旋包住人、再一股股飛走；一走路／攻擊就四散；蟲皇，2026-12-30）
            var swarm = go.GetComponent<BloodlineSwarm>();
            if (!string.IsNullOrEmpty(def.SwarmStyle))
            {
                if (swarm == null) swarm = go.AddComponent<BloodlineSwarm>();
                swarm.SetStyle(def.SwarmStyle);
            }
            else if (swarm != null) swarm.SetStyle(null);
        }
    }
}
