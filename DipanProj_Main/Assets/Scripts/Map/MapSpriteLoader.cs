using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Dipan.MapRuntime
{
    /// <summary>
    /// runtime 從磁碟載 PNG → Texture2D（預設 Bilinear+mipmap，見 SceneFilterMode 註解）→ Sprite，並快取。
    /// 關鍵：一律以 PPU = 256/tileSize 建 sprite（= 編輯器尺寸），不依賴主專案 PNG 的匯入 PPU，
    /// 否則家具大小會與 .dipanmap 內的座標/scale 對不上。
    /// 另提供「依不透明像素貼合」的本地碰撞框（給家具 BoxCollider2D 用）。
    /// </summary>
    public class MapSpriteLoader
    {
        public const int TileNativePx = 256;
        const byte AlphaThreshold = 10;   // alpha 低於此值視為透明（去背邊）

        /// <summary>
        /// 場景貼圖濾波。
        /// Bilinear = 預設。素材 256px/格在 1080p 只顯示 ~108px/格（0.42x 縮小），
        ///            Point 縮小取樣會隨機丟棄過半像素 → 噪點與移動閃爍（見 PERF_QUALITY_AUDIT.md §2）。
        ///            搭配 mipmap（LoadImage 於 mipChain=true 時自動生成）縮小取樣才正確。
        /// Point    = 硬派像素邊緣（僅適合 >=1:1 放大顯示時，保留作 A/B 對比）。
        /// 執行期可用 PerfHud（按 P）的「場景濾波」按鈕、或按 F 即時切換（見 SetSceneFilterMode）。
        /// </summary>
        public static FilterMode SceneFilterMode = FilterMode.Bilinear;

        // 追蹤所有 runtime 載入的場景貼圖，供執行期切換濾波時即時套用（已被銷毀者於切換時清掉）。
        static readonly List<Texture2D> _liveTextures = new List<Texture2D>();

        /// <summary>
        /// 執行期設定場景貼圖濾波，並**即時**套到所有已載入的場景貼圖（否則只有之後新載入的才會變）。
        /// </summary>
        public static void SetSceneFilterMode(FilterMode mode)
        {
            SceneFilterMode = mode;
            for (int i = _liveTextures.Count - 1; i >= 0; i--)
            {
                var t = _liveTextures[i];
                if (t == null) { _liveTextures.RemoveAt(i); continue; } // 已銷毀
                t.filterMode = mode;
            }
        }

        /// <summary>在 Bilinear / Point 之間切換，回傳切換後的模式（給 PerfHud 按鈕用）。</summary>
        public static FilterMode ToggleSceneFilterMode()
        {
            SetSceneFilterMode(SceneFilterMode == FilterMode.Point ? FilterMode.Bilinear : FilterMode.Point);
            return SceneFilterMode;
        }

        readonly string _assetRoot;
        readonly Dictionary<string, Texture2D> _textures = new Dictionary<string, Texture2D>();
        readonly Dictionary<string, Sprite> _sprites = new Dictionary<string, Sprite>();
        readonly Dictionary<string, LocalBox> _alphaBoxes = new Dictionary<string, LocalBox>();
        readonly Dictionary<string, FootprintMask> _footprints = new Dictionary<string, FootprintMask>();

        /// <summary>
        /// 不透明像素的貼合框（世界單位）。<c>canvas</c> = 整張畫布的世界尺寸——
        /// 要算「可見內容佔畫布的比例」時**一定要除它**，不能假設畫布是 256px。
        /// </summary>
        public struct LocalBox { public bool ok; public Vector2 size; public Vector2 offset; public Vector2 canvas; }

        public MapSpriteLoader(string assetRoot) { _assetRoot = assetRoot; }

        public Texture2D GetTexture(CatalogItem item)
        {
            if (item == null) return null;
            if (_textures.TryGetValue(item.id, out var tex) && tex != null) return tex;

            string path = CatalogLoader.ResolveAssetPath(_assetRoot, item);
            if (!File.Exists(path))
            {
                Debug.LogWarning($"[MapSpriteLoader] 找不到圖檔：{path}");
                return null;
            }
            tex = new Texture2D(2, 2, TextureFormat.RGBA32, true); // mipChain=true：LoadImage 會自動生成 mipmap（縮小取樣用，記憶體 +33%）
            tex.LoadImage(File.ReadAllBytes(path));    // 自動調整尺寸，CPU 可讀
            tex.filterMode = SceneFilterMode;
            tex.wrapMode = TextureWrapMode.Clamp;
            _liveTextures.Add(tex);
            _textures[item.id] = tex;
            return tex;
        }

        /// <summary>
        /// 把一張「只拿來顯示」的貼圖壓縮並丟掉 CPU 端副本（2026-11-08，立繪省記憶體）。
        ///
        /// <para>LoadImage 出來的貼圖是未壓縮 RGBA32＋mipmap，而且 CPU 端還留一份可讀副本：
        /// 一張 1024×1536 的立繪約 8.4MB（GPU）＋8.4MB（CPU）。壓成 DXT5 並丟掉 CPU 副本後約 2.1MB。</para>
        ///
        /// <para>⚠ 之後這張貼圖就<b>不能再讀像素</b>（<see cref="GetAlphaLocalBox"/>、<see cref="GetFootprint"/> 等）——
        /// 呼叫前要先把需要讀像素的東西算好並快取。長寬不是 4 的倍數時無法 DXT 壓縮，只丟 CPU 副本。
        /// 地圖素材（地上物、怪物、主角序列圖）<b>不要</b>用：它們之後還會被讀像素算碰撞與影子。</para>
        /// </summary>
        public static void CompressAndLock(Texture2D tex)
        {
            if (tex == null || !tex.isReadable) return;
            if ((tex.width & 3) == 0 && (tex.height & 3) == 0) tex.Compress(true);
            tex.Apply(false, true);   // 不重算 mipmap（壓縮已含各級）、丟掉 CPU 副本
        }

        /// <summary>
        /// 銷毀這個 loader 載過的所有貼圖與 sprite（內容框、佔位遮罩快取保留）。
        /// 給「用完即丟」的素材用（立繪：進新關卡時由 DramaTalkDatabase 呼叫）；之後再要會重新從磁碟載入。
        /// </summary>
        public void ReleaseTextures()
        {
            foreach (var s in _sprites.Values) if (s != null) Object.Destroy(s);
            foreach (var t in _textures.Values) if (t != null) Object.Destroy(t);
            _sprites.Clear();
            _textures.Clear();
        }

        /// <summary>整張 sprite（單體物件 / 背景用），pivot 置中，PPU=256/tileSize。</summary>
        public Sprite GetWholeSprite(CatalogItem item, float tileSize)
        {
            if (item == null) return null;
            string key = $"{item.id}|whole|{tileSize}";
            if (_sprites.TryGetValue(key, out var sp) && sp != null) return sp;
            var tex = GetTexture(item);
            if (tex == null) return null;
            float ppu = TileNativePx / Mathf.Max(0.0001f, tileSize);
            sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), ppu);
            _sprites[key] = sp;
            return sp;
        }

        // ---- 背景專用（2026-12-09，PROBLEMS E51）----

        /// <summary>
        /// 背景大圖的貼圖：載入時就**不留 CPU 端副本**（<c>LoadImage(…, markNonReadable: true)</c>）。
        /// 背景只拿來顯示、沒有任何地方讀它的像素，而它是全專案最大的圖（最大 3764×6688，留副本要多佔 100MB 以上）。
        ///
        /// <para>⚠ 快取鍵刻意加 <c>bg|</c> 前綴、跟 <see cref="GetTexture"/> 分開：這張貼圖**不能讀像素**，
        /// 萬一同一張圖也被當地上物擺（要掃透明度算碰撞），那條路會另外載一份可讀的，不會拿到這一份而丟例外。</para>
        /// </summary>
        public Texture2D GetBackgroundTexture(CatalogItem item)
        {
            if (item == null) return null;
            string key = "bg|" + item.id;
            if (_textures.TryGetValue(key, out var tex) && tex != null) return tex;

            string path = CatalogLoader.ResolveAssetPath(_assetRoot, item);
            if (!File.Exists(path))
            {
                Debug.LogWarning($"[MapSpriteLoader] 找不到圖檔：{path}");
                return null;
            }
            tex = new Texture2D(2, 2, TextureFormat.RGBA32, true);   // mipChain=true：同 GetTexture
            tex.LoadImage(File.ReadAllBytes(path), true);             // true = 上傳後丟掉 CPU 副本
            tex.filterMode = SceneFilterMode;
            tex.wrapMode = TextureWrapMode.Clamp;
            _liveTextures.Add(tex);
            _textures[key] = tex;
            return tex;
        }

        /// <summary>
        /// 背景用的整張 sprite（pivot 置中、PPU 同 <see cref="GetWholeSprite"/>，所以大小與位置完全一樣）。
        /// 網格用 FullRect：貼圖不可讀，算不了「貼合外形」的網格；背景本來就是一整塊矩形，也不需要。
        /// </summary>
        public Sprite GetBackgroundSprite(CatalogItem item, float tileSize)
        {
            if (item == null) return null;
            string key = $"bg|{item.id}|whole|{tileSize}";
            if (_sprites.TryGetValue(key, out var sp) && sp != null) return sp;
            var tex = GetBackgroundTexture(item);
            if (tex == null) return null;
            float ppu = TileNativePx / Mathf.Max(0.0001f, tileSize);
            sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), ppu, 0, SpriteMeshType.FullRect);
            _sprites[key] = sp;
            return sp;
        }

        // ---- 動畫地上物：依「幀的相對路徑」載入（一筆 catalog item 對多張幀圖）----

        /// <summary>載入（並快取）某幀 PNG 的貼圖，key = 相對路徑。失敗回 null。</summary>
        public Texture2D GetFrameTexture(string framePath)
        {
            if (string.IsNullOrEmpty(framePath)) return null;
            string key = $"frame|{framePath}";
            if (_textures.TryGetValue(key, out var tex) && tex != null) return tex;

            string path = Path.Combine(_assetRoot, framePath.Replace('/', Path.DirectorySeparatorChar));
            if (!File.Exists(path))
            {
                Debug.LogWarning($"[MapSpriteLoader] 找不到動畫幀：{path}");
                return null;
            }
            tex = new Texture2D(2, 2, TextureFormat.RGBA32, true); // mipChain=true：同 GetTexture，生成 mipmap
            tex.LoadImage(File.ReadAllBytes(path));
            tex.filterMode = SceneFilterMode;
            tex.wrapMode = TextureWrapMode.Clamp;
            _liveTextures.Add(tex);
            _textures[key] = tex;
            return tex;
        }

        /// <summary>某幀的整張 sprite（PPU 同 GetWholeSprite），key = 相對路徑 + tileSize。</summary>
        public Sprite GetFrameSprite(string framePath, float tileSize)
        {
            if (string.IsNullOrEmpty(framePath)) return null;
            string key = $"frame|{framePath}|{tileSize}";
            if (_sprites.TryGetValue(key, out var sp) && sp != null) return sp;
            var tex = GetFrameTexture(framePath);
            if (tex == null) return null;
            float ppu = TileNativePx / Mathf.Max(0.0001f, tileSize);
            sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), ppu);
            _sprites[key] = sp;
            return sp;
        }

        /// <summary>
        /// 同上，但指定 **pivot 的 Y**（0=畫布底、0.5=中心、1=頂）。給「腳底對齊」用：
        /// AI 生成的序列圖常常每個動作把角色畫在畫布的不同高度，逐幀補償 pivot 就能讓腳底對齊，
        /// 而且**不動角色的絕對位置**（基準幀的 pivot 仍是 0.5）。見 MonsterSpriteLibrary.GetFrames。
        /// </summary>
        public Sprite GetFrameSprite(string framePath, float tileSize, float pivotY, float pivotX = 0.5f)
        {
            if (string.IsNullOrEmpty(framePath)) return null;
            bool noX = Mathf.Abs(pivotX - 0.5f) < 0.0001f;
            if (noX && Mathf.Abs(pivotY - 0.5f) < 0.0001f) return GetFrameSprite(framePath, tileSize);   // 沒補償 → 走原本那條（共用快取）
            string key = $"frame|{framePath}|{tileSize}|p{pivotY:F4}" + (noX ? "" : $"|x{pivotX:F4}");
            if (_sprites.TryGetValue(key, out var sp) && sp != null) return sp;
            var tex = GetFrameTexture(framePath);
            if (tex == null) return null;
            float ppu = TileNativePx / Mathf.Max(0.0001f, tileSize);
            sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(pivotX, pivotY), ppu);
            _sprites[key] = sp;
            return sp;
        }

        readonly Dictionary<string, Vector2Int> _frameBottomPx = new Dictionary<string, Vector2Int>();

        /// <summary>
        /// 某一幀「不透明內容的最底端」距畫布底的**像素數**，與畫布高（像素）：`(bottomPx, canvasH)`。
        /// 取不到／全透明回 `(-1, 0)`。結果快取（掃整張圖，只做一次）。
        /// ⚠ Unity 的紋理座標原點在**左下**，所以掃到的 minY 就是「距畫布底的像素」，不用再換算。
        /// </summary>
        public Vector2Int GetFrameBottomPx(string framePath)
        {
            if (string.IsNullOrEmpty(framePath)) return new Vector2Int(-1, 0);
            if (_frameBottomPx.TryGetValue(framePath, out var cached)) return cached;

            var tex = GetFrameTexture(framePath);
            if (tex == null) { _frameBottomPx[framePath] = new Vector2Int(-1, 0); return _frameBottomPx[framePath]; }

            int w = tex.width, h = tex.height;
            Color32[] px = tex.GetPixels32();
            int minY = -1;
            for (int y = 0; y < h && minY < 0; y++)
            {
                int rowBase = y * w;
                for (int x = 0; x < w; x++)
                {
                    if (px[rowBase + x].a > AlphaThreshold) { minY = y; break; }
                }
            }
            var r = new Vector2Int(minY, h);
            _frameBottomPx[framePath] = r;
            return r;
        }

        /// <summary>把某動畫物件的所有幀載成 Sprite[]（依 frames 順序）。非動畫或任一幀失敗回 null。</summary>
        public Sprite[] GetAnimationFrames(CatalogItem item, float tileSize)
        {
            if (item == null || !item.IsAnimated) return null;
            var arr = new Sprite[item.frames.Count];
            for (int i = 0; i < arr.Length; i++)
            {
                arr[i] = GetFrameSprite(item.frames[i], tileSize);
                if (arr[i] == null) return null;
            }
            return arr;
        }

        /// <summary>
        /// 同上，但**逐幀對齊腳底**：補償每一幀的 pivot.y，讓所有幀的腳底落在同一條線上。
        ///
        /// <para>公式 `pivot_y = (該幀腳底px − (baselineBottomPx − **基準幀畫布高**/2) × tileRatio) ÷ 這一幀的畫布高`，
        /// 其中 <paramref name="tileRatio"/> ＝ **基準動作的 tileSize ÷ 這個動作的 tileSize**。</para>
        ///
        /// <para>⚠ **那個 tileRatio 不能省**（2026-09-17 補）：對齊的目標是「腳底相對 transform 的**世界位移**一致」，
        /// 而世界位移 ＝ 像素差 ÷ PPU，PPU 又跟該動作的 tileSize 綁在一起。各動作的 tileSize 只要不同
        /// （逐動作縮放一定會不同），只比像素就會算錯——第一版就是漏了這一項，腳底其實還沒真的對齊。</para>
        ///
        /// <para>⚠⚠ **`baselineCanvasPx` 也不能省**（2026-09-22 補，見 readme/PROBLEMS.md **F28**）：
        /// 括號裡那一項是「**基準幀**的腳底離**基準幀**畫布中心多遠」，兩個像素值必須量自**同一張畫布**。
        /// 這裡原本寫的是 `bp.y * 0.5`（＝**這一幀**的畫布高），當全部動作的畫布同尺寸時剛好等價、**靜默算對**，
        /// 但只要有一個動作換了畫布尺寸就整個歪掉——ZhaYu 的 idle 是 256px、walk 是 500px，
        /// 實測 walk 的 pivot 被算成 **1.037**（跑到畫布上緣外），整組 walk 幀**往下位移 1.38 世界單位**
        /// ⇒ 走路時怪整隻往前跳半個身高、停下切 idle 又彈回去（作者回報的「瞬移過來、扣血、退回去」），
        /// 頭上對話框也離圖很遠（框跟著 transform，圖卻跑掉了）。</para>
        ///
        /// <paramref name="baselineBottomPx"/> &lt; 0 或某幀量不到 → 那一幀退回原本的置中 pivot（不會壞）。
        /// </summary>
        /// <param name="baselineCanvasPx">**基準幀的畫布高（px）**。必須與 <paramref name="baselineBottomPx"/> 量自同一張圖。</param>
        /// <param name="alignByFirstFrame">
        /// <b>整個動作只量第一幀</b>、所有幀共用同一個 pivot（2026-10-27 為聖子艾爾文的 slash／dodge 加回，見 readme/PROBLEMS.md **G17**）。
        /// 逐幀量「最低的不透明像素」的前提是「每一幀最低的像素就是腳」——對**身體會離地或散開**的動作不成立：
        /// 跳起來劈砍（slash 第 10~13 幀腳離地約 50px）會被逐幀對齊拉回地面＝跳不起來；
        /// 化成旋風再現身（dodge 第 11~13 幀幾乎全空、只剩幾片風）會被推得上下亂跳。
        /// 前提：這個動作所有幀畫布同尺寸、第一幀是站姿。預設 false＝既有行為（逐幀），既有怪零變化。
        /// </param>
        /// <param name="offsetXPx">
        /// <b>水平補償（原圖像素）</b>：這個動作的素材裡，身體比基準動作（idle）往右偏了多少 px（2026-10-27 為聖子艾爾文加）。
        /// 用 pivot.x 補回去（pivot.x ＝ 0.5 ＋ offsetXPx ÷ 畫布寬），身體就落在 transform 上，切動作時不會左右跳；
        /// SpriteRenderer.flipX 是繞 pivot 翻，所以面向左時一樣對得上。0＝不補（既有行為）。
        /// </param>
        public Sprite[] GetAnimationFrames(CatalogItem item, float tileSize, int baselineBottomPx,
                                           int baselineCanvasPx, float tileRatio = 1f, bool alignByFirstFrame = false,
                                           float offsetXPx = 0f)
        {
            if (item == null || !item.IsAnimated) return null;
            if (baselineBottomPx < 0 || baselineCanvasPx <= 0) return GetAnimationFrames(item, tileSize);
            if (tileRatio <= 0.0001f) tileRatio = 1f;

            // 基準幀的「腳底離畫布中心」有多少 px（以**基準幀的畫布**計）。這是所有幀要對齊的那條線。
            float baseOffsetPx = baselineBottomPx - baselineCanvasPx * 0.5f;

            // 只量第一幀時：先把第一幀的 pivot 算好，之後每一幀都用它（見 alignByFirstFrame）。
            float firstPivotY = 0.5f;
            if (alignByFirstFrame && item.frames.Count > 0)
            {
                var bp0 = GetFrameBottomPx(item.frames[0]);
                if (bp0.x >= 0 && bp0.y > 0) firstPivotY = (bp0.x - baseOffsetPx * tileRatio) / bp0.y;
            }

            var arr = new Sprite[item.frames.Count];
            for (int i = 0; i < arr.Length; i++)
            {
                string fp = item.frames[i];
                float pivotY = 0.5f;
                if (alignByFirstFrame)
                    pivotY = firstPivotY;
                else
                {
                    var bp = GetFrameBottomPx(fp);   // bp.x = 這一幀腳底距畫布底的 px，bp.y = 這一幀的畫布高
                    if (bp.x >= 0 && bp.y > 0)
                        pivotY = (bp.x - baseOffsetPx * tileRatio) / bp.y;
                }
                float pivotX = 0.5f;
                if (Mathf.Abs(offsetXPx) > 0.0001f)
                {
                    var tx = GetFrameTexture(fp);
                    if (tx != null && tx.width > 0) pivotX = 0.5f + offsetXPx / tx.width;
                }
                arr[i] = GetFrameSprite(fp, tileSize, pivotY, pivotX);
                if (arr[i] == null) return null;
            }
            return arr;
        }

        /// <summary>地磚表第 index 格 sprite（256px 切格、top-left row-major）。</summary>
        public Sprite GetTileSprite(CatalogItem item, int index, float tileSize)
        {
            if (item == null) return null;
            string key = $"{item.id}|tile|{index}|{tileSize}";
            if (_sprites.TryGetValue(key, out var sp) && sp != null) return sp;
            var tex = GetTexture(item);
            if (tex == null) return null;

            int cell = TileNativePx;
            int cols = Mathf.Max(1, tex.width / cell);
            int rows = Mathf.Max(1, tex.height / cell);
            if (index < 0 || index >= cols * rows) return null;

            int col = index % cols;
            int row = index / cols;                       // row 0 = 最上排
            int rectX = col * cell;
            int rectY = tex.height - (row + 1) * cell;     // 紋理原點在左下
            float ppu = cell / Mathf.Max(0.0001f, tileSize);
            sp = Sprite.Create(tex, new Rect(rectX, rectY, cell, cell), new Vector2(0.5f, 0.5f), ppu);
            _sprites[key] = sp;
            return sp;
        }

        /// <summary>
        /// 由 tileId "catalogId#index" 解析 sprite。
        /// </summary>
        public Sprite ResolveTileSprite(string tileId, Catalog catalog, float tileSize)
        {
            if (string.IsNullOrEmpty(tileId)) return null;
            int hash = tileId.LastIndexOf('#');
            string catId = hash < 0 ? tileId : tileId.Substring(0, hash);
            int index = 0;
            if (hash >= 0) int.TryParse(tileId.Substring(hash + 1), out index);
            var item = catalog.Find(catId);
            return item == null ? null : GetTileSprite(item, index, tileSize);
        }

        /// <summary>
        /// 依不透明像素算出貼合的本地碰撞框（單位：世界單位 @ scale 1，相對 sprite 中心）。
        /// 只在載入時掃描一次並快取；runtime 真正參與碰撞的是一個普通 BoxCollider2D（最便宜）。
        /// </summary>
        public LocalBox GetAlphaLocalBox(CatalogItem item, float tileSize)
        {
            var none = new LocalBox { ok = false };
            if (item == null) return none;
            string key = $"{item.id}|alpha|{tileSize}";
            if (_alphaBoxes.TryGetValue(key, out var cached)) return cached;

            // 動畫物件（怪物序列圖等）的「整張圖」就是第一幀：直接用幀快取那張（讀取頁已預載），
            // 不要走 GetTexture(item)——那條用另一個 key，會在生怪那一幀從硬碟重讀、重解碼同一張 PNG（2026-11-07，PROBLEMS E45）。
            var tex = (item.IsAnimated && item.frames != null && item.frames.Count > 0)
                ? GetFrameTexture(item.frames[0])
                : GetTexture(item);
            if (tex == null) { _alphaBoxes[key] = none; return none; }

            int w = tex.width, h = tex.height;
            Color32[] px = tex.GetPixels32();
            int minX = w, minY = h, maxX = -1, maxY = -1;
            for (int y = 0; y < h; y++)
            {
                int rowBase = y * w;
                for (int x = 0; x < w; x++)
                {
                    if (px[rowBase + x].a > AlphaThreshold)
                    {
                        if (x < minX) minX = x;
                        if (x > maxX) maxX = x;
                        if (y < minY) minY = y;
                        if (y > maxY) maxY = y;
                    }
                }
            }

            if (maxX < 0) { _alphaBoxes[key] = none; return none; } // 全透明

            float ppu = TileNativePx / Mathf.Max(0.0001f, tileSize);
            float centerPxX = (minX + maxX + 1) * 0.5f;
            float centerPxY = (minY + maxY + 1) * 0.5f;
            var box = new LocalBox
            {
                ok = true,
                size = new Vector2((maxX - minX + 1) / ppu, (maxY - minY + 1) / ppu),
                offset = new Vector2((centerPxX - w * 0.5f) / ppu, (centerPxY - h * 0.5f) / ppu),
                canvas = new Vector2(w / ppu, h / ppu),
            };
            _alphaBoxes[key] = box;
            return box;
        }

        /// <summary>
        /// 某一幀（相對路徑）的不透明內容框，算法同 <see cref="GetAlphaLocalBox"/>，依「幀路徑＋tileSize」快取（2026-11-09）。
        /// 給「這個動作的代表姿勢不是第一幀」的場合用——例：玩家 dead 的第一幀還站著、最後一幀才是趴姿。
        /// </summary>
        public LocalBox GetFrameAlphaBox(string framePath, float tileSize)
        {
            var none = new LocalBox { ok = false };
            if (string.IsNullOrEmpty(framePath)) return none;
            string key = $"frame|{framePath}|alpha|{tileSize}";
            if (_alphaBoxes.TryGetValue(key, out var cached)) return cached;
            var tex = GetFrameTexture(framePath);
            if (tex == null) { _alphaBoxes[key] = none; return none; }

            int w = tex.width, h = tex.height;
            Color32[] px = tex.GetPixels32();
            int minX = w, minY = h, maxX = -1, maxY = -1;
            for (int y = 0; y < h; y++)
            {
                int rowBase = y * w;
                for (int x = 0; x < w; x++)
                {
                    if (px[rowBase + x].a > AlphaThreshold)
                    {
                        if (x < minX) minX = x;
                        if (x > maxX) maxX = x;
                        if (y < minY) minY = y;
                        if (y > maxY) maxY = y;
                    }
                }
            }
            if (maxX < 0) { _alphaBoxes[key] = none; return none; }

            float ppu = TileNativePx / Mathf.Max(0.0001f, tileSize);
            var box = new LocalBox
            {
                ok = true,
                size = new Vector2((maxX - minX + 1) / ppu, (maxY - minY + 1) / ppu),
                offset = new Vector2(((minX + maxX + 1) * 0.5f - w * 0.5f) / ppu, ((minY + maxY + 1) * 0.5f - h * 0.5f) / ppu),
                canvas = new Vector2(w / ppu, h / ppu),
            };
            _alphaBoxes[key] = box;
            return box;
        }

        /// <summary>
        /// 取這個素材的「佔位遮罩」（給地上物碰撞貼合圖形用），解析度 = subdiv。取不到回 null。
        ///
        /// <para><b>永遠走同一條計算路徑</b>：先取得 <see cref="ObjectFootprint.BakeSubdiv"/> 解析度的遮罩
        /// —— catalog 烘好的直接用（<c>Project Tools → Sync Map Assets</c> 產生），沒有就**當場掃一次貼圖** ——
        /// 再降取樣到要求的解析度。烘與退路因此是<b>字面上相同的計算</b>，不會因為「這台機器有沒有烘過」
        /// 而得到不同的擋路範圍。</para>
        ///
        /// <para><b>不可以改成「拿不到烘焙就直接在目標解析度 Scan」</b>：`Downsample` 是 OR
        /// （4 顆子格有 1 顆實心就算擋），跟「整格算覆蓋率」的 `Scan` 結果差 10~38%。
        /// 混用會變成有烘/沒烘的機器擋路範圍不一樣，而且完全靜默——見 <see cref="ObjectFootprint.Downsample"/> 的警告。</para>
        ///
        /// <para>退路一定要留：catalog 有四個產生器，其中兩支 shell 版不會烘遮罩（見 <see cref="MapAssetCategories"/>），
        /// 沒有退路的話用 shell 同步過的專案會整批地上物不擋路——這種「靜默壞掉」正是本專案最貴的坑。</para>
        ///
        /// <para>結果（含 null）都會快取：null 代表「這張圖沒有可用遮罩」，不需要每個擺放重掃一次。</para>
        /// </summary>
        public FootprintMask GetFootprint(CatalogItem item, int subdiv)
        {
            if (item == null) return null;
            subdiv = ObjectFootprint.SnapSubdiv(subdiv);   // 收斂成 BakeSubdiv 的因數（1/2/4/8），見該函式說明
            string key = $"{item.id}|fp|{subdiv}";
            if (_footprints.TryGetValue(key, out var cached)) return cached;

            // ① 先拿到「烘焙解析度」的那一份（正典）。烘好的就用，沒有就當場掃。
            var full = item.footprint;
            if (full == null || !full.Ok || full.subdiv != ObjectFootprint.BakeSubdiv)
            {
                var tex = GetTexture(item);
                full = tex != null
                    ? ObjectFootprint.Scan(tex, ObjectFootprint.BakeSubdiv, ObjectFootprint.DefaultCoverage)
                    : null;
            }

            // ② 再降到要求的解析度（相同就原樣回）。
            var m = (full == null || full.subdiv == subdiv) ? full : ObjectFootprint.Downsample(full, subdiv);

            _footprints[key] = m;
            return m;
        }
    }
}
