using System;

namespace BannerlordAccess.Services
{
    /// <summary>
    /// Turns raw ARGB palette values into spoken color words. The appearance screen's
    /// hair/skin/tattoo palettes carry no names anywhere in game data — only colors —
    /// so the vocabulary here is tuned for character appearance: the brown/blonde/
    /// auburn region gets fine distinctions, the rest of the wheel plain color words.
    /// Pure and threshold-driven; the tests are the contract.
    /// </summary>
    public static class ColorNameClassifier
    {
        /// <summary>
        /// Names a palette entry, disambiguating duplicates: game palettes are gradient
        /// sample points, so several near-identical shades share a name — those become
        /// "black, shade 2 of 4" (in palette order); unique names stay plain.
        /// </summary>
        public static string DescribeWithinPalette(System.Collections.Generic.IReadOnlyList<uint> palette, int index)
        {
            if (palette == null || index < 0 || index >= palette.Count)
            {
                return string.Empty;
            }

            string name = Describe(palette[index]);
            int sameNamed = 0;
            int rank = 0;
            for (int i = 0; i < palette.Count; i++)
            {
                if (Describe(palette[i]) == name)
                {
                    sameNamed++;
                    if (i == index)
                    {
                        rank = sameNamed;
                    }
                }
            }

            return sameNamed <= 1 ? name : $"{name}, shade {rank} of {sameNamed}";
        }

        public static string Describe(uint argb)
        {
            float r = ((argb >> 16) & 0xFF) / 255f;
            float g = ((argb >> 8) & 0xFF) / 255f;
            float b = (argb & 0xFF) / 255f;

            float max = Math.Max(r, Math.Max(g, b));
            float min = Math.Min(r, Math.Min(g, b));
            float delta = max - min;
            float lightness = (max + min) / 2f;
            float saturation = delta <= 0f
                ? 0f
                : delta / (1f - Math.Abs(2f * lightness - 1f));

            float hue = 0f;
            if (delta > 0f)
            {
                if (max == r)
                {
                    hue = 60f * (((g - b) / delta) % 6f);
                }
                else if (max == g)
                {
                    hue = 60f * (((b - r) / delta) + 2f);
                }
                else
                {
                    hue = 60f * (((r - g) / delta) + 4f);
                }

                if (hue < 0f)
                {
                    hue += 360f;
                }
            }

            if (lightness < 0.09f)
            {
                return "black";
            }

            if (lightness > 0.92f && saturation < 0.15f)
            {
                return "white";
            }

            if (saturation < 0.12f)
            {
                return "gray";
            }

            // Reddish-brown before the plain red band: hair's auburn region.
            if (hue <= 25f && saturation >= 0.35f && lightness >= 0.2f && lightness <= 0.42f)
            {
                return "auburn";
            }

            if (hue < 15f || hue >= 345f)
            {
                return lightness > 0.75f ? "pink" : "red";
            }

            // Blonde sits astride the orange/yellow border; it outranks the brown bands.
            if (hue >= 38f && hue < 70f && lightness >= 0.55f && saturation >= 0.3f)
            {
                return "blonde";
            }

            if (hue < 45f)
            {
                if (saturation > 0.6f && lightness >= 0.3f && lightness <= 0.6f)
                {
                    return "orange";
                }

                if (lightness < 0.22f)
                {
                    return "dark brown";
                }

                if (lightness < 0.42f)
                {
                    return "brown";
                }

                return lightness < 0.6f ? "light brown" : "tan";
            }

            if (hue < 70f)
            {
                return "yellow";
            }

            if (hue < 160f)
            {
                return "green";
            }

            if (hue < 200f)
            {
                return "teal";
            }

            if (hue < 260f)
            {
                return "blue";
            }

            if (hue < 300f)
            {
                return "purple";
            }

            return "pink";
        }
    }
}
