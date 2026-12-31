using Dipan.Vfx;
using UnityEngine;

/// <summary>
/// 已關閉 Domain Reload（EditorSettings 的 Enter Play Mode Options，換取「按 Play 幾乎瞬間」）後，
/// C# 的 <c>static</c> 不會在每次進入 Play 時自動歸零 —— 上一輪 Play 的殘留（旗標、快取、<b>static 事件訂閱</b>…）
/// 會讓「第二次以後的 Play」行為異常（最典型：static 事件累積訂閱者＝重複觸發 / 呼叫到已銷毀物件；
/// 抑制旗標殘留＝進場黑畫面 / 載錯進度）。
///
/// 這支在每次進入 Play 的**最早期**（SubsystemRegistration，早於任何場景與 bootstrap）把會出問題的 static 統一重置。
/// build 每次是全新程序、本來就乾淨，這段等於無害的 no-op。
///
/// 注意：**只重置「純 C# 的可變 static」**（集合／旗標／事件／快取）。
/// UnityEngine.Object 的 static 快取（程序生成的 sprite/texture 等）靠既有的 `if (x == null) x = Build()` 慣例會自動重建
/// （Unity 對已銷毀物件的 `== null` 回 true），不需要在這裡處理。
/// 若之後又踩到「第二次 Play 才出現」的殘留，把該類別的 static 加進這裡清即可。
///
/// ⚠ <b>上面那條「== null 自動重建」的慣例，對「陣列／集合型」的 UnityEngine.Object 快取不成立。</b>
/// 停止 Play 被銷毀的是<b>容器裡的元素</b>，容器本身（`Sprite[]`、`List&lt;Sprite&gt;`、`Dictionary&lt;_, Sprite&gt;`）
/// 是純 C# 物件、<b>永遠不會變 null</b> → `if (arr == null) arr = Load()` 不會觸發，第二次 Play 拿到一整包已銷毀的物件
/// （症狀：該素材整組不見／變白塊，且只有第二次以後的 Play 會出現）。
/// 兩種解法擇一：
///   (a) 在該類別自己判元素，例：`if (arr == null || arr.Length == 0 || arr[0] == null) arr = Load();`
///       —— 見 <c>SegmentedLightningColumn.IsStale</c>（2026-07-27 修）。
///   (b) 在本檔明確把該 static 設回 null。
/// <b>新增任何「陣列／集合型的 UnityEngine.Object static 快取」時，務必照上面其中一種處理。</b>
/// </summary>
public static class PlayModeStaticReset
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset()
    {
        // 流程 / 抑制旗標：回到乾淨預設，之後由各 bootstrap（GameFlowBootstrap / DevQuickStart）依情境設定。
        // 殘留這些會造成「dev 直接進關卡時 SuppressAutoStart 還是上一輪的 true → MapManager 不啟動 → 全黑」。
        MapManager.SuppressAutoStart = false;
        MapManager.DevStartMapId = 0;
        MapManager.DevStartModuleOverride = null;
        Dipan.Save.SaveManager.SuppressAutoLoad = false;
        Dipan.Save.SaveManager.DevFreshCharacter = false;
        Dipan.Save.SaveManager.DevPreClearedModules = null;
        Dipan.Flow.GameFlowManager.TitleFlowEnabled = true;

        // 觸發鏈：清 static 集合／快取／**事件訂閱**（OnTriggerFired 跨 Play 會累積 → 重複觸發、呼叫到已銷毀的 TutorialManager 等）。
        TriggerChain.ResetForPlayMode();
        CompanionService.ResetForPlayMode();           // 劇本同伴清單（血狂之爭）
        AppearCondition.ResetForPlayMode();            // 通用條件（conditions）：清「看不懂的條件只警告一次」的記錄
        Dipan.Progress.BloodlineMemoryRecords.ResetForPlayMode();   // 燃燈記憶的帳號層紀錄（memory.json 快取＋事件訂閱）
        Dipan.Memory.MemoryTables.ResetForPlayMode();              // 燃燈記憶的版型表／各系列設定表

        // 素材庫單例：走「執行期從 StreamingAssets 載入的 Texture/Sprite」的懶漢單例——static 快取會回傳
        // 上一輪 Play 結束時被銷毀的 sprite → 角色/怪物只剩影子、劇情圖/立繪變空白。丟掉單例，下次存取重載乾淨的圖。
        PlayerSpriteLibrary.ResetForPlayMode();
        ChainBladeStrike.ResetForPlayMode();           // 連鎖劍氣的共用材質／貼圖快取
        DeathBeamVisual.ResetForPlayMode();            // 黑色雷射（死氣波）的共用材質／骷髏圖快取
        MonsterSpriteLibrary.ResetForPlayMode();
        CharacterMipBias.ResetForPlayMode();           // 【過渡期】角色取樣密度對齊背景（登記表＋場景密度）
        CharacterEnvFusion.ResetForPlayMode();         // 角色環境融合（模式、場景量測結果）
        NpcDatabase.ResetForPlayMode();                // NPC 種類表（NpcTable.csv）
        ShadowAnchorTable.ResetForPlayMode();          // 影子錨點表（ShadowAnchorTable.csv）
        FamiliarTable.ResetForPlayMode();              // 隨從表（FamiliarTable.csv／FamiliarAnchorTable.csv）
        PetTable.ResetForPlayMode();                   // 寵物表（PetTable.csv，伊邪那美的白貓）
        StandTable.ResetForPlayMode();                 // 替身表（StandTable.csv，莫莉卡的報喪女妖）
        DropTable.ResetForPlayMode();                  // 掉落表（DropTable.csv）
        EquipAttributes.ResetForPlayMode();            // 裝備體系：「讀不到 GemTable 改用備援曲線」只警告一次的旗標
        Dipan.Inventory.ItemQuality.ResetForPlayMode();  // 品質系統：快取的 WeaponManager 參照（停 Play 後會變成已銷毀物件）與警告旗標
        GroundSpikeBurst.ResetForPlayMode();       // 地刺：物件池（停 Play 後池裡是已銷毀物件）、執行期材質
        LavaPillarBurst.ResetForPlayMode();        // 岩漿柱（地刺表 Style=Lava，2026-12-18）：物件池
        HellfireFx.ResetForPlayMode();             // 地獄火（地刺表／爆炸表 Style=Hellfire，2026-12-28）：共用網格清單
        GroundSpikeDatabase.ResetForPlayMode();    // 地刺設定表：進 Play 由 VfxManager.Awake 重新載入
        // DipanVfx 套件（2026-11-18，readme/DIPAN_VFX.md）：火焰／地上燃燒／火星的物件池與設定表、共用材質
        FlameVisual.ResetForPlayMode();
        FlameDatabase.ResetForPlayMode();
        GroundFireBurst.ResetForPlayMode();
        GroundFireDatabase.ResetForPlayMode();
        VfxEmbers.ResetForPlayMode();
        ExplosionBurst.ResetForPlayMode();
        ExplosionDatabase.ResetForPlayMode();
        TeleportFxDatabase.ResetForPlayMode();
        BeamFxDatabase.ResetForPlayMode();
        SpiritFxDatabase.ResetForPlayMode();      // 靈獸外觀表（SpiritBeast 不放池，沒有靜態狀態要清；VfxAssets.TextureLoader 只有地圖編輯器設）        // 光束外觀表（BeamVisual 本身不放池，沒有靜態狀態要清）
        SpiritTornado.ResetForPlayMode();         // 龍捲風型靈獸的程序剪影（烏鴉、黑羽；DontSave 貼圖，2026-12-14 夜鴉風暴）
        BloodSphereDatabase.ResetForPlayMode();
        BloodLotusDatabase.ResetForPlayMode();    // 血蓮花設定表（BloodLotusFx 不放池、播完自毀）   // 血球設定表（BloodSphereFx 不放池、播完自毀，沒有靜態狀態要清）
        ThunderPalmDatabase.ResetForPlayMode();   // 雷電巨掌設定表（ThunderPalmFx 不放池、播完自毀）
        RainCloudDatabase.ResetForPlayMode();     // 雨雲設定表（RainCloudFx 不放池、播完自毀）
        VfxAssets.ResetForPlayMode();
        PlayerBind.ResetForPlayMode();
        Dipan.UI.UIManager.ResetMenuLocksForPlayMode();
        CombatStats.ResetForPlayMode();                  // 玩家不死保護（新手夢境教學）   // 玩家選單鎖（新手夢境教學鎖背包/倉庫/鍛造/設定）                 // 束縛玩家（骨牢）：清掉 PlayerController.Bound
        MonsterCage.ResetForPlayMode();                // 骨牢（怪物端）：清掉「目前關著幾隻」的計數
        StatusEffectDatabase.ResetForPlayMode();       // 狀態效果表（StatusEffectTable.csv）：下次查詢重新載入
        StatusController.ResetForPlayMode();           // 狀態效果：static 事件訂閱（AnyChanged）
        StatusIcons.ResetForPlayMode();                // 狀態效果圖示：快取的 Sprite（停 Play 後是已銷毀物件）
        StatusSpec.ResetForPlayMode();                 // 狀態清單語法（名稱:等級;…）解析快取
        FactionRelations.ResetForPlayMode();           // 三方陣營劇本狀態（開戰/結盟）
        Dipan.Drama.DramaDatabase.ResetForPlayMode();
        Dipan.Drama.DramaTalkDatabase.ResetForPlayMode();
        Dipan.Drama.PortraitTable.ResetForPlayMode();

        // 傷害數字管理器：懶漢單例 + _quitting 守衛。停止 Play 的 OnApplicationQuit 會把 _quitting 設 true，
        // 沒 Domain Reload 就殘留 → 下次 Play 的 Instance 被擋成 null、頭上傷害數字消失。歸零解死結。
        DamageNumberManager.ResetForPlayMode();

        // 旗標登記表快取：丟掉上一輪載入的 flags.json，下次存取重讀。
        Dipan.MapRuntime.FlagRegistry.Reload();

        // 怪物登記表：清上一輪殘留（接觸傷害/友軍找目標靠它）。
        MonsterController.Active.Clear();

        // 資料表快取（provider 載入的靜態表）：清掉，下次存取重讀。
        // 尤其 Language——若曾在 provider 接好前載過一次會殘留空表，之後接好也不重載 → 字串全變 [lang:id]。
        Dipan.Localization.Language.ResetForPlayMode();
        Dipan.UI.ForgingPanel.ResetForPlayMode();   // 鍛造台的鎖定版本號（背包靠它輪詢重畫）
        Dipan.UI.SlotDragController.ResetForPlayMode();   // 拖放層的鎖定鉤子＋殘留的拖曳狀態
        Dipan.UI.TalkPanel.ResetForPlayMode();            // 立繪邊緣羽化材質（殘留＝上一輪已銷毀的 Material → 立繪變洋紅）
        SceneFxTable.ResetForPlayMode();
        ScreenFxTable.ResetForPlayMode();
        SegmentedLightningColumn.ResetForPlayMode();   // 拼接雷柱的 Sprite 快取（字典型，容器不會變 null）
        GroundCrackFx.ResetForPlayMode();              // 地面龜裂的共用白 sprite ＋ shader 快取
        MeleeSlashFx.ResetForPlayMode();               // 近戰刀光的共用白 sprite ＋ shader 快取
        HitStop.ResetForPlayMode();                    // 命中定格的常駐載體參考
        MapDepthSort.ResetForPlayMode();               // zOrder 超範圍的一次性警告旗標

        // 抽選系統的資料表（池登記表／各池基本表／血統表／血統系列表）＋血統系統的單例。
        // 四張表都是「provider 提供 TextAsset、載一次就快取」，殘留的話 provider 接好也不重載。
        Dipan.Gacha.GachaPoolTable.ResetForPlayMode();
        Dipan.Gacha.GachaRollTable.ResetForPlayMode();
        Dipan.Gacha.BloodlineTable.ResetForPlayMode();
        Dipan.Gacha.BloodlineSeriesTable.ResetForPlayMode();   // 血統系列表（表A：系列 → 三階段的反查索引）
        Dipan.Exchange.ExchangeTable.ResetForPlayMode();         // 兌換表（ExchangeTable.csv）
        Dipan.Exchange.ExchangeService.ResetForPlayMode();       // 兌換收藏的解析快取
        Dipan.Progress.ProofTable.ResetForPlayMode();            // 劇本證明表（ProofTable.csv）
        Dipan.Progress.ScriptRecords.ResetForPlayMode();         // 劇本紀錄：無存檔後備、這一趟新拿到的、OnProofClaimed 訂閱者
        Dipan.Gacha.BloodlineSystem.ResetForPlayMode();
        BloodlineBlackSun.ResetForPlayMode();   // 黑日的線稿幾何快取（2026-12-14）
        BloodlineFireDragon.ResetForPlayMode(); // 焚天龍影的影格表與貼圖參考計數（2026-12-28）
        BloodlineSwarm.ResetForPlayMode();      // 蟲龍捲的圖格表與貼圖參考計數（2026-12-30）
        SwarmTideField.ResetForPlayMode();      // 噬界蟲潮的共用畫面（2026-12-31）
        SwarmTideShot.ResetForPlayMode();       // 噬界蟲潮：子彈 → 哪一發的對照
        Dipan.Flow.DreamTutorialFlow.ResetForPlayMode();   // 新手夢境教學開場：單例參考＋IsPlaying 旗標
        Dipan.Gacha.BloodlineTransformFxRunner.ResetForPlayMode();   // 變身演出的 IsPlaying（殘留會鎖死背包熱鍵）
        Dipan.UI.BloodlineIntroPanel.ResetForPlayMode();             // 立繪揭示面板的 IsShowing（同上，殘留一樣鎖死熱鍵）
        Dipan.Localization.LocalizedArt.ResetForPlayMode();          // 「缺某語言的圖」只警告一次的名單（不清的話下一輪 Play 就不再提醒）

        // 能力珠鑲嵌（見 readme/GEM_SOCKET.md）
        Dipan.Inventory.ItemManager.ResetForPlayMode();   // 能力珠定義表快取（GemTable）
        Dipan.Inventory.ForgeSockets.ResetForPlayMode();  // 孔位除錯覆寫（DebugCount）
        WeaponManager.ResetForPlayMode();                 // 玩家專屬的武器解析器（static 委派，會指向上一輪的玩家）
        Dipan.UI.ItemIcons.ResetForPlayMode();            // 珠子疊圖的 Sprite 快取（字典型快取，容器不會變 null）
        Dipan.UI.IconFit.ResetForPlayMode();              // icon 內容邊界框快取（同樣是字典型的 Sprite 快取）

        // 劇情演出「隱藏主角」的開關：殘留成 true 的話，下一輪 Play 的 Hide() 會直接 return
        // ⇒ 主角再也藏不起來（要重開 Unity 才會好）。同一家族：BloodlineTransformFxRunner.IsPlaying。
        Dipan.Cutscene.PlayerVisibility.ResetForPlayMode();

        // 卍字進場特效的 IsPlaying：殘留成 true 的話，下一次進圖的等待鏈永遠卡在「等卍字播完」
        // ⇒ 進圖之後遊戲再也不開始（同家族：BloodlineTransformFxRunner.IsPlaying）。
        Dipan.Flow.LevelEnterManjiController.ResetForPlayMode();

        // 發光物登記表：清上一輪殘留（AtmosphereController 取最近發光地上物靠它）。
        LightSource.ClearAll();
    }
}
