using System.Collections.Generic;
using MysteryDetective.Core.Algorithms;
using MysteryDetective.Core.DataStructures;
using MysteryDetective.Core.Models;

namespace MysteryDetective.Engine.Validation
{
    // Checks that a loaded case can actually be played and solved.
    // Runs once when a new game starts.
    public class CaseValidator
    {
        // Returns a list of problems. An empty list means the case is fine.
        public List<string> Validate(
            CaseData currentCase,
            Graph mansionGraph,
            string startingRoomId)
        {
            List<string> problems = new List<string>();

            if (!mansionGraph.ContainsVertex(startingRoomId))
            {
                problems.Add("Starting room does not exist: " + startingRoomId);
                return problems;
            }

            // BFS: every room must be reachable from the start,
            // otherwise some clues could never be collected.
            BFS bfs = new BFS();

            HashSet<string> reachable = new HashSet<string>(
                bfs.Traverse(mansionGraph, startingRoomId));

            foreach (string roomId in mansionGraph.GetVertices())
            {
                if (!reachable.Contains(roomId))
                    problems.Add("Room cannot be reached: " + roomId);
            }

            foreach (ClueData clue in currentCase.Clues)
            {
                if (!reachable.Contains(clue.FoundAt))
                    problems.Add("Clue " + clue.Id + " is in an unreachable room.");
            }

            if (string.IsNullOrWhiteSpace(currentCase.CulpritId))
                problems.Add("No culprit is configured (culpritId).");

            if (currentCase.RequiredEvidence == null ||
                currentCase.RequiredEvidence.Count == 0)
            {
                problems.Add("No required evidence is configured (requiredEvidence).");
            }

            if (currentCase.CrimeWindow == null)
                problems.Add("No crime window is configured (crimeWindow).");

            return problems;
        }
    }
}
