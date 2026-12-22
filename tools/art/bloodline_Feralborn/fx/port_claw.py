# 墜神爪遊戲版驗證（2026-12-22）：把 ClawWaveFin／ClawWaveHaze／ClawWaveMark 三支 shader 的算式逐行翻成 numpy、Linear 色彩空間混色，
# 跟模擬 claw_impact_anim.py（i4 定稿）同一發、同一時間並排比對。從 repo 根目錄：python3 tools/art/bloodline_Feralborn/fx/port_claw.py
# **改 ClawWaveShot.cs 或那三支 shader 的算式要連它一起改**。
import sys, numpy as np
from PIL import Image
src = open('tools/art/bloodline_Feralborn/fx/claw_impact_anim.py', encoding='utf-8').read()
sys.argv = ['x', 'i4', '0', '0']; exec(src)
FINX = 2.0
def s2l(c): c = np.clip(c, 0, 1); return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)
def l2s(c): c = np.clip(c, 0, 1); return np.where(c <= 0.0031308, c * 12.92, 1.055 * c ** (1 / 2.4) - 0.055)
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
def ss(a, b, x): x = np.clip((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x)
NSL = 120; LAY = 21; CAL = 0.88; GAM = 1.7
def gprofile(s, y, j, T, seed, tint):
    ph = seed * 1.7 + j * 0.9
    sL = -1 + 0.93 * np.sqrt(np.clip(1 - y * y, 0, 1)) + 0.07
    tail = 0.13 * np.sin(2 * np.pi * 2.3 * y + T * 12 + ph) * (0.35 + 0.65 * (1 - y)); sT = -0.96 + tail
    ins = (s <= sL) & (s >= sT) & (y >= 0) & (y <= 1)
    soft = np.clip(np.minimum((sL - s) / 0.05, (s - sT) / 0.05), 0, 1)
    rr = np.sqrt((s + 1 - 0.07) ** 2 / 0.8649 + y * y)
    A = ins * soft * tint * (1 - 0.6 * np.clip(1 - rr, 0, 1)) * (0.45 + 1.0 * y)
    dens = ins * soft * (0.6 + 0.4 * np.clip(rr, 0, 1))
    return A, dens
def glayers(F0, d, Hf0, Lf0, thick):
    n = np.array([-d[1], d[0]]); out = []
    wcol = max(abs(n[0]) * thick / LAY * 1.3, abs(d[0]) * Lf0 / 120 * 1.4, 1.5)
    for jj in range(LAY):
        j = jj - 10; q = j / 10.5; k = max(0.35, np.sqrt(max(0, 1 - q * q)))
        Hf, Lf = Hf0 * k, Lf0 * k
        F = F0 + n * (j / 10) * thick * 0.5 - d * (1 - k) * Lf * 0.55
        out.append((j, k, F, d * Lf, Hf, wcol))
    return out
def window(relx, ax, hw):
    if abs(ax) > 1e-4:
        s0 = (relx - hw) / ax; s1 = (relx + hw) / ax; lo = np.minimum(s0, s1); hi = np.maximum(s0, s1)
    else:
        lo = np.where(np.abs(relx) <= hw, -1.0, 1.0); hi = np.zeros_like(relx)
    return np.maximum(lo, -1), np.minimum(hi, 0)
def fin_port(img_l, F0, d, Hf0, Lf0, thick, T, seed, fk):
    """img_l：Linear；座標＝螢幕像素，世界 y＝−螢幕 y"""
    Hh, Ww = img_l.shape[:2]
    L = glayers(F0, d, Hf0, Lf0, thick)
    xs = [c for j, k, F, a, Hf, w in L for c in (F[0], F[0] - a[0])]; ys = [c for j, k, F, a, Hf, w in L for c in (F[1], F[1] - a[1], F[1] + Hf)]
    x0, x1 = int(max(0, min(xs) - 10)), int(min(Ww, max(xs) + 10)); y0w, y1w = min(ys) - 10, max(ys) + 10
    r0, r1 = int(max(0, -y1w)), int(min(Hh, -y0w))
    if x1 <= x0 or r1 <= r0: return img_l
    YY, XX = np.mgrid[r0:r1, x0:x1].astype(np.float32); WX, WY = XX + 0.5, -(YY + 0.5)
    # ── Haze ──
    D = np.zeros_like(WX)
    for j, k, F, a, Hf, w in L:
        if j not in (-10, -7, -4, -2, 0, 2, 4, 7, 10): continue
        lo, hi = window(WX - F[0], a[0], w / 2)
        for m in range(3):
            s = lo + (m + 0.5) / 3 * (hi - lo); y = (WY - F[1] - a[1] * s) / Hf
            _, dn = gprofile(s, y, j, T, seed, 0); D = np.maximum(D, np.where(hi > lo, dn * k, 0))
    D *= fk
    dr = T * 40
    hx = (0.5 + (vnoise((WX + 3 + dr) / 4 + 31.7, (WY + 5) / 4 + 31.7) - 0.5) * 0.78 - 0.5) * 2 * D * 7
    hy = (0.5 + (vnoise((WX + 77 + 211) / 4 + 31.7, (WY + 13 + dr + 211) / 4 + 31.7) - 0.5) * 0.78 - 0.5) * 2 * D * 7
    sub = img_l.copy()
    from scipy import ndimage as nd
    m = D > 0.003
    for c in range(3):
        samp = nd.map_coordinates(img_l[..., c], [np.clip(YY - hy, 0, Hh - 1), np.clip(XX + hx, 0, Ww - 1)], order=1)
        sub[r0:r1, x0:x1, c] = np.where(m, samp, img_l[r0:r1, x0:x1, c])
    img_l = sub
    # ── Fin ──
    fill = s2l(np.array([0.10, 0.09, 0.11]))
    for j, k, F, a, Hf, w in L:
        lo, hi = window(WX - F[0], a[0], w / 2); ln_ = np.clip(hi - lo, 0, None)
        M = np.where(ln_ * NSL > 3, 8, 1); sumA = np.zeros_like(WX)
        for kk in range(8):
            s = lo + (kk + 0.5) / M * ln_; y = (WY - F[1] - a[1] * s) / Hf
            A, _ = gprofile(s, y, j, T, seed, 0.045 * fk); sumA += np.where(kk < M, A, 0)
        al = 1 - np.exp(-CAL * NSL * ln_ * sumA / M); al = 1 - (1 - al) ** GAM
        reg = img_l[r0:r1, x0:x1]
        img_l[r0:r1, x0:x1] = reg * (1 - al[..., None]) + fill * al[..., None]
    return img_l
def mark_port(img_l, pts, li, seed, fade, Ltot):
    pts = np.asarray(pts, float)
    keep = np.concatenate([[True], np.hypot(*np.diff(pts, axis=0).T) > 0.5]); pts = pts[keep]
    if len(pts) < 2: return img_l
    seg = np.hypot(*np.diff(pts, axis=0).T); cum = np.concatenate([[0], np.cumsum(seg)])
    w0 = 0.085 * 226; hw = 2.5 * w0
    x0, x1 = int(max(0, pts[:, 0].min() - hw)), int(min(img_l.shape[1], pts[:, 0].max() + hw)); y0, y1 = int(max(0, pts[:, 1].min() - hw)), int(min(img_l.shape[0], pts[:, 1].max() + hw))
    YY, XX = np.mgrid[y0:y1, x0:x1].astype(np.float32)
    best = np.full(XX.shape, 1e9, np.float32); A_ = np.zeros_like(best); B_ = np.zeros_like(best)
    for s in range(len(pts) - 1):
        p0, p1 = pts[s], pts[s + 1]; dv = p1 - p0; l2 = max(dv @ dv, 1e-6)
        u = np.clip(((XX - p0[0]) * dv[0] + (YY - p0[1]) * dv[1]) / l2, 0, 1)
        ex, ey = XX - (p0[0] + dv[0] * u), YY - (p0[1] + dv[1] * u); dd = np.hypot(ex, ey)
        mm = dd < best; best = np.where(mm, dd, best); A_ = np.where(mm, cum[s] + u * np.sqrt(l2), A_); B_ = np.where(mm, np.sign(ex * -dv[1] + ey * dv[0]) * dd, B_)
    a, b = A_, B_; ox, oy = seed * 37 % 500 + li * 50, seed * 53 % 500
    N = lambda cell, g, so, s_, p_: 0.5 + (vnoise(s_ / cell + so, p_ / cell + so) - 0.5) * g
    n2, n4, n6, n14 = N(2, .78, 11.3, a + ox, b + oy), N(4, .78, 47.1, a + ox, b + oy), N(6, .85, 83.9, a + ox, b + oy), N(14, .88, 5.7, a + ox, b + oy)
    w = w0 * ss(0, 0.55 * 226, a) ** 0.8 * ss(-0.02 * 226, 0.14 * 226, Ltot - a) * (0.7 + 0.6 * n14)
    nl = N(14, .88, 5.7, a / 7 + ox, li * 7 + oy + 0 * a); ng = N(14, .88, 5.7, a / 5 + oy, li * 13 + ox + 0 * a)
    w = w * (0.55 + 0.9 * nl) * ss(0.10, 0.22, ng)
    edge = np.abs(b) + (n4 - 0.5) * 0.45 * w + (n2 - 0.5) * 2.5
    ins = (edge < w) & (best < w0 * 2.5); wm = np.maximum(w, 1e-3); depth = np.clip(1 - edge / wm, 0, 1); eok = ss(0, 0.8, w)
    C = np.zeros(a.shape + (3,)); A = np.zeros_like(a)
    def ov(c, al):
        nonlocal C, A; al = np.clip(al, 0, 1)[..., None]; C = C * (1 - al) + np.asarray(c) * al; A = A * (1 - al[..., 0]) + al[..., 0]
    dark = np.array([0.10, 0.08, 0.075])[None, None] * (0.6 + 0.6 * n6[..., None]) * (1 - 0.35 * depth[..., None])
    ov(dark, ins * fade * eok * np.clip(depth * 4, 0, 1))
    shd = (edge >= w) & (edge < w * 2.6) & (best < w0 * 2.5)
    ov([0.12, 0.10, 0.09], shd * fade * (1 - np.clip((edge - w) / (1.6 * wm), 0, 1)) * 0.35 * eok)
    core = np.clip(1 - np.abs(b + (n4 - 0.5) * 0.3 * w) / np.maximum(w * 0.32, 1e-3), 0, 1)
    ov([0.03, 0.025, 0.025], ins * fade * core * 0.6 * eok)
    A2 = 1 - (1 - A) ** 2.0; Cl = s2l(np.where(A[..., None] > 1e-4, C / np.maximum(A[..., None], 1e-4), 0))
    reg = img_l[y0:y1, x0:x1]; img_l[y0:y1, x0:x1] = reg * (1 - A2[..., None]) + Cl * A2[..., None]
    return img_l
def port_frame(run, t):
    img_l = s2l(floor.copy())
    te_all = t - run.rel; k = run.idx(t)
    for li, path in enumerate(run.paths):
        delay = 0 if li == 1 else run.back_t
        pts = path[:k + 1:6, :2] if te_all >= 0 else path[:1, :2]
        if te_all >= delay: img_l = mark_port(img_l, np.vstack([pts, path[k, :2]]), li, run.seed, 1.0, run.cum[k] - (0 if li == 1 else ARROW['Back'] * H))
    img_l = s2l(hero3(l2s(img_l), t))
    for li, path in enumerate(run.paths):
        side = li != 1; delay = run.back_t if side else 0.0; te = te_all - delay
        if te < 0: continue
        x, y, th = path[k]; d = np.array([np.cos(th), -np.sin(th)])
        hk, fk = fin_state3(te)
        st = ss(0, 0.04, te) * np.exp(-max(te - 0.06, 0) / 0.11)
        sc = (ARROW['Side'] if side else ARROW['Mid']) * FINX
        img_l = fin_port(img_l, np.array([x, -y]), d, H * hk * sc * (1 - 0.42 * st), 1.05 * H * sc * (1 + st), 0.40 * H * sc, t, run.seed * 10 + li, fk)
    return Image.fromarray((l2s(img_l) * 255).astype(np.uint8))
out = []
for ri, tt in ((0, 0.14), (0, 0.40), (1, 0.30)):
    r = RUNS[ri]; t = r.rel + tt
    a = frame(t); b = port_frame(r, t)
    c = (700, 250, 2300, 1150) if ri == 0 else (300, 0, 1900, 900)
    out.append(np.hstack([np.asarray(a.convert('RGB').crop(c)), np.asarray(b.crop(c))]))
Image.fromarray(np.vstack(out)).resize((1600, 1350)).save('TempImage/bloodline_Feralborn_fx/claw/out/port_claw.jpg', quality=88)
print('ok')
