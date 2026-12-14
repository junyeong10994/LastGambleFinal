using System;
using System.Collections.Generic;

namespace LastGamble.Core
{
    public sealed class Deck
    {
        public static void Shuffle<T>(IList<T> list, IRandom random)
        {
            if (list == null)
            {
                throw new ArgumentNullException(nameof(list));
            }

            if (random == null)
            {
                throw new ArgumentNullException(nameof(random));
            }

            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                T temp = list[i];
                list[i] = list[j];
                list[j] = temp;
            }
        }
    }
}
