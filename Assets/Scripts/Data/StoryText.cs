using System;
using System.Collections.Generic;
using UnityEngine;

namespace LastGamble.Data
{
    public sealed class StoryText
    {
        private readonly Dictionary<string, List<string>> _entries = new Dictionary<string, List<string>>(StringComparer.Ordinal);

        public static StoryText Parse(string content)
        {
            var story = new StoryText();
            if (string.IsNullOrEmpty(content))
            {
                return story;
            }

            foreach (string rawLine in content.Split('\n'))
            {
                string line = rawLine.Trim();
                if (line.Length == 0 || line.StartsWith("#", StringComparison.Ordinal))
                {
                    continue;
                }

                int equals = line.IndexOf('=');
                if (equals <= 0)
                {
                    continue;
                }

                string key = line.Substring(0, equals).Trim();
                if (!story._entries.TryGetValue(key, out List<string> values))
                {
                    values = new List<string>();
                    story._entries[key] = values;
                }

                foreach (string part in line.Substring(equals + 1).Split('|'))
                {
                    string value = part.Trim().Replace("\\n", "\n");
                    if (value.Length > 0)
                    {
                        values.Add(value);
                    }
                }
            }

            return story;
        }

        public static StoryText From(TextAsset asset)
        {
            return Parse(asset != null ? asset.text : null);
        }

        public bool Has(string key)
        {
            return _entries.ContainsKey(key);
        }

        public IReadOnlyList<string> GetAll(string key)
        {
            return _entries.TryGetValue(key, out List<string> values) ? values : (IReadOnlyList<string>)Array.Empty<string>();
        }

        public string GetRandom(string key, string fallback)
        {
            if (_entries.TryGetValue(key, out List<string> values) && values.Count > 0)
            {
                return values[UnityEngine.Random.Range(0, values.Count)];
            }

            return fallback;
        }

        public string Get(string key, string fallback)
        {
            if (_entries.TryGetValue(key, out List<string> values) && values.Count > 0)
            {
                return values[0];
            }

            return fallback;
        }
    }
}
