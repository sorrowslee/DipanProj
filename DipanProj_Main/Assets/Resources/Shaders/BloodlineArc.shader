// 第三階血統的身邊電弧（2026-12-07）—— 由 Scripts/Gacha/BloodlineArc.cs 畫（前後兩個網格共用這個材質；顏色由程式依 ArcStyle 帶入）。
// 見 readme/BLOODLINE.md §5b〈`ArcStyle`：身邊電弧〉。
//
// 網格：uv.y＝橫向 -1~1；vertex color alpha＝這條電弧當下的亮度（閃現、閃爍、淡出由程式算，可以 > 1）。
// ① 細芯：窄高斯（_CoreColor）；② 外暈：寬一點的高斯，網格邊收到 0（_GlowColor）。
// ③ _Additive：1＝純加色（藍色電光：輸出 alpha 0，越疊越亮）；0＝真的蓋上去（黑色電弧：加色畫不出黑，同誅魔之刃的 ChainBolt）。
// ⚠ premultiplied alpha（Blend One OneMinusSrcAlpha）；Linear 色彩空間：顏色由程式 SetColor（Color 是 sRGB，Unity 會轉線性，PROBLEMS E11）。
Shader "Custom/BloodlineArc"
{
    Properties
    {
        _CoreColor ("細芯顏色（程式帶入）", Color) = (0.8, 0.92, 1, 1)
        _GlowColor ("外暈顏色（程式帶入）", Color) = (0.16, 0.45, 1, 1)
        _CoreAlpha ("細芯強度", Range(0, 2)) = 1
        _GlowAlpha ("外暈強度", Range(0, 2)) = 0.9
        _CoreSharp ("細芯細度（越大越細）", Range(2, 40)) = 16
        _GlowSharp ("外暈細度", Range(0.5, 10)) = 2.2
        _Additive ("加色（1）／蓋上去（0）", Range(0, 1)) = 1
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
            #include "UnityCG.cginc"

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };
            struct v2f     { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };

            float4 _CoreColor, _GlowColor;
            float _CoreAlpha, _GlowAlpha, _CoreSharp, _GlowSharp, _Additive;

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            float4 frag (v2f i) : SV_Target
            {
                float y = i.uv.y;
                float k = i.color.a;
                float core = saturate(exp(-y * y * _CoreSharp) * 1.1) * _CoreAlpha;
                float glow = exp(-y * y * _GlowSharp) * saturate(1.0 - y * y) * _GlowAlpha;
                float c1 = saturate(core);
                // premultiplied：細芯在上、外暈在外
                float3 rgb = _CoreColor.rgb * core + _GlowColor.rgb * glow * (1.0 - c1);
                float a = saturate(c1 + glow * (1.0 - c1));
                return float4(rgb * k, a * saturate(k) * (1.0 - _Additive));
            }
            ENDCG
        }
    }
    Fallback Off
}
