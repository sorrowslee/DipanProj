// 墜神爪的塵土／黑霧／碎石粒子（2026-12-22）：出手時起點爆塵、衝擊波經過後沿爪痕一路的餘震（作者：餘震要緊跟在衝擊波身後）。
// 由 Scripts/Weapon/ClawWaveShot.cs 的 ClawWaveDust 用 ParticleSystem.Emit 打出來；顏色在材質（sRGB），頂點色只用 alpha。
//   _Hard 0＝柔邊（塵土、黑霧：模擬 exp(−d²/r²)，粒子方片＝4r）；1＝實心小圓（碎石：方片＝2r）。對應模擬 claw_impact_anim.py 的 pdraw()。
// ⚠ Linear 色彩空間：不透明度改 1−(1−a)^2.2（PROBLEMS E11）。
Shader "Custom/ClawWaveDust"
{
    Properties
    {
        _Color ("顏色（sRGB）", Vector) = (0.42, 0.38, 0.33, 0)
        _Hard ("實心", Float) = 0
        _Alpha ("不透明度", Float) = 0.42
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
            #include "UnityCG.cginc"

            float4 _Color; float _Hard, _Alpha;
            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float a : TEXCOORD1; float2 uv : TEXCOORD0; };
            v2f vert (appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; o.a = v.color.a; return o; }

            float4 frag (v2f i) : SV_Target
            {
                float2 q = i.uv - 0.5;
                float m;
                if (_Hard > 0.5) { float d = length(q) * 2.0; m = saturate((1.0 - d) * 6.0); }
                else { float d = length(q) * 4.0; m = exp(-d * d); }
                float a = saturate(m * _Alpha * i.a);
                if (a < 0.002) discard;
                a = 1.0 - pow(1.0 - a, 2.0);
                return float4(GammaToLinearSpace(_Color.rgb) * a, a);
            }
            ENDCG
        }
    }
    Fallback Off
}
