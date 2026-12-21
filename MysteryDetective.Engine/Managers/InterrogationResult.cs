using System.Collections.Generic;
using MysteryDetective.Core.DataStructures;
using MysteryDetective.Core.Models;

namespace MysteryDetective.Engine.Managers
{
    public class InterrogationResult
    {
        public SuspectData Suspect { get; set; }

        // Every line of the conversation, in order
        public List<string> Lines { get; set; }

        // How many of the lines were reactions to evidence
        public int EvidenceReactions { get; set; }

        // The full conversation for the room scene. Each entry starts
        // with who speaks: "D|" = detective, "S|" = suspect.
        public List<string> Conversation { get; set; }

        // QUEUE: conversation bubbles are shown one at a time,
        // in the order they were spoken.
        public MyQueue CreateConversationQueue()
        {
            MyQueue queue = new MyQueue();

            if (Conversation != null)
            {
                foreach (string line in Conversation)
                {
                    queue.Enqueue(line);
                }
            }

            return queue;
        }

        // QUEUE: the dialogue is played one line at a time,
        // in the same order it was spoken.
        public MyQueue CreateDialogueQueue()
        {
            MyQueue queue = new MyQueue();

            foreach (string line in Lines)
            {
                queue.Enqueue(line);
            }

            return queue;
        }
    }

    // Shown on the final result screen
    public class CaseSummary
    {
        public int CluesCollected { get; set; }
        public int TotalClues { get; set; }
        public int SuspectsInterrogated { get; set; }
        public int TotalSuspects { get; set; }
        public int RoomsVisited { get; set; }
        public int TotalRooms { get; set; }
        public int MoveCount { get; set; }
        public int TotalTravelTime { get; set; }
        public int PlaySeconds { get; set; }
        public string Rank { get; set; }
    }
}
