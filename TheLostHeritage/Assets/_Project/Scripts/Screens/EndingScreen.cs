using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace LostHeritage
{
    /// <summary>
    /// The Secret Exit Chamber (storyboard panels 10-11): the Pua Kumbu emblem lights up, then the Terabai emblem,
    /// then the stone passage door slides up. "Step Outside" opens the outro.
    /// Pictures: Resources/Art/Backgrounds/bg_exit, Art/UI/emblem_pua, emblem_terabai, passage_door.
    /// </summary>
    public class EndingScreen : MonoBehaviour
    {
        static readonly Color Dim = new Color(0.35f, 0.35f, 0.35f, 1f);

        Image puaEmblem, terabaiEmblem;
        RectTransform door;
        Text caption;
        Button stepOutside;
        bool ready;

        public void Build()
        {
            var canvas = UIKit.NewCanvas(transform, "Ending Canvas", 10);

            var bgSprite = Art.Load("Art/Backgrounds/bg_exit");
            var bg = UIKit.NewImage(canvas, "Background", bgSprite != null ? bgSprite : Art.Backdrop(Art.Hex("2a211b"), Art.Hex("4a3b2e")), Color.white);
            UIKit.Stretch(bg.rectTransform);
            if (bgSprite != null) UIKit.Cover(bg, bgSprite);

            var title = UIKit.NewText(canvas, "Title", "The Secret Exit Chamber", UIKit.FontTitle, 56, UIKit.Cream, TextAnchor.MiddleCenter);
            UIKit.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(1400f, 80f));
            UIKit.AddShadow(title);

            // the doorway clips the door as it slides up, showing the light behind it
            var doorway = UIKit.Node(canvas, "Doorway");
            UIKit.Place(doorway, UIKit.Center, UIKit.Center, new Vector2(0f, -10f), new Vector2(500f, 680f));
            doorway.gameObject.AddComponent<RectMask2D>();
            var glow = UIKit.NewImage(doorway, "Passage Light", Art.Backdrop(Art.Hex("fff1c8"), Art.Hex("f2a92e")), Color.white);
            UIKit.Stretch(glow.rectTransform);
            var doorSprite = Art.Load("Art/UI/passage_door");
            var doorImage = UIKit.NewImage(doorway, "Door", doorSprite != null ? doorSprite : Art.StandInDoor(), Color.white);
            door = doorImage.rectTransform;
            UIKit.Stretch(door);

            puaEmblem = Emblem(canvas, "Pua Kumbu Emblem", "Art/UI/emblem_pua", false, -560f);
            terabaiEmblem = Emblem(canvas, "Terabai Emblem", "Art/UI/emblem_terabai", true, 560f);

            caption = UIKit.NewText(canvas, "Caption", "Both artefacts are registered. The emblems are waking up...", UIKit.FontBody, 32, UIKit.Cream, TextAnchor.MiddleCenter);
            UIKit.Place(caption.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 150f), new Vector2(1500f, 60f));
            UIKit.AddShadow(caption);

            stepOutside = UIKit.NewButton(canvas, "Step Outside  →", UIKit.Style.Primary, Continue, 30, 360f, 88f);
            UIKit.Anchor((RectTransform)stepOutside.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 40f));
            stepOutside.gameObject.SetActive(false);

            StartCoroutine(Sequence());
        }

        Image Emblem(Transform canvas, string label, string path, bool shield, float x)
        {
            var s = Art.Load(path);
            var img = UIKit.NewImage(canvas, label, s != null ? s : Art.StandInEmblem(shield), Dim);
            img.preserveAspect = true;
            UIKit.Place(img.rectTransform, UIKit.Center, UIKit.Center, new Vector2(x, 60f), new Vector2(280f, 280f));
            return img;
        }

        IEnumerator Sequence()
        {
            yield return new WaitForSeconds(0.8f);
            yield return StartCoroutine(Awaken(puaEmblem));
            yield return new WaitForSeconds(0.5f);
            yield return StartCoroutine(Awaken(terabaiEmblem));
            yield return new WaitForSeconds(0.6f);
            Sound.I.Play("door");
            float height = 680f;
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / 2.2f;
                door.anchoredPosition = new Vector2(0f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t)) * height);
                yield return null;
            }
            caption.text = "The passage is open. Fresh rainforest air drifts in.";
            stepOutside.gameObject.SetActive(true);
            ready = true;
        }

        IEnumerator Awaken(Image emblem)
        {
            Sound.I.Play("success");
            var rt = emblem.rectTransform;
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / 0.45f;
                float k = Mathf.Clamp01(t);
                emblem.color = Color.Lerp(Dim, Color.white, k);
                float s = 1f + Mathf.Sin(k * Mathf.PI) * 0.12f;
                rt.localScale = new Vector3(s, s, 1f);
                yield return null;
            }
            rt.localScale = Vector3.one;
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
