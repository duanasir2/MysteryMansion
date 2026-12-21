# Mystery Mansion — A DSA-Based Crime Investigation Game

A detective game for Windows, built in C# with Windows Forms (.NET Framework 4.8). You play a detective who walks through a mansion on a stormy night, searches each room for hidden evidence, questions four suspects face to face and accuses the thief who stole the Ashbourne Star diamond.

*Mystery Mansion* is the game's name. The solution and code still use the original project names (`MysteryDetective.Core`, `MysteryDetective.UI`, …).

The game is also a Data Structures & Algorithms project. Every data structure in the code is used while you play, not just stored in a class.

![Main menu](docs/screenshots/01_main_menu.jpg)

![Investigation screen](docs/screenshots/02_dashboard.jpg)

![Questioning a suspect](docs/screenshots/24_scene_suspect_answers.jpg)

> The screenshots in `docs/screenshots` were rendered on Linux and use substitute fonts. Replace them with screenshots taken on Windows before you publish.

---

## Features

- **Interactive mansion map.** The 8 rooms and 9 doors are drawn as a graph. The map shows which room you are in, which doors are open, how long each door takes to walk through, which rooms you have visited, and any evidence you saw but left behind.
- **Route planner.** Finds the fastest route (Dijkstra), the route through the fewest doors (BFS) or an order for exploring every room (DFS), and draws it on the map.
- **Explorable rooms.** Each of the 8 rooms is a painted scene with the detective in it. Click anywhere and the detective walks there. Door signs lead to the connected rooms, with a fade between rooms. **Undo Move** steps back through your path.
- **Hidden evidence.** Clues are not listed; you must find them. Hover over furniture and objects (fireplace, desk drawer, pantry door, bookshelves…) and click to make the detective search. Most places only hold a description, and some of those descriptions are hints. Six places hide the six clues. Each clue has a description, a detective's analysis and an importance score.
- **Evidence Journal.** A two-page notebook with three tabs:
  - **Evidence:** ranked by importance (Max-Heap).
  - **Suspects & Alibis:** suspect statements checked against the crime window (Interval Checker).
  - **Case Analytics:** shows live what each data structure is doing.
  - A search box (Trie) finds suspects, rooms and evidence by prefix.
- **Face-to-face interrogations.**
  - Each suspect waits in their own room: the Butler in the Kitchen, Lady Victoria in the Living Room, Professor Henry in the Library, Miss Clara in the Master Bedroom.
  - Click a suspect to walk over. The detective asks questions and the suspect answers in speech bubbles, played one at a time from a queue.
  - Each suspect can be questioned only once, and they react to evidence you are already carrying.
- **Final accusation.** Choose a suspect and the evidence that proves your case. The answer is stored in `case.json` and is never revealed before you accuse. There are three outcomes: **Case Solved**, **Case Dismissed** (right person, not enough proof) and **The Wrong Person**.
- **Results screen.** Shows a rank, your statistics and the full solution.
- **Save & Continue.** Progress is saved as JSON. A missing or damaged save file is handled safely.
- **Pause menu.** Resume, save, settings, help, restart, main menu, exit. The play clock stops while paused.
- **Settings.** Sound effects, music on/off and volume, animations, route drawing.
- **Polish.** Background music, sound effects, toast notifications, fades, hover effects and confirmation dialogs.
- **Keyboard shortcuts:** `Esc` pause · `J` journal · `Ctrl+S` save · `Ctrl+Z`/`Backspace` undo · `Space` next line · `F1` help.

---

## Data structures and algorithms in the game

| DSA | Where it is used while playing | Code |
|---|---|---|
| **Graph** (adjacency list) | The mansion: rooms are vertices, doors are weighted edges (travel minutes). Movement is only allowed along an edge. | `Core/DataStructures/Graph.cs` |
| **BFS** (uses `MyQueue`) | Route planner **Fewest doors**. Also checks at start-up that every room and clue can be reached. Counts doors between an alibi room and the crime scene. | `Core/Algorithms/BFS.cs`, `Engine/Managers/RoutePlanner.cs`, `Engine/Validation/CaseValidator.cs` |
| **DFS** (uses `MyStack`) | Route planner **Explore** shows a depth-first order for visiting every room. | `Core/Algorithms/DFS.cs` |
| **Dijkstra** | Route planner **Fastest** finds the route with the least travel time and rebuilds the path from the `previous` links. | `Core/Algorithms/Dijkstra.cs` |
| **Stack** | **Undo Move**: each move pushes the previous room and undo pops it. The stack is saved and restored with the game. | `Core/DataStructures/MyStack.cs`, `Engine/Managers/GameSession.cs` |
| **Queue** (linked list) | **Notifications**: game events are queued and shown one at a time, first in, first out. **Conversations**: the detective's questions and the suspect's answers are queued and shown as speech bubbles, one per click. | `Core/DataStructures/MyQueue.cs`, `Engine/Managers/NotificationCenter.cs`, `UI/Controls/ToastManager.cs` |
| **Max-Heap** | Evidence Journal ranks collected evidence by importance. Each clue's importance is its priority; `ExtractMaxItem()` always returns the most important clue left. | `Core/DataStructures/MaxHeap.cs`, `Engine/Managers/ClueManager.cs` |
| **Trie** | Journal search box. Every name and every word of a name is inserted, so `key`, `silver` and `silver k` all find the Silver Key. | `Core/DataStructures/Trie.cs`, `Engine/Managers/SearchIndex.cs` |
| **Interval Checker** | **Alibi Board**: each suspect's claimed time in a room is compared with the crime window (minutes overlapping) and with other suspects in the same room at the same time (witnesses). | `Core/Algorithms/IntervalChecker.cs`, `Engine/Managers/TimelineManager.cs` |

### Complexity (V = rooms, E = doors, n = items, L = word length)

| Operation | Time |
|---|---|
| BFS / DFS traversal | O(V + E) |
| BFS shortest path (unweighted) | O(V + E) |
| Dijkstra (linear scan to pick the next room) | O(V²) |
| Stack push/pop, Queue enqueue/dequeue | O(1) |
| Max-Heap insert / extract-max | O(log n) |
| Trie insert / prefix lookup | O(L) + size of the results |
| Interval overlap check | O(1) |

---

## Architecture

```
MysteryDetective.UI       Windows Forms screens, custom controls, art, sound
        │  (only calls Engine methods; contains no game rules)
        ▼
MysteryDetective.Engine   Game rules: GameSession, managers, route planner,
        │                 timeline, notifications, accusation & case validation
        ▼
MysteryDetective.Core     Data structures, algorithms, models, JSON loaders,
                          save-game and settings services (Newtonsoft.Json)

MysteryDetective.Tests    MSTest unit tests for Core and Engine
MysteryDetective.Bench    Console app: original DSA demo + Stopwatch benchmarks
```

Click handlers in the UI only call an Engine method and then redraw the screen. For example, clicking a room calls `GameSession.MovePlayer(roomId)`. The Engine checks the door, updates the stack, the visited rooms and the travel time, and queues a notification. The UI then shows the result.

### Project structure

```
MysteryDetective.Core/
  Algorithms/      BFS, DFS, Dijkstra, IntervalChecker
  DataStructures/  Graph, MyStack, MyQueue, MaxHeap, Trie
  Models/          CaseData, SuspectData, ClueData, RoomData, DoorData, MansionData,
                   TimeWindow, SaveGameData, GameSettings, SceneData
  Services/        MansionLoader, CaseLoader, SceneLoader, SaveGameService, SettingsService
MysteryDetective.Engine/
  Managers/        GameSession, PlayerState, ClueManager, SuspectManager,
                   InvestigationManager, CaseProgressionManager, RoutePlanner,
                   TimelineManager, NotificationCenter, SearchIndex, GameFactory,
                   InterrogationResult, HotspotSearchResult
  Validation/      AccusationValidator, CaseValidator
MysteryDetective.UI/
  Cases/           mansion.json, case.json, scenes.json, case_format.md
  Forms/           MainMenuForm, GameForm, EvidenceJournalForm, InterrogationForm,
                   AccusationForm, ResultForm, PauseForm, SettingsForm,
                   HowToPlayForm, ClueDialog, ThemedDialog (+ ConfirmDialog)
  Controls/        RoomSceneControl (the explorable room), MansionMapControl,
                   GoldButton, CardPanel, GameCards, ToastManager, SmallControls
  Theme/           Theme (colours, fonts), Assets (image loading), AppState
  Audio/           AudioManager
  Images/          mainmenu_bg.jpeg, paper.png, Rooms/R01-R08.png
  Sprites/         Characters/ (detective walk cycle, suspects), Suspects/S01-S04.png,
                   Clues/C01-C06.png, Icons/*.png
  Sounds/          *.wav (effects + music_theme.wav)
MysteryDetective.Tests/
  AlgorithmTests/  DataStructureTests/  EngineTests/  TestData.cs
MysteryDetective.Bench/
  Benchmarks/      BenchmarkRunner, GraphGenerator, DsaDemo
```

---

## Setup and running

**Requirements:** Windows 10/11, Visual Studio 2022 or newer (Community is fine) with the **.NET desktop development** workload, and .NET Framework 4.8.

1. Clone the repository and open `MysteryDetectiveGame.slnx`.
2. Restore the NuGet packages. Visual Studio usually does this automatically. If not, right-click the solution and choose **Restore NuGet Packages**. The packages are Newtonsoft.Json for Core and MSTest for Tests.
3. Right-click **MysteryDetective.UI**, choose **Set as Startup Project**, then press **F5**.

### Image, sound and JSON files

Every asset is part of the UI project with **Build Action = Content** and **Copy to Output Directory = Copy if newer**. They are copied next to the `.exe`, in the `Images`, `Sprites`, `Sounds` and `Cases` folders.

To add or replace an asset:

1. Put the file in the right folder, for example `Images/Rooms/R03.png` to replace the Kitchen picture.
2. In Solution Explorer, turn on **Show All Files**, right-click the file and choose **Include In Project**.
3. In **Properties**, set **Build Action = Content** and **Copy to Output Directory = Copy if newer**.

File names follow the IDs in the JSON: room pictures are `R01.png`–`R08.png`, portraits `S01.png`–`S04.png` and clue icons `C01.png`–`C06.png`. If a picture is missing, the game draws a placeholder instead of crashing.

### Save files

Saved games and settings are stored in `%AppData%\MysteryDetective\` as `savegame.json` and `settings.json`. Delete them to reset.

---

## The case data

`Cases/case.json` holds the whole story. The original fields are unchanged. The fields added for the full game are:

| Field | Purpose |
|---|---|
| `startingRoomId`, `crimeWindow` | Where you start; where and when the theft happened |
| `culpritId`, `requiredEvidence`, `solution` | The secret answer, used only by `AccusationValidator` and shown after the accusation |
| `minCluesForAccusation`, `requireAllInterrogations` | Rules that stop you accusing too early |
| suspect `role`, `interrogation`, `evidenceResponses`, `schedule` | Dialogue, reactions to evidence, and claimed whereabouts (for the Alibi Board) |
| clue `detail`, `importance`, `pointsTo` | Detective's analysis, Max-Heap priority, related suspects |

| suspect `questions` | The detective's questions; question N is asked before answer N |

`Cases/scenes.json` describes the explorable rooms:
- **Floor line.** Where the characters stand in each room.
- **Searchable places.** Each one has a name, a clickable area in picture pixels (640×360), where the detective stands, what he finds, and optionally the clue hidden there.
- **Suspect positions.** Which room each suspect waits in, and where in the room they stand.

`SceneLoader` checks that every clue is hidden in exactly one place in its own room.

The full format is described in [`MysteryDetective.UI/Cases/case_format.md`](MysteryDetective.UI/Cases/case_format.md). To change the culprit or the proof, edit `case.json`. No code changes are needed.

---

## Testing

The tests use MSTest. Open **Test → Test Explorer** and choose **Run All**.

| Area | Tests |
|---|---|
| Algorithms: BFS, DFS (true depth-first order), Dijkstra route rebuilding, Interval Checker | `AlgorithmTests/AlgorithmTests.cs` |
| Data structures: Graph, Stack, Queue (linked list), Max-Heap (labelled items, 500 random values), Trie values | `DataStructureTests/DSATests.cs`, `DataStructureExtraTests.cs` |
| Loaders and the real `mansion.json`/`case.json`, case validation, the real case solved from start to finish | `EngineTests/LoaderTests.cs`, `RealCaseTests.cs` |
| Movement, undo, visited rooms, travel time, notifications, interrogation, alibis, search, ranking, routes | `EngineTests/GameSessionTests.cs`, `GameplayTests.cs`, `ClueManagerTests.cs`, `SuspectManagerTests.cs`, `CaseProgressionTests.cs` |
| Accusation outcomes, early-accusation rules, ranks | `EngineTests/AccusationTests.cs` |
| Save/load round trip, damaged and missing saves, settings | `EngineTests/SaveLoadTests.cs` |
| Searching places, hidden clues, talking only in the suspect's room, conversation order, the real scenes and a full game played by searching and talking | `EngineTests/SceneTests.cs` |

There are 99 tests in total (the 32 original tests plus 67 new ones).

---

## Benchmarks

Run **MysteryDetective.Bench**, either from Visual Studio or with `MysteryDetective.Bench.exe --bench`. Use `--demo` for the original step-by-step demonstration. Each measurement uses `Stopwatch` with a warm-up run, then takes the median of 5 batches. The results are saved to `bin\Debug\Results\benchmark_results.md` and `.csv`.

What the results show (sample run in [`docs/benchmark_results_sample.md`](docs/benchmark_results_sample.md)):

- **BFS vs DFS.** Both visit every room once, so both grow in a straight line with the size of the mansion, at O(V + E).
- **BFS vs Dijkstra.**
  - BFS answers "fewest doors" in O(V + E).
  - Dijkstra answers "least time" and has to consider travel times. This simple version is O(V²), so going from 1,000 to 3,000 rooms made it about 11 times slower, close to the 9 times predicted by V².
  - For the 8-room mansion, both take only a few microseconds.
- **Trie vs list scan.**
  - A Trie lookup only follows the letters of the prefix, so it took about 1.3 µs for 1,000 words and for 100,000 words.
  - Scanning a list checks every word, so it grew from about 8 µs to about 770 µs.
- **Max-Heap vs sorting.** Inserting every item costs up to O(n log n), but taking the top 10 then costs only 10 × O(log n), with no full sort. The heap was slower than `List.Sort` at 1,000 items but faster at 10,000 and 100,000.
- **Stack and Queue.** Our own versions run at about the same speed as the built-in .NET collections, because every operation is O(1).

---

## Credits

- Room illustrations, suspect portraits, icons, parchment texture, sound effects and music were created for this project.
- The main menu background (`mainmenu_bg.jpeg`) came with the original project. Check where it came from and its licence before publishing the repository.
- University semester project: *Data Structures & Algorithms*.
