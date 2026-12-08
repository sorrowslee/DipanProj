# ⚠ 這是第一版（2026-12-08 早上）的快速預覽：尾巴造型已過期（作者：太像白色的海帶），只有花瓣與時間軸還算數。
#   現行造型與 GIF 一律用同資料夾的 port_check.py（遊戲版 C#＋shader 逐行翻成 numpy、逐像素畫；加 gif 參數輸出整段）。
# 九尾天狐三階特效模擬：九條實體狐尾從背後開屏成大半圓 → 從尾尖往根崩解成櫻花瓣 → 花瓣落到腳底地面後淡出。
# 用法：python3 sim_tails.py <九尾天狐 idle 第 1 張.png> out.gif [contact.png]
# 遊戲版＝Scripts/Gacha/BloodlineFoxTail.cs ＋ Resources/Shaders/BloodlineFoxTail.shader（數值逐項照這支；改一邊要兩邊一起改）。
# 這支是「方格拼出來」的快速預覽；要驗證遊戲版算式本身，用同資料夾的 port_check.py（C#＋shader 逐行翻成 numpy、逐像素光柵化）。
# 角色面向右（序列圖原方向）；面向左時整組鏡射。座標：螢幕 y 向下，角度 0＝往前（右）、90＝往上、180＝往後（左）。
import sys, math, numpy as np
from PIL import Image, ImageDraw

SPRITE = sys.argv[1]
OUT = sys.argv[2] if len(sys.argv) > 2 else 'tails.gif'
SHEET = sys.argv[3] if len(sys.argv) > 3 else None

# ── 畫布與角色 ──
SC = 2                                  # 角色圖放大倍數（256 → 512）
W, Hc = 860, 660
BG = (46, 44, 48)
spr = Image.open(SPRITE).convert('RGBA')
a = np.array(spr)[..., 3] > 20
ys, xs = np.nonzero(a)
FOOT_PY, TOP_PY = ys.max(), ys.min()
H = (FOOT_PY - TOP_PY) * SC             # 可見身高（px）
FEET = np.array([W * 0.50, Hc - 70.0])  # 腳底在畫布上的位置
spr2 = spr.resize((spr.width * SC, spr.height * SC), Image.NEAREST)
SPR_OFF = (int(FEET[0] - spr.width / 2 * SC), int(FEET[1] - FOOT_PY * SC))   # 樞軸＝畫布水平中心（同遊戲）
ROOT = FEET + np.array([-0.14 * H, -0.39 * H])   # 後腰（＝元件 RootX −0.14、RootY 0.39）

# ── 尾巴參數（× 身高）──
N_TAIL = 9
L_TAIL = 1.15 * H
W_TAIL = 0.17 * H
ANG = [172 - i * (164 / (N_TAIL - 1)) for i in range(N_TAIL)]   # 172°（背後略低於水平）→ 8°（身前）
START_ANG = 128                         # 原本那叢尾巴的方向
TAIL_DARK = np.array((92, 84, 82), float)
TAIL_MID = np.array((150, 139, 133), float)
TAIL_LIGHT = np.array((222, 211, 201), float)
TAIL_TIP = np.array((240, 234, 226), float)
OUTLINE = (62, 55, 55)
PINK = np.array((246, 182, 202), float)

# ── 時間軸（秒）──
FPS = 20
T0 = 0.4                    # 起始空白
T_OPEN, OPEN_DUR, OPEN_STAG = T0, 0.55, 0.05
T_SHOW = T_OPEN + OPEN_DUR + OPEN_STAG * (N_TAIL - 1)
SHOW_DUR = 1.5
T_DIS = T_SHOW + SHOW_DUR
DIS_DUR = 0.8
DIS_STAG = 0.32             # 九條崩解的先後差（最大）
TOTAL = T_DIS + DIS_DUR + DIS_STAG + 3.4

rng = np.random.default_rng(7)

def ss(e0, e1, x):
    x = np.clip((x - e0) / (e1 - e0), 0, 1); return x * x * (3 - 2 * x)

def ease_out_back(u, k=1.6):
    u = min(max(u, 0.0), 1.0); u1 = u - 1; return 1 + (k + 1) * u1 ** 3 + k * u1 ** 2

def ease_out_cubic(u):
    u = min(max(u, 0.0), 1.0); return 1 - (1 - u) ** 3

def vnoise(x, seed):
    """1D value noise（平滑）"""
    i = np.floor(x).astype(int); f = x - i
    def h(n): return (np.sin((n + seed * 37.1) * 127.1) * 43758.5453) % 1.0
    u = f * f * (3 - 2 * f)
    return h(i) * (1 - u) + h(i + 1) * u

TAILS = []
order = list(range(N_TAIL))
dis_delay = rng.permutation(np.linspace(0, DIS_STAG, N_TAIL))
for i in range(N_TAIL):
    TAILS.append(dict(
        ang=ANG[i], seed=rng.uniform(0, 100),
        open_delay=OPEN_STAG * i,
        dis_delay=dis_delay[i],
        sway_f=rng.uniform(0.55, 0.8), sway_p=rng.uniform(0, 6.28),
        lscale=rng.uniform(0.94, 1.04),
        curl=rng.uniform(0.8, 1.2),
    ))

NS = 110                                 # 沿尾巴的分段
S = np.linspace(0, 1, NS + 1)

def tail_state(tl, t):
    """回傳 (角度, 長度倍率, 崩解前緣 d) 或 None（還沒出現）"""
    u = (t - T_OPEN - tl['open_delay']) / OPEN_DUR
    if u <= 0: return None
    ang = START_ANG + (tl['ang'] - START_ANG) * ease_out_back(u, 1.5)
    lf = 0.12 + 0.88 * ease_out_cubic(u)
    ang += 3.0 * math.sin(6.28 * tl['sway_f'] * t + tl['sway_p']) * ss(0, 1, u)
    ud = (t - T_DIS - tl['dis_delay']) / DIS_DUR
    d = 1.0 - (min(max(ud, 0), 1) ** 1.4)   # 前緣：1 → 0
    return ang, lf, d

def tail_geom(tl, ang, lf, t):
    """中心線與法線（螢幕座標）"""
    side = 1.0 if math.cos(math.radians(ang)) < 0 else -1.0   # 往外彎：背後的往後下、身前的往前下
    vert = abs(math.sin(math.radians(ang)))
    bend = side * (18 * S ** 1.5) * (1 - 0.6 * vert) * tl['curl']
    flick = side * -55 * ss(0.72, 1.0, S) * tl['curl']          # 尾尖捲翹（火焰狀）
    wave = 9 * np.sin(6.28 * (tl['sway_f'] * 1.3 * t) + tl['sway_p'] - 3.2 * S) * S
    theta = np.radians(ang + bend + flick + wave)
    L = L_TAIL * lf * tl['lscale']
    step = L / NS
    dx = np.cos(theta) * step; dy = -np.sin(theta) * step
    px = ROOT[0] + np.concatenate([[0], np.cumsum(dx[:-1])])
    py = ROOT[1] + np.concatenate([[0], np.cumsum(dy[:-1])])
    nx, ny = -np.sin(theta), -np.cos(theta)                      # 左手法線（螢幕座標）
    # 寬度：根細、約 55% 最寬、尾尖收尖；邊緣疊毛簇（abs sin 的火焰狀起伏）
    prof = np.sin(np.pi * np.clip(S ** 0.78, 0, 1)) ** 0.75
    prof = np.maximum(prof, 0.28 * (1 - ss(0.0, 0.15, S)))       # 根部留一點寬（反正被身體蓋住）
    w = W_TAIL * (0.55 + 0.45 * lf) * prof
    tuft_up = 1 + 0.16 * np.abs(np.sin(S * 23 + tl['seed'])) * ss(0.15, 0.4, S)
    tuft_dn = 1 + 0.16 * np.abs(np.sin(S * 19 + tl['seed'] * 1.7)) * ss(0.15, 0.4, S)
    return px, py, nx, ny, w * tuft_up, w * tuft_dn

def draw_tail(dr, tl, geom, d, ssf):
    px, py, nx, ny, wu, wd = geom
    VB = 14
    vs = np.linspace(-1, 1, VB + 1)
    rs = np.random.default_rng(int(tl['seed'] * 1000))
    band_off = np.convolve(rs.uniform(-1, 1, VB + 4), np.ones(3) / 3, 'same')[2:VB + 2]   # 毛束明暗（橫向平滑）
    cell = rs.uniform(0, 1, (VB, NS))                                                    # 每一小格各自碎掉的時機
    JIT = 0.14
    def front(j): return d - JIT * 0.5 if d < 0.999 else 2.0                              # 外框只畫到碎裂帶內側
    kmax = int(np.ceil(min(1.0, d + 0.1) * NS))
    fj = d
    if d <= 0.02: return
    # 外框：依每條帶子各自的前緣
    up = [(px[i] + nx[i] * (wu[i] + 1.6), py[i] + ny[i] * (wu[i] + 1.6)) for i in range(min(kmax, NS) + 1) if S[i] < front(VB - 1)]
    dn = [(px[i] - nx[i] * (wd[i] + 1.6), py[i] - ny[i] * (wd[i] + 1.6)) for i in range(min(kmax, NS) + 1) if S[i] < front(0)]
    if len(up) > 1 and len(dn) > 1:
        poly = [(x * ssf, y * ssf) for x, y in up + dn[::-1]]
        dr.polygon(poly, fill=OUTLINE + (255,))
    for j in range(VB):
        v0, v1 = vs[j], vs[j + 1]; vc = (v0 + v1) / 2
        fj = d if d < 0.999 else 2.0
        for i in range(NS):
            s0, s1 = S[i], S[i + 1]
            if s0 >= fj + JIT * 0.5: break
            if d < 0.999 and s0 >= fj + JIT * (cell[j, i] - 0.5): continue
            sc = (s0 + s1) / 2
            def pt(ii, v):
                ww = wu[ii] if v > 0 else wd[ii]
                return ((px[ii] + nx[ii] * ww * v) * ssf, (py[ii] + ny[ii] * ww * v) * ssf)
            quad = [pt(i, v0), pt(i + 1, v0), pt(i + 1, v1), pt(i, v1)]
            base = TAIL_MID + (TAIL_LIGHT - TAIL_MID) * min(1, 0.1 + 0.95 * sc)
            base = base * (0.80 + 0.22 * (vc + 1) / 2)                              # 上緣亮、下緣暗
            # 長毛流：每條帶子一個明暗偏移，沿長度只慢慢變
            streak = band_off[j] * 0.10 + (float(vnoise(np.array(sc * 5 + j * 1.7), tl['seed'] + j)) - 0.5) * 0.10
            base = base * (1 + streak)
            # 毛溝：兩條深色溝沿尾巴走（同原圖的毛束分界）
            for gv, g0 in ((-0.30, 0.18), (0.32, 0.30)):
                gcur = gv + 0.10 * math.sin(sc * 6 + tl['seed'])
                if abs(vc - gcur) < 0.075 and g0 < sc < 0.86:
                    base = base * 0.72 + TAIL_DARK * 0.28
            if abs(vc) > 0.84: base = base * 0.84 + TAIL_DARK * 0.16                 # 邊緣略暗
            base = base * (0.72 + 0.28 * float(ss(0.0, 0.32, sc)))                   # 根部陰影（被前一條壓住）
            base = base + (TAIL_TIP - base) * float(ss(0.8, 0.97, sc))              # 白尾尖
            if d < 0.999:
                pk = float(ss(fj - 0.16, fj, sc)) * 0.8                             # 崩解前緣染粉
                base = base + (PINK - base) * pk
            c = tuple(int(x) for x in np.clip(base, 0, 255)) + (255,)
            dr.polygon(quad, fill=c)

# ── 花瓣 ──
def petal_shape():
    pts = []
    ys_ = np.linspace(0, 0.97, 10)
    for y in ys_: pts.append((0.32 * math.sin(math.pi * (y ** 0.9) * 0.82), y))
    pts += [(0.13, 1.0), (0.0, 0.86), (-0.13, 1.0)]
    for y in ys_[::-1]: pts.append((-0.32 * math.sin(math.pi * (y ** 0.9) * 0.82), y))
    p = np.array(pts); p[:, 1] -= 0.45
    return p
PETAL = petal_shape()
PETAL_IN = PETAL * np.array([0.62, 0.7]) + np.array([0, 0.08])
P_LEN = 0.06 * H
P_OUT = (236, 150, 178); P_FILL = (250, 192, 210); P_IN = (255, 226, 235)

PETALS_PER_TAIL = 30
petal_plan = []
for ti, tl in enumerate(TAILS):
    ss_ = np.sort(rng.uniform(0.08, 0.99, PETALS_PER_TAIL))[::-1]
    for s_ in ss_:
        petal_plan.append(dict(tail=ti, s=s_, v=rng.uniform(-0.8, 0.8), spawned=False))

live = []
def spawn(pp, geom, t):
    px, py, nx, ny, wu, wd = geom
    i = min(int(pp['s'] * NS), NS)
    ww = wu[i] if pp['v'] > 0 else wd[i]
    x = px[i] + nx[i] * ww * pp['v']; y = py[i] + ny[i] * ww * pp['v']
    out = rng.uniform(15, 55) * np.sign(pp['v'] + 1e-6)
    gy = FEET[1] + rng.uniform(-0.12, 0.10) * H                       # 落點：腳底附近地面（有前後深度）
    live.append(dict(x=x, y=y, vx=nx[i] * out + rng.uniform(-25, 25), vy=ny[i] * out + rng.uniform(-50, -10),
                     vt=rng.uniform(150, 210), sw=rng.uniform(25, 55), sf=rng.uniform(1.2, 2.2), sp=rng.uniform(0, 6.28),
                     rot=rng.uniform(0, 360), spin=rng.uniform(-260, 260), flip=rng.uniform(0, 6.28), fr=rng.uniform(4, 9),
                     size=rng.uniform(0.75, 1.2), gy=gy, front=gy > FEET[1] - 0.02 * H,
                     born=t, landed=None, alpha=0.0))

def step_petals(t, dt):
    for p in live:
        p['alpha'] = min(1.0, p['alpha'] + dt / 0.08)
        if p['landed'] is None:
            p['vy'] = min(p['vy'] + 260 * dt, p['vt'])
            p['vx'] *= (1 - 1.5 * dt)
            p['x'] += (p['vx'] + p['sw'] * math.sin(6.28 * p['sf'] * t + p['sp'])) * dt
            p['y'] += p['vy'] * dt
            p['rot'] += p['spin'] * dt
            p['flip'] += p['fr'] * dt
            if p['y'] >= p['gy']:
                p['y'] = p['gy']; p['landed'] = t
        else:
            k = t - p['landed']
            p['alpha'] = 1.0 - float(ss(0.35, 1.1, k))

def draw_petal(dr, p, ssf):
    if p['alpha'] <= 0.01: return
    if p['landed'] is None:
        sx = 0.3 + 0.7 * abs(math.cos(p['flip'])); sy = 1.0
    else:
        sx = 1.0; sy = 0.55                                               # 平躺在地上（透視壓扁）
    r = math.radians(p['rot']); cr, sr = math.cos(r), math.sin(r)
    def tf(shape):
        q = shape * np.array([sx, 1.0]) * P_LEN * p['size']
        q = np.stack([q[:, 0] * cr - q[:, 1] * sr, (q[:, 0] * sr + q[:, 1] * cr) * sy], 1)
        q += np.array([p['x'], p['y']])
        return [tuple(v) for v in q * ssf]
    a_ = int(255 * p['alpha'])
    dr.polygon(tf(PETAL * 1.08), fill=P_OUT + (a_,))
    dr.polygon(tf(PETAL), fill=P_FILL + (a_,))
    dr.polygon(tf(PETAL_IN), fill=P_IN + (a_,))

# ── 渲染 ──
SSF = 2
bg = Image.new('RGBA', (W, Hc), BG + (255,))
sh = Image.new('RGBA', (W, Hc), (0, 0, 0, 0))
ImageDraw.Draw(sh).ellipse([FEET[0] - 0.17 * H, FEET[1] - 0.035 * H, FEET[0] + 0.17 * H, FEET[1] + 0.035 * H], fill=(0, 0, 0, 90))
bg.alpha_composite(sh)

frames = []
dt = 1 / FPS
nfr = int(TOTAL * FPS)
for fi in range(nfr):
    t = fi * dt
    back = Image.new('RGBA', (W * SSF, Hc * SSF), (0, 0, 0, 0))
    front = Image.new('RGBA', (W * SSF, Hc * SSF), (0, 0, 0, 0))
    db = ImageDraw.Draw(back); df = ImageDraw.Draw(front)
    # 尾巴：兩側先畫、中間（朝上）最後畫
    idx = sorted(range(N_TAIL), key=lambda i: -abs(i - (N_TAIL - 1) / 2))
    geoms = {}
    for i in idx:
        st = tail_state(TAILS[i], t)
        if st is None: continue
        ang, lf, d = st
        g = tail_geom(TAILS[i], ang, lf, t); geoms[i] = (g, d)
    for pp in petal_plan:
        if pp['spawned'] or pp['tail'] not in geoms: continue
        g, d = geoms[pp['tail']]
        if d < pp['s']:
            pp['spawned'] = True; spawn(pp, g, t)
    step_petals(t, dt)
    for p in live:
        if not p['front']: draw_petal(db, p, SSF)
    for i in idx:
        if i in geoms:
            g, d = geoms[i]; draw_tail(db, TAILS[i], g, d, SSF)
    for p in live:
        if p['front']: draw_petal(df, p, SSF)
    fr = bg.copy()
    fr.alpha_composite(back.resize((W, Hc), Image.LANCZOS))
    fr.alpha_composite(spr2, SPR_OFF)
    fr.alpha_composite(front.resize((W, Hc), Image.LANCZOS))
    frames.append(fr.convert('RGB'))

frames[0].save(OUT, save_all=True, append_images=frames[1:], duration=int(1000 / FPS), loop=0, optimize=False)
print('frames', len(frames), 'sec', TOTAL, 'H', H)
if SHEET:
    pick = [int(x * FPS) for x in (T_OPEN + 0.25, T_SHOW, T_SHOW + 1.0, T_DIS + 0.35, T_DIS + 0.8, T_DIS + 1.6, T_DIS + 2.6, T_DIS + 3.6)]
    pick = [min(p, nfr - 1) for p in pick]
    tw, th = W // 2, Hc // 2
    sheet = Image.new('RGB', (tw * 4, th * 2))
    for k, p in enumerate(pick):
        sheet.paste(frames[p].resize((tw, th), Image.LANCZOS), ((k % 4) * tw, (k // 4) * th))
    sheet.save(SHEET)
