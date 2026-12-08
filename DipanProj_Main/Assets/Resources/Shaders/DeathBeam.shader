// 死氣波的黑色雷射（伊邪那美專武／死氣波，2026-12-08）—— 由 Scripts/Weapon/DeathBeamVisual.cs 畫（沿雷射折線鋪一條帶子）。
// 見 readme/LASER.md〈黑色雷射 LaserStyle〉。
//
// 網格：uv.x＝沿線世界長度（從砲口起算，頭尾圓頭會超出 0～_Length）、uv.y＝橫向 -1～1。
// ① 黑芯：真的是黑（premultiplied：rgb≈0、alpha 高），邊緣被煙扭動、粗細沿線起伏。
// ② 死氣：灰黑煙絲往前流（fbm 雜訊），從黑芯往外散。
// ③ 外圍極淡冷灰光：讓黑光束在暗地板上讀得出輪廓（同誅魔之刃黑色閃電的作法）。
// ④ 尾端（2026-12-08 改）：最後 _TipLen 單位整條帶子收成尖、尾段被煙絲啃碎，不再是一刀切的方頭。
// ⚠ 為什麼不用 DipanVfx 的 DipanBeam：那是純加色（輸出 alpha 0），加黑＝什麼都沒加。
// ⚠ premultiplied alpha（Blend One OneMinusSrcAlpha）；Linear 色彩空間：顏色放 Properties（自動 sRGB→線性，PROBLEMS E11）。
// 公式與 TempImage/weapon_deathwave/tools/preview.py（numpy 預覽）一一對應，改一邊要改另一邊。
Shader "Custom/DeathBeam"
{
    Properties
    {
        _CoreColor ("黑芯顏色", Color) = (0.012, 0.010, 0.014, 1)
        _CoreAlpha ("黑芯不透明度", Range(0, 1)) = 0.97
        _CoreWidth ("黑芯寬（佔帶子半寬）", Range(0.05, 1)) = 0.34
        _Warp ("黑芯邊緣扭動", Range(0, 1)) = 0.45
        _SmokeColor ("死氣煙顏色", Color) = (0.075, 0.075, 0.085, 1)
        _SmokeAmount ("死氣煙量", Range(0, 1)) = 0.9
        _SmokeWidth ("死氣煙寬", Range(0.2, 1.2)) = 1.0
        _GlowColor ("外圍冷灰光", Color) = (0.55, 0.64, 0.62, 1)
        _GlowAmount ("外圍冷灰光量", Range(0, 1)) = 0.42
        _GlowSharp ("外圍光細度", Range(0.5, 10)) = 3.2
        _NoiseScale ("雜訊密度（每世界單位）", Range(0.2, 5)) = 1.4
        _Flow ("往前流速", Range(0, 6)) = 1.6
        _EndFade ("砲口淡入長度（世界單位）", Range(0.01, 2)) = 0.35
        _TipLen ("尾端收尖長度（世界單位）", Range(0.1, 6)) = 2.4
        _TipTaper ("尾尖剩多寬（比例）", Range(0, 1)) = 0.08
        _TipBreak ("尾段被煙啃碎的程度", Range(0, 2)) = 0.7
        // 每條光束用 MaterialPropertyBlock 覆寫
        _Length ("光束長度", Float) = 1
        _Fade ("整體淡入淡出", Range(0, 1)) = 1
        _Seed ("亂數種子", Float) = 3.7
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

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f     { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            float4 _CoreColor, _SmokeColor, _GlowColor;
            float _CoreAlpha, _CoreWidth, _Warp, _SmokeAmount, _SmokeWidth, _GlowAmount, _GlowSharp;
            float _NoiseScale, _Flow, _EndFade, _TipLen, _TipTaper, _TipBreak, _Length, _Fade, _Seed;

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            float hash2(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                float d = dot(p, p + 45.32);
                p += d;
                return frac(p.x * p.y);
            }

            float vnoise(float2 p)
            {
                float2 i = floor(p), f = p - i;
                float2 u = f * f * (3.0 - 2.0 * f);
                float a = hash2(i), b = hash2(i + float2(1, 0)), c = hash2(i + float2(0, 1)), d = hash2(i + float2(1, 1));
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            float fbm(float2 p)
            {
                return (0.5 * vnoise(p) + 0.25 * vnoise(p * 2.0) + 0.125 * vnoise(p * 4.0)) / 0.875;
            }

            float4 frag (v2f i) : SV_Target
            {
                float s = i.uv.x;
                float t = _Time.y;

                // 尾端（2026-12-08 作者：結尾一刀切不好看）：整條帶子往尾尖收成一點，尾段再被煙絲啃碎
                float tip = saturate((_Length - s) / _TipLen);
                tip = tip * (2.0 - tip);                                    // ease-out：越接近尾尖收得越快
                float env = _TipTaper + (1.0 - _TipTaper) * tip;
                float yr = i.uv.y / max(env, 1e-3);
                float inside = step(abs(yr), 1.0);
                float y = clamp(yr, -1.0, 1.0);

                float n  = fbm(float2(s * _NoiseScale - t * _Flow, y * 1.1 + _Seed));
                float n2 = fbm(float2(s * _NoiseScale * 0.45 - t * _Flow * 0.5 + 11.0, _Seed * 2.0));
                float yd = y + (n - 0.5) * _Warp;
                float ay = abs(yd);
                float cw = _CoreWidth * (0.6 + 0.8 * n2);
                float core = saturate((cw - ay) / (cw * 0.35)) * _CoreAlpha;

                float w = fbm(float2(s * _NoiseScale * 0.8 - t * _Flow * 1.3 + 5.0, y * 2.4 + _Seed * 0.5));
                float sm = saturate(((1.0 - abs(y) / _SmokeWidth) * (0.55 + w * 1.25) - 0.42) * 2.2) * _SmokeAmount;
                float glow = exp(-y * y * _GlowSharp) * saturate(1.0 - y * y) * _GlowAmount * (0.5 + 0.9 * w);

                float brk = saturate((tip * (1.0 + _TipBreak) - w * _TipBreak) / 0.3);
                core *= brk;
                sm *= saturate(brk * 1.4);
                glow *= saturate(brk * 1.2);

                float ef = saturate(s / _EndFade) * inside;

                // premultiplied 合成：外光在下、煙在中、黑芯在上
                float3 rgb = _GlowColor.rgb * glow;
                float a = glow;
                rgb = _SmokeColor.rgb * sm + rgb * (1.0 - sm);
                a = sm + a * (1.0 - sm);
                rgb = _CoreColor.rgb * core + rgb * (1.0 - core);
                a = core + a * (1.0 - core);
                return float4(rgb, a) * (ef * _Fade);
            }
            ENDCG
        }
    }
    Fallback Off
}
