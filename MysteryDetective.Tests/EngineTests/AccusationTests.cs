using System;
using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MysteryDetective.Engine.Managers;
using MysteryDetective.Engine.Validation;

namespace MysteryDetective.Tests
{
    [TestClass]
    public class AccusationTests
    {
        // Collects every clue and interrogates every suspect
        private GameSession CreateReadyGame()
        {
            GameSession game = new GameSession(
                TestData.CreateCase(), TestData.CreateGraph(), "R01", TestData.CreateMansion());

            game.CollectClue("C01");
            game.MovePlayer("R04");
            game.CollectClue("C02");
            game.MovePlayer("R03");
            game.CollectClue("C03");

            game.Interrogate("S01");
            game.Interrogate("S02");
            game.Interrogate("S03");

            return game;
        }

        [TestMethod]
        public void CannotAccuse_BeforeEnoughEvidence()
        {
            GameSession game = new GameSession(
                TestData.CreateCase(), TestData.CreateGraph(), "R01");

            string reason;

            Assert.IsFalse(game.CanAccuse(out reason));
            Assert.IsTrue(reason.Contains("evidence"));
        }

        [TestMethod]
        public void CannotAccuse_BeforeAllInterrogations()
        {
            GameSession game = new GameSession(
                TestData.CreateCase(), TestData.CreateGraph(), "R01");

            game.CollectClue("C01");
            game.MovePlayer("R04");
            game.CollectClue("C02");

            string reason;

            Assert.IsFalse(game.CanAccuse(out reason));
            Assert.IsTrue(reason.Contains("Interrogate"));
        }

        [TestMethod]
        public void SubmitAccusation_TooEarly_Throws()
        {
            GameSession game = new GameSession(
                TestData.CreateCase(), TestData.CreateGraph(), "R01");

            bool thrown = false;

            try
            {
                game.SubmitAccusation("S02", new List<string> { "C02" });
            }
            catch (InvalidOperationException)
            {
                thrown = true;
            }

            Assert.IsTrue(thrown);
            Assert.IsFalse(game.IsFinished);
        }

        [TestMethod]
        public void CorrectSuspectAndEvidence_SolvesCase()
        {
            GameSession game = CreateReadyGame();

            AccusationResult result = game.SubmitAccusation(
                "S02", new List<string> { "C02", "C03" });

            Assert.AreEqual(AccusationOutcome.Solved, result.Outcome);
            Assert.IsTrue(result.IsCorrect);
            Assert.IsTrue(game.IsFinished);

            // every clue found and only the real proof presented
            Assert.AreEqual(0, result.UnrelatedEvidencePresented);
            Assert.AreEqual("Master Detective", game.GetCaseSummary().Rank);
        }

        [TestMethod]
        public void ExtraUnrelatedEvidence_StillSolves_WithLowerRank()
        {
            GameSession game = CreateReadyGame();

            AccusationResult result = game.SubmitAccusation(
                "S02", new List<string> { "C01", "C02", "C03" });

            Assert.AreEqual(AccusationOutcome.Solved, result.Outcome);
            Assert.AreEqual(1, result.UnrelatedEvidencePresented);
            Assert.AreEqual("Inspector", game.GetCaseSummary().Rank);
        }

        [TestMethod]
        public void CorrectSuspect_MissingEvidence_IsDismissed()
        {
            GameSession game = CreateReadyGame();

            AccusationResult result = game.SubmitAccusation(
                "S02", new List<string> { "C02" });

            Assert.AreEqual(AccusationOutcome.InsufficientEvidence, result.Outcome);
            Assert.AreEqual(1, result.RequiredEvidencePresented);
            Assert.AreEqual("Case Unsolved", game.GetCaseSummary().Rank);
        }

        [TestMethod]
        public void WrongSuspect_Fails()
        {
            GameSession game = CreateReadyGame();

            AccusationResult result = game.SubmitAccusation(
                "S01", new List<string> { "C02", "C03" });

            Assert.AreEqual(AccusationOutcome.WrongSuspect, result.Outcome);
            Assert.IsFalse(result.IsCorrect);
        }

        [TestMethod]
        public void UncollectedEvidence_DoesNotCount()
        {
            var validator = new AccusationValidator();

            AccusationResult result = validator.Validate(
                TestData.CreateCase(), "S02",
                new List<string> { "C02", "C03" },
                new HashSet<string> { "C02" });   // C03 not collected

            Assert.AreEqual(AccusationOutcome.InsufficientEvidence, result.Outcome);
        }

        [TestMethod]
        public void FinishedGame_BlocksFurtherActions()
        {
            GameSession game = CreateReadyGame();

            game.SubmitAccusation("S02", new List<string> { "C02", "C03" });

            string reason;
            Assert.IsFalse(game.CanAccuse(out reason));
            Assert.IsFalse(game.MovePlayer("R02"));
            Assert.IsFalse(game.UndoMove());
        }

        [TestMethod]
        public void CaseValidator_AcceptsTestCase_AndRejectsMissingCulprit()
        {
            CaseValidator validator = new CaseValidator();

            Assert.AreEqual(0, validator.Validate(
                TestData.CreateCase(), TestData.CreateGraph(), "R01").Count);

            var broken = TestData.CreateCase();
            broken.CulpritId = null;

            Assert.AreEqual(1, validator.Validate(broken, TestData.CreateGraph(), "R01").Count);
        }
    }
}
