using System.Collections;
using LastGamble.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace LastGamble.Presentation
{
    public sealed class CardView : MonoBehaviour
    {
        public const float Width = 0.1f;
        public const float Height = 0.14f;
        public const float Thickness = 0.0016f;

        private static readonly Quaternion FaceDown = Quaternion.Euler(0f, 0f, 180f);

        private MeshRenderer _front;
        private MeshRenderer _back;

        public Card Card { get; private set; }

        public static CardView Create(Transform parent, Card card, Material front, Material back, Material edge)
        {
            CardView view = CreateWithLabel(parent, card.ToString(), front, back, edge);
            view.Card = card;
            return view;
        }

        public static CardView CreateWithLabel(Transform parent, string label, Material front, Material back, Material edge)
        {
            var root = new GameObject("Card " + label);
            root.transform.SetParent(parent, false);
            var view = root.AddComponent<CardView>();
            view._front = CreatePart(PrimitiveType.Quad, "Front", root.transform, new Vector3(0f, Thickness * 0.5f + 0.0002f, 0f), new Vector3(90f, 0f, 0f), new Vector3(Width, Height, 1f), front);
            view._back = CreatePart(PrimitiveType.Quad, "Back", root.transform, new Vector3(0f, -Thickness * 0.5f - 0.0002f, 0f), new Vector3(-90f, 0f, 0f), new Vector3(Width, Height, 1f), back);
            CreatePart(PrimitiveType.Cube, "Edge", root.transform, Vector3.zero, Vector3.zero, new Vector3(Width * 0.99f, Thickness, Height * 0.99f), edge);
            return view;
        }

        public static Quaternion Orientation(Quaternion slotRotation, bool faceUp)
        {
            return faceUp ? slotRotation : slotRotation * FaceDown;
        }

        public static Vector3 RestPosition(Transform slot, float stackOffset = 0f)
        {
            return slot.position + Vector3.up * (Thickness * 0.5f + 0.0006f + stackOffset);
        }

        public IEnumerator MoveTo(Vector3 position, Quaternion rotation, float duration, float arc)
        {
            return Tween.Move(transform, position, rotation, duration, arc);
        }

        public IEnumerator Flip(bool faceUp, float duration)
        {
            Quaternion slotRotation = transform.rotation * (IsFaceUp() ? Quaternion.identity : Quaternion.Inverse(FaceDown));
            return Tween.Move(transform, transform.position, Orientation(slotRotation, faceUp), duration, 0.06f);
        }

        public void MarkCombination(Material material)
        {
            var line = new GameObject("CombinationOutline").AddComponent<LineRenderer>();
            line.transform.SetParent(transform, false);
            line.useWorldSpace = false;
            line.loop = true;
            line.widthMultiplier = 0.0045f;
            line.sharedMaterial = material;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            float x = Width * 0.52f;
            float z = Height * 0.52f;
            const float y = 0.005f;
            line.positionCount = 4;
            line.SetPositions(new[] { new Vector3(-x, y, -z), new Vector3(x, y, -z),
                new Vector3(x, y, z), new Vector3(-x, y, z) });
        }

        internal int? SigilId { get; set; }
        internal bool FaceArtworkVisible => _front.enabled;

        internal void ShowFaceArtwork(bool visible) => _front.enabled = visible;

        public bool IsFaceUp()
        {
            return Vector3.Dot(transform.up, Vector3.up) > 0f;
        }

        private static MeshRenderer CreatePart(PrimitiveType type, string name, Transform parent, Vector3 position, Vector3 euler, Vector3 scale, Material material)
        {
            GameObject part = GameObject.CreatePrimitive(type);
            part.name = name;
            Destroy(part.GetComponent<Collider>());
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localEulerAngles = euler;
            part.transform.localScale = scale;
            var renderer = part.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = type == PrimitiveType.Cube ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return renderer;
        }
    }
}
