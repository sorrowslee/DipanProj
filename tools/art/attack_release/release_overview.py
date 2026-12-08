# 出手幀總覽（給作者一眼驗收）：每個血統一格，排「第 1 張 → 出手幀（綠框）→ 最後一張」三張。
# 出手幀讀表B AttackReleaseFrame（留空＝1）。唯讀。
# 用法：python3 release_overview.py [輸出檔]
import os, sys, glob, csv
from PIL import Image, ImageDraw, ImageFont

ROOT = os.path.expanduser('~/mnt/DipanProj/DipanProj_Main/Assets')
SEQ = ROOT + '/GameAssets/Main/Characters/SequenceImage/'
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.expanduser('~/mnt/DipanProj/TempImage/attack_release/release_overview.jpg')
rows = list(csv.reader(open(ROOT + '/Data/BloodlineTable.csv', encoding='utf-8-sig')))
iRel = rows[0].index('AttackReleaseFrame')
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


font = _cjk_font(14)
T = 110
cells = []
for r in rows[1:]:
    if not r or not r[0].strip().isdigit() or len(r) <= 3 or not r[3].strip():
        continue
    af = sorted(glob.glob(SEQ + r[3].strip() + '/attack/*.png'))
    if not af:
        continue
    raw = r[iRel].strip() if len(r) > iRel else ''
    rel = int(raw) if raw.isdigit() else 1
    rel = max(1, min(rel, len(af)))
    box = None
    for p in (af[0], af[rel - 1], af[-1]):
        bb = Image.open(p).getchannel('A').point(lambda v: 255 if v > 10 else 0).getbbox()
        if bb:
            box = bb if box is None else (min(box[0], bb[0]), min(box[1], bb[1]), max(box[2], bb[2]), max(box[3], bb[3]))

    def th(p):
        im = Image.open(p).convert('RGBA').crop(box)
        im.thumbnail((T - 4, T - 4))
        c = Image.new('RGB', (T, T), (115, 115, 115))
        c.paste(im, ((T - im.width) // 2, T - im.height - 2), im)
        return c
    cells.append((f"{r[0]} {r[2]}  出手 {rel}/{len(af)}" + ('（未填＝1）' if not raw else ''), [th(af[0]), th(af[rel - 1]), th(af[-1])]))
cols = 4
cw, ch = T * 3 + 14, T + 24
S = Image.new('RGB', (cols * cw, ((len(cells) + cols - 1) // cols) * ch), (50, 50, 50))
dr = ImageDraw.Draw(S)
for i, (lab, ims) in enumerate(cells):
    x, y = (i % cols) * cw, (i // cols) * ch
    for k, im in enumerate(ims):
        S.paste(im, (x + k * T, y + 20))
    dr.rectangle([x + T, y + 20, x + 2 * T - 1, y + 20 + T - 1], outline=(60, 255, 60), width=3)
    dr.text((x + 3, y + 2), lab, fill=(255, 255, 0), font=font)
os.makedirs(os.path.dirname(OUT), exist_ok=True)
S.save(OUT, quality=88)
print(OUT, len(cells), '組')
