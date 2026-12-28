// 雨打在敵人身上濺開的水珠（2026-12-28，應龍專武「應龍淚」；說明見 readme/DIPAN_VFX.md §4i）（premultiplied）。
Shader "Custom/DipanRainSplash"
{
    Properties
    {
        [PerRendererData] _MainTex ("（方片，不使用）", 2D) = "white" {}
        _CloudTex ("烏雲", 2D) = "black" {}
        _RainNoise ("平鋪雜訊（R 中 G 細 B 粗）", 2D) = "gray" {}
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
            #pragma vertex RainVert
            #pragma fragment frag
            #pragma target 3.0
            #include "DipanRainCommon.cginc"

            float4 frag (RainV2f i) : SV_Target
            {
                float f = _Burst.z / 0.42;
                if (f < 0.0 || f > 1.0) return 0;
                float2 q = (i.world - _Burst.xy) / (_Center.z * _Burst.w);
                float sd = floor(_Burst.x * 3.7) + floor(_Burst.y * 1.9) * 7.0;
                float k = 0;
                [unroll] for (int j = 0; j < 14; j++)
                {
                    float3 h = Hash(float3(j * 3.0 + 1.0, sd + 400.0, j + 5.0)), h2 = Hash(float3(sd + 90.0, j * 7.0 + 2.0, 3.0));
                    float an = lerp(-0.35, 3.49, h.x);
                    float2 v = float2(cos(an), sin(an)) * (0.75 + 1.1 * h.y);
                    float2 c = v * f * (1.35 - 0.55 * f) + float2(0, -0.95 * f * f);
                    float2 vd = normalize(v * (1.35 - 1.1 * f) + float2(0, -1.9 * f) + 1e-4);
                    c += (h2.zx - 0.5) * float2(0.75, 0.9);
                    float2 d = q - c; float al = dot(d, vd), ac = dot(d, float2(-vd.y, vd.x));
                    float R = 0.030 + 0.045 * h.z * h2.x;
                    float st = lerp(3.4, 1.7, f);
                    k += exp(-(ac * ac + al * al / (st * st)) / (R * R)) * (0.6 + 0.6 * h2.y);
                }
                float r2 = dot(q, q);
                k = min(k, 1.4) * (1.0 - f * f) + exp(-r2 * 9.0) * 0.40 * saturate(1.0 - f * 2.6);
                return float4(k * float3(0.38, 0.50, 0.60), saturate(k * 0.7));
            }
            ENDCG
        }
    }
}
