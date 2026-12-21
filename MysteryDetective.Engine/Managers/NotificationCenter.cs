using System;
using MysteryDetective.Core.DataStructures;

namespace MysteryDetective.Engine.Managers
{
    public enum NotificationType
    {
        Info,
        Success,
        Warning,
        Evidence
    }

    public class GameNotification
    {
        public NotificationType Type { get; private set; }
        public string Title { get; private set; }
        public string Message { get; private set; }

        public GameNotification(
            NotificationType type, string title, string message)
        {
            Type = type;
            Title = title;
            Message = message;
        }
    }

    // QUEUE: game events wait here in the order they happened.
    // The UI takes them out one at a time (first in, first out)
    // and shows each one as a pop-up card.
    //
    // MyQueue stores strings, so each event is stored as
    // "Type|Title|Message".
    public class NotificationCenter
    {
        private const char Separator = '|';

        private MyQueue queue;

        public NotificationCenter()
        {
            queue = new MyQueue();
        }

        public int PendingCount
        {
            get { return queue.Count; }
        }

        public bool HasPending()
        {
            return !queue.IsEmpty();
        }

        public void Push(NotificationType type, string title, string message)
        {
            string entry =
                type.ToString() + Separator +
                Clean(title) + Separator +
                Clean(message);

            queue.Enqueue(entry);
        }

        // Next event, or null if there is nothing waiting
        public GameNotification Next()
        {
            if (queue.IsEmpty())
                return null;

            string[] parts = queue.Dequeue().Split(Separator);

            NotificationType type =
                (NotificationType)Enum.Parse(typeof(NotificationType), parts[0]);

            return new GameNotification(type, parts[1], parts[2]);
        }

        public void Clear()
        {
            queue.Clear();
        }

        private string Clean(string text)
        {
            if (text == null)
                return "";

            return text.Replace(Separator, '/');
        }
    }
}
