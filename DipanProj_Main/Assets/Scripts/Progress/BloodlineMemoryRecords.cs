using System;
using System.Collections.Generic;
using UnityEngine;
using Dipan.Save;

namespace Dipan.Progress
{
    /// <summary>
    /// 帳號層的「燃燈記憶」紀錄檔（<c>saves/memory.json</c>）。
    /// 跟 <c>profiles.json</c> 並列、**不屬於任何角色**：刪角色、輪迴都不清（作者 2026-12-16：紀錄跟帳號走，像成就）。
    /// 見 readme/BURNING_LAMP_MEMORY.md〈紀錄〉、readme/SAVE_SYSTEM.md §15.7。
    /// </summary>
    public class MemoryRecordDTO
    {
        public int schemaVersion = 1;

        /// <summary>
        /// 曾經「喝藥變身」成為過的血統（key＝表B 的血統 Id）。
        /// 只認真的喝藥（<c>BloodlineSystem.TryDrink</c> 成功），作弊面板變身、新手夢境的覆寫都不算。
        /// </summary>
        public Dictionary<int, BloodlineSeenDTO> bloodlines = new Dictionary<int, BloodlineSeenDTO>();

        /// <summary>首次建檔時是否已經從既有角色補過紀錄（舊存檔升上來只補一次）。</summary>
        public bool seededFromCharacters;
    }

    /// <summary>某個血統第一次被變身成功的紀錄。存得夠細，之後成就系統上線可以直接掃。</summary>
    public class BloodlineSeenDTO
    {
        public string utc;           // 第一次變身的時間（UTC，ISO 8601）
        public string characterId;   // 哪個角色第一次變成它
        public int gen;              // 那時是第幾世；補紀錄（seed）時為 0＝不明
    }

    /// <summary>
    /// 燃燈記憶的紀錄查詢／寫入入口。其他系統一律透過這裡讀，不直接碰檔案（之後改存法只改一處）。
    /// <list type="bullet">
    /// <item><see cref="HasBloodline"/>：這個血統（某系列的某一階）玩家喝藥變身過沒。</item>
    /// <item><see cref="RecordBloodline"/>：喝藥變身成功時由 <c>BloodlineSystem.TryDrink</c> 呼叫；第一次才寫檔、發 <see cref="OnBloodlineRecorded"/>。</item>
    /// </list>
    /// 讀檔是懶載入：第一次查詢時才讀 <c>memory.json</c>；沒有檔案時從既有角色的「本世血統」補一次（見 <see cref="SeedFromCharacters"/>）。
    /// </summary>
    public static class BloodlineMemoryRecords
    {
        const string Salt = "memory";

        static MemoryRecordDTO _data;

        /// <summary>第一次記到某個血統時發出（參數＝血統 Id）。燃燈記憶面板開著時用它即時刷新。</summary>
        public static event Action<int> OnBloodlineRecorded;

        public static void ResetForPlayMode()
        {
            _data = null;
            OnBloodlineRecorded = null;
        }

        /// <summary>這個血統（表B Id）是否曾經喝藥變身成為過。人類（Id 1）與 0 一律 false。</summary>
        public static bool HasBloodline(int bloodlineId)
        {
            if (bloodlineId <= 1) return false;
            var d = Data;
            return d.bloodlines != null && d.bloodlines.ContainsKey(bloodlineId);
        }

        /// <summary>取某個血統的紀錄；沒有回 null。</summary>
        public static BloodlineSeenDTO GetBloodline(int bloodlineId)
        {
            var d = Data;
            return d.bloodlines != null && d.bloodlines.TryGetValue(bloodlineId, out var r) ? r : null;
        }

        /// <summary>
        /// 記下「變身成為了這個血統」。已經記過就什麼都不做（回 false）；第一次記到會立刻存檔並發事件（回 true）。
        /// </summary>
        public static bool RecordBloodline(int bloodlineId)
        {
            if (bloodlineId <= 1) return false;
            var d = Data;
            if (d.bloodlines.ContainsKey(bloodlineId)) return false;

            var sm = SaveManager.Instance;
            d.bloodlines[bloodlineId] = new BloodlineSeenDTO
            {
                utc = DateTime.UtcNow.ToString("o"),
                characterId = sm != null ? sm.CurrentCharacterId : null,
                gen = sm != null ? sm.Cycle : 0,
            };
            Save();
            Debug.Log($"[BloodlineMemoryRecords] 燃燈記憶：首次記錄血統 id {bloodlineId}。");
            try { OnBloodlineRecorded?.Invoke(bloodlineId); }
            catch (Exception e) { Debug.LogException(e); }
            return true;
        }

        // ───────────────────────── 讀寫 ─────────────────────────

        static MemoryRecordDTO Data
        {
            get
            {
                if (_data != null) return _data;
                if (SaveSystem.TryReadObject(SavePaths.MemoryPath, Salt, out MemoryRecordDTO d, out var status))
                {
                    if (status == LoadStatus.RecoveredFromBackup)
                        Debug.LogWarning("[BloodlineMemoryRecords] memory.json 主檔損毀，已從備份還原。");
                    _data = d;
                }
                else
                {
                    if (status == LoadStatus.Corrupt)
                        Debug.LogError("[BloodlineMemoryRecords] memory.json 損毀且無法從備份還原，重建空紀錄（舊紀錄會從角色存檔補回本世血統）。");
                    _data = new MemoryRecordDTO();
                }
                if (_data.bloodlines == null) _data.bloodlines = new Dictionary<int, BloodlineSeenDTO>();
                if (!_data.seededFromCharacters) SeedFromCharacters(_data);
                return _data;
            }
        }

        static void Save()
        {
            if (_data == null) return;
            SavePaths.EnsureRoot();
            SaveSystem.WriteObject(SavePaths.MemoryPath, _data, Salt);
        }

        /// <summary>
        /// 這個功能上線前就存在的角色：把每個角色「本世血統」補進紀錄（只做一次）。
        /// 只補本世那一階——之前經過哪些階已經查不到，寧可少記也不亂記。
        /// </summary>
        static void SeedFromCharacters(MemoryRecordDTO d)
        {
            int added = 0;
            try
            {
                var roster = SaveSystem.LoadRoster();
                if (roster?.characters != null)
                {
                    foreach (var p in roster.characters)
                    {
                        if (p == null || string.IsNullOrEmpty(p.characterId)) continue;
                        if (!SaveSystem.LoadCharacter(p.characterId, out var save, out _)) continue;
                        var flags = save?.progress?.flags;
                        if (flags == null) continue;
                        if (!flags.TryGetValue(Dipan.Gacha.GachaConstants.BloodlineFlagKey, out var v)) continue;
                        if (!int.TryParse(v, out int id) || id <= 1) continue;
                        if (d.bloodlines.ContainsKey(id)) continue;
                        d.bloodlines[id] = new BloodlineSeenDTO
                        {
                            utc = DateTime.UtcNow.ToString("o"),
                            characterId = p.characterId,
                            gen = 0,
                        };
                        added++;
                    }
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[BloodlineMemoryRecords] 從角色存檔補紀錄失敗（不影響遊戲）：{e.Message}");
            }
            d.seededFromCharacters = true;
            _data = d;
            Save();
            if (added > 0) Debug.Log($"[BloodlineMemoryRecords] 從既有角色補了 {added} 筆血統紀錄。");
        }
    }
}
