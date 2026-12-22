// 芬里爾「大氅化狼」怒吼時的熱浪擾動＋吼聲波紋（2026-12-22，作者：熱浪那種擾動、不是報喪女妖的同心波，要劇烈一點）。
// 由 Scripts/Gacha/BloodlineWolf.cs 在狼嘴擺一個方片（排序在角色之上），只在怒吼那一秒顯示。見 readme/BLOODLINE.md §5b〈`WolfStyle`：大氅化狼〉。
//
// 方片 uv0 0~1；p＝(uv×2－1)×_Quad＝以嘴為原點、以角色高 H 為單位（面向左由程式鏡射頂點，p 永遠是「面向右」的座標）。
//   擾動範圍 m＝max(朝吼的方向的扇形 × 往外推的波前, 嘴邊一圈) × _Env。
//   位移＝兩層 value noise（粗 25／H、細 56／H），整片順著吼的方向流、往上飄 ⇒ 不規則的熱浪亂流（不是同心波）。
//   GrabPass 抓已畫好的畫面（地板、狼、芬里爾），把取樣點推開；再加 5 道往外擴散的淡白弧＝吼聲波紋。
//
// ⚠ 內建渲染管線才有 GrabPass（本專案是內建管線，同 SoundWaveDistort）。具名 GrabPass 一幀只抓一次。
// ⚠ 算式對應 tools/art/bloodline_Feralborn/fx/wolf_sim.py 的 haze()／rings()（模擬以像素為單位，CH＝226px：9px＝0.04H）；改一邊要一起改。
Shader "Custom/BloodlineRoarHaze"
{
    Properties
    {
        _Strength ("擾動強度（× H）", Float) = 0.04
        _Fine ("細紋比例", Float) = 0.45
        _Cone ("扇形半角（度）", Float) = 62
        _Dir ("吼的方向（度，0＝右、90＝上）", Float) = 48
        _Flow ("紋路流速（H／秒）", Float) = 0.80
        _Rise ("紋路上飄（H／秒）", Float) = 0.27
        _RingColor ("吼聲波紋（sRGB 0~1）", Vector) = (0.95, 0.90, 0.80, 0)
        _RingGain ("吼聲波紋強度", Range(0, 2)) = 0.38
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" }
        Cull Off
        ZWrite Off
        Lighting Off

        GrabPass { "_WolfHazeGrab" }

        Pass
        {
            Blend Off

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _WolfHazeGrab;
            float _Strength, _Fine, _Cone, _Dir, _Flow, _Rise, _RingGain;
            float4 _RingColor;
            // ── 每幀由程式設 ──
            float _Quad;      // 方片半寬（× H）
            float _HazeT;     // 怒吼開始後幾秒
            float _Env;       // 擾動強度包絡（瞬間起、指數衰減）
            float _Front;     // 擾動區往外推到多遠（× H）
            float _Facing;    // 1＝面向右、-1＝面向左（位移的 x 要跟著翻）
            float _PxPerH;    // H 在螢幕上幾像素

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 grabPos : TEXCOORD1; };

            v2f vert (appdata v)
            {
                v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; o.grabPos = ComputeGrabScreenPos(o.pos); return o;
            }

            float hash21(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float vnoise(float2 p)
            {
                float2 i = floor(p), f = frac(p); float2 w = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(hash21(i), hash21(i + float2(1, 0)), w.x), lerp(hash21(i + float2(0, 1)), hash21(i + float2(1, 1)), w.x), w.y);
            }
            float sn(float2 p) { return (vnoise(p) - 0.5) * 2.6; }   // 約 −1～1（對應模擬除以最大值）
            float easeOut(float t) { t = saturate(t); return 1.0 - (1.0 - t) * (1.0 - t) * (1.0 - t); }

            float4 frag (v2f i) : SV_Target
            {
                float2 p = (i.uv * 2.0 - 1.0) * _Quad;
                float dist = length(p);
                float ang = degrees(atan2(p.y, p.x));
                float dang = abs(fmod(ang - _Dir + 540.0, 360.0) - 180.0);

                // 擾動範圍
                float cone = smoothstep(_Cone + 25.0, _Cone - 15.0, dang);
                float rad = smoothstep(_Front, _Front * 0.55, dist) * smoothstep(0.0, 0.06, dist);
                float head = smoothstep(0.45, 0.10, dist) * 0.6;
                float m = max(cone * rad, head) * _Env;

                // 吼聲波紋（5 道，間隔 0.11 秒、每道 0.5 秒）
                float cone2 = smoothstep(50.0, 25.0, dang);
                float ring = 0.0;
                [unroll] for (int k = 0; k < 5; k++)
                {
                    float tk = _HazeT - 0.04 - 0.11 * k;
                    if (tk >= 0.0 && tk <= 0.5)
                    {
                        float pr = easeOut(tk / 0.5), fade = pow(1.0 - tk / 0.5, 1.5);
                        float rr = 0.027 + pr * 0.6;
                        float w = (1.5 + 2.5 * pr) / 226.0;
                        float x = (dist - rr) / w;
                        ring += exp(-x * x) * fade * cone2 * _RingGain;
                    }
                }
                if (m < 0.002 && ring < 0.002) discard;

                // 熱浪位移（紋路順著吼的方向流、往上飄）
                float d = radians(_Dir);
                float2 fv = float2(cos(d), sin(d)) * _Flow * _HazeT + float2(0.0, _Rise * _HazeT);
                float2 q1 = (p - fv) * 25.0, q2 = (p - fv * 1.6) * 56.0;
                float2 off = float2(sn(q1) + _Fine * sn(q2 + 13.7), sn(q1 + float2(37.1, 91.3)) + _Fine * sn(q2 + float2(5.3, 7.9))) * _Strength * m;
                off.x *= _Facing;

                float2 baseUv = i.grabPos.xy / i.grabPos.w;
                float2 offUv = off * _PxPerH / _ScreenParams.xy;
                // 位移是無方向的亂流，抓圖的上下翻轉（UNITY_UV_STARTS_AT_TOP）不影響效果，不必處理
                float3 col = tex2D(_WolfHazeGrab, baseUv + offUv).rgb;
                col += GammaToLinearSpace(_RingColor.rgb) * saturate(ring) * 0.6;   // Linear 空間加色會比模擬亮，×0.6
                return float4(col, 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
