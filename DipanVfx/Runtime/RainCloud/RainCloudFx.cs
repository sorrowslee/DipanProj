using System;
using UnityEngine;

namespace Dipan.Vfx
{
    /// <summary>
    /// 一片雨雲（2026-12-28，應龍專武「應龍淚」；說明見 readme/DIPAN_VFX.md §4i）。
    /// 烏雲從兩側湧來聚成一片 → 下雨（地上積水、每滴濺水花）→ 雲散、積水退掉。播完自毀，不放池。
    /// <b>純畫面</b>：傷害由呼叫端接 <see cref="HitTick"/>（下雨期間每隔一段叫一次），打到誰就叫 <see cref="Splash"/> 在牠身上濺水。
    ///
    /// 平常停在原地；有設 <see cref="Target"/> 時慢慢飄過去（呼叫端只在武器有追蹤時才設）。
    ///
    /// 四塊方片：地面（乘法）→ 水面＋水花 → 〔角色〕→ 雨 → 雲；每一滴雨在哪由 shader 用時間算出來（DipanRainCommon.cginc 的 RainCell），C# 不管雨滴。
    /// 同一個排序值裡的前後用 z 分（正交相機：z 小的後畫、在上面）。
    /// </summary>
    public sealed class RainCloudFx : MonoBehaviour
    {
        public const string GroundShader = "Custom/DipanRainGround";
        public const string WaterShader = "Custom/DipanRainWater";
        public const string FallShader = "Custom/DipanRainFall";
        public const string CloudShader = "Custom/DipanRainCloud";
        public const string SplashShader = "Custom/DipanRainSplash";

        /// <summary>shader 裡的 1 是幾個世界單位（一個角色身高）。雨絲粗細、格子大小都以它為準，不跟著 BulletScale 變。</summary>
        public const float Unit = 2.29f;
        /// <summary>預覽影片調比例時的橫半徑：雲的厚度、高度、雨的密度都以它為 1 換算。</summary>
        public const float RefRadius = 3.9f;
        const int MaxSplash = 12;
        const float SplashLife = 0.42f;

        /// <summary>下雨期間每隔 tick 秒叫一次：圓心、橫半徑、壓扁比例（判定用俯視橢圓：(dx/r)²＋(dy/(r·squash))² ≤ 1）。</summary>
        public event Action<Vector2, float, float> HitTick;

        /// <summary>要飄去哪（給目前中心、回傳目標；null 或回傳 null＝停在原地）。</summary>
        public Func<Vector2, Vector2?> Target;
        /// <summary>飄移速度（世界單位/秒）。</summary>
        public float MoveSpeed;

        static readonly int IdCloudTex = Shader.PropertyToID("_CloudTex"), IdNoise = Shader.PropertyToID("_RainNoise");
        static readonly int IdCenter = Shader.PropertyToID("_Center"), IdArea = Shader.PropertyToID("_Area"), IdCloud = Shader.PropertyToID("_Cloud");
        static readonly int IdRain = Shader.PropertyToID("_Rain"), IdPool = Shader.PropertyToID("_Pool"), IdLook = Shader.PropertyToID("_Look");
        static readonly int IdBurst = Shader.PropertyToID("_Burst"), IdTime = Shader.PropertyToID("_FxTime");

        RainCloudData _d;
        float _scale, _tick, _t, _rainEnd, _nextHit;
        Vector2 _c, _vel;
        MaterialPropertyBlock _mpb;
        SpriteRenderer _ground, _water, _fall, _cloud;
        readonly SpriteRenderer[] _splash = new SpriteRenderer[MaxSplash];
        readonly Vector3[] _splashAt = new Vector3[MaxSplash];   // xy＝位置、z＝開始時間（<0＝沒用）
        int _splashNext;

        /// <param name="scale">武器 BulletScale（須彌珠）：雨區與雲變大，雨絲粗細不變。</param>
        /// <param name="rainSeconds">雨下幾秒（配方 LifeTime）。</param>
        /// <param name="tick">每隔幾秒叫一次 <see cref="HitTick"/>（配方 DotInterval）。</param>
        /// <param name="airOrder">雨與雲的排序（蓋在角色上面）。</param>
        /// <param name="groundOrder">雲影、積水的排序（角色腳下）。</param>
        public static RainCloudFx Spawn(RainCloudData d, Vector2 center, float scale, float rainSeconds, float tick, string sortingLayer, int airOrder, int groundOrder)
        {
            if (d == null || d.Cloud == null || d.NoiseTex == null) return null;
            Material ground = VfxAssets.SharedMaterial(GroundShader), water = VfxAssets.SharedMaterial(WaterShader), fall = VfxAssets.SharedMaterial(FallShader),
                     cloud = VfxAssets.SharedMaterial(CloudShader), splash = VfxAssets.SharedMaterial(SplashShader);
            if (ground == null || water == null || fall == null || cloud == null || splash == null) return null;
            var go = new GameObject("RainCloud");
            var fx = go.AddComponent<RainCloudFx>();
            fx._d = d;
            fx._c = center;
            fx._scale = Mathf.Max(0.1f, scale);
            fx._tick = Mathf.Max(0.02f, tick);
            fx._rainEnd = d.RainDelay + Mathf.Max(0.1f, rainSeconds);
            fx._nextHit = d.RainDelay + d.HitDelay;
            fx._mpb = new MaterialPropertyBlock();
            string layer = string.IsNullOrEmpty(sortingLayer) ? "Default" : sortingLayer;
            fx._ground = fx.Quad("Ground", ground, layer, groundOrder, 0f);
            fx._water = fx.Quad("Water", water, layer, groundOrder, -0.01f);
            for (int i = 0; i < MaxSplash; i++)
            {
                fx._splash[i] = fx.Quad("Splash" + i, splash, layer, airOrder, -0.02f);
                fx._splash[i].enabled = false;
                fx._splashAt[i].z = -1f;
            }
            fx._fall = fx.Quad("Rain", fall, layer, airOrder, -0.03f);
            fx._cloud = fx.Quad("Cloud", cloud, layer, airOrder, -0.04f);
            fx.Apply();
            return fx;
        }

        public Vector2 Center => _c;
        /// <summary>還在下雨（會造成傷害）。</summary>
        public bool IsRaining => _t < _rainEnd;
        public float EndTime => _rainEnd + _d.DissipateTime;

        /// <summary>提早停雨：雨收掉、雲照常散開（不會瞬間消失）。</summary>
        public void Stop() { if (_t + 0.2f < _rainEnd) _rainEnd = _t + 0.2f; }

        /// <summary>立刻收掉。</summary>
        public void Kill() { if (this != null) Destroy(gameObject); }

        /// <summary>在世界座標 <paramref name="at"/> 濺一下水花（打中敵人時叫）。</summary>
        public void Splash(Vector2 at)
        {
            if (_d.SplashSize <= 0f) return;
            _splashAt[_splashNext] = new Vector3(at.x, at.y, _t);
            _splashNext = (_splashNext + 1) % MaxSplash;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;   // 暫停凍住
            _t += dt;
            Move(dt);
            // 一幀最多補一次：卡頓之後不要一口氣連扣好幾下
            if (_t >= _nextHit && _nextHit <= _rainEnd)
            {
                _nextHit = Mathf.Max(_nextHit + _tick, _t);
                HitTick?.Invoke(_c, _d.Radius * _scale, _d.Squash);
                if (this == null) return;
            }
            if (_t >= EndTime) { Destroy(gameObject); return; }
            Apply();
        }

        void Move(float dt)
        {
            Vector2? to = Target != null && MoveSpeed > 0f && IsRaining ? Target(_c) : null;
            Vector2 want = Vector2.zero;
            if (to.HasValue)
            {
                Vector2 d = to.Value - _c;
                want = Vector2.ClampMagnitude(d * 2f, MoveSpeed);   // 快到了就慢下來，不會在頭上來回抖
            }
            _vel = Vector2.Lerp(_vel, want, 1f - Mathf.Exp(-4f * dt));
            _c += _vel * dt;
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
            return sr;
        }

        static void Place(SpriteRenderer sr, float x0, float y0, float x1, float y1)
        {
            var tr = sr.transform;
            tr.localPosition = new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, tr.localPosition.z);
            tr.localScale = new Vector3(x1 - x0, y1 - y0, 1f);
        }

        static float Ss(float a, float b, float x) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, x));

        void Apply()
        {
            float U = Unit, t = _t, e = _rainEnd;
            float k = _d.Radius * _scale / RefRadius;                             // 比預覽影片大幾倍
            float rx = _d.Radius * _scale / U, ry = rx * _d.Squash;
            float cloudW = rx * 1.206f;                                           // 雲比雨區寬兩成
            float cloudV = RefRadius / U * 1.206f * (k < 1f ? k : Mathf.Pow(k, 0.35f));   // 小雲等比縮；大雲主要往兩旁長，不要厚到蓋住敵人
            float cloudY = _d.CloudHeight / U + (k < 1f ? -0.5f * (1f - k) : 0.35f * (k - 1f));   // 小雲低一點：雲底離頭頂的距離差不多
            float tail = Mathf.Max(0.5f, _d.DissipateTime);

            float gather = Mathf.Clamp01(t / _d.GatherTime);
            float gone = Mathf.Clamp01((t - e - 0.06f * tail) / (0.60f * tail));
            float rain = Ss(_d.RainDelay, _d.RainDelay + 0.38f, t) * (1f - Ss(e - 0.2f, e + 0.25f, t));
            float pool = _d.PoolSize * Ss(_d.RainDelay + 0.18f, _d.RainDelay + 1.48f, t) * (1f - Ss(e + 0.20f * tail, e + 0.94f * tail, t));
            float shade = _d.ShadowDark * Ss(0.05f, 0.60f, t) * (1f - Ss(e + 0.09f * tail, e + 0.66f * tail, t));
            float glow = 0.30f * Ss(0.2f, 0.6f, t) * (1f - Ss(e - 0.05f, e + 0.55f, t));

            _mpb.Clear();
            _mpb.SetTexture(IdCloudTex, _d.Cloud);
            _mpb.SetTexture(IdNoise, _d.NoiseTex);
            _mpb.SetVector(IdCenter, new Vector4(_c.x, _c.y, U, 0f));
            _mpb.SetVector(IdArea, new Vector4(rx, ry, cloudY, cloudW));
            _mpb.SetVector(IdCloud, new Vector4(gather, gone, cloudV, glow));
            _mpb.SetVector(IdRain, new Vector4(rain, 0f, _d.RainDelay, e));
            _mpb.SetVector(IdPool, new Vector4(pool, shade, 0f, 0f));
            _mpb.SetVector(IdLook, new Vector4(Mathf.Min(1.25f, _d.Density * (k < 1f ? Mathf.Sqrt(k) : k)), _d.Bright, _d.DropWidth, _d.Veil));   // 雨的行數固定，雨區變大要補密度、變小要減
            _mpb.SetFloat(IdTime, t);

            // 各塊只開到用得到的大小（像素才是成本）
            float x = _c.x, y = _c.y;
            _ground.enabled = shade > 0.001f || pool > 0.001f;
            Place(_ground, x - 2.2f * rx * U, y - 2.2f * ry * U, x + 2.2f * rx * U, y + 2.2f * ry * U);
            _water.enabled = pool > 0.001f || rain > 0.001f;
            Place(_water, x - 1.45f * rx * U, y - 1.45f * ry * U, x + 1.45f * rx * U, y + 1.45f * ry * U + 0.2f * U);
            _fall.enabled = rain > 0.001f;
            Place(_fall, x - 1.36f * rx * U, y - (ry + 0.1f) * U, x + 1.36f * rx * U, y + (cloudY + 0.1f) * U);
            float ox = -0.11f * cloudY;                                            // 雲在上風處（同 DipanRainCloud 的 SL × 0.55）
            Place(_cloud, x + (ox - 1.35f * cloudW) * U, y + (cloudY - 0.80f * cloudV) * U, x + (ox + 1.35f * cloudW) * U, y + (cloudY + 0.80f * cloudV) * U);

            _ground.SetPropertyBlock(_mpb);
            _water.SetPropertyBlock(_mpb);
            _fall.SetPropertyBlock(_mpb);
            _cloud.SetPropertyBlock(_mpb);

            float size = _d.SplashSize / U, half = _d.SplashSize * 2.2f;
            for (int i = 0; i < MaxSplash; i++)
            {
                Vector3 a = _splashAt[i];
                float age = t - a.z;
                bool on = a.z >= 0f && age < SplashLife;
                _splash[i].enabled = on;
                if (!on) continue;
                Place(_splash[i], a.x - half, a.y - half, a.x + half, a.y + half);
                _mpb.SetVector(IdBurst, new Vector4(a.x, a.y, age, size));
                _splash[i].SetPropertyBlock(_mpb);
            }
        }
    }
}
