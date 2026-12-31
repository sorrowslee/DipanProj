using System;
using System.Collections.Generic;

/// <summary>
/// 武器的「發射模式」。RecipeTable 的 <c>Mode</c> 欄一列只能填一種——互斥由這個 enum 保證，
/// 不再靠 10 個 <c>IsXxx</c> 旗標與 if/else 順序。留空＝<see cref="Normal"/>。
/// 每種模式吃哪些欄位、哪些欄位必填、欄位在該模式叫什麼名字，全部寫在 <see cref="WeaponModeSpec"/>。
/// </summary>
public enum WeaponMode
{
    /// <summary>一般子彈：會飛、會撞、吃穿透／反彈／追蹤／分裂全套。</summary>
    Normal = 0,
    /// <summary>環繞：一組子彈繞著玩家轉（護盾）。</summary>
    Orbital,
    /// <summary>拋物線：丟炸彈，飛行中不撞任何東西，落地才炸／放地面特效。</summary>
    Parabolic,
    /// <summary>雷射：按住時維持光束（持續型）。</summary>
    Laser,
    /// <summary>佛光：按住時在玩家身上維持一圈跟著走的 AOE（持續型）。</summary>
    Aura,
    /// <summary>連鎖閃電：打中第一隻後逐跳。</summary>
    Chain,
    /// <summary>落雷：從畫面上緣劈到滑鼠點，落地圓形 AOE。</summary>
    SkyStrike,
    /// <summary>召喚：施放時在身邊生怪。</summary>
    Summon,
    /// <summary>定點法陣：在滑鼠位置放一個地面特效。</summary>
    GroundCast,
    /// <summary>近身扇形：以自己為圓心掃一個扇形。</summary>
    Melee,
    /// <summary>突進斬：往瞄準方向衝一段，掃過的都受傷。</summary>
    Dash,
    /// <summary>骨牢：隨機挑場上的怪困住一段時間，時間到牢籠崩裂、對牠結算一次大傷害。</summary>
    Cage,
    /// <summary>迴旋：丟出去飛 Range 後折返追向玩家；穿牆、無限穿怪、每趟都能再打同一隻；次數用完回到手上才消失。</summary>
    Boomerang,
    /// <summary>浮游：裝備就常駐，本體繞著玩家轉，射程內有怪就各自從本體射子彈（不用按攻擊鍵）。</summary>
    Familiar,
    /// <summary>掃射（巨神兵式）：頭頂上方一道光束先連到腳底，再沿地面掃向滑鼠；掃過的線上每隔一段排程爆炸，光束本身不傷人。</summary>
    Sweep,
    /// <summary>頭頂投彈（饕餮印，2026-11-12）：範圍內每個目標頭上冒出一個投彈者，吐出炸彈追著目標掉下去爆炸。</summary>
    Overhead,
    /// <summary>靈獸（2026-11-19）：放出一隻在畫面裡亂游的長條靈獸（電龍、火虎、冰鳳…），不碰牆；整條身體碰到的怪都受傷，有追蹤就去追怪。</summary>
    Spirit,
    /// <summary>雨雲（2026-12-28 應龍專武「應龍淚」）：在滑鼠處上方聚一片烏雲下雨 LifeTime 秒，雨區內的敵人每 DotInterval 秒受傷一次；平常停在原地，有追蹤才會飄去追怪。</summary>
    RainCloud,
}

/// <summary>欄位值的型別（給載入檢查與未來「武器效果模擬」面板產輸入框用）。</summary>
public enum FieldKind { Int, Float, Bool, Percent, Enum, Text, IntList }

/// <summary>欄位住在哪張表。</summary>
public enum FieldTable { Recipe, Weapon }

/// <summary>一個 CSV 欄位的規格：名字、型別、預設、範圍、分組、說明。</summary>
public sealed class FieldSpec
{
    public string Name;          // CSV 表頭的欄名（括號前）
    public FieldTable Table;
    public FieldKind Kind;
    public string Group;         // 表頭分組（給文件／面板分區用）
    public string Label;         // 通用中文顯示名（模式可覆寫，見 ModeSpec.Label）
    public string Default = "";  // 留空時的預設值（字串形式；空字串＝沒有預設）
    public float Min = float.NegativeInfinity;
    public float Max = float.PositiveInfinity;
    public string[] Options;     // Enum 型別的可選值
    public string Help = "";     // 一句說明
    /// <summary>所有模式都吃的欄（ID/Name/Mode/RecipeID…）：不做「無效卻有填」檢查。</summary>
    public bool Universal;
}

/// <summary>一種發射模式的規格：吃哪些欄、哪些必填、欄位在此模式的顯示名。</summary>
public sealed class ModeSpec
{
    public WeaponMode Mode;
    public string Label;        // 中文名
    public string Help;         // 一句說明
    /// <summary>持續型（按住生效、放開結束）：Laser / Aura。這類沒有發射間隔、不吃集氣。</summary>
    public bool Continuous;
    /// <summary>會發射「會飛的一般子彈」（可當 SubWeaponOnHit 的子武器）。</summary>
    public bool SpawnsBullets;
    /// <summary>
    /// **被動型**（2026-10-01）：裝備著就自己運作、沒有扳機、不佔「當前武器」——所以可以跟主武器並存，
    /// 也可以被任何來源掛載（ItemTable／BloodlineTable 的 <c>PassiveWeaponIds</c>，見 readme/PASSIVE_WEAPON.md）。
    /// 目前只有 Familiar。之後新增一種「裝備就自動發生」的模式，在 <see cref="WeaponModeSpec.BuildModes"/> 把它打開就能掛載。
    /// </summary>
    public bool Passive;

    internal readonly HashSet<string> Effective = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    internal readonly HashSet<string> Required = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    internal readonly Dictionary<string, string> Labels = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

    internal ModeSpec Eff(params string[] fields) { foreach (var f in fields) Effective.Add(f); return this; }
    internal ModeSpec Req(params string[] fields) { foreach (var f in fields) { Required.Add(f); Effective.Add(f); } return this; }
    internal ModeSpec Lbl(string field, string label) { Labels[field] = label; return this; }
    internal ModeSpec AsPassive() { Passive = true; return this; }
}

/// <summary>
/// **模式 × 欄位規格表——單一真相。** 三個地方共用，不要各寫各的：
/// <list type="number">
/// <item><b>載入檢查</b>（<c>RecipeManager</c>）：該模式無效的欄位有值 → Warning；必填欄缺 → Error。</item>
/// <item><b>能力珠有效性</b>（<c>PlayerAbilities</c>／鍛造介面）：珠子改的欄位對「目前裝備的武器」的模式無效 → 提示不擋、不套用。</item>
/// <item><b>武器效果模擬系統</b>（之後做）：選了 Mode 之後要顯示哪些欄、每欄叫什麼、型別／預設／範圍，全從這裡拿。</item>
/// </list>
/// 加新模式或新欄位：只改這個檔（<see cref="BuildFields"/> 加欄、<see cref="BuildModes"/> 加模式），
/// 檢查、珠子、面板就都跟上了。見 readme/RECIPE_DESCRIBE.md。
/// </summary>
public static class WeaponModeSpec
{
    // ─────────────────────────── 欄位 ───────────────────────────

    // ⚠ 這幾個共用欄組一定要宣告在 _fields/_modes 之前——C# 靜態欄位依宣告順序初始化，
    //   放在後面的話 BuildModes() 跑的時候它們還是 null（單元測試抓到過）。
    // 共用欄組，避免每個模式重抄一遍
    static readonly string[] BulletVisual = { "WeaponSpritePath", "SpriteAngleOffset", "FlipYWhenLeft", "HitEffectAlignBullet", "WeaponAniPath", "WeaponAniNumber", "AnimFPS", "BulletScale", "FlameStyleID" };
    static readonly string[] BeamVisual = { "BeamFxID", "BeamWidth" };
    static readonly string[] Charge = { "ChargeMode", "ChargeTimeReduction" };
    static readonly string[] Multi = { "SplitLv", "SpreadSpacing", "SpreadMaxAngle" };
    static readonly string[] Burst = { "BurstLv", "BurstInterval" };
    static readonly string[] Parallel = { "ParallelLv", "ParallelSpacing", "ParallelMaxWidth" };

    static readonly List<FieldSpec> _fields = BuildFields();
    static readonly Dictionary<string, FieldSpec> _fieldByName = IndexFields(_fields);
    static readonly Dictionary<WeaponMode, ModeSpec> _modes = BuildModes();

    /// <summary>所有欄位（RecipeTable 在前、WeaponTable 在後，依表頭順序）。</summary>
    public static IReadOnlyList<FieldSpec> AllFields => _fields;

    public static IEnumerable<FieldSpec> FieldsOf(FieldTable table)
    {
        foreach (var f in _fields) if (f.Table == table) yield return f;
    }

    /// <summary>RecipeTable 表頭應有的欄名（依順序）。</summary>
    public static List<string> ColumnNames(FieldTable table)
    {
        var list = new List<string>();
        foreach (var f in _fields) if (f.Table == table) list.Add(f.Name);
        return list;
    }

    public static FieldSpec GetField(string name)
        => (!string.IsNullOrEmpty(name) && _fieldByName.TryGetValue(name, out var f)) ? f : null;

    // ─────────────────────────── 模式 ───────────────────────────

    public static IEnumerable<ModeSpec> AllModes => _modes.Values;

    public static ModeSpec Get(WeaponMode mode)
        => _modes.TryGetValue(mode, out var m) ? m : _modes[WeaponMode.Normal];

    public static string ModeLabel(WeaponMode mode) => Get(mode).Label;

    /// <summary>解析 CSV 的 Mode 欄：不分大小寫；空白＝Normal；認不得回 false（呼叫端印錯誤）。</summary>
    public static bool TryParseMode(string s, out WeaponMode mode)
    {
        mode = WeaponMode.Normal;
        if (string.IsNullOrWhiteSpace(s)) return true;
        s = s.Trim();
        foreach (WeaponMode m in Enum.GetValues(typeof(WeaponMode)))
        {
            if (string.Equals(m.ToString(), s, StringComparison.OrdinalIgnoreCase)) { mode = m; return true; }
        }
        // 也接受中文名
        foreach (var kv in _modes)
        {
            if (kv.Value.Label == s) { mode = kv.Key; return true; }
        }
        return false;
    }

    /// <summary>這個欄位對這個模式有沒有作用。通用欄（ID/Name/Mode…）一律 true；不認得的欄名回 false。</summary>
    /// <summary>這個模式是不是被動型（可被 PassiveWeaponIds 掛載、不佔當前武器）。見 <see cref="ModeSpec.Passive"/>。</summary>
    public static bool IsPassive(WeaponMode mode) => _modes.TryGetValue(mode, out var m) && m.Passive;

    public static bool IsEffective(WeaponMode mode, string field)
    {
        if (string.IsNullOrEmpty(field)) return false;
        var f = GetField(field);
        if (f != null && f.Universal) return true;
        return Get(mode).Effective.Contains(field);
    }

    /// <summary>這個模式下這個欄位是不是本體必填（例：Aura 的 GroundEffectID）。</summary>
    public static bool IsRequired(WeaponMode mode, string field)
        => !string.IsNullOrEmpty(field) && Get(mode).Required.Contains(field);

    /// <summary>欄位在該模式下的顯示名（模式有覆寫就用覆寫，否則用欄位通用名，再不然用欄名本身）。</summary>
    public static string Label(WeaponMode mode, string field)
    {
        if (string.IsNullOrEmpty(field)) return "";
        if (Get(mode).Labels.TryGetValue(field, out var l)) return l;
        var f = GetField(field);
        return (f != null && !string.IsNullOrEmpty(f.Label)) ? f.Label : field;
    }

    /// <summary>該模式吃的欄位（依表頭順序；含通用欄）。給文件產生器與模擬面板用。</summary>
    public static List<FieldSpec> EffectiveFields(WeaponMode mode, FieldTable? table = null)
    {
        var list = new List<FieldSpec>();
        foreach (var f in _fields)
        {
            if (table.HasValue && f.Table != table.Value) continue;
            if (f.Universal || Get(mode).Effective.Contains(f.Name)) list.Add(f);
        }
        return list;
    }

    // ─────────────────────────── 定義 ───────────────────────────

    static FieldSpec F(FieldTable t, string name, FieldKind kind, string group, string label, string def = "",
                       float min = float.NegativeInfinity, float max = float.PositiveInfinity, string help = "", string[] options = null, bool universal = false)
        => new FieldSpec { Table = t, Name = name, Kind = kind, Group = group, Label = label, Default = def, Min = min, Max = max, Help = help, Options = options, Universal = universal };

    static List<FieldSpec> BuildFields()
    {
        const FieldTable R = FieldTable.Recipe, W = FieldTable.Weapon;
        var L = new List<FieldSpec>
        {
            // ── RecipeTable：通用 ──
            F(R, "ID",           FieldKind.Int,   "通用", "配方 ID", "", 1, 99999, "武器表用 RecipeID 引用；不可重複", universal: true),
            F(R, "Name",         FieldKind.Text,  "通用", "配方名稱", "", help: "只給人看，程式不讀", universal: true),
            F(R, "Mode",         FieldKind.Enum,  "通用", "發射模式", "Normal", help: "一列只能一種；留空＝Normal", options: Enum.GetNames(typeof(WeaponMode)), universal: true),
            F(R, "FireInterval", FieldKind.Float, "通用", "發射間隔（秒）", "0.3", 0.02f, 60f, "越小射越快；Laser/Aura 無效（按住就在）"),

            // ── 子彈本體（Normal / Orbital；Parabolic 只吃 RotationSpeed）──
            F(R, "Speed",         FieldKind.Float, "子彈本體", "飛行速度", "15", 0.05f, 500f, "每秒世界單位；Orbital＝繞圈的切線速度"),
            F(R, "Radius",        FieldKind.Float, "子彈本體", "碰撞半徑", "0.1", 0.01f, 5f, "越大越容易打中；Laser 改用武器表 BeamWidth"),
            F(R, "LifeTime",      FieldKind.Float, "子彈本體", "存活秒數", "3", -1f, 600f, "-1＝不因時間消失；Orbital＝整組到期時間"),
            F(R, "RotationSpeed", FieldKind.Float, "子彈本體", "自轉速度（度/秒）", "0", -3600f, 3600f, "純視覺"),
            F(R, "PierceLv",      FieldKind.Int,   "子彈本體", "穿透等級", "0", 0, 50, "0＝碰到就停；lv n＝穿 n 隻（換算看 GemTable 穿透，見 readme/EQUIPMENT.md）"),
            F(R, "BlockedByEnvironment", FieldKind.Bool, "子彈本體", "被地形擋", "1", help: "0＝穿過牆（需 PierceLv>0）"),

            // ── 多發 ──
            F(R, "SplitLv",        FieldKind.Int,   "多發", "分裂等級", "0", 0, 50, "0＝不分；lv n＝多 n 顆（一發 1＋n 顆／道；換算看 GemTable 分裂）"),
            F(R, "SpreadSpacing",  FieldKind.Float, "多發", "分裂間距（度）", "15", 0f, 360f, "相鄰兩顆的角度；總角度＝間距×（顆數－1），超過扇形上限就壓縮間距"),
            F(R, "SpreadMaxAngle", FieldKind.Float, "多發", "扇形上限（度）", "90", 0f, 360f, "總角度最多幾度（廣角珠加這個）；到 360 時平均分一整圈、首尾不重疊"),
            F(R, "SplitTiming", FieldKind.Enum,  "多發", "分裂時機", "OnSpawn", help: "留空＝OnSpawn（發射時就分）；OnHit＝打中才分；OnDeath＝飛到底才分", options: new[] { "OnSpawn", "OnHit", "OnDeath" }),
            F(R, "SubRecipeID", FieldKind.Int,   "多發", "分裂子彈配方 ID", "", 0, 99999, "留空＝繼承自身；SkyStrike＝落點接連鎖的配方"),

            // ── 反彈 ──
            F(R, "BounceTarget", FieldKind.Enum, "反彈", "反彈對象", "None", help: "None／Environment（牆）／Enemy（怪）／All（牆與怪都彈，2026-12-16）", options: new[] { "None", "Environment", "Enemy", "All" }),
            F(R, "BounceLv",     FieldKind.Int,  "反彈", "反彈等級", "0", 0, 50, "lv n＝反彈 n 次；有填但反彈對象留空＝對牆（換算看 GemTable 反彈）"),
            F(R, "BounceAccel",  FieldKind.Float, "反彈", "反彈加速倍率", "1", 0.5f, 2f, "只有 Normal：每反彈一次速度乘這個（1.08＝越撞越快），最快到出生速度的 2 倍；1＝不變（2026-12-16 太歲彈）"),
            F(R, "RehitInterval", FieldKind.Float, "反彈", "同目標再次受傷間隔（秒）", "0", 0f, 10f, "只有 Normal：同一隻怪隔多久可以再被這顆子彈打一次；0＝一輩子只打一次（舊行為）。反彈＋追蹤的子彈會一直回頭撞同一隻，填 0.3 左右（2026-12-16 太歲彈）"),

            // ── 追蹤 ──
            F(R, "HomingLv",        FieldKind.Int,   "追蹤", "追蹤等級", "0", 0, 50, "0＝不追蹤；lv1＝每秒轉 60°，每級 +30°（lv5≈180；換算看 GemTable 追蹤）"),
            F(R, "HomingRadius",    FieldKind.Float, "追蹤", "追蹤索敵半徑", "50", 0.5f, 50f, "只追這個半徑內的怪；50＝全場鎖最近（舊行為）；小於 50 時每顆在最近 3 隻裡隨機挑一隻，一群子彈會分散咬不同的怪"),
            F(R, "WanderAngle",     FieldKind.Float, "追蹤", "飄移幅度（度）", "0", 0f, 90f, "每顆子彈左右蛇行擺盪的角度（各自隨機相位）；0＝直飛。冤魂、螢火這類「飄」的子彈用"),

            // ── 射程／範圍（語意一致的共用欄）──
            F(R, "Range",      FieldKind.Float, "射程範圍", "射程", "", -1f, 200f, "Laser 光束長度（-1＝無限）／Chain 首段射程／GroundCast 施放距離／Boomerang 每趟往外飛多遠（空=5）／Familiar 索敵半徑（空=8）／Sweep 掃描長度（空=12、-1＝只到滑鼠）／Overhead 索敵半徑（空=6）／Summon 滑鼠召喚最遠距離（空=8）"),
            F(R, "AreaRadius", FieldKind.Float, "射程範圍", "範圍半徑", "", 0f, 50f, "Parabolic 落地爆炸／SkyStrike 落雷 AOE／Melee 扇形半徑／Normal 結束爆炸（撞停或時間到在原地炸；0＝不炸）"),
            F(R, "BlastDamageMul", FieldKind.Float, "射程範圍", "結束爆炸傷害倍率", "1", 0f, 50f, "只有 Normal：結束爆炸的傷害＝武器 Damage × 這個（碰撞那一下照常是 Damage）。要先填 AreaRadius 才會炸（2026-12-16 太歲彈）"),

            // ── 命中附加 ──
            F(R, "GroundEffectID",        FieldKind.Int,  "命中附加", "地面特效 ID", "0", 0, 99999, "命中／落地時放一個 GroundEffect；Aura／GroundCast 則是本體必填"),
            F(R, "GroundEffectHitTarget", FieldKind.Enum, "命中附加", "地面特效觸發對象", "Enemy", help: "Enemy／Environment／Any／Ground（Parabolic 落地）", options: new[] { "Enemy", "Environment", "Any", "Ground" }),
            F(R, "TrailStep",             FieldKind.Float,"命中附加", "軌跡點間距", "0", 0f, 20f, ">0 時每飛這麼遠沿路種一次：武器表 TrailEffectID 的特效、TrailSpikeID 的地刺（從地底刺出）、TrailBurstID 的 shader 爆炸／塵土"),
            F(R, "SubWeaponOnHit",        FieldKind.Int,  "命中附加", "命中迸發子武器 ID", "0", 0, 99999, "武器表 ID；打中時在命中點射出那把武器"),
            F(R, "SubWeaponHitTarget",    FieldKind.Enum, "命中附加", "迸發觸發對象", "Enemy", help: "Enemy／Environment／All", options: new[] { "Enemy", "Environment", "All" }),

            // ── 環繞 ──
            F(R, "OrbitalRadius", FieldKind.Float, "環繞", "環繞半徑", "2", 0.1f, 20f, "Orbital／Familiar 共用（Familiar 會再乘血統體型）"),
            F(R, "OrbitalCount",  FieldKind.Int,   "環繞", "環繞數量", "3", 1, 64, "Orbital＝幾顆子彈；Familiar＝幾個本體（群環珠改這欄）"),

            // ── 拋物線 ──
            F(R, "FlightTime",           FieldKind.Float, "拋物線", "飛行秒數", "1", 0.05f, 30f, "不論遠近都飛這麼久才落地（原本借用 Speed 欄）"),
            F(R, "ArcHeight",            FieldKind.Float, "拋物線", "弧頂高度", "2", 0f, 50f, "視覺假高度（世界單位）"),
            F(R, "LaunchSource",         FieldKind.Enum,  "拋物線", "發射來源", "Player", help: "Player／Offscreen（從畫面外隨機一邊飛進來）／OffscreenEachSide（上下左右四邊各丟一份：每邊顆數＝一發幾顆，總共 ×4）", options: new[] { "Player", "Offscreen", "OffscreenEachSide" }),
            F(R, "LandingScatterRadius", FieldKind.Float, "拋物線", "落點隨機半徑", "0", 0f, 20f),
            F(R, "LandingArea",          FieldKind.Enum,  "拋物線", "落點範圍", "Mouse", help: "Mouse＝落在滑鼠附近（扇形＋並排）；Screen＝畫面內隨機各處；MouseRect＝以滑鼠為中心的矩形內隨機（大小看「落點矩形大小」、廣角效果放大）；Screen／MouseRect 只落在走得到的地方", options: new[] { "Mouse", "Screen", "MouseRect" }),
            F(R, "LandingRectSize",      FieldKind.Float, "拋物線", "落點矩形大小", "0.25", 0.01f, 1f, "只有 LandingArea=MouseRect：矩形寬＝螢幕寬×這個、高＝螢幕高×這個；廣角每 +10° 矩形 +10%"),
            F(R, "GroundBounces",        FieldKind.Int,   "拋物線", "落地彈跳次數", "0", 0, 8, "落地後順著飛進來的方向往前彈幾下才炸；落點仍是最後停下來的點；0＝一落地就炸"),
            F(R, "GroundBounceDistance", FieldKind.Float, "拋物線", "第一下彈多遠", "1", 0f, 20f, "世界單位；之後每下減半；高度＝距離×0.45"),
            F(R, "GroundEffectPool",     FieldKind.IntList, "拋物線", "地面特效隨機池", "", help: "用 | 分隔；每顆炸彈各自隨機抽一個（填了就不看 GroundEffectID）；抽到那列的 BulletTint 染子彈、LandBurstID 落地時炸"),
            F(R, "FlightTimeJitter",     FieldKind.Float, "拋物線", "飛行秒數亂數幅度", "0", 0f, 0.9f, "0.2＝每顆在 ±20% 內隨機；0＝同一發全部同時落地"),

            // ── 雷射 ──
            F(R, "DotInterval", FieldKind.Float, "雷射", "傷害節拍（秒）", "0.5", 0.02f, 10f, "光束每 N 秒對掃到的目標各結算一次"),

            // ── 連鎖 ──
            F(R, "ChainCount",   FieldKind.Int,   "連鎖", "跳躍次數", "0", 0, 999, "總命中＝1＋跳數（原本借用 MaxBounces 欄）"),
            F(R, "ChainRadius",  FieldKind.Float, "連鎖", "每跳搜尋半徑", "4", 0.1f, 50f),
            F(R, "AimConeAngle", FieldKind.Float, "連鎖", "首段鎖定錐半角（度）", "0", 0f, 180f, "0＝要正好瞄到；180＝鎖最近任意方向（原本借用 HomingTurnSpeed 欄）"),

            // ── 落雷 ──
            F(R, "SnapRadius",      FieldKind.Float, "落雷", "落點吸附半徑", "0", 0f, 50f, "落點附近這個半徑內有怪就吸過去（原本借用 HomingTurnSpeed 欄）"),
            F(R, "SegmentedColumn", FieldKind.Bool,  "落雷", "分段全高雷柱", "0", help: "1＝從畫面頂鋪到落點的分段雷柱（九霄雷獄）"),

            // ── 召喚 ──
            F(R, "SummonIds",      FieldKind.IntList, "召喚", "可召喚怪物 ID", "", help: "用 | 分隔，每次隨機抽一個"),
            F(R, "SummonCount",    FieldKind.Int,     "召喚", "每次召喚幾隻", "1", 1, 64),
            F(R, "SummonMaxAlive", FieldKind.Int,     "召喚", "同時存在上限", "4", 1, 999),
            F(R, "SummonRadius",   FieldKind.Float,   "召喚", "生成半徑", "2", 0.1f, 50f),
            F(R, "SummonEachOnce", FieldKind.Bool,    "召喚", "每個 ID 各一隻", "0",
              help: "1＝忽略「每次召喚幾隻」，池內每個 ID 各生一隻、不重複，且生成角度平均分開（大絕「一次叫齊一整組」用）"),
            F(R, "SummonAtCursor", FieldKind.Bool,    "召喚", "在滑鼠處召喚", "0",
              help: "1＝在滑鼠點的位置生（超過「射程」就拉回射程邊緣；點在牆上就找最近站得住的點）；0＝在施放者身邊一圈（墨家機關塔用）"),

            // ── 定點法陣一圈（2026-11-25）──
            F(R, "CastRingRadius", FieldKind.Float, "定點法陣", "繞身一圈的半徑", "0", 0f, 50f,
              ">0＝不看滑鼠，以自己腳底為圓心、這個半徑（× 法陣大小）排一圈放「一圈幾個」；0／空＝在滑鼠處放 1 個（舊行為）"),
            F(R, "CastCount",      FieldKind.Int,   "定點法陣", "一圈幾個", "1", 1, 32, "只在「繞身一圈的半徑」>0 時有效；第一個在正上方、其餘平均分開"),
            // ── 血蓮花（2026-12-21 該隱專武「血花落」）──
            F(R, "LotusStyleID",   FieldKind.Int,   "定點法陣", "血蓮花樣式", "0", 0, 99999,
              ">0＝不放地面特效，改在滑鼠處開一朵血蓮花（BloodLotusTable 的 ID）：花苞＋三段綻放各打一次範圍傷害，開完兩層花瓣反向轉、一起射成直線子彈；大小 × 法陣大小（BulletScale）。有填時地面特效 ID 不用"),
            // ── 雷電巨掌（2026-12-23 化神期專武「雷神驚蟄」）──
            F(R, "PalmStyleID",    FieldKind.Int,   "定點法陣", "雷電巨掌樣式", "0", 0, 99999,
              ">0＝不放地面特效，改在滑鼠處從天上拍下一隻雷電巨掌（ThunderPalmTable 的 ID）：拍到地上那一刻掌下的目標各受傷一次；大小 × 法陣大小（BulletScale）；連擊＝左右手交替連拍、落點自動左右擺開。有填時地面特效 ID 不用"),
            // ── 雨雲（2026-12-28 應龍專武「應龍淚」）──
            F(R, "RainStyleID",    FieldKind.Int,   "雨雲", "雨雲樣式", "0", 0, 99999,
              "RainCloudTable 的 ID：雨區大小、雨勢、聚雲與散雲的時間都在那張表；大小 × 武器 BulletScale"),
            // ── 噬界蟲潮（2026-12-31 蟲皇專武；武器表 BulletStyle=SwarmTide）──
            F(R, "BiteSeconds",    FieldKind.Float, "噬界蟲潮", "蟲群咬住幾秒", "2", 0.1f, 30f,
              "只有 Normal 且武器 BulletStyle=SwarmTide：蟲爬上怪之後最多咬這麼久，每 DotInterval 秒受傷一次；咬死就傳染下一隻，咬滿沒死就掉下來鑽回土裡"),

            // ── 近戰 ──
            F(R, "MeleeAngle", FieldKind.Float, "近戰", "扇形總角度（度）", "100", 1f, 360f),

            // ── 骨牢 ──
            // ⚠ CageMaxTargets 刻意是 Recipe 欄：能力珠的有效性自動走 WeaponModeSpec，
            //    所以 GemTable 加一列 Field=CageMaxTargets、Target=Recipe 就能「鑲珠子加困住上限」，不必改程式。
            F(R, "CageSeconds",    FieldKind.Float, "骨牢", "困住秒數", "5", 0.1f, 600f,
              "時間到才崩裂結算傷害；夢境教學那種「困到演出結束」填很大的值即可"),
            F(R, "CageMaxTargets", FieldKind.Int,   "骨牢", "同時困住上限", "1", 1, 32,
              "這根武器同時最多關住幾隻；已經關滿就不再施放（不扣魔）。可用能力珠加"),
            F(R, "CageRadius",     FieldKind.Float, "骨牢", "搜尋半徑", "8", 0.5f, 50f,
              "從玩家身上量，這個半徑內隨機挑一隻沒被關的怪"),
            F(R, "CageBurstMul",   FieldKind.Float, "骨牢", "崩裂傷害倍率", "5", 0f, 999f,
              "崩裂傷害 = 武器 Damage × 這個倍率（走一般傷害結算，吃減傷與加成）"),

            // ── 突進 ──
            F(R, "DashDistance", FieldKind.Float, "突進", "突進距離", "4", 0.1f, 50f),
            F(R, "DashWidth",    FieldKind.Float, "突進", "掃擊寬度", "1", 0.1f, 20f),

            // ── 集氣 ──
            F(R, "ChargeMode",          FieldKind.Bool,    "集氣", "集氣模式", "0", help: "1＝按住 3 秒放開才施放（傷害×3、視覺×2）；Laser/Aura 不可"),
            F(R, "ChargeTimeReduction", FieldKind.Percent, "集氣", "集氣時間縮減", "0%", -1000f, 99f, "30%＝縮短 30%；-20%＝延長 20%"),

            // ── 連擊（扣一次扳機連射 N 發；持續型與環繞不可）──
            F(R, "BurstLv",       FieldKind.Int,   "連擊", "連擊等級", "0", 0, 50, "lv n＝扣一次扳機多連 n 發（一份魔力、只扣一次；每發各自分裂）；0＝不連擊；Laser/Aura/Orbital 不可"),
            F(R, "BurstInterval", FieldKind.Float, "連擊", "連擊間隔（秒）", "0.1", 0.02f, 5f, "連擊每發之間隔多久；FireInterval 從最後一發算起"),

            // ── 平行彈（同方向並排 N 道；只有一般子彈與拋物線）──
            F(R, "ParallelLv",       FieldKind.Int,   "平行", "平行等級", "0", 0, 50, "lv n＝多 n 道並排（全從玩家出生、飛出去 0.15 秒散開拉直）；0＝不平行；每道各自分裂／反彈／追蹤"),
            F(R, "ParallelSpacing",  FieldKind.Float, "平行", "平行間距", "0.45", 0.05f, 5f, "相鄰兩道的距離（世界單位）"),
            F(R, "ParallelMaxWidth", FieldKind.Float, "平行", "平行總寬上限", "3", 0.1f, 20f, "整排最寬幾單位；道數多到超過就壓縮間距（畫面高 10 單位）"),

            // ── 迴旋（只有 Mode=Boomerang）──
            F(R, "BoomerangCount", FieldKind.Int, "迴旋", "迴旋次數", "1", 1, 16,
              "飛出去再回到玩家身上算一次；大於 1 會穿過玩家往身後再飛（像鐘擺）；最後一次回到手上才消失"),

            // ── 掃射（只有 Mode=Sweep）──
            F(R, "SweepSpeed",        FieldKind.Float, "掃射", "掃描速度", "12", 0.5f, 200f,
              "光束落點沿地面往前推的速度（每秒世界單位）；越快整發越短"),
            F(R, "SweepOriginHeight", FieldKind.Float, "掃射", "光束源點高度（身高倍數）", "1.8", 0f, 20f,
              "從施放者腳底往上算幾個「可見身高」；1.8≈頭頂上方三四個頭"),
            F(R, "ExplodeSpacing",    FieldKind.Float, "掃射", "爆炸間距", "1.2", 0.1f, 50f,
              "掃過的線上每隔多遠排一顆爆炸（世界單位）；掃描距離短於間距時只在終點炸一顆"),
            F(R, "ExplodeDelay",      FieldKind.Float, "掃射", "爆炸延遲（秒）", "0.3", 0f, 10f,
              "光束掃過某一點之後再過幾秒才在那裡爆炸"),

            // ── 頭頂投彈（只有 Mode=Overhead）──
            F(R, "MaxTargets",  FieldKind.Int,   "頭頂投彈", "同時目標上限", "0", 0, 64,
              "一發最多打幾個目標（由近到遠取）；空／0＝不限（程式另有 64 的效能上限）"),
            F(R, "DropStagger", FieldKind.Float, "頭頂投彈", "陸續冒出的時間差（秒）", "0.4", 0f, 5f,
              "各目標頭上的投彈者在 0～此秒數內隨機陸續冒出；0＝全部同時"),

            // ── 狀態效果（2026-11-18，readme/STATUS_EFFECT.md §4）：所有模式都吃（召喚除外：召喚物用自己的武器）──
            F(R, "StatusLv",      FieldKind.Text, "狀態", "狀態效果起點", "",
              help: "效果清單「名稱:等級;名稱:等級」查 GemTable 的狀態效果列（例 燃燒:2;減速:1）；跟裝備內建效果、珠子全身等級相加；留空＝無", universal: true),
            F(R, "StatusDmgCalc", FieldKind.Enum, "狀態", "DoT 算法", "Percent",
              help: "Percent＝命中那一下的傷害×狀態表百分比；Flat＝狀態表固定值；留空＝Percent", options: new[] { "Percent", "Flat" }, universal: true),

            // ── WeaponTable：通用 ──
            F(W, "ID",       FieldKind.Int,   "通用", "武器 ID", "", 1, 99999, "與 ItemTable 同號", universal: true),
            F(W, "Name",     FieldKind.Text,  "通用", "武器名稱", "", universal: true),
            F(W, "Damage",   FieldKind.Float, "通用", "傷害", "10", 0f, 999999f, "Laser＝每次 DOT；Summon 不用"),
            F(W, "RecipeID", FieldKind.Int,   "通用", "配方 ID", "", 1, 99999, universal: true),
            F(W, "ManaCost", FieldKind.Float, "通用", "耗魔", "10", 0f, 99999f, "離散每發／持續型每秒", universal: true),

            // ── 子彈外觀 ──
            F(W, "WeaponSpritePath",  FieldKind.Text,  "子彈外觀", "子彈圖路徑", "", help: "相對 Resources、不含副檔名；與 WeaponAniPath 二擇一；留空＝隱形子彈"),
            F(W, "SpriteAngleOffset", FieldKind.Float, "子彈外觀", "圖片角度補正（度）", "0", -360f, 360f),
            F(W, "FlipYWhenLeft",     FieldKind.Bool,  "子彈外觀", "往左飛時上下翻轉", "0", help: "1＝往左飛時把圖上下翻（有上下之分的圖跟著飛行角度轉 180° 會倒立）；需 SpriteAngleOffset≠0"),
            F(W, "WeaponAniPath",     FieldKind.Text,  "子彈外觀", "序列圖前綴", ""),
            F(W, "WeaponAniNumber",   FieldKind.Int,   "子彈外觀", "序列圖張數", "0", 0, 999),
            F(W, "AnimFPS",           FieldKind.Float, "子彈外觀", "序列圖幀率", "0", 0f, 120f),
            F(W, "BulletScale",       FieldKind.Float, "子彈外觀", "施放大小", "1", 0.05f, 20f, "子彈變大；近戰／突進／法陣／落雷／佛光／拋物線爆炸＝範圍與視覺一起放大（須彌珠改這欄）；雷射與連鎖不吃（粗細看 BeamWidth）"),

            // ── 光束外觀 ──
            F(W, "BeamFxID",     FieldKind.Int,   "光束外觀", "光束外觀 ID", "0", 0, 99999, "BeamFxTable；長什麼樣（鏡光／雷射／電光／氣功砲…，顏色、電弧、光球都在那張表）。留空＝2 一般雷射（2026-11-18，DipanVfx）"),
            F(W, "BeamWidth",    FieldKind.Float, "光束外觀", "光束粗細", "0.5", 0.05f, 10f, "命中寬度；外觀寬＝這個 × BeamFxTable 的 WidthMul"),

            // ── 特效 ID ──
            F(W, "FireEffectID",   FieldKind.Int, "特效", "發射特效 ID", "0", 0, 99999, "VfxTable；發射時在玩家身上播", universal: true),
            F(W, "HitEffectID",    FieldKind.Int, "特效", "擊中特效 ID", "0", 0, 99999, "VfxTable；命中點播"),
            F(W, "HitBurstID",     FieldKind.Int, "特效", "擊中爆炸 ID", "0", 0, 99999, "ExplosionTable；命中／落地時炸一次 shader 爆炸（白光＋火球＋黑煙＋衝擊波圈＋火星）。拋物線落地的大小跟傷害半徑（AreaRadius×BulletScale）連動；其他模式用表的 Radius×集氣放大。每次命中都炸，雷射這類每跳都命中的慎用（2026-11-18）", universal: true),
            F(W, "HitEffectAlignBullet", FieldKind.Bool, "特效", "擊中特效跟子彈方向", "0", help: "1＝擊中特效用子彈當下的角度與上下翻轉生成（往左飛就往左咬）；0＝一律 0 度（爆炸、血花這類不分方向的圖）"),
            F(W, "HitEffectEnemyOnly",   FieldKind.Bool, "特效", "擊中特效只在打到怪時播", "0", help: "1＝打到牆與可破壞地上物不播（血花這類只該出現在生物身上的圖）；0＝打到什麼都播。只對子彈／環繞／迴旋／雷射／連鎖／近戰有效"),
            F(W, "SlashStyle",           FieldKind.Int,  "特效", "近戰揮擊刀光樣式", "0", 0, 1,
              "只有近戰：0＝不畫（舊行為：揮擊時在前方播 HitEffectID）；1＝血月三爪（程序化刀光，範圍＝判定扇形，HitEffectID 改成打中時在目標身上播）"),
            F(W, "TrailEffectID",  FieldKind.Int, "特效", "軌跡特效 ID", "0", 0, 99999, "VfxTable；配合配方 TrailStep 沿路種"),
            F(W, "TrailSpikeID",   FieldKind.Int, "特效", "軌跡地刺 ID", "0", 0, 99999, "GroundSpikeTable；配合配方 TrailStep 沿路從地底刺出尖刺（2026-11-17 取代舊地刺序列圖）"),
            F(W, "TrailBurstID",   FieldKind.Int, "特效", "軌跡爆炸 ID", "0", 0, 99999, "ExplosionTable；配合配方 TrailStep 沿路每隔一段噴一次（shader）。只開煙層的列＝揚起的塵土（2026-12-16 太歲彈）；BulletStyle=FleshBall 時從球的後下方冒、大小跟球、依 Y 排序"),
            F(W, "SpiritFxID",     FieldKind.Int, "特效", "靈獸外觀 ID", "0", 0, 99999, "SpiritFxTable；Mode=Spirit 必填（1＝電龍）：頭、身體、爪、電弧、游法手感都在那張表（2026-11-19）"),
            F(W, "FlameStyleID",   FieldKind.Int, "特效", "子彈火焰 ID", "0", 0, 99999, "FlameTable；子彈身上燒一團 shader 火（不跟子彈旋轉、依速度往後拖，分裂出來的也有）。通常搭配把子彈圖留空（2026-11-18）"),
            F(W, "SummonEffectID", FieldKind.Int, "特效", "召喚特效 ID", "0", 0, 99999, "VfxTable；每個生怪點播一次"),
            F(W, "BlastEffectID",  FieldKind.Int, "特效", "結束爆炸特效 ID", "0", 0, 99999, "只有 Normal：VfxTable；配方 AreaRadius>0 的子彈結束爆炸時播。大小＝那一列 Scale × 爆炸半徑（表的 Scale 調成「半徑 1 時剛好蓋滿」）（2026-12-16 太歲彈）"),
            F(W, "BulletStyle",    FieldKind.Text, "特效", "子彈外觀樣式", "",
              help: "只有 Normal：空＝一般子彈；FleshBall＝貼地滾動的肉球（依速度滾、殘影、撞擊壓扁＋命中定格、越撞越快的視覺、影子、依腳底 Y 排序、從腳邊出發）（2026-12-16 太歲彈）；ClawWave＝墜神爪：從腳前貼地衝出的黑色半透明衝擊波＋地上三道爪痕、出手爆衝，多道平行時排成箭形爪陣一起追蹤，衝擊波與判定吃 BulletScale（2026-12-22 芬里爾專武）；SwarmTide＝噬界蟲潮：腳前湧出一股貼地蟲群，碰到怪就爬滿全身啃咬（怪照常行動），咬死後撲向附近下一隻（次數＝穿透等級，有分裂時一次撲兩隻），咬滿 BiteSeconds 沒死就鑽回土裡；寬度與判定吃 BulletScale（2026-12-31 蟲皇專武）"),

            // ── 浮游本體（只有 Mode=Familiar）──
            F(W, "FamiliarVfxId", FieldKind.Int,   "浮游本體", "本體外觀（VfxTable ID）", "0", 0, 99999,
              "Familiar 必填；VfxTable 那一列必須 Loop=1、Duration=-1（常駐，生死由程式負責）。應龍水球＝38"),
            F(W, "FamiliarSize",  FieldKind.Float, "浮游本體", "本體大小", "0.8", 0.05f, 10f,
              "單顆本體的顯示高度（世界單位，會再乘血統體型）；子彈大小另看 BulletScale"),
            F(W, "FamiliarSpin",  FieldKind.Float, "浮游本體", "本體轉速（度/秒）", "60", -720f, 720f,
              "正＝逆時針、負＝順時針、0＝停在原位不轉"),

            // ── 投彈者外型（只有 Mode=Overhead）──
            F(W, "DropperStyle", FieldKind.Text,  "投彈者", "投彈者樣式（shader）", "",
              help: "TaotieInk＝水墨饕餮幽靈（墨煙溶解＋尾巴擺動）；有填就優先用它。新樣式加在 OverheadDrop.StyleTex"),
            F(W, "DropperVfxId", FieldKind.Int,   "投彈者", "投彈者外型（VfxTable ID）", "0", 0, 99999,
              "DropperStyle 留空時用：任何 VfxTable 序列特效（那一列 Loop=1）；兩個都空＝炸彈憑空出現在頭頂"),
            F(W, "DropperSize",  FieldKind.Float, "投彈者", "投彈者大小", "1.1", 0.1f, 10f,
              "投彈者的顯示高度（世界單位）；炸彈大小看 BulletScale"),

            // ── 連鎖飛劍（只有 Mode=Chain，2026-12-07）──
            F(W, "ChainBladeStyle", FieldKind.Text, "連鎖飛劍", "連鎖飛劍樣式（shader）", "",
              help: "空＝瞬發連鎖閃電；BlackSword＝黑劍本身飛出去逐隻貫穿、路徑留黑色閃電（誅魔之刃），劍飛到每一隻才結算、穿牆跳躍。新樣式加在 ChainBladeStrike.Styles"),

            // ── 黑色雷射（只有 Mode=Laser，2026-12-08）──
            F(W, "LaserStyle", FieldKind.Text, "光束外觀", "黑色雷射樣式（shader）", "",
              help: "空＝照 BeamFxID 畫（DipanVfx，加色光束）；DeathSkull＝黑芯光束＋灰黑死氣＋旁邊不定時浮出煙霧骷髏（死氣波）。有填時 BeamFxID 不用。新樣式加在 DeathBeamVisual.Styles"),
        };
        return L;
    }

    static Dictionary<string, FieldSpec> IndexFields(List<FieldSpec> fields)
    {
        // 兩張表的欄名不重疊（ID/Name 是通用欄，兩邊語意一致，取先出現的 Recipe 那份即可）
        var d = new Dictionary<string, FieldSpec>(StringComparer.OrdinalIgnoreCase);
        foreach (var f in fields) if (!d.ContainsKey(f.Name)) d[f.Name] = f;
        return d;
    }

    static ModeSpec M(Dictionary<WeaponMode, ModeSpec> d, WeaponMode mode, string label, string help, bool continuous = false, bool bullets = false)
    {
        var m = new ModeSpec { Mode = mode, Label = label, Help = help, Continuous = continuous, SpawnsBullets = bullets };
        d[mode] = m; return m;
    }

    static Dictionary<WeaponMode, ModeSpec> BuildModes()
    {
        var d = new Dictionary<WeaponMode, ModeSpec>();

        // 一般子彈：全套彈道行為
        M(d, WeaponMode.Normal, "一般子彈", "會飛的子彈；穿透／反彈／追蹤／分裂／軌跡／命中迸發全吃", bullets: true)
            .Eff("FireInterval", "Speed", "Radius", "LifeTime", "RotationSpeed", "PierceLv", "BlockedByEnvironment")
            .Eff(Multi).Eff("SplitTiming", "SubRecipeID", "BounceTarget", "BounceLv", "HomingLv", "HomingRadius", "WanderAngle")
            .Eff("GroundEffectID", "GroundEffectHitTarget", "TrailStep", "SubWeaponOnHit", "SubWeaponHitTarget")
            .Eff(Charge).Eff(Burst).Eff(Parallel)
            .Eff("Damage", "HitEffectID", "HitEffectEnemyOnly", "TrailEffectID", "TrailSpikeID").Eff(BulletVisual)
            .Eff("AreaRadius", "BlastDamageMul", "BounceAccel", "RehitInterval", "BlastEffectID", "BulletStyle", "TrailBurstID")   // 2026-12-16 太歲彈
            .Lbl("AreaRadius", "結束爆炸半徑（撞停或時間到在原地炸；0＝不炸）")
            .Eff("DotInterval", "BiteSeconds").Lbl("DotInterval", "蟲群每隔幾秒咬一口（只有 BulletStyle=SwarmTide 用）");   // 2026-12-31 噬界蟲潮

        // 環繞：一般子彈 + 軌道
        M(d, WeaponMode.Orbital, "環繞", "一組子彈繞著玩家轉；碰到怪可穿透／反彈脫軌／分裂", bullets: true)
            .Eff("FireInterval", "Speed", "Radius", "LifeTime", "RotationSpeed", "PierceLv", "BlockedByEnvironment")
            .Eff(Multi).Eff("SplitTiming", "SubRecipeID", "BounceTarget", "BounceLv", "HomingLv")
            .Eff("GroundEffectID", "GroundEffectHitTarget", "TrailStep", "SubWeaponOnHit", "SubWeaponHitTarget")
            .Eff("OrbitalRadius", "OrbitalCount").Eff(Charge)
            .Eff("Damage", "HitEffectID", "HitEffectEnemyOnly", "TrailEffectID", "TrailSpikeID").Eff(BulletVisual)
            .Lbl("Speed", "環繞速度（切線）").Lbl("LifeTime", "整組存續秒數（-1＝直到下次發射）");

        // 拋物線：丟炸彈
        M(d, WeaponMode.Parabolic, "拋物線", "丟炸彈：飛行中不撞東西，落地才爆炸／放地面特效", bullets: true)
            .Eff("FireInterval", "RotationSpeed").Eff(Multi)
            .Eff("FlightTime", "ArcHeight", "LaunchSource", "LandingScatterRadius", "AreaRadius")
            .Eff("LandingArea", "LandingRectSize", "GroundBounces", "GroundBounceDistance", "GroundEffectPool", "FlightTimeJitter")
            .Eff("GroundEffectID", "GroundEffectHitTarget", "TrailStep").Eff(Charge).Eff(Burst).Eff(Parallel)
            .Eff("Damage", "HitEffectID", "TrailEffectID", "TrailSpikeID").Eff(BulletVisual)
            .Lbl("SplitLv", "一發幾顆").Lbl("AreaRadius", "落地爆炸半徑").Lbl("GroundEffectHitTarget", "地面特效觸發對象（填 Ground）");

        // 雷射：持續光束
        M(d, WeaponMode.Laser, "雷射", "按住維持光束；穿透／反彈／追蹤／多道／命中分裂都吃", continuous: true)
            .Eff("PierceLv", "BlockedByEnvironment").Eff(Multi)
            .Eff("SplitTiming", "SubRecipeID", "BounceTarget", "BounceLv", "HomingLv")
            .Eff("Range", "DotInterval", "GroundEffectID", "GroundEffectHitTarget", "TrailStep")
            .Eff("Damage", "HitEffectID", "HitEffectEnemyOnly", "TrailEffectID", "LaserStyle").Eff(BeamVisual)
            .Lbl("SplitLv", "光束道數").Lbl("Range", "光束長度（-1＝無限）").Lbl("HomingLv", "光束彎曲追蹤等級")
            .Lbl("SplitTiming", "分裂時機（只認 OnHit）").Lbl("TrailStep", "火焰柱間距（配 TrailEffectID）");

        // 佛光：跟著玩家的 AOE
        M(d, WeaponMode.Aura, "佛光", "按住時在身上維持一圈跟著走的 AOE；圓的定義走 GroundEffectID（該列 Duration 必須 -1）", continuous: true)
            .Req("GroundEffectID").Eff("Damage", "BulletScale")
            .Lbl("GroundEffectID", "佛光圓（GroundEffectTable ID，Duration=-1）").Lbl("BulletScale", "光圈大小");

        // 連鎖閃電
        M(d, WeaponMode.Chain, "連鎖閃電", "打中第一隻後在半徑內逐跳；撞牆就停。武器表 ChainBladeStyle 有填＝改成黑劍逐隻貫穿跳躍（誅魔之刃）")
            .Eff("FireInterval").Eff(Multi).Eff("Range", "ChainCount", "ChainRadius", "AimConeAngle").Eff(Charge).Eff(Burst)
            .Eff("Damage", "HitEffectID", "HitEffectEnemyOnly").Eff(BeamVisual)
            .Eff("Speed", "ChainBladeStyle", "BulletScale")
            .Lbl("SplitLv", "閃電道數").Lbl("Range", "首段射程")
            .Lbl("Speed", "飛劍速度（ChainBladeStyle 有填才用；跳躍段再乘樣式倍率，誅魔之刃×1.2；空＝15）")
            .Lbl("BulletScale", "飛劍大小（ChainBladeStyle 有填才用；1＝長 1.8×樣式倍率，誅魔之刃約 2.4）");

        // 落雷
        M(d, WeaponMode.SkyStrike, "落雷", "從畫面上緣劈到滑鼠點，落地圓形 AOE；SubRecipeID 可接一條連鎖配方")
            .Eff("FireInterval").Eff(Multi).Eff("SubRecipeID", "SnapRadius", "AreaRadius", "GroundEffectID", "SegmentedColumn").Eff(Charge).Eff(Burst)
            .Eff("Damage", "HitEffectID", "BulletScale").Eff(BeamVisual)
            .Lbl("SplitLv", "落點數").Lbl("AreaRadius", "落雷範圍半徑").Lbl("BulletScale", "落雷大小（範圍與雷柱）").Lbl("GroundEffectID", "落點留痕（地面特效 ID）")
            .Lbl("SubRecipeID", "落點接連鎖（填 Chain 配方 ID）");

        // 召喚
        M(d, WeaponMode.Summon, "召喚", "施放時在身邊生怪；冷卻用 FireInterval")
            .Eff("FireInterval").Req("SummonIds").Eff("SummonCount", "SummonMaxAlive", "SummonRadius", "SummonEachOnce", "SummonAtCursor", "Range").Eff(Burst)
            .Eff("SummonEffectID")
            .Lbl("FireInterval", "召喚冷卻（秒）").Lbl("Range", "滑鼠召喚最遠距離（只在「在滑鼠處召喚」=1 時有效；空=8）");

        // 定點法陣
        M(d, WeaponMode.GroundCast, "定點法陣", "在滑鼠位置放一個地面特效（半徑／節拍走 GroundEffectTable，傷害用武器 Damage）")
            .Eff("FireInterval").Req("GroundEffectID").Eff("Range").Eff("CastRingRadius", "CastCount", "LotusStyleID", "PalmStyleID").Eff(Charge).Eff(Burst)
            .Eff("Damage", "HitEffectID", "BulletScale")
            .Lbl("GroundEffectID", "法陣（GroundEffectTable ID）").Lbl("Range", "施放距離").Lbl("BulletScale", "法陣大小（半徑與圖）");

        // 近戰
        M(d, WeaponMode.Melee, "近身扇形", "以自己的身體中段為圓心、朝滑鼠方向掃一個扇形")
            .Eff("FireInterval", "AreaRadius", "MeleeAngle").Eff(Charge).Eff(Burst)
            .Eff("Damage", "HitEffectID", "HitEffectEnemyOnly", "HitEffectAlignBullet", "SlashStyle", "BulletScale")
            .Lbl("AreaRadius", "攻擊半徑").Lbl("BulletScale", "揮砍大小（半徑與特效）")
            .Lbl("HitEffectAlignBullet", "擊中特效跟揮擊方向（從自己指向目標）");

        // 骨牢
        M(d, WeaponMode.Cage, "骨牢", "隨機挑半徑內一隻怪困住，時間到牢籠崩裂並結算一次大傷害")
            .Eff("FireInterval", "CageSeconds", "CageMaxTargets", "CageRadius", "CageBurstMul").Eff(Burst)
            .Eff("Damage", "HitEffectID", "BulletScale")
            .Lbl("FireInterval", "施放冷卻（秒）").Lbl("Damage", "基礎傷害（崩裂時 × 倍率）")
            .Lbl("HitEffectID", "崩裂特效 ID").Lbl("BulletScale", "牢籠大小");

        // 突進
        M(d, WeaponMode.Dash, "突進斬", "往瞄準方向衝一段，掃過的目標各受傷一次；撞牆提前停")
            .Eff("FireInterval", "DashDistance", "DashWidth").Eff(Charge).Eff(Burst)
            .Eff("Damage", "HitEffectID", "BulletScale")
            .Lbl("BulletScale", "掃擊大小（寬度與特效）");

        // 迴旋：丟出去→折返追向玩家→（次數 >1）穿過玩家往身後再飛。穿牆、無限穿怪、每趟都能再打同一隻。
        // ⚠ 刻意不吃的欄（寫死在 RecipeEntry.FromFields）：穿透固定無限（-1）、BlockedByEnvironment 固定 0、
        //   LifeTime 由 BoomerangBehavior 每趟自動算上限；反彈／追蹤／分裂／平行／連擊／集氣／命中附加是否開放之後再談。
        // SpawnsBullets 不勾：命中迸發（SubWeaponOnHit）的子武器目前只接受 Normal。
        M(d, WeaponMode.Boomerang, "迴旋", "丟出去飛 Range 後折返追向玩家；穿牆、無限穿怪、每趟都能再打同一隻；次數用完回到手上才消失")
            .Eff("FireInterval", "Speed", "Radius", "RotationSpeed", "Range", "BoomerangCount")
            .Eff("Damage", "HitEffectID", "HitEffectEnemyOnly").Eff(BulletVisual)
            .Lbl("Speed", "飛行速度（去回同速）").Lbl("Range", "迴旋距離（每趟往外飛多遠；空=5）");

        // 浮游：裝備就常駐、不用按鍵。本體繞玩家轉（視覺同 BloodlineOrbit：壓扁軌道＋前後換排序＋遠近縮放），
        // 每個本體各自計時、彼此錯開，射程內有怪就從「本體的位置」朝最近的怪射一發一般子彈（走 WeaponCastService.FireNormal，
        // 所以子彈吃一般子彈全套行為）。每發扣一次 ManaCost（填 0＝不耗魔）。
        // ⚠ 刻意不吃：集氣／連擊（兩者都綁「扣扳機」，這個模式沒有扳機）。
        // SpawnsBullets 不勾：命中迸發的子武器目前只接受 Normal（同 Boomerang）。
        M(d, WeaponMode.Familiar, "浮游", "裝備就常駐：本體繞著玩家轉，射程內有怪就各自從本體射子彈（錯開射、都打最近的）；不用按攻擊鍵")
            .AsPassive()
            .Eff("FireInterval", "Speed", "Radius", "LifeTime", "RotationSpeed", "PierceLv", "BlockedByEnvironment")
            .Eff(Multi).Eff("SplitTiming", "SubRecipeID", "BounceTarget", "BounceLv", "HomingLv")
            .Eff("GroundEffectID", "GroundEffectHitTarget", "TrailStep", "SubWeaponOnHit", "SubWeaponHitTarget")
            .Eff("Range", "OrbitalRadius", "OrbitalCount").Eff(Parallel)
            .Eff("Damage", "HitEffectID", "HitEffectEnemyOnly", "TrailEffectID", "TrailSpikeID").Eff(BulletVisual)
            .Req("FamiliarVfxId").Eff("FamiliarSize", "FamiliarSpin")
            .Lbl("FireInterval", "每個本體的發射間隔（秒）").Lbl("Range", "索敵半徑（空=8）")
            .Lbl("OrbitalRadius", "環繞半徑").Lbl("OrbitalCount", "本體數量").Lbl("Speed", "子彈飛行速度")
            .Lbl("BulletScale", "子彈大小").Lbl("FireEffectID", "發射特效 ID（在本體位置播）");

        // 掃射（巨神兵式）：光束本身不傷人，傷害全在沿線排程的爆炸（每顆對半徑內每個目標各結算一次 Damage）。
        // 冷卻＝FireInterval，從施放算起（2026-11-11 起不等整發播完，疾發珠才有感）；BlockedByEnvironment=0 ⇒ 掃過牆。
        // ⚠ 刻意不吃：集氣／連擊（整發本來就長，再疊連擊會把發射鎖的語意弄亂；要開再談）。
        M(d, WeaponMode.Sweep, "掃射", "頭頂上方的光束先連到腳底，再沿地面朝滑鼠方向掃出 Range 的長度；掃過的線上每隔一段延遲爆炸。光束不傷人、預設撞牆就停（BlockedByEnvironment=0 掃過牆）；冷卻從施放算起，多發可以疊在一起")
            .Eff("FireInterval", "Range", "AreaRadius", "BlockedByEnvironment").Eff(Multi)
            .Eff("SweepSpeed", "SweepOriginHeight", "ExplodeSpacing", "ExplodeDelay")
            .Eff("Damage", "HitEffectID", "BulletScale").Eff(BeamVisual)
            .Lbl("FireInterval", "冷卻（秒，從施放算起，不等整發播完）").Lbl("BlockedByEnvironment", "光束被牆擋（0＝掃過牆與不可走區域）").Lbl("Range", "掃描長度（朝滑鼠方向固定掃這麼遠，從腳底量；空＝12；-1＝只掃到滑鼠位置；撞牆提前停）")
            .Lbl("AreaRadius", "每顆爆炸半徑").Lbl("SplitLv", "光束道數").Lbl("SpreadMaxAngle", "多道光束的扇形上限（度）")
            .Lbl("Damage", "每顆爆炸的傷害").Lbl("HitEffectID", "爆炸特效 ID").Lbl("BulletScale", "爆炸大小（半徑與特效）");

        // 靈獸（2026-11-19）：釋放後在畫面亂游 LifeTime 秒、不碰牆不出畫面；整條身體碰到的怪每 DotInterval 秒各吃一次 Damage；
        // HomingLv>0 ⇒ 轉向追畫面裡最近的怪（轉向速度＝追蹤等級換算的度/秒）；分裂＝一次放好幾隻（扇形散開出發）。
        // 外觀全在 SpiritFxTable（武器 SpiritFxID）。目前只有玩家能放（SpiritStrike）。
        // ⚠ 刻意不吃：集氣、連擊（一隻游 10 秒，疊連擊沒意義；要開再談）、穿透／反彈（不碰牆、本來就整條穿過去）。
        M(d, WeaponMode.Spirit, "靈獸", "放出一隻在畫面裡亂游的長條靈獸（電龍、火虎、冰鳳…），不碰牆、不出畫面；整條身體碰到的怪每 DotInterval 秒各吃一次 Damage；有追蹤等級就會去追怪；分裂＝一次放好幾隻")
            .Eff("FireInterval", "Speed", "LifeTime", "HomingLv", "DotInterval").Eff(Multi)
            .Eff("Damage", "HitEffectID", "HitEffectEnemyOnly", "BulletScale", "FireEffectID").Req("SpiritFxID")
            .Lbl("FireInterval", "冷卻（秒，從施放算起；上一隻還在游也能再放）").Lbl("Speed", "游速（世界單位/秒；空＝4）")
            .Lbl("LifeTime", "游幾秒後消失（空＝10）").Lbl("HomingLv", "追蹤等級（0＝亂游；有等級就追畫面裡最近的怪）")
            .Lbl("DotInterval", "同一隻怪多久被咬一次（秒；空＝0.5）").Lbl("SplitLv", "一次放幾隻（1＋lv）")
            .Lbl("Damage", "每咬一次的傷害").Lbl("BulletScale", "靈獸大小（身長、粗細、判定一起放大）").Lbl("HitEffectID", "咬到時在怪身上播的特效 ID");

        // 雨雲（2026-12-28 應龍專武「應龍淚」）：畫面在 DipanVfx RainCloudFx，傷害走 PlayerController.GroundEllipseHit。目前只有玩家能放。
        // ⚠ 刻意不吃：集氣、連擊（同一點疊好幾片雲只會看不清楚）、分裂（要開再談）。
        M(d, WeaponMode.RainCloud, "雨雲", "在滑鼠處上方聚一片烏雲下雨 LifeTime 秒，雨區內的敵人每 DotInterval 秒各吃一次 Damage；平常停在原地，有追蹤等級才會飄去追最近的怪")
            .Eff("FireInterval", "LifeTime", "DotInterval", "HomingLv", "Range").Req("RainStyleID")
            .Eff("Damage", "HitEffectID", "BulletScale", "FireEffectID")
            .Lbl("FireInterval", "冷卻（秒，從施放算起；同時最多兩片雲，再放就收掉最舊的）").Lbl("LifeTime", "雨下幾秒（空＝3）")
            .Lbl("DotInterval", "每隔幾秒受傷一次（空＝0.3）").Lbl("HomingLv", "追蹤等級（0＝停在原地；等級越高飄得越快）")
            .Lbl("Range", "施放距離（空＝8）").Lbl("Damage", "每一下的傷害").Lbl("BulletScale", "雨雲大小（雨區與雲）")
            .Lbl("HitEffectID", "打中時在怪身上播的特效 ID（濺水花是內建的，不用填）");

        // 頭頂投彈（饕餮印，2026-11-12）：範圍內每個目標頭上冒出投彈者、吐出炸彈追著目標落下爆炸。玩家怪物共用 OverheadDrop。
        // 分裂＝每個投彈者吐幾顆、連擊＝同一批投彈者連吐幾輪（由 OverheadDrop 自己排程，不走 PlayerController 的連擊）。
        // ⚠ 刻意不吃：集氣（要開再談）、廣角（沒有扇形）、地面特效（怪物放的會變成友傷問題，要開再談）。
        M(d, WeaponMode.Overhead, "頭頂投彈", "範圍內（玩家放＝畫面內）每個目標頭上冒出投彈者，吐出炸彈追著目標落下爆炸；Range 決定打到幾隻（遠射珠），MaxTargets 設上限")
            .Eff("FireInterval", "Range", "AreaRadius", "FlightTime", "LandingScatterRadius", "RotationSpeed", "SplitLv")
            .Eff("MaxTargets", "DropStagger").Eff(Burst)
            .Eff("Damage", "HitEffectID", "DropperStyle", "DropperVfxId", "DropperSize").Eff(BulletVisual)
            .Lbl("FireInterval", "冷卻（秒，從施放算起）").Lbl("Range", "索敵半徑（從施放者量；玩家放只算畫面內的怪；空＝6）")
            .Lbl("AreaRadius", "每顆爆炸半徑（空＝1）").Lbl("FlightTime", "炸彈掉落秒數（空＝0.35）")
            .Lbl("SplitLv", "每個投彈者吐幾顆").Lbl("LandingScatterRadius", "多顆時的落點散開半徑")
            .Lbl("BurstLv", "同一批投彈者連吐幾輪（等級）").Lbl("BurstInterval", "每輪間隔（秒）")
            .Lbl("Damage", "每顆炸彈的傷害").Lbl("HitEffectID", "爆炸特效 ID").Lbl("BulletScale", "炸彈與爆炸大小（半徑與特效）")
            .Lbl("WeaponSpritePath", "炸彈圖路徑");

        return d;
    }

    // ─────────────────────────── 檢查 ───────────────────────────

    /// <summary>
    /// 對一列配方的「欄名 → 原始值」做規格檢查。回傳問題清單（空＝乾淨）；每條前面帶 [Warning]／[Error]。
    /// 由 RecipeManager 在載入時呼叫、也給模擬面板即時顯示。
    /// </summary>
    public static List<string> Validate(WeaponMode mode, IReadOnlyDictionary<string, string> fields, FieldTable table = FieldTable.Recipe)
    {
        var problems = new List<string>();
        var m = Get(mode);

        // 必填缺
        foreach (var req in m.Required)
        {
            var spec = GetField(req);
            if (spec != null && spec.Table != table) continue;
            if (!fields.TryGetValue(req, out var v) || string.IsNullOrWhiteSpace(v) || IsZeroish(v))
                problems.Add($"[Error] {m.Label} 模式必填「{req}」（{Label(mode, req)}）沒有填。");
        }

        // 無效欄卻有值
        foreach (var kv in fields)
        {
            var spec = GetField(kv.Key);
            if (spec == null || spec.Table != table) continue;
            if (spec.Universal || m.Effective.Contains(kv.Key)) continue;
            if (string.IsNullOrWhiteSpace(kv.Value) || IsDefaultLike(spec, kv.Value)) continue;
            problems.Add($"[Warning] 「{kv.Key}」={kv.Value.Trim()} 對 {m.Label} 模式無效，會被忽略。");
        }

        return problems;
    }

    static bool IsZeroish(string v)
    {
        v = v.Trim();
        return v == "0" || v == "0.0" || v.Equals("none", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>值等於這個欄的預設／「沒有」語意（0、None、空、預設字串）就不當成「有填」。</summary>
    static bool IsDefaultLike(FieldSpec spec, string v)
    {
        v = v.Trim();
        if (v.Length == 0) return true;
        if (!string.IsNullOrEmpty(spec.Default) && string.Equals(v, spec.Default, StringComparison.OrdinalIgnoreCase)) return true;
        switch (spec.Kind)
        {
            case FieldKind.Int:
            case FieldKind.Float:
            case FieldKind.Percent:
                return IsZeroish(v) || v == "0%";
            case FieldKind.Bool:
                return !Dipan.Data.CsvFieldParse.Bool(v);
            case FieldKind.Enum:
                return IsZeroish(v);
            default:
                return false;
        }
    }

    // ─────────────────────────── 寫出 CSV 用 ───────────────────────────

    /// <summary>表頭格：<c>Name(顯示名/說明)</c>。括號內是給人看的，解析時只取括號前；半形逗號換成全形免得撞到分隔符。</summary>
    public static string HeaderCell(FieldSpec f)
    {
        string desc = f.Label ?? "";
        if (!string.IsNullOrEmpty(f.Help)) desc += "/" + f.Help;
        if (!string.IsNullOrEmpty(f.Default)) desc += "/空=" + f.Default;
        desc = desc.Replace(",", "，").Replace("(", "（").Replace(")", "）");
        return desc.Length > 0 ? f.Name + "(" + desc + ")" : f.Name;
    }

    /// <summary>整張表的表頭格（依欄順序）。</summary>
    public static List<string> HeaderCells(FieldTable table)
    {
        var list = new List<string>();
        foreach (var f in _fields) if (f.Table == table) list.Add(HeaderCell(f));
        return list;
    }

    /// <summary>分組註解列的文字（每組一行：「── 群組：欄1 / 欄2」），寫在表頭之後。</summary>
    public static List<string> GroupCommentLines(FieldTable table)
    {
        var lines = new List<string>();
        string cur = null; var names = new List<string>();
        foreach (var f in _fields)
        {
            if (f.Table != table) continue;
            if (f.Group != cur)
            {
                if (cur != null) lines.Add("── " + cur + "：" + string.Join(" / ", names));
                cur = f.Group; names.Clear();
            }
            names.Add(f.Name);
        }
        if (cur != null) lines.Add("── " + cur + "：" + string.Join(" / ", names));
        return lines;
    }
}
