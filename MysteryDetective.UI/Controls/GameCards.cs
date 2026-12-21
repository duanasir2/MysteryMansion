using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;
using MysteryDetective.Core.Models;

namespace MysteryDetective.UI
{
    // Portrait card for one suspect on the dashboard
    public class SuspectCard : Control
    {
        private bool hovering;

        public SuspectData Suspect { get; private set; }
        public bool Interrogated { get; set; }
        public bool Selected { get; set; }
        public bool ShowStatus { get; set; }

        public SuspectCard(SuspectData suspect)
        {
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.SupportsTransparentBackColor, true);

            Suspect = suspect;
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            ShowStatus = true;
            Size = new Size(124, 172);
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            hovering = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            hovering = false;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.PrepareGraphics(g);

            bool lit = hovering || Selected;
            RectangleF card = new RectangleF(1, 1, Width - 3, Height - 3);

            if (Selected)
            {
                using (GraphicsPath glowPath = Theme.RoundedRect(RectangleF.Inflate(card, 1, 1), 8))
                using (Pen glow = new Pen(Color.FromArgb(120, Theme.GoldBright), 4f))
                {
                    g.DrawPath(glow, glowPath);
                }
            }

            using (GraphicsPath path = Theme.RoundedRect(card, 7))
            using (LinearGradientBrush fill = new LinearGradientBrush(
                card, lit ? Theme.SurfaceHover : Theme.SurfaceLight, Theme.Surface, LinearGradientMode.Vertical))
            {
                g.FillPath(fill, path);
            }

            // portrait (top part of the image)
            Rectangle portrait = new Rectangle(6, 6, Width - 12, Height - 62);
            Image image = Assets.Suspect(Suspect.Id);

            using (GraphicsPath clip = Theme.RoundedRect(portrait, 5))
            {
                g.SetClip(clip);

                if (image != null)
                {
                    float scale = (float)portrait.Width / (image.Width - 30);
                    RectangleF src = new RectangleF(15, 15, image.Width - 30, portrait.Height / scale);
                    g.DrawImage(image, portrait, src, GraphicsUnit.Pixel);
                }
                else
                {
                    Assets.DrawPlaceholder(g, portrait, Suspect.Name.Substring(0, 1));
                }

                g.ResetClip();
            }

            Theme.DrawText(g, Suspect.Name, Theme.Heading(9.5f),
                new Rectangle(4, Height - 54, Width - 8, 18), lit ? Theme.GoldBright : Theme.Text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.EndEllipsis);

            Theme.DrawText(g, Suspect.Role ?? "", Theme.Body(7.5f),
                new Rectangle(4, Height - 36, Width - 8, 14), Theme.TextMuted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.EndEllipsis);

            if (ShowStatus)
            {
                string status = Interrogated ? "✓ QUESTIONED" : "INTERROGATE";
                Color chip = Interrogated ? Color.FromArgb(40, 70, 52) : Theme.Burgundy;
                RectangleF chipRect = new RectangleF(14, Height - 20, Width - 28, 15);

                using (GraphicsPath chipPath = Theme.RoundedRect(chipRect, 7))
                using (SolidBrush chipBrush = new SolidBrush(chip))
                {
                    g.FillPath(chipBrush, chipPath);
                }

                Theme.DrawText(g, status, Theme.BodyBold(6.8f), Rectangle.Round(chipRect),
                    Interrogated ? Theme.Success : Theme.GoldBright,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            }

            using (GraphicsPath path = Theme.RoundedRect(card, 7))
            using (Pen border = new Pen(lit ? Theme.Gold : Color.FromArgb(140, Theme.GoldDim), lit ? 1.5f : 1f))
            {
                g.DrawPath(border, path);
            }
        }
    }

    // One clue in the room panel or the accusation screen
    public class EvidenceItem : Control
    {
        private bool hovering;

        public ClueData Clue { get; private set; }
        public string ActionText { get; set; }
        public bool Selected { get; set; }
        public bool Selectable { get; set; }

        public EvidenceItem(ClueData clue)
        {
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.SupportsTransparentBackColor, true);

            Clue = clue;
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            Size = new Size(250, 54);
            ActionText = "Examine & collect";
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            hovering = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            hovering = false;
            Invalidate();
        }

        protected override void OnClick(EventArgs e)
        {
            if (Selectable)
            {
                Selected = !Selected;
                AudioManager.PlaySfx("click");
                Invalidate();
            }

            base.OnClick(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.PrepareGraphics(g);

            bool lit = hovering || Selected;
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);

            using (GraphicsPath path = Theme.RoundedRect(r, 6))
            using (LinearGradientBrush fill = new LinearGradientBrush(r,
                Selected ? Color.FromArgb(92, 24, 36) : (lit ? Theme.SurfaceHover : Theme.SurfaceLight),
                Selected ? Theme.BurgundyDark : Theme.Surface, LinearGradientMode.Vertical))
            using (Pen border = new Pen(lit ? Theme.Gold : Color.FromArgb(140, Theme.GoldDim), Selected ? 1.8f : 1f))
            {
                g.FillPath(fill, path);
                g.DrawPath(border, path);
            }

            int iconSize = Height - 14;
            Image icon = Assets.Clue(Clue.Id);

            if (icon != null)
                g.DrawImage(icon, new Rectangle(8, 7, iconSize, iconSize));

            int textX = iconSize + 16;

            Theme.DrawText(g, Clue.Name, Theme.Heading(10f),
                new Rectangle(textX, 8, Width - textX - 8, 20), lit ? Theme.GoldBright : Theme.Text,
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);

            string action = Selectable
                ? (Selected ? "✓ Presented as evidence" : "Click to present")
                : ActionText;

            Theme.DrawText(g, action, Theme.Body(8f),
                new Rectangle(textX, 29, Width - textX - 8, 16), Selected ? Theme.GoldBright : Theme.TextMuted,
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
        }
    }

    // Small round portrait used in the dashboard's suspect strip
    public class SuspectChip : Control
    {
        private bool hovering;

        public SuspectData Suspect { get; private set; }
        public bool Interrogated { get; set; }
        public string RoomName { get; set; }

        public SuspectChip(SuspectData suspect)
        {
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.SupportsTransparentBackColor, true);

            Suspect = suspect;
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            Size = new Size(88, 80);
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            hovering = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            hovering = false;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.PrepareGraphics(g);

            RectangleF circle = new RectangleF((Width - 44) / 2f, 2, 44, 44);
            Image portrait = Assets.Suspect(Suspect.Id);

            if (portrait != null)
            {
                using (GraphicsPath clip = new GraphicsPath())
                {
                    clip.AddEllipse(circle);
                    g.SetClip(clip);
                    g.DrawImage(portrait, new RectangleF(circle.X - 10, circle.Y - 6, 64, 82),
                        new RectangleF(60, 70, 180, 231), GraphicsUnit.Pixel);
                    g.ResetClip();
                }
            }

            Color ring = Interrogated ? Theme.Success : (hovering ? Theme.GoldBright : Theme.Gold);

            using (Pen pen = new Pen(ring, hovering ? 2.2f : 1.6f))
            {
                g.DrawEllipse(pen, circle);
            }

            if (Interrogated)
            {
                using (SolidBrush badge = new SolidBrush(Theme.Success))
                {
                    g.FillEllipse(badge, circle.Right - 12, circle.Bottom - 12, 14, 14);
                }

                Theme.DrawText(g, "✓", Theme.BodyBold(7f),
                    Rectangle.Round(new RectangleF(circle.Right - 12, circle.Bottom - 12, 14, 14)),
                    Color.White,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                    TextFormatFlags.NoPadding);
            }

            Theme.DrawText(g, Suspect.Name, Theme.Heading(7.5f),
                new Rectangle(0, 48, Width, 15), hovering ? Theme.GoldBright : Theme.Text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.EndEllipsis);

            Theme.DrawText(g, RoomName ?? "", Theme.Body(6.8f),
                new Rectangle(0, 63, Width, 14), Theme.TextMuted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.EndEllipsis);
        }
    }
}
