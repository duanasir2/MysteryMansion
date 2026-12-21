
using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using MysteryDetective.Core.Models;
using MysteryDetective.Core.DataStructures;

namespace MysteryDetective.Core.Services
{
    public class MansionLoader
    {
        // Load mansion.json and build the room graph (original method)
        public Graph LoadGraph(string filePath)
        {
            MansionData mansion = LoadMansionData(filePath);

            return BuildGraph(mansion);
        }

        // Load mansion.json and return the full room data
        // (names and descriptions are needed by the UI)
        public MansionData LoadMansionData(string filePath)
        {
            if (!File.Exists(filePath))
                throw new FileNotFoundException(
                    "Mansion JSON file was not found."
                );

            string json = File.ReadAllText(filePath);

            MansionData mansion =
                JsonConvert.DeserializeObject<MansionData>(json);

            if (mansion == null || mansion.Rooms == null)
                throw new InvalidOperationException(
                    "Invalid mansion data."
                );

            HashSet<string> roomIds = new HashSet<string>();

            // Validate rooms
            foreach (RoomData room in mansion.Rooms)
            {
                if (room == null ||
                    string.IsNullOrWhiteSpace(room.Id) ||
                    string.IsNullOrWhiteSpace(room.Name))
                {
                    throw new InvalidOperationException(
                        "Room information is incomplete."
                    );
                }

                if (!roomIds.Add(room.Id))
                    throw new InvalidOperationException(
                        "Duplicate room ID: " + room.Id
                    );
            }

            // Validate doors
            foreach (RoomData room in mansion.Rooms)
            {
                if (room.Doors == null)
                    continue;

                foreach (DoorData door in room.Doors)
                {
                    if (door == null ||
                        string.IsNullOrWhiteSpace(door.DestinationRoomId))
                    {
                        throw new InvalidOperationException(
                            "Invalid door information."
                        );
                    }

                    if (!roomIds.Contains(door.DestinationRoomId))
                        throw new InvalidOperationException(
                            "Destination room does not exist: " +
                            door.DestinationRoomId
                        );

                    if (door.TravelTime <= 0)
                        throw new InvalidOperationException(
                            "Travel time must be positive."
                        );
                }
            }

            return mansion;
        }

        // Turn validated mansion data into a Graph.
        // Each door is listed in both rooms, so a door is only
        // added once (Graph.AddEdge already connects both ways).
        public Graph BuildGraph(MansionData mansion)
        {
            if (mansion == null || mansion.Rooms == null)
                throw new InvalidOperationException(
                    "Invalid mansion data."
                );

            Graph graph = new Graph();

            foreach (RoomData room in mansion.Rooms)
            {
                graph.AddVertex(room.Id);
            }

            HashSet<string> addedEdges = new HashSet<string>();

            foreach (RoomData room in mansion.Rooms)
            {
                if (room.Doors == null)
                    continue;

                foreach (DoorData door in room.Doors)
                {
                    string first = room.Id;
                    string second = door.DestinationRoomId;

                    if (string.CompareOrdinal(first, second) > 0)
                    {
                        string temp = first;
                        first = second;
                        second = temp;
                    }

                    string edgeKey = first + "|" + second;

                    if (addedEdges.Contains(edgeKey))
                        continue;

                    graph.AddEdge(
                        room.Id,
                        door.DestinationRoomId,
                        door.TravelTime
                    );

                    addedEdges.Add(edgeKey);
                }
            }

            return graph;
        }
    }
}
