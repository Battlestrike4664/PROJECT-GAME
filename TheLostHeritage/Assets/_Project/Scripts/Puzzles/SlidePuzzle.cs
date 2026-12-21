using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace LostHeritage
{
    /// <summary>
    /// Level 2 puzzle matching design.pdf p. 5 ("Restore the Pua Kumbu"):
    /// Left 3x3 tactile dark Belian wooden frame with 8 woven Pua Kumbu tiles + 1 dark blank space;
    /// Right column with Status card (Time Remaining + live gold progress bar, Moves counter,
    /// live Show / Hide Numbers toggle) and Weave Guide card (pua_motif reference thumbnail).
    /// </summary>
    public class SlidePuzzle : PuzzleBase
    {
        readonly int[] board = new int[9];      // board[cell] = tile number 1..8, 0 = empty space
        readonly Image[] cells = new Image[9];
        readonly GameObject[] numBadges = new GameObject[9];
        readonly Text[] numbers = new Text[9];
        Sprite[] tiles;
        Sprite guide;
        int gap;
        int moves;
        bool showNumbers = Content.SlideShowNumbers;

        Text timeRemainingText, movesText, toggleNumbersText, placedText;
        Image timerBarFill;

        protected override string Title { get { return "Restore the Pua Kumbu"; } }
        protected override string IconName { get { return "grid"; } }
        protected override Vector2 WindowSize { get { return new Vector2(1420f, 800f); } }
        protected override bool ShowHeaderProgress { get { return false; } }

        protected override void BuildPuzzle()
        {
            Texture2D tex = Art.LoadTexture("Art/Puzzles/pua_motif");
            if (tex == null) tex = Art.MotifTexture();
            int w = tex.width / 3, h = tex.height / 3;
            tiles = new Sprite[8];
            for (int v = 1; v <= 8; v++)
            {
                int row = (v - 1) / 3, col = (v - 1) % 3;
                tiles[v - 1] = Sprite.Create(tex, new Rect(col * w, (2 - row) * h, w, h), UIKit.Center, 100f);
            }

            // Left: dark Belian wooden 3x3 frame (622 x 622)
            var frame = UIKit.Panel(content, "Board Frame", UIKit.Wood, UIKit.GoldEdge, 14, 3, false);
            UIKit.Place(frame.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(72f, 0f), new Vector2(624f, 624f));

            for (int i = 0; i < 9; i++)
            {
                int cell = i;
                var img = UIKit.NewImage(frame.transform, "Cell " + (i + 1), null, Color.white, false, true);
                UIKit.Place(img.rectTransform, UIKit.Center, UIKit.Center, new Vector2(-202f + (i % 3) * 202f, 202f - (i / 3) * 202f), new Vector2(194f, 194f));
                var button = img.gameObject.AddComponent<Button>();
                button.targetGraphic = img;
                UIKit.Tint(button);
                button.onClick.AddListener(() => Tap(cell));
                cells[i] = img;

                // Small dark corner badge for optional tile number (1..8)
                var badge = UIKit.Panel(img.transform, "Num Badge", UIKit.WoodGlass, Art.WithAlpha(UIKit.GoldEdge, 0.65f), 6, 1, false);
                UIKit.Place(badge.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(8f, -8f), new Vector2(36f, 36f));
                var n = UIKit.NewText(badge.transform, "Number", "", UIKit.FontMono, 20, UIKit.Cream, TextAnchor.MiddleCenter);
                UIKit.Stretch(n.rectTransform);
                numBadges[i] = badge.gameObject;
                numbers[i] = n;
            }

            // Right column (x = 746, width = 544)
            float rightX = 746f;
            float rightW = 544f;

            // Card 1: Time Remaining + progress bar + Moves + Hide/Show Numbers toggle
            var statusCard = UIKit.Panel(content, "Status Card", UIKit.Paper, UIKit.CreamEdge, 14, 2, false);
            UIKit.Place(statusCard.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(rightX, 150f), new Vector2(rightW, 200f));

            var timeLbl = UIKit.NewText(statusCard.transform, "Time Label", "Time Remaining", UIKit.FontBold, 22, UIKit.Ink);
            UIKit.Place(timeLbl.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(26f, -24f), new Vector2(300f, 34f));

            timeRemainingText = UIKit.NewText(statusCard.transform, "Time Value", TotalSeconds + "s", UIKit.FontMono, 23, UIKit.Ink, TextAnchor.MiddleRight);
            UIKit.Place(timeRemainingText.rectTransform, Vector2.one, Vector2.one, new Vector2(-26f, -24f), new Vector2(140f, 34f));

            var barBg = UIKit.Panel(statusCard.transform, "Timer Bar Track", UIKit.HeaderCream, UIKit.CreamEdge, 8, 1, false);
            UIKit.Anchors(barBg.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(26f, -92f), new Vector2(-26f, -72f));

            timerBarFill = UIKit.NewImage(barBg.transform, "Timer Bar Fill", Art.Rounded(UIKit.Gold, UIKit.Gold, 8, 0), Color.white, true, false);
            UIKit.Anchors(timerBarFill.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            var statusDiv = UIKit.Line(statusCard.transform, Art.WithAlpha(UIKit.CreamEdge, 0.75f));
            UIKit.Anchors(statusDiv.rectTransform, Vector2.zero, new Vector2(1f, 0f), new Vector2(26f, 74f), new Vector2(-26f, 76f));

            movesText = UIKit.NewText(statusCard.transform, "Moves", "Moves: 0", UIKit.FontBold, 22, UIKit.InkSoft);
            UIKit.Place(movesText.rectTransform, Vector2.zero, Vector2.zero, new Vector2(26f, 22f), new Vector2(240f, 36f));

            var toggleBtn = UIKit.Node(statusCard.transform, "Toggle Numbers");
            UIKit.Place(toggleBtn, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-26f, 18f), new Vector2(220f, 44f));
            var toggleHit = toggleBtn.gameObject.AddComponent<Image>();
            toggleHit.color = new Color(0f, 0f, 0f, 0f);
            var toggleButton = toggleBtn.gameObject.AddComponent<Button>();
            toggleButton.targetGraphic = toggleHit;
            UIKit.Tint(toggleButton);     // also turns off keyboard focus, so Space / Enter cannot press it again
            toggleButton.onClick.AddListener(ToggleNumbers);
            toggleNumbersText = UIKit.NewText(toggleBtn, "Toggle Label", showNumbers ? "Hide Numbers" : "Show Numbers", UIKit.FontBold, 22, UIKit.PuaRed, TextAnchor.MiddleRight);
            UIKit.Stretch(toggleNumbersText.rectTransform);

            // Card 2: Weave Guide thumbnail + concise instructions
            var guideCard = UIKit.Panel(content, "Weave Guide Card", UIKit.Paper, UIKit.CreamEdge, 14, 2, false);
            UIKit.Place(guideCard.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(rightX, -94f), new Vector2(rightW, 226f));

            var thumbFrame = UIKit.Panel(guideCard.transform, "Guide Thumb Frame", UIKit.Wood, UIKit.GoldEdge, 10, 2, false);
            UIKit.Place(thumbFrame.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(22f, 0f), new Vector2(174f, 174f));
            guide = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), UIKit.Center, 100f);
            var target = UIKit.NewImage(thumbFrame.transform, "Target Pattern", guide, Color.white);
            UIKit.Stretch(target.rectTransform, 6f, 6f, 6f, 6f);

            var guideTitle = UIKit.NewText(guideCard.transform, "Guide Title", "Weave Guide", UIKit.FontBold, 25, UIKit.Ink);
            UIKit.Place(guideTitle.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(218f, -34f), new Vector2(300f, 36f));

            var guideDesc = UIKit.NewText(guideCard.transform, "Guide Desc", "Slide tiles next to the blank corner to rebuild the Pua Kumbu motif.", UIKit.FontBody, 22, UIKit.InkSoft, TextAnchor.UpperLeft);
            guideDesc.lineSpacing = 1.26f;
            UIKit.Anchors(guideDesc.rectTransform, Vector2.zero, Vector2.one, new Vector2(218f, 24f), new Vector2(-24f, -80f));

            // Subtle progress pill below Weave Guide
            var progPill = UIKit.Panel(content, "Progress Pill", UIKit.HeaderCream, UIKit.CreamEdge, 10, 2, false);
            UIKit.Place(progPill.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(rightX, -258f), new Vector2(rightW, 60f));
            placedText = UIKit.NewText(progPill.transform, "Placed", "Tiles in correct position: 0 / 8", UIKit.FontBold, 21, UIKit.Ink, TextAnchor.MiddleCenter);
            UIKit.Stretch(placedText.rectTransform, 16f, 4f, 16f, 4f);

            moves = 0;
            Shuffle();
            Redraw();
        }

        void OnDestroy()
        {
            // These sprites are made each time the puzzle opens, so free them when it closes
            if (tiles != null)
                foreach (var t in tiles)
                    if (t != null) Destroy(t);
            if (guide != null) Destroy(guide);
        }

        void ToggleNumbers()
        {
            if (Sound.I != null) Sound.I.Play("tap");
            showNumbers = !showNumbers;
            toggleNumbersText.text = showNumbers ? "Hide Numbers" : "Show Numbers";
            Redraw();
        }

        protected override void OnTick()
        {
            if (timeRemainingText == null || timerBarFill == null) return;
            int s = Mathf.Max(0, Mathf.CeilToInt(TimeLeft));
            timeRemainingText.text = s + "s";
            bool urgent = s <= 10;
            timeRemainingText.color = urgent ? UIKit.Urgency : UIKit.Ink;

            float frac = Mathf.Clamp01(TimeLeft / Mathf.Max(1f, TotalSeconds));
            timerBarFill.rectTransform.anchorMax = new Vector2(frac, 1f);
            timerBarFill.color = urgent ? UIKit.Urgency : Color.white;
        }

        /// <summary>
        /// Easy shuffle: a short walk of legal moves away from the finished board, kept only when
        /// the fewest moves needed to solve it is between Content.SlideMinMoves and SlideMaxMoves.
        /// Every board made this way can be solved (it is reached by legal moves).
        /// </summary>
        void Shuffle()
        {
            int min = Mathf.Max(1, Content.SlideMinMoves);
            int max = Mathf.Max(min, Content.SlideMaxMoves);
            for (int attempt = 0; attempt < 200; attempt++)
            {
                RandomWalk(Random.Range(min, max + 1));     // spread boards across the whole easy range
                int need = FewestMovesToSolve(max);
                if (need >= min && need <= max) return;
            }
            while (IsSolved()) RandomWalk(max);     // never start on a finished board
        }

        void RandomWalk(int steps)
        {
            for (int i = 0; i < 8; i++) board[i] = i + 1;
            board[8] = 0;
            gap = 8;
            int previous = -1;
            var options = new List<int>(4);
            for (int k = 0; k < steps; k++)
            {
                options.Clear();
                for (int i = 0; i < 9; i++)
                    if (IsNeighbour(i, gap) && i != previous) options.Add(i);   // no instant undo
                int pick = options[Random.Range(0, options.Count)];
                board[gap] = board[pick];
                board[pick] = 0;
                previous = gap;
                gap = pick;
            }
        }

        /// <summary>Breadth-first search from the current board. Returns limit + 1 when it needs more.</summary>
        int FewestMovesToSolve(int limit)
        {
            int goal = Encode(new[] { 1, 2, 3, 4, 5, 6, 7, 8, 0 });
            int start = Encode(board);
            if (start == goal) return 0;
            var seen = new HashSet<int> { start };
            var level = new List<int> { start };
            var cell = new int[9];
            for (int depth = 1; depth <= limit; depth++)
            {
                var next = new List<int>();
                foreach (int state in level)
                {
                    Decode(state, cell);
                    int g = System.Array.IndexOf(cell, 0);
                    for (int n = 0; n < 9; n++)
                    {
                        if (!IsNeighbour(n, g)) continue;
                        cell[g] = cell[n]; cell[n] = 0;
                        int s = Encode(cell);
                        cell[n] = cell[g]; cell[g] = 0;
                        if (s == goal) return depth;
                        if (seen.Add(s)) next.Add(s);
                    }
                }
                level = next;
            }
            return limit + 1;
        }

        static int Encode(int[] b)
        {
            int s = 0;
            for (int i = 8; i >= 0; i--) s = s * 9 + b[i];
            return s;
        }

        static void Decode(int s, int[] b)
        {
            for (int i = 0; i < 9; i++) { b[i] = s % 9; s /= 9; }
        }

        static bool IsNeighbour(int a, int b)
        {
            return Mathf.Abs(a / 3 - b / 3) + Mathf.Abs(a % 3 - b % 3) == 1;
        }

        void Tap(int cell)
        {
            if (!IsRunning || !IsNeighbour(cell, gap)) return;
            board[gap] = board[cell];
            board[cell] = 0;
            gap = cell;
            moves++;
            if (movesText != null) movesText.text = "Moves: " + moves;
            Sound.I.Play("slide");
            Redraw();
            if (IsSolved()) Solve();
        }

        bool IsSolved()
        {
            for (int i = 0; i < 8; i++)
                if (board[i] != i + 1) return false;
            return board[8] == 0;
        }

        int CorrectCount()
        {
            int n = 0;
            for (int i = 0; i < 8; i++)
                if (board[i] == i + 1) n++;
            return n;
        }

        void Redraw()
        {
            for (int i = 0; i < 9; i++)
            {
                int v = board[i];
                cells[i].sprite = v == 0 ? null : tiles[v - 1];
                cells[i].color = v == 0 ? Art.Hex("160D08") : Color.white;
                bool showBadge = v != 0 && showNumbers;
                numBadges[i].SetActive(showBadge);
                if (showBadge) numbers[i].text = v.ToString();
            }
            if (placedText != null)
                placedText.text = "Tiles in correct position: <color=#8C1D18>" + CorrectCount() + " / 8</color>";
        }
    }
}
