// 旱魃三階特效「旱災」之一：腳下焦土（2026-12-18）。元件 Scripts/Gacha/BloodlineDrought.cs；模擬 tools/art/bloodline_Jiangshi/fx/drought_sim.py（改算式兩邊一起改）。
// 一張方片蓋住「目前腳下＋走過還沒冷卻的足跡」的外接框；每個像素：
//   熱度 heat ＝ 所有足跡點（_Stamps：xy＝世界座標、z＝強度 0~1）的橢圓蓋章取最大值，橢圓邊緣用雜訊打散（不要硬圓盤）
//   → 乾裂土色淡入（heat 越高越乾）→ 世界座標 Voronoi 龜裂挖黑 → **只有目前腳下那圈**的裂縫透岩漿光（跟 _Pulse 心跳、由腳往外的熱波），
//   再乘 _GlowAmount（元件給：站定後慢慢升到 1、一走動就降到 0）——作者 2026-12-18：走路只有裂痕、站著不動才熱到出現金光；足跡永遠只有裂痕。
// 龜裂與雜訊都用「世界座標對齊到角色像素格」（_PixelSize）算，所以跟序列圖一樣是一格一格的像素感，走動時花紋不會跟著滑。
// 混合：premultiplied（One OneMinusSrcAlpha）＝ 乾土與挖黑用 alpha 蓋、岩漿光直接加。專案是 Linear：Color 屬性填 sRGB，Unity 自動轉線性；挖黑的倍率另外做 2.2 次方補償。
Shader "Custom/BloodlineDroughtGround"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite（只給 UV）", 2D) = "white" {}
        _DryColor ("乾裂土色（暗處）", Color) = (0.361, 0.275, 0.196, 1)
        _DryVar ("乾裂土色（亮處加量）", Color) = (0.118, 0.078, 0.055, 1)
        _LavaColor ("岩漿光", Color) = (1, 0.471, 0.118, 1)
        _HotColor ("最熱處", Color) = (1, 0.824, 0.471, 1)
        _DryAlpha ("乾土覆蓋強度", Float) = 0.8
        _CrackDark ("裂縫挖黑", Float) = 0.85
        _GlowGain ("岩漿光亮度", Float) = 1.0
        _EdgeNoise ("邊緣打散幅度", Float) = 0.32
        _Squash ("龜裂塊俯視壓扁（y 方向）", Float) = 0.55
        _FineWeight ("細裂紋強度（大塊裡再切的小裂紋）", Float) = 0.2
        _FineScale ("細裂紋大小（相對大塊）", Float) = 0.5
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

            fixed4 _DryColor, _DryVar, _LavaColor, _HotColor;
            float _DryAlpha, _CrackDark, _GlowGain, _EdgeNoise, _Squash, _FineWeight, _FineScale;   // 細裂紋兩欄：2026-12-18 作者嫌太密，0.45／0.45 → 0.2／0.5
            // 由 BloodlineDrought 每幀餵
            float4 _Stamps[64];
            float _StampCount;
            float4 _Radius;       // xy＝焦土橢圓半徑（世界單位）
            float4 _Center;       // xy＝目前腳底
            float _Pulse;         // 0~1 心跳（跟身體裂縫同一顆）
            float _GlowAmount;    // 0~1 站定程度（走路＝0：只有裂痕）
            float _FxTime;        // 自己累加的時間（暫停時凍住）
            float _RipplePeriod;
            float _PixelSize;     // 一格角色像素的世界大小
            float _CellSize;      // 龜裂塊大小（世界單位）

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xy;
                o.color = v.color;
                return o;
            }

            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float vnoise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                float a = hash21(i), b = hash21(i + float2(1, 0));
                float c = hash21(i + float2(0, 1)), d = hash21(i + float2(1, 1));
                float2 u = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            // Voronoi：回傳 F2−F1（以格為單位）；越小越靠近兩塊之間的裂縫。
            float vorEdge(float2 x)
            {
                float2 n = floor(x), f = frac(x);
                float d1 = 8.0, d2 = 8.0;
                for (int j = -1; j <= 1; j++)
                for (int i = -1; i <= 1; i++)
                {
                    float2 g = float2(i, j);
                    float h = hash21(n + g);
                    float2 o = float2(h, hash21(n + g + h + 17.1));
                    float d = length(g + o - f);
                    if (d < d1) { d2 = d1; d1 = d; }
                    else if (d < d2) { d2 = d; }
                }
                return d2 - d1;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float px = max(_PixelSize, 1e-4);
                float2 w = (floor(i.world / px) + 0.5) * px;   // 對齊到角色像素格
                float2 pp = w / px;                             // 像素單位

                // 熱度：足跡橢圓蓋章取最大
                float en = 0.6 * vnoise(pp / 14.0) + 0.4 * vnoise(pp / 6.0 + 7.3);
                float nOff = _EdgeNoise * (en - 0.5);
                float heat = 0.0;
                int cnt = (int)_StampCount;
                [loop] for (int k = 0; k < 64; k++)
                {
                    if (k >= cnt) break;
                    float4 s = _Stamps[k];
                    float r = length((w - s.xy) / _Radius.xy) + nOff;
                    heat = max(heat, (1.0 - smoothstep(0.35, 1.0, r)) * s.z);
                }
                if (heat < 0.002) discard;

                float rc = length((w - _Center.xy) / _Radius.xy) + nOff;

                // 龜裂（兩種尺度）：e＝離裂縫多遠（像素）
                float cellPx = max(_CellSize / px, 2.0);
                float2 q = float2(pp.x, pp.y / max(_Squash, 0.05));
                float e1 = vorEdge(q / cellPx) * cellPx;
                float c2 = cellPx * max(_FineScale, 0.1);
                float e2 = vorEdge(q / c2 + 31.7) * c2;
                float crack = saturate(saturate(1.0 - e1 / 1.6) + _FineWeight * saturate(1.0 - e2 / 1.0));

                float plate = vnoise(pp / 6.0 + 11.3);
                float3 dry = _DryColor.rgb + _DryVar.rgb * plate;
                float da = smoothstep(0.05, 0.7, heat) * _DryAlpha;
                float ca = crack * smoothstep(0.1, 0.5, heat);
                float keep = pow(saturate(1.0 - _CrackDark * ca), 2.2);   // 挖黑（Linear 補償）

                float ripple = 0.55 + 0.45 * sin(6.2831853 * (_FxTime / max(_RipplePeriod, 0.05)) - rc * 5.0);
                float heatNow = 1.0 - smoothstep(0.35, 1.0, rc);   // 只看目前腳下（_Stamps[0]＝_Center），足跡不發光
                float gf = pow(smoothstep(0.35, 1.0, heatNow), 1.5) * (0.35 + 0.65 * _Pulse) * ripple * _GlowAmount;
                float glow = crack * gf;
                float halo = (0.5 * exp(-(e1 / 3.0) * (e1 / 3.0)) + 0.2 * exp(-(e2 / 2.0) * (e2 / 2.0))) * gf;   // 模擬裡的 GaussianBlur(2.2) 用離裂縫距離近似
                float3 G = _LavaColor.rgb * (glow * 0.75 + halo * 0.4) + (_HotColor.rgb - _LavaColor.rgb) * (glow * glow * 0.5);
                G *= _GlowGain;

                float fade = i.color.a;
                float A = (1.0 - (1.0 - da) * keep) * fade;
                float3 C = (dry * da * keep + G) * fade;
                return float4(C, A);
            }
            ENDCG
        }
    }
    Fallback Off
}
