using System;
using System.Collections;
using UnityEngine;

namespace LastGamble.Presentation
{
    internal sealed partial class SigilPropInteraction
    {
        [Serializable] private sealed class SurfaceTrack
        {
            public float[] data=null;
            public Pose At(float frame)
            {
                int i=Mathf.Clamp((int)frame,0,83);
                Pose Read(int j)
                {
                    int k=7*j;
                    return new Pose(new Vector3(data[k],data[k+1],data[k+2]),
                        new Quaternion(data[k+3],data[k+4],data[k+5],data[k+6]).normalized);
                }
                var a=Read(i);var b=Read(i+1);
                return new Pose(Vector3.Lerp(a.position,b.position,frame-i),
                    Quaternion.Slerp(a.rotation,b.rotation,frame-i));
            }
        }
        private SurfaceTrack _track;
        private Transform _surfaceNode;
        private Pose _tableSurface;
        private bool _ending,_ashActive;
        private Action<SigilSilverProp.Phase> _onReload;
        internal bool AshReady=>_track!=null;
        internal void ConfigureReturn(bool ending,Action<SigilSilverProp.Phase> onReload)
        {
            _ending=ending;
            _onReload=onReload;
        }
        private void LoadSurfaceTrack()
        {
            _track=null; _ending=false; _onReload=null;
            if (!LastGamble.Game.LaunchOptions.CurrentStage || !_visual || !_visual.UsesApprovedModel) return;
            string name=_player ? _player.CurrentTake : _opponent.CurrentTake;
            if(string.IsNullOrEmpty(name)) return;
            var data=Resources.Load<TextAsset>("Acting1751/"+name+".motion");
            if(!data)return;
            var take=JsonUtility.FromJson<SurfaceTrack>(data.text);
            var skin=_visual.Surface.GetComponentInChildren<MeshRenderer>(true);
            if(take?.data?.Length!=85*7 || !skin) return;
            _surfaceNode=skin.transform;
            _track=take;
        }
        private void CaptureTablePose()
        {
            _tableSurface=new Pose(_surfaceNode.position,_surfaceNode.rotation);
        }
        // Correct only the visible child for the lift. Leave result events on the original root.
        private void FollowSurfaceTrack()
        {
            float frame=30*AnimationClock;
            var key=_track.At(frame);
            var origin=_track.At(_player ? 14 : 18);
            var q=key.rotation*Quaternion.Inverse(origin.rotation);
            var goal=key.position+q*(_tableSurface.position-origin.position);
            var delta=q*_tableSurface.rotation*Quaternion.Inverse(_surfaceNode.rotation);
            float weight=Mathf.SmoothStep(0,1,Mathf.InverseLerp(_player ? 15:23,_player ? 17:25,frame))
                *(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(33,37,frame)));
            _prop.SetPositionAndRotation(Vector3.Lerp(_prop.position,goal+delta*(_prop.position-_surfaceNode.position),weight),
                Quaternion.Slerp(_prop.rotation,delta*_prop.rotation,weight));
        }

        private IEnumerator AshReturn()
        {
            ClearDetail();
            _ashActive=true;
            Raised=false;
            Current=Beat.SetDown;
            Transform model=_visual.Surface;
            var fx=SigilAshEffect.For(_visual);
            Vector3 start=transform.position, entry=_track.At(55).position;
            void LowerTo(float frame)
            {
                TakeTime=frame/30;
                transform.position=start+_track.At(frame).position-entry;
            }
            try
            {
                yield return Travel(.09f,t=>LowerTo(55+t*2));
                _onReload?.Invoke(SigilSilverProp.Phase.Disappear);
                _visual.SetAshState(SigilSilverProp.Phase.Disappear,0);
                // Sample the moving surface before detaching each cohort of ash.
                yield return fx.Play(model,SigilAshEffect.Profile.SharedProp,false,.84f,t=>
                {
                    _visual.SetAshState(SigilSilverProp.Phase.Disappear,t);
                    LowerTo(57+13*t);
                },hideAtEnd:true);
                model.gameObject.SetActive(false);
                _visual.SetAshState(SigilSilverProp.Phase.Empty,1);
                _onReload?.Invoke(SigilSilverProp.Phase.Empty);
                Current=Beat.Withdraw;
                _prop.SetLocalPositionAndRotation(_propPosition,_propRotation);
                _view.SnapToRest();
                _audio?.PlaySigil(SigilCue.Lower,_opponent==null ? -.10f:.14f);
                yield return Travel(.52f,t=>
                {
                    TakeTime=(70+14*t)/30;
                    Weight=1-Ease(t);
                    Closing=1-Ease(Mathf.Min(1,t*2));
                });
                if(!_ending)
                {
                    _visual.SetAshState(SigilSilverProp.Phase.Appear,1);
                    _onReload?.Invoke(SigilSilverProp.Phase.Appear);
                    model.gameObject.SetActive(true);
                    yield return fx.Play(model,SigilAshEffect.Profile.SharedProp,true,.96f,
                        t=>_visual.SetAshState(SigilSilverProp.Phase.Appear,1-t));
                    _visual.ResetPresentation();
                }
                else _visual.SetAshState(SigilSilverProp.Phase.Idle,0);
                _ashActive=false;
            }
            finally { End(); }
        }
    }
}
