
using System;

namespace MysteryDetective.Core.Algorithms
{
    // Checks whether two time intervals overlap.
    // Times use "HH:mm". Intervals that only touch
    // (10:00-11:00 and 11:00-12:00) do NOT overlap.
    public class IntervalChecker
    {
        public bool HasOverlap(
            string start1,
            string end1,
            string start2,
            string end2)
        {
            TimeSpan firstStart =
                TimeSpan.Parse(start1);

            TimeSpan firstEnd =
                TimeSpan.Parse(end1);

            TimeSpan secondStart =
                TimeSpan.Parse(start2);

            TimeSpan secondEnd =
                TimeSpan.Parse(end2);

            if (firstStart >= firstEnd ||
                secondStart >= secondEnd)
            {
                throw new ArgumentException(
                    "Invalid time interval.");
            }

            return firstStart < secondEnd &&
                   secondStart < firstEnd;
        }

        // Minutes shared by two intervals (0 if they do not overlap).
        // Example: 21:00-21:30 and 21:15-21:45 share 15 minutes.
        public int GetOverlapMinutes(
            string start1,
            string end1,
            string start2,
            string end2)
        {
            if (!HasOverlap(start1, end1, start2, end2))
            {
                return 0;
            }

            TimeSpan laterStart = Max(
                TimeSpan.Parse(start1), TimeSpan.Parse(start2));

            TimeSpan earlierEnd = Min(
                TimeSpan.Parse(end1), TimeSpan.Parse(end2));

            return (int)(earlierEnd - laterStart).TotalMinutes;
        }

        // True if text is a valid "HH:mm" interval with start before end
        public bool IsValidInterval(string start, string end)
        {
            TimeSpan startTime;
            TimeSpan endTime;

            if (!TimeSpan.TryParse(start, out startTime) ||
                !TimeSpan.TryParse(end, out endTime))
            {
                return false;
            }

            return startTime < endTime;
        }

        private TimeSpan Max(TimeSpan a, TimeSpan b)
        {
            return a > b ? a : b;
        }

        private TimeSpan Min(TimeSpan a, TimeSpan b)
        {
            return a < b ? a : b;
        }
    }
}
