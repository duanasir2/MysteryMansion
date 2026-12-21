using System.Collections.Generic;

namespace MysteryDetective.Core.Models
{
    // Layout of the explorable room scenes, loaded from Cases\scenes.json.
    // Positions use the size of the room pictures (ReferenceWidth x
    // ReferenceHeight pixels), so the UI can scale them to any size.
    public class ScenesData
    {
        public int ReferenceWidth { get; set; }
        public int ReferenceHeight { get; set; }

        public List<RoomScene> Rooms { get; set; }

        // Where each suspect waits in the mansion
        public List<SuspectPlacement> Suspects { get; set; }
    }

    public class RoomScene
    {
        public string RoomId { get; set; }

        // Height (in reference pixels) of the line the characters stand on
        public int FloorY { get; set; }

        // Objects the detective can search
        public List<HotspotData> Hotspots { get; set; }
    }

    public class HotspotData
    {
        public string Id { get; set; }
        public string Name { get; set; }

        // Clickable area in reference pixels
        public int X { get; set; }
        public int Y { get; set; }
        public int Width { get; set; }
        public int Height { get; set; }

        // Where the detective stands while searching (reference x)
        public int StandX { get; set; }

        // What the detective finds or notices
        public string Text { get; set; }

        // Clue hidden here (empty if nothing to collect)
        public string ClueId { get; set; }
    }

    public class SuspectPlacement
    {
        public string SuspectId { get; set; }
        public string RoomId { get; set; }

        // Reference x where the suspect stands
        public int X { get; set; }

        public bool FacingLeft { get; set; }
    }
}
