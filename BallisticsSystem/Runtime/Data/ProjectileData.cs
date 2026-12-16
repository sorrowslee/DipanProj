using System.Collections.Generic;

namespace Sorrows.Ballistics
{
    public class ProjectileData
    {
        public float Speed = 10f;
        public float Radius = 0.1f;
        /// <summary>存活秒數；&lt; 0（例如 -1）表示不因時間銷毀。</summary>
        public float LifeTime = 3f;
        public float RotationSpeed = 0f;
        public float FireInterval = 0.2f;
        /// <summary>穿透次數；&lt; 0（例如 -1）表示無限穿透。</summary>
        public int PierceCount = 0;

        public bool HasBounce;
        public int MaxBounces = 3;
        /// <summary>每反彈一次速度乘多少（2026-12-16 太歲彈：越撞越快）。1＝不變（舊行為）。</summary>
        public float BounceSpeedMul = 1f;
        /// <summary>反彈加速的上限：最快到「出生速度 × 這個」。</summary>
        public float BounceSpeedCap = 2f;
        /// <summary>同一個目標隔多久可以再被打一次（秒）；0＝一輩子只打一次（舊行為）。見 <see cref="BulletInstance.RehitInterval"/>。</summary>
        public float RehitInterval = 0f;

        public bool HasHoming;
        public float HomingTurnSpeed = 180f;
        /// <summary>追蹤的索敵半徑（世界單位）。預設 50＝全場鎖最近的（舊行為）。
        /// &lt; 50 時改成「只追這個半徑內的、在最近 3 隻裡隨機挑」——一群子彈會分散咬不同的怪（2026-11-09，萬魂鬼手）。</summary>
        public float HomingRadius = HomingBehavior.DefaultAcquireRadius;

        /// <summary>飄移幅度（度）：&gt; 0 時子彈左右蛇行（<see cref="WanderBehavior"/>）。0＝直飛。</summary>
        public float WanderAngle = 0f;

        public bool HasSplit;
        public SplitTiming Timing;
        public int SplitCount = 3;
        public float SpreadAngle = 60f;
        public ProjectileData SubProjectileData;

        public bool IsOrbital;
        public float OrbitalRadius = 2f;
        public int OrbitalCount = 3;

        public bool IsParabolic;
        /// <summary>拋物線專用：飛行秒數——不論遠近都飛這麼久才落地（2026-08-26 起獨立欄位，原本借用 Speed）。</summary>
        public float FlightTime = 1f;
        public float ArcHeight = 2f;
        /// <summary>拋物線專用：落點隨機半徑（世界單位）。實際落點 = 目標點 + Random.insideUnitCircle * 此半徑。</summary>
        public float LandingScatterRadius = 0f;
        /// <summary>拋物線專用：落地後再往前彈幾下才炸（2026-12-10，慾望地獄）。0＝一落地就炸（舊行為）。見 <see cref="ParabolicBehavior"/>。</summary>
        public int GroundBounces = 0;
        /// <summary>拋物線專用：第一下彈多遠（世界單位），之後每下減半。</summary>
        public float GroundBounceDistance = 1f;

        // ── 雷射光束（持續掃射型）。與 IsOrbital / IsParabolic 互斥。 ──
        public bool IsLaser;
        /// <summary>傷害節拍（秒）：光束每 N 秒對當下掃到的所有目標各結算一次傷害。&lt;= 0 視為每幀結算。</summary>
        public float DotInterval = 0.5f;
        /// <summary>光束最大射程（世界單位）。Speed / LifeTime 對光束無意義，改用此欄位限制長度。</summary>
        public float BeamRange = 20f;

        /// <summary>軌跡點間距（世界單位）：&gt; 0 時，子彈每飛 TrailStep 距離就觸發一次 OnTrailPoint（主遊戲沿路種特效，如地刺）。0 = 無軌跡。</summary>
        public float TrailStep = 0f;

        public List<IBulletBehavior> CreateBehaviors()
        {
            var list = new List<IBulletBehavior>();
            if (HasBounce) list.Add(new BounceBehavior(MaxBounces, BounceSpeedMul, BounceSpeedCap));
            if (HasSplit) list.Add(new SplitBehavior(SubProjectileData, SplitCount, SpreadAngle, Timing));
            if (RotationSpeed != 0) list.Add(new RotationBehavior(RotationSpeed));
            if (HasHoming) list.Add(new HomingBehavior(HomingTurnSpeed, HomingRadius));
            if (WanderAngle > 0f) list.Add(new WanderBehavior(WanderAngle));   // 放在追蹤之後：先轉向目標、再疊上擺盪
            if (IsOrbital) list.Add(new OrbitalBehavior(OrbitalRadius, Speed));
            // 拋物線：FlightTime = 飛行秒數，不論遠近都飛這麼久才落地（Speed 對拋物線無意義）
            if (IsParabolic) list.Add(new ParabolicBehavior(ArcHeight, FlightTime, GroundBounces, GroundBounceDistance));
            return list;
        }
    }

    public enum SplitTiming { OnSpawn, OnDeath, OnHit }
}
