# 序列圖去特效（刀光／月牙這種 AutoSprite 畫進角色圖裡的特效）。
# 用法：python3 strip_fx.py <in.png> <out.png> <模式> [參數]
#   island             ：只留最大的那塊不透明區域（特效跟身體沒黏在一起時用，最乾淨）
#   lowsat V S         ：從「亮(V)且低飽和(S)」的像素長出整片特效再挖掉（白／灰色刀光，角色本身沒有這種顏色時用）
# 另外輸出 <out>_check.png：原圖｜結果｜被挖掉的部分（紅），放大 2 倍，給人看乾不乾淨。
import sys
import numpy as np
from PIL import Image
from scipy import ndimage

src, dst, mode = sys.argv[1], sys.argv[2], sys.argv[3]
im = np.asarray(Image.open(src).convert('RGBA')).copy()
a = im[..., 3] > 10
rgb = im[..., :3].astype(float) / 255
mx = rgb.max(-1)
mn = rgb.min(-1)
sat = np.where(mx > 0, (mx - mn) / np.maximum(mx, 1e-6), 0)

if mode == 'island':
    lab, n = ndimage.label(a)
    sizes = ndimage.sum(a, lab, range(1, n + 1))
    keep = lab == (np.argmax(sizes) + 1)
    kill = a & ~keep
elif mode == 'lowsat':
    V, S = float(sys.argv[4]), float(sys.argv[5])
    seed = a & (mx > V) & (sat < S)
    cand = a & (sat < S + 0.08) & (mx > V - 0.3)
    lab, n = ndimage.label(cand)
    hit = np.unique(lab[seed])
    hit = hit[hit > 0]
    kill = np.isin(lab, hit)
    # 半透明的邊：挖掉區域外擴 2px 內、同樣是低飽和的像素
    ring = ndimage.binary_dilation(kill, iterations=2) & a & (sat < S + 0.15)
    kill = kill | ring
    # 挖完後跟身體斷開的小碎塊也清掉
    rest = a & ~kill
    lab2, n2 = ndimage.label(rest)
    if n2 > 1:
        sizes = ndimage.sum(rest, lab2, range(1, n2 + 1))
        big = np.argmax(sizes) + 1
        kill = kill | (rest & (lab2 != big) & (np.isin(lab2, [i + 1 for i, s in enumerate(sizes) if s < 40])))
else:
    raise SystemExit('模式只有 island／lowsat')

out = im.copy()
out[kill, 3] = 0
Image.fromarray(out).save(dst)
print(f'{src} → {dst}：挖掉 {int(kill.sum())} px（原本 {int(a.sum())} px）')

bg = np.zeros_like(im)
bg[..., :3] = 110
bg[..., 3] = 255


def over(x):
    b = Image.fromarray(bg.copy())
    b.alpha_composite(Image.fromarray(x))
    return b


k = im.copy()
k[..., 3] = 0
k[kill] = [255, 40, 40, 255]
W, H = im.shape[1], im.shape[0]
c = Image.new('RGBA', (W * 3, H), (60, 60, 60, 255))
c.paste(over(im), (0, 0))
c.paste(over(out), (W, 0))
c.paste(over(k), (W * 2, 0))
c = c.resize((W * 3 * 2 // (2 if W >= 512 else 1), H * 2 // (2 if W >= 512 else 1)), Image.NEAREST)
c.convert('RGB').save(dst.replace('.png', '_check.jpg'), quality=90)
