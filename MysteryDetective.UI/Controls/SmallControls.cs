using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace MysteryDetective.UI
{
    // Gold progress bar (0 - 100)
    public class GoldProgressBar : Control
    {
        private int value;
        private float shown;
        private Timer animation;

        public GoldProgressBar()
        {
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.SupportsTransparentBackColor, true);

            BackColor = Color.Transparent;
            Size = new Size(200, 10);

            animation = new Timer();
            animation.Interval = 15;
            animation.Tick += delegate
            {
                float diff = value - shown;

                if (Math.Abs(diff) < 0.6f || !AppState.AnimationsOn)
                {
                    shown = value;
                    animation.Stop();
                }
                else
                {
                    shown += diff * 0.15f;
                }

                Invalidate();
            };
        }

        public int Value
        {
            get { return value; }
            set
            {
                this.value = Math.Max(0, Math.Min(100, value));
                animation.Start();
            }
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

            RectangleF back = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);

            using (GraphicsPath path = Theme.RoundedRect(back, Height / 2f))
            using (SolidBrush brush = new SolidBrush(Color.FromArgb(28, 34, 46)))
            using (Pen pen = new Pen(Color.FromArgb(120, Theme.GoldDim)))
            {
                g.FillPath(brush, path);
                g.DrawPath(pen, path);
            }

            float w = (Width - 3) * shown / 100f;

            if (w > 2)
            {
                RectangleF fill = new RectangleF(1.5f, 1.5f, w, Height - 3.5f);

                using (GraphicsPath path = Theme.RoundedRect(fill, (Height - 3) / 2f))
                using (LinearGradientBrush brush = new LinearGradientBrush(
                    new RectangleF(0, 0, Width, Height), Theme.GoldDim, Theme.GoldBright,
                    LinearGradientMode.Horizontal))
                {
                    g.FillPath(brush, path);
                }
            }
        }
    }

    // On/off switch used on the Settings screen
    public class ToggleSwitch : Control
    {
        private bool isOn;

        public event EventHandler Toggled;

        public ToggleSwitch()
        {
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.SupportsTransparentBackColor, true);

            BackColor = Color.Transparent;
            Size = new Size(52, 26);
            Cursor = Cursors.Hand;
        }

        public bool IsOn
        {
            get { return isOn; }
            set { isOn = value; Invalidate(); }
        }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            IsOn = !IsOn;
            AudioManager.PlaySfx("click");

            if (Toggled != null)
                Toggled(this, EventArgs.Empty);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.PrepareGraphics(g);

            RectangleF r = new RectangleF(1, 1, Width - 3, Height - 3);

            using (GraphicsPath path = Theme.RoundedRect(r, r.Height / 2))
            using (SolidBrush back = new SolidBrush(isOn ? Theme.Burgundy : Color.FromArgb(36, 42, 54)))
            using (Pen pen = new Pen(isOn ? Theme.Gold : Theme.GoldDim))
            {
                g.FillPath(back, path);
                g.DrawPath(pen, path);
            }

            float knob = Height - 9;
            float x = isOn ? Width - knob - 6 : 5;

            using (SolidBrush brush = new SolidBrush(isOn ? Theme.GoldBright : Theme.TextMuted))
            {
                g.FillEllipse(brush, x, 4, knob, knob);
            }
        }
    }

    // Horizontal slider (0 - 100)
    public class GoldSlider : Control
    {
        private int value;
        private bool dragging;

        public event EventHandler ValueChanged;

        public GoldSlider()
        {
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.SupportsTransparentBackColor, true);

            BackColor = Color.Transparent;
            Size = new Size(220, 26);
            Cursor = Cursors.Hand;
        }

        public int Value
        {
            get { return value; }
            set
            {
                this.value = Math.Max(0, Math.Min(100, value));
                Invalidate();
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            dragging = true;
            SetFromMouse(e.X);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);

            if (dragging)
                SetFromMouse(e.X);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            dragging = false;
        }

        private void SetFromMouse(int x)
        {
            int newValue = (int)Math.Round((x - 8) * 100.0 / Math.Max(1, Width - 16));
            newValue = Math.Max(0, Math.Min(100, newValue));

            if (newValue != value)
            {
                Value = newValue;

                if (ValueChanged != null)
                    ValueChanged(this, EventArgs.Empty);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.PrepareGraphics(g);

            float y = Height / 2f;
            float x0 = 8, x1 = Width - 8;
            float x = x0 + (x1 - x0) * value / 100f;

            using (Pen track = new Pen(Color.FromArgb(50, 58, 74), 4f))
            using (Pen filled = new Pen(Theme.Gold, 4f))
            using (SolidBrush knob = new SolidBrush(Theme.GoldBright))
            using (Pen knobBorder = new Pen(Theme.BurgundyDark, 2f))
            {
                track.StartCap = track.EndCap = LineCap.Round;
                filled.StartCap = filled.EndCap = LineCap.Round;

                g.DrawLine(track, x0, y, x1, y);
                g.DrawLine(filled, x0, y, x, y);
                g.FillEllipse(knob, x - 8, y - 8, 16, 16);
                g.DrawEllipse(knobBorder, x - 8, y - 8, 16, 16);
            }
        }
    }

    // Label with transparent background that wraps text
    public class ThemeLabel : Label
    {
        public ThemeLabel(string text, Font font, Color color)
        {
            Text = text;
            Font = font;
            ForeColor = color;
            BackColor = Color.Transparent;
            AutoSize = false;
            UseMnemonic = false;
        }
    }
}
