using UnityEngine;
using UnityEngine.UI;

namespace LostHeritage
{
    /// <summary>
    /// Main menu (storyboard panel 01): Start, Continue, Settings, How to Play, Credits.
    /// Start plays the intro; Continue loads the saved game; Settings has music and sound volume
    /// and Restart Game (clears the saved progress).
    /// </summary>
    public class MenuScreen : MonoBehaviour
    {
        RectTransform canvas;
        GameObject settingsWindow, howToPlayWindow;
        Text musicValue, sfxValue, settingsNote;
        Button continueButton;

        public void Build()
        {
            canvas = UIKit.NewCanvas(transform, "Menu Canvas", 10);

            var bgSprite = Art.Load("Art/Backgrounds/bg_menu");
            var bg = UIKit.NewImage(canvas, "Background", bgSprite != null ? bgSprite : Art.Backdrop(Art.Hex("4a2f1c"), UIKit.BG), Color.white);
            UIKit.Stretch(bg.rectTransform);
            if (bgSprite != null) UIKit.Cover(bg, bgSprite);
            var shade = UIKit.NewImage(canvas, "Shade", null, new Color(0.1f, 0.06f, 0.04f, bgSprite != null ? 0.35f : 0f));
            UIKit.Stretch(shade.rectTransform);

            var glow = UIKit.NewImage(canvas, "Glow", Art.SoftCircle(), new Color(1f, 0.78f, 0.4f, 0.35f));
            UIKit.Place(glow.rectTransform, new Vector2(0.5f, 1f), UIKit.Center, new Vector2(0f, -230f), new Vector2(1400f, 700f));

            var logo = Art.Load("Art/UI/logo_wide");
            if (logo != null)
            {
                var img = UIKit.NewImage(canvas, "Logo", logo, Color.white);
                img.preserveAspect = true;
                UIKit.Place(img.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(1100f, 370f));
            }
            else
            {
                var t = UIKit.NewText(canvas, "Title", Content.GameTitle, UIKit.FontTitle, 110, UIKit.GoldLight, TextAnchor.MiddleCenter);
                UIKit.Place(t.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -110f), new Vector2(1600f, 160f));
                UIKit.AddShadow(t);
                var tag = UIKit.NewText(canvas, "Tagline", Content.Tagline, UIKit.FontBody, 34, UIKit.Cream, TextAnchor.MiddleCenter);
                UIKit.Place(tag.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -280f), new Vector2(1400f, 60f));
            }

            float y = -440f;
            AddMenuButton("Start", UIKit.Style.Primary, Game.I.ShowIntro, ref y);
            continueButton = AddMenuButton("Continue", UIKit.Style.Secondary, Game.I.Continue, ref y);
            continueButton.interactable = Game.I.HasSave;
            AddMenuButton("Settings", UIKit.Style.Secondary, OpenSettings, ref y);
            AddMenuButton("How to Play", UIKit.Style.Secondary, OpenHowToPlay, ref y);
            AddMenuButton("Credits", UIKit.Style.Secondary, Game.I.ShowCredits, ref y);

            if (Game.I.BestScore > 0)
            {
                var best = UIKit.NewText(canvas, "Best Score", "Best score: " + Game.I.BestScore, UIKit.FontMono, 24, UIKit.GoldLight, TextAnchor.MiddleCenter);
                UIKit.Place(best.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(800f, 40f));
                UIKit.AddShadow(best);
            }

            BuildSettings();
            BuildHowToPlay();
        }

        Button AddMenuButton(string label, UIKit.Style style, System.Action onClick, ref float y)
        {
            var b = UIKit.NewButton(canvas, label, style, onClick, 30, 460f, 76f);
            UIKit.Anchor((RectTransform)b.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, y));
            y -= 92f;
            return b;
        }

        void BuildSettings()
        {
            RectTransform body;
            Text titleText;
            settingsWindow = UIKit.Modal(canvas, "Settings", "Settings", new Vector2(1000f, 640f), CloseSettings, out body, out titleText).gameObject;
            musicValue = Stepper(body, "Music volume", 0f, () => Sound.I.SetMusicVolume(Sound.I.MusicVolume - 0.2f), () => Sound.I.SetMusicVolume(Sound.I.MusicVolume + 0.2f));
            sfxValue = Stepper(body, "Sound effects volume", -110f, () => Sound.I.SetSfxVolume(Sound.I.SfxVolume - 0.2f), () => Sound.I.SetSfxVolume(Sound.I.SfxVolume + 0.2f));
            var restart = UIKit.NewButton(body, "Restart Game (clear saved progress)", UIKit.Style.Secondary, RestartGame, 26, 0f, 76f);
            UIKit.Anchor((RectTransform)restart.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -250f));
            settingsNote = UIKit.NewText(body, "Note", "", UIKit.FontBody, 24, UIKit.Brown);
            UIKit.Place(settingsNote.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -350f), new Vector2(880f, 50f));
            RefreshSettings();
            settingsWindow.SetActive(false);
        }

        Text Stepper(RectTransform body, string label, float y, System.Action down, System.Action up)
        {
            var labelText = UIKit.NewText(body, label, label, UIKit.FontBold, 30, UIKit.Brown);
            UIKit.Place(labelText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, y), new Vector2(420f, 80f));
            var minus = UIKit.NewButton(body, "−", UIKit.Style.Secondary, () => { down(); RefreshSettings(); }, 34, 90f, 72f);
            UIKit.Anchor((RectTransform)minus.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(440f, y - 4f));
            var value = UIKit.NewText(body, label + " Value", "", UIKit.FontMono, 30, UIKit.Brown, TextAnchor.MiddleCenter);
            UIKit.Place(value.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(540f, y), new Vector2(160f, 80f));
            var plus = UIKit.NewButton(body, "+", UIKit.Style.Secondary, () => { up(); RefreshSettings(); }, 34, 90f, 72f);
            UIKit.Anchor((RectTransform)plus.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(710f, y - 4f));
            return value;
        }

        void RefreshSettings()
        {
            musicValue.text = Mathf.RoundToInt(Sound.I.MusicVolume * 100f) + "%";
            sfxValue.text = Mathf.RoundToInt(Sound.I.SfxVolume * 100f) + "%";
        }

        void BuildHowToPlay()
        {
            RectTransform body;
            Text titleText;
            howToPlayWindow = UIKit.Modal(canvas, "How to Play", "How to Play", new Vector2(1340f, 760f), CloseHowToPlay, out body, out titleText).gameObject;
            var text = UIKit.BodyText(body, 27);
            text.text = Content.HowToPlay;
            text.lineSpacing = 1.14f;
            howToPlayWindow.SetActive(false);
        }

        void OpenSettings()
        {
            settingsNote.text = "";
            RefreshSettings();
            settingsWindow.SetActive(true);
        }

        void CloseSettings()
        {
            settingsWindow.SetActive(false);
        }

        void OpenHowToPlay()
        {
            howToPlayWindow.SetActive(true);
        }

        void CloseHowToPlay()
        {
            howToPlayWindow.SetActive(false);
        }

        void RestartGame()
        {
            Game.I.DeleteSave();
            continueButton.interactable = false;
            settingsNote.text = "Saved progress cleared. Start begins a new game.";
        }

        void Update()
        {
            if (!Keys.BackDown) return;
            if (settingsWindow != null && settingsWindow.activeSelf) CloseSettings();
            else if (howToPlayWindow != null && howToPlayWindow.activeSelf) CloseHowToPlay();
        }
    }
}
