using MysteryDetective.Core.Models;
using MysteryDetective.Core.Services;
using MysteryDetective.Engine.Managers;

namespace MysteryDetective.UI
{
    // Objects shared by all screens for the whole time the app runs
    public static class AppState
    {
        public static SettingsService SettingsService { get; private set; }
        public static SaveGameService SaveService { get; private set; }
        public static GameSettings Settings { get; private set; }
        public static GameFactory Factory { get; private set; }

        public static void Initialize()
        {
            SettingsService = new SettingsService(
                SettingsService.GetDefaultSettingsPath());

            SaveService = new SaveGameService(
                SaveGameService.GetDefaultSavePath());

            Settings = SettingsService.Load();

            Factory = new GameFactory(Assets.CasesFolder);
        }

        public static void SaveSettings()
        {
            try
            {
                SettingsService.Save(Settings);
            }
            catch (System.Exception)
            {
                // Settings are a convenience; a failed save is not fatal
            }
        }

        public static bool AnimationsOn
        {
            get { return Settings == null || Settings.AnimationsEnabled; }
        }
    }
}
