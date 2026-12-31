# 全域校色：把 GPT 重畫的圖拉回原設計的顏色（2026-12-30 蟲皇重製）。需 opencv。
# 用法: python3 tools/cmatch.py <參考圖> <新圖1> [新圖2 ...] [--out 資料夾] [--fit N]
#   SIFT 對位找出「新圖↔參考圖」同一處的像素，擬合一組 Lab 二次多項式，套到全部新圖（輸出 <資料夾>/<原檔名>）。
#   ⚠ 只用「姿勢最接近參考圖」的前 N 張擬合（--fit，預設 1）、其餘共用係數：動作差很多的表情自己擬合會校過頭（核心偏黃、暗部發灰）。
#   ⚠ 不要用局部（低頻）色差校正：輪廓稍微錯位就會在髮尾、骨甲留下色暈。
# degreen()：清綠底去背後邊緣的綠溢色。import 用：from cmatch import degreen, pairs, apply
import sys, os, numpy as np, cv2
from PIL import Image

def lab(x): return cv2.cvtColor(x[..., :3].astype(np.float32) / 255, cv2.COLOR_RGB2LAB)

def feat(L):
    l, a, b = L[..., 0] / 100, L[..., 1] / 60, L[..., 2] / 60
    return np.stack([np.ones_like(l), l, a, b, l * l, a * a, b * b, l * a, l * b, a * b], -1)

def align(ref, new):
    G = lambda x: cv2.cvtColor(x[..., :3].copy(), cv2.COLOR_RGB2GRAY)
    m = lambda x: cv2.erode((x[..., 3] > 200).astype(np.uint8) * 255, np.ones((5, 5), np.uint8))
    s = cv2.SIFT_create(8000); k1, d1 = s.detectAndCompute(G(ref), m(ref)); k2, d2 = s.detectAndCompute(G(new), m(new))
    mt = [x for x, y in cv2.BFMatcher().knnMatch(d1, d2, k=2) if x.distance < .75 * y.distance]
    M, inl = cv2.estimateAffinePartial2D(np.float32([k1[x.queryIdx].pt for x in mt]), np.float32([k2[x.trainIdx].pt for x in mt]), ransacReprojThreshold=6)
    return M, int(inl.sum()), len(mt)

def samples(ref, new):
    M, i, n = align(ref, new); H, W = new.shape[:2]; w = cv2.warpAffine(ref, M, (W, H), flags=cv2.INTER_LINEAR)
    both = cv2.erode(((new[..., 3] > 240) & (w[..., 3] > 240)).astype(np.uint8), np.ones((9, 9), np.uint8)) > 0
    print(f'對位內點 {i}/{n}', '（低於六成就不要拿來擬合）' if i < .6 * n else '')
    return cv2.GaussianBlur(lab(new), (0, 0), 3)[both], cv2.GaussianBlur(lab(w), (0, 0), 3)[both]

def pairs(ref, news):
    P = [samples(ref, n) for n in news]; A = np.concatenate([p[0] for p in P]); Y = np.concatenate([p[1] for p in P])
    X = feat(A); ok = np.ones(len(X), bool)
    for _ in range(6):
        C, *_ = np.linalg.lstsq(X[ok], Y[ok], rcond=None); e = np.linalg.norm(X @ C - Y, axis=1); ok = e < np.percentile(e, 65)
    print('平均色差 Lab：校前', np.abs(A - Y).mean(0).round(1), '校後', np.abs(X @ C - Y).mean(0).round(1)); return C

def apply(new, C):
    L = lab(new); d = np.clip(feat(L) @ C - L, -22, 22)
    rgb = (cv2.cvtColor((L + d).astype(np.float32), cv2.COLOR_LAB2RGB) * 255).clip(0, 255)
    return np.dstack([rgb, new[..., 3]]).round().astype(np.uint8)

def degreen(a, band=9):
    a = a.astype(int).copy(); r, g, b, al = [a[..., i] for i in range(4)]
    inn = cv2.erode((al > 200).astype(np.uint8), np.ones((band, band), np.uint8)); m = (al > 5) & (inn == 0) & (g > b + 8) & (g > r * .80 + 2)
    a[..., 1][m] = np.minimum(g, (r * .76 + b * .24)).astype(int)[m]; return a.clip(0, 255).astype(np.uint8), int(m.sum())

if __name__ == '__main__':
    v = sys.argv[1:]; out = 'work/cmatch'; n = 1
    if '--out' in v: i = v.index('--out'); out = v[i + 1]; del v[i:i + 2]
    if '--fit' in v: i = v.index('--fit'); n = int(v[i + 1]); del v[i:i + 2]
    ld = lambda p: np.asarray(Image.open(p).convert('RGBA')).copy(); os.makedirs(out, exist_ok=True)
    ref = ld(v[0]); news = [ld(p) for p in v[1:]]; C = pairs(ref, news[:n])
    for p, im in zip(v[1:], news): Image.fromarray(apply(im, C)).save(os.path.join(out, os.path.basename(p))); print('→', os.path.join(out, os.path.basename(p)))
