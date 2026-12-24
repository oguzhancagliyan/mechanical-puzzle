#!/usr/bin/env python3
"""Compose 1290x2796 (iPhone 6.7" / Google Play) museum-grade store screenshots
from Unity 8x-MSAA 3D hero renders + Moonclasp backdrops + Astra's EN/TR copy.
"""
import json
import os
from PIL import Image, ImageDraw, ImageFilter, ImageFont

W, H = 1290, 2796
REPO = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
COPY_PATH = os.path.join(REPO, "docs/store/store_copy.json")
RENDERS_DIR = os.path.join(REPO, "docs/store/renders")
BACKDROPS_DIR = os.path.join(REPO, "Game/Assets/MoonKey/Backdrops")
OUT_ROOT = os.path.join(REPO, "docs/store/screenshots")

FONT_SERIF = os.path.join(REPO, "Game/Assets/MoonKey/CormorantGaramond-SemiBold.ttf")
FONT_BOLD = os.path.join(REPO, "Game/Assets/Resources/Type/Barlow-SemiBold.ttf")
FONT_REG = os.path.join(REPO, "Game/Assets/Resources/Type/Barlow-Regular.ttf")

GOLD = (255, 214, 115)
WHITE = (255, 249, 244)
LILAC = (204, 198, 235)
DEEP = (14, 11, 36)


def make_gradient_overlay(w: int, h: int) -> Image.Image:
    grad = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    px = grad.load()
    for y in range(h):
        t = y / h
        if t < 0.34:
            a = int(235 * (1.0 - (t / 0.34) ** 1.4))
        elif t > 0.78:
            a = int(225 * (((t - 0.78) / 0.22) ** 1.25))
        else:
            a = 32
        for x in range(w):
            px[x, y] = (14, 10, 34, a)
    return grad


def draw_star(draw: ImageDraw.ImageDraw, cx: int, cy: int, r: int, color):
    pts = []
    for i in range(8):
        ang = i * 45
        rad = r if i % 2 == 0 else max(2, int(r * 0.26))
        import math
        pts.append((cx + rad * math.cos(math.radians(ang)), cy + rad * math.sin(math.radians(ang))))
    draw.polygon(pts, fill=color)


def compose_slide(lang: str, idx: int, slide: dict, grad_overlay: Image.Image) -> Image.Image:
    bg_path = os.path.join(BACKDROPS_DIR, f"{slide['backdrop']}.png")
    bg = Image.open(bg_path).convert("RGB").resize((W, H), Image.Resampling.LANCZOS)
    canvas = bg.convert("RGBA")
    canvas.alpha_composite(grad_overlay)

    draw = ImageDraw.Draw(canvas)

    # Subtle framing astrolabe halo behind the 3D hero lock
    cx, cy = W // 2, int(H * 0.57)
    for radius, alpha, width in ((545, 55, 3), (495, 35, 2)):
        draw.ellipse([cx - radius, cy - radius, cx + radius, cy + radius],
                     outline=(255, 214, 115, alpha), width=width)

    # Soft golden ambient glow behind lock
    glow = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    gd = ImageDraw.Draw(glow)
    gd.ellipse([cx - 420, cy - 420, cx + 420, cy + 420], fill=(255, 198, 102, 42))
    glow = glow.filter(ImageFilter.GaussianBlur(radius=95))
    canvas.alpha_composite(glow)

    # Place crisp 8x-MSAA 3D lock render with gentle drop shadow
    hero_path = os.path.join(RENDERS_DIR, f"{slide['slug']}.png")
    hero = Image.open(hero_path).convert("RGBA")
    target_sz = 1140
    hero = hero.resize((target_sz, target_sz), Image.Resampling.LANCZOS)
    hx = (W - target_sz) // 2
    hy = cy - target_sz // 2

    shadow = Image.new("RGBA", hero.size, (8, 5, 22, 0))
    shadow.putalpha(hero.split()[3].point(lambda a: int(a * 0.45)))
    shadow = shadow.filter(ImageFilter.GaussianBlur(radius=28))
    canvas.alpha_composite(shadow, (hx, hy + 34))
    canvas.alpha_composite(hero, (hx, hy))

    # Top brand header + marketing headline
    draw = ImageDraw.Draw(canvas)
    f_kicker = ImageFont.truetype(FONT_BOLD, 42)
    f_head = ImageFont.truetype(FONT_SERIF, 114 if len(slide["headline"]) <= 20 else 98)
    f_sub = ImageFont.truetype(FONT_REG, 44)
    f_brand = ImageFont.truetype(FONT_BOLD, 38)

    kicker = slide["kicker"].upper()
    kb = draw.textbbox((0, 0), kicker, font=f_kicker)
    kw = kb[2] - kb[0]
    ky = 190
    draw.text(((W - kw) // 2, ky), kicker, font=f_kicker, fill=GOLD)
    draw_star(draw, (W - kw) // 2 - 42, ky + 24, 15, GOLD)
    draw_star(draw, (W + kw) // 2 + 42, ky + 24, 15, GOLD)

    # Wrap headline neatly onto 1-2 lines
    words = slide["headline"].split()
    lines = []
    cur = ""
    for w_tok in words:
        cand = (cur + " " + w_tok).strip()
        if draw.textbbox((0, 0), cand, font=f_head)[2] <= W - 140:
            cur = cand
        else:
            if cur:
                lines.append(cur)
            cur = w_tok
    if cur:
        lines.append(cur)

    hy_txt = 285
    for line in lines:
        lb = draw.textbbox((0, 0), line, font=f_head)
        lw = lb[2] - lb[0]
        draw.text(((W - lw) // 2, hy_txt + 4), line, font=f_head, fill=(10, 7, 26, 180))
        draw.text(((W - lw) // 2, hy_txt), line, font=f_head, fill=WHITE)
        hy_txt += 126

    # Bottom brand strip ("MOONCLASP · 100 HANDCRAFTED 3D LOCKS")
    footer = "M O O N C L A S P"
    fb = draw.textbbox((0, 0), footer, font=f_brand)
    fw = fb[2] - fb[0]
    fy = H - 250
    draw.line([(160, fy + 20), ((W - fw) // 2 - 36, fy + 20)], fill=(255, 214, 115, 110), width=2)
    draw.line([((W + fw) // 2 + 36, fy + 20), (W - 160, fy + 20)], fill=(255, 214, 115, 110), width=2)
    draw.text(((W - fw) // 2, fy), footer, font=f_brand, fill=GOLD)

    sub_txt = (
        "100 Handcrafted 3D Mechanical Locks  ·  120Hz Tactile Play"
        if lang == "en"
        else "100 Özgün 3B Mekanik Kilit  ·  120Hz Dokunsal Deneyim"
    )
    sb = draw.textbbox((0, 0), sub_txt, font=f_sub)
    sw = sb[2] - sb[0]
    draw.text(((W - sw) // 2, fy + 68), sub_txt, font=f_sub, fill=LILAC)

    out_dir = os.path.join(OUT_ROOT, lang)
    os.makedirs(out_dir, exist_ok=True)
    out_path = os.path.join(out_dir, f"{idx + 1:02d}_{slide['slug']}.png")
    canvas.convert("RGB").save(out_path, format="PNG")
    return canvas.convert("RGB")


def main():
    copy = json.load(open(COPY_PATH, "r", encoding="utf-8"))
    grad = make_gradient_overlay(W, H)
    for lang in ("en", "tr"):
        thumbs = []
        for idx, slide in enumerate(copy[lang]["slides"]):
            img = compose_slide(lang, idx, slide, grad)
            thumbs.append(img.resize((322, 699), Image.Resampling.LANCZOS))
        sheet = Image.new("RGB", (322 * 5 + 24 * 6, 699 + 48), (12, 10, 26))
        for i, th in enumerate(thumbs):
            sheet.paste(th, (24 + i * (322 + 24), 24))
        sheet.save(os.path.join(OUT_ROOT, f"contact_sheet_{lang}.png"), format="PNG")
        print(f"Generated 5 store screenshots + contact sheet for [{lang}]")


if __name__ == "__main__":
    main()
