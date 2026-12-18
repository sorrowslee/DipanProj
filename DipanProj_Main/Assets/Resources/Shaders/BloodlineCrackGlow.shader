// 旱魃三階特效「旱災」之三：身上裂縫脈動（2026-12-18）。元件 Scripts/Gacha/BloodlineDrought.cs；模擬 tools/art/bloodline_Jiangshi/fx/drought_sim.py（crack_mask）。
// 掛在玩家身上的子物件：每幀抄宿主的 sprite／flipX，用這個 shader 加色疊上去——只有「裂縫像素」會發光：
//   ① 亮橘熾熱（胸口十字、眼睛）：sRGB r>140、r−b>90、g>30、r≥g
//   ② 暗紅裂紋（肩膀、手臂）：sRGB 60<r≤140、r−g>40，**而且 2 格內有灰白皮膚**（亮度>105、彩度<45）——長袍的紅邊旁邊沒有皮膚，不會跟著亮
//   外圈再加一點光暈（2 格外的鄰居是裂縫就分一點光）。跟 _Pulse 心跳明暗；原本就很亮的像素少加一點（序列圖本身有胸口發光，避免過曝）。
// ⚠ 專案是 Linear、角色貼圖是 sRGB：取樣出來是線性值，判斷門檻前先轉回 sRGB。取樣一律 mip 0（tex2Dlod），角色縮小顯示時遮罩才不會變。
Shader "Custom/BloodlineCrackGlow"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _LavaColor ("岩漿光", Color) = (1, 0.471, 0.118, 1)
        _Gain ("亮度", Float) = 1.0
        _Pulse ("心跳（元件每幀餵）", Float) = 0.5
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
        Cull Off
        ZWrite Off
        Lighting Off
        Blend One One

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            fixed4 _LavaColor;
            float _Gain, _Pulse;

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            float4 S(float2 uv)
            {
                float4 c = tex2Dlod(_MainTex, float4(uv, 0, 0));
            #if !defined(UNITY_COLORSPACE_GAMMA)
                c.rgb = LinearToGammaSpace(c.rgb);
            #endif
                c.rgb *= 255.0;
                return c;
            }

            float IsSkin(float2 uv)
            {
                float4 c = S(uv);
                float lum = (c.r + c.g + c.b) / 3.0;
                float sat = max(c.r, max(c.g, c.b)) - min(c.r, min(c.g, c.b));
                return (c.a > 0.5 && lum > 105.0 && sat < 45.0) ? 1.0 : 0.0;
            }

            float CrackAt(float2 uv)
            {
                float4 c = S(uv);
                if (c.a <= 0.5) return 0.0;
                if (c.r > 140.0 && c.r - c.b > 90.0 && c.g > 30.0 && c.r >= c.g) return 1.0;
                if (!(c.r > 60.0 && c.r <= 140.0 && c.r - c.g > 40.0)) return 0.0;
                float2 t = _MainTex_TexelSize.xy;
                float s = 0.0;
                s += IsSkin(uv + float2( t.x, 0)); s += IsSkin(uv + float2(-t.x, 0));
                s += IsSkin(uv + float2(0,  t.y)); s += IsSkin(uv + float2(0, -t.y));
                s += IsSkin(uv + float2( t.x,  t.y)); s += IsSkin(uv + float2(-t.x,  t.y));
                s += IsSkin(uv + float2( t.x, -t.y)); s += IsSkin(uv + float2(-t.x, -t.y));
                s += IsSkin(uv + float2( 2 * t.x, 0)); s += IsSkin(uv + float2(-2 * t.x, 0));
                s += IsSkin(uv + float2(0,  2 * t.y)); s += IsSkin(uv + float2(0, -2 * t.y));
                return s > 0.0 ? 1.0 : 0.0;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float2 t = _MainTex_TexelSize.xy * 2.0;
                float core = CrackAt(i.uv);
                float halo = 0.0;
                halo += CrackAt(i.uv + float2( t.x, 0)); halo += CrackAt(i.uv + float2(-t.x, 0));
                halo += CrackAt(i.uv + float2(0,  t.y)); halo += CrackAt(i.uv + float2(0, -t.y));
                halo += CrackAt(i.uv + float2( t.x,  t.y) * 0.7071); halo += CrackAt(i.uv + float2(-t.x,  t.y) * 0.7071);
                halo += CrackAt(i.uv + float2( t.x, -t.y) * 0.7071); halo += CrackAt(i.uv + float2(-t.x, -t.y) * 0.7071);
                halo = max(halo / 8.0, core * 0.6);
                if (core + halo <= 0.0) discard;

                float4 c = S(i.uv);
                float baseL = max(c.r, max(c.g, c.b)) / 255.0 * c.a;   // rgb 已換成 0~255，alpha 仍是 0~1
                float bp = 0.15 + 0.85 * _Pulse;
                float k = (core * 0.45 + halo * 0.35) * bp * (1.0 - 0.7 * baseL) * _Gain * i.color.a;
                return float4(_LavaColor.rgb * k, 0.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
