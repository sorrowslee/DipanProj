# 芬里爾三階特效「大氅化狼」模擬預覽（2026-12-22）。從 repo 根目錄執行：python3 tools/art/bloodline_Feralborn/fx/wolf_sim.py [版本名]
# 素材：TempImage/bloodline_Feralborn_fx/src/wolf_gpt_v1_b.png（低吼）＋ wolf_gpt_v2_roar.png（同一張改頭：仰天怒吼；胸口以下重疊 99.5%）
# 時間軸：大氅尾端湧起長出狼（尾→頭）→ 金眼點燃 → 低吼停留 → 蓄力往後縮 → 換怒吼圖、往前上衝、震動、鬃毛往後炸、嘴前吼聲波紋、金眼爆亮
#        → 吼完由頭往尾散回大氅（金眼最後熄）。
# 地板＝遊戲截圖、角色依遊戲大小（Cain 截圖身高約 230px）。sRGB 混色，只供看感覺。
import sys, glob, os, numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage as nd
V = sys.argv[1] if len(sys.argv) > 1 else 'v3'
W = 'TempImage/bloodline_Feralborn_fx/'
os.makedirs(W + 'out', exist_ok=True)
# ---------- 狼貼圖（兩張同一個裁切框） ----------
def load(p):
    s = np.asarray(Image.open(p).convert('RGB')).astype(np.float32); r, g, b = s[..., 0], s[..., 1], s[..., 2]
    al = np.clip((130 - (np.minimum(r, b) - g)) / 70, 0, 1)
    rgb = s.copy(); rgb[..., 0] = np.where(r - g > 60, r, np.minimum(r, g + 22)); rgb[..., 2] = np.minimum(b, g + 26)  # 去洋紅溢色（嘴的紅保留）
    eye = ((r - b > 70) & (r > 120) & (b < 120) & (g < r) & (g > 0.55 * r) & (al > 0.5)).astype(np.float32)          # 金眼（排除紅嘴）
    eye = (nd.gaussian_filter(eye, 1.2) > 0.25).astype(np.float32)
    mouth = ((r > 120) & (g < 0.45 * r) & (b < 0.6 * r) & (al > 0.5))
    if mouth.sum() > 200:                                         # 怒吼圖：嘴裡的牙／舌反光不算眼睛
        eye *= ~nd.binary_dilation(mouth, iterations=30)
    return rgb, al, eye, mouth
Ss, As, Es, _ = load(W + 'src/wolf_gpt_v1_b.png')
Sr, Ar, Er, Mr = load(W + 'src/wolf_gpt_v2_roar.png')
U = (As > 0.4) | (Ar > 0.4); ys, xs = np.nonzero(U)
x0, x1, y0, y1 = xs.min() - 10, xs.max() + 10, ys.min() - 10, ys.max() + 10
TH0 = y1 - y0; SC = 512 / TH0; TW = round((x1 - x0) * SC); TH = 512
def prep(rgb, al):
    t = np.dstack([rgb, al * 255])[y0:y1, x0:x1].astype(np.uint8)
    return np.asarray(Image.fromarray(t, 'RGBA').resize((TW, TH), Image.LANCZOS)).astype(np.float32) / 255
def prep1(m):
    return np.asarray(Image.fromarray((m[y0:y1, x0:x1] * 255).astype(np.uint8)).resize((TW, TH), Image.LANCZOS)).astype(np.float32) / 255
TEX_S, TEX_R = prep(Ss, As), prep(Sr, Ar)
EYE_S, EYE_R = prep1(Es), prep1(Er)
my_, mx_ = np.nonzero(Mr[y0:y1, x0:x1]); MOUTH = ((mx_.mean()) * SC / TW, (my_.mean()) * SC / TH)   # 嘴（uv）
print('tex', TW, TH, 'mouth uv %.2f %.2f' % MOUTH, 'eyes', int(EYE_S.sum()), int(EYE_R.sum()))
u = np.linspace(0, 1, TW)[None, :].repeat(TH, 0); v = np.linspace(0, 1, TH)[:, None].repeat(TW, 1)
G = np.clip(0.62 * (1 - v) + 0.38 * u, 0, 1)                    # 生長座標：0＝左下鬃尾（大氅端），1＝頭
def vnoise(h, w, cell, seed):
    rr = np.random.default_rng(seed).random((h // cell + 3, w // cell + 3)).astype(np.float32)
    return nd.zoom(rr, cell, order=3)[:h, :w]
NZ = 0.6 * vnoise(TH, TW, 24, 1) + 0.4 * vnoise(TH, TW, 7, 2); NZ = (NZ - NZ.min()) / (NZ.max() - NZ.min())
HEADW = np.clip((G - 0.55) / 0.3, 0, 1)                          # 頭頸區（怒吼時鬃毛往後炸的權重）
# ---------- 場景 ----------
floor = np.asarray(Image.open('TempImage/remake_Cain/fx/ingame_pool_v2.png').convert('RGB').crop((1010, 210, 1510, 660))).astype(np.float32) / 255
FH, FW = floor.shape[:2]
K = 1.75; FEET = (250, 395)
idle = [np.asarray(Image.open(f).convert('RGBA').resize((round(256 * K),) * 2, Image.LANCZOS)).astype(np.float32) / 255
        for f in sorted(glob.glob('TempImage/remake_Feralborn_seq/final/Fenrir/idle/*.png'))]
OX, OY = FEET[0] - round(128 * K), FEET[1] - round(193 * K)
CH = 129 * K
P = dict(WolfH=1.30, AnchorX=-0.80, AnchorY=-0.02, BodyAlpha=0.68, Rim=0.30, Dark=0.80, Gamma=1.25)
T = dict(RISE0=0.3, RISE1=1.2, EYE0=1.05, EYE1=1.35, WIND0=1.9, ROAR=2.15, ROAR1=3.15, DIS0=3.25, DIS1=4.25, END=4.8)
def over(dst, img, x, y):
    h, w = img.shape[:2]; xa, ya = max(0, x), max(0, y); xb, yb = min(dst.shape[1], x + w), min(dst.shape[0], y + h)
    if xb <= xa or yb <= ya: return
    s = img[ya - y:yb - y, xa - x:xb - x]; a = s[..., 3:4]
    dst[ya:yb, xa:xb] = dst[ya:yb, xa:xb] * (1 - a) + s[..., :3] * a
def add(dst, img, x, y, col):
    h, w = img.shape[:2]; xa, ya = max(0, x), max(0, y); xb, yb = min(dst.shape[1], x + w), min(dst.shape[0], y + h)
    if xb <= xa or yb <= ya: return
    dst[ya:yb, xa:xb] = np.clip(dst[ya:yb, xa:xb] + img[ya - y:yb - y, xa - x:xb - x, None] * np.array(col)[None, None], 0, 1)
cl = lambda t: np.clip(t, 0, 1)
ease = lambda t: 1 - (1 - cl(t)) ** 3
def back(t, s=1.7): t = cl(t) - 1; return 1 + (s + 1) * t ** 3 + s * t ** 2
sm = lambda a, b, x: cl((x - a) / (b - a)) ** 2 * (3 - 2 * cl((x - a) / (b - a)))
def state(t):
    """動作參數：roar＝換怒吼圖權重、dx/dy/scale＝整隻位移縮放（× 角色高）、flare＝鬃毛往後炸、shake＝震動、eye＝金眼亮度"""
    p = (t - T['RISE0']) / (T['RISE1'] - T['RISE0'])
    s = 0.94 + 0.06 * ease(p); dx = 0; dy = (1 - ease(p)) * 0.12
    w = sm(T['WIND0'], T['ROAR'], t) * (1 - sm(T['ROAR'], T['ROAR'] + 0.12, t))          # 蓄力：往後下縮
    dx -= 0.035 * w; dy += 0.02 * w; s -= 0.025 * w
    r = sm(T['ROAR'] - 0.04, T['ROAR'] + 0.06, t)                                      # 換圖（很快，被動作蓋過）
    k = back((t - T['ROAR']) / 0.28) * (1 - sm(T['ROAR1'] - 0.25, T['ROAR1'] + 0.1, t)) if t > T['ROAR'] else 0
    dx += 0.05 * k; dy -= 0.04 * k; s += 0.07 * k                                       # 往前上衝＋放大
    flare = k
    shake = np.exp(-max(0, t - T['ROAR']) / 0.35) * (t > T['ROAR']) * (t < T['ROAR1'])
    dx += 0.008 * shake * np.sin(t * 97); dy += 0.006 * shake * np.sin(t * 131 + 1)
    eye = sm(T['EYE0'], T['EYE1'], t) * (1 - sm(T['DIS0'] + 0.45, T['DIS0'] + 0.8, t))
    eye *= 1 + 0.8 * np.exp(-max(0, t - T['ROAR']) / 0.4) * (t > T['ROAR'])
    return r, dx, dy, s, flare, eye
def wolf_layer(t):
    if t < T['RISE0'] or t > T['DIS1'] + 0.1: return None
    p = (t - T['RISE0']) / (T['RISE1'] - T['RISE0']); q = (t - T['DIS0']) / (T['DIS1'] - T['DIS0'])
    r, dx, dy, s, flare, eye = state(t)
    sway = 5 * np.sin(2 * np.pi * 0.55 * t + v * 5.5) * (1 - G) ** 1.5
    blow = flare * (14 * HEADW * (0.6 + 0.8 * NZ) + 4 * np.sin(t * 40 + v * 20) * HEADW)   # 頭頸鬃毛被吼勁往後吹
    flow = 0
    if q > 0:
        front = (1 - G) + (NZ - 0.5) * 0.35
        flow = cl(q * 1.35 - front) * 60
    mx = np.clip(u * (TW - 1) + sway + blow + flow * 0.8, 0, TW - 1); my = np.clip(v * (TH - 1) - flow * 0.6 + blow * 0.3, 0, TH - 1)
    def samp(tex): return np.dstack([nd.map_coordinates(tex[..., c], [my, mx], order=1) for c in range(tex.shape[2])])
    img = samp(TEX_S) * (1 - r) + samp(TEX_R) * r if 0 < r < 1 else samp(TEX_R if r >= 1 else TEX_S)
    e1 = nd.map_coordinates(EYE_S, [my, mx], order=1) * (1 - r) + nd.map_coordinates(EYE_R, [my, mx], order=1) * r
    a = img[..., 3] * P['BodyAlpha']
    if p < 1: a *= sm(-0.06, 0.06, p * 1.3 - (G + (NZ - 0.5) * 0.3))
    if q > 0: a *= 1 - sm(-0.05, 0.12, q * 1.35 - ((1 - G) + (NZ - 0.5) * 0.35))
    img[..., 3] = a
    img[..., :3] = cl(img[..., :3]) ** P['Gamma'] * P['Dark']
    return img, e1, eye, dx, dy, s, r
def rings(t):
    """嘴前吼聲波紋：三道往前上擴散的弧，越外越淡"""
    out = []
    for i in range(5):
        tt = t - T['ROAR'] - 0.04 - i * 0.11
        if 0 <= tt <= 0.5: out.append((ease(tt / 0.5), (1 - tt / 0.5) ** 1.5))
    return out
def frame(t):
    out = floor.copy()
    fi = idle[int(t * 12) % len(idle)]
    L = wolf_layer(t)
    if L:
        img, e1, eye, dx, dy, s, r = L
        Hw = P['WolfH'] * CH * s; sc = Hw / TH
        size = (round(TW * sc), round(Hw))
        wi = np.asarray(Image.fromarray((cl(img) * 255).astype(np.uint8), 'RGBA').resize(size, Image.LANCZOS)).astype(np.float32) / 255
        ax = FEET[0] + (P['AnchorX'] + dx) * CH; ay = FEET[1] + (P['AnchorY'] + dy) * CH
        x, y = int(ax), int(ay - wi.shape[0])
        if P['Rim'] > 0:
            add(out, cl(nd.gaussian_filter(wi[..., 3], 3) * 1.6 - wi[..., 3]) * (1 - wi[..., 3] / P['BodyAlpha']) * P['Rim'], x, y, (0.62, 0.64, 0.70))   # 只在輪廓外（同遊戲 shader）
        over(out, wi, x, y)
        if eye > 0:
            ec = np.asarray(Image.fromarray((cl(e1) * 255).astype(np.uint8)).resize(size, Image.LANCZOS)).astype(np.float32) / 255
            add(out, nd.gaussian_filter(ec, 3 + 2 * (eye > 1)) * 5 * min(eye, 1.8) * 0.9, x, y, (1.0, 0.62, 0.12))
            add(out, ec * min(eye, 1), x, y, (1.0, 0.85, 0.45))
        # 吼聲波紋
        mxp, myp = x + MOUTH[0] * size[0], y + MOUTH[1] * size[1]
        R = rings(t)
        if R:
            yy, xx = np.mgrid[0:FH, 0:FW]; ddx, ddy = xx - mxp, yy - myp
            dist = np.hypot(ddx, ddy); ang = np.degrees(np.arctan2(-ddy, ddx))       # 0°＝右、90°＝上
            cone = sm(50, 25, np.abs(((ang - 48 + 180) % 360) - 180))               # 朝嘴的方向（右上 48°）、約 ±40° 的扇形
            acc = np.zeros((FH, FW), np.float32)
            for prog, fade in R:
                rad = 6 + prog * 0.6 * CH
                acc += np.exp(-((dist - rad) / (1.5 + 2.5 * prog)) ** 2) * fade * cone * 0.38
            add(out, cl(acc), 0, 0, (0.95, 0.90, 0.80))
    over(out, fi, OX, OY)
    if L: out = haze(out, t, mxp, myp)
    return out
# ---------- 吼叫的熱浪擾動（2026-12-22 作者：熱浪那種、不是報喪女妖的同心波，要劇烈）----------
# 遊戲裡＝畫在最上層的一張方形 sprite，GrabPass 抓已畫好的畫面（地板＋狼＋芬里爾）再把取樣點推開（同 SoundWaveDistort 的做法）。
HZ1 = vnoise(FH * 2, FW * 2, 9, 5) - 0.5; HZ2 = vnoise(FH * 2, FW * 2, 4, 6) - 0.5
HZ1 /= np.abs(HZ1).max(); HZ2 /= np.abs(HZ2).max()
YY, XX = np.mgrid[0:FH, 0:FW].astype(np.float32)
HZ = dict(Strength=9.0, Fine=0.45, Reach=1.15, Cone=62, Dir=48, Flow=180, Rise=60, Decay=0.55)
def haze(img, t, mx, my):
    tt = t - T['ROAR']
    if tt < 0 or tt > (T['ROAR1'] - T['ROAR']) + 0.2: return img
    env = cl(tt / 0.06) * np.exp(-tt / HZ['Decay']) * (1 - sm(T['ROAR1'] - T['ROAR'] - 0.1, T['ROAR1'] - T['ROAR'] + 0.2, tt))
    ddx, ddy = XX - mx, YY - my; dist = np.hypot(ddx, ddy); ang = np.degrees(np.arctan2(-ddy, ddx))
    cone = sm(HZ['Cone'] + 25, HZ['Cone'] - 15, np.abs(((ang - HZ['Dir'] + 180) % 360) - 180))
    front = (0.15 + ease(tt / 0.35) * HZ['Reach']) * CH                  # 擾動區往外推
    rad = sm(front, front * 0.55, dist) * sm(0, 0.06 * CH, dist)
    head = sm(0.45 * CH, 0.1 * CH, dist) * 0.6                          # 嘴邊一圈不論方向都扭
    m = np.maximum(cone * rad, head) * env
    d = np.radians(HZ['Dir']); fx, fy = np.cos(d) * HZ['Flow'] * tt, -np.sin(d) * HZ['Flow'] * tt - HZ['Rise'] * tt   # 紋路順著吼的方向流、往上飄
    def smp(N, ox, oy, k): return nd.map_coordinates(N, [(YY * k - oy) % N.shape[0], (XX * k - ox) % N.shape[1]], order=1)
    dx = (smp(HZ1, fx, fy, 1.0) + HZ['Fine'] * smp(HZ2, fx * 1.6, fy * 1.6, 1.0)) * HZ['Strength'] * m
    dy = (smp(HZ1, fx + 37, fy + 91, 1.0) + HZ['Fine'] * smp(HZ2, fx * 1.6 + 13, fy * 1.6 + 7, 1.0)) * HZ['Strength'] * m
    return np.dstack([nd.map_coordinates(img[..., c], [np.clip(YY + dy, 0, FH - 1), np.clip(XX + dx, 0, FW - 1)], order=1) for c in range(3)])
ts = np.arange(0, T['END'], 1 / 20)
gif = [Image.fromarray((frame(t) * 255).astype(np.uint8)) for t in ts]
gif[0].save(W + f'out/wolf_sim_{V}.gif', save_all=True, append_images=gif[1:], duration=50, loop=0)
keys = [0.2, 0.75, 1.5, 2.1, 2.25, 2.45, 2.8, 3.4, 3.7, 4.1]
S = Image.new('RGB', (5 * FW, 2 * FH)); d = ImageDraw.Draw(S)
for i, t in enumerate(keys):
    S.paste(Image.fromarray((frame(t) * 255).astype(np.uint8)), (i % 5 * FW, i // 5 * FH))
    d.text((i % 5 * FW + 8, i // 5 * FH + 6), f'{t:.2f}s', fill=(255, 255, 0))
S.save(W + f'out/wolf_keys_{V}.jpg', quality=88)
print('ok', len(gif))
