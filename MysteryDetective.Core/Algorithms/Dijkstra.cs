
using System;
using System.Collections.Generic;
using MysteryDetective.Core.DataStructures;

namespace MysteryDetective.Core.Algorithms
{
    // Dijkstra's algorithm: minimum total travel time from one room
    // to every other room. Rooms that cannot be reached keep
    // int.MaxValue as their distance.
    //
    // This version picks the next room with a simple linear scan,
    // which is O(V^2) and perfectly fine for a mansion-sized graph.
    public class Dijkstra
    {
        public Dictionary<string, int> FindShortestPaths(
            Graph graph, string startRoom)
        {
            Dictionary<string, string> previous;

            return Run(graph, startRoom, out previous);
        }

        // Fastest route between two rooms.
        // Returns the rooms in order and the total travel time,
        // or an empty list (and totalTime = -1) if unreachable.
        public List<string> FindShortestRoute(
            Graph graph,
            string startRoom,
            string targetRoom,
            out int totalTime)
        {
            List<string> route = new List<string>();
            totalTime = -1;

            if (!graph.ContainsVertex(startRoom) ||
                !graph.ContainsVertex(targetRoom))
            {
                return route;
            }

            Dictionary<string, string> previous;

            Dictionary<string, int> distances =
                Run(graph, startRoom, out previous);

            if (distances[targetRoom] == int.MaxValue)
            {
                return route;
            }

            totalTime = distances[targetRoom];

            // Follow the "previous" links backwards from the target
            string step = targetRoom;

            while (step != null)
            {
                route.Insert(0, step);
                step = previous[step];
            }

            return route;
        }

        private Dictionary<string, int> Run(
            Graph graph,
            string startRoom,
            out Dictionary<string, string> previous)
        {
            Dictionary<string, int> distances =
                new Dictionary<string, int>();

            previous = new Dictionary<string, string>();

            HashSet<string> unvisited =
                new HashSet<string>();

            List<string> rooms = graph.GetVertices();

            foreach (string room in rooms)
            {
                distances.Add(room, int.MaxValue);
                previous.Add(room, null);
                unvisited.Add(room);
            }

            if (!graph.ContainsVertex(startRoom))
            {
                return distances;
            }

            distances[startRoom] = 0;

            while (unvisited.Count > 0)
            {
                string currentRoom = null;
                int smallestDistance = int.MaxValue;

                foreach (string room in unvisited)
                {
                    if (distances[room] < smallestDistance)
                    {
                        smallestDistance = distances[room];
                        currentRoom = room;
                    }
                }

                if (currentRoom == null)
                {
                    break;
                }

                unvisited.Remove(currentRoom);

                List<Graph.Edge> neighbours =
                    graph.GetNeighbours(currentRoom);

                foreach (Graph.Edge edge in neighbours)
                {
                    if (unvisited.Contains(edge.Destination))
                    {
                        int newDistance =
                            distances[currentRoom] + edge.TravelTime;

                        if (newDistance < distances[edge.Destination])
                        {
                            distances[edge.Destination] = newDistance;
                            previous[edge.Destination] = currentRoom;
                        }
                    }
                }
            }

            return distances;
        }
    }
}
