using System;
using System.Drawing;
using System.Windows.Forms;
using MysteryDetective.Engine.Managers;

namespace MysteryDetective.UI
{
    public enum PauseChoice
    {
        Resume,
        Save,
        Restart,
        MainMenu,
        ExitGame
    }

    // Pause menu. The play-time clock stops while this is open.
    public class PauseForm : ThemedDialog
    {
        public PauseChoice Choice { get; private set; }

        public PauseForm(GameSession session)
        {
            DialogTitle = "Paused";
            ClientSize = new Size(400, 520);
            Choice = PauseChoice.Resume;

            Label time = new ThemeLabel("Time in the mansion: " + Theme.FormatTime(session.PlaySeconds),
                Theme.SerifItalic(10f), Theme.TextMuted);
            time.Bounds = new Rectangle(30, 64, 340, 22);
            time.TextAlign = ContentAlignment.MiddleCenter;
            Controls.Add(time);

            int y = 100;

            AddChoice("RESUME", GoldButtonKind.Primary, PauseChoice.Resume, ref y);
            AddChoice("SAVE GAME", GoldButtonKind.Secondary, PauseChoice.Save, ref y).Icon = Assets.Icon("save");

            GoldButton settings = AddChoice("SETTINGS", GoldButtonKind.Secondary, PauseChoice.Resume, ref y);
            settings.Icon = Assets.Icon("settings");
            settings.Click += delegate
            {
                using (SettingsForm form = new SettingsForm())
                    DialogHost.ShowModal(this, form);
            };

            GoldButton help = AddChoice("HOW TO PLAY", GoldButtonKind.Secondary, PauseChoice.Resume, ref y);
            help.Click += delegate
            {
                using (HowToPlayForm form = new HowToPlayForm())
                    DialogHost.ShowModal(this, form);
            };

            AddChoice("RESTART CASE", GoldButtonKind.Secondary, PauseChoice.Restart, ref y);
            AddChoice("MAIN MENU", GoldButtonKind.Secondary, PauseChoice.MainMenu, ref y);
            AddChoice("EXIT GAME", GoldButtonKind.Ghost, PauseChoice.ExitGame, ref y);
        }

        private GoldButton AddChoice(string text, GoldButtonKind kind, PauseChoice choice, ref int y)
        {
            GoldButton button = new GoldButton(text, kind);
            button.Bounds = new Rectangle(60, y, 280, 44);
            Controls.Add(button);
            y += 54;

            // Settings and How to Play open on top and keep the pause menu
            if (text != "SETTINGS" && text != "HOW TO PLAY")
            {
                button.Click += delegate
                {
                    Choice = choice;
                    DialogResult = DialogResult.OK;
                    Close();
                };
            }

            return button;
        }
    }
}
