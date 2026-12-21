using UnityEngine;

namespace LostHeritage
{
    /// <summary>
    /// Every piece of text and every level setting, in one file.
    /// Member 2 (story and content) edits this file. Change the words here and the whole game updates.
    /// </summary>
    public static class Content
    {
        public const string MenuTagline =
            "Trapped inside the Sarawak Heritage Museum after dark, recognise the Pua Kumbu textile and Terabai shield to awaken the Secret Exit.";
        public const string ControlsBar =
            "A / D or Arrows Move  ·  E / Space Interact  ·  J Journal  ·  H Help  ·  Esc Pause";

        public static readonly string[] HowToPlaySteps =
        {
            "Walk left and right with the on-screen arrows (or A / D and arrow keys) to explore each museum hall.",
            "When a sign above the Guardian or an exhibit turns gold, tap it or Interact (E / Space) to examine clues or ask for a hint.",
            "Inspect the unlocked display case to start a timed heritage puzzle. Solve without mistakes for +200 points, and with 0 hints for a Gold badge.",
            "Open the Museum Journal (J) to read Did You Know? cards. Register both Sarawak artefacts (2/2) to awaken the Secret Exit."
        };

        // Final reward ranks. Tune these after a few test runs so a good run reaches Gold.
        public const int GoldScore = 2400;
        public const int SilverScore = 1800;

        // Slide puzzle: show small tile numbers to help players. Set to false for a harder puzzle.
        public const bool SlideShowNumbers = true;

        // Slide puzzle difficulty: the board is only lightly mixed, so the fewest moves
        // needed to solve it is always between these two numbers. Raise both for a harder puzzle.
        public const int SlideMinMoves = 6;
        public const int SlideMaxMoves = 10;

        public class Level
        {
            public string name, shortName, artefact, factTitle, badge, intro, clueName, displayName, clueText, hint, fact, music;
            public string goalClue, goalPuzzle, cluePrompt, displayPrompt;
            public string background, clueSprite, displaySprite;   // picture names (see FILE_NAMES.txt)
            public bool hasArtefact;                               // Level 1 (the journal) is a clue, not an artefact
            public int timerSeconds;                               // puzzle countdown
            public Color tint;                                     // colour of the stand-in room
        }

        public static readonly Level[] Levels =
        {
            new Level
            {
                name = "Level 1: Entrance Hall",
                shortName = "Entrance Hall",
                artefact = "Museum Journal",
                factTitle = "The Museum Journal",
                badge = "Archive Explorer",
                hasArtefact = false,
                timerSeconds = 60,
                music = "level_1",
                intro = "The archive door locked behind you. Read the old map in the Entrance Hall.",
                clueName = "old wall map",
                displayName = "journal pedestal",
                goalClue = "Examine Old Map",
                goalPuzzle = "Restore Museum Journal",
                cluePrompt = "Examine Old Map",
                displayPrompt = "Restore Museum Journal",
                clueText = "The map marks two exhibitions: Textile, and Craft and Shield. Now restore the torn journal.",
                hint = "The story starts at the archive door and ends with the way out.",
                fact = "Sarawak's heritage museums preserve centuries of Bornean craft, oral stories, and ceremonial regalia shared across more than 27 ethnic communities.",
                background = "bg_entrance",
                clueSprite = "clue_map",
                displaySprite = "journal",
                tint = new Color(0.36f, 0.24f, 0.15f)
            },
            new Level
            {
                name = "Level 2: Textile Exhibition",
                shortName = "Textile Exhibition",
                artefact = "Pua Kumbu",
                factTitle = "Pua Kumbu",
                badge = "Master Weaver",
                hasArtefact = true,
                timerSeconds = 90,
                music = "level_2",
                intro = "Welcome to the Textile Exhibition. Find the Pua Kumbu.",
                clueName = "exhibit label",
                displayName = "Pua Kumbu case",
                goalClue = "Read Exhibit Label",
                goalPuzzle = "Restore Pua Kumbu",
                cluePrompt = "Read Exhibit Label",
                displayPrompt = "Restore Pua Kumbu",
                clueText = "Exhibit label: the Pua Kumbu is woven with the ikat tie-dye method. The case is open.",
                hint = "Look at the woven border. The central diamond must form a symmetrical shape.",
                fact = "Each Pua Kumbu pattern is traditionally tied and dyed by hand using the ikat method before weaving — sacred motifs were believed to protect the community during rituals and harvests.",
                background = "bg_textile",
                clueSprite = "clue_label",
                displaySprite = "case_pua",
                tint = new Color(0.45f, 0.18f, 0.14f)
            },
            new Level
            {
                name = "Level 3: Craft and Shield Exhibition",
                shortName = "Craft & Shield Exhibition",
                artefact = "Terabai",
                factTitle = "Terabai Shield",
                badge = "Shield Defender",
                hasArtefact = true,
                timerSeconds = 60,
                music = "level_3",
                intro = "The Craft and Shield Exhibition is dark. Find the Terabai.",
                clueName = "wall switch",
                displayName = "Terabai case",
                goalClue = "Flip Wall Switch",
                goalPuzzle = "Classify Terabai Shield",
                cluePrompt = "Flip Wall Switch",
                displayPrompt = "Classify Terabai Shield",
                clueText = "Click! The spotlight shines on the shield case.",
                hint = "A Terabai is long with pointed ends, carved with spirit motifs and made of solid wood.",
                fact = "A Terabai is carved from a single piece of solid Sarawak wood. Its bold protective spirit motifs were painted in natural red, black, and cream pigments to ward off harm.",
                background = "bg_shield",
                clueSprite = "clue_switch",
                displaySprite = "case_terabai",
                tint = new Color(0.18f, 0.29f, 0.22f)
            },
        };

        public class Panel
        {
            public string image, title, caption;
        }

        // Intro: shown after Start, before Level 1 (pictures in Resources/Art/Backgrounds).
        public static readonly Panel[] Intro =
        {
            new Panel
            {
                image = "intro_1",
                title = "Past the Staff Door",
                caption = "Just before closing time, a curious young visitor slips through a carved timber door marked “Archive – Staff Only”."
            },
            new Panel
            {
                image = "intro_2",
                title = "The Archive Locks",
                caption = "The heavy door swings shut behind them. The gallery lamps dim to warm amber pools, and the brass exit latch clicks fast."
            },
            new Panel
            {
                image = "intro_3",
                title = "The Torn Journal",
                caption = "On a wooden stand lies a weathered archive journal: “The way out is revealed when the forgotten heritage is recognised.”"
            },
        };

        // Outro: shown after the Secret Exit opens, before the reward screen.
        public static readonly Panel[] Outro =
        {
            new Panel
            {
                image = "outro_1",
                title = "The Escape",
                caption = "The passage opens and the explorer steps out onto the rainforest boardwalk."
            },
            new Panel
            {
                image = "outro_2",
                title = "A Wave Goodbye",
                caption = "The Museum Guardian waves from the doorway: “The heritage lives on through you.”"
            },
            new Panel
            {
                image = "outro_3",
                title = "A Brighter Tomorrow",
                caption = "Our past shapes a brighter tomorrow."
            },
        };

        // Level 1 puzzle: the pages in story order, and the mixed order they are shown in.
        public static readonly string[] JournalPages =
        {
            "I slipped through the door marked Archive, Staff Only.",
            "The door locked behind me and the lights dimmed.",
            "The way out is revealed when the forgotten heritage is recognised.",
        };
        public static readonly int[] JournalShownOrder = { 2, 0, 1 };

        // Level 3 puzzle: exactly 3 questions and 3 answers (answer i belongs to question i).
        public static readonly string[] TerabaiQuestions = { "Shape", "Carving", "Material" };
        public static readonly string[] TerabaiAnswers = { "Long with pointed ends", "Spirit motifs", "Solid wood" };

        public const string HelpGeneral =
            "<b>Why is the exit locked?</b>\nRegister both Sarawak artefacts (2/2) in your Museum Journal.\n\n" +
            "<b>Stuck?</b>\nClose this panel, walk to the Museum Guardian and tap Need a Hint?\n\n" +
            "<b>Timer & Bonus</b>\nThe puzzle timer pauses while Help (?) or Pause is open. Solve with 0 mistakes for +200 points.\n\n" +
            "<b>Saving Progress</b>\nTap Pause, then Save Game. Choose Continue on the main menu to return to this room with your score and badges.";

        public const string Credits =
            "<b>The Lost Heritage — Sarawak Cultural Heritage Escape</b>\n" +
            "TMT3123 Computer Game Design and Development (Sem 1 2026/2027) · FCSIT, UNIMAS\n" +
            "Aligned with UN SDG 4 (Quality Education, Target 4.7)\n\n" +
            "<b>Story & Purpose</b>\n" +
            "A curious visitor locked inside a Sarawak heritage museum archive must restore the Museum Journal and recognise two authentic Iban artefacts — the Pua Kumbu ceremonial textile and the Terabai war shield — to awaken the Secret Exit emblems.\n\n" +
            "<b>Team Silver Arrow</b>\n" +
            "Dayangku Siti Nurfatihah binti Awang Bungkong (103835) — M1: Team Lead, Documentation & QA\n" +
            "Anastasia Jyntang Mau (103315) — M2: Narrative, Heritage Research & Level Design\n" +
            "Rosaliny Lisa anak Roza (106166) — M3: Gameplay Programmer\n" +
            "Siti Nur Amira binti Zulkiply (107599) — M4: UI & Systems Programmer\n" +
            "Muhammad Afiqhaziq bin Mohd Taufiq (105145) — M5: Art & Audio\n\n" +
            "<b>Heritage & Academic References</b>\n" +
            "• Sarawak Museum Department — Traditional Iban Textiles & Pua Kumbu (museum.sarawak.gov.my)\n" +
            "• Department of Museums Malaysia (Muzium Negara) — Terabai Shield Collection (muziumnegara.gov.my)\n" +
            "• Jabu, M. (1989). The traditional values and functions of Pua Kumbu. The Sarawak Museum Journal, 40(61), 93–98.\n" +
            "• Alexander, G. R. (2016). Pengurusan pemeliharaan seni tradisi senjata Terabai kaum Iban di Sarawak. UNIMAS Institutional Repository.\n" +
            "• Kiyai, G. (2025). From the British Museum to the longhouse: Reclaiming the Pua Kumbu. Jurnal Arkeologi Malaysia, 38(1), 1–13.\n\n" +
            "<b>Engine, Fonts & Original Assets</b>\n" +
            "Built with Unity 6 LTS (6000.0.84f1) & C# for Android (Landscape Full-Screen).\n" +
            "Fonts: Cinzel Bold, Plus Jakarta Sans, and JetBrains Mono (SIL Open Font License 1.1).\n" +
            "Artwork & Audio: Custom 2D Sarawak museum storybook illustrations and original calm music-box, felt piano, kalimba & ocarina loops with museum Foley SFX created for Team Silver Arrow.\n\n" +
            "<b>AI Tools Acknowledgement</b>\n" +
            "Google AI Studio (early interactive web prototype layout), Claude & ChatGPT (Unity starter architecture & documentation guides), Google Antigravity IDE (script verification, asset pipeline & Android build automation). Full prompts and team edits are documented in the submitted AI Acknowledgement.\n\n" +
            "Thank you for exploring Sarawak's living heritage!";
    }
}
