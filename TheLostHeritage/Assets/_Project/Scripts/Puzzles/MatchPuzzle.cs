using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace LostHeritage
{
    /// <summary>
    /// Level 3 puzzle matching design.pdf p. 6 ("Classify the Terabai"):
    /// - Header: CLASSIFY THE TERABAI left, 0/3 in Pua Red center, clock timer + ? + Pause + red X right.
    /// - Left half: framed cream catalogue card (#FBF4E4) showcasing the dark-spotlight Terabai shield.
    /// - Right half: 3 stacked questions (Shape, Carving, Material) above dashed-border slots ("Select an answer below").
    /// - Bottom row: 3 equal-width shuffled answer chips. Gold ring on select; warm gold + checkmark on match;
    ///   Urgency Red flash + 0.3s shake on wrong tap.
    /// </summary>
    public class MatchPuzzle : PuzzleBase
    {
        readonly Button[] answers = new Button[3];
        readonly int[] answerFor = new int[3];     // question index each bottom button belongs to
        readonly bool[] filled = new bool[3];
        readonly Image[] slots = new Image[3];
        readonly Vector2[] slotHomes = new Vector2[3];
        readonly Text[] slotTexts = new Text[3];
        readonly Image[] slotChecks = new Image[3];
        Sprite dashedSlot;
        int selected = -1;
        int done;

        protected override string Title { get { return "Classify the Terabai"; } }
        protected override string IconName { get { return "shield"; } }
        protected override Vector2 WindowSize { get { return new Vector2(1420f, 830f); } }
        protected override bool ShowHeaderProgress { get { return true; } }
        protected override bool CenterProgress { get { return true; } }

        protected override void BuildPuzzle()
        {
            // Left: framed catalogue card displaying the dark museum-spotlight Terabai shield
            var card = UIKit.Panel(content, "Terabai Card", UIKit.Paper, UIKit.CreamEdge, 14, 2, false);
            UIKit.Place(card.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(614f, 560f));

            var pic = Art.Load("Art/Puzzles/terabai_card");
            if (pic == null) pic = Art.Load("Art/Objects/terabai");
            if (pic == null) pic = Art.StandInTerabai();
            var img = UIKit.NewImage(card.transform, "Picture", pic, Color.white);
            img.preserveAspect = true;
            UIKit.Stretch(img.rectTransform, 32f, 28f, 32f, 28f);

            // Right: 3 equally spaced vertical question groups with dashed slots
            float rightX = 656f;
            float rightW = 700f;
            dashedSlot = Art.Dashed(UIKit.SlotFill, UIKit.ParchmentEdge, 12, 2, 10, 7);

            for (int q = 0; q < 3; q++)
            {
                float topY = -6f - q * 188f;
                var label = UIKit.NewText(content, "Question " + (q + 1), Content.TerabaiQuestions[q], UIKit.FontBold, 26, UIKit.Ink);
                UIKit.Place(label.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(rightX, topY), new Vector2(rightW, 38f));

                int question = q;
                var slotImg = UIKit.NewImage(content, "Slot " + (q + 1), dashedSlot, Color.white, false, true);
                slotImg.type = Image.Type.Tiled;
                UIKit.Place(slotImg.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(rightX, topY - 46f), new Vector2(rightW, 114f));

                var slotBtn = slotImg.gameObject.AddComponent<Button>();
                slotBtn.targetGraphic = slotImg;
                UIKit.Tint(slotBtn);
                slotBtn.onClick.AddListener(() =>
                {
                    if (Sound.I != null) Sound.I.Play("tap");
                    TapSlot(question);
                });

                var chk = UIKit.NewIcon(slotImg.transform, "check", UIKit.Green, 28f);
                if (chk != null)
                {
                    UIKit.Anchor(chk.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(26f, 0f));
                    chk.gameObject.SetActive(false);
                }

                var txt = UIKit.NewText(slotImg.transform, "Placeholder", "Select an answer below", UIKit.FontBody, 25, UIKit.InkSoft, TextAnchor.MiddleLeft);
                UIKit.Anchors(txt.rectTransform, Vector2.zero, Vector2.one, new Vector2(28f, 8f), new Vector2(-24f, -8f));

                slots[q] = slotImg;
                slotHomes[q] = slotImg.rectTransform.anchoredPosition;
                slotTexts[q] = txt;
                slotChecks[q] = chk;
            }

            // Bottom row: 3 equal-width shuffled answer chips
            var order = new List<int> { 0, 1, 2 };
            for (int i = order.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                int t = order[i];
                order[i] = order[j];
                order[j] = t;
            }
            float chipW = 436f;
            float gap = 24f;
            for (int i = 0; i < 3; i++)
            {
                int button = i;
                answerFor[i] = order[i];
                var b = UIKit.NewButton(content, Content.TerabaiAnswers[order[i]], UIKit.Style.Paper, () => Pick(button), 26, 0f, 102f, chipW);
                UIKit.Anchor((RectTransform)b.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2((i - 1) * (chipW + gap), 0f));
                answers[i] = b;
            }
            SetProgress(0, 3);
        }

        void Pick(int i)
        {
            if (!IsRunning || !answers[i].gameObject.activeSelf) return;
            selected = i;
            RefreshAnswers();
        }

        void RefreshAnswers()
        {
            for (int k = 0; k < 3; k++)
            {
                if (!answers[k].gameObject.activeSelf) continue;
                bool on = k == selected;
                UIKit.SetLook(answers[k], on ? Art.Hex("FDF4DC") : UIKit.Paper, on ? UIKit.Gold : UIKit.CreamEdge, on ? 5 : 2, 10);
            }
        }

        void TapSlot(int q)
        {
            if (!IsRunning || filled[q]) return;
            if (selected < 0)
            {
                level.Say("Tap an answer chip below first, then tap the matching attribute.", 3f);
                return;
            }
            if (answerFor[selected] == q)
            {
                filled[q] = true;
                slots[q].sprite = Art.Rounded(Art.Hex("F5DFA3"), UIKit.Gold, 12, 3);
                slots[q].type = Image.Type.Sliced;
                slotTexts[q].text = Content.TerabaiAnswers[q];
                slotTexts[q].font = Art.GetFont(UIKit.FontBold);
                slotTexts[q].color = UIKit.Ink;
                if (slotChecks[q] != null)
                {
                    slotChecks[q].gameObject.SetActive(true);
                    UIKit.Anchors(slotTexts[q].rectTransform, Vector2.zero, Vector2.one, new Vector2(68f, 8f), new Vector2(-24f, -8f));
                }
                answers[selected].gameObject.SetActive(false);
                selected = -1;
                done++;
                SetProgress(done, 3);
                Sound.I.Play("success");
                RefreshAnswers();
                if (done == 3) Solve();
            }
            else
            {
                Mistake("Not quite. Examine the Terabai shield closely and try again.");
                StartCoroutine(FlashWrong(q));
                selected = -1;
                RefreshAnswers();
            }
        }

        IEnumerator FlashWrong(int q)
        {
            slots[q].sprite = Art.Rounded(Art.Hex("F4C2BC"), UIKit.Urgency, 12, 3);
            slots[q].type = Image.Type.Sliced;
            yield return StartCoroutine(UIKit.Shake(slots[q].rectTransform, slotHomes[q], 0.3f, 12f));
            if (!filled[q])
            {
                slots[q].sprite = dashedSlot;
                slots[q].type = Image.Type.Tiled;
            }
        }
    }
}
