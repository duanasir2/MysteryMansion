using System;
using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MysteryDetective.Core.Algorithms;
using MysteryDetective.Core.DataStructures;

namespace MysteryDetective.Tests
{
    [TestClass]
    public class BFSTests
    {
        [TestMethod]
        public void FindShortestPath_UsesFewestDoors()
        {
            // R01 -> R03 is 2 doors either way; BFS finds a 2-door route
            List<string> path = new BFS().FindShortestPath(TestData.CreateGraph(), "R01", "R03");

            Assert.AreEqual(3, path.Count);
            Assert.AreEqual("R01", path[0]);
            Assert.AreEqual("R03", path[2]);
        }

        [TestMethod]
        public void FindShortestPath_SameRoom_ReturnsSingleRoom()
        {
            List<string> path = new BFS().FindShortestPath(TestData.CreateGraph(), "R02", "R02");

            CollectionAssert.AreEqual(new List<string> { "R02" }, path);
        }

        [TestMethod]
        public void FindShortestPath_Unreachable_ReturnsEmpty()
        {
            Graph graph = TestData.CreateGraph();
            graph.AddVertex("R99");

            Assert.AreEqual(0, new BFS().FindShortestPath(graph, "R01", "R99").Count);
            Assert.AreEqual(-1, new BFS().CountDoorsBetween(graph, "R01", "R99"));
        }

        [TestMethod]
        public void Traverse_VisitsLevelByLevel()
        {
            Graph graph = new Graph();
            graph.AddEdge("A", "B", 1);
            graph.AddEdge("A", "C", 1);
            graph.AddEdge("B", "D", 1);
            graph.AddEdge("C", "E", 1);

            List<string> order = new BFS().Traverse(graph, "A");

            CollectionAssert.AreEqual(new List<string> { "A", "B", "C", "D", "E" }, order);
        }

        [TestMethod]
        public void Traverse_UnknownStart_ReturnsEmpty()
        {
            Assert.AreEqual(0, new BFS().Traverse(TestData.CreateGraph(), "NOPE").Count);
        }
    }

    [TestClass]
    public class DFSTests
    {
        [TestMethod]
        public void Traverse_GoesDeepBeforeWide()
        {
            Graph graph = new Graph();
            graph.AddEdge("A", "B", 2);
            graph.AddEdge("A", "C", 3);
            graph.AddEdge("B", "D", 2);

            // True depth-first order: follow B all the way to D before C
            CollectionAssert.AreEqual(
                new List<string> { "A", "B", "D", "C" },
                new DFS().Traverse(graph, "A"));
        }

        [TestMethod]
        public void Traverse_VisitsEveryRoomOnce()
        {
            List<string> order = new DFS().Traverse(TestData.CreateGraph(), "R01");

            Assert.AreEqual(4, order.Count);
            Assert.AreEqual(4, new HashSet<string>(order).Count);
        }

        [TestMethod]
        public void Traverse_HandlesCycles()
        {
            Graph graph = new Graph();
            graph.AddEdge("A", "B", 1);
            graph.AddEdge("B", "C", 1);
            graph.AddEdge("C", "A", 1);

            Assert.AreEqual(3, new DFS().Traverse(graph, "A").Count);
        }
    }

    [TestClass]
    public class DijkstraTests
    {
        [TestMethod]
        public void FindShortestRoute_PrefersCheaperLongerRoute()
        {
            Graph graph = new Graph();
            graph.AddEdge("A", "B", 10);
            graph.AddEdge("A", "C", 2);
            graph.AddEdge("C", "B", 3);

            int time;
            List<string> route = new Dijkstra().FindShortestRoute(graph, "A", "B", out time);

            CollectionAssert.AreEqual(new List<string> { "A", "C", "B" }, route);
            Assert.AreEqual(5, time);
        }

        [TestMethod]
        public void FindShortestRoute_OnTestMansion()
        {
            int time;
            List<string> route = new Dijkstra().FindShortestRoute(
                TestData.CreateGraph(), "R01", "R03", out time);

            // R01-R02-R03 and R01-R04-R03 both take 5 minutes,
            // so only the total time and the destination are checked
            Assert.AreEqual(5, time);
            Assert.AreEqual("R03", route[route.Count - 1]);
        }

        [TestMethod]
        public void FindShortestRoute_Unreachable_ReturnsEmpty()
        {
            Graph graph = TestData.CreateGraph();
            graph.AddVertex("R99");

            int time;
            List<string> route = new Dijkstra().FindShortestRoute(graph, "R01", "R99", out time);

            Assert.AreEqual(0, route.Count);
            Assert.AreEqual(-1, time);
            Assert.AreEqual(int.MaxValue, new Dijkstra().FindShortestPaths(graph, "R01")["R99"]);
        }
    }

    [TestClass]
    public class IntervalCheckerTests
    {
        [TestMethod]
        public void TouchingIntervals_DoNotOverlap()
        {
            Assert.IsFalse(new IntervalChecker().HasOverlap("10:00", "11:00", "11:00", "12:00"));
        }

        [TestMethod]
        public void GetOverlapMinutes_ReturnsSharedTime()
        {
            IntervalChecker checker = new IntervalChecker();

            Assert.AreEqual(15, checker.GetOverlapMinutes("21:00", "21:30", "21:15", "21:45"));
            Assert.AreEqual(30, checker.GetOverlapMinutes("21:00", "22:00", "21:15", "21:45"));
            Assert.AreEqual(0, checker.GetOverlapMinutes("20:00", "20:30", "21:15", "21:45"));
        }

        [TestMethod]
        public void InvalidInterval_Throws()
        {
            bool thrown = false;

            try
            {
                new IntervalChecker().HasOverlap("11:00", "10:00", "10:00", "12:00");
            }
            catch (ArgumentException)
            {
                thrown = true;
            }

            Assert.IsTrue(thrown);
        }

        [TestMethod]
        public void IsValidInterval_ChecksFormatAndOrder()
        {
            IntervalChecker checker = new IntervalChecker();

            Assert.IsTrue(checker.IsValidInterval("21:00", "21:30"));
            Assert.IsFalse(checker.IsValidInterval("21:30", "21:00"));
            Assert.IsFalse(checker.IsValidInterval("late", "21:00"));
        }
    }
}
