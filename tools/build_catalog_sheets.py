"""Generate 256x256 in-game thumbnails (Game/Assets/Resources/Thumbnails/<id>.png)
and visual review sheets (catalog_30_sheet.png + before_after_matured.png)."""
from pathlib import Path
import json
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[1]
DEMO_DIR = ROOT / "Game/Assets/Resources/Demo"
THUMB_DIR = ROOT / "Game/Assets/Resources/Thumbnails"
OUT_DIR = ROOT / "docs/catalog-review"
RENDER_DIR = OUT_DIR / "renders"

FONT_REG = "/System/Library/Fonts/Supplemental/Arial.ttf"
FONT_BOLD = "/System/Library/Fonts/Supplemental/Arial Bold.ttf"
BARLOW_MED = ROOT / "Game/Assets/Resources/Fonts/Barlow-Medium.ttf"
BARLOW_SEMI = ROOT / "Game/Assets/Resources/Fonts/Barlow-SemiBold.ttf"


def load_font(size, bold=False):
    candidates = [BARLOW_SEMI if bold else BARLOW_MED, FONT_BOLD if bold else FONT_REG]
    for p in candidates:
        if Path(p).exists():
            return ImageFont.truetype(str(p), size)
    return ImageFont.load_default()


def main():
    THUMB_DIR.mkdir(parents=True, exist_ok=True)
    post = json.loads((OUT_DIR / "post_r03_audit.json").read_text(encoding="utf-8"))
    pre = json.loads((OUT_DIR / "pre_r03_audit.json").read_text(encoding="utf-8"))
    post_list = post["levels"] if isinstance(post, dict) else post
    pre_list = pre["levels"] if isinstance(pre, dict) else pre
    post_by_id = {r["id"]: r for r in post_list}
    pre_by_id = {r["id"]: r for r in pre_list}

    levels = []
    for lp in sorted(DEMO_DIR.glob("*/Level.json")):
        lv = json.loads(lp.read_text(encoding="utf-8"))
        levels.append(lv)
    levels.sort(key=lambda d: d["order"])

    # 1. Export crisp 256x256 thumbnails for Unity Resources/Thumbnails/<id>.png
    for lv in levels:
        src = RENDER_DIR / f"L{lv['order']:02d}_{lv['id']}.png"
        im = Image.open(src).convert("RGB")
        thumb = im.resize((256, 256), Image.Resampling.LANCZOS)
        thumb.save(THUMB_DIR / f"{lv['id']}.png", format="PNG", optimize=True)
    print(f"Exported {len(levels)} studio thumbnails to {THUMB_DIR}")

    # 2. Build 30-level Master Visual Catalog Contact Sheet (5 cols x 6 rows + 3 collection headers)
    cols = 5
    card_w, card_h = 260, 316
    img_sz = 236
    pad_x, pad_y = 20, 20
    header_h = 54
    top_title_h = 92
    pack_blocks = [
        ("AKIŞ  ·  Bölüm 01–10  (Temel Akış & Hazırlık Hamlesi)", "#223F3D", levels[0:10]),
        ("ESARET  ·  Bölüm 11–20  (Sabit Gövde & Tutsak Anahtar)", "#9E462C", levels[10:20]),
        ("USTALIK  ·  Bölüm 21–30  (İki Eksenli L-Kayma & Birleşik Derinlik)", "#8B6A2B", levels[20:30]),
    ]

    W = pad_x + cols * (card_w + pad_x)
    H = top_title_h + len(pack_blocks) * (header_h + 2 * (card_h + pad_y) + 18) + 28
    sheet = Image.new("RGB", (W, H), "#F1EDE5")
    draw = ImageDraw.Draw(sheet)

    f_title = load_font(34, bold=True)
    f_sub = load_font(18, bold=False)
    f_pack = load_font(22, bold=True)
    f_card_t = load_font(17, bold=True)
    f_card_m = load_font(13, bold=False)

    draw.text((pad_x, 20), "GEÇME — 30 Bölümlük Görsel Katalog (Review 03)", fill="#1D2B2A", font=f_title)
    draw.text((pad_x, 60), "Gerçek Blender Cycles stüdyo render'ları · Her bölümün kendi Level.json (yaw, pitch) kamera açısından", fill="#5E6866", font=f_sub)

    y = top_title_h
    for pack_title, accent, grp in pack_blocks:
        draw.rounded_rectangle([pad_x, y, W - pad_x, y + 40], radius=10, fill=accent)
        draw.text((pad_x + 16, y + 8), pack_title, fill="#FAF8F4", font=f_pack)
        y += header_h

        for idx, lv in enumerate(grp):
            r = idx // cols
            c = idx % cols
            cx = pad_x + c * (card_w + pad_x)
            cy = y + r * (card_h + pad_y)
            draw.rounded_rectangle([cx, cy, cx + card_w, cy + card_h], radius=14, fill="#FAF8F3", outline="#DED8CC", width=2)

            src = RENDER_DIR / f"L{lv['order']:02d}_{lv['id']}.png"
            im = Image.open(src).convert("RGB").resize((img_sz, img_sz), Image.Resampling.LANCZOS)
            sheet.paste(im, (cx + (card_w - img_sz) // 2, cy + 10))

            m = post_by_id[lv["id"]]
            t_line = f"#{lv['order']:02d}  {lv['title']}"
            draw.text((cx + 12, cy + 252), t_line, fill="#1D2B2A", font=f_card_t)
            badges = f"Min {m['min_total_moves']} · Prep {m['min_prep_moves']} · Post {m['post_first_exit_min_prep_all']}"
            if m["mandatory_axis_switches"] > 0:
                badges += f" · Ax {m['mandatory_axis_switches']}"
            draw.text((cx + 12, cy + 276), badges, fill="#586361", font=f_card_m)
            ang = f"yaw {lv['yaw']}° / pitch {lv['pitch']}° · T2:{'Y' if m['tier2_exact_mandatory'] else 'N'} T3:{'Y' if m['tier3_exact_dead_ends'] else 'cap'}"
            draw.text((cx + 12, cy + 294), ang, fill="#888D89", font=f_card_m)

        y += 2 * (card_h + pad_y) + 18

    sheet_path = OUT_DIR / "catalog_30_sheet.png"
    sheet.save(sheet_path, format="PNG", optimize=True)
    print(f"Saved 30-level master catalog sheet: {sheet_path} ({W}x{H})")

    # 3. Build Before vs After comparison sheet for 6 representative matured levels
    pairs = [
        (6, "sisli-tepe", "#06 Geçit (Akış)"),
        (10, "dar-kavsak", "#10 Uyum (Akış Finali)"),
        (15, "katman", "#15 Özgürlük (Esaret Rahatlama)"),
        (22, "dirsek", "#22 Dirsek (Ustalık)"),
        (26, "donemec", "#26 Dönemeç (Ustalık)"),
        (30, "basyapit", "#30 Başyapıt (Büyük Final)"),
    ]
    bw, bh = 250, 310
    W2 = 24 + 2 * (2 * bw + 44)
    H2 = 90 + 3 * (bh + 24) + 20
    cmp_img = Image.new("RGB", (W2, H2), "#F1EDE5")
    cdraw = ImageDraw.Draw(cmp_img)
    cdraw.text((24, 18), "GEÇME — Önce / Sonra Mekanik Olgunlaştırma Karşılaştırması", fill="#1D2B2A", font=f_title)
    cdraw.text((24, 58), "Sol: Review 03 Öncesi · Sağ: Olgunlaştırılmış Yeni Katalog", fill="#5E6866", font=f_sub)

    for idx, (ord_n, lid, label) in enumerate(pairs):
        col = idx % 2
        row = idx // 2
        bx = 24 + col * (2 * bw + 44)
        by = 90 + row * (bh + 24)
        cdraw.rounded_rectangle([bx, by, bx + 2 * bw + 20, by + bh], radius=14, fill="#FAF8F3", outline="#DED8CC", width=2)
        cdraw.text((bx + 14, by + 10), label, fill="#1D2B2A", font=f_card_t)

        im_b = Image.open(RENDER_DIR / f"before_{lid}.png").convert("RGB").resize((224, 224), Image.Resampling.LANCZOS)
        im_a = Image.open(RENDER_DIR / f"L{ord_n:02d}_{lid}.png").convert("RGB").resize((224, 224), Image.Resampling.LANCZOS)
        cmp_img.paste(im_b, (bx + 14, by + 38))
        cmp_img.paste(im_a, (bx + bw + 18, by + 38))

        mb = pre_by_id[lid]
        ma = post_by_id[lid]
        cdraw.text((bx + 14, by + 268), f"Önce: Min {mb['min_total_moves']} · Prep {mb['min_prep_moves']} · Post {mb['post_first_exit_min_prep_all']}", fill="#8A4B3C", font=f_card_m)
        cdraw.text((bx + bw + 18, by + 268), f"Sonra: Min {ma['min_total_moves']} · Prep {ma['min_prep_moves']} · Post {ma['post_first_exit_min_prep_all']} · Ax {ma['mandatory_axis_switches']}", fill="#22574A", font=f_card_m)

    cmp_path = OUT_DIR / "before_after_matured.png"
    cmp_img.save(cmp_path, format="PNG", optimize=True)
    print(f"Saved Before/After sheet: {cmp_path} ({W2}x{H2})")


if __name__ == "__main__":
    main()
