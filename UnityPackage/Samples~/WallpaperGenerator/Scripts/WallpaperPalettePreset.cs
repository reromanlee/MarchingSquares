using UnityEngine;

namespace reromanlee.MarchingSquares.Samples.WallpaperGenerator
{
    /// <summary>
    /// Built-in color palette themes for the layered Marching Squares wallpaper generator.
    /// </summary>
    public enum WallpaperPaletteId
    {
        CrimsonDusk = 0,
        OceanDepth = 1,
        TopoEmerald = 2,
        SlateMono = 3
    }

    /// <summary>
    /// Five-stop gradient palette with background and contour accent colors.
    /// </summary>
    public readonly struct WallpaperPalettePreset
    {
        private readonly Color _stop0;
        private readonly Color _stop1;
        private readonly Color _stop2;
        private readonly Color _stop3;
        private readonly Color _stop4;

        public string DisplayName { get; }
        public Color BackgroundColor { get; }
        public Color32 ContourLineColor { get; }

        private WallpaperPalettePreset(
            string displayName,
            Color backgroundColor,
            Color32 contourLineColor,
            Color stop0,
            Color stop1,
            Color stop2,
            Color stop3,
            Color stop4)
        {
            DisplayName = displayName;
            BackgroundColor = backgroundColor;
            ContourLineColor = contourLineColor;
            _stop0 = stop0;
            _stop1 = stop1;
            _stop2 = stop2;
            _stop3 = stop3;
            _stop4 = stop4;
        }

        public static WallpaperPalettePreset Get(WallpaperPaletteId id)
        {
            switch (id)
            {
                case WallpaperPaletteId.OceanDepth:
                    return new WallpaperPalettePreset(
                        "Ocean Depth",
                        FromHex(0x07, 0x13, 0x24),
                        new Color32(170, 240, 234, 130),
                        FromHex(0x0B, 0x1D, 0x33),
                        FromHex(0x12, 0x36, 0x54),
                        FromHex(0x1B, 0x5A, 0x7A),
                        FromHex(0x2A, 0x88, 0x9E),
                        FromHex(0x57, 0xBF, 0xB8));

                case WallpaperPaletteId.TopoEmerald:
                    return new WallpaperPalettePreset(
                        "Topo Emerald",
                        FromHex(0x09, 0x16, 0x11),
                        new Color32(210, 240, 200, 130),
                        FromHex(0x0F, 0x21, 0x1B),
                        FromHex(0x17, 0x3B, 0x2E),
                        FromHex(0x23, 0x5B, 0x44),
                        FromHex(0x3D, 0x84, 0x5D),
                        FromHex(0x76, 0xB3, 0x7C));

                case WallpaperPaletteId.SlateMono:
                    return new WallpaperPalettePreset(
                        "Slate Mono",
                        FromHex(0x0B, 0x0E, 0x14),
                        new Color32(228, 234, 242, 130),
                        FromHex(0x12, 0x15, 0x1C),
                        FromHex(0x25, 0x2B, 0x36),
                        FromHex(0x3E, 0x47, 0x56),
                        FromHex(0x63, 0x6F, 0x82),
                        FromHex(0x9B, 0xA6, 0xB8));

                case WallpaperPaletteId.CrimsonDusk:
                default:
                    return new WallpaperPalettePreset(
                        "Crimson Dusk",
                        FromHex(0x1C, 0x0D, 0x26),
                        new Color32(242, 184, 181, 120),
                        FromHex(0x26, 0x12, 0x32),
                        FromHex(0x40, 0x18, 0x35),
                        FromHex(0x5C, 0x1F, 0x35),
                        FromHex(0x7A, 0x25, 0x32),
                        FromHex(0x9C, 0x2F, 0x2C));
            }
        }

        public Color Evaluate(float t)
        {
            float clamped = Mathf.Clamp01(t);
            float scaled = clamped * 4.0f;
            int segment = Mathf.Min(3, Mathf.FloorToInt(scaled));
            float localT = scaled - segment;

            switch (segment)
            {
                case 0:
                    return Color.LerpUnclamped(_stop0, _stop1, localT);
                case 1:
                    return Color.LerpUnclamped(_stop1, _stop2, localT);
                case 2:
                    return Color.LerpUnclamped(_stop2, _stop3, localT);
                default:
                    return Color.LerpUnclamped(_stop3, _stop4, localT);
            }
        }

        private static Color FromHex(byte r, byte g, byte b)
        {
            return new Color(r / 255.0f, g / 255.0f, b / 255.0f, 1.0f);
        }
    }
}
