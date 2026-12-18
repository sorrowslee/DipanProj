# 遊戲版焦土 shader（Resources/Shaders/BloodlineDroughtGround.shader frag）逐行翻成 numpy，
# 在 Linear 色彩空間下疊到跟 drought_sim.py 同一張假地面上，跟模擬並排比。用法：python3 port_check.py <輸出 png>
import sys, math, numpy as np
from PIL import Image
OUT = sys.argv[1]
# 可選：--cell <×身高>  --fine <細裂紋強度>  --finescale <細裂紋相對大塊的大小>  --label <字>
def arg(k, d):
    return float(sys.argv[sys.argv.index(k) + 1]) if k in sys.argv else d
CELL_K, FINE_W, FINE_S = arg('--cell', 0.09), arg('--fine', 0.2), arg('--finescale', 0.5)   # 預設＝遊戲現行值
W, H = 380, 270
BODY = 176.0; px = 1.0           # 1 格角色像素 = 1（模擬的 1 倍座標）
rx = 0.62 * BODY; ry = rx * 0.45
cell = CELL_K * BODY
feet = np.array([W / 2, 40.0])   # 世界座標 y 朝上：腳底在離畫面底 40px
def s2l(c): c = np.asarray(c, float); return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)
def l2s(c): c = np.clip(c, 0, None); return np.where(c <= 0.0031308, c * 12.92, 1.055 * c ** (1 / 2.4) - 0.055)
def frac(x): return x - np.floor(x)
def hash21(p):
    p = frac(p * np.array([123.34, 456.21]))
    d = (p * (p + 45.32)).sum(-1, keepdims=True); p = p + d
    return frac(p[..., 0] * p[..., 1])
def vnoise(p):
    i = np.floor(p); f = frac(p)
    a = hash21(i); b = hash21(i + [1, 0]); c = hash21(i + [0, 1]); d = hash21(i + [1, 1])
    u = f * f * (3 - 2 * f)
    return (a * (1 - u[..., 0]) + b * u[..., 0]) * (1 - u[..., 1]) + (c * (1 - u[..., 0]) + d * u[..., 0]) * u[..., 1]
def vor_edge(x):
    n = np.floor(x); f = frac(x); d1 = np.full(x.shape[:-1], 8.0); d2 = d1.copy()
    for j in (-1, 0, 1):
        for i in (-1, 0, 1):
            g = np.array([i, j], float); h = hash21(n + g)
            o = np.stack([h, hash21(n + g + h[..., None] + 17.1)], -1)
            d = np.linalg.norm(g + o - f, axis=-1)
            m = d < d1; d2 = np.where(m, d1, np.minimum(d2, d)); d1 = np.where(m, d, d1)
    return d2 - d1
def ss(e0, e1, x): t = np.clip((x - e0) / (e1 - e0), 0, 1); return t * t * (3 - 2 * t)

ys, xs = np.mgrid[0:H, 0:W]
w = np.stack([xs + 0.5, (H - 1 - ys) + 0.5], -1).astype(float)   # 世界座標（y 朝上）
pp = w / px
en = 0.6 * vnoise(pp / 14) + 0.4 * vnoise(pp / 6 + 7.3)
nOff = 0.32 * (en - 0.5)
r = np.linalg.norm((w - feet) / [rx, ry], axis=-1) + nOff
heat = 1 - ss(0.35, 1.0, r)
q = np.stack([pp[..., 0], pp[..., 1] / 0.55], -1)
e1 = vor_edge(q / cell) * cell
c2 = cell * FINE_S; e2 = vor_edge(q / c2 + 31.7) * c2
crack = np.clip(np.clip(1 - e1 / 1.6, 0, 1) + FINE_W * np.clip(1 - e2 / 1.0, 0, 1), 0, 1)
plate = vnoise(pp / 6 + 11.3)
dry = s2l([0.361, 0.275, 0.196]) + s2l([0.118, 0.078, 0.055]) * plate[..., None]
LAVA = s2l([1, 0.471, 0.118]); HOT = s2l([1, 0.824, 0.471])
n = 0.6 * vnoise(np.stack([xs, ys], -1) / 18.0 + 3) + 0.4 * vnoise(np.stack([xs, ys], -1) / 5.0 + 9)
ground = s2l(np.stack([46 + 26 * n, 42 + 22 * n, 38 + 18 * n], -1) / 255)
outs = []
for pulse, t in ((0.0, 0.0), (1.0, 0.4)):
    da = ss(0.05, 0.7, heat) * 0.8
    ca = crack * ss(0.1, 0.5, heat)
    keep = np.clip(1 - 0.85 * ca, 0, 1) ** 2.2
    ripple = 0.55 + 0.45 * np.sin(2 * math.pi * (t / 1.6) - r * 5)
    heatNow = 1 - ss(0.35, 1.0, r)   # 只看目前腳下（這裡只有一個點，所以等於 heat）；_GlowAmount＝1（站定）
    gf = ss(0.35, 1.0, heatNow) ** 1.5 * (0.35 + 0.65 * pulse) * ripple * 1.0
    glow = crack * gf
    halo = (0.5 * np.exp(-(e1 / 3) ** 2) + 0.2 * np.exp(-(e2 / 2) ** 2)) * gf
    G = LAVA * (glow * 0.75 + halo * 0.4)[..., None] + (HOT - LAVA) * (glow * glow * 0.5)[..., None]
    A = (1 - (1 - da) * keep)[..., None]
    C = dry * (da * keep)[..., None] + G
    C = np.where((heat < 0.002)[..., None], 0, C); A = np.where((heat < 0.002)[..., None], 0, A)
    img = C + ground * (1 - A)
    outs.append((l2s(img) * 255).clip(0, 255).astype(np.uint8))
row = np.concatenate(outs, 1)
Image.fromarray(row).resize((row.shape[1] * 2, row.shape[0] * 2), Image.NEAREST).save(OUT)
print('寫出', OUT, '（左＝心跳最暗、右＝心跳最亮）')
