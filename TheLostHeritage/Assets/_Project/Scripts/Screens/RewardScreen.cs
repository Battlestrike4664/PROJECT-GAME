using UnityEngine;
using UnityEngine.UI;

namespace LostHeritage
{
    /// <summary>
    /// Final Reward screen matching design.pdf p. 7 ("Heritage Keeper"):
    /// - Top Pua Kumbu Red banner ("FINAL REWARD / HERITAGE KEEPER")
    /// - Dark Belian hero summary card: left Rank Medal + Rank label + Pua Red "New best score!" badge;
    ///   right 4 metric boxes (Total Score, Best Score, Total Play Time, Total Hints) + 3 LEVEL BADGES EARNED chips.
    /// - HERITAGE COLLECTION section with 2 side-by-side Parchment Cream artefact cards (Pua Kumbu & Terabai Shield).
    /// - Bottom centered row: CREDITS, Gold PLAY AGAIN, MAIN MENU.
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
            var bg = UIKit.NewImage(canvas, "Background", bgSprite != null ? bgSprite : Art.Backdrop(Art.Hex("23160F"), UIKit.BG), Color.white);
            UIKit.Stretch(bg.rectTransform);
            if (bgSprite != null) UIKit.Cover(bg, bgSprite);
            var shade = UIKit.NewImage(canvas, "Shade", null, new Color(0.06f, 0.035f, 0.02f, 0.85f));
            UIKit.Stretch(shade.rectTransform);

            // Centered layout container (1280px wide)
            var container = UIKit.Node(canvas, "Reward Container");
            UIKit.Place(container, UIKit.Center, UIKit.Center, Vector2.zero, new Vector2(1280f, 956f));

            // 1. Pua Kumbu Red Header Banner
            var banner = UIKit.Panel(container, "Header Banner", UIKit.PuaRed, UIKit.GoldEdge, 14, 2, false);
            UIKit.Place(banner.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 0f), new Vector2(1280f, 122f));

            var sub = UIKit.NewText(banner.transform, "Sub", "FINAL REWARD", UIKit.FontBold, 18, UIKit.GoldLight, TextAnchor.MiddleCenter);
            UIKit.Place(sub.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -12f), new Vector2(800f, 26f));

            var title = UIKit.NewText(banner.transform, "Title", "HERITAGE KEEPER", UIKit.FontTitle, 50, UIKit.Cream, TextAnchor.MiddleCenter);
            UIKit.Place(title.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(1000f, 70f));     // same centre, room for Cinzel caps

            // 2. Dark Belian Stats & Badges Hero Card
            var hero = UIKit.Panel(container, "Hero Card", UIKit.WoodPanel, UIKit.GoldEdge, 14, 2, false);
            UIKit.Place(hero.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -142f), new Vector2(1280f, 344f));

            // Left column: Rank Medal + Rank Title + New best score pill
            var medalSprite = Art.Load("Art/UI/medal_" + rank.ToLower());
            var medal = UIKit.NewImage(hero.transform, "Medal", medalSprite != null ? medalSprite : Art.StandInMedal(rank), Color.white);
            medal.preserveAspect = true;
            UIKit.Place(medal.rectTransform, new Vector2(0f, 1f), new Vector2(0.5f, 1f), new Vector2(146f, -24f), new Vector2(184f, 198f));

            var rankText = UIKit.NewText(hero.transform, "Rank", rank.ToUpperInvariant() + " RANK", UIKit.FontTitle, 27, UIKit.Gold, TextAnchor.MiddleCenter);
            UIKit.Place(rankText.rectTransform, new Vector2(0f, 0f), new Vector2(0.5f, 0f), new Vector2(146f, 72f), new Vector2(260f, 38f));

            if (newBest)
            {
                var bestPill = UIKit.Panel(hero.transform, "New Best Pill", UIKit.PuaRed, UIKit.GoldEdge, 10, 1, false);
                UIKit.Place(bestPill.rectTransform, new Vector2(0f, 0f), new Vector2(0.5f, 0f), new Vector2(146f, 22f), new Vector2(214f, 40f));
                var bestLbl = UIKit.IconLabel(bestPill.transform, "New Best", "New best score!", UIKit.FontBold, 18, UIKit.Cream, "trophy", 38f);
                UIKit.Anchor((RectTransform)bestLbl.transform, UIKit.Center, UIKit.Center, Vector2.zero);
            }

            // Right top: 4 stat boxes (Total Score, Best Score, Total Play Time, Total Hints)
            string[] statLabels = { "Total Score", "Best Score", "Total Play Time", "Total Hints" };
            string[] statValues = { g.Score.ToString(), g.BestScore.ToString(), LevelScreen.FormatTime(g.TotalTime), g.TotalHints.ToString() };
            float rightX = 286f;
            float statW = 228f;
            float statGap = 18f;
            for (int i = 0; i < 4; i++)
            {
                var box = UIKit.Panel(hero.transform, statLabels[i], UIKit.WoodDeep, Art.WithAlpha(UIKit.GoldEdge, 0.42f), 12, 2, false);
                UIKit.Place(box.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(rightX + i * (statW + statGap), -26f), new Vector2(statW, 122f));

                var lbl = UIKit.NewText(box.transform, "Label", statLabels[i], UIKit.FontBody, 18, UIKit.Soft, TextAnchor.MiddleCenter);
                UIKit.Anchors(lbl.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(8f, -44f), new Vector2(-8f, -14f));

                var val = UIKit.NewText(box.transform, "Value", statValues[i], UIKit.FontTitle, 38, i < 2 ? UIKit.GoldLight : UIKit.Cream, TextAnchor.MiddleCenter);
                UIKit.Anchors(val.rectTransform, Vector2.zero, new Vector2(1f, 0.64f), new Vector2(8f, 12f), new Vector2(-8f, -4f));
            }

            // Right bottom: LEVEL BADGES EARNED
            var badgeHdr = UIKit.NewText(hero.transform, "Badges Header", "LEVEL BADGES EARNED", UIKit.FontBold, 17, UIKit.Gold);
            UIKit.Place(badgeHdr.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(rightX, -172f), new Vector2(420f, 26f));

            float chipW = 310f;
            float chipGap = 18f;
            for (int i = 0; i < 3; i++)
            {
                string rawBadge = g.Badges != null && i < g.Badges.Length ? g.Badges[i] : "";
                bool gold = string.IsNullOrEmpty(rawBadge) || rawBadge.StartsWith("Gold");
                string badgeName = Content.Levels[i].badge.ToUpperInvariant();
                string tierText = string.IsNullOrEmpty(rawBadge) ? "Badge Earned" : (gold ? "Gold Badge" : "Silver Badge");

                var chip = UIKit.Panel(hero.transform, "Badge " + (i + 1), UIKit.WoodDeep, Art.WithAlpha(gold ? UIKit.Gold : Art.Hex("B8C0CC"), 0.72f), 12, 2, false);
                UIKit.Place(chip.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(rightX + i * (chipW + chipGap), -208f), new Vector2(chipW, 108f));

                var circle = UIKit.Panel(chip.transform, "Circle", gold ? UIKit.Gold : Art.Hex("B8C0CC"), gold ? UIKit.GoldLight : Art.Hex("E2E7EE"), 26, 2, false);
                UIKit.Place(circle.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(18f, 0f), new Vector2(52f, 52f));
                var mIcon = UIKit.NewIcon(circle.transform, "medal", UIKit.Ink, 28f);
                if (mIcon != null) UIKit.Anchor(mIcon.rectTransform, UIKit.Center, UIKit.Center, Vector2.zero);

                var bName = UIKit.NewText(chip.transform, "Name", badgeName, UIKit.FontTitle, 19, UIKit.Cream);
                UIKit.Place(bName.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(84f, -20f), new Vector2(214f, 34f));

                var bTier = UIKit.NewText(chip.transform, "Tier", tierText, UIKit.FontBody, 18, gold ? UIKit.Gold : UIKit.Soft);
                UIKit.Place(bTier.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(84f, 20f), new Vector2(214f, 28f));
            }

            // 3. HERITAGE COLLECTION section (2 Parchment Cream cards)
            var colHdr = UIKit.NewText(container, "Collection Header", "HERITAGE COLLECTION", UIKit.FontBold, 19, UIKit.Gold);
            UIKit.Place(colHdr.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(4f, -514f), new Vector2(500f, 30f));

            var terabaiPicture = Art.Load("Art/Puzzles/terabai_card");
            if (terabaiPicture == null) terabaiPicture = Art.StandInTerabai();
            CollectionCard(container, "ARTEFACT 1 / 2", Content.Levels[1], Art.MotifSprite(), 0f);
            CollectionCard(container, "ARTEFACT 2 / 2", Content.Levels[2], terabaiPicture, 654f);

            // 4. Bottom button bar: CREDITS | PLAY AGAIN (Gold) | MAIN MENU
            var credits = UIKit.NewButton(container, "CREDITS", UIKit.Style.Secondary, Game.I.ShowCredits, 23, 224f, 68f, 224f, "book");
            UIKit.Anchor((RectTransform)credits.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-264f, 6f));

            var again = UIKit.NewButton(container, "PLAY AGAIN", UIKit.Style.Primary, Game.I.ShowIntro, 24, 260f, 68f, 260f, "refresh");
            UIKit.Anchor((RectTransform)again.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 6f));

            var menu = UIKit.NewButton(container, "MAIN MENU", UIKit.Style.Secondary, Game.I.ShowMenu, 23, 232f, 68f, 232f, "home");
            UIKit.Anchor((RectTransform)menu.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(268f, 6f));
        }

        void CollectionCard(Transform parent, string tag, Content.Level level, Sprite picture, float leftX)
        {
            var card = UIKit.Panel(parent, level.artefact + " Card", UIKit.Paper, UIKit.ParchmentEdge, 14, 3, false);
            UIKit.Place(card.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(leftX, -554f), new Vector2(626f, 282f));

            var thumbFrame = UIKit.Panel(card.transform, "Thumb Frame", UIKit.WoodDeep, UIKit.GoldEdge, 10, 2, false);
            UIKit.Place(thumbFrame.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(22f, 0f), new Vector2(214f, 214f));
            var img = UIKit.NewImage(thumbFrame.transform, "Picture", picture, Color.white);
            img.preserveAspect = true;
            UIKit.Stretch(img.rectTransform, 6f, 6f, 6f, 6f);

            var tagT = UIKit.NewText(card.transform, "Tag", tag, UIKit.FontBold, 16, UIKit.PuaRed);
            UIKit.Place(tagT.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(256f, -22f), new Vector2(344f, 24f));

            var nameText = UIKit.NewText(card.transform, "Name", level.factTitle.ToUpperInvariant(), UIKit.FontTitle, 25, UIKit.Ink);
            UIKit.Place(nameText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(256f, -48f), new Vector2(346f, 36f));

            var fact = UIKit.NewText(card.transform, "Fact", level.fact, UIKit.FontBody, 19, UIKit.Ink, TextAnchor.UpperLeft);
            fact.lineSpacing = 1.20f;
            UIKit.Anchors(fact.rectTransform, Vector2.zero, Vector2.one, new Vector2(256f, 18f), new Vector2(-22f, -92f));
        }
    }
}
