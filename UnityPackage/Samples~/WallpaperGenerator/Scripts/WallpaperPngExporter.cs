using System;
using reromanlee.MarchingSquares.Platform;
using UnityEngine;

namespace reromanlee.MarchingSquares.Samples.WallpaperGenerator
{
    /// <summary>
    /// Standard 16:9 PNG wallpaper export resolutions.
    /// </summary>
    public enum WallpaperExportResolution
    {
        FullHd1080p = 0,
        Qhd1440p = 1,
        Uhd4k2160p = 2
    }

    /// <summary>
    /// Captures the wallpaper camera into an offscreen MSAA RenderTexture and exports lossless PNG bytes.
    /// </summary>
    public static class WallpaperPngExporter
    {
        public static void ResolveDimensions(WallpaperExportResolution preset, out int width, out int height)
        {
            switch (preset)
            {
                case WallpaperExportResolution.Qhd1440p:
                    width = 2560;
                    height = 1440;
                    break;
                case WallpaperExportResolution.Uhd4k2160p:
                    width = 3840;
                    height = 2160;
                    break;
                case WallpaperExportResolution.FullHd1080p:
                default:
                    width = 1920;
                    height = 1080;
                    break;
            }
        }

        /// <summary>
        /// Renders <paramref name="camera"/> cleanly to PNG bytes without UI overlay chrome.
        /// </summary>
        public static byte[] CaptureCameraToPngBytes(Camera camera, int width, int height)
        {
            if (camera == null)
            {
                throw new ArgumentNullException(nameof(camera));
            }

            if (width < 16 || height < 16)
            {
                throw new ArgumentOutOfRangeException(nameof(width), "Capture dimensions must be at least 16x16.");
            }

            if (MarchingSquaresMaterialFactory.IsHeadless)
            {
                Texture2D fallback = new Texture2D(width, height, TextureFormat.RGB24, false);
                try
                {
                    return ImageConversion.EncodeToPNG(fallback);
                }
                finally
                {
                    MarchingSquaresMaterialFactory.DestroyResource(fallback);
                }
            }

            RenderTexture previousActive = RenderTexture.active;
            RenderTexture previousTarget = camera.targetTexture;
            float previousAspect = camera.aspect;

            RenderTexture renderTarget = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            renderTarget.antiAliasing = 4;
            renderTarget.Create();

            Texture2D readback = new Texture2D(width, height, TextureFormat.RGB24, false);

            try
            {
                camera.targetTexture = renderTarget;
                camera.aspect = (float)width / height;
                camera.Render();

                RenderTexture.active = renderTarget;
                readback.ReadPixels(new Rect(0.0f, 0.0f, width, height), 0, 0, recalculateMipMaps: false);
                readback.Apply(updateMipmaps: false, makeNoLongerReadable: false);

                return ImageConversion.EncodeToPNG(readback);
            }
            finally
            {
                camera.targetTexture = previousTarget;
                camera.aspect = previousAspect;
                RenderTexture.active = previousActive;
                renderTarget.Release();
                MarchingSquaresMaterialFactory.DestroyResource(renderTarget);
                MarchingSquaresMaterialFactory.DestroyResource(readback);
            }
        }

        /// <summary>
        /// Captures and writes (or downloads on WebGL) a PNG wallpaper file, returning the written path or filename.
        /// </summary>
        public static string ExportWallpaper(
            Camera camera,
            WallpaperExportResolution resolution,
            int seed,
            WallpaperPaletteId palette,
            string outputDirectory = null)
        {
            ResolveDimensions(resolution, out int width, out int height);
            byte[] pngBytes = CaptureCameraToPngBytes(camera, width, height);
            string fileName = "marching-squares-" + palette.ToString().ToLowerInvariant() + "-" + seed + "-" + width + "x" + height + ".png";
            return MarchingSquaresFileExporter.ExportBytes(pngBytes, fileName, "image/png", outputDirectory);
        }
    }
}
