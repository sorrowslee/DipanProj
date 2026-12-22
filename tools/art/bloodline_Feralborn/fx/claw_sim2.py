# 芬里爾專武 v4：全角度版（2026-12-22 作者：氣刃不好看、爪痕可以；要能全角度發射 ⇒ 氣爪改用 shader 樣式、在「沿方向／垂直方向」座標裡畫）。
# 從 repo 根目錄執行：python3 tools/art/bloodline_Feralborn/fx/claw_sim2.py [版本名]
# 每道爪＝沿著發射方向的局部座標 (s, p)：s＝沿方向（往前為正）、p＝垂直方向。爪痕＝從起點長到爪頭的帶子；氣爪＝爪頭那一段貼地的爪形能量：
#   前端尖、中段最寬、尾巴拖長收細，整體微微彎（三道同向，像一隻手抓出來）；黑影煙芯順著往後流的拉長雜訊、金色前緣、爪尖最亮、周圍空氣擾動。
# 示範三次攻擊：往右、往左上、往右下。地板＝該隱實機截圖鏡射拼接；角色依遊戲大小。sRGB 混色，只供看感覺。
import sys, glob, os, numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage as nd
V = sys.argv[1] if len(sys.argv) > 1 else 'v4'
W = 'TempImage/bloodline_Feralborn_fx/claw/'
os.makedirs(W + 'out', exist_ok=True)
f0 = np.asarray(Image.open('TempImage/remake_Cain/fx/ingame_pool_v2.png').convert('RGB').crop((1010, 210, 1510, 660))).astype(np.float32) / 255
row = np.hstack([f0, f0[:, ::-1], f0]); tile = np.vstack([row, row[::-1], row])
FW, FH = 1300, 1000
floor = tile[:FH, :FW].copy()
K = 1.75; H = 129 * K
FEET = np.array([650.0, 520.0])
def loadseq(act): return [np.asarray(Image.open(f).convert('RGBA').resize((round(256 * K),) * 2, Image.LANCZOS)).astype(np.float32) / 255
                          for f in sorted(glob.glob(f'TempImage/remake_Feralborn_seq/final/Fenrir/{act}/*.png'))]
IDLE, ATK = loadseq('idle'), loadseq('attack')
cl = lambda x: np.clip(x, 0, 1)
def sm(a, b, x): x = cl((x - a) / (b - a)); return x * x * (3 - 2 * x)
def vtex(cell, seed, n=512):
    r = np.random.default_rng(seed).random((n // cell + 3, n // cell + 3)).astype(np.float32)
    t = nd.zoom(r, cell, order=3)[:n, :n]; t -= t.min(); t /= t.max(); return t
T2, T4, T6, T14 = vtex(2, 2), vtex(4, 4), vtex(6, 1), vtex(14, 3)
def ln(T, s, p, ks=1.0, kp=1.0, o=(0, 0)):   # 局部座標取樣雜訊（px 單位；ks>1＝沿方向拉長）
    return nd.map_coordinates(T, [(p / kp + o[1]) % T.shape[0], (s / ks + o[0]) % T.shape[1]], order=1, mode='wrap')
P = dict(Start=0.30, Range=2.40, Spacing=0.20, Travel=0.55, Lag=(0.035, 0.0, 0.05), GouW=0.072, Hold=1.5, FadeSweep=0.5,
         ClawL=0.85, ClawW=0.075, ClawTip=0.05, Bend=0.07, ClawAlpha=0.85, Haze=5.0)
GOLD = np.array([1.0, 0.76, 0.30]); GOLD2 = np.array([1.0, 0.93, 0.65]); SHADOW = np.array([0.04, 0.03, 0.04])
def over(dst, rgb, a): a = cl(a)[..., None]; return dst * (1 - a) + rgb * a
def add(dst, rgb, k):
    rgb = np.asarray(rgb); rgb = rgb if rgb.ndim == 3 else rgb[None, None]
    return cl(dst + rgb * cl(k)[..., None])
def head_d(te):
    u = te / P['Travel']
    if u < 0: return None
    return P['Range'] * H * (1 - (1 - cl(u)) ** 1.6)
class Shot:
    def __init__(self, t0, ang_deg, seed):
        self.t0 = t0; a = np.radians(ang_deg); self.d = np.array([np.cos(a), np.sin(a)]); self.n = np.array([-self.d[1], self.d[0]])
        self.face = 1 if self.d[0] >= 0 else -1
        self.rel = t0 + 0.12
        self.lanes = []
        for i, off in enumerate((-1, 0, 1)):
            S = FEET + self.d * P['Start'] * H + self.n * off * P['Spacing'] * H
            self.lanes.append(dict(S=S, lag=P['Lag'][i], off=off, seed=seed * 10 + i))
        rng = np.random.default_rng(seed); self.parts = []
        for ln_ in self.lanes:
            for k in range(60):
                tt = rng.random() * P['Travel'] * 0.95; dd = P['Range'] * H * (1 - (1 - tt / P['Travel']) ** 1.6)
                kind = rng.choice(['dust', 'rock', 'spark'], p=[0.55, 0.25, 0.2])
                back = -self.d * rng.uniform(10, 60) + self.n * rng.normal(0, 20)
                v = back + np.array([0, -rng.uniform(20, 70) if kind != 'dust' else -rng.uniform(5, 18)])
                self.parts.append(dict(kind=kind, t0=self.rel + ln_['lag'] + tt, x=ln_['S'] + self.d * dd, v=v,
                                       life=rng.uniform(0.35, 0.7) if kind == 'dust' else rng.uniform(0.25, 0.5), r=rng.uniform(5, 12) if kind == 'dust' else rng.uniform(1.0, 2.2)))
            for k in range(24):
                for t0b, x in ((self.rel + ln_['lag'], ln_['S']), (self.rel + ln_['lag'] + P['Travel'], ln_['S'] + self.d * P['Range'] * H)):
                    a2 = rng.uniform(0, 2 * np.pi); sp = rng.uniform(20, 90)
                    self.parts.append(dict(kind='dust' if k % 3 else 'rock', t0=t0b, x=x + rng.normal(0, 3, 2), v=np.array([np.cos(a2) * sp, -abs(np.sin(a2)) * sp * 0.8]),
                                           life=rng.uniform(0.4, 0.8), r=rng.uniform(6, 15) if k % 3 else rng.uniform(1.2, 2.5)))
def bbox(pts, pad):
    pts = np.array(pts); x0, y0 = np.floor(pts.min(0) - pad).astype(int); x1, y1 = np.ceil(pts.max(0) + pad).astype(int)
    return max(0, x0), min(FW, x1), max(0, y0), min(FH, y1)
def local(sh, S, x0, x1, y0, y1):
    yy, xx = np.mgrid[y0:y1, x0:x1].astype(np.float32)
    rx, ry = xx - S[0], yy - S[1]
    return rx * sh.d[0] + ry * sh.d[1], rx * sh.n[0] + ry * sh.n[1]
def gouge(img, sh, t):
    for L_ in sh.lanes:
        te = t - sh.rel - L_['lag']; Ld = head_d(te)
        if Ld is None: continue
        tend = sh.rel + L_['lag'] + P['Travel']
        if P.get('FadeAll'): tend = sh.rel + max(P['Lag']) + P['Travel']   # 作者 2026-12-22：三道一起、整條一次淡掉
        if t > tend + P['Hold'] + 0.35: continue
        S = L_['S']; E = S + sh.d * Ld; w0 = P['GouW'] * H
        x0, x1, y0, y1 = bbox([S, E], w0 * 3)
        if x1 <= x0 or y1 <= y0: continue
        a, b = local(sh, S, x0, x1, y0, y1)
        o = (L_['seed'] * 37 % 500, L_['seed'] * 53 % 500)
        n2, n4, n6, n14 = ln(T2, a, b, o=o), ln(T4, a, b, o=o), ln(T6, a, b, o=o), ln(T14, a, b, o=o)
        n5 = ln(T4, a, b, ks=2.5, kp=0.75, o=o)
        w = w0 * sm(0, 0.55 * H, a) ** 0.8 * sm(-0.02 * H, 0.14 * H, Ld - a) * (0.7 + 0.6 * n14)
        if P.get('GouVar'):   # 作者 2026-12-22：太直太均勻像鐵軌 ⇒ 沿路忽寬忽窄、偶爾斷一小段
            nl = ln(T14, a, b * 0 + L_['seed'] * 7.0, ks=7.0, o=o); ng = ln(T14, a, b * 0 + L_['seed'] * 13.0, ks=5.0, o=(o[1], o[0]))
            w = w * (0.55 + 0.9 * nl) * sm(0.10, 0.22, ng)
        ua = cl(a / (P['Range'] * H)); tcarve = sh.rel + L_['lag'] + P['Travel'] * (1 - (1 - ua) ** (1 / 1.6))
        fade = (1 - sm(0, 0.30, t - (tend + P['Hold']))) if P.get('FadeAll') else (1 - sm(0, 0.18, t - (tend + P['Hold'] - P['FadeSweep'] + P['FadeSweep'] * ua)))
        edge = np.abs(b) + (n4 - 0.5) * 0.45 * w + (n2 - 0.5) * 2.5
        seg = (a > 0) & (a < Ld); inside = (edge < w) & seg
        depth = cl(1 - edge / np.maximum(w, 1e-3))
        dark = np.array([0.10, 0.08, 0.075]) * (0.6 + 0.6 * n6[..., None]) * (1 - 0.35 * depth[..., None])
        # 受光：螢幕上方的溝壁背光、下方受光（用螢幕 y 判斷，跟方向無關）
        yy = np.mgrid[y0:y1, x0:x1][0].astype(np.float32); cy = S[1] + sh.d[1] * a
        lit = cl(((yy - cy) / np.maximum(w, 1e-3)) * 1.4) * (1 - depth) * 0.55
        col = dark + lit[..., None] * np.array([0.55, 0.50, 0.44])
        sub = img[y0:y1, x0:x1]
        sub = over(sub, col, inside * fade * sm(0.0, 0.8, w) * cl(depth * 4))
        rim = (edge >= w) & (edge < w * 1.6) & seg & (n5 > 0.58)
        rockc = np.where(((yy - cy) < 0)[..., None], np.array([0.50, 0.46, 0.40]), np.array([0.26, 0.23, 0.20]))
        sub = over(sub, rockc * (0.75 + 0.5 * n6[..., None]), rim * fade * cl((n5 - 0.58) * 6) * sm(0, 0.8, w) * 0.7 * 0.9)
        shd = (edge >= w) & (edge < w * 2.6) & seg
        sub = over(sub, np.array([0.12, 0.10, 0.09]), shd * fade * (1 - cl((edge - w) / (1.6 * np.maximum(w, 1e-3)))) * 0.35 * sm(0, 0.8, w))
        heat = cl(1 - (t - tcarve) / 0.7) * (t >= tcarve)
        core = cl(1 - np.abs(b + (n4 - 0.5) * 0.3 * w) / np.maximum(w * 0.32, 1e-3))
        EM = P.get('Ember', 1.0)   # 溝底金色餘燼（作者 2026-12-22：爪痕改成黑色 ⇒ 0）
        sub = add(sub, GOLD, cl(1 - np.abs(b) / np.maximum(w * 1.3, 1e-3)) * seg * fade * heat ** 1.5 * 0.35 * EM)
        ember = np.where(heat[..., None] > 0.45, GOLD, np.array([0.85, 0.35, 0.10]))
        sub = add(sub, ember, inside * fade * core * heat * (0.55 + 0.6 * n2) * 1.1 * EM)
        sub = over(sub, np.array([0.03, 0.025, 0.025]), inside * fade * core * (1 - EM) * 0.6 * sm(0, 0.8, w))   # 黑色爪痕：溝底再壓深
        img[y0:y1, x0:x1] = sub
    return img
def claws(img, sh, t, front):
    for L_ in sh.lanes:
        te = t - sh.rel - L_['lag']; Ld = head_d(te)
        if Ld is None: continue
        grow = sm(0, 0.09, te); sink = 1 - sm(P['Travel'] - 0.06, P['Travel'] + 0.10, te)
        s_ = grow * sink
        if s_ <= 0.01: continue
        Hd = L_['S'] + sh.d * Ld
        if (Hd[1] >= FEET[1]) != front: continue
        Lc = P['ClawL'] * H * (0.35 + 0.65 * grow) * (0.7 + 0.3 * sink); Wc = P['ClawW'] * H * (0.6 + 0.4 * s_) * (1 + 0.35 * np.exp(-te / 0.08))
        tip = P['ClawTip'] * H
        x0, x1, y0, y1 = bbox([Hd + sh.d * tip, Hd - sh.d * Lc], Wc * 2.2 + 12)
        if x1 <= x0 or y1 <= y0: continue
        s, p = local(sh, Hd, x0, x1, y0, y1)               # s：相對爪頭（往前為正）
        u = cl((tip - s) / (tip + Lc))                      # 0＝爪尖、1＝尾端
        pc = P['Bend'] * H * 4 * u * (1 - u) * sh.face      # 彎月：中段往同一側拱（三道同向；往左打時鏡射）
        wv = Wc * np.where(u < 0.28, (u / 0.28) ** 0.85, ((1 - u) / 0.72) ** 1.35)   # 兩頭尖：前端很快變寬、尾巴長長收細
        o = (L_['seed'] * 31 % 500, L_['seed'] * 17 % 500)
        flow = te * 900                                      # 雜訊往後流（px）
        nS = ln(T4, s + flow, p, ks=6.0, kp=1.0, o=o)        # 沿方向拉長＝速度線
        nB = ln(T6, s + flow * 0.6, p, ks=2.0, o=o)
        e = np.abs(p - pc) / np.maximum(wv, 1e-3) + (nB - 0.5) * 0.5 * u
        inside = (s <= tip) & (s >= -Lc)
        sub = img[y0:y1, x0:x1]
        # ① 空氣擾動：爪形外一圈把背景推開
        hz = cl(1 - (e - 0.6) / 1.4) * inside * s_ * P['Haze']
        if hz.max() > 0.05:
            hx = (ln(T4, s + flow * 0.5, p, o=(o[0] + 99, o[1])) - 0.5) * hz; hy = (ln(T4, s + flow * 0.5, p, o=(o[0] + 7, o[1] + 211)) - 0.5) * hz
            yy, xx = np.mgrid[y0:y1, x0:x1].astype(np.float32)
            sub = np.dstack([nd.map_coordinates(img[..., c], [np.clip(yy + hy, 0, FH - 1), np.clip(xx + hx, 0, FW - 1)], order=1) for c in range(3)])
        # ② 黑影煙芯：中心濃、邊緣與尾巴被速度線侵蝕
        dens = cl(1 - e ** 2) * cl(0.35 + 1.1 * nS - u * 0.9) * inside
        sub = over(sub, SHADOW, dens * P['ClawAlpha'] * s_)
        # ③ 金色前緣＋爪尖：外緣一圈（只在前 60%），越前越亮
        convex = cl(((p - pc) * sh.face) / np.maximum(wv, 1e-3) * 3 + 0.5)          # 外弧那一側（拱出去的那邊）
        rim = np.exp(-((e - 0.9) / 0.14) ** 2) * convex * cl(1 - u / 0.75) ** 0.9 * inside * (0.6 + 0.6 * nS)
        tipg = np.exp(-((s - tip * 0.1) ** 2 / (0.05 * H) ** 2 + (p - pc) ** 2 / (0.012 * H) ** 2)) * 0.8   # 爪尖：細長亮點，不是圓球
        glow = cl(1 - (e - 1.0) / 0.8) * (e > 0.85) * convex * cl(1 - u / 0.7) * inside * 0.35
        sub = add(sub, GOLD, (glow + tipg) * s_)
        sub = add(sub, GOLD2, rim * 1.2 * s_)
        img[y0:y1, x0:x1] = sub
    return img
def parts(img, sh, t, front):
    for q in sh.parts:
        a = t - q['t0']
        if a < 0 or a > q['life']: continue
        g = 160 if q['kind'] != 'dust' else 20
        x = q['x'] + q['v'] * a + np.array([0, 0.5 * g * a * a])
        if (x[1] >= FEET[1]) != front: continue
        f = 1 - a / q['life']; r = q['r']
        x0, x1, y0, y1 = bbox([x], r * 2 + 3)
        if x1 <= x0 or y1 <= y0: continue
        yy, xx = np.mgrid[y0:y1, x0:x1].astype(np.float32); d2 = (xx - x[0]) ** 2 + (yy - x[1]) ** 2
        sub = img[y0:y1, x0:x1]
        if q['kind'] == 'dust':
            rr = r * (1 + 0.8 * a / q['life']); sub = over(sub, np.array([0.42, 0.38, 0.33]), np.exp(-d2 / (rr * rr)) * 0.38 * f)
        elif q['kind'] == 'rock': sub = over(sub, np.array([0.20, 0.17, 0.15]), (d2 < r * r) * f)
        else: sub = add(sub, GOLD2, np.exp(-d2 / (r * r * 1.2)) * f * 1.4)
        img[y0:y1, x0:x1] = sub
    return img
def flash(img, sh, t):
    a = t - sh.rel
    if a < 0 or a > 0.35: return img
    c = FEET + sh.d * P['Start'] * H
    x0, x1, y0, y1 = bbox([c], 140)
    yy, xx = np.mgrid[y0:y1, x0:x1].astype(np.float32)
    d = np.hypot(xx - c[0], (yy - c[1]) * 2.2); r = 10 + 120 * (1 - (1 - a / 0.35) ** 2)
    img[y0:y1, x0:x1] = add(img[y0:y1, x0:x1], GOLD, np.exp(-((d - r) / 5) ** 2) * (1 - a / 0.35) * 0.6 + np.exp(-(d / 30) ** 2) * cl(1 - a / 0.12) * 0.9)
    return img
SHOTS = [Shot(0.2, 0, 1), Shot(1.9, -145, 2), Shot(3.6, 55, 3)]
OX, OY = int(FEET[0] - 128 * K), int(FEET[1] - 193 * K)
def hero(img, t):
    cur = None
    for sh in SHOTS:
        if t >= sh.t0: cur = sh
    face = cur.face if cur else 1
    if cur and cur.t0 <= t < cur.rel: fi = ATK[min(11, int((t - cur.t0) / 0.12 * 12))]
    elif cur and cur.rel <= t < cur.rel + 0.5: fi = ATK[min(17, 11 + int((t - cur.rel) * 12))]
    else: fi = IDLE[int(t * 12) % len(IDLE)]
    if face < 0: fi = fi[:, ::-1]
    h, w = fi.shape[:2]; sub = img[OY:OY + h, OX:OX + w]
    img[OY:OY + h, OX:OX + w] = over(sub, fi[..., :3], fi[..., 3]); return img
def frame(t):
    img = floor.copy()
    for sh in SHOTS: img = gouge(img, sh, t)
    for sh in SHOTS: img = flash(img, sh, t); img = parts(img, sh, t, False); img = claws(img, sh, t, False)
    img = hero(img, t)
    for sh in SHOTS: img = parts(img, sh, t, True); img = claws(img, sh, t, True)
    return img
if __name__ == '__main__':
    mode = sys.argv[2] if len(sys.argv) > 2 else 'keys'
    if mode == 'keys':
        keys = [0.40, 0.55, 0.75, 1.2, 2.15, 2.35, 3.85, 4.05]
        S = Image.new('RGB', (4 * FW // 2, 2 * FH // 2)); dr = ImageDraw.Draw(S)
        for i, t in enumerate(keys):
            S.paste(Image.fromarray((frame(t) * 255).astype(np.uint8)).resize((FW // 2, FH // 2), Image.LANCZOS), (i % 4 * FW // 2, i // 4 * FH // 2))
            dr.text((i % 4 * FW // 2 + 6, i // 4 * FH // 2 + 4), f'{t:.2f}s', fill=(255, 255, 0))
        S.save(W + f'out/claw_keys_{V}.jpg', quality=88)
    else:   # frames a b：輸出第 a～b 張（25fps）
        a, b = int(sys.argv[3]), int(sys.argv[4]); os.makedirs(W + f'out/frames_{V}', exist_ok=True)
        for i in range(a, b):
            Image.fromarray((frame(i / 25) * 255).astype(np.uint8)).save(W + f'out/frames_{V}/{i:03d}.png')
    print('ok')
