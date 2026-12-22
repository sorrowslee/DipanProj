// 墜神爪出手瞬間的地面效果（2026-12-22，作者：放出去要有爽快感；鏡頭不要震動）：
//   _Mode 0＝每道起點的放射狀地裂（模擬 claw_impact_anim.py 的 cracks2()，0.08 秒裂開，跟爪痕一起消失）
//   _Mode 1＝腳前往外擴散的塵土衝擊環（模擬 ring()，0.45 秒，外圈深色塵牆＋內緣一圈亮塵）
// 由 Scripts/Weapon/ClawWaveShot.cs 擺方片；uv0 0~1，p＝(uv×2−1)×_HalfPx＝以中心為原點的「模擬像素」座標（H＝226px）。
// ⚠ Linear 色彩空間：先在 sRGB 照模擬疊完，最後不透明度改 1−(1−A)^2.0（顏色不是純黑，2.0 比 2.2 接近）（PROBLEMS E11）。
Shader "Custom/ClawWaveBurst"
{
    Properties { }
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
            #pragma target 3.0
            #include "UnityCG.cginc"

            float _Mode;
            float2 _HalfPx;   // 方片半寬、半高（模擬像素）
            float _R;         // 地裂：目前半徑；衝擊環：環半徑（模擬像素）
            float _Age;       // 衝擊環：出手後幾秒
            float _Fade;      // 地裂：跟爪痕一起淡出
            float4 _O;        // 地裂：雜訊偏移 xy、z＝第幾道、w＝種子

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert (appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; return o; }

            float hash21(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float vnoise(float2 p)
            {
                float2 i = floor(p), f = frac(p); float2 w = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(hash21(i), hash21(i + float2(1, 0)), w.x), lerp(hash21(i + float2(0, 1)), hash21(i + float2(1, 1)), w.x), w.y);
            }
            float Sq(float x) { return x * x; }   // ⚠ 不用 pow(x, 2)：底數是負的時候 HLSL 的 pow 是 NaN
            void Over(inout float3 C, inout float A, float3 c, float a) { a = saturate(a); C = C * (1.0 - a) + c * a; A = A * (1.0 - a) + a; }

            float4 frag (v2f i) : SV_Target
            {
                float2 p = (i.uv * 2.0 - 1.0) * _HalfPx;
                float3 C = 0; float A = 0;
                if (_Mode < 0.5)
                {
                    float R = _R;
                    if (R < 2.0) discard;
                    float dx = p.x, dy = p.y * 1.6;
                    float r = sqrt(dx * dx + dy * dy);
                    float ang = atan2(dy, dx);
                    float nzz = 0.5 + (vnoise(float2(ang * 60.0 + _O.x, r * 0.6 + _O.y) / 6.0 + 83.9) - 0.5) * 0.85;   // 模擬 ln(T6, ang×60, r×0.6)
                    float lineM = (abs(sin(ang * 4.5 + nzz * 4.0 + _O.z * 1.7 + _O.w)) < (0.10 + 0.08 * (1.0 - r / R))) ? 1.0 : 0.0;
                    float m = lineM * ((r < R * (0.55 + 0.45 * nzz)) ? 1.0 : 0.0) * ((r > 0.05 * R) ? 1.0 : 0.0) + exp(-Sq(r / (0.35 * R))) * 0.5;
                    Over(C, A, float3(0.04, 0.03, 0.03), saturate(m) * 0.95 * _Fade);
                }
                else
                {
                    float a = _Age;
                    if (a < 0.0 || a > 0.45) discard;
                    float R = _R;
                    float d = sqrt(p.x * p.x + (p.y * 2.2) * (p.y * 2.2));
                    float wd = 12.0 + 26.0 * a / 0.45, f = 1.0 - a / 0.45;
                    Over(C, A, float3(0.14, 0.11, 0.09), exp(-Sq((d - R) / wd)) * f * 0.75);                   // 深色塵牆
                    Over(C, A, float3(0.62, 0.56, 0.48), exp(-Sq((d - R + wd * 1.1) / (wd * 0.6))) * f * 0.45); // 內緣亮塵
                }
                if (A < 0.002) discard;
                float A2 = 1.0 - pow(1.0 - A, 2.0);
                return float4(GammaToLinearSpace(C / A) * A2, A2);
            }
            ENDCG
        }
    }
    Fallback Off
}
