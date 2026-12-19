using UnityEngine;

namespace AirportDominion.Lab
{
    /// <summary>
    /// Deterministic terrain elevation and surface blend functions shared by both the
    /// 4 x 4 km playable Unity Terrain and the 20 x 20 km peripheral horizon skirt,
    /// guaranteeing a seamless transition at the playable border.
    /// </summary>
    public static class LabTerrainMath
    {
        // Flat airport construction basin (covers runway, taxiway, apron, and expansion buffer)
        private const float BasinMinX = -760f;
        private const float BasinMaxX = 760f;
        private const float BasinMinZ = -180f;
        private const float BasinMaxZ = 330f;
        private const float BasinBlendWidth = 340f;

        public static float SampleWorldHeight(float worldX, float worldZ)
        {
            float baseElevation = LabGridConfig.AirportElevation;

            // Broad valley slope and natural regional macro-relief
            float macro = Fbm(worldX * 0.00038f + 11.3f, worldZ * 0.00038f + 27.9f, 4);
            float medium = Fbm(worldX * 0.00145f + 53.1f, worldZ * 0.00145f + 19.7f, 3);
            float detail = Fbm(worldX * 0.0052f + 101.4f, worldZ * 0.0052f + 77.2f, 2);

            // Gentle northern and western ridges, softer open floodplain toward south-east
            float northRidge = SmoothStep(350f, 2400f, worldZ) * 44f;
            float westRidge = SmoothStep(-450f, -2400f, worldX) * 28f;
            float eastUplift = SmoothStep(750f, 2600f, worldX) * 22f;
            float southValley = SmoothStep(-300f, -2100f, worldZ) * -7f;

            float naturalHeight = baseElevation
                + (macro - 0.48f) * 34f
                + (medium - 0.5f) * 11f
                + (detail - 0.5f) * 2.2f
                + northRidge
                + westRidge
                + eastUplift
                + southValley;

            // Peripheral distant hills beyond the 4 x 4 km playable border for skyline depth
            float edgeDist = Mathf.Max(
                Mathf.Abs(worldX) - LabGridConfig.HalfMapSizeMeters,
                Mathf.Abs(worldZ) - LabGridConfig.HalfMapSizeMeters
            );
            if (edgeDist > 0f)
            {
                float outerFactor = SmoothStep(0f, 4500f, edgeDist);
                float distantRidges = Fbm(worldX * 0.00022f + 4.7f, worldZ * 0.00022f + 9.2f, 3);
                naturalHeight += outerFactor * (14f + distantRidges * 48f);
            }

            // Smoothly flatten the central airport basin to exact AirportElevation
            float distToBasin = DistanceToRect(worldX, worldZ, BasinMinX, BasinMaxX, BasinMinZ, BasinMaxZ);
            float basinBlend = SmoothStep(0f, BasinBlendWidth, distToBasin);

            float finalHeight = Mathf.Lerp(baseElevation, naturalHeight, basinBlend);
            return Mathf.Clamp(finalHeight, 2f, LabGridConfig.TerrainMaxHeight - 2f);
        }

        /// <summary>
        /// Computes normalized splat weights: [0] Meadow (fine), [1] Meadow (macro variation), [2] Soil.
        /// </summary>
        public static void SampleSplatWeights(
            float worldX,
            float worldZ,
            float worldHeight,
            float slopeDegrees,
            out float meadowFine,
            out float meadowMacro,
            out float soil)
        {
            float macroPatch = Fbm(worldX * 0.0012f + 7.5f, worldZ * 0.0012f + 13.1f, 3);
            float soilNoise = Fbm(worldX * 0.0028f + 41.2f, worldZ * 0.0028f + 63.8f, 3);

            // Soil appears naturally on steeper slopes, exposed hill crests, and subtle dry patches
            float slopeSoil = SmoothStep(10f, 26f, slopeDegrees) * 0.85f;
            float dryPatchSoil = SmoothStep(0.64f, 0.84f, soilNoise) * 0.35f;

            // Keep the graded runway/apron turf verge slightly groomed (mostly meadow, hint of dry soil)
            float distToBasin = DistanceToRect(worldX, worldZ, BasinMinX, BasinMaxX, BasinMinZ, BasinMaxZ);
            float outsideBasin = SmoothStep(0f, 180f, distToBasin);

            soil = Mathf.Clamp01((slopeSoil + dryPatchSoil) * Mathf.Lerp(0.18f, 1f, outsideBasin));

            float grassRemaining = 1f - soil;
            float macroRatio = SmoothStep(0.32f, 0.72f, macroPatch);
            meadowFine = grassRemaining * (1f - macroRatio * 0.65f);
            meadowMacro = grassRemaining - meadowFine;
        }

        private static float DistanceToRect(float x, float z, float minX, float maxX, float minZ, float maxZ)
        {
            float dx = Mathf.Max(minX - x, 0f, x - maxX);
            float dz = Mathf.Max(minZ - z, 0f, z - maxZ);
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        private static float SmoothStep(float edge0, float edge1, float x)
        {
            float t = Mathf.Clamp01((x - edge0) / (edge1 - edge0));
            return t * t * (3f - 2f * t);
        }

        private static float Fbm(float x, float z, int octaves)
        {
            float sum = 0f;
            float amp = 0.5f;
            float freq = 1f;
            float norm = 0f;

            for (int i = 0; i < octaves; i++)
            {
                sum += Mathf.PerlinNoise(x * freq, z * freq) * amp;
                norm += amp;
                amp *= 0.5f;
                freq *= 2.03f;
            }

            return norm > 0f ? sum / norm : 0.5f;
        }
    }
}
