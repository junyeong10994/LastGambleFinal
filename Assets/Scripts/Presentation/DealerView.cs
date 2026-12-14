using UnityEngine;

namespace LastGamble.Presentation
{
    public sealed class DealerView : MonoBehaviour
    {
        [SerializeField] private GameObject model;
        [SerializeField] private float swayAmount = 1.2f;

        internal GameObject Model => model;

        private Quaternion _baseRotation;

        private void Awake()
        {
            _baseRotation = transform.localRotation;
        }

        public void SetVisible(bool visible)
        {
            if (model != null)
            {
                model.SetActive(visible);
            }
        }

        private void Update()
        {
            transform.localRotation = _baseRotation * Quaternion.Euler(0f, Mathf.Sin(Time.time * 0.4f) * swayAmount, 0f);
        }
    }
}
