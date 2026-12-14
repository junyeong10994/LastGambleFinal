using System;
using LastGamble.Core;
using UnityEngine;

namespace LastGamble.Presentation
{
    public sealed partial class AudioDirector
    {
        private SigilAudio _sigil;
        private TableView _sigilTable;
        private FateStage _vitals;
        private AudioClip _in194,_out194;
        internal void BeginStation(FateStage stage){_vitals=stage;_sigil?.ClearStation();}
        internal void ClearStation(){_vitals=null;_sigil?.ClearStation();}
        internal void Dust(bool form)
        {
            if(_sigil==null)return;
            if(!_in194)_in194=Resources.Load<AudioClip>("Polish194/DriftIn");
            if(!_out194)_out194=Resources.Load<AudioClip>("Polish194/DriftOut");
            _sigil.Mark(form?_in194:_out194,form?.19f:.155f);
        }
        internal event Action<SigilAudioNote> SigilAudioPlayed;

        internal void BeginSigilAudio(TableView table)
        {
            if (_sigil != null || Array.IndexOf(Environment.GetCommandLineArgs(),"-legacy-sigil-audio") >= 0
                || Resources.Load<AudioClip>(SigilAudio.Bank + "Clips/Room") == null) return;
            foreach (var loop in new[] {_music,_room,_tension,_slowHeart,_fastHeart,_tinnitusLoop,_lamp})
                loop.Tick(false,0f,1f);
            _ecg.Stop();
            _sfx.Stop();
            _weapon.Stop();
            _voice.Stop();
            ResetMuffle();
            _sigilTable = table;
            _sigil = new SigilAudio(transform,masterVolume,note => SigilAudioPlayed?.Invoke(note));
        }

        internal bool PlaySigil(SigilCue cue,float pan = 0f) => _sigil?.Play(cue,pan) == true;
        internal void SigilReaction(Seat target,bool live,bool defeat = false) => _sigil?.Reaction(target,live,defeat);
        internal void SigilOmen(bool active) => _sigil?.SetOmen(active);
        internal void SigilExit(string phase) => _sigil?.Exit(phase);
        internal void SetSigilOpponent(OpponentId opponent) => _sigil?.SetOpponent(opponent);

        private bool _fallbackPaused;
        private bool UpdateSigilAudio()
        {
            bool paused=_sigil!=null && Time.timeScale<=0;
            if(paused!=_fallbackPaused){
                _fallbackPaused=paused;
                if(paused){_sfx.Pause(); _voice.Pause(); _weapon.Pause();}
                else{_sfx.UnPause(); _voice.UnPause(); _weapon.UnPause();}
            }
            if (_sigil == null) return false;
            if(_vitals && _vitals.Powered)
                _sigil.Tick(_vitals.SoundLevel(Seat.Player),_vitals.SoundLevel(Seat.Opponent),true);
            else if(LastGamble.Game.LaunchOptions.CurrentStage)
                _sigil.Tick(4,4,true);
            else if (_sigilTable != null)
                _sigil.Tick(_sigilTable.GetLitCandleCount(Seat.Player),_sigilTable.GetLitCandleCount(Seat.Opponent));
            return true;
        }
    }
}
