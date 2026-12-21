using System;
using System.Collections.Generic;
using MysteryDetective.Core.Models;

namespace MysteryDetective.Engine.Validation
{
    public enum AccusationOutcome
    {
        // Right suspect and all required evidence presented
        Solved,

        // Right suspect, but the evidence does not prove it
        InsufficientEvidence,

        // The accused person is innocent
        WrongSuspect
    }

    public class AccusationResult
    {
        public AccusationOutcome Outcome { get; set; }

        public string AccusedId { get; set; }
        public string AccusedName { get; set; }

        public int RequiredEvidenceCount { get; set; }
        public int RequiredEvidencePresented { get; set; }

        // Selected clues that are not part of the proof
        public int UnrelatedEvidencePresented { get; set; }

        public string Headline { get; set; }
        public string Message { get; set; }

        public bool IsCorrect
        {
            get { return Outcome == AccusationOutcome.Solved; }
        }
    }

    // Decides whether an accusation solves the case.
    // The correct answer comes only from the case data
    // (culpritId and requiredEvidence), never from the UI.
    public class AccusationValidator
    {
        public AccusationResult Validate(
            CaseData currentCase,
            string accusedId,
            List<string> selectedEvidence,
            HashSet<string> collectedClueIds)
        {
            if (currentCase == null)
                throw new ArgumentNullException("currentCase");

            if (string.IsNullOrWhiteSpace(currentCase.CulpritId))
                throw new InvalidOperationException(
                    "This case has no culprit configured.");

            if (selectedEvidence == null)
                selectedEvidence = new List<string>();

            if (collectedClueIds == null)
                collectedClueIds = new HashSet<string>();

            SuspectData accused = null;

            foreach (SuspectData suspect in currentCase.Suspects)
            {
                if (suspect.Id == accusedId)
                    accused = suspect;
            }

            if (accused == null)
                throw new ArgumentException("Unknown suspect: " + accusedId);

            List<string> required = currentCase.RequiredEvidence ??
                                    new List<string>();

            // Only evidence the detective actually holds counts.
            // Duplicates are ignored.
            HashSet<string> presented = new HashSet<string>();

            foreach (string clueId in selectedEvidence)
            {
                if (collectedClueIds.Contains(clueId))
                    presented.Add(clueId);
            }

            int requiredPresented = 0;

            foreach (string clueId in required)
            {
                if (presented.Contains(clueId))
                    requiredPresented++;
            }

            AccusationResult result = new AccusationResult();

            result.AccusedId = accused.Id;
            result.AccusedName = accused.Name;
            result.RequiredEvidenceCount = required.Count;
            result.RequiredEvidencePresented = requiredPresented;
            result.UnrelatedEvidencePresented =
                presented.Count - requiredPresented;

            if (accused.Id != currentCase.CulpritId)
            {
                result.Outcome = AccusationOutcome.WrongSuspect;
                result.Headline = "THE WRONG PERSON";
                result.Message =
                    accused.Name + " is innocent. While the case collapses " +
                    "in court, the real thief slips away with the diamond.";
            }
            else if (requiredPresented < required.Count)
            {
                result.Outcome = AccusationOutcome.InsufficientEvidence;
                result.Headline = "CASE DISMISSED";
                result.Message =
                    "Your instinct was right, but the evidence you " +
                    "presented could not prove it. Without proof, " +
                    accused.Name + " walks free.";
            }
            else
            {
                result.Outcome = AccusationOutcome.Solved;
                result.Headline = "CASE SOLVED";
                result.Message =
                    "Your evidence leaves no room for doubt. " +
                    accused.Name + " confesses, and the diamond is recovered.";
            }

            return result;
        }
    }
}
