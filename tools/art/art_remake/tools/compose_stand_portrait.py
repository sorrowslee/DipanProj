#!/usr/bin/env python3
"""雙主體（本體 A＋替身 B）寬版對話立繪合成（2026-12-11，女妖血統三階莫莉甘＋報喪女妖）。
規則（作者定）：替身 B 半透明（--b-alpha，虛影靈體）、在 A 身後、站在 A 面向的反方向（A 面右 ⇒ B 在左後）；B 的頭比 A 高一個頭；B 不換表情（固定用 B 的 normal）；
A 六張表情共用一個倍率；畫布 1536×1024（寬版），**頭頂線給 B**：B 的最高點（爆髮）對到 --top（寬版 157）。
倍率解法：A 頭身 --a-heads（預設 7）⇒ A 頭高＝A 高/頭身；B 依「B 頭高＝A 頭高」縮放；
  B 頭骨頂＝--top＋B 爆髮高×sB；A 最高點＝B 頭骨頂＋A 頭高；A 最低點＝畫布底。
用法（工作資料夾）: python3 tools/compose_stand_portrait.py <A 去背資料夾> <B normal 去背圖> <輸出資料夾>
   --b-skull Y --b-chin Y（B 原圖頭骨頂／下巴 y）[--prefix A_] [--cx-a 700] [--cx-b 450] [--top 157] [--a-heads 7]
A 的水平：每張下半身（最下面 25%）中心對到 --cx-a；B 的水平：B 下半身中心對到 --cx-b。"""
import argparse, os, glob
import numpy as np
from PIL import Image
ap = argparse.ArgumentParser()
ap.add_argument('a_dir'); ap.add_argument('b_img'); ap.add_argument('out')
ap.add_argument('--b-skull', type=float, required=True); ap.add_argument('--b-chin', type=float, required=True)
ap.add_argument('--prefix', default=''); ap.add_argument('--cx-a', type=float, default=700); ap.add_argument('--cx-b', type=float, default=450)
ap.add_argument('--top', type=float, default=157); ap.add_argument('--a-heads', type=float, default=7)
ap.add_argument('--b-alpha', type=float, default=0.55, help='替身半透明（作者 2026-12-11：替身是虛影靈體）')
a = ap.parse_args()
W, H = 1536, 1024
def bbox(im):
    al = np.asarray(im)[..., 3] > 10; ys, xs = np.nonzero(al); return xs.min(), ys.min(), xs.max(), ys.max(), al
def lower_cx(al, y0, y1):
    band = al[int(y1 - (y1 - y0) * 0.25):y1 + 1]; xs = np.nonzero(band.any(0))[0]; return (xs.min() + xs.max()) / 2
def scaled(im, k):
    return im.resize((max(1, round(im.width * k)), max(1, round(im.height * k))), Image.LANCZOS)
B = Image.open(a.b_img).convert('RGBA'); bx0, by0, bx1, by1, bal = bbox(B)
b_head, b_hair, b_skull2toe = a.b_chin - a.b_skull, a.b_skull - by0, by1 - a.b_skull
An = Image.open(os.path.join(a.a_dir, a.prefix + 'normal.png')).convert('RGBA'); ax0, ay0, ax1, ay1, _ = bbox(An)
avail = (H - 1) - a.top
# H_A*(1+1/heads) + b_hair*H_A/(heads*b_head) = avail
HA = avail / (1 + 1 / a.a_heads + b_hair / (a.a_heads * b_head))
kA = HA / (ay1 - ay0); a_head = HA / a.a_heads; kB = a_head / b_head
b_skull_y = a.top + b_hair * kB
print(f'A 高 {HA:.0f}px（倍率 {kA:.4f}、頭高 {a_head:.0f}）  B 倍率 {kB:.4f}  B 頭骨頂 y={b_skull_y:.0f}  A 頂 y={b_skull_y + a_head:.0f}  B 腳尖 y={a.top + (by1 - by0) * kB:.0f}')
Bs = scaled(B, kB); sx0, sy0, sx1, sy1, sal = bbox(Bs)
if a.b_alpha < 1:
    _ba = np.array(Bs); _ba[..., 3] = (_ba[..., 3].astype(np.float32) * a.b_alpha).round().astype(np.uint8); Bs = Image.fromarray(_ba, 'RGBA')
bcx = lower_cx(sal, sy0, sy1); box_ = round(a.cx_b - bcx); boy = round(a.top - sy0)
os.makedirs(a.out, exist_ok=True)
for p in sorted(glob.glob(os.path.join(a.a_dir, a.prefix + '*.png'))):
    emo = os.path.basename(p)[len(a.prefix):-4]
    As = scaled(Image.open(p).convert('RGBA'), kA); x0, y0, x1, y1, al = bbox(As)
    ox, oy = round(a.cx_a - lower_cx(al, y0, y1)), (H - 1) - y1
    c = Image.new('RGBA', (W, H), (0, 0, 0, 0))
    c.paste(Bs, (box_, boy))   # 空畫布直接貼（不帶遮罩）：帶遮罩會把 alpha 再乘一次、RGB 被壓暗
    layer = Image.new('RGBA', (W, H), (0, 0, 0, 0)); layer.paste(As, (ox, oy), As); c.alpha_composite(layer)
    c.save(os.path.join(a.out, emo + '.png'))
    print(f'  {emo}: A 內容框 ({x0 + ox}, {y0 + oy}, {x1 + ox}, {y1 + oy})')
