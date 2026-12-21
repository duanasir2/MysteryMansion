using System;
using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MysteryDetective.Core.DataStructures;

namespace MysteryDetective.Tests
{
    [TestClass]
    public class DataStructureExtraTests
    {
        [TestMethod]
        public void MaxHeap_ExtractsItemsByPriority()
        {
            MaxHeap heap = new MaxHeap();

            heap.Insert(55, "C01");
            heap.Insert(90, "C06");
            heap.Insert(35, "C02");
            heap.Insert(85, "C03");

            Assert.AreEqual("C06", heap.PeekMaxItem());
            Assert.AreEqual("C06", heap.ExtractMaxItem());
            Assert.AreEqual("C03", heap.ExtractMaxItem());
            Assert.AreEqual("C01", heap.ExtractMaxItem());
            Assert.AreEqual("C02", heap.ExtractMaxItem());
            Assert.AreEqual(0, heap.Count);
        }

        [TestMethod]
        public void MaxHeap_SortsRandomNumbersDescending()
        {
            MaxHeap heap = new MaxHeap();
            Random random = new Random(1);
            List<int> values = new List<int>();

            for (int i = 0; i < 500; i++)
            {
                int value = random.Next(0, 1000);
                values.Add(value);
                heap.Insert(value);
            }

            values.Sort();
            values.Reverse();

            for (int i = 0; i < values.Count; i++)
            {
                Assert.AreEqual(values[i], heap.ExtractMax());
            }
        }

        [TestMethod]
        public void MaxHeap_EmptyHeapThrows()
        {
            bool thrown = false;

            try
            {
                new MaxHeap().ExtractMaxItem();
            }
            catch (InvalidOperationException)
            {
                thrown = true;
            }

            Assert.IsTrue(thrown);
        }

        [TestMethod]
        public void Trie_ReturnsStoredValuesWithoutDuplicates()
        {
            Trie trie = new Trie();

            trie.Insert("Silver Key", "clue:C03");
            trie.Insert("Silver", "clue:C03");
            trie.Insert("Key", "clue:C03");
            trie.Insert("Sofa", "room:R02");

            List<string> results = trie.SearchValuesByPrefix("SIL");

            Assert.AreEqual(1, results.Count);
            Assert.AreEqual("clue:C03", results[0]);
            Assert.AreEqual(2, trie.SearchValuesByPrefix("s").Count);
            Assert.AreEqual(0, trie.SearchValuesByPrefix("zz").Count);
        }

        [TestMethod]
        public void Queue_WorksAfterBeingEmptied()
        {
            MyQueue queue = new MyQueue();

            queue.Enqueue("a");
            Assert.AreEqual("a", queue.Dequeue());
            Assert.IsTrue(queue.IsEmpty());

            queue.Enqueue("b");
            queue.Enqueue("c");

            Assert.AreEqual("b", queue.Peek());
            Assert.AreEqual("b", queue.Dequeue());
            Assert.AreEqual("c", queue.Dequeue());
            Assert.AreEqual(0, queue.Count);
        }

        [TestMethod]
        public void Queue_DequeueEmptyThrows()
        {
            bool thrown = false;

            try
            {
                new MyQueue().Dequeue();
            }
            catch (InvalidOperationException)
            {
                thrown = true;
            }

            Assert.IsTrue(thrown);
        }

        [TestMethod]
        public void Stack_ToListKeepsBottomFirst()
        {
            MyStack stack = new MyStack();

            stack.Push("R01");
            stack.Push("R02");
            stack.Push("R03");

            CollectionAssert.AreEqual(new List<string> { "R01", "R02", "R03" }, stack.ToList());
            Assert.AreEqual("R03", stack.Peek());
        }

        [TestMethod]
        public void Graph_ReportsTravelTimesBothWays()
        {
            Graph graph = TestData.CreateGraph();

            Assert.AreEqual(3, graph.GetTravelTime("R02", "R03"));
            Assert.AreEqual(3, graph.GetTravelTime("R03", "R02"));
            Assert.AreEqual(-1, graph.GetTravelTime("R01", "R03"));
            Assert.IsTrue(graph.AreConnected("R04", "R03"));
            Assert.IsFalse(graph.AreConnected("R02", "R04"));
        }
    }
}
