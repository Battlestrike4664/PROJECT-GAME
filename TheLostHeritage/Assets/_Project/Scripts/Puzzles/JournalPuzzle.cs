using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace LostHeritage
{
    /// <summary>
    /// Level 1 puzzle matching design.pdf p. 5 ("Restore the Museum Journal"):
    /// Cream parchment window with book icon, instruction line + divider, and 3 side-by-side
    /// cream page cards (#FBF4E4) displaying quoted journal excerpts and "Tap in story order".
    /// Correct taps stamp a Gold Roman numeral badge (I, II, III); wrong taps shake and reset.
    /// </summary>
    public class JournalPuzzle : PuzzleBase
    {
        static readonly string[] Romans = { "I", "II", "III" };

        readonly List<Button> pages = new List<Button>();
        readonly List<Image> cardImages = new List<Image>();
        readonly List<Vector2> cardHomes = new List<Vector2>();
        readonly List<Text> footers = new List<Text>();
        readonly List<int> storyIndex = new List<int>();
        readonly List<GameObject> marks = new List<GameObject>();
        int next;

        protected override string Title { get { return "Restore the Museum Journal"; } }
        protected override string IconName { get { return "book"; } }
        protected override Vector2 WindowSize { get { return new Vector2(1420f, 690f); } }
        protected override bool ShowHeaderProgress { get { return true; } }
        protected override bool CenterProgress { get { return false; } }

        protected override void BuildPuzzle()
        {
            var hint = UIKit.NewText(content, "Instruction", "Tap the 3 torn journal pages in story order from I to III.", UIKit.FontBody, 25, UIKit.Ink, TextAnchor.MiddleLeft);
            UIKit.Place(hint.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -4f), new Vector2(1280f, 44f));

            var divider = UIKit.Line(content, UIKit.CreamEdge);
            UIKit.Anchors(divider.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(0f, -64f), new Vector2(0f, -62f));

            int count = Content.JournalShownOrder.Length;
            float cardW = 434f;
            float cardH = 446f;
            float gap = 26f;

            for (int i = 0; i < count; i++)
            {
                int story = Content.JournalShownOrder[i];
                int slot = i;
                float cx = (i - (count - 1) / 2f) * (cardW + gap);

                var cardImg = UIKit.Panel(content, "Page Card " + (i + 1), UIKit.Paper, UIKit.CreamEdge, 14, 2, true);
                UIKit.Place(cardImg.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(cx, 12f), new Vector2(cardW, cardH));

                var btn = cardImg.gameObject.AddComponent<Button>();
                btn.targetGraphic = cardImg;
                UIKit.Tint(btn);
                btn.onClick.AddListener(() =>
                {
                    if (Sound.I != null) Sound.I.Play("tap");
                    Tap(slot);
                });

                var quote = UIKit.NewText(cardImg.transform, "Quote", "“" + Content.JournalPages[story] + "”", UIKit.FontBody, 27, UIKit.Ink, TextAnchor.UpperLeft);
                quote.lineSpacing = 1.32f;
                UIKit.Anchors(quote.rectTransform, Vector2.zero, Vector2.one, new Vector2(30f, 106f), new Vector2(-30f, -38f));

                var innerLine = UIKit.Line(cardImg.transform, Art.WithAlpha(UIKit.CreamEdge, 0.8f));
                UIKit.Anchors(innerLine.rectTransform, Vector2.zero, new Vector2(1f, 0f), new Vector2(28f, 84f), new Vector2(-28f, 86f));

                var footer = UIKit.NewText(cardImg.transform, "Footer Cue", "Tap in story order", UIKit.FontBody, 21, UIKit.InkSoft, TextAnchor.MiddleLeft);
                UIKit.Anchors(footer.rectTransform, Vector2.zero, new Vector2(1f, 0f), new Vector2(30f, 22f), new Vector2(-30f, 70f));

                pages.Add(btn);
                cardImages.Add(cardImg);
                cardHomes.Add(cardImg.rectTransform.anchoredPosition);
                footers.Add(footer);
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
                cardImages[slot].sprite = Art.Rounded(Art.Hex("FAF0D7"), UIKit.Gold, 14, 3);
                cardImages[slot].type = Image.Type.Sliced;
                footers[slot].text = "Page " + Romans[next] + " · Placed";
                footers[slot].color = UIKit.PuaRed;
                AddMark(pages[slot].transform, next);
                next++;
                SetProgress(next, pages.Count);
                Sound.I.Play("page");
                if (next == pages.Count) Solve();
            }
            else
            {
                Mistake("That page comes later. Start again from page I.");
                StartCoroutine(FlashWrongCard(slot));
                next = 0;
                for (int i = 0; i < pages.Count; i++)
                {
                    pages[i].interactable = true;
                    cardImages[i].sprite = Art.Rounded(UIKit.Paper, UIKit.CreamEdge, 14, 2);
                    cardImages[i].type = Image.Type.Sliced;
                    footers[i].text = "Tap in story order";
                    footers[i].color = UIKit.InkSoft;
                }
                foreach (var m in marks) Destroy(m);
                marks.Clear();
                SetProgress(0, pages.Count);
            }
        }

        IEnumerator FlashWrongCard(int slot)
        {
            var img = cardImages[slot];
            img.sprite = Art.Rounded(Art.Hex("F4C2BC"), UIKit.Urgency, 14, 3);
            img.type = Image.Type.Sliced;
            yield return StartCoroutine(UIKit.Shake(img.rectTransform, cardHomes[slot], 0.3f, 12f));
            if (pages[slot].interactable)
            {
                img.sprite = Art.Rounded(UIKit.Paper, UIKit.CreamEdge, 14, 2);
                img.type = Image.Type.Sliced;
            }
        }

        void AddMark(Transform page, int orderIdx)
        {
            var badge = UIKit.Panel(page, "Order " + (orderIdx + 1), UIKit.Gold, UIKit.GoldEdge, 26, 2, false);
            UIKit.Place(badge.rectTransform, Vector2.one, Vector2.one, new Vector2(-18f, -18f), new Vector2(54f, 54f));
            var t = UIKit.NewText(badge.transform, "Roman", Romans[orderIdx], UIKit.FontTitle, 24, UIKit.Ink, TextAnchor.MiddleCenter);
            UIKit.Stretch(t.rectTransform);
            marks.Add(badge.gameObject);
        }
    }
}
