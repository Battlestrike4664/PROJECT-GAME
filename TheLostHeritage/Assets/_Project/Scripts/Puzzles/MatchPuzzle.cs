using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace LostHeritage
{
    /// <summary>
    /// Level 3 puzzle: classify the Terabai. Clean layout: the shield picture on the left,
    /// 3 questions (Shape, Carving, Material) on the right, exactly 3 answers in one row at the bottom (shuffled).
    /// Tap an answer (gold outline), then tap a question. Right: the slot turns gold. Wrong: it flashes red and shakes.
    /// Picture: Resources/Art/Puzzles/terabai_card (or Art/Objects/terabai). Without it a stand-in shield is drawn.
    /// </summary>
    public class MatchPuzzle : PuzzleBase
    {
        readonly Button[] answers = new Button[3];
        readonly int[] answerFor = new int[3];     // the question each answer button belongs to
        readonly bool[] filled = new bool[3];
        readonly Image[] slots = new Image[3];
        readonly Text[] slotTexts = new Text[3];
        int selected = -1;
        int done;

        protected override string Title
        {
            get { return "Classify the Terabai"; }
        }

        protected override void BuildPuzzle()
        {
            // left: the shield on a cream card
            var card = UIKit.Panel(content, "Terabai Card", UIKit.PaperFill, UIKit.ParchmentEdge, 16, 3, false);
            UIKit.Place(card.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(460f, 580f));
            var pic = Art.Load("Art/Puzzles/terabai_card");
            if (pic == null) pic = Art.Load("Art/Objects/terabai");
            if (pic == null) pic = Art.StandInTerabai();
            var img = UIKit.NewImage(card.transform, "Picture", pic, Color.white);
            img.preserveAspect = true;
            UIKit.Stretch(img.rectTransform, 30f, 30f, 30f, 30f);

            // right: instruction and the 3 questions
            var hint = UIKit.NewText(content, "Instruction", "Tap an answer, then tap the question it matches.", UIKit.FontBody, 28, UIKit.Brown);
            UIKit.Place(hint.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(520f, 0f), new Vector2(880f, 50f));
            for (int q = 0; q < 3; q++)
            {
                float y = -80f - q * 140f;
                var label = UIKit.NewText(content, "Question " + (q + 1), Content.TerabaiQuestions[q], UIKit.FontBold, 32, UIKit.Brown);
                UIKit.Place(label.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(520f, y), new Vector2(220f, 100f));
                int question = q;
                var slot = UIKit.NewButton(content, "?", UIKit.Style.Slot, () => TapSlot(question), 30, 0f, 100f, 640f);
                UIKit.Anchor((RectTransform)slot.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(760f, y));
                slots[q] = (Image)slot.targetGraphic;
                slotTexts[q] = slot.GetComponentInChildren<Text>();
                slotTexts[q].color = Art.WithAlpha(UIKit.Brown, 0.45f);
            }

            // bottom: exactly 3 answers, in a shuffled order each time
            var order = new List<int> { 0, 1, 2 };
            for (int i = order.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                int t = order[i];
                order[i] = order[j];
                order[j] = t;
            }
            for (int i = 0; i < 3; i++)
            {
                int button = i;
                answerFor[i] = order[i];
                var b = UIKit.NewButton(content, Content.TerabaiAnswers[order[i]], UIKit.Style.Paper, () => Pick(button), 30, 0f, 100f, 420f);
                UIKit.Anchor((RectTransform)b.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2((i - 1) * 450f, 0f));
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
                UIKit.SetLook(answers[k], UIKit.PaperFill, on ? UIKit.Gold : UIKit.PaperEdge, on ? 5 : 2);
            }
        }

        void TapSlot(int q)
        {
            if (!IsRunning || filled[q]) return;
            if (selected < 0)
            {
                level.Say("Tap an answer first, then tap the question it matches.", 3f);
                return;
            }
            if (answerFor[selected] == q)
            {
                filled[q] = true;
                slotTexts[q].text = Content.TerabaiAnswers[q];
                slotTexts[q].color = UIKit.Ink;
                slots[q].sprite = Art.Rounded(UIKit.GoldLight, UIKit.Gold, 12, 3);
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
                Mistake("Not quite. Look at the shield again.");
                StartCoroutine(FlashWrong(q));
                selected = -1;
                RefreshAnswers();
            }
        }

        IEnumerator FlashWrong(int q)
        {
            Sprite normal = slots[q].sprite;
            slots[q].sprite = Art.Rounded(Art.Hex("f2c4bd"), UIKit.Red, 12, 3);
            yield return StartCoroutine(UIKit.Shake((RectTransform)slots[q].transform, 0.3f, 12f));
            if (!filled[q]) slots[q].sprite = normal;
        }
    }
}
