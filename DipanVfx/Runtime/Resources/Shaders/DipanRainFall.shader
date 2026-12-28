// 雨雲的雨（2026-12-28，應龍專武「應龍淚」；說明見 readme/DIPAN_VFX.md §4i）：一根根斜著落的水絲＋整片水幕＋貼地水霧（premultiplied，蓋在角色上）。
Shader "Custom/DipanRainFall"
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

            float4 frag (RainV2f i) : SV_Target
            {
                float2 p = ToP(i.world);
                float t = _FxTime;
                float top = _Area.z;
                float3 col = 0; float a = 0;
                float x = p.x / _Area.x;
                if (abs(x) > 1.35 || p.y > top + 0.1) return 0;
                float under = smoothstep(top + 0.05, top - 0.35, p.y);

                // 雨幕：整片往下沖的水氣，讓雨有「一整塊」的份量
                float2 wp = p + _Center.xy / _Center.z;
                float slx = wp.x + SL * p.y;
                float n1 = Noise(float2(slx * 0.95, p.y * 0.055 + t * 0.46)).g;
                float n2 = Noise(float2(slx * 0.60 + 0.4, p.y * 0.040 + t * 0.33)).g;
                float xx = (p.x + SL * (p.y + 0.2)) / _Area.x;
                float hw = sqrt(saturate(1.0 - xx * xx));
                float yb = -_Area.y * hw;
                float lead = top - (t - _Rain.z) * 8.0;                          // 雨頭往下衝的位置
                float veil = smoothstep(0.0, 0.45, hw) * smoothstep(yb - 0.02, yb + 0.45, p.y) * under * step(lead, p.y);
                float cur = (smoothstep(0.42, 0.95, n1) * 0.55 + smoothstep(0.35, 0.95, n2) * 0.45) * veil * _Rain.x;
                float ca = cur * _Look.w * 0.27;
                col += float3(0.27, 0.36, 0.46) * ca; a = ca * 0.85;

                // 貼地的水霧
                float2 mq = float2(p.x / _Area.x, (p.y - 0.10) / (_Area.y + 0.10));
                float mist = smoothstep(1.05, 0.45, length(mq)) * smoothstep(0.30, 0.80, Noise(wp * float2(0.22, 0.34) + float2(t * 0.10, -t * 0.05)).r);
                mist *= _Rain.x * _Look.w * 0.15;
                col = col * (1.0 - mist) + float3(0.20, 0.27, 0.35) * mist; a = 1.0 - (1.0 - a) * (1.0 - mist);

                // 一根根的水箭
                float s = 0, body = 0;
                [loop] for (int k = 0; k < LAYERS; k++)
                {
                    float gy, gx, f; float3 h;
                    float s0 = 1.0 - (k + 0.5) / LAYERS * 2.0;
                    if (p.y < s0 * _Area.y) continue;
                    if (RainCell(p, k, gy, gx, f, h) < 0.5) continue;
                    float dep = k / (float)LAYERS;
                    float hd = gy + (top - gy) * (1.0 - f / FALL);
                    float len = (0.55 + 0.45 * h.z);
                    float u = (p.y - hd) / len;
                    if (u < -0.03 || u > 1.0) continue;
                    float w = (0.0062 + 0.0095 * h.z * h.z * h.z) * lerp(0.75, 1.25, dep) * _Look.z;
                    float dx = (p.x + SL * (p.y - gy) - gx) / (w * (1.0 - 0.75 * max(u, 0.0)));
                    float br = pow(1.0 - max(u, 0.0), 0.9) * smoothstep(-0.03, 0.02, u) * lerp(0.55, 1.0, dep);
                    s += exp(-dx * dx) * br;
                    body += exp(-dx * dx * 0.12) * br;
                }
                s = min(s, 1.2) * under * _Look.y; body = min(body, 1.5) * under * _Look.y;
                float sa = saturate(s * 0.62);
                col = col * (1.0 - sa) + s * float3(0.36, 0.47, 0.57) + body * float3(0.012, 0.022, 0.034);
                a = 1.0 - (1.0 - a) * (1.0 - sa);

                return float4(col, a);
            }
            ENDCG
        }
    }
}
