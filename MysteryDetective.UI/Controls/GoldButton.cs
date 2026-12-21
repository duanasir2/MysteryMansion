using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace MysteryDetective.UI
{
    public enum GoldButtonKind
    {
        Primary,    // burgundy, for the main action
        Secondary,  // dark navy with a gold frame
        Ghost       // text only, frame appears on hover
    }

    // Owner-drawn button with a smooth hover animation.
    public class GoldButton : Control
    {
        private float hover;          // 0 = normal, 1 = fully hovered
        private bool isHovering;
        private bool isPressed;
        private Timer animation;

        public GoldButtonKind Kind { get; set; }
        public Image Icon { get; set; }
        public bool PlayClickSound { get; set; }
        public bool Selected { get; set; }
        public ContentAlignment TextAlign { get; set; }

        public GoldButton()
        {
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.SupportsTransparentBackColor |
                ControlStyles.Selectable, true);

            BackColor = Color.Transparent;
            ForeColor = Theme.Text;
            Font = Theme.Heading(10.5f);
            Cursor = Cursors.Hand;
            Size = new Size(200, 44);
            Kind = GoldButtonKind.Secondary;
            PlayClickSound = true;
            TextAlign = ContentAlignment.MiddleCenter;

            animation = new Timer();
            animation.Interval = 15;
            animation.Tick += Animation_Tick;
        }

        public GoldButton(string text, GoldButtonKind kind) : this()
        {
            Text = text;
            Kind = kind;
        }

        private void Animation_Tick(object sender, EventArgs e)
        {
            float target = isHovering && Enabled ? 1f : 0f;
            float step = AppState.AnimationsOn ? 0.12f : 1f;

            if (Math.Abs(hover - target) <= step)
            {
                hover = target;
                animation.Stop();
            }
            else
            {
                hover += hover < target ? step : -step;
            }

            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            isHovering = true;
            animation.Start();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            isHovering = false;
            isPressed = false;
            animation.Start();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            isPressed = true;
            Invalidate();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            isPressed = false;
            Invalidate();
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            Cursor = Enabled ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }

        protected override void OnTextChanged(EventArgs e)
        {
            base.OnTextChanged(e);
            Invalidate();
        }

        protected override void OnClick(EventArgs e)
        {
            if (!Enabled)
                return;

            if (PlayClickSound)
                AudioManager.PlaySfx("click");

            base.OnClick(e);
        }

        // Keyboard: Enter or Space presses a focused button
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);

            if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space)
            {
                OnClick(EventArgs.Empty);
                e.Handled = true;
            }
        }

        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            Invalidate();
        }

        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            Invalidate();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                animation.Dispose();

            base.Dispose(disposing);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.PrepareGraphics(g);

            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);

            if (isPressed)
                r.Inflate(-1, -1);

            Color fillTop, fillBottom, border, text;
            float h = Selected ? 1f : hover;

            if (Kind == GoldButtonKind.Primary)
            {
                fillTop = Theme.Blend(Theme.BurgundyLight, Color.FromArgb(190, 52, 68), h);
                fillBottom = Theme.Blend(Theme.BurgundyDark, Theme.Burgundy, h);
                border = Theme.Blend(Theme.Gold, Theme.GoldBright, h);
                text = Theme.Blend(Theme.Text, Color.White, h);
            }
            else if (Kind == GoldButtonKind.Secondary)
            {
                fillTop = Theme.Blend(Theme.SurfaceLight, Theme.SurfaceHover, h);
                fillBottom = Theme.Blend(Theme.Surface, Theme.SurfaceLight, h);
                border = Theme.Blend(Theme.GoldDim, Theme.Gold, h);
                text = Theme.Blend(Theme.Text, Theme.GoldBright, h);
            }
            else
            {
                fillTop = Color.FromArgb((int)(110 * h), Theme.SurfaceHover);
                fillBottom = Color.FromArgb((int)(110 * h), Theme.SurfaceLight);
                border = Color.FromArgb((int)(220 * h), Theme.GoldDim);
                text = Theme.Blend(Theme.Gold, Theme.GoldBright, h);
            }

            if (!Enabled)
            {
                fillTop = Color.FromArgb(32, 36, 44);
                fillBottom = Color.FromArgb(24, 27, 34);
                border = Color.FromArgb(60, 64, 72);
                text = Color.FromArgb(105, 108, 116);
            }

            using (GraphicsPath path = Theme.RoundedRect(r, 5))
            {
                if (fillTop.A > 0 || fillBottom.A > 0)
                {
                    using (LinearGradientBrush brush = new LinearGradientBrush(
                        new RectangleF(0, 0, Width, Height + 1), fillTop, fillBottom,
                        LinearGradientMode.Vertical))
                    {
                        g.FillPath(brush, path);
                    }
                }

                // soft glow when hovered
                if (h > 0.01f && Enabled && Kind != GoldButtonKind.Ghost)
                {
                    using (Pen glow = new Pen(Color.FromArgb((int)(60 * h), Theme.GoldBright), 3f))
                    {
                        g.DrawPath(glow, path);
                    }
                }

                if (border.A > 0)
                {
                    using (Pen pen = new Pen(border, Focused ? 1.6f : 1f))
                    {
                        g.DrawPath(pen, path);
                    }
                }
            }

            // icon + text
            int iconSize = Icon == null ? 0 : Math.Min(22, Height - 14);
            int gap = Icon == null ? 0 : 8;

            Size textSize = TextRenderer.MeasureText(g, Text, Font);
            int contentWidth = iconSize + gap + textSize.Width;

            int x;

            if (TextAlign == ContentAlignment.MiddleLeft)
                x = 14;
            else
                x = (Width - contentWidth) / 2;

            if (Icon != null)
            {
                Rectangle iconRect = new Rectangle(
                    x, (Height - iconSize) / 2, iconSize, iconSize);

                if (Enabled)
                {
                    g.DrawImage(Icon, iconRect);
                }
                else
                {
                    ControlPaint.DrawImageDisabled(g, Icon, iconRect.X, iconRect.Y, Color.Transparent);
                }
            }

            Rectangle textRect = new Rectangle(
                x + iconSize + gap, 0, Width - x - iconSize - gap, Height);

            Theme.DrawText(g, Text, Font, textRect, text,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left |
                TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
        }
    }
}
