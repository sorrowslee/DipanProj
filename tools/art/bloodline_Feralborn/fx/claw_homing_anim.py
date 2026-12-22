# 芬里爾專武：追蹤試看（2026-12-22 作者：三道能不能一起追蹤？不確定，要試試才知道）。
# 從 repo 根目錄：python3 tools/art/bloodline_Feralborn/fx/claw_homing_anim.py [版本名] [起] [迄]
# 三段：①爪陣、追蹤慢（60°/秒＝lv1）②爪陣、追蹤快（180°/秒＝lv5）③現況：三道各自追（120°/秒＝lv3）當對照。
# 爪陣＝中間那道帶頭追蹤、左右兩道每一刻放在「帶頭當下方向」的左右偏一個間距（＝平行曲線）。子彈等速（同遊戲），射程 4.4 H／1 秒。
# 爪痕改成沿路記錄點的帶子（彎的路線也對）。外型＝claw_wave_anim.py v19。
import sys, os, numpy as np
from PIL import Image, ImageDraw, ImageFont
from scipy import ndimage as nd
V = sys.argv[1] if len(sys.argv) > 1 else 'h1'
A0 = int(sys.argv[2]) if len(sys.argv) > 2 else 0; A1 = int(sys.argv[3]) if len(sys.argv) > 3 else 215
src = open('tools/art/bloodline_Feralborn/fx/claw_wave_anim.py', encoding='utf-8').read().split("os.makedirs(f'TempImage")[0]
_A = (A0, A1); sys.argv = ['x', V, '0', '0']; exec(src); A0, A1 = _A
FONT = ImageFont.truetype('/usr/share/fonts/opentype/noto/NotoSansCJK-Regular.ttc', 30)
LIFE = float(os.environ.get('CLAW_LIFE', '0.75')); SPEED = 4.4 * H / LIFE; DT = 1 / 240
ARROW = dict(Back=0.30, Mid=1.15, Side=0.85)   # 作者 2026-12-22：中間最大、最前；兩側小一點、落後一點
class Run:
    def __init__(self, t0, ang0, turn, formation, tgt0, tgtv, title, seed):
        self.back = 0
        self.t0 = t0; self.rel = t0 + 0.12; self.title = title; self.seed = seed
        self.tgt0 = np.array(tgt0, float); self.tgtv = np.array(tgtv, float)
        a0 = np.radians(ang0); n = int(LIFE / DT) + 1
        offs = (-1, 0, 1); sp = P['Spacing'] * H
        start = FEET + np.array([np.cos(a0), np.sin(a0)]) * P['Start'] * H
        self.paths = []
        if formation:
            p = start.copy(); th = a0; L = []
            for k in range(n):
                tg = self.target(self.rel + k * DT); want = np.arctan2(tg[1] - p[1], tg[0] - p[0])
                dth = (want - th + np.pi) % (2 * np.pi) - np.pi; th += np.clip(dth, -np.radians(turn) * DT, np.radians(turn) * DT)
                L.append((p.copy(), th)); p = p + np.array([np.cos(th), np.sin(th)]) * SPEED * DT
            back = int(ARROW['Back'] * H / (SPEED * DT)) if formation == 'arrow' else 0
            self.back = back
            for o in offs:
                kb = back if o != 0 else 0
                self.paths.append(np.array([[L[max(0, k - kb)][0][0] + -np.sin(L[max(0, k - kb)][1]) * o * sp, L[max(0, k - kb)][0][1] + np.cos(L[max(0, k - kb)][1]) * o * sp, L[max(0, k - kb)][1]] for k in range(len(L))]))
        else:
            for o in offs:
                p = start + np.array([-np.sin(a0), np.cos(a0)]) * o * sp; th = a0; L = []
                for k in range(n):
                    tg = self.target(self.rel + k * DT); want = np.arctan2(tg[1] - p[1], tg[0] - p[0])
                    dth = (want - th + np.pi) % (2 * np.pi) - np.pi; th += np.clip(dth, -np.radians(turn) * DT, np.radians(turn) * DT)
                    L.append([p[0], p[1], th]); p = p + np.array([np.cos(th), np.sin(th)]) * SPEED * DT
                self.paths.append(np.array(L))
        self.face = 1 if np.cos(a0) >= 0 else -1
    def target(self, t): return self.tgt0 + self.tgtv * max(0.0, t - self.t0)
    def idx(self, t): return int(np.clip((t - self.rel) / DT, 0, len(self.paths[0]) - 1))
def gouge_path(img, run, t):
    tend = run.rel + LIFE; fade = 1 - sm(0, 0.30, t - (tend + P['Hold']))
    if t < run.rel or fade <= 0: return img
    k1 = run.idx(t)
    for li, path in enumerate(run.paths):
        pts = path[:k1 + 1:6, :2]
        keep = np.concatenate([[True], np.hypot(*np.diff(pts, axis=0).T) > 0.5]); pts = pts[keep]   # 去掉重複點（兩側落後時起點會重複）
        if len(pts) < 2: continue
        seglen = np.hypot(*np.diff(pts, axis=0).T); cum = np.concatenate([[0], np.cumsum(seglen)]); Ltot = cum[-1]
        w0 = P['GouW'] * H
        x0, x1, y0, y1 = bbox(pts, w0 * 3)
        if x1 <= x0 or y1 <= y0: continue
        yy, xx = np.mgrid[y0:y1, x0:x1].astype(np.float32)
        best = np.full(xx.shape, 1e9, np.float32); A = np.zeros_like(best); B = np.zeros_like(best)
        for s in range(len(pts) - 1):
            p0, p1 = pts[s], pts[s + 1]; dv = p1 - p0; l2 = max(dv @ dv, 1e-6)
            u = np.clip(((xx - p0[0]) * dv[0] + (yy - p0[1]) * dv[1]) / l2, 0, 1)
            ex, ey = xx - (p0[0] + dv[0] * u), yy - (p0[1] + dv[1] * u); d = np.hypot(ex, ey)
            m = d < best; best = np.where(m, d, best); A = np.where(m, cum[s] + u * np.sqrt(l2), A)
            B = np.where(m, np.sign(ex * -dv[1] + ey * dv[0]) * d, B)
        a, b = A, B; o = (run.seed * 37 % 500 + li * 50, run.seed * 53 % 500)
        n2, n4, n6, n14 = ln(T2, a, b, o=o), ln(T4, a, b, o=o), ln(T6, a, b, o=o), ln(T14, a, b, o=o)
        w = w0 * sm(0, 0.55 * H, a) ** 0.8 * sm(-0.02 * H, 0.14 * H, Ltot - a) * (0.7 + 0.6 * n14)
        nl = ln(T14, a, b * 0 + li * 7.0, ks=7.0, o=o); ng = ln(T14, a, b * 0 + li * 13.0, ks=5.0, o=(o[1], o[0]))
        w = w * (0.55 + 0.9 * nl) * sm(0.10, 0.22, ng)
        edge = np.abs(b) + (n4 - 0.5) * 0.45 * w + (n2 - 0.5) * 2.5
        inside = (edge < w) & (best < w0 * 2.5); depth = cl(1 - edge / np.maximum(w, 1e-3))
        dark = np.array([0.10, 0.08, 0.075]) * (0.6 + 0.6 * n6[..., None]) * (1 - 0.35 * depth[..., None])
        sub = img[y0:y1, x0:x1]
        sub = over(sub, dark, inside * fade * sm(0.0, 0.8, w) * cl(depth * 4))
        shd = (edge >= w) & (edge < w * 2.6) & (best < w0 * 2.5)
        sub = over(sub, np.array([0.12, 0.10, 0.09]), shd * fade * (1 - cl((edge - w) / (1.6 * np.maximum(w, 1e-3)))) * 0.35 * sm(0, 0.8, w))
        core = cl(1 - np.abs(b + (n4 - 0.5) * 0.3 * w) / np.maximum(w * 0.32, 1e-3))
        sub = over(sub, np.array([0.03, 0.025, 0.025]), inside * fade * core * 0.6 * sm(0, 0.8, w))
        img[y0:y1, x0:x1] = sub
    return img
class FakeShot: pass
def fins_for(run, t):
    """把每道目前的頭（位置＋方向）包成 fin_layers 吃的 Shot／lane（head_d 用「已走距離」，S＝頭往回推）"""
    out = []
    te = t - run.rel
    if te < 0: return out
    k = run.idx(t); Ld = SPEED * min(te, LIFE)
    for li, path in enumerate(run.paths):
        x, y, th = path[k]; d = np.array([np.cos(th), np.sin(th)])
        sh = FakeShot(); sh.d = d; sh.n = np.array([-d[1], d[0]]); sh.face = run.face; sh.rel = run.rel
        side = li != 1 and run.back > 0
        L_ = dict(S=np.array([x, y]) - d * Ld, lag=0.0, seed=run.seed * 10 + li, scale=(ARROW['Side'] if side else ARROW['Mid']) if run.back > 0 else 1.0,
                  delay=(run.back * DT) if side else 0.0)
        out.append((sh, L_))
    return out
_head_d = head_d
def head_d(te):   # 等速（同遊戲）
    if te < 0: return None
    return SPEED * min(te, LIFE)
P['Travel'] = LIFE
def fin_draw(sh, t, L_, hk, fk, bufs, pass_):   # 覆寫：每道自己的大小
    save = dict(FIN); spread = 1 - fk; sc = L_.get('scale', 1.0)
    FIN['H'] = save['H'] * hk * sc * (1 + 0.12 * spread); FIN['Thick'] = save['Thick'] * sc * (1 + 0.6 * spread); FIN['L'] = save['L'] * sc * (1 + 0.15 * spread)
    FIN['Tint'] = save['Tint'] * fk; FIN['DensMul'] = fk
    try: fin_layers(sh, t, L_, 1.0, bufs, pass_)
    finally: FIN.clear(); FIN.update(save)
def fin_state2(te):
    if te < 0: return 0.0, 0.0
    return sm(0, 0.10, te) * (1 + 0.12 * np.exp(-((te - 0.11) / 0.05) ** 2)), 1 - sm(LIFE - 0.08, LIFE + 0.25, te)
RUNS = [Run(0.2, 0, 0, 'arrow', FEET + np.array([6.0, 0.0]) * H, (0, 0), '① 箭頭爪陣・直線（中間大且在前、兩側小且落後）', 1),
        Run(2.6, 0, 60, 'arrow', FEET + np.array([3.2, -2.2]) * H, (0, 1.2 * H), '② 箭頭爪陣・追蹤慢（每秒 60°＝lv1）', 2),
        Run(5.0, 0, 180, 'arrow', FEET + np.array([2.6, -2.4]) * H, (0, 2.0 * H), '③ 箭頭爪陣・追蹤快（每秒 180°＝lv5）', 3)]
SHOTS = []
def hero2(img, t):
    cur = None
    for r in RUNS:
        if t >= r.t0: cur = r
    if cur and cur.t0 <= t < cur.rel: fi = ATK[min(11, int((t - cur.t0) / 0.12 * 12))]
    elif cur and cur.rel <= t < cur.rel + 0.5: fi = ATK[min(17, 11 + int((t - cur.rel) * 12))]
    else: fi = IDLE[int(t * 12) % len(IDLE)]
    h, w = fi.shape[:2]; img[OY:OY + h, OX:OX + w] = over(img[OY:OY + h, OX:OX + w], fi[..., :3], fi[..., 3]); return img
def frame(t):
    img = floor.copy()
    cur = None
    for r in RUNS:
        if t >= r.t0 - 0.6: cur = r
    for r in RUNS: img = gouge_path(img, r, t)
    # 目標（假怪）：紅圈
    if cur is not None and t < cur.rel + LIFE + 0.6 and cur.title.find('直線') < 0:
        tg = cur.target(t); x0, x1, y0, y1 = bbox([tg], 40)
        yy, xx = np.mgrid[y0:y1, x0:x1].astype(np.float32); d = np.hypot(xx - tg[0], (yy - tg[1]) * 1.6)
        img[y0:y1, x0:x1] = over(img[y0:y1, x0:x1], np.array([0.75, 0.12, 0.10]), cl(1 - np.abs(d - 26) / 4) + cl(1 - d / 8))
    gb, gf = [], []
    for r in RUNS:
        for sh, L_ in fins_for(r, t):
            hk, fk = fin_state2(t - r.rel - L_['delay'])
            if t - r.rel - L_['delay'] > LIFE: hk, fk = fin_state2(t - r.rel)   # 兩側跟中間同時散
            if hk < 0.02 or fk < 0.01: continue
            Ld = head_d(t - sh.rel)
            (gb if (L_['S'] + sh.d * Ld)[1] < FEET[1] else gf).append((sh, L_, hk, fk))
    emG = np.zeros(img.shape[:2], np.float32); emS = np.zeros_like(emG)
    def do(group, im):
        if not group: return im
        Dg = np.zeros_like(emG)
        for sh, L_, hk, fk in group: fin_draw(sh, t, L_, hk, fk, (im, emG, emS, Dg), 0)
        im = refract(im, nd.gaussian_filter(Dg, 2.0), t)
        for sh, L_, hk, fk in group: fin_draw(sh, t, L_, hk, fk, (im, emG, emS, Dg), 1)
        return im
    img = do(gb, img); img = hero2(img, t); img = do(gf, img)
    img = add(img, np.array([0.85, 0.86, 0.90]), emS * 0.30)
    im = Image.fromarray((cl(img) * 255).astype(np.uint8))
    if cur is not None: ImageDraw.Draw(im).text((30, 20), cur.title, fill=(255, 255, 0), font=FONT)
    return im
os.makedirs(f'TempImage/bloodline_Feralborn_fx/claw/out/frames_{V}', exist_ok=True)
for i in range(A0, A1):
    frame(i / 25).save(f'TempImage/bloodline_Feralborn_fx/claw/out/frames_{V}/{i:03d}.png')
print('ok', A0, A1)
