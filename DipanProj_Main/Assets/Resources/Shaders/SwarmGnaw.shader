// 噬界蟲潮（蟲皇專武，2026-12-31）：被蟲群咬住的怪身上的樣子。元件 Scripts/Weapon/SwarmTideField.cs。
// 疊在怪自己的圖上面、同一張圖同一個位置：一塊塊露出血肉、邊緣透橘光（_Corpse 0，只畫被啃的部分）；
// 死的時候（_Corpse 1）畫整隻、再一塊塊穿洞溶掉。雜訊用世界座標（相對腳底、除以身高），不受圖集與批次影響。
Shader "Custom/SwarmGnaw"
{
    Properties
    {
        _MainTex ("Sprite", 2D) = "white" {}
        [HideInInspector] _Eat ("", Float) = 0
        [HideInInspector] _Corpse ("", Float) = 0
        [HideInInspector] _Seed ("", Float) = 0
        [HideInInspector] _Body ("", Vector) = (0,0,1,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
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

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float4 wuv : TEXCOORD0; };

            sampler2D _MainTex;
            float _Eat, _Corpse, _Seed;
            float4 _Body;   // xy＝腳底、z＝身高

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.wuv = float4(mul(unity_ObjectToWorld, v.vertex).xy, v.uv);
                return o;
            }

            float Hash(float2 p) { p = frac(p * float2(0.1031, 0.1030)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x * 7.13); }
            float VNoise(float2 p)
            {
                float2 i = floor(p), f = p - i; f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), f.x), f.y);
            }

            float4 frag (v2f i) : SV_Target
            {
                float4 c = tex2D(_MainTex, i.wuv.zw);
                float2 q = (i.wuv.xy - _Body.xy) / _Body.z * 13.0 + _Seed * 37.0 + 50.0;
                float n = saturate((VNoise(q) * 0.62 + VNoise(q * 2.3 + 5.0) * 0.38 - 0.18) / 0.64);
                float w = _Eat * 1.25 - n;
                float flesh = smoothstep(0.0, 0.05, w), rim = smoothstep(-0.07, 0.0, w) * (1.0 - smoothstep(0.0, 0.09, w));
                float3 meat = float3(0.17, 0.012, 0.014) * (0.6 + 0.8 * VNoise(q * 4.0));
                float dark = 0.35 * saturate(_Eat);

                // 活著：只蓋上變暗與血肉。死了：整隻畫出來，後半段穿洞
                float3 rgb = lerp(c.rgb * (1.0 - dark) * _Corpse, meat, flesh);
                float a = lerp(lerp(dark, 1.0, _Corpse), 1.0, flesh);
                rgb += float3(1.0, 0.26, 0.03) * (rim * 0.6);
                float hole = smoothstep(0.0, 0.05, (_Eat - 0.52) * 2.3 - n) * _Corpse;
                return float4(rgb, a) * (c.a * (1.0 - hole));
            }
            ENDCG
        }
    }
}
