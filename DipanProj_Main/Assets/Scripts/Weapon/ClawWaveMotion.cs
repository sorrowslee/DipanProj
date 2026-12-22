using System.Collections.Generic;
using UnityEngine;
using Sorrows.Ballistics;

/// <summary>
/// 墜神爪（武器表 <c>BulletStyle = ClawWave</c>，2026-12-22 芬里爾專武）的**飛行方式**：出手爆衝＋多道時的「箭形爪陣」。
/// 外觀在 <see cref="ClawWaveShot"/>；這支只管子彈怎麼動，拿掉外觀照樣一模一樣地打。
///
/// <para><b>出手爆衝</b>（作者 2026-12-22：放出去就結束很平淡 ⇒ 要有爽快感）：速度＝巡航 × (1 + (爆衝/巡航 − 1)·e^(−t/τ))，
/// 爆衝 18 H／秒、巡航 4.81 H／秒、τ 0.06 秒（H＝芬里爾身高）⇒ 前 0.1 秒衝約 1 H，0.75 秒總共約 4.4 H。
/// 巡航速度＝配方 <c>Speed</c>（只改大小、不改方向，追蹤照轉）。</para>
///
/// <para><b>箭形爪陣</b>（作者 2026-12-22：三道一起追蹤；中間那道最大、在前，兩側小一點、左右落後一點）：
/// 配方 <c>ParallelLv</c> ≥ 1 而且沒有「發射時分裂」時，最靠中間的那道是<b>領頭</b>（照常飛、追蹤、反彈），
/// 其他道不自己飛，每幀放到「領頭走過的路往回退 <see cref="FormationBack"/> × 第幾道」那一點、再往側邊偏自己的道距——
/// 所以整組一起轉彎、間距不變、不會交叉。領頭先結束（撞牆、穿透用完）後，其他道沿原路走完、再照最後的方向直飛。
/// 有發射時分裂（分裂珠）時退回一般平行彈（每道各自散開、各自追蹤），外觀也不分大小。</para>
/// </summary>
public static class ClawWaveMotion
{
    // ── 數字都以芬里爾的可見身高 H 為單位（模擬 tools/art/bloodline_Feralborn/fx/claw_impact_anim.py，H＝226px）──
    public const float RefH = 2.925f;              // 芬里爾可見身高（世界單位）＝1.95 × BodyScale 1.5
    public const float BurstOverCruise = 18f / 4.81f;
    public const float BurstTau = 0.06f;
    public const float FormationBack = 0.30f * RefH;   // 每往外一道落後多少（世界單位）
    public const float MidScale = 1.15f, SideScale = 0.85f;

    /// <summary>爆衝倍率（t＝出手後幾秒）。</summary>
    public static float BurstMul(float t) => 1f + (BurstOverCruise - 1f) * Mathf.Exp(-Mathf.Max(0f, t) / BurstTau);

    /// <summary>一道在爪陣裡的大小：中間 1.15、往外一道 0.85（偶數道時中間兩道 1.0）。只有一道＝1。</summary>
    public static float LaneScale(float laneUnits, int laneCount)
    {
        if (laneCount <= 1) return 1f;
        return Mathf.Lerp(MidScale, SideScale, Mathf.Clamp01(Mathf.Abs(laneUnits)));
    }
}

/// <summary>一組爪陣共用的資料：領頭走過的路（位置、方向、累積距離）。</summary>
public class ClawFormation
{
    public BulletInstance Leader;
    public bool LeaderEnded;
    public float LeaderOffset;       // 領頭自己的側向偏移（偶數道時不為 0）
    readonly List<Vector2> _pos = new List<Vector2>();
    readonly List<Vector2> _dir = new List<Vector2>();
    readonly List<float> _cum = new List<float>();
    public float LeaderCum => _cum.Count > 0 ? _cum[_cum.Count - 1] : 0f;
    public float LastSpeed;
    public Vector2 StartDir = Vector2.right;

    public void Record(Vector2 p, Vector2 dir)
    {
        if (dir.sqrMagnitude < 1e-8f) dir = _dir.Count > 0 ? _dir[_dir.Count - 1] : StartDir;
        dir.Normalize();
        if (_pos.Count == 0) { _pos.Add(p); _dir.Add(dir); _cum.Add(0f); return; }
        float d = Vector2.Distance(p, _pos[_pos.Count - 1]);
        if (d < 1e-4f) { _dir[_dir.Count - 1] = dir; return; }
        _pos.Add(p); _dir.Add(dir); _cum.Add(_cum[_cum.Count - 1] + d);
    }

    /// <summary>領頭路上距離 s 處的位置與方向；s&lt;0＝起點、超過終點＝照最後方向往前延伸。</summary>
    public void Sample(float s, out Vector2 p, out Vector2 dir)
    {
        int n = _pos.Count;
        if (n == 0) { p = Vector2.zero; dir = StartDir; return; }
        if (s <= 0f || n == 1) { p = _pos[0]; dir = _dir[0]; if (n == 1 && s > 0f) p += dir * s; return; }
        float end = _cum[n - 1];
        if (s >= end) { dir = _dir[n - 1]; p = _pos[n - 1] + dir * (s - end); return; }
        int lo = 0, hi = n - 1;
        while (hi - lo > 1) { int m = (lo + hi) >> 1; if (_cum[m] <= s) lo = m; else hi = m; }
        float u = (s - _cum[lo]) / Mathf.Max(1e-5f, _cum[hi] - _cum[lo]);
        p = Vector2.Lerp(_pos[lo], _pos[hi], u);
        dir = Vector2.Lerp(_dir[lo], _dir[hi], u);
        if (dir.sqrMagnitude < 1e-8f) dir = _dir[hi];
        dir.Normalize();
    }
}

/// <summary>
/// 每顆墜神爪子彈掛一個（發射端工廠產生、有狀態）：爆衝＋（領頭：記錄路徑）／（跟隨：照爪陣擺位）／（一般平行：散開拉直）。
/// 順序排在配方行為（追蹤、反彈）之後，所以追蹤轉完方向、這裡才調速度大小或直接擺位。
/// </summary>
public class ClawLaneBehavior : IBulletBehavior, ILateralMotion
{
    public enum Role { Single, Leader, Follower }
    public readonly Role LaneRole;
    readonly ClawFormation _group;
    readonly float _relOffset;   // 跟隨：相對領頭的側向偏移
    readonly float _back;        // 跟隨：落後領頭多少（沿路距離）
    readonly LaneBehavior _fan;  // 一般平行（有分裂時退回這個）
    float _t, _cruise, _s;

    /// <summary>跟隨道：領頭走到這道該出發的距離了沒（之前停在起點、外觀不長出來）。</summary>
    public bool Launched { get; private set; }
    /// <summary>出發的時間（Time.time）。</summary>
    public float LaunchTime { get; private set; } = -1f;
    /// <summary>這道現在的前進方向（跟隨道＝領頭路上那一點的方向，不是速度，轉彎時才不會抖）。</summary>
    public Vector2 Heading { get; private set; } = Vector2.right;

    public ClawLaneBehavior(Role role, ClawFormation group = null, float relOffset = 0f, float back = 0f, LaneBehavior fan = null)
    {
        LaneRole = role; _group = group; _relOffset = relOffset; _back = back; _fan = fan;
    }

    public void OnSpawn(BulletInstance instance)
    {
        _cruise = instance.Velocity.magnitude;
        Heading = instance.Velocity.sqrMagnitude > 1e-8f ? instance.Velocity.normalized : Vector2.right;
        if (LaneRole == Role.Follower) instance.SlideAngle = 0f;   // 位置由爪陣擺，自己滑沒有意義
        if (LaneRole != Role.Follower) { Launched = true; LaunchTime = Time.time; }
        if (LaneRole == Role.Leader && _group != null)
        {
            _group.Leader = instance; _group.StartDir = Heading;
            instance.OnBulletEnded += (b, p, r) => _group.LeaderEnded = true;
            _group.Record(instance.transform.position, Heading);
        }
        _fan?.OnSpawn(instance);
    }

    public void OnProcessMovement(BulletInstance instance, ref Vector2 velocity, ref Vector2 position, float deltaTime)
    {
        if (deltaTime <= 0f) return;
        _t += deltaTime;
        if (LaneRole == Role.Follower && _group != null) { Follow(instance, ref velocity, deltaTime); return; }

        if (_fan != null) { _fan.OnProcessMovement(instance, ref velocity, ref position, deltaTime); }
        else if (velocity.sqrMagnitude > 1e-8f && _cruise > 0f)
            velocity = velocity.normalized * (_cruise * ClawWaveMotion.BurstMul(_t));
        if (velocity.sqrMagnitude > 1e-8f) Heading = velocity.normalized;

        if (LaneRole == Role.Leader && _group != null)
        {
            // 記錄「這一步走完」的位置（BulletInstance 在行為之後才 += Velocity×dt）
            Vector2 next = (Vector2)instance.transform.position + velocity * deltaTime;
            _group.Record(next, Heading);
            _group.LastSpeed = velocity.magnitude;
        }
    }

    void Follow(BulletInstance instance, ref Vector2 velocity, float dt)
    {
        bool leaderAlive = !_group.LeaderEnded && _group.Leader != null;
        if (leaderAlive) _s = _group.LeaderCum - _back;
        else _s += Mathf.Max(_group.LastSpeed, _cruise) * dt;   // 領頭沒了：沿原路走完、再照最後的方向直飛

        _group.Sample(Mathf.Max(0f, _s), out Vector2 p, out Vector2 dir);
        Vector2 perp = new Vector2(-dir.y, dir.x);
        Vector2 target = p + perp * _relOffset;
        velocity = (target - (Vector2)instance.transform.position) / dt;
        Heading = dir;
        if (!Launched && _s > 0f) { Launched = true; LaunchTime = Time.time; }
    }

    public bool CancelLateral(ref Vector2 velocity) => _fan != null && _fan.CancelLateral(ref velocity);

    public bool OnHit(BulletInstance instance, RaycastHit2D hit, ref Vector2 velocity)
        => _fan != null && _fan.OnHit(instance, hit, ref velocity);
}
