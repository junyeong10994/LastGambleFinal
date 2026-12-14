using System;

namespace LastGamble.Core
{
    public sealed class CandleLedger
    {
        private readonly int[] _lit = new int[2];
        private readonly int[] _starting = new int[2];

        public CandleLedger(int playerCandles, int opponentCandles)
        {
            if (playerCandles < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(playerCandles), playerCandles, "촛불 수는 0 이상이어야 한다.");
            }

            if (opponentCandles < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(opponentCandles), opponentCandles, "촛불 수는 0 이상이어야 한다.");
            }

            _lit[(int)Seat.Player] = playerCandles;
            _lit[(int)Seat.Opponent] = opponentCandles;
            _starting[(int)Seat.Player] = playerCandles;
            _starting[(int)Seat.Opponent] = opponentCandles;
        }

        public int Get(Seat seat)
        {
            return _lit[(int)seat];
        }

        public int GetStarting(Seat seat)
        {
            return _starting[(int)seat];
        }

        public bool CanRelight(Seat seat)
        {
            return _lit[(int)seat] < _starting[(int)seat];
        }

        public void Relight(Seat seat)
        {
            if (!CanRelight(seat))
            {
                throw new InvalidOperationException(seat + "의 촛불이 모두 켜져 있다 (시작 " + GetStarting(seat) + "개).");
            }

            _lit[(int)seat]++;
        }

        public bool Extinguish(Seat seat)
        {
            if (_lit[(int)seat] <= 0)
            {
                return false;
            }

            _lit[(int)seat]--;
            return true;
        }
    }
}
