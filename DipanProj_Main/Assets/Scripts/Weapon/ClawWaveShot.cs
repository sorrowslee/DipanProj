using System.Collections.Generic;
using UnityEngine;
using Sorrows.Ballistics;

/// <summary>
/// 武器表 <c>BulletStyle = ClawWave</c>：**墜神爪**（2026-12-22 芬里爾專武；只有 Normal 模式讀這欄）。一次扣扳機一個 <see cref="ClawWaveShot"/>，
/// 管這一發所有道的外觀：
/// <list type="number">
/// <item><b>衝擊波</b>：21 片鯊魚鰭沿垂直前進方向疊成有厚度的黑色半透明衝擊波（<c>Custom/ClawWaveFin</c>），後面的空氣被推開（<c>Custom/ClawWaveHaze</c>）。
///   任何角度都對（正面變成豎直刀鋒）。出手時拉長壓矮、約 0.3 秒恢復；子彈結束時 0.15 秒直接淡掉（作者：不要炸散、直接消失）。</item>
/// <item><b>爪痕</b>：沿子彈實際走過的路（追蹤、反彈都跟著）鋪黑色的溝（<c>Custom/ClawWaveMark</c>），沿路忽寬忽窄、偶爾斷一小段；
///   這一發所有道都結束後再留 1.5 秒，然後<b>全部一起</b> 0.3 秒淡掉（作者：不要照順序從頭到尾消失）。</item>
/// <item><b>出手</b>：腳前往外擴散的塵土衝擊環、每道起點的放射地裂、起點爆塵與碎石（<c>Custom/ClawWaveBurst</c>／粒子）。<b>沒有鏡頭震動</b>（作者不喜歡）。</item>
/// <item><b>爪痕餘震</b>：每 0.16 H 一團，衝擊波經過那一點後 0.08 秒爆（黑霧＋往上噴的碎石＋塵土；作者：要緊跟在衝擊波身後）。</item>
/// </list>
/// 傷害、追蹤、反彈全部是彈道套件與配方；飛行方式（出手爆衝、箭形爪陣）在 <see cref="ClawWaveMotion"/>。
/// 數字全部對應模擬 <c>tools/art/bloodline_Feralborn/fx/claw_impact_anim.py</c>（i4 定稿；H＝芬里爾身高＝226 模擬像素）。
/// 大小：衝擊波吃 <c>BulletScale</c>（須彌珠；玩家版 1＝芬里爾一個身高、夢境版 2）× 施放者體型；爪痕、地裂、衝擊環、粒子不吃 BulletScale（作者定稿時只放大衝擊波）。
/// 見 readme/BLOODLINE.md §5d〈墜神爪〉。
/// </summary>
public class ClawWaveShot : MonoBehaviour
{
    public const string StyleName = "ClawWave";

    public static bool IsKnownStyle(string style)
        => !string.IsNullOrEmpty(style) && string.Equals(style.Trim(), StyleName, System.StringComparison.OrdinalIgnoreCase);

    // ── 尺寸（× 芬里爾身高 H；模擬 1px＝H/226）──
    const float RefH = ClawWaveMotion.RefH;
    const float SimPx = RefH / 226f;
    /// <summary>出手點在腳前幾個「施放者身高」（PlayerController 用）。</summary>
    public const float StartAhead = 0.30f;
    const float FinH = 1.00f, FinL = 1.05f, FinThick = 0.40f;   // 一道衝擊波：高、長、厚（× H × BulletScale × 爪陣大小）
    const int Layers = 21;                                       // 疊幾片鰭（作者 2026-12-22：20 片左右才有厚度）
    const float Tint = 0.045f;                                   // 黑色半透明的濃度
    const float ColMinPx = 1.5f;                                 // 切片最窄（模擬像素）
    const float MarkW0Px = 0.085f * 226f;                        // 爪痕基準半寬（模擬像素）
    const float MarkStep = 0.06f;                                // 爪痕路徑取點間距（世界）
    const float MarkHold = 1.5f, MarkFade = 0.30f;
    const float CrackRPx = 0.60f * 226f;
    const float RingTime = 0.45f, RingGrowPx = 1.8f * 226f;
    const float AfterStepH = 0.16f, AfterDelay = 0.08f;
    const float RefractPx = 7f;
    const int GroundOrder = 8;     // MapDepthSort 配置表的「地面特效」層：壓在角色底下（粒子在上一格 9，見 ClawWaveDust）

    static readonly int IdT = Shader.PropertyToID("_T"), IdSeed = Shader.PropertyToID("_Seed"), IdTint = Shader.PropertyToID("_Tint");
    static readonly int IdF0D = Shader.PropertyToID("_F0D"), IdSize = Shader.PropertyToID("_Size"), IdDensMul = Shader.PropertyToID("_DensMul");
    static readonly int IdNoise = Shader.PropertyToID("_Noise"), IdPxPerUnit = Shader.PropertyToID("_PxPerUnit");
    static readonly int IdPxPerWorld = Shader.PropertyToID("_PxPerWorld"), IdLtot = Shader.PropertyToID("_Ltot"), IdFade = Shader.PropertyToID("_Fade");
    static readonly int IdW0 = Shader.PropertyToID("_W0"), IdO = Shader.PropertyToID("_O");
    static readonly int IdMode = Shader.PropertyToID("_Mode"), IdHalfPx = Shader.PropertyToID("_HalfPx"), IdR = Shader.PropertyToID("_R"), IdAge = Shader.PropertyToID("_Age");

    static Material _finMat, _hazeMat, _markMat, _crackMat, _ringMat;
    static Mesh _quad;

    class Lane
    {
        public BulletInstance Bullet;
        public ClawLaneBehavior Beh;
        public int Index, Seed;
        public float Scale, Lift;
        public bool Launched;
        public float LaunchTime, EndTime = -1f, FkAtEnd = 1f;
        public Vector2 Head, Dir = Vector2.right, Start;
        public readonly List<Vector2> Path = new List<Vector2>();
        public readonly List<float> Cum = new List<float>();
        public float NextAfter;
        public MeshRenderer FinMr, HazeMr, MarkMr, CrackMr;
        public Mesh FinMesh, HazeMesh, MarkMesh;
        public bool MarkDirty;
        public float CumTotal => Cum.Count > 0 ? Cum[Cum.Count - 1] : 0f;
    }

    struct After { public Vector2 Pos; public float Time; }

    readonly List<Lane> _lanes = new List<Lane>();
    readonly List<After> _after = new List<After>();
    readonly List<Vector3> _v = new List<Vector3>();
    readonly List<Vector4> _u0 = new List<Vector4>(), _u1 = new List<Vector4>();
    readonly List<Vector2> _uv = new List<Vector2>();
    readonly List<int> _tri = new List<int>();
    MaterialPropertyBlock _mpb;
    float _sizeMul = 1f, _groundMul = 1f, _life = 0.75f, _seedT;
    Vector2 _ringCenter;
    float _ringStart = -1f;
    MeshRenderer _ringMr;
    int _sortingLayer;
    int _shotSeed;
    float _shotEnd;

    // ───────────────────────── 建立 ─────────────────────────

    /// <summary>子彈中心比地面高多少：從腳邊出發的貼地子彈往上抬一個碰撞半徑（同太歲彈），衝擊波的地面＝子彈位置往下這麼多。</summary>
    public static float GroundLift(ProjectileData recipe) => recipe != null ? Mathf.Max(0f, recipe.Radius) : 0f;

    /// <summary>一次扣扳機開一個。<paramref name="groundOrigin"/>＝出手點在地上的位置；衝擊環在它後面一點（＝腳前）。</summary>
    public static ClawWaveShot Begin(Vector2 groundOrigin, Vector2 dir, float ownerScale, float bulletScale, float lifeTime)
    {
        if (!EnsureAssets()) return null;
        var go = new GameObject("ClawWaveShot");
        var s = go.AddComponent<ClawWaveShot>();
        s._groundMul = ownerScale > 0.0001f ? ownerScale : 1f;
        s._sizeMul = s._groundMul * (bulletScale > 0f ? bulletScale : 1f);
        s._life = lifeTime > 0f ? lifeTime : 0.75f;
        if (dir.sqrMagnitude < 1e-6f) dir = Vector2.right;
        s._ringCenter = groundOrigin - dir.normalized * (0.12f * RefH * s._groundMul);   // 模擬：腳前 0.18 H＝出手點往回 0.12 H
        s._shotSeed = Random.Range(1, 9999);
        s._seedT = Random.Range(0f, 50f);
        s._mpb = new MaterialPropertyBlock();
        return s;
    }

    /// <summary>登記一道（一顆子彈）。<paramref name="laneScale"/>＝爪陣大小（中間 1.15、兩側 0.85，單道 1）。</summary>
    public void AddLane(BulletInstance bullet, float laneScale, float lift)
    {
        if (bullet == null) return;
        var beh = FindBehavior(bullet);
        var lane = new Lane
        {
            Bullet = bullet, Beh = beh, Index = _lanes.Count, Seed = _shotSeed * 10 + _lanes.Count,
            Scale = laneScale > 0f ? laneScale : 1f, Lift = lift,
        };
        var sr = bullet.GetComponent<SpriteRenderer>();
        if (_lanes.Count == 0 && sr != null) _sortingLayer = sr.sortingLayerID;
        bullet.OnBulletEnded += (b, p, r) =>
        {
            if (lane.EndTime >= 0f) return;
            if (lane.Launched) AppendPath(lane, p - Vector2.up * lane.Lift);
            lane.FkAtEnd = LifeFade(Time.time - lane.LaunchTime);
            lane.EndTime = Time.time;
        };
        lane.FinMr = MakeRenderer("Fin", _finMat, out lane.FinMesh);
        lane.HazeMr = MakeRenderer("Haze", _hazeMat, out lane.HazeMesh);
        lane.MarkMr = MakeRenderer("Mark", _markMat, out lane.MarkMesh);
        lane.MarkMr.sortingOrder = GroundOrder;
        lane.CrackMr = MakeQuadRenderer("Crack", _crackMat);
        lane.CrackMr.sortingOrder = GroundOrder;
        _lanes.Add(lane);
        if (_ringMr == null) { _ringMr = MakeQuadRenderer("Ring", _ringMat); _ringMr.sortingOrder = GroundOrder; _ringMr.enabled = false; }
        Tick(Time.time);
    }

    static ClawLaneBehavior FindBehavior(BulletInstance b)
    {
        foreach (var x in b.GetBehaviors()) if (x is ClawLaneBehavior c) return c;
        return null;
    }

    MeshRenderer MakeRenderer(string name, Material mat, out Mesh mesh)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);   // 本物件在原點、不轉不縮 ⇒ 子物件的頂點＝世界座標
        mesh = new Mesh { name = "ClawWave" + name };
        mesh.MarkDynamic();
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.sortingLayerID = _sortingLayer;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
        mr.enabled = false;
        return mr;
    }

    MeshRenderer MakeQuadRenderer(string name, Material mat)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        go.AddComponent<MeshFilter>().sharedMesh = _quad;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.sortingLayerID = _sortingLayer;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
        mr.enabled = false;
        return mr;
    }

    static bool EnsureAssets()
    {
        if (_finMat != null && _quad != null) return true;
        // 專案慣例：Shader.Find 打包後容易是 null ⇒ Resources.Load
        var fin = Resources.Load<Shader>("Shaders/ClawWaveFin");
        var haze = Resources.Load<Shader>("Shaders/ClawWaveHaze");
        var mark = Resources.Load<Shader>("Shaders/ClawWaveMark");
        var burst = Resources.Load<Shader>("Shaders/ClawWaveBurst");
        if (fin == null || haze == null || mark == null || burst == null)
        {
            Debug.LogWarning("[墜神爪] Resources/Shaders/ClawWave* shader 載不到，衝擊波與爪痕不顯示（傷害照常）。");
            return false;
        }
        _finMat = new Material(fin) { name = "ClawWaveFin" };
        _hazeMat = new Material(haze) { name = "ClawWaveHaze" };
        _markMat = new Material(mark) { name = "ClawWaveMark", renderQueue = 3001 };
        _crackMat = new Material(burst) { name = "ClawWaveCrack", renderQueue = 3000 };   // 同一格排序：地裂 → 爪痕 → 衝擊環（模擬的疊法）
        _ringMat = new Material(burst) { name = "ClawWaveRing", renderQueue = 3002 };
        _crackMat.SetFloat(IdMode, 0f);
        _ringMat.SetFloat(IdMode, 1f);
        _quad = new Mesh { name = "ClawWaveQuad" };
        _quad.vertices = new[] { new Vector3(-0.5f, -0.5f), new Vector3(0.5f, -0.5f), new Vector3(0.5f, 0.5f), new Vector3(-0.5f, 0.5f) };
        _quad.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
        _quad.triangles = new[] { 0, 2, 1, 0, 3, 2 };
        _quad.RecalculateBounds();
        return true;
    }

    // ───────────────────────── 每幀 ─────────────────────────

    void LateUpdate() => Tick(Time.time);

    void Tick(float now)
    {
        bool allEnded = true; bool anyLaunched = false; float shotEnd = 0f;
        foreach (var lane in _lanes)
        {
            TrackLane(lane, now);
            if (lane.EndTime < 0f) allEnded = false;
            else if (lane.Launched) shotEnd = Mathf.Max(shotEnd, lane.EndTime);
            anyLaunched |= lane.Launched;
        }
        float markFade = allEnded ? 1f - Mathf.SmoothStep(0f, 1f, (now - (shotEnd + MarkHold)) / MarkFade) : 1f;
        if (allEnded) _shotEnd = shotEnd;

        foreach (var lane in _lanes)
        {
            DrawFin(lane, now);
            DrawMark(lane, markFade);
            DrawCrack(lane, now, markFade);
        }
        DrawRing(now);
        FlushAfter(now);

        if (allEnded && (!anyLaunched || now > _shotEnd + MarkHold + MarkFade + 0.05f) && _after.Count == 0)
            Destroy(gameObject);
    }

    void TrackLane(Lane lane, float now)
    {
        if (lane.EndTime >= 0f) return;
        if (lane.Bullet == null) { lane.FkAtEnd = LifeFade(now - lane.LaunchTime); lane.EndTime = now; return; }   // 被外部直接銷毀（換地圖…）
        bool beh = lane.Beh == null || lane.Beh.Launched;
        Vector2 g = (Vector2)lane.Bullet.transform.position - Vector2.up * lane.Lift;
        if (!lane.Launched && beh)
        {
            lane.Launched = true;
            lane.LaunchTime = lane.Beh != null && lane.Beh.LaunchTime >= 0f ? lane.Beh.LaunchTime : now;
            lane.Start = g;
            lane.NextAfter = 0.5f * AfterStepH * RefH * _groundMul;
            if (_ringStart < 0f) _ringStart = lane.LaunchTime;
            LaunchDust(lane, g);
        }
        if (!lane.Launched) return;
        lane.Head = g;
        Vector2 h = lane.Beh != null ? lane.Beh.Heading : lane.Bullet.Velocity;
        if (h.sqrMagnitude > 1e-8f) lane.Dir = h.normalized;
        AppendPath(lane, g);
    }

    void AppendPath(Lane lane, Vector2 g)
    {
        var P = lane.Path; var C = lane.Cum;
        if (P.Count == 0) { P.Add(g); C.Add(0f); lane.MarkDirty = true; return; }
        // 最後一點永遠跟著頭走；離前一個固定點夠遠才變成固定點
        int n = P.Count;
        if (n >= 2 && Vector2.Distance(P[n - 2], P[n - 1]) < MarkStep) { P.RemoveAt(n - 1); C.RemoveAt(n - 1); n--; }
        float d = Vector2.Distance(P[n - 1], g);
        if (d < 1e-4f) return;
        P.Add(g); C.Add(C[n - 1] + d);
        lane.MarkDirty = true;

        // 爪痕餘震：衝擊波每走過 0.16 H 排一團，經過後 0.08 秒爆
        float step = AfterStepH * RefH * _groundMul;
        float total = lane.CumTotal;
        while (total >= lane.NextAfter)
        {
            _after.Add(new After { Pos = PathAt(lane, lane.NextAfter), Time = Time.time + AfterDelay });
            lane.NextAfter += step;
        }
    }

    static Vector2 PathAt(Lane lane, float s)
    {
        var P = lane.Path; var C = lane.Cum;
        for (int i = 1; i < P.Count; i++)
            if (C[i] >= s) return Vector2.Lerp(P[i - 1], P[i], (s - C[i - 1]) / Mathf.Max(1e-5f, C[i] - C[i - 1]));
        return P[P.Count - 1];
    }

    static float SS(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3f - 2f * t); }

    float LifeFade(float te) => 1f - SS(_life - 0.02f, _life + 0.15f, te);

    // ── 衝擊波 ──
    void DrawFin(Lane lane, float now)
    {
        float te = now - lane.LaunchTime;
        float fk = lane.EndTime < 0f ? LifeFade(te) : lane.FkAtEnd * (1f - SS(0f, 0.15f, now - lane.EndTime));
        float hk = SS(0f, 0.07f, te) * (1f + 0.12f * Mathf.Exp(-Sq((te - 0.08f) / 0.04f)));   // 從地裡竄出、稍微衝過頭
        float st = SS(0f, 0.04f, te) * Mathf.Exp(-Mathf.Max(te - 0.06f, 0f) / 0.11f);         // 出手爆衝：拉長壓矮（0.06 秒最大、約 0.3 秒恢復）
        bool show = lane.Launched && hk >= 0.02f && fk >= 0.01f;
        lane.FinMr.enabled = show; lane.HazeMr.enabled = show;
        if (!show) return;

        float sc = lane.Scale * _sizeMul;
        float Hf0 = FinH * RefH * hk * sc * (1f - 0.42f * st);
        float Lf0 = FinL * RefH * sc * (1f + st);
        float thick = FinThick * RefH * sc;
        Vector2 d = lane.Dir, n = new Vector2(-d.y, d.x), F0 = lane.Head;
        float wcol = Mathf.Max(Mathf.Abs(n.x) * thick / Layers * 1.3f, Mathf.Abs(d.x) * Lf0 / 120f * 1.4f, ColMinPx * SimPx * _groundMul);

        _v.Clear(); _u0.Clear(); _u1.Clear(); _tri.Clear();
        Vector2 bmin = new Vector2(float.MaxValue, float.MaxValue), bmax = -bmin;
        int half = Layers / 2;
        for (int jj = 0; jj < Layers; jj++)
        {
            int j = jj - half;
            float q = j / (half + 0.5f);
            float k = Mathf.Max(0.35f, Mathf.Sqrt(Mathf.Max(0f, 1f - q * q)));   // 橫切面呈橢圓：中間最大、兩側收小
            float Hf = Hf0 * k, Lf = Lf0 * k;
            Vector2 F = F0 + n * ((float)j / half) * thick * 0.5f - d * (1f - k) * Lf * 0.55f;
            Vector2 a = d * Lf;
            float x0 = Mathf.Min(F.x, F.x - a.x) - wcol * 0.5f, x1 = Mathf.Max(F.x, F.x - a.x) + wcol * 0.5f;
            float y0 = Mathf.Min(F.y, F.y - a.y), y1 = Mathf.Max(F.y, F.y - a.y) + Hf;
            int b = _v.Count;
            _v.Add(new Vector3(x0, y0)); _v.Add(new Vector3(x1, y0)); _v.Add(new Vector3(x1, y1)); _v.Add(new Vector3(x0, y1));
            var fa = new Vector4(F.x, F.y, a.x, a.y); var prm = new Vector4(Hf, wcol, k, j);
            for (int c = 0; c < 4; c++) { _u0.Add(fa); _u1.Add(prm); }
            _tri.Add(b); _tri.Add(b + 2); _tri.Add(b + 1); _tri.Add(b); _tri.Add(b + 3); _tri.Add(b + 2);
            bmin = Vector2.Min(bmin, new Vector2(x0, y0)); bmax = Vector2.Max(bmax, new Vector2(x1, y1));
        }
        var m = lane.FinMesh;
        m.Clear();
        m.SetVertices(_v); m.SetUVs(0, _u0); m.SetUVs(1, _u1); m.SetTriangles(_tri, 0);
        m.RecalculateBounds();

        // 擾動方片＝21 片的範圍
        var hm = lane.HazeMesh;
        hm.Clear();
        hm.SetVertices(new List<Vector3> { new Vector3(bmin.x, bmin.y), new Vector3(bmax.x, bmin.y), new Vector3(bmax.x, bmax.y), new Vector3(bmin.x, bmax.y) });
        hm.SetTriangles(new[] { 0, 2, 1, 0, 3, 2 }, 0);
        hm.RecalculateBounds();

        int order = MapDepthSort.Order(F0.y, 0);   // 依衝擊波頭的地面 Y 排序：走到怪後面會被怪擋住
        lane.FinMr.sortingOrder = order; lane.HazeMr.sortingOrder = order;   // 同一格，Queue 擾動先、鰭後
        lane.FinMr.sortingLayerID = _sortingLayer; lane.HazeMr.sortingLayerID = _sortingLayer;

        float t = now + _seedT;
        _mpb.Clear();
        _mpb.SetFloat(IdT, t); _mpb.SetFloat(IdSeed, lane.Seed % 97); _mpb.SetFloat(IdTint, Tint * fk);
        lane.FinMr.SetPropertyBlock(_mpb);

        var cam = Camera.main;
        float pxPerUnit = cam != null && cam.orthographic ? Screen.height / (2f * cam.orthographicSize) : 100f;
        _mpb.Clear();
        _mpb.SetVector(IdF0D, new Vector4(F0.x, F0.y, d.x, d.y));
        _mpb.SetVector(IdSize, new Vector4(Hf0, Lf0, thick, wcol));
        _mpb.SetFloat(IdDensMul, fk); _mpb.SetFloat(IdT, t); _mpb.SetFloat(IdSeed, lane.Seed % 97);
        _mpb.SetVector(IdNoise, new Vector4(0f, RefractPx * SimPx * _groundMul, 0f, SimPx * _groundMul));
        _mpb.SetFloat(IdPxPerUnit, pxPerUnit);
        lane.HazeMr.SetPropertyBlock(_mpb);
    }

    static float Sq(float x) => x * x;

    // ── 爪痕 ──
    void DrawMark(Lane lane, float fade)
    {
        bool show = lane.Launched && lane.Path.Count >= 2 && fade > 0.001f;
        lane.MarkMr.enabled = show;
        if (!show) return;
        float halfW = 2.5f * MarkW0Px * SimPx * _groundMul;
        if (lane.MarkDirty)
        {
            lane.MarkDirty = false;
            var P = lane.Path; var C = lane.Cum;
            _v.Clear(); _uv.Clear(); _tri.Clear();
            for (int i = 0; i < P.Count; i++)
            {
                Vector2 tg = P[Mathf.Min(i + 1, P.Count - 1)] - P[Mathf.Max(i - 1, 0)];
                if (tg.sqrMagnitude < 1e-10f) tg = lane.Dir;
                tg.Normalize();
                Vector2 nn = new Vector2(-tg.y, tg.x);
                _v.Add(P[i] + nn * halfW); _uv.Add(new Vector2(C[i], halfW));
                _v.Add(P[i] - nn * halfW); _uv.Add(new Vector2(C[i], -halfW));
                if (i > 0) { int b = (i - 1) * 2; _tri.Add(b); _tri.Add(b + 2); _tri.Add(b + 1); _tri.Add(b + 1); _tri.Add(b + 2); _tri.Add(b + 3); }
            }
            var m = lane.MarkMesh;
            m.Clear();
            m.SetVertices(_v); m.SetUVs(0, _uv); m.SetTriangles(_tri, 0);
            m.RecalculateBounds();
        }
        float pxPerWorld = 1f / (SimPx * _groundMul);
        _mpb.Clear();
        _mpb.SetFloat(IdPxPerWorld, pxPerWorld);
        _mpb.SetFloat(IdLtot, lane.CumTotal * pxPerWorld);
        _mpb.SetFloat(IdFade, fade);
        _mpb.SetFloat(IdW0, MarkW0Px);
        _mpb.SetVector(IdO, new Vector4(lane.Seed * 37 % 500 + lane.Index * 50, lane.Seed * 53 % 500, lane.Index, 0f));
        lane.MarkMr.SetPropertyBlock(_mpb);
    }

    // ── 起點地裂 ──
    void DrawCrack(Lane lane, float now, float fade)
    {
        float te = now - lane.LaunchTime;
        bool show = lane.Launched && fade > 0.001f && te >= 0f;
        lane.CrackMr.enabled = show;
        if (!show) return;
        float g = SimPx * _groundMul;
        Vector2 halfPx = new Vector2(CrackRPx + 4f, (CrackRPx + 4f) / 1.6f + 4f);
        var tr = lane.CrackMr.transform;
        tr.position = new Vector3(lane.Start.x, lane.Start.y, 0f);
        tr.localScale = new Vector3(halfPx.x * 2f * g, halfPx.y * 2f * g, 1f);
        _mpb.Clear();
        _mpb.SetVector(IdHalfPx, halfPx);
        _mpb.SetFloat(IdR, CrackRPx * SS(0f, 0.08f, te));
        _mpb.SetFloat(IdFade, fade);
        _mpb.SetVector(IdO, new Vector4(_shotSeed % 13 * 40 + lane.Index * 90, 0f, lane.Index, _shotSeed % 13));
        lane.CrackMr.SetPropertyBlock(_mpb);
    }

    // ── 腳前衝擊環（一發一個）──
    void DrawRing(float now)
    {
        if (_ringMr == null) return;
        float a = _ringStart < 0f ? -1f : now - _ringStart;
        bool show = a >= 0f && a <= RingTime;
        _ringMr.enabled = show;
        if (!show) return;
        float g = SimPx * _groundMul;
        float R = 20f + RingGrowPx * (1f - Mathf.Pow(1f - a / RingTime, 2.5f));
        Vector2 halfPx = new Vector2(20f + RingGrowPx + 60f, (20f + RingGrowPx + 60f) / 2.2f + 10f);
        var tr = _ringMr.transform;
        tr.position = new Vector3(_ringCenter.x, _ringCenter.y, 0f);
        tr.localScale = new Vector3(halfPx.x * 2f * g, halfPx.y * 2f * g, 1f);
        _mpb.Clear();
        _mpb.SetVector(IdHalfPx, halfPx);
        _mpb.SetFloat(IdR, R);
        _mpb.SetFloat(IdAge, a);
        _ringMr.SetPropertyBlock(_mpb);
    }

    // ── 粒子 ──
    void LaunchDust(Lane lane, Vector2 at)
    {
        float g = SimPx * _groundMul;
        for (int k = 0; k < 80; k++)
        {
            float a2 = Random.Range(0f, Mathf.PI * 2f), spd = Random.Range(60f, 220f);
            bool big = k % 3 != 0;
            Vector2 p = at + Gauss2(6f) * g;
            Vector2 v = new Vector2(Mathf.Cos(a2) * spd, Mathf.Abs(Mathf.Sin(a2)) * spd * 0.6f + (big ? 0f : Random.Range(100f, 240f))) * g;
            if (big) ClawWaveDust.Emit(ClawWaveDust.Kind.Dust, p, v, Random.Range(12f, 26f) * g, Random.Range(0.6f, 1.1f), _sortingLayer, g);
            else ClawWaveDust.Emit(ClawWaveDust.Kind.Rock, p, v, Random.Range(1.6f, 3.6f) * g, Random.Range(0.5f, 0.8f), _sortingLayer, g);
        }
    }

    void FlushAfter(float now)
    {
        float g = SimPx * _groundMul;
        for (int i = _after.Count - 1; i >= 0; i--)
        {
            if (_after[i].Time > now) continue;
            Vector2 at = _after[i].Pos;
            _after.RemoveAt(i);
            for (int k = 0; k < 9; k++)
            {
                var kind = k < 3 ? ClawWaveDust.Kind.Mist : (k < 7 ? ClawWaveDust.Kind.Rock : ClawWaveDust.Kind.Dust);
                float up = kind == ClawWaveDust.Kind.Rock ? Random.Range(140f, 320f) : (kind == ClawWaveDust.Kind.Mist ? Random.Range(60f, 140f) : Random.Range(10f, 40f));
                float r = kind == ClawWaveDust.Kind.Mist ? Random.Range(18f, 30f) : (kind == ClawWaveDust.Kind.Rock ? Random.Range(2.2f, 4.2f) : Random.Range(12f, 20f));
                Vector2 v = new Vector2(Gauss() * 60f, up) * g;
                ClawWaveDust.Emit(kind, at + Gauss2(5f) * g, v, r * g, Random.Range(0.45f, 0.75f), _sortingLayer, g);
            }
        }
    }

    static float Gauss()
    {
        float u1 = Mathf.Max(1e-6f, Random.value), u2 = Random.value;
        return Mathf.Sqrt(-2f * Mathf.Log(u1)) * Mathf.Cos(2f * Mathf.PI * u2);
    }
    static Vector2 Gauss2(float sigma) => new Vector2(Gauss(), Gauss()) * sigma;

    void OnDestroy()
    {
        foreach (var lane in _lanes)
        {
            if (lane.FinMesh != null) Destroy(lane.FinMesh);
            if (lane.HazeMesh != null) Destroy(lane.HazeMesh);
            if (lane.MarkMesh != null) Destroy(lane.MarkMesh);
        }
    }
}

/// <summary>
/// 墜神爪的塵土／黑霧／碎石（全場共用三個 ParticleSystem，用 Emit 打；換場景跟著場景銷毀、下次用到再建）。
/// 對應模擬 claw_impact_anim.py 的 pdraw()：塵土微微下墜、黑霧往上飄且越飄越慢、碎石往上噴再掉下來；塵土與黑霧邊飄邊變大 2.4 倍。
/// 排在「地面特效」之上一格（9）：在爪痕上面、角色底下。
/// </summary>
public static class ClawWaveDust
{
    public enum Kind { Dust, Mist, Rock }
    static ParticleSystem _dust, _mist, _rock;
    static float _builtFor = -1f;   // 用哪個模擬像素大小建的（力的大小跟它走）

    public static void Emit(Kind kind, Vector2 pos, Vector2 vel, float r, float life, int sortingLayer, float simPx)
    {
        var ps = Get(kind, sortingLayer, simPx);
        if (ps == null) return;
        var ep = new ParticleSystem.EmitParams
        {
            position = new Vector3(pos.x, pos.y, 0f),
            velocity = new Vector3(vel.x, vel.y, 0f),
            startSize = kind == Kind.Rock ? 2f * r : 4f * r * 2.4f,   // 柔邊方片＝4r（再乘長大後的倍數，曲線從 1/2.4 長到 1）；碎石方片＝2r
            startLifetime = life,
            startColor = Color.white,
            applyShapeToPosition = false,
        };
        ps.Emit(ep, 1);
    }

    static ParticleSystem Get(Kind kind, int sortingLayer, float simPx)
    {
        if (!Mathf.Approximately(_builtFor, simPx)) { Destroy(_dust); Destroy(_mist); Destroy(_rock); _dust = _mist = _rock = null; _builtFor = simPx; }
        switch (kind)
        {
            case Kind.Dust: if (_dust == null) _dust = Build("ClawWaveDust", new Color(0.42f, 0.38f, 0.33f), 0.42f, false, -25f * simPx, 0f, sortingLayer, Linear()); return _dust;
            case Kind.Mist: if (_mist == null) _mist = Build("ClawWaveMist", new Color(0.05f, 0.04f, 0.05f), 0.70f, false, 30f * simPx, 2.5f, sortingLayer, Pow(0.8f)); return _mist;
            default: if (_rock == null) _rock = Build("ClawWaveRock", new Color(0.18f, 0.15f, 0.13f), 1f, true, -420f * simPx, 0f, sortingLayer, Pow(0.3f)); return _rock;
        }
    }

    static void Destroy(ParticleSystem ps) { if (ps != null) Object.Destroy(ps.gameObject); }

    static Gradient Linear()
    {
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        return g;
    }
    static Gradient Pow(float e)
    {
        var a = new GradientAlphaKey[6];
        float[] ts = { 0f, 0.4f, 0.7f, 0.88f, 0.97f, 1f };
        for (int i = 0; i < ts.Length; i++) a[i] = new GradientAlphaKey(Mathf.Pow(1f - ts[i], e), ts[i]);
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, a);
        return g;
    }

    static ParticleSystem Build(string name, Color srgb, float alpha, bool hard, float forceY, float drag, int sortingLayer, Gradient fade)
    {
        var sh = Resources.Load<Shader>("Shaders/ClawWaveDust");
        if (sh == null) return null;
        var go = new GameObject(name);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = true; main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 5000;
        main.startSpeed = 0f; main.gravityModifier = 0f;
        var em = ps.emission; em.enabled = false;
        var shape = ps.shape; shape.enabled = false;
        var force = ps.forceOverLifetime; force.enabled = true; force.space = ParticleSystemSimulationSpace.World;
        force.x = new ParticleSystem.MinMaxCurve(0f); force.y = new ParticleSystem.MinMaxCurve(forceY); force.z = new ParticleSystem.MinMaxCurve(0f);
        if (drag > 0f)
        {
            var lim = ps.limitVelocityOverLifetime; lim.enabled = true;
            lim.limit = new ParticleSystem.MinMaxCurve(1000f); lim.dampen = 0f;
            lim.drag = new ParticleSystem.MinMaxCurve(drag); lim.multiplyDragByParticleSize = false; lim.multiplyDragByParticleVelocity = false;
        }
        if (!hard)
        {
            var sz = ps.sizeOverLifetime; sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f / 2.4f, 1f, 1f));   // 邊飄邊變大 2.4 倍
        }
        var col = ps.colorOverLifetime; col.enabled = true; col.color = new ParticleSystem.MinMaxGradient(fade);
        var mat = new Material(sh) { name = name };
        mat.SetVector("_Color", new Vector4(srgb.r, srgb.g, srgb.b, 0f));
        mat.SetFloat("_Hard", hard ? 1f : 0f);
        mat.SetFloat("_Alpha", alpha);
        var pr = go.GetComponent<ParticleSystemRenderer>();
        pr.sharedMaterial = mat;
        pr.renderMode = ParticleSystemRenderMode.Billboard;
        pr.sortingLayerID = sortingLayer;
        pr.sortingOrder = 9;
        pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        pr.receiveShadows = false;
        ps.Play();
        return ps;
    }
}
