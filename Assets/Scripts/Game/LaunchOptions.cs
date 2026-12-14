using System;
using System.Globalization;
using LastGamble.Core;

namespace LastGamble.Game
{
    public static class LaunchOptions
    {
        private static bool s_parsed;
        private static bool s_autoPlay;
        private static bool s_mute;
        private static bool s_sound;
        private static int s_sigilHeight = 900;
        private static int? s_seed;
        private static float s_timeScale = 1f;

        public static bool AutoPlay
        {
            get
            {
                Parse();
                return s_autoPlay;
            }
        }

        internal static bool CurrentStage => true;

        public static int SigilHeight
        {
            get { Parse(); return s_sigilHeight; }
        }

        public static bool Mute
        {
            get
            {
                Parse();
                return s_mute || (s_autoPlay && !s_sound) || UnityEngine.Application.isBatchMode;
            }
        }

        public static int? Seed
        {
            get
            {
                Parse();
                return s_seed;
            }
        }

        public static float TimeScale
        {
            get
            {
                Parse();
                return s_timeScale;
            }
        }

        private static void Parse()
        {
            if (s_parsed)
            {
                return;
            }

            s_parsed = true;
            string[] args = Environment.GetCommandLineArgs();
            // Only a full, rules-preserving spectator campaign can set a replay
            // seed or playback rate. Never switch rules or skip an encounter.
            bool replay = Array.IndexOf(args, "-autoplay") >= 0;
            for (int i = 0; i < args.Length; i++)
            {
                string arg = args[i];
                if (arg != "-mute" && arg != "-sound" && arg != "-sigil-height" &&
                    !(replay && (arg == "-autoplay" || arg == "-timescale" || arg == "-seed")))
                    continue;
                if (args[i] == "-autoplay")
                {
                    s_autoPlay = true;
                }
                else if (args[i] == "-sigil-height" && i + 1 < args.Length
                    && int.TryParse(args[i + 1], out int height) && (height == 432 || height == 720 || height == 900 || height == 1080))
                {
                    s_sigilHeight = height;
                }
                else if (args[i] == "-mute")
                {
                    s_mute = true;
                }
                else if (args[i] == "-sound")
                {
                    s_sound = true;
                }
                else if (args[i] == "-seed" && i + 1 < args.Length &&
                         int.TryParse(args[i + 1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int seed))
                {
                    s_seed = seed;
                }
                else if (args[i] == "-timescale" && i + 1 < args.Length &&
                         float.TryParse(args[i + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out float value) && value > 0f)
                {
                    s_timeScale = value;
                }
            }
        }
    }
}
