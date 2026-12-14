using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LastGamble.UI
{
    internal sealed class SigilHandFanCard : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private static readonly Color Rest = new Color(.44f, .29f, .16f);
        private static readonly Color Chosen = new Color(.99f, .76f, .39f);
        private RectTransform _root;
        private Vector2 _position;
        private float _angle;
        private bool _hover, _selected, _returned;

        internal Button Button { get; set; }
        internal RawImage Face { get; set; }
        internal Text Badge { get; set; }

        internal void Layout(Vector2 position, float angle, float width, Texture face)
        {
            _root = (RectTransform)transform;
            _position = position;
            _angle = angle;
            _root.sizeDelta = new Vector2(width + 8f, width * 18f / 13f + 8f);
            Face.rectTransform.sizeDelta = _root.sizeDelta - Vector2.one * 8f;
            Face.texture = face;
            _hover = false;
            _root.localScale = Vector3.one;
            _root.anchoredPosition = position;
            _root.localRotation = Quaternion.Euler(0, 0, angle);
            SetSelection(false, false);
        }

        internal void SetSelection(bool selected, bool returned)
        {
            _selected = selected;
            _returned = returned;
            Badge.gameObject.SetActive(returned);
            Paint();
        }

        public void OnPointerEnter(PointerEventData eventData) { _hover = true; Paint(); }
        public void OnPointerExit(PointerEventData eventData) { _hover = false; Paint(); }

        private void OnDisable() => _hover = false;

        private void Paint()
        {
            Button.image.color = _selected ? Chosen : _returned ? SigilIllustrations.Sample
                : _hover ? new Color(.74f, .54f, .31f) : Rest;
        }

        private void Update()
        {
            if (Time.timeScale == 0f || _root == null) return;
            float blend = 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime);
            bool raise = _hover || _selected;
            Vector2 target = _position + Vector2.up * (_selected ? 25f : _hover ? 15f : 0f);
            _root.anchoredPosition = Vector2.Lerp(_root.anchoredPosition, target, blend);
            _root.localScale = Vector3.Lerp(_root.localScale, Vector3.one * (raise ? 1.045f : 1f), blend);
            _root.localRotation = Quaternion.Slerp(_root.localRotation,
                Quaternion.Euler(0, 0, raise ? _angle * .44f : _angle), blend);
        }
    }
}
