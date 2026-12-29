using System.Collections.Generic;
using UnityEngine;

namespace Dipan.Vfx
{
    /// <summary>地獄火沿路噴的兩種樣子（地刺表 <c>Style</c>）。</summary>
    public enum HellfireStyle { None, Jet, Ball }

    /// <summary>
    /// **地獄火**（尼德霍格專武「尼德霍格之怒」；說明見 readme/GROUND_SPIKE.md §5c）。同一張 GPT 手繪圖、同一支 shader（<c>Custom/DipanHellfire</c>），三種擺法：
    /// <list type="bullet">
    /// <item><b>火焰噴射</b>（地刺表 <c>Style=HellfireJet</c>，2026-12-29 作者選的 B 案）：子彈沿路每 TrailStep 丟幾顆火球，球頭朝前衝、火舌往後拖，密密疊成一道噴射的火。</item>
    /// <item><b>火球串</b>（<c>Style=HellfireBall</c>，A 案，焚獄炎杖用）：火球一顆接一顆從地面冒出來、往上散。</item>
    /// <item><b>打中的火團</b>（爆炸表 <c>Style=Hellfire</c>）：打到怪或牆時燒一團。</item>
    /// </list>
    /// 夢境版同時會有兩百多顆，所以**全部合成一個網格、一次畫完**（同排序的共用一個元件），不是一顆一個物件。
    /// 傷害不在這裡（仍是那顆看不見的子彈）。純外觀、吃 deltaTime（暫停凍住）。
    /// </summary>
    public sealed class HellfireFx : MonoBehaviour
    {
        const string ShaderName = "Custom/DipanHellfire";
        const int MaxFlames = 600;
        // 圖上的尺寸：格子 256×512、球底離格底 16 px、火球連火舌高 342 px、球心在格高 0.21
        const float CellAspect = 0.5f, Foot = 16f / 512f, Fill = 342f / 512f, Core = 0.21f;
        const float JetForward = 1.1f;   // 火球冒出來後還會往前衝多遠（世界單位 × 大小倍率）

        enum Kind { Jet, Ball, Impact }

        struct Flame
        {
            public Kind kind;
            public Vector2 pos, dir;        // 球心的起點、噴射方向
            public float unit;              // 世界大小倍率（武器 BulletScale）：位移跟著放大
            public float cellH;             // 整格的世界高度
            public float age, delay, seed, dim, wobble;
            public float rise, hold, fall;  // 長大、燒、碎
            public float maxForward;        // 最多再往前衝多遠（撞到牆會被截短，火才不會穿過去）
            public int col; public bool flip;
        }

        static readonly List<HellfireFx> _all = new List<HellfireFx>();

        readonly List<Flame> _flames = new List<Flame>(256);
        readonly List<Vector3> _v = new List<Vector3>(1024);
        readonly List<Vector4> _u0 = new List<Vector4>(1024), _u1 = new List<Vector4>(1024), _u2 = new List<Vector4>(1024);
        readonly List<int> _tri = new List<int>(1536);
        Mesh _mesh;
        MeshRenderer _mr;
        Texture2D _sheet;
        Material _mat;
        string _layer;
        int _order;

        /// <summary>關掉 Domain Reload 後 static 不歸零；進 Play 時由 PlayModeStaticReset 呼叫。</summary>
        public static void ResetForPlayMode() { _all.Clear(); }

        /// <summary>
        /// 沿路的一個點噴火。<paramref name="path"/>＝子彈的位置、<paramref name="groundDrop"/>＝它離地多高。
        /// 噴射：一點 CountMin～CountMax 顆，沿來路往回每隔 Spread 補一顆（子彈每 TrailStep 才報一次位置，補在中間才連得起來）。火球串：一點一顆、貼地。
        /// </summary>
        public static void SpawnTrail(GroundSpikeData d, Vector2 path, Vector2 travelDir, float scale, float groundDrop, string layer, int order)
        {
            if (d == null || d.FlameSheet == null) return;
            var fx = For(d.FlameSheet, layer, order);
            Vector2 dir = travelDir.sqrMagnitude > 0.0001f ? travelDir.normalized : Vector2.right;
            bool jet = d.Hellfire == HellfireStyle.Jet;
            int count = Random.Range(d.CountMin, d.CountMax + 1);
            for (int i = count - 1; i >= 0; i--)   // 後面的先丟：前面的疊在上面
            {
                float j = Random.Range(-1f, 1f), h = d.Height * scale * (1f + Random.Range(-d.HeightJitter, d.HeightJitter));
                Vector2 at = path - dir * (i * d.Spread * scale);
                at += jet ? new Vector2(0f, -groundDrop * 0.35f + 0.16f * j * scale)          // 比出手點低一點，像貼著地面噴
                          : new Vector2(0.10f * j * scale, -groundDrop + 0.10f * scale);      // 球底貼地
                fx.Add(new Flame
                {
                    kind = jet ? Kind.Jet : Kind.Ball, pos = at, dir = dir, unit = scale, cellH = h / Fill, dim = d.Dim, wobble = j,
                    delay = Random.Range(0f, d.StaggerTime), rise = d.RiseTime, hold = d.HoldTime, fall = d.RetractTime, maxForward = JetForward * scale,
                });
                if (Random.value < 0.35f)
                    VfxEmbers.Emit(at + Random.insideUnitCircle * (0.35f * scale), ((jet ? dir * Random.Range(1.2f, 3.4f) : Vector2.zero) + new Vector2(Random.Range(-0.5f, 0.5f), Random.Range(0.3f, 1.5f))) * scale,
                                   EmberColor, Random.Range(0.08f, 0.15f) * scale, Random.Range(0.35f, 0.8f), layer, order + 1);
            }
        }

        /// <summary>燒一團火。<paramref name="center"/>＝打中的點；<paramref name="radius"/>＝半個火高；<paramref name="life"/>＝從點著到散光的秒數。</summary>
        public static void SpawnImpact(Texture2D sheet, Vector2 center, float radius, float life, float dim, string layer, int order)
        {
            if (sheet == null) return;
            var fx = For(sheet, layer, order);
            fx.StopJetsAt(center, radius);
            fx.Add(new Flame
            {
                kind = Kind.Impact, pos = center, unit = radius, cellH = radius * 2f / Fill, dim = dim,
                rise = 0.12f, hold = Mathf.Max(0f, life * 0.55f - 0.12f), fall = life * 0.45f,
            });
            for (int i = 0; i < 5; i++)
                VfxEmbers.Emit(center, new Vector2(Random.Range(-1.6f, 1.6f), Random.Range(0.4f, 2.4f)) * radius, EmberColor, Random.Range(0.08f, 0.15f) * radius, Random.Range(0.35f, 0.8f), layer, order + 1);
        }

        /// <summary>正往 <paramref name="p"/> 衝的火球停在那裡：火球冒出來後還會自己往前衝一段，不截住會穿過牆。</summary>
        void StopJetsAt(Vector2 p, float radius)
        {
            for (int i = 0; i < _flames.Count; i++)
            {
                var f = _flames[i];
                if (f.kind != Kind.Jet || f.age > 0.35f) continue;
                Vector2 to = p - f.pos;
                float ahead = Vector2.Dot(to, f.dir), side = Mathf.Abs(to.x * f.dir.y - to.y * f.dir.x);
                if (ahead < -0.3f * radius || ahead > f.maxForward || side > 0.8f * radius) continue;
                f.maxForward = Mathf.Max(0f, ahead);
                _flames[i] = f;
            }
        }

        static readonly Color EmberColor = new Color(1f, 0.45f, 0.1f, 1f);

        static HellfireFx For(Texture2D sheet, string layer, int order)
        {
            layer = string.IsNullOrEmpty(layer) ? "Default" : layer;
            for (int i = _all.Count - 1; i >= 0; i--)
            {
                var f = _all[i];
                if (f == null) { _all.RemoveAt(i); continue; }   // 換場景被銷毀
                if (f._sheet == sheet && f._order == order && f._layer == layer) return f;
            }
            var go = new GameObject("DipanVfx Hellfire");
            var fx = go.AddComponent<HellfireFx>();
            fx._sheet = sheet; fx._layer = layer; fx._order = order;
            go.AddComponent<MeshFilter>().sharedMesh = fx._mesh = new Mesh { name = "Hellfire", hideFlags = HideFlags.DontSave };
            fx._mesh.MarkDynamic();
            fx._mr = go.AddComponent<MeshRenderer>();
            var shared = VfxAssets.SharedMaterial(ShaderName);
            if (shared != null)
            {
                fx._mat = new Material(shared) { hideFlags = HideFlags.DontSave };
                fx._mat.SetTexture("_MainTex", sheet);
                fx._mr.sharedMaterial = fx._mat;
            }
            fx._mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            fx._mr.receiveShadows = false;
            fx._mr.sortingLayerName = layer;
            fx._mr.sortingOrder = order;
            fx._mr.enabled = false;
            _all.Add(fx);
            return fx;
        }

        /// <summary>加一顆。照先後順序畫（新的疊在上面）：火舌才會一片片蓋住前一顆，不是露出一排球底。</summary>
        void Add(Flame f)
        {
            if (_flames.Count >= MaxFlames) return;
            f.seed = Random.value * 10f;
            f.col = Random.Range(0, 4);
            f.flip = Random.value < 0.5f;
            _flames.Add(f);
        }

        static float SS(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3f - 2f * t); }
        static float EaseOut(float x) { x = Mathf.Clamp01(x); return 1f - Mathf.Pow(1f - x, 2.4f); }

        void LateUpdate()
        {
            if (_flames.Count == 0) { if (_mr.enabled) _mr.enabled = false; return; }
            float dt = Time.deltaTime;
            if (dt <= 0f) return;   // 暫停：凍住
            _v.Clear(); _u0.Clear(); _u1.Clear(); _u2.Clear(); _tri.Clear();
            int keep = 0;
            for (int i = 0; i < _flames.Count; i++)
            {
                var f = _flames[i];
                if (f.delay > 0f) f.delay -= dt; else f.age += dt;
                if (f.age >= f.rise + f.hold + f.fall) continue;
                _flames[keep++] = f;
                if (f.delay <= 0f) Build(f);
            }
            _flames.RemoveRange(keep, _flames.Count - keep);
            _mesh.Clear();
            if (_v.Count == 0) { _mr.enabled = false; return; }
            _mesh.SetVertices(_v);
            _mesh.SetUVs(0, _u0); _mesh.SetUVs(1, _u1); _mesh.SetUVs(2, _u2);
            _mesh.SetTriangles(_tri, 0, false);
            _mesh.RecalculateBounds();
            _mr.enabled = true;
        }

        void Build(in Flame f)
        {
            float a = f.age, erode = Mathf.Clamp01((a - f.rise - f.hold) / f.fall), end = f.rise + f.hold;
            float size = 1f, gx = 1f, gy = 1f, heat, cool, rot;   // size＝整顆縮放、gx／gy＝圖內以球底長大
            Vector2 at = f.pos;
            if (f.kind == Kind.Impact)
            {
                float k = Mathf.Clamp01(a / f.rise), e = 1f - (1f - k) * (1f - k);
                gx = Mathf.Lerp(0.4f, 1f, e); gy = Mathf.Lerp(0.35f, 1f, e) * (1f + 0.045f * Mathf.Sin(a * 11f + f.seed * 6f));
                heat = 1f - SS(0.06f, 0.24f, a);
                cool = SS(0f, 0.45f, erode);
                rot = 0f;
                at.y -= f.unit * 0.6f - (Core - Foot) * f.cellH;   // 球底在打中的點下方 0.3 個火高
            }
            else if (f.kind == Kind.Jet)
            {
                size = Mathf.Lerp(0.35f, 1f, EaseOut(a / (f.rise + 0.06f))) * (1f - 0.28f * erode);
                heat = 0.55f * (1f - SS(0.03f, 0.18f, a));
                cool = 0.95f * SS(0.8f * f.rise, end + 0.4f * f.fall, a);
                at += f.dir * Mathf.Min(JetForward * f.unit * EaseOut(a / 0.6f), f.maxForward) + new Vector2(0f, 0.30f * erode * f.unit);
                Vector2 tail = -f.dir * 0.95f + new Vector2(0f, 0.30f + 0.45f * erode);   // 火舌往後拖、略往上飄
                rot = Mathf.Atan2(-tail.x, tail.y) + 0.30f * f.wobble;
            }
            else
            {
                size = Mathf.Lerp(0.3f, 1f, EaseOut(a / (f.rise + 0.05f))) * (1f - 0.30f * erode);
                heat = 0.55f * (1f - SS(0.03f, 0.20f, a));
                cool = SS(0.6f * f.rise, end + 0.12f * f.fall, a);   // 比噴射早一點變暗紅：單顆看得清楚，碎屑還是亮橘會像紙片
                at.y += (0.36f * size + 0.75f * Mathf.Pow(erode, 1.4f)) * f.unit;
                rot = 0.10f * f.dir.x + 0.26f * f.wobble;
            }

            // 四角：以球心為軸，轉 rot（0＝火舌朝上）
            const float Top = 1.05f;
            float cs = Mathf.Cos(rot), sn = Mathf.Sin(rot), hw = f.cellH * CellAspect * 0.5f * size, y0 = -Core * f.cellH * size, y1 = (Top - Core) * f.cellH * size;
            int s = _v.Count;
            _v.Add(new Vector3(at.x - hw * cs - y0 * sn, at.y - hw * sn + y0 * cs));
            _v.Add(new Vector3(at.x + hw * cs - y0 * sn, at.y + hw * sn + y0 * cs));
            _v.Add(new Vector3(at.x - hw * cs - y1 * sn, at.y - hw * sn + y1 * cs));
            _v.Add(new Vector3(at.x + hw * cs - y1 * sn, at.y + hw * sn + y1 * cs));
            float uL = f.flip ? 1f : 0f, uR = 1f - uL, soft = f.kind == Kind.Ball ? 0f : 1f;
            _u0.Add(new Vector4(uL, 0f, f.col, soft)); _u0.Add(new Vector4(uR, 0f, f.col, soft)); _u0.Add(new Vector4(uL, Top, f.col, soft)); _u0.Add(new Vector4(uR, Top, f.col, soft));
            var u1 = new Vector4(gx, gy, erode, heat); var u2 = new Vector4(f.seed, a, f.dim, cool);
            for (int i = 0; i < 4; i++) { _u1.Add(u1); _u2.Add(u2); }
            _tri.Add(s); _tri.Add(s + 2); _tri.Add(s + 1); _tri.Add(s + 1); _tri.Add(s + 2); _tri.Add(s + 3);
        }

        void OnDestroy()
        {
            _all.Remove(this);
            if (_mesh != null) Destroy(_mesh);
            if (_mat != null) Destroy(_mat);
        }
    }
}
