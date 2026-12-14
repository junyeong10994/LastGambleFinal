using System.Collections;
using System.Collections.Generic;
using UnityEngine;
namespace LastGamble.Presentation
{
    public sealed partial class TableView
    {
        internal IEnumerator CloseWax(List<(Transform,SigilAshEffect.Profile)> leaving=null)
        {
            var targets=leaving ?? new List<(Transform,SigilAshEffect.Profile)>();
            foreach(var row in _candles)
                foreach(var candle in row)
                    if(candle && candle.gameObject.activeInHierarchy){
                        candle.FlameVisual.gameObject.SetActive(false);
                        targets.Add((candle.transform,SigilAshEffect.Profile.Wax));
                    }
            if(targets.Count>0)
                yield return SigilAshEffect.For(this).Play(targets,false,1.42f,hideAtEnd:true);
        }
    }
}
