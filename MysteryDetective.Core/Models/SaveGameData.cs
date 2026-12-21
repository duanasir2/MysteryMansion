using System;
using System.Collections.Generic;

namespace MysteryDetective.Core.Models
{
    // Everything needed to continue a game later.
    // Written to and read from JSON by SaveGameService.
    public class SaveGameData
    {
        public int SaveVersion { get; set; }
        public string CaseId { get; set; }
        public DateTime SavedAt { get; set; }

        public string CurrentRoomId { get; set; }

        public List<string> VisitedRoomIds { get; set; }
        public List<string> CollectedClueIds { get; set; }
        public List<string> InterrogatedSuspectIds { get; set; }

        // Undo history, oldest move first (bottom of the stack first)
        public List<string> MovementHistory { get; set; }

        // Hotspots the detective has already searched
        public List<string> SearchedHotspotIds { get; set; }

        // Interrogation transcripts: suspect ID -> lines heard
        public Dictionary<string, List<string>> Transcripts { get; set; }

        public int TotalTravelTime { get; set; }
        public int MoveCount { get; set; }

        // Real time spent playing, in seconds
        public int PlaySeconds { get; set; }

        public SaveGameData()
        {
            SaveVersion = 1;
            VisitedRoomIds = new List<string>();
            CollectedClueIds = new List<string>();
            InterrogatedSuspectIds = new List<string>();
            MovementHistory = new List<string>();
            SearchedHotspotIds = new List<string>();
            Transcripts = new Dictionary<string, List<string>>();
        }
    }
}
