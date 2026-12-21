namespace MysteryDetective.Core.Models
{
    // A period of time spent in one room, for example
    // "Kitchen from 21:00 to 21:30".
    // Used for suspect schedules (alibis) and the crime window.
    public class TimeWindow
    {
        public string RoomId { get; set; }

        // Times use the 24-hour "HH:mm" format, e.g. "21:15"
        public string StartTime { get; set; }
        public string EndTime { get; set; }
    }
}
