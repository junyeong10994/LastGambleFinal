using System.Collections;
using LastGamble.Core;
using UnityEngine;

namespace LastGamble.Presentation
{
    public sealed class OpponentView : MonoBehaviour
    {
        [SerializeField] private GameObject player2;
        [SerializeField] private GameObject player3;
        [SerializeField] private GameObject player4;
        [SerializeField] private GameObject reaper;
        [SerializeField] private float breathAmount = 0.008f;
        [Tooltip("끌려가는 거리 (m, 의자 뒤쪽 어둠 속으로)")]
        [SerializeField] private float dragDistance = 3.4f;
        [Tooltip("총에 맞아 젖혀지거나 쓰러질 때 몸이 꺾이는 높이 (m, 모델 기준)")]
        [SerializeField] private float hipHeight = 0.55f;

        [Header("Housewife community card reaction")]
        [SerializeField, Min(0f)] private float communityLowerTime = 0.30f;
        [SerializeField, Min(0f)] private float communityHoldTime = 0.40f;
        [SerializeField, Min(0f)] private float communityRaiseTime = 0.50f;
        [SerializeField, Range(0f, 20f)] private float communityMaxDip = 14f;
        [SerializeField, Range(0f, 12f)] private float communityMaxYaw = 6f;

        private Transform _active;
        private GameObject _riggedHousewife;
        private GameObject _sigilGangster;
        private GameObject _sigilBusinessman;
        private GameObject _sigilReaper;
        private ReaperMotion _reaperMotion;
        private SigilHousewifeMotion _seatedMotion;
        private SigilOpponentDiscard _discardMotion;
        internal SigilFaceMotion Face { get; private set; }
        private Vector3 _faceViewer;
        private Vector3 _activeBasePosition;
        private Quaternion _activeBaseRotation;
        private Vector3 _poseOffset;
        private bool _breathing = true;
        private Transform _head;
        private Vector3 _headBasePosition;
        private Quaternion _headBaseRotation;
        private Vector3 _seatPosition;
        private Quaternion _seatRotation;
        private bool _seatCaptured;
        private bool _recoiling;
        private int _poseRevision;
        private float _blankFlinch;
        private float _eyeRest;
        private SkinnedMeshRenderer _injurySkin;
        internal bool IsDefeatedPose { get; private set; }
        internal bool SupportsSigilImpact => _seatedMotion != null || _reaperMotion != null;
        internal SkinnedMeshRenderer InjurySkin => _injurySkin;
        internal Transform InjuryHead => _head;
        internal Transform SeatedBody => _seatedMotion != null ? _active : null;
        private float _communityElapsed = -1f;
        private Quaternion _communityLook;
        private Quaternion _viewerLook;
        private bool IsRiggedGangster => Current == OpponentId.Player3 && _seatedMotion != null;
        private bool IsRiggedBusinessman => Current == OpponentId.Player4 && _seatedMotion != null;

        public OpponentId? Current { get; private set; }

        public bool IsMoving { get; private set; }

        private void Awake()
        {
            CaptureSeat();
        }

        private void CaptureSeat()
        {
            if (!_seatCaptured)
            {
                _seatPosition = transform.position;
                _seatRotation = transform.rotation;
                _seatCaptured = true;
            }
        }

        public void Show(OpponentId id, bool useRiggedHousewife = false)
            => Show(id, useRiggedHousewife, null);

        internal void ShowSigilOpponent(OpponentId id, bool useRiggedHousewife)
        {
            if (id == OpponentId.Player2)
            {
                Show(id, useRiggedHousewife);
                return;
            }

            var catalog = Resources.Load<SigilStageAssets>(SigilStageAssets.ResourceName);
            string prefab = id == OpponentId.Player3 ? "SigilGangster"
                : id == OpponentId.Player4 ? "SigilBusinessman" : "Reaper78Boss";
            ref GameObject instance = ref (id == OpponentId.Player3 ? ref _sigilGangster
                : ref (id == OpponentId.Player4 ? ref _sigilBusinessman : ref _sigilReaper));
            var asset = catalog?.Find(prefab);
            if (instance == null && asset != null)
                instance = Instantiate(asset, transform);
            Show(id, false, instance);
        }


        private void Show(OpponentId id, bool useRiggedHousewife, GameObject developmentRig)
        {
            CaptureSeat();
            RestoreActive();
            transform.SetPositionAndRotation(_seatPosition, _seatRotation);
            Current = id;
            if (useRiggedHousewife && id == OpponentId.Player2 && _riggedHousewife == null)
            {
                var prefab = Resources.Load<GameObject>(SigilHousewifeMotion.ResourcePath);
                if (prefab != null)
                    _riggedHousewife = Instantiate(prefab, transform);
            }

            bool useHousewife = useRiggedHousewife && id == OpponentId.Player2 && _riggedHousewife != null;
            GameObject rig = developmentRig != null ? developmentRig : useHousewife ? _riggedHousewife : null;
            SetActive(_riggedHousewife, rig == _riggedHousewife && rig != null);
            SetActive(_sigilGangster, rig == _sigilGangster && rig != null);
            SetActive(_sigilBusinessman, rig == _sigilBusinessman && rig != null);
            SetActive(_sigilReaper, rig == _sigilReaper && rig != null);
            _seatedMotion = rig != null ? rig.GetComponentInChildren<SigilHousewifeMotion>() : null;
            _reaperMotion = rig != null && id == OpponentId.Reaper ? rig.GetComponent<ReaperMotion>() : null;
            bool ready = id == OpponentId.Reaper
                ? _reaperMotion != null && _reaperMotion.IsReady
                : _seatedMotion != null && _seatedMotion.IsReady;
            if (rig != null && !ready)
            {
                Debug.LogError(rig.name + " is missing its Avatar or seated controller.");
                SetActive(rig, false);
                _seatedMotion = null;
                _reaperMotion = null;
                rig = null;
            }

            SetActive(player2, id == OpponentId.Player2 && rig == null);
            SetActive(player3, id == OpponentId.Player3 && rig == null);
            SetActive(player4, id == OpponentId.Player4 && rig == null);
            SetActive(reaper, id == OpponentId.Reaper && rig == null);
            GameObject model = rig != null ? rig : Get(id);
            _seatedMotion?.ResetSeatedPose(transform);
            _reaperMotion?.ResetIdle();
            if (_reaperMotion != null) _reaperMotion.EyeIntensity = .51f;
            _eyeRest = _reaperMotion != null ? _reaperMotion.EyeIntensity : 0f;
            _active = model != null ? model.transform : null;
            Face = _seatedMotion != null && rig != null ? SigilFaceMotion.Attach(rig.transform,transform,id) : null;
            Face?.ResetFace();
            _injurySkin = _seatedMotion != null ? rig.GetComponentInChildren<SkinnedMeshRenderer>() : null;
            if (_active != null)
            {
                _activeBasePosition = _active.localPosition;
                _activeBaseRotation = _active.localRotation;
                _head = _seatedMotion != null ? _seatedMotion.Head : _reaperMotion != null ? _reaperMotion.Head : _active.Find("Head");
                if (_head != null)
                {
                    _headBasePosition = _head.localPosition;
                    _headBaseRotation = _head.localRotation;
                }
            }
        }

        internal SigilOpponentDiscard GetSigilDiscardMotion()
        {
            if (!Current.HasValue || _active == null || !_breathing || _recoiling || IsMoving || _communityElapsed >= 0f || !isActiveAndEnabled)
                return null;
            if (_discardMotion == null)
                _discardMotion = SigilOpponentDiscard.Attach(_active, transform, Current.Value);
            return _discardMotion != null && _discardMotion.Usable ? _discardMotion : null;
        }

        public bool TryReactToCommunityCard(Vector3 cardPosition, Vector3 viewerPosition)
        {
            if ((Current != OpponentId.Player2 && !IsRiggedGangster && !IsRiggedBusinessman) || _head == null || !_breathing || _recoiling || IsMoving
                || !isActiveAndEnabled || _communityElapsed >= 0f)
                return false;

            _discardMotion?.Cancel();
            _communityLook = LookOffset(cardPosition, 0f, IsRiggedBusinessman ? 8.5f : IsRiggedGangster ? 10f : communityMaxDip);
            _viewerLook = LookOffset(viewerPosition, -4f, 4f);
            _communityElapsed = 0f;
            _faceViewer = viewerPosition;
            Face?.SetFocus(cardPosition);
            return true;
        }

        private Quaternion LookOffset(Vector3 target, float minPitch, float maxPitch)
        {
            Transform reference = _seatedMotion != null ? transform : _active;
            Vector3 local = reference.InverseTransformDirection(target - _head.position);
            float horizontal = new Vector2(local.x, local.z).magnitude;
            float pitch = -Mathf.Atan2(local.y, horizontal) * Mathf.Rad2Deg;
            float yaw = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
            return Quaternion.Euler(Mathf.Clamp(pitch, minPitch, maxPitch),
                Mathf.Clamp(yaw, -communityMaxYaw, communityMaxYaw), 0f);
        }

        private void UpdateCommunityReaction()
        {
            if (_communityElapsed < 0f || Time.deltaTime == 0f)
                return;

            _communityElapsed += Time.deltaTime * (IsRiggedGangster ? 1.6f : 1f);
            float lowerTime = IsRiggedBusinessman ? 0.24f : communityLowerTime;
            float holdTime = IsRiggedBusinessman ? 0.52f : communityHoldTime;
            float raiseTime = IsRiggedBusinessman ? 0.62f : communityRaiseTime;
            Quaternion offset;
            if (_communityElapsed < lowerTime)
            {
                offset = Quaternion.Slerp(Quaternion.identity, _communityLook, Smooth(_communityElapsed / lowerTime));
            }
            else if (_communityElapsed < lowerTime + holdTime)
            {
                offset = _communityLook;
            }
            else
            {
                float rising = _communityElapsed - lowerTime - holdTime;
                if (rising >= raiseTime)
                {
                    CancelCommunityReaction();
                    return;
                }

                Face?.SetFocus(_faceViewer);
                float progress = rising / raiseTime;
                // Complete the glance toward the viewer, then soften the final few degrees into idle.
                float lift = Smooth(Mathf.Clamp01(progress / 0.82f));
                float settle = Smooth(Mathf.InverseLerp(0.82f, 1f, progress));
                offset = Quaternion.Slerp(Quaternion.Slerp(_communityLook, _viewerLook, lift), Quaternion.identity, settle);
            }

            if (_seatedMotion != null)
                _seatedMotion.Look(offset);
            else
                _head.localRotation = offset * _headBaseRotation;
        }

        public void CancelCommunityReaction()
        {
            if (_communityElapsed < 0f)
                return;

            _communityElapsed = -1f;
            Face?.SetFocus(null);
            if (_seatedMotion != null)
                _seatedMotion.Look(Quaternion.identity);
            else if (_head != null)
                _head.localRotation = _headBaseRotation;
        }

        private bool _refusingReveal;

        internal IEnumerator PresentRevealRefusal(Vector3 viewer, System.Action<string> beat)
        {
            if (!CanAnimateRefusal()) yield break;
            CancelCommunityReaction();
            int revision = _poseRevision;
            var (seconds, yaw) = Current switch
            {
                OpponentId.Player2 => (.86f, 6.5f),
                OpponentId.Player3 => (.71f, 9f),
                OpponentId.Player4 => (.83f, 5f),
                _ => (.99f, 7f)
            };
            _refusingReveal = true;
            Face?.SetFocus(viewer);
            beat?.Invoke("SigilRevealRefusalStarted");
            float elapsed = 0f;
            try
            {
                while (elapsed < seconds && revision == _poseRevision && CanAnimateRefusal())
                {
                    if (Time.timeScale <= 0f)
                    {
                        yield return null;
                        continue;
                    }
                    elapsed += Time.deltaTime;
                    float t = Mathf.Clamp01(elapsed / seconds);
                    float turn = t < .26f ? Smooth(t / .26f)
                        : t < .64f ? Mathf.Lerp(1f, -.72f, Smooth((t - .26f) / .38f))
                        : -.72f * (1f - Smooth((t - .64f) / .36f));
                    ApplyRefusalLook(Quaternion.Euler(1.5f * Mathf.Sin(t * Mathf.PI), yaw * turn, -.6f * turn));
                    yield return null;
                }
            }
            finally
            {
                if (revision == _poseRevision) EndRevealRefusal();
            }
            beat?.Invoke("SigilRevealRefusalEnded");
        }

        private bool CanAnimateRefusal() =>
            _active != null && _head != null && isActiveAndEnabled && _breathing
            && !_recoiling && !IsMoving && !IsDefeatedPose;

        private void ApplyRefusalLook(Quaternion offset)
        {
            if (_seatedMotion != null) _seatedMotion.Look(offset);
            else if (_reaperMotion != null) _reaperMotion.Look(offset);
            else if (_head != null) _head.localRotation = offset * _headBaseRotation;
        }

        private void EndRevealRefusal()
        {
            if (!_refusingReveal) return;
            _refusingReveal = false;
            ApplyRefusalLook(Quaternion.identity);
            Face?.SetFocus(null);
        }


        internal void StartBlankFlinch()
        {
            if (_seatedMotion != null && _breathing && !_recoiling && !IsMoving)
                _blankFlinch = .28f;
        }

        public IEnumerator Recoil(bool enhanced = false)
        {
            int revision = _poseRevision;
            _blankFlinch = 0f;
            _discardMotion?.Cancel();
            CancelCommunityReaction();
            EndRevealRefusal();
            _recoiling = true;
            Face?.Hit();
            Animator suspended = _reaperMotion != null ? _reaperMotion.Animator
                : IsRiggedGangster || IsRiggedBusinessman ? _seatedMotion.GetComponent<Animator>() : null;
            if (suspended != null)
                suspended.speed = 0f;
            try
            {
                if (enhanced)
                {
                    yield return Move(.075f,k => ApplyInjuryRecoil(Smooth(k),revision));
                    yield return Move(.13f,k => ApplyInjuryRecoil(1f - .55f * Smooth(k),revision));
                    yield return Move(.53f,k => ApplyInjuryRecoil(.45f * (1f - Smooth(k)),revision));
                }
                else
                {
                    yield return Move(.08f,k => ApplyLegacyRecoil(k,revision));
                    yield return new WaitForSeconds(.25f);
                    yield return Move(.9f,k => ApplyLegacyRecoil(1f - Smooth(k),revision));
                }
            }
            finally
            {
                if (revision == _poseRevision && _breathing)
                {
                    SetPose(Quaternion.identity,Vector3.zero);
                    _seatedMotion?.Impact(Quaternion.identity,0f,0f);
                    if (_reaperMotion != null) _reaperMotion.EyeIntensity = _eyeRest;
                    if (suspended != null && suspended.gameObject.activeInHierarchy) suspended.speed = 1f;
                    _recoiling = false;
                }
            }
        }

        private void ApplyLegacyRecoil(float k,int revision)
        {
            if (revision == _poseRevision && _breathing)
                SetPose(Quaternion.Euler(-16f * k,0f,5f * k),new Vector3(0f,.01f * k,-.05f * k));
        }

        private void ApplyInjuryRecoil(float k,int revision)
        {
            if (revision != _poseRevision || !_breathing)
                return;
            float pitch = Current == OpponentId.Player4 ? 9f : Current == OpponentId.Player3 ? 15f : 12f;
            float roll = Current == OpponentId.Player3 ? -5f : 3.5f;
            SetPose(Quaternion.Euler(-pitch * k,0f,roll * k),new Vector3(0f,.007f * k,-.039f * k));
            _seatedMotion?.Impact(Quaternion.Euler(-pitch * .77f * k,0f,roll * .74f * k),k,0f);
            if (_reaperMotion != null)
                _reaperMotion.EyeIntensity = Mathf.Lerp(_eyeRest,.06f,k);
        }

        public IEnumerator Slump(bool enhanced = false)
        {
            int revision = _poseRevision;
            _blankFlinch = 0f;
            _discardMotion?.Cancel();
            CancelCommunityReaction();
            EndRevealRefusal();
            _breathing = false;
            Face?.Defeat();
            if (enhanced)
            {
                yield return Move(.075f,k =>
                {
                    if (revision != _poseRevision) return;
                    float j = Smooth(k);
                    SetPose(Quaternion.Euler(-16f*j,0f,4f*j),new Vector3(0f,0f,-.045f*j));
                    SetHeadDroop(Quaternion.Euler(-13f*j,0f,4f*j));
                    _seatedMotion?.Impact(Quaternion.identity,.75f*j,0f);
                    if (_reaperMotion != null) _reaperMotion.EyeIntensity = Mathf.Lerp(_eyeRest,.09f,j);
                });
            }
            yield return Move(enhanced ? .145f : .22f, k =>
            {
                if (revision != _poseRevision) return;
                float e = 1f - (1f - k) * (1f - k);
                if (enhanced)
                {
                    SetPose(Quaternion.Euler(Mathf.Lerp(-16f,-9f,e),0f,Mathf.Lerp(4f,7f,e)),
                        new Vector3(0f,-.04f*e,Mathf.Lerp(-.045f,-.04f,e)));
                    SetHeadDroop(Quaternion.Euler(Mathf.Lerp(-13f,-34f,e),6f*e,Mathf.Lerp(4f,20f,e)));
                    _seatedMotion?.Impact(Quaternion.identity,.75f*(1f-e),.7f*e);
                    return;
                }
                SetPose(Quaternion.Euler(-9f * e, 0f, 7f * e), new Vector3(0f, -0.04f * e, -0.04f * e));
                SetHeadDroop(Quaternion.Euler(-34f * e, 6f * e, 20f * e));
            });

            yield return Move(0.35f, k =>
            {
                if (revision != _poseRevision) return;
                float e = k * k * (3f - 2f * k);
                if (enhanced) _seatedMotion?.Impact(Quaternion.identity,0f,Mathf.Lerp(.7f,1f,e));
                SetPose(Quaternion.Euler(-9f - 2f * e, 0f, 7f + 2f * e), new Vector3(0f, -0.04f - 0.01f * e, -0.04f));
                SetHeadDroop(Quaternion.Euler(-34f - 6f * e, 6f, 20f + 6f * e));
            });
            if (revision == _poseRevision)
            {
                IsDefeatedPose = true;
                if (_reaperMotion != null) _reaperMotion.EyeIntensity = 0f;
            }
        }

        private void SetHeadDroop(Quaternion droop)
        {
            if (_reaperMotion != null)
            {
                _reaperMotion.Slump(droop);
                return;
            }

            if (_seatedMotion != null)
            {
                _seatedMotion.Slump(droop);
                return;
            }

            if (_head == null)
            {
                return;
            }

            Vector3 neck = _headBasePosition + new Vector3(0f, -0.12f, -0.02f);
            _head.localPosition = neck + droop * (_headBasePosition - neck);
            _head.localRotation = droop * _headBaseRotation;
        }

        private void SetPose(Quaternion pose, Vector3 offset)
        {
            Quaternion parentSpace = _activeBaseRotation * pose * Quaternion.Inverse(_activeBaseRotation);
            Vector3 hip = Vector3.up * hipHeight;
            _poseOffset = _activeBaseRotation * offset + hip - parentSpace * hip;
            if (_active != null)
            {
                _active.localRotation = _activeBaseRotation * pose;
                _active.localPosition = _activeBasePosition + _poseOffset;
            }
        }

        public void HideAll()
        {
            RestoreActive();
            Current = null;
            SetActive(_riggedHousewife, false);
            SetActive(_sigilGangster, false);
            SetActive(_sigilBusinessman, false);
            SetActive(_sigilReaper, false);
            SetActive(player2, false);
            SetActive(player3, false);
            SetActive(player4, false);
            SetActive(reaper, false);
        }

        public IEnumerator DragAway(float duration)
        {
            _discardMotion?.Cancel();
            CancelCommunityReaction();
            CaptureSeat();
            IsMoving = true;
            Vector3 back = -(_seatRotation * Vector3.forward);

            yield return Move(0.14f, k => Pose(back, 0.09f * Smooth(k), -6f * Smooth(k), 0f, 0f));
            yield return new WaitForSeconds(0.35f);

            float drag = Mathf.Max(0.3f, duration - 0.5f);
            yield return Move(drag, k =>
            {
                float e = k * k * k;
                float sway = Mathf.Sin(k * 23f) * 4f * (1f - k);
                Pose(back, 0.09f + dragDistance * e, -6f - 16f * Mathf.Sqrt(k), sway, -0.18f * e);
            });

            HideAll();
            transform.SetPositionAndRotation(_seatPosition, _seatRotation);
            IsMoving = false;
        }

        internal IEnumerator DragAway(SigilDefeatExit exit, System.Action<string> cue)
        {
            _discardMotion?.Cancel();
            CancelCommunityReaction();
            CaptureSeat();
            Vector3 back = -(_seatRotation * Vector3.forward);
            IsMoving = true;
            try
            {
                cue?.Invoke("SigilDefeatSilenceCue");
                yield return new WaitForSeconds(.38f);
                cue?.Invoke("SigilChainPullCue");
                yield return Move(.31f, k => exit.SetTension(Smooth(k)));
                cue?.Invoke("SigilChairScrapeCue");
                yield return Move(1.54f, k =>
                {
                    float travel = Smooth(k);
                    float sway = Mathf.Sin(k * Mathf.PI * 4f) * Mathf.Sin(k * Mathf.PI);
                    Pose(back,exit.Distance * travel,0f,1.35f * sway,0f);
                    exit.SetTravel(travel);
                });
                exit.Conceal();
                yield return new WaitForSeconds(.26f);
                exit.Complete();
                cue?.Invoke("SigilDefeatExitComplete");
            }
            finally
            {
                IsMoving = false;
                if (!exit.Completed)
                    exit.Restore();
            }
        }

        // A reveal can request an item while the opponent is still looking at the board.
        // Don't let the optional glance reserve both hands during the item take.
        internal IEnumerator FinishGlanceBeforeItem()
        {
            float until = Time.time + 1.55f;
            while (isActiveAndEnabled && _communityElapsed >= 0f && Time.time < until)
                yield return null;
            CancelCommunityReaction();
            yield return ReleaseFold();
        }

        internal IEnumerator ReleaseFold()
        {
            if(IsRiggedGangster && LastGamble.Game.LaunchOptions.CurrentStage)
                yield return _seatedMotion.Unfold();
        }

        internal IEnumerator AshenPassage(bool enter)
        {
            if (!_reaperMotion || !_active) yield break;
            CancelCommunityReaction();
            var body=_active;
            var ghost=_reaperMotion;
            var eyes=ghost.Eyes;
            bool eyeVisible=eyes && eyes.enabled;
            IsMoving=true;
            void Reveal(float t)
            {
                float strength=enter ? Mathf.SmoothStep(0,1,Mathf.InverseLerp(.69f,.98f,t))
                                     : 1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.02f,.31f,t));
                if(eyes)eyes.enabled=eyeVisible && strength>.002f;
                ghost.EyeIntensity=_eyeRest*strength;
            }
            try
            {
                Reveal(0);
                yield return SigilAshEffect.For(this).Play(body,SigilAshEffect.Profile.Reaper,enter,
                    enter?2.83f:2.96f,Reveal,!enter);
                if(!enter && body)body.gameObject.SetActive(false);
            }
            finally
            {
                IsMoving=false;
                if(eyes)eyes.enabled=eyeVisible;
                if(ghost)ghost.EyeIntensity=enter?_eyeRest:0;
            }
        }

        public IEnumerator EmergeFromDarkness(float duration,bool continuous=false)
        {
            _discardMotion?.Cancel();
            CancelCommunityReaction();
            CaptureSeat();
            IsMoving = true;
            Vector3 back = -(_seatRotation * Vector3.forward);
            yield return Move(duration, k =>
            {
                float e = continuous ? Smooth(k) : 1f - Mathf.Pow(1f - k, 3f);
                Pose(back, dragDistance * 0.8f * (1f - e), 0f, Mathf.Sin(k * 9f) * 2f * (1f - k), 0f);
            });

            transform.SetPositionAndRotation(_seatPosition, _seatRotation);
            IsMoving = false;
        }

        private void Pose(Vector3 back, float distance, float tiltBack, float yaw, float drop)
        {
            transform.SetPositionAndRotation(
                _seatPosition + back * distance + Vector3.up * drop,
                _seatRotation * Quaternion.Euler(tiltBack, yaw, 0f));
        }

        private static IEnumerator Move(float duration, System.Action<float> apply)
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

        private void RestoreActive()
        {
            _discardMotion?.Cancel();
            _discardMotion = null;
            CancelCommunityReaction();
            EndRevealRefusal();
            if (_active != null)
            {
                _active.localPosition = _activeBasePosition;
                _active.localRotation = _activeBaseRotation;
                _active = null;
            }

            if (_head != null && _seatedMotion == null)
            {
                _head.localPosition = _headBasePosition;
                _head.localRotation = _headBaseRotation;
            }

            _head = null;
            Face = null;
            if (_reaperMotion != null) _reaperMotion.EyeIntensity = _eyeRest;
            _reaperMotion = null;
            _seatedMotion = null;
            _poseOffset = Vector3.zero;
            _injurySkin = null;
            _blankFlinch = 0f;
            _poseRevision++;
            IsDefeatedPose = false;
            _recoiling = false;
            _breathing = true;
        }

        private GameObject Get(OpponentId id)
        {
            switch (id)
            {
                case OpponentId.Player2:
                    return player2;
                case OpponentId.Player3:
                    return player3;
                case OpponentId.Player4:
                    return player4;
                default:
                    return reaper;
            }
        }

        private void Update()
        {
            if (_active != null)
            {
                float breath = _breathing && _seatedMotion == null && _reaperMotion == null
                    ? (0.5f + 0.5f * Mathf.Sin(Time.time * 1.3f)) * breathAmount : 0f;
                _active.localPosition = _activeBasePosition + _poseOffset + Vector3.up * breath;
                UpdateCommunityReaction();
                if (_blankFlinch > 0f && Time.deltaTime > 0f)
                {
                    _blankFlinch = Mathf.Max(0f,_blankFlinch - Time.deltaTime);
                    float k = Mathf.Sin(_blankFlinch / .28f * Mathf.PI);
                    _seatedMotion?.Impact(Quaternion.Euler(-4f*k,0f,1.5f*k),.33f*k,0f);
                }
            }
        }

        private void OnDisable()
        {
            _discardMotion?.Cancel();
            CancelCommunityReaction();
            EndRevealRefusal();
        }

        private static void SetActive(GameObject go, bool active)
        {
            if (go != null)
            {
                go.SetActive(active);
            }
        }
    }
}
