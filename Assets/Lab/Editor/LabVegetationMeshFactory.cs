using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace AirportDominion.Lab.Editor
{
    /// <summary>
    /// Procedurally generates clean botanical alpha-cutout textures, GPU-instanced URP Lit materials,
    /// multi-LOD meshes (trunk + foliage cards/clusters), and 5 substitutable LODGroup prefabs.
    /// </summary>
    public static class LabVegetationMeshFactory
    {
        private const string TexturesRoot = "Assets/Lab/Generated/Textures";
        private const string MaterialsRoot = "Assets/Lab/Generated/Materials";
        private const string MeshesRoot = "Assets/Lab/Generated/Meshes/Vegetation";
        private const string PrefabsRoot = "Assets/Lab/Prefabs/Vegetation";

        public sealed class VegetationLibrary
        {
            public LabVegetationData.SpeciesDef Broadleaf;
            public LabVegetationData.SpeciesDef Conifer;
            public LabVegetationData.SpeciesDef Slender;
            public LabVegetationData.SpeciesDef Shrub;
            public LabVegetationData.SpeciesDef GrassTuft;

            public LabVegetationData.SpeciesDef[] ToArray()
            {
                return new[] { Broadleaf, Conifer, Slender, Shrub, GrassTuft };
            }
        }

        public static VegetationLibrary EnsureVegetationLibrary()
        {
            EnsureFolder(TexturesRoot);
            EnsureFolder(MaterialsRoot);
            EnsureFolder(MeshesRoot);
            EnsureFolder(PrefabsRoot);

            Texture2D barkTex = EnsureBarkTexture();
            Texture2D broadleafTex = EnsureBroadleafTexture();
            Texture2D coniferTex = EnsureConiferTexture();
            Texture2D shrubTex = EnsureShrubTexture();
            Texture2D grassTex = EnsureGrassTuftTexture();

            Material barkMat = CreateOrUpdateBarkMaterial(MaterialsRoot + "/M_VegBark.mat", barkTex);
            Material broadleafMat = CreateOrUpdateFoliageMaterial(
                MaterialsRoot + "/M_VegBroadleaf.mat",
                broadleafTex,
                new Color(0.86f, 0.90f, 0.80f, 1f),
                0.42f
            );
            Material coniferMat = CreateOrUpdateFoliageMaterial(
                MaterialsRoot + "/M_VegConifer.mat",
                coniferTex,
                new Color(0.80f, 0.88f, 0.82f, 1f),
                0.40f
            );
            Material slenderMat = CreateOrUpdateFoliageMaterial(
                MaterialsRoot + "/M_VegSlender.mat",
                broadleafTex,
                new Color(0.95f, 0.96f, 0.78f, 1f),
                0.44f
            );
            Material shrubMat = CreateOrUpdateFoliageMaterial(
                MaterialsRoot + "/M_VegShrub.mat",
                shrubTex,
                new Color(0.86f, 0.90f, 0.78f, 1f),
                0.42f
            );
            Material grassMat = CreateOrUpdateFoliageMaterial(
                MaterialsRoot + "/M_VegGrassTuft.mat",
                grassTex,
                new Color(0.90f, 0.93f, 0.76f, 1f),
                0.38f
            );

            var lib = new VegetationLibrary
            {
                Broadleaf = BuildBroadleafSpecies(barkMat, broadleafMat),
                Conifer = BuildConiferSpecies(barkMat, coniferMat),
                Slender = BuildSlenderSpecies(barkMat, slenderMat),
                Shrub = BuildShrubSpecies(shrubMat),
                GrassTuft = BuildGrassTuftSpecies(grassMat)
            };

            AssetDatabase.SaveAssets();
            return lib;
        }

        private static LabVegetationData.SpeciesDef BuildBroadleafSpecies(Material barkMat, Material foliageMat)
        {
            var def = new LabVegetationData.SpeciesDef
            {
                id = "tree_broadleaf",
                trunkMaterial = barkMat,
                foliageMaterial = foliageMat,
                castShadows = true,
                lod0MaxOrthoSize = 115f,
                lod1MaxOrthoSize = 310f,
                maxCullOrthoSize = 950f,
                maxCullDistanceFromFocus = 2900f,
                trunkLod0 = SaveMesh("Mesh_Broadleaf_Trunk_LOD0", BuildTrunkMesh(0.45f, 0.22f, 5.2f, 6, includeForks: true, seed: 11)),
                trunkLod1 = SaveMesh("Mesh_Broadleaf_Trunk_LOD1", BuildTrunkMesh(0.44f, 0.24f, 5.0f, 4, includeForks: false, seed: 11)),
                trunkLod2 = SaveMesh("Mesh_Broadleaf_Trunk_LOD2", BuildTrunkMesh(0.46f, 0.28f, 4.8f, 3, includeForks: false, seed: 11)),
                foliageLod0 = SaveMesh("Mesh_Broadleaf_Foliage_LOD0", BuildBroadleafCrown(cardCount: 14, baseHeight: 4.1f, crownRadius: 4.2f, crownHeight: 5.8f, includeCore: true, seed: 101)),
                foliageLod1 = SaveMesh("Mesh_Broadleaf_Foliage_LOD1", BuildBroadleafCrown(cardCount: 7, baseHeight: 4.0f, crownRadius: 4.3f, crownHeight: 5.8f, includeCore: false, seed: 101)),
                foliageLod2 = SaveMesh("Mesh_Broadleaf_Foliage_LOD2", BuildSimpleBillboardCluster(baseHeight: 4.1f, radius: 4.2f, height: 5.8f, cardCount: 3, seed: 101))
            };
            BuildLodPrefab(PrefabsRoot + "/PF_Tree_Broadleaf.prefab", def);
            return def;
        }

        private static LabVegetationData.SpeciesDef BuildConiferSpecies(Material barkMat, Material foliageMat)
        {
            var def = new LabVegetationData.SpeciesDef
            {
                id = "tree_conifer",
                trunkMaterial = barkMat,
                foliageMaterial = foliageMat,
                castShadows = true,
                lod0MaxOrthoSize = 115f,
                lod1MaxOrthoSize = 310f,
                maxCullOrthoSize = 950f,
                maxCullDistanceFromFocus = 2900f,
                trunkLod0 = SaveMesh("Mesh_Conifer_Trunk_LOD0", BuildTrunkMesh(0.38f, 0.11f, 9.8f, 6, includeForks: false, seed: 23)),
                trunkLod1 = SaveMesh("Mesh_Conifer_Trunk_LOD1", BuildTrunkMesh(0.38f, 0.14f, 9.4f, 4, includeForks: false, seed: 23)),
                trunkLod2 = SaveMesh("Mesh_Conifer_Trunk_LOD2", BuildTrunkMesh(0.40f, 0.18f, 9.0f, 3, includeForks: false, seed: 23)),
                foliageLod0 = SaveMesh("Mesh_Conifer_Foliage_LOD0", BuildConiferCrown(tiers: 5, baseHeight: 2.3f, totalHeight: 11.4f, baseRadius: 3.5f, cardsPerTier: 5, seed: 202)),
                foliageLod1 = SaveMesh("Mesh_Conifer_Foliage_LOD1", BuildConiferCrown(tiers: 3, baseHeight: 2.5f, totalHeight: 11.0f, baseRadius: 3.6f, cardsPerTier: 3, seed: 202)),
                foliageLod2 = SaveMesh("Mesh_Conifer_Foliage_LOD2", BuildSimpleBillboardCluster(baseHeight: 2.2f, radius: 3.1f, height: 11.2f, cardCount: 3, seed: 202))
            };
            BuildLodPrefab(PrefabsRoot + "/PF_Tree_Conifer.prefab", def);
            return def;
        }

        private static LabVegetationData.SpeciesDef BuildSlenderSpecies(Material barkMat, Material foliageMat)
        {
            var def = new LabVegetationData.SpeciesDef
            {
                id = "tree_slender",
                trunkMaterial = barkMat,
                foliageMaterial = foliageMat,
                castShadows = true,
                lod0MaxOrthoSize = 115f,
                lod1MaxOrthoSize = 310f,
                maxCullOrthoSize = 950f,
                maxCullDistanceFromFocus = 2900f,
                trunkLod0 = SaveMesh("Mesh_Slender_Trunk_LOD0", BuildTrunkMesh(0.30f, 0.13f, 6.4f, 5, includeForks: true, seed: 37)),
                trunkLod1 = SaveMesh("Mesh_Slender_Trunk_LOD1", BuildTrunkMesh(0.30f, 0.15f, 6.2f, 4, includeForks: false, seed: 37)),
                trunkLod2 = SaveMesh("Mesh_Slender_Trunk_LOD2", BuildTrunkMesh(0.32f, 0.18f, 6.0f, 3, includeForks: false, seed: 37)),
                foliageLod0 = SaveMesh("Mesh_Slender_Foliage_LOD0", BuildBroadleafCrown(cardCount: 11, baseHeight: 4.9f, crownRadius: 2.8f, crownHeight: 6.4f, includeCore: true, seed: 303)),
                foliageLod1 = SaveMesh("Mesh_Slender_Foliage_LOD1", BuildBroadleafCrown(cardCount: 6, baseHeight: 4.9f, crownRadius: 2.9f, crownHeight: 6.4f, includeCore: false, seed: 303)),
                foliageLod2 = SaveMesh("Mesh_Slender_Foliage_LOD2", BuildSimpleBillboardCluster(baseHeight: 4.9f, radius: 2.8f, height: 6.4f, cardCount: 3, seed: 303))
            };
            BuildLodPrefab(PrefabsRoot + "/PF_Tree_Slender.prefab", def);
            return def;
        }

        private static LabVegetationData.SpeciesDef BuildShrubSpecies(Material shrubMat)
        {
            var def = new LabVegetationData.SpeciesDef
            {
                id = "shrub_cluster",
                trunkMaterial = null,
                foliageMaterial = shrubMat,
                castShadows = true,
                lod0MaxOrthoSize = 95f,
                lod1MaxOrthoSize = 230f,
                maxCullOrthoSize = 360f,
                maxCullDistanceFromFocus = 1450f,
                foliageLod0 = SaveMesh("Mesh_Shrub_LOD0", BuildBroadleafCrown(cardCount: 6, baseHeight: 0.05f, crownRadius: 1.55f, crownHeight: 1.75f, includeCore: false, seed: 404)),
                foliageLod1 = SaveMesh("Mesh_Shrub_LOD1", BuildSimpleBillboardCluster(baseHeight: 0.05f, radius: 1.55f, height: 1.75f, cardCount: 3, seed: 404)),
                foliageLod2 = null
            };
            BuildLodPrefab(PrefabsRoot + "/PF_Shrub_Cluster.prefab", def);
            return def;
        }

        private static LabVegetationData.SpeciesDef BuildGrassTuftSpecies(Material grassMat)
        {
            var def = new LabVegetationData.SpeciesDef
            {
                id = "grass_tuft",
                trunkMaterial = null,
                foliageMaterial = grassMat,
                castShadows = false,
                lod0MaxOrthoSize = 145f,
                lod1MaxOrthoSize = 145f,
                maxCullOrthoSize = 145f,
                maxCullDistanceFromFocus = 450f,
                foliageLod0 = SaveMesh("Mesh_GrassTuft_LOD0", BuildGrassTuftMesh()),
                foliageLod1 = null,
                foliageLod2 = null
            };
            BuildLodPrefab(PrefabsRoot + "/PF_Grass_Tuft.prefab", def);
            return def;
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
            Transform parent,
            string lodName,
            Mesh trunkMesh,
            Material trunkMat,
            Mesh foliageMesh,
            Material foliageMat,
            bool castShadows)
        {
            var renderers = new List<Renderer>(2);
            if (trunkMesh != null && trunkMat != null)
            {
                renderers.Add(AddPart(parent, lodName + "_Trunk", trunkMesh, trunkMat, castShadows));
            }
            if (foliageMesh != null && foliageMat != null)
            {
                renderers.Add(AddPart(parent, lodName + "_Foliage", foliageMesh, foliageMat, castShadows));
            }
            return renderers.ToArray();
        }

        private static MeshRenderer AddPart(Transform parent, string name, Mesh mesh, Material mat, bool castShadows)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            mr.receiveShadows = true;
            return mr;
        }

        private static Mesh BuildTrunkMesh(
            float baseRadius,
            float topRadius,
            float height,
            int sides,
            bool includeForks,
            int seed)
        {
            var rng = new System.Random(seed);
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            AddTaperedCylinder(verts, norms, uvs, tris, Vector3.zero, new Vector3(0f, height, 0f), baseRadius, topRadius, sides);

            if (includeForks)
            {
                int forkCount = 3;
                float startY = height * 0.56f;
                for (int i = 0; i < forkCount; i++)
                {
                    float ang = (i / (float)forkCount) * Mathf.PI * 2f + (float)rng.NextDouble() * 0.5f;
                    float len = height * (0.34f + (float)rng.NextDouble() * 0.14f);
                    Vector3 a = new Vector3(0f, startY + (float)rng.NextDouble() * 0.6f, 0f);
                    Vector3 b = a + new Vector3(Mathf.Cos(ang) * len * 0.68f, len * 0.85f, Mathf.Sin(ang) * len * 0.68f);
                    AddTaperedCylinder(verts, norms, uvs, tris, a, b, topRadius * 0.85f, topRadius * 0.38f, 4);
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
            List<Vector3> verts,
            List<Vector3> norms,
            List<Vector2> uvs,
            List<int> tris,
            Vector3 bottom,
            Vector3 top,
            float rBottom,
            float rTop,
            int sides)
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

                verts.Add(bottom + dir * rBottom);
                norms.Add(dir);
                uvs.Add(new Vector2(u, 0f));

                verts.Add(top + dir * rTop);
                norms.Add(dir);
                uvs.Add(new Vector2(u, 2.2f));
            }

            for (int i = 0; i < sides; i++)
            {
                int i0 = baseIdx + i * 2;
                int i1 = i0 + 1;
                int i2 = i0 + 2;
                int i3 = i0 + 3;

                tris.Add(i0);
                tris.Add(i1);
                tris.Add(i2);

                tris.Add(i2);
                tris.Add(i1);
                tris.Add(i3);
            }
        }

        private static Mesh BuildBroadleafCrown(
            int cardCount,
            float baseHeight,
            float crownRadius,
            float crownHeight,
            bool includeCore,
            int seed)
        {
            var rng = new System.Random(seed);
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            Vector3 crownCenter = new Vector3(0f, baseHeight + crownHeight * 0.50f, 0f);

            if (includeCore)
            {
                // Internal shaded foliage volume so aerial views never expose hollow gaps
                for (int c = 0; c < 3; c++)
                {
                    float yaw = c * 60f;
                    Quaternion q = Quaternion.Euler(14f * (c - 1), yaw, 0f);
                    float w = crownRadius * 1.48f;
                    float h = crownHeight * 0.90f;
                    AddFoliageCard(verts, norms, uvs, tris, crownCenter, q, w, h, bendAmount: 0.35f, crownCenter);
                }
            }

            for (int i = 0; i < cardCount; i++)
            {
                float t = i / (float)cardCount;
                float golden = i * 2.399963f; // Golden angle distribution for natural canopy
                float elev = Mathf.Lerp(-0.35f, 0.85f, t);
                float ringR = Mathf.Sqrt(Mathf.Clamp01(1f - elev * elev * 0.72f)) * crownRadius * (0.48f + (float)rng.NextDouble() * 0.32f);

                Vector3 pos = crownCenter + new Vector3(
                    Mathf.Cos(golden) * ringR,
                    elev * crownHeight * 0.42f,
                    Mathf.Sin(golden) * ringR
                );

                Vector3 outward = (pos - crownCenter).normalized;
                if (outward.sqrMagnitude < 0.01f) outward = Vector3.up;

                Quaternion rot = Quaternion.LookRotation(outward, Vector3.up) *
                                 Quaternion.Euler(
                                     -18f + (float)rng.NextDouble() * 36f,
                                     -22f + (float)rng.NextDouble() * 44f,
                                     (float)rng.NextDouble() * 360f
                                 );

                float cardW = crownRadius * (0.98f + (float)rng.NextDouble() * 0.36f);
                float cardH = crownHeight * (0.50f + (float)rng.NextDouble() * 0.22f);
                AddFoliageCard(verts, norms, uvs, tris, pos, rot, cardW, cardH, bendAmount: 0.26f, crownCenter);
            }

            var mesh = new Mesh();
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh BuildConiferCrown(
            int tiers,
            float baseHeight,
            float totalHeight,
            float baseRadius,
            int cardsPerTier,
            int seed)
        {
            var rng = new System.Random(seed);
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            Vector3 center = new Vector3(0f, baseHeight + totalHeight * 0.42f, 0f);

            for (int t = 0; t < tiers; t++)
            {
                float frac = tiers == 1 ? 0.5f : t / (float)(tiers - 1);
                float tierY = baseHeight + frac * (totalHeight - baseHeight) * 0.88f;
                float tierR = Mathf.Lerp(baseRadius, baseRadius * 0.28f, frac);
                float droop = Mathf.Lerp(32f, 18f, frac);

                for (int c = 0; c < cardsPerTier; c++)
                {
                    float ang = (c / (float)cardsPerTier) * Mathf.PI * 2f + frac * 1.4f + (float)rng.NextDouble() * 0.35f;
                    Vector3 radial = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
                    Vector3 pos = new Vector3(radial.x * tierR * 0.42f, tierY, radial.z * tierR * 0.42f);

                    Quaternion rot = Quaternion.LookRotation(radial, Vector3.up) *
                                     Quaternion.Euler(droop + 60f, 0f, (float)(rng.NextDouble() * 20.0 - 10.0));

                    float w = tierR * 1.65f;
                    float h = tierR * 1.75f;
                    AddFoliageCard(verts, norms, uvs, tris, pos, rot, w, h, bendAmount: 0.24f, center);
                }
            }

            // Crown leader cards at apex
            Vector3 apex = new Vector3(0f, totalHeight - 0.8f, 0f);
            for (int i = 0; i < 2; i++)
            {
                AddFoliageCard(verts, norms, uvs, tris, apex, Quaternion.Euler(0f, i * 90f, 0f), baseRadius * 0.72f, 2.8f, 0.08f, center);
            }

            var mesh = new Mesh();
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh BuildSimpleBillboardCluster(float baseHeight, float radius, float height, int cardCount, int seed)
        {
            var rng = new System.Random(seed);
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            Vector3 center = new Vector3(0f, baseHeight + height * 0.48f, 0f);
            for (int i = 0; i < cardCount; i++)
            {
                float yaw = (i / (float)cardCount) * 180f + (float)rng.NextDouble() * 14f;
                Quaternion rot = Quaternion.Euler(0f, yaw, 0f);
                AddFoliageCard(verts, norms, uvs, tris, center, rot, radius * 2.0f, height * 1.04f, bendAmount: 0.14f, center);
            }

            // Top cap card for orthographic overhead silhouette solidity
            AddFoliageCard(verts, norms, uvs, tris, center + new Vector3(0f, height * 0.18f, 0f), Quaternion.Euler(90f, 22f, 0f), radius * 1.78f, radius * 1.78f, 0.15f, center);

            var mesh = new Mesh();
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh BuildGrassTuftMesh()
        {
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            Vector3 center = new Vector3(0f, 0.35f, 0f);
            for (int i = 0; i < 3; i++)
            {
                float yaw = i * 60f;
                Quaternion rot = Quaternion.Euler(-14f, yaw, 0f);
                AddFoliageCard(verts, norms, uvs, tris, new Vector3(0f, 0.34f, 0f), rot, 0.95f, 0.72f, bendAmount: 0.08f, center);
            }

            var mesh = new Mesh();
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void AddFoliageCard(
            List<Vector3> verts,
            List<Vector3> norms,
            List<Vector2> uvs,
            List<int> tris,
            Vector3 center,
            Quaternion rotation,
            float width,
            float height,
            float bendAmount,
            Vector3 sphericalNormalOrigin)
        {
            float hw = width * 0.5f;
            float hh = height * 0.5f;

            // 6-vertex slightly curved card for soft volumetric light wrapping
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
                new Vector2(0f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(1f, 0f),
                new Vector2(0f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(1f, 1f)
            };

            int baseIdx = verts.Count;
            for (int i = 0; i < 6; i++)
            {
                Vector3 worldP = center + rotation * localPos[i];
                verts.Add(worldP);

                // Spherical bent normal gives lush Cities: Skylines II style soft sunlit canopy shading
                Vector3 n = (worldP - sphericalNormalOrigin);
                n.y += 0.45f;
                norms.Add(n.sqrMagnitude > 0.0001f ? n.normalized : Vector3.up);
                uvs.Add(cardUv[i]);
            }

            tris.Add(baseIdx + 0); tris.Add(baseIdx + 3); tris.Add(baseIdx + 1);
            tris.Add(baseIdx + 1); tris.Add(baseIdx + 3); tris.Add(baseIdx + 4);
            tris.Add(baseIdx + 1); tris.Add(baseIdx + 4); tris.Add(baseIdx + 2);
            tris.Add(baseIdx + 2); tris.Add(baseIdx + 4); tris.Add(baseIdx + 5);
        }

        private static Texture2D EnsureBarkTexture()
        {
            string path = TexturesRoot + "/Tex_TreeBark.png";
            if (!File.Exists(path))
            {
                const int size = 256;
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false, false);
                var pixels = new Color32[size * size];

                for (int y = 0; y < size; y++)
                {
                    float v = y / (float)size;
                    for (int x = 0; x < size; x++)
                    {
                        float u = x / (float)size;
                        float ridges = Mathf.PerlinNoise(u * 16f + 1.2f, v * 3.5f + 4.4f);
                        float fine = Mathf.PerlinNoise(u * 42f + 9.1f, v * 12f + 2.7f);
                        float val = ridges * 0.7f + fine * 0.3f;
                        Color c = Color.Lerp(new Color(0.18f, 0.14f, 0.11f), new Color(0.36f, 0.29f, 0.23f), val);
                        pixels[y * size + x] = c;
                    }
                }

                tex.SetPixels32(pixels);
                tex.Apply(false, false);
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            }

            ConfigureVegImporter(path, TextureWrapMode.Repeat, alphaIsTransparency: false);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Texture2D EnsureBroadleafTexture()
        {
            string path = TexturesRoot + "/Tex_FoliageBroadleaf.png";
            if (!File.Exists(path))
            {
                GenerateLeafClusterTexture(
                    path,
                    size: 512,
                    clusterCount: 150,
                    darkColor: new Color(0.11f, 0.20f, 0.08f, 1f),
                    midColor: new Color(0.22f, 0.36f, 0.14f, 1f),
                    tipColor: new Color(0.36f, 0.49f, 0.20f, 1f),
                    seed: 512
                );
            }

            ConfigureVegImporter(path, TextureWrapMode.Clamp, alphaIsTransparency: true);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Texture2D EnsureConiferTexture()
        {
            string path = TexturesRoot + "/Tex_FoliageConifer.png";
            if (!File.Exists(path))
            {
                GenerateLeafClusterTexture(
                    path,
                    size: 512,
                    clusterCount: 190,
                    darkColor: new Color(0.07f, 0.14f, 0.09f, 1f),
                    midColor: new Color(0.14f, 0.26f, 0.16f, 1f),
                    tipColor: new Color(0.23f, 0.36f, 0.22f, 1f),
                    seed: 777
                );
            }

            ConfigureVegImporter(path, TextureWrapMode.Clamp, alphaIsTransparency: true);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Texture2D EnsureShrubTexture()
        {
            string path = TexturesRoot + "/Tex_FoliageShrub.png";
            if (!File.Exists(path))
            {
                GenerateLeafClusterTexture(
                    path,
                    size: 256,
                    clusterCount: 110,
                    darkColor: new Color(0.14f, 0.21f, 0.09f, 1f),
                    midColor: new Color(0.26f, 0.36f, 0.15f, 1f),
                    tipColor: new Color(0.39f, 0.47f, 0.21f, 1f),
                    seed: 913
                );
            }

            ConfigureVegImporter(path, TextureWrapMode.Clamp, alphaIsTransparency: true);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Texture2D EnsureGrassTuftTexture()
        {
            string path = TexturesRoot + "/Tex_GrassTuft.png";
            if (!File.Exists(path))
            {
                const int size = 256;
                var pixels = new Color32[size * size];
                var rng = new System.Random(1201);

                // Draw tapered natural grass blades rising from bottom edge
                Color baseCol = new Color(0.22f, 0.30f, 0.14f, 1f);
                Color tipCol = new Color(0.46f, 0.54f, 0.25f, 1f);

                for (int b = 0; b < 34; b++)
                {
                    float startX = 0.12f + (float)rng.NextDouble() * 0.76f;
                    float bladeH = 0.42f + (float)rng.NextDouble() * 0.52f;
                    float lean = ((float)rng.NextDouble() - 0.5f) * 0.30f;
                    float baseW = 0.018f + (float)rng.NextDouble() * 0.018f;
                    float tintVar = (float)rng.NextDouble() * 0.22f - 0.11f;

                    int minY = 0;
                    int maxY = Mathf.Clamp((int)(bladeH * size), 1, size - 1);
                    for (int y = minY; y <= maxY; y++)
                    {
                        float t = y / (float)maxY;
                        float cx = startX + lean * t * t;
                        float halfW = baseW * (1f - t * 0.88f);
                        int x0 = Mathf.Clamp((int)((cx - halfW) * size), 0, size - 1);
                        int x1 = Mathf.Clamp((int)((cx + halfW) * size), 0, size - 1);

                        Color col = Color.Lerp(baseCol, tipCol, t);
                        col.r = Mathf.Clamp01(col.r + tintVar * 0.5f);
                        col.g = Mathf.Clamp01(col.g + tintVar);
                        col.b = Mathf.Clamp01(col.b + tintVar * 0.4f);

                        for (int x = x0; x <= x1; x++)
                        {
                            pixels[y * size + x] = col;
                        }
                    }
                }

                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false, false);
                tex.SetPixels32(pixels);
                tex.Apply(false, false);
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            }

            ConfigureVegImporter(path, TextureWrapMode.Clamp, alphaIsTransparency: true);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static void GenerateLeafClusterTexture(
            string path,
            int size,
            int clusterCount,
            Color darkColor,
            Color midColor,
            Color tipColor,
            int seed)
        {
            var pixels = new Color32[size * size];
            var rng = new System.Random(seed);

            // Soft organic radial mask filled with layered sunlit/shaded leaf blobs
            for (int i = 0; i < clusterCount; i++)
            {
                float r = Mathf.Sqrt((float)rng.NextDouble()) * 0.39f;
                float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                float cx = 0.5f + Mathf.Cos(a) * r;
                float cy = 0.5f + Mathf.Sin(a) * r;
                float rad = 0.055f + (float)rng.NextDouble() * 0.078f;

                // Inner lower leaves darker, outer upper leaves warmer/brighter
                float lightBias = Mathf.Clamp01(0.45f + (cy - 0.5f) * 1.1f + (r / 0.4f) * 0.28f + ((float)rng.NextDouble() - 0.5f) * 0.30f);
                Color col = lightBias < 0.5f
                    ? Color.Lerp(darkColor, midColor, lightBias * 2f)
                    : Color.Lerp(midColor, tipColor, (lightBias - 0.5f) * 2f);

                int x0 = Mathf.Clamp((int)((cx - rad) * size), 0, size - 1);
                int x1 = Mathf.Clamp((int)((cx + rad) * size), 0, size - 1);
                int y0 = Mathf.Clamp((int)((cy - rad) * size), 0, size - 1);
                int y1 = Mathf.Clamp((int)((cy + rad) * size), 0, size - 1);

                for (int y = y0; y <= y1; y++)
                {
                    float dy = (y / (float)size) - cy;
                    for (int x = x0; x <= x1; x++)
                    {
                        float dx = (x / (float)size) - cx;
                        float dist = Mathf.Sqrt(dx * dx + dy * dy) / rad;
                        float edgeNoise = Mathf.PerlinNoise(x * 0.14f + seed * 0.1f, y * 0.14f + i * 0.7f) * 0.32f;
                        if (dist + edgeNoise <= 1.0f)
                        {
                            float shade = Mathf.Lerp(1.05f, 0.78f, dist);
                            Color px = new Color(col.r * shade, col.g * shade, col.b * shade, 1f);
                            pixels[y * size + x] = px;
                        }
                    }
                }
            }

            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false, false);
            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        }

        private static void ConfigureVegImporter(string path, TextureWrapMode wrap, bool alphaIsTransparency)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return;

            bool dirty = false;
            if (importer.sRGBTexture != true) { importer.sRGBTexture = true; dirty = true; }
            if (importer.wrapMode != wrap) { importer.wrapMode = wrap; dirty = true; }
            if (importer.alphaIsTransparency != alphaIsTransparency) { importer.alphaIsTransparency = alphaIsTransparency; dirty = true; }
            if (importer.filterMode != FilterMode.Trilinear) { importer.filterMode = FilterMode.Trilinear; dirty = true; }
            if (importer.anisoLevel != 4) { importer.anisoLevel = 4; dirty = true; }
            if (dirty) importer.SaveAndReimport();
        }

        private static Material CreateOrUpdateBarkMaterial(string path, Texture2D barkTex)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = shader;
            mat.SetTexture("_BaseMap", barkTex);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Metallic", 0f);
            mat.SetFloat("_Smoothness", 0.08f);
            mat.SetFloat("_EnvironmentReflections", 0.1f);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateOrUpdateFoliageMaterial(string path, Texture2D tex, Color tint, float cutoff)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = shader;
            mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", tint);
            mat.SetFloat("_Metallic", 0f);
            mat.SetFloat("_Smoothness", 0.06f);
            mat.SetFloat("_EnvironmentReflections", 0.12f);
            mat.SetFloat("_AlphaClip", 1f);
            mat.SetFloat("_Cutoff", cutoff);
            mat.SetFloat("_Cull", 0f); // Double-sided foliage cards
            mat.SetOverrideTag("RenderType", "TransparentCutout");
            mat.renderQueue = (int)RenderQueue.AlphaTest;
            mat.EnableKeyword("_ALPHATEST_ON");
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
