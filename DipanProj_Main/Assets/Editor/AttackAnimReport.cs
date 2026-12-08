using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using Dipan.Data;

/// <summary>
/// 攻擊動畫報告（2026-12-07 改成出手幀制）：每個血統的 attack 總張數、出手幀（表B <c>AttackReleaseFrame</c>）、
/// 以及 walk／attack 相對 idle 的「尺度縮放」。印到 Console。
/// 換了序列圖、砍了圖之後掃一眼：
///  ‧ 出手幀**未填**（＝1，按下立刻發射）的會標出來——作者定「每個血統都要填」；
///  ‧ 出手幀**超過總張數**（砍圖後忘了改）會標出來——執行期會被夾到最後一張；
///  ‧ 尺度縮放離 1 很遠＝那組圖大小抓歪了（砍圖也會改變 attack 的中位數尺度，見 PROBLEMS G29）。
/// 規則見 readme/ACTORS_AND_COMBAT.md〈攻擊動畫怎麼播〉、readme/BLOODLINE.md §2〈AttackReleaseFrame〉。
/// </summary>
public static class AttackAnimReport
{
    const string TablePath = "Assets/Data/BloodlineTable.csv";

    [MenuItem("Project Tools/角色/攻擊動畫幀數報告", false, 60)]
    static void Report()
    {
        try
        {
            PlayerSpriteLibrary.ResetForPlayMode();   // 丟掉舊快取，重新掃（換圖後才會反映）
            var lib = PlayerSpriteLibrary.Instance;
            var table = ReadReleaseFrames(out string tableError);

            var sb = new StringBuilder();
            sb.AppendLine("[攻擊動畫幀數報告] 出手幀＝表B AttackReleaseFrame（1 起算的第幾張；留空＝1＝按下立刻發射）。攻擊一律播到最後一張。");
            if (tableError != null) sb.AppendLine("  ⚠ " + tableError);
            int n = 0, unset = 0, over = 0;
            foreach (var bl in lib.BloodlinesWith("attack").OrderBy(x => x))
            {
                int total = lib.GetActionFrameCount(bl, "attack");
                string rel;
                if (table.TryGetValue(bl, out var e))
                {
                    if (e.raw.Length == 0) { rel = "未填＝1"; unset++; }
                    else if (!int.TryParse(e.raw, out int f) || f < 1) rel = $"格式錯「{e.raw}」（當 1）";
                    else if (total > 0 && f > total) { rel = $"{f} ⚠ 超過總張數，會被夾到 {total}"; over++; }
                    else rel = f.ToString();
                    rel += $"　（{e.name}）";
                }
                else rel = "表B 沒有這個外型資料夾（＝1）";
                sb.AppendLine($"  {bl,-28} 總張數 {total,3}　出手幀 {rel}");
                sb.AppendLine($"  {string.Empty,-28} 尺度縮放（相對 idle）：walk ×{ScaleText(lib, bl, "walk")}　attack ×{ScaleText(lib, bl, "attack")}　{SizeText(lib, bl)}");
                n++;
            }
            if (n == 0) sb.AppendLine("  （沒有任何血統有 attack 圖）");
            else sb.AppendLine($"  共 {n} 組；出手幀未填 {unset} 組、超過總張數 {over} 組。");
            Debug.Log(sb.ToString());
        }
        catch (System.Exception ex)
        {
            Debug.LogError("[攻擊動畫幀數報告] 失敗：" + ex.Message + "\n" + ex.StackTrace);
        }
    }

    struct Entry { public string name, raw; }

    /// <summary>讀表B：外型資料夾（小寫）→ 出手幀原字串。編輯器不經過 GachaTableProvider，直接讀檔、依表頭找欄。</summary>
    static Dictionary<string, Entry> ReadReleaseFrames(out string error)
    {
        error = null;
        var map = new Dictionary<string, Entry>();
        if (!File.Exists(TablePath)) { error = $"找不到 {TablePath}"; return map; }
        var lines = File.ReadAllLines(TablePath);
        if (lines.Length == 0) { error = $"{TablePath} 是空的"; return map; }
        var head = CsvUtil.SplitLine(lines[0].TrimStart('﻿'));
        int iFolder = System.Array.IndexOf(head, "SpriteFolder"), iName = System.Array.IndexOf(head, "DisplayName"),
            iRel = System.Array.IndexOf(head, "AttackReleaseFrame");
        if (iFolder < 0 || iRel < 0) { error = "表B 表頭找不到 SpriteFolder／AttackReleaseFrame 欄"; return map; }
        for (int i = 1; i < lines.Length; i++)
        {
            string line = lines[i].TrimEnd('\r').Trim();
            if (line.Length == 0 || line.StartsWith("#")) continue;
            var v = CsvUtil.SplitLine(line);
            string folder = CsvUtil.Field(v, iFolder).Trim();
            if (folder.Length == 0) continue;
            map[folder.ToLowerInvariant()] = new Entry { name = CsvUtil.Field(v, iName), raw = CsvUtil.Field(v, iRel).Trim() };
        }
        return map;
    }

    // 該動作進遊戲會被乘上的縮放倍率（= idle 尺度 ÷ 該動作尺度），與 PlayerAnimator.StateTile 同一條公式（未含表B AttackScale）。
    static string ScaleText(PlayerSpriteLibrary lib, string bl, string state)
    {
        var idle = lib.GetActionSize(bl, "idle");
        var act = lib.GetActionSize(bl, state);
        if (!idle.ok || !act.ok || idle.Scale <= 0f || act.Scale <= 0f) return "  —  ";
        return (idle.Scale / act.Scale).ToString("0.000");
    }

    // 原始量測值（中位可見高 / 中位√面積，像素），方便看是「高度」還是「體積」抓歪了。
    static string SizeText(PlayerSpriteLibrary lib, string bl)
    {
        string One(string st)
        {
            var a = lib.GetActionSize(bl, st);
            return a.ok ? $"{st} 高 {a.medianHeightPx:0}px/√面積 {a.medianSqrtAreaPx:0}px" : $"{st} —";
        }
        return $"（{One("idle")}；{One("walk")}；{One("attack")}）";
    }
}
