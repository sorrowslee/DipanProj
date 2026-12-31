using UnityEngine;
using System.Collections.Generic;
using Dipan.Data;

/// <summary>
/// 載入 <c>Assets/Data/WeaponTable.csv</c>、把 RecipeID 解析成 <see cref="RecipeEntry"/> 參照、載入子彈圖／光束素材。
/// 2026-08-26 起依表頭名稱取值（<see cref="CsvTable"/>），欄位可分群重排；每列走 <see cref="BuildWeapon"/>，
/// 武器效果模擬面板也用同一條路（<see cref="CreateTransient"/>）。
/// </summary>
public class WeaponManager : MonoBehaviour
{
    public TextAsset WeaponCSV;
    public RecipeManager RecipeManager;
    public GameObject BulletPrefab;
    /// <summary>目前武器的 WeaponTable ID；<b>0 = 沒有裝備武器</b>（此時 <see cref="GetCurrentWeapon"/> 回 null，玩家不能攻擊）。
    /// 由 <c>PlayerController.OnInventoryChanged</c> 依背包武器欄設定——裝備哪把就是哪把、卸下就回 0。</summary>
    public int CurrentWeaponID = 0;

    private Dictionary<int, WeaponData> _weapons = new Dictionary<int, WeaponData>();
    private readonly Dictionary<int, WeaponData> _recipeToWeapon = new Dictionary<int, WeaponData>(); // RecipeID → 使用該配方的武器（取最低 ID 那把）
    private List<int> _weaponIDs = new List<int>();   // 載入後排序保留；目前無人讀取（E 鍵循環切換移除後），留著供之後做武器圖鑑/除錯用
    private WeaponData _currentWeapon;

    /// <summary>所有武器（唯讀，原始表格資料）。給武器效果模擬面板「載入既有武器來改」用。</summary>
    public IReadOnlyDictionary<int, WeaponData> All => _weapons;

    /// <summary>
    /// **武器工坊（武器效果模擬）用的覆蓋**：不為 null 時 <see cref="GetCurrentWeapon"/> 一律回它（不看背包裝的是哪把），
    /// 所以 PlayerController 的全部發射路徑（離散／雷射／佛光／集氣）都會拿模擬武器去打。
    /// **鑲嵌照樣生效**：它跟正常武器一樣會過 <see cref="AbilityResolver"/>（作者要在模擬時真的去鍛造鑲珠子測），
    /// 珠子一變 <see cref="RefreshLoadout"/> 就重算。設回 null 就恢復正常。由 Assets/Editor/WeaponWorkbench.cs 設定；一般遊戲流程不要碰。
    /// </summary>
    public WeaponData SimulationOverride
    {
        get => _simBase;
        set { _simBase = value; RefreshCurrentWeapon(); }
    }
    private WeaponData _simBase;       // 工坊交進來的原始模擬武器
    private WeaponData _simResolved;   // 套完玩家鑲嵌後的模擬武器（真正被拿去打的那份）

    /// <summary>
    /// **劇情武器覆寫**（2026-09-23，給新手夢境教學）：不為 0 時 <see cref="GetCurrentWeapon"/> 回這把（WeaponTable ID），
    /// 不看背包武器欄。**不動背包、不進存檔**——清掉覆寫就等於「收回武器」，玩家原本裝的那把自動回來。
    /// <para>優先序：工坊模擬（<see cref="SimulationOverride"/>）＞ 劇情覆寫 ＞ 背包武器欄。
    /// 工坊排最前面是刻意的：在夢境裡開工坊調夢境武器時，工坊的值才看得到。</para>
    /// <para>⚠ 請走 <c>PlayerController.SetScriptedWeapon</c>，別直接呼叫 <see cref="SetScriptedOverride"/>——
    /// 換武器時玩家身上還開著的雷射／佛光／連擊要一起收掉，那段在 PlayerController。</para>
    /// </summary>
    public int ScriptedOverrideId => _scriptedId;
    private int _scriptedId;
    private WeaponData _scriptedResolved;

    /// <summary>設定／清除劇情武器覆寫（0 ＝ 清除）。ID 在表裡找不到時會印錯並視同清除。</summary>
    public void SetScriptedOverride(int weaponId)
    {
        _scriptedId = Mathf.Max(0, weaponId);
        RefreshCurrentWeapon();
    }

    void Start()
    {
        LoadWeapons();
        // 這裡刻意「不」指定任何初始武器：沒有裝備武器就是沒有武器，按攻擊不該有反應。
        // （2026-07-27 前這裡會強制帶上武器表最高 ID，導致玩家一開場、或卸下裝備後仍能攻擊。）
        // 實際武器由 PlayerController 依背包武器欄呼叫 SwitchWeapon 設定；它在訂閱背包事件後會立刻做一次初始同步，
        // 讀檔還原也會經由 InventorySystem.RestoreState 結尾的 Raise() 走到同一條路，所以這裡不需要預設值。
        RefreshCurrentWeapon();
    }

    public WeaponData GetCurrentWeapon()
    {
        return _simResolved ?? _scriptedResolved ?? _currentWeapon;
    }

    public void SwitchWeapon(int weaponID)
    {
        CurrentWeaponID = weaponID;
        RefreshCurrentWeapon();
    }

    /// <summary>
    /// 「玩家專屬」的武器解析器：把武器表上的原始資料 → 套上玩家身上所有裝備/鑲嵌給的能力 → 回傳一份拷貝。
    /// 由 PlayerController 在 Start 掛上（見 <see cref="PlayerAbilities"/>）。
    ///
    /// ⚠ 只作用在 <see cref="GetCurrentWeapon"/> 這條路——<see cref="GetWeapon"/> 一律回原始資料，
    /// 所以怪物（MonsterWeaponUser 走 GetWeapon）不會吃到玩家的鑲嵌加成。
    /// </summary>
    public static System.Func<WeaponData, WeaponData> AbilityResolver;

    /// <summary>關掉 Domain Reload 後 static 不會歸零，進 Play 時由 PlayModeStaticReset 呼叫。</summary>
    public static void ResetForPlayMode() => AbilityResolver = null;

    /// <summary>
    /// 鑲嵌內容變了但武器沒換時呼叫，重新解析一次目前武器。
    /// （只比武器 ID 會漏掉這種情況——珠子換了，ID 完全沒變。）
    /// </summary>
    public void RefreshLoadout() => RefreshCurrentWeapon();

    // 註：原本這裡有 SwitchToPreviousWeapon()（E 鍵循環切換整張武器表），
    // 已於 2026-07-27 移除——武器一律由背包武器欄決定，不再有繞過裝備的切換途徑。

    public WeaponData GetWeapon(int id)
    {
        // id <= 0 = 「沒有裝備武器」，是正常狀態而非錯誤 → 安靜回 null，不要洗 Console。
        if (id <= 0) return null;

        if (_weapons.TryGetValue(id, out WeaponData weapon))
            return weapon;

        Debug.LogError($"[WeaponTable] 找不到武器 ID {id}。");
        return null;
    }

    // 取「使用指定配方的武器」（落雷模式接 SubRecipeID 連鎖時，用連鎖配方對應的武器外觀/傷害）。找不到回 null。
    public WeaponData GetWeaponByRecipeID(int recipeID)
    {
        return _recipeToWeapon.TryGetValue(recipeID, out WeaponData w) ? w : null;
    }

    private void RefreshCurrentWeapon()
    {
        var baseWeapon = GetWeapon(CurrentWeaponID);
        // 玩家的能力容器在這裡把「表格資料」解析成「這個角色現在實際的武器」。
        // 沒掛解析器（例如編輯器測試場景）就照原樣用，行為與加入鑲嵌系統前一致。
        _currentWeapon = (AbilityResolver != null && baseWeapon != null) ? AbilityResolver(baseWeapon) : baseWeapon;
        // 模擬武器同樣套一次玩家的鑲嵌（工坊：真鑲珠子也要對模擬武器有效）
        _simResolved = (AbilityResolver != null && _simBase != null) ? AbilityResolver(_simBase) : _simBase;
        // 劇情覆寫（夢境武器）也照樣過能力容器——與背包武器同一條路，身上的裝備／珠子一樣有效。
        var scriptedBase = _scriptedId > 0 ? GetWeapon(_scriptedId) : null;
        _scriptedResolved = (AbilityResolver != null && scriptedBase != null) ? AbilityResolver(scriptedBase) : scriptedBase;
    }

    /// <summary>
    /// 用「欄名 → 值」臨時建一把武器（**不會**登記進表；給武器效果模擬面板用）。
    /// <paramref name="recipe"/> 可以是表裡的配方或 <see cref="RecipeManager.CreateTransient"/> 做出來的臨時配方。
    /// </summary>
    public WeaponData CreateTransient(IReadOnlyDictionary<string, string> fields, RecipeEntry recipe, List<string> problems)
    {
        var w = BuildWeapon(fields, recipe, problems);
        LoadVisuals(w);
        return w;
    }

    private void LoadWeapons()
    {
        _weapons.Clear(); _recipeToWeapon.Clear(); _weaponIDs.Clear();
        if (WeaponCSV == null)
        {
            Debug.LogError("[WeaponTable] Inspector 的 WeaponCSV 沒有指定。");
            return;
        }
        if (BulletPrefab == null)
        {
            Debug.LogError("[WeaponTable] WeaponManager 的 BulletPrefab 沒有指定。");
            return;
        }

        var table = CsvTable.Parse(WeaponCSV.text, "WeaponTable");
        table.Require("ID", "Name", "Damage", "RecipeID");
        foreach (var err in table.Errors) Debug.LogError(err);
        var unknown = table.UnknownColumns(WeaponModeSpec.ColumnNames(FieldTable.Weapon));
        if (unknown.Count > 0)
            Debug.LogWarning($"[WeaponTable] 表頭有程式不認得的欄位（會被忽略）：{string.Join(", ", unknown)}。");

        var problems = new List<string>();
        foreach (var row in table.Rows)
        {
            problems.Clear();
            int recipeId = row.GetInt("RecipeID", 0);
            RecipeEntry recipe = (RecipeManager != null) ? RecipeManager.GetRecipe(recipeId) : null;
            var weapon = BuildWeapon(row.ToDictionary(), recipe, problems);
            if (weapon.ID <= 0)
            {
                Debug.LogError($"[WeaponTable] 第 {row.Line} 行的 ID 不是正整數，已略過。");
                continue;
            }
            foreach (var p in problems)
            {
                string msg = $"[WeaponTable] 武器 {weapon.ID}「{weapon.Name}」（第 {row.Line} 行）：{p}";
                if (p.StartsWith("[Error]")) Debug.LogError(msg); else Debug.LogWarning(msg);
            }
            LoadVisuals(weapon);

            _weapons[weapon.ID] = weapon;
            _weaponIDs.Add(weapon.ID);
            if (!_recipeToWeapon.ContainsKey(weapon.RecipeID))
                _recipeToWeapon[weapon.RecipeID] = weapon;   // 同配方多把武器時，取先載入（最低 ID）那把
        }

        _weaponIDs.Sort();
        Debug.Log($"[WeaponTable] 載入 {_weapons.Count} 把武器。");
    }

    /// <summary>從「欄名 → 值」建一把武器的資料（不載圖）。CSV 與模擬面板共用。</summary>
    private WeaponData BuildWeapon(IReadOnlyDictionary<string, string> f, RecipeEntry recipe, List<string> problems)
    {
        string S(string col) => (f != null && f.TryGetValue(col, out var v) && !string.IsNullOrWhiteSpace(v)) ? v.Trim() : "";

        var weapon = new WeaponData();
        weapon.ID = CsvFieldParse.Int(S("ID"), 0);
        weapon.Name = S("Name");
        weapon.Damage = CsvFieldParse.Float(S("Damage"), 10f);   // 留空＝10（×10：2026-11-17）
        weapon.RecipeID = CsvFieldParse.Int(S("RecipeID"), 0);
        weapon.ManaCost = CsvFieldParse.Float(S("ManaCost"), 10f);   // 留空 = 10（×10：2026-11-17；見 readme/COMBAT.md）

        weapon.WeaponSpritePath = S("WeaponSpritePath");
        weapon.SpriteAngleOffset = CsvFieldParse.Float(S("SpriteAngleOffset"), 0f);
        weapon.FlipYWhenLeft = CsvFieldParse.Bool(S("FlipYWhenLeft"), false);
        weapon.HitEffectAlignBullet = CsvFieldParse.Bool(S("HitEffectAlignBullet"), false);
        // 只對「命中特效播在命中物上」的模式有效（子彈／環繞／迴旋／雷射／連鎖／近戰）；拋物線落地、法陣、落雷的命中特效播在落點、
        // 呼叫端不知道打到誰，讀進來會變成永遠不播——所以無效模式直接不讀（同 RecipeEntry「無效欄不讀」的原則）。
        weapon.HitEffectEnemyOnly = WeaponModeSpec.IsEffective(recipe != null ? recipe.Mode : WeaponMode.Normal, "HitEffectEnemyOnly")
                                    && CsvFieldParse.Bool(S("HitEffectEnemyOnly"), false);
        // 近戰揮擊刀光樣式：只有 Melee 讀（其他模式填了也不讀，載入時 Warning）
        weapon.SlashStyle = WeaponModeSpec.IsEffective(recipe != null ? recipe.Mode : WeaponMode.Normal, "SlashStyle")
                            ? Mathf.Max(0, CsvFieldParse.Int(S("SlashStyle"), 0)) : 0;
        weapon.WeaponAniPath = S("WeaponAniPath");
        weapon.WeaponAniNumber = CsvFieldParse.Int(S("WeaponAniNumber"), 0);
        weapon.AnimFPS = CsvFieldParse.Float(S("AnimFPS"), 0f);
        weapon.BulletScale = CsvFieldParse.Float(S("BulletScale"), 1f);

        // 光束外觀：BeamFxTable 的 ID（留空＝預設光束）＋命中寬度（2026-11-18，DipanVfx）
        weapon.BeamFxID = CsvFieldParse.Int(S("BeamFxID"), 0);
        weapon.BeamWidth = CsvFieldParse.Float(S("BeamWidth"), 0.5f);

        // 一次性特效 ID（引用 VfxTable）；留空 / 0 = 不觸發
        weapon.FireEffectID = CsvFieldParse.Int(S("FireEffectID"), 0);
        weapon.HitEffectID = CsvFieldParse.Int(S("HitEffectID"), 0);
        weapon.HitBurstID = CsvFieldParse.Int(S("HitBurstID"), 0);
        weapon.TrailEffectID = CsvFieldParse.Int(S("TrailEffectID"), 0);
        weapon.TrailSpikeID = CsvFieldParse.Int(S("TrailSpikeID"), 0);
        weapon.TrailBurstID = CsvFieldParse.Int(S("TrailBurstID"), 0);
        weapon.FlameStyleID = CsvFieldParse.Int(S("FlameStyleID"), 0);
        weapon.SpiritFxID = CsvFieldParse.Int(S("SpiritFxID"), 0);
        weapon.SummonEffectID = CsvFieldParse.Int(S("SummonEffectID"), 0);

        WeaponMode wmode = recipe != null ? recipe.Mode : WeaponMode.Normal;
        // 結束爆炸特效／子彈外觀樣式：只有 Normal 讀（2026-12-16 太歲彈）。不認得的樣式照樣讀進來，發射時當一般子彈。
        if (WeaponModeSpec.IsEffective(wmode, "BulletStyle"))
        {
            weapon.BlastEffectID = Mathf.Max(0, CsvFieldParse.Int(S("BlastEffectID"), 0));
            weapon.BulletStyle = S("BulletStyle");
            if (weapon.BulletStyle.Length > 0 && !FleshBallVisual.IsKnownStyle(weapon.BulletStyle) && !ClawWaveShot.IsKnownStyle(weapon.BulletStyle)
                && !SwarmTideShot.IsKnownStyle(weapon.BulletStyle))
                problems?.Add($"BulletStyle「{weapon.BulletStyle}」不認得（目前只有 {FleshBallVisual.StyleName}／{ClawWaveShot.StyleName}／{SwarmTideShot.StyleName}），會當一般子彈。");
        }
        // 浮游本體：只有 Familiar 讀（其他模式填了也不讀，載入時 Warning——同「無效欄不讀」原則）
        if (WeaponModeSpec.IsEffective(wmode, "FamiliarVfxId"))
        {
            weapon.FamiliarVfxId = Mathf.Max(0, CsvFieldParse.Int(S("FamiliarVfxId"), 0));
            weapon.FamiliarSize = Mathf.Clamp(CsvFieldParse.Float(S("FamiliarSize"), 0.8f), 0.05f, 10f);
            weapon.FamiliarSpin = Mathf.Clamp(CsvFieldParse.Float(S("FamiliarSpin"), 60f), -720f, 720f);
        }
        // 頭頂投彈的投彈者外型：只有 Overhead 讀
        if (WeaponModeSpec.IsEffective(wmode, "DropperSize"))
        {
            weapon.DropperStyle = S("DropperStyle");
            weapon.DropperVfxId = Mathf.Max(0, CsvFieldParse.Int(S("DropperVfxId"), 0));
            weapon.DropperSize = Mathf.Clamp(CsvFieldParse.Float(S("DropperSize"), 1.1f), 0.1f, 10f);
        }
        // 連鎖飛劍樣式：只有 Chain 讀（2026-12-07）。不認得的樣式照樣讀進來，發射時 ChainBladeStrike 會警告並退回瞬發閃電。
        if (WeaponModeSpec.IsEffective(wmode, "ChainBladeStyle"))
        {
            weapon.ChainBladeStyle = S("ChainBladeStyle");
            if (weapon.ChainBladeStyle.Length > 0 && !ChainBladeStrike.IsKnownStyle(weapon.ChainBladeStyle))
                problems?.Add($"ChainBladeStyle「{weapon.ChainBladeStyle}」不認得（新樣式加在 ChainBladeStrike.Styles），會退回瞬發閃電。");
        }
        // 黑色雷射樣式：只有 Laser 讀（2026-12-08，死氣波）。不認得的樣式照樣讀進來，DeathBeamVisual 會退回 DeathSkull。
        if (WeaponModeSpec.IsEffective(wmode, "LaserStyle"))
        {
            weapon.LaserStyle = S("LaserStyle");
            if (weapon.LaserStyle.Length > 0 && !DeathBeamVisual.IsKnownStyle(weapon.LaserStyle))
                problems?.Add($"LaserStyle「{weapon.LaserStyle}」不認得（新樣式加在 DeathBeamVisual.Styles），會用 DeathSkull。");
        }

        weapon.Recipe = recipe;
        weapon.BulletPrefab = BulletPrefab;

        if (recipe == null)
            problems?.Add($"[Error] RecipeID={weapon.RecipeID} 在 RecipeTable 找不到。");
        else if (problems != null && f != null)
            problems.AddRange(WeaponModeSpec.Validate(recipe.Mode, f, FieldTable.Weapon));

        return weapon;
    }

    /// <summary>依模式載入子彈圖／序列圖／光束素材。</summary>
    private void LoadVisuals(WeaponData weapon)
    {
        var recipe = weapon.Recipe;
        WeaponMode mode = recipe != null ? recipe.Mode : WeaponMode.Normal;

        if (!string.IsNullOrEmpty(weapon.WeaponAniPath) && weapon.WeaponAniNumber > 0)
        {
            var sprites = new Sprite[weapon.WeaponAniNumber];
            bool allLoaded = true;
            for (int fr = 0; fr < weapon.WeaponAniNumber; fr++)
            {
                string framePath = $"{weapon.WeaponAniPath}_{(fr + 1):D2}";
                sprites[fr] = Resources.Load<Sprite>(framePath);
                if (sprites[fr] == null)
                {
                    Debug.LogWarning($"[WeaponTable] 武器「{weapon.Name}」的序列圖 '{framePath}' 找不到。");
                    allLoaded = false;
                }
            }
            weapon.WeaponSprites = sprites;
            weapon.WeaponSprite = (allLoaded && sprites.Length > 0) ? sprites[0] : null;
        }
        else if (mode == WeaponMode.Laser)
        {
            // 雷射武器的外觀是 BeamFxTable 的程序光束（或火焰噴射器的火焰），不需要 WeaponSprite
        }
        else if (!string.IsNullOrWhiteSpace(weapon.WeaponSpritePath))
        {
            Sprite sprite = Resources.Load<Sprite>(weapon.WeaponSpritePath);
            if (sprite != null)
                weapon.WeaponSprite = sprite;
            else
                Debug.LogWarning($"[WeaponTable] 武器「{weapon.Name}」的子彈圖 Resources 路徑 '{weapon.WeaponSpritePath}' 找不到。");
        }
        // WeaponSpritePath 留空且非動畫 = 隱形子彈（例如地刺，只靠 TrailEffectID 沿路種刺），不需飛行圖
    }
}
