// ---------------------------------------------------------------------------
//  BitmapFont.cs - a tiny built-in 5x7 pixel font used for the numbers that
//  live inside the world (dial digits, plate numbers).  Keeping these in engine
//  code means the puzzles still read correctly even if no system font is found.
// ---------------------------------------------------------------------------
using System.Collections.Generic;
using UnityEngine;

namespace KittyZoo
{
    public static class BitmapFont
    {
        const int GlyphW = 5;
        const int GlyphH = 7;

        static readonly Dictionary<char, string[]> Glyphs = new Dictionary<char, string[]>
        {
            { '0', new[] { "01110", "10001", "10011", "10101", "11001", "10001", "01110" } },
            { '1', new[] { "00100", "01100", "00100", "00100", "00100", "00100", "01110" } },
            { '2', new[] { "01110", "10001", "00001", "00010", "00100", "01000", "11111" } },
            { '3', new[] { "11111", "00010", "00100", "00010", "00001", "10001", "01110" } },
            { '4', new[] { "00010", "00110", "01010", "10010", "11111", "00010", "00010" } },
            { '5', new[] { "11111", "10000", "11110", "00001", "00001", "10001", "01110" } },
            { '6', new[] { "00110", "01000", "10000", "11110", "10001", "10001", "01110" } },
            { '7', new[] { "11111", "00001", "00010", "00100", "01000", "01000", "01000" } },
            { '8', new[] { "01110", "10001", "10001", "01110", "10001", "10001", "01110" } },
            { '9', new[] { "01110", "10001", "10001", "01111", "00001", "00010", "01100" } },
            { ':', new[] { "00000", "00100", "00100", "00000", "00100", "00100", "00000" } },
            { '-', new[] { "00000", "00000", "00000", "11111", "00000", "00000", "00000" } },
            { '/', new[] { "00001", "00010", "00010", "00100", "01000", "01000", "10000" } },
            { ' ', new[] { "00000", "00000", "00000", "00000", "00000", "00000", "00000" } }
        };

        static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        /// <summary>Build (or reuse) a sprite that shows <paramref name="text"/>.</summary>
        public static Sprite Make(string text, Color colour, int pixelScale)
        {
            if (string.IsNullOrEmpty(text)) text = " ";
            if (pixelScale < 1) pixelScale = 1;
            string key = text + "|" + ColorUtility.ToHtmlStringRGBA(colour) + "|" + pixelScale;
            Sprite cached;
            if (Cache.TryGetValue(key, out cached) && cached != null) return cached;

            int pad = pixelScale;
            int w = text.Length * (GlyphW + 1) * pixelScale + pad * 2 - pixelScale;
            int h = GlyphH * pixelScale + pad * 2;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color32[] px = new Color32[w * h];
            Color32 clear = new Color32(0, 0, 0, 0);
            for (int i = 0; i < px.Length; i++) px[i] = clear;
            Color32 ink = colour;

            int cursor = pad;
            for (int ci = 0; ci < text.Length; ci++)
            {
                string[] rows;
                if (!Glyphs.TryGetValue(text[ci], out rows)) rows = Glyphs[' '];
                for (int gy = 0; gy < GlyphH; gy++)
                {
                    string row = rows[gy];
                    for (int gx = 0; gx < GlyphW; gx++)
                    {
                        if (row[gx] != '1') continue;
                        // texture space has y going up, glyph rows go down
                        int baseX = cursor + gx * pixelScale;
                        int baseY = pad + (GlyphH - 1 - gy) * pixelScale;
                        for (int sy = 0; sy < pixelScale; sy++)
                        {
                            for (int sx = 0; sx < pixelScale; sx++)
                            {
                                int x = baseX + sx;
                                int y = baseY + sy;
                                if (x < 0 || y < 0 || x >= w || y >= h) continue;
                                px[y * w + x] = ink;
                            }
                        }
                    }
                }
                cursor += (GlyphW + 1) * pixelScale;
            }

            tex.SetPixels32(px);
            tex.Apply();
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            Sprite s = Sprite.Create(tex, new Rect(0f, 0f, w, h), new Vector2(0.5f, 0.5f),
                GameConfig.PixelsPerUnit, 0, SpriteMeshType.FullRect);
            s.name = "digit_" + text;
            Cache[key] = s;
            return s;
        }
    }
}
