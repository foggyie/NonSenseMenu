using System.Collections.Generic;
using UnityEngine;

namespace NonsenseMenu.Menu.Skins
{
    /// <summary>Small generated pixel textures for the Minecraft / Toxic menu style.</summary>
    internal static class MinecraftArt
    {
        private static Sprite _panel, _row, _button, _buttonOn, _tabOn, _tabOff, _toggleOff, _toggleOn;

        private static Sprite Build(Color32[] px, int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Point;
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        }

        private static Color32 Shade(Color32 c, int d)
        {
            return new Color32((byte)Mathf.Clamp(c.r + d, 0, 255), (byte)Mathf.Clamp(c.g + d, 0, 255), (byte)Mathf.Clamp(c.b + d, 0, 255), c.a);
        }

        private static int Hash(int x, int y)
        {
            uint n = (uint)(x * 374761393 + y * 668265263);
            n = (n ^ (n >> 13)) * 1274126177u;
            return (int)(n ^ (n >> 16));
        }

        /// <summary>Purple block texture for the main panel.</summary>
        internal static Sprite Panel()
        {
            if (_panel != null) return _panel;
            const int w = 112, h = 76;
            var px = new Color32[w * h];
            Color32 b = new Color32(78, 46, 126, 255);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int hx = Hash(x / 2, y / 2);
                    int d = ((hx >> 3) % 11) - 5;
                    if (((hx >> 9) & 31) == 0) d -= 16;
                    if (((hx >> 14) & 63) == 0) d += 18;
                    // Faint pixel grid lines every 6 texels.
                    if (x % 6 == 5 || y % 6 == 5) d -= 5;
                    Color32 c = Shade(b, d);
                    // Vignette toward the edges.
                    if (x < 3 || y < 3 || x >= w - 3 || y >= h - 3) c = Shade(b, -22);
                    px[y * w + x] = c;
                }
            }
            _panel = Build(px, w, h);
            return _panel;
        }

        private static Sprite Bevel(Color32 main, int light, int dark, bool topLight = true)
        {
            const int w = 16, h = 16;
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Color32 c = main;
                    bool top = y >= h - 2, bottom = y < 2, left = x < 2, right = x >= w - 2;
                    if (top || left) c = topLight ? Shade(main, light) : Shade(main, dark);
                    if (bottom || right) c = topLight ? Shade(main, dark) : Shade(main, light);
                    if ((top && left) || (bottom && right)) c = Shade(main, topLight ? light : dark);
                    px[y * w + x] = c;
                }
            }
            return Build(px, w, h);
        }

        internal static Sprite Row() { return _row != null ? _row : (_row = Bevel(new Color32(64, 37, 107, 255), 26, -22)); }
        internal static Sprite Button() { return _button != null ? _button : (_button = Bevel(new Color32(108, 70, 168, 255), 34, -32)); }
        internal static Sprite ButtonOn() { return _buttonOn != null ? _buttonOn : (_buttonOn = Bevel(new Color32(48, 150, 122, 255), 48, -32)); }
        internal static Sprite TabOn() { return _tabOn != null ? _tabOn : (_tabOn = Bevel(new Color32(92, 57, 148, 255), 30, -26)); }
        internal static Sprite TabOff() { return _tabOff != null ? _tabOff : (_tabOff = Bevel(new Color32(47, 27, 78, 255), 16, -16)); }
        internal static Sprite ToggleOff() { return _toggleOff != null ? _toggleOff : (_toggleOff = Bevel(new Color32(36, 20, 60, 255), 14, -14)); }
        internal static Sprite ToggleOn() { return _toggleOn != null ? _toggleOn : (_toggleOn = Bevel(new Color32(64, 190, 154, 255), 44, -32)); }

        private static readonly Dictionary<string, Sprite> _cache = new Dictionary<string, Sprite>();

        /// <summary>Simple 1x1 white pixel sprite.</summary>
        internal static Sprite White()
        {
            if (_cache.TryGetValue("w", out Sprite s)) return s;
            var px = new Color32[1];
            px[0] = new Color32(255, 255, 255, 255);
            s = Build(px, 1, 1);
            _cache["w"] = s;
            return s;
        }

        /// <summary>Pixel square outline icon for the Discord button.</summary>
        internal static Sprite Discord()
        {
            const int n = 9;
            if (_cache.TryGetValue("discord", out Sprite s)) return s;
            var px = new Color32[n * n];
            Color32 clear = new Color32(0, 0, 0, 0), white = new Color32(255, 255, 255, 255), mint = new Color32(95, 240, 190, 255);
            string[] rows =
            {
                "..#####..",
                ".#######.",
                "##.###.##",
                "#########",
                "##.###.##",
                "#########",
                ".#######.",
                "..#.#.#..",
                "........."
            };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                    px[(n - 1 - y) * n + x] = rows[y][x] == '#' ? (y == 3 || y == 4 ? mint : white) : clear;
            s = Build(px, n, n);
            _cache["discord"] = s;
            return s;
        }
    }
}
