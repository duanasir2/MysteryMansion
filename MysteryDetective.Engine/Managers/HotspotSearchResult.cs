using MysteryDetective.Core.Models;

namespace MysteryDetective.Engine.Managers
{
    // What happened when the detective searched an object in a room
    public class HotspotSearchResult
    {
        public HotspotData Hotspot { get; set; }

        // What the detective notices
        public string Text { get; set; }

        // The clue found here, or null if nothing new was found
        public ClueData FoundClue { get; set; }

        // False if this object had been searched before
        public bool FirstSearch { get; set; }
    }
}
