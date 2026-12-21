"""
Generates the high-resolution A3 Landscape (3508x2480) Team Roles & Core Gameplay Infographic
for The Lost Heritage (Team Silver Arrow, TMT3123, FCSIT, UNIMAS).
Outputs both PNG and print-ready PDF into Deliverables/02_Updated_GDD_and_Infographic/.
"""
import os
from PIL import Image, ImageDraw, ImageFont, ImageOps

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
RESOURCES = os.path.join(ROOT, "TheLostHeritage", "Assets", "_Project", "Resources")
ART = os.path.join(RESOURCES, "Art")
FONTS = os.path.join(RESOURCES, "Fonts")
OUT_DIR = os.path.join(ROOT, "Deliverables", "02_Updated_GDD_and_Infographic")
os.makedirs(OUT_DIR, exist_ok=True)


def rgb(h, a=255):
    h = h.lstrip("#")
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a)


def load_font(name, size):
    return ImageFont.truetype(os.path.join(FONTS, name), size)


def draw_wrapped(d, x, y, text, font, fill, max_w, line_gap=8):
    words = text.split()
    lines = []
    cur = []
    for w in words:
        trial = " ".join(cur + [w])
        bb = d.textbbox((0, 0), trial, font=font)
        if bb[2] - bb[0] <= max_w or not cur:
            cur.append(w)
        else:
            lines.append(" ".join(cur))
            cur = [w]
    if cur:
        lines.append(" ".join(cur))
    cy = y
    for line in lines:
        d.text((x, cy), line, font=font, fill=fill)
        bb = d.textbbox((0, 0), line, font=font)
        cy += (bb[3] - bb[1]) + line_gap
    return cy


def paste_fit(canvas, img_path, box, pad=0):
    x0, y0, x1, y1 = box
    aw = (x1 - x0) - 2 * pad
    ah = (y1 - y0) - 2 * pad
    im = Image.open(img_path).convert("RGBA")
    scale = min(aw / im.width, ah / im.height)
    nw, nh = max(1, int(im.width * scale)), max(1, int(im.height * scale))
    rs = im.resize((nw, nh), Image.Resampling.LANCZOS)
    px = x0 + pad + (aw - nw) // 2
    py = y0 + pad + (ah - nh) // 2
    canvas.paste(rs, (px, py), rs)


def build_infographic():
    W, H = 3508, 2480
    # Warm museum dark belian background subtly textured with bg_menu
    bg = Image.open(os.path.join(ART, "Backgrounds", "bg_menu.jpg")).convert("RGB")
    bg = ImageOps.fit(bg, (W, H), Image.Resampling.LANCZOS)   # crop to fill, no stretching
    dark_overlay = Image.new("RGBA", (W, H), (22, 14, 9, 224))
    canvas = Image.alpha_composite(bg.convert("RGBA"), dark_overlay)
    d = ImageDraw.Draw(canvas)

    # Outer ornate museum gold double frame
    d.rounded_rectangle([44, 44, W - 44, H - 44], radius=34, outline=rgb("#E2A23B"), width=7)
    d.rounded_rectangle([62, 62, W - 62, H - 62], radius=26, outline=rgb("#8C6A3E"), width=3)

    # Fonts (Version 2 Cinzel Bold display + Plus Jakarta Sans + JetBrains Mono)
    f_hero = load_font("Cinzel-Bold.ttf", 84)
    f_sec = load_font("Cinzel-Bold.ttf", 40)
    f_card_t = load_font("Cinzel-Bold.ttf", 34)
    f_sub = load_font("PlusJakartaSans-SemiBold.ttf", 32)
    f_bold = load_font("PlusJakartaSans-SemiBold.ttf", 28)
    f_body = load_font("PlusJakartaSans-Regular.ttf", 26)
    f_small = load_font("PlusJakartaSans-Regular.ttf", 23)
    f_mono = load_font("JetBrainsMono-Medium.ttf", 24)
    f_mono_sm = load_font("JetBrainsMono-Medium.ttf", 21)

    # ================= HEADER BANNER =================
    d.rounded_rectangle([96, 92, W - 96, 392], radius=24, fill=rgb("#271910", 242), outline=rgb("#C99742"), width=4)
    paste_fit(canvas, os.path.join(ART, "UI", "crest.png"), (126, 118, 526, 366), pad=8)
    d = ImageDraw.Draw(canvas)

    d.text((575, 126), "THE LOST HERITAGE", font=f_hero, fill=rgb("#F6D58A"))
    d.text((578, 232), "2D Sarawak Cultural Heritage Puzzle-Escape Prototype  ·  Unity 6 LTS (Android Full-Screen Landscape)", font=f_sub, fill=rgb("#F4EADB"))
    d.text((578, 286), "Purpose: Raise secondary students' awareness of authentic Sarawak indigenous heritage through interactive exploration & timed puzzles.", font=f_body, fill=rgb("#E3D4BF"))

    # SDG 4.7 & Course Badges (top right of header)
    bx = W - 830  # wide enough for the package id line
    d.rounded_rectangle([bx, 122, W - 130, 210], radius=16, fill=rgb("#7A1F1A"), outline=rgb("#F6D58A"), width=3)
    d.text((bx + 30, 138), "UN SDG 4 · QUALITY EDUCATION", font=f_bold, fill=rgb("#F6D58A"))
    d.text((bx + 30, 174), "Target 4.7: Cultural Heritage & Global Citizenship", font=f_small, fill=rgb("#F4EADB"))

    d.rounded_rectangle([bx, 232, W - 130, 358], radius=16, fill=rgb("#332215"), outline=rgb("#8C6A3E"), width=3)
    d.text((bx + 30, 248), "TMT3123 GAME DESIGN & DEVELOPMENT", font=f_mono, fill=rgb("#E2A23B"))
    d.text((bx + 30, 286), "Team Silver Arrow  ·  FCSIT, UNIMAS", font=f_bold, fill=rgb("#F4EADB"))
    d.text((bx + 30, 322), "Sem 1 2026/2027  ·  com.silverarrow.lostheritage", font=f_mono_sm, fill=rgb("#E3D4BF"))

    # ================= ROW 1: STORY & CORE GAMEPLAY LOOP =================
    # Left panel: Story & Characters
    r1_y0, r1_y1 = 424, 924
    d.rounded_rectangle([96, r1_y0, 1320, r1_y1], radius=22, fill=rgb("#F4E6C8"), outline=rgb("#C9A15A"), width=5)
    d.text((134, r1_y0 + 26), "1. Storyline, Setting & Characters", font=f_sec, fill=rgb("#3A2418"))
    d.line([(134, r1_y0 + 86), (1282, r1_y0 + 86)], fill=rgb("#C9A15A"), width=3)

    story_copy = (
        "Just before closing time, a curious young visitor slips past a carved timber door marked "
        "\"Archive - Staff Only\" inside a Sarawak heritage museum. The heavy door locks behind her, "
        "gallery lamps dim to warm amber pools, and a torn Museum Journal reveals the rule of escape: "
        "\"The way out is revealed when the forgotten heritage is recognised.\""
    )
    cy = draw_wrapped(d, 134, r1_y0 + 106, story_copy, f_body, rgb("#3A2418"), 720, line_gap=10)
    cy = draw_wrapped(
        d, 134, cy + 16,
        "Guided by the kind Museum Guardian (who offers hints whenever asked), the player explores "
        "3 atmospheric exhibition halls, restores the journal, registers the Pua Kumbu & Terabai, "
        "awakens two golden emblems, and steps out into the Borneo rainforest sunrise.",
        f_small, rgb("#523522"), 720, line_gap=8,
    )
    # Explorer & Guardian portraits inside Story card
    d.rounded_rectangle([886, r1_y0 + 104, 1074, r1_y1 - 30], radius=16, fill=rgb("#2B1C12"), outline=rgb("#8C6A3E"), width=3)
    paste_fit(canvas, os.path.join(ART, "Characters", "player_idle.png"), (892, r1_y0 + 114, 1068, r1_y1 - 80), pad=4)
    d = ImageDraw.Draw(canvas)
    d.text((926, r1_y1 - 70), "Explorer", font=f_bold, fill=rgb("#F6D58A"))

    d.rounded_rectangle([1094, r1_y0 + 104, 1286, r1_y1 - 30], radius=16, fill=rgb("#2B1C12"), outline=rgb("#8C6A3E"), width=3)
    paste_fit(canvas, os.path.join(ART, "Characters", "guardian.png"), (1100, r1_y0 + 114, 1280, r1_y1 - 80), pad=4)
    d = ImageDraw.Draw(canvas)
    d.text((1128, r1_y1 - 70), "Guardian", font=f_bold, fill=rgb("#F6D58A"))

    # Right panel: 6-Step Core Gameplay Loop & Controls
    d.rounded_rectangle([1356, r1_y0, W - 96, r1_y1], radius=22, fill=rgb("#261910", 244), outline=rgb("#E2A23B"), width=4)
    d.text((1396, r1_y0 + 26), "2. Core Gameplay Loop, Controls & Adaptive Experience", font=f_sec, fill=rgb("#F6D58A"))
    d.line([(1396, r1_y0 + 86), (W - 134, r1_y0 + 86)], fill=rgb("#8C6A3E"), width=3)

    steps = [
        ("01", "Explore Room", "Hold ← → touch buttons\n(or A / D keys) along\n3840×1080 museum"),
        ("02", "Examine Clue", "Golden proximity glow\nunlocks clue & opens\ndisplay case"),
        ("03", "Timed Puzzle", "Solve unique cultural\nchallenge before the\n60s / 90s timer ends"),
        ("04", "Learn & Score", "Earn 500 + 5/s + 200\nbonus, level badge &\nDid You Know? card"),
        ("05", "Awaken Exit", "Register both artefacts\n(2/2) to light emblems\n& open stone door"),
        ("06", "Final Rank", "Watch 3-panel sunrise\noutro & claim Gold /\nSilver / Bronze rank"),
    ]
    sx0 = 1396
    box_w = 300
    gap = 33
    for i, (num, title, desc) in enumerate(steps):
        bx = sx0 + i * (box_w + gap)
        by0, by1 = r1_y0 + 112, r1_y0 + 364
        d.rounded_rectangle([bx, by0, bx + box_w, by1], radius=16, fill=rgb("#362417"), outline=rgb("#E2A23B"), width=3)
        d.rounded_rectangle([bx + 16, by0 + 16, bx + 80, by0 + 60], radius=10, fill=rgb("#E2A23B"))
        d.text((bx + 28, by0 + 22), num, font=f_mono, fill=rgb("#2A1A0E"))
        d.text((bx + 92, by0 + 21), title, font=f_bold, fill=rgb("#F6D58A"))
        d.multiline_text((bx + 18, by0 + 82), desc, font=f_small, fill=rgb("#F4EADB"), spacing=8)
        if i < len(steps) - 1:
            ax = bx + box_w + 5
            ay = (by0 + by1) // 2
            d.polygon([(ax, ay - 14), (ax + 22, ay), (ax, ay + 14)], fill=rgb("#E2A23B"))

    # Bottom UX highlights strip inside Loop panel (evenly sized inside 1978px panel width)
    ux_pills = [
        "Touch HUD: ← → + Interact",
        "Pause & Help (?) Stop Timer",
        "Offline Save (PlayerPrefs)",
        "13 Calm & Cute BGM & SFX",
    ]
    pill_w = 472
    pill_gap = 26
    ux_x = 1396
    for pill in ux_pills:
        d.rounded_rectangle([ux_x, r1_y1 - 92, ux_x + pill_w, r1_y1 - 30], radius=14, fill=rgb("#1A110B"), outline=rgb("#8C6A3E"), width=2)
        bb = d.textbbox((0, 0), pill, font=f_mono_sm)
        tw = bb[2] - bb[0]
        d.text((ux_x + (pill_w - tw) // 2, r1_y1 - 76), pill, font=f_mono_sm, fill=rgb("#F6D58A"))
        ux_x += pill_w + pill_gap

    # ================= ROW 2: 3 LEVELS, 2 ARTEFACTS & REWARDS =================
    r2_y0, r2_y1 = 956, 1596
    # 3 Level Cards + 1 Scoring/Rewards Card across full width
    cards_spec = [
        (
            96, 926, "Level 1 · Entrance Hall", "60s Timer · 0/2 Tracker · Archive Explorer",
            os.path.join(ART, "Objects", "journal.png"),
            "Clue: Old Wall Map reveals Textile & Shield wings.\n"
            "Puzzle: Restore 3 torn Museum Journal pages in chronological story order.\n"
            "Learning: Museums preserve both physical objects and the stories behind them.",
            "#4A2E1B",
        ),
        (
            954, 1784, "Level 2 · Textile Exhibition", "90s Timer · 1/2 Artefact · Master Weaver",
            os.path.join(ART, "Puzzles", "pua_motif.png"),
            "Clue: Exhibit Label explains the Iban ikat tie-dye weaving method.\n"
            "Puzzle: Solvable 3×3 Pua Kumbu sliding tile board with Weave Guide & Moves.\n"
            "Heritage: Authentic ceremonial Iban woven cloth carrying ancestral stories.",
            "#5C201B",
        ),
        (
            1812, 2642, "Level 3 · Craft & Shield Hall", "60s Timer · 2/2 Artefact · Shield Defender",
            os.path.join(ART, "Puzzles", "terabai_card.png"),
            "Clue: Wall Light Switch illuminates the darkened room with a golden spotlight.\n"
            "Puzzle: Clean 3-row Terabai Classification (Shape, Carving, Material — no decoys).\n"
            "Heritage: Pointed solid-wood Iban war shield carved with protective spirit motifs.",
            "#22382B",
        ),
    ]

    for x0, x1, title, meta, img_path, body_txt, hdr_hex in cards_spec:
        d.rounded_rectangle([x0, r2_y0, x1, r2_y1], radius=22, fill=rgb("#F4E6C8"), outline=rgb("#C9A15A"), width=5)
        d.rounded_rectangle([x0 + 4, r2_y0 + 4, x1 - 4, r2_y0 + 124], radius=18, fill=rgb(hdr_hex))
        d.text((x0 + 28, r2_y0 + 20), title, font=f_card_t, fill=rgb("#F6D58A"))
        d.text((x0 + 28, r2_y0 + 74), meta, font=f_mono_sm, fill=rgb("#F4EADB"))
        # Artefact thumbnail on left
        d.rounded_rectangle([x0 + 26, r2_y0 + 148, x0 + 250, r2_y0 + 402], radius=16, fill=rgb("#2A1C12"), outline=rgb("#C9A15A"), width=3)
        paste_fit(canvas, img_path, (x0 + 34, r2_y0 + 156, x0 + 242, r2_y0 + 394), pad=8)
        d = ImageDraw.Draw(canvas)
        # Wrapped bullet paragraphs on right
        cy = r2_y0 + 148
        for para in body_txt.split("\n"):
            cy = draw_wrapped(d, x0 + 272, cy, para, f_small, rgb("#3A2418"), (x1 - x0) - 298, line_gap=6)
            cy += 16
        # Bottom strip
        d.rounded_rectangle([x0 + 26, r2_y1 - 84, x1 - 26, r2_y1 - 24], radius=12, fill=rgb("#E8D4AE"), outline=rgb("#B08A55"), width=2)
        d.text((x0 + 44, r2_y1 - 70), "Zero Hints = Gold Badge   ·   Hint Used = Silver Badge", font=f_mono_sm, fill=rgb("#3A2418"))

    # 4th card on right: Scoring Formula, Heritage Keeper Medals & Replayability
    rx0, rx1 = 2670, W - 96
    d.rounded_rectangle([rx0, r2_y0, rx1, r2_y1], radius=22, fill=rgb("#271910", 246), outline=rgb("#E2A23B"), width=5)
    d.text((rx0 + 28, r2_y0 + 22), "Rewards & Mastery", font=f_card_t, fill=rgb("#F6D58A"))
    d.line([(rx0 + 28, r2_y0 + 76), (rx1 - 28, r2_y0 + 76)], fill=rgb("#8C6A3E"), width=3)
    # 3 Medals side by side
    for idx, (m_file, lbl, cut) in enumerate([
        ("medal_gold.png", "GOLD", "≥ 2,400"),
        ("medal_silver.png", "SILVER", "≥ 1,800"),
        ("medal_bronze.png", "BRONZE", "< 1,800"),
    ]):
        mx = rx0 + 26 + idx * 234
        paste_fit(canvas, os.path.join(ART, "UI", m_file), (mx, r2_y0 + 96, mx + 216, r2_y0 + 300), pad=4)
        d = ImageDraw.Draw(canvas)
        d.text((mx + 58, r2_y0 + 306), lbl, font=f_bold, fill=rgb("#F6D58A"))
        d.text((mx + 52, r2_y0 + 344), cut, font=f_mono_sm, fill=rgb("#E3D4BF"))

    d.rounded_rectangle([rx0 + 28, r2_y0 + 394, rx1 - 28, r2_y1 - 28], radius=16, fill=rgb("#382518"), outline=rgb("#C99742"), width=3)
    d.text((rx0 + 48, r2_y0 + 412), "Level Score Formula", font=f_bold, fill=rgb("#F6D58A"))
    d.text((rx0 + 48, r2_y0 + 452), "500 + (5 × sec left) + 200 clean", font=f_mono, fill=rgb("#F4EADB"))
    draw_wrapped(
        d, rx0 + 48, r2_y0 + 500,
        "Encourages speed, accuracy, and replayability via persistent Best Score tracking & Heritage Collection cards.",
        f_small, rgb("#E3D4BF"), (rx1 - rx0) - 96, line_gap=7,
    )

    # ================= ROW 3: TEAM SILVER ARROW ROLES (5 MEMBERS) =================
    r3_y0, r3_y1 = 1628, 2368
    d.rounded_rectangle([96, r3_y0, W - 96, r3_y1], radius=24, fill=rgb("#24170F", 244), outline=rgb("#E2A23B"), width=5)
    d.text((134, r3_y0 + 26), "3. Team Silver Arrow — Roles, Responsibilities & Technical Contributions", font=f_sec, fill=rgb("#F6D58A"))
    d.text((W - 890, r3_y0 + 40), "5-Member Agile Unity 6 Workflow · FCSIT, UNIMAS", font=f_mono, fill=rgb("#E3D4BF"))
    d.line([(134, r3_y0 + 92), (W - 134, r3_y0 + 92)], fill=rgb("#8C6A3E"), width=3)

    members = [
        (
            "M1 · TEAM LEAD",
            "Dayangku Siti Nurfatihah binti Awang Bungkong",
            "Matric: 103835",
            "Team Lead, Documentation & QA",
            "#8C1D18",
            [
                "• Project timeline & Agile milestone tracking",
                "• Updated GDD (Times New Roman 12pt, 1.5)",
                "• GDD-to-prototype continuity & QA testing",
                "• 3–5 min demo video script & final eLEAP pack",
            ],
        ),
        (
            "M2 · NARRATIVE",
            "Anastasia Jyntang Mau",
            "Matric: 103315",
            "Narrative, Research & Level Design",
            "#6B4423",
            [
                "• Scripted Content.cs text, intro & outro panels",
                "• Verified Pua Kumbu & Terabai museum facts",
                "• Tuned 60s / 90s / 60s timers & score cut-offs",
                "• Authored clues, Guardian hints & APA sources",
            ],
        ),
        (
            "M3 · GAMEPLAY",
            "Rosaliny Lisa anak Roza",
            "Matric: 106166",
            "Gameplay & Puzzle Programming",
            "#1F4732",
            [
                "• Core state & save loop (Game.cs, PlayerPrefs)",
                "• Explorer movement & proximity (Player.cs)",
                "• Timed Journal, Slide & Match puzzle logic",
                "• Unity 6 LTS IL2CPP ARM64/ARMv7 .apk build",
            ],
        ),
        (
            "M4 · UI & SYSTEMS",
            "Siti Nur Amira binti Zulkiply",
            "Matric: 107599",
            "UI & Systems Programming",
            "#3B526B",
            [
                "• Version 2 UI kit (UIKit.cs, ButtonInfo.cs)",
                "• Safe-area 4-corner HUD & responsive Expand",
                "• Menu, Help, Pause, Journal, Reward & Credits",
                "• Audio sliders & mute persistence (Sound.cs)",
            ],
        ),
        (
            "M5 · ART & AUDIO",
            "Muhammad Afiqhaziq bin Mohd Taufiq",
            "Matric: 105145",
            "Art, Audio & Accessibility",
            "#6E3B4B",
            [
                "• 58 museum sprites, crest & 23 UI icons",
                "• Explorer 6-frame walk cycle & Guardian art",
                "• 5 calm & cute .ogg BGM loops & 8 Foley SFX",
                "• Accessibility review, Infographic & raw_files.zip",
            ],
        ),
    ]

    mw = 626
    mgap = 28
    mx0 = 132
    my0, my1 = r3_y0 + 118, r3_y1 - 36
    for i, (tag, name, matric, role, accent, bullets) in enumerate(members):
        cx0 = mx0 + i * (mw + mgap)
        d.rounded_rectangle([cx0, my0, cx0 + mw, my1], radius=18, fill=rgb("#F4E6C8"), outline=rgb("#C9A15A"), width=4)
        # Colored top role ribbon
        d.rounded_rectangle([cx0 + 4, my0 + 4, cx0 + mw - 4, my0 + 58], radius=14, fill=rgb(accent))
        d.text((cx0 + 22, my0 + 16), tag, font=f_mono_sm, fill=rgb("#F6D58A"))
        d.text((cx0 + mw - 210, my0 + 16), matric, font=f_mono_sm, fill=rgb("#F4EADB"))

        cy = draw_wrapped(d, cx0 + 22, my0 + 74, name, f_card_t, rgb("#2A1A0E"), mw - 44, line_gap=16)
        d.rounded_rectangle([cx0 + 22, cy + 14, cx0 + mw - 22, cy + 60], radius=10, fill=rgb("#E6D2AC"), outline=rgb("#B08A55"), width=2)
        d.text((cx0 + 34, cy + 22), role, font=f_bold, fill=rgb(accent))
        cy += 80
        for b in bullets:
            cy = draw_wrapped(d, cx0 + 22, cy, b, f_small, rgb("#3A2418"), mw - 44, line_gap=6)
            cy += 12

    # Footer bar
    d.text((96, H - 92), "The Lost Heritage  ·  Team Silver Arrow (UNIMAS FCSIT TMT3123)  ·  Shared Responsibility: All 5 members contributed heritage research, playtesting & AI verification.", font=f_mono_sm, fill=rgb("#E3D4BF"))

    png_path = os.path.join(OUT_DIR, "SilverArrow_Team_Roles_Infographic.png")
    pdf_path = os.path.join(OUT_DIR, "SilverArrow_Team_Roles_Infographic.pdf")
    rgb_out = canvas.convert("RGB")
    rgb_out.save(png_path, "PNG", dpi=(300, 300), optimize=True)
    rgb_out.save(pdf_path, "PDF", resolution=300.0)
    print(f"Saved Infographic PNG ({os.path.getsize(png_path)} bytes) and PDF ({os.path.getsize(pdf_path)} bytes)")


if __name__ == "__main__":
    build_infographic()
