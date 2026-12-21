using System;
using System.IO;
using Newtonsoft.Json;
using MysteryDetective.Core.Models;

namespace MysteryDetective.Core.Services
{
    // Saves and loads player settings (sound, music, animations).
    // If the file is missing or damaged, default settings are used.
    public class SettingsService
    {
        private string settingsFilePath;

        public SettingsService(string settingsFilePath)
        {
            if (string.IsNullOrWhiteSpace(settingsFilePath))
                throw new ArgumentException("Settings file path is required.");

            this.settingsFilePath = settingsFilePath;
        }

        // Default location: %AppData%\MysteryDetective\settings.json
        public static string GetDefaultSettingsPath()
        {
            string folder = Path.Combine(
                Environment.GetFolderPath(
                    Environment.SpecialFolder.ApplicationData),
                "MysteryDetective");

            return Path.Combine(folder, "settings.json");
        }

        public GameSettings Load()
        {
            try
            {
                if (File.Exists(settingsFilePath))
                {
                    string json = File.ReadAllText(settingsFilePath);

                    GameSettings settings =
                        JsonConvert.DeserializeObject<GameSettings>(json);

                    if (settings != null)
                    {
                        settings.MusicVolume =
                            Math.Max(0, Math.Min(100, settings.MusicVolume));

                        return settings;
                    }
                }
            }
            catch (Exception)
            {
                // Damaged file: fall back to defaults below
            }

            return new GameSettings();
        }

        public void Save(GameSettings settings)
        {
            if (settings == null)
                throw new ArgumentNullException("settings");

            string folder = Path.GetDirectoryName(settingsFilePath);

            if (!string.IsNullOrEmpty(folder) && !Directory.Exists(folder))
            {
                Directory.CreateDirectory(folder);
            }

            File.WriteAllText(
                settingsFilePath,
                JsonConvert.SerializeObject(settings, Formatting.Indented));
        }
    }
}
