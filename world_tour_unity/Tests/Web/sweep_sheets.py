"""Phase 11A catalogue sweep: contact sheets and the editor-vs-build report.

    python Tests/Web/sweep_sheets.py --editor <editor cells dir> --build <build cells dir> --shots <unity_team/shots/phase11> [--prefix 11A_sweep]

Reads editor.json (Assets/Editor/AvatarSweep.cs) and build.json (Tests/Web/world_sweep.mjs) and their cell PNGs. Writes, from the BUILD cells (the real WebGL game):
11A_sweep_hair.png, _hats, _glasses_bags, _tops, _bottoms_shoes, _faces_guitars, _hair_hats (every hair under every hat), _reload, _mirror; the same from the
editor cells as 11A_sweep_editor_*.png; and 11A_sweep_report.json (item by item: parts and faults in the editor and in the build). A cell with a fault has a red frame.
"""
import argparse, json, os
from PIL import Image, ImageDraw, ImageFont

GROUPS = [("hair", ["hair"]), ("hats", ["hat"]), ("glasses_bags", ["glasses", "bag"]), ("tops", ["top"]), ("bottoms_shoes", ["bottom", "shoes"]), ("faces_guitars", ["face", "guitar"])]
PAL = ["pink", "peach", "navy", "rose", "red", "wine", "orange", "yellow", "honey", "lime", "green", "mint", "teal", "sky", "blue", "lilac",
       "purple", "magenta", "chestnut", "brown", "white", "cream", "grey", "black"]
PAT = ["", " stripes", " dots", " stars", " checks"]
CW, CH, LH = 150, 180, 30


def font(size):
    for f in ("C:/Windows/Fonts/consola.ttf", "C:/Windows/Fonts/arial.ttf"):
        if os.path.exists(f):
            return ImageFont.truetype(f, size)
    return ImageFont.load_default()


F, FB = font(11), font(15)


def view_name(cell):
    t = cell.rsplit("_t", 1)[-1].split(".")[0]
    return {"0": "front", "35": "3/4", "145": "back 3/4", "20": "3/4"}.get(t, t + " deg")


def cell_img(base, rel, w=None, h=None):
    w, h = w or CW, h or CH
    p = os.path.join(base, rel) if rel else None
    if p and os.path.exists(p):
        im = Image.open(p).convert("RGB")
        im.thumbnail((w, h))
        bg = Image.new("RGB", (w, h), (219, 224, 235))
        bg.paste(im, ((w - im.width) // 2, (h - im.height) // 2))
        return bg
    bg = Image.new("RGB", (w, h), (255, 255, 255))
    ImageDraw.Draw(bg).text((8, h // 2), "missing", fill=(200, 0, 0), font=F)
    return bg


def grid(rows, title, out):
    """rows: list of (row label, [(cell rel path, label line 1, label line 2, faulty, base dir)])"""
    if not rows:
        return
    cols = max(len(r[1]) for r in rows)
    W, top = cols * (CW + 6) + 12, 34
    H = top + len(rows) * (CH + LH + 8) + 8
    sheet = Image.new("RGB", (W, H), (250, 250, 252))
    d = ImageDraw.Draw(sheet)
    d.text((10, 8), title, fill=(30, 30, 60), font=FB)
    y = top
    for label, cells in rows:
        x = 8
        for rel, l1, l2, bad, base in cells:
            sheet.paste(cell_img(base, rel), (x, y))
            if bad:
                d.rectangle([x - 2, y - 2, x + CW + 1, y + CH + 1], outline=(220, 0, 0), width=3)
            d.text((x + 2, y + CH + 2), l1, fill=(20, 20, 20), font=F)
            d.text((x + 2, y + CH + 15), l2, fill=(200, 0, 0) if bad else (90, 90, 110), font=F)
            x += CW + 6
        y += CH + LH + 8
    sheet.save(out, optimize=True)
    print("wrote", out, sheet.size)


def item_rows(data, base, slots):
    rows, by = [], {}
    for it in data.get("items", []):
        if it["slot"] in slots:
            by.setdefault((it["slot"], it["id"]), []).append(it)
    for (slot, iid), vs in by.items():
        cells = []
        for v in vs:
            col = "" if slot == "face" else PAL[v["color"]] + PAT[v["pattern"]]
            for c in v["cells"]:
                bad = len(v["faults"]) > 0
                cells.append((c, iid, (col + " " + view_name(c)).strip() if not bad else ",".join(v["faults"])[:24], bad, base))
        rows.append((iid, cells))
    return rows


def combo_rows(data, base):
    by = {}
    for c in data.get("combos", []):
        by.setdefault(c["hair"], []).append(c)
    rows = []
    for hair, cs in by.items():
        rows.append((hair, [(c["cells"][0], hair.split(":")[1] + " + " + c["hat"].split(":")[1], ",".join(c["faults"])[:24] if c["faults"] else "3/4", len(c["faults"]) > 0, base) for c in cs]))
    return rows


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--editor", required=True)
    ap.add_argument("--build", required=True)
    ap.add_argument("--shots", required=True)
    ap.add_argument("--prefix", default="11A_sweep")
    a = ap.parse_args()
    ed = json.load(open(os.path.join(a.editor, "editor.json"))) if os.path.exists(os.path.join(a.editor, "editor.json")) else {"items": [], "combos": []}
    bd = json.load(open(os.path.join(a.build, "build.json"))) if os.path.exists(os.path.join(a.build, "build.json")) else {"items": [], "combos": []}
    os.makedirs(a.shots, exist_ok=True)
    for name, slots in GROUPS:
        grid(item_rows(bd, a.build, slots), f"{a.prefix}_{name}: WebGL build, item id under each cell (red frame = fault)", os.path.join(a.shots, f"{a.prefix}_{name}.png"))
        grid(item_rows(ed, a.editor, slots), f"{a.prefix}_editor_{name}: editor (bind pose), item id under each cell", os.path.join(a.shots, f"{a.prefix}_editor_{name}.png"))
    grid(combo_rows(bd, a.build), f"{a.prefix}_hair_hats: every hair style under every hat, WebGL build", os.path.join(a.shots, f"{a.prefix}_hair_hats.png"))
    grid(combo_rows(ed, a.editor), f"{a.prefix}_editor_hair_hats: every hair style under every hat, editor", os.path.join(a.shots, f"{a.prefix}_editor_hair_hats.png"))
    rl = bd.get("reload", [])
    if rl:
        rows = [("reload", [(r["cell"], f"reload {r['round']}", ("ok" if not any(s["faults"] for s in r["slots"].values()) else "FAULT"), any(s["faults"] for s in r["slots"].values()), a.build) for r in rl[i:i + 7]]) for i in range(0, len(rl), 7)]
        grid(rows, f"{a.prefix}_reload: every slot right after a reload from a save (nothing clicked)", os.path.join(a.shots, f"{a.prefix}_reload.png"))
    bq = bd.get("boutique", [])
    if bq:
        rows = [(b["rack"], [(s["cell"], s["id"], ("on her" if s["onHer"] == s["id"] else "NOT on her") if not s["faults"] else ",".join(s["faults"])[:24], s["onHer"] != s["id"] or bool(s["faults"]), a.build) for s in b["seen"]]) for b in bq]
        global CW, CH
        CW, CH = 400, 300
        grid(rows, f"{a.prefix}_mirror: boutique store cards, the item on her at the mirror", os.path.join(a.shots, f"{a.prefix}_mirror.png"))
        CW, CH = 150, 180

    # the editor-vs-build report, item by item
    key = lambda it: f"{it['id']}|{it['color']}|{it['pattern']}"
    em = {key(i): i for i in ed.get("items", [])}
    bm = {key(i): i for i in bd.get("items", [])}
    items = []
    for k in sorted(set(em) | set(bm), key=lambda s: s):
        e, b = em.get(k), bm.get(k)
        iid, col, pat = k.split("|")
        row = {"id": iid, "color": int(col), "pattern": int(pat),
               "editor": None if e is None else {"parts": e["parts"], "faults": e["faults"]},
               "build": None if b is None else {"parts": b["parts"], "faults": b["faults"]}}
        row["same"] = e is not None and b is not None and e["parts"] == b["parts"] and not e["faults"] and not b["faults"]
        if e is not None and b is not None and e["parts"] != b["parts"]:
            row["note"] = "part count differs between editor and build"
        items.append(row)
    ck = lambda c: c["hair"] + "|" + c["hat"]
    ec, bc = {ck(c): c for c in ed.get("combos", [])}, {ck(c): c for c in bd.get("combos", [])}
    combos = [{"hair": k.split("|")[0], "hat": k.split("|")[1], "editor": ec.get(k, {}).get("faults"), "build": bc.get(k, {}).get("faults"),
               "editorParts": ec.get(k, {}).get("hairParts"), "buildParts": bc.get(k, {}).get("hairParts")} for k in sorted(set(ec) | set(bc))]
    rep = {
        "what": "11A catalogue sweep: every avatar item on the Star in the editor (AvatarSweep.cs, bind pose) and in the real WebGL build (world_sweep.mjs), judged by AvatarSweepCheck",
        "summary": {
            "items": len(items), "inBoth": sum(1 for i in items if i["editor"] and i["build"]),
            "editorFaults": sum(1 for i in items if i["editor"] and i["editor"]["faults"]), "buildFaults": sum(1 for i in items if i["build"] and i["build"]["faults"]),
            "partCountDiffers": sum(1 for i in items if i.get("note")), "allSame": all(i["same"] for i in items) if items else False,
            "combos": len(combos), "comboFaultsEditor": sum(1 for c in combos if c["editor"]), "comboFaultsBuild": sum(1 for c in combos if c["build"]),
            "reloadRounds": len(rl), "reloadFailures": sum(1 for r in rl if any(s["faults"] or s["id"] != r["want"].get(sl) for sl, s in r["slots"].items())),
            "mirrorCards": sum(len(b["seen"]) for b in bq), "consoleErrors": len(bd.get("errors", [])), "buildFailures": bd.get("failures", []),
        },
        "items": items, "combos": combos, "reload": rl, "boutique": bq, "consoleErrors": bd.get("errors", []),
    }
    out = os.path.join(a.shots, f"{a.prefix}_report.json")
    json.dump(rep, open(out, "w"), indent=1)
    print("wrote", out, json.dumps(rep["summary"]))


if __name__ == "__main__":
    main()
