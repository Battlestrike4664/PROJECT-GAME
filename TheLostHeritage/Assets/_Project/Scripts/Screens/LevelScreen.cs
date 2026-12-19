using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace LostHeritage
{
    /// <summary>
    /// One museum room.
    /// World: background, Museum Guardian, clue, display case and the player, 38.4 x 10.8 world units (two screens wide).
    /// HUD: Artefacts x/2 and score, Journal, Help (?), Pause, hold-to-walk arrows, Interact button, speech bubble.
    /// Panels: Help, Journal, Pause, Results. The room's puzzle opens on top when the display case is inspected.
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
            public string prompt;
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

        RectTransform hud, puzzleCanvas, speechCanvas, resultsCanvas, menuCanvas, trackerPill, sayRect;
        Text tracker, sayText;
        GameObject sayPanel;
        float sayUntil;
        Button interact;
        string interactLabel = "";

        GameObject helpWindow, journalWindow, pauseWindow, resultsWindow;
        Text helpText, journalText, resultsTitle, resultsText;
        Button resultsNext;
        PuzzleBase puzzle;

        /// <summary>True while Help or Pause is open (the puzzle timer pauses).</summary>
        public bool IsMenuOpen
        {
            get { return helpWindow.activeSelf || pauseWindow.activeSelf; }
        }

        bool AnyOverlayOpen
        {
            get { return IsMenuOpen || journalWindow.activeSelf || resultsWindow.activeSelf || puzzle != null; }
        }

        public void Build(Content.Level level, int levelIndex)
        {
            Data = level;
            index = levelIndex;
            Player.Hold = 0;
            safe = UIKit.SafeInsets();
            Sound.I.Music(level.music);
            BuildWorld();
            BuildHud();
            BuildWindows();
            RefreshTracker();
            Say(level.name + ". " + level.intro, 6f);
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
            AddSpot(Kind.Guardian, GuardianX, "Need a Hint?", Art.Load("Art/Characters/guardian", Art.StandInGuardian), FloorY, 3.7f);
            AddSpot(Kind.Clue, ClueX, "Examine", Art.Load("Art/Objects/" + Data.clueSprite, ClueStandIn), clueBottom[index], clueHeight[index]);
            AddSpot(Kind.Display, DisplayX, "Inspect", Art.Load("Art/Objects/" + Data.displaySprite, DisplayStandIn), FloorY, index == 2 ? 3.9f : 3.3f);

            var playerObject = new GameObject("Player");
            playerObject.transform.SetParent(world, false);
            playerObject.transform.localPosition = new Vector3(StartX, FloorY, 0f);
            player = playerObject.AddComponent<Player>();
            player.Setup(3.4f, 0.8f, WorldWidth - 0.8f);

            if (index == 2)
            {
                // the Craft and Shield Exhibition starts dark; the wall switch turns the spotlight on
                darkness = Art.NewSprite(world, "Darkness", Art.Solid(), 15);
                darkness.color = new Color(0f, 0f, 0f, 0.5f);
                Art.FitBox(darkness.transform, darkness.sprite, WorldWidth, WorldHeight, middle);
                spotlight = Art.NewSprite(world, "Spotlight", Art.Cone(), 16);
                spotlight.color = new Color(1f, 0.85f, 0.55f, 0f);
                Art.FitBox(spotlight.transform, spotlight.sprite, 5f, 8.6f, new Vector2(DisplayX, FloorY + 4.3f));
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

        void AddSpot(Kind kind, float x, string prompt, Sprite sprite, float bottom, float height)
        {
            var glow = Art.NewSprite(world, kind + " Glow", Art.SoftCircle(), -5);
            glow.color = new Color(1f, 0.82f, 0.4f, 0f);
            Art.FitBox(glow.transform, glow.sprite, height * 1.8f, height * 1.5f, new Vector2(x, bottom + height * 0.5f));
            var sr = Art.NewSprite(world, kind.ToString(), sprite, kind == Kind.Guardian ? 4 : 2);
            Art.FitBottom(sr.transform, sprite, height, new Vector2(x, bottom));
            var spot = new Spot();
            spot.kind = kind;
            spot.x = x;
            spot.prompt = prompt;
            spot.glow = glow;
            spots.Add(spot);
        }

        // ---------- HUD ----------

        void BuildHud()
        {
            hud = UIKit.NewCanvas(transform, "HUD Canvas", 20);

            var pill = UIKit.Panel(hud, "Tracker", UIKit.PillFill, UIKit.Edge, 12, 2, false);
            trackerPill = pill.rectTransform;
            UIKit.Place(trackerPill, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f + safe.x, -(36f + safe.w)), new Vector2(400f, 60f));
            tracker = UIKit.NewText(pill.transform, "Text", "", UIKit.FontBold, 26, UIKit.Cream, TextAnchor.MiddleCenter);
            UIKit.Stretch(tracker.rectTransform);

            var room = UIKit.NewText(hud, "Room Name", Data.name, UIKit.FontBody, 22, UIKit.Soft);
            UIKit.Place(room.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(46f + safe.x, -(104f + safe.w)), new Vector2(900f, 36f));
            UIKit.AddShadow(room);

            float x = -(40f + safe.z);
            x = TopButton("Pause", OpenPause, x);
            x = TopButton("?", OpenHelp, x);
            TopButton("Journal", OpenJournal, x);

            var left = UIKit.NewButton(hud, "←", UIKit.Style.Secondary, null, 64, 0f, 150f, 150f);
            UIKit.Anchor((RectTransform)left.transform, Vector2.zero, Vector2.zero, new Vector2(40f + safe.x, 40f + safe.y));
            left.gameObject.AddComponent<HoldButton>().Direction = -1;
            var right = UIKit.NewButton(hud, "→", UIKit.Style.Secondary, null, 64, 0f, 150f, 150f);
            UIKit.Anchor((RectTransform)right.transform, Vector2.zero, Vector2.zero, new Vector2(40f + safe.x + 174f, 40f + safe.y));
            right.gameObject.AddComponent<HoldButton>().Direction = 1;

            interact = UIKit.NewButton(hud, "Inspect", UIKit.Style.Primary, Interact, 34, 320f, 120f);
            UIKit.Anchor((RectTransform)interact.transform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-(40f + safe.z), 40f + safe.y));
            interact.gameObject.SetActive(false);

            puzzleCanvas = UIKit.NewCanvas(transform, "Puzzle Canvas", 30);
            speechCanvas = UIKit.NewCanvas(transform, "Speech Canvas", 33);
            resultsCanvas = UIKit.NewCanvas(transform, "Results Canvas", 35);
            menuCanvas = UIKit.NewCanvas(transform, "Help and Pause Canvas", 40);

            var bubble = UIKit.Panel(speechCanvas, "Speech Bubble", UIKit.Parchment, UIKit.ParchmentEdge, 16, 3, false);
            sayRect = bubble.rectTransform;
            UIKit.Place(sayRect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -(160f + safe.w)), new Vector2(1180f, 150f));
            sayText = UIKit.NewText(bubble.transform, "Text", "", UIKit.FontBody, 28, UIKit.Brown, TextAnchor.MiddleCenter);
            UIKit.Stretch(sayText.rectTransform, 32f, 14f, 32f, 14f);
            sayPanel = bubble.gameObject;
            sayPanel.SetActive(false);
        }

        float TopButton(string label, System.Action onClick, float x)
        {
            var b = UIKit.NewButton(hud, label, UIKit.Style.Pill, onClick, 26, 64f, 64f);
            var rt = (RectTransform)b.transform;
            UIKit.Anchor(rt, Vector2.one, Vector2.one, new Vector2(x, -(36f + safe.w)));
            return x - rt.sizeDelta.x - 14f;
        }

        void RefreshTracker()
        {
            var g = Game.I;
            tracker.text = "Artefacts " + g.Artefacts + "/2   ·   Score " + g.Score;
            trackerPill.sizeDelta = new Vector2(tracker.preferredWidth + 48f, 60f);
        }

        /// <summary>Shows a message in the speech bubble for a few seconds.</summary>
        public void Say(string message, float seconds)
        {
            if (sayRect != null)
            {
                if (puzzle != null)
                    UIKit.Place(sayRect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -(10f + safe.w)), new Vector2(1100f, 82f));
                else
                    UIKit.Place(sayRect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -(160f + safe.w)), new Vector2(1180f, 150f));
            }
            sayText.text = message;
            sayPanel.SetActive(true);
            sayUntil = Time.time + seconds;
        }

        // ---------- windows ----------

        void BuildWindows()
        {
            RectTransform body;
            Text titleText;

            helpWindow = UIKit.Modal(menuCanvas, "Help", "Help", new Vector2(1200f, 780f), CloseHelp, out body, out titleText).gameObject;
            helpText = UIKit.BodyText(body);
            helpWindow.SetActive(false);

            journalWindow = UIKit.Modal(menuCanvas, "Journal", "Museum Journal", new Vector2(1200f, 780f), CloseJournal, out body, out titleText).gameObject;
            journalText = UIKit.BodyText(body);
            journalWindow.SetActive(false);

            pauseWindow = UIKit.Modal(menuCanvas, "Pause", "Paused", new Vector2(760f, 660f), ClosePause, out body, out titleText).gameObject;
            float y = 0f;
            y = PauseButton(body, "Resume", UIKit.Style.Primary, ClosePause, y);
            y = PauseButton(body, "Save Game", UIKit.Style.Secondary, SaveGame, y);
            y = PauseButton(body, "Restart Level", UIKit.Style.Secondary, RestartLevel, y);
            PauseButton(body, "Main Menu", UIKit.Style.Secondary, MainMenu, y);
            pauseWindow.SetActive(false);

            resultsWindow = UIKit.Modal(resultsCanvas, "Results", "", new Vector2(1240f, 820f), null, out body, out resultsTitle).gameObject;
            resultsText = UIKit.BodyText(body, 30);
            resultsText.lineSpacing = 1.15f;
            UIKit.Stretch(resultsText.rectTransform, 0f, 110f, 0f, 0f);
            resultsNext = UIKit.NewButton(body, "Next Level  →", UIKit.Style.Primary, NextLevel, 30, 360f, 90f);
            UIKit.Anchor((RectTransform)resultsNext.transform, new Vector2(1f, 0f), new Vector2(1f, 0f), Vector2.zero);
            resultsWindow.SetActive(false);
        }

        float PauseButton(RectTransform body, string label, UIKit.Style style, System.Action onClick, float y)
        {
            var b = UIKit.NewButton(body, label, style, onClick, 30, 520f, 84f);
            UIKit.Anchor((RectTransform)b.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, y));
            return y - 104f;
        }

        public void OpenHelp()
        {
            string objective = Game.I.ClueFound
                ? "Inspect the glowing " + Data.displayName + " and solve its puzzle before the timer runs out."
                : "Examine the " + Data.clueName + " in this room first.";
            helpText.text = "<b>Objective</b>\n" + objective + "\n\n" + Content.HelpGeneral;
            helpWindow.SetActive(true);
        }

        void CloseHelp()
        {
            helpWindow.SetActive(false);
        }

        public void OpenJournal()
        {
            var g = Game.I;
            var sb = new System.Text.StringBuilder();
            sb.Append("<b>Artefacts registered: ").Append(g.Artefacts).Append("/2</b>\n\n");
            bool any = false;
            for (int i = 0; i < Content.Levels.Length; i++)
            {
                if (!g.Cards[i]) continue;
                any = true;
                sb.Append("<b>").Append(Content.Levels[i].artefact).Append("</b>\n").Append(Content.Levels[i].fact).Append("\n\n");
            }
            if (!any) sb.Append("No cards yet. Solve a puzzle to unlock a Did You Know? card.");
            journalText.text = sb.ToString();
            journalWindow.SetActive(true);
        }

        void CloseJournal()
        {
            journalWindow.SetActive(false);
        }

        public void OpenPause()
        {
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
            Say("Game saved. Choose Continue on the main menu to carry on from this room.", 4f);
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
            if (nearest == null || AnyOverlayOpen) return;
            switch (nearest.kind)
            {
                case Kind.Guardian:
                {
                    Game.I.HintsThisLevel++;
                    Game.I.TotalHints++;
                    Say("Museum Guardian: " + Data.hint, 6f);
                    break;
                }
                case Kind.Clue:
                {
                    bool firstTime = !Game.I.ClueFound;
                    Game.I.ClueFound = true;
                    Sound.I.Play("success");
                    Say(Data.clueText, 6f);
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
                if (darkness != null) darkness.color = new Color(0f, 0f, 0f, Mathf.Lerp(0.5f, 0.12f, k));
                if (spotlight != null) spotlight.color = new Color(1f, 0.85f, 0.55f, Mathf.Lerp(0f, 0.55f, k));
                yield return null;
            }
        }

        void OpenPuzzle()
        {
            if (puzzle != null) return;
            if (index == 0) puzzle = gameObject.AddComponent<JournalPuzzle>();
            else if (index == 1) puzzle = gameObject.AddComponent<SlidePuzzle>();
            else puzzle = gameObject.AddComponent<MatchPuzzle>();
            sayPanel.SetActive(false);
            puzzle.Begin(this, puzzleCanvas, Data.timerSeconds, OnPuzzleSolved, OnPuzzleClosed);
        }

        void OnPuzzleClosed()
        {
            puzzle = null;
        }

        void OnPuzzleSolved(int points)
        {
            puzzle = null;
            float seconds = Time.time - Game.I.LevelStartTime;
            int hints = Game.I.HintsThisLevel;
            Game.I.CompleteLevel(points);
            RefreshTracker();
            ShowResults(points, seconds, hints);
        }

        void ShowResults(int points, float seconds, int hints)
        {
            var g = Game.I;
            resultsTitle.text = Data.name + " complete!";
            resultsText.text =
                "<b>+" + points + " points</b>      Time " + FormatTime(seconds) + "      Hints " + hints + "\n" +
                "Badge: <b>" + g.Badges[index] + "</b>\n" +
                "Artefacts " + g.Artefacts + "/2      Total score " + g.Score + "\n\n" +
                "<b>Did You Know?</b>\n" + Data.fact;
            bool last = index == Content.Levels.Length - 1;
            UIKit.SetButtonLabel(resultsNext, last ? "Open the Secret Exit  →" : "Next Level  →", 30, 360f, 90f);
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

            interact.gameObject.SetActive(nearest != null);
            if (nearest != null && nearest.prompt != interactLabel)
            {
                interactLabel = nearest.prompt;
                UIKit.SetButtonLabel(interact, interactLabel, 34, 320f, 120f);
            }

            foreach (var s in spots)
            {
                float target = s == nearest ? 0.4f + 0.18f * Mathf.Sin(Time.time * 4f) : 0f;
                Color c = s.glow.color;
                c.a = Mathf.MoveTowards(c.a, target, Time.deltaTime * 2.5f);
                s.glow.color = c;
            }

            if (nearest != null && Keys.InteractDown) Interact();

            if (Keys.BackDown)
            {
                if (helpWindow.activeSelf) CloseHelp();
                else if (journalWindow.activeSelf) CloseJournal();
                else if (pauseWindow.activeSelf) ClosePause();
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
        }
    }
}
