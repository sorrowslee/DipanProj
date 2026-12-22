# 芬里爾「大氅化狼」遊戲版驗證（2026-12-22）：把 BloodlineWolf.cs 的時間軸＋兩支 shader（BloodlineWolf／BloodlineRoarHaze）逐行翻成 numpy，
# 用遊戲的貼圖（Resources/VfxEffects/BloodlineWolf/）、Linear 色彩空間混色，畫關鍵時間點（含面向左）跟模擬 wolf_sim.py 對照。
# 從 repo 根目錄執行：python3 tools/art/bloodline_Feralborn/fx/port_check.py   **改元件或 shader 的算式要連它一起改**。
import glob, numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage as nd
R = 'DipanProj_Main/Assets/Resources/VfxEffects/BloodlineWolf/'
OUT = 'TempImage/bloodline_Feralborn_fx/out/'
def s2l(c): c = np.clip(c, 0, 1); return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)
def l2s(c): c = np.clip(c, 0, 1); return np.where(c <= 0.0031308, c * 12.92, 1.055 * c ** (1 / 2.4) - 0.055)
def loadtex(f, srgb=True):
    a = np.asarray(Image.open(R + f).convert('RGBA')).astype(np.float32) / 255
    if srgb: a[..., :3] = s2l(a[..., :3])
    return a
SN, RO, EY = loadtex('wolf_snarl.png'), loadtex('wolf_roar.png'), loadtex('wolf_eyes.png', False)
TH, TW = SN.shape[:2]
def tex2D(T, u, v):   # 雙線性、Clamp、uv 原點左下
    x = np.clip(u * TW - 0.5, 0, TW - 1); y = np.clip((1 - v) * TH - 0.5, 0, TH - 1)
    return np.dstack([nd.map_coordinates(T[..., c], [y, x], order=1) for c in range(T.shape[2])])
def frac(x): return x - np.floor(x)
def hash21(px, py):
    px = frac(px * np.float32(123.34)); py = frac(py * np.float32(456.21))
    d = px * (px + 45.32) + py * (py + 45.32); px = px + d; py = py + d
    return frac(px * py)
def vnoise(x, y):
    ix, iy = np.floor(x), np.floor(y); fx, fy = x - ix, y - iy
    wx, wy = fx * fx * (3 - 2 * fx), fy * fy * (3 - 2 * fy)
    a = hash21(ix, iy); b = hash21(ix + 1, iy); c = hash21(ix, iy + 1); d = hash21(ix + 1, iy + 1)
    return (a + (b - a) * wx) * (1 - wy) + (c + (d - c) * wx) * wy
cl = lambda x: np.clip(x, 0, 1)
def SS(e0, e1, x): x = cl((x - e0) / max(1e-5, e1 - e0) if np.isscalar(x) else (x - e0) / (e1 - e0)); return x * x * (3 - 2 * x)
def sstep(e0, e1, x): x = cl((x - e0) / (e1 - e0)); return x * x * (3 - 2 * x)
def easeOut(u): u = cl(u); return 1 - (1 - u) ** 3
def Back(u): u = cl(u) - 1; return 1 + 2.7 * u ** 3 + 1.7 * u ** 2
# ── BloodlineWolf.cs 常數 ──
C = dict(WolfH=1.30, AnchorBack=0.80, Lift=0.02, RiseTime=0.9, EyeOn0=0.75, EyeOn1=1.05, WindStart=1.6, RoarStart=1.85, RoarEnd=2.85,
         DissolveStart=2.95, DissolveEnd=3.95, HazeQuad=1.45, HazeReach=1.15, HazeDecay=0.55, Pad=0.18, Aspect=0.9375)
MouthUv = (0.886, 0.785); EyeA = (0.830, 0.768, 0.0079); EyeB = (0.770, 0.917, 0.0086)
# ── shader 屬性預設 ──
SW = dict(BodyAlpha=0.80, Dark=0.80, Gamma=1.25, Rim=(0.62, 0.64, 0.70), RimGain=0.30, EyeCore=(1.0, 0.85, 0.45), EyeGlow=(1.0, 0.62, 0.12), EyeGlowGain=0.6, SwayPx=5, BlowPx=14, FlowPx=60)
SH = dict(Strength=0.04, Fine=0.45, Cone=62, Dir=48, Flow=0.80, Rise=0.27, Ring=(0.95, 0.90, 0.80), RingGain=0.38)
def state(t):
    p = t / C['RiseTime']; q = (t - C['DissolveStart']) / (C['DissolveEnd'] - C['DissolveStart'])
    s = 0.94 + 0.06 * easeOut(p); dx = 0; dy = (1 - easeOut(p)) * 0.12
    w = sstep(C['WindStart'], C['RoarStart'], t) * (1 - sstep(C['RoarStart'], C['RoarStart'] + 0.12, t))
    dx -= 0.035 * w; dy += 0.02 * w; s -= 0.025 * w
    roar = sstep(C['RoarStart'] - 0.04, C['RoarStart'] + 0.06, t)
    k = Back((t - C['RoarStart']) / 0.28) * (1 - sstep(C['RoarEnd'] - 0.25, C['RoarEnd'] + 0.1, t)) if t > C['RoarStart'] else 0
    dx += 0.05 * k; dy -= 0.04 * k; s += 0.07 * k
    shake = np.exp(-(t - C['RoarStart']) / 0.35) if C['RoarStart'] < t < C['RoarEnd'] else 0
    ts = t + 0.3; dx += 0.008 * shake * np.sin(ts * 97); dy += 0.006 * shake * np.sin(ts * 131 + 1)
    eye = sstep(C['EyeOn0'], C['EyeOn1'], t) * (1 - sstep(C['DissolveStart'] + 0.45, C['DissolveStart'] + 0.8, t))
    if t > C['RoarStart']: eye *= 1 + 0.8 * np.exp(-(t - C['RoarStart']) / 0.4)
    return p, q, s, dx, dy, roar, k, eye
def wolf_frag(u, v, P):
    p, q, roar, flare, eye, wt, rimuv = P
    vs = 1 - v; G = cl(0.62 * v + 0.38 * u)
    nz = cl((0.6 * vnoise(u * 21.3 * C['Aspect'], v * 21.3) + 0.4 * vnoise(u * 73 * C['Aspect'] + 17, v * 73 + 17) - 0.5) * 1.8 + 0.5)
    headW = cl((G - 0.55) / 0.3)
    sway = SW['SwayPx'] * np.sin(6.2831853 * 0.55 * wt + vs * 5.5) * (1 - G) ** 1.5
    blow = flare * (SW['BlowPx'] * headW * (0.6 + 0.8 * nz) + 4 * np.sin(wt * 40 + vs * 20) * headW)
    Dis = q * 1.35 if q > 0 else -10
    flow = cl(Dis - ((1 - G) + (nz - 0.5) * 0.35)) * SW['FlowPx'] if Dis > -1 else 0
    su = u + (sway + blow + flow * 0.8) / 480; sv = v + (flow * 0.6 - blow * 0.3) / 512
    inside = lambda a, b: ((a >= 0) & (a <= 1) & (b >= 0) & (b <= 1)).astype(np.float32)
    def body(a, b): return (tex2D(SN, a, b) * (1 - roar) + tex2D(RO, a, b) * roar) * inside(a, b)[..., None]
    c = body(su, sv)
    Grow = p * 1.3 if p < 1 else 10
    m = sstep(-0.06, 0.06, Grow - (G + (nz - 0.5) * 0.3))
    if Dis > -1: m = m * (1 - sstep(-0.05, 0.12, Dis - ((1 - G) + (nz - 0.5) * 0.35)))
    a = c[..., 3] * SW['BodyAlpha'] * m
    bodyc = s2l(cl(l2s(c[..., :3])) ** SW['Gamma'] * SW['Dark'])
    col = bodyc * a[..., None]
    s = sum(body(su + np.cos(k * 0.7853982) * rimuv / C['Aspect'], sv + np.sin(k * 0.7853982) * rimuv)[..., 3] for k in range(8))
    rim = cl(s / 8 * 1.6 - c[..., 3]) * (1 - c[..., 3]) * SW['RimGain'] * m
    col += s2l(np.array(SW['Rim']))[None, None] * rim[..., None]
    if eye > 0:
        em = tex2D(EY, su, sv)[..., :2] * inside(su, sv)[..., None]
        core = em[..., 0] * (1 - roar) + em[..., 1] * roar
        E = [EyeA[i] * (1 - roar) + EyeB[i] * roar for i in range(3)]
        ddx = (u - E[0]) * C['Aspect']; ddy = v - E[1]
        sig = E[2] + (0.010 + 0.007 * cl(eye - 1))
        glow = np.exp(-(ddx * ddx + ddy * ddy) / (2 * sig * sig)) * min(eye, 1.8) * SW['EyeGlowGain']
        col += s2l(np.array(SW['EyeGlow']))[None, None] * glow[..., None] + s2l(np.array(SW['EyeCore']))[None, None] * (core * min(eye, 1))[..., None]
    return col, a
def haze_frag(px, py, img, mouth, facing, H, ht, env, front):
    Q = C['HazeQuad']
    X = facing * (px - mouth[0]) / H; Y = (mouth[1] - py) / H                # p（× H，面向右座標，y 上）
    dist = np.hypot(X, Y); ang = np.degrees(np.arctan2(Y, X)); dang = np.abs(np.mod(ang - SH['Dir'] + 540, 360) - 180)
    inq = (np.abs(X) <= Q) & (np.abs(Y) <= Q)
    cone = sstep(SH['Cone'] + 25, SH['Cone'] - 15, dang)
    rad = sstep(front, front * 0.55, dist) * sstep(0, 0.06, dist)
    head = sstep(0.45, 0.10, dist) * 0.6
    m = np.maximum(cone * rad, head) * env * inq
    cone2 = sstep(50, 25, dang); ring = np.zeros_like(dist)
    for k in range(5):
        tk = ht - 0.04 - 0.11 * k
        if 0 <= tk <= 0.5:
            pr = easeOut(tk / 0.5); fade = (1 - tk / 0.5) ** 1.5; rr = 0.027 + pr * 0.6; w = (1.5 + 2.5 * pr) / 226
            ring += np.exp(-((dist - rr) / w) ** 2) * fade * cone2 * SH['RingGain']
    ring *= inq
    d = np.radians(SH['Dir']); fvx = np.cos(d) * SH['Flow'] * ht; fvy = np.sin(d) * SH['Flow'] * ht + SH['Rise'] * ht
    sn = lambda a, b: (vnoise(a, b) - 0.5) * 2.6
    q1x, q1y = (X - fvx) * 25, (Y - fvy) * 25; q2x, q2y = (X - fvx * 1.6) * 56, (Y - fvy * 1.6) * 56
    ox = (sn(q1x, q1y) + SH['Fine'] * sn(q2x + 13.7, q2y + 13.7)) * SH['Strength'] * m * facing
    oy = (sn(q1x + 37.1, q1y + 91.3) + SH['Fine'] * sn(q2x + 5.3, q2y + 7.9)) * SH['Strength'] * m
    sx = np.clip(px + ox * H, 0, img.shape[1] - 1); sy = np.clip(py - oy * H, 0, img.shape[0] - 1)
    out = np.dstack([nd.map_coordinates(img[..., c], [sy, sx], order=1) for c in range(3)])
    out += s2l(np.array(SH['Ring']))[None, None] * (cl(ring) * 0.6)[..., None]
    sel = (m >= 0.002) | (ring >= 0.002)
    return np.where(sel[..., None], out, img)
# ── 場景（同 wolf_sim.py）──
floor = s2l(np.asarray(Image.open('TempImage/remake_Cain/fx/ingame_pool_v2.png').convert('RGB').crop((1010, 210, 1510, 660))).astype(np.float32) / 255)
FH, FW = floor.shape[:2]; K = 1.75; FEET = (250, 395); H = 129 * K
idle = [np.asarray(Image.open(f).convert('RGBA').resize((round(256 * K),) * 2, Image.LANCZOS)).astype(np.float32) / 255 for f in sorted(glob.glob('TempImage/remake_Feralborn_seq/final/Fenrir/idle/*.png'))]
OX, OY = FEET[0] - round(128 * K), FEET[1] - round(193 * K)
YY, XX = np.mgrid[0:FH, 0:FW].astype(np.float32) + 0.5
def frame(t, facing=1):
    img = floor.copy()
    p, q, s, dx, dy, roar, k, eye = state(t)
    hw = C['WolfH'] * H * s; ww = hw * C['Aspect']; ox = -C['AnchorBack'] * H + dx * H; oy = C['Lift'] * H - dy * H
    u = (facing * (XX - FEET[0]) - ox) / ww; v = ((FEET[1] - YY) - oy) / hw            # 世界 y 往上
    sel = (u >= -C['Pad']) & (u <= 1 + C['Pad']) & (v >= -C['Pad']) & (v <= 1 + C['Pad'])
    col, a = wolf_frag(u, v, (p, q, roar, k, eye, t, 4 / hw))
    col *= sel[..., None]; a *= sel
    img = img * (1 - a[..., None]) + col
    fi = idle[int(t * 12) % len(idle)]
    if facing < 0: fi = fi[:, ::-1]
    x0 = OX if facing > 0 else FW - OX - fi.shape[1] + (2 * FEET[0] - FW)
    x0 = FEET[0] - (fi.shape[1] - (FEET[0] - OX)) if facing < 0 else OX
    h, w = fi.shape[:2]; sub = img[OY:OY + h, x0:x0 + w]; fa = fi[:sub.shape[0], :sub.shape[1], 3:4]
    img[OY:OY + h, x0:x0 + w] = sub * (1 - fa) + s2l(fi[:sub.shape[0], :sub.shape[1], :3]) * fa
    ht = t - C['RoarStart']; hl = (C['RoarEnd'] - C['RoarStart']) + 0.2
    if 0 <= ht <= hl:
        mouth = (FEET[0] + facing * (ox + MouthUv[0] * ww), FEET[1] - (oy + MouthUv[1] * hw))
        env = cl(ht / 0.06) * np.exp(-ht / C['HazeDecay']) * (1 - sstep(hl - 0.3, hl, ht))
        img = haze_frag(XX, YY, img, mouth, facing, H, ht, env, 0.15 + easeOut(ht / 0.35) * C['HazeReach'])
    return (l2s(img) * 255).astype(np.uint8)
keys = [(0.45, 1), (1.4, 1), (1.85, 1), (1.98, 1), (2.15, 1), (2.5, 1), (3.2, 1), (3.55, 1), (2.15, -1), (1.4, -1)]
S = Image.new('RGB', (5 * FW, 2 * FH)); d = ImageDraw.Draw(S)
for i, (t, f) in enumerate(keys):
    S.paste(Image.fromarray(frame(t, f)), (i % 5 * FW, i // 5 * FH))
    d.text((i % 5 * FW + 8, i // 5 * FH + 6), f'{t:.2f}s {"右" if f > 0 else "左"}', fill=(255, 255, 0))
S.save(OUT + 'port_check_keys.jpg', quality=88)
print('ok')
