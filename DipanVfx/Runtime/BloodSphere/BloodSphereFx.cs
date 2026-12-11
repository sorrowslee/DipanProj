using System;
using UnityEngine;

namespace Dipan.Vfx
{
    /// <summary>
    /// **一顆血球**（2026-12-11，DipanVfx；BloodSphereTable 一列＝一種，說明見 readme/DIPAN_VFX.md §4f）。
    ///
    /// 喝血統藥劑的變身演出用：從趴著的身體中心冒出 → 長大包住全身 → 洶湧翻騰 → 平復 → 急縮回身體中心消失，
    /// 縮回時露出來的已經是新外型（表的 TintStrength＞0 時身上再帶一層「殘紅」慢慢淡掉，預設關）。外觀全部在 <c>Custom/DipanBloodSphere</c>，
    /// 本元件只負責時間軸、血滴（往外甩出再融回去）、以及把數值每幀塞給 shader。
    ///
    /// 純畫面：不引用主遊戲類別。什麼時候換外型、畫面要不要震，透過 <see cref="Swap"/>／<see cref="PeakStarted"/>
    /// 交給呼叫端（主遊戲的 BloodlineTransformFx）。播完自己銷毀。
    ///
    /// ⚠ 跟其他 DipanVfx 一樣預設吃遊戲時間；變身演出全程 <c>timeScale = 0</c>，呼叫端生出來要立刻設 <see cref="Unscaled"/>＝true。
    /// </summary>
    public sealed class BloodSphereFx : MonoBehaviour
    {
        public const int MaxDrops = 16;
        const string SphereShader = "Custom/DipanBloodSphere";
        const string TintShader = "Custom/DipanSilhouetteTint";
        /// <summary>畫布半寬（以血球基準半徑 R0 為單位）：要放得下橫向比例、甩出去的血滴與外圈紅光。</summary>
        const float Extent = 2.6f;
        /// <summary>
        /// 基準半徑：橢圓要包住「要包住的矩形」的四個角再留一點邊。
        /// R0＝Size × CoverMargin × √((寬/2 ÷ Aspect)² ＋ (高/2)²)。
        /// （2026-12-11 第一版用 1.2 × max(寬/2 ÷ Aspect, 高/2)，沒保證四個角——毛殭那種接近方形的趴姿就會露出去。）
        /// </summary>
        const float CoverMargin = 1.08f;
        /// <summary>冒出的前段先是一顆看得清楚的小血珠（佔 GrowTime 的比例、相對最終半徑的大小），再長大包住全身。</summary>
        const float BeadPortion = 0.35f;
        const float BeadSize = 0.22f;

        static readonly int IdBloodTex = Shader.PropertyToID("_BloodTex");
        static readonly int IdTexMix = Shader.PropertyToID("_TexMix");
        static readonly int IdTexScale = Shader.PropertyToID("_TexScale");
        static readonly int IdExtent = Shader.PropertyToID("_Extent");
        static readonly int IdRk = Shader.PropertyToID("_Rk");
        static readonly int IdAsp = Shader.PropertyToID("_Asp");
        static readonly int IdT = Shader.PropertyToID("_T");
        static readonly int IdSurge = Shader.PropertyToID("_Surge");
        static readonly int IdOp = Shader.PropertyToID("_Op");
        static readonly int IdBeat = Shader.PropertyToID("_Beat");
        static readonly int IdSpec = Shader.PropertyToID("_Spec");
        static readonly int IdGlow = Shader.PropertyToID("_Glow");
        static readonly int IdFlash = Shader.PropertyToID("_Flash");
        static readonly int IdFlashR = Shader.PropertyToID("_FlashR");
        static readonly int IdColorDeep = Shader.PropertyToID("_ColorDeep");
        static readonly int IdColorMid = Shader.PropertyToID("_ColorMid");
        static readonly int IdColorHi = Shader.PropertyToID("_ColorHi");
        static readonly int IdColorGlow = Shader.PropertyToID("_ColorGlow");
        static readonly int IdDrops = Shader.PropertyToID("_Drops");
        static readonly int IdGold = Shader.PropertyToID("_Gold");
        static readonly int IdGoldDeep = Shader.PropertyToID("_GoldDeep");
        static readonly int IdGoldMid = Shader.PropertyToID("_GoldMid");
        static readonly int IdGoldHi = Shader.PropertyToID("_GoldHi");
        static readonly int IdGoldGlow = Shader.PropertyToID("_GoldGlow");
        static readonly int IdColor = Shader.PropertyToID("_Color");

        // ───────────────────────── 對外 ─────────────────────────

        /// <summary>用 unscaled 時間播（暫停中也會動）。預設 false。</summary>
        public bool Unscaled;

        /// <summary>換外型的時間點到了（只呼叫一次；元件中途被銷毀就不會呼叫，呼叫端要自己保底）。</summary>
        public Action Swap;

        /// <summary>洶湧進入高峰（只呼叫一次）。參數＝高峰維持幾秒、建議的震動振幅（表的 ShakeAmp × 洶湧強度）。</summary>
        public Action<float, float> PeakStarted;

        public BloodSphereData Data => _d;
        public float Elapsed => _t;
        /// <summary>血球本身已經縮回消失（殘紅可能還在淡）。演出可以開始爬起了。</summary>
        public bool SphereDone => _d == null || _t >= _d.ShrinkEnd;

        /// <summary>
        /// 在 <paramref name="center"/> 生一顆 BloodSphereTable 第 <paramref name="id"/> 列的血球。
        /// <paramref name="center"/>／<paramref name="coverWidth"/>／<paramref name="coverHeight"/>＝要被包住的矩形（世界單位；
        /// 變身演出傳「新舊兩個趴姿的聯集」）；之後要包住更多東西用 <see cref="EnsureCovers"/>。
        /// <paramref name="tintTarget"/>＝縮回後要染殘紅的角色（null＝不染）。
        /// </summary>
        public static BloodSphereFx Spawn(int id, Vector2 center, float coverWidth, float coverHeight,
                                          string sortingLayer, int order, SpriteRenderer tintTarget = null)
            => Spawn(BloodSphereDatabase.Get(id), center, coverWidth, coverHeight, sortingLayer, order, tintTarget);

        public static BloodSphereFx Spawn(BloodSphereData d, Vector2 center, float coverWidth, float coverHeight,
                                          string sortingLayer, int order, SpriteRenderer tintTarget = null)
        {
            if (d == null) return null;
            var mat = VfxAssets.SharedMaterial(SphereShader);
            if (mat == null) return null;
            var go = new GameObject("BloodSphere");
            var fx = go.AddComponent<BloodSphereFx>();
            fx.Init(d, mat, center, coverWidth, coverHeight, string.IsNullOrEmpty(sortingLayer) ? "Default" : sortingLayer, order, tintTarget);
            return fx;
        }

        /// <summary>
        /// 確保血球也包住這個矩形（世界單位）：比現在包住的範圍大就在 <paramref name="seconds"/> 秒內平滑撐大／移過去，只放大不縮小。
        /// 變身演出在換外型之後用實際量到的新外型再保一次（預測正常的話不會動）。
        /// </summary>
        public void EnsureCovers(Vector2 center, float width, float height, float seconds = 0.25f)
        {
            if (_d == null) return;
            var r = new Rect(center.x - width * 0.5f, center.y - height * 0.5f, Mathf.Max(0.01f, width), Mathf.Max(0.01f, height));
            var u = Rect.MinMaxRect(Mathf.Min(_cover.xMin, r.xMin), Mathf.Min(_cover.yMin, r.yMin),
                                    Mathf.Max(_cover.xMax, r.xMax), Mathf.Max(_cover.yMax, r.yMax));
            const float eps = 0.01f;
            if (u.xMin > _cover.xMin - eps && u.yMin > _cover.yMin - eps && u.xMax < _cover.xMax + eps && u.yMax < _cover.yMax + eps) return;
            _cover = u;
            _fitFromPos = transform.position;
            _fitFromR0 = _r0;
            _fitToPos = u.center;
            _fitToR0 = Mathf.Max(_r0, R0For(u));
            _fitT = 0f;
            _fitDur = Mathf.Max(0.01f, seconds);
        }

        /// <summary>立刻收掉（含殘紅）。</summary>
        public void Kill()
        {
            if (this != null) Destroy(gameObject);
        }

        // ───────────────────────── 內部 ─────────────────────────

        BloodSphereData _d;
        SpriteRenderer _sr, _tintTarget, _tint;
        MaterialPropertyBlock _mpb, _tintMpb;
        readonly Vector4[] _drops = new Vector4[MaxDrops];
        float _t, _flowT, _beatPh;
        bool _swapped, _peaked;
        Rect _cover;
        float _r0;
        Vector3 _fitFromPos, _fitToPos;
        float _fitFromR0, _fitToR0, _fitT, _fitDur;

        float R0For(Rect r)
        {
            float a = r.width * 0.5f / _d.Aspect, b = r.height * 0.5f;
            return _d.Size * CoverMargin * Mathf.Sqrt(a * a + b * b);
        }

        void SetR0(float r0)
        {
            _r0 = Mathf.Max(0.01f, r0);
            transform.localScale = Vector3.one * (2f * Extent * _r0);
        }

        void Init(BloodSphereData d, Material mat, Vector2 center, float coverW, float coverH, string layer, int order, SpriteRenderer tintTarget)
        {
            _d = d;
            _tintTarget = tintTarget;
            transform.position = new Vector3(center.x, center.y, 0f);
            _cover = new Rect(center.x - coverW * 0.5f, center.y - coverH * 0.5f, Mathf.Max(0.05f, coverW), Mathf.Max(0.05f, coverH));
            SetR0(R0For(_cover));

            _sr = gameObject.AddComponent<SpriteRenderer>();
            _sr.sprite = VfxAssets.SquareSprite;   // 1 世界單位寬
            _sr.sharedMaterial = mat;
            _sr.sortingLayerName = layer;
            _sr.sortingOrder = order;

            _mpb = new MaterialPropertyBlock();
            _sr.GetPropertyBlock(_mpb);
            _mpb.SetTexture(IdBloodTex, d.Texture != null ? d.Texture : Texture2D.grayTexture);
            _mpb.SetFloat(IdTexMix, d.Texture != null ? d.TexMix : 0f);
            _mpb.SetFloat(IdTexScale, d.TexScale);
            _mpb.SetFloat(IdExtent, Extent);
            _mpb.SetFloat(IdAsp, d.Aspect);
            _mpb.SetFloat(IdSpec, d.Specular);
            _mpb.SetFloat(IdGlow, d.Glow);
            _mpb.SetFloat(IdFlashR, 0.3f);
            // 顏色用 SetVector 傳原樣 gamma 值（shader 自己轉 Linear；SetColor 會多轉一次）
            _mpb.SetVector(IdColorDeep, (Vector4)d.ColorDeep);
            _mpb.SetVector(IdColorMid, (Vector4)d.ColorMid);
            _mpb.SetVector(IdColorHi, (Vector4)d.ColorHi);
            _mpb.SetVector(IdColorGlow, (Vector4)d.ColorGlow);
            _mpb.SetVector(IdGoldDeep, (Vector4)d.GoldDeep);
            _mpb.SetVector(IdGoldMid, (Vector4)d.GoldMid);
            _mpb.SetVector(IdGoldHi, (Vector4)d.GoldHi);
            _mpb.SetVector(IdGoldGlow, (Vector4)d.GoldGlow);
            Apply(0f);
        }

        void Update()
        {
            if (_d == null) { Destroy(gameObject); return; }
            float dt = Mathf.Min(0.05f, Unscaled ? Time.unscaledDeltaTime : Time.deltaTime);
            _t += dt;
            if (_fitDur > 0f)
            {
                _fitT += dt;
                float k = Smooth(0f, _fitDur, _fitT);
                transform.position = Vector3.Lerp(_fitFromPos, _fitToPos, k);
                SetR0(Mathf.Lerp(_fitFromR0, _fitToR0, k));
                if (_fitT >= _fitDur) _fitDur = 0f;
            }
            Apply(dt);

            if (!_peaked && _t >= _d.PeakStart)
            {
                _peaked = true;
                PeakStarted?.Invoke(_d.SurgeHold, _d.ShakeAmp * _d.SurgeStrength);
            }
            if (!_swapped && _t >= _d.SwapTime)
            {
                _swapped = true;
                var cb = Swap; Swap = null;
                cb?.Invoke();
            }
            if (_t >= Mathf.Max(_d.TotalTime, _d.ShrinkEnd + 0.15f)) Destroy(gameObject);
        }

        void LateUpdate()
        {
            // 殘紅：每幀照抄目標角色當下的那一幀（爬起動畫時 sprite 一直在換），疊在它上面一層
            float ta = TintAlpha(_t);
            if (ta <= 0.001f || _tintTarget == null || !_tintTarget.enabled || !_tintTarget.gameObject.activeInHierarchy)
            {
                if (_tint != null) _tint.enabled = false;
                return;
            }
            if (_tint == null) CreateTint();
            if (_tint == null) return;
            var tt = _tintTarget.transform;
            var mt = _tint.transform;
            mt.SetPositionAndRotation(tt.position, tt.rotation);
            mt.localScale = tt.lossyScale;
            _tint.sprite = _tintTarget.sprite;
            _tint.flipX = _tintTarget.flipX;
            _tint.flipY = _tintTarget.flipY;
            _tint.sortingLayerID = _tintTarget.sortingLayerID;
            _tint.sortingOrder = _tintTarget.sortingOrder + 1;
            _tint.enabled = true;
            var c = _d.TintColor; c.a = ta;
            _tintMpb.SetColor(IdColor, c);
            _tint.SetPropertyBlock(_tintMpb);
        }

        void CreateTint()
        {
            var mat = VfxAssets.SharedMaterial(TintShader);
            if (mat == null) { _tintTarget = null; return; }
            // ⚠ 刻意不掛成角色的子物件：角色身上有不少「掃子物件 SpriteRenderer」的系統（閃白、環境融合…），
            //   掛進去會被當成角色的一部分。改成每幀照抄位置。
            var go = new GameObject("BloodSphere Tint");
            _tint = go.AddComponent<SpriteRenderer>();
            _tint.sharedMaterial = mat;
            _tintMpb = new MaterialPropertyBlock();
        }

        void OnDestroy()
        {
            if (_tint != null) Destroy(_tint.gameObject);
            _tint = null;
        }

        // ── 時間軸 ──

        static float Smooth(float a, float b, float x)
        {
            float u = Mathf.Clamp01((x - a) / Mathf.Max(1e-4f, b - a));
            return u * u * (3f - 2f * u);
        }

        float Surge01(float t)
        {
            if (t < _d.SurgeStart) return 0f;
            if (t < _d.PeakStart) return Smooth(_d.SurgeStart, _d.PeakStart, t);
            if (t < _d.SettleStart) return 1f;
            if (t < _d.ShrinkStart) return 1f - Smooth(_d.SettleStart, _d.ShrinkStart, t);
            return 0f;
        }

        float RadiusK(float t)
        {
            if (t < _d.GrowTime)
            {
                // 兩段（2026-12-11 作者：看不到小顆血球的狀態）：
                // ① 先從身體中心冒出一顆小血珠（跟著心跳鼓動），讓人看清楚「血是從身體裡出來的」；
                // ② 再 ease-out-back 長大包住全身（稍微超過再縮回來，像一口氣鼓起來）。
                float u = t / _d.GrowTime;
                if (u < BeadPortion) return BeadSize * Smooth(0f, 1f, u / BeadPortion);
                float v = (u - BeadPortion) / (1f - BeadPortion), c = 1.4f, m = v - 1f;
                return BeadSize + (1f - BeadSize) * (1f + (c + 1f) * m * m * m + c * m * m);
            }
            if (t < _d.ShrinkStart) return 1f;
            if (t < _d.ShrinkEnd) { float u = (t - _d.ShrinkStart) / _d.ShrinkTime; return 1f - u * u * u; }
            return 0f;
        }

        float Opacity(float t)
            => t < _d.GrowTime ? Mathf.Lerp(_d.GrowOpacity, 1f, Smooth(0f, _d.GrowTime, t)) : 1f;

        float TintAlpha(float t)
        {
            if (_d == null || _d.TintStrength <= 0f || t < _d.ShrinkStart) return 0f;
            if (t < _d.ShrinkEnd) return _d.TintStrength;
            if (_d.TintFade <= 0f) return 0f;
            return _d.TintStrength * (1f - Smooth(_d.ShrinkEnd, _d.ShrinkEnd + _d.TintFade, t));
        }

        static float LubDub(float ph)
        {
            float x = ph - Mathf.Floor(ph);
            float a = (x - 0.06f) / 0.045f, b = (x - 0.24f) / 0.05f;
            return Mathf.Exp(-a * a) + 0.6f * Mathf.Exp(-b * b);
        }

        static float H(int i, int k)
        {
            double x = Math.Sin(i * 127.1 + k * 311.7) * 43758.5453;
            return (float)(x - Math.Floor(x));
        }

        void Apply(float dt)
        {
            float t = _t;
            float s01 = Surge01(t);
            float s = s01 * _d.SurgeStrength;
            float rk = RadiusK(t);
            _beatPh += dt * (1.25f + 1.5f * s01);
            float beat = (t < _d.ShrinkStart && rk > 0f) ? LubDub(_beatPh) * _d.BeatStrength : 0f;
            _flowT += dt * _d.FlowSpeed * (1f + 1.2f * s);

            float flash = 0f;
            float f0 = _d.ShrinkEnd - 0.04f;
            if (_d.FlashAmt > 0f && t > f0 && t < f0 + 0.16f) flash = Mathf.Sin((t - f0) / 0.16f * Mathf.PI) * _d.FlashAmt;

            // 血滴：沿邊緣甩出去、拉絲、落回本體（shader 用 smooth-min 跟本體融在一起）。
            // 時間用元件自己的時鐘，洶湧強度決定甩多遠；只在球完全長好、洶湧有起來時才有。
            int n = Mathf.Min(MaxDrops, _d.DropCount);
            float sm = Mathf.Min(s, 1.6f), sv = Mathf.Min(s, 1f);
            for (int i = 0; i < MaxDrops; i++)
            {
                if (i >= n || rk < 0.999f || s <= 0.05f) { _drops[i] = Vector4.zero; continue; }
                float per = 0.5f + 0.35f * H(i, 1);
                float tt = _t + H(i, 2) * per;
                int k = Mathf.FloorToInt(tt / per);
                float u = tt / per - k;
                float a = H(i, 3) * 6.283f + k * 2.17f;
                float outward = Mathf.Sin(Mathf.PI * u);
                float amp = (0.22f + 0.38f * H(i + k, 4)) * sm;
                float ca = Mathf.Cos(a), sa = Mathf.Sin(a);
                float lift = amp * 0.55f * outward * (H(i, 5) > 0.4f ? 1f : 0.3f);
                float x = ca * _d.Aspect * 0.9f + ca * amp * outward;
                float y = sa * 0.9f + sa * amp * outward + lift;
                float rad = (0.06f + 0.07f * H(i, 6)) * (1f - 0.35f * u) * (0.5f + 0.5f * sv);
                _drops[i] = new Vector4(x, y, rad, 0f);
            }

            // 神化：洶湧一開始就在 GoldTime 秒內由紅轉金，之後一直是金（平復、縮回、最後的閃光都是金）；高光跟著轉金漸強
            float gold = _d.GoldTime > 0f ? Smooth(_d.SurgeStart, _d.SurgeStart + _d.GoldTime, t) : 0f;

            _sr.enabled = rk > 0f || flash > 0f;
            _mpb.SetFloat(IdGold, gold);
            _mpb.SetFloat(IdSpec, _d.Specular + gold * _d.GoldSpecular);
            _mpb.SetFloat(IdRk, rk);
            _mpb.SetFloat(IdT, _flowT);
            _mpb.SetFloat(IdSurge, s);
            _mpb.SetFloat(IdOp, Opacity(t));
            _mpb.SetFloat(IdBeat, beat);
            _mpb.SetFloat(IdFlash, flash);
            _mpb.SetVectorArray(IdDrops, _drops);
            _sr.SetPropertyBlock(_mpb);
        }
    }
}
