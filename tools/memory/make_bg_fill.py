#!/usr/bin/env python3
"""燃燈記憶：產生背景的「外圈模糊版」<Key>_Fill.png（2026-12-19）。

遊戲內背景畫兩層：中間 BgStage 跟角色同座標（對位用），外圈 BgImage 放大鋪滿螢幕（補 16:9 以外的邊）。
外圈若用原圖，畫面比 16:9 寬（或高）時，外圈放大後的明顯物件會出現在中間那層旁邊——
夜鴉的黑日就變成兩個（作者 2026-12-19 回報）。所以外圈改用模糊＋壓暗版：只剩色塊與光暈，不會看出第二個物件。

用法：
  python3 tools/memory/make_bg_fill.py              # Backgrounds/ 底下全部重產
  python3 tools/memory/make_bg_fill.py Nightcrowborn # 只產某幾張（系列 Key）
沒有 .meta 的新檔會照 Soulborn.png.meta 複製一份、換新 guid。換了背景圖就要重跑。
"""
import os, re, sys, uuid
from PIL import Image, ImageFilter, ImageEnhance

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
BG_DIR = os.path.join(ROOT, "DipanProj_Main/Assets/Resources/UI/BurningLampMemory/Backgrounds")
META_TEMPLATE = os.path.join(BG_DIR, "Soulborn.png.meta")
SMALL = (480, 270)     # 先縮小再模糊（等於在 1920 寬上模糊半徑約 48px）
BLUR = 12
DARK = 0.75            # 亮度倍率：外圈略暗，視線留在中間
OUT = (960, 540)       # 輸出尺寸（模糊圖不需要原尺寸）


def make(key):
    src = os.path.join(BG_DIR, key + ".png")
    dst = os.path.join(BG_DIR, key + "_Fill.png")
    im = Image.open(src).convert("RGB")
    im = im.resize(SMALL, Image.LANCZOS).filter(ImageFilter.GaussianBlur(BLUR))
    im = ImageEnhance.Brightness(im).enhance(DARK).resize(OUT, Image.BICUBIC)
    im.save(dst, optimize=True)
    meta = dst + ".meta"
    if not os.path.exists(meta):
        t = open(META_TEMPLATE, encoding="utf-8").read()
        t = re.sub(r"^guid: [0-9a-f]+", "guid: " + uuid.uuid4().hex, t, count=1, flags=re.M)
        open(meta, "w", encoding="utf-8").write(t)
    print("ok", os.path.relpath(dst, ROOT))


def main():
    keys = sys.argv[1:] or sorted(f[:-4] for f in os.listdir(BG_DIR)
                                  if f.endswith(".png") and not f.endswith("_Fill.png"))
    for k in keys:
        make(k)


if __name__ == "__main__":
    main()
