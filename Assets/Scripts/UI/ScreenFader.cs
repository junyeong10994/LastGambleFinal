using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace LastGamble.UI
{
    public sealed class ScreenFader : MonoBehaviour
    {
        [SerializeField] private Image image;
        [SerializeField] private CanvasGroup group;

        public float Alpha => group.alpha;

        public void SetColor(Color color)
        {
            color.a = 1f;
            image.color = color;
        }

        public void SetAlpha(float alpha)
        {
            group.alpha = alpha;
            group.blocksRaycasts = alpha > 0.01f;
        }

        public IEnumerator ColorTo(Color target, float duration)
        {
            Color start = image.color;
            target.a = 1f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                image.color = Color.Lerp(start, target, elapsed / duration);
                yield return null;
            }

            image.color = target;
        }

        public IEnumerator FadeTo(float target, float duration)
        {
            float start = group.alpha;
            float elapsed = 0f;
            group.blocksRaycasts = true;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                SetAlpha(Mathf.Lerp(start, target, Mathf.SmoothStep(0f, 1f, elapsed / duration)));
                yield return null;
            }

            SetAlpha(target);
        }
    }
}
