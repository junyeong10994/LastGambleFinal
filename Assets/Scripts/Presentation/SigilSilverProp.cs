using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace LastGamble.Presentation
{
    internal sealed class SigilSilverProp : MonoBehaviour
    {
        internal enum Phase { Idle, Disappear, Empty, Appear }

        private static readonly int Ink = Shader.PropertyToID("_Ink");
        private static readonly int Finish = Shader.PropertyToID("_Finish");
        private static readonly int Veil = Shader.PropertyToID("_Veil");
        private Material[] _finishes;
        private MeshRenderer[] _skins;
        private Transform _model;
        private MaterialPropertyBlock _properties;
        private SigilShadowVeil _shadow;
        private RevolverView _view;
        private Renderer[] _mutedOriginals;
        private SigilMeshyPropPose _approvedPose;
        private Material[] _stockMaterials, _veilMaterials;
        private bool _usingVeilShader;

        internal Transform Grip { get; private set; }
        internal Phase Current { get; private set; }
        internal Transform Surface => _model;
        internal void SetAshState(Phase state,float coverage)
        {
            Current=state;
            Coverage=coverage;
        }
        internal bool Visible => _model != null && _model.gameObject.activeSelf;
        internal float Coverage { get; private set; }
        internal bool UsesApprovedModel => _approvedPose != null;
        internal float HeldBlend { get; private set; }
        internal Transform FlashSocket => _approvedPose?.Flash;

        internal static void Attach(RevolverView view, Transform legacy)
        {
            var veil = Resources.Load<Shader>("SigilMeshyVeil");
            var approved = veil != null && veil.isSupported ? SigilMeshyPropPose.TryAttach(view,legacy) : null;
            if (approved != null)
            {
                var binding = view.gameObject.AddComponent<SigilSilverProp>();
                binding.InitializeApproved(view,approved,veil);
                binding.HideOlderSkins();
                return;
            }

            var asset = Resources.Load<GameObject>("SigilProps173/LongSilverProp");
            var shader = Resources.Load<Shader>("SigilSilver");
            if (asset == null || shader == null || !shader.isSupported) return;
            GameObject instance = Instantiate(asset, legacy, false);
            instance.name = "LongSilverProp173";
            Transform grip = Find(instance.transform,"SilverPalm");
            Transform flash = Find(instance.transform,"SilverFlash");
            if (grip == null || flash == null)
            {
                Destroy(instance);
                return;
            }

            var visual = view.gameObject.AddComponent<SigilSilverProp>();
            visual.Initialize(view,instance.transform,grip,shader);
            visual.HideOlderSkins();
            view.AlignSigilFlash(flash);
        }

        private void HideOlderSkins()
        {
            _mutedOriginals = System.Array.FindAll(_view.GetComponentsInChildren<Renderer>(true),
                skin => !skin.transform.IsChildOf(_model) && skin.transform.parent.name != "Muzzle"
                    && !skin.forceRenderingOff);
            foreach (var skin in _mutedOriginals) skin.forceRenderingOff = true;
        }

        private void InitializeApproved(RevolverView view,SigilMeshyPropPose pose,Shader veil)
        {
            _approvedPose = pose;
            _view = view;
            _model = pose.Model;
            foreach(var child in _model.GetComponentsInChildren<Transform>(true))
                if(child.name=="Arc") child.localPosition=new Vector3(0,.0526f,.004f);
            Grip = pose.Grip;
            _properties = new MaterialPropertyBlock();
            _skins = _model.GetComponentsInChildren<MeshRenderer>(true);
            _stockMaterials = new Material[_skins.Length];
            _veilMaterials = new Material[_skins.Length];
            for (int i = 0; i < _skins.Length; i++)
            {
                Material material = _skins[i].sharedMaterial;
                _stockMaterials[i] = material;
                _veilMaterials[i] = new Material(material) { shader = veil, name = material.name + " (Veil)" };
            }
        }

        internal void FollowHeldPose(float held)
        {
            if (_approvedPose == null) return;
            HeldBlend = held;
            _approvedPose.Apply(held);
        }

        private void Initialize(RevolverView view,Transform model,Transform grip,Shader shader)
        {
            _view = view;
            _model = model;
            Grip = grip;
            _properties = new MaterialPropertyBlock();
            _skins = model.GetComponentsInChildren<MeshRenderer>(true);
            _finishes = new[] {
                Make(shader,"Ash silver",new Color(.55f,.57f,.60f),.73f),
                Make(shader,"Polished edges",new Color(.74f,.76f,.78f),.8f),
                Make(shader,"Dark trim",new Color(.16f,.175f,.195f),.46f),
                Make(shader,"Black grip",new Color(.077f,.080f,.085f),.06f),
                Make(shader,"Grip ridge",new Color(.107f,.113f,.122f),.08f)
            };
            foreach (var skin in _skins)
            {
                string name = skin.sharedMaterial != null ? skin.sharedMaterial.name : "";
                int index = name switch
                {
                    "BrushedEdge" => 1,
                    "Graphite" => 2,
                    "BlackGrip" => 3,
                    "SoftBlack" => 4,
                    _ => 0
                };
                skin.sharedMaterial = _finishes[index];
            }
            SetVeil(0f);
        }

        private static Material Make(Shader shader,string name,Color ink,float finish)
        {
            var material = new Material(shader) { name = "Phase 17.3 " + name };
            material.SetColor(Ink,ink);
            material.SetFloat(Finish,finish);
            return material;
        }

        internal IEnumerator PresentReload(System.Action<Phase> beat)
        {
            if (Current != Phase.Idle || _model == null) yield break;
            _view.SnapToRest();
            bool useAsh = _approvedPose != null && SigilAshEffect.Enabled;
            if (!useAsh) _shadow ??= SigilShadowVeil.Create(transform,polished:true);
            try
            {
                Current = Phase.Disappear;
                beat?.Invoke(Current);
                if (useAsh) yield return SigilAshEffect.For(this).Play(_model,SigilAshEffect.Profile.SharedProp,
                    false,.75f,t => Coverage = t,hideAtEnd:true);
                else yield return VeilOverTime(.64f,false);
                _model.gameObject.SetActive(false);
                Current = Phase.Empty;
                beat?.Invoke(Current);
                yield return WaitUnpaused(.27f);
                Current = Phase.Appear;
                _model.gameObject.SetActive(true);
                beat?.Invoke(Current);
                if (useAsh) yield return SigilAshEffect.For(this).Play(_model,SigilAshEffect.Profile.SharedProp,
                    true,.80f,t => Coverage = 1f - t);
                else yield return VeilOverTime(.71f,true);
            }
            finally
            {
                ResetPresentation();
            }
        }

        private IEnumerator VeilOverTime(float duration,bool returnToFelt)
        {
            for (float elapsed = 0f; elapsed < duration;)
            {
                if (Time.timeScale > 0f)
                {
                    elapsed += Time.deltaTime;
                    float t = Mathf.Clamp01(elapsed / duration);
                    float e = Mathf.SmoothStep(0f,1f,t);
                    SetVeil(returnToFelt ? 1f - e : e);
                    // The envelope is centered over the physical game prop.
                    _shadow.Sample(_view.transform.position + Vector3.up * .008f
                        + _view.transform.forward * .036f,t,!returnToFelt,1.55f);
                }
                yield return null;
            }
            while (Time.timeScale == 0f) yield return null;
            SetVeil(returnToFelt ? 0f : 1f);
            _shadow.Hide();
        }

        private static IEnumerator WaitUnpaused(float duration)
        {
            float time = 0f;
            while (time < duration || Time.timeScale == 0f)
            {
                if (Time.timeScale > 0f) time += Time.deltaTime;
                yield return null;
            }
        }

        private void SetVeil(float value)
        {
            Coverage = value;
            _properties.SetFloat(Veil,value);
            bool switchShader = _approvedPose != null && (value > .001f) != _usingVeilShader;
            if (switchShader) _usingVeilShader = value > .001f;
            for (int i = 0; i < _skins.Length; i++)
            {
                var skin = _skins[i];
                if (switchShader)
                    skin.sharedMaterial = _usingVeilShader ? _veilMaterials[i] : _stockMaterials[i];
                skin.SetPropertyBlock(_properties);
                skin.shadowCastingMode = value > .07f ? ShadowCastingMode.Off : ShadowCastingMode.On;
            }
        }

        internal void AwaitFirstWinner()
        {
            ResetPresentation();
            if (_model != null) _model.gameObject.SetActive(false);
        }

        internal IEnumerator PresentFirstWinner()
        {
            if (_model == null) yield break;
            _view.SnapToRest();
            Current = Phase.Appear;
            _model.gameObject.SetActive(true);
            try
            {
                yield return SigilAshEffect.For(this).Play(_model,SigilAshEffect.Profile.SharedProp,
                    true,.86f,t => Coverage=1f-t);
            }
            finally { ResetPresentation(); }
        }

        internal void ResetPresentation()
        {
            Current = Phase.Idle;
            if (TryGetComponent(out SigilAshEffect ash)) ash.ResetEffect();
            if (_model != null)
            {
                FollowHeldPose(0f);
                _model.gameObject.SetActive(true);
                SetVeil(0f);
            }
            if (_shadow != null) _shadow.Hide();
        }

        private void OnDisable() => ResetPresentation();

        private void OnDestroy()
        {
            if (_mutedOriginals != null)
                foreach (var skin in _mutedOriginals)
                    if (skin != null) skin.forceRenderingOff = false;
            if (_finishes != null)
                foreach (var material in _finishes) Destroy(material);
            if (_veilMaterials != null)
                foreach (var material in _veilMaterials) Destroy(material);
        }

        private static Transform Find(Transform parent,string name) =>
            System.Array.Find(parent.GetComponentsInChildren<Transform>(true), t => t.name == name);
    }
}

