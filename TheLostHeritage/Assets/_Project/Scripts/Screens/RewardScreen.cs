using UnityEngine;
using UnityEngine.UI;

namespace LostHeritage
{
    /// <summary>
    /// Final reward (after the outro): "Heritage Keeper" with a Gold, Silver or Bronze medal,
    /// total score, play time, hints, best score ("New best score!"), the 3 level badges,
    /// and the Heritage Collection (Pua Kumbu and Terabai cards). Buttons: Credits, Play Again, Main Menu.
    /// Pictures: Art/UI/medal_gold, medal_silver, medal_bronze, reward_banner (all optional).
    /// </summary>
    public class RewardScreen : MonoBehaviour
    {
        public void Build()
        {
            var g = Game.I;
            bool newBest = g.RegisterFinalScore();
            string rank = g.Rank;
            Sound.I.Play("reward");

            var canvas = UIKit.NewCanvas(transform, "Reward Canvas", 10);
            var bgSprite = Art.Load("Art/Backgrounds/outro_3");
            var bg = UIKit.NewImage(canvas, "Background", bgSprite != null ? bgSprite : Art.Backdrop(Art.Hex("3b2a1c"), UIKit.BG), Color.white);
            UIKit.Stretch(bg.rectTransform);
            if (bgSprite != null) UIKit.Cover(bg, bgSprite);
            var shade = UIKit.NewImage(canvas, "Shade", null, new Color(0.07f, 0.04f, 0.02f, 0.66f));
            UIKit.Stretch(shade.rectTransform);

            // title
            var banner = Art.Load("Art/UI/reward_banner");
            if (banner != null)
            {
                var b = UIKit.NewImage(canvas, "Banner", banner, Color.white);
                b.preserveAspect = false;
                UIKit.Place(b.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -22f), new Vector2(980f, 142f));
            }
            var title = UIKit.NewText(canvas, "Title", "Heritage Keeper", UIKit.FontTitle, 60, UIKit.GoldLight, TextAnchor.MiddleCenter);
            UIKit.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -42f), new Vector2(1200f, 92f));
            UIKit.AddShadow(title);
            var sub = UIKit.NewText(canvas, "Subtitle", "You recognised the forgotten heritage and found the way out.", UIKit.FontBody, 29, UIKit.Cream, TextAnchor.MiddleCenter);
            UIKit.Place(sub.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -168f), new Vector2(1500f, 48f));

            // medal and rank (left)
            var medalSprite = Art.Load("Art/UI/medal_" + rank.ToLower());
            var medal = UIKit.NewImage(canvas, "Medal", medalSprite != null ? medalSprite : Art.StandInMedal(rank), Color.white);
            medal.preserveAspect = true;
            UIKit.Place(medal.rectTransform, UIKit.Center, UIKit.Center, new Vector2(-640f, 40f), new Vector2(320f, 380f));
            var rankText = UIKit.NewText(canvas, "Rank", rank + " Rank", UIKit.FontTitle, 46, UIKit.Cream, TextAnchor.MiddleCenter);
            UIKit.Place(rankText.rectTransform, UIKit.Center, UIKit.Center, new Vector2(-640f, -200f), new Vector2(500f, 70f));
            UIKit.AddShadow(rankText);

            // stats (right, top row)
            string[] labels = { "Total score", "Play time", "Hints used", "Best score" };
            string[] values = { g.Score.ToString(), LevelScreen.FormatTime(g.TotalTime), g.TotalHints.ToString(), g.BestScore.ToString() };
            for (int i = 0; i < 4; i++)
            {
                var box = UIKit.Panel(canvas, labels[i], UIKit.PillFill, UIKit.Edge, 14, 2, false);
                UIKit.Place(box.rectTransform, UIKit.Center, UIKit.Center, new Vector2(-180f + i * 310f, 200f), new Vector2(290f, 150f));
                var value = UIKit.NewText(box.transform, "Value", values[i], UIKit.FontTitle, 50, UIKit.GoldLight, TextAnchor.MiddleCenter);
                UIKit.Anchors(value.rectTransform, new Vector2(0f, 0.4f), Vector2.one, Vector2.zero, new Vector2(0f, -8f));
                var label = UIKit.NewText(box.transform, "Label", labels[i], UIKit.FontBody, 24, UIKit.Soft, TextAnchor.MiddleCenter);
                UIKit.Anchors(label.rectTransform, Vector2.zero, new Vector2(1f, 0.4f), new Vector2(0f, 10f), Vector2.zero);
            }
            if (newBest)
            {
                var best = UIKit.NewText(canvas, "New Best", "New best score!", UIKit.FontBold, 30, UIKit.Gold, TextAnchor.MiddleCenter);
                UIKit.Place(best.rectTransform, UIKit.Center, UIKit.Center, new Vector2(750f, 100f), new Vector2(400f, 44f));
                UIKit.AddShadow(best);
            }

            // badges (right, middle row)
            var badgeTitle = UIKit.NewText(canvas, "Badges Title", "Badges", UIKit.FontBold, 28, UIKit.Cream);
            UIKit.Place(badgeTitle.rectTransform, UIKit.Center, new Vector2(0f, 0.5f), new Vector2(-325f, 95f), new Vector2(400f, 40f));
            for (int i = 0; i < 3; i++)
            {
                string badge = g.Badges != null && i < g.Badges.Length ? g.Badges[i] : "";
                bool gold = !string.IsNullOrEmpty(badge) && badge.StartsWith("Gold");
                var chip = UIKit.Panel(canvas, "Badge " + (i + 1), Art.Hex("2e2112"), gold ? UIKit.Gold : Art.Hex("c9cdd3"), 12, 3, false);
                UIKit.Place(chip.rectTransform, UIKit.Center, UIKit.Center, new Vector2(-115f + i * 400f, 40f), new Vector2(380f, 70f));
                var t = UIKit.NewText(chip.transform, "Text", string.IsNullOrEmpty(badge) ? "Not earned" : badge, UIKit.FontBold, 24, UIKit.Cream, TextAnchor.MiddleCenter);
                UIKit.Stretch(t.rectTransform, 12f, 0f, 12f, 0f);
            }

            // Heritage Collection (right, bottom row)
            var collectionTitle = UIKit.NewText(canvas, "Collection Title", "Heritage Collection", UIKit.FontBold, 28, UIKit.Cream);
            UIKit.Place(collectionTitle.rectTransform, UIKit.Center, new Vector2(0f, 0.5f), new Vector2(-325f, -45f), new Vector2(500f, 40f));
            var terabaiPicture = Art.Load("Art/Puzzles/terabai_card");
            if (terabaiPicture == null) terabaiPicture = Art.StandInTerabai();
            CollectionCard(canvas, Content.Levels[1], Art.MotifSprite(), -15f);
            CollectionCard(canvas, Content.Levels[2], terabaiPicture, 585f);

            // buttons
            var credits = UIKit.NewButton(canvas, "Credits", UIKit.Style.Secondary, Game.I.ShowCredits, 28, 300f, 84f);
            UIKit.Anchor((RectTransform)credits.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-380f, 40f));
            var again = UIKit.NewButton(canvas, "Play Again", UIKit.Style.Primary, Game.I.ShowIntro, 28, 320f, 84f);
            UIKit.Anchor((RectTransform)again.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 40f));
            var menu = UIKit.NewButton(canvas, "Main Menu", UIKit.Style.Secondary, Game.I.ShowMenu, 28, 300f, 84f);
            UIKit.Anchor((RectTransform)menu.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(380f, 40f));
        }

        void CollectionCard(Transform canvas, Content.Level level, Sprite picture, float x)
        {
            var card = UIKit.Panel(canvas, level.artefact + " Card", UIKit.Parchment, UIKit.ParchmentEdge, 14, 3, false);
            UIKit.Place(card.rectTransform, UIKit.Center, UIKit.Center, new Vector2(x, -200f), new Vector2(580f, 230f));
            var img = UIKit.NewImage(card.transform, "Picture", picture, Color.white);
            img.preserveAspect = true;
            UIKit.Place(img.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(18f, 0f), new Vector2(180f, 190f));
            var nameText = UIKit.NewText(card.transform, "Name", level.artefact, UIKit.FontTitle, 32, UIKit.Brown);
            UIKit.Anchors(nameText.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(214f, -64f), new Vector2(-18f, -14f));
            var fact = UIKit.NewText(card.transform, "Fact", level.fact, UIKit.FontBody, 21, UIKit.Brown, TextAnchor.UpperLeft);
            UIKit.Anchors(fact.rectTransform, Vector2.zero, Vector2.one, new Vector2(214f, 14f), new Vector2(-18f, -70f));
        }
    }
}
