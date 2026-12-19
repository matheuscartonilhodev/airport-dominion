using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace AirportDominion.Lab.Editor
{
    /// <summary>
    /// Builds the 4 x 4 km playable Unity Terrain (2049 heightmap, URP Terrain Lit, Draw Instanced)
    /// and a seamless 20 x 20 km peripheral terrain skirt mesh to eliminate floating map edges.
    /// </summary>
    public static class LabTerrainBuilder
    {
        private const string GeneratedRoot = "Assets/Lab/Generated";
        private const string TerrainDataPath = GeneratedRoot + "/LabTerrainData.asset";
        private const string TerrainMatPath = GeneratedRoot + "/Materials/M_LabTerrainLit.mat";
        private const string PeripheralMeshPath = GeneratedRoot + "/LabPeripheralTerrainMesh.asset";

        public static Terrain BuildPlayableAndPeripheralTerrain(
            Transform parent,
            LabMaterialFactory.LabMaterialSet materials)
        {
            EnsureFolder(GeneratedRoot);

            TerrainData terrainData = CreateOrUpdateTerrainData(materials);
            Material terrainMat = CreateOrUpdateTerrainMaterial();

            var terrainGo = new GameObject("PlayableTerrain_4x4km");
            terrainGo.transform.SetParent(parent, false);
            terrainGo.transform.position = new Vector3(
                -LabGridConfig.HalfMapSizeMeters,
                0f,
                -LabGridConfig.HalfMapSizeMeters
            );
            terrainGo.isStatic = true;

            var terrain = terrainGo.AddComponent<Terrain>();
            terrain.terrainData = terrainData;
            terrain.materialTemplate = terrainMat;
            terrain.drawInstanced = true;
            terrain.heightmapPixelError = 4f;
            terrain.basemapDistance = 1200f;
            terrain.shadowCastingMode = ShadowCastingMode.On;
            terrain.reflectionProbeUsage = ReflectionProbeUsage.BlendProbes;

            var collider = terrainGo.AddComponent<TerrainCollider>();
            collider.terrainData = terrainData;

            BuildPeripheralSkirt(parent, materials.PeripheralTerrainMaterial);
            return terrain;
        }

        private static TerrainData CreateOrUpdateTerrainData(LabMaterialFactory.LabMaterialSet materials)
        {
            var data = AssetDatabase.LoadAssetAtPath<TerrainData>(TerrainDataPath);
            if (data == null)
            {
                data = new TerrainData();
                AssetDatabase.CreateAsset(data, TerrainDataPath);
            }

            int res = LabGridConfig.TerrainHeightmapResolution;
            data.heightmapResolution = res;
            data.size = new Vector3(
                LabGridConfig.MapSizeMeters,
                LabGridConfig.TerrainMaxHeight,
                LabGridConfig.MapSizeMeters
            );

            float[,] heights = new float[res, res];
            float invRes = 1f / (res - 1);
            float invMaxH = 1f / LabGridConfig.TerrainMaxHeight;

            for (int z = 0; z < res; z++)
            {
                float worldZ = -LabGridConfig.HalfMapSizeMeters + z * invRes * LabGridConfig.MapSizeMeters;
                for (int x = 0; x < res; x++)
                {
                    float worldX = -LabGridConfig.HalfMapSizeMeters + x * invRes * LabGridConfig.MapSizeMeters;
                    float h = LabTerrainMath.SampleWorldHeight(worldX, worldZ);
                    heights[z, x] = h * invMaxH;
                }
            }

            data.SetHeights(0, 0, heights);

            data.terrainLayers = new[]
            {
                materials.LushGrassLayer,
                materials.ForestFloorLayer,
                materials.CliffRockLayer,
                materials.EarthGravelLayer
            };

            int alphaRes = LabGridConfig.TerrainAlphamapResolution;
            data.alphamapResolution = alphaRes;
            data.baseMapResolution = 1024;

            float[,,] alphamaps = new float[alphaRes, alphaRes, 4];
            float invAlpha = 1f / (alphaRes - 1);

            for (int z = 0; z < alphaRes; z++)
            {
                float nz = z * invAlpha;
                float worldZ = -LabGridConfig.HalfMapSizeMeters + nz * LabGridConfig.MapSizeMeters;
                for (int x = 0; x < alphaRes; x++)
                {
                    float nx = x * invAlpha;
                    float worldX = -LabGridConfig.HalfMapSizeMeters + nx * LabGridConfig.MapSizeMeters;
                    float worldHeight = data.GetInterpolatedHeight(nx, nz);
                    float slope = data.GetSteepness(nx, nz);

                    LabTerrainMath.SampleSplatWeights4(
                        worldX,
                        worldZ,
                        worldHeight,
                        slope,
                        out float wGrass,
                        out float wForest,
                        out float wRock,
                        out float wGravel
                    );

                    alphamaps[z, x, 0] = wGrass;
                    alphamaps[z, x, 1] = wForest;
                    alphamaps[z, x, 2] = wRock;
                    alphamaps[z, x, 3] = wGravel;
                }
            }

            data.SetAlphamaps(0, 0, alphamaps);
            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssets();
            return data;
        }

        private static Material CreateOrUpdateTerrainMaterial()
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Terrain/Lit");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(TerrainMatPath);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, TerrainMatPath);
            }
            else if (shader != null && mat.shader != shader)
            {
                mat.shader = shader;
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void BuildPeripheralSkirt(Transform parent, Material peripheralMaterial)
        {
            Mesh mesh = CreateOrUpdatePeripheralMesh();

            var skirtGo = new GameObject("PeripheralLandscape_20x20km");
            skirtGo.transform.SetParent(parent, false);
            skirtGo.isStatic = true;

            var filter = skirtGo.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;

            var renderer = skirtGo.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = peripheralMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = true;
        }

        /// <summary>
        /// Builds a hollow square-ring mesh from ±2,000 m out to ±10,000 m using concentric
        /// progressive rings so the inner seam matches the playable terrain cleanly.
        /// </summary>
        private static Mesh CreateOrUpdatePeripheralMesh()
        {
            float inner = LabGridConfig.HalfMapSizeMeters;
            float[] ringRadii =
            {
                inner,
                inner + 200f,
                inner + 600f,
                inner + 1400f,
                inner + 3000f,
                inner + 5500f,
                LabGridConfig.PeripheralOuterHalfSize
            };

            const int segmentsPerSide = 64;
            int vertsPerRing = segmentsPerSide * 4;

            var vertices = new List<Vector3>(ringRadii.Length * vertsPerRing);
            var uvs = new List<Vector2>(ringRadii.Length * vertsPerRing);
            var triangles = new List<int>((ringRadii.Length - 1) * vertsPerRing * 6);

            for (int r = 0; r < ringRadii.Length; r++)
            {
                float half = ringRadii[r];
                for (int i = 0; i < vertsPerRing; i++)
                {
                    Vector2 xz = SampleSquarePerimeter(half, i, segmentsPerSide);
                    float y = LabTerrainMath.SampleWorldHeight(xz.x, xz.y);
                    // Slightly tuck the inner seam 0.08 m only away from ring 0 to avoid z-fighting
                    if (r == 0)
                    {
                        y -= 0.05f;
                    }

                    vertices.Add(new Vector3(xz.x, y, xz.y));
                    uvs.Add(new Vector2(
                        (xz.x + LabGridConfig.PeripheralOuterHalfSize) / (LabGridConfig.PeripheralOuterHalfSize * 2f),
                        (xz.y + LabGridConfig.PeripheralOuterHalfSize) / (LabGridConfig.PeripheralOuterHalfSize * 2f)
                    ));
                }
            }

            for (int r = 0; r < ringRadii.Length - 1; r++)
            {
                int ringStart = r * vertsPerRing;
                int nextRingStart = (r + 1) * vertsPerRing;

                for (int i = 0; i < vertsPerRing; i++)
                {
                    int next = (i + 1) % vertsPerRing;

                    int a = ringStart + i;
                    int b = ringStart + next;
                    int c = nextRingStart + i;
                    int d = nextRingStart + next;

                    // Clockwise winding viewed from +Y (normals pointing up)
                    triangles.Add(a);
                    triangles.Add(b);
                    triangles.Add(c);

                    triangles.Add(b);
                    triangles.Add(d);
                    triangles.Add(c);
                }
            }

            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(PeripheralMeshPath);
            if (mesh == null)
            {
                mesh = new Mesh { name = "LabPeripheralTerrainMesh" };
                AssetDatabase.CreateAsset(mesh, PeripheralMeshPath);
            }
            else
            {
                mesh.Clear();
            }

            mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            EditorUtility.SetDirty(mesh);
            AssetDatabase.SaveAssets();
            return mesh;
        }

        private static Vector2 SampleSquarePerimeter(float half, int index, int segmentsPerSide)
        {
            int side = index / segmentsPerSide;
            float t = (index % segmentsPerSide) / (float)segmentsPerSide;
            float span = Mathf.Lerp(-half, half, t);

            return side switch
            {
                0 => new Vector2(span, -half),   // South edge: West -> East
                1 => new Vector2(half, span),    // East edge: South -> North
                2 => new Vector2(-span, half),   // North edge: East -> West
                _ => new Vector2(-half, -span)   // West edge: North -> South
            };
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
