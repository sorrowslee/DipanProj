using System.Collections.Generic;
using UnityEngine;
using Dipan.Data;

namespace Dipan.Vfx
{
    /// <summary>
    /// BloodSphereTable 的一列：一種「血球」長什麼樣、怎麼演（2026-12-11，DipanVfx；說明見 readme/DIPAN_VFX.md §4f）。
    /// 目前只給喝血統藥劑的變身演出用（BloodlineTransformFx：一般轉換用 ID 1、轉成第 3 階用 ID 2「神化」）。所有數值都是「留空＝預設」，
    /// 預設值＝作者 2026-12-11 在瀏覽器原型看過、定案的那一組（洶湧 0.7、高光 0，其餘照原型），
    /// 再加上同日實機回饋：冒出改兩段（先小血珠再長大）且更慢更不透明、洶湧高峰加長 1 秒、殘紅預設關。
    ///
    /// 時間軸（秒，0＝血球開始冒出）：
    /// <code>
    /// 0 ── GrowTime ──┬── SurgeRise ──┬── SurgeHold ──┬── SettleTime ──┬── ShrinkTime ──┬── TintFade
    ///   冒出、長大     │  洶湧漸強      │   洶湧高峰     │    平復         │   急縮回身體     │  殘紅淡出
    ///                  │       ↑ SwapTime（換外型，球完全不透明的時候）
    /// </code>
    /// </summary>
    public sealed class BloodSphereData
    {
        public int ID;
        public string Name;

        public string TexturePath = "";       // 可平鋪的血液紋理（Resources 相對路徑）；空＝只用程序花紋
        public Texture2D Texture;
        public float TexMix = 0.55f;          // 紋理比重（0＝純程序花紋）
        public float TexScale = 0.7f;         // 紋理密度

        public float Size = 1f;               // 血球大小倍率（1＝剛好包住趴姿再留一點邊）
        public float Aspect = 1.25f;          // 橫向比例（趴姿是寬的；1＝正圓）
        public float SurgeStrength = 0.7f;    // 洶湧強度
        public float FlowSpeed = 1f;          // 流動速度
        public float BeatStrength = 1f;       // 心跳強度
        public int DropCount = 10;            // 噴濺顆數（0～16）
        public float Specular = 0f;           // 濕潤高光（0＝無；小泡的反光也跟著它）
        public float Glow = 1f;               // 外圈紅光倍率

        public Color ColorDeep = new Color(0.17f, 0f, 0.016f);   // 都是 gamma 值，原樣傳給 shader（見 shader 檔頭）
        public Color ColorMid = new Color(0.5f, 0.02f, 0.04f);
        public Color ColorHi = new Color(0.95f, 0.16f, 0.12f);
        public Color ColorGlow = new Color(0.75f, 0.03f, 0.03f);

        public float GrowTime = 1.4f;         // 前 35% 是一顆小血珠，之後才長大包住全身
        public float GrowOpacity = 0.85f;     // 剛冒出來時的不透明度，長完變成 1（太透明的話小血珠疊在身上看不清楚）
        public float SurgeRise = 0.9f;
        public float SurgeHold = 1.7f;        // 洶湧最激烈的那段（2026-12-11 作者：再加 1 秒）
        public float SettleTime = 0.7f;
        public float ShrinkTime = 0.3f;
        public float SwapTime = 2.0f;         // 換外型的時間點（從開始算；一定要落在球完全長好、不透明之後）
        public float FlashAmt = 0.9f;         // 縮回最後的紅光閃一下（0＝不閃）

        public Color TintColor = new Color(1f, 0.22f, 0.2f);     // 殘紅（乘在角色上的顏色）
        public float TintStrength = 0f;       // 0＝不染（預設關：平塗版作者看起來像一層薄膜；改乘色後要用再打開）
        public float TintFade = 0.6f;         // 縮回後殘紅淡掉的秒數

        public float ShakeAmp = 0.04f;        // 洶湧高峰的畫面震動振幅（世界單位，呼叫端拿去震；0＝不震）

        // ── 神化：洶湧開始後由紅轉金（2026-12-11，第 2 階→第 3 階「象徵朝神明的身分轉換」；作者在原型定案）──
        public float GoldTime = 0f;           // 洶湧開始後幾秒內由紅轉成金；0＝不轉金（第 1 列一般轉換）
        public float GoldSpecular = 0.6f;     // 轉金後加上的金屬高光（跟著轉金漸強；熔金沒有反光會像黃色顏料）
        public Color GoldDeep = new Color(0.32f, 0.17f, 0.02f);  // 金色的暗部／中間／亮紋／外圈光（gamma 值，同上面四色）
        public Color GoldMid = new Color(0.86f, 0.56f, 0.12f);
        public Color GoldHi = new Color(1f, 0.92f, 0.55f);
        public Color GoldGlow = new Color(0.95f, 0.7f, 0.2f);
        public string Note = "";

        // ── 換算出的時間點 ──
        public float SurgeStart => GrowTime;
        public float PeakStart => GrowTime + SurgeRise;
        public float SettleStart => PeakStart + SurgeHold;
        public float ShrinkStart => SettleStart + SettleTime;
        public float ShrinkEnd => ShrinkStart + ShrinkTime;
        public float TotalTime => ShrinkEnd + TintFade;
    }

    /// <summary>BloodSphereTable 載入與查詢。主遊戲由 VfxManager 載入；地圖編輯器的特效預覽器直接讀 DipanProj_Main 的 CSV。</summary>
    public static class BloodSphereDatabase
    {
        public const string TableName = "BloodSphereTable";

        static readonly Dictionary<int, BloodSphereData> _rows = new Dictionary<int, BloodSphereData>();
        static readonly HashSet<int> _warnedMissing = new HashSet<int>();

        public static void ResetForPlayMode() { _rows.Clear(); _warnedMissing.Clear(); }

        public static BloodSphereData Get(int id)
        {
            if (id <= 0) return null;
            if (_rows.TryGetValue(id, out var d)) return d;
            if (_warnedMissing.Add(id))
                Debug.LogWarning($"[BloodSphere] BloodSphereTable 沒有 ID {id}（或還沒載入）。主遊戲：VfxManager 的 Blood Sphere CSV 欄要拖 Assets/Data/BloodSphereTable.csv。");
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
                var d = new BloodSphereData { ID = id, Name = row.Get("Name", $"#{id}") };
                d.TexturePath = row.Get("Texture", "").Trim();
                if (d.TexturePath.Length > 0)
                {
                    d.Texture = VfxAssets.LoadTexture(d.TexturePath);
                    if (d.Texture == null) Debug.LogWarning($"[BloodSphere] {d.Name}：找不到血液紋理 Resources/{d.TexturePath}，改用純程序花紋。");
                }
                d.TexMix = Mathf.Clamp01(row.GetFloat("TexMix", d.TexMix));
                d.TexScale = Mathf.Max(0.01f, row.GetFloat("TexScale", d.TexScale));
                d.Size = Mathf.Max(0.1f, row.GetFloat("Size", d.Size));
                d.Aspect = Mathf.Clamp(row.GetFloat("Aspect", d.Aspect), 0.5f, 2.5f);
                d.SurgeStrength = Mathf.Max(0f, row.GetFloat("SurgeStrength", d.SurgeStrength));
                d.FlowSpeed = Mathf.Max(0f, row.GetFloat("FlowSpeed", d.FlowSpeed));
                d.BeatStrength = Mathf.Max(0f, row.GetFloat("BeatStrength", d.BeatStrength));
                d.DropCount = Mathf.Clamp(row.GetInt("DropCount", d.DropCount), 0, BloodSphereFx.MaxDrops);
                d.Specular = Mathf.Max(0f, row.GetFloat("Specular", d.Specular));
                d.Glow = Mathf.Max(0f, row.GetFloat("Glow", d.Glow));
                d.ColorDeep = VfxAssets.ParseColor(row.Get("ColorDeep", ""), d.ColorDeep);
                d.ColorMid = VfxAssets.ParseColor(row.Get("ColorMid", ""), d.ColorMid);
                d.ColorHi = VfxAssets.ParseColor(row.Get("ColorHi", ""), d.ColorHi);
                d.ColorGlow = VfxAssets.ParseColor(row.Get("ColorGlow", ""), d.ColorGlow);
                d.GrowTime = Mathf.Max(0.05f, row.GetFloat("GrowTime", d.GrowTime));
                d.GrowOpacity = Mathf.Clamp01(row.GetFloat("GrowOpacity", d.GrowOpacity));
                d.SurgeRise = Mathf.Max(0.01f, row.GetFloat("SurgeRise", d.SurgeRise));
                d.SurgeHold = Mathf.Max(0f, row.GetFloat("SurgeHold", d.SurgeHold));
                d.SettleTime = Mathf.Max(0.01f, row.GetFloat("SettleTime", d.SettleTime));
                d.ShrinkTime = Mathf.Max(0.05f, row.GetFloat("ShrinkTime", d.ShrinkTime));
                d.SwapTime = row.GetFloat("SwapTime", d.SwapTime);
                d.FlashAmt = Mathf.Max(0f, row.GetFloat("FlashAmt", d.FlashAmt));
                d.TintColor = VfxAssets.ParseColor(row.Get("TintColor", ""), d.TintColor);
                d.TintStrength = Mathf.Clamp01(row.GetFloat("TintStrength", d.TintStrength));
                d.TintFade = Mathf.Max(0f, row.GetFloat("TintFade", d.TintFade));
                d.ShakeAmp = Mathf.Max(0f, row.GetFloat("ShakeAmp", d.ShakeAmp));
                d.GoldTime = Mathf.Max(0f, row.GetFloat("GoldTime", d.GoldTime));
                d.GoldSpecular = Mathf.Max(0f, row.GetFloat("GoldSpecular", d.GoldSpecular));
                d.GoldDeep = VfxAssets.ParseColor(row.Get("GoldDeep", ""), d.GoldDeep);
                d.GoldMid = VfxAssets.ParseColor(row.Get("GoldMid", ""), d.GoldMid);
                d.GoldHi = VfxAssets.ParseColor(row.Get("GoldHi", ""), d.GoldHi);
                d.GoldGlow = VfxAssets.ParseColor(row.Get("GoldGlow", ""), d.GoldGlow);
                d.Note = row.Get("Note", "");

                // 換外型一定要在「球完全長好、不透明」之後、開始縮回之前，否則會被看到換圖的那一幀。
                float opaqueAt = d.GrowTime;
                float clamped = Mathf.Clamp(d.SwapTime, opaqueAt, d.ShrinkStart - 0.05f);
                if (!Mathf.Approximately(clamped, d.SwapTime))
                {
                    Debug.LogWarning($"[BloodSphere] {d.Name}：SwapTime {d.SwapTime} 不在血球完全蓋住的區間（{opaqueAt:0.##}～{d.ShrinkStart - 0.05f:0.##} 秒），改用 {clamped:0.##}。");
                    d.SwapTime = clamped;
                }
                _rows[id] = d;
            }
        }
    }
}
