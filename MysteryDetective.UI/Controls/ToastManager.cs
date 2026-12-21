using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using MysteryDetective.Engine.Managers;

namespace MysteryDetective.UI
{
    // Shows the Engine's notifications as sliding cards.
    // QUEUE in action: notifications are taken out one at a time,
    // in the order the events happened (first in, first out).
    public class ToastManager
    {
        private Form host;
        private NotificationCenter source;
        private Toast active;
        private Timer timer;
        private int age;
        private int lifetime;

        public ToastManager(Form host, NotificationCenter source)
        {
            this.host = host;
            this.source = source;

            timer = new Timer();
            timer.Interval = 30;
            timer.Tick += Timer_Tick;
        }

        public void SetSource(NotificationCenter notifications)
        {
            source = notifications;
        }

        // Call after each action; starts showing waiting notifications
        public void Pump()
        {
            if (active == null)
                ShowNext();
        }

        public void ShowMessage(NotificationType type, string title, string message)
        {
            source.Push(type, title, message);
            Pump();
        }

        private void ShowNext()
        {
            if (source == null || !source.HasPending())
            {
                timer.Stop();
                return;
            }

            GameNotification note = source.Next();

            PlaySound(note.Type);

            active = new Toast(note);
            host.Controls.Add(active);
            active.BringToFront();

            // more waiting -> show each one a bit shorter
            lifetime = source.HasPending() ? 55 : 85;
            age = 0;

            PlaceActive();
            timer.Start();
        }

        private void PlaceActive()
        {
            int targetX = host.ClientSize.Width - active.Width - 18;
            int y = 74;

            float slide = 1f;

            if (AppState.AnimationsOn)
            {
                if (age < 8)
                    slide = age / 8f;
                else if (age > lifetime - 8)
                    slide = (lifetime - age) / 8f;
            }

            slide = Math.Max(0, Math.Min(1, slide));
            active.Location = new Point(
                targetX + (int)((1 - slide) * (active.Width + 30)), y);
        }

        private void Timer_Tick(object sender, EventArgs e)
        {
            if (active == null)
            {
                ShowNext();
                return;
            }

            age++;

            if (age >= lifetime)
            {
                host.Controls.Remove(active);
                active.Dispose();
                active = null;
                ShowNext();
                return;
            }

            PlaceActive();
        }

        private static void PlaySound(NotificationType type)
        {
            if (type == NotificationType.Evidence)
                AudioManager.PlaySfx("clue");
            else if (type == NotificationType.Warning)
                AudioManager.PlaySfx("error");
            else if (type == NotificationType.Success)
                AudioManager.PlaySfx("notify");
            else
                AudioManager.PlaySfx("step");
        }

        public void Stop()
        {
            timer.Stop();
        }

        private class Toast : Control
        {
            private GameNotification note;

            public Toast(GameNotification note)
            {
                SetStyle(
                    ControlStyles.UserPaint |
                    ControlStyles.AllPaintingInWmPaint |
                    ControlStyles.OptimizedDoubleBuffer, true);

                this.note = note;
                Size = new Size(330, 62);
                BackColor = Theme.Background;
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                Theme.PrepareGraphics(g);

                Color accent;

                if (note.Type == NotificationType.Evidence)
                    accent = Theme.GoldBright;
                else if (note.Type == NotificationType.Warning)
                    accent = Theme.Warning;
                else if (note.Type == NotificationType.Success)
                    accent = Theme.Success;
                else
                    accent = Theme.Teal;

                RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);

                using (GraphicsPath path = Theme.RoundedRect(r, 7))
                using (SolidBrush fill = new SolidBrush(Color.FromArgb(22, 28, 40)))
                using (Pen pen = new Pen(Color.FromArgb(180, accent)))
                {
                    g.FillPath(fill, path);
                    g.DrawPath(pen, path);
                }

                using (SolidBrush bar = new SolidBrush(accent))
                {
                    g.FillRectangle(bar, 1, 8, 4, Height - 16);
                }

                Theme.DrawText(g, note.Title.ToUpper(), Theme.BodyBold(8f),
                    new Rectangle(16, 9, Width - 24, 16), accent, TextFormatFlags.NoPadding);

                Theme.DrawText(g, note.Message, Theme.Body(8.8f),
                    new Rectangle(16, 27, Width - 24, 32), Theme.Text,
                    TextFormatFlags.WordBreak | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
            }
        }
    }
}
