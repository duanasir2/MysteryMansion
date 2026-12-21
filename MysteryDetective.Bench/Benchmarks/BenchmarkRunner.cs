using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using MysteryDetective.Core.Algorithms;
using MysteryDetective.Core.DataStructures;
using MysteryDetective.Core.Services;

namespace MysteryDetective.Bench
{
    // Measures the project's algorithms and data structures with Stopwatch.
    // Every number in the report is measured when you run it; nothing is typed in.
    //
    // How one measurement works:
    //   1. run the operation once to warm up (JIT compilation)
    //   2. pick a repeat count so one batch takes about 100 ms
    //   3. time 5 batches and report the MEDIAN time per operation
    public class BenchmarkRunner
    {
        private class Row
        {
            public string Section;
            public string Name;
            public string Size;
            public double Microseconds;
        }

        private List<Row> rows = new List<Row>();
        private string currentSection = "";

        // Prevents the compiler from removing "unused" work
        private static long sink;

        public void RunAll(string resultsFolder)
        {
            Console.WriteLine("Running benchmarks... (this takes about a minute)");
            Console.WriteLine();

            GraphTraversal();
            ShortestPaths();
            PrefixSearch();
            TopEvidence();
            StackAndQueue();
            Intervals();

            string report = BuildReport();

            Directory.CreateDirectory(resultsFolder);
            File.WriteAllText(Path.Combine(resultsFolder, "benchmark_results.md"), report);
            File.WriteAllText(Path.Combine(resultsFolder, "benchmark_results.csv"), BuildCsv());

            Console.WriteLine("Saved to: " + Path.GetFullPath(resultsFolder));
        }

        // ---------------------------------------------------------------- measuring

        private void Measure(string name, string size, Action operation)
        {
            operation();   // warm-up

            // calibrate: how many runs fit in ~100 ms?
            Stopwatch probe = Stopwatch.StartNew();
            int runs = 0;

            while (probe.ElapsedMilliseconds < 20)
            {
                operation();
                runs++;
            }

            int batch = Math.Max(1, (int)(runs * 100.0 / Math.Max(1, probe.ElapsedMilliseconds)));

            List<double> samples = new List<double>();

            for (int s = 0; s < 5; s++)
            {
                Stopwatch watch = Stopwatch.StartNew();

                for (int i = 0; i < batch; i++)
                    operation();

                watch.Stop();
                samples.Add(watch.Elapsed.TotalMilliseconds * 1000.0 / batch);
            }

            samples.Sort();

            rows.Add(new Row
            {
                Section = currentSection,
                Name = name,
                Size = size,
                Microseconds = samples[samples.Count / 2]
            });

            Console.WriteLine("  " + name.PadRight(34) + size.PadRight(14) +
                Format(samples[samples.Count / 2]).Replace("\u00B5s", "us"));
        }

        private void Section(string title)
        {
            currentSection = title;
            Console.WriteLine(title);
        }

        // ---------------------------------------------------------------- benchmarks

        private Graph LoadMansion()
        {
            string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "mansion.json");
            return new MansionLoader().LoadGraph(path);
        }

        private void GraphTraversal()
        {
            Section("1. Graph traversal: BFS vs DFS (visit every room)");

            BFS bfs = new BFS();
            DFS dfs = new DFS();

            Graph mansion = LoadMansion();
            Measure("BFS.Traverse", "mansion (8)", () => sink += bfs.Traverse(mansion, "R01").Count);
            Measure("DFS.Traverse", "mansion (8)", () => sink += dfs.Traverse(mansion, "R01").Count);

            foreach (int n in new[] { 100, 1000, 10000 })
            {
                Graph graph = GraphGenerator.Create(n, 2, 42);
                Measure("BFS.Traverse", n + " rooms", () => sink += bfs.Traverse(graph, "V0").Count);
                Measure("DFS.Traverse", n + " rooms", () => sink += dfs.Traverse(graph, "V0").Count);
            }
        }

        private void ShortestPaths()
        {
            Section("2. Shortest route: BFS (fewest doors) vs Dijkstra (least time)");

            BFS bfs = new BFS();
            Dijkstra dijkstra = new Dijkstra();
            int time;

            Graph mansion = LoadMansion();
            Measure("BFS.FindShortestPath", "mansion (8)", () => sink += bfs.FindShortestPath(mansion, "R01", "R08").Count);
            Measure("Dijkstra.FindShortestRoute", "mansion (8)", () => sink += dijkstra.FindShortestRoute(mansion, "R01", "R08", out time).Count);

            foreach (int n in new[] { 100, 1000, 3000 })
            {
                Graph graph = GraphGenerator.Create(n, 2, 7);
                string last = "V" + (n - 1);
                Measure("BFS.FindShortestPath", n + " rooms", () => sink += bfs.FindShortestPath(graph, "V0", last).Count);
                Measure("Dijkstra.FindShortestRoute", n + " rooms", () => sink += dijkstra.FindShortestRoute(graph, "V0", last, out time).Count);
            }
        }

        private void PrefixSearch()
        {
            Section("3. Prefix search: Trie vs scanning a List");

            foreach (int n in new[] { 1000, 10000, 100000 })
            {
                List<string> words = GraphGenerator.RandomWords(n, 11);
                Trie trie = new Trie();

                foreach (string word in words)
                    trie.Insert(word);

                List<string> lowered = new List<string>();
                foreach (string word in words)
                    lowered.Add(word.ToLower());

                string prefix = lowered[n / 2].Substring(0, 4);

                Measure("Trie.SearchByPrefix", n + " words", () => sink += trie.SearchByPrefix(prefix).Count);
                Measure("List scan (StartsWith)", n + " words", () =>
                {
                    int found = 0;
                    foreach (string word in lowered)
                        if (word.StartsWith(prefix, StringComparison.Ordinal))
                            found++;
                    sink += found;
                });
            }
        }

        private void TopEvidence()
        {
            Section("4. Top 10 most important items: MaxHeap vs sorting a List");

            foreach (int n in new[] { 1000, 10000, 100000 })
            {
                Random random = new Random(3);
                int[] values = new int[n];

                for (int i = 0; i < n; i++)
                    values[i] = random.Next(0, 1000000);

                Measure("MaxHeap insert all + extract 10", n + " items", () =>
                {
                    MaxHeap heap = new MaxHeap();
                    foreach (int v in values)
                        heap.Insert(v);
                    for (int k = 0; k < 10; k++)
                        sink += heap.ExtractMax();
                });

                Measure("List.Sort + take 10", n + " items", () =>
                {
                    List<int> list = new List<int>(values);
                    list.Sort();
                    for (int k = 0; k < 10; k++)
                        sink += list[list.Count - 1 - k];
                });
            }
        }

        private void StackAndQueue()
        {
            Section("5. Stack and Queue: 100,000 push + pop operations");

            const int n = 100000;

            Measure("MyStack (list based)", "100000 ops", () =>
            {
                MyStack stack = new MyStack();
                for (int i = 0; i < n; i++) stack.Push("R01");
                while (!stack.IsEmpty()) sink += stack.Pop().Length;
            });

            Measure(".NET Stack<string>", "100000 ops", () =>
            {
                Stack<string> stack = new Stack<string>();
                for (int i = 0; i < n; i++) stack.Push("R01");
                while (stack.Count > 0) sink += stack.Pop().Length;
            });

            Measure("MyQueue (linked list)", "100000 ops", () =>
            {
                MyQueue queue = new MyQueue();
                for (int i = 0; i < n; i++) queue.Enqueue("note");
                while (!queue.IsEmpty()) sink += queue.Dequeue().Length;
            });

            Measure(".NET Queue<string>", "100000 ops", () =>
            {
                Queue<string> queue = new Queue<string>();
                for (int i = 0; i < n; i++) queue.Enqueue("note");
                while (queue.Count > 0) sink += queue.Dequeue().Length;
            });
        }

        private void Intervals()
        {
            Section("6. Interval Checker: alibi overlap checks");

            IntervalChecker checker = new IntervalChecker();

            Measure("HasOverlap (one check)", "1 pair", () =>
            {
                if (checker.HasOverlap("21:00", "21:30", "21:15", "21:45"))
                    sink++;
            });

            Measure("Check 4 alibis x crime window", "4 pairs", () =>
            {
                string[,] claims = { { "21:00", "21:30" }, { "21:20", "22:00" }, { "20:45", "21:35" }, { "21:00", "22:00" } };
                for (int i = 0; i < 4; i++)
                    sink += checker.GetOverlapMinutes(claims[i, 0], claims[i, 1], "21:15", "21:45");
            });
        }

        // ---------------------------------------------------------------- reporting

        private static string Format(double microseconds)
        {
            if (microseconds >= 1000)
                return (microseconds / 1000).ToString("0.00") + " ms";

            return microseconds.ToString("0.00") + " µs";
        }

        private string BuildReport()
        {
            StringBuilder sb = new StringBuilder();

            sb.AppendLine("# Mystery Mansion - Benchmark Results");
            sb.AppendLine();
            sb.AppendLine("Measured with System.Diagnostics.Stopwatch (median of 5 batches, after a warm-up run).");
            sb.AppendLine();
            sb.AppendLine("- Date: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
            sb.AppendLine("- Machine: " + Environment.OSVersion + ", " + Environment.ProcessorCount + " logical processors");
            sb.AppendLine("- Runtime: " + (Type.GetType("Mono.Runtime") != null ? "Mono " : ".NET Framework ") + Environment.Version);
            sb.AppendLine();

            string section = null;

            foreach (Row row in rows)
            {
                if (row.Section != section)
                {
                    section = row.Section;
                    sb.AppendLine("## " + section);
                    sb.AppendLine();
                    sb.AppendLine("| Operation | Size | Time per operation |");
                    sb.AppendLine("|---|---|---|");
                }

                sb.AppendLine("| " + row.Name + " | " + row.Size + " | " + Format(row.Microseconds) + " |");

                int index = rows.IndexOf(row);
                if (index + 1 == rows.Count || rows[index + 1].Section != section)
                    sb.AppendLine();
            }

            return sb.ToString();
        }

        private string BuildCsv()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("section,operation,size,microseconds");

            foreach (Row row in rows)
            {
                sb.AppendLine("\"" + row.Section + "\",\"" + row.Name + "\",\"" + row.Size + "\"," +
                              row.Microseconds.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture));
            }

            return sb.ToString();
        }
    }
}
