using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using Dipan.Data;
using Dipan.Gacha;

namespace Dipan.Memory
{
    /// <summary>版型裡的一個元素（MemoryLayoutTable.csv 的一列）。座標＝1920×1080 設計稿像素、原點左上。</summary>
    public class MemoryLayoutElement
    {
        public string Element;
        public float X, Y, W, H;
        public int FontSize;
        public bool Vertical;
        public int Order;
    }

    /// <summary>一個版型＝一組元素。</summary>
    public class MemoryLayout
    {
        public string LayoutId;
        public readonly Dictionary<string, MemoryLayoutElement> Elements = new Dictionary<string, MemoryLayoutElement>();

        public MemoryLayoutElement Get(string element)
            => Elements.TryGetValue(element, out var e) ? e : null;
    }

    /// <summary>某系列在燃燈記憶裡的設定（MemoryBloodlineTable.csv 的一列；沒列到的系列用預設值）。</summary>
    public class MemoryBloodlineDef
    {
        public int SeriesId;
        public string LayoutId = MemoryTables.DefaultLayoutId;
        public string Background;           // Resources 路徑；空＝漸層
        public Color SkyTop = new Color(0.20f, 0.17f, 0.23f);
        public Color SkyBottom = new Color(0.07f, 0.06f, 0.08f);
        public Color SilhouetteColor = new Color(0.10f, 0.07f, 0.13f, 0.88f);
        public string SealChar;             // 空＝系列名第一個字

        /// <summary>各階的燃燈記憶專用圖（Resources 路徑；[0]＝第 1 階）。空＝沿用對話立繪。</summary>
        public readonly string[] StageArt = new string[BloodlineSeriesTable.MaxStage];
        /// <summary>各階「還沒取得時」的專用剪影圖。空＝把上面那張圖乘上 <see cref="SilhouetteColor"/>。</summary>
        public readonly string[] StageSilhouette = new string[BloodlineSeriesTable.MaxStage];
    }

    /// <summary>
    /// 燃燈記憶的兩張表：版型表（MemoryLayoutTable.csv）＋各系列設定（MemoryBloodlineTable.csv）。
    /// 由場景上 <see cref="GachaTableProvider"/> 的兩個欄位提供（同 BloodlineSeriesTable 的作法）。
    /// 見 readme/BURNING_LAMP_MEMORY.md。
    /// </summary>
    public static class MemoryTables
    {
        public const string DefaultLayoutId = "Default";

        /// <summary>各血統文字的語言表編號：14100＋SeriesId×10＋k。</summary>
        public static int HintLangId(int seriesId, int stage) => 14100 + seriesId * 10 + stage;          // k=1~3：還沒取得時
        public static int DetailLangId(int seriesId, int stage) => 14100 + seriesId * 10 + 3 + stage;    // k=4~6：取得後

        static Dictionary<string, MemoryLayout> _layouts;
        static Dictionary<int, MemoryBloodlineDef> _bloodlines;
        static bool _warnedLayout, _warnedBloodline;

        public static void ResetForPlayMode()
        {
            _layouts = null; _bloodlines = null;
            _warnedLayout = _warnedBloodline = false;
        }

        /// <summary>取版型；找不到就退回 Default；連 Default 都沒有回 null（表沒接上）。</summary>
        public static MemoryLayout GetLayout(string layoutId)
        {
            EnsureLayouts();
            if (_layouts == null) return null;
            if (!string.IsNullOrEmpty(layoutId) && _layouts.TryGetValue(layoutId, out var l)) return l;
            if (!string.IsNullOrEmpty(layoutId) && layoutId != DefaultLayoutId)
                Debug.LogWarning($"[MemoryTables] 版型「{layoutId}」在 MemoryLayoutTable.csv 找不到，改用 {DefaultLayoutId}。");
            return _layouts.TryGetValue(DefaultLayoutId, out var d) ? d : null;
        }

        /// <summary>取某系列的設定；表沒列到回一份全預設值（不回 null）。</summary>
        public static MemoryBloodlineDef GetBloodline(int seriesId)
        {
            EnsureBloodlines();
            if (_bloodlines != null && _bloodlines.TryGetValue(seriesId, out var d)) return d;
            return new MemoryBloodlineDef { SeriesId = seriesId };
        }

        // ───────────────────────── 載入 ─────────────────────────

        static void EnsureLayouts()
        {
            if (_layouts != null) return;
            var ta = GachaTableProvider.MemoryLayoutTableCsv;
            if (ta == null || string.IsNullOrWhiteSpace(ta.text))
            {
                if (!_warnedLayout)
                {
                    _warnedLayout = true;
                    Debug.LogWarning("[MemoryTables] 找不到 MemoryLayoutTable.csv。請把 Assets/Data/MemoryLayoutTable.csv " +
                                     "拖進場景上 GachaTableProvider 的「Memory Layout Table CSV」欄。");
                }
                return;
            }

            var dict = new Dictionary<string, MemoryLayout>();
            foreach (var v in Rows(ta.text))
            {
                string id = CsvUtil.Field(v, 0);
                string el = CsvUtil.Field(v, 1);
                if (id.Length == 0 || el.Length == 0) continue;
                if (!dict.TryGetValue(id, out var layout)) dict[id] = layout = new MemoryLayout { LayoutId = id };
                layout.Elements[el] = new MemoryLayoutElement
                {
                    Element = el,
                    X = CsvUtil.FieldFloat(v, 2, 0f),
                    Y = CsvUtil.FieldFloat(v, 3, 0f),
                    W = CsvUtil.FieldFloat(v, 4, 0f),
                    H = CsvUtil.FieldFloat(v, 5, 0f),
                    FontSize = CsvUtil.FieldInt(v, 6, 0),
                    Vertical = CsvUtil.FieldInt(v, 7, 0) != 0,
                    Order = CsvUtil.FieldInt(v, 8, 0),
                };
            }
            _layouts = dict;
            if (!_layouts.ContainsKey(DefaultLayoutId))
                Debug.LogWarning($"[MemoryTables] MemoryLayoutTable.csv 沒有 {DefaultLayoutId} 版型——沒指定版型的系列會整頁空白。");
        }

        static void EnsureBloodlines()
        {
            if (_bloodlines != null) return;
            var ta = GachaTableProvider.MemoryBloodlineTableCsv;
            if (ta == null || string.IsNullOrWhiteSpace(ta.text))
            {
                if (!_warnedBloodline)
                {
                    _warnedBloodline = true;
                    Debug.LogWarning("[MemoryTables] 找不到 MemoryBloodlineTable.csv。請把 Assets/Data/MemoryBloodlineTable.csv " +
                                     "拖進場景上 GachaTableProvider 的「Memory Bloodline Table CSV」欄。（沒接上時全部系列用預設值。）");
                }
                return;
            }

            var dict = new Dictionary<int, MemoryBloodlineDef>();
            foreach (var v in Rows(ta.text))
            {
                int sid = CsvUtil.FieldInt(v, 0, 0);
                if (sid <= 0) continue;
                var d = new MemoryBloodlineDef { SeriesId = sid };
                string layout = CsvUtil.Field(v, 1);
                if (layout.Length > 0) d.LayoutId = layout;
                d.Background = CsvUtil.Field(v, 2);
                if (TryColor(CsvUtil.Field(v, 3), out var c)) d.SkyTop = c;
                if (TryColor(CsvUtil.Field(v, 4), out c)) d.SkyBottom = c;
                if (TryColor(CsvUtil.Field(v, 5), out c)) d.SilhouetteColor = c;
                d.SealChar = CsvUtil.Field(v, 6);
                for (int k = 0; k < BloodlineSeriesTable.MaxStage; k++)
                {
                    d.StageArt[k] = CsvUtil.Field(v, 7 + k);
                    d.StageSilhouette[k] = CsvUtil.Field(v, 7 + BloodlineSeriesTable.MaxStage + k);
                }
                dict[sid] = d;
            }
            _bloodlines = dict;
        }

        static IEnumerable<string[]> Rows(string text)
        {
            var lines = text.Split('\n');
            for (int i = 1; i < lines.Length; i++)   // 第 0 行是表頭
            {
                string line = lines[i].TrimEnd('\r').Trim();
                if (line.Length == 0 || line.StartsWith("#")) continue;
                yield return CsvUtil.SplitLine(line);
            }
        }

        /// <summary>#RRGGBB／#RRGGBBAA → Color。空字串或格式錯回 false（呼叫端維持預設值）。</summary>
        static bool TryColor(string s, out Color c)
        {
            c = Color.white;
            if (string.IsNullOrEmpty(s)) return false;
            if (ColorUtility.TryParseHtmlString(s.StartsWith("#") ? s : "#" + s, out c)) return true;
            Debug.LogWarning($"[MemoryTables] 顏色「{s}」看不懂（請填 #RRGGBB 或 #RRGGBBAA），改用預設。");
            return false;
        }
    }
}
