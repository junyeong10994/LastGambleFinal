using UnityEngine;

namespace LastGamble.Data
{
    internal static class SigilStory
    {
        private static StoryText s_script;
        internal static StoryText Script => s_script ??= StoryText.From(Resources.Load<TextAsset>("SigilScript"));

        internal static string Dealer(string cue, string fallback) => Script.Get("dealer_" + cue, fallback);
    }
}
