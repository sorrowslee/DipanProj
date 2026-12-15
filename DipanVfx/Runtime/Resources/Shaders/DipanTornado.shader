// 龍捲風（2026-12-14 夜鴉風暴，DipanVfx；說明見 readme/DIPAN_VFX.md §4e〈龍捲風〉）。alpha 混合（會蓋住地板，暗色風）。
// _Mode＝0：漏斗。SpiritTornado 由下往上鋪一疊橫條：uv.x＝0~1 左緣到右緣，uv.y＝0~1 地面到頂端。
//   把橫向當成圓柱的正面投影（x＝sin φ），風帶噪聲沿 φ 方向捲動（_Side＝+1 正面、−1 背面反方向）、同時往上捲。
//   兩側邊緣（圓柱轉到側面處）風帶擠在一起、顏色偏亮（_Color2）＝輪廓，暗地板上看得出形狀。
// _Mode＝1：底部揚塵。網格是單位圓（uv＝−1~1，程式再壓扁成橢圓），極座標噪聲繞中心轉、內圈淡、外圈淡出。
Shader "Custom/DipanTornado"
{
    Properties
    {
        _NoiseTex ("噪聲（程式自動指定）", 2D) = "gray" {}
        _Color ("暗色", Color) = (0.07, 0.055, 0.1, 1)
        _Color2 ("風帶亮色／外緣", Color) = (0.42, 0.36, 0.55, 1)
        _Alpha ("不透明度", Range(0, 1)) = 0.8
        _Spin ("旋轉速度", Float) = 1.4
        _Rise ("上捲速度", Float) = 0.55
        _Side ("正面 1／背面 -1", Float) = 1
        _Mode ("0=漏斗 1=揚塵", Float) = 0
        _Fade ("整體淡入淡出", Range(0, 1)) = 1
        _Seed ("亂數種子", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _NoiseTex;
            float4 _Color, _Color2;
            float _Alpha, _Spin, _Rise, _Side, _Mode, _Fade, _Seed;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv     : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv  : TEXCOORD0;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            float4 funnel(float2 uv)
            {
                float t = _Time.y + _Seed;
                float x = uv.x * 2.0 - 1.0;                 // −1~1 橫向
                float ax = abs(x);
                float phi = asin(clamp(x, -1.0, 1.0)) / 3.14159265 + 0.5;   // 圓柱上的角度（0~1，正面投影）
                float v = uv.y;

                // 風帶：沿 φ 捲動（越上面越快）＋往上捲，兩層噪聲拉成斜長條
                float swirl = t * _Spin * _Side * (0.7 + 0.6 * v);
                float2 p1 = float2(phi * 1.6 + swirl + v * 0.9, v * 1.4 - t * _Rise);
                float2 p2 = float2(phi * 3.1 - swirl * 1.3 + v * 1.7 + 0.37, v * 2.6 - t * _Rise * 1.5);
                float n1 = tex2D(_NoiseTex, p1).r;
                float n2 = tex2D(_NoiseTex, p2).g;
                float n = n1 * 0.62 + n2 * 0.38;
                float streak = smoothstep(0.48, 0.78, n);
                // 斜向螺旋風帶（主要的「在轉」感）：沿 φ 與高度的斜紋，被噪聲扭曲、濃淡不一
                float side = 1.0 - smoothstep(0.86, 1.0, ax);
                float band = sin((phi + swirl * 0.5 + v * 1.1) * 6.2831853 * 2.0 + n * 3.0);
                float streak2 = smoothstep(0.35, 0.95, band) * (0.45 + 0.55 * n2) * side;
                streak = max(streak, streak2 * 0.9);

                // 外緣輪廓：圓柱轉到側面處風帶擠在一起（亮），中間較暗
                float rim = smoothstep(0.55, 0.97, ax);
                float3 col = lerp(_Color.rgb, _Color2.rgb, saturate(streak * 0.75 + rim * 0.45));

                // 透明度：兩側柔邊、底端（貼地）與頂端淡出、風帶處較濃、中間有破洞
                float bottom = smoothstep(0.0, 0.07, v);
                float top = 1.0 - smoothstep(0.84, 1.0, v);
                float body = 0.5 + 0.5 * smoothstep(0.3, 0.7, n) + rim * 0.25 + streak2 * 0.25;
                // 頂端邊緣用噪聲吃掉，不要一條直線
                float ragged = smoothstep(0.0, 0.25, (1.0 - v) * 3.0 + (n2 - 0.5));
                float a = _Alpha * side * bottom * top * body * ragged;
                return float4(col, saturate(a) * _Fade);
            }

            float4 dust(float2 uv)
            {
                float t = _Time.y + _Seed;
                float r = length(uv);
                if (r > 1.0) return 0;
                float ang = atan2(uv.y, uv.x) / 6.2831853 + 0.5;
                float2 p1 = float2(ang * 3.0 + t * _Spin * 0.9 + r * 0.8, r * 1.6 - t * 0.4);
                float2 p2 = float2(ang * 6.0 + t * _Spin * 1.4, r * 3.2 + 0.31);
                float n = tex2D(_NoiseTex, p1).r * 0.6 + tex2D(_NoiseTex, p2).g * 0.4;
                float ring = smoothstep(0.1, 0.45, r) * (1.0 - smoothstep(0.6, 1.0, r));
                float a = _Alpha * ring * smoothstep(0.35, 0.7, n) * 0.85;
                float3 col = lerp(_Color.rgb, _Color2.rgb, smoothstep(0.5, 0.8, n) * 0.6);
                return float4(col, saturate(a) * _Fade);
            }

            float4 frag(v2f i) : SV_Target
            {
                return _Mode > 0.5 ? dust(i.uv) : funnel(i.uv);
            }
            ENDCG
        }
    }
    Fallback Off
}
