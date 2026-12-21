using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using MysteryDetective.Core.Models;

namespace MysteryDetective.Core.Services
{
    // Saves and loads game progress as JSON.
    // A missing or damaged save file never crashes the game:
    // TryLoad simply returns false with a readable message.
    public class SaveGameService
    {
        private string saveFilePath;

        public SaveGameService(string saveFilePath)
        {
            if (string.IsNullOrWhiteSpace(saveFilePath))
                throw new ArgumentException("Save file path is required.");

            this.saveFilePath = saveFilePath;
        }

        public string SaveFilePath
        {
            get { return saveFilePath; }
        }

        // Default location: %AppData%\MysteryDetective\savegame.json
        public static string GetDefaultSavePath()
        {
            string folder = Path.Combine(
                Environment.GetFolderPath(
                    Environment.SpecialFolder.ApplicationData),
                "MysteryDetective");

            return Path.Combine(folder, "savegame.json");
        }

        public bool SaveExists()
        {
            return File.Exists(saveFilePath);
        }

        public void Save(SaveGameData data)
        {
            if (data == null)
                throw new ArgumentNullException("data");

            string folder = Path.GetDirectoryName(saveFilePath);

            if (!string.IsNullOrEmpty(folder) && !Directory.Exists(folder))
            {
                Directory.CreateDirectory(folder);
            }

            data.SavedAt = DateTime.Now;

            string json = JsonConvert.SerializeObject(
                data, Formatting.Indented);

            // Write to a temporary file first, then replace the real
            // file, so a crash while saving cannot corrupt the old save.
            string tempPath = saveFilePath + ".tmp";

            File.WriteAllText(tempPath, json);

            if (File.Exists(saveFilePath))
            {
                File.Delete(saveFilePath);
            }

            File.Move(tempPath, saveFilePath);
        }

        public bool TryLoad(out SaveGameData data, out string errorMessage)
        {
            data = null;
            errorMessage = null;

            if (!File.Exists(saveFilePath))
            {
                errorMessage = "No saved game was found.";
                return false;
            }

            try
            {
                string json = File.ReadAllText(saveFilePath);

                data = JsonConvert.DeserializeObject<SaveGameData>(json);
            }
            catch (Exception)
            {
                data = null;
            }

            if (data == null ||
                string.IsNullOrWhiteSpace(data.CaseId) ||
                string.IsNullOrWhiteSpace(data.CurrentRoomId))
            {
                data = null;
                errorMessage = "The saved game file is damaged and cannot be loaded.";
                return false;
            }

            // Older or hand-edited files may miss lists
            if (data.VisitedRoomIds == null)
                data.VisitedRoomIds = new List<string>();
            if (data.CollectedClueIds == null)
                data.CollectedClueIds = new List<string>();
            if (data.InterrogatedSuspectIds == null)
                data.InterrogatedSuspectIds = new List<string>();
            if (data.SearchedHotspotIds == null)
                data.SearchedHotspotIds = new List<string>();
            if (data.MovementHistory == null)
                data.MovementHistory = new List<string>();
            if (data.Transcripts == null)
                data.Transcripts = new Dictionary<string, List<string>>();

            return true;
        }

        public void DeleteSave()
        {
            if (File.Exists(saveFilePath))
            {
                File.Delete(saveFilePath);
            }
        }
    }
}
