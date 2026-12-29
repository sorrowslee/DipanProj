// 地獄火（DipanVfx；尼德霍格專武「尼德霍格之怒」沿路噴的火與打到東西時的火團；說明見 readme/GROUND_SPIKE.md §5c）。
// 2026-12-28 第一版是一根根火柱，2026-12-29 作者改成火焰噴射（火球往前衝、火舌往後拖）。
// 圖是 GPT 手繪的靜態火球（hellfire.png：一列 4 款，每格 256×512，格底往上 16 px＝球底；RGB＝顏色、A＝濃度），動作全在這裡：
//   ① 火舌沿著自己的方向流動、擺動 ② 剛冒出來燒亮 ③ 越燒越暗紅 ④ 收尾從外圍一塊塊碎掉。位置、大小、朝哪邊由 HellfireFx 決定。
// 頂點資料（所有火合成一個網格、一次畫完）：
//   uv0＝格內 u、v、第幾款、1＝球底邊緣用噪聲咬開（噴射與打中的火團：一顆疊一顆才不會露出一節一節的弧線）
//   uv1＝橫向長大、縱向長大、碎掉 0~1、熱度 0~1；uv2＝亂數、經過秒數、亮度、降溫 0~1
// 混合 premultiplied（One OneMinusSrcAlpha）：火底下會壓暗，疊在灰藍地板上不會變粉紅。
Shader "Custom/DipanHellfire"
{
    Properties
    {
        _MainTex ("火焰圖（1 列 × 4 款）", 2D) = "black" {}
        _NoiseTex ("噪聲（程式自動指定）", 2D) = "gray" {}
        _Gain ("亮度", Float) = 1.35
        _Cover ("遮住底下的比例", Range(0, 1)) = 0.94
        _Sway ("火舌擺動", Float) = 0.12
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
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #define TEXL(t, uv) tex2Dlod(t, float4((uv).x, (uv).y, 0, 0))

            struct appdata { float4 vertex : POSITION; float4 uv0 : TEXCOORD0; float4 uv1 : TEXCOORD1; float4 uv2 : TEXCOORD2; };
            struct v2f { float4 pos : SV_POSITION; float4 uv0 : TEXCOORD0; float4 uv1 : TEXCOORD1; float4 uv2 : TEXCOORD2; };

            sampler2D _MainTex, _NoiseTex;
            float _Gain, _Cover, _Sway;

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv0 = v.uv0; o.uv1 = v.uv1; o.uv2 = v.uv2;
                return o;
            }

            #define FOOT 0.03125   // 球底在格子裡的高度（16/512）

            float4 Cell(float2 p, float col)
            {
                return TEXL(_MainTex, float2((col + clamp(p.x, 0.004, 0.996)) * 0.25, clamp(p.y, 0.002, 0.998)));
            }

            float4 frag (v2f i) : SV_Target
            {
                float2 uv = i.uv0.xy;
                float erode = i.uv1.z, heat = i.uv1.w, seed = i.uv2.x, t = i.uv2.y, cool = i.uv2.w;

                // 長大（以球底為準）
                float2 p = float2(0.5 + (uv.x - 0.5) / max(i.uv1.x, 0.02), FOOT + (uv.y - FOOT) / max(i.uv1.y, 0.02));
                float h = saturate((p.y - FOOT) / (1.0 - FOOT));

                // 往火舌方向捲的噪聲：扭火舌（球底不動、越遠越晃）
                float2 q = float2(uv.x * 0.5, uv.y);
                float3 n1 = TEXL(_NoiseTex, q * 0.9 + float2(seed, -t * 0.9)).rgb;
                float3 n2 = TEXL(_NoiseTex, q * 2.1 + float2(-seed * 0.61, -t * 1.7)).rgb;
                p.x += ((n1.r - 0.5) * 1.3 + (n2.g - 0.5) * 0.7) * _Sway * (0.15 + h) * (1.0 + erode);
                p.y += (n2.r - 0.5) * 0.07 * h - erode * erode * 0.07;

                // 只取自己這一格。兩份錯開半拍、各自流動的取樣互相淡化 ⇒ 火一直在燒，圖不會整張滑走
                float2 inside = step(float2(0.004, 0.0), p) * step(p, float2(0.996, 0.997));
                float ph = frac(t * 1.5 + seed), ph2 = frac(ph + 0.5), flow = 0.065 * (0.25 + h);
                float4 s = lerp(Cell(p - float2(0.0, (ph - 0.5) * flow), i.uv0.z), Cell(p - float2(0.0, (ph2 - 0.5) * flow), i.uv0.z), abs(ph - 0.5) * 2.0);
                float a = s.a * inside.x * inside.y;
                a *= lerp(1.0, smoothstep(0.0, 0.07, p.y - FOOT - 0.01 - (n2.b - 0.4) * 0.10), i.uv0.w);
                float lum = dot(s.rgb, float3(0.35, 0.55, 0.10));

                // 碎掉：外圍先沒、球心撐最久，整顆越碎越小（不留一條亮芯）
                float3 n3 = TEXL(_NoiseTex, float2(uv.x * 1.5, uv.y * 1.15) + float2(seed * 1.7, -t * 0.8)).rgb;
                float n = n3.b * 0.6 + n3.g * 0.4;
                float core = 1.0 - saturate(length((p - float2(0.5, 0.24)) * float2(1.6, 1.5)));
                float keep = (n - 0.5) * 1.9 + 0.62 + core * 0.35 - erode * 1.75;
                float k = lerp(1.0, smoothstep(0.0, 0.22, keep), saturate(erode * 6.0));
                float rim = (1.0 - smoothstep(0.10, 0.45, keep)) * saturate(erode * 4.0);
                a *= k;

                // 顏色：手繪原色
                float3 col = s.rgb;
                // 白熱的球心隨著變老退成帶紋路的橘（一顆疊一顆時，不會連成一條白帶，也不會剩一塊平塗的橘）
                float old = saturate(cool * 2.2 + 0.25 * i.uv0.w);
                float grain = saturate((n1.b * 0.5 + n2.r * 0.5 - 0.34) * 3.2);
                col = lerp(col, float3(col.r * (0.72 + 0.28 * grain), min(col.g, (0.10 + 0.30 * col.g) * (0.45 + 0.85 * grain)), min(col.b, 0.02)), old);
                // 剛冒出來整片燒亮
                col = col * (1.0 + 1.6 * heat) + float3(0.55, 0.34, 0.035) * heat * (0.35 + 1.6 * lum);
                // 降溫：越燒越暗紅，看得出一波一波往前推
                col = lerp(col, float3(col.r * 0.50, col.g * (0.14 + 0.32 * lum), col.b * 0.08), cool);
                col += float3(0.42, 0.10, 0.008) * rim * (0.35 + lum);   // 碎口燒紅
                col *= _Gain * i.uv2.z;
                return float4(col * a, a * _Cover);
            }
            ENDCG
        }
    }
    Fallback Off
}
