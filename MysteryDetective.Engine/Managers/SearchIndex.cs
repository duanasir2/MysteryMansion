using System.Collections.Generic;
using MysteryDetective.Core.DataStructures;
using MysteryDetective.Core.Models;

namespace MysteryDetective.Engine.Managers
{
    public class SearchResult
    {
        // "suspect", "clue" or "room"
        public string Kind { get; set; }
        public string Id { get; set; }
        public string Title { get; set; }
    }

    // TRIE: instant prefix search over suspects, rooms and
    // collected clues. Every full name AND every single word of a
    // name is inserted, so "key", "silver" and "silver k" all find
    // the Silver Key.
    public class SearchIndex
    {
        private Trie trie;
        private Dictionary<string, SearchResult> items;

        public SearchIndex()
        {
            trie = new Trie();
            items = new Dictionary<string, SearchResult>();
        }

        public void Rebuild(
            List<SuspectData> suspects,
            List<RoomData> rooms,
            List<ClueData> collectedClues)
        {
            trie = new Trie();
            items = new Dictionary<string, SearchResult>();

            foreach (SuspectData suspect in suspects)
            {
                Add("suspect", suspect.Id, suspect.Name, suspect.Role);
            }

            foreach (RoomData room in rooms)
            {
                Add("room", room.Id, room.Name, null);
            }

            foreach (ClueData clue in collectedClues)
            {
                Add("clue", clue.Id, clue.Name, null);
            }
        }

        public List<SearchResult> Search(string prefix)
        {
            List<SearchResult> results = new List<SearchResult>();

            if (string.IsNullOrWhiteSpace(prefix))
                return results;

            foreach (string key in trie.SearchValuesByPrefix(prefix.Trim()))
            {
                results.Add(items[key]);
            }

            return results;
        }

        private void Add(string kind, string id, string title, string extraWords)
        {
            string key = kind + ":" + id;

            items[key] = new SearchResult
            {
                Kind = kind,
                Id = id,
                Title = title
            };

            InsertWords(title, key);
            InsertWords(extraWords, key);
        }

        private void InsertWords(string text, string key)
        {
            if (string.IsNullOrWhiteSpace(text))
                return;

            trie.Insert(text, key);

            string[] words = text.Split(
                new char[] { ' ', '.', '\'' },
                System.StringSplitOptions.RemoveEmptyEntries);

            foreach (string word in words)
            {
                trie.Insert(word, key);
            }
        }
    }
}
