using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 「噬界蟲潮」的畫面（2026-12-31 蟲皇專武）：全場共用一個，第一次開火時建、閒置 <see cref="IdleKeep"/> 秒後自己收掉。
/// 蟲在哪由 <see cref="SwarmTideSim"/> 算，這裡負責：讀怪物現在的位置（蟲跟著會動的怪）、把方片分批送上網格、怪身上被啃的樣子、屍體溶掉。
///
/// 排序：地上的蟲每 0.5 單位一批，照 <see cref="MapDepthSort"/> 跟角色／怪／地上物排；身上的蟲夾在那隻怪前後；土洞、影子在地面特效層。
/// 貼圖與 shader 跟蟲皇三階特效「蟲龍捲」共用（<see cref="BloodlineSwarm.AcquireAtlas"/>、<c>Custom/BloodlineSwarm</c>），怪被啃的樣子是 <c>Custom/SwarmGnaw</c>。
/// </summary>
[DefaultExecutionOrder(1000)]   // 怪這一幀的位置、換圖、排序都定了才讀
public class SwarmTideField : MonoBehaviour
{
    const int GroundOrder = 8;       // MapDepthSort 配置表的「地面特效」層
    const float IdleKeep = 30f;
    const float CorpseTime = 0.22f;

    static SwarmTideField _inst;
    /// <summary>蟲群計算；沒有在用時是 null。</summary>
    public static SwarmTideSim Sim => _inst != null ? _inst._sim : null;

    /// <summary>停止 Play 時歸零（專案關掉 Domain Reload；由 PlayModeStaticReset 呼叫）。</summary>
    public static void ResetForPlayMode() => _inst = null;

    static readonly int IdEat = Shader.PropertyToID("_Eat"), IdBody = Shader.PropertyToID("_Body"), IdSeed = Shader.PropertyToID("_Seed"), IdCorpse = Shader.PropertyToID("_Corpse");

    sealed class HostView
    {
        public MonsterController mc;
        public SpriteRenderer src, sr;   // 怪自己的圖、疊在上面的啃咬層
        public Material mat;
        public bool used, corpse;
        public float corpseT, eat;
        public int layer, order;
    }

    SwarmTideSim _sim;
    Material _mat;
    Shader _gnaw;
    bool _atlas;
    BloodlineSwarm.Sheet _ground;
    readonly List<BloodlineSwarm.Sheet> _sheets = new List<BloodlineSwarm.Sheet>();
    readonly List<HostView> _views = new List<HostView>();
    float _idle;
    int _sortingLayer;

    /// <summary>確定畫面層在（第一次會同步載一張 2.7 MB 的圖集；蟲皇本人開火時通常已經載好）。資源缺了回 false＝這發不出蟲。</summary>
    public static bool Ensure()
    {
        if (_inst != null) { _inst._idle = 0f; return true; }
        var sh = Resources.Load<Shader>("Shaders/BloodlineSwarm");
        var gn = Resources.Load<Shader>("Shaders/SwarmGnaw");
        if (sh == null || gn == null) { Debug.LogWarning("[SwarmTideField] 找不到 Resources/Shaders/BloodlineSwarm 或 SwarmGnaw，噬界蟲潮放不出來。"); return false; }
        var tex = BloodlineSwarm.AcquireAtlas(out var frames);
        if (tex == null) return false;
        var f = new GameObject("SwarmTideField").AddComponent<SwarmTideField>();
        f._atlas = true;
        f._gnaw = gn;
        f._mat = BloodlineSwarm.NewMat(sh, 0, BlendMode.One, BlendMode.OneMinusSrcAlpha);
        f._mat.mainTexture = tex;
        f._sim = new SwarmTideSim((uint)System.Environment.TickCount * 2654435761u) { Frames = frames };
        f._ground = new BloodlineSwarm.Sheet(f.transform, "Ground", f._sim.Ground, f._mat);
        _inst = f;
        return true;
    }

    /// <summary>一隻怪被咬上了。</summary>
    public static int AddHost(MonsterController mc, float seconds)
    {
        var f = _inst;
        int id = f._sim.AddHost(mc.FeetWorldPos, mc.VisibleBodyHeight, seconds);
        while (f._views.Count <= id) f._views.Add(new HostView());
        var v = f._views[id];
        v.mc = mc; v.src = mc.GetComponent<SpriteRenderer>(); v.used = true; v.corpse = false; v.eat = 0f;
        if (v.src == null) v.src = mc.GetComponentInChildren<SpriteRenderer>();
        if (v.sr == null)
        {
            var go = new GameObject("Gnaw");
            go.transform.SetParent(f.transform, false);
            v.sr = go.AddComponent<SpriteRenderer>();
            v.mat = new Material(f._gnaw) { hideFlags = HideFlags.HideAndDontSave };
            v.sr.sharedMaterial = v.mat;
        }
        v.sr.enabled = false;
        if (v.src != null) f._sortingLayer = v.src.sortingLayerID;
        SamplePoints(f._sim, f._sim.GetHost(id), v);
        f.Follow(id, v);
        return id;
    }

    /// <summary>從怪目前那張圖的網格上灑點：蟲只在牠身體的範圍裡爬。圖是整張方形網格（沒有輪廓）時退回橢圓身形。</summary>
    static void SamplePoints(SwarmTideSim sim, SwarmTideSim.Host h, HostView v)
    {
        var sp = v.src != null ? v.src.sprite : null;
        var vs = sp != null ? sp.vertices : null;
        var ts = sp != null ? sp.triangles : null;
        if (vs != null && vs.Length > 4 && ts != null && ts.Length >= 9)
        {
            float total = 0f;
            for (int i = 0; i < ts.Length; i += 3) total += Area(vs, ts, i);
            Transform t = v.src.transform;
            Vector2 feet = v.mc.FeetWorldPos;
            for (int k = 0; k < 90 && total > 1e-6f; k++)
            {
                float r = Random01(k) * total;
                int i = 0;
                for (; i < ts.Length - 3; i += 3) { r -= Area(vs, ts, i); if (r <= 0f) break; }
                float a = Random01(k + 200), b = Random01(k + 400);
                if (a + b > 1f) { a = 1f - a; b = 1f - b; }
                Vector2 p = vs[ts[i]] + a * (vs[ts[i + 1]] - vs[ts[i]]) + b * (vs[ts[i + 2]] - vs[ts[i]]);
                if (v.src.flipX) p.x = -p.x;
                Vector2 q = ((Vector2)t.TransformPoint(p) - feet) / h.height;
                if (q.y > 0.02f && q.y < 1.02f && Mathf.Abs(q.x) < 0.75f) h.pts.Add(q * new Vector2(0.92f, 0.96f));
            }
        }
        if (h.pts.Count < 20) { h.pts.Clear(); sim.FillDefaultBody(h); }
    }
    static float Area(Vector2[] v, ushort[] t, int i) { Vector2 a = v[t[i + 1]] - v[t[i]], b = v[t[i + 2]] - v[t[i]]; return Mathf.Abs(a.x * b.y - a.y * b.x); }
    static float Random01(int k) { float s = Mathf.Sin(k * 12.9898f + 4.1f) * 43758.5453f; return s - Mathf.Floor(s); }

    /// <summary>怪死了（牠這一幀就會銷毀自己）：把最後的樣子留下來，在蟲群炸開時溶掉。</summary>
    public static void LeaveCorpse(int host, MonsterController mc)
    {
        var f = _inst;
        if (f == null || host < 0 || host >= f._views.Count) return;
        var v = f._views[host];
        f.Follow(host, v);
        v.corpse = mc.Devoured;   // 被別的東西打死（或頭目）時照牠原本的死法，不留屍體
        v.corpseT = 0f;
        v.mc = null; v.src = null;
    }

    void Follow(int id, HostView v)
    {
        var h = _sim.GetHost(id);
        if (v.mc == null || h == null) return;
        h.feet = v.mc.FeetWorldPos;
        h.height = Mathf.Max(0.2f, v.mc.VisibleBodyHeight);
        if (v.src == null || v.src.sprite == null) return;
        v.sr.sprite = v.src.sprite; v.sr.flipX = v.src.flipX; v.sr.flipY = v.src.flipY;
        v.sr.transform.SetPositionAndRotation(v.src.transform.position, v.src.transform.rotation);
        v.sr.transform.localScale = v.src.transform.lossyScale;   // 本物件在原點、沒縮放
        v.layer = v.src.sortingLayerID; v.order = v.src.sortingOrder;
    }

    void LateUpdate()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;   // 暫停：凍住
        for (int i = 0; i < _views.Count; i++) if (_views[i].used) Follow(i, _views[i]);
        _sim.Step(Mathf.Min(dt, 0.05f));

        bool busy = !_sim.Empty;
        if (!busy) foreach (var v in _views) busy |= v.used;
        if (!busy)
        {
            if (_idle <= 0f) { _ground.mr.enabled = false; foreach (var s in _sheets) s.mr.enabled = false; }
            _idle += dt;
            if (_idle > IdleKeep) Destroy(gameObject);
            return;
        }
        _idle = 0f;

        _sim.Build();
        if (_ground.Upload()) Place(_ground, _sortingLayer, GroundOrder);
        for (int i = 0; i < _views.Count; i++) if (_views[i].used) Gnaw(i, _views[i], dt);

        while (_sheets.Count < _sim.GroupCount) _sheets.Add(new BloodlineSwarm.Sheet(transform, "Bugs" + _sheets.Count, _sim.Groups[_sheets.Count].quads, _mat));
        for (int i = 0; i < _sheets.Count; i++)
        {
            var s = _sheets[i];
            if (i >= _sim.GroupCount) { s.mr.enabled = false; continue; }
            if (!s.Upload()) continue;
            var g = _sim.Groups[i];
            if (g.host >= 0 && g.host < _views.Count) { var v = _views[g.host]; Place(s, v.layer, v.order + (g.back ? -1 : 2)); }
            else Place(s, _sortingLayer, MapDepthSort.Order(g.y));
        }
    }

    static void Place(BloodlineSwarm.Sheet s, int layer, int order) { s.mr.sortingLayerID = layer; s.mr.sortingOrder = order; s.mr.enabled = true; }

    /// <summary>怪身上被啃的樣子：露出血肉、邊緣透橘光；死了整隻溶掉、咬不死就慢慢復原。</summary>
    void Gnaw(int id, HostView v, float dt)
    {
        var h = _sim.GetHost(id);
        bool show = v.sr.sprite != null;
        if (v.corpse)
        {
            v.corpseT += dt;
            float u = Mathf.Clamp01(v.corpseT / CorpseTime);
            v.eat = 0.60f + 0.5f * u;
            if (u >= 1f) { v.corpse = false; v.eat = 0f; }
        }
        else if (v.mc != null && !h.gone) v.eat = Mathf.MoveTowards(v.eat, 0.18f + 0.40f * (1f - Mathf.Clamp01(v.mc.HealthFraction)), dt * 0.7f);   // 跟著血量：小兵很快露出血肉，頭目只有零星傷口
        else v.eat = v.mc != null ? Mathf.MoveTowards(v.eat, 0f, dt * 0.8f) : 0f;

        v.sr.enabled = show && v.eat > 0.005f;
        if (v.sr.enabled)
        {
            v.mat.SetFloat(IdEat, v.eat);
            v.mat.SetFloat(IdCorpse, v.corpse ? 1f : 0f);
            v.mat.SetFloat(IdSeed, h.seed);
            v.mat.SetVector(IdBody, new Vector4(h.feet.x, h.feet.y, h.height, 0f));
            v.sr.sortingLayerID = v.layer;
            v.sr.sortingOrder = v.order + 1;
        }
        if (h.gone && v.eat <= 0.005f && !v.corpse && !_sim.HostBusy(id)) { v.used = false; v.mc = null; v.src = null; v.sr.enabled = false; _sim.FreeHost(id); }
    }

    void OnDestroy()
    {
        foreach (var s in _sheets) if (s.mesh != null) Destroy(s.mesh);
        if (_ground != null && _ground.mesh != null) Destroy(_ground.mesh);
        foreach (var v in _views) if (v.mat != null) Destroy(v.mat);
        if (_mat != null) Destroy(_mat);
        if (_atlas) BloodlineSwarm.ReleaseAtlas();
        if (_inst == this) _inst = null;
    }
}
