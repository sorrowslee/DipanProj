using System.Collections.Generic;
using Sorrows.Ballistics;
using UnityEngine;

/// <summary>
/// 武器表 <c>BulletStyle = SwarmTide</c>：**噬界蟲潮**（2026-12-31 蟲皇專武；只有 Normal 模式讀這欄）。一次扣扳機一個，管這一發的玩法：
/// <list type="number">
/// <item>一顆隱形子彈＝一股蟲潮的頭，貼地往前跑；撞牆或時間到就散掉。</item>
/// <item>頭碰到怪 ⇒ 蟲爬上去咬：每 <c>DotInterval</c> 秒受傷一次（武器 Damage），最多咬 <c>BiteSeconds</c> 秒。<b>怪照常行動</b>
///   （作者 2026-12-31：不影響移動，不然太強；要限制移動靠狀態珠——每一口都算命中，珠子的狀態照常觸發）。</item>
/// <item>咬死 ⇒ 蟲從屍體炸出來撲向附近還沒被這一發咬過的怪。傳幾次＝<c>PierceLv</c>（穿透），配方有分裂時每次分成兩股。</item>
/// <item>咬滿還沒死 ⇒ 蟲掉下來鑽回土裡、這條線結束（作者：清小兵強、打頭目弱）。同一發的蟲潮不會咬同一隻兩次，其他股從旁邊過去。</item>
/// </list>
/// 分裂、平行、追蹤、連擊、須彌（<c>BulletScale</c>：蟲潮寬度與判定）照一般子彈運作。畫面在 <see cref="SwarmTideField"/>／<see cref="SwarmTideSim"/>。
/// 見 readme/BLOODLINE.md §5d〈噬界蟲潮〉。
/// </summary>
[DefaultExecutionOrder(-500)]   // LateUpdate 要早於 MonsterController：牠在同一幀的 LateUpdate 就把自己銷毀，晚了分不出「死了」還是「換地圖不見了」
public class SwarmTideShot : MonoBehaviour
{
    public const string StyleName = "SwarmTide";

    public static bool IsKnownStyle(string style)
        => !string.IsNullOrEmpty(style) && string.Equals(style.Trim(), StyleName, System.StringComparison.OrdinalIgnoreCase);

    /// <summary>出手點在腳前幾個「施放者身高」（PlayerController 用，同墜神爪）。</summary>
    public const float StartAhead = 0.35f;

    const float SpreadRadius = 7f;        // 傳染找得到多遠的怪（世界單位）
    const float FirstBiteDelay = 0.15f;   // 咬上之後多久開始第一口（蟲要先爬上去）
    const float SeekTurn = 540f;          // 傳染那一股的轉向速度（度／秒）
    const int MaxInfestPerShot = 30;      // 一發最多咬幾隻（分裂＋穿透疊很高時的保險）
    const int BugsFirst = 170, BugsFirstMulti = 118, BugsSpread = 160, BugsSpreadMulti = 104;   // 每股幾隻：一次多股時少一點，不然糊成一片
    const float GmBiteMul = 2.5f;         // GM 測試武器每下固定扣最大血量 10%，咬滿也不死 ⇒ 放大，才看得到傳染

    sealed class Head
    {
        public BulletInstance bullet;
        public int stream, hops;
        public MonsterController aim;     // 傳染時鎖定的那隻
        public bool done;
    }

    sealed class Infest
    {
        public MonsterController mc;
        public HitReactionHandler react;
        public int id, host, hops;
        public float start, next;
        public bool over;
    }

    static readonly Dictionary<BulletInstance, SwarmTideShot> ByBullet = new Dictionary<BulletInstance, SwarmTideShot>();
    static SwarmTideShot _opening;        // 正在生子彈的那一發：出生就貼著怪的子彈在 Spawn 裡面就打中了，還沒登記

    /// <summary>停止 Play 時歸零（專案關掉 Domain Reload；由 PlayModeStaticReset 呼叫）。</summary>
    public static void ResetForPlayMode() { ByBullet.Clear(); _opening = null; }

    readonly List<Head> _heads = new List<Head>();
    readonly List<Infest> _infests = new List<Infest>();
    readonly HashSet<int> _bitten = new HashSet<int>();   // 這一發咬過（或正要撲過去）的怪

    WeaponData _weapon;
    ProjectileData _data;
    GameObject _owner;
    System.Action<BulletInstance, GameObject, RaycastHit2D> _onHit;
    LayerMask _enemy, _env;
    float _lift, _scale, _radiusScale, _bite, _interval, _seconds;
    int _maxHops, _branches;
    bool _multi, _playerShot;

    /// <summary>子彈中心比地面高多少（同墜神爪）。</summary>
    public static float GroundLift(ProjectileData recipe) => ClawWaveShot.GroundLift(recipe);

    // ───────────────────────── 由 WeaponCastService 呼叫 ─────────────────────────

    /// <summary>一次扣扳機開一個。<paramref name="origin"/>＝子彈出生點。生完子彈要呼叫 <see cref="EndOpening"/>。</summary>
    public static SwarmTideShot Begin(WeaponData weapon, ProjectileData data, in WeaponCastService.CastContext ctx, Vector2 origin, float radiusScale, int bullets)
    {
        if (!SwarmTideField.Ensure()) return null;
        var s = new GameObject("SwarmTideShot").AddComponent<SwarmTideShot>();
        s._weapon = weapon; s._data = data; s._owner = ctx.Owner; s._onHit = ctx.OnHit; s._enemy = ctx.TargetLayers; s._env = ctx.EnvLayer; s._playerShot = ctx.PlayerShot;
        s._radiusScale = radiusScale;
        s._scale = weapon.BulletScale > 0f ? weapon.BulletScale : 1f;
        s._lift = GroundLift(data);
        s._interval = Mathf.Max(0.05f, data.DotInterval);
        s._seconds = Mathf.Max(0.1f, weapon.Recipe != null ? weapon.Recipe.BiteSeconds : 2f);
        s._maxHops = data.PierceCount < 0 ? int.MaxValue : data.PierceCount;
        s._branches = data.HasSplit ? 2 : 1;
        s._multi = bullets > 1;
        _opening = s;
        SwarmTideField.Sim.Erupt(origin - Vector2.up * s._lift, s._scale);
        return s;
    }

    public void EndOpening() { if (_opening == this) _opening = null; }

    /// <summary>登記一股（一顆子彈）。已經登記過的（出生就打中的）跳過。</summary>
    public void AddHead(BulletInstance b)
    {
        if (b == null || ByBullet.ContainsKey(b) || IsSplitParent(b) || _heads.Exists(h => h.bullet == b)) return;
        Register(b, null, _maxHops, _multi ? BugsFirstMulti : BugsFirst, 0f);
    }

    /// <summary>「發射時分裂」的母彈：生完子彈就銷毀，這一幀還留在名單上，不算一股。</summary>
    bool IsSplitParent(BulletInstance b)
    {
        if (!_data.HasSplit || _data.Timing != SplitTiming.OnSpawn) return false;
        foreach (var x in b.GetBehaviors()) if (x is SplitBehavior) return true;
        return false;
    }

    Head Register(BulletInstance b, MonsterController aim, int hops, int bugs, float delay)
    {
        var h = new Head { bullet = b, aim = aim, hops = hops };
        h.stream = SwarmTideField.Sim.AddStream(GroundOf(b), b.Velocity, _data.Speed, _scale, bugs, delay);
        _heads.Add(h);
        ByBullet[b] = this;
        b.OnBulletEnded += (x, p, r) =>
        {
            ByBullet.Remove(x);
            if (h.done) return;
            h.done = true;
            if (h.aim != null) _bitten.Remove(h.aim.GetInstanceID());   // 沒撲到（撞牆、時間到）：讓給別股
            SwarmTideField.Sim?.MoveHead(h.stream, p - Vector2.up * _lift);
            SwarmTideField.Sim?.EndStream(h.stream, -1);
        };
        return h;
    }

    Vector2 GroundOf(BulletInstance b) => (Vector2)b.transform.position - Vector2.up * _lift;

    // ───────────────────────── 由 PlayerController.HandleBulletHit 呼叫 ─────────────────────────

    /// <summary>
    /// 子彈碰到怪。回傳 true＝這一下由蟲潮處理（呼叫端不要再算傷害）；false＝不是蟲潮的子彈，或碰到的不是怪（可破壞地上物、牆照一般子彈算）。
    /// </summary>
    public static bool HandleHit(BulletInstance bullet, GameObject target)
    {
        if (bullet == null || target == null) return false;
        if (!ByBullet.TryGetValue(bullet, out var shot)) shot = _opening;
        if (shot == null) return false;
        var mc = target.GetComponentInParent<MonsterController>();
        if (mc == null) return false;
        shot.Touch(bullet, mc);
        return true;
    }

    void Touch(BulletInstance b, MonsterController mc)
    {
        Head h = _heads.Find(q => q.bullet == b);
        int id = mc.GetInstanceID();
        bool aimed = h != null && h.aim == mc;   // 傳染出去的那股撲到牠的目標（事先已經登記在 _bitten）
        if ((h != null && h.done) || (h == null && IsSplitParent(b)) || mc.IsDead || mc.IsUntargetable || mc.IsCompanion || (_bitten.Contains(id) && !aimed) || _infests.Count >= MaxInfestPerShot)
        {
            b.PassThroughCurrentHit();   // 已經有蟲在咬（或剛死）：從旁邊過去
            return;
        }
        if (h == null) h = Register(b, null, _maxHops, _multi ? BugsFirstMulti : BugsFirst, 0f);
        if (h.aim != null && h.aim != mc) _bitten.Remove(h.aim.GetInstanceID());   // 半路先咬到別隻：原本鎖定的讓出來

        var sim = SwarmTideField.Sim;
        sim.MoveHead(h.stream, GroundOf(b));
        int host = SwarmTideField.AddHost(mc, _seconds);
        sim.EndStream(h.stream, host);
        h.done = true;
        b.PierceCount = 0;               // 穿透在這把武器是「傳染次數」：頭碰到怪就停在牠身上，不穿過去
        _bitten.Add(id);
        _infests.Add(new Infest { mc = mc, react = mc.GetComponent<HitReactionHandler>(), id = id, host = host, hops = h.hops, start = Time.time, next = Time.time + FirstBiteDelay });
    }

    // ───────────────────────── 每幀 ─────────────────────────

    void Update()
    {
        var sim = SwarmTideField.Sim;
        if (sim == null) { Destroy(gameObject); return; }
        for (int i = _heads.Count - 1; i >= 0; i--)
        {
            var h = _heads[i];
            if (h.bullet == null)        // 沒有走結束流程就不見了（換地圖）
            {
                if (!h.done) sim.EndStream(h.stream, -1);
                _heads.RemoveAt(i);
            }
            else if (!h.done) sim.MoveHead(h.stream, GroundOf(h.bullet));
        }

        for (int i = 0; i < _infests.Count; i++)   // 咬。OnDeath 會讓清單變長，用索引走
        {
            var f = _infests[i];
            if (f.over || f.mc == null || f.mc.IsDead) continue;   // 死了的交給 LateUpdate
            if (Time.time - f.start >= _seconds || f.mc.IsUntargetable)   // 咬不死（或化成霧了）：到此為止
            {
                f.over = true;
                sim.Release(f.host);
                continue;
            }
            if (Time.time < f.next) continue;
            f.next += _interval;
            if (f.next < Time.time) f.next = Time.time + _interval;
            Bite(f);
        }

        if (_heads.Count == 0 && _infests.TrueForAll(q => q.over)) Destroy(gameObject);
    }

    void Bite(Infest f)
    {
        float dmg = GmWeapons.DamageAgainst(_weapon, f.mc.gameObject) * (GmWeapons.IsGm(_weapon.ID) ? GmBiteMul : 1f);
        // 蟲咬不擊退：擊退窗口會讓怪停止思考，等於偷偷限制牠行動
        bool keep = f.react != null && f.react.SuppressKnockback;
        if (f.react != null) f.react.SuppressKnockback = true;
        CombatSystem.Apply(_owner, f.mc.gameObject, dmg, Vector2.zero, DamageType.Physical, true);
        if (f.react != null) f.react.SuppressKnockback = keep;
        if (f.mc != null && f.mc.IsDead) f.mc.MarkDevoured();
    }

    void LateUpdate()
    {
        var sim = SwarmTideField.Sim;
        if (sim == null) return;
        for (int i = 0; i < _infests.Count; i++)
        {
            var f = _infests[i];
            if (f.over) continue;
            if (f.mc == null) { f.over = true; sim.Release(f.host); }   // 沒死就不見了（換地圖、被回收）：蟲散掉，不傳染
            else if (f.mc.IsDead) { f.over = true; Spread(f, sim); }
        }
    }

    /// <summary>怪死了（被誰打死都算）：屍體炸開，蟲撲向附近的怪。</summary>
    void Spread(Infest f, SwarmTideSim sim)
    {
        Vector2 at = f.mc.FeetWorldPos;
        SwarmTideField.LeaveCorpse(f.host, f.mc);
        var streams = new List<int>();
        if (f.hops > 0 && _weapon.BulletPrefab != null)
            foreach (var m in FindNext(at, _branches))
            {
                _bitten.Add(m.GetInstanceID());
                int st = Leap(at, m, f.hops == int.MaxValue ? f.hops : f.hops - 1);
                if (st >= 0) streams.Add(st); else _bitten.Remove(m.GetInstanceID());
            }
        sim.Burst(f.host, streams.ToArray(), _multi || _branches > 1 ? BugsSpreadMulti : BugsSpread);
    }

    /// <summary>生一顆會撲向 <paramref name="to"/> 的隱形子彈，回傳它那股蟲潮。</summary>
    int Leap(Vector2 at, MonsterController to, int hops)
    {
        Vector2 d = to.FeetWorldPos - at;
        float dist = d.magnitude;
        if (dist < 0.05f) d = Vector2.right;
        var p = new ProjectileData { Speed = _data.Speed, Radius = _data.Radius, LifeTime = Mathf.Min(2f, dist / Mathf.Max(0.5f, _data.Speed) + 0.8f), PierceCount = 99 };   // 出生時還疊著剛死的那隻，要先穿得過去
        var keep = _opening;
        _opening = null;   // 這顆自己登記；出生就貼著別隻時先放過（追得到，下一步就會打中）
        var b = BallisticsEngine.Spawn(p, _weapon.BulletPrefab, at + Vector2.up * _lift, d, _env | _enemy, _enemy, _env | _enemy, null,
            homingLayers: _enemy, extraBehavior: () => new SeekBehavior(to, _lift), radiusScale: _radiusScale,
            wallLayers: _env, slideAngle: _playerShot ? WeaponCastService.WallSlideAngle : 0f);
        _opening = keep;
        if (b == null) return -1;
        b.OnBulletHitObject += _onHit;     // Spawn 完才掛：出生那一刻還疊著剛死的那隻
        b.PierceCount = 0;
        b.ClearHitHistory();
        return Register(b, to, hops, 0, 0.10f).stream;
    }

    readonly List<MonsterController> _near = new List<MonsterController>();
    /// <summary>附近還沒被這一發咬過、中間沒有牆擋著的怪，由近到遠最多 n 隻。</summary>
    List<MonsterController> FindNext(Vector2 at, int n)
    {
        _near.Clear();
        if (_infests.Count >= MaxInfestPerShot) return _near;
        foreach (var m in MonsterController.Active)
        {
            if (m == null || m.IsDead || m.IsUntargetable || m.IsCompanion || _bitten.Contains(m.GetInstanceID())) continue;
            if ((_enemy.value & (1 << m.gameObject.layer)) == 0) continue;
            Vector2 p = m.FeetWorldPos;
            if ((p - at).sqrMagnitude > SpreadRadius * SpreadRadius) continue;
            if (Physics2D.Linecast(at + Vector2.up * _lift, p + Vector2.up * _lift, _env).collider != null) continue;
            _near.Add(m);
        }
        _near.Sort((a, b) => (a.FeetWorldPos - at).sqrMagnitude.CompareTo((b.FeetWorldPos - at).sqrMagnitude));
        if (_near.Count > n) _near.RemoveRange(n, _near.Count - n);
        return _near;
    }

    void OnDestroy()
    {
        EndOpening();
        var sim = SwarmTideField.Sim;
        foreach (var h in _heads)
        {
            if (h.bullet != null) ByBullet.Remove(h.bullet);
            if (!h.done) sim?.EndStream(h.stream, -1);
        }
        foreach (var f in _infests) if (!f.over) sim?.Release(f.host);
    }

    /// <summary>傳染那一股：一直轉向鎖定的怪（牠會動），怪不見了就直走到底。</summary>
    sealed class SeekBehavior : IBulletBehavior
    {
        readonly MonsterController _to;
        readonly float _lift;
        public SeekBehavior(MonsterController to, float lift) { _to = to; _lift = lift; }
        public void OnSpawn(BulletInstance b) { }
        public bool OnHit(BulletInstance b, RaycastHit2D hit, ref Vector2 velocity) => false;
        public void OnProcessMovement(BulletInstance b, ref Vector2 velocity, ref Vector2 position, float dt)
        {
            if (_to == null || _to.IsDead) return;
            Vector2 d = _to.FeetWorldPos + Vector2.up * _lift - (Vector2)b.transform.position;
            if (d.sqrMagnitude < 0.0025f) return;
            float a = Mathf.MoveTowardsAngle(Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, SeekTurn * dt) * Mathf.Deg2Rad;
            velocity = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * velocity.magnitude;
        }
    }
}
