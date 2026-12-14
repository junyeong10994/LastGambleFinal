using LastGamble.Core;
using UnityEngine;

namespace LastGamble.Presentation
{
    public sealed class TableLayout : MonoBehaviour
    {
        [SerializeField] private Transform deck;
        [Tooltip("사신전: 사신이 맞은편에 앉으므로 덱이 테이블 위 이 자리에 놓인다")]
        [SerializeField] private Transform reaperDeck;
        [SerializeField] private GameObject reaperDeckVisual;
        [SerializeField] private Transform community;
        [SerializeField] private Transform pot;
        [SerializeField] private Transform[] playerCards = new Transform[2];
        [SerializeField] private Transform[] opponentCards = new Transform[2];
        [SerializeField] private Transform playerDraw;
        [SerializeField] private Transform opponentDraw;

        [Header("촛불 (목숨, 5개씩 줄)")]
        [SerializeField] private Transform playerCandles;
        [SerializeField] private Transform opponentCandles;
        [SerializeField] private float candleSpacing = 0.045f;
        [SerializeField] private float candleRowSpacing = 0.055f;
        [SerializeField] private int candleColumns = 5;

        [Header("총알 (판돈, 세워 둔다)")]
        [SerializeField] private Transform playerBullets;
        [SerializeField] private Transform opponentBullets;
        [SerializeField] private float bulletSpacing = 0.023f;
        [SerializeField] private float bulletRowSpacing = 0.03f;
        [SerializeField] private int bulletColumns = 6;

        [Header("판돈 (걸린 총알을 눕혀 놓는다)")]
        [SerializeField] private float potSpacing = 0.034f;
        [SerializeField] private int potColumns = 5;

        [Header("아이템 (2칸)")]
        [SerializeField] private Transform playerItems;
        [SerializeField] private Transform opponentItems;
        [SerializeField] private float itemSpacing = 0.075f;
        [SerializeField] private float itemRowSpacing = 0.07f;
        [SerializeField] private int itemColumns = 4;

        [Header("리볼버")]
        [Tooltip("평소 리볼버가 눕혀져 있는 자리")]
        [SerializeField] private Transform revolverRest;
        [Tooltip("내가 쏠 때 리볼버를 드는 자리 (카메라 앞)")]
        [SerializeField] private Transform playerAim;
        [Tooltip("상대가 쏠 때 리볼버가 떠 있는 자리 (상대 가슴 앞)")]
        [SerializeField] private Transform opponentAim;
        [Tooltip("상대 얼굴 (내가 겨누는 곳)")]
        [SerializeField] private Transform opponentHead;

        private bool _useReaperDeck;

        public Transform Deck => _useReaperDeck && reaperDeck != null ? reaperDeck : deck;

        public Transform Community => community;

        public Transform Pot => pot;

        public Transform RevolverRest => revolverRest;

        public Transform PlayerAim => playerAim;

        public Transform OpponentAim => opponentAim;

        public Transform OpponentHead => opponentHead;

        public void UseReaperDeck(bool use, bool showVisual = true)
        {
            _useReaperDeck = use;
            if (reaperDeckVisual != null)
            {
                reaperDeckVisual.SetActive(use && showVisual);
            }
        }

        public Transform GetCardSlot(Seat seat, int index)
        {
            return seat == Seat.Player ? playerCards[index] : opponentCards[index];
        }

        public Transform GetCandleRow(Seat seat)
        {
            return seat == Seat.Player ? playerCandles : opponentCandles;
        }

        public Vector3 GetCandlePosition(Seat seat, int index)
        {
            Transform anchor = GetCandleRow(seat);
            int columns = Mathf.Max(1, candleColumns);
            int row = index / columns;
            int column = index % columns;
            float x = (column - (columns - 1) * 0.5f) * candleSpacing;
            return anchor.position + anchor.right * x - anchor.forward * (row * candleRowSpacing);
        }

        public Vector3 GetBulletPosition(Seat seat, int index)
        {
            Transform anchor = seat == Seat.Player ? playerBullets : opponentBullets;
            if (anchor == null)
            {
                return GetCandleRow(seat).position;
            }

            int columns = Mathf.Max(1, bulletColumns);
            int row = index / columns;
            int column = index % columns;
            return anchor.position + anchor.right * (column * bulletSpacing) - anchor.forward * (row * bulletRowSpacing);
        }

        public Vector3 GetPotPosition(int index, int count)
        {
            int columns = Mathf.Max(1, potColumns);
            int rows = Mathf.Max(1, (count + columns - 1) / columns);
            int row = index / columns;
            int column = index % columns;
            int inRow = Mathf.Min(columns, count - row * columns);
            float x = (column - (inRow - 1) * 0.5f) * potSpacing * 0.5f;
            float z = (row - (rows - 1) * 0.5f) * potSpacing - BulletView.Height * 0.5f;
            return pot.position + pot.right * x + pot.forward * z + Vector3.up * 0.0055f;
        }

        public Vector3 GetItemPosition(Seat seat, int index)
        {
            Transform anchor = seat == Seat.Player ? playerItems : opponentItems;
            if (anchor == null)
            {
                return GetCandleRow(seat).position;
            }

            int columns = Mathf.Max(1, itemColumns);
            int row = index / columns;
            int column = index % columns;
            return anchor.position + anchor.right * (column * itemSpacing) - anchor.forward * (row * itemRowSpacing);
        }
    }
}
