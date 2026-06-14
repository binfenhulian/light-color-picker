using System;
using System.Drawing;
using System.Globalization;

namespace LightColorPicker
{
    // Color formatting + parsing helpers (HEX / RGB / HSL). C# 5 compatible.
    internal static class ColorUtils
    {
        public const string FormatHex = "HEX";
        public const string FormatRgb = "RGB";
        public const string FormatHsl = "HSL";

        public static string ToHex(Color c)
        {
            return string.Format("#{0:X2}{1:X2}{2:X2}", c.R, c.G, c.B);
        }

        public static string ToRgb(Color c)
        {
            return string.Format("rgb({0}, {1}, {2})", c.R, c.G, c.B);
        }

        public static string ToHsl(Color c)
        {
            double h, s, l;
            RgbToHsl(c, out h, out s, out l);
            return string.Format("hsl({0}, {1}%, {2}%)",
                (int)Math.Round(h),
                (int)Math.Round(s * 100.0),
                (int)Math.Round(l * 100.0));
        }

        public static string Format(Color c, string fmt)
        {
            if (fmt == FormatRgb) return ToRgb(c);
            if (fmt == FormatHsl) return ToHsl(c);
            return ToHex(c);
        }

        public static void RgbToHsl(Color c, out double h, out double s, out double l)
        {
            double r = c.R / 255.0;
            double g = c.G / 255.0;
            double b = c.B / 255.0;

            double max = Math.Max(r, Math.Max(g, b));
            double min = Math.Min(r, Math.Min(g, b));
            double d = max - min;

            l = (max + min) / 2.0;

            if (d == 0.0)
            {
                h = 0.0;
                s = 0.0;
                return;
            }

            s = l > 0.5 ? d / (2.0 - max - min) : d / (max + min);

            if (max == r)
                h = ((g - b) / d) + (g < b ? 6.0 : 0.0);
            else if (max == g)
                h = ((b - r) / d) + 2.0;
            else
                h = ((r - g) / d) + 4.0;

            h *= 60.0;
        }

        public static string ToHex(Color c, bool unused) { return ToHex(c); }

        // Parses "#RRGGBB" back to a Color. Returns false on bad input.
        public static bool TryParseHex(string s, out Color color)
        {
            color = Color.Black;
            if (string.IsNullOrEmpty(s)) return false;
            s = s.Trim();
            if (s.StartsWith("#")) s = s.Substring(1);
            if (s.Length != 6) return false;
            int rgb;
            if (!int.TryParse(s, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out rgb))
                return false;
            int r = (rgb >> 16) & 0xFF;
            int g = (rgb >> 8) & 0xFF;
            int b = rgb & 0xFF;
            color = Color.FromArgb(r, g, b);
            return true;
        }
    }
}
