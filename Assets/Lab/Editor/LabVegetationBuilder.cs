using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace AirportDominion.Lab.Editor
{
    /// <summary>
    /// Deterministically scatters natural irregular woodlands, edge shrubs, and meadow grass tufts
    /// across the 4 x 4 km playable terrain, respecting airport clearance zones and packing
    /// transforms into flat 500 x 500 m spatial sectors inside LabVegetationData.asset.
    /// </summary>
    public static class LabVegetationBuilder
    {
        private const string DataAssetPath = "Assets/Lab/Generated/LabVegetationData.asset";
        private const int SectorSizeMeters = 500;
        private const int SectorsPerAxis = 8; // 4000 / 500

        private const int BroadleafIndex = 0;
        private const int ConiferIndex = 1;
        private const int SlenderIndex = 2;
        private const int ShrubIndex = 3;
        private const int GrassIndex = 4;

        public static LabVegetationInstancer BuildVegetation(
            Transform parent,
            Terrain playableTerrain,
            LabOrthographicCamera orthoCamera)
        {
            Directory.CreateDirectory("Assets/Lab/Generated");

            LabVegetationMeshFactory.VegetationLibrary lib = LabVegetationMeshFactory.EnsureVegetationLibrary();
            TerrainData td = playableTerrain.terrainData;
            Vector3 terrainPos = playableTerrain.transform.position;

            var bucketMap = new Dictionary<int, List<Matrix4x4>>();
            var rng = new System.Random(20261218);

            int treeCount = 0;
            int shrubCount = 0;
            int grassCount = 0;

            float halfMap = LabGridConfig.HalfMapSizeMeters - 25f;

            // 1) Irregular woodland trees (jittered ~24 m grid + isolated scale-reference trees)
            const float treeStep = 24f;
            for (float z = -halfMap; z <= halfMap; z += treeStep)
            {
                for (float x = -halfMap; x <= halfMap; x += treeStep)
                {
                    float px = x + ((float)rng.NextDouble() - 0.5f) * treeStep * 0.88f;
                    float pz = z + ((float)rng.NextDouble() - 0.5f) * treeStep * 0.88f;

                    if (Mathf.Abs(px) > halfMap || Mathf.Abs(pz) > halfMap) continue;
                    if (!LabTerrainMath.IsClearOfAirportInfrastructure(px, pz, extraMargin: 28f)) continue;

                    float nx = (px - terrainPos.x) / td.size.x;
                    float nz = (pz - terrainPos.z) / td.size.z;
                    float h = td.GetInterpolatedHeight(nx, nz);
                    float slope = td.GetSteepness(nx, nz);

                    float density = LabTerrainMath.SampleForestDensity(px, pz, h, slope);
                    bool keep = false;

                    if (density > 0.14f)
                    {
                        float spawnProb = Mathf.Lerp(0.08f, 0.78f, density);
                        if ((float)rng.NextDouble() < spawnProb)
                        {
                            keep = true;
                        }
                    }
                    else if (slope < 18f && (float)rng.NextDouble() < 0.0055f)
                    {
                        // Scattered solitary meadow trees (~140) for natural scale cues across clearings
                        keep = true;
                    }

                    if (!keep) continue;

                    int speciesIdx = ChooseTreeSpecies(density, h, slope, rng);
                    float baseScale = speciesIdx == ConiferIndex
                        ? Mathf.Lerp(0.84f, 1.38f, (float)rng.NextDouble())
                        : Mathf.Lerp(0.76f, 1.34f, (float)rng.NextDouble());

                    // Slightly smaller pioneer trees along outer woodland edges
                    if (density > 0.10f && density < 0.36f)
                    {
                        baseScale *= 0.86f;
                    }

                    float yaw = (float)rng.NextDouble() * 360f;
                    float tiltX = ((float)rng.NextDouble() - 0.5f) * 4.5f;
                    float tiltZ = ((float)rng.NextDouble() - 0.5f) * 4.5f;

                    Matrix4x4 mat = Matrix4x4.TRS(
                        new Vector3(px, h - 0.18f, pz),
                        Quaternion.Euler(tiltX, yaw, tiltZ),
                        new Vector3(baseScale, baseScale * Mathf.Lerp(0.92f, 1.12f, (float)rng.NextDouble()), baseScale)
                    );

                    AddToSectorBucket(bucketMap, px, pz, speciesIdx, mat);
                    treeCount++;
                }
            }

            // 2) Transition shrubs hugging woodland borders and southern drainage swale
            const float shrubStep = 22f;
            for (float z = -halfMap; z <= halfMap; z += shrubStep)
            {
                for (float x = -halfMap; x <= halfMap; x += shrubStep)
                {
                    float px = x + ((float)rng.NextDouble() - 0.5f) * shrubStep * 0.90f;
                    float pz = z + ((float)rng.NextDouble() - 0.5f) * shrubStep * 0.90f;

                    if (Mathf.Abs(px) > halfMap || Mathf.Abs(pz) > halfMap) continue;
                    if (!LabTerrainMath.IsClearOfAirportInfrastructure(px, pz, extraMargin: 20f)) continue;

                    float nx = (px - terrainPos.x) / td.size.x;
                    float nz = (pz - terrainPos.z) / td.size.z;
                    float h = td.GetInterpolatedHeight(nx, nz);
                    float slope = td.GetSteepness(nx, nz);

                    float density = LabTerrainMath.SampleForestDensity(px, pz, h, slope);
                    float swaleDist = Mathf.Abs(pz - LabTerrainMath.SampleSwaleCenterZ(px));

                    bool edgeZone = density >= 0.08f && density <= 0.58f;
                    bool swaleZone = swaleDist < 120f && LabTerrainMath.IsClearOfAirportInfrastructure(px, pz, extraMargin: 45f);
                    float prob = edgeZone ? 0.24f : (swaleZone ? 0.10f : 0f);
                    if (prob <= 0f || (float)rng.NextDouble() >= prob) continue;

                    float s = Mathf.Lerp(0.75f, 1.48f, (float)rng.NextDouble());
                    Matrix4x4 mat = Matrix4x4.TRS(
                        new Vector3(px, h - 0.08f, pz),
                        Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f),
                        new Vector3(s, s * Mathf.Lerp(0.78f, 1.15f, (float)rng.NextDouble()), s)
                    );

                    AddToSectorBucket(bucketMap, px, pz, ShrubIndex, mat);
                    shrubCount++;
                }
            }

            // 3) Ground-cover grass tufts around airport verges & field edges (culled in distant panorama)
            const float grassStep = 14f;
            for (float z = -880f; z <= 920f; z += grassStep)
            {
                for (float x = -1120f; x <= 1120f; x += grassStep)
                {
                    float px = x + ((float)rng.NextDouble() - 0.5f) * grassStep * 0.92f;
                    float pz = z + ((float)rng.NextDouble() - 0.5f) * grassStep * 0.92f;

                    if (!LabTerrainMath.IsClearOfAirportInfrastructure(px, pz, extraMargin: 12f)) continue;

                    float nx = (px - terrainPos.x) / td.size.x;
                    float nz = (pz - terrainPos.z) / td.size.z;
                    float h = td.GetInterpolatedHeight(nx, nz);
                    float slope = td.GetSteepness(nx, nz);
                    if (slope > 22f) continue;

                    float density = LabTerrainMath.SampleForestDensity(px, pz, h, slope);
                    float tuftNoise = Mathf.PerlinNoise(px * 0.012f + 15.3f, pz * 0.012f + 7.9f);
                    float prob = (density > 0.05f && density < 0.60f) ? 0.36f : (tuftNoise > 0.52f ? 0.19f : 0.04f);
                    if ((float)rng.NextDouble() >= prob) continue;

                    float s = Mathf.Lerp(0.75f, 1.55f, (float)rng.NextDouble());
                    Matrix4x4 mat = Matrix4x4.TRS(
                        new Vector3(px, h - 0.04f, pz),
                        Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f),
                        new Vector3(s, s * Mathf.Lerp(0.80f, 1.35f, (float)rng.NextDouble()), s)
                    );

                    AddToSectorBucket(bucketMap, px, pz, GrassIndex, mat);
                    grassCount++;
                }
            }

            // Pack buckets into flat serializable arrays inside LabVegetationData.asset
            var slices = new List<LabVegetationData.SectorSlice>(bucketMap.Count);
            var allMatrices = new List<Matrix4x4>(treeCount + shrubCount + grassCount);

            foreach (var kv in bucketMap)
            {
                List<Matrix4x4> list = kv.Value;
                if (list.Count == 0) continue;

                DecodeBucketKey(kv.Key, out int sx, out int sz, out int speciesIdx);

                float minY = float.MaxValue;
                float maxY = float.MinValue;
                for (int i = 0; i < list.Count; i++)
                {
                    float y = list[i].m13;
                    if (y < minY) minY = y;
                    if (y > maxY) maxY = y;
                }

                float centerX = -LabGridConfig.HalfMapSizeMeters + (sx + 0.5f) * SectorSizeMeters;
                float centerZ = -LabGridConfig.HalfMapSizeMeters + (sz + 0.5f) * SectorSizeMeters;
                float padY = speciesIdx <= SlenderIndex ? 22f : 5f;
                float boundsH = Mathf.Max(12f, (maxY - minY) + padY * 2f);
                float boundsCenterY = (minY + maxY) * 0.5f + (speciesIdx <= SlenderIndex ? 8f : 1f);

                slices.Add(new LabVegetationData.SectorSlice
                {
                    boundsCenter = new Vector3(centerX, boundsCenterY, centerZ),
                    boundsSize = new Vector3(SectorSizeMeters + 32f, boundsH, SectorSizeMeters + 32f),
                    speciesIndex = speciesIdx,
                    startIndex = allMatrices.Count,
                    count = list.Count
                });

                allMatrices.AddRange(list);
            }

            var data = AssetDatabase.LoadAssetAtPath<LabVegetationData>(DataAssetPath);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<LabVegetationData>();
                AssetDatabase.CreateAsset(data, DataAssetPath);
            }

            data.species = lib.ToArray();
            data.sectors = slices.ToArray();
            data.allMatrices = allMatrices.ToArray();
            data.totalTrees = treeCount;
            data.totalShrubs = shrubCount;
            data.totalGroundCover = grassCount;
            data.sectorSizeMeters = SectorSizeMeters;
            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssets();

            var vegGo = new GameObject("VegetationRoot");
            vegGo.transform.SetParent(parent, false);
            var instancer = vegGo.AddComponent<LabVegetationInstancer>();
            instancer.Configure(data, orthoCamera);
            return instancer;
        }

        private static int ChooseTreeSpecies(float density, float height, float slope, System.Random rng)
        {
            double r = rng.NextDouble();

            // Conifers thrive on higher hills and steeper cool ridges
            if (height > 32f || slope > 11f)
            {
                if (r < 0.56) return ConiferIndex;
                if (r < 0.84) return BroadleafIndex;
                return SlenderIndex;
            }

            // Woodland edges carry more slender pioneer trees
            if (density < 0.34f)
            {
                if (r < 0.42) return SlenderIndex;
                if (r < 0.80) return BroadleafIndex;
                return ConiferIndex;
            }

            // Rich interior valley groves favor broadleaf canopies mixed with conifers
            if (r < 0.54) return BroadleafIndex;
            if (r < 0.78) return ConiferIndex;
            return SlenderIndex;
        }

        private static void AddToSectorBucket(
            Dictionary<int, List<Matrix4x4>> map,
            float worldX,
            float worldZ,
            int speciesIdx,
            Matrix4x4 mat)
        {
            int sx = Mathf.Clamp(Mathf.FloorToInt((worldX + LabGridConfig.HalfMapSizeMeters) / SectorSizeMeters), 0, SectorsPerAxis - 1);
            int sz = Mathf.Clamp(Mathf.FloorToInt((worldZ + LabGridConfig.HalfMapSizeMeters) / SectorSizeMeters), 0, SectorsPerAxis - 1);
            int key = (speciesIdx * 100) + (sz * 10) + sx;

            if (!map.TryGetValue(key, out List<Matrix4x4> list))
            {
                list = new List<Matrix4x4>(64);
                map[key] = list;
            }

            list.Add(mat);
        }

        private static void DecodeBucketKey(int key, out int sx, out int sz, out int speciesIdx)
        {
            speciesIdx = key / 100;
            int rem = key % 100;
            sz = rem / 10;
            sx = rem % 10;
        }
    }
}
