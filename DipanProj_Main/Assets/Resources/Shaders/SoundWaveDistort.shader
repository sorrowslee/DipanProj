// 女妖之嚎的「空氣擾動」（2026-12-11，作者：像熱浪但更明顯、沒有明顯邊界，範圍外空氣就不動了；同日第二版：紋路變細、頻率加快——波數 3.2→7、速度 1.3→3、細亂流也加密）。
// GroundEffectTable RenderMode=SoundWave → SoundWaveDistortion 掛一張方形 sprite（直徑＝2×Radius）用這個 shader。
// 做法：GrabPass 抓已經畫好的畫面（地面、背景、排序在它之前的東西），依「從中心往外推的同心波＋一點角度方向的亂流」把取樣點推開，
//      擾動強度在中心附近與外緣都淡到 0（smoothstep），所以看不到圓的邊——只有圈內的空氣在扭。
//      波峰處再加一點點亮度與 RGB 錯位（三色各推不同距離），讓波比熱浪明顯。
// ⚠ 內建渲染管線才有 GrabPass（本專案是內建管線）。具名 GrabPass 一幀只抓一次，同畫面多個聲波共用。
Shader "Custom/SoundWaveDistort"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite (只用來給 UV)", 2D) = "white" {}
        _Strength ("擾動強度（畫面比例）", Float) = 0.008
        _Freq ("半徑內有幾道波", Float) = 7.0
        _Speed ("波往外跑的速度（每秒幾道）", Float) = 3.0
        _Turb ("亂流（角度方向的扭動）", Float) = 0.35
        _Shine ("波峰提亮", Float) = 0.06
        _Chroma ("RGB 錯位", Float) = 0.35
        _InnerFade ("中心淡入半徑（0~1）", Float) = 0.12
        _OuterFade ("開始淡出的半徑（0~1）", Float) = 0.55
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" }
        Cull Off
        ZWrite Off
        Lighting Off

        GrabPass { "_SoundWaveGrabTex" }

        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv     : TEXCOORD0;
                fixed4 color  : COLOR;
            };

            struct v2f
            {
                float4 pos     : SV_POSITION;
                float2 uv      : TEXCOORD0;
                float4 grabPos : TEXCOORD1;
                fixed4 color   : COLOR;
            };

            sampler2D _SoundWaveGrabTex;
            float _Strength, _Freq, _Speed, _Turb, _Shine, _Chroma, _InnerFade, _OuterFade;

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.grabPos = ComputeGrabScreenPos(o.pos);
                o.color = v.color;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float2 p = i.uv * 2.0 - 1.0;            // -1..1，圓心在中間
                float r = length(p);
                if (r >= 1.0) discard;                   // 圈外完全不畫（不是透明而已：連取樣都不做）
                float2 dir = r > 1e-4 ? p / r : float2(0, 1);
                float ang = atan2(p.y, p.x);
                float t = _Time.y;

                // 強度：中心淡入、外緣淡出到 0 ⇒ 看不到邊界
                float fall = smoothstep(0.0, _InnerFade, r) * (1.0 - smoothstep(_OuterFade, 1.0, r));
                fall *= i.color.a;                       // 出現／消失的淡入淡出（SoundWaveDistortion 餵）

                // 往外跑的同心波，相位帶一點角度方向的扭動，波前不是完美的圓
                float wobble = sin(ang * 5.0 + t * 1.7) * 0.5 + sin(ang * 3.0 - t * 1.1) * 0.5;
                float phase = (r * _Freq - t * _Speed + wobble * _Turb * 0.35) * 6.2831853;
                float wave = sin(phase);
                float crest = saturate(wave);            // 只有波峰
                // 次一層細亂流（熱浪感）
                float shimmer = sin(r * 40.0 - t * 8.0 + ang * 9.0) * sin(ang * 15.0 + t * 4.0);

                float2 offRadial = dir * (wave + shimmer * 0.25);
                float2 offTang = float2(-dir.y, dir.x) * shimmer * _Turb;
                float2 off = (offRadial + offTang) * _Strength * fall;

                // 取樣（RGB 各推不同距離＝輕微色散，波更明顯）
                float4 g = i.grabPos;
                float2 baseUv = g.xy / g.w;
                float cr = 1.0 + _Chroma, cb = 1.0 - _Chroma * 0.5;
                fixed4 col;
                col.r = tex2D(_SoundWaveGrabTex, baseUv + off * cr).r;
                col.g = tex2D(_SoundWaveGrabTex, baseUv + off).g;
                col.b = tex2D(_SoundWaveGrabTex, baseUv + off * cb).b;
                col.a = 1.0;
                col.rgb += crest * _Shine * fall;        // 波峰一點點提亮
                return col;
            }
            ENDCG
        }
    }
    Fallback Off
}
