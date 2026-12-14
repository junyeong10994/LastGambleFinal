using UnityEngine;
using UnityEngine.Rendering;

namespace LastGamble.Presentation
{
    internal sealed partial class FateStage
    {
        internal int Failures {get;private set;}
        internal bool Broken {get;private set;}
        internal int Debris=>splinters?splinters.childCount:0;
        private float failedAt;
        private ParticleSystem cinders;
        private GameObject fissure;
        private Transform splinters;
        private Material fracture,glass,ivory,plume;
        private Mesh chip,panel;
        private AudioClip snap;
        private void ResetEffects()
        {
            lastStage=match.CurseStage;rising=false;surgeAt=-5;Surges=0;
            Failures=0;Broken=false;cinders=null;fissure=null;splinters=null;
        }
        private void ReleaseEffects()
        {
            Destroy(panel);Destroy(chip);Destroy(fracture);Destroy(plume);Destroy(glass);Destroy(ivory);
        }
        // Unequal front, back and rim facets catch the existing light as each shard turns.
        private static Mesh Flake194()
        {
            var mesh=new Mesh{name="Spalled glass"};
            var shape=new[]{new Vector3(-1,-.58f,0),new Vector3(-.44f,.77f,.15f),
                new Vector3(.9f,.34f,0),new Vector3(.52f,-.23f,-.06f),
                new Vector3(-.81f,-.49f,.27f),new Vector3(-.4f,.64f,.34f),
                new Vector3(.8f,.31f,.25f),new Vector3(.47f,-.15f,.23f)};
            var tris=new[]{0,1,2,0,2,3,4,6,5,4,7,6,0,4,5,0,5,1,1,5,6,1,6,2,2,6,7,2,7,3,3,7,4,3,4,0};
            mesh.vertices=System.Array.ConvertAll(tris,i=>shape[i]);
            for(int i=0;i<tris.Length;i++)tris[i]=i;
            mesh.triangles=tris;mesh.RecalculateNormals();return mesh;
        }
        private Transform ruin194;
        private float nextCoal;
        private void Rim194(Transform root,Transform crt)
        {
            var rim=new GameObject("Split bezel").transform;
            rim.SetParent(root,false);
            rim.SetPositionAndRotation(crt.position,crt.rotation);
            for(int j=0;j<24;j++){
                float a=2*Mathf.PI*j/24, x=Mathf.Cos(a),y=Mathf.Sin(a);
                float k=1/Mathf.Max(Mathf.Abs(x),Mathf.Abs(y));
                bool side=Mathf.Abs(x)>.705f;
                bool shell=j==1 || j==2 || j==15 || j==16 || j==21;
                var tooth=Part(rim,"Edge",chip,shell?ivory:glass);
                tooth.localPosition=new Vector3(x*k*(shell?.352f:.29f),y*k*(shell?.211f:.162f),-.012f-.044f*Rand());
                tooth.localRotation=Quaternion.Euler(16+j%4*9,18-j%5*10,(side?90:0)+31*Rand());
                tooth.localScale=new Vector3(.034f+.039f*Rand(),.017f+.038f*Rand(),shell?.16f:.044f);
            }
        }
        private static Transform Part(Transform parent,string id,Mesh mesh,Material mat)
        {
            var g=new GameObject(id);
            g.transform.SetParent(parent,false);
            g.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r=g.AddComponent<MeshRenderer>();r.sharedMaterial=mat;
            r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
            return g.transform;
        }
        private void Fracture(ScreenUnit u)
        {
            if(Failures==0){Failures++;failedAt=Time.time;}
            float t=Time.time-failedAt;
            if(t<.31f)return;
            Transform art=u.lamp.transform.parent,anchor=art.parent;
            var crt=anchor.Find("Telemetry");
            if(!Broken && !fissure)
            {
                if(!panel)
                {
                    panel=new Mesh{name="Break surface"};
                    panel.vertices=new[]{new Vector3(-1,-1),new Vector3(-1,1),new Vector3(1,1),new Vector3(1,-1)};
                    panel.uv=new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right};
                    panel.triangles=new[]{0,1,2,2,3,0};
                    fracture=new Material(Resources.Load<Shader>("Polish194/Crazing"));
                    snap=Resources.Load<AudioClip>("Polish194/Riven");
                    plume=new Material(Resources.Load<Shader>("Fate1821/Cinders"));
                }
                
                var plate=Part(anchor,"Fault lines",panel,fracture);
                plate.SetPositionAndRotation(crt.position-crt.forward*.002f,crt.rotation);
                plate.localScale=new Vector3(.30f,.169f,1);fissure=plate.gameObject;
            }
            if(t<.95f)
            {
                fracture.SetColor("_BaseColor",new Color(1,1,1,(t-.31f)/.64f));
                return;
            }
            if(!Broken)
            {
                Broken=true; sound?.FateSound(snap,.63f);
                art.gameObject.SetActive(false);crt.gameObject.SetActive(false);fissure.SetActive(false);
                ruin194=Instantiate(Resources.Load<GameObject>("Polish194/Ruin194"),anchor,false).transform;
                if(!chip){
                    chip=Flake194();
                    Material Tint(Color tint){
                        var mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));
                        mat.color=tint;mat.EnableKeyword("_EMISSION");mat.SetColor("_EmissionColor",tint*.52f);return mat;
                    }
                    glass=Tint(new Color(.44f,.69f,.71f));ivory=Tint(new Color(.76f,.54f,.31f));
                }
                Rim194(ruin194,crt);
                splinters=new GameObject("Scatter").transform;splinters.SetParent(anchor,false);
                splinters.localPosition=crt.localPosition;
                for(int j=0;j<32;j++)Part(splinters,"Chip",chip,j%4==0?ivory:glass);
                cinders=Instantiate(mist,rack.transform);
                cinders.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
                var main=cinders.main;main.maxParticles=84;
                cinders.GetComponent<ParticleSystemRenderer>().sharedMaterial=plume;
                cinders.Play();
                for(int j=0;j<68;j++){
                    bool hot=j<34,ash=j>52;
                    cinders.Emit(new ParticleSystem.EmitParams{
                        position=crt.position-crt.forward*.017f+crt.right*(Rand()-.5f)*.112f,
                        startColor=hot?new Color(1,.68f,.21f,1):ash?new Color(.42f,.39f,.4f,.86f):new Color(.017f,.012f,.027f,.96f),
                        startSize=hot?.033f:ash?.012f:.079f+.056f*Rand(),
                        startLifetime=hot?.13f+.19f*Rand():.53f+.45f*Rand(),
                        velocity=(crt.right*(Rand()-.5f)+Vector3.up*Rand()-crt.forward*.23f)*(hot?.85f:.23f)
                    },1);
                }
            }
            float dt=t-.95f;
            if(cinders && Time.time>=nextCoal){
                nextCoal=Time.time+.091f;
                cinders.Emit(new ParticleSystem.EmitParams{
                    position=crt.position-crt.forward*.02f+crt.right*(Rand()-.5f)*.072f,
                    startColor=new Color(.024f,.021f,.03f,.8f),startSize=.093f+Rand()*.042f,
                    startLifetime=1.04f,velocity=Vector3.up*.174f+crt.right*(Rand()-.5f)*.12f
                },1);
            }
            if(!splinters)return;
            ruin194.localRotation=Quaternion.Euler(0,-4*Mathf.SmoothStep(0,1,dt*4),-6*Mathf.Sin(26*dt)*Mathf.Exp(-6*dt));
            if(dt>1.25f){
                Destroy(splinters.gameObject);Destroy(fissure);return;
            }
            for(int j=0;j<splinters.childCount;j++)
            {
                var piece=splinters.GetChild(j);
                float a=j*2.39996f,x=Mathf.Cos(a),y=Mathf.Sin(a);
                piece.localPosition=new Vector3(x*(.18f+(.26f+j%4*.101f)*dt),Mathf.Max(-.38f,.08f*y+(.84f+.73f*y)*dt-3.15f*dt*dt),-.04f-(.28f+.093f*(j%4))*dt);
                piece.localRotation=Quaternion.Euler(j*34+dt*403,dt*(260+j*19),a*57+dt*97);
                piece.localScale=new Vector3(1,.52f+.14f*(j%3),1)*((j%4==0?.087f:.034f+.009f*(j%3))*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.65f,1.18f,dt))));
            }
        }
    }
}
