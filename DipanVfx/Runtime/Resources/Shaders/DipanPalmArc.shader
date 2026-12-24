// 雷電巨掌的電弧與火星（2026-12-23，化神期專武「雷神驚蟄」；說明見 readme/DIPAN_VFX.md §4h）。頂點由 ThunderPalmSim 每幀算好。
// uv.x＝橫向 -1..1；color.a＝亮度（可大於 1）；color.r＝1 是火星（uv.y＝縱向 -1..1）、0 是電弧。
// 電弧＝亮白細芯＋藍色中層＋深藍外暈；細芯帶一點遮擋，亮地板上才不會被洗掉。預乘混合。
Shader "Custom/DipanPalmArc"
{
    Properties { _Gain ("亮度", Float) = 1 }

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

            float _Gain;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float2 k : TEXCOORD1; };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.k = v.color.ra;      // 走 TEXCOORD：COLOR 語意在有些平台會被夾到 0..1
                return o;
            }

            float4 frag (v2f i) : SV_Target
            {
                float a = abs(i.uv.x), k = i.k.y;
                float core = exp(-a * a * 81.0), mid = exp(-a * a * 12.96), g = saturate(1.0 - a);
                float3 arc = core * 1.7 + float3(0.22, 0.62, 1.0) * mid * 0.75 + float3(0.05, 0.2, 0.95) * (g * g * g) * 0.28;
                float s = exp(-i.uv.x * i.uv.x * 9.0) * (1.0 - smoothstep(0.0, 1.0, abs(i.uv.y)));
                float3 spark = (float3(0.25, 0.65, 1.0) + s) * s;
                float isSpark = step(0.5, i.k.x);
                float3 col = lerp(arc, spark, isSpark) * k * _Gain;
                float cover = core * 0.25 * saturate(k) * (1.0 - isSpark);
                return float4(col, cover);
            }
            ENDCG
        }
    }
}
