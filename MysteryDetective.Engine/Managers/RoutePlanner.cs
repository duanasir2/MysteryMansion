using System.Collections.Generic;
using MysteryDetective.Core.Algorithms;
using MysteryDetective.Core.DataStructures;

namespace MysteryDetective.Engine.Managers
{
    public class RouteInfo
    {
        // Rooms in order, starting with the current room
        public List<string> Rooms { get; set; }
        public int TotalTravelTime { get; set; }
        public string Method { get; set; }

        public int DoorCount
        {
            get { return Rooms == null || Rooms.Count == 0 ? 0 : Rooms.Count - 1; }
        }

        public bool Found
        {
            get { return Rooms != null && Rooms.Count > 0; }
        }
    }

    // Route finding for the mansion map.
    //   Dijkstra -> fastest route (minimum travel time)
    //   BFS      -> route through the fewest doors
    //   DFS      -> order for exploring every room
    public class RoutePlanner
    {
        private Graph graph;
        private BFS bfs;
        private DFS dfs;
        private Dijkstra dijkstra;

        public RoutePlanner(Graph graph)
        {
            this.graph = graph;
            bfs = new BFS();
            dfs = new DFS();
            dijkstra = new Dijkstra();
        }

        public RouteInfo GetFastestRoute(string fromRoom, string toRoom)
        {
            int totalTime;

            List<string> rooms = dijkstra.FindShortestRoute(
                graph, fromRoom, toRoom, out totalTime);

            RouteInfo route = new RouteInfo();
            route.Rooms = rooms;
            route.TotalTravelTime = totalTime < 0 ? 0 : totalTime;
            route.Method = "Dijkstra (fastest)";

            return route;
        }

        public RouteInfo GetFewestDoorsRoute(string fromRoom, string toRoom)
        {
            List<string> rooms =
                bfs.FindShortestPath(graph, fromRoom, toRoom);

            RouteInfo route = new RouteInfo();
            route.Rooms = rooms;
            route.TotalTravelTime = SumTravelTime(rooms);
            route.Method = "BFS (fewest doors)";

            return route;
        }

        // Depth-first exploration order starting from a room
        public List<string> GetExplorationOrder(string fromRoom)
        {
            return dfs.Traverse(graph, fromRoom);
        }

        // Every room that can be reached from a room (breadth-first)
        public List<string> GetReachableRooms(string fromRoom)
        {
            return bfs.Traverse(graph, fromRoom);
        }

        // Dijkstra: minimum travel time from a room to every room
        public Dictionary<string, int> GetTravelTimesFrom(string fromRoom)
        {
            return dijkstra.FindShortestPaths(graph, fromRoom);
        }

        public int CountDoorsBetween(string fromRoom, string toRoom)
        {
            return bfs.CountDoorsBetween(graph, fromRoom, toRoom);
        }

        private int SumTravelTime(List<string> rooms)
        {
            int total = 0;

            for (int i = 0; i + 1 < rooms.Count; i++)
            {
                total += graph.GetTravelTime(rooms[i], rooms[i + 1]);
            }

            return total;
        }
    }
}
