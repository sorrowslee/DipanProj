// 連鎖劍氣（誅魔之刃，2026-12-07）—— 由 Scripts/Weapon/ChainBladeStrike.cs 掛在劍氣 quad 上（本體一個、殘影各一個，共用材質）。
// 見 readme/BLOODLINE.md §5d〈誅魔之刃〉、readme/RECIPE_DESCRIBE.md〈Chain〉。
//
// 作者規格：**純黑、中間一點暗紅**；作者同意「加極淡的暗紅外暈＋殘影」讓它在暗地圖上看得到。
// ① 主體＝劍氣貼圖（墨黑灰階＋一點暗紅＋alpha，ChatGPT 出圖、洋紅底去背）。顏色照貼圖，不另外上色。
// ② 刃尾（貼圖左側＝飛行方向的後面）煙化：細絮煙流往後流（-x）、domain warp 越往尾巴越大，再用煙霧密度圖從尾巴往前啃掉一點 ⇒ 像黑煙拖出來。
// ③ 外圍暗紅微光：8 點模糊 alpha 減掉本體（同 BloodlineGhost ③），**隨時間脈動**；量刻意很淡（作者：極淡）。
// ④ 墨色濃淡：厚重霧體讓黑色裡有一點炭灰流動，看得出在動。
// ⑤ _Alpha：本體淡出、殘影淡出都走這一個（程式每幀用 MaterialPropertyBlock 餵）。
//
// ⚠ premultiplied alpha（Blend One OneMinusSrcAlpha）；微光也要乘 _Alpha（BloodMist 同一個陷阱）。
// ⚠ Linear 色彩空間（PROBLEMS E11）：顏色放 Properties（自動 sRGB→線性）。
// ⚠ 改這裡的算式要連 TempImage/weapon_zhumo/tools/preview_blade.py 一起改，否則預覽會騙人。
Shader "Custom/ChainBlade"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}   // 不取樣，只為了讓 SpriteRenderer 正常送資料

        _BladeTex ("劍氣（程式自動帶入）", 2D) = "black" {}
        _SmokeA ("厚重霧體（灰階密度圖，程式自動帶入）", 2D) = "black" {}
        _SmokeB ("細絮煙流（灰階密度圖，程式自動帶入）", 2D) = "black" {}

        _Alpha ("整體不透明度（程式每幀餵）", Range(0, 1)) = 1
        _Seed ("亂數種子（程式每道劍氣換一個）", Float) = 0

        _GlowColor ("外圍微光（讓墨色在暗地板上讀得出輪廓）", Color) = (0.162, 0.004, 0.006, 1)   // sRGB (112,12,14)
        _GlowAmount ("外圍微光量（極淡）", Range(0, 3)) = 0.7
        _GlowRadius ("外圍微光半徑（uv）", Range(0, 0.08)) = 0.022
        _GlowPulse ("微光脈動幅度", Range(0, 1)) = 0.35
        _GlowPulseSpeed ("微光脈動速度", Float) = 7

        _TailWarp ("刃尾煙化擺動量", Range(0, 0.2)) = 0.05
        _TailEat ("刃尾被煙啃掉的量", Range(0, 1)) = 0.45
        _FlowSpeed ("煙往後流的速度", Float) = 0.9
        _Mottle ("墨色濃淡（炭灰流動）", Range(0, 1)) = 0.3
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" }
        Cull Off
        Lighting Off
        ZWrite Off
        Blend One OneMinusSrcAlpha   // premultiplied（見檔頭）

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };
            struct v2f     { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };

            sampler2D _BladeTex, _SmokeA, _SmokeB;
            float4 _GlowColor;   // float4 不是 fixed4（乘倍率時 fixed 會被夾住）
            float _Alpha, _Seed;
            float _GlowAmount, _GlowRadius, _GlowPulse, _GlowPulseSpeed;
            float _TailWarp, _TailEat, _FlowSpeed, _Mottle;

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            float bladeA(float2 uv)
            {
                float inside = step(0.0, uv.x) * step(uv.x, 1.0) * step(0.0, uv.y) * step(uv.y, 1.0);
                return tex2D(_BladeTex, saturate(uv)).a * inside;
            }

            float4 frag (v2f i) : SV_Target
            {
                if (_Alpha <= 0.001) return 0;
                float2 uv = i.uv;
                float t = _Time.y;

                // ── 刃尾遮罩：貼圖左側是飛行方向的後面 ──
                float tail = 1.0 - smoothstep(0.25, 0.75, uv.x);

                // ── 煙往後流（-x）的 domain warp，越往尾巴越大 ──
                float2 wuv = uv * float2(1.6, 1.0) + float2(_Seed * 0.31, _Seed * 0.17);
                float wx = tex2D(_SmokeB, wuv + float2(t * _FlowSpeed, 0.03 * t)).r;
                float wy = tex2D(_SmokeB, wuv + float2(0.41, 0.73) + float2(t * _FlowSpeed * 0.8, -0.02 * t)).r;
                float2 w = float2(wx, wy) - 0.5;
                float2 guv = uv + w * _TailWarp * 2.0 * (0.15 + tail);

                float4 s = tex2D(_BladeTex, saturate(guv));
                float inside = step(0.0, guv.x) * step(guv.x, 1.0) * step(0.0, guv.y) * step(guv.y, 1.0);
                float a = s.a * inside;

                // ── 刃尾被煙啃：密度圖當門檻，尾巴門檻高；**只啃半透明的煙絲**（s.a 低），實心的刃尖完整保留 ──
                //    （第一版整片啃，月牙上下兩條細長刃尖延伸到尾巴區、又細，被吃光——那是這把劍氣最帥的輪廓）
                float n = tex2D(_SmokeA, uv * float2(2.2, 1.4) + float2(t * _FlowSpeed * 0.6 + _Seed, _Seed * 0.5)).r;
                float eat = saturate((n - tail * _TailEat + 0.35) * 3.0);
                a *= lerp(1.0, eat, saturate(1.25 - s.a * 1.25));

                // ── 墨色濃淡：黑裡帶一點炭灰流動 ──
                float m = tex2D(_SmokeA, uv * 1.3 + float2(_Seed * 0.7 + t * 0.35, 0)).r;
                float3 col = s.rgb * lerp(1.0 - _Mottle, 1.0 + _Mottle, m);

                // ── 外圍暗紅微光：模糊 alpha（8 點）減掉本體，隨時間脈動 ──
                float r = _GlowRadius;
                float blur = 0.0;
                blur += bladeA(guv + float2( r, 0)); blur += bladeA(guv + float2(-r, 0));
                blur += bladeA(guv + float2(0,  r)); blur += bladeA(guv + float2(0, -r));
                blur += bladeA(guv + float2( r,  r) * 0.707); blur += bladeA(guv + float2(-r,  r) * 0.707);
                blur += bladeA(guv + float2( r, -r) * 0.707); blur += bladeA(guv + float2(-r, -r) * 0.707);
                blur *= 0.125;
                float pulse = 1.0 + _GlowPulse * sin(t * _GlowPulseSpeed + _Seed * 6.283);
                float glow = saturate(blur * 1.6 - a) * _GlowAmount * pulse * (1.0 - tail * 0.6);
                float ga = saturate(glow * 0.55);

                // premultiplied 合成：本體在上、微光在外
                float3 rgb = col * a + _GlowColor.rgb * ga * (1.0 - a);
                float outA = a + ga * (1.0 - a);
                return float4(rgb, outA) * _Alpha;
            }
            ENDCG
        }
    }
}
