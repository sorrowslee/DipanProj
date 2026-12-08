# 驗證用：把 BloodlineWingGhost.cs（網格）＋ BloodlineWingGhost.shader（逐像素）原封不動翻成 numpy，軟體光柵化，
# 跟 sim_wings.py 的 GIF 並排比對。世界座標＝畫布座標（y 往上）。
# 用法：python3 port_check_wings.py <路西法 idle 第 1 張.png> <wing_black.png> <wing_white.png> out.png [1|-1（面向）] [gif]
import sys, math, numpy as np
from PIL import Image

SPR, WB, WW, OUT = sys.argv[1:5]
FACING = float(sys.argv[5]) if len(sys.argv) > 5 else 1.0
GIF = len(sys.argv) > 6 and sys.argv[6] == 'gif'
rng = np.random.default_rng(3)
R = lambda a, b: float(rng.uniform(a, b))

# ── 元件參數（＝ C# 預設值）──
IntervalMin = 20; AppearTime, ThrustTime, ThrustStagger, ThrustOvershoot, HoldTime = 0.25, 0.40, 0.05, 1.4, 0.45
ScaleTo, Push = 2.0, 0.22; DissolveTime, DissolveStagger = 0.8, 0.25
FeathersPerWing, FeatherLength, LandFadeStart, LandFadeEnd = 26, 0.11, 0.45, 1.3
SimH = 278.0; GlowRadius = 8 / SimH
SLOTS = [(False, (-0.1223, 0.8201), (-0.5108, 0.9712)), (False, (-0.1367, 0.7266), (-0.5324, 0.7410)), (False, (-0.1367, 0.6331), (-0.4892, 0.4317)),
         (True, (0.0791, 0.8201), (0.5036, 0.9640)), (True, (0.0863, 0.7266), (0.5396, 0.7410)), (True, (0.0863, 0.6331), (0.5180, 0.5180))]
ROOT = {False: np.array([46.9, 306.5]), True: np.array([46.9, 302.5])}
TIP = {False: np.array([719.0, 587.0]), True: np.array([725.0, 582.0])}
DissolveStart = AppearTime + ThrustTime + ThrustStagger * 5 + HoldTime

# 羽毛出生點：直接從 C# 檔讀常數表（確保跟遊戲一模一樣）
def load_pts(name):
    import re
    txt = open(__import__('os').environ.get('WING_CS', '../../../../DipanProj_Main/Assets/Scripts/Gacha/BloodlineWingGhost.cs'), encoding='utf-8').read()
    m = re.search(r'static readonly float\[\] ' + name + r' =\s*\{(.*?)\};', txt, re.S)
    v = [float(x.strip().rstrip('f')) for x in m.group(1).replace('\n', ' ').split(',') if x.strip()]
    return np.array(v).reshape(-1, 3)
PTS = {False: load_pts('BlackPts'), True: load_pts('WhitePts')}

# ── 貼圖（v 往上：第 y 列＝圖的 h−1−y 列）──
def load_tex(p):
    a = np.array(Image.open(p).convert('RGBA')).astype(float) / 255
    return a[::-1].copy()          # 翻成 v 往上
TEX = {False: load_tex(WB), True: load_tex(WW)}
TW = {k: (v.shape[1], v.shape[0]) for k, v in TEX.items()}

def sample(white, u, v):
    """雙線性取樣（uv 0~1，clamp）。回傳 (rgb, a)"""
    t = TEX[white]; w, h = TW[white]
    x = np.clip(u, 0, 1) * w - 0.5; y = np.clip(v, 0, 1) * h - 0.5
    x0 = np.clip(np.floor(x).astype(int), 0, w - 1); y0 = np.clip(np.floor(y).astype(int), 0, h - 1)
    x1 = np.clip(x0 + 1, 0, w - 1); y1 = np.clip(y0 + 1, 0, h - 1)
    fx = np.clip(x - x0, 0, 1)[..., None]; fy = np.clip(y - y0, 0, 1)[..., None]
    c = (t[y0, x0] * (1 - fx) + t[y0, x1] * fx) * (1 - fy) + (t[y1, x0] * (1 - fx) + t[y1, x1] * fx) * fy
    return c[..., :3], c[..., 3]

def SS(e0, e1, x): x = min(max((x - e0) / (e1 - e0), 0.0), 1.0); return x * x * (3 - 2 * x)
def EOB(u, k): u = min(max(u, 0.0), 1.0); u1 = u - 1; return 1 + (k + 1) * u1 ** 3 + k * u1 * u1

# ── 畫布 ──
W, Hc = 900, 680; H = SimH; FEET = np.array([450.0, 610.0]); feet_w = np.array([FEET[0], -FEET[1]])
spr = Image.open(SPR).convert('RGBA'); ys = np.nonzero(np.array(spr)[..., 3] > 20)[0]; FOOT = ys.max(); SC = H / (ys.max() - ys.min())
if FACING < 0: spr = spr.transpose(Image.FLIP_LEFT_RIGHT)
spr2 = spr.resize((int(spr.width * SC), int(spr.height * SC)), Image.NEAREST)
SPR_OFF = (int(FEET[0] - spr.width / 2 * SC), int(FEET[1] - FOOT * SC))
def to_world(local): return feet_w + np.array([local[0] * FACING * H, local[1] * H])

# ── BeginShow ──
dis = [DissolveStagger * i / 5 for i in range(6)]; rng.shuffle(dis)
wings = []
for i, (white, r, t) in enumerate(SLOTS):
    idx = rng.permutation(len(PTS[white]))[:FeathersPerWing]
    wings.append(dict(white=white, root=np.array(r), tip=np.array(t), delay=ThrustStagger * i, dis=dis[i], sway=R(0, 6.28),
                      picks=idx, spawned=[False] * FeathersPerWing))
feathers = []

def tex_to_world(w, texel):
    tw, th = TW[w['white']]; root = ROOT[w['white']].copy(); texel = np.array(texel, float)
    if w['mirror']: texel[0] = tw - texel[0]; root[0] = tw - root[0]
    v = (texel - root) * w['scale']; c, s = math.cos(w['ang']), math.sin(w['ang'])
    return w['rootW'] + np.array([v[0] * c - v[1] * s, v[0] * s + v[1] * c])

def update_wings(t):
    for w in wings:
        w['appear'] = SS(0, AppearTime, t)
        u = (t - AppearTime - w['delay']) / ThrustTime
        k = EOB(u, ThrustOvershoot) if u > 0 else 0.0
        dirL = w['tip'] - w['root']; lenL = np.linalg.norm(dirL); dirN = dirL / lenL
        rootL = w['root'] + dirN * Push * k; lenNow = lenL * (1 + (ScaleTo - 1) * k)
        rootW = to_world(rootL); tipW = to_world(rootL + dirN * lenNow)
        w['mirror'] = tipW[0] < rootW[0]
        tw, th = TW[w['white']]; tr = ROOT[w['white']].copy(); tt = TIP[w['white']].copy()
        if w['mirror']: tr[0] = tw - tr[0]; tt[0] = tw - tt[0]
        texAx = tt - tr; wAx = tipW - rootW
        w['ang'] = math.atan2(wAx[1], wAx[0]) - math.atan2(texAx[1], texAx[0])
        w['ang'] += math.radians(2) * math.sin(2.4 * t + w['sway']) * SS(0.3, 1, max(u, 0))
        w['scale'] = np.linalg.norm(wAx) / np.linalg.norm(texAx); w['rootW'] = rootW
        ud = (t - DissolveStart - w['dis']) / DissolveTime
        w['d'] = 1 - min(max(ud, 0), 1) ** 1.3
        w['visible'] = w['appear'] > 0 and w['d'] > 0.01

def spawn(t):
    px = H / SimH
    for w in wings:
        if w['d'] >= 0.999: continue
        P = PTS[w['white']]; tw, th = TW[w['white']]; rootSlot = to_world(w['root'])
        for k, pi in enumerate(w['picks']):
            if w['spawned'][k] or w['d'] >= P[pi, 2]: continue
            w['spawned'][k] = True
            p = tex_to_world(w, (P[pi, 0] * tw, P[pi, 1] * th))
            o = p - rootSlot; o = o / (np.linalg.norm(o) + 1e-9)
            feathers.append(dict(white=w['white'], p=p.copy(),
                                 vel=(o * R(10, 40) + np.array([R(-20, 20), R(10, 45)])) * px,
                                 vt=R(70, 105) * px, sw=R(25, 55) * px, sf=R(0.7, 1.3), sp=R(0, 6.28), rock=R(25, 45), base=R(0, 360),
                                 spin=R(-60, 60), flip=R(0, 6.28), fr=R(2, 4.5), size=R(0.75, 1.2), gy=feet_w[1] - R(-0.12, 0.10) * H,
                                 landed=-1.0, alpha=0.0))

def step(t, dt):
    g = 170 / SimH * H
    for f in feathers:
        if f['landed'] < 0:
            f['alpha'] = min(1, f['alpha'] + dt / 0.1)
            f['vel'][1] = max(f['vel'][1] - g * dt, -f['vt']); f['vel'][0] *= 1 - 1.2 * dt
            f['p'][0] += (f['vel'][0] + f['sw'] * math.sin(6.28 * f['sf'] * t + f['sp'])) * dt
            f['p'][1] += f['vel'][1] * dt
            f['base'] += f['spin'] * dt; f['flip'] += f['fr'] * dt
            if f['p'][1] <= f['gy']: f['p'][1] = f['gy']; f['landed'] = t
        else: f['alpha'] = 1 - SS(LandFadeStart, LandFadeEnd, t - f['landed'])

# 頂點：[x, y, u0x, u0y, u1x, u1y, u2x, u2y, u3(4), color(4)]
def build(t):
    back, front = [], []
    frontLine = feet_w[1] + 0.02 * H
    def add_feather(f, lst):
        wmul = 1.0 if f['white'] else 1.35; fm = 0.45 if f['white'] else 0.65
        if f['landed'] < 0: ang = f['base'] + f['rock'] * math.sin(6.28 * f['sf'] * t + f['sp']); sx, sy = fm + (1 - fm) * abs(math.cos(f['flip'])), 1.0
        else: ang = f['base']; sx, sy = 1.0, 0.5
        r = math.radians(ang); cr, sr = math.cos(r), math.sin(r); L = FeatherLength * H * f['size']
        vs = []
        for c in ((-0.36, -0.58), (0.42, -0.58), (0.42, 0.58), (-0.36, 0.58)):
            x, y = c[0] * sx * wmul * L, c[1] * L
            wp = f['p'] + np.array([x * cr - y * sr, (x * sr + y * cr) * sy])
            vs.append([wp[0], wp[1], c[0], c[1], 0, 0, 1.0 if f['white'] else 0.0, 1, 0, 0, 0, 0, 1, 1, 1, f['alpha']])
        lst.append((vs[0], vs[1], vs[2])); lst.append((vs[0], vs[2], vs[3]))
    for f in feathers:
        if f['alpha'] > 0 and f['gy'] >= frontLine: add_feather(f, back)
    for w in wings:
        if not w['visible']: continue
        tw, th = TW[w['white']]
        rTex = GlowRadius * H / w['scale']; m = rTex * 1.6 + 2
        rt = list(ROOT[w['white']]) + list(TIP[w['white']]); col = [rTex / tw, rTex / th, 0, 1]
        vs = []
        for c in ((-m, -m), (tw + m, -m), (tw + m, th + m), (-m, th + m)):
            wp = tex_to_world(w, c)
            vs.append([wp[0], wp[1], c[0] / tw, c[1] / th, w['d'], w['appear'], 1.0 if w['white'] else 0.0, 0] + rt + col)
        back.append((vs[0], vs[1], vs[2])); back.append((vs[0], vs[2], vs[3]))
    for f in feathers:
        if f['alpha'] > 0 and f['gy'] < frontLine: add_feather(f, front)
    return back, front

# ── shader ──
def lin(c): c = np.array(c, float) / 255; return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)
def srgb(c): c = np.clip(c, 0, 1); return np.where(c <= 0.0031308, c * 12.92, 1.055 * np.power(c, 1 / 2.4) - 0.055)
GLOWB, GLOWW = lin((150, 70, 235)), lin((255, 232, 185))
def frac(x): return x - np.floor(x)
def hash2(x, y): return frac(np.sin(x * 127.1 + y * 311.7) * 43758.5453)
def vnoise2(x, y):
    ix, iy = np.floor(x), np.floor(y); fx, fy = x - ix, y - iy
    ux, uy = fx * fx * (3 - 2 * fx), fy * fy * (3 - 2 * fy)
    a = hash2(ix, iy); b = hash2(ix + 1, iy); c = hash2(ix, iy + 1); d = hash2(ix + 1, iy + 1)
    return (a * (1 - ux) + b * ux) * (1 - uy) + (c * (1 - ux) + d * ux) * uy
def wing_alpha(white, u, v, d, rt):
    inb = (u >= 0) & (u <= 1) & (v >= 0) & (v <= 1)
    _, a = sample(white, u, v); a = np.where(inb, a, 0)
    if d < 0.999:
        tw, th = TW[white]; px, py = u * tw, v * th; ax = rt[2:] - rt[:2]
        uu = ((px - rt[0]) * ax[0] + (py - rt[1]) * ax[1]) / (ax ** 2).sum()
        a = np.where(uu >= d + 0.16 * (vnoise2(px / 6, py / 6) - 0.5), 0, a)
    return a
def frag_wing(att):
    white = att[..., 4].flat[0] > 0.5
    u, v = att[..., 0], att[..., 1]; d = att[..., 2].flat[0]; appear = att[..., 3].flat[0]
    rt = att[..., 6:10].reshape(-1, 4)[0]; Rr = att[..., 10:12].reshape(-1, 2)[0]
    inb = (u >= 0) & (u <= 1) & (v >= 0) & (v <= 1)
    rgb, _ = sample(white, u, v)
    rgb = lin(rgb * 255)
    a = wing_alpha(white, u, v, d, rt) * inb
    gc = GLOWW if white else GLOWB
    if d < 0.999:
        tw, th = TW[white]; px, py = u * tw, v * th; ax = rt[2:] - rt[:2]
        uu = ((px - rt[0]) * ax[0] + (py - rt[1]) * ax[1]) / (ax ** 2).sum()
        nearF = np.clip(1 - np.abs(uu - d) / 0.12, 0, 1) * (a > 0)
        rgb = rgb * (1 - 0.6 * nearF[..., None]) + gc * 0.6 * nearF[..., None]
    ka = a * appear * (0.50 if white else 0.62)
    s = np.zeros_like(u)
    for k in range(12):
        an = k * 0.5235988; o = np.array([math.cos(an), math.sin(an)])
        s += wing_alpha(white, u + o[0] * Rr[0], v + o[1] * Rr[1], d, rt) * 0.5 / 12
        s += wing_alpha(white, u + o[0] * Rr[0] * 0.5, v + o[1] * Rr[1] * 0.5, d, rt) * 0.5 / 12
    g = np.clip(np.clip(s * 1.6, 0, 1) * appear * (0.55 if white else 0.85) * (1 - a * appear), 0, 1)
    col = rgb * ka[..., None] + gc * (g * (1 - ka))[..., None]
    A = ka + g * (1 - ka)
    return col, A
C = lambda *c: np.array(c, float) / 255
FB = dict(fill=C(80, 68, 74), lit=C(108, 94, 102), edge=C(34, 28, 34), shaft=C(124, 104, 136), split=C(58, 48, 56), halo=C(150, 80, 235))
FWc = dict(fill=C(240, 234, 224), edge=C(186, 172, 152), shaft=C(200, 184, 158), split=C(210, 200, 186))
def CX(ys): return 0.05 * np.sin(np.pi * ys)
def PROF(ys): return np.sin(np.pi * np.power(np.clip((ys - 0.13) / 0.87, 0, 1), 0.6)) * (1 - 0.35 * ys)
def vane(x, y):
    ys = y + 0.5; ok = (ys >= 0.13) & (ys <= 1)
    cx, pr = CX(ys), PROF(ys)
    return np.where(ok, np.minimum(x - (cx - 0.13 * pr), (cx + 0.19 * pr) - x), -1.0)
def segd(x, y, a, b):
    pax, pay = x - a[0], y - a[1]; bax, bay = b[0] - a[0], b[1] - a[1]
    h = np.clip((pax * bax + pay * bay) / (bax * bax + bay * bay), 0, 1)
    return np.hypot(pax - bax * h, pay - bay * h)
def frag_feather(att, fw):
    white = att[..., 4].flat[0] > 0.5
    x, y = att[..., 0], att[..., 1]; alpha = att[..., 13]
    vd = vane(x, y)
    if white: halo = np.zeros_like(x)
    else:
        q = np.clip((vane(x / 1.1, y / 1.04) + 0.14) / 0.20, 0, 1); halo = 0.60 * 0.3 * q * q * (3 - 2 * q)
    P = FWc if white else FB
    col = np.zeros(x.shape + (3,)); a = np.zeros_like(x)
    inn = vd > 0
    fill = np.broadcast_to(P['fill'], col.shape).copy()
    if not white:
        m = x > CX(y + 0.5) + 0.02; fill[m] = P['lit']
    sd = np.minimum(np.minimum(segd(x, y, (0.05, -0.08), (0.22, 0.02)), segd(x, y, (0.05, 0.12), (0.22, 0.22))), segd(x, y, (0.04, 0.05), (-0.08, 0.13)))
    fill[sd < fw * 0.8] = P['split']
    fill[vd < fw] = P['edge']
    col[inn] = fill[inn]; a[inn] = 1
    shd = np.minimum(segd(x, y, (0, -0.5), (0.05, 0)), segd(x, y, (0.05, 0), (0, 0.42)))
    ms = shd < fw * 0.65; col[ms] = P['shaft']; a[ms] = 1
    ka = a * alpha; ha = halo * alpha
    hc = lin(C(150, 80, 235) * 255) if not white else np.zeros(3)
    out = lin(col * 255) * ka[..., None] + hc * (ha * (1 - ka))[..., None]
    return out, ka + ha * (1 - ka)

def raster(img, tris):
    for tri in tris:
        P = np.array([[t_[0], -t_[1]] for t_ in tri]); A = np.array([t_[2:] for t_ in tri])
        x0, y0 = np.floor(P.min(0)).astype(int); x1, y1 = np.ceil(P.max(0)).astype(int)
        x0, y0 = max(x0, 0), max(y0, 0); x1, y1 = min(x1, W - 1), min(y1, Hc - 1)
        if x1 < x0 or y1 < y0: continue
        den = (P[1, 1] - P[2, 1]) * (P[0, 0] - P[2, 0]) + (P[2, 0] - P[1, 0]) * (P[0, 1] - P[2, 1])
        if abs(den) < 1e-9: continue
        gx, gy = np.meshgrid(np.arange(x0, x1 + 1) + 0.5, np.arange(y0, y1 + 1) + 0.5)
        l0 = ((P[1, 1] - P[2, 1]) * (gx - P[2, 0]) + (P[2, 0] - P[1, 0]) * (gy - P[2, 1])) / den
        l1 = ((P[2, 1] - P[0, 1]) * (gx - P[2, 0]) + (P[0, 0] - P[2, 0]) * (gy - P[2, 1])) / den
        l2 = 1 - l0 - l1
        m = (l0 >= -1e-6) & (l1 >= -1e-6) & (l2 >= -1e-6)
        if not m.any(): continue
        att = l0[..., None] * A[0] + l1[..., None] * A[1] + l2[..., None] * A[2]
        if tri[0][7] > 0.5:
            M = np.array([[P[1, 0] - P[0, 0], P[2, 0] - P[0, 0]], [P[1, 1] - P[0, 1], P[2, 1] - P[0, 1]]])
            grad = np.linalg.inv(M).T @ np.stack([A[1] - A[0], A[2] - A[0]], 0)
            fw = max(abs(grad[0, 0]) + abs(grad[1, 0]), 1e-4)
            col, al = frag_feather(att, fw)
        else:
            col, al = frag_wing(att)
        al = np.where(m, al, 0)[..., None]; col = np.where(m[..., None], col, 0)
        reg = img[y0:y1 + 1, x0:x1 + 1]
        reg[:] = col + reg * (1 - al)            # premultiplied（線性空間）

def render(t):
    back, front = build(t)
    img = np.ones((Hc, W, 3)) * lin((46, 44, 48))
    raster(img, back)
    im = Image.fromarray((srgb(img) * 255).astype(np.uint8)).convert('RGBA'); im.alpha_composite(spr2, SPR_OFF)
    img = lin(np.array(im.convert('RGB')).astype(float))
    raster(img, front)
    return Image.fromarray((srgb(img) * 255).astype(np.uint8))

dt = 1 / 20
if GIF:
    frames = []; t = 0.0; total = DissolveStart + DissolveStagger + DissolveTime + 4.2
    while t <= total:
        update_wings(t); spawn(t); step(t, dt); frames.append(render(t)); t += dt
    frames[0].save(OUT, save_all=True, append_images=frames[1:], duration=50, loop=0); print('gif', len(frames)); sys.exit(0)

pick = [0.15, AppearTime + 0.15, AppearTime + ThrustTime + 0.3, DissolveStart + 0.3, DissolveStart + 0.7, DissolveStart + 1.5, DissolveStart + 2.6, DissolveStart + 3.8]
shots = {}; t = 0.0
while t <= pick[-1] + 1e-6:
    update_wings(t); spawn(t); step(t, dt)
    for p in pick:
        if abs(t - p) < dt / 2 and p not in shots: shots[p] = render(t)
    t += dt
tw, th = W // 2, Hc // 2; sh = Image.new('RGB', (tw * 4, th * 2))
for k, p in enumerate(pick): sh.paste(shots[p].resize((tw, th), Image.LANCZOS), ((k % 4) * tw, (k // 4) * th))
sh.save(OUT); shots[pick[2]].save(OUT.replace('.png', '_hold.png')); shots[pick[5]].save(OUT.replace('.png', '_fall.png'))
print('ok')
