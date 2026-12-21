using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace MysteryDetective.UI
{
    // Base class for every pop-up screen: borderless dark window with
    // a gold frame, a draggable title bar, an X button, Esc to close
    // and a short fade-in.
    public class ThemedDialog : Form
    {
        protected const int TitleBarHeight = 48;

        private Point dragStart;
        private bool dragging;
        private bool hoverClose;
        private Timer fadeTimer;

        public string DialogTitle { get; set; }
        public bool AllowClose { get; set; }

        public ThemedDialog()
        {
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            BackColor = Theme.Surface;
            ForeColor = Theme.Text;
            Font = Theme.Body(9.5f);
            KeyPreview = true;
            DoubleBuffered = true;
            AllowClose = true;

            SetStyle(ControlStyles.ResizeRedraw, true);

            fadeTimer = new Timer();
            fadeTimer.Interval = 15;
            fadeTimer.Tick += delegate
            {
                Opacity = Math.Min(1.0, Opacity + 0.12);

                if (Opacity >= 1.0)
                    fadeTimer.Stop();
            };
        }

        // Area below the title bar for content
        protected Rectangle ContentBounds
        {
            get
            {
                return new Rectangle(24, TitleBarHeight + 12,
                    ClientSize.Width - 48, ClientSize.Height - TitleBarHeight - 36);
            }
        }

        private Rectangle CloseBox
        {
            get { return new Rectangle(ClientSize.Width - 44, 8, 32, 32); }
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);

            if (AppState.AnimationsOn)
            {
                Opacity = 0;
                fadeTimer.Start();
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);

            if (e.KeyCode == Keys.Escape && AllowClose && !e.Handled)
            {
                DialogResult = DialogResult.Cancel;
                Close();
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);

            if (AllowClose && CloseBox.Contains(e.Location))
            {
                AudioManager.PlaySfx("click");
                DialogResult = DialogResult.Cancel;
                Close();
                return;
            }

            if (e.Y < TitleBarHeight && e.Button == MouseButtons.Left)
            {
                dragging = true;
                dragStart = e.Location;
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);

            if (dragging)
            {
                Location = new Point(
                    Location.X + e.X - dragStart.X,
                    Location.Y + e.Y - dragStart.Y);
            }

            bool over = AllowClose && CloseBox.Contains(e.Location);

            if (over != hoverClose)
            {
                hoverClose = over;
                Invalidate(CloseBox);
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            dragging = false;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            Graphics g = e.Graphics;
            Theme.PrepareGraphics(g);

            using (LinearGradientBrush back = new LinearGradientBrush(
                ClientRectangle, Theme.SurfaceLight, Theme.Background, LinearGradientMode.Vertical))
            {
                g.FillRectangle(back, ClientRectangle);
            }

            using (LinearGradientBrush bar = new LinearGradientBrush(
                new Rectangle(0, 0, ClientSize.Width, TitleBarHeight),
                Color.FromArgb(34, 44, 62), Color.FromArgb(20, 26, 38), LinearGradientMode.Vertical))
            {
                g.FillRectangle(bar, 0, 0, ClientSize.Width, TitleBarHeight);
            }

            using (Pen line = new Pen(Color.FromArgb(120, Theme.Gold)))
            {
                g.DrawLine(line, 0, TitleBarHeight, ClientSize.Width, TitleBarHeight);
            }

            Theme.DrawText(g, Theme.Spaced(DialogTitle ?? ""), Theme.Heading(11f),
                new Rectangle(22, 0, ClientSize.Width - 80, TitleBarHeight), Theme.Gold,
                TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

            if (AllowClose)
            {
                Rectangle c = CloseBox;

                using (Pen x = new Pen(hoverClose ? Theme.GoldBright : Theme.TextMuted, 1.8f))
                {
                    if (hoverClose)
                    {
                        using (SolidBrush b = new SolidBrush(Theme.Burgundy))
                            g.FillEllipse(b, c);
                    }

                    g.DrawLine(x, c.X + 11, c.Y + 11, c.Right - 11, c.Bottom - 11);
                    g.DrawLine(x, c.Right - 11, c.Y + 11, c.X + 11, c.Bottom - 11);
                }
            }

            // double gold frame
            using (Pen outer = new Pen(Theme.Gold, 1.5f))
            using (Pen inner = new Pen(Color.FromArgb(70, Theme.Gold)))
            {
                g.DrawRectangle(outer, 0.75f, 0.75f, ClientSize.Width - 1.5f, ClientSize.Height - 1.5f);
                g.DrawRectangle(inner, 5, 5, ClientSize.Width - 11, ClientSize.Height - 11);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                fadeTimer.Dispose();

            base.Dispose(disposing);
        }
    }

    // Shows a dialog over a dimmed copy of its owner window
    public static class DialogHost
    {
        public static DialogResult ShowModal(Form owner, Form dialog)
        {
            if (owner == null || !owner.Visible)
                return dialog.ShowDialog();

            Form dim = new Form();
            dim.FormBorderStyle = FormBorderStyle.None;
            dim.ShowInTaskbar = false;
            dim.StartPosition = FormStartPosition.Manual;
            dim.BackColor = Color.Black;
            dim.Opacity = 0.55;
            dim.Bounds = owner.Bounds;

            try
            {
                dim.Show(owner);
                return dialog.ShowDialog(dim);
            }
            finally
            {
                dim.Close();
                dim.Dispose();
                owner.Activate();
            }
        }
    }

    // Themed replacement for MessageBox
    public class ConfirmDialog : ThemedDialog
    {
        private ConfirmDialog(string title, string message, string[] buttons, DialogResult[] results, bool danger)
        {
            DialogTitle = title;

            Size textSize = TextRenderer.MeasureText(message, Theme.Body(10.5f),
                new Size(440, 1000), TextFormatFlags.WordBreak);

            ClientSize = new Size(500, Math.Max(200, textSize.Height + 160));

            ThemeLabel text = new ThemeLabel(message, Theme.Body(10.5f), Theme.Text);
            text.Location = new Point(28, TitleBarHeight + 22);
            text.Size = new Size(444, textSize.Height + 10);
            Controls.Add(text);

            int x = ClientSize.Width - 28;

            for (int i = buttons.Length - 1; i >= 0; i--)
            {
                GoldButton button = new GoldButton(buttons[i],
                    i == 0 ? GoldButtonKind.Primary : GoldButtonKind.Secondary);

                button.Size = new Size(Math.Max(110, TextRenderer.MeasureText(buttons[i], button.Font).Width + 36), 40);
                x -= button.Width;
                button.Location = new Point(x, ClientSize.Height - 64);
                x -= 12;

                DialogResult result = results[i];
                button.Click += delegate
                {
                    DialogResult = result;
                    Close();
                };

                Controls.Add(button);

                if (i == 0 && !danger)
                    AcceptButtonControl = button;
            }
        }

        private GoldButton AcceptButtonControl { get; set; }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);

            if (AcceptButtonControl != null)
                AcceptButtonControl.Focus();
        }

        public static void Info(Form owner, string title, string message)
        {
            Show(owner, title, message, new[] { "OK" }, new[] { DialogResult.OK }, false);
        }

        public static bool YesNo(Form owner, string title, string message, string yes, string no)
        {
            return Show(owner, title, message, new[] { yes, no },
                new[] { DialogResult.Yes, DialogResult.No }, true) == DialogResult.Yes;
        }

        public static DialogResult YesNoCancel(Form owner, string title, string message,
            string yes, string no, string cancel)
        {
            return Show(owner, title, message, new[] { yes, no, cancel },
                new[] { DialogResult.Yes, DialogResult.No, DialogResult.Cancel }, true);
        }

        private static DialogResult Show(Form owner, string title, string message,
            string[] buttons, DialogResult[] results, bool danger)
        {
            using (ConfirmDialog dialog = new ConfirmDialog(title, message, buttons, results, danger))
            {
                DialogResult result = DialogHost.ShowModal(owner, dialog);

                // Closing with X or Esc counts as the last (safest) choice
                if (result == DialogResult.Cancel && Array.IndexOf(results, DialogResult.Cancel) < 0)
                    return results[results.Length - 1];

                return result;
            }
        }
    }
}
