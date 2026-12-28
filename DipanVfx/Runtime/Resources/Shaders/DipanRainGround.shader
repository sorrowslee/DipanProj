// 雨雲的地面（2026-12-28，應龍專武「應龍淚」；說明見 readme/DIPAN_VFX.md §4i）：雲影壓暗＋積水把地板染深（乘法）。
Shader "Custom/DipanRainGround"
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
        Blend DstColor Zero

        Pass
        {
            CGPROGRAM
            #pragma vertex RainVert
            #pragma fragment frag
            #pragma target 3.0
            #include "DipanRainCommon.cginc"

            float4 frag (RainV2f i) : SV_Target
            {
                float2 p = ToP(i.world);
                float2 q = p / _Area.xy;
                float r = length(q);
                float sh = _Pool.y * (1.0 - smoothstep(0.60, 2.05, r + 0.25 * (Noise((p + _Center.xy / _Center.z) * 0.10 + _FxTime * 0.03).b - 0.5)));
                float3 m = lerp(float3(1, 1, 1), float3(0.26, 0.34, 0.50), sh);
                float e = PoolEdge(p);
                float wet = smoothstep(-0.04, 0.10, e) * smoothstep(0.0, 0.2, _Pool.x);
                m *= lerp(float3(1, 1, 1), float3(0.38, 0.52, 0.64), wet);
                return float4(m, 1);
            }
            ENDCG
        }
    }
}
