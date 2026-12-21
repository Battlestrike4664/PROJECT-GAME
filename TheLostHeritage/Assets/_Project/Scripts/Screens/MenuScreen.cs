using UnityEngine;
using UnityEngine.UI;

namespace LostHeritage
{
    /// <summary>
    /// Main menu matching the Version 2 Design & UI Layout Document (design.pdf p. 1):
    /// Left-aligned editorial column (heritage crest, stacked Cinzel title, museum tagline,
    /// primary START & CONTINUE buttons, secondary How to Play / Settings / Credits row,
    /// bottom keyboard shortcuts bar) over the night Sarawak Heritage Museum backdrop,
    /// with a top-right audio mute button and parchment Settings / How to Play modals.
    /// </summary>
    public class MenuScreen : MonoBehaviour
    {
        RectTransform canvas;
        Vector4 safe;
        GameObject settingsWindow, howToPlayWindow;
        Text musicValue, sfxValue, settingsNote;
        Slider musicSlider, sfxSlider;
        Button continueButton, muteButton;

        public void Build()
        {
            safe = UIKit.SafeInsets();
            canvas = UIKit.NewCanvas(transform, "Menu Canvas", 10);

            // Full-bleed night museum backdrop with left-to-right dark gradient so text pops while museum glows on right
            var bgSprite = Art.Load("Art/Backgrounds/bg_menu");
            var bg = UIKit.NewImage(canvas, "Background", bgSprite != null ? bgSprite : Art.Backdrop(Art.Hex("301D13"), UIKit.BG), Color.white);
            UIKit.Stretch(bg.rectTransform);
            if (bgSprite != null) UIKit.Cover(bg, bgSprite);

            var hfade = UIKit.NewImage(canvas, "Left Fade", Art.HFade(Art.WithAlpha(UIKit.BG, 0.90f)), Color.white);
            UIKit.Anchors(hfade.rectTransform, Vector2.zero, new Vector2(0.60f, 1f), Vector2.zero, Vector2.zero);

            var bottomFade = UIKit.NewImage(canvas, "Bottom Fade", Art.Fade(Art.WithAlpha(UIKit.BG, 0.72f)), Color.white);
            UIKit.Anchors(bottomFade.rectTransform, Vector2.zero, new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, 170f));

            // Top-right mute button
            muteButton = UIKit.IconButton(canvas, Sound.I.Muted ? "speaker_off" : "speaker", UIKit.Style.Pill, ToggleMute, 66f, "M");
            UIKit.Anchor((RectTransform)muteButton.transform, Vector2.one, Vector2.one, new Vector2(-(46f + safe.z), -(40f + safe.w)));

            // Left editorial column
            float left = 84f + safe.x;
            float top = safe.w;

            var crest = Art.Load("Art/UI/crest");
            if (crest != null)
            {
                var crestImg = UIKit.NewImage(canvas, "Heritage Crest", crest, Color.white);
                crestImg.preserveAspect = true;
                UIKit.Place(crestImg.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(left, -(158f + top)), new Vector2(240f, 106f));
            }

            var title = UIKit.NewText(canvas, "Title", "THE LOST\nHERITAGE", UIKit.FontTitle, 96, UIKit.Cream, TextAnchor.UpperLeft);
            title.lineSpacing = 0.95f;
            UIKit.Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(left - 2f, -(278f + top)), new Vector2(820f, 256f));
            UIKit.AddShadow(title, 0.85f);

            var tag = UIKit.NewText(canvas, "Subtitle", Content.MenuTagline, UIKit.FontBody, 27, UIKit.Soft, TextAnchor.UpperLeft);
            tag.lineSpacing = 1.32f;
            UIKit.Place(tag.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(left, -(552f + top)), new Vector2(670f, 134f));
            UIKit.AddShadow(tag, 0.72f);

            // Primary CTA row: START (Gold) + CONTINUE (Dark bordered)
            float row1Y = -(706f + top);
            var startBtn = UIKit.NewButton(canvas, "START", UIKit.Style.Primary, Game.I.ShowIntro, 26, 226f, 76f, 226f, "play");
            UIKit.Anchor((RectTransform)startBtn.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(left, row1Y));

            continueButton = UIKit.NewButton(canvas, "CONTINUE", UIKit.Style.Secondary, Game.I.Continue, 26, 256f, 76f, 256f, "refresh");
            UIKit.Anchor((RectTransform)continueButton.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(left + 246f, row1Y));
            UIKit.SetEnabled(continueButton, Game.I.HasSave);

            // Secondary row: How to Play, Settings, Credits
            float row2Y = -(808f + top);
            float sx = left;
            sx = AddSecondaryButton("How to Play", "help", OpenHowToPlay, sx, row2Y);
            sx = AddSecondaryButton("Settings", "gear", OpenSettings, sx, row2Y);
            AddSecondaryButton("Credits", "book", Game.I.ShowCredits, sx, row2Y);

            // Bottom-left keyboard shortcuts bar
            var controls = UIKit.NewText(canvas, "Controls Hint", Content.ControlsBar, UIKit.FontBody, 21, Art.WithAlpha(UIKit.Soft, 0.78f), TextAnchor.MiddleLeft);
            UIKit.Place(controls.rectTransform, Vector2.zero, Vector2.zero, new Vector2(left, 42f + safe.y), new Vector2(1180f, 36f));
            UIKit.AddShadow(controls, 0.65f);

            // Optional Best Score pill (bottom-right)
            if (Game.I.BestScore > 0)
            {
                var bestPill = UIKit.Panel(canvas, "Best Score Pill", UIKit.WoodGlass, UIKit.GoldEdge, 10, 2, false);
                var bestLabel = UIKit.IconLabel(bestPill.transform, "Best Score", "BEST SCORE  " + Game.I.BestScore, UIKit.FontMono, 22, UIKit.GoldLight, "trophy", 48f);
                UIKit.Anchor((RectTransform)bestLabel.transform, UIKit.Center, UIKit.Center, Vector2.zero);
                float w = ((RectTransform)bestLabel.transform).sizeDelta.x + 36f;
                UIKit.Place(bestPill.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-(46f + safe.z), 36f + safe.y), new Vector2(w, 50f));
            }

            BuildSettings();
            BuildHowToPlay();
        }

        float AddSecondaryButton(string label, string icon, System.Action onClick, float x, float y)
        {
            var b = UIKit.NewButton(canvas, label, UIKit.Style.Pill, onClick, 22, 152f, 58f, 0f, icon);
            var rt = (RectTransform)b.transform;
            UIKit.Anchor(rt, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x, y));
            return x + rt.sizeDelta.x + 16f;
        }

        void ToggleMute()
        {
            Sound.I.ToggleMute();
            UIKit.SetButtonIcon(muteButton, Sound.I.Muted ? "speaker_off" : "speaker");
        }

        void BuildSettings()
        {
            var w = UIKit.NewWindow(canvas, "Settings", "SETTINGS", new Vector2(980f, 590f), "gear");
            UIKit.HeaderButton(w, "close", UIKit.Style.Close, CloseSettings, 52f, "X");
            settingsWindow = w.Root.gameObject;

            musicSlider = BuildVolumeRow(w.Body, "Music Volume", -16f, Sound.I.MusicVolume, v =>
            {
                Sound.I.SetMusicVolume(v);
                RefreshSettings();
            }, out musicValue);

            sfxSlider = BuildVolumeRow(w.Body, "Sound Effects", -114f, Sound.I.SfxVolume, v =>
            {
                Sound.I.SetSfxVolume(v);
                RefreshSettings();
            }, out sfxValue);

            var divider = UIKit.Line(w.Body, UIKit.CreamEdge);
            UIKit.Anchors(divider.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(0f, -214f), new Vector2(0f, -212f));

            var saveHeading = UIKit.NewText(w.Body, "Progress Label", "Saved Progress", UIKit.FontBold, 26, UIKit.Ink);
            UIKit.Place(saveHeading.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -242f), new Vector2(500f, 40f));

            var restart = UIKit.NewButton(w.Body, "RESTART GAME (CLEAR SAVE)", UIKit.Style.Danger, RestartGame, 23, 440f, 66f, 0f, "refresh");
            UIKit.Anchor((RectTransform)restart.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -296f));

            settingsNote = UIKit.NewText(w.Body, "Note", "", UIKit.FontBody, 22, UIKit.InkSoft);
            UIKit.Place(settingsNote.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -382f), new Vector2(880f, 44f));

            RefreshSettings();
            settingsWindow.SetActive(false);
        }

        Slider BuildVolumeRow(RectTransform body, string label, float y, float initial, System.Action<float> onChange, out Text valueText)
        {
            var row = UIKit.Panel(body, label + " Row", UIKit.Paper, UIKit.CreamEdge, 12, 2, false);
            UIKit.Anchors(row.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(0f, y - 78f), new Vector2(0f, y));

            var lbl = UIKit.NewText(row.transform, "Label", label, UIKit.FontBold, 26, UIKit.Ink);
            UIKit.Place(lbl.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(24f, 0f), new Vector2(260f, 52f));

            var slider = UIKit.NewSlider(row.transform, label + " Slider", initial, onChange, new Vector2(460f, 48f));
            UIKit.Anchor((RectTransform)slider.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(296f, 0f));

            valueText = UIKit.NewText(row.transform, "Value", "", UIKit.FontMono, 26, UIKit.PuaRed, TextAnchor.MiddleRight);
            UIKit.Place(valueText.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-24f, 0f), new Vector2(110f, 52f));
            return slider;
        }

        void RefreshSettings()
        {
            if (musicValue != null) musicValue.text = Mathf.RoundToInt(Sound.I.MusicVolume * 100f) + "%";
            if (sfxValue != null) sfxValue.text = Mathf.RoundToInt(Sound.I.SfxVolume * 100f) + "%";
            if (musicSlider != null) musicSlider.SetValueWithoutNotify(Sound.I.MusicVolume);
            if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(Sound.I.SfxVolume);
        }

        void BuildHowToPlay()
        {
            var w = UIKit.NewWindow(canvas, "How to Play", "HOW TO PLAY", new Vector2(1240f, 760f), "help");
            UIKit.HeaderButton(w, "close", UIKit.Style.Close, CloseHowToPlay, 52f, "X");
            howToPlayWindow = w.Root.gameObject;

            // Intro card
            var introCard = UIKit.Panel(w.Body, "Objective Card", UIKit.Paper, UIKit.ParchmentEdge, 12, 2, false);
            UIKit.Anchors(introCard.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(0f, -126f), Vector2.zero);
            var introText = UIKit.NewText(introCard.transform, "Objective",
                "<b>Objective:</b> Trapped inside the Sarawak Heritage Museum after closing time, restore the torn Museum Journal and register two authentic Iban artefacts — the Pua Kumbu textile and the Terabai shield — to awaken the Secret Exit.",
                UIKit.FontBody, 23, UIKit.Ink, TextAnchor.MiddleLeft);
            introText.lineSpacing = 1.22f;
            UIKit.Stretch(introText.rectTransform, 24f, 12f, 24f, 12f);

            // 4 concise numbered steps
            float y = -140f;
            for (int i = 0; i < Content.HowToPlaySteps.Length; i++)
            {
                var card = UIKit.Panel(w.Body, "Step " + (i + 1), UIKit.Paper, UIKit.CreamEdge, 12, 2, false);
                UIKit.Anchors(card.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(0f, y - 92f), new Vector2(0f, y));

                var numBadge = UIKit.Panel(card.transform, "Number", UIKit.Gold, UIKit.GoldEdge, 24, 2, false);
                UIKit.Place(numBadge.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(20f, 0f), new Vector2(52f, 52f));
                var numTxt = UIKit.NewText(numBadge.transform, "Num", (i + 1).ToString(), UIKit.FontTitle, 26, UIKit.Ink, TextAnchor.MiddleCenter);
                UIKit.Stretch(numTxt.rectTransform);

                var stepTxt = UIKit.NewText(card.transform, "Text", Content.HowToPlaySteps[i], UIKit.FontBody, 23, UIKit.Ink, TextAnchor.MiddleLeft);
                stepTxt.lineSpacing = 1.18f;
                UIKit.Stretch(stepTxt.rectTransform, 92f, 10f, 22f, 10f);

                y -= 106f;
            }

            // Scoring & controls footer pill
            var footer = UIKit.Panel(w.Body, "Footer", UIKit.HeaderCream, UIKit.CreamEdge, 10, 2, false);
            UIKit.Anchors(footer.rectTransform, Vector2.zero, new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, 54f));
            var footTxt = UIKit.NewText(footer.transform, "Formula",
                "<b>Scoring:</b> 500 base + 5/sec left + 200 clean run (0 mistakes)   ·   <b>Keys:</b> A/D Move · E Interact · J Journal · H Help · Esc Pause",
                UIKit.FontBody, 18, UIKit.InkSoft, TextAnchor.MiddleCenter);
            UIKit.Stretch(footTxt.rectTransform, 14f, 4f, 14f, 4f);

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
            UIKit.SetEnabled(continueButton, false);
            settingsNote.text = "Saved progress cleared. Tap START to begin a fresh museum run.";
        }

        void Update()
        {
            if (!Keys.BackDown) return;
            if (settingsWindow != null && settingsWindow.activeSelf) CloseSettings();
            else if (howToPlayWindow != null && howToPlayWindow.activeSelf) CloseHowToPlay();
            else if (Application.platform == RuntimePlatform.Android) Application.Quit();   // Android Back on the main menu leaves the app
        }
    }
}
