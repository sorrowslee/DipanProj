using System.Collections.Generic;
using UnityEngine;
using Dipan.Data;

namespace Dipan.Vfx
{
    /// <summary>
    /// ThunderPalmTable 的一列：一種「雷電巨掌」長什麼樣、怎麼演（2026-12-23，化神期專武「雷神驚蟄」；說明見 readme/DIPAN_VFX.md §4h）。
    /// 所有數值「留空＝預設」，預設＝作者看過說好的網頁預覽（tools/art/bloodline_SpiritRoot/fx/palm_preview.html）。
    /// 長度單位＝世界單位、BulletScale 1（玩家版）的大小；標「×掌大小」的會跟著 Size × BulletScale 一起放大。
    ///
    /// 時間軸（秒，0＝施放）：
    /// <code>
    /// 0 ──── FormTime ─ +HangTime ─ +SlamTime ＝命中 ─ +HoldTime ─ +DissolveTime
    ///   電匯聚、手從腕往指尖長出  │抬高蓄力│急速拍下 │★傷害、地面爬電│按在地上  │碎成電光散掉
    ///   地面映出掌形                                   └──── ScorchTime：焦黑掌印＋殘電，最後 0.9 秒淡掉 ────
    /// </code>
    /// </summary>
    public sealed class ThunderPalmData
    {
        public int ID;
        public string Name;
        public string HandPath = "VfxEffects/ThunderPalm/palm_hand";   // 手圖（純黑底、sRGB）
        public string MaskPath = "VfxEffects/ThunderPalm/palm_mask";   // R＝輪廓距離場、G＝沿骨 0→1、B＝雷紋
        public Texture2D Hand, Mask;

        public float Size = 4.6f;              // 手圖一邊的世界長度（看得見的手約 0.86 倍寬、0.9 倍高）

        // ── 時間 ──
        public float FormTime = 0.44f;
        public float HangTime = 0.12f;
        public float SlamTime = 0.10f;
        public float HoldTime = 0.44f;
        public float DissolveTime = 0.42f;
        public float ScorchTime = 2.74f;

        public float HoverHeight = 0.435f;     // 拍下前抬到多高（×掌大小）

        // ── 判定（呼叫端拿去算傷害；俯視橢圓，圓心＝掌心）──
        public float HitRadius = 0.43f;        // 橫半徑（×掌大小）
        public float HitSquash = 0.95f;        // 直半徑＝橫半徑 × 這個

        // ── 連擊時的落點 ──
        public float ComboOffset = 0.45f;      // 第 2 掌落右邊、第 3 掌落左邊，各偏多少（×掌大小）

        // ── 外觀 ──
        public int GroundArcs = 22;            // 命中後往四周爬的電弧條數
        public float GroundArcLength = 1f;     // 電弧長度倍率
        public float Gain = 1f;                // 手與電弧的亮度倍率
        public string Note = "";

        /// <summary>拍到地上（結算傷害）那一刻。</summary>
        public float ImpactTime => FormTime + HangTime + SlamTime;
        /// <summary>手完全散掉。</summary>
        public float HandEndTime => ImpactTime + HoldTime + DissolveTime;
        public float EndTime => Mathf.Max(HandEndTime + 0.4f, ImpactTime + ScorchTime);

        /// <summary>
        /// 連擊第 <paramref name="index"/> 掌（0 起算）的落點偏移與左右手：
        /// 第 1 掌正中（右手）→ 第 2 掌右邊（左手）→ 第 3 掌左邊（右手）→ 再從正中循環。
        /// 巨掌的主人在畫面上方、面向鏡頭，所以他的左手落在畫面右邊，兩掌並排時拇指相對。
        /// </summary>
        public Vector2 ComboPlacement(int index, float scale, out bool leftHand)
        {
            float k = Size * scale;
            int slot = ((index % 3) + 3) % 3;
            leftHand = slot == 1;
            if (slot == 1) return new Vector2(ComboOffset, -0.03f) * k;
            if (slot == 2) return new Vector2(-ComboOffset, 0.05f) * k;
            return Vector2.zero;
        }
    }

    /// <summary>ThunderPalmTable 載入與查詢。主遊戲由 VfxManager 載入；地圖編輯器的特效預覽器直接讀 DipanProj_Main 的 CSV。</summary>
    public static class ThunderPalmDatabase
    {
        public const string TableName = "ThunderPalmTable";

        static readonly Dictionary<int, ThunderPalmData> _rows = new Dictionary<int, ThunderPalmData>();
        static readonly HashSet<int> _warnedMissing = new HashSet<int>();

        public static void ResetForPlayMode() { _rows.Clear(); _warnedMissing.Clear(); }

        public static IEnumerable<ThunderPalmData> All => _rows.Values;

        public static ThunderPalmData Get(int id)
        {
            if (id <= 0) return null;
            if (_rows.TryGetValue(id, out var d)) return d;
            if (_warnedMissing.Add(id))
                Debug.LogWarning($"[ThunderPalm] ThunderPalmTable 沒有 ID {id}（或還沒載入）。主遊戲：VfxManager 的 Thunder Palm CSV 欄要拖 Assets/Data/ThunderPalmTable.csv。");
            return null;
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
                var d = new ThunderPalmData { ID = id, Name = row.Get("Name", $"#{id}") };
                string hand = row.Get("Hand", "").Trim(), mask = row.Get("Mask", "").Trim();
                if (hand.Length > 0) d.HandPath = hand;
                if (mask.Length > 0) d.MaskPath = mask;
                d.Hand = VfxAssets.LoadTexture(d.HandPath);
                d.Mask = VfxAssets.LoadTexture(d.MaskPath);
                if (d.Hand == null || d.Mask == null)
                    Debug.LogWarning($"[ThunderPalm] {d.Name}：找不到 Resources/{d.HandPath} 或 {d.MaskPath}，巨掌不會顯示。");

                d.Size = Mathf.Max(0.1f, row.GetFloat("Size", d.Size));
                d.FormTime = Mathf.Max(0.1f, row.GetFloat("FormTime", d.FormTime));
                d.HangTime = Mathf.Max(0f, row.GetFloat("HangTime", d.HangTime));
                d.SlamTime = Mathf.Max(0.02f, row.GetFloat("SlamTime", d.SlamTime));
                d.HoldTime = Mathf.Max(0f, row.GetFloat("HoldTime", d.HoldTime));
                d.DissolveTime = Mathf.Max(0.05f, row.GetFloat("DissolveTime", d.DissolveTime));
                d.ScorchTime = Mathf.Max(1f, row.GetFloat("ScorchTime", d.ScorchTime));
                d.HoverHeight = Mathf.Max(0f, row.GetFloat("HoverHeight", d.HoverHeight));
                d.HitRadius = Mathf.Max(0.01f, row.GetFloat("HitRadius", d.HitRadius));
                d.HitSquash = Mathf.Clamp(row.GetFloat("HitSquash", d.HitSquash), 0.1f, 2f);
                d.ComboOffset = row.GetFloat("ComboOffset", d.ComboOffset);
                d.GroundArcs = Mathf.Clamp(row.GetInt("GroundArcs", d.GroundArcs), 0, 60);
                d.GroundArcLength = Mathf.Max(0f, row.GetFloat("GroundArcLength", d.GroundArcLength));
                d.Gain = Mathf.Max(0f, row.GetFloat("Gain", d.Gain));
                d.Note = row.Get("Note", "");
                _rows[id] = d;
            }
        }
    }
}
