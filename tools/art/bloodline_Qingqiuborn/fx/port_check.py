# 用法：python3 port_check.py <九尾天狐 idle 第 1 張.png> out.png [1|-1（面向）] [gif]
#   不加 gif＝畫 7 個關鍵時間點的總表（另存 _show／_dis 兩張原尺寸）；加 gif＝輸出整段 20fps GIF（out 請給 .gif）。
# 驗證用：把 BloodlineFoxTail.cs（網格）＋ BloodlineFoxTail.shader（逐像素）原封不動翻成 numpy，軟體光柵化畫幾個時間點，
# 跟 sim_tails.py 的 GIF 並排比對。y 往上的世界座標 → 畫布像素。
import sys, math, numpy as np
from PIL import Image

SPRITE = sys.argv[1]; OUT = sys.argv[2]; FACING = float(sys.argv[3]) if len(sys.argv) > 3 else 1.0
rng = np.random.default_rng(3)
R = lambda a, b: float(rng.uniform(a, b))

# ── 元件參數（＝ C# 預設值）──
TailCount = 9; RootX, RootY = -0.14, 0.39; Length, Width = 1.2, 0.40
AngleBack, AngleFront, StartAngle = 172.0, 20.0, 128.0
OpenTime, OpenStagger, OpenOvershoot, ShowTime = 0.55, 0.05, 1.5, 1.5
DissolveTime, DissolveStagger = 0.8, 0.32
PetalsPerTail, PetalLength, LandFadeStart, LandFadeEnd = 30, 0.06, 0.35, 1.1
Segments = 110; SimH = 284.0; OutlineW = 1.6 / SimH
Fur = 0.24                     # 毛邊：網格往外多留的比例（shader 在這一圈裡長出一根根毛尖）
ShadowOff = (0.018, -0.030); ShadowWiden = 1.12; ShadowAlpha = 0.45
ShowStart = OpenTime + OpenStagger * (TailCount - 1); DissolveStart = ShowStart + ShowTime

def SS(e0, e1, x):
    x = min(max((x - e0) / (e1 - e0), 0.0), 1.0); return x * x * (3 - 2 * x)
def EOB(u, k):
    u = min(max(u, 0.0), 1.0); u1 = u - 1; return 1 + (k + 1) * u1 ** 3 + k * u1 * u1
def BUMP(f): return f * f * (1 - f) * 6.75 if 0 <= f <= 1 else 0.0
def EOC(u):
    u = min(max(u, 0.0), 1.0); return 1 - (1 - u) ** 3

# ── 畫布：H＝284px，腳底在 (430, 590)；角色圖樞軸＝畫布中心（同遊戲）──
W, Hc = 860, 660; H = SimH; FEET = np.array([430.0, 590.0])
spr = Image.open(SPRITE).convert('RGBA'); a = np.array(spr)[..., 3] > 20; ys = np.nonzero(a)[0]
SC = 2; FOOT_PY = ys.max()
if FACING < 0: spr = spr.transpose(Image.FLIP_LEFT_RIGHT)
spr2 = spr.resize((spr.width * SC, spr.height * SC), Image.NEAREST)
SPR_OFF = (int(FEET[0] - spr.width / 2 * SC), int(FEET[1] - FOOT_PY * SC))
def W2P(p): return np.array([p[0], -p[1]]) + np.array([0, 0])   # 世界（y 上）→ 畫布（y 下），世界原點＝畫布 (0, 0)
feet_world = np.array([FEET[0], -FEET[1]])

# ── BeginShow ──
n = TailCount
dis = [DissolveStagger * i / (n - 1) for i in range(n)]; rng.shuffle(dis)
tails = [dict(ang=AngleBack - i * (AngleBack - AngleFront) / (n - 1), seed=R(0, 100), openDelay=OpenStagger * i, disDelay=dis[i],
              swayF=R(0.55, 0.8), swayP=R(0, 6.28), lscale=R(0.94, 1.04), curl=R(0.85, 1.15), hook=-1.0) for i in range(n)]
mid = (n - 1) / 2
order = sorted(range(n), key=lambda i: (-abs(i - mid), i))
petals = [dict(tail=ti, s=R(0.08, 0.99), v=R(-0.8, 0.8), spawned=False) for ti in range(n) for _ in range(PetalsPerTail)]
NS = Segments; S = np.arange(NS + 1) / NS

def update_tails(t):
    for tl in tails:
        u = (t - tl['openDelay']) / OpenTime
        if u <= 0: tl['has'] = False; continue
        ang = StartAngle + (tl['ang'] - StartAngle) * EOB(u, OpenOvershoot)
        lf = 0.12 + 0.88 * EOC(u)
        ang += 3 * math.sin(6.28 * tl['swayF'] * t + tl['swayP']) * SS(0, 1, u)
        ud = (t - DissolveStart - tl['disDelay']) / DissolveTime
        tl['d'] = 1 - min(max(ud, 0), 1) ** 1.4; tl['has'] = True
        h = tl['hook']   # −1＝順時針彎（背後那幾條：往上勾）、+1＝逆時針（身前那幾條）
        th = np.zeros(NS + 1)
        for i in range(NS + 1):
            s = S[i]
            bend = h * (14 * s + 85 * SS(0.45, 1.0, s)) * tl['curl']
            wave = 6 * math.sin(6.28 * (tl['swayF'] * 1.3 * t) + tl['swayP'] - 3.0 * s) * s
            th[i] = math.radians(ang + bend + wave)
        L = Length * lf * tl['lscale']; step = L / NS
        gp = np.zeros((NS + 1, 2)); gn = np.zeros((NS + 1, 2)); gu = np.zeros(NS + 1); gd = np.zeros(NS + 1)
        p = np.array([RootX, RootY])
        cs = -h   # 外彎那側在法線的哪一邊（+1＝逆時針法線）
        for i in range(NS + 1):
            s = S[i]; nrm = np.array([-math.sin(th[i]), math.cos(th[i])])
            gp[i] = p; gn[i] = nrm * cs          # 法線一律指向外彎那側 ⇒ v>0＝外彎（鼓的那側）
            p = p + np.array([math.cos(th[i]), math.sin(th[i])]) * step
            if s < 0.32: prof = 0.5 + 0.5 * math.sin(math.pi / 2 * s / 0.32)
            else: prof = (1 - (s - 0.32) / 0.68) ** 1.5
            w = Width * (0.55 + 0.45 * lf) * prof
            tuft = 0.16 * BUMP((s - 0.30) / 0.22) + 0.13 * BUMP((s - 0.50) / 0.20)   # 外彎側兩撮毛
            tuftc = 0.12 * BUMP((s - 0.38) / 0.24)                                   # 內彎側一撮
            gu[i] = w * 0.62 * (1 + tuft)
            gd[i] = w * 0.38 * (1 + tuftc)
        tl.update(gp=gp, gn=gn, gu=gu, gd=gd)

def to_world(local): return feet_world + np.array([local[0] * FACING * H, local[1] * H])

def spawn(t):
    for pp in petals:
        if pp['spawned']: continue
        tl = tails[pp['tail']]
        if not tl.get('has') or tl['d'] >= pp['s']: continue
        pp['spawned'] = True
        i = min(int(pp['s'] * NS), NS)
        ww = tl['gu'][i] if pp['v'] > 0 else tl['gd'][i]
        local = tl['gp'][i] + tl['gn'][i] * ww * pp['v']
        pp['p'] = to_world(local)
        nrm = np.array([tl['gn'][i][0] * FACING, tl['gn'][i][1]])
        outV = R(15, 55) / SimH * np.sign(pp['v'] + 1e-6)
        pp['vel'] = (nrm * outV + np.array([R(-25, 25), R(10, 50)]) / SimH) * H
        pp.update(vt=R(150, 210) / SimH * H, sw=R(25, 55) / SimH * H, sf=R(1.2, 2.2), sp=R(0, 6.28), rot=R(0, 360), spin=R(-260, 260),
                  flip=R(0, 6.28), fr=R(4, 9), size=R(0.75, 1.2), gy=feet_world[1] - R(-0.12, 0.10) * H, landed=-1.0, alpha=0.0)

def step_petals(t, dt):
    g = 260 / SimH * H
    for p in petals:
        if not p['spawned']: continue
        if p['landed'] < 0:
            p['alpha'] = min(1, p['alpha'] + dt / 0.08)
            p['vel'][1] = max(p['vel'][1] - g * dt, -p['vt'])
            p['vel'][0] *= 1 - 1.5 * dt
            p['p'][0] += (p['vel'][0] + p['sw'] * math.sin(6.28 * p['sf'] * t + p['sp'])) * dt
            p['p'][1] += p['vel'][1] * dt
            p['rot'] += p['spin'] * dt; p['flip'] += p['fr'] * dt
            if p['p'][1] <= p['gy']: p['p'][1] = p['gy']; p['landed'] = t
        else: p['alpha'] = 1 - SS(LandFadeStart, LandFadeEnd, t - p['landed'])

# ── 網格（＝ BuildMesh／AddTail／AddPetal）：三角形清單，每頂點 (x, y, u0x, u0y, u1x, u1y, u2x, u2y, a) ──
def build(t):
    back, front = [], []
    frontLine = feet_world[1] + 0.02 * H
    def add_petal(p, lst):
        if p['landed'] < 0: sx, sy = 0.3 + 0.7 * abs(math.cos(p['flip'])), 1.0
        else: sx, sy = 1.0, 0.55
        r = math.radians(p['rot']); cr, sr = math.cos(r), math.sin(r); ln = PetalLength * H * p['size']
        vs = []
        for c in ((-0.40, -0.52), (0.40, -0.52), (0.40, 0.62), (-0.40, 0.62)):
            x, y = c[0] * sx * ln, c[1] * ln
            w = p['p'] + np.array([x * cr - y * sr, (x * sr + y * cr) * sy])
            vs.append([w[0], w[1], c[0], c[1], 0, 0, 0, 1, p['alpha']])
        lst.append((vs[0], vs[1], vs[2])); lst.append((vs[0], vs[2], vs[3]))
    for p in petals:
        if p['spawned'] and p['alpha'] > 0 and p['gy'] >= frontLine: add_petal(p, back)
    for ti in order:
        tl = tails[ti]
        if not tl.get('has') or tl['d'] <= 0.02: continue
        last = min(NS, math.ceil(min(1, tl['d'] + 0.1) * NS))
        for kind in (2, 0):     # 2＝投影帶（先畫：把後面那幾條壓暗）、0＝尾巴本體
            rows = []
            for i in range(last + 1):
                wu, wd = tl['gu'][i], tl['gd'][i]
                if kind == 2:
                    off = np.array([ShadowOff[0], ShadowOff[1]]); mu, md = wu * ShadowWiden, wd * ShadowWiden; visU = visD = 1.0
                else:
                    off = np.zeros(2); mu, md = wu * (1 + Fur) + OutlineW, wd * (1 + Fur) + OutlineW; visD, visU = wd / md, wu / mu
                c = tl['gp'][i] + off; nr = tl['gn'][i]
                def V(local, v, vis):
                    w = to_world(local); return [w[0], w[1], S[i], v, tl['d'], vis, tl['seed'], kind, 1]
                rows.append([V(c - nr * md, -1, visD), V(c, 0, visD), V(c, 0, visU), V(c + nr * mu, 1, visU)])
                if i > 0:
                    a0, b0 = rows[-2], rows[-1]
                    back += [(a0[0], a0[1], b0[1]), (a0[0], b0[1], b0[0]), (a0[2], a0[3], b0[3]), (a0[2], b0[3], b0[2])]
    for p in petals:
        if p['spawned'] and p['alpha'] > 0 and p['gy'] < frontLine: add_petal(p, front)
    return back, front

# ── shader（＝ BloodlineFoxTail.shader，顏色直接用 sRGB 算）──
C = lambda *c: np.array(c, float) / 255
DARK, MID, LIGHT, TIP, OUTL, PINK = C(92, 84, 82), C(150, 139, 133), C(222, 211, 201), C(240, 234, 226), C(62, 55, 55), C(246, 182, 202)
PRIM, PFILL, PCORE = C(236, 150, 178), C(250, 192, 210), C(255, 226, 235)
def frac(x): return x - np.floor(x)
def hash1(n): return frac(np.sin(n * 127.1) * 43758.5453)
def hash2(x, y): return frac(np.sin(x * 127.1 + y * 311.7) * 43758.5453)
def vnoise(x, seed):
    i = np.floor(x); f = x - i; u = f * f * (3 - 2 * f)
    return hash1(i + seed * 37.1) * (1 - u) + hash1(i + 1 + seed * 37.1) * u
def sst(e0, e1, x): x = np.clip((x - e0) / (e1 - e0), 0, 1); return x * x * (3 - 2 * x)
JIT = 0.14
FURK = 30.0          # 每單位尾長幾根毛尖
def frag_shadow(s, v, d):
    s = np.clip(s, 0, 1); av = np.abs(v)
    a = ShadowAlpha * (1 - sst(0.45, 1.0, av)) * sst(0.0, 0.12, s) * (1 - sst(0.80, 0.98, s))
    if d < 0.999: a = a * (1 - sst(d - 0.12, d, s))
    return np.zeros(s.shape + (3,)), a
def frag_tail(s, v, d, vis, seed, fw):
    s = np.clip(s, 0, 1)
    av = np.abs(v); up = v > 0
    vn = v / np.maximum(vis, 1e-5)                 # 本體 −1~+1，|vn|>1 是毛邊那一圈
    avn = np.abs(vn)
    fwn = max(fw, 1e-4) / np.maximum(vis, 1e-5)
    # ── 毛邊：沿著兩側一根根毛尖（三角形尖峰、長短亂數、尖端往外），根部與尾尖附近收短 ──
    side = np.where(up, 0.0, 91.0)
    q = s * FURK + side * 0.19 + 3.0 * vnoise(s * 5 + side, seed)
    f = q - np.floor(q); r = hash1(np.floor(q) + seed * 13 + side)
    spike = np.power(f, 1.4) * np.power(1 - f, 0.45) / 0.62          # 往尾尖傾斜的毛尖（慢慢長高、尖端後陡降）
    clump = 0.25 + 0.75 * sst(0.25, 0.75, vnoise(s * 6 + side * 0.3, seed + 5))   # 一簇一簇：有的地方蓬、有的地方順
    reach = (1.0 / np.maximum(vis, 1e-5) - 1) * (0.45 + 0.55 * r) * spike * clump * sst(0.05, 0.22, s) * (1 - sst(0.88, 1.0, s))
    edge = 1 + reach - 0.04 * (1 - spike)
    keep = avn < edge
    a = np.clip((edge - avn) / np.maximum(fwn, 1e-4), 0, 1)
    a = a * (1 - 0.55 * sst(1.0, np.maximum(edge, 1.001), avn))         # 毛尖往外漸透
    dis = d < 0.999
    if dis:
        c = hash2(np.floor(s * 220) + seed, np.floor((np.clip(vn, -1.3, 1.3) + 1) * 14) + seed)
        keep &= ~(s >= d + JIT * (c - 0.5))
    # ── 圓柱體光影：法線 (x, nz)，光從外彎側＋正面來 ──
    x = np.clip(vn, -1, 1); nz = np.sqrt(np.maximum(0, 1 - x * x))
    diff = np.clip(0.38 * x + 0.80 * nz + 0.08, 0, 1)
    tt = np.clip(0.10 + 0.62 * diff + 0.22 * sst(0.15, 1.0, s), 0, 1)
    base = MID[None, None] * 0.78 + (LIGHT - MID * 0.78) * tt[..., None]
    base = base * (1 - 0.20 * sst(0.25, 0.95, -x))[..., None]                      # 內彎側的陰影帶
    # ── 短毛絲：橫向 20 根、沿長度斷成一段段，每段亮度不同，根與根之間一條細暗線 ──
    q2 = vn * 20 + 1.6 * vnoise(s * 4, seed + 3)
    sid = np.floor(q2); fl = q2 - sid
    seg = np.floor(s * 14 + hash1(sid + seed) * 7)
    hv = hash2(sid + seed, seg)
    base = base * (1 + (hv - 0.5) * 0.12)[..., None]
    base = base * (1 - 0.05 * (1 - sst(0.0, 0.28, fl)))[..., None]
    # ── 三筆往尾尖收攏的毛束（較柔）──
    sp = np.power(s, 1.5); sq = np.power(1 - s, 1.15)
    win = sst(0.12, 0.32, s) * (1 - sst(0.78, 0.94, s))
    for a0, k0 in ((-0.55, 0.22), (0.02, 0.18), (0.52, 0.15)):
        line = a0 * sq + 0.28 * sp
        k = (1 - sst(0.0, 0.09, np.abs(vn - line))) * win * k0
        base = base * (1 - k)[..., None] + DARK * k[..., None]
    # 毛邊那一圈：外彎側（受光）偏亮、內彎側偏暗
    rimz = sst(0.92, 1.25, avn)
    base = np.where(up[..., None], base + (TIP - base) * (rimz * 0.25)[..., None], base * (1 - 0.18 * rimz)[..., None])
    base = base * (0.66 + 0.34 * sst(0, 0.30, s))[..., None]                        # 根部陰影
    base = base + (TIP - base) * (sst(0.80, 1.0, s) * 0.55)[..., None]              # 尾尖偏白
    if dis: base = base + (PINK - base) * (sst(d - 0.16, d, s) * 0.8)[..., None]
    a = np.where(keep, a, 0)
    return np.clip(base, 0, 1), a
def petal_in(x, y):
    yy = y + 0.45; ok = (yy >= 0) & (yy <= 1)
    hw = 0.32 * np.sin(np.pi * np.power(np.clip(yy, 0, 1), 0.9) * 0.82)
    ax = np.abs(x); ok &= ax <= hw
    ok &= ~((yy > 0.86) & (ax < 0.13) & (yy > 0.86 + 0.14 * ax / 0.13))
    return ok.astype(float)
def cov(x, y, dx, dy):
    return 0.25 * sum(petal_in(x + sx * 0.25 * dx[0] + sy * 0.25 * dy[0], y + sx * 0.25 * dx[1] + sy * 0.25 * dy[1]) for sx in (1, -1) for sy in (1, -1))
def frag_petal(x, y, alpha, dx, dy):
    rim = cov(x / 1.08, y / 1.08, dx / 1.08, dy / 1.08); fill = cov(x, y, dx, dy)
    sc = np.array([0.62, 0.7]); core = cov(x / 0.62, (y - 0.08) / 0.7, dx / sc, dy / sc)
    col = PRIM + (PFILL - PRIM) * fill[..., None]; col = col + (PCORE - col) * core[..., None]
    return col, rim * alpha

def raster(img, tris):
    for tri in tris:
        P = np.array([[t_[0], -t_[1]] for t_ in tri])          # 畫布座標（y 下）
        A = np.array([t_[2:] for t_ in tri])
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
        # 每三角形常數梯度（＝ ddx／ddy）
        M = np.array([[P[1, 0] - P[0, 0], P[2, 0] - P[0, 0]], [P[1, 1] - P[0, 1], P[2, 1] - P[0, 1]]])
        Minv = np.linalg.inv(M)
        dA = np.stack([A[1] - A[0], A[2] - A[0]], 0)            # 2×K
        grad = Minv.T @ dA                                        # [d/dx; d/dy]
        if tri[0][7] > 1.5:
            col, al = frag_shadow(att[..., 0], att[..., 1], A[0, 2])
        elif tri[0][7] > 0.5:
            col, al = frag_petal(att[..., 0], att[..., 1], att[..., 6], grad[0, 0:2], grad[1, 0:2])
        else:
            fw = abs(grad[0, 1]) + abs(grad[1, 1])
            col, al = frag_tail(att[..., 0], att[..., 1], A[0, 2], att[..., 3], A[0, 4], fw)
        al = np.where(m, al, 0)[..., None]
        reg = img[y0:y1 + 1, x0:x1 + 1]
        reg[:] = reg * (1 - al) + col * al

def frame(t_list):
    dt = 1 / 20; t = 0.0; shots = {}
    targets = sorted(t_list)
    while t <= targets[-1] + 1e-6:
        update_tails(t); spawn(t); step_petals(t, dt)
        for tt in targets:
            if abs(t - tt) < dt / 2 and tt not in shots:
                back, front = build(t)
                img = np.ones((Hc, W, 3)) * np.array([46, 44, 48]) / 255
                sh = Image.new('RGBA', (W, Hc))
                raster(img, back)
                im = Image.fromarray((img * 255).astype(np.uint8)).convert('RGBA'); im.alpha_composite(spr2, SPR_OFF)
                img = np.array(im.convert('RGB')).astype(float) / 255
                raster(img, front)
                shots[tt] = Image.fromarray((np.clip(img, 0, 1) * 255).astype(np.uint8))
        t += dt
    return [shots[k] for k in t_list]

if len(sys.argv) > 4 and sys.argv[4] == 'gif':
    # 整段 GIF（20fps；演出結束＋花瓣淡完）
    dt = 1 / 20; t = -0.4; frames = []
    total = DissolveStart + DissolveStagger + DissolveTime + 3.4
    while t <= total:
        if t >= 0: update_tails(t); spawn(t); step_petals(t, dt)
        back, front = build(t) if t >= 0 else ([], [])
        img = np.ones((Hc, W, 3)) * np.array([46, 44, 48]) / 255
        raster(img, back)
        im = Image.fromarray((np.clip(img, 0, 1) * 255).astype(np.uint8)).convert('RGBA'); im.alpha_composite(spr2, SPR_OFF)
        img = np.array(im.convert('RGB')).astype(float) / 255
        raster(img, front)
        frames.append(Image.fromarray((np.clip(img, 0, 1) * 255).astype(np.uint8)))
        t += dt
    frames[0].save(OUT, save_all=True, append_images=frames[1:], duration=50, loop=0)
    print('gif', len(frames)); sys.exit(0)

T0 = 0.0
pick = [0.25, ShowStart + 0.4, DissolveStart + 0.35, DissolveStart + 0.8, DissolveStart + 1.6, DissolveStart + 2.6, DissolveStart + 3.6]
fr = frame(pick)
tw, th = W // 2, Hc // 2
sheet = Image.new('RGB', (tw * 4, th * 2), (20, 20, 20))
for k, f in enumerate(fr): sheet.paste(f.resize((tw, th), Image.LANCZOS), ((k % 4) * tw, (k // 4) * th))
fr[1].save(OUT.replace('.png', '_show.png')); fr[2].save(OUT.replace('.png', '_dis.png'))
sheet.save(OUT)
print('ok')
