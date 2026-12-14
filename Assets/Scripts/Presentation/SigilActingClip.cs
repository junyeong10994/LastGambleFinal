using UnityEngine;
using LastGamble.Core;
using UnityEngine.Playables;
using UnityEngine.Animations;
using LastGamble.Game;

namespace LastGamble.Presentation
{
    // The generic Animator is rooted below the imported model, at the FBX armature.
    // Its paths include no facial blendshapes, props or gameplay transforms.
    internal sealed class SigilActingClip
    {
        private PlayableGraph _graph;
        private AnimationClipPlayable _take,_accent;
        private AnimationPlayableOutput _output;
        private Animator _rig;
        private SigilHousewifeMotion _body;
        private float _length;
        private Animator _outer;
        private bool _kept;
        internal static string TakeFolder(string name) => name switch
        {
            _ when LaunchOptions.CurrentStage && name.EndsWith("_SharedProp") => "Acting1752/",
            "Player_CigaretteSet" => "Acting175/",
            "Housewife_CigaretteSet" => "Acting1749/",
            _ when name.StartsWith("Player_") || name.StartsWith("Gangster_") ||
                   name.StartsWith("Businessman_") || name=="Reaper_SharedProp" => "Acting1749/",
            _ => "Acting1747/"
        };
        internal bool Active => _graph.IsValid();
        internal string Playing {get;private set;}
        internal void Begin(Transform model,SigilHousewifeMotion body,string action,OpponentId? role=null)
        {
            Stop();
            if (!LaunchOptions.CurrentStage || !model) return;
            string actor=role switch {
                OpponentId.Player3=>"Gangster", OpponentId.Player4=>"Businessman",
                OpponentId.Reaper=>"Reaper", _=>body ? "Housewife":"Player"
            };
            var root=model.Find(actor=="Player" ? "ProtagonistArmsRig" : actor+"Rig");
            if (!root) return;
            string name=actor+"_"+action;
            var clip=Resources.Load<AnimationClip>(TakeFolder(name)+name);
            if (!clip || clip.empty) return;
            _rig=root.GetComponent<Animator>();
            if (_rig && (_rig.runtimeAnimatorController || _rig.avatar)) return;
            if(!_rig) _rig=root.gameObject.AddComponent<Animator>();
            _rig.applyRootMotion=false;
            _rig.cullingMode=AnimatorCullingMode.AlwaysAnimate;
            _rig.keepAnimatorStateOnDisable=true;
            _rig.enabled=true;
            _body=body;
            if(body)body.OwnTake(true);
            else if(role==OpponentId.Reaper && model.TryGetComponent(out _outer))
            {
                _kept=_outer.keepAnimatorStateOnDisable;
                _outer.keepAnimatorStateOnDisable=true;
                _outer.enabled=false;
            }
            _graph=PlayableGraph.Create(name);
            _graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            _take=AnimationClipPlayable.Create(_graph,clip);
            _take.SetApplyFootIK(false);
            _take.SetApplyPlayableIK(false);
            _take.SetSpeed(0);
            _length=clip.length;
            _output=AnimationPlayableOutput.Create(_graph,name,_rig);
            _output.SetSourcePlayable(_take);
            _accent=default;
            if(action=="SharedProp")
            {
                var reaction=Resources.Load<AnimationClip>("Acting1753/"+name);
                if(reaction)
                {
                    _accent=AnimationClipPlayable.Create(_graph,reaction);
                    _accent.SetApplyFootIK(false);
                    _accent.SetApplyPlayableIK(false);
                    _accent.SetSpeed(0);
                }
            }
            _graph.Play();
            Playing=name;
            Sample(0);
        }
        internal bool SampleAccent(float clock)
        {
            if(!Active || !_accent.IsValid())return false;
            _output.SetSourcePlayable(_accent);
            _accent.SetTime(clock);
            _graph.Evaluate(0);
            return true;
        }
        internal void Sample(float clock)
        {
            if(!Active)return;
            _output.SetSourcePlayable(_take);
            _take.SetTime(Mathf.Clamp(clock,0,_length));
            _graph.Evaluate(0);
        }
        internal void Stop()
        {
            if (!Active) return;
            if(_rig && _rig.isActiveAndEnabled) Sample(_length);
            _graph.Destroy();
            if(_rig) _rig.enabled=false;
            if(_body) _body.OwnTake(false);
            if (_outer)
            {
                _outer.enabled=true;
                _outer.keepAnimatorStateOnDisable=_kept;
                _outer=null;
            }
            _body=null;
            Playing=null;
        }
    }
}
