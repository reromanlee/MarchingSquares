using System;
using reromanlee.MarchingSquares.Components;
using reromanlee.MarchingSquares.Contracts;
using reromanlee.MarchingSquares.Extraction;
using reromanlee.MarchingSquares.Fields;
using reromanlee.MarchingSquares.Platform;
using reromanlee.MarchingSquares.UnityMesh;
using UnityEngine;

namespace reromanlee.MarchingSquares.Samples.WallpaperGenerator
{
    /// <summary>
    /// Visual rendering preset for the Marching Squares wallpaper generator.
    /// </summary>
    public enum WallpaperStyleMode
    {
        LowPolyFaceted = 0,
        SmoothTopographic = 1
    }

    /// <summary>
    /// Procedural scalar field source feeding multi-band Marching Squares extraction.
    /// </summary>
    public enum WallpaperNoiseKind
    {
        FbmSimplex = 0,
        WorleyCellular = 1
    }

    /// <summary>
    /// Generates multi-band 16:9 Marching Squares wallpapers with flat LowPoly facets or smooth topographic strata.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class WallpaperGeneratorController : MonoBehaviour
    {
        public const float WorldWidth = 16.0f;
        public const float WorldHeight = 9.0f;

        [SerializeField] private Camera _wallpaperCamera;
        [SerializeField] private WallpaperStyleMode _styleMode = WallpaperStyleMode.LowPolyFaceted;
        [SerializeField] private WallpaperNoiseKind _noiseKind = WallpaperNoiseKind.FbmSimplex;
        [SerializeField] private WallpaperPaletteId _paletteId = WallpaperPaletteId.CrimsonDusk;
        [SerializeField] private int _seed = 2026;
        [SerializeField] private int _bandCount = 8;
        [SerializeField] private int _verticalCellCount = 7;
        [SerializeField] private float _noiseFrequency = 1.45f;
        [SerializeField] private float _vertexJitter = 0.34f;
        [SerializeField] private float _facetContrast = 0.024f;
        [SerializeField] private bool _showContours = false;
        [SerializeField] private float _contourHalfWidth = 0.018f;

        private readonly MarchingSquaresMeshBuffer _meshBuffer = new MarchingSquaresMeshBuffer(8192, 16384);
        private readonly MarchingSquaresContourBuffer _contourBuffer = new MarchingSquaresContourBuffer(4096, 128);
        private readonly MarchingSquaresMeshAdapter _meshAdapter = new MarchingSquaresMeshAdapter(8192, 16384);

        private ScalarField2D _scalarField;
        private IsoBandDefinition[] _bands = Array.Empty<IsoBandDefinition>();
        private IsoBandDefinition[] _contourBands = Array.Empty<IsoBandDefinition>();

        private MeshFilter _meshFilter;
        private MeshRenderer _meshRenderer;
        private Mesh _wallpaperMesh;
        private Material _wallpaperMaterial;
        private MarchingSquaresContourView _contourView;

        private WallpaperPalettePreset _activePalette;
        private int _activeBandCount;
        private float _activeFacetContrast;
        private bool _activeFlatShading;

        public event Action Regenerated;

        public Camera WallpaperCamera
        {
            get { return _wallpaperCamera; }
            set { _wallpaperCamera = value; }
        }

        public WallpaperStyleMode StyleMode
        {
            get { return _styleMode; }
            set
            {
                if (_styleMode != value)
                {
                    _styleMode = value;
                    if (_styleMode == WallpaperStyleMode.LowPolyFaceted)
                    {
                        if (_verticalCellCount > 18)
                        {
                            _verticalCellCount = 7;
                        }
                        if (_vertexJitter <= 0.01f)
                        {
                            _vertexJitter = 0.34f;
                        }
                        _showContours = false;
                    }
                    else
                    {
                        if (_verticalCellCount < 44)
                        {
                            _verticalCellCount = 54;
                        }
                        _vertexJitter = 0.0f;
                        _showContours = true;
                    }

                    Regenerate();
                }
            }
        }

        public WallpaperNoiseKind NoiseKind
        {
            get { return _noiseKind; }
            set
            {
                if (_noiseKind != value)
                {
                    _noiseKind = value;
                    Regenerate();
                }
            }
        }

        public WallpaperPaletteId PaletteId
        {
            get { return _paletteId; }
            set
            {
                if (_paletteId != value)
                {
                    _paletteId = value;
                    Regenerate();
                }
            }
        }

        public int Seed
        {
            get { return _seed; }
            set
            {
                if (_seed != value)
                {
                    _seed = value;
                    Regenerate();
                }
            }
        }

        public int BandCount
        {
            get { return _bandCount; }
            set
            {
                int clamped = Mathf.Clamp(value, 4, 16);
                if (_bandCount != clamped)
                {
                    _bandCount = clamped;
                    Regenerate();
                }
            }
        }

        public int VerticalCellCount
        {
            get { return _verticalCellCount; }
            set
            {
                int clamped = Mathf.Clamp(value, 4, 90);
                if (_verticalCellCount != clamped)
                {
                    _verticalCellCount = clamped;
                    Regenerate();
                }
            }
        }

        public float VertexJitter
        {
            get { return _vertexJitter; }
            set
            {
                float clamped = Mathf.Clamp(value, 0.0f, MarchingSquaresOptions.MaxSafeVertexJitter);
                if (Mathf.Abs(_vertexJitter - clamped) > 1e-4f)
                {
                    _vertexJitter = clamped;
                    Regenerate();
                }
            }
        }

        public float NoiseFrequency
        {
            get { return _noiseFrequency; }
            set
            {
                float clamped = Mathf.Clamp(value, 0.8f, 6.0f);
                if (Mathf.Abs(_noiseFrequency - clamped) > 1e-4f)
                {
                    _noiseFrequency = clamped;
                    Regenerate();
                }
            }
        }

        public float FacetContrast
        {
            get { return _facetContrast; }
            set
            {
                float clamped = Mathf.Clamp(value, 0.0f, 0.25f);
                if (Mathf.Abs(_facetContrast - clamped) > 1e-4f)
                {
                    _facetContrast = clamped;
                    Regenerate();
                }
            }
        }

        public bool ShowContours
        {
            get { return _showContours; }
            set
            {
                if (_showContours != value)
                {
                    _showContours = value;
                    Regenerate();
                }
            }
        }

        public int LastVertexCount
        {
            get { return _meshBuffer.VertexCount; }
        }

        public int LastTriangleCount
        {
            get { return _meshBuffer.TriangleCount; }
        }

        public int LastPolylineCount
        {
            get { return _contourBuffer.PolylineCount; }
        }

        public void RandomizeSeed()
        {
            _seed = unchecked((_seed * 1664525) + 1013904223) & 0x7FFFF;
            if (_seed < 100)
            {
                _seed += 1024;
            }
            Regenerate();
        }

        public string ExportPng(WallpaperExportResolution resolution, string outputDirectory = null)
        {
            EnsureCamera();
            return WallpaperPngExporter.ExportWallpaper(_wallpaperCamera, resolution, _seed, _paletteId, outputDirectory);
        }

        public void Regenerate()
        {
            EnsureSceneObjects();

            int cellsY = Mathf.Clamp(_verticalCellCount, 4, 90);
            int cellsX = Mathf.Max(6, Mathf.CeilToInt(cellsY * (WorldWidth / WorldHeight)));
            int sampleWidth = cellsX + 1;
            int sampleHeight = cellsY + 1;

            if (_scalarField == null || _scalarField.SampleWidth != sampleWidth || _scalarField.SampleHeight != sampleHeight)
            {
                _scalarField = new ScalarField2D(sampleWidth, sampleHeight);
            }

            if (_noiseKind == WallpaperNoiseKind.FbmSimplex)
            {
                _scalarField.FillFbmNoise(
                    seed: _seed,
                    frequency: _noiseFrequency,
                    octaves: 4,
                    lacunarity: 2.0f,
                    gain: 0.52f,
                    domainWarpStrength: 0.35f,
                    diagonalSlope: 0.45f);
            }
            else
            {
                _scalarField.FillWorleyNoise(
                    seed: _seed,
                    frequency: _noiseFrequency * 1.45f,
                    jitter: 0.9f,
                    invertDistance: true,
                    diagonalSlope: 0.40f);
            }

            int bands = Mathf.Clamp(_bandCount, 4, 16);
            if (_bands.Length != bands)
            {
                _bands = new IsoBandDefinition[bands];
                _contourBands = new IsoBandDefinition[Mathf.Max(0, bands - 1)];
            }

            // Band 0 covers the entire viewport (isoLevel 0.0) so the wallpaper has zero empty gaps.
            for (int i = 0; i < bands; i++)
            {
                float iso = i == 0 ? 0.0f : Mathf.Lerp(0.18f, 0.84f, (float)(i - 1) / Mathf.Max(1, bands - 2));
                float depthZ = -i * 0.015f;
                _bands[i] = new IsoBandDefinition(iso, depthZ, i);
                if (i > 0)
                {
                    _contourBands[i - 1] = _bands[i];
                }
            }

            float cellSize = WorldHeight / cellsY;
            float actualWidth = cellsX * cellSize;
            float originX = -actualWidth * 0.5f;
            float originY = -WorldHeight * 0.5f;

            bool flatShading = _styleMode == WallpaperStyleMode.LowPolyFaceted;
            MarchingSquaresOptions baseOptions = new MarchingSquaresOptions(
                isoLevel: 0.5f,
                cellSize: cellSize,
                originX: originX,
                originY: originY,
                useLinearInterpolation: true,
                saddleMode: SaddleDisambiguationMode.AsymptoticDecider,
                shadingMode: flatShading ? MeshShadingMode.FlatPerTriangle : MeshShadingMode.IndexedSharedVertices,
                positionZ: 0.0f,
                layerIndex: 0,
                vertexJitter: Mathf.Clamp(_vertexJitter, 0.0f, MarchingSquaresOptions.MaxSafeVertexJitter),
                jitterSeed: _seed);

            MarchingSquaresMesher.ExtractLayeredBands(_scalarField, _bands, baseOptions, _meshBuffer);

            _activePalette = WallpaperPalettePreset.Get(_paletteId);
            _activeBandCount = bands;
            _activeFacetContrast = _facetContrast;
            _activeFlatShading = flatShading;

            if (_wallpaperCamera != null)
            {
                _wallpaperCamera.backgroundColor = _activePalette.BackgroundColor;
            }

            _meshAdapter.UploadMesh(_meshBuffer, _wallpaperMesh, EvaluateVertexColor);

            if (_showContours)
            {
                MarchingSquaresContourExtractor.ExtractLayeredContours(_scalarField, _contourBands, baseOptions, _contourBuffer);
                float contourZ = -(bands + 1) * 0.015f;
                _contourView.UpdateContours(_contourBuffer, _contourHalfWidth, contourZ, _activePalette.ContourLineColor);
            }
            else
            {
                _contourBuffer.Clear();
                _contourView.ClearContours();
            }

            Action handler = Regenerated;
            if (handler != null)
            {
                handler();
            }
        }

        private Color32 EvaluateVertexColor(in MarchingSquaresVertex2D vertex)
        {
            float bandT = _activeBandCount > 1 ? (float)vertex.LayerIndex / (_activeBandCount - 1) : 0.5f;
            float diagonalT = 0.55f * vertex.NormalizedU + 0.45f * vertex.NormalizedV;
            float blendedT = Mathf.Clamp01(bandT * 0.62f + diagonalT * 0.38f);

            Color color = _activePalette.Evaluate(blendedT);
            if (_activeFlatShading && _activeFacetContrast > 0.0f)
            {
                float shadeDelta = MarchingSquaresMeshAdapter.EvaluateFacetShadeSigned(vertex.TriangleFacetId) * _activeFacetContrast;
                color.r = Mathf.Clamp01(color.r + shadeDelta);
                color.g = Mathf.Clamp01(color.g + shadeDelta * 0.85f);
                color.b = Mathf.Clamp01(color.b + shadeDelta * 0.90f);
            }

            return color;
        }

        private void EnsureSceneObjects()
        {
            EnsureCamera();

            if (_meshFilter == null)
            {
                _meshFilter = GetComponent<MeshFilter>();
                if (_meshFilter == null)
                {
                    _meshFilter = gameObject.AddComponent<MeshFilter>();
                }
            }

            if (_meshRenderer == null)
            {
                _meshRenderer = GetComponent<MeshRenderer>();
                if (_meshRenderer == null)
                {
                    _meshRenderer = gameObject.AddComponent<MeshRenderer>();
                }
            }

            if (_wallpaperMesh == null)
            {
                _wallpaperMesh = MarchingSquaresMaterialFactory.CreateDynamicMesh("WallpaperLayeredMesh");
                _meshFilter.sharedMesh = _wallpaperMesh;
            }

            if (_wallpaperMaterial == null && !MarchingSquaresMaterialFactory.IsHeadless)
            {
                _wallpaperMaterial = MarchingSquaresMaterialFactory.CreateVertexColorMaterial("WallpaperVertexColorMaterial");
                _meshRenderer.sharedMaterial = _wallpaperMaterial;
            }

            if (_contourView == null)
            {
                Transform existing = transform.Find("WallpaperContours");
                GameObject contourObject = existing != null ? existing.gameObject : new GameObject("WallpaperContours");
                contourObject.transform.SetParent(transform, worldPositionStays: false);
                _contourView = contourObject.GetComponent<MarchingSquaresContourView>();
                if (_contourView == null)
                {
                    _contourView = contourObject.AddComponent<MarchingSquaresContourView>();
                }

                _contourView.EnsureInitialized();
            }
        }

        private void EnsureCamera()
        {
            if (_wallpaperCamera == null)
            {
                _wallpaperCamera = Camera.main;
            }

            if (_wallpaperCamera != null)
            {
                _wallpaperCamera.orthographic = true;
                _wallpaperCamera.orthographicSize = WorldHeight * 0.5f;
                _wallpaperCamera.transform.position = new Vector3(0.0f, 0.0f, -10.0f);
                _wallpaperCamera.transform.rotation = Quaternion.identity;
                _wallpaperCamera.clearFlags = CameraClearFlags.SolidColor;
            }
        }

        private void Start()
        {
            Regenerate();
        }

        private void OnDestroy()
        {
            MarchingSquaresMaterialFactory.DestroyResource(_wallpaperMesh);
            MarchingSquaresMaterialFactory.DestroyResource(_wallpaperMaterial);
            _wallpaperMesh = null;
            _wallpaperMaterial = null;
        }
    }
}
