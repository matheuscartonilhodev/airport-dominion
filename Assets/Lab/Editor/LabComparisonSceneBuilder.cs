using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace AirportDominion.Lab.Editor
{
    /// <summary>
    /// Assembles the reproducible Etapa 3 comparison scene (Assets/Lab/Scenes/LabComparison.unity):
    /// 4 x 4 km terrain (2049, 4 PBR layers with MaskMaps), 20 x 20 km macro horizon,
    /// GPU-instanced irregular 3D woodlands/shrubs/grass with LODs, calibrated daylight sun,
    /// 4K cascaded shadows, moderate SSAO, dedicated ACES VolumeProfile, and 4 substitutable
    /// infrastructure prefabs.
    /// </summary>
    public static class LabComparisonSceneBuilder
    {
        private const string SceneFolder = "Assets/Lab/Scenes";
        private const string ScenePath = SceneFolder + "/LabComparison.unity";
        private const string SkyboxMatPath = "Assets/Lab/Generated/Materials/M_LabDaytimeSky.mat";
        private const string LabVolumeProfilePath = "Assets/Lab/Generated/LabDaytimeVolumeProfile.asset";
        private const string PcRpAssetPath = "Assets/Settings/PC_RPAsset.asset";
        private const string PcRendererAssetPath = "Assets/Settings/PC_Renderer.asset";

        [MenuItem("Airport Dominion/Rebuild Comparison Scene (Etapa 3)")]
        public static void BuildComparisonScene()
        {
            Directory.CreateDirectory(SceneFolder);
            Directory.CreateDirectory("Assets/Lab/Generated/Materials");

            LabMaterialFactory.LabMaterialSet materials = LabMaterialFactory.EnsureAllMaterials();
            ConfigureUrpQualityForAerialRealism();
            ConfigureModerateSsao();
            VolumeProfile daytimeVolume = EnsureDaytimeVolumeProfile();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Root container with derived metrics
            var worldRoot = new GameObject("LabWorldRoot");
            var metrics = worldRoot.AddComponent<LabSceneMetrics>();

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

            // Oblique orthographic camera with 3 fixed viewpoints (Keys 1, 2, 3)
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            camGo.transform.SetParent(worldRoot.transform, false);
            var camera = camGo.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.Skybox;
            camera.backgroundColor = new Color(0.75f, 0.82f, 0.89f, 1f);
            camGo.AddComponent<AudioListener>();

            var urpCam = camGo.AddComponent<UniversalAdditionalCameraData>();
            urpCam.renderPostProcessing = true;
            urpCam.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            urpCam.antialiasingQuality = AntialiasingQuality.High;

            var orthoController = camGo.AddComponent<LabOrthographicCamera>();
            orthoController.ConfigureDefaults(LabCameraBookmark.CreateDefaultBookmarks(), initialIndex: 0);

            // GPU-instanced irregular 3D woodlands, edge shrubs, and meadow ground cover
            LabVegetationInstancer vegetation = LabVegetationBuilder.BuildVegetation(
                worldRoot.transform,
                playableTerrain,
                orthoController
            );

            // Bind sun reference & save scene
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
                $"(heightmap {playableTerrain.terrainData.heightmapResolution}, layers={playableTerrain.terrainData.terrainLayers.Length}, drawInstanced={playableTerrain.drawInstanced}) | " +
                $"Vegetation: trees={vd?.totalTrees ?? 0}, shrubs={vd?.totalShrubs ?? 0}, grassTufts={vd?.totalGroundCover ?? 0}, sectors={vd?.sectors?.Length ?? 0} | " +
                $"Runway: {metrics.RunwayAreaSqM:N0} m2 | Taxiway: {metrics.TaxiwayAreaSqM:N0} m2 | " +
                $"Apron: {metrics.ApronAreaSqM:N0} m2 | Total Paved: {metrics.TotalPavedAreaSqM:N0} m2 | " +
                $"Stands: {metrics.ParkingStandCount} | Bookmarks: {orthoController.Bookmarks.Length}"
            );
        }

        private static Light ConfigureLightingAndAtmosphere(Transform parent, VolumeProfile volumeProfile)
        {
            var sunGo = new GameObject("DirectionalSun");
            sunGo.transform.SetParent(parent, false);
            // Oblique late-morning / afternoon sun casts sculptural woodland shadows across clearings
            sunGo.transform.rotation = Quaternion.Euler(36f, 132f, 0f);

            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1.0f, 0.955f, 0.88f, 1f);
            sun.intensity = 2.75f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.85f;
            sun.shadowBias = 0.06f;
            sun.shadowNormalBias = 0.45f;

            // Procedural daytime skybox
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
                skyMat.SetFloat("_SunSize", 0.028f);
                skyMat.SetFloat("_SunSizeConvergence", 6f);
                skyMat.SetFloat("_AtmosphereThickness", 0.98f);
                skyMat.SetColor("_SkyTint", new Color(0.45f, 0.62f, 0.82f, 1f));
                skyMat.SetColor("_GroundColor", new Color(0.42f, 0.46f, 0.40f, 1f));
                skyMat.SetFloat("_Exposure", 1.12f);
                EditorUtility.SetDirty(skyMat);
                RenderSettings.skybox = skyMat;
            }

            // Natural daylight trilight ambient (cool sky fill, warm earthy bounce)
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.54f, 0.68f, 0.85f, 1f);
            RenderSettings.ambientEquatorColor = new Color(0.66f, 0.70f, 0.68f, 1f);
            RenderSettings.ambientGroundColor = new Color(0.28f, 0.30f, 0.24f, 1f);

            // Subtle atmospheric horizon fog (crisp 4 x 4 km core, soft natural 20 x 20 km skyline)
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.74f, 0.81f, 0.89f, 1f);
            RenderSettings.fogStartDistance = 2600f;
            RenderSettings.fogEndDistance = 12000f;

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
            colorAdjust.postExposure.Override(0.05f);
            colorAdjust.contrast.Override(7f);
            colorAdjust.saturation.Override(-4f);
            colorAdjust.colorFilter.Override(Color.white);

            var bloom = GetOrAddVolumeComponent<Bloom>(profile);
            bloom.threshold.Override(1.30f);
            bloom.intensity.Override(0.07f);
            bloom.scatter.Override(0.55f);

            var vignette = GetOrAddVolumeComponent<Vignette>(profile);
            vignette.intensity.Override(0.10f);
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
            if (rpAsset == null)
            {
                return;
            }

            // Aerial orthographic shadow distance & cascades + 4x MSAA (keeps Direct3D 11 & rendering mode intact)
            rpAsset.shadowDistance = 1800f;
            rpAsset.shadowCascadeCount = 4;
            rpAsset.cascade4Split = new Vector3(0.08f, 0.22f, 0.48f);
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
                if (asset == null || asset.GetType().Name != "ScreenSpaceAmbientOcclusion")
                {
                    continue;
                }

                var so = new SerializedObject(asset);
                SerializedProperty settings = so.FindProperty("m_Settings");
                if (settings == null)
                {
                    continue;
                }

                SetFloatIfPresent(settings, "Intensity", 0.38f);
                SetFloatIfPresent(settings, "Radius", 0.65f);
                SetFloatIfPresent(settings, "DirectLightingStrength", 0.25f);
                SetFloatIfPresent(settings, "Falloff", 320f);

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
