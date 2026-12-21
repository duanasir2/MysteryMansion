using System;
using System.Collections.Generic;
using MysteryDetective.Core.DataStructures;
using MysteryDetective.Core.Models;
using MysteryDetective.Engine.Validation;

namespace MysteryDetective.Engine.Managers
{
    // The central game object. The UI calls these methods;
    // all game rules live here and in the managers, never in the UI.
    public class GameSession
    {
        public PlayerState Player { get; private set; }
        public CaseData CurrentCase { get; private set; }
        public Graph MansionGraph { get; private set; }

        public ClueManager Clues { get; private set; }
        public InvestigationManager Investigation { get; private set; }
        public CaseProgressionManager Progression { get; private set; }

        // ---------- Added for the complete game ----------
        public RoutePlanner Routes { get; private set; }
        public TimelineManager Timeline { get; private set; }
        public NotificationCenter Notifications { get; private set; }
        public SearchIndex Search { get; private set; }

        public int TotalTravelTime { get; private set; }
        public int MoveCount { get; private set; }

        // Real playing time in seconds. The UI adds time once per
        // second while the game is not paused.
        public int PlaySeconds { get; private set; }

        public bool IsFinished { get; private set; }
        public AccusationResult FinalResult { get; private set; }

        // STACK: previous rooms, used by Undo Movement
        private MyStack movementHistory;

        private HashSet<string> visitedRooms;
        private Dictionary<string, List<string>> transcripts;

        // Explorable room scenes (optional; loaded from scenes.json)
        private ScenesData scenes;
        private HashSet<string> searchedHotspots = new HashSet<string>();
        private List<RoomData> rooms;

        public GameSession(
            CaseData currentCase,
            Graph mansionGraph,
            string startingRoomId)
            : this(currentCase, mansionGraph, startingRoomId, null)
        {
        }

        public GameSession(
            CaseData currentCase,
            Graph mansionGraph,
            string startingRoomId,
            MansionData mansionData)
        {
            if (currentCase == null)
                throw new ArgumentNullException("currentCase");

            if (mansionGraph == null)
                throw new ArgumentNullException("mansionGraph");

            if (!mansionGraph.ContainsVertex(startingRoomId))
                throw new ArgumentException("Starting room does not exist.");

            CurrentCase = currentCase;
            MansionGraph = mansionGraph;

            Player = new PlayerState(startingRoomId);

            movementHistory = new MyStack();

            Clues = new ClueManager(currentCase);

            Investigation = new InvestigationManager(
                currentCase, Clues
            );

            Progression = new CaseProgressionManager(
                Investigation
            );

            rooms = BuildRoomList(mansionGraph, mansionData);

            Routes = new RoutePlanner(mansionGraph);
            Timeline = new TimelineManager(
                currentCase, Investigation.Suspects, Routes);
            Notifications = new NotificationCenter();
            Search = new SearchIndex();

            visitedRooms = new HashSet<string>();
            visitedRooms.Add(startingRoomId);

            transcripts = new Dictionary<string, List<string>>();

            RebuildSearchIndex();
        }

        // ================= ROOMS =================

        public List<RoomData> Rooms
        {
            get { return new List<RoomData>(rooms); }
        }

        public RoomData GetRoom(string roomId)
        {
            foreach (RoomData room in rooms)
            {
                if (room.Id == roomId)
                    return room;
            }

            return null;
        }

        public string GetRoomName(string roomId)
        {
            RoomData room = GetRoom(roomId);

            return room == null ? roomId : room.Name;
        }

        public RoomData CurrentRoom
        {
            get { return GetRoom(Player.CurrentRoomId); }
        }

        // Rooms that share a door with the current room
        public List<string> GetConnectedRoomIds()
        {
            List<string> result = new List<string>();

            foreach (Graph.Edge edge in
                MansionGraph.GetNeighbours(Player.CurrentRoomId))
            {
                result.Add(edge.Destination);
            }

            return result;
        }

        public bool IsVisited(string roomId)
        {
            return visitedRooms.Contains(roomId);
        }

        public int GetVisitedCount()
        {
            return visitedRooms.Count;
        }

        // ================= MOVEMENT =================

        public bool MovePlayer(string destinationRoomId)
        {
            if (IsFinished)
                return false;

            if (string.IsNullOrWhiteSpace(destinationRoomId))
                return false;

            if (!MansionGraph.ContainsVertex(destinationRoomId))
                return false;

            if (destinationRoomId == Player.CurrentRoomId)
                return false;

            var neighbours = MansionGraph.GetNeighbours(
                Player.CurrentRoomId
            );

            bool isConnected = false;
            int travelTime = 0;

            foreach (var edge in neighbours)
            {
                if (edge.Destination == destinationRoomId)
                {
                    isConnected = true;
                    travelTime = edge.TravelTime;
                    break;
                }
            }

            if (!isConnected)
            {
                Notifications.Push(
                    NotificationType.Warning,
                    "No door",
                    "There is no door from the " +
                    GetRoomName(Player.CurrentRoomId) + " to the " +
                    GetRoomName(destinationRoomId) + ".");

                return false;
            }

            movementHistory.Push(Player.CurrentRoomId);
            Player.MoveTo(destinationRoomId);

            TotalTravelTime += travelTime;
            MoveCount++;

            bool firstVisit = visitedRooms.Add(destinationRoomId);

            Notifications.Push(
                NotificationType.Info,
                firstVisit ? "New room discovered" : "Moved",
                "You entered the " + GetRoomName(destinationRoomId) +
                " (" + travelTime + " min).");

            return true;
        }

        public void AddPlayTime(int seconds)
        {
            if (seconds > 0 && !IsFinished)
                PlaySeconds += seconds;
        }

        // How many moves can currently be undone (size of the stack)
        public int UndoDepth
        {
            get { return movementHistory.Count; }
        }

        // The room the next Undo would return to (null if none)
        public string PeekUndoRoom()
        {
            return movementHistory.IsEmpty() ? null : movementHistory.Peek();
        }

        public bool CanUndo
        {
            get { return !movementHistory.IsEmpty() && !IsFinished; }
        }

        public bool UndoMove()
        {
            if (movementHistory.IsEmpty() || IsFinished)
                return false;

            string previousRoom = movementHistory.Pop();

            int travelTime = MansionGraph.GetTravelTime(
                Player.CurrentRoomId, previousRoom);

            Player.MoveTo(previousRoom);

            // Undo reverses the move completely, including its time
            if (travelTime > 0)
                TotalTravelTime -= travelTime;

            if (MoveCount > 0)
                MoveCount--;

            Notifications.Push(
                NotificationType.Info,
                "Move undone",
                "You returned to the " + GetRoomName(previousRoom) + ".");

            return true;
        }

        // ================= SUSPECTS =================

        public bool InterrogateSuspect(string suspectId)
        {
            return Interrogate(suspectId) != null;
        }

        // Interrogates a suspect once. Returns null if the suspect
        // does not exist, was already questioned, or the game is over.
        // Suspects react to evidence the detective already holds.
        public InterrogationResult Interrogate(string suspectId)
        {
            if (IsFinished)
                return null;

            var suspect = Investigation.Suspects.InterrogateSuspect(suspectId);

            if (suspect == null)
                return null;

            InterrogationResult result = new InterrogationResult();
            result.Suspect = suspect;
            result.Lines = new List<string>();

            if (suspect.Interrogation != null)
                result.Lines.AddRange(suspect.Interrogation);

            if (result.Lines.Count == 0)
                result.Lines.Add(suspect.Description);

            // Conversation for the scene: detective question, then answer
            result.Conversation = new List<string>();

            for (int i = 0; i < result.Lines.Count; i++)
            {
                if (suspect.Questions != null && i < suspect.Questions.Count)
                    result.Conversation.Add("D|" + suspect.Questions[i]);

                result.Conversation.Add("S|" + result.Lines[i]);
            }

            if (suspect.EvidenceResponses != null)
            {
                foreach (ClueData clue in Clues.GetCollectedClues())
                {
                    string reaction;

                    if (suspect.EvidenceResponses.TryGetValue(clue.Id, out reaction))
                    {
                        result.Lines.Add(
                            "[You show the " + clue.Name + "] " + reaction);

                        result.Conversation.Add("D|What can you tell me about this " + clue.Name.ToLower() + "?");
                        result.Conversation.Add("S|" + reaction);

                        result.EvidenceReactions++;
                    }
                }
            }

            transcripts[suspect.Id] = new List<string>(result.Lines);

            Notifications.Push(
                NotificationType.Success,
                "Interrogation complete",
                suspect.Name + "'s statement was added to the journal.");

            Progression.CheckProgress();

            return result;
        }

        // Lines heard during an earlier interrogation (empty if none)
        public List<string> GetTranscript(string suspectId)
        {
            List<string> lines;

            if (transcripts.TryGetValue(suspectId, out lines))
                return new List<string>(lines);

            return new List<string>();
        }

        // ================= CLUES =================

        public bool CollectClue(string clueId)
        {
            if (IsFinished)
                return false;

            bool result = Clues.CollectClue(
                clueId,
                Player.CurrentRoomId
            );

            if (result)
            {
                Player.CollectClue();
                Progression.CheckProgress();

                ClueData clue = Clues.GetClueById(clueId);

                Notifications.Push(
                    NotificationType.Evidence,
                    "Evidence collected",
                    clue.Name + " was added to your Evidence Journal.");

                RebuildSearchIndex();
            }

            return result;
        }

        // ================= ROOM SCENES =================

        // Connects the explorable scenes (hotspots and suspect places)
        public void AttachScenes(ScenesData sceneData)
        {
            scenes = sceneData;
        }

        public bool HasScenes
        {
            get { return scenes != null; }
        }

        public ScenesData Scenes
        {
            get { return scenes; }
        }

        public RoomScene GetRoomScene(string roomId)
        {
            if (scenes == null)
                return null;

            foreach (RoomScene room in scenes.Rooms)
            {
                if (room.RoomId == roomId)
                    return room;
            }

            return null;
        }

        // Room where a suspect waits, or null if they are not placed
        public string GetSuspectRoomId(string suspectId)
        {
            SuspectPlacement placement = GetSuspectPlacement(suspectId);
            return placement == null ? null : placement.RoomId;
        }

        public SuspectPlacement GetSuspectPlacement(string suspectId)
        {
            if (scenes == null)
                return null;

            foreach (SuspectPlacement placement in scenes.Suspects)
            {
                if (placement.SuspectId == suspectId)
                    return placement;
            }

            return null;
        }

        public List<SuspectData> GetSuspectsInRoom(string roomId)
        {
            List<SuspectData> result = new List<SuspectData>();

            foreach (SuspectData suspect in CurrentCase.Suspects)
            {
                if (GetSuspectRoomId(suspect.Id) == roomId)
                    result.Add(suspect);
            }

            return result;
        }

        public bool IsSearched(string hotspotId)
        {
            return searchedHotspots.Contains(hotspotId);
        }

        public int CountSearched(string roomId)
        {
            RoomScene room = GetRoomScene(roomId);
            int count = 0;

            if (room != null)
            {
                foreach (HotspotData spot in room.Hotspots)
                {
                    if (searchedHotspots.Contains(spot.Id))
                        count++;
                }
            }

            return count;
        }

        // The detective searches an object in the current room.
        // If a clue is hidden there, it is collected.
        // Returns null if the object is not in this room.
        public HotspotSearchResult SearchHotspot(string hotspotId)
        {
            if (IsFinished)
                return null;

            RoomScene room = GetRoomScene(Player.CurrentRoomId);

            if (room == null)
                return null;

            HotspotData spot = null;

            foreach (HotspotData candidate in room.Hotspots)
            {
                if (candidate.Id == hotspotId)
                    spot = candidate;
            }

            if (spot == null)
                return null;

            HotspotSearchResult result = new HotspotSearchResult();
            result.Hotspot = spot;
            result.FirstSearch = searchedHotspots.Add(spot.Id);
            result.Text = spot.Text;

            if (!string.IsNullOrWhiteSpace(spot.ClueId))
            {
                ClueData clue = Clues.GetClueById(spot.ClueId);

                if (CollectClue(spot.ClueId))
                {
                    result.FoundClue = clue;
                }
                else
                {
                    result.Text = "You already took the " + clue.Name.ToLower() + " from here.";
                }
            }

            return result;
        }

        // Suspects can only be questioned in the room where they wait
        public bool CanTalkTo(string suspectId, out string reason)
        {
            reason = null;

            SuspectData suspect = Investigation.Suspects.GetSuspectById(suspectId);

            if (suspect == null)
            {
                reason = "Unknown suspect.";
                return false;
            }

            string roomId = GetSuspectRoomId(suspectId);

            if (roomId != null && roomId != Player.CurrentRoomId)
            {
                reason = suspect.Name + " is in the " + GetRoomName(roomId) + ".";
                return false;
            }

            if (Investigation.Suspects.IsInterrogated(suspectId))
            {
                reason = "You have already questioned " + suspect.Name + ".";
                return false;
            }

            return true;
        }

        public InterrogationResult TalkTo(string suspectId)
        {
            string reason;

            if (!CanTalkTo(suspectId, out reason))
                return null;

            return Interrogate(suspectId);
        }

        // ================= ACCUSATION =================

        public bool CanAccuse(out string reason)
        {
            reason = null;

            if (IsFinished)
            {
                reason = "This case is already closed.";
                return false;
            }

            int needed = CurrentCase.MinCluesForAccusation;

            if (Clues.GetCollectedCount() < needed)
            {
                reason = "Collect at least " + needed + " pieces of evidence " +
                         "before making an accusation (" +
                         Clues.GetCollectedCount() + "/" + needed + ").";
                return false;
            }

            if (CurrentCase.RequireAllInterrogations &&
                Investigation.Suspects.GetInterrogatedCount() <
                Investigation.GetTotalSuspects())
            {
                reason = "Interrogate every suspect before making an accusation (" +
                         Investigation.Suspects.GetInterrogatedCount() + "/" +
                         Investigation.GetTotalSuspects() + ").";
                return false;
            }

            return true;
        }

        public AccusationResult SubmitAccusation(
            string suspectId, List<string> evidenceIds)
        {
            string reason;

            if (!CanAccuse(out reason))
                throw new InvalidOperationException(reason);

            HashSet<string> collected = new HashSet<string>();

            foreach (ClueData clue in Clues.GetCollectedClues())
            {
                collected.Add(clue.Id);
            }

            AccusationValidator validator = new AccusationValidator();

            AccusationResult result = validator.Validate(
                CurrentCase, suspectId, evidenceIds, collected);

            FinalResult = result;
            IsFinished = true;

            return result;
        }

        public CaseSummary GetCaseSummary()
        {
            CaseSummary summary = new CaseSummary();

            summary.CluesCollected = Clues.GetCollectedCount();
            summary.TotalClues = Investigation.GetTotalClues();
            summary.SuspectsInterrogated = Investigation.Suspects.GetInterrogatedCount();
            summary.TotalSuspects = Investigation.GetTotalSuspects();
            summary.RoomsVisited = visitedRooms.Count;
            summary.TotalRooms = MansionGraph.GetVertexCount();
            summary.MoveCount = MoveCount;
            summary.TotalTravelTime = TotalTravelTime;
            summary.PlaySeconds = PlaySeconds;

            if (FinalResult == null || !FinalResult.IsCorrect)
            {
                summary.Rank = "Case Unsolved";
            }
            else if (FinalResult.UnrelatedEvidencePresented == 0 &&
                     summary.CluesCollected == summary.TotalClues)
            {
                summary.Rank = "Master Detective";
            }
            else
            {
                summary.Rank = "Inspector";
            }

            return summary;
        }

        // ================= SAVE / LOAD =================

        public SaveGameData CreateSaveData()
        {
            SaveGameData data = new SaveGameData();

            data.CaseId = CurrentCase.CaseId;
            data.CurrentRoomId = Player.CurrentRoomId;
            data.VisitedRoomIds = new List<string>(visitedRooms);
            data.InterrogatedSuspectIds = Investigation.Suspects.GetInterrogatedIds();
            data.MovementHistory = movementHistory.ToList();
            data.TotalTravelTime = TotalTravelTime;
            data.MoveCount = MoveCount;
            data.PlaySeconds = PlaySeconds;
            data.SearchedHotspotIds = new List<string>(searchedHotspots);

            foreach (ClueData clue in Clues.GetCollectedClues())
            {
                data.CollectedClueIds.Add(clue.Id);
            }

            foreach (KeyValuePair<string, List<string>> item in transcripts)
            {
                data.Transcripts[item.Key] = new List<string>(item.Value);
            }

            return data;
        }

        // Builds a session from saved data. Returns null (with a
        // message) if the save does not match this case or mansion.
        public static GameSession FromSaveData(
            CaseData currentCase,
            Graph mansionGraph,
            MansionData mansionData,
            SaveGameData data,
            out string errorMessage)
        {
            return FromSaveData(currentCase, mansionGraph, mansionData, null, data, out errorMessage);
        }

        public static GameSession FromSaveData(
            CaseData currentCase,
            Graph mansionGraph,
            MansionData mansionData,
            ScenesData sceneData,
            SaveGameData data,
            out string errorMessage)
        {
            errorMessage = null;

            if (data == null)
            {
                errorMessage = "No save data.";
                return null;
            }

            if (data.CaseId != currentCase.CaseId)
            {
                errorMessage = "The saved game belongs to a different case.";
                return null;
            }

            if (!mansionGraph.ContainsVertex(data.CurrentRoomId))
            {
                errorMessage = "The saved room no longer exists.";
                return null;
            }

            GameSession session = new GameSession(
                currentCase, mansionGraph, data.CurrentRoomId, mansionData);

            session.AttachScenes(sceneData);

            if (data.SearchedHotspotIds != null)
            {
                foreach (string hotspotId in data.SearchedHotspotIds)
                    session.searchedHotspots.Add(hotspotId);
            }

            foreach (string roomId in data.VisitedRoomIds)
            {
                if (!mansionGraph.ContainsVertex(roomId))
                {
                    errorMessage = "The save contains an unknown room.";
                    return null;
                }

                session.visitedRooms.Add(roomId);
            }

            foreach (string clueId in data.CollectedClueIds)
            {
                if (!session.Clues.RestoreCollected(clueId))
                {
                    errorMessage = "The save contains an unknown clue.";
                    return null;
                }
            }

            session.Player.RestoreCollectedClues(session.Clues.GetCollectedCount());

            foreach (string suspectId in data.InterrogatedSuspectIds)
            {
                if (!session.Investigation.Suspects.RestoreInterrogated(suspectId))
                {
                    errorMessage = "The save contains an unknown suspect.";
                    return null;
                }
            }

            foreach (string roomId in data.MovementHistory)
            {
                if (!mansionGraph.ContainsVertex(roomId))
                {
                    errorMessage = "The save contains an unknown room.";
                    return null;
                }

                session.movementHistory.Push(roomId);
            }

            foreach (KeyValuePair<string, List<string>> item in data.Transcripts)
            {
                session.transcripts[item.Key] = new List<string>(item.Value);
            }

            session.TotalTravelTime = Math.Max(0, data.TotalTravelTime);
            session.MoveCount = Math.Max(0, data.MoveCount);
            session.PlaySeconds = Math.Max(0, data.PlaySeconds);

            session.Progression.CheckProgress();
            session.RebuildSearchIndex();

            return session;
        }

        // ================= HELPERS =================

        private void RebuildSearchIndex()
        {
            Search.Rebuild(
                CurrentCase.Suspects,
                rooms,
                Clues.GetCollectedClues());
        }

        // Use the real room data if we have it, otherwise make
        // simple placeholder rooms from the graph (used by tests)
        private static List<RoomData> BuildRoomList(
            Graph graph, MansionData mansionData)
        {
            List<RoomData> list = new List<RoomData>();

            if (mansionData != null && mansionData.Rooms != null)
            {
                list.AddRange(mansionData.Rooms);
                return list;
            }

            foreach (string roomId in graph.GetVertices())
            {
                RoomData room = new RoomData();
                room.Id = roomId;
                room.Name = roomId;
                room.Description = "";
                room.Doors = new List<DoorData>();
                list.Add(room);
            }

            return list;
        }
    }
}
