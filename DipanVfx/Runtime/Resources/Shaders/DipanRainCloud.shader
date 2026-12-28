// 雨雲的雲（2026-12-28，應龍專武「應龍淚」；說明見 readme/DIPAN_VFX.md §4i）：四團烏雲聚攏、翻滾、從邊緣啃散（premultiplied，最上層）。
Shader "Custom/DipanRainCloud"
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

            float4 CloudOne(float2 uv)
            {
                if (any(uv < 0.0) || any(uv > 1.0)) return 0;
                float4 c = TEXL(_CloudTex, uv, 0);
                c.rgb *= c.a; return c;
            }
            // 兩相位流動：雲塊一直往外翻，不會糊掉
            float4 CloudLayer(float2 q, float t, float seed, float flip)
            {
                float2 uv = float2(q.x * flip * 0.5 + 0.5, q.y + 0.5);
                float2 n = Noise(uv * float2(0.55, 0.30) + seed).rg - 0.5;
                float2 c = float2(uv.x - 0.5, (uv.y - 0.5) * 0.5);
                float2 fl = float2(-c.y, c.x * 0.5) * 0.30 - c * 0.10 + n * float2(0.075, 0.11);
                float a0 = frac(t * 0.42 + seed), a1 = frac(t * 0.42 + seed + 0.5);
                float4 x = CloudOne(uv + fl * (a0 - 0.5)), y = CloudOne(uv + fl * (a1 - 0.5));
                return lerp(x, y, abs(2.0 * a0 - 1.0));
            }
            float4 frag (RainV2f i) : SV_Target
            {
                float t = _FxTime;
                float2 p = ToP(i.world); p.y -= _Area.z; p.x += SL * _Area.z * 0.55;   // 雲在上風處，雨才會斜著落進圈裡
                float W = _Area.w;
                float g = _Cloud.x, ds = _Cloud.y, back = 1.0 - (1.0 - g) * (1.0 - g) * (1.0 - g);
                float2 q = float2(p.x / W, p.y / _Cloud.z);                                    // 雲寬＝±1、雲高＝±0.5
                q.y -= 0.05 * ds;
                float slide = (1.0 - back) * 0.75 + ds * 0.16, sc = lerp(0.50, 1.0, back) * (1.0 + 0.10 * ds);
                float4 B = CloudLayer((q - float2(-slide, 0.07)) / (sc * 1.0), t, 0.13, -1.0);
                float4 F = CloudLayer((q - float2(slide, -0.02)) / (sc * 0.98), t, 0.57, 1.0);
                float4 L = CloudLayer((q - float2(-slide * 0.7 - 0.30, -0.10)) / (sc * 0.60), t, 0.81, 1.0);
                float4 R = CloudLayer((q - float2(slide * 0.7 + 0.32, -0.08)) / (sc * 0.58), t, 0.31, -1.0);
                // 聚攏／散去：雜訊從邊緣啃
                float nz = Noise(q * float2(0.30, 0.42) + float2(t * 0.05, 0)).r * 0.65 + Noise(q * 0.9 + 0.3).r * 0.35;
                float th = max(1.0 - g * 1.6, ds * 1.25);
                float ero = smoothstep(th - 0.22, th + 0.06, nz + 0.28 * (1.0 - length(q)));
                if (th <= 0.001) ero = 1.0;

                float3 col = B.rgb * 0.30; float a = B.a;
                col += exp(-dot(p * float2(0.8, 1.7), p * float2(0.8, 1.7))) * _Cloud.w * (0.25 + 3.2 * B.rgb) * float3(0.040, 0.105, 0.185) * B.a;   // 雲裡一點冷光
                float fa = F.a;
                col = col * (1.0 - fa) + F.rgb * 0.50; a = 1.0 - (1.0 - a) * (1.0 - fa);
                col = col * (1.0 - L.a * 0.9) + L.rgb * 0.40 * 0.9; a = 1.0 - (1.0 - a) * (1.0 - L.a * 0.9);
                col = col * (1.0 - R.a * 0.9) + R.rgb * 0.43 * 0.9; a = 1.0 - (1.0 - a) * (1.0 - R.a * 0.9);
                float belly = lerp(0.50, 1.0, smoothstep(-0.42, 0.12, q.y));      // 雲底更沉
                col *= belly;
                return float4(col, a) * ero * 0.96;
            }
            ENDCG
        }
    }
}
