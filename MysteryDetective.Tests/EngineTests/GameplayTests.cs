using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MysteryDetective.Engine.Managers;

namespace MysteryDetective.Tests
{
    [TestClass]
    public class GameplayTests
    {
        private GameSession CreateGame()
        {
            return new GameSession(
                TestData.CreateCase(), TestData.CreateGraph(), "R01", TestData.CreateMansion());
        }

        [TestMethod]
        public void Move_TracksVisitedRoomsAndTravelTime()
        {
            GameSession game = CreateGame();

            Assert.IsTrue(game.IsVisited("R01"));
            Assert.IsFalse(game.IsVisited("R02"));

            game.MovePlayer("R02");
            game.MovePlayer("R03");

            Assert.IsTrue(game.IsVisited("R03"));
            Assert.AreEqual(3, game.GetVisitedCount());
            Assert.AreEqual(5, game.TotalTravelTime);
            Assert.AreEqual(2, game.MoveCount);
        }

        [TestMethod]
        public void Undo_RevertsTravelTimeInStackOrder()
        {
            GameSession game = CreateGame();

            game.MovePlayer("R02");
            game.MovePlayer("R03");

            Assert.AreEqual(2, game.UndoDepth);
            Assert.AreEqual("R02", game.PeekUndoRoom());

            Assert.IsTrue(game.UndoMove());
            Assert.AreEqual("R02", game.Player.CurrentRoomId);
            Assert.AreEqual(2, game.TotalTravelTime);

            Assert.IsTrue(game.UndoMove());
            Assert.AreEqual("R01", game.Player.CurrentRoomId);
            Assert.AreEqual(0, game.TotalTravelTime);

            Assert.IsFalse(game.UndoMove());
        }

        [TestMethod]
        public void BlockedMove_QueuesWarning()
        {
            GameSession game = CreateGame();
            game.Notifications.Clear();

            Assert.IsFalse(game.MovePlayer("R03"));
            Assert.AreEqual("R01", game.Player.CurrentRoomId);

            GameNotification note = game.Notifications.Next();
            Assert.AreEqual(NotificationType.Warning, note.Type);
        }

        [TestMethod]
        public void Notifications_AreFirstInFirstOut()
        {
            GameSession game = CreateGame();
            game.Notifications.Clear();

            game.CollectClue("C01");
            game.MovePlayer("R02");

            Assert.AreEqual(2, game.Notifications.PendingCount);
            Assert.AreEqual(NotificationType.Evidence, game.Notifications.Next().Type);
            Assert.AreEqual(NotificationType.Info, game.Notifications.Next().Type);
            Assert.IsNull(game.Notifications.Next());
        }

        [TestMethod]
        public void Interrogation_IncludesEvidenceReactions()
        {
            GameSession game = CreateGame();

            game.CollectClue("C01");   // Alice reacts to C01

            InterrogationResult result = game.Interrogate("S01");

            Assert.IsNotNull(result);
            Assert.AreEqual(1, result.EvidenceReactions);
            Assert.AreEqual(3, result.Lines.Count);
            Assert.AreEqual(3, result.CreateDialogueQueue().Count);
            Assert.AreEqual(3, game.GetTranscript("S01").Count);
            Assert.IsNull(game.Interrogate("S01"));
        }

        [TestMethod]
        public void Interrogation_WithoutEvidence_HasNoReactions()
        {
            GameSession game = CreateGame();

            InterrogationResult result = game.Interrogate("S01");

            Assert.AreEqual(0, result.EvidenceReactions);
            Assert.AreEqual("I was cooking.", result.CreateDialogueQueue().Dequeue());
        }

        [TestMethod]
        public void Timeline_ShowsOnlyInterrogatedSuspects_AndFindsWitnesses()
        {
            GameSession game = CreateGame();

            Assert.AreEqual(0, game.Timeline.GetKnownStatements().Count);

            game.Interrogate("S01");
            game.Interrogate("S03");

            List<TimelineEntry> entries = game.Timeline.GetKnownStatements();
            Assert.AreEqual(2, entries.Count);

            TimelineEntry alice = entries[0];
            Assert.AreEqual("S01", alice.SuspectId);
            Assert.IsTrue(alice.DuringCrime);
            Assert.AreEqual(20, alice.MinutesDuringCrime);
            Assert.AreEqual(1, alice.DoorsFromCrimeScene);
            CollectionAssert.Contains(alice.Witnesses, "Carol");
        }

        [TestMethod]
        public void Search_FindsCluesOnlyAfterCollection()
        {
            GameSession game = CreateGame();

            Assert.AreEqual(0, game.Search.Search("glove").Count);

            game.CollectClue("C01");

            List<SearchResult> results = game.Search.Search("glove");
            Assert.AreEqual(1, results.Count);
            Assert.AreEqual("clue", results[0].Kind);
            Assert.AreEqual("C01", results[0].Id);

            // "gard" matches Bob the Gardener AND the Garden room
            List<string> kinds = new List<string>();
            foreach (SearchResult r in game.Search.Search("gard"))
                kinds.Add(r.Kind + ":" + r.Id);

            CollectionAssert.Contains(kinds, "suspect:S02");
            CollectionAssert.Contains(kinds, "room:R04");
            Assert.AreEqual("room", game.Search.Search("vau")[0].Kind);
        }

        [TestMethod]
        public void EvidenceRanking_UsesImportance()
        {
            GameSession game = CreateGame();

            game.CollectClue("C01");
            game.MovePlayer("R04");
            game.CollectClue("C02");
            game.MovePlayer("R03");
            game.CollectClue("C03");

            List<string> ids = new List<string>();
            foreach (var clue in game.Clues.GetCollectedCluesByImportance())
                ids.Add(clue.Id);

            CollectionAssert.AreEqual(new List<string> { "C03", "C02", "C01" }, ids);
        }

        [TestMethod]
        public void Routes_UseTheRightAlgorithms()
        {
            GameSession game = CreateGame();

            RouteInfo fastest = game.Routes.GetFastestRoute("R02", "R04");
            RouteInfo fewest = game.Routes.GetFewestDoorsRoute("R02", "R04");

            Assert.AreEqual(4, fastest.TotalTravelTime);   // R02-R03-R04 = 3 + 1
            Assert.AreEqual(2, fewest.DoorCount);
            Assert.AreEqual(4, game.Routes.GetExplorationOrder("R01").Count);
        }

        [TestMethod]
        public void Progress_CountsCluesAndSuspects()
        {
            GameSession game = CreateGame();

            Assert.AreEqual(0, game.Investigation.GetProgressPercent());

            game.CollectClue("C01");
            game.Interrogate("S01");

            // 2 of 6 tasks
            Assert.AreEqual(33, game.Investigation.GetProgressPercent());
        }
    }
}
