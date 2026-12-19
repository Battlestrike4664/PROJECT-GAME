using UnityEngine;
using UnityEngine.UI;

namespace LostHeritage
{
    /// <summary>Credits and Game Information (storyboard panel 12). Text comes from Content.Credits.</summary>
    public class CreditsScreen : MonoBehaviour
    {
        public void Build()
        {
            var canvas = UIKit.NewCanvas(transform, "Credits Canvas", 10);
            var bgSprite = Art.Load("Art/Backgrounds/bg_menu");
            var bg = UIKit.NewImage(canvas, "Background", bgSprite != null ? bgSprite : Art.Backdrop(Art.Hex("3b2a1c"), UIKit.BG), Color.white);
            UIKit.Stretch(bg.rectTransform);
            if (bgSprite != null) UIKit.Cover(bg, bgSprite);
            var shade = UIKit.NewImage(canvas, "Shade", null, new Color(0.08f, 0.05f, 0.03f, bgSprite != null ? 0.62f : 0f));
            UIKit.Stretch(shade.rectTransform);

            var logo = Art.Load("Art/UI/logo_wide");
            if (logo != null)
            {
                var img = UIKit.NewImage(canvas, "Logo", logo, Color.white);
                img.preserveAspect = true;
                UIKit.Place(img.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(620f, 195f));
            }
            else
            {
                var t = UIKit.NewText(canvas, "Title", Content.GameTitle, UIKit.FontTitle, 72, UIKit.GoldLight, TextAnchor.MiddleCenter);
                UIKit.Place(t.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -60f), new Vector2(1400f, 110f));
            }

            var panel = UIKit.Panel(canvas, "Credits Panel", UIKit.Parchment, UIKit.ParchmentEdge, 18, 3, true);
            UIKit.Place(panel.rectTransform, UIKit.Center, UIKit.Center, new Vector2(0f, -24f), new Vector2(1340f, 670f));

            // Scrollable viewport so full credits, references and AI disclosures never clip on any phone
            var viewport = UIKit.Node(panel.transform, "Viewport");
            UIKit.Stretch(viewport, 52f, 44f, 52f, 34f);
            viewport.gameObject.AddComponent<RectMask2D>();
            var vpHit = viewport.gameObject.AddComponent<Image>();
            vpHit.color = new Color(0f, 0f, 0f, 0f);
            vpHit.raycastTarget = true;

            var scrollContent = UIKit.Node(viewport, "Content");
            scrollContent.anchorMin = new Vector2(0f, 1f);
            scrollContent.anchorMax = new Vector2(1f, 1f);
            scrollContent.pivot = new Vector2(0.5f, 1f);
            scrollContent.anchoredPosition = Vector2.zero;

            var text = UIKit.NewText(scrollContent, "Text", Content.Credits, UIKit.FontBody, 25, UIKit.Brown, TextAnchor.UpperCenter);
            text.lineSpacing = 1.22f;
            UIKit.Stretch(text.rectTransform, 8f, 8f, 8f, 8f);

            var scroll = panel.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = scrollContent;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.scrollSensitivity = 36f;
            scroll.movementType = ScrollRect.MovementType.Clamped;

            Canvas.ForceUpdateCanvases();
            float contentHeight = Mathf.Max(592f, text.preferredHeight + 36f);
            scrollContent.sizeDelta = new Vector2(0f, contentHeight);
            scroll.verticalNormalizedPosition = 1f;

            if (text.preferredHeight > 592f)
            {
                var cue = UIKit.NewText(panel.transform, "Scroll Hint", "Swipe or scroll to read full credits  ↕", UIKit.FontMono, 18, Art.WithAlpha(UIKit.Brown, 0.72f), TextAnchor.MiddleRight);
                UIKit.Place(cue.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-36f, 8f), new Vector2(560f, 30f));
            }

            var back = UIKit.NewButton(canvas, "Back to Main Menu", UIKit.Style.Primary, Game.I.ShowMenu, 28, 380f, 82f);
            UIKit.Anchor((RectTransform)back.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 36f));
        }

        void Update()
        {
            if (Keys.BackDown) Game.I.ShowMenu();
        }
    }
}
