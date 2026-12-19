using System;
using UnityEngine;

namespace AirportDominion.Lab
{
    /// <summary>
    /// Flat-serialized spatial dataset of 3D vegetation instances grouped into 500 x 500 m sectors
    /// for zero-allocation GPU instanced rendering (Graphics.RenderMeshInstanced) with distance/zoom LODs.
    /// </summary>
    [CreateAssetMenu(fileName = "LabVegetationData", menuName = "Airport Dominion/Lab Vegetation Data")]
    public sealed class LabVegetationData : ScriptableObject
    {
        [Serializable]
        public sealed class SpeciesDef
        {
            public string id;
            public Mesh trunkLod0;
            public Mesh trunkLod1;
            public Mesh trunkLod2;
            public Mesh foliageLod0;
            public Mesh foliageLod1;
            public Mesh foliageLod2;
            public Material trunkMaterial;
            public Material foliageMaterial;
            public bool castShadows = true;
            public float lod0MaxOrthoSize = 110f;
            public float lod1MaxOrthoSize = 290f;
            public float maxCullOrthoSize = 900f;
            public float maxCullDistanceFromFocus = 2800f;
        }

        [Serializable]
        public struct SectorSlice
        {
            public Vector3 boundsCenter;
            public Vector3 boundsSize;
            public int speciesIndex;
            public int startIndex;
            public int count;
        }

        public SpeciesDef[] species = Array.Empty<SpeciesDef>();
        public SectorSlice[] sectors = Array.Empty<SectorSlice>();
        public Matrix4x4[] allMatrices = Array.Empty<Matrix4x4>();

        public int totalTrees;
        public int totalShrubs;
        public int totalGroundCover;
        public int sectorSizeMeters = 500;
    }
}
