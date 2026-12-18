using System.Collections.Generic;
using UnityEngine;

namespace Dipan.Vfx
{

/// <summary>
/// **岩漿柱**（GroundSpikeTable 的 <c>Style=Lava</c>，2026-12-18 旱魃專武）：沿子彈路徑一根根從地底衝上來的岩漿柱。
/// 武器照地刺的用法填 <c>TrailSpikeID</c>，子彈每飛 TrailStep 由 <see cref="GroundSpikeBurst.Spawn"/> 分流到這裡。
/// 傷害**不在這裡**：仍是那顆看不見的子彈打的，這裡純畫面。
///
/// 每根柱子的時間軸（秒數都在表上）：
///   鼓起破口 <c>BulgeTime</c> → 衝高 <c>RiseTime</c>（過衝再回彈；到頂那一下頂端爆光＋炸出岩漿舌）→ 維持 <c>HoldTime</c>
///   → 崩塌 <c>RetractTime</c>（整柱往下縮回地底、變細、後段淡出；頂端再灑一次）→ 岩漿池冷卻 <c>PoolCoolTime</c>（熔岩 → 半透明焦土）→ 淡掉。
/// v2（2026-12-18 作者實機「跟其他特效差很多」→ 方案一）：柱身柔邊發光、沒有黑硬殼；柱子與熱池照亮周圍地面（畫在岩漿池那張）；
///   崩塌不再外擴成一條橫帶；池子冷掉不留黑污漬。預覽腳本 tools/art/bloodline_Jiangshi/fx/lava_preview_v2.py。
/// 畫法：柱身／岩漿池／爆光各一張方片＋程序 shader（DipanLavaPillar／DipanLavaPool／DipanLavaFlash），
///       岩漿舌、岩漿滴、落地光點由這裡每幀組成一個網格（DipanLavaSpray）。
/// 算式全部照模擬 tools/art/bloodline_Jiangshi/fx/lava_pillar_sim.py（「像素格」單位＝世界 ÷ <c>PixelSize</c>）；改這裡要連模擬一起改。
///
/// 排序：柱身照柱底 Y 進 Y 排序帶（跟角色互相遮）；岩漿池貼地（表的 SortingOrder）；爆光＝柱身 +1；噴濺用全域特效排序。
/// 物件池：用完 SetActive(false) 放回去，不 Destroy。
/// </summary>
public class LavaPillarBurst : MonoBehaviour
{
    const string PillarShader = "Custom/DipanLavaPillar";
    const string PoolShader = "Custom/DipanLavaPool";
    const string FlashShader = "Custom/DipanLavaFlash";
    const string SprayShader = "Custom/DipanLavaSpray";
    const float SimWs = 5.35f;   // 模擬定稿時的紋理尺度（柱子半寬 91 格 ÷ 17）：噴濺速度、粗細、重力照這個比例換算

    static readonly Stack<LavaPillarBurst> _pool = new Stack<LavaPillarBurst>();
    static Transform _poolRoot;

    static readonly int IdBase = Shader.PropertyToID("_Base");
    static readonly int IdHc = Shader.PropertyToID("_Hc");
    static readonly int IdW = Shader.PropertyToID("_W");
    static readonly int IdWs = Shader.PropertyToID("_Ws");
    static readonly int IdTemp = Shader.PropertyToID("_Temp");
    static readonly int IdSeed = Shader.PropertyToID("_Seed");
    static readonly int IdT = Shader.PropertyToID("_T");
    static readonly int IdPx = Shader.PropertyToID("_Px");
    static readonly int IdDim = Shader.PropertyToID("_Dim");
    static readonly int IdCenter = Shader.PropertyToID("_Center");
    static readonly int IdR = Shader.PropertyToID("_R");
    static readonly int IdPoolT = Shader.PropertyToID("_PoolT");
    static readonly int IdFade = Shader.PropertyToID("_Fade");
    static readonly int IdK = Shader.PropertyToID("_K");
    static readonly int IdGlow = Shader.PropertyToID("_Glow");

    /// <summary>關掉 Domain Reload 後 static 不歸零；進 Play 時由 PlayModeStaticReset 呼叫。</summary>
    public static void ResetForPlayMode()
    {
        _pool.Clear();
        _poolRoot = null;
    }

    /// <summary>
    /// 在 <paramref name="groundPos"/>（已經是地面上的點）冒一組岩漿柱。
    /// <paramref name="poolOrder"/>＝岩漿池的排序（貼地）；<paramref name="fallbackOrder"/>＝沒有 Y 排序規則時柱身與噴濺用的排序。
    /// </summary>
    public static void Spawn(GroundSpikeData d, Vector2 groundPos, Vector2 travelDir, float extraScale,
                             string sortingLayerName, int poolOrder, int fallbackOrder)
    {
        if (d == null) return;
        var b = Take();
        b.Play(d, groundPos, travelDir, extraScale > 0f ? extraScale : 1f, sortingLayerName, poolOrder, fallbackOrder);
    }

    static LavaPillarBurst Take()
    {
        while (_pool.Count > 0)
        {
            var b = _pool.Pop();
            if (b != null) { b.gameObject.SetActive(true); return b; }   // 換過場景被銷毀的會是 null，略過
        }
        if (_poolRoot == null) _poolRoot = new GameObject("LavaPillarPool").transform;
        var go = new GameObject("LavaPillarBurst");
        go.transform.SetParent(_poolRoot, false);
        return go.AddComponent<LavaPillarBurst>();
    }

    // ───────────────────────── 單組演出 ─────────────────────────

    sealed class Pillar
    {
        public SpriteRenderer body, pool, flash;
        public Vector2 basePos;
        public float h, w;          // 世界單位：柱高、原始半寬
        public float seed, delay;
        public bool splashed, bursted, collapsed;
        public float flashAt = -1f; // 爆光開始的時間（相對這根），-1＝還沒
        public bool active;
    }

    struct Drop
    {
        public Vector2 pos, vel;
        public float groundY, age, size;   // size：岩漿滴＝格數；岩漿舌＝粗細（格）
        public bool jet;
    }

    struct Spot { public Vector2 pos; public float age; }

    readonly List<Pillar> _pillars = new List<Pillar>();
    readonly List<Drop> _drops = new List<Drop>();
    readonly List<Spot> _spots = new List<Spot>();
    MaterialPropertyBlock _mpb;

    MeshRenderer _sprayMr;
    Mesh _sprayMesh;
    readonly List<Vector3> _sv = new List<Vector3>(512);
    readonly List<Vector2> _su = new List<Vector2>(512);
    readonly List<Color> _sc = new List<Color>(512);
    readonly List<int> _st = new List<int>(768);

    GroundSpikeData _d;
    float _t, _endTime, _px, _kS;
    int _poolOrder, _fallbackOrder, _activeCount;
    string _layer;

    void Play(GroundSpikeData d, Vector2 groundPos, Vector2 travelDir, float extraScale, string layer, int poolOrder, int fallbackOrder)
    {
        _d = d;
        _t = 0f;
        _layer = string.IsNullOrEmpty(layer) ? "Default" : layer;
        _poolOrder = poolOrder;
        _fallbackOrder = fallbackOrder;
        _px = d.PixelSize;   // 像素格是角色的格子，不跟集氣放大
        if (_mpb == null) _mpb = new MaterialPropertyBlock();
        transform.position = Vector3.zero;
        transform.rotation = Quaternion.identity;
        transform.localScale = Vector3.one;
        _drops.Clear();
        _spots.Clear();

        Vector2 dir = travelDir.sqrMagnitude > 0.0001f ? travelDir.normalized : Vector2.right;
        Vector2 perp = new Vector2(-dir.y, dir.x);
        int count = Random.Range(d.CountMin, d.CountMax + 1);
        _activeCount = count;
        while (_pillars.Count < count) _pillars.Add(CreatePillar());

        float maxDelay = 0f;
        for (int i = 0; i < _pillars.Count; i++)
        {
            var p = _pillars[i];
            p.active = i < count;
            p.body.gameObject.SetActive(false);
            p.pool.gameObject.SetActive(false);
            p.flash.gameObject.SetActive(false);
            if (!p.active) continue;

            Vector2 off = (i == 0) ? Vector2.zero
                : perp * Random.Range(-d.Spread, d.Spread) * extraScale + dir * Random.Range(-d.Spread, d.Spread) * 0.5f * extraScale;
            p.basePos = groundPos + off;
            p.h = d.Height * extraScale * (1f + Random.Range(-d.HeightJitter, d.HeightJitter));
            p.w = d.Width * extraScale * Random.Range(0.92f, 1.08f);
            p.seed = Random.Range(0f, 100f);
            p.delay = (i == 0) ? 0f : Random.Range(0f, d.StaggerTime);
            p.splashed = p.bursted = p.collapsed = false;
            p.flashAt = -1f;
            maxDelay = Mathf.Max(maxDelay, p.delay);

            foreach (var sr in new[] { p.body, p.pool, p.flash }) sr.sortingLayerName = _layer;
        }

        // 噴濺的大小、速度、重力跟著柱子大小等比（表定的大小＝模擬定稿 → 1）
        _kS = (d.Width * extraScale / Mathf.Max(0.0001f, _px) / 17f) / SimWs;

        if (_sprayMr == null) CreateSpray();
        _sprayMr.sortingLayerName = _layer;
        _sprayMr.sortingOrder = fallbackOrder;
        _sprayMr.enabled = false;

        _endTime = maxDelay + d.BulgeTime + d.RiseTime + d.HoldTime + d.RetractTime + d.PoolCoolTime * 2.5f + 0.6f;
    }

    Pillar CreatePillar()
    {
        var p = new Pillar
        {
            body = NewQuad("Body", PillarShader),
            pool = NewQuad("Pool", PoolShader),
            flash = NewQuad("Flash", FlashShader),
        };
        return p;
    }

    SpriteRenderer NewQuad(string name, string shader)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = VfxAssets.SquareSprite;
        var mat = VfxAssets.SharedMaterial(shader);
        if (mat != null) sr.sharedMaterial = mat;
        go.SetActive(false);
        return sr;
    }

    void CreateSpray()
    {
        var go = new GameObject("Spray");
        go.transform.SetParent(transform, false);
        go.AddComponent<MeshFilter>().sharedMesh = _sprayMesh = new Mesh { name = "LavaSpray", hideFlags = HideFlags.DontSave };
        _sprayMesh.MarkDynamic();
        _sprayMr = go.AddComponent<MeshRenderer>();
        var mat = VfxAssets.SharedMaterial(SprayShader);
        if (mat != null) _sprayMr.sharedMaterial = mat;
        _sprayMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        _sprayMr.receiveShadows = false;
    }

    static float Smooth(float e0, float e1, float x)
    {
        float t = Mathf.Clamp01((x - e0) / (e1 - e0));
        return t * t * (3f - 2f * t);
    }

    static float EaseOutBack(float t, float s = 1.6f)
    {
        t = Mathf.Clamp01(t) - 1f;
        return 1f + t * t * ((s + 1f) * t + s);
    }

    void Update()
    {
        if (_d == null) { Recycle(); return; }
        float dt = Time.deltaTime;
        if (dt <= 0f) return;   // 暫停：凍住
        _t += dt;
        var d = _d;
        float px = _px;
        float tb = d.BulgeTime, tr = tb + d.RiseTime, th = tr + d.HoldTime, tf = th + d.RetractTime;

        for (int i = 0; i < _pillars.Count; i++)
        {
            var p = _pillars[i];
            if (!p.active) continue;
            float a = _t - p.delay;
            if (a < 0f) continue;

            // ── 時間軸（同模擬 pillar_state）──
            float hcW, wmul, temp, bodyFade = 1f;
            if (a < tb) { hcW = 6f * px * a / tb; wmul = 0.9f; temp = 0.85f; }
            else if (a < tr) { float k = (a - tb) / d.RiseTime; hcW = p.h * EaseOutBack(k); wmul = 1f; temp = 1f; }
            else if (a < th) { hcW = p.h * (1f + 0.04f * Mathf.Sin(a * 23f + p.seed)); wmul = 1f; temp = 0.95f; }
            else if (a < tf)
            {
                // 往下縮回地底、變細、後段淡出（v1 是往外攤成一條帶黑邊的橫帶）
                float k = (a - th) / d.RetractTime;
                hcW = p.h * Mathf.Pow(1f - k, 1.3f); wmul = 1f - 0.35f * k; temp = 0.95f - 0.25f * k; bodyFade = 1f - Smooth(0.55f, 1f, k);
            }
            else { hcW = 0f; wmul = 0.65f; temp = 0f; bodyFade = 0f; }
            float poolR = Mathf.Min(1f, a / (tb + 0.05f)) * 0.8f + 0.8f * Smooth(th, tf + 0.1f, a);
            float poolT = a < tf ? 1f : Mathf.Exp(-(a - tf) / d.PoolCoolTime);
            float poolFade = Mathf.Clamp01((_endTime - _t) / 0.6f);   // 整組最後 0.6 秒，冷掉的黑殼淡掉

            float wPx = p.w / px, ws = wPx / 17f;
            int bodyOrder = VfxAssets.OrderForY(p.basePos.y, _fallbackOrder);

            // ── 柱身 ──
            float hcPx = hcW / px;
            if (hcPx > 0.5f && bodyFade > 0.002f)
            {
                float halfW = (wPx * wmul * 3.2f + wPx * 0.9f) * px;
                float bottom = p.basePos.y - 14f * px;   // 柱底緣往地下參差最多 10 格（shader bottomN）
                float top = p.basePos.y + hcW * 1.12f + wPx * 1.0f * px;
                var tr_ = p.body.transform;
                tr_.position = new Vector3(p.basePos.x, (bottom + top) * 0.5f, 0f);
                tr_.localScale = new Vector3(halfW * 2f, top - bottom, 1f);
                p.body.GetPropertyBlock(_mpb);
                _mpb.SetVector(IdBase, new Vector4(p.basePos.x, p.basePos.y, 0f, 0f));
                _mpb.SetFloat(IdHc, hcPx);
                _mpb.SetFloat(IdW, wPx * wmul);
                _mpb.SetFloat(IdWs, ws);
                _mpb.SetFloat(IdTemp, temp);
                _mpb.SetFloat(IdFade, bodyFade);
                _mpb.SetFloat(IdSeed, p.seed);
                _mpb.SetFloat(IdT, a);
                _mpb.SetFloat(IdPx, px);
                _mpb.SetFloat(IdDim, d.Dim);
                p.body.SetPropertyBlock(_mpb);
                p.body.sortingOrder = bodyOrder;
                if (!p.body.gameObject.activeSelf) p.body.gameObject.SetActive(true);
            }
            else if (p.body.gameObject.activeSelf) p.body.gameObject.SetActive(false);

            // ── 岩漿池 ──
            float rxPx = d.PoolSize > 0f ? wPx * d.PoolSize * poolR : 0f, ryPx = rxPx * 0.38f;
            // 地面光暈：柱子越高越熱越亮，柱子沒了還有熱池的一點餘光（照亮周圍石板，跟場景接在一起）
            float hfrac = Mathf.Clamp01(hcW / Mathf.Max(0.0001f, p.h));
            float glow = 0.40f * temp * hfrac * bodyFade + 0.25f * Smooth(0.3f, 0.9f, poolT) * Mathf.Min(1f, poolR / 0.8f);
            float gxPx = wPx * 2.4f, gyPx = gxPx * 0.38f;
            if ((rxPx > 1f || glow > 0.003f) && poolFade > 0.002f)
            {
                var tp = p.pool.transform;
                tp.position = new Vector3(p.basePos.x, p.basePos.y, 0f);
                tp.localScale = new Vector3(Mathf.Max(rxPx * 1.5f, gxPx * 1.6f) * 2f * px, Mathf.Max(ryPx * 1.8f, gyPx * 1.6f) * 2f * px, 1f);
                p.pool.GetPropertyBlock(_mpb);
                _mpb.SetVector(IdCenter, new Vector4(p.basePos.x, p.basePos.y, 0f, 0f));
                _mpb.SetVector(IdR, new Vector4(rxPx, ryPx, gxPx, gyPx));
                _mpb.SetFloat(IdGlow, glow);
                _mpb.SetFloat(IdPoolT, poolT);
                _mpb.SetFloat(IdFade, poolFade);
                _mpb.SetFloat(IdSeed, p.seed);
                _mpb.SetFloat(IdT, a);
                _mpb.SetFloat(IdPx, px);
                _mpb.SetFloat(IdWs, ws);
                _mpb.SetFloat(IdDim, d.Dim);
                p.pool.SetPropertyBlock(_mpb);
                p.pool.sortingOrder = _poolOrder;
                if (!p.pool.gameObject.activeSelf) p.pool.gameObject.SetActive(true);
            }
            else if (p.pool.gameObject.activeSelf) p.pool.gameObject.SetActive(false);

            // ── 事件：破土噴濺／到頂炸開／崩塌再灑一次 ──
            float topY = p.basePos.y + p.h * 1.02f;
            if (!p.splashed && a > tb && a < tr + 0.04f)
            {
                p.splashed = true;
                int n = Random.Range(6, 10);
                for (int k = 0; k < n; k++)
                    AddDrop(new Vector2(p.basePos.x + Random.Range(-wPx, wPx) * px, p.basePos.y + p.h * 0.95f),
                            new Vector2(Random.Range(-95f, 95f), Random.Range(100f, 240f)), p.basePos.y + Random.Range(-12f, 12f) * px, Random.value < 0.3f ? 2f : 1f, false);
                n = Random.Range(3, 5);
                for (int k = 0; k < n; k++)
                    AddDrop(new Vector2(p.basePos.x + Random.Range(-wPx, wPx) * px, p.basePos.y + 4f * px),
                            new Vector2((Random.value < 0.5f ? -1f : 1f) * Random.Range(60f, 130f), Random.Range(50f, 110f)), p.basePos.y + Random.Range(-8f, 8f) * px, 1f, false);
            }
            if (!p.bursted && a > tb + d.RiseTime * 0.75f)
            {
                p.bursted = true;
                p.flashAt = a;
                int n = Mathf.RoundToInt(d.JetCount * Random.Range(0.8f, 1.2f));
                for (int k = 0; k < n; k++)
                {
                    float ang = (-90f + Random.Range(-62f, 62f)) * Mathf.Deg2Rad;   // 影像座標（y 朝下）
                    float sp = Random.Range(420f, 780f) * (1.15f - 0.5f * Mathf.Abs(Mathf.Cos(ang + Mathf.PI * 0.5f)));
                    var velImg = new Vector2(Mathf.Cos(ang) * sp, Mathf.Sin(ang) * sp);
                    AddDrop(new Vector2(p.basePos.x + Random.Range(-0.4f, 0.4f) * wPx * px, topY - Random.Range(0f, 6f) * px),
                            new Vector2(velImg.x, -velImg.y), p.basePos.y + Random.Range(-0.33f, 0.33f) * wPx * px,
                            Random.Range(5f, 9f), true);   // 粗細（格）：模擬定稿值，AddDrop 再照柱子大小等比
                }
            }
            if (!p.collapsed && a > th)
            {
                p.collapsed = true;
                int n = Random.Range(3, 6);
                for (int k = 0; k < n; k++)
                    AddDrop(new Vector2(p.basePos.x + Random.Range(-wPx, wPx) * px, p.basePos.y + p.h * 0.85f),
                            new Vector2(Random.Range(-60f, 60f), Random.Range(20f, 80f)), p.basePos.y + Random.Range(-10f, 10f) * px, Random.value < 0.3f ? 2f : 1f, false);
            }

            // ── 爆光 ──
            if (p.flashAt >= 0f)
            {
                float k = (a - p.flashAt) / 0.18f;
                if (k < 1f)
                {
                    float r0 = wPx * (0.42f + 0.7f * k) * px;
                    var tf_ = p.flash.transform;
                    tf_.position = new Vector3(p.basePos.x, topY, 0f);
                    tf_.localScale = Vector3.one * (r0 * 2f * 1.8f);
                    p.flash.GetPropertyBlock(_mpb);
                    _mpb.SetFloat(IdK, k);
                    _mpb.SetFloat(IdSeed, p.seed);
                    _mpb.SetFloat(IdDim, d.Dim);
                    p.flash.SetPropertyBlock(_mpb);
                    p.flash.sortingOrder = bodyOrder + 1;
                    if (!p.flash.gameObject.activeSelf) p.flash.gameObject.SetActive(true);
                }
                else if (p.flash.gameObject.activeSelf) p.flash.gameObject.SetActive(false);
            }
        }

        StepSpray(dt);

        if (_t >= _endTime && _drops.Count == 0 && _spots.Count == 0) Recycle();
    }

    /// <summary>加一顆噴濺。<paramref name="velPx"/>＝模擬的速度（格／秒，y 朝上），這裡換成世界並照柱子大小等比。</summary>
    void AddDrop(Vector2 pos, Vector2 velPx, float groundY, float size, bool jet)
    {
        _drops.Add(new Drop { pos = pos, vel = velPx * (_px * _kS), groundY = groundY, age = 0f, size = size * (jet ? _kS : 1f), jet = jet });
    }

    void StepSpray(float dt)
    {
        float px = _px;
        float grav = 820f * px * _kS;
        _sv.Clear(); _su.Clear(); _sc.Clear(); _st.Clear();

        for (int i = _drops.Count - 1; i >= 0; i--)
        {
            var dr = _drops[i];
            dr.age += dt;
            dr.vel.y -= grav * (dr.jet ? 0.9f : 1f) * dt;
            dr.pos += dr.vel * dt;
            if (dr.pos.y <= dr.groundY && dr.vel.y < 0f)
            {
                _spots.Add(new Spot { pos = new Vector2(dr.pos.x, dr.groundY), age = 0f });
                if (dr.jet) _spots.Add(new Spot { pos = new Vector2(dr.pos.x + 2f * px, dr.groundY - px), age = 0.1f });
                _drops.RemoveAt(i);
                continue;
            }
            _drops[i] = dr;

            if (dr.jet)
            {
                // 岩漿舌：0.075 秒前的位置 → 現在位置，頭粗尾細、越飛越細越暗
                float thPx = Mathf.Max(1.4f, dr.size * 1.3f * (1f - dr.age * 0.8f));
                float hcol = Mathf.Max(0.35f, 0.95f - dr.age * 0.8f);
                Vector2 tail = dr.pos - dr.vel * 0.075f;
                Streak(tail, dr.pos, thPx * 0.55f * px, thPx * px, Ramp(hcol * 0.75f), Ramp(hcol));
            }
            else
            {
                float s = (dr.size + 1f) * px;
                var c = Ramp(Mathf.Max(0.3f, 0.92f - dr.age * 0.7f));
                Quad(dr.pos, s, s, c);
            }
        }

        for (int i = _spots.Count - 1; i >= 0; i--)
        {
            var sp = _spots[i];
            sp.age += dt;
            float k = sp.age / 0.9f;
            if (k >= 1f) { _spots.RemoveAt(i); continue; }
            _spots[i] = sp;
            var c = Ramp(0.7f * (1f - k) + 0.1f);
            c.a = 0.85f * (1f - k);
            Quad(sp.pos, 2f * px, 1f * px, c);
        }

        if (_sv.Count == 0) { if (_sprayMr != null) _sprayMr.enabled = false; return; }
        _sprayMesh.Clear();
        _sprayMesh.SetVertices(_sv);
        _sprayMesh.SetUVs(0, _su);
        _sprayMesh.SetColors(_sc);
        _sprayMesh.SetTriangles(_st, 0, false);
        _sprayMesh.RecalculateBounds();
        if (_d != null) { var mpb = _mpb; _sprayMr.GetPropertyBlock(mpb); mpb.SetFloat(IdDim, _d.Dim); _sprayMr.SetPropertyBlock(mpb); }
        _sprayMr.enabled = true;
    }

    void Streak(Vector2 a, Vector2 b, float wa, float wb, Color ca, Color cb)
    {
        Vector2 d = b - a;
        Vector2 n = d.sqrMagnitude > 1e-10f ? new Vector2(-d.y, d.x).normalized : Vector2.up;
        int s = _sv.Count;
        _sv.Add(a + n * wa); _su.Add(new Vector2(0f, 1f)); _sc.Add(ca);
        _sv.Add(a - n * wa); _su.Add(new Vector2(0f, -1f)); _sc.Add(ca);
        _sv.Add(b + n * wb); _su.Add(new Vector2(1f, 1f)); _sc.Add(cb);
        _sv.Add(b - n * wb); _su.Add(new Vector2(1f, -1f)); _sc.Add(cb);
        _st.Add(s); _st.Add(s + 1); _st.Add(s + 2);
        _st.Add(s + 1); _st.Add(s + 3); _st.Add(s + 2);
    }

    void Quad(Vector2 c, float w, float h, Color col)
    {
        int s = _sv.Count;
        float hw = w * 0.5f, hh = h * 0.5f;
        // uv＝(1, 0)：不吃岩漿舌的尾巴淡出與橫向明暗（岩漿滴、落地光點是一整顆）
        _sv.Add(new Vector3(c.x - hw, c.y - hh)); _su.Add(new Vector2(1f, 0f)); _sc.Add(col);
        _sv.Add(new Vector3(c.x + hw, c.y - hh)); _su.Add(new Vector2(1f, 0f)); _sc.Add(col);
        _sv.Add(new Vector3(c.x - hw, c.y + hh)); _su.Add(new Vector2(1f, 0f)); _sc.Add(col);
        _sv.Add(new Vector3(c.x + hw, c.y + hh)); _su.Add(new Vector2(1f, 0f)); _sc.Add(col);
        _st.Add(s); _st.Add(s + 1); _st.Add(s + 2);
        _st.Add(s + 1); _st.Add(s + 3); _st.Add(s + 2);
    }

    // 熔岩色帶（同 DipanLavaCommon.cginc 的 LavaRampSrgb；頂點色給 sRGB，shader 再轉線性）
    static readonly float[] RampX = { 0f, 0.12f, 0.28f, 0.48f, 0.68f, 0.86f, 1f };
    static readonly Color[] RampC =
    {
        new Color(28 / 255f, 18 / 255f, 16 / 255f), new Color(70 / 255f, 22 / 255f, 14 / 255f), new Color(150 / 255f, 34 / 255f, 12 / 255f),
        new Color(225 / 255f, 80 / 255f, 18 / 255f), new Color(1f, 150 / 255f, 36 / 255f), new Color(1f, 215 / 255f, 110 / 255f), new Color(1f, 245 / 255f, 200 / 255f),
    };

    static Color Ramp(float h)
    {
        h = Mathf.Clamp01(h);
        for (int i = 1; i < RampX.Length; i++)
            if (h <= RampX[i]) return Color.Lerp(RampC[i - 1], RampC[i], (h - RampX[i - 1]) / (RampX[i] - RampX[i - 1]));
        return RampC[RampC.Length - 1];
    }

    void Recycle()
    {
        _d = null;
        _drops.Clear();
        _spots.Clear();
        if (_sprayMr != null) _sprayMr.enabled = false;
        gameObject.SetActive(false);
        _pool.Push(this);
    }

    void OnDestroy()
    {
        if (_sprayMesh != null) Destroy(_sprayMesh);
    }
}
}
