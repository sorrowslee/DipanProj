# 芬里爾專武 v9：「疊層鯊魚鰭衝擊波」靜態定型圖（2026-12-22 作者：不是扁平刀身，是數片鯊魚鰭疊在一起、有厚度的半透明衝擊波；
# 可以帶點顏色但不要填滿；輪廓＝右邊（前緣）鯊魚鰭的大弧、左邊（尾巴）有波動）。從 repo 根目錄：python3 tools/art/bloodline_Feralborn/fx/claw_wave_static.py [版本名]
# 一道＝ Layers 片鰭沿「垂直前進方向」排開（中間最大、兩側小而淡）＝有厚度；每片用切片法畫（任何方向都對）。
# 外觀：背景被推開（擾動）＋淡淡的煙色＋前緣金光＋內部平行前緣的衝擊波紋＋波浪尾緣的淡光。
import sys, numpy as np
from PIL import Image, ImageDraw, ImageFont
from scipy import ndimage as nd
V = sys.argv[1] if len(sys.argv) > 1 else 'v9'
MODE = sys.argv[2] if len(sys.argv) > 2 else 'dirs'
src = open('tools/art/bloodline_Feralborn/fx/claw_sim2.py', encoding='utf-8').read().split("if __name__ == '__main__':")[0]
sys.argv = ['x', V]; exec(src)
P.update(Spacing=0.46, GouW=0.085, Ember=0.0)
FIN = dict(H=1.00, L=1.05, Thick=0.40, Layers=21, TailAmp=0.13, TailWaves=2.3, Tint=0.020, Refract=7.0, Fill=(0.92, 0.94, 0.97), Rim=(0.95, 0.97, 1.0), EdgeLine=0.0, TailLine=0.0)   # TailLine：波浪尾緣那條淡光（作者 2026-12-22：也拿掉）   # EdgeLine：前緣那條亮線（作者 2026-12-22：拿掉）
NS, NHh = 200, 170
def profile(t, seed, j):
    """一片鰭在 (s, y) 的外觀；s：−1＝最後、0＝前緣根部；y：0＝地面、1＝鰭尖高度。j＝第幾層（0＝中間）"""
    s = np.linspace(-1, 0, NS)[None, :].repeat(NHh, 0); y = np.linspace(1, 0, NHh)[:, None].repeat(NS, 1)
    ph = seed * 1.7 + j * 0.9
    # 前緣：外凸大弧（從前方地面彎上去到後上方的鰭尖）
    sL = -1 + 0.93 * np.sqrt(np.clip(1 - y ** 2, 0, 1)) + 0.07
    # 尾緣：從鰭尖往下的波浪（越往下擺幅越大），動起來時往下流
    tail = FIN['TailAmp'] * np.sin(2 * np.pi * (FIN['TailWaves'] * y) + t * 12 + ph) * (0.35 + 0.65 * (1 - y))
    sT = -0.96 + tail
    inside = (s <= sL) & (s >= sT) & (y <= 1)
    dL = (sL - s) / 0.05; dT = (s - sT) / 0.05
    soft = np.clip(np.minimum(dL, dT), 0, 1)
    # 內部衝擊波紋：跟前緣平行的弧線（以前緣弧的「距離」當等高線），往後擴散
    rr = np.sqrt((s + 1 - 0.07) ** 2 / 0.93 ** 2 + y ** 2)      # 1＝前緣、越小越內
    rip = np.clip(np.sin(2 * np.pi * (rr * 6.0 + t * 3.0 + j * 0.13)) - 0.55, 0, 1) * 2.2 * inside * np.clip((1 - rr) * 4, 0, 1)
    A = inside * soft * FIN['Tint'] * (1.0 - 0.6 * np.clip(1 - rr, 0, 1)) * (FIN.get('Base', 1.0) + FIN.get('TopGain', 0.0) * y)   # 上濃下淡（作者 2026-12-22）   # 煙色：前緣附近略濃、裡面很淡
    rim = np.exp(-dL ** 2 / 0.6) * inside * (0.35 + 0.65 * y ** 1.2)       # 前緣金光，越高越亮
    trail = np.exp(-dT ** 2 / 1.2) * inside * 0.45                          # 波浪尾緣淡光
    tip = np.exp(-(((s + 0.93) / 0.05) ** 2 + ((y - 1) / 0.05) ** 2)) * 0.9
    ctr = 1.0 if j == 0 else 0.07                                          # 金光只有中間那片是實的，其他片很淡＝不會變成一排肋骨
    gold = np.clip((rim + tip) * ctr * FIN['EdgeLine'] + rip * 0.04, 0, 1.4); silver = np.clip(trail * (1.6 if j == 0 else 0.25) * FIN['TailLine'] + rip * 0.06, 0, 1)
    dens = inside * soft * (0.6 + 0.4 * np.clip(rr, 0, 1))                 # 擾動強度
    return A, gold, silver, dens
def fin_layers(sh, t, L_, scale, bufs, pass_):
    te = t - sh.rel - L_['lag']; Ld = head_d(te)
    if Ld is None: return
    img, emisG, emisS, D = bufs
    nL = FIN['Layers']; Thick = FIN['Thick'] * H * scale
    dx, dy = sh.d; n = np.array([-dy, dx])
    F0 = L_['S'] + sh.d * Ld
    items = []
    for jj in range(nL):
        j = jj - nL // 2; k = max(0.35, np.sqrt(max(0.0, 1 - (j / (nL // 2 + 0.5)) ** 2)))   # 橫切面呈橢圓：中間最大、兩側收小＝有體積
        prof = profile(t, L_['seed'], j)
        Hf = FIN['H'] * H * scale * k; Lf = FIN['L'] * H * scale * k
        F = F0 + n * (j / max(1, nL // 2)) * Thick / 2 - sh.d * (1 - k) * Lf * 0.55   # 外層小一點、往後縮＝前緣收成一個圓頭的體積
        ss = np.linspace(-1, 0, NS)
        for c in range(NS):
            items.append((F[1] + dy * ss[c] * Lf, F, Hf, Lf, c, prof, k))
    items.sort(key=lambda q: q[0])
    wcol = max(abs(n[0]) * Thick / nL * 1.3, abs(dx) * FIN['L'] * H * scale / NS * 1.4, 1.5)
    for depth, F, Hf, Lf, c, prof, k in items:
        A, gold, silver, dens = prof
        ss = -1 + c / (NS - 1)
        sx = F[0] + dx * ss * Lf; by = F[1] + dy * ss * Lf; top = by - Hf
        y0, y1 = int(np.floor(top)), int(np.ceil(by)); x0, x1 = int(np.floor(sx - wcol / 2)) - 1, int(np.ceil(sx + wcol / 2)) + 1
        if x1 <= 0 or x0 >= FW or y1 <= 0 or y0 >= FH: continue
        ys = np.arange(max(0, y0), min(FH, y1)); xs = np.arange(max(0, x0), min(FW, x1))
        if len(ys) == 0 or len(xs) == 0: continue
        idx = np.clip(((ys + 0.5 - top) / Hf * (NHh - 1)).astype(int), 0, NHh - 1)
        cov = np.clip(wcol / 2 + 0.5 - np.abs(xs + 0.5 - sx), 0, 1)[None, :]
        Y = slice(ys[0], ys[-1] + 1); X = slice(xs[0], xs[-1] + 1)
        if pass_ == 0:
            D[Y, X] = np.maximum(D[Y, X], dens[idx, c][:, None] * cov * k * FIN.get('DensMul', 1.0))
        else:
            a = A[idx, c][:, None] * cov
            img[Y, X] = img[Y, X] * (1 - a[..., None]) + np.array(FIN['Fill']) * a[..., None]
            emisG[Y, X] = np.maximum(emisG[Y, X], gold[idx, c][:, None] * cov * (0.55 + 0.45 * k))
            emisS[Y, X] = np.maximum(emisS[Y, X], silver[idx, c][:, None] * cov * k)
def panel(ang, seed, Tm=0.30, crop=None, scale=1.0):
    sh = Shot(0.0, ang, seed); t = sh.rel + Tm
    img = floor.copy(); img = gouge(img, sh, t)
    fi = ATK[12]; fi = fi[:, ::-1] if sh.face < 0 else fi; h, w = fi.shape[:2]
    def hero(im): im[OY:OY + h, OX:OX + w] = over(im[OY:OY + h, OX:OX + w], fi[..., :3], fi[..., 3]); return im
    lanes = sorted(sh.lanes, key=lambda L_: (L_['S'] + sh.d * head_d(t - sh.rel - L_['lag']))[1])
    isb = [(L_['S'] + sh.d * head_d(t - sh.rel - L_['lag']))[1] < FEET[1] for L_ in lanes]
    emG = np.zeros(img.shape[:2], np.float32); emS = np.zeros_like(emG); D = np.zeros_like(emG)
    # 先畫在角色之後的；擾動要抓「已畫好的畫面」，所以後方的衝擊波在角色之前算擾動、前方的在角色之後算
    def do(group, im):
        nonlocal emG, emS
        Dg = np.zeros_like(D)
        for L_ in group: fin_layers(sh, t, L_, scale, (im, emG, emS, Dg), 0)
        Dg = nd.gaussian_filter(Dg, 2.0)
        if Dg.max() > 0:
            hx = (ln(T4, XXg, YYg, o=(3, 5)) - 0.5) * 2 * FIN['Refract'] * Dg; hy = (ln(T4, XXg, YYg, o=(77, 13)) - 0.5) * 2 * FIN['Refract'] * Dg
            im = np.dstack([nd.map_coordinates(im[..., c], [np.clip(YYg + hy, 0, FH - 1), np.clip(XXg + hx, 0, FW - 1)], order=1) for c in range(3)])
        for L_ in group: fin_layers(sh, t, L_, scale, (im, emG, emS, Dg), 1)
        for L_ in group: im = bow(im, sh, t, L_, scale)
        return im
    img = do([L_ for L_, q in zip(lanes, isb) if q], img)
    img = hero(img)
    img = do([L_ for L_, q in zip(lanes, isb) if not q], img)
    RIM = np.array(FIN['Rim'])
    img = add(img, RIM * 0.8, nd.gaussian_filter(emG, 4) * 0.5 + nd.gaussian_filter(emG, 12) * 0.25); img = add(img, RIM, emG * 0.6)
    img = add(img, np.array([0.80, 0.82, 0.88]), emS * 0.35)
    out = Image.fromarray((cl(img) * 255).astype(np.uint8))
    return out.crop(crop) if crop else out
YYg, XXg = np.mgrid[0:FH, 0:FW].astype(np.float32)
def bow(img, sh, t, L_, scale):
    te = t - sh.rel - L_['lag']; Ld = head_d(te); F = L_['S'] + sh.d * Ld; rng = np.random.default_rng(L_['seed'] + 3)
    n = np.array([-sh.d[1], sh.d[0]])
    for side in (-1, 1):
        for k in range(40):
            back = rng.uniform(0, 0.5) * H; out = (0.09 + back / H * 0.5) * H * rng.uniform(0.6, 1.2)
            up = rng.uniform(0, 0.22) * H * (1 - back / (0.5 * H))
            p = F - sh.d * back + n * side * out + np.array([0, -up]); r = rng.uniform(1.4, 3.4) if k % 3 else rng.uniform(7, 14)
            x0, x1, y0, y1 = bbox([p], r * 2 + 2)
            if x1 <= x0 or y1 <= y0: continue
            yy, xx = np.mgrid[y0:y1, x0:x1].astype(np.float32); d2 = (xx - p[0]) ** 2 + (yy - p[1]) ** 2
            if k % 3: img[y0:y1, x0:x1] = over(img[y0:y1, x0:x1], np.array([0.22, 0.19, 0.16]), (d2 < r * r) * 0.95)
            else: img[y0:y1, x0:x1] = over(img[y0:y1, x0:x1], np.array([0.40, 0.36, 0.31]), np.exp(-d2 / (r * r)) * 0.45)
    return img
FONT = ImageFont.truetype('/usr/share/fonts/opentype/noto/NotoSansCJK-Regular.ttc', 22)
if MODE == 'colors':
    COLS = [('白', (0.92, 0.94, 0.97)), ('淡金', (1.0, 0.84, 0.50)), ('冰藍', (0.62, 0.84, 1.0)), ('暗紫', (0.62, 0.42, 0.95)),
            ('血紅', (0.95, 0.30, 0.28)), ('灰黑', (0.18, 0.17, 0.20)), ('青綠', (0.45, 0.95, 0.75)), ('銀灰', (0.75, 0.78, 0.82))]
    S = Image.new('RGB', (4 * 560, 2 * 380), (20, 20, 20)); dr = ImageDraw.Draw(S)
    for i, (nm, c) in enumerate(COLS):
        FIN['Fill'] = c; FIN['Tint'] = 0.020 if nm != '灰黑' else 0.035
        im = panel(0, 1, crop=(560, 150, 1300, 610)).resize((560, 348), Image.LANCZOS)
        S.paste(im, (i % 4 * 560, i // 4 * 380 + 32)); dr.text((i % 4 * 560 + 8, i // 4 * 380 + 2), nm, fill=(255, 255, 0), font=FONT)
    S.save(f'TempImage/bloodline_Feralborn_fx/claw/out/wave_colors_{V}.jpg', quality=90); print('ok'); sys.exit()
FONT = ImageFont.truetype('/usr/share/fonts/opentype/noto/NotoSansCJK-Regular.ttc', 22)
shots = [(0, 1, '往右（側面）'), (-145, 2, '往左上'), (90, 3, '往下（朝鏡頭）'), (-90, 4, '往上（背對鏡頭）'), (35, 5, '往右下')]
S = Image.new('RGB', (3 * 650, 2 * 500), (20, 20, 20)); dr = ImageDraw.Draw(S)
for i, (ang, sd, name) in enumerate(shots):
    S.paste(panel(ang, sd).resize((650, 500), Image.LANCZOS), (i % 3 * 650, i // 3 * 500)); dr.text((i % 3 * 650 + 8, i // 3 * 500 + 4), name, fill=(255, 255, 0), font=FONT)
z = panel(0, 1, crop=(560, 150, 1300, 610)); S.paste(z.resize((650, 404), Image.LANCZOS), (2 * 650, 548)); dr.text((2 * 650 + 8, 552), '往右 放大', fill=(255, 255, 0), font=FONT)
S.save(f'TempImage/bloodline_Feralborn_fx/claw/out/wave_static_{V}.jpg', quality=90)
print('ok')
