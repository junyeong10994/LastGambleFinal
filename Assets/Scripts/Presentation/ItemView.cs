using System;
using LastGamble.Core;
using UnityEngine;

namespace LastGamble.Presentation
{
    public sealed class ItemView : MonoBehaviour
    {
        public ItemType Item { get; private set; }

        public int Slot { get; set; }

        public static ItemView Create(Transform parent, ItemType item, Func<Color, float, Material> tint)
        {
            var root = new GameObject("Item " + item);
            root.transform.SetParent(parent, false);
            var view = root.AddComponent<ItemView>();
            view.Item = item;
            switch (item)
            {
                case ItemType.Lighter:
                    Part(PrimitiveType.Cube, root.transform, new Vector3(0f, 0.022f, 0f), new Vector3(0.024f, 0.044f, 0.012f), tint(new Color(0.55f, 0.1f, 0.08f), 0.5f));
                    Part(PrimitiveType.Cube, root.transform, new Vector3(0f, 0.05f, 0f), new Vector3(0.024f, 0.012f, 0.012f), tint(new Color(0.6f, 0.6f, 0.62f), 0.7f));
                    break;
                case ItemType.Cigarette:
                    Part(PrimitiveType.Cube, root.transform, new Vector3(0f, 0.033f, 0f), new Vector3(0.046f, 0.066f, 0.02f), tint(new Color(0.85f, 0.84f, 0.8f), 0.2f));
                    Part(PrimitiveType.Cube, root.transform, new Vector3(0f, 0.05f, 0f), new Vector3(0.047f, 0.014f, 0.021f), tint(new Color(0.45f, 0.08f, 0.08f), 0.2f));
                    Part(PrimitiveType.Cylinder, root.transform, new Vector3(0.01f, 0.074f, 0f), new Vector3(0.006f, 0.012f, 0.006f), tint(new Color(0.92f, 0.9f, 0.86f), 0.1f));
                    break;
                default:
                    Color glass = new Color(0.3f, 0.15f, 0.05f);
                    Part(PrimitiveType.Cylinder, root.transform, new Vector3(0f, 0.03f, 0f), new Vector3(0.028f, 0.03f, 0.028f), tint(glass, 0.85f));
                    Part(PrimitiveType.Cylinder, root.transform, new Vector3(0f, 0.031f, 0f), new Vector3(0.0285f, 0.012f, 0.0285f), tint(new Color(0.82f, 0.78f, 0.66f), 0.2f));
                    Part(PrimitiveType.Cylinder, root.transform, new Vector3(0f, 0.065f, 0f), new Vector3(0.02f, 0.006f, 0.02f), tint(glass, 0.85f));
                    Part(PrimitiveType.Cylinder, root.transform, new Vector3(0f, 0.076f, 0f), new Vector3(0.013f, 0.008f, 0.013f), tint(glass, 0.85f));
                    Part(PrimitiveType.Cylinder, root.transform, new Vector3(0f, 0.087f, 0f), new Vector3(0.015f, 0.004f, 0.015f), tint(new Color(0.72f, 0.6f, 0.24f), 0.6f));
                    break;
            }

            return view;
        }

        private static void Part(PrimitiveType type, Transform parent, Vector3 position, Vector3 scale, Material material, Quaternion? rotation = null)
        {
            GameObject part = GameObject.CreatePrimitive(type);
            Destroy(part.GetComponent<Collider>());
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localRotation = rotation ?? Quaternion.identity;
            part.transform.localScale = scale;
            part.GetComponent<MeshRenderer>().sharedMaterial = material;
        }
    }
}
