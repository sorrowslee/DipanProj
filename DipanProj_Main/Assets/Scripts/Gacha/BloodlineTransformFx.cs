using System;
using System.Collections;
using UnityEngine;
using Dipan.Flow;
using Dipan.UI;
using Dipan.Vfx;

namespace Dipan.Gacha
{
    /// <summary>
    /// 血統變身演出：倒下 → 身體冒出血球包住全身 → 洶湧 →（球裡換外型）→ 平復、血球縮回消失 → 爬起。
    /// （2026-12-11 起；之前中間那段是「天雷＋白閃＋煙塵＋電弧」，作者要求換成血球。）
    ///
    /// 時間軸（本檔常數在 <see cref="BloodlineTransformFxRunner"/> 檔頭；血球自己的節奏在 BloodSphereTable 第 1 列）：
    /// <code>
    /// 0.00s  關所有面板 → 鎖操作 ＋ 暫停遊戲（timeScale=0，之後全程 unscaled 計時）
    /// 0.00s  玩家 dead 正向播放，倒下 ─────────────── 約 2.1s（人在前 40% 左右就趴定了，後面是靜止幀）
    /// 0.83s  倒下播到 40%：血球從趴著的身體中心冒出——先是一顆小血珠（跟著心跳鼓動）0.5s，再長大包住全身 0.9s
    ///        （大小＝包住「現在的趴姿」與「新外型的趴姿」兩個框的聯集，新外型是預先算出來的）
    /// 2.23s  開始洶湧（漸強 0.9s）
    /// 2.83s  【換成新血統，仍趴著】（血球完全不透明，看不到；倒下還沒播完的話等它播完才換）
    /// 3.13s  洶湧高峰 1.7s（畫面輕微震動、血滴甩出拉絲）
    ///        ※ 轉成第 3 階（神化）時：2.23s 一開始洶湧，血球在 0.9s 內由紅轉金、加上金屬高光，之後一直是金色
    /// 4.83s  平復 0.7s
    /// 5.53s  血球急縮回身體中心（0.3s），最後紅光一閃；露出新外型
    /// 5.98s  倒播 dead，爬起來 ──── 約 2.1s
    /// 8.06s  演出結束 → 交棒給 BloodlineIntroPanel（立繪揭示）
    /// </code>
    ///
    /// <b>整段演出在遊戲暫停下播放</b>（<c>timeScale = 0</c>）。這樣怪物不會在玩家被鎖住不能閃避的
    /// 這幾秒裡把他打死，也和接在後面的 <c>BloodlineIntroPanel</c> 連成同一段凍結時間、中間沒有空窗。
    /// 真正橫跨兩段的鎖由 <c>BloodlineSystem</c> 持有，本檔只負責自己這一段。
    ///
    /// ⚠ <b>踩過的坑</b>（改這個檔之前先讀）：
    /// <list type="number">
    /// <item><b>暫停播放 ⇒ 每一個計時器都必須是 unscaled。</b>
    ///   玩家姿勢動畫 <c>PlayerAnimator.UnscaledPose</c>、血球 <c>BloodSphereFx.Unscaled</c>、本檔的 <c>Wait()</c>。
    ///   漏掉哪一項那一項就整段凍在第一格。螢幕震動本來就是 unscaled，不用動。
    ///   開頭仍然要 <c>CloseAll()</c>——背包若開著會整片蓋在演出上面。</item>
    /// <item><b>換裝會把趴姿打回站姿。</b>SetBloodline 內部重跑 PlayerAnimator.Setup，
    ///   把 sprite 換成新血統的 idle 第 0 幀；但趴地定格旗標還在、Update 直接 return 不再更新
    ///   → 角色站著定格。所以 onSwap 之後一定要 RefreshLyingPose()。</item>
    /// <item><b>所有離開路徑都要解鎖。</b>玩家死了、換場景、例外 —— 只要沒解 SetExternalHold，
    ///   玩家就永久卡住不能動。本檔用 try/finally 保證。</item>
    /// <item><b>開場的 <c>CloseAll()</c> 會把底部血球 HUD 一起關掉，還原不在本檔。</b>
    ///   還原由 <c>BloodlineSystem.RestoreHud</c> 在 <c>FinishPerformance</c> 做（世界演出＋立繪兩段的唯一共同出口）。
    ///   漏還的症狀是「變身完血條不見、之後也不再出現」，換一張圖又會自己好——見 readme/PROBLEMS.md D24。</item>
    /// <item><b>換外型的時機由血球決定</b>（<c>BloodSphereFx.Swap</c>，表的 SwapTime），但**一定要等倒下播完**——
    ///   倒下還在播時換外型，RefreshLyingPose 會把還沒趴定的人定格在趴姿。血球中途被銷毀就不會回呼，
    ///   所以 finally 一定還要 <c>DoSwap</c> 保底（<c>_swapped</c> 擋重複）。</item>
    /// <item><b>血球要包住新外型，而且是在換過去之前就要包住</b>（2026-12-11 作者回報：殭屍→毛殭蓋不住）。
    ///   只把現在的趴姿乘上體型比不夠——每個血統 dead 素材的趴姿比例、腳底位置都不一樣（毛殭趴著是 2.16×1.80，殭屍 1.48×0.99），
    ///   中心也會跑掉。所以用 <c>PlayerAnimator.TryPredictLyingGeometry</c>（跟 Setup 同一套算法）先算出新外型的趴姿框，
    ///   血球包住新舊兩個框的聯集；換過去後再用實際量到的 <c>EnsureCovers</c> 保一次。</item>
    /// </list>
    /// </summary>
    public static class BloodlineTransformFx
    {
        /// <summary>
        /// 播放變身演出。
        /// </summary>
        /// <param name="pc">玩家（可能為 null，例如還沒生出來就喝了藥）。</param>
        /// <param name="from">變身前的血統（可為 null）。用來取體型倍率。</param>
        /// <param name="to">變身後的血統（可為 null）。用來取體型倍率。</param>
        /// <param name="onSwap">換外型的動作。演出到「該換了」的那一刻呼叫，必須呼叫、且只呼叫一次。</param>
        /// <param name="onFinished">整段演出結束。必須呼叫（BloodlineSystem 靠它解除暫停收斂）。</param>
        public static void Play(PlayerController pc, BloodlineDef from, BloodlineDef to,
                                Action onSwap, Action onFinished)
        {
            if (pc == null)
            {
                // 沒有玩家可以演（理論上喝不到藥，但保險）：直接換完收工。
                onSwap?.Invoke();
                onFinished?.Invoke();
                return;
            }

            var go = new GameObject("[BloodlineTransformFx]");
            var runner = go.AddComponent<BloodlineTransformFxRunner>();
            runner.Begin(pc, from, to, onSwap, onFinished);
        }
    }

    /// <summary>
    /// 變身演出的協程宿主（照 <c>LevelExitManjiController</c> 的樣板：自建 GameObject、跑完自毀）。
    /// 節奏常數集中在檔頭；血球本身的外觀與節奏在 BloodSphereTable（地圖編輯器的特效預覽器可即時調）。
    /// </summary>
    public sealed class BloodlineTransformFxRunner : MonoBehaviour
    {
        // ══════════ 節奏常數（要調表演改這裡）══════════

        /// <summary>倒下動畫的速率倍率（1 = 與初始洞窟爬起同節奏；>1 更快）。</summary>
        const float FallFpsMul = 1f;
        /// <summary>爬起動畫的速率倍率。</summary>
        const float WakeFpsMul = 1f;

        /// <summary>
        /// 倒下播到幾成時血球開始冒（2026-12-11）。dead 25 幀裡人大多在第 3～10 幀就趴定了，後面是靜止幀；
        /// 等整段播完（2.08 秒）才冒，看起來像「趴下後停了一秒才有血球」（作者回報）。量過的血統最慢第 10 幀＝0.4。
        /// </summary>
        const float SphereStartAtFall = 0.4f;
        /// <summary>血球縮回消失後、開始爬起前的空拍（新外型趴著、身上殘紅還在）。</summary>
        const float PauseBeforeWake = 0.15f;
        /// <summary>等血球縮回的保險絲：表再怎麼調，正常也不會超過這個秒數。</summary>
        const float SphereTimeout = 10f;

        /// <summary>
        /// BloodSphereTable 的 id（readme/DIPAN_VFX.md §4f）：一般轉換用 1；**轉成第 3 階**用 2「神化」（洶湧時由紅轉金，
        /// 象徵朝神明的身分轉換，2026-12-11 作者）。進階藥劑必須逐階喝，所以「新血統是第 3 階」就等於「第 2 階轉第 3 階」。
        /// </summary>
        const int BloodSphereId = 1;
        const int GodSphereId = 2;
        /// <summary>血球排序：一般特效層（VfxManager.SortingOrder，22000）＋這個。要蓋住玩家才藏得住換裝那一刻。⚠ 必須 ≤ 32767（PROBLEMS E4）。</summary>
        const int BloodSphereOrderOffset = 100;

        // ══════════ 執行期 ══════════

        /// <summary>
        /// 世界演出進行中（不含後面的立繪面板）。
        ///
        /// 一般查詢請用 <c>BloodlineSystem.IsPerforming</c>——那個把「世界演出＋立繪揭示」
        /// 兩段合起來算，是熱鍵封鎖該看的單一真相。本旗標只代表這一段，
        /// 給需要精確區分兩段的地方用。
        /// </summary>
        public static bool IsPlaying { get; private set; }

        /// <summary>
        /// 進 Play 時歸零（Domain Reload 已關）。由 PlayModeStaticReset 呼叫。
        /// ⚠ 一定要註冊：若上一輪在演出中途按停止，IsPlaying 會殘留成 true，
        /// 下一次 Play 背包/倉庫/鍛造熱鍵會全部按不出來，而且完全沒有錯誤訊息。
        /// </summary>
        public static void ResetForPlayMode() => IsPlaying = false;

        /// <summary>
        /// 掛 UIManager external hold 用的持有者名稱。**一定要用具名版**——
        /// 演出中玩家若被打死，死亡流程也會掛 hold，共用預設持有者的話兩邊會互相清掉對方的鎖。
        /// </summary>
        const string HoldOwner = "BloodlineTransformFx";

        PlayerController _pc;
        PlayerAnimator _anim;
        Action _onSwap;
        Action _onFinished;
        bool _swapped;
        bool _held;
        bool _interrupted;          // 演出被中止（玩家死了 / 表演被打斷）→ 收尾時要把趴姿解掉
        BloodSphereFx _sphere;      // 播完會自毀；中止時要手動 Kill（連殘紅一起收）
        MapCameraController _camCtrl;
        float _fromBodyScale = 1f;
        float _toBodyScale = 1f;
        BloodlineDef _to;

        public void Begin(PlayerController pc, BloodlineDef from, BloodlineDef to,
                          Action onSwap, Action onFinished)
        {
            _pc = pc;
            _anim = pc != null ? pc.GetComponent<PlayerAnimator>() : null;
            _onSwap = onSwap;
            _onFinished = onFinished;
            _fromBodyScale = from != null && from.BodyScale > 0.01f ? from.BodyScale : 1f;
            _toBodyScale = to != null && to.BodyScale > 0.01f ? to.BodyScale : 1f;
            _to = to;
            IsPlaying = true;
            StartCoroutine(Run());
        }

        IEnumerator Run()
        {
            var anim = _anim;
            var vfx = FindObjectOfType<VfxManager>();
            // MapCameraController 掛在 MapManager 上（不是相機上），所以用 FindObjectOfType。
            _camCtrl = FindObjectOfType<MapCameraController>();

            try
            {
                // ── 關掉所有面板（背包還開著會整片蓋在演出上），然後鎖操作＋暫停遊戲 ──
                // pause=true 是刻意的：演出期間玩家不能閃避，不凍住世界的話怪物會把他打死。
                // 代價是「所有計時器都要 unscaled」——見檔頭坑 1。
                // ⚠ CloseAll() 是**遍歷全部面板、不分層**，所以 HUD 層的底部血球條也會被一起關掉，
                //   還原的責任在 BloodlineSystem.RestoreHud（見檔頭坑 4）。**這裡別自己開回來**：
                //   立繪面板還要接著演，在這一段就把血球條放回畫面反而會從立繪底下透出來。
                if (UIManager.Instance != null)
                {
                    UIManager.Instance.CloseAll();
                    UIManager.Instance.SetExternalHold(HoldOwner, true, true);
                    _held = true;
                }
                // 玩家的倒下／趴地／爬起改吃 unscaled，否則 timeScale=0 時角色會倒到一半凍住。
                if (anim != null) anim.UnscaledPose = true;

                // ── ① 倒下；倒到一半（人已經趴定）血球就開始冒 ──
                bool fallDone = anim == null;
                if (anim != null) anim.PlayFallDown(() => fallDone = true, FallFpsMul);
                float fallSeconds = anim != null
                    ? anim.FrameCount(PlayerAnimator.State.Dead) / Mathf.Max(0.01f, anim.BaseFps * FallFpsMul) : 0f;
                float fallT = 0f;
                while (!fallDone && fallT < fallSeconds * SphereStartAtFall)
                {
                    // 表演被打斷（例如演出中真的被怪打死 → SetState(Dead) 會 CancelWakeUp，回呼不會來）→ 收工。
                    if (!anim.IsWakeUpBusy || !Alive()) { _interrupted = true; yield break; }
                    fallT += Time.unscaledDeltaTime;
                    yield return null;
                }
                if (!Alive()) { _interrupted = true; yield break; }

                // ── ② 血球：小血珠 → 長大包住 → 洶湧 →（換外型）→ 平復 → 縮回 ──
                // 位置與大小一律走 PlayerController／PlayerAnimator 的可見幾何（倒地期間＝dead 最後一幀的趴姿），
                // 不要用 transform.position（那是畫布中心）、也不要自己讀 SpriteRenderer.bounds——見 PROBLEMS E14。
                CoverBox(out Vector2 coverCenter, out float coverW, out float coverH);
                string layer = vfx != null ? vfx.SortingLayerName : "Default";
                int order = (vfx != null ? vfx.SortingOrder : 22000) + BloodSphereOrderOffset;
                _sphere = BloodSphereFx.Spawn(SphereId(), coverCenter, coverW, coverH, layer, order,
                                              _pc.GetComponent<SpriteRenderer>());
                bool swapRequested = false;
                if (_sphere == null)
                {
                    // 表沒載到（VfxManager 沒拖 BloodSphereTable）：至少把血統換掉，演出照樣能走完。
                    Debug.LogWarning("[BloodlineTransformFx] 血球生不出來（BloodSphereTable 第 1 列或 shader 缺），直接換外型。");
                    swapRequested = true;
                }
                else
                {
                    _sphere.Unscaled = true;                    // 演出期間 timeScale=0，不設的話血球定格在第一幀
                    _sphere.Swap = () => swapRequested = true;   // 換外型的時間點由血球決定（球完全長好的時候），實際換在下面（要等倒下播完）
                    _sphere.PeakStarted = (hold, amp) =>
                    {
                        if (_camCtrl != null && amp > 0f) _camCtrl.AddShake(hold + 0.2f, amp);
                    };
                }

                float waited = 0f;
                while (true)
                {
                    if (!Alive()) { _interrupted = true; yield break; }
                    if (!fallDone)
                    {
                        if (anim == null || !anim.IsWakeUpBusy) { _interrupted = true; yield break; }
                        fallT += Time.unscaledDeltaTime;
                        if (fallT > fallSeconds + 6f)
                        {
                            Debug.LogWarning("[BloodlineTransformFx] 倒下表演逾時，強制往下走。");
                            fallDone = true;
                        }
                    }
                    if (swapRequested && fallDone && !_swapped)
                    {
                        DoSwap(anim);
                        // 換過去之後用實際量到的新外型再保一次（預測正確的話血球不會動；量到更大就 0.25 秒內撐大）
                        if (_sphere != null)
                        {
                            LyingBoxNow(out Vector2 c, out float w, out float h);
                            _sphere.EnsureCovers(c, w, h);
                        }
                    }
                    if (fallDone && (_sphere == null || _sphere.SphereDone)) break;
                    if (waited >= SphereTimeout)
                    {
                        Debug.LogWarning("[BloodlineTransformFx] 等血球縮回逾時，強制往下走。");
                        break;
                    }
                    waited += Time.unscaledDeltaTime;
                    yield return null;
                }
                DoSwap(anim);   // 保底：血球中途消失也要確保外型換過（_swapped 擋重複）
                if (!Alive()) { _interrupted = true; yield break; }
                yield return Wait(PauseBeforeWake);
                if (!Alive()) { _interrupted = true; yield break; }

                // ── ③ 爬起來（殘紅有開的話由血球元件照抄每一幀、自己淡掉）──
                if (anim != null)
                {
                    bool wakeDone = false;
                    anim.PlayWakeUp(() => wakeDone = true, WakeFpsMul);
                    yield return WaitPose(anim, () => wakeDone);
                }
            }
            finally
            {
                // ⚠ 坑 3：不管是正常結束、玩家消失、還是中途 yield break，都要走到這裡。
                if (_sphere != null) { _sphere.Kill(); _sphere = null; }
                DoSwap(anim);                       // 保底：中途中斷也要確保外型換過（_swapped 擋重複）
                if (_camCtrl != null) _camCtrl.StopShake();
                // 被中止時要把趴姿解掉。不解的話 _lyingHold 一直是 true → IsWakeUpBusy 恆真 →
                // SetState 全被忽略 → 角色永遠定格在趴姿，而且完全沒有錯誤訊息。
                if (_interrupted && anim != null) anim.CancelPose();
                // 姿勢動畫還給遊戲時間。漏還的話之後任何暫停（開背包）中角色都會繼續倒地/爬起動畫。
                if (anim != null) anim.UnscaledPose = false;
                ReleaseHold();
                var cb = _onFinished; _onFinished = null;
                cb?.Invoke();
                Destroy(gameObject);
            }
        }

        /// <summary>
        /// 等一段「倒下／爬起」表演結束。三個出口：完成、表演被打斷、逾時。
        ///
        /// ⚠ 為什麼要看 <c>IsWakeUpBusy</c> 而不只是等旗標：演出中若玩家真的被打死，
        /// <c>PlayerAnimator.SetState(Dead)</c> 會 <c>CancelWakeUp(invokeDone:false)</c> ——
        /// 回呼**不會**被叫到，只等旗標會永遠卡住。這是 MapManager 起身表演用過的同一個樣板。
        /// 逾時上限是最後一道保險（表演正常最長約 2.1 秒）。
        /// </summary>
        static IEnumerator WaitPose(PlayerAnimator anim, Func<bool> done)
        {
            const float MaxPoseSeconds = 6f;
            float t = 0f;
            while (!done() && anim != null && anim.IsWakeUpBusy && t < MaxPoseSeconds)
            {
                // ⚠ 逾時保險絲用 unscaled：萬一有人在演出期間把 timeScale 設成 0
                // （某個 PausesGame 的面板被開起來），用 deltaTime 的話連保險絲都會一起凍住。
                t += Time.unscaledDeltaTime;
                yield return null;
            }
            if (t >= MaxPoseSeconds)
                Debug.LogWarning("[BloodlineTransformFx] 倒下/爬起表演逾時，強制往下走。");
        }

        /// <summary>這次要用 BloodSphereTable 的哪一列：新血統是系列的第 3 階 ⇒ 神化（2）；表裡沒有第 2 列就退回一般（1）。</summary>
        int SphereId()
        {
            if (_to != null && BloodlineSeriesTable.TryLocate(_to.Id, out _, out int stage) && stage >= 3
                && BloodSphereDatabase.Get(GodSphereId) != null)
                return GodSphereId;
            return BloodSphereId;
        }

        /// <summary>現在畫面上這個外型的趴姿可見框（世界單位）：中心、寬、高。</summary>
        void LyingBoxNow(out Vector2 center, out float width, out float height)
        {
            var p = _pc.transform.position;
            float sx = FlipSign();
            float cx = p.x + sx * (_anim != null ? _anim.BodyCenterOffsetX : 0f);
            width = _pc.VisibleBodyWidth;
            height = _pc.VisibleBodyHeight;
            center = new Vector2(cx, _pc.FeetWorldPos.y + height * 0.5f);
        }

        /// <summary>
        /// 血球要包住的矩形＝「現在的趴姿」與「新外型的趴姿」的聯集。新外型用 <c>PlayerAnimator.TryPredictLyingGeometry</c> 預先算
        /// （跟換過去之後 Setup 量到的是同一套算法）；算不出來（沒圖）就退回「現在的趴姿以腳底為準放大體型比」。
        /// </summary>
        void CoverBox(out Vector2 center, out float width, out float height)
        {
            LyingBoxNow(out Vector2 c0, out float w0, out float h0);
            var a = new Rect(c0.x - w0 * 0.5f, c0.y - h0 * 0.5f, w0, h0);
            Rect b;
            var p = _pc.transform.position;
            string folder = _to != null ? _to.SpriteFolder : null;
            if (!string.IsNullOrEmpty(folder) &&
                PlayerAnimator.TryPredictLyingGeometry(folder, _pc.CharacterWorldHeight * _toBodyScale, _toBodyScale,
                                                       out float w1, out float h1, out float foot1, out float cx1))
            {
                float x1 = p.x + FlipSign() * cx1;
                b = new Rect(x1 - w1 * 0.5f, p.y + foot1, w1, h1);
            }
            else
            {
                float g = Mathf.Max(1f, _toBodyScale / Mathf.Max(0.01f, _fromBodyScale));
                b = new Rect(c0.x - w0 * g * 0.5f, a.yMin, w0 * g, h0 * g);
            }
            var u = Rect.MinMaxRect(Mathf.Min(a.xMin, b.xMin), Mathf.Min(a.yMin, b.yMin),
                                    Mathf.Max(a.xMax, b.xMax), Mathf.Max(a.yMax, b.yMax));
            center = u.center;
            width = u.width;
            height = u.height;
        }

        /// <summary>角色左右翻面時，可見框的水平位移要取負（pivot 在畫布水平中心）。</summary>
        float FlipSign()
        {
            var sr = _pc != null ? _pc.GetComponent<SpriteRenderer>() : null;
            return sr != null && sr.flipX ? -1f : 1f;
        }

        /// <summary>換外型（只會生效一次）。⚠ 坑 2：換完一定要把趴姿重新定回去。</summary>
        void DoSwap(PlayerAnimator anim)
        {
            if (_swapped) return;
            _swapped = true;
            _onSwap?.Invoke();
            _onSwap = null;
            // SetBloodline → PlayerAnimator.Setup 會把 sprite 重設成新血統的 idle 第 0 幀（站姿），
            // 但趴地定格旗標還在、Update 直接 return 不再更新 → 不重定的話角色會站著不動。
            if (anim != null) anim.RefreshLyingPose();
        }

        /// <summary>
        /// 演出可以繼續嗎：玩家還在、演出物件還在、而且玩家沒死。
        /// ⚠ <c>IsDead</c> 這一項很重要——演出期間玩家是被鎖住不能閃避的，被怪打死完全可能發生。
        /// 死了還繼續演會變成「屍體爬起來」，而且死亡流程（EndLevel）也掛了自己的輸入鎖，
        /// 兩邊會打架。任一項不成立就中止（finally 會收乾淨並解掉趴姿）。
        /// </summary>
        bool Alive() => _pc != null && this != null && !_pc.IsDead;

        /// <summary>
        /// 等待 seconds 秒。**一定要 unscaled**——整段演出跑在 <c>timeScale = 0</c> 底下，
        /// 用 <c>Time.deltaTime</c> 的話這個迴圈永遠不會前進，演出會停在第一個 Wait 上。
        /// </summary>
        static IEnumerator Wait(float seconds)
        {
            if (seconds <= 0f) yield break;
            float t = 0f;
            while (t < seconds) { t += Time.unscaledDeltaTime; yield return null; }
        }

        void OnDestroy()
        {
            // 場景被切換 / 物件被外力銷毀時，協程的 finally 不保證跑完 → 這裡再保一次全部收乾淨。
            if (_sphere != null) { _sphere.Kill(); _sphere = null; }
            if (_camCtrl != null) _camCtrl.StopShake();
            if (_anim != null)
            {
                _anim.CancelPose();          // 沒收尾就被銷毀 → 角色會永遠定格在趴姿
                _anim.UnscaledPose = false;  // 姿勢動畫還給遊戲時間
            }
            ReleaseHold();
            var cb = _onFinished; _onFinished = null;
            cb?.Invoke();
        }

        /// <summary>解除自己掛的輸入鎖並清 IsPlaying。可重複呼叫。</summary>
        void ReleaseHold()
        {
            if (_held && UIManager.Instance != null)
                UIManager.Instance.SetExternalHold(HoldOwner, false, false);
            _held = false;
            IsPlaying = false;
        }
    }
}
