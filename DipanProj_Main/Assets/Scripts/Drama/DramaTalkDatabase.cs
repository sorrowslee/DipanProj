using System.Collections.Generic;
using System.Text;
using UnityEngine;
using Dipan.MapRuntime;   // 立繪走地圖素材管線（catalog + StreamingAssets），與劇情大圖同套

namespace Dipan.Drama
{
    /// <summary>
    /// 頭像對話表：載入 DramaTalkTable.csv，依「群組編號」分組、組內依流水號由小到大排序。
    /// 表來源 = 場景上 <see cref="DramaTalkTableProvider"/> 提供的 TextAsset（CSV 在 Assets/Data/DramaTalkTable.csv）。
    ///
    /// 懶漢快取：第一次存取 <see cref="Instance"/> 自動建立並載入。<see cref="GetGroup"/>(group) 取一串對話。
    /// CSV 解析與 DramaDatabase / ItemDatabase 同套（支援雙引號包覆、欄位內 \n 轉換行）。
    ///
    /// 立繪載入：每句左右兩個立繪路徑（catalog id 或 Actor_&lt;情緒&gt;）。因為 Actor_ 要依「目前血統」決定圖，
    /// 立繪在「播放當下」由 <see cref="ResolveGroupAvatars"/>(group, bloodline) 解析（讀目前血統），不在表載入時就定死。
    /// </summary>
    public class DramaTalkDatabase
    {
        // 主角情緒立繪的前綴與資料夾慣例：Actor_<情緒> → Main/Characters/Talk/<血統>/<情緒>
        public const string ActorPrefix = "Actor_";
        const string CharacterTalkRoot = "Main/Characters/Talk";   // catalog id 前綴（與三處同步工具一致）

        static DramaTalkDatabase _instance;
        public static DramaTalkDatabase Instance
        {
            get
            {
                if (_instance == null) { _instance = new DramaTalkDatabase(); _instance.Load(); }
                return _instance;
            }
        }

        /// <summary>
        /// 釋放所有已載入的立繪貼圖（2026-11-08，立繪省記憶體）。進新關卡（module）時由 MapManager 在讀取頁呼叫；
        /// 下次播放對話會重新從磁碟載入（對話是模態暫停的，重新解一張 PNG 感覺不到）。
        /// 內容框與 PortraitTable 的排版快取保留。單例還沒建立就什麼都不做（不會為了釋放而去載表）。
        /// </summary>
        public static void ReleaseLoadedPortraits()
        {
            var db = _instance;
            if (db == null || db._loader == null) return;
            db._loader.ReleaseTextures();
            db._spriteCache.Clear();
        }

        /// <summary>進入 Play 模式時丟掉單例（已關 Domain Reload；否則快取的立繪 Sprite 是上一輪被銷毀的 → 對話立繪變空白）。由 PlayModeStaticReset 呼叫。</summary>
        public static void ResetForPlayMode() => _instance = null;

        // 群組編號 → 該群組的對話（已依流水號由小到大排序）
        readonly Dictionary<int, List<DramaTalkData>> _groups = new Dictionary<int, List<DramaTalkData>>();

        // 立繪載入（懶漢）：catalog + loader 只建一次，sprite 依「解析後的 catalog id」快取。
        Catalog _catalog;
        MapSpriteLoader _loader;
        readonly Dictionary<string, Sprite> _spriteCache = new Dictionary<string, Sprite>();
        readonly Dictionary<string, PortraitFit> _fitCache = new Dictionary<string, PortraitFit>();

        /// <summary>取某群組的整串對話（已排序）；該群組不存在回 null。</summary>
        public List<DramaTalkData> GetGroup(int group)
        {
            _groups.TryGetValue(group, out var list);
            return list;
        }

        void Load()
        {
            // 主要來源：場景上 DramaTalkTableProvider 提供的 TextAsset。
            var provider = Object.FindObjectOfType<DramaTalkTableProvider>();
            if (provider != null && provider.talkCSV != null) { LoadFromText(provider.talkCSV.text); return; }

            // 後備：Resources（舊位置）。
            var csv = Resources.Load<TextAsset>("Data/DramaTalkTable");
            if (csv == null)
            {
                Debug.LogError("[DramaTalkDatabase] 找不到 DramaTalkTable。請把 Assets/Data/DramaTalkTable.csv 拖進場景上 " +
                               "DramaTalkTableProvider 元件的 Talk CSV 欄（見 readme/DRAMA.md）。");
                return;
            }
            LoadFromText(csv.text);
        }

        void LoadFromText(string text)
        {
            _groups.Clear();

            // 表頭：ID,Group,Name,LeftAvatarPath,RightAvatarPath,SpotlightSide,Text
            // （2026-10-26 刪除了表尾 6 個逐句立繪微調欄；立繪的大小／位置改在 PortraitTable.csv 依「圖」維護。
            //   舊檔若還有那 6 欄，這裡本來就只讀前 7 欄 ⇒ 會被安靜地忽略。）
            var all = new List<DramaTalkData>();
            string[] lines = (text ?? "").Split('\n');
            for (int i = 1; i < lines.Length; i++)   // 第 0 行是表頭
            {
                string line = lines[i].TrimEnd('\r');
                if (string.IsNullOrWhiteSpace(line)) continue;

                string[] v = ParseCsvLine(line);
                if (!int.TryParse(Field(v, 0), out int id)) continue;
                int.TryParse(Field(v, 1), out int group);

                var d = new DramaTalkData
                {
                    Id = id,
                    Group = group,
                    Name = Field(v, 2),
                    LeftAvatarPath = Field(v, 3),
                    RightAvatarPath = Field(v, 4),
                    SpotlightSide = (Field(v, 5) == "2") ? 2 : 1,   // 2 = 聚光右；其餘（含留空）= 聚光左
                    Text = Unescape(Field(v, 6)),
                };
                all.Add(d);
            }

            // 先依「群組、再流水號」排序，再分組——確保每組內由小到大、播放順序正確。
            all.Sort((a, b) => a.Group != b.Group ? a.Group.CompareTo(b.Group) : a.Id.CompareTo(b.Id));
            foreach (var d in all)
            {
                if (!_groups.TryGetValue(d.Group, out var list))
                {
                    list = new List<DramaTalkData>();
                    _groups[d.Group] = list;
                }
                list.Add(d);
            }

            Debug.Log($"[DramaTalkDatabase] 載入 {all.Count} 句對話、{_groups.Count} 個群組。");
        }

        /// <summary>
        /// 播放前解析某群組所有句子的左右立繪 sprite（填進 <see cref="DramaTalkData.LeftAvatar"/> / <see cref="DramaTalkData.RightAvatar"/>）。
        /// 這裡才解析（而非表載入時）是因為 <c>Actor_&lt;情緒&gt;</c> 要依「目前血統」決定圖；血統可能在遊戲過程中改變。
        /// </summary>
        public void ResolveGroupAvatars(List<DramaTalkData> lines, string bloodline)
        {
            if (lines == null) return;
            foreach (var d in lines)
            {
                d.LeftAvatar = ResolvePortrait(d.LeftAvatarPath, bloodline);
                d.RightAvatar = ResolvePortrait(d.RightAvatarPath, bloodline);
                d.LeftFit = ResolveFit(d.LeftAvatarPath, bloodline);
                d.RightFit = ResolveFit(d.RightAvatarPath, bloodline);
            }
        }

        /// <summary>
        /// 把一個立繪路徑字串解析成 Sprite：
        ///   - 留空 → null（那一側不顯示）。
        ///   - <c>Actor_&lt;情緒&gt;</c> → 主角情緒立繪：catalog id = Main/Characters/Talk/&lt;血統&gt;/&lt;情緒小寫&gt;。
        ///   - 其餘 → 直接當 catalog id（沿用既有立繪管線）。
        /// 找不到圖回 null（TalkPanel 自動隱藏，方便人工抓 bug）。依解析後的 catalog id 快取。
        /// </summary>
        public Sprite ResolvePortrait(string rawPath, string bloodline)
        {
            if (string.IsNullOrEmpty(rawPath)) return null;

            string catalogId = ResolveCatalogId(rawPath, bloodline);
            if (string.IsNullOrEmpty(catalogId)) return null;

            if (_spriteCache.TryGetValue(catalogId, out var cached)) return cached;

            EnsureLoader();
            var item = _catalog?.Find(catalogId);
            Sprite sp = null;
            if (item != null)
            {
                // 省記憶體（2026-11-08）：立繪只拿來顯示，載入後壓成 DXT5、丟掉 CPU 副本（每張約 17MB → 2MB）。
                // 丟掉之後就不能再讀像素，所以**先**在這裡把內容框量好——ResolveFit 用同一個快取鍵（tileSize 1），之後不會再讀像素。
                _loader.GetAlphaLocalBox(item, 1f);
                sp = _loader.GetWholeSprite(item, 1f);
                if (sp != null) MapSpriteLoader.CompressAndLock(sp.texture);
            }
            if (sp == null)
                Debug.LogWarning($"[DramaTalkDatabase] 找不到立繪（catalog id：{catalogId}）。" +
                    (rawPath.StartsWith(ActorPrefix, System.StringComparison.OrdinalIgnoreCase)
                        ? "確認 GameAssets/Main/Characters/Talk/<血統>/<情緒>.png 存在，且已執行 Project Tools → Sync Map Assets。"
                        : "確認圖放在 GameAssets/Modules/<module>/Talk/ 下，且已執行 Project Tools → Sync Map Assets。"));
            _spriteCache[catalogId] = sp;
            return sp;
        }

        /// <summary>
        /// 血統轉換面板用的立繪（2026-12-11，雙主體血統）：該血統資料夾有 <c>intro.png</c> 就用它，
        /// 沒有就用 <c>normal.png</c>。用途：雙主體角色（女妖三階莫莉卡＋替身報喪女妖）的對話立繪是兩人合成的寬版，
        /// 轉換面板只要本體的臉，所以另外放一張只有本體的 <c>intro.png</c>。一般血統不用放，行為不變。
        /// 查 intro 不存在時**不印警告**（絕大多數血統都沒有），結果一樣進快取。
        /// </summary>
        public Sprite ResolveIntroPortrait(string bloodline)
        {
            const string intro = ActorPrefix + "intro";
            string id = ResolveCatalogId(intro, bloodline);
            if (!string.IsNullOrEmpty(id))
            {
                if (_spriteCache.TryGetValue(id, out var cached))
                    return cached != null ? cached : ResolvePortrait(ActorPrefix + "normal", bloodline);
                EnsureLoader();
                if (_catalog?.Find(id) != null) return ResolvePortrait(intro, bloodline);
                _spriteCache[id] = null;
            }
            return ResolvePortrait(ActorPrefix + "normal", bloodline);
        }

        /// <summary>
        /// 立繪路徑字串 → catalog id：<c>Actor_&lt;情緒&gt;</c> 依「目前血統」組成
        /// <c>Main/Characters/Talk/&lt;SpriteFolder&gt;/&lt;情緒小寫&gt;</c>（SpriteFolder 可能自帶系列層，如
        /// <c>Bloodborn/Bloodseeker</c>）；其餘原樣當 catalog id。留空 / 沒寫情緒回 null。
        /// </summary>
        string ResolveCatalogId(string rawPath, string bloodline)
        {
            if (string.IsNullOrEmpty(rawPath)) return null;
            if (!rawPath.StartsWith(ActorPrefix, System.StringComparison.OrdinalIgnoreCase)) return rawPath;

            string emotion = rawPath.Substring(ActorPrefix.Length).Trim().ToLowerInvariant();   // angry / cry / ...
            if (string.IsNullOrEmpty(emotion)) return null;
            string blood = string.IsNullOrEmpty(bloodline) ? "Base" : bloodline.Trim();
            return $"{CharacterTalkRoot}/{blood}/{emotion}";
        }

        /// <summary>
        /// 取一張立繪的排版資料：不透明內容在圖檔裡的位置/大小（讓 TalkPanel 對齊「人物」而不是「圖檔外框」）
        /// ＋ <see cref="PortraitTable"/> 裡這張圖的固定微調。依 catalog id 快取。
        ///
        /// <para>內容框走 <see cref="MapSpriteLoader.GetAlphaLocalBox"/>——與地上物碰撞同一支（它自己也有快取）。
        /// 掃不到（圖載不到 / 整張全透明）時回 <see cref="PortraitFit.None"/>，TalkPanel 會退回用圖檔外框的舊排法，
        /// 不會因此不顯示。</para>
        /// </summary>
        public PortraitFit ResolveFit(string rawPath, string bloodline)
        {
            string catalogId = ResolveCatalogId(rawPath, bloodline);
            if (string.IsNullOrEmpty(catalogId)) return PortraitFit.None;
            if (_fitCache.TryGetValue(catalogId, out var cached)) return cached;

            var fit = PortraitFit.None;

            EnsureLoader();
            var item = _catalog?.Find(catalogId);
            if (item != null)
            {
                // tileSize 傳 1：排版只用 canvas / content / center 三者的比值，單位會約掉。
                var box = _loader.GetAlphaLocalBox(item, 1f);
                if (box.ok)
                {
                    fit.ok = true;
                    fit.canvas = box.canvas;
                    fit.content = box.size;
                    fit.center = box.offset;
                }
            }

            // 主角血統立繪＝標準全身圖（2:3 長版或 3:2 寬版）→ 半身排法（見 PortraitFit.waistUp）。
            if (fit.ok && catalogId.StartsWith(CharacterTalkRoot + "/", System.StringComparison.OrdinalIgnoreCase))
            {
                float aspect = fit.canvas.y > 0f ? fit.canvas.x / fit.canvas.y : 0f;
                fit.waistUp = Mathf.Abs(aspect - 2f / 3f) < 0.02f || Mathf.Abs(aspect - 1.5f) < 0.03f;
            }

            var tuned = PortraitTable.Instance.Get(catalogId);
            fit.imgScale = tuned.scale;
            fit.imgOffset = tuned.offset;
            fit.outerToScreen = tuned.outerToScreen;

            _fitCache[catalogId] = fit;
            return fit;
        }

        void EnsureLoader()
        {
            if (_catalog != null) return;
            _catalog = CatalogLoader.Load(out string assetRoot);
            _loader = new MapSpriteLoader(assetRoot);
        }

        static string Field(string[] v, int i) => (i < v.Length && v[i] != null) ? v[i].Trim() : "";

        static string Unescape(string s) => string.IsNullOrEmpty(s) ? s : s.Replace("\\n", "\n");

        static string[] ParseCsvLine(string line)
        {
            var result = new List<string>();
            var sb = new StringBuilder();
            bool inQuotes = false;
            for (int i = 0; i < line.Length; i++)
            {
                char ch = line[i];
                if (inQuotes)
                {
                    if (ch == '"')
                    {
                        if (i + 1 < line.Length && line[i + 1] == '"') { sb.Append('"'); i++; }
                        else inQuotes = false;
                    }
                    else sb.Append(ch);
                }
                else
                {
                    if (ch == '"') inQuotes = true;
                    else if (ch == ',') { result.Add(sb.ToString()); sb.Clear(); }
                    else sb.Append(ch);
                }
            }
            result.Add(sb.ToString());
            return result.ToArray();
        }
    }
}
