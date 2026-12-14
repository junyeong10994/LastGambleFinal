using System;
using System.Collections;
using UnityEngine;

namespace LastGamble.Presentation
{
    public sealed class RevolverView : MonoBehaviour
    {
        public const int Chambers = 6;

        private const float ChamberStep = 60f;

        private Transform _model;
        private Transform _drum;
        private Transform _hammer;
        private Transform _muzzle;
        private Light _flashLight;
        private Transform _flash;
        private readonly GameObject[] _rounds = new GameObject[Chambers];
        private Vector3 _restPosition;
        private Quaternion _restRotation;
        private float _drumAngle;
        private Vector3 _originalMuzzle, _sigilMuzzle;
        private bool _hasSigilMuzzle;

        internal void AlignSigilFlash(Transform socket)
        {
            _sigilMuzzle = _model.InverseTransformPoint(socket.position);
            _hasSigilMuzzle = true;
            UseSigilFlashAnchor(true);
        }

        internal void UseSigilFlashAnchor(bool active)
        {
            _muzzle.localPosition = active && _hasSigilMuzzle ? _sigilMuzzle : _originalMuzzle;
        }

        public Vector3 MuzzlePosition => _muzzle.position;

        public Transform Drum => _drum;

        internal Transform RecoilVisual => _model;
        internal Quaternion RestRotation => _restRotation;
        internal Vector3 RestPosition => _restPosition;

        public static RevolverView Create(Transform parent, Func<Color, float, Material> tint, Material flame)
        {
            var root = new GameObject("Revolver");
            root.transform.SetParent(parent, false);
            var view = root.AddComponent<RevolverView>();
            view.Build(tint, flame);
            return view;
        }

        private void Build(Func<Color, float, Material> tint, Material flame)
        {
            Material steel = tint(new Color(0.17f, 0.17f, 0.18f), 0.62f);
            Material dark = tint(new Color(0.07f, 0.07f, 0.075f), 0.4f);
            Material grip = tint(new Color(0.27f, 0.14f, 0.07f), 0.3f);
            Material brass = tint(new Color(0.72f, 0.56f, 0.26f), 0.75f);
            Material copper = tint(new Color(0.62f, 0.33f, 0.2f), 0.6f);

            _model = new GameObject("Model").transform;
            _model.SetParent(transform, false);
            _model.localScale = Vector3.one * 1.25f;

            Part(PrimitiveType.Cylinder, _model, new Vector3(0f, 0.013f, 0.078f), new Vector3(0.017f, 0.052f, 0.017f), Quaternion.Euler(90f, 0f, 0f), steel);
            Part(PrimitiveType.Cylinder, _model, new Vector3(0f, 0.013f, 0.131f), new Vector3(0.011f, 0.002f, 0.011f), Quaternion.Euler(90f, 0f, 0f), dark);
            Part(PrimitiveType.Cube, _model, new Vector3(0f, 0.023f, 0.078f), new Vector3(0.007f, 0.006f, 0.104f), Quaternion.identity, steel);
            Part(PrimitiveType.Cube, _model, new Vector3(0f, 0.028f, 0.124f), new Vector3(0.003f, 0.007f, 0.004f), Quaternion.identity, steel);
            Part(PrimitiveType.Cylinder, _model, new Vector3(0f, -0.001f, 0.06f), new Vector3(0.008f, 0.03f, 0.008f), Quaternion.Euler(90f, 0f, 0f), steel);

            Part(PrimitiveType.Cube, _model, new Vector3(0f, 0.025f, 0.0f), new Vector3(0.02f, 0.008f, 0.056f), Quaternion.identity, steel);
            Part(PrimitiveType.Cube, _model, new Vector3(0f, -0.016f, 0.0f), new Vector3(0.02f, 0.008f, 0.056f), Quaternion.identity, steel);
            Part(PrimitiveType.Cube, _model, new Vector3(0f, 0.004f, -0.03f), new Vector3(0.02f, 0.046f, 0.012f), Quaternion.identity, steel);

            _drum = new GameObject("Drum").transform;
            _drum.SetParent(_model, false);
            _drum.localPosition = new Vector3(0f, 0.004f, 0.0f);
            Part(PrimitiveType.Cylinder, _drum, Vector3.zero, new Vector3(0.038f, 0.022f, 0.038f), Quaternion.Euler(90f, 0f, 0f), steel);
            for (int i = 0; i < Chambers; i++)
            {
                Vector2 offset = ChamberOffset(i) * 0.0115f;
                Part(PrimitiveType.Cylinder, _drum, new Vector3(offset.x, offset.y, 0.0222f), new Vector3(0.0085f, 0.0008f, 0.0085f), Quaternion.Euler(90f, 0f, 0f), dark);
                Part(PrimitiveType.Cylinder, _drum, new Vector3(offset.x, offset.y, -0.0222f), new Vector3(0.0085f, 0.0008f, 0.0085f), Quaternion.Euler(90f, 0f, 0f), dark);
                var round = new GameObject("Round" + i);
                round.transform.SetParent(_drum, false);
                Part(PrimitiveType.Cylinder, round.transform, new Vector3(offset.x, offset.y, -0.0228f), new Vector3(0.0092f, 0.0012f, 0.0092f), Quaternion.Euler(90f, 0f, 0f), brass);
                Part(PrimitiveType.Sphere, round.transform, new Vector3(offset.x, offset.y, 0.0225f), new Vector3(0.0072f, 0.0072f, 0.004f), Quaternion.identity, copper);
                round.SetActive(false);
                _rounds[i] = round;
            }

            _hammer = new GameObject("Hammer").transform;
            _hammer.SetParent(_model, false);
            _hammer.localPosition = new Vector3(0f, 0.022f, -0.035f);
            Part(PrimitiveType.Cube, _hammer, new Vector3(0f, 0.006f, -0.002f), new Vector3(0.006f, 0.014f, 0.008f), Quaternion.identity, dark);

            Part(PrimitiveType.Cube, _model, new Vector3(0f, -0.04f, -0.046f), new Vector3(0.021f, 0.062f, 0.027f), Quaternion.Euler(-18f, 0f, 0f), grip);
            Part(PrimitiveType.Cube, _model, new Vector3(0f, -0.026f, -0.008f), new Vector3(0.004f, 0.016f, 0.004f), Quaternion.Euler(12f, 0f, 0f), dark);
            Part(PrimitiveType.Cube, _model, new Vector3(0f, -0.037f, -0.004f), new Vector3(0.004f, 0.003f, 0.032f), Quaternion.identity, steel);
            Part(PrimitiveType.Cube, _model, new Vector3(0f, -0.029f, 0.011f), new Vector3(0.004f, 0.017f, 0.003f), Quaternion.identity, steel);

            _muzzle = new GameObject("Muzzle").transform;
            _muzzle.SetParent(_model, false);
            _muzzle.localPosition = _originalMuzzle = new Vector3(0f, 0.013f, 0.136f);
            _flash = Part(PrimitiveType.Sphere, _muzzle, new Vector3(0f, 0f, 0.012f), new Vector3(0.03f, 0.03f, 0.05f), Quaternion.identity, flame).transform;
            _flash.gameObject.SetActive(false);
            _flashLight = _muzzle.gameObject.AddComponent<Light>();
            _flashLight.type = LightType.Point;
            _flashLight.color = new Color(1f, 0.78f, 0.45f);
            _flashLight.range = 2.2f;
            _flashLight.intensity = 0f;
            _flashLight.shadows = LightShadows.None;
        }

        private static Vector2 ChamberOffset(int index)
        {
            float angle = (90f - index * ChamberStep) * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        }


        public void SetRest(Vector3 position, Quaternion rotation)
        {
            _restPosition = position;
            _restRotation = rotation;
        }

        internal bool IsAtRest => (transform.position - _restPosition).sqrMagnitude < .000001f
            && Quaternion.Angle(transform.rotation,_restRotation) < .1f
            && (transform.localScale - Vector3.one).sqrMagnitude < .000001f;

        public void SnapToRest()
        {
            GetComponent<StagePulse>()?.End();
            transform.SetPositionAndRotation(_restPosition, _restRotation);
            transform.localScale = Vector3.one;
            _flash.gameObject.SetActive(false);
            _flashLight.intensity = 0f;
            _model.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            ClearRounds();
            SetDrumAngle(0f);
            _hammer.localRotation = Quaternion.identity;
            GetComponent<SigilSilverProp>()?.FollowHeldPose(0f);
        }

        public IEnumerator RaiseAndAim(Vector3 position, Vector3 target, float duration, float scale = 1f, bool staged = false)
        {
            Quaternion aim = Quaternion.LookRotation(target - position, Vector3.up);
            Vector3 lift = Vector3.Lerp(transform.position, position, 0.5f) + Vector3.up * (staged ? .087f : .12f);
            Vector3 start = transform.position;
            Quaternion startRotation = transform.rotation;
            Vector3 startScale = transform.localScale;
            var appearance = GetComponent<SigilSilverProp>();
            yield return Animate(duration, k =>
            {
                float e = Smooth(k);
                Vector3 a = Vector3.Lerp(start, lift, e);
                Vector3 b = Vector3.Lerp(lift, position, e);
                float turn = staged ? Smooth(Mathf.InverseLerp(.06f, .93f, k)) : e;
                transform.SetPositionAndRotation(Vector3.Lerp(a, b, e), Quaternion.Slerp(startRotation, aim, turn));
                transform.localScale = Vector3.Lerp(startScale, Vector3.one * scale, e);
                appearance?.FollowHeldPose(turn);
            });
        }

        public IEnumerator Lower(float duration)
        {
            Vector3 start = transform.position;
            Quaternion startRotation = transform.rotation;
            Vector3 startScale = transform.localScale;
            var appearance = GetComponent<SigilSilverProp>();
            float heldBlend = appearance?.HeldBlend ?? 0f;
            yield return Animate(duration, k =>
            {
                float e = Smooth(k);
                transform.SetPositionAndRotation(Vector3.Lerp(start, _restPosition, e), Quaternion.Slerp(startRotation, _restRotation, e));
                transform.localScale = Vector3.Lerp(startScale, Vector3.one, e);
                appearance?.FollowHeldPose(heldBlend * (1f - e));
            });

            ClearRounds();
            _hammer.localRotation = Quaternion.identity;
        }


        public Vector3 GetChamberPosition(int index)
        {
            Vector2 offset = ChamberOffset(index) * 0.0115f;
            return _drum.TransformPoint(new Vector3(offset.x, offset.y, -0.03f));
        }

        public void ShowRound(int index)
        {
            if (index >= 0 && index < Chambers)
            {
                _rounds[index].SetActive(true);
            }
        }

        public void ClearRounds()
        {
            foreach (GameObject round in _rounds)
            {
                if (round != null)
                {
                    round.SetActive(false);
                }
            }
        }

        public IEnumerator Spin(float duration, int startChamber)
        {
            float from = _drumAngle;
            float target = startChamber * ChamberStep;
            float to = target + 360f * (3 + Mathf.CeilToInt((from - target) / 360f));
            yield return Animate(duration, k =>
            {
                float e = 1f - Mathf.Pow(1f - k, 3f);
                SetDrumAngle(Mathf.Lerp(from, to, e));
            });

            SetDrumAngle(target);
        }

        public IEnumerator Cock(float duration)
        {
            Quaternion from = _hammer.localRotation;
            Quaternion to = Quaternion.Euler(-38f, 0f, 0f);
            yield return Animate(duration, k => _hammer.localRotation = Quaternion.Slerp(from, to, Smooth(k)));
        }

        public IEnumerator Fire(bool live, int chamber,bool softerFlash = false)
        {
            _hammer.localRotation = Quaternion.identity;
            if(LastGamble.Game.LaunchOptions.CurrentStage &&
               TryGetComponent(out SigilPropInteraction motion) && motion.Raised && motion.AshReady && motion.Arc)
            {
                if(live)
                {
                    if(chamber>=0 && chamber<Chambers)_rounds[chamber].SetActive(false);
                    if(motion.PlayerHolding && Camera.main && Camera.main.TryGetComponent(out CameraDirector director))
                        director.Punch();
                    var pulse=GetComponent<StagePulse>() ?? gameObject.AddComponent<StagePulse>();
                    pulse.Begin(_flash,_flashLight,GetComponent<SigilSilverProp>().FlashSocket);
                    try { yield return Animate(.39f, _=>{}); }
                    finally { if(pulse)pulse.End(); }
                }
                else yield return Animate(.12f,_=>{});
                yield return AdvanceChamber(.18f);
                yield break;
            }
            if (!live)
            {
                yield return Animate(0.12f, k => _model.localRotation = Quaternion.Euler(-2f * Mathf.Sin(k * Mathf.PI), 0f, 0f));
                yield return AdvanceChamber(0.18f);
                yield break;
            }

            if (chamber >= 0 && chamber < Chambers)
            {
                _rounds[chamber].SetActive(false);
            }

            if (softerFlash && _hasSigilMuzzle)
            {
                yield return SigilFlash();
                yield return AdvanceChamber(.18f);
                yield break;
            }

            _flash.localScale = softerFlash ? new Vector3(.018f,.018f,.034f) : new Vector3(.03f,.03f,.05f);
            _flashLight.range = softerFlash ? 1.19f : 2.2f;
            float peak = softerFlash ? 2.65f : 9f;
            _flash.gameObject.SetActive(true);
            _flashLight.intensity = peak;
            Vector3 basePosition = _model.localPosition;
            yield return Animate(0.07f, k =>
            {
                if (softerFlash) _flashLight.intensity = peak * Mathf.Lerp(1f,.20f,k);
                _model.localRotation = Quaternion.Euler(-28f * k, 0f, 0f);
                _model.localPosition = basePosition + new Vector3(0f, 0.01f * k, -0.035f * k);
            });

            _flash.gameObject.SetActive(false);
            yield return Animate(0.32f, k =>
            {
                float e = Smooth(k);
                float tail = softerFlash ? Mathf.Clamp01(1f-k*2.9f)*.20f : (1f-k)*(1f-k);
                _flashLight.intensity = peak*tail;
                _model.localRotation = Quaternion.Euler(-28f * (1f - e), 0f, 0f);
                _model.localPosition = basePosition + new Vector3(0f, 0.01f * (1f - e), -0.035f * (1f - e));
            });

            _flashLight.intensity = 0f;
            _model.localRotation = Quaternion.identity;
            _model.localPosition = basePosition;
            yield return AdvanceChamber(0.18f);
        }

        private IEnumerator SigilFlash()
        {
            const float glow = .108f;
            Vector3 rest = _model.localPosition;
            _flashLight.range = 1.28f;
            _flash.gameObject.SetActive(true);
            try
            {
                yield return Animate(.39f, k =>
                {
                    float time = k * .39f;
                    float light = Mathf.Clamp01(1f - time / glow);
                    _flashLight.intensity = 3.25f * light * light;
                    _flash.gameObject.SetActive(time < .075f);
                    _flash.localScale = Vector3.Lerp(new Vector3(.010f,.010f,.022f),
                        new Vector3(.027f,.022f,.066f), light);
                    float recoil = time < .065f
                        ? Smooth(time / .065f) : 1f - Smooth((time - .065f) / .325f);
                    _model.SetLocalPositionAndRotation(rest + new Vector3(0f,.010f,-.033f) * recoil,
                        Quaternion.Euler(-25f * recoil,0f,0f));
                });
            }
            finally
            {
                _flash.gameObject.SetActive(false);
                _flashLight.intensity = 0f;
                _model.SetLocalPositionAndRotation(rest,Quaternion.identity);
            }
        }

        private IEnumerator AdvanceChamber(float duration)
        {
            float from = _drumAngle;
            float to = from + ChamberStep;
            yield return Animate(duration, k => SetDrumAngle(Mathf.Lerp(from, to, Smooth(k))));
            SetDrumAngle(to);
        }

        private void SetDrumAngle(float angle)
        {
            _drumAngle = angle;
            _drum.localRotation = Quaternion.Euler(0f, 0f, angle);
        }


        private static IEnumerator Animate(float duration, Action<float> apply)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                apply(Mathf.Clamp01(elapsed / duration));
                yield return null;
            }

            apply(1f);
        }

        private static float Smooth(float k)
        {
            return k * k * (3f - 2f * k);
        }

        private static GameObject Part(PrimitiveType type, Transform parent, Vector3 position, Vector3 scale, Quaternion rotation, Material material)
        {
            GameObject part = GameObject.CreatePrimitive(type);
            Destroy(part.GetComponent<Collider>());
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localRotation = rotation;
            part.transform.localScale = scale;
            var renderer = part.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return part;
        }
    }
}
