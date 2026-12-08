# 血統角色高度對照表（給作者調 BodyScale 用）。用法（repo 根目錄）：python3 tools/art/art_remake/tools/bloodline_lineup.py [--out ArtSource/BloodlineLineup] [--k 240] [--maxw 2600]
# 每張最左邊固定放人類 Base（基準，黃線＝它的頭頂），後面依 SeriesId 排各系列三階；一個系列不拆到兩張，一張塞不下就換下一張。
# 顯示高度跟遊戲同一套算法（PlayerAnimator.ResolveTiles）：idle 第一幀的不透明像素框高（alpha > 10）→ 縮到 BodyScale × K，腳底對齊。
# 只讀 BloodlineTable.csv／BloodlineSeriesTable.csv 與序列圖，不改任何東西；新增血統、改 BodyScale、換 idle 圖之後重跑即可。
# 寵物（表B PetStyle → PetTable.csv，2026-12-08 伊邪那美的白貓）畫在主人右邊：顯示高＝PetTable Size × K（以人類身高為準、不乘主人 BodyScale，同 BloodlinePet）。改 PetTable 的 Size 之後也要重跑。
import argparse, csv, glob, os, datetime
import numpy as np
from PIL import Image, ImageDraw, ImageFont

ap = argparse.ArgumentParser()
ap.add_argument('--out', default='ArtSource/BloodlineLineup')
ap.add_argument('--k', type=int, default=240, help='BodyScale 1 的顯示高（px）')
ap.add_argument('--maxw', type=int, default=2600, help='一張的最大寬（px）')
args = ap.parse_args()

DATA = 'DipanProj_Main/Assets/Data/'
SEQ = 'DipanProj_Main/Assets/GameAssets/Main/Characters/SequenceImage/'
FONT = 'DipanProj_Main/Assets/Resources/Fonts/NotoSerifTC/NotoSerifTC-Regular.ttf'
FONTB = 'DipanProj_Main/Assets/Resources/Fonts/NotoSerifTC/NotoSerifTC-Bold.ttf'
K = args.k

def rows(path):
    rs = [r for r in csv.reader(open(path, encoding='utf-8-sig')) if r and r[0].strip() and not r[0].startswith('#')]
    h = rs[0]
    return [dict(zip(h, r)) for r in rs[1:]]

blood = {r['Id']: r for r in rows(DATA + 'BloodlineTable.csv')}
pets = {r['Key']: r for r in rows(DATA + 'PetTable.csv')} if os.path.exists(DATA + 'PetTable.csv') else {}
series = sorted(rows(DATA + 'BloodlineSeriesTable.csv'), key=lambda r: int(r['SeriesId']))

def bs_of(r):
    try: return float(r['BodyScale']) if r['BodyScale'].strip() else 1.0
    except ValueError: return 1.0

def sprite(folder, bs):
    files = sorted(glob.glob(SEQ + folder + '/idle/*.png'))
    if not files: return None
    im = Image.open(files[0]).convert('RGBA')
    a = np.asarray(im)[..., 3] > 10
    ys, xs = np.nonzero(a)
    if len(ys) == 0: return None
    im = im.crop((xs.min(), ys.min(), xs.max() + 1, ys.max() + 1))
    s = bs * K / im.size[1]
    return im.resize((max(1, round(im.size[0] * s)), max(1, round(im.size[1] * s))), Image.LANCZOS)

fN = ImageFont.truetype(FONTB, 22); fS = ImageFont.truetype(FONT, 15); fT = ImageFont.truetype(FONTB, 26); fH = ImageFont.truetype(FONTB, 24)
GAP, PAD, AXIS, COLMIN = 22, 24, 56, 120

def char(r):
    bs = bs_of(r); im = sprite(r['SpriteFolder'], bs)
    pet = None
    pk = (r.get('PetStyle') or '').strip()
    if pk in pets:
        try: psz = float(pets[pk]['Size'])
        except ValueError: psz = 0.24
        pim = sprite(pets[pk]['Folder'], psz)
        if pim is not None: pet = dict(im=pim, name=pk, size=psz)
    if pet is not None and im is not None:      # 主人＋寵物並排成同一欄（寵物在右、腳底對齊）
        comb = Image.new('RGBA', (im.size[0] + 12 + pet['im'].size[0], max(im.size[1], pet['im'].size[1])), (0, 0, 0, 0))
        comb.alpha_composite(im, (0, comb.size[1] - im.size[1])); comb.alpha_composite(pet['im'], (im.size[0] + 12, comb.size[1] - pet['im'].size[1]))
        im = comb
    lw = max(fN.getlength(r['DisplayName']), fS.getlength(r['SpriteFolder'].split('/')[-1]))
    w = int(max(im.size[0] if im else 100, lw + 4, COLMIN))
    return dict(r=r, bs=bs, im=im, w=w, pet=pet)

base = char(blood['1']); base['r'] = dict(base['r'], DisplayName='人類（基準）')
groups = []
for s in series:
    cs = [char(blood[s[k]]) for k in ('Stage1Id', 'Stage2Id', 'Stage3Id') if s.get(k, '').strip() in blood]
    groups.append(dict(s=s, cs=cs, w=sum(c['w'] for c in cs) + GAP * (len(cs) - 1)))

# 依序裝箱：每張 = 座標軸＋Base＋若干整個系列。先用 maxw 算出要幾張，再找「同樣張數下最窄」的上限，讓各張寬度平均
start = PAD + AXIS + base['w'] + GAP          # Base 欄右邊（之後每個系列 = 分隔線 GAP＋內容＋GAP）
def pack(limit):
    out, cur, x = [], [], start
    for g in groups:
        if cur and x + g['w'] + GAP * 2 + PAD > limit:
            out.append(cur); cur, x = [], start
        cur.append(g); x += g['w'] + GAP * 2
    if cur: out.append(cur)
    return out
sheets = pack(args.maxw)
lim = max(start + g['w'] + GAP * 2 + PAD for g in groups)
while len(pack(lim)) > len(sheets): lim += 10
sheets = pack(lim)

os.makedirs(args.out, exist_ok=True)
today = datetime.date.today().isoformat()
index = []

for si, sh in enumerate(sheets, 1):
    W = max(start + sum(g['w'] + GAP * 2 for g in sh) + PAD, 900)
    maxbs = max([base['bs']] + [c['bs'] for g in sh for c in g['cs']])
    top_bs = -(-maxbs * 2 // 1) / 2 + 0.25            # 格線畫到「最高者往上取整到 0.5」再多一格（每張各自算，比例尺 K 全部一樣）
    FOOT = 100 + int(top_bs * K)                       # 腳底線 y
    H = FOOT + 84
    img = Image.new('RGBA', (W, H), (98, 98, 98, 255)); d = ImageDraw.Draw(img)
    # 格線（每 0.25 倍）＋左側刻度
    v = 0.25
    while v <= top_bs + 1e-6:
        y = FOOT - round(v * K); major = abs(v * 2 - round(v * 2)) < 1e-6
        d.line([(PAD + AXIS - 6, y), (W, y)], fill=(128, 128, 128, 255) if major else (112, 112, 112, 255), width=1)
        if major: d.text((PAD, y - 10), f'×{v:.1f}', font=fS, fill=(220, 220, 220, 255))
        v += 0.25
    d.line([(PAD + AXIS - 6, FOOT - K), (W, FOOT - K)], fill=(235, 220, 80, 255), width=2)   # Base 頭頂
    d.line([(PAD + AXIS - 6, FOOT), (W, FOOT)], fill=(40, 40, 40, 255), width=2)            # 腳底
    d.text((PAD, 14), f'血統角色高度對照表 {si}/{len(sheets)}', font=fT, fill=(255, 255, 255, 255))
    d.text((PAD + 330, 22), f'黃線＝人類頭頂（BodyScale 1）｜顯示高＝idle 第一幀可見高 × BodyScale（同遊戲算法）｜{today}',
           font=fS, fill=(215, 215, 215, 255))

    def put(c, x):
        if c['im'] is not None:
            img.alpha_composite(c['im'], (x + (c['w'] - c['im'].size[0]) // 2, FOOT - c['im'].size[1]))
        else:
            d.rectangle([x, FOOT - K, x + c['w'], FOOT], outline=(255, 80, 80, 255)); d.text((x + 8, FOOT - K // 2), '缺 idle 圖', font=fS, fill=(255, 80, 80, 255))
        d.text((x, FOOT + 8), c['r']['DisplayName'], font=fN, fill=(255, 255, 255, 255))
        d.text((x, FOOT + 36), c['r']['SpriteFolder'].split('/')[-1], font=fS, fill=(185, 185, 185, 255))
        d.text((x, FOOT + 54), f"BS {c['bs']:g}" + (f"｜寵物 {c['pet']['name']} {c['pet']['size']:g}" if c.get('pet') else ''), font=fS, fill=(255, 235, 90, 255))

    x = PAD + AXIS; put(base, x); x += base['w'] + GAP
    names = []
    for g in sh:
        d.line([(x, 70), (x, H - 6)], fill=(70, 70, 70, 255), width=2); x += GAP
        s = g['s']; names.append(f"{s['SeriesId']}.{s['DisplayName']}")
        d.text((x, 58), f"{s['SeriesId']}. {s['DisplayName']}系列 {s['Key']}", font=fH, fill=(150, 205, 255, 255))
        for c in g['cs']:
            put(c, x); x += c['w'] + GAP
    fn = f'lineup_{si:02d}.jpg'
    img.convert('RGB').save(os.path.join(args.out, fn), quality=92)
    index.append((fn, names, [f"{c['r']['DisplayName']} {c['bs']:g}" + (f"（寵物 {c['pet']['name']} {c['pet']['size']:g}）" if c.get('pet') else '') for g in sh for c in g['cs']]))
    print(fn, W, 'x', H, '｜', '、'.join(names))

with open(os.path.join(args.out, 'README.md'), 'w', encoding='utf-8') as f:
    f.write('# 血統角色高度對照表\n\n')
    f.write('> 由 `tools/art/art_remake/tools/bloodline_lineup.py` 產生，**不要手改圖**；說明見 [readme/BLOODLINE.md](../../readme/BLOODLINE.md)〈`BodyScale`〉。\n')
    f.write(f'> 最後產生：{today}（BloodlineTable 的 BodyScale 當下值）。新增血統、改 `BodyScale`、換 idle 圖之後要重跑：\n\n')
    f.write('```\npython3 tools/art/art_remake/tools/bloodline_lineup.py\n```\n\n')
    f.write('| 檔案 | 系列 | 血統與 BodyScale |\n|---|---|---|\n')
    for fn, names, cs in index:
        f.write(f"| [{fn}]({fn}) | {'、'.join(names)} | {'、'.join(cs)} |\n")
print('sheets', len(sheets), '→', args.out)
