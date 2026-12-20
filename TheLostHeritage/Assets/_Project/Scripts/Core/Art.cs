using System.Collections.Generic;
using UnityEngine;

namespace LostHeritage
{
    /// <summary>
    /// Pictures and fonts.
    /// Load() reads a file from Assets/_Project/Resources, for example Load("Art/Backgrounds/intro_1").
    /// The StandIn methods draw simple pictures in code, so every screen works before the real art is added.
    /// When Member 5 adds a picture with the right name, the game uses it automatically.
    /// </summary>
    public static class Art
    {
        static readonly Dictionary<string, Sprite> loaded = new Dictionary<string, Sprite>();
        static readonly Dictionary<string, Sprite> made = new Dictionary<string, Sprite>();
        static readonly Dictionary<string, Font> fonts = new Dictionary<string, Font>();
        static readonly HashSet<string> reported = new HashSet<string>();
        static Font builtinFont;
        static Texture2D motif;

        // ---------- colours ----------

        public static Color Hex(string hex)
        {
            Color c;
            return ColorUtility.TryParseHtmlString("#" + hex, out c) ? c : Color.magenta;
        }

        public static Color Darker(Color c, float k)
        {
            return new Color(c.r * k, c.g * k, c.b * k, c.a);
        }

        public static Color WithAlpha(Color c, float a)
        {
            c.a = a;
            return c;
        }

        // ---------- loading ----------

        /// <summary>Loads Resources/path (no file extension) as a Sprite, or returns null when the file is missing.</summary>
        public static Sprite Load(string path)
        {
            Sprite s;
            if (loaded.TryGetValue(path, out s)) return s;
            s = Resources.Load<Sprite>(path);
            if (s == null)
            {
                var tex = Resources.Load<Texture2D>(path);
                if (tex != null) s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            }
            if (s == null && reported.Add(path))
                Debug.Log("[The Lost Heritage] No picture at Resources/" + path + " yet, so a stand-in is drawn.");
            loaded[path] = s;
            return s;
        }

        /// <summary>Loads a picture, or draws the stand-in when the file is missing.</summary>
        public static Sprite Load(string path, System.Func<Sprite> standIn)
        {
            var s = Load(path);
            return s != null ? s : standIn();
        }

        public static Texture2D LoadTexture(string path)
        {
            return Resources.Load<Texture2D>(path);
        }

        /// <summary>White UI icon from Resources/Art/UI/Icons (tinted by the Image colour), or null when missing.</summary>
        public static Sprite Icon(string iconName)
        {
            if (string.IsNullOrEmpty(iconName)) return null;
            return Load("Art/UI/Icons/" + iconName);
        }

        public static Font GetFont(string fileName)
        {
            Font f;
            if (fonts.TryGetValue(fileName, out f)) return f;
            f = Resources.Load<Font>("Fonts/" + fileName);
            if (f == null) f = BuiltinFont();
            fonts[fileName] = f;
            return f;
        }

        static Font BuiltinFont()
        {
            if (builtinFont != null) return builtinFont;
            try { builtinFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); }
            catch { builtinFont = null; }
            if (builtinFont == null)
            {
                try { builtinFont = Resources.GetBuiltinResource<Font>("Arial.ttf"); }
                catch { builtinFont = null; }
            }
            return builtinFont;
        }

        // ---------- placing pictures in the world ----------

        public static SpriteRenderer NewSprite(Transform parent, string objectName, Sprite sprite, int order)
        {
            var go = new GameObject(objectName);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order;
            return sr;
        }

        /// <summary>Stretches a sprite to fill a box (world units) centred on center.</summary>
        public static void FitBox(Transform t, Sprite s, float width, float height, Vector2 center)
        {
            Bounds b = s.bounds;
            float sx = width / b.size.x;
            float sy = height / b.size.y;
            t.localScale = new Vector3(sx, sy, 1f);
            t.localPosition = new Vector3(center.x - b.center.x * sx, center.y - b.center.y * sy, 0f);
        }

        /// <summary>Scales a sprite to a height (keeping its shape) and stands it on bottomCenter.</summary>
        public static void FitBottom(Transform t, Sprite s, float height, Vector2 bottomCenter)
        {
            Bounds b = s.bounds;
            float k = height / b.size.y;
            t.localScale = new Vector3(k, k, 1f);
            t.localPosition = new Vector3(bottomCenter.x - b.center.x * k, bottomCenter.y - b.min.y * k, 0f);
        }

        // ---------- generated basics ----------

        public static Texture2D NewTexture(int w, int h)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Bilinear;
            return t;
        }

        static Sprite Cache(string key, System.Func<Sprite> make)
        {
            Sprite s;
            if (made.TryGetValue(key, out s) && s != null) return s;
            s = make();
            made[key] = s;
            return s;
        }

        static float RoundedRectDistance(float px, float py, float hx, float hy, float r)
        {
            float qx = Mathf.Abs(px) - (hx - r);
            float qy = Mathf.Abs(py) - (hy - r);
            float ox = Mathf.Max(qx, 0f);
            float oy = Mathf.Max(qy, 0f);
            return Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
        }

        /// <summary>Rounded rectangle with a border, 9-sliced so it stretches to any size without blurring the corners.</summary>
        public static Sprite Rounded(Color fill, Color border, int radius, int borderWidth)
        {
            string key = "round" + ColorUtility.ToHtmlStringRGBA(fill) + ColorUtility.ToHtmlStringRGBA(border) + radius + "_" + borderWidth;
            return Cache(key, () =>
            {
                int size = radius * 2 + 4;
                var tex = NewTexture(size, size);
                var px = new Color32[size * size];
                float half = size * 0.5f;
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float d = RoundedRectDistance(x + 0.5f - half, y + 0.5f - half, half, half, radius);
                        Color c = fill;
                        if (borderWidth > 0) c = Color.Lerp(border, fill, Mathf.Clamp01(-d - borderWidth + 0.5f));
                        c.a *= Mathf.Clamp01(0.5f - d);
                        px[y * size + x] = c;
                    }
                }
                tex.SetPixels32(px);
                tex.Apply();
                float b = radius + 1;
                return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                    SpriteMeshType.FullRect, new Vector4(b, b, b, b));
            });
        }

        public static Sprite Solid()
        {
            return Cache("solid", () =>
            {
                var t = NewTexture(4, 4);
                var px = new Color32[16];
                for (int i = 0; i < 16; i++) px[i] = new Color32(255, 255, 255, 255);
                t.SetPixels32(px);
                t.Apply();
                return Sprite.Create(t, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
            });
        }

        /// <summary>
        /// Rounded rectangle with a dashed border, for empty answer slots. Use it with Image.Type.Tiled so the
        /// dashes repeat along the edges instead of stretching.
        /// </summary>
        public static Sprite Dashed(Color fill, Color border, int radius, int borderWidth, int dash = 8, int gapLength = 6)
        {
            string key = "dash" + ColorUtility.ToHtmlStringRGBA(fill) + ColorUtility.ToHtmlStringRGBA(border) + radius + "_" + borderWidth + "_" + dash + "_" + gapLength;
            return Cache(key, () =>
            {
                int b = radius + 2;
                int seg = dash + gapLength;
                int size = b * 2 + seg;
                var tex = NewTexture(size, size);
                var px = new Color32[size * size];
                float half = size * 0.5f;
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float d = RoundedRectDistance(x + 0.5f - half, y + 0.5f - half, half, half, radius);
                        bool midX = x >= b && x < b + seg;
                        bool midY = y >= b && y < b + seg;
                        float on = 1f;
                        if (midX && !midY) on = (x - b) < dash ? 1f : 0f;
                        else if (midY && !midX) on = (y - b) < dash ? 1f : 0f;
                        Color edge = Color.Lerp(fill, border, on);
                        Color c = Color.Lerp(edge, fill, Mathf.Clamp01(-d - borderWidth + 0.5f));
                        c.a *= Mathf.Clamp01(0.5f - d);
                        px[y * size + x] = c;
                    }
                }
                tex.SetPixels32(px);
                tex.Apply();
                return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                    SpriteMeshType.FullRect, new Vector4(b, b, b, b));
            });
        }

        /// <summary>Solid colour on the left fading to see-through on the right (keeps menu text readable).</summary>
        public static Sprite HFade(Color c)
        {
            return Cache("hfade" + ColorUtility.ToHtmlStringRGBA(c), () =>
            {
                var t = NewTexture(64, 2);
                var px = new Color32[64 * 2];
                for (int x = 0; x < 64; x++)
                {
                    Color k = c;
                    float u = x / 63f;
                    k.a = c.a * Mathf.Clamp01(1f - u * u * (3f - 2f * u));
                    px[x] = k;
                    px[64 + x] = k;
                }
                t.SetPixels32(px);
                t.Apply();
                return Sprite.Create(t, new Rect(0, 0, 64, 2), new Vector2(0.5f, 0.5f), 100f);
            });
        }

        /// <summary>See-through at the top, solid colour at the bottom (fades a picture into the caption bar).</summary>
        public static Sprite Fade(Color c)
        {
            return Cache("fade" + ColorUtility.ToHtmlStringRGBA(c), () =>
            {
                var t = NewTexture(2, 64);
                var px = new Color32[2 * 64];
                for (int y = 0; y < 64; y++)
                {
                    Color k = c;
                    k.a = c.a * (1f - y / 63f);
                    px[y * 2] = k;
                    px[y * 2 + 1] = k;
                }
                t.SetPixels32(px);
                t.Apply();
                return Sprite.Create(t, new Rect(0, 0, 2, 64), new Vector2(0.5f, 0.5f), 100f);
            });
        }

        /// <summary>Vertical gradient from top colour to bottom colour.</summary>
        public static Sprite Backdrop(Color top, Color bottom)
        {
            return Cache("backdrop" + ColorUtility.ToHtmlStringRGBA(top) + ColorUtility.ToHtmlStringRGBA(bottom), () =>
            {
                var t = NewTexture(4, 128);
                var px = new Color32[4 * 128];
                for (int y = 0; y < 128; y++)
                {
                    Color k = Color.Lerp(bottom, top, y / 127f);
                    for (int x = 0; x < 4; x++) px[y * 4 + x] = k;
                }
                t.SetPixels32(px);
                t.Apply();
                return Sprite.Create(t, new Rect(0, 0, 4, 128), new Vector2(0.5f, 0.5f), 100f);
            });
        }

        public static Sprite SoftCircle()
        {
            return Cache("softcircle", () =>
            {
                int n = 128;
                var t = NewTexture(n, n);
                var px = new Color32[n * n];
                for (int y = 0; y < n; y++)
                {
                    for (int x = 0; x < n; x++)
                    {
                        float dx = (x + 0.5f) / n * 2f - 1f;
                        float dy = (y + 0.5f) / n * 2f - 1f;
                        float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                        px[y * n + x] = new Color(1f, 1f, 1f, a * a);
                    }
                }
                t.SetPixels32(px);
                t.Apply();
                return Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
            });
        }

        /// <summary>Soft spotlight cone (narrow at the top, wide at the bottom).</summary>
        public static Sprite Cone()
        {
            return Cache("cone", () =>
            {
                int w = 128, h = 256;
                var t = NewTexture(w, h);
                var px = new Color32[w * h];
                for (int y = 0; y < h; y++)
                {
                    float v = y / (float)(h - 1);
                    float half = Mathf.Lerp(0.5f, 0.12f, v);
                    for (int x = 0; x < w; x++)
                    {
                        float u = Mathf.Abs((x + 0.5f) / w - 0.5f);
                        float edge = Mathf.Clamp01((half - u) / 0.08f);
                        px[y * w + x] = new Color(1f, 1f, 1f, edge * Mathf.Lerp(0.35f, 1f, v));
                    }
                }
                t.SetPixels32(px);
                t.Apply();
                return Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
            });
        }

        // ---------- simple painter for stand-in pictures ----------

        class Painter
        {
            public readonly int W, H;
            readonly Color[] px;

            public Painter(int w, int h)
            {
                W = w;
                H = h;
                px = new Color[w * h];
            }

            public void Fill(Color c)
            {
                for (int i = 0; i < px.Length; i++) px[i] = c;
            }

            void Blend(int x, int y, Color c, float cover)
            {
                if (x < 0 || y < 0 || x >= W || y >= H) return;
                float a = c.a * cover;
                if (a <= 0f) return;
                int i = y * W + x;
                Color d = px[i];
                float k = d.a * (1f - a);
                float outA = a + k;
                if (outA <= 0.0001f) return;
                px[i] = new Color((c.r * a + d.r * k) / outA, (c.g * a + d.g * k) / outA, (c.b * a + d.b * k) / outA, outA);
            }

            public void RoundRect(float x0, float y0, float x1, float y1, float r, Color c)
            {
                float cx = (x0 + x1) * 0.5f, cy = (y0 + y1) * 0.5f;
                float hx = (x1 - x0) * 0.5f, hy = (y1 - y0) * 0.5f;
                r = Mathf.Min(r, Mathf.Min(hx, hy));
                for (int y = Mathf.FloorToInt(y0) - 1; y <= Mathf.CeilToInt(y1); y++)
                {
                    for (int x = Mathf.FloorToInt(x0) - 1; x <= Mathf.CeilToInt(x1); x++)
                    {
                        float d = RoundedRectDistance(x + 0.5f - cx, y + 0.5f - cy, hx, hy, r);
                        if (d < 0.5f) Blend(x, y, c, Mathf.Clamp01(0.5f - d));
                    }
                }
            }

            public void Box(float x0, float y0, float x1, float y1, Color c)
            {
                RoundRect(x0, y0, x1, y1, 0f, c);
            }

            public void Circle(float cx, float cy, float r, Color c)
            {
                for (int y = Mathf.FloorToInt(cy - r) - 1; y <= Mathf.CeilToInt(cy + r); y++)
                {
                    for (int x = Mathf.FloorToInt(cx - r) - 1; x <= Mathf.CeilToInt(cx + r); x++)
                    {
                        float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
                        float d = Mathf.Sqrt(dx * dx + dy * dy) - r;
                        if (d < 0.5f) Blend(x, y, c, Mathf.Clamp01(0.5f - d));
                    }
                }
            }

            public void Diamond(float cx, float cy, float rx, float ry, Color c)
            {
                Poly(c, new Vector2(cx, cy + ry), new Vector2(cx + rx, cy), new Vector2(cx, cy - ry), new Vector2(cx - rx, cy));
            }

            public void Poly(Color c, params Vector2[] pts)
            {
                float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
                foreach (var p in pts)
                {
                    minX = Mathf.Min(minX, p.x);
                    maxX = Mathf.Max(maxX, p.x);
                    minY = Mathf.Min(minY, p.y);
                    maxY = Mathf.Max(maxY, p.y);
                }
                for (int y = Mathf.FloorToInt(minY); y <= Mathf.CeilToInt(maxY); y++)
                {
                    for (int x = Mathf.FloorToInt(minX); x <= Mathf.CeilToInt(maxX); x++)
                    {
                        int hits = 0;
                        for (int sy = 0; sy < 2; sy++)
                            for (int sx = 0; sx < 2; sx++)
                                if (Inside(pts, x + 0.25f + sx * 0.5f, y + 0.25f + sy * 0.5f)) hits++;
                        if (hits > 0) Blend(x, y, c, hits / 4f);
                    }
                }
            }

            static bool Inside(Vector2[] pts, float x, float y)
            {
                bool inside = false;
                for (int i = 0, j = pts.Length - 1; i < pts.Length; j = i++)
                {
                    if (((pts[i].y > y) != (pts[j].y > y)) &&
                        (x < (pts[j].x - pts[i].x) * (y - pts[i].y) / (pts[j].y - pts[i].y) + pts[i].x))
                        inside = !inside;
                }
                return inside;
            }

            public Texture2D ToTexture()
            {
                var t = NewTexture(W, H);
                t.SetPixels(px);
                t.Apply();
                return t;
            }

            public Sprite ToSprite()
            {
                var t = ToTexture();
                return Sprite.Create(t, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), 100f);
            }
        }

        static Vector2[] ShieldShape(float cx, float y0, float w, float h)
        {
            return new[]
            {
                new Vector2(cx, y0 + h), new Vector2(cx + w / 2f, y0 + h * 0.84f), new Vector2(cx + w / 2f, y0 + h * 0.16f),
                new Vector2(cx, y0), new Vector2(cx - w / 2f, y0 + h * 0.16f), new Vector2(cx - w / 2f, y0 + h * 0.84f)
            };
        }

        static void Chevron(Painter p, float cx, float cy, float halfW, float thick, Color c, bool up)
        {
            float s = up ? 1f : -1f;
            float rise = halfW * 0.5f * s;
            p.Poly(c,
                new Vector2(cx - halfW, cy - rise), new Vector2(cx, cy), new Vector2(cx + halfW, cy - rise),
                new Vector2(cx + halfW, cy - rise + thick * s), new Vector2(cx, cy + thick * s), new Vector2(cx - halfW, cy - rise + thick * s));
        }

        static void PaintShield(Painter p, float cx, float y0, float w, float h)
        {
            p.Poly(Hex("1e0f0a"), ShieldShape(cx, y0, w, h));
            p.Poly(Hex("6b3f1f"), ShieldShape(cx, y0 + 7f, w - 14f, h - 14f));
            float my = y0 + h / 2f;
            p.Diamond(cx, my, w * 0.32f, h * 0.13f, Hex("b8322a"));
            p.Diamond(cx, my, w * 0.18f, h * 0.07f, Hex("f3e3bc"));
            p.Diamond(cx, my, w * 0.07f, h * 0.03f, Hex("1e0f0a"));
            for (int k = 0; k < 3; k++)
            {
                float d = h * (0.2f + k * 0.07f);
                Chevron(p, cx, my + d, w * 0.34f, h * 0.03f, Hex("f3e3bc"), true);
                Chevron(p, cx, my - d, w * 0.34f, h * 0.03f, Hex("f3e3bc"), false);
            }
        }

        static void PaintGlass(Painter p, float x0, float y0, float x1, float y1)
        {
            p.RoundRect(x0, y0, x1, y1, 8f, new Color(0.78f, 0.9f, 0.98f, 0.18f));
            Color edge = new Color(0.92f, 0.97f, 1f, 0.55f);
            p.Box(x0, y0, x0 + 4f, y1, edge);
            p.Box(x1 - 4f, y0, x1, y1, edge);
            p.Box(x0, y1 - 4f, x1, y1, edge);
            p.Box(x0 + 18f, y0 + 20f, x0 + 26f, y1 - 30f, new Color(1f, 1f, 1f, 0.25f));
        }

        // ---------- stand-in pictures ----------

        /// <summary>The explorer: a girl in a blue beanie and green jacket with a backpack and torch (facing right).</summary>
        public static Sprite StandInExplorer()
        {
            return Cache("explorer", () =>
            {
                var p = new Painter(160, 320);
                Color skin = Hex("e8b48f"), hair = Hex("7a4a2c"), beanie = Hex("3b5f7a"), jacket = Hex("3f5a32"),
                    trousers = Hex("7a4a2a"), bag = Hex("b08a55"), shoe = Hex("2b1d14");
                p.RoundRect(56, 6, 78, 112, 6, trousers);
                p.RoundRect(82, 6, 104, 112, 6, trousers);
                p.RoundRect(50, 0, 82, 16, 6, shoe);
                p.RoundRect(80, 0, 114, 16, 6, shoe);
                p.RoundRect(24, 116, 72, 232, 12, bag);
                p.Circle(38, 202, 6, Hex("c0392b"));
                p.Circle(52, 184, 6, Hex("2e7d5b"));
                p.Circle(38, 166, 6, Hex("2c6fb5"));
                p.RoundRect(50, 100, 114, 236, 20, jacket);
                p.RoundRect(96, 128, 118, 214, 9, Darker(jacket, 0.82f));
                p.Box(108, 118, 136, 132, Hex("3a3a3a"));
                p.Circle(138, 125, 6, Hex("ffe9a8"));
                p.Circle(110, 128, 9, skin);
                p.Box(74, 228, 92, 244, skin);
                p.RoundRect(52, 214, 110, 282, 22, hair);
                p.Circle(88, 262, 27, skin);
                p.Circle(100, 264, 3, Hex("2b1d14"));
                p.RoundRect(52, 270, 120, 314, 22, beanie);
                p.Box(52, 270, 120, 284, Darker(beanie, 0.8f));
                return p.ToSprite();
            });
        }

        /// <summary>The Museum Guardian: kind older guardian, dark green uniform, red and gold sash, lantern (facing left).</summary>
        public static Sprite StandInGuardian()
        {
            return Cache("guardian", () =>
            {
                var p = new Painter(180, 360);
                Color skin = Hex("d9a57c"), uniform = Hex("2f4a3a"), dark = Hex("2b2f2c"), grey = Hex("a4a09a");
                p.RoundRect(64, 6, 86, 140, 6, dark);
                p.RoundRect(92, 6, 114, 140, 6, dark);
                p.RoundRect(56, 0, 88, 16, 6, Hex("1c1c1c"));
                p.RoundRect(88, 0, 120, 16, 6, Hex("1c1c1c"));
                p.RoundRect(50, 126, 128, 272, 22, uniform);
                p.Poly(Hex("9c2f22"), new Vector2(54, 252), new Vector2(72, 266), new Vector2(128, 152), new Vector2(110, 138));
                p.Poly(Hex("e8b04a"), new Vector2(62, 252), new Vector2(68, 257), new Vector2(122, 150), new Vector2(116, 145));
                p.RoundRect(36, 150, 56, 240, 8, Darker(uniform, 0.82f));
                p.Box(42, 120, 50, 152, Hex("3a2418"));
                p.Circle(46, 112, 16, Hex("f2c15a"));
                p.Circle(46, 112, 9, Hex("fff1c8"));
                p.Box(78, 266, 98, 282, skin);
                p.RoundRect(58, 292, 120, 336, 18, grey);
                p.Circle(88, 304, 30, skin);
                p.Circle(74, 306, 3, Hex("2b1d14"));
                p.RoundRect(56, 326, 122, 346, 8, Darker(uniform, 0.9f));
                p.Box(46, 326, 80, 334, Darker(uniform, 0.7f));
                return p.ToSprite();
            });
        }

        public static Sprite StandInMap()
        {
            return Cache("map", () =>
            {
                var p = new Painter(260, 200);
                p.RoundRect(0, 0, 260, 200, 12, Hex("5a3a1e"));
                p.RoundRect(14, 14, 246, 186, 6, Hex("f1e2bf"));
                for (int i = 0; i < 9; i++) p.Circle(72 + i * 14, 100 + Mathf.Sin(i * 0.8f) * 12f, 3, Hex("8a6a44"));
                p.Diamond(60, 100, 30, 36, Hex("b8322a"));
                p.Diamond(60, 100, 14, 17, Hex("f3e3bc"));
                p.Poly(Hex("6b3f1f"), ShieldShape(200, 56, 44, 90));
                return p.ToSprite();
            });
        }

        public static Sprite StandInLabel()
        {
            return Cache("label", () =>
            {
                var p = new Painter(200, 260);
                p.RoundRect(60, 0, 140, 16, 6, Hex("3a2418"));
                p.Box(92, 10, 108, 150, Hex("4a2e1a"));
                p.RoundRect(10, 140, 190, 252, 10, Hex("f3e6cc"));
                p.Box(30, 216, 170, 224, Hex("8a6a44"));
                p.Box(30, 196, 150, 202, Hex("b49a72"));
                p.Box(30, 178, 160, 184, Hex("b49a72"));
                p.Box(30, 160, 120, 166, Hex("b49a72"));
                return p.ToSprite();
            });
        }

        public static Sprite StandInSwitch()
        {
            return Cache("switch", () =>
            {
                var p = new Painter(180, 240);
                p.RoundRect(20, 0, 160, 240, 18, Hex("c9a25a"));
                p.RoundRect(40, 40, 140, 200, 12, Hex("9a7a3e"));
                p.RoundRect(80, 110, 100, 214, 8, Hex("3a2418"));
                p.Circle(90, 214, 15, Hex("e8d29a"));
                return p.ToSprite();
            });
        }

        public static Sprite StandInJournal()
        {
            return Cache("journal", () =>
            {
                var p = new Painter(260, 300);
                Color wood = Hex("5a3a1e");
                p.RoundRect(70, 0, 190, 30, 8, wood);
                p.RoundRect(100, 24, 160, 200, 10, wood);
                p.RoundRect(50, 190, 210, 214, 8, Darker(wood, 0.8f));
                p.Poly(Hex("6b3a22"), new Vector2(36, 212), new Vector2(224, 212), new Vector2(212, 268), new Vector2(48, 268));
                p.RoundRect(56, 220, 204, 260, 6, Hex("f3e3bc"));
                p.Box(128, 218, 132, 262, Hex("6b3a22"));
                p.Box(150, 236, 196, 240, Hex("b49a72"));
                p.Box(64, 236, 116, 240, Hex("b49a72"));
                return p.ToSprite();
            });
        }

        public static Sprite StandInCasePua()
        {
            return Cache("casepua", () =>
            {
                var p = new Painter(300, 340);
                p.RoundRect(10, 0, 290, 60, 8, Hex("4a2e1a"));
                p.RoundRect(70, 76, 230, 196, 6, Hex("7a1f1a"));
                p.Diamond(150, 136, 44, 34, Hex("e8b04a"));
                p.Diamond(150, 136, 26, 20, Hex("1e0f0a"));
                p.Diamond(150, 136, 10, 8, Hex("f3e3bc"));
                for (int i = 0; i < 8; i++) p.Box(78 + i * 20, 66, 84 + i * 20, 78, Hex("f3e3bc"));
                PaintGlass(p, 24, 56, 276, 330);
                return p.ToSprite();
            });
        }

        public static Sprite StandInCaseTerabai()
        {
            return Cache("caseterabai", () =>
            {
                var p = new Painter(300, 430);
                p.RoundRect(10, 0, 290, 60, 8, Hex("4a2e1a"));
                PaintShield(p, 150, 74, 120, 330);
                PaintGlass(p, 24, 56, 276, 420);
                return p.ToSprite();
            });
        }

        public static Sprite StandInTerabai()
        {
            return Cache("terabai", () =>
            {
                var p = new Painter(420, 680);
                PaintShield(p, 210, 20, 260, 640);
                return p.ToSprite();
            });
        }

        public static Sprite StandInPillar()
        {
            return Cache("pillar", () =>
            {
                var p = new Painter(80, 600);
                p.RoundRect(12, 0, 68, 600, 6, Hex("3a2516"));
                p.Box(0, 0, 80, 40, Hex("2c1c10"));
                p.Box(0, 560, 80, 600, Hex("2c1c10"));
                p.Box(34, 44, 40, 556, Hex("4a3020"));
                return p.ToSprite();
            });
        }

        public static Sprite StandInDoor()
        {
            return Cache("door", () =>
            {
                var p = new Painter(520, 760);
                p.RoundRect(0, 0, 520, 760, 18, Hex("5e564d"));
                p.RoundRect(24, 24, 496, 736, 12, Hex("6d655c"));
                p.RoundRect(60, 60, 460, 700, 10, Hex("615a52"));
                p.Diamond(260, 380, 110, 150, Hex("7a7168"));
                p.Diamond(260, 380, 70, 100, Hex("575049"));
                p.Diamond(260, 380, 30, 44, Hex("c9a25a"));
                for (int k = 0; k < 3; k++)
                {
                    Chevron(p, 260, 600 + k * 28, 150, 12, Hex("575049"), true);
                    Chevron(p, 260, 160 - k * 28, 150, 12, Hex("575049"), false);
                }
                return p.ToSprite();
            });
        }

        /// <summary>Round medallion: woven diamond (Pua Kumbu) or shield (Terabai).</summary>
        public static Sprite StandInEmblem(bool shield)
        {
            return Cache(shield ? "emblemshield" : "emblemdiamond", () =>
            {
                var p = new Painter(260, 260);
                p.Circle(130, 130, 126, Hex("8a5a1c"));
                p.Circle(130, 130, 114, Hex("e8b04a"));
                p.Circle(130, 130, 92, Hex("7a1f1a"));
                if (shield)
                {
                    p.Poly(Hex("f3e3bc"), ShieldShape(130, 50, 72, 160));
                    p.Diamond(130, 130, 14, 22, Hex("7a1f1a"));
                }
                else
                {
                    p.Diamond(130, 130, 62, 62, Hex("f3e3bc"));
                    p.Diamond(130, 130, 36, 36, Hex("1e0f0a"));
                    p.Diamond(130, 130, 14, 14, Hex("e8b04a"));
                }
                return p.ToSprite();
            });
        }

        public static Sprite StandInMedal(string rank)
        {
            return Cache("medal" + rank, () =>
            {
                Color metal = rank == "Gold" ? Hex("e8b04a") : rank == "Silver" ? Hex("c9cdd3") : Hex("b9784a");
                var p = new Painter(300, 380);
                p.Poly(Hex("6e1f17"), new Vector2(70, 380), new Vector2(150, 380), new Vector2(190, 200), new Vector2(110, 200));
                p.Poly(Hex("9c2f22"), new Vector2(230, 380), new Vector2(150, 380), new Vector2(110, 200), new Vector2(190, 200));
                p.Circle(150, 150, 140, Darker(metal, 0.7f));
                p.Circle(150, 150, 124, metal);
                p.Circle(150, 150, 100, Darker(metal, 0.86f));
                p.Diamond(150, 150, 60, 72, metal);
                p.Diamond(150, 150, 28, 34, Hex("7a1f1a"));
                return p.ToSprite();
            });
        }

        /// <summary>The woven Pua Kumbu pattern used by the slide puzzle (when pua_motif is not added yet).</summary>
        public static Texture2D MotifTexture()
        {
            if (motif != null) return motif;
            int n = 660;
            var p = new Painter(n, n);
            Color red = Hex("7a1f1a"), gold = Hex("e8b04a"), black = Hex("1e0f0a"), cream = Hex("f3e3bc"), bright = Hex("b8322a");
            p.Fill(red);
            for (int i = 0; i < 11; i++)
            {
                float c = 30f + i * 60f;
                Vector2[] spots = { new Vector2(c, 30f), new Vector2(c, n - 30f), new Vector2(30f, c), new Vector2(n - 30f, c) };
                foreach (var s in spots)
                {
                    p.Diamond(s.x, s.y, 22f, 22f, i % 2 == 0 ? cream : black);
                    p.Diamond(s.x, s.y, 10f, 10f, bright);
                }
            }
            p.Poly(gold, new Vector2(60, 60), new Vector2(200, 60), new Vector2(60, 200));
            p.Poly(gold, new Vector2(n - 60, 60), new Vector2(n - 200, 60), new Vector2(n - 60, 200));
            p.Poly(gold, new Vector2(60, n - 60), new Vector2(200, n - 60), new Vector2(60, n - 200));
            p.Poly(gold, new Vector2(n - 60, n - 60), new Vector2(n - 200, n - 60), new Vector2(n - 60, n - 200));
            float m = n / 2f;
            p.Diamond(m, m, 250f, 250f, gold);
            p.Diamond(m, m, 200f, 200f, black);
            p.Diamond(m, m, 150f, 150f, bright);
            p.Diamond(m, m, 95f, 95f, cream);
            p.Diamond(m, m, 45f, 45f, black);
            p.Diamond(m, m, 18f, 18f, gold);
            Vector2[] hooks = { new Vector2(m - 180, m - 180), new Vector2(m + 180, m - 180), new Vector2(m - 180, m + 180), new Vector2(m + 180, m + 180) };
            foreach (var q in hooks)
            {
                p.Diamond(q.x, q.y, 34f, 34f, cream);
                p.Diamond(q.x, q.y, 16f, 16f, black);
            }
            motif = p.ToTexture();
            return motif;
        }

        public static Sprite MotifSprite()
        {
            var loadedMotif = Load("Art/Puzzles/pua_motif");
            if (loadedMotif != null) return loadedMotif;
            return Cache("motifsprite", () =>
            {
                var t = MotifTexture();
                return Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 100f);
            });
        }
    }
}
