using LastGamble.Core;
using UnityEngine;
using UnityEngine.UI;

namespace LastGamble.UI
{
    public sealed class HUD : MonoBehaviour
    {
        [SerializeField] private GameObject root;
        [SerializeField] private Text opponentText;
        [SerializeField] private Text handInfoText;
        [SerializeField] private Text potText;
        [SerializeField] private Text candleText;
        [SerializeField] private Text playerHandText;
        [SerializeField] private Text resultText;
        [SerializeField] private Text noteText;

        public void ShowNote(string text)
        {
            if (noteText != null)
            {
                noteText.text = text ?? string.Empty;
            }
        }

        public void SetVisible(bool visible)
        {
            if (root != null)
            {
                root.SetActive(visible);
            }
        }

        public void SetOpponent(string name)
        {
            opponentText.text = string.Empty;
        }

        public void SetCounts(int potBullets, int playerCandles, int opponentCandles, int playerBullets, int opponentBullets)
        {
            potText.text = string.Empty;
            candleText.text = string.Empty;
        }

        public void ShowResult(string text)
        {
            resultText.text = text ?? string.Empty;
        }

        public void Clear()
        {
            opponentText.text = string.Empty;
            handInfoText.text = string.Empty;
            potText.text = string.Empty;
            candleText.text = string.Empty;
            playerHandText.text = string.Empty;
            resultText.text = string.Empty;
            ShowNote(string.Empty);
        }
    }
}
