# 岩漿柱 v2（2026-12-18 方案一）預覽：DipanLavaPillar／DipanLavaPool 新 frag 逐行翻 numpy，疊在實機截圖的地板上。
# 單位：像素格（1 格 ≈ 實機 1 螢幕像素）。改 shader 要連這支一起改；放在 tools/art/bloodline_Jiangshi/fx/，用法 python3 lava_preview_v2.py [時間秒…] → preview.png。
import numpy as np, sys
from PIL import Image

def frac(x): return x - np.floor(x)
def hsh(ix, iy, s): return frac(np.sin(ix*127.1 + iy*311.7 + s*74.7) * 43758.5453)
def noise(x, y, s):
    x = np.asarray(x, float); y = np.asarray(y, float) + 0*x; x = x + 0*y
    ix, iy = np.floor(x), np.floor(y); fx, fy = x-ix, y-iy
    ux, uy = fx*fx*(3-2*fx), fy*fy*(3-2*fy)
    a, b, c, d = hsh(ix, iy, s), hsh(ix+1, iy, s), hsh(ix, iy+1, s), hsh(ix+1, iy+1, s)
    return (a*(1-ux)+b*ux)*(1-uy) + (c*(1-ux)+d*ux)*uy
def fbm(x, y, s): return 0.55*noise(x, y, s) + 0.3*noise(x*2.1, y*2.1, s+3) + 0.15*noise(x*4.3, y*4.3, s+7)
X = np.array([0, .12, .28, .48, .68, .86, 1.0])
C = np.array([[28,18,16],[70,22,14],[150,34,12],[225,80,18],[255,150,36],[255,215,110],[255,245,200]])/255
def ramp(h):
    h = np.clip(h, 0, 1); return np.stack([np.interp(h, X, C[:, k]) for k in range(3)], -1)
def s2l(c): c = np.asarray(c, float); return np.where(c <= 0.04045, c/12.92, ((c+0.055)/1.055)**2.4)
def l2s(c): c = np.clip(c, 0, None); return np.where(c <= 0.0031308, c*12.92, 1.055*c**(1/2.4)-0.055)
def ss(a, b, x): t = np.clip((x-a)/(b-a), 0, 1); return t*t*(3-2*t)
def sat(x): return np.clip(x, 0, 1)

def vor_edge(x, y):
    nx, ny = np.floor(x), np.floor(y); fx, fy = x-nx, y-ny
    d1 = np.full(x.shape, 8.0); d2 = np.full(x.shape, 8.0)
    for j in (-1, 0, 1):
        for k in (-1, 0, 1):
            h = hsh(nx+k, ny+j, 1.0)
            ox = h; oy = hsh(nx+k+h+17.1, ny+j+h+17.1, 2.0)
            d = np.sqrt((k+ox-fx)**2 + (j+oy-fy)**2)
            m = d < d1
            d2 = np.where(m, d1, np.minimum(d2, d)); d1 = np.where(m, d, d1)
    return d2 - d1

GLOW = s2l([1.0, 0.43, 0.12])

# ── DipanLavaPillar v2 frag ──
def pillar(dx, up, hc, w, ws, temp, sd, t, fade, glowGain=0.45):
    sy = -up
    hc = max(hc, 1.0); w = max(w, 1.0)
    v = up/hc; vc = sat(v)
    bulge = (fbm(vc*2.6 - t*3.2, sd*0.1, sd) - 0.5)*2
    jit = (noise(sy*0.22/ws + t*14, sd, sd+1) - 0.5)*2
    fe = (fbm(sy*0.06 + t*5, sd+2, sd+3) - 0.5)*2
    grow = sat(hc/(w*1.5))                         # 矮的時候（鼓起、崩到底）底部不外擴成一條寬帶
    fl = sat(1 - v*5)
    hw = w*(1 - 0.38*vc)*(1 + 0.45*grow*fl*fl)*(1 + 0.28*bulge + 0.07*jit) + 1.5*fe
    hw = hw*(0.35 + 0.65*sat(hc/(w*0.8)))         # 鼓起、崩到最後是一小丘，不是一條橫線
    hw = np.maximum(hw, 1)
    uu = np.minimum(np.abs(dx)/hw, 1.5)
    vtop = 1 - 0.22*uu*uu + 0.11*(noise(dx*0.33/ws + sd, t*11, 6) - 0.5)*2
    bottomN = (4 + 6*noise(dx*0.15 + sd, sd+4, 9))*grow
    # 柔邊：側邊 3 格、柱頂 5 格、底部往岩漿池淡進 12 格
    dSide = hw - np.abs(dx); dTop = hc*vtop - up
    a = ss(0, 3.0, dSide)*ss(0, 5.0, dTop)*ss(-bottomN, -bottomN + 12*grow + 1, up)
    u = np.minimum(np.abs(dx)/hw, 1.0)
    n = np.sqrt(1 - u*u)                           # 圓柱明暗：中間亮、兩側暗紅（不到黑）
    fy = (sy + t*300*ws)
    big = fbm(dx*0.06/ws, fy*0.035/ws, sd)
    crust = ss(0.56, 0.70, fbm(dx*0.11/ws, fy*0.06/ws, sd+5))   # 冷殼塊（暗紅，跟著往上流）
    fine = fbm(dx*0.15, (sy + t*320)*0.09, sd+11)
    heat = 0.20 + 0.44*n + 0.12*vc + (big - 0.5)*0.6 + (fine - 0.5)*0.22 - 0.30*crust*(0.4 + 0.6*n)
    heat = heat*temp
    col = s2l(ramp(heat))
    # 柱外光暈（加色）：離柱身的距離
    dOut = np.where(dTop > 0, np.maximum(-dSide, 0), np.maximum(-dTop, 0) + np.maximum(-dSide, 0))
    g = np.exp(-(dOut/(w*0.5))**2)*glowGain*temp*(1 - a)
    rgb = (col*a[..., None] + GLOW*g[..., None])*fade
    return rgb, a*fade

# ── DipanLavaPool v2 frag（＋地面光暈）──
def pool(px_, py_, cx, cy, rx, ry, poolT, poolFade, sd, t, ws, glow, gx, gy, cell=22.0):
    ys = -py_
    rgb = np.zeros(px_.shape + (3,)); A = np.zeros(px_.shape)
    if rx > 1:
        r = np.sqrt(((px_-cx)/rx)**2 + ((py_-cy)/ry)**2) + 0.24*(fbm(px_/(6*ws), ys/(6*ws), sd) - 0.5)
        m = 1 - ss(0.80, 1.0, r)
        wx_ = px_ + 9*(noise(px_/14, ys/14, sd+31) - 0.5); wy_ = ys + 9*(noise(px_/14, ys/14, sd+37) - 0.5)   # 扭一下，裂縫不要像磁磚
        e = vor_edge(wx_/cell, wy_/0.55/cell)*cell
        seam = sat(1 - e/2.2)*(0.55 + 0.45*noise(px_/9, ys/9, sd+41))
        halo = np.exp(-(e/4.0)**2)
        flow = fbm(px_*0.06/ws + t*0.6, ys*0.12/ws, sd)
        hot = sat(1 - r)
        # 熔岩：暗紅浮板＋亮縫，中間熱、外圈一圈暗紅
        heatM = 0.24 + 0.24*hot + 0.46*seam + 0.12*halo + 0.18*(flow - 0.5) - 0.18*ss(0.7, 1.0, r)
        molten = s2l(ramp(heatM))
        # 冷卻：半透明焦土（跟旱災一樣的乾土色），裂縫還透一點紅，跟著池溫退
        plate = noise(px_/6, ys/6, sd+9)
        dry = s2l(np.array([0.20, 0.13, 0.10]))[None, None]*(0.75 + 0.5*plate[..., None])
        crackGlow = s2l(ramp(0.45 + 0.3*seam))*(seam*np.minimum(1, poolT*1.4))[..., None]
        dryA = 0.45*m*ss(0.03, 0.30, poolT)          # 冷到底就淡掉，不留一片黑
        crackA = seam*dryA
        mt = ss(0.45, 0.92, poolT)
        aM = m
        a = aM*mt + (dryA + crackA*0.3)*(1 - mt)
        c = molten*(aM*mt)[..., None] + (dry*dryA[..., None]*(1 - crackA[..., None]*0.8) + crackGlow*dryA[..., None])*(1 - mt)[..., None]
        rgb += c*poolFade; A += a*poolFade
    if glow > 0:
        rg = np.sqrt(((px_-cx)/gx)**2 + ((py_-cy)/gy)**2)
        g = np.exp(-rg*rg*2.2)*glow
        rgb += GLOW*g[..., None]*poolFade
    return rgb, A

# ── 時間軸（同 LavaPillarBurst.Update v2）──
def state(a, h, w, tb=0.08, rise=0.14, hold=0.30, ret=0.32, cool=1.6, poolSize=1.45):
    tr, th, tf = tb+rise, tb+rise+hold, tb+rise+hold+ret
    def eob(k, s=1.6): k = min(max(k, 0), 1) - 1; return 1 + k*k*((s+1)*k + s)
    fade = 1.0
    if a < tb: hc, wm, temp = 6.0*a/tb, 0.9, 0.85
    elif a < tr: hc, wm, temp = h*eob((a-tb)/rise), 1.0, 1.0
    elif a < th: hc, wm, temp = h*(1 + 0.04*np.sin(a*23)), 1.0, 0.95
    elif a < tf:
        k = (a-th)/ret; hc = h*(1-k)**1.3; wm = 1 - 0.35*k; temp = 0.95 - 0.25*k; fade = 1 - ss(0.55, 1.0, k)
    else: hc, wm, temp, fade = 0, 0.65, 0, 0
    poolR = min(1, a/(tb+0.05))*0.8 + 0.8*ss(th, tf+0.1, a)
    poolT = 1.0 if a < tf else np.exp(-(a-tf)/cool)
    hfrac = min(hc/h, 1.0)
    glow = (0.40*temp*hfrac*fade + 0.25*ss(0.3, 0.9, poolT)*min(1, poolR/0.8))
    return dict(hc=hc, w=w*wm, temp=temp, fade=fade, rx=w*poolSize*poolR, poolT=poolT, glow=glow)

def render(a, bg, base=(260, 60), h=235.0, w=61.0, sd=37.0):
    H, W = bg.shape[:2]
    ys_, xs_ = np.mgrid[0:H, 0:W]; wx = xs_ + 0.5; wy = (H-1-ys_) + 0.5
    s = state(a, h, w); ws = w/17
    out = bg.copy()
    prgb, pa = pool(wx, wy, base[0], base[1], s['rx'], s['rx']*0.38, s['poolT'], 1.0, sd, a, ws, s['glow'], w*2.4, w*2.4*0.38)
    out = out*(1 - pa[..., None]) + prgb
    if s['hc'] > 0.5 and s['fade'] > 0:
        rgb, al = pillar(wx-base[0], wy-base[1], s['hc'], s['w'], ws, s['temp'], sd, a, s['fade'])
        out = out*(1 - al[..., None]) + rgb
    return out

if __name__ == '__main__':
    fl = np.asarray(Image.open(__import__('os').path.join(__import__('os').path.dirname(__import__('os').path.abspath(__file__)), 'lava_preview_floor.png')).convert('RGB'), float)/255
    tile = np.concatenate([fl, fl[:, ::-1]], 1); tile = np.concatenate([tile, tile[::-1]], 0)
    bg = s2l(tile[:330, :520]*1.25)
    times = [float(x) for x in sys.argv[1:]] or [0.05, 0.21, 0.36, 0.64, 0.78, 1.2, 2.0, 2.8]
    frames = []
    for a in times:
        img = (l2s(render(a, bg))*255).clip(0, 255).astype(np.uint8)
        frames.append(Image.fromarray(img))
    cols = 4; rows = (len(frames)+cols-1)//cols
    sheet = Image.new('RGB', (520*cols, 330*rows))
    for i, f in enumerate(frames): sheet.paste(f, ((i % cols)*520, (i//cols)*330))
    sheet.save('preview.png'); print('ok', times)
