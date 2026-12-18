// 岩漿柱（旱魃專武，2026-12-18）共用：值雜訊、fbm、熔岩色帶。
// 算式逐行照 tools/art/bloodline_Jiangshi/fx/lava_pillar_sim.py（改這裡要連模擬一起改）。
// 單位：「像素格」＝世界座標 ÷ _Px（模擬是在 1 倍角色序列圖座標下算的）。

float LavaHash(float2 i, float seed)
{
    float h = sin(i.x * 127.1 + i.y * 311.7 + seed * 74.7) * 43758.5453;
    return frac(h);
}

float LavaNoise(float x, float y, float seed)
{
    float2 i = floor(float2(x, y));
    float2 f = float2(x, y) - i;
    float2 u = f * f * (3.0 - 2.0 * f);
    float a = LavaHash(i, seed), b = LavaHash(i + float2(1, 0), seed);
    float c = LavaHash(i + float2(0, 1), seed), d = LavaHash(i + float2(1, 1), seed);
    return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
}

float LavaFbm(float x, float y, float seed)
{
    return 0.55 * LavaNoise(x, y, seed)
         + 0.30 * LavaNoise(x * 2.1, y * 2.1, seed + 3.0)
         + 0.15 * LavaNoise(x * 4.3, y * 4.3, seed + 7.0);
}

// 熔岩色帶（heat 0~1）：冷殼黑 → 暗紅 → 紅 → 橘 → 黃 → 白黃。回傳 sRGB 0~1。
float3 LavaRampSrgb(float h)
{
    h = saturate(h);
    float3 c0 = float3(28, 18, 16) / 255.0, c1 = float3(70, 22, 14) / 255.0, c2 = float3(150, 34, 12) / 255.0;
    float3 c3 = float3(225, 80, 18) / 255.0, c4 = float3(255, 150, 36) / 255.0, c5 = float3(255, 215, 110) / 255.0;
    float3 c6 = float3(255, 245, 200) / 255.0;
    if (h < 0.12) return lerp(c0, c1, h / 0.12);
    if (h < 0.28) return lerp(c1, c2, (h - 0.12) / 0.16);
    if (h < 0.48) return lerp(c2, c3, (h - 0.28) / 0.20);
    if (h < 0.68) return lerp(c3, c4, (h - 0.48) / 0.20);
    if (h < 0.86) return lerp(c4, c5, (h - 0.68) / 0.18);
    return lerp(c5, c6, (h - 0.86) / 0.14);
}

float3 LavaToOutput(float3 srgb)
{
#if defined(UNITY_COLORSPACE_GAMMA)
    return srgb;
#else
    return GammaToLinearSpace(srgb);
#endif
}
