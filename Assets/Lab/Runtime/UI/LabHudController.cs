using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace AirportDominion.Lab.UI
{
    /// <summary>
    /// Drives the UI Toolkit HUD (LabHud.uxml / LabHud.uss), caches 3D RenderTexture thumbnails,
    /// syncs the 5 m ghost preview and contextual panel, handles G/R/Esc/F1 hotkeys, and blocks
    /// camera clicks/scroll/drag over HUD panels via LabOrthographicCamera.ExternalPointerOverUI.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class LabHudController : MonoBehaviour
    {
        private const string HiddenClass = "is-hidden";
        private const string ActiveClass = "is-active";
        private const string SelectedClass = "is-selected";
        private const string ValidClass = "status-valid";
        private const string InvalidClass = "status-invalid";

        [Header("Scene References")]
        [SerializeField] private LabOrthographicCamera orthoCamera;
        [SerializeField] private LabSceneMetrics sceneMetrics;
        [SerializeField] private LabBuildPreviewController previewController;
        [SerializeField] private LabThumbnailRenderer thumbnailRenderer;

        public event Action<string> OnUiSoundCue;
        public VisualElement Root => _root;

        private UIDocument _uiDocument;
        private VisualElement _root;
        private LabCatalogItem[] _catalogItems = Array.Empty<LabCatalogItem>();
        private readonly Dictionary<string, VisualElement> _cardElements = new Dictionary<string, VisualElement>();
        private readonly CultureInfo _ptBr = new CultureInfo("pt-BR");

        // Top bar elements
        private Label _metricTotalPaved;
        private Label _metricRunway;
        private Label _metricStands;
        private Button _btnCam1;
        private Button _btnCam2;
        private Button _btnCam3;
        private Button _btnGridToggle;
        private Button _btnHelpToggle;

        // Contextual panel
        private VisualElement _contextPanel;
        private Label _contextCategory;
        private Label _contextTitle;
        private Label _contextDimensions;
        private Label _contextSlope;
        private Label _contextGridCoord;
        private Label _contextRotation;
        private Label _contextCost;
        private VisualElement _contextStatusBanner;
        private Label _contextStatusText;
        private VisualElement _contextForestNote;
        private Button _btnRotatePreview;
        private Button _btnCancelTool;

        // Help panel
        private VisualElement _helpPanel;
        private Button _btnHelpClose;

        // Bottom dock & catalog drawer
        private VisualElement _catalogDrawer;
        private Label _catalogCategoryTitle;
        private VisualElement _catalogCardsRow;
        private Button _btnCatRunways;
        private Button _btnCatTaxiways;
        private Button _btnCatAprons;
        private Button _btnCatalogClose;

        private bool _catalogOpen;
        private LabCatalogCategory _activeCategory = LabCatalogCategory.ApronsAndStands;
        private string _selectedItemId;
        private bool _helpVisible;
        private int _lastBookmarkIndex = -1;
        private int _lastSnapshotVersion = -1;
        private string _lastContextItemId;

        public void Configure(
            LabOrthographicCamera cameraController,
            LabSceneMetrics metrics,
            LabBuildPreviewController preview,
            LabThumbnailRenderer thumbnails)
        {
            orthoCamera = cameraController;
            sceneMetrics = metrics;
            previewController = preview;
            thumbnailRenderer = thumbnails;
        }

        private void OnEnable()
        {
            _uiDocument = GetComponent<UIDocument>();
            _root = _uiDocument != null ? _uiDocument.rootVisualElement : null;
            if (_root == null) return;

            if (orthoCamera == null) orthoCamera = FindAnyObjectByType<LabOrthographicCamera>();
            if (sceneMetrics == null) sceneMetrics = FindAnyObjectByType<LabSceneMetrics>();
            if (previewController == null) previewController = FindAnyObjectByType<LabBuildPreviewController>();
            if (thumbnailRenderer == null) thumbnailRenderer = FindAnyObjectByType<LabThumbnailRenderer>();

            _catalogItems = LabCatalogItem.CreateDemoCatalog();

            QueryElements();
            BindEvents();
            AttachInputBlocking();
            RefreshSceneMetrics();
            SyncViewState();
        }

        private void OnDisable()
        {
            UnbindEvents();

            if (orthoCamera != null && orthoCamera.ExternalPointerOverUI == IsPointerOverHud)
            {
                orthoCamera.ExternalPointerOverUI = null;
            }
            if (previewController != null && previewController.IsPointerBlockedByUI == IsPointerOverHud)
            {
                previewController.IsPointerBlockedByUI = null;
            }
        }

        private void QueryElements()
        {
            _metricTotalPaved = _root.Q<Label>("metric-total-paved");
            _metricRunway = _root.Q<Label>("metric-runway");
            _metricStands = _root.Q<Label>("metric-stands");
            _btnCam1 = _root.Q<Button>("btn-cam-1");
            _btnCam2 = _root.Q<Button>("btn-cam-2");
            _btnCam3 = _root.Q<Button>("btn-cam-3");
            _btnGridToggle = _root.Q<Button>("btn-grid-toggle");
            _btnHelpToggle = _root.Q<Button>("btn-help-toggle");

            _contextPanel = _root.Q<VisualElement>("contextual-panel");
            _contextCategory = _root.Q<Label>("context-category");
            _contextTitle = _root.Q<Label>("context-title");
            _contextDimensions = _root.Q<Label>("context-dimensions");
            _contextSlope = _root.Q<Label>("context-slope");
            _contextGridCoord = _root.Q<Label>("context-grid-coord");
            _contextRotation = _root.Q<Label>("context-rotation");
            _contextCost = _root.Q<Label>("context-cost");
            _contextStatusBanner = _root.Q<VisualElement>("context-status-banner");
            _contextStatusText = _root.Q<Label>("context-status-text");
            _contextForestNote = _root.Q<VisualElement>("context-forest-note");
            _btnRotatePreview = _root.Q<Button>("btn-rotate-preview");
            _btnCancelTool = _root.Q<Button>("btn-cancel-tool");

            _helpPanel = _root.Q<VisualElement>("help-panel");
            _btnHelpClose = _root.Q<Button>("btn-help-close");

            _catalogDrawer = _root.Q<VisualElement>("catalog-drawer");
            _catalogCategoryTitle = _root.Q<Label>("catalog-category-title");
            _catalogCardsRow = _root.Q<VisualElement>("catalog-cards-row");
            _btnCatRunways = _root.Q<Button>("btn-cat-runways");
            _btnCatTaxiways = _root.Q<Button>("btn-cat-taxiways");
            _btnCatAprons = _root.Q<Button>("btn-cat-aprons");
            _btnCatalogClose = _root.Q<Button>("btn-catalog-close");
        }

        private void BindEvents()
        {
            if (_btnCam1 != null) _btnCam1.clicked += OnCam1Clicked;
            if (_btnCam2 != null) _btnCam2.clicked += OnCam2Clicked;
            if (_btnCam3 != null) _btnCam3.clicked += OnCam3Clicked;
            if (_btnGridToggle != null) _btnGridToggle.clicked += OnGridToggleClicked;
            if (_btnHelpToggle != null) _btnHelpToggle.clicked += OnHelpToggleClicked;
            if (_btnHelpClose != null) _btnHelpClose.clicked += OnHelpCloseClicked;
            if (_btnRotatePreview != null) _btnRotatePreview.clicked += OnRotateClicked;
            if (_btnCancelTool != null) _btnCancelTool.clicked += CancelTool;

            if (_btnCatRunways != null) _btnCatRunways.clicked += OnCatRunwaysClicked;
            if (_btnCatTaxiways != null) _btnCatTaxiways.clicked += OnCatTaxiwaysClicked;
            if (_btnCatAprons != null) _btnCatAprons.clicked += OnCatApronsClicked;
            if (_btnCatalogClose != null) _btnCatalogClose.clicked += CloseCatalog;
        }

        private void UnbindEvents()
        {
            if (_btnCam1 != null) _btnCam1.clicked -= OnCam1Clicked;
            if (_btnCam2 != null) _btnCam2.clicked -= OnCam2Clicked;
            if (_btnCam3 != null) _btnCam3.clicked -= OnCam3Clicked;
            if (_btnGridToggle != null) _btnGridToggle.clicked -= OnGridToggleClicked;
            if (_btnHelpToggle != null) _btnHelpToggle.clicked -= OnHelpToggleClicked;
            if (_btnHelpClose != null) _btnHelpClose.clicked -= OnHelpCloseClicked;
            if (_btnRotatePreview != null) _btnRotatePreview.clicked -= OnRotateClicked;
            if (_btnCancelTool != null) _btnCancelTool.clicked -= CancelTool;

            if (_btnCatRunways != null) _btnCatRunways.clicked -= OnCatRunwaysClicked;
            if (_btnCatTaxiways != null) _btnCatTaxiways.clicked -= OnCatTaxiwaysClicked;
            if (_btnCatAprons != null) _btnCatAprons.clicked -= OnCatApronsClicked;
            if (_btnCatalogClose != null) _btnCatalogClose.clicked -= CloseCatalog;
        }

        private void AttachInputBlocking()
        {
            if (orthoCamera != null) orthoCamera.ExternalPointerOverUI = IsPointerOverHud;
            if (previewController != null) previewController.IsPointerBlockedByUI = IsPointerOverHud;
        }

        private void Update()
        {
            HandleHotkeys();

            if (orthoCamera != null && orthoCamera.ActiveBookmarkIndex != _lastBookmarkIndex)
            {
                _lastBookmarkIndex = orthoCamera.ActiveBookmarkIndex;
                SyncCameraButtons();
            }

            if (previewController != null && !string.IsNullOrEmpty(_selectedItemId))
            {
                if (previewController.SnapshotVersion != _lastSnapshotVersion ||
                    !string.Equals(_lastContextItemId, _selectedItemId, StringComparison.Ordinal))
                {
                    UpdateContextualPanel(previewController.ActiveItem, previewController.CurrentSnapshot);
                }
            }
        }

        private void HandleHotkeys()
        {
            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.gKey.wasPressedThisFrame)
                {
                    bool next = previewController == null || !previewController.ManualGridEnabled;
                    SetGridVisible(next);
                }
                if (kb.f1Key.wasPressedThisFrame)
                {
                    SetHelpVisible(!_helpVisible);
                }
                if (kb.rKey.wasPressedThisFrame && previewController != null && previewController.ActiveItem != null)
                {
                    OnRotateClicked();
                }
                if (kb.escapeKey.wasPressedThisFrame)
                {
                    if (!string.IsNullOrEmpty(_selectedItemId)) CancelTool();
                    else if (_catalogOpen) CloseCatalog();
                    else if (_helpVisible) SetHelpVisible(false);
                }
            }

            Mouse mouse = Mouse.current;
            if (mouse != null && mouse.rightButton.wasPressedThisFrame && !IsPointerOverHud())
            {
                if (!string.IsNullOrEmpty(_selectedItemId))
                {
                    CancelTool();
                }
            }
        }

        public bool IsPointerOverHud()
        {
            if (_root == null || _root.panel == null || Mouse.current == null)
            {
                return false;
            }

            Vector2 screenPos = Mouse.current.position.ReadValue();
            // UI Toolkit panel Y origin is top-left while Input System screen Y is bottom-left
            Vector2 panelPos = RuntimePanelUtils.ScreenToPanel(_root.panel, new Vector2(screenPos.x, Screen.height - screenPos.y));
            VisualElement picked = _root.panel.Pick(panelPos);
            return picked != null && picked != _root;
        }

        public void RefreshSceneMetrics()
        {
            if (sceneMetrics == null) return;
            if (_metricTotalPaved != null)
                _metricTotalPaved.text = $"{sceneMetrics.TotalPavedAreaSqM.ToString("N0", _ptBr)} m²";
            if (_metricRunway != null)
                _metricRunway.text = $"{sceneMetrics.RunwayAreaSqM.ToString("N0", _ptBr)} m²";
            if (_metricStands != null)
                _metricStands.text = sceneMetrics.ParkingStandCount.ToString(_ptBr);
        }

        public void OpenCategory(LabCatalogCategory category)
        {
            if (_catalogOpen && _activeCategory == category)
            {
                CloseCatalog();
                return;
            }

            _catalogOpen = true;
            _activeCategory = category;
            RebuildCatalogCards(category);
            SyncViewState();
            EmitSound("category_open");
        }

        public void CloseCatalog()
        {
            _catalogOpen = false;
            SyncViewState();
            EmitSound("category_close");
        }

        public void SelectItem(string itemId)
        {
            LabCatalogItem found = null;
            for (int i = 0; i < _catalogItems.Length; i++)
            {
                if (_catalogItems[i].id == itemId)
                {
                    found = _catalogItems[i];
                    break;
                }
            }

            if (found == null) return;

            _selectedItemId = found.id;
            _lastSnapshotVersion = -1;
            if (previewController != null)
            {
                previewController.SetActiveItem(found);
            }

            SyncCardSelectionClasses();
            SyncViewState();
            if (previewController != null)
            {
                UpdateContextualPanel(found, previewController.CurrentSnapshot);
            }
            EmitSound("item_select");
        }

        public void CancelTool()
        {
            _selectedItemId = null;
            _lastSnapshotVersion = -1;
            _lastContextItemId = null;
            if (previewController != null)
            {
                previewController.SetActiveItem(null);
            }

            SyncCardSelectionClasses();
            SyncViewState();
            EmitSound("tool_cancel");
        }

        public void SetHelpVisible(bool visible)
        {
            _helpVisible = visible;
            SyncViewState();
            EmitSound(visible ? "help_open" : "help_close");
        }

        public void SetGridVisible(bool visible)
        {
            if (previewController != null)
            {
                previewController.SetManualGridEnabled(visible);
            }
            SyncViewState();
            EmitSound("grid_toggle");
        }

        private void RebuildCatalogCards(LabCatalogCategory category)
        {
            if (_catalogCardsRow == null) return;
            _catalogCardsRow.Clear();
            _cardElements.Clear();

            if (_catalogCategoryTitle != null)
            {
                _catalogCategoryTitle.text = LabCatalogItem.GetCategoryTitle(category);
            }

            var matching = new List<LabCatalogItem>();
            for (int i = 0; i < _catalogItems.Length; i++)
            {
                if (_catalogItems[i].category == category) matching.Add(_catalogItems[i]);
            }

            for (int i = 0; i < matching.Count; i++)
            {
                LabCatalogItem item = matching[i];
                var card = new VisualElement();
                card.AddToClassList("catalog-card");
                if (i == matching.Count - 1) card.AddToClassList("catalog-card-last");
                if (item.id == _selectedItemId) card.AddToClassList(SelectedClass);
                card.pickingMode = PickingMode.Position;

                var thumb = new VisualElement();
                thumb.AddToClassList("card-thumb");
                thumb.pickingMode = PickingMode.Ignore;
                if (thumbnailRenderer != null)
                {
                    RenderTexture rt = thumbnailRenderer.GetOrRenderThumbnail(item);
                    if (rt != null)
                    {
                        thumb.style.backgroundImage = new StyleBackground(Background.FromRenderTexture(rt));
                    }
                }
                card.Add(thumb);

                var title = new Label(item.displayName);
                title.AddToClassList("card-title");
                title.pickingMode = PickingMode.Ignore;
                card.Add(title);

                var metaRow = new VisualElement();
                metaRow.AddToClassList("card-meta-row");
                metaRow.pickingMode = PickingMode.Ignore;

                var dimLabel = new Label(item.dimensionsLabel);
                dimLabel.AddToClassList("card-dim");
                dimLabel.pickingMode = PickingMode.Ignore;
                metaRow.Add(dimLabel);

                var costLabel = new Label(item.costLabel);
                costLabel.AddToClassList("card-cost");
                costLabel.pickingMode = PickingMode.Ignore;
                metaRow.Add(costLabel);

                card.Add(metaRow);

                string capturedId = item.id;
                card.RegisterCallback<ClickEvent>(_ => SelectItem(capturedId));

                _cardElements[item.id] = card;
                _catalogCardsRow.Add(card);
            }
        }

        private void SyncCardSelectionClasses()
        {
            foreach (var kv in _cardElements)
            {
                kv.Value.EnableInClassList(SelectedClass, kv.Key == _selectedItemId);
            }
        }

        private void SyncViewState()
        {
            _catalogDrawer?.EnableInClassList(HiddenClass, !_catalogOpen);
            _btnCatalogClose?.EnableInClassList(HiddenClass, !_catalogOpen);

            _btnCatRunways?.EnableInClassList(ActiveClass, _catalogOpen && _activeCategory == LabCatalogCategory.Runways);
            _btnCatTaxiways?.EnableInClassList(ActiveClass, _catalogOpen && _activeCategory == LabCatalogCategory.Taxiways);
            _btnCatAprons?.EnableInClassList(ActiveClass, _catalogOpen && _activeCategory == LabCatalogCategory.ApronsAndStands);

            _contextPanel?.EnableInClassList(HiddenClass, string.IsNullOrEmpty(_selectedItemId));
            _helpPanel?.EnableInClassList(HiddenClass, !_helpVisible);
            _btnHelpToggle?.EnableInClassList(ActiveClass, _helpVisible);

            bool gridOn = previewController != null && previewController.IsGridCurrentlyVisible;
            _btnGridToggle?.EnableInClassList(ActiveClass, gridOn);

            SyncCameraButtons();
        }

        private void SyncCameraButtons()
        {
            int idx = orthoCamera != null ? orthoCamera.ActiveBookmarkIndex : 0;
            _btnCam1?.EnableInClassList(ActiveClass, idx == 0);
            _btnCam2?.EnableInClassList(ActiveClass, idx == 1);
            _btnCam3?.EnableInClassList(ActiveClass, idx == 2);
        }

        private void UpdateContextualPanel(LabCatalogItem item, LabPreviewSnapshot snap)
        {
            if (item == null || _contextPanel == null) return;

            _lastSnapshotVersion = previewController != null ? previewController.SnapshotVersion : -1;
            _lastContextItemId = item.id;

            if (_contextCategory != null)
                _contextCategory.text = $"{LabCatalogItem.GetCategoryTitle(item.category)} · PRÉVIA";
            if (_contextTitle != null)
                _contextTitle.text = item.displayName;
            if (_contextDimensions != null)
                _contextDimensions.text = $"{snap.sizeX:F0} × {snap.sizeZ:F0} m ({item.AreaSqM.ToString("N0", _ptBr)} m²)";
            if (_contextSlope != null)
                _contextSlope.text = snap.isVisible
                    ? $"{snap.maxMeasuredSlopePercent.ToString("F1", _ptBr)}% / {item.maxSlopePercent.ToString("F1", _ptBr)}%"
                    : $"— / {item.maxSlopePercent.ToString("F1", _ptBr)}%";
            if (_contextGridCoord != null)
                _contextGridCoord.text = snap.isVisible
                    ? $"X {snap.cell.x} · Z {snap.cell.y}"
                    : "—";
            if (_contextRotation != null)
                _contextRotation.text = $"{snap.rotationDegrees}°";
            if (_contextCost != null)
                _contextCost.text = $"{item.ProvisionalCost.ToString("N0", _ptBr)} cr";

            if (_contextStatusBanner != null)
            {
                _contextStatusBanner.EnableInClassList(ValidClass, !snap.isVisible || snap.isValid);
                _contextStatusBanner.EnableInClassList(InvalidClass, snap.isVisible && !snap.isValid);
            }
            if (_contextStatusText != null)
            {
                _contextStatusText.text = string.IsNullOrEmpty(snap.statusMessage)
                    ? "Mova o cursor sobre o terreno"
                    : snap.statusMessage;
            }

            _contextForestNote?.EnableInClassList(HiddenClass, !(snap.isVisible && snap.needsForestClearing));
        }

        private void OnCam1Clicked() { orthoCamera?.ApplyBookmark(0, instant: false); SyncCameraButtons(); EmitSound("cam_switch"); }
        private void OnCam2Clicked() { orthoCamera?.ApplyBookmark(1, instant: false); SyncCameraButtons(); EmitSound("cam_switch"); }
        private void OnCam3Clicked() { orthoCamera?.ApplyBookmark(2, instant: false); SyncCameraButtons(); EmitSound("cam_switch"); }
        private void OnGridToggleClicked() => SetGridVisible(previewController == null || !previewController.ManualGridEnabled);
        private void OnHelpToggleClicked() => SetHelpVisible(!_helpVisible);
        private void OnHelpCloseClicked() => SetHelpVisible(false);
        private void OnRotateClicked() { previewController?.RotatePreview90(); EmitSound("rotate"); }
        private void OnCatRunwaysClicked() => OpenCategory(LabCatalogCategory.Runways);
        private void OnCatTaxiwaysClicked() => OpenCategory(LabCatalogCategory.Taxiways);
        private void OnCatApronsClicked() => OpenCategory(LabCatalogCategory.ApronsAndStands);

        private void EmitSound(string cue)
        {
            OnUiSoundCue?.Invoke(cue);
        }
    }
}
