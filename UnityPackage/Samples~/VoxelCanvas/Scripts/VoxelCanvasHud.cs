using System;
using System.Collections.Generic;
using Reromanlee.MarchingSquares.Contracts;
using UnityEngine;
using UnityEngine.UIElements;

namespace Reromanlee.MarchingSquares.Samples.VoxelCanvas
{
    /// <summary>
    /// Programmatic UI Toolkit HUD and input-system-agnostic pointer canvas router for VoxelCanvas.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(UIDocument))]
    public sealed class VoxelCanvasHud : MonoBehaviour
    {
        [SerializeField] private VoxelCanvasController _controller;

        private UIDocument _document;
        private VisualElement _canvasInputLayer;
        private VisualElement _panelBody;
        private Button _collapseButton;
        private DropdownField _shapeDropdown;
        private DropdownField _modeDropdown;
        private Slider _radiusSlider;
        private Slider _isoSlider;
        private Toggle _linearToggle;
        private Toggle _contoursToggle;
        private Toggle _chunkOverlayToggle;
        private Toggle _colliderToggle;
        private Label _telemetryLabel;

        private bool _isCollapsed;
        private bool _isSyncingUi;
        private bool _isDrawing;
        private bool _isErasing;
        private Vector2 _lastWorldPos;

        private static readonly List<string> ShapeChoices = new List<string> { "Circle", "Square" };
        private static readonly List<string> ModeChoices = new List<string> { "Binary Voxel (0/1)", "Smooth SDF" };

        public void SetController(VoxelCanvasController controller)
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
                _controller.StateChanged += HandleStateChanged;
                SyncControlsFromController();
            }
        }

        private void OnDisable()
        {
            if (_controller != null)
            {
                _controller.StateChanged -= HandleStateChanged;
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
            root.style.flexGrow = 1.0f;

            // Full-screen pointer surface routing painting strictly via UI Toolkit events (InputSystem/InputManager safe).
            _canvasInputLayer = new VisualElement();
            _canvasInputLayer.name = "VoxelCanvasPointerSurface";
            _canvasInputLayer.style.position = Position.Absolute;
            _canvasInputLayer.style.left = 0.0f;
            _canvasInputLayer.style.top = 0.0f;
            _canvasInputLayer.style.right = 0.0f;
            _canvasInputLayer.style.bottom = 0.0f;
            _canvasInputLayer.pickingMode = PickingMode.Position;
            _canvasInputLayer.RegisterCallback<PointerDownEvent>(HandlePointerDown);
            _canvasInputLayer.RegisterCallback<PointerMoveEvent>(HandlePointerMove);
            _canvasInputLayer.RegisterCallback<PointerUpEvent>(HandlePointerUp);
            _canvasInputLayer.RegisterCallback<PointerLeaveEvent>(HandlePointerLeave);
            _canvasInputLayer.RegisterCallback<WheelEvent>(HandleWheel);
            root.Add(_canvasInputLayer);

            VisualElement panelContainer = new VisualElement();
            panelContainer.pickingMode = PickingMode.Ignore;
            panelContainer.style.paddingLeft = 16.0f;
            panelContainer.style.paddingTop = 16.0f;
            panelContainer.style.paddingBottom = 16.0f;
            panelContainer.style.flexGrow = 1.0f;
            root.Add(panelContainer);

            VisualElement card = new VisualElement();
            card.name = "VoxelCanvasToolbar";
            card.style.width = 276.0f;
            card.style.maxHeight = new Length(94.0f, LengthUnit.Percent);
            card.style.backgroundColor = new Color(0.06f, 0.06f, 0.10f, 0.90f);
            card.style.borderTopLeftRadius = 10.0f;
            card.style.borderTopRightRadius = 10.0f;
            card.style.borderBottomLeftRadius = 10.0f;
            card.style.borderBottomRightRadius = 10.0f;
            SetBorder(card, new Color(1.0f, 1.0f, 1.0f, 0.15f), 1.0f);
            card.style.paddingLeft = 14.0f;
            card.style.paddingRight = 14.0f;
            card.style.paddingTop = 12.0f;
            card.style.paddingBottom = 12.0f;
            panelContainer.Add(card);

            VisualElement header = new VisualElement();
            header.style.flexDirection = FlexDirection.Row;
            header.style.justifyContent = Justify.SpaceBetween;
            header.style.alignItems = Align.Center;
            card.Add(header);

            Label title = new Label("Voxel Canvas 2D");
            title.style.fontSize = 15.0f;
            title.style.unityFontStyleAndWeight = FontStyle.Bold;
            title.style.color = new Color(0.96f, 0.96f, 0.98f, 1.0f);
            header.Add(title);

            _collapseButton = CreateButton("Hide", ToggleCollapsed, isAccent: false);
            _collapseButton.style.width = 58.0f;
            _collapseButton.style.height = 26.0f;
            header.Add(_collapseButton);

            ScrollView scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.style.marginTop = 10.0f;
            scroll.style.flexShrink = 1.0f;
            card.Add(scroll);
            _panelBody = scroll;

            Label hint = new Label("LMB Paint | RMB Erase | Scroll Radius");
            hint.style.fontSize = 11.0f;
            hint.style.color = new Color(0.76f, 0.84f, 0.88f, 1.0f);
            _panelBody.Add(hint);

            _shapeDropdown = AddDropdown(_panelBody, "Brush Shape", ShapeChoices, 0, index =>
            {
                if (!_isSyncingUi && _controller != null)
                {
                    _controller.ActiveBrushShape = (BrushShape)index;
                }
            });

            _modeDropdown = AddDropdown(_panelBody, "Brush Falloff", ModeChoices, 1, index =>
            {
                if (!_isSyncingUi && _controller != null)
                {
                    _controller.ActiveBrushMode = (BrushMode)index;
                }
            });

            _radiusSlider = AddFloatSlider(_panelBody, "Brush Radius", 1.0f, 14.0f, 4.5f, value =>
            {
                if (!_isSyncingUi && _controller != null)
                {
                    _controller.BrushRadiusCells = value;
                }
            });

            _isoSlider = AddFloatSlider(_panelBody, "Iso Level", 0.1f, 0.9f, 0.5f, value =>
            {
                if (!_isSyncingUi && _controller != null)
                {
                    _controller.IsoLevel = value;
                }
            });

            _linearToggle = AddToggle(_panelBody, "Linear Edge Interpolation", true, value =>
            {
                if (!_isSyncingUi && _controller != null)
                {
                    _controller.UseLinearInterpolation = value;
                }
            });

            _contoursToggle = AddToggle(_panelBody, "1D Contour Outline", true, value =>
            {
                if (!_isSyncingUi && _controller != null)
                {
                    _controller.ShowContours = value;
                }
            });

            _chunkOverlayToggle = AddToggle(_panelBody, "Chunk Grid + Flash", true, value =>
            {
                if (!_isSyncingUi && _controller != null)
                {
                    _controller.ShowChunkOverlay = value;
                }
            });

            _colliderToggle = AddToggle(_panelBody, "Live EdgeCollider2D Sync", false, value =>
            {
                if (!_isSyncingUi && _controller != null)
                {
                    _controller.EnableCollider2D = value;
                }
            });

            Button dropBallButton = CreateButton("Drop Physics Ball", () =>
            {
                if (_controller != null)
                {
                    _controller.SpawnPhysicsBall();
                }
            }, isAccent: true);
            dropBallButton.style.marginTop = 10.0f;
            dropBallButton.style.height = 30.0f;
            _panelBody.Add(dropBallButton);

            VisualElement actionRow = new VisualElement();
            actionRow.style.flexDirection = FlexDirection.Row;
            actionRow.style.justifyContent = Justify.SpaceBetween;
            actionRow.style.marginTop = 8.0f;
            _panelBody.Add(actionRow);

            Button randomBtn = CreateButton("Random", () =>
            {
                if (_controller != null) { _controller.RandomizeCanvas(); }
            }, isAccent: false);
            randomBtn.style.flexGrow = 1.0f;
            randomBtn.style.marginRight = 4.0f;
            actionRow.Add(randomBtn);

            Button fillBtn = CreateButton("Fill", () =>
            {
                if (_controller != null) { _controller.FillCanvas(); }
            }, isAccent: false);
            fillBtn.style.flexGrow = 1.0f;
            fillBtn.style.marginRight = 4.0f;
            actionRow.Add(fillBtn);

            Button clearBtn = CreateButton("Clear", () =>
            {
                if (_controller != null)
                {
                    _controller.ClearCanvas();
                    _controller.ClearPhysicsBalls();
                }
            }, isAccent: false);
            clearBtn.style.flexGrow = 1.0f;
            actionRow.Add(clearBtn);

            _telemetryLabel = new Label("Chunks: 0 / 36 | Colliders: 0");
            _telemetryLabel.style.marginTop = 10.0f;
            _telemetryLabel.style.fontSize = 11.0f;
            _telemetryLabel.style.color = new Color(0.84f, 0.82f, 0.90f, 1.0f);
            _panelBody.Add(_telemetryLabel);
        }

        private void HandlePointerDown(PointerDownEvent evt)
        {
            if (_controller == null || (evt.button != 0 && evt.button != 2))
            {
                return;
            }

            _isDrawing = true;
            _isErasing = evt.button == 2;
            _canvasInputLayer.CapturePointer(evt.pointerId);

            if (TryPanelToWorld(evt.position, out Vector2 world))
            {
                _lastWorldPos = world;
                _controller.PaintWorldPoint(world, _isErasing);
                _controller.UpdateCursorOverlay(true, world, _isErasing);
            }
        }

        private void HandlePointerMove(PointerMoveEvent evt)
        {
            if (_controller == null)
            {
                return;
            }

            if (!TryPanelToWorld(evt.position, out Vector2 world))
            {
                return;
            }

            bool rightHeld = (evt.pressedButtons & 2) != 0;
            _controller.UpdateCursorOverlay(true, world, _isDrawing ? _isErasing : rightHeld);

            if (_isDrawing)
            {
                _controller.PaintWorldStroke(_lastWorldPos, world, _isErasing);
                _lastWorldPos = world;
            }
        }

        private void HandlePointerUp(PointerUpEvent evt)
        {
            if (_isDrawing)
            {
                _isDrawing = false;
                if (_canvasInputLayer.HasPointerCapture(evt.pointerId))
                {
                    _canvasInputLayer.ReleasePointer(evt.pointerId);
                }
            }
        }

        private void HandlePointerLeave(PointerLeaveEvent evt)
        {
            if (!_isDrawing && _controller != null)
            {
                _controller.UpdateCursorOverlay(false, Vector2.zero, false);
            }
        }

        private void HandleWheel(WheelEvent evt)
        {
            if (_controller == null)
            {
                return;
            }

            float delta = evt.delta.y > 0.0f ? -0.5f : 0.5f;
            _controller.BrushRadiusCells = _controller.BrushRadiusCells + delta;
            if (TryPanelToWorld(evt.mousePosition, out Vector2 world))
            {
                _controller.UpdateCursorOverlay(true, world, _isErasing);
            }
        }

        private bool TryPanelToWorld(Vector2 panelPosition, out Vector2 worldPosition)
        {
            worldPosition = Vector2.zero;
            if (_controller == null || _controller.CanvasCamera == null || _document == null || _document.rootVisualElement == null)
            {
                return false;
            }

            Rect layout = _document.rootVisualElement.layout;
            if (layout.width <= 1.0f || layout.height <= 1.0f)
            {
                return false;
            }

            float normX = panelPosition.x / layout.width;
            float normY = 1.0f - (panelPosition.y / layout.height);
            Camera cam = _controller.CanvasCamera;
            Vector3 world3 = cam.ViewportToWorldPoint(new Vector3(normX, normY, -cam.transform.position.z));
            worldPosition = new Vector2(world3.x, world3.y);
            return true;
        }

        private void HandleStateChanged()
        {
            SyncControlsFromController();
        }

        private void SyncControlsFromController()
        {
            if (_controller == null || _shapeDropdown == null)
            {
                return;
            }

            _isSyncingUi = true;
            try
            {
                _shapeDropdown.index = (int)_controller.ActiveBrushShape;
                _modeDropdown.index = (int)_controller.ActiveBrushMode;
                _radiusSlider.value = _controller.BrushRadiusCells;
                _isoSlider.value = _controller.IsoLevel;
                _linearToggle.value = _controller.UseLinearInterpolation;
                _contoursToggle.value = _controller.ShowContours;
                _chunkOverlayToggle.value = _controller.ShowChunkOverlay;
                _colliderToggle.value = _controller.EnableCollider2D;
                _telemetryLabel.text = "Remeshed: " + _controller.LastRemeshedChunkCount + " / " + _controller.TotalChunkCount + " | Colliders: " + _controller.ActiveColliderCount;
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

        private static DropdownField AddDropdown(VisualElement parent, string labelText, List<string> choices, int defaultIndex, Action<int> onChanged)
        {
            Label label = new Label(labelText);
            label.style.marginTop = 6.0f;
            label.style.fontSize = 12.0f;
            label.style.color = new Color(0.88f, 0.87f, 0.93f, 1.0f);
            parent.Add(label);

            DropdownField dropdown = new DropdownField(choices, defaultIndex);
            dropdown.style.marginTop = 2.0f;
            dropdown.style.height = 28.0f;
            dropdown.style.fontSize = 12.0f;
            dropdown.RegisterValueChangedCallback(evt =>
            {
                int selected = choices.IndexOf(evt.newValue);
                if (selected >= 0)
                {
                    onChanged(selected);
                }
            });
            parent.Add(dropdown);
            return dropdown;
        }

        private static Slider AddFloatSlider(VisualElement parent, string labelText, float min, float max, float initial, Action<float> onChanged)
        {
            Label label = new Label(labelText + ": " + initial.ToString("0.00"));
            label.style.marginTop = 6.0f;
            label.style.fontSize = 12.0f;
            label.style.color = new Color(0.88f, 0.87f, 0.93f, 1.0f);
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

        private static Toggle AddToggle(VisualElement parent, string labelText, bool initial, Action<bool> onChanged)
        {
            Toggle toggle = new Toggle(labelText);
            toggle.value = initial;
            toggle.style.marginTop = 5.0f;
            toggle.style.fontSize = 12.0f;
            toggle.style.color = new Color(0.92f, 0.91f, 0.96f, 1.0f);
            toggle.RegisterValueChangedCallback(evt => onChanged(evt.newValue));
            parent.Add(toggle);
            return toggle;
        }

        private static Button CreateButton(string text, Action onClick, bool isAccent)
        {
            Button button = new Button(onClick);
            button.text = text;
            button.style.height = 28.0f;
            button.style.fontSize = 12.0f;
            button.style.unityFontStyleAndWeight = FontStyle.Bold;
            button.style.color = new Color(0.98f, 0.97f, 0.99f, 1.0f);
            button.style.backgroundColor = isAccent
                ? new Color(0.60f, 0.18f, 0.21f, 1.0f)
                : new Color(0.18f, 0.17f, 0.26f, 1.0f);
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

        private static VoxelCanvasController FindFirstController()
        {
            VoxelCanvasController[] found = UnityEngine.Object.FindObjectsByType<VoxelCanvasController>(FindObjectsSortMode.None);
            return found != null && found.Length > 0 ? found[0] : null;
        }
    }
}
