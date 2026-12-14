using LastGamble.Core;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering;

namespace LastGamble.Presentation
{
    [DefaultExecutionOrder(234)]
    internal sealed partial class FateStage:MonoBehaviour
    {
        private SigilMatch match;
        private SigilSilverProp silver;
        private GameObject rack;
        private Material smoke,filament;
        private readonly GameObject[] gifts=new GameObject[2];
        private readonly LineRenderer[] strands=new LineRenderer[7];
        private readonly AudioClip[] pulses=new AudioClip[3];
        private float nextBeat;
        private bool stopped;
        private int beatSeat;
        private MaterialPropertyBlock lampBlock;
        private ParticleSystem mist;
        private readonly ScreenUnit[] units=new ScreenUnit[2];
        private AudioClip echo,knell,relay,surge,mark;
        internal int SoundLevel(Seat seat)
        {
            if(!Powered || match==null || units[(int)seat]==null)return 4;
            return match.Vitality(seat);
        }
        private AudioDirector sound;
        private bool dark;
        private float flare;
        private class ScreenUnit
        {
            internal Text digits;
            internal Image bar;
            internal RectTransform[] trace=new RectTransform[68];
            internal readonly Vector2[] lastTrace=new Vector2[68];
            internal bool drawn;
            internal Renderer lamp;
            internal Transform root;
            internal CanvasGroup signal;
            internal Text heart;
            internal int state;
            internal int previous=-1;
        }
        internal void Bind(TableView table,SigilMatch current)
        {
            ClearEncounter();
            lampBlock ??= new MaterialPropertyBlock();
            match=current;
            silver=table.Revolver.GetComponent<SigilSilverProp>();
            sound=FindFirstObjectByType<AudioDirector>();
            sound?.BeginStation(this);
            if(!smoke)
            {
                filament=new Material(Resources.Load<Shader>("Fate1821/Suture"));
                pulses[0]=pulses[1]=Resources.Load<AudioClip>("Polish194/Telemetry0");
            pulses[2]=Resources.Load<AudioClip>("Polish194/Telemetry3");
                smoke=new Material(Resources.Load<Shader>("SigilWisps"));
                echo=Tone(false);knell=Tone(true);
                relay=Resources.Load<AudioClip>("Score191/Relay");
                surge=Resources.Load<AudioClip>("Score191/Undertone");
                mark=Resources.Load<AudioClip>("Score191/BlackTide");
            }
            rack=new GameObject("Vital signs");
            rack.transform.SetParent(transform,false);
            units[0]=Station(Seat.Player,new Vector3(-.662f,.769f,-.161f),.226f,table.Layout.OpponentHead.position);
            units[1]=match.Rival==OpponentId.Reaper ? null : Station(Seat.Opponent,new Vector3(.652f,.769f,.309f),.292f,Camera.main.transform.position);
            stopped=false;beatSeat=0;nextBeat=Time.time+1.1f;
            for(int i=0;i<2;i++)
            {
                gifts[i]=null;
                if(!match.HasGift((Seat)i))continue;
                var token=gifts[i]=Instantiate(Resources.Load<GameObject>("Fate1821/Seal"),rack.transform);
                token.name="Vesper "+(Seat)i;
                token.transform.position=i==0 ? new Vector3(.272f,.769f,-.338f):new Vector3(.315f,.769f,.414f);
                token.transform.rotation=Quaternion.Euler(0,i==0?19:11,0);
                token.transform.localScale=Vector3.one*(i==0?.095f:.103f);
                token.SetActive(false);
            }
            for(int j=0;j<strands.Length;j++)
            {
                var line=strands[j]=new GameObject("Wisp").AddComponent<LineRenderer>();
                line.transform.SetParent(rack.transform,false);
                line.shadowCastingMode=ShadowCastingMode.Off;
                line.receiveShadows=false;line.useWorldSpace=true;line.enabled=false;
                line.sharedMaterial=filament;line.positionCount=33;
                line.widthCurve=new AnimationCurve(new Keyframe(0,0),new Keyframe(.35f,1),new Keyframe(1,0));
            }
            var go=new GameObject("Omen smoke");
            go.transform.SetParent(rack.transform,false);
            mist=go.AddComponent<ParticleSystem>();
            mist.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            mist.useAutoRandomSeed=false;mist.randomSeed=139;
            var main=mist.main;
            main.simulationSpace=ParticleSystemSimulationSpace.World;
            main.maxParticles=210;
            var emission=mist.emission;emission.enabled=false;
            var shape=mist.shape;shape.enabled=false;
            var renderer=go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial=smoke;renderer.shadowCastingMode=ShadowCastingMode.Off;
            var colors=mist.colorOverLifetime;colors.enabled=true;
            var gradient=new Gradient();
            gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
                new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(1,.15f),new GradientAlphaKey(0,1)});
            colors.color=gradient;
            mist.Play();
            dark=false;flare=-5;carry=0;ResetEffects();
            LateUpdate();
        }
        private static AudioClip Tone(bool marked)
        {
            const int rate=22050;
            var samples=new float[rate*2];
            for(int i=0;i<samples.Length;i++)
            {
                float t=i/(float)rate;
                float f=marked ? 54 : 78;
                float phase=2*Mathf.PI*(f*t+3*(1-Mathf.Exp(-12*t)));
                samples[i]=(.52f*Mathf.Sin(phase)+.24f*Mathf.Sin(2.013f*phase)+.12f*Mathf.Sin((marked?6.1f:3.8f)*phase))
                    *Mathf.Min(1,t*65)*Mathf.Exp(-2.7f*t)*(1-t*.5f);
            }
            var clip=AudioClip.Create(marked?"Black seal":"Ember echo",samples.Length,1,rate,false);
            clip.SetData(samples,0);return clip;
        }
        internal void AddGifts(System.Collections.Generic.List<(Transform,SigilAshEffect.Profile)> arrivals)
        {
            foreach(var token in gifts)
            {
                if(!token || token.activeSelf || (dark && match.Winner.HasValue && gifts[(int)match.Winner.Value]==token))continue;
                if(!match.HasGift(token==gifts[0]?Seat.Player:Seat.Opponent))continue;
                token.SetActive(true);
                arrivals.Add((token.transform,SigilAshEffect.Profile.Seal));
            }
        }
        internal void Black()
        {
            dark=true;mist.Clear();sound?.FateSound(mark,.38f);
            var token=gifts[(int)match.Winner.Value];
            if(token && token.activeInHierarchy)
                StartCoroutine(SigilAshEffect.For(rack.transform).Play(token.transform,SigilAshEffect.Profile.Seal,false,.61f,hideAtEnd:true));
        }
        internal void Pulse()
        {
            flare=Time.time;
            if(dark || match.CurseStage>0) sound?.FateSound(dark?knell:echo,dark?.42f:.17f+.043f*match.CurseStage);
        }
        internal void Restore(){if(dark){mist.Clear();flare=-5;carry=0;foreach(var l in strands)l.enabled=false;}dark=false;}
        private float carry;
        private int seed;
        private float Rand(){seed=unchecked(seed*1664525+1013904223);return ((seed>>8)&65535)/65535f;}
        private void LateUpdate()
        {
            if(!rack || match==null || !Powered || Time.timeScale<=0)return;
            for(int i=0;i<2;i++) if(units[i]!=null && (i==0 || !Broken)) Refresh(units[i],(Seat)i);
            Beat();
            if(units[1]?.state==3) Fracture(units[1]);
            Omen(match.CurseStage);
        }
        private void Beat()
        {
            if(stopped || Time.timeScale<=0)return;
            if(units[0].state==3 || units[1]?.state==3){
                stopped=true;sound?.FateSound(pulses[2],.145f);return;
            }
            if(match.Outcome!=MatchOutcome.InProgress){stopped=true;return;}
            if(Time.time<nextBeat)return;
            float Ratio(int seat)=>match.HP((Seat)seat)/(float)match.MaxHP((Seat)seat);
            int side=units[1]==null?0:beatSeat;
            float load=1-Mathf.Min(Ratio(0),units[1]==null?1:Ratio(1));
            float stress=load*load*(3-2*load);
            sound?.FateSound(pulses[side],(side==0?.068f:.054f)+.035f*(1-Ratio(side)),side==0?-.21f:.23f);
            beatSeat=1-side;
            nextBeat=Time.time+Mathf.Lerp(units[1]==null?1.35f:1.07f,.43f,stress);
        }

        private ScreenUnit Station(Seat seat,Vector3 position,float width,Vector3 viewer)
        {
            var u=new ScreenUnit();
            var anchor=Instantiate(Resources.Load<GameObject>("Fate1821/Ward"),rack.transform).transform;
            anchor.name=seat+" • Vitals";anchor.position=position;
            // Imported glass faces local -Z. Keep feet level; only the bezel has pitch.
            anchor.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(position-viewer,Vector3.up));
            anchor.localScale=Vector3.one*width;
            u.root=anchor;
            u.lamp=anchor.Find("Artwork/Lamp").GetComponent<Renderer>();
            var screen=new GameObject("Telemetry",typeof(RectTransform),typeof(Canvas)).GetComponent<RectTransform>();
            u.signal=screen.gameObject.AddComponent<CanvasGroup>();
            u.signal.alpha=0;anchor.gameObject.SetActive(false);
            screen.SetParent(anchor,false);screen.localPosition=new Vector3(-.035f,.397f,-.219f);
            screen.localRotation=Quaternion.Euler(11.86f,0,0);
            screen.localScale=Vector3.one*.00146f;
            screen.sizeDelta=new Vector2(407,225);
            screen.GetComponent<Canvas>().renderMode=RenderMode.WorldSpace;
            RectTransform Rect(string name,float x,float y,float w,float h)
            {
                var rect=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
                rect.SetParent(screen,false);rect.anchoredPosition=new Vector2(x,y);rect.sizeDelta=new Vector2(w,h);
                return rect;
            }
            Image Line(float x,float y,float w,float h,Color tint)
            {
                var line=Rect("Signal",x,y,w,h).gameObject.AddComponent<Image>();
                line.color=tint;line.raycastTarget=false;return line;
            }
            Text Print(string name,float x,float y,float w,int size)
            {
                var txt=Rect(name,x,y,w,100).gameObject.AddComponent<Text>();txt.raycastTarget=false;
                txt.font=LastGamble.UI.UIFonts.Korean;txt.fontSize=size;txt.text=name;
                txt.alignment=TextAnchor.MiddleCenter;txt.horizontalOverflow=HorizontalWrapMode.Overflow;
                txt.verticalOverflow=VerticalWrapMode.Overflow;
                return txt;
            }
            Line(0,0,403,224,new Color(.005f,.019f,.015f));
            var grid=new Color(.046f,.19f,.11f,.55f);
            for(int i=-5;i<=5;i++)Line(i*37,0,1.6f,216,grid);
            for(int i=-3;i<=3;i++)Line(0,i*33,398,1.6f,grid);
            u.heart=Print("♥",-149,57,88,67);
            u.digits=Print("HP",32,49,316,95);
            Line(0,-78,368,21,new Color(.09f,.16f,.11f));
            u.bar=Line(-184,-78,368,21,Color.white);u.bar.rectTransform.pivot=new Vector2(0,.5f);
            for(int j=1;j<16;j++)Line(-184+23*j,-78,3,22,new Color(.012f,.032f,.02f));
            for(int i=0;i<u.trace.Length;i++)u.trace[i]=Line(0,0,6,6,Color.white).rectTransform;
            return u;
        }
        internal static Color Ink(int hp,int max)=>hp*4<=max?new Color(1,.26f,.23f):
            hp*2<=max?new Color(1,.74f,.22f):new Color(.42f,1,.62f);
        private void Refresh(ScreenUnit unit,Seat seat)
        {
            int hp=match.HP(seat),max=match.MaxHP(seat);
            if(unit.previous!=hp)
            {
                unit.previous=hp;
                unit.state=hp==0?3:hp*4<=max?2:hp*2<=max?1:0;
                unit.digits.text=hp+"/"+max;
                unit.digits.color=unit.heart.color=unit.bar.color=Ink(hp,max);
                unit.bar.rectTransform.sizeDelta=new Vector2(368f*hp/max,21);
                foreach(var r in unit.trace)r.GetComponent<Image>().color=unit.bar.color;
                lampBlock.Clear();lampBlock.SetColor("_EmissionColor",unit.state==0?new Color(.83f,.31f,.04f):unit.bar.color);
                unit.lamp.SetPropertyBlock(lampBlock);
            }
            // Flat portions of the waveform do not need to invalidate their canvas.
            float phase=Time.time*(1.5f-.58f*hp/max);
            float prev=0;
            for(int i=0;i<=unit.trace.Length;i++)
            {
                float x=Mathf.Repeat(i/36f+phase,1);
                float Spike(float c,float w)=>Mathf.Max(0,1-Mathf.Abs(x-c)/w);
                float y=hp==0?0:6*Spike(.2f,.055f)-11*Spike(.32f,.038f)+32*Spike(.37f,.046f)-19*Spike(.423f,.04f)+9*Spike(.62f,.12f);
                if(unit.state==2)y+=3*Mathf.Sin(7*i+Time.time*9)+3*Mathf.Sin(2*i+Time.time*17);
                if(i>0)
                {
                    var segment=new Vector2(prev,y);
                    if(unit.drawn && unit.lastTrace[i-1].Equals(segment)){prev=y;continue;}
                    unit.lastTrace[i-1]=segment;
                    var r=unit.trace[i-1];float diff=y-prev;
                    r.anchoredPosition=new Vector2(-186.3f+5.4f*i,-31+(y+prev)*.5f);
                    r.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(diff,5.4f)*Mathf.Rad2Deg);
                    r.sizeDelta=new Vector2(2.4f+Mathf.Sqrt(29.16f+diff*diff),5.4f);
                }
                prev=y;
            }
            unit.drawn=true;
        }
        private void OnDestroy()
        {
            ReleaseEffects();Destroy(filament);Destroy(smoke);Destroy(echo);Destroy(knell);
            
        }
    }
}
