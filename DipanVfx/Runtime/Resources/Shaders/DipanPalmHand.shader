// 雷電巨掌的手（2026-12-23，化神期專武「雷神驚蟄」；元件 DipanVfx/Runtime/ThunderPalm/ThunderPalmFx.cs，說明 readme/DIPAN_VFX.md §4h）。
// GPT 只畫了手與光絲，「電」全在這裡：①雷光沿光絲從手腕奔向指尖 ②體內閃電（扭曲噪聲的等高線，每 1/22 秒換形）
// ③貼著輪廓外側跳的電暈 ④掌背雷紋隨蓄力變亮。_Reveal 從腕往指尖長出來、_Dissolve 碎成塊散掉、_Flash 命中閃白。
// 預乘混合。不用 if 跳過透明像素（tex2D 放分支裡有些平台會編不過，見 §4f）。
Shader "Custom/DipanPalmHand"
{
    Properties
    {
        [PerRendererData] _MainTex ("（方片，不使用）", 2D) = "white" {}
        [PerRendererData] _HandTex ("手圖", 2D) = "black" {}
        [PerRendererData] _MaskTex ("遮罩 R 距離場 G 沿骨 B 雷紋", 2D) = "black" {}
        _T ("時間", Float) = 0
        _Seed ("種子", Float) = 0
        _Reveal ("成形 0→1", Range(0, 1)) = 1
        _Dissolve ("散去 0→1", Range(0, 1)) = 0
        _Flash ("命中閃白", Range(0, 1)) = 0
        _Charge ("蓄力（越高越亮、電越多）", Float) = 0.5
        _Fade ("整體濃淡（殘影用）", Range(0, 1)) = 1
        _Gain ("亮度", Float) = 1
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }
        Cull Off
        Lighting Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex PalmVert
            #pragma fragment frag
            #include "DipanPalmCommon.cginc"

            float _T, _Seed, _Reveal, _Dissolve, _Flash, _Charge, _Fade, _Gain;

            float4 frag (PalmV2f i) : SV_Target
            {
                float2 uv = i.uv;
                float tk = floor(_T * 22.0) + _Seed;
                float sd0 = PalmMask(uv).x;
                float2 j = float2(PalmNoise(uv * 22.0 + tk * 3.7), PalmNoise(uv * 22.0 - tk * 5.1)) - 0.5;
                float2 u = uv + j * 0.007 * smoothstep(0.0, 1.0, saturate(1.0 - abs(sd0) / 26.0));   // 輪廓微微顫動

                float3 m = PalmMask(u);
                float sd = m.x, G = m.y, mark = m.z;
                float3 hc = PalmHand(u);
                float top = smoothstep(0.02, 0.17, u.y);          // 手腕往上淡掉
                float body = smoothstep(-2.0, 7.0, sd) * top;
                float n = PalmFbm(u * 7.0 + _Seed), n2 = PalmFbm(u * 24.0 + _Seed);

                // 成形與散去：交界處燒亮
                float rv = _Reveal * 1.35 - G + (n - 0.5) * 0.28;
                float show = smoothstep(0.0, 0.05, rv);
                float rf = (rv - 0.03) / 0.06;
                float front = exp(-rf * rf) * step(_Reveal, 0.999);
                float dv = _Dissolve * 1.25 - (0.62 * n + 0.5 * n2);
                float keep = 1.0 - smoothstep(-0.02, 0.03, dv);
                float df = dv / 0.045;
                float burn = exp(-df * df) * step(0.001, _Dissolve);
                float vis = show * keep;

                // ① 雷光沿光絲奔流
                float fil = pow(max(hc.b, 0.0), 1.35);
                float ph = G * 3.2 - _T * 2.6 + n * 0.9;
                float x1 = frac(-ph), x2 = frac(-ph * 1.7 + 0.37);
                float pulse = pow(x1, 5.0) * (1.0 - smoothstep(0.8, 1.0, x1)) * 1.5 + 0.8 * pow(x2, 8.0) * (1.0 - smoothstep(0.86, 1.0, x2));

                // ② 體內閃電
                float2 q = u * float2(6.5, 5.0) + float2(PalmFbm(u * 9.0 + tk * 0.31), PalmFbm(u * 9.0 - tk * 0.27)) * 1.5;
                q.y -= _T * 1.8;
                float w = PalmNoise(q + floor(tk * 0.5) * 1.7) - 0.5 + (PalmNoise(q * 3.1 + tk) - 0.5) * 0.32;
                float bolt = exp(-abs(w) * 46.0) * step(0.34, PalmNoise(u * 3.2 + tk * 0.83));
                float bolt2 = exp(-abs(PalmNoise(q * 1.9 - tk * 0.9) - 0.5) * 52.0) * step(0.55, PalmNoise(u * 4.0 + tk * 1.31 + 9.0));
                float inner = smoothstep(2.0, 18.0, sd) * top;

                // ③ 邊緣電暈
                float ed = sd + 7.0 + (PalmNoise(u * 30.0 + tk * 2.3) - 0.5) * 34.0 + (PalmNoise(u * 75.0 - tk * 1.9) - 0.5) * 12.0;
                float corona = exp(-abs(ed) * 0.55) * step(0.42, PalmNoise(u * 6.0 + tk * 0.71)) * top;
                float halo = exp(-max(0.0, -sd) * 0.075) * (1.0 - smoothstep(-4.0, 4.0, sd)) * top;

                float fl = 0.86 + 0.14 * PalmNoise(float2(_T * 31.0, _Seed));   // 整體明滅
                float3 col = hc * float3(0.42, 0.6, 0.78) * (0.72 + 0.2 * _Charge) * fl;
                col += float3(0.2, 0.62, 1.0) * fil * pulse * (1.5 + _Charge);
                col += (float3(0.75, 0.93, 1.0) * bolt * 1.25 + float3(0.3, 0.62, 1.0) * bolt2 * 0.7) * inner * (0.5 + 0.8 * _Charge);

                // ④ 掌背雷紋＋它周圍的光
                float2 md = (u - float2(0.49, 0.33)) * float2(1.0, 1.15);
                float mg = saturate(1.0 - length(md) / 0.17);
                mg = mg * mg * (3.0 - 2.0 * mg);
                col += float3(0.6, 0.9, 1.0) * pow(max(mark, 0.0), 1.5) * hc.b * (0.15 + _Charge * _Charge * 0.95 * (0.75 + 0.25 * sin(_T * 50.0)));
                col += float3(0.05, 0.3, 1.0) * mg * _Charge * _Charge * 0.45 * body;

                col += float3(0.55, 0.85, 1.0) * corona * (0.55 + 0.75 * _Charge);
                col += float3(0.04, 0.22, 0.85) * halo * (0.3 + 0.35 * _Charge);
                col = lerp(col, (float3(0.35, 0.78, 1.0) * 0.75 + hc * 1.1) * body, _Flash * 0.85);
                col += float3(0.6, 0.9, 1.0) * (front + burn * 1.3) * body * 1.6;

                float lum = max(hc.b, max(hc.g, hc.r));
                float al = body * clamp(0.30 + lum * 0.75 + _Flash, 0.0, 0.9);
                return float4(col * vis * _Gain, al * vis) * _Fade;
            }
            ENDCG
        }
    }
}
