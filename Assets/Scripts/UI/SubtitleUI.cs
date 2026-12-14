using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace LastGamble.UI
{
    public sealed class SubtitleUI : MonoBehaviour
    {
        [SerializeField] private Text text;
        [SerializeField] private CanvasGroup group;
        [SerializeField] private float fadeTime = 0.25f;

        private Coroutine _running;
        private Vector2 _baseline;
        private Color _normal;
        private Outline _ink;
        internal bool OnBrightSet { get; set; }
        private void StyleLine(bool reaper)
        {
            if((reaper || OnBrightSet) && !_ink)
            {
                _ink=text.gameObject.AddComponent<Outline>();
                _ink.effectDistance=new Vector2(1.45f,-1.45f);
                _ink.effectColor=new Color(.026f,.006f,.008f,.96f);
            }
            if(_ink) _ink.enabled=reaper || OnBrightSet;
            text.color=reaper ? ReaperInk : _normal;
        }
        private static readonly Color ReaperInk=new Color32(214,84,77,255);

        internal void Letterbox(bool lower, bool table=false)
        {
            if(group.transform is RectTransform rect)
                rect.anchoredPosition=_baseline+Vector2.up*(table?203f:lower?-82f:0f);
        }

        internal void PositionForSigilPlay(bool playing)
        {
            var rect = group.transform as RectTransform;
            if (rect != null)
                rect.anchoredPosition = playing ? new Vector2(_baseline.x, 596f) : _baseline;
        }

        private void Awake()
        {
            _normal=text.color;
            if (group.transform is RectTransform rect) _baseline = rect.anchoredPosition;
            HideImmediate();
        }

        public IEnumerator Say(string line, float hold = 2.2f, bool reaper=false)
        {
            if (_running != null)
            {
                StopCoroutine(_running);
                _running = null;
            }

            StyleLine(reaper);
            text.text = line;
            yield return Fade(1f);
            yield return new WaitForSeconds(hold);
            yield return Fade(0f);
        }

        public void SayAsync(string line, float hold = 2.2f, bool reaper=false)
        {
            if (_running != null)
            {
                StopCoroutine(_running);
            }

            _running = StartCoroutine(Say(line, hold,reaper));
        }

        public void SetTextColor(Color color)
        {
            text.color = _normal = color;
        }

        public void HideImmediate()
        {
            if (_running != null)
            {
                StopCoroutine(_running);
                _running = null;
            }

            group.alpha = 0f;
        }

        private IEnumerator Fade(float target)
        {
            float start = group.alpha;
            float elapsed = 0f;
            while (elapsed < fadeTime)
            {
                elapsed += Time.deltaTime;
                group.alpha = Mathf.Lerp(start, target, elapsed / fadeTime);
                yield return null;
            }

            group.alpha = target;
        }
    }
}
