using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace LostHeritage
{
    /// <summary>
    /// Helpers that build the user interface in code: canvases, panels, text, icon buttons, parchment windows and sliders.
    /// Every size is in canvas units on a 1920 x 1080 layout.
    /// Colours, fonts and layout follow the Version 2 Design & UI Layout Specification (design.pdf):
    /// Belian Wood, Pua Kumbu Red, Lamplight Gold, Parchment Cream, Rainforest Green and Urgency Red,
    /// Cinzel Bold for display text and Plus Jakarta Sans for body and UI text.
    /// </summary>
    public static class UIKit
    {
        // ---------- colours (Version 2 palette) ----------
        public static readonly Color BG = Art.Hex("120B07");            // cutscene / deep museum viewport
        public static readonly Color Wood = Art.Hex("2B1911");          // Belian Wood
        public static readonly Color WoodPanel = Art.Hex("24150E");     // dark modal shells
        public static readonly Color WoodDeep = Art.Hex("1A0F0A");      // inset boxes on dark shells
        public static readonly Color WoodGlass = new Color(0.086f, 0.051f, 0.035f, 0.84f); // translucent HUD
        public static readonly Color PuaRed = Art.Hex("8C1D18");        // Pua Kumbu Red
        public static readonly Color Gold = Art.Hex("D9A441");          // Lamplight Gold
        public static readonly Color GoldLight = Art.Hex("F2D58A");
        public static readonly Color GoldEdge = Art.Hex("B8893F");
        public static readonly Color Cream = Art.Hex("F5EBD6");         // Parchment Cream
        public static readonly Color Paper = Art.Hex("FBF4E4");         // catalogue cards
        public static readonly Color HeaderCream = Art.Hex("EFE1C4");
        public static readonly Color Green = Art.Hex("1F4732");         // Rainforest Green
        public static readonly Color Urgency = Art.Hex("C9342C");       // Urgency Red
        public static readonly Color Ink = Art.Hex("2B1911");
        public static readonly Color InkSoft = Art.Hex("7A6450");
        public static readonly Color Soft = Art.Hex("D9CBB4");
        public static readonly Color Edge = Art.Hex("8A6A3E");
        public static readonly Color CreamEdge = Art.Hex("D9C39A");
        public static readonly Color ParchmentEdge = Art.Hex("C9A15A");

        // names kept from the starter scripts
        public static readonly Color PillFill = WoodGlass;
        public static readonly Color Parchment = Cream;
        public static readonly Color Brown = Ink;
        public static readonly Color Red = Urgency;
        public static readonly Color PaperFill = Paper;
        public static readonly Color PaperEdge = CreamEdge;
        public static readonly Color SlotFill = Art.Hex("F6ECD8");
        public static readonly Color SlotEdge = ParchmentEdge;
        public static readonly Color DarkButton = new Color(0.12f, 0.07f, 0.05f, 0.82f);

        // ---------- fonts (files in Resources/Fonts) ----------
        public const string FontTitle = "Cinzel-Bold";
        public const string FontBody = "PlusJakartaSans-Regular";
        public const string FontBold = "PlusJakartaSans-SemiBold";
        public const string FontMono = "JetBrainsMono-Medium";

        public const float HeaderHeight = 84f;
        public static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

        public enum Style { Primary, Secondary, Pill, Paper, Slot, Danger, Ghost, Close }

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

        /// <summary>Removes every child (works in Play mode and in the editor capture tools).</summary>
        public static void Clear(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--)
            {
                var g = t.GetChild(i).gameObject;
                g.SetActive(false);
                if (Application.isPlaying) Object.Destroy(g);
                else Object.DestroyImmediate(g);
            }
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

        /// <summary>White UI icon from Resources/Art/UI/Icons, tinted. Returns null when the icon file is missing.</summary>
        public static Image NewIcon(Transform parent, string icon, Color tint, float size)
        {
            var s = Art.Icon(icon);
            if (s == null) return null;
            var img = NewImage(parent, "Icon " + icon, s, tint);
            img.preserveAspect = true;
            img.rectTransform.sizeDelta = new Vector2(size, size);
            return img;
        }

        /// <summary>Rounded panel with a border.</summary>
        public static Image Panel(Transform parent, string panelName, Color fill, Color border, int radius = 14, int borderWidth = 2, bool blocksTaps = true)
        {
            return NewImage(parent, panelName, Art.Rounded(fill, border, radius, borderWidth), Color.white, true, blocksTaps);
        }

        /// <summary>Thin line (divider).</summary>
        public static Image Line(Transform parent, Color color)
        {
            return NewImage(parent, "Divider", null, color);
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

        /// <summary>Text placed in one call.</summary>
        public static Text Label(Transform parent, string textName, string text, string font, int size, Color color, TextAnchor align,
            Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 boxSize)
        {
            var t = NewText(parent, textName, text, font, size, color, align);
            Place(t.rectTransform, anchor, pivot, position, boxSize);
            return t;
        }

        /// <summary>Text that fills a panel body, top-left aligned, dark brown on parchment.</summary>
        public static Text BodyText(RectTransform body, int size = 26)
        {
            var t = NewText(body, "Text", "", FontBody, size, Ink, TextAnchor.UpperLeft);
            Stretch(t.rectTransform);
            return t;
        }

        public static void AddShadow(Graphic g, float alpha = 0.8f)
        {
            var s = g.gameObject.AddComponent<Shadow>();
            s.effectColor = new Color(0f, 0f, 0f, alpha);
            s.effectDistance = new Vector2(2f, -2f);
        }

        /// <summary>Icon + text centred together (not clickable). The node sizes itself to the content.</summary>
        public static ButtonInfo IconLabel(Transform parent, string labelName, string text, string font, int size, Color color, string icon, float height)
        {
            var rt = Node(parent, labelName);
            var t = NewText(rt, "Label", text, font, size, color, TextAnchor.MiddleCenter);
            Image ic = null;
            var s = Art.Icon(icon);
            if (s != null)
            {
                ic = NewImage(rt, "Icon", s, color);
                ic.preserveAspect = true;
            }
            var info = rt.gameObject.AddComponent<ButtonInfo>();
            info.Init(t, ic, size, 0f, height, 0f, false);
            return info;
        }

        // ---------- buttons ----------

        static void StyleColors(Style style, out Color fill, out Color border, out Color ink, out string font, out int borderWidth)
        {
            borderWidth = 2;
            switch (style)
            {
                case Style.Primary:
                    fill = Gold; border = Art.Hex("E9BF62"); ink = Ink; font = FontTitle; break;
                case Style.Pill:
                    fill = WoodGlass; border = Edge; ink = Cream; font = FontBold; break;
                case Style.Paper:
                    fill = Paper; border = CreamEdge; ink = Ink; font = FontBold; break;
                case Style.Slot:
                    fill = SlotFill; border = SlotEdge; ink = Ink; font = FontBody; break;
                case Style.Danger:
                    fill = Art.Hex("A3271F"); border = Art.Hex("D9604F"); ink = Cream; font = FontTitle; break;
                case Style.Ghost:
                    fill = Paper; border = ParchmentEdge; ink = Ink; font = FontBold; break;
                case Style.Close:
                    fill = Art.Hex("A3271F"); border = Art.Hex("7E1A15"); ink = Cream; font = FontBold; break;
                default:
                    fill = DarkButton; border = Edge; ink = Cream; font = FontTitle; break;
            }
        }

        /// <summary>
        /// A button with an optional icon (Resources/Art/UI/Icons) and a label.
        /// Width grows with the label unless fixedWidth is given (then the label wraps).
        /// </summary>
        public static Button NewButton(Transform parent, string label, Style style, System.Action onClick,
            int fontSize = 28, float minWidth = 0f, float height = 84f, float fixedWidth = 0f, string icon = null, bool iconAfter = false)
        {
            Color fill, border, ink;
            string font;
            int bw;
            StyleColors(style, out fill, out border, out ink, out font, out bw);
            string nodeName = string.IsNullOrEmpty(label) ? (string.IsNullOrEmpty(icon) ? "Button" : icon + " Button") : label;
            var bg = NewImage(parent, nodeName, Art.Rounded(fill, border, 10, bw), Color.white, true, true);
            var button = bg.gameObject.AddComponent<Button>();
            button.targetGraphic = bg;
            Tint(button);
            var text = NewText(bg.transform, "Label", label ?? "", font, fontSize, ink, TextAnchor.MiddleCenter);
            Image iconImage = null;
            var iconSprite = Art.Icon(icon);
            if (iconSprite != null)
            {
                iconImage = NewImage(bg.transform, "Icon", iconSprite, ink);
                iconImage.preserveAspect = true;
            }
            var info = bg.gameObject.AddComponent<ButtonInfo>();
            info.Init(text, iconImage, fontSize, minWidth, height, fixedWidth, iconAfter);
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

        /// <summary>Square icon-only button (falls back to a short text when the icon file is missing).</summary>
        public static Button IconButton(Transform parent, string icon, Style style, System.Action onClick, float size = 60f, string fallback = "")
        {
            var b = NewButton(parent, "", style, onClick, Mathf.RoundToInt(size * 0.4f), size, size, 0f, icon);
            var info = b.GetComponent<ButtonInfo>();
            info.Square = true;
            if (info.Icon == null && !string.IsNullOrEmpty(fallback)) info.Label.text = fallback;
            info.Relayout();
            return b;
        }

        /// <summary>Changes a button's label (and optionally its size settings) and resizes it to fit.</summary>
        public static void SetButtonLabel(Button b, string label, int fontSize, float minWidth, float height)
        {
            var info = b.GetComponent<ButtonInfo>();
            if (info == null) return;
            info.FontSize = fontSize;
            info.Label.fontSize = fontSize;
            info.MinWidth = minWidth;
            info.Height = height;
            info.Label.text = label;
            info.Relayout();
        }

        public static void SetButtonLabel(Button b, string label)
        {
            var info = b.GetComponent<ButtonInfo>();
            if (info == null) return;
            info.Label.text = label;
            info.Relayout();
        }

        /// <summary>Swaps a button's icon (for example speaker / speaker_off).</summary>
        public static void SetButtonIcon(Button b, string icon)
        {
            var info = b.GetComponent<ButtonInfo>();
            if (info == null || info.Icon == null) return;
            var s = Art.Icon(icon);
            if (s != null) info.Icon.sprite = s;
            info.Relayout();
        }

        /// <summary>Changes a button's colours (for example a gold ring when an answer is selected).</summary>
        public static void SetLook(Button b, Color fill, Color border, int borderWidth, int radius = 10)
        {
            var img = (Image)b.targetGraphic;
            img.sprite = Art.Rounded(fill, border, radius, borderWidth);
            img.type = Image.Type.Sliced;
        }

        /// <summary>Turns a button on or off; an off button is faded (label and icon included).</summary>
        public static void SetEnabled(Button b, bool on)
        {
            b.interactable = on;
            var cg = b.GetComponent<CanvasGroup>();
            if (cg == null) cg = b.gameObject.AddComponent<CanvasGroup>();
            cg.alpha = on ? 1f : 0.42f;
        }

        public static void Tint(Selectable s)
        {
            var cb = s.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(0.94f, 0.94f, 0.94f, 1f);
            cb.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            cb.selectedColor = Color.white;
            cb.disabledColor = Color.white;
            cb.colorMultiplier = 1f;
            cb.fadeDuration = 0.08f;
            s.colors = cb;
            var nav = new Navigation();
            nav.mode = Navigation.Mode.None;
            s.navigation = nav;
        }

        // ---------- windows (parchment or dark wood) ----------

        public class Window
        {
            public RectTransform Root, Panel, Header, Body;
            public Text Title;
            public float TitleRight;
            public float Cursor;
            public bool Dark;
        }

        /// <summary>
        /// A window over a 60% dimmed backdrop: header bar (icon + Cinzel title on the left, buttons added on the right
        /// with HeaderButton) and a body area. Parchment by default, dark Belian wood when dark = true.
        /// </summary>
        public static Window NewWindow(Transform canvas, string windowName, string title, Vector2 size, string icon = null, bool dark = false, bool dim = true)
        {
            var w = new Window();
            w.Dark = dark;
            w.Root = Node(canvas, windowName);
            Stretch(w.Root);
            if (dim)
            {
                var d = NewImage(w.Root, "Dim", null, new Color(0f, 0f, 0f, 0.6f), false, true);
                Stretch(d.rectTransform);
            }
            var panel = Panel(w.Root, "Panel", dark ? WoodPanel : Cream, dark ? GoldEdge : ParchmentEdge, 16, 3, true);
            Place(panel.rectTransform, Center, Center, Vector2.zero, size);
            w.Panel = panel.rectTransform;

            w.Header = Node(panel.transform, "Header");
            Anchors(w.Header, new Vector2(0f, 1f), Vector2.one, new Vector2(0f, -HeaderHeight), Vector2.zero);
            if (!dark)
            {
                var hb = NewImage(w.Header, "Header Fill", Art.Rounded(HeaderCream, HeaderCream, 14, 0), Color.white, true);
                Stretch(hb.rectTransform, 3f, 0f, 3f, 3f);
                var hbBase = NewImage(w.Header, "Header Fill Base", null, HeaderCream);
                Anchors(hbBase.rectTransform, Vector2.zero, new Vector2(1f, 0f), new Vector2(3f, 0f), new Vector2(-3f, 24f));
            }
            var line = Line(w.Header, dark ? Art.WithAlpha(GoldEdge, 0.55f) : CreamEdge);
            Anchors(line.rectTransform, Vector2.zero, new Vector2(1f, 0f), new Vector2(3f, 0f), new Vector2(-3f, 2f));

            float x = 30f;
            var iconImg = NewIcon(w.Header, icon, dark ? Gold : PuaRed, 30f);
            if (iconImg != null)
            {
                Anchor(iconImg.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(x, 0f));
                x += 44f;
            }
            w.Title = NewText(w.Header, "Title", title, FontTitle, 30, dark ? Cream : Ink);
            w.Title.horizontalOverflow = HorizontalWrapMode.Overflow;
            float tw = w.Title.preferredWidth;
            Place(w.Title.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(x, 0f), new Vector2(tw + 10f, 60f));
            w.TitleRight = x + tw;

            w.Body = Node(panel.transform, "Body");
            Stretch(w.Body, 32f, 30f, 32f, HeaderHeight + 24f);
            w.Cursor = -18f;
            return w;
        }

        /// <summary>Adds a square icon button to the right end of a window header (right to left).</summary>
        public static Button HeaderButton(Window w, string icon, Style style, System.Action onClick, float size = 52f, string fallback = "")
        {
            var b = IconButton(w.Header, icon, style, onClick, size, fallback);
            Anchor((RectTransform)b.transform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(w.Cursor, 0f));
            w.Cursor -= size + 10f;
            return b;
        }

        /// <summary>Reserves a slot in the header (right to left) for custom content such as a timer badge.</summary>
        public static RectTransform HeaderSlot(Window w, float width, float height = 52f)
        {
            var rt = Node(w.Header, "Header Slot");
            Place(rt, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(w.Cursor, 0f), new Vector2(width, height));
            w.Cursor -= width + 10f;
            return rt;
        }

        /// <summary>Parchment window with a red Close button (kept for the starter API).</summary>
        public static RectTransform Modal(Transform canvas, string modalName, string title, Vector2 size, System.Action onClose,
            out RectTransform body, out Text titleText, string icon = null)
        {
            var w = NewWindow(canvas, modalName, title, size, icon);
            if (onClose != null) HeaderButton(w, "close", Style.Close, onClose, 52f, "X");
            body = w.Body;
            titleText = w.Title;
            return w.Root;
        }

        // ---------- slider ----------

        public static Slider NewSlider(Transform parent, string sliderName, float value, System.Action<float> onChange, Vector2 size)
        {
            var root = Node(parent, sliderName);
            root.sizeDelta = size;
            var hit = root.gameObject.AddComponent<Image>();
            hit.color = new Color(0f, 0f, 0f, 0f);
            var slider = root.gameObject.AddComponent<Slider>();

            var track = NewImage(root, "Track", Art.Rounded(Art.Hex("E3D2B0"), Art.Hex("D2BC8F"), 8, 1), Color.white, true, false);
            Anchors(track.rectTransform, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, -8f), new Vector2(0f, 8f));
            var fillArea = Node(root, "Fill Area");
            Anchors(fillArea, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, -8f), new Vector2(0f, 8f));
            var fill = NewImage(fillArea, "Fill", Art.Rounded(Gold, Gold, 8, 0), Color.white, true, false);
            Stretch(fill.rectTransform);
            var handleArea = Node(root, "Handle Area");
            Anchors(handleArea, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(18f, 0f), new Vector2(-18f, 0f));
            var handle = NewImage(handleArea, "Handle", Art.Rounded(Paper, Gold, 17, 4), Color.white, true, true);
            handle.rectTransform.sizeDelta = new Vector2(34f, 34f);

            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            Tint(slider);
            slider.value = Mathf.Clamp01(value);
            if (onChange != null) slider.onValueChanged.AddListener(v => onChange(v));
            return slider;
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
