using System.Collections.Generic;
using LastGamble.Core;
using UnityEngine;

namespace LastGamble.Presentation
{
    public static class PixelArt
    {
        public const int CardWidth = 52;
        public const int CardHeight = 72;

        private static readonly string[][] Digits =
        {
            new[] { " ### ", "#   #", "#  ##", "# # #", "##  #", "#   #", " ### " },
            new[] { "  #  ", " ##  ", "  #  ", "  #  ", "  #  ", "  #  ", " ### " },
            new[] { " ### ", "#   #", "    #", "   # ", "  #  ", " #   ", "#####" },
            new[] { "#####", "   # ", "  #  ", "   # ", "    #", "#   #", " ### " },
            new[] { "   # ", "  ## ", " # # ", "#  # ", "#####", "   # ", "   # " },
            new[] { "#####", "#    ", "#### ", "    #", "    #", "#   #", " ### " },
            new[] { "  ## ", " #   ", "#    ", "#### ", "#   #", "#   #", " ### " },
            new[] { "#####", "    #", "   # ", "  #  ", " #   ", " #   ", " #   " },
            new[] { " ### ", "#   #", "#   #", " ### ", "#   #", "#   #", " ### " },
            new[] { " ### ", "#   #", "#   #", " ####", "    #", "   # ", " ##  " },
        };

        private static readonly string[] Skull =
        {
            "  #######  ",
            " ######### ",
            "###########",
            "##   #   ##",
            "#    #    #",
            "##   #   ##",
            "##### #####",
            " ####.#### ",
            "  #######  ",
            "   #####   ",
            "   # # #   ",
            "   #####   ",
        };

        private static readonly Color32 PaperBg = new Color32(222, 214, 194, 255);
        private static readonly Color32 PaperInk = new Color32(26, 22, 20, 255);
        private static readonly Color32 PaperBorder = new Color32(120, 104, 86, 255);
        private static readonly Color32 NightBg = new Color32(26, 24, 28, 255);
        private static readonly Color32 NightInk = new Color32(222, 214, 194, 255);
        private static readonly Color32 NightBorder = new Color32(104, 94, 84, 255);
        private static readonly Color32 ReaperBg = new Color32(52, 10, 14, 255);
        private static readonly Color32 Bone = new Color32(214, 202, 172, 255);
        private static readonly Color32 BackBg = new Color32(64, 18, 22, 255);
        private static readonly Color32 BackLine = new Color32(110, 38, 36, 255);

        private static readonly Dictionary<int, Texture2D> s_runtimeFaces = new Dictionary<int, Texture2D>();
        private static Texture2D s_runtimeBack;

        public static Texture2D GetRuntimeFace(Card card)
        {
            if (!s_runtimeFaces.TryGetValue(card.Id, out Texture2D texture) || texture == null)
            {
                texture = CreateCardFace(card);
                s_runtimeFaces[card.Id] = texture;
            }

            return texture;
        }

        public static Texture2D GetRuntimeBack()
        {
            if (s_runtimeBack == null)
            {
                s_runtimeBack = CreateCardBack();
            }

            return s_runtimeBack;
        }

        public static Texture2D CreateCardFace(Card card)
        {
            int w = CardWidth;
            int h = CardHeight;
            var px = new Color32[w * h];
            bool white = !card.IsReaper && card.Color == CardColor.White;
            Color32 bg = card.IsReaper ? ReaperBg : white ? PaperBg : NightBg;
            Color32 ink = card.IsReaper ? Bone : white ? PaperInk : NightInk;
            Color32 border = card.IsReaper ? Bone : white ? PaperBorder : NightBorder;

            Fill(px, bg);
            AddGrime(px, w, h, card.Id * 7919 + 17, 0.12f, 8);
            DrawRect(px, w, h, 0, 0, w, h, border);
            DrawRect(px, w, h, 1, 1, w - 2, h - 2, border);
            DrawRect(px, w, h, 3, 3, w - 6, h - 6, Shade(border, 0.7f));

            if (card.IsReaper)
            {
                DrawBitmap(px, w, h, Skull, (w - Skull[0].Length * 3) / 2, (h - Skull.Length * 3) / 2, 3, ink);
                DrawBitmap(px, w, h, Skull, 5, 5, 1, ink);
                DrawBitmap(px, w, h, Skull, w - 5 - Skull[0].Length, h - 5 - Skull.Length, 1, ink);
            }
            else
            {
                string number = card.Number.ToString();
                int scale = 4;
                int textWidth = TextWidth(number, scale);
                DrawNumber(px, w, h, number, (w - textWidth) / 2, (h - 7 * scale) / 2, scale, ink);
                DrawNumber(px, w, h, number, 5, 5, 1, ink);
                DrawNumber(px, w, h, number, w - 5 - TextWidth(number, 1), h - 5 - 7, 1, ink);
            }

            return ToTexture(px, w, h, "Card_" + card, TextureWrapMode.Clamp);
        }

        public static Texture2D CreateCardBack()
        {
            int w = CardWidth;
            int h = CardHeight;
            var px = new Color32[w * h];
            Fill(px, BackBg);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    if ((x + y) % 6 == 0 || (x - y + 600) % 6 == 0)
                    {
                        px[(h - 1 - y) * w + x] = BackLine;
                    }
                }
            }

            AddGrime(px, w, h, 4242, 0.2f, 12);
            DrawRect(px, w, h, 0, 0, w, h, Bone);
            DrawRect(px, w, h, 2, 2, w - 4, h - 4, Shade(Bone, 0.55f));
            DrawBitmap(px, w, h, Skull, (w - Skull[0].Length * 2) / 2, (h - Skull.Length * 2) / 2, 2, Shade(Bone, 0.8f));
            return ToTexture(px, w, h, "Card_Back", TextureWrapMode.Clamp);
        }

        public static Texture2D CreateSmoke()
        {
            const int size = 16;
            var px = new Color32[size * size];
            float center = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float distance = Mathf.Sqrt((x - center) * (x - center) + (y - center) * (y - center)) / (size * 0.5f);
                    float alpha = Mathf.Clamp01(1f - distance);
                    alpha = Mathf.Floor(alpha * 4f) / 4f;
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255));
                }
            }

            return ToTexture(px, size, size, "Smoke", TextureWrapMode.Clamp);
        }

        private static Texture2D ToTexture(Color32[] px, int w, int h, string name, TextureWrapMode wrap)
        {
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = name,
                filterMode = FilterMode.Point,
                wrapMode = wrap,
                anisoLevel = 0,
            };
            texture.SetPixels32(px);
            texture.Apply(false);
            return texture;
        }

        private static void Fill(Color32[] px, Color32 color)
        {
            for (int i = 0; i < px.Length; i++)
            {
                px[i] = color;
            }
        }

        private static void AddGrime(Color32[] px, int w, int h, int seed, float coverage, int strength)
        {
            var random = new System.Random(seed);
            for (int i = 0; i < px.Length; i++)
            {
                if (random.NextDouble() > coverage)
                {
                    continue;
                }

                int delta = random.Next(-strength, strength + 1);
                Color32 c = px[i];
                px[i] = new Color32(Clamp(c.r + delta), Clamp(c.g + delta), Clamp(c.b + delta), c.a);
            }
        }

        private static void DrawRect(Color32[] px, int w, int h, int left, int top, int width, int height, Color32 color)
        {
            for (int x = left; x < left + width; x++)
            {
                Set(px, w, h, x, top, color);
                Set(px, w, h, x, top + height - 1, color);
            }

            for (int y = top; y < top + height; y++)
            {
                Set(px, w, h, left, y, color);
                Set(px, w, h, left + width - 1, y, color);
            }
        }

        private static int TextWidth(string number, int scale)
        {
            return (number.Length * 5 + (number.Length - 1)) * scale;
        }

        private static void DrawNumber(Color32[] px, int w, int h, string number, int left, int top, int scale, Color32 color)
        {
            int x = left;
            foreach (char ch in number)
            {
                DrawBitmap(px, w, h, Digits[ch - '0'], x, top, scale, color);
                x += 6 * scale;
            }
        }

        private static void DrawBitmap(Color32[] px, int w, int h, string[] rows, int left, int top, int scale, Color32 color)
        {
            for (int row = 0; row < rows.Length; row++)
            {
                for (int col = 0; col < rows[row].Length; col++)
                {
                    if (rows[row][col] != '#')
                    {
                        continue;
                    }

                    for (int sy = 0; sy < scale; sy++)
                    {
                        for (int sx = 0; sx < scale; sx++)
                        {
                            Set(px, w, h, left + col * scale + sx, top + row * scale + sy, color);
                        }
                    }
                }
            }
        }

        private static void Set(Color32[] px, int w, int h, int x, int yFromTop, Color32 color)
        {
            if (x < 0 || x >= w || yFromTop < 0 || yFromTop >= h)
            {
                return;
            }

            px[(h - 1 - yFromTop) * w + x] = color;
        }

        private static Color32 Shade(Color32 c, float factor)
        {
            return new Color32(Clamp(c.r * factor), Clamp(c.g * factor), Clamp(c.b * factor), c.a);
        }

        private static byte Clamp(float value)
        {
            return (byte)Mathf.Clamp(Mathf.RoundToInt(value), 0, 255);
        }
    }
}
