# 芬里爾專武 v6：「鯊魚鰭」爪氣 靜態定型圖（2026-12-22 作者：像鯊魚鰭從土裡伸出、表面不斷波動〔不要整片起伏〕；
# 夢境版高約一個芬里爾、粗一點；正對鏡頭就變成豎直刀鋒）。從 repo 根目錄執行：python3 tools/art/bloodline_Feralborn/fx/claw_fin_static.py [版本名]
# 鰭＝一片立起來的薄板：底邊沿著前進方向貼地、往上長，輪廓往後掠（前緣外凸、後緣內凹、鰭尖往後拖）。
# 畫法＝切片：沿鰭長切 N 條直立的細條，依深度由遠到近疊；每條的螢幕位置＝鰭底點＋往上的高度 ⇒ 任何方向都對（側面最寬、斜向被壓扁、正對鏡頭變成一條刀鋒）。
# 鰭本身的花紋在 (沿鰭 s, 高度 y) 的輪廓圖裡算：黑影本體＋往後上方流的波紋（表面波動）＋金色前緣＋鰭尖最亮＋後緣散成煙；金光另外模糊一層當光暈。
import sys, numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage as nd
V = sys.argv[1] if len(sys.argv) > 1 else 'v6'
src = open('tools/art/bloodline_Feralborn/fx/claw_sim2.py', encoding='utf-8').read().split("if __name__ == '__main__':")[0]
sys.argv = ['x', V]; exec(src)
P.update(Spacing=0.30, GouW=0.085)
FIN = dict(H=1.00, L=0.75, T=0.07, Wave=0.035, Alpha=0.62)          # 夢境版：鰭高 1 H、長 0.95 H、板厚 0.07 H
def profile(Lf, Hf, t, seed):
    ns, nh = 220, 180
    s = np.linspace(-1, 0, ns)[None, :].repeat(nh, 0)     # −1＝鰭尾、0＝鰭前緣根部
    y = np.linspace(1, 0, nh)[:, None].repeat(ns, 1)       # 1＝鰭尖高度
    rng = np.random.default_rng(seed)
    ph = rng.random() * 10
    # 表面波動：波紋往後上方流，輪廓也跟著輕微抖動
    wave = np.sin(2 * np.pi * (s * 3.2 + y * 1.3) + t * 14 + ph) * 0.5 + np.sin(2 * np.pi * (s * 7.1 - y * 2.0) + t * 21 + ph * 2) * 0.3
    sL = -0.66 * y ** 1.5 + FIN['Wave'] * wave * y            # 前緣（外凸、往後掠）
    sT = -1 + 0.34 * y ** 0.55 + FIN['Wave'] * 1.4 * wave * y  # 後緣（內凹）
    inside = (s <= sL) & (s >= sT) & (y <= 1.0 + 0.03 * wave)
    dL = (sL - s) / 0.06                                       # 離前緣多遠（0＝前緣）
    dT = (s - sT) / 0.10
    soft = np.clip(np.minimum(dL * 1.5, dT) * 1.2, 0, 1)
    # 後緣散成煙：雜訊侵蝕
    nz = nd.zoom(rng.random((20, 26)), (nh / 20, ns / 26), order=3)[:nh, :ns]
    smoke = np.clip(1.2 - (1 - np.clip(dT, 0, 1)) * (0.6 + 0.8 * nz) * 1.4, 0, 1)
    span = np.clip((sL - s) / np.maximum(sL - sT, 1e-3), 0, 1)        # 0＝前緣、1＝後緣
    # 後緣散成一縷縷煙：沿流向拉長的雜訊（往後上方）侵蝕
    wisp = nd.zoom(rng.random((60, 12)), (nh / 60, ns / 12), order=3)[:nh, :ns]
    smoke = smoke * np.clip(1.3 - span ** 1.5 * (0.9 + 1.2 * wisp), 0, 1)
    A = inside * soft * smoke * FIN['Alpha'] * (1.15 - 0.75 * span) * (0.85 + 0.25 * wave)
    band = np.clip(wave - 0.2, 0, 1) ** 1.5                     # 表面波紋的亮帶
    body = np.array([0.035, 0.028, 0.035])[None, None] + band[..., None] * np.array([0.42, 0.40, 0.44]) * (1 - span[..., None] * 0.5) + np.clip(1 - dL / 3, 0, 1)[..., None] * np.array([0.16, 0.12, 0.06])
    # 金色前緣（越往上越亮、鰭尖最亮）＋鰭身上被波紋帶起的金絲
    edge = np.exp(-dL ** 2 / 0.5) * inside * (0.45 + 0.75 * y ** 1.5)
    tip = np.exp(-(((s + 0.66) / 0.05) ** 2 + ((y - 1) / 0.06) ** 2)) * 1.2
    streak = np.clip(wave - 0.55, 0, 1) * 2.2 * inside * np.clip(1 - dL / 5, 0, 1) * y
    gold = np.clip(edge + tip + streak * 0.35, 0, 1.3)
    return body, A, gold, (ns, nh)
def fin_slices(img, emis, sh, t, L_, scale=1.0):
    te = t - sh.rel - L_['lag']; Ld = head_d(te)
    if Ld is None: return
    Hf = FIN['H'] * H * scale; Lf = FIN['L'] * H * scale; T = FIN['T'] * H * scale
    F = L_['S'] + sh.d * Ld
    body, A, gold, (ns, nh) = profile(Lf, Hf, t, L_['seed'])
    dx, dy = sh.d; nx = -dy
    ss = np.linspace(-1, 0, ns)
    order = np.argsort(F[1] + dy * ss * Lf)                  # 由遠（螢幕上方）到近
    wcol = max(abs(nx) * T, abs(dx) * Lf / ns * 1.4, 1.5)
    for k in order:
        sx = F[0] + dx * ss[k] * Lf; by = F[1] + dy * ss[k] * Lf
        col_a = A[:, k]; col_rgb = body[:, k]; col_g = gold[:, k]
        if col_a.max() < 0.01 and col_g.max() < 0.01: continue
        top = by - Hf
        y0, y1 = int(np.floor(top)), int(np.ceil(by))
        x0, x1 = int(np.floor(sx - wcol / 2)) - 1, int(np.ceil(sx + wcol / 2)) + 1
        if x1 <= 0 or x0 >= FW or y1 <= 0 or y0 >= FH: continue
        ys = np.arange(max(0, y0), min(FH, y1)); xs = np.arange(max(0, x0), min(FW, x1))
        fy = (ys + 0.5 - top) / Hf                           # 0＝鰭尖高度、1＝地面
        idx = np.clip((fy * (nh - 1)).astype(int), 0, nh - 1)
        cov = np.clip(wcol / 2 + 0.5 - np.abs(xs + 0.5 - sx), 0, 1)
        a = col_a[idx][:, None] * cov[None, :]
        sub = img[ys[0]:ys[-1] + 1, xs[0]:xs[-1] + 1]
        img[ys[0]:ys[-1] + 1, xs[0]:xs[-1] + 1] = sub * (1 - a[..., None]) + col_rgb[idx][:, None, :] * a[..., None]
        emis[ys[0]:ys[-1] + 1, xs[0]:xs[-1] + 1] = np.maximum(emis[ys[0]:ys[-1] + 1, xs[0]:xs[-1] + 1], col_g[idx][:, None] * cov[None, :])
def bow_wave(img, sh, t, L_, scale=1.0):
    te = t - sh.rel - L_['lag']; Ld = head_d(te)
    if Ld is None: return img
    F = L_['S'] + sh.d * Ld; rng = np.random.default_rng(L_['seed'] + int(t * 100))
    n = np.array([-sh.d[1], sh.d[0]])
    for side in (-1, 1):
        for k in range(44):
            back = rng.uniform(0, 0.45) * H * scale; out = (0.05 + back / H * 0.5) * H * scale * rng.uniform(0.6, 1.2)
            up = rng.uniform(0, 0.25) * H * scale * (1 - back / (0.45 * H * scale))
            p = F - sh.d * back + n * side * out + np.array([0, -up])
            r = rng.uniform(1.4, 3.4) * scale if k % 3 else rng.uniform(7, 14) * scale
            x0, x1, y0, y1 = bbox([p], r * 2 + 2)
            if x1 <= x0 or y1 <= y0: continue
            yy, xx = np.mgrid[y0:y1, x0:x1].astype(np.float32); d2 = (xx - p[0]) ** 2 + (yy - p[1]) ** 2
            sub = img[y0:y1, x0:x1]
            if k % 3: img[y0:y1, x0:x1] = over(sub, np.array([0.22, 0.19, 0.16]), (d2 < r * r) * 0.95)
            else: img[y0:y1, x0:x1] = over(sub, np.array([0.40, 0.36, 0.31]), np.exp(-d2 / (r * r)) * 0.45)
    return img
def panel(ang, seed, Tm=0.30, crop=None, scale=1.0):
    sh = Shot(0.0, ang, seed); t = sh.rel + Tm
    img = floor.copy(); img = gouge(img, sh, t)
    emis = np.zeros(img.shape[:2], np.float32)
    lanes = sorted(sh.lanes, key=lambda L_: (L_['S'] + sh.d * head_d(t - sh.rel - L_['lag']))[1])
    isb = [(L_['S'] + sh.d * head_d(t - sh.rel - L_['lag']))[1] < FEET[1] for L_ in lanes]
    behind = [L_ for L_, q in zip(lanes, isb) if q]; front = [L_ for L_, q in zip(lanes, isb) if not q]
    for L_ in behind: img = bow_wave(img, sh, t, L_, scale); fin_slices(img, emis, sh, t, L_, scale)
    fi = ATK[12]; fi = fi[:, ::-1] if sh.face < 0 else fi
    h, w = fi.shape[:2]; img[OY:OY + h, OX:OX + w] = over(img[OY:OY + h, OX:OX + w], fi[..., :3], fi[..., 3])
    for L_ in front: img = bow_wave(img, sh, t, L_, scale); fin_slices(img, emis, sh, t, L_, scale)
    glow = nd.gaussian_filter(emis, 4) * 0.8 + nd.gaussian_filter(emis, 12) * 0.4
    img = add(img, GOLD, glow * 0.7); img = add(img, GOLD2, emis * 0.85)
    out = Image.fromarray((cl(img) * 255).astype(np.uint8))
    return out.crop(crop) if crop else out
shots = [(0, 1, '往右（側面最寬）'), (-145, 2, '往左上（背向鏡頭斜走）'), (90, 3, '往下（朝鏡頭＝刀鋒）'), (-90, 4, '往上（背對鏡頭＝刀鋒）'), (35, 5, '往右下')]
from PIL import ImageFont
FONT = ImageFont.truetype('/usr/share/fonts/opentype/noto/NotoSansCJK-Regular.ttc', 22)
S = Image.new('RGB', (3 * 650, 2 * 500), (20, 20, 20)); dr = ImageDraw.Draw(S)
for i, (ang, sd, name) in enumerate(shots):
    im = panel(ang, sd).resize((650, 500), Image.LANCZOS)
    S.paste(im, (i % 3 * 650, i // 3 * 500)); dr.text((i % 3 * 650 + 8, i // 3 * 500 + 6), name, fill=(255, 255, 0), font=FONT)
z = panel(0, 1, crop=(560, 180, 1300, 640)); S.paste(z.resize((650, 404), Image.LANCZOS), (2 * 650, 500 + 48)); dr.text((2 * 650 + 8, 500 + 52), '往右 放大', fill=(255, 255, 0), font=FONT)
S.save(f'TempImage/bloodline_Feralborn_fx/claw/out/fin_static_{V}.jpg', quality=90)
print('ok')
