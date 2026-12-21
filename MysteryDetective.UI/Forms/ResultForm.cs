using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using MysteryDetective.Engine.Managers;
using MysteryDetective.Engine.Validation;

namespace MysteryDetective.UI
{
    // Victory or failure screen with the case summary
    public class ResultForm : ThemedDialog
    {
        private AccusationResult result;
        private CaseSummary summary;

        private Label solution;
        private GoldButton revealButton;
        private Timer sparkleTimer;
        private List<PointF> sparkles = new List<PointF>();
        private Random random = new Random();

        public bool PlayAgain { get; private set; }

        public ResultForm(GameSession session)
        {
            result = session.FinalResult;
            summary = session.GetCaseSummary();

            DialogTitle = result.IsCorrect ? "Case Closed" : "Case Unsolved";
            ClientSize = new Size(900, 640);
            AllowClose = false;

            Label message = new ThemeLabel(result.Message, Theme.Serif(12f), Theme.Text);
            message.Bounds = new Rectangle(60, 214, 780, 50);
            message.TextAlign = ContentAlignment.TopCenter;
            Controls.Add(message);

            solution = new ThemeLabel(session.CurrentCase.Solution ?? "", Theme.SerifItalic(10f),
                Color.FromArgb(214, 206, 190));
            solution.Bounds = new Rectangle(60, 386, 780, 150);
            solution.Visible = result.IsCorrect;
            Controls.Add(solution);

            if (!result.IsCorrect)
            {
                revealButton = new GoldButton("REVEAL THE TRUTH", GoldButtonKind.Secondary);
                revealButton.Bounds = new Rectangle(350, 440, 200, 40);
                revealButton.Click += delegate
                {
                    revealButton.Visible = false;
                    solution.Visible = true;
                    Invalidate();
                };
                Controls.Add(revealButton);
            }

            GoldButton again = new GoldButton("PLAY AGAIN", GoldButtonKind.Primary);
            again.Bounds = new Rectangle(ClientSize.Width / 2 - 210, ClientSize.Height - 78, 200, 46);
            again.Click += delegate { PlayAgain = true; Close(); };
            Controls.Add(again);

            GoldButton menu = new GoldButton("MAIN MENU", GoldButtonKind.Secondary);
            menu.Bounds = new Rectangle(ClientSize.Width / 2 + 10, ClientSize.Height - 78, 200, 46);
            menu.Click += delegate { PlayAgain = false; Close(); };
            Controls.Add(menu);

            if (result.IsCorrect)
            {
                for (int i = 0; i < 40; i++)
                    sparkles.Add(new PointF(random.Next(0, ClientSize.Width), random.Next(50, ClientSize.Height)));

                sparkleTimer = new Timer();
                sparkleTimer.Interval = 40;
                sparkleTimer.Tick += delegate
                {
                    if (!AppState.AnimationsOn)
                        return;

                    for (int i = 0; i < sparkles.Count; i++)
                    {
                        PointF p = sparkles[i];
                        p.Y -= 1.2f + (i % 3);

                        if (p.Y < 50)
                            p = new PointF(random.Next(0, ClientSize.Width), ClientSize.Height);

                        sparkles[i] = p;
                    }

                    Invalidate(new Rectangle(0, 50, ClientSize.Width, 150));
                };
            }
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);

            AudioManager.PlaySfx(result.IsCorrect ? "victory" : "failure");

            if (sparkleTimer != null)
                sparkleTimer.Start();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            Graphics g = e.Graphics;
            Theme.PrepareGraphics(g);

            Color accent = result.IsCorrect ? Theme.GoldBright : Color.FromArgb(214, 80, 90);

            // glow behind the headline
            using (GraphicsPath glowPath = new GraphicsPath())
            {
                glowPath.AddEllipse(ClientSize.Width / 2 - 300, 60, 600, 150);

                using (PathGradientBrush glow = new PathGradientBrush(glowPath))
                {
                    glow.CenterColor = Color.FromArgb(70, result.IsCorrect ? Theme.Gold : Theme.Burgundy);
                    glow.SurroundColors = new Color[] { Color.FromArgb(0, 0, 0, 0) };
                    g.FillPath(glow, glowPath);
                }
            }

            if (sparkleTimer != null && AppState.AnimationsOn)
            {
                using (SolidBrush spark = new SolidBrush(Color.FromArgb(150, Theme.GoldBright)))
                {
                    foreach (PointF p in sparkles)
                    {
                        if (p.Y < 200)
                            g.FillEllipse(spark, p.X, p.Y, 3, 3);
                    }
                }
            }

            Image emblem = Assets.Icon("emblem");

            if (emblem != null && result.IsCorrect)
                g.DrawImage(emblem, new Rectangle(ClientSize.Width / 2 - 34, 62, 68, 68));

            Theme.DrawText(g, result.Headline, Theme.Title(32f),
                new Rectangle(0, result.IsCorrect ? 128 : 96, ClientSize.Width, 56), accent,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPadding);

            Theme.DrawText(g, "You accused " + result.AccusedName + "  •  Rank: " + summary.Rank,
                Theme.BodyBold(9f), new Rectangle(0, 188, ClientSize.Width, 20), Theme.Gold,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPadding);

            // stats row
            string[,] stats =
            {
                { summary.CluesCollected + "/" + summary.TotalClues, "EVIDENCE" },
                { result.RequiredEvidencePresented + "/" + result.RequiredEvidenceCount, "KEY PROOF SHOWN" },
                { summary.SuspectsInterrogated + "/" + summary.TotalSuspects, "QUESTIONED" },
                { summary.RoomsVisited + "/" + summary.TotalRooms, "ROOMS" },
                { summary.TotalTravelTime + "m", "WALKED" },
                { Theme.FormatTime(summary.PlaySeconds), "TIME" }
            };

            int boxWidth = 124;
            int startX = (ClientSize.Width - (boxWidth * 6 + 10 * 5)) / 2;

            for (int i = 0; i < 6; i++)
            {
                Rectangle box = new Rectangle(startX + i * (boxWidth + 10), 274, boxWidth, 84);
                Theme.DrawCard(g, box, 6, false);

                Theme.DrawText(g, stats[i, 0], Theme.Title(17f), new Rectangle(box.X, box.Y + 14, box.Width, 32),
                    Theme.Text, TextFormatFlags.HorizontalCenter);
                Theme.DrawText(g, stats[i, 1], Theme.BodyBold(7.5f), new Rectangle(box.X, box.Y + 54, box.Width, 16),
                    Theme.Gold, TextFormatFlags.HorizontalCenter);
            }

            if (solution.Visible)
            {
                Theme.DrawText(g, "WHAT REALLY HAPPENED", Theme.BodyBold(8.5f),
                    new Rectangle(0, 368, ClientSize.Width, 16), Theme.Gold,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPadding);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && sparkleTimer != null)
                sparkleTimer.Dispose();

            base.Dispose(disposing);
        }
    }
}
