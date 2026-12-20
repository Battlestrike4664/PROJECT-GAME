using UnityEngine;
using UnityEngine.UI;

namespace LostHeritage
{
    /// <summary>
    /// Credits & Game Information matching the Version 2 parchment & Belian Wood design:
    /// Full-bleed night museum backdrop with a centered parchment window, scrollable rich-text credits
    /// (Team Silver Arrow, Sarawak heritage references, Cinzel / Plus Jakarta Sans / JetBrains Mono SIL licences,
    /// and AI tools disclosure), and a Gold Back to Main Menu button.
    /// </summary>
    public class CreditsScreen : MonoBehaviour
    {
        public void Build()
        {
            var canvas = UIKit.NewCanvas(transform, "Credits Canvas", 10);
            var bgSprite = Art.Load("Art/Backgrounds/bg_menu");
            var bg = UIKit.NewImage(canvas, "Background", bgSprite != null ? bgSprite : Art.Backdrop(Art.Hex("301D13"), UIKit.BG), Color.white);
            UIKit.Stretch(bg.rectTransform);
            if (bgSprite != null) UIKit.Cover(bg, bgSprite);
            var shade = UIKit.NewImage(canvas, "Shade", null, new Color(0.06f, 0.035f, 0.02f, 0.72f));
            UIKit.Stretch(shade.rectTransform);

            var w = UIKit.NewWindow(canvas, "Credits Window", "CREDITS & INFORMATION", new Vector2(1380f, 920f), "book", false, false);
            UIKit.HeaderButton(w, "close", UIKit.Style.Close, Game.I.ShowMenu, 52f, "X");

            // Scrollable cream card body
            var card = UIKit.Panel(w.Body, "Scroll Card", UIKit.Paper, UIKit.CreamEdge, 14, 2, true);
            UIKit.Stretch(card.rectTransform, 0f, 92f, 0f, 0f);

            var viewport = UIKit.Node(card.transform, "Viewport");
            UIKit.Stretch(viewport, 38f, 48f, 38f, 26f);
            viewport.gameObject.AddComponent<RectMask2D>();
            var vpHit = viewport.gameObject.AddComponent<Image>();
            vpHit.color = new Color(0f, 0f, 0f, 0f);
            vpHit.raycastTarget = true;

            var scrollContent = UIKit.Node(viewport, "Content");
            scrollContent.anchorMin = new Vector2(0f, 1f);
            scrollContent.anchorMax = new Vector2(1f, 1f);
            scrollContent.pivot = new Vector2(0.5f, 1f);
            scrollContent.anchoredPosition = Vector2.zero;

            var text = UIKit.NewText(scrollContent, "Text", Content.Credits, UIKit.FontBody, 24, UIKit.Ink, TextAnchor.UpperCenter);
            text.lineSpacing = 1.26f;
            UIKit.Stretch(text.rectTransform, 10f, 10f, 10f, 10f);

            var scroll = card.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = scrollContent;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.scrollSensitivity = 36f;
            scroll.movementType = ScrollRect.MovementType.Clamped;

            Canvas.ForceUpdateCanvases();
            float contentHeight = Mathf.Max(610f, text.preferredHeight + 40f);
            scrollContent.sizeDelta = new Vector2(0f, contentHeight);
            scroll.verticalNormalizedPosition = 1f;

            var cue = UIKit.NewText(card.transform, "Scroll Hint", "Swipe or scroll to read full credits  ↕", UIKit.FontMono, 18, UIKit.InkSoft, TextAnchor.MiddleRight);
            UIKit.Place(cue.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-24f, 6f), new Vector2(540f, 26f));

            var back = UIKit.NewButton(w.Body, "BACK TO MAIN MENU", UIKit.Style.Primary, Game.I.ShowMenu, 25, 380f, 74f, 0f, "arrow_left");
            UIKit.Anchor((RectTransform)back.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero);
        }

        void Update()
        {
            if (Keys.BackDown) Game.I.ShowMenu();
        }
    }
}
