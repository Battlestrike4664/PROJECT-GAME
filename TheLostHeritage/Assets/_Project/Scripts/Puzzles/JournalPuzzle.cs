using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace LostHeritage
{
    /// <summary>
    /// Level 1 puzzle: tap the 3 torn journal pages in story order.
    /// A wrong page counts a mistake and starts the order again.
    /// </summary>
    public class JournalPuzzle : PuzzleBase
    {
        readonly List<Button> pages = new List<Button>();
        readonly List<int> storyIndex = new List<int>();
        readonly List<GameObject> marks = new List<GameObject>();
        int next;

        protected override string Title
        {
            get { return "Restore the Museum Journal"; }
        }

        protected override void BuildPuzzle()
        {
            var hint = UIKit.NewText(content, "Instruction", "Tap the torn pages in story order.", UIKit.FontBody, 28, UIKit.Brown, TextAnchor.MiddleCenter);
            UIKit.Place(hint.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(1300f, 50f));

            int count = Content.JournalShownOrder.Length;
            for (int i = 0; i < count; i++)
            {
                int story = Content.JournalShownOrder[i];
                int slot = i;
                var page = UIKit.NewButton(content, Content.JournalPages[story], UIKit.Style.Paper, () => Tap(slot), 30, 0f, 470f, 400f);
                UIKit.Anchor((RectTransform)page.transform, UIKit.Center, UIKit.Center, new Vector2((i - (count - 1) / 2f) * 440f, -30f));
                pages.Add(page);
                storyIndex.Add(story);
            }
            SetProgress(0, count);
        }

        void Tap(int slot)
        {
            if (!IsRunning || !pages[slot].interactable) return;
            if (storyIndex[slot] == next)
            {
                pages[slot].interactable = false;
                AddMark(pages[slot].transform, next + 1);
                next++;
                SetProgress(next, pages.Count);
                Sound.I.Play("page");
                if (next == pages.Count) Solve();
            }
            else
            {
                Mistake("That page comes later. Start again from the first page.");
                StartCoroutine(UIKit.Shake((RectTransform)pages[slot].transform));
                next = 0;
                foreach (var p in pages) p.interactable = true;
                foreach (var m in marks) Destroy(m);
                marks.Clear();
                SetProgress(0, pages.Count);
            }
        }

        void AddMark(Transform page, int number)
        {
            var badge = UIKit.Panel(page, "Order " + number, UIKit.Gold, UIKit.GoldLight, 28, 2, false);
            UIKit.Place(badge.rectTransform, new Vector2(0f, 1f), UIKit.Center, new Vector2(34f, -34f), new Vector2(60f, 60f));
            var t = UIKit.NewText(badge.transform, "Number", number.ToString(), UIKit.FontBold, 30, UIKit.Ink, TextAnchor.MiddleCenter);
            UIKit.Stretch(t.rectTransform);
            marks.Add(badge.gameObject);
        }
    }
}
