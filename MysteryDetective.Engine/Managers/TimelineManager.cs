using System.Collections.Generic;
using MysteryDetective.Core.Algorithms;
using MysteryDetective.Core.Models;

namespace MysteryDetective.Engine.Managers
{
    // One line of the alibi board
    public class TimelineEntry
    {
        public string SuspectId { get; set; }
        public string SuspectName { get; set; }
        public string RoomId { get; set; }
        public string StartTime { get; set; }
        public string EndTime { get; set; }

        // Does this claim overlap the crime window?
        public bool DuringCrime { get; set; }
        public int MinutesDuringCrime { get; set; }

        // Doors between the claimed room and the crime scene (BFS)
        public int DoorsFromCrimeScene { get; set; }

        // Other interrogated suspects who claim the same room
        // at an overlapping time (they can confirm each other)
        public List<string> Witnesses { get; set; }
    }

    // INTERVAL CHECKER: builds the alibi board.
    // A suspect's schedule is only known after interrogation.
    // Each claim is compared with:
    //   1. the crime window   -> was the suspect unaccounted for?
    //   2. other suspects     -> does anyone confirm the alibi?
    public class TimelineManager
    {
        private CaseData currentCase;
        private SuspectManager suspects;
        private RoutePlanner routes;
        private IntervalChecker checker;

        public TimelineManager(
            CaseData currentCase,
            SuspectManager suspects,
            RoutePlanner routes)
        {
            this.currentCase = currentCase;
            this.suspects = suspects;
            this.routes = routes;
            checker = new IntervalChecker();
        }

        public TimeWindow CrimeWindow
        {
            get { return currentCase.CrimeWindow; }
        }

        public List<TimelineEntry> GetKnownStatements()
        {
            List<TimelineEntry> entries = new List<TimelineEntry>();

            foreach (SuspectData suspect in currentCase.Suspects)
            {
                if (!suspects.IsInterrogated(suspect.Id) ||
                    suspect.Schedule == null)
                {
                    continue;
                }

                foreach (TimeWindow claim in suspect.Schedule)
                {
                    entries.Add(BuildEntry(suspect, claim));
                }
            }

            return entries;
        }

        private TimelineEntry BuildEntry(SuspectData suspect, TimeWindow claim)
        {
            TimelineEntry entry = new TimelineEntry();

            entry.SuspectId = suspect.Id;
            entry.SuspectName = suspect.Name;
            entry.RoomId = claim.RoomId;
            entry.StartTime = claim.StartTime;
            entry.EndTime = claim.EndTime;
            entry.Witnesses = new List<string>();
            entry.DoorsFromCrimeScene = -1;

            TimeWindow crime = currentCase.CrimeWindow;

            if (crime != null)
            {
                entry.MinutesDuringCrime = checker.GetOverlapMinutes(
                    claim.StartTime, claim.EndTime,
                    crime.StartTime, crime.EndTime);

                entry.DuringCrime = entry.MinutesDuringCrime > 0;

                entry.DoorsFromCrimeScene =
                    routes.CountDoorsBetween(claim.RoomId, crime.RoomId);
            }

            // Look for another interrogated suspect in the same room
            // at an overlapping time
            foreach (SuspectData other in currentCase.Suspects)
            {
                if (other.Id == suspect.Id ||
                    !suspects.IsInterrogated(other.Id) ||
                    other.Schedule == null)
                {
                    continue;
                }

                foreach (TimeWindow otherClaim in other.Schedule)
                {
                    if (otherClaim.RoomId == claim.RoomId &&
                        checker.HasOverlap(
                            claim.StartTime, claim.EndTime,
                            otherClaim.StartTime, otherClaim.EndTime))
                    {
                        if (!entry.Witnesses.Contains(other.Name))
                            entry.Witnesses.Add(other.Name);
                    }
                }
            }

            return entry;
        }
    }
}
