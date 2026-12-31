using UnityEngine;
using Sorrows.Ballistics;

public class WeaponData
{
    public int ID;
    public string Name;
    public float Damage;
    public float ManaCost = 10f;  // 發射消耗的魔力（離散武器每發；雷射/佛光每秒）。留空 = 10（×10：2026-11-17）。見 readme/COMBAT.md
    public int RecipeID;
    public string WeaponSpritePath;
    public float SpriteAngleOffset;
    public bool FlipYWhenLeft;          // 往左飛時上下翻轉子彈圖（有上下之分的圖用，例：引魂幡鬼頭）
    public bool HitEffectAlignBullet;   // 命中特效跟子彈同角度／同翻轉（有方向性的命中圖用，例：餓鬼牙符往哪飛就往哪咬）
    public int SlashStyle;              // 近戰揮擊刀光樣式（0＝不畫、走舊行為；1＝血月三爪）。見 MeleeSlashFx
    public bool HitEffectEnemyOnly;     // 命中特效只在打到怪時播（打牆／可破壞地上物不播；血花這類圖用，例：血滴子）。只對有「命中對象」的模式有效，見 WeaponModeSpec

    public string WeaponAniPath;
    public int WeaponAniNumber;
    public float AnimFPS;
    public float BulletScale = 1f;
    // 單次施放的視覺倍率快照；一般射擊為 1，完整集氣射擊為 2。
    public float CastVisualScale = 1f;

    // ── 光束外觀（雷射／連鎖／掃射；2026-11-18 起由 DipanVfx 的 BeamFxTable 決定，見 readme/DIPAN_VFX.md §4d）──
    public int BeamFxID;                   // BeamFxTable ID；0 / 留空 = 預設光束（BeamFxDatabase.DefaultId）
    public float BeamWidth = 0.5f;         // 光束命中寬度（外觀寬＝這個 × BeamFxTable 的 WidthMul）

    // ── 一次性特效（VFX）ID，引用 VfxTable；0 / 留空 = 不觸發 ──
    public int FireEffectID;   // 發射時在玩家身上播放（朝瞄準方向）
    public int HitEffectID;    // 子彈／光束命中怪物、障礙物、拋物線落地時，在命中點播放
    public int HitBurstID;     // 命中／落地時炸一次 shader 爆炸（ExplosionTable；2026-11-18，DipanVfx）。拋物線落地＝畫在真正的傷害半徑上；0 = 不炸
    public int TrailEffectID;  // 沿子彈飛行路徑每隔 TrailStep 距離種一個 VfxTable 特效（雷射的火焰柱也走這個）
    public int TrailSpikeID;   // 沿子彈飛行路徑每隔 TrailStep 距離從地底刺出一組尖刺（GroundSpikeTable；2026-11-17 取代舊的地刺序列圖）
    public int SpiritFxID;     // 靈獸外觀（SpiritFxTable；2026-11-19，DipanVfx）。Mode=Spirit 必填
    public int FlameStyleID;   // 子彈身上燒一團 shader 火（FlameTable；2026-11-18，DipanVfx）。火不跟子彈旋轉、依速度往後拖；0 = 不燒
    public int TrailBurstID;   // 沿子彈路徑每隔 TrailStep 噴一次 ExplosionTable 的爆炸（2026-12-16 太歲彈：只開煙層＝滾動揚起的塵土）；0 = 不噴
    public int BlastEffectID;  // 只有 Normal（2026-12-16 太歲彈）：配方 AreaRadius>0 的子彈結束爆炸時播的 VfxTable 特效；大小＝表的 Scale × 爆炸半徑
    public string BulletStyle;  // 只有 Normal（2026-12-16 太歲彈）：空＝一般子彈；FleshBall＝貼地滾動的肉球（FleshBallVisual）；ClawWave＝墜神爪衝擊波（ClawWaveShot，2026-12-22）；SwarmTide＝噬界蟲潮（SwarmTideShot，2026-12-31）
    public int SummonEffectID; // 召喚型武器：在每個生怪點播放一次，特效播完才生怪；0 / 留空 = 不播、立即生怪

    // ── 浮游本體（只有 Mode=Familiar 讀；見 WeaponFamiliar）──
    public int FamiliarVfxId;          // 本體外觀（VfxTable ID，該列 Loop=1、Duration=-1）。0 = 沒有本體 ⇒ 不運作
    public float FamiliarSize = 0.8f;  // 單顆本體顯示高度（世界單位，再乘血統體型）
    public float FamiliarSpin = 60f;   // 繞行轉速（度/秒，正＝逆時針）

    // ── 頭頂投彈的投彈者（只有 Mode=Overhead 讀；見 OverheadDrop）──
    public string DropperStyle;        // shader 樣式（TaotieInk＝水墨饕餮幽靈）；有填優先
    public int DropperVfxId;           // DropperStyle 留空時用的 VfxTable 序列特效（Loop=1）
    public float DropperSize = 1.1f;   // 投彈者顯示高度（世界單位）

    // ── 連鎖飛劍（只有 Mode=Chain 讀；見 ChainBladeStrike，2026-12-07 誅魔之刃）──
    public string ChainBladeStyle;     // 空＝瞬發連鎖閃電（原本）；BlackSword＝黑劍本身在怪物間逐隻貫穿跳躍、路徑留黑色閃電

    // ── 黑色雷射（只有 Mode=Laser 讀；見 DeathBeamVisual，2026-12-08 死氣波）──
    public string LaserStyle;          // 空＝照 BeamFxID 走 DipanVfx BeamVisual（原本）；DeathSkull＝黑芯死氣光束＋旁邊浮出骷髏

    public RecipeEntry Recipe;
    public GameObject BulletPrefab;
    public Sprite WeaponSprite;
    public Sprite[] WeaponSprites;
}
