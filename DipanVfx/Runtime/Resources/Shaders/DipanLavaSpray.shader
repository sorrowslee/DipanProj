// 岩漿柱的噴濺（旱魃專武，2026-12-18）：岩漿舌（帶拖尾的粗線段）、岩漿滴、落地光點，全部由 LavaPillarBurst 每幀組成一個網格。
// 頂點色＝sRGB 熔岩色（網格頂點色在 Linear 專案不會自動轉，這裡轉）；uv.y＝橫向 -1~1、uv.x＝尾 0→頭 1。
// 2026-12-18 實機：岩漿舌像一片片平塗的紙條 ⇒ 橫向中間亮兩邊暗、邊緣柔，尾巴淡出（岩漿滴與光點 uv.x 給 1，不受尾巴淡出影響）。
Shader "Custom/DipanLavaSpray"
{
    Properties { }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" }
        Cull Off ZWrite Off Lighting Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "DipanLavaCommon.cginc"

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };
            float _Dim;

            v2f vert (appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; o.color = v.color; return o; }

            fixed4 frag (v2f i) : SV_Target
            {
                float across = abs(i.uv.y);
                float a = i.color.a * (1.0 - smoothstep(0.5, 1.0, across)) * smoothstep(0.0, 0.55, i.uv.x);
                if (a <= 0.003) discard;
                float3 c = LavaToOutput(i.color.rgb) * (1.15 - 0.65 * across);
                return fixed4(c * (_Dim > 0.0 ? _Dim : 1.0), a);
            }
            ENDCG
        }
    }
    Fallback Off
}
