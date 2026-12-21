// 血蓮花（2026-12-21，該隱專武「血花落」；說明見 readme/DIPAN_VFX.md §4g）。元件 DipanVfx/Runtime/BloodLotus/BloodLotusFx.cs。
// 半透明血紅虛影：預乘混合 One OneMinusSrcAlpha，
//   rgb＝圖集 rgb × a × _Gain（花瓣原色，大於 _Cover 的部分＝發光感）、alpha＝a × _Cover（只蓋掉底下 _Cover 這麼多，地板透一半上來）。
//   ＝ 模擬 blood_lotus_sim.py 的 ghost_composite：out＝底×(1−0.6a)＋花×a×0.82（外圍光暈另由加色光點畫）。
// a＝圖集 alpha × 頂點色 alpha（元件用頂點色做淡入淡出、被打掉的花瓣淡掉）。
// 不用 if 跳過透明像素（tex2D 放分支裡有些平台會編不過，見 §4f）。
Shader "Custom/DipanBloodLotus"
{
    Properties
    {
        [PerRendererData] _MainTex ("零件圖集", 2D) = "white" {}
        _Cover ("蓋住底下多少", Range(0, 1)) = 0.6
        _Gain ("花瓣亮度", Float) = 0.82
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
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float _Cover, _Gain;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv);
                float a = c.a * i.color.a;
                return float4(c.rgb * a * _Gain, a * _Cover);
            }
            ENDCG
        }
    }
}
