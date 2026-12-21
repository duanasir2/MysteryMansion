using System;
using System.Collections.Generic;
using MysteryDetective.Core.Models;
using MysteryDetective.Core.DataStructures;

namespace MysteryDetective.Engine.Managers
{
    public class ClueManager
    {
        private List<ClueData> clues;
        private HashSet<string> collectedClueIds;

        public ClueManager(CaseData currentCase)
        {
            if (currentCase == null)
                throw new ArgumentNullException("currentCase");

            if (currentCase.Clues == null)
                throw new InvalidOperationException("Clue list is missing.");

            clues = currentCase.Clues;
            collectedClueIds = new HashSet<string>();
        }

        // Get all clues
        public List<ClueData> GetAllClues()
        {
            return new List<ClueData>(clues);
        }

        // Get clues available in a particular room
        public List<ClueData> GetCluesInRoom(string roomId)
        {
            List<ClueData> roomClues = new List<ClueData>();

            if (string.IsNullOrWhiteSpace(roomId))
                return roomClues;

            foreach (ClueData clue in clues)
            {
                if (clue.FoundAt == roomId &&
                    !collectedClueIds.Contains(clue.Id))
                {
                    roomClues.Add(clue);
                }
            }

            return roomClues;
        }

        // Collect a clue from the player's current room
        public bool CollectClue(string clueId, string currentRoomId)
        {
            if (string.IsNullOrWhiteSpace(clueId) ||
                string.IsNullOrWhiteSpace(currentRoomId))
                return false;

            foreach (ClueData clue in clues)
            {
                if (clue.Id == clueId)
                {
                    if (clue.FoundAt != currentRoomId)
                        return false;

                    if (collectedClueIds.Contains(clueId))
                        return false;

                    collectedClueIds.Add(clueId);

                    return true;
                }
            }

            return false;
        }

        // Check whether a clue is collected
        public bool IsCollected(string clueId)
        {
            return collectedClueIds.Contains(clueId);
        }

        // Get total collected clues
        public int GetCollectedCount()
        {
            return collectedClueIds.Count;
        }

        // Find a clue by its ID (null if not found)
        public ClueData GetClueById(string clueId)
        {
            foreach (ClueData clue in clues)
            {
                if (clue.Id == clueId)
                    return clue;
            }

            return null;
        }

        // Collected clues in the order they appear in the case file
        public List<ClueData> GetCollectedClues()
        {
            List<ClueData> result = new List<ClueData>();

            foreach (ClueData clue in clues)
            {
                if (collectedClueIds.Contains(clue.Id))
                    result.Add(clue);
            }

            return result;
        }

        // Clues not collected yet
        public List<ClueData> GetPendingClues()
        {
            List<ClueData> result = new List<ClueData>();

            foreach (ClueData clue in clues)
            {
                if (!collectedClueIds.Contains(clue.Id))
                    result.Add(clue);
            }

            return result;
        }

        // MAX HEAP: collected clues ranked from most to least important.
        // Every clue is inserted with its importance as the priority,
        // then ExtractMaxItem() always returns the most important one left.
        public List<ClueData> GetCollectedCluesByImportance()
        {
            MaxHeap heap = new MaxHeap();

            foreach (ClueData clue in GetCollectedClues())
            {
                heap.Insert(clue.Importance, clue.Id);
            }

            List<ClueData> ranked = new List<ClueData>();

            while (heap.Count > 0)
            {
                ranked.Add(GetClueById(heap.ExtractMaxItem()));
            }

            return ranked;
        }

        // Used only when a saved game is loaded (skips the room check)
        public bool RestoreCollected(string clueId)
        {
            if (GetClueById(clueId) == null)
                return false;

            collectedClueIds.Add(clueId);
            return true;
        }
    }
}
