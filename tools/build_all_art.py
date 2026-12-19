"""
Generates and post-processes all 32 missing art assets for The Lost Heritage
into f:\PROJECT GAME\TheLostHeritage\Assets\_Project\Resources\Art\
matching every exact filename and dimension in Resources\FILE_NAMES.txt.
"""
import math
import os
from collections import deque
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageEnhance, ImageChops
from scipy.ndimage import gaussian_filter

BRAIN = r"C:\Users\tigar\.gemini\antigravity\brain\73163c7e-dd4c-4267-b765-58106e30d6f2"
ART = r"f:\PROJECT GAME\TheLostHeritage\Assets\_Project\Resources\Art"

BG_DIR = os.path.join(ART, "Backgrounds")
CHAR_DIR = os.path.join(ART, "Characters")
OBJ_DIR = os.path.join(ART, "Objects")
PUZ_DIR = os.path.join(ART, "Puzzles")
UI_DIR = os.path.join(ART, "UI")

for d in (BG_DIR, CHAR_DIR, OBJ_DIR, PUZ_DIR, UI_DIR):
    os.makedirs(d, exist_ok=True)


def hex_rgba(h, a=255):
    h = h.lstrip("#")
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a)


def cover_resize(img, target_w, target_h, anchor_y=0.5):
    iw, ih = img.size
    scale = max(target_w / iw, target_h / ih)
    nw, nh = int(round(iw * scale)), int(round(ih * scale))
    resized = img.resize((nw, nh), Image.Resampling.LANCZOS)
    x0 = (nw - target_w) // 2
    y0 = int(round((nh - target_h) * anchor_y))
    return resized.crop((x0, y0, x0 + target_w, y0 + target_h))


def make_wide_room(src_left_path, src_right_path, out_path, mirror_right=True):
    """Stitches two 1960x1080 bays with an 80px smooth cosine blend into 3840x1080."""
    w_bay, h_bay, overlap = 1960, 1080, 80
    left_im = cover_resize(Image.open(src_left_path).convert("RGB"), w_bay, h_bay, 0.5)
    right_im = cover_resize(Image.open(src_right_path).convert("RGB"), w_bay, h_bay, 0.5)
    if mirror_right:
        right_im = right_im.transpose(Image.Transpose.FLIP_LEFT_RIGHT)

    a = np.asarray(left_im, dtype=np.float32)
    b = np.asarray(right_im, dtype=np.float32)

    out = np.zeros((h_bay, 3840, 3), dtype=np.float32)
    split = w_bay - overlap  # 1880
    out[:, :split, :] = a[:, :split, :]
    t = np.linspace(0.0, 1.0, overlap, dtype=np.float32)
    w = 0.5 - 0.5 * np.cos(np.pi * t)
    w = w[None, :, None]
    out[:, split:w_bay, :] = a[:, split:w_bay, :] * (1.0 - w) + b[:, :overlap, :] * w
    out[:, w_bay:, :] = b[:, overlap:, :]

    Image.fromarray(np.clip(out, 0, 255).astype(np.uint8)).save(out_path, "JPEG", quality=93, optimize=True)


def remove_magenta_bg(img_rgb, margin_ratio=0.05):
    """Flood-fills exterior #FF00FF chroma background and despills rim pixels cleanly."""
    arr = np.asarray(img_rgb.convert("RGB"), dtype=np.float32)
    h, w, _ = arr.shape
    r, g, b = arr[:, :, 0], arr[:, :, 1], arr[:, :, 2]

    # Magenta score: high R & B, low G
    magenta_excess = np.minimum(r, b) - g
    is_bg_seed = (magenta_excess > 60.0) & (r > 150.0) & (b > 140.0)

    # Flood fill from border pixels to avoid touching any interior warm highlights
    visited = np.zeros((h, w), dtype=bool)
    q = deque()
    for x in range(w):
        if is_bg_seed[0, x]:
            visited[0, x] = True
            q.append((0, x))
        if is_bg_seed[h - 1, x]:
            visited[h - 1, x] = True
            q.append((h - 1, x))
    for y in range(h):
        if is_bg_seed[y, 0]:
            visited[y, 0] = True
            q.append((y, 0))
        if is_bg_seed[y, w - 1]:
            visited[y, w - 1] = True
            q.append((y, w - 1))

    # Relaxed flood threshold for compressed JPEG magenta fringe around edges
    is_bg_conn = (magenta_excess > 28.0) & (r > 110.0) & (b > 105.0)
    while q:
        cy, cx = q.popleft()
        for ny, nx in ((cy - 1, cx), (cy + 1, cx), (cy, cx - 1), (cy, cx + 1)):
            if 0 <= ny < h and 0 <= nx < w and not visited[ny, nx] and is_bg_conn[ny, nx]:
                visited[ny, nx] = True
                q.append((ny, nx))

    # Also catch enclosed pure-magenta interior cutouts (e.g., medal ring & clasp holes)
    interior_magenta = (magenta_excess > 65.0) & (r > 165.0) & (b > 155.0) & (g < 95.0)
    for y_i, x_i in zip(*np.where(interior_magenta)):
        if not visited[y_i, x_i]:
            visited[y_i, x_i] = True
            q.append((int(y_i), int(x_i)))
    while q:
        cy, cx = q.popleft()
        for ny, nx in ((cy - 1, cx), (cy + 1, cx), (cy, cx - 1), (cy, cx + 1)):
            if 0 <= ny < h and 0 <= nx < w and not visited[ny, nx] and is_bg_conn[ny, nx]:
                visited[ny, nx] = True
                q.append((ny, nx))

    alpha = np.where(visited, 0.0, 255.0).astype(np.float32)
    # Soft feather 1px border & despill magenta fringe on foreground edge pixels
    alpha_blur = gaussian_filter(alpha, sigma=0.85)
    edge = (alpha > 0) & (alpha_blur < 245.0)
    # Any near-edge pixel still carrying strong magenta tint gets attenuated and despilled
    fringe_strength = np.clip((magenta_excess - 10.0) / 90.0, 0.0, 1.0)
    alpha = np.where(edge, alpha_blur * (1.0 - 0.65 * fringe_strength), alpha)

    # Despill magenta from semi-transparent edge pixels & near-boundary pixels
    near_edge = (alpha > 0) & (alpha_blur < 252.0)
    despill_mask = near_edge & (b > g) & (r > g)
    new_b = np.where(despill_mask, np.minimum(b, g * 0.85 + 8.0), b)
    new_r = np.where(despill_mask & (magenta_excess > 20.0), np.minimum(r, g * 1.15 + 22.0), r)

    rgba = np.dstack([
        np.clip(new_r, 0, 255),
        np.clip(g, 0, 255),
        np.clip(new_b, 0, 255),
        np.clip(alpha, 0, 255),
    ]).astype(np.uint8)
    im = Image.fromarray(rgba, "RGBA")

    # Tight crop to foreground bounding box with small padding
    bbox = im.getbbox()
    if bbox:
        im = im.crop(bbox)
    return im


def fit_center_rgba(im, out_w, out_h, pad=10):
    avail_w = out_w - pad * 2
    avail_h = out_h - pad * 2
    scale = min(avail_w / im.width, avail_h / im.height)
    nw = max(1, int(round(im.width * scale)))
    nh = max(1, int(round(im.height * scale)))
    rs = im.resize((nw, nh), Image.Resampling.LANCZOS)
    canvas = Image.new("RGBA", (out_w, out_h), (0, 0, 0, 0))
    canvas.paste(rs, ((out_w - nw) // 2, (out_h - nh) // 2), rs)
    return canvas


def process_nano_banana_assets():
    print("1. Processing Nano Banana hero artworks...")
    # Outro panels (1920x1080)
    for idx, fname in [
        (1, "outro_1_raw_1797687166345.jpg"),
        (2, "outro_2_raw_1797687166474.jpg"),
        (3, "outro_3_raw_1797687172695.jpg"),
    ]:
        im = cover_resize(Image.open(os.path.join(BRAIN, fname)).convert("RGB"), 1920, 1080, 0.35)
        im.save(os.path.join(BG_DIR, f"outro_{idx}.jpg"), "JPEG", quality=93, optimize=True)

    # 3 Wide room backgrounds (3840x1080)
    make_wide_room(
        os.path.join(BRAIN, "bg_entrance_raw_1797687275788.jpg"),
        os.path.join(BRAIN, "bg_entrance_raw_1797687275788.jpg"),
        os.path.join(BG_DIR, "bg_entrance.jpg"),
        mirror_right=True,
    )
    make_wide_room(
        os.path.join(BRAIN, "bg_textile_raw_1797687239191.jpg"),
        os.path.join(BRAIN, "bg_textile_raw_1797687239191.jpg"),
        os.path.join(BG_DIR, "bg_textile.jpg"),
        mirror_right=True,
    )
    make_wide_room(
        os.path.join(BRAIN, "bg_shield_raw_1797687324633.jpg"),
        os.path.join(BRAIN, "bg_shield_raw_1797687324633.jpg"),
        os.path.join(BG_DIR, "bg_shield.jpg"),
        mirror_right=True,
    )

    # Pua Kumbu 660x660 puzzle motif
    pua = cover_resize(Image.open(os.path.join(BRAIN, "pua_motif_raw_1797687319480.jpg")).convert("RGB"), 660, 660, 0.5)
    pua.save(os.path.join(PUZ_DIR, "pua_motif.png"), "PNG", optimize=True)

    # Secret Exit carved stone passage door (750x1020)
    door = cover_resize(Image.open(os.path.join(BRAIN, "passage_door_raw_1797687163867.jpg")).convert("RGB"), 750, 1020, 0.5)
    door.save(os.path.join(UI_DIR, "passage_door.png"), "PNG", optimize=True)

    # Emblems (256x256 RGBA transparent)
    for out_name, raw_name in [
        ("emblem_pua.png", "emblem_pua_raw_1797687165266.jpg"),
        ("emblem_terabai.png", "emblem_terabai_raw_1797687200900.jpg"),
    ]:
        cut = remove_magenta_bg(Image.open(os.path.join(BRAIN, raw_name)))
        fit_center_rgba(cut, 256, 256, pad=8).save(os.path.join(UI_DIR, out_name), "PNG", optimize=True)

    # Medals: Gold extracted, Silver & Bronze derived cleanly so all 3 match identically
    gold_cut = remove_magenta_bg(Image.open(os.path.join(BRAIN, "medal_gold_raw_1797687170517.jpg")))
    gold_im = fit_center_rgba(gold_cut, 300, 380, pad=10)
    gold_im.save(os.path.join(UI_DIR, "medal_gold.png"), "PNG", optimize=True)

    arr = np.asarray(gold_im, dtype=np.float32)
    r, g, b, a = arr[:, :, 0], arr[:, :, 1], arr[:, :, 2], arr[:, :, 3]
    # Ribbon mask: deep crimson red pixels in upper half (high R/G ratio)
    h_m, w_m = r.shape
    yy = np.arange(h_m)[:, None]
    is_ribbon = (yy < h_m * 0.45) & (r > g * 1.45) & (r > 55.0)
    lum = 0.299 * r + 0.587 * g + 0.114 * b

    # Silver medal: cool sterling silver on metal, deep burgundy ribbon
    sr = np.where(is_ribbon, r * 0.85, np.clip(lum * 1.02 + 12, 0, 255))
    sg = np.where(is_ribbon, g * 0.78, np.clip(lum * 1.05 + 14, 0, 255))
    sb = np.where(is_ribbon, b * 0.90, np.clip(lum * 1.12 + 18, 0, 255))
    silver_im = Image.fromarray(np.dstack([sr, sg, sb, a]).astype(np.uint8), "RGBA")
    silver_im.save(os.path.join(UI_DIR, "medal_silver.png"), "PNG", optimize=True)

    # Bronze medal: warm antique bronze on metal, russet brown ribbon
    br = np.where(is_ribbon, r * 0.68, np.clip(lum * 1.12 + 10, 0, 255))
    bg_c = np.where(is_ribbon, g * 0.95 + 14, np.clip(lum * 0.74 + 4, 0, 255))
    bb = np.where(is_ribbon, b * 0.85 + 8, np.clip(lum * 0.46, 0, 255))
    bronze_im = Image.fromarray(np.dstack([br, bg_c, bb, a]).astype(np.uint8), "RGBA")
    bronze_im.save(os.path.join(UI_DIR, "medal_bronze.png"), "PNG", optimize=True)


def make_bg_menu():
    print("2. Authoring bg_menu.jpg (1920x1080 warm hand-painted Sarawak museum archive backdrop)...")
    W, H = 1920, 1080
    # Use hand-painted carved belian museum archive painting with warm golden atmospheric depth
    src = os.path.join(BRAIN, "bg_entrance_raw_1797687239075.jpg")
    if not os.path.exists(src):
        src = os.path.join(BRAIN, "bg_entrance_raw_1797687275788.jpg")
    base_im = cover_resize(Image.open(src).convert("RGB"), W, H, 0.45)
    base_im = base_im.filter(ImageFilter.GaussianBlur(radius=1.2))
    arr = np.asarray(base_im, dtype=np.float32)

    yy = np.linspace(0.0, 1.0, H)[:, None]
    xx = np.linspace(-1.0, 1.0, W)[None, :]
    # Warm golden dusk color grade & gentle vignette so logo and menu buttons stand out clearly
    grade = np.array([0.82, 0.72, 0.62], dtype=np.float32)
    arr = arr * grade
    # Soft warm amber lamplight glow centered behind upper logo zone
    rad = np.sqrt((xx * 1.05) ** 2 + ((yy - 0.28) * 1.45) ** 2)
    glow = np.exp(-rad * rad * 2.6)[..., None] * np.array([92.0, 58.0, 20.0], dtype=np.float32)
    # Deep museum belian vignette around edges and lower button column
    vig = np.clip(0.45 * (xx ** 2 + ((yy - 0.42) * 1.25) ** 2), 0.0, 0.68)
    arr = (arr + glow) * (1.0 - vig[..., None])
    # Subtle warm center column darkening behind buttons for maximum readability
    btn_mask = np.exp(-((xx / 0.34) ** 2)) * np.clip((yy - 0.36) / 0.25, 0.0, 1.0)
    arr = arr * (1.0 - 0.28 * btn_mask[..., None])

    Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8)).save(os.path.join(BG_DIR, "bg_menu.jpg"), "JPEG", quality=93, optimize=True)


def make_bg_exit():
    print("3. Authoring bg_exit.jpg (1920x1080 aligned to EndingScreen sockets)...")
    W, H = 1920, 1080
    # Tile stone masonry derived from passage_door_raw for rich carved sandstone authenticity
    stone = Image.open(os.path.join(BRAIN, "passage_door_raw_1797687163867.jpg")).convert("RGB")
    stone_dark = ImageEnhance.Brightness(stone).enhance(0.42)
    stone_bg = cover_resize(stone_dark, W, H, 0.5)
    im = stone_bg.filter(ImageFilter.GaussianBlur(radius=1.5)).convert("RGBA")
    d = ImageDraw.Draw(im)

    # Subtle stone block courses & vignette
    for y in range(0, H, 135):
        d.line([(0, y), (W, y)], fill=(18, 13, 10, 150), width=3)
    # Dark stone floor strip
    d.rectangle([0, 910, W, H], fill=(28, 21, 16, 255))
    d.line([(0, 910), (W, 910)], fill=(142, 104, 58, 190), width=4)

    # Carved sandstone pillars framing the central doorway (EndingScreen doorway = 500x680 at center (960, 550))
    # Note Unity Y is up: EndingScreen doorway offset (0, -10) from center -> PIL y = 540 + 10 = 550!
    dx0, dy0, dx1, dy1 = 960 - 250, 550 - 340, 960 + 250, 550 + 340
    # Heavy outer carved stone arch surround
    d.rounded_rectangle([dx0 - 62, dy0 - 52, dx1 + 62, dy1 + 26], radius=24, fill=(58, 49, 41, 255), outline=(146, 114, 72, 230), width=5)
    d.rounded_rectangle([dx0 - 22, dy0 - 20, dx1 + 22, dy1 + 10], radius=12, fill=(32, 25, 20, 255), outline=(110, 86, 56, 220), width=3)
    # Carved Borneo chevron accents on pillars
    for py in range(dy0 + 20, dy1 - 20, 48):
        for px in (dx0 - 42, dx1 + 42):
            d.polygon([(px, py - 14), (px + 12, py), (px, py + 14), (px - 12, py)], fill=(168, 128, 70, 170))

    # Two circular stone emblem sockets aligned EXACTLY to EndingScreen (-560, +60) and (+560, +60)
    # Unity (+60 above center) -> PIL y = 540 - 60 = 480!
    for sx in (960 - 560, 960 + 560):
        sy = 480
        d.ellipse([sx - 165, sy - 165, sx + 165, sy + 165], fill=(64, 53, 44, 255), outline=(156, 118, 66, 220), width=5)
        d.ellipse([sx - 144, sy - 144, sx + 144, sy + 144], fill=(24, 18, 14, 255), outline=(92, 72, 48, 220), width=3)
        # Subtle carved radial ticks inside socket
        for a_deg in range(0, 360, 30):
            rad = math.radians(a_deg)
            d.line([
                (sx + math.cos(rad) * 144, sy + math.sin(rad) * 144),
                (sx + math.cos(rad) * 162, sy + math.sin(rad) * 162),
            ], fill=(138, 104, 58, 175), width=3)

    # Warm flickering brass wall torches flanking outer walls
    glow = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    gd = ImageDraw.Draw(glow)
    for tx in (135, W - 135):
        ty = 420
        gd.ellipse([tx - 190, ty - 190, tx + 190, ty + 190], fill=(255, 168, 56, 115))
        gd.ellipse([tx - 95, ty - 95, tx + 95, ty + 95], fill=(255, 224, 130, 170))
        d.polygon([(tx - 16, ty + 20), (tx + 16, ty + 20), (tx + 8, ty + 140), (tx - 8, ty + 140)], fill=(78, 52, 28, 255), outline=(28, 16, 10, 255))
        d.polygon([(tx - 24, ty + 22), (tx + 24, ty + 22), (tx + 18, ty - 6), (tx - 18, ty - 6)], fill=(120, 82, 36, 255))
        # Flame
        d.polygon([(tx, ty - 62), (tx + 20, ty - 14), (tx, ty + 4), (tx - 20, ty - 14)], fill=(255, 162, 42, 245))
        d.polygon([(tx, ty - 42), (tx + 10, ty - 14), (tx, ty), (tx - 10, ty - 14)], fill=(255, 240, 175, 255))

    glow = glow.filter(ImageFilter.GaussianBlur(radius=42))
    im = Image.alpha_composite(im, glow)
    im.convert("RGB").save(os.path.join(BG_DIR, "bg_exit.jpg"), "JPEG", quality=93, optimize=True)


def paint_terabai_sprite():
    print("4. Authoring terabai.png (600x600) & terabai_card.png (700x900)...")
    # Supersampled 2x -> 1200x1200 downsampled to 600x600
    S = 1200
    im = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    cx, cy = S // 2, S // 2

    def shield_poly(w, h):
        hw, hh = w / 2.0, h / 2.0
        return [
            (cx, cy - hh),
            (cx + hw * 0.92, cy - hh * 0.72),
            (cx + hw, cy - hh * 0.12),
            (cx + hw * 0.96, cy + hh * 0.12),
            (cx + hw * 0.92, cy + hh * 0.72),
            (cx, cy + hh),
            (cx - hw * 0.92, cy + hh * 0.72),
            (cx - hw * 0.96, cy + hh * 0.12),
            (cx - hw, cy - hh * 0.12),
            (cx - hw * 0.92, cy - hh * 0.72),
        ]

    # Outer dark ink silhouette & carved bevel edge
    d.polygon(shield_poly(460, 1090), fill=hex_rgba("#1C0E08"))
    d.polygon(shield_poly(434, 1054), fill=hex_rgba("#522E17"))
    d.polygon(shield_poly(400, 1006), fill=hex_rgba("#7A4624"))
    # Subtle wood grain vertical streaks inside shield
    grain_layer = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    gd = ImageDraw.Draw(grain_layer)
    for gx in range(cx - 210, cx + 211, 14):
        col = hex_rgba("#5D3418", 75) if (gx // 14) % 2 == 0 else hex_rgba("#9B6034", 55)
        gd.line([(gx, cy - 520), (gx, cy + 520)], fill=col, width=5)
    # Mask wood grain to inner shield polygon
    mask = Image.new("L", (S, S), 0)
    ImageDraw.Draw(mask).polygon(shield_poly(400, 1006), fill=255)
    im.paste(grain_layer, (0, 0), mask)
    d = ImageDraw.Draw(im)

    # Cream painted border groove following shield shape
    d.polygon(shield_poly(372, 962), outline=hex_rgba("#F1E0B8"), width=8)
    d.polygon(shield_poly(352, 932), outline=hex_rgba("#1E0F0A"), width=5)

    # Central crimson painted panel & raised carved spirit boss
    d.polygon(shield_poly(308, 860), fill=hex_rgba("#6E1E19"), outline=hex_rgba("#E4B152"), width=5)
    # Protective spirit face / geometric eyes in upper & lower half
    for sign in (-1, 1):
        ey = cy + sign * 245
        # Symmetrical spirit eyes (cream & charcoal with crimson iris)
        for ex in (cx - 72, cx + 72):
            d.ellipse([ex - 38, ey - 24, ex + 38, ey + 24], fill=hex_rgba("#F3E3BC"), outline=hex_rgba("#1C0E08"), width=6)
            d.ellipse([ex - 20, ey - 16, ex + 20, ey + 16], fill=hex_rgba("#B8322A"), outline=hex_rgba("#1C0E08"), width=4)
            d.ellipse([ex - 8, ey - 8, ex + 8, ey + 8], fill=hex_rgba("#1C0E08"))
        # Curling Borneo ukir vine scrolls above/below eyes
        for sx in (-1, 1):
            pts = [
                (cx + sx * 12, ey - sign * 58),
                (cx + sx * 88, ey - sign * 84),
                (cx + sx * 122, ey - sign * 42),
                (cx + sx * 96, ey - sign * 12),
                (cx + sx * 68, ey - sign * 36),
            ]
            d.line(pts, fill=hex_rgba("#E8B85A"), width=11, joint="curve")
            d.line(pts, fill=hex_rgba("#F7E8C4"), width=4, joint="curve")
        # Pointed tip chevron bands
        for k in range(3):
            y_tip = cy + sign * (350 + k * 46)
            hw = 108 - k * 28
            d.line([
                (cx - hw, y_tip - sign * 24),
                (cx, y_tip + sign * 24),
                (cx + hw, y_tip - sign * 24),
            ], fill=hex_rgba("#F3E3BC" if k % 2 == 0 else "#E8B04A"), width=10)

    # Central horizontal rattan binding bands across waist
    for by in (cy - 110, cy + 110):
        d.rectangle([cx - 196, by - 10, cx + 196, by + 10], fill=hex_rgba("#D8A652"), outline=hex_rgba("#1C0E08"), width=4)
        for rx in range(cx - 180, cx + 185, 24):
            d.line([(rx, by - 10), (rx + 8, by + 10)], fill=hex_rgba("#7A4A1C"), width=3)

    # Bold central carved diamond & bronze-wood boss
    d.polygon([(cx, cy - 92), (cx + 102, cy), (cx, cy + 92), (cx - 102, cy)], fill=hex_rgba("#1C0E08"), outline=hex_rgba("#F3E3BC"), width=6)
    d.polygon([(cx, cy - 72), (cx + 78, cy), (cx, cy + 72), (cx - 78, cy)], fill=hex_rgba("#B8322A"), outline=hex_rgba("#E8B04A"), width=5)
    d.ellipse([cx - 46, cy - 46, cx + 46, cy + 46], fill=hex_rgba("#E8B04A"), outline=hex_rgba("#1C0E08"), width=6)
    d.ellipse([cx - 28, cy - 28, cx + 28, cy + 28], fill=hex_rgba("#F6D98F"), outline=hex_rgba("#7A4A1C"), width=4)
    d.ellipse([cx - 12, cy - 12, cx + 12, cy + 12], fill=hex_rgba("#6E1E19"))

    # Subtle 3D ridge lighting along vertical centerline (left half slightly warmer, right half deeper shadow)
    shade = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    sd = ImageDraw.Draw(shade)
    sd.polygon([(cx, cy - 545), (cx + 230, cy - 390), (cx + 230, cy + 390), (cx, cy + 545)], fill=(18, 8, 4, 52))
    sd.polygon([(cx, cy - 545), (cx - 230, cy - 390), (cx - 230, cy + 390), (cx, cy + 545)], fill=(255, 224, 160, 26))
    im.paste(Image.alpha_composite(im, shade), (0, 0), mask)

    terabai_600 = im.resize((600, 600), Image.Resampling.LANCZOS)
    terabai_600.save(os.path.join(OBJ_DIR, "terabai.png"), "PNG", optimize=True)

    # Terabai Museum Catalogue Card (700x900)
    card = Image.new("RGBA", (700, 900), hex_rgba("#FBF3E2"))
    cd = ImageDraw.Draw(card)
    cd.rounded_rectangle([18, 18, 682, 882], radius=22, outline=hex_rgba("#C9A15A"), width=5)
    cd.rounded_rectangle([32, 32, 668, 868], radius=16, outline=hex_rgba("#D8BE8D"), width=2)
    # Soft pedestal shadow under shield
    sh = Image.new("RGBA", (700, 900), (0, 0, 0, 0))
    ImageDraw.Draw(sh).ellipse([210, 775, 490, 825], fill=(60, 36, 18, 70))
    sh = sh.filter(ImageFilter.GaussianBlur(14))
    card = Image.alpha_composite(card, sh)
    # Mount Terabai scaled upright cleanly
    t_big = im.resize((720, 720), Image.Resampling.LANCZOS)
    # Soft drop shadow
    t_alpha = t_big.split()[3]
    drop = Image.new("RGBA", t_big.size, (42, 24, 12, 85))
    drop.putalpha(t_alpha.filter(ImageFilter.GaussianBlur(12)))
    card.paste(drop, (-4, 88), drop)
    card.paste(t_big, (-10, 76), t_big)
    card.convert("RGB").save(os.path.join(PUZ_DIR, "terabai_card.png"), "PNG", optimize=True)


def make_display_cases_and_props():
    print("5. Authoring display cases, clues, journal pedestal, and reward banner...")

    def draw_glass_case(w, h, plinth_h, inner_paste_fn):
        S = 2
        W, H = w * S, h * S
        im = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        d = ImageDraw.Draw(im)
        # Belian wooden museum plinth
        py0 = H - plinth_h * S
        d.rounded_rectangle([40, py0, W - 40, H - 10], radius=18, fill=hex_rgba("#4A2C18"), outline=hex_rgba("#1E0F08"), width=8)
        d.rounded_rectangle([68, py0 + 26, W - 68, H - 36], radius=10, fill=hex_rgba("#5C3820"), outline=hex_rgba("#8C5D32"), width=4)
        # Gold museum nameplate on plinth
        d.rounded_rectangle([W // 2 - 90, py0 + 52, W // 2 + 90, py0 + 96], radius=8, fill=hex_rgba("#D8A64A"), outline=hex_rgba("#4A2E14"), width=4)
        # Crimson velvet display cushion top
        d.rectangle([58, py0 - 14, W - 58, py0 + 12], fill=hex_rgba("#6E1E19"), outline=hex_rgba("#1E0F08"), width=5)

        # Back glass tint
        gx0, gy0, gx1, gy1 = 76, 44, W - 76, py0 - 8
        d.rounded_rectangle([gx0, gy0, gx1, gy1], radius=14, fill=(185, 220, 240, 38))

        # Paste artefact inside vitrine
        inner_paste_fn(im, gx0, gy0, gx1, gy1)

        # Front glass specular reflections & brass corner frame
        glass = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        gd = ImageDraw.Draw(glass)
        gd.polygon([(gx0 + 30, gy0 + 16), (gx0 + 125, gy0 + 16), (gx0 + 48, gy1 - 16), (gx0 + 18, gy1 - 16)], fill=(255, 255, 255, 58))
        gd.polygon([(gx0 + 150, gy0 + 16), (gx0 + 184, gy0 + 16), (gx0 + 108, gy1 - 16), (gx0 + 82, gy1 - 16)], fill=(255, 255, 255, 34))
        gd.rounded_rectangle([gx0, gy0, gx1, gy1], radius=14, outline=(228, 244, 255, 165), width=7)
        # Antique brass corner caps
        for cx_c, cy_c in [(gx0, gy0), (gx1, gy0), (gx0, gy1), (gx1, gy1)]:
            gd.rounded_rectangle([cx_c - 14, cy_c - 14, cx_c + 14, cy_c + 14], radius=5, fill=hex_rgba("#C99742"), outline=hex_rgba("#2B1A0D"), width=4)
        # Top cap rail
        gd.rounded_rectangle([gx0 - 12, gy0 - 16, gx1 + 12, gy0 + 12], radius=8, fill=hex_rgba("#5C3820"), outline=hex_rgba("#1E0F08"), width=5)
        im = Image.alpha_composite(im, glass)
        return im.resize((w, h), Image.Resampling.LANCZOS)

    # case_pua.png (600x600) using our real Pua Kumbu motif draped on an easel inside
    pua_tex = Image.open(os.path.join(PUZ_DIR, "pua_motif.png")).convert("RGBA")

    def paste_pua(im, gx0, gy0, gx1, gy1):
        d = ImageDraw.Draw(im)
        # Wooden display easel & fringe behind Pua Kumbu
        bw, bh = 580, 560
        px = (gx0 + gx1 - bw) // 2
        py = gy1 - bh - 56
        # Cream woven tassels along bottom edge
        for tx in range(px + 14, px + bw - 10, 18):
            d.line([(tx, py + bh - 4), (tx, py + bh + 34)], fill=hex_rgba("#F1E0BA"), width=6)
        p_rs = pua_tex.resize((bw, bh), Image.Resampling.LANCZOS)
        # Draped shadow fold
        d.rounded_rectangle([px - 8, py - 8, px + bw + 8, py + bh + 8], radius=10, fill=hex_rgba("#2A150E"))
        im.paste(p_rs, (px, py), p_rs)
        # Wooden hanging dowel at top
        d.rounded_rectangle([px - 32, py - 24, px + bw + 32, py + 6], radius=12, fill=hex_rgba("#6A3F1F"), outline=hex_rgba("#1E0F08"), width=5)

    draw_glass_case(600, 600, 128, paste_pua).save(os.path.join(OBJ_DIR, "case_pua.png"), "PNG", optimize=True)

    # case_terabai.png (600x600) housing our actual Terabai shield upright inside
    terabai_im = Image.open(os.path.join(OBJ_DIR, "terabai.png")).convert("RGBA")

    def paste_terabai(im, gx0, gy0, gx1, gy1):
        d = ImageDraw.Draw(im)
        # Brass mounting stand post
        mid = (gx0 + gx1) // 2
        d.rectangle([mid - 14, gy1 - 120, mid + 14, gy1], fill=hex_rgba("#B58434"), outline=hex_rgba("#26150A"), width=4)
        ts = terabai_im.resize((780, 780), Image.Resampling.LANCZOS)
        im.paste(ts, (mid - 390, gy0 + 48), ts)

    draw_glass_case(600, 600, 118, paste_terabai).save(os.path.join(OBJ_DIR, "case_terabai.png"), "PNG", optimize=True)

    # clue_map.png (320x256 RGBA) — Framed antique museum map marking Textile & Shield wings
    W, H = 640, 512
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.rounded_rectangle([16, 16, W - 16, H - 16], radius=24, fill=hex_rgba("#523118"), outline=hex_rgba("#1E0F08"), width=10)
    d.rounded_rectangle([42, 42, W - 42, H - 42], radius=12, fill=hex_rgba("#F1DFB6"), outline=hex_rgba("#8A6130"), width=6)
    # Brass corner brackets
    for bx, by in [(34, 34), (W - 34, 34), (34, H - 34), (W - 34, H - 34)]:
        d.ellipse([bx - 16, by - 16, bx + 16, by + 16], fill=hex_rgba("#D8A64A"), outline=hex_rgba("#2A180B"), width=4)
    # Museum room floorplan boxes + dotted trail
    d.rounded_rectangle([88, 128, 224, 384], radius=10, fill=hex_rgba("#E4CCA0"), outline=hex_rgba("#6E4826"), width=5)
    d.rounded_rectangle([252, 166, 388, 346], radius=10, fill=hex_rgba("#E4CCA0"), outline=hex_rgba("#6E4826"), width=5)
    d.rounded_rectangle([416, 128, 552, 384], radius=10, fill=hex_rgba("#E4CCA0"), outline=hex_rgba("#6E4826"), width=5)
    # Dotted explorer path connecting wings
    for dx_p in range(156, 488, 26):
        dy_p = 256 + int(22 * math.sin(dx_p * 0.03))
        d.ellipse([dx_p - 6, dy_p - 6, dx_p + 6, dy_p + 6], fill=hex_rgba("#9E2B22"))
    # Textile diamond icon on left room
    d.polygon([(156, 184), (204, 256), (156, 328), (108, 256)], fill=hex_rgba("#A82A22"), outline=hex_rgba("#26140A"), width=5)
    d.polygon([(156, 218), (182, 256), (156, 294), (130, 256)], fill=hex_rgba("#F4E4BC"))
    # Compass rose center
    d.polygon([(320, 200), (336, 240), (376, 256), (336, 272), (320, 312), (304, 272), (264, 256), (304, 240)], fill=hex_rgba("#C98E34"), outline=hex_rgba("#26140A"), width=4)
    # Shield icon on right room
    d.polygon([(484, 168), (522, 200), (522, 312), (484, 344), (446, 312), (446, 200)], fill=hex_rgba("#5C371C"), outline=hex_rgba("#26140A"), width=5)
    d.polygon([(484, 216), (506, 256), (484, 296), (462, 256)], fill=hex_rgba("#E8B04A"))
    im.resize((320, 256), Image.Resampling.LANCZOS).save(os.path.join(OBJ_DIR, "clue_map.png"), "PNG", optimize=True)

    # clue_label.png (256x320 RGBA) — Wooden museum exhibit label stanchion
    W, H = 512, 640
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    # Carved base & turned timber post
    d.rounded_rectangle([126, 578, 386, 624], radius=16, fill=hex_rgba("#3E2312"), outline=hex_rgba("#1A0D06"), width=8)
    d.rounded_rectangle([166, 548, 346, 588], radius=12, fill=hex_rgba("#56331B"), outline=hex_rgba("#1A0D06"), width=7)
    d.rectangle([232, 286, 280, 558], fill=hex_rgba("#5A361C"), outline=hex_rgba("#1A0D06"), width=8)
    d.ellipse([218, 380, 294, 420], fill=hex_rgba("#C89642"), outline=hex_rgba("#1A0D06"), width=6)
    # Framed slanted museum placard
    d.rounded_rectangle([38, 66, 474, 308], radius=22, fill=hex_rgba("#543218"), outline=hex_rgba("#1A0D06"), width=10)
    d.rounded_rectangle([62, 90, 450, 284], radius=12, fill=hex_rgba("#F5E7C6"), outline=hex_rgba("#C89B4E"), width=6)
    # Decorative woven motif emblem + stylized text lines (no readable words)
    d.polygon([(128, 134), (168, 186), (128, 238), (88, 186)], fill=hex_rgba("#A82A22"), outline=hex_rgba("#2A160B"), width=4)
    d.polygon([(128, 160), (148, 186), (128, 212), (108, 186)], fill=hex_rgba("#E8B04A"))
    for ly, lw, col in [(136, 210, "#5C3A1E"), (170, 190, "#9E7E54"), (198, 200, "#9E7E54"), (226, 155, "#9E7E54")]:
        d.rounded_rectangle([196, ly, 196 + lw, ly + 14], radius=6, fill=hex_rgba(col))
    im.resize((256, 320), Image.Resampling.LANCZOS).save(os.path.join(OBJ_DIR, "clue_label.png"), "PNG", optimize=True)

    # clue_switch.png (256x320 RGBA) — Antique brass wall light switch plate with lever
    W, H = 512, 640
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.rounded_rectangle([72, 48, 440, 592], radius=40, fill=hex_rgba("#C89B46"), outline=hex_rgba("#2A180B"), width=12)
    d.rounded_rectangle([104, 82, 408, 558], radius=28, fill=hex_rgba("#E0B660"), outline=hex_rgba("#7C561E"), width=6)
    # Corner antique screws
    for sx, sy in [(138, 118), (374, 118), (138, 522), (374, 522)]:
        d.ellipse([sx - 18, sy - 18, sx + 18, sy + 18], fill=hex_rgba("#8A6224"), outline=hex_rgba("#2A180B"), width=4)
        d.line([(sx - 10, sy - 10), (sx + 10, sy + 10)], fill=hex_rgba("#2A180B"), width=4)
    # Recessed switch slot
    d.rounded_rectangle([208, 194, 304, 446], radius=26, fill=hex_rgba("#382312"), outline=hex_rgba("#7A5420"), width=6)
    # Brass toggle handle + round knob in UP/ready position
    d.rounded_rectangle([232, 134, 280, 344], radius=18, fill=hex_rgba("#7A4E22"), outline=hex_rgba("#1E0F08"), width=8)
    d.ellipse([206, 98, 306, 198], fill=hex_rgba("#F2D282"), outline=hex_rgba("#2A180B"), width=8)
    d.ellipse([226, 116, 260, 148], fill=hex_rgba("#FFF5D0"))
    im.resize((256, 320), Image.Resampling.LANCZOS).save(os.path.join(OBJ_DIR, "clue_switch.png"), "PNG", optimize=True)

    # journal.png (320x360 RGBA) — Open weathered leather museum journal on carved pedestal
    W, H = 640, 720
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    # Carved wooden lectern pedestal
    d.rounded_rectangle([150, 646, 490, 704], radius=16, fill=hex_rgba("#3E2312"), outline=hex_rgba("#1A0D06"), width=10)
    d.rounded_rectangle([200, 608, 440, 658], radius=12, fill=hex_rgba("#523018"), outline=hex_rgba("#1A0D06"), width=8)
    d.rounded_rectangle([258, 290, 382, 616], radius=10, fill=hex_rgba("#5A361C"), outline=hex_rgba("#1A0D06"), width=10)
    d.rounded_rectangle([282, 336, 358, 574], radius=8, fill=hex_rgba("#6E4424"), outline=hex_rgba("#8E5D34"), width=4)
    # Lectern top slanted desk
    d.polygon([(92, 240), (548, 240), (520, 324), (120, 324)], fill=hex_rgba("#4A2B16"), outline=hex_rgba("#1A0D06"), width=10)
    # Open leather cover & glowing parchment pages
    d.polygon([(78, 128), (562, 128), (534, 264), (106, 264)], fill=hex_rgba("#6B321C"), outline=hex_rgba("#1A0D06"), width=10)
    d.polygon([(108, 110), (318, 126), (318, 248), (126, 244)], fill=hex_rgba("#F6E7C2"), outline=hex_rgba("#7C562C"), width=6)
    d.polygon([(532, 110), (322, 126), (322, 248), (514, 244)], fill=hex_rgba("#F1DDA9"), outline=hex_rgba("#7C562C"), width=6)
    # Torn loose page sticking up on the right
    d.polygon([(428, 66), (526, 86), (506, 152), (416, 134)], fill=hex_rgba("#FBF1D4"), outline=hex_rgba("#8C6434"), width=5)
    # Ink sketches on open pages (tiny textile diamond left, tiny shield right)
    d.polygon([(216, 146), (254, 184), (216, 222), (178, 184)], fill=hex_rgba("#A82A22"), outline=hex_rgba("#3E2312"), width=4)
    d.polygon([(426, 144), (452, 164), (452, 206), (426, 226), (400, 206), (400, 164)], fill=hex_rgba("#6A4020"), outline=hex_rgba("#3E2312"), width=4)
    im.resize((320, 360), Image.Resampling.LANCZOS).save(os.path.join(OBJ_DIR, "journal.png"), "PNG", optimize=True)

    # reward_banner.png (1200x300 RGBA) — Ceremonial deep crimson ribbon banner with gold trim & woven diamond ends
    W, H = 2400, 600
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    # Swallowtail rear ribbon ends
    d.polygon([(70, 170), (430, 170), (430, 490), (70, 490), (190, 330)], fill=hex_rgba("#4E1210"), outline=hex_rgba("#240907"), width=10)
    d.polygon([(W - 70, 170), (W - 430, 170), (W - 430, 490), (W - 70, 490), (W - 190, 330)], fill=hex_rgba("#4E1210"), outline=hex_rgba("#240907"), width=10)
    # Gold border lines on swallowtails
    d.line([(125, 200), (410, 200)], fill=hex_rgba("#E2A842"), width=8)
    d.line([(125, 460), (410, 460)], fill=hex_rgba("#E2A842"), width=8)
    d.line([(W - 125, 200), (W - 410, 200)], fill=hex_rgba("#E2A842"), width=8)
    d.line([(W - 125, 460), (W - 410, 460)], fill=hex_rgba("#E2A842"), width=8)
    # Shadow fold triangles under main bar
    d.polygon([(340, 456), (430, 490), (430, 410)], fill=hex_rgba("#2B0A08"))
    d.polygon([(W - 340, 456), (W - 430, 490), (W - 430, 410)], fill=hex_rgba("#2B0A08"))
    # Main wide crimson front ribbon
    d.rounded_rectangle([320, 88, W - 320, 460], radius=32, fill=hex_rgba("#761D18"), outline=hex_rgba("#240907"), width=12)
    d.rounded_rectangle([344, 112, W - 344, 436], radius=22, fill=hex_rgba("#8A241E"), outline=hex_rgba("#E8B44E"), width=10)
    d.rounded_rectangle([366, 134, W - 366, 414], radius=16, outline=hex_rgba("#F5D68B"), width=4)
    # Woven diamond medallions on left & right ends (leaving middle 1200px clean dark crimson for text!)
    for mx in (455, W - 455):
        my = 274
        d.polygon([(mx, my - 68), (mx + 68, my), (mx, my + 68), (mx - 68, my)], fill=hex_rgba("#E8B44E"), outline=hex_rgba("#2B0A08"), width=6)
        d.polygon([(mx, my - 42), (mx + 42, my), (mx, my + 42), (mx - 42, my)], fill=hex_rgba("#6E1A15"))
        d.polygon([(mx, my - 18), (mx + 18, my), (mx, my + 18), (mx - 18, my)], fill=hex_rgba("#F6DF9C"))
    im.resize((1200, 300), Image.Resampling.LANCZOS).save(os.path.join(UI_DIR, "reward_banner.png"), "PNG", optimize=True)


def draw_jointed_limb(d, p0, p1, p2, r0, r1, r2, fill, outline, width=10):
    """Draws a smooth two-segment articulated limb with continuous outer ink and no interior joint seam."""
    def seg(a, b, ra, rb, col):
        dx, dy = b[0] - a[0], b[1] - a[1]
        L = max(1.0, math.hypot(dx, dy))
        nx, ny = -dy / L, dx / L
        poly = [
            (a[0] + nx * ra, a[1] + ny * ra),
            (b[0] + nx * rb, b[1] + ny * rb),
            (b[0] - nx * rb, b[1] - ny * rb),
            (a[0] - nx * ra, a[1] - ny * ra),
        ]
        d.ellipse([a[0] - ra, a[1] - ra, a[0] + ra, a[1] + ra], fill=col)
        d.ellipse([b[0] - rb, b[1] - rb, b[0] + rb, b[1] + rb], fill=col)
        d.polygon(poly, fill=col)
    # Full outer ink pass first
    seg(p0, p1, r0 + width, r1 + width, outline)
    seg(p1, p2, r1 + width, r2 + width, outline)
    # Full inner colour pass second (eliminates knee/elbow ring seams)
    seg(p0, p1, r0, r1, fill)
    seg(p1, p2, r1, r2, fill)


def draw_rotated_capsule(d, p0, p1, r0, r1, fill, outline, width=10):
    """Draws a crisp tapered rounded limb capsule with dark ink outline."""
    dx, dy = p1[0] - p0[0], p1[1] - p0[1]
    L = max(1.0, math.hypot(dx, dy))
    nx, ny = -dy / L, dx / L
    # Outline silhouette first
    ow = width
    poly_out = [
        (p0[0] + nx * (r0 + ow), p0[1] + ny * (r0 + ow)),
        (p1[0] + nx * (r1 + ow), p1[1] + ny * (r1 + ow)),
        (p1[0] - nx * (r1 + ow), p1[1] - ny * (r1 + ow)),
        (p0[0] - nx * (r0 + ow), p0[1] - ny * (r0 + ow)),
    ]
    d.ellipse([p0[0] - r0 - ow, p0[1] - r0 - ow, p0[0] + r0 + ow, p0[1] + r0 + ow], fill=outline)
    d.ellipse([p1[0] - r1 - ow, p1[1] - r1 - ow, p1[0] + r1 + ow, p1[1] + r1 + ow], fill=outline)
    d.polygon(poly_out, fill=outline)
    # Inner fill
    poly_in = [
        (p0[0] + nx * r0, p0[1] + ny * r0),
        (p1[0] + nx * r1, p1[1] + ny * r1),
        (p1[0] - nx * r1, p1[1] - ny * r1),
        (p0[0] - nx * r0, p0[1] - ny * r0),
    ]
    d.ellipse([p0[0] - r0, p0[1] - r0, p0[0] + r0, p0[1] + r0], fill=fill)
    d.ellipse([p1[0] - r1, p1[1] - r1, p1[0] + r1, p1[1] + r1], fill=fill)
    d.polygon(poly_in, fill=fill)


def draw_explorer_frame(phase=None):
    """Renders 3x supersampled (768x1152 -> 256x384) cel-shaded girl explorer facing right."""
    W, H = 768, 1152
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)

    ink = hex_rgba("#22130B")
    skin = hex_rgba("#EAC09B")
    skin_sh = hex_rgba("#D49E74")
    hair = hex_rgba("#6E3E22")
    hair_hi = hex_rgba("#8D5532")
    beanie = hex_rgba("#386588")
    beanie_dk = hex_rgba("#264964")
    beanie_hi = hex_rgba("#5286AE")
    jacket = hex_rgba("#4A6738")
    jacket_dk = hex_rgba("#354C28")
    jacket_hi = hex_rgba("#62824C")
    pants = hex_rgba("#764628")
    pants_dk = hex_rgba("#58331B")
    bag = hex_rgba("#B88E56")
    bag_dk = hex_rgba("#8C6738")
    boot = hex_rgba("#332015")
    boot_sole = hex_rgba("#1E120B")

    if phase is None:
        leg_f_ang, leg_b_ang = 0.08, -0.08
        knee_f, knee_b = 0.05, 0.05
        arm_f_ang, arm_b_ang = 0.14, -0.10
        bob_y = 0.0
    else:
        s = math.sin(phase)
        c = math.cos(phase)
        leg_f_ang = 0.44 * s
        leg_b_ang = -0.44 * s
        knee_f = max(0.0, -c) * 0.48 + 0.06
        knee_b = max(0.0, c) * 0.48 + 0.06
        arm_f_ang = -0.34 * s + 0.16
        arm_b_ang = 0.36 * s - 0.08
        bob_y = -abs(c) * 14.0

    cx = 370.0
    hip_y = 695.0 + bob_y
    sh_y = 438.0 + bob_y

    def limb_end(origin, length, ang):
        return (origin[0] + math.sin(ang) * length, origin[1] + math.cos(ang) * length)

    def draw_leg(hip, thigh_ang, knee_bend, pant_col):
        knee = limb_end(hip, 185, thigh_ang)
        ankle = limb_end(knee, 185, thigh_ang - knee_bend)
        draw_jointed_limb(d, hip, knee, ankle, 44, 38, 31, pant_col, ink, 11)
        # Boot facing right
        bx, by = ankle[0], ankle[1] + 22
        d.rounded_rectangle([bx - 36, by - 36, bx + 68, by + 26], radius=22, fill=boot, outline=ink, width=11)
        d.rounded_rectangle([bx - 36, by + 8, bx + 72, by + 28], radius=10, fill=boot_sole, outline=ink, width=7)
        # Lace highlight
        d.line([(bx + 12, by - 22), (bx + 26, by - 14)], fill=hex_rgba("#C99E68"), width=6)

    # 1. Back arm (olive sleeve)
    b_sh = (cx + 28, sh_y + 10)
    b_el = limb_end(b_sh, 118, arm_b_ang)
    b_ha = limb_end(b_el, 102, arm_b_ang + 0.32)
    draw_jointed_limb(d, b_sh, b_el, b_ha, 32, 27, 22, jacket_dk, ink, 10)
    d.ellipse([b_ha[0] - 24, b_ha[1] - 24, b_ha[0] + 24, b_ha[1] + 24], fill=skin_sh, outline=ink, width=9)

    # 2. Back leg
    draw_leg((cx + 16, hip_y), leg_b_ang, knee_b, pants_dk)

    # 3. Canvas backpack with straps & 3 round enamel pins (behind back on left)
    bp_x0, bp_y0, bp_x1, bp_y1 = cx - 182, sh_y - 18, cx - 34, hip_y - 26
    d.rounded_rectangle([bp_x0, bp_y0, bp_x1, bp_y1], radius=46, fill=bag, outline=ink, width=12)
    # Top flap & lower pocket
    d.rounded_rectangle([bp_x0 + 8, bp_y0 + 10, bp_x1 - 8, bp_y0 + 110], radius=34, fill=bag_dk, outline=ink, width=9)
    d.rounded_rectangle([bp_x0 + 16, bp_y0 + 130, bp_x1 - 24, bp_y1 - 22], radius=24, fill=hex_rgba("#C89E66"), outline=ink, width=8)
    # Gold buckle
    d.rounded_rectangle([bp_x0 + 52, bp_y0 + 96, bp_x0 + 88, bp_y0 + 132], radius=8, fill=hex_rgba("#E4B452"), outline=ink, width=6)
    # 3 colourful round explorer badge pins
    for px_p, py_p, col_p in [
        (bp_x0 + 54, bp_y0 + 168, "#C6392D"),
        (bp_x0 + 92, bp_y0 + 198, "#2F855A"),
        (bp_x0 + 52, bp_y0 + 224, "#2B74B8"),
    ]:
        d.ellipse([px_p - 17, py_p - 17, px_p + 17, py_p + 17], fill=hex_rgba(col_p), outline=ink, width=6)

    # 4. Front leg
    draw_leg((cx - 12, hip_y), leg_f_ang, knee_f, pants)

    # 5. Torso (olive-green explorer jacket + collar + backpack strap)
    d.rounded_rectangle([cx - 86, sh_y - 28, cx + 88, hip_y + 42], radius=58, fill=jacket, outline=ink, width=12)
    # Jacket vertical hem highlight & side pocket
    d.rounded_rectangle([cx - 64, sh_y - 10, cx + 10, hip_y + 20], radius=30, fill=jacket_hi)
    d.rounded_rectangle([cx - 46, hip_y - 72, cx + 44, hip_y + 4], radius=16, fill=jacket_dk, outline=ink, width=7)
    # Backpack shoulder strap curving across chest
    d.line([(cx - 46, sh_y - 20), (cx - 18, sh_y + 112), (cx - 56, hip_y - 30)], fill=bag_dk, width=26, joint="curve")
    d.line([(cx - 46, sh_y - 20), (cx - 18, sh_y + 112), (cx - 56, hip_y - 30)], fill=ink, width=6, joint="curve")
    # Collar
    d.rounded_rectangle([cx - 48, sh_y - 46, cx + 56, sh_y + 10], radius=22, fill=jacket_dk, outline=ink, width=10)

    # 6. Neck & Head (side profile facing right)
    hx, hy = cx + 10, sh_y - 126
    d.rounded_rectangle([hx - 32, hy + 56, hx + 30, sh_y - 12], radius=18, fill=skin_sh, outline=ink, width=10)
    # Back hair volume
    d.rounded_rectangle([hx - 122, hy - 96, hx + 46, hy + 118], radius=76, fill=hair, outline=ink, width=12)
    # Face circle + gentle nose/chin contour facing right
    d.ellipse([hx - 62, hy - 86, hx + 104, hy + 82], fill=skin, outline=ink, width=11)
    # Cute nose & warm curious smile
    d.polygon([(hx + 94, hy - 4), (hx + 114, hy + 10), (hx + 94, hy + 20)], fill=skin, outline=ink)
    d.line([(hx + 94, hy - 4), (hx + 112, hy + 10), (hx + 94, hy + 20)], fill=ink, width=7)
    d.arc([hx + 44, hy + 22, hx + 90, hy + 54], 15, 130, fill=ink, width=7)
    # Warm rosy cheek & expressive eye
    d.ellipse([hx + 42, hy + 8, hx + 72, hy + 28], fill=(235, 140, 120, 130))
    d.ellipse([hx + 46, hy - 28, hx + 74, hy + 4], fill=ink)
    d.ellipse([hx + 56, hy - 22, hx + 68, hy - 10], fill=(255, 255, 255, 245))
    d.arc([hx + 36, hy - 48, hx + 84, hy - 22], 200, 330, fill=hair, width=8)
    # Sweeping side hair locks overlapping cheek/ear
    d.polygon([
        (hx - 68, hy - 68), (hx + 36, hy - 74), (hx + 4, hy + 18),
        (hx - 16, hy + 102), (hx - 92, hy + 86), (hx - 106, hy - 14),
    ], fill=hair, outline=ink)
    d.line([(hx + 34, hy - 72), (hx + 4, hy + 18), (hx - 16, hy + 102)], fill=ink, width=10)
    d.line([(hx - 54, hy - 10), (hx - 40, hy + 72)], fill=hair_hi, width=10)

    # 7. Ribbed blue knitted beanie hat (exact signature silhouette!)
    d.pieslice([hx - 118, hy - 186, hx + 110, hy + 10], 170, 370, fill=beanie, outline=ink, width=12)
    # Knitted rib lines on beanie dome
    for rx in (-68, -28, 12, 52):
        d.line([(hx + rx, hy - 170), (hx + rx * 0.85, hy - 80)], fill=beanie_hi, width=8)
    # Folded ribbed cuff
    d.rounded_rectangle([hx - 120, hy - 108, hx + 114, hy - 48], radius=28, fill=beanie_dk, outline=ink, width=12)
    for rx in range(int(hx - 96), int(hx + 100), 26):
        d.line([(rx, hy - 100), (rx, hy - 56)], fill=beanie_hi, width=6)

    # 8. Front arm + handheld dark flashlight/torch with soft amber glow
    f_sh = (cx - 12, sh_y + 16)
    f_el = limb_end(f_sh, 118, arm_f_ang)
    f_ha = limb_end(f_el, 108, arm_f_ang + 0.52)
    draw_jointed_limb(d, f_sh, f_el, f_ha, 35, 30, 25, jacket, ink, 11)
    # Flashlight body in front hand
    tx0, ty0 = f_ha[0] - 8, f_ha[1] - 14
    tx1, ty1 = f_ha[0] + 92, f_ha[1] + 24
    # Subtle warm lens glow cone
    glow = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    ImageDraw.Draw(glow).polygon([
        (tx1 - 6, ty0 + 4), (tx1 + 115, ty0 - 46), (tx1 + 115, ty1 + 48), (tx1 - 6, ty1 - 4),
    ], fill=(255, 224, 130, 82))
    glow = glow.filter(ImageFilter.GaussianBlur(18))
    im = Image.alpha_composite(im, glow)
    d = ImageDraw.Draw(im)
    d.rounded_rectangle([tx0, ty0, tx1, ty1], radius=12, fill=hex_rgba("#383635"), outline=ink, width=9)
    d.rounded_rectangle([tx1 - 24, ty0 - 8, tx1 + 8, ty1 + 8], radius=10, fill=hex_rgba("#524E4A"), outline=ink, width=8)
    d.ellipse([tx1 - 4, ty0 - 4, tx1 + 14, ty1 + 4], fill=hex_rgba("#FFF2B8"))
    # Front hand gripping torch
    d.ellipse([f_ha[0] - 26, f_ha[1] - 24, f_ha[0] + 26, f_ha[1] + 24], fill=skin, outline=ink, width=9)

    return im.resize((256, 384), Image.Resampling.LANCZOS)


def draw_guardian_sprite():
    """Renders 3x supersampled (768x1152 -> 256x384) Sarawak Museum Guardian facing left."""
    W, H = 768, 1152
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)

    ink = hex_rgba("#1E120B")
    skin = hex_rgba("#D8A276")
    skin_sh = hex_rgba("#BE875C")
    hair = hex_rgba("#9B9892")
    unif = hex_rgba("#274A38")
    unif_dk = hex_rgba("#1C3528")
    unif_hi = hex_rgba("#36634B")
    pants = hex_rgba("#243029")
    sash = hex_rgba("#9C2620")
    gold = hex_rgba("#E4B04A")
    shoe = hex_rgba("#1D1A18")

    cx = 408.0
    hip_y = 668.0
    sh_y = 398.0

    # Legs & polished shoes (facing left)
    for lx, col in [(cx - 32, pants), (cx + 28, hex_rgba("#1B241E"))]:
        d.rounded_rectangle([lx - 38, hip_y, lx + 38, 1086], radius=24, fill=col, outline=ink, width=11)
        d.rounded_rectangle([lx - 68, 1062, lx + 36, 1126], radius=22, fill=shoe, outline=ink, width=10)

    # Back arm holding glowing antique brass lantern out to the left
    la_sh = (cx - 48, sh_y + 20)
    la_el = (cx - 134, sh_y + 132)
    la_ha = (cx - 196, sh_y + 178)
    draw_jointed_limb(d, la_sh, la_el, la_ha, 35, 30, 25, unif_dk, ink, 11)

    # Lantern glow & brass lantern hanging from left hand
    lx, ly = la_ha[0] - 8, la_ha[1] + 92
    glow = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    gd = ImageDraw.Draw(glow)
    gd.ellipse([lx - 150, ly - 150, lx + 150, ly + 150], fill=(255, 206, 102, 125))
    gd.ellipse([lx - 78, ly - 78, lx + 78, ly + 78], fill=(255, 238, 170, 175))
    glow = glow.filter(ImageFilter.GaussianBlur(28))
    im = Image.alpha_composite(im, glow)
    d = ImageDraw.Draw(im)

    d.line([(la_ha[0] - 6, la_ha[1] + 10), (lx, ly - 64)], fill=hex_rgba("#5C3D18"), width=10)
    d.rounded_rectangle([lx - 52, ly - 64, lx + 52, ly - 40], radius=12, fill=hex_rgba("#8A5D24"), outline=ink, width=8)
    d.rounded_rectangle([lx - 44, ly - 44, lx + 44, ly + 52], radius=18, fill=hex_rgba("#FFE89C"), outline=ink, width=8)
    d.ellipse([lx - 24, ly - 18, lx + 24, ly + 28], fill=hex_rgba("#FFFBE2"))
    d.rounded_rectangle([lx - 54, ly + 46, lx + 54, ly + 72], radius=12, fill=hex_rgba("#8A5D24"), outline=ink, width=8)
    d.ellipse([la_ha[0] - 26, la_ha[1] - 24, la_ha[0] + 26, la_ha[1] + 24], fill=skin, outline=ink, width=9)

    # Torso: tailored dark-green museum uniform jacket
    d.rounded_rectangle([cx - 98, sh_y - 30, cx + 102, hip_y + 58], radius=54, fill=unif, outline=ink, width=12)
    d.rounded_rectangle([cx - 10, sh_y - 12, cx + 78, hip_y + 38], radius=28, fill=unif_hi)
    # Ceremonial diagonal crimson & gold woven Iban sash across chest
    sash_pts = [
        (cx + 68, sh_y - 26), (cx + 104, sh_y + 18),
        (cx - 58, hip_y + 34), (cx - 98, hip_y - 8),
    ]
    d.polygon(sash_pts, fill=sash, outline=ink)
    d.line(sash_pts + [sash_pts[0]], fill=ink, width=9)
    # Gold woven diamonds along sash
    for t in (0.18, 0.36, 0.54, 0.72, 0.88):
        sx = (cx + 82) * (1 - t) + (cx - 78) * t
        sy = (sh_y - 2) * (1 - t) + (hip_y + 12) * t
        d.polygon([(sx, sy - 16), (sx + 16, sy), (sx, sy + 16), (sx - 16, sy)], fill=gold, outline=ink, width=3)
    # Brass uniform buttons & lapel
    for by in (sh_y + 56, sh_y + 112, sh_y + 168):
        d.ellipse([cx - 58, by - 10, cx - 38, by + 10], fill=gold, outline=ink, width=4)

    # Head facing left (kind older guardian)
    hx, hy = cx - 8, sh_y - 126
    d.rounded_rectangle([hx - 30, hy + 58, hx + 32, sh_y - 8], radius=16, fill=skin_sh, outline=ink, width=10)
    # Silver-grey hair on back & sides
    d.rounded_rectangle([hx - 54, hy - 96, hx + 114, hy + 68], radius=64, fill=hair, outline=ink, width=11)
    # Face profile facing left
    d.ellipse([hx - 98, hy - 84, hx + 68, hy + 86], fill=skin, outline=ink, width=11)
    # Gentle nose & warm grandfatherly smile facing left
    d.line([(hx - 94, hy - 6), (hx - 112, hy + 10), (hx - 92, hy + 22)], fill=ink, width=7)
    d.arc([hx - 88, hy + 24, hx - 32, hy + 58], 40, 165, fill=ink, width=8)
    # Kind eye & silver brow
    d.ellipse([hx - 72, hy - 26, hx - 46, hy + 4], fill=ink)
    d.ellipse([hx - 64, hy - 20, hx - 54, hy - 10], fill=(255, 255, 255, 240))
    d.line([(hx - 82, hy - 38), (hx - 40, hy - 44)], fill=hair, width=10)
    # Neat dark-green museum staff cap with gold trim
    d.rounded_rectangle([hx - 104, hy - 144, hx + 104, hy - 74], radius=34, fill=unif, outline=ink, width=11)
    d.rounded_rectangle([hx - 134, hy - 92, hx - 10, hy - 62], radius=14, fill=unif_dk, outline=ink, width=10)
    d.line([(hx - 88, hy - 82), (hx + 94, hy - 82)], fill=gold, width=10)

    # Front arm resting calmly with gentle welcoming posture
    fa_sh = (cx + 42, sh_y + 24)
    fa_el = (cx + 68, sh_y + 150)
    fa_ha = (cx + 22, sh_y + 244)
    draw_jointed_limb(d, fa_sh, fa_el, fa_ha, 36, 30, 26, unif, ink, 11)
    d.ellipse([fa_ha[0] - 25, fa_ha[1] - 24, fa_ha[0] + 25, fa_ha[1] + 24], fill=skin, outline=ink, width=9)

    return im.resize((256, 384), Image.Resampling.LANCZOS)


def make_characters():
    print("6. Authoring Explorer (idle + 6-frame walk cycle) & Museum Guardian...")
    draw_explorer_frame(phase=None).save(os.path.join(CHAR_DIR, "player_idle.png"), "PNG", optimize=True)
    for i in range(6):
        ph = (i / 6.0) * 2.0 * math.pi
        draw_explorer_frame(phase=ph).save(os.path.join(CHAR_DIR, f"player_walk_{i + 1}.png"), "PNG", optimize=True)
    draw_guardian_sprite().save(os.path.join(CHAR_DIR, "guardian.png"), "PNG", optimize=True)


def verify_all_36():
    expected = [
        "Backgrounds/intro_1.jpg", "Backgrounds/intro_2.jpg", "Backgrounds/intro_3.jpg",
        "Backgrounds/outro_1.jpg", "Backgrounds/outro_2.jpg", "Backgrounds/outro_3.jpg",
        "Backgrounds/bg_menu.jpg", "Backgrounds/bg_entrance.jpg", "Backgrounds/bg_textile.jpg",
        "Backgrounds/bg_shield.jpg", "Backgrounds/bg_exit.jpg",
        "Characters/player_idle.png",
        "Characters/player_walk_1.png", "Characters/player_walk_2.png", "Characters/player_walk_3.png",
        "Characters/player_walk_4.png", "Characters/player_walk_5.png", "Characters/player_walk_6.png",
        "Characters/guardian.png",
        "Objects/clue_map.png", "Objects/clue_label.png", "Objects/clue_switch.png",
        "Objects/journal.png", "Objects/case_pua.png", "Objects/case_terabai.png", "Objects/terabai.png",
        "Puzzles/pua_motif.png", "Puzzles/terabai_card.png",
        "UI/logo_wide.png", "UI/emblem_pua.png", "UI/emblem_terabai.png", "UI/passage_door.png",
        "UI/medal_gold.png", "UI/medal_silver.png", "UI/medal_bronze.png", "UI/reward_banner.png",
    ]
    missing = []
    for rel in expected:
        full = os.path.join(ART, rel.replace("/", os.sep))
        if not os.path.exists(full):
            missing.append(rel)
        else:
            with Image.open(full) as im:
                print(f"  OK {rel:32s} {im.size[0]}x{im.size[1]} ({im.mode})")
    if missing:
        raise RuntimeError(f"Missing art files: {missing}")
    print(f"ALL {len(expected)} ART FILES VERIFIED!")


if __name__ == "__main__":
    process_nano_banana_assets()
    make_bg_menu()
    make_bg_exit()
    paint_terabai_sprite()
    make_display_cases_and_props()
    make_characters()
    verify_all_36()
