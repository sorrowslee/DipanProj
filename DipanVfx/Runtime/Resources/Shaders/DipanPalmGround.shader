// 雷電巨掌的落點（2026-12-23，化神期專武「雷神驚蟄」；說明見 readme/DIPAN_VFX.md §4h）：
// 拍下前＝地面映出淡淡的掌形（_Pre）；拍下後＝焦黑掌印（_Scorch）＋掌紋與雷紋裡還亮著的殘電（_Ember）。預乘混合。
Shader "Custom/DipanPalmGround"
{
    Properties
    {
        [PerRendererData] _MainTex ("（方片，不使用）", 2D) = "white" {}
        [PerRendererData] _HandTex ("手圖", 2D) = "black" {}
        [PerRendererData] _MaskTex ("遮罩", 2D) = "black" {}
        _T ("時間", Float) = 0
        _Seed ("種子", Float) = 0
        _Pre ("落點預兆", Range(0, 1)) = 0
        _Scorch ("焦痕", Range(0, 1)) = 0
        _Ember ("殘電", Range(0, 1)) = 0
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
            #pragma target 3.0
            #pragma vertex PalmVert
            #pragma fragment frag
            #include "DipanPalmCommon.cginc"

            float _T, _Seed, _Pre, _Scorch, _Ember;

            float4 frag (PalmV2f i) : SV_Target
            {
                float2 uv = i.uv;
                float3 m = PalmMask(uv);
                float sd = m.x, top = smoothstep(0.05, 0.24, uv.y);
                float n = PalmFbm(uv * 9.0 + _Seed), n2 = PalmFbm(uv * 26.0 + _Seed * 3.0);

                // 預兆：很淡的掌形＋一圈細線
                float fill = smoothstep(-34.0, 30.0, sd) * top;
                float le = (sd + 2.0 + (n - 0.5) * 8.0) / 5.0;
                float ln = exp(-le * le) * top;
                float3 col = (float3(0.08, 0.35, 0.95) * fill * 0.13 + float3(0.35, 0.8, 1.0) * ln * 0.5) * _Pre;

                // 焦痕：邊緣被噪聲啃過
                float e = sd + (n - 0.5) * 26.0 + (n2 - 0.5) * 16.0;
                float burn = smoothstep(-20.0, 16.0, e) * top * (0.74 + 0.24 * n2) * _Scorch;

                // 殘電
                float3 hc = PalmHand(uv);
                float fil = pow(max(hc.b, 0.0), 1.6) * top;
                float run = pow(saturate(0.5 + 0.5 * sin(m.y * 26.0 - _T * 13.0 + n * 7.0)), 6.0);
                col += float3(0.12, 0.5, 1.0) * fil * (0.1 * _Ember + 1.5 * run) * _Ember;
                col += float3(0.45, 0.85, 1.0) * m.z * hc.b * (1.1 + 0.4 * sin(_T * 23.0)) * _Ember * 1.5;
                return float4(col, burn);
            }
            ENDCG
        }
    }
}
