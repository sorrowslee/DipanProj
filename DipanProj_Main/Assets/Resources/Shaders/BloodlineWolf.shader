// 芬里爾的「大氅化狼」（第三階神格特效，2026-12-22）——由 Scripts/Gacha/BloodlineWolf.cs 每幀擺一個方片、設材質參數。
// 見 readme/BLOODLINE.md §5b〈`WolfStyle`：大氅化狼〉。
//
// 方片 uv0：0~1＝狼貼圖（原點左下），四邊各多留 _Pad（給鬃毛擺動／往左下流散／外緣光的空間）。面向左由程式鏡射頂點，uv 不變。
//   ① 生長座標 G＝0.62·v＋0.38·u（0＝左下鬃尾＝大氅端，1＝頭）＋兩層 value noise（毛束感）。
//   ② 取樣點位移（貼圖像素，對照模擬的 480×512）：鬃毛擺動（越靠鬃尾越大）＋怒吼時頭頸鬃毛往後吹（_Flare）＋散去時往左下流（_Dis）。
//   ③ 低吼圖／怒吼圖依 _Roar 混合（換圖很快，被衝刺動作蓋過）。
//   ④ alpha：本體 × _BodyAlpha × 長出遮罩（_Grow，由尾往頭）×（1－散去遮罩）（_Dis，由頭往尾）。
//   ⑤ 顏色：轉回 sRGB 壓黑（pow _Gamma × _Dark），留銀灰毛尖。
//   ⑥ 加色：輪廓外一圈銀灰微光（8 點取樣 alpha）、金眼核心（_EyeTex 遮罩）＋金眼光暈（以眼睛中心算的高斯）。
//
// ⚠ 算式對應 tools/art/bloodline_Feralborn/fx/wolf_sim.py（作者看過 v4 影片後定稿）；改一邊要一起改。
// ⚠ 顏色一律用 sRGB 數值算、最後才轉線性（同 BloodlineWingGhost）。premultiplied alpha（Blend One OneMinusSrcAlpha）。
// ⚠ Linear 色彩空間：半透明的黑疊在亮地板上會比模擬（sRGB 混色）淡（PROBLEMS E11 的反方向），所以 _BodyAlpha 預設 0.80（模擬 0.68）；加色的金光則會比模擬亮，光暈先 ×0.6。實機再調。
Shader "Custom/BloodlineWolf"
{
    Properties
    {
        _MainTex ("低吼（程式帶入）", 2D) = "white" {}
        _RoarTex ("怒吼（程式帶入）", 2D) = "white" {}
        _EyeTex ("金眼遮罩 R＝低吼 G＝怒吼（程式帶入）", 2D) = "black" {}
        _BodyAlpha ("狼身不透明度", Range(0, 1)) = 0.80
        _Dark ("壓黑", Range(0, 1.5)) = 0.80
        _Gamma ("壓黑曲線", Range(0.5, 2.5)) = 1.25
        _RimColor ("外緣微光（sRGB 0~1）", Vector) = (0.62, 0.64, 0.70, 0)
        _RimGain ("外緣微光強度", Range(0, 2)) = 0.30
        _EyeCore ("金眼核心（sRGB 0~1）", Vector) = (1.0, 0.85, 0.45, 0)
        _EyeGlow ("金眼光暈（sRGB 0~1）", Vector) = (1.0, 0.62, 0.12, 0)
        _EyeGlowGain ("金眼光暈強度", Range(0, 3)) = 0.6
        _SwayPx ("鬃毛擺動（貼圖像素）", Float) = 5
        _BlowPx ("怒吼吹鬃（貼圖像素）", Float) = 14
        _FlowPx ("散去往左下流（貼圖像素）", Float) = 60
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

            sampler2D _MainTex, _RoarTex, _EyeTex;
            float _BodyAlpha, _Dark, _Gamma, _RimGain, _EyeGlowGain, _SwayPx, _BlowPx, _FlowPx;
            float4 _RimColor, _EyeCore, _EyeGlow;
            // ── 每幀由程式設 ──
            float _Alpha;      // 整體（保險：中途被收掉時淡出）
            float _WolfTime;   // 擺動用的時間（deltaTime 累加：暫停凍住）
            float _Grow;       // 長出進度 p×1.3（≥1.3＝全長出）
            float _Dis;        // 散去進度 q×1.35（<0＝還沒散）
            float _Roar;       // 0＝低吼圖、1＝怒吼圖
            float _Flare;      // 怒吼吹鬃 0~1
            float _Eye;        // 金眼亮度（>1＝吼的瞬間爆亮）
            float4 _EyeA;      // 低吼眼中心 uv.xy、半徑（× 貼圖高）z
            float4 _EyeB;      // 怒吼眼中心
            float _Aspect;     // 貼圖寬／高
            float _RimUv;      // 外緣光取樣半徑（uv.y）

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            v2f vert (appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; return o; }

            float hash21(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float vnoise(float2 p)
            {
                float2 i = floor(p), f = frac(p); float2 w = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(hash21(i), hash21(i + float2(1, 0)), w.x), lerp(hash21(i + float2(0, 1)), hash21(i + float2(1, 1)), w.x), w.y);
            }
            float3 toG(float3 c) { return LinearToGammaSpace(max(c, 0.0)); }
            float3 toL(float3 c) { return GammaToLinearSpace(max(c, 0.0)); }

            // 貼圖外＝透明（不用 if 提早 return：取樣不放在分支裡，免得 gradient 指令在流程控制中的編譯問題）
            float inside(float2 uv) { return step(0.0, uv.x) * step(uv.x, 1.0) * step(0.0, uv.y) * step(uv.y, 1.0); }
            float4 sampleBody(float2 uv)
            {
                float4 a = tex2D(_MainTex, uv), b = tex2D(_RoarTex, uv);
                return lerp(a, b, _Roar) * inside(uv);
            }

            float4 frag (v2f i) : SV_Target
            {
                float2 uv = i.uv;
                float vs = 1.0 - uv.y;                                   // 模擬的 v（往下）
                float G = saturate(0.62 * uv.y + 0.38 * uv.x);
                float nz = saturate((0.6 * vnoise(uv * float2(21.3 * _Aspect, 21.3)) + 0.4 * vnoise(uv * float2(73.0 * _Aspect, 73.0) + 17.0) - 0.5) * 1.8 + 0.5);
                float headW = saturate((G - 0.55) / 0.3);

                float sway = _SwayPx * sin(6.2831853 * 0.55 * _WolfTime + vs * 5.5) * pow(1.0 - G, 1.5);
                float blow = _Flare * (_BlowPx * headW * (0.6 + 0.8 * nz) + 4.0 * sin(_WolfTime * 40.0 + vs * 20.0) * headW);
                float flow = 0.0;
                if (_Dis > -1.0)
                {
                    float front = (1.0 - G) + (nz - 0.5) * 0.35;
                    flow = saturate(_Dis - front) * _FlowPx;
                }
                // 位移以模擬貼圖（480×512）的像素為單位
                float2 suv = uv + float2((sway + blow + flow * 0.8) / 480.0, (flow * 0.6 - blow * 0.3) / 512.0);
                float4 c = sampleBody(suv);                              // 直通 alpha（貼圖本身），顏色已是線性

                float m = 1.0;
                m *= smoothstep(-0.06, 0.06, _Grow - (G + (nz - 0.5) * 0.3));
                if (_Dis > -1.0) m *= 1.0 - smoothstep(-0.05, 0.12, _Dis - ((1.0 - G) + (nz - 0.5) * 0.35));
                float a = c.a * _BodyAlpha * m * _Alpha;

                float3 body = toL(pow(saturate(toG(c.rgb)), _Gamma) * _Dark);
                float3 col = body * a;                                    // premultiplied

                // 外緣微光：只在輪廓外（周圍 8 點平均 alpha ×1.6 － 本點 alpha）
                float r = _RimUv;
                float s = 0.0;
                [unroll] for (int k = 0; k < 8; k++)
                {
                    float an = k * 0.7853982;
                    s += sampleBody(suv + float2(cos(an) * r / _Aspect, sin(an) * r)).a;
                }
                // ⚠ ×(1－本點 alpha)＝只在輪廓外（同 WingGhost 的教訓）：Linear 空間加色在暗色狼身上很重，漏進身體會整隻變灰白（port_check 抓到）
                float rim = saturate(s / 8.0 * 1.6 - c.a) * (1.0 - c.a) * _RimGain * m * _Alpha;
                col += toL(_RimColor.rgb) * rim;

                // 金眼
                float2 em = tex2D(_EyeTex, suv).rg * inside(suv);
                if (_Eye > 0.0)
                {
                    float core = lerp(em.r, em.g, _Roar);
                    float4 E = lerp(_EyeA, _EyeB, _Roar);
                    float2 d = (uv - E.xy) * float2(_Aspect, 1.0);
                    float sig = E.z + lerp(0.010, 0.017, saturate(_Eye - 1.0));
                    float glow = exp(-dot(d, d) / (2.0 * sig * sig)) * min(_Eye, 1.8) * _EyeGlowGain;
                    // 金眼不跟著散（模擬：頭散掉後金眼還停一下才熄，由程式的 _Eye 控制）
                    col += (toL(_EyeGlow.rgb) * glow + toL(_EyeCore.rgb) * core * min(_Eye, 1.0)) * _Alpha;
                }
                return float4(col, a);
            }
            ENDCG
        }
    }
    Fallback Off
}
