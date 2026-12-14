using System;
using UnityEngine;

namespace LastGamble.Presentation
{
    internal sealed partial class SigilPropInteraction
    {
        [Serializable] private class ArtTrack {public float[] arc=null,medallion=null;}
        private ArtTrack _art;
        private Transform _arc,_medallion;
        private float _start,_span,_result;
        private bool _prepared,_released,_accented;
        internal Transform Arc=>_arc;
        internal Transform Medallion=>_medallion;
        internal float DetailFrame
        {
            get
            {
                if(!_prepared)return 41;
                if(!_released)return 41+7*Mathf.Clamp01((Time.time-_start)/_span);
                return Mathf.Clamp(48+30*(Time.time-_result),48,55);
            }
        }

        internal void PrepareDetail(float wait)
        {
            if(_prepared || !Raised || !AshReady || !_surfaceNode)return;
            var main=Array.Find(_visual.Surface.GetComponentsInChildren<MeshFilter>(true),
                f=>f.name=="Meshy Decorative Surface");
            if(!main)return;
            _arc=main.transform.Find("Arc");
            _medallion=main.transform.Find("Medallion");
            if(!_arc || !_medallion)return;
            if(_art==null)
            {
                var data=Resources.Load<TextAsset>("Acting1753/ArtTrack");
                if(data)_art=JsonUtility.FromJson<ArtTrack>(data.text);
            }
            if(_art?.arc?.Length!=15 || _art.medallion?.Length!=15)return;
            _span=Mathf.Clamp(wait,.001f,7f/30);
            _start=Time.time+Mathf.Max(0,wait-_span);
            _prepared=true;
        }

        internal void ResultDetail(bool accent=false)
        {
            if(!_prepared || _released)return;
            _released=true;
            _result=Time.time;
            _accented=accent;
        }

        void SampleDetail()
        {
            if(!_prepared || !_arc || !_medallion)return;
            float t=DetailFrame-41;
            int i=Mathf.Min(13,(int)t);
            float Key(float[] a)=>Mathf.Lerp(a[i],a[i+1],t-i);
            _arc.localPosition=new Vector3(0,.0526f+.0012f*Key(_art.arc)/18.33465f,.004f);
            _arc.localRotation=Quaternion.AngleAxis(Key(_art.arc),Vector3.right);
            _medallion.localRotation=Quaternion.AngleAxis(Key(_art.medallion),Vector3.up);
        }

        // The authored animation owns the arm. Transfer only its change in pose to the artwork.
        internal void FollowAccent(SigilActingClip take,Transform hand)
        {
            if(!_accented || !Raised || !_prop || !hand || DetailFrame>=55)return;
            var pos=hand.position;
            var rot=hand.rotation;
            if(!take.SampleAccent(AnimationClock))return;
            var q=hand.rotation*Quaternion.Inverse(rot);
            _prop.SetPositionAndRotation(hand.position+q*(_prop.position-pos),q*_prop.rotation);
        }

        private void ClearDetail()
        {
            if(_arc){_arc.localPosition=new Vector3(0,.0526f,.004f);_arc.localRotation=Quaternion.identity;}
            if(_medallion)_medallion.localRotation=Quaternion.identity;
            _prepared=_released=_accented=false;
        }
    }
}