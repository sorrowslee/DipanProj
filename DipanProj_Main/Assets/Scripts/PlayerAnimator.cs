using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 玩家逐格動畫播放器（路線 B：純程式、不用 Unity Animator）。與 <see cref="MonsterAnimator"/> 同模式，
/// 多了「一次性動作（dead）播完定格」的支援，並用「血統(bloodline)」決定外型。
///
/// 狀態：Idle / Walk（循環）、Attack / Dead（一次性，播完停在最後一幀）。有圖才會用。
/// Attack 是「出手幀制」（2026-12-07）：舉手（第 1 張 → <see cref="ReleaseFrame"/>）由 PlayerController 驅動、
/// 壓縮在固定秒數內播完；到出手幀才發射；按住定格在出手幀、放開播到最後一張。見 readme/ACTORS_AND_COMBAT.md〈攻擊動畫怎麼播〉。
/// 防呆：只有「載得到圖」的狀態才存在（<see cref="Has"/>）；要播沒圖的狀態時自動退回
/// Dead/Attack→Idle、Walk→Idle；一張圖都沒有就整個不動。
///
/// 走路 fps 跟實際移動速度連動（防腳滑），作法同 AnimatorSpeedByVelocity 但內建於此。
/// 左右翻面仍由 PlayerController 控 SpriteRenderer.flipX，與本元件無關。
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class PlayerAnimator : MonoBehaviour, IShadowAnchorSource
{
    /// <summary>
    /// 動作。<see cref="Dormant"/>＝「蟄伏」（2026-12-16，太歲第一個用）：idle 一陣子後播的特殊動作，
    /// 由 PlayerController 計時呼叫 <see cref="RequestDormant"/>；本元件內部分兩段（進入 dormant_in 播一次 → dormant_loop 循環），
    /// 不會經過 SetState 進入。外部只會在 <see cref="CurrentAnimState"/>／<see cref="CurrentGeomState"/> 看到它。
    /// </summary>
    public enum State { Idle, Walk, Dead, Attack, Dormant }

    public float BaseFps = 12f;
    public float ReferenceSpeed = 5f;   // 走路速度連動的「正常移動速度」
    public float MinMul = 0.6f;

    SpriteRenderer _sr;
    Sprite[] _idle, _walk, _dead, _attack;
    bool _hasAny;

    // ── 蟄伏（idle 一陣子後的特殊動作，2026-12-16；圖的慣例見 PlayerSpriteLibrary.DormantIn）──
    //  ‧ RequestDormant 只是「預約」：等 idle 循環回到第 1 張才真的進入——dormant_in 開頭 3 張是從 idle 第 1 張交叉過去的。
    //  ‧ 進入後 HandleVisuals 每幀塞的 Idle 一律忽略；**其他任何動作（走路／攻擊／死亡）都會解除**，
    //    已經縮成線團或肉球時解除會在原位噴一次 dormant_burst（PlayerDormantBurst），人立刻回到要的動作、操作零延遲。
    //  ‧ 姿勢表演（倒下／趴地／爬起）、動作預覽、換血統（Setup）＝靜默解除（不噴）。
    //  ‧ 被打也會解除並噴（2026-12-20 作者：所有蟄伏血統都適用，PlayerController.TakeDamage 呼叫 CancelDormant）。
    //  ‧ 自動醒來（2026-12-20，該隱化血）：表B `DormantHoldSeconds` > 0 ⇒ dormant_loop 播滿這麼多秒就醒：有 dormant_out 圖＝播完它再回 idle，
    //    沒有＝直接回 idle；醒來不噴。醒來後 PlayerController 重新計時，站滿秒數又會再蟄伏。留空＝一直蟄伏（太歲）。
    Sprite[] _dormantIn, _dormantLoop, _dormantOut, _dormantBurst;
    bool _dormantPending;    // 已預約、等 idle 回到第 1 張
    bool _dormantLooping;    // false＝還在播 dormant_in（或 dormant_out）；true＝肉球／血泊循環中
    bool _dormantOutPlaying; // 正在播 dormant_out（自動醒來的過場）
    float _dormantHoldSec;   // 表B DormantHoldSeconds（0＝不自動醒）
    float _dormantLoopTime;  // 這次 dormant_loop 已播幾秒

    /// <summary>這個血統有蟄伏動作（dormant_in 與 dormant_loop 兩組圖都有）。</summary>
    public bool HasDormant => _dormantIn != null && _dormantIn.Length > 0 && _dormantLoop != null && _dormantLoop.Length > 0;

    /// <summary>蟄伏中（含已預約、還在等 idle 回到第 1 張）。</summary>
    public bool IsDormant => _dormantPending || _state == State.Dormant;

    /// <summary>
    /// 蟄伏程度 0~1（給血泊之類的地面特效跟著擴大用）：dormant_in 由 0 升到 1、循環中＝1、dormant_out 由 1 降到 0；沒在蟄伏＝0。
    /// </summary>
    public float DormantAmount
    {
        get
        {
            if (_state != State.Dormant) return 0f;
            if (_dormantLooping) return 1f;
            var f = _dormantOutPlaying ? _dormantOut : _dormantIn;
            if (f == null || f.Length <= 1) return _dormantOutPlaying ? 0f : 1f;
            float p = Mathf.Clamp01((float)_idx / (f.Length - 1));
            return _dormantOutPlaying ? 1f - p : p;
        }
    }

    /// <summary>
    /// 預約蟄伏（站著不動夠久時由 PlayerController 呼叫，重複呼叫無害）。
    /// 只在一般 idle 中才收：沒圖、姿勢表演中、動作預覽中、正在走／攻擊 ⇒ 回 false。
    /// </summary>
    public bool RequestDormant()
    {
        if (_dormantPending || _state == State.Dormant) return true;
        if (!HasDormant || _sr == null || IsWakeUpBusy || PreviewState.HasValue || _state != State.Idle) return false;
        _dormantPending = true;
        return true;
    }

    /// <summary>
    /// 解除蟄伏回 Idle。<paramref name="burst"/>＝已經縮成線團／肉球時在原位噴爆開特效（玩家主動解除用）；
    /// false＝靜默（過場、被藏起來之類）。沒在蟄伏就什麼都不做。
    /// </summary>
    public void CancelDormant(bool burst) => ExitDormant(burst);

    // 進入 dormant_in 的前多少比例還看得出人形 ⇒ 那段被打斷就直接切回、不噴肉塊（爆開的是肉球的碎塊，人還站著時噴會很怪）。
    const float DormantBurstFromProgress = 0.55f;
    // 有 dormant_out 的（該隱化血）：頭頂一開始化成血滴就算「化了」，打斷就噴血（作者 2026-12-20：化到一半被打斷＝瞬間噴血恢復人形）。
    // 前 0.1 是從 idle 交叉過去、還看不出變化的幾張。
    const float DormantBurstFromProgressMelt = 0.1f;
    float BurstFrom => (_dormantOut != null && _dormantOut.Length > 0) ? DormantBurstFromProgressMelt : DormantBurstFromProgress;

    void EnterDormant()
    {
        _dormantPending = false;
        _dormantLooping = false;
        _dormantOutPlaying = false;
        _dormantLoopTime = 0f;
        _state = State.Dormant;
        _attackPhase = AttackPhase.None;
        _idx = 0; _timer = 0f; _oneShotDone = false;
        ApplyFrame();
    }

    void ExitDormant(bool burst)
    {
        if (!_dormantPending && _state != State.Dormant) return;
        bool shown = _state == State.Dormant;
        bool coiled = shown && DormantAmount >= BurstFrom;   // 循環中＝1；進入／醒來途中看目前化到多少
        _dormantPending = false;
        _dormantLooping = false;
        _dormantOutPlaying = false;
        if (!shown) return;
        _state = State.Idle; _idx = 0; _timer = 0f; _oneShotDone = false;
        ApplyFrame();
        if (burst && coiled && _dormantBurst != null && _dormantBurst.Length > 0 && _sr != null)
            PlayerDormantBurst.Spawn(_sr, _dormantBurst, BaseFps);
    }

    // 蟄伏的逐幀推進（吃 Time.deltaTime，跟 idle 一樣遊戲暫停就停）。dormant_in 播完接 dormant_loop 循環；
    // 有設停留秒數（_dormantHoldSec）就循環滿秒數後播 dormant_out（沒圖直接回 idle），播完回 idle。
    void TickDormant()
    {
        if (_dormantLooping && _dormantHoldSec > 0f)
        {
            _dormantLoopTime += Time.deltaTime;
            if (_dormantLoopTime >= _dormantHoldSec) { BeginDormantOut(); return; }
        }
        var frames = _dormantOutPlaying ? _dormantOut : (_dormantLooping ? _dormantLoop : _dormantIn);
        if (frames == null || frames.Length == 0) { ExitDormant(false); return; }
        if (BaseFps <= 0.01f) return;
        float dur = 1f / BaseFps;
        _timer += Time.deltaTime;
        while (_timer >= dur)
        {
            _timer -= dur;
            if (_dormantOutPlaying)
            {
                if (_idx < frames.Length - 1) _idx++;
                else { ExitDormant(false); return; }   // 醒來過場播完 ⇒ 回 idle（不噴）
            }
            else if (_dormantLooping) _idx = (_idx + 1) % frames.Length;
            else if (_idx < frames.Length - 1) _idx++;
            else { _dormantLooping = true; _dormantLoopTime = 0f; _idx = 0; frames = _dormantLoop; }
        }
        ApplyFrame();
    }

    // 自動醒來：有 dormant_out 就從它第 1 張播起，沒有就靜默回 idle。
    void BeginDormantOut()
    {
        if (_dormantOut == null || _dormantOut.Length == 0) { ExitDormant(false); return; }
        _dormantLooping = false;
        _dormantOutPlaying = true;
        _idx = 0; _timer = 0f;
        ApplyFrame();
    }

    State _state = State.Idle;
    int _idx;
    float _timer;
    float _currentSpeed;
    bool _oneShotDone;   // 一次性動作（dead/attack）是否已播到最後一幀定格
    int _releaseSetting; // 出手幀設定（0 起算，表B AttackReleaseFrame；Setup 時查表）。實際使用夾在 0～最後一張，見 ReleaseFrame

    // ── 攻擊的兩段（2026-12-07 出手幀制）──
    //  Windup  ：第 1 張 → 出手幀。**由 PlayerController 驅動**（SetWindupProgress），本元件的 Update 不推進——
    //            發射時機在 PlayerController，兩邊各計一次時間會差一兩幀、手到了武器還沒出去。
    //  Release ：停在出手幀或從出手幀往後播（收手）。HoldAtRelease＝true 時停在出手幀不動。
    public enum AttackPhase { None, Windup, Release }
    AttackPhase _attackPhase = AttackPhase.None;

    /// <summary>出手幀（0 起算、已夾在這組 attack 的範圍內）。沒有 attack 圖回 0。</summary>
    public int ReleaseFrame => (_attack == null || _attack.Length == 0) ? 0 : Mathf.Clamp(_releaseSetting, 0, _attack.Length - 1);

    /// <summary>正在舉手（第 1 張 → 出手幀，由 PlayerController 推進）。</summary>
    public bool IsWindingUp => _state == State.Attack && _attackPhase == AttackPhase.Windup && !_oneShotDone;

    /// <summary>
    /// 「手已經舉起來」：停在出手幀、或正在收手還沒播完。這時再按開火**直接跳回出手幀、立刻發射**，不再重新舉手
    /// （作者 2026-12-07）。收手播完（回 idle）之後才算手放下。
    /// </summary>
    public bool IsHandUp => _state == State.Attack && _attackPhase == AttackPhase.Release && !_oneShotDone;

    /// <summary>停在出手幀上（不是收手中）。</summary>
    public bool IsAtRelease => IsHandUp && _idx == ReleaseFrame;

    /// <summary>
    /// 攻擊動畫的播放倍率（&lt;1 = 慢）。由血統表B 的 <c>AttackAnimSpeed</c> 經 BloodlineSystem 每次套用時寫入（2026-11-09 加）。
    /// 只影響**動畫**，不影響武器的實際攻速（那在武器表）。例：鍾馗是全力由上往下劈的大動作，12fps 看起來太急。
    /// </summary>
    [System.NonSerialized] public float AttackFpsMul = 1f;

    /// <summary>攻擊動畫正在播（舉手中、停在出手幀、或收手還沒播完）。呼叫端用它判斷「這一次還沒播完」。</summary>
    public bool IsAttackPlaying => _state == State.Attack && !_oneShotDone;

    /// <summary>
    /// 停在出手幀（按住開火）。由 <c>PlayerController.HandleVisuals</c> **每幀**設定＝「玩家還按著 且 畫面不是在走路」。
    /// 放開的那一刻變 false ⇒ 從出手幀往後播到最後一張（收手）→ 播完 <see cref="IsAttackPlaying"/> 轉 false、交還 Idle/Walk。
    /// </summary>
    [System.NonSerialized] public bool HoldAtRelease = false;

    // ── 甦醒表演（趴地 → 倒播 dead 爬起）：進場「睜眼醒來」用，見 MapManager.FireEnterTriggersRoutine ──
    // 表演期間 SetState 全部忽略（HandleVisuals 每幀塞 Idle/Walk 也蓋不掉趴姿）；Dead 例外（真死打斷表演）。
    bool _lyingHold;            // 趴地定格中（顯示 dead 最後一幀，不動）
    bool _wakePlaying;          // 倒播爬起中
    bool _fallPlaying;          // 正播倒下中（血統變身用；播完轉成趴地定格，不是回 Idle）
    int _wakeIdx;               // 倒播索引（dead 最後一幀 → 第 0 幀）
    int _fallIdx;               // 正播索引（第 0 幀 → dead 最後一幀）
    System.Action _wakeDone;    // 爬起播完的回呼
    System.Action _fallDone;    // 倒下播完的回呼
    float _poseFpsMul = 1f;     // 表演速率倍率（>1 = 更快）。倒下/爬起共用，由呼叫端指定

    /// <summary>表演中（倒下正播、趴地定格或爬起倒播）。</summary>
    public bool IsWakeUpBusy => _lyingHold || _wakePlaying || _fallPlaying;

    // ── 動作預覽（作弊面板「動作」分頁，2026-11-11）──
    // 測素材用：指定一個動作讓玩家一直輪播，不管玩家在不在走、有沒有開火。
    // 刻意做成 static：玩家物件換圖／重建、換血統（Setup 會把狀態重設成 Idle）都不必重新指定，
    // 下一幀自動重新進入。不存檔、進 Play 會清掉（見 ResetPreviewOnPlay）。
    //
    // 規則：
    //  ‧ 預覽中 SetState（PlayerController 每幀塞的 Idle/Walk/Attack）全部忽略；**真死（Dead）例外**——會關掉預覽、照常死亡。
    //  ‧ 姿勢表演（倒下／趴地／爬起）優先於預覽，演完自動回到預覽。
    //  ‧ idle／walk 照常循環；**dead／attack 本來是一次性的，預覽時播完最後一幀停 PreviewEndHold 秒再從第 0 幀重播**，
    //    不停的話倒地那一幀一閃就跳回站姿、看不清楚。
    //  ‧ attack 預覽照原速播**全部幀**（0 → 最後一幀），不壓縮舉手、不停在出手幀——目的是逐張檢查素材。
    //  ‧ 幾何（GeomState）跟著預覽動作走：預覽 dead 時影子用 dead 的錨點、身上的血統特效會關——跟真的倒地一樣，正好拿來驗。

    /// <summary>目前預覽中的動作；null＝沒在預覽（正常遊戲）。由 CheatPanel 設定。</summary>
    public static State? PreviewState;

    /// <summary>一次性動作（dead／attack）預覽時，播到最後一幀後停多久（秒）再重播。</summary>
    public const float PreviewEndHold = 0.6f;

    bool _inPreview;          // 這個 instance 目前是否已進入預覽（用來偵測「剛開／剛關」）
    float _previewHold;       // 一次性動作停在最後一幀已經多久

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetPreviewOnPlay() => PreviewState = null;   // 關掉 Domain Reload 時 static 不會自己清

    /// <summary>
    /// 玩家自己動了（WASD 移動／真的攻擊出去）→ 結束預覽，**當場**把畫面交還給呼叫端接下來的 SetState／BeginWindup／EnterRelease。
    /// 由 PlayerController 呼叫（作者 2026-11-11：一操作就自動停，再開作弊面板按鈕也是關的）。
    /// ⚠ 不能只把 PreviewState 設成 null：那樣 Update 的「剛關掉預覽」分支會在同一幀之後把狀態重設成 Idle，
    ///   蓋掉呼叫端剛設的 Walk／剛起手的 Attack（閃一幀 idle、攻擊動作被吃掉）。這裡同時清 _inPreview 就不會走那條。
    /// 沒在預覽時什麼都不做。
    /// </summary>
    public void EndPreview()
    {
        if (!PreviewState.HasValue && !_inPreview) return;
        PreviewState = null;
        _inPreview = false;
        _oneShotDone = false;   // 預覽可能停在 dead／attack 的定格上；交還後讓一般流程從乾淨狀態接手
        _previewHold = 0f;
    }

    /// <summary>某個動作有幾幀（0＝這個血統沒有這個動作的圖）。給作弊面板顯示用。</summary>
    public int FrameCount(State s) { var f = FramesFor(s); return f != null ? f.Length : 0; }

    // ── 可見身體的幾何（Setup 時一次算好，不用每幀量貼圖）──
    // ⚠ 為什麼不直接讀 SpriteRenderer.bounds：那個含不含四周的透明留白，取決於 sprite 的 mesh 型別
    //   （Tight/FullRect），在這條「執行期 Sprite.Create」的管線上並不保證。
    //   這裡改成從 Setup 已知的縮放參數解析算出來，跟 Unity 怎麼算 bounds 無關，永遠精確。
    //   給「要蓋住玩家 / 要對準腳下」的特效用（佛光光環、血統變身的雷擊點…）。
    readonly Dictionary<State, float> _visH = new Dictionary<State, float>();      // 可見高（世界單位）
    readonly Dictionary<State, float> _footRel = new Dictionary<State, float>();   // 可見腳底相對 transform 的 Y 位移（負＝在下方）
    readonly Dictionary<State, float> _visW = new Dictionary<State, float>();      // 可見寬（世界單位；2026-12-11 血球要包住趴姿用）
    readonly Dictionary<State, float> _visCx = new Dictionary<State, float>();     // 可見框水平中心相對 transform 的 X 位移（未翻面；趴姿常偏一邊）

    // ── 影子錨點（每個動作一組，Setup 時從 ShadowAnchorTable／自動計算取好）──
    // BlobShadow 每幀問「目前動作」的錨點；換算成世界座標是它的事（要看當前 sprite 的 PPU/pivot、lossyScale、flipX）。
    // 沒有該動作的錨點（例如沒給 dead 圖）→ 退回 idle 的；連 idle 都沒有 → 回 false，BlobShadow 走舊的自動量測。
    readonly Dictionary<State, ShadowAnchorPx> _shadow = new Dictionary<State, ShadowAnchorPx>();

    public bool TryGetShadowAnchor(out ShadowAnchorPx anchor)
    {
        // 蟄伏進入／醒來中：人慢慢縮成肉球（或倒過來），影子在 idle 的錨點與肉球的之間漸變（表只有 dormant_loop 一列；dormant_in／out 從站姿變到球，單一錨點對不上）。
        if (_state == State.Dormant && !_dormantLooping
            && _shadow.TryGetValue(State.Idle, out var ia) && ia.ok
            && _shadow.TryGetValue(State.Dormant, out var da) && da.ok)
        {
            float t = Mathf.SmoothStep(0f, 1f, DormantAmount);
            anchor = ia;
            anchor.xFromCenterPx = Mathf.Lerp(ia.xFromCenterPx, da.xFromCenterPx, t);
            anchor.yFromBottomPx = Mathf.Lerp(ia.yFromBottomPx, da.yFromBottomPx, t);
            anchor.widthPx = Mathf.Lerp(ia.widthPx, da.widthPx, t);
            return true;
        }
        if (_shadow.TryGetValue(GeomState, out anchor) && anchor.ok) return true;
        if (_shadow.TryGetValue(State.Idle, out anchor) && anchor.ok) return true;
        anchor = default;
        return false;
    }

    // ── 骨牢錨點（2026-09-23，與 MonsterAnimator 同一份演算法：BoneCageVisual.ComputeIdleAnchor）──
    // 夢境教學的 bindPlayer 骨牢用。籠子罩的是身體，X 對 idle 軀幹、Y 對 idle 地面線，一次算好——
    // 不每幀問影子：影子錨點逐動作不同，玩家被關時一直在原地 idle↔attack 切換，籠子會跟著左右滑（PROBLEMS G15）。
    bool _cageCached, _cageOk;
    Vector2 _cageLocal;
    float _cageTorsoW;

    /// <summary>idle 軀幹寬（本地單位，未乘 lossyScale）；取不到回 0。</summary>
    public float CageTorsoWidthLocal
    {
        get { if (!_cageCached) TryGetCageAnchorLocal(out _); return _cageOk ? _cageTorsoW : 0f; }
    }

    /// <summary>骨牢中心：相對 transform 的本地位移（**未乘 lossyScale、未翻面**）。換血統（Setup）時重算。</summary>
    public bool TryGetCageAnchorLocal(out Vector2 local)
    {
        if (!_cageCached)
        {
            _cageCached = true;
            _shadow.TryGetValue(State.Idle, out var a);
            _cageOk = BoneCageVisual.ComputeIdleAnchor(_idle ?? _walk, a, out _cageLocal, out _cageTorsoW);
        }
        local = _cageLocal;
        return _cageOk;
    }

    State GeomState => (_lyingHold || _wakePlaying || _fallPlaying) ? State.Dead : _state;

    /// <summary>
    /// 目前「**幾何上**」算哪個動作。倒下／趴地／爬起期間一律回 <see cref="State.Dead"/>——
    /// 因為 <see cref="VisibleHeight"/> / <see cref="FeetOffsetY"/> / <see cref="BodyCenterOffsetY"/>
    /// 這三個幾何屬性都是查它，所以它回 Dead 就代表「身體幾何已經是趴姿」。
    ///
    /// 給**掛在角色身上的持續型特效**判斷「我現在還對得到位嗎」用。
    /// 趴著的時候「頭」在水平方向的某一端，任何「從身體中心往上偏移」的定位都對不到
    /// （血統變身那段就是踩這個：旱魃的頭光留在原地、人已經倒下）——那不是調參數能修的，
    /// 所以這類特效在 Dead 期間應該直接關掉。見 [BLOODLINE.md](../../readme/BLOODLINE.md) §5b。
    /// </summary>
    public State CurrentGeomState => GeomState;

    /// <summary>
    /// 目前播的動作（**不換算趴姿**，跟 <see cref="CurrentGeomState"/> 不同）與它的第幾幀（0 起算）。
    /// 給「要逐幀對位」的東西用（2026-11-24：<see cref="BloodlineFamiliar"/> 隨從要踩在宿主肩膀上，肩膀每幀位置不同，
    /// 錨點表是照「動作＋幀」查的）。倒下／趴地／爬起期間播的是 dead 幀，這時 <see cref="IsWakeUpBusy"/> 為 true。
    /// </summary>
    public State CurrentAnimState => _state;
    public int CurrentFrameIndex => _idx;

    /// <summary>
    /// 掛在身上的持續型特效（血統神格特效那三層）現在該不該顯示。
    ///
    /// **白名單**：只有 idle / walk / attack 這三種「站著的動作」才顯示。
    /// 刻意**不寫成「不是 Dead 就顯示」**——之後若加新動作（受傷、施法、被抓住…），
    /// 白名單會讓它預設關閉、不會冒出「特效浮在半空」的意外；確認那個姿勢對得到位再加進來。
    /// </summary>
    /// <summary>
    /// 走路動畫目前播到第幾幀（0-based）；**不是 Walk 狀態時回 -1**。
    /// 給「要跟腳步節奏同步」的效果用（血統的腳步特效）——用「走了多遠」推算會隨移動速度跑掉，
    /// 動畫幀才是腳實際踏地的節奏。
    /// </summary>
    public int WalkFrame => (_state == State.Walk && !IsWakeUpBusy && _walk != null && _walk.Length > 0)
        ? Mathf.Clamp(_idx, 0, _walk.Length - 1) : -1;

    /// <summary>走路動畫的總幀數（一個完整循環）。0 = 這個血統沒有 walk 圖。</summary>
    public int WalkFrameCount => _walk != null ? _walk.Length : 0;

    /// <summary>
    /// 「掛在身上的血統特效」（頭光 BloodlineHalo／光環 Aura／繞行 Orbit／拖尾 Trail／攻擊特效 AttackFx）
    /// 現在該不該顯示。它們**全部讀這一顆**，所以要一起關就只改這裡。
    ///
    /// 兩個條件：
    /// ① 姿勢正常（Idle/Walk/Attack）——躺下/死亡/變身倒地時人都倒了，頭光還浮在原位很怪。
    /// ② 主角沒有被藏起來（<see cref="Dipan.Cutscene.PlayerVisibility"/>）。
    ///    ⚠ 這幾個特效的視覺是**獨立 GameObject**（刻意不做子物件，免得被角色的 localScale/flipX 二次影響），
    ///    所以 PlayerVisibility 的 GetComponentsInChildren 抓不到它們、關不掉 → 主角藏起來了、地上還浮著
    ///    一圈沒有主人的光。劇情 hidePlayer 與卍字進場（LevelEnterManjiController）都會遇到，在這裡一次擋掉。
    ///    （同一家族的前例：AtmosphereController 也是靠 PlayerVisibility.IsHidden 跳過玩家的提燈光圈。）
    /// </summary>
    public bool BodyFxVisible
    {
        get
        {
            if (Dipan.Cutscene.PlayerVisibility.IsHidden) return false;
            var s = GeomState;
            return s == State.Idle || s == State.Walk || s == State.Attack;
        }
    }

    /// <summary>目前姿勢下「可見身體」的高度（世界單位）。取不到回 0。</summary>
    public float VisibleHeight => _visH.TryGetValue(GeomState, out var v) ? v : 0f;

    /// <summary>目前姿勢下「可見身體」的寬度（世界單位）。取不到回 0。趴著時比站著寬（血統變身的血球靠它包住趴姿）。</summary>
    public float VisibleWidth => _visW.TryGetValue(GeomState, out var v) ? v : 0f;

    /// <summary>目前姿勢下「可見框水平中心」相對 transform 的 X 位移（**未翻面**；SpriteRenderer.flipX 時要取負）。趴姿常偏向頭或腳那一邊。</summary>
    public float BodyCenterOffsetX => _visCx.TryGetValue(GeomState, out var v) ? v : 0f;

    /// <summary>目前姿勢下「可見腳底」相對 transform 的 Y 位移（負＝在 transform 下方）。</summary>
    public float FeetOffsetY => _footRel.TryGetValue(GeomState, out var v) ? v : 0f;

    /// <summary>目前姿勢下「可見身體中心」相對 transform 的 Y 位移。</summary>
    public float BodyCenterOffsetY => FeetOffsetY + VisibleHeight * 0.5f;

    /// <summary>
    /// 依血統載入各動作的幀。fps≤0 用 12、referenceSpeed≤0 用 5。
    /// <paramref name="targetHeight"/> = 角色站立顯示高度（世界單位，≤0 用 1.95）：依 idle（取不到改 walk）
    /// 的可見像素高度自動換算 idle 的縮放(tileSize)；walk/attack 再各自依「體積尺度」對齊 idle
    /// （<see cref="PlayerSpriteLibrary.GetActionSize"/>），消除 AutoSprite 各動作大小落差；dead 用 idle 的縮放、不正規化（躺姿本來就矮）。
    /// </summary>
    /// <param name="bodyScale">
    /// 體型倍率（1 = 原樣）。只用來決定 sprite 的 pivot——放大時讓**可見腳底留在原位、只往上長**，
    /// 而不是置中 pivot 那樣上下同時長（1.5 倍會讓腳往下沉快半格）。
    /// 顯示大小本身是靠 <paramref name="targetHeight"/> 控制（呼叫端已經把倍率乘進去了）。
    /// </param>
    public void Setup(string bloodline, float fps, float referenceSpeed, float targetHeight = 1.95f,
                      float bodyScale = 1f)
    {
        _sr = GetComponent<SpriteRenderer>();
        BaseFps = fps > 0f ? fps : 12f;
        ReferenceSpeed = referenceSpeed > 0f ? referenceSpeed : 5f;
        if (targetHeight <= 0f) targetHeight = 1.95f;

        var lib = PlayerSpriteLibrary.Instance;

        // 顯示縮放（idle 可見高度換算＋walk/attack 體積正規化）抽到 ResolveTiles，變身預熱也用同一支（PROBLEMS E47）。
        ResolveTiles(lib, bloodline, targetHeight, out float tileSize, out float walkTile, out float attackTile);
        if (bodyScale <= 0.01f) bodyScale = 1f;
        _idle = lib.GetFrames(bloodline, "idle", tileSize, bodyScale);
        _walk = lib.GetFrames(bloodline, "walk", walkTile, bodyScale);
        _dead = lib.GetFrames(bloodline, "dead", tileSize, bodyScale);
        _attack = lib.GetFrames(bloodline, "attack", attackTile, bodyScale);
        // 蟄伏三組：離線對齊在 idle 畫布上 ⇒ 用 idle 的縮放（pivot 也跟 idle，見 PlayerSpriteLibrary.PivotStateOf）。沒圖＝null＝這個血統沒有蟄伏。
        _dormantIn = lib.GetFrames(bloodline, PlayerSpriteLibrary.DormantIn, tileSize, bodyScale);
        _dormantLoop = lib.GetFrames(bloodline, PlayerSpriteLibrary.DormantLoop, tileSize, bodyScale);
        _dormantOut = lib.GetFrames(bloodline, PlayerSpriteLibrary.DormantOut, tileSize, bodyScale);   // 選配（該隱化血）
        _dormantBurst = lib.GetFrames(bloodline, PlayerSpriteLibrary.DormantBurst, tileSize, bodyScale);
        _dormantPending = false; _dormantLooping = false; _dormantOutPlaying = false; _dormantLoopTime = 0f;
        _dormantHoldSec = Dipan.Gacha.BloodlineTable.DormantHoldSecondsOf(bloodline);   // 表B 47 欄（同 AttackReleaseFrame 依外型資料夾查）

        // 【過渡期】角色取樣密度對齊背景（mipMapBias），見 CharacterMipBias 檔頭；背景解析度提上來後可拿掉這四行。
        CharacterMipBias.Register(_idle, transform);
        CharacterMipBias.Register(_walk, transform);
        CharacterMipBias.Register(_dead, transform);
        CharacterMipBias.Register(_attack, transform);
        CharacterMipBias.Register(_dormantIn, transform);
        CharacterMipBias.Register(_dormantLoop, transform);
        CharacterMipBias.Register(_dormantOut, transform);
        CharacterMipBias.Register(_dormantBurst, transform);

        // 各動作的可見幾何（給特效對位用）。與 GetFrames 用同一組 tileSize，算出來才對得上。
        _visH.Clear(); _footRel.Clear(); _visW.Clear(); _visCx.Clear();
        _shadow.Clear();
        _cageCached = false;   // 換血統外型後骨牢錨點要重算（見 TryGetCageAnchorLocal）
        _shadow[State.Idle]   = lib.GetShadowAnchor(bloodline, "idle");
        _shadow[State.Walk]   = lib.GetShadowAnchor(bloodline, "walk");
        _shadow[State.Dead]   = lib.GetShadowAnchor(bloodline, "dead");
        _shadow[State.Attack] = lib.GetShadowAnchor(bloodline, "attack");
        if (HasDormant) _shadow[State.Dormant] = lib.GetShadowAnchor(bloodline, PlayerSpriteLibrary.DormantLoop);
        CacheGeometry(lib, bloodline, "idle", State.Idle, tileSize, bodyScale);
        CacheGeometry(lib, bloodline, "walk", State.Walk, walkTile, bodyScale);
        CacheGeometry(lib, bloodline, "dead", State.Dead, tileSize, bodyScale);
        CacheGeometry(lib, bloodline, "attack", State.Attack, attackTile, bodyScale);
        if (HasDormant) CacheGeometry(lib, bloodline, PlayerSpriteLibrary.DormantLoop, State.Dormant, tileSize, bodyScale);   // 幾何＝肉球

        // 出手幀（表B AttackReleaseFrame，留空＝第 1 張）。依外型資料夾查表——人類 Base 不經過 BloodlineSystem.ApplyTo，
        // 由這裡自己查才不會漏。2026-12-07 前這裡是「從圖自動算起播幀／結束幀」，已退役（見 PlayerSpriteLibrary）。
        _releaseSetting = Dipan.Gacha.BloodlineTable.AttackReleaseFrameOf(bloodline);
        _attackPhase = AttackPhase.None;

        if (_idle == null && _walk != null) { _idle = _walk; if (!_shadow[State.Idle].ok) _shadow[State.Idle] = _shadow[State.Walk]; }   // 沒給 idle 就用 walk 當待機後備

        _hasAny = _idle != null || _walk != null || _dead != null || _attack != null;
        if (!_hasAny)
        {
            Debug.LogWarning($"[PlayerAnimator] 血統「{bloodline}」找不到任何外型圖。" +
                "確認圖放在 GameAssets/Main/Characters/SequenceImage/<血統>/<idle|walk|dead>/ 下，" +
                "且已執行 Project Tools → Sync Map Assets。");
            return;
        }

        _state = State.Idle;
        _idx = 0; _timer = 0f; _oneShotDone = false;
        ApplyFrame();
    }

    // 算某動作的可見幾何：可見高 = 可見框高 × tileSize；腳底位移 = (可見底緣比例 − pivot) × tileSize。
    void CacheGeometry(PlayerSpriteLibrary lib, string bloodline, string state, State key,
                       float stateTile, float bodyScale)
    {
        if (!ComputeGeometry(lib, bloodline, state, key == State.Dead, stateTile, bodyScale,
                             out float visW, out float visH, out float footRel, out float centerX)) return;
        _visH[key] = visH;
        _visW[key] = visW;
        _footRel[key] = footRel;
        _visCx[key] = centerX;
    }

    /// <summary>
    /// 一個動作的可見幾何（純計算，<see cref="CacheGeometry"/> 與 <see cref="TryPredictLyingGeometry"/> 共用，算法只有這一份）。
    /// <paramref name="lastFrame"/>＝量最後一幀（Dead 用：最後一幀才是趴姿）。
    /// 輸出：可見寬高、可見腳底相對 transform 的 Y 位移、可見框水平中心相對 transform 的 X 位移（**未翻面**）。
    /// </summary>
    static bool ComputeGeometry(PlayerSpriteLibrary lib, string bloodline, string state, bool lastFrame,
                                float stateTile, float bodyScale,
                                out float visW, out float visH, out float footRel, out float centerX)
    {
        visW = visH = footRel = centerX = 0f;
        if (lib == null || !lib.TryGetVisibleBox(bloodline, state, out var size, out var offset, out var canvas)) return false;
        float fy = PlayerSpriteLibrary.VisibleBottomFraction(size, offset, canvas);
        // sprite 的 pivot 是用第一幀算的（GetFrames 同一套），這裡不能變；蟄伏三組的 pivot 跟 idle 走（PlayerSpriteLibrary.PivotStateOf）。
        float pivotFy = fy;
        string pivotState = PlayerSpriteLibrary.PivotStateOf(state);
        if (pivotState != state && lib.TryGetVisibleBox(bloodline, pivotState, out var psize, out var poffset, out var pcanvas))
            pivotFy = PlayerSpriteLibrary.VisibleBottomFraction(psize, poffset, pcanvas);
        float pivotY = PlayerSpriteLibrary.FootPivotY(pivotFy, bodyScale);

        // Dead（倒下／趴著／爬起期間的幾何）改量**最後一幀＝趴姿**（2026-11-09）：
        // dead 的第一幀還站著，用它算的「身體中心」是站姿的半身高——人已經趴在地上，
        // 喝藥變身的特效（BodyCenterWorldPos）就會飄在趴著的身體上方（作者回報「爆炸比玩家高一些」）。
        if (lastFrame && lib.TryGetVisibleBoxLastFrame(bloodline, state, out var lsize, out var loffset, out var lcanvas))
        {
            size = lsize;
            offset = loffset;
            fy = PlayerSpriteLibrary.VisibleBottomFraction(lsize, loffset, lcanvas);
        }
        visH = size.y * stateTile;
        visW = size.x * stateTile;
        footRel = (fy - pivotY) * stateTile;
        centerX = offset.x * stateTile;
        return true;
    }

    /// <summary>
    /// **還沒換過去之前**先算出某個血統趴在地上時的可見幾何（2026-12-11，血統變身的血球要同時包住新舊兩個外型）。
    /// 跟 <see cref="Setup"/> 換過去之後量到的是**同一套算法、同一組縮放**，所以兩邊一定相等。
    /// <paramref name="targetHeight"/>／<paramref name="bodyScale"/> 要跟 SetBloodline 給 Setup 的一樣
    /// （＝CharacterWorldHeight × 新體型、新體型）。量不到（沒圖）回 false。
    /// </summary>
    public static bool TryPredictLyingGeometry(string bloodline, float targetHeight, float bodyScale,
                                               out float width, out float height, out float feetOffsetY, out float centerOffsetX)
    {
        width = height = feetOffsetY = centerOffsetX = 0f;
        var lib = PlayerSpriteLibrary.Instance;
        if (lib == null || string.IsNullOrEmpty(bloodline)) return false;
        if (bodyScale <= 0.01f) bodyScale = 1f;
        ResolveTiles(lib, bloodline, targetHeight, out float tileSize, out _, out _);
        return ComputeGeometry(lib, bloodline, "dead", true, tileSize, bodyScale,
                               out width, out height, out feetOffsetY, out centerOffsetX);
    }

    // 逐動作尺度正規化助手：讓某動作的顯示縮放(tileSize)使其「體積尺度」= idle 的體積尺度。
    // 尺度算不出來（沒圖／全透明）就用 idle 的縮放，行為同改動前的退路。
    /// <summary>
    /// 各動作的顯示縮放（tileSize）。<see cref="Setup"/> 與變身預熱（<see cref="PlayerSpriteLibrary.PrewarmRoutine"/>）共用，
    /// 兩邊算出來的值一定相同 ⇒ 預熱時建好的 Sprite 會被 Setup 的快取命中（PROBLEMS E47）。
    /// </summary>
    public static void ResolveTiles(PlayerSpriteLibrary lib, string bloodline, float targetHeight,
                                    out float tileSize, out float walkTile, out float attackTile)
    {
        // 自動換算顯示縮放：用 idle（取不到改 walk）的「可見高度」把幀放大到 targetHeight 世界高。
        // box.size.y 是世界單位 @ tileSize 1（= 可見像素 / 256）；tileSize = targetHeight / box.size.y。
        if (targetHeight <= 0f) targetHeight = 1.95f;
        tileSize = 1f;
        if (lib.TryGetVisibleBox(bloodline, "idle", out var vbox, out _) && vbox.y > 0.0001f)
            tileSize = targetHeight / vbox.y;
        else if (lib.TryGetVisibleBox(bloodline, "walk", out var wbox, out _) && wbox.y > 0.0001f)
            tileSize = targetHeight / wbox.y;
        tileSize = Mathf.Clamp(tileSize, 0.1f, 30f);

        // 逐動作尺度正規化：walk/attack 對齊 idle 的「體積尺度」（掃全幀取中位數的 √(高×√面積)，見
        // PlayerSpriteLibrary.GetActionSize），消除 AutoSprite 各動作大小落差；dead 維持躺姿用 idle 縮放、不正規化。
        // ⚠ 以前只對齊「第一幀的可見高度」——Base 的 attack 高度只多 4%、整個人卻粗了 14%，玩家一出手角色就長大
        //   （PROBLEMS G7）。
        float idleSize = StateSize(lib, bloodline, "idle");
        walkTile = StateTile(lib, bloodline, "walk", tileSize, idleSize);
        attackTile = StateTile(lib, bloodline, "attack", tileSize, idleSize);
        // 血統表手填的攻擊大小補正（AttackScale，留空＝1）：體積尺度被大武器騙到時用（PROBLEMS G29，維達爾）。
        // 放在這裡＝Setup 與變身預熱（PlayerSpriteLibrary.PrewarmRoutine）共用，快取鍵一致。
        attackTile = Mathf.Clamp(attackTile * Dipan.Gacha.BloodlineTable.AttackScaleOf(bloodline), 0.1f, 30f);
        // 走路也一樣（表B WalkScale，2026-12-16 太歲：側身走、肉鞭收起來剪影變窄，體積尺度被騙、走路時變高）。
        walkTile = Mathf.Clamp(walkTile * Dipan.Gacha.BloodlineTable.WalkScaleOf(bloodline), 0.1f, 30f);
    }

    static float StateSize(PlayerSpriteLibrary lib, string b, string state)
        => lib.GetActionSize(b, state).Scale;
    static float StateTile(PlayerSpriteLibrary lib, string b, string state, float baseTile, float idleSize)
    {
        float v = StateSize(lib, b, state);
        return (idleSize > 0.0001f && v > 0.0001f) ? Mathf.Clamp(baseTile * (idleSize / v), 0.1f, 30f) : baseTile;
    }

    public bool Has(State s) => FramesFor(s) != null;

    /// <summary>設定當前狀態並餵入當前速度（走路 fps 連動）。沒有對應圖時自動退回。</summary>
    public void SetState(State s, float currentSpeed)
    {
        _currentSpeed = currentSpeed;
        // 動作預覽中：忽略一般狀態切換；真死（Dead）關掉預覽、照常往下走。
        if (PreviewState.HasValue)
        {
            if (s != State.Dead) return;
            PreviewState = null;
            _inPreview = false;
        }
        // 甦醒表演中：忽略一般狀態切換（趴姿/爬起不被 Idle/Walk 蓋掉）；真死（Dead）例外，打斷表演。
        if (IsWakeUpBusy)
        {
            if (s != State.Dead) return;
            CancelWakeUp(invokeDone: false);
        }
        // 蟄伏中：HandleVisuals 每幀塞的 Idle 忽略；任何其他動作＝玩家動了 ⇒ 解除（縮成肉球了就噴爆開），再照常切過去。
        if (IsDormant)
        {
            if (s == State.Idle) return;
            ExitDormant(burst: true);
        }
        s = Resolve(s);
        if (s != _state)
        {
            _state = s;
            _idx = EntryIndex(s); _timer = 0f; _oneShotDone = false;
            // 從別的動作切進 Attack（例：按著開火邊走、停下來）＝直接回到出手幀，不重新舉手（作者 2026-12-07）
            _attackPhase = s == State.Attack ? AttackPhase.Release : AttackPhase.None;
            ApplyFrame();
        }
    }

    /// <summary>進入某狀態時從第幾幀開始。Attack 從出手幀進入（舉手走 <see cref="BeginWindup"/>），其餘都從頭。</summary>
    int EntryIndex(State s)
    {
        if (s != State.Attack || _attack == null || _attack.Length == 0) return 0;
        return ReleaseFrame;
    }

    bool CanDriveAttack => !IsWakeUpBusy && !PreviewState.HasValue && _attack != null && _attack.Length > 0 && _sr != null;

    /// <summary>
    /// 開始舉手（第 1 張起）。之後由 PlayerController 每幀呼叫 <see cref="SetWindupProgress"/> 推進、
    /// 發射那一刻呼叫 <see cref="EnterRelease"/>。
    /// 姿勢表演中、動作預覽中、沒有 attack 圖 ⇒ 回 false（呼叫端就不等、立刻發射）。
    /// </summary>
    public bool BeginWindup()
    {
        ExitDormant(burst: true);   // 攻擊出去＝解除蟄伏（不管有沒有 attack 圖都要解除）
        if (!CanDriveAttack) return false;
        _state = State.Attack;
        _attackPhase = AttackPhase.Windup;
        _idx = 0; _timer = 0f; _oneShotDone = false;
        ApplyFrame();
        return true;
    }

    /// <summary>舉手進度 0～1：第 1 張到出手幀平均分配（1＝出手幀）。只在舉手中有作用。</summary>
    public void SetWindupProgress(float t01)
    {
        if (!IsWindingUp) return;
        int rf = ReleaseFrame;
        int idx = Mathf.Min(rf, Mathf.FloorToInt(Mathf.Clamp01(t01) * (rf + 1)));
        if (idx != _idx) { _idx = idx; ApplyFrame(); }
    }

    /// <summary>
    /// 切到出手幀（發射的那一刻）。舉手中＝舉完；收手中＝跳回出手幀；已經不在攻擊動作＝直接擺出出手姿勢。
    /// 之後按住（<see cref="HoldAtRelease"/>）就停在這張，放開就往後播到最後一張。回傳是否有擺出來。
    /// </summary>
    public bool EnterRelease()
    {
        ExitDormant(burst: true);   // 攻擊出去＝解除蟄伏
        if (!CanDriveAttack) return false;
        _state = State.Attack;
        _attackPhase = AttackPhase.Release;
        _idx = ReleaseFrame; _timer = 0f; _oneShotDone = false;
        ApplyFrame();
        return true;
    }

    /// <summary>取消舉手（這一發作廢：換武器、被控制、開介面…）。不在舉手中就什麼都不做。回 Idle。</summary>
    public void AbortWindup()
    {
        if (!IsWindingUp) return;
        _attackPhase = AttackPhase.None;
        _state = State.Idle; _idx = 0; _timer = 0f; _oneShotDone = false;
        ApplyFrame();
    }

    // ───────────────────────── 甦醒表演（睜眼醒來：趴地 → 倒播 dead 爬起） ─────────────────────────

    /// <summary>
    /// 立即趴地定格（顯示 dead 的最後一幀＝完全倒地），維持到 <see cref="PlayWakeUp"/> 被呼叫。
    /// 沒有 dead 圖（該血統沒給倒地素材）回 false＝不表演，呼叫端直接跳過。
    /// </summary>
    public bool HoldLyingPose()
    {
        ExitDormant(burst: false);
        if (_dead == null || _dead.Length == 0 || _sr == null) return false;
        _lyingHold = true;
        _wakePlaying = false; _wakeDone = null;
        _fallPlaying = false; _fallDone = null;
        _sr.sprite = _dead[_dead.Length - 1];
        return true;
    }

    /// <summary>
    /// 「姿勢表演」（倒下／趴地／爬起）改用不受 <c>Time.timeScale</c> 影響的時間推進。
    ///
    /// 給**暫停播放**的演出用：血統變身全程 <c>timeScale=0</c>，不切成 unscaled 的話
    /// 角色會倒到一半凍住、整段演出停擺（見 <c>Dipan.Gacha.BloodlineTransformFxRunner</c>）。
    ///
    /// ⚠ 只影響姿勢表演這三段。一般走路/待機/攻擊動畫**仍然吃 <c>Time.deltaTime</c>**——
    /// 那些在遊戲暫停時本來就該停（背包開著角色還在原地踏步很怪）。
    /// 由演出的持有者負責開關（開頭設 true、收尾 finally 設回 false）。
    /// </summary>
    [System.NonSerialized] public bool UnscaledPose;

    /// <summary>姿勢表演本幀要推進多少秒（依 <see cref="UnscaledPose"/> 二選一）。</summary>
    float PoseDt => UnscaledPose ? Time.unscaledDeltaTime : Time.deltaTime;

    /// <summary>
    /// 中止目前的表演（倒下／趴地／爬起），角色回 Idle。表演的回呼**不會**被觸發。
    /// 給演出被外力打斷時收尾用——不叫的話 <c>_lyingHold</c> 會一直是 true、
    /// <c>IsWakeUpBusy</c> 恆真、SetState 全被忽略，角色會永遠定格在趴姿。
    /// 沒在表演中則什麼都不做。
    /// </summary>
    public void CancelPose()
    {
        if (!IsWakeUpBusy) return;
        CancelWakeUp(invokeDone: false);
    }

    /// <summary>
    /// 正播 dead（第 0 幀 → 最後一幀）＝倒下動畫，**播完轉成趴地定格**（不是回 Idle），
    /// 接著回呼 onDone。這是 <see cref="PlayWakeUp"/> 的鏡像，給「血統變身」這種
    /// 「倒下 → 演出 → 爬起」的表演用。
    ///
    /// ⚠ 與 <c>SetState(State.Dead)</c> 的差別：那個會被 PlayerController 每幀的 HandleVisuals
    /// 塞回 Idle/Walk 蓋掉（只有真死 <c>_isDead</c> 才會 return 在它之前）；
    /// 這裡走 <see cref="IsWakeUpBusy"/>，SetState 期間全部忽略，所以不會被蓋。
    /// 也不會觸發任何死亡流程（真死是 PlayerController.Die → EndLevel）。
    ///
    /// 沒有 dead 圖時立即回呼（防呆，呼叫端的流程照走、只是沒有倒下動畫）。
    /// </summary>
    /// <param name="fpsMul">速率倍率（>1 更快）。≤0 視為 1。</param>
    public void PlayFallDown(System.Action onDone, float fpsMul = 1f)
    {
        ExitDormant(burst: false);
        _poseFpsMul = fpsMul > 0.01f ? fpsMul : 1f;
        if (_dead == null || _dead.Length == 0 || _sr == null)
        {
            onDone?.Invoke();
            return;
        }
        _lyingHold = false;
        _wakePlaying = false; _wakeDone = null;   // 對稱清除：免得殘留的爬起回呼之後被誤觸發
        _fallPlaying = true;
        _fallIdx = 0;
        _timer = 0f;
        _fallDone = onDone;
        _sr.sprite = _dead[0];
    }

    /// <summary>
    /// 趴地定格中，把 sprite 重新定到「目前這組 dead 幀」的最後一幀。
    ///
    /// **換血統之後一定要呼叫。** 因為 <c>PlayerController.SetBloodline</c> 內部會重跑
    /// <see cref="Setup"/>，把 sprite 換成新血統的 idle 第 0 幀（站姿）；但 <c>_lyingHold</c>
    /// 還是 true，Update 直接 return 不再更新 sprite → 角色會**站著定格不動**。
    /// 不在趴地定格中則什麼都不做。
    /// </summary>
    public void RefreshLyingPose()
    {
        if (!_lyingHold || _dead == null || _dead.Length == 0 || _sr == null) return;
        _sr.sprite = _dead[_dead.Length - 1];
    }

    /// <summary>
    /// 倒播 dead（最後一幀 → 第 0 幀）＝爬起動畫，播完自動回 Idle 並回呼 onDone。
    /// 沒有 dead 圖時直接回 Idle＋立即回呼（防呆）。速率用 BaseFps（與死亡同節奏）。
    /// </summary>
    /// <param name="fpsMul">速率倍率（>1 更快）。≤0 視為 1。</param>
    public void PlayWakeUp(System.Action onDone, float fpsMul = 1f)
    {
        ExitDormant(burst: false);
        _poseFpsMul = fpsMul > 0.01f ? fpsMul : 1f;
        if (_dead == null || _dead.Length == 0 || _sr == null)
        {
            CancelWakeUp(invokeDone: false);
            onDone?.Invoke();
            return;
        }
        _lyingHold = false;
        _fallPlaying = false; _fallDone = null;   // 對稱清除（見 PlayFallDown）
        _wakePlaying = true;
        _wakeIdx = _dead.Length - 1;
        _timer = 0f;
        _wakeDone = onDone;
        _sr.sprite = _dead[_wakeIdx];
    }

    /// <summary>這段表演每幀的秒數（0 = BaseFps 無效，呼叫端要當成立即結束）。</summary>
    float PoseFrameDuration => (BaseFps * _poseFpsMul) <= 0.01f ? 0f : 1f / (BaseFps * _poseFpsMul);

    // 倒下播完 → 轉成趴地定格（維持 IsWakeUpBusy=true，SetState 仍被忽略），再回呼。
    void FinishFallDown()
    {
        _fallPlaying = false;
        _lyingHold = true;
        _timer = 0f;
        if (_dead != null && _dead.Length > 0 && _sr != null) _sr.sprite = _dead[_dead.Length - 1];
        var done = _fallDone; _fallDone = null;
        done?.Invoke();
    }

    // 結束/打斷表演：回 Idle 第 0 幀。invokeDone=true 時觸發播完回呼（倒下與爬起的回呼都會被叫到，
    // 因為「被打斷」對呼叫端而言也是「這段結束了」——不叫的話等在旗標上的協程會永遠卡住）。
    void CancelWakeUp(bool invokeDone)
    {
        _lyingHold = false; _wakePlaying = false; _fallPlaying = false;
        var done = _wakeDone; _wakeDone = null;
        var fallDone = _fallDone; _fallDone = null;
        _poseFpsMul = 1f;
        _state = State.Idle; _idx = 0; _timer = 0f; _oneShotDone = false;
        _attackPhase = AttackPhase.None;
        ApplyFrame();
        // 兩個回呼最多只有一個非 null（三個表演旗標互斥，且 FinishFallDown 交棒時已把 _fallDone 清成 null），
        // 所以這裡不會「同一次取消觸發兩段流程」。寫成兩個都叫是為了不用先判斷現在是哪一段。
        if (invokeDone) { done?.Invoke(); fallDone?.Invoke(); }
    }

    /// <summary>定格（狀態效果「冰凍」，第⑤階段）：停在目前這一幀。由 PlayerController 設定與解除。</summary>
    [System.NonSerialized] public bool Paused;

    void Update()
    {
        if (!_hasAny || Paused) return;

        // 甦醒表演：倒下＝正播 dead（播完轉趴地定格）；趴地定格＝什麼都不做（sprite 已定在倒地幀）；
        // 爬起＝倒播 dead。三者走 PoseDt——預設等同 Time.deltaTime，但演出方把 UnscaledPose 設 true
        // 之後就改吃 unscaled，讓「遊戲暫停播的演出」（血統變身）不會凍住。
        if (_fallPlaying)
        {
            if (_dead == null || _dead.Length == 0) { FinishFallDown(); return; }   // 該血統沒有倒地素材
            float fallDur = PoseFrameDuration;
            if (fallDur <= 0f) { FinishFallDown(); return; }
            _timer += PoseDt;
            while (_timer >= fallDur)
            {
                _timer -= fallDur;
                if (_fallIdx < _dead.Length - 1) _fallIdx++;
                else { FinishFallDown(); return; }   // 正播到最後一幀 → 轉趴地定格
            }
            _sr.sprite = _dead[Mathf.Clamp(_fallIdx, 0, _dead.Length - 1)];
            return;
        }
        if (_lyingHold) return;
        if (_wakePlaying)
        {
            float dur = PoseFrameDuration;
            if (dur <= 0f) { CancelWakeUp(invokeDone: true); return; }
            _timer += PoseDt;
            while (_timer >= dur)
            {
                _timer -= dur;
                if (_wakeIdx > 0) _wakeIdx--;
                else { CancelWakeUp(invokeDone: true); return; }   // 倒播到第 0 幀 → 起身完成，回 Idle
            }
            _sr.sprite = _dead[Mathf.Clamp(_wakeIdx, 0, _dead.Length - 1)];
            return;
        }

        if (PreviewState.HasValue) { ExitDormant(burst: false); UpdatePreview(PreviewState.Value); return; }
        if (_inPreview)
        {
            // 剛關掉預覽：回 Idle，下一幀起交還 PlayerController.HandleVisuals。
            _inPreview = false;
            _state = State.Idle; _idx = 0; _timer = 0f; _oneShotDone = false;
            _attackPhase = AttackPhase.None;
            ApplyFrame();
        }

        if (_state == State.Dormant) { TickDormant(); return; }

        var frames = FramesFor(_state);
        if (frames == null || frames.Length == 0) return;
        if (_dormantPending && _state == State.Idle && frames.Length == 1) { EnterDormant(); return; }   // 單張 idle：沒有「回到第 1 張」可等
        if (frames.Length == 1) { ApplyFrame(); return; }

        bool loop = IsLooping(_state);
        if (!loop && _oneShotDone) return;   // 一次性已定格在最後一幀

        // 攻擊：舉手由 PlayerController 推進（這裡不動）；停在出手幀＝按住中，不推進。
        if (_state == State.Attack)
        {
            if (_attackPhase == AttackPhase.Windup) return;
            if (HoldAtRelease && _idx <= ReleaseFrame) { _idx = ReleaseFrame; _timer = 0f; ApplyFrame(); return; }
        }

        float fps = BaseFps;
        if (_state == State.Walk && ReferenceSpeed > 0.01f)
            fps = BaseFps * Mathf.Clamp(_currentSpeed / ReferenceSpeed, MinMul, 1f);
        else if (_state == State.Attack)
            fps = BaseFps * Mathf.Max(0.05f, AttackFpsMul);
        if (fps <= 0.01f) return;

        float frameDur = 1f / fps;
        _timer += Time.deltaTime;
        while (_timer >= frameDur)
        {
            _timer -= frameDur;
            if (loop)
            {
                _idx = (_idx + 1) % frames.Length;
                // 已預約蟄伏：idle 循環回到第 1 張的那一刻接 dormant_in（它開頭 3 張是從 idle 第 1 張交叉過去的）
                if (_idx == 0 && _dormantPending && _state == State.Idle) { EnterDormant(); return; }
            }
            else
            {
                if (_idx < frames.Length - 1) _idx++;   // Attack 也一律播到最後一張（多餘的幀砍圖，不設結束幀）
                else { _oneShotDone = true; break; }   // 停在最後一幀
            }
        }
        ApplyFrame();
    }

    /// <summary>動作預覽的每幀推進（規則見 <see cref="PreviewState"/> 上方註解）。</summary>
    void UpdatePreview(State s)
    {
        var frames = FramesFor(s);
        if (frames == null || frames.Length == 0) return;   // 這個血統沒有這個動作：維持原畫面（面板會提示）

        // 剛開預覽、換了預覽動作、或 Setup（換血統）把狀態重設過 → 從第 0 幀重新開始
        if (!_inPreview || _state != s)
        {
            _inPreview = true;
            _state = s; _idx = 0; _timer = 0f; _previewHold = 0f; _oneShotDone = false;
            ApplyFrame();
            return;
        }
        if (frames.Length == 1) { ApplyFrame(); return; }

        // 一次性動作停在最後一幀中：停滿 PreviewEndHold 再從頭
        if (_oneShotDone)
        {
            _previewHold += Time.deltaTime;
            if (_previewHold < PreviewEndHold) return;
            _oneShotDone = false; _previewHold = 0f; _idx = 0; _timer = 0f;
            ApplyFrame();
            return;
        }

        // 速度：walk 用滿速（預覽時多半站著不動，照實戰會被速度連動壓到 MinMul）；attack 照實戰倍率
        float fps = BaseFps;
        if (s == State.Attack) fps = BaseFps * Mathf.Max(0.05f, AttackFpsMul);
        if (fps <= 0.01f) return;

        bool loop = s == State.Idle || s == State.Walk;
        float frameDur = 1f / fps;
        _timer += Time.deltaTime;
        while (_timer >= frameDur)
        {
            _timer -= frameDur;
            if (loop) _idx = (_idx + 1) % frames.Length;
            else if (_idx < frames.Length - 1) _idx++;
            else { _oneShotDone = true; _previewHold = 0f; _timer = 0f; break; }
        }
        ApplyFrame();
    }

    void ApplyFrame()
    {
        if (_sr == null) return;
        var frames = FramesFor(_state);
        if (frames == null || frames.Length == 0) return;
        if (_idx >= frames.Length) _idx = frames.Length - 1;
        _sr.sprite = frames[_idx];
    }

    // Idle/Walk 循環播；Dead 與 Attack 一次性（播完定格在最後一幀）。
    // ⚠ Attack 曾經是循環的，那是錯的——實測七組素材的「最後一幀 → 第 1 幀」接縫差異達 23~52%，
    // 而相鄰幀平均只有 3~20%（只有 Base 是無縫的），也就是說這些攻擊動畫天生有起有收、不是循環動畫，
    // 硬循環會每播完一輪跳接一次。idle 則全部都是無縫的（接縫 0.4~3%），循環正確。
    bool IsLooping(State s) => s == State.Idle || s == State.Walk;

    State Resolve(State s)
    {
        if (Has(s)) return s;
        // 一次性動作沒圖 → 退回 Idle；走路沒圖 → 退回 Idle
        return State.Idle;
    }

    Sprite[] FramesFor(State s)
    {
        switch (s)
        {
            case State.Walk: return _walk;
            case State.Dead: return _dead;
            case State.Attack: return _attack;
            case State.Dormant: return _dormantOutPlaying ? _dormantOut : (_dormantLooping ? _dormantLoop : _dormantIn);
            default: return _idle;
        }
    }
}
