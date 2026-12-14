using System;
using System.Collections;
using System.Collections.Generic;
using LastGamble.Core;
using LastGamble.Game;
using UnityEngine;
using UnityEngine.UI;

namespace LastGamble.UI
{
    public sealed class BettingUI : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private Button[] itemButtons;
        private void Awake() => Hide();

        public void Hide()
        {
            if (panel != null)
            {
                panel.SetActive(false);
            }

            if (itemButtons != null)
            {
                foreach (Button button in itemButtons)
                {
                    if (button != null)
                    {
                        button.gameObject.SetActive(false);
                    }
                }
            }
        }
    }
}
