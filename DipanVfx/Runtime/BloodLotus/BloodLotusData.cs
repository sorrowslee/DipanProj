using System.Collections.Generic;
using UnityEngine;
using Dipan.Data;

namespace Dipan.Vfx
{
    /// <summary>
    /// BloodLotusTable 的一列：一種「血蓮花」長什麼樣、怎麼演（2026-12-21，該隱專武「血花落」；說明見 readme/DIPAN_VFX.md §4g）。
    /// 所有數值「留空＝預設」，預設＝作者看過的模擬第五版（tools/art/bloodline_Bloodborn/fx/blood_lotus_sim.py）再「多轉一秒」。
    /// 長度單位＝世界單位、BulletScale 1（玩家版）的大小；夢境版 BulletScale 2＝作者說的「2～3 個該隱大」。
    ///
    /// 時間軸（秒，0＝花苞冒出）：
    /// <code>
    /// 0 ─ BudTime ─ Stage1 ─ Stage2 ─ Stage3 ─ SpinStart ──── SpinEnd ─ +DetachTime ─ 飛 FlyLife
    ///   花苞長出 │第1段   │第2段   │第3段  │         外圈順轉、中圈逆轉、越轉越快   │脫落躺平 │→ 交接成子彈、直線飛出
    ///   （打一下）  （每段結束各打一下，範圍一段比一段大）                                  剩下的內圈＋蓮蓬淡出
    /// </code>
    /// </summary>
    public sealed class BloodLotusData
    {
        public int ID;
        public string Name;
        public string AtlasPath = "VfxEffects/BloodLotus/lotus_atlas";   // 零件圖集（版面固定，見 BloodLotusFx.Rects）
        public Texture2D Atlas;

        // ── 花瓣（三圈：外／中／內）──
        public int OuterCount = 8, MidCount = 8, InnerCount = 6;
        public float MidPhase = 22.5f;                 // 中圈跟外圈錯開幾度（內圈跟外圈對齊）
        public float OuterLength = 1.68f, MidLength = 1.39f, InnerLength = 1.02f;   // 花瓣長（根→尖）
        public float OuterRoot = 0.146f, MidRoot = 0.102f, InnerRoot = 0.058f;      // 根部離花心多遠
        public float PodSize = 0.615f;                 // 蓮蓬寬
        public float Squash = 0.45f;                   // 俯視：地面上的 y 壓扁比例（垂直方向自動用 √(1−Squash²)）

        // 傾角（度；0＝直立、90＝平躺、負＝往內收）：花苞｜第1段｜第2段｜第3段
        public float[] OuterTilt = { -18f, 30f, 58f, 80f };
        public float[] MidTilt = { -18f, 18f, 38f, 55f };
        public float[] InnerTilt = { -18f, -6f, 4f, 12f };
        public float MidLag = 0.05f, InnerLag = 0.10f;   // 中圈／內圈比外圈晚幾秒動（花苞那段）；綻放各段再各晚 0.05

        // ── 時間 ──
        public float BudTime = 0.35f;                  // 花苞長滿（打第一下）
        public float BudFrom = 0.35f;                  // 花苞剛冒出時的大小倍率
        public float BudWidth = 0.65f;                 // 花苞時花瓣收窄成幾成（開了恢復 1）
        public float Stage1 = 0.55f, Stage2 = 0.80f, Stage3 = 1.05f;   // 三段綻放的結束時間（各打一下）
        public float SpinStart = 1.15f;
        public float SpinEnd = 2.85f;                  // 模擬第五版 1.85，作者 2026-12-21：多轉一秒再射
        public float SpinSpeed = 305f;                 // 旋轉加速度係數（度）：角度＝係數×(0.4t＋1.4t²)；實際會微調讓放出時兩圈剛好錯開半格
        public float DetachTime = 0.12f;               // 脫落：從斜立躺平、往外滑（作者：射出去的要是同一片、大小不變）
        public float FlySpeed = 10.24f;                // 飛行速度（世界單位／秒，× BulletScale；俯視下往上下飛的看起來會比較慢）
        public float FlyLife = 0.85f;                  // 交接後飛幾秒（最後 0.25 秒淡出；子彈同壽命）
        public float RestFade = 0.70f;                 // 射完剩下的內圈＋蓮蓬幾秒淡完（射出後 0.15 秒開始）

        // ── 判定（呼叫端拿去算傷害）──
        public float BudHitRadius = 0.586f;            // 花苞那一下的範圍半徑（× BulletScale）；三段的半徑＝外瓣尖投到地上的距離（程式算）
        public float PetalHitRadius = 0.35f;           // 飛出去的花瓣判定半徑＝花瓣長 × 這個

        // ── 外觀 ──
        public float Cover = 0.6f;                     // 半透明虛影：蓋掉底下多少（0～1）
        public float Gain = 0.82f;                     // 花瓣原色亮度（>Cover 的部分＝發光感）
        public float GlowStrength = 0.18f;             // 外圍暗紅光暈（加色）
        public Color GlowColor = new Color(0.9f, 0.05f, 0.08f);
        public string Note = "";

        public float ReleaseTime => SpinEnd + DetachTime;
        public float EndTime => Mathf.Max(ReleaseTime + FlyLife, SpinEnd + 0.15f + RestFade) + 0.05f;
    }

    /// <summary>BloodLotusTable 載入與查詢。主遊戲由 VfxManager 載入；地圖編輯器的特效預覽器直接讀 DipanProj_Main 的 CSV。</summary>
    public static class BloodLotusDatabase
    {
        public const string TableName = "BloodLotusTable";

        static readonly Dictionary<int, BloodLotusData> _rows = new Dictionary<int, BloodLotusData>();
        static readonly HashSet<int> _warnedMissing = new HashSet<int>();

        public static void ResetForPlayMode() { _rows.Clear(); _warnedMissing.Clear(); }

        public static IEnumerable<BloodLotusData> All => _rows.Values;

        public static BloodLotusData Get(int id)
        {
            if (id <= 0) return null;
            if (_rows.TryGetValue(id, out var d)) return d;
            if (_warnedMissing.Add(id))
                Debug.LogWarning($"[BloodLotus] BloodLotusTable 沒有 ID {id}（或還沒載入）。主遊戲：VfxManager 的 Blood Lotus CSV 欄要拖 Assets/Data/BloodLotusTable.csv。");
            return null;
        }

        static float[] Tilts(CsvRow row, string col, float[] def)
        {
            string s = row.Get(col, "").Trim();
            if (s.Length == 0) return def;
            var parts = s.Split('|');
            var r = (float[])def.Clone();
            for (int i = 0; i < r.Length && i < parts.Length; i++)
                if (float.TryParse(parts[i].Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var v)) r[i] = v;
            return r;
        }

        public static void LoadFromText(string text)
        {
            _rows.Clear();
            _warnedMissing.Clear();
            var table = CsvTable.Parse(text ?? "", TableName);
            table.Require("ID", "Name");
            foreach (var err in table.Errors) Debug.LogError(err);
            foreach (var row in table.Rows)
            {
                int id = row.GetInt("ID", 0);
                if (id <= 0) continue;
                var d = new BloodLotusData { ID = id, Name = row.Get("Name", $"#{id}") };
                string atlas = row.Get("Atlas", "").Trim();
                if (atlas.Length > 0) d.AtlasPath = atlas;
                d.Atlas = VfxAssets.LoadTexture(d.AtlasPath);
                if (d.Atlas == null) Debug.LogWarning($"[BloodLotus] {d.Name}：找不到零件圖集 Resources/{d.AtlasPath}，蓮花不會顯示。");

                d.OuterCount = Mathf.Clamp(row.GetInt("OuterCount", d.OuterCount), 0, 16);
                d.MidCount = Mathf.Clamp(row.GetInt("MidCount", d.MidCount), 0, 16);
                d.InnerCount = Mathf.Clamp(row.GetInt("InnerCount", d.InnerCount), 0, 16);
                d.MidPhase = row.GetFloat("MidPhase", d.MidPhase);
                d.OuterLength = Mathf.Max(0.01f, row.GetFloat("OuterLength", d.OuterLength));
                d.MidLength = Mathf.Max(0.01f, row.GetFloat("MidLength", d.MidLength));
                d.InnerLength = Mathf.Max(0.01f, row.GetFloat("InnerLength", d.InnerLength));
                d.OuterRoot = Mathf.Max(0f, row.GetFloat("OuterRoot", d.OuterRoot));
                d.MidRoot = Mathf.Max(0f, row.GetFloat("MidRoot", d.MidRoot));
                d.InnerRoot = Mathf.Max(0f, row.GetFloat("InnerRoot", d.InnerRoot));
                d.PodSize = Mathf.Max(0f, row.GetFloat("PodSize", d.PodSize));
                d.Squash = Mathf.Clamp(row.GetFloat("Squash", d.Squash), 0.1f, 0.95f);
                d.OuterTilt = Tilts(row, "OuterTilt", d.OuterTilt);
                d.MidTilt = Tilts(row, "MidTilt", d.MidTilt);
                d.InnerTilt = Tilts(row, "InnerTilt", d.InnerTilt);
                d.MidLag = Mathf.Max(0f, row.GetFloat("MidLag", d.MidLag));
                d.InnerLag = Mathf.Max(0f, row.GetFloat("InnerLag", d.InnerLag));
                d.BudTime = Mathf.Max(0.05f, row.GetFloat("BudTime", d.BudTime));
                d.BudFrom = Mathf.Clamp(row.GetFloat("BudFrom", d.BudFrom), 0.05f, 1f);
                d.BudWidth = Mathf.Clamp(row.GetFloat("BudWidth", d.BudWidth), 0.2f, 1f);
                d.Stage1 = row.GetFloat("Stage1", d.Stage1);
                d.Stage2 = row.GetFloat("Stage2", d.Stage2);
                d.Stage3 = row.GetFloat("Stage3", d.Stage3);
                d.SpinStart = row.GetFloat("SpinStart", d.SpinStart);
                d.SpinEnd = row.GetFloat("SpinEnd", d.SpinEnd);
                d.SpinSpeed = Mathf.Max(0f, row.GetFloat("SpinSpeed", d.SpinSpeed));
                d.DetachTime = Mathf.Max(0.02f, row.GetFloat("DetachTime", d.DetachTime));
                d.FlySpeed = Mathf.Max(0f, row.GetFloat("FlySpeed", d.FlySpeed));
                d.FlyLife = Mathf.Max(0.05f, row.GetFloat("FlyLife", d.FlyLife));
                d.RestFade = Mathf.Max(0.05f, row.GetFloat("RestFade", d.RestFade));
                d.BudHitRadius = Mathf.Max(0f, row.GetFloat("BudHitRadius", d.BudHitRadius));
                d.PetalHitRadius = Mathf.Max(0.01f, row.GetFloat("PetalHitRadius", d.PetalHitRadius));
                d.Cover = Mathf.Clamp01(row.GetFloat("Cover", d.Cover));
                d.Gain = Mathf.Max(0f, row.GetFloat("Gain", d.Gain));
                d.GlowStrength = Mathf.Max(0f, row.GetFloat("GlowStrength", d.GlowStrength));
                d.GlowColor = VfxAssets.ParseColor(row.Get("GlowColor", ""), d.GlowColor);
                d.Note = row.Get("Note", "");

                // 時間要依序：花苞 < 三段 < 開始轉 < 放出；填錯就夾回去並警告
                float prev = d.BudTime;
                d.Stage1 = Fix(d, "Stage1", d.Stage1, prev + 0.05f); prev = d.Stage1;
                d.Stage2 = Fix(d, "Stage2", d.Stage2, prev + 0.05f); prev = d.Stage2;
                d.Stage3 = Fix(d, "Stage3", d.Stage3, prev + 0.05f); prev = d.Stage3;
                d.SpinStart = Fix(d, "SpinStart", d.SpinStart, prev); prev = d.SpinStart;
                d.SpinEnd = Fix(d, "SpinEnd", d.SpinEnd, prev + 0.1f);
                _rows[id] = d;
            }
        }

        static float Fix(BloodLotusData d, string col, float v, float min)
        {
            if (v >= min) return v;
            Debug.LogWarning($"[BloodLotus] {d.Name}：{col}={v} 比前一段早，夾成 {min}。");
            return min;
        }
    }
}
