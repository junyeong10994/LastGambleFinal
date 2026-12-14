using LastGamble.Core;
using LastGamble.Presentation;
using UnityEngine;

namespace LastGamble.Data
{
    [CreateAssetMenu(menuName = "Last Gamble/Card Art", fileName = "CardArt")]
    public sealed class CardArt : ScriptableObject
    {
        [Tooltip("Card.Id 순서 (0~9 흰 1~10, 10~19 검 1~10, 20~21 사신)")]
        [SerializeField] private Texture2D[] faces = new Texture2D[Card.TotalCount];
        [SerializeField] private Texture2D back;

        public Texture2D Back => back != null ? back : PixelArt.GetRuntimeBack();

        public Texture2D GetFace(Card card)
        {
            if (faces != null && card.Id < faces.Length && faces[card.Id] != null)
            {
                return faces[card.Id];
            }

            return PixelArt.GetRuntimeFace(card);
        }

        public void SetTextures(Texture2D[] newFaces, Texture2D newBack)
        {
            faces = newFaces;
            back = newBack;
        }
    }
}
