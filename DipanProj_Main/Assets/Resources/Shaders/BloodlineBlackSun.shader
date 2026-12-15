// 三足金烏的「黑日」（第三階神格特效：背後升起一顆黑色太陽到頭頂 → 金線逐筆描出三足金烏 → 停一秒 → 淡出）——
// 由 Scripts/Gacha/BloodlineBlackSun.cs 每幀擺一個方片、設材質參數。見 readme/BLOODLINE.md §5b〈`SunStyle`：黑日〉。
//
// 方片 uv0＝以太陽中心為原點、以太陽半徑 R 為單位的座標（x 右、y 上），範圍 ±_Quad。
//   ① 日冕（r>1）：往外指數衰減的金光，乘上幾個不同頻率、慢慢轉的角度正弦＝放射條紋。半加色（alpha＝強度×_CoronaAlpha）。
//   ② 黑盤（r<1）：不透明近黑，邊緣內側一點點金色（日蝕的邊緣亮）。
//   ③ 金環（r≈1）：細而亮的加色環。
//   ④ 三足金烏線稿：取樣 _LineTex（程式每幀更新的距離貼圖，R＝離「已經描出來的線」的距離／_LineDistMax，座標＝金烏線稿空間 ±1）；
//      核心＝實心金線、外圍＝高斯光暈，全加色；_Prog<0＝還沒開始描；_Flash 描完那一下變亮；_Tip 筆尖小亮點。
//
// ⚠ 算式對應 tools/art/bloodline_Nightcrowborn/fx/sim.py（作者看過 GIF）；改一邊要一起改。
// ⚠ 顏色一律用 sRGB 數值算（屬性用 Vector 不用 Color，免得 Unity 自動轉線性），最後才轉線性（同 BloodlineFoxTail／WingGhost）。
// ⚠ premultiplied alpha（Blend One OneMinusSrcAlpha）。
Shader "Custom/BloodlineBlackSun"
{
    Properties
    {
        _LineTex ("金烏線稿距離貼圖（程式自動帶入）", 2D) = "white" {}
        _Gold ("金（sRGB 0~1）", Vector) = (1.0, 0.78, 0.34, 0)
        _Gold2 ("日冕橙金（sRGB 0~1）", Vector) = (1.0, 0.62, 0.20, 0)
        _Disk ("黑盤（sRGB 0~1）", Vector) = (0.035, 0.025, 0.035, 0)
        _CoronaGain ("日冕強度", Range(0, 3)) = 1.0
        _CoronaAlpha ("日冕遮蔽（0＝純加色）", Range(0, 1)) = 0.55
        _CoronaFall ("日冕內圈衰減（× R）", Range(0.02, 1)) = 0.16
        _CoronaFall2 ("日冕外圈衰減（× R）", Range(0.05, 2)) = 0.45
        _RimGain ("金環亮度", Range(0, 4)) = 1.5
        _RimWidth ("金環寬（× R）", Range(0.002, 0.1)) = 0.022
        _LimbGain ("盤面邊緣內側金光", Range(0, 1)) = 0.22
        _LineGain ("金線核心亮度", Range(0, 4)) = 1.25
        _GlowGain ("金線光暈亮度", Range(0, 4)) = 1.4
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

            sampler2D _LineTex;
            float4 _Gold, _Gold2, _Disk;
            float _CoronaGain, _CoronaAlpha, _CoronaFall, _CoronaFall2, _RimGain, _RimWidth, _LimbGain, _LineGain, _GlowGain;
            // ── 每幀由程式設 ──
            float _Alpha;        // 整體淡入淡出
            float _SunTime;      // 日冕轉動的時間（程式用 deltaTime 累加：暫停會凍住）
            float _Quad;         // 方片半寬（× R），邊緣淡掉免得看到方框
            float _PixelR;       // 太陽半徑在螢幕上幾像素（抗鋸齒用）
            float _Prog;         // 描線進度 0~1（<0＝還沒開始；實際畫多少由 _LineTex 決定）
            float _Flash;        // 描完那一下的亮度加成
            float _Facing;       // 1＝金烏面向右、-1＝面向左
            float _CrowScale;    // 線稿空間 ±1 對應幾 R
            float _LineDistMax;  // _LineTex 的 G＝距離／這個（線稿空間）
            float _LineWidth;    // 金線核心全寬（× R）
            float _GlowWidth;    // 金線光暈半徑（× R）
            float4 _Tip;         // xy＝筆尖位置（× R，已含面向）、z＝亮度（0＝不畫）

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 p : TEXCOORD0; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.p = v.uv;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 p = i.p;
                float r = length(p) + 1e-5;
                float th = atan2(p.y, p.x);
                float o = r - 1.0;
                float t = _SunTime;

                // ① 日冕（模擬 sun_rgba 的 corona）
                float st = 0.55 + 0.25 * sin(7.0 * th + t * 0.6) + 0.15 * sin(13.0 * th - t * 0.9 + 1.3) + 0.10 * sin(23.0 * th + t * 1.4 + 2.1);
                st = clamp(st, 0.0, 1.2);
                float corona = o > 0.0 ? (exp(-o / _CoronaFall) * (0.55 + 0.45 * st) + 0.35 * exp(-o / _CoronaFall2) * st) : 0.0;
                corona = min(corona, 1.5) * _CoronaGain;
                corona *= saturate((_Quad - r) / (_Quad * 0.18));   // 方片邊緣前淡掉

                float3 rgb = _Gold2.rgb * corona;
                float a = saturate(corona * _CoronaAlpha);

                // ② 黑盤蓋上去（邊緣抗鋸齒約 1 像素）
                float aa = saturate((1.0 - r) * _PixelR * 0.8 + 0.5);
                float limb = r < 1.0 ? _LimbGain * pow(smoothstep(0.78, 1.0, r), 2.0) : 0.0;
                float3 dc = _Disk.rgb + _Gold.rgb * limb;
                rgb = rgb * (1.0 - aa) + dc * aa;
                a = a * (1.0 - aa) + aa;

                // ③ 金環（加色）
                rgb += _Gold.rgb * exp(-(o / _RimWidth) * (o / _RimWidth)) * _RimGain;

                // ④ 金烏線稿（加色）
                if (_Prog >= 0.0)
                {
                    float2 q = float2(p.x * _Facing, p.y) / _CrowScale;          // → 線稿空間 ±1
                    float2 uv = q * 0.5 + 0.5;
                    if (uv.x > 0.0 && uv.x < 1.0 && uv.y > 0.0 && uv.y < 1.0)
                    {
                        float d = tex2D(_LineTex, uv).r * _LineDistMax * _CrowScale;   // 離「已描出的線」多遠（× R）
                        float hw = _LineWidth * 0.5;
                        float core = saturate((hw - d) * _PixelR + 0.5);
                        float sg = _GlowWidth * 0.5;
                        // 模擬是「線的遮罩做高斯模糊」：峰值 ≈ 線寬 /(√(2π)·σ)
                        float glow = (_LineWidth / (2.5066 * sg)) * exp(-d * d / (2.0 * sg * sg));
                        float lb = 1.0 + _Flash;
                        rgb += (_Gold.rgb * core * _LineGain + _Gold2.rgb * glow * _GlowGain) * lb;
                    }
                    // 筆尖亮點
                    if (_Tip.z > 0.0)
                    {
                        float2 dt = (p - _Tip.xy) / 0.05;
                        rgb += float3(1.0, 0.95, 0.8) * exp(-dot(dt, dt)) * 1.6 * _Tip.z;
                    }
                }

                rgb *= _Alpha;
                a *= _Alpha;
                // sRGB → 線性（premultiplied：顏色部分轉、alpha 不動）
                rgb = GammaToLinearSpace(max(rgb, 0.0));
                return fixed4(rgb, a);
            }
            ENDCG
        }
    }
}
