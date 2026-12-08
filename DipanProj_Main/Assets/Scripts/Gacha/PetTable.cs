using System.Collections.Generic;
using UnityEngine;
using Dipan.Data;

/// <summary>寵物（<see cref="BloodlinePet"/>）一種樣式的參數，一列 = PetTable.csv 的一列。欄位說明見 CSV 檔頭註解。</summary>
public class PetDef
{
    public string Key;
    public string Folder;              // SequenceImage 底下的相對路徑，例 Yomiborn/Companions/IzanamiCat
    public float Size = 0.24f;         // 站著（idle 第一幀）的可見高 ÷ 人類角色高（不乘宿主 BodyScale）
    public float Fps = 12f, RunFps = 16f, TransitionFps = 15f;
    // 各動作相對 idle 的大小補正（AutoSprite 各動作畫的貓大小不一），索引＝BloodlinePet.Clip
    public float[] ClipScale = { 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f };
    public float FollowDist = 0.55f;   // 沿路徑落後宿主多遠就停（× 角色高）
    public float StartDist = 0.9f;     // 停著時，路徑距離超過多少才起步（× 角色高）
    public float RunDist = 1.6f;       // 超過多少改用跑的（× 角色高）
    public float WalkSpeed = 0.5f;     // × 角色高／秒
    public float RunSpeed = 2.8f;      // × 角色高／秒
    public float CatchUpMul = 1.15f;   // 跑步至少是宿主目前速度的幾倍（宿主加速也追得上）
    public float TeleportDist = 10f;   // 落後超過這個距離（× 角色高）直接出現在宿主身後
    public float SitMin = 3f, SitMax = 6f;     // 停下來幾秒後坐下
    public float LieMin = 8f, LieMax = 14f;    // 坐了幾秒後趴下睡
    public int WakeLieFrame = 9;       // 醒來：lieDown 倒播到第幾幀（0 起算，解析時已減 1）……
    public int WakeUpFrame = 6;        // ……接 wakeUp 的第幾幀（0 起算）
    public float AppearTime = 0.8f;    // 出現時淡入秒數
    public float ShadowWidth = 0.85f;  // 影子寬 ＝ 該動作可見寬 × 此值
}

/// <summary>
/// `Assets/Data/PetTable.csv` 的載入與查詢（懶漢單例，2026-12-08）。
/// 來源：場景上的 <see cref="FamiliarTableProvider"/>.petCSV（主）→ 編輯器下直接讀 Assets/Data（後備，只在 Editor）。
/// </summary>
public class PetTable
{
    public const string FileName = "PetTable.csv";

    static PetTable _instance;
    public static PetTable Instance
    {
        get
        {
            if (_instance == null) { _instance = new PetTable(); _instance.Load(); }
            return _instance;
        }
    }

    /// <summary>進 Play 時丟掉單例（已關 Domain Reload；由 PlayModeStaticReset 呼叫）。</summary>
    public static void ResetForPlayMode() => _instance = null;

    static readonly string[] ScaleCols = { "", "ScaleWalk", "ScaleRun", "ScaleSitDown", "ScaleSitIdle", "ScaleLieDown", "ScaleSleep", "ScaleWakeUp" };

    readonly Dictionary<string, PetDef> _defs = new Dictionary<string, PetDef>();

    public bool TryGetDef(string key, out PetDef def)
        => _defs.TryGetValue((key ?? "").Trim().ToLowerInvariant(), out def);

    void Load()
    {
        var provider = Object.FindObjectOfType<FamiliarTableProvider>();
        string text = provider != null && provider.petCSV != null ? provider.petCSV.text : null;
#if UNITY_EDITOR
        if (text == null)
        {
            string p = System.IO.Path.Combine(Application.dataPath, "Data", FileName);
            if (System.IO.File.Exists(p))
            {
                Debug.LogWarning($"[PetTable] 場景上的 FamiliarTableProvider 沒拖 {FileName}，編輯器下改直接讀 Assets/Data/{FileName}。" +
                                 "打包前請在 GameManagers 的 FamiliarTableProvider 把 PetTable.csv 拖進 Pet CSV，否則 build 裡寵物不會出現。");
                text = System.IO.File.ReadAllText(p);
            }
        }
#endif
        if (text == null) { Debug.LogWarning("[PetTable] 讀不到 PetTable.csv，寵物整層不出現。"); return; }

        var t = CsvTable.Parse(text, "PetTable");
        foreach (var e in t.Errors) Debug.LogWarning("[PetTable] " + e);
        foreach (var r in t.Rows)
        {
            string key = r.Get("Key").Trim();
            if (key.Length == 0) continue;
            var d = new PetDef
            {
                Key = key,
                Folder = r.Get("Folder").Trim(),
                Size = r.GetFloat("Size", 0.24f),
                Fps = r.GetFloat("Fps", 12f),
                RunFps = r.GetFloat("RunFps", 16f),
                TransitionFps = r.GetFloat("TransitionFps", 15f),
                FollowDist = r.GetFloat("FollowDist", 0.55f),
                StartDist = r.GetFloat("StartDist", 0.9f),
                RunDist = r.GetFloat("RunDist", 1.6f),
                WalkSpeed = r.GetFloat("WalkSpeed", 0.5f),
                RunSpeed = r.GetFloat("RunSpeed", 2.8f),
                CatchUpMul = r.GetFloat("CatchUpMul", 1.15f),
                TeleportDist = r.GetFloat("TeleportDist", 10f),
                SitMin = r.GetFloat("SitMin", 3f),
                SitMax = r.GetFloat("SitMax", 6f),
                LieMin = r.GetFloat("LieMin", 8f),
                LieMax = r.GetFloat("LieMax", 14f),
                WakeLieFrame = Mathf.Max(0, r.GetInt("WakeLieFrame", 10) - 1),
                WakeUpFrame = Mathf.Max(0, r.GetInt("WakeUpFrame", 7) - 1),
                AppearTime = Mathf.Max(0.01f, r.GetFloat("AppearTime", 0.8f)),
                ShadowWidth = r.GetFloat("ShadowWidth", 0.85f),
            };
            for (int i = 1; i < ScaleCols.Length; i++)
            {
                float s = r.GetFloat(ScaleCols[i], 1f);
                d.ClipScale[i] = s > 0.01f ? s : 1f;
            }
            if (d.Size <= 0.001f) d.Size = 0.24f;
            if (d.Fps <= 0.1f) d.Fps = 12f;
            if (d.RunFps <= 0.1f) d.RunFps = d.Fps;
            if (d.TransitionFps <= 0.1f) d.TransitionFps = d.Fps;
            if (d.SitMax < d.SitMin) d.SitMax = d.SitMin;
            if (d.LieMax < d.LieMin) d.LieMax = d.LieMin;
            d.StartDist = Mathf.Max(d.StartDist, d.FollowDist + 0.05f);
            d.RunDist = Mathf.Max(d.RunDist, d.StartDist);
            _defs[key.ToLowerInvariant()] = d;
        }
        Debug.Log($"[PetTable] 載入 {_defs.Count} 種寵物。");
    }
}
