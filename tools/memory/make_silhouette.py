#!/usr/bin/env python3
"""
燃燈記憶：把某一階的專用圖（去背 PNG）做成「還沒取得時」的剪影圖。
風格照 2026-12-17 作者喜歡的 B 版畫冊稿：偏紫、半透明、保留一點點輪廓層次、腳下淡進霧裡。
剪影跟原圖同一張畫布、同一個姿勢，所以面板換圖時位置完全不跳。

用法：
  python3 tools/memory/make_silhouette.py <專用圖.png> [<輸出.png>] [--dark #1E1628] [--light #5E4C70] [--alpha 0.82]
輸出預設＝同資料夾 <原檔名>_sil.png。見 readme/BURNING_LAMP_MEMORY.md〈專用圖〉。
"""
import argparse
import os

from PIL import Image, ImageChops, ImageFilter


def hex_rgb(s):
    s = s.lstrip("#")
    return tuple(int(s[i:i + 2], 16) for i in (0, 2, 4))


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("src")
    ap.add_argument("out", nargs="?")
    ap.add_argument("--dark", default="#1E1628", help="暗部顏色")
    ap.add_argument("--light", default="#5E4C70", help="亮部顏色（原圖最亮處變成這個）")
    ap.add_argument("--detail", type=float, default=0.45, help="保留多少明暗層次（0＝純色剪影）")
    ap.add_argument("--alpha", type=float, default=0.82, help="整體不透明度")
    ap.add_argument("--fade", type=float, default=0.22, help="底部多少比例淡進霧裡")
    ap.add_argument("--rim", type=float, default=0.22, help="外圍淡紫光暈強度")
    a = ap.parse_args()
    out = a.out or os.path.splitext(a.src)[0] + "_sil.png"

    im = Image.open(a.src).convert("RGBA")
    w, h = im.size
    alpha = im.split()[3]
    lum = im.convert("L")
    dark, light = hex_rgb(a.dark), hex_rgb(a.light)

    # 明暗 → 兩色之間（層次只留 detail 那麼多，並往暗部壓）
    lut = []
    for v in range(256):
        t = (v / 255.0) ** 0.9 * a.detail
        lut.append(t)
    chans = []
    for c in range(3):
        chans.append(lum.point([int(dark[c] + (light[c] - dark[c]) * lut[v]) for v in range(256)]))
    body = Image.merge("RGB", chans)

    # 不透明度：整體 alpha × 底部淡出
    fade = Image.new("L", (1, h))
    fp = fade.load()
    bb = alpha.getbbox() or (0, 0, w, h)
    top, bottom = bb[1], bb[3]
    start = bottom - (bottom - top) * a.fade
    for y in range(h):
        if y <= start:
            k = 1.0
        elif y >= bottom:
            k = 0.0
        else:
            t = (y - start) / max(1.0, bottom - start)
            k = 1.0 - t * t * (3 - 2 * t) * 0.85
        fp[0, y] = int(255 * k)
    fade = fade.resize((w, h))
    a_body = ImageChops.multiply(alpha, fade).point(lambda v: int(v * a.alpha))
    a_body = a_body.filter(ImageFilter.GaussianBlur(1.2))

    # 外圍淡紫光暈（在剪影後面）
    rim_a = alpha.filter(ImageFilter.GaussianBlur(max(4, w // 90)))
    rim_a = ImageChops.multiply(rim_a, fade).point(lambda v: int(v * a.rim))
    rim = Image.new("RGBA", (w, h), light + (0,))
    rim.putalpha(rim_a)

    sil = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    sil.alpha_composite(rim)
    layer = body.convert("RGBA")
    layer.putalpha(a_body)
    sil.alpha_composite(layer)
    sil.save(out)
    print(out)


if __name__ == "__main__":
    main()
