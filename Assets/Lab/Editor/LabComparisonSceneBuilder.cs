using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace AirportDominion.Lab.Editor
{
    /// <summary>
    /// Assembles the reproducible Etapa 3 v2 comparison scene (Assets/Lab/Scenes/LabComparison.unity):
    /// dramatic 4 x 4 km terrain (2049, 4 real 2K Poly Haven PBR layers), 20 x 20 km hillshaded horizon,
    /// dense GPU-instanced forest (15k-22k+ photogrammetric Poly Haven trees/shrubs),
    /// camera-relative 4K cascaded shadows, moderate SSAO, vivid ACES grading, and optional -captureViews hook.
    /// </summary>
    public static class LabComparisonSceneBuilder
    {
        private const string SceneFolder = "Assets/Lab/Scenes";
        private const string ScenePath = SceneFolder + "/LabComparison.unity";
        private const string SkyboxMatPath = "Assets/Lab/Generated/Materials/M_LabDaytimeSky.mat";
        private const string LabVolumeProfilePath = "Assets/Lab/Generated/LabDaytimeVolumeProfile.asset";
        private const string PcRpAssetPath = "Assets/Settings/PC_RPAsset.asset";
        private const string PcRendererAssetPath = "Assets/Settings/PC_Renderer.asset";

        [MenuItem("Airport Dominion/Rebuild Comparison Scene (Etapa 3 v2)")]
        public static void BuildComparisonScene()
        {
            Directory.CreateDirectory(SceneFolder);
            Directory.CreateDirectory("Assets/Lab/Generated/Materials");

            LabMaterialFactory.LabMaterialSet materials = LabMaterialFactory.EnsureAllMaterials();
            ConfigureUrpQualityForAerialRealism();
            ConfigureModerateSsao();
            VolumeProfile daytimeVolume = EnsureDaytimeVolumeProfile();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Root container with derived metrics + optional -captureViews automation
            var worldRoot = new GameObject("LabWorldRoot");
            var metrics = worldRoot.AddComponent<LabSceneMetrics>();
            worldRoot.AddComponent<LabScreenshotCapture>();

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

            // Oblique orthographic camera with dynamic rig distance (so 4K shadows cover the ground!)
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            camGo.transform.SetParent(worldRoot.transform, false);
            var camera = camGo.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.Skybox;
            camera.backgroundColor = new Color(0.68f, 0.78f, 0.88f, 1f);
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
                $"Stands: {metrics.ParkingStandCount} | Bookmarks: {orthoController.Bookmarks.Length}"
            );
        }

        private static Light ConfigureLightingAndAtmosphere(Transform parent, VolumeProfile volumeProfile)
        {
            var sunGo = new GameObject("DirectionalSun");
            sunGo.transform.SetParent(parent, false);
            // Crisp oblique daylight casting bold sculptural tree & mountain shadows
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

            // Natural blue sky fill + subtle earthy ground bounce for rich shadow contrast
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.50f, 0.66f, 0.88f, 1f);
            RenderSettings.ambientEquatorColor = new Color(0.60f, 0.66f, 0.64f, 1f);
            RenderSettings.ambientGroundColor = new Color(0.22f, 0.25f, 0.19f, 1f);

            // Clean natural atmospheric depth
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

            // Generous 2,400 m shadow distance + balanced 4-cascade splits paired with dynamic rigDistance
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
