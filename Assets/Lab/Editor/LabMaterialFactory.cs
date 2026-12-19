using System.IO;
using UnityEditor;
using UnityEngine;

namespace AirportDominion.Lab.Editor
{
    /// <summary>
    /// Creates and maintains URP Lit materials and URP TerrainLayers backed by the PBR textures
    /// in Assets/Resources/LabTerrain without mutating original image pixels.
    /// </summary>
    public static class LabMaterialFactory
    {
        private const string SourceTexRoot = "Assets/Resources/LabTerrain";
        private const string GeneratedRoot = "Assets/Lab/Generated";
        private const string MaterialsRoot = GeneratedRoot + "/Materials";
        private const string TerrainLayersRoot = GeneratedRoot + "/TerrainLayers";

        public sealed class LabMaterialSet
        {
            public TerrainLayer MeadowFineLayer;
            public TerrainLayer MeadowMacroLayer;
            public TerrainLayer SoilLayer;
            public Material PeripheralTerrainMaterial;
            public Material RunwayAsphaltMaterial;
            public Material ShoulderAsphaltMaterial;
            public Material TaxiwayAsphaltMaterial;
            public Material ApronConcreteMaterial;
            public Material MarkingWhiteMaterial;
            public Material MarkingYellowMaterial;
            public Material MarkingRedMaterial;
            public Material ServiceDarkMaterial;
        }

        public static LabMaterialSet EnsureAllMaterials()
        {
            EnsureFolder(MaterialsRoot);
            EnsureFolder(TerrainLayersRoot);

            ConfigureSourceTextureImporters();

            Texture2D meadowDiff = LoadTex("meadow_diff.jpg");
            Texture2D meadowNorm = LoadTex("meadow_nor_gl.jpg");
            Texture2D soilDiff = LoadTex("soil_diff.jpg");
            Texture2D soilNorm = LoadTex("soil_nor_gl.jpg");
            Texture2D asphaltDiff = LoadTex("asphalt_diff.jpg");
            Texture2D asphaltNorm = LoadTex("asphalt_nor_gl.jpg");
            Texture2D concreteDiff = LoadTex("concrete_diff.jpg");
            Texture2D concreteNorm = LoadTex("concrete_nor_gl.jpg");

            var set = new LabMaterialSet
            {
                MeadowFineLayer = CreateOrUpdateTerrainLayer(
                    TerrainLayersRoot + "/TL_MeadowFine.terrainlayer",
                    meadowDiff,
                    meadowNorm,
                    new Vector2(22f, 22f),
                    new Color(0.78f, 0.84f, 0.72f, 1f),
                    0.12f,
                    0.65f
                ),
                MeadowMacroLayer = CreateOrUpdateTerrainLayer(
                    TerrainLayersRoot + "/TL_MeadowMacro.terrainlayer",
                    meadowDiff,
                    meadowNorm,
                    new Vector2(68f, 68f),
                    new Color(0.68f, 0.74f, 0.58f, 1f),
                    0.08f,
                    0.45f
                ),
                SoilLayer = CreateOrUpdateTerrainLayer(
                    TerrainLayersRoot + "/TL_Soil.terrainlayer",
                    soilDiff,
                    soilNorm,
                    new Vector2(28f, 28f),
                    new Color(0.84f, 0.79f, 0.72f, 1f),
                    0.10f,
                    0.75f
                ),
                PeripheralTerrainMaterial = CreateOrUpdateUrpLitMaterial(
                    MaterialsRoot + "/M_PeripheralTerrain.mat",
                    meadowDiff,
                    meadowNorm,
                    new Color(0.72f, 0.79f, 0.66f, 1f),
                    0.10f,
                    0.45f,
                    new Vector2(180f, 180f)
                ),
                RunwayAsphaltMaterial = CreateOrUpdateUrpLitMaterial(
                    MaterialsRoot + "/M_RunwayAsphalt.mat",
                    asphaltDiff,
                    asphaltNorm,
                    new Color(0.32f, 0.33f, 0.35f, 1f),
                    0.22f,
                    0.65f,
                    new Vector2(1f, 1f)
                ),
                ShoulderAsphaltMaterial = CreateOrUpdateUrpLitMaterial(
                    MaterialsRoot + "/M_ShoulderAsphalt.mat",
                    asphaltDiff,
                    asphaltNorm,
                    new Color(0.42f, 0.43f, 0.44f, 1f),
                    0.16f,
                    0.55f,
                    new Vector2(1f, 1f)
                ),
                TaxiwayAsphaltMaterial = CreateOrUpdateUrpLitMaterial(
                    MaterialsRoot + "/M_TaxiwayAsphalt.mat",
                    asphaltDiff,
                    asphaltNorm,
                    new Color(0.47f, 0.47f, 0.46f, 1f),
                    0.18f,
                    0.55f,
                    new Vector2(1f, 1f)
                ),
                ApronConcreteMaterial = CreateOrUpdateUrpLitMaterial(
                    MaterialsRoot + "/M_ApronConcrete.mat",
                    concreteDiff,
                    concreteNorm,
                    new Color(0.76f, 0.76f, 0.73f, 1f),
                    0.16f,
                    0.50f,
                    new Vector2(1f, 1f)
                ),
                MarkingWhiteMaterial = CreateOrUpdateFlatMarkingMaterial(
                    MaterialsRoot + "/M_MarkingWhite.mat",
                    new Color(0.87f, 0.87f, 0.84f, 1f),
                    0.15f
                ),
                MarkingYellowMaterial = CreateOrUpdateFlatMarkingMaterial(
                    MaterialsRoot + "/M_MarkingYellow.mat",
                    new Color(0.86f, 0.68f, 0.16f, 1f),
                    0.18f
                ),
                MarkingRedMaterial = CreateOrUpdateFlatMarkingMaterial(
                    MaterialsRoot + "/M_MarkingRed.mat",
                    new Color(0.72f, 0.22f, 0.20f, 1f),
                    0.16f
                ),
                ServiceDarkMaterial = CreateOrUpdateFlatMarkingMaterial(
                    MaterialsRoot + "/M_ServiceDark.mat",
                    new Color(0.24f, 0.26f, 0.28f, 1f),
                    0.20f
                )
            };

            AssetDatabase.SaveAssets();
            return set;
        }

        private static void ConfigureSourceTextureImporters()
        {
            string[] bases = { "asphalt", "concrete", "meadow", "soil" };
            foreach (string name in bases)
            {
                ConfigureImporter($"{SourceTexRoot}/{name}_diff.jpg", false, true);
                ConfigureImporter($"{SourceTexRoot}/{name}_nor_gl.jpg", true, false);
                ConfigureImporter($"{SourceTexRoot}/{name}_rough.jpg", false, false);
            }
        }

        private static void ConfigureImporter(string assetPath, bool isNormalMap, bool isSrgb)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                return;
            }

            bool dirty = false;
            TextureImporterType desiredType = isNormalMap ? TextureImporterType.NormalMap : TextureImporterType.Default;
            if (importer.textureType != desiredType)
            {
                importer.textureType = desiredType;
                dirty = true;
            }

            if (importer.sRGBTexture != isSrgb)
            {
                importer.sRGBTexture = isSrgb;
                dirty = true;
            }

            if (importer.filterMode != FilterMode.Trilinear)
            {
                importer.filterMode = FilterMode.Trilinear;
                dirty = true;
            }

            if (importer.anisoLevel != 8)
            {
                importer.anisoLevel = 8;
                dirty = true;
            }

            if (importer.wrapMode != TextureWrapMode.Repeat)
            {
                importer.wrapMode = TextureWrapMode.Repeat;
                dirty = true;
            }

            if (dirty)
            {
                importer.SaveAndReimport();
            }
        }

        private static Texture2D LoadTex(string filename)
        {
            return AssetDatabase.LoadAssetAtPath<Texture2D>($"{SourceTexRoot}/{filename}");
        }

        private static TerrainLayer CreateOrUpdateTerrainLayer(
            string assetPath,
            Texture2D diffuse,
            Texture2D normalMap,
            Vector2 tileSize,
            Color tint,
            float smoothness,
            float normalScale)
        {
            var layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(assetPath);
            if (layer == null)
            {
                layer = new TerrainLayer();
                AssetDatabase.CreateAsset(layer, assetPath);
            }

            layer.diffuseTexture = diffuse;
            layer.normalMapTexture = normalMap;
            layer.tileSize = tileSize;
            layer.tileOffset = Vector2.zero;
            layer.specular = tint;
            layer.metallic = 0f;
            layer.smoothness = smoothness;
            layer.normalScale = normalScale;
            EditorUtility.SetDirty(layer);
            return layer;
        }

        private static Material CreateOrUpdateUrpLitMaterial(
            string assetPath,
            Texture2D baseMap,
            Texture2D normalMap,
            Color baseColor,
            float smoothness,
            float bumpScale,
            Vector2 tiling)
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (mat == null)
            {
                mat = new Material(urpLit);
                AssetDatabase.CreateAsset(mat, assetPath);
            }
            else if (urpLit != null && mat.shader != urpLit)
            {
                mat.shader = urpLit;
            }

            mat.SetTexture("_BaseMap", baseMap);
            mat.SetColor("_BaseColor", baseColor);
            mat.SetTextureScale("_BaseMap", tiling);
            mat.SetFloat("_Metallic", 0f);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_EnvironmentReflections", 0.35f);

            if (normalMap != null)
            {
                mat.SetTexture("_BumpMap", normalMap);
                mat.SetTextureScale("_BumpMap", tiling);
                mat.SetFloat("_BumpScale", bumpScale);
                mat.EnableKeyword("_NORMALMAP");
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateOrUpdateFlatMarkingMaterial(
            string assetPath,
            Color baseColor,
            float smoothness)
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (mat == null)
            {
                mat = new Material(urpLit);
                AssetDatabase.CreateAsset(mat, assetPath);
            }
            else if (urpLit != null && mat.shader != urpLit)
            {
                mat.shader = urpLit;
            }

            mat.SetColor("_BaseColor", baseColor);
            mat.SetFloat("_Metallic", 0f);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_EnvironmentReflections", 0.15f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void EnsureFolder(string assetFolderPath)
        {
            if (!Directory.Exists(assetFolderPath))
            {
                Directory.CreateDirectory(assetFolderPath);
                AssetDatabase.Refresh();
            }
        }
    }
}
