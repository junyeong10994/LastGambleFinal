using UnityEngine;
using UnityEngine.UI;

namespace LastGamble.UI
{
    public sealed class KoreanFontApplier : MonoBehaviour
    {
        private void Awake()
        {
            Apply();
        }

        public void Apply()
        {
            Font font = UIFonts.Korean;
            foreach (Text text in GetComponentsInChildren<Text>(true))
            {
                text.font = font;
            }
        }
    }
}
