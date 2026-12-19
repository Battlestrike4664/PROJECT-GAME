using UnityEngine;
using UnityEngine.UI;

namespace LostHeritage
{
    /// <summary>
    /// Story panels with a caption bar: the intro (after Start, before Level 1) and the outro (after the Secret Exit).
    /// Layout copies the AI Studio prototype: the picture fills the top and fades into a dark caption bar,
    /// serif title and caption on the left, Back and Next on the right, a corner pill on the top left
    /// (Main Menu, or Skip in the outro) and "Panel x / 3" on the top right.
    /// Keyboard: Right / Enter / Space = next, Left = back, Esc = corner button.
    /// </summary>
    public class StoryScreen : MonoBehaviour
    {
        const float BarHeight = 250f;

        Content.Panel[] panels;
        Sprite[] pictures;
        int index;
        string lastLabel;
        System.Action finish, corner;
        Vector4 safe;

        Image picture;
        Text title, caption, counter, missingNote;
        Button back, next;
        RectTransform counterPill;

        public void Build(Content.Panel[] storyPanels, string lastButtonLabel, System.Action onFinish, System.Action onCorner, bool cornerIsSkip)
        {
            panels = storyPanels;
            lastLabel = lastButtonLabel;
            finish = onFinish;
            corner = onCorner;
            safe = UIKit.SafeInsets();

            // load every picture first, so changing panels never shows a blank flash
            pictures = new Sprite[panels.Length];
            for (int i = 0; i < panels.Length; i++) pictures[i] = Art.Load("Art/Backgrounds/" + panels[i].image);

            var canvas = UIKit.NewCanvas(transform, "Story Canvas", 10);
            var backdrop = UIKit.NewImage(canvas, "Backdrop", null, UIKit.BG);
            UIKit.Stretch(backdrop.rectTransform);

            // picture area: everything above the caption bar; the picture covers it (crop more from the bottom)
            var area = UIKit.Node(canvas, "Picture Area");
            UIKit.Stretch(area, 0f, BarHeight, 0f, 0f);
            picture = UIKit.NewImage(area, "Picture", null, Color.white);
            UIKit.Cover(picture, null, 0.75f);
            missingNote = UIKit.NewText(area, "Missing Picture Note", "", UIKit.FontMono, 22, UIKit.Soft, TextAnchor.MiddleCenter);
            UIKit.Stretch(missingNote.rectTransform, 80f, 80f, 80f, 80f);

            var fade = UIKit.NewImage(canvas, "Fade", Art.Fade(UIKit.BG), Color.white);
            UIKit.Anchors(fade.rectTransform, Vector2.zero, new Vector2(1f, 0f), new Vector2(0f, BarHeight - 2f), new Vector2(0f, BarHeight + 240f));

            // caption bar
            var bar = UIKit.NewImage(canvas, "Caption Bar", null, UIKit.BG);
            UIKit.Anchors(bar.rectTransform, Vector2.zero, new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, BarHeight));
            var line = UIKit.NewImage(bar.transform, "Top Line", null, Art.WithAlpha(UIKit.Edge, 0.45f));
            UIKit.Anchors(line.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(0f, -2f), Vector2.zero);

            title = UIKit.NewText(bar.transform, "Title", "", UIKit.FontTitle, 46, UIKit.Cream);
            caption = UIKit.NewText(bar.transform, "Caption", "", UIKit.FontBody, 29, UIKit.Soft, TextAnchor.UpperLeft);
            next = UIKit.NewButton(bar.transform, "Next Panel  →", UIKit.Style.Primary, Next, 28, 0f, 84f);
            back = UIKit.NewButton(bar.transform, "←  Back", UIKit.Style.Secondary, Back, 28, 0f, 84f);

            // corner pills
            var cornerButton = UIKit.NewButton(canvas, cornerIsSkip ? "Skip  →" : "←  Main Menu", UIKit.Style.Pill, Corner, 24, 0f, 56f);
            UIKit.Anchor((RectTransform)cornerButton.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(46f + safe.x, -(40f + safe.w)));

            var pill = UIKit.Panel(canvas, "Counter Pill", UIKit.PillFill, UIKit.Edge, 12, 2, false);
            counterPill = pill.rectTransform;
            UIKit.Place(counterPill, Vector2.one, Vector2.one, new Vector2(-(46f + safe.z), -(40f + safe.w)), new Vector2(200f, 56f));
            counter = UIKit.NewText(pill.transform, "Counter", "", UIKit.FontMono, 24, Art.Hex("f1dcb0"), TextAnchor.MiddleCenter);
            UIKit.Stretch(counter.rectTransform);

            index = 0;
            Show(false);
        }

        void Show(bool animate)
        {
            Content.Panel p = panels[index];
            Sprite s = pictures[index];
            picture.sprite = s;
            picture.color = s != null ? Color.white : Art.Hex("2a1c12");
            UIKit.Cover(picture, s, 0.75f);
            missingNote.text = s != null ? "" : "Add this picture: Assets/_Project/Resources/Art/Backgrounds/" + p.image + ".png";
            title.text = p.title;
            caption.text = p.caption;
            counter.text = "Panel " + (index + 1) + " / " + panels.Length;
            counterPill.sizeDelta = new Vector2(counter.preferredWidth + 44f, 56f);
            back.gameObject.SetActive(index > 0);
            bool last = index == panels.Length - 1;
            UIKit.SetButtonLabel(next, last ? lastLabel + "  →" : "Next Panel  →", 28, 0f, 84f);
            Layout();
            if (animate) UIKit.FadeIn(0.35f, picture, title, caption);
        }

        void Layout()
        {
            var nextRect = (RectTransform)next.transform;
            var backRect = (RectTransform)back.transform;
            float right = 70f + safe.z;
            UIKit.Anchor(nextRect, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-right, 0f));
            UIKit.Anchor(backRect, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-right - nextRect.sizeDelta.x - 20f, 0f));
            float buttons = nextRect.sizeDelta.x + (back.gameObject.activeSelf ? backRect.sizeDelta.x + 20f : 0f);
            float textRight = right + buttons + 48f;
            float left = 70f + safe.x;
            UIKit.Anchors(title.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(left, -100f), new Vector2(-textRight, -36f));
            UIKit.Anchors(caption.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(left, -232f), new Vector2(-textRight, -108f));
        }

        void Next()
        {
            if (index < panels.Length - 1)
            {
                index++;
                Show(true);
            }
            else if (finish != null)
            {
                finish();
            }
        }

        void Back()
        {
            if (index == 0) return;
            index--;
            Show(true);
        }

        void Corner()
        {
            if (corner != null) corner();
        }

        void Update()
        {
            if (panels == null) return;
            if (Keys.NextDown) Next();
            else if (Keys.PrevDown) Back();
            else if (Keys.BackDown) Corner();
        }
    }
}
