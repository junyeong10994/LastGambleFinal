using System;
using System.Collections.Generic;
using LastGamble.Core;
using LastGamble.Data;
using UnityEngine;
using UnityEngine.Audio;

namespace LastGamble.Presentation
{
    internal enum SigilCue
    {
        Shuffle, Deal, Felt, Discard, Flip, Trade, Showdown, CardPick,
        PickUp, Lower, Hammer, Spin, Load, LiveShot, BlankShot, Recoil, Impact, ReaperImpact,
        CandleOff, CandleOn, Recovery, Pack, Lighter, SmokeBreath, MatchDrawer, MatchStrike,
        GlassPick, BottleCap, Drink, GlassDown, Chain, Chair, ExitTail,
        PipeA, PipeB, DealerPresence, OmenEnter, OmenExit, LastCandle, MatchEnd, BossEntrance, FearBlank
    }

    internal readonly struct SigilAudioNote
    {
        public readonly string Action, Cue, Clip, Group;
        public readonly float Time, Gain, Pan;

        public SigilAudioNote(string action,string cue,string clip,string group,float gain,float pan)
        {
            Action = action;
            Cue = cue;
            Clip = clip;
            Group = group;
            Time = UnityEngine.Time.time;
            Gain = gain;
            Pan = pan;
        }
    }

    internal sealed class SigilAudio
    {
        internal const string Bank = "Phase12/";

        private readonly Dictionary<string,AudioClip> _clips = new();
        private readonly Func<string,AudioClip> _loadClip;
        private readonly System.Random _variation = new(121201);
        private readonly Action<SigilAudioNote> _note;
        private readonly float _master;
        private readonly AudioMixer _mixer;
        private float _lastAsh=-10,_lastPick=-10;
        private readonly AudioSource _instrument,_accent;
        private readonly AudioSource _foley, _ui, _weapon, _impact, _voice, _exit, _scare;
        private readonly Loop _room, _lamp, _omen, _boss, _heart, _pressure, _breathPlayer, _breathOpponent;
        private readonly AudioSource[] _sources;
        private readonly Loop[] _loops;
        private bool _active, _paused, _last, _deathMute, _omenActive;
        private float _duckUntil, _nextPipe, _duck = 1f, _lastDeal = -10f, _lastTouch = -10f;
        private OpponentId _opponent;

        public SigilAudio(Transform root,float master,Action<SigilAudioNote> note,Func<string,AudioClip> loadClip = null)
        {
            _master = master;
            _note = note;
            _loadClip = loadClip ?? (name => Resources.Load<AudioClip>(Bank + "Clips/" + name));
            _mixer = Resources.Load<AudioMixer>(Bank + "SigilMix");
            _foley = Source(root,"Foley","SFX");
            _ui = Source(root,"UI","UI");
            _weapon = Source(root,"Weapon","SFX");
            _impact = Source(root,"Impact","SFX");
            _voice = Source(root,"BreathReaction","Voice");
            _exit = Source(root,"Exit","SFX");
            _scare = Source(root,"EnvironmentCue","Ambience");
            _instrument=Source(root,"Monitor","SFX");
            _accent=Source(root,"Accent","SFX");
            _room = new Loop(Source(root,"Room","Ambience"),Clip("Room"));
            _lamp = new Loop(Source(root,"Lamp","Ambience",.16f),Clip("Lamp"));
            _omen = new Loop(Source(root,"Omen","Music"),Clip("OmenBed"));
            _boss = new Loop(Source(root,"Boss","Music"),Clip("BossBed"));
            _heart = new Loop(Source(root,"Heartbeat","SFX"),Clip("Heartbeat"));
            _pressure = new Loop(Source(root,"Pressure","Ambience"),Clip("Pressure"));
            _breathPlayer = new Loop(Source(root,"PlayerBreath","Voice"),Clip("PlayerBreath"));
            _breathOpponent = new Loop(Source(root,"OpponentBreath","Voice",.16f),null);
            _loops = new[] {_room,_lamp,_omen,_boss,_heart,_pressure,_breathPlayer,_breathOpponent};
            _sources = new[] {_instrument,_accent,_foley,_ui,_weapon,_impact,_voice,_exit,_scare,
                _room.Source,_lamp.Source,_omen.Source,_boss.Source,_heart.Source,_pressure.Source,_breathPlayer.Source,_breathOpponent.Source};
        }

        private float Effects => _master * SoundSettings.SfxGain;
        private float Beds => _master * SoundSettings.MusicGain;

        private AudioSource Source(Transform root,string name,string group,float pan = 0f)
        {
            var node = new GameObject("SigilAudio_" + name);
            node.transform.SetParent(root,false);
            var source = node.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.panStereo = pan;
            var groups = _mixer != null ? _mixer.FindMatchingGroups("Master/" + group) : null;
            if (groups != null && groups.Length > 0) source.outputAudioMixerGroup = groups[0];
            return source;
        }

        private AudioClip Clip(string name)
        {
            if (!_clips.TryGetValue(name,out var clip))
            {
                clip = name=="LiveShot" && LastGamble.Game.LaunchOptions.CurrentStage
                    ? Resources.Load<AudioClip>("Polish194/Vault") : _loadClip(name);
                _clips.Add(name,clip);
            }
            return clip;
        }

        public void Reset(OpponentId opponent)
        {
            Stop();
            _active = true;
            _opponent = opponent;
            _breathOpponent.Source.clip = opponent == OpponentId.Reaper ? null : Clip(Role(opponent) + "Breath");
            _lastPick=_lastAsh=_lastDeal = _lastTouch = -10f;
            _duck = 1f;
            _nextPipe = Time.time + 6f;
            if (opponent == OpponentId.Reaper) Play(SigilCue.BossEntrance);
        }

        public void Stop()
        {
            foreach (var source in _sources) source.Stop();
            foreach (var loop in _loops) loop.Reset();
            _active = _paused = _last = _deathMute = _omenActive = false;
            _duckUntil = 0f;
        }

        internal void ClearStation(){_instrument.Stop();_accent.Stop();}
        internal void Mark(AudioClip clip,float scale,float pan=0f)
        {
            if(!_active || Time.timeScale<=0 || !clip)return;
            bool telemetry=clip.name.StartsWith("Telemetry",StringComparison.Ordinal) || clip.name=="Relay";
            if(clip.name=="DriftIn" || clip.name=="DriftOut"){
                if(Time.time<_lastAsh+.68f)return;
                _lastAsh=Time.time;
            }
            var channel=telemetry?_instrument:_accent;
            if(telemetry){
                if(clip.name=="Telemetry3")channel.Stop();
                channel.panStereo=pan;
            }
            channel.volume=Effects;
            channel.PlayOneShot(clip,scale);
            Trace("play",clip.name,clip,channel,Effects*scale,0f);
        }
        public void SetOpponent(OpponentId opponent)
        {
            if (_opponent == opponent) return;
            _opponent = opponent;
            StopLoop(_breathOpponent);
            _breathOpponent.Source.clip = opponent == OpponentId.Reaper ? null : Clip(Role(opponent) + "Breath");
            if (opponent == OpponentId.Reaper) Play(SigilCue.BossEntrance);
        }

        public void SetOmen(bool omen)
        {
            if (!_active || _omenActive == omen) return;
            _omenActive = omen;
            Play(omen ? SigilCue.OmenEnter : SigilCue.OmenExit);
        }

        public void EndMatch()
        {
            _deathMute = true;
            Play(SigilCue.MatchEnd);
        }

        public void Exit(string phase)
        {
            switch (phase)
            {
                case "SigilDefeatSilenceCue":
                    _deathMute = true;
                    _duck = Mathf.Min(_duck,.34f);
                    break;
                case "SigilChainPullCue": Play(SigilCue.Chain,.15f); break;
                case "SigilChairScrapeCue": Play(SigilCue.Chair,.20f); break;
                case "SigilDefeatExitComplete":
                    _exit.Stop();
                    Trace("stop","Exit",null,_exit,0f,.20f);
                    Play(SigilCue.ExitTail,.14f);
                    break;
            }
        }

        public bool Play(SigilCue cue,float pan = 0f)
        {
            if (!_active || Time.timeScale <= 0f) return false;
            if(cue==SigilCue.CardPick){
                if(Time.unscaledTime<_lastPick+.075f)return true;
                _lastPick=Time.unscaledTime;
            }
            string name = cue.ToString();
            if (cue == SigilCue.Deal)
            {
                if (Time.time < _lastDeal + .064f) return true;
                _lastDeal = Time.time;
                if (_variation.Next(2) == 0) name = "DealAlt";
            }
            if (cue == SigilCue.Felt)
            {
                if (Time.time < _lastTouch + .056f) return true;
                _lastTouch = Time.time;
            }

            var (source,volume) = cue switch
            {
                SigilCue.CardPick => (_ui,.31f),
                SigilCue.Deal => (_foley,.39f),
                SigilCue.Felt => (_foley,.30f),
                SigilCue.Shuffle => (_foley,.50f),
                SigilCue.Discard or SigilCue.Flip or SigilCue.Trade or SigilCue.Showdown => (_foley,.49f),
                SigilCue.PickUp or SigilCue.Lower or SigilCue.Hammer or SigilCue.Spin or SigilCue.Load => (_foley,.48f),
                SigilCue.LiveShot => (_weapon,.83f),
                SigilCue.BlankShot => (_weapon,.60f),
                SigilCue.Recoil => (_weapon,.23f),
                SigilCue.Impact or SigilCue.ReaperImpact => (_impact,.37f),
                SigilCue.CandleOn or SigilCue.CandleOff => (_impact,.45f),
                SigilCue.Chain or SigilCue.Chair => (_exit,.58f),
                SigilCue.ExitTail => (_exit,.41f),
                SigilCue.PipeA or SigilCue.PipeB => (_scare,.20f),
                SigilCue.OmenEnter or SigilCue.OmenExit or SigilCue.DealerPresence or SigilCue.LastCandle
                    or SigilCue.MatchEnd or SigilCue.BossEntrance => (_scare,.51f),
                SigilCue.SmokeBreath or SigilCue.FearBlank => (_voice,.35f),
                _ => (_foley,.46f)
            };
            if (cue is SigilCue.LiveShot or SigilCue.BlankShot or SigilCue.DealerPresence)
                _duckUntil = Time.time + (cue == SigilCue.LiveShot ? .62f : .28f);
            return PlayClip(cue.ToString(),name,source,volume,pan);
        }

        public void Reaction(Seat target,bool live,bool defeat)
        {
            float pan = target == Seat.Player ? 0f : .16f;
            if (!live)
            {
                if (target == Seat.Player || _opponent != OpponentId.Reaper) Play(SigilCue.FearBlank,pan);
                return;
            }
            if (target == Seat.Opponent && _opponent == OpponentId.Reaper)
            {
                Play(SigilCue.ReaperImpact,pan);
                return;
            }
            Play(SigilCue.Impact,pan);
            string role = target == Seat.Player ? "Player" : Role(_opponent);
            _voice.Stop();
            string label = defeat ? "Defeat" : "Pain";
            int variant = _variation.Next(1,3);
            PlayClip(label,role + (defeat ? "Defeat" : "Pain" + variant),_voice,defeat ? .53f : .41f,pan);
            if (defeat)
            {
                _deathMute = true;
                _duckUntil = Time.time + .70f;
            }
        }

        private bool PlayClip(string cue,string name,AudioSource source,float volume,float pan)
        {
            var clip = Clip(name);
            if (clip == null)
            {
                Trace("missing",cue,null,source,0f,pan);
                return false;
            }
            float gain = (source == _scare ? Beds : Effects) * volume;
            source.panStereo = pan;
            source.volume=source==_scare?Beds:Effects;
            source.PlayOneShot(clip,volume);
            Trace("play",cue,clip,source,gain,pan);
            return true;
        }

        public void Tick(int player,int opponent,bool useMonitor=false)
        {
            if (!_active) return;
            bool paused = Time.timeScale <= 0f;
            if (paused != _paused)
            {
                foreach (var source in _sources)
                    if (paused) source.Pause(); else source.UnPause();
                _paused = paused;
                Trace(paused ? "pause" : "resume","All",null,null,0f,0f);
            }
            if (paused) return;

            _instrument.volume=_accent.volume=_foley.volume=_ui.volume=_weapon.volume=_impact.volume=_voice.volume=_exit.volume=Effects;
            _scare.volume=Beds;
            bool alive = player > 0 && opponent > 0 && !_deathMute;
            bool last = alive && (player == 1 || opponent == 1);
            if (last != _last)
            {
                _last = last;
                if (last && !useMonitor) Play(SigilCue.LastCandle);
                Trace("state",last ? (useMonitor?"LowHP":"LastCandle") : "Normal",null,null,0f,0f);
            }
            float target = !alive ? .24f : Time.time < _duckUntil ? .46f : 1f;
            _duck = Mathf.MoveTowards(_duck,target,Time.deltaTime * (target < _duck ? 9f : 1.8f));
            float bed = Beds * _duck;
            float effects = Effects * _duck;
            UpdateLoop(_room,bed * (last ? .21f : _omenActive ? .20f : .29f));
            UpdateLoop(_lamp,bed * (last ? .06f : .10f));
            UpdateLoop(_omen,_omenActive && alive ? bed * .32f : 0f);
            UpdateLoop(_boss,_opponent == OpponentId.Reaper && alive && !_omenActive ? bed*.31f : 0f);
            UpdateLoop(_heart,last && !useMonitor ? effects * (player == 1 ? .33f : .22f) : 0f);
            UpdateLoop(_pressure,last ? bed*.095f : 0f);
            UpdateLoop(_breathPlayer,alive ? effects * (player == 1 ? .23f : .075f) : 0f);
            UpdateLoop(_breathOpponent,alive ? effects * (opponent == 1 ? .20f : .064f) : 0f);
            if (alive && !_omenActive && Time.time >= _nextPipe)
            {
                bool left = _variation.Next(2) == 0;
                Play(left ? SigilCue.PipeA : SigilCue.PipeB,left ? -.43f : .41f);
                _nextPipe = Time.time + 9f + (float)_variation.NextDouble()*12f;
            }
        }

        private void UpdateLoop(Loop loop,float target)
        {
            var source = loop.Source;
            if (source.clip == null) return;
            source.volume = Mathf.MoveTowards(source.volume,target,Time.deltaTime*.77f);
            if (target > 0f && !loop.Running)
            {
                source.Play();
                loop.Running = true;
                Trace("loop",source.clip.name,source.clip,source,target,source.panStereo);
            }
            else if (source.volume == 0f && loop.Running && target == 0f)
                StopLoop(loop);
        }

        private void StopLoop(Loop loop)
        {
            if (loop.Running)
                Trace("stop",loop.Source.clip.name,loop.Source.clip,loop.Source,0f,loop.Source.panStereo);
            loop.Source.Stop();
            loop.Reset();
        }

        private void Trace(string action,string cue,AudioClip clip,AudioSource source,float gain,float pan) =>
            _note?.Invoke(new SigilAudioNote(action,cue,clip != null ? clip.name : string.Empty,
                source != null && source.outputAudioMixerGroup != null ? source.outputAudioMixerGroup.name : string.Empty,gain,pan));

        private static string Role(OpponentId opponent) => opponent switch
        {
            OpponentId.Player3 => "Gangster",
            OpponentId.Player4 => "Businessman",
            _ => "Housewife"
        };

        private sealed class Loop
        {
            public readonly AudioSource Source;
            public bool Running;

            public Loop(AudioSource source,AudioClip clip)
            {
                Source = source;
                Source.clip = clip;
                Source.loop = true;
                Reset();
            }

            public void Reset()
            {
                Running = false;
                Source.volume = 0f;
            }
        }
    }
}
