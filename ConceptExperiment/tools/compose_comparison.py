"""Compose same-condition iPhone 18 Pro Alpha vs Concept gameplay comparison sheet."""
import os
from PIL import Image, ImageDraw, ImageFont

FONT_SEMI = "ConceptExperiment/Game/Assets/Resources/Type/Barlow-SemiBold.ttf"
FONT_REG = "ConceptExperiment/Game/Assets/Resources/Type/Barlow-Regular.ttf"


def compose():
    cols = [
        (
            "MEVCUT ALPHA (iPhone 18 Pro)",
            "L30 & L11 · Ortografik · Renkli Bloklar",
            "docs/alpha-feedback/ui-screenshots/iphone18pro/09_l30_wood_anchor_tr.png",
            "docs/alpha-feedback/ui-screenshots/iphone18pro/06_l11_stone_anchor_tutorial_tr.png",
        ),
        (
            "KONSEPT I · SAATÇİ KİLİDİ",
            "Pirinç & Çelik · Rnd %3 · Grd %70 (3.3x)",
            "ConceptExperiment/docs/screenshots/a1_01_hero.png",
            "ConceptExperiment/docs/screenshots/a1_03_mid_discovery.png",
        ),
        (
            "KONSEPT II · CEVİZ SANDIK",
            "Ceviz & Pirinç · Rnd %0 · Grd %41 (6.4x)",
            "ConceptExperiment/docs/screenshots/a2_01_hero.png",
            "ConceptExperiment/docs/screenshots/a2_03_mid_discovery.png",
        ),
        (
            "KONSEPT III · TRAVERTEN MÜHÜR",
            "Taş & Seramik · Rnd %7 · Grd %60 (3.9x)",
            "ConceptExperiment/docs/screenshots/a3_01_hero.png",
            "ConceptExperiment/docs/screenshots/a3_03_mid_discovery.png",
        ),
    ]

    tile_w = 420
    tile_h = int(tile_w * (2622 / 1206))
    pad = 24
    hdr_h = 84
    row_lbl_h = 34

    total_w = pad + len(cols) * (tile_w + pad)
    total_h = hdr_h + row_lbl_h + tile_h + pad + row_lbl_h + tile_h + pad

    canvas = Image.new("RGB", (total_w, total_h), (18, 20, 24))
    draw = ImageDraw.Draw(canvas)
    f_title = ImageFont.truetype(FONT_SEMI, 22)
    f_sub = ImageFont.truetype(FONT_REG, 16)
    f_row = ImageFont.truetype(FONT_SEMI, 15)

    y_row1 = hdr_h + row_lbl_h
    y_row2 = y_row1 + tile_h + pad + row_lbl_h

    draw.text((pad, hdr_h + 6), "BASLANGIC / HERO GORUNUMU (AYNI CIHAZ: iPhone 18 Pro Simulator)", fill=(180, 186, 198), font=f_row)
    draw.text((pad, y_row1 + tile_h + pad + 6), "OYNANIS / KESIF ANI (ARA KONUM & PARCA ETKILESIMI)", fill=(180, 186, 198), font=f_row)

    for i, (title, sub, p1, p2) in enumerate(cols):
        x = pad + i * (tile_w + pad)
        accent = (212, 174, 96) if i > 0 else (160, 166, 176)
        draw.text((x, 18), title, fill=accent, font=f_title)
        draw.text((x, 48), sub, fill=(150, 156, 166), font=f_sub)

        for img_path, y in ((p1, y_row1), (p2, y_row2)):
            im = Image.open(img_path).convert("RGB").resize((tile_w, tile_h), Image.Resampling.LANCZOS)
            canvas.paste(im, (x, y))
            draw.rectangle([x, y, x + tile_w - 1, y + tile_h - 1], outline=(58, 64, 74), width=2)

    out_path = "ConceptExperiment/docs/alpha_vs_concept_comparison.png"
    canvas.save(out_path, optimize=True)
    print(f"Saved comparison sheet {out_path} ({total_w}x{total_h})")


if __name__ == "__main__":
    compose()
