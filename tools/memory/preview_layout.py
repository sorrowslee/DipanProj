#!/usr/bin/env python3
"""
燃燈記憶「血統頁」版型預覽（不用開 Unity）。
讀的是遊戲用的同一份資料：
  DipanProj_Main/Assets/Data/MemoryLayoutTable.csv      版型（元素座標）
  DipanProj_Main/Assets/Data/MemoryBloodlineTable.csv   各系列：版型、背景、漸層色、剪影色
  DipanProj_Main/Assets/Data/BloodlineSeriesTable.csv   系列 → 三階血統 Id
  DipanProj_Main/Assets/Data/BloodlineTable.csv         血統名、SpriteFolder
  DipanProj_Main/Assets/Data/LanguageTable.csv          說明文字（14100＋系列Id×10＋k）
  GameAssets/Main/Characters/Talk/<SpriteFolder>/intro.png（沒有就 normal.png） 立繪
畫法照 Assets/Scripts/UI/Panels/BurningLampMemoryPanel.cs（改了面板的擺法，這支也要跟著改）。
⚠ 遊戲是 Linear 色彩空間，半透明疊色會跟這張預覽有些差（PROBLEMS E11）；位置、大小、前後順序是準的。

用法：
  python3 tools/memory/preview_layout.py 10                 # 青丘，預設＝取得 1、2 階、選第 2 階
  python3 tools/memory/preview_layout.py 10 --owned 1 --select 1
  python3 tools/memory/preview_layout.py 10 --layout Default -o /tmp/x.png
  python3 tools/memory/preview_layout.py 10 --promo -o ArtSource/BurningLampMemory/Promo/10_Qingqiuborn.png   # 網站宣傳圖（1920×720）
見 readme/BURNING_LAMP_MEMORY.md〈預覽工具〉。
"""
import argparse
import csv
import os
import sys

from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
MAIN = os.path.join(ROOT, "DipanProj_Main", "Assets")
DATA = os.path.join(MAIN, "Data")
TALK = os.path.join(MAIN, "GameAssets", "Main", "Characters", "Talk")
RES = os.path.join(MAIN, "Resources")
FONT_BOLD = os.path.join(RES, "Fonts", "NotoSerifTC", "NotoSerifTC-Bold.ttf")
FONT_REG = os.path.join(RES, "Fonts", "NotoSerifTC", "NotoSerifTC-Regular.ttf")

W, H = 1920, 1080
GOLD = (226, 201, 145)
PAPER = (241, 232, 214)
# 名字背板（同面板 BurningLampMemoryPanel 的 Plate* 常數）
PLATE_FILL = (16, 11, 20, 184)     # 深墨紫、72%
PLATE_GOLD, PLATE_GOLD_SEL = 140, 230
PLATE_PAD_X, PLATE_PAD_Y = 7, 10
PLATE_INSET, PLATE_DIAMOND, PLATE_CORD = 3, 5, 12
# 選中角色描邊（同面板 Stroke* 常數與 UI/SolidFill shader）：(方向數, 半徑, 每份 alpha)，先軟光後硬邊
STROKE_PASSES = ((12, 6.0, 0.08), (8, 3.0, 0.5))
DIM = (138, 129, 144)
SEAL_RED = (163, 53, 43)
PANEL_FILL = (18, 13, 22, 209)
SCRIM = (20, 15, 24)
OWNED_DIM = (0.74, 0.72, 0.78)
TAB_TOP, TAB_W, TAB_GAP, TAB_L, TAB_R = 948, 86, 4, 60, 1860


# ───────────────────────── 讀表 ─────────────────────────

def rows(name):
    with open(os.path.join(DATA, name), encoding="utf-8") as f:
        out = []
        for i, r in enumerate(csv.reader(f)):
            if i == 0 or not r or not r[0].strip() or r[0].startswith("#"):
                continue
            out.append(r)
        return out


def field(r, i, default=""):
    return r[i].strip() if i < len(r) else default


def num(r, i, default=0.0):
    try:
        return float(field(r, i))
    except ValueError:
        return default


def color(s, default):
    s = (s or "").strip().lstrip("#")
    if len(s) not in (6, 8):
        return default
    vals = [int(s[k:k + 2], 16) for k in range(0, len(s), 2)]
    return tuple(vals) if len(vals) == 4 else tuple(vals) + (255,)


def load_layouts():
    lay = {}
    for r in rows("MemoryLayoutTable.csv"):
        lid, el = field(r, 0), field(r, 1)
        if not lid or not el:
            continue
        lay.setdefault(lid, {})[el] = dict(X=num(r, 2), Y=num(r, 3), W=num(r, 4), H=num(r, 5),
                                           FontSize=int(num(r, 6)), Vertical=num(r, 7) != 0, Order=int(num(r, 8)))
    return lay


def load_memory_def(sid):
    d = dict(LayoutId="Default", Background="", SkyTop=(51, 43, 59, 255), SkyBottom=(18, 15, 20, 255),
             Silhouette=(26, 18, 33, 224), SealChar="", Art=["", "", ""], Sil=["", "", ""])
    for r in rows("MemoryBloodlineTable.csv"):
        if int(num(r, 0)) != sid:
            continue
        if field(r, 1):
            d["LayoutId"] = field(r, 1)
        d["Background"] = field(r, 2)
        d["SkyTop"] = color(field(r, 3), d["SkyTop"])
        d["SkyBottom"] = color(field(r, 4), d["SkyBottom"])
        d["Silhouette"] = color(field(r, 5), d["Silhouette"])
        d["SealChar"] = field(r, 6)
        d["Art"] = [field(r, 7 + k) for k in range(3)]
        d["Sil"] = [field(r, 10 + k) for k in range(3)]
    return d


# 試做覆寫：示意圖階段素材還在 TempImage，不寫進表也能出預覽（--bg / --art / --sil）
OVERRIDE = {"bg": None, "art": ["", "", ""], "sil": ["", "", ""]}


def pick(override, from_table):
    return override if override and os.path.exists(override) else res_png(from_table)


def res_png(path):
    p = os.path.join(RES, path + ".png") if path else None
    return p if p and os.path.exists(p) else None


def load_series():
    out = {}
    for r in rows("BloodlineSeriesTable.csv"):
        sid = int(num(r, 0))
        if sid > 0:
            out[sid] = dict(name=field(r, 2), ids=[int(num(r, 3 + k)) for k in range(3)])
    return dict(sorted(out.items()))


def load_bloodlines():
    return {int(num(r, 0)): dict(name=field(r, 2), folder=field(r, 3)) for r in rows("BloodlineTable.csv") if num(r, 0) > 0}


def load_lang():
    out = {}
    for r in rows("LanguageTable.csv"):
        try:
            out[int(field(r, 0))] = field(r, 1).replace("\\n", "\n")
        except ValueError:
            pass
    return out


# ───────────────────────── 畫 ─────────────────────────

def font(size, bold=False):
    return ImageFont.truetype(FONT_BOLD if bold else FONT_REG, int(size))


def text_top_center(img, cx, top, s, size, fill, bold=False, vertical=False, spacing=1.0, shadow=False):
    """X＝水平中心、Y＝頂端；vertical＝一字一行（跟面板的 SetTextElement 一樣）。"""
    d = ImageDraw.Draw(img)
    f = font(size, bold)
    if vertical:
        y = top
        for ch in s:
            w = d.textlength(ch, font=f)
            if shadow:
                d.text((cx - w / 2 + 2, y + 2), ch, font=f, fill=(10, 6, 14, 200))
            d.text((cx - w / 2, y), ch, font=f, fill=fill)
            y += size * 1.3 * spacing
    else:
        w = d.textlength(s, font=f)
        d.text((cx - w / 2, top), s, font=f, fill=fill)


def label_plate(img, cx, top, n, size, sel):
    """名字背板（同面板的 LabelPlate）：深色籤牌＋內縮金線框＋上下菱形吊飾。
    文字框：寬 fs*1.4、高 fs*1.3*n + fs*0.3（同 SetTextElement）；背板四周各多 PAD。"""
    tw = size * 1.4
    th = size * 1.3 * n + size * 0.3
    pw, ph = round(tw + PLATE_PAD_X * 2), round(th + PLATE_PAD_Y * 2)
    x0, y0 = round(cx - pw / 2), round(top - PLATE_PAD_Y)
    layer = Image.new("RGBA", img.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    d.rectangle([x0, y0, x0 + pw - 1, y0 + ph - 1], fill=PLATE_FILL)
    ga = PLATE_GOLD_SEL if sel else PLATE_GOLD
    g = GOLD + (ga,)
    i = PLATE_INSET
    d.rectangle([x0 + i, y0 + i, x0 + pw - 1 - i, y0 + ph - 1 - i], outline=g, width=1)
    r = PLATE_DIAMOND
    for yy, sgn in ((y0, -1), (y0 + ph - 1, 1)):
        d.line([(cx, yy), (cx, yy + sgn * PLATE_CORD)], fill=GOLD + (ga * 2 // 3,), width=1)
        d.polygon([(cx, yy - r), (cx + r, yy), (cx, yy + r), (cx - r, yy)], fill=GOLD + (min(255, ga + 40),))
    img.alpha_composite(layer)


def label_plate_h(img, cx, cy, text, size):
    """橫式名牌（英文版宣傳圖用）：同直式的深色籤牌＋內縮金線框，菱形吊飾改在左右兩端。X、Y＝中心。"""
    d = ImageDraw.Draw(img)
    f = font(size)
    lines = text.split("|")
    tw = max(d.textlength(t, font=f) for t in lines)
    lh = size * 1.3
    pw, ph = round(tw + 18 * 2), round(size * 0.25 + lh * len(lines) + size * 0.25)
    x0, y0 = round(cx - pw / 2), round(cy - ph / 2)
    layer = Image.new("RGBA", img.size, (0, 0, 0, 0))
    dl = ImageDraw.Draw(layer)
    dl.rectangle([x0, y0, x0 + pw - 1, y0 + ph - 1], fill=PLATE_FILL)
    g = GOLD + (PLATE_GOLD,)
    i = PLATE_INSET
    dl.rectangle([x0 + i, y0 + i, x0 + pw - 1 - i, y0 + ph - 1 - i], outline=g, width=1)
    r = PLATE_DIAMOND
    for xx, sgn in ((x0, -1), (x0 + pw - 1, 1)):
        dl.line([(xx, cy), (xx + sgn * PLATE_CORD, cy)], fill=GOLD + (PLATE_GOLD * 2 // 3,), width=1)
        dl.polygon([(xx - r, cy), (xx, cy - r), (xx + r, cy), (xx, cy + r)], fill=GOLD + (min(255, PLATE_GOLD + 40),))
    img.alpha_composite(layer)
    bb = d.textbbox((0, 0), "Hg", font=f)
    y = cy - lh * len(lines) / 2 + (lh - (bb[1] + bb[3])) / 2
    for t in lines:
        tx = cx - d.textlength(t, font=f) / 2
        d.text((tx + 2, y + 2), t, font=f, fill=(10, 6, 14, 200))
        d.text((tx, y), t, font=f, fill=PAPER + (230,))
        y += lh


PROMO_EN = os.path.join(ROOT, "tools", "memory", "promo_en.csv")
EN_TITLE_MAX_W, EN_TITLE_SIZE = 560, 84


def load_promo_en(sid):
    for r in csv.DictReader(open(PROMO_EN, encoding="utf-8")):
        if r["SeriesId"].strip() == str(sid):
            return r
    sys.exit(f"tools/memory/promo_en.csv 沒有系列 {sid} 的英文名")


def draw_promo_en(canvas, sid, lay, stage_count, zh_names):
    """英文版宣傳圖：系列名改橫排放左上、名牌改橫式。名稱與名牌位置讀 promo_en.csv。"""
    en = load_promo_en(sid)
    d = ImageDraw.Draw(canvas)
    size = int(en.get("TitleSize") or EN_TITLE_SIZE)
    while size > 56 and d.textlength(en["Title"], font=font(size, True)) > EN_TITLE_MAX_W:
        size -= 2
    f = font(size, True)
    tx, ty = float(en.get("TitleX") or 72), float(en.get("TitleY") or 44)
    d.text((tx + 3, ty + 3), en["Title"], font=f, fill=(10, 6, 14, 170))
    d.text((tx, ty), en["Title"], font=f, fill=PAPER)
    for k in range(1, stage_count + 1):
        el = lay.get(f"Label{k}")
        name = en.get(f"Name{k}", "").strip()
        if not el or not name:
            continue
        x, y = en.get(f"Label{k}X", "").strip(), en.get(f"Label{k}Y", "").strip()
        if x and y:
            cx, cy = float(x), float(y)
        else:   # 沒填：直式名牌的中心
            fs = el["FontSize"] or 24
            n = max(1, len(zh_names[k - 1]))
            cx, cy = el["X"], el["Y"] + (fs * 1.3 * n + fs * 0.3) / 2
        label_plate_h(canvas, cx, cy, name, 22)


def ramp(w, h, fn, horizontal=False):
    """alpha 漸層遮罩。fn(t)：t 由上(0)往下(1)、或由左(0)往右(1)。"""
    n = w if horizontal else h
    line = Image.new("L", (n, 1) if horizontal else (1, n))
    px = line.load()
    for i in range(n):
        a = int(max(0, min(1, fn((i + 0.5) / n))) * 255)
        if horizontal:
            px[i, 0] = a
        else:
            px[0, i] = a
    return line.resize((w, h), Image.NEAREST)


def overlay(base, rgb, mask, x=0, y=0, alpha=1.0):
    layer = Image.new("RGBA", mask.size, rgb + (0,))
    if alpha != 1.0:
        mask = mask.point(lambda v: int(v * alpha))
    layer.putalpha(mask)
    base.alpha_composite(layer, (int(x), int(y)))


def outline(img, x, y, w, h, rgba):
    d = ImageDraw.Draw(img)
    d.rectangle([x, y, x + w - 1, y + h - 1], outline=rgba, width=1)


def portrait_path(folder):
    for name in ("intro.png", "normal.png"):
        p = os.path.join(TALK, folder or "Base", name)
        if os.path.exists(p):
            return p
    return None


def place_portrait(canvas, path, el, state, sil_rgba, measure=None):
    """state：sel / own / dark / silart。對位規則同 PlacePortrait：看得見的身體中心＝X、腳底＝Y、身體高＝H。
    measure＝拿來量位置的圖（專用剪影圖用原圖量，換圖不跳）。"""
    im = Image.open(path).convert("RGBA")
    mim = Image.open(measure).convert("RGBA") if measure else im
    bbox = mim.split()[3].getbbox() or (0, 0, mim.width, mim.height)
    content_h = bbox[3] - bbox[1]
    k = el["H"] / max(1, content_h)
    im = im.resize((max(1, int(im.width * k)), max(1, int(im.height * k))), Image.LANCZOS)
    cx = (bbox[0] + bbox[2]) / 2 * k
    left = el["X"] - cx
    top = el["Y"] - bbox[3] * k
    if state == "dark":
        r, g, b, a = im.split()
        mult = [c / 255 for c in sil_rgba[:3]]
        im = Image.merge("RGBA", (r.point(lambda v: int(v * mult[0])), g.point(lambda v: int(v * mult[1])),
                                  b.point(lambda v: int(v * mult[2])), a.point(lambda v: int(v * sil_rgba[3] / 255))))
    elif state == "silart":
        pass   # 專用剪影圖：原色
    elif state == "own":
        r, g, b, a = im.split()
        im = Image.merge("RGBA", (r.point(lambda v: int(v * OWNED_DIM[0])), g.point(lambda v: int(v * OWNED_DIM[1])),
                                  b.point(lambda v: int(v * OWNED_DIM[2])), a))
    else:
        bw = (bbox[2] - bbox[0]) * k
        gw, gh = int(max(bw, el["H"] * 0.6) * 1.3), int(el["H"] * 1.25)
        # 同 MemorySprites.RadialGlow：中心 1、邊緣 0、(1-d)² 衰減
        g1 = Image.new("L", (64, 64))
        gp = g1.load()
        for yy in range(64):
            for xx in range(64):
                dd = ((xx + 0.5 - 32) ** 2 + (yy + 0.5 - 32) ** 2) ** 0.5 / 32
                gp[xx, yy] = int(max(0.0, 1 - dd) ** 2 * 255 * 0.30)
        glow = g1.resize((gw, gh), Image.BILINEAR)
        overlay(canvas, (242, 219, 176), glow, el["X"] - gw / 2, el["Y"] - el["H"] / 2 - gh / 2)
        # 描邊：alpha 用 smoothstep(0.18, 0.30) 收成實心剪影（同 UI/SolidFill），往各方向偏移疊上
        def _ss(v):
            t = max(0.0, min(1.0, (v / 255 - 0.18) / 0.12))
            return int(t * t * (3 - 2 * t) * 255)
        mask = im.split()[3].point(_ss)
        import math
        for n, r, a in STROKE_PASSES:
            for k in range(n):
                ang = k * math.pi * 2 / n
                overlay(canvas, GOLD, mask, round(left + math.cos(ang) * r), round(top - math.sin(ang) * r), alpha=a)
    canvas.alpha_composite(im, (int(left), int(top)))


def render(sid, owned, select, layout_id=None, promo=False, ui_lang="zh"):
    series = load_series()
    bl = load_bloodlines()
    lang = load_lang()
    if sid not in series:
        sys.exit(f"系列 {sid} 不在 BloodlineSeriesTable.csv")
    s = series[sid]
    mem = load_memory_def(sid)
    layouts = load_layouts()
    lay = layouts.get(layout_id or mem["LayoutId"]) or layouts.get("Default") or {}
    stage_count = sum(1 for i in s["ids"] if i > 0)

    canvas = Image.new("RGBA", (W, H), mem["SkyBottom"][:3] + (255,))
    # 背景：有圖就鋪滿（envelope），沒有就上色漸層
    bgp = OVERRIDE["bg"] or (os.path.join(RES, mem["Background"] + ".png") if mem["Background"] else None)
    if bgp and os.path.exists(bgp):
        bg = Image.open(bgp).convert("RGBA")
        k = max(W / bg.width, H / bg.height)
        bg = bg.resize((int(bg.width * k + 1), int(bg.height * k + 1)), Image.LANCZOS)
        canvas.alpha_composite(bg.crop(((bg.width - W) // 2, (bg.height - H) // 2, (bg.width - W) // 2 + W, (bg.height - H) // 2 + H)))
    else:
        overlay(canvas, mem["SkyTop"][:3], ramp(W, H, lambda t: 1 - t))

    # 三階立繪（Order 小的先畫）
    els = []
    for k in range(1, stage_count + 1):
        el = lay.get(f"Stage{k}")
        if el:
            els.append((el["Order"], k, el))
    for _, k, el in sorted(els):
        bid = s["ids"][k - 1]
        # 同面板：燃燈記憶專用圖 ＞ 對話立繪；沒取得時有專用剪影圖就原色畫它
        p = pick(OVERRIDE["art"][k - 1], mem["Art"][k - 1]) or portrait_path(bl.get(bid, {}).get("folder"))
        if not p:
            print(f"[預覽] 第 {k} 階（血統 {bid}）找不到圖，略過")
            continue
        state = "dark" if k not in owned else ("sel" if k == select else "own")
        sil = pick(OVERRIDE["sil"][k - 1], mem["Sil"][k - 1]) if state == "dark" else None
        if sil:
            place_portrait(canvas, sil, el, "silart", mem["Silhouette"], measure=p)
        else:
            place_portrait(canvas, p, el, state, mem["Silhouette"])

    # 壓暗：下方 62%、左側 32%（同面板）
    sh = int(H * 0.62)
    overlay(canvas, SCRIM, ramp(W, sh, lambda t: t / 0.55 * 0.55 if t < 0.55 else 0.55 + (t - 0.55) / 0.45 * 0.37), 0, H - sh)
    lw = int(W * 0.32)
    overlay(canvas, SCRIM, ramp(lw, H, lambda t: 1 - t, horizontal=True), 0, 0, alpha=0.45)

    def name_of(k):
        bid = s["ids"][k - 1]
        return bl.get(bid, {}).get("name", "？？？") if (k == 1 or k in owned) else lang.get(14004, "？？？")

    if promo and ui_lang == "en":
        draw_promo_en(canvas, sid, lay, stage_count, [name_of(k) for k in range(1, stage_count + 1)])
        return canvas

    # 立繪旁的名字
    for k in range(1, stage_count + 1):
        el = lay.get(f"Label{k}")
        if not el:
            continue
        sel = k == select
        fs = (el["FontSize"] or 24) + (4 if sel else 0)
        col = GOLD + (255,) if sel else PAPER + (191,) if (k in owned or k == 1) else PAPER + (153,)
        nm = name_of(k)
        if el["Vertical"]:
            label_plate(canvas, el["X"], el["Y"], max(1, len(nm)), fs, sel)
        text_top_center(canvas, el["X"], el["Y"], nm, fs, col, vertical=el["Vertical"], shadow=True)

    if promo:   # 宣傳圖：只留背景＋三階＋名牌＋系列名，其餘 UI 全關
        el = lay.get("Title")
        if el:
            text_top_center(canvas, el["X"], el["Y"], s["name"], el["FontSize"] or 160, PAPER, bold=True,
                            vertical=el["Vertical"], spacing=0.92)
        return canvas

    # 說明底框
    el = lay.get("Panel")
    if el and el["W"] > 0 and el["H"] > 0:
        box = Image.new("RGBA", (int(el["W"]), int(el["H"])), PANEL_FILL)
        canvas.alpha_composite(box, (int(el["X"]), int(el["Y"])))
        outline(canvas, el["X"], el["Y"], el["W"], el["H"], GOLD + (89,))

    # 說明文字
    el = lay.get("Desc")
    if el:
        d = ImageDraw.Draw(canvas)
        x0, y0, w0, h0 = el["X"], el["Y"], el["W"], el["H"]
        big = ["壹", "貳", "參"][select - 1]
        small = lang.get(14013 + select, "一二三"[select - 1])
        title = f"{lang.get(14010 + select, big)} · {name_of(select)}"
        f32 = font(32, True)
        d.text((x0, y0 + 2), title, font=f32, fill=PAPER)
        tw = d.textlength(title, font=f32)
        sub = lang.get(14007, "{0} · 第{1}階").replace("{0}", s["name"]).replace("{1}", small)
        d.text((x0 + tw + 24, y0 + 14), sub, font=font(16), fill=GOLD + (204,))
        d.line([(x0, y0 + 56), (x0 + w0 - 24, y0 + 56)], fill=GOLD + (64,), width=1)
        lid = 14100 + sid * 10 + (3 + select if select in owned else select)
        body = lang.get(lid, f"[lang:{lid}]")
        f22 = font(22)
        yy = y0 + 68
        for para in body.split("\n"):
            line = ""
            for ch in para:
                if d.textlength(line + ch, font=f22) > w0 - 24:
                    if yy + 30 < y0 + h0:
                        d.text((x0, yy), line, font=f22, fill=PAPER + (230,))
                    yy += 22 * 1.25 * 1.3
                    line = ""
                line += ch
            if yy + 30 < y0 + h0:
                d.text((x0, yy), line, font=f22, fill=PAPER + (230,))
            yy += 22 * 1.25 * 1.3

    # 屬性欄
    el = lay.get("Stats")
    if el and el["W"] > 0 and el["H"] > 0:
        d = ImageDraw.Draw(canvas)
        d.line([(el["X"] - 28, el["Y"] + 6), (el["X"] - 28, el["Y"] + el["H"] - 6)], fill=GOLD + (64,), width=1)
        d.text((el["X"], el["Y"] + 10), lang.get(14005, "血統屬性"), font=font(20), fill=GOLD + (217,))
        d.text((el["X"], el["Y"] + 60), lang.get(14006, "（之後開放）"), font=font(16), fill=PAPER + (89,))

    # 系列名＋已覺醒
    el = lay.get("Title")
    if el:
        text_top_center(canvas, el["X"], el["Y"], s["name"], el["FontSize"] or 160, PAPER, bold=True,
                        vertical=el["Vertical"], spacing=0.92)
    el = lay.get("Sub")
    if el:
        n = sum(1 for k in owned if k <= stage_count)
        sub = (lang.get(14008, "已覺醒 {0} / {1}").replace("{0}", str(n)).replace("{1}", str(stage_count))
               if n else lang.get(14017, "尚未覺醒"))
        text_top_center(canvas, el["X"], el["Y"], sub, el["FontSize"] or 15, GOLD + (217,), vertical=el["Vertical"])

    draw_shell(canvas, series, sid, owned, mem)
    return canvas


def draw_shell(canvas, series, sid, owned, mem):
    """外殼（固定）：標題、分頁、ESC、底部頁籤。其他系列一律畫成「沒取得」。"""
    d = ImageDraw.Draw(canvas)
    d.text((64, 30), "燃燈記憶", font=font(34, True), fill=PAPER)
    overlay(canvas, GOLD, ramp(1270, 1, lambda t: 1 - t, horizontal=True), 270, 50, alpha=0.6)
    text_top_center(canvas, 1600, 28, "血統", 26, PAPER, bold=True)
    d.rectangle([1572, 72, 1627, 73], fill=GOLD)
    text_top_center(canvas, 1650, 30, "｜", 20, PAPER + (102,))
    text_top_center(canvas, 1700, 28, "劇本", 26, PAPER + (71,))
    outline(canvas, 1790, 40, 40, 24, PAPER + (115,))
    text_top_center(canvas, 1810, 44, "ESC", 12, PAPER + (179,))

    overlay(canvas, GOLD, ramp(1760, 1, lambda t: min(t, 1 - t) / 0.2, horizontal=True), 80, TAB_TOP, alpha=0.5)
    ids = list(series.keys())
    content_w = len(ids) * (TAB_W + TAB_GAP) - TAB_GAP
    x = TAB_L + max(0, ((TAB_R - TAB_L) - content_w) / 2)
    top = TAB_TOP + 4
    for i, s_id in enumerate(ids):
        cx = x + i * (TAB_W + TAB_GAP) + TAB_W / 2
        sel = s_id == sid
        n = len([k for k in owned if k <= 3]) if sel else 0
        any_ = n > 0
        if sel:
            box = Image.new("RGBA", (TAB_W, 1080 - top), GOLD + (18,))
            canvas.alpha_composite(box, (int(cx - TAB_W / 2), top))
            d.rectangle([cx - 30, 1080 - 11, cx + 30, 1080 - 9], fill=GOLD)
        sz = 50 if sel else 40
        sy = top + (9 if sel else 18)
        ch = (mem["SealChar"] if sel and mem["SealChar"] else series[s_id]["name"][:1])
        if any_:
            d.rectangle([cx - sz / 2, sy, cx + sz / 2, sy + sz], fill=SEAL_RED)
            d.rectangle([cx - sz / 2 + 2.5, sy + 2.5, cx + sz / 2 - 2.5, sy + sz - 2.5], outline=PAPER + (115,))
        else:
            d.rectangle([cx - sz / 2 + 2.5, sy + 2.5, cx + sz / 2 - 2.5, sy + sz - 2.5], outline=DIM + (128,))
        text_top_center(canvas, cx, sy + sz * 0.12, ch, sz * 0.6, PAPER if any_ else DIM + (140,), bold=True)
        nf = 18 if sel else 16
        text_top_center(canvas, cx, top + 70, series[s_id]["name"], nf,
                        GOLD if sel else (PAPER + (191,) if any_ else DIM + (153,)))
        for k in range(3):
            px, py = cx - 12 + k * 12, top + 106
            has = sel and (k + 1) in owned
            if has:
                d.ellipse([px - 3, py - 3, px + 3, py + 3], fill=GOLD)
            else:
                d.ellipse([px - 3, py - 3, px + 3, py + 3], outline=GOLD + (153 if any_ else 64,))


PROMO_H = 720   # 宣傳圖只取上方 2/3（下方原本被說明框蓋住，背景那塊沒細修）


def main():
    ap = argparse.ArgumentParser(description="燃燈記憶血統頁版型預覽")
    ap.add_argument("series", type=int, help="系列 Id（BloodlineSeriesTable.csv）")
    ap.add_argument("--owned", default="1,2", help="取得過的階，逗號分隔（例 1,2；空字串＝都沒有）")
    ap.add_argument("--select", type=int, default=0, help="選中第幾階（預設＝取得過的最高階，沒有就 1）")
    ap.add_argument("--layout", default=None, help="強制用某個版型（預設照 MemoryBloodlineTable.csv）")
    ap.add_argument("--bg", default=None, help="（試做用）改用這張背景圖檔，不讀表")
    ap.add_argument("--art", default=None, help="（試做用）三階專用圖檔，逗號分隔；空的位置照表")
    ap.add_argument("--sil", default=None, help="（試做用）三階剪影圖檔，逗號分隔；空的位置照表")
    ap.add_argument("--promo", action="store_true",
                    help="宣傳圖：三階全彩不選取、拿掉頁籤／說明框／屬性框／標題列／已覺醒小字，裁上方 1920×720")
    ap.add_argument("--lang", default="zh", choices=["zh", "en"],
                    help="（只配 --promo）en＝英文版宣傳圖：系列名橫排、名牌橫式，名稱與位置讀 tools/memory/promo_en.csv")
    ap.add_argument("-o", "--out", default=None, help="輸出 PNG 路徑（預設 TempImage/burning_lamp_memory/preview/<系列Id>.png）")
    a = ap.parse_args()
    owned = {int(x) for x in a.owned.split(",") if x.strip()}
    select = a.select or (max(owned) if owned else 1)
    OVERRIDE["bg"] = a.bg
    OVERRIDE["art"] = (a.art or ",,").split(",")
    OVERRIDE["sil"] = (a.sil or ",,").split(",")
    if a.promo:
        owned, select = {1, 2, 3}, 0
    img = render(a.series, owned, select, a.layout, promo=a.promo, ui_lang=a.lang)
    if a.promo:
        img = img.crop((0, 0, W, PROMO_H))
    out = a.out or os.path.join(ROOT, "TempImage", "burning_lamp_memory", "preview", f"{a.series}.png")
    os.makedirs(os.path.dirname(out), exist_ok=True)
    img.convert("RGB").save(out)
    print(out)


if __name__ == "__main__":
    main()
