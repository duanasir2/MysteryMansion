using System.Collections.Generic;

namespace MysteryDetective.Core.Models
{
    public class ClueData
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public string FoundAt { get; set; }

        // ---------- Story data added for the complete game ----------

        // Closer analysis shown in the Evidence Journal after collection
        public string Detail { get; set; }

        // 1 - 100. Used by the MaxHeap to rank evidence
        public int Importance { get; set; }

        // Suspect IDs this clue may relate to (can be misleading)
        public List<string> PointsTo { get; set; }
    }
}
