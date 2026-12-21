using System;
using System.Collections.Generic;
using MysteryDetective.Core.DataStructures;

namespace MysteryDetective.Bench
{
    // Builds large test inputs so the algorithms can be compared
    // on more than the 8-room mansion.
    public static class GraphGenerator
    {
        // Connected graph with n rooms named V0..V(n-1).
        // First a random "spanning tree" guarantees every room is
        // reachable, then extraDoorsPerRoom random doors are added.
        // The same seed always gives the same graph.
        public static Graph Create(int n, int extraDoorsPerRoom, int seed)
        {
            Random random = new Random(seed);
            Graph graph = new Graph();

            graph.AddVertex("V0");

            for (int i = 1; i < n; i++)
            {
                int parent = random.Next(0, i);
                graph.AddEdge("V" + i, "V" + parent, random.Next(1, 10));
            }

            for (int i = 0; i < n * extraDoorsPerRoom; i++)
            {
                int a = random.Next(0, n);
                int b = random.Next(0, n);

                if (a != b)
                    graph.AddEdge("V" + a, "V" + b, random.Next(1, 10));
            }

            return graph;
        }

        // Random lowercase-and-uppercase "names" of 5-12 letters
        public static List<string> RandomWords(int count, int seed)
        {
            Random random = new Random(seed);
            List<string> words = new List<string>(count);
            const string letters = "abcdefghijklmnopqrstuvwxyz";

            for (int i = 0; i < count; i++)
            {
                int length = random.Next(5, 13);
                char[] chars = new char[length];

                for (int c = 0; c < length; c++)
                    chars[c] = letters[random.Next(letters.Length)];

                chars[0] = char.ToUpper(chars[0]);
                words.Add(new string(chars));
            }

            return words;
        }
    }
}
