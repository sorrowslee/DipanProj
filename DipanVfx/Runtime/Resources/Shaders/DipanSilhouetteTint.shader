// 剪影染色（2026-12-11，DipanVfx；血球縮回後角色身上的「殘紅」用，見 readme/DIPAN_VFX.md §4f）。
// 疊在目標角色上面的一張同 sprite：只取 alpha 當形狀，把底下的角色**乘上** _Color（強度＝_Color.a）。
// 效果＝角色顏色 × lerp(白, _Color, a)：角色變紅變暗、明暗細節都還在，不碰角色自己的材質與顏色。
// ⚠ 第一版是「平塗」（角色 ×(1−a) ＋ 填色 × a）：作者實機看是一層角色形狀的紅色薄膜，像血球變薄透出人形
//   ——平塗把角色的明暗抹平了。改乘色後就是「沾了血」而不是「一片膜」。
// 混合：乘色（Blend DstColor Zero；透明處輸出白＝不變）。_Color 由程式用 SetColor 給（Linear 專案會自動轉）。
Shader "Custom/DipanSilhouetteTint"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("填色（a＝強度）", Color) = (0.59, 0, 0.04, 0.65)
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
        Cull Off
        Lighting Off
        ZWrite Off
        Blend DstColor Zero

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            fixed4 _Color;

            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float a = tex2D(_MainTex, i.uv).a * _Color.a * i.color.a;
                return fixed4(lerp(float3(1, 1, 1), _Color.rgb, a), 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
