using LastGamble.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace LastGamble.Presentation
{
    [DefaultExecutionOrder(155), DisallowMultipleComponent]
    internal sealed class SigilInjuryView : MonoBehaviour
    {
        private const string ResourcesPath = "SigilInjury10/";
        private static readonly int Mask = Shader.PropertyToID("_Mask");
        private static readonly int Tint = Shader.PropertyToID("_Tint");
        private static readonly int Coverage = Shader.PropertyToID("_Coverage");
        private static readonly int Healing = Shader.PropertyToID("_Healing");

        private readonly int[] _lit = new int[2];
        private MaterialPropertyBlock _block;
        private TableView _table;
        private OpponentView _opponent;
        private Shader _shader;
        private SkinnedMeshRenderer _skin, _stains;
        private Material _skinMaterial, _particleMaterial;
        private ParticleSystem _burst;
        private RawImage _edge;
        private Seat? _healing;
        private float _healTime, _hitTime, _edgeTime;
        private bool _ready;
        private float _exitLight = 1f;
        private float _recoveryLeft;

        internal int AcceptedHits { get; private set; }
        internal float Fade => Mathf.SmoothStep(0f,1f,_healTime / .52f);
        internal int Remaining(Seat seat) => _lit[(int)seat];

        private void Awake() => _block = new MaterialPropertyBlock();

        private bool _hp;
        internal void Begin(TableView table, OpponentView opponent, CandleLedger candles,bool hp=false)
        {
            Clear();
            _hp=hp;
            _table = table;
            _opponent = opponent;
            _ready = true;
            _shader = Resources.Load<Shader>(ResourcesPath + "BloodOverlay");
            _lit[(int)Seat.Player] = hp ? 4 : candles.Get(Seat.Player);
            _lit[(int)Seat.Opponent] = hp ? 4 : candles.Get(Seat.Opponent);
            if (Remaining(Seat.Opponent) < SigilMatch.InitialCandles)
                BindSkin();
        }

        internal bool PresentLiveImpact(Seat target, int remaining)
        {
            int index = (int)target;
            if (!_ready || remaining < 0 || !_hp && remaining != _lit[index] - 1)
                return false;
            EndHealing();
            _recoveryLeft = 0f;
            _lit[index] = remaining;
            AcceptedHits++;
            _hitTime = 0f;
            if (target == Seat.Player)
            {
                PulsePlayer(remaining == 0);
                return true;
            }
            if (_opponent == null || !_opponent.SupportsSigilImpact)
                return false;
            if (_opponent.Current != OpponentId.Reaper)
            {
                BindSkin();
                Emit(remaining == 0);
            }
            return true;
        }

        internal bool BeginHealing(Seat actor, CandleView candle)
        {
            if (_hp || !_ready || _healing.HasValue || Remaining(actor) is <= 0 or >= SigilMatch.InitialCandles
                || candle == null || candle.Lit || (actor == Seat.Opponent && (_opponent == null || _opponent.IsDefeatedPose
                    || _opponent.Current is not (OpponentId.Player2 or OpponentId.Player3 or OpponentId.Player4))))
                return false;
            _healing = actor;
            _healTime = 0f;
            if (actor == Seat.Opponent)
                _opponent.Face?.SetCandles(Remaining(actor) + 1);
            return true;
        }

        internal void EndHealing()
        {
            if (_healing == Seat.Opponent && _opponent != null)
                _opponent.Face?.SetCandles(Remaining(Seat.Opponent));
            _healing = null;
            _healTime = 0f;
        }

        internal void PresentRecovery(Seat seat,int restored)
        {
            if (!_ready || !_hp && restored != Remaining(seat) + 1 || restored > SigilMatch.InitialCandles) return;
            EndHealing();
            _lit[(int)seat] = restored;
            if (seat == Seat.Opponent)
            {
                _recoveryLeft = .52f;
                _opponent?.Face?.SetCandles(restored);
            }
        }

        private void PulsePlayer(bool final)
        {
            _edgeTime = final ? .64f : .42f;
            var hands = _table.GetSigilItemHands(out bool visible);
            hands?.PulseInjury(visible,final);
            if (_edge == null)
                _edge = MakeEdge();
            if (_edge != null)
            {
                _edge.gameObject.SetActive(true);
                _edge.color = new Color(1,1,1,.85f);
            }
        }

        private RawImage MakeEdge()
        {
            var texture = Resources.Load<Texture2D>(ResourcesPath + "BloodEdge");
            if (texture == null || Camera.main == null || !Camera.main.TryGetComponent(out LowResCamera output))
                return null;
            var panel = new GameObject("Sigil injury perimeter",typeof(RectTransform),typeof(RawImage));
            var image = panel.GetComponent<RawImage>();
            if (!output.PlacePresentationOverlay(image.rectTransform))
            {
                Destroy(panel);
                return null;
            }
            image.rectTransform.anchorMin = Vector2.zero;
            image.rectTransform.anchorMax = Vector2.one;
            image.rectTransform.offsetMin = image.rectTransform.offsetMax = Vector2.zero;
            image.texture = texture;
            image.raycastTarget = false;
            return image;
        }

        private void BindSkin()
        {
            if (_shader == null || _opponent == null)
                return;
            var source = _opponent.InjurySkin;
            if (source == null || source.sharedMesh == null || source.sharedMesh.subMeshCount != 1)
                return;
            if (_stains != null && source == _skin)
                return;
            ClearSkin();
            string name = _opponent.Current switch
            {
                OpponentId.Player2 => "HousewifeBlood", OpponentId.Player3 => "GangsterBlood",
                OpponentId.Player4 => "BusinessmanBlood", _ => null
            };
            var texture = name != null ? Resources.Load<Texture2D>(ResourcesPath + name) : null;
            if (texture == null)
                return;
            _skin = source;
            var go = new GameObject("Sigil skin and clothing stains");
            go.transform.SetParent(source.transform,false);
            _stains = go.AddComponent<SkinnedMeshRenderer>();
            _stains.sharedMesh = source.sharedMesh;
            _stains.bones = source.bones;
            _stains.rootBone = source.rootBone;
            _stains.localBounds = source.localBounds;
            _stains.quality = source.quality;
            _stains.shadowCastingMode = ShadowCastingMode.Off;
            _stains.receiveShadows = false;
            _stains.lightProbeUsage = LightProbeUsage.Off;
            _skinMaterial = new Material(_shader);
            _skinMaterial.SetTexture(Mask,texture);
            _stains.sharedMaterial = _skinMaterial;
            UpdateSkin();
        }

        private void Emit(bool final)
        {
            Transform head = _opponent.InjuryHead;
            if (_shader == null || head == null)
                return;
            if (_burst == null)
            {
                var texture = Resources.Load<Texture2D>(ResourcesPath + "BloodDrop");
                if (texture == null)
                    return;
                var host = new GameObject("Sigil blood particle pool");
                host.transform.SetParent(transform,false);
                _burst = host.AddComponent<ParticleSystem>();
                _burst.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = _burst.main;
                main.playOnAwake = false;
                main.loop = false;
                main.duration = .45f;
                main.startLifetime = new ParticleSystem.MinMaxCurve(.18f,.34f);
                main.gravityModifier = .38f;
                main.maxParticles = 18;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                var emission = _burst.emission;
                emission.enabled = false;
                var shape = _burst.shape;
                shape.enabled = false;
                var size = _burst.sizeOverLifetime;
                size.enabled = true;
                size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f,1f,1f,.18f));
                var renderer = host.GetComponent<ParticleSystemRenderer>();
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                _particleMaterial = new Material(_shader);
                _particleMaterial.SetTexture(Mask,texture);
                _particleMaterial.SetColor(Tint,new Color(.36f,.047f,.027f,.8f));
                renderer.sharedMaterial = _particleMaterial;
            }
            _burst.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            _burst.Play();
            Vector3 toward = _opponent.transform.forward;
            Vector3 origin = head.position + Vector3.up * .066f + toward * .09f;
            int count = final ? 15 : 10;
            for (int i = 0; i < count; i++)
            {
                float phase = i * 2.39996f;
                float stride = .46f + .13f * (i % 5);
                var particle = new ParticleSystem.EmitParams
                {
                    position = origin + _opponent.transform.right * (.027f * Mathf.Cos(phase)),
                    velocity = toward * (.24f + stride * .25f) + _opponent.transform.right * (.43f * Mathf.Cos(phase))
                        + Vector3.up * (.12f + .22f * Mathf.Sin(phase)),
                    startSize = .009f + (i % 4) * .002f,
                    rotation = phase * Mathf.Rad2Deg
                };
                _burst.Emit(particle,1);
            }
        }

        private void LateUpdate()
        {
            if (!_ready)
                return;
            float dt = Time.deltaTime;
            _hitTime += dt;
            _recoveryLeft = Mathf.Max(0f,_recoveryLeft - dt);
            if (_healing.HasValue)
                _healTime += dt;
            if (_stains != null && (_opponent == null || _skin != _opponent.InjurySkin))
            {
                EndHealing();
                ClearSkin();
            }
            UpdateSkin();
            if (_edge != null && _edge.gameObject.activeSelf)
            {
                _edgeTime = Mathf.Max(0f,_edgeTime - dt);
                _edge.color = new Color(1f,1f,1f,Mathf.SmoothStep(0f,.85f,_edgeTime / .42f));
                if (_edgeTime <= 0f)
                    _edge.gameObject.SetActive(false);
            }
        }

        internal void SetExitDarkness(float darkness) => _exitLight = 1f - Mathf.Clamp01(darkness);

        private void UpdateSkin()
        {
            if (_stains == null || _skin == null)
                return;
            int damage = Mathf.Clamp(SigilMatch.InitialCandles - Remaining(Seat.Opponent),0,4);
            bool recovering = _recoveryLeft > 0f && damage < 4;
            _stains.enabled = (damage > 0 || recovering) && _skin.enabled;
            if (!_stains.enabled)
                return;
            Vector4 amount = Vector4.zero;
            for (int i = 0; i < damage; i++)
                amount[i] = i == damage - 1 ? Mathf.Lerp(.68f,.90f,Mathf.Clamp01(_hitTime/.36f)) : .72f;
            float pulse = _healing == Seat.Opponent ? Mathf.Sin(Fade * Mathf.PI) : 0f;
            if (_healing == Seat.Opponent && damage > 0)
                amount[damage - 1] *= 1f - Fade;
            if (recovering)
            {
                float recovery = Mathf.SmoothStep(0f,1f,_recoveryLeft / .52f);
                amount[damage] = .90f * recovery;
                pulse = Mathf.Sin(recovery * Mathf.PI);
            }
            _block.SetVector(Coverage,amount * _exitLight);
            _block.SetFloat(Healing,pulse);
            _block.SetColor(Tint,Color.Lerp(new Color(.31f,.041f,.027f,.97f),new Color(.20f,.023f,.016f,.95f),
                Mathf.Clamp01(_hitTime * .75f)));
            _stains.SetPropertyBlock(_block);
            if (_stains.sharedMesh == _skin.sharedMesh)
                for (int i = 0; i < _skin.sharedMesh.blendShapeCount; i++)
                    _stains.SetBlendShapeWeight(i,_skin.GetBlendShapeWeight(i));
        }

        private void ClearSkin()
        {
            if (_stains != null)
            {
                _stains.enabled = false;
                Destroy(_stains.gameObject);
            }
            if (_skinMaterial != null)
                Destroy(_skinMaterial);
            _stains = null;
            _skin = null;
            _skinMaterial = null;
        }

        internal void Clear()
        {
            EndHealing();
            _ready = false;
            _exitLight = 1f;
            _recoveryLeft = 0f;
            AcceptedHits = 0;
            if (_edge != null)
                _edge.gameObject.SetActive(false);
            if (_burst != null)
                _burst.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            ClearSkin();
        }

        private void OnDisable() => Clear();

        private void OnDestroy()
        {
            if (_edge != null)
                Destroy(_edge.gameObject);
            if (_particleMaterial != null)
                Destroy(_particleMaterial);
        }
    }
}
