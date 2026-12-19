using UnityEngine;

namespace AirportDominion.Lab
{
    /// <summary>
    /// Shared spatial constants for the Airport Dominion Unity Lab PoC.
    /// 1 Unity unit = 1 meter. Playable map is 4,000 x 4,000 m centered at world origin (0, y, 0).
    /// </summary>
    public static class LabGridConfig
    {
        public const float MapSizeMeters = 4000f;
        public const float HalfMapSizeMeters = MapSizeMeters * 0.5f; // 2000 m
        public const float GridCellSize = 5f;
        public const int GridCellsPerAxis = 800; // 4000 / 5

        public const int TerrainHeightmapResolution = 2049;
        public const int TerrainAlphamapResolution = 1024;
        public const float TerrainMaxHeight = 260f;
        public const float AirportElevation = 42f;

        public const float PeripheralOuterHalfSize = 10000f; // 20 x 20 km horizon extent

        // Runway 09/27 demonstration dimensions (aligned to 5 m grid)
        public const float RunwayLength = 1200f;
        public const float RunwayWidth = 30f;
        public const float RunwayShoulderWidth = 3f;
        public const float RunwayCenterZ = 0f;

        // Parallel taxiway & connectors (25 m width, aligned to 5 m grid)
        public const float TaxiwayWidth = 25f;
        public const float ParallelTaxiwayZ = 95f;
        public const float WestConnectorX = -320f;
        public const float EastConnectorX = 260f;
        public const float ApronConnectorX = 120f;

        // Concrete apron (190 x 105 m, aligned to 5 m grid)
        public const float ApronMinX = 25f;
        public const float ApronMaxX = 215f;
        public const float ApronMinZ = 125f;
        public const float ApronMaxZ = 230f;

        // Parking stands (25 x 30 m each, aligned to 5 m grid)
        public const float StandWidth = 25f;
        public const float StandDepth = 30f;
        public const float StandCenterZ = 185f;
        public static readonly float[] StandCenterXs = { 65f, 120f, 175f };

        public static Vector3 SnapToGrid(Vector3 worldPos)
        {
            return new Vector3(
                Mathf.Round(worldPos.x / GridCellSize) * GridCellSize,
                worldPos.y,
                Mathf.Round(worldPos.z / GridCellSize) * GridCellSize
            );
        }

        public static Vector2Int WorldToCell(Vector3 worldPos)
        {
            int cx = Mathf.FloorToInt((worldPos.x + HalfMapSizeMeters) / GridCellSize);
            int cz = Mathf.FloorToInt((worldPos.z + HalfMapSizeMeters) / GridCellSize);
            return new Vector2Int(
                Mathf.Clamp(cx, 0, GridCellsPerAxis - 1),
                Mathf.Clamp(cz, 0, GridCellsPerAxis - 1)
            );
        }
    }
}
