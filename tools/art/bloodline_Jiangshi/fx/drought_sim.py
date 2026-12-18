# 旱魃三階特效「旱災」模擬（2026-12-18）：腳下龜裂焦土＋身體裂縫脈動＋火星。
# （第一版還有熱浪，作者實機後拿掉；走路時裂縫不發光、站定後才熱出金光——同日第二版）
# 用法：python3 drought_sim.py <Hanba 序列圖根目錄> <輸出資料夾> [idle|walk|walkstop]
# 一律在 1 倍（序列圖 256 格）座標下算，最後放大 2 倍輸出 GIF。
import sys, os, math, numpy as np
from PIL import Image, ImageFilter
SEQ, OUT = sys.argv[1], sys.argv[2]
MODE = sys.argv[3] if len(sys.argv) > 3 else 'idle'
rng = np.random.default_rng(7)

W, H = (380, 270) if MODE == 'idle' else (620, 270)
WALK_SECS = 2.0 if MODE == 'walkstop' else None   # walkstop：先走 2 秒再停下
FPS, SECS = 12, (4.5 if MODE == 'walkstop' else 4.0)
NF = int(FPS * SECS)

# ── 參數（之後對應到元件／shader 的 Inspector 欄位）──
BODY_H = 176                 # 旱魃 idle 可見身高（px，1 倍）
CRACK_RX = 0.62 * BODY_H     # 腳下焦土橢圓半徑（橫）
CRACK_RY = CRACK_RX * 0.45   # 俯視壓扁
CELL = 0.09 * BODY_H         # 龜裂塊大小（2026-12-18 作者嫌太密：11px → 0.09 身高）
FINE_W, FINE_S = 0.2, 0.5    # 細裂紋強度／大小（原 0.45／0.45）
PULSE_T = 2.4                # 脈動週期（秒）
RIPPLE_T = 1.6               # 由腳往外的熱波週期
TRAIL_DECAY = 1.4            # 走路留下的焦土幾秒冷卻
GLOW_HEAT_UP = 0.8           # 站定後金光淡入（秒）
GLOW_COOL = 0.15             # 一走動金光熄掉（秒）
EMBER_RATE = 14              # 火星／秒
LAVA = np.array([255, 120, 30], float)
LAVA_HOT = np.array([255, 210, 120], float)

def load(act):
    d = os.path.join(SEQ, act)
    fs = sorted(f for f in os.listdir(d) if f.endswith('.png'))
    return [np.asarray(Image.open(os.path.join(d, f)).convert('RGBA')).astype(float) for f in fs]

def feet(a):
    al = a[..., 3] > 128; ys, xs = np.nonzero(al); y1 = ys.max()
    band = al[y1 - 12:y1 + 1]; cols = np.nonzero(band.any(0))[0]
    return (cols.min() + cols.max()) / 2, y1

def crack_mask(a):
    r, g, b, al = [a[..., i] for i in range(4)]
    hot = (al > 128) & (r > 140) & (r - b > 90) & (g > 30) & (r >= g)
    maroon = (al > 128) & (r > 60) & (r <= 140) & (r - g > 40)
    lum = (r + g + b) / 3; sat = np.max(a[..., :3], -1) - np.min(a[..., :3], -1)
    skin = (al > 128) & (lum > 105) & (sat < 45)
    sk = Image.fromarray((skin * 255).astype(np.uint8)).filter(ImageFilter.MaxFilter(5))
    near = np.asarray(sk) > 0
    return (hot | (maroon & near)).astype(float), hot.astype(float)

# ── 地面：暗灰褐石地 ──
def value_noise(w, h, s, seed):
    r = np.random.default_rng(seed); gw, gh = int(w / s) + 3, int(h / s) + 3
    g = r.random((gh, gw)); im = Image.fromarray((g * 255).astype(np.uint8)).resize((int(gw * s), int(gh * s)), Image.BICUBIC)
    return np.asarray(im).astype(float)[:h, :w] / 255
gx = np.arange(W)[None, :].repeat(H, 0).astype(float); gy = np.arange(H)[:, None].repeat(W, 1).astype(float)
n = 0.6 * value_noise(W, H, 18, 1) + 0.4 * value_noise(W, H, 5, 2)
ground = np.stack([46 + 26 * n, 42 + 22 * n, 38 + 18 * n], -1)

# ── 龜裂（世界座標的 Voronoi：F2−F1 小＝裂縫）──
pts = np.stack([rng.uniform(-20, W + 20, 900), rng.uniform(-20, H + 20, 900) * 1.0], 1)
# 俯視：y 方向壓扁 → 用 y/0.55 算距離，裂塊看起來是躺在地上
def voronoi_edges(cell):
    k = int((W + 40) * (H / 0.55 + 40) / (cell * cell))
    p = np.stack([rng.uniform(-20, W + 20, k), rng.uniform(-20, H / 0.55 + 20, k)], 1)
    yy = gy / 0.55
    d1 = np.full((H, W), 1e9); d2 = np.full((H, W), 1e9)
    for px, py in p:
        d = np.hypot(gx - px, yy - py)
        m = d < d1; d2 = np.where(m, d1, np.minimum(d2, d)); d1 = np.where(m, d, d1)
    return d2 - d1
E1 = voronoi_edges(CELL); E2 = voronoi_edges(CELL * FINE_S)
crack = np.clip(1 - E1 / 1.6, 0, 1) + FINE_W * np.clip(1 - E2 / 1.0, 0, 1)
crack = np.clip(crack, 0, 1)
plate = value_noise(W, H, 6, 9)   # 乾土塊的明暗
edge_n = 0.6 * value_noise(W, H, 14, 11) + 0.4 * value_noise(W, H, 6, 12)

def smooth(e0, e1, x): t = np.clip((x - e0) / (e1 - e0), 0, 1); return t * t * (3 - 2 * t)

frames = []
heat = np.zeros((H, W))   # 0~1：這塊地被烤乾的程度（走路時會留下來再慢慢冷卻）
embers = []               # [x, y, vx, vy, life, age]
acts = {'idle': load('idle'), 'walk': load('walk')}
masks = {k: [crack_mask(a) for a in v] for k, v in acts.items()}
glow_amt = 0.0

for fi in range(NF):
    t = fi / FPS
    moving = MODE == 'walk' or (MODE == 'walkstop' and t < WALK_SECS)
    act = 'walk' if moving else 'idle'
    a = acts[act][fi % len(acts[act])]; cm, hm = masks[act][fi % len(acts[act])]
    fx, fy = feet(a)
    if MODE == 'idle': px, py = W / 2, H - 40
    elif MODE == 'walk': px, py = 90 + (W - 180) * (t / SECS), H - 40
    else: px, py = 90 + (W - 260) * (min(t, WALK_SECS) / WALK_SECS), H - 40
    glow_amt = max(0.0, glow_amt - 1 / (FPS * GLOW_COOL)) if moving else min(1.0, glow_amt + 1 / (FPS * GLOW_HEAT_UP))
    ga = glow_amt * glow_amt * (3 - 2 * glow_amt)   # SmoothStep
    ox, oy = int(round(px - fx)), int(round(py - fy))

    # 焦土熱度：腳下橢圓蓋章，其餘冷卻
    r = np.hypot((gx - px) / CRACK_RX, (gy - py) / CRACK_RY)
    r = r + 0.32 * (edge_n - 0.5)          # 邊緣用雜訊打散，不要一個硬圓盤
    stamp = 1 - smooth(0.35, 1.0, r)
    heat = np.maximum(heat * math.exp(-1 / (FPS * TRAIL_DECAY)), stamp)

    pulse = 0.5 + 0.5 * math.sin(2 * math.pi * t / PULSE_T)
    ripple = 0.55 + 0.45 * np.sin(2 * math.pi * (t / RIPPLE_T) - r * 5.0)
    img = ground.copy()
    # 乾裂土色（偏橙褐、發白），隨熱度淡入
    dry = np.stack([92 + 30 * plate, 70 + 20 * plate, 50 + 14 * plate], -1)
    da = smooth(0.05, 0.7, heat)[..., None] * 0.8
    img = img * (1 - da) + dry * da
    # 裂縫：先挖黑，再在熱的地方發岩漿光
    ca = (crack * smooth(0.1, 0.5, heat))[..., None]
    img = img * (1 - 0.85 * ca)
    # 金光只看目前腳下那圈（足跡只有裂痕），再乘站定程度
    glow = crack * smooth(0.35, 1.0, stamp) ** 1.5 * (0.35 + 0.65 * pulse) * ripple * ga
    gb = np.asarray(Image.fromarray((np.clip(glow, 0, 1) * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(2.2))).astype(float) / 255
    img += LAVA[None, None] * (glow[..., None] * 0.75 + gb[..., None] * 0.4)
    img += (LAVA_HOT - LAVA)[None, None] * (glow[..., None] ** 2) * 0.5
    # 角色影子
    sh = np.exp(-(((gx - px) / 26) ** 2 + ((gy - py) / 7) ** 2))[..., None]
    img *= 1 - 0.45 * sh

    # 角色
    ch = np.zeros((H, W, 4)); y0, x0 = max(0, oy), max(0, ox)
    y1, x1 = min(H, oy + 256), min(W, ox + 256)
    ch[y0:y1, x0:x1] = a[y0 - oy:y1 - oy, x0 - ox:x1 - ox]
    al = ch[..., 3:4] / 255
    img = img * (1 - al) + ch[..., :3] * al

    # 身體裂縫脈動（跟地面同一顆心跳）
    m = np.zeros((H, W)); m[y0:y1, x0:x1] = cm[y0 - oy:y1 - oy, x0 - ox:x1 - ox]
    mb = np.asarray(Image.fromarray((m * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(1.6))).astype(float) / 255
    bp = 0.15 + 0.85 * pulse
    # 序列圖自己有胸口發光：原本就亮的像素少加一點，免得過曝
    base_l = np.max(img, -1, keepdims=True) / 255
    img += LAVA[None, None] * (m[..., None] * 0.45 * bp + mb[..., None] * 0.35 * bp) * (1 - 0.7 * base_l)

    # 火星：從腳下焦土與身上裂縫冒出、往上飄
    for _ in range(np.random.poisson(EMBER_RATE / FPS)):
        if rng.random() < 0.6:
            if rng.random() >= glow_amt: continue   # 焦土的火星只有站定才冒（跟金光同進退）
            ang = rng.uniform(0, 2 * math.pi); rr = rng.uniform(0, 0.8)
            ex, ey = px + math.cos(ang) * rr * CRACK_RX, py + math.sin(ang) * rr * CRACK_RY
        else:
            ys, xs = np.nonzero(m > 0)
            if len(xs) == 0: continue
            k = rng.integers(len(xs)); ex, ey = xs[k], ys[k]
        embers.append([ex, ey, rng.uniform(-4, 4), -rng.uniform(14, 26), rng.uniform(0.9, 1.7), 0.0])
    alive = []
    for e in embers:
        e[5] += 1 / FPS
        if e[5] > e[4]: continue
        e[0] += (e[2] + 6 * math.sin(e[5] * 5 + e[1])) / FPS; e[1] += e[3] / FPS
        k = e[5] / e[4]; col = LAVA_HOT * (1 - k) + np.array([200, 40, 10]) * k
        xi, yi = int(e[0]), int(e[1])
        if 0 <= xi < W - 1 and 0 <= yi < H - 1:
            img[yi, xi] += col * (1 - k) * 1.1
            img[yi, xi + 1] += col * (1 - k) * 0.5; img[yi + 1, xi] += col * (1 - k) * 0.5
        alive.append(e)
    embers = alive

    out = Image.fromarray(np.clip(img, 0, 255).astype(np.uint8)).resize((W * 2, H * 2), Image.NEAREST)
    frames.append(out)

os.makedirs(OUT, exist_ok=True)
p = os.path.join(OUT, f'drought_{MODE}.gif')
frames[0].save(p, save_all=True, append_images=frames[1:], duration=int(1000 / FPS), loop=0)
frames[NF // 4].save(os.path.join(OUT, f'drought_{MODE}_still.png'))
print('寫出', p, len(frames), '幀')
