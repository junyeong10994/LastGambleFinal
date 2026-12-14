using System;
using System.Collections;
using LastGamble.Data;
using LastGamble.Presentation;
using LastGamble.UI;
using UnityEngine;
using UnityEngine.UI;

namespace LastGamble.Game
{
    public sealed partial class GameFlowManager
    {
        private StoryText lastScript;
        private StoryText Script1921 => lastScript ??= StoryText.From(Resources.Load<TextAsset>("Last1921/Story"));
        private void MemorySound() => matchController.Audio?.RoomCue("Last1921/Before",.28f);

        private IEnumerator Speak1921(string key, bool red=false, bool other=false)
        {
            subtitle.PositionForSigilPlay(false);
            subtitle.Letterbox(key=="ward",key=="felt");
            foreach(var line in Script1921.GetAll(key))
            {
                subtitle.SetTextColor(other ? new Color32(245,199,140,255) : new Color32(237,232,217,255));
                FlowStep?.Invoke("Script/"+key);
                yield return subtitle.Say(other ? "“"+line+"”" : line,
                    key=="ward" ? Mathf.Clamp(1.15f+line.Length*.092f,1.92f,3.55f)
                    : key=="last" ? 3.25f : Mathf.Clamp(.85f+line.Length*.082f,1.65f,3f),red);
            }
            subtitle.Letterbox(false);
            subtitle.SetTextColor(new Color(.9f,.86f,.8f));
        }

        private IEnumerator LastChoice()
        {
            var audio=matchController.Audio;
            hud.SetVisible(false);
            yield return Speak1921("release",true);
            yield return matchController.DismissReaper();
            fader.SetColor(Color.black);
            var station=GameObject.Find("Player • Vitals");
            if(station)
            {
                // The world-space readout lives outside the ash surface pass.
                station.transform.Find("Telemetry")?.gameObject.SetActive(false);
                audio?.Dust(false);
                StartCoroutine(SigilAshEffect.For(station.transform).Play(station.transform,
                    SigilAshEffect.Profile.Monitor,false,1.48f,hideAtEnd:true));
            }
            StartCoroutine(matchController.Table.CloseWax());
            yield return fader.FadeTo(1,1.85f);
            matchController.Table.GetComponent<FateStage>()?.ClearEncounter();
            FindFirstObjectByType<Environment82Preview>()?.SetApplied(false);
            matchController.Table.DestroyCards();
            audio?.EnterHospital();
            audio?.RoomCue("Phase12/Clips/PlayerBreath",.31f);
            var camera=cameraDirector.GetComponent<Camera>();
            var view=new LastSet(camera);
            try
            {
                view.Open(true);
                FlowStep?.Invoke("Ward");
                yield return new WaitForSeconds(2.15f);
                subtitle.OnBrightSet=true;
                StartCoroutine(fader.FadeTo(0,1.65f));
                yield return view.Move(0,13);
                FlowStep?.Invoke("Hand");
                var move=StartCoroutine(view.Move(13,33));
                yield return Speak1921("ward");
                yield return fader.FadeTo(1,2.25f);
                StopCoroutine(move);
                subtitle.OnBrightSet=false;
                audio?.StopAll();
                audio?.EndRoom();
                view.Close();
                yield return new WaitForSeconds(1.72f);
                RenderSettings.fogDensity=endingFogDensity;
                cameraDirector.CutTo(endingAnchor);
                yield return fader.FadeTo(0,1.7f);
                FlowStep?.Invoke("EndingStill");
                yield return Speak1921("door");
                audio?.RoomCue("Last1921/BehindDoor",.265f);
                yield return fader.FadeTo(1,1.64f);
                view.Open(false);
                FlowStep?.Invoke("Felt");
                audio?.RoomCue("Phase12/Clips/Chair",.26f,true);
                var sit=StartCoroutine(view.Move(0,17));
                yield return fader.FadeTo(0,1.72f);
                yield return new WaitForSeconds(1.36f);
                yield return Speak1921("felt");
                StopCoroutine(sit);
                audio?.EndRoom();
                FlowStep?.Invoke("LastCard");
                audio?.RoomCue("Phase12/Clips/Deal",.59f,true);
                yield return view.Land();
                fader.SetAlpha(1);
                view.Close();
                yield return new WaitForSeconds(1.85f);
                yield return Speak1921("last",true);
                yield return new WaitForSeconds(1.06f);
            }
            finally
            {
                view.Close();
                if(audio)audio.EndRoom();
            }
            yield return choicePanel.Show("LAST GAMBLE","끝까지 함께해 주셔서 고맙습니다.",new[]{"타이틀로"},null,_auto?1.65f:-1f);
            State=GameFlowState.Finished;
            Debug.Log("[GameFlow] 엔딩 완료");
            if(LaunchOptions.AutoPlay && !Application.isEditor){Application.Quit(0);yield break;}
            PauseMenu.GoToTitle();
        }

        // The same world camera, low-res target and listener serve both isolated sets.
        private sealed class LastSet
        {
            [Serializable] class Motion { public PoseKey[] keys; }
            [Serializable] class PoseKey { public float x,y,z,rx,ry,rz; }
            readonly Camera cam;
            readonly float far,near,fov,density;
            readonly bool fog;
            readonly Transform[] arms=new Transform[2];
            readonly Quaternion[] basis=new Quaternion[2];
            readonly Vector3 origin=new Vector3(143,0,148);
            GameObject root;
            Transform card;
            Vector3 place;
            RawImage screen;
            Material eye,previous;
            Material pulse;
            Motion motion;
            bool ward;
            public LastSet(Camera c)
            {
                cam=c;far=c.farClipPlane;near=c.nearClipPlane;fov=c.fieldOfView;
                density=RenderSettings.fogDensity;fog=RenderSettings.fog;
            }
            public void Open(bool hospital)
            {
                ward=hospital;
                string id=ward?"Awake":"Return";
                motion=JsonUtility.FromJson<Motion>(Resources.Load<TextAsset>("Last1921/"+id).text);
                root=UnityEngine.Object.Instantiate(Resources.Load<GameObject>("Last1921/"+id+"Set"));
                root.transform.position=origin;
                cam.nearClipPlane=.028f;cam.farClipPlane=12;cam.fieldOfView=56;
                RenderSettings.fog=false;
                foreach(var t in root.GetComponentsInChildren<Transform>())
                {
                    int i=t.name=="NearLeft"?0:t.name=="NearRight"?1:-1;
                    if(i>=0){arms[i]=t;basis[i]=t.rotation;}
                    if(t.name=="LastCard"){card=t;place=t.position;}
                }
                if(ward)
                {
                    LightAt(0,.964f,-.68f,new Color(.67f,.83f,1),.22f);
                    LightAt(-1.21f,1.77f,.32f,new Color(.77f,.88f,1),4.7f);
                    LightAt(.49f,2.3f,.2f,new Color(.9f,.96f,1),3.65f);
                    Telemetry();
                    if(cam.TryGetComponent(out LowResCamera low) && low.ScreenImage)
                    {
                        screen=low.ScreenImage;previous=screen.material;
                        eye=new Material(Resources.Load<Shader>("SigilEyelids"));screen.material=eye;
                    }
                }
                else
                {
                    LightAt(.01f,1.09f,-.91f,new Color(.86f,.68f,.46f),.32f);
                    LightAt(.06f,1.65f,-.15f,new Color(1,.69f,.44f),2.46f);
                    LightAt(-1.22f,1.38f,1.55f,new Color(1,.38f,.15f),2.1f);
                    LightAt(.65f,1.57f,3.27f,new Color(1,.48f,.17f),2.5f);
                }
                Frame(0);
            }
            void LightAt(float x,float y,float z,Color color,float power)
            {
                bool cast=(ward && x==.49f) || (!ward && x==.06f);
                var template=cast?Resources.Load<GameObject>("Last1921/Practical"):null;
                var light=template?UnityEngine.Object.Instantiate(template).GetComponent<Light>():new GameObject("Practical").AddComponent<Light>();
                light.transform.SetParent(root.transform);
                light.transform.position=origin+new Vector3(x,y,z);
                light.color=color;light.intensity=power;light.range=4.6f;
                light.type=LightType.Point;
                if(cast){
                    light.shadows=LightShadows.Soft;light.shadowStrength=.56f;
                    light.shadowBias=.055f;light.shadowNormalBias=.16f;
                }
            }
            void Telemetry()
            {
                var glass=root.transform.Find("Glass").GetComponent<Renderer>();
                pulse=new Material(Resources.Load<Shader>("Last1921/Resting"));
                pulse.SetVector("_Face",glass.bounds.center);
                glass.sharedMaterial=pulse;
            }
            static float Ease(float a,float b,float t)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
            void Frame(float t)
            {
                float pitch,yaw,roll;
                Vector3 pos;
                if(ward)
                {
                    float lower=Ease(2.3f,9,t),look=Ease(6,10,t)-Ease(11,16,t);
                    float check=Ease(11,15.5f,t)-Ease(18,22,t);
                    pitch=-63+66*lower-10*look+21*check;
                    yaw=26*look+5*check-22*(Ease(20,24,t)-Ease(26,32,t));
                    roll=-3*(1-lower)+1.54f*look;
                    pos=new Vector3(0,1.018f+.044f*lower,-.72f+.045f*lower);
                    if(eye)
                    {
                        float blink=Ease(2.14f,2.43f,t)*(1-Ease(2.56f,3.35f,t));
                        eye.SetFloat("_Opening",Ease(.1f,1.9f,t)*(1-blink*.96f));
                        eye.SetFloat("_Softness",Mathf.Clamp01(1-Ease(.8f,5.88f,t)+blink*.35f));
                    }
                    pulse.SetFloat("_Beat",t+.35f);
                }
                else
                {
                    float sit=Ease(0,3,t),down=Ease(3,10,t);
                    pos=new Vector3(.04f*(1-sit),1.46f-.258f*sit,-.98f+.157f*sit+.092f*down);
                    pitch=4+15*sit+13*down;yaw=-5*(1-sit);roll=1.2f*(1-sit);
                    card.position=place+new Vector3(0,.002f,.55f*(1-Ease(.65f,2.46f,t)));
                }
                pos.y+=.004f*Mathf.Sin(t*1.54f);
                cam.transform.SetPositionAndRotation(origin+pos,Quaternion.Euler(pitch,yaw+.23f*Mathf.Sin(t),roll));
                int frame=Mathf.Clamp(Mathf.RoundToInt((t-(ward?11.8f:2))*24),0,239);
                for(int i=0;i<2;i++)
                {
                    var k=motion.keys[frame+240*i];
                    arms[i].SetPositionAndRotation(origin+new Vector3(k.x,k.y+(ward?.009f:.003f),k.z),Quaternion.Euler(k.rx,k.ry,k.rz)*basis[i]);
                }
            }
            public IEnumerator Move(float a,float b)
            {
                for(float t=a;t<b;t+=Time.deltaTime){Frame(t);yield return null;}
                Frame(b);
            }
            public IEnumerator Land()
            {
                for(float t=0;t<.19f;t+=Time.deltaTime){
                    card.position=place+Vector3.forward*Mathf.Lerp(0,-.082f,Ease(0,.19f,t));yield return null;
                }
            }
            public void Close()
            {
                if(screen && screen.material==eye)screen.material=previous;
                if(eye)UnityEngine.Object.Destroy(eye);
                if(pulse)UnityEngine.Object.Destroy(pulse);
                if(root){root.SetActive(false);UnityEngine.Object.Destroy(root);}
                if(cam){cam.nearClipPlane=near;cam.farClipPlane=far;cam.fieldOfView=fov;}
                RenderSettings.fog=fog;RenderSettings.fogDensity=density;
            }
        }
    }
}
