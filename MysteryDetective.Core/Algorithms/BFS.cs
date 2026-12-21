
using System.Collections.Generic;
using MysteryDetective.Core.DataStructures;

namespace MysteryDetective.Core.Algorithms
{
    // Breadth-First Search: explores the mansion level by level
    // (all rooms 1 door away, then 2 doors away, ...).
    // Uses our own MyQueue (First-In-First-Out).
    public class BFS
    {
        // Visit order of every room reachable from startRoom
        public List<string> Traverse(Graph graph, string startRoom)
        {
            List<string> visited = new List<string>();

            if (!graph.ContainsVertex(startRoom))
            {
                return visited;
            }

            MyQueue queue = new MyQueue();

            HashSet<string> discovered = new HashSet<string>();

            queue.Enqueue(startRoom);
            discovered.Add(startRoom);

            while (queue.Count > 0)
            {
                string currentRoom = queue.Dequeue();

                visited.Add(currentRoom);

                List<Graph.Edge> neighbours =
                    graph.GetNeighbours(currentRoom);

                foreach (Graph.Edge edge in neighbours)
                {
                    if (!discovered.Contains(edge.Destination))
                    {
                        discovered.Add(edge.Destination);
                        queue.Enqueue(edge.Destination);
                    }
                }
            }

            return visited;
        }

        // Route that passes through the FEWEST doors
        // (ignores travel time). Returns an empty list if there is no route.
        // Example: R01 -> R06 gives [R01, R02, R04, R06]
        public List<string> FindShortestPath(
            Graph graph, string startRoom, string targetRoom)
        {
            List<string> path = new List<string>();

            if (!graph.ContainsVertex(startRoom) ||
                !graph.ContainsVertex(targetRoom))
            {
                return path;
            }

            if (startRoom == targetRoom)
            {
                path.Add(startRoom);
                return path;
            }

            // previous[room] = the room we came from when we first found it
            Dictionary<string, string> previous =
                new Dictionary<string, string>();

            MyQueue queue = new MyQueue();

            queue.Enqueue(startRoom);
            previous[startRoom] = null;

            bool found = false;

            while (queue.Count > 0 && !found)
            {
                string currentRoom = queue.Dequeue();

                foreach (Graph.Edge edge in graph.GetNeighbours(currentRoom))
                {
                    if (previous.ContainsKey(edge.Destination))
                    {
                        continue;
                    }

                    previous[edge.Destination] = currentRoom;

                    if (edge.Destination == targetRoom)
                    {
                        found = true;
                        break;
                    }

                    queue.Enqueue(edge.Destination);
                }
            }

            if (!found)
            {
                return path;
            }

            // Walk backwards from the target to the start
            string step = targetRoom;

            while (step != null)
            {
                path.Insert(0, step);
                step = previous[step];
            }

            return path;
        }

        // Number of doors between two rooms, or -1 if unreachable
        public int CountDoorsBetween(
            Graph graph, string startRoom, string targetRoom)
        {
            List<string> path =
                FindShortestPath(graph, startRoom, targetRoom);

            if (path.Count == 0)
            {
                return -1;
            }

            return path.Count - 1;
        }
    }
}
