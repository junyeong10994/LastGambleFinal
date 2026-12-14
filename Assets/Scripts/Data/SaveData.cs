using System.Collections.Generic;
using LastGamble.Core;
using UnityEngine;

namespace LastGamble.Data
{
    public static class SaveData
    {
        private const string DefeatedPrefix = "LastGamble.Defeated.";
        private const string EndingKey = "LastGamble.EndingSeen";

        private static readonly HashSet<string> s_memory = new HashSet<string>();

        public static bool Enabled { get; set; } = true;

        public static bool IsDefeated(OpponentId opponent)
        {
            return Get(DefeatedPrefix + opponent);
        }

        public static void MarkDefeated(OpponentId opponent)
        {
            Set(DefeatedPrefix + opponent);
        }

        public static bool EndingSeen => Get(EndingKey);

        public static void MarkEndingSeen()
        {
            Set(EndingKey);
        }

        public static List<OpponentId> GetDefeated()
        {
            var defeated = new List<OpponentId>();
            foreach (OpponentId opponent in new[] { OpponentId.Player2, OpponentId.Player3, OpponentId.Player4, OpponentId.Reaper })
            {
                if (IsDefeated(opponent))
                {
                    defeated.Add(opponent);
                }
            }

            return defeated;
        }

        public static void ResetAll()
        {
            s_memory.Clear();
            if (!Enabled)
            {
                return;
            }

            foreach (OpponentId opponent in new[] { OpponentId.Player2, OpponentId.Player3, OpponentId.Player4, OpponentId.Reaper })
            {
                PlayerPrefs.DeleteKey(DefeatedPrefix + opponent);
            }

            PlayerPrefs.DeleteKey(EndingKey);
            PlayerPrefs.Save();
        }

        private static bool Get(string key)
        {
            return Enabled ? PlayerPrefs.GetInt(key, 0) == 1 : s_memory.Contains(key);
        }

        private static void Set(string key)
        {
            if (!Enabled)
            {
                s_memory.Add(key);
                return;
            }

            PlayerPrefs.SetInt(key, 1);
            PlayerPrefs.Save();
        }
    }
}
