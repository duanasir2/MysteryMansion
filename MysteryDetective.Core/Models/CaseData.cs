using System.Collections.Generic;

namespace MysteryDetective.Core.Models
{
    public class CaseData
    {
        public string CaseId { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }

        public List<SuspectData> Suspects { get; set; }
        public List<ClueData> Clues { get; set; }

        // ---------- Story data added for the complete game ----------

        // Room where the player begins (defaults to R01 if empty)
        public string StartingRoomId { get; set; }

        // Where and when the crime happened.
        // Used by the timeline (IntervalChecker).
        public TimeWindow CrimeWindow { get; set; }

        // Secret answer. Only the AccusationValidator reads this.
        // The UI must never display it before the accusation.
        public string CulpritId { get; set; }

        // Clue IDs the player must present to prove the case
        public List<string> RequiredEvidence { get; set; }

        // How much investigation is needed before accusing
        public int MinCluesForAccusation { get; set; }
        public bool RequireAllInterrogations { get; set; }

        // Explanation shown on the result screen after the accusation
        public string Solution { get; set; }
    }
}
