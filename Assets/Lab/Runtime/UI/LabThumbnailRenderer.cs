using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace AirportDominion.Lab.UI
{
    /// <summary>
    /// Isolated offscreen 3D thumbnail studio (layer 31, Y = -500 m) that renders each catalog item
    /// once into a cached RenderTexture (256 x 144, ARGB32, 4x AA) using real project materials.
    /// Zero per-frame cost once cached.
    /// </summary>
    public sealed class LabThumbnailRenderer : MonoBehaviour
    {
        public const int StudioLayer = 31;
        private const int ThumbWidth = 256;
        private const int ThumbHeight = 144;
        private static readonly Vector3 StudioOrigin = new Vector3(0f, -500f, 0f);
        private static readonly Color BackgroundSlate = new Color(0.118f, 0.145f, 0.184f, 1f);

        [Header("Project Materials (assigned by scene builder)")]
        [SerializeField] private Material runwayAsphaltMaterial;
        [SerializeField] private Material shoulderAsphaltMaterial;
        [SerializeField] private Material taxiwayAsphaltMaterial;
        [SerializeField] private Material apronConcreteMaterial;
        [SerializeField] private Material markingWhiteMaterial;
        [SerializeField] private Material markingYellowMaterial;
        [SerializeField] private Material markingRedMaterial;
        [SerializeField] private Material serviceDarkMaterial;
        [SerializeField] private GameObject parkingStandPrefab;

        private readonly Dictionary<string, RenderTexture> _cache = new Dictionary<string, RenderTexture>();
        private Camera _studioCamera;
        private Light _studioLight;
        private Material _turfBaseMaterial;
        private bool _initialized;

        public void ConfigureAssets(
            Material runwayAsphalt,
            Material shoulderAsphalt,
            Material taxiwayAsphalt,
            Material apronConcrete,
            Material markingWhite,
            Material markingYellow,
            Material markingRed,
            Material serviceDark,
            GameObject standPrefab)
        {
            runwayAsphaltMaterial = runwayAsphalt;
            shoulderAsphaltMaterial = shoulderAsphalt;
            taxiwayAsphaltMaterial = taxiwayAsphalt;
            apronConcreteMaterial = apronConcrete;
            markingWhiteMaterial = markingWhite;
            markingYellowMaterial = markingYellow;
            markingRedMaterial = markingRed;
            serviceDarkMaterial = serviceDark;
            parkingStandPrefab = standPrefab;
        }

        public RenderTexture GetOrRenderThumbnail(LabCatalogItem item)
        {
            if (item == null) return null;

            if (_cache.TryGetValue(item.id, out RenderTexture existing) && existing != null)
            {
                return existing;
            }

            EnsureStudio();

            GameObject model = BuildThumbnailModel(item);
            model.transform.position = StudioOrigin;
            SetLayerRecursively(model, StudioLayer);

            Bounds bounds = ComputeBounds(model);
            FrameCamera(bounds);

            var rt = new RenderTexture(ThumbWidth, ThumbHeight, 24, RenderTextureFormat.ARGB32)
            {
                name = $"Thumb_{item.id}",
                antiAliasing = 4,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            rt.Create();

            bool prevFog = RenderSettings.fog;
            Light prevSun = RenderSettings.sun;
            AmbientMode prevAmbientMode = RenderSettings.ambientMode;
            Color prevSky = RenderSettings.ambientSkyColor;
            Color prevEquator = RenderSettings.ambientEquatorColor;
            Color prevGround = RenderSettings.ambientGroundColor;

            try
            {
                RenderSettings.fog = false;
                RenderSettings.sun = _studioLight;
                RenderSettings.ambientMode = AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = new Color(0.36f, 0.40f, 0.46f, 1f);
                RenderSettings.ambientEquatorColor = new Color(0.28f, 0.31f, 0.34f, 1f);
                RenderSettings.ambientGroundColor = new Color(0.16f, 0.18f, 0.20f, 1f);

                _studioLight.enabled = true;
                _studioCamera.targetTexture = rt;
                _studioCamera.Render();
            }
            finally
            {
                _studioCamera.targetTexture = null;
                _studioLight.enabled = false;

                RenderSettings.fog = prevFog;
                RenderSettings.sun = prevSun;
                RenderSettings.ambientMode = prevAmbientMode;
                RenderSettings.ambientSkyColor = prevSky;
                RenderSettings.ambientEquatorColor = prevEquator;
                RenderSettings.ambientGroundColor = prevGround;
            }

            Destroy(model);
            _cache[item.id] = rt;
            return rt;
        }

        private void EnsureStudio()
        {
            if (_initialized) return;

            var camGo = new GameObject("ThumbnailStudioCamera");
            camGo.transform.SetParent(transform, false);
            camGo.layer = StudioLayer;
            _studioCamera = camGo.AddComponent<Camera>();
            _studioCamera.enabled = false;
            _studioCamera.orthographic = true;
            _studioCamera.clearFlags = CameraClearFlags.SolidColor;
            _studioCamera.backgroundColor = BackgroundSlate;
            _studioCamera.cullingMask = 1 << StudioLayer;
            _studioCamera.nearClipPlane = 0.5f;
            _studioCamera.farClipPlane = 400f;
            _studioCamera.aspect = ThumbWidth / (float)ThumbHeight;
            _studioCamera.allowHDR = false;

            var urpCam = camGo.AddComponent<UniversalAdditionalCameraData>();
            urpCam.renderPostProcessing = false;
            urpCam.renderShadows = false;
            urpCam.antialiasing = AntialiasingMode.None;

            var lightGo = new GameObject("ThumbnailStudioLight");
            lightGo.transform.SetParent(transform, false);
            lightGo.transform.rotation = Quaternion.Euler(46f, 145f, 0f);
            lightGo.layer = StudioLayer;
            _studioLight = lightGo.AddComponent<Light>();
            _studioLight.type = LightType.Directional;
            _studioLight.color = new Color(1.0f, 0.98f, 0.94f, 1f);
            _studioLight.intensity = 1.0f;
            _studioLight.shadows = LightShadows.None;
            _studioLight.cullingMask = 1 << StudioLayer;
            _studioLight.enabled = false;

            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit != null)
            {
                _turfBaseMaterial = new Material(lit);
                _turfBaseMaterial.SetColor("_BaseColor", new Color(0.24f, 0.34f, 0.19f, 1f));
                _turfBaseMaterial.SetFloat("_Smoothness", 0.08f);
            }
            else
            {
                Debug.LogError("[LabThumbnailRenderer] Shader 'Universal Render Pipeline/Lit' not found.");
            }

            _initialized = true;
        }

        private GameObject BuildThumbnailModel(LabCatalogItem item)
        {
            var root = new GameObject($"ThumbModel_{item.id}");

            switch (item.thumbnailKind)
            {
                case LabThumbnailKind.Runway30:
                    BuildRunwayDiorama(root.transform, length: 48f, width: 16f, shoulder: 2.2f);
                    break;
                case LabThumbnailKind.Runway20:
                    BuildRunwayDiorama(root.transform, length: 46f, width: 11f, shoulder: 1.6f);
                    break;
                case LabThumbnailKind.Taxiway25:
                    BuildTaxiwayDiorama(root.transform, length: 34f, width: 14f, withHoldingLine: true);
                    break;
                case LabThumbnailKind.Taxiway15:
                    BuildTaxiwayDiorama(root.transform, length: 34f, width: 9f, withHoldingLine: false);
                    break;
                case LabThumbnailKind.Apron:
                    BuildApronDiorama(root.transform);
                    break;
                case LabThumbnailKind.ParkingStand:
                    BuildParkingStandDiorama(root.transform);
                    break;
            }

            return root;
        }

        private void BuildRunwayDiorama(Transform parent, float length, float width, float shoulder)
        {
            AddSlab(parent, "Base", new Vector3(0f, -0.35f, 0f), new Vector3(length + 6f, 0.5f, width + shoulder * 2f + 6f), _turfBaseMaterial);
            AddSlab(parent, "Shoulder", new Vector3(0f, 0.0f, 0f), new Vector3(length, 0.32f, width + shoulder * 2f), shoulderAsphaltMaterial);
            AddSlab(parent, "Runway", new Vector3(0f, 0.06f, 0f), new Vector3(length - 0.6f, 0.32f, width), runwayAsphaltMaterial);

            float topY = 0.25f;
            float halfW = width * 0.5f;
            float halfL = length * 0.5f;

            // Edge stripes
            AddStrip(parent, "EdgeN", new Vector3(0f, topY, halfW - 0.5f), new Vector3(length - 1.5f, 0.04f, 0.42f), markingWhiteMaterial);
            AddStrip(parent, "EdgeS", new Vector3(0f, topY, -halfW + 0.5f), new Vector3(length - 1.5f, 0.04f, 0.42f), markingWhiteMaterial);

            // Threshold piano keys
            int bars = width > 13f ? 6 : 4;
            for (int i = 0; i < bars; i++)
            {
                float z = Mathf.Lerp(-halfW + 1.8f, halfW - 1.8f, bars == 1 ? 0.5f : i / (float)(bars - 1));
                AddStrip(parent, $"KeyW_{i}", new Vector3(-halfL + 4.4f, topY, z), new Vector3(5.8f, 0.04f, 0.9f), markingWhiteMaterial);
                AddStrip(parent, $"KeyE_{i}", new Vector3(halfL - 4.4f, topY, z), new Vector3(5.8f, 0.04f, 0.9f), markingWhiteMaterial);
            }

            // Center dashes
            for (float x = -halfL + 11.5f; x <= halfL - 11.5f; x += 6.5f)
            {
                AddStrip(parent, "Dash", new Vector3(x, topY, 0f), new Vector3(4.0f, 0.04f, 0.55f), markingWhiteMaterial);
            }
        }

        private void BuildTaxiwayDiorama(Transform parent, float length, float width, bool withHoldingLine)
        {
            AddSlab(parent, "Base", new Vector3(0f, -0.35f, 0f), new Vector3(length + 6f, 0.5f, width + 8f), _turfBaseMaterial);
            AddSlab(parent, "Taxiway", new Vector3(0f, 0.04f, 0f), new Vector3(length, 0.32f, width), taxiwayAsphaltMaterial);

            float topY = 0.23f;
            float halfW = width * 0.5f;
            AddStrip(parent, "Center", new Vector3(0f, topY, 0f), new Vector3(length - 1f, 0.04f, 0.42f), markingYellowMaterial);
            AddStrip(parent, "EdgeN", new Vector3(0f, topY, halfW - 0.55f), new Vector3(length - 1f, 0.04f, 0.32f), markingYellowMaterial);
            AddStrip(parent, "EdgeS", new Vector3(0f, topY, -halfW + 0.55f), new Vector3(length - 1f, 0.04f, 0.32f), markingYellowMaterial);

            if (withHoldingLine)
            {
                AddStrip(parent, "HoldSolid1", new Vector3(6.0f, topY, 0f), new Vector3(0.32f, 0.04f, width - 1.6f), markingYellowMaterial);
                AddStrip(parent, "HoldSolid2", new Vector3(6.55f, topY, 0f), new Vector3(0.32f, 0.04f, width - 1.6f), markingYellowMaterial);
                for (float z = -halfW + 2.0f; z <= halfW - 2.0f; z += 2.2f)
                {
                    AddStrip(parent, "HoldDash", new Vector3(5.35f, topY, z), new Vector3(0.32f, 0.04f, 1.1f), markingYellowMaterial);
                }
            }
        }

        private void BuildApronDiorama(Transform parent)
        {
            AddSlab(parent, "Base", new Vector3(0f, -0.35f, 0f), new Vector3(40f, 0.5f, 32f), _turfBaseMaterial);
            AddSlab(parent, "Apron", new Vector3(0f, 0.04f, 0f), new Vector3(34f, 0.32f, 26f), apronConcreteMaterial);
            AddStrip(parent, "ServiceRoad", new Vector3(0f, 0.22f, 10.2f), new Vector3(33.2f, 0.04f, 4.2f), serviceDarkMaterial);

            float topY = 0.24f;
            AddStrip(parent, "Taxilane", new Vector3(0f, topY, -8.5f), new Vector3(29f, 0.04f, 0.38f), markingYellowMaterial);
            AddStrip(parent, "BorderW", new Vector3(-16.2f, topY, 0f), new Vector3(0.35f, 0.04f, 25.2f), markingYellowMaterial);
            AddStrip(parent, "BorderE", new Vector3(16.2f, topY, 0f), new Vector3(0.35f, 0.04f, 25.2f), markingYellowMaterial);
            AddStrip(parent, "BorderS", new Vector3(0f, topY, -12.3f), new Vector3(32.6f, 0.04f, 0.35f), markingYellowMaterial);

            for (float x = -13f; x <= 13f; x += 5.2f)
            {
                AddStrip(parent, "RoadDash", new Vector3(x, topY + 0.01f, 10.2f), new Vector3(2.4f, 0.04f, 0.22f), markingWhiteMaterial);
            }
        }

        private void BuildParkingStandDiorama(Transform parent)
        {
            AddSlab(parent, "ApronSlab", new Vector3(0f, -0.22f, 0f), new Vector3(31f, 0.44f, 36f), apronConcreteMaterial);

            if (parkingStandPrefab != null)
            {
                GameObject stand = Instantiate(parkingStandPrefab, parent);
                stand.transform.localPosition = new Vector3(0f, 0.02f, 0f);
                stand.transform.localRotation = Quaternion.identity;
            }
            else
            {
                AddStrip(parent, "FallbackLeadIn", new Vector3(0f, 0.06f, 0f), new Vector3(0.5f, 0.04f, 24f), markingYellowMaterial);
                AddStrip(parent, "FallbackStop", new Vector3(0f, 0.06f, 8.5f), new Vector3(5.0f, 0.04f, 0.6f), markingYellowMaterial);
            }
        }

        private void FrameCamera(Bounds bounds)
        {
            Quaternion rot = Quaternion.Euler(38f, 36f, 0f);
            _studioCamera.transform.rotation = rot;

            Vector3 center = bounds.center;
            Vector3 ext = bounds.extents;
            Vector3 right = _studioCamera.transform.right;
            Vector3 up = _studioCamera.transform.up;

            // Project AABB extents onto camera right/up axes for uniform framing margin with zero clipping
            float halfWidth = Mathf.Abs(right.x) * ext.x + Mathf.Abs(right.y) * ext.y + Mathf.Abs(right.z) * ext.z;
            float halfHeight = Mathf.Abs(up.x) * ext.x + Mathf.Abs(up.y) * ext.y + Mathf.Abs(up.z) * ext.z;

            float ortho = Mathf.Max(halfHeight, halfWidth / _studioCamera.aspect) * 1.14f;
            _studioCamera.orthographicSize = Mathf.Max(10f, ortho);
            _studioCamera.transform.position = center - (rot * Vector3.forward) * 90f;
        }

        private static Bounds ComputeBounds(GameObject root)
        {
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
            {
                return new Bounds(root.transform.position, Vector3.one * 10f);
            }

            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                b.Encapsulate(renderers[i].bounds);
            }
            return b;
        }

        private static void AddSlab(Transform parent, string name, Vector3 localPos, Vector3 size, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = size;
            Destroy(go.GetComponent<Collider>());
            go.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static void AddStrip(Transform parent, string name, Vector3 localPos, Vector3 size, Material mat)
        {
            AddSlab(parent, name, localPos, size, mat);
        }

        private static void SetLayerRecursively(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform child in go.transform)
            {
                SetLayerRecursively(child.gameObject, layer);
            }
        }

        private void OnDestroy()
        {
            foreach (var kv in _cache)
            {
                if (kv.Value != null)
                {
                    kv.Value.Release();
                    Destroy(kv.Value);
                }
            }
            _cache.Clear();

            if (_turfBaseMaterial != null)
            {
                Destroy(_turfBaseMaterial);
            }
        }
    }
}
