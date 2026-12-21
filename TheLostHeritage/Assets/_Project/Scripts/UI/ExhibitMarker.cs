using UnityEngine;
using UnityEngine.UI;

namespace LostHeritage
{
    /// <summary>A sign above an exhibit. Only the nearest sign becomes a button.</summary>
    public sealed class ExhibitMarker
    {
        public enum Kind { Guardian, Clue, Display }

        // The Scene view and the game use the same names, icons and colours.
        public static string Title(Kind kind, int level)
        {
            if (kind == Kind.Guardian) return "Guardian hint";
            if (kind == Kind.Clue) return level == 0 ? "Map info" : level == 1 ? "Textile info" : "Light switch";
            return level == 0 ? "Journal puzzle" : level == 1 ? "Tile puzzle" : "Shield puzzle";
        }

        public static string Icon(Kind kind) => kind == Kind.Guardian ? "bulb" : kind == Kind.Clue ? "book" : "grid";
        public static Color Accent(Kind kind) => kind == Kind.Guardian ? UIKit.GoldLight :
            kind == Kind.Clue ? new Color32(133, 223, 195, 255) : new Color32(255, 168, 111, 255);

        readonly Kind kind;
        readonly string title, action, locked;
        readonly RectTransform rect;
        readonly Image face, chip, icon, pointer;
        readonly Text label, key;
        readonly Button button;
        (bool near, bool found, int direction)? lastState;

        public ExhibitMarker(RectTransform parent, Kind kind, int level, string action, UnityEngine.Events.UnityAction click)
        {
            this.kind = kind;
            this.action = action;
            title = Title(kind, level);
            locked = "Locked · " + Content.Levels[level].goalClue;
            face = UIKit.Panel(parent, kind + " Marker", UIKit.WoodDeep, UIKit.GoldEdge, 14, 2);
            rect = face.rectTransform;
            UIKit.Anchor(rect, Vector2.zero, new Vector2(0.5f, 0f), Vector2.zero);
            button = face.gameObject.AddComponent<Button>();
            button.targetGraphic = face;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(click);
            button.interactable = face.raycastTarget = false;     // stays off until the player is in reach

            pointer = UIKit.NewImage(rect, "Pointer", null, Accent(kind));
            UIKit.Place(pointer.rectTransform, new Vector2(0.5f, 0f), UIKit.Center, new Vector2(0f, -10f), Vector2.one * 14f);
            pointer.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            chip = UIKit.Panel(rect, "Symbol", Color.white, Color.clear, 9, 0, false);
            var left = new Vector2(0f, 0.5f);
            UIKit.Place(chip.rectTransform, left, left, new Vector2(10f, 0f), Vector2.one * 44f);
            icon = UIKit.NewImage(chip.transform, "Icon", null, UIKit.Ink);
            icon.preserveAspect = true;
            UIKit.Stretch(icon.rectTransform, 7f, 7f, 7f, 7f);
            key = UIKit.NewText(chip.transform, "Key", "", UIKit.FontBold, 24, UIKit.Ink, TextAnchor.MiddleCenter);
            UIKit.Stretch(key.rectTransform);
            label = UIKit.NewText(rect, "Label", "", UIKit.FontBold, 26, UIKit.Cream);
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIKit.Stretch(label.rectTransform, 68f, 0f, 20f, 0f);
        }

        public void Place(Vector2 viewport, Rect canvas, Vector4 safe, bool near, bool found)
        {
            // When the next objective is beyond the camera, point the way below the HUD.
            int direction = viewport.x < 0f ? -1 : viewport.x > 1f ? 1 : 0;
            bool objective = kind == (found ? Kind.Display : Kind.Clue);
            bool show = direction == 0 || objective;
            if (rect.gameObject.activeSelf != show) rect.gameObject.SetActive(show);
            if (!show) return;

            var state = (near, found, direction);
            if (!lastState.HasValue || lastState.Value != state)
            {
                SetAppearance(near, found, direction);
                lastState = state;
            }

            float half = rect.sizeDelta.x * 0.5f;
            float x = Mathf.Clamp(viewport.x * canvas.width, safe.x + half + 24f, canvas.width - safe.z - half - 24f);
            float y = direction == 0 ? viewport.y * canvas.height : canvas.height - safe.w - 226f;
            rect.anchoredPosition = new Vector2(x, Mathf.Clamp(y, safe.y + 200f, canvas.height - safe.w - 220f));
            // Keep the pointer over its object even as the sign approaches the safe area.
            float offset = Mathf.Clamp(viewport.x * canvas.width - x, 18f - half, half - 18f);
            pointer.rectTransform.anchoredPosition = new Vector2(offset, -10f);
        }

        void SetAppearance(bool near, bool found, int direction)
        {
            bool inReach = near && direction == 0;
            bool lockedCase = kind == Kind.Display && !found;
            bool ready = inReach && !lockedCase;
            bool keyboard = ready && !Application.isMobilePlatform;
            Color accent = lockedCase ? UIKit.Soft : Accent(kind);
            button.interactable = face.raycastTarget = ready;
            face.sprite = ready
                ? Art.Rounded(UIKit.GoldLight, UIKit.Gold, 14, 3)
                : Art.Rounded(UIKit.WoodDeep, accent, 14, 2);
            chip.color = ready ? UIKit.Ink : accent;
            pointer.color = ready ? UIKit.Gold : accent;
            pointer.enabled = direction == 0;
            label.color = ready ? UIKit.Ink : UIKit.Cream;
            label.text = inReach ? (lockedCase ? locked : action) : title;
            rect.sizeDelta = new Vector2(Mathf.Ceil(label.preferredWidth) + 94f, inReach ? 82f : 66f);

            string symbol = Icon(kind);
            if (lockedCase) symbol = "lock";
            if (kind == Kind.Clue && found) symbol = "check";
            if (ready) symbol = "hand";
            if (direction != 0) symbol = direction < 0 ? "arrow_left" : "arrow_right";
            icon.sprite = keyboard ? null : Art.Icon(symbol);
            icon.enabled = icon.sprite != null;
            icon.color = key.color = ready ? UIKit.GoldLight : UIKit.Ink;
            if (keyboard) key.text = "E";
            else if (icon.enabled) key.text = "";
            else if (direction != 0) key.text = direction < 0 ? "<" : ">";
            else if (ready) key.text = "Tap";
            else key.text = kind == Kind.Guardian ? "?" : kind == Kind.Clue ? "i" : lockedCase ? "L" : ">";
        }
    }
}
