using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace AirportDominion.Lab.Editor
{
    /// <summary>
    /// Scatters a very dense, realistic mixed forest (15,000-22,000+ trees + 4,000-6,000 shrubs)
    /// across the 4 x 4 km playable terrain so the airport sits inside a deep woodland that the
    /// player must clear to expand. Packs flat transforms into 500 x 500 m sectors.
    /// </summary>
    public static class LabVegetationBuilder
    {
        private const string DataAssetPath = "Assets/Lab/Generated/LabVegetationData.asset";
        private const int SectorSizeMeters = 500;
        private const int SectorsPerAxis = 8; // 4000 / 500

        private const int FirIndex = 0;
        private const int BroadleafAIndex = 1;
        private const int BroadleafBIndex = 2;
        private const int ShrubIndex = 3;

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
            var rng = new System.Random(20261219);

            int treeCount = 0;
            int shrubCount = 0;

            float halfMap = LabGridConfig.HalfMapSizeMeters - 20f;

            // 1) Dense closed canopy forest across the map (tight 16.5 m jittered grid)
            //    Only excluded inside the tight airport clearing & steep rocky cliff faces.
            const float treeStep = 23f;
            const float subPassOffset = 11.5f;

            treeCount += ScatterTreePass(bucketMap, td, terrainPos, halfMap, treeStep, 0f, 0f, rng);
            treeCount += ScatterTreePass(bucketMap, td, terrainPos, halfMap, treeStep, subPassOffset, subPassOffset, rng);

            // 2) Dense forest-edge & understory shrubs hugging clearing border and ravine
            const float shrubStep = 19f;
            for (float z = -halfMap; z <= halfMap; z += shrubStep)
            {
                for (float x = -halfMap; x <= halfMap; x += shrubStep)
                {
                    float px = x + ((float)rng.NextDouble() - 0.5f) * shrubStep * 0.90f;
                    float pz = z + ((float)rng.NextDouble() - 0.5f) * shrubStep * 0.90f;

                    if (Mathf.Abs(px) > halfMap || Mathf.Abs(pz) > halfMap) continue;
                    if (!LabTerrainMath.IsClearOfAirportInfrastructure(px, pz, extraMargin: 12f)) continue;

                    float nx = (px - terrainPos.x) / td.size.x;
                    float nz = (pz - terrainPos.z) / td.size.z;
                    float h = td.GetInterpolatedHeight(nx, nz);
                    float slope = td.GetSteepness(nx, nz);
                    if (slope > 28f) continue;

                    float density = LabTerrainMath.SampleForestDensity(px, pz, h, slope);
                    if (density < 0.18f) continue;

                    float prob = 0.18f;
                    if ((float)rng.NextDouble() >= prob) continue;

                    float s = Mathf.Lerp(0.85f, 1.55f, (float)rng.NextDouble());
                    Matrix4x4 mat = Matrix4x4.TRS(
                        new Vector3(px, h - 0.12f, pz),
                        Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f),
                        new Vector3(s, s * Mathf.Lerp(0.75f, 1.18f, (float)rng.NextDouble()), s)
                    );

                    AddToSectorBucket(bucketMap, px, pz, ShrubIndex, mat);
                    shrubCount++;
                }
            }

            // Pack buckets into flat serializable arrays inside LabVegetationData.asset
            var slices = new List<LabVegetationData.SectorSlice>(bucketMap.Count);
            var allMatrices = new List<Matrix4x4>(treeCount + shrubCount);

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
                float padY = speciesIdx <= BroadleafBIndex ? 26f : 6f;
                float boundsH = Mathf.Max(14f, (maxY - minY) + padY * 2f);
                float boundsCenterY = (minY + maxY) * 0.5f + (speciesIdx <= BroadleafBIndex ? 9f : 1f);

                slices.Add(new LabVegetationData.SectorSlice
                {
                    boundsCenter = new Vector3(centerX, boundsCenterY, centerZ),
                    boundsSize = new Vector3(SectorSizeMeters + 36f, boundsH, SectorSizeMeters + 36f),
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
            data.totalGroundCover = 0;
            data.sectorSizeMeters = SectorSizeMeters;
            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssets();

            var vegGo = new GameObject("VegetationRoot");
            vegGo.transform.SetParent(parent, false);
            var instancer = vegGo.AddComponent<LabVegetationInstancer>();
            instancer.Configure(data, orthoCamera);
            return instancer;
        }

        private static int ScatterTreePass(
            Dictionary<int, List<Matrix4x4>> bucketMap,
            TerrainData td,
            Vector3 terrainPos,
            float halfMap,
            float step,
            float offsetX,
            float offsetZ,
            System.Random rng)
        {
            int added = 0;
            for (float z = -halfMap + offsetZ; z <= halfMap; z += step)
            {
                for (float x = -halfMap + offsetX; x <= halfMap; x += step)
                {
                    float px = x + ((float)rng.NextDouble() - 0.5f) * step * 0.85f;
                    float pz = z + ((float)rng.NextDouble() - 0.5f) * step * 0.85f;

                    if (Mathf.Abs(px) > halfMap || Mathf.Abs(pz) > halfMap) continue;
                    if (!LabTerrainMath.IsClearOfAirportInfrastructure(px, pz, extraMargin: 16f)) continue;

                    float nx = (px - terrainPos.x) / td.size.x;
                    float nz = (pz - terrainPos.z) / td.size.z;
                    float h = td.GetInterpolatedHeight(nx, nz);
                    float slope = td.GetSteepness(nx, nz);

                    float density = LabTerrainMath.SampleForestDensity(px, pz, h, slope);
                    if (density < 0.14f) continue;

                    // Dense probability outside airport clearing (skip far mountain-backside corners gently to keep Asset < 20 MB)
                    float spawnProb = Mathf.Lerp(0.24f, 0.72f, density);
                    if (pz < -1300f || pz > 1550f || Mathf.Abs(px) > 1550f)
                    {
                        spawnProb *= 0.60f;
                    }
                    if ((float)rng.NextDouble() >= spawnProb) continue;

                    int speciesIdx = ChooseTreeSpecies(h, slope, px, pz, rng);
                    float baseScale = speciesIdx == FirIndex
                        ? Mathf.Lerp(1.25f, 2.05f, (float)rng.NextDouble())
                        : Mathf.Lerp(1.18f, 1.98f, (float)rng.NextDouble());

                    float yaw = (float)rng.NextDouble() * 360f;
                    float tiltX = ((float)rng.NextDouble() - 0.5f) * 5.0f;
                    float tiltZ = ((float)rng.NextDouble() - 0.5f) * 5.0f;

                    Matrix4x4 mat = Matrix4x4.TRS(
                        new Vector3(px, h - 0.25f, pz),
                        Quaternion.Euler(tiltX, yaw, tiltZ),
                        new Vector3(baseScale, baseScale * Mathf.Lerp(0.84f, 1.06f, (float)rng.NextDouble()), baseScale)
                    );

                    AddToSectorBucket(bucketMap, px, pz, speciesIdx, mat);
                    added++;
                }
            }
            return added;
        }

        private static int ChooseTreeSpecies(float height, float slope, float x, float z, System.Random rng)
        {
            // Macro grove clustering so trees form realistic mixed stands instead of random confetti
            float groveBias = Mathf.PerlinNoise(x * 0.0022f + 19.3f, z * 0.0022f + 41.7f);
            double r = rng.NextDouble();

            // Higher mountain ridges favor tall dark firs
            if (height > 88f || slope > 14f)
            {
                if (r < 0.66) return FirIndex;
                if (r < 0.88) return BroadleafAIndex;
                return BroadleafBIndex;
            }

            if (groveBias > 0.62f)
            {
                if (r < 0.62) return FirIndex;
                if (r < 0.84) return BroadleafAIndex;
                return BroadleafBIndex;
            }
            if (groveBias < 0.38f)
            {
                if (r < 0.52) return BroadleafAIndex;
                if (r < 0.84) return BroadleafBIndex;
                return FirIndex;
            }

            if (r < 0.38) return FirIndex;
            if (r < 0.72) return BroadleafAIndex;
            return BroadleafBIndex;
        }

        private static void AddToSectorBucket(
            Dictionary<int, List<Matrix4x4>> map, float worldX, float worldZ, int speciesIdx, Matrix4x4 mat)
        {
            int sx = Mathf.Clamp(Mathf.FloorToInt((worldX + LabGridConfig.HalfMapSizeMeters) / SectorSizeMeters), 0, SectorsPerAxis - 1);
            int sz = Mathf.Clamp(Mathf.FloorToInt((worldZ + LabGridConfig.HalfMapSizeMeters) / SectorSizeMeters), 0, SectorsPerAxis - 1);
            int key = (speciesIdx * 100) + (sz * 10) + sx;

            if (!map.TryGetValue(key, out List<Matrix4x4> list))
            {
                list = new List<Matrix4x4>(128);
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
