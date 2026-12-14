using System;
using LastGamble.Core;
using UnityEngine;

namespace LastGamble.Presentation
{
    public sealed class BulletView : MonoBehaviour
    {
        public const float Height = 0.03f;

        public Seat? Origin { get; set; }

        public static BulletView Create(Transform parent, Func<Color, float, Material> tint)
        {
            var root = new GameObject("Bullet");
            root.transform.SetParent(parent, false);
            var view = root.AddComponent<BulletView>();
            Material brass = tint(new Color(0.72f, 0.56f, 0.26f), 0.75f);
            Material copper = tint(new Color(0.62f, 0.33f, 0.2f), 0.6f);
            Part(PrimitiveType.Cylinder, root.transform, new Vector3(0f, 0.011f, 0f), new Vector3(0.0105f, 0.011f, 0.0105f), brass);
            Part(PrimitiveType.Cylinder, root.transform, new Vector3(0f, 0.0008f, 0f), new Vector3(0.0118f, 0.0008f, 0.0118f), brass);
            Part(PrimitiveType.Capsule, root.transform, new Vector3(0f, 0.0235f, 0f), new Vector3(0.0092f, 0.0062f, 0.0092f), copper);
            return view;
        }

        public static Quaternion LyingRotation(float yaw)
        {
            return Quaternion.Euler(0f, yaw, 90f);
        }

        private static void Part(PrimitiveType type, Transform parent, Vector3 position, Vector3 scale, Material material)
        {
            GameObject part = GameObject.CreatePrimitive(type);
            Destroy(part.GetComponent<Collider>());
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            var renderer = part.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
}
