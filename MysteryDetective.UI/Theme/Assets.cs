using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;

namespace MysteryDetective.UI
{
    // Loads pictures from the output folder (Images, Sprites).
    // Missing files never crash the game: Get() returns null and
    // the screens draw a placeholder instead.
    public static class Assets
    {
        private static Dictionary<string, Image> cache =
            new Dictionary<string, Image>();

        public static string BaseFolder
        {
            get { return AppDomain.CurrentDomain.BaseDirectory; }
        }

        public static string CasesFolder
        {
            get { return Path.Combine(BaseFolder, "Cases"); }
        }

        public static Image Get(string relativePath)
        {
            Image image;

            if (cache.TryGetValue(relativePath, out image))
                return image;

            image = null;
            string fullPath = Path.Combine(BaseFolder, relativePath);

            try
            {
                if (File.Exists(fullPath))
                {
                    // Copy into memory so the file is not locked
                    using (Image fromFile = Image.FromFile(fullPath))
                    {
                        image = new Bitmap(fromFile);
                    }
                }
            }
            catch (Exception)
            {
                image = null;
            }

            cache[relativePath] = image;
            return image;
        }

        public static Image MenuBackground()
        {
            return Get(Path.Combine("Images", "mainmenu_bg.jpeg"));
        }

        public static Image Paper()
        {
            return Get(Path.Combine("Images", "paper.png"));
        }

        public static Image Room(string roomId)
        {
            return Get(Path.Combine("Images", "Rooms", roomId + ".png"));
        }

        public static Image Suspect(string suspectId)
        {
            return Get(Path.Combine("Sprites", "Suspects", suspectId + ".png"));
        }

        public static Image Clue(string clueId)
        {
            return Get(Path.Combine("Sprites", "Clues", clueId + ".png"));
        }

        // Full-body character sprites, e.g. "detective_walk_3" or "S02_body"
        public static Image Character(string name)
        {
            return Get(Path.Combine("Sprites", "Characters", name + ".png"));
        }

        public static Image Icon(string name)
        {
            return Get(Path.Combine("Sprites", "Icons", name + ".png"));
        }

        public static string SoundPath(string name)
        {
            return Path.Combine(BaseFolder, "Sounds", name + ".wav");
        }

        // Draws an image to fill a rectangle, cropping the edges
        // so the picture is never stretched.
        public static void DrawCover(Graphics g, Image image, Rectangle target, int inset)
        {
            if (image == null)
                return;

            RectangleF source = new RectangleF(
                inset, inset, image.Width - inset * 2, image.Height - inset * 2);

            float targetRatio = (float)target.Width / target.Height;
            float sourceRatio = source.Width / source.Height;

            if (sourceRatio > targetRatio)
            {
                float newWidth = source.Height * targetRatio;
                source.X += (source.Width - newWidth) / 2;
                source.Width = newWidth;
            }
            else
            {
                float newHeight = source.Width / targetRatio;
                source.Y += (source.Height - newHeight) / 2;
                source.Height = newHeight;
            }

            g.DrawImage(image, target, source, GraphicsUnit.Pixel);
        }

        // Simple placeholder: dark box with a gold question mark
        public static void DrawPlaceholder(Graphics g, Rectangle target, string label)
        {
            using (SolidBrush back = new SolidBrush(Theme.SurfaceLight))
            using (Pen pen = new Pen(Theme.GoldDim))
            using (SolidBrush text = new SolidBrush(Theme.GoldDim))
            using (StringFormat center = new StringFormat())
            {
                center.Alignment = StringAlignment.Center;
                center.LineAlignment = StringAlignment.Center;

                g.FillRectangle(back, target);
                g.DrawRectangle(pen, target.X, target.Y, target.Width - 1, target.Height - 1);
                g.DrawString(string.IsNullOrEmpty(label) ? "?" : label,
                    Theme.Heading(14), text, target, center);
            }
        }
    }
}
