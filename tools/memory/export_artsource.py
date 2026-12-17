#!/usr/bin/env python3
"""燃燈記憶：把已完成血統頁的定稿素材＋整頁預覽＋設計筆記整理進 ArtSource/BurningLampMemory/。

用法：
    python3 tools/memory/export_artsource.py            # 所有已有背景的系列（MemoryBloodlineTable 的 Background 有填）
    python3 tools/memory/export_artsource.py 11 9       # 只整理指定系列 Id

每個系列一個資料夾 `ArtSource/BurningLampMemory/<兩位數系列Id>_<素材Key>/`：
    Background.png                背景（跟遊戲 Resources 同一張）
    <階>_<名>.png / _sil.png      三階專用圖與剪影（同上）
    Preview_Awakened.png          三階都取得、選第三階的整頁（preview_layout.py 畫的，跟遊戲同規則）
    Preview_Unawakened.png        都沒取得（剪影）的整頁
    NOTES.md                      設計筆記（自動從表與 readme/BURNING_LAMP_MEMORY.md 抄來）

整個資料夾每次重跑都會覆寫——要改設計請改來源（表、BURNING_LAMP_MEMORY.md、Resources 的圖）再重跑，
不要直接改這裡的檔案。
"""
import importlib.util
import os
import re
import shutil
import subprocess
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
spec = importlib.util.spec_from_file_location("preview_layout", os.path.join(HERE, "preview_layout.py"))
pl = importlib.util.module_from_spec(spec)
spec.loader.exec_module(pl)

ROOT = pl.ROOT
OUT = os.path.join(ROOT, "ArtSource", "BurningLampMemory")
DOC = os.path.join(ROOT, "readme", "BURNING_LAMP_MEMORY.md")
STAGE_CN = ["一", "二", "三"]


def mem_rows():
    out = {}
    for r in pl.rows("MemoryBloodlineTable.csv"):
        sid = int(pl.num(r, 0))
        if sid > 0 and pl.field(r, 2):
            out[sid] = dict(layout=pl.field(r, 1), bg=pl.field(r, 2), top=pl.field(r, 3), bottom=pl.field(r, 4),
                            art=[pl.field(r, 7 + k) for k in range(3)],
                            sil=[pl.field(r, 10 + k) for k in range(3)], note=pl.field(r, 13))
    return out


def layout_rows(layout_id):
    return [r for r in pl.rows("MemoryLayoutTable.csv") if pl.field(r, 0) == layout_id]


def doc_rows(layout_id):
    """BURNING_LAMP_MEMORY.md 版型表裡 `| `<LayoutId>` | … |` 的列（可能不只一列）。"""
    if not os.path.exists(DOC):
        return []
    pat = re.compile(r"^\|\s*`" + re.escape(layout_id) + r"`\s*\|")
    out = []
    for line in open(DOC, encoding="utf-8"):
        if pat.match(line):
            cells = [c.strip() for c in line.strip().strip("|").split("|")]
            out.append(cells[1:])
    return out


def copy_res(res_path, dest):
    src = pl.res_png(res_path) if res_path else None
    if src and os.path.exists(src):
        shutil.copyfile(src, dest)
        return True
    return False


def export(sid, m, series, bls):
    key = os.path.basename(m["bg"])
    folder = os.path.join(OUT, f"{sid:02d}_{key}")
    os.makedirs(folder, exist_ok=True)
    s = series.get(sid, dict(name=key, ids=[0, 0, 0]))
    names = [bls.get(bid, {}).get("name", "？") for bid in s["ids"]]

    files = []
    if copy_res(m["bg"], os.path.join(folder, "Background.png")):
        files.append("Background.png")
    for k in range(3):
        for path in (m["art"][k], m["sil"][k]):
            if not path:
                continue
            fn = f"{k + 1}_{os.path.basename(path)}.png"
            if copy_res(path, os.path.join(folder, fn)):
                files.append(fn)

    tool = os.path.join(HERE, "preview_layout.py")
    for fn, owned, sel in (("Preview_Awakened.png", "1,2,3", "3"), ("Preview_Unawakened.png", "", "1")):
        subprocess.run([sys.executable, tool, str(sid), "--owned", owned, "--select", sel,
                        "-o", os.path.join(folder, fn)], check=True, capture_output=True)
        files.append(fn)

    L = []
    L.append(f"# 燃燈記憶 · {s['name']}（系列 {sid}）\n")
    L.append("> 自動產生：`python3 tools/memory/export_artsource.py " + str(sid) + "`。"
             "要改內容請改來源（`MemoryBloodlineTable.csv`／`MemoryLayoutTable.csv`／`readme/BURNING_LAMP_MEMORY.md`／Resources 的圖）後重跑。\n")
    L.append("## 基本\n")
    L.append(f"- 版型：`{m['layout']}`；背景：`{m['bg']}`；天空色 {m['top']} → {m['bottom']}")
    for k in range(3):
        art = os.path.basename(m["art"][k]) if m["art"][k] else "（未指定）"
        L.append(f"- 第{STAGE_CN[k]}階 **{names[k]}**：`{art}`")
    L.append("")
    docs = doc_rows(m["layout"])
    if docs:
        L.append("## 設計（作者決定與原因）\n")
        for cells in docs:
            title = cells[0] if cells else ""
            body = cells[1] if len(cells) > 1 else ""
            L.append(f"**{title}**：{body}\n")
    lay = layout_rows(m["layout"])
    if lay:
        L.append("## 三階位置（MemoryLayoutTable）\n")
        L.append("| 元素 | X | Y | H | Order | 備註 |")
        L.append("|---|---|---|---|---|---|")
        for r in lay:
            el = pl.field(r, 0 + 1)
            if el.startswith("Stage"):
                L.append(f"| {el} | {pl.field(r, 2)} | {pl.field(r, 3)} | {pl.field(r, 5)} | {pl.field(r, 8)} | {pl.field(r, 9)} |")
        L.append("")
    if m["note"]:
        L.append("## 表備註（MemoryBloodlineTable）\n")
        L.append(m["note"] + "\n")
    L.append("## 檔案\n")
    for fn in files:
        L.append(f"- `{fn}`")
    L.append("")
    with open(os.path.join(folder, "NOTES.md"), "w", encoding="utf-8") as f:
        f.write("\n".join(L))
    return folder, len(files)


def main():
    want = [int(a) for a in sys.argv[1:]]
    rows = mem_rows()
    series = pl.load_series()
    bls = pl.load_bloodlines()
    for sid in sorted(rows):
        if want and sid not in want:
            continue
        folder, n = export(sid, rows[sid], series, bls)
        print(f"{sid:>3} → {os.path.relpath(folder, ROOT)}（{n} 個圖檔＋NOTES.md）")


if __name__ == "__main__":
    main()
