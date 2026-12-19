using System.IO;
using UnityEditor;
using UnityEngine;

namespace AirportDominion.Lab.Editor
{
    /// <summary>
    /// Builds calibrated URP Lit materials and 4 URP TerrainLayers backed by real CC0 2K Poly Haven
    /// photogrammetry textures (without modifying original source files), generates MaskMaps,
    /// a directional-hillshaded 1024x1024 peripheral horizon macro map, and proper asphalt/concrete contrast.
    /// </summary>
    public static class LabMaterialFactory
    {
        private const string PolyHavenTerrainRoot = "Assets/Lab/External/PolyHaven/Terrain";
        private const string PavementTexRoot = "Assets/Resources/LabTerrain";
        private const string GeneratedRoot = "Assets/Lab/Generated";
        private const string MaterialsRoot = GeneratedRoot + "/Materials";
        private const string TerrainLayersRoot = GeneratedRoot + "/TerrainLayers";
        private const string TexturesRoot = GeneratedRoot + "/Textures";

        public sealed class LabMaterialSet
        {
            public TerrainLayer LushGrassLayer;
            public TerrainLayer ForestFloorLayer;
            public TerrainLayer CliffRockLayer;
            public TerrainLayer EarthGravelLayer;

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

            // Generate green-graded copy of leafy_grass so the airport clearing reads as living turf
            // (preserves original Poly Haven JPG untouched and keeps full photogrammetric micro-detail)
            Texture2D lushGrassDiff = EnsureLushGrassAlbedo();
            Texture2D lushGrassNorm = LoadAssetTex($"{PolyHavenTerrainRoot}/leafy_grass_nor_gl_2k.jpg");
            Texture2D lushGrassMask = EnsureMaskMapFromRoughness(
                $"{PolyHavenTerrainRoot}/leafy_grass_rough_2k.jpg",
                $"{PolyHavenTerrainRoot}/leafy_grass_diff_2k.jpg",
                $"{TexturesRoot}/ph_leafy_grass_mask.png",
                minSmooth: 0.04f,
                maxSmooth: 0.22f
            );

            Texture2D forestDiff = LoadAssetTex($"{PolyHavenTerrainRoot}/forest_ground_04_diff_2k.jpg");
            Texture2D forestNorm = LoadAssetTex($"{PolyHavenTerrainRoot}/forest_ground_04_nor_gl_2k.jpg");
            Texture2D forestMask = EnsureMaskMapFromRoughness(
                $"{PolyHavenTerrainRoot}/forest_ground_04_rough_2k.jpg",
                $"{PolyHavenTerrainRoot}/forest_ground_04_diff_2k.jpg",
                $"{TexturesRoot}/ph_forest_ground_mask.png",
                minSmooth: 0.02f,
                maxSmooth: 0.16f
            );

            Texture2D rockDiff = LoadAssetTex($"{PolyHavenTerrainRoot}/rock_face_03_diff_2k.jpg");
            Texture2D rockNorm = LoadAssetTex($"{PolyHavenTerrainRoot}/rock_face_03_nor_gl_2k.jpg");
            Texture2D rockMask = EnsureMaskMapFromRoughness(
                $"{PolyHavenTerrainRoot}/rock_face_03_rough_2k.jpg",
                $"{PolyHavenTerrainRoot}/rock_face_03_diff_2k.jpg",
                $"{TexturesRoot}/ph_rock_face_mask.png",
                minSmooth: 0.05f,
                maxSmooth: 0.28f
            );

            Texture2D gravelDiff = LoadAssetTex($"{PolyHavenTerrainRoot}/gravel_ground_01_diff_2k.jpg");
            Texture2D gravelNorm = LoadAssetTex($"{PolyHavenTerrainRoot}/gravel_ground_01_nor_gl_2k.jpg");
            Texture2D gravelMask = EnsureMaskMapFromRoughness(
                $"{PolyHavenTerrainRoot}/gravel_ground_01_rough_2k.jpg",
                $"{PolyHavenTerrainRoot}/gravel_ground_01_diff_2k.jpg",
                $"{TexturesRoot}/ph_gravel_ground_mask.png",
                minSmooth: 0.04f,
                maxSmooth: 0.24f
            );

            // Pavement PBR textures: derive calibrated mid-charcoal/concrete albedos so
            // real asphalt aggregate and cool concrete slabs read clearly (never crushed black/brown!)
            Texture2D runwayAsphaltDiff = EnsureCalibratedPavementAlbedo(
                $"{PavementTexRoot}/asphalt_diff.jpg",
                $"{TexturesRoot}/asphalt_runway_diff.png",
                targetLumLift: 2.35f,
                tint: new Color(0.95f, 0.97f, 1.02f, 1f)
            );
            Texture2D taxiwayAsphaltDiff = EnsureCalibratedPavementAlbedo(
                $"{PavementTexRoot}/asphalt_diff.jpg",
                $"{TexturesRoot}/asphalt_taxiway_diff.png",
                targetLumLift: 3.10f,
                tint: new Color(1.02f, 1.01f, 0.98f, 1f)
            );
            Texture2D asphaltNorm = LoadAssetTex($"{PavementTexRoot}/asphalt_nor_gl.jpg");
            Texture2D asphaltMask = EnsureMaskMapFromRoughness(
                $"{PavementTexRoot}/asphalt_rough.jpg",
                $"{PavementTexRoot}/asphalt_diff.jpg",
                $"{TexturesRoot}/asphalt_mask.png",
                minSmooth: 0.14f,
                maxSmooth: 0.36f
            );

            Texture2D apronConcreteDiff = EnsureCalibratedConcreteSlabAlbedo(
                $"{PavementTexRoot}/concrete_diff.jpg",
                $"{TexturesRoot}/concrete_apron_diff.png"
            );
            Texture2D concreteNorm = LoadAssetTex($"{PavementTexRoot}/concrete_nor_gl.jpg");
            Texture2D concreteMask = EnsureMaskMapFromRoughness(
                $"{PavementTexRoot}/concrete_rough.jpg",
                $"{PavementTexRoot}/concrete_diff.jpg",
                $"{TexturesRoot}/concrete_mask.png",
                minSmooth: 0.08f,
                maxSmooth: 0.24f
            );

            Texture2D peripheralMacro = EnsurePeripheralMacroMap();
            Texture2D rubberMaskTex = EnsureRunwayRubberTexture();

            var set = new LabMaterialSet
            {
                LushGrassLayer = CreateOrUpdateTerrainLayer(
                    TerrainLayersRoot + "/TL_LushGrass.terrainlayer",
                    lushGrassDiff,
                    lushGrassNorm,
                    lushGrassMask,
                    new Vector2(18f, 18f),
                    0.85f,
                    1.0f
                ),
                ForestFloorLayer = CreateOrUpdateTerrainLayer(
                    TerrainLayersRoot + "/TL_ForestFloor.terrainlayer",
                    forestDiff,
                    forestNorm,
                    forestMask,
                    new Vector2(16f, 16f),
                    0.75f,
                    1.15f
                ),
                CliffRockLayer = CreateOrUpdateTerrainLayer(
                    TerrainLayersRoot + "/TL_CliffRock.terrainlayer",
                    rockDiff,
                    rockNorm,
                    rockMask,
                    new Vector2(24f, 24f),
                    0.82f,
                    1.35f
                ),
                EarthGravelLayer = CreateOrUpdateTerrainLayer(
                    TerrainLayersRoot + "/TL_EarthGravel.terrainlayer",
                    gravelDiff,
                    gravelNorm,
                    gravelMask,
                    new Vector2(14f, 14f),
                    0.80f,
                    1.05f
                ),
                PeripheralTerrainMaterial = CreateOrUpdateUrpLitMaterial(
                    MaterialsRoot + "/M_PeripheralTerrain.mat",
                    peripheralMacro,
                    rockNorm,
                    null,
                    Color.white,
                    0.06f,
                    0.28f,
                    Vector2.one,
                    new Vector2(140f, 140f)
                ),
                RunwayAsphaltMaterial = CreateOrUpdateUrpLitMaterial(
                    MaterialsRoot + "/M_RunwayAsphalt.mat",
                    runwayAsphaltDiff,
                    asphaltNorm,
                    asphaltMask,
                    Color.white,
                    0.68f,
                    1.05f,
                    Vector2.one,
                    Vector2.one
                ),
                RunwayRubberMaterial = CreateOrUpdateTransparentOverlayMaterial(
                    MaterialsRoot + "/M_RunwayRubber.mat",
                    rubberMaskTex,
                    new Color(0.05f, 0.055f, 0.06f, 0.68f),
                    0.12f
                ),
                ShoulderAsphaltMaterial = CreateOrUpdateUrpLitMaterial(
                    MaterialsRoot + "/M_ShoulderAsphalt.mat",
                    taxiwayAsphaltDiff,
                    asphaltNorm,
                    asphaltMask,
                    new Color(0.92f, 0.92f, 0.90f, 1f),
                    0.52f,
                    0.85f,
                    Vector2.one,
                    Vector2.one
                ),
                TaxiwayAsphaltMaterial = CreateOrUpdateUrpLitMaterial(
                    MaterialsRoot + "/M_TaxiwayAsphalt.mat",
                    taxiwayAsphaltDiff,
                    asphaltNorm,
                    asphaltMask,
                    Color.white,
                    0.60f,
                    0.90f,
                    Vector2.one,
                    Vector2.one
                ),
                ApronConcreteMaterial = CreateOrUpdateUrpLitMaterial(
                    MaterialsRoot + "/M_ApronConcrete.mat",
                    apronConcreteDiff,
                    concreteNorm,
                    concreteMask,
                    Color.white,
                    0.48f,
                    0.75f,
                    Vector2.one,
                    Vector2.one
                ),
                MarkingWhiteMaterial = CreateOrUpdateFlatMarkingMaterial(
                    MaterialsRoot + "/M_MarkingWhite.mat",
                    new Color(0.90f, 0.895f, 0.86f, 1f),
                    0.18f
                ),
                MarkingYellowMaterial = CreateOrUpdateFlatMarkingMaterial(
                    MaterialsRoot + "/M_MarkingYellow.mat",
                    new Color(0.90f, 0.69f, 0.14f, 1f),
                    0.20f
                ),
                MarkingRedMaterial = CreateOrUpdateFlatMarkingMaterial(
                    MaterialsRoot + "/M_MarkingRed.mat",
                    new Color(0.76f, 0.20f, 0.18f, 1f),
                    0.16f
                ),
                ServiceDarkMaterial = CreateOrUpdateFlatMarkingMaterial(
                    MaterialsRoot + "/M_ServiceDark.mat",
                    new Color(0.24f, 0.26f, 0.28f, 1f),
                    0.22f
                )
            };

            AssetDatabase.SaveAssets();
            return set;
        }

        /// <summary>
        /// Derives a vibrant living grass albedo from Poly Haven's leafy_grass_diff_2k.jpg
        /// by gently shifting warm brown dry-leaf tones into fresh olive-green turf while
        /// preserving all crisp photogrammetric leaf/blade micro-detail.
        /// </summary>
        private static Texture2D EnsureCalibratedPavementAlbedo(
            string srcPath,
            string outAssetPath,
            float targetLumLift,
            Color tint)
        {
            var srcTex = new Texture2D(2, 2, TextureFormat.RGBA32, false, false);
            srcTex.LoadImage(File.ReadAllBytes(srcPath));

            const int outSize = 1024;
            Color32[] srcPixels = srcTex.GetPixels32();
            int sw = srcTex.width;
            int sh = srcTex.height;
            var outPixels = new Color32[outSize * outSize];

            for (int y = 0; y < outSize; y++)
            {
                int sy = (y * sh) / outSize;
                for (int x = 0; x < outSize; x++)
                {
                    int sx = (x * sw) / outSize;
                    Color32 px = srcPixels[sy * sw + sx];
                    // Neutralize warm tint and lift near-black asphalt into realistic weathered charcoal-grey
                    float r = px.r / 255f;
                    float g = px.g / 255f;
                    float b = px.b / 255f;
                    float lum = 0.299f * r + 0.587f * g + 0.114f * b;

                    float nr = Mathf.Clamp01(Mathf.Lerp(r, lum, 0.65f) * targetLumLift * tint.r);
                    float ng = Mathf.Clamp01(Mathf.Lerp(g, lum, 0.65f) * targetLumLift * tint.g);
                    float nb = Mathf.Clamp01(Mathf.Lerp(b, lum, 0.65f) * targetLumLift * tint.b);
                    outPixels[y * outSize + x] = new Color(nr, ng, nb, 1f);
                }
            }

            var outTex = new Texture2D(outSize, outSize, TextureFormat.RGBA32, false, false);
            outTex.SetPixels32(outPixels);
            outTex.Apply(false, false);
            File.WriteAllBytes(outAssetPath, outTex.EncodeToPNG());
            Object.DestroyImmediate(srcTex);
            Object.DestroyImmediate(outTex);

            AssetDatabase.ImportAsset(outAssetPath, ImportAssetOptions.ForceUpdate);
            ConfigureImporter(outAssetPath, isNormalMap: false, isSrgb: true);
            return LoadAssetTex(outAssetPath);
        }

        /// <summary>
        /// Derives a crisp cool-neutral concrete apron texture with subtle 2x2 expansion joints
        /// from the source concrete aggregate (avoiding brown tones and skinny horizontal brick seams).
        /// </summary>
        private static Texture2D EnsureCalibratedConcreteSlabAlbedo(string srcPath, string outAssetPath)
        {
            var srcTex = new Texture2D(2, 2, TextureFormat.RGBA32, false, false);
            srcTex.LoadImage(File.ReadAllBytes(srcPath));

            const int outSize = 1024;
            Color32[] srcPixels = srcTex.GetPixels32();
            int sw = srcTex.width;
            int sh = srcTex.height;
            var outPixels = new Color32[outSize * outSize];

            for (int y = 0; y < outSize; y++)
            {
                int sy = (y * sh) / outSize;
                int cellY = y / (outSize / 2);
                int localY = y % (outSize / 2);
                bool jointY = localY <= 2 || localY >= (outSize / 2 - 2);

                for (int x = 0; x < outSize; x++)
                {
                    int sx = (x * sw) / outSize;
                    int cellX = x / (outSize / 2);
                    int localX = x % (outSize / 2);
                    bool jointX = localX <= 2 || localX >= (outSize / 2 - 2);

                    Color32 px = srcPixels[sy * sw + sx];
                    float r = px.r / 255f;
                    float g = px.g / 255f;
                    float b = px.b / 255f;
                    float lum = 0.299f * r + 0.587f * g + 0.114f * b;

                    // Cool neutral aviation concrete with slight per-slab tonal variation
                    float slabVar = ((cellX * 7 + cellY * 13) % 3 - 1) * 0.025f;
                    float baseL = Mathf.Clamp01(lum * 1.18f + 0.06f + slabVar);
                    float seam = (jointX || jointY) ? 0.72f : 1.0f;

                    float nr = Mathf.Clamp01(Mathf.Lerp(r * 1.08f, baseL, 0.78f) * 0.99f * seam);
                    float ng = Mathf.Clamp01(Mathf.Lerp(g * 1.08f, baseL, 0.78f) * 1.00f * seam);
                    float nb = Mathf.Clamp01(Mathf.Lerp(b * 1.08f, baseL, 0.78f) * 1.01f * seam);
                    outPixels[y * outSize + x] = new Color(nr, ng, nb, 1f);
                }
            }

            var outTex = new Texture2D(outSize, outSize, TextureFormat.RGBA32, false, false);
            outTex.SetPixels32(outPixels);
            outTex.Apply(false, false);
            File.WriteAllBytes(outAssetPath, outTex.EncodeToPNG());
            Object.DestroyImmediate(srcTex);
            Object.DestroyImmediate(outTex);

            AssetDatabase.ImportAsset(outAssetPath, ImportAssetOptions.ForceUpdate);
            ConfigureImporter(outAssetPath, isNormalMap: false, isSrgb: true);
            return LoadAssetTex(outAssetPath);
        }

        private static Texture2D EnsureLushGrassAlbedo()
        {
            string outAssetPath = $"{TexturesRoot}/leafy_grass_lush_diff.png";
            string srcPath = $"{PolyHavenTerrainRoot}/leafy_grass_diff_2k.jpg";

            var srcTex = new Texture2D(2, 2, TextureFormat.RGBA32, false, false);
            srcTex.LoadImage(File.ReadAllBytes(srcPath));

            const int outSize = 1024;
            Color32[] srcPixels = srcTex.GetPixels32();
            int sw = srcTex.width;
            int sh = srcTex.height;
            var outPixels = new Color32[outSize * outSize];

            for (int y = 0; y < outSize; y++)
            {
                int sy = (y * sh) / outSize;
                for (int x = 0; x < outSize; x++)
                {
                    int sx = (x * sw) / outSize;
                    Color32 px = srcPixels[sy * sw + sx];
                    float r = px.r / 255f;
                    float g = px.g / 255f;
                    float b = px.b / 255f;
                    float lum = 0.299f * r + 0.587f * g + 0.114f * b;

                    // Shift earthy brown patches subtly toward natural European meadow green
                    float nr = Mathf.Clamp01(Mathf.Lerp(r, lum * 0.72f, 0.52f) * 0.88f);
                    float ng = Mathf.Clamp01(Mathf.Lerp(g, lum * 1.18f, 0.52f) * 0.96f);
                    float nb = Mathf.Clamp01(Mathf.Lerp(b, lum * 0.56f, 0.52f) * 0.78f);

                    outPixels[y * outSize + x] = new Color(nr, ng, nb, 1f);
                }
            }

            var outTex = new Texture2D(outSize, outSize, TextureFormat.RGBA32, false, false);
            outTex.SetPixels32(outPixels);
            outTex.Apply(false, false);
            File.WriteAllBytes(outAssetPath, outTex.EncodeToPNG());

            Object.DestroyImmediate(srcTex);
            Object.DestroyImmediate(outTex);

            AssetDatabase.ImportAsset(outAssetPath, ImportAssetOptions.ForceUpdate);
            ConfigureImporter(outAssetPath, isNormalMap: false, isSrgb: true);
            return LoadAssetTex(outAssetPath);
        }

        private static Texture2D EnsureMaskMapFromRoughness(
            string roughDiskPath,
            string diffDiskPath,
            string outAssetPath,
            float minSmooth,
            float maxSmooth)
        {
            if (!File.Exists(roughDiskPath))
            {
                return null;
            }

            var roughTex = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            roughTex.LoadImage(File.ReadAllBytes(roughDiskPath));

            Texture2D diffTex = null;
            if (File.Exists(diffDiskPath))
            {
                diffTex = new Texture2D(2, 2, TextureFormat.RGBA32, false, false);
                diffTex.LoadImage(File.ReadAllBytes(diffDiskPath));
            }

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
                    float smooth = Mathf.Lerp(minSmooth, maxSmooth, 1f - rough);

                    float ao = 0.85f + (1f - rough) * 0.15f;
                    if (dPixels != null)
                    {
                        int dsx = (int)((x / (float)outW) * dw);
                        Color32 dc = dPixels[dsy * dw + dsx];
                        float lum = (0.299f * dc.r + 0.587f * dc.g + 0.114f * dc.b) / 255f;
                        ao = Mathf.Clamp01(0.62f + lum * 0.38f);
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
            ConfigureImporter(outAssetPath, isNormalMap: false, isSrgb: false);
            return LoadAssetTex(outAssetPath);
        }

        /// <summary>
        /// Generates a clean, camouflage-free 1024x1024 peripheral horizon macro map using real
        /// forested hill hues, rock cliff exposure, and subtle directional hillshade matching the sun.
        /// </summary>
        private static Texture2D EnsurePeripheralMacroMap()
        {
            string outAssetPath = $"{TexturesRoot}/PeripheralMacroMap.png";
            const int size = 1024;
            float outer = LabGridConfig.PeripheralOuterHalfSize;

            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false, false);
            var pixels = new Color32[size * size];

            Color cGrass = new Color(0.24f, 0.33f, 0.16f, 1f);
            Color cForest = new Color(0.11f, 0.19f, 0.09f, 1f);
            Color cRock = new Color(0.39f, 0.32f, 0.25f, 1f);
            Color cGravel = new Color(0.45f, 0.40f, 0.31f, 1f);
            Color cHorizonBlue = new Color(0.36f, 0.44f, 0.48f, 1f);

            // Match sun direction (Euler 32, 128, 0)
            Vector3 sunDir = (Quaternion.Euler(32f, 128f, 0f) * Vector3.back).normalized;

            for (int y = 0; y < size; y++)
            {
                float vz = y / (float)(size - 1);
                float worldZ = Mathf.Lerp(-outer, outer, vz);
                for (int x = 0; x < size; x++)
                {
                    float vx = x / (float)(size - 1);
                    float worldX = Mathf.Lerp(-outer, outer, vx);

                    float h = LabTerrainMath.SampleWorldHeight(worldX, worldZ);
                    float hx = LabTerrainMath.SampleWorldHeight(worldX + 30f, worldZ);
                    float hz = LabTerrainMath.SampleWorldHeight(worldX, worldZ + 30f);

                    Vector3 normal = new Vector3(-(hx - h) / 30f, 1f, -(hz - h) / 30f).normalized;
                    float slope = Mathf.Acos(Mathf.Clamp01(normal.y)) * Mathf.Rad2Deg;

                    LabTerrainMath.SampleSplatWeights4(
                        worldX, worldZ, h, slope,
                        out float wGrass, out float wForest, out float wRock, out float wGravel
                    );

                    // Soft natural blend dominated by deep forest canopy & rocky mountain faces
                    Color c = cGrass * wGrass + cForest * wForest + cRock * wRock + cGravel * wGravel;

                    // Subtle macro texture grain so distant mountain slopes feel organic
                    float detailVar = Mathf.PerlinNoise(worldX * 0.0022f + 13.7f, worldZ * 0.0022f + 29.3f);
                    c *= Mathf.Lerp(0.88f, 1.12f, detailVar);

                    // Directional topographic hillshade
                    float ndl = Mathf.Clamp01(Vector3.Dot(normal, sunDir));
                    c *= Mathf.Lerp(0.68f, 1.14f, ndl);

                    // Gentle blue-grey aerial perspective tint with altitude & distance
                    float dist = Mathf.Sqrt(worldX * worldX + worldZ * worldZ);
                    float haze = Mathf.Clamp01((dist - 2200f) / 9000f) * 0.35f + Mathf.Clamp01((h - 95f) / 140f) * 0.18f;
                    c = Color.Lerp(c, cHorizonBlue, Mathf.Clamp01(haze));

                    pixels[y * size + x] = c;
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            File.WriteAllBytes(outAssetPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(outAssetPath, ImportAssetOptions.ForceUpdate);
            ConfigureImporter(outAssetPath, isNormalMap: false, isSrgb: true, wrap: TextureWrapMode.Clamp);
            return LoadAssetTex(outAssetPath);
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
                float v = (y / (float)(h - 1)) * 2f - 1f;
                float trackLeft = Mathf.Exp(-Mathf.Pow((v + 0.24f) / 0.19f, 2f));
                float trackRight = Mathf.Exp(-Mathf.Pow((v - 0.24f) / 0.19f, 2f));
                float centerTrack = Mathf.Exp(-Mathf.Pow(v / 0.14f, 2f)) * 0.35f;
                float crossProfile = Mathf.Clamp01(trackLeft + trackRight + centerTrack);

                for (int x = 0; x < w; x++)
                {
                    float u = x / (float)(w - 1);
                    float alongFade = Mathf.Sin(Mathf.Pow(u, 0.72f) * Mathf.PI);
                    float streakNoise = Mathf.PerlinNoise(u * 4.5f + 2.1f, (v + 1f) * 28f + 5.7f);
                    float alpha = Mathf.Clamp01(crossProfile * alongFade * (0.55f + streakNoise * 0.45f));

                    byte a = (byte)Mathf.RoundToInt(alpha * 255f);
                    pixels[y * w + x] = new Color32(18, 19, 21, a);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            File.WriteAllBytes(outAssetPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(outAssetPath, ImportAssetOptions.ForceUpdate);
            ConfigureImporter(outAssetPath, isNormalMap: false, isSrgb: true, wrap: TextureWrapMode.Clamp, alphaIsTransparency: true);
            return LoadAssetTex(outAssetPath);
        }

        private static void ConfigureSourceTextureImporters()
        {
            string[] phSets = { "leafy_grass", "forest_ground_04", "rock_face_03", "gravel_ground_01" };
            foreach (string name in phSets)
            {
                ConfigureImporter($"{PolyHavenTerrainRoot}/{name}_diff_2k.jpg", false, true);
                ConfigureImporter($"{PolyHavenTerrainRoot}/{name}_nor_gl_2k.jpg", true, false);
                ConfigureImporter($"{PolyHavenTerrainRoot}/{name}_rough_2k.jpg", false, false);
            }

            string[] pvBases = { "asphalt", "concrete", "meadow", "soil" };
            foreach (string name in pvBases)
            {
                ConfigureImporter($"{PavementTexRoot}/{name}_diff.jpg", false, true);
                ConfigureImporter($"{PavementTexRoot}/{name}_nor_gl.jpg", true, false);
                ConfigureImporter($"{PavementTexRoot}/{name}_rough.jpg", false, false);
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
            if (importer == null) return;

            bool dirty = false;
            TextureImporterType desiredType = isNormalMap ? TextureImporterType.NormalMap : TextureImporterType.Default;
            if (importer.textureType != desiredType) { importer.textureType = desiredType; dirty = true; }
            if (importer.sRGBTexture != isSrgb) { importer.sRGBTexture = isSrgb; dirty = true; }
            if (importer.filterMode != FilterMode.Trilinear) { importer.filterMode = FilterMode.Trilinear; dirty = true; }
            if (importer.anisoLevel != 8) { importer.anisoLevel = 8; dirty = true; }
            if (importer.wrapMode != wrap) { importer.wrapMode = wrap; dirty = true; }
            if (importer.alphaIsTransparency != alphaIsTransparency) { importer.alphaIsTransparency = alphaIsTransparency; dirty = true; }

            if (dirty) importer.SaveAndReimport();
        }

        private static Texture2D LoadAssetTex(string assetPath)
        {
            return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        }

        private static TerrainLayer CreateOrUpdateTerrainLayer(
            string assetPath,
            Texture2D diffuse,
            Texture2D normalMap,
            Texture2D maskMap,
            Vector2 tileSize,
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
            layer.specular = Color.white;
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
            mat.shader = urpLit;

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
            mat.shader = urpLit;

            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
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
            mat.shader = urpLit;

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
