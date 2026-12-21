
using System.Collections.Generic;
using MysteryDetective.Core.DataStructures;

namespace MysteryDetective.Core.Algorithms
{
    // Depth-First Search: follows one corridor as deep as possible
    // before backtracking. Uses our own MyStack (Last-In-First-Out).
    public class DFS
    {
        public List<string> Traverse(Graph graph, string startRoom)
        {
            List<string> visited = new List<string>();

            if (!graph.ContainsVertex(startRoom))
            {
                return visited;
            }

            MyStack stack = new MyStack();

            HashSet<string> visitedSet = new HashSet<string>();

            stack.Push(startRoom);

            while (stack.Count > 0)
            {
                string currentRoom = stack.Pop();

                // A room can be pushed more than once. It is only
                // "visited" the first time it is popped. Marking rooms
                // when popped (not when pushed) gives the true
                // depth-first order.
                if (visitedSet.Contains(currentRoom))
                {
                    continue;
                }

                visitedSet.Add(currentRoom);
                visited.Add(currentRoom);

                List<Graph.Edge> neighbours =
                    graph.GetNeighbours(currentRoom);

                // Push in reverse so the FIRST neighbour is on top of
                // the stack and gets explored first.
                for (int i = neighbours.Count - 1; i >= 0; i--)
                {
                    string next = neighbours[i].Destination;

                    if (!visitedSet.Contains(next))
                    {
                        stack.Push(next);
                    }
                }
            }

            return visited;
        }
    }
}
