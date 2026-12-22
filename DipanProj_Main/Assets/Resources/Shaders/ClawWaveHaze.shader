// 墜神爪衝擊波後面的空氣擾動（2026-12-22）：一道衝擊波一個方片，蓋住 21 片鰭的範圍；GrabPass 抓已畫好的畫面，把取樣點用雜訊推開。
// 由 Scripts/Weapon/ClawWaveShot.cs 擺放；排序跟同一道的鰭（ClawWaveFin）同一格、Queue 早一號 ⇒ 先扭背景、再疊黑色半透明。
// 對應模擬 claw_wave_static.py 的 dens 與 claw_wave_anim.py 的 refract()：擾動強度＝各片鰭 dens×k 取最大，位移＝(雜訊−0.5)×2×7px×強度，
//   雜訊格 4px、隨時間漂 40px／秒（模擬 H＝226px；這裡全部換成世界單位，由程式給）。
// ⚠ 用「不具名」GrabPass：每道衝擊波各抓一次——具名的一幀只抓一次，衝擊波在角色前面時會抓到「還沒畫角色」的畫面、把角色擦掉。
// ⚠ 內建渲染管線才有 GrabPass（同 BloodlineRoarHaze／SoundWaveDistort）。
Shader "Custom/ClawWaveHaze"
{
    Properties
    {
        _TailAmp ("尾緣波動幅度", Float) = 0.13
        _TailWaves ("尾緣波數", Float) = 2.3
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" }
        Cull Off ZWrite Off Lighting Off

        GrabPass { }

        Pass
        {
            Blend Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _GrabTexture;
            float _TailAmp, _TailWaves;
            // ── 每幀由程式設 ──
            float4 _F0D;      // xy＝鰭頭（前緣根部，世界）、zw＝前進方向
            float4 _Size;     // x＝中間那片高 Hf、y＝長 Lf、z＝厚（整排寬）、w＝直條最小寬
            float _DensMul, _T, _Seed;
            float4 _Noise;    // x＝（保留）、y＝最大位移（世界）、z＝漂移速度（世界／秒）、w＝模擬 1px 的世界長度
            float _PxPerUnit; // 世界 1 單位在螢幕上幾像素

            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; float2 wp : TEXCOORD0; float4 grabPos : TEXCOORD1; };

            v2f vert (appdata v)
            {
                v2f o; o.pos = UnityObjectToClipPos(v.vertex);
                o.wp = mul(unity_ObjectToWorld, v.vertex).xy; o.grabPos = ComputeGrabScreenPos(o.pos); return o;
            }

            static const float js[9] = { -10, -7, -4, -2, 0, 2, 4, 7, 10 };

            float hash21(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float vnoise(float2 p)
            {
                float2 i = floor(p), f = frac(p); float2 w = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(hash21(i), hash21(i + float2(1, 0)), w.x), lerp(hash21(i + float2(0, 1)), hash21(i + float2(1, 1)), w.x), w.y);
            }
            float vtex4(float2 px) { return 0.5 + (vnoise(px / 4.0 + 31.7) - 0.5) * 0.78; }   // 對齊模擬 vtex(4) 的分布

            float Dens(float s, float y, float j)
            {
                float ph = _Seed * 1.7 + j * 0.9;
                float sL = -1.0 + 0.93 * sqrt(saturate(1.0 - y * y)) + 0.07;
                float tail = _TailAmp * sin(6.2831853 * (_TailWaves * y) + _T * 12.0 + ph) * (0.35 + 0.65 * (1.0 - y));
                float sT = -0.96 + tail;
                if (s > sL || s < sT) return 0;
                float soft = saturate(min((sL - s) / 0.05, (s - sT) / 0.05));
                float sx = s + 1.0 - 0.07;
                float rr = sqrt(sx * sx / 0.8649 + y * y);
                return soft * (0.6 + 0.4 * saturate(rr));
            }

            float4 frag (v2f i) : SV_Target
            {
                float2 F0 = _F0D.xy, d = _F0D.zw, n = float2(-d.y, d.x);
                float D = 0;
                // 21 片裡取 9 片算（擾動是一大片糊的，不必每片都算）
                [unroll] for (int q = 0; q < 9; q++)
                {
                    float j = js[q];
                    float k = max(0.35, sqrt(max(0.0, 1.0 - (j / 10.5) * (j / 10.5))));
                    float Hf = _Size.x * k, Lf = _Size.y * k;
                    float2 F = F0 + n * (j / 10.0) * _Size.z * 0.5 - d * (1.0 - k) * Lf * 0.55;
                    float2 a = d * Lf;
                    float2 rel = i.wp - F;
                    float hw = _Size.w * 0.5;
                    float lo, hi;
                    if (abs(a.x) > 1e-4) { float s0 = (rel.x - hw) / a.x, s1 = (rel.x + hw) / a.x; lo = min(s0, s1); hi = max(s0, s1); }
                    else { lo = (abs(rel.x) <= hw) ? -1.0 : 1.0; hi = 0; }
                    lo = max(lo, -1.0); hi = min(hi, 0.0);
                    if (hi <= lo) continue;
                    [unroll] for (int m = 0; m < 3; m++)
                    {
                        float s = lo + (m + 0.5) / 3.0 * (hi - lo);
                        float y = (rel.y - a.y * s) / Hf;
                        if (y < 0.0 || y > 1.0) continue;
                        D = max(D, Dens(s, y, j) * k);
                    }
                }
                D *= _DensMul;
                if (D < 0.003) discard;

                float2 px = i.wp / _Noise.w;                    // 換成模擬的像素座標
                float drift = _T * 40.0;
                float hx = (vtex4(px + float2(3.0 + drift, 5.0)) - 0.5) * 2.0 * D;
                float hy = (vtex4(px + float2(77.0, 13.0 + drift) + 211.0) - 0.5) * 2.0 * D;
                float2 off = float2(hx, hy) * _Noise.y;         // 世界單位
                float2 uv = i.grabPos.xy / i.grabPos.w + off * _PxPerUnit / _ScreenParams.xy;   // 位移是無方向的亂流，上下翻轉不影響
                return float4(tex2D(_GrabTexture, uv).rgb, 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
