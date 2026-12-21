using System.Collections.Generic;
using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MysteryDetective.Core.Algorithms;
using MysteryDetective.Core.DataStructures;
using MysteryDetective.Core.Models;
using MysteryDetective.Core.Services;
using MysteryDetective.Engine.Managers;
using MysteryDetective.Engine.Validation;

namespace MysteryDetective.Tests
{
    // Loads the REAL mansion.json and case.json used by the game
    [TestClass]
    public class RealCaseTests
    {
        private string MansionPath
        {
            get { return Path.Combine(TestData.CasesFolder, "mansion.json"); }
        }

        private string CasePath
        {
            get { return Path.Combine(TestData.CasesFolder, "case.json"); }
        }

        [TestMethod]
        public void Mansion_HasEightRoomsAndNineDoors()
        {
            Graph graph = new MansionLoader().LoadGraph(MansionPath);

            int edgeEnds = 0;
            foreach (string room in graph.GetVertices())
                edgeEnds += graph.GetNeighbours(room).Count;

            Assert.AreEqual(8, graph.GetVertexCount());
            Assert.AreEqual(9, edgeEnds / 2);   // every door is counted from both sides
            Assert.AreEqual(3, graph.GetTravelTime("R07", "R08"));
        }

        [TestMethod]
        public void Mansion_ShortestTimesFromEntrance()
        {
            Graph graph = new MansionLoader().LoadGraph(MansionPath);
            Dictionary<string, int> times = new Dijkstra().FindShortestPaths(graph, "R01");

            Assert.AreEqual(7, times["R06"]);
            Assert.AreEqual(12, times["R08"]);
        }

        [TestMethod]
        public void Mansion_DfsOrderFromEntrance()
        {
            Graph graph = new MansionLoader().LoadGraph(MansionPath);

            CollectionAssert.AreEqual(
                new List<string> { "R01", "R02", "R04", "R06", "R05", "R03", "R07", "R08" },
                new DFS().Traverse(graph, "R01"));
        }

        [TestMethod]
        public void Case_LoadsWithStoryData()
        {
            Graph graph = new MansionLoader().LoadGraph(MansionPath);
            CaseData data = new CaseLoader().LoadCase(CasePath, graph);

            Assert.AreEqual("CASE001", data.CaseId);
            Assert.AreEqual(4, data.Suspects.Count);
            Assert.AreEqual(6, data.Clues.Count);
            Assert.IsFalse(string.IsNullOrEmpty(data.CulpritId));
            Assert.IsTrue(data.RequiredEvidence.Count > 0);
            Assert.AreEqual(0, new CaseValidator().Validate(data, graph, "R01").Count);

            foreach (SuspectData suspect in data.Suspects)
            {
                Assert.IsTrue(suspect.Interrogation.Count > 0, suspect.Name + " has no dialogue");
                Assert.IsTrue(suspect.Schedule.Count > 0, suspect.Name + " has no schedule");
            }
        }

        [TestMethod]
        public void Case_OriginalValuesAreUnchanged()
        {
            Graph graph = new MansionLoader().LoadGraph(MansionPath);
            CaseData data = new CaseLoader().LoadCase(CasePath, graph);

            Assert.AreEqual("The Mystery of the Missing Diamond", data.Title);
            Assert.AreEqual("Mr. Butler", data.Suspects[0].Name);
            Assert.AreEqual("Broken Glass", data.Clues[0].Name);
            Assert.AreEqual("R01", data.Clues[0].FoundAt);
            Assert.AreEqual("R06", data.Clues[5].FoundAt);
        }

        [TestMethod]
        public void GameFactory_StartsNewGameAtEntrance()
        {
            string error;
            GameSession game = new GameFactory(TestData.CasesFolder).CreateNewGame(out error);

            Assert.IsNotNull(game, error);
            Assert.AreEqual("R01", game.Player.CurrentRoomId);
            Assert.AreEqual("Entrance Hall", game.GetRoomName("R01"));
        }

        [TestMethod]
        public void GameFactory_MissingFolder_ReturnsError()
        {
            string error;
            GameSession game = new GameFactory(Path.Combine(TestData.CasesFolder, "nope")).CreateNewGame(out error);

            Assert.IsNull(game);
            Assert.IsFalse(string.IsNullOrEmpty(error));
        }

        [TestMethod]
        public void RealCase_CanBeSolved()
        {
            string error;
            GameSession game = new GameFactory(TestData.CasesFolder).CreateNewGame(out error);

            // Walk the mansion and collect everything using only legal moves
            string[] walk = { "R02", "R04", "R06", "R05", "R03" };

            foreach (string room in walk)
            {
                foreach (ClueData clue in game.Clues.GetCluesInRoom(game.Player.CurrentRoomId))
                    game.CollectClue(clue.Id);

                Assert.IsTrue(game.MovePlayer(room), "Could not move to " + room);
            }

            foreach (ClueData clue in game.Clues.GetCluesInRoom(game.Player.CurrentRoomId))
                game.CollectClue(clue.Id);

            foreach (SuspectData suspect in game.CurrentCase.Suspects)
                game.Interrogate(suspect.Id);

            Assert.AreEqual(6, game.Clues.GetCollectedCount());

            AccusationResult result = game.SubmitAccusation(
                game.CurrentCase.CulpritId, game.CurrentCase.RequiredEvidence);

            Assert.AreEqual(AccusationOutcome.Solved, result.Outcome);
        }
    }
}
