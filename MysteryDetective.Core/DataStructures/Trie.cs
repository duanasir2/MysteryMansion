
using System;
using System.Collections.Generic;

namespace MysteryDetective.Core.DataStructures
{
    public class Trie
    {
        private class TrieNode
        {
            public Dictionary<char, TrieNode> Children;
            public bool IsEndOfWord;

            // Values stored at this word, e.g. "clue:C03".
            // Lets a search result point back to the real game object.
            public List<string> Values;

            public TrieNode()
            {
                Children = new Dictionary<char, TrieNode>();
                IsEndOfWord = false;
                Values = new List<string>();
            }
        }

        private TrieNode root;

        public Trie()
        {
            root = new TrieNode();
        }

        // Insert a word into Trie
        public void Insert(string word)
        {
            InsertWord(word);
        }

        // Insert a word and remember which object it belongs to.
        // Example: Insert("Silver Key", "clue:C03")
        public void Insert(string word, string value)
        {
            TrieNode end = InsertWord(word);

            if (end != null &&
                value != null &&
                !end.Values.Contains(value))
            {
                end.Values.Add(value);
            }
        }

        private TrieNode InsertWord(string word)
        {
            if (string.IsNullOrWhiteSpace(word))
            {
                return null;
            }

            word = word.ToLower();

            TrieNode current = root;

            for (int i = 0; i < word.Length; i++)
            {
                char character = word[i];

                if (!current.Children.ContainsKey(character))
                {
                    current.Children.Add(
                        character, new TrieNode());
                }

                current = current.Children[character];
            }

            current.IsEndOfWord = true;

            return current;
        }

        // Search words using a prefix
        public List<string> SearchByPrefix(string prefix)
        {
            List<string> results = new List<string>();

            TrieNode start = FindNode(prefix);

            if (start == null)
            {
                return results;
            }

            CollectWords(start, prefix.ToLower(), results);

            return results;
        }

        // Search using a prefix and return the stored values
        // (no duplicates), e.g. "sil" -> ["clue:C03"]
        public List<string> SearchValuesByPrefix(string prefix)
        {
            List<string> results = new List<string>();

            TrieNode start = FindNode(prefix);

            if (start == null)
            {
                return results;
            }

            CollectValues(start, results);

            return results;
        }

        // Walk down the tree following the prefix letters
        private TrieNode FindNode(string prefix)
        {
            if (prefix == null)
            {
                return null;
            }

            prefix = prefix.ToLower();

            TrieNode current = root;

            for (int i = 0; i < prefix.Length; i++)
            {
                char character = prefix[i];

                if (!current.Children.ContainsKey(character))
                {
                    return null;
                }

                current = current.Children[character];
            }

            return current;
        }

        // Collect all words starting from a prefix
        private void CollectWords(
            TrieNode node,
            string currentWord,
            List<string> results)
        {
            if (node.IsEndOfWord)
            {
                results.Add(currentWord);
            }

            foreach (KeyValuePair<char, TrieNode> item
                in node.Children)
            {
                CollectWords(
                    item.Value,
                    currentWord + item.Key,
                    results);
            }
        }

        private void CollectValues(
            TrieNode node,
            List<string> results)
        {
            foreach (string value in node.Values)
            {
                if (!results.Contains(value))
                {
                    results.Add(value);
                }
            }

            foreach (KeyValuePair<char, TrieNode> item
                in node.Children)
            {
                CollectValues(item.Value, results);
            }
        }
    }
}
