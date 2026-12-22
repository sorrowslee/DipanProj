# 芬里爾專武「三道狼爪氣浪＋地面爪痕」模擬預覽（2026-12-22，作者：黑影配金、爪痕約 1.5 秒）。
# 從 repo 根目錄執行：python3 tools/art/bloodline_Feralborn/fx/claw_sim.py [版本名]
# 全程式畫（ChatGPT 額度用完時的第一版）；地板＝該隱實機截圖（左右鏡射接成 1000 寬）、角色依遊戲大小。sRGB 混色，只供看感覺。
# 時間軸：攻擊動畫 1～12 張壓在 0.12 秒（出手幀 12）→ 三道黑影爪刃從腳前地面往上撕出、往前衝（中間那道略快），
#        沿路刨出三道爪痕（溝底金色餘燼慢慢冷卻）、揚起塵土碎石、爪尖拖金色火星 → 到底沉回地面炸一團塵 → 爪痕停約 1.5 秒後由尾往頭淡出。
import sys, glob, os, numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage as nd
V = sys.argv[1] if len(sys.argv) > 1 else 'v1'
W = 'TempImage/bloodline_Feralborn_fx/claw/'
os.makedirs(W + 'out', exist_ok=True)
rng = np.random.default_rng(7)
f0 = Image.open('TempImage/remake_Cain/fx/ingame_pool_v2.png').convert('RGB').crop((1010, 210, 1510, 660))
floor = np.asarray(Image.fromarray(np.hstack([np.asarray(f0), np.asarray(f0)[:, ::-1]]))).astype(np.float32) / 255
FH, FW = floor.shape[:2]
K = 1.75; H = 129 * K                                   # 角色可見高（px）
FEET = (150.0, 395.0)
def loadseq(act): return [np.asarray(Image.open(f).convert('RGBA').resize((round(256 * K),) * 2, Image.LANCZOS)).astype(np.float32) / 255
                          for f in sorted(glob.glob(f'TempImage/remake_Feralborn_seq/final/Fenrir/{act}/*.png'))]
IDLE, ATK = loadseq('idle'), loadseq('attack')
OX, OY = int(FEET[0] - 128 * K), int(FEET[1] - 193 * K)
YY, XX = np.mgrid[0:FH, 0:FW].astype(np.float32)
cl = lambda x: np.clip(x, 0, 1)
def sm(a, b, x): x = cl((x - a) / (b - a)); return x * x * (3 - 2 * x)
def vnoise(h, w, cell, seed):
    r = np.random.default_rng(seed).random((h // cell + 3, w // cell + 3)).astype(np.float32)
    return nd.zoom(r, cell, order=3)[:h, :w]
N1 = vnoise(FH, FW, 6, 1); N2 = vnoise(FH, FW, 2, 2); N3 = vnoise(FH, FW, 14, 3); N4 = vnoise(FH, FW, 4, 4)
_r = np.random.default_rng(5).random((FH // 3 + 3, FW // 10 + 3)).astype(np.float32); N5 = nd.zoom(_r, (3, 10), order=3)[:FH, :FW]   # 沿爪痕方向拉長的碎塊
for N in (N1, N2, N3, N4, N5): N -= N.min(); N /= N.max()
# ── 參數（長度 × H）──
P = dict(Start=0.30, Range=2.70, Spacing=0.20, Travel=0.55, Lag=(0.035, 0.0, 0.05),
         GouW=0.072, FinH=0.42, FinL=0.40, FinW=0.085, Hold=1.5, FadeSweep=0.5, BodyAlpha=0.88)
GOLD = np.array([1.0, 0.76, 0.30]); GOLD2 = np.array([1.0, 0.92, 0.62]); SHADOW = np.array([0.05, 0.035, 0.045])
T_ATK = 0.20; T_REL = T_ATK + 0.12
LANES = [(-1, P['Lag'][0]), (0, P['Lag'][1]), (1, P['Lag'][2])]   # (偏移, 延遲)；-1＝畫面上方（後方）那道
def head_d(t, lag):
    u = (t - T_REL - lag) / P['Travel']
    if u < 0: return None, u
    return P['Range'] * H * (1 - (1 - cl(u)) ** 1.6), u
def over(dst, rgb, a):
    a = cl(a)[..., None]; return dst * (1 - a) + rgb * a
def add(dst, rgb, k):
    rgb = np.asarray(rgb); rgb = rgb if rgb.ndim == 3 else rgb[None, None]
    return cl(dst + rgb * cl(k)[..., None])
# 粒子（塵土、碎石、火星）：預先生成，依時間計算
parts = []
for li, (off, lag) in enumerate(LANES):
    sy = FEET[1] + off * P['Spacing'] * H; sx = FEET[0] + P['Start'] * H
    for k in range(70):
        tt = rng.random() * P['Travel'] * 0.95
        d = P['Range'] * H * (1 - (1 - tt / P['Travel']) ** 1.6)
        kind = rng.choice(['dust', 'rock', 'spark'], p=[0.55, 0.25, 0.20])
        parts.append(dict(kind=kind, t0=T_REL + lag + tt, x=sx + d, y=sy + rng.normal(0, 3), off=off,
                          vx=-rng.uniform(10, 60) if kind != 'spark' else rng.uniform(-40, 30), vy=-rng.uniform(20, 70) if kind != 'dust' else -rng.uniform(5, 18),
                          life=rng.uniform(0.35, 0.7) if kind == 'dust' else rng.uniform(0.25, 0.5), r=rng.uniform(5, 12) if kind == 'dust' else rng.uniform(1.0, 2.2)))
    for k in range(26):   # 起爪那一下的爆塵＋收尾沉地爆塵
        for t0, x in ((T_REL + lag, sx), (T_REL + lag + P['Travel'], sx + P['Range'] * H)):
            a = rng.uniform(0, 2 * np.pi); sp = rng.uniform(20, 90)
            parts.append(dict(kind='dust' if k % 3 else 'rock', t0=t0, x=x + rng.normal(0, 4), y=sy + rng.normal(0, 2), off=off,
                              vx=np.cos(a) * sp, vy=-abs(np.sin(a)) * sp * 0.8, life=rng.uniform(0.4, 0.8), r=rng.uniform(6, 15) if k % 3 else rng.uniform(1.2, 2.5)))
def draw_parts(img, t, front):
    for p in parts:
        if (p['off'] >= 0) != front: continue
        a = t - p['t0']
        if a < 0 or a > p['life']: continue
        g = 160 if p['kind'] != 'dust' else 20
        x = p['x'] + p['vx'] * a; y = p['y'] + p['vy'] * a + 0.5 * g * a * a
        f = 1 - a / p['life']
        x0, x1, y0, y1 = int(x - p['r'] * 2 - 2), int(x + p['r'] * 2 + 3), int(y - p['r'] * 2 - 2), int(y + p['r'] * 2 + 3)
        x0, y0 = max(0, x0), max(0, y0); x1, y1 = min(FW, x1), min(FH, y1)
        if x1 <= x0 or y1 <= y0: continue
        yy, xx = YY[y0:y1, x0:x1], XX[y0:y1, x0:x1]; d2 = (xx - x) ** 2 + (yy - y) ** 2
        if p['kind'] == 'dust':
            r = p['r'] * (1 + 0.8 * a / p['life']); k = np.exp(-d2 / (r * r)) * 0.38 * f
            img[y0:y1, x0:x1] = over(img[y0:y1, x0:x1], np.array([0.42, 0.38, 0.33]), k)
        elif p['kind'] == 'rock':
            k = (d2 < p['r'] ** 2).astype(np.float32) * f
            img[y0:y1, x0:x1] = over(img[y0:y1, x0:x1], np.array([0.20, 0.17, 0.15]), k)
        else:
            k = np.exp(-d2 / (p['r'] ** 2 * 1.2)) * f * 1.4
            img[y0:y1, x0:x1] = add(img[y0:y1, x0:x1], GOLD2, k)
    return img
def gouge(img, t):
    for off, lag in LANES:
        d, u = head_d(t, lag)
        if d is None: continue
        sy = FEET[1] + off * P['Spacing'] * H; sx = FEET[0] + P['Start'] * H
        a = XX - sx; b = YY - sy
        L = d
        w = P['GouW'] * H * sm(0, 0.55 * H, a) ** 0.8 * sm(-0.02 * H, 0.14 * H, L - a) * (0.7 + 0.6 * N3)
        tend = T_REL + lag + P['Travel']
        # 那一點被刨開的時間 → 餘燼冷卻、淡出
        ua = cl(a / (P['Range'] * H)); tcarve = T_REL + lag + P['Travel'] * (1 - (1 - ua) ** (1 / 1.6))
        fade = 1 - sm(0, 0.18, t - (tend + P['Hold'] - P['FadeSweep'] + P['FadeSweep'] * ua))
        edge = np.abs(b) + (N4 - 0.5) * 0.45 * w + (N2 - 0.5) * 2.5
        inside = (edge < w) & (a > 0) & (a < L)
        depth = cl(1 - edge / np.maximum(w, 1e-3))
        dark = np.array([0.10, 0.08, 0.075]) * (0.6 + 0.6 * N1[..., None]) * (1 - 0.35 * depth[..., None])
        # 溝的上壁背光（較暗）、下壁受光（較亮）
        lit = cl((b / np.maximum(w, 1e-3)) * 1.4) * (1 - depth) * 0.55
        col = dark + lit[..., None] * np.array([0.55, 0.50, 0.44])
        k = inside * fade * sm(0.0, 0.8, w) * cl(depth * 4)
        img = over(img, col, k)
        # 翻起的碎石邊（溝外一圈、亮面朝上）
        rim = (edge >= w) & (edge < w * 1.6) & (a > 0) & (a < L) & (N5 > 0.58)
        rk = rim * fade * cl((N5 - 0.58) * 6) * sm(0, 0.8, w) * 0.7
        rockc = np.where((b < 0)[..., None], np.array([0.50, 0.46, 0.40]), np.array([0.26, 0.23, 0.20]))   # 上側翻起的石塊受光、下側背光
        img = over(img, rockc * (0.75 + 0.5 * N1[..., None]), rk * 0.9)
        # 溝外一圈淡淡的壓痕陰影
        sh = (edge >= w) & (edge < w * 2.6) & (a > 0) & (a < L)
        img = over(img, np.array([0.12, 0.10, 0.09]), sh * fade * (1 - cl((edge - w) / (1.6 * np.maximum(w, 1e-3)))) * 0.35 * sm(0, 0.8, w))
        # 溝底金色餘燼（剛刨開最亮，0.7 秒冷卻）
        heat = cl(1 - (t - tcarve) / 0.7) * (t >= tcarve)
        core = cl(1 - np.abs(b + (N4 - 0.5) * 0.3 * w) / np.maximum(w * 0.32, 1e-3))
        ek = inside * fade * core * heat * (0.55 + 0.6 * N2)
        glowk = cl(1 - np.abs(b) / np.maximum(w * 1.3, 1e-3)) * (a > 0) * (a < L) * fade * heat ** 1.5 * 0.35
        ember = np.where(heat[..., None] > 0.45, GOLD, np.array([0.85, 0.35, 0.10]))   # 冷卻：金→暗橘
        img = add(img, GOLD, glowk)
        img = add(img, ember * 1.0, ek * 1.1)
    return img
def fin_sdf(px, py, P0, Hc, Lb, Wc):
    """爪刃：從後下（P0 往後 Lb）彎上去到前上的爪尖；回傳 (有號距離, 沿爪參數 u)"""
    B0 = np.array([P0[0] - Lb, P0[1]]); B1 = np.array([P0[0] - 0.02 * H, P0[1] - 0.05 * H]); B2 = np.array([P0[0] + 0.07 * H, P0[1] - Hc])
    us = np.linspace(0, 1, 110)
    best = np.full(px.shape, 1e9, np.float32); bu = np.zeros(px.shape, np.float32)
    for u in us:
        c = (1 - u) ** 2 * B0 + 2 * (1 - u) * u * B1 + u * u * B2
        r = Wc * (0.35 + 0.65 * np.sin(np.pi * min(u * 1.15, 1)) ** 0.7) * (1 - u) ** 0.35 + 0.3
        dd = np.hypot(px - c[0], py - c[1]) - r
        m = dd < best; best = np.where(m, dd, best); bu = np.where(m, u, bu)
    return best, bu
def fins(img, t, front):
    for off, lag in LANES:
      if (off >= 0) != front: continue
      for ghost in (2, 1, 0):
        d, u = head_d(t - ghost * 0.025, lag)
        if d is None: continue
        gA = (1.0, 0.45, 0.22)[ghost]
        te = (t - ghost * 0.025 - T_REL - lag)
        sy = FEET[1] + off * P['Spacing'] * H; sx = FEET[0] + P['Start'] * H
        grow = sm(0, 0.10, te) * (1 + 0.15 * np.exp(-((te - 0.11) / 0.05) ** 2))
        sink = 1 - sm(P['Travel'] - 0.02, P['Travel'] + 0.12, te)
        s = grow * sink
        if s <= 0.01: continue
        P0 = (sx + d, sy)
        Hc = P['FinH'] * H * s * (1 + 0.25 * np.exp(-te / 0.12)); Lb = P['FinL'] * H * (0.6 + 0.4 * s); Wc = P['FinW'] * H
        x0, x1 = int(max(0, P0[0] - Lb - 40)), int(min(FW, P0[0] + 0.2 * H))
        y0, y1 = int(max(0, P0[1] - Hc - 30)), int(min(FH, P0[1] + 20))
        if x1 <= x0 or y1 <= y0: continue
        px, py = XX[y0:y1, x0:x1], YY[y0:y1, x0:x1]
        sdf, bu = fin_sdf(px, py, P0, Hc, Lb, Wc)
        sub = img[y0:y1, x0:x1]
        # 尾段散成黑煙（雜訊侵蝕），越往後越淡
        erode = (1 - bu) ** 1.5 * (0.55 + 0.6 * N1[y0:y1, x0:x1])
        sdf = sdf + (N2[y0:y1, x0:x1] - 0.5) * 3.0 * (1 - bu) + (N4[y0:y1, x0:x1] - 0.5) * 5.0 * (1 - bu) ** 2
        body = cl(-sdf / 1.5) * cl(1.25 - erode * 1.2) * P['BodyAlpha'] * gA
        # 拖尾黑煙（爪刃後方貼地）
        tail = cl(1 - np.hypot((px - (P0[0] - Lb * 0.9)) / (Lb * 0.9), (py - P0[1] + 4) / (0.05 * H))) * (0.4 + 0.6 * N3[y0:y1, x0:x1]) * 0.45 * s
        sub = over(sub, SHADOW * 1.4, tail * (ghost == 0))
        sub = over(sub, SHADOW, body)
        # 金色輪廓（爪尖最亮）＋外圍光暈
        rim = np.exp(-(sdf / 2.0) ** 2) * (0.35 + 0.9 * bu ** 2) * cl(1.2 - erode)
        glow = np.exp(-np.maximum(sdf, 0) / 6.0) * (sdf > 0) * (0.15 + 0.6 * bu ** 3) * s
        sub = add(sub, GOLD, glow * 0.55 * gA)
        sub = add(sub, GOLD2, rim * 1.1 * s * gA)
        img[y0:y1, x0:x1] = sub
    return img
def release_flash(img, t):
    a = t - T_REL
    if a < 0 or a > 0.35: return img
    cx, cy = FEET[0] + P['Start'] * H, FEET[1]
    r = 10 + 120 * (1 - (1 - a / 0.35) ** 2)
    d = np.hypot(XX - cx, (YY - cy) * 2.2)
    ring = np.exp(-((d - r) / 5) ** 2) * (1 - a / 0.35) * 0.6
    core = np.exp(-(d / 30) ** 2) * cl(1 - a / 0.12) * 0.9
    return add(img, GOLD, ring + core)
def frame(t):
    img = floor.copy()
    img = gouge(img, t)
    img = release_flash(img, t)
    img = draw_parts(img, t, False)
    img = fins(img, t, False)
    # 芬里爾
    if T_ATK <= t < T_REL: fi = ATK[min(11, int((t - T_ATK) / 0.12 * 12))]
    elif T_REL <= t < T_REL + 6 / 12: fi = ATK[min(17, 11 + int((t - T_REL) * 12))]
    else: fi = IDLE[int(t * 12) % len(IDLE)]
    h, w = fi.shape[:2]; x0 = max(0, OX); sub = img[OY:OY + h, x0:OX + w]; fs = fi[:sub.shape[0], x0 - OX:x0 - OX + sub.shape[1]]
    img[OY:OY + h, x0:OX + w] = over(sub, fs[..., :3], fs[..., 3])
    img = draw_parts(img, t, True)
    img = fins(img, t, True)
    return img
ts = np.arange(0, 3.0, 1 / 25)
frames = [(frame(t) * 255).astype(np.uint8) for t in ts]
os.makedirs(W + f'out/frames_{V}', exist_ok=True)
for i, f in enumerate(frames): Image.fromarray(f).save(W + f'out/frames_{V}/{i:03d}.png')
keys = [0.30, 0.36, 0.45, 0.60, 0.80, 0.92, 1.3, 2.3, 2.55, 2.8]
S = Image.new('RGB', (2 * FW, 5 * FH)); dr = ImageDraw.Draw(S)
for i, t in enumerate(keys):
    S.paste(Image.fromarray((frame(t) * 255).astype(np.uint8)), (i % 2 * FW, i // 2 * FH)); dr.text((i % 2 * FW + 8, i // 2 * FH + 6), f'{t:.2f}s', fill=(255, 255, 0))
S.resize((FW, FH * 5 // 2)).save(W + f'out/claw_keys_{V}.jpg', quality=88)
print('ok', len(frames))
