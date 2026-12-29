using System.Collections.Generic;
using UnityEngine;

namespace VelvetAce
{
    /// <summary>
    /// Procedurally paints every sprite the game uses (felt, chip, card back,
    /// rounded panels, shadows...) so the project has no external art dependencies.
    /// All generated sprites are cached by key for the lifetime of the play session.
    /// </summary>
    public static class UISprites
    {
        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        // ------------------------------------------------------------------ palette
        public static Color Hex(int rgb, float alpha = 1f)
        {
            return new Color(
                ((rgb >> 16) & 0xFF) / 255f,
                ((rgb >> 8) & 0xFF) / 255f,
                (rgb & 0xFF) / 255f,
                alpha);
        }

        public static readonly Color Gold = Hex(0xE6B95E);
        public static readonly Color GoldBright = Hex(0xF7D794);
        public static readonly Color GoldDeep = Hex(0xA97A38);
        public static readonly Color Cream = Hex(0xF6EAD1);
        public static readonly Color CreamDim = Hex(0xC7BBA3);
        public static readonly Color Ink = Hex(0x24180A);
        public static readonly Color FeltDark = Hex(0x0B3D2D);
        public static readonly Color PanelDark = Hex(0x0B1A17);
        public static readonly Color Danger = Hex(0xC94D55);

        // ------------------------------------------------------------------ public API
        public static Sprite Rounded(int radius)
        {
            string key = "rounded_" + radius;
            if (TryGet(key, out Sprite s)) return s;
            s = BuildRounded(radius, false, 0f);
            Cache[key] = s;
            return s;
        }

        public static Sprite RoundedStroke(int radius, float thickness = 2f)
        {
            string key = "stroke_" + radius + "_" + thickness.ToString("0.0");
            if (TryGet(key, out Sprite s)) return s;
            s = BuildRounded(radius, true, thickness);
            Cache[key] = s;
            return s;
        }

        public static Sprite SoftShadow(int radius, int blur)
        {
            string key = "shadow_" + radius + "_" + blur;
            if (TryGet(key, out Sprite s)) return s;
            s = BuildShadow(radius, blur);
            Cache[key] = s;
            return s;
        }

        public static Sprite Circle(int size = 128)
        {
            string key = "circle_" + size;
            if (TryGet(key, out Sprite s)) return s;
            s = BuildCircle(size);
            Cache[key] = s;
            return s;
        }

        public static Sprite Ring(int size = 128, float thickness = 5f)
        {
            string key = "ring_" + size + "_" + thickness.ToString("0.0");
            if (TryGet(key, out Sprite s)) return s;
            s = BuildRing(size, thickness);
            Cache[key] = s;
            return s;
        }

        public static Sprite Chip(string key, Color baseColor, Color stripe, Color rim)
        {
            string cacheKey = "chip_" + key;
            if (TryGet(cacheKey, out Sprite s)) return s;
            s = BuildChip(baseColor, stripe, rim);
            Cache[cacheKey] = s;
            return s;
        }

        public static Sprite Background()
        {
            const string key = "background";
            if (TryGet(key, out Sprite s)) return s;
            s = BuildBackground();
            Cache[key] = s;
            return s;
        }

        public static Sprite TopFade()
        {
            const string key = "topfade";
            if (TryGet(key, out Sprite s)) return s;
            s = BuildTopFade();
            Cache[key] = s;
            return s;
        }

        public static Sprite TableFelt()
        {
            const string key = "table_felt";
            if (TryGet(key, out Sprite s)) return s;
            s = BuildTableFelt();
            Cache[key] = s;
            return s;
        }

        public static Sprite CardBack()
        {
            const string key = "card_back";
            if (TryGet(key, out Sprite s)) return s;
            s = BuildCardBack();
            Cache[key] = s;
            return s;
        }

        // ------------------------------------------------------------------ helpers
        private static bool TryGet(string key, out Sprite sprite)
        {
            if (Cache.TryGetValue(key, out sprite) && sprite != null) return true;
            sprite = null;
            return false;
        }

        /// <summary>Signed distance to a rounded box. Negative inside.</summary>
        public static float RoundBox(float px, float py, float hx, float hy, float radius)
        {
            radius = Mathf.Min(radius, Mathf.Min(hx, hy));
            float qx = Mathf.Abs(px) - hx + radius;
            float qy = Mathf.Abs(py) - hy + radius;
            float ax = Mathf.Max(qx, 0f);
            float ay = Mathf.Max(qy, 0f);
            return Mathf.Sqrt(ax * ax + ay * ay) + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
        }

        private static float Band(float value, float center, float width)
        {
            return Mathf.Clamp01(1f - Mathf.Abs(value - center) / (width * 0.5f));
        }

        private static float Hash(int x, int y)
        {
            float n = Mathf.Sin(x * 12.9898f + y * 78.233f) * 43758.5453f;
            return n - Mathf.Floor(n);
        }

        private static float Smooth(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        private static Color Add(Color c, float r, float g, float b, float a = 0f)
        {
            c.r += r;
            c.g += g;
            c.b += b;
            c.a += a;
            return c;
        }

        private static Sprite MakeSprite(Texture2D tex, Vector4 border = default)
        {
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            tex.Apply(false, false);
            Sprite sprite = Sprite.Create(
                tex,
                new Rect(0f, 0f, tex.width, tex.height),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                border);
            sprite.name = tex.name;
            return sprite;
        }

        // ------------------------------------------------------------------ rounded boxes
        private static Sprite BuildRounded(int radius, bool stroke, float thickness)
        {
            int size = radius * 2 + 8;
            int borderPx = radius + 2;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = stroke ? "RoundedStroke_" + radius : "Rounded_" + radius
            };
            var pixels = new Color[size * size];
            float half = size * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px = x + 0.5f - half;
                    float py = y + 0.5f - half;
                    float d = RoundBox(px, py, half, half, radius);
                    float a;
                    if (stroke)
                    {
                        float inside = -d;
                        a = Mathf.Clamp01(Mathf.Min(inside, thickness - inside) + 0.5f);
                    }
                    else
                    {
                        a = Mathf.Clamp01(0.5f - d);
                    }

                    pixels[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }

            tex.SetPixels(pixels);
            float b = borderPx;
            return MakeSprite(tex, new Vector4(b, b, b, b));
        }

        private static Sprite BuildShadow(int radius, int blur)
        {
            int borderPx = radius + blur + 2;
            int size = borderPx * 2 + 2;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "Shadow_" + radius + "_" + blur };
            var pixels = new Color[size * size];
            float half = size * 0.5f;
            float shapeHalf = half - blur - 2f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px = x + 0.5f - half;
                    float py = y + 0.5f - half;
                    float d = RoundBox(px, py, shapeHalf, shapeHalf, radius);
                    float a;
                    if (d <= 0f) a = 1f;
                    else
                    {
                        float t = Mathf.Clamp01(1f - d / blur);
                        a = t * t * (3f - 2f * t);
                    }

                    pixels[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }

            tex.SetPixels(pixels);
            float b = borderPx;
            return MakeSprite(tex, new Vector4(b, b, b, b));
        }

        // ------------------------------------------------------------------ circles and rings
        private static Sprite BuildCircle(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "Circle_" + size };
            var pixels = new Color[size * size];
            float half = size * 0.5f;
            float radius = half - 1.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px = x + 0.5f - half;
                    float py = y + 0.5f - half;
                    float d = Mathf.Sqrt(px * px + py * py) - radius;
                    float a = Mathf.Clamp01(0.5f - d);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }

            tex.SetPixels(pixels);
            return MakeSprite(tex);
        }

        private static Sprite BuildRing(int size, float thickness)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "Ring_" + size + "_" + thickness };
            var pixels = new Color[size * size];
            float half = size * 0.5f;
            float radius = half - 1.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px = x + 0.5f - half;
                    float py = y + 0.5f - half;
                    float dist = Mathf.Sqrt(px * px + py * py);
                    float d = Mathf.Abs(dist - (radius - thickness * 0.5f)) - thickness * 0.5f;
                    float a = Mathf.Clamp01(0.5f - d);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }

            tex.SetPixels(pixels);
            return MakeSprite(tex);
        }

        // ------------------------------------------------------------------ poker chip
        private static Sprite BuildChip(Color baseColor, Color stripe, Color rim)
        {
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "Chip" };
            var pixels = new Color[size * size];
            float half = size * 0.5f;
            const float radius = 60.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - half;
                    float dy = y + 0.5f - half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(radius - r + 0.5f);
                    if (alpha <= 0f)
                    {
                        pixels[y * size + x] = new Color(0f, 0f, 0f, 0f);
                        continue;
                    }

                    float rn = r / radius;
                    float light = (-dx * 0.45f + dy * 0.75f) / radius; // brighter toward top-left
                    float angle = Mathf.Atan2(dy, dx) / (Mathf.PI * 2f);
                    if (angle < 0f) angle += 1f;

                    Color c;
                    if (rn > 0.955f)
                    {
                        c = rim * 0.55f;
                    }
                    else if (rn > 0.875f)
                    {
                        float seg = angle * 8f;
                        float f = seg - Mathf.Floor(seg);
                        bool isStripe = f > 0.22f && f < 0.78f;
                        c = isStripe ? stripe : rim;
                        c *= 0.92f + 0.16f * light;
                    }
                    else if (rn > 0.80f)
                    {
                        c = rim * 0.72f;
                    }
                    else if (rn > 0.755f)
                    {
                        c = baseColor * 1.12f;
                    }
                    else if (rn > 0.42f)
                    {
                        float t = (rn - 0.42f) / (0.755f - 0.42f);
                        c = Color.Lerp(baseColor * 1.06f, baseColor * 0.86f, t);
                        c *= 0.94f + 0.14f * light;
                    }
                    else
                    {
                        c = baseColor * 0.78f;
                    }

                    // Inner ring detail on the center disc.
                    float innerRing = Band(rn, 0.49f, 0.05f);
                    c = Color.Lerp(c, baseColor * 1.22f, innerRing * 0.35f);
                    c.a = alpha;
                    pixels[y * size + x] = c;
                }
            }

            tex.SetPixels(pixels);
            return MakeSprite(tex);
        }

        // ------------------------------------------------------------------ background
        private static Sprite BuildBackground()
        {
            const int w = 640, h = 360;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = "Background" };
            var pixels = new Color[w * h];

            Color bottom = Hex(0x04100F);
            Color top = Hex(0x0C2623);

            for (int y = 0; y < h; y++)
            {
                float v = (y + 0.5f) / h;
                float vy = (v - 0.5f) * 2f;
                for (int x = 0; x < w; x++)
                {
                    float u = ((x + 0.5f) / w - 0.5f) * 2f;
                    Color c = Color.Lerp(bottom, top, Smooth(v));

                    // Soft emerald wash around the table.
                    float glow = Mathf.Exp(-(u * u * 1.15f + (vy - 0.02f) * (vy - 0.02f) * 2.0f));
                    c = Add(c, 0.020f * glow, 0.085f * glow, 0.072f * glow);

                    // Warm lamp glow from the upper left.
                    float warm = Mathf.Exp(-((u + 0.72f) * (u + 0.72f) / 0.20f + (vy - 0.68f) * (vy - 0.68f) / 0.16f));
                    c = Add(c, 0.115f * warm, 0.070f * warm, 0.028f * warm);

                    // Cool accent from the upper right.
                    float cool = Mathf.Exp(-((u - 0.82f) * (u - 0.82f) / 0.28f + (vy - 0.58f) * (vy - 0.58f) / 0.28f));
                    c = Add(c, 0.012f * cool, 0.060f * cool, 0.062f * cool);

                    // Blurred bokeh lights.
                    c = AddBokeh(c, u, vy, -0.82f, 0.72f, 0.11f, 0.16f, 0.11f, 0.045f);
                    c = AddBokeh(c, u, vy, -0.58f, 0.86f, 0.055f, 0.22f, 0.15f, 0.055f);
                    c = AddBokeh(c, u, vy, 0.88f, 0.66f, 0.10f, 0.04f, 0.14f, 0.13f);
                    c = AddBokeh(c, u, vy, 0.66f, 0.88f, 0.04f, 0.10f, 0.15f, 0.15f);
                    c = AddBokeh(c, u, vy, -0.92f, 0.22f, 0.075f, 0.10f, 0.11f, 0.07f);
                    c = AddBokeh(c, u, vy, 0.94f, 0.16f, 0.06f, 0.05f, 0.11f, 0.10f);

                    // Vignette.
                    float r = Mathf.Sqrt(u * u * 0.55f + vy * vy * 0.75f);
                    float vig = Smooth((r - 0.55f) / 0.8f);
                    c = Color.Lerp(c, Hex(0x020908), vig * 0.72f);

                    // Fine dithering to avoid banding in the dark gradients.
                    float n = (Hash(x, y) - 0.5f) * 0.012f;
                    c = Add(c, n, n, n);
                    c.a = 1f;
                    pixels[y * w + x] = c;
                }
            }

            tex.SetPixels(pixels);
            return MakeSprite(tex);
        }

        private static Color AddBokeh(Color c, float u, float v, float cu, float cv, float radius, float r, float g, float b)
        {
            float dx = (u - cu) / radius;
            float dy = (v - cv) / radius;
            float d = dx * dx + dy * dy;
            if (d > 1f) return c;
            float fall = Mathf.Exp(-d * 3.4f) * (1f - d);
            return Add(c, r * fall * 0.55f, g * fall * 0.55f, b * fall * 0.55f);
        }

        private static Sprite BuildTopFade()
        {
            const int w = 4, h = 96;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = "TopFade" };
            var pixels = new Color[w * h];
            Color dark = Hex(0x030D0B);
            for (int y = 0; y < h; y++)
            {
                float t = y / (float)(h - 1); // 1 at top of screen
                float a = Mathf.Pow(Smooth(t), 1.25f) * 0.94f;
                for (int x = 0; x < w; x++)
                {
                    pixels[y * w + x] = new Color(dark.r, dark.g, dark.b, a);
                }
            }

            tex.SetPixels(pixels);
            return MakeSprite(tex);
        }

        // ------------------------------------------------------------------ poker table
        private static Sprite BuildTableFelt()
        {
            const int w = 1080, h = 540;
            const float rOuter = 190f;
            const float railWidth = 43f;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = "TableFelt" };
            var pixels = new Color[w * h];
            float halfW = w * 0.5f;
            float halfH = h * 0.5f;

            Color railDark = Hex(0x1D0F0A);
            Color railLight = Hex(0x6B4228);
            Color railEdge = Hex(0x090403);
            Color railBevel = Hex(0xC89258);
            Color feltCenter = Hex(0x1D7C5B);
            Color feltMid = Hex(0x0F5C42);
            Color feltEdge = Hex(0x073726);
            Color feltShadow = Hex(0x03120D);
            Color goldDark = Hex(0x8E6936);
            Color goldLight = Hex(0xF0D08E);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float px = x + 0.5f - halfW;
                    float py = y + 0.5f - halfH;
                    float d = RoundBox(px, py, halfW - 0.5f, halfH - 0.5f, rOuter);
                    float alpha = Mathf.Clamp01(0.5f - d);
                    if (alpha <= 0f)
                    {
                        pixels[y * w + x] = new Color(0f, 0f, 0f, 0f);
                        continue;
                    }

                    float inD = -d;
                    float nx = px / halfW;
                    float ny = py / halfH;
                    Color c;

                    if (inD < railWidth)
                    {
                        // Dark polished wood / leather rail with a soft bevel.
                        float grainWave = Mathf.Sin(px * 0.055f + Mathf.Sin(py * 0.031f) * 2.2f + py * 0.013f) * 0.5f + 0.5f;
                        float grainFine = Hash(x / 2, y);
                        float railT = Mathf.Clamp01(0.48f + 0.33f * ny - 0.11f * nx + 0.09f * (grainWave - 0.5f) + 0.05f * (grainFine - 0.5f));
                        Color rail = Color.Lerp(railDark, railLight, railT);

                        float bevel = Mathf.Exp(-Mathf.Pow((inD - 9f) / 4.2f, 2f));
                        rail = Color.Lerp(rail, railBevel, bevel * 0.34f);

                        // Rounded outer edge catches the light, then falls to a dark rim.
                        float edge = Smooth(inD / 3.2f);
                        rail = Color.Lerp(railEdge, rail, edge);

                        // Soft inner bevel where the cushion meets the felt.
                        if (inD > 33f)
                        {
                            float t = Mathf.Clamp01((inD - 33f) / 10f);
                            rail = Color.Lerp(rail, Hex(0x120906), t * 0.72f);
                        }

                        float band = Band(inD, 40.6f, 2.8f) + Band(inD, 5.6f, 1.5f) * 0.5f;
                        Color gold = Color.Lerp(goldDark, goldLight, Mathf.Clamp01(0.52f + 0.34f * ny - 0.14f * nx));
                        c = Color.Lerp(rail, gold, Mathf.Clamp01(band));
                    }
                    else
                    {
                        // Deep green felt with an overhead spotlight and a soft inner shadow.
                        float radial = Mathf.Sqrt(nx * nx * 0.68f + ny * ny * 0.78f);
                        float t = Mathf.Clamp01((radial - 0.04f) / 1.02f);
                        c = t < 0.56f
                            ? Color.Lerp(feltCenter, feltMid, t / 0.56f)
                            : Color.Lerp(feltMid, feltEdge, (t - 0.56f) / 0.44f);

                        float spot = Mathf.Exp(-(((px + 35f) / 440f) * ((px + 35f) / 440f) + ((py - 15f) / 255f) * ((py - 15f) / 255f)));
                        c = Add(c, 0.045f * spot, 0.155f * spot, 0.10f * spot);

                        float sheen = Mathf.Exp(-(nx * nx * 2.0f + ny * ny * 2.6f));
                        c = Add(c, 0.022f * sheen, 0.070f * sheen, 0.042f * sheen);

                        // Felt fibres and weave.
                        float n = Hash(x, y) - 0.5f;
                        float weave = Mathf.Sin(x * 2.15f) * Mathf.Sin(y * 2.15f) * 0.006f;
                        c = Add(c, n * 0.045f, n * 0.052f, n * 0.045f);
                        c = Add(c, weave, weave, weave);

                        // Shadow cast by the padded rail.
                        float sh = 1f - Smooth((inD - railWidth) / 62f);
                        c = Color.Lerp(c, feltShadow, sh * 0.56f);

                        // Dark lip and a delicate gold pinline on the felt.
                        float lip = 1f - Smooth((inD - railWidth) / 5f);
                        c = Color.Lerp(c, Hex(0x020A07), lip * 0.5f);
                        float fil = Band(inD, 61f, 1.6f);
                        c = Color.Lerp(c, Hex(0xD6B272), fil * 0.24f);
                    }

                    c.a = alpha;
                    pixels[y * w + x] = c;
                }
            }

            tex.SetPixels(pixels);
            return MakeSprite(tex);
        }

        // ------------------------------------------------------------------ card back
        private static Sprite BuildCardBack()
        {
            const int w = 140, h = 196;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = "CardBack" };
            var pixels = new Color[w * h];
            float halfW = w * 0.5f;
            float halfH = h * 0.5f;

            Color cream = Hex(0xF1E2C2);
            Color creamDark = Hex(0xD8C196);
            Color dark = Hex(0x3A0D17);
            Color gold = Hex(0xD8AE64);
            Color crimsonCenter = Hex(0x922B3D);
            Color crimsonEdge = Hex(0x571321);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float px = x + 0.5f - halfW;
                    float py = y + 0.5f - halfH;
                    float d = RoundBox(px, py, halfW - 0.5f, halfH - 0.5f, 13f);
                    float alpha = Mathf.Clamp01(0.5f - d);
                    if (alpha <= 0f)
                    {
                        pixels[y * w + x] = new Color(0f, 0f, 0f, 0f);
                        continue;
                    }

                    float inD = -d;
                    Color c;
                    if (inD < 3.6f)
                    {
                        c = Color.Lerp(cream, creamDark, Mathf.Clamp01(inD / 3.6f));
                    }
                    else if (inD < 5.0f)
                    {
                        c = dark;
                    }
                    else if (inD < 7.0f)
                    {
                        c = gold;
                    }
                    else if (inD < 8.6f)
                    {
                        c = dark;
                    }
                    else
                    {
                        float rad = Mathf.Sqrt(px * px / (halfW * halfW) + py * py / (halfH * halfH));
                        c = Color.Lerp(crimsonCenter, crimsonEdge, Smooth((rad - 0.1f) / 0.9f));

                        // Fine woven diamond lattice.
                        float u = (px + py) / 15f;
                        float v = (px - py) / 15f;
                        float lu = Mathf.Abs(Mathf.Sin(u * Mathf.PI));
                        float lv = Mathf.Abs(Mathf.Sin(v * Mathf.PI));
                        float lineU = 1f - Smooth(lu / 0.16f);
                        float lineV = 1f - Smooth(lv / 0.16f);
                        float lattice = Mathf.Max(lineU, lineV);
                        c = Color.Lerp(c, gold, lattice * 0.17f);

                        // Small diamond accents in the middle of each lattice cell.
                        float du = Mathf.Abs(u - Mathf.Floor(u) - 0.5f);
                        float dv = Mathf.Abs(v - Mathf.Floor(v) - 0.5f);
                        float diamond = du + dv;
                        if (diamond < 0.10f)
                        {
                            c = Color.Lerp(c, Hex(0xE9C987), (1f - diamond / 0.10f) * 0.45f);
                        }

                        // Center medallion (a spade graphic is overlaid in the UI).
                        float rPix = Mathf.Sqrt(px * px + py * py);
                        if (rPix < 30f)
                        {
                            c = Color.Lerp(Hex(0x42101C), Hex(0x7A1F30), Smooth((30f - rPix) / 30f) * 0.65f);
                        }

                        float rings = Band(rPix, 32.5f, 3.6f) + Band(rPix, 26.5f, 1.5f) * 0.55f;
                        c = Color.Lerp(c, gold, Mathf.Clamp01(rings));

                        // Subtle inner vignette.
                        c = Color.Lerp(c, Hex(0x2C0911), Smooth((inD - 10f) / 6f) * 0.0f);
                    }

                    c.a = alpha;
                    pixels[y * w + x] = c;
                }
            }

            tex.SetPixels(pixels);
            return MakeSprite(tex);
        }
    }
}
