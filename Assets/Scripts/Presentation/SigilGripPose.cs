using LastGamble.Game;
using UnityEngine;

namespace LastGamble.Presentation
{
    internal enum SigilGripKey { Rest, Reach, Pack, Filter, Lighter, Box, Drawer, Match, Bottle, Cap, SharedProp }

    // Joint angles are authored in the digit's own bend plane. Each rig supplies that plane.
    internal static class SigilGripPose
    {
        internal static bool Enabled => true;

        internal readonly struct Digit
        {
            internal readonly Vector3 Flex;
            internal readonly float Spread;

            internal Digit(float baseFlex, float middleFlex, float endFlex, float spread)
            {
                Flex = new Vector3(baseFlex,middleFlex,endFlex);
                Spread = spread;
            }
        }

        internal readonly struct Key
        {
            private readonly Digit _thumb, _index, _middle, _ring, _little;
            internal Key(Digit thumb, Digit index, Digit middle, Digit ring, Digit little)
            {
                (_thumb,_index,_middle,_ring,_little) = (thumb,index,middle,ring,little);
            }

            internal Digit this[int digit] => digit switch
            {
                0 => _thumb, 1 => _index, 2 => _middle, 3 => _ring, _ => _little
            };
        }

        private static readonly Key[] Keys =
        {
            // Thumb / index / middle / ring / little. Distal joints relax at rest.
            new Key(new(6,12,7,0), new(8,14,8,0), new(11,18,10,0), new(14,20,11,0), new(17,23,14,0)),
            new Key(new(8,14,8,-8), new(12,14,8,2), new(16,18,11,0), new(20,24,13,-2), new(26,30,16,-3)),
            new Key(new(23,18,12,-11), new(26,38,17,4), new(32,46,21,1), new(39,50,24,-3), new(47,54,28,-7)),
            new Key(new(23,28,15,15), new(25,52,28,-9), new(34,47,25,-3), new(47,59,32,-6), new(56,62,36,-8)),
            new Key(new(30,23,12,7), new(26,39,21,-2), new(47,58,27,0), new(49,64,34,-3), new(53,66,38,-6)),
            new Key(new(27,13,9,-14), new(39,43,18,4), new(47,50,23,1), new(51,54,27,-4), new(59,55,29,-8)),
            new Key(new(25,18,15,12), new(26,45,20,-5), new(26,33,13,-1), new(37,43,20,-4), new(49,51,26,-7)),
            new Key(new(26,27,18,14), new(23,48,32,-11), new(33,49,28,-4), new(44,57,34,-5), new(55,63,37,-8)),
            new Key(new(19,20,12,-14), new(31,59,23,5), new(43,63,29,1), new(51,64,31,-4), new(55,66,36,-8)),
            new Key(new(27,25,18,12), new(32,49,25,-9), new(34,54,26,-2), new(48,55,28,-6), new(52,59,33,-8)),
            new Key(new(34,27,17,-6), new(41,57,28,-4), new(58,71,32,-2), new(64,73,36,-4), new(69,74,39,-7))
        };

        internal static Key Get(SigilGripKey key) => Keys[(int)key];
    }
}