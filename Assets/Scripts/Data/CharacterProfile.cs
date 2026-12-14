using System.Collections.Generic;
using LastGamble.Core;
using UnityEngine;

namespace LastGamble.Data
{
    public enum CharacterId
    {
        Protagonist = 0,
        Player2 = 1,
        Player3 = 2,
        Player4 = 3,
        Reaper = 4,
    }

    public enum ProfileUnlock
    {
        DefeatInMatch,

        AfterEnding,
    }

    [CreateAssetMenu(menuName = "Last Gamble/Character Profile", fileName = "Profile_")]
    public sealed class CharacterProfile : ScriptableObject
    {
        [SerializeField] private CharacterId id;
        [SerializeField] private string displayName;
        [SerializeField] private int age;
        [SerializeField] private string job;
        [SerializeField, TextArea(4, 12)] private string story;
        [SerializeField] private ProfileUnlock unlock;

        public CharacterId Id => id;

        public string DisplayName => displayName;

        public string Story => story;

        public ProfileUnlock Unlock => unlock;

        public string Title => age > 0 ? displayName + " (" + age + "세, " + job + ")" : displayName;

        public static CharacterId FromOpponent(OpponentId opponent)
        {
            switch (opponent)
            {
                case OpponentId.Player2:
                    return CharacterId.Player2;
                case OpponentId.Player3:
                    return CharacterId.Player3;
                case OpponentId.Player4:
                    return CharacterId.Player4;
                default:
                    return CharacterId.Reaper;
            }
        }

        public bool IsUnlocked(IReadOnlyList<OpponentId> defeated, bool endingSeen)
        {
            if (endingSeen)
            {
                return true;
            }

            if (unlock == ProfileUnlock.AfterEnding)
            {
                return false;
            }

            foreach (OpponentId opponent in defeated)
            {
                if (FromOpponent(opponent) == id)
                {
                    return true;
                }
            }

            return false;
        }

        public void Initialize(CharacterId newId, string newName, int newAge, string newJob, string newStory, ProfileUnlock newUnlock)
        {
            id = newId;
            displayName = newName;
            age = newAge;
            job = newJob;
            story = newStory;
            unlock = newUnlock;
        }
    }
}
