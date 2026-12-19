using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace LostHeritage
{
    /// <summary>
    /// Helpers that build the user interface in code: canvases, panels, text, buttons and pop-up windows.
    /// Every size is in canvas units on a 1920 x 1080 layout (the canvas always matches 1080 units tall).
    /// The colours and fonts copy the AI Studio prototype.
    /// </summary>
    public static class UIKit
    {
        // ---------- colours ----------
        public static readonly Color BG = Art.Hex("1a110b");
        public static readonly Color PillFill = new Color(0.102f, 0.067f, 0.043f, 0.78f);
        public static readonly Color Cream = Art.Hex("f4eadb");
        public static readonly Color Soft = Art.Hex("e3d4bf");
        public static readonly Color Gold = Art.Hex("e2a23b");
        public static readonly Color GoldLight = Art.Hex("f6d58a");
        public static readonly Color Ink = Art.Hex("2a1a0e");
        public static readonly Color Edge = Art.Hex("8c6a3e");
        public static readonly Color DarkButton = Art.Hex("2a1c12");
        public static readonly Color Parchment = Art.Hex("f4e6c8");
        public static readonly Color ParchmentEdge = Art.Hex("c9a15a");
        public static readonly Color Brown = Art.Hex("3a2418");
        public static readonly Color Red = Art.Hex("b8322a");
        public static readonly Color PaperFill = Art.Hex("fbf3e2");
        public static readonly Color PaperEdge = Art.Hex("b08a55");
        public static readonly Color SlotFill = Art.Hex("efe0c2");
        public static readonly Color SlotEdge = Art.Hex("a07a45");

        // ---------- fonts (files in Resources/Fonts) ----------
        public const string FontTitle = "Fraunces-SemiBold";
        public const string FontBody = "PlusJakartaSans-Regular";
        public const string FontBold = "PlusJakartaSans-SemiBold";
        public const string FontMono = "JetBrainsMono-Medium";

        public static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

        public enum Style { Primary, Secondary, Pill, Paper, Slot }

        // ---------- layout ----------

        public static RectTransform NewCanvas(Transform parent, string canvasName, int order)
        {
            var go = new GameObject(canvasName, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            go.AddComponent<GraphicRaycaster>();
            return (RectTransform)go.transform;
        }

        public static RectTransform Node(Transform parent, string nodeName)
        {
            var go = new GameObject(nodeName, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        /// <summary>Fill the parent, leaving gaps: left, bottom, right, top.</summary>
        public static RectTransform Stretch(RectTransform rt, float left = 0f, float bottom = 0f, float right = 0f, float top = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = Center;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        public static RectTransform Anchors(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            return rt;
        }

        /// <summary>Pin to one anchor point, keeping the current size.</summary>
        public static RectTransform Anchor(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 position)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = position;
            return rt;
        }

        public static RectTransform Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            Anchor(rt, anchor, pivot, position);
            rt.sizeDelta = size;
            return rt;
        }

        /// <summary>Notch and rounded-corner gaps in canvas units: x = left, y = bottom, z = right, w = top.</summary>
        public static Vector4 SafeInsets()
        {
            Rect safe = Screen.safeArea;
            float sw = Mathf.Max(1f, Screen.width);
            float sh = Mathf.Max(1f, Screen.height);
            float k = Mathf.Max(1920f / sw, 1080f / sh);
            return new Vector4(safe.xMin * k, safe.yMin * k, (sw - safe.xMax) * k, (sh - safe.yMax) * k);
        }

        // ---------- pictures and text ----------

        public static Image NewImage(Transform parent, string imageName, Sprite sprite, Color color, bool sliced = false, bool blocksTaps = false)
        {
            var rt = Node(parent, imageName);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            if (sliced && sprite != null) img.type = Image.Type.Sliced;
            img.raycastTarget = blocksTaps;
            return img;
        }

        /// <summary>Rounded panel with a border.</summary>
        public static Image Panel(Transform parent, string panelName, Color fill, Color border, int radius = 14, int borderWidth = 2, bool blocksTaps = true)
        {
            return NewImage(parent, panelName, Art.Rounded(fill, border, radius, borderWidth), Color.white, true, blocksTaps);
        }

        /// <summary>Makes a full-screen picture cover the screen without stretching (like CSS object-fit: cover).</summary>
        public static void Cover(Image img, Sprite sprite, float pivotY = 0.5f)
        {
            img.rectTransform.pivot = new Vector2(0.5f, pivotY);
            var fitter = img.gameObject.GetComponent<AspectRatioFitter>();
            if (fitter == null) fitter = img.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = sprite != null ? sprite.rect.width / sprite.rect.height : 16f / 9f;
        }

        public static Text NewText(Transform parent, string textName, string text, string font, int size, Color color, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var rt = Node(parent, textName);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = Art.GetFont(font);
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.lineSpacing = 1.05f;
            t.supportRichText = true;
            t.raycastTarget = false;
            t.text = text;
            return t;
        }

        /// <summary>Text that fills a panel body, top-left aligned, dark brown on parchment.</summary>
        public static Text BodyText(RectTransform body, int size = 28)
        {
            var t = NewText(body, "Text", "", FontBody, size, Brown, TextAnchor.UpperLeft);
            Stretch(t.rectTransform);
            return t;
        }

        public static void AddShadow(Graphic g)
        {
            var s = g.gameObject.AddComponent<Shadow>();
            s.effectColor = new Color(0f, 0f, 0f, 0.8f);
            s.effectDistance = new Vector2(2f, -2f);
        }

        // ---------- buttons ----------

        static void StyleColors(Style style, out Color fill, out Color border, out Color ink, out string font)
        {
            switch (style)
            {
                case Style.Primary:
                    fill = Gold; border = GoldLight; ink = Ink; font = FontBold; break;
                case Style.Pill:
                    fill = PillFill; border = Edge; ink = Cream; font = FontBody; break;
                case Style.Paper:
                    fill = PaperFill; border = PaperEdge; ink = Brown; font = FontBody; break;
                case Style.Slot:
                    fill = SlotFill; border = SlotEdge; ink = Brown; font = FontBody; break;
                default:
                    fill = DarkButton; border = Edge; ink = Cream; font = FontBody; break;
            }
        }

        static float Pad(int fontSize)
        {
            return Mathf.Max(22f, fontSize * 1.2f);
        }

        /// <summary>
        /// A button with a label. Width grows with the label unless fixedWidth is given (then the label wraps).
        /// </summary>
        public static Button NewButton(Transform parent, string label, Style style, System.Action onClick,
            int fontSize = 28, float minWidth = 0f, float height = 84f, float fixedWidth = 0f)
        {
            Color fill, border, ink;
            string font;
            StyleColors(style, out fill, out border, out ink, out font);
            var bg = Panel(parent, label, fill, border, 12, 2, true);
            var button = bg.gameObject.AddComponent<Button>();
            button.targetGraphic = bg;
            Tint(button);
            var text = NewText(bg.transform, "Label", label, font, fontSize, ink, TextAnchor.MiddleCenter);
            if (fixedWidth > 0f)
            {
                Stretch(text.rectTransform, 24f, 10f, 24f, 10f);
                bg.rectTransform.sizeDelta = new Vector2(fixedWidth, height);
            }
            else
            {
                text.horizontalOverflow = HorizontalWrapMode.Overflow;
                Stretch(text.rectTransform);
                bg.rectTransform.sizeDelta = new Vector2(Mathf.Max(minWidth, text.preferredWidth + Pad(fontSize) * 2f), height);
            }
            if (onClick != null)
            {
                button.onClick.AddListener(() =>
                {
                    if (Sound.I != null) Sound.I.Play("tap");
                    onClick();
                });
            }
            return button;
        }

        /// <summary>Changes a button's label and resizes it to fit.</summary>
        public static void SetButtonLabel(Button b, string label, int fontSize, float minWidth, float height)
        {
            var text = b.GetComponentInChildren<Text>(true);
            text.text = label;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            ((RectTransform)b.transform).sizeDelta = new Vector2(Mathf.Max(minWidth, text.preferredWidth + Pad(fontSize) * 2f), height);
        }

        /// <summary>Changes a button's colours (for example a gold border when an answer is selected).</summary>
        public static void SetLook(Button b, Color fill, Color border, int borderWidth)
        {
            var img = (Image)b.targetGraphic;
            img.sprite = Art.Rounded(fill, border, 12, borderWidth);
        }

        public static void Tint(Selectable s)
        {
            var cb = s.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(0.93f, 0.93f, 0.93f, 1f);
            cb.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            cb.selectedColor = Color.white;
            cb.disabledColor = new Color(1f, 1f, 1f, 0.45f);
            cb.colorMultiplier = 1f;
            cb.fadeDuration = 0.08f;
            s.colors = cb;
            var nav = new Navigation();
            nav.mode = Navigation.Mode.None;
            s.navigation = nav;
        }

        // ---------- pop-up windows ----------

        /// <summary>
        /// A parchment window over a dimmed screen, with a title and an optional Close button.
        /// Put the window's contents inside body.
        /// </summary>
        public static RectTransform Modal(Transform canvas, string modalName, string title, Vector2 size, System.Action onClose,
            out RectTransform body, out Text titleText)
        {
            var root = Node(canvas, modalName);
            Stretch(root);
            var dim = NewImage(root, "Dim", null, new Color(0f, 0f, 0f, 0.6f), false, true);
            Stretch(dim.rectTransform);
            var panel = Panel(root, "Panel", Parchment, ParchmentEdge, 18, 3, true);
            Place(panel.rectTransform, Center, Center, Vector2.zero, size);
            titleText = NewText(panel.transform, "Title", title, FontTitle, 44, Brown);
            Anchors(titleText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(48f, -96f), new Vector2(-220f, -28f));
            if (onClose != null)
            {
                var close = NewButton(panel.transform, "Close", Style.Secondary, onClose, 26, 0f, 64f);
                Anchor((RectTransform)close.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-28f, -28f));
            }
            body = Node(panel.transform, "Body");
            Stretch(body, 48f, 40f, 48f, 120f);
            return root;
        }

        // ---------- small animations ----------

        public static IEnumerator Shake(RectTransform rt, float time = 0.3f, float amount = 14f)
        {
            Vector2 start = rt.anchoredPosition;
            float t = 0f;
            while (t < time && rt != null)
            {
                t += Time.unscaledDeltaTime;
                float k = 1f - t / time;
                rt.anchoredPosition = start + new Vector2(Mathf.Sin(t * 70f) * amount * k, 0f);
                yield return null;
            }
            if (rt != null) rt.anchoredPosition = start;
        }

        /// <summary>Fades graphics in from invisible (used when a story panel changes).</summary>
        public static void FadeIn(float seconds, params Graphic[] graphics)
        {
            foreach (var g in graphics)
            {
                if (g == null) continue;
                g.canvasRenderer.SetAlpha(0f);
                g.CrossFadeAlpha(1f, seconds, true);
            }
        }
    }
}
