// 墜神爪（芬里爾專武，武器表 BulletStyle=ClawWave，2026-12-22）的衝擊波本體：21 片「鯊魚鰭」沿垂直前進方向疊成有厚度的黑色半透明衝擊波。
// 由 Scripts/Weapon/ClawWaveShot.cs 每幀組網格：一片鰭＝一個四邊形（世界座標，蓋住那片鰭在畫面上的範圍），每頂點帶這片鰭的參數。
// 見 readme/BLOODLINE.md §5d〈墜神爪〉。
//
// 一片鰭＝豎在地上、沿前進方向 d 的一面薄片：鰭上一點 (s, y)，s∈[−1,0]（−1＝尾、0＝前緣根部）、y∈[0,1]（0＝地面、1＝鰭尖）
//   畫面位置＝F + a·s + (0, Hf·y)，a＝d × Lf。正面（d 接近垂直）時整片擠成一條豎線＝作者要的「正面變成豎直刀鋒」。
// 算法＝模擬的「切片法」（tools/art/bloodline_Feralborn/fx/claw_wave_static.py 的 profile／fin_layers）：模擬把一片鰭切成 NS=120 條直條（claw_wave_anim.py 的值）、
//   每條寬 w、各自用 over 疊上去 ⇒ 一個像素的不透明度＝1−Π(1−a_c)≈1−exp(−NS·∫a ds)，積分範圍＝「直條蓋得到這個像素」的那段 s。
//   斜向時那段很短（約 1.4 條）、正面時是整片 ⇒ 正面那條豎線會比較深，跟模擬一樣。
// ⚠ 專案是 Linear 色彩空間：模擬是在 sRGB 疊色，暗色半透明在 Linear 疊起來會淡很多（PROBLEMS E11）⇒ 不透明度改成 1−(1−a)^1.7 補回來。
// ⚠ 驗證：tools/art/bloodline_Feralborn/fx/port_claw.py 把這支逐行翻成 numpy 跟模擬並排比（濃度差 2% 內）。
// ⚠ 算式對應模擬，改一邊要一起改。
Shader "Custom/ClawWaveFin"
{
    Properties
    {
        _Fill ("顏色（sRGB）", Vector) = (0.10, 0.09, 0.11, 0)
        _Base ("底部濃度", Float) = 0.45
        _TopGain ("往上加濃", Float) = 1.0
        _TailAmp ("尾緣波動幅度", Float) = 0.13
        _TailWaves ("尾緣波數", Float) = 2.3
        _NS ("切片數（模擬 120）", Float) = 120
        _Cal ("濃度校正（對齊模擬）", Float) = 0.88
        _Gam ("Linear 補償指數", Float) = 1.7
        _RipGain ("內部波紋亮度倍率", Float) = 1.0
    }
    SubShader
    {
        Tags { "Queue"="Transparent+1" "RenderType"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" }
        Cull Off ZWrite Off Lighting Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            float4 _Fill;
            float _Base, _TopGain, _TailAmp, _TailWaves, _NS, _RipGain, _Cal, _Gam;
            // ── 每幀由程式設 ──
            float _T;      // 動畫時間（秒）
            float _Seed;
            float _Tint;   // 煙色濃度（模擬 0.045 × 收尾淡出）

            struct appdata { float4 vertex : POSITION; float4 fa : TEXCOORD0; float4 prm : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; float2 wp : TEXCOORD0; float4 fa : TEXCOORD1; float4 prm : TEXCOORD2; };

            v2f vert (appdata v)
            {
                v2f o; o.pos = UnityObjectToClipPos(v.vertex);
                o.wp = mul(unity_ObjectToWorld, v.vertex).xy; o.fa = v.fa; o.prm = v.prm; return o;
            }

            // 一片鰭在 (s, y) 的煙色濃度與內部波紋；j＝第幾片（0＝中間）
            void Profile(float s, float y, float j, out float A, out float rip)
            {
                A = 0; rip = 0;
                float ph = _Seed * 1.7 + j * 0.9;
                float sL = -1.0 + 0.93 * sqrt(saturate(1.0 - y * y)) + 0.07;                                   // 前緣：外凸大弧
                float tail = _TailAmp * sin(6.2831853 * (_TailWaves * y) + _T * 12.0 + ph) * (0.35 + 0.65 * (1.0 - y));
                float sT = -0.96 + tail;                                                                         // 尾緣：往下流的波浪
                if (s > sL || s < sT) return;
                float soft = saturate(min((sL - s) / 0.05, (s - sT) / 0.05));
                float sx = s + 1.0 - 0.07;
                float rr = sqrt(sx * sx / 0.8649 + y * y);                                                       // 1＝前緣、越小越內
                A = soft * _Tint * (1.0 - 0.6 * saturate(1.0 - rr)) * (_Base + _TopGain * y);                    // 上濃下淡（作者 2026-12-22）
                rip = saturate(sin(6.2831853 * (rr * 6.0 + _T * 3.0 + j * 0.13)) - 0.55) * 2.2 * saturate((1.0 - rr) * 4.0);
            }

            float4 frag (v2f i) : SV_Target
            {
                float2 F = i.fa.xy, a = i.fa.zw;
                float Hf = i.prm.x, hw = i.prm.y * 0.5, j = i.prm.w;
                float2 rel = i.wp - F;
                float lo, hi;
                if (abs(a.x) > 1e-4)
                {
                    float s0 = (rel.x - hw) / a.x, s1 = (rel.x + hw) / a.x;
                    lo = min(s0, s1); hi = max(s0, s1);
                }
                else
                {
                    if (abs(rel.x) > hw) discard;
                    lo = -1; hi = 0;
                }
                lo = max(lo, -1.0); hi = min(hi, 0.0);
                if (hi <= lo) discard;
                float len = hi - lo;
                int M = (len * _NS > 3.0) ? 8 : 1;
                float sumA = 0, sumR = 0;
                [loop] for (int k = 0; k < 8; k++)
                {
                    if (k >= M) break;
                    float s = lo + (k + 0.5) / M * len;
                    float y = (rel.y - a.y * s) / Hf;
                    if (y < 0.0 || y > 1.0) continue;
                    float A, r; Profile(s, y, j, A, r);
                    sumA += A; sumR += r;
                }
                float alpha = 1.0 - exp(-_Cal * _NS * len * sumA / M);                                            // _Cal：離散切片 vs 連續積分，port_claw.py 量過 0.88 最接近
                alpha = 1.0 - pow(saturate(1.0 - alpha), _Gam);                                                 // Linear 補償（E11）；顏色不是純黑，1.7 最接近模擬（port_claw.py）
                float3 rgb = GammaToLinearSpace(_Fill.rgb) * alpha;
                if (abs(j) < 0.5) rgb += GammaToLinearSpace(float3(0.85, 0.86, 0.90)) * saturate(sumR / M * 0.06) * 0.30 * 0.6 * _RipGain * (_Tint / 0.045);   // 模擬：中間那片的波紋 ×0.06 加色 ×0.30；Linear 加色較亮 ×0.6
                if (alpha < 0.002 && sumR <= 0.0) discard;
                return float4(rgb, alpha);
            }
            ENDCG
        }
    }
    Fallback Off
}
