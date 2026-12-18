# 旱魃專武「岩漿柱」模擬（2026-12-18）：出拳 → 沿出拳方向一根根岩漿柱從地底衝出。
# 每根：地面鼓起破口 → 猛衝高（頂端噴濺）→ 柱內熔岩往上湧、邊緣晃動 → 頂先垮、整柱崩回地面 → 攤成岩漿池 → 冷卻成龜裂黑殼。
# 用法：python3 lava_pillar_sim.py <Hanba 序列圖根目錄> <輸出資料夾>
# 全部在 1 倍（角色序列圖 256 格）座標算，最後放大 2 倍（像素感）輸出 GIF。
import sys, os, math, numpy as np
from PIL import Image, ImageFilter
SEQ, OUT = sys.argv[1], sys.argv[2]
rng = np.random.default_rng(3)

W, H = 1180, 640
FPS, SECS = 15, 5.2
OUT_SCALE = 1                # 畫面大，輸出不放大（GIF 才不會太肥）
NF = int(FPS * SECS)

# ── 參數（之後對應到 GroundSpikeTable 式的一張表）──
BODY_H = 176.0
PILLAR_H = 2.0 * BODY_H      # 柱高（隨機 ±15%；作者 2026-12-18：兩倍角色高）
PILLAR_W = None              # 柱子半寬（px）：下面量完角色寬再填＝角色可見寬（全寬＝兩倍角色寬，作者 2026-12-18）
STEP = 230.0                 # 每隔多遠冒一組（＝TrailStep；柱子全寬約 180，留一點縫）
WAVE_SPEED = 300.0           # 往前推的速度（px/秒，＝那顆看不見的子彈速度；作者：放慢、要有破壞力）
COUNT = (1, 1)               # 每點幾根（柱子變粗，一點一根就夠滿）
SPREAD = 12.0                # 一組裡散開（垂直於前進方向，px）
T_BULGE, T_RISE, T_HOLD, T_FALL = 0.14, 0.24, 0.42, 0.45   # 鼓起／衝高／維持／崩塌（秒；作者：冒出放慢，沉重感）
POOL_COOL = 1.6              # 岩漿池冷卻時間常數（秒）
GRAV = 820.0                 # 噴濺顆粒重力（px/秒²）

def smooth(e0, e1, x): t = np.clip((x - e0) / (e1 - e0), 0, 1); return t * t * (3 - 2 * t)
def ease_out_back(t, s=1.6):
    t = min(max(t, 0.0), 1.0) - 1; return 1 + t * t * ((s + 1) * t + s)

# 值雜訊（向量化）
def hash2(ix, iy, seed):
    h = np.sin(ix * 127.1 + iy * 311.7 + seed * 74.7) * 43758.5453
    return h - np.floor(h)
def vnoise(x, y, seed=0.0):
    ix, iy = np.floor(x), np.floor(y); fx, fy = x - ix, y - iy
    ux, uy = fx * fx * (3 - 2 * fx), fy * fy * (3 - 2 * fy)
    a, b = hash2(ix, iy, seed), hash2(ix + 1, iy, seed)
    c, d = hash2(ix, iy + 1, seed), hash2(ix + 1, iy + 1, seed)
    return (a * (1 - ux) + b * ux) * (1 - uy) + (c * (1 - ux) + d * ux) * uy
def fbm(x, y, seed=0.0):
    return 0.55 * vnoise(x, y, seed) + 0.3 * vnoise(x * 2.1, y * 2.1, seed + 3) + 0.15 * vnoise(x * 4.3, y * 4.3, seed + 7)

# 熔岩色帶（heat 0~1，sRGB）
RAMP_X = np.array([0.0, 0.12, 0.28, 0.48, 0.68, 0.86, 1.0])
RAMP_C = np.array([[28, 18, 16], [70, 22, 14], [150, 34, 12], [225, 80, 18], [255, 150, 36], [255, 215, 110], [255, 245, 200]], float)
def ramp(h):
    h = np.clip(h, 0, 1); out = np.zeros(h.shape + (3,))
    for c in range(3): out[..., c] = np.interp(h, RAMP_X, RAMP_C[:, c])
    return out

# 地面
gx = np.arange(W)[None, :].repeat(H, 0).astype(float); gy = np.arange(H)[:, None].repeat(W, 1).astype(float)
gn = 0.6 * vnoise(gx / 18, gy / 18, 1) + 0.4 * vnoise(gx / 5, gy / 5, 2)
ground = np.stack([46 + 26 * gn, 42 + 22 * gn, 38 + 18 * gn], -1)
# 龜裂（Voronoi F2−F1；俯視 y 壓扁）
pts = np.stack([rng.uniform(-20, W + 20, 1400), rng.uniform(-20, H / 0.55 + 20, 1400)], 1)
yy = gy / 0.55; d1 = np.full((H, W), 1e9); d2 = d1.copy()
for px_, py_ in pts:
    d = np.hypot(gx - px_, yy - py_); m = d < d1; d2 = np.where(m, d1, np.minimum(d2, d)); d1 = np.where(m, d, d1)
CRACK = np.clip(1 - (d2 - d1) / 1.4, 0, 1)

# 角色
def load(act):
    d = os.path.join(SEQ, act); fs = sorted(f for f in os.listdir(d) if f.endswith('.png'))
    return [np.asarray(Image.open(os.path.join(d, f)).convert('RGBA')).astype(float) for f in fs]
idle, atk = load('idle'), load('attack')
def feet(a):
    al = a[..., 3] > 128; ys, xs = np.nonzero(al); y1 = ys.max()
    cols = np.nonzero(al[y1 - 12:y1 + 1].any(0))[0]; return (cols.min() + cols.max()) / 2, y1
CHAR_X, CHAR_Y = 80, 560
_al = idle[0][..., 3] > 128; _xs = np.nonzero(_al.any(0))[0]
CHAR_WIDTH = float(_xs.max() - _xs.min() + 1)
PILLAR_W = CHAR_WIDTH
T_PUNCH = 0.35                  # 開始出拳
RELEASE = 8                     # 出手幀（表B）
ATK_FPS = 15
T_FIRE = T_PUNCH + (RELEASE - 1) / ATK_FPS

# 排程：沿 +x 一路冒
pillars = []
x = CHAR_X + 190.0
while x < W - 60:
    t0 = T_FIRE + (x - (CHAR_X + 190)) / WAVE_SPEED
    for k in range(rng.integers(COUNT[0], COUNT[1] + 1)):
        pillars.append(dict(x=x + rng.uniform(-6, 6), y=CHAR_Y + rng.uniform(-SPREAD, SPREAD),
                            t0=t0 + rng.uniform(0, 0.05), h=PILLAR_H * rng.uniform(0.85, 1.15),
                            w=PILLAR_W * rng.uniform(0.85, 1.15), seed=rng.uniform(0, 100), sp=False))
    x += STEP
drops, spots, jets, flashes = [], [], [], []   # jets＝頂端炸開的岩漿舌 [x,y,vx,vy,地面Y,age,粗]；flashes＝頂端爆光 [x,y,w,age]   # 噴濺顆粒 [x,y,vx,vy,groundY,life,age]、落地光點 [x,y,age]

def pillar_state(p, t):
    """回傳 (柱高, 寬倍率, 頂端噴濺強度, 柱溫, 池半徑倍率, 池溫)；None＝還沒開始。"""
    a = t - p['t0']
    if a < 0: return None
    tb, tr, th = T_BULGE, T_BULGE + T_RISE, T_BULGE + T_RISE + T_HOLD
    tf = th + T_FALL
    pool_r = min(1.0, a / (T_BULGE + 0.05)) * 0.8 + 0.8 * smooth(th, tf + 0.1, a)
    pool_T = 1.0 if a < tf else math.exp(-(a - tf) / POOL_COOL)
    if a < tb:   return (6.0 * a / tb, 0.9, 0.0, 0.85, pool_r, pool_T)
    if a < tr:   k = (a - tb) / T_RISE; return (p['h'] * ease_out_back(k), 1.0, 1.0 - k * 0.3, 1.0, pool_r, pool_T)
    if a < th:   return (p['h'] * (1 + 0.04 * math.sin(a * 23 + p['seed'])), 1.0, 0.35, 0.95, pool_r, pool_T)
    if a < tf:   k = (a - th) / T_FALL; return (p['h'] * (1 - k) ** 1.6, 1.0 + 0.7 * k, 0.2 * (1 - k), 0.95 - 0.35 * k, pool_r, pool_T)
    return (0.0, 1.7, 0.0, 0.0, pool_r, pool_T)

def draw_pool(img, glow_add, p, r_mul, T, t):
    ws = p['w'] / 17.0                                   # 紋理尺度跟著柱寬走（兩倍角色那麼粗時紋路才不會變細碎）
    rx, ry = p['w'] * 1.45 * r_mul, p['w'] * 1.45 * r_mul * 0.38
    if rx < 1 or T < 0.02: return
    x0, x1 = int(max(0, p['x'] - rx * 1.4)), int(min(W, p['x'] + rx * 1.4 + 1))
    y0, y1 = int(max(0, p['y'] - ry * 1.6)), int(min(H, p['y'] + ry * 1.6 + 1))
    sx, sy = gx[y0:y1, x0:x1], gy[y0:y1, x0:x1]
    r = np.hypot((sx - p['x']) / rx, (sy - p['y']) / ry) + 0.35 * (vnoise(sx / (7 * ws), sy / (7 * ws), p['seed']) - 0.5)
    m = 1 - smooth(0.75, 1.0, r)
    if not m.any(): return
    flow = fbm(sx * 0.09 / ws + t * 0.6, sy * 0.15 / ws, p['seed'])
    finep = fbm(sx * 0.1 + t * 0.8, sy * 0.17, p['seed'] + 21)
    molten = ramp(0.45 + 0.35 * flow + 0.3 * (finep - 0.5) - 0.25 * r)
    crust = np.stack([34 + 0 * sx, 24 + 0 * sx, 21 + 0 * sx], -1) * (0.8 + 0.4 * vnoise(sx / 4, sy / 4, p['seed'] + 9))[..., None]
    cg = CRACK[y0:y1, x0:x1] * (1 - smooth(0.2, 0.9, r)) * min(1.0, T * 1.6)
    crust = crust + ramp(0.55 + 0.25 * flow)[..., :] * cg[..., None] * 0.9
    mt = smooth(0.55, 0.95, T)
    col = crust * (1 - mt) + molten * mt
    sub = img[y0:y1, x0:x1]
    img[y0:y1, x0:x1] = sub * (1 - m[..., None]) + col * m[..., None]
    glow_add[y0:y1, x0:x1] += m * (0.35 * mt + 0.15 * T)

def draw_pillar(img, glow_add, p, hc, wmul, splash, temp, t):
    if hc < 0.5: return
    w = p['w'] * wmul
    x0, x1 = int(max(0, p['x'] - w * 3.2)), int(min(W, p['x'] + w * 3.2 + 1))   # 底部外擴＋鼓脹最寬約 2.5 倍，框要夠大（不然會切出直邊）
    y0, y1 = int(max(0, p['y'] - hc - w * 2.0)), int(min(H, p['y'] + 2))
    if x1 <= x0 or y1 <= y0: return
    sx, sy = gx[y0:y1, x0:x1], gy[y0:y1, x0:x1]
    dx = sx - p['x']; v = (p['y'] - sy) / max(hc, 1)          # 0＝地面、1＝柱頂
    vc = np.clip(v, 0, 1)
    ws = p['w'] / 17.0
    # 寬度：底部外擴、往上收；一團團鼓脹沿柱子往上跑（液體在湧）；邊緣小抖動
    bulge = (fbm(vc * 2.6 - t * 3.2, p['seed'] * 0.1, p['seed']) - 0.5) * 2
    jitter = (vnoise(sy * 0.22 / ws + t * 14, p['seed'], p['seed'] + 1) - 0.5) * 2
    fine_edge = (fbm(sy * 0.09 + t * 5, p['seed'] + 2, p['seed'] + 3) - 0.5) * 2   # 不放大的邊緣小起伏（固定像素尺度；逐行亂跳會變掃描線鋸齒）
    hw = w * (1.0 - 0.38 * vc) * (1 + 0.9 * np.clip(1 - v * 5, 0, 1) ** 2) * (1 + 0.28 * bulge + 0.07 * jitter) + 3.5 * fine_edge
    # 柱頂不做圓頭：頂緣中間高兩邊低、再用雜訊撕成參差的噴口（像岩漿噴泉往上噴散）
    uu = np.clip(np.abs(dx) / np.maximum(hw, 1), 0, 1.5)
    vtop = 1 - 0.22 * uu ** 2 + 0.11 * (vnoise(dx * 0.33 / ws + p['seed'], t * 11, 6) - 0.5) * 2
    body = (np.abs(dx) < hw) & (v >= 0) & (v <= vtop)
    # 衝高那一下：柱頂炸開一叢不規則的噴濺（只在 splash 大時才有，之後就沒有頭）（衝高時鼓最大），邊緣用雜訊打散
    hr = w * 0.62 * (1.05 + 0.75 * splash)   # 柱頂一團只比柱頂寬一點（不要香菇帽）
    cy = p['y'] - hc
    ang = np.arctan2(sy - cy, dx)
    crown = 1 + 0.55 * (fbm(np.cos(ang) * 2.2 + p['seed'], np.sin(ang) * 2.2 + t * 7, 4) - 0.5) * 2
    head = np.zeros_like(body)   # 第四版拿掉柱頂那團（看起來像平底圓盤），衝高的噴發感交給噴濺顆粒
    mask = body | head
    if not mask.any(): return
    u = np.clip(np.abs(dx) / np.maximum(hw, 1), 0, 1.3)
    flow = fbm(dx * 0.10 / ws, (sy + t * 300 * ws) * 0.045 / ws, p['seed'])          # 往上湧的熔岩
    streak = fbm(dx * 0.22 / ws, (sy + t * 300 * ws) * 0.018 / ws, p['seed'] + 5)    # 縱向拉長的暗殼紋
    heat = 0.08 + (1 - u ** 2) * 0.58 + (flow - 0.5) * 0.85 + (streak - 0.5) * 0.8   # 暗殼紋加重：看得出是黏稠岩漿、不是火
    # 細紋：不跟柱寬放大（固定像素尺度），柱子再大近看都有熔岩質感、不會糊（2026-12-18 作者：放大後很粗糙）
    fine = fbm(dx * 0.11, (sy + t * 320) * 0.05, p['seed'] + 11)
    fine2 = fbm(dx * 0.32, (sy + t * 320) * 0.028, p['seed'] + 13)
    heat = heat + (fine - 0.5) * 0.42 + (fine2 - 0.5) * 0.25
    dh = np.hypot(dx / hr, (sy - cy) / hr)
    heat = np.where(head & ~body, 0.62 + 0.45 * (flow - 0.5) + 0.25 * (streak - 0.5) - 0.35 * smooth(0.6, 1.1, dh), heat)
    heat = heat * temp
    heat = heat - 0.45 * smooth(0.72, 1.05, u)                           # 邊緣冷殼
    col = ramp(heat)
    sub = img[y0:y1, x0:x1]
    img[y0:y1, x0:x1] = np.where(mask[..., None], col, sub)
    glow_add[y0:y1, x0:x1] += mask * np.clip(heat - 0.45, 0, 1) * 1.2

frames = []
for fi in range(NF):
    t = fi / FPS
    img = ground.copy()
    glow_add = np.zeros((H, W))
    # 1) 岩漿池（地面層）
    states = []
    for p in pillars:
        s = pillar_state(p, t)
        states.append(s)
        if s: draw_pool(img, glow_add, p, s[4], s[5], t)
    # 落地光點
    for s_ in spots:
        s_[2] += 1 / FPS
        k = s_[2] / 0.9
        if k < 1:
            xi, yi = int(s_[0]), int(s_[1])
            if 0 <= xi < W - 1 and 0 <= yi < H - 1:
                img[yi, xi:xi + 2] = img[yi, xi:xi + 2] * 0.3 + ramp(np.array([0.7 * (1 - k) + 0.1]))[0] * 0.7
    spots = [s_ for s_ in spots if s_[2] < 0.9]
    # 2) 角色＋柱子依腳底 Y 排序
    if t < T_PUNCH: a = idle[int(t * 12) % len(idle)]
    else:
        ai = int((t - T_PUNCH) * ATK_FPS)
        a = atk[ai] if ai < len(atk) else idle[int(t * 12) % len(idle)]
    fx, fy = feet(a)
    items = [(CHAR_Y, 'char', None)] + [(p['y'], 'p', (p, s)) for p, s in zip(pillars, states) if s and s[0] > 0.5]
    items.sort(key=lambda z: z[0])
    for _, kind, data in items:
        if kind == 'char':
            ox, oy = int(round(CHAR_X - fx)), int(round(CHAR_Y - fy))
            ch = np.zeros((H, W, 4)); y0, x0 = max(0, oy), max(0, ox); y1, x1 = min(H, oy + 256), min(W, ox + 256)
            ch[y0:y1, x0:x1] = a[y0 - oy:y1 - oy, x0 - ox:x1 - ox]
            al = ch[..., 3:4] / 255; img = img * (1 - al) + ch[..., :3] * al
        else:
            p, s = data; draw_pillar(img, glow_add, p, s[0], s[1], s[2], s[3], t)
            # 噴濺：衝高時從柱頂噴出、崩塌時從頂端灑落
            a_ = t - p['t0']
            if a_ > T_BULGE + T_RISE * 0.75 and not p.get('burst'):
                # 衝到頂的那一下炸開：中心爆光＋一叢往上外甩的岩漿舌（會畫出拖尾、受重力落下、落地留光點）
                p['burst'] = True
                top = p['y'] - p['h'] * 1.02
                flashes.append([p['x'], top, p['w'], 0.0])
                n = rng.integers(16, 24)
                for i in range(n):
                    ang = math.radians(-90 + rng.uniform(-62, 62))
                    sp = rng.uniform(420, 780) * (1.15 - 0.5 * abs(math.cos(ang + math.pi / 2)))
                    jets.append([p['x'] + rng.uniform(-0.4, 0.4) * p['w'], top + rng.uniform(0, 6), math.cos(ang) * sp, math.sin(ang) * sp,
                                 p['y'] + rng.uniform(-30, 30), 0.0, rng.uniform(5.0, 9.0)])
            if T_BULGE < a_ < T_BULGE + T_RISE + 0.04 and not p['sp']:
                p['sp'] = True
                for _ in range(rng.integers(6, 10)):
                    drops.append([p['x'] + rng.uniform(-p['w'], p['w']), p['y'] - p['h'] * 0.95, rng.uniform(-95, 95),
                                  -rng.uniform(100, 240), p['y'] + rng.uniform(-12, 12), 0.0, 1 + (rng.random() < 0.3)])
                for _ in range(rng.integers(3, 5)):   # 破土時底部往兩側濺
                    drops.append([p['x'] + rng.uniform(-p['w'], p['w']), p['y'] - 4, rng.choice([-1, 1]) * rng.uniform(60, 130),
                                  -rng.uniform(50, 110), p['y'] + rng.uniform(-8, 8), 0.0, 1])
            if a_ > T_BULGE + T_RISE + T_HOLD and not p.get('sp2'):
                p['sp2'] = True
                for _ in range(rng.integers(3, 6)):
                    drops.append([p['x'] + rng.uniform(-p['w'], p['w']), p['y'] - p['h'] * 0.85, rng.uniform(-60, 60),
                                  -rng.uniform(20, 80), p['y'] + rng.uniform(-10, 10), 0.0, rng.integers(1, 3)])
    # 2b) 頂端爆光：一團白黃的光球迅速脹大、轉橘、淡掉（0.18 秒）
    for f in flashes:
        f[3] += 1 / FPS
        k = f[3] / 0.18
        if k >= 1: continue
        r0 = f[2] * (0.42 + 0.7 * k)
        x0, x1 = int(max(0, f[0] - r0 - 2)), int(min(W, f[0] + r0 + 3)); y0, y1 = int(max(0, f[1] - r0 - 2)), int(min(H, f[1] + r0 * 0.9 + 3))
        if x1 > x0 and y1 > y0:
            sx, sy = gx[y0:y1, x0:x1], gy[y0:y1, x0:x1]
            ang = np.arctan2(sy - f[1], sx - f[0])
            edge = 1 + 0.25 * (vnoise(np.cos(ang) * 2 + f[0], np.sin(ang) * 2 + k * 3, 8) - 0.5) * 2
            d = np.hypot(sx - f[0], (sy - f[1]) / 1.05) / max(r0, 1) / edge
            m = d < 1
            # 純加亮（淡出時只是變暗消失，不留褐色殘影）：中心白黃、往外轉橘、邊緣柔
            fall = np.clip(1 - d, 0, 1) ** 1.3 * (1 + 0.3 * (fbm(sx * 0.15, sy * 0.15 - k * 4, 9) - 0.5))
            inten = fall * (1 - k) ** 1.2
            col = ramp(0.55 + 0.45 * np.clip(fall * 1.4, 0, 1))
            img[y0:y1, x0:x1] += col * inten[..., None] * 0.95
            glow_add[y0:y1, x0:x1] += m * (1 - k) * 1.3
    flashes = [f for f in flashes if f[3] < 0.18]
    # 2c) 岩漿舌：粗的拖尾線段（舊位置→新位置），越飛越細越暗，落地留光點＋碎成小滴
    alive = []
    for j in jets:
        j[5] += 1 / FPS; j[0] += j[2] / FPS; j[3] += GRAV * 0.9 / FPS; j[1] += j[3] / FPS
        ox_, oy_ = j[0] - j[2] * 0.075, j[1] - j[3] * 0.075   # 拖尾＝0.075 秒前的位置（比一格長，速度感）
        if j[1] >= j[4] and j[3] > 0:
            spots.append([j[0], j[4], 0.0]); spots.append([j[0] + 2, j[4] + 1, 0.1])
            continue
        th = max(1.4, j[6] * 1.3 * (1 - j[5] * 0.8))
        hcol = max(0.35, 0.95 - j[5] * 0.8)
        n = 12
        for q in range(n + 1):
            tq = q / n
            px_, py_ = ox_ + (j[0] - ox_) * tq, oy_ + (j[1] - oy_) * tq
            rr = th * (0.55 + 0.45 * tq)          # 頭粗尾細
            xa, xb = int(max(0, px_ - rr)), int(min(W, px_ + rr + 1)); ya, yb = int(max(0, py_ - rr)), int(min(H, py_ + rr + 1))
            if xb <= xa or yb <= ya: continue
            sx, sy = gx[ya:yb, xa:xb], gy[ya:yb, xa:xb]
            m = np.hypot(sx - px_, sy - py_) <= rr
            img[ya:yb, xa:xb] = np.where(m[..., None], ramp(np.array([hcol * (0.75 + 0.25 * tq)]))[0], img[ya:yb, xa:xb])
            glow_add[ya:yb, xa:xb] += m * 0.35 * hcol
        alive.append(j)
    jets = alive
    # 3) 噴濺顆粒
    alive = []
    for d in drops:
        d[5] += 1 / FPS; d[0] += d[2] / FPS; d[3] += GRAV / FPS; d[1] += d[3] / FPS
        if d[1] >= d[4] and d[3] > 0: spots.append([d[0], d[4], 0.0]); continue
        xi, yi = int(d[0]), int(d[1])
        sz = int(d[6])
        if 0 <= xi < W - 3 and 0 <= yi < H - 3:
            c = ramp(np.array([max(0.3, 0.92 - d[5] * 0.7)]))[0]
            img[yi:yi + sz + 1, xi:xi + sz + 1] = c
            glow_add[yi, xi] += 0.5 * sz
        alive.append(d)
    drops = alive
    # 4) 光暈（四分之一解析度模糊後加回去）：亮的地方往周圍地面染橘
    small = Image.fromarray((np.clip(glow_add, 0, 1) * 255).astype(np.uint8)).resize((W // 4, H // 4), Image.BILINEAR)
    small = small.filter(ImageFilter.GaussianBlur(3)).resize((W, H), Image.BILINEAR)
    g = np.asarray(small).astype(float) / 255
    img += np.array([255, 110, 30])[None, None] * g[..., None] * 0.55
    frames.append(Image.fromarray(np.clip(img, 0, 255).astype(np.uint8)).resize((W * OUT_SCALE, H * OUT_SCALE), Image.NEAREST))

os.makedirs(OUT, exist_ok=True)
p = os.path.join(OUT, 'lava_pillar.gif')
frames[0].save(p, save_all=True, append_images=frames[1:], duration=int(1000 / FPS), loop=0)   # GIF 只有 256 色：只拿來看節奏
os.makedirs(os.path.join(OUT, 'lava_frames'), exist_ok=True)
for _i, _f in enumerate(frames): _f.save(os.path.join(OUT, 'lava_frames', f'{_i:03d}.png'))   # 全彩逐格（轉 MP4 用）
for _i in (24, 40):   # 全彩 PNG 對照（GIF 只有 256 色，大面積漸層會被抖色成顆粒）
    frames[_i].save(os.path.join(OUT, f'lava_pillar_f{_i}.png'))
print('寫出', p, len(frames), '幀；出手時間', round(T_FIRE, 2), '秒；柱數', len(pillars))
