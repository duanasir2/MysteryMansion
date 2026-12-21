using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace MysteryDetective.UI
{
    // Colours, fonts and drawing helpers shared by every screen,
    // so the whole game has one consistent look.
    public static class Theme
    {
        // ---------- Colours ----------
        public static readonly Color Background = Color.FromArgb(10, 14, 22);
        public static readonly Color Surface = Color.FromArgb(17, 23, 35);
        public static readonly Color SurfaceLight = Color.FromArgb(28, 37, 54);
        public static readonly Color SurfaceHover = Color.FromArgb(38, 50, 72);

        public static readonly Color Gold = Color.FromArgb(212, 178, 110);
        public static readonly Color GoldBright = Color.FromArgb(244, 214, 146);
        public static readonly Color GoldDim = Color.FromArgb(118, 98, 64);

        public static readonly Color Burgundy = Color.FromArgb(118, 22, 38);
        public static readonly Color BurgundyLight = Color.FromArgb(158, 36, 54);
        public static readonly Color BurgundyDark = Color.FromArgb(72, 12, 24);

        public static readonly Color Text = Color.FromArgb(236, 228, 212);
        public static readonly Color TextMuted = Color.FromArgb(146, 152, 166);
        public static readonly Color TextDark = Color.FromArgb(52, 38, 26);

        public static readonly Color Teal = Color.FromArgb(96, 182, 192);
        public static readonly Color Success = Color.FromArgb(116, 186, 128);
        public static readonly Color Warning = Color.FromArgb(226, 154, 84);
        public static readonly Color Lavender = Color.FromArgb(170, 140, 220);

        public static readonly Color Paper = Color.FromArgb(224, 210, 178);
        public static readonly Color PaperDark = Color.FromArgb(196, 178, 140);
        public static readonly Color Ink = Color.FromArgb(40, 34, 56);

        // ---------- Fonts ----------
        // Each font lists a preferred family and fallbacks. The first
        // one installed on the computer is used.
        private static readonly string[] SerifFamilies =
            { "Georgia", "Palatino Linotype", "Cambria", "Times New Roman" };

        private static readonly string[] SansFamilies =
            { "Segoe UI", "Tahoma", "Arial" };

        private static readonly string[] HandFamilies =
            { "Segoe Print", "Ink Free", "Georgia" };

        private static Dictionary<string, Font> fontCache =
            new Dictionary<string, Font>();

        private static HashSet<string> installed;

        public static Font Title(float size)
        {
            return GetFont(SerifFamilies, size, FontStyle.Bold);
        }

        public static Font Heading(float size)
        {
            return GetFont(SerifFamilies, size, FontStyle.Bold);
        }

        public static Font Serif(float size)
        {
            return GetFont(SerifFamilies, size, FontStyle.Regular);
        }

        public static Font SerifItalic(float size)
        {
            return GetFont(SerifFamilies, size, FontStyle.Italic);
        }

        public static Font Body(float size)
        {
            return GetFont(SansFamilies, size, FontStyle.Regular);
        }

        public static Font BodyBold(float size)
        {
            return GetFont(SansFamilies, size, FontStyle.Bold);
        }

        public static Font Notebook(float size)
        {
            return GetFont(HandFamilies, size, FontStyle.Regular);
        }

        private static Font GetFont(string[] families, float size, FontStyle style)
        {
            string family = FirstInstalled(families);
            string key = family + "|" + size + "|" + style;

            Font font;

            if (!fontCache.TryGetValue(key, out font))
            {
                font = new Font(family, size, style, GraphicsUnit.Point);
                fontCache[key] = font;
            }

            return font;
        }

        private static string FirstInstalled(string[] families)
        {
            if (installed == null)
            {
                installed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                using (InstalledFontCollection collection = new InstalledFontCollection())
                {
                    foreach (FontFamily f in collection.Families)
                    {
                        installed.Add(f.Name);
                    }
                }
            }

            foreach (string name in families)
            {
                if (installed.Contains(name))
                    return name;
            }

            return FontFamily.GenericSerif.Name;
        }

        // ---------- Drawing helpers ----------

        // TextRenderer treats "&" as a keyboard-shortcut marker and hides it.
        // These wrappers add NoPrefix so text like "Navigation & Routes" shows correctly.
        public static void DrawText(IDeviceContext g, string text, Font font, Point point, Color color)
        {
            TextRenderer.DrawText(g, text, font, point, color, TextFormatFlags.NoPrefix);
        }

        public static void DrawText(IDeviceContext g, string text, Font font, Point point, Color color, TextFormatFlags flags)
        {
            TextRenderer.DrawText(g, text, font, point, color, flags | TextFormatFlags.NoPrefix);
        }

        public static void DrawText(IDeviceContext g, string text, Font font, Rectangle bounds, Color color)
        {
            TextRenderer.DrawText(g, text, font, bounds, color, TextFormatFlags.NoPrefix);
        }

        public static void DrawText(IDeviceContext g, string text, Font font, Rectangle bounds, Color color, TextFormatFlags flags)
        {
            TextRenderer.DrawText(g, text, font, bounds, color, flags | TextFormatFlags.NoPrefix);
        }

        public static GraphicsPath RoundedRect(RectangleF r, float radius)
        {
            GraphicsPath path = new GraphicsPath();

            float d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));

            if (d <= 0.5f)
            {
                path.AddRectangle(r);
                return path;
            }

            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();

            return path;
        }

        public static void PrepareGraphics(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        }

        // Dark card with a thin gold frame
        public static void DrawCard(Graphics g, Rectangle bounds, int radius, bool highlighted)
        {
            RectangleF r = new RectangleF(
                bounds.X + 0.5f, bounds.Y + 0.5f, bounds.Width - 1, bounds.Height - 1);

            using (GraphicsPath path = RoundedRect(r, radius))
            using (LinearGradientBrush brush = new LinearGradientBrush(
                bounds, SurfaceLight, Surface, LinearGradientMode.Vertical))
            using (Pen border = new Pen(highlighted ? Gold : Color.FromArgb(150, GoldDim), 1f))
            {
                g.FillPath(brush, path);
                g.DrawPath(border, path);
            }
        }

        // Thin gold line with a small diamond in the middle
        public static void DrawOrnament(Graphics g, float centerX, float y, float width, Color color)
        {
            using (Pen pen = new Pen(Color.FromArgb(170, color), 1f))
            using (SolidBrush brush = new SolidBrush(color))
            {
                g.DrawLine(pen, centerX - width / 2, y, centerX - 8, y);
                g.DrawLine(pen, centerX + 8, y, centerX + width / 2, y);

                PointF[] diamond =
                {
                    new PointF(centerX, y - 4), new PointF(centerX + 4, y),
                    new PointF(centerX, y + 4), new PointF(centerX - 4, y)
                };

                g.FillPolygon(brush, diamond);
            }
        }

        // Letter-spaced capital text, e.g. "E V I D E N C E"
        public static string Spaced(string text)
        {
            if (string.IsNullOrEmpty(text))
                return text;

            char[] letters = text.ToUpper().ToCharArray();
            return string.Join(" ", Array.ConvertAll(letters, c => c.ToString()));
        }

        public static string FormatTime(int seconds)
        {
            TimeSpan t = TimeSpan.FromSeconds(seconds);

            if (t.TotalHours >= 1)
                return string.Format("{0}:{1:00}:{2:00}", (int)t.TotalHours, t.Minutes, t.Seconds);

            return string.Format("{0:00}:{1:00}", t.Minutes, t.Seconds);
        }

        public static Color Blend(Color a, Color b, float amount)
        {
            amount = Math.Max(0, Math.Min(1, amount));

            return Color.FromArgb(
                (int)(a.A + (b.A - a.A) * amount),
                (int)(a.R + (b.R - a.R) * amount),
                (int)(a.G + (b.G - a.G) * amount),
                (int)(a.B + (b.B - a.B) * amount));
        }
    }
}
