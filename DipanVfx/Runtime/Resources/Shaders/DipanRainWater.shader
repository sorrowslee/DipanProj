// 雨雲的水面（2026-12-28，應龍專武「應龍淚」；說明見 readme/DIPAN_VFX.md §4i）：積水的波光、漣漪、每滴雨落地的水花（premultiplied，角色腳下）。
Shader "Custom/DipanRainWater"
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

            // 一朵水花：q＝(離落點)/大小、f＝0~1
            float Splash(float2 q, float f, float seed)
            {
                float r = length(float2(q.x, q.y * 0.9)), an = atan2(q.y, q.x);
                float front = 0.25 + 0.75 * sqrt(f);
                float jets = pow(0.5 + 0.5 * cos(an * 9.0 + seed * 6.28 + 1.3 * sin(an * 4.0 + seed * 20.0)), 3.0);
                float up = smoothstep(-0.05, 0.25, q.y);
                float ray = jets * up * smoothstep(front, front * 0.55, r) * smoothstep(front * 0.75 * f, front * 0.85 * f + 0.12, r);
                float2 e = float2(q.x, q.y / 0.42);
                float rg = (length(e) - front) / 0.13;
                return (ray * 1.1 + exp(-rg * rg) * 0.55) * (1.0 - f) * (1.0 - f);
            }

            float RippleH(float2 p, float t)
            {
                float hh = 0;
                [unroll] for (int j = 0; j < 4; j++)
                {
                    float2 g = float2(p.x, p.y / 0.47) / (0.30 + 0.07 * j) + float2(j * 0.37, j * 0.61);
                    float2 id = floor(g);
                    float tt = t / 0.62 + Hash(float3(id + 40.0, j * 3.0 + 2.0)).x;
                    float n = floor(tt), f = tt - n;
                    float3 h = Hash(float3(id + 40.0, n * 2.0 + j));
                    float d = length(g - id - 0.36 - 0.28 * h.xy) - 0.34 * f;
                    hh += exp(-d * d * 900.0) * (1.0 - f) * (h.z < 0.42 ? 1.0 : 0.0);
                }
                return hh;
            }
            float4 frag (RainV2f i) : SV_Target
            {
                float2 p = ToP(i.world);
                float t = _FxTime;
                float e = PoolEdge(p);
                float ins = smoothstep(0.0, 0.10, e) * smoothstep(0.0, 0.2, _Pool.x);
                float3 col = 0; float a = 0;
                if (ins > 0.0)
                {
                    float2 wp = p + _Center.xy / _Center.z, w = float2(wp.x, wp.y / 0.47);
                    float c1 = 1.0 - abs(2.0 * Noise(w * 0.42 + float2(t * 0.05, t * 0.03)).r - 1.0);
                    float c2 = 1.0 - abs(2.0 * Noise(w * 0.50 + float2(-t * 0.04, t * 0.06) + 0.4).r - 1.0);
                    float sky = Noise(w * 0.12 + t * 0.02).b;
                    col = float3(0.012, 0.030, 0.056) * (0.4 + sky) + pow(c1 * c2, 6.0) * float3(0.07, 0.13, 0.18);
                    col += RippleH(wp, t) * _Rain.x * _Look.x * float3(0.10, 0.155, 0.20);
                    float rm = (e - 0.05) / 0.035;
                    col += exp(-rm * rm) * float3(0.03, 0.055, 0.075);
                    a = 0.30;
                    col *= ins; a *= ins;
                }
                float sp = 0;
                [loop] for (int k = 0; k < LAYERS; k++)
                {
                    float gy, gx, f; float3 h;
                    float s0 = 1.0 - (k + 0.5) / LAYERS * 2.0;
                    float dy = p.y - s0 * _Area.y;
                    if (dy < -0.06 || dy > 0.20) continue;
                    if (RainCell(p, k, gy, gx, f, h) < 0.5 || f < FALL) continue;
                    float ff = (f - FALL) / (1.0 - FALL);
                    float size = (0.060 + 0.055 * h.z);
                    sp += Splash(float2(p.x - gx, dy) / size, ff, h.x) * lerp(0.6, 1.0, k / (float)LAYERS);
                }
                sp = min(sp, 1.6) * lerp(0.5, 1.0, _Look.y);
                col += sp * float3(0.30, 0.41, 0.50); a = 1.0 - (1.0 - a) * (1.0 - saturate(sp * 0.45));
                return float4(col, a);
            }
            ENDCG
        }
    }
}
