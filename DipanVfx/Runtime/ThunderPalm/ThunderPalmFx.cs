using System;
using UnityEngine;

namespace Dipan.Vfx
{
    /// <summary>
    /// 一掌雷電巨掌（2026-12-23，化神期專武「雷神驚蟄」；說明見 readme/DIPAN_VFX.md §4h）。
    /// <b>純畫面</b>：聚電 → 手從腕往指尖長出來 → 抬高 → 急速拍下 → 地面爬電 → 碎成電光 → 焦黑掌印留一陣子。播完自毀，不放池。
    /// 傷害由呼叫端做：拍到地上那一刻叫一次 <see cref="Impact"/>。
    ///
    /// 「這一刻長什麼樣」全在 <see cref="ThunderPalmSim"/>，這裡只把結果貼到 Renderer：
    /// 手＝方片＋<c>Custom/DipanPalmHand</c>（光絲流動、體內閃電、邊緣電暈都在 shader 裡）；
    /// 掌印＝方片＋<c>Custom/DipanPalmGround</c>；電弧與火星＝兩個動態 Mesh＋<c>Custom/DipanPalmArc</c>；光與影＝<c>Custom/DipanPalmGlow</c>。
    /// 同一個排序值裡的前後用 z 分（正交相機：z 小的後畫、在上面）。
    /// </summary>
    public sealed class ThunderPalmFx : MonoBehaviour
    {
        public const string HandShader = "Custom/DipanPalmHand";
        public const string GroundShader = "Custom/DipanPalmGround";
        public const string ArcShader = "Custom/DipanPalmArc";
        public const string GlowShader = "Custom/DipanPalmGlow";

        /// <summary>拍到地上那一刻叫一次：圓心、橫半徑、壓扁比例（判定用俯視橢圓：(dx/r)²＋(dy/(r·squash))² ≤ 1）。</summary>
        public event Action<Vector2, float, float> Impact;

        static readonly int IdHand = Shader.PropertyToID("_HandTex"), IdMask = Shader.PropertyToID("_MaskTex");
        static readonly int IdT = Shader.PropertyToID("_T"), IdSeed = Shader.PropertyToID("_Seed"), IdGain = Shader.PropertyToID("_Gain");
        static readonly int IdReveal = Shader.PropertyToID("_Reveal"), IdDissolve = Shader.PropertyToID("_Dissolve");
        static readonly int IdFlash = Shader.PropertyToID("_Flash"), IdCharge = Shader.PropertyToID("_Charge"), IdFade = Shader.PropertyToID("_Fade");
        static readonly int IdPre = Shader.PropertyToID("_Pre"), IdScorch = Shader.PropertyToID("_Scorch"), IdEmber = Shader.PropertyToID("_Ember");
        static readonly int IdLight = Shader.PropertyToID("_Light"), IdDark = Shader.PropertyToID("_Dark");

        ThunderPalmData _d;
        ThunderPalmSim _sim;
        Vector2 _c;
        float _t;
        bool _hit;
        MaterialPropertyBlock _mpb;
        SpriteRenderer _shade, _print, _groundGlow, _hand, _wristGlow, _impactGlow;
        readonly SpriteRenderer[] _ghosts = new SpriteRenderer[3];
        Mesh _airMesh, _groundMesh;
        MeshRenderer _airMr, _groundMr;

        /// <param name="scale">武器 BulletScale（須彌珠）。</param>
        /// <param name="airOrder">手與電弧的排序（蓋在角色上面）。</param>
        /// <param name="groundOrder">掌印、地光、爬地電弧的排序（角色腳下）。</param>
        public static ThunderPalmFx Spawn(ThunderPalmData d, Vector2 center, float scale, bool leftHand, string sortingLayer, int airOrder, int groundOrder)
        {
            if (d == null || d.Hand == null || d.Mask == null) return null;
            Material hand = VfxAssets.SharedMaterial(HandShader), ground = VfxAssets.SharedMaterial(GroundShader),
                     arc = VfxAssets.SharedMaterial(ArcShader), glow = VfxAssets.SharedMaterial(GlowShader);
            if (hand == null || ground == null || arc == null || glow == null) return null;
            var go = new GameObject("ThunderPalm");
            go.transform.position = new Vector3(center.x, center.y, 0f);
            var fx = go.AddComponent<ThunderPalmFx>();
            fx._d = d;
            fx._c = center;
            fx._sim = new ThunderPalmSim(d, scale > 0f ? scale : 1f, leftHand, UnityEngine.Random.Range(1, 978));
            string layer = string.IsNullOrEmpty(sortingLayer) ? "Default" : sortingLayer;
            fx._mpb = new MaterialPropertyBlock();
            // 地面：影子 → 掌印 → 地光 → 爬地電弧
            fx._shade = fx.Quad("Shade", glow, layer, groundOrder, 0f);
            fx._print = fx.Quad("Print", ground, layer, groundOrder, -0.01f);
            fx._groundGlow = fx.Quad("GroundGlow", glow, layer, groundOrder, -0.02f);
            fx._groundMr = fx.MeshChild("GroundArcs", arc, layer, groundOrder, -0.03f, out fx._groundMesh);
            // 空中：腕光 → 殘影 → 手 → 命中閃光 → 電弧與火星
            fx._wristGlow = fx.Quad("WristGlow", glow, layer, airOrder, -0.04f);
            for (int i = 0; i < 3; i++) fx._ghosts[i] = fx.Quad("Ghost" + i, hand, layer, airOrder, -0.05f - 0.01f * i);
            fx._hand = fx.Quad("Hand", hand, layer, airOrder, -0.08f);
            fx._impactGlow = fx.Quad("ImpactGlow", glow, layer, airOrder, -0.09f);
            fx._airMr = fx.MeshChild("AirArcs", arc, layer, airOrder, -0.10f, out fx._airMesh);
            fx.Apply();
            return fx;
        }

        /// <summary>立刻收掉。</summary>
        public void Kill() { if (this != null) Destroy(gameObject); }

        public float Age => _t;
        public ThunderPalmData Data => _d;

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;   // 暫停凍住
            _t += dt;
            if (!_hit && _t >= _d.ImpactTime)
            {
                _hit = true;
                Impact?.Invoke(_c, _d.HitRadius * _sim.K, _d.HitSquash);
                if (this == null) return;
            }
            if (_t >= _d.EndTime) { Destroy(gameObject); return; }
            Apply();
        }

        // ───────────────────────── 內部 ─────────────────────────

        SpriteRenderer Quad(string name, Material mat, string layer, int order, float z)
        {
            var g = new GameObject(name);
            g.transform.SetParent(transform, false);
            g.transform.localPosition = new Vector3(0f, 0f, z);
            var sr = g.AddComponent<SpriteRenderer>();
            sr.sprite = VfxAssets.SquareSprite;
            sr.sharedMaterial = mat;
            sr.sortingLayerName = layer;
            sr.sortingOrder = order;
            sr.enabled = false;
            return sr;
        }

        MeshRenderer MeshChild(string name, Material mat, string layer, int order, float z, out Mesh mesh)
        {
            var g = new GameObject(name);
            g.transform.SetParent(transform, false);
            g.transform.localPosition = new Vector3(0f, 0f, z);
            mesh = new Mesh { name = "ThunderPalm " + name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.MarkDynamic();
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = g.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.sortingLayerName = layer;
            mr.sortingOrder = order;
            _mpb.Clear();
            _mpb.SetFloat(IdGain, _d.Gain);
            mr.SetPropertyBlock(_mpb);
            return mr;
        }

        static void Place(SpriteRenderer sr, Vector2 c, float w, float h)
        {
            var tr = sr.transform;
            tr.localPosition = new Vector3(c.x, c.y, tr.localPosition.z);
            tr.localScale = new Vector3(w, h, 1f);
        }

        void Apply()
        {
            var s = _sim;
            s.Step(_t);
            float seed = s.Seed % 89;

            Blob(_shade, s.Shade, Vector4.zero, 1f);
            Blob(_groundGlow, s.GroundGlow, new Vector4(0.16f, 0.5f, 1f, 0f), 0f);
            Blob(_wristGlow, s.WristGlow, new Vector4(0.25f, 0.65f, 1f, 0f), 0f);
            Blob(_impactGlow, s.ImpactGlow, new Vector4(0.35f, 0.7f, 1f, 0f), 0f);

            // 掌印（左手＝左右翻）
            float side = s.LeftHand ? -1f : 1f;
            _print.enabled = s.Pre > 0.001f || s.Scorch > 0.001f;
            if (_print.enabled)
            {
                Place(_print, s.PrintCenter, s.K * side, s.K);
                _mpb.Clear();
                _mpb.SetTexture(IdHand, _d.Hand); _mpb.SetTexture(IdMask, _d.Mask);
                _mpb.SetFloat(IdT, _t); _mpb.SetFloat(IdSeed, seed);
                _mpb.SetFloat(IdPre, s.Pre); _mpb.SetFloat(IdScorch, s.Scorch); _mpb.SetFloat(IdEmber, s.Ember);
                _print.SetPropertyBlock(_mpb);
            }

            _hand.enabled = s.HandVisible;
            if (s.HandVisible) HandQuad(_hand, s.Hand, side, seed, s.Flash);
            for (int i = 0; i < 3; i++)
            {
                _ghosts[i].enabled = s.HandVisible && i < s.GhostCount;
                if (_ghosts[i].enabled) HandQuad(_ghosts[i], s.Ghosts[i], side, seed, 0f);   // 殘影不跟著閃白，否則命中那一刻糊成一團
            }

            Upload(_groundMesh, _groundMr, s.Ground);
            Upload(_airMesh, _airMr, s.Air);
        }

        void HandQuad(SpriteRenderer sr, in ThunderPalmSim.HandQuad q, float side, float seed, float flash)
        {
            var s = _sim;
            Place(sr, q.Center, q.Size * side, q.Size);
            _mpb.Clear();
            _mpb.SetTexture(IdHand, _d.Hand); _mpb.SetTexture(IdMask, _d.Mask);
            _mpb.SetFloat(IdT, _t); _mpb.SetFloat(IdSeed, seed);
            _mpb.SetFloat(IdReveal, s.Reveal); _mpb.SetFloat(IdDissolve, s.Dissolve);
            _mpb.SetFloat(IdFlash, flash); _mpb.SetFloat(IdCharge, s.Charge);
            _mpb.SetFloat(IdFade, q.Gain); _mpb.SetFloat(IdGain, _d.Gain);
            sr.SetPropertyBlock(_mpb);
        }

        void Blob(SpriteRenderer sr, in ThunderPalmSim.Blob b, Vector4 light, float dark)
        {
            sr.enabled = b.A > 0.002f;
            if (!sr.enabled) return;
            Place(sr, b.Center, b.Half.x * 2f, b.Half.y * 2f);
            _mpb.Clear();
            _mpb.SetVector(IdLight, light * (b.A * _d.Gain));   // SetVector：這是線性值，不要再被當成 sRGB 轉一次
            _mpb.SetFloat(IdDark, dark * b.A);
            sr.SetPropertyBlock(_mpb);
        }

        static void Upload(Mesh m, MeshRenderer mr, ThunderPalmSim.Strip s)
        {
            bool any = s.I.Count > 0;
            mr.enabled = any;
            if (!any) return;
            m.Clear(true);
            m.SetVertices(s.V);
            m.SetUVs(0, s.UV);
            m.SetColors(s.C);
            m.SetTriangles(s.I, 0, true);
        }

        void OnDestroy()
        {
            if (_airMesh != null) Destroy(_airMesh);
            if (_groundMesh != null) Destroy(_groundMesh);
        }
    }
}
