using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace AirportDominion.Lab
{
    /// <summary>
    /// Zero-allocation per-frame GPU instanced vegetation renderer.
    /// Splits 500 x 500 m spatial sectors into <= 1023 matrix batches, applies frustum culling,
    /// and selects LOD0/LOD1/LOD2 (or culls) based on orthographic zoom size and distance to camera focus.
    /// </summary>
    [ExecuteAlways]
    public sealed class LabVegetationInstancer : MonoBehaviour
    {
        private const int MaxInstancesPerBatch = 1023;

        [SerializeField] private LabVegetationData vegetationData;
        [SerializeField] private LabOrthographicCamera targetCamera;

        private struct CachedBatch
        {
            public Bounds worldBounds;
            public int speciesIndex;
            public Matrix4x4[] matrices;
        }

        private CachedBatch[] _batches = Array.Empty<CachedBatch>();
        private readonly Plane[] _frustumPlanes = new Plane[6];
        private bool _cacheBuilt;
        private LabOrthographicCamera _cachedTargetCamRef;
        private Camera _cachedCamera;

        public LabVegetationData VegetationData => vegetationData;

        public void Configure(LabVegetationData data, LabOrthographicCamera orthoCamera)
        {
            vegetationData = data;
            targetCamera = orthoCamera;
            _cachedTargetCamRef = orthoCamera;
            _cachedCamera = orthoCamera != null ? orthoCamera.GetComponent<Camera>() : null;
            RebuildCache();
        }

        private void OnEnable()
        {
            RebuildCache();
        }

        private void OnDisable()
        {
            _cacheBuilt = false;
        }

        public void RebuildCache()
        {
            _cacheBuilt = false;
            if (vegetationData == null ||
                vegetationData.species == null ||
                vegetationData.sectors == null ||
                vegetationData.allMatrices == null)
            {
                _batches = Array.Empty<CachedBatch>();
                return;
            }

            var list = new List<CachedBatch>(vegetationData.sectors.Length);
            Matrix4x4[] source = vegetationData.allMatrices;

            foreach (LabVegetationData.SectorSlice slice in vegetationData.sectors)
            {
                if (slice.count <= 0 || slice.speciesIndex < 0 || slice.speciesIndex >= vegetationData.species.Length)
                {
                    continue;
                }

                var bounds = new Bounds(slice.boundsCenter, slice.boundsSize);
                int remaining = slice.count;
                int offset = slice.startIndex;

                while (remaining > 0)
                {
                    int batchCount = Mathf.Min(remaining, MaxInstancesPerBatch);
                    var batch = new Matrix4x4[batchCount];
                    Array.Copy(source, offset, batch, 0, batchCount);

                    list.Add(new CachedBatch
                    {
                        worldBounds = bounds,
                        speciesIndex = slice.speciesIndex,
                        matrices = batch
                    });

                    offset += batchCount;
                    remaining -= batchCount;
                }
            }

            _batches = list.ToArray();
            _cacheBuilt = true;
        }

        private void Update()
        {
            if (!_cacheBuilt)
            {
                RebuildCache();
            }

            if (_batches.Length == 0 || vegetationData == null)
            {
                return;
            }

            if (targetCamera != _cachedTargetCamRef)
            {
                _cachedTargetCamRef = targetCamera;
                _cachedCamera = targetCamera != null ? targetCamera.GetComponent<Camera>() : null;
            }

            Camera cam = _cachedCamera != null ? _cachedCamera : Camera.main;
            if (cam == null)
            {
                return;
            }

            GeometryUtility.CalculateFrustumPlanes(cam, _frustumPlanes);
            float orthoSize = cam.orthographic ? cam.orthographicSize : 120f;
            Vector3 focus = targetCamera != null
                ? targetCamera.FocusPoint
                : cam.transform.position + cam.transform.forward * 200f;

            LabVegetationData.SpeciesDef[] speciesArray = vegetationData.species;

            for (int i = 0; i < _batches.Length; i++)
            {
                ref readonly CachedBatch batch = ref _batches[i];
                LabVegetationData.SpeciesDef sp = speciesArray[batch.speciesIndex];

                if (orthoSize > sp.maxCullOrthoSize)
                {
                    continue;
                }

                float dx = batch.worldBounds.center.x - focus.x;
                float dz = batch.worldBounds.center.z - focus.z;
                float maxDist = sp.maxCullDistanceFromFocus + batch.worldBounds.extents.magnitude;
                if (dx * dx + dz * dz > maxDist * maxDist)
                {
                    continue;
                }

                if (!GeometryUtility.TestPlanesAABB(_frustumPlanes, batch.worldBounds))
                {
                    continue;
                }

                // Select LOD by orthographic zoom + mild distance weighting
                float distToFocus = Mathf.Sqrt(dx * dx + dz * dz);
                float effectiveSize = orthoSize + distToFocus * 0.055f;

                Mesh trunkMesh;
                Mesh foliageMesh;
                if (effectiveSize <= sp.lod0MaxOrthoSize)
                {
                    trunkMesh = sp.trunkLod0;
                    foliageMesh = sp.foliageLod0;
                }
                else if (effectiveSize <= sp.lod1MaxOrthoSize && sp.foliageLod1 != null)
                {
                    trunkMesh = sp.trunkLod1;
                    foliageMesh = sp.foliageLod1;
                }
                else if (sp.foliageLod2 != null)
                {
                    trunkMesh = sp.trunkLod2;
                    foliageMesh = sp.foliageLod2;
                }
                else
                {
                    trunkMesh = sp.trunkLod1 != null ? sp.trunkLod1 : sp.trunkLod0;
                    foliageMesh = sp.foliageLod1 != null ? sp.foliageLod1 : sp.foliageLod0;
                }

                ShadowCastingMode shadowMode = sp.castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;

                if (trunkMesh != null && sp.trunkMaterial != null)
                {
                    var trunkParams = new RenderParams(sp.trunkMaterial)
                    {
                        shadowCastingMode = shadowMode,
                        receiveShadows = true,
                        worldBounds = batch.worldBounds,
                        layer = gameObject.layer
                    };
                    Graphics.RenderMeshInstanced(trunkParams, trunkMesh, 0, batch.matrices, batch.matrices.Length);
                }

                if (foliageMesh != null && sp.foliageMaterial != null)
                {
                    var foliageParams = new RenderParams(sp.foliageMaterial)
                    {
                        shadowCastingMode = shadowMode,
                        receiveShadows = true,
                        worldBounds = batch.worldBounds,
                        layer = gameObject.layer
                    };
                    Graphics.RenderMeshInstanced(foliageParams, foliageMesh, 0, batch.matrices, batch.matrices.Length);
                }
            }
        }
    }
}
