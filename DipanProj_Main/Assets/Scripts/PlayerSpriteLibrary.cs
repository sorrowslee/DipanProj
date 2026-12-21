using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Collections;
using Dipan.MapRuntime;   // 玩家外型走「地圖素材管線」(catalog + StreamingAssets)，與怪物同套

/// <summary>
/// 玩家外型素材庫（路線 B：程式逐格動畫，零 prefab/Animator）。與 <see cref="MonsterSpriteLibrary"/> 同模式，
/// 只是換成「血統(bloodline) + 動作」當鍵——方便「血統換外型」。
///
/// 慣例：每個血統一個資料夾、每個動作一個子資料夾、單張 PNG 一幀：
///   GameAssets/Main/Characters/SequenceImage/&lt;血統&gt;/idle/idle_01.png ...
///                                            /walk/walk_01.png ...
///                                            /dead/dead_01.png ...（一次性）
/// 「Base」= 預設初始外型。同步工具把每個動作葉資料夾收成一筆 catalog item（category=Characters）。
///
/// 懶漢單例：第一次存取 <see cref="Instance"/> 自動載入 catalog 一次。
/// </summary>
public class PlayerSpriteLibrary
{
    public const string Marker = "Characters/SequenceImage/";

    static PlayerSpriteLibrary _instance;
    public static PlayerSpriteLibrary Instance
    {
        get
        {
            if (_instance == null) { _instance = new PlayerSpriteLibrary(); _instance.Load(); }
            return _instance;
        }
    }

    /// <summary>進入 Play 模式時丟掉單例（已關 Domain Reload；否則 static 快取會回傳上一輪被銷毀的 sprite → 角色只剩影子/不見）。由 PlayModeStaticReset 呼叫。</summary>
    public static void ResetForPlayMode() => _instance = null;

    readonly Dictionary<string, CatalogItem> _byTail = new Dictionary<string, CatalogItem>();   // "<血統>/<state>"(小寫)
    readonly Dictionary<string, Sprite[]> _frameCache = new Dictionary<string, Sprite[]>();
    MapSpriteLoader _loader;

    void Load()
    {
        var catalog = CatalogLoader.Load(out string assetRoot);
        _loader = new MapSpriteLoader(assetRoot);

        int n = 0;
        foreach (var item in catalog.items)
        {
            if (item == null || string.IsNullOrEmpty(item.id)) continue;
            int idx = item.id.IndexOf(Marker, System.StringComparison.Ordinal);
            if (idx < 0) continue;
            string tail = item.id.Substring(idx + Marker.Length).ToLowerInvariant();   // "<血統>/<state>"
            _byTail[tail] = item;
            n++;
        }
        Debug.Log($"[PlayerSpriteLibrary] 索引 {n} 筆玩家外型素材。");
    }

    static string Key(string bloodline, string state)
        => $"{(bloodline ?? "").Trim().ToLowerInvariant()}/{(state ?? "").Trim().ToLowerInvariant()}";

    static readonly string[] PrewarmStates = { "idle", "walk", "attack", "dead", DormantIn, DormantLoop, DormantOut, DormantBurst };

    // ── 「蟄伏」（idle 一陣子後播的特殊動作，2026-12-16 太歲第一個用）──
    // 資料夾有這三個就自動啟用（不用填表）：dormant_in（進入，播一次）→ dormant_loop（循環）；dormant_burst＝解除時疊在原位的爆開特效。
    // ⚠ 這三組圖是**離線對齊在 idle 的畫布上**烘出來的（腳底、中心都對 idle 第 1 幀），所以顯示縮放用 idle 的、
    //   pivot 也用 **idle 的**（<see cref="PivotStateOf"/>）——不能各自用自己第一幀量：肉球的底緣比腳高，
    //   體型≠1（太歲 1.56）時各算各的 pivot 會讓肉球整顆上下錯位。
    public const string DormantIn = "dormant_in";
    public const string DormantLoop = "dormant_loop";
    public const string DormantBurst = "dormant_burst";
    // 選配第四組（2026-12-20，該隱化血第一個用）：dormant_out＝醒來的過場（通常是 dormant_in 倒播），蟄伏自動醒來（表B DormantHoldSeconds）時播完才回 idle。
    // 沒有這組＝自動醒來直接切回 idle。一樣對齊 idle 畫布、縮放與 pivot 跟 idle。
    public const string DormantOut = "dormant_out";

    /// <summary>某動作的腳底 pivot 要拿哪個動作的可見框來算。蟄伏三組一律跟 idle 走（見上方註解），其餘用自己。</summary>
    public static string PivotStateOf(string state)
    {
        string s = (state ?? "").Trim().ToLowerInvariant();
        return (s == DormantIn || s == DormantLoop || s == DormantOut || s == DormantBurst) ? "idle" : state;
    }

    /// <summary>
    /// **分幀預熱**某血統的外型（2026-11-09，PROBLEMS E47）：把 <see cref="PlayerAnimator.Setup"/> 會用到的重活先做掉——
    /// ① 每一幀 PNG 讀檔＋解碼（<c>MapSpriteLoader.GetFrameTexture</c>，512×512＋mipmap，一張約數毫秒）、
    /// ② 各動作的體積尺度、可見框、攻擊起訖幀（都要 GetPixels32 掃全部幀）。
    /// 這些結果本來就有快取，所以預熱完之後 Setup 只剩建 Sprite，換外型那一幀不再卡。
    ///
    /// 為什麼要：喝藥變身在「煙最濃」那一刻才呼叫 SetBloodline，一個三階血統 4 個動作約 80 幀 512px 圖，
    /// 全部同步讀檔＋解碼＋掃像素擠在同一幀 ⇒ 畫面整個停住（作者 2026-11-09 回報）。
    /// 讀檔解碼每幀最多花 <paramref name="frameBudgetMs"/> 毫秒（用真實時間量，遊戲暫停中照樣跑）；
    /// 統計那幾項各占一幀。中途被打斷沒關係：沒做完的部分 Setup 會照舊同步補做（＝原本的行為）。
    /// </summary>
    public IEnumerator PrewarmRoutine(string bloodline, float targetHeight = 0f, float bodyScale = 1f, float frameBudgetMs = 6f)
    {
        if (string.IsNullOrEmpty(bloodline) || _loader == null) yield break;
        var sw = System.Diagnostics.Stopwatch.StartNew();

        // ① 讀檔＋解碼（最重的一段，按時間預算切）
        foreach (var st in PrewarmStates)
        {
            if (!_byTail.TryGetValue(Key(bloodline, st), out var item) || item == null) continue;
            if (item.IsAnimated)
            {
                foreach (var f in item.frames)
                {
                    _loader.GetFrameTexture(f);
                    if (sw.Elapsed.TotalMilliseconds >= frameBudgetMs) { yield return null; sw.Restart(); }
                }
            }
            else
            {
                _loader.GetTexture(item);
                if (sw.Elapsed.TotalMilliseconds >= frameBudgetMs) { yield return null; sw.Restart(); }
            }
        }

        // ② 各種統計（每項一幀；貼圖都在快取裡了，只剩掃像素）
        foreach (var st in PrewarmStates)
        {
            if (!_byTail.ContainsKey(Key(bloodline, st))) continue;
            GetActionSize(bloodline, st);
            yield return null;
            TryGetVisibleBox(bloodline, st, out _, out _);
            yield return null;
        }
        TryGetVisibleBoxLastFrame(bloodline, "dead", out _, out _, out _);   // 趴姿幾何（PlayerAnimator.CacheGeometry 的 Dead）
        yield return null;

        // ③ 建 Sprite（2026-11-09 第二輪）：Sprite.Create 預設產 Tight 網格，512px 圖一張就要好幾毫秒——只預熱前兩段時還是卡，主因在這。
        //    tileSize 用跟 Setup 同一支 PlayerAnimator.ResolveTiles、pivot 用同一支 FootPivotFor ⇒ 快取鍵完全相同，
        //    換外型時 GetFrames 全部命中。沒給目標高度就算不出 tileSize，這段跳過（交給 Setup 當場建）。
        if (targetHeight <= 0f) yield break;
        if (bodyScale <= 0.01f) bodyScale = 1f;
        PlayerAnimator.ResolveTiles(this, bloodline, targetHeight, out float tile, out float walkTile, out float attackTile);
        sw.Restart();
        foreach (var st in PrewarmStates)
        {
            if (!_byTail.TryGetValue(Key(bloodline, st), out var item) || item == null || !item.IsAnimated) continue;
            float t = st == "walk" ? walkTile : st == "attack" ? attackTile : tile;
            float pivotY = FootPivotFor(bloodline, st, bodyScale);
            foreach (var f in item.frames)
            {
                _loader.GetFrameSprite(f, t, pivotY);
                if (sw.Elapsed.TotalMilliseconds >= frameBudgetMs) { yield return null; sw.Restart(); }
            }
        }
    }

    /// <summary>這個血統有沒有這個動作的圖（防呆判斷用）。</summary>
    public bool Has(string bloodline, string state)
    {
        string k = Key(bloodline, state);
        if (_frameCache.ContainsKey(k)) return _frameCache[k] != null;
        return _byTail.ContainsKey(k);
    }

    /// <summary>
    /// 取某血統某動作的幀（依序）。單張資料夾 → 長度 1（靜態姿勢）；找不到回 null。結果快取。
    /// <paramref name="tileSize"/> 決定顯示大小（PPU=256/tileSize）：256px 幀以 tileSize=1 → 1 世界單位，
    /// 用較大值把低解析度的圖放大到想要的角色尺寸（見 PlayerAnimator 的自動換算）。
    /// </summary>
    /// <param name="bodyScale">
    /// 體型倍率（1 = 原樣）。&gt;1 時會把 sprite 的 pivot 往下移，讓**可見腳底維持在體型 1 時的位置、
    /// 只往上長**——不然置中 pivot 會讓角色上下同時長，1.5 倍等於腳往下沉快半格（看起來像陷進地板）。
    /// <b>bodyScale = 1 時完全不動 pivot</b>，行為與改動前一模一樣。
    /// </param>
    public Sprite[] GetFrames(string bloodline, string state, float tileSize = 1f, float bodyScale = 1f)
    {
        string tail = Key(bloodline, state);
        if (bodyScale <= 0.01f) bodyScale = 1f;
        string cacheKey = $"{tail}|{tileSize}|{bodyScale}";
        if (_frameCache.TryGetValue(cacheKey, out var cached)) return cached;

        Sprite[] frames = null;
        if (_byTail.TryGetValue(tail, out var item) && _loader != null)
        {
            if (item.IsAnimated)
            {
                // 逐幀從 loader 取「已套好腳底 pivot」的 sprite（各幀各自快取）。
                // 以前是先建一套置中 pivot 的、bodyScale≠1 再整套重建一次——Sprite.Create（Tight 網格）在 512px 圖上很貴，
                // 等於白做一倍；而且逐幀快取才能讓變身預熱分幀先建好（PROBLEMS E47）。輸出的 sprite 與舊寫法完全相同。
                float pivotY = FootPivotFor(bloodline, state, bodyScale);
                frames = new Sprite[item.frames.Count];
                for (int i = 0; i < frames.Length; i++)
                {
                    frames[i] = _loader.GetFrameSprite(item.frames[i], tileSize, pivotY);
                    if (frames[i] == null) { frames = null; break; }
                }
            }
            else
            {
                var sp = _loader.GetWholeSprite(item, tileSize);
                if (sp != null) frames = new[] { sp };
                frames = ApplyFootPivot(frames, bloodline, state, bodyScale);
            }
        }
        _frameCache[cacheKey] = frames;
        return frames;
    }

    /// <summary>
    /// 可見內容底緣佔畫布高的比例（0 = 貼齊畫布底、1 = 貼齊畫布頂）。
    /// ⚠ 一定要除以 <paramref name="canvas"/>.y——早期版本假設畫布恆為 256px 而省略了這一步，
    /// 目前的角色圖剛好全是 256×256 所以算出來一樣，但哪天有人丟一張 512px 的進來就會**靜默算錯**。
    /// </summary>
    public static float VisibleBottomFraction(Vector2 visibleSize, Vector2 visibleOffset, Vector2 canvas)
    {
        float h = canvas.y > 0.0001f ? canvas.y : 1f;
        return 0.5f + (visibleOffset.y - visibleSize.y * 0.5f) / h;
    }

    /// <summary>
    /// 「腳底錨點」的 pivot y。<paramref name="fy"/> 見 <see cref="VisibleBottomFraction"/>。
    /// bodyScale = 1 時回 0.5（＝專案原本的置中 pivot），所以不放大的血統零影響。
    /// </summary>
    public static float FootPivotY(float fy, float bodyScale)
    {
        if (bodyScale <= 0.01f) bodyScale = 1f;
        return Mathf.Clamp(fy - (fy - 0.5f) / bodyScale, -1f, 2f);   // 極端倍率的保險，正常落在 0~0.5
    }

    /// <summary>這個動作在這個體型下的 pivot.y（體型 1 或量不到可見框＝0.5 置中）。與 <see cref="ApplyFootPivot"/> 同一套算法。</summary>
    float FootPivotFor(string bloodline, string state, float bodyScale)
    {
        if (bodyScale <= 0.01f || Mathf.Approximately(bodyScale, 1f)) return 0.5f;
        if (!TryGetVisibleBox(bloodline, PivotStateOf(state), out var size, out var offset, out var canvas)) return 0.5f;
        return FootPivotY(VisibleBottomFraction(size, offset, canvas), bodyScale);
    }

    /// <summary>
    /// 把整組幀改成「腳底錨點」的 pivot：放大時可見腳底留在原位、只往上長。
    ///
    /// 推導：pivot 的 y 以畫布底為 0、頂為 1。令 fy = 可見內容底緣佔畫布高的比例，
    /// 則可見腳底相對 transform 的位移 = (fy − pivotY) × tileSize，而 tileSize 與 bodyScale 成正比。
    /// 要讓這個位移在任何倍率下都等於「倍率 1 時的值」，解出
    ///   pivotY = fy − (fy − 0.5) / bodyScale
    /// bodyScale = 1 時剛好回到 0.5（＝專案原本的置中 pivot），所以**不放大的血統零影響**。
    ///
    /// ⚠ 刻意在這裡就地重建 sprite，而不是去改 <c>MapSpriteLoader</c> 的預設 pivot——
    /// 那支是怪物、地上物、背景共用的，動它等於動全遊戲。Sprite.Create 只是換個描述、不複製貼圖，很便宜。
    /// </summary>
    Sprite[] ApplyFootPivot(Sprite[] frames, string bloodline, string state, float bodyScale)
    {
        if (frames == null || frames.Length == 0) return frames;
        if (Mathf.Approximately(bodyScale, 1f)) return frames;
        if (!TryGetVisibleBox(bloodline, PivotStateOf(state), out var size, out var offset, out var canvas)) return frames;

        float fy = VisibleBottomFraction(size, offset, canvas);
        float pivotY = FootPivotY(fy, bodyScale);

        var outFrames = new Sprite[frames.Length];
        for (int i = 0; i < frames.Length; i++)
        {
            var f = frames[i];
            if (f == null) { outFrames[i] = null; continue; }
            outFrames[i] = Sprite.Create(f.texture, f.rect, new Vector2(0.5f, pivotY), f.pixelsPerUnit);
        }
        return outFrames;
    }

    /// <summary>
    /// 取某血統某動作（代表幀＝該動作第一幀）的「不透明像素貼合框」：size/offset 為世界單位 @ PPU 256
    /// （tileSize 1）。用來把不同解析度/留白的圖換算成一致的角色顯示高度。沿用 MapSpriteLoader.GetAlphaLocalBox。
    /// </summary>
    public bool TryGetVisibleBox(string bloodline, string state, out Vector2 size, out Vector2 offset)
        => TryGetVisibleBox(bloodline, state, out size, out offset, out _);

    /// <summary>同上，另外吐出整張畫布的世界尺寸（算「可見內容佔畫布比例」時要用）。</summary>
    public bool TryGetVisibleBox(string bloodline, string state, out Vector2 size, out Vector2 offset,
                                 out Vector2 canvas)
    {
        size = default; offset = default; canvas = Vector2.one;
        string tail = Key(bloodline, state);
        if (_loader == null || !_byTail.TryGetValue(tail, out var item)) return false;
        var box = _loader.GetAlphaLocalBox(item, 1f);
        if (!box.ok) return false;
        size = box.size;
        offset = box.offset;
        if (box.canvas.y > 0.0001f) canvas = box.canvas;
        return true;
    }

    /// <summary>
    /// 同 <see cref="TryGetVisibleBox(string,string,out Vector2,out Vector2,out Vector2)"/>，但量的是動作的**最後一幀**（2026-11-09）。
    /// dead 的第一幀還站著、最後一幀才是趴姿；倒地／趴著期間的身體中心要用這個（PlayerAnimator.CacheGeometry）。單張圖＝同一張。
    /// </summary>
    public bool TryGetVisibleBoxLastFrame(string bloodline, string state, out Vector2 size, out Vector2 offset, out Vector2 canvas)
    {
        size = default; offset = default; canvas = Vector2.one;
        if (_loader == null || !_byTail.TryGetValue(Key(bloodline, state), out var item) || item == null) return false;
        if (!item.IsAnimated || item.frames == null || item.frames.Count == 0)
            return TryGetVisibleBox(bloodline, state, out size, out offset, out canvas);
        var box = _loader.GetFrameAlphaBox(item.frames[item.frames.Count - 1], 1f);
        if (!box.ok) return false;
        size = box.size; offset = box.offset;
        if (box.canvas.y > 0.0001f) canvas = box.canvas;
        return true;
    }

    // ─────────────────── 影子錨點：表優先、沒有就用同一條演算法當場算 ───────────────────

    readonly Dictionary<string, ShadowAnchorPx> _shadowAnchor = new Dictionary<string, ShadowAnchorPx>();

    /// <summary>
    /// 某血統某動作的影子錨點（像素、畫布座標；見 <see cref="ShadowAnchorPx"/>）。
    /// 先查 ShadowAnchorTable.csv（Key = Characters/&lt;血統&gt;/&lt;動作&gt;），沒有這列就用 <see cref="ShadowAnchorMath"/>
    /// 掃這個動作的全部幀當場算（與編輯器工具同一條路徑）。結果快取；沒圖回 ok=false。
    /// </summary>
    public ShadowAnchorPx GetShadowAnchor(string bloodline, string state)
    {
        string key = Key(bloodline, state);
        if (_shadowAnchor.TryGetValue(key, out var cached)) return cached;
        var a = ComputeShadowAnchor(ShadowAnchorTable.KindCharacters, bloodline, state, _loader, _byTail.TryGetValue(key, out var item) ? item : null);
        _shadowAnchor[key] = a;
        return a;
    }

    /// <summary>PlayerSpriteLibrary 與 MonsterSpriteLibrary 共用：表 → 退路自動算。</summary>
    internal static ShadowAnchorPx ComputeShadowAnchor(string kind, string name, string state, MapSpriteLoader loader, CatalogItem item)
    {
        if (ShadowAnchorTable.Instance.TryGet(kind, name, state, out var fromTable)) return fromTable;
        if (loader == null || item == null) return new ShadowAnchorPx { ok = false };
        var texs = new List<Texture2D>();
        if (item.IsAnimated) foreach (var f in item.frames) texs.Add(loader.GetFrameTexture(f));
        else texs.Add(loader.GetTexture(item));
        return ShadowAnchorMath.ComputeFromTextures(texs, ShadowAnchorMath.IsLyingAction(state));
    }

    // ─────────────────── 動作「體積尺度」：以 idle 為準把 walk/attack 縮成一樣大 ───────────────────
    //
    // 【要解決的問題】AutoSprite 產的各動作序列圖，同一個角色的「大小」抓不準：Base 的 attack 整個人
    // 比 idle 粗一圈（頭、軀幹、腿全部變大），玩家一出手角色就「長大」、收手又「縮回去」。
    // 2026-08-18 起 PlayerAnimator 已經會把 walk/attack 的顯示縮放對齊 idle，但它量的是**可見高度**，
    // 而且只量**第一幀**——兩個盲點剛好都被 attack 踩中：
    //   ① 高度對「畫粗了」無感（Base attack 只高 4%，體積卻大 14%）、對「蹲下」反而會把圖放大
    //      （Bloodseeker attack 是蹲姿，高度比 idle 矮 → 被放大 1.036，實際體積已經是 idle 的 1.12 倍）。
    //   ② 第一幀常是起手、不代表整段（Maojiang attack 第一幀高 190px、全段中位數 180px，差 5%）。
    //
    // 【規則】每個動作的「尺度」＝ √( 中位可見高 × 中位√不透明面積 )，兩者都是**掃全部幀取中位數**。
    //   - √面積對「整體均勻放大」是線性的，對「手伸出去」這種姿勢變化只有小幅影響 → 補高度的盲點 ①。
    //   - 高度對「畫粗了」無感，但不會被伸出去的手臂／披風騙 → 補面積的盲點（Jiangshi attack 身體沒變大、
    //     只是手伸很長，純面積會多縮 10%）。兩者取幾何平均，各補對方一半。
    //   - 中位數而不是第一幀／平均：起手、收勢、偶爾一張爆出來的幀都不影響。
    // 實測七組血統（2026-08-27）attack 的縮放：Base 0.917、Jiangshi 0.945、Bloodseeker 0.961，其餘 0.99~1.06；
    // walk 與舊高度法幾乎相同（Bloodseeker walk 三種指標一致地小 13%，舊法本來就對）。
    //
    // 【為什麼不做成 CSV 欄位／不離線把圖縮好】只跟那張圖有關的資訊就從圖算，不變成人工維護
    // 的資料；離線縮圖要放大的血統會撞 256×256 畫布邊，而且每加一個血統都得記得跑一次腳本。
    // 【成本】只在 Setup（進場／換血統）第一次查詢時掃一次、永久快取；25 張 256² 圖是毫秒級，
    // 貼圖由 MapSpriteLoader 快取。（例外：被大武器騙到時用表B AttackScale 補正，PROBLEMS G29。）
    // ⚠ 這裡量的是像素（同 GetAlphaLocalBox 的 px ÷ PPU 只差一個常數），所以只能拿來算**同一血統各動作之間的比例**；
    //    絕對顯示高度仍由 PlayerAnimator.Setup 用 idle 的 TryGetVisibleBox 決定，本區不碰。

    /// <summary>某動作的「體積尺度」統計（像素）。<see cref="ActionSize.Scale"/> 才是拿來對齊的數字。</summary>
    public struct ActionSize
    {
        public bool ok;
        public int frames;              // 實際量到的幀數
        public float medianHeightPx;    // 各幀可見框高度的中位數
        public float medianSqrtAreaPx;  // 各幀 √(不透明像素數) 的中位數
        /// <summary>尺度＝√(高 × √面積)：高度與面積的幾何平均，見本區說明。</summary>
        public float Scale => (ok && medianHeightPx > 0f && medianSqrtAreaPx > 0f) ? Mathf.Sqrt(medianHeightPx * medianSqrtAreaPx) : 0f;
    }

    readonly Dictionary<string, ActionSize> _actionSize = new Dictionary<string, ActionSize>();   // "<血統>/<state>" → 尺度統計

    /// <summary>
    /// 取某血統某動作的體積尺度（掃全部幀、取中位數、快取）。沒圖或全部讀不到回 <c>ok=false</c>。
    /// 兩個動作的 <see cref="ActionSize.Scale"/> 相除＝把後者縮成前者一樣大的倍率。
    /// </summary>
    public ActionSize GetActionSize(string bloodline, string state)
    {
        string key = Key(bloodline, state);
        if (_actionSize.TryGetValue(key, out var cached)) return cached;
        var r = ComputeActionSize(bloodline, state);
        _actionSize[key] = r;
        return r;
    }

    ActionSize ComputeActionSize(string bloodline, string state)
    {
        var none = new ActionSize { ok = false };
        if (_loader == null || !_byTail.TryGetValue(Key(bloodline, state), out var item) || item == null) return none;

        int n = item.IsAnimated ? item.frames.Count : 1;
        var heights = new List<float>(n);
        var sqrtAreas = new List<float>(n);
        for (int i = 0; i < n; i++)
        {
            var tex = item.IsAnimated ? _loader.GetFrameTexture(item.frames[i]) : _loader.GetTexture(item);
            if (!MeasureFrame(tex, out int h, out int area)) continue;
            heights.Add(h);
            sqrtAreas.Add(Mathf.Sqrt(area));
        }
        if (heights.Count == 0) return none;
        return new ActionSize
        {
            ok = true,
            frames = heights.Count,
            medianHeightPx = Median(heights),
            medianSqrtAreaPx = Median(sqrtAreas),
        };
    }

    /// <summary>一張圖的可見框高度（px）與不透明像素數。全透明回 false。門檻同 PoseAlphaThreshold（去背邊當透明）。</summary>
    static bool MeasureFrame(Texture2D tex, out int height, out int area)
    {
        height = 0; area = 0;
        if (tex == null || tex.width <= 0 || tex.height <= 0) return false;
        var px = PixelsNoAlloc(tex);
        int w = tex.width, hgt = tex.height;
        int minY = hgt, maxY = -1;
        for (int y = 0; y < hgt; y++)
        {
            int rowBase = y * w;
            bool any = false;
            for (int x = 0; x < w; x++)
                if (px[rowBase + x].a > PoseAlphaThreshold) { area++; any = true; }
            if (any) { if (y < minY) minY = y; if (y > maxY) maxY = y; }
        }
        if (maxY < 0) return false;
        height = maxY - minY + 1;
        return true;
    }

    /// <summary>
    /// 讀像素但不製造垃圾（2026-11-09，PROBLEMS E47）：RGBA32 貼圖把 CPU 端資料 memcpy 進一個**重複使用**的暫存陣列。
    /// 舊寫法 GetPixels32() 每呼叫一次就配置一個 512×512×4＝1MB 的新陣列，變身時要掃好幾百次 ⇒ 幾百 MB 垃圾、GC 在換外型附近停頓。
    /// ⚠ 回傳的陣列**下次呼叫就會被覆寫**，而且長度可能大於 w×h——只能在當下用、只讀前 w×h 格。主執行緒專用。
    /// 其他格式（沒有 alpha 的 PNG 會被 LoadImage 解成 RGB24）退回 GetPixels32（會配置，但很少見）。
    /// </summary>
    static Color32[] _pixelScratch;
    static Color32[] PixelsNoAlloc(Texture2D tex)
    {
        if (tex.format != TextureFormat.RGBA32) return tex.GetPixels32();
        var data = tex.GetPixelData<Color32>(0);
        if (_pixelScratch == null || _pixelScratch.Length < data.Length) _pixelScratch = new Color32[data.Length];
        NativeArray<Color32>.Copy(data, _pixelScratch, data.Length);
        return _pixelScratch;
    }

    static float Median(List<float> v)
    {
        if (v == null || v.Count == 0) return 0f;
        var a = new List<float>(v); a.Sort();
        int m = a.Count / 2;
        return (a.Count % 2 == 1) ? a[m] : 0.5f * (a[m - 1] + a[m]);
    }

    // ─────────────────── 攻擊的出手幀：手填、不再從圖自動判斷（2026-12-07）───────────────────
    //
    // 以前這裡有一套「從輪廓差異自動算起播幀／結束幀」的演算法（ComputeActionRange，2026-08-22～2026-12-07）。
    // 2026-12-07 攻擊動畫改成「出手幀制」（readme/ACTORS_AND_COMBAT.md〈攻擊動畫怎麼播〉）後**整套退役**：
    //   ‧ 播放範圍一律「第 1 幀 → 最後一幀」，多餘的幀直接砍圖；
    //   ‧ 唯一的設定＝表B `AttackReleaseFrame`（出手幀，留空＝1），每個血統都手填（BloodlineTable.AttackReleaseFrameOf）。
    // 那套演算法現在只留在出圖工具 `tools/art/attack_release/release_sheet.py`，用來產「建議第幾幀」的總覽圖給作者確認。

    const byte PoseAlphaThreshold = 10;   // 與 MapSpriteLoader.AlphaThreshold 同值（去背邊當透明）

    /// <summary>該動作的總幀數（給報表用）；沒圖或單張回 0。</summary>
    public int GetActionFrameCount(string bloodline, string state)
    {
        if (!_byTail.TryGetValue(Key(bloodline, state), out var act) || act == null || !act.IsAnimated) return 0;
        return act.frames != null ? act.frames.Count : 0;
    }

    /// <summary>所有有某動作圖的血統名（小寫），給編輯器報表用。</summary>
    public IEnumerable<string> BloodlinesWith(string state)
    {
        string suffix = "/" + (state ?? "").Trim().ToLowerInvariant();
        foreach (var k in _byTail.Keys) if (k.EndsWith(suffix)) yield return k.Substring(0, k.Length - suffix.Length);
    }
}
