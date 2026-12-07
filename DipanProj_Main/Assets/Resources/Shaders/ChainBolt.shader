// 連鎖飛劍的黑色閃電（誅魔之刃，2026-12-07）—— 由 Scripts/Weapon/ChainBladeStrike.cs 的 BoltTrail 畫（一個網格裝全部電弧段）。
// 見 readme/BLOODLINE.md §5d〈誅魔之刃〉、readme/RECIPE_DESCRIBE.md〈Chain〉。
//
// 網格：uv.x＝沿線 0~1、uv.y＝橫向 -1~1；vertex color alpha＝這一段的不透明度（淡出、閃爍由程式算）。
// ① 黑芯：橫向高斯，真的是黑色（premultiplied：rgb 0、alpha 高）——作者規格「純黑」。
// ② 外圍極淡暗紅微光：寬一點的高斯，讓黑電弧在暗地板上讀得出輪廓（作者同意「加極淡的暗紅外暈」）。
// ⚠ 為什麼不用 DipanVfx 的 DipanArc：那是純加色（輸出 alpha 0），加黑＝什麼都沒加。
// ⚠ premultiplied alpha（Blend One OneMinusSrcAlpha）；Linear 色彩空間：顏色放 Properties（自動 sRGB→線性，PROBLEMS E11）。
Shader "Custom/ChainBolt"
{
    Properties
    {
        _CoreColor ("黑芯顏色", Color) = (0.008, 0.004, 0.004, 1)
        _CoreAlpha ("黑芯不透明度", Range(0, 1)) = 0.95
        _CoreSharp ("黑芯細度（越大越細）", Range(2, 30)) = 5
        _GlowColor ("外圍微光", Color) = (0.25, 0.006, 0.009, 1)   // sRGB 約 (137,15,18)
        _GlowAmount ("外圍微光量（極淡）", Range(0, 1)) = 0.35
        _GlowSharp ("外圍微光細度", Range(0.5, 10)) = 2.2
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
            float _CoreAlpha, _CoreSharp, _GlowAmount, _GlowSharp;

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
                float core = saturate(exp(-y * y * _CoreSharp) * 1.15) * _CoreAlpha;
                float glow = exp(-y * y * _GlowSharp) * (1.0 - y * y) * _GlowAmount;   // 網格邊收到 0
                // premultiplied 合成：黑芯在上、微光在外
                float3 rgb = _CoreColor.rgb * core + _GlowColor.rgb * glow * (1.0 - core);
                float a = core + glow * (1.0 - core);
                return float4(rgb, a) * k;
            }
            ENDCG
        }
    }
    Fallback Off
}
