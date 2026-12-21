using System;
using System.IO;
using UnityEngine;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace Reromanlee.MarchingSquares.Platform
{
    /// <summary>
    /// Cross-platform binary file exporter supporting atomic Desktop/Mobile disk writes and WebGL browser downloads.
    /// </summary>
    public static class MarchingSquaresFileExporter
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern void MarchingSquares_DownloadFile(byte[] data, int length, string fileName, string mimeType);
#endif

        /// <summary>
        /// Exports raw file bytes (such as PNG wallpaper data) to disk atomically on Desktop/Mobile or via browser download on WebGL.
        /// </summary>
        /// <param name="data">Non-empty byte payload to write or download.</param>
        /// <param name="fileName">Output filename including extension (e.g. "wallpaper.png").</param>
        /// <param name="mimeType">MIME type used on WebGL downloads (default "image/png").</param>
        /// <param name="outputDirectory">Optional target directory on non-WebGL platforms; defaults to Application.persistentDataPath.</param>
        /// <returns>Written absolute file path on Desktop/Mobile, or the downloaded filename on WebGL.</returns>
        public static string ExportBytes(byte[] data, string fileName, string mimeType = "image/png", string outputDirectory = null)
        {
            if (data == null || data.Length == 0)
            {
                throw new ArgumentException("Export payload must be non-empty.", nameof(data));
            }

            if (string.IsNullOrWhiteSpace(fileName))
            {
                throw new ArgumentException("FileName must be non-empty.", nameof(fileName));
            }

            string safeFileName = Path.GetFileName(fileName);

#if UNITY_WEBGL && !UNITY_EDITOR
            MarchingSquares_DownloadFile(data, data.Length, safeFileName, string.IsNullOrWhiteSpace(mimeType) ? "application/octet-stream" : mimeType);
            return safeFileName;
#else
            string directory = string.IsNullOrWhiteSpace(outputDirectory)
                ? Application.persistentDataPath
                : outputDirectory;

            Directory.CreateDirectory(directory);
            string destinationPath = Path.Combine(directory, safeFileName);
            string tempPath = destinationPath + ".tmp";

            try
            {
                using (FileStream stream = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    stream.Write(data, 0, data.Length);
                    stream.Flush(flushToDisk: true);
                }

                if (File.Exists(destinationPath))
                {
                    File.Delete(destinationPath);
                }

                File.Move(tempPath, destinationPath);
            }
            catch
            {
                if (File.Exists(tempPath))
                {
                    try
                    {
                        File.Delete(tempPath);
                    }
                    catch
                    {
                        // Best-effort cleanup of temp artifact after I/O failure.
                    }
                }

                throw;
            }

            return destinationPath;
#endif
        }
    }
}
