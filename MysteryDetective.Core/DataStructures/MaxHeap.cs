
using System;
using System.Collections.Generic;

namespace MysteryDetective.Core.DataStructures
{
    // Binary max-heap stored in a list.
    // Parent of index i  = (i - 1) / 2
    // Children of i      = 2i + 1 and 2i + 2
    //
    // Each entry has a priority (int) and an optional label (string),
    // so the game can rank clue IDs by their importance.
    public class MaxHeap
    {
        private class HeapNode
        {
            public int Priority;
            public string Item;

            public HeapNode(int priority, string item)
            {
                Priority = priority;
                Item = item;
            }
        }

        private List<HeapNode> heap;

        public MaxHeap()
        {
            heap = new List<HeapNode>();
        }

        public int Count
        {
            get { return heap.Count; }
        }

        // Insert a plain number (original behaviour)
        public void Insert(int value)
        {
            Insert(value, null);
        }

        // Insert an item with a priority, e.g. Insert(90, "C06")
        public void Insert(int priority, string item)
        {
            heap.Add(new HeapNode(priority, item));

            int current = heap.Count - 1;

            // Bubble up: swap with the parent while bigger than it
            while (current > 0)
            {
                int parent = (current - 1) / 2;

                if (heap[parent].Priority >= heap[current].Priority)
                {
                    break;
                }

                Swap(parent, current);

                current = parent;
            }
        }

        // Largest priority (original behaviour)
        public int GetMax()
        {
            if (heap.Count == 0)
            {
                throw new InvalidOperationException(
                    "Heap is empty.");
            }

            return heap[0].Priority;
        }

        // Label of the entry with the largest priority
        public string PeekMaxItem()
        {
            if (heap.Count == 0)
            {
                throw new InvalidOperationException(
                    "Heap is empty.");
            }

            return heap[0].Item;
        }

        // Remove the largest entry and return its priority (original behaviour)
        public int ExtractMax()
        {
            return RemoveTop().Priority;
        }

        // Remove the largest entry and return its label
        public string ExtractMaxItem()
        {
            return RemoveTop().Item;
        }

        private HeapNode RemoveTop()
        {
            if (heap.Count == 0)
            {
                throw new InvalidOperationException(
                    "Heap is empty.");
            }

            HeapNode max = heap[0];

            heap[0] = heap[heap.Count - 1];
            heap.RemoveAt(heap.Count - 1);

            int current = 0;

            // Sink down: swap with the larger child while smaller than it
            while (true)
            {
                int left = (2 * current) + 1;
                int right = (2 * current) + 2;
                int largest = current;

                if (left < heap.Count &&
                    heap[left].Priority > heap[largest].Priority)
                {
                    largest = left;
                }

                if (right < heap.Count &&
                    heap[right].Priority > heap[largest].Priority)
                {
                    largest = right;
                }

                if (largest == current)
                {
                    break;
                }

                Swap(current, largest);

                current = largest;
            }

            return max;
        }

        private void Swap(int first, int second)
        {
            HeapNode temp = heap[first];
            heap[first] = heap[second];
            heap[second] = temp;
        }
    }
}
