using System.IO;
using UnityEditor;
using UnityEngine;

namespace AirportDominion.Lab.Editor
{
    /// <summary>
    /// Creates and maintains URP Lit materials, URP TerrainLayers, baked PBR MaskMaps (from _rough
    /// without mutating source textures), peripheral macro horizon texture, and runway rubber overlays.
    /// </summary>
    public static class LabMaterialFactory
    {
        private const string SourceTexRoot = "Assets/Resources/LabTerrain";
        private const string GeneratedRoot = "Assets/Lab/Generated";
        private const string MaterialsRoot = GeneratedRoot + "/Materials";
        private const string TerrainLayersRoot = GeneratedRoot + "/TerrainLayers";
        private const string TexturesRoot = GeneratedRoot + "/Textures";

        public sealed class LabMaterialSet
        {
            public TerrainLayer MeadowLushLayer;
            public TerrainLayer MeadowDryLayer;
            public TerrainLayer SoilEarthLayer;
            public TerrainLayer ForestFloorLayer;

            public Material PeripheralTerrainMaterial;
            public Material RunwayAsphaltMaterial;
            public Material RunwayRubberMaterial;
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
            EnsureFolder(TexturesRoot);

            ConfigureSourceTextureImporters();

            // Bake genuine URP 4-channel MaskMaps (R=Metallic 0, G=AO, B=0, A=1-Roughness)
            Texture2D meadowMask = EnsureMaskMapFromRoughness("meadow", minSmooth: 0.04f, maxSmooth: 0.24f);
            Texture2D soilMask = EnsureMaskMapFromRoughness("soil", minSmooth: 0.03f, maxSmooth: 0.20f);
            Texture2D asphaltMask = EnsureMaskMapFromRoughness("asphalt", minSmooth: 0.12f, maxSmooth: 0.42f);
            Texture2D concreteMask = EnsureMaskMapFromRoughness("concrete", minSmooth: 0.08f, maxSmooth: 0.34f);

            // Bake macro horizon map for 20 x 20 km peripheral hills & runway tire-rubber touchdown map
            Texture2D peripheralMacro = EnsurePeripheralMacroMap();
            Texture2D rubberMaskTex = EnsureRunwayRubberTexture();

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
                MeadowLushLayer = CreateOrUpdateTerrainLayer(
                    TerrainLayersRoot + "/TL_MeadowLush.terrainlayer",
                    meadowDiff,
                    meadowNorm,
                    meadowMask,
                    new Vector2(20f, 20f),
                    new Color(0.76f, 0.83f, 0.68f, 1f),
                    0.85f,
                    0.70f
                ),
                MeadowDryLayer = CreateOrUpdateTerrainLayer(
                    TerrainLayersRoot + "/TL_MeadowDry.terrainlayer",
                    meadowDiff,
                    meadowNorm,
                    meadowMask,
                    new Vector2(58f, 58f),
                    new Color(0.84f, 0.81f, 0.64f, 1f),
                    0.65f,
                    0.50f
                ),
                SoilEarthLayer = CreateOrUpdateTerrainLayer(
                    TerrainLayersRoot + "/TL_SoilEarth.terrainlayer",
                    soilDiff,
                    soilNorm,
                    soilMask,
                    new Vector2(24f, 24f),
                    new Color(0.82f, 0.76f, 0.68f, 1f),
                    0.75f,
                    0.85f
                ),
                ForestFloorLayer = CreateOrUpdateTerrainLayer(
                    TerrainLayersRoot + "/TL_ForestFloor.terrainlayer",
                    soilDiff,
                    soilNorm,
                    soilMask,
                    new Vector2(18f, 18f),
                    new Color(0.46f, 0.45f, 0.36f, 1f),
                    0.55f,
                    0.80f
                ),
                PeripheralTerrainMaterial = CreateOrUpdateUrpLitMaterial(
                    MaterialsRoot + "/M_PeripheralTerrain.mat",
                    peripheralMacro,
                    meadowNorm,
                    null,
                    Color.white,
                    0.09f,
                    0.35f,
                    new Vector2(1f, 1f),
                    new Vector2(220f, 220f)
                ),
                RunwayAsphaltMaterial = CreateOrUpdateUrpLitMaterial(
                    MaterialsRoot + "/M_RunwayAsphalt.mat",
                    asphaltDiff,
                    asphaltNorm,
                    asphaltMask,
                    new Color(0.30f, 0.31f, 0.33f, 1f),
                    0.78f,
                    0.75f,
                    Vector2.one,
                    Vector2.one
                ),
                RunwayRubberMaterial = CreateOrUpdateTransparentOverlayMaterial(
                    MaterialsRoot + "/M_RunwayRubber.mat",
                    rubberMaskTex,
                    new Color(0.08f, 0.085f, 0.09f, 0.56f),
                    0.12f
                ),
                ShoulderAsphaltMaterial = CreateOrUpdateUrpLitMaterial(
                    MaterialsRoot + "/M_ShoulderAsphalt.mat",
                    asphaltDiff,
                    asphaltNorm,
                    asphaltMask,
                    new Color(0.41f, 0.42f, 0.42f, 1f),
                    0.58f,
                    0.60f,
                    Vector2.one,
                    Vector2.one
                ),
                TaxiwayAsphaltMaterial = CreateOrUpdateUrpLitMaterial(
                    MaterialsRoot + "/M_TaxiwayAsphalt.mat",
                    asphaltDiff,
                    asphaltNorm,
                    asphaltMask,
                    new Color(0.46f, 0.46f, 0.44f, 1f),
                    0.64f,
                    0.62f,
                    Vector2.one,
                    Vector2.one
                ),
                ApronConcreteMaterial = CreateOrUpdateUrpLitMaterial(
                    MaterialsRoot + "/M_ApronConcrete.mat",
                    concreteDiff,
                    concreteNorm,
                    concreteMask,
                    new Color(0.75f, 0.74f, 0.70f, 1f),
                    0.60f,
                    0.58f,
                    Vector2.one,
                    Vector2.one
                ),
                MarkingWhiteMaterial = CreateOrUpdateFlatMarkingMaterial(
                    MaterialsRoot + "/M_MarkingWhite.mat",
                    new Color(0.86f, 0.855f, 0.82f, 1f),
                    0.16f
                ),
                MarkingYellowMaterial = CreateOrUpdateFlatMarkingMaterial(
                    MaterialsRoot + "/M_MarkingYellow.mat",
                    new Color(0.85f, 0.66f, 0.15f, 1f),
                    0.18f
                ),
                MarkingRedMaterial = CreateOrUpdateFlatMarkingMaterial(
                    MaterialsRoot + "/M_MarkingRed.mat",
                    new Color(0.70f, 0.21f, 0.19f, 1f),
                    0.16f
                ),
                ServiceDarkMaterial = CreateOrUpdateFlatMarkingMaterial(
                    MaterialsRoot + "/M_ServiceDark.mat",
                    new Color(0.23f, 0.25f, 0.27f, 1f),
                    0.22f
                )
            };

            AssetDatabase.SaveAssets();
            return set;
        }

        private static Texture2D EnsureMaskMapFromRoughness(string baseName, float minSmooth, float maxSmooth)
        {
            string outAssetPath = $"{TexturesRoot}/{baseName}_mask.png";
            string roughDiskPath = $"{SourceTexRoot}/{baseName}_rough.jpg";
            string diffDiskPath = $"{SourceTexRoot}/{baseName}_diff.jpg";

            if (!File.Exists(roughDiskPath))
            {
                return null;
            }

            if (!File.Exists(outAssetPath))
            {
                var roughTex = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
                roughTex.LoadImage(File.ReadAllBytes(roughDiskPath));

                Texture2D diffTex = null;
                if (File.Exists(diffDiskPath))
                {
                    diffTex = new Texture2D(2, 2, TextureFormat.RGBA32, false, false);
                    diffTex.LoadImage(File.ReadAllBytes(diffDiskPath));
                }

                // Cap baked mask map at 1024 for fast import and crisp detail
                int outW = Mathf.Min(roughTex.width, 1024);
                int outH = Mathf.Min(roughTex.height, 1024);

                Color32[] rPixels = roughTex.GetPixels32();
                Color32[] dPixels = diffTex != null ? diffTex.GetPixels32() : null;
                int rw = roughTex.width;
                int rh = roughTex.height;
                int dw = diffTex != null ? diffTex.width : 0;
                int dh = diffTex != null ? diffTex.height : 0;

                var maskPixels = new Color32[outW * outH];
                for (int y = 0; y < outH; y++)
                {
                    int sy = (int)((y / (float)outH) * rh);
                    int dsy = diffTex != null ? (int)((y / (float)outH) * dh) : 0;
                    for (int x = 0; x < outW; x++)
                    {
                        int sx = (int)((x / (float)outW) * rw);
                        float rough = rPixels[sy * rw + sx].r / 255f;

                        // Convert PBR roughness into calibrated URP Smoothness
                        float smooth = Mathf.Lerp(minSmooth, maxSmooth, 1f - rough);

                        // Subtle micro-AO from diffuse luminance + roughness crevice darkening
                        float ao = 0.85f + (1f - rough) * 0.15f;
                        if (dPixels != null)
                        {
                            int dsx = (int)((x / (float)outW) * dw);
                            Color32 dc = dPixels[dsy * dw + dsx];
                            float lum = (0.299f * dc.r + 0.587f * dc.g + 0.114f * dc.b) / 255f;
                            ao = Mathf.Clamp01(0.68f + lum * 0.32f);
                        }

                        byte aoByte = (byte)Mathf.RoundToInt(ao * 255f);
                        byte smoothByte = (byte)Mathf.RoundToInt(Mathf.Clamp01(smooth) * 255f);
                        maskPixels[y * outW + x] = new Color32(0, aoByte, 0, smoothByte);
                    }
                }

                var outTex = new Texture2D(outW, outH, TextureFormat.RGBA32, false, true);
                outTex.SetPixels32(maskPixels);
                outTex.Apply(false, false);
                File.WriteAllBytes(outAssetPath, outTex.EncodeToPNG());

                Object.DestroyImmediate(roughTex);
                if (diffTex != null) Object.DestroyImmediate(diffTex);
                Object.DestroyImmediate(outTex);

                AssetDatabase.ImportAsset(outAssetPath, ImportAssetOptions.ForceUpdate);
            }

            ConfigureImporter(outAssetPath, isNormalMap: false, isSrgb: false);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(outAssetPath);
        }

        private static Texture2D EnsurePeripheralMacroMap()
        {
            string outAssetPath = $"{TexturesRoot}/PeripheralMacroMap.png";
            const int size = 512;
            float outer = LabGridConfig.PeripheralOuterHalfSize;

            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false, false);
            var pixels = new Color32[size * size];

            Color cLush = new Color(0.31f, 0.39f, 0.24f, 1f);
            Color cDry = new Color(0.43f, 0.44f, 0.29f, 1f);
            Color cSoil = new Color(0.46f, 0.41f, 0.34f, 1f);
            Color cForest = new Color(0.20f, 0.27f, 0.17f, 1f);

            for (int y = 0; y < size; y++)
            {
                float vz = y / (float)(size - 1);
                float worldZ = Mathf.Lerp(-outer, outer, vz);
                for (int x = 0; x < size; x++)
                {
                    float vx = x / (float)(size - 1);
                    float worldX = Mathf.Lerp(-outer, outer, vx);

                    float h = LabTerrainMath.SampleWorldHeight(worldX, worldZ);
                    float hx = LabTerrainMath.SampleWorldHeight(worldX + 25f, worldZ);
                    float hz = LabTerrainMath.SampleWorldHeight(worldX, worldZ + 25f);
                    float slope = Mathf.Atan(Mathf.Sqrt((hx - h) * (hx - h) + (hz - h) * (hz - h)) / 25f) * Mathf.Rad2Deg;

                    LabTerrainMath.SampleSplatWeights4(
                        worldX, worldZ, h, slope,
                        out float wLush, out float wDry, out float wSoil, out float wForest
                    );

                    Color c = cLush * wLush + cDry * wDry + cSoil * wSoil + cForest * wForest;

                    // Subtle atmospheric elevation tint on distant mountain ridges
                    float ridgeTint = Mathf.Clamp01((h - 42f) / 60f) * 0.22f;
                    c = Color.Lerp(c, new Color(0.38f, 0.44f, 0.42f, 1f), ridgeTint);

                    pixels[y * size + x] = c;
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            File.WriteAllBytes(outAssetPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(outAssetPath, ImportAssetOptions.ForceUpdate);
            ConfigureImporter(outAssetPath, isNormalMap: false, isSrgb: true, wrap: TextureWrapMode.Clamp);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(outAssetPath);
        }

        private static Texture2D EnsureRunwayRubberTexture()
        {
            string outAssetPath = $"{TexturesRoot}/RunwayRubberMask.png";
            const int w = 256;
            const int h = 128;

            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false, false);
            var pixels = new Color32[w * h];

            for (int y = 0; y < h; y++)
            {
                // Across runway width (0..1): two twin main-gear tracks flanking centerline
                float v = (y / (float)(h - 1)) * 2f - 1f; // -1..+1
                float trackLeft = Mathf.Exp(-Mathf.Pow((v + 0.24f) / 0.19f, 2f));
                float trackRight = Mathf.Exp(-Mathf.Pow((v - 0.24f) / 0.19f, 2f));
                float centerTrack = Mathf.Exp(-Mathf.Pow(v / 0.14f, 2f)) * 0.35f;
                float crossProfile = Mathf.Clamp01(trackLeft + trackRight + centerTrack);

                for (int x = 0; x < w; x++)
                {
                    // Along touchdown zone (0..1): builds quickly after threshold, feathers out smoothly
                    float u = x / (float)(w - 1);
                    float alongFade = Mathf.Sin(Mathf.Pow(u, 0.72f) * Mathf.PI);
                    float streakNoise = Mathf.PerlinNoise(u * 4.5f + 2.1f, (v + 1f) * 28f + 5.7f);
                    float alpha = Mathf.Clamp01(crossProfile * alongFade * (0.55f + streakNoise * 0.45f));

                    byte a = (byte)Mathf.RoundToInt(alpha * 255f);
                    pixels[y * w + x] = new Color32(22, 23, 25, a);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            File.WriteAllBytes(outAssetPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(outAssetPath, ImportAssetOptions.ForceUpdate);
            ConfigureImporter(outAssetPath, isNormalMap: false, isSrgb: true, wrap: TextureWrapMode.Clamp, alphaIsTransparency: true);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(outAssetPath);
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

        private static void ConfigureImporter(
            string assetPath,
            bool isNormalMap,
            bool isSrgb,
            TextureWrapMode wrap = TextureWrapMode.Repeat,
            bool alphaIsTransparency = false)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                return;
            }

            bool dirty = false;
            TextureImporterType desiredType = isNormalMap ? TextureImporterType.NormalMap : TextureImporterType.Default;
            if (importer.textureType != desiredType) { importer.textureType = desiredType; dirty = true; }
            if (importer.sRGBTexture != isSrgb) { importer.sRGBTexture = isSrgb; dirty = true; }
            if (importer.filterMode != FilterMode.Trilinear) { importer.filterMode = FilterMode.Trilinear; dirty = true; }
            if (importer.anisoLevel != 8) { importer.anisoLevel = 8; dirty = true; }
            if (importer.wrapMode != wrap) { importer.wrapMode = wrap; dirty = true; }
            if (importer.alphaIsTransparency != alphaIsTransparency) { importer.alphaIsTransparency = alphaIsTransparency; dirty = true; }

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
            Texture2D maskMap,
            Vector2 tileSize,
            Color tint,
            float smoothnessMultiplier,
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
            layer.maskMapTexture = maskMap;
            layer.tileSize = tileSize;
            layer.tileOffset = Vector2.zero;
            layer.specular = tint;
            layer.metallic = 0f;
            layer.smoothness = smoothnessMultiplier;
            layer.normalScale = normalScale;
            layer.maskMapRemapMin = new Vector4(0f, 0.35f, 0f, 0f);
            layer.maskMapRemapMax = new Vector4(0f, 1f, 0f, 1f);
            EditorUtility.SetDirty(layer);
            return layer;
        }

        private static Material CreateOrUpdateUrpLitMaterial(
            string assetPath,
            Texture2D baseMap,
            Texture2D normalMap,
            Texture2D maskMap,
            Color baseColor,
            float smoothness,
            float bumpScale,
            Vector2 baseTiling,
            Vector2 normalTiling)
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
            mat.SetTextureScale("_BaseMap", baseTiling);
            mat.SetFloat("_Metallic", 0f);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_EnvironmentReflections", 0.35f);

            if (maskMap != null)
            {
                mat.SetTexture("_MetallicGlossMap", maskMap);
                mat.SetTextureScale("_MetallicGlossMap", baseTiling);
                mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            }
            else
            {
                mat.SetTexture("_MetallicGlossMap", null);
                mat.DisableKeyword("_METALLICSPECGLOSSMAP");
            }

            if (normalMap != null)
            {
                mat.SetTexture("_BumpMap", normalMap);
                mat.SetTextureScale("_BumpMap", normalTiling);
                mat.SetFloat("_BumpScale", bumpScale);
                mat.EnableKeyword("_NORMALMAP");
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateOrUpdateTransparentOverlayMaterial(
            string assetPath,
            Texture2D baseMap,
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

            mat.SetFloat("_Surface", 1f); // Transparent
            mat.SetFloat("_Blend", 0f);   // Alpha
            mat.SetFloat("_ZWrite", 0f);
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");

            mat.SetTexture("_BaseMap", baseMap);
            mat.SetColor("_BaseColor", baseColor);
            mat.SetFloat("_Metallic", 0f);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_EnvironmentReflections", 0.1f);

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
