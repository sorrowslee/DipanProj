# 慾望地獄暫代美術（ChatGPT 產圖暫時失敗時用；之後換 GPT 版）
import numpy as np, cv2, cairocffi as cairo
from PIL import Image

def heart_mask(S, scale=0.36, cx=0.5, cy=0.53):
    y, x = np.mgrid[0:S, 0:S].astype(np.float32) / S
    X = (x - cx) / scale; Y = -(y - cy) / scale
    f = (X**2 + Y**2 - 1)**3 - X**2 * Y**3
    return (f <= 0).astype(np.uint8)

def smooth_alpha(m, S):
    big = cv2.resize(m * 255, (S, S), interpolation=cv2.INTER_AREA)
    return big

def bomb(S=500, ss=2):
    N = S * ss
    m = heart_mask(N, scale=0.34, cy=0.56)
    d = cv2.distanceTransform(m, cv2.DIST_L2, 5)
    dm = d.max()
    t = np.clip(d / (dm * 0.55), 0, 1)
    h = np.sqrt(1 - (1 - t)**2) * dm * 0.55
    gy, gx = np.gradient(cv2.GaussianBlur(h, (0, 0), N / 180))
    nz = np.ones_like(h)
    n = np.dstack([-gx, -gy, nz]); n /= np.linalg.norm(n, axis=2, keepdims=True)
    L = np.array([-0.55, -0.6, 0.6]); L /= np.linalg.norm(L)
    diff = np.clip((n * L).sum(2), 0, 1)
    H = L + np.array([0, 0, 1.0]); H /= np.linalg.norm(H)
    spec = np.clip((n * H).sum(2), 0, 1) ** 40
    rim = (1 - n[..., 2]) ** 2
    g = 0.50 + 0.38 * diff + 0.55 * spec - 0.10 * rim
    # 細環帶（往右下彎的一道淺弧）
    y, x = np.mgrid[0:N, 0:N].astype(np.float32) / N
    band = np.exp(-((np.hypot(x - 0.2, y - 0.05) - 0.62) / 0.012) ** 2)
    g = g - band * 0.10 * m
    g = np.clip(g, 0.35, 1.0)
    rgb = np.dstack([g, g, g])
    a = m.astype(np.float32)
    img = np.dstack([rgb, a])
    img = cv2.resize(img, (S, S), interpolation=cv2.INTER_AREA)
    out = (np.clip(img, 0, 1) * 255).astype(np.uint8)
    pil = Image.fromarray(out, 'RGBA')
    # 引信蓋＋引信（cairo 疊上去）
    surf = cairo.ImageSurface(cairo.FORMAT_ARGB32, S, S)
    c = cairo.Context(surf)
    cx, top = S * 0.5, S * 0.56 - 0.34 * S * 0.98   # 凹口附近
    top = S * 0.275
    # 引信（彎線）
    c.set_line_cap(cairo.LINE_CAP_ROUND)
    c.set_source_rgba(0.42, 0.42, 0.42, 1); c.set_line_width(S * 0.022)
    c.move_to(cx, top - S * 0.02); c.curve_to(cx + S * 0.01, top - S * 0.09, cx + S * 0.08, top - S * 0.10, cx + S * 0.09, top - S * 0.16); c.stroke()
    c.set_source_rgba(0.78, 0.78, 0.78, 1); c.set_line_width(S * 0.008)
    c.move_to(cx - S * 0.002, top - S * 0.025); c.curve_to(cx + S * 0.008, top - S * 0.09, cx + S * 0.075, top - S * 0.10, cx + S * 0.085, top - S * 0.155); c.stroke()
    # 金屬蓋（小圓柱）
    w, hh = S * 0.075, S * 0.045
    grad = cairo.LinearGradient(cx - w, 0, cx + w, 0)
    grad.add_color_stop_rgba(0, 0.55, 0.55, 0.55, 1); grad.add_color_stop_rgba(0.3, 0.95, 0.95, 0.95, 1); grad.add_color_stop_rgba(1, 0.45, 0.45, 0.45, 1)
    c.set_source(grad); c.rectangle(cx - w, top - hh * 0.6, 2 * w, hh); c.fill()
    c.save(); c.translate(cx, top - hh * 0.6); c.scale(w, hh * 0.35); c.arc(0, 0, 1, 0, 2 * np.pi); c.restore()
    c.set_source_rgba(0.85, 0.85, 0.85, 1); c.fill()
    buf = np.ndarray((S, S, 4), np.uint8, surf.get_data())
    top_rgba = np.dstack([buf[..., 2], buf[..., 1], buf[..., 0], buf[..., 3]])  # BGRA premult → RGBA(premult)
    ov = Image.fromarray(top_rgba.copy(), 'RGBA')
    # premultiplied → straight
    arr = np.array(ov).astype(np.float32); al = arr[..., 3:4] / 255
    arr[..., :3] = np.where(al > 0, arr[..., :3] / np.maximum(al, 1e-6), 0)
    ov = Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8), 'RGBA')
    pil = Image.alpha_composite(pil, ov)
    return pil

def noise(S, scale, seed):
    rng = np.random.default_rng(seed)
    n = rng.random((S // scale + 2, S // scale + 2)).astype(np.float32)
    return cv2.resize(n, (S, S), interpolation=cv2.INTER_CUBIC)

def pool(S=512):
    y, x = np.mgrid[0:S, 0:S].astype(np.float32) / S
    r = np.hypot(x - 0.5, y - 0.5) * 2
    fbm = sum(noise(S, s, i) * w for i, (s, w) in enumerate([(64, .5), (24, .3), (8, .2)]))
    edge = 0.86 + (fbm - 0.5) * 0.10
    body = np.clip((edge - r) / 0.10, 0, 1)            # 不規則圓
    a = body * (0.55 + 0.30 * np.clip(1 - r, 0, 1)) * (0.8 + 0.4 * (fbm - 0.5))
    # 散布的淡愛心
    hearts = np.zeros((S, S), np.float32)
    rng = np.random.default_rng(7)
    glow = np.zeros((S, S), np.float32)
    for i in range(9):
        ang = rng.random() * 2 * np.pi; rr = np.sqrt(rng.random()) * 0.62
        cx, cy = 0.5 + np.cos(ang) * rr / 2, 0.5 + np.sin(ang) * rr / 2
        sc = 0.03 + rng.random() * 0.025
        m = heart_mask(S, scale=sc, cx=cx, cy=cy).astype(np.float32)
        m = cv2.GaussianBlur(m, (0, 0), 2.0)
        hearts = np.maximum(hearts, m * (0.6 + 0.4 * rng.random()))
    hearts *= body
    # 外圈亮環
    ring = np.exp(-((r - edge * 0.93) / 0.045) ** 2) * body
    g = np.clip(0.62 + 0.25 * (1 - r) + 0.15 * hearts, 0, 1)
    rgba = np.dstack([g, g, g, np.clip(a + hearts * 0.12, 0, 1)])
    glow = np.clip(hearts * 0.45 + ring * 0.8 + 0.12 * body * fbm, 0, 1)
    p = Image.fromarray((rgba * 255).astype(np.uint8), 'RGBA')
    gl = Image.fromarray((np.dstack([np.ones_like(glow)] * 3 + [glow]) * 255).astype(np.uint8), 'RGBA')
    return p, gl

if __name__ == '__main__':
    b = bomb(); b.save('weapon_lustheart.png')
    p, gl = pool(); p.save('heart_pool.png'); gl.save('heart_pool_glow.png')
    print('ok')
