// 蟲皇三階特效「蟲龍捲」（2026-12-30）。元件 Scripts/Gacha/BloodlineSwarm.cs、計算 BloodlineSwarmSim.cs。
// 四種異形蟲從土裡鑽出、爬向蟲皇、盤旋包住他、再一股一股飛走。所有東西是幾張動態網格，頂點帶著種類，這支依種類畫：
// 0 蟲（圖集）、1 橘光拖尾、2 影子、3 土洞、4 土粒、5 蟲柱裡填空隙的暗霧、6 地上的橘光、7 血沫（6、7 是專武「噬界蟲潮」用，Scripts/Weapon/SwarmTideSim.cs）。線性空間運算、premultiplied。
// 三種用途（_Mode，混合方式由元件設）：0＝上述網格（One OneMinusSrcAlpha）、1＝地板變暗＋受光（DstColor OneMinusSrcAlpha）、2＝角色變暗＋受光（One OneMinusSrcAlpha）。
// ⚠ 貼圖存的是 **premultiplied**（線性相乘後才編成 sRGB），匯入要開 sRGB、開 mipmap、關 alphaIsTransparency。
Shader "Custom/BloodlineSwarm"
{
    Properties
    {
        _MainTex ("蟲的圖集／角色 sprite", 2D) = "black" {}
        [HideInInspector] _Mode ("用途", Float) = 0
        [HideInInspector] _SrcBlend ("", Float) = 1
        [HideInInspector] _DstBlend ("", Float) = 10
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" }
        Cull Off
        ZWrite Off
        Lighting Off
        Blend [_SrcBlend] [_DstBlend]

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            struct appdata { float4 vertex : POSITION; float4 a : TEXCOORD0; float4 b : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; float4 a : TEXCOORD0; float4 b : TEXCOORD1; };

            sampler2D _MainTex;
            float _Mode;
            float4 _Swarm;   // x＝時間、y＝盤旋累積角度、z＝暗霧升到多高 0~1、w＝橘光呼吸
            float4 _Light;   // x＝蟲柱存在感 0~1、y＝受光強度（存在感 × 呼吸 × 倍率）

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.a = v.a;
                o.b = v.b;
                return o;
            }

            float Ramp(float a, float b, float x) { float t = saturate((x - a) / (b - a)); return t * t * (3.0 - 2.0 * t); }
            float Hash(float2 p) { p = frac(p * float2(0.1031, 0.1030)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x * 7.13); }
            float VNoise(float2 p)
            {
                float2 i = floor(p), f = p - i; f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), f.x), f.y);
            }

            // a＝(圖集 uv, 種類, 露出多少)、b＝(明暗, 不透明度, 發光)
            float4 Bug(float4 tex, float4 a, float4 b)
            {
                float3 c = tex.rgb / max(tex.a, 1e-3);
                float g = Ramp(0.60, 0.80, c.r) * Ramp(0.09, 0.14, c.g) * (1.0 - Ramp(0.10, 0.16, c.b)) * tex.a;   // 橘色的發光處由顏色認出來
                float3 o = tex.rgb * b.x + g * b.z * float3(1.5, 0.48, 0.06);
                o /= 1.0 + max(max(o.r, o.g) - 0.85, 0.0) * 1.15;   // 壓亮部但保住橘色（讓螢幕自己截會變成硬黃點）
                return float4(o, tex.a) * (b.y * saturate(a.w));
            }

            float2 Axis(float h) { float k = 0.30 * h * h; return float2(k * sin(2.6 * h - 3.0 * _Swarm.x), 0.8 * k * cos(2.2 * h - 2.3 * _Swarm.x)); }

            // 蟲柱的暗霧：把畫面上的點反推回柱面（前半或後半圈），沿螺旋帶流動
            float4 Haze(float2 p, float side, float amount)
            {
                float h = p.y / 1.55, z = 0.0, r = 1.0; float2 ax = 0.0;
                for (int k = 0; k < 3; k++)
                {
                    float hc = saturate(h);
                    r = (0.375 + 0.03 * hc + 0.40 * hc * hc) * 0.95; ax = Axis(hc);
                    float u = clamp((p.x - ax.x) / r, -1.0, 1.0);
                    z = sqrt(max(0.0, 1.0 - u * u)) * side;
                    h = (p.y + (z * r + ax.y) * 0.40 - 0.05) / 1.55;
                }
                float e = (p.x - ax.x) / r, th = atan2(z, clamp(e, -1.0, 1.0)) + _Swarm.y;
                float band = 0.5 + 0.5 * cos(3.0 * th - 17.907 * h);
                float2 q = float2(th * 7.8, h * 33.0 + _Swarm.y * 2.5);
                float n = Ramp(0.18, 0.82, VNoise(q) * 0.62 + VNoise(q * 2.3 + 17.0) * 0.38);
                float a = Ramp(1.0, 0.93, abs(e)) * Ramp(-0.03, 0.06, h) * Ramp(_Swarm.z * 0.98, _Swarm.z * 0.98 - 0.34, h) * Ramp(0.12, 0.60, n * 0.62 + band * 0.50) * amount;
                float3 lit = (side > 0.0 ? float3(0.20, 0.048, 0.035) : float3(0.10, 0.025, 0.02)) * (band * n * _Swarm.w);
                return float4((float3(0.020, 0.007, 0.016) + lit) * a, a);
            }

            float4 Swarm(float4 a, float4 b, float4 tex)
            {
                float t = a.z;
                if (t < 0.5) return Bug(tex, a, b);
                if (t < 1.5)   // 帶一點遮蓋的加亮：疊再多層也收斂在橘色，純加亮會疊成黃色
                {
                    float d = a.x * a.x, k = min(1.0, b.x * (1.15 * exp(-d * 26.0) + 0.55 * exp(-d * 8.0) + 0.20 * exp(-d * 1.6)) * (1.0 - d));
                    return float4(float3(1.22, 0.37, 0.05) * k, k * 0.72);
                }
                float e = dot(a.xy, a.xy);
                if (t < 2.5) return float4(0, 0, 0, b.y * exp(-e * 1.6));
                if (t < 3.5)
                {
                    float s = sqrt(e) - 1.12, dark = 0.88 * b.y * Ramp(1.1, 0.45, e), rim = exp(-s * s * 25.0) * b.y * 0.6;
                    return float4(float3(0.13, 0.10, 0.08) * rim, 1.0 - (1.0 - dark) * (1.0 - rim));
                }
                if (t < 4.5) { float k = saturate((1.0 - e) * 2.0) * b.y; return float4(float3(0.15, 0.115, 0.09) * k, k); }
                if (t < 5.5) return Haze(a.xy, b.x, b.y);
                if (t < 6.5) return float4(float3(1.0, 0.30, 0.04) * (b.y * exp(-e * 2.2) * saturate((2.9 - e) * 2.0)), 0.0);
                { float k = saturate((1.0 - e) * 2.0) * b.y; return float4(float3(0.20, 0.008, 0.015) * k, k); }
            }

            // 結果 = 地板 × (rgb + 1 − a)
            float4 Floor(float2 p)
            {
                float d2 = p.x * p.x + p.y * p.y / 0.1764, dark = d2 / 0.3844;
                float k = 1.0 - exp(-2.6 * _Light.y * exp(-d2 / 0.7225));   // 不超過 1：乘法混合的來源會被截，紅先截掉就偏綠
                return float4(k * float3(1.0, 0.34, 0.055), 0.42 * _Light.x * exp(-dark * dark));
            }

            float4 frag (v2f i) : SV_Target
            {
                float4 tex = tex2D(_MainTex, i.a.xy);   // 取樣放在分支外（mipmap 要用導數）
                if (_Mode < 0.5) return Swarm(i.a, i.b, tex);
                if (_Mode < 1.5) return Floor((i.a.xy - 0.5) * float2(4.4, 1.9));
                return float4(tex.rgb * _Light.y * 0.55 * float3(1.3, 0.42, 0.08), 0.35 * _Light.x) * tex.a;
            }
            ENDCG
        }
    }
}
