# 芬里爾「大氅化狼」貼圖烘焙（2026-12-22）。從 repo 根目錄執行：python3 tools/art/bloodline_Feralborn/fx/bake_wolf_tex.py
# 輸入 TempImage/bloodline_Feralborn_fx/src/wolf_gpt_v1_b.png（低吼）、wolf_gpt_v2_roar.png（怒吼）——GPT 洋紅底，兩張胸口以下重疊 99.5%。
# 輸出 Resources/VfxEffects/BloodlineWolf/：wolf_snarl.png、wolf_roar.png（RGBA，同一個裁切框）、wolf_eyes.png（R＝低吼眼、G＝怒吼眼，線性遮罩）。
# 去背／去溢色／眼睛偵測與 wolf_sim.py 相同；印出的 MouthUv（uv 原點左下）要填進 BloodlineWolf.cs。
import os, numpy as np
from PIL import Image
from scipy import ndimage as nd
SRC = 'TempImage/bloodline_Feralborn_fx/src/'
OUT = 'DipanProj_Main/Assets/Resources/VfxEffects/BloodlineWolf/'
H = 640
os.makedirs(OUT, exist_ok=True)
def load(p):
    s = np.asarray(Image.open(p).convert('RGB')).astype(np.float32); r, g, b = s[..., 0], s[..., 1], s[..., 2]
    al = np.clip((130 - (np.minimum(r, b) - g)) / 70, 0, 1)
    rgb = s.copy(); rgb[..., 0] = np.where(r - g > 60, r, np.minimum(r, g + 22)); rgb[..., 2] = np.minimum(b, g + 26)
    eye = ((r - b > 70) & (r > 120) & (b < 120) & (g < r) & (g > 0.55 * r) & (al > 0.5)).astype(np.float32)
    eye = (nd.gaussian_filter(eye, 1.2) > 0.25).astype(np.float32)
    mouth = ((r > 120) & (g < 0.45 * r) & (b < 0.6 * r) & (al > 0.5))
    if mouth.sum() > 200: eye *= ~nd.binary_dilation(mouth, iterations=30)
    return rgb, al, eye, mouth
Ss, As, Es, _ = load(SRC + 'wolf_gpt_v1_b.png')
Sr, Ar, Er, Mr = load(SRC + 'wolf_gpt_v2_roar.png')
ys, xs = np.nonzero((As > 0.4) | (Ar > 0.4))
x0, x1, y0, y1 = xs.min() - 10, xs.max() + 10, ys.min() - 10, ys.max() + 10
W = round((x1 - x0) * H / (y1 - y0))
def rgba(rgb, al):
    t = np.dstack([rgb, al * 255])[y0:y1, x0:x1].astype(np.uint8)
    # 先預乘再縮（避免透明處的顏色滲進邊緣），存回直通 alpha
    im = Image.fromarray(t, 'RGBA').convert('RGBa').resize((W, H), Image.LANCZOS).convert('RGBA')
    return im
rgba(Ss, As).save(OUT + 'wolf_snarl.png')
rgba(Sr, Ar).save(OUT + 'wolf_roar.png')
def m(e): return np.asarray(Image.fromarray((e[y0:y1, x0:x1] * 255).astype(np.uint8)).resize((W, H), Image.LANCZOS))
eyes = np.zeros((H, W, 3), np.uint8); eyes[..., 0] = m(Es); eyes[..., 1] = m(Er)
Image.fromarray(eyes, 'RGB').save(OUT + 'wolf_eyes.png')
my_, mx_ = np.nonzero(Mr[y0:y1, x0:x1])
print('size', W, H, 'aspect(W/H) %.4f' % (W / H), 'MouthUv (%.3f, %.3f)' % (mx_.mean() / (x1 - x0), 1 - my_.mean() / (y1 - y0)))
for nm, e in (('Snarl', Es), ('Roar', Er)):
    yy, xx = np.nonzero(e[y0:y1, x0:x1] > 0.5)
    print(f'Eye{nm}Uv (%.3f, %.3f) 半徑≈%.4f（× 高）' % (xx.mean() / (x1 - x0), 1 - yy.mean() / (y1 - y0), np.sqrt(len(xx) / np.pi) / (y1 - y0)))
