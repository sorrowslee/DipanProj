#!/usr/bin/env python3
"""燃燈劫 Q 版四格：把成品原圖壓成發布用的檔案

用法（在 ArtSource/Comics 底下）：
  python3 tools/export_comic.py            # 全部；已經壓過且原圖沒變的會略過
  python3 tools/export_comic.py ep05       # 只做檔名開頭是 ep05 的
  python3 tools/export_comic.py --force    # 全部重壓

原圖 original/ep*.png 只讀、不會改動，就是備份；壓好的依語言分開放，發文一律用這裡的：
  中文版 *_zh → publish/tw/ep*_zh.jpg；英文版 *_en → publish/en/ep*_en.jpg（檔名跟原圖一樣）
尺寸不變（2100×2100），自動挑「大小不超過原圖一半」的最高 JPG 品質（上限 98），不做色度抽樣，紅線條才不會糊。
"""
import glob, io, os, sys
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "original")
OUT = os.path.join(ROOT, "publish")
LANG_DIR = {"zh": "tw", "en": "en"}      # 檔名結尾的語言 → publish/ 底下的資料夾
RATIO = 0.5              # 目標：原圖的幾成
QMAX, QMIN = 98, 85      # 品質範圍；低於 85 會開始看得出來，寧可檔案大一點

def encode(im, q):
    b = io.BytesIO()
    im.save(b, "JPEG", quality=q, subsampling=0, optimize=True, progressive=True)
    return b.getvalue()

def main():
    args = [a for a in sys.argv[1:] if a != "--force"]
    force = "--force" in sys.argv
    files = [p for p in sorted(glob.glob(os.path.join(SRC, "ep*.png")))
             if not args or any(os.path.basename(p).startswith(a) for a in args)]
    if not files:
        raise SystemExit("original/ 裡找不到符合的 ep*.png")
    for d in LANG_DIR.values():
        os.makedirs(os.path.join(OUT, d), exist_ok=True)
    a = b = 0
    for p in files:
        name = os.path.splitext(os.path.basename(p))[0]
        sub = LANG_DIR.get(name.rsplit("_", 1)[-1])
        if not sub:
            print(f"跳過 {name}：檔名結尾要是 _zh 或 _en，才知道放哪個資料夾")
            continue
        out = os.path.join(OUT, sub, name + ".jpg")
        src = os.path.getsize(p)
        if not force and os.path.exists(out) and os.path.getmtime(out) >= os.path.getmtime(p):
            print(f"略過 {name}（原圖沒變）")
            continue
        im = Image.open(p).convert("RGB")
        for q in range(QMAX, QMIN - 1, -1):
            data = encode(im, q)
            if len(data) <= src * RATIO:
                break
        with open(out, "wb") as fp:
            fp.write(data)
        with Image.open(out) as chk:
            assert chk.size == im.size, f"{name} 尺寸不對"
        a += src; b += len(data)
        print(f"{name}  {src/1048576:.2f}MB → {len(data)/1048576:.2f}MB（{len(data)/src:.0%}，品質 {q}）")
    if a:
        print(f"合計 {a/1048576:.1f}MB → {b/1048576:.1f}MB，輸出在 publish/tw/、publish/en/")

if __name__ == "__main__":
    main()
