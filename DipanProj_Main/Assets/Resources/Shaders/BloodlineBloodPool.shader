// 該隱三階特效「血泊」（2026-12-20）。元件 Scripts/Gacha/BloodlineBloodPool.cs。
// 第四版（2026-12-20 晚）：**改用畫的**。前三版都是程式算出來的一灘血（照模擬的暗紅半透明→像污水；不透明鮮紅→像紅油漆；
//   物理吸光→變暗、輪廓外濺點成了雜訊），跟手繪的地板／角色放在一起都不像同一個世界。作者同意改用 GPT 照遊戲畫風畫的血泊與血跡：
//   _PoolTex＝主血泊（Resources/VfxEffects/BloodlineBloodPool/blood_pool_main，320×128，四周留 6% 透明邊）
//   _StainTex＝走路血跡圖集（blood_stains_atlas，4 格橫排、每格 160×64）
//   程式只負責讓它活起來：UV 輕微蠕動、畫好的白色反光跟著一道慢慢掃過的光閃一下、化血時的泡泡；血跡每個足跡點隨機挑一格（可左右翻），隨時間淡掉。
// 舊版都留在 TempImage/remake_Cain/fx/（v2 不透明、v3 吸光）。前處理腳本 tools/art/bloodline_Bloodborn/fx/prep_bloodpool_tex.py／prep_bloodstain_atlas.py。
// 混合：premultiplied（One OneMinusSrcAlpha）；貼圖是 sRGB，取樣自動轉線性。
Shader "Custom/BloodlineBloodPool"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite（只給 UV）", 2D) = "white" {}
        _PoolTex ("血泊（畫的）", 2D) = "black" {}
        _StainTex ("血跡圖集（4 格橫排）", 2D) = "black" {}
        _StainCells ("血跡圖集格數", Float) = 4
        _WobbleAmp ("蠕動幅度（UV）", Float) = 0.008
        _WobbleSpeed ("蠕動速度", Float) = 0.5
        _ShimmerGain ("反光閃動強度", Float) = 0.35
        _ShimmerPeriod ("反光掃過週期（秒）", Float) = 3.2
        _TrailAlpha ("血跡濃度（剛踩下時）", Float) = 0.9
        _ShineColor ("泡泡／閃光顏色", Color) = (1, 0.95, 0.95, 1)
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" }
        Cull Off
        ZWrite Off
        Lighting Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 world : TEXCOORD0; fixed4 color : COLOR; };

            sampler2D _PoolTex, _StainTex;
            float _StainCells, _WobbleAmp, _WobbleSpeed, _ShimmerGain, _ShimmerPeriod, _TrailAlpha;
            fixed4 _ShineColor;
            // 由 BloodlineBloodPool 每幀餵
            float4 _Stamps[64];   // [0] 不用；[1..] 足跡：xy＝世界座標、z＝強度 0~1、w＝格子編號（整數部分）＋0.5＝左右翻
            float _StampCount;
            float4 _Radius;       // xy＝血泊貼圖的半寬／半高（世界單位，已乘化血放大）
            float4 _TrailRadius;  // xy＝一塊血跡的半寬／半高（世界單位）
            float4 _Center;       // xy＝血泊中心
            float4 _Bubbles[4];   // xy＝世界座標、z＝最大半徑（角色像素）、w＝進度 0~1（<0 或 >1＝沒有）
            float _FxTime;        // 自己累加的時間（暫停時凍住）
            float _PixelSize;     // 一格角色像素的世界大小（泡泡用）

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xy;
                o.color = v.color;
                return o;
            }

            float hash2(float2 p) { return frac(sin(p.x * 127.1 + p.y * 311.7) * 43758.5453); }
            float vnoise(float2 p)
            {
                float2 i = floor(p), f = p - i;
                float2 u = f * f * (3.0 - 2.0 * f);
                float a = hash2(i), b = hash2(i + float2(1, 0));
                float c = hash2(i + float2(0, 1)), d = hash2(i + float2(1, 1));
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float2 w = i.world;
                float t = _FxTime;

                // ── 血泊 ──
                float2 uv = (w - _Center.xy) / (_Radius.xy * 2.0) + 0.5;
                float2 wob = float2(vnoise(uv * 6.0 + float2(t * _WobbleSpeed, 0.0)),
                                    vnoise(uv * 6.0 + float2(7.3, -t * _WobbleSpeed * 0.8))) - 0.5;
                uv += wob * 2.0 * _WobbleAmp;
                float4 pool = 0;
                if (all(uv > 0.0) && all(uv < 1.0)) pool = tex2Dlod(_PoolTex, float4(uv, 0, 0));   // 沒有 mip，用 lod 免得分支裡算導數
                // 反光閃動：畫好的亮處（白色反光）被一道斜向的光掃過時再亮一點
                float lum = dot(pool.rgb, float3(0.3, 0.59, 0.11));
                float hl = smoothstep(0.25, 0.7, lum);
                float sweep = frac(t / max(_ShimmerPeriod, 0.1));
                float band = uv.x * 0.8 - uv.y * 0.4 - (sweep * 1.8 - 0.5);
                float shim = exp(-band * band * 60.0);
                float3 pc = pool.rgb + _ShineColor.rgb * hl * shim * _ShimmerGain;
                // 泡泡（化血時）
                float px = max(_PixelSize, 1e-4);
                [unroll] for (int b = 0; b < 4; b++)
                {
                    float4 B = _Bubbles[b];
                    if (B.w < 0.0 || B.w > 1.0) continue;
                    float2 q = (w - B.xy) / px;
                    float rr = sqrt(q.x * q.x + (q.y / 0.7) * (q.y / 0.7));
                    pc += _ShineColor.rgb * saturate(1.0 - abs(rr - B.z * B.w)) * (1.0 - B.w) * 0.5 * pool.a;
                }
                float pa = pool.a;

                // ── 走過的血跡：每個點一塊畫的血跡，取最濃的那塊 ──
                float ta = 0.0; float3 tc = 0;
                int cnt = (int)_StampCount;
                [loop] for (int k = 1; k < 64; k++)
                {
                    if (k >= cnt) break;
                    float4 s = _Stamps[k];
                    float2 suv = (w - s.xy) / (_TrailRadius.xy * 2.0) + 0.5;
                    if (any(suv < 0.0) || any(suv > 1.0)) continue;
                    float cell = floor(s.w);
                    if (frac(s.w) > 0.25) suv.x = 1.0 - suv.x;
                    float4 c = tex2Dlod(_StainTex, float4((cell + suv.x) / max(_StainCells, 1.0), suv.y, 0, 0));
                    float a = c.a * s.z * _TrailAlpha;
                    if (a > ta) { ta = a; tc = c.rgb; }
                }

                // 血泊蓋在血跡上（premultiplied）
                float A = pa + ta * (1.0 - pa);
                float3 C = pc * pa + tc * ta * (1.0 - pa);
                float fade = i.color.a;
                return float4(C, A) * fade;
            }
            ENDCG
        }
    }
}
