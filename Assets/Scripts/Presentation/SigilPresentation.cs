using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace LastGamble.Presentation
{
    public static class SigilPresentation
    {
        private const float DefaultTableCardScale = 1.265f;
        private const float DefaultSelectionCardScale = 2.82f;

        public const float TableCardScale = DefaultTableCardScale;
        public const float SelectionCardScale = DefaultSelectionCardScale;

        public static void Apply(int height)
        {
            Camera camera = Camera.main;
            if (camera != null && camera.TryGetComponent(out LowResCamera renderer))
                renderer.ConfigureSigil(height);

            var post = GameObject.Find("PostProcessVolume");
            if (post != null && post.TryGetComponent(out Volume volume))
            {
                // Accessing profile creates a scene instance, preserving the shared Title and legacy profile.
                VolumeProfile profile = volume.profile;
                if (profile.TryGet(out FilmGrain grain)) grain.intensity.Override(0.18f);
                if (profile.TryGet(out Vignette vignette)) vignette.intensity.Override(0.26f);
                if (profile.TryGet(out Bloom bloom)) bloom.intensity.Override(SigilFinish.Enabled ? .24f : .30f);
            }

            var dealerRim = GameObject.Find("DealerRimLight");
            if (dealerRim != null && dealerRim.TryGetComponent(out Light light))
            {
                light.intensity = 1.05f;
                light.color = new Color(0.65f, 0.38f, 0.34f);
            }
        }
    }
}

