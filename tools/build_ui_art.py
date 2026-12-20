"""
Builds the Version 2 UI art pack for The Lost Heritage (design.pdf layout spec):
  - Art/Backgrounds/bg_menu.jpg   : night Sarawak museum exterior (title-screen art, UI text removed)
  - Art/UI/crest.png              : golden crest (Pua Kumbu square, museum house, Terabai shield)
  - Art/UI/Icons/*.png            : white single-colour UI icons (tinted in Unity)
  - Fonts/Cinzel-Bold.ttf         : Cinzel Bold display font (SIL OFL) + licence
"""
import math
import os
import shutil

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont
from scipy.ndimage import gaussian_filter

ROOT = r"f:\PROJECT GAME"
RES = os.path.join(ROOT, "TheLostHeritage", "Assets", "_Project", "Resources")
ART = os.path.join(RES, "Art")
ICONS = os.path.join(ART, "UI", "Icons")
os.makedirs(ICONS, exist_ok=True)

DESIGN_TITLE = os.path.join(ROOT, "raw_art", "design_pdf", "p1_img1_1280x720.png")
FONT_SRC = os.path.join(ROOT, "raw_art", "fonts")


# ----------------------------------------------------------------------------- fonts
def install_fonts():
    shutil.copy(os.path.join(FONT_SRC, "Cinzel-Bold.ttf"), os.path.join(RES, "Fonts", "Cinzel-Bold.ttf"))
    lic_dir = os.path.join(ROOT, "TheLostHeritage", "Assets", "_Project", "Licenses")
    os.makedirs(lic_dir, exist_ok=True)
    shutil.copy(os.path.join(FONT_SRC, "OFL_cinzel.txt"), os.path.join(lic_dir, "OFL_cinzel.txt"))
    print("Installed Cinzel-Bold.ttf + OFL licence")


# ----------------------------------------------------------------------------- menu background
def build_menu_background():
    im = Image.open(DESIGN_TITLE).convert("RGB")
    arr = np.asarray(im, dtype=np.float32)
    h, w, _ = arr.shape
    mask = np.zeros((h, w), dtype=np.float32)
    # UI rectangles baked into the 1280x720 capture (crest, title, tagline, buttons, pills, hints, mute)
    for x0, y0, x1, y1 in [
        (60, 124, 224, 200), (46, 204, 376, 352), (46, 358, 496, 444),
        (48, 458, 394, 530), (48, 535, 412, 585), (48, 654, 534, 690), (1206, 10, 1270, 72),
    ]:
        mask[y0:y1, x0:x1] = 1.0
    keep = 1.0 - mask
    filled = np.empty_like(arr)
    for c in range(3):
        num = gaussian_filter(arr[:, :, c] * keep, sigma=26)
        den = gaussian_filter(keep, sigma=26) + 1e-4
        filled[:, :, c] = num / den
    rng = np.random.default_rng(7)
    filled += rng.normal(0, 2.4, filled.shape)
    soft = gaussian_filter(mask, sigma=4)[..., None]
    out = arr * (1 - soft) + filled * soft
    img = Image.fromarray(np.clip(out, 0, 255).astype(np.uint8))
    img = img.resize((1920, 1080), Image.Resampling.LANCZOS)
    img = img.filter(ImageFilter.UnsharpMask(radius=1.6, percent=60, threshold=2))
    img.save(os.path.join(ART, "Backgrounds", "bg_menu.jpg"), "JPEG", quality=93, optimize=True)
    print("Built bg_menu.jpg (1920x1080) from design title art")


# ----------------------------------------------------------------------------- helpers
S = 4  # supersampling


def canvas(size):
    return Image.new("RGBA", (size * S, size * S), (0, 0, 0, 0))


def finish(img, name, size):
    img = img.resize((size, size), Image.Resampling.LANCZOS)
    img.save(os.path.join(ICONS, name + ".png"), "PNG", optimize=True)


def arc_poly(cx, cy, r, a0, a1, steps=64):
    return [(cx + r * math.cos(math.radians(a0 + (a1 - a0) * i / steps)),
             cy + r * math.sin(math.radians(a0 + (a1 - a0) * i / steps))) for i in range(steps + 1)]


WHITE = (255, 255, 255, 255)
CLEAR = (0, 0, 0, 0)


def build_icons():
    N = 128
    u = N * S / 128.0  # unit scale
    lw = int(9 * u)
    font_path = os.path.join(RES, "Fonts", "PlusJakartaSans-SemiBold.ttf")

    def new():
        img = canvas(N)
        return img, ImageDraw.Draw(img)

    # play
    img, d = new()
    d.polygon([(38 * u, 24 * u), (106 * u, 64 * u), (38 * u, 104 * u)], fill=WHITE)
    finish(img, "play", N)

    # refresh / continue
    img, d = new()
    d.line(arc_poly(64 * u, 64 * u, 38 * u, -60, 230), fill=WHITE, width=lw, joint="curve")
    ax, ay = 64 * u + 38 * u * math.cos(math.radians(-60)), 64 * u + 38 * u * math.sin(math.radians(-60))
    d.polygon([(ax - 18 * u, ay - 14 * u), (ax + 14 * u, ay - 8 * u), (ax - 2 * u, ay + 22 * u)], fill=WHITE)
    finish(img, "refresh", N)

    # help (circle + ?)
    img, d = new()
    d.ellipse([14 * u, 14 * u, 114 * u, 114 * u], outline=WHITE, width=lw)
    f = ImageFont.truetype(font_path, int(70 * u))
    bb = d.textbbox((0, 0), "?", font=f)
    d.text((64 * u - (bb[0] + bb[2]) / 2, 64 * u - (bb[1] + bb[3]) / 2), "?", font=f, fill=WHITE)
    finish(img, "help", N)

    # gear
    img, d = new()
    pts = []
    for i in range(16):
        a = math.radians(i * 22.5)
        r = 52 * u if i % 2 == 0 else 40 * u
        for da in (-7, 7):
            pts.append((64 * u + r * math.cos(a + math.radians(da)), 64 * u + r * math.sin(a + math.radians(da))))
    d.polygon(pts, fill=WHITE)
    d.ellipse([46 * u, 46 * u, 82 * u, 82 * u], fill=CLEAR)
    finish(img, "gear", N)

    # book (open book)
    img, d = new()
    d.polygon([(64 * u, 34 * u), (18 * u, 26 * u), (18 * u, 98 * u), (64 * u, 106 * u)], outline=WHITE, width=lw)
    d.polygon([(64 * u, 34 * u), (110 * u, 26 * u), (110 * u, 98 * u), (64 * u, 106 * u)], outline=WHITE, width=lw)
    d.line([(64 * u, 34 * u), (64 * u, 106 * u)], fill=WHITE, width=lw)
    finish(img, "book", N)

    # speaker + speaker_off
    for name, off in (("speaker", False), ("speaker_off", True)):
        img, d = new()
        d.polygon([(14 * u, 48 * u), (38 * u, 48 * u), (66 * u, 22 * u), (66 * u, 106 * u), (38 * u, 80 * u), (14 * u, 80 * u)], fill=WHITE)
        if off:
            d.line([(82 * u, 46 * u), (114 * u, 82 * u)], fill=WHITE, width=lw)
            d.line([(114 * u, 46 * u), (82 * u, 82 * u)], fill=WHITE, width=lw)
        else:
            d.line(arc_poly(66 * u, 64 * u, 22 * u, -50, 50), fill=WHITE, width=lw, joint="curve")
            d.line(arc_poly(66 * u, 64 * u, 42 * u, -50, 50), fill=WHITE, width=lw, joint="curve")
        finish(img, name, N)

    # pause
    img, d = new()
    d.rounded_rectangle([34 * u, 24 * u, 54 * u, 104 * u], radius=6 * u, fill=WHITE)
    d.rounded_rectangle([74 * u, 24 * u, 94 * u, 104 * u], radius=6 * u, fill=WHITE)
    finish(img, "pause", N)

    # hand (tap / interact)
    img, d = new()
    for i, (x, top) in enumerate([(34, 34), (52, 20), (70, 22), (88, 34)]):
        d.rounded_rectangle([x * u, top * u, (x + 15) * u, 80 * u], radius=7.5 * u, outline=WHITE, width=int(7 * u))
    d.rounded_rectangle([30 * u, 60 * u, 106 * u, 114 * u], radius=22 * u, outline=WHITE, width=int(7 * u))
    d.line([(30 * u, 74 * u), (14 * u, 58 * u)], fill=WHITE, width=int(10 * u))
    finish(img, "hand", N)

    # clock
    img, d = new()
    d.ellipse([16 * u, 16 * u, 112 * u, 112 * u], outline=WHITE, width=lw)
    d.line([(64 * u, 64 * u), (64 * u, 36 * u)], fill=WHITE, width=lw)
    d.line([(64 * u, 64 * u), (84 * u, 76 * u)], fill=WHITE, width=lw)
    finish(img, "clock", N)

    # close
    img, d = new()
    d.line([(34 * u, 34 * u), (94 * u, 94 * u)], fill=WHITE, width=int(12 * u))
    d.line([(94 * u, 34 * u), (34 * u, 94 * u)], fill=WHITE, width=int(12 * u))
    finish(img, "close", N)

    # arrows
    for name, sgn in (("arrow_right", 1), ("arrow_left", -1)):
        img, d = new()
        x0, x1 = (26, 98) if sgn > 0 else (102, 30)
        d.line([(x0 * u, 64 * u), (x1 * u, 64 * u)], fill=WHITE, width=int(11 * u))
        hx = x1 * u
        d.line([(hx - sgn * 32 * u, 32 * u), (hx + sgn * 2 * u, 64 * u), (hx - sgn * 32 * u, 96 * u)], fill=WHITE, width=int(11 * u), joint="curve")
        finish(img, name, N)

    # check
    img, d = new()
    d.line([(22 * u, 66 * u), (52 * u, 94 * u), (106 * u, 34 * u)], fill=WHITE, width=int(14 * u), joint="curve")
    finish(img, "check", N)

    # home
    img, d = new()
    d.line([(14 * u, 62 * u), (64 * u, 18 * u), (114 * u, 62 * u)], fill=WHITE, width=lw, joint="curve")
    d.rectangle([30 * u, 56 * u, 98 * u, 108 * u], outline=WHITE, width=lw)
    d.rectangle([54 * u, 76 * u, 74 * u, 108 * u], fill=WHITE)
    finish(img, "home", N)

    # grid (slide puzzle)
    img, d = new()
    for r in range(3):
        for c in range(3):
            if r == 2 and c == 2:
                continue
            x, y = 18 + c * 32, 18 + r * 32
            d.rounded_rectangle([x * u, y * u, (x + 27) * u, (y + 27) * u], radius=4 * u, fill=WHITE)
    finish(img, "grid", N)

    # shield (terabai)
    img, d = new()
    shield = [(64, 8), (98, 30), (98, 98), (64, 120), (30, 98), (30, 30)]
    d.polygon([(x * u, y * u) for x, y in shield], outline=WHITE, width=lw)
    d.polygon([(64 * u, 40 * u), (80 * u, 64 * u), (64 * u, 88 * u), (48 * u, 64 * u)], fill=WHITE)
    finish(img, "shield", N)

    # octagon sockets
    oct_pts = [(64 + 52 * math.cos(math.radians(22.5 + 45 * i)), 64 + 52 * math.sin(math.radians(22.5 + 45 * i))) for i in range(8)]
    img, d = new()
    d.polygon([(x * u, y * u) for x, y in oct_pts], outline=WHITE, width=lw)
    d.polygon([(64 * u, 42 * u), (86 * u, 64 * u), (64 * u, 86 * u), (42 * u, 64 * u)], outline=WHITE, width=int(6 * u))
    finish(img, "socket", N)
    img, d = new()
    d.polygon([(x * u, y * u) for x, y in oct_pts], fill=WHITE)
    d.polygon([(64 * u, 40 * u), (88 * u, 64 * u), (64 * u, 88 * u), (40 * u, 64 * u)], fill=CLEAR)
    d.polygon([(64 * u, 54 * u), (74 * u, 64 * u), (64 * u, 74 * u), (54 * u, 64 * u)], fill=WHITE)
    finish(img, "socket_lit", N)

    # medal / badge coin
    img, d = new()
    d.polygon([(44 * u, 6 * u), (60 * u, 6 * u), (66 * u, 44 * u), (52 * u, 46 * u)], fill=WHITE)
    d.polygon([(84 * u, 6 * u), (68 * u, 6 * u), (62 * u, 44 * u), (76 * u, 46 * u)], fill=WHITE)
    d.ellipse([22 * u, 38 * u, 106 * u, 122 * u], fill=WHITE)
    d.ellipse([34 * u, 50 * u, 94 * u, 110 * u], fill=CLEAR)
    star = []
    for i in range(10):
        a = math.radians(-90 + i * 36)
        r = 24 * u if i % 2 == 0 else 10 * u
        star.append((64 * u + r * math.cos(a), 80 * u + r * math.sin(a)))
    d.polygon(star, fill=WHITE)
    finish(img, "medal", N)

    # trophy
    img, d = new()
    d.polygon([(30 * u, 18 * u), (98 * u, 18 * u), (92 * u, 56 * u), (64 * u, 78 * u), (36 * u, 56 * u)], fill=WHITE)
    d.line(arc_poly(30 * u, 38 * u, 16 * u, 90, 270), fill=WHITE, width=int(7 * u))
    d.line(arc_poly(98 * u, 38 * u, 16 * u, -90, 90), fill=WHITE, width=int(7 * u))
    d.rectangle([58 * u, 76 * u, 70 * u, 98 * u], fill=WHITE)
    d.rounded_rectangle([38 * u, 98 * u, 90 * u, 112 * u], radius=4 * u, fill=WHITE)
    finish(img, "trophy", N)

    # lock
    img, d = new()
    d.line(arc_poly(64 * u, 54 * u, 22 * u, 180, 360), fill=WHITE, width=lw)
    d.line([(42 * u, 54 * u), (42 * u, 62 * u)], fill=WHITE, width=lw)
    d.line([(86 * u, 54 * u), (86 * u, 62 * u)], fill=WHITE, width=lw)
    d.rounded_rectangle([28 * u, 60 * u, 100 * u, 112 * u], radius=10 * u, fill=WHITE)
    d.ellipse([58 * u, 76 * u, 70 * u, 88 * u], fill=CLEAR)
    finish(img, "lock", N)

    # lightbulb (did you know)
    img, d = new()
    d.ellipse([30 * u, 10 * u, 98 * u, 78 * u], fill=WHITE)
    d.rectangle([48 * u, 70 * u, 80 * u, 92 * u], fill=WHITE)
    d.rounded_rectangle([46 * u, 96 * u, 82 * u, 106 * u], radius=4 * u, fill=WHITE)
    d.rounded_rectangle([52 * u, 110 * u, 76 * u, 120 * u], radius=4 * u, fill=WHITE)
    finish(img, "bulb", N)
    print("Built", len(os.listdir(ICONS)), "UI icons")


def build_crest():
    W, H = 456 * 2, 200 * 2
    img = Image.new("RGBA", (W, H), CLEAR)
    d = ImageDraw.Draw(img)
    red, red_dk, gold, gold_lt, cream = (156, 36, 29, 255), (110, 22, 18, 255), (226, 168, 66, 255), (247, 210, 120, 255), (245, 228, 196, 255)
    # 1) Pua Kumbu woven square
    d.rounded_rectangle([20, 70, 220, 300], radius=22, fill=red, outline=gold, width=12)
    for cy in (130, 185, 240):
        d.polygon([(120, cy - 34), (176, cy), (120, cy + 34), (64, cy)], outline=cream, width=9)
    # 2) museum house
    d.polygon([(456, 20), (650, 140), (262, 140)], fill=CLEAR, outline=gold_lt, width=16)
    d.line([(262, 140), (650, 140)], fill=gold_lt, width=16)
    d.rectangle([292, 140, 620, 330], outline=gold_lt, width=16)
    d.ellipse([440, 6, 472, 38], fill=gold_lt)
    d.rounded_rectangle([408, 214, 504, 330], radius=18, fill=gold)
    d.rectangle([324, 188, 372, 236], fill=gold)
    d.rectangle([540, 188, 588, 236], fill=gold)
    # 3) Terabai shield hexagon
    shield = [(812, 60), (880, 110), (880, 270), (812, 320), (744, 270), (744, 110)]
    d.polygon(shield, fill=red, outline=gold, width=12)
    d.polygon([(812, 120), (850, 190), (812, 260), (774, 190)], fill=gold_lt)
    d.polygon([(812, 158), (830, 190), (812, 222), (794, 190)], fill=red_dk)
    img = img.resize((456, 200), Image.Resampling.LANCZOS)
    img.save(os.path.join(ART, "UI", "crest.png"), "PNG", optimize=True)
    print("Built crest.png")


def build_terabai_card():
    """Creates a square dark museum-spotlight showcase card around terabai.png (matching design.pdf p6/p7)."""
    src = os.path.join(ART, "Objects", "terabai.png")
    if not os.path.exists(src):
        print("Skipping terabai_card (terabai.png missing)")
        return
    S = 768
    yy, xx = np.mgrid[0:S, 0:S].astype(np.float32)
    nx = (xx - S * 0.5) / (S * 0.5)
    ny = yy / float(S)

    # Dark Belian backdrop (#120B07) with warm volumetric top-down spotlight cone and soft floor glow
    cone_width = 0.22 + 0.62 * ny
    cone = np.clip(1.0 - (np.abs(nx) / cone_width) ** 2.2, 0.0, 1.0) * np.clip(1.08 - 0.52 * ny, 0.0, 1.0)
    radial = np.exp(-((nx * 1.15) ** 2 + ((ny - 0.50) * 1.45) ** 2) * 2.1)
    floor_pool = np.exp(-((nx * 1.1) ** 2 + ((ny - 0.90) * 4.5) ** 2) * 3.0) * 0.45
    light = np.clip(cone * 0.72 + radial * 0.65 + floor_pool, 0.0, 1.0)

    r = np.clip(12.0 + light * 175.0, 0, 255)
    g = np.clip(7.0 + light * 118.0, 0, 255)
    b = np.clip(5.0 + light * 52.0, 0, 255)
    bg = Image.fromarray(np.stack([r, g, b], axis=-1).astype(np.uint8), "RGB").convert("RGBA")

    # Drop shadow + crisp shield
    shield = Image.open(src).convert("RGBA")
    bbox = shield.getbbox()
    if bbox:
        shield = shield.crop(bbox)
    target_h = int(S * 0.84)
    target_w = int(shield.width * (target_h / float(shield.height)))
    shield = shield.resize((target_w, target_h), Image.Resampling.LANCZOS)

    # Soft dark contact shadow behind shield
    shadow_alpha = shield.split()[3].filter(ImageFilter.GaussianBlur(18))
    shadow = Image.new("RGBA", shield.size, (8, 4, 2, 0))
    shadow.putalpha(shadow_alpha.point(lambda p: int(p * 0.75)))

    px = (S - target_w) // 2
    py = (S - target_h) // 2 + 8
    bg.alpha_composite(shadow, (px, py + 14))
    bg.alpha_composite(shield, (px, py))

    out_path = os.path.join(ART, "Puzzles", "terabai_card.png")
    bg.convert("RGB").save(out_path, "PNG", optimize=True)
    print("Built dark-spotlight terabai_card.png")


if __name__ == "__main__":
    install_fonts()
    build_menu_background()
    build_crest()
    build_icons()
    build_terabai_card()
