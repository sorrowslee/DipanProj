// 應龍三階特效「潭底龍影」（2026-12-28）。元件 Scripts/Gacha/BloodlineDragonPool.cs。
// 站定幾秒後腳下擴開一汪深潭：龍在水底繞圈游（身體有深有淺）→ 沉下去、巨大的龍頭正面浮上來睜開金眼 → 沉回去、又開始繞圈。
// 算式照模擬 tools/art/bloodline_Cloudborn/fx/pool_dragon_sim.py（作者 2026-12-28 看過 v2 定案；改這裡要連模擬一起改）。
// 座標：u＝往右、v＝**往下**，以潭的橫／縱半徑為 1（所以整個潭是單位圓，壓扁由 _Radius 處理）。
// 兩個 Pass：① 乘法（地板透過水＝紅吸最多、藍吸最少，加上潭邊濕一圈）② premultiplied（水色、龍、水面光、倒影）。
// 貼圖 dragon_body／dragon_head 的 RGB 已預乘 alpha；dragon_eyes／water_noise 是線性遮罩。產生器 bake_pool_tex.py。
Shader "Custom/BloodlineDragonPool"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite（只給 UV）", 2D) = "white" {}
        _BodyTex ("龍身（左右無縫）", 2D) = "black" {}
        _HeadTex ("龍頭（俯視、朝右）", 2D) = "black" {}
        _EyeTex ("金眼遮罩", 2D) = "black" {}
        _NoiseTex ("平鋪雜訊（R 中 G 細 B 粗）", 2D) = "gray" {}
        _DragonGain ("繞圈的龍亮度", Float) = 1.15
        _BigGain ("巨龍亮度", Float) = 1.05
        _EyeGain ("金眼亮度", Float) = 1.5
        _WaveGain ("水面波光", Float) = 1
        _ReflectAlpha ("角色倒影濃度", Float) = 0.30
    }

    CGINCLUDE
    #include "UnityCG.cginc"
    #define TEXL(t, uv, l) tex2Dlod(t, float4((uv).x, (uv).y, 0, l))

    struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
    struct v2f { float4 pos : SV_POSITION; float2 world : TEXCOORD0; };

    sampler2D _BodyTex, _HeadTex, _EyeTex, _NoiseTex, _HostTex;
    float _DragonGain, _BigGain, _EyeGain, _WaveGain, _ReflectAlpha;
    // 由 BloodlineDragonPool 每幀餵
    float4 _Center;     // xy＝潭中心（世界座標）
    float4 _Radius;     // x＝橫半徑、y＝縱半徑、z＝角色身高 H（世界單位）、w＝目前開多大 0~1
    float _FxTime;      // 潭開始出現後的秒數（自己累加，暫停凍住）
    float4 _Ring;       // x＝繞圈的龍 0~1、y＝頭的角度（弧度）
    float4 _Big;        // x＝巨龍 0~1、y＝大小、z＝清楚程度 0~1、w＝眼睛張開 0~1
    float4 _Pulse;      // x＝睜眼瞬間的閃光倍率、y＝水變深 0~1、z＝睜眼後幾秒（<0＝沒有）
    float4 _Drops[3];   // 水面零星漣漪：xy＝位置（u,v）、z＝經過秒數（<0＝沒有）
    float4 _HostUV;     // 倒影：u＝x＋y·世界x、v＝z＋w·世界y
    float4 _HostRect;   // 角色那張圖在貼圖裡的範圍（xy 最小、zw 最大）
    float4 _HostInfo;   // x＝鏡射線的世界 y、y＝1 有圖

    v2f vert (appdata v)
    {
        v2f o;
        o.pos = UnityObjectToClipPos(v.vertex);
        o.world = mul(unity_ObjectToWorld, v.vertex).xy;
        return o;
    }

    float3 Noise(float2 p) { return TEXL(_NoiseTex, p, 0).rgb; }

    // 離潭邊多遠（1＝潭半徑；正＝在水裡）。輪廓慢慢蠕動
    float EdgeDist(float2 q, float t)
    {
        float r = length(q);
        float2 c = r > 1e-5 ? q / r : float2(1, 0);
        float ang = atan2(q.y, q.x);
        float wob = 0.17 * (Noise(float2(c.x * 0.17 + 0.3 + t * 0.008, c.y * 0.17 + 0.6)).b - 0.5) * 2.0
                  + 0.055 * (Noise(float2(c.x * 0.17 + t * 0.014, c.y * 0.17 + 0.1)).r - 0.5) * 2.0
                  + 0.012 * sin(ang * 9.0 + t * 1.3) - 0.03;
        return _Radius.w * (1.0 + wob) - r;
    }

    float WaterDepth(float e)
    {
        return (1.0 - exp(-max(e, 0.0) * 4.2)) * lerp(0.35, 1.0, smoothstep(0.25, 0.85, _Radius.w));
    }

    float2 ToUV(float2 world) { float2 d = world - _Center.xy; return float2(d.x / _Radius.x, -d.y / _Radius.y); }
    ENDCG

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" }
        Cull Off
        ZWrite Off
        Lighting Off

        // ① 地板透過水：乘法
        Pass
        {
            Blend DstColor Zero
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragFloor
            #pragma target 3.0
            float4 fragFloor (v2f i) : SV_Target
            {
                float e = EdgeDist(ToUV(i.world), _FxTime);
                float ins = smoothstep(0.0, 0.022, e);
                float wet = smoothstep(-0.085, 0.0, e) * (1.0 - ins);
                float3 T = exp(-WaterDepth(e) * float3(7.6, 4.6, 3.2)) * 0.9;
                return float4(lerp(float3(1, 1, 1) * (1.0 - wet * 0.42), T, ins), 1);
            }
            ENDCG
        }

        // ② 水色＋龍＋水面＋倒影：premultiplied
        Pass
        {
            Blend One OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragWater
            #pragma target 3.0

            // 一圈漣漪對高度場的斜率（往外擴、慢慢平掉）；回傳要沿徑向乘的量
            float2 RingSlope(float2 q, float2 c, float age, float speed, float width, float amp, float life)
            {
                if (age < 0.0 || age > life) return 0;
                float2 d = q - c; float len = max(length(d), 1e-4);
                float x = (len - speed * age) / width;
                float g = exp(-x * x);
                float slope = g * (-2.0 * x * cos(x * 2.2) - 2.2 * sin(x * 2.2)) / width;
                return d / len * slope * amp * pow(saturate(1.0 - age / life), 1.5);
            }

            // 水面細波的高度（兩層雜訊對流）
            float WaveH(float2 q, float2 o, float t)
            {
                return (Noise(float2(q.x * 0.55 + o.x + t * 0.021, q.y * 0.55 + o.y - t * 0.013)).r
                      + Noise(float2(q.x * 0.70 - o.x - t * 0.024, q.y * 0.70 + o.y + t * 0.018)).g) * 0.42;
            }

            // 繞圈的龍：b＝從頭往後的弧度。身體半徑＝大圈＋往尾巴傳的蛇形擺動，尾段往內收
            static const float LEN = 7.7, R0 = 0.655, HW = 0.140;
            float BodyRad(float b, float t)
            {
                float tail = smoothstep(4.5, 7.7, b);
                return R0 - 0.012 * b - 0.30 * smoothstep(4.3, 7.7, b)
                     + (0.102 - 0.035 * tail) * sin(2.55 * b - t * 2.3) * (0.35 + 0.65 * saturate(b * 0.7));
            }
            float4 BodyLayer(float b, float r, float t, float lod, out float vis)
            {
                vis = 0;
                if (b >= LEN) return 0;
                float tp = b / LEN;
                float R = BodyRad(b, t);
                float sl = (BodyRad(b + 0.05, t) - BodyRad(b - 0.05, t)) / 0.1 / max(R, 0.2);
                float hw = HW * (1.0 - 0.84 * smoothstep(0.30, 1.0, tp));
                float y = (r - R) / sqrt(1.0 + sl * sl) / hw * 0.5 + 0.5;
                if (y <= 0.0 || y >= 1.0) return 0;
                float dv = saturate(0.58 + 0.52 * sin(b * 1.25 - t * 0.9 + 1.2));       // 有深有淺
                float2 uv = float2(-(R0 + 0.02) * b / (2.0 * HW / 86.0 * 144.0), 1.0 - y);
                float4 soft = TEXL(_BodyTex, uv, max(lod + 1.2, 3.0)), sharp = TEXL(_BodyTex, uv, lod);
                float4 q = lerp(soft, sharp, dv * (1.0 - smoothstep(0.50, 0.80, tp)));
                q *= (1.0 - smoothstep(0.88, 1.0, tp)) * smoothstep(0.0, 0.10, b);
                vis = dv;
                return q;
            }

            float4 HeadSample(sampler2D tex, float2 p, float lod)   // p＝圖的比例座標（原點左上）
            {
                if (any(p < 0.0) || any(p > 1.0)) return 0;
                return TEXL(tex, float2(p.x, 1.0 - p.y), lod);
            }

            float4 fragWater (v2f i) : SV_Target
            {
                float upp = fwidth(i.world.x) / _Radius.x * 1.46;      // 一個螢幕像素是多少單位（橫縱折衷），選 mip 用
                float t = _FxTime;
                float2 q = ToUV(i.world);
                float e = EdgeDist(q, t);
                float ins = smoothstep(0.0, 0.022, e);
                if (ins <= 0.0) return 0;

                // ── 水面斜率 ──
                float2 g = 0;
                float ft = fmod(t, 1.9);
                g += RingSlope(q, 0, ft, 0.42, 0.05, 0.55, 3.0) + RingSlope(q, 0, ft + 1.9, 0.42, 0.05, 0.55, 3.0);
                [unroll] for (int k = 0; k < 3; k++) g += RingSlope(q, _Drops[k].xy, _Drops[k].z, 0.34, 0.026, 0.55, 1.15);
                if (_Pulse.z >= 0.0)
                {
                    [unroll] for (int j = 0; j < 4; j++) g += RingSlope(q, float2(0, 0.05), _Pulse.z - j * 0.22, 0.95, 0.075, 1.7 - 0.25 * j, 1.6);
                }
                const float EPS = 0.006;
                float2 w = i.world / _Radius.xy; w.y = -w.y;            // 雜訊跟著世界走
                float h0 = WaveH(w, 0, t);
                g += float2(WaveH(w + float2(EPS, 0), 0, t) - h0, WaveH(w + float2(0, EPS), 0, t) - h0) / EPS;
                g /= 60.0;

                float dep = WaterDepth(e);
                float3 T = exp(-dep * float3(7.6, 4.6, 3.2));
                float3 col = float3(0.0035, 0.017, 0.047) * (1.0 - T) * (1.0 - 0.62 * smoothstep(0.15, 0.95, e)) * (1.0 - 0.35 * _Pulse.y);
                float a = 0.0;                                          // 龍擋掉多少地板
                float2 p = q + g * 0.10;                                // 折射
                float r = length(p), ang = atan2(p.y, p.x);
                float visEdge = smoothstep(0.05, 0.32, e), visRing = smoothstep(0.03, 0.20, e);

                // ── 繞圈的龍 ──
                if (_Ring.x > 0.01)
                {
                    float th = _Ring.y;
                    float b = (th - ang) / 6.2831853; b = (b - floor(b)) * 6.2831853;
                    float lodB = max(log2(max(128.0 / (2.0 * HW) * upp, 1e-3)) - 0.4, 0.0);
                    float v1, v0;
                    float4 far1 = BodyLayer(b + 6.2831853, r, t, lodB, v1);   // 裡圈（尾）
                    float4 near0 = BodyLayer(b, r, t, lodB, v0);              // 外圈
                    float4 d = near0 + far1 * (1.0 - near0.a);
                    float dv = v0 * near0.a + v1 * far1.a * (1.0 - near0.a);
                    // 頭：接在身體前端、朝游的方向
                    float hr = BodyRad(0.0, t), br = BodyRad(0.12, t);
                    float2 hp = hr * float2(cos(th), sin(th));
                    float2 dir = hp - br * float2(cos(th - 0.12), sin(th - 0.12));
                    float ta = atan2(dir.y, dir.x) + 0.14 + 0.05 * sin(t * 1.7);
                    float2 tx = float2(cos(ta), sin(ta)), rel = p - hp;
                    float2 hq = float2((dot(rel, tx) * 480.0 + 92.0) / 384.0, ((-rel.x * tx.y + rel.y * tx.x) * 480.0 + 128.0) / 256.0);
                    float lodH = max(log2(max(960.0 * upp, 1e-3)) - 0.4, 0.0);
                    float4 hd = HeadSample(_HeadTex, hq, lodH);
                    d = hd + d * (1.0 - hd.a);
                    dv = lerp(dv, 1.0, hd.a);
                    float gn = Noise(float2(w.x * 0.9 + t * 0.05, w.y * 0.9)).g;
                    float glint = 0.75 + 0.6 * (gn > 0.5 ? gn : 0.0);
                    float am = visRing * _Ring.x * (0.20 + 0.76 * dv);
                    float cover = d.a * am * 0.85;
                    col = col * (1.0 - cover) + d.rgb * float3(0.34, 0.64, 0.95) * (am * glint * _DragonGain);
                    a = cover;
                    col += HeadSample(_EyeTex, hq, max(lodH - 1.0, 0.0)).r * visRing * _Ring.x * float3(1.0, 0.62, 0.12) * 0.55;
                }

                // ── 巨龍正面浮上來（鼻子朝下＝朝鏡頭）──
                if (_Big.x > 0.01)
                {
                    const float2 EYE = float2(0.6436, 0.4996);          // 兩眼中點（圖的比例座標）
                    const float EYEHALF = 0.0997;                       // 兩眼到中點（× 圖高）
                    float Lh = 2.95 * _Big.y;                           // 整張頭圖有多長
                    float2 bq = float2((p.y - 0.30) / Lh + EYE.x, -p.x / Lh * 1.5 + EYE.y);
                    float lodG = max(log2(max(768.0 / Lh * upp, 1e-3)) - 0.4, 0.0);
                    float4 d = lerp(HeadSample(_HeadTex, bq, max(lodG, 3.6)), HeadSample(_HeadTex, bq, lodG), _Big.z);
                    float em = HeadSample(_EyeTex, bq, 0).r;
                    float am = visEdge * _Big.x * (0.34 + 0.42 * _Big.z);
                    float cover = d.a * am;
                    col = col * (1.0 - cover) + d.rgb * (1.0 - em * 0.95) * float3(0.22, 0.52, 0.90) * (am * _BigGain);
                    a = 1.0 - (1.0 - a) * (1.0 - cover);
                    col += em * _Big.w * visEdge * float3(1.0, 0.60, 0.10) * (_EyeGain * _Pulse.x);
                    float ex = EYEHALF * Lh / 1.5;
                    float2 d1 = q - float2(ex, 0.30), d2 = q - float2(-ex, 0.30);
                    float s1 = dot(d1, d1), s2 = dot(d2, d2);
                    float halo = (exp(-s1 / 0.012) + exp(-s2 / 0.012)) * 0.55 + (exp(-s1 / 0.07) + exp(-s2 / 0.07)) * 0.16;
                    col += halo * _Big.w * _Pulse.x * float3(1.0, 0.55, 0.12);
                }

                // ── 水面：光網、反光、潭邊亮線 ──
                float c1 = 1.0 - abs(2.0 * Noise(float2(w.x * 0.95 + t * 0.03 + g.x * 0.02, w.y * 0.95 + t * 0.022)).r - 1.0);
                float c2 = 1.0 - abs(2.0 * Noise(float2(w.x * 1.1 - t * 0.026 + 0.4, w.y * 1.1 + t * 0.031 + 0.2)).r - 1.0);
                float sh = (e - 0.10) / 0.13;
                col += pow(saturate(c1 * c2), 5.0) * (0.10 + 0.50 * exp(-sh * sh)) * 0.62 * _WaveGain * float3(0.20, 0.46, 0.58);
                float lit = clamp(-(g.y * 1.1 + g.x * 0.5) - 0.10, 0.0, 1.2);
                col += pow(lit, 1.4) * 0.36 * _WaveGain * float3(0.42, 0.66, 0.85);
                col *= 1.0 - saturate(g.y + g.x * 0.4) * 0.16;
                float2 c = normalize(q + 1e-5);
                float rm = (e - 0.018) / 0.011;
                float rim = exp(-rm * rm) * (0.35 + 0.9 * Noise(float2(c.x * 0.5 + t * 0.02, c.y * 0.5)).r);
                col += rim * (0.60 + 0.40 * clamp(-q.y, -1.0, 1.0)) * 0.42 * float3(0.34, 0.58, 0.70);

                // ── 角色倒影（跟著水波晃；巨龍出現時幾乎看不到）──
                if (_HostInfo.y > 0.5 && i.world.y < _HostInfo.x)
                {
                    float2 m = float2(i.world.x + g.x * 0.112 * _Radius.z, 2.0 * _HostInfo.x - i.world.y + g.y * 0.061 * _Radius.z);
                    float2 huv = float2(_HostUV.x + _HostUV.y * m.x, _HostUV.z + _HostUV.w * m.y);
                    if (all(huv > _HostRect.xy) && all(huv < _HostRect.zw))
                    {
                        float4 hc = TEXL(_HostTex, huv, 0);
                        float ka = hc.a * visEdge * _ReflectAlpha * (1.0 - 0.75 * _Big.x) * exp(-max(_Center.y - i.world.y, 0.0) / (0.357 * _Radius.z));
                        col = col * (1.0 - ka) + hc.rgb * ka * float3(0.6, 0.85, 1.0);
                        a = 1.0 - (1.0 - a) * (1.0 - ka);
                    }
                }
                return float4(col * ins, a * ins);
            }
            ENDCG
        }
    }
}
