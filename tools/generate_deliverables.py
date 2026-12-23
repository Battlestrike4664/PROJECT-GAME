"""
Generates the TMT3123 Final Submission Package for Team Silver Arrow:
  01_FCSIT_Cover_Page/FCSIT_Cover_Page_SilverArrow.docx + .pdf (official UNIMAS FCSIT cover sheet)
  02_Updated_GDD_and_Infographic/SilverArrow_TheLostHeritage_Updated_GDD.pdf (+ .md)
  03_Android_APK/APK_QA_Verification_Checklist.md
  04_Raw_Files/raw_files.zip + ASSET_CREDITS_AND_LICENCES.csv
  05_Demo_Video_Guide/Demo_Video_Recording_Script_4m30s.pdf (+ .md)
  06_AI_Acknowledgement/Acknowledgement_of_AI_Use_SilverArrow.pdf (+ .md)
  07_Presentation_and_Rubric_Master_Guide/TMT3123_Presentation_and_Rubric_Master_Guide.pdf (+ .md)

The Updated GDD body uses Times New Roman 12 pt with 1.5 line spacing (18 pt leading),
with the official 1-page UNIMAS FCSIT cover sheet attached at Page 1.
"""
import csv
import os
import shutil
import subprocess
import tempfile
import zipfile
import fitz
from reportlab.lib import colors
from reportlab.lib.enums import TA_CENTER, TA_JUSTIFY, TA_LEFT
from reportlab.lib.pagesizes import A4
from reportlab.lib.styles import ParagraphStyle
from reportlab.lib.units import cm
from reportlab.pdfbase import pdfmetrics
from reportlab.pdfbase.pdfmetrics import registerFontFamily
from reportlab.pdfbase.ttfonts import TTFont
from reportlab.platypus import (
    Image as RLImage,
    KeepTogether,
    PageBreak,
    Paragraph,
    SimpleDocTemplate,
    Spacer,
    Table,
    TableStyle,
)

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
UNITY_PROJ = os.path.join(ROOT, "TheLostHeritage")
DELIV = os.path.join(ROOT, "Deliverables")
SHOTS = os.path.join(DELIV, "Screenshots")
INFO_PNG = os.path.join(DELIV, "02_Updated_GDD_and_Infographic", "SilverArrow_Team_Roles_Infographic.png")
COVER_DOCX = os.path.join(DELIV, "01_FCSIT_Cover_Page", "FCSIT_Cover_Page_SilverArrow.docx")
COVER_PDF = os.path.join(DELIV, "01_FCSIT_Cover_Page", "FCSIT_Cover_Page_SilverArrow.pdf")

for sub in [
    "01_FCSIT_Cover_Page",
    "02_Updated_GDD_and_Infographic",
    "03_Android_APK",
    "04_Raw_Files",
    "05_Demo_Video_Guide",
    "06_AI_Acknowledgement",
    "07_Presentation_and_Rubric_Master_Guide",
]:
    os.makedirs(os.path.join(DELIV, sub), exist_ok=True)

# Register Windows Times New Roman TTF for full UTF-8 support and exact 12 pt / 1.5 spacing compliance
WIN_FONTS = r"C:\Windows\Fonts"
pdfmetrics.registerFont(TTFont("TNR", os.path.join(WIN_FONTS, "times.ttf")))
pdfmetrics.registerFont(TTFont("TNR-Bold", os.path.join(WIN_FONTS, "timesbd.ttf")))
pdfmetrics.registerFont(TTFont("TNR-Italic", os.path.join(WIN_FONTS, "timesi.ttf")))
pdfmetrics.registerFont(TTFont("TNR-BoldItalic", os.path.join(WIN_FONTS, "timesbi.ttf")))
registerFontFamily("TNR", normal="TNR", bold="TNR-Bold", italic="TNR-Italic", boldItalic="TNR-BoldItalic")

C_DARK = colors.HexColor("#2A1A0E")
C_GOLD = colors.HexColor("#C99742")
C_RED = colors.HexColor("#7A1F1A")
C_CREAM = colors.HexColor("#F8F1E3")
C_LIGHT = colors.HexColor("#FBF8F1")
C_GRAY = colors.HexColor("#555555")
C_BORDER = colors.HexColor("#B89B6A")

MEMBERS = [
    ("Dayangku Siti Nurfatihah binti Awang Bungkong", "103835", "M1: Team Lead, Documentation & QA"),
    ("Anastasia Jyntang Mau", "103315", "M2: Narrative, Heritage Research & Level Design"),
    ("Rosaliny Lisa anak Roza", "106166", "M3: Gameplay Programmer"),
    ("Siti Nur Amira binti Zulkiply", "107599", "M4: UI & Systems Programmer"),
    ("Muhammad Afiqhaziq bin Mohd Taufiq", "105145", "M5: Art & Audio"),
]


def make_styles():
    return {
        "title": ParagraphStyle("Title", fontName="TNR-Bold", fontSize=17, leading=23, alignment=TA_CENTER, textColor=C_DARK, spaceAfter=6),
        "subtitle": ParagraphStyle("Subtitle", fontName="TNR-Italic", fontSize=12, leading=18, alignment=TA_CENTER, textColor=C_GRAY, spaceAfter=10),
        "h1": ParagraphStyle("H1", fontName="TNR-Bold", fontSize=14, leading=21, textColor=C_RED, spaceBefore=14, spaceAfter=6, keepWithNext=True),
        "h2": ParagraphStyle("H2", fontName="TNR-Bold", fontSize=12, leading=18, textColor=C_DARK, spaceBefore=10, spaceAfter=4, keepWithNext=True),
        "body": ParagraphStyle("Body", fontName="TNR", fontSize=12, leading=18, alignment=TA_JUSTIFY, textColor=colors.black, spaceAfter=6),
        "body_left": ParagraphStyle("BodyLeft", fontName="TNR", fontSize=12, leading=18, alignment=TA_LEFT, textColor=colors.black, spaceAfter=5),
        "bullet": ParagraphStyle("Bullet", fontName="TNR", fontSize=12, leading=18, leftIndent=18, firstLineIndent=-10, spaceAfter=4, textColor=colors.black),
        "caption": ParagraphStyle("Caption", fontName="TNR-Italic", fontSize=10.5, leading=14, alignment=TA_CENTER, textColor=C_GRAY, spaceBefore=4, spaceAfter=10),
        "tbl_hdr": ParagraphStyle("TblHdr", fontName="TNR-Bold", fontSize=10.5, leading=14, textColor=colors.white),
        "tbl_cell": ParagraphStyle("TblCell", fontName="TNR", fontSize=10.5, leading=14.5, textColor=colors.black),
        "tbl_bold": ParagraphStyle("TblBold", fontName="TNR-Bold", fontSize=10.5, leading=14.5, textColor=C_DARK),
        "small": ParagraphStyle("Small", fontName="TNR", fontSize=10, leading=14, alignment=TA_JUSTIFY, textColor=colors.black, spaceAfter=4),
    }


ST = make_styles()


def styled_table(headers, rows, col_widths, vpad=5):
    data = [[Paragraph(h, ST["tbl_hdr"]) for h in headers]]
    for row in rows:
        data.append([Paragraph(str(c), ST["tbl_cell"]) for c in row])
    t = Table(data, colWidths=col_widths, repeatRows=1)
    t.setStyle(TableStyle([
        ("BACKGROUND", (0, 0), (-1, 0), C_DARK),
        ("ROWBACKGROUNDS", (0, 1), (-1, -1), [colors.white, C_LIGHT]),
        ("GRID", (0, 0), (-1, -1), 0.5, C_BORDER),
        ("VALIGN", (0, 0), (-1, -1), "TOP"),
        ("LEFTPADDING", (0, 0), (-1, -1), 6),
        ("RIGHTPADDING", (0, 0), (-1, -1), 6),
        ("TOPPADDING", (0, 0), (-1, -1), vpad),
        ("BOTTOMPADDING", (0, 0), (-1, -1), vpad),
    ]))
    return t


def add_header_footer(header_text, page_offset=0):
    def draw(canvas, doc):
        canvas.saveState()
        canvas.setFont("TNR-Italic", 9)
        canvas.setFillColor(C_GRAY)
        shown_page = doc.page + page_offset
        if doc.page > 1:
            canvas.drawString(2.2 * cm, A4[1] - 1.4 * cm, header_text)
            canvas.line(2.2 * cm, A4[1] - 1.55 * cm, A4[0] - 2.2 * cm, A4[1] - 1.55 * cm)
        canvas.drawRightString(A4[0] - 2.2 * cm, 1.3 * cm, f"Page {shown_page}")
        canvas.drawString(2.2 * cm, 1.3 * cm, "Team Silver Arrow · TMT3123 Sem 1 2026/2027 · FCSIT, UNIMAS")
        canvas.restoreState()
    return draw


PDF_IMG_CACHE = tempfile.mkdtemp(prefix="lost_heritage_pdf_")


def img_flowable(path, max_w_cm=15.8, max_h_cm=9.0):
    from PIL import Image as PILImage
    base = os.path.splitext(os.path.basename(path))[0]
    cached = os.path.join(PDF_IMG_CACHE, f"{base}_{int(max_w_cm * 10)}.jpg")
    with PILImage.open(path) as im:
        iw, ih = im.size
        max_px = 2100 if max_w_cm > 12.0 else 1280
        if iw > max_px:
            nh = int(round(ih * (max_px / iw)))
            im = im.resize((max_px, nh), PILImage.Resampling.LANCZOS)
        im.convert("RGB").save(cached, "JPEG", quality=88, optimize=True)
    aspect = iw / ih
    w = max_w_cm * cm
    h = w / aspect
    if h > max_h_cm * cm:
        h = max_h_cm * cm
        w = h * aspect
    return RLImage(cached, width=w, height=h)


def screenshot_pair(left_file, left_cap, right_file, right_cap):
    p1 = os.path.join(SHOTS, left_file)
    p2 = os.path.join(SHOTS, right_file)
    im1 = img_flowable(p1, 7.8, 4.6)
    im2 = img_flowable(p2, 7.8, 4.6)
    tbl = Table(
        [[im1, im2], [Paragraph(left_cap, ST["caption"]), Paragraph(right_cap, ST["caption"])]],
        colWidths=[8.1 * cm, 8.1 * cm],
    )
    tbl.setStyle(TableStyle([
        ("ALIGN", (0, 0), (-1, -1), "CENTER"),
        ("VALIGN", (0, 0), (-1, -1), "TOP"),
        ("LEFTPADDING", (0, 0), (-1, -1), 3),
        ("RIGHTPADDING", (0, 0), (-1, -1), 3),
        ("TOPPADDING", (0, 0), (-1, -1), 2),
        ("BOTTOMPADDING", (0, 0), (-1, -1), 2),
    ]))
    return KeepTogether([tbl, Spacer(1, 4)])


# ==============================================================================
# 1. OFFICIAL UNIMAS FCSIT ASSIGNMENT COVER SHEET (.docx -> 1-page .pdf)
# ==============================================================================
def ensure_official_cover_pdf():
    """Exports FCSIT_Cover_Page_SilverArrow.docx to FCSIT_Cover_Page_SilverArrow.pdf via Word if updated."""
    if os.path.exists(COVER_DOCX):
        need_export = (
            not os.path.exists(COVER_PDF)
            or os.path.getmtime(COVER_DOCX) > os.path.getmtime(COVER_PDF)
        )
        if need_export:
            ps_script = f"""
$ErrorActionPreference = 'Stop'
$word = New-Object -ComObject Word.Application
$word.Visible = $false
$word.DisplayAlerts = 0
try {{
    $doc = $word.Documents.Open('{COVER_DOCX}', $false, $true)
    $doc.ExportAsFixedFormat('{COVER_PDF}', 17)
    $doc.Close($false)
}} finally {{
    $word.Quit()
}}
"""
            subprocess.run(["powershell", "-NoProfile", "-Command", ps_script], check=True)
    if not os.path.exists(COVER_PDF):
        raise FileNotFoundError(f"Official cover page PDF not found at {COVER_PDF}")
    with fitz.open(COVER_PDF) as cdoc:
        if len(cdoc) != 1:
            raise RuntimeError(f"Expected 1-page cover sheet, got {len(cdoc)} pages in {COVER_PDF}")
    print("Verified official 1-page FCSIT cover sheet:", COVER_PDF)


# ==============================================================================
# 2. UPDATED GAME DESIGN DOCUMENT (Times New Roman 12pt, 1.5 Line Spacing)
# ==============================================================================
def generate_updated_gdd():
    out_pdf = os.path.join(DELIV, "02_Updated_GDD_and_Infographic", "SilverArrow_TheLostHeritage_Updated_GDD.pdf")
    out_md = os.path.join(DELIV, "02_Updated_GDD_and_Infographic", "SilverArrow_TheLostHeritage_Updated_GDD.md")

    el = []
    # Body starts on Page 2 because Page 1 is the attached official UNIMAS FCSIT Cover Sheet.
    el.append(Paragraph("UPDATED GAME DESIGN DOCUMENT (VERSION 2.0)", ST["title"]))
    el.append(Paragraph("The Lost Heritage: Sarawak Cultural Heritage 2D Mobile Puzzle-Escape Game", ST["subtitle"]))
    el.append(Paragraph("Team Silver Arrow · FCSIT, Universiti Malaysia Sarawak (UNIMAS) · December 2026", ST["caption"]))

    el.append(Paragraph("1. Executive Summary", ST["h1"]))
    el.append(Paragraph(
        "<b>The Lost Heritage</b> is a 2D side-scrolling puzzle-escape mobile game built in "
        "<b>Unity 6 LTS (6000.0.84f1)</b> with C# for landscape Android phones. We designed it for secondary school "
        "students who often walk past static museum posters without reading them. The player controls a curious "
        "young visitor who slips through a door marked <i>Archive - Staff Only</i> in a Sarawak heritage museum just "
        "before closing time. The door locks from the outside, the gallery lights dim, and a torn Museum Journal on a "
        "wooden stand sets the condition for getting out: <i>\"The way out is revealed when the forgotten heritage is recognised.\"</i>",
        ST["body"],
    ))
    el.append(Paragraph(
        "To unlock the exit, the player walks across three museum rooms, checks clues on the walls to open locked "
        "display cases, puts the torn journal back in order (Level 1), and registers two real Sarawak Iban heritage "
        "items: the <b>Pua Kumbu</b> woven textile (Level 2) and the carved wooden <b>Terabai</b> war shield (Level 3). "
        "Version 2.0 turns our Assignment 1 concept into a complete Android build with a 3-panel intro, puzzle timers "
        "(60 s, 90 s, and 60 s), a clear speed-and-accuracy score calculation, Gold and Silver room badges, Help (?) "
        "tips from the Museum Guardian that pause the clock, offline Save and Continue through <i>PlayerPrefs</i>, "
        "an animated Secret Exit Chamber, a 3-panel sunrise outro, and a final <b>Heritage Keeper</b> reward screen.",
        ST["body"],
    ))

    el.append(Paragraph("2. Introduction & UN SDG 4 Alignment", ST["h1"]))
    el.append(Paragraph(
        "<b>Purpose Statement:</b> Many teenagers in Malaysia recognize global pop culture easily but know very little "
        "about Sarawak's own traditional crafts. <i>The Lost Heritage</i> gives secondary school students an interactive "
        "reason to look closely at two real Iban heritage artefacts, the Pua Kumbu textile and the Terabai war shield, "
        "in order to solve each room and escape the archive.",
        ST["body"],
    ))
    el.append(Paragraph(
        "<b>UN SDG 4 (Quality Education, Target 4.7):</b> Target 4.7 encourages schools and educators to help learners "
        "value cultural diversity and local heritage. Instead of asking students to memorise long paragraphs, our game "
        "connects verified facts from the Sarawak Museum Department and UNIMAS theses directly to puzzle clues and short "
        "<i>Did You Know?</i> journal cards. Players who want a Gold rank have a natural reason to replay the three rooms "
        "without hints or mistakes.",
        ST["body"],
    ))

    el.append(Paragraph("3. Game Overview & Changes Since Assignment 1", ST["h1"]))
    el.append(Paragraph(
        "To keep clear continuity from our first proposal (Rubric Criterion 8), Table 1 lists what changed between our "
        "Assignment 1 GDD, our early web layout test in Google AI Studio (<i>the-lost-heritage.ai.studio</i>), and the "
        "final Unity 6 Android APK.",
        ST["body"],
    ))
    el.append(styled_table(
        ["Area", "Original GDD (Assignment 1)", "Final Unity 6 Build (v2.0)", "Why We Changed It"],
        [
            ["Engine & Build", "2D Android concept", "Unity 6 LTS (6000.0.84f1), Built-In 2D, Android IL2CPP ARM64 + ARMv7 full-screen APK", "Runs smoothly at 60 FPS on both older 32-bit and current 64-bit Android phones."],
            ["Intro & Outro", "Static storyboard panels", "3-panel Intro and 3-panel sunrise Outro with caption fade, Back, Next, and Skip buttons", "Matches our AI Studio layout test and frames the start and ending clearly."],
            ["Puzzle Timers", "Untimed rooms", "Countdown timers (60 s / 90 s / 60 s) that freeze whenever Help (?) or Pause is open", "Adds light urgency and replay value without forcing a harsh Game Over screen."],
            ["Slide & Shield Puzzles", "Standard 3x3 slide and multi-choice match", "6–10 move solvable 3x3 slide with tile number toggle; clean 3-row Terabai match with no decoy labels", "Keeps puzzle difficulty fair for secondary students and keeps touch buttons large on 6-inch screens."],
            ["Scoring & Ranks", "Artefacts 0/2 counter only", "Points = 500 + 5 x (seconds left) + 200 no-mistake bonus; Gold/Silver badges; Gold/Silver/Bronze final medal", "Rewards careful reading and gives players a clear target score to beat."],
            ["Save System", "Single-session play", "Offline PlayerPrefs save for current room, score, badges, Best Score, and audio sliders", "Meets the Save/Continue and Restart Game requirements even without internet access."],
        ],
        [2.7 * cm, 3.5 * cm, 5.3 * cm, 4.9 * cm],
    ))
    el.append(Spacer(1, 6))

    el.append(Paragraph("4. Storyline, Setting & Cultural Accuracy", ST["h1"]))
    el.append(Paragraph(
        "Our story mixes a simple fictional hook with accurate Sarawak cultural facts. The locked museum archive, "
        "the friendly Museum Guardian, and the stone door with glowing medallions are fictional parts added to build "
        "a puzzle adventure. The two heritage items players study and register, however, are real Iban cultural "
        "artefacts checked against museum records and academic papers:",
        ST["body"],
    ))
    el.append(Paragraph(
        "• <b>Pua Kumbu (Level 2, Artefact 1 of 2):</b> A traditional handwoven Iban cotton cloth dyed using the "
        "<i>ikat</i> tie-dye method before weaving. Its symmetrical diamond patterns and curling vine motifs carry "
        "ceremonial meaning and community history (Jabu, 1989; Kiyai, 2025; Sarawak Museum Department).",
        ST["bullet"],
    ))
    el.append(Paragraph(
        "• <b>Terabai (Level 3, Artefact 2 of 2):</b> A traditional Iban war shield carved from a single piece of solid "
        "wood. It has a long six-sided body tapering to pointed top and bottom ends, painted with bold spirit motifs "
        "(<i>ukir</i>) meant to protect the warrior (Alexander, 2016; Muzium Negara).",
        ST["bullet"],
    ))

    el.append(Paragraph("5. Required Course Features Checklist", ST["h1"]))
    el.append(Paragraph(
        "Table 2 maps all 10 required game components from the TMT3123 Project Prototype question sheet to the "
        "actual screens and C# scripts in our Android build.",
        ST["body"],
    ))
    el.append(styled_table(
        ["#", "Required Component", "What Is Implemented in the APK", "Main C# Script(s)"],
        [
            ["1", "Game Information Screen", "Story goal and rules in How to Play; full team list, matric IDs, academic sources, and AI credits in Credits.", "Content.cs, MenuScreen.cs, CreditsScreen.cs"],
            ["2", "Game Icon", "Custom Sarawak museum, Pua Kumbu, and Terabai launcher icon set in Unity Player Settings.", "Art/Icons/icon.png (Player Settings)"],
            ["3", "Front-End Screen", "Night museum exterior, gold crest, Cinzel title, START, save-aware CONTINUE, mute button, and Best Score.", "MenuScreen.cs, Game.cs"],
            ["4", "Shell Screen", "Main menu hub, Settings popup (0–100% Music and SFX sliders, Restart Game), and in-game Pause menu.", "MenuScreen.cs, LevelScreen.cs, Sound.cs"],
            ["5", "Instructions Screen", "4-step How to Play window covering story objective, touch and keyboard controls, timers, scoring, and badges.", "MenuScreen.cs, Content.cs"],
            ["6", "Gameplay Screen (L1)", "3840x1080 Entrance Hall, 6-frame walking explorer, Guardian, Map Summary popup, background music, SFX, and HUD.", "LevelScreen.cs, Player.cs, MapSummaryModal.cs"],
            ["7", "Level Results Screen", "Shows room score, time taken, hints used, Gold or Silver badge, artefacts x/2, total score, and Did You Know? card.", "LevelScreen.cs (ShowResults)"],
            ["8", "Game Levels (at least 3)", "3 separate halls and puzzles: L1 Journal Order (60 s), L2 Pua Kumbu 3x3 Slide (90 s), L3 Terabai Match (60 s).", "JournalPuzzle.cs, SlidePuzzle.cs, MatchPuzzle.cs"],
            ["9", "Feedback & Rewards", "Gold exhibit highlights, red flash and shake on mistakes, audio cues, 3 level badges, Gold/Silver/Bronze medals, and collection cards.", "LevelScreen.cs, PuzzleBase.cs, RewardScreen.cs"],
            ["10", "Help Button (?)", "Top-right ? button on the HUD and inside every puzzle window; pauses the timer and offers a Guardian hint.", "LevelScreen.cs (OpenHelp), PuzzleBase.cs"],
        ],
        [0.8 * cm, 3.3 * cm, 7.6 * cm, 4.7 * cm],
    ))

    el.append(Spacer(1, 6))
    el.append(Paragraph("6. Room Layout, Level Progression & Scoring", ST["h1"]))
    el.append(Paragraph(
        "Each museum hall measures <b>38.4 x 10.8 world units</b> (drawn from 3840 x 1080 pixel background art at "
        "100 pixels per unit) with a flat wooden floor at <i>y = 1.2</i>. The 2D camera follows the player left and "
        "right and stops cleanly at the room edges. All three rooms share a clear left-to-right layout stored on the "
        "<i>MuseumRoom</i> component: the player starts near <i>x = 1.5</i>, the Museum Guardian stands at <i>x = 5.5</i>, "
        "the room clue sits at <i>x = 15.5</i>, and the locked display case stands at <i>x = 31.0</i>. Walking within "
        "2.6 units of an object lights up a gold glow behind it, turns its floating sign gold and tappable, and updates "
        "the bottom-right button to <i>Need a Hint?</i>, <i>Examine</i>, or <i>Play Puzzle</i>. If the next objective is "
        "off screen, <i>ExhibitMarker.cs</i> pins a small directional arrow at the edge of the display.",
        ST["body"],
    ))
    el.append(styled_table(
        ["Level & Hall", "Room Clue (x = 15.5)", "Timed Puzzle (x = 31.0)", "Timer", "Artefacts", "Room Badge"],
        [
            ["Level 1: Entrance Hall", "Old Wall Map (opens Map Summary diagram of the two museum wings)", "Restore the Museum Journal: tap 3 torn pages in the right story order.", "60 s", "0 / 2 (clue)", "Gold / Silver Archive Explorer"],
            ["Level 2: Textile Exhibition", "Exhibit Label (explains Iban ikat tie-dye weaving)", "Restore the Pua Kumbu: 3x3 sliding tile puzzle (6–10 moves from solved) with Weave Guide.", "90 s", "1 / 2", "Gold / Silver Master Weaver"],
            ["Level 3: Craft & Shield Hall", "Wall Switch (turns on the gallery spotlight)", "Classify the Terabai: match Shape, Carving, and Material to 3 shuffled trait cards.", "60 s", "2 / 2", "Gold / Silver Shield Defender"],
        ],
        [3.0 * cm, 3.0 * cm, 4.3 * cm, 1.55 * cm, 1.95 * cm, 2.6 * cm],
    ))
    el.append(Spacer(1, 6))

    el.append(Paragraph("6.1 Timer Rules and Score Formula", ST["h2"]))
    el.append(Paragraph(
        "All three puzzles share the base timer and scoring code in <i>PuzzleBase.cs</i>. During the last 10 seconds, "
        "the timer text turns red (#C9342C) and plays a quiet clock tick once per second (<i>tick.ogg</i>). Opening "
        "Help (?) or Pause stops the countdown right away so players can read without losing points. If the timer hits "
        "0 seconds, the puzzle closes with a short retry prompt, adds one mistake to <i>MistakesThisLevel</i>, and lets "
        "the player try again immediately instead of resetting the whole game. When a puzzle is solved:",
        ST["body"],
    ))
    el.append(Paragraph(
        "<b>Level Points = 500 (base) + 5 x (whole seconds left) + 200 (if MistakesThisLevel == 0)</b>",
        ParagraphStyle("Eq", fontName="TNR-Bold", fontSize=12, leading=18, alignment=TA_CENTER, textColor=C_RED, spaceBefore=4, spaceAfter=6),
    ))
    el.append(Paragraph(
        "<b>Score Check:</b> If a player finishes all three puzzles cleanly with 41 s, 52 s, and 39 s left on the clock, "
        "they score 905 + 960 + 895 = <b>2,760 points</b>, which beats the 2,400-point cutoff for the Gold Heritage Keeper "
        "medal. A player who takes a little longer and makes one mistake typically finishes around 1,950 to 2,250 points "
        "(Silver medal, 1,800 or above). Anyone who completes all three halls earns at least the Bronze medal (below 1,800) "
        "and can replay to chase all three Gold room badges and a higher Best Score.",
        ST["body"],
    ))

    el.append(Paragraph("7. Characters, Visual Style & Audio", ST["h1"]))
    el.append(Paragraph(
        "Our interface uses a warm Sarawak timber-and-parchment palette: Belian Wood (<i>#2B1911</i>), Pua Kumbu Red "
        "(<i>#8C1D18</i>), Lamplight Gold (<i>#D9A441</i>), Parchment Cream (<i>#F5EBD6</i>), Rainforest Green "
        "(<i>#1F4732</i>), and Urgency Red (<i>#C9342C</i>). Text is rendered with three SIL Open Font License fonts: "
        "<i>Cinzel Bold</i> for museum titles, <i>Plus Jakarta Sans</i> for body text and clues, and <i>JetBrains Mono</i> "
        "for timers and counters. All 58 sprites, including the museum night exterior, gold crest, 23 UI icons, the "
        "explorer's idle sprite and 6-frame walk animation, and the Museum Guardian in his green uniform and woven sash, "
        "sit under Unity's <i>Resources/</i> folder.",
        ST["body"],
    ))
    el.append(Paragraph(
        "<i>Sound.cs</i> handles <b>13 custom Ogg Vorbis (.ogg) audio files</b>. Five are calm, looping background tracks "
        "written to fit a quiet heritage museum without distracting players while they think: a gentle 3/4 music-box waltz "
        "on the menu (<i>menu.ogg</i>), kalimba and felt piano in the Entrance Hall (<i>level_1.ogg</i>), kalimba and "
        "ocarina in the Textile Hall (<i>level_2.ogg</i>), soft piano and celesta bells in the Shield Hall "
        "(<i>level_3.ogg</i>), and a bright music-box and ocarina tune for the sunrise ending (<i>ending.ogg</i>). "
        "The remaining eight clips are short sound effects (<i>tap, page, slide, success, wrong, door, tick, reward</i>). "
        "Players can adjust Music and SFX volume separately from 0% to 100% or mute all audio at any time.",
        ST["body"],
    ))

    el.append(PageBreak())
    el.append(Paragraph("8. User Interface (UI) & Prototype Screenshots", ST["h1"]))
    el.append(Paragraph(
        "All menus, HUD bars, and puzzle windows are built in code through <i>UIKit.cs</i> on a 1920 x 1080 reference "
        "canvas set to <i>CanvasScaler.ScreenMatchMode.Expand</i>, paired with <i>Screen.safeArea</i> padding so buttons "
        "never hide behind phone camera notches. Short speech feedback renders on its own <i>Speech Canvas</i> (Sorting "
        "Order 33, above the Puzzle Canvas at Order 30) so hints and error messages stay readable when a puzzle window is "
        "open. Figures 1 to 16 are direct 1920 x 1080 captures from our Unity 6.0 LTS build.",
        ST["body"],
    ))

    el.append(screenshot_pair("01_main_menu.png", "Figure 1: Main Menu (Front-End & Shell) with crest, Continue, and Best Score.", "03_how_to_play_modal.png", "Figure 2: How to Play popup showing story goal, controls, and scoring rules."))
    el.append(screenshot_pair("04_intro_panel_1.png", "Figure 3: Intro Panel 1 - Past the Staff Door.", "06_intro_panel_3.png", "Figure 4: Intro Panel 3 - The Torn Journal setting the escape rule."))
    el.append(screenshot_pair("07_level1_entrance_hall.png", "Figure 5: Level 1 Entrance Hall with explorer, Guardian, glowing map, and HUD.", "07b_level1_map_summary.png", "Figure 6: Level 1 Map Summary popup marking the Textile and Craft & Shield wings."))
    el.append(PageBreak())
    el.append(screenshot_pair("08_level1_journal_puzzle.png", "Figure 7: Level 1 Journal Puzzle (60 s timer, Help, and Pause).", "09_level1_results.png", "Figure 8: Level 1 Results screen with score breakdown, badge, and Did You Know? card."))
    el.append(screenshot_pair("10_level2_textile_room.png", "Figure 9: Level 2 Textile Exhibition after reading the Exhibit Label.", "11_level2_slide_puzzle.png", "Figure 10: Level 2 Pua Kumbu 3x3 Slide Puzzle (90 s) with Weave Guide and Moves counter."))
    el.append(screenshot_pair("12_level3_shield_lit.png", "Figure 11: Level 3 Craft & Shield Hall after flipping the Wall Switch spotlight.", "13_level3_terabai_puzzle.png", "Figure 12: Level 3 Terabai 3-row matching puzzle (no decoy cards, 60 s timer)."))
    el.append(screenshot_pair("14_museum_journal.png", "Figure 13: Museum Journal showing 2/2 registered artefacts and heritage fact cards.", "15_secret_exit_chamber.png", "Figure 14: Secret Exit Chamber with lit Pua Kumbu and Terabai medallions."))
    el.append(screenshot_pair("19_final_reward_screen.png", "Figure 15: Final Heritage Keeper Reward screen (Gold Medal, stats, badges, and collection).", "20_credits_screen.png", "Figure 16: Scrollable Credits screen listing team roles, references, and AI disclosure."))

    el.append(Spacer(1, 6))
    el.append(Paragraph("9. Technical Architecture & Android Build Settings", ST["h1"]))
    el.append(Paragraph(
        "The project runs inside a single Unity scene (<i>SampleScene.unity</i>) powered by <b>21 runtime C# scripts</b> "
        "in the <i>LostHeritage</i> namespace, grouped into five folders: <i>Core/</i> (Game, Content, Sound, Art), "
        "<i>UI/</i> (UIKit, ButtonInfo, HoldButton, ExhibitMarker, MapSummaryModal), <i>Gameplay/</i> (MuseumRoom, Player), "
        "<i>Screens/</i> (MenuScreen, StoryScreen, LevelScreen, EndingScreen, RewardScreen, CreditsScreen), and "
        "<i>Puzzles/</i> (PuzzleBase, JournalPuzzle, SlidePuzzle, MatchPuzzle), alongside three Unity Editor helper tools "
        "in <i>Editor/</i>. <i>Game.Boot()</i> starts automatically via <i>[RuntimeInitializeOnLoadMethod]</i>, while all "
        "dialogue, heritage facts, and timer settings stay in one file (<i>Content.cs</i>) for easy checking and editing.",
        ST["body"],
    ))
    el.append(styled_table(
        ["Build Setting", "Configured Value"],
        [
            ["Engine & Scripting", "Unity 6.0 LTS (6000.0.84f1), Built-In 2D Render Pipeline, C# (.NET Standard 2.1), uGUI"],
            ["Platform & Package ID", "Android (.apk) · com.silverarrow.lostheritage · Version 2.0.0 (Version Code 2)"],
            ["Backend & CPU Targets", "IL2CPP compiled for both ARM64 (64-bit devices) and ARMv7 (older 32-bit phones)"],
            ["Screen & Safe Area", "Full-Screen Landscape Left (1920x1080 Expand CanvasScaler + Screen.safeArea notch insets)"],
            ["Controls", "On-screen hold-to-walk arrows and context Interact button; PC testing keys A/D, Arrows, E/Space, J, H, Esc"],
            ["Offline Storage", "Unity PlayerPrefs (lh_has_save, lh_score, lh_artefacts, lh_continue, lh_hints, lh_time, lh_badges, lh_best)"],
            ["Usability Details", "64–150 px button heights, readable dark-on-parchment contrast, optional slide tile numbers, non-punishing timer retries"],
        ],
        [5.2 * cm, 11.2 * cm],
    ))

    el.append(Paragraph("10. Accessibility & Cultural Respect", ST["h1"]))
    el.append(Paragraph(
        "To keep the game comfortable to use on smaller phone screens, interactive buttons are sized between 64 and 150 "
        "reference pixels tall, in line with Google's Material Design touch guidelines. Important cues never depend on "
        "colour or sound alone: nearby exhibits show both a gold glow and a text label, and puzzle mistakes trigger a "
        "shake and a top text banner in addition to the error sound so muted players still get clear feedback. All facts "
        "about the Iban Pua Kumbu and Terabai are taken from published museum and university sources without inventing "
        "fake folklore. The APK runs completely offline with no ads, accounts, or user data collection.",
        ST["body"],
    ))

    el.append(PageBreak())
    el.append(Paragraph("Appendix A: Team Silver Arrow Roles & Gameplay Infographic", ST["h1"]))
    el.append(Paragraph(
        "Figure 17 summarises our storyline, 6-step gameplay loop, three museum levels, medal system, and the tasks "
        "handled by each of the five Team Silver Arrow members.",
        ST["body"],
    ))
    el.append(img_flowable(INFO_PNG, 16.4, 11.8))
    el.append(Paragraph("Figure 17: Team Silver Arrow Roles, Story & Mechanics Infographic (full-size A3 PNG also included in folder).", ST["caption"]))

    el.append(Paragraph("Appendix B: Complete Player Flow", ST["h1"]))
    el.append(Paragraph(
        "<b>Main Menu</b> (Start / Continue / Settings / How to Play / Credits) → <b>Intro</b> (3 panels with Back/Next) → "
        "<b>Level 1: Entrance Hall</b> (Wall Map & Map Summary → 60 s Journal Puzzle → Results & Did You Know?) → "
        "<b>Level 2: Textile Exhibition</b> (Exhibit Label → 90 s Pua Kumbu Slide Puzzle → Results, 1/2 Artefacts) → "
        "<b>Level 3: Craft & Shield Hall</b> (Wall Switch Spotlight → 60 s Terabai Match Puzzle → Results, 2/2 Artefacts) → "
        "<b>Secret Exit Chamber</b> (Pua & Terabai Medallions Light Up → Stone Door Opens → Step Outside) → "
        "<b>Outro</b> (3 Sunrise Panels + Skip) → <b>Final Reward Screen</b> (Heritage Keeper Gold/Silver/Bronze Medal, Best Score, Collection) → "
        "<b>Credits / Play Again / Main Menu</b>.",
        ST["body"],
    ))

    el.append(Paragraph("Appendix C: Raw Asset Summary (75 Runtime Assets + App Icon)", ST["h1"]))
    el.append(styled_table(
        ["Category", "Count", "Files Included in Unity Resources & raw_files.zip", "Source / Licence"],
        [
            ["Backgrounds", "11", "intro_1..3, outro_1..3, bg_menu, bg_exit (1920x1080); bg_entrance, bg_textile, bg_shield (3840x1080)", "Custom & AI-assisted art edited by Team Silver Arrow"],
            ["Characters", "8", "player_idle, player_walk_1..6 (6-frame walk), guardian (256x384 transparent PNG)", "Original Team Silver Arrow 2D character sprites"],
            ["Props & Puzzles", "9", "clue_map, clue_label, clue_switch, journal, case_pua, case_terabai, terabai, pua_motif (660x660), terabai_card (768x768)", "Custom & AI-assisted assets composed in Python/Pillow"],
            ["UI & App Icon", "31", "crest, emblem_pua, emblem_terabai, passage_door, medal_gold/silver/bronze, 23 UI icons + icon.png", "Custom 2D UI assets created by Team Silver Arrow"],
            ["Fonts", "4", "Cinzel-Bold, PlusJakartaSans-Regular/SemiBold, JetBrainsMono-Medium", "SIL Open Font License 1.1 (licence texts included)"],
            ["Audio (.ogg)", "13", "5 looping BGM tracks (menu, level_1..3, ending) + 8 SFX clips (tap, page, slide, success, wrong, door, tick, reward)", "Original Python audio synthesis by Team Silver Arrow"],
        ],
        [2.5 * cm, 1.6 * cm, 7.7 * cm, 4.6 * cm],
        vpad=2.5,
    ))

    el.append(Paragraph("References (APA 7th Edition)", ParagraphStyle("H1Tight", parent=ST["h1"], spaceBefore=8, spaceAfter=4)))
    refs = [
        "Alexander, G. R. (2016). <i>Pengurusan pemeliharaan seni tradisi senjata Terabai kaum Iban di Sarawak</i> [Master's thesis, Universiti Malaysia Sarawak]. UNIMAS Institutional Repository. https://ir.unimas.my/id/eprint/35279",
        "Department of Museums Malaysia (Muzium Negara). (n.d.). <i>Traditional weaponry and indigenous heritage collection</i>. https://www.muziumnegara.gov.my/",
        "Google. (n.d.). <i>Material Design: Touch targets and accessibility basics</i>. https://m3.material.io/foundations/accessible-design/accessibility-basics",
        "Jabu, M. (1989). The traditional values and functions of Pua Kumbu. <i>The Sarawak Museum Journal</i>, 40(61), 93–98. https://museum.sarawak.gov.my/web/subpage/webpage_view/904",
        "Kiyai, G. (2025). From the British Museum to the longhouse: Reclaiming the Pua Kumbu and revitalizing Iban cultural identity. <i>Jurnal Arkeologi Malaysia</i>, 38(1), 1–13.",
        "Sarawak Museum Department. (n.d.). <i>Sarawak Museum Department official portal</i>. https://museum.sarawak.gov.my/",
        "UNESCO. (n.d.). <i>Sustainable Development Goal 4 (Target 4.7) & Intangible Cultural Heritage</i>. https://ich.unesco.org/",
        "Unity Technologies. (2025). <i>Unity 6 LTS User Manual: 2D Gameplay, uGUI Canvas Scaler & Android IL2CPP Build Documentation</i>. https://docs.unity3d.com/",
    ]
    for r in refs:
        el.append(Paragraph(r, ParagraphStyle("Ref", fontName="TNR", fontSize=12, leading=18, leftIndent=24, firstLineIndent=-24, spaceAfter=3)))

    body_tmp = os.path.join(PDF_IMG_CACHE, "gdd_body_only.pdf")
    doc = SimpleDocTemplate(body_tmp, pagesize=A4, leftMargin=2.2 * cm, rightMargin=2.2 * cm, topMargin=2.0 * cm, bottomMargin=2.0 * cm)
    hdr_fn = add_header_footer("The Lost Heritage - Updated GDD (Team Silver Arrow)", page_offset=1)
    doc.build(el, onFirstPage=hdr_fn, onLaterPages=hdr_fn)

    # Prepend the official 1-page UNIMAS FCSIT Cover Sheet as Page 1 (removing any old homemade cover page)
    merged = fitz.open()
    with fitz.open(COVER_PDF) as cpdf:
        merged.insert_pdf(cpdf)
    with fitz.open(body_tmp) as bpdf:
        merged.insert_pdf(bpdf)
    merged.save(out_pdf, garbage=4, deflate=True)
    merged.close()
    print("Generated Updated GDD with official FCSIT cover attached at Page 1:", out_pdf)

    with open(out_md, "w", encoding="utf-8") as f:
        f.write("# Updated Game Design Document (GDD v2.0): The Lost Heritage\n\n")
        f.write("**Course:** TMT3123 Computer Game Design and Development (Sem 1 2026/2027, FCSIT, UNIMAS)  \n")
        f.write("**Group:** Silver Arrow  \n")
        f.write("**Platform:** Android Mobile Landscape Full-Screen (`.apk`, Unity 6.0 LTS `6000.0.84f1`)  \n")
        f.write("**UN SDG Mapping:** UN SDG 4 (Quality Education), Target 4.7  \n\n")
        f.write("## Team Silver Arrow\n")
        for n, m, r in MEMBERS:
            f.write(f"- **{n}** (`{m}`) - {r}\n")
        f.write(
            "\nOpen `SilverArrow_TheLostHeritage_Updated_GDD.pdf` for the complete submission formatted in "
            "Times New Roman 12 pt with 1.5 line spacing, including the official UNIMAS FCSIT cover sheet on Page 1, "
            "all 16 Unity build screenshots, and the Team Roles Infographic.\n"
        )


# ==============================================================================
# 3. APK QA VERIFICATION CHECKLIST
# ==============================================================================
def generate_apk_qa():
    out = os.path.join(DELIV, "03_Android_APK", "APK_QA_Verification_Checklist.md")
    txt = """# Android APK Installation & QA Checklist: The Lost Heritage (v2.0)

**APK File:** `TheLostHeritage_SilverArrow.apk`  
**Package ID:** `com.silverarrow.lostheritage`  
**Engine:** Unity 6.0 LTS (`6000.0.84f1`) · Built-In 2D Render Pipeline · IL2CPP (`ARM64` + `ARMv7`)  
**Display:** Full-Screen Landscape Left (`1920x1080` Expand CanvasScaler + `Screen.safeArea`)

## Installing on an Android Phone
1. **USB / File Transfer:** Copy `TheLostHeritage_SilverArrow.apk` into your phone's `Downloads` folder, tap it in the Files app, allow *Install unknown apps* if Android asks, and tap **Install**.
2. **ADB Command (if USB Debugging is on):**
   ```powershell
   adb install -r "f:\\PROJECT GAME\\Deliverables\\03_Android_APK\\TheLostHeritage_SilverArrow.apk"
   ```

## 12-Point Functional Test Log
| # | Test Area | What We Checked | Result |
|---|---|---|---|
| 1 | Launcher icon & orientation | Custom museum icon shows in Android app drawer; game opens straight into full-screen Landscape Left. | Passed in PlayerSettings & APK |
| 2 | Main Menu & BGM | Night museum background, gold crest, `START`, `CONTINUE` (dimmed when no save exists), `How to Play`, `Settings`, `Credits`, mute toggle, and looping `menu.ogg`. | Passed (`01_main_menu.png`) |
| 3 | Settings & Restart | Music and SFX sliders move from 0% to 100% and save through `PlayerPrefs`; `Restart Game` clears saved progress cleanly. | Passed (`02_settings_modal.png`) |
| 4 | How to Play popup | Story goal, controls, timer rules, score formula, and badge tips fit inside the panel without cut-off text. | Passed (`03_how_to_play_modal.png`) |
| 5 | 3-Panel Intro | `intro_1..3.jpg` fit cleanly, `Back` and `Next` work, counter updates `1/3` to `3/3`, and final button loads Level 1. | Passed (`04..06_intro_panel_*.png`) |
| 6 | Level 1 Entrance Hall | Hold `←`/`→` walks smoothly with 6-frame animation; Guardian gives hint; Wall Map opens `MAP SUMMARY` and unlocks pedestal; 60 s Journal puzzle awards points and badge; artefacts stay `0/2`. | Passed (`07..09_level1_*.png`) |
| 7 | Level 2 Textile Hall | Reading Exhibit Label unlocks Pua Kumbu case; 90 s 3x3 slide puzzle (6–10 moves) updates timer bar, `Moves` counter, and `Hide/Show Numbers`, then sets artefacts to `1/2`. | Passed (`10..11_level2_*.png`) |
| 8 | Level 3 Shield Hall | Hall starts dark; Wall Switch turns on spotlight; 60 s 3-row Terabai match shows red shake + top banner on wrong tap and updates artefacts to `2/2` when solved. | Passed (`12..13_level3_*.png`) |
| 9 | Help (?), Pause & Save | Opening `?` or `Pause` freezes the puzzle clock; `Pause > Save Game` enables `Continue` on the Main Menu and restores exact room, score, and badges. | Passed (`14b_help_modal.png`, `14c_pause_modal.png`) |
| 10 | Secret Exit & Outro | Both Pua Kumbu and Terabai medallions light up, stone door slides open (`door.ogg`), and 3 sunrise Outro panels + `Skip` open the Reward screen. | Passed (`15..18_*.png`) |
| 11 | Final Reward Screen | Shows Gold/Silver/Bronze medal, 4 stat boxes, `"New best score!"`, 3 room badges, and both Heritage Collection cards (`reward.ogg`). | Passed (`19_final_reward_screen.png`) |
| 12 | Credits Screen | Scrolls smoothly through all 5 Team Silver Arrow members, Sarawak heritage references, font licences, and AI tools note. | Passed (`20_credits_screen.png`) |
"""
    with open(out, "w", encoding="utf-8") as f:
        f.write(txt)
    print("Generated:", out)


# ==============================================================================
# 4. RAW FILES ZIP & ASSET CREDITS CSV
# ==============================================================================
def generate_raw_files_zip():
    csv_path = os.path.join(DELIV, "04_Raw_Files", "ASSET_CREDITS_AND_LICENCES.csv")
    zip_path = os.path.join(DELIV, "04_Raw_Files", "raw_files.zip")

    proj_root = os.path.join(UNITY_PROJ, "Assets", "_Project")
    rows = []

    def classify_source(rel):
        r = rel.replace("\\", "/")
        if r.startswith("Resources/Fonts/") or r.startswith("Licenses/"):
            return ("Google Fonts (Natanael Gama / Tokotype / JetBrains)", "SIL Open Font License 1.1")
        if r.startswith("Resources/Audio/"):
            return ("Team Silver Arrow (Python music-box/kalimba/piano & SFX synthesis)", "Original educational asset (course use)")
        if any(k in r for k in ["intro_1", "intro_2", "intro_3", "Icons/"]):
            return ("Team Silver Arrow (AI Studio & Starter Pack)", "Modified / Custom educational asset")
        if any(k in r for k in ["outro_", "bg_entrance", "bg_textile", "bg_shield", "pua_motif", "passage_door", "emblem_", "medal_"]):
            return ("Team Silver Arrow + Nano Banana AI (edited in Python/Pillow)", "AI-assisted & edited by team (logged in AI Acknowledgement)")
        return ("Team Silver Arrow (Custom 2D Python/Pillow illustration)", "Original educational asset")

    with zipfile.ZipFile(zip_path, "w", compression=zipfile.ZIP_DEFLATED, compresslevel=6) as zf:
        for folder, _, files in os.walk(proj_root):
            for fn in sorted(files):
                if fn.endswith(".meta") or fn.endswith(".cs"):
                    continue
                full = os.path.join(folder, fn)
                rel = os.path.relpath(full, proj_root)
                arcname = os.path.join("raw_files", rel)
                zf.write(full, arcname)
                creator, lic = classify_source(rel)
                rows.append([rel.replace("\\", "/"), os.path.splitext(fn)[1].lstrip(".").upper(), os.path.getsize(full), creator, lic])

        if os.path.exists(INFO_PNG):
            zf.write(INFO_PNG, os.path.join("raw_files", "Infographic", "SilverArrow_Team_Roles_Infographic.png"))
            rows.append(["Infographic/SilverArrow_Team_Roles_Infographic.png", "PNG", os.path.getsize(INFO_PNG), "Team Silver Arrow", "Original educational asset"])

        with open(csv_path, "w", newline="", encoding="utf-8") as cf:
            w = csv.writer(cf)
            w.writerow(["Asset Path", "Format", "Size (Bytes)", "Creator / Tool", "Licence / Attribution"])
            w.writerows(rows)
        zf.write(csv_path, os.path.join("raw_files", "ASSET_CREDITS_AND_LICENCES.csv"))

    print(f"Generated: {zip_path} ({os.path.getsize(zip_path)} bytes, {len(rows)} assets indexed)")


# ==============================================================================
# 5. DEMO VIDEO RECORDING SCRIPT (3 TO 5 MINUTES)
# ==============================================================================
def generate_demo_script():
    out_pdf = os.path.join(DELIV, "05_Demo_Video_Guide", "Demo_Video_Recording_Script_4m30s.pdf")
    out_md = os.path.join(DELIV, "05_Demo_Video_Guide", "Demo_Video_Recording_Script_4m30s.md")

    shots = [
        ["0:00 – 0:25", "Phone Home Screen & Main Menu", "Show the custom museum icon on Android; tap to launch in landscape. Point out the night museum art, crest, disabled Continue button, mute button, and soft music-box theme.", "Hi everyone, we are Team Silver Arrow, and this is The Lost Heritage, our 2D Sarawak cultural heritage puzzle-escape game built in Unity 6 for UN SDG 4 Target 4.7."],
        ["0:25 – 0:50", "Settings, How to Play & Credits", "Open Settings and move the Music and SFX sliders. Open How to Play to show the 4-step guide and score rules, then scroll Credits to show all five members and our references.", "From the main menu, players can adjust Music and SFX volume, read the controls and scoring formula, and check our Sarawak Museum and UNIMAS references."],
        ["0:50 – 1:15", "3-Panel Intro Cutscene", "Tap Start. Step through Past the Staff Door, The Archive Locks, and The Torn Journal, then tap Enter Entrance Hall.", "The intro sets up our story: a student visitor gets locked inside the museum archive at closing time and has to recognise two Sarawak artefacts to get out."],
        ["1:15 – 1:55", "Level 1: Entrance Hall & Journal Puzzle", "Walk right with the touch arrows. Examine the Old Wall Map to open the Map Summary popup, walk to the unlocked journal stand, solve the 60 s Journal puzzle, and show Level 1 Results.", "In Level 1, checking the old wall map shows both museum wings and unlocks the pedestal. Putting the three torn pages back in order earns our first badge while the artefact count stays 0 out of 2."],
        ["1:55 – 2:45", "Level 2: Textile Hall & Pua Kumbu", "Read the Exhibit Label, open the Pua Kumbu case, tap Help (?) briefly to show the 90 s timer pausing, then solve the 3x3 Pua Kumbu slide puzzle. Show Results (Artefacts 1/2).", "Opening Help or Pause freezes the clock so players can read without losing time. Rebuilding the woven ikat pattern registers our first real Iban artefact, the Pua Kumbu."],
        ["2:45 – 3:30", "Level 3: Shield Hall, Save & Terabai", "Enter the dark Shield Hall, tap Pause > Save Game > Main Menu > Continue to show offline saving. Flip the Wall Switch to turn on the spotlight, make one wrong match to show feedback, then solve.", "Saving with PlayerPrefs brings us right back to Level 3 with our score intact. Flipping the wall switch lights up the Terabai case, where we match its shape, spirit carvings, and solid wood material."],
        ["3:30 – 4:10", "Journal, Secret Exit & Sunrise Outro", "Open the Museum Journal (2/2 artefacts and all three Did You Know? cards). Enter the Secret Exit Chamber, watch both medallions light up and the stone door rise, then step through the 3 Outro panels.", "Once both artefacts are registered in the journal, the Pua Kumbu and Terabai medallions wake up and lift the stone door out to the Borneo rainforest at sunrise."],
        ["4:10 – 4:30", "Final Reward Screen & Infographic", "Show the Heritage Keeper Medal, total score, New Best Score tag, three badges, and collection cards, then finish on the Team Silver Arrow Infographic.", "At the end, players receive a Gold, Silver, or Bronze Heritage Keeper rank and can replay to beat their best score. Thank you for watching our demo."],
    ]

    el = [
        Paragraph("GAME DEMONSTRATION VIDEO SCRIPT (4 MINUTES 30 SECONDS)", ST["title"]),
        Paragraph("The Lost Heritage · Team Silver Arrow · TMT3123 Submission Guide", ST["subtitle"]),
        Paragraph(
            "<b>Recording Notes:</b> Record in 1080p landscape (60 FPS) using Android's built-in Screen Recorder (with game "
            "audio and mic turned on) or Unity Play Mode with OBS Studio / Windows Game Bar (<i>Win + Alt + R</i>). Keep the final "
            "MP4 video between <b>3:00 and 5:00 minutes</b> (4:30 works comfortably) before placing it into the submission ZIP.",
            ST["body"],
        ),
        Spacer(1, 6),
        styled_table(["Time", "Segment", "What to Show on Screen", "Sample Voiceover"], shots, [2.1 * cm, 3.1 * cm, 5.6 * cm, 5.6 * cm]),
    ]
    doc = SimpleDocTemplate(out_pdf, pagesize=A4, leftMargin=2.0 * cm, rightMargin=2.0 * cm, topMargin=2.0 * cm, bottomMargin=2.0 * cm)
    doc.build(el, onFirstPage=add_header_footer("Demo Video Recording Script (4:30)"), onLaterPages=add_header_footer("Demo Video Recording Script (4:30)"))
    print("Generated:", out_pdf)

    with open(out_md, "w", encoding="utf-8") as f:
        f.write("# Demo Video Recording Script (4:30): The Lost Heritage\n\n")
        for tc, seg, act, nar in shots:
            f.write(f"### {tc} - {seg}\n- **Show:** {act}\n- **Say:** \"{nar}\"\n\n")


# ==============================================================================
# 6. ACKNOWLEDGEMENT OF AI USE (Page 1 Brief Table Format)
# ==============================================================================
def generate_ai_acknowledgement():
    out_pdf = os.path.join(DELIV, "06_AI_Acknowledgement", "Acknowledgement_of_AI_Use_SilverArrow.pdf")
    out_md = os.path.join(DELIV, "06_AI_Acknowledgement", "Acknowledgement_of_AI_Use_SilverArrow.md")

    rows_pdf = [
        [
            "Google AI Studio<br/><i>the-lost-heritage.ai.studio</i>",
            "Prompted an early web mockup of The Lost Heritage to test menu layout, 3-panel intro captions, dark wood and parchment colours, HUD bar placement, and the 3-row Terabai matching screen.",
            "Used only as a visual layout reference. Our team wrote and built the actual mobile game, touch controls, timers, save system, and scoring in Unity 6 LTS with C# (<i>UIKit.cs</i>, <i>StoryScreen.cs</i>, <i>LevelScreen.cs</i>).",
        ],
        [
            "Claude &amp; ChatGPT",
            "Prompted a 5-member Unity 2D division guide, starter C# class structure (<i>Game.cs</i>, <i>Content.cs</i>, <i>PuzzleBase.cs</i>, <i>SlidePuzzle.cs</i>), art prompt checklist, and layout/code checks.",
            "We checked every script in Unity, fixed bugs we hit during testing (speech toast appearing behind puzzle panels, timer not pausing inside Help, rapid wrong-tap slot states, 6–10 move slide difficulty, and Credits scrolling), and put in our own verified heritage text.",
        ],
        [
            "Google Antigravity IDE",
            "Used inside our project workspace for Unity 6 C# code edits, <i>MapSummaryModal.cs</i> and <i>ExhibitMarker.cs</i> UI updates, <i>ProjectAutomation.cs</i> Android APK build scripts, and Python audio/PDF tools.",
            "Helped us verify zero compiler errors, check all 75 runtime assets (<i>Resources.Load</i>), capture 1920x1080 build screenshots, compile the ARM64/ARMv7 <i>.apk</i>, and format the Updated GDD.",
        ],
        [
            "Nano Banana<br/>(AI Image Tool)",
            "Generated base 2D museum room backgrounds (<i>bg_entrance</i>, <i>bg_textile</i>, <i>bg_shield</i>), 3 sunrise outro scenes (<i>outro_1..3</i>), square <i>pua_motif</i> texture, <i>passage_door</i>, <i>emblem_pua</i>, <i>emblem_terabai</i>, and <i>medal_gold</i>.",
            "We checked every image against Sarawak Museum Department and Muzium Negara photos, cleaned transparent edges with Python scripts, stitched the 3840x1080 wide halls, created Silver and Bronze medals, and drew our 2D characters, Terabai shield, and room props.",
        ],
        [
            "Human-Verified Research &amp; Audio",
            "No AI tool was used to invent references, student details, or cultural facts. All 13 <i>.ogg</i> music and SFX clips were generated with deterministic Python audio scripts (<i>tools/generate_audio.py</i>).",
            "All Pua Kumbu and Terabai facts were checked directly against Jabu (1989), Alexander (2016, UNIMAS), Kiyai (2025), Sarawak Museum Department, and Muzium Negara. All five members tested the final APK.",
        ],
    ]

    el = [
        Paragraph("ACKNOWLEDGEMENT OF USE OF ARTIFICIAL INTELLIGENCE (AI) TOOLS", ParagraphStyle("AITitle", parent=ST["title"], fontSize=14.5, leading=19, spaceAfter=4)),
        Paragraph("TMT3123 Computer Game Design and Development · Team Silver Arrow (FCSIT, UNIMAS)", ParagraphStyle("AISub", parent=ST["subtitle"], spaceAfter=6)),
        Paragraph(
            "Following the TMT3123 Academic Integrity instructions (adapted from NUS Libraries), the table below lists "
            "every AI tool our team used while designing, coding, and testing <b>The Lost Heritage</b>, along with how we "
            "checked and edited the results ourselves.",
            ParagraphStyle("AIBody", parent=ST["body"], fontSize=11, leading=15.5, spaceAfter=4),
        ),
        Spacer(1, 2),
        styled_table(["AI Tool Used", "Prompt / What Was Generated", "How Our Team Checked, Edited &amp; Used It"], rows_pdf, [4.4 * cm, 6.1 * cm, 6.9 * cm], vpad=2.5),
        Spacer(1, 6),
        Paragraph(
            "<b>Team Declaration:</b> All five members of Team Silver Arrow have checked the C# code, artwork, audio files, "
            "and written documents in this submission and take full responsibility for their accuracy and originality.",
            ST["small"],
        ),
    ]
    doc = SimpleDocTemplate(out_pdf, pagesize=A4, leftMargin=1.8 * cm, rightMargin=1.8 * cm, topMargin=1.5 * cm, bottomMargin=1.6 * cm)
    doc.build(el, onFirstPage=add_header_footer("Acknowledgement of AI Use - Team Silver Arrow"), onLaterPages=add_header_footer("Acknowledgement of AI Use - Team Silver Arrow"))
    print("Generated:", out_pdf)

    import re
    with open(out_md, "w", encoding="utf-8") as f:
        f.write("# Acknowledgement of AI Use: Team Silver Arrow (TMT3123)\n\n")
        f.write("| AI Tool Used | Prompt / What Was Generated | How Our Team Checked, Edited & Used It |\n|---|---|---|\n")
        for a, b, c in rows_pdf:
            clean = lambda s: re.sub(r"</?i>", "`", s.replace("<br/>", " ").replace("&amp;", "&"))
            f.write(f"| {clean(a)} | {clean(b)} | {clean(c)} |\n")


# ==============================================================================
# 7. PRESENTATION & RUBRIC GUIDE (30/30 Prototype + 10/10 Individual Defence)
# ==============================================================================
def generate_presentation_guide():
    out_pdf = os.path.join(DELIV, "07_Presentation_and_Rubric_Master_Guide", "TMT3123_Presentation_and_Rubric_Master_Guide.pdf")
    out_md = os.path.join(DELIV, "07_Presentation_and_Rubric_Master_Guide", "TMT3123_Presentation_and_Rubric_Master_Guide.md")

    el = [
        Paragraph("TMT3123 RUBRIC CHECKLIST &amp; INDIVIDUAL PRESENTATION GUIDE", ST["title"]),
        Paragraph("Project Prototype (30 Marks / 20%) &amp; Individual Q&amp;A (10 Marks / 10%) · Team Silver Arrow", ST["subtitle"]),
        Paragraph("Part A: How Our Build Covers the 10 Prototype Rubric Criteria (30/30)", ST["h1"]),
        Paragraph(
            "This table connects each criterion in the <i>TMT3123 Project Prototype Rubric (S1 2026/2027)</i> to concrete "
            "features in our Android <i>.apk</i> and Updated GDD:",
            ST["body"],
        ),
        styled_table(
            ["#", "Criterion (3 Marks)", "Evidence in Our APK &amp; Updated GDD"],
            [
                ["1", "Game Concept &amp; Originality", "2D Sarawak museum after-hours escape game combining side-scrolling room exploration, clue-locked display cases, and three heritage puzzles tied to UN SDG 4.7."],
                ["2", "Gameplay Mechanics &amp; Rules", "Clue-first case unlock rule, pause-safe timers (60 s / 90 s / 60 s), 6–10 move solvable slide shuffle, clear score formula (500 + 5x sec + 200 clean bonus), room badges, and final medals."],
                ["3", "Game Narrative &amp; Progression", "Clear story flow from 3-panel Intro → Entrance Hall (Map Summary &amp; Journal) → Textile Hall (Pua Kumbu, 1/2) → dark Shield Hall with spotlight switch (Terabai, 2/2) → Secret Exit → Sunrise Outro → Reward."],
                ["4", "Player Engagement &amp; Playability", "Smooth hold-to-walk touch buttons (<i>HoldButton.cs</i>), context Interact button, tappable gold exhibit signs, fair timer retries without hard Game Over, offline Save/Continue, and Best Score tracking."],
                ["5", "Visual &amp; Audio Aesthetics", "Consistent Sarawak timber-and-parchment palette (<i>#2B1911</i>, <i>#8C1D18</i>, <i>#D9A441</i>, <i>#F5EBD6</i>, <i>#1F4732</i>), Cinzel Bold + Plus Jakarta Sans + JetBrains Mono fonts, 58 sprites, and 13 calm BGM and SFX <i>.ogg</i> clips."],
                ["6", "Character &amp; Environment Design", "Matching student explorer across Intro, 6-frame walk cycle, and Outro; Museum Guardian in green uniform and Iban sash; three 3840x1080 museum halls plus the Secret Exit Chamber."],
                ["7", "Objectives &amp; Player Goals", "Top-left status bar (<i>LEVEL</i>, hall name, <i>0/2</i> to <i>2/2</i> artefacts, <i>SCORE</i>, current <i>Goal:</i>), floating signs above exhibits (<i>ExhibitMarker.cs</i>) that turn into edge arrows off screen, and Help (?) window."],
                ["8", "Documentation Continuity", "Updated GDD in Times New Roman 12 pt / 1.5 spacing with official FCSIT cover sheet, v1-to-v2 change table, APA 7th references, and 16 screenshots from the final Unity 6 build."],
                ["9", "Technical Implementation", "Unity 6.0 LTS (<i>6000.0.84f1</i>), 21 modular runtime C# scripts, zero console errors, 75/75 loaded Resources, IL2CPP ARM64 + ARMv7 full-screen Landscape APK, safe-area support, and scrollable Credits."],
                ["10", "Infographic Presentation", "A3 300-DPI infographic (<i>SilverArrow_Team_Roles_Infographic.png</i>) covering story, 6-step loop, 3 rooms, medal ranks, and all 5 members' tasks."],
            ],
            [0.8 * cm, 4.1 * cm, 11.5 * cm],
        ),
        PageBreak(),
        Paragraph("Part B: Individual Presentation &amp; Q&amp;A Notes (10 Marks / 10%)", ST["h1"]),
        Paragraph(
            "<b>Important Note on Criterion 1 (4 Marks):</b> Explaining how our game works gives <b>3/4 marks</b>. To get "
            "the full <b>4/4 marks</b>, each member also needs to mention <b>at least one alternative design or technical "
            "option we considered</b> and explain why our final choice worked better. Answer your lecturer's questions on "
            "your own without teammates jumping in, and name the exact C# script or screen you worked on.",
            ST["body"],
        ),
    ]

    member_guides = [
        (
            "1. Dayangku Siti Nurfatihah binti Awang Bungkong (103835) - M1: Team Lead, Documentation &amp; QA",
            "Overall 9-stage game flow, GDD continuity from Assignment 1, 12-point APK QA testing, UN SDG 4.7 alignment, and final submission packaging.",
            "Explain how <i>Game.cs</i> controls transitions across <i>Menu → Intro → L1 → L2 → L3 → Secret Exit → Outro → Reward → Credits</i>, how <i>Save()</i> and <i>Continue()</i> store progress in <i>PlayerPrefs</i>, and how QA testing caught real UI bugs such as putting the Speech Canvas at Sorting Order 33 above the Puzzle Canvas (Order 30).",
            "<b>Alternatives to Mention (for 4/4):</b> (1) We considered an open hub where players pick the Textile or Shield wing in any order, but chose a fixed 3-room sequence so puzzle difficulty steps up naturally (<i>60 s order → 90 s 3x3 slide → 60 s match</i>) in a short class demo. (2) We considered online cloud saves with Firebase, but chose offline <i>PlayerPrefs</i> so students in Sarawak schools with weak mobile data can still save and continue reliably.",
        ),
        (
            "2. Anastasia Jyntang Mau (103315) - M2: Narrative, Heritage Research &amp; Level Design",
            "Story script, verified Sarawak heritage facts (<i>Pua Kumbu</i> and <i>Terabai</i>), clues, Guardian hints, and timer/score tuning in <i>Content.cs</i>.",
            "Show how <i>Content.cs</i> keeps all dialogue, room goals, timers (<i>60 / 90 / 60</i>), rank cutoffs (<i>GoldScore = 2400</i>, <i>SilverScore = 1800</i>), <i>JournalPages</i>, and <i>TerabaiQuestions</i> / <i>TerabaiAnswers</i> in one place so facts can be checked without breaking gameplay code. Cite Jabu (1989), Alexander (2016), Kiyai (2025), and Sarawak Museum Department.",
            "<b>Alternatives to Mention (for 4/4):</b> (1) For Level 3, we first tested 5 to 6 answer cards with extra fake traits, but small cards felt cramped on a 6-inch phone; keeping 3 real traits (<i>Long with pointed ends</i>, <i>Spirit motifs</i>, <i>Solid wood</i>) gave bigger touch targets and clearer learning. (2) We considered a 3-lives Game Over rule, but resetting only the current puzzle and dropping the +200 no-mistake bonus keeps students playing instead of quitting.",
        ),
        (
            "3. Rosaliny Lisa anak Roza (106166) - M3: Gameplay Programmer",
            "Core Unity 6 setup, <i>Game.cs</i>, <i>MuseumRoom.cs</i>, <i>Player.cs</i>, <i>HoldButton.cs</i>, <i>PuzzleBase.cs</i>, <i>JournalPuzzle.cs</i>, <i>SlidePuzzle.cs</i>, <i>MatchPuzzle.cs</i>, and the Android IL2CPP <i>.apk</i> build.",
            "Explain how <i>[RuntimeInitializeOnLoadMethod]</i> in <i>Game.cs</i> boots from <i>SampleScene.unity</i>, how <i>MuseumRoom.cs</i> lets us position spots cleanly in the Scene view while <i>Player.cs</i> clamps walking across <i>38.4</i> world units with a 6-frame walk cycle, and how <i>SlidePuzzle.Shuffle()</i> makes legal blank-tile walks checked by BFS (<i>FewestMovesToSolve</i>) so every board is 100% solvable in 6 to 10 moves (<i>SlideMinMoves = 6</i>, <i>SlideMaxMoves = 10</i>).",
            "<b>Alternatives to Mention (for 4/4):</b> (1) Instead of a random permutation of 9 tiles (half of which are mathematically unsolvable) or a 120-move deep scramble that takes too long on mobile, our BFS-checked random walk guarantees both solvability and a fair 90-second completion time. (2) Instead of <i>Rigidbody2D</i> physics triggers on a flat floor, simple X-distance checks (<i>Mathf.Abs(player.X - s.x) &lt; 2.6f</i>) avoid physics jitter and keep APK overhead low.",
        ),
        (
            "4. Siti Nur Amira binti Zulkiply (107599) - M4: UI &amp; Systems Programmer",
            "Version 2 UI layout, <i>UIKit.cs</i>, <i>ButtonInfo.cs</i>, <i>ExhibitMarker.cs</i>, <i>MapSummaryModal.cs</i>, <i>MenuScreen.cs</i>, <i>StoryScreen.cs</i>, <i>LevelScreen.cs</i> HUD, <i>EndingScreen.cs</i>, <i>RewardScreen.cs</i>, <i>CreditsScreen.cs</i>, and <i>Sound.cs</i>.",
            "Point to <i>UIKit.cs</i> (9-sliced rounded panels, <i>ScreenMatchMode.Expand</i>, <i>SafeInsets()</i> for phone notches, Sarawak colour constants), <i>MapSummaryModal.cs</i> in Level 1 showing the three-box museum wing diagram, <i>ExhibitMarker.cs</i> turning floating signs into edge arrows off screen, and <i>Sound.cs</i> live volume sliders.",
            "<b>Alternatives to Mention (for 4/4):</b> (1) We compared Unity UI Toolkit (UXML/USS) and TextMeshPro against standard uGUI (<i>UnityEngine.UI.Text</i>) with bundled TTF fonts; uGUI avoided extra font-atlas files and behaved identically in batch Android builds. (2) Using <i>ScreenMatchMode.Expand</i> instead of fixed height scaling stopped horizontal card clipping on 16:10 tablets while keeping full-width 20:9 phone layouts.",
        ),
        (
            "5. Muhammad Afiqhaziq bin Mohd Taufiq (105145) - M5: Art &amp; Audio",
            "All 58 sprites, gold crest, 23 UI icons, 6-frame explorer walk cycle, 13 <i>.ogg</i> calm music loops and museum SFX, accessibility checks, <i>raw_files.zip</i>, and the Team Roles Infographic.",
            "Walk through <i>Art.Load()</i> loading sprites from <i>Resources/</i> using <i>FILE_NAMES.txt</i>, how <i>bg_entrance</i>, <i>bg_textile</i>, and <i>bg_shield</i> (<i>3840x1080</i>) align the wooden floor at the bottom 11% (<i>y = 960 px</i>), why music clips use <i>Streaming</i> while short SFX use <i>DecompressOnLoad</i>, and how every audio/colour cue is paired with text or motion for accessibility.",
            "<b>Alternatives to Mention (for 4/4):</b> (1) We considered Unity Addressables and Sprite Atlases, but loading clean PNG/JPG files from <i>Resources/</i> with strict filenames let all 5 teammates swap art without broken GUID links while staying around ~30 MB RAM. (2) Encoding our 13 tracks as Ogg Vorbis (<i>.ogg</i>) instead of uncompressed <i>.wav</i> cut audio size in the APK by roughly 85% while keeping smooth loop points.",
        ),
    ]

    for heading, scope, proto_link, alts in member_guides:
        el.append(Paragraph(heading, ST["h2"]))
        el.append(Paragraph(f"<b>Your Area:</b> {scope}", ST["body_left"]))
        el.append(Paragraph(f"<b>Scripts &amp; Features to Show (Criteria 2–4):</b> {proto_link}", ST["body"]))
        el.append(Paragraph(alts, ST["body"]))

    el.append(Spacer(1, 6))
    el.append(Paragraph("Part C: Opening &amp; Rebuilding in Antigravity IDE + Unity 6.0 LTS", ST["h1"]))
    el.append(Paragraph(
        "How to edit scripts in <b>Google Antigravity IDE</b> and run or build the project in <b>Unity 6.0 LTS (6000.0.84f1)</b>:",
        ST["body"],
    ))
    el.append(Paragraph("1. <b>Edit C# Scripts in Antigravity IDE:</b> Open folder <i>f:\\PROJECT GAME</i>. Story text, timers, and heritage facts live in <i>TheLostHeritage/Assets/_Project/Scripts/Core/Content.cs</i>, and gameplay/UI scripts sit under <i>Assets/_Project/Scripts/</i>.", ST["bullet"]))
    el.append(Paragraph("2. <b>Run in Unity Hub:</b> Click <i>Add → Add project from disk</i>, pick <i>f:\\PROJECT GAME\\TheLostHeritage</i>, and open with <b>Unity 6000.0.84f1</b>. Open <i>Assets/Scenes/SampleScene.unity</i> and press <b>Play</b> (<i>A</i> / <i>D</i> or arrows to walk, <i>E</i> / <i>Space</i> to interact, <i>Esc</i> to pause).", ST["bullet"]))
    el.append(Paragraph("3. <b>Rebuild Screenshots or APK:</b> From Unity's top menu bar, open <b>The Lost Heritage</b> and pick <i>1. Configure Project &amp; Verify Assets</i>, <i>2. Capture All 1920x1080 Screenshots</i>, or <i>3. Build Android APK</i> (writes <i>Deliverables/03_Android_APK/TheLostHeritage_SilverArrow.apk</i>).", ST["bullet"]))

    doc = SimpleDocTemplate(out_pdf, pagesize=A4, leftMargin=2.0 * cm, rightMargin=2.0 * cm, topMargin=2.0 * cm, bottomMargin=2.0 * cm)
    doc.build(el, onFirstPage=add_header_footer("TMT3123 Rubric & Presentation Guide"), onLaterPages=add_header_footer("TMT3123 Rubric & Presentation Guide"))
    print("Generated:", out_pdf)

    with open(out_md, "w", encoding="utf-8") as f:
        f.write("# TMT3123 Rubric Checklist & Individual Presentation Guide: Team Silver Arrow\n\n")
        f.write("Open `TMT3123_Presentation_and_Rubric_Master_Guide.pdf` for the printable guide covering all 10 Prototype Rubric criteria (30/30) and individual Q&A preparation notes (with alternative design choices for 4/4 marks) for all 5 members.\n")


if __name__ == "__main__":
    try:
        ensure_official_cover_pdf()
        generate_updated_gdd()
        generate_apk_qa()
        generate_raw_files_zip()
        generate_demo_script()
        generate_ai_acknowledgement()
        generate_presentation_guide()
    finally:
        shutil.rmtree(PDF_IMG_CACHE, ignore_errors=True)
    print("ALL DELIVERABLE PACKAGES GENERATED SUCCESSFULLY!")
