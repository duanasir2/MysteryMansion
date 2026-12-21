using System;
using System.Collections.Generic;
using System.IO;
using System.Media;
using System.Runtime.InteropServices;
using System.Text;

namespace MysteryDetective.UI
{
    // Sound effects use SoundPlayer (WAV files).
    // Background music uses the Windows MCI player (winmm.dll), which
    // can loop and can play at the same time as sound effects.
    // No NuGet packages are needed. Every call is protected, so a
    // missing file or sound device never stops the game.
    public static class AudioManager
    {
        [DllImport("winmm.dll", CharSet = CharSet.Unicode)]
        private static extern int mciSendString(
            string command, StringBuilder returnValue, int returnLength, IntPtr callback);

        private const string MusicAlias = "mdmusic";

        private static Dictionary<string, SoundPlayer> players =
            new Dictionary<string, SoundPlayer>();

        private static bool musicOpen;
        private static bool musicAvailable = true;

        public static void PlaySfx(string name)
        {
            if (AppState.Settings != null && !AppState.Settings.SoundEffectsEnabled)
                return;

            try
            {
                SoundPlayer player;

                if (!players.TryGetValue(name, out player))
                {
                    string path = Assets.SoundPath(name);

                    if (!File.Exists(path))
                        return;

                    player = new SoundPlayer(path);
                    player.Load();
                    players[name] = player;
                }

                player.Play();
            }
            catch (Exception)
            {
                // No sound device or unreadable file: stay silent
            }
        }

        public static void StartMusic()
        {
            if (AppState.Settings != null && !AppState.Settings.MusicEnabled)
                return;

            if (!musicAvailable || musicOpen)
                return;

            string path = Assets.SoundPath("music_theme");

            if (!File.Exists(path))
                return;

            try
            {
                // "mpegvideo" uses DirectShow, which supports looping with "repeat"
                Send("open \"" + path + "\" type mpegvideo alias " + MusicAlias);
                Send("play " + MusicAlias + " repeat");
                musicOpen = true;
                ApplyVolume();
            }
            catch (Exception)
            {
                // winmm.dll not available (e.g. not running on Windows)
                musicAvailable = false;
            }
        }

        public static void StopMusic()
        {
            if (!musicOpen)
                return;

            try
            {
                Send("stop " + MusicAlias);
                Send("close " + MusicAlias);
            }
            catch (Exception)
            {
            }

            musicOpen = false;
        }

        // Call after the settings change
        public static void ApplySettings()
        {
            if (AppState.Settings == null)
                return;

            if (AppState.Settings.MusicEnabled)
            {
                StartMusic();
                ApplyVolume();
            }
            else
            {
                StopMusic();
            }
        }

        private static void ApplyVolume()
        {
            if (!musicOpen || AppState.Settings == null)
                return;

            try
            {
                // MCI volume range is 0 - 1000
                int volume = AppState.Settings.MusicVolume * 10;
                Send("setaudio " + MusicAlias + " volume to " + volume);
            }
            catch (Exception)
            {
            }
        }

        private static void Send(string command)
        {
            mciSendString(command, null, 0, IntPtr.Zero);
        }
    }
}
