using System;
using System.Collections;
using LastGamble.AI;
using LastGamble.Core;
using LastGamble.Presentation;
using LastGamble.UI;
using UnityEngine;

namespace LastGamble.Game
{
    public sealed partial class GameFlowManager
    {
        public SigilMatch PrototypeMatch { get; private set; }

        private SigilCardArt _sigilArt;

        private void OnDestroy() => _sigilArt?.Dispose();
    }
}

