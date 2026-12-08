// 九尾天狐的「九尾開屏」（第三階神格特效：九條實體狐尾從背後開屏成大半圓，再從尾尖往根崩解成櫻花瓣飄落）——
// 由 Scripts/Gacha/BloodlineFoxTail.cs 每幀建網格。見 readme/BLOODLINE.md §5b〈`TailStyle`：九尾開屏〉。
//
// 同一支 shader 畫三種東西（uv2.y 分辨）：
//   ① 尾巴（uv2.y＝0）：沿每條尾巴中心線鋪的帶子，毛色全部程式算（不用貼圖）。
//        uv0＝(s 沿尾巴 0→1, v 橫向 −1~+1；+1＝外彎側；網格半寬＝可見半寬×(1+Fur)，多出來那圈長毛尖)
//        uv1＝(崩解前緣 d：1＝完整、往 0 走＝從尾尖往根碎掉, vis＝可見半寬／網格半寬)
//        uv2＝(亂數種子, 0)
//      第三版（2026-12-08，作者：沒有厚重感、毛茸茸的感覺，看起來是薄薄一片）＝毛邊（一根根往尾尖傾斜、成簇、末端漸透的毛尖）
//      ＋圓柱體光影（外彎側受光、內彎側陰影帶）＋短毛絲紋理＋三筆收攏的毛束。
//   ③ 投影帶（uv2.y＝2）：每條尾巴本體之前先畫一條偏右下、寬一點的柔和暗帶，把後面那幾條壓暗（黑色、只有 alpha）。
//   ② 花瓣（uv2.y＝1）：一片一個方片，櫻花瓣的形狀在這裡算（橢圓＋花瓣尖端的小缺口），不用貼圖。
//        uv0＝花瓣本地座標（形狀定義域：x 約 ±0.35、y 約 −0.45～0.55；外圈描邊放大 1.08 倍）
//        color.a＝透明度（出生淡入、落地後淡出）
//
// ⚠ 算式逐項對應 tools/art/bloodline_Qingqiuborn/fx/sim_tails.py（作者看過那支的 GIF 定稿）；改一邊要兩邊一起改。
// ⚠ 顏色用 sRGB 數值算（跟模擬一樣），最後才轉線性：專案是 Linear 色彩空間，Properties 的顏色進來是線性值，
//   所以先轉回 sRGB 再算，不然明暗乘法、lerp 的結果會跟模擬差一截（PROBLEMS E11 同一個根源）。
// ⚠ premultiplied alpha（Blend One OneMinusSrcAlpha）。
Shader "Custom/BloodlineFoxTail"
{
    Properties
    {
        _TailDark ("尾巴：暗部／毛溝", Color) = (0.361, 0.329, 0.322, 1)    // sRGB (92,84,82)
        _TailMid ("尾巴：根部底色", Color) = (0.588, 0.545, 0.522, 1)      // sRGB (150,139,133)
        _TailLight ("尾巴：尾段底色", Color) = (0.871, 0.827, 0.788, 1)    // sRGB (222,211,201)
        _TailTip ("尾巴：白尾尖", Color) = (0.941, 0.918, 0.886, 1)        // sRGB (240,234,226)
        _ShadowAlpha ("尾巴之間的投影濃度", Range(0, 1)) = 0.45
        _Pink ("尾巴：崩解處染的粉", Color) = (0.965, 0.714, 0.792, 1)     // sRGB (246,182,202)
        _PetalRim ("花瓣：外圈", Color) = (0.925, 0.588, 0.698, 1)         // sRGB (236,150,178)
        _PetalFill ("花瓣：本體", Color) = (0.980, 0.753, 0.824, 1)        // sRGB (250,192,210)
        _PetalCore ("花瓣：中心亮部", Color) = (1.0, 0.886, 0.922, 1)      // sRGB (255,226,235)
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" }
        Cull Off
        Lighting Off
        ZWrite Off
        Blend One OneMinusSrcAlpha   // premultiplied（見檔頭）

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            float4 _TailDark, _TailMid, _TailLight, _TailTip, _Pink;
            float _ShadowAlpha;
            float4 _PetalRim, _PetalFill, _PetalCore;

            struct appdata
            {
                float4 vertex : POSITION;
                float4 color  : COLOR;
                float2 uv0    : TEXCOORD0;
                float2 uv1    : TEXCOORD1;
                float2 uv2    : TEXCOORD2;
            };
            struct v2f
            {
                float4 pos   : SV_POSITION;
                float4 color : COLOR;
                float2 uv0   : TEXCOORD0;
                float2 uv1   : TEXCOORD1;
                float2 uv2   : TEXCOORD2;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.uv0 = v.uv0; o.uv1 = v.uv1; o.uv2 = v.uv2;
                return o;
            }

            // ── sRGB ↔ 線性（見檔頭）──
            float3 G(float4 c)
            {
            #ifdef UNITY_COLORSPACE_GAMMA
                return c.rgb;
            #else
                return LinearToGammaSpace(c.rgb);
            #endif
            }
            float3 ToOut(float3 c)
            {
            #ifdef UNITY_COLORSPACE_GAMMA
                return c;
            #else
                return GammaToLinearSpace(c);
            #endif
            }

            float hash1(float n) { return frac(sin(n * 127.1) * 43758.5453); }
            float hash2(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            // 1D 平滑 value noise（同模擬的 vnoise）
            float vnoise(float x, float seed)
            {
                float i = floor(x); float f = x - i; float u = f * f * (3 - 2 * f);
                return lerp(hash1(i + seed * 37.1), hash1(i + 1 + seed * 37.1), u);
            }

            // ───────────── 尾巴 ─────────────
            static const float JIT = 0.14;   // 崩解前緣的碎裂帶寬（沿尾巴長度的比例）

            static const float FURK = 30.0;   // 每單位尾長幾根毛尖

            float4 FragTail(v2f i, float fwAv)
            {
                float s = saturate(i.uv0.x), v = i.uv0.y;
                float d = i.uv1.x, vis = max(i.uv1.y, 1e-5);
                float seed = i.uv2.x;
                bool up = v > 0;
                float vn = v / vis;                 // 本體 −1~+1，|vn|>1 是毛邊那一圈
                float avn = abs(vn);
                float fwn = max(fwAv, 1e-4) / vis;

                // ── 毛邊：沿兩側一根根毛尖（往尾尖傾斜、長短亂數、成簇），根部與尾尖附近收短；末端漸透 ──
                float side = up ? 0.0 : 91.0;
                float q = s * FURK + side * 0.19 + 3.0 * vnoise(s * 5 + side, seed);
                float f = frac(q);
                float r = hash1(floor(q) + seed * 13 + side);
                float spike = pow(f, 1.4) * pow(1 - f, 0.45) / 0.62;
                float clump = 0.25 + 0.75 * smoothstep(0.25, 0.75, vnoise(s * 6 + side * 0.3, seed + 5));
                float reach = (1.0 / vis - 1) * (0.45 + 0.55 * r) * spike * clump
                            * smoothstep(0.05, 0.22, s) * (1 - smoothstep(0.88, 1.0, s));
                float edge = 1 + reach - 0.04 * (1 - spike);
                if (avn >= edge) discard;
                float a = saturate((edge - avn) / max(fwn, 1e-4));
                a *= 1 - 0.55 * smoothstep(1.0, max(edge, 1.001), avn);

                bool dis = d < 0.999;
                if (dis)
                {
                    // 每一小格各自碎掉的時機（模擬是 14 帶 × 110 段；這裡更細，碎得更自然）
                    float c = hash2(float2(floor(s * 220), floor((clamp(vn, -1.3, 1.3) + 1) * 14)) + seed);
                    if (s >= d + JIT * (c - 0.5)) discard;
                }

                // ── 圓柱體光影：法線 (x, nz)，光從外彎側＋正面來 ──
                float3 mid = G(_TailMid), dark = G(_TailDark), tip = G(_TailTip);
                float x = clamp(vn, -1, 1);
                float nz = sqrt(max(0, 1 - x * x));
                float diff = saturate(0.38 * x + 0.80 * nz + 0.08);
                float tt = saturate(0.10 + 0.62 * diff + 0.22 * smoothstep(0.15, 1.0, s));
                float3 base = lerp(mid * 0.78, G(_TailLight), tt);
                base *= 1 - 0.20 * smoothstep(0.25, 0.95, -x);                             // 內彎側的陰影帶

                // ── 短毛絲：橫向 20 根、沿長度斷成一段段，每段亮度不同，根與根之間一條細暗線 ──
                float q2 = vn * 20 + 1.6 * vnoise(s * 4, seed + 3);
                float sid = floor(q2), fl = q2 - sid;
                float seg = floor(s * 14 + hash1(sid + seed) * 7);
                float hv = hash2(float2(sid + seed, seg));
                base *= 1 + (hv - 0.5) * 0.12;
                base *= 1 - 0.05 * (1 - smoothstep(0.0, 0.28, fl));

                // ── 三筆往尾尖收攏的毛束 ──
                float sp = pow(s, 1.5), sq = pow(1 - s, 1.15);
                float win = smoothstep(0.12, 0.32, s) * (1 - smoothstep(0.78, 0.94, s));
                base = lerp(base, dark, (1 - smoothstep(0.0, 0.09, abs(vn - (-0.55 * sq + 0.28 * sp)))) * win * 0.22);
                base = lerp(base, dark, (1 - smoothstep(0.0, 0.09, abs(vn - ( 0.02 * sq + 0.28 * sp)))) * win * 0.18);
                base = lerp(base, dark, (1 - smoothstep(0.0, 0.09, abs(vn - ( 0.52 * sq + 0.28 * sp)))) * win * 0.15);

                // 毛邊那一圈：外彎側（受光）偏亮、內彎側偏暗
                float rimz = smoothstep(0.92, 1.25, avn);
                base = up ? lerp(base, tip, rimz * 0.25) : base * (1 - 0.18 * rimz);
                base *= 0.66 + 0.34 * smoothstep(0.0, 0.30, s);                            // 根部陰影
                base = lerp(base, tip, smoothstep(0.80, 1.0, s) * 0.55);                   // 尾尖偏白
                if (dis) base = lerp(base, G(_Pink), smoothstep(d - 0.16, d, s) * 0.8);    // 崩解處染粉
                return float4(ToOut(saturate(base)) * a, a);
            }

            // 投影帶：黑色、只有 alpha（premultiplied 下＝把底下壓暗）
            float4 FragShadow(v2f i)
            {
                float s = saturate(i.uv0.x), av = abs(i.uv0.y), d = i.uv1.x;
                float a = _ShadowAlpha * (1 - smoothstep(0.45, 1.0, av)) * smoothstep(0.0, 0.12, s) * (1 - smoothstep(0.80, 0.98, s));
                if (d < 0.999) a *= 1 - smoothstep(d - 0.12, d, s);
                return float4(0, 0, 0, a);
            }

            // ───────────── 花瓣 ─────────────
            // 形狀＝模擬的 petal_shape()：寬度 0.32·sin(π·y^0.9·0.82)，尖端一個 V 形缺口
            float PetalInside(float2 p)
            {
                float y = p.y + 0.45;
                if (y < 0 || y > 1) return 0;
                float hw = 0.32 * sin(3.14159265 * pow(y, 0.9) * 0.82);
                float ax = abs(p.x);
                if (ax > hw) return 0;
                if (y > 0.86 && ax < 0.13 && y > 0.86 + 0.14 * ax / 0.13) return 0;
                return 1;
            }
            // 4 點超取樣（花瓣很小，邊緣不做會鋸齒）
            float PetalCov(float2 p, float2 dx, float2 dy)
            {
                return 0.25 * (PetalInside(p + 0.25 * dx + 0.25 * dy) + PetalInside(p - 0.25 * dx + 0.25 * dy)
                             + PetalInside(p + 0.25 * dx - 0.25 * dy) + PetalInside(p - 0.25 * dx - 0.25 * dy));
            }

            float4 FragPetal(v2f i, float2 dx, float2 dy)
            {
                float2 p = i.uv0;
                float rim = PetalCov(p / 1.08, dx / 1.08, dy / 1.08);
                if (rim <= 0) discard;
                float fill = PetalCov(p, dx, dy);
                float2 sc = float2(0.62, 0.7);
                float core = PetalCov((p - float2(0, 0.08)) / sc, dx / sc, dy / sc);
                float3 col = G(_PetalRim);
                col = lerp(col, G(_PetalFill), fill);
                col = lerp(col, G(_PetalCore), core);
                float a = rim * i.color.a;
                return float4(ToOut(col) * a, a);
            }

            float4 frag(v2f i) : SV_Target
            {
                // ⚠ 微分（fwidth／ddx／ddy）一律在分支「之前」算好再傳進去：放在 if／discard 之後，部分顯示卡會算錯或編不過。
                float fwAv = fwidth(abs(i.uv0.y));
                float2 dx = ddx(i.uv0), dy = ddy(i.uv0);
                if (i.uv2.y > 1.5) return FragShadow(i);
                if (i.uv2.y > 0.5) return FragPetal(i, dx, dy);
                return FragTail(i, fwAv);
            }
            ENDCG
        }
    }
}
