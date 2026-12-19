using UnityEngine;

namespace AirportDominion.Core.Grid
{
    /// <summary>
    /// Pure XZ logical grid (5 x 5 m cells) centered at world origin.
    /// Maintains exact boundary parity with the Godot reference (world_grid.gd):
    /// the exact outer border maps to the edge cell, and any point outside returns NoCell.
    /// </summary>
    public sealed class WorldGrid
    {
        public const float CellSize = 5f;
        public const float CellAreaSqM = CellSize * CellSize;
        public const int DefaultMapCells = 800;
        public const int DefaultSectorSizeCells = 100; // 500 m sectors

        public static readonly Vector2Int NoCell = new Vector2Int(-1, -1);

        public Vector2Int Dimensions { get; }
        public Vector2 ExtentMeters { get; }
        public Vector2 BoundsMin { get; }
        public Vector2 BoundsMax { get; }

        public WorldGrid(Vector2Int mapCells)
        {
            Dimensions = new Vector2Int(
                Mathf.Max(1, mapCells.x),
                Mathf.Max(1, mapCells.y)
            );
            ExtentMeters = new Vector2(Dimensions.x * CellSize, Dimensions.y * CellSize);
            BoundsMin = -ExtentMeters * 0.5f;
            BoundsMax = ExtentMeters * 0.5f;
        }

        public WorldGrid(int cellsX = DefaultMapCells, int cellsZ = DefaultMapCells)
            : this(new Vector2Int(cellsX, cellsZ))
        {
        }

        public Vector2Int CellAt(Vector2 worldXZ)
        {
            if (float.IsNaN(worldXZ.x) || float.IsNaN(worldXZ.y) ||
                worldXZ.x < BoundsMin.x || worldXZ.x > BoundsMax.x ||
                worldXZ.y < BoundsMin.y || worldXZ.y > BoundsMax.y)
            {
                return NoCell;
            }

            int cx = Mathf.FloorToInt((worldXZ.x - BoundsMin.x) / CellSize);
            int cz = Mathf.FloorToInt((worldXZ.y - BoundsMin.y) / CellSize);

            return new Vector2Int(
                Mathf.Min(cx, Dimensions.x - 1),
                Mathf.Min(cz, Dimensions.y - 1)
            );
        }

        public Vector2Int CellAt(Vector3 worldPosition)
        {
            return CellAt(new Vector2(worldPosition.x, worldPosition.z));
        }

        public Vector2 CellOrigin(Vector2Int cell)
        {
            return new Vector2(
                BoundsMin.x + cell.x * CellSize,
                BoundsMin.y + cell.y * CellSize
            );
        }

        public Vector2 CellCenter(Vector2Int cell)
        {
            Vector2 origin = CellOrigin(cell);
            return new Vector2(origin.x + CellSize * 0.5f, origin.y + CellSize * 0.5f);
        }

        public bool IsInside(Vector2Int cell)
        {
            return cell.x >= 0 && cell.x < Dimensions.x
                && cell.y >= 0 && cell.y < Dimensions.y;
        }

        public bool IsRectInside(GridRect rect)
        {
            return !rect.IsEmpty
                && rect.MinX >= 0 && rect.MaxXExclusive <= Dimensions.x
                && rect.MinZ >= 0 && rect.MaxZExclusive <= Dimensions.y;
        }

        public Vector2Int CellToSector(Vector2Int cell, int sectorSizeCells = DefaultSectorSizeCells)
        {
            int size = Mathf.Max(1, sectorSizeCells);
            return new Vector2Int(
                Mathf.Clamp(cell.x / size, 0, Mathf.Max(0, (Dimensions.x - 1) / size)),
                Mathf.Clamp(cell.y / size, 0, Mathf.Max(0, (Dimensions.y - 1) / size))
            );
        }
    }
}
