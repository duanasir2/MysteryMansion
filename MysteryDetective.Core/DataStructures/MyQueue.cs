
using System;

namespace MysteryDetective.Core.DataStructures
{
    // First-In-First-Out queue built as a singly linked list.
    //
    //   head -> [A] -> [B] -> [C] <- tail
    //
    // Enqueue adds at the tail, Dequeue removes from the head.
    // Both operations are O(1).
    public class MyQueue
    {
        private class Node
        {
            public string Value;
            public Node Next;

            public Node(string value)
            {
                Value = value;
                Next = null;
            }
        }

        private Node head;
        private Node tail;
        private int count;

        public MyQueue()
        {
            head = null;
            tail = null;
            count = 0;
        }

        public int Count
        {
            get { return count; }
        }

        // Add item at the end
        public void Enqueue(string item)
        {
            Node newNode = new Node(item);

            if (tail == null)
            {
                // Queue was empty: new node is both head and tail
                head = newNode;
                tail = newNode;
            }
            else
            {
                tail.Next = newNode;
                tail = newNode;
            }

            count++;
        }

        // Remove the first item
        public string Dequeue()
        {
            if (count == 0)
            {
                throw new InvalidOperationException(
                    "Queue is empty.");
            }

            string value = head.Value;

            head = head.Next;

            if (head == null)
            {
                tail = null;
            }

            count--;

            return value;
        }

        // View the first item
        public string Peek()
        {
            if (count == 0)
            {
                throw new InvalidOperationException(
                    "Queue is empty.");
            }

            return head.Value;
        }

        // Check whether queue is empty
        public bool IsEmpty()
        {
            return count == 0;
        }

        // Remove everything
        public void Clear()
        {
            head = null;
            tail = null;
            count = 0;
        }
    }
}
