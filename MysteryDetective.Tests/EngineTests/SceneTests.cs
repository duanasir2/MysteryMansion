using System.Collections.Generic;
using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MysteryDetective.Core.DataStructures;
using MysteryDetective.Core.Models;
using MysteryDetective.Core.Services;
using MysteryDetective.Engine.Managers;

namespace MysteryDetective.Tests
{
    [TestClass]
    public class SceneTests
    {
        // Test case + a small scene: C01 hidden in the Hall chest,
        // Alice waits in the Lounge (R02)
        private GameSession CreateGame()
        {
            GameSession game = new GameSession(
                TestData.CreateCase(), TestData.CreateGraph(), "R01", TestData.CreateMansion());

            ScenesData scenes = new ScenesData
            {
                ReferenceWidth = 640,
                ReferenceHeight = 360,
                Rooms = new List<RoomScene>
                {
                    new RoomScene
                    {
                        RoomId = "R01", FloorY = 330,
                        Hotspots = new List<HotspotData>
                        {
                            new HotspotData { Id = "chest", Name = "Chest", X = 10, Y = 10, Width = 50, Height = 50, StandX = 40, Text = "A glove inside.", ClueId = "C01" },
                            new HotspotData { Id = "clock", Name = "Clock", X = 100, Y = 10, Width = 50, Height = 50, StandX = 120, Text = "Ticking." }
                        }
                    }
                },
                Suspects = new List<SuspectPlacement>
                {
                    new SuspectPlacement { SuspectId = "S01", RoomId = "R02", X = 300 }
                }
            };

            game.AttachScenes(scenes);
            return game;
        }

        [TestMethod]
        public void SearchHotspot_FindsHiddenClueOnce()
        {
            GameSession game = CreateGame();

            HotspotSearchResult first = game.SearchHotspot("chest");

            Assert.IsNotNull(first.FoundClue);
            Assert.AreEqual("C01", first.FoundClue.Id);
            Assert.IsTrue(first.FirstSearch);
            Assert.IsTrue(game.Clues.IsCollected("C01"));

            HotspotSearchResult second = game.SearchHotspot("chest");

            Assert.IsNull(second.FoundClue);
            Assert.IsFalse(second.FirstSearch);
            Assert.AreEqual(1, game.Clues.GetCollectedCount());
        }

        [TestMethod]
        public void SearchHotspot_EmptyObject_ReturnsTextOnly()
        {
            GameSession game = CreateGame();

            HotspotSearchResult result = game.SearchHotspot("clock");

            Assert.IsNull(result.FoundClue);
            Assert.AreEqual("Ticking.", result.Text);
            Assert.AreEqual(1, game.CountSearched("R01"));
        }

        [TestMethod]
        public void SearchHotspot_InAnotherRoom_IsRejected()
        {
            GameSession game = CreateGame();
            game.MovePlayer("R02");

            Assert.IsNull(game.SearchHotspot("chest"));
            Assert.IsFalse(game.Clues.IsCollected("C01"));
        }

        [TestMethod]
        public void TalkTo_RequiresSameRoom()
        {
            GameSession game = CreateGame();
            string reason;

            Assert.IsFalse(game.CanTalkTo("S01", out reason));
            Assert.IsTrue(reason.Contains("Lounge"));
            Assert.IsNull(game.TalkTo("S01"));

            game.MovePlayer("R02");

            Assert.IsTrue(game.CanTalkTo("S01", out reason));
            Assert.IsNotNull(game.TalkTo("S01"));
            Assert.IsFalse(game.CanTalkTo("S01", out reason));
        }

        [TestMethod]
        public void Conversation_AlternatesDetectiveAndSuspect()
        {
            GameSession game = CreateGame();
            game.CurrentCase.Suspects[0].Questions = new List<string> { "Where were you?", "Anything else?" };

            game.SearchHotspot("chest");   // Alice reacts to C01
            game.MovePlayer("R02");

            InterrogationResult result = game.TalkTo("S01");
            MyQueue queue = result.CreateConversationQueue();

            Assert.AreEqual("D|Where were you?", queue.Dequeue());
            Assert.AreEqual("S|I was cooking.", queue.Dequeue());
            Assert.AreEqual("D|Anything else?", queue.Dequeue());
            Assert.AreEqual("S|Ask Bob.", queue.Dequeue());
            Assert.IsTrue(queue.Dequeue().StartsWith("D|What can you tell me about this torn glove"));
            Assert.AreEqual("S|That is my glove.", queue.Dequeue());
            Assert.IsTrue(queue.IsEmpty());
        }

        [TestMethod]
        public void SuspectsInRoom_UseScenePlacement()
        {
            GameSession game = CreateGame();

            Assert.AreEqual(0, game.GetSuspectsInRoom("R01").Count);
            Assert.AreEqual("S01", game.GetSuspectsInRoom("R02")[0].Id);
            Assert.AreEqual("R02", game.GetSuspectRoomId("S01"));
        }

        [TestMethod]
        public void SearchedHotspots_AreSavedAndRestored()
        {
            GameSession game = CreateGame();
            game.SearchHotspot("clock");

            SaveGameData data = game.CreateSaveData();
            string error;

            GameSession loaded = GameSession.FromSaveData(
                TestData.CreateCase(), TestData.CreateGraph(), TestData.CreateMansion(),
                game.Scenes, data, out error);

            Assert.IsNotNull(loaded, error);
            Assert.IsTrue(loaded.IsSearched("clock"));
            Assert.IsFalse(loaded.IsSearched("chest"));
        }

        [TestMethod]
        public void RealScenes_LoadAndHideEveryClueOnce()
        {
            Graph graph = new MansionLoader().LoadGraph(Path.Combine(TestData.CasesFolder, "mansion.json"));
            CaseData data = new CaseLoader().LoadCase(Path.Combine(TestData.CasesFolder, "case.json"), graph);

            ScenesData scenes = new SceneLoader().LoadScenes(
                Path.Combine(TestData.CasesFolder, "scenes.json"), graph, data);

            Assert.AreEqual(8, scenes.Rooms.Count);
            Assert.AreEqual(4, scenes.Suspects.Count);

            int hidden = 0;
            foreach (RoomScene room in scenes.Rooms)
                foreach (HotspotData spot in room.Hotspots)
                    if (!string.IsNullOrEmpty(spot.ClueId))
                        hidden++;

            Assert.AreEqual(6, hidden);
        }

        [TestMethod]
        public void RealGame_SolvedBySearchingAndTalking()
        {
            string error;
            GameSession game = new GameFactory(TestData.CasesFolder).CreateNewGame(out error);

            Assert.IsNotNull(game, error);
            Assert.IsTrue(game.HasScenes);

            // search everything in every room, talking to whoever is there
            string[] walk = { "R01", "R02", "R04", "R06", "R07", "R06", "R05", "R03" };

            for (int i = 0; i < walk.Length; i++)
            {
                if (i > 0)
                    Assert.IsTrue(game.MovePlayer(walk[i]), "Could not move to " + walk[i]);

                foreach (HotspotData spot in game.GetRoomScene(walk[i]).Hotspots)
                    Assert.IsNotNull(game.SearchHotspot(spot.Id));

                foreach (SuspectData suspect in game.GetSuspectsInRoom(walk[i]))
                    Assert.IsNotNull(game.TalkTo(suspect.Id));
            }

            Assert.AreEqual(6, game.Clues.GetCollectedCount());
            Assert.AreEqual(4, game.Investigation.Suspects.GetInterrogatedCount());

            Assert.IsTrue(game.SubmitAccusation(
                game.CurrentCase.CulpritId, game.CurrentCase.RequiredEvidence).IsCorrect);
        }
    }
}
