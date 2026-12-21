using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MysteryDetective.Core.Models;
using MysteryDetective.Core.Services;
using MysteryDetective.Engine.Managers;

namespace MysteryDetective.Tests
{
    [TestClass]
    public class SaveLoadTests
    {
        private string NewTempPath()
        {
            return Path.Combine(Path.GetTempPath(), "md_test_" + Guid.NewGuid().ToString("N"), "save.json");
        }

        private void DeleteFolder(string filePath)
        {
            string folder = Path.GetDirectoryName(filePath);

            if (Directory.Exists(folder))
                Directory.Delete(folder, true);
        }

        [TestMethod]
        public void SaveAndLoad_RestoresProgress()
        {
            string path = NewTempPath();

            try
            {
                GameSession game = new GameSession(
                    TestData.CreateCase(), TestData.CreateGraph(), "R01", TestData.CreateMansion());

                game.CollectClue("C01");
                game.MovePlayer("R02");
                game.MovePlayer("R03");
                game.CollectClue("C03");
                game.Interrogate("S01");
                game.AddPlayTime(42);

                SaveGameService service = new SaveGameService(path);
                service.Save(game.CreateSaveData());

                SaveGameData data;
                string error;

                Assert.IsTrue(service.TryLoad(out data, out error));

                GameSession loaded = GameSession.FromSaveData(
                    TestData.CreateCase(), TestData.CreateGraph(), TestData.CreateMansion(), data, out error);

                Assert.IsNotNull(loaded, error);
                Assert.AreEqual("R03", loaded.Player.CurrentRoomId);
                Assert.AreEqual(2, loaded.Clues.GetCollectedCount());
                Assert.AreEqual(2, loaded.Player.CollectedClues);
                Assert.IsTrue(loaded.Investigation.Suspects.IsInterrogated("S01"));
                Assert.IsTrue(loaded.IsVisited("R02"));
                Assert.AreEqual(5, loaded.TotalTravelTime);
                Assert.AreEqual(42, loaded.PlaySeconds);
                // 2 dialogue lines + 1 reaction to the Torn Glove (C01)
                Assert.AreEqual(3, loaded.GetTranscript("S01").Count);

                // the undo history (stack) is restored in the right order
                Assert.IsTrue(loaded.UndoMove());
                Assert.AreEqual("R02", loaded.Player.CurrentRoomId);
                Assert.IsTrue(loaded.UndoMove());
                Assert.AreEqual("R01", loaded.Player.CurrentRoomId);
            }
            finally
            {
                DeleteFolder(path);
            }
        }

        [TestMethod]
        public void TryLoad_MissingFile_ReturnsFalse()
        {
            SaveGameData data;
            string error;

            Assert.IsFalse(new SaveGameService(NewTempPath()).TryLoad(out data, out error));
            Assert.IsNull(data);
            Assert.IsFalse(string.IsNullOrEmpty(error));
        }

        [TestMethod]
        public void TryLoad_CorruptFile_ReturnsFalse()
        {
            string path = NewTempPath();

            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(path, "{ this is not valid json");

                SaveGameData data;
                string error;

                Assert.IsFalse(new SaveGameService(path).TryLoad(out data, out error));
                Assert.IsTrue(error.Contains("damaged"));
            }
            finally
            {
                DeleteFolder(path);
            }
        }

        [TestMethod]
        public void FromSaveData_RejectsDifferentCaseOrUnknownClue()
        {
            string error;

            SaveGameData wrongCase = new SaveGameData { CaseId = "OTHER", CurrentRoomId = "R01" };
            Assert.IsNull(GameSession.FromSaveData(TestData.CreateCase(), TestData.CreateGraph(), null, wrongCase, out error));

            SaveGameData badClue = new SaveGameData { CaseId = "TEST", CurrentRoomId = "R01" };
            badClue.CollectedClueIds.Add("C99");
            Assert.IsNull(GameSession.FromSaveData(TestData.CreateCase(), TestData.CreateGraph(), null, badClue, out error));
            Assert.IsTrue(error.Contains("clue"));
        }

        [TestMethod]
        public void DeleteSave_RemovesFile()
        {
            string path = NewTempPath();

            try
            {
                SaveGameService service = new SaveGameService(path);
                service.Save(new SaveGameData { CaseId = "TEST", CurrentRoomId = "R01" });

                Assert.IsTrue(service.SaveExists());
                service.DeleteSave();
                Assert.IsFalse(service.SaveExists());
            }
            finally
            {
                DeleteFolder(path);
            }
        }

        [TestMethod]
        public void Settings_DamagedFile_FallsBackToDefaults()
        {
            string path = NewTempPath();

            try
            {
                SettingsService service = new SettingsService(path);

                GameSettings settings = service.Load();
                Assert.IsTrue(settings.MusicEnabled);

                settings.MusicEnabled = false;
                service.Save(settings);
                Assert.IsFalse(service.Load().MusicEnabled);

                File.WriteAllText(path, "<<broken>>");
                Assert.IsTrue(service.Load().MusicEnabled);
            }
            finally
            {
                DeleteFolder(path);
            }
        }
    }
}
