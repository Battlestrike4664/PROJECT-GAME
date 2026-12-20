using UnityEngine;
using UnityEngine.UI;

namespace LostHeritage
{
    /// <summary>
    /// Level 1 "MAP SUMMARY" popup shown when examining the Old Wall Map in the Entrance Hall.
    /// Renders the carved Belian wood & filigree parchment frame, raised MAP SUMMARY plaque with golden scroll ears,
    /// top-right circular X button, 3 connected exhibition cards (Textile -> Entrance Hall -> Craft and Shield),
    /// golden ornamental divider, angled torn-notepad "Next Step" cue, and Pua Red CLOSE button.
    /// All vector ornaments are procedurally rendered with analytic SDF anti-aliasing and cached once.
    /// </summary>
    public static class MapSummaryModal
    {
        static Sprite frameSprite;
        static Sprite plaqueSprite;
        static Sprite closeCircleSprite;
        static Sprite diagramSprite;
        static Sprite dividerSprite;
        static Sprite noteIconSprite;
        static Sprite redBtnSprite;

        public static GameObject Build(Transform canvas, System.Action onClose)
        {
            EnsureSprites();

            var root = UIKit.Node(canvas, "Map Summary");
            UIKit.Stretch(root);

            // Invisible full-screen click catcher (keeps gallery & HUD un-dimmed, matching reference)
            var blocker = UIKit.NewImage(root, "Tap Blocker", null, new Color(0f, 0f, 0f, 0.01f), false, true);
            UIKit.Stretch(blocker.rectTransform);

            // Soft drop shadow directly behind the modal wood frame
            var shadow = UIKit.NewImage(root, "Drop Shadow", Art.Rounded(new Color(0f, 0f, 0f, 0.42f), new Color(0f, 0f, 0f, 0f), 26, 10), Color.white, true, false);
            UIKit.Place(shadow.rectTransform, UIKit.Center, UIKit.Center, new Vector2(0f, -32f), new Vector2(876f, 574f));

            // Main carved Belian wood + filigree parchment frame (848 x 546)
            var frame = UIKit.NewImage(root, "Wood and Parchment Frame", frameSprite, Color.white, false, true);
            var panel = frame.rectTransform;
            UIKit.Place(panel, UIKit.Center, UIKit.Center, new Vector2(0f, -22f), new Vector2(848f, 546f));

            // Raised top "MAP SUMMARY" plaque with golden scroll ears
            var plaque = UIKit.NewImage(panel, "Title Plaque", plaqueSprite, Color.white, false, false);
            UIKit.Place(plaque.rectTransform, new Vector2(0.5f, 1f), UIKit.Center, new Vector2(0f, 4f), new Vector2(488f, 82f));

            var title = UIKit.NewText(plaque.transform, "Title", "MAP SUMMARY", UIKit.FontTitle, 31, Art.Hex("EDD8AE"), TextAnchor.MiddleCenter);
            UIKit.Stretch(title.rectTransform, 36f, 4f, 36f, 4f);
            UIKit.AddShadow(title, 0.55f);

            // Top-right circular gold-ringed Close (X) button straddling the frame corner
            var xBg = UIKit.NewImage(panel, "Corner Close", closeCircleSprite, Color.white, false, true);
            UIKit.Place(xBg.rectTransform, Vector2.one, UIKit.Center, new Vector2(-10f, -8f), new Vector2(58f, 58f));
            var xBtn = xBg.gameObject.AddComponent<Button>();
            xBtn.targetGraphic = xBg;
            UIKit.Tint(xBtn);
            xBtn.onClick.AddListener(() =>
            {
                if (Sound.I != null) Sound.I.Play("tap");
                if (onClose != null) onClose();
            });

            // Parchment content container (790 x 474, centered at y = -6 inside wood frame)
            var body = UIKit.Node(panel, "Parchment Body");
            UIKit.Place(body, UIKit.Center, UIKit.Center, new Vector2(0f, -6f), new Vector2(790f, 474f));

            // 3-wing map diagram (Textile -> Entrance Hall -> Craft and Shield)
            var diag = UIKit.NewImage(body, "Map Diagram", diagramSprite, Color.white, false, false);
            UIKit.Place(diag.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -44f), new Vector2(700f, 140f));

            // Labels under each of the 3 wing cards
            AddWingLabel(body, -246f, "Textile", "Exhibition 1");
            AddWingLabel(body, 0f, "Entrance Hall", "You Are Here");
            AddWingLabel(body, 246f, "Craft and Shield", "Exhibition 2");

            // Ornamental golden center scroll divider
            var div = UIKit.NewImage(body, "Gold Divider", dividerSprite, Color.white, false, false);
            UIKit.Place(div.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -264f), new Vector2(380f, 24f));

            // Summary line 1
            var summary = UIKit.NewText(body, "Summary Line", "Two exhibitions marked: Textile, and Craft and Shield.",
                UIKit.FontBody, 23, Art.Hex("2B1911"), TextAnchor.MiddleCenter);
            UIKit.Place(summary.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -296f), new Vector2(720f, 36f));

            // Summary line 2: angled torn notepad icon + "Next Step: Restore the torn journal."
            var nextRow = UIKit.Node(body, "Next Step Row");
            UIKit.Place(nextRow, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -338f), new Vector2(520f, 48f));

            // Real bold font for the label (rich-text <b> on the body font looks smeared)
            var nextLabel = UIKit.NewText(nextRow, "Next Step Label", "Next Step:",
                UIKit.FontBold, 23, Art.Hex("2B1911"), TextAnchor.MiddleLeft);
            var nextText = UIKit.NewText(nextRow, "Next Step Text", "Restore the torn journal.",
                UIKit.FontBody, 23, Art.Hex("2B1911"), TextAnchor.MiddleLeft);
            nextLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
            nextText.horizontalOverflow = HorizontalWrapMode.Overflow;
            float labelW = nextLabel.preferredWidth;
            float textW = nextText.preferredWidth;
            float iconW = 44f;
            float gap = 12f;
            float wordGap = 7f;
            float totalW = iconW + gap + labelW + wordGap + textW;
            float startX = -totalW * 0.5f;

            var noteImg = UIKit.NewImage(nextRow, "Torn Note Icon", noteIconSprite, Color.white, false, false);
            UIKit.Place(noteImg.rectTransform, UIKit.Center, UIKit.Center, new Vector2(startX + iconW * 0.5f, 0f), new Vector2(46f, 46f));
            float labelX = startX + iconW + gap;
            UIKit.Place(nextLabel.rectTransform, UIKit.Center, new Vector2(0f, 0.5f), new Vector2(labelX, 0f), new Vector2(labelW + 4f, 40f));
            UIKit.Place(nextText.rectTransform, UIKit.Center, new Vector2(0f, 0.5f), new Vector2(labelX + labelW + wordGap, 0f), new Vector2(textW + 12f, 40f));

            // Bottom centered Pua Red "CLOSE" button
            var closeBg = UIKit.NewImage(body, "Close Button", redBtnSprite, Color.white, true, true);
            UIKit.Place(closeBg.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 28f), new Vector2(158f, 54f));
            var closeBtn = closeBg.gameObject.AddComponent<Button>();
            closeBtn.targetGraphic = closeBg;
            UIKit.Tint(closeBtn);
            var closeLbl = UIKit.NewText(closeBg.transform, "Label", "CLOSE", UIKit.FontBold, 22, Art.Hex("F8EEDB"), TextAnchor.MiddleCenter);
            UIKit.Stretch(closeLbl.rectTransform, 8f, 4f, 8f, 2f);
            closeBtn.onClick.AddListener(() =>
            {
                if (Sound.I != null) Sound.I.Play("tap");
                if (onClose != null) onClose();
            });

            return root.gameObject;
        }

        static void AddWingLabel(Transform parent, float cx, string heading, string sub)
        {
            var h = UIKit.NewText(parent, heading + " Title", heading, UIKit.FontBold, 23, Art.Hex("2B1911"), TextAnchor.MiddleCenter);
            UIKit.Place(h.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(cx, -194f), new Vector2(236f, 32f));

            var s = UIKit.NewText(parent, heading + " Sub", sub, UIKit.FontBody, 19, Art.Hex("6E5844"), TextAnchor.MiddleCenter);
            UIKit.Place(s.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(cx, -224f), new Vector2(236f, 26f));
        }

        // ---------- Cached Anti-Aliased Procedural Vector Sprites ----------

        static void EnsureSprites()
        {
            if (frameSprite != null) return;
            frameSprite = BuildFrameSprite();
            plaqueSprite = BuildPlaqueSprite();
            closeCircleSprite = BuildCloseCircleSprite();
            diagramSprite = BuildDiagramSprite();
            dividerSprite = BuildDividerSprite();
            noteIconSprite = BuildNoteIconSprite();
            redBtnSprite = Art.Rounded(Art.Hex("A1251D"), Art.Hex("7C1913"), 12, 2);
        }

        static Texture2D MakeTex(int w, int h)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Bilinear;
            return t;
        }

        static Sprite ToSprite(Texture2D t, int w, int h)
        {
            return Sprite.Create(t, new Rect(0, 0, w, h), UIKit.Center, 100f, 0, SpriteMeshType.FullRect);
        }

        static float Cov(float sd, float feather = 1.0f)
        {
            return Mathf.Clamp01(0.5f - sd / feather);
        }

        static void Blend(ref Color dst, Color src, float alpha)
        {
            float a = Mathf.Clamp01(alpha * src.a);
            if (a <= 0.001f) return;
            float outA = a + dst.a * (1f - a);
            if (outA <= 0.0001f) return;
            dst.r = (src.r * a + dst.r * dst.a * (1f - a)) / outA;
            dst.g = (src.g * a + dst.g * dst.a * (1f - a)) / outA;
            dst.b = (src.b * a + dst.b * dst.a * (1f - a)) / outA;
            dst.a = outA;
        }

        static float SdRoundBox(Vector2 p, Vector2 b, float r)
        {
            Vector2 q = new Vector2(Mathf.Abs(p.x) - (b.x - r), Mathf.Abs(p.y) - (b.y - r));
            float outD = Mathf.Sqrt(Mathf.Max(q.x, 0f) * Mathf.Max(q.x, 0f) + Mathf.Max(q.y, 0f) * Mathf.Max(q.y, 0f));
            return outD + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - r;
        }

        static float SdSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 pa = p - a, ba = b - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Mathf.Max(1e-5f, Vector2.Dot(ba, ba)));
            return (pa - ba * h).magnitude;
        }

        static float SdPolygon(Vector2 p, Vector2[] v)
        {
            float d = Vector2.Dot(p - v[0], p - v[0]);
            float s = 1f;
            for (int i = 0, j = v.Length - 1; i < v.Length; j = i++)
            {
                Vector2 e = v[j] - v[i];
                Vector2 w = p - v[i];
                Vector2 b = w - e * Mathf.Clamp01(Vector2.Dot(w, e) / Mathf.Max(1e-5f, Vector2.Dot(e, e)));
                d = Mathf.Min(d, Vector2.Dot(b, b));
                bool c1 = p.y >= v[i].y, c2 = p.y < v[j].y, c3 = e.x * w.y > e.y * w.x;
                if ((c1 && c2 && c3) || (!c1 && !c2 && !c3)) s = -s;
            }
            return s * Mathf.Sqrt(d);
        }

        static Sprite BuildFrameSprite()
        {
            const int W = 848, H = 546;
            var tex = MakeTex(W, H);
            var px = new Color32[W * H];

            Color woodTop = Art.Hex("74492B");
            Color woodBot = Art.Hex("5B371F");
            Color woodRim = Art.Hex("2F1A0D");
            Color woodInner = Art.Hex("412614");
            Color brassHi = Art.Hex("DEC07D");
            Color brassLo = Art.Hex("B88C46");
            Color parchment = Art.Hex("F8ECD3");
            Color parchEdge = Art.Hex("C1A170");
            Color filigree = Art.Hex("C6A777");

            Vector2 halfWood = new Vector2(W * 0.5f - 1f, H * 0.5f - 1f);
            Vector2 parchCenter = new Vector2(0f, -6f);
            Vector2 halfParch = new Vector2(395f, 237f);
            Vector2 halfHair = new Vector2(382f, 224f);

            for (int y = 0; y < H; y++)
            {
                float py = y + 0.5f - H * 0.5f;
                float vNorm = y / (float)(H - 1);
                // Subtle horizontal wood grain streaks
                float grain = 0.03f * Mathf.Sin(y * 0.55f) + 0.018f * Mathf.Sin(y * 1.7f);
                Color woodBase = Color.Lerp(woodBot, woodTop, vNorm);
                woodBase.r = Mathf.Clamp01(woodBase.r + grain);
                woodBase.g = Mathf.Clamp01(woodBase.g + grain * 0.7f);
                woodBase.b = Mathf.Clamp01(woodBase.b + grain * 0.4f);

                for (int x = 0; x < W; x++)
                {
                    float pxX = x + 0.5f - W * 0.5f;
                    Vector2 p = new Vector2(pxX, py);
                    Color c = Color.clear;

                    // 1. Outer wood box
                    float dWood = SdRoundBox(p, halfWood, 12f);
                    if (dWood < 1f)
                    {
                        Blend(ref c, woodBase, Cov(dWood));
                        // Outer dark wood rim (3px)
                        Blend(ref c, woodRim, Cov(Mathf.Abs(dWood + 1.5f) - 1.5f));

                        // Gold corner brackets in the 4 outer corners
                        Vector2 ap = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y));
                        if (ap.x > halfWood.x - 54f && ap.y > halfWood.y - 54f)
                        {
                            float armH = SdRoundBox(ap - new Vector2(halfWood.x - 26f, halfWood.y - 6f), new Vector2(26f, 6f), 2f);
                            float armV = SdRoundBox(ap - new Vector2(halfWood.x - 6f, halfWood.y - 26f), new Vector2(6f, 26f), 2f);
                            float dBr = Mathf.Max(dWood, Mathf.Min(armH, armV));
                            // Scalloped inner corner dot
                            float scallop = Vector2.Distance(ap, new Vector2(halfWood.x - 14f, halfWood.y - 14f)) - 5.5f;
                            dBr = Mathf.Min(dBr, Mathf.Max(dWood, scallop));
                            if (dBr < 1.5f)
                            {
                                Color brass = Color.Lerp(brassLo, brassHi, Mathf.Clamp01((ap.y - (halfWood.y - 54f)) / 54f));
                                Blend(ref c, brass, Cov(dBr));
                                Blend(ref c, woodRim, Cov(Mathf.Abs(dBr) - 0.9f));
                            }
                        }
                    }

                    // 2. Inner dark wood bevel around parchment
                    Vector2 pp = p - parchCenter;
                    float dBevel = SdRoundBox(pp, halfParch + new Vector2(3.5f, 3.5f), 8f);
                    if (dBevel < 1f)
                        Blend(ref c, woodInner, Cov(dBevel));

                    // 3. Cream parchment sheet
                    float dParch = SdRoundBox(pp, halfParch, 6f);
                    if (dParch < 1f)
                    {
                        // Subtle warm edge vignette on parchment
                        float edgeDist = Mathf.Clamp01(-dParch / 36f);
                        Color pFill = Color.Lerp(Art.Hex("EFE0C0"), parchment, edgeDist);
                        Blend(ref c, pFill, Cov(dParch));
                        Blend(ref c, parchEdge, Cov(Mathf.Abs(dParch + 1f) - 1.0f));

                        // 4. Inner filigree hairline border + 4 delicate corner flourishes
                        float dHair = SdRoundBox(pp, halfHair, 5f);
                        Blend(ref c, filigree, Cov(Mathf.Abs(dHair) - 0.65f) * 0.88f);

                        Vector2 app = new Vector2(Mathf.Abs(pp.x), Mathf.Abs(pp.y));
                        Vector2 hc = new Vector2(halfHair.x - 11f, halfHair.y - 11f);
                        if (app.x > hc.x - 18f && app.y > hc.y - 18f)
                        {
                            float r1 = Mathf.Abs(Vector2.Distance(app, hc + new Vector2(-4f, 5f)) - 4.8f) - 0.65f;
                            float r2 = Mathf.Abs(Vector2.Distance(app, hc + new Vector2(5f, -4f)) - 4.8f) - 0.65f;
                            float leaf = SdSegment(app, hc + new Vector2(8f, 8f), hc - new Vector2(4f, 4f)) - 0.7f;
                            float dFl = Mathf.Min(Mathf.Min(r1, r2), leaf);
                            Blend(ref c, filigree, Cov(dFl) * 0.9f);
                        }
                    }

                    px[y * W + x] = c;
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return ToSprite(tex, W, H);
        }

        static Sprite BuildPlaqueSprite()
        {
            const int W = 488, H = 82;
            var tex = MakeTex(W, H);
            var px = new Color32[W * H];

            Color darkRim = Art.Hex("341D0F");
            Color goldBezel = Art.Hex("D4AC6A");
            Color goldEar = Art.Hex("C89D56");
            Color plaqueFill = Art.Hex("4B301E");
            Color plaqueTop = Art.Hex("593A25");

            Vector2[] earPoly =
            {
                new Vector2(204f, 22f),
                new Vector2(226f, 15f),
                new Vector2(241f, 0f),
                new Vector2(226f, -15f),
                new Vector2(204f, -22f),
            };

            for (int y = 0; y < H; y++)
            {
                float py = y + 0.5f - H * 0.5f;
                float v = y / (float)(H - 1);
                for (int x = 0; x < W; x++)
                {
                    float pxX = x + 0.5f - W * 0.5f;
                    Vector2 p = new Vector2(pxX, py);
                    Vector2 sp = new Vector2(Mathf.Abs(pxX), py);
                    Color c = Color.clear;

                    // Pointed golden scroll side-ears
                    if (sp.x > 198f)
                    {
                        float dEar = SdPolygon(sp, earPoly);
                        if (dEar < 1.5f)
                        {
                            Blend(ref c, goldEar, Cov(dEar));
                            Blend(ref c, darkRim, Cov(Mathf.Abs(dEar) - 1.1f));
                            float curl = Mathf.Abs(Vector2.Distance(sp, new Vector2(221f, 0f)) - 6.5f) - 0.75f;
                            Blend(ref c, darkRim, Cov(curl) * 0.65f);
                        }
                    }

                    // Main double-bordered rounded plaque
                    float dOuter = SdRoundBox(p, new Vector2(213f, 38f), 14f);
                    if (dOuter < 1.5f)
                    {
                        Blend(ref c, goldBezel, Cov(dOuter));
                        Blend(ref c, darkRim, Cov(Mathf.Abs(dOuter + 1.1f) - 1.1f));

                        float dInner = SdRoundBox(p, new Vector2(205f, 30f), 10f);
                        if (dInner < 1.5f)
                        {
                            Blend(ref c, Color.Lerp(plaqueFill, plaqueTop, v), Cov(dInner));
                            Blend(ref c, darkRim, Cov(Mathf.Abs(dInner) - 0.9f) * 0.8f);
                        }
                    }

                    px[y * W + x] = c;
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return ToSprite(tex, W, H);
        }

        static Sprite BuildCloseCircleSprite()
        {
            const int S = 64;
            var tex = MakeTex(S, S);
            var px = new Color32[S * S];
            Color darkRim = Art.Hex("2B180C");
            Color goldRing = Art.Hex("D1A864");
            Color fill = Art.Hex("482D1C");
            Color xCol = Art.Hex("EDD8B1");

            Vector2 a1 = new Vector2(-9.5f, -9.5f), b1 = new Vector2(9.5f, 9.5f);
            Vector2 a2 = new Vector2(-9.5f, 9.5f), b2 = new Vector2(9.5f, -9.5f);

            for (int y = 0; y < S; y++)
            {
                float py = y + 0.5f - S * 0.5f;
                for (int x = 0; x < S; x++)
                {
                    float pxX = x + 0.5f - S * 0.5f;
                    Vector2 p = new Vector2(pxX, py);
                    float r = p.magnitude;
                    Color c = Color.clear;

                    Blend(ref c, darkRim, Cov(r - 29.5f));
                    Blend(ref c, goldRing, Cov(r - 28.0f));
                    Blend(ref c, fill, Cov(r - 25.2f));

                    float dx = Mathf.Min(SdSegment(p, a1, b1), SdSegment(p, a2, b2)) - 1.55f;
                    Blend(ref c, xCol, Cov(dx));

                    px[y * S + x] = c;
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return ToSprite(tex, S, S);
        }

        static Sprite BuildDiagramSprite()
        {
            const int W = 700, H = 140;
            var tex = MakeTex(W, H);
            var px = new Color32[W * H];

            Color cardOuter = Art.Hex("D7B57D");
            Color cardStroke = Art.Hex("432A18");
            Color cardInner = Art.Hex("F3E2C3");
            Color notchStroke = Art.Hex("8A6842");

            Color puaRed = Art.Hex("9D241D");
            Color puaRim = Art.Hex("491410");
            Color creamFill = Art.Hex("F8ECD4");

            Color starGold = Art.Hex("DFA444");
            Color starRim = Art.Hex("462A16");
            Color sparkleCol = Art.Hex("C38A32");

            Color shieldL = Art.Hex("623D21");
            Color shieldR = Art.Hex("513119");
            Color shieldRim = Art.Hex("341D0E");
            Color shieldGold = Art.Hex("EAB44E");

            Color trailRed = Art.Hex("93231D");

            // Card 1: Red diamond (-246)
            Vector2[] outerDia = { new Vector2(0f, 38f), new Vector2(38f, 0f), new Vector2(0f, -38f), new Vector2(-38f, 0f) };
            Vector2[] innerDia = { new Vector2(0f, 20f), new Vector2(20f, 0f), new Vector2(0f, -20f), new Vector2(-20f, 0f) };

            // Card 2: 4-point compass star (0)
            Vector2[] starPoly =
            {
                new Vector2(0f, 39f), new Vector2(11.5f, 11.5f),
                new Vector2(39f, 0f), new Vector2(11.5f, -11.5f),
                new Vector2(0f, -39f), new Vector2(-11.5f, -11.5f),
                new Vector2(-39f, 0f), new Vector2(-11.5f, 11.5f),
            };
            Vector2[] tinySparkle =
            {
                new Vector2(0f, 6.5f), new Vector2(2.0f, 2.0f),
                new Vector2(6.5f, 0f), new Vector2(2.0f, -2.0f),
                new Vector2(0f, -6.5f), new Vector2(-2.0f, -2.0f),
                new Vector2(-6.5f, 0f), new Vector2(-2.0f, 2.0f),
            };

            // Card 3: Elongated hexagonal Terabai shield (+246)
            Vector2[] shieldPoly =
            {
                new Vector2(0f, 38f), new Vector2(26f, 23f),
                new Vector2(26f, -23f), new Vector2(0f, -38f),
                new Vector2(-26f, -23f), new Vector2(-26f, 23f),
            };
            Vector2[] shieldBoss = { new Vector2(0f, 18f), new Vector2(12f, 0f), new Vector2(0f, -18f), new Vector2(-12f, 0f) };

            float[] cardCenters = { -246f, 0f, 246f };

            for (int y = 0; y < H; y++)
            {
                float py = y + 0.5f - H * 0.5f;
                for (int x = 0; x < W; x++)
                {
                    float pxX = x + 0.5f - W * 0.5f;
                    Vector2 p = new Vector2(pxX, py);
                    Color c = Color.clear;

                    // 1. Three notched cards
                    for (int k = 0; k < 3; k++)
                    {
                        Vector2 lp = new Vector2(p.x - cardCenters[k], p.y);
                        if (Mathf.Abs(lp.x) > 95f || Mathf.Abs(lp.y) > 66f) continue;

                        float dOut = SdRoundBox(lp, new Vector2(91f, 62f), 9f);
                        if (dOut < 1.5f)
                        {
                            Blend(ref c, cardOuter, Cov(dOut));
                            Blend(ref c, cardStroke, Cov(Mathf.Abs(dOut + 1.1f) - 1.2f));

                            float dBox = SdRoundBox(lp, new Vector2(81f, 52f), 2f);
                            float dCorner = Vector2.Distance(new Vector2(Mathf.Abs(lp.x), Mathf.Abs(lp.y)), new Vector2(81f, 52f)) - 10.5f;
                            float dIn = Mathf.Max(dBox, -dCorner);
                            if (dIn < 1.5f)
                            {
                                Blend(ref c, cardInner, Cov(dIn));
                                Blend(ref c, notchStroke, Cov(Mathf.Abs(dIn) - 0.8f));
                            }
                        }
                    }

                    // 2. Crimson dashed trail & right-pointing chevron arrows
                    if (Mathf.Abs(p.y) < 16f)
                    {
                        // Gaps between cards (-153..-93, +93..+153) + subtle continuation inside center card
                        bool inGap1 = p.x >= -152f && p.x <= -94f;
                        bool inGap2 = p.x >= 94f && p.x <= 152f;
                        bool inMidL = p.x >= -76f && p.x <= -45f;
                        bool inMidR = p.x >= 45f && p.x <= 76f;

                        if ((inGap1 || inGap2 || inMidL || inMidR) && Mathf.Abs(p.y) < 4f)
                        {
                            // Skip dash directly underneath the chevron tip for crispness
                            bool nearArrow1 = Mathf.Abs(p.x - (-121f)) < 7f;
                            bool nearArrow2 = Mathf.Abs(p.x - 125f) < 7f;
                            if (!nearArrow1 && !nearArrow2)
                            {
                                float period = 14f;
                                float cellCenter = Mathf.Floor((p.x + 300f) / period) * period - 300f + period * 0.5f;
                                float dDash = SdSegment(p, new Vector2(cellCenter - 2.6f, 0f), new Vector2(cellCenter + 2.6f, 0f)) - 2.0f;
                                Blend(ref c, trailRed, Cov(dDash));
                            }
                        }

                        // Chevron arrow 1 (centered in gap 1) & Chevron arrow 2 (centered in gap 2)
                        float[] arrowXs = { -118f, 128f };
                        for (int a = 0; a < 2; a++)
                        {
                            float ax = arrowXs[a];
                            if (Mathf.Abs(p.x - ax) < 16f)
                            {
                                Vector2 tip = new Vector2(ax + 4f, 0f);
                                float dTop = SdSegment(p, new Vector2(ax - 6f, 8.5f), tip) - 2.1f;
                                float dBot = SdSegment(p, new Vector2(ax - 6f, -8.5f), tip) - 2.1f;
                                Blend(ref c, trailRed, Cov(Mathf.Min(dTop, dBot)));
                            }
                        }
                    }

                    // 3. Card 1 Emblem: Pua Kumbu Red Diamond
                    {
                        Vector2 lp = new Vector2(p.x - cardCenters[0], p.y);
                        if (Mathf.Abs(lp.x) < 44f && Mathf.Abs(lp.y) < 44f)
                        {
                            float dO = SdPolygon(lp, outerDia);
                            if (dO < 1.5f)
                            {
                                Blend(ref c, puaRed, Cov(dO));
                                Blend(ref c, puaRim, Cov(Mathf.Abs(dO) - 1.1f));
                                float dI = SdPolygon(lp, innerDia);
                                Blend(ref c, creamFill, Cov(dI));
                            }
                        }
                    }

                    // 4. Card 2 Emblem: Golden 4-Point Compass Star + 2 tiny sparkles
                    {
                        Vector2 lp = new Vector2(p.x - cardCenters[1], p.y);
                        if (Mathf.Abs(lp.x) < 46f && Mathf.Abs(lp.y) < 46f)
                        {
                            float dStar = SdPolygon(lp, starPoly);
                            if (dStar < 1.5f)
                            {
                                Blend(ref c, starGold, Cov(dStar));
                                Blend(ref c, starRim, Cov(Mathf.Abs(dStar) - 1.1f));
                            }

                            float dSp1 = SdPolygon(lp - new Vector2(-24f, 15f), tinySparkle);
                            float dSp2 = SdPolygon(lp - new Vector2(24f, -15f), tinySparkle);
                            Blend(ref c, sparkleCol, Cov(Mathf.Min(dSp1, dSp2)));
                        }
                    }

                    // 5. Card 3 Emblem: Carved Wooden Hexagonal Terabai Shield
                    {
                        Vector2 lp = new Vector2(p.x - cardCenters[2], p.y);
                        if (Mathf.Abs(lp.x) < 34f && Mathf.Abs(lp.y) < 44f)
                        {
                            float dSh = SdPolygon(lp, shieldPoly);
                            if (dSh < 1.5f)
                            {
                                Blend(ref c, lp.x < 0f ? shieldL : shieldR, Cov(dSh));
                                Blend(ref c, shieldRim, Cov(Mathf.Abs(dSh) - 1.15f));
                                float dBoss = SdPolygon(lp, shieldBoss);
                                Blend(ref c, shieldGold, Cov(dBoss));
                            }
                        }
                    }

                    px[y * W + x] = c;
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return ToSprite(tex, W, H);
        }

        static Sprite BuildDividerSprite()
        {
            const int W = 380, H = 24;
            var tex = MakeTex(W, H);
            var px = new Color32[W * H];
            Color gold = Art.Hex("C19652");

            Vector2[] centerDia = { new Vector2(0f, 6.5f), new Vector2(6.5f, 0f), new Vector2(0f, -6.5f), new Vector2(-6.5f, 0f) };

            for (int y = 0; y < H; y++)
            {
                float py = y + 0.5f - H * 0.5f;
                for (int x = 0; x < W; x++)
                {
                    float pxX = x + 0.5f - W * 0.5f;
                    Vector2 p = new Vector2(pxX, py);
                    Vector2 sp = new Vector2(Mathf.Abs(pxX), py);
                    Color c = Color.clear;

                    // Tapered horizontal rule outside central ornament
                    if (sp.x > 22f && sp.x < 178f)
                    {
                        float fade = 1f - Mathf.Clamp01((sp.x - 22f) / 156f);
                        float dLine = Mathf.Abs(p.y) - (0.85f * fade);
                        Blend(ref c, gold, Cov(dLine) * Mathf.Sqrt(fade));
                    }

                    // Central open diamond + side scroll rings
                    float dDia = Mathf.Abs(SdPolygon(p, centerDia)) - 0.85f;
                    float dCurl = Mathf.Abs(Vector2.Distance(sp, new Vector2(14.5f, 0f)) - 4.5f) - 0.8f;
                    float dDot = Vector2.Distance(sp, new Vector2(22f, 0f)) - 1.6f;
                    Blend(ref c, gold, Cov(Mathf.Min(dDia, Mathf.Min(dCurl, dDot))));

                    px[y * W + x] = c;
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return ToSprite(tex, W, H);
        }

        static Sprite BuildNoteIconSprite()
        {
            const int S = 64;
            var tex = MakeTex(S, S);
            var px = new Color32[S * S];

            Color paper = Art.Hex("EFE0C2");
            Color paperShade = Art.Hex("DFCA9F");
            Color ink = Art.Hex("4A321F");
            Color lineCol = Art.Hex("72573B");
            Color shadowCol = new Color(0.16f, 0.09f, 0.05f, 0.22f);

            float rad = 14f * Mathf.Deg2Rad;
            float cos = Mathf.Cos(rad), sin = Mathf.Sin(rad);

            for (int y = 0; y < S; y++)
            {
                float py = y + 0.5f - S * 0.5f;
                for (int x = 0; x < S; x++)
                {
                    float pxX = x + 0.5f - S * 0.5f;
                    // Rotate into tilted page coordinates
                    Vector2 p = new Vector2(pxX * cos + py * sin, -pxX * sin + py * cos);
                    Vector2 ps = new Vector2((pxX - 2.2f) * cos + (py + 2.5f) * sin, -(pxX - 2.2f) * sin + (py + 2.5f) * cos);
                    Color c = Color.clear;

                    // Soft drop shadow
                    float dSh = SdRoundBox(ps, new Vector2(16f, 20f), 3f);
                    Blend(ref c, shadowCol, Cov(dSh, 2.0f));

                    // Subtle torn bottom wave
                    float tear = Mathf.Sin(p.x * 0.95f) * 1.4f;
                    Vector2 pt = new Vector2(p.x, p.y - (p.y < -12f ? tear * 0.5f : 0f));
                    float dPage = SdRoundBox(pt, new Vector2(16f, 20f), 2.5f);
                    if (dPage < 1.5f)
                    {
                        Color fill = Color.Lerp(paperShade, paper, Mathf.Clamp01((p.x + 16f) / 32f));
                        Blend(ref c, fill, Cov(dPage));
                        Blend(ref c, ink, Cov(Mathf.Abs(dPage) - 0.95f));

                        // 4 ruled text lines inside notepad
                        for (int li = 0; li < 4; li++)
                        {
                            float ly = 10f - li * 6.5f;
                            float maxX = li == 3 ? 6f : 11f;
                            float dl = SdSegment(p, new Vector2(-9f, ly), new Vector2(maxX, ly)) - 0.95f;
                            Blend(ref c, lineCol, Cov(dl) * 0.92f);
                        }
                    }

                    // Spiral binding ticks along left edge
                    for (int bi = 0; bi < 5; bi++)
                    {
                        float by = 13f - bi * 6.5f;
                        float dRing = SdSegment(p, new Vector2(-18.5f, by), new Vector2(-14.2f, by)) - 1.15f;
                        Blend(ref c, ink, Cov(dRing));
                    }

                    px[y * S + x] = c;
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return ToSprite(tex, S, S);
        }
    }
}
