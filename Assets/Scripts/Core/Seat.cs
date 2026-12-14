namespace LastGamble.Core
{
    public enum Seat
    {
        Player = 0,
        Opponent = 1,
    }

    public static class SeatExtensions
    {
        public static Seat Other(this Seat seat)
        {
            return seat == Seat.Player ? Seat.Opponent : Seat.Player;
        }
    }
}
