using System;
using System.Collections;
using LastGamble.Core;
using LastGamble.Game;
using UnityEngine;
using UnityEngine.UI;

namespace LastGamble.UI
{
    public sealed class FireUI : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        private void Awake()
        {
            if (panel != null) panel.SetActive(false);
        }
    }
}
