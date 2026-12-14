using System.Collections.Generic;
using LastGamble.Core;
using LastGamble.Presentation;
using UnityEngine;
using UnityEngine.UI;

namespace LastGamble.UI
{
    internal static class SigilIllustrations
    {
        internal static readonly Color Brass = new Color(.64f, .43f, .23f);
        internal static readonly Color Ink = new Color(.95f, .88f, .75f);
        internal static readonly Color Sample = new Color(.45f, .68f, .71f);
        internal static readonly Color Panel = new Color(.095f, .069f, .056f, .96f);

        internal static RectTransform Place(Transform parent, string name, Vector2 at, Vector2 size)
        {
            var node = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)node.transform;
            rect.SetParent(parent, false);
            rect.anchoredPosition = at;
            rect.sizeDelta = size;
            return rect;
        }

        internal static Text Text(Transform parent, string name, string value, Vector2 at, Vector2 size, int font,
            TextAnchor align = TextAnchor.MiddleCenter)
        {
            var text = Place(parent, name, at, size).gameObject.AddComponent<Text>();
            text.font = UIFonts.Korean;
            text.fontSize = font;
            text.alignment = align;
            text.color = Ink;
            text.text = value;
            text.raycastTarget = false;
            return text;
        }

        internal static RawImage Image(Transform parent, string name, Texture texture, Vector2 at, Vector2 size)
        {
            var image = Place(parent, name, at, size).gameObject.AddComponent<RawImage>();
            image.texture = texture;
            image.raycastTarget = false;
            return image;
        }

        internal static Texture2D Prop(string name) => Resources.Load<Texture2D>("SigilUI161/" + name);

        internal static void Cards(Transform parent, SigilCardArt art, IReadOnlyList<SigilCard> cards,
            Vector2 at, float width, int sample = -1, bool showBack = false)
        {
            int count = cards.Count + (showBack ? 1 : 0);
            float height = width * 18f / 13f;
            for (int i = 0; i < count; i++)
            {
                var border = Place(parent, i == sample ? "ExampleCard" : "CardArt",
                    at + Vector2.right * ((i - (count - 1) * .5f) * (width + 8f)),
                    new Vector2(width + 4f, height + 4f)).gameObject.AddComponent<Image>();
                border.color = i == sample ? Sample : Brass;
                border.raycastTarget = false;
                Image(border.transform, "Face", i < cards.Count ? art.Face(cards[i]) : art.Back,
                    Vector2.zero, new Vector2(width, height));
            }
        }
    }
}
