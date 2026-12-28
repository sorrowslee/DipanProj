// 雨雲共用（2026-12-28，應龍專武「應龍淚」；說明見 readme/DIPAN_VFX.md §4i）：參數、雜訊、每一滴雨落在哪。
// 座標：p＝(世界座標−雨區中心)/_Center.z，y 朝上，長度單位＝一個角色身高（RainCloudFx.Unit）。
// 雨滴的格子跟著「世界 x」走，所以雲追著敵人移動時，已經落下的雨不會跟著平移。
#ifndef DIPAN_RAIN_COMMON
#define DIPAN_RAIN_COMMON
#include "UnityCG.cginc"
#define TEXL(t, uv, l) tex2Dlod(t, float4((uv).x, (uv).y, 0, l))

sampler2D _CloudTex, _RainNoise;
float4 _Center;     // xy＝雨區中心（世界座標）、z＝長度單位
float4 _Area;       // x＝橫半徑、y＝縱半徑、z＝雲離地、w＝雲半寬
float4 _Cloud;      // x＝聚攏 0~1、y＝散去 0~1、z＝雲的縱向尺度、w＝雲裡的冷光
float4 _Rain;       // x＝雨量 0~1、z＝開始秒、w＝結束秒（之後不再生新的雨滴）
float4 _Pool;       // x＝積水 0~1、y＝雲影 0~1
float4 _Look;       // 雨勢：x＝密度、y＝亮度、z＝粗細、w＝水幕與水霧
float4 _Burst;      // 打中敵人的水花：xy＝位置（世界）、z＝經過秒、w＝大小
float _FxTime;      // 施放後的秒數（自己累加，暫停凍住）

struct RainAppdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
struct RainV2f { float4 pos : SV_POSITION; float2 world : TEXCOORD0; };

RainV2f RainVert(RainAppdata v)
{
    RainV2f o;
    o.pos = UnityObjectToClipPos(v.vertex);
    o.world = mul(unity_ObjectToWorld, v.vertex).xy;
    return o;
}

#define LAYERS 30
static const float CW = 0.150;      // 一格多寬（一格同時最多一滴）
static const float SL = 0.20;       // 雨的斜度（每落下 1、往右 0.2）
static const float CYC = 0.40;      // 一滴的週期（秒）
static const float FALL = 0.52;     // 週期裡有多少在落下（其餘＝濺開）

// 貼圖照一般圖（sRGB）匯入，因為地圖編輯器是直接讀 png、沒有匯入設定可選；硬體會多轉一次，這裡轉回來。
float3 Noise(float2 p)
{
    float3 c = TEXL(_RainNoise, p, 0).rgb;
#ifndef UNITY_COLORSPACE_GAMMA
    c = max(1.055 * pow(max(c, 0.0), 0.416666667) - 0.055, 0.0);
#endif
    return c;
}

float3 Hash(float3 p)
{
    p = frac(p * float3(0.1031, 0.1030, 0.0973) + 0.137);
    p += dot(p, p.yxz + 33.33);
    return frac((p.xxy + p.yxx) * p.zyx);
}

float2 ToP(float2 w) { return (w - _Center.xy) / _Center.z; }

// 第 k 層雨在 p 這一格的那一滴：gy／gx＝落地的位置、f＝0~1 週期、h＝亂數；回傳 0＝這格現在沒有雨
float RainCell(float2 p, int k, out float gy, out float gx, out float f, out float3 h)
{
    float s = 1.0 - (k + 0.5) / LAYERS * 2.0;                   // 後 → 前
    gy = s * _Area.y;
    float cx = _Center.x / _Center.z;
    float off = frac(k * 0.618) * CW;
    float xs = p.x + cx + SL * (p.y - gy);
    float id = floor((xs + off) / CW);
    float ph = Hash(float3(id + 57.0, k * 3.1, 7.0)).x;
    float tt = max(_FxTime - _Rain.z, 0.0) / CYC + ph;
    float n = floor(tt);
    f = tt - n;
    h = Hash(float3(id + 57.0, k * 5.7 + 1.0, n + 11.0));
    gx = (id + 0.2 + 0.6 * h.x) * CW - off - cx;
    float born = _Rain.z + (n - ph) * CYC;
    float w = _Area.x * sqrt(1.0 - s * s);
    return (abs(gx) < w && h.y < 0.80 * _Look.x * _Rain.x && born >= _Rain.z - 0.001 && born < _Rain.w) ? 1.0 : 0.0;
}

// 積水的邊緣（正＝在水裡）
float PoolEdge(float2 p)
{
    float2 w = p + _Center.xy / _Center.z;
    return 1.12 * _Pool.x * (1.0 + 0.5 * (Noise(w * 0.16 + 0.3).r - 0.5) + 0.25 * (Noise(w * 0.45).r - 0.5)) - length(p / _Area.xy);
}
#endif
