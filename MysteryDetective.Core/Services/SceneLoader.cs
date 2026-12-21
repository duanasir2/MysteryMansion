using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using MysteryDetective.Core.DataStructures;
using MysteryDetective.Core.Models;

namespace MysteryDetective.Core.Services
{
    // Loads Cases\scenes.json and checks it against the mansion and case:
    //  - every room and suspect exists
    //  - every hotspot is inside the picture
    //  - every clue is hidden in exactly one hotspot of its own room
    public class SceneLoader
    {
        public ScenesData LoadScenes(string filePath, Graph mansionGraph, CaseData caseData)
        {
            if (!File.Exists(filePath))
                throw new FileNotFoundException("Scenes JSON file was not found.");

            ScenesData scenes =
                JsonConvert.DeserializeObject<ScenesData>(File.ReadAllText(filePath));

            if (scenes == null || scenes.Rooms == null)
                throw new InvalidOperationException("Invalid scene data.");

            if (scenes.ReferenceWidth <= 0 || scenes.ReferenceHeight <= 0)
                throw new InvalidOperationException("Scene reference size must be positive.");

            if (scenes.Suspects == null)
                scenes.Suspects = new List<SuspectPlacement>();

            Validate(scenes, mansionGraph, caseData);

            return scenes;
        }

        private void Validate(ScenesData scenes, Graph graph, CaseData caseData)
        {
            Dictionary<string, string> clueRooms = new Dictionary<string, string>();

            foreach (ClueData clue in caseData.Clues)
                clueRooms[clue.Id] = clue.FoundAt;

            Dictionary<string, int> hiddenCount = new Dictionary<string, int>();
            HashSet<string> hotspotIds = new HashSet<string>();
            HashSet<string> sceneRooms = new HashSet<string>();

            foreach (RoomScene room in scenes.Rooms)
            {
                if (room == null || !graph.ContainsVertex(room.RoomId))
                    throw new InvalidOperationException("Scene room does not exist.");

                if (!sceneRooms.Add(room.RoomId))
                    throw new InvalidOperationException("Duplicate scene for room " + room.RoomId);

                if (room.FloorY <= 0 || room.FloorY > scenes.ReferenceHeight)
                    throw new InvalidOperationException("Floor line is outside the picture: " + room.RoomId);

                if (room.Hotspots == null)
                    room.Hotspots = new List<HotspotData>();

                foreach (HotspotData spot in room.Hotspots)
                {
                    if (string.IsNullOrWhiteSpace(spot.Id) || !hotspotIds.Add(spot.Id))
                        throw new InvalidOperationException("Hotspot IDs must be unique: " + spot.Id);

                    if (spot.Width <= 0 || spot.Height <= 0 ||
                        spot.X < 0 || spot.Y < 0 ||
                        spot.X + spot.Width > scenes.ReferenceWidth ||
                        spot.Y + spot.Height > scenes.ReferenceHeight)
                    {
                        throw new InvalidOperationException("Hotspot is outside the picture: " + spot.Id);
                    }

                    if (!string.IsNullOrWhiteSpace(spot.ClueId))
                    {
                        string clueRoom;

                        if (!clueRooms.TryGetValue(spot.ClueId, out clueRoom))
                            throw new InvalidOperationException("Hotspot hides an unknown clue: " + spot.ClueId);

                        if (clueRoom != room.RoomId)
                            throw new InvalidOperationException(
                                "Clue " + spot.ClueId + " is hidden in the wrong room.");

                        int count;
                        hiddenCount.TryGetValue(spot.ClueId, out count);
                        hiddenCount[spot.ClueId] = count + 1;
                    }
                }
            }

            foreach (string clueId in clueRooms.Keys)
            {
                int count;
                hiddenCount.TryGetValue(clueId, out count);

                if (count != 1)
                    throw new InvalidOperationException(
                        "Clue " + clueId + " must be hidden in exactly one hotspot.");
            }

            HashSet<string> suspectIds = new HashSet<string>();

            foreach (SuspectData suspect in caseData.Suspects)
                suspectIds.Add(suspect.Id);

            HashSet<string> placed = new HashSet<string>();

            foreach (SuspectPlacement placement in scenes.Suspects)
            {
                if (!suspectIds.Contains(placement.SuspectId))
                    throw new InvalidOperationException("Unknown suspect in scenes: " + placement.SuspectId);

                if (!graph.ContainsVertex(placement.RoomId))
                    throw new InvalidOperationException("Suspect room does not exist: " + placement.RoomId);

                if (!placed.Add(placement.SuspectId))
                    throw new InvalidOperationException("Suspect placed twice: " + placement.SuspectId);
            }
        }
    }
}
