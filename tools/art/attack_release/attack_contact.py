# 攻擊序列圖逐張接觸表（給「決定出手幀／砍哪幾張」用）。唯讀。
# 每個血統一列：attack 全部張數依序排開（同一個裁切框，看得出位移），每張標「第幾張」與檔名編號；
# 紅框＝程式建議的出手幀（輪廓與站姿的差異第一次到峰值 90%，即舊 ComputeActionRange 的演算法），
# 綠框＝表B 已填的 AttackReleaseFrame（有填才畫）。
# 用法：python3 attack_contact.py [輸出資料夾] [每張圖放幾個血統=3] [血統 Id 篩選，逗號分隔，可省]
import os, sys, glob, csv, re
import numpy as np
from PIL import Image, ImageDraw, ImageFont

ROOT = os.path.expanduser('~/mnt/DipanProj/DipanProj_Main/Assets')
SEQ = ROOT + '/GameAssets/Main/Characters/SequenceImage/'
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.expanduser('~/mnt/DipanProj/TempImage/attack_release')
PER = int(sys.argv[2]) if len(sys.argv) > 2 else 3
ONLY = set(sys.argv[3].split(',')) if len(sys.argv) > 3 and sys.argv[3] else None
os.makedirs(OUT, exist_ok=True)
G = 64
T = 104          # 縮圖邊長
COLS = 13


def pose(p):
    a = np.asarray(Image.open(p).convert('RGBA'))[..., 3] > 10
    h, w = a.shape
    ys, xs = np.nonzero(a)
    m = np.zeros((G, G), bool)
    m[ys * G // h, xs * G // w] = True
    return m


def suggest(af, idf):
    votes = sum(pose(p).astype(int) for p in idf)
    st = votes * 2 > len(idf)
    sc = max(1, st.sum())
    d = np.array([(pose(p) != st).sum() / sc for p in af])
    pk = d.max()
    if pk <= 0:
        return 1, d
    r = next(i for i in range(len(d)) if d[i] >= pk * 0.9)
    return r + 1, d


rows = list(csv.reader(open(ROOT + '/Data/BloodlineTable.csv', encoding='utf-8-sig')))
head = rows[0]
iRel = head.index('AttackReleaseFrame') if 'AttackReleaseFrame' in head else head.index('AttackFrameRange')
defs = []
for r in rows[1:]:
    if not r or not r[0].strip().isdigit() or len(r) <= 3 or not r[3].strip():
        continue
    defs.append((r[0].strip(), r[1].strip(), r[2].strip(), r[3].strip(), r[iRel].strip() if len(r) > iRel else ''))

def _cjk_font(size):
    # macOS／Cowork Linux VM 都要找得到中文字型，否則標籤變成方塊
    for f in ('/System/Library/Fonts/PingFang.ttc', '/System/Library/Fonts/STHeiti Light.ttc',
              '/usr/share/fonts/opentype/noto/NotoSansCJK-Regular.ttc', '/usr/share/fonts/opentype/noto/NotoSerifCJK-Regular.ttc',
              '/usr/share/fonts/opentype/noto/NotoSerifCJK-Bold.ttc'):
        try:
            return ImageFont.truetype(f, size)
        except Exception:
            pass
    return ImageFont.load_default()


font = _cjk_font(13)

blocks = []
for bid, key, name, folder, rel in defs:
    if ONLY and bid not in ONLY:
        continue
    af = sorted(glob.glob(SEQ + folder + '/attack/*.png'))
    idf = sorted(glob.glob(SEQ + folder + '/idle/*.png'))
    if not af:
        continue
    sug, d = suggest(af, idf) if idf else (1, np.zeros(len(af)))
    # 統一裁切框：全部 attack 張數 alpha 的聯集
    box = None
    for p in af:
        bb = Image.open(p).getchannel('A').point(lambda v: 255 if v > 10 else 0).getbbox()
        if bb:
            box = bb if box is None else (min(box[0], bb[0]), min(box[1], bb[1]), max(box[2], bb[2]), max(box[3], bb[3]))
    relN = int(rel) if rel.isdigit() else None
    nrow = (len(af) + COLS - 1) // COLS
    W = COLS * T
    H = 20 + nrow * (T + 16)
    B = Image.new('RGB', (W, H), (58, 58, 58))
    dr = ImageDraw.Draw(B)
    dr.text((4, 2), f'{bid} {name} ({folder})  共 {len(af)} 張  建議出手 #{sug}' + (f'  表B={rel}' if rel else ''), fill=(255, 255, 0), font=font)
    for i, p in enumerate(af):
        im = Image.open(p).convert('RGBA').crop(box)
        im.thumbnail((T - 4, T - 4))
        x, y = (i % COLS) * T, 20 + (i // COLS) * (T + 16)
        cell = Image.new('RGB', (T, T), (120, 120, 120))
        cell.paste(im, ((T - im.width) // 2, T - im.height - 2), im)
        B.paste(cell, (x, y))
        num = re.findall(r'(\d+)\D*$', os.path.basename(p))
        dr.text((x + 3, y + T), f'{i + 1}' + (f' ({num[0]})' if num and int(num[0]) != i + 1 else '') + f' {d[i]:.2f}', fill=(230, 230, 230), font=font)
        if i + 1 == sug:
            dr.rectangle([x, y, x + T - 1, y + T - 1], outline=(255, 60, 60), width=3)
        if relN and i + 1 == relN:
            dr.rectangle([x + 3, y + 3, x + T - 4, y + T - 4], outline=(60, 255, 60), width=3)
    blocks.append((bid, B))

for k in range(0, len(blocks), PER):
    grp = blocks[k:k + PER]
    S = Image.new('RGB', (max(b.width for _, b in grp), sum(b.height for _, b in grp) + 6 * len(grp)), (30, 30, 30))
    y = 0
    for _, b in grp:
        S.paste(b, (0, y))
        y += b.height + 6
    fn = os.path.join(OUT, f'contact_{k // PER + 1:02d}_{"-".join(i for i, _ in grp)}.jpg')
    S.save(fn, quality=88)
    print(fn)
