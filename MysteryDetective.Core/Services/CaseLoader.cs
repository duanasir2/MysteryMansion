using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using MysteryDetective.Core.Models;
using MysteryDetective.Core.DataStructures;
using MysteryDetective.Core.Algorithms;

namespace MysteryDetective.Core.Services
{
    public class CaseLoader
    {
        public CaseData LoadCase(string filePath, Graph mansionGraph)
        {
            if (!File.Exists(filePath))
                throw new FileNotFoundException(
                    "Case JSON file was not found."
                );

            string json = File.ReadAllText(filePath);

            CaseData caseData =
                JsonConvert.DeserializeObject<CaseData>(json);

            if (caseData == null)
                throw new InvalidOperationException(
                    "Invalid case data."
                );

            if (string.IsNullOrWhiteSpace(caseData.CaseId) ||
                string.IsNullOrWhiteSpace(caseData.Title) ||
                string.IsNullOrWhiteSpace(caseData.Description))
            {
                throw new InvalidOperationException(
                    "Case information is incomplete."
                );
            }

            if (caseData.Suspects == null ||
                caseData.Clues == null)
            {
                throw new InvalidOperationException(
                    "Suspects or clues information is missing."
                );
            }

            HashSet<string> suspectIds = new HashSet<string>();

            foreach (SuspectData suspect in caseData.Suspects)
            {
                if (suspect == null ||
                    string.IsNullOrWhiteSpace(suspect.Id) ||
                    string.IsNullOrWhiteSpace(suspect.Name) ||
                    string.IsNullOrWhiteSpace(suspect.Description))
                {
                    throw new InvalidOperationException(
                        "Suspect information is incomplete."
                    );
                }

                if (!suspectIds.Add(suspect.Id))
                    throw new InvalidOperationException(
                        "Duplicate suspect ID: " + suspect.Id
                    );
            }

            HashSet<string> clueIds = new HashSet<string>();

            foreach (ClueData clue in caseData.Clues)
            {
                if (clue == null ||
                    string.IsNullOrWhiteSpace(clue.Id) ||
                    string.IsNullOrWhiteSpace(clue.Name) ||
                    string.IsNullOrWhiteSpace(clue.Description) ||
                    string.IsNullOrWhiteSpace(clue.FoundAt))
                {
                    throw new InvalidOperationException(
                        "Clue information is incomplete."
                    );
                }

                if (!clueIds.Add(clue.Id))
                    throw new InvalidOperationException(
                        "Duplicate clue ID: " + clue.Id
                    );

                if (mansionGraph == null ||
                    !mansionGraph.ContainsVertex(clue.FoundAt))
                {
                    throw new InvalidOperationException(
                        "Clue room does not exist: " + clue.FoundAt
                    );
                }
            }

            ValidateStoryData(caseData, mansionGraph, suspectIds, clueIds);

            return caseData;
        }

        // Checks the optional story fields (culprit, evidence,
        // schedules, dialogue). Older case files without these
        // fields still load; missing lists become empty lists.
        private void ValidateStoryData(
            CaseData caseData,
            Graph mansionGraph,
            HashSet<string> suspectIds,
            HashSet<string> clueIds)
        {
            IntervalChecker checker = new IntervalChecker();

            if (caseData.RequiredEvidence == null)
                caseData.RequiredEvidence = new List<string>();

            if (!string.IsNullOrWhiteSpace(caseData.CulpritId) &&
                !suspectIds.Contains(caseData.CulpritId))
            {
                throw new InvalidOperationException(
                    "Culprit is not one of the suspects."
                );
            }

            foreach (string clueId in caseData.RequiredEvidence)
            {
                if (!clueIds.Contains(clueId))
                    throw new InvalidOperationException(
                        "Required evidence does not exist: " + clueId
                    );
            }

            if (caseData.MinCluesForAccusation < 0 ||
                caseData.MinCluesForAccusation > caseData.Clues.Count)
            {
                throw new InvalidOperationException(
                    "minCluesForAccusation is out of range."
                );
            }

            if (caseData.CrimeWindow != null)
            {
                ValidateWindow(caseData.CrimeWindow, mansionGraph, checker);
            }

            foreach (ClueData clue in caseData.Clues)
            {
                if (clue.PointsTo == null)
                    clue.PointsTo = new List<string>();

                if (clue.Importance < 0 || clue.Importance > 100)
                    throw new InvalidOperationException(
                        "Clue importance must be between 0 and 100: " + clue.Id
                    );

                foreach (string suspectId in clue.PointsTo)
                {
                    if (!suspectIds.Contains(suspectId))
                        throw new InvalidOperationException(
                            "Clue " + clue.Id + " points to an unknown suspect: " + suspectId
                        );
                }
            }

            foreach (SuspectData suspect in caseData.Suspects)
            {
                if (suspect.Interrogation == null)
                    suspect.Interrogation = new List<string>();

                if (suspect.Questions == null)
                    suspect.Questions = new List<string>();

                if (suspect.EvidenceResponses == null)
                    suspect.EvidenceResponses = new Dictionary<string, string>();

                if (suspect.Schedule == null)
                    suspect.Schedule = new List<TimeWindow>();

                foreach (string clueId in suspect.EvidenceResponses.Keys)
                {
                    if (!clueIds.Contains(clueId))
                        throw new InvalidOperationException(
                            "Suspect " + suspect.Id + " reacts to an unknown clue: " + clueId
                        );
                }

                foreach (TimeWindow window in suspect.Schedule)
                {
                    ValidateWindow(window, mansionGraph, checker);
                }
            }
        }

        private void ValidateWindow(
            TimeWindow window,
            Graph mansionGraph,
            IntervalChecker checker)
        {
            if (window == null ||
                !checker.IsValidInterval(window.StartTime, window.EndTime))
            {
                throw new InvalidOperationException(
                    "A time interval is invalid."
                );
            }

            if (mansionGraph == null ||
                !mansionGraph.ContainsVertex(window.RoomId))
            {
                throw new InvalidOperationException(
                    "Time interval room does not exist: " + window.RoomId
                );
            }
        }
    }
}
