using System;
using System.Collections;
using System.Collections.Generic;
using LastGamble.Core;
using UnityEngine;
using UnityEngine.UI;

namespace LastGamble.UI
{
    public sealed class ItemSwapUI : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        private void Awake()
        {
            if (panel != null) panel.SetActive(false);
        }
    }
}
