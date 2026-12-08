// 路西法的「六翼虛影」（第三階神格特效：六片翅膀虛影浮現 → 沿各自方向刺出放大 → 從翼尖往根崩解成黑白羽毛飄落）——
// 由 Scripts/Gacha/BloodlineWingGhost.cs 每幀建網格。見 readme/BLOODLINE.md §5b〈`WingStyle`：六翼虛影〉。
//
// 同一支 shader 畫兩種東西（uv2.y 分辨）：
//   ① 翅膀虛影（uv2.y＝0）：一片一個方片，貼 GPT 畫的單翼圖（_BlackTex／_WhiteTex，uv2.x 0＝黑 1＝白）。
//        uv0＝貼圖 uv（方片比貼圖大一圈，多出來的給輪廓光；超出 0~1 的地方貼圖是透明）
//        uv1＝(崩解前緣 d：1＝完整、往 0 走＝從翼尖往根碎掉, 浮現進度 0→1)
//        uv3＝(根點 x, 根點 y, 尖點 x, 尖點 y)：貼圖像素座標（v 往上），算「沿根→尖」的進度 u 用
//        color.rg＝輪廓光半徑（uv 單位，x／y 各一）
//      黑翼＝半透明黑＋輪廓外圍一圈紫光；白翼＝半透明白＋白金光暈（光只在輪廓外，不墊在本體底下——墊在底下黑翼會整片變紫）。
//   ② 羽毛（uv2.y＝1）：一片一個方片，羽毛形狀在這裡算（微彎細長、根部 13% 只有羽軸、尾端收尖、右半邊亮面、兩三道羽枝裂口）。
//        uv0＝羽毛本地座標（羽毛長＝1，y −0.5（根）～+0.5（尖）），寬度倍率與翻面都已在頂點做掉
//        color.a＝透明度；黑羽外圍一圈柔和紫光暈（黑羽本體跟暗地板同色，沒有光暈會只剩羽軸一條線＝像針葉）
//
// ⚠ 算式對應 tools/art/bloodline_Angelborn/fx/sim_wings.py（作者看過 GIF 定稿）＋ port_check.py（本檔逐行翻成 numpy）；改一邊要一起改。
// ⚠ 羽毛顏色用 sRGB 數值算、最後才轉線性（同 BloodlineFoxTail）；虛影直接用貼圖的線性色。
// ⚠ premultiplied alpha（Blend One OneMinusSrcAlpha）。
Shader "Custom/BloodlineWingGhost"
{
    Properties
    {
        _BlackTex ("黑翼（程式自動帶入）", 2D) = "black" {}
        _WhiteTex ("白翼（程式自動帶入）", 2D) = "black" {}
        _GhostAlphaB ("黑翼虛影不透明度", Range(0, 1)) = 0.62
        _GhostAlphaW ("白翼虛影不透明度", Range(0, 1)) = 0.50
        _GlowB ("黑翼輪廓光", Color) = (0.305, 0.061, 0.831, 1)     // sRGB (150,70,235)
        _GlowW ("白翼光暈", Color) = (1.0, 0.807, 0.485, 1)          // sRGB (255,232,185)
        _GlowStrB ("黑翼輪廓光強度", Range(0, 2)) = 0.85
        _GlowStrW ("白翼光暈強度", Range(0, 2)) = 0.55

        _FBFill ("黑羽：本體", Color) = (0.080, 0.058, 0.069, 1)    // sRGB (80,68,74)
        _FBLit ("黑羽：亮面", Color) = (0.150, 0.112, 0.133, 1)     // sRGB (108,94,102)
        _FBEdge ("黑羽：外框", Color) = (0.016, 0.012, 0.016, 1)    // sRGB (34,28,34)
        _FBShaft ("黑羽：羽軸", Color) = (0.202, 0.141, 0.246, 1)   // sRGB (124,104,136)
        _FBSplit ("黑羽：裂口", Color) = (0.042, 0.030, 0.039, 1)   // sRGB (58,48,56)
        _FBHalo ("黑羽：紫光暈", Color) = (0.305, 0.080, 0.831, 1)  // sRGB (150,80,235)
        _FBHaloA ("黑羽：紫光暈濃度", Range(0, 1)) = 0.60
        _FWFill ("白羽：本體", Color) = (0.871, 0.823, 0.745, 1)    // sRGB (240,234,224)
        _FWEdge ("白羽：外框", Color) = (0.491, 0.413, 0.314, 1)    // sRGB (186,172,152)
        _FWShaft ("白羽：羽軸", Color) = (0.578, 0.479, 0.342, 1)   // sRGB (200,184,158)
        _FWSplit ("白羽：裂口", Color) = (0.644, 0.578, 0.491, 1)   // sRGB (210,200,186)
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

            sampler2D _BlackTex, _WhiteTex;
            float4 _BlackTex_TexelSize, _WhiteTex_TexelSize;
            float _GhostAlphaB, _GhostAlphaW, _GlowStrB, _GlowStrW, _FBHaloA;
            float4 _GlowB, _GlowW;
            float4 _FBFill, _FBLit, _FBEdge, _FBShaft, _FBSplit, _FBHalo;
            float4 _FWFill, _FWEdge, _FWShaft, _FWSplit;

            struct appdata
            {
                float4 vertex : POSITION;
                float4 color  : COLOR;
                float2 uv0    : TEXCOORD0;
                float2 uv1    : TEXCOORD1;
                float2 uv2    : TEXCOORD2;
                float4 uv3    : TEXCOORD3;
            };
            struct v2f
            {
                float4 pos   : SV_POSITION;
                float4 color : COLOR;
                float2 uv0   : TEXCOORD0;
                float2 uv1   : TEXCOORD1;
                float2 uv2   : TEXCOORD2;
                float4 uv3   : TEXCOORD3;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.uv0 = v.uv0; o.uv1 = v.uv1; o.uv2 = v.uv2; o.uv3 = v.uv3;
                return o;
            }

            float3 G(float4 c)
            {
            #ifdef UNITY_COLORSPACE_GAMMA
                return c.rgb;
            #else
                return LinearToGammaSpace(c.rgb);
            #endif
            }
            float3 ToOut(float3 c)
            {
            #ifdef UNITY_COLORSPACE_GAMMA
                return c;
            #else
                return GammaToLinearSpace(c);
            #endif
            }

            float hash2(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            // 2D value noise（格子 1 單位；崩解的碎裂帶用，格子＝貼圖 6 像素，同模擬）
            float vnoise2(float2 p)
            {
                float2 i = floor(p), f = p - i;
                float2 u = f * f * (3 - 2 * f);
                return lerp(lerp(hash2(i), hash2(i + float2(1, 0)), u.x), lerp(hash2(i + float2(0, 1)), hash2(i + float2(1, 1)), u.x), u.y);
            }

            // ───────────── 翅膀虛影 ─────────────
            // 某一點（貼圖 uv）在崩解後還剩多少 alpha
            float WingAlpha(float2 uv, bool white, float d, float4 rt, float2 size)
            {
                if (uv.x < 0 || uv.x > 1 || uv.y < 0 || uv.y > 1) return 0;
                float a = white ? tex2Dlod(_WhiteTex, float4(uv, 0, 0)).a : tex2Dlod(_BlackTex, float4(uv, 0, 0)).a;
                if (d < 0.999)
                {
                    float2 px = uv * size;
                    float2 ax = rt.zw - rt.xy;
                    float u = dot(px - rt.xy, ax) / dot(ax, ax);
                    if (u >= d + 0.16 * (vnoise2(px / 6.0) - 0.5)) a = 0;
                }
                return a;
            }

            float4 FragWing(v2f i)
            {
                bool white = i.uv2.x > 0.5;
                float2 uv = i.uv0;
                float d = i.uv1.x, appear = i.uv1.y;
                float4 rt = i.uv3;
                float2 size = white ? _WhiteTex_TexelSize.zw : _BlackTex_TexelSize.zw;
                float2 R = i.color.rg;

                float inb = (uv.x >= 0 && uv.x <= 1 && uv.y >= 0 && uv.y <= 1) ? 1 : 0;
                float4 tex = white ? tex2Dlod(_WhiteTex, float4(saturate(uv), 0, 0)) : tex2Dlod(_BlackTex, float4(saturate(uv), 0, 0));
                float a = WingAlpha(uv, white, d, rt, size) * inb;

                // 崩解前緣附近泛光色（黑翼泛紫、白翼泛金）
                float3 gc = white ? _GlowW.rgb : _GlowB.rgb;
                float3 rgb = tex.rgb;
                if (d < 0.999 && a > 0)
                {
                    float2 px = uv * size; float2 ax = rt.zw - rt.xy;
                    float u = dot(px - rt.xy, ax) / dot(ax, ax);
                    float nearF = saturate(1 - abs(u - d) / 0.12);
                    rgb = lerp(rgb, gc, 0.6 * nearF);
                }
                float ka = a * appear * (white ? _GhostAlphaW : _GhostAlphaB);

                // 輪廓光：周圍兩圈取樣（≈ 模擬的「alpha 擴張＋模糊」），只留在輪廓外圍
                float s = 0;
                [unroll] for (int k = 0; k < 12; k++)
                {
                    float an = k * 0.5235988;
                    float2 o = float2(cos(an), sin(an));
                    s += WingAlpha(uv + o * R, white, d, rt, size) * 0.5 / 12;
                    s += WingAlpha(uv + o * R * 0.5, white, d, rt, size) * 0.5 / 12;
                }
                float g = saturate(s * 1.6) * appear * (white ? _GlowStrW : _GlowStrB) * (1 - a * appear);
                g = saturate(g);
                float3 col = rgb * ka + gc * g * (1 - ka);
                float A = ka + g * (1 - ka);
                return float4(col, A);
            }

            // ───────────── 羽毛 ─────────────
            float CX(float ys) { return 0.05 * sin(3.14159265 * ys); }
            float Prof(float ys) { return sin(3.14159265 * pow(saturate((ys - 0.13) / 0.87), 0.6)) * (1 - 0.35 * ys); }
            // 到羽片左右邊界的水平距離（正＝在裡面）；ys 超出羽片範圍時回負值
            float VaneDist(float2 p)
            {
                float ys = p.y + 0.5;
                if (ys < 0.13 || ys > 1) return -1;
                float cx = CX(ys), pr = Prof(ys);
                return min(p.x - (cx - 0.13 * pr), (cx + 0.19 * pr) - p.x);
            }
            float SegDist(float2 p, float2 a, float2 b)
            {
                float2 pa = p - a, ba = b - a;
                float h = saturate(dot(pa, ba) / dot(ba, ba));
                return length(pa - ba * h);
            }

            float4 FragFeather(v2f i, float fw)
            {
                bool white = i.uv2.x > 0.5;
                float2 p = i.uv0;
                float alpha = i.color.a;
                float vd = VaneDist(p);

                // 黑羽的紫光暈：比羽片大一圈（x×1.1、y×1.04）、柔和衰減。
                // ⚠ 模擬是「整層模糊 3px」，光暈會被攤開、峰值只剩一半左右；這裡貼著邊緣算，所以範圍拉寬、乘 0.5，
                //   不然會變成一圈亮紫描邊（第一版遊戲版驗證時就是這樣）。再加上 Linear 色彩空間疊色比 sRGB 亮（PROBLEMS E11），最後定 ×0.3。
                float halo = 0;
                if (!white)
                {
                    float hd = VaneDist(p / float2(1.1, 1.04));
                    halo = _FBHaloA * 0.3 * smoothstep(-0.14, 0.06, hd);
                }

                float3 col = 0; float a = 0;
                if (vd > 0)
                {
                    float ys = p.y + 0.5;
                    float3 fill = white ? G(_FWFill) : G(_FBFill);
                    if (!white && p.x > CX(ys) + 0.02) fill = G(_FBLit);                     // 右半邊亮面（只有黑羽）
                    // 兩三道羽枝裂口
                    float sd = min(min(SegDist(p, float2(0.05, -0.08), float2(0.22, 0.02)), SegDist(p, float2(0.05, 0.12), float2(0.22, 0.22))),
                                   SegDist(p, float2(0.04, 0.05), float2(-0.08, 0.13)));
                    if (sd < fw * 0.8) fill = white ? G(_FWSplit) : G(_FBSplit);
                    if (vd < fw * 1.0) fill = white ? G(_FWEdge) : G(_FBEdge);              // 外框
                    col = fill; a = 1;
                }
                // 羽軸：(0,−0.5)→(0.05,0)→(0,0.42)
                float shd = min(SegDist(p, float2(0, -0.5), float2(0.05, 0)), SegDist(p, float2(0.05, 0), float2(0, 0.42)));
                if (shd < fw * 0.65) { col = white ? G(_FWShaft) : G(_FBShaft); a = 1; }

                // 羽毛疊在自己的光暈上（premultiplied over）
                float3 hc = G(_FBHalo);
                float ka = a * alpha, ha = halo * alpha;
                float3 outc = ToOut(col) * ka + ToOut(hc) * ha * (1 - ka);
                float A = ka + ha * (1 - ka);
                if (A <= 0.001) discard;
                return float4(outc, A);
            }

            float4 frag(v2f i) : SV_Target
            {
                // ⚠ 微分一律在分支之前算好（同 BloodlineFoxTail）
                float fw = max(fwidth(i.uv0.x), 1e-4);
                if (i.uv2.y > 0.5) return FragFeather(i, fw);
                return FragWing(i);
            }
            ENDCG
        }
    }
}
