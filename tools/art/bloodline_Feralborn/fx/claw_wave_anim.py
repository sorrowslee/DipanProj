# 芬里爾專武 動態預覽（2026-12-22）。從 repo 根目錄：python3 tools/art/bloodline_Feralborn/fx/claw_wave_anim.py [版本名] [起] [迄]（25fps 第 起～迄 張）
# 外型＝claw_wave_static.py（21 片鰭疊成、橫切面橢圓、前緣大弧、尾緣波浪、無描邊、背景擾動＋淡色）；黑色半透明（作者 v17 定）。
# v18（作者 v17 意見）：①衝到底不沉回地下、原地往外散開淡掉 ②破土特效加量（大塵團、高噴石塊、起點地裂）③爪痕三道一起一次淡掉
#                      ④預覽拉長射程（4.4 H）、畫面放大，看長距離有沒有問題。
import sys, os, numpy as np
from PIL import Image
from scipy import ndimage as nd
V = sys.argv[1] if len(sys.argv) > 1 else 'v18'
A0 = int(sys.argv[2]) if len(sys.argv) > 2 else 0; A1 = int(sys.argv[3]) if len(sys.argv) > 3 else 190
src = open('tools/art/bloodline_Feralborn/fx/claw_wave_static.py', encoding='utf-8').read().split("FONT = ImageFont.truetype(")[0]
sys.argv = ['x', V]; exec(src)
FIN.update(Fill=(0.10, 0.09, 0.11), Tint=0.045, Base=0.45, TopGain=1.0)   # v19：上濃下淡、整體加濃
NS = 120
P.update(Range=4.4, Travel=1.0, FadeAll=True, GouVar=True)
# 大畫面：地板鏡射拼 5×4，芬里爾在中間
row = np.hstack([f0, f0[:, ::-1], f0, f0[:, ::-1], f0]); big = np.vstack([row, row[::-1], row, row[::-1]])
FW, FH = 2400, 1700
floor = big[:FH, :FW].copy()
FEET = np.array([1200.0, 800.0]); OX, OY = int(FEET[0] - 128 * K), int(FEET[1] - 193 * K)
SHOTS = [Shot(0.2, 0, 1), Shot(2.9, -145, 2), Shot(5.6, 35, 3)]
for sh in SHOTS:
    rng = np.random.default_rng(int(sh.t0 * 10) + 9)
    for q in sh.parts:
        if q['kind'] == 'spark': q['kind'] = 'dust'
    # 破土加量：大塵團往外湧、石塊噴高
    for L_ in sh.lanes:
        for k in range(70):
            a2 = rng.uniform(0, 2 * np.pi); sp = rng.uniform(30, 130)
            big_ = k % 3 != 0
            sh.parts.append(dict(kind='dust' if big_ else 'rock', t0=sh.rel + L_['lag'] + rng.uniform(0, 0.08), x=L_['S'] + rng.normal(0, 6, 2),
                                 v=np.array([np.cos(a2) * sp, -abs(np.sin(a2)) * sp * 0.6 - (0 if big_ else rng.uniform(90, 200))]),
                                 life=rng.uniform(0.6, 1.2) if big_ else rng.uniform(0.5, 0.8), r=rng.uniform(10, 24) if big_ else rng.uniform(1.5, 3.5)))
def fin_state(sh, L_, t):
    """回傳 (高度倍率, 散去倍率)；散去＝衝到底後原地淡掉（不沉回地下）"""
    te = t - sh.rel - L_['lag']
    if te < 0: return 0.0, 0.0
    grow = sm(0, 0.10, te) * (1 + 0.12 * np.exp(-((te - 0.11) / 0.05) ** 2))
    fade = 1 - sm(P['Travel'] - 0.08, P['Travel'] + 0.25, te)
    return grow, fade
def fin_draw(sh, t, L_, hk, fk, bufs, pass_):
    save = dict(FIN)
    spread = 1 - fk
    FIN['H'] = save['H'] * hk * (1 + 0.12 * spread); FIN['Thick'] = save['Thick'] * (1 + 0.6 * spread); FIN['L'] = save['L'] * (1 + 0.15 * spread)
    FIN['Tint'] = save['Tint'] * fk; FIN['DensMul'] = fk
    try: fin_layers(sh, t, L_, 1.0, bufs, pass_)
    finally: FIN.clear(); FIN.update(save)
def cracks(img, sh, t):
    """破土處的地裂：起點一圈放射狀裂紋＋淺坑，跟爪痕一起淡掉"""
    tend = sh.rel + max(P['Lag']) + P['Travel']; fade = 1 - sm(0, 0.30, t - (tend + P['Hold']))
    for L_ in sh.lanes:
        te = t - sh.rel - L_['lag']
        if te < 0 or fade <= 0: continue
        R = 0.32 * H * sm(0, 0.12, te); S = L_['S']
        x0, x1, y0, y1 = bbox([S], R + 4)
        if x1 <= x0 or y1 <= y0 or R < 2: continue
        yy, xx = np.mgrid[y0:y1, x0:x1].astype(np.float32); dx_, dy_ = xx - S[0], (yy - S[1]) * 1.6
        r = np.hypot(dx_, dy_); ang = np.arctan2(dy_, dx_)
        nzz = ln(T6, ang * 60, r * 0.6, o=(L_['seed'] % 300, 0))
        line = np.abs(np.sin(ang * 4.5 + nzz * 4 + L_['seed'])) < (0.07 + 0.05 * (1 - r / R))
        m = line * (r < R * (0.55 + 0.45 * nzz)) * (r > 0.05 * R) + np.exp(-(r / (0.35 * R)) ** 2) * 0.5
        img[y0:y1, x0:x1] = over(img[y0:y1, x0:x1], np.array([0.06, 0.05, 0.05]), cl(m) * 0.85 * fade)
    return img
def refract(im, Dg, t):
    ys, xs = np.nonzero(Dg > 0.003)
    if len(ys) == 0: return im
    y0, y1, x0, x1 = max(0, ys.min() - 2), min(FH, ys.max() + 3), max(0, xs.min() - 2), min(FW, xs.max() + 3)
    yy, xx = np.mgrid[y0:y1, x0:x1].astype(np.float32); D = Dg[y0:y1, x0:x1]
    hx = (ln(T4, xx, yy, o=(3 + t * 40, 5)) - 0.5) * 2 * FIN['Refract'] * D; hy = (ln(T4, xx, yy, o=(77, 13 + t * 40)) - 0.5) * 2 * FIN['Refract'] * D
    im[y0:y1, x0:x1] = np.dstack([nd.map_coordinates(im[..., c], [np.clip(yy + hy, 0, FH - 1), np.clip(xx + hx, 0, FW - 1)], order=1) for c in range(3)])
    return im
def frame(t):
    img = floor.copy()
    for sh in SHOTS: img = cracks(img, sh, t); img = gouge(img, sh, t)
    gb, gf = [], []
    for sh in SHOTS:
        for L_ in sh.lanes:
            hk, fk = fin_state(sh, L_, t)
            if hk < 0.02 or fk < 0.01: continue
            Ld = head_d(t - sh.rel - L_['lag'])
            (gb if (L_['S'] + sh.d * Ld)[1] < FEET[1] else gf).append((sh, L_, hk, fk))
    emG = np.zeros(img.shape[:2], np.float32); emS = np.zeros_like(emG)
    def do(group, im):
        if not group: return im
        Dg = np.zeros_like(emG)
        for sh, L_, hk, fk in group: fin_draw(sh, t, L_, hk, fk, (im, emG, emS, Dg), 0)
        im = refract(im, nd.gaussian_filter(Dg, 2.0), t)
        for sh, L_, hk, fk in group: fin_draw(sh, t, L_, hk, fk, (im, emG, emS, Dg), 1)
        return im
    for sh in SHOTS: img = parts(img, sh, t, False)
    img = do(gb, img)
    img = hero(img, t)
    for sh in SHOTS: img = parts(img, sh, t, True)
    img = do(gf, img)
    img = add(img, np.array([0.85, 0.86, 0.90]), emS * 0.30)
    return img
os.makedirs(f'TempImage/bloodline_Feralborn_fx/claw/out/frames_{V}', exist_ok=True)
for i in range(A0, A1):
    Image.fromarray((cl(frame(i / 25)) * 255).astype(np.uint8)).save(f'TempImage/bloodline_Feralborn_fx/claw/out/frames_{V}/{i:03d}.png')
print('ok', A0, A1)
