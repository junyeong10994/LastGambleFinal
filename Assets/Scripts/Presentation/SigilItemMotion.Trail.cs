using LastGamble.Core;
using UnityEngine;
namespace LastGamble.Presentation
{
    internal sealed partial class SigilItemMotion
    {
        private Material _softSmoke;
        private float _breathAt;
        private Vector3 _breathOrigin;
        private bool StagedSmoke => _stage!=null && LastGamble.Game.LaunchOptions.CurrentStage;

        // One emitter per action. The parent outlives the ash renderers and already follows pause.
        private void PrepareTrail()
        {
            _breathAt=0;
            _breathOrigin=Vector3.zero;
            if(Actor==Seat.Player)
            {
                var wisps=Resources.Load<Shader>("SigilWisps");
                if(wisps && wisps.isSupported)
                {
                    _softSmoke=new Material(wisps);
                    _smoke.GetComponent<ParticleSystemRenderer>().sharedMaterial=_softSmoke;
                }
            }
            var main=_smoke.main;
            main.maxParticles=64;
            main.gravityModifier=-.0035f;
            main.duration=6.5f;
            var noise=_smoke.noise;
            noise.enabled=true;
            noise.quality=ParticleSystemNoiseQuality.Medium;
            noise.strength=Actor==Seat.Player ? .011f : .019f;
            noise.frequency=1.6f;
            noise.scrollSpeed=.28f;
            noise.damping=false;
            var colour=_smoke.colorOverLifetime;
            var fade=new Gradient();
            fade.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
                new[]{new GradientAlphaKey(Actor==Seat.Player ? .38f : 0,0),new GradientAlphaKey(.92f,.10f),
                      new GradientAlphaKey(.46f,.46f),new GradientAlphaKey(0,1)});
            colour.color=fade;
            var size=_smoke.sizeOverLifetime;
            size.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.EaseInOut(0,.58f,1,2.8f));
        }
        private void Trail()
        {
            bool player=Actor==Seat.Player;
            float f=Elapsed*30;
            if(f<96) return;
            float swirl=Mathf.Sin(Elapsed*16);
            void Puff(Vector3 pos, Vector3 speed, float width,float lifetime,float alpha)
            {
                _smoke.Emit(new ParticleSystem.EmitParams {
                    position=pos, velocity=speed, startSize=width*(1+.12f*swirl),
                    startLifetime=lifetime,rotation=Elapsed*193,
                    startColor=new Color(.72f,.71f,.69f,alpha)
                },1);
            }
            if(f<(player ? 121 : 126) && Elapsed>=_nextSmoke)
            {
                _nextSmoke=Elapsed+.033f;
                if(player)
                {
                    float wave=Mathf.Sin(f*.28f);
                    float eddy=Mathf.Cos(f*2.39f);
                    float alpha=.32f*Mathf.Clamp01((121-f)*.25f);
                    Puff(_tip.position,new Vector3(.007f+.013f*wave+.007f*eddy,.069f+.012f*eddy,.038f),
                        .016f,.84f,alpha);
                    Puff(_tip.position,new Vector3(.006f+.009f*wave-.014f*eddy,.074f,.044f+.011f*eddy),
                        .013f,.70f,alpha*.63f);
                }
                else Puff(_tip.position,new Vector3(.014f+.022f*swirl,.106f,-.014f),.023f,.94f,.52f);
            }
            // Lock to the animated filter end before the hand carries it away.
            if(f<=117 || _breathOrigin==Vector3.zero)
                _breathOrigin=_filter.bounds.center+(_filter.bounds.center-_tip.position).normalized*.011f;
            if(f>=115 && f<128 && Elapsed>=_breathAt)
            {
                _breathAt=Elapsed+.030f;
                float u=(f-115)/13;
                Puff(_breathOrigin,new Vector3(-.086f+.035f*swirl,.061f+.038f*u,(player ? .24f:-.27f)*(1-.32f*u)),
                    player ? .036f:.073f,1.32f,(player ? .21f:.42f)*(1-.56f*u));
            }
        }
    }
}
