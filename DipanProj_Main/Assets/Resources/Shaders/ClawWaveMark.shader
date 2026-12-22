// 墜神爪留在地上的爪痕（2026-12-22）：沿子彈實際走過的路鋪一條帶子（追蹤、反彈轉彎都跟著），帶子上畫黑色的溝。
// 由 Scripts/Weapon/ClawWaveShot.cs 每幀依記錄的路徑重組網格；uv0＝(沿路距離 a, 側向距離 b)，世界單位。
// 對應模擬 tools/art/bloodline_Feralborn/fx/claw_homing_anim.py 的 gouge_path()（作者 2026-12-22：爪痕黑色、沿路忽寬忽窄偶爾斷一小段、三道一次全部消失）。
//   模擬以像素為單位（H＝226px），這裡先把 a、b 換回「模擬像素」再照抄，雜訊格 2／4／6／14px 也照抄。
// ⚠ Linear 色彩空間：暗色半透明在 Linear 疊會淡很多（PROBLEMS E11）⇒ 先在 sRGB 照模擬疊完，最後不透明度改 1−(1−A)^2.0（顏色不是純黑，2.0 比 2.2 接近）。
Shader "Custom/ClawWaveMark"
{
    Properties { }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" }
        Cull Off ZWrite Off Lighting Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            // ── 每幀由程式設 ──
            float _PxPerWorld;   // 模擬像素／世界單位
            float _Ltot;         // 目前爪痕總長（模擬像素）
            float _Fade;         // 1＝在、0＝消失（三道一起）
            float _W0;           // 基準半寬（模擬像素，GouW 0.085 H）
            float4 _O;           // 雜訊偏移（每道不同）；z＝第幾道

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 ab : TEXCOORD0; };

            v2f vert (appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.ab = v.uv; return o; }

            float hash21(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float vnoise(float2 p)
            {
                float2 i = floor(p), f = frac(p); float2 w = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(hash21(i), hash21(i + float2(1, 0)), w.x), lerp(hash21(i + float2(0, 1)), hash21(i + float2(1, 1)), w.x), w.y);
            }
            // 模擬的 vtex(cell)＝格子亂數放大再拉到 0~1；分布比這裡的 value noise 窄 ⇒ 依格子大小收一點（量過標準差）
            float N(float cell, float g, float seedOfs, float s, float p) { return 0.5 + (vnoise(float2(s, p) / cell + seedOfs) - 0.5) * g; }
            float sm(float a, float b, float x) { return smoothstep(a, b, x); }

            void Over(inout float3 C, inout float A, float3 c, float a) { a = saturate(a); C = C * (1.0 - a) + c * a; A = A * (1.0 - a) + a; }

            float4 frag (v2f i) : SV_Target
            {
                const float H = 226.0;
                float a = i.ab.x * _PxPerWorld, b = i.ab.y * _PxPerWorld;
                float ox = _O.x, oy = _O.y, li = _O.z;
                float n2 = N(2, 0.78, 11.3, a + ox, b + oy), n4 = N(4, 0.78, 47.1, a + ox, b + oy);
                float n6 = N(6, 0.85, 83.9, a + ox, b + oy), n14 = N(14, 0.88, 5.7, a + ox, b + oy);
                float w0 = _W0;
                float w = w0 * pow(sm(0.0, 0.55 * H, a), 0.8) * sm(-0.02 * H, 0.14 * H, _Ltot - a) * (0.7 + 0.6 * n14);
                // 沿路忽寬忽窄、偶爾斷一小段（作者 2026-12-22：太直太均勻像鐵軌）
                float nl = N(14, 0.88, 5.7, a / 7.0 + ox, li * 7.0 + oy);
                float ng = N(14, 0.88, 5.7, a / 5.0 + oy, li * 13.0 + ox);
                w = w * (0.55 + 0.9 * nl) * sm(0.10, 0.22, ng);
                float best = abs(b);
                float edge = abs(b) + (n4 - 0.5) * 0.45 * w + (n2 - 0.5) * 2.5;
                float inside = (edge < w && best < w0 * 2.5) ? 1.0 : 0.0;
                float wm = max(w, 1e-3);
                float depth = saturate(1.0 - edge / wm);
                float edgeOk = sm(0.0, 0.8, w);

                float3 C = 0; float A = 0;
                float3 dark = float3(0.10, 0.08, 0.075) * (0.6 + 0.6 * n6) * (1.0 - 0.35 * depth);
                Over(C, A, dark, inside * _Fade * edgeOk * saturate(depth * 4.0));
                float shd = (edge >= w && edge < w * 2.6 && best < w0 * 2.5) ? 1.0 : 0.0;
                Over(C, A, float3(0.12, 0.10, 0.09), shd * _Fade * (1.0 - saturate((edge - w) / (1.6 * wm))) * 0.35 * edgeOk);
                float core = saturate(1.0 - abs(b + (n4 - 0.5) * 0.3 * w) / max(w * 0.32, 1e-3));
                Over(C, A, float3(0.03, 0.025, 0.025), inside * _Fade * core * 0.6 * edgeOk);   // 黑色爪痕：溝底再壓深
                if (A < 0.002) discard;
                float A2 = 1.0 - pow(1.0 - A, 2.0);                                                  // Linear 補償（E11）
                return float4(GammaToLinearSpace(C / A) * A2, A2);
            }
            ENDCG
        }
    }
    Fallback Off
}
