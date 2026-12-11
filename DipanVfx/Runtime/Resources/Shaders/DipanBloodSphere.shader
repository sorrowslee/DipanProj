// 血統變身的血球（2026-12-11，DipanVfx；說明見 readme/DIPAN_VFX.md §4f）。
// 畫在一張全白正方形上（VfxAssets.SquareSprite），程式把它放大到「血球基準半徑 R0 × 2 × _Extent」。
// shader 裡的座標一律以 R0 為單位（p＝距中心幾個 R0），所以跟解析度、角色大小無關。
//
//   輪廓：橢圓 SDF ＋ 依角度的噪聲起伏（只作用在外圈，中心不動，否則中心會出現放射條紋）＋ 血滴 smooth-min 融合（拉絲）。
//   立體：把 SDF 當高度場（球面），有限差分求法線 → 漫射、高光、Fresnel 邊緣、背光透紅。
//   表面：domain warp 流動花紋（程序）× GPT 血液紋理，加漩渦、暗色紋絡、心臟般的中心紅光、破掉的小泡。
//
// ⚠ 色彩：整段照 2026-12-11 瀏覽器原型的公式在 **gamma 空間**算，輸出前才用 lin() 轉 Linear（專案是 Linear 色彩空間）。
//   所以顏色參數用 SetVector 傳「原樣的 gamma 值」，不要用 SetColor（那個會先自己轉一次 Linear → 顏色變淡）。
// 神化（2026-12-11，第 2 階→第 3 階）：_Gold 0→1 時色帶、外圈光、中心光、邊緣、背光、縮回閃光、高光全部由紅轉金；
//   作者在瀏覽器原型看過定案（轉金 0.9 秒、金色高光 0.6）。_Gold＝0 時跟原本的紅血一模一樣。
// GPT 血液紋理只取**明暗**（亮度 ÷ 平均亮度 0.12 當調變），顏色一律由色帶決定——直接混紋理的紅色的話，金球上會殘留紅紋。
// 混合：premultiplied alpha（血球本體 alpha、外圈紅光與縮回閃光是加色）。
Shader "Custom/DipanBloodSphere"
{
    Properties
    {
        [PerRendererData] _MainTex ("（不用，SpriteRenderer 需要）", 2D) = "white" {}
        _BloodTex ("血液紋理（可平鋪）", 2D) = "gray" {}
        _TexMix ("紋理比重", Range(0, 1)) = 0.55
        _TexScale ("紋理密度", Float) = 0.7
        _Extent ("畫布半寬（R0 單位）", Float) = 2.6
        _Rk ("目前半徑（R0 單位）", Float) = 1
        _Asp ("橫向比例", Float) = 1.25
        _T ("流動時間", Float) = 0
        _Surge ("洶湧", Float) = 0
        _Op ("不透明度", Range(0, 1)) = 1
        _Beat ("心跳", Float) = 0
        _Spec ("濕潤高光", Float) = 0
        _Glow ("外圈紅光", Float) = 1
        _Flash ("縮回閃光", Float) = 0
        _FlashR ("閃光半徑（R0 單位）", Float) = 0.3
        _ColorDeep ("暗部（gamma）", Vector) = (0.17, 0, 0.016, 1)
        _ColorMid ("中間（gamma）", Vector) = (0.5, 0.02, 0.04, 1)
        _ColorHi ("亮紋（gamma）", Vector) = (0.95, 0.16, 0.12, 1)
        _ColorGlow ("外圈紅光（gamma）", Vector) = (0.75, 0.03, 0.03, 1)
        _Gold ("轉金程度", Range(0, 1)) = 0
        _GoldDeep ("金：暗部（gamma）", Vector) = (0.32, 0.17, 0.02, 1)
        _GoldMid ("金：中間（gamma）", Vector) = (0.86, 0.56, 0.12, 1)
        _GoldHi ("金：亮紋（gamma）", Vector) = (1, 0.92, 0.55, 1)
        _GoldGlow ("金：外圈光（gamma）", Vector) = (0.95, 0.7, 0.2, 1)
        _Fade ("整體淡出", Range(0, 1)) = 1
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }
        Cull Off
        Lighting Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _BloodTex;
            float _TexMix, _TexScale, _Extent, _Rk, _Asp, _T, _Surge, _Op, _Beat, _Spec, _Glow, _Flash, _FlashR, _Fade;
            float4 _ColorDeep, _ColorMid, _ColorHi, _ColorGlow;
            float _Gold;
            float4 _GoldDeep, _GoldMid, _GoldHi, _GoldGlow;
            // 血滴：xy＝相對中心位置、z＝半徑（都是 R0 單位），z<=0＝沒有。由 BloodSphereFx 每幀用 MaterialPropertyBlock 填。
            float4 _Drops[16];

            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            float hs(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float ns(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(hs(i), hs(i + float2(1, 0)), f.x), lerp(hs(i + float2(0, 1)), hs(i + float2(1, 1)), f.x), f.y);
            }
            float fbm(float2 p)
            {
                float v = 0.0, a = 0.5;
                for (int i = 0; i < 5; i++)
                {
                    v += a * ns(p);
                    p = float2(1.6 * p.x - 1.2 * p.y, 1.2 * p.x + 1.6 * p.y);
                    a *= 0.5;
                }
                return v;
            }
            float smin(float a, float b, float k)
            {
                float h = saturate(0.5 + 0.5 * (b - a) / k);
                return lerp(b, a, h) - k * h * (1.0 - h);
            }

            float sdf(float2 p)
            {
                float2 q = p / float2(_Asp, 1.0);
                float r = length(q);
                float2 dir = q / max(r, 1e-4);
                float t = _T;
                float n1 = ns(dir * 1.7 + float2(t * 0.9, -t * 0.7)) - 0.5;
                float n2 = ns(dir * 4.3 + float2(-t * 2.3, t * 1.9)) - 0.5;
                float n3 = ns(dir * 9.0 + float2(t * 4.0, t * 3.1)) - 0.5;
                float boil = (n1 * 0.24 + n2 * 0.12 + n3 * 0.05) * _Surge + n1 * 0.05;
                float R = max(_Rk, 1e-4) * (1.0 + _Beat * 0.06);
                // 起伏只作用在外圈：中心的高度若跟著角度變，算出來的法線會變成一圈放射條紋（原型踩過）
                float d = r - R * (1.0 + boil * smoothstep(0.25, 0.85, r / R));
                for (int i = 0; i < 16; i++)
                {
                    if (_Drops[i].z > 0.0)
                        d = smin(d, length(p - _Drops[i].xy) - _Drops[i].z, _Rk * 0.24);
                }
                return d;
            }
            // gamma → Linear（Linear 專案才轉）。加色項要「先乘強度再轉」，在暗背景上的亮度才跟 gamma 原型一致。
            float3 lin(float3 c)
            {
                #if defined(UNITY_COLORSPACE_GAMMA)
                return c;
                #else
                return GammaToLinearSpace(max(c, 0.0));
                #endif
            }
            float hgt(float d) { float s = saturate(-d / max(_Rk, 1e-4)); return sqrt(s * (2.0 - s)); }

            float4 frag(v2f i) : SV_Target
            {
                float2 p = (i.uv - 0.5) * 2.0 * _Extent;
                float4 outc = float4(0, 0, 0, 0);

                // ⚠ 刻意不用 if 分支跳過球外的像素：下面的 tex2D 與 fwidth 是要算像素梯度的指令，
                //   放在分支裡在 Metal 等平台可能編不過或取樣錯亂。整塊照算，最後用 alive 遮掉（畫布只有血球附近一小塊，又只播幾秒）。
                float alive = step(0.004, _Rk);
                float d = sdf(p);
                float aw = max(fwidth(d), 1e-4);

                const float e = 0.012;
                float h0 = hgt(d), hx = hgt(sdf(p + float2(e, 0))), hy = hgt(sdf(p + float2(0, e)));
                float t = _T;
                float2 q = p / max(_Rk, 1e-3);

                // 流動花紋：domain warp ＋ 漩渦（洶湧時更快更扭）
                float rr = length(q / float2(_Asp, 1.0));
                float sw = (1.0 - saturate(rr)) * (0.4 + 1.6 * _Surge) * sin(t * 0.35);
                float2 uv = q / (0.45 + 0.55 * h0);
                float cs = cos(sw), sn = sin(sw);
                uv = float2(cs * uv.x + sn * uv.y, -sn * uv.x + cs * uv.y);
                float2 w = float2(fbm(uv * 1.8 + float2(t * 0.25, 0.0)), fbm(uv * 1.8 + float2(5.2, -t * 0.3)));
                float f = fbm(uv * 2.4 + w * (1.3 + _Surge * 2.2) + float2(-t * 0.18, t * 0.14));
                float vn = 1.0 - abs(ns(uv * 3.1 + w * 2.0 + t * 0.1) * 2.0 - 1.0);
                vn = pow(vn, 10.0);

                float3 n = normalize(float3(-(hx - h0) / e * _Rk * 0.9, -(hy - h0) / e * _Rk * 0.9, 1.0));
                n.xy += (w - 0.5) * (0.25 + 0.55 * _Surge);
                n = normalize(n);

                // 破掉的小泡（只在洶湧時，薄薄一圈泡膜反光）
                float2 bp = uv * 5.0 + float2(0.0, t * 0.6);
                float2 bi = floor(bp);
                float2 bo = float2(hs(bi), hs(bi + 7.0)) * 0.6 + 0.2;
                float bd = length(frac(bp) - bo);
                float bl = frac(hs(bi + 3.0) + t * 0.5);
                float brad = 0.18 * sin(bl * 3.14159) * (0.7 + 0.8 * hs(bi + 5.0));
                float bub = (smoothstep(brad, brad - 0.025, bd) - smoothstep(brad - 0.04, brad - 0.08, bd))
                          * step(0.8, hs(bi + 11.0)) * _Surge * h0;

                // 顏色（gamma 空間）：程序色帶（神化時紅 → 金），再乘上 GPT 血液紋理的明暗
                float3 cDeep = lerp(_ColorDeep.rgb, _GoldDeep.rgb, _Gold);
                float3 cMid = lerp(_ColorMid.rgb, _GoldMid.rgb, _Gold);
                float3 cHi = lerp(_ColorHi.rgb, _GoldHi.rgb, _Gold);
                float3 col = lerp(cDeep, cMid, smoothstep(0.28, 0.72, f));
                col = lerp(col, cHi, smoothstep(0.72, 0.95, f) * 0.55);
                float3 tex = tex2D(_BloodTex, uv * _TexScale + w * 0.35 + float2(t * 0.03, -t * 0.02)).rgb;
                #if !defined(UNITY_COLORSPACE_GAMMA)
                tex = LinearToGammaSpace(tex);
                #endif
                float tl = dot(tex, float3(0.3, 0.59, 0.11)) / 0.12;   // 0.12＝血液紋理的平均亮度 ⇒ 平均調變≈1
                col = lerp(col, col * clamp(tl, 0.0, 2.2), _TexMix);
                col *= 1.0 - vn * 0.55;
                float core = exp(-rr * rr * 2.6);
                col += lerp(float3(0.85, 0.06, 0.04), float3(1.0, 0.8, 0.35), _Gold) * core * (0.18 + 0.5 * _Beat + 0.25 * _Surge);

                float3 L = normalize(float3(-0.45, 0.6, 0.7));
                float df = saturate(dot(n, L));
                col *= 0.42 + 0.78 * df;
                float3 Hv = normalize(L + float3(0, 0, 1));
                float nh = max(dot(n, Hv), 0.0);
                col += lerp(float3(1.0, 0.86, 0.82), float3(1.0, 0.95, 0.78), _Gold) * (pow(nh, 70.0) * 1.1 + pow(nh, 14.0) * 0.12) * _Spec;
                col += lerp(float3(1.0, 0.55, 0.5), float3(1.0, 0.9, 0.6), _Gold) * bub * 0.28 * _Spec;
                float fr = pow(1.0 - n.z, 3.0);
                col = lerp(col, lerp(float3(0.22, 0.0, 0.015), float3(0.28, 0.14, 0.0), _Gold), fr * 0.45);
                col += lerp(float3(1.0, 0.12, 0.08), float3(1.0, 0.85, 0.45), _Gold) * pow(1.0 - n.z, 7.0) * 0.35;

                float a = smoothstep(aw, -aw, d) * _Op * alive;
                outc = float4(lin(col) * a, a);
                float g = exp(-max(d, 0.0) / (max(_Rk, 1e-3) * 0.22)) * (1.0 - a) * (0.10 + 0.22 * _Surge + 0.1 * _Beat) * _Glow * alive;
                outc.rgb += lin(lerp(_ColorGlow.rgb, _GoldGlow.rgb, _Gold) * g);

                float fl = _Flash * exp(-dot(p, p) / (_FlashR * _FlashR + 1e-4));
                outc.rgb += lin(lerp(float3(1.0, 0.35, 0.3), float3(1.0, 0.92, 0.6), _Gold) * fl);
                outc.a = max(outc.a, fl * 0.6);

                return outc * _Fade * i.color.a;
            }
            ENDCG
        }
    }
    Fallback Off
}
