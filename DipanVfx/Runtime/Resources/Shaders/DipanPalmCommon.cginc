// 雷電巨掌共用（2026-12-23，化神期專武「雷神驚蟄」；說明見 readme/DIPAN_VFX.md §4h）：噪聲與手圖／遮罩取樣。
// uv 一律用「左上原點」（跟 GPT 原圖一致：手腕在上、手指朝下），取樣時才把 v 翻回來。
#ifndef DIPAN_PALM_COMMON
#define DIPAN_PALM_COMMON
#include "UnityCG.cginc"

sampler2D _HandTex, _MaskTex;

float PalmHash(float2 p)
{
    p = frac(p * float2(123.34, 456.21));
    p += dot(p, p + 45.32);
    return frac(p.x * p.y);
}

float PalmNoise(float2 p)
{
    float2 i = floor(p), f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(PalmHash(i), PalmHash(i + float2(1, 0)), f.x),
                lerp(PalmHash(i + float2(0, 1)), PalmHash(i + float2(1, 1)), f.x), f.y);
}

float PalmFbm(float2 p)
{
    return PalmNoise(p) * 0.5 + PalmNoise(p * 2.03 + 7.1) * 0.27 + PalmNoise(p * 4.1 + 3.3) * 0.15 + PalmNoise(p * 8.3 + 1.7) * 0.08;
}

// 手圖（線性值；純黑底）
float3 PalmHand(float2 u)
{
    float3 c = tex2D(_HandTex, float2(u.x, 1.0 - u.y)).rgb;
#ifdef UNITY_COLORSPACE_GAMMA
    c = GammaToLinearSpace(c);
#endif
    return c;
}

// 遮罩：x＝離輪廓幾個原圖像素（裡面正、外面負）、y＝沿骨頭 0（腕）→1（指尖）、z＝雷紋。
// 貼圖照一般圖（sRGB）匯入，因為地圖編輯器是直接讀 png、沒有匯入設定可選；硬體會多轉一次，這裡轉回來。
float3 PalmMask(float2 u)
{
    float3 m = tex2D(_MaskTex, float2(u.x, 1.0 - u.y)).rgb;
#ifndef UNITY_COLORSPACE_GAMMA
    m = float3(LinearToGammaSpaceExact(m.r), LinearToGammaSpaceExact(m.g), LinearToGammaSpaceExact(m.b));
#endif
    return float3((m.r - 0.5) * 160.0, m.g, m.b);
}

struct PalmAppdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
struct PalmV2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

PalmV2f PalmVert(PalmAppdata v)
{
    PalmV2f o;
    o.pos = UnityObjectToClipPos(v.vertex);
    o.uv = float2(v.uv.x, 1.0 - v.uv.y);
    return o;
}
#endif
