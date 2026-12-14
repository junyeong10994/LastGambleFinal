using UnityEngine;

namespace LastGamble.Presentation
{
    [DisallowMultipleComponent]
    public sealed class ReaperMotion : MonoBehaviour
    {
        private static readonly int EyeColor = Shader.PropertyToID("_BaseColor");

        [SerializeField] private Animator animator;
        [SerializeField] private Transform head;
        [SerializeField] private Renderer eyes;
        [SerializeField] private string idleState;
        [SerializeField, Range(0f, .85f)] private float eyeIntensity = .32f;

        private MaterialPropertyBlock _properties;
        private Quaternion _droop = Quaternion.identity;
        private Quaternion _look = Quaternion.identity;
        private Quaternion _animatedHead;
        private bool _applied;

        public Animator Animator => animator;
        public Transform Head => head;
        public Renderer Eyes => eyes;
        public string IdleState => idleState;
        public bool IsReady => animator != null && animator.avatar != null && animator.avatar.isValid
            && animator.runtimeAnimatorController != null && head != null && eyes != null;

        public float EyeIntensity
        {
            get => eyeIntensity;
            set
            {
                eyeIntensity = Mathf.Clamp(value, 0f, .85f);
                ApplyEyes();
            }
        }

        private void OnEnable() => ApplyEyes();

        private void ApplyEyes()
        {
            if (eyes == null)
                return;
            _properties ??= new MaterialPropertyBlock();
            eyes.GetPropertyBlock(_properties);
            _properties.SetColor(EyeColor, new Color(.95f * eyeIntensity, .055f * eyeIntensity, .013f * eyeIntensity, 1f));
            eyes.SetPropertyBlock(_properties);
        }

        public void ResetIdle()
        {
            RestoreAnimatedHead();
            _droop = _look = Quaternion.identity;
            animator.speed = 1f;
            animator.Play(idleState, 0, 0f);
            animator.Update(0f);
        }

        public void Slump(Quaternion offset)
        {
            _droop = offset;
            animator.speed = 0f;
        }

        internal void Look(Quaternion offset) => _look = offset;

        private void Update() => RestoreAnimatedHead();

        private void LateUpdate()
        {
            if (animator && !animator.enabled) return;
            Quaternion offset = _droop == Quaternion.identity ? _look : _droop;
            if (offset == Quaternion.identity || head == null)
                return;
            _animatedHead = head.localRotation;
            _applied = true;
            Transform basis = transform.parent != null ? transform.parent : transform;
            Quaternion world = basis.rotation;
            head.rotation = world * offset * Quaternion.Inverse(world) * head.rotation;
        }

        private void OnDisable() => RestoreAnimatedHead();

        private void RestoreAnimatedHead()
        {
            if (!_applied)
                return;
            head.localRotation = _animatedHead;
            _applied = false;
        }
    }
}
