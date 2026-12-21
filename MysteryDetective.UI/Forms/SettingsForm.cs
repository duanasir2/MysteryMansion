using System;
using System.Drawing;
using System.Windows.Forms;

namespace MysteryDetective.UI
{
    // Sound, music, animation and map preferences.
    // Saved to %AppData%\MysteryDetective\settings.json
    public class SettingsForm : ThemedDialog
    {
        private ToggleSwitch sfx;
        private ToggleSwitch music;
        private GoldSlider volume;
        private ToggleSwitch animations;
        private ToggleSwitch routes;
        private Label volumeValue;

        public SettingsForm()
        {
            DialogTitle = "Settings";
            ClientSize = new Size(540, 470);

            int y = 76;

            sfx = AddToggle("Sound effects", "Clicks, footsteps and evidence chimes", AppState.Settings.SoundEffectsEnabled, ref y);
            music = AddToggle("Background music", "Atmospheric piano and rain", AppState.Settings.MusicEnabled, ref y);

            Label volumeLabel = new ThemeLabel("Music volume", Theme.Heading(10.5f), Theme.Text);
            volumeLabel.Bounds = new Rectangle(36, y, 260, 22);
            Controls.Add(volumeLabel);

            volume = new GoldSlider();
            volume.Bounds = new Rectangle(270, y - 2, 180, 26);
            volume.Value = AppState.Settings.MusicVolume;
            volume.ValueChanged += delegate { volumeValue.Text = volume.Value + "%"; };
            Controls.Add(volume);

            volumeValue = new ThemeLabel(volume.Value + "%", Theme.Body(9.5f), Theme.Gold);
            volumeValue.Bounds = new Rectangle(458, y + 2, 50, 20);
            Controls.Add(volumeValue);

            y += 58;

            animations = AddToggle("Animations", "Fades, rain, pulsing map and typing effect", AppState.Settings.AnimationsEnabled, ref y);
            routes = AddToggle("Draw routes on the map", "Show planned routes as a glowing path", AppState.Settings.ShowRouteOnMap, ref y);

            GoldButton save = new GoldButton("SAVE SETTINGS", GoldButtonKind.Primary);
            save.Bounds = new Rectangle(ClientSize.Width - 216, ClientSize.Height - 66, 190, 42);
            save.Click += Save_Click;
            Controls.Add(save);

            GoldButton cancel = new GoldButton("CANCEL", GoldButtonKind.Secondary);
            cancel.Bounds = new Rectangle(ClientSize.Width - 352, ClientSize.Height - 66, 126, 42);
            cancel.Click += delegate { Close(); };
            Controls.Add(cancel);
        }

        private ToggleSwitch AddToggle(string title, string hint, bool value, ref int y)
        {
            Label label = new ThemeLabel(title, Theme.Heading(10.5f), Theme.Text);
            label.Bounds = new Rectangle(36, y, 380, 22);
            Controls.Add(label);

            Label sub = new ThemeLabel(hint, Theme.Body(8.5f), Theme.TextMuted);
            sub.Bounds = new Rectangle(36, y + 22, 380, 18);
            Controls.Add(sub);

            ToggleSwitch toggle = new ToggleSwitch();
            toggle.Location = new Point(ClientSize.Width - 92, y + 6);
            toggle.IsOn = value;
            Controls.Add(toggle);

            y += 62;
            return toggle;
        }

        private void Save_Click(object sender, EventArgs e)
        {
            AppState.Settings.SoundEffectsEnabled = sfx.IsOn;
            AppState.Settings.MusicEnabled = music.IsOn;
            AppState.Settings.MusicVolume = volume.Value;
            AppState.Settings.AnimationsEnabled = animations.IsOn;
            AppState.Settings.ShowRouteOnMap = routes.IsOn;

            AppState.SaveSettings();
            AudioManager.ApplySettings();

            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
