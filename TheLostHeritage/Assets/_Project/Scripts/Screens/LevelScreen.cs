using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace LostHeritage
{
    /// <summary>
    /// One museum gallery room matching design.pdf pp. 4 & 7:
    /// - 4-corner safe-area HUD: top-left Status Plaque (LEVEL X, Hall Name, twin octagonal artefact sockets,
    ///   ARTEFACTS x/2, SCORE, active Goal), top-right Journal / Help (?) / Mute / Pause cluster,
    ///   bottom-left walk arrows, bottom-right Pua Red dynamic Interact CTA, floating [E] world callout,
    ///   and bottom-center parchment speech toast (moving to top-center during puzzles).
    /// - Redesigned modals: 3-column Museum Journal, Help with interactive Guardian Hint reveal,
    ///   Dark Belian Pause overlay with live Music/SFX sliders & Rainforest Green Save button,
    ///   and Dark Belian Level Results panel with 5-metric strip & Parchment Did You Know? card.
    /// </summary>
    public class LevelScreen : MonoBehaviour
    {
        public const float WorldWidth = 38.4f;
        public const float WorldHeight = 10.8f;
        public const float FloorY = 1.2f;
        const float GuardianX = 5.5f, ClueX = 15.5f, DisplayX = 31f, StartX = 1.5f, Reach = 2.6f;

        enum Kind { Guardian, Clue, Display }

        class Spot
        {
            public Kind kind;
            public float x;
            public float topY;
            public string prompt;
            public string worldPrompt;
            public SpriteRenderer glow;
        }

        public Content.Level Data { get; private set; }
        int index;
        Vector4 safe;

        Transform world;
        Player player;
        readonly List<Spot> spots = new List<Spot>();
        Spot nearest;
        SpriteRenderer darkness, spotlight;

        // HUD elements
        RectTransform hud, mapCanvas, puzzleCanvas, speechCanvas, resultsCanvas, menuCanvas;
        RectTransform trackerPill, sayRect, worldPromptRect;
        Image socket1, socket2;
        Text artefactCountText, scoreText, goalText, sayText, worldPromptText;
        GameObject sayPanel, worldPromptObj;
        float sayUntil;
        Button interact, muteButton;
        string interactLabel = "";

        // Windows
        GameObject helpWindow, journalWindow, pauseWindow, resultsWindow, mapWindow;
        Text helpObjectiveText, helpHintBoxText, journalSummaryText, pauseSummaryText;
        Button helpRevealBtn;
        RectTransform journalGrid;
        Slider pauseMusicSlider, pauseSfxSlider;
        Text pauseMusicVal, pauseSfxVal;

        // Dark Belian Results panel elements
        Text resLevelTag, resTitle, resBadgeLabel, resBadgeName, resBadgeNote;
        Image resBadgeCircle;
        Text resPointsVal, resTimeVal, resHintsVal, resArtefactsVal, resTotalVal;
        Text resFactTitle, resFactBody;
        Button resultsNext;

        PuzzleBase puzzle;
        bool hintRevealed;     // the level has one hint: from the Guardian or from Help, it counts once

        /// <summary>True while Help or Pause is open (the puzzle timer pauses).</summary>
        public bool IsMenuOpen
        {
            get { return (helpWindow != null && helpWindow.activeSelf) || (pauseWindow != null && pauseWindow.activeSelf); }
        }

        /// <summary>True for the moment between the winning move and the Results panel.</summary>
        bool PuzzleFinishing
        {
            get { return puzzle != null && !puzzle.IsRunning; }
        }

        bool IsMapOpen
        {
            get { return mapWindow != null && mapWindow.activeSelf; }
        }

        bool AnyOverlayOpen
        {
            get
            {
                return IsMenuOpen
                    || IsMapOpen
                    || (journalWindow != null && journalWindow.activeSelf)
                    || (resultsWindow != null && resultsWindow.activeSelf)
                    || puzzle != null;
            }
        }

        public void Build(Content.Level level, int levelIndex)
        {
            Data = level;
            index = levelIndex;
            hintRevealed = false;
            Player.Hold = 0;
            safe = UIKit.SafeInsets();
            Sound.I.Music(level.music);
            BuildWorld();
            BuildHud();
            BuildWindows();
            RefreshTracker();
            Say(level.name + ". " + level.intro, 5.5f);
        }

        // ---------- world ----------

        void BuildWorld()
        {
            world = new GameObject("World").transform;
            world.SetParent(transform, false);
            var middle = new Vector2(WorldWidth / 2f, WorldHeight / 2f);

            var bg = Art.Load("Art/Backgrounds/" + Data.background);
            if (bg != null)
            {
                var sr = Art.NewSprite(world, "Background", bg, -20);
                Art.FitBox(sr.transform, bg, WorldWidth, WorldHeight, middle);
            }
            else
            {
                BuildStandInRoom();
            }

            float[] clueBottom = { 3.6f, FloorY, 4.0f };
            float[] clueHeight = { 2.3f, 2.4f, 1.7f };
            AddSpot(Kind.Guardian, GuardianX, "NEED A HINT?", "Need a Hint?", Art.Load("Art/Characters/guardian", Art.StandInGuardian), FloorY, 3.7f);
            AddSpot(Kind.Clue, ClueX, "EXAMINE", Data.cluePrompt, Art.Load("Art/Objects/" + Data.clueSprite, ClueStandIn), clueBottom[index], clueHeight[index]);
            AddSpot(Kind.Display, DisplayX, "INSPECT", Data.displayPrompt, Art.Load("Art/Objects/" + Data.displaySprite, DisplayStandIn), FloorY, index == 2 ? 3.9f : 3.3f);

            var playerObject = new GameObject("Player");
            playerObject.transform.SetParent(world, false);
            playerObject.transform.localPosition = new Vector3(StartX, FloorY, 0f);
            player = playerObject.AddComponent<Player>();
            player.Setup(3.4f, 0.8f, WorldWidth - 0.8f);

            if (index == 2)
            {
                // Level 3 starts dark; the wall switch lights up the spotlight cone over the Terabai case
                darkness = Art.NewSprite(world, "Darkness", Art.Solid(), 15);
                darkness.color = new Color(0f, 0f, 0f, 0.52f);
                Art.FitBox(darkness.transform, darkness.sprite, WorldWidth, WorldHeight, middle);
                spotlight = Art.NewSprite(world, "Spotlight", Art.Cone(), 16);
                spotlight.color = new Color(1f, 0.85f, 0.55f, 0f);
                Art.FitBox(spotlight.transform, spotlight.sprite, 5.2f, 8.8f, new Vector2(DisplayX, FloorY + 4.4f));
            }
        }

        Sprite ClueStandIn()
        {
            if (index == 0) return Art.StandInMap();
            if (index == 1) return Art.StandInLabel();
            return Art.StandInSwitch();
        }

        Sprite DisplayStandIn()
        {
            if (index == 0) return Art.StandInJournal();
            if (index == 1) return Art.StandInCasePua();
            return Art.StandInCaseTerabai();
        }

        void BuildStandInRoom()
        {
            var wall = Art.NewSprite(world, "Wall", Art.Backdrop(Art.Darker(Data.tint, 0.45f), Data.tint), -20);
            Art.FitBox(wall.transform, wall.sprite, WorldWidth, WorldHeight, new Vector2(WorldWidth / 2f, WorldHeight / 2f));
            var floor = Art.NewSprite(world, "Floor", Art.Solid(), -15);
            floor.color = Art.Hex("4a2e1a");
            Art.FitBox(floor.transform, floor.sprite, WorldWidth, FloorY, new Vector2(WorldWidth / 2f, FloorY / 2f));
            var edge = Art.NewSprite(world, "Floor Edge", Art.Solid(), -14);
            edge.color = Art.Hex("c98c2d");
            Art.FitBox(edge.transform, edge.sprite, WorldWidth, 0.06f, new Vector2(WorldWidth / 2f, FloorY));
            for (float x = 2.4f; x < WorldWidth; x += 4.8f)
            {
                var pillar = Art.NewSprite(world, "Pillar", Art.StandInPillar(), -18);
                Art.FitBox(pillar.transform, pillar.sprite, 0.7f, WorldHeight - FloorY, new Vector2(x, FloorY + (WorldHeight - FloorY) / 2f));
            }
            for (float x = 4.8f; x < WorldWidth; x += 9.6f)
            {
                var lamp = Art.NewSprite(world, "Lamp Glow", Art.SoftCircle(), -17);
                lamp.color = new Color(1f, 0.8f, 0.45f, 0.35f);
                Art.FitBox(lamp.transform, lamp.sprite, 4f, 4f, new Vector2(x, 8.6f));
            }
        }

        void AddSpot(Kind kind, float x, string prompt, string worldPrompt, Sprite sprite, float bottom, float height)
        {
            var glow = Art.NewSprite(world, kind + " Glow", Art.SoftCircle(), -5);
            glow.color = new Color(1f, 0.82f, 0.4f, 0f);
            Art.FitBox(glow.transform, glow.sprite, height * 1.85f, height * 1.55f, new Vector2(x, bottom + height * 0.5f));
            var sr = Art.NewSprite(world, kind.ToString(), sprite, kind == Kind.Guardian ? 4 : 2);
            Art.FitBottom(sr.transform, sprite, height, new Vector2(x, bottom));
            var spot = new Spot();
            spot.kind = kind;
            spot.x = x;
            spot.topY = bottom + height;
            spot.prompt = prompt;
            spot.worldPrompt = worldPrompt;
            spot.glow = glow;
            spots.Add(spot);
        }

        // ---------- HUD (4-corner safe-area layout, design.pdf p. 4) ----------

        void BuildHud()
        {
            hud = UIKit.NewCanvas(transform, "HUD Canvas", 20);

            // Top-left Status Plaque: LEVEL X / HALL NAME | sockets + ARTEFACTS x/2 | SCORE | Goal: ...
            var plaque = UIKit.Panel(hud, "Status Plaque", UIKit.WoodGlass, UIKit.GoldEdge, 12, 2, false);
            trackerPill = plaque.rectTransform;
            UIKit.Place(trackerPill, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(36f + safe.x, -(26f + safe.w)), new Vector2(980f, 94f));

            var lvlTag = UIKit.NewText(plaque.transform, "Level Tag", "LEVEL " + (index + 1), UIKit.FontBold, 16, UIKit.Gold);
            UIKit.Place(lvlTag.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(22f, -14f), new Vector2(310f, 24f));

            var hallName = UIKit.NewText(plaque.transform, "Hall Name", Data.shortName.ToUpperInvariant(), UIKit.FontTitle, 23, UIKit.Cream);
            hallName.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIKit.Place(hallName.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(22f, 14f), new Vector2(340f, 38f));

            float col2X = Mathf.Max(310f, hallName.preferredWidth + 46f);
            var div1 = UIKit.Line(plaque.transform, Art.WithAlpha(UIKit.GoldEdge, 0.45f));
            UIKit.Place(div1.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(col2X, 0f), new Vector2(2f, 56f));

            // Twin octagonal emblem sockets
            float sockX = col2X + 18f;
            socket1 = UIKit.NewIcon(plaque.transform, "socket", Art.WithAlpha(UIKit.Soft, 0.55f), 28f);
            if (socket1 != null) UIKit.Anchor(socket1.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(sockX, 0f));
            socket2 = UIKit.NewIcon(plaque.transform, "socket", Art.WithAlpha(UIKit.Soft, 0.55f), 28f);
            if (socket2 != null) UIKit.Anchor(socket2.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(sockX + 34f, 0f));

            float artX = sockX + 74f;
            var artLbl = UIKit.NewText(plaque.transform, "Artefacts Label", "ARTEFACTS", UIKit.FontBold, 14, UIKit.Soft);
            UIKit.Place(artLbl.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(artX, -15f), new Vector2(120f, 22f));
            artefactCountText = UIKit.NewText(plaque.transform, "Artefacts Value", "0/2", UIKit.FontMono, 24, UIKit.Cream);
            UIKit.Place(artefactCountText.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(artX, 14f), new Vector2(110f, 34f));

            float scoreX = artX + 124f;
            var scoreLbl = UIKit.NewText(plaque.transform, "Score Label", "SCORE", UIKit.FontBold, 14, UIKit.Soft);
            UIKit.Place(scoreLbl.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(scoreX, -15f), new Vector2(100f, 22f));
            scoreText = UIKit.NewText(plaque.transform, "Score Value", "0", UIKit.FontMono, 24, UIKit.GoldLight);
            UIKit.Place(scoreText.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(scoreX, 14f), new Vector2(116f, 34f));

            float goalDivX = scoreX + 108f;
            var div2 = UIKit.Line(plaque.transform, Art.WithAlpha(UIKit.GoldEdge, 0.45f));
            UIKit.Place(div2.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(goalDivX, 0f), new Vector2(2f, 56f));

            goalText = UIKit.NewText(plaque.transform, "Goal Text", "", UIKit.FontBody, 21, UIKit.Cream);
            goalText.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIKit.Place(goalText.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(goalDivX + 18f, 0f), new Vector2(360f, 44f));

            // Top-right Utility Cluster: Journal | ? | Mute | Pause
            float rx = -(36f + safe.z);
            float ry = -(26f + safe.w);
            rx = AddTopIconButton("pause", "II", OpenPause, rx, ry);
            muteButton = UIKit.IconButton(hud, Sound.I.Muted ? "speaker_off" : "speaker", UIKit.Style.Pill, ToggleMute, 66f, "M");
            UIKit.Anchor((RectTransform)muteButton.transform, Vector2.one, Vector2.one, new Vector2(rx, ry));
            rx -= 66f + 12f;
            rx = AddTopIconButton("help", "?", OpenHelp, rx, ry);

            var journalBtn = UIKit.NewButton(hud, "Journal", UIKit.Style.Pill, OpenJournal, 23, 160f, 66f, 0f, "book");
            UIKit.Anchor((RectTransform)journalBtn.transform, Vector2.one, Vector2.one, new Vector2(rx, ry));

            // Floating world prompt badge ("[E] Action") above active spot
            var wp = UIKit.Panel(hud, "World Prompt", UIKit.WoodGlass, UIKit.Gold, 10, 2, false);
            worldPromptRect = wp.rectTransform;
            worldPromptObj = wp.gameObject;
            UIKit.Place(worldPromptRect, Vector2.zero, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(300f, 54f));
            var keyChip = UIKit.Panel(wp.transform, "Key Chip", UIKit.Gold, UIKit.GoldLight, 6, 1, false);
            UIKit.Place(keyChip.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(12f, 0f), new Vector2(32f, 32f));
            var keyTxt = UIKit.NewText(keyChip.transform, "Key", "E", UIKit.FontBold, 19, UIKit.Ink, TextAnchor.MiddleCenter);
            UIKit.Stretch(keyTxt.rectTransform);
            worldPromptText = UIKit.NewText(wp.transform, "Prompt", "", UIKit.FontBold, 21, UIKit.Cream, TextAnchor.MiddleLeft);
            worldPromptText.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIKit.Place(worldPromptText.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(54f, 0f), new Vector2(260f, 40f));
            worldPromptObj.SetActive(false);

            // Bottom-left Movement Pad (compact gold-bordered dark Belian square pads)
            var left = UIKit.IconButton(hud, "arrow_left", UIKit.Style.Pill, null, 108f, "<");
            UIKit.SetLook(left, UIKit.WoodGlass, UIKit.GoldEdge, 2, 14);
            UIKit.Anchor((RectTransform)left.transform, Vector2.zero, Vector2.zero, new Vector2(36f + safe.x, 32f + safe.y));
            left.gameObject.AddComponent<HoldButton>().Direction = -1;

            var right = UIKit.IconButton(hud, "arrow_right", UIKit.Style.Pill, null, 108f, ">");
            UIKit.SetLook(right, UIKit.WoodGlass, UIKit.GoldEdge, 2, 14);
            UIKit.Anchor((RectTransform)right.transform, Vector2.zero, Vector2.zero, new Vector2(36f + safe.x + 124f, 32f + safe.y));
            right.gameObject.AddComponent<HoldButton>().Direction = 1;

            // Bottom-right Pua Red Dynamic Interact CTA
            interact = UIKit.NewButton(hud, "INSPECT", UIKit.Style.Danger, Interact, 26, 260f, 94f, 0f, "hand");
            UIKit.Anchor((RectTransform)interact.transform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-(36f + safe.z), 32f + safe.y));
            interact.gameObject.SetActive(false);

            mapCanvas = UIKit.NewCanvas(transform, "Map Canvas", 28);
            puzzleCanvas = UIKit.NewCanvas(transform, "Puzzle Canvas", 30);
            speechCanvas = UIKit.NewCanvas(transform, "Speech Canvas", 33);
            resultsCanvas = UIKit.NewCanvas(transform, "Results Canvas", 35);
            menuCanvas = UIKit.NewCanvas(transform, "Help and Pause Canvas", 40);

            // Speech toast: parchment bubble, bottom-center in room & top-center during puzzles
            var bubble = UIKit.Panel(speechCanvas, "Speech Bubble", UIKit.Cream, UIKit.ParchmentEdge, 14, 3, false);
            sayRect = bubble.rectTransform;
            UIKit.Place(sayRect, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 34f + safe.y), new Vector2(960f, 92f));
            sayText = UIKit.NewText(bubble.transform, "Text", "", UIKit.FontBody, 24, UIKit.Ink, TextAnchor.MiddleCenter);
            sayText.lineSpacing = 1.15f;
            UIKit.Stretch(sayText.rectTransform, 28f, 10f, 28f, 10f);
            sayPanel = bubble.gameObject;
            sayPanel.SetActive(false);
        }

        float AddTopIconButton(string icon, string fallback, System.Action onClick, float x, float y)
        {
            var b = UIKit.IconButton(hud, icon, UIKit.Style.Pill, onClick, 66f, fallback);
            UIKit.Anchor((RectTransform)b.transform, Vector2.one, Vector2.one, new Vector2(x, y));
            return x - 66f - 12f;
        }

        void ToggleMute()
        {
            Sound.I.ToggleMute();
            UIKit.SetButtonIcon(muteButton, Sound.I.Muted ? "speaker_off" : "speaker");
        }

        void RefreshTracker()
        {
            var g = Game.I;
            artefactCountText.text = g.Artefacts + "/2";
            scoreText.text = g.Score.ToString();

            // Light up octagonal emblem sockets as artefacts are registered (1 = Pua Kumbu, 2 = Terabai)
            if (socket1 != null)
            {
                bool lit1 = g.Artefacts >= 1;
                var s = Art.Icon(lit1 ? "socket_lit" : "socket");
                if (s != null) socket1.sprite = s;
                socket1.color = lit1 ? UIKit.Gold : Art.WithAlpha(UIKit.Soft, 0.5f);
            }
            if (socket2 != null)
            {
                bool lit2 = g.Artefacts >= 2;
                var s = Art.Icon(lit2 ? "socket_lit" : "socket");
                if (s != null) socket2.sprite = s;
                socket2.color = lit2 ? UIKit.Gold : Art.WithAlpha(UIKit.Soft, 0.5f);
            }

            string goal = g.ClueFound ? Data.goalPuzzle : Data.goalClue;
            goalText.text = "<color=#D9A441>Goal:</color> " + goal;
            float rightEdge = goalText.rectTransform.anchoredPosition.x + goalText.preferredWidth + 28f;
            trackerPill.sizeDelta = new Vector2(Mathf.Max(920f, rightEdge), 94f);
        }

        /// <summary>Shows a message in the parchment toast without obscuring the gallery or active puzzle.</summary>
        public void Say(string message, float seconds)
        {
            PlaceSpeech();
            sayText.text = message;
            sayPanel.SetActive(true);
            sayUntil = Time.time + seconds;
        }

        /// <summary>Top of the screen during a puzzle, bottom of the screen in the room.</summary>
        void PlaceSpeech()
        {
            if (puzzle != null)
                UIKit.Place(sayRect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -(12f + safe.w)), new Vector2(1060f, 76f));
            else
                UIKit.Place(sayRect, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 34f + safe.y), new Vector2(960f, 92f));
        }

        // ---------- windows (Journal, Help, Pause, Dark Belian Results) ----------

        void BuildWindows()
        {
            if (index == 0) mapWindow = MapSummaryModal.Build(mapCanvas, CloseMapSummary);
            if (mapWindow != null) mapWindow.SetActive(false);
            BuildHelpWindow();
            BuildJournalWindow();
            BuildPauseWindow();
            BuildResultsWindow();
        }

        public void OpenMapSummary()
        {
            if (mapWindow == null) mapWindow = MapSummaryModal.Build(mapCanvas, CloseMapSummary);
            if (worldPromptObj != null) worldPromptObj.SetActive(false);
            mapWindow.SetActive(true);
        }

        void CloseMapSummary()
        {
            if (mapWindow != null) mapWindow.SetActive(false);
        }

        void BuildHelpWindow()
        {
            var w = UIKit.NewWindow(menuCanvas, "Help", "MUSEUM GUIDE & HELP", new Vector2(1200f, 825f), "help");
            UIKit.HeaderButton(w, "close", UIKit.Style.Close, CloseHelp, 52f, "X");
            helpWindow = w.Root.gameObject;

            // Current Objective card
            var objCard = UIKit.Panel(w.Body, "Objective Card", UIKit.Paper, UIKit.ParchmentEdge, 12, 2, false);
            UIKit.Anchors(objCard.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(0f, -110f), Vector2.zero);
            var objTag = UIKit.NewText(objCard.transform, "Tag", "CURRENT OBJECTIVE", UIKit.FontBold, 17, UIKit.PuaRed);
            UIKit.Place(objTag.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -14f), new Vector2(400f, 26f));
            helpObjectiveText = UIKit.NewText(objCard.transform, "Objective", "", UIKit.FontBody, 23, UIKit.Ink, TextAnchor.UpperLeft);
            UIKit.Anchors(helpObjectiveText.rectTransform, Vector2.zero, Vector2.one, new Vector2(24f, 12f), new Vector2(-24f, -44f));

            // Guardian Hint interactive card
            var hintCard = UIKit.Panel(w.Body, "Guardian Hint Card", UIKit.HeaderCream, UIKit.ParchmentEdge, 12, 2, false);
            UIKit.Anchors(hintCard.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(0f, -248f), new Vector2(0f, -124f));

            var hintTag = UIKit.NewText(hintCard.transform, "Hint Tag", "GUARDIAN HINT", UIKit.FontBold, 17, UIKit.PuaRed);
            UIKit.Place(hintTag.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -14f), new Vector2(360f, 26f));

            helpHintBoxText = UIKit.NewText(hintCard.transform, "Hint Body", "", UIKit.FontBody, 22, UIKit.Ink, TextAnchor.MiddleLeft);
            helpHintBoxText.lineSpacing = 1.16f;
            UIKit.Anchors(helpHintBoxText.rectTransform, Vector2.zero, Vector2.one, new Vector2(24f, 12f), new Vector2(-336f, -40f));

            helpRevealBtn = UIKit.NewButton(hintCard.transform, "REVEAL HINT", UIKit.Style.Primary, RevealHelpHint, 21, 260f, 64f, 0f, "bulb");
            UIKit.Anchor((RectTransform)helpRevealBtn.transform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-24f, 0f));

            // General museum tips card
            var tipsCard = UIKit.Panel(w.Body, "Tips Card", UIKit.Paper, UIKit.CreamEdge, 12, 2, false);
            UIKit.Anchors(tipsCard.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(0f, -264f));
            var tipsText = UIKit.NewText(tipsCard.transform, "Tips", Content.HelpGeneral, UIKit.FontBody, 20, UIKit.Ink, TextAnchor.UpperLeft);
            tipsText.lineSpacing = 1.12f;
            UIKit.Stretch(tipsText.rectTransform, 24f, 16f, 24f, 16f);

            helpWindow.SetActive(false);
        }

        void RevealHelpHint()
        {
            CountHint();
            helpHintBoxText.text = "<b>Museum Guardian:</b> " + Data.hint;
            helpHintBoxText.color = UIKit.Ink;
            UIKit.SetEnabled(helpRevealBtn, false);
            UIKit.SetButtonLabel(helpRevealBtn, "HINT SHOWN", 21, 260f, 64f);
        }

        void CountHint()
        {
            if (hintRevealed) return;
            hintRevealed = true;
            Game.I.HintsThisLevel++;
        }

        void BuildJournalWindow()
        {
            var w = UIKit.NewWindow(menuCanvas, "Journal", "MUSEUM JOURNAL", new Vector2(1460f, 770f), "book");
            UIKit.HeaderButton(w, "close", UIKit.Style.Close, CloseJournal, 52f, "X");
            journalWindow = w.Root.gameObject;

            var summaryBar = UIKit.Panel(w.Body, "Summary Bar", UIKit.HeaderCream, UIKit.CreamEdge, 12, 2, false);
            UIKit.Anchors(summaryBar.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(0f, -72f), Vector2.zero);
            journalSummaryText = UIKit.NewText(summaryBar.transform, "Summary", "", UIKit.FontBold, 23, UIKit.Ink, TextAnchor.MiddleLeft);
            UIKit.Stretch(journalSummaryText.rectTransform, 24f, 6f, 24f, 6f);

            journalGrid = UIKit.Node(w.Body, "Cards Grid");
            UIKit.Stretch(journalGrid, 0f, 0f, 0f, 92f);

            journalWindow.SetActive(false);
        }

        void PopulateJournalCards()
        {
            UIKit.Clear(journalGrid);
            var g = Game.I;
            journalSummaryText.text = "Artefacts Registered: <color=#8C1D18>" + g.Artefacts + "/2</color>     ·     Current Hall: " + Data.shortName + "     ·     Score: " + g.Score;

            string[] thumbs = { "Art/Objects/journal", "Art/Puzzles/pua_motif", "Art/Puzzles/terabai_card" };
            string[] tags = { "FIELD RECORD", "ARTEFACT 1 / 2", "ARTEFACT 2 / 2" };

            float cardW = 446f;
            float gap = 26f;
            for (int i = 0; i < Content.Levels.Length; i++)
            {
                bool unlocked = g.Cards != null && i < g.Cards.Length && g.Cards[i];
                var lvl = Content.Levels[i];
                var card = UIKit.Panel(journalGrid, "Card " + (i + 1), unlocked ? UIKit.Paper : UIKit.HeaderCream, unlocked ? UIKit.ParchmentEdge : UIKit.CreamEdge, 14, 2, false);
                float cx = (i - 1) * (cardW + gap);
                UIKit.Place(card.rectTransform, UIKit.Center, UIKit.Center, new Vector2(cx, 0f), new Vector2(cardW, 536f));

                if (unlocked)
                {
                    // Dark thumbnail frame at top
                    var frame = UIKit.Panel(card.transform, "Thumb Frame", UIKit.WoodDeep, UIKit.GoldEdge, 10, 2, false);
                    UIKit.Place(frame.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(398f, 198f));
                    var pic = Art.Load(thumbs[i]);
                    if (pic != null)
                    {
                        var img = UIKit.NewImage(frame.transform, "Thumb", pic, Color.white);
                        img.preserveAspect = true;
                        UIKit.Stretch(img.rectTransform, 12f, 12f, 12f, 12f);
                    }

                    var tag = UIKit.NewText(card.transform, "Tag", tags[i] + "  ·  UNLOCKED", UIKit.FontBold, 16, UIKit.PuaRed);
                    UIKit.Place(tag.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -234f), new Vector2(398f, 26f));

                    var nameT = UIKit.NewText(card.transform, "Name", lvl.factTitle.ToUpperInvariant(), UIKit.FontTitle, 26, UIKit.Ink);
                    UIKit.Place(nameT.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -264f), new Vector2(398f, 40f));

                    var factT = UIKit.NewText(card.transform, "Fact", lvl.fact, UIKit.FontBody, 21, UIKit.Ink, TextAnchor.UpperLeft);
                    factT.lineSpacing = 1.24f;
                    UIKit.Anchors(factT.rectTransform, Vector2.zero, Vector2.one, new Vector2(24f, 22f), new Vector2(-24f, -312f));
                }
                else
                {
                    var lockIcon = UIKit.NewIcon(card.transform, "lock", Art.WithAlpha(UIKit.InkSoft, 0.55f), 64f);
                    if (lockIcon != null) UIKit.Anchor(lockIcon.rectTransform, UIKit.Center, UIKit.Center, new Vector2(0f, 70f));

                    var tag = UIKit.NewText(card.transform, "Tag", tags[i], UIKit.FontBold, 17, UIKit.InkSoft, TextAnchor.MiddleCenter);
                    UIKit.Place(tag.rectTransform, UIKit.Center, UIKit.Center, new Vector2(0f, -4f), new Vector2(380f, 30f));

                    var titleLocked = UIKit.NewText(card.transform, "Locked Title", "LOCKED ENTRY", UIKit.FontTitle, 26, UIKit.InkSoft, TextAnchor.MiddleCenter);
                    UIKit.Place(titleLocked.rectTransform, UIKit.Center, UIKit.Center, new Vector2(0f, -46f), new Vector2(380f, 40f));

                    var note = UIKit.NewText(card.transform, "Note", "Solve the puzzle in the " + lvl.shortName + " to unlock this Did You Know? heritage card.", UIKit.FontBody, 20, UIKit.InkSoft, TextAnchor.MiddleCenter);
                    note.lineSpacing = 1.25f;
                    UIKit.Place(note.rectTransform, UIKit.Center, UIKit.Center, new Vector2(0f, -124f), new Vector2(360f, 100f));
                }
            }
        }

        void BuildPauseWindow()
        {
            var w = UIKit.NewWindow(menuCanvas, "Pause", "GAME PAUSED", new Vector2(880f, 730f), "pause", true);
            UIKit.HeaderButton(w, "close", UIKit.Style.Close, ClosePause, 52f, "X");
            pauseWindow = w.Root.gameObject;

            var summary = UIKit.Panel(w.Body, "Status Box", UIKit.WoodDeep, Art.WithAlpha(UIKit.GoldEdge, 0.6f), 12, 2, false);
            UIKit.Anchors(summary.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(0f, -70f), Vector2.zero);
            pauseSummaryText = UIKit.NewText(summary.transform, "Summary", "", UIKit.FontBold, 22, UIKit.GoldLight, TextAnchor.MiddleCenter);
            UIKit.Stretch(pauseSummaryText.rectTransform, 18f, 6f, 18f, 6f);

            // Live audio sliders
            pauseMusicSlider = BuildPauseSlider(w.Body, "Music", -94f, Sound.I.MusicVolume, v =>
            {
                Sound.I.SetMusicVolume(v);
                RefreshPauseAudio();
            }, out pauseMusicVal);

            pauseSfxSlider = BuildPauseSlider(w.Body, "Sound SFX", -174f, Sound.I.SfxVolume, v =>
            {
                Sound.I.SetSfxVolume(v);
                RefreshPauseAudio();
            }, out pauseSfxVal);

            // Primary action buttons
            var resume = UIKit.NewButton(w.Body, "RESUME", UIKit.Style.Primary, ClosePause, 26, 0f, 76f, 816f, "play");
            UIKit.Anchor((RectTransform)resume.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -278f));

            var save = UIKit.NewButton(w.Body, "SAVE GAME", UIKit.Style.Secondary, SaveGame, 25, 0f, 74f, 816f, "check");
            UIKit.SetLook(save, UIKit.Green, Art.Hex("468C64"), 2, 10);
            UIKit.Anchor((RectTransform)save.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -370f));

            // Bottom split row: Restart Level + Main Menu
            var restart = UIKit.NewButton(w.Body, "RESTART LEVEL", UIKit.Style.Secondary, RestartLevel, 23, 0f, 70f, 398f, "refresh");
            UIKit.Anchor((RectTransform)restart.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -464f));

            var home = UIKit.NewButton(w.Body, "MAIN MENU", UIKit.Style.Secondary, MainMenu, 23, 0f, 70f, 398f, "home");
            UIKit.Anchor((RectTransform)home.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(0f, -464f));

            pauseWindow.SetActive(false);
        }

        Slider BuildPauseSlider(RectTransform body, string label, float y, float initial, System.Action<float> onChange, out Text valText)
        {
            var row = UIKit.Panel(body, label + " Row", UIKit.WoodDeep, Art.WithAlpha(UIKit.GoldEdge, 0.45f), 10, 1, false);
            UIKit.Anchors(row.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(0f, y - 66f), new Vector2(0f, y));

            var lbl = UIKit.NewText(row.transform, "Label", label, UIKit.FontBold, 22, UIKit.Cream);
            UIKit.Place(lbl.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(22f, 0f), new Vector2(170f, 44f));

            var s = UIKit.NewSlider(row.transform, label + " Slider", initial, onChange, new Vector2(480f, 44f));
            UIKit.Anchor((RectTransform)s.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(204f, 0f));

            valText = UIKit.NewText(row.transform, "Value", "", UIKit.FontMono, 22, UIKit.GoldLight, TextAnchor.MiddleRight);
            UIKit.Place(valText.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-22f, 0f), new Vector2(96f, 44f));
            return s;
        }

        void RefreshPauseAudio()
        {
            if (pauseMusicVal != null) pauseMusicVal.text = Mathf.RoundToInt(Sound.I.MusicVolume * 100f) + "%";
            if (pauseSfxVal != null) pauseSfxVal.text = Mathf.RoundToInt(Sound.I.SfxVolume * 100f) + "%";
            if (pauseMusicSlider != null) pauseMusicSlider.SetValueWithoutNotify(Sound.I.MusicVolume);
            if (pauseSfxSlider != null) pauseSfxSlider.SetValueWithoutNotify(Sound.I.SfxVolume);
        }

        void BuildResultsWindow()
        {
            var root = UIKit.Node(resultsCanvas, "Results");
            UIKit.Stretch(root);
            resultsWindow = root.gameObject;

            var dim = UIKit.NewImage(root, "Dim", null, new Color(0f, 0f, 0f, 0.68f), false, true);
            UIKit.Stretch(dim.rectTransform);

            // Dark Belian Wood modal shell (matching design.pdf p. 7)
            var panel = UIKit.Panel(root, "Results Panel", UIKit.WoodPanel, UIKit.GoldEdge, 18, 3, true);
            UIKit.Place(panel.rectTransform, UIKit.Center, UIKit.Center, Vector2.zero, new Vector2(1140f, 770f));

            // Top centered title band
            resLevelTag = UIKit.NewText(panel.transform, "Level Tag", "LEVEL 1 COMPLETE", UIKit.FontBold, 19, UIKit.Gold, TextAnchor.MiddleCenter);
            UIKit.Place(resLevelTag.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -34f), new Vector2(800f, 30f));

            resTitle = UIKit.NewText(panel.transform, "Title", "ENTRANCE HALL CLEARED", UIKit.FontTitle, 44, UIKit.Cream, TextAnchor.MiddleCenter);
            UIKit.Place(resTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -68f), new Vector2(1040f, 62f));

            var topLine = UIKit.Line(panel.transform, Art.WithAlpha(UIKit.GoldEdge, 0.45f));
            UIKit.Anchors(topLine.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(36f, -148f), new Vector2(-36f, -146f));

            // Badge earned row
            var badgeBox = UIKit.Panel(panel.transform, "Badge Box", UIKit.WoodDeep, Art.WithAlpha(UIKit.GoldEdge, 0.55f), 12, 2, false);
            UIKit.Anchors(badgeBox.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(44f, -264f), new Vector2(-44f, -168f));

            resBadgeCircle = UIKit.Panel(badgeBox.transform, "Badge Icon BG", UIKit.Gold, UIKit.GoldLight, 32, 2, false);
            UIKit.Place(resBadgeCircle.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(22f, 0f), new Vector2(64f, 64f));
            var medalIcon = UIKit.NewIcon(resBadgeCircle.transform, "medal", UIKit.Ink, 34f);
            if (medalIcon != null) UIKit.Anchor(medalIcon.rectTransform, UIKit.Center, UIKit.Center, Vector2.zero);

            resBadgeLabel = UIKit.NewText(badgeBox.transform, "Badge Tier", "GOLD BADGE EARNED", UIKit.FontBold, 17, UIKit.Gold);
            UIKit.Place(resBadgeLabel.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(106f, -16f), new Vector2(520f, 26f));

            resBadgeName = UIKit.NewText(badgeBox.transform, "Badge Name", "ARCHIVE EXPLORER", UIKit.FontTitle, 28, UIKit.Cream);
            UIKit.Place(resBadgeName.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(106f, 14f), new Vector2(560f, 40f));

            resBadgeNote = UIKit.NewText(badgeBox.transform, "Badge Note", "No hints used!", UIKit.FontBody, 22, UIKit.Soft, TextAnchor.MiddleRight);
            UIKit.Place(resBadgeNote.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-26f, 0f), new Vector2(300f, 40f));

            // 5-metric stat strip
            float stripY = -284f;
            float boxW = 198f;
            float gap = 15f;
            float startX = 44f;
            resPointsVal = MakeMetricBox(panel.transform, "Level Points", startX + (boxW + gap) * 0, stripY, boxW, UIKit.Gold);
            resTimeVal = MakeMetricBox(panel.transform, "Time Taken", startX + (boxW + gap) * 1, stripY, boxW, UIKit.Cream);
            resHintsVal = MakeMetricBox(panel.transform, "Hints Used", startX + (boxW + gap) * 2, stripY, boxW, UIKit.Cream);
            resArtefactsVal = MakeMetricBox(panel.transform, "Artefacts", startX + (boxW + gap) * 3, stripY, boxW, UIKit.Cream);
            resTotalVal = MakeMetricBox(panel.transform, "Total Score", startX + (boxW + gap) * 4, stripY, boxW, UIKit.GoldLight);

            // Parchment Cream "Did You Know?" card
            var factCard = UIKit.Panel(panel.transform, "Did You Know Card", UIKit.Paper, UIKit.ParchmentEdge, 14, 3, false);
            UIKit.Anchors(factCard.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(44f, -630f), new Vector2(-44f, -432f));

            resFactTitle = UIKit.NewText(factCard.transform, "Fact Header", "DID YOU KNOW?", UIKit.FontBold, 19, UIKit.PuaRed);
            UIKit.Place(resFactTitle.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -20f), new Vector2(960f, 30f));

            resFactBody = UIKit.NewText(factCard.transform, "Fact Body", "", UIKit.FontBody, 24, UIKit.Ink, TextAnchor.UpperLeft);
            resFactBody.lineSpacing = 1.28f;
            UIKit.Anchors(resFactBody.rectTransform, Vector2.zero, Vector2.one, new Vector2(28f, 18f), new Vector2(-28f, -58f));

            // Full-width Gold CTA button
            resultsNext = UIKit.NewButton(panel.transform, "NEXT", UIKit.Style.Primary, NextLevel, 28, 0f, 84f, 1052f, "arrow_right", true);
            UIKit.Anchor((RectTransform)resultsNext.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 36f));

            resultsWindow.SetActive(false);
        }

        Text MakeMetricBox(Transform parent, string label, float x, float topY, float width, Color valColor)
        {
            var box = UIKit.Panel(parent, label, UIKit.WoodDeep, Art.WithAlpha(UIKit.GoldEdge, 0.40f), 12, 2, false);
            UIKit.Place(box.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x, topY), new Vector2(width, 126f));

            var lbl = UIKit.NewText(box.transform, "Label", label, UIKit.FontBody, 18, UIKit.Soft, TextAnchor.MiddleCenter);
            UIKit.Anchors(lbl.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(8f, -46f), new Vector2(-8f, -14f));

            var val = UIKit.NewText(box.transform, "Value", "0", UIKit.FontTitle, 36, valColor, TextAnchor.MiddleCenter);
            UIKit.Anchors(val.rectTransform, Vector2.zero, new Vector2(1f, 0.62f), new Vector2(8f, 12f), new Vector2(-8f, -4f));
            return val;
        }

        public void OpenHelp()
        {
            if (PuzzleFinishing) return;
            helpObjectiveText.text = Game.I.ClueFound
                ? "Inspect the glowing " + Data.displayName + " and complete the puzzle before the countdown expires."
                : "Walk to the " + Data.clueName + " in the " + Data.shortName + " and press Examine first.";

            if (hintRevealed)
            {
                helpHintBoxText.text = "<b>Museum Guardian:</b> " + Data.hint;
                helpHintBoxText.color = UIKit.Ink;
                UIKit.SetEnabled(helpRevealBtn, false);
                UIKit.SetButtonLabel(helpRevealBtn, "HINT SHOWN", 21, 260f, 64f);
            }
            else
            {
                helpHintBoxText.text = "Need help solving this gallery? Reveal a Guardian Hint (counts as 1 hint toward your level badge).";
                helpHintBoxText.color = UIKit.InkSoft;
                UIKit.SetEnabled(helpRevealBtn, true);
                UIKit.SetButtonLabel(helpRevealBtn, "REVEAL HINT", 21, 260f, 64f);
            }
            if (worldPromptObj != null) worldPromptObj.SetActive(false);
            helpWindow.SetActive(true);
        }

        void CloseHelp()
        {
            helpWindow.SetActive(false);
        }

        public void OpenJournal()
        {
            PopulateJournalCards();
            if (worldPromptObj != null) worldPromptObj.SetActive(false);
            journalWindow.SetActive(true);
        }

        void CloseJournal()
        {
            journalWindow.SetActive(false);
        }

        public void OpenPause()
        {
            if (PuzzleFinishing) return;
            var g = Game.I;
            pauseSummaryText.text = Data.shortName.ToUpperInvariant() + "   ·   Artefacts " + g.Artefacts + "/2   ·   Score " + g.Score;
            RefreshPauseAudio();
            if (worldPromptObj != null) worldPromptObj.SetActive(false);
            pauseWindow.SetActive(true);
        }

        void ClosePause()
        {
            pauseWindow.SetActive(false);
        }

        void SaveGame()
        {
            Game.I.Save(index);
            ClosePause();
            Say("Game saved! Choose CONTINUE on the main menu to return to this gallery.", 4f);
        }

        void RestartLevel()
        {
            Game.I.StartLevel(index);
        }

        void MainMenu()
        {
            Game.I.Save(index);
            Game.I.ShowMenu();
        }

        void NextLevel()
        {
            Game.I.NextLevel();
        }

        // ---------- interacting ----------

        void Interact()
        {
            if (IsMapOpen)
            {
                CloseMapSummary();
                return;
            }
            if (nearest == null || AnyOverlayOpen) return;
            switch (nearest.kind)
            {
                case Kind.Guardian:
                {
                    CountHint();
                    Say("<b>Museum Guardian:</b> " + Data.hint, 6f);
                    break;
                }
                case Kind.Clue:
                {
                    bool firstTime = !Game.I.ClueFound;
                    Game.I.ClueFound = true;
                    RefreshTracker();
                    Sound.I.Play("success");
                    Say(Data.clueText, 6f);
                    if (index == 0) OpenMapSummary();
                    if (firstTime && index == 2) StartCoroutine(LightsOn());
                    break;
                }
                case Kind.Display:
                {
                    if (!Game.I.ClueFound)
                    {
                        Sound.I.Play("wrong");
                        Say("Locked. Examine the " + Data.clueName + " first.", 4f);
                    }
                    else
                    {
                        OpenPuzzle();
                    }
                    break;
                }
            }
        }

        IEnumerator LightsOn()
        {
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / 0.8f;
                float k = Mathf.Clamp01(t);
                if (darkness != null) darkness.color = new Color(0f, 0f, 0f, Mathf.Lerp(0.52f, 0.14f, k));
                if (spotlight != null) spotlight.color = new Color(1f, 0.85f, 0.55f, Mathf.Lerp(0f, 0.58f, k));
                yield return null;
            }
        }

        void OpenPuzzle()
        {
            if (puzzle != null) return;
            CloseMapSummary();
            if (index == 0) puzzle = gameObject.AddComponent<JournalPuzzle>();
            else if (index == 1) puzzle = gameObject.AddComponent<SlidePuzzle>();
            else puzzle = gameObject.AddComponent<MatchPuzzle>();
            sayPanel.SetActive(false);
            if (worldPromptObj != null) worldPromptObj.SetActive(false);
            puzzle.Begin(this, puzzleCanvas, Data.timerSeconds, OnPuzzleSolved, OnPuzzleClosed);
        }

        void OnPuzzleClosed()
        {
            puzzle = null;
            PlaceSpeech();
        }

        void OnPuzzleSolved(int points)
        {
            puzzle = null;
            // Nothing may stay open above Results: Restart or Save there would replay a level that is already scored
            CloseHelp();
            ClosePause();
            sayPanel.SetActive(false);
            float seconds = Time.time - Game.I.LevelStartTime;
            int hints = Game.I.HintsThisLevel;
            Game.I.CompleteLevel(points);
            RefreshTracker();
            ShowResults(points, seconds, hints);
        }

        void ShowResults(int points, float seconds, int hints)
        {
            var g = Game.I;
            bool gold = hints == 0;
            resLevelTag.text = "LEVEL " + (index + 1) + " COMPLETE";
            resTitle.text = Data.shortName.ToUpperInvariant() + " CLEARED";

            resBadgeLabel.text = gold ? "GOLD BADGE EARNED" : "SILVER BADGE EARNED";
            resBadgeLabel.color = gold ? UIKit.Gold : Art.Hex("D0D6DE");
            resBadgeName.text = Data.badge.ToUpperInvariant();
            resBadgeNote.text = gold ? "No hints used!" : (hints == 1 ? "1 hint used" : hints + " hints used");
            if (resBadgeCircle != null)
            {
                resBadgeCircle.sprite = Art.Rounded(gold ? UIKit.Gold : Art.Hex("B8C0CC"), gold ? UIKit.GoldLight : Art.Hex("E2E7EE"), 32, 2);
                resBadgeCircle.type = Image.Type.Sliced;
            }

            resPointsVal.text = "+" + points;
            resTimeVal.text = FormatTime(seconds);
            resHintsVal.text = hints.ToString();
            resArtefactsVal.text = g.Artefacts + "/2";
            resTotalVal.text = g.Score.ToString();

            resFactTitle.text = "DID YOU KNOW?  ·  " + Data.factTitle.ToUpperInvariant();
            resFactBody.text = Data.fact;

            bool last = index == Content.Levels.Length - 1;
            UIKit.SetButtonLabel(resultsNext, last ? "OPEN THE SECRET EXIT" : "NEXT", 28, 0f, 84f);

            if (worldPromptObj != null) worldPromptObj.SetActive(false);
            resultsWindow.SetActive(true);
            Sound.I.Play("success");
        }

        public static string FormatTime(float seconds)
        {
            int s = Mathf.Max(0, Mathf.RoundToInt(seconds));
            return (s / 60) + ":" + (s % 60).ToString("00");
        }

        // ---------- every frame ----------

        void Update()
        {
            if (player == null) return;
            bool overlay = AnyOverlayOpen;
            player.Frozen = overlay;
            if (IsMenuOpen) Game.I.LevelStartTime += Time.deltaTime;     // Time Taken stops with the puzzle timer

            Spot best = null;
            float bestDistance = Reach;
            foreach (var s in spots)
            {
                float d = Mathf.Abs(player.X - s.x);
                if (d < bestDistance)
                {
                    bestDistance = d;
                    best = s;
                }
            }
            nearest = overlay ? null : best;

            bool keepInteractForMap = IsMapOpen && best != null;
            interact.gameObject.SetActive(nearest != null || keepInteractForMap);
            Spot promptSpot = nearest != null ? nearest : (keepInteractForMap ? best : null);
            if (promptSpot != null && promptSpot.prompt != interactLabel)
            {
                interactLabel = promptSpot.prompt;
                UIKit.SetButtonLabel(interact, interactLabel, 26, 260f, 94f);
            }

            foreach (var s in spots)
            {
                float target = s == nearest ? 0.42f + 0.18f * Mathf.Sin(Time.time * 4f) : 0f;
                Color c = s.glow.color;
                c.a = Mathf.MoveTowards(c.a, target, Time.deltaTime * 2.5f);
                s.glow.color = c;
            }

            if (IsMapOpen && Keys.InteractDown) CloseMapSummary();
            else if (nearest != null && Keys.InteractDown) Interact();

            if (Keys.JournalDown && !resultsWindow.activeSelf && puzzle == null && !helpWindow.activeSelf && !pauseWindow.activeSelf && !IsMapOpen)
            {
                if (journalWindow.activeSelf) CloseJournal();
                else OpenJournal();
            }

            if (Keys.HelpDown && !resultsWindow.activeSelf && !pauseWindow.activeSelf && !journalWindow.activeSelf && !IsMapOpen)
            {
                if (helpWindow.activeSelf) CloseHelp();
                else OpenHelp();
            }

            if (Keys.BackDown)
            {
                if (helpWindow.activeSelf) CloseHelp();
                else if (journalWindow.activeSelf) CloseJournal();
                else if (pauseWindow.activeSelf) ClosePause();
                else if (IsMapOpen) CloseMapSummary();
                else if (!resultsWindow.activeSelf) OpenPause();
            }

            if (sayPanel.activeSelf && Time.time > sayUntil) sayPanel.SetActive(false);
        }

        void LateUpdate()
        {
            var cam = Game.I != null ? Game.I.Cam : null;
            if (cam == null || player == null) return;
            float half = cam.orthographicSize * cam.aspect;
            float x = WorldWidth <= half * 2f ? WorldWidth / 2f : Mathf.Clamp(player.X, half, WorldWidth - half);
            cam.transform.position = new Vector3(x, WorldHeight / 2f, -10f);

            UpdateWorldPrompt(cam);
        }

        void UpdateWorldPrompt(Camera cam)
        {
            if (worldPromptObj == null) return;
            if (nearest == null || AnyOverlayOpen)
            {
                worldPromptObj.SetActive(false);
                return;
            }
            string wpText = nearest.worldPrompt;
            if (nearest.kind == Kind.Display && !Game.I.ClueFound)
                wpText = "Locked · " + Data.goalClue + " first";

            worldPromptText.text = wpText;
            float width = Mathf.Max(220f, 54f + worldPromptText.preferredWidth + 24f);
            worldPromptRect.sizeDelta = new Vector2(width, 52f);

            float worldY = Mathf.Clamp(Mathf.Max(nearest.topY + 0.35f, FloorY + 4.1f), FloorY + 3.0f, WorldHeight - 2.0f);
            Vector3 vp = cam.WorldToViewportPoint(new Vector3(nearest.x, worldY, 0f));
            Vector2 vpAnchor = new Vector2(Mathf.Clamp(vp.x, 0.14f, 0.86f), Mathf.Clamp(vp.y, 0.24f, 0.78f));
            worldPromptRect.anchorMin = vpAnchor;
            worldPromptRect.anchorMax = vpAnchor;
            worldPromptRect.pivot = new Vector2(0.5f, 0f);
            worldPromptRect.anchoredPosition = Vector2.zero;
            worldPromptObj.SetActive(true);
        }
    }
}
