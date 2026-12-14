using System;
using LastGamble.Core;
using UnityEngine;

namespace LastGamble.Presentation
{
    public sealed class SigilCardArt : IDisposable
    {
        private readonly Texture2D[] _faces = new Texture2D[SigilCard.Count];
        private readonly bool[] _generated = new bool[SigilCard.Count];

        private static readonly Color32[] s_paper =
        {
            new Color32(154,117,59,255), new Color32(124,124,121,255),
            new Color32(73,110,124,255), new Color32(143,77,69,255), new Color32(88,42,49,255)
        };

        private static readonly string[] s_numbers =
        {
            "010/110/010/010/111", "111/001/111/100/111", "111/001/011/001/111", "101/101/111/001/001",
            "111/100/111/001/111", "111/100/111/101/111", "111/001/010/010/010", "111/101/111/101/111"
        };

        private static readonly string[] s_symbols =
        {
            "0001000/0011100/0001000/0011100/0011100/0011100/0111110",
            "0011100/0100010/0100110/0011100/0110010/0100010/0011100",
            "0000000/0011100/0100010/1011101/0100010/0011100/0000000",
            "0111110/1100011/1010101/1000001/0100010/0011100/0001000",
            "0011100/0100010/1010101/1000001/0111110/0010100/0011100"
        };

        private Texture2D _omenEye;
        private Texture2D _back;
        private bool _backLoaded;

        private const string PhaseThreeArt = "PrototypeCards/Phase3/";

        public Texture2D Back
        {
            get
            {
                if (!_backLoaded)
                {
                    _back = Resources.Load<Texture2D>(PhaseThreeArt + "card_back");
                    _backLoaded = true;
                }
                return _back;
            }
        }

        public static string FaceResource(SigilCard card) =>
            PhaseThreeArt + "card_" + (card.IsReaper ? SigilCard.NormalCount : card.Id).ToString("00");

        public Texture2D OmenEye()
        {
            if (_omenEye != null)
                return _omenEye;
            string[] rows = s_symbols[(int)CardSuit.Eye].Split('/');
            _omenEye = new Texture2D(7, 7, TextureFormat.RGBA32, false)
            {
                name = "OmenEye",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            for (int y = 0; y < 7; y++)
            for (int x = 0; x < 7; x++)
                _omenEye.SetPixel(x, 6 - y, rows[y][x] == '1' ? Color.white : Color.clear);
            _omenEye.Apply(false, true);
            return _omenEye;
        }

        public Texture2D Face(SigilCard card)
        {
            int id = card.Id;
            if (_faces[id] != null)
                return _faces[id];

            Texture2D texture = Resources.Load<Texture2D>(FaceResource(card));
            if (texture == null)
                texture = Resources.Load<Texture2D>("PrototypeCards/card_" + id.ToString("00"));
            if (texture == null)
            {
                texture = Generate(card);
                _generated[id] = true;
            }

            _faces[id] = texture;
            return texture;
        }

        public void Dispose()
        {
            if (_omenEye != null)
                UnityEngine.Object.Destroy(_omenEye);
            for (int i = 0; i < _faces.Length; i++)
            {
                if (_generated[i] && _faces[i] != null)
                    UnityEngine.Object.Destroy(_faces[i]);
                _faces[i] = null;
            }
        }

        private static Texture2D Generate(SigilCard card)
        {
            const int width = PixelArt.CardWidth;
            const int height = PixelArt.CardHeight;
            Color32 paper = s_paper[(int)card.Suit];
            var dark = new Color32(26, 22, 19, 255);
            var ink = new Color32(252, 238, 205, 255);
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    int edge = Mathf.Min(Mathf.Min(x, width - 1 - x), Mathf.Min(y, height - 1 - y));
                    int grain = ((x * 113 + y * 79 + x * y * 11) % 15) - 7;
                    pixels[y * width + x] = edge <= 1 ? dark : edge == 3 ? ink
                        : new Color32((byte)(paper.r + grain), (byte)(paper.g + grain), (byte)(paper.b + grain), 255);
                }
            }

            if (card.IsReaper)
                Stamp(s_symbols[(int)card.Suit], 8, 17, 5);
            else
            {
                Stamp(s_numbers[card.Number - 1], 15, 23, 7);
                Stamp(s_symbols[(int)card.Suit], 19, 6, 2);
            }

            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = "Prototype card " + card.Label,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;

            void Stamp(string pattern, int left, int bottom, int scale)
            {
                string[] rows = pattern.Split('/');
                for (int y = 0; y < rows.Length; y++)
                {
                    for (int x = 0; x < rows[y].Length; x++)
                    {
                        if (rows[y][x] != '1')
                            continue;
                        for (int dy = 0; dy < scale; dy++)
                        {
                            for (int dx = 0; dx < scale; dx++)
                            {
                                int px = left + x * scale + dx;
                                int py = bottom + (rows.Length - 1 - y) * scale + dy;
                                pixels[py * width + px] = ink;
                            }
                        }
                    }
                }
            }
        }
    }
}

