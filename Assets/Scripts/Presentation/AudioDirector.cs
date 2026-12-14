using System.Collections;
using LastGamble.Core;
using LastGamble.Data;
using LastGamble.Game;
using UnityEngine;

namespace LastGamble.Presentation
{
    public sealed partial class AudioDirector : MonoBehaviour
    {
        private enum Stage { Title, Gambling, ReaperEntrance, Reaper, Ending, Silent }

        [SerializeField, Range(0f, 1f)] private float masterVolume = 0.85f;
        [SerializeField] private bool ecgEnabled = true;
        [SerializeField, Range(0f, 1f)] private float droneVolume = 0.22f;

        private HorrorAudioClips _clips;
        private Stage _stage;
        private FadingLoop _music, _room, _tension, _slowHeart, _fastHeart, _tinnitusLoop, _lamp;
        private bool _hospitalPaused;
        private AudioSource _ecg, _sfx, _weapon, _voice, _preview;
        private AudioClip _card, _flip, _candle, _extinguish, _relight, _ecgBeep, _fallbackHeart;
        private AudioClip _lighter, _cigarette, _stimulant, _drag, _gunshot, _dryFire, _hammer, _spin;
        private AudioClip _clink, _load, _fallbackTinnitus;
        private AudioClip[] _voices;
        private AudioLowPassFilter _muffle;
        private Coroutine _muffleRoutine;
        private float _silence = 1f;
        private int _playerCandles = 4;
        private float _nextEcg, _nextHeart, _nextClink, _nextLoad;
        private bool _reaperRevealed;
        private float _weaponGain;
        private OpponentId _opponent;

        private float MusicGain => masterVolume * SoundSettings.MusicGain;
        private float SfxGain => masterVolume * SoundSettings.SfxGain;

        private void Awake()
        {
            if (LaunchOptions.Mute)
            {
                AudioListener.volume = 0f;
            }

            _clips = Resources.Load<HorrorAudioClips>(HorrorAudioClips.ResourceName);
            _stage = ecgEnabled ? Stage.Gambling : Stage.Title;
            _music = CreateLoop("Music", null);
            _room = CreateLoop("Room", _clips?.RoomAmbience ?? ProceduralAudio.Drone(7));
            _tension = CreateLoop("Tension", _clips?.TensionLow);
            _slowHeart = CreateLoop("HeartbeatSlow", _clips?.HeartbeatSlow);
            _fastHeart = CreateLoop("HeartbeatFast", _clips?.HeartbeatFast);
            _tinnitusLoop = CreateLoop("Tinnitus", _clips?.Tinnitus);
            _lamp = CreateLoop("LampElectric", _clips?.LampElectric);
            _ecg = CreateSource("Ecg");
            _sfx = CreateSource("Sfx");
            _preview = CreateSource("MenuPreview");
            _weapon = CreateSource("Weapon");
            _voice = CreateSource("Voice");

            _card = _clips?.CardDeal ?? ProceduralAudio.NoiseBurst("Card", 11, 0.08f, 60f, 0.55f, 0.35f);
            _flip = _clips?.CardFlip ?? ProceduralAudio.NoiseBurst("Flip", 12, 0.12f, 35f, 0.35f, 0.4f);
            _candle = ProceduralAudio.Thump("Candle", 420f, 260f, 0.12f, 0.25f);
            _extinguish = _clips?.CandleOff ?? ProceduralAudio.NoiseBurst("Extinguish", 13, 0.45f, 7f, 0.12f, 0.45f);
            _relight = _clips?.CandleOn ?? ProceduralAudio.NoiseBurst("Relight", 14, 0.3f, 9f, 0.25f, 0.3f);
            _ecgBeep = ProceduralAudio.Tone("EcgBeep", 980f, 0.14f, 0.008f, 0.04f, 0.5f);
            if (_clips == null)
            {
                _fallbackHeart = ProceduralAudio.Heartbeat();
                _fallbackTinnitus = ProceduralAudio.Tinnitus();
            }

            _lighter = _clips?.LighterClick ?? ProceduralAudio.NoiseBurst("Lighter", 15, 0.18f, 25f, 0.7f, 0.45f);
            _cigarette = _clips?.CigarettePack ?? ProceduralAudio.NoiseBurst("Cigarette", 16, 0.9f, 3f, 0.08f, 0.35f);
            _stimulant = _clips == null ? ProceduralAudio.Stimulant() : null;
            _drag = _clips?.ChairScrape ?? ProceduralAudio.Drag(17);
            _gunshot = _clips?.RevolverFire ?? ProceduralAudio.Gunshot(41);
            _dryFire = _clips?.RevolverDryFire ?? ProceduralAudio.DryFire();
            _hammer = ProceduralAudio.Hammer();
            _spin = _clips?.RevolverSpin ?? ProceduralAudio.CylinderSpin(42);
            _clink = _clips?.BetMetal ?? ProceduralAudio.Clink("BulletClink", 2900f, 0.25f, 0.35f);
            _load = _clips?.RevolverLoad ?? ProceduralAudio.Clink("BulletLoad", 1700f, 0.18f, 0.5f);
            _voices = new[] { ProceduralAudio.DealerVoice(1), ProceduralAudio.DealerVoice(2), ProceduralAudio.DealerVoice(3) };

            AudioListener listener = FindFirstObjectByType<AudioListener>();
            if (listener != null)
            {
                _muffle = listener.GetComponent<AudioLowPassFilter>();
                if (_muffle == null)
                {
                    _muffle = listener.gameObject.AddComponent<AudioLowPassFilter>();
                }

                ResetMuffle();
            }

            _nextEcg = Time.time + 1.5f;
            ApplyVolumes();
        }

        private void OnEnable()
        {
            SoundSettings.Changed += ApplyVolumes;
        }

        private void OnDisable()
        {
            SoundSettings.Changed -= ApplyVolumes;
            _sigil?.Stop();
            ResetMuffle();
        }

        private void ApplyVolumes()
        {
            if (_sfx == null)
            {
                return;
            }

            _preview.volume = _sfx.volume = SfxGain;
            _voice.volume = SfxGain;
            _weapon.volume = _weaponGain * SfxGain;
        }

        public void PrepareMatch(OpponentId opponent, int startingCandles)
        {
            _sigil?.Reset(opponent);
            if(_sigil!=null){_sfx.Stop();_voice.Stop();_weapon.Stop();}
            _opponent = opponent;
            if (_stage != Stage.ReaperEntrance)
            {
                _stage = opponent == OpponentId.Reaper ? Stage.Reaper : Stage.Gambling;
            }

            if (_playerCandles == 0)
            {
                _nextEcg = Time.time + 1.5f;
                ResetMuffle();
            }

            SetPlayerCandles(startingCandles);
        }

        public void SetPlayerCandles(int count)
        {
            int next = Mathf.Max(0, count);
            if (_playerCandles != next && LaunchOptions.AutoPlay)
            {
                Debug.Log("[Audio] Candles " + next);
            }

            _playerCandles = next;
        }

        public void EnterHospital()
        {
            _sigil?.Stop();
            _sigil = null;
            _sigilTable = null;
            _stage = Stage.Ending;
            _nextEcg = Time.time + 0.5f;
        }

        public void FadeOut()
        {
            _stage = Stage.Silent;
        }

        public void StopAll()
        {
            _sigil?.Stop();
            FadeOut();
            _ecg.Stop();
            _preview.Stop();
            _sfx.Stop();
            _voice.Stop();
            _weapon.Stop();
            ResetMuffle();
        }


        public void PlayPreview()
        {
            if(!_candle)return;
            _preview.Stop();
            _preview.PlayOneShot(_candle,.34f);
        }
        public void PlayShuffle()
        {
            if (!PlaySigil(SigilCue.Shuffle)) PlaySfx(_clips?.CardShuffle,0.30f);
        }
        public void PlayCard() => PlaySfx(_card, 0.40f);
        public void PlayFlip() => PlaySfx(_flip, 0.38f);
        public void PlayCandle() => PlaySfx(_candle, 0.33f);
        public void PlayExtinguish()
        {
            if (!PlaySigil(SigilCue.CandleOff)) PlaySfx(_extinguish,0.40f);
        }

        public void PlayRelight()
        {
            if (!PlaySigil(SigilCue.CandleOn)) PlaySfx(_relight,0.36f);
        }

        public void PlayItem(ItemType item)
        {
            switch (item)
            {
                case ItemType.Lighter:
                    PlaySfx(_lighter, 0.45f);
                    break;
                case ItemType.Cigarette:
                    PlaySfx(_cigarette, 0.44f);
                    break;
                case ItemType.Stimulant:
                    PlaySfx(_clips?.BottleOpen ?? _stimulant, 0.43f);
                    if (_clips?.BottleDrink != null)
                    {
                        StartCoroutine(PlayDrink());
                    }

                    break;
            }
        }

        private IEnumerator PlayDrink()
        {
            yield return new WaitForSeconds(0.28f);
            PlaySfx(_clips.BottleDrink, 0.48f);
        }


        public void PlayBulletClink()
        {
            if (Time.time >= _nextClink)
            {
                PlaySfx(_clink, 0.31f);
                _nextClink = Time.time + 0.28f;
            }
        }

        public void PlayBulletLoad()
        {
            if (Time.time >= _nextLoad)
            {
                if (!PlaySigil(SigilCue.Load)) PlaySfx(_load,0.37f);
                _nextLoad = Time.time + 0.20f;
            }
        }

        public void PlayCylinderSpin()
        {
            if (!PlaySigil(SigilCue.Spin)) PlaySfx(_spin,0.42f);
        }

        public void PlayHammer()
        {
            if (!PlaySigil(SigilCue.Hammer)) PlaySfx(_hammer,0.32f);
        }

        public void PlayDryFire()
        {
            if (!PlaySigil(SigilCue.BlankShot)) PlayWeapon(_dryFire,0.60f);
        }

        public void PlayGunshot()
        {
            if (!PlaySigil(SigilCue.LiveShot))
                PlayWeapon(_opponent == OpponentId.Reaper ? _clips?.RevolverFireReaper ?? _gunshot : _gunshot,0.62f);
        }

        public void PlayOpponentHit()
        {
            if (_sigil == null) PlaySfx(_clips?.OpponentHit,0.24f);
        }
        public void PlayMatchWin() => PlaySfx(_clips?.MatchWin, 0.27f);
        public void PlayMatchLose() => PlaySfx(_clips?.MatchLose, 0.34f);
        public void PlayMenuSelect()
        {
            if (PlaySigil(SigilCue.CardPick))return;
            if(_clips!=null && _clips.UiSelect)_preview.PlayOneShot(_clips.UiSelect,.36f);
        }

        internal void FinishSigilAudio(bool won)
        {
            if (_sigil != null) _sigil.EndMatch();
            else if (won) PlayMatchWin();
            else PlayMatchLose();
        }
        private void PlayWeapon(AudioClip clip, float volume)
        {
            _weaponGain = volume;
            _weapon.volume = volume * SfxGain;
            _weapon.clip = clip;
            _weapon.Play();
            TraceCue(clip);
        }

        public void PlayDealerVoice()
        {
            _voice.pitch = Random.Range(0.85f, 1.05f);
            _voice.PlayOneShot(_voices[Random.Range(0, _voices.Length)], _clips == null ? 0.80f : 0.64f);
        }

        public void Muffle(float duration)
        {
            if (_sigil != null) return;
            if (_fallbackTinnitus != null)
            {
                _voice.PlayOneShot(_fallbackTinnitus, 0.5f);
            }

            if (_muffle != null)
            {
                ResetMuffle();
                _muffleRoutine = StartCoroutine(MuffleRoutine(duration));
            }
        }

        private IEnumerator MuffleRoutine(float duration)
        {
            _muffle.enabled = true;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float k = Mathf.Clamp01(elapsed / duration);
                _muffle.cutoffFrequency = Mathf.Lerp(300f, 22000f, k * k * k);
                yield return null;
            }

            _muffleRoutine = null;
            ResetMuffle();
        }

        private void ResetMuffle()
        {
            if (_muffleRoutine != null)
            {
                StopCoroutine(_muffleRoutine);
                _muffleRoutine = null;
            }

            if (_muffle != null)
            {
                _muffle.cutoffFrequency = 22000f;
                _muffle.enabled = false;
            }
        }

        public IEnumerator Silence(float hold, float fade)
        {
            yield return FadeSilence(0f, 0.25f);
            yield return new WaitForSeconds(hold);
            yield return FadeSilence(1f, fade);
        }

        private IEnumerator FadeSilence(float target, float duration)
        {
            float from = _silence;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                _silence = Mathf.Lerp(from, target, Mathf.Clamp01(elapsed / duration));
                yield return null;
            }

            _silence = target;
        }

        private readonly AudioSource[] roomVoices=new AudioSource[2];
        private readonly float[] roomLevels=new float[2];
        private bool roomPaused;

        internal void RoomCue(string resource,float level,bool detail=false)
        {
            int i=detail?1:0;
            var source=roomVoices[i];
            if(!source)source=roomVoices[i]=CreateSource("Memory"+i);
            source.Stop();
            source.clip=Resources.Load<AudioClip>(resource);
            roomLevels[i]=level;
            source.volume=level*SfxGain;
            source.Play();
        }

        internal void EndRoom()
        {
            foreach(var source in roomVoices)if(source){source.Stop();source.clip=null;}
        }

        private void Update()
        {
            bool freeze=Time.timeScale<=0;
            for(int i=0;i<roomVoices.Length;i++){
                var source=roomVoices[i];
                if(!source || !source.clip)continue;
                source.volume=SfxGain*roomLevels[i];
                if(freeze!=roomPaused){if(freeze)source.Pause();else source.UnPause();}
            }
            roomPaused=freeze;
            if (UpdateSigilAudio()) return;
            // The hospital cue runs outside the table mix. Preserve its playback position.
            if (_stage == Stage.Ending && Time.timeScale == 0f)
            {
                if (!_hospitalPaused)
                {
                    _music.Source.Pause();
                    _ecg.Pause();
                    _hospitalPaused = true;
                }
                return;
            }
            if (_hospitalPaused)
            {
                _music.Source.UnPause();
                _ecg.UnPause();
                _hospitalPaused = false;
            }
            bool atTable = _stage == Stage.Gambling || _stage == Stage.Reaper;
            bool alive = atTable && _playerCandles > 0;
            UpdateMusic(alive);

            float fade = Time.deltaTime / 0.45f;
            float gain = MusicGain * _silence;
            bool fallbackTitle = _stage == Stage.Title && _clips == null;
            _room.Tick(alive || fallbackTitle, gain * (_clips == null ? droneVolume : 0.20f), fade);
            _tension.Tick(alive && _playerCandles == 3, gain * 0.22f, fade);
            _slowHeart.Tick(alive && _playerCandles == 2, gain * 0.38f, fade);
            _fastHeart.Tick(alive && _playerCandles == 1, gain * 0.43f, fade);
            _tinnitusLoop.Tick(alive && _playerCandles == 1, gain * 0.075f, fade);
            bool electricLamp = _stage == Stage.ReaperEntrance || (alive && _playerCandles == 1);
            _lamp.Tick(electricLamp, gain * 0.12f, fade);
            Pulse(alive);
        }

        private void UpdateMusic(bool alive)
        {
            AudioClip desired = _stage switch
            {
                Stage.Title => _clips?.Title,
                Stage.Gambling => alive ? _clips?.Gambling : null,
                Stage.Reaper => alive ? _clips?.Reaper : null,
                Stage.Ending => _clips?.Ending,
                _ => null
            };

            bool outgoing = _music.Source.clip != desired;
            float volume = _music.Source.clip == _clips?.Ending ? 0.32f : 0.40f;
            float fade = Time.deltaTime / (outgoing ? 0.65f : 1.15f);
            _music.Tick(!outgoing, MusicGain * _silence * volume, fade);
            if (outgoing && _music.Level == 0f)
            {
                _music.Source.clip = desired;
            }
        }

        private void Pulse(bool alive)
        {
            float now = Time.time;
            bool hospital = _stage == Stage.Ending;
            if (ecgEnabled && (alive || hospital) && now >= _nextEcg)
            {
                float danger = 1f - Mathf.Clamp01((_playerCandles - 1) / 3f);
                float gain = hospital ? 0.26f : Mathf.Lerp(0.045f, 0.13f, danger) * _silence;
                _ecg.PlayOneShot(_ecgBeep, MusicGain * gain);
                _nextEcg = now + (hospital ? 1f : Mathf.Lerp(2.2f, 0.6f, danger));
            }

            if (_fallbackHeart != null && alive && _playerCandles <= 2 && now >= _nextHeart)
            {
                _ecg.PlayOneShot(_fallbackHeart, MusicGain * 0.45f);
                _nextHeart = now + 60f / (_playerCandles == 2 ? 78f : 104f);
            }
        }

        internal void FateSound(AudioClip cue,float gain,float pan=0f)
        {
            if(_sigil!=null)_sigil.Mark(cue,gain,pan);
            else PlaySfx(cue,gain);
        }
        private void PlaySfx(AudioClip clip, float volume)
        {
            if (clip != null)
            {
                _sfx.PlayOneShot(clip, volume);
            }
        }

        private static void TraceCue(AudioClip clip)
        {
            if (clip != null && LaunchOptions.AutoPlay)
            {
                Debug.Log("[Audio] " + clip.name);
            }
        }

        private AudioSource CreateSource(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            return source;
        }

        private FadingLoop CreateLoop(string name, AudioClip clip)
        {
            AudioSource source = CreateSource(name);
            source.loop = true;
            source.volume = 0f;
            source.clip = clip;
            return new FadingLoop(source);
        }

        private sealed class FadingLoop
        {
            public AudioSource Source { get; }
            public float Level { get; private set; }
            private bool _started;

            public FadingLoop(AudioSource source)
            {
                Source = source;
            }

            public void Tick(bool audible, float gain, float fade)
            {
                if (Source.clip == null)
                {
                    return;
                }

                Level = Mathf.MoveTowards(Level, audible ? 1f : 0f, fade);
                Source.volume = Level * gain;
                if (audible && !_started)
                {
                    Source.Play();
                    TraceCue(Source.clip);
                    _started = true;
                }
                else if (!audible && Level == 0f && _started)
                {
                    Source.Stop();
                    _started = false;
                }
            }
        }
    }
}
