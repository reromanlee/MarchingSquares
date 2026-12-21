using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace reromanlee.MarchingSquares.ContinuousIntegration
{
    /// <summary>
    /// Deterministic Editor capture rig exporting 2x-supersampled stills from mounted Samples~ scenes.
    /// Uses reflection so UnityProject compiles cleanly whether or not Samples~ is currently copied into Assets/Samples.
    /// </summary>
    public static class SampleCapture
    {
        public static void CaptureCoverCandidates()
        {
            string outputDir = ReadCommandLineValue("-captureOutputDir");
            Directory.CreateDirectory(outputDir);

            const string scenePath = "Assets/Samples/WallpaperGenerator/Scenes/WallpaperGenerator.unity";
            if (!File.Exists(scenePath))
            {
                throw new FileNotFoundException("Copy UnityPackage/Samples~ to UnityProject/Assets/Samples first.", scenePath);
            }

            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

            Type controllerType = ResolveType(
                "reromanlee.MarchingSquares.Samples.WallpaperGenerator.WallpaperGeneratorController",
                "reromanlee.MarchingSquares.Samples.WallpaperGenerator");
            Type exporterType = ResolveType(
                "reromanlee.MarchingSquares.Samples.WallpaperGenerator.WallpaperPngExporter",
                "reromanlee.MarchingSquares.Samples.WallpaperGenerator");
            Type styleEnum = ResolveType(
                "reromanlee.MarchingSquares.Samples.WallpaperGenerator.WallpaperStyleMode",
                "reromanlee.MarchingSquares.Samples.WallpaperGenerator");
            Type noiseEnum = ResolveType(
                "reromanlee.MarchingSquares.Samples.WallpaperGenerator.WallpaperNoiseKind",
                "reromanlee.MarchingSquares.Samples.WallpaperGenerator");
            Type paletteEnum = ResolveType(
                "reromanlee.MarchingSquares.Samples.WallpaperGenerator.WallpaperPaletteId",
                "reromanlee.MarchingSquares.Samples.WallpaperGenerator");

            UnityEngine.Object controller = UnityEngine.Object.FindFirstObjectByType(controllerType);
            Camera camera = (Camera)controllerType.GetProperty("WallpaperCamera").GetValue(controller);
            MethodInfo regenerate = controllerType.GetMethod("Regenerate");
            MethodInfo capturePng = exporterType.GetMethod("CaptureCameraToPngBytes");

            // Candidate 1: Bold Crystal 7-Row (closest polygon scale to reference, max convex-safe 0.34 jitter)
            SetProp(controller, controllerType, "StyleMode", Enum.Parse(styleEnum, "LowPolyFaceted"));
            SetProp(controller, controllerType, "NoiseKind", Enum.Parse(noiseEnum, "FbmSimplex"));
            SetProp(controller, controllerType, "PaletteId", Enum.Parse(paletteEnum, "CrimsonDusk"));
            SetProp(controller, controllerType, "Seed", 2026);
            SetProp(controller, controllerType, "BandCount", 8);
            SetProp(controller, controllerType, "VerticalCellCount", 7);
            SetProp(controller, controllerType, "VertexJitter", 0.34f);
            SetProp(controller, controllerType, "NoiseFrequency", 1.45f);
            SetProp(controller, controllerType, "FacetContrast", 0.024f);
            SetProp(controller, controllerType, "ShowContours", false);
            regenerate.Invoke(controller, null);
            WritePng(capturePng, camera, 2560, 1440, Path.Combine(outputDir, "candidate-1-2x.png"));

            // Candidate 2: Layered Strata 9-Row (richer Marching Squares wave definition + irregular crystal facets)
            SetProp(controller, controllerType, "Seed", 4048);
            SetProp(controller, controllerType, "BandCount", 9);
            SetProp(controller, controllerType, "VerticalCellCount", 9);
            SetProp(controller, controllerType, "VertexJitter", 0.33f);
            SetProp(controller, controllerType, "NoiseFrequency", 1.65f);
            SetProp(controller, controllerType, "FacetContrast", 0.028f);
            SetProp(controller, controllerType, "ShowContours", false);
            regenerate.Invoke(controller, null);
            WritePng(capturePng, camera, 2560, 1440, Path.Combine(outputDir, "candidate-2-2x.png"));

            // Candidate 3: Faceted + Crisp 1D Contour Ridges 8-Row (highlights Marching Squares iso-boundaries over facets)
            SetProp(controller, controllerType, "Seed", 7721);
            SetProp(controller, controllerType, "BandCount", 8);
            SetProp(controller, controllerType, "VerticalCellCount", 8);
            SetProp(controller, controllerType, "VertexJitter", 0.33f);
            SetProp(controller, controllerType, "NoiseFrequency", 1.55f);
            SetProp(controller, controllerType, "FacetContrast", 0.024f);
            SetProp(controller, controllerType, "ShowContours", true);
            regenerate.Invoke(controller, null);
            WritePng(capturePng, camera, 2560, 1440, Path.Combine(outputDir, "candidate-3-2x.png"));

            Debug.Log("COVER_CANDIDATES_OK: " + outputDir);
        }

        public static void CaptureShowcaseStills()
        {
            string outputDir = ReadCommandLineValue("-captureOutputDir");
            Directory.CreateDirectory(outputDir);

            CaptureWallpaperVariants(outputDir);
            CaptureVoxelCanvasShowcase(outputDir);
            Debug.Log("SAMPLE_CAPTURES_OK: " + outputDir);
        }

        private static void CaptureWallpaperVariants(string outputDir)
        {
            const string scenePath = "Assets/Samples/WallpaperGenerator/Scenes/WallpaperGenerator.unity";
            if (!File.Exists(scenePath))
            {
                throw new FileNotFoundException("Copy UnityPackage/Samples~ to UnityProject/Assets/Samples first.", scenePath);
            }

            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

            Type controllerType = ResolveType(
                "reromanlee.MarchingSquares.Samples.WallpaperGenerator.WallpaperGeneratorController",
                "reromanlee.MarchingSquares.Samples.WallpaperGenerator");
            Type exporterType = ResolveType(
                "reromanlee.MarchingSquares.Samples.WallpaperGenerator.WallpaperPngExporter",
                "reromanlee.MarchingSquares.Samples.WallpaperGenerator");
            Type styleEnum = ResolveType(
                "reromanlee.MarchingSquares.Samples.WallpaperGenerator.WallpaperStyleMode",
                "reromanlee.MarchingSquares.Samples.WallpaperGenerator");
            Type noiseEnum = ResolveType(
                "reromanlee.MarchingSquares.Samples.WallpaperGenerator.WallpaperNoiseKind",
                "reromanlee.MarchingSquares.Samples.WallpaperGenerator");
            Type paletteEnum = ResolveType(
                "reromanlee.MarchingSquares.Samples.WallpaperGenerator.WallpaperPaletteId",
                "reromanlee.MarchingSquares.Samples.WallpaperGenerator");

            UnityEngine.Object controller = UnityEngine.Object.FindFirstObjectByType(controllerType);
            Camera camera = (Camera)controllerType.GetProperty("WallpaperCamera").GetValue(controller);
            MethodInfo regenerate = controllerType.GetMethod("Regenerate");
            MethodInfo capturePng = exporterType.GetMethod("CaptureCameraToPngBytes");

            // 1. 16:9 2x Hero: Close-up LowPoly Faceted Crimson Dusk (2560x1440)
            SetProp(controller, controllerType, "StyleMode", Enum.Parse(styleEnum, "LowPolyFaceted"));
            SetProp(controller, controllerType, "NoiseKind", Enum.Parse(noiseEnum, "FbmSimplex"));
            SetProp(controller, controllerType, "PaletteId", Enum.Parse(paletteEnum, "CrimsonDusk"));
            SetProp(controller, controllerType, "Seed", 2026);
            SetProp(controller, controllerType, "BandCount", 8);
            SetProp(controller, controllerType, "VerticalCellCount", 7);
            SetProp(controller, controllerType, "VertexJitter", 0.34f);
            SetProp(controller, controllerType, "NoiseFrequency", 1.45f);
            SetProp(controller, controllerType, "FacetContrast", 0.024f);
            SetProp(controller, controllerType, "ShowContours", false);
            regenerate.Invoke(controller, null);
            WritePng(capturePng, camera, 2560, 1440, Path.Combine(outputDir, "hero-lowpoly-crimson-2x.png"));

            // 2. 4:3 2x Collage Tile 1: Smooth Topographic Ocean Depth with 1D contours (1600x1200)
            SetProp(controller, controllerType, "StyleMode", Enum.Parse(styleEnum, "SmoothTopographic"));
            SetProp(controller, controllerType, "NoiseKind", Enum.Parse(noiseEnum, "FbmSimplex"));
            SetProp(controller, controllerType, "PaletteId", Enum.Parse(paletteEnum, "OceanDepth"));
            SetProp(controller, controllerType, "Seed", 4092);
            SetProp(controller, controllerType, "BandCount", 10);
            SetProp(controller, controllerType, "VerticalCellCount", 60);
            SetProp(controller, controllerType, "VertexJitter", 0.0f);
            SetProp(controller, controllerType, "NoiseFrequency", 2.4f);
            SetProp(controller, controllerType, "FacetContrast", 0.0f);
            SetProp(controller, controllerType, "ShowContours", true);
            regenerate.Invoke(controller, null);
            WritePng(capturePng, camera, 1600, 1200, Path.Combine(outputDir, "tile-topo-ocean-2x.png"));

            // 3. 4:3 2x Collage Tile 2: Jittered Worley Cellular LowPoly Topo Emerald (1600x1200)
            SetProp(controller, controllerType, "StyleMode", Enum.Parse(styleEnum, "LowPolyFaceted"));
            SetProp(controller, controllerType, "NoiseKind", Enum.Parse(noiseEnum, "WorleyCellular"));
            SetProp(controller, controllerType, "PaletteId", Enum.Parse(paletteEnum, "TopoEmerald"));
            SetProp(controller, controllerType, "Seed", 7319);
            SetProp(controller, controllerType, "BandCount", 8);
            SetProp(controller, controllerType, "VerticalCellCount", 10);
            SetProp(controller, controllerType, "VertexJitter", 0.32f);
            SetProp(controller, controllerType, "NoiseFrequency", 2.1f);
            SetProp(controller, controllerType, "FacetContrast", 0.028f);
            SetProp(controller, controllerType, "ShowContours", false);
            regenerate.Invoke(controller, null);
            WritePng(capturePng, camera, 1600, 1200, Path.Combine(outputDir, "tile-worley-emerald-2x.png"));
        }

        private static void CaptureVoxelCanvasShowcase(string outputDir)
        {
            const string scenePath = "Assets/Samples/VoxelCanvas/Scenes/VoxelCanvas.unity";
            if (!File.Exists(scenePath))
            {
                throw new FileNotFoundException("Copy UnityPackage/Samples~ to UnityProject/Assets/Samples first.", scenePath);
            }

            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

            Type controllerType = ResolveType(
                "reromanlee.MarchingSquares.Samples.VoxelCanvas.VoxelCanvasController",
                "reromanlee.MarchingSquares.Samples.VoxelCanvas");
            Type overlayType = ResolveType(
                "reromanlee.MarchingSquares.Samples.VoxelCanvas.VoxelCanvasChunkOverlay",
                "reromanlee.MarchingSquares.Samples.VoxelCanvas");
            Type exporterType = ResolveType(
                "reromanlee.MarchingSquares.Samples.WallpaperGenerator.WallpaperPngExporter",
                "reromanlee.MarchingSquares.Samples.WallpaperGenerator");

            UnityEngine.Object controller = UnityEngine.Object.FindFirstObjectByType(controllerType);
            controllerType.GetMethod("EnsureInitialized").Invoke(controller, null);

            MethodInfo paintStroke = controllerType.GetMethod("PaintWorldStroke");
            paintStroke.Invoke(controller, new object[] { new Vector2(-1.4f, 0.8f), new Vector2(2.6f, 2.6f), false });

            MethodInfo updateCursor = controllerType.GetMethod("UpdateCursorOverlay");
            updateCursor.Invoke(controller, new object[] { true, new Vector2(2.6f, 2.6f), false });

            UnityEngine.Object overlay = UnityEngine.Object.FindFirstObjectByType(overlayType);
            if (overlay != null)
            {
                overlayType.GetMethod("RebuildOverlayMesh").Invoke(overlay, null);
            }

            Camera camera = (Camera)controllerType.GetProperty("CanvasCamera").GetValue(controller);
            camera.transform.position = new Vector3(1.3f, 0.0f, -10.0f);
            camera.orthographicSize = 6.25f;

            MethodInfo capturePng = exporterType.GetMethod("CaptureCameraToPngBytes");
            WritePng(capturePng, camera, 1600, 1200, Path.Combine(outputDir, "tile-voxel-canvas-2x.png"));
        }

        private static void WritePng(MethodInfo captureMethod, Camera camera, int width, int height, string path)
        {
            byte[] bytes = (byte[])captureMethod.Invoke(null, new object[] { camera, width, height });
            File.WriteAllBytes(path, bytes);
        }

        private static void SetProp(object target, Type type, string name, object value)
        {
            PropertyInfo prop = type.GetProperty(name);
            if (prop == null)
            {
                throw new MissingMemberException(type.FullName, name);
            }
            prop.SetValue(target, value);
        }

        private static Type ResolveType(string fullName, string assemblyName)
        {
            Type type = Type.GetType(fullName + ", " + assemblyName);
            if (type == null)
            {
                throw new InvalidOperationException("Unable to resolve sample type: " + fullName);
            }
            return type;
        }

        private static string ReadCommandLineValue(string flag)
        {
            string[] args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, flag);
            if (index < 0 || index >= args.Length - 1)
            {
                throw new ArgumentException("Missing flag: " + flag);
            }
            return args[index + 1];
        }
    }
}
