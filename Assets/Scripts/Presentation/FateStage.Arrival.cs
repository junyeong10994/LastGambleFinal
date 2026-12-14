using System.Collections;
using System.Collections.Generic;
using LastGamble.Core;
using UnityEngine;

namespace LastGamble.Presentation
{
    internal sealed partial class FateStage
    {
        internal bool Powered {get;private set;}
        internal int Assemblies {get;private set;}
        internal int Grains {get;private set;}
        internal float FormProgress {get;private set;}
        internal void ClearEncounter()
        {
            sound?.ClearStation();
            Powered=false;Assemblies=0;FormProgress=0;Grains=0;
            if(rack){rack.SetActive(false);Destroy(rack);}
            rack=null;match=null;
        }
        internal void Depart194(List<(Transform,SigilAshEffect.Profile)> targets)
        {
            Powered=false;
            sound?.ClearStation();
            if(!rack)return;
            foreach(var station in units)if(station!=null){
                station.signal.alpha=0;
                foreach(Transform node in station.root)
                    if(node.gameObject.activeInHierarchy && (node.name=="Artwork" || node.name.StartsWith("Ruin")))
                        targets.Add((node,SigilAshEffect.Profile.Monitor));
            }
            foreach(var token in gifts)if(token && token.activeInHierarchy)targets.Add((token.transform,SigilAshEffect.Profile.Seal));
        }
        internal IEnumerator Assemble()
        {
            if(!rack || Assemblies!=0)yield break;
            Assemblies++;
            var owner=rack;
            var group=new List<(Transform,SigilAshEffect.Profile)>(2);
            foreach(var station in units)
            {
                if(station==null)continue;
                station.root.gameObject.SetActive(true);
                group.Add((station.root.Find("Artwork"),SigilAshEffect.Profile.Monitor));
            }
            var ash=SigilAshEffect.For(owner.transform);
            yield return ash.Play(group,true,1.62f,t=>{
                if(owner!=rack)return;
                FormProgress=t;Grains=Mathf.Max(Grains,ash.Samples);
            });
            if(!owner || owner!=rack)yield break;
            for(int i=0;i<units.Length;i++)if(units[i]!=null)Refresh(units[i],(Seat)i);
            for(float t=0;t<.18f;t+=Time.deltaTime)
            {
                if(!owner || owner!=rack)yield break;
                foreach(var station in units)
                    if(station!=null)station.signal.alpha=Mathf.SmoothStep(0,1,t/.18f);
                yield return null;
            }
            if(!owner || owner!=rack)yield break;
            foreach(var station in units)if(station!=null)station.signal.alpha=1;
            sound?.FateSound(relay,.14f);
            nextBeat=Time.time+.3f;Powered=true;
        }
    }
}
