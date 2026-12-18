// 岩漿柱衝到頂那一下的爆光（旱魃專武，2026-12-18）。模擬 lava_pillar_sim.py 的 flashes：
// 一團白黃光球在 0.18 秒內脹大、轉橘、消失；**純加色**（淡出時只是變暗，不留褐色殘影），外圈再一點橘光。
// 方片＝光球直徑 × 1.8（外圈光暈的餘裕），_K＝0~1 的進度由元件餵。
Shader "Custom/DipanLavaFlash"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite（只給 UV）", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" }
        Cull Off ZWrite Off Lighting Off
        Blend One One
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "DipanLavaCommon.cginc"

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            float _K, _Seed, _Dim;

            v2f vert (appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; return o; }

            fixed4 frag (v2f i) : SV_Target
            {
                float2 q = (i.uv * 2.0 - 1.0) * 1.8;          // 1＝光球半徑
                float ang = atan2(q.y, q.x);
                float edge = 1.0 + 0.25 * (LavaNoise(cos(ang) * 2.0 + _Seed, sin(ang) * 2.0 + _K * 3.0, 8.0) - 0.5) * 2.0;
                float d = length(float2(q.x, q.y / 1.05)) / edge;
                float k = saturate(_K);
                float fall = pow(saturate(1.0 - d), 1.3) * (1.0 + 0.3 * (LavaFbm(q.x * 3.0, q.y * 3.0 - k * 4.0, 9.0) - 0.5));
                float inten = fall * pow(1.0 - k, 1.2);
                float3 col = LavaToOutput(LavaRampSrgb(0.55 + 0.45 * saturate(fall * 1.4))) * inten * 0.95;
                float halo = pow(saturate(1.0 - d / 1.8), 2.0) * (1.0 - k) * 0.45;
                col += LavaToOutput(float3(1.0, 0.43, 0.12)) * halo;
                return fixed4(col * _Dim, 0.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
