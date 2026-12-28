using System.Collections.Generic;
using UnityEngine;
using Dipan.Data;

namespace Dipan.Vfx
{
    /// <summary>
    /// RainCloudTable 的一列：一種「雨雲」長什麼樣、怎麼演（2026-12-28，應龍專武「應龍淚」；說明見 readme/DIPAN_VFX.md §4i）。
    /// 所有數值「留空＝預設」，預設＝作者看過說好的「小雨版」預覽影片，範圍另外縮小（玩家版半徑 1.95；夢境版 BulletScale 2.8 ＝預覽影片的 1.4 倍）。長度單位＝世界單位、BulletScale 1（玩家版）的大小。
    ///
    /// 時間軸（秒，0＝施放；雨下多久由呼叫端給＝配方 LifeTime）：
    /// <code>
    /// 0 ─ GatherTime ┐
    ///   烏雲聚攏      RainDelay ─ +HitDelay ──── 每 tick 傷害一次 ──── RainDelay＋雨秒數 ─ +DissipateTime
    ///                 開始下雨    第一次傷害                              雨停                雲散、積水退掉
    /// </code>
    /// </summary>
    public sealed class RainCloudData
    {
        public int ID;
        public string Name;
        public string CloudPath = "VfxEffects/RainCloud/storm_cloud";   // 烏雲（去背、sRGB）
        public string NoisePath = "VfxEffects/RainCloud/rain_noise";    // 平鋪雜訊（R 中 G 細 B 粗）
        public Texture2D Cloud, NoiseTex;

        // ── 範圍（呼叫端拿去算傷害；俯視橢圓）──
        public float Radius = 1.95f;           // 橫半徑
        public float Squash = 0.47f;           // 直半徑＝橫半徑 × 這個

        // ── 時間 ──
        public float GatherTime = 0.55f;
        public float RainDelay = 0.42f;
        public float HitDelay = 0.20f;
        public float DissipateTime = 1.75f;

        // ── 雨勢 ──
        public float Density = 0.50f;          // 1＝第一版大雨
        public float Bright = 0.72f;
        public float DropWidth = 0.80f;
        public float Veil = 0.30f;             // 整片水幕與水霧（越大越看不清敵人）

        // ── 外觀 ──
        public float CloudHeight = 4.1f;       // 橫半徑 3.9（RainCloudFx.RefRadius）時雲心離雨區中心多高；雨區小就自動低一點、大就高一點
        public float PoolSize = 0.88f;
        public float ShadowDark = 0.80f;
        public float SplashSize = 0.5f;        // 打在敵人身上的水花多大

        /// <summary>有追蹤時的移動速度（世界單位/秒）＝追蹤轉速（度/秒）÷60 × 這個（lv1＝60、每級 +30）。</summary>
        public float FollowSpeed = 1.2f;
        public string Note = "";
    }

    /// <summary>RainCloudTable 載入與查詢。主遊戲由 VfxManager 載入；地圖編輯器的特效預覽器直接讀 DipanProj_Main 的 CSV。</summary>
    public static class RainCloudDatabase
    {
        public const string TableName = "RainCloudTable";

        static readonly Dictionary<int, RainCloudData> _rows = new Dictionary<int, RainCloudData>();
        static readonly HashSet<int> _warnedMissing = new HashSet<int>();

        public static void ResetForPlayMode() { _rows.Clear(); _warnedMissing.Clear(); }

        public static IEnumerable<RainCloudData> All => _rows.Values;

        public static RainCloudData Get(int id)
        {
            if (id <= 0) return null;
            if (_rows.TryGetValue(id, out var d)) return d;
            if (_warnedMissing.Add(id))
                Debug.LogWarning($"[RainCloud] RainCloudTable 沒有 ID {id}（或還沒載入）。主遊戲：VfxManager 的 Rain Cloud CSV 欄要拖 Assets/Data/RainCloudTable.csv。");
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
                var d = new RainCloudData { ID = id, Name = row.Get("Name", $"#{id}") };
                string cloud = row.Get("Cloud", "").Trim(), noise = row.Get("Noise", "").Trim();
                if (cloud.Length > 0) d.CloudPath = cloud;
                if (noise.Length > 0) d.NoisePath = noise;
                d.Cloud = VfxAssets.LoadTexture(d.CloudPath);
                d.NoiseTex = VfxAssets.LoadTexture(d.NoisePath);
                if (d.Cloud == null || d.NoiseTex == null)
                    Debug.LogWarning($"[RainCloud] {d.Name}：找不到 Resources/{d.CloudPath} 或 {d.NoisePath}，雨雲不會顯示。");
                if (d.NoiseTex != null) d.NoiseTex.wrapMode = TextureWrapMode.Repeat;   // 地圖編輯器的取圖只有橫向平鋪

                d.Radius = Mathf.Max(0.1f, row.GetFloat("Radius", d.Radius));
                d.Squash = Mathf.Clamp(row.GetFloat("Squash", d.Squash), 0.1f, 1f);
                d.GatherTime = Mathf.Max(0.05f, row.GetFloat("GatherTime", d.GatherTime));
                d.RainDelay = Mathf.Max(0f, row.GetFloat("RainDelay", d.RainDelay));
                d.HitDelay = Mathf.Max(0f, row.GetFloat("HitDelay", d.HitDelay));
                d.DissipateTime = Mathf.Max(0.5f, row.GetFloat("DissipateTime", d.DissipateTime));
                d.Density = Mathf.Clamp(row.GetFloat("Density", d.Density), 0f, 1.25f);
                d.Bright = Mathf.Max(0f, row.GetFloat("Bright", d.Bright));
                d.DropWidth = Mathf.Max(0.05f, row.GetFloat("DropWidth", d.DropWidth));
                d.Veil = Mathf.Max(0f, row.GetFloat("Veil", d.Veil));
                d.CloudHeight = Mathf.Max(0f, row.GetFloat("CloudHeight", d.CloudHeight));
                d.PoolSize = Mathf.Clamp(row.GetFloat("PoolSize", d.PoolSize), 0f, 1.2f);
                d.ShadowDark = Mathf.Clamp01(row.GetFloat("ShadowDark", d.ShadowDark));
                d.SplashSize = Mathf.Max(0f, row.GetFloat("SplashSize", d.SplashSize));
                d.FollowSpeed = Mathf.Max(0f, row.GetFloat("FollowSpeed", d.FollowSpeed));
                d.Note = row.Get("Note", "");
                _rows[id] = d;
            }
        }
    }
}
