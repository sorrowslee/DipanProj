// 尼德霍格三階特效「焚天龍影」（2026-12-28）。元件 Scripts/Gacha/BloodlineFireDragon.cs。
// 腳底竄起的火螺旋捲上身 → 頭頂聚成火球 → 爆開成一顆火焰構成的龍首、朝面向噴火 → 燒散。
// 火是離線流體模擬烤成的序列圖（tools/art/bloodline_Blazeborn/fx/bake.c → pack_fire.py）：單通道存火的**綠色**強度（÷ _Range.x 後開 2.5 次方根），
// 紅與藍在這裡依綠反推（暗紅→橙→黃白；火的層次全在綠，紅很早就飽和，存紅會變成一片橙），相鄰兩格交叉淡化。線性空間運算、premultiplied：火的底下會壓暗，疊在灰藍地板上才不會變粉紅。
// 三種用途共用這支（_Mode，混合方式由元件設在材質上）：0＝火（One OneMinusSrcAlpha）、1＝地板受光（DstColor One）、2＝角色受光（One One）。
Shader "Custom/BloodlineFireDragon"
{
    Properties
    {
        _MainTex ("Sprite（角色受光用）", 2D) = "white" {}
        _TexA ("這一格的圖集", 2D) = "black" {}
        _TexB ("下一格的圖集", 2D) = "black" {}
        _Gain ("火的亮度", Float) = 1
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
            #define TEXL(t, uv) tex2Dlod(t, float4((uv).x, (uv).y, 0, 0))

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float4 wuv : TEXCOORD0; };

            sampler2D _MainTex, _TexA, _TexB;
            float _Gain, _Mode;
            // 由 BloodlineFireDragon 每幀餵
            float4 _Map;       // 世界 → 模擬畫布（960×900、y 朝下）：px＝x＋y·世界x、py＝z＋w·世界y
            float4 _RectA;     // 這一格在畫布上的範圍（左、上、寬、高）；寬 0＝沒有這一格
            float4 _UvA;       // 圖集 uv＝xy＋(畫布座標－左上)·zw
            float4 _RectB;
            float4 _UvB;
            float4 _Range;     // x＝存檔時的強度上限、y＝往下一格淡化 0~1、z＝被打斷燒散 0~1、w＝0 捲火 1 龍（兩種火的色階略不同）
            float4 _Light;     // 受光：x＝捲火亮度、y＝龍亮度、z＝火頭捲到多高（0~1.1 身高）
            float4 _Center;    // xy＝腳底（世界座標）、z＝角色身高 H

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.wuv = float4(mul(unity_ObjectToWorld, v.vertex).xy, v.uv);
                return o;
            }

            float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float VNoise(float2 p)
            {
                float2 i = floor(p), f = p - i; f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), f.x), f.y);
            }

            float FrameA(float2 p)
            {
                float2 q = p - _RectA.xy;
                float s = TEXL(_TexA, _UvA.xy + q * _UvA.zw).r;
                return (q.x > 0.0 && q.y > 0.0 && q.x < _RectA.z && q.y < _RectA.w) ? s * s * sqrt(s) * _Range.x : 0.0;
            }
            float FrameB(float2 p)
            {
                float2 q = p - _RectB.xy;
                float s = TEXL(_TexB, _UvB.xy + q * _UvB.zw).r;
                return (q.x > 0.0 && q.y > 0.0 && q.x < _RectB.z && q.y < _RectB.w) ? s * s * sqrt(s) * _Range.x : 0.0;
            }

            float4 Fire(float2 world)
            {
                float2 p = _Map.xz + _Map.yw * world;
                float g = lerp(FrameA(p), FrameB(p), _Range.y);
                // 被打斷：一塊一塊燒掉
                float n = VNoise(p / 26.0) * 0.65 + VNoise(p / 11.0 + 7.3) * 0.35;
                g *= saturate((n + 0.55 - _Range.z * 1.55) / 0.55) * _Gain;
                // 綠 → 紅、藍：係數由模擬的實際顏色擬合（_Range.w：0 捲火、1 龍）
                g = max(g, 1e-6);
                float r = lerp(6.341 * pow(g, 1.019) / (1.0 + 1.553 * sqrt(g)), 7.969 * pow(g, 0.916) / (1.0 + 1.841 * sqrt(g)), _Range.w);
                float b = lerp(0.124 * g + 0.179 * pow(g, 2.562),               0.103 * g + 0.065 * pow(g, 2.483), _Range.w);
                // 龍的暗部再往紅推（同樣的綠，龍身的火絲比流體火紅；一條曲線擬合會取中間而變平）
                float3 c = float3(r, g * lerp(1.0, lerp(0.80, 1.0, smoothstep(0.12, 0.85, g)), _Range.w), b);
                c = c < 0.7 ? c : 0.7 + 0.3 * (1.0 - exp(-(c - 0.7) * 1.8333));   // 亮部壓縮（避免整片死白）
                return float4(c, (1.0 - exp(-r * lerp(1.5, 2.8, _Range.w))) * lerp(0.92, 0.97, _Range.w));
            }

            float4 FloorLight(float2 world)
            {
                float2 d = (world - _Center.xy) / _Center.z; d.y *= 2.0;
                float d2 = dot(d, d);
                float g = (_Light.x * 2.6 * exp(-d2 * 1.7) + _Light.y * 1.15 * exp(-d2 * 0.42)) * saturate((9.0 - d2) * 0.5);
                return float4(g * float3(2.1, 0.85, 0.22), 0.0);
            }

            float4 BodyLight(float2 world, float2 uv)
            {
                float4 q = TEXL(_MainTex, uv);
                float up = saturate((world.y - _Center.y) / _Center.z), k = (up - _Light.z) / 0.55;
                float lt = _Light.x * 1.5 * exp(-k * k) + _Light.y * 1.1 * (0.35 + 0.65 * up);
                return float4((q.rgb * float3(1.26, 0.54, 0.17) + float3(0.022, 0.007, 0.0)) * lt * q.a, 0.0);
            }

            float4 frag (v2f i) : SV_Target
            {
                if (_Mode < 0.5) return Fire(i.wuv.xy);
                if (_Mode < 1.5) return FloorLight(i.wuv.xy);
                return BodyLight(i.wuv.xy, i.wuv.zw);
            }
            ENDCG
        }
    }
}
