// 雷電巨掌的光與影（2026-12-23，化神期專武「雷神驚蟄」；說明見 readme/DIPAN_VFX.md §4h）：一塊方片裡的柔邊橢圓。
// _Light＝加到地上的光（線性值）、_Dark＝壓暗多少（手的影子）。用算的不用貼圖：放大到半個畫面也不會有階梯。
Shader "Custom/DipanPalmGlow"
{
    Properties
    {
        [PerRendererData] _MainTex ("（方片，不使用）", 2D) = "white" {}
        _Light ("光（線性 rgb）", Vector) = (0, 0, 0, 0)
        _Dark ("影子濃度", Range(0, 1)) = 0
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
            #include "UnityCG.cginc"

            float4 _Light;
            float _Dark;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv * 2.0 - 1.0;
                return o;
            }

            float4 frag (v2f i) : SV_Target
            {
                float r = length(i.uv);
                float g = pow(saturate(1.0 - r), 2.2);
                float d = 1.0 - smoothstep(0.2, 1.0, r);
                return float4(_Light.rgb * g, d * _Dark);
            }
            ENDCG
        }
    }
}
