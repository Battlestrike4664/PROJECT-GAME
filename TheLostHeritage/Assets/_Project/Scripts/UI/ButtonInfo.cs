using UnityEngine;
using UnityEngine.UI;

namespace LostHeritage
{
    /// <summary>
    /// Lays out a button's (or label's) optional icon and text side by side, centred, and sizes the rect to fit.
    /// Created by UIKit.NewButton / UIKit.IconLabel; call Relayout() after changing the text or icon.
    /// </summary>
    public class ButtonInfo : MonoBehaviour
    {
        public Text Label;
        public Image Icon;
        public int FontSize = 28;
        public float MinWidth;
        public float Height = 84f;
        public float FixedWidth;
        public bool IconAfter;
        public bool Square;
        public int Radius = 10;

        public void Init(Text label, Image icon, int fontSize, float minWidth, float height, float fixedWidth, bool iconAfter)
        {
            Label = label;
            Icon = icon;
            FontSize = fontSize;
            MinWidth = minWidth;
            Height = height;
            FixedWidth = fixedWidth;
            IconAfter = iconAfter;
            Relayout();
        }

        public void Relayout()
        {
            var rt = (RectTransform)transform;
            bool hasText = Label != null && !string.IsNullOrEmpty(Label.text);
            bool hasIcon = Icon != null && Icon.sprite != null;
            if (Icon != null) Icon.gameObject.SetActive(hasIcon);

            float iconSize = hasIcon ? Mathf.Round(FontSize * (hasText ? 0.95f : 1.15f)) : 0f;
            float gap = hasIcon && hasText ? Mathf.Round(FontSize * 0.42f) : 0f;
            float pad = Mathf.Max(18f, FontSize * 1.0f);

            float textW = 0f;
            if (Label != null)
            {
                Label.horizontalOverflow = HorizontalWrapMode.Overflow;
                textW = hasText ? Label.preferredWidth : 0f;
            }

            float width;
            if (Square)
            {
                width = Height;
            }
            else if (FixedWidth > 0f)
            {
                width = FixedWidth;
                float avail = width - pad * 2f - iconSize - gap;
                if (textW > avail && Label != null)
                {
                    textW = Mathf.Max(10f, avail);
                    Label.horizontalOverflow = HorizontalWrapMode.Wrap;
                }
            }
            else
            {
                width = Mathf.Max(MinWidth, textW + iconSize + gap + pad * 2f);
            }
            rt.sizeDelta = new Vector2(width, Height);

            float contentW = textW + iconSize + gap;
            float start = -contentW / 2f;
            float iconX, textX;
            if (IconAfter)
            {
                textX = start + textW / 2f;
                iconX = start + textW + gap + iconSize / 2f;
            }
            else
            {
                iconX = start + iconSize / 2f;
                textX = start + iconSize + gap + textW / 2f;
            }

            var c = new Vector2(0.5f, 0.5f);
            if (Label != null)
            {
                var lrt = Label.rectTransform;
                lrt.anchorMin = c;
                lrt.anchorMax = c;
                lrt.pivot = c;
                lrt.anchoredPosition = new Vector2(textX, 0f);
                lrt.sizeDelta = new Vector2(textW + 6f, Mathf.Max(10f, Height - 6f));
            }
            if (hasIcon)
            {
                var irt = Icon.rectTransform;
                irt.anchorMin = c;
                irt.anchorMax = c;
                irt.pivot = c;
                irt.anchoredPosition = new Vector2(iconX, 0f);
                irt.sizeDelta = new Vector2(iconSize, iconSize);
            }
        }
    }
}
