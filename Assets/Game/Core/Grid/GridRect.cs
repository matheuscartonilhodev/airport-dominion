using System;
using UnityEngine;

namespace AirportDominion.Core.Grid
{
    /// <summary>
    /// Immutable axis-aligned rectangle in logical grid coordinates (Min inclusive, Max exclusive).
    /// </summary>
    [Serializable]
    public readonly struct GridRect : IEquatable<GridRect>
    {
        public readonly int MinX;
        public readonly int MinZ;
        public readonly int SizeX;
        public readonly int SizeZ;

        public int MaxXExclusive => MinX + SizeX;
        public int MaxZExclusive => MinZ + SizeZ;
        public int CellCount => IsEmpty ? 0 : SizeX * SizeZ;
        public bool IsEmpty => SizeX <= 0 || SizeZ <= 0;

        public GridRect(int minX, int minZ, int sizeX, int sizeZ)
        {
            MinX = minX;
            MinZ = minZ;
            SizeX = sizeX;
            SizeZ = sizeZ;
        }

        public static GridRect FromMinMaxInclusive(Vector2Int a, Vector2Int b)
        {
            int minX = Mathf.Min(a.x, b.x);
            int maxX = Mathf.Max(a.x, b.x);
            int minZ = Mathf.Min(a.y, b.y);
            int maxZ = Mathf.Max(a.y, b.y);
            return new GridRect(minX, minZ, maxX - minX + 1, maxZ - minZ + 1);
        }

        public float AreaSqM(float cellSizeMeters = WorldGrid.CellSize)
        {
            return CellCount * cellSizeMeters * cellSizeMeters;
        }

        public bool Contains(Vector2Int cell)
        {
            return !IsEmpty
                && cell.x >= MinX && cell.x < MaxXExclusive
                && cell.y >= MinZ && cell.y < MaxZExclusive;
        }

        public bool Overlaps(GridRect other)
        {
            if (IsEmpty || other.IsEmpty) return false;
            return MinX < other.MaxXExclusive && MaxXExclusive > other.MinX
                && MinZ < other.MaxZExclusive && MaxZExclusive > other.MinZ;
        }

        public bool TouchesOrOverlaps(GridRect other)
        {
            if (IsEmpty || other.IsEmpty) return false;
            bool xOverlap = MinX < other.MaxXExclusive && MaxXExclusive > other.MinX;
            bool zOverlap = MinZ < other.MaxZExclusive && MaxZExclusive > other.MinZ;
            bool xTouch = MinX <= other.MaxXExclusive && MaxXExclusive >= other.MinX;
            bool zTouch = MinZ <= other.MaxZExclusive && MaxZExclusive >= other.MinZ;
            return (xOverlap && zTouch) || (zOverlap && xTouch);
        }

        public bool Equals(GridRect other)
        {
            return MinX == other.MinX && MinZ == other.MinZ && SizeX == other.SizeX && SizeZ == other.SizeZ;
        }

        public override bool Equals(object obj) => obj is GridRect other && Equals(other);

        public override int GetHashCode() => HashCode.Combine(MinX, MinZ, SizeX, SizeZ);

        public static bool operator ==(GridRect left, GridRect right) => left.Equals(right);
        public static bool operator !=(GridRect left, GridRect right) => !left.Equals(right);

        public override string ToString() => $"GridRect({MinX},{MinZ} {SizeX}x{SizeZ})";
    }
}
