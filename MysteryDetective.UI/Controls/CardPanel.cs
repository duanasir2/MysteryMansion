using System.Drawing;
using System.Windows.Forms;

namespace MysteryDetective.UI
{
    // Dark rounded card with a gold frame and an optional title
    public class CardPanel : Panel
    {
        private string title;

        public Image TitleIcon { get; set; }

        public CardPanel()
        {
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw, true);

            BackColor = Theme.Background;
            ForeColor = Theme.Text;
        }

        public string Title
        {
            get { return title; }
            set { title = value; Invalidate(); }
        }

        public int HeaderHeight
        {
            get { return string.IsNullOrEmpty(title) ? 8 : 40; }
        }

        // Area where child controls should be placed
        public Rectangle ContentArea
        {
            get
            {
                return new Rectangle(
                    14, HeaderHeight + 4, Width - 28, Height - HeaderHeight - 18);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.PrepareGraphics(g);

            Theme.DrawCard(g, ClientRectangle, 8, false);

            // gold accent line at the top
            using (Pen accent = new Pen(Color.FromArgb(160, Theme.Gold), 2f))
            {
                g.DrawLine(accent, 18, 1.5f, 70, 1.5f);
            }

            if (!string.IsNullOrEmpty(title))
            {
                int x = 16;

                if (TitleIcon != null)
                {
                    g.DrawImage(TitleIcon, new Rectangle(x, 11, 18, 18));
                    x += 26;
                }

                Theme.DrawText(g, Theme.Spaced(title), Theme.Heading(9.5f),
                    new Point(x, 12), Theme.Gold, TextFormatFlags.NoPadding);

                using (Pen line = new Pen(Color.FromArgb(60, Theme.Gold)))
                {
                    g.DrawLine(line, 14, HeaderHeight - 4, Width - 14, HeaderHeight - 4);
                }
            }
        }
    }
}
