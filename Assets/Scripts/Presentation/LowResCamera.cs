using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace LastGamble.Presentation
{
    [RequireComponent(typeof(Camera))]
    public sealed class LowResCamera : MonoBehaviour
    {
        [Tooltip("세로 해상도 (가로는 화면 비율에 맞춘다). 예: 270, 360. 플레이테스트에서 카드가 잘 안 보인다는 의견으로 360 → 432")]
        [SerializeField, Range(144, 1080)] private int targetHeight = 432;
        [SerializeField] private RawImage output;
        [SerializeField] private Camera outputCamera;
        [SerializeField] private bool lowResEnabled = true;

        private Camera _camera;
        private RenderTexture _target;
        private float _aspectOverride;
        private bool _sharpPrototype;

        public bool IsActive => lowResEnabled && isActiveAndEnabled && _target != null;

        public Camera OutputCamera => outputCamera;
        internal RawImage ScreenImage => output;

        internal bool PlacePresentationOverlay(RectTransform overlay)
        {
            if (output == null || output.rectTransform.parent == null)
                return false;
            var background = output.rectTransform;
            overlay.SetParent(background.parent,false);
            overlay.SetSiblingIndex(background.GetSiblingIndex() + 1);
            return true;
        }

        public int TargetHeight
        {
            get => targetHeight;
            set
            {
                targetHeight = Mathf.Clamp(value, 144, 1080);
                Release();
            }
        }

        public void ConfigureSigil(int height)
        {
            _sharpPrototype = true;
            TargetHeight = height;
            Apply();
        }

        public bool LowResEnabled
        {
            get => lowResEnabled;
            set
            {
                lowResEnabled = value;
                Apply();
            }
        }

        private void OnEnable()
        {
            _camera = GetComponent<Camera>();
            Apply();
        }

        private void OnDisable()
        {
            if (_camera != null)
            {
                _camera.targetTexture = null;
            }

            if (output != null)
            {
                output.enabled = false;
            }

            Release();
        }

        private void LateUpdate()
        {
            if (lowResEnabled && NeedsResize())
            {
                Apply();
            }
        }

        public void RenderNow(float aspect = 0f)
        {
            if (_camera == null)
            {
                _camera = GetComponent<Camera>();
            }

            _aspectOverride = aspect;
            Apply();
            _aspectOverride = 0f;
            if (_target == null)
            {
                return;
            }

            var request = new RenderPipeline.StandardRequest { destination = _target };
            if (RenderPipeline.SupportsRenderRequest(_camera, request))
            {
                RenderPipeline.SubmitRenderRequest(_camera, request);
            }
            else
            {
                _camera.Render();
            }
        }

        private void Apply()
        {
            if (_camera == null)
            {
                return;
            }

            if (!lowResEnabled)
            {
                _camera.targetTexture = null;
                if (output != null)
                {
                    output.enabled = false;
                }

                Release();
                return;
            }

            if (NeedsResize())
            {
                Release();
                Vector2Int size = TargetSize();
                _target = new RenderTexture(size.x, size.y, 24, RenderTextureFormat.ARGB32)
                {
                    name = "LowResView",
                    filterMode = _sharpPrototype && targetHeight > 432 ? FilterMode.Bilinear : FilterMode.Point,
                    antiAliasing = 1,
                    useMipMap = false,
                };
                _target.Create();
            }

            _camera.targetTexture = _target;
            if (output != null)
            {
                output.texture = _target;
                output.enabled = true;
            }
        }

        private bool NeedsResize()
        {
            Vector2Int size = TargetSize();
            return _target == null || _target.width != size.x || _target.height != size.y;
        }

        private Vector2Int TargetSize()
        {
            float aspect = _aspectOverride > 0f ? _aspectOverride : Screen.height > 0 ? Screen.width / (float)Screen.height : 16f / 9f;
            return new Vector2Int(Mathf.Max(16, Mathf.RoundToInt(targetHeight * aspect)), targetHeight);
        }

        private void Release()
        {
            if (_target == null)
            {
                return;
            }

            if (_camera != null && _camera.targetTexture == _target)
            {
                _camera.targetTexture = null;
            }

            if (output != null && output.texture == _target) output.texture = null;
            if (RenderTexture.active == _target) RenderTexture.active = null;
            _target.Release();
            if (Application.isPlaying)
            {
                Destroy(_target);
            }
            else
            {
                DestroyImmediate(_target);
            }

            _target = null;
        }
    }
}
