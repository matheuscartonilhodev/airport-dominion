using UnityEngine;

namespace AirportDominion.Lab
{
    /// <summary>
    /// Deterministic terrain elevation, forest biome density, infrastructure exclusion, and 4-layer
    /// splatmap math shared across playable 4 x 4 km Terrain, 20 x 20 km peripheral horizon, and 3D vegetation.
    /// </summary>
    public static class LabTerrainMath
    {
        // Flat airport construction basin (covers runway, taxiway, apron, and expansion buffer)
        private const float BasinMinX = -750f;
        private const float BasinMaxX = 750f;
        private const float BasinMinZ = -170f;
        private const float BasinMaxZ = 325f;
        private const float BasinBlendWidth = 360f;

        public static float SampleWorldHeight(float worldX, float worldZ)
        {
            float baseElevation = LabGridConfig.AirportElevation;

            // Multi-scale organic terrain: broad hills + ridged crests + medium undulations + fine micro-relief
            float macro = Fbm(worldX * 0.00036f + 11.3f, worldZ * 0.00036f + 27.9f, 4);
            float ridgeNoise = RidgedFbm(worldX * 0.00055f + 83.4f, worldZ * 0.00055f + 41.6f, 3);
            float medium = Fbm(worldX * 0.00165f + 53.1f, worldZ * 0.00165f + 19.7f, 3);
            float fine = Fbm(worldX * 0.0062f + 101.4f, worldZ * 0.0062f + 77.2f, 2);

            // Regional macro topography: rolling northern/western hills, open southeastern valley with swale
            float northRidge = SmoothStep(360f, 2350f, worldZ) * (36f + ridgeNoise * 24f);
            float westRidge = SmoothStep(-460f, -2350f, worldX) * (22f + ridgeNoise * 16f);
            float eastUplift = SmoothStep(760f, 2500f, worldX) * (18f + ridgeNoise * 14f);
            float southValley = SmoothStep(-280f, -2050f, worldZ) * -8.5f;

            // Natural meandering drainage swale across the southern meadow (gives subtle real landscape flow)
            float swaleCurveZ = SampleSwaleCenterZ(worldX);
            float distToSwale = Mathf.Abs(worldZ - swaleCurveZ);
            float swaleCarve = (1f - SmoothStep(40f, 280f, distToSwale)) * -4.2f;

            float naturalHeight = baseElevation
                + (macro - 0.48f) * 32f
                + (medium - 0.5f) * 11.5f
                + (fine - 0.5f) * 2.8f
                + northRidge
                + westRidge
                + eastUplift
                + southValley
                + swaleCarve;

            // Peripheral distant hills beyond the 4 x 4 km playable border for atmospheric horizon skyline
            float edgeDist = Mathf.Max(
                Mathf.Abs(worldX) - LabGridConfig.HalfMapSizeMeters,
                Mathf.Abs(worldZ) - LabGridConfig.HalfMapSizeMeters
            );
            if (edgeDist > 0f)
            {
                float outerFactor = SmoothStep(0f, 4400f, edgeDist);
                float distantRidges = RidgedFbm(worldX * 0.00024f + 4.7f, worldZ * 0.00024f + 9.2f, 3);
                naturalHeight += outerFactor * (14f + distantRidges * 58f);
            }

            // Organic warped distance to airport basin so the graded plateau blends naturally into hills
            float warp = (Fbm(worldX * 0.0022f + 17.3f, worldZ * 0.0022f + 31.8f, 2) - 0.5f) * 110f;
            float distToBasin = Mathf.Max(0f, DistanceToRect(worldX, worldZ, BasinMinX, BasinMaxX, BasinMinZ, BasinMaxZ) + warp);
            float basinBlend = SmoothStep(0f, BasinBlendWidth, distToBasin);

            // Keep runway/taxiway/apron footprint strictly flat (zero warp inside inner safety core)
            float strictCoreDist = DistanceToRect(worldX, worldZ, -680f, 680f, -95f, 275f);
            float coreLock = SmoothStep(0f, 75f, strictCoreDist);
            basinBlend *= coreLock;

            float finalHeight = Mathf.Lerp(baseElevation, naturalHeight, basinBlend);
            return Mathf.Clamp(finalHeight, 2f, LabGridConfig.TerrainMaxHeight - 2f);
        }

        public static float SampleSwaleCenterZ(float worldX)
        {
            return -680f + Mathf.Sin(worldX * 0.0017f) * 210f + Mathf.Cos(worldX * 0.0007f) * 110f;
        }

        /// <summary>
        /// Deterministic forest grove density in [0, 1], driven by organic domain-warped noise,
        /// moisture along valleys/slopes, and automatic clearing around airport infrastructure.
        /// </summary>
        public static float SampleForestDensity(float worldX, float worldZ, float worldHeight, float slopeDegrees)
        {
            if (!IsClearOfAirportInfrastructure(worldX, worldZ, extraMargin: 28f))
            {
                return 0f;
            }

            // Domain warp creates organic irregular woodland silhouettes and natural clearings
            float wx = worldX + (Fbm(worldX * 0.0013f + 3.1f, worldZ * 0.0013f + 9.4f, 2) - 0.5f) * 260f;
            float wz = worldZ + (Fbm(worldX * 0.0013f + 29.7f, worldZ * 0.0013f + 14.2f, 2) - 0.5f) * 260f;

            float groveMacro = Fbm(wx * 0.00105f + 71.2f, wz * 0.00105f + 18.6f, 3);
            float groveEdge = Fbm(wx * 0.0034f + 12.8f, wz * 0.0034f + 44.1f, 2);
            float combined = groveMacro * 0.78f + groveEdge * 0.22f;

            // Favor hills, drainage flanks, and perimeter zones; leave natural open clearings in the valley
            float distFromAirport = DistanceToRect(worldX, worldZ, -660f, 660f, -65f, 255f);
            float airportClearance = SmoothStep(24f, 155f, distFromAirport);
            float slopeMask = 1f - SmoothStep(24f, 36f, slopeDegrees);

            // Slightly richer woodland density near playable borders to frame the map organically
            float borderFrame = SmoothStep(1150f, 1950f, Mathf.Max(Mathf.Abs(worldX), Mathf.Abs(worldZ))) * 0.16f;

            float rawDensity = SmoothStep(0.47f, 0.73f, combined + borderFrame);
            return Mathf.Clamp01(rawDensity * airportClearance * slopeMask);
        }

        /// <summary>
        /// Returns true when (worldX, worldZ) is safely outside runway clearway, taxiways, apron, and stands.
        /// </summary>
        public static bool IsClearOfAirportInfrastructure(float worldX, float worldZ, float extraMargin)
        {
            // Runway 09/27 + clearway & obstacle-free lateral strip
            float rwyHalfLen = LabGridConfig.RunwayLength * 0.5f + 85f + extraMargin;
            float rwyHalfW = LabGridConfig.RunwayWidth * 0.5f + 36f + extraMargin;
            if (Mathf.Abs(worldX) <= rwyHalfLen && Mathf.Abs(worldZ - LabGridConfig.RunwayCenterZ) <= rwyHalfW)
            {
                return false;
            }

            // Taxiway + apron operational zone
            float opsMinX = LabGridConfig.WestConnectorX - LabGridConfig.TaxiwayWidth * 0.5f - 24f - extraMargin;
            float opsMaxX = LabGridConfig.EastConnectorX + LabGridConfig.TaxiwayWidth * 0.5f + 24f + extraMargin;
            float opsMinZ = LabGridConfig.RunwayCenterZ - 10f;
            float opsMaxZ = LabGridConfig.ParallelTaxiwayZ + LabGridConfig.TaxiwayWidth * 0.5f + 22f + extraMargin;
            if (worldX >= opsMinX && worldX <= opsMaxX && worldZ >= opsMinZ && worldZ <= opsMaxZ)
            {
                return false;
            }

            // Concrete apron + service road + north terminal staging reserve
            float aprMinX = LabGridConfig.ApronMinX - 28f - extraMargin;
            float aprMaxX = LabGridConfig.ApronMaxX + 28f + extraMargin;
            float aprMinZ = LabGridConfig.ApronMinZ - 24f - extraMargin;
            float aprMaxZ = LabGridConfig.ApronMaxZ + 36f + extraMargin;
            if (worldX >= aprMinX && worldX <= aprMaxX && worldZ >= aprMinZ && worldZ <= aprMaxZ)
            {
                return false;
            }

            return true;
        }

        /// <summary>
        /// Computes normalized 4-layer splat weights:
        /// [0] MeadowLush, [1] MeadowDry, [2] SoilEarth, [3] ForestFloor.
        /// </summary>
        public static void SampleSplatWeights4(
            float worldX,
            float worldZ,
            float worldHeight,
            float slopeDegrees,
            out float meadowLush,
            out float meadowDry,
            out float soilEarth,
            out float forestFloor)
        {
            float macroPatch = Fbm(worldX * 0.00115f + 7.5f, worldZ * 0.00115f + 13.1f, 3);
            float microVar = Fbm(worldX * 0.0042f + 61.3f, worldZ * 0.0042f + 22.9f, 2);
            float soilNoise = Fbm(worldX * 0.0029f + 41.2f, worldZ * 0.0029f + 63.8f, 3);
            float forestDensity = SampleForestDensity(worldX, worldZ, worldHeight, slopeDegrees);

            // Exposed soil on steeper slopes, embankment cuts, and drier upland pockets
            float slopeSoil = SmoothStep(9.5f, 24f, slopeDegrees) * 0.85f;
            float dryPatchSoil = SmoothStep(0.66f, 0.86f, soilNoise) * 0.30f;

            // Subtle graded verge soil right along the airport pavement edges
            bool nearPavement = !IsClearOfAirportInfrastructure(worldX, worldZ, extraMargin: 6f);
            float vergeSoil = nearPavement ? 0.14f : 0f;

            // Dark organic humus beneath tree canopies so groves feel grounded
            forestFloor = Mathf.Clamp01(SmoothStep(0.18f, 0.72f, forestDensity) * 0.78f);

            float distToBasin = DistanceToRect(worldX, worldZ, BasinMinX, BasinMaxX, BasinMinZ, BasinMaxZ);
            float outsideBasin = SmoothStep(0f, 160f, distToBasin);
            soilEarth = Mathf.Clamp01((slopeSoil + dryPatchSoil) * Mathf.Lerp(0.16f, 1f, outsideBasin) + vergeSoil);
            soilEarth *= 1f - forestFloor * 0.65f;

            float nonGrass = Mathf.Clamp01(forestFloor + soilEarth);
            if (nonGrass > 0.96f)
            {
                float norm = 0.96f / nonGrass;
                forestFloor *= norm;
                soilEarth *= norm;
                nonGrass = 0.96f;
            }

            float grassRemaining = 1f - nonGrass;
            float dryRatio = SmoothStep(0.30f, 0.72f, macroPatch * 0.75f + microVar * 0.25f);
            // Slightly greener near lower moisture swales, drier on elevated ridges
            float elevationDryness = SmoothStep(24f, 65f, worldHeight) * 0.28f;
            dryRatio = Mathf.Clamp01(dryRatio * 0.72f + elevationDryness);

            meadowDry = grassRemaining * dryRatio;
            meadowLush = grassRemaining - meadowDry;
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

        private static float RidgedFbm(float x, float z, int octaves)
        {
            float sum = 0f;
            float amp = 0.5f;
            float freq = 1f;
            float norm = 0f;

            for (int i = 0; i < octaves; i++)
            {
                float n = Mathf.PerlinNoise(x * freq, z * freq);
                float ridge = 1f - Mathf.Abs(n * 2f - 1f);
                sum += ridge * ridge * amp;
                norm += amp;
                amp *= 0.5f;
                freq *= 2.07f;
            }

            return norm > 0f ? sum / norm : 0.5f;
        }
    }
}
