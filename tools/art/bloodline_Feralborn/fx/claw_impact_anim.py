# 芬里爾專武：爽快感版預覽（2026-12-22 作者：放出去就結束很平淡 → AI 建議 ①出手爆衝 ③收尾炸散＋爪痕餘震，作者：照建議做做看）。
# 從 repo 根目錄：python3 tools/art/bloodline_Feralborn/fx/claw_impact_anim.py [版本名] [起] [迄]
# 外型／爪陣＝claw_homing_anim.py（箭頭爪陣：中間 1.15 倍在前、兩側 0.85 倍落後 0.3 H）。新增：
#   出手：速度曲線爆衝（前 0.1 秒衝約 1 H，之後巡航；總射程 4.4 H／0.75 秒）、爆衝時衝擊波拉長壓矮、腳前塵土衝擊環＋起點地裂、鏡頭小震、芬里爾出手姿勢定格 0.3 秒。
#   收尾：衝到底時三團往上往兩側炸成黑霧＋碎土（衝擊波 0.18 秒內膨脹淡掉）、鏡頭震一下；0.15 秒後三道爪痕由起點到終點依序爆一次（黑霧＋碎石）。
import sys, os, numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage as nd
V = sys.argv[1] if len(sys.argv) > 1 else 'i1'
A0 = int(sys.argv[2]) if len(sys.argv) > 2 else 0; A1 = int(sys.argv[3]) if len(sys.argv) > 3 else 205
src = open('tools/art/bloodline_Feralborn/fx/claw_homing_anim.py', encoding='utf-8').read().split("RUNS = [Run(")[0]
_IMP = (V, A0, A1); sys.argv = ["x", V, "0", "0"]; exec(src); V, A0, A1 = _IMP
LIFE = 0.75; VB, VC, TAU = 18.0 * H, 4.81 * H, 0.06          # 爆衝速度、巡航速度、衰減時間 ⇒ D(0.75)≈4.4 H
def vel(te): return VC + (VB - VC) * np.exp(-max(te, 0) / TAU)
def D(te): te = min(max(te, 0), LIFE); return VC * te + (VB - VC) * TAU * (1 - np.exp(-te / TAU))
def head_d(te):
    if te < 0: return None
    return D(te)
class Run:
    def __init__(self, t0, ang0, turn, tgt0, tgtv, title, seed):
        self.t0 = t0; self.rel = t0 + 0.12; self.title = title; self.seed = seed; self.turn = turn
        self.tgt0 = np.array(tgt0, float); self.tgtv = np.array(tgtv, float)
        a0 = np.radians(ang0); n = int(LIFE / DT) + 1; sp = P['Spacing'] * H
        start = FEET + np.array([np.cos(a0), np.sin(a0)]) * P['Start'] * H
        p = start.copy(); th = a0; L = []; cum = [0.0]
        for k in range(n):
            if turn > 0:
                tg = self.target(self.rel + k * DT); want = np.arctan2(tg[1] - p[1], tg[0] - p[0])
                dth = (want - th + np.pi) % (2 * np.pi) - np.pi; th += np.clip(dth, -np.radians(turn) * DT, np.radians(turn) * DT)
            L.append((p.copy(), th)); step = (D((k + 1) * DT) - D(k * DT)); p = p + np.array([np.cos(th), np.sin(th)]) * step; cum.append(cum[-1] + step)
        cum = np.array(cum[:n]); self.cum = cum
        backd = ARROW['Back'] * H; self.back_t = np.searchsorted(cum, backd) * DT
        self.paths = []
        for o in (-1, 0, 1):
            rows = []
            for k in range(n):
                kk = k if o == 0 else max(0, np.searchsorted(cum, cum[k] - backd))
                (q, th_) = L[kk]; rows.append([q[0] - np.sin(th_) * o * sp, q[1] + np.cos(th_) * o * sp, th_])
            self.paths.append(np.array(rows))
        self.face = 1 if np.cos(a0) >= 0 else -1
        self.build_parts()
    def target(self, t): return self.tgt0 + self.tgtv * max(0.0, t - self.t0)
    def idx(self, t): return int(np.clip((t - self.rel) / DT, 0, len(self.paths[0]) - 1))
    def build_parts(self):
        rng = np.random.default_rng(self.seed * 31); self.parts = []
        tend = self.rel + LIFE
        def add_(kind, t0, x, v, life, r, front=None):
            self.parts.append(dict(kind=kind, t0=t0, x=np.array(x, float), v=np.array(v, float), life=life, r=r))
        for li, path in enumerate(self.paths):
            S = path[0, :2]; E = path[-1, :2]; dE = np.array([np.cos(path[-1, 2]), np.sin(path[-1, 2])]); delay = 0 if li == 1 else self.back_t
            # 出手：起點爆塵＋石塊
            for k in range(80):
                a2 = rng.uniform(0, 2 * np.pi); spd = rng.uniform(60, 220); big = k % 3 != 0
                add_('dust' if big else 'rock', self.rel + delay + rng.uniform(0, 0.06), S + rng.normal(0, 6, 2),
                     [np.cos(a2) * spd, -abs(np.sin(a2)) * spd * 0.6 - (0 if big else rng.uniform(100, 240))], rng.uniform(0.6, 1.1) if big else rng.uniform(0.5, 0.8), rng.uniform(12, 26) if big else rng.uniform(1.6, 3.6))
            # 收尾炸散：作者 2026-12-22 拿掉（直接消失）
            nE = np.array([-dE[1], dE[0]])
            for k in range(0):
                kind = ('mist', 'mist', 'rock', 'dust')[k % 4]
                side = rng.normal(0, 1); up = rng.uniform(60, 260)
                v = dE * rng.uniform(20, 140) + nE * side * rng.uniform(40, 160) + np.array([0, -up if kind != 'dust' else -up * 0.3])
                add_(kind, tend + rng.uniform(0, 0.05), E + nE * rng.normal(0, 10) + np.array([0, -rng.uniform(0, 0.4) * H * (1 if kind == 'mist' else 0.3)]),
                     v, rng.uniform(0.5, 0.9) if kind == 'mist' else rng.uniform(0.4, 0.8), rng.uniform(14, 30) if kind == 'mist' else (rng.uniform(1.8, 4) if kind == 'rock' else rng.uniform(10, 20)))
            # 爪痕餘震：起點→終點依序爆
            Ltot = self.cum[-1]; nseg = int(Ltot / (0.16 * H))
            for j in range(nseg):
                fr = (j + 0.5) / nseg; kk = np.searchsorted(self.cum, fr * Ltot); kk = min(kk, len(path) - 1)
                P0 = path[kk, :2]
                # 作者 2026-12-22：餘震要緊跟在衝擊波身後（不是衝完才一起爆）⇒ 那一點被衝擊波經過後 0.08 秒爆
                sarc = fr * Ltot; kp = np.searchsorted(self.cum - (0 if li == 1 else ARROW['Back'] * H), sarc); t0 = self.rel + min(kp, len(path) - 1) * DT + 0.08
                for k in range(9):
                    kind = ('mist', 'mist', 'mist', 'rock', 'rock', 'rock', 'rock', 'dust', 'dust')[k]
                    add_(kind, t0 + rng.uniform(0, 0.04), P0 + rng.normal(0, 5, 2), [rng.normal(0, 60), -rng.uniform(140, 320) if kind == 'rock' else (-rng.uniform(60, 140) if kind == 'mist' else -rng.uniform(10, 40))],
                         rng.uniform(0.45, 0.75), rng.uniform(18, 30) if kind == 'mist' else (rng.uniform(2.2, 4.2) if kind == 'rock' else rng.uniform(12, 20)))
def pdraw(img, run, t, front):
    for q in run.parts:
        a = t - q['t0']
        if a < 0 or a > q['life']: continue
        g = 420 if q['kind'] == 'rock' else (-30 if q['kind'] == 'mist' else 25)
        x = q['x'] + q['v'] * a * (np.exp(-a * 2.5) if q['kind'] == 'mist' else 1) + np.array([0, 0.5 * g * a * a])
        if (x[1] >= FEET[1]) != front: continue
        f = 1 - a / q['life']; r = q['r'] * ((1 + 1.4 * a / q['life']) if q['kind'] in ('mist', 'dust') else 1)
        x0, x1, y0, y1 = bbox([x], r * 2 + 3)
        if x1 <= x0 or y1 <= y0: continue
        yy, xx = np.mgrid[y0:y1, x0:x1].astype(np.float32); d2 = (xx - x[0]) ** 2 + (yy - x[1]) ** 2
        sub = img[y0:y1, x0:x1]
        if q['kind'] == 'dust': sub = over(sub, np.array([0.42, 0.38, 0.33]), np.exp(-d2 / (r * r)) * 0.42 * f)
        elif q['kind'] == 'mist': sub = over(sub, np.array([0.05, 0.04, 0.05]), np.exp(-d2 / (r * r)) * 0.70 * f ** 0.8)
        else: sub = over(sub, np.array([0.18, 0.15, 0.13]), (d2 < r * r) * f ** 0.3)
        img[y0:y1, x0:x1] = sub
    return img
def ring(img, run, t):
    a = t - run.rel
    if a < 0 or a > 0.45: return img
    c = FEET + np.array([np.cos(run.paths[1][0, 2]), np.sin(run.paths[1][0, 2])]) * P['Start'] * H * 0.6
    if a > 0.45: return img
    R = 20 + 1.8 * H * (1 - (1 - a / 0.45) ** 2.5)
    x0, x1, y0, y1 = bbox([c], R + 40)
    yy, xx = np.mgrid[y0:y1, x0:x1].astype(np.float32); d = np.hypot(xx - c[0], (yy - c[1]) * 2.2)
    wd = 12 + 26 * a / 0.45; f = (1 - a / 0.45)
    img[y0:y1, x0:x1] = over(img[y0:y1, x0:x1], np.array([0.14, 0.11, 0.09]), np.exp(-((d - R) / wd) ** 2) * f * 0.75)          # 深色塵牆
    img[y0:y1, x0:x1] = over(img[y0:y1, x0:x1], np.array([0.62, 0.56, 0.48]), np.exp(-((d - R + wd * 1.1) / (wd * 0.6)) ** 2) * f * 0.45)   # 內緣亮塵
    return img
def cracks2(img, run, t):
    tend = run.rel + LIFE; fade = 1 - sm(0, 0.30, t - (tend + P['Hold']))
    for li, path in enumerate(run.paths):
        te = t - run.rel - (0 if li == 1 else run.back_t)
        if te < 0 or fade <= 0: continue
        R = 0.60 * H * sm(0, 0.08, te); S = path[0, :2]
        x0, x1, y0, y1 = bbox([S], R + 4)
        if x1 <= x0 or y1 <= y0 or R < 2: continue
        yy, xx = np.mgrid[y0:y1, x0:x1].astype(np.float32); dx_, dy_ = xx - S[0], (yy - S[1]) * 1.6
        r = np.hypot(dx_, dy_); ang = np.arctan2(dy_, dx_); nzz = ln(T6, ang * 60, r * 0.6, o=(run.seed * 40 + li * 90, 0))
        line = np.abs(np.sin(ang * 4.5 + nzz * 4 + li * 1.7 + run.seed)) < (0.10 + 0.08 * (1 - r / R))
        m = line * (r < R * (0.55 + 0.45 * nzz)) * (r > 0.05 * R) + np.exp(-(r / (0.35 * R)) ** 2) * 0.5
        img[y0:y1, x0:x1] = over(img[y0:y1, x0:x1], np.array([0.04, 0.03, 0.03]), cl(m) * 0.95 * fade)
    return img
def fins_for2(run, t):
    out = []; te = t - run.rel
    if te < 0: return out
    k = run.idx(t)
    for li, path in enumerate(run.paths):
        x, y, th = path[k]; d = np.array([np.cos(th), np.sin(th)])
        sh = FakeShot(); sh.d = d; sh.n = np.array([-d[1], d[0]]); sh.face = run.face; sh.rel = run.rel
        side = li != 1; delay = run.back_t if side else 0.0
        tt_ = te - delay
        st = (sm(0, 0.04, tt_) * np.exp(-max(tt_ - 0.06, 0) / 0.11)) if tt_ >= 0 else 0.0   # 拉長壓矮：0.06 秒到最大、之後約 0.3 秒恢復
        L_ = dict(S=np.array([x, y]) - d * D(te), lag=0.0, seed=run.seed * 10 + li, scale=ARROW['Side'] if side else ARROW['Mid'], delay=delay, stretch=st)
        out.append((sh, L_))
    return out
def fin_state3(te):
    if te < 0: return 0.0, 0.0
    return sm(0, 0.07, te) * (1 + 0.12 * np.exp(-((te - 0.08) / 0.04) ** 2)), 1 - sm(LIFE - 0.02, LIFE + 0.15, te)
FINX = 2.0   # 作者 2026-12-22（i4）：衝擊波放大一倍（只放大氣刃本身，三道間距與爪痕不變）
def fin_draw(sh, t, L_, hk, fk, bufs, pass_):
    save = dict(FIN); spread = 1 - fk; sc = L_.get('scale', 1.0) * FINX; st = L_.get('stretch', 0.0)
    FIN['H'] = save['H'] * hk * sc * (1 - 0.42 * st)          # 爆衝壓矮
    FIN['L'] = save['L'] * sc * (1 + 1.0 * st)                # 爆衝拉長（最長兩倍）
    FIN['Thick'] = save['Thick'] * sc
    FIN['Tint'] = save['Tint'] * fk; FIN['DensMul'] = fk      # 收尾直接淡掉（作者：不要炸散）
    try: fin_layers(sh, t, L_, 1.0, bufs, pass_)
    finally: FIN.clear(); FIN.update(save)
RUNS = [Run(0.2, 0, 0, FEET + np.array([6.0, 0.0]) * H, (0, 0), '① 往右直線', 1),
        Run(2.8, -145, 0, FEET, (0, 0), '② 往左上直線', 2),
        Run(5.4, 0, 60, FEET + np.array([3.2, -2.2]) * H, (0, 1.2 * H), '③ 追蹤（每秒 60°）', 3)]
def hero3(img, t):
    cur = None
    for r in RUNS:
        if t >= r.t0: cur = r
    face = cur.face if cur else 1
    if cur and cur.t0 <= t < cur.rel: fi = ATK[min(11, int((t - cur.t0) / 0.12 * 12))]
    elif cur and cur.rel <= t < cur.rel + 7 / 12: fi = ATK[min(17, 11 + int((t - cur.rel) * 12))]   # 作者 2026-12-22（i4）：照正常 attack 規則——出手幀後以 BaseFps 12 播到最後一張，不定格
    else: fi = IDLE[int(t * 12) % len(IDLE)]
    if face < 0: fi = fi[:, ::-1]
    h, w = fi.shape[:2]; img[OY:OY + h, OX:OX + w] = over(img[OY:OY + h, OX:OX + w], fi[..., :3], fi[..., 3]); return img
def shake(t):   # 作者 2026-12-22：不要鏡頭震動
    return np.zeros(2, int)
    s = np.zeros(2)
    for r in RUNS:
        for t0, amp in ((r.rel, 7.0), (r.rel + LIFE, 10.0)):
            a = t - t0
            if 0 <= a < 0.16: s += amp * np.exp(-a / 0.05) * np.array([np.sin(a * 190), np.cos(a * 230)])
    return s.round().astype(int)
def frame(t):
    img = floor.copy()
    for r in RUNS: img = cracks2(img, r, t); img = gouge_path(img, r, t); img = ring(img, r, t)
    cur = None
    for r in RUNS:
        if t >= r.t0 - 0.6: cur = r
    if cur is not None and cur.turn > 0 and t < cur.rel + LIFE + 0.6:
        tg = cur.target(t); x0, x1, y0, y1 = bbox([tg], 40)
        if x1 > x0 and y1 > y0:
            yy, xx = np.mgrid[y0:y1, x0:x1].astype(np.float32); d = np.hypot(xx - tg[0], (yy - tg[1]) * 1.6)
            img[y0:y1, x0:x1] = over(img[y0:y1, x0:x1], np.array([0.75, 0.12, 0.10]), cl(1 - np.abs(d - 26) / 4) + cl(1 - d / 8))
    gb, gf = [], []
    for r in RUNS:
        for sh, L_ in fins_for2(r, t):
            hk, fk = fin_state3(t - r.rel - L_['delay'])
            if t - r.rel > LIFE: hk, fk = fin_state3(t - r.rel)
            if hk < 0.02 or fk < 0.01: continue
            (gb if (L_['S'] + sh.d * D(t - sh.rel))[1] < FEET[1] else gf).append((sh, L_, hk, fk))
    emG = np.zeros(img.shape[:2], np.float32); emS = np.zeros_like(emG)
    def do(group, im):
        if not group: return im
        Dg = np.zeros_like(emG)
        for sh, L_, hk, fk in group: fin_draw(sh, t, L_, hk, fk, (im, emG, emS, Dg), 0)
        im = refract(im, nd.gaussian_filter(Dg, 2.0), t)
        for sh, L_, hk, fk in group: fin_draw(sh, t, L_, hk, fk, (im, emG, emS, Dg), 1)
        return im
    for r in RUNS: img = pdraw(img, r, t, False)
    img = do(gb, img); img = hero3(img, t)
    for r in RUNS: img = pdraw(img, r, t, True)
    img = do(gf, img)
    img = add(img, np.array([0.85, 0.86, 0.90]), emS * 0.30)
    s = shake(t)
    if s.any(): img = np.roll(img, (s[1], s[0]), axis=(0, 1))
    im = Image.fromarray((cl(img) * 255).astype(np.uint8))
    if cur is not None: ImageDraw.Draw(im).text((30, 20), cur.title, fill=(255, 255, 0), font=FONT)
    return im
os.makedirs(f'TempImage/bloodline_Feralborn_fx/claw/out/frames_{V}', exist_ok=True)
for i in range(A0, A1):
    frame(i / 25).save(f'TempImage/bloodline_Feralborn_fx/claw/out/frames_{V}/{i:03d}.png')
print('ok', A0, A1)
