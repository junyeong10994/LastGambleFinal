using LastGamble.Core;
using LastGamble.Presentation;
using UnityEngine;
using UnityEngine.UI;

namespace LastGamble.UI
{
    public sealed partial class SigilUI
    {
        private SigilMatch _fate;
        private Text _forecast;
        private RectTransform _life;
        private Text _vital,_heart;
        private Image _charge;
        private int _lastLife=-1;
        private float _emphasis;
        private void CreateLife()
        {
            var top=new Vector2(0,1);
            _life=HudPlate(transform,"PlayerVitals",top,new Vector2(128,-121),new Vector2(204,77));
            _heart=Label("Heart",_life,Middle,new Vector2(-65,10),new Vector2(52,47),32,TextAnchor.MiddleCenter);
            _heart.text="♥";
            _vital=Label("Life",_life,Middle,new Vector2(23,10),new Vector2(128,45),28,TextAnchor.MiddleCenter);
            var slot=Rect("Gauge",_life,Middle,new Vector2(0,-19),new Vector2(164,7)).gameObject.AddComponent<Image>();
            slot.color=new Color(.2f,.15f,.12f);slot.raycastTarget=false;
            var origin=new Vector2(0,.5f);
            _charge=Rect("Charge",slot.transform,origin,Vector2.zero,new Vector2(164,7)).gameObject.AddComponent<Image>();
            _charge.rectTransform.pivot=origin;_charge.raycastTarget=false;
        }
        private void RefreshLife()
        {
            if(!_life || _fate==null)return;
            if(_count.gameObject.activeSelf){
                var baseTint=_shownCurse>0 ? Color.Lerp(Gold,new Color(1,.52f,.39f),_shownCurse*.21f):Ink;
                _count.color=Color.Lerp(baseTint,new Color(1,.45f,.28f),Mathf.Clamp01((_riseUntil-Time.time)/1.2f));
            }
            int hp=_fate.HP(Seat.Player),max=_fate.MaxHP(Seat.Player);
            if(hp!=_lastLife)
            {
                _emphasis=_lastLife<0 ? 0:.36f;
                _lastLife=hp;
                _vital.text=hp+" / "+max;
                _charge.rectTransform.sizeDelta=new Vector2(164f*hp/max,7);
                _charge.color=Color.Lerp(FateStage.Ink(hp,max),Gold,.26f);
                _heart.color=hp*2>max?new Color(.8f,.28f,.22f):_charge.color;
                _vital.color=hp*2>max?Ink:_charge.color;
            }
            _emphasis=Mathf.Max(0,_emphasis-Time.deltaTime);
            _heart.transform.localScale=Vector3.one*(1+.19f*Mathf.Sin(_emphasis*8.72f));
        }
        private Button _giftButton;
        private bool _specialChoice,_reviewGift;
        private float _giftUnlock;
        private void ReviewGift(bool review)
        {
            _reviewGift=review;
            int sum=_fate.GetValue(Seat.Player).Sum;
            _giftButton.name=review ? "AcceptGift":"DeathGift";
            _fire.name=review ? "CancelGift":"ConfirmFire";
            _fire.GetComponentInChildren<Text>(true).text=review ? "취소" : $"일반 · 실탄 시 {FateRules.Damage(sum,_fate.Multiplier)}";
            _giftButton.GetComponentInChildren<Text>(true).text=(review ? "사용 확정" : "사신의 총알")+"   ·   "+FateRules.Damage(sum,FateRules.SpecialTenths)+" 피해";
        }
        internal void BindFate(SigilMatch match)
        {
            _fate=match;
            if(_life)_life.gameObject.SetActive(match!=null);
            if(match==null)return;
            if(!_life)CreateLife();
            _shownCurse=0;_riseUntil=0;
            _lastLife=-1;
            RefreshLife();
            _leftResult.anchoredPosition=new Vector2(-564,-166);
            _rightResult.anchoredPosition=new Vector2(564,-166);
            if(!_currentHand || !_rankButton)return;
            if(!_forecast)
            {
                _forecast=Label("Potential",_currentHand,Middle,new Vector2(0,-65),new Vector2(288,25),19,TextAnchor.MiddleCenter);
                _forecast.color=Gold;
                _rankButton.GetComponent<RectTransform>().anchoredPosition=new Vector2(0,-96);
                _ammoPlate.sizeDelta=new Vector2(298,44);
                _count.rectTransform.sizeDelta=new Vector2(291,42);
                _count.fontSize=21;
                _ammoPlate.anchoredPosition=_count.rectTransform.anchoredPosition=new Vector2(-173,-48);
                _giftButton=LabeledButton("DeathGift",_fire.transform.parent,new Vector2(.5f,0),new Vector2(128,64),
                    new Vector2(320,66),"사신의 총알",()=>{
                        if(_fireRequested || Time.timeScale<=0)return;
                        if(!_reviewGift){ReviewGift(true);_giftUnlock=Time.unscaledTime+.28f;return;}
                        if(Time.unscaledTime<_giftUnlock)return;
                        _specialChoice=true;
                        RequestFire();
                    });
                var icon=Rect("Vesper",_giftButton.transform,Middle,new Vector2(-134,0),new Vector2(36,58)).gameObject.AddComponent<RawImage>();
                icon.raycastTarget=false;icon.texture=Resources.Load<Texture2D>("Fate1821/Sigil");
                var caption=_giftButton.GetComponentInChildren<Text>();
                caption.rectTransform.anchoredPosition=new Vector2(17,0);
                caption.fontSize=23;
                _giftButton.GetComponentInChildren<Text>().color=new Color(1,.67f,.54f);
            }
            _giftButton.gameObject.SetActive(false);
        }
        internal void ExtensionNotice(bool mine,bool other)
        {
            _verdict.text=(mine && other ? "둘 다 연장   ·   각자 촛불 −1" : mine ? "내가 연장   ·   내 촛불 −1" : "상대가 연장   ·   상대 촛불 −1")+"   ·   5장 승부";
            _verdict.color=Gold;
        }
        internal void AnnounceGift(bool mine)=>_verdict.text=(mine?"당신":"상대")+"   ·   사신의 총알";
        internal void FateResult(Seat winner)
        {
            _verdict.text=_fate.LastDamage==0 ? "공포탄   ·   피해 없음" :
                (_fate.LastSpecial?"사신의 총알":"실탄")+"   ·   "+(winner==Seat.Player?"상대":"나")+"  −"+_fate.LastDamage+" HP";
        }
    }
}
