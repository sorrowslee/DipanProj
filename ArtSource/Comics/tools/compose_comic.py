#!/usr/bin/env python3
"""燃燈劫 Q 版四格合成器

用法：python3 compose_comic.py <script.json> <lang: zh|en> <out.png>

script.json 描述一篇四格：每格的圖、旁白、對話框、音效字、姓名牌。
座標一律用「格內比例」(0~1)，跟圖的解析度無關。
同一份 script.json 用 zh / en 各跑一次，就得到中文版與英文版，不必重新出圖。

版型：正方形 2×2，Z 字順序 左上1→右上2→左下3→右下4（2026-12-28 改），每格右下角標格號。
"""
import json, math, os, sys
from PIL import Image, ImageDraw, ImageFont

# ---------- 字型 ----------
# 只用專案內附的字型（tools/fonts/，繁中子集），不找系統字型，保證每台機器輸出一致
FONT_DIR = os.path.join(os.path.dirname(os.path.abspath(__file__)), "fonts")
FONT_SPEC = {
    "talk": "NotoSansCJKtc-Bold.otf",      # 台詞、內心話
    "narr": "NotoSerifCJKtc-Bold.otf",     # 旁白
    "sfx":  "NotoSansCJKtc-Black.otf",     # 音效字
    "plate": "NotoSansCJKtc-Black.otf",    # 姓名牌
}
_font_cache = {}
BASE_DIR = "."
def font(kind, size):
    key = (kind, size)
    if key not in _font_cache:
        p = os.path.join(FONT_DIR, FONT_SPEC[kind])
        if not os.path.exists(p):
            raise SystemExit(f"找不到字型 {p}")
        _font_cache[key] = ImageFont.truetype(p, size)
    return _font_cache[key]

# ---------- 版面常數 ----------
P = 1000          # 單格邊長
GUT = 28          # 格間距
MAR = 36          # 外框留白
BORDER = 7        # 格框線寬
INK = (20, 20, 20)
PAPER = (255, 255, 255)
SIZE = MAR * 2 + P * 2 + GUT
ORDER = {1: (0, 0), 2: (1, 0), 3: (0, 1), 4: (1, 1)}   # 格號 -> (col,row)；Z 字順序

VERT_MAP = {"，": "︐", "、": "︑", "。": "︒", "：": "︓", "；": "︔", "！": "︕", "？": "︖",
            "…": "︙", "—": "︱", "「": "﹁", "」": "﹂", "（": "︵", "）": "︶", "～": "≀"}

def opt(spec, key, lang, default=None):
    """取欄位值；有 key_<lang>（例 size_en、pos_en）時優先用，讓中英文版可各自微調位置大小"""
    return spec.get(f"{key}_{lang}", spec.get(key, default))

def txt(v, lang):
    if v is None:
        return None
    if isinstance(v, str):
        return v
    return v.get(lang)

# ---------- 文字排版 ----------
def wrap_lines(text, f, max_w, lang):
    out = []
    for para in text.split("\n"):
        if lang == "en":
            words, line = para.split(" "), ""
            for w in words:
                t = (line + " " + w).strip()
                if f.getlength(t) <= max_w or not line:
                    line = t
                else:
                    out.append(line); line = w
            out.append(line)
        else:
            line = ""
            for ch in para:
                # 避頭點：標點不放行首，硬塞回上一行
                if f.getlength(line + ch) <= max_w or not line or ch in NO_LINE_START:
                    line += ch
                else:
                    out.append(line); line = ch
            out.append(line)
    return out

NO_LINE_START = set("，、。：；！？…）」』～")

def fit_text(text, kind, box_w, box_h, lang, start, minimum=18, spacing=1.18):
    s = start
    while s >= minimum:
        f = font(kind, s)
        lines = wrap_lines(text, f, box_w, lang)
        lh = int(s * spacing)
        if lh * len(lines) <= box_h and max(f.getlength(l) for l in lines) <= box_w:
            return f, lines, lh
        s -= 2
    f = font(kind, minimum)
    return f, wrap_lines(text, f, box_w, lang), int(minimum * spacing)

def draw_lines_center(d, cx, cy, f, lines, lh, fill=INK):
    total = lh * len(lines)
    y = cy - total / 2
    for l in lines:
        d.text((cx, y + lh / 2), l, font=f, fill=fill, anchor="mm")
        y += lh

# ---------- 元件 ----------
def draw_bubble(img, b, lang):
    """對話框：box=[x,y,w,h] 比例；tail=[x,y] 尾巴尖端比例（可在格外=畫外音）；style=talk|whisper（外觀同 talk）|shout|think（內心話雲朵）"""
    text = txt(b.get("text"), lang)
    if not text:
        return
    W, H = img.size
    x, y, w, h = [v * W for v in opt(b, "box", lang)]
    style = b.get("style", "talk")
    if style == "think":
        return draw_think(img, b, text, lang, x, y, w, h)
    cx, cy = x + w / 2, y + h / 2
    lw, SS = 5, 3            # 放大 3 倍畫再縮回，邊緣平滑
    # 框和尾巴當成「同一個形狀」：先把兩者都描黑邊，再把兩者都填白，
    # 框內、尾巴接縫處就不會留下任何線（不要改回「各畫各的再用白色蓋」）
    if style == "shout":
        n = 22
        body = []
        for i in range(n * 2):
            a = math.pi * 2 * i / (n * 2)
            r = 1.0 if i % 2 == 0 else 0.84
            body.append((cx + math.cos(a) * w / 2 * r, cy + math.sin(a) * h / 2 * r))
        inner = 0.62
    else:
        body = [(cx + math.cos(math.pi * 2 * i / 240) * w / 2, cy + math.sin(math.pi * 2 * i / 240) * h / 2)
                for i in range(240)]
        inner = 0.70
    shapes = [body]
    tail = opt(b, "tail", lang)
    if tail:
        tx, ty = tail[0] * W, tail[1] * H
        ang = math.atan2(ty - cy, tx - cx)
        base = min(w, h) * 0.16
        bx, by = cx + math.cos(ang) * w * 0.32, cy + math.sin(ang) * h * 0.32   # 根部落在框內
        px, py = -math.sin(ang) * base, math.cos(ang) * base
        shapes.append([(bx + px, by + py), (bx - px, by - py), (tx, ty)])
    layer = Image.new("RGBA", (W * SS, H * SS), (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    big = [[(px_ * SS, py_ * SS) for px_, py_ in sh] for sh in shapes]
    for sh in big:
        d.line(sh + sh[:2], fill=INK + (255,), width=lw * 2 * SS, joint="curve")
    for sh in big:
        d.polygon(sh, fill=PAPER + (255,))
    img.alpha_composite(layer.resize((W, H), Image.LANCZOS))
    d = ImageDraw.Draw(img)
    start = opt(b, "size", lang, 60 if lang == "zh" else 46)
    iw, ih = b.get("inner", (inner, inner))   # 文字可用範圍（佔框的比例）；字少、行數少時可加寬，例 [0.84, 0.6]
    icon = b.get("icon")                      # 文字右邊的小圖示（表情）：{"img": 圖檔, "scale": 高度佔字級的倍數}
    if icon:
        pic = Image.open(os.path.join(BASE_DIR, icon["img"])).convert("RGBA")
        k = icon.get("scale", 1.5)
        s_ = start
        while s_ >= 18:                       # 文字＋圖示一起縮到放得下
            f = font("talk", s_); lines = text.split("\n"); lh = int(s_ * 1.18)
            tw = max(f.getlength(l) for l in lines)
            ph = int(s_ * k); pw = int(ph * pic.width / pic.height); gap = int(s_ * 0.18)
            if tw + gap + pw <= w * iw and max(lh * len(lines), ph) <= h * ih:
                break
            s_ -= 2
        x0 = cx - (tw + gap + pw) / 2
        draw_lines_center(d, x0 + tw / 2, cy, f, lines, lh)
        img.alpha_composite(pic.resize((pw, ph), Image.LANCZOS), (int(x0 + tw + gap), int(cy - ph / 2)))
        return
    f, lines, lh = fit_text(text, "talk", w * iw, h * ih, lang, start)
    draw_lines_center(d, cx, cy, f, lines, lh)

def draw_think(img, b, text, lang, x, y, w, h):
    """內心話：雲朵框＋一串由大到小的圓點指向角色的頭（tail＝最小那顆的位置）"""
    W, H = img.size
    lw, SS = 5, 3            # 放大 3 倍畫再縮回，圓弧才平滑
    cx, cy = x + w / 2, y + h / 2
    n = b.get("puffs", 11)
    circles = []
    for i in range(n):
        a = math.pi * 2 * i / n
        r = min(w, h) * (0.21 if i % 2 == 0 else 0.18)
        circles.append((cx + math.cos(a) * (w / 2 - r), cy + math.sin(a) * (h / 2 - r), r))
    dots = []
    tail = opt(b, "tail", lang)
    if tail:
        tx, ty = tail[0] * W, tail[1] * H
        ang = math.atan2(ty - cy, tx - cx)
        ex, ey = cx + math.cos(ang) * w / 2, cy + math.sin(ang) * h / 2   # 雲朵邊緣
        for t, r in ((0.22, 19), (0.62, 13), (1.0, 8)):
            dots.append((ex + (tx - ex) * t, ey + (ty - ey) * t, r))
    layer = Image.new("RGBA", (W * SS, H * SS), (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    core = [x + w * 0.09, y + h * 0.13, x + w * 0.91, y + h * 0.87]
    for grow, col in ((lw, INK), (0, PAPER)):      # 先畫大一圈的黑，再蓋白，得到連續外框
        for px, py, r in circles + dots:
            rr = r + grow
            d.ellipse([(px - rr) * SS, (py - rr) * SS, (px + rr) * SS, (py + rr) * SS], fill=col + (255,))
        d.ellipse([v * SS for v in core], fill=col + (255,))
    img.alpha_composite(layer.resize((W, H), Image.LANCZOS))
    start = opt(b, "size", lang, 56 if lang == "zh" else 42)
    f, lines, lh = fit_text(text, "talk", w * 0.74, h * 0.66, lang, start)
    draw_lines_center(ImageDraw.Draw(img), cx, cy, f, lines, lh)

def draw_narration_wide(img, text, lang, box):
    """橫式長方形旁白：box=[左, 底, 最大寬]（比例），框寬依字數縮、由底往上長，最多兩行（字會自動縮到兩行內）"""
    W, H = img.size
    d = ImageDraw.Draw(img)
    pad = 20
    x0, yb, bw = box[0] * W, box[1] * H, box[2] * W
    s = 44
    while s >= 24:
        f = font("narr", s)
        lines = wrap_lines(text, f, bw - pad * 2, lang)
        if len(lines) <= 2:
            break
        s -= 2
    bw = max(f.getlength(l) for l in lines) + pad * 2   # 框寬跟著最長那行縮，右邊不留空白
    lh = int(s * 1.25)
    bh = lh * len(lines) + pad * 2
    y0 = yb - bh
    d.rectangle([x0 + 6, y0 + 6, x0 + bw + 6, yb + 6], fill=(0, 0, 0))
    d.rectangle([x0, y0, x0 + bw, yb], fill=(255, 250, 238), outline=INK, width=4)
    y = y0 + pad
    for l in lines:
        d.text((x0 + pad, y + lh / 2), l, font=f, fill=INK, anchor="lm")
        y += lh

def draw_narration(img, n, lang, wide_box=None, pos=None):
    """旁白：中文直書貼左邊（由上往下、欄由右往左）；英文預設橫書窄框在左上，
    給 wide_box（腳本 narration_box_<lang>）就改成橫式長方形放指定位置"""
    text = txt(n, lang)
    if not text:
        return
    if wide_box:
        return draw_narration_wide(img, text, lang, wide_box)
    W, H = img.size
    d = ImageDraw.Draw(img)
    pad = 22
    if lang == "zh":
        s = 58
        f = font("narr", s)
        step = int(s * 1.12)
        max_rows = int((H * 0.56 - pad * 2) / step)
        cols = [p[i:i + max_rows] for p in text.split("\n") for i in range(0, len(p), max_rows)]   # \n＝自己指定換欄
        rows = max(len(c) for c in cols)
        bw = len(cols) * int(s * 1.25) + pad * 2
        bh = rows * step + pad * 2
        x0, y0 = 26, 26
        if pos:   # [左, 上] 比例；左邊給負數＝從右邊界往內算
            x0 = pos[0] * W if pos[0] >= 0 else W + pos[0] * W - bw
            y0 = pos[1] * H
        d.rectangle([x0 + 6, y0 + 6, x0 + bw + 6, y0 + bh + 6], fill=(0, 0, 0, 90))
        d.rectangle([x0, y0, x0 + bw, y0 + bh], fill=(255, 250, 238), outline=INK, width=4)
        colw = int(s * 1.25)
        for ci, col in enumerate(cols):
            cx = x0 + bw - pad - colw * ci - colw / 2   # 欄由右往左
            for ri, ch in enumerate(col):
                ch = VERT_MAP.get(ch, ch)
                d.text((cx, y0 + pad + step * ri + step / 2), ch, font=f, fill=INK, anchor="mm")
    else:
        bw = W * 0.36   # 英文旁白也收在左側三分之一（GPT 圖左邊留白的範圍）
        f, lines, lh = fit_text(text, "narr", bw - pad * 2, H * 0.5, lang, 44, spacing=1.22)
        tw = max(f.getlength(l) for l in lines)
        bw = tw + pad * 2
        bh = lh * len(lines) + pad * 2
        x0, y0 = 26, 26
        d.rectangle([x0 + 6, y0 + 6, x0 + bw + 6, y0 + bh + 6], fill=(0, 0, 0))
        d.rectangle([x0, y0, x0 + bw, y0 + bh], fill=(255, 250, 238), outline=INK, width=4)
        y = y0 + pad
        for l in lines:
            d.text((x0 + pad, y + lh / 2), l, font=f, fill=INK, anchor="lm")
            y += lh

def draw_sfx(img, s, lang):
    """音效字：pos=[x,y] 中心比例；size；rotate 角度；color"""
    text = txt(s.get("text"), lang)
    if not text:
        return
    W, H = img.size
    size = opt(s, "size", lang, 120)
    f = font("sfx", size)
    color = tuple(s.get("color", [255, 230, 60]))
    stroke = max(6, size // 10)
    tw = int(f.getlength(text)) + stroke * 4 + 20
    th = int(size * 1.5) + stroke * 4
    layer = Image.new("RGBA", (tw, th), (0, 0, 0, 0))
    ld = ImageDraw.Draw(layer)
    ld.text((tw / 2, th / 2), text, font=f, fill=color, anchor="mm",
            stroke_width=stroke, stroke_fill=INK)
    layer = layer.rotate(opt(s, "rotate", lang, 0), expand=True, resample=Image.BICUBIC)
    pos = opt(s, "pos", lang)
    cx, cy = pos[0] * W, pos[1] * H
    img.alpha_composite(layer, (int(cx - layer.width / 2), int(cy - layer.height / 2)))

def draw_label(img, s, lang):
    """場景裡的字（價牌、招牌）：直接寫在 GPT 留白的牌面上，沒有描邊、沒有框。
    pos=[x,y] 中心比例；size；rotate；color；多行用 \\n"""
    text = txt(s.get("text"), lang)
    if not text:
        return
    W, H = img.size
    size = opt(s, "size", lang, 40)
    f = font("plate", size)
    lines = text.split("\n")
    lh = int(size * 1.15)
    tw, th = int(max(f.getlength(l) for l in lines)) + 20, lh * len(lines) + 20
    layer = Image.new("RGBA", (tw, th), (0, 0, 0, 0))
    draw_lines_center(ImageDraw.Draw(layer), tw / 2, th / 2, f, lines, lh, fill=tuple(s.get("color", INK)))
    layer = layer.rotate(opt(s, "rotate", lang, 0), expand=True, resample=Image.BICUBIC)
    pos = opt(s, "pos", lang)
    img.alpha_composite(layer, (int(pos[0] * W - layer.width / 2), int(pos[1] * H - layer.height / 2)))

def draw_nameplate(img, n, lang):
    """姓名牌：角色第一次出場那格，放在角色右下角。pos=[x,y] 為牌子中心比例"""
    text = txt(n.get("text"), lang)
    if not text:
        return
    W, H = img.size
    style = n.get("style", "box")
    pos = opt(n, "pos", lang)
    cx, cy = pos[0] * W, pos[1] * H
    if style == "outline":
        # A：無框描邊字——白色粗黑體＋粗黑描邊，浮在角色頭上
        size = opt(n, "size", lang, 92 if lang == "zh" else 64)
        f = font("plate", size)
        stroke = max(6, size // 9)
        d = ImageDraw.Draw(img)
        d.text((cx + 5, cy + 5), text, font=f, fill=(0, 0, 0), anchor="mm",
               stroke_width=stroke, stroke_fill=(0, 0, 0))
        d.text((cx, cy), text, font=f, fill=(255, 255, 255), anchor="mm",
               stroke_width=stroke, stroke_fill=INK)
        return
    # box：直角長方形（dark＝B 深色底白字；box＝米白底黑字）
    size = opt(n, "size", lang, 76 if lang == "zh" else 58)
    f = font("plate", size)
    padx, pady = int(size * 0.75), int(size * 0.32)
    tw = f.getlength(text)
    bw, bh = tw + padx * 2, size + pady * 2
    d = ImageDraw.Draw(img)
    box = [cx - bw / 2, cy - bh / 2, cx + bw / 2, cy + bh / 2]
    d.rectangle([box[0] + 6, box[1] + 6, box[2] + 6, box[3] + 6], fill=(0, 0, 0))
    if style == "dark":
        d.rectangle(box, fill=(28, 24, 22), outline=(235, 225, 205), width=4)
        d.text((cx, cy), text, font=f, fill=(255, 250, 238), anchor="mm")
    else:
        d.rectangle(box, fill=(255, 250, 238), outline=INK, width=5)
        d.text((cx, cy), text, font=f, fill=INK, anchor="mm")

def draw_panel_number(img, num):
    W, H = img.size
    d = ImageDraw.Draw(img)
    r = 34
    cx, cy = W - r - 18, H - r - 18
    d.ellipse([cx - r, cy - r, cx + r, cy + r], fill=PAPER, outline=INK, width=4)
    d.text((cx, cy), str(num), font=font("sfx", 40), fill=INK, anchor="mm")

# ---------- 主流程 ----------
def build_panel(base_dir, num, spec, lang):
    im = Image.open(os.path.join(base_dir, opt(spec, "img", lang))).convert("RGBA")
    # 裁成正方形（置中）再縮放
    s = min(im.size)
    l, t = (im.width - s) // 2, (im.height - s) // 2
    # GPT 圖常自帶細黑框，內縮一點裁掉（inset 為邊長比例）
    ins = int(s * spec.get("inset", 0.012))
    im = im.crop((l + ins, t + ins, l + s - ins, t + s - ins))
    crop = opt(spec, "crop", lang)
    if crop:   # 角色畫太小時局部放大：crop=[左, 上, 邊長]（比例）；crop_en 可另外指定
        x0, y0, k = [v * im.width for v in crop]
        im = im.crop((int(x0), int(y0), int(x0 + k), int(y0 + k)))
    im = im.resize((P, P), Image.LANCZOS)
    for s_ in spec.get("labels", []):      # 場景裡的字（價牌、招牌），畫在最底層
        draw_label(im, s_, lang)
    for s_ in spec.get("sfx", []):
        draw_sfx(im, s_, lang)
    for b in spec.get("bubbles", []):
        draw_bubble(im, b, lang)
    if spec.get("narration"):
        draw_narration(im, spec["narration"], lang, spec.get(f"narration_box_{lang}"))
    for n in spec.get("narrations", []):   # 同一格多個旁白：每個自帶 text、pos（中文直書左上角）、box_en（英文橫框）
        draw_narration(im, n["text"], lang, opt(n, "box", lang), opt(n, "pos", lang))
    if spec.get("nameplate"):
        draw_nameplate(im, spec["nameplate"], lang)
    draw_panel_number(im, num)
    return im

def main():
    script, lang, out = sys.argv[1], sys.argv[2], sys.argv[3]
    with open(script, encoding="utf-8") as fp:
        ep = json.load(fp)
    global BASE_DIR
    base = BASE_DIR = os.path.dirname(os.path.abspath(script))   # 圖示等素材的相對路徑起點
    page = Image.new("RGBA", (SIZE, SIZE), PAPER + (255,))
    d = ImageDraw.Draw(page)
    for k, spec in ep["panels"].items():
        num = int(k)
        col, row = ORDER[num]
        x = MAR + col * (P + GUT)
        y = MAR + row * (P + GUT)
        page.alpha_composite(build_panel(base, num, spec, lang), (x, y))
        d.rectangle([x - BORDER // 2, y - BORDER // 2, x + P + BORDER // 2, y + P + BORDER // 2],
                    outline=INK, width=BORDER)
    page.convert("RGB").save(out)
    print("saved", out, page.size)

if __name__ == "__main__":
    main()
