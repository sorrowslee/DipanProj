"""把魅魔做成落地鏡裡的映像：縮放定位 → 鏡面色調（降飽和、偏粉、降對比、微糊）→ 疊鏡面原本的反光 → 用鏡面橢圓裁切、下緣淡進霧。
輸出跟背景同尺寸（1920×1080）的 RGBA，再裁到可見範圍；印出版型要填的 X（可見中心）、Y（可見底緣）、H（可見高）。"""
import sys
import numpy as np
from PIL import Image, ImageFilter, ImageDraw

bg_path, fig_path, out_path = sys.argv[1:4]
H_FIG, X_FIG, TOP_FIG = float(sys.argv[4]), float(sys.argv[5]), float(sys.argv[6])   # 人物整身高、人物 bbox 中心 x、頭頂 y
CX, CY, RX, RY = (map(float, sys.argv[7:11]) if len(sys.argv) >= 11 else (744, 436, 113, 225))   # 鏡面橢圓（背景座標，往內縮 3~4px 避開框）；可由第 7~10 個參數覆寫

bg = Image.open(bg_path).convert('RGB')
W, H = bg.size
fig = Image.open(fig_path).convert('RGBA')
s = H_FIG / fig.height
fig = fig.resize((max(1, int(fig.width * s)), int(H_FIG)), Image.LANCZOS)
layer = Image.new('RGBA', (W, H))
layer.alpha_composite(fig, (int(X_FIG - fig.width / 2), int(TOP_FIG)))

a = np.array(layer).astype(float)
rgb, al = a[..., :3], a[..., 3] / 255.0
lum = rgb @ np.array([0.299, 0.587, 0.114])
rgb = rgb * 0.70 + lum[..., None] * 0.30                     # 降飽和
glass = np.array([226, 160, 186], float)
rgb = rgb * 0.72 + glass * 0.28                               # 偏玻璃粉
rgb = (rgb - 128) * 0.82 + 128 + 10                           # 降對比、略提亮
rgb = np.clip(rgb, 0, 255)
img = Image.fromarray(np.dstack([rgb, al * 255]).astype('uint8'))
img = img.filter(ImageFilter.GaussianBlur(0.7))               # 隔一層玻璃的微糊
a = np.array(img).astype(float)
rgb, al = a[..., :3], a[..., 3] / 255.0

# 鏡面原本的斜向反光：背景亮度減掉大範圍平均 ⇒ 只留亮條，用 screen 疊回人物身上
b = np.array(bg).astype(float)
bl = b @ np.array([0.299, 0.587, 0.114])
blur = np.array(Image.fromarray(bl.astype('uint8')).filter(ImageFilter.GaussianBlur(40))).astype(float)
hi = np.clip((bl - blur) * 2.2, 0, 255)[..., None] / 255.0
rgb = 255 - (255 - rgb) * (1 - hi * 0.85)

# 鏡面橢圓遮罩（柔邊 4px）＋ 下緣 30% 淡進霧
m = Image.new('L', (W, H), 0)
ImageDraw.Draw(m).ellipse((CX - RX, CY - RY, CX + RX, CY + RY), fill=255)
m = np.array(m.filter(ImageFilter.GaussianBlur(4))).astype(float) / 255.0
yy = np.arange(H)[:, None].astype(float)
y_fade0 = CY + RY * 0.25
fade = np.clip(1 - (yy - y_fade0) / (CY + RY - y_fade0), 0.25, 1)
alpha = al * m * fade * 0.92

out = Image.fromarray(np.dstack([np.clip(rgb, 0, 255), alpha * 255]).astype('uint8'))
bb = out.getbbox()
out.crop(bb).save(out_path)
ys, xs = np.where(alpha > 40 / 255)
print('visible X(center)=%.0f Y(bottom)=%.0f H=%.0f bbox=%s' % ((xs.min() + xs.max()) / 2, ys.max() + 1, ys.max() + 1 - ys.min(), bb))
