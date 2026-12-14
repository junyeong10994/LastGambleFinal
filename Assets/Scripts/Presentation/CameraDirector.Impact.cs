using UnityEngine;
using UnityEngine.UI;

namespace LastGamble.Presentation
{
    public sealed partial class CameraDirector
    {
        internal const float RecoverySeconds = 1.32f;
        internal bool InImpact {get; private set;}
        private float _impactStart;
        private Material _shock, _beforeShock;
        private RawImage _surface;
        private Vector3 _origin;
        private Quaternion _heading;
        private static readonly int Soft = Shader.PropertyToID("_Softness");
        internal float ImpactGain=1f;
        internal void StartImpact()
        {
            EndImpact();
            _origin=transform.position;
            _heading=transform.rotation;
            _impactStart=Time.time;
            InImpact=true;
            var shader=Resources.Load<Shader>("SigilImpact");
            if(shader && shader.isSupported && TryGetComponent(out LowResCamera low) && low.ScreenImage)
            {
                _surface=low.ScreenImage;
                _beforeShock=_surface.material;
                _shock=new Material(shader);
                _surface.material=_shock;
            }
            ApplyImpulse(0);
        }

        private bool _punch;
        private float _beat;
        private Quaternion _baseView;
        internal bool Punching=>_punch;
        internal void Punch()
        {
            if(InImpact || _punch)return;
            _beat=Time.time;
            _baseView=transform.rotation;
            _punch=true;
        }
        private void ResetPunch()
        {
            if(_punch)transform.rotation=_baseView;
            _punch=false;
        }
        private void LateUpdate()
        {
            if(_punch && Time.timeScale!=0)
            {
                float t0=(Time.time-_beat)/.225f;
                if(t0>=1)ResetPunch();
                else
                {
                    float bump=ImpactGain*Mathf.Cos(5.9f*t0)*(1-t0)*(1-t0);
                    transform.rotation=_baseView*Quaternion.Euler(-1.08f*bump,.12f*bump,.37f*bump);
                }
            }
            if(!InImpact || Time.timeScale==0) return;
            float t=Time.time-_impactStart;
            if(t>=RecoverySeconds) EndImpact();
            else ApplyImpulse(t);
        }
        private void ApplyImpulse(float t)
        {
            float decay=1-Mathf.SmoothStep(0,1,t/RecoverySeconds);
            float kick=ImpactGain*Mathf.Exp(-10*t)*(1-Mathf.SmoothStep(0,1,t/.27f));
            float wave=Mathf.Sin(7.3f*t);
            float tilt=kick*2.75f*Mathf.Cos(38*t)+decay*(.98f*wave-.28f);
            var offset=new Vector3(.013f*kick*Mathf.Sin(42*t),-.019f*kick*Mathf.Cos(30*t),-.023f*kick);
            var roll=Quaternion.Euler(-2.25f*kick*Mathf.Cos(35*t)+.35f*decay*wave,
                kick*1.36f*Mathf.Cos(32*t)+decay*.29f*Mathf.Sin(9*t),tilt);
            transform.SetPositionAndRotation(_origin+_heading*offset,_heading*roll);
            if(_shock) _shock.SetFloat(Soft,decay*(.57f+.29f*Mathf.Sin(6*t+.38f))+.21f*kick);
        }
        internal void EndImpact()
        {
            ResetPunch();
            if(!InImpact) return;
            InImpact=false;
            transform.SetPositionAndRotation(_origin,_heading);
            if(_surface && _surface.material==_shock) _surface.material=_beforeShock;
            if(_shock) Destroy(_shock);
            _shock=null;
            _beforeShock=null;
            _surface=null;
        }
    }
}
