using System.IO;
using AirportDominion.Lab.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;

namespace AirportDominion.Lab.Editor
{
    /// <summary>
    /// Assembles the reproducible Etapa 4 comparison scene (Assets/Lab/Scenes/LabComparison.unity):
    /// Etapa 3 v2 environment + real Poly Haven dense forest + UI Toolkit HUD (PanelSettings +
    /// LabHud.uxml + SVG icons), isolated 3D RenderTexture thumbnail studio (layer 31),
    /// terrain-conforming 5 m grid & ghost preview, and InputSystem EventSystem.
    /// </summary>
    public static class LabComparisonSceneBuilder
    {
        private const string SceneFolder = "Assets/Lab/Scenes";
        private const string ScenePath = SceneFolder + "/LabComparison.unity";
        private const string SkyboxMatPath = "Assets/Lab/Generated/Materials/M_LabDaytimeSky.mat";
        private const string LabVolumeProfilePath = "Assets/Lab/Generated/LabDaytimeVolumeProfile.asset";
        private const string PcRpAssetPath = "Assets/Settings/PC_RPAsset.asset";
        private const string PcRendererAssetPath = "Assets/Settings/PC_Renderer.asset";
        private const string HudUxmlPath = "Assets/Lab/UI/LabHud.uxml";
        private const string ParkingStandPrefabPath = "Assets/Lab/Prefabs/PF_ParkingStand_25x30.prefab";

        [MenuItem("Airport Dominion/Rebuild Comparison Scene (Etapa 4)")]
        public static void BuildComparisonScene()
        {
            Directory.CreateDirectory(SceneFolder);
            Directory.CreateDirectory("Assets/Lab/Generated/Materials");

            LabMaterialFactory.LabMaterialSet materials = LabMaterialFactory.EnsureAllMaterials();
            PanelSettings panelSettings = LabUiAssetBuilder.EnsureUiAssets();
            LabUiAssetBuilder.UiOverlayMaterials overlayMats = LabUiAssetBuilder.EnsureOverlayMaterials();
            ConfigureUrpQualityForAerialRealism();
            ConfigureModerateSsao();
            VolumeProfile daytimeVolume = EnsureDaytimeVolumeProfile();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Root container with derived metrics + optional -captureViews / -benchmark automation
            var worldRoot = new GameObject("LabWorldRoot");
            var metrics = worldRoot.AddComponent<LabSceneMetrics>();
            worldRoot.AddComponent<LabScreenshotCapture>();
            worldRoot.AddComponent<LabBenchmarkRunner>();

            // Lighting, procedural skybox, atmospheric horizon fog, and ACES post-processing volume
            var lightingRoot = new GameObject("LightingAndAtmosphere");
            lightingRoot.transform.SetParent(worldRoot.transform, false);
            Light sun = ConfigureLightingAndAtmosphere(lightingRoot.transform, daytimeVolume);

            // Terrain (4 x 4 km playable + 20 x 20 km peripheral horizon)
            var terrainRoot = new GameObject("Terrain");
            terrainRoot.transform.SetParent(worldRoot.transform, false);
            Terrain playableTerrain = LabTerrainBuilder.BuildPlayableAndPeripheralTerrain(terrainRoot.transform, materials);

            // Demonstration airport infrastructure (linked substitutable prefabs)
            var infraRoot = new GameObject("AirportInfrastructure");
            infraRoot.transform.SetParent(worldRoot.transform, false);
            LabInfrastructureBuilder.BuildAllInfrastructure(infraRoot.transform, materials, metrics);

            // Oblique orthographic camera with dynamic rig distance (excludes thumbnail studio layer 31)
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            camGo.transform.SetParent(worldRoot.transform, false);
            var camera = camGo.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.Skybox;
            camera.backgroundColor = new Color(0.68f, 0.78f, 0.88f, 1f);
            camera.cullingMask &= ~(1 << LabThumbnailRenderer.StudioLayer);
            camGo.AddComponent<AudioListener>();

            var urpCam = camGo.AddComponent<UniversalAdditionalCameraData>();
            urpCam.renderPostProcessing = true;
            urpCam.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            urpCam.antialiasingQuality = AntialiasingQuality.High;

            var orthoController = camGo.AddComponent<LabOrthographicCamera>();
            orthoController.ConfigureDefaults(LabCameraBookmark.CreateDefaultBookmarks(), initialIndex: 0);

            // Dense GPU-instanced Poly Haven forest
            LabVegetationInstancer vegetation = LabVegetationBuilder.BuildVegetation(
                worldRoot.transform,
                playableTerrain,
                orthoController
            );

            // EventSystem using the project's Input System package (activeInputHandler = 1)
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();

            // Isolated 3D thumbnail studio (layer 31, Y = -500 m)
            var thumbGo = new GameObject("LabThumbnailStudio");
            thumbGo.transform.SetParent(worldRoot.transform, false);
            var thumbRenderer = thumbGo.AddComponent<LabThumbnailRenderer>();
            var standPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ParkingStandPrefabPath);
            thumbRenderer.ConfigureAssets(
                materials.RunwayAsphaltMaterial,
                materials.ShoulderAsphaltMaterial,
                materials.TaxiwayAsphaltMaterial,
                materials.ApronConcreteMaterial,
                materials.MarkingWhiteMaterial,
                materials.MarkingYellowMaterial,
                materials.MarkingRedMaterial,
                materials.ServiceDarkMaterial,
                standPrefab
            );

            // Local 5 m terrain-conforming grid + ghost preview
            var previewGo = new GameObject("LabBuildPreview");
            previewGo.transform.SetParent(worldRoot.transform, false);
            var previewController = previewGo.AddComponent<LabBuildPreviewController>();
            previewController.Configure(
                playableTerrain,
                orthoController,
                overlayMats.PreviewValid,
                overlayMats.PreviewInvalid,
                overlayMats.PreviewOutlineValid,
                overlayMats.PreviewOutlineInvalid,
                overlayMats.GridMinor,
                overlayMats.GridMajor
            );

            // UI Toolkit HUD (UIDocument configured via both direct API and SerializedObject)
            var hudGo = new GameObject("LabHud");
            var uiDoc = hudGo.AddComponent<UIDocument>();
            var hudUxml = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(HudUxmlPath);
            var reloadedPanelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/Lab/UI/LabPanelSettings.asset");
            if (reloadedPanelSettings == null) reloadedPanelSettings = panelSettings;

            uiDoc.panelSettings = reloadedPanelSettings;
            uiDoc.visualTreeAsset = hudUxml;

            var docSo = new SerializedObject(uiDoc);
            docSo.Update();
            SerializedProperty psProp = docSo.FindProperty("m_PanelSettings");
            if (psProp != null) psProp.objectReferenceValue = reloadedPanelSettings;
            SerializedProperty srcProp = docSo.FindProperty("sourceAsset");
            if (srcProp != null) srcProp.objectReferenceValue = hudUxml;
            docSo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(uiDoc);

            Debug.Log($"[LabComparisonSceneBuilder] UIDocument wired: panelSettings={(uiDoc.panelSettings != null ? uiDoc.panelSettings.name : "NULL")}, uxml={(uiDoc.visualTreeAsset != null ? uiDoc.visualTreeAsset.name : "NULL")}");

            var hudController = hudGo.AddComponent<LabHudController>();
            hudController.Configure(orthoController, metrics, previewController, thumbRenderer);

            RenderSettings.sun = sun;
            EditorSceneManager.SaveScene(scene, ScenePath);

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            LabVegetationData vd = vegetation != null ? vegetation.VegetationData : null;
            Debug.Log(
                $"[LabComparisonSceneBuilder] Scene saved: {ScenePath} | " +
                $"Terrain: {playableTerrain.terrainData.size.x:F0}x{playableTerrain.terrainData.size.z:F0} m " +
                $"(maxH={playableTerrain.terrainData.size.y:F0}, heightmap {playableTerrain.terrainData.heightmapResolution}, layers={playableTerrain.terrainData.terrainLayers.Length}, drawInstanced={playableTerrain.drawInstanced}) | " +
                $"Vegetation: trees={vd?.totalTrees ?? 0}, shrubs={vd?.totalShrubs ?? 0}, sectors={vd?.sectors?.Length ?? 0} | " +
                $"Runway: {metrics.RunwayAreaSqM:N0} m2 | Taxiway: {metrics.TaxiwayAreaSqM:N0} m2 | " +
                $"Apron: {metrics.ApronAreaSqM:N0} m2 | Total Paved: {metrics.TotalPavedAreaSqM:N0} m2 | " +
                $"Stands: {metrics.ParkingStandCount} | Bookmarks: {orthoController.Bookmarks.Length} | HUD: {(hudUxml != null ? "OK" : "MISSING")}"
            );
        }

        private static Light ConfigureLightingAndAtmosphere(Transform parent, VolumeProfile volumeProfile)
        {
            var sunGo = new GameObject("DirectionalSun");
            sunGo.transform.SetParent(parent, false);
            sunGo.transform.rotation = Quaternion.Euler(32f, 128f, 0f);

            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1.0f, 0.95f, 0.87f, 1f);
            sun.intensity = 3.1f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.88f;
            sun.shadowBias = 0.05f;
            sun.shadowNormalBias = 0.45f;

            Shader skyShader = Shader.Find("Skybox/Procedural");
            if (skyShader != null)
            {
                var skyMat = AssetDatabase.LoadAssetAtPath<Material>(SkyboxMatPath);
                if (skyMat == null)
                {
                    skyMat = new Material(skyShader);
                    AssetDatabase.CreateAsset(skyMat, SkyboxMatPath);
                }

                skyMat.SetFloat("_SunDisk", 2f);
                skyMat.SetFloat("_SunSize", 0.025f);
                skyMat.SetFloat("_SunSizeConvergence", 6f);
                skyMat.SetFloat("_AtmosphereThickness", 0.95f);
                skyMat.SetColor("_SkyTint", new Color(0.42f, 0.62f, 0.86f, 1f));
                skyMat.SetColor("_GroundColor", new Color(0.38f, 0.43f, 0.36f, 1f));
                skyMat.SetFloat("_Exposure", 1.15f);
                EditorUtility.SetDirty(skyMat);
                RenderSettings.skybox = skyMat;
            }

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.50f, 0.66f, 0.88f, 1f);
            RenderSettings.ambientEquatorColor = new Color(0.60f, 0.66f, 0.64f, 1f);
            RenderSettings.ambientGroundColor = new Color(0.22f, 0.25f, 0.19f, 1f);

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.68f, 0.78f, 0.88f, 1f);
            RenderSettings.fogStartDistance = 2000f;
            RenderSettings.fogEndDistance = 10500f;

            if (volumeProfile != null)
            {
                var volGo = new GameObject("GlobalVolume");
                volGo.transform.SetParent(parent, false);
                var volume = volGo.AddComponent<Volume>();
                volume.isGlobal = true;
                volume.priority = 1f;
                volume.sharedProfile = volumeProfile;
            }

            return sun;
        }

        private static VolumeProfile EnsureDaytimeVolumeProfile()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(LabVolumeProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, LabVolumeProfilePath);
            }

            var tonemapping = GetOrAddVolumeComponent<Tonemapping>(profile);
            tonemapping.mode.Override(TonemappingMode.ACES);

            var colorAdjust = GetOrAddVolumeComponent<ColorAdjustments>(profile);
            colorAdjust.postExposure.Override(0.12f);
            colorAdjust.contrast.Override(12f);
            colorAdjust.saturation.Override(6f);
            colorAdjust.colorFilter.Override(Color.white);

            var bloom = GetOrAddVolumeComponent<Bloom>(profile);
            bloom.threshold.Override(1.25f);
            bloom.intensity.Override(0.06f);
            bloom.scatter.Override(0.55f);

            var vignette = GetOrAddVolumeComponent<Vignette>(profile);
            vignette.intensity.Override(0.08f);
            vignette.smoothness.Override(0.45f);

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        private static T GetOrAddVolumeComponent<T>(VolumeProfile profile) where T : VolumeComponent
        {
            if (profile.TryGet(out T existing))
            {
                existing.active = true;
                EditorUtility.SetDirty(existing);
                return existing;
            }

            var component = ScriptableObject.CreateInstance<T>();
            component.name = typeof(T).Name;
            component.hideFlags = HideFlags.HideInHierarchy;
            component.active = true;
            AssetDatabase.AddObjectToAsset(component, profile);
            profile.components.Add(component);
            EditorUtility.SetDirty(component);
            return component;
        }

        private static void ConfigureUrpQualityForAerialRealism()
        {
            var rpAsset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PcRpAssetPath);
            if (rpAsset == null) return;

            rpAsset.shadowDistance = 2400f;
            rpAsset.shadowCascadeCount = 4;
            rpAsset.cascade4Split = new Vector3(0.14f, 0.34f, 0.62f);
            rpAsset.msaaSampleCount = 4;

            var so = new SerializedObject(rpAsset);
            SerializedProperty shadowRes = so.FindProperty("m_MainLightShadowmapResolution");
            if (shadowRes != null)
            {
                shadowRes.intValue = 4096;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(rpAsset);
        }

        private static void ConfigureModerateSsao()
        {
            Object[] allAssets = AssetDatabase.LoadAllAssetsAtPath(PcRendererAssetPath);
            foreach (Object asset in allAssets)
            {
                if (asset == null || asset.GetType().Name != "ScreenSpaceAmbientOcclusion") continue;

                var so = new SerializedObject(asset);
                SerializedProperty settings = so.FindProperty("m_Settings");
                if (settings == null) continue;

                SetFloatIfPresent(settings, "Intensity", 0.45f);
                SetFloatIfPresent(settings, "Radius", 0.85f);
                SetFloatIfPresent(settings, "DirectLightingStrength", 0.28f);
                SetFloatIfPresent(settings, "Falloff", 380f);

                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(asset);
            }
        }

        private static void SetFloatIfPresent(SerializedProperty parent, string relativeName, float value)
        {
            SerializedProperty prop = parent.FindPropertyRelative(relativeName);
            if (prop != null && prop.propertyType == SerializedPropertyType.Float)
            {
                prop.floatValue = value;
            }
        }
    }
}
