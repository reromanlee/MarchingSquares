using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace reromanlee.MarchingSquares.Samples.WallpaperGenerator
{
    /// <summary>
    /// Programmatic UI Toolkit HUD for WallpaperGenerator with collapsible panel, crisp typography, and PNG export controls.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(UIDocument))]
    public sealed class WallpaperGeneratorHud : MonoBehaviour
    {
        [SerializeField] private WallpaperGeneratorController _controller;

        private UIDocument _document;
        private VisualElement _panelBody;
        private Button _collapseButton;
        private Label _statsLabel;
        private Label _statusLabel;
        private DropdownField _styleDropdown;
        private DropdownField _noiseDropdown;
        private DropdownField _paletteDropdown;
        private DropdownField _resolutionDropdown;
        private SliderInt _bandSlider;
        private SliderInt _gridSlider;
        private Slider _jitterSlider;
        private Slider _frequencySlider;
        private Slider _contrastSlider;
        private Toggle _contourToggle;
        private Label _seedLabel;

        private bool _isCollapsed;
        private bool _isSyncingUi;
        private WallpaperExportResolution _selectedResolution = WallpaperExportResolution.FullHd1080p;

        private static readonly List<string> StyleChoices = new List<string> { "LowPoly Faceted", "Smooth Topographic" };
        private static readonly List<string> NoiseChoices = new List<string> { "FBM Gradient", "Worley Cellular" };
        private static readonly List<string> PaletteChoices = new List<string> { "Crimson Dusk", "Ocean Depth", "Topo Emerald", "Slate Mono" };
        private static readonly List<string> ResolutionChoices = new List<string> { "1920x1080 (1080p)", "2560x1440 (1440p)", "3840x2160 (4K)" };

        public void SetController(WallpaperGeneratorController controller)
        {
            _controller = controller;
        }

        public void SetHudVisible(bool visible)
        {
            if (_document != null && _document.rootVisualElement != null)
            {
                _document.rootVisualElement.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            }
        }

        private void OnEnable()
        {
            _document = GetComponent<UIDocument>();
            if (_controller == null)
            {
                _controller = FindFirstController();
            }

            BuildInterface();

            if (_controller != null)
            {
                _controller.Regenerated += HandleRegenerated;
                SyncControlsFromController();
            }
        }

        private void OnDisable()
        {
            if (_controller != null)
            {
                _controller.Regenerated -= HandleRegenerated;
            }
        }

        private void BuildInterface()
        {
            if (_document == null || _document.rootVisualElement == null)
            {
                return;
            }

            VisualElement root = _document.rootVisualElement;
            root.Clear();
            root.pickingMode = PickingMode.Ignore;
            root.style.flexGrow = 1.0f;
            root.style.paddingLeft = 16.0f;
            root.style.paddingTop = 16.0f;
            root.style.paddingBottom = 16.0f;

            VisualElement card = new VisualElement();
            card.name = "WallpaperControlPanel";
            card.style.width = 286.0f;
            card.style.maxHeight = new Length(94.0f, LengthUnit.Percent);
            card.style.backgroundColor = new Color(0.06f, 0.05f, 0.09f, 0.88f);
            card.style.borderTopLeftRadius = 10.0f;
            card.style.borderTopRightRadius = 10.0f;
            card.style.borderBottomLeftRadius = 10.0f;
            card.style.borderBottomRightRadius = 10.0f;
            SetBorder(card, new Color(1.0f, 1.0f, 1.0f, 0.14f), 1.0f);
            card.style.paddingLeft = 14.0f;
            card.style.paddingRight = 14.0f;
            card.style.paddingTop = 12.0f;
            card.style.paddingBottom = 12.0f;
            root.Add(card);

            VisualElement header = new VisualElement();
            header.style.flexDirection = FlexDirection.Row;
            header.style.justifyContent = Justify.SpaceBetween;
            header.style.alignItems = Align.Center;
            card.Add(header);

            Label title = new Label("Wallpaper Generator");
            title.style.fontSize = 15.0f;
            title.style.unityFontStyleAndWeight = FontStyle.Bold;
            title.style.color = new Color(0.96f, 0.95f, 0.98f, 1.0f);
            header.Add(title);

            _collapseButton = CreateActionButton("Hide", ToggleCollapsed, isAccent: false);
            _collapseButton.style.width = 58.0f;
            _collapseButton.style.height = 26.0f;
            header.Add(_collapseButton);

            ScrollView scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.style.marginTop = 10.0f;
            scroll.style.flexShrink = 1.0f;
            card.Add(scroll);

            _panelBody = scroll;

            _styleDropdown = AddDropdown(_panelBody, "Style", StyleChoices, 0, index =>
            {
                if (!_isSyncingUi && _controller != null)
                {
                    _controller.StyleMode = (WallpaperStyleMode)index;
                }
            });

            _noiseDropdown = AddDropdown(_panelBody, "Field Noise", NoiseChoices, 0, index =>
            {
                if (!_isSyncingUi && _controller != null)
                {
                    _controller.NoiseKind = (WallpaperNoiseKind)index;
                }
            });

            _paletteDropdown = AddDropdown(_panelBody, "Palette", PaletteChoices, 0, index =>
            {
                if (!_isSyncingUi && _controller != null)
                {
                    _controller.PaletteId = (WallpaperPaletteId)index;
                }
            });

            _bandSlider = AddIntSlider(_panelBody, "Iso Bands", 4, 16, 8, value =>
            {
                if (!_isSyncingUi && _controller != null)
                {
                    _controller.BandCount = value;
                }
            });

            _gridSlider = AddIntSlider(_panelBody, "Grid Rows", 4, 90, 7, value =>
            {
                if (!_isSyncingUi && _controller != null)
                {
                    _controller.VerticalCellCount = value;
                }
            });

            _jitterSlider = AddFloatSlider(_panelBody, "Vertex Jitter", 0.0f, 0.34f, 0.34f, value =>
            {
                if (!_isSyncingUi && _controller != null)
                {
                    _controller.VertexJitter = value;
                }
            });

            _frequencySlider = AddFloatSlider(_panelBody, "Noise Scale", 0.8f, 6.0f, 1.45f, value =>
            {
                if (!_isSyncingUi && _controller != null)
                {
                    _controller.NoiseFrequency = value;
                }
            });

            _contrastSlider = AddFloatSlider(_panelBody, "Facet Contrast", 0.0f, 0.25f, 0.024f, value =>
            {
                if (!_isSyncingUi && _controller != null)
                {
                    _controller.FacetContrast = value;
                }
            });

            _contourToggle = new Toggle("1D Contour Lines");
            _contourToggle.style.marginTop = 6.0f;
            _contourToggle.style.color = new Color(0.92f, 0.91f, 0.96f, 1.0f);
            _contourToggle.style.fontSize = 12.0f;
            _contourToggle.RegisterValueChangedCallback(evt =>
            {
                if (!_isSyncingUi && _controller != null)
                {
                    _controller.ShowContours = evt.newValue;
                }
            });
            _panelBody.Add(_contourToggle);

            VisualElement seedRow = new VisualElement();
            seedRow.style.flexDirection = FlexDirection.Row;
            seedRow.style.justifyContent = Justify.SpaceBetween;
            seedRow.style.alignItems = Align.Center;
            seedRow.style.marginTop = 10.0f;
            _panelBody.Add(seedRow);

            _seedLabel = new Label("Seed: 2026");
            _seedLabel.style.fontSize = 12.0f;
            _seedLabel.style.color = new Color(0.84f, 0.82f, 0.90f, 1.0f);
            seedRow.Add(_seedLabel);

            Button randomSeedButton = CreateActionButton("Randomize", () =>
            {
                if (_controller != null)
                {
                    _controller.RandomizeSeed();
                    SetStatus("Randomized seed to " + _controller.Seed + ".");
                }
            }, isAccent: false);
            randomSeedButton.style.width = 110.0f;
            seedRow.Add(randomSeedButton);

            _resolutionDropdown = AddDropdown(_panelBody, "Export Size", ResolutionChoices, 0, index =>
            {
                _selectedResolution = (WallpaperExportResolution)index;
            });

            Button exportButton = CreateActionButton("Export PNG", HandleExportClicked, isAccent: true);
            exportButton.style.marginTop = 10.0f;
            exportButton.style.height = 32.0f;
            _panelBody.Add(exportButton);

            _statsLabel = new Label("Tris: 0 | Verts: 0");
            _statsLabel.style.marginTop = 10.0f;
            _statsLabel.style.fontSize = 11.0f;
            _statsLabel.style.color = new Color(0.75f, 0.73f, 0.82f, 1.0f);
            _panelBody.Add(_statsLabel);

            _statusLabel = new Label("Ready.");
            _statusLabel.style.marginTop = 4.0f;
            _statusLabel.style.fontSize = 11.0f;
            _statusLabel.style.whiteSpace = WhiteSpace.Normal;
            _statusLabel.style.color = new Color(0.95f, 0.76f, 0.74f, 1.0f);
            _panelBody.Add(_statusLabel);
        }

        private void HandleRegenerated()
        {
            SyncControlsFromController();
        }

        private void SyncControlsFromController()
        {
            if (_controller == null || _styleDropdown == null)
            {
                return;
            }

            _isSyncingUi = true;
            try
            {
                _styleDropdown.index = (int)_controller.StyleMode;
                _noiseDropdown.index = (int)_controller.NoiseKind;
                _paletteDropdown.index = (int)_controller.PaletteId;
                _bandSlider.value = _controller.BandCount;
                _gridSlider.value = _controller.VerticalCellCount;
                _jitterSlider.value = _controller.VertexJitter;
                _frequencySlider.value = _controller.NoiseFrequency;
                _contrastSlider.value = _controller.FacetContrast;
                _contourToggle.value = _controller.ShowContours;
                _seedLabel.text = "Seed: " + _controller.Seed;
                _statsLabel.text = "Tris: " + _controller.LastTriangleCount + " | Verts: " + _controller.LastVertexCount + " | Lines: " + _controller.LastPolylineCount;
            }
            finally
            {
                _isSyncingUi = false;
            }
        }

        private void ToggleCollapsed()
        {
            _isCollapsed = !_isCollapsed;
            if (_panelBody != null)
            {
                _panelBody.style.display = _isCollapsed ? DisplayStyle.None : DisplayStyle.Flex;
            }

            if (_collapseButton != null)
            {
                _collapseButton.text = _isCollapsed ? "Show" : "Hide";
            }
        }

        private void HandleExportClicked()
        {
            if (_controller == null)
            {
                return;
            }

            try
            {
                string destination = _controller.ExportPng(_selectedResolution);
                SetStatus("Saved: " + destination);
            }
            catch (Exception ex)
            {
                SetStatus("Export failed: " + ex.Message);
            }
        }

        private void SetStatus(string message)
        {
            if (_statusLabel != null)
            {
                _statusLabel.text = message;
            }
        }

        private static DropdownField AddDropdown(VisualElement parent, string labelText, List<string> choices, int defaultIndex, Action<int> onChanged)
        {
            Label label = CreateFieldLabel(labelText);
            parent.Add(label);

            DropdownField dropdown = new DropdownField(choices, defaultIndex);
            dropdown.style.marginTop = 2.0f;
            dropdown.style.height = 28.0f;
            dropdown.style.fontSize = 12.0f;
            dropdown.RegisterValueChangedCallback(evt =>
            {
                int selectedIndex = choices.IndexOf(evt.newValue);
                if (selectedIndex >= 0)
                {
                    onChanged(selectedIndex);
                }
            });
            parent.Add(dropdown);
            return dropdown;
        }

        private static SliderInt AddIntSlider(VisualElement parent, string labelText, int min, int max, int initial, Action<int> onChanged)
        {
            Label label = CreateFieldLabel(labelText + ": " + initial);
            parent.Add(label);

            SliderInt slider = new SliderInt(min, max);
            slider.value = initial;
            slider.style.marginTop = 2.0f;
            slider.RegisterValueChangedCallback(evt =>
            {
                label.text = labelText + ": " + evt.newValue;
                onChanged(evt.newValue);
            });
            parent.Add(slider);
            return slider;
        }

        private static Slider AddFloatSlider(VisualElement parent, string labelText, float min, float max, float initial, Action<float> onChanged)
        {
            Label label = CreateFieldLabel(labelText + ": " + initial.ToString("0.00"));
            parent.Add(label);

            Slider slider = new Slider(min, max);
            slider.value = initial;
            slider.style.marginTop = 2.0f;
            slider.RegisterValueChangedCallback(evt =>
            {
                label.text = labelText + ": " + evt.newValue.ToString("0.00");
                onChanged(evt.newValue);
            });
            parent.Add(slider);
            return slider;
        }

        private static Label CreateFieldLabel(string text)
        {
            Label label = new Label(text);
            label.style.marginTop = 6.0f;
            label.style.fontSize = 12.0f;
            label.style.color = new Color(0.88f, 0.87f, 0.93f, 1.0f);
            return label;
        }

        private static Button CreateActionButton(string text, Action onClick, bool isAccent)
        {
            Button button = new Button(onClick);
            button.text = text;
            button.style.height = 28.0f;
            button.style.fontSize = 12.0f;
            button.style.unityFontStyleAndWeight = FontStyle.Bold;
            button.style.color = new Color(0.98f, 0.97f, 0.99f, 1.0f);
            button.style.backgroundColor = isAccent
                ? new Color(0.60f, 0.18f, 0.21f, 1.0f)
                : new Color(0.18f, 0.16f, 0.25f, 1.0f);
            button.style.borderTopLeftRadius = 6.0f;
            button.style.borderTopRightRadius = 6.0f;
            button.style.borderBottomLeftRadius = 6.0f;
            button.style.borderBottomRightRadius = 6.0f;
            SetBorder(button, new Color(1.0f, 1.0f, 1.0f, 0.18f), 1.0f);
            return button;
        }

        private static void SetBorder(VisualElement element, Color color, float width)
        {
            element.style.borderTopColor = color;
            element.style.borderBottomColor = color;
            element.style.borderLeftColor = color;
            element.style.borderRightColor = color;
            element.style.borderTopWidth = width;
            element.style.borderBottomWidth = width;
            element.style.borderLeftWidth = width;
            element.style.borderRightWidth = width;
        }

        private static WallpaperGeneratorController FindFirstController()
        {
            WallpaperGeneratorController[] found = UnityEngine.Object.FindObjectsByType<WallpaperGeneratorController>(FindObjectsSortMode.None);
            return found != null && found.Length > 0 ? found[0] : null;
        }
    }
}
