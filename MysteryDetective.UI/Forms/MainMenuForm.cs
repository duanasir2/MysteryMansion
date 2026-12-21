using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

using MysteryDetective.Core.Models;
using MysteryDetective.Engine.Managers;

namespace MysteryDetective.UI
{
    public class MainMenuForm : Form
    {
        private GoldButton newGameButton;
        private GoldButton continueButton;
        private GoldButton howToPlayButton;
        private GoldButton settingsButton;
        private GoldButton exitButton;
        private Label continueInfo;

        private Bitmap backgroundCache;
        private Timer weatherTimer;
        private List<PointF> rain = new List<PointF>();
        private Random random = new Random();
        private float flash;
        private Timer fadeTimer;

        public MainMenuForm()
        {
            CreateMenu();
        }

        private void CreateMenu()
        {
            Text = "Mystery Mansion";
            ClientSize = new Size(1100, 700);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Theme.Background;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            DoubleBuffered = true;
            KeyPreview = true;

            int x = 92;
            int y = 330;

            newGameButton = MakeButton("NEW GAME", GoldButtonKind.Primary, x, y);
            continueButton = MakeButton("CONTINUE", GoldButtonKind.Secondary, x, y + 64);

            continueInfo = new ThemeLabel("", Theme.Body(8f), Theme.TextMuted);
            continueInfo.Location = new Point(x + 2, y + 64 + 50);
            continueInfo.Size = new Size(320, 16);

            howToPlayButton = MakeButton("HOW TO PLAY", GoldButtonKind.Secondary, x, y + 150);
            settingsButton = MakeButton("SETTINGS", GoldButtonKind.Secondary, x, y + 214);
            exitButton = MakeButton("EXIT GAME", GoldButtonKind.Ghost, x, y + 278);

            newGameButton.Click += NewGameButton_Click;
            continueButton.Click += ContinueButton_Click;
            howToPlayButton.Click += delegate { OpenHowToPlay(); };
            settingsButton.Click += delegate { OpenSettings(); };
            exitButton.Click += ExitButton_Click;

            Controls.Add(continueInfo);

            Paint += MainMenuForm_Paint;

            weatherTimer = new Timer();
            weatherTimer.Interval = 40;
            weatherTimer.Tick += WeatherTimer_Tick;

            fadeTimer = new Timer();
            fadeTimer.Interval = 15;
            fadeTimer.Tick += delegate
            {
                Opacity = Math.Min(1.0, Opacity + 0.05);

                if (Opacity >= 1.0)
                    fadeTimer.Stop();
            };

            for (int i = 0; i < 90; i++)
            {
                rain.Add(new PointF(random.Next(480, 1100), random.Next(0, 700)));
            }
        }

        private GoldButton MakeButton(string text, GoldButtonKind kind, int x, int y)
        {
            GoldButton button = new GoldButton(text, kind);
            button.Size = new Size(320, 50);
            button.Location = new Point(x, y);
            button.Font = Theme.Heading(11.5f);
            Controls.Add(button);
            return button;
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);

            BuildBackground();
            RefreshContinueButton();

            if (AppState.AnimationsOn)
            {
                Opacity = 0;
                fadeTimer.Start();
            }

            weatherTimer.Start();
            AudioManager.StartMusic();
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);

            if (Visible)
            {
                RefreshContinueButton();
                weatherTimer.Start();
            }
            else
            {
                weatherTimer.Stop();
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);

            if (e.KeyCode == Keys.F1)
                OpenHowToPlay();
        }

        private void RefreshContinueButton()
        {
            SaveGameData data;
            string error;

            if (AppState.SaveService.TryLoad(out data, out error))
            {
                continueButton.Enabled = true;
                continueInfo.Text = "Saved " + data.SavedAt.ToString("dd MMM, HH:mm") +
                                    "  •  " + data.CollectedClueIds.Count + " clues found";
            }
            else
            {
                // A damaged save still enables the button, so the
                // player sees a clear message instead of nothing
                continueButton.Enabled = AppState.SaveService.SaveExists();
                continueInfo.Text = AppState.SaveService.SaveExists()
                    ? "Saved game is damaged"
                    : "No saved game";
            }
        }

        // ---------------- background ----------------

        // The photo, colour overlay and title are drawn once into a
        // bitmap; each animation frame only adds rain on top.
        private void BuildBackground()
        {
            if (backgroundCache != null)
                backgroundCache.Dispose();

            backgroundCache = new Bitmap(ClientSize.Width, ClientSize.Height);

            using (Graphics g = Graphics.FromImage(backgroundCache))
            {
                Theme.PrepareGraphics(g);

                Rectangle all = new Rectangle(0, 0, ClientSize.Width, ClientSize.Height);
                Image photo = Assets.MenuBackground();

                g.Clear(Theme.Background);

                if (photo != null)
                    Assets.DrawCover(g, photo, all, 10);

                // darken the left side so the menu is easy to read
                using (LinearGradientBrush shade = new LinearGradientBrush(
                    all, Color.FromArgb(245, 8, 11, 18), Color.FromArgb(40, 8, 11, 18),
                    LinearGradientMode.Horizontal))
                {
                    ColorBlend blend = new ColorBlend();
                    blend.Colors = new Color[]
                    {
                        Color.FromArgb(248, 8, 11, 18), Color.FromArgb(215, 8, 11, 18),
                        Color.FromArgb(60, 8, 11, 18), Color.FromArgb(20, 8, 11, 18)
                    };
                    blend.Positions = new float[] { 0f, 0.38f, 0.62f, 1f };
                    shade.InterpolationColors = blend;
                    g.FillRectangle(shade, all);
                }

                using (LinearGradientBrush bottom = new LinearGradientBrush(
                    new Rectangle(0, 520, all.Width, 181),
                    Color.FromArgb(0, 0, 0, 0), Color.FromArgb(220, 6, 8, 12), LinearGradientMode.Vertical))
                {
                    g.FillRectangle(bottom, 0, 521, all.Width, 180);
                }

                // crest + title
                Image emblem = Assets.Icon("emblem");

                if (emblem != null)
                    g.DrawImage(emblem, new Rectangle(92, 66, 84, 84));

                Theme.DrawText(g, "MYSTERY", Theme.Title(46f),
                    new Point(84, 158), Theme.GoldBright, TextFormatFlags.NoPadding);

                Theme.DrawText(g, Theme.Spaced("Mansion"), Theme.Serif(19f),
                    new Point(96, 230), Theme.Text, TextFormatFlags.NoPadding);

                Theme.DrawOrnament(g, 252, 278, 320, Theme.Gold);

                Theme.DrawText(g, "Every clue tells a story. Every suspect hides a secret.",
                    Theme.SerifItalic(10.5f), new Point(94, 292), Theme.TextMuted, TextFormatFlags.NoPadding);

                // case card on the right
                Rectangle card = new Rectangle(722, 520, 340, 120);

                using (GraphicsPath path = Theme.RoundedRect(card, 8))
                using (SolidBrush fill = new SolidBrush(Color.FromArgb(200, 12, 16, 24)))
                using (Pen pen = new Pen(Color.FromArgb(160, Theme.Gold)))
                {
                    g.FillPath(fill, path);
                    g.DrawPath(pen, path);
                }

                Theme.DrawText(g, "CASE FILE 001", Theme.BodyBold(8f),
                    new Point(card.X + 18, card.Y + 16), Theme.Gold, TextFormatFlags.NoPadding);

                Theme.DrawText(g, "The Mystery of the\nMissing Diamond", Theme.Title(15f),
                    new Rectangle(card.X + 18, card.Y + 36, card.Width - 36, 50), Theme.Text,
                    TextFormatFlags.NoPadding | TextFormatFlags.WordBreak);

                Theme.DrawText(g, "8 rooms  •  4 suspects  •  6 clues", Theme.Body(8.5f),
                    new Point(card.X + 18, card.Y + 92), Theme.TextMuted, TextFormatFlags.NoPadding);

                Theme.DrawText(g, "A Data Structures & Algorithms project  •  F1 for help",
                    Theme.Body(8f), new Point(94, 668), Color.FromArgb(110, 116, 128), TextFormatFlags.NoPadding);
            }
        }

        private void WeatherTimer_Tick(object sender, EventArgs e)
        {
            if (!AppState.AnimationsOn || !Visible)
                return;

            for (int i = 0; i < rain.Count; i++)
            {
                PointF p = rain[i];
                p.X -= 2.2f;
                p.Y += 17f;

                if (p.Y > ClientSize.Height)
                    p = new PointF(random.Next(500, 1130), random.Next(-60, 0));

                rain[i] = p;
            }

            if (flash > 0)
            {
                flash -= 0.06f;
                Invalidate();
            }
            else
            {
                if (random.Next(0, 260) == 0)
                    flash = 0.55f;

                Invalidate(new Rectangle(470, 0, ClientSize.Width - 470, ClientSize.Height));
            }
        }

        private void MainMenuForm_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;

            if (backgroundCache != null)
                g.DrawImageUnscaled(backgroundCache, 0, 0);

            if (!AppState.AnimationsOn)
                return;

            g.SmoothingMode = SmoothingMode.AntiAlias;

            using (Pen drop = new Pen(Color.FromArgb(70, 170, 210, 220), 1f))
            {
                foreach (PointF p in rain)
                {
                    g.DrawLine(drop, p.X, p.Y, p.X - 2.5f, p.Y + 14);
                }
            }

            if (flash > 0)
            {
                using (SolidBrush light = new SolidBrush(
                    Color.FromArgb((int)(Math.Max(0, flash) * 120), 200, 235, 245)))
                {
                    g.FillRectangle(light, ClientRectangle);
                }
            }
        }

        // ---------------- buttons ----------------

        private void NewGameButton_Click(object sender, EventArgs e)
        {
            if (AppState.SaveService.SaveExists())
            {
                bool start = ConfirmDialog.YesNo(this, "New Game",
                    "You have a saved investigation. Starting a new game will replace it " +
                    "the next time you save.\n\nStart a new case?", "START NEW CASE", "CANCEL");

                if (!start)
                    return;
            }

            StartNewGame();
        }

        private void StartNewGame()
        {
            string error;
            GameSession session = AppState.Factory.CreateNewGame(out error);

            if (session == null)
            {
                ConfirmDialog.Info(this, "Unable to start", error);
                return;
            }

            OpenGame(session, true);
        }

        private void ContinueButton_Click(object sender, EventArgs e)
        {
            SaveGameData data;
            string error;

            if (!AppState.SaveService.TryLoad(out data, out error))
            {
                OfferFreshStart(error);
                return;
            }

            GameSession session = AppState.Factory.LoadSavedGame(data, out error);

            if (session == null)
            {
                OfferFreshStart(error);
                return;
            }

            OpenGame(session, false);
        }

        private void OfferFreshStart(string error)
        {
            bool fresh = ConfirmDialog.YesNo(this, "Saved game unavailable",
                error + "\n\nDelete the damaged save and start a new case?",
                "START NEW CASE", "CANCEL");

            if (fresh)
            {
                AppState.SaveService.DeleteSave();
                StartNewGame();
            }

            RefreshContinueButton();
        }

        private void OpenGame(GameSession session, bool isNewGame)
        {
            GameForm gameForm = new GameForm(session, isNewGame);

            gameForm.FormClosed += (s, args) =>
            {
                if (gameForm.Choice == GameExitChoice.ExitApplication)
                {
                    Application.Exit();
                }
                else if (gameForm.Choice == GameExitChoice.Restart)
                {
                    StartNewGame();
                }
                else
                {
                    Show();
                    Activate();
                }
            };

            gameForm.Show();
            Hide();
        }

        private void OpenHowToPlay()
        {
            using (HowToPlayForm form = new HowToPlayForm())
            {
                DialogHost.ShowModal(this, form);
            }
        }

        private void OpenSettings()
        {
            using (SettingsForm form = new SettingsForm())
            {
                DialogHost.ShowModal(this, form);
            }

            BuildBackground();
            Invalidate();
            RefreshContinueButton();
        }

        private void ExitButton_Click(object sender, EventArgs e)
        {
            if (ConfirmDialog.YesNo(this, "Exit Game",
                "Are you sure you want to leave the mansion?", "EXIT", "STAY"))
            {
                Application.Exit();
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                weatherTimer.Dispose();
                fadeTimer.Dispose();

                if (backgroundCache != null)
                    backgroundCache.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}
