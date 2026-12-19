using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace AirportDominion.Lab.Editor
{
    /// <summary>
    /// Builds clean, non-stretched metric-UV meshes for flat aviation pavements and crisp painted markings.
    /// </summary>
    public static class LabMeshPrimitives
    {
        public struct RectSpec
        {
            public float CenterX;
            public float CenterZ;
            public float SizeX;
            public float SizeZ;

            public RectSpec(float centerX, float centerZ, float sizeX, float sizeZ)
            {
                CenterX = centerX;
                CenterZ = centerZ;
                SizeX = sizeX;
                SizeZ = sizeZ;
            }
        }

        public static Mesh SaveOrUpdateMeshAsset(string assetPath, Mesh source)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(source, assetPath);
                return source;
            }

            existing.Clear();
            existing.indexFormat = source.indexFormat;
            existing.vertices = source.vertices;
            existing.normals = source.normals;
            existing.uv = source.uv;
            existing.triangles = source.triangles;
            existing.RecalculateBounds();
            Object.DestroyImmediate(source);
            EditorUtility.SetDirty(existing);
            return existing;
        }

        /// <summary>
        /// Builds a solid slab with top face at local Y = topY and skirt down to Y = bottomY,
        /// using uniform metric UV tiling (1 UV unit = metersPerTile meters).
        /// </summary>
        public static Mesh CreateMetricSlabMesh(
            string name,
            IReadOnlyList<RectSpec> rects,
            float topY,
            float bottomY,
            float metersPerTile)
        {
            var vertices = new List<Vector3>(rects.Count * 20);
            var normals = new List<Vector3>(rects.Count * 20);
            var uvs = new List<Vector2>(rects.Count * 20);
            var triangles = new List<int>(rects.Count * 30);

            float invTile = 1f / Mathf.Max(0.1f, metersPerTile);

            foreach (RectSpec r in rects)
            {
                float minX = r.CenterX - r.SizeX * 0.5f;
                float maxX = r.CenterX + r.SizeX * 0.5f;
                float minZ = r.CenterZ - r.SizeZ * 0.5f;
                float maxZ = r.CenterZ + r.SizeZ * 0.5f;

                // Top face (+Y)
                AddQuad(
                    vertices, normals, uvs, triangles,
                    new Vector3(minX, topY, minZ),
                    new Vector3(minX, topY, maxZ),
                    new Vector3(maxX, topY, maxZ),
                    new Vector3(maxX, topY, minZ),
                    Vector3.up,
                    new Vector2(minX * invTile, minZ * invTile),
                    new Vector2(minX * invTile, maxZ * invTile),
                    new Vector2(maxX * invTile, maxZ * invTile),
                    new Vector2(maxX * invTile, minZ * invTile)
                );

                // Skirt faces around perimeter (prevents edge gaps on gentle transitions)
                AddSkirtEdge(vertices, normals, uvs, triangles, new Vector3(minX, topY, minZ), new Vector3(maxX, topY, minZ), bottomY, Vector3.back, invTile);
                AddSkirtEdge(vertices, normals, uvs, triangles, new Vector3(maxX, topY, minZ), new Vector3(maxX, topY, maxZ), bottomY, Vector3.right, invTile);
                AddSkirtEdge(vertices, normals, uvs, triangles, new Vector3(maxX, topY, maxZ), new Vector3(minX, topY, maxZ), bottomY, Vector3.forward, invTile);
                AddSkirtEdge(vertices, normals, uvs, triangles, new Vector3(minX, topY, maxZ), new Vector3(minX, topY, minZ), bottomY, Vector3.left, invTile);
            }

            var mesh = new Mesh { name = name };
            if (vertices.Count > 65000)
            {
                mesh.indexFormat = IndexFormat.UInt32;
            }

            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// Builds a flat upward-facing combined mesh of painted markings at local Y = yLevel.
        /// </summary>
        public static Mesh CreateFlatMarkingsMesh(string name, IReadOnlyList<RectSpec> rects, float yLevel)
        {
            var vertices = new List<Vector3>(rects.Count * 4);
            var normals = new List<Vector3>(rects.Count * 4);
            var uvs = new List<Vector2>(rects.Count * 4);
            var triangles = new List<int>(rects.Count * 6);

            foreach (RectSpec r in rects)
            {
                float minX = r.CenterX - r.SizeX * 0.5f;
                float maxX = r.CenterX + r.SizeX * 0.5f;
                float minZ = r.CenterZ - r.SizeZ * 0.5f;
                float maxZ = r.CenterZ + r.SizeZ * 0.5f;

                AddQuad(
                    vertices, normals, uvs, triangles,
                    new Vector3(minX, yLevel, minZ),
                    new Vector3(minX, yLevel, maxZ),
                    new Vector3(maxX, yLevel, maxZ),
                    new Vector3(maxX, yLevel, minZ),
                    Vector3.up,
                    new Vector2(0f, 0f),
                    new Vector2(0f, 1f),
                    new Vector2(1f, 1f),
                    new Vector2(1f, 0f)
                );
            }

            var mesh = new Mesh { name = name };
            if (vertices.Count > 65000)
            {
                mesh.indexFormat = IndexFormat.UInt32;
            }

            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void AddSkirtEdge(
            List<Vector3> vertices,
            List<Vector3> normals,
            List<Vector2> uvs,
            List<int> triangles,
            Vector3 topA,
            Vector3 topB,
            float bottomY,
            Vector3 normal,
            float invTile)
        {
            Vector3 botA = new Vector3(topA.x, bottomY, topA.z);
            Vector3 botB = new Vector3(topB.x, bottomY, topB.z);
            float len = Vector3.Distance(topA, topB) * invTile;
            float h = Mathf.Abs(topA.y - bottomY) * invTile;

            AddQuad(
                vertices, normals, uvs, triangles,
                botA, topA, topB, botB,
                normal,
                new Vector2(0f, 0f),
                new Vector2(0f, h),
                new Vector2(len, h),
                new Vector2(len, 0f)
            );
        }

        private static void AddQuad(
            List<Vector3> vertices,
            List<Vector3> normals,
            List<Vector2> uvs,
            List<int> triangles,
            Vector3 v0,
            Vector3 v1,
            Vector3 v2,
            Vector3 v3,
            Vector3 normal,
            Vector2 uv0,
            Vector2 uv1,
            Vector2 uv2,
            Vector2 uv3)
        {
            int idx = vertices.Count;
            vertices.Add(v0);
            vertices.Add(v1);
            vertices.Add(v2);
            vertices.Add(v3);

            normals.Add(normal);
            normals.Add(normal);
            normals.Add(normal);
            normals.Add(normal);

            uvs.Add(uv0);
            uvs.Add(uv1);
            uvs.Add(uv2);
            uvs.Add(uv3);

            triangles.Add(idx + 0);
            triangles.Add(idx + 1);
            triangles.Add(idx + 2);

            triangles.Add(idx + 0);
            triangles.Add(idx + 2);
            triangles.Add(idx + 3);
        }
    }
}
