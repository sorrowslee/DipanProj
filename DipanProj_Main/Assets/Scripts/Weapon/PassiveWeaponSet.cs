using System.Collections.Generic;
using UnityEngine;
using Dipan.Inventory;

/// <summary>
/// **玩家身上的被動武器清單**（2026-10-01）。與 <see cref="PlayerAbilities"/> 對稱：
/// 那邊收集「修飾型能力」（珠子）、這邊收集「被動型武器」（裝備著就自己運作、沒有扳機的武器，如 Familiar 浮游）。
///
/// ── 來源（全部收、不互斥）──
///   ① **工坊模擬／劇情覆寫**的武器是被動型 ⇒ 算一把（工坊 Play 中才調得到浮游；夢境武器也能給被動）。
///      ⚠ 背包**武器欄**不算：被動武器不能當一般武器裝在武器欄（作者 2026-10-01 拍板）——
///      被動武器的道具列 `EquipSlot` 應該是護身符／戒指等、`WeaponID` 留空、靠 `PassiveWeaponIds` 掛載。
///      `PlayerController.OnInventoryChanged` 遇到 `WeaponID` 指到被動型武器會印警告並當成空手。
///   ② **被動武器效果**（2026-12-03「加裝技能」，正規的掛法）：GemTable 裡 <c>PassiveWeaponID</c> ＞ 0 的效果。
///      全身等級相加——裝備的內建效果＋鑲的珠子（<see cref="PlayerAbilities.Levels"/>）＋血統的 <c>Effects</c>——
///      **同一種效果只出一把**，總等級＝每次出手射幾道（lv1 一道、lv2 兩道…）。
///      例：護身符內建「應龍水珠 lv1」＋血統也自帶 lv1 ⇒ 一組水珠、每次射兩道（不是兩組）。（應龍血統的自帶 2026-12-28 已移除，目前沒有血統填被動武器。）
///   ③ 舊欄 <c>PassiveWeaponIds</c>（ItemTable 第 19 欄／BloodlineTable 第 27 欄）：還讀，但只為了相容——
///      每填一次就是獨立的一把、沒有等級。**新的被動武器一律走 ②**，這兩欄不要再填。
///
/// ── 每一把都過 <see cref="WeaponManager.AbilityResolver"/> ──
///   所以珠子是「全身」生效：戒指上的群環珠會讓每一把被動武器的本體都 +1（作者 2026-10-01 拍板：珠子影響全身，
///   血統給的被動也吃）。<see cref="PlayerAbilities"/> 已依模式過濾（Familiar 在 WeaponModeSpec 的矩陣裡）。
///
/// ── 重算時機 ──
///   由 <c>PlayerController</c> 每幀比對簽章（背包 LoadoutVersion ＋ 血統 Id ＋ 當前武器參照）決定，
///   變了才 <see cref="Rebuild"/>。刻意不在 BloodlineSystem／WeaponManager 各加事件——三個來源的變動路徑太多
///   （喝藥、夢境覆寫、讀檔、工坊每幀改值…），比對三個值最便宜也最不會漏。
///
/// ── 不驗證、不存檔 ──
///   清單完全由表推導，不進存檔。ID 找不到、或指到的武器不是被動型模式，在這裡印 Warning 並略過
///   （ItemDatabase／BloodlineTable 載入時只切字串，因為那時 WeaponTable 可能還沒載好）。
///
/// 見 readme/PASSIVE_WEAPON.md。
/// </summary>
public class PassiveWeaponSet
{
    /// <summary>一把被動武器與它的來源（來源字串只給除錯／tooltip 用）。</summary>
    public struct Entry
    {
        public string Source;      // 例：「武器欄」「護身符 應龍水珠」「血統 應龍」
        public int WeaponId;
        public WeaponData Weapon;  // 已過 AbilityResolver 的玩家專屬拷貝
    }

    readonly List<Entry> _entries = new List<Entry>();
    readonly List<WeaponData> _weapons = new List<WeaponData>();
    readonly HashSet<string> _warned = new HashSet<string>();

    public IReadOnlyList<Entry> Entries => _entries;
    /// <summary>只要武器資料的清單（給 <see cref="WeaponFamiliar"/> 用）。與 <see cref="Entries"/> 同序。</summary>
    public IReadOnlyList<WeaponData> Weapons => _weapons;
    public int Count => _entries.Count;

    // 上次重算時的簽章
    int _builtLoadoutVersion = int.MinValue;
    int _builtBloodlineId = int.MinValue;
    WeaponData _builtCurrent;

    /// <summary>三個來源有任何一個變了就回 true。便宜：三個比較。</summary>
    public bool NeedsRebuild(InventorySystem inv, int bloodlineId, WeaponData currentWeapon)
    {
        int lv = inv != null ? inv.LoadoutVersion : -1;
        return lv != _builtLoadoutVersion
            || bloodlineId != _builtBloodlineId
            || !ReferenceEquals(currentWeapon, _builtCurrent);
    }

    readonly Dictionary<int, int> _fxLevels = new Dictionary<int, int>();      // 被動武器效果：GemID → 全身＋血統的總等級
    readonly Dictionary<int, string> _fxSources = new Dictionary<int, string>();

    void AddFx(int gemId, int level, string source)
    {
        if (gemId <= 0 || level <= 0) return;
        _fxLevels.TryGetValue(gemId, out int n);
        _fxLevels[gemId] = n + level;
        _fxSources[gemId] = _fxSources.TryGetValue(gemId, out var s) ? s + "＋" + source : source;
    }

    /// <summary>重新收集。<paramref name="currentWeapon"/> 傳 <c>WeaponManager.GetCurrentWeapon()</c>（已解析過的那把）；
    /// <paramref name="abilities"/> 傳玩家的能力容器（全身效果等級從它拿，不含雙武器待命那把）。</summary>
    public void Rebuild(InventorySystem inv, int bloodlineId, WeaponData currentWeapon, WeaponManager wm, PlayerAbilities abilities = null)
    {
        _entries.Clear();
        _weapons.Clear();
        _builtLoadoutVersion = inv != null ? inv.LoadoutVersion : -1;
        _builtBloodlineId = bloodlineId;
        _builtCurrent = currentWeapon;
        if (wm == null) return;

        // ① 工坊模擬／劇情覆寫是被動型（已經過 AbilityResolver，直接用）。背包武器欄刻意不算（見檔頭）。
        if (IsPassive(currentWeapon) && (wm.SimulationOverride != null || wm.ScriptedOverrideId > 0))
            Push(wm.SimulationOverride != null ? "工坊模擬" : "劇情武器", currentWeapon.ID, currentWeapon);

        var def = Dipan.Gacha.BloodlineTable.Get(bloodlineId);

        // ② 被動武器效果：全身等級（裝備內建效果＋珠子）＋血統 Effects，同種效果相加 ⇒ 一把，等級＝每次射幾道
        var gems = ItemManager.Gems;
        if (gems == null || !gems.Loaded)
        {
            _builtLoadoutVersion = int.MinValue;   // 效果表還沒載入：這次先不算數，下一幀再重收集
        }
        else
        {
            _fxLevels.Clear(); _fxSources.Clear();
            if (abilities != null)
                foreach (var kv in abilities.Levels)
                {
                    var g = gems.Get(kv.Key);
                    if (g != null && g.IsPassiveWeapon) AddFx(kv.Key, kv.Value, "裝備");
                }
            if (def != null && !string.IsNullOrEmpty(def.Effects))
                foreach (var e in StatusSpec.ParseEffects(def.Effects, $"血統 {def.Id}「{def.DisplayName}」的 Effects", statusOnly: false))
                {
                    var g = gems.Get(e.Id);
                    if (g != null && g.IsPassiveWeapon) AddFx(e.Id, e.Level, $"血統 {def.DisplayName}");
                }
            foreach (var kv in _fxLevels)
            {
                var g = gems.Get(kv.Key);
                int lv = Mathf.Min(kv.Value, g.MaxLv);
                PushResolved($"{_fxSources[kv.Key]}：{g.Name} Lv{lv}", g.PassiveWeaponId, wm, lv - 1);
            }
        }

        // ③ 舊欄 PassiveWeaponIds（相容；新的被動武器不要再用）——裝備欄
        if (inv != null)
        {
            foreach (var kv in inv.EquippedItems())
            {
                var data = inv.GetData(kv.Value.ItemId);
                if (data == null || !data.HasPassiveWeapons) continue;
                string src = $"{SlotLabel(kv.Key)} {data.Name}";
                foreach (int id in data.PassiveWeaponIds) PushResolved(src, id, wm);
            }
        }

        // ③ 舊欄 PassiveWeaponIds（相容）——血統
        if (def != null && def.PassiveWeaponIds != null && def.PassiveWeaponIds.Length > 0)
        {
            string src = $"血統 {def.DisplayName}";
            foreach (int id in def.PassiveWeaponIds) PushResolved(src, id, wm);
        }
    }

    static bool IsPassive(WeaponData w)
        => w != null && w.Recipe != null && WeaponModeSpec.IsPassive(w.Recipe.Mode);

    /// <param name="extraLanes">每次出手多射幾道（被動武器效果的等級 − 1；舊欄來源＝0）。</param>
    void PushResolved(string source, int weaponId, WeaponManager wm, int extraLanes = 0)
    {
        string key = $"{source}:{weaponId}";
        if (!wm.All.TryGetValue(weaponId, out var baseWeapon) || baseWeapon == null)
        {
            // 自己印、只印一次：Rebuild 在工坊 Play 中改值時會每幀跑，走 GetWeapon 會把 Console 洗掉。
            if (_warned.Add(key))
                Debug.LogError($"[PassiveWeaponSet] {source} 的 PassiveWeaponIds 指到 WeaponTable 找不到的武器 ID {weaponId}，已略過。");
            return;
        }
        if (!IsPassive(baseWeapon))
        {
            if (_warned.Add(key))
                Debug.LogWarning($"[PassiveWeaponSet] {source} 的 PassiveWeaponIds 指到武器 {weaponId}「{baseWeapon.Name}」，" +
                                 $"但它是 {WeaponModeSpec.ModeLabel(baseWeapon.Recipe != null ? baseWeapon.Recipe.Mode : WeaponMode.Normal)} 模式、不是被動型，已略過。" +
                                 "只有被動型模式（目前：Familiar 浮游）才能掛在裝備或血統上。");
            return;
        }
        var resolver = WeaponManager.AbilityResolver;
        var w = resolver != null ? resolver(baseWeapon) : baseWeapon;
        w = PlayerAbilities.AddParallelLanes(w, baseWeapon, extraLanes);
        Push(source, weaponId, w);
    }

    void Push(string source, int id, WeaponData w)
    {
        _entries.Add(new Entry { Source = source, WeaponId = id, Weapon = w });
        _weapons.Add(w);
    }

    static string SlotLabel(EquipSlot s)
    {
        switch (s)
        {
            case EquipSlot.Weapon: return "武器";
            case EquipSlot.Chest:  return "胸甲";
            case EquipSlot.Boots:  return "鞋子";
            case EquipSlot.Gloves: return "手套";
            case EquipSlot.Amulet: return "護身符";
            case EquipSlot.Ring:   return "戒指";
            default: return s.ToString();
        }
    }

    /// <summary>除錯用：列出每一把與來源。</summary>
    public string Describe()
    {
        if (_entries.Count == 0) return "（沒有被動武器）";
        var sb = new System.Text.StringBuilder();
        foreach (var e in _entries)
            sb.Append(e.Source).Append(" → ").Append(e.WeaponId).Append(' ').Append(e.Weapon != null ? e.Weapon.Name : "?").Append('\n');
        return sb.ToString().TrimEnd('\n');
    }
}
