# Mystery Mansion - Benchmark Results (sample run)

> These numbers come from one real run on a 2-core Linux machine using Mono.
> Times on your Windows PC with .NET Framework 4.8 will be different. Re-run
> `MysteryDetective.Bench.exe --bench` and use your own results in the presentation.
> The *shape* of the results (which method grows faster) is what matters.

Measured with System.Diagnostics.Stopwatch (median of 5 batches, after a warm-up run).

- Date: 2026-12-13 02:06
- Machine: Unix 6.18.44.1607, 2 logical processors
- Runtime: Mono 4.0.30319.42000

## 1. Graph traversal: BFS vs DFS (visit every room)

| Operation | Size | Time per operation |
|---|---|---|
| BFS.Traverse | mansion (8) | 2.80 µs |
| DFS.Traverse | mansion (8) | 2.97 µs |
| BFS.Traverse | 100 rooms | 53.86 µs |
| DFS.Traverse | 100 rooms | 70.07 µs |
| BFS.Traverse | 1000 rooms | 615.42 µs |
| DFS.Traverse | 1000 rooms | 784.30 µs |
| BFS.Traverse | 10000 rooms | 14.56 ms |
| DFS.Traverse | 10000 rooms | 13.79 ms |

## 2. Shortest route: BFS (fewest doors) vs Dijkstra (least time)

| Operation | Size | Time per operation |
|---|---|---|
| BFS.FindShortestPath | mansion (8) | 3.17 µs |
| Dijkstra.FindShortestRoute | mansion (8) | 7.31 µs |
| BFS.FindShortestPath | 100 rooms | 14.25 µs |
| Dijkstra.FindShortestRoute | 100 rooms | 299.19 µs |
| BFS.FindShortestPath | 1000 rooms | 275.56 µs |
| Dijkstra.FindShortestRoute | 1000 rooms | 20.28 ms |
| BFS.FindShortestPath | 3000 rooms | 964.48 µs |
| Dijkstra.FindShortestRoute | 3000 rooms | 222.11 ms |

## 3. Prefix search: Trie vs scanning a List

| Operation | Size | Time per operation |
|---|---|---|
| Trie.SearchByPrefix | 1000 words | 1.54 µs |
| List scan (StartsWith) | 1000 words | 7.94 µs |
| Trie.SearchByPrefix | 10000 words | 1.30 µs |
| List scan (StartsWith) | 10000 words | 79.67 µs |
| Trie.SearchByPrefix | 100000 words | 1.24 µs |
| List scan (StartsWith) | 100000 words | 771.86 µs |

## 4. Top 10 most important items: MaxHeap vs sorting a List

| Operation | Size | Time per operation |
|---|---|---|
| MaxHeap insert all + extract 10 | 1000 items | 157.48 µs |
| List.Sort + take 10 | 1000 items | 119.03 µs |
| MaxHeap insert all + extract 10 | 10000 items | 1.43 ms |
| List.Sort + take 10 | 10000 items | 1.72 ms |
| MaxHeap insert all + extract 10 | 100000 items | 14.59 ms |
| List.Sort + take 10 | 100000 items | 21.97 ms |

## 5. Stack and Queue: 100,000 push + pop operations

| Operation | Size | Time per operation |
|---|---|---|
| MyStack (list based) | 100000 ops | 3.44 ms |
| .NET Stack<string> | 100000 ops | 3.53 ms |
| MyQueue (linked list) | 100000 ops | 4.27 ms |
| .NET Queue<string> | 100000 ops | 3.47 ms |

## 6. Interval Checker: alibi overlap checks

| Operation | Size | Time per operation |
|---|---|---|
| HasOverlap (one check) | 1 pair | 1.15 µs |
| Check 4 alibis x crime window | 4 pairs | 9.96 µs |

