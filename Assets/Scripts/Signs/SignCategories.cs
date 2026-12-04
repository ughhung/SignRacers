using System.Collections.Generic;
using UnityEngine;

namespace SignRacers.Signs
{
    /// <summary>
    /// Which group each sign belongs to (Animals, Food, ...), read from Assets/Resources/SignCategories.txt
    /// (lines like "dad,People"). A word that is not listed is "Other".
    /// The "#chips:" line of the same file lists the filter chips to show, in order (for example "#chips: Animals,Food,People").
    /// </summary>
    public static class SignCategories
    {
        public const string Other = "Other";
        private const string ChipsTag = "#chips:";
        private static Dictionary<string, string> map;
        private static readonly List<string> chips = new List<string>();

        public static string Of(string word)
        {
            if (map == null) Load();
            return map.TryGetValue(word.Trim().ToLowerInvariant(), out var category) ? category : Other;
        }

        /// <summary>The chip names from the "#chips:" line, in order. Empty when the file or the line is missing.</summary>
        public static IReadOnlyList<string> Chips
        {
            get
            {
                if (map == null) Load();
                return chips;
            }
        }

        private static void Load()
        {
            map = new Dictionary<string, string>();
            chips.Clear();
            var file = Resources.Load<TextAsset>("SignCategories");
            if (file == null) return;
            foreach (string raw in file.text.Split('\n'))
            {
                string line = raw.Trim();
                if (line.StartsWith(ChipsTag))
                {
                    foreach (string name in line.Substring(ChipsTag.Length).Split(','))
                        if (name.Trim().Length > 0) chips.Add(name.Trim());
                    continue;
                }
                if (line.Length == 0 || line.StartsWith("#")) continue;
                int comma = line.IndexOf(',');
                if (comma <= 0) continue;
                map[line.Substring(0, comma).Trim().ToLowerInvariant()] = line.Substring(comma + 1).Trim();
            }
        }
    }
}
