namespace MysteryDetective.Engine.Managers
{
    public class PlayerState
    {
        public string CurrentRoomId { get; private set; }
        public int CollectedClues { get; private set; }

        public PlayerState(string startingRoomId)
        {
            CurrentRoomId = startingRoomId;
            CollectedClues = 0;
        }

        public void MoveTo(string roomId)
        {
            CurrentRoomId = roomId;
        }

        public void CollectClue()
        {
            CollectedClues++;
        }

        // Used only when a saved game is loaded
        public void RestoreCollectedClues(int count)
        {
            CollectedClues = count < 0 ? 0 : count;
        }
    }
}
