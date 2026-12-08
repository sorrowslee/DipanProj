# 路西法三階特效模擬：六片翅膀虛影（黑翼紫光、白翼白金光）浮現 → 沿各自方向刺出放大 → 從翼尖往根崩解成黑白羽毛 → 羽毛飄落到腳邊淡出。
# 用法：python3 sim_wings.py <路西法 idle 第 1 張.png> <wing_black.png> <wing_white.png> out.gif [sheet.png] [1|-1 面向]
import sys, math, numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageChops

SPR, WB, WW, OUT = sys.argv[1:5]
SHEET = sys.argv[5] if len(sys.argv) > 5 else None
FACING = float(sys.argv[6]) if len(sys.argv) > 6 else 1.0
rng = np.random.default_rng(5)
R = lambda a, b: float(rng.uniform(a, b))

# ── 畫布與角色（樞軸＝畫布中心，同遊戲）──
SC = 2; W, Hc = 900, 680; BG = (46, 44, 48)
spr = Image.open(SPR).convert('RGBA')
al = np.array(spr)[..., 3] > 20; ys = np.nonzero(al)[0]; FOOT, TOP = ys.max(), ys.min()
H = (FOOT - TOP) * SC
FEET = np.array([W / 2, Hc - 70.0])
if FACING < 0: spr = spr.transpose(Image.FLIP_LEFT_RIGHT)
spr2 = spr.resize((spr.width * SC, spr.height * SC), Image.NEAREST)
SPR_OFF = (int(FEET[0] - spr.width / 2 * SC), int(FEET[1] - FOOT * SC))

def sp2local(p):
    """序列圖像素（面向右的原圖）→ 本地座標（× 身高，原點＝腳底，x 往前、y 往上）"""
    return np.array([(p[0] - 128) * SC / H, (FOOT - p[1]) * SC / H])
def L2C(p):
    """本地座標 → 畫布像素（含面向鏡射）"""
    return np.array([FEET[0] + p[0] * FACING * H, FEET[1] - p[1] * H])

# 六片翅膀：(根, 尖) in 序列圖像素；黑＝畫面左（背後那側）、白＝畫面右
SLOTS = [('black', (111, 80), (57, 59)), ('black', (109, 93), (54, 91)), ('black', (109, 106), (60, 134)),
         ('white', (139, 80), (198, 60)), ('white', (140, 93), (203, 91)), ('white', (140, 106), (200, 122))]

# ── 翅膀貼圖：算根點與尖點（貼圖座標）──
def load_wing(path, mirror):
    im = Image.open(path).convert('RGBA')
    if mirror: im = im.transpose(Image.FLIP_LEFT_RIGHT)
    a = np.array(im)[..., 3].astype(float) / 255
    ys_, xs_ = np.nonzero(a > 0.5)
    if mirror:   # 根在右
        edge = xs_ > xs_.max() - 0.08 * im.width
    else:
        edge = xs_ < xs_.min() + 0.08 * im.width
    root = np.array([xs_[edge].mean(), ys_[edge].mean()])
    d2 = (xs_ - root[0]) ** 2 + (ys_ - root[1]) ** 2
    k = np.argmax(d2); tip = np.array([xs_[k], ys_[k]], float)
    # 每個像素的 u（沿根→尖的投影 0~1），給崩解與羽毛出生點用
    gy, gx = np.mgrid[0:im.height, 0:im.width]
    ax = tip - root; L2 = (ax ** 2).sum()
    u = ((gx - root[0]) * ax[0] + (gy - root[1]) * ax[1]) / L2
    noise = np.array(Image.fromarray((rng.random((im.height // 6 + 1, im.width // 6 + 1)) * 255).astype(np.uint8)).resize(im.size, Image.BILINEAR)).astype(float) / 255
    return dict(im=im, a=a, root=root, tip=tip, u=np.clip(u, 0, 1.2), noise=noise)
# 兩種方向都備好：翼尖在畫面右邊用原圖、在左邊用鏡射（面向左時黑白兩側會對調）
TEX = {(c, m): load_wing(pth, m) for c, pth in (('black', WB), ('white', WW)) for m in (False, True)}
# 本地座標裡黑翼朝後（−x）；但貼圖鏡射是畫面上的鏡射——面向右時黑翼在畫面左＝背後，對得上

GHOST_ALPHA = {'black': 0.62, 'white': 0.50}
GLOW = {'black': ((150, 70, 235), 0.85), 'white': ((255, 232, 185), 0.55)}
# 黑羽（2026-12-08 第二版，作者：像針葉樹的一根針）：加寬 1.6 倍、本體調亮、底下墊一層紫光暈讓整片輪廓看得出來、羽軸壓暗
FEATHER = {'black': dict(fill=(80, 68, 74), lit=(108, 94, 102), edge=(34, 28, 34), shaft=(124, 104, 136), split=(58, 48, 56), width=1.35, flipmin=0.65, halo=((150, 80, 235), 0.60)),
           'white': dict(fill=(240, 234, 224), lit=None, edge=(186, 172, 152), shaft=(200, 184, 158), split=(210, 200, 186), width=1.0, flipmin=0.45, halo=None)}
# 右半邊羽片（亮面）：中軸到右緣
def _lit_shape(n=16):
    ys_ = np.linspace(0.13, 1.0, n); pts = []
    def cx(y): return 0.05 * math.sin(math.pi * y)
    def prof(y): return math.sin(math.pi * ((y - 0.13) / 0.87) ** 0.6) * (1 - 0.35 * y)
    for y in ys_: pts.append((cx(y) + 0.19 * prof(y), y))
    for y in ys_[::-1]: pts.append((cx(y) + 0.02, y))
    p = np.array(pts); p[:, 1] -= 0.5; return p

# ── 時間軸 ──
FPS = 20; T0 = 0.4
APPEAR = 0.25; THRUST = 0.40; THRUST_STAG = 0.05; HOLD = 0.45
T_DIS = T0 + APPEAR + THRUST + THRUST_STAG * 5 + HOLD
DIS = 0.8; DIS_STAG = 0.25
TOTAL = T_DIS + DIS + DIS_STAG + 4.2
SCALE_TO = 2.0; PUSH = 0.22          # 放大倍率、沿方向推出的距離（× 身高）

def ss(e0, e1, x): x = min(max((x - e0) / (e1 - e0), 0), 1); return x * x * (3 - 2 * x)
def eob(u, k=1.4): u = min(max(u, 0), 1); u1 = u - 1; return 1 + (k + 1) * u1 ** 3 + k * u1 * u1

wings = []
dis_order = rng.permutation(np.linspace(0, DIS_STAG, 6))
for i, (col, r, t) in enumerate(SLOTS):
    wings.append(dict(col=col, root=sp2local(r), tip=sp2local(t), delay=THRUST_STAG * i, dis=dis_order[i],
                      sway=R(0, 6.28)))
    # 羽毛出生點：貼圖不透明像素隨機取 26 個
    tx = TEX[(col, False)]; yy, xx = np.nonzero(tx['a'] > 0.6)
    pick = rng.choice(len(xx), 26, replace=False)
    wings[-1]['fp'] = [(float(xx[k]), float(yy[k]), float(tx['u'][yy[k], xx[k]])) for k in pick]   # 原圖（未鏡射）座標
    wings[-1]['spawned'] = [False] * 26

def wing_xform(w, t):
    """回傳 (根的畫布座標, 旋轉角(弧度, 畫布座標), 縮放(畫布px/貼圖px), alpha 倍率, 崩解前緣 d)"""
    ta = t - T0
    a_in = ss(0, APPEAR, ta)
    u = (ta - APPEAR - w['delay']) / THRUST
    k = eob(u) if u > 0 else 0.0
    dirL = w['tip'] - w['root']; lenL = np.linalg.norm(dirL); dirN = dirL / lenL
    rootL = w['root'] + dirN * PUSH * k
    lenNow = lenL * (1.0 + (SCALE_TO - 1.0) * k)
    rootC = L2C(rootL); tipC = L2C(rootL + dirN * lenNow)
    mir = tipC[0] < rootC[0]; tx = TEX[(w['col'], mir)]
    texAx = tx['tip'] - tx['root']
    ang = math.atan2(tipC[1] - rootC[1], tipC[0] - rootC[0]) - math.atan2(texAx[1], texAx[0])
    sc = np.linalg.norm(tipC - rootC) / np.linalg.norm(texAx)
    # 停住時輕輕呼吸
    ang += math.radians(2.0 * math.sin(2.4 * t + w['sway'])) * ss(0.3, 1, max(u, 0))
    ud = (t - T_DIS - w['dis']) / DIS
    d = 1 - min(max(ud, 0), 1) ** 1.3
    return rootC, ang, sc, a_in, d, mir

def tex2canvas(w, xf, p):
    rootC, ang, sc, _, _, mir = xf; tx = TEX[(w['col'], mir)]
    p = np.array(p, float)
    if mir: p[0] = tx['im'].width - 1 - p[0]
    v = (p - tx['root']) * sc
    ca, sa = math.cos(ang), math.sin(ang)
    return rootC + np.array([v[0] * ca - v[1] * sa, v[0] * sa + v[1] * ca])

def render_wing(layer, w, xf, t):
    rootC, ang, sc, a_in, d, mir = xf
    if a_in <= 0 or d <= 0.01: return
    tx = TEX[(w['col'], mir)]
    a = tx['a'].copy()
    if d < 0.999:
        keep = tx['u'] < d + 0.16 * (tx['noise'] - 0.5)
        a = a * keep
    a = a * a_in
    # 崩解前緣附近：黑翼泛紫、白翼泛金（顏色在 glow 層處理）
    im = tx['im'].copy(); arr = np.array(im).astype(float)
    if d < 0.999:
        near = np.clip(1 - np.abs(tx['u'] - d) / 0.12, 0, 1)[..., None] * (a[..., None] > 0)
        gc = np.array(GLOW[w['col']][0], float)
        arr[..., :3] = arr[..., :3] * (1 - 0.6 * near) + gc * 0.6 * near
    arr[..., 3] = a * 255
    im = Image.fromarray(arr.clip(0, 255).astype(np.uint8))
    # 仿射：貼圖 → 畫布（PIL 要反矩陣：畫布 → 貼圖）
    ca, sa = math.cos(ang), math.sin(ang)
    inv = np.array([[ca, sa], [-sa, ca]]) / sc
    off = tx['root'] - inv @ rootC
    tf = im.transform((W, Hc), Image.AFFINE, (inv[0, 0], inv[0, 1], off[0], inv[1, 0], inv[1, 1], off[1]), resample=Image.BILINEAR)
    A = tf.getchannel('A')
    # 輪廓光：alpha 擴張＋模糊，只留輪廓外圍
    g = A.filter(ImageFilter.MaxFilter(5)).filter(ImageFilter.GaussianBlur(6))
    gcol, gstr = GLOW[w['col']]
    ga = np.array(g).astype(float) / 255 * gstr * (1 - np.array(A).astype(float) / 255)   # 只留輪廓外圍
    glow = Image.new('RGBA', (W, Hc), gcol + (0,)); glow.putalpha(Image.fromarray((np.clip(ga, 0, 1) * 255).astype(np.uint8)))
    layer.alpha_composite(glow)
    ghost = tf.copy(); ghost.putalpha(Image.fromarray((np.array(A).astype(float) * GHOST_ALPHA[w['col']]).astype(np.uint8)))
    layer.alpha_composite(ghost)

# ── 羽毛 ──
def feather_shape(n=16):
    """羽片：微彎的細長形，根部 15% 只有羽軸（沒有羽片），尾端收尖；右側較寬。"""
    pts = []
    ys_ = np.linspace(0.13, 1.0, n)
    def cx(y): return 0.05 * math.sin(math.pi * y)            # 中軸微彎
    def prof(y): return math.sin(math.pi * ((y - 0.13) / 0.87) ** 0.6) * (1 - 0.35 * y)
    for y in ys_: pts.append((cx(y) + 0.19 * prof(y), y))
    for y in ys_[::-1]: pts.append((cx(y) - 0.13 * prof(y), y))
    p = np.array(pts); p[:, 1] -= 0.5; return p
FSHAPE = feather_shape()
FLIT = _lit_shape()
FSHAFT = np.array([[0.0, -0.5], [0.05 * math.sin(math.pi * 0.5), 0.0], [0.0, 0.42]])
# 兩三道羽枝裂口（從羽軸斜斜往外的細線，畫成底色＝像羽片裂開）
FSPLIT = [np.array([[0.05, y - 0.5], [0.05 + 0.17, y - 0.5 + 0.10]]) for y in (0.42, 0.62)] + [np.array([[0.04, 0.55 - 0.5], [0.04 - 0.12, 0.55 - 0.5 + 0.08]])]
F_LEN = 0.11 * H
feathers = []

def spawn_feathers(t, xfs):
    for wi, w in enumerate(wings):
        d = xfs[wi][4]
        for k, (fx, fy, fu) in enumerate(w['fp']):
            if w['spawned'][k] or d >= fu or d >= 0.999: continue
            w['spawned'][k] = True
            p = tex2canvas(w, xfs[wi], (fx, fy))
            gy = FEET[1] + R(-0.12, 0.10) * H
            outward = (p - L2C(w['root'])); outward = outward / (np.linalg.norm(outward) + 1e-6)
            feathers.append(dict(col=w['col'], p=p.copy(), v=outward * R(10, 40) + np.array([R(-20, 20), R(-45, -10)]),
                                 vt=R(70, 105), sw=R(25, 55), sf=R(0.7, 1.3), sp=R(0, 6.28), rock=R(25, 45), base=R(0, 360),
                                 spin=R(-60, 60), flip=R(0, 6.28), fr=R(2, 4.5), size=R(0.75, 1.2), gy=gy,
                                 front=gy > FEET[1] - 0.02 * H, landed=None, alpha=0.0))

def step_feathers(t, dt):
    for f in feathers:
        if f['landed'] is None:
            f['alpha'] = min(1, f['alpha'] + dt / 0.1)
            f['v'][1] = min(f['v'][1] + 170 * dt, f['vt'])
            f['v'][0] *= 1 - 1.2 * dt
            f['p'][0] += (f['v'][0] + f['sw'] * math.sin(6.28 * f['sf'] * t + f['sp'])) * dt
            f['p'][1] += f['v'][1] * dt
            f['base'] += f['spin'] * dt; f['flip'] += f['fr'] * dt
            if f['p'][1] >= f['gy']: f['p'][1] = f['gy']; f['landed'] = t
        else:
            f['alpha'] = 1 - ss(0.45, 1.3, t - f['landed'])

def draw_feather(dr, f, t, ssf, halo_dr=None):
    if f['alpha'] <= 0.01: return
    if f['landed'] is None:
        ang = f['base'] + f['rock'] * math.sin(6.28 * f['sf'] * t + f['sp'])   # 像鐘擺一樣搖
        fm = FEATHER[f['col']]['flipmin']; sx, sy = fm + (1 - fm) * abs(math.cos(f['flip'])), 1.0
    else:
        ang = f['base']; sx, sy = 1.0, 0.5
    r = math.radians(ang); cr, sr = math.cos(r), math.sin(r); L = F_LEN * f['size']
    wmul = FEATHER[f['col']]['width']
    def tf(shape):
        q = shape * np.array([sx * wmul, 1.0]) * L
        q = np.stack([q[:, 0] * cr - q[:, 1] * sr, (q[:, 0] * sr + q[:, 1] * cr) * sy], 1) + f['p']
        return [tuple(v) for v in q * ssf]
    c = FEATHER[f['col']]; a = int(255 * f['alpha'])
    if c['halo'] and halo_dr is not None:
        hc, ha = c['halo']; halo_dr.polygon(tf(FSHAPE * np.array([1.1, 1.04])), fill=hc + (int(a * ha),))
    dr.polygon(tf(FSHAPE), fill=c['fill'] + (a,), outline=c['edge'] + (a,))
    if c['lit']: dr.polygon(tf(FLIT), fill=c['lit'] + (a,))
    for sp_ in FSPLIT: dr.line(tf(sp_), fill=c['split'] + (a,), width=max(1, int(1.0 * ssf)))
    dr.line(tf(FSHAFT), fill=c['shaft'] + (a,), width=max(1, int(1.3 * ssf)))

# ── 渲染 ──
SSF = 2
bg = Image.new('RGBA', (W, Hc), BG + (255,))
ImageDraw.Draw(bg).ellipse([FEET[0] - 0.17 * H, FEET[1] - 0.035 * H, FEET[0] + 0.17 * H, FEET[1] + 0.035 * H], fill=(30, 28, 32, 255))
frames = []; dt = 1 / FPS; nfr = int(TOTAL * FPS)
for fi in range(nfr):
    t = fi * dt
    xfs = [wing_xform(w, t) for w in wings]
    spawn_feathers(t, xfs); step_feathers(t, dt)
    back = Image.new('RGBA', (W, Hc), (0, 0, 0, 0))
    fb = Image.new('RGBA', (W * SSF, Hc * SSF), (0, 0, 0, 0)); ff = Image.new('RGBA', (W * SSF, Hc * SSF), (0, 0, 0, 0))
    hb = Image.new('RGBA', (W * SSF, Hc * SSF), (0, 0, 0, 0)); hf = Image.new('RGBA', (W * SSF, Hc * SSF), (0, 0, 0, 0))
    db, df, dhb, dhf = ImageDraw.Draw(fb), ImageDraw.Draw(ff), ImageDraw.Draw(hb), ImageDraw.Draw(hf)
    for f in feathers:
        if not f['front']: draw_feather(db, f, t, SSF, dhb)
    back.alpha_composite(hb.resize((W, Hc), Image.LANCZOS).filter(ImageFilter.GaussianBlur(3)))
    back.alpha_composite(fb.resize((W, Hc), Image.LANCZOS))
    for wi, w in enumerate(wings): render_wing(back, w, xfs[wi], t)
    for f in feathers:
        if f['front']: draw_feather(df, f, t, SSF, dhf)
    fr = bg.copy(); fr.alpha_composite(back); fr.alpha_composite(spr2, SPR_OFF)
    fr.alpha_composite(hf.resize((W, Hc), Image.LANCZOS).filter(ImageFilter.GaussianBlur(3))); fr.alpha_composite(ff.resize((W, Hc), Image.LANCZOS))
    frames.append(fr.convert('RGB'))
frames[0].save(OUT, save_all=True, append_images=frames[1:], duration=int(1000 / FPS), loop=0)
print('frames', nfr, 'H', H)
if SHEET:
    pick = [T0 + 0.15, T0 + APPEAR + 0.15, T0 + APPEAR + THRUST + 0.3, T_DIS + 0.3, T_DIS + 0.7, T_DIS + 1.5, T_DIS + 2.6, T_DIS + 3.8]
    tw, th = W // 2, Hc // 2; sh = Image.new('RGB', (tw * 4, th * 2))
    for k, p in enumerate(pick): sh.paste(frames[min(int(p * FPS), nfr - 1)].resize((tw, th), Image.LANCZOS), ((k % 4) * tw, (k // 4) * th))
    sh.save(SHEET)
