using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UIElements;

namespace AirportDominion.Lab.Editor
{
    /// <summary>
    /// Prepares UI Toolkit assets (SVG Preserve Viewport, PanelSettings bound to LabTheme.tss)
    /// and transparent URP materials for the 5 m local grid and ghost preview overlays.
    /// </summary>
    public static class LabUiAssetBuilder
    {
        private const string IconsFolder = "Assets/Lab/UI/Icons";
        private const string ThemePath = "Assets/Lab/UI/LabTheme.tss";
        private const string PanelSettingsPath = "Assets/Lab/UI/LabPanelSettings.asset";
        private const string MaterialsRoot = "Assets/Lab/Generated/Materials";

        public sealed class UiOverlayMaterials
        {
            public Material PreviewValid;
            public Material PreviewInvalid;
            public Material PreviewOutlineValid;
            public Material PreviewOutlineInvalid;
            public Material GridMinor;
            public Material GridMajor;
        }

        public static PanelSettings EnsureUiAssets()
        {
            ConfigureSvgImporters();

            // Force reimport LabTheme.tss after LabHud.uss exists so imports always resolve
            if (File.Exists(ThemePath))
            {
                AssetDatabase.ImportAsset(ThemePath, ImportAssetOptions.ForceUpdate);
            }

            var theme = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(ThemePath);
            var settings = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelSettingsPath);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<PanelSettings>();
                AssetDatabase.CreateAsset(settings, PanelSettingsPath);
                AssetDatabase.SaveAssets();
                AssetDatabase.ImportAsset(PanelSettingsPath, ImportAssetOptions.ForceSynchronousImport);
                settings = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelSettingsPath);
            }

            settings.themeStyleSheet = theme;
            settings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            settings.referenceResolution = new Vector2Int(1920, 1080);
            settings.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            settings.match = 0.5f;
            settings.sortingOrder = 10;
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            return settings;
        }

        public static UiOverlayMaterials EnsureOverlayMaterials()
        {
            Directory.CreateDirectory(MaterialsRoot);

            return new UiOverlayMaterials
            {
                PreviewValid = CreateTransparentUnlit(
                    MaterialsRoot + "/M_PreviewValid.mat",
                    new Color(0.18f, 0.63f, 0.26f, 0.34f),
                    renderQueueOffset: 2
                ),
                PreviewInvalid = CreateTransparentUnlit(
                    MaterialsRoot + "/M_PreviewInvalid.mat",
                    new Color(0.82f, 0.23f, 0.23f, 0.38f),
                    renderQueueOffset: 2
                ),
                PreviewOutlineValid = CreateTransparentUnlit(
                    MaterialsRoot + "/M_PreviewOutlineValid.mat",
                    new Color(0.24f, 0.80f, 0.34f, 0.94f),
                    renderQueueOffset: 3
                ),
                PreviewOutlineInvalid = CreateTransparentUnlit(
                    MaterialsRoot + "/M_PreviewOutlineInvalid.mat",
                    new Color(0.92f, 0.29f, 0.29f, 0.96f),
                    renderQueueOffset: 3
                ),
                GridMinor = CreateTransparentUnlit(
                    MaterialsRoot + "/M_LabGridMinor.mat",
                    new Color(0.85f, 0.91f, 0.96f, 0.20f),
                    renderQueueOffset: 0
                ),
                GridMajor = CreateTransparentUnlit(
                    MaterialsRoot + "/M_LabGridMajor.mat",
                    new Color(0.88f, 0.94f, 1.00f, 0.42f),
                    renderQueueOffset: 1
                )
            };
        }

        private static void ConfigureSvgImporters()
        {
            if (!Directory.Exists(IconsFolder)) return;

            string[] files = Directory.GetFiles(IconsFolder, "*.svg");
            foreach (string diskPath in files)
            {
                string assetPath = diskPath.Replace("\\", "/");
                AssetImporter importer = AssetImporter.GetAtPath(assetPath);
                if (importer == null) continue;

                var so = new SerializedObject(importer);
                SerializedProperty vpProp = so.FindProperty("m_ViewportOptions");
                if (vpProp != null && vpProp.intValue != 1)
                {
                    vpProp.intValue = 1; // Preserve Viewport for consistent 24x24 icon framing
                    so.ApplyModifiedPropertiesWithoutUndo();
                    importer.SaveAndReimport();
                }
            }
        }

        private static Material CreateTransparentUnlit(string assetPath, Color color, int renderQueueOffset)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, assetPath);
            }
            mat.shader = shader;
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetFloat("_ZWrite", 0f);
            mat.SetFloat("_Cull", 0f);
            mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.renderQueue = (int)RenderQueue.Transparent + renderQueueOffset;
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
