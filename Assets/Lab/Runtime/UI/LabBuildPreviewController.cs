using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace AirportDominion.Lab.UI
{
    public struct LabPreviewSnapshot
    {
        public bool hasItem;
        public bool isVisible;
        public bool isValid;
        public bool needsForestClearing;
        public float sizeX;
        public float sizeZ;
        public float maxMeasuredSlopePercent;
        public float maxAllowedSlopePercent;
        public Vector2Int cell;
        public int rotationDegrees;
        public string statusMessage;
    }

    /// <summary>
    /// Renders the optional local 5 m world grid (conforming to terrain elevation) and the
    /// live grid-snapped ghost preview for the selected catalog item, validating map bounds,
    /// terrain slope against item.maxSlopePercent, and dense forest clearing requirements.
    /// </summary>
    public sealed class LabBuildPreviewController : MonoBehaviour
    {
        private const float GridHalfExtentMeters = 120f;
        private const float GridHeightOffset = 0.28f;
        private const float PreviewHeightOffset = 0.36f;

        [Header("Scene References")]
        [SerializeField] private Terrain playableTerrain;
        [SerializeField] private LabOrthographicCamera orthoCamera;

        [Header("Materials")]
        [SerializeField] private Material previewValidMaterial;
        [SerializeField] private Material previewInvalidMaterial;
        [SerializeField] private Material previewOutlineValidMaterial;
        [SerializeField] private Material previewOutlineInvalidMaterial;
        [SerializeField] private Material gridMinorMaterial;
        [SerializeField] private Material gridMajorMaterial;

        public Func<bool> IsPointerBlockedByUI { get; set; }

        private LabCatalogItem _activeItem;
        private int _rotationIndex; // 0 = 0°, 1 = 90°, 2 = 180°, 3 = 270°
        private bool _manualGridEnabled;
        private bool _hasDemoOverride;
        private Vector3 _demoWorldPosition;
        private Vector3 _lastSnappedWorldPos;
        private Vector3 _lastGridCenter;
        private bool _gridDirty = true;
        private bool _previewDirty = true;
        private string _lastPreviewItemId;
        private int _lastPreviewRotation = -1;
        private float _lastPreviewSnappedX = float.NaN;
        private float _lastPreviewSnappedZ = float.NaN;

        private readonly List<Vector3> _fillVerts = new List<Vector3>(256);
        private readonly List<int> _fillTris = new List<int>(1024);
        private readonly List<Vector3> _outVerts = new List<Vector3>(256);
        private readonly List<int> _outTris = new List<int>(512);
        private readonly List<Vector3> _gridMinorVerts = new List<Vector3>(4096);
        private readonly List<int> _gridMinorIndices = new List<int>(4096);
        private readonly List<Vector3> _gridMajorVerts = new List<Vector3>(1024);
        private readonly List<int> _gridMajorIndices = new List<int>(1024);
        private LabOrthographicCamera _cachedOrthoRef;
        private Camera _cachedCamera;

        private GameObject _gridRoot;
        private MeshFilter _gridMinorFilter;
        private MeshFilter _gridMajorFilter;
        private Mesh _gridMinorMesh;
        private Mesh _gridMajorMesh;

        private GameObject _previewRoot;
        private MeshFilter _previewFillFilter;
        private MeshRenderer _previewFillRenderer;
        private MeshFilter _previewOutlineFilter;
        private MeshRenderer _previewOutlineRenderer;
        private Mesh _previewFillMesh;
        private Mesh _previewOutlineMesh;

        public LabCatalogItem ActiveItem => _activeItem;
        public bool ManualGridEnabled => _manualGridEnabled;
        public bool IsGridCurrentlyVisible => _manualGridEnabled || _activeItem != null;
        public int RotationDegrees => (_rotationIndex % 4) * 90;
        public int SnapshotVersion { get; private set; }
        public LabPreviewSnapshot CurrentSnapshot { get; private set; }

        public void Configure(
            Terrain terrain,
            LabOrthographicCamera cameraController,
            Material validMat,
            Material invalidMat,
            Material outlineValidMat,
            Material outlineInvalidMat,
            Material minorGridMat,
            Material majorGridMat)
        {
            playableTerrain = terrain;
            orthoCamera = cameraController;
            previewValidMaterial = validMat;
            previewInvalidMaterial = invalidMat;
            previewOutlineValidMaterial = outlineValidMat;
            previewOutlineInvalidMaterial = outlineInvalidMat;
            gridMinorMaterial = minorGridMat;
            gridMajorMaterial = majorGridMat;
        }

        private void Awake()
        {
            EnsureVisualObjects();
            SetPreviewVisible(false);
            SetGridVisible(false);
        }

        public void SetActiveItem(LabCatalogItem item)
        {
            _activeItem = item;
            _rotationIndex = 0;
            _gridDirty = true;
            _previewDirty = true;

            if (_activeItem == null)
            {
                _lastPreviewItemId = null;
                _lastPreviewRotation = -1;
                _lastPreviewSnappedX = float.NaN;
                _lastPreviewSnappedZ = float.NaN;
                SetPreviewVisible(false);
                CurrentSnapshot = default;
                SnapshotVersion++;
                _previewDirty = false;
            }
        }

        public void RotatePreview90()
        {
            if (_activeItem == null) return;
            _rotationIndex = (_rotationIndex + 1) % 4;
            _previewDirty = true;
        }

        public void SetManualGridEnabled(bool enabled)
        {
            _manualGridEnabled = enabled;
            _gridDirty = true;
        }

        public void SetDemoPreviewWorldPosition(Vector3 worldPos)
        {
            bool changed = !_hasDemoOverride || (worldPos - _demoWorldPosition).sqrMagnitude > 0.0001f;
            _hasDemoOverride = true;
            _demoWorldPosition = worldPos;
            if (!changed)
            {
                return;
            }

            Vector3 snapped = LabGridConfig.SnapToGrid(worldPos);
            if (Mathf.Abs(snapped.x - _lastPreviewSnappedX) > 0.01f ||
                Mathf.Abs(snapped.z - _lastPreviewSnappedZ) > 0.01f ||
                !CurrentSnapshot.isVisible)
            {
                _previewDirty = true;
            }

            // Grid only snaps every 25 m; UpdatePreviewAndGrid() handles exact center delta
            UpdatePreviewAndGrid();
        }

        public void ClearDemoOverride()
        {
            _hasDemoOverride = false;
            _gridDirty = true;
            _previewDirty = true;
        }

        private void Update()
        {
            UpdatePreviewAndGrid();
        }

        private void UpdatePreviewAndGrid()
        {
            EnsureVisualObjects();

            if (playableTerrain == null)
            {
                playableTerrain = FindAnyObjectByType<Terrain>();
            }
            if (orthoCamera == null)
            {
                orthoCamera = FindAnyObjectByType<LabOrthographicCamera>();
            }
            if (orthoCamera != _cachedOrthoRef)
            {
                _cachedOrthoRef = orthoCamera;
                _cachedCamera = orthoCamera != null ? orthoCamera.GetComponent<Camera>() : null;
            }

            Camera cam = _cachedCamera != null ? _cachedCamera : Camera.main;
            Vector3 previewTargetWorld = _lastSnappedWorldPos;
            bool hasTargetWorld = false;

            if (_activeItem != null)
            {
                if (_hasDemoOverride)
                {
                    previewTargetWorld = _demoWorldPosition;
                    hasTargetWorld = true;
                }
                else if (cam != null && Mouse.current != null && !IsPointerBlocked())
                {
                    Vector2 screenPos = Mouse.current.position.ReadValue();
                    Ray ray = cam.ScreenPointToRay(screenPos);
                    if (playableTerrain != null &&
                        playableTerrain.TryGetComponent<TerrainCollider>(out TerrainCollider tc) &&
                        tc.Raycast(ray, out RaycastHit hit, 8000f))
                    {
                        previewTargetWorld = hit.point;
                        hasTargetWorld = true;
                    }
                    else
                    {
                        var fallbackPlane = new Plane(Vector3.up, new Vector3(0f, LabGridConfig.AirportElevation, 0f));
                        if (fallbackPlane.Raycast(ray, out float enter))
                        {
                            previewTargetWorld = ray.GetPoint(enter);
                            hasTargetWorld = true;
                        }
                    }
                }
            }

            // Update local 5 m grid
            bool showGrid = IsGridCurrentlyVisible;
            SetGridVisible(showGrid);
            if (showGrid)
            {
                Vector3 centerSource = hasTargetWorld
                    ? previewTargetWorld
                    : (orthoCamera != null ? orthoCamera.FocusPoint : Vector3.zero);
                Vector3 snappedCenter = new Vector3(
                    Mathf.Round(centerSource.x / 25f) * 25f,
                    0f,
                    Mathf.Round(centerSource.z / 25f) * 25f
                );

                if (_gridDirty || (snappedCenter - _lastGridCenter).sqrMagnitude > 0.1f)
                {
                    RebuildLocalGrid(snappedCenter.x, snappedCenter.z);
                    _lastGridCenter = snappedCenter;
                    _gridDirty = false;
                }
            }

            // Update ghost preview
            if (_activeItem == null || !hasTargetWorld)
            {
                SetPreviewVisible(false);
                bool hasItem = _activeItem != null;
                int rotDeg = RotationDegrees;
                if (_previewDirty || CurrentSnapshot.isVisible || CurrentSnapshot.hasItem != hasItem || CurrentSnapshot.rotationDegrees != rotDeg)
                {
                    CurrentSnapshot = new LabPreviewSnapshot
                    {
                        hasItem = hasItem,
                        isVisible = false,
                        sizeX = hasItem ? GetActiveSizeX() : 0f,
                        sizeZ = hasItem ? GetActiveSizeZ() : 0f,
                        maxAllowedSlopePercent = hasItem ? _activeItem.maxSlopePercent : 0f,
                        rotationDegrees = rotDeg,
                        statusMessage = hasItem ? "Mova o cursor sobre o terreno" : string.Empty
                    };
                    SnapshotVersion++;
                    _previewDirty = false;
                }
                return;
            }

            Vector3 snapped = LabGridConfig.SnapToGrid(previewTargetWorld);
            bool needsRebuild = _previewDirty
                || !string.Equals(_lastPreviewItemId, _activeItem.id, StringComparison.Ordinal)
                || _lastPreviewRotation != _rotationIndex
                || Mathf.Abs(snapped.x - _lastPreviewSnappedX) > 0.01f
                || Mathf.Abs(snapped.z - _lastPreviewSnappedZ) > 0.01f
                || !CurrentSnapshot.isVisible;

            if (needsRebuild)
            {
                float groundY = SampleTerrainHeight(snapped.x, snapped.z);
                snapped.y = groundY;
                _lastSnappedWorldPos = snapped;

                float sx = GetActiveSizeX();
                float sz = GetActiveSizeZ();

                EvaluateFootprint(
                    snapped.x,
                    snapped.z,
                    sx,
                    sz,
                    _activeItem.maxSlopePercent,
                    out bool isValid,
                    out bool needsClearing,
                    out float maxSlopePercent,
                    out string statusMessage
                );

                RebuildPreviewMeshes(snapped.x, snapped.z, sx, sz);
                _previewFillRenderer.sharedMaterial = isValid ? previewValidMaterial : previewInvalidMaterial;
                _previewOutlineRenderer.sharedMaterial = isValid ? previewOutlineValidMaterial : previewOutlineInvalidMaterial;

                CurrentSnapshot = new LabPreviewSnapshot
                {
                    hasItem = true,
                    isVisible = true,
                    isValid = isValid,
                    needsForestClearing = needsClearing,
                    sizeX = sx,
                    sizeZ = sz,
                    maxMeasuredSlopePercent = maxSlopePercent,
                    maxAllowedSlopePercent = _activeItem.maxSlopePercent,
                    cell = LabGridConfig.WorldToCell(snapped),
                    rotationDegrees = RotationDegrees,
                    statusMessage = statusMessage
                };
                SnapshotVersion++;

                _lastPreviewItemId = _activeItem.id;
                _lastPreviewRotation = _rotationIndex;
                _lastPreviewSnappedX = snapped.x;
                _lastPreviewSnappedZ = snapped.z;
                _previewDirty = false;
            }

            SetPreviewVisible(true);
        }

        private float GetActiveSizeX()
        {
            if (_activeItem == null) return 0f;
            return (_rotationIndex % 2 == 0) ? _activeItem.previewSizeX : _activeItem.previewSizeZ;
        }

        private float GetActiveSizeZ()
        {
            if (_activeItem == null) return 0f;
            return (_rotationIndex % 2 == 0) ? _activeItem.previewSizeZ : _activeItem.previewSizeX;
        }

        private void EvaluateFootprint(
            float centerX,
            float centerZ,
            float sizeX,
            float sizeZ,
            float maxAllowedSlopePercent,
            out bool isValid,
            out bool needsClearing,
            out float maxSlopePercent,
            out string statusMessage)
        {
            float halfX = sizeX * 0.5f;
            float halfZ = sizeZ * 0.5f;
            float limit = LabGridConfig.HalfMapSizeMeters - 10f;

            bool outOfBounds =
                centerX - halfX < -limit ||
                centerX + halfX > limit ||
                centerZ - halfZ < -limit ||
                centerZ + halfZ > limit;

            maxSlopePercent = 0f;
            needsClearing = false;

            for (int iz = -1; iz <= 1; iz++)
            {
                float wz = centerZ + iz * halfZ;
                for (int ix = -1; ix <= 1; ix++)
                {
                    float wx = centerX + ix * halfX;
                    float slopeDeg = SampleTerrainSlopeDegrees(wx, wz);
                    float slopePct = Mathf.Tan(slopeDeg * Mathf.Deg2Rad) * 100f;
                    if (slopePct > maxSlopePercent) maxSlopePercent = slopePct;

                    float h = SampleTerrainHeight(wx, wz);
                    if (LabTerrainMath.SampleForestDensity(wx, wz, h, slopeDeg) > 0.25f)
                    {
                        needsClearing = true;
                    }
                }
            }

            if (outOfBounds)
            {
                isValid = false;
                statusMessage = "Fora dos limites do terreno (4 × 4 km)";
            }
            else if (maxSlopePercent > maxAllowedSlopePercent)
            {
                isValid = false;
                statusMessage = $"Declive acima do limite ({maxSlopePercent:F1}% > {maxAllowedSlopePercent:F1}%)";
            }
            else
            {
                isValid = true;
                statusMessage = needsClearing
                    ? "Válido após desmatamento da área"
                    : "Área apta para posicionamento";
            }
        }

        private void RebuildPreviewMeshes(float centerX, float centerZ, float sizeX, float sizeZ)
        {
            float halfX = sizeX * 0.5f;
            float halfZ = sizeZ * 0.5f;

            int segX = Mathf.Clamp(Mathf.CeilToInt(sizeX / 10f), 2, 16);
            int segZ = Mathf.Clamp(Mathf.CeilToInt(sizeZ / 10f), 2, 16);

            _fillVerts.Clear();
            _fillTris.Clear();

            for (int iz = 0; iz <= segZ; iz++)
            {
                float wz = centerZ - halfZ + (iz / (float)segZ) * sizeZ;
                for (int ix = 0; ix <= segX; ix++)
                {
                    float wx = centerX - halfX + (ix / (float)segX) * sizeX;
                    float wy = SampleTerrainHeight(wx, wz) + PreviewHeightOffset;
                    _fillVerts.Add(new Vector3(wx, wy, wz));
                }
            }

            int row = segX + 1;
            for (int iz = 0; iz < segZ; iz++)
            {
                for (int ix = 0; ix < segX; ix++)
                {
                    int i0 = iz * row + ix;
                    int i1 = i0 + 1;
                    int i2 = i0 + row;
                    int i3 = i2 + 1;
                    _fillTris.Add(i0); _fillTris.Add(i2); _fillTris.Add(i1);
                    _fillTris.Add(i1); _fillTris.Add(i2); _fillTris.Add(i3);
                }
            }

            _previewFillMesh.Clear();
            _previewFillMesh.SetVertices(_fillVerts);
            _previewFillMesh.SetTriangles(_fillTris, 0);
            _previewFillMesh.RecalculateNormals();
            _previewFillMesh.RecalculateBounds();

            // Thick solid outline ribbon around the perimeter (crisp at every zoom level)
            float bandW = Mathf.Clamp(Mathf.Min(sizeX, sizeZ) * 0.04f, 0.7f, 1.8f);
            float outY = PreviewHeightOffset + 0.06f;

            _outVerts.Clear();
            _outTris.Clear();
            AddOutlineStrip(_outVerts, _outTris, centerX - halfX, centerZ - halfZ, centerX + halfX, centerZ - halfZ, bandW, outY, segX);
            AddOutlineStrip(_outVerts, _outTris, centerX + halfX, centerZ - halfZ, centerX + halfX, centerZ + halfZ, bandW, outY, segZ);
            AddOutlineStrip(_outVerts, _outTris, centerX + halfX, centerZ + halfZ, centerX - halfX, centerZ + halfZ, bandW, outY, segX);
            AddOutlineStrip(_outVerts, _outTris, centerX - halfX, centerZ + halfZ, centerX - halfX, centerZ - halfZ, bandW, outY, segZ);

            _previewOutlineMesh.Clear();
            _previewOutlineMesh.SetVertices(_outVerts);
            _previewOutlineMesh.SetTriangles(_outTris, 0);
            _previewOutlineMesh.RecalculateNormals();
            _previewOutlineMesh.RecalculateBounds();
        }

        private void AddOutlineStrip(
            List<Vector3> verts, List<int> tris,
            float x0, float z0, float x1, float z1,
            float width, float yOffset, int segments)
        {
            Vector2 dir = new Vector2(x1 - x0, z1 - z0).normalized;
            Vector2 perp = new Vector2(-dir.y, dir.x) * (width * 0.5f);

            int baseIdx = verts.Count;
            for (int i = 0; i <= segments; i++)
            {
                float t = i / (float)segments;
                float x = Mathf.Lerp(x0, x1, t);
                float z = Mathf.Lerp(z0, z1, t);

                float lx = x - perp.x;
                float lz = z - perp.y;
                float rx = x + perp.x;
                float rz = z + perp.y;

                verts.Add(new Vector3(lx, SampleTerrainHeight(lx, lz) + yOffset, lz));
                verts.Add(new Vector3(rx, SampleTerrainHeight(rx, rz) + yOffset, rz));
            }

            for (int i = 0; i < segments; i++)
            {
                int i0 = baseIdx + i * 2;
                tris.Add(i0); tris.Add(i0 + 2); tris.Add(i0 + 1);
                tris.Add(i0 + 1); tris.Add(i0 + 2); tris.Add(i0 + 3);
            }
        }

        private void RebuildLocalGrid(float centerX, float centerZ)
        {
            float minX = Mathf.Max(-LabGridConfig.HalfMapSizeMeters, centerX - GridHalfExtentMeters);
            float maxX = Mathf.Min(LabGridConfig.HalfMapSizeMeters, centerX + GridHalfExtentMeters);
            float minZ = Mathf.Max(-LabGridConfig.HalfMapSizeMeters, centerZ - GridHalfExtentMeters);
            float maxZ = Mathf.Min(LabGridConfig.HalfMapSizeMeters, centerZ + GridHalfExtentMeters);

            _gridMinorVerts.Clear();
            _gridMinorIndices.Clear();
            _gridMajorVerts.Clear();
            _gridMajorIndices.Clear();

            float startX = Mathf.Ceil(minX / LabGridConfig.GridCellSize) * LabGridConfig.GridCellSize;
            float startZ = Mathf.Ceil(minZ / LabGridConfig.GridCellSize) * LabGridConfig.GridCellSize;
            const float sampleStep = 10f;

            for (float x = startX; x <= maxX + 0.01f; x += LabGridConfig.GridCellSize)
            {
                bool isMajor = Mathf.Abs(Mathf.Repeat(x, 25f)) < 0.05f || Mathf.Abs(Mathf.Repeat(x, 25f) - 25f) < 0.05f;
                var verts = isMajor ? _gridMajorVerts : _gridMinorVerts;
                var indices = isMajor ? _gridMajorIndices : _gridMinorIndices;

                for (float z = minZ; z < maxZ - 0.01f; z += sampleStep)
                {
                    float zNext = Mathf.Min(z + sampleStep, maxZ);
                    indices.Add(verts.Count);
                    verts.Add(new Vector3(x, SampleTerrainHeight(x, z) + GridHeightOffset, z));
                    indices.Add(verts.Count);
                    verts.Add(new Vector3(x, SampleTerrainHeight(x, zNext) + GridHeightOffset, zNext));
                }
            }

            for (float z = startZ; z <= maxZ + 0.01f; z += LabGridConfig.GridCellSize)
            {
                bool isMajor = Mathf.Abs(Mathf.Repeat(z, 25f)) < 0.05f || Mathf.Abs(Mathf.Repeat(z, 25f) - 25f) < 0.05f;
                var verts = isMajor ? _gridMajorVerts : _gridMinorVerts;
                var indices = isMajor ? _gridMajorIndices : _gridMinorIndices;

                for (float x = minX; x < maxX - 0.01f; x += sampleStep)
                {
                    float xNext = Mathf.Min(x + sampleStep, maxX);
                    indices.Add(verts.Count);
                    verts.Add(new Vector3(x, SampleTerrainHeight(x, z) + GridHeightOffset, z));
                    indices.Add(verts.Count);
                    verts.Add(new Vector3(xNext, SampleTerrainHeight(xNext, z) + GridHeightOffset, z));
                }
            }

            _gridMinorMesh.Clear();
            _gridMinorMesh.SetVertices(_gridMinorVerts);
            _gridMinorMesh.SetIndices(_gridMinorIndices, MeshTopology.Lines, 0);
            _gridMinorMesh.RecalculateBounds();

            _gridMajorMesh.Clear();
            _gridMajorMesh.SetVertices(_gridMajorVerts);
            _gridMajorMesh.SetIndices(_gridMajorIndices, MeshTopology.Lines, 0);
            _gridMajorMesh.RecalculateBounds();
        }

        private float SampleTerrainHeight(float worldX, float worldZ)
        {
            if (playableTerrain != null)
            {
                return playableTerrain.SampleHeight(new Vector3(worldX, 0f, worldZ)) + playableTerrain.transform.position.y;
            }
            return LabTerrainMath.SampleWorldHeight(worldX, worldZ);
        }

        private float SampleTerrainSlopeDegrees(float worldX, float worldZ)
        {
            if (playableTerrain != null && playableTerrain.terrainData != null)
            {
                TerrainData td = playableTerrain.terrainData;
                float nx = Mathf.Clamp01((worldX - playableTerrain.transform.position.x) / td.size.x);
                float nz = Mathf.Clamp01((worldZ - playableTerrain.transform.position.z) / td.size.z);
                return td.GetSteepness(nx, nz);
            }
            return 0f;
        }

        private bool IsPointerBlocked()
        {
            return IsPointerBlockedByUI != null && IsPointerBlockedByUI();
        }

        private void EnsureVisualObjects()
        {
            if (_gridRoot == null)
            {
                _gridRoot = new GameObject("LocalGrid_5m");
                _gridRoot.transform.SetParent(transform, false);

                _gridMinorMesh = new Mesh { name = "GridMinorMesh" };
                var minorGo = new GameObject("MinorLines");
                minorGo.transform.SetParent(_gridRoot.transform, false);
                _gridMinorFilter = minorGo.AddComponent<MeshFilter>();
                _gridMinorFilter.sharedMesh = _gridMinorMesh;
                var minorMr = minorGo.AddComponent<MeshRenderer>();
                minorMr.sharedMaterial = gridMinorMaterial;
                minorMr.shadowCastingMode = ShadowCastingMode.Off;
                minorMr.receiveShadows = false;

                _gridMajorMesh = new Mesh { name = "GridMajorMesh" };
                var majorGo = new GameObject("MajorLines");
                majorGo.transform.SetParent(_gridRoot.transform, false);
                _gridMajorFilter = majorGo.AddComponent<MeshFilter>();
                _gridMajorFilter.sharedMesh = _gridMajorMesh;
                var majorMr = majorGo.AddComponent<MeshRenderer>();
                majorMr.sharedMaterial = gridMajorMaterial;
                majorMr.shadowCastingMode = ShadowCastingMode.Off;
                majorMr.receiveShadows = false;
            }

            if (_previewRoot == null)
            {
                _previewRoot = new GameObject("GhostPreview");
                _previewRoot.transform.SetParent(transform, false);

                _previewFillMesh = new Mesh { name = "PreviewFillMesh" };
                var fillGo = new GameObject("Fill");
                fillGo.transform.SetParent(_previewRoot.transform, false);
                _previewFillFilter = fillGo.AddComponent<MeshFilter>();
                _previewFillFilter.sharedMesh = _previewFillMesh;
                _previewFillRenderer = fillGo.AddComponent<MeshRenderer>();
                _previewFillRenderer.sharedMaterial = previewValidMaterial;
                _previewFillRenderer.shadowCastingMode = ShadowCastingMode.Off;
                _previewFillRenderer.receiveShadows = false;

                _previewOutlineMesh = new Mesh { name = "PreviewOutlineMesh" };
                var outGo = new GameObject("Outline");
                outGo.transform.SetParent(_previewRoot.transform, false);
                _previewOutlineFilter = outGo.AddComponent<MeshFilter>();
                _previewOutlineFilter.sharedMesh = _previewOutlineMesh;
                _previewOutlineRenderer = outGo.AddComponent<MeshRenderer>();
                _previewOutlineRenderer.sharedMaterial = previewOutlineValidMaterial;
                _previewOutlineRenderer.shadowCastingMode = ShadowCastingMode.Off;
                _previewOutlineRenderer.receiveShadows = false;
            }
        }

        private void SetGridVisible(bool visible)
        {
            if (_gridRoot != null && _gridRoot.activeSelf != visible)
            {
                _gridRoot.SetActive(visible);
            }
        }

        private void SetPreviewVisible(bool visible)
        {
            if (_previewRoot != null && _previewRoot.activeSelf != visible)
            {
                _previewRoot.SetActive(visible);
            }
        }

        private void OnDestroy()
        {
            if (_gridMinorMesh != null) Destroy(_gridMinorMesh);
            if (_gridMajorMesh != null) Destroy(_gridMajorMesh);
            if (_previewFillMesh != null) Destroy(_previewFillMesh);
            if (_previewOutlineMesh != null) Destroy(_previewOutlineMesh);
        }
    }
}
