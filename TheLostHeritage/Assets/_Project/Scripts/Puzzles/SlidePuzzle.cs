using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace LostHeritage
{
    /// <summary>
    /// Level 2 puzzle: 3 x 3 slide puzzle of the woven Pua Kumbu pattern.
    /// The picture is Resources/Art/Puzzles/pua_motif (square). It is cut into tiles automatically;
    /// without it a stand-in woven pattern is drawn. The shuffle uses legal moves, so it is always solvable.
    /// </summary>
    public class SlidePuzzle : PuzzleBase
    {
        readonly int[] board = new int[9];      // board[cell] = tile number 1..8, 0 = the gap
        readonly Image[] cells = new Image[9];
        readonly Text[] numbers = new Text[9];
        Sprite[] tiles;
        int gap;

        protected override string Title
        {
            get { return "Rebuild the Pua Kumbu"; }
        }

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

            var hint = UIKit.NewText(content, "Instruction", "Tap a tile next to the gap to slide it. Rebuild the woven pattern.", UIKit.FontBody, 28, UIKit.Brown);
            UIKit.Place(hint.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(1400f, 50f));

            var frame = UIKit.Panel(content, "Board", UIKit.Brown, UIKit.ParchmentEdge, 14, 3, false);
            UIKit.Place(frame.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(80f, -30f), new Vector2(640f, 640f));
            for (int i = 0; i < 9; i++)
            {
                int cell = i;
                var img = UIKit.NewImage(frame.transform, "Cell " + (i + 1), null, Color.white, false, true);
                UIKit.Place(img.rectTransform, UIKit.Center, UIKit.Center, new Vector2(-208f + (i % 3) * 208f, 208f - (i / 3) * 208f), new Vector2(200f, 200f));
                var button = img.gameObject.AddComponent<Button>();
                button.targetGraphic = img;
                UIKit.Tint(button);
                button.onClick.AddListener(() => Tap(cell));
                cells[i] = img;
                var n = UIKit.NewText(img.transform, "Number", "", UIKit.FontBold, 26, UIKit.Cream, TextAnchor.UpperLeft);
                UIKit.Stretch(n.rectTransform, 12f, 8f, 8f, 6f);
                UIKit.AddShadow(n);
                numbers[i] = n;
            }

            var label = UIKit.NewText(content, "Target Label", "Target pattern", UIKit.FontBold, 28, UIKit.Brown, TextAnchor.MiddleCenter);
            UIKit.Place(label.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-110f, 230f), new Vector2(380f, 50f));
            var target = UIKit.NewImage(content, "Target Pattern", Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), UIKit.Center, 100f), Color.white);
            UIKit.Place(target.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-110f, -40f), new Vector2(380f, 380f));

            Shuffle();
            Redraw();
            SetProgress(CorrectCount(), 8);
        }

        void Shuffle()
        {
            for (int i = 0; i < 8; i++) board[i] = i + 1;
            board[8] = 0;
            gap = 8;
            int previous = -1;
            for (int k = 0; k < 120 || IsSolved(); k++)
            {
                var options = new List<int>();
                for (int i = 0; i < 9; i++)
                    if (IsNeighbour(i, gap) && i != previous) options.Add(i);
                int pick = options[Random.Range(0, options.Count)];
                board[gap] = board[pick];
                board[pick] = 0;
                previous = gap;
                gap = pick;
            }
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
            Sound.I.Play("slide");
            Redraw();
            SetProgress(CorrectCount(), 8);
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
                cells[i].color = v == 0 ? new Color(0.1f, 0.06f, 0.04f, 0.55f) : Color.white;
                numbers[i].text = (v == 0 || !Content.SlideShowNumbers) ? "" : v.ToString();
            }
        }
    }
}
