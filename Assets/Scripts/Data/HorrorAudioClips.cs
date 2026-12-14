using UnityEngine;

namespace LastGamble.Data
{
    public sealed class HorrorAudioClips : ScriptableObject
    {
        public const string ResourceName = "HorrorAudioV2";

        [Header("Music")]
        public AudioClip Title;
        public AudioClip Gambling;
        public AudioClip Reaper;
        public AudioClip Ending;

        [Header("Ambience and horror")]
        public AudioClip RoomAmbience;
        public AudioClip TensionLow;
        public AudioClip HeartbeatSlow;
        public AudioClip HeartbeatFast;
        public AudioClip Tinnitus;
        public AudioClip LampElectric;

        [Header("Cards and items")]
        public AudioClip CardShuffle;
        public AudioClip CardDeal;
        public AudioClip CardFlip;
        public AudioClip CandleOn;
        public AudioClip CandleOff;
        public AudioClip CigarettePack;
        public AudioClip LighterClick;
        public AudioClip BottleOpen;
        public AudioClip BottleDrink;

        [Header("Actions and transitions")]
        public AudioClip BetMetal;
        public AudioClip RevolverFire;
        public AudioClip RevolverFireReaper;
        public AudioClip RevolverDryFire;
        public AudioClip RevolverLoad;
        public AudioClip RevolverSpin;
        public AudioClip OpponentHit;
        public AudioClip ChairScrape;
        public AudioClip ReaperAppear;
        public AudioClip MatchWin;
        public AudioClip MatchLose;
        public AudioClip UiSelect;
    }
}
