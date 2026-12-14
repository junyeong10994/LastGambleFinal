using LastGamble.Core;

namespace LastGamble.Data
{
    public static class OpponentInfo
    {
        public static string DisplayName(OpponentId id)
        {
            switch (id)
            {
                case OpponentId.Player2:
                    return "플레이어 2 (47세, 가정주부)";
                case OpponentId.Player3:
                    return "플레이어 3 (28세, 건달)";
                case OpponentId.Player4:
                    return "플레이어 4 (62세, 사업가)";
                case OpponentId.Reaper:
                    return "사신";
                default:
                    return id.ToString();
            }
        }

        public static string ShortName(OpponentId id)
        {
            switch (id)
            {
                case OpponentId.Player2:
                    return "가정주부";
                case OpponentId.Player3:
                    return "건달";
                case OpponentId.Player4:
                    return "사업가";
                case OpponentId.Reaper:
                    return "사신";
                default:
                    return id.ToString();
            }
        }
    }
}
