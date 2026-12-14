using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace LastGamble.Presentation
{
    public sealed partial class TableView
    {
        private float _waxLight=1f;

        internal void ConcealWax()
        {
            _waxLight=0;
            foreach(var row in _candles)
            foreach(var view in row)
            {
                view.FlameGrowth=0; view.FlameVisual.localScale=Vector3.zero;
                view.FlameVisual.gameObject.SetActive(false);
                view.gameObject.SetActive(false);
            }
            UpdateGlow();
        }

        internal IEnumerator FormWax()
        {
            var batch=new List<(Transform,SigilAshEffect.Profile)>();
            foreach(var row in _candles)
            foreach(var view in row)
            {
                view.gameObject.SetActive(true);
                batch.Add((view.transform,SigilAshEffect.Profile.Wax));
            }
            var room=FindFirstObjectByType<Environment82Preview>();
            if(room && room.Applied) room.RefreshCandles();
            try
            {
                AutomaticSigilBeat?.Invoke("WaxAssembling");
                yield return SigilAshEffect.For(this).Play(batch,true,2.04f);
                AutomaticSigilBeat?.Invoke("WaxIgniting");
                foreach(var row in _candles)
                foreach(var view in row)
                    view.FlameVisual.gameObject.SetActive(view.Lit);
                for(float t=0;t<.78f;t+=Time.deltaTime)
                {
                    _waxLight=Mathf.SmoothStep(0,1,t/.78f);
                    foreach(var row in _candles)
                    foreach(var view in row) view.FlameGrowth=_waxLight;
                    UpdateGlow();
                    yield return null;
                }
            }
            finally
            {
                _waxLight=1;
                foreach(var row in _candles)
                foreach(var view in row)
                    if(view) { view.FlameGrowth=1; view.FlameVisual.gameObject.SetActive(view.Lit); }
                UpdateGlow();
            }
            AutomaticSigilBeat?.Invoke("WaxReady");
        }
    }
}
