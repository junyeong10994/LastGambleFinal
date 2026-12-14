using UnityEngine;

namespace LastGamble.Presentation
{
    internal sealed partial class FateStage
    {
        private readonly Vector3[] strandPoints=new Vector3[33];
        private int lastStage;
        private bool rising;
        private float surgeAt;
        internal int Surges {get;private set;}
        private void Omen(int stage)
        {
            if(stage>lastStage)rising=true;
            lastStage=stage;
            if(!silver || !silver.Visible || silver.Coverage>=.75f || (!dark && stage==0))
            {
                foreach(var l in strands)if(l.enabled)l.enabled=false;
                if(mist.particleCount>0)mist.Clear();
                return;
            }
            if(rising && !dark)
            {
                rising=false;surgeAt=Time.time;Surges++;
                sound?.FateSound(surge,.20f+.036f*stage);
            }
            float t=Time.time, rise=dark?0:Mathf.Clamp01(1-(t-surgeAt)/.85f);
            float pulse=Mathf.Clamp01(1-(t-flare)/.25f);
            float strength=(1-Mathf.SmoothStep(0,1,silver.Coverage/.75f));
            var lo=silver.Grip.position;
            var hi=silver.FlashSocket?silver.FlashSocket.position:lo+Vector3.up*.15f;
            // Extend the silhouette at both ends without enlarging the prop.
            var axis=(hi-lo).normalized;
            lo-=axis*.054f;hi+=axis*.014f;
            Vector3 right=Vector3.Cross(axis,Mathf.Abs(axis.y)<.92f?Vector3.up:Vector3.right).normalized;
            Vector3 up=Vector3.Cross(right,axis);
            float beat=.84f+.16f*Mathf.Sin(t*(2.2f+.35f*stage));
            for(int j=0;j<strands.Length;j++)
            {
                var line=strands[j];
                line.enabled=j<(dark?6:stage+1+(rise>.32f?2:0));
                if(!line.enabled)continue;
                float a=j*2.4f+t*(dark?-2.3f:1.25f+.34f*stage)*(j%3==2?-.7f:1);
                float gain=beat*(1+rise*.55f+.63f*pulse);
                line.widthMultiplier=strength*(dark?(j%2==0?.027f:.013f):(.008f+.0038f*stage)*gain);
                lampBlock.Clear();
                lampBlock.SetColor("_BaseColor",dark?new Color(.012f,.003f,.02f):
                    new Color(.61f+.32f*stage,.012f,.022f)*gain);
                line.SetPropertyBlock(lampBlock);
                for(int k=0;k<=32;k++)
                {
                    float x=k/32f, ang=a+x*(dark?7.5f:4+stage)+.41f*Mathf.Sin(14*x+a);
                    float r=.024f+.012f*Mathf.Sin(x*8-a)+.012f*Mathf.Sin(Mathf.PI*x)+.018f*rise;
                    Vector3 offset=r*(Mathf.Cos(ang)*right+Mathf.Sin(ang)*up);
                    if(dark)offset+=Vector3.up*x*x*(.044f+.035f*Mathf.Sin(a+4*x));
                    strandPoints[k]=Vector3.Lerp(lo,hi,x)+offset;
                }
                line.SetPositions(strandPoints);
            }
            carry+=Mathf.Min(Time.deltaTime,.06f)*strength*(dark?104:10+16*stage)*(1+rise*1.55f+pulse);
            while(carry>=1)
            {
                carry--;
                float a=Rand()*6.283f,x=Rand();
                bool dust=Rand()<.36f;
                Vector3 off=right*Mathf.Cos(a)+up*Mathf.Sin(a);
                var tone=dark?(dust?new Color(.46f,.39f,.57f,.73f):new Color(.006f,.002f,.012f,.97f)):
                    (dust?new Color(1,.21f,.07f,.93f):new Color(.53f+stage*.11f,.008f,.018f,.26f+.1f*stage));
                mist.Emit(new ParticleSystem.EmitParams{
                    position=Vector3.Lerp(lo,hi,x)+off*(.016f+Rand()*.025f),
                    velocity=Vector3.Cross(axis,off)*.065f+Vector3.up*(.032f+Rand()*(dust?.19f:.083f))+off*(pulse+rise)*.13f,
                    startColor=tone,startSize=dust?.008f+.008f*Rand():(dark?.076f:.041f)+Rand()*.023f,
                    startLifetime=.28f+Rand()*(dark?.54f:.32f+.055f*stage)},1);
            }
        }
    }
}
