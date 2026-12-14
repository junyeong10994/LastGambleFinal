using System.Collections;
using LastGamble.Core;
using LastGamble.Game;
using UnityEngine;

namespace LastGamble.Presentation
{
    public sealed partial class TableView
    {
        // One physical back and a single, terraced edge mesh. No future faces or card IDs.
        private CardView _stock;
        private Mesh _paper;
        private const float Paper = .00042f;
        private const float Pitch = Paper + .000025f;
        internal int VisibleStock { get; private set; }
        private bool UseStock => UseAutomaticSigilCards && UseSigilPropPolish && LaunchOptions.CurrentStage;

        private IEnumerator AssembleStock(SigilCardArt art,bool opening)
        {
            if (_stock != null) ClearStock();
            if (_sigilBack == null && art.Back != null) _sigilBack = CreateCardMaterial(art.Back,"Sigil back");
            var back = _sigilBack != null ? _sigilBack : GetBackMaterial();
            _stock = CardView.CreateWithLabel(_objects,"Stock",back,back,cardEdgeMaterial);
            _stock.ShowFaceArtwork(false);
            float size = SigilPresentation.TableCardScale;
            _stock.transform.localScale = new Vector3(CardView.Height*13f/(18f*CardView.Width)*size,1,size);
            var edge = _stock.transform.Find("Edge");
            var source = edge.GetComponent<MeshFilter>();
            var layers = new CombineInstance[SigilCard.Count];
            for (int i=0;i<layers.Length;i++)
            {
                // Local Y points down on a face-down card.
                var shift = new Vector3(.0004f*Mathf.Sin(i*4),Pitch*i,.0005f*Mathf.Sin(i*2));
                layers[i] = new CombineInstance { mesh=source.sharedMesh, transform=Matrix4x4.TRS(shift,
                    Quaternion.Euler(0,.27f*Mathf.Sin(i*1.8f),0),Vector3.Scale(edge.localScale,new Vector3(1,Paper/CardView.Thickness,1))) };
            }
            _paper = new Mesh { name="Sigil stock edges" };
            _paper.CombineMeshes(layers,true,true);
            source.sharedMesh = _paper;
            edge.localScale = Vector3.one;
            SetStock(SigilCard.Count);
            AutomaticSigilBeat?.Invoke("DeckAssembling");
            yield return SigilAshEffect.For(this).Play(_stock.transform,SigilAshEffect.Profile.Stock,true,opening ? 2.06f : 1.42f);
            AutomaticSigilBeat?.Invoke("DeckReady");
        }

        private void SetStock(int count)
        {
            VisibleStock=count;
            if (count==0) { _stock.gameObject.SetActive(false); return; }
            var edge=_stock.transform.Find("Edge");
            float fraction=(float)count/SigilCard.Count;
            edge.localScale=new Vector3(1,fraction,1);
            edge.localPosition=Vector3.up*(.5f*(CardView.Thickness-Paper+Pitch*(fraction-1)));
            _stock.transform.SetPositionAndRotation(CardView.RestPosition(_sigilOrigin,(count-1)*Pitch),
                CardView.Orientation(_sigilOrigin.rotation,false));
        }

        private void TakeTop(CardView view)
        {
            view.transform.SetPositionAndRotation(_stock.transform.position,_stock.transform.rotation);
            view.gameObject.SetActive(true);
            SetStock(VisibleStock-1);
            DealSound();
            AutomaticSigilBeat?.Invoke("DeckDraw");
        }

        private void ClearStock()
        {
            VisibleStock=0;
            if (_stock!=null)
            {
                _stock.gameObject.SetActive(false);
                Destroy(_stock.gameObject);
                _stock=null;
            }
            if (_paper!=null) Destroy(_paper);
            _paper=null;
        }
    }
}
