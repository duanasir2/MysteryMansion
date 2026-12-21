using System.Collections.Generic;
using System.IO;
using MysteryDetective.Core.DataStructures;
using MysteryDetective.Core.Models;

namespace MysteryDetective.Tests
{
    // Small, fixed test world shared by the engine tests.
    //
    //   R01 --2-- R02 --3-- R03
    //    |                   |
    //    4 ------- R04 ---1--+
    //
    // Culprit: S02. Required evidence: C02 + C03.
    public static class TestData
    {
        public static Graph CreateGraph()
        {
            Graph graph = new Graph();

            graph.AddEdge("R01", "R02", 2);
            graph.AddEdge("R02", "R03", 3);
            graph.AddEdge("R01", "R04", 4);
            graph.AddEdge("R04", "R03", 1);

            return graph;
        }

        public static MansionData CreateMansion()
        {
            MansionData mansion = new MansionData();
            mansion.Rooms = new List<RoomData>();

            string[] names = { "Hall", "Lounge", "Vault", "Garden" };

            for (int i = 0; i < names.Length; i++)
            {
                mansion.Rooms.Add(new RoomData
                {
                    Id = "R0" + (i + 1),
                    Name = names[i],
                    Description = names[i] + " description",
                    Doors = new List<DoorData>()
                });
            }

            return mansion;
        }

        public static CaseData CreateCase()
        {
            CaseData data = new CaseData();

            data.CaseId = "TEST";
            data.Title = "Test Case";
            data.Description = "A test investigation";
            data.StartingRoomId = "R01";
            data.CulpritId = "S02";
            data.RequiredEvidence = new List<string> { "C02", "C03" };
            data.MinCluesForAccusation = 2;
            data.RequireAllInterrogations = true;
            data.Solution = "S02 did it.";
            data.CrimeWindow = new TimeWindow { RoomId = "R03", StartTime = "21:00", EndTime = "21:30" };

            data.Suspects = new List<SuspectData>
            {
                new SuspectData
                {
                    Id = "S01", Name = "Alice", Description = "First suspect", Role = "Cook",
                    Interrogation = new List<string> { "I was cooking.", "Ask Bob." },
                    EvidenceResponses = new Dictionary<string, string> { { "C01", "That is my glove." } },
                    Schedule = new List<TimeWindow>
                    {
                        new TimeWindow { RoomId = "R02", StartTime = "20:45", EndTime = "21:20" }
                    }
                },
                new SuspectData
                {
                    Id = "S02", Name = "Bob", Description = "Second suspect", Role = "Gardener",
                    Interrogation = new List<string> { "I was in the garden." },
                    EvidenceResponses = new Dictionary<string, string>(),
                    Schedule = new List<TimeWindow>
                    {
                        new TimeWindow { RoomId = "R04", StartTime = "20:30", EndTime = "21:40" }
                    }
                },
                new SuspectData
                {
                    Id = "S03", Name = "Carol", Description = "Third suspect", Role = "Guest",
                    Interrogation = new List<string> { "I was with Alice." },
                    EvidenceResponses = new Dictionary<string, string>(),
                    Schedule = new List<TimeWindow>
                    {
                        new TimeWindow { RoomId = "R02", StartTime = "21:00", EndTime = "21:45" }
                    }
                }
            };

            data.Clues = new List<ClueData>
            {
                new ClueData { Id = "C01", Name = "Torn Glove", Description = "A glove", FoundAt = "R01", Importance = 40, PointsTo = new List<string> { "S01" } },
                new ClueData { Id = "C02", Name = "Muddy Boots", Description = "Boots", FoundAt = "R04", Importance = 70, PointsTo = new List<string> { "S02" } },
                new ClueData { Id = "C03", Name = "Vault Code", Description = "A code", FoundAt = "R03", Importance = 95, PointsTo = new List<string> { "S02" } }
            };

            return data;
        }

        // Folder that holds the real Cases\mansion.json and Cases\case.json
        // (linked into the test project and copied to the output folder)
        public static string CasesFolder
        {
            get
            {
                string folder = Path.GetDirectoryName(typeof(TestData).Assembly.Location);
                return Path.Combine(folder, "Cases");
            }
        }
    }
}
