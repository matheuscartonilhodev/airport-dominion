using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace AirportDominion.Lab.Editor
{
    /// <summary>
    /// Assembles the reproducible Etapa 2 comparison scene (Assets/Lab/Scenes/LabComparison.unity):
    /// 4 x 4 km terrain (2049), 20 x 20 km peripheral horizon, daytime sun & fog,
    /// oblique orthographic camera with 3 fixed evaluation bookmarks, and substitutable
    /// runway / taxiway / apron / 3 parking stands prefabs.
    /// </summary>
    public static class LabComparisonSceneBuilder
    {
        private const string SceneFolder = "Assets/Lab/Scenes";
        private const string ScenePath = SceneFolder + "/LabComparison.unity";
        private const string SkyboxMatPath = "Assets/Lab/Generated/Materials/M_LabDaytimeSky.mat";
        private const string DefaultVolumeProfilePath = "Assets/Settings/DefaultVolumeProfile.asset";
        private const string PcRpAssetPath = "Assets/Settings/PC_RPAsset.asset";

        [MenuItem("Airport Dominion/Rebuild Comparison Scene (Etapa 2)")]
        public static void BuildComparisonScene()
        {
            Directory.CreateDirectory(SceneFolder);
            Directory.CreateDirectory("Assets/Lab/Generated/Materials");

            LabMaterialFactory.LabMaterialSet materials = LabMaterialFactory.EnsureAllMaterials();
            ConfigureUrpShadowDistanceForAerialView();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Root container with derived metrics
            var worldRoot = new GameObject("LabWorldRoot");
            var metrics = worldRoot.AddComponent<LabSceneMetrics>();

            // Lighting, procedural skybox, atmospheric horizon fog, and post-processing volume
            var lightingRoot = new GameObject("LightingAndAtmosphere");
            lightingRoot.transform.SetParent(worldRoot.transform, false);
            Light sun = ConfigureLightingAndAtmosphere(lightingRoot.transform);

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
            camera.backgroundColor = new Color(0.76f, 0.83f, 0.90f, 1f);
            camGo.AddComponent<AudioListener>();

            var urpCam = camGo.AddComponent<UniversalAdditionalCameraData>();
            urpCam.renderPostProcessing = true;
            urpCam.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            urpCam.antialiasingQuality = AntialiasingQuality.High;

            var orthoController = camGo.AddComponent<LabOrthographicCamera>();
            orthoController.ConfigureDefaults(LabCameraBookmark.CreateDefaultBookmarks(), initialIndex: 0);

            // Bind sun reference & save scene
            RenderSettings.sun = sun;
            EditorSceneManager.SaveScene(scene, ScenePath);

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log(
                $"[LabComparisonSceneBuilder] Scene saved: {ScenePath} | " +
                $"Terrain: {playableTerrain.terrainData.size.x:F0}x{playableTerrain.terrainData.size.z:F0} m " +
                $"(heightmap {playableTerrain.terrainData.heightmapResolution}, drawInstanced={playableTerrain.drawInstanced}) | " +
                $"Runway: {metrics.RunwayAreaSqM:N0} m2 | Taxiway: {metrics.TaxiwayAreaSqM:N0} m2 | " +
                $"Apron: {metrics.ApronAreaSqM:N0} m2 | Total Paved: {metrics.TotalPavedAreaSqM:N0} m2 | " +
                $"Stands: {metrics.ParkingStandCount} | Bookmarks: {orthoController.Bookmarks.Length}"
            );
        }

        private static Light ConfigureLightingAndAtmosphere(Transform parent)
        {
            var sunGo = new GameObject("DirectionalSun");
            sunGo.transform.SetParent(parent, false);
            sunGo.transform.rotation = Quaternion.Euler(48f, 138f, 0f);

            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1.0f, 0.965f, 0.90f, 1f);
            sun.intensity = 2.6f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.82f;
            sun.shadowBias = 0.08f;
            sun.shadowNormalBias = 0.4f;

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
                skyMat.SetFloat("_SunSize", 0.03f);
                skyMat.SetFloat("_SunSizeConvergence", 6f);
                skyMat.SetFloat("_AtmosphereThickness", 0.95f);
                skyMat.SetColor("_SkyTint", new Color(0.46f, 0.62f, 0.80f, 1f));
                skyMat.SetColor("_GroundColor", new Color(0.46f, 0.50f, 0.44f, 1f));
                skyMat.SetFloat("_Exposure", 1.15f);
                EditorUtility.SetDirty(skyMat);
                RenderSettings.skybox = skyMat;
            }

            // Natural daylight trilight ambient
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.55f, 0.68f, 0.84f, 1f);
            RenderSettings.ambientEquatorColor = new Color(0.68f, 0.72f, 0.72f, 1f);
            RenderSettings.ambientGroundColor = new Color(0.32f, 0.34f, 0.28f, 1f);

            // Subtle atmospheric horizon fog (leaves 4 x 4 km crisp, softens distant 20 x 20 km horizon)
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.75f, 0.82f, 0.89f, 1f);
            RenderSettings.fogStartDistance = 2400f;
            RenderSettings.fogEndDistance = 11500f;

            // Global post-processing volume using template profile
            var volProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(DefaultVolumeProfilePath);
            if (volProfile != null)
            {
                var volGo = new GameObject("GlobalVolume");
                volGo.transform.SetParent(parent, false);
                var volume = volGo.AddComponent<Volume>();
                volume.isGlobal = true;
                volume.sharedProfile = volProfile;
            }

            return sun;
        }

        private static void ConfigureUrpShadowDistanceForAerialView()
        {
            var rpAsset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PcRpAssetPath);
            if (rpAsset == null)
            {
                return;
            }

            // Template default is 50 m (too short for aerial orthographic camera); lift to 1,400 m
            if (rpAsset.shadowDistance < 500f)
            {
                rpAsset.shadowDistance = 1400f;
                rpAsset.shadowCascadeCount = 4;
                EditorUtility.SetDirty(rpAsset);
            }
        }
    }
}
