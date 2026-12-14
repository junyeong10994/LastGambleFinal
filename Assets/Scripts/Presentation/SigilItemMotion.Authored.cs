using System;
using UnityEngine;
using LastGamble.Core;
namespace LastGamble.Presentation
{
    internal sealed partial class SigilItemMotion
    {
        // Only prop locators. The two actors have their own Animator tracks.
        [Serializable] private sealed class StageTrack
        {
            public int frames=0, cut=0;
            public float[] data=null;
            public Pose Read(int slot, float frame)
            {
                int index=Mathf.Clamp((int)frame,0,frames-1);
                int a=index*28+slot*7, b=Mathf.Min(index+1,frames-1)*28+slot*7;
                Vector3 P(int n)=>new Vector3(data[n],data[n+1],data[n+2]);
                Quaternion Q(int n)=>new Quaternion(data[n+3],data[n+4],data[n+5],data[n+6]);
                return new Pose(Vector3.Lerp(P(a),P(b),frame-index),Quaternion.Slerp(Q(a),Q(b),frame-index));
            }
        }
        private StageTrack _stage;
        private void LoadStage()
        {
            _stage=null;
            if (!_consuming) return;
            var take=Actor==Seat.Player?_player.CurrentTake:_opponent.CurrentTake;
            if (string.IsNullOrEmpty(take)) return;
            var src=Resources.Load<TextAsset>(SigilActingClip.TakeFolder(take)+take+".motion");
            if (src==null) return;
            var stage=JsonUtility.FromJson<StageTrack>(src.text);
            if (stage?.data==null || stage.frames*28!=stage.data.Length) return;
            _stage=stage;
            _endGesture=stage.cut/30f;
            Duration=(stage.frames-1)/30f;
        }
        private void PlaceAuthored()
        {
            if (_stage==null) return;
            var f=Elapsed*30f;
            // Keep all four locators in the same frame. The authored lift used to
            // spin the opponent case through 171 degrees during frames 25..46.
            if(Current==Item.CigaretteSet && f<47)
            {
                var pivot=_stage.Read(0,f);
                var wanted=Quaternion.Slerp(_rootRest.rotation,_stage.Read(0,47).rotation,
                    Mathf.SmoothStep(0,1,Mathf.InverseLerp(24,47,f)));
                var correction=wanted*Quaternion.Inverse(pivot.rotation);
                void ApplySlot(Transform part,int slot){
                    if(!part)return;
                    var pose=_stage.Read(slot,f);
                    part.SetPositionAndRotation(pivot.position+correction*(pose.position-pivot.position),correction*pose.rotation);
                }
                ApplySlot(_root,0);ApplySlot(_hinge,1);ApplySlot(_piece,2);ApplySlot(_other,3);
                var opened=Quaternion.Inverse(_stage.Read(0,47).rotation)*_stage.Read(1,47).rotation;
                _hinge.rotation=wanted*Quaternion.Slerp(Quaternion.AngleAxis(-142f,Vector3.right),opened,
                    Mathf.SmoothStep(0,1,Mathf.InverseLerp(24,47,f)));
                return;
            }
            Set(_root,_stage.Read(0,f));
            if(_hinge) Set(_hinge,_stage.Read(1,f));
            Set(_piece,_stage.Read(2,f));
            if(_other) Set(_other,_stage.Read(3,f));
        }
    }
}
