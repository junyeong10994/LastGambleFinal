using System;
using UnityEngine;

namespace LastGamble.Data
{
    public static class SoundSettings
    {
        private const string MasterKey = "LastGamble.Volume.Master";
        private const string MusicKey = "LastGamble.Volume.Music";
        private const string SfxKey = "LastGamble.Volume.Sfx";

        private static bool s_loaded;
        private static float s_master = 1f;
        private static float s_music = 1f;
        private static float s_sfx = 1f;

        public static event Action Changed;

        public static float Master
        {
            get
            {
                Load();
                return s_master;
            }

            set => Set(ref s_master, MasterKey, value);
        }

        public static float Music
        {
            get
            {
                Load();
                return s_music;
            }

            set => Set(ref s_music, MusicKey, value);
        }

        public static float Sfx
        {
            get
            {
                Load();
                return s_sfx;
            }

            set => Set(ref s_sfx, SfxKey, value);
        }

        public static float MusicGain => Master * Music;

        public static float SfxGain => Master * Sfx;

        private static void Load()
        {
            if (s_loaded)
            {
                return;
            }

            s_loaded = true;
            s_master = PlayerPrefs.GetFloat(MasterKey, 1f);
            s_music = PlayerPrefs.GetFloat(MusicKey, 1f);
            s_sfx = PlayerPrefs.GetFloat(SfxKey, 1f);
        }

        private static void Set(ref float field, string key, float value)
        {
            Load();
            value = Mathf.Clamp01(value);
            if (Mathf.Approximately(field, value))
            {
                return;
            }

            field = value;
            PlayerPrefs.SetFloat(key, value);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }
    }
}
