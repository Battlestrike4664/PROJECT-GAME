using UnityEngine;
using UnityEngine.UI;

namespace LostHeritage
{
    /// <summary>
    /// Full-bleed 16:9 story cutscene panels matching design.pdf p. 3:
    /// Dark museum viewport (#120B07), translucent floating top-left Main Menu / Skip pill,
    /// top-right Panel X / 3 counter pill, and dark narrative footer with Cinzel uppercase heading,
    /// Plus Jakarta Sans caption on the left, and Back / Gold Next CTA on the right.
    /// Keyboard: Right / Enter / Space = next, Left = back, Esc = corner button.
    /// </summary>
    public class StoryScreen : MonoBehaviour
    {
        const float BarHeight = 232f;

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

            pictures = new Sprite[panels.Length];
            for (int i = 0; i < panels.Length; i++)
                pictures[i] = Art.Load("Art/Backgrounds/" + panels[i].image);

            var canvas = UIKit.NewCanvas(transform, "Story Canvas", 10);
            var backdrop = UIKit.NewImage(canvas, "Backdrop", null, UIKit.BG);
            UIKit.Stretch(backdrop.rectTransform);

            // Picture viewport above narrative bar
            var area = UIKit.Node(canvas, "Picture Area");
            UIKit.Stretch(area, 0f, BarHeight, 0f, 0f);
            picture = UIKit.NewImage(area, "Picture", null, Color.white);
            UIKit.Cover(picture, null, 0.72f);
            missingNote = UIKit.NewText(area, "Missing Picture Note", "", UIKit.FontMono, 22, UIKit.Soft, TextAnchor.MiddleCenter);
            UIKit.Stretch(missingNote.rectTransform, 80f, 80f, 80f, 80f);

            // Subtle dark fade bridging artwork into bottom narrative bar
            var fade = UIKit.NewImage(canvas, "Fade", Art.Fade(Art.WithAlpha(UIKit.BG, 0.96f)), Color.white);
            UIKit.Anchors(fade.rectTransform, Vector2.zero, new Vector2(1f, 0f), new Vector2(0f, BarHeight - 2f), new Vector2(0f, BarHeight + 175f));

            // Bottom narrative bar (#120B07)
            var bar = UIKit.NewImage(canvas, "Caption Bar", null, UIKit.BG);
            UIKit.Anchors(bar.rectTransform, Vector2.zero, new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, BarHeight));
            var topLine = UIKit.Line(bar.transform, Art.WithAlpha(UIKit.Edge, 0.50f));
            UIKit.Anchors(topLine.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(0f, -2f), Vector2.zero);

            title = UIKit.NewText(bar.transform, "Title", "", UIKit.FontTitle, 42, UIKit.Cream, TextAnchor.MiddleLeft);
            caption = UIKit.NewText(bar.transform, "Caption", "", UIKit.FontBody, 27, UIKit.Soft, TextAnchor.UpperLeft);
            caption.lineSpacing = 1.24f;

            next = UIKit.NewButton(bar.transform, "Next Panel", UIKit.Style.Primary, Next, 24, 240f, 74f, 0f, "arrow_right", true);
            var nextInfo = next.GetComponent<ButtonInfo>();
            if (nextInfo != null && nextInfo.Label != null) nextInfo.Label.font = Art.GetFont(UIKit.FontBold);

            back = UIKit.NewButton(bar.transform, "Back", UIKit.Style.Secondary, Back, 24, 152f, 74f, 0f, "arrow_left", false);
            var backInfo = back.GetComponent<ButtonInfo>();
            if (backInfo != null && backInfo.Label != null) backInfo.Label.font = Art.GetFont(UIKit.FontBold);

            // Floating translucent top-left Main Menu / Skip pill
            var cornerButton = UIKit.NewButton(canvas, cornerIsSkip ? "Skip" : "Main Menu", UIKit.Style.Pill, Corner, 23, 0f, 54f, 0f, cornerIsSkip ? "arrow_right" : "arrow_left", cornerIsSkip);
            UIKit.Anchor((RectTransform)cornerButton.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(42f + safe.x, -(34f + safe.w)));

            // Floating top-right Panel counter pill
            var pill = UIKit.Panel(canvas, "Counter Pill", UIKit.WoodGlass, UIKit.Edge, 10, 2, false);
            counterPill = pill.rectTransform;
            UIKit.Place(counterPill, Vector2.one, Vector2.one, new Vector2(-(42f + safe.z), -(34f + safe.w)), new Vector2(180f, 54f));
            counter = UIKit.NewText(pill.transform, "Counter", "", UIKit.FontMono, 23, UIKit.GoldLight, TextAnchor.MiddleCenter);
            UIKit.Stretch(counter.rectTransform);

            index = 0;
            Show(false);
        }

        void Show(bool animate)
        {
            Content.Panel p = panels[index];
            Sprite s = pictures[index];
            picture.sprite = s;
            picture.color = s != null ? Color.white : Art.Hex("24150E");
            UIKit.Cover(picture, s, 0.72f);
            missingNote.text = s != null ? "" : "Add this picture: Assets/_Project/Resources/Art/Backgrounds/" + p.image + ".png";

            title.text = p.title.ToUpperInvariant();
            caption.text = p.caption;
            counter.text = "Panel " + (index + 1) + " / " + panels.Length;
            counterPill.sizeDelta = new Vector2(counter.preferredWidth + 42f, 54f);

            back.gameObject.SetActive(index > 0);
            bool last = index == panels.Length - 1;
            UIKit.SetButtonLabel(next, last ? lastLabel : "Next Panel", 24, 230f, 74f);
            Layout();

            if (animate) UIKit.FadeIn(0.32f, picture, title, caption);
        }

        void Layout()
        {
            var nextRect = (RectTransform)next.transform;
            var backRect = (RectTransform)back.transform;
            float right = 74f + safe.z;
            UIKit.Anchor(nextRect, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-right, 0f));
            UIKit.Anchor(backRect, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-right - nextRect.sizeDelta.x - 18f, 0f));

            float buttons = nextRect.sizeDelta.x + (back.gameObject.activeSelf ? backRect.sizeDelta.x + 18f : 0f);
            float textRight = right + buttons + 56f;
            float left = 78f + safe.x;
            UIKit.Anchors(title.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(left, -94f), new Vector2(-textRight, -34f));
            UIKit.Anchors(caption.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(left, -214f), new Vector2(-textRight, -104f));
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
