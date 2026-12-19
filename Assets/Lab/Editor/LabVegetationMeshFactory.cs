using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace AirportDominion.Lab.Editor
{
    /// <summary>
    /// Extracts real CC0 photogrammetric twigs and leaves from Poly Haven atlases, composes
    /// dense alpha-cutout RGBA branch cards (+ matching normal maps) with 8-pass alpha color
    /// bleeding for crisp mipmaps, and generates 4 high-density LODGroup tree/shrub prefabs.
    /// </summary>
    public static class LabVegetationMeshFactory
    {
        private const string FoliageSrcRoot = "Assets/Lab/External/PolyHaven/Foliage";
        private const string TexturesRoot = "Assets/Lab/Generated/Textures";
        private const string MaterialsRoot = "Assets/Lab/Generated/Materials";
        private const string MeshesRoot = "Assets/Lab/Generated/Meshes/Vegetation";
        private const string PrefabsRoot = "Assets/Lab/Prefabs/Vegetation";

        public sealed class VegetationLibrary
        {
            public LabVegetationData.SpeciesDef Fir;
            public LabVegetationData.SpeciesDef BroadleafA;
            public LabVegetationData.SpeciesDef BroadleafB;
            public LabVegetationData.SpeciesDef Shrub;

            public LabVegetationData.SpeciesDef[] ToArray()
            {
                return new[] { Fir, BroadleafA, BroadleafB, Shrub };
            }
        }

        private readonly struct AtlasSprite
        {
            public readonly int X, Y, W, H;
            public readonly bool Flipped;
            public AtlasSprite(int x, int y, int w, int h, bool flipped = false)
            {
                X = x; Y = y; W = w; H = h; Flipped = flipped;
            }
        }

        public static VegetationLibrary EnsureVegetationLibrary()
        {
            EnsureFolder(TexturesRoot);
            EnsureFolder(MaterialsRoot);
            EnsureFolder(MeshesRoot);
            EnsureFolder(PrefabsRoot);

            // Real bark textures from Poly Haven fir_tree_01
            ConfigureTexture($"{FoliageSrcRoot}/fir_tree_01_bark_diff_1k.png", false, true, TextureWrapMode.Repeat, false);
            ConfigureTexture($"{FoliageSrcRoot}/fir_tree_01_bark_nor_gl_1k.png", true, false, TextureWrapMode.Repeat, false);
            Texture2D barkDiff = AssetDatabase.LoadAssetAtPath<Texture2D>($"{FoliageSrcRoot}/fir_tree_01_bark_diff_1k.png");
            Texture2D barkNorm = AssetDatabase.LoadAssetAtPath<Texture2D>($"{FoliageSrcRoot}/fir_tree_01_bark_nor_gl_1k.png");

            // Extract real photogrammetric branch/leaf clusters with alpha dilation
            BakeFirTwigCard(out Texture2D firDiff, out Texture2D firNorm);
            BakeBroadleafACard(out Texture2D leafADiff, out Texture2D leafANorm);
            BakeBroadleafBCard(out Texture2D leafBDiff, out Texture2D leafBNorm);
            BakeShrubCard(out Texture2D shrubDiff);

            Material barkMat = CreateOrUpdateBarkMaterial(MaterialsRoot + "/M_VegBark.mat", barkDiff, barkNorm);
            Material firMat = CreateOrUpdateFoliageMaterial(MaterialsRoot + "/M_VegFir.mat", firDiff, firNorm, new Color(0.95f, 1.0f, 0.94f, 1f), 0.36f, 0.14f);
            Material leafAMat = CreateOrUpdateFoliageMaterial(MaterialsRoot + "/M_VegBroadleafA.mat", leafADiff, leafANorm, new Color(0.96f, 1.02f, 0.90f, 1f), 0.38f, 0.16f);
            Material leafBMat = CreateOrUpdateFoliageMaterial(MaterialsRoot + "/M_VegBroadleafB.mat", leafBDiff, leafBNorm, new Color(1.02f, 1.04f, 0.84f, 1f), 0.38f, 0.16f);
            Material shrubMat = CreateOrUpdateFoliageMaterial(MaterialsRoot + "/M_VegShrub.mat", shrubDiff, null, new Color(0.92f, 0.98f, 0.84f, 1f), 0.38f, 0.12f);

            var lib = new VegetationLibrary
            {
                Fir = BuildFirSpecies(barkMat, firMat),
                BroadleafA = BuildBroadleafASpecies(barkMat, leafAMat),
                BroadleafB = BuildBroadleafBSpecies(barkMat, leafBMat),
                Shrub = BuildShrubSpecies(shrubMat)
            };

            AssetDatabase.SaveAssets();
            return lib;
        }

        private static LabVegetationData.SpeciesDef BuildFirSpecies(Material barkMat, Material foliageMat)
        {
            var def = new LabVegetationData.SpeciesDef
            {
                id = "tree_fir",
                trunkMaterial = barkMat,
                foliageMaterial = foliageMat,
                castShadows = true,
                lod0MaxOrthoSize = 140f,
                lod1MaxOrthoSize = 310f,
                maxCullOrthoSize = 1050f,
                maxCullDistanceFromFocus = 3400f,
                trunkLod0 = SaveMesh("Mesh_Fir_Trunk_LOD0", BuildTrunkMesh(0.42f, 0.08f, 13.5f, 6, includeForks: false, seed: 23)),
                trunkLod1 = SaveMesh("Mesh_Fir_Trunk_LOD1", BuildTrunkMesh(0.42f, 0.11f, 13.0f, 4, includeForks: false, seed: 23)),
                trunkLod2 = SaveMesh("Mesh_Fir_Trunk_LOD2", BuildTrunkMesh(0.44f, 0.15f, 12.2f, 3, includeForks: false, seed: 23)),
                foliageLod0 = SaveMesh("Mesh_Fir_Foliage_LOD0", BuildConiferCrown(tiers: 7, baseHeight: 2.0f, totalHeight: 15.2f, baseRadius: 4.5f, cardsPerTier: 6, seed: 202)),
                foliageLod1 = SaveMesh("Mesh_Fir_Foliage_LOD1", BuildConiferCrown(tiers: 4, baseHeight: 2.2f, totalHeight: 14.8f, baseRadius: 4.6f, cardsPerTier: 4, seed: 202)),
                foliageLod2 = SaveMesh("Mesh_Fir_Foliage_LOD2", BuildSimpleCrossCluster(baseHeight: 2.0f, radius: 4.1f, height: 14.8f, seed: 202))
            };
            BuildLodPrefab(PrefabsRoot + "/PF_Tree_Fir.prefab", def);
            return def;
        }

        private static LabVegetationData.SpeciesDef BuildBroadleafASpecies(Material barkMat, Material foliageMat)
        {
            var def = new LabVegetationData.SpeciesDef
            {
                id = "tree_broadleaf_a",
                trunkMaterial = barkMat,
                foliageMaterial = foliageMat,
                castShadows = true,
                lod0MaxOrthoSize = 140f,
                lod1MaxOrthoSize = 310f,
                maxCullOrthoSize = 1050f,
                maxCullDistanceFromFocus = 3400f,
                trunkLod0 = SaveMesh("Mesh_BroadleafA_Trunk_LOD0", BuildTrunkMesh(0.48f, 0.19f, 6.2f, 6, includeForks: true, seed: 11)),
                trunkLod1 = SaveMesh("Mesh_BroadleafA_Trunk_LOD1", BuildTrunkMesh(0.48f, 0.22f, 5.8f, 4, includeForks: false, seed: 11)),
                trunkLod2 = SaveMesh("Mesh_BroadleafA_Trunk_LOD2", BuildTrunkMesh(0.50f, 0.26f, 5.5f, 3, includeForks: false, seed: 11)),
                foliageLod0 = SaveMesh("Mesh_BroadleafA_Foliage_LOD0", BuildBroadleafCrown(cardCount: 22, baseHeight: 4.2f, crownRadius: 5.4f, crownHeight: 8.6f, includeCore: true, seed: 101)),
                foliageLod1 = SaveMesh("Mesh_BroadleafA_Foliage_LOD1", BuildBroadleafCrown(cardCount: 10, baseHeight: 4.2f, crownRadius: 5.5f, crownHeight: 8.6f, includeCore: false, seed: 101)),
                foliageLod2 = SaveMesh("Mesh_BroadleafA_Foliage_LOD2", BuildSimpleCrossCluster(baseHeight: 4.2f, radius: 5.2f, height: 8.4f, seed: 101))
            };
            BuildLodPrefab(PrefabsRoot + "/PF_Tree_BroadleafA.prefab", def);
            return def;
        }

        private static LabVegetationData.SpeciesDef BuildBroadleafBSpecies(Material barkMat, Material foliageMat)
        {
            var def = new LabVegetationData.SpeciesDef
            {
                id = "tree_broadleaf_b",
                trunkMaterial = barkMat,
                foliageMaterial = foliageMat,
                castShadows = true,
                lod0MaxOrthoSize = 140f,
                lod1MaxOrthoSize = 310f,
                maxCullOrthoSize = 1050f,
                maxCullDistanceFromFocus = 3400f,
                trunkLod0 = SaveMesh("Mesh_BroadleafB_Trunk_LOD0", BuildTrunkMesh(0.38f, 0.16f, 6.0f, 6, includeForks: true, seed: 37)),
                trunkLod1 = SaveMesh("Mesh_BroadleafB_Trunk_LOD1", BuildTrunkMesh(0.38f, 0.18f, 5.6f, 4, includeForks: false, seed: 37)),
                trunkLod2 = SaveMesh("Mesh_BroadleafB_Trunk_LOD2", BuildTrunkMesh(0.40f, 0.22f, 5.4f, 3, includeForks: false, seed: 37)),
                foliageLod0 = SaveMesh("Mesh_BroadleafB_Foliage_LOD0", BuildBroadleafCrown(cardCount: 20, baseHeight: 4.0f, crownRadius: 4.8f, crownHeight: 7.8f, includeCore: true, seed: 303)),
                foliageLod1 = SaveMesh("Mesh_BroadleafB_Foliage_LOD1", BuildBroadleafCrown(cardCount: 9, baseHeight: 4.0f, crownRadius: 4.9f, crownHeight: 7.8f, includeCore: false, seed: 303)),
                foliageLod2 = SaveMesh("Mesh_BroadleafB_Foliage_LOD2", BuildSimpleCrossCluster(baseHeight: 4.0f, radius: 4.6f, height: 7.6f, seed: 303))
            };
            BuildLodPrefab(PrefabsRoot + "/PF_Tree_BroadleafB.prefab", def);
            return def;
        }

        private static LabVegetationData.SpeciesDef BuildShrubSpecies(Material shrubMat)
        {
            var def = new LabVegetationData.SpeciesDef
            {
                id = "shrub_forest",
                trunkMaterial = null,
                foliageMaterial = shrubMat,
                castShadows = true,
                lod0MaxOrthoSize = 95f,
                lod1MaxOrthoSize = 210f,
                maxCullOrthoSize = 320f,
                maxCullDistanceFromFocus = 1400f,
                foliageLod0 = SaveMesh("Mesh_ShrubForest_LOD0", BuildBroadleafCrown(cardCount: 9, baseHeight: 0.0f, crownRadius: 2.2f, crownHeight: 2.4f, includeCore: false, seed: 404)),
                foliageLod1 = SaveMesh("Mesh_ShrubForest_LOD1", BuildSimpleCrossCluster(baseHeight: 0.0f, radius: 2.1f, height: 2.3f, seed: 404)),
                foliageLod2 = null
            };
            BuildLodPrefab(PrefabsRoot + "/PF_Shrub_Forest.prefab", def);
            return def;
        }

        /// <summary>
        /// Crops the best real pine twig clusters from Poly Haven fir_tree_01_twig (ignoring the bark strip),
        /// composites a lush fanned conifer bough, applies alpha color bleeding, and saves RGBA + Normal.
        /// </summary>
        private static void BakeFirTwigCard(out Texture2D outDiff, out Texture2D outNorm)
        {
            string diffOut = $"{TexturesRoot}/Veg_FirTwig_RGBA.png";
            string normOut = $"{TexturesRoot}/Veg_FirTwig_Norm.png";

            Texture2D srcD = LoadDiskPng($"{FoliageSrcRoot}/fir_tree_01_twig_diff_1k.png", srgb: true);
            Texture2D srcA = LoadDiskPng($"{FoliageSrcRoot}/fir_tree_01_twig_alpha_1k.png", srgb: false);
            Texture2D srcN = LoadDiskPng($"{FoliageSrcRoot}/fir_tree_01_twig_nor_gl_1k.png", srgb: false);

            int sw = srcD.width;
            int sh = srcD.height;
            Color32[] sd = srcD.GetPixels32();
            Color32[] sa = srcA.GetPixels32();
            Color32[] sn = srcN.GetPixels32();

            // Coordinates in Unity bottom-up pixel space verified from fir_tree_01_twig_diff_1k.png:
            // Large central-lower twig & upper-right twig (avoiding left bark strip u < 0.25)
            int outSize = 512;
            var dstD = new Color32[outSize * outSize];
            var dstN = new Color32[outSize * outSize];
            InitFlatNormal(dstN);

            var mainTwig = new AtlasSprite((int)(sw * 0.27f), (int)(sh * 0.21f), (int)(sw * 0.40f), (int)(sh * 0.40f));
            var sideTwig = new AtlasSprite((int)(sw * 0.62f), (int)(sh * 0.62f), (int)(sw * 0.37f), (int)(sh * 0.37f));
            var lowRightTwig = new AtlasSprite((int)(sw * 0.61f), (int)(sh * 0.16f), (int)(sw * 0.37f), (int)(sh * 0.38f));

            // Fan real photogrammetric twigs from bottom-center (0.5, 0.04) outward
            BlitSprite(dstD, dstN, outSize, sd, sa, sn, sw, sh, mainTwig, 0.50f, 0.50f, 0.88f, 0f, alphaBoost: 1.15f);
            BlitSprite(dstD, dstN, outSize, sd, sa, sn, sw, sh, sideTwig, 0.28f, 0.48f, 0.68f, 34f, alphaBoost: 1.15f);
            BlitSprite(dstD, dstN, outSize, sd, sa, sn, sw, sh, lowRightTwig, 0.72f, 0.48f, 0.68f, -34f, alphaBoost: 1.15f);
            BlitSprite(dstD, dstN, outSize, sd, sa, sn, sw, sh, sideTwig, 0.50f, 0.64f, 0.62f, 0f, alphaBoost: 1.2f);
            BlitSprite(dstD, dstN, outSize, sd, sa, sn, sw, sh, lowRightTwig, 0.34f, 0.30f, 0.56f, 52f, alphaBoost: 1.15f);
            BlitSprite(dstD, dstN, outSize, sd, sa, sn, sw, sh, sideTwig, 0.66f, 0.30f, 0.56f, -52f, alphaBoost: 1.15f);

            DilateAlphaColors(dstD, outSize, passes: 8);
            SaveTex(diffOut, dstD, outSize, isSrgb: true);
            SaveTex(normOut, dstN, outSize, isSrgb: false);

            Object.DestroyImmediate(srcD);
            Object.DestroyImmediate(srcA);
            Object.DestroyImmediate(srcN);

            ConfigureTexture(diffOut, false, true, TextureWrapMode.Clamp, true);
            ConfigureTexture(normOut, true, false, TextureWrapMode.Clamp, false);
            outDiff = AssetDatabase.LoadAssetAtPath<Texture2D>(diffOut);
            outNorm = AssetDatabase.LoadAssetAtPath<Texture2D>(normOut);
        }

        /// <summary>
        /// Builds a lush deciduous leaf-cluster bouquet from Poly Haven tree_small_02 real leaves & sprig.
        /// </summary>
        private static void BakeBroadleafACard(out Texture2D outDiff, out Texture2D outNorm)
        {
            string diffOut = $"{TexturesRoot}/Veg_BroadleafA_RGBA.png";
            string normOut = $"{TexturesRoot}/Veg_BroadleafA_Norm.png";

            Texture2D srcD = LoadDiskPng($"{FoliageSrcRoot}/tree_small_02_leaves_diff_1k.png", srgb: true);
            Texture2D srcA = LoadDiskPng($"{FoliageSrcRoot}/tree_small_02_leaves_alpha_1k.png", srgb: false);
            Texture2D srcN = LoadDiskPng($"{FoliageSrcRoot}/tree_small_02_leaves_nor_gl_1k.png", srgb: false);

            int sw = srcD.width;
            int sh = srcD.height;
            Color32[] sd = srcD.GetPixels32();
            Color32[] sa = srcA.GetPixels32();
            Color32[] sn = srcN.GetPixels32();

            int outSize = 512;
            var dstD = new Color32[outSize * outSize];
            var dstN = new Color32[outSize * outSize];
            InitFlatNormal(dstN);

            // Real multi-leaf sprig on right half of tree_small_02_leaves_diff_1k.png (bottom-up Y)
            var mainSprig = new AtlasSprite((int)(sw * 0.54f), (int)(sh * 0.30f), (int)(sw * 0.33f), (int)(sh * 0.68f));
            var leaves = new[]
            {
                new AtlasSprite((int)(sw * 0.03f), (int)(sh * 0.84f), (int)(sw * 0.21f), (int)(sh * 0.13f)),
                new AtlasSprite((int)(sw * 0.01f), (int)(sh * 0.70f), (int)(sw * 0.22f), (int)(sh * 0.13f)),
                new AtlasSprite((int)(sw * 0.04f), (int)(sh * 0.56f), (int)(sw * 0.21f), (int)(sh * 0.13f)),
                new AtlasSprite((int)(sw * 0.03f), (int)(sh * 0.28f), (int)(sw * 0.22f), (int)(sh * 0.14f)),
                new AtlasSprite((int)(sw * 0.24f), (int)(sh * 0.44f), (int)(sw * 0.20f), (int)(sh * 0.13f))
            };

            var rng = new System.Random(1001);
            // Core dense ring of sprigs forming a rich real canopy silhouette
            BlitSprite(dstD, dstN, outSize, sd, sa, sn, sw, sh, mainSprig, 0.50f, 0.50f, 0.78f, 0f, alphaBoost: 1.0f);
            BlitSprite(dstD, dstN, outSize, sd, sa, sn, sw, sh, mainSprig, 0.31f, 0.48f, 0.70f, 38f, alphaBoost: 1.0f);
            BlitSprite(dstD, dstN, outSize, sd, sa, sn, sw, sh, mainSprig, 0.69f, 0.48f, 0.70f, -38f, alphaBoost: 1.0f);
            BlitSprite(dstD, dstN, outSize, sd, sa, sn, sw, sh, mainSprig, 0.38f, 0.34f, 0.58f, 72f, alphaBoost: 1.0f);
            BlitSprite(dstD, dstN, outSize, sd, sa, sn, sw, sh, mainSprig, 0.62f, 0.34f, 0.58f, -72f, alphaBoost: 1.0f);

            // Fill inner & outer perimeter with individual real photogrammetric leaves
            for (int i = 0; i < 42; i++)
            {
                float r = Mathf.Sqrt((float)rng.NextDouble()) * 0.36f;
                float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                float cx = 0.5f + Mathf.Cos(a) * r;
                float cy = 0.5f + Mathf.Sin(a) * r;
                float scale = Mathf.Lerp(0.18f, 0.28f, (float)rng.NextDouble());
                float rot = (float)rng.NextDouble() * 360f;
                var leaf = leaves[i % leaves.Length];
                float shade = Mathf.Lerp(0.76f, 1.08f, (cy - 0.12f) / 0.76f);
                BlitSprite(dstD, dstN, outSize, sd, sa, sn, sw, sh, leaf, cx, cy, scale, rot, alphaBoost: 1.0f, tintMult: shade);
            }

            DilateAlphaColors(dstD, outSize, passes: 8);
            SaveTex(diffOut, dstD, outSize, isSrgb: true);
            SaveTex(normOut, dstN, outSize, isSrgb: false);

            Object.DestroyImmediate(srcD);
            Object.DestroyImmediate(srcA);
            Object.DestroyImmediate(srcN);

            ConfigureTexture(diffOut, false, true, TextureWrapMode.Clamp, true);
            ConfigureTexture(normOut, true, false, TextureWrapMode.Clamp, false);
            outDiff = AssetDatabase.LoadAssetAtPath<Texture2D>(diffOut);
            outNorm = AssetDatabase.LoadAssetAtPath<Texture2D>(normOut);
        }

        /// <summary>
        /// Builds a lush warmer-olive broadleaf bouquet from the 8 real scanned leaves of Poly Haven island_tree_01.
        /// </summary>
        private static void BakeBroadleafBCard(out Texture2D outDiff, out Texture2D outNorm)
        {
            string diffOut = $"{TexturesRoot}/Veg_BroadleafB_RGBA.png";
            string normOut = $"{TexturesRoot}/Veg_BroadleafB_Norm.png";

            Texture2D srcD = LoadDiskPng($"{FoliageSrcRoot}/island_tree_01_leaves_diff_1k.png", srgb: true);
            Texture2D srcA = LoadDiskPng($"{FoliageSrcRoot}/island_tree_01_leaves_alpha_1k.png", srgb: false);
            Texture2D srcN = LoadDiskPng($"{FoliageSrcRoot}/island_tree_01_leaves_nor_gl_1k.png", srgb: false);

            int sw = srcD.width;
            int sh = srcD.height;
            Color32[] sd = srcD.GetPixels32();
            Color32[] sa = srcA.GetPixels32();
            Color32[] sn = srcN.GetPixels32();

            int outSize = 512;
            var dstD = new Color32[outSize * outSize];
            var dstN = new Color32[outSize * outSize];
            InitFlatNormal(dstN);

            // Top row (5 leaves) & bottom row (3 leaves) in bottom-up Unity UV coordinates
            var leaves = new[]
            {
                new AtlasSprite((int)(sw * 0.01f), (int)(sh * 0.56f), (int)(sw * 0.14f), (int)(sh * 0.42f)),
                new AtlasSprite((int)(sw * 0.16f), (int)(sh * 0.58f), (int)(sw * 0.19f), (int)(sh * 0.40f)),
                new AtlasSprite((int)(sw * 0.35f), (int)(sh * 0.60f), (int)(sw * 0.14f), (int)(sh * 0.38f)),
                new AtlasSprite((int)(sw * 0.50f), (int)(sh * 0.61f), (int)(sw * 0.16f), (int)(sh * 0.37f)),
                new AtlasSprite((int)(sw * 0.68f), (int)(sh * 0.56f), (int)(sw * 0.15f), (int)(sh * 0.42f)),
                new AtlasSprite((int)(sw * 0.01f), (int)(sh * 0.01f), (int)(sw * 0.18f), (int)(sh * 0.38f)),
                new AtlasSprite((int)(sw * 0.20f), (int)(sh * 0.01f), (int)(sw * 0.17f), (int)(sh * 0.43f)),
                new AtlasSprite((int)(sw * 0.41f), (int)(sh * 0.01f), (int)(sw * 0.17f), (int)(sh * 0.42f))
            };

            var rng = new System.Random(2002);
            for (int i = 0; i < 64; i++)
            {
                float r = Mathf.Sqrt((float)rng.NextDouble()) * 0.38f;
                float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                float cx = 0.5f + Mathf.Cos(a) * r;
                float cy = 0.5f + Mathf.Sin(a) * r;
                float scale = Mathf.Lerp(0.24f, 0.36f, (float)rng.NextDouble());
                float rot = Mathf.Atan2(cy - 0.5f, cx - 0.5f) * Mathf.Rad2Deg - 90f + ((float)rng.NextDouble() - 0.5f) * 55f;
                float shade = Mathf.Lerp(0.68f, 1.12f, Mathf.Clamp01(0.35f + r * 0.9f + (cy - 0.5f) * 0.5f));
                BlitSprite(dstD, dstN, outSize, sd, sa, sn, sw, sh, leaves[i % leaves.Length], cx, cy, scale, rot, alphaBoost: 1.0f, tintMult: shade);
            }

            DilateAlphaColors(dstD, outSize, passes: 8);
            SaveTex(diffOut, dstD, outSize, isSrgb: true);
            SaveTex(normOut, dstN, outSize, isSrgb: false);

            Object.DestroyImmediate(srcD);
            Object.DestroyImmediate(srcA);
            Object.DestroyImmediate(srcN);

            ConfigureTexture(diffOut, false, true, TextureWrapMode.Clamp, true);
            ConfigureTexture(normOut, true, false, TextureWrapMode.Clamp, false);
            outDiff = AssetDatabase.LoadAssetAtPath<Texture2D>(diffOut);
            outNorm = AssetDatabase.LoadAssetAtPath<Texture2D>(normOut);
        }

        /// <summary>
        /// Builds a dense forest-shrub cluster card from Poly Haven shrub_02 real serrated leaves.
        /// </summary>
        private static void BakeShrubCard(out Texture2D outDiff)
        {
            string diffOut = $"{TexturesRoot}/Veg_Shrub_RGBA.png";

            Texture2D srcD = LoadDiskPng($"{FoliageSrcRoot}/shrub_02_diff_1k.jpg", srgb: true);
            Texture2D srcA = LoadDiskPng($"{FoliageSrcRoot}/shrub_02_alpha_1k.png", srgb: false);

            int sw = srcD.width;
            int sh = srcD.height;
            Color32[] sd = srcD.GetPixels32();
            Color32[] sa = srcA.GetPixels32();

            int outSize = 512;
            var dstD = new Color32[outSize * outSize];

            // Main serrated leaves verified in shrub_02_diff_1k.jpg (bottom-up pixel space)
            var leaves = new[]
            {
                new AtlasSprite((int)(sw * 0.16f), (int)(sh * 0.12f), (int)(sw * 0.16f), (int)(sh * 0.59f)),
                new AtlasSprite((int)(sw * 0.50f), (int)(sh * 0.13f), (int)(sw * 0.14f), (int)(sh * 0.57f)),
                new AtlasSprite((int)(sw * 0.66f), (int)(sh * 0.15f), (int)(sw * 0.15f), (int)(sh * 0.46f)),
                new AtlasSprite((int)(sw * 0.81f), (int)(sh * 0.15f), (int)(sw * 0.15f), (int)(sh * 0.47f))
            };

            var rng = new System.Random(3003);
            for (int i = 0; i < 68; i++)
            {
                float r = Mathf.Sqrt((float)rng.NextDouble()) * 0.38f;
                float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                float cx = 0.5f + Mathf.Cos(a) * r;
                float cy = 0.48f + Mathf.Sin(a) * r * 0.86f;
                float scale = Mathf.Lerp(0.28f, 0.42f, (float)rng.NextDouble());
                float rot = Mathf.Atan2(cy - 0.12f, cx - 0.5f) * Mathf.Rad2Deg - 90f + ((float)rng.NextDouble() - 0.5f) * 65f;
                float shade = Mathf.Lerp(0.66f, 1.12f, cy);
                BlitSprite(dstD, null, outSize, sd, sa, null, sw, sh, leaves[i % leaves.Length], cx, cy, scale, rot, alphaBoost: 1.0f, tintMult: shade);
            }

            DilateAlphaColors(dstD, outSize, passes: 8);
            SaveTex(diffOut, dstD, outSize, isSrgb: true);

            Object.DestroyImmediate(srcD);
            Object.DestroyImmediate(srcA);

            ConfigureTexture(diffOut, false, true, TextureWrapMode.Clamp, true);
            outDiff = AssetDatabase.LoadAssetAtPath<Texture2D>(diffOut);
        }

        private static void BlitSprite(
            Color32[] dstD,
            Color32[] dstN,
            int dstSize,
            Color32[] srcD,
            Color32[] srcA,
            Color32[] srcN,
            int srcW,
            int srcH,
            AtlasSprite sprite,
            float centerX,
            float centerY,
            float heightFrac,
            float rotationDeg,
            float alphaBoost = 1.0f,
            float tintMult = 1.0f)
        {
            float aspect = sprite.W / (float)Mathf.Max(1, sprite.H);
            float outH = heightFrac * dstSize;
            float outW = outH * aspect;

            float cx = centerX * dstSize;
            float cy = centerY * dstSize;
            float rad = -rotationDeg * Mathf.Deg2Rad;
            float cosR = Mathf.Cos(rad);
            float sinR = Mathf.Sin(rad);

            int boundR = Mathf.CeilToInt(Mathf.Sqrt(outW * outW + outH * outH) * 0.5f) + 2;
            int x0 = Mathf.Max(0, Mathf.FloorToInt(cx - boundR));
            int x1 = Mathf.Min(dstSize - 1, Mathf.CeilToInt(cx + boundR));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(cy - boundR));
            int y1 = Mathf.Min(dstSize - 1, Mathf.CeilToInt(cy + boundR));

            for (int y = y0; y <= y1; y++)
            {
                float dy = y - cy;
                for (int x = x0; x <= x1; x++)
                {
                    float dx = x - cx;
                    float lx = dx * cosR - dy * sinR;
                    float ly = dx * sinR + dy * cosR;

                    float u = lx / outW + 0.5f;
                    float v = ly / outH + 0.5f;
                    if (u < 0f || u > 1f || v < 0f || v > 1f) continue;

                    int sx = Mathf.Clamp(sprite.X + Mathf.RoundToInt(u * (sprite.W - 1)), 0, srcW - 1);
                    int sy = Mathf.Clamp(sprite.Y + Mathf.RoundToInt(v * (sprite.H - 1)), 0, srcH - 1);
                    int si = sy * srcW + sx;

                    float alpha = Mathf.Clamp01((srcA[si].r / 255f) * alphaBoost);
                    if (alpha < 0.08f) continue;

                    int di = y * dstSize + x;
                    Color32 sc = srcD[si];
                    float sr = Mathf.Clamp01((sc.r / 255f) * tintMult);
                    float sg = Mathf.Clamp01((sc.g / 255f) * tintMult);
                    float sb = Mathf.Clamp01((sc.b / 255f) * tintMult);

                    float prevA = dstD[di].a / 255f;
                    if (alpha >= 0.48f || prevA < 0.08f)
                    {
                        byte outA = (byte)Mathf.RoundToInt(Mathf.Max(prevA, alpha) * 255f);
                        dstD[di] = new Color32(
                            (byte)Mathf.RoundToInt(sr * 255f),
                            (byte)Mathf.RoundToInt(sg * 255f),
                            (byte)Mathf.RoundToInt(sb * 255f),
                            outA
                        );
                        if (dstN != null && srcN != null)
                        {
                            dstN[di] = srcN[si];
                        }
                    }
                }
            }
        }

        private static void DilateAlphaColors(Color32[] pixels, int size, int passes)
        {
            var temp = new Color32[pixels.Length];
            for (int p = 0; p < passes; p++)
            {
                System.Array.Copy(pixels, temp, pixels.Length);
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        int idx = y * size + x;
                        if (pixels[idx].a > 20) continue;

                        int sumR = 0, sumG = 0, sumB = 0, cnt = 0;
                        for (int oy = -1; oy <= 1; oy++)
                        {
                            int ny = y + oy;
                            if (ny < 0 || ny >= size) continue;
                            for (int ox = -1; ox <= 1; ox++)
                            {
                                int nx = x + ox;
                                if (nx < 0 || nx >= size) continue;
                                Color32 n = pixels[ny * size + nx];
                                if (n.a > 20)
                                {
                                    sumR += n.r; sumG += n.g; sumB += n.b; cnt++;
                                }
                            }
                        }

                        if (cnt > 0)
                        {
                            temp[idx] = new Color32((byte)(sumR / cnt), (byte)(sumG / cnt), (byte)(sumB / cnt), 0);
                        }
                    }
                }
                System.Array.Copy(temp, pixels, pixels.Length);
            }
        }

        private static void InitFlatNormal(Color32[] dstN)
        {
            var flat = new Color32(128, 128, 255, 255);
            for (int i = 0; i < dstN.Length; i++) dstN[i] = flat;
        }

        private static void BuildLodPrefab(string prefabPath, LabVegetationData.SpeciesDef def)
        {
            var root = new GameObject(Path.GetFileNameWithoutExtension(prefabPath));
            var lodGroup = root.AddComponent<LODGroup>();
            var lods = new List<LOD>();

            Renderer[] lod0 = CreateLodChild(root.transform, "LOD0", def.trunkLod0, def.trunkMaterial, def.foliageLod0, def.foliageMaterial, def.castShadows);
            if (lod0.Length > 0) lods.Add(new LOD(def.foliageLod1 != null ? 0.40f : 0.06f, lod0));

            if (def.foliageLod1 != null)
            {
                Renderer[] lod1 = CreateLodChild(root.transform, "LOD1", def.trunkLod1, def.trunkMaterial, def.foliageLod1, def.foliageMaterial, def.castShadows);
                lods.Add(new LOD(def.foliageLod2 != null ? 0.16f : 0.04f, lod1));
            }

            if (def.foliageLod2 != null)
            {
                Renderer[] lod2 = CreateLodChild(root.transform, "LOD2", def.trunkLod2, def.trunkMaterial, def.foliageLod2, def.foliageMaterial, def.castShadows);
                lods.Add(new LOD(0.02f, lod2));
            }

            lodGroup.SetLODs(lods.ToArray());
            lodGroup.RecalculateBounds();
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
        }

        private static Renderer[] CreateLodChild(
            Transform parent, string lodName, Mesh trunkMesh, Material trunkMat, Mesh foliageMesh, Material foliageMat, bool castShadows)
        {
            var renderers = new List<Renderer>(2);
            if (trunkMesh != null && trunkMat != null)
                renderers.Add(AddPart(parent, lodName + "_Trunk", trunkMesh, trunkMat, castShadows));
            if (foliageMesh != null && foliageMat != null)
                renderers.Add(AddPart(parent, lodName + "_Foliage", foliageMesh, foliageMat, castShadows));
            return renderers.ToArray();
        }

        private static MeshRenderer AddPart(Transform parent, string name, Mesh mesh, Material mat, bool castShadows)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            mr.receiveShadows = true;
            return mr;
        }

        private static Mesh BuildTrunkMesh(float baseRadius, float topRadius, float height, int sides, bool includeForks, int seed)
        {
            var rng = new System.Random(seed);
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            AddTaperedCylinder(verts, norms, uvs, tris, Vector3.zero, new Vector3(0f, height, 0f), baseRadius, topRadius, sides);

            if (includeForks)
            {
                float startY = height * 0.50f;
                for (int i = 0; i < 4; i++)
                {
                    float ang = (i / 4f) * Mathf.PI * 2f + (float)rng.NextDouble() * 0.45f;
                    float len = height * (0.38f + (float)rng.NextDouble() * 0.16f);
                    Vector3 a = new Vector3(0f, startY + (float)rng.NextDouble() * 0.7f, 0f);
                    Vector3 b = a + new Vector3(Mathf.Cos(ang) * len * 0.78f, len * 0.78f, Mathf.Sin(ang) * len * 0.78f);
                    AddTaperedCylinder(verts, norms, uvs, tris, a, b, topRadius * 0.9f, topRadius * 0.35f, 4);
                }
            }

            var mesh = new Mesh();
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void AddTaperedCylinder(
            List<Vector3> verts, List<Vector3> norms, List<Vector2> uvs, List<int> tris,
            Vector3 bottom, Vector3 top, float rBottom, float rTop, int sides)
        {
            Vector3 axis = (top - bottom).normalized;
            Vector3 refVec = Mathf.Abs(Vector3.Dot(axis, Vector3.right)) < 0.9f ? Vector3.right : Vector3.forward;
            Vector3 tangent = Vector3.Cross(axis, refVec).normalized;
            Vector3 bitangent = Vector3.Cross(axis, tangent).normalized;

            int baseIdx = verts.Count;
            for (int i = 0; i <= sides; i++)
            {
                float u = i / (float)sides;
                float a = u * Mathf.PI * 2f;
                Vector3 dir = tangent * Mathf.Cos(a) + bitangent * Mathf.Sin(a);

                verts.Add(bottom + dir * rBottom); norms.Add(dir); uvs.Add(new Vector2(u, 0f));
                verts.Add(top + dir * rTop); norms.Add(dir); uvs.Add(new Vector2(u, 2.5f));
            }

            for (int i = 0; i < sides; i++)
            {
                int i0 = baseIdx + i * 2;
                tris.Add(i0); tris.Add(i0 + 1); tris.Add(i0 + 2);
                tris.Add(i0 + 2); tris.Add(i0 + 1); tris.Add(i0 + 3);
            }
        }

        private static Mesh BuildBroadleafCrown(int cardCount, float baseHeight, float crownRadius, float crownHeight, bool includeCore, int seed)
        {
            var rng = new System.Random(seed);
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            Vector3 crownCenter = new Vector3(0f, baseHeight + crownHeight * 0.50f, 0f);

            if (includeCore)
            {
                for (int c = 0; c < 4; c++)
                {
                    Quaternion q = Quaternion.Euler(18f * (c % 2 == 0 ? 1 : -1), c * 45f, 0f);
                    AddFoliageCard(verts, norms, uvs, tris, crownCenter, q, crownRadius * 1.48f, crownHeight * 0.90f, 0.38f, crownCenter);
                }
            }

            for (int i = 0; i < cardCount; i++)
            {
                float t = i / (float)cardCount;
                float golden = i * 2.399963f;
                float elev = Mathf.Lerp(-0.38f, 0.88f, t);
                float ringR = Mathf.Sqrt(Mathf.Clamp01(1f - elev * elev * 0.68f)) * crownRadius * (0.42f + (float)rng.NextDouble() * 0.34f);

                Vector3 pos = crownCenter + new Vector3(
                    Mathf.Cos(golden) * ringR,
                    elev * crownHeight * 0.44f,
                    Mathf.Sin(golden) * ringR
                );

                Vector3 outward = (pos - crownCenter).normalized;
                if (outward.sqrMagnitude < 0.01f) outward = Vector3.up;

                Quaternion rot = Quaternion.LookRotation(outward, Vector3.up) *
                                 Quaternion.Euler(
                                     -22f + (float)rng.NextDouble() * 44f,
                                     -24f + (float)rng.NextDouble() * 48f,
                                     (float)rng.NextDouble() * 360f
                                 );

                float cardW = crownRadius * (0.95f + (float)rng.NextDouble() * 0.38f);
                float cardH = crownHeight * (0.52f + (float)rng.NextDouble() * 0.24f);
                AddFoliageCard(verts, norms, uvs, tris, pos, rot, cardW, cardH, 0.30f, crownCenter);
            }

            var mesh = new Mesh();
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh BuildConiferCrown(int tiers, float baseHeight, float totalHeight, float baseRadius, int cardsPerTier, int seed)
        {
            var rng = new System.Random(seed);
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            Vector3 center = new Vector3(0f, baseHeight + totalHeight * 0.36f, 0f);

            for (int t = 0; t < tiers; t++)
            {
                float frac = tiers == 1 ? 0.5f : t / (float)(tiers - 1);
                float tierY = baseHeight + frac * (totalHeight - baseHeight) * 0.88f;
                float tierR = Mathf.Lerp(baseRadius, baseRadius * 0.24f, Mathf.Pow(frac, 0.92f));
                float droop = Mathf.Lerp(26f, 12f, frac);

                for (int c = 0; c < cardsPerTier; c++)
                {
                    float ang = (c / (float)cardsPerTier) * Mathf.PI * 2f + frac * 1.15f + (float)rng.NextDouble() * 0.28f;
                    Vector3 radial = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
                    Vector3 pos = new Vector3(radial.x * tierR * 0.44f, tierY, radial.z * tierR * 0.44f);

                    Quaternion rot = Quaternion.LookRotation(radial, Vector3.up) *
                                     Quaternion.Euler(droop + 62f, 0f, (float)(rng.NextDouble() * 16.0 - 8.0));

                    float w = tierR * 1.65f;
                    float h = tierR * 1.65f;
                    AddFoliageCard(verts, norms, uvs, tris, pos, rot, w, h, 0.28f, center);
                }
            }

            Vector3 apex = new Vector3(0f, totalHeight - 0.9f, 0f);
            for (int i = 0; i < 3; i++)
            {
                AddFoliageCard(verts, norms, uvs, tris, apex, Quaternion.Euler(0f, i * 60f, 0f), baseRadius * 0.65f, 3.2f, 0.1f, center);
            }

            var mesh = new Mesh();
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh BuildSimpleCrossCluster(float baseHeight, float radius, float height, int seed)
        {
            var rng = new System.Random(seed);
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            Vector3 center = new Vector3(0f, baseHeight + height * 0.50f, 0f);
            for (int i = 0; i < 3; i++)
            {
                float yaw = i * 60f + (float)rng.NextDouble() * 10f;
                AddFoliageCard(verts, norms, uvs, tris, center, Quaternion.Euler(0f, yaw, 0f), radius * 2.0f, height * 1.04f, 0.16f, center);
            }
            AddFoliageCard(verts, norms, uvs, tris, center + new Vector3(0f, height * 0.18f, 0f), Quaternion.Euler(90f, 22f, 0f), radius * 1.75f, radius * 1.75f, 0.14f, center);

            var mesh = new Mesh();
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void AddFoliageCard(
            List<Vector3> verts, List<Vector3> norms, List<Vector2> uvs, List<int> tris,
            Vector3 center, Quaternion rotation, float width, float height, float bendAmount, Vector3 sphericalOrigin)
        {
            float hw = width * 0.5f;
            float hh = height * 0.5f;

            Vector3[] localPos =
            {
                new Vector3(-hw, -hh, bendAmount),
                new Vector3(0f,  -hh, -bendAmount * 0.4f),
                new Vector3(hw,  -hh, bendAmount),
                new Vector3(-hw, hh,  bendAmount),
                new Vector3(0f,  hh,  -bendAmount * 0.4f),
                new Vector3(hw,  hh,  bendAmount)
            };

            Vector2[] cardUv =
            {
                new Vector2(0f, 0f), new Vector2(0.5f, 0f), new Vector2(1f, 0f),
                new Vector2(0f, 1f), new Vector2(0.5f, 1f), new Vector2(1f, 1f)
            };

            int baseIdx = verts.Count;
            for (int i = 0; i < 6; i++)
            {
                Vector3 wp = center + rotation * localPos[i];
                verts.Add(wp);
                Vector3 n = wp - sphericalOrigin;
                n.y += 0.55f;
                norms.Add(n.sqrMagnitude > 0.0001f ? n.normalized : Vector3.up);
                uvs.Add(cardUv[i]);
            }

            tris.Add(baseIdx + 0); tris.Add(baseIdx + 3); tris.Add(baseIdx + 1);
            tris.Add(baseIdx + 1); tris.Add(baseIdx + 3); tris.Add(baseIdx + 4);
            tris.Add(baseIdx + 1); tris.Add(baseIdx + 4); tris.Add(baseIdx + 2);
            tris.Add(baseIdx + 2); tris.Add(baseIdx + 4); tris.Add(baseIdx + 5);
        }

        private static Texture2D LoadDiskPng(string diskPath, bool srgb)
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false, !srgb);
            tex.LoadImage(File.ReadAllBytes(diskPath));
            return tex;
        }

        private static void SaveTex(string assetPath, Color32[] pixels, int size, bool isSrgb)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false, !isSrgb);
            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            File.WriteAllBytes(assetPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
        }

        private static void ConfigureTexture(string path, bool isNormalMap, bool isSrgb, TextureWrapMode wrap, bool alphaIsTransparency)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return;

            bool dirty = false;
            TextureImporterType desiredType = isNormalMap ? TextureImporterType.NormalMap : TextureImporterType.Default;
            if (importer.textureType != desiredType) { importer.textureType = desiredType; dirty = true; }
            if (importer.sRGBTexture != isSrgb) { importer.sRGBTexture = isSrgb; dirty = true; }
            if (importer.wrapMode != wrap) { importer.wrapMode = wrap; dirty = true; }
            if (importer.alphaIsTransparency != alphaIsTransparency) { importer.alphaIsTransparency = alphaIsTransparency; dirty = true; }
            if (importer.filterMode != FilterMode.Trilinear) { importer.filterMode = FilterMode.Trilinear; dirty = true; }
            if (importer.anisoLevel != 4) { importer.anisoLevel = 4; dirty = true; }
            if (dirty) importer.SaveAndReimport();
        }

        private static Material CreateOrUpdateBarkMaterial(string path, Texture2D barkDiff, Texture2D barkNorm)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, path); }
            mat.shader = shader;
            mat.SetTexture("_BaseMap", barkDiff);
            mat.SetColor("_BaseColor", new Color(0.95f, 0.92f, 0.88f, 1f));
            mat.SetFloat("_Metallic", 0f);
            mat.SetFloat("_Smoothness", 0.08f);
            mat.SetFloat("_EnvironmentReflections", 0.1f);
            if (barkNorm != null)
            {
                mat.SetTexture("_BumpMap", barkNorm);
                mat.SetFloat("_BumpScale", 0.9f);
                mat.EnableKeyword("_NORMALMAP");
            }
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateOrUpdateFoliageMaterial(string path, Texture2D diff, Texture2D norm, Color tint, float cutoff, float smoothness)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, path); }
            mat.shader = shader;
            mat.SetTexture("_BaseMap", diff);
            mat.SetColor("_BaseColor", tint);
            mat.SetFloat("_Metallic", 0f);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_EnvironmentReflections", 0.18f);
            mat.SetFloat("_AlphaClip", 1f);
            mat.SetFloat("_Cutoff", cutoff);
            mat.SetFloat("_Cull", 0f);
            mat.SetOverrideTag("RenderType", "TransparentCutout");
            mat.renderQueue = (int)RenderQueue.AlphaTest;
            mat.EnableKeyword("_ALPHATEST_ON");

            if (norm != null)
            {
                mat.SetTexture("_BumpMap", norm);
                mat.SetFloat("_BumpScale", 0.72f);
                mat.EnableKeyword("_NORMALMAP");
            }
            else
            {
                mat.SetTexture("_BumpMap", null);
                mat.DisableKeyword("_NORMALMAP");
            }

            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Mesh SaveMesh(string name, Mesh source)
        {
            source.name = name;
            return LabMeshPrimitives.SaveOrUpdateMeshAsset($"{MeshesRoot}/{name}.asset", source);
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
