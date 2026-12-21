namespace MysteryDetective.Core.Models
{
    // Player preferences, saved by SettingsService
    public class GameSettings
    {
        public bool SoundEffectsEnabled { get; set; }
        public bool MusicEnabled { get; set; }

        // 0 - 100
        public int MusicVolume { get; set; }

        public bool AnimationsEnabled { get; set; }
        public bool ShowRouteOnMap { get; set; }

        public GameSettings()
        {
            SoundEffectsEnabled = true;
            MusicEnabled = true;
            MusicVolume = 60;
            AnimationsEnabled = true;
            ShowRouteOnMap = true;
        }
    }
}
