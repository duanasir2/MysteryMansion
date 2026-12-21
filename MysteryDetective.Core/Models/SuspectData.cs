using System.Collections.Generic;

namespace MysteryDetective.Core.Models
{
    public class SuspectData
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }

        // ---------- Story data added for the complete game ----------

        // Job or position, e.g. "Head Butler"
        public string Role { get; set; }

        // Lines spoken during the interrogation, in order
        public List<string> Interrogation { get; set; }

        // The detective's questions; question N is asked before answer N
        public List<string> Questions { get; set; }

        // Extra reactions: clue ID -> what the suspect says
        // if the detective already holds that clue
        public Dictionary<string, string> EvidenceResponses { get; set; }

        // Where the suspect CLAIMS to have been (revealed by interrogation)
        public List<TimeWindow> Schedule { get; set; }
    }
}
