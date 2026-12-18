// 岩漿柱的柱身（旱魃專武，2026-12-18）。元件 DipanVfx/Runtime/GroundSpike/LavaPillarBurst.cs。
// 一根柱子一張方片（SquareSprite），參數全走 MaterialPropertyBlock。座標單位是「像素格」（÷_Px），但**不對齊格子**（v2 起）。
//
// v2（2026-12-18 作者實機：跟其他特效差很多 → 方案一）：
//   ‧ 拿掉外圈黑褐硬殼與鋸齒邊 → 側邊 3 格、柱頂 5 格柔邊；底部 12 格淡進岩漿池（不再切一條線）。
//   ‧ 圓柱明暗：中間黃橘、兩側暗紅（不到黑），越往上越熱；紋路從細長垂直條紋改成往上流的塊狀熔岩＋暗紅冷殼塊。
//   ‧ 柱外光暈加大加寬（_GlowGain 0.45、寬 0.5 倍半寬），柱子的地面光暈畫在 DipanLavaPool。
//   ‧ 矮的時候（鼓起、崩到最後）收成一小丘，不攤成一條寬橫帶；整體淡出走 _Fade。
// 算式逐行照 tools/art/bloodline_Jiangshi/fx/lava_preview_v2.py 的 pillar()（改這裡要連它一起改）。
// 混合 premultiplied：柱身蓋上去、外圈光加上去。
Shader "Custom/DipanLavaPillar"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite（只給 UV）", 2D) = "white" {}
        _GlowColor ("柱外光暈", Color) = (1, 0.43, 0.12, 1)
        _GlowGain ("柱外光暈強度", Float) = 0.45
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

            fixed4 _GlowColor; float _GlowGain;
            // MaterialPropertyBlock
            float4 _Base;      // xy＝柱底世界座標
            float _Hc;         // 目前柱高（像素格）
            float _W;          // 目前半寬（像素格）
            float _Ws;         // 紋理尺度＝原始半寬 ÷ 17
            float _Temp;       // 柱溫 0~1（崩塌時變暗）
            float _Fade;       // 整根淡出 0~1（崩塌後段）
            float _Seed;
            float _T;          // 這根自己的時間（秒；暫停時凍住）
            float _Px;         // 一格的世界大小
            float _Dim;

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xy;
                o.color = v.color;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float px = max(_Px, 1e-4);
                float dx = (i.world.x - _Base.x) / px;
                float up = (i.world.y - _Base.y) / px;      // 柱底往上幾格
                float sy = -up;                             // 模擬的影像座標（y 朝下）
                float hc = max(_Hc, 1.0), w = max(_W, 1.0), ws = max(_Ws, 0.05), t = _T, sd = _Seed;

                float v = up / hc, vc = saturate(v);
                float bulge = (LavaFbm(vc * 2.6 - t * 3.2, sd * 0.1, sd) - 0.5) * 2.0;
                float jitter = (LavaNoise(sy * 0.22 / ws + t * 14.0, sd, sd + 1.0) - 0.5) * 2.0;
                float fineEdge = (LavaFbm(sy * 0.06 + t * 5.0, sd + 2.0, sd + 3.0) - 0.5) * 2.0;
                float grow = saturate(hc / (w * 1.5));                   // 矮的時候底部不外擴
                float flare = saturate(1.0 - v * 5.0);
                float hw = w * (1.0 - 0.38 * vc) * (1.0 + 0.45 * grow * flare * flare) * (1.0 + 0.28 * bulge + 0.07 * jitter) + 1.5 * fineEdge;
                hw *= 0.35 + 0.65 * saturate(hc / (w * 0.8));            // 鼓起、崩到最後是一小丘，不是一條橫線
                hw = max(hw, 1.0);
                float uu = min(abs(dx) / hw, 1.5);
                float vtop = 1.0 - 0.22 * uu * uu + 0.11 * (LavaNoise(dx * 0.33 / ws + sd, t * 11.0, 6.0) - 0.5) * 2.0;
                float bottomN = (4.0 + 6.0 * LavaNoise(dx * 0.15 + sd, sd + 4.0, 9.0)) * grow;

                // 柔邊：側邊 3 格、柱頂 5 格、底部往岩漿池淡進 12 格
                float dSide = hw - abs(dx), dTop = hc * vtop - up;
                float a = smoothstep(0.0, 3.0, dSide) * smoothstep(0.0, 5.0, dTop) * smoothstep(-bottomN, -bottomN + 12.0 * grow + 1.0, up);

                // 柱外光暈（加色）：側面看水平距離，柱頂以上再加垂直距離
                float dOut = dTop > 0.0 ? max(-dSide, 0.0) : max(-dTop, 0.0) + max(-dSide, 0.0);
                float g = exp(-pow(dOut / (w * 0.5), 2.0)) * _GlowGain * saturate(_Temp) * (1.0 - a);
                float fade = saturate(_Fade);
                if (a <= 0.002 && g < 0.003) discard;

                float3 col = 0;
                if (a > 0.002)
                {
                    float u = min(abs(dx) / hw, 1.0);
                    float n = sqrt(1.0 - u * u);                          // 圓柱明暗：中間亮、兩側暗紅（不到黑）
                    float fy = sy + t * 300.0 * ws;
                    float big = LavaFbm(dx * 0.06 / ws, fy * 0.035 / ws, sd);
                    float crust = smoothstep(0.56, 0.70, LavaFbm(dx * 0.11 / ws, fy * 0.06 / ws, sd + 5.0));   // 冷殼塊（暗紅，跟著往上流）
                    float fine = LavaFbm(dx * 0.15, (sy + t * 320.0) * 0.09, sd + 11.0);
                    float heat = 0.20 + 0.44 * n + 0.12 * vc + (big - 0.5) * 0.6 + (fine - 0.5) * 0.22 - 0.30 * crust * (0.4 + 0.6 * n);
                    heat *= _Temp;
                    col = LavaToOutput(LavaRampSrgb(heat));
                }
                float3 rgb = (col * a + _GlowColor.rgb * g) * fade * _Dim;   // Color 屬性 Unity 已轉線性，不要再轉一次
                return fixed4(rgb, a * fade);
            }
            ENDCG
        }
    }
    Fallback Off
}
