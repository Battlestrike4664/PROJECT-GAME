using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace LostHeritage
{
    /// <summary>
    /// Secret Exit Chamber matching design.pdf p. 7 ("The Heritage Remembered"):
    /// Centered dark Belian ritual frame with twin framed emblem pedestals (Pua Kumbu Textile left,
    /// Terabai Shield right) flanking the stone passage doorway. Emblems awaken at 0.6s and 1.55s,
    /// then the carved stone door rises at 2.55s revealing warm Sarawak rainforest sunrise light.
    /// </summary>
    public class EndingScreen : MonoBehaviour
    {
        static readonly Color Dim = new Color(0.32f, 0.30f, 0.28f, 1f);

        Image puaEmblem, terabaiEmblem;
        Text puaStatus, terabaiStatus, passageBadgeText;
        GameObject passageBadge;
        RectTransform door;
        Text caption;
        Button stepOutside;
        bool ready;

        public void Build()
        {
            var canvas = UIKit.NewCanvas(transform, "Ending Canvas", 10);

            var bgSprite = Art.Load("Art/Backgrounds/bg_exit");
            if (bgSprite == null) bgSprite = Art.Load("Art/Backgrounds/bg_menu");
            var bg = UIKit.NewImage(canvas, "Background", bgSprite != null ? bgSprite : Art.Backdrop(Art.Hex("23160F"), UIKit.BG), Color.white);
            UIKit.Stretch(bg.rectTransform);
            if (bgSprite != null) UIKit.Cover(bg, bgSprite);

            var shade = UIKit.NewImage(canvas, "Shade", null, new Color(0.07f, 0.04f, 0.025f, 0.80f));
            UIKit.Stretch(shade.rectTransform);

            // Centered headers
            var subTag = UIKit.NewText(canvas, "Sub Tag", "SECRET EXIT CHAMBER", UIKit.FontBold, 20, UIKit.Gold, TextAnchor.MiddleCenter);
            UIKit.Place(subTag.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -86f), new Vector2(800f, 32f));

            var title = UIKit.NewText(canvas, "Title", "THE HERITAGE REMEMBERED", UIKit.FontTitle, 56, UIKit.Cream, TextAnchor.MiddleCenter);
            UIKit.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -124f), new Vector2(1400f, 74f));
            UIKit.AddShadow(title, 0.85f);

            // Main Belian chamber showcase frame
            var chamber = UIKit.Panel(canvas, "Chamber Frame", UIKit.WoodPanel, UIKit.GoldEdge, 18, 3, false);
            UIKit.Place(chamber.rectTransform, UIKit.Center, UIKit.Center, new Vector2(0f, -44f), new Vector2(1240f, 590f));

            // Left pedestal: Emblem 1 (Pua Kumbu Textile)
            puaEmblem = BuildPedestal(chamber.transform, "Pua Pedestal", "EMBLEM 1", "PUA KUMBU TEXTILE", "Art/UI/emblem_pua", false, -384f, out puaStatus);

            // Right pedestal: Emblem 2 (Terabai Shield)
            terabaiEmblem = BuildPedestal(chamber.transform, "Terabai Pedestal", "EMBLEM 2", "TERABAI SHIELD", "Art/UI/emblem_terabai", true, 384f, out terabaiStatus);

            // Center stone passage doorway with sunrise rainforest gradient behind
            var doorFrame = UIKit.Panel(chamber.transform, "Door Frame", UIKit.WoodDeep, UIKit.Gold, 18, 3, false);
            UIKit.Place(doorFrame.rectTransform, UIKit.Center, UIKit.Center, new Vector2(0f, 76f), new Vector2(332f, 326f));

            var doorway = UIKit.Node(doorFrame.transform, "Doorway");
            UIKit.Stretch(doorway, 6f, 6f, 6f, 6f);
            doorway.gameObject.AddComponent<RectMask2D>();

            var sunrise = UIKit.NewImage(doorway, "Passage Light", Art.Backdrop(Art.Hex("214E37"), Art.Hex("E8D790")), Color.white);
            UIKit.Stretch(sunrise.rectTransform);

            var openTag = UIKit.Panel(doorway, "Passage Open Pill", UIKit.WoodGlass, UIKit.GoldEdge, 8, 2, false);
            passageBadge = openTag.gameObject;
            UIKit.Place(openTag.rectTransform, UIKit.Center, UIKit.Center, new Vector2(0f, 4f), new Vector2(216f, 44f));
            passageBadgeText = UIKit.NewText(openTag.transform, "Label", "PASSAGE OPEN", UIKit.FontTitle, 20, UIKit.GoldLight, TextAnchor.MiddleCenter);
            UIKit.Stretch(passageBadgeText.rectTransform);
            passageBadge.SetActive(false);

            var doorSprite = Art.Load("Art/UI/passage_door");
            var doorImage = UIKit.NewImage(doorway, "Door", doorSprite != null ? doorSprite : Art.StandInDoor(), Color.white);
            door = doorImage.rectTransform;
            UIKit.Stretch(door);

            // Narrative caption inside chamber frame
            caption = UIKit.NewText(chamber.transform, "Caption", "Both artefacts are registered. The museum emblems are awakening...", UIKit.FontBody, 25, UIKit.Soft, TextAnchor.MiddleCenter);
            UIKit.Place(caption.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 128f), new Vector2(1140f, 52f));

            // Gold CTA button
            stepOutside = UIKit.NewButton(chamber.transform, "STEP THROUGH PASSAGE", UIKit.Style.Primary, Continue, 24, 420f, 76f, 0f, "arrow_right", true);
            UIKit.Anchor((RectTransform)stepOutside.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 36f));
            stepOutside.gameObject.SetActive(false);

            StartCoroutine(Sequence());
        }

        Image BuildPedestal(Transform parent, string name, string tag, string title, string spritePath, bool shield, float x, out Text statusText)
        {
            var box = UIKit.Panel(parent, name, UIKit.WoodDeep, UIKit.GoldEdge, 14, 2, false);
            UIKit.Place(box.rectTransform, UIKit.Center, UIKit.Center, new Vector2(x, 76f), new Vector2(360f, 310f));

            var s = Art.Load(spritePath);
            var img = UIKit.NewImage(box.transform, "Emblem", s != null ? s : Art.StandInEmblem(shield), Dim);
            img.preserveAspect = true;
            UIKit.Place(img.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(150f, 150f));

            var tagT = UIKit.NewText(box.transform, "Tag", tag, UIKit.FontBold, 16, UIKit.Gold, TextAnchor.MiddleCenter);
            UIKit.Place(tagT.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 88f), new Vector2(320f, 26f));

            var titleT = UIKit.NewText(box.transform, "Name", title, UIKit.FontTitle, 23, UIKit.Cream, TextAnchor.MiddleCenter);
            UIKit.Place(titleT.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 48f), new Vector2(336f, 36f));

            statusText = UIKit.NewText(box.transform, "Status", "DORMANT", UIKit.FontMono, 17, UIKit.InkSoft, TextAnchor.MiddleCenter);
            UIKit.Place(statusText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(300f, 26f));
            return img;
        }

        IEnumerator Sequence()
        {
            yield return new WaitForSeconds(0.6f);
            yield return StartCoroutine(Awaken(puaEmblem, puaStatus));
            yield return new WaitForSeconds(0.5f);
            yield return StartCoroutine(Awaken(terabaiEmblem, terabaiStatus));
            yield return new WaitForSeconds(0.55f);
            Sound.I.Play("door");
            float height = 330f;
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / 2.0f;
                door.anchoredPosition = new Vector2(0f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t)) * height);
                yield return null;
            }
            if (passageBadge != null) passageBadge.SetActive(true);
            caption.text = "The stone passage door rises, revealing warm sunrise light over the Sarawak rainforest.";
            stepOutside.gameObject.SetActive(true);
            ready = true;
        }

        IEnumerator Awaken(Image emblem, Text status)
        {
            Sound.I.Play("success");
            var rt = emblem.rectTransform;
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / 0.45f;
                float k = Mathf.Clamp01(t);
                emblem.color = Color.Lerp(Dim, Color.white, k);
                float s = 1f + Mathf.Sin(k * Mathf.PI) * 0.10f;
                rt.localScale = new Vector3(s, s, 1f);
                yield return null;
            }
            rt.localScale = Vector3.one;
            if (status != null)
            {
                status.text = "LIT";
                status.color = UIKit.Gold;
            }
        }

        /// <summary>Helper for screenshot capture to jump straight to the awakened, open-passage state.</summary>
        public void ForceOpenState()
        {
            StopAllCoroutines();
            if (puaEmblem != null) puaEmblem.color = Color.white;
            if (terabaiEmblem != null) terabaiEmblem.color = Color.white;
            if (puaStatus != null) { puaStatus.text = "LIT"; puaStatus.color = UIKit.Gold; }
            if (terabaiStatus != null) { terabaiStatus.text = "LIT"; terabaiStatus.color = UIKit.Gold; }
            if (door != null) door.anchoredPosition = new Vector2(0f, 340f);
            if (passageBadge != null) passageBadge.SetActive(true);
            if (caption != null) caption.text = "The stone passage door rises, revealing warm sunrise light over the Sarawak rainforest.";
            if (stepOutside != null) stepOutside.gameObject.SetActive(true);
            ready = true;
        }

        void Continue()
        {
            Game.I.ShowOutro();
        }

        void Update()
        {
            if (ready && Keys.NextDown) Continue();
        }
    }
}
