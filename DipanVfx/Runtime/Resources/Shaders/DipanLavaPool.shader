// 岩漿柱腳下的岩漿池＋地面光暈（旱魃專武，2026-12-18）。元件 DipanVfx/Runtime/GroundSpike/LavaPillarBurst.cs。
// 破土時一小灘、柱子崩塌後外擴；池溫 _PoolT 1＝流動的熔岩，冷卻後變成半透明焦土（跟旱災同一套：乾土色＋裂縫透紅），冷到底就淡掉。
//
// v2（2026-12-18 作者實機：池子像一團模糊的橘雲、冷掉留一大片黑污漬 → 方案一）：
//   ‧ 透視橢圓、邊緣清楚（只打散一點）；熔岩＝暗紅浮板＋亮縫（Voronoi 先扭過，不像磁磚），中間熱、外圈一圈暗紅。
//   ‧ 冷卻改成半透明焦土 alpha 0.45，池溫退到 0.3 以下就跟著淡掉，不再留不透明黑殼。
//   ‧ 地面光暈（加色）：柱子／熱池照亮周圍石板，強度 _Glow、半徑 _R.zw（像素格），C# 依柱高、柱溫、池溫算。
// 世界座標算（不對齊格子），相鄰的池子龜裂接得起來。算式照 tools/art/bloodline_Jiangshi/fx/lava_preview_v2.py 的 pool()。
// 混合 premultiplied。
Shader "Custom/DipanLavaPool"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite（只給 UV）", 2D) = "white" {}
        _CrackCell ("龜裂塊大小（像素格）", Float) = 22
        _GlowColor ("地面光暈", Color) = (1, 0.43, 0.12, 1)
    }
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
            #include "DipanLavaCommon.cginc"

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 world : TEXCOORD0; fixed4 color : COLOR; };

            float _CrackCell;
            fixed4 _GlowColor;
            float4 _Center;    // xy＝池中心（世界）
            float4 _R;         // xy＝池橫／縱半徑、zw＝地面光暈橫／縱半徑（像素格）
            float _PoolT;      // 池溫 0~1
            float _Fade;       // 整片淡出 0~1
            float _Glow;       // 地面光暈強度
            float _Seed, _T, _Px, _Ws, _Dim;

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xy;
                o.color = v.color;
                return o;
            }

            float VorEdge(float2 x)
            {
                float2 n = floor(x), f = frac(x);
                float d1 = 8.0, d2 = 8.0;
                for (int j = -1; j <= 1; j++)
                for (int k = -1; k <= 1; k++)
                {
                    float2 g = float2(k, j);
                    float h = LavaHash(n + g, 1.0);
                    float2 o = float2(h, LavaHash(n + g + h + 17.1, 2.0));
                    float d = length(g + o - f);
                    if (d < d1) { d2 = d1; d1 = d; } else if (d < d2) { d2 = d; }
                }
                return d2 - d1;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float px = max(_Px, 1e-4);
                float2 p = i.world / px;
                float2 c = _Center.xy / px;
                float ys = -p.y;                         // 模擬的影像座標
                float ws = max(_Ws, 0.05), sd = _Seed, t = _T;
                float fade = saturate(_Fade);

                float3 rgb = 0; float A = 0;
                if (_R.x > 1.0)
                {
                    float2 R = max(_R.xy, 1.0);
                    float r = length((p - c) / R) + 0.24 * (LavaFbm(p.x / (6.0 * ws), ys / (6.0 * ws), sd) - 0.5);
                    float m = 1.0 - smoothstep(0.80, 1.0, r);
                    if (m > 0.002)
                    {
                        // 裂縫先扭一下，不要像磁磚
                        float wx = p.x + 9.0 * (LavaNoise(p.x / 14.0, ys / 14.0, sd + 31.0) - 0.5);
                        float wy = ys + 9.0 * (LavaNoise(p.x / 14.0, ys / 14.0, sd + 37.0) - 0.5);
                        float cell = max(_CrackCell, 4.0);
                        float e = VorEdge(float2(wx, wy / 0.55) / cell) * cell;
                        float seam = saturate(1.0 - e / 2.2) * (0.55 + 0.45 * LavaNoise(p.x / 9.0, ys / 9.0, sd + 41.0));
                        float halo = exp(-(e / 4.0) * (e / 4.0));
                        float flow = LavaFbm(p.x * 0.06 / ws + t * 0.6, ys * 0.12 / ws, sd);
                        float hot = saturate(1.0 - r);
                        // 熔岩：暗紅浮板＋亮縫，中間熱、外圈一圈暗紅
                        float heatM = 0.24 + 0.24 * hot + 0.46 * seam + 0.12 * halo + 0.18 * (flow - 0.5) - 0.18 * smoothstep(0.7, 1.0, r);
                        float3 molten = LavaToOutput(LavaRampSrgb(heatM));
                        // 冷卻：半透明焦土，裂縫還透一點紅，跟著池溫退；冷到底就淡掉
                        float plate = LavaNoise(p.x / 6.0, ys / 6.0, sd + 9.0);
                        float3 dry = LavaToOutput(float3(0.20, 0.13, 0.10)) * (0.75 + 0.5 * plate);
                        float3 crackGlow = LavaToOutput(LavaRampSrgb(0.45 + 0.3 * seam)) * (seam * min(1.0, _PoolT * 1.4));
                        float dryA = 0.45 * m * smoothstep(0.03, 0.30, _PoolT);
                        float crackA = seam * dryA;
                        float mt = smoothstep(0.45, 0.92, _PoolT);
                        A = m * mt + (dryA + crackA * 0.3) * (1.0 - mt);
                        rgb = molten * (m * mt) + (dry * dryA * (1.0 - crackA * 0.8) + crackGlow * dryA) * (1.0 - mt);
                    }
                }
                // 地面光暈（加色，alpha 不加）
                if (_Glow > 0.0)
                {
                    float2 G = max(_R.zw, 1.0);
                    float2 q = (p - c) / G;
                    rgb += _GlowColor.rgb * (exp(-dot(q, q) * 2.2) * _Glow);
                }
                rgb *= fade * _Dim; A *= fade;
                if (A <= 0.002 && max(rgb.r, max(rgb.g, rgb.b)) < 0.002) discard;
                return fixed4(rgb, A);
            }
            ENDCG
        }
    }
    Fallback Off
}
