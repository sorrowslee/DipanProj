using System.Collections.Generic;
using UnityEngine;
using Dipan.Data;

/// <summary>替身（<see cref="BloodlineStand"/>）一種樣式的參數，一列 = StandTable.csv 的一列。欄位說明見 CSV 檔頭註解。</summary>
public class StandDef
{
    public string Key;
    public string Folder;              // SequenceImage 底下的相對路徑（替身＝某個血統角色，例 Bansheeborn/Banshee）
    public string IdleAnim = "idle";   // 待機動作資料夾名（循環）
    public string AttackAnim = "attack";
    public float Size = 1f;            // 替身 idle 第一幀的可見高 ÷ 宿主角色高（ScaledCharacterHeight，已含宿主 BodyScale）
    public float Lift = 0.2f;          // 替身可見腳底比宿主腳底高多少（× 宿主角色高）
    public float OffsetX = 0.3f;       // 替身中心離宿主中心多遠（× 宿主角色高；永遠在面向的反側＝身後）
    public float FloatAmp = 0f;        // 程式上下漂浮幅度（× 宿主角色高；idle 圖自己就會浮就填 0）
    public float FloatPeriod = 2.4f;   // 漂浮一個來回幾秒
    public int ReleaseFrame = -1;      // 出手幀（0 起算，解析時已減 1）；-1＝照表B 該資料夾的 AttackReleaseFrame
    public int ComboEnd = -1;          // 按著連發時每發播到第幾幀（0 起算）；-1＝出手幀後 4 張
    public float Alpha = 0.55f;        // 半透明（再乘宿主的 alpha）
    public float Fps = 12f;            // 待機播放速度；攻擊再乘宿主的 AttackFpsMul
    public float FlipTime = 0.35f;     // 宿主翻面時，替身從背後一側滑到另一側要幾秒
    public float FadeOut = 0.6f;       // 宿主倒下時消散秒數
    public float FadeIn = 0.5f;        // 宿主站起來後凝聚秒數
    public float FadeRise = 0.25f;     // 消散時往上飄多少（× 宿主角色高）
}

/// <summary>
/// `Assets/Data/StandTable.csv` 的載入與查詢（懶漢單例，2026-12-11）。
/// 來源：場景上的 <see cref="FamiliarTableProvider"/>.standCSV（主）→ 編輯器下直接讀 Assets/Data（後備，只在 Editor）。
/// </summary>
public class StandTable
{
    public const string FileName = "StandTable.csv";

    static StandTable _instance;
    public static StandTable Instance
    {
        get
        {
            if (_instance == null) { _instance = new StandTable(); _instance.Load(); }
            return _instance;
        }
    }

    /// <summary>進 Play 時丟掉單例（已關 Domain Reload；由 PlayModeStaticReset 呼叫）。</summary>
    public static void ResetForPlayMode() => _instance = null;

    readonly Dictionary<string, StandDef> _defs = new Dictionary<string, StandDef>();

    public bool TryGetDef(string key, out StandDef def)
        => _defs.TryGetValue((key ?? "").Trim().ToLowerInvariant(), out def);

    void Load()
    {
        var provider = Object.FindObjectOfType<FamiliarTableProvider>();
        string text = provider != null && provider.standCSV != null ? provider.standCSV.text : null;
#if UNITY_EDITOR
        if (text == null)
        {
            string p = System.IO.Path.Combine(Application.dataPath, "Data", FileName);
            if (System.IO.File.Exists(p))
            {
                Debug.LogWarning($"[StandTable] 場景上的 FamiliarTableProvider 沒拖 {FileName}，編輯器下改直接讀 Assets/Data/{FileName}。" +
                                 "打包前請在 GameManagers 的 FamiliarTableProvider 把 StandTable.csv 拖進 Stand CSV，否則 build 裡替身不會出現。");
                text = System.IO.File.ReadAllText(p);
            }
        }
#endif
        if (text == null) { Debug.LogWarning("[StandTable] 讀不到 StandTable.csv，替身整層不出現。"); return; }

        var t = CsvTable.Parse(text, "StandTable");
        foreach (var e in t.Errors) Debug.LogWarning("[StandTable] " + e);
        foreach (var r in t.Rows)
        {
            string key = r.Get("Key").Trim();
            if (key.Length == 0) continue;
            var d = new StandDef
            {
                Key = key,
                Folder = r.Get("Folder").Trim(),
                IdleAnim = Or(r.Get("IdleAnim"), "idle"),
                AttackAnim = Or(r.Get("AttackAnim"), "attack"),
                Size = r.GetFloat("Size", 1f),
                Lift = r.GetFloat("Lift", 0.2f),
                OffsetX = r.GetFloat("OffsetX", 0.3f),
                FloatAmp = r.GetFloat("FloatAmp", 0f),
                FloatPeriod = Mathf.Max(0.2f, r.GetFloat("FloatPeriod", 2.4f)),
                ReleaseFrame = r.GetInt("ReleaseFrame", 0) - 1,
                ComboEnd = r.GetInt("ComboEnd", 0) - 1,
                Alpha = Mathf.Clamp01(r.GetFloat("Alpha", 0.55f)),
                Fps = r.GetFloat("Fps", 12f),
                FlipTime = Mathf.Max(0.01f, r.GetFloat("FlipTime", 0.35f)),
                FadeOut = Mathf.Max(0.01f, r.GetFloat("FadeOut", 0.6f)),
                FadeIn = Mathf.Max(0.01f, r.GetFloat("FadeIn", 0.5f)),
                FadeRise = r.GetFloat("FadeRise", 0.25f),
            };
            if (d.Size <= 0.01f) d.Size = 1f;
            if (d.Fps <= 0.1f) d.Fps = 12f;
            _defs[key.ToLowerInvariant()] = d;
        }
        Debug.Log($"[StandTable] 載入 {_defs.Count} 種替身。");
    }

    static string Or(string s, string fallback) => string.IsNullOrWhiteSpace(s) ? fallback : s.Trim();
}
