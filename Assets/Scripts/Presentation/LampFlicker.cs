using UnityEngine;

namespace LastGamble.Presentation
{
    [RequireComponent(typeof(Light))]
    public sealed class LampFlicker : MonoBehaviour
    {
        [SerializeField] private float amplitude = 0.08f;
        [SerializeField] private float speed = 3f;
        [Tooltip("가끔 순간적으로 어두워지는 확률 (초당)")]
        [SerializeField] private float dipChancePerSecond = 0.05f;

        private Light _light;
        private float _seed;
        private float _dip;
        private bool _initialized;

        public float BaseIntensity { get; set; }

        public float Dimming { get; set; } = 1f;

        private void Awake()
        {
            Initialize();
        }

        private void Initialize()
        {
            if (_initialized)
            {
                return;
            }

            _initialized = true;
            _light = GetComponent<Light>();
            BaseIntensity = _light.intensity;
            _seed = Random.value * 100f;
        }

        public void SetColor(Color color)
        {
            Initialize();
            _light.color = color;
        }

        public void Dip(float amount)
        {
            _dip = Mathf.Max(_dip, amount);
        }

        private void Update()
        {
            if (Random.value < dipChancePerSecond * Time.deltaTime)
            {
                _dip = 0.45f;
            }

            _dip = Mathf.MoveTowards(_dip, 0f, Time.deltaTime * 3f);
            float noise = (Mathf.PerlinNoise(_seed, Time.time * speed) - 0.5f) * 2f;
            _light.intensity = Mathf.Max(0f, BaseIntensity * Dimming * (1f + noise * amplitude - _dip));
        }
    }
}
