using UnityEngine;

namespace AirportDominion.Lab
{
    /// <summary>
    /// Deterministic dramatic relief, tight airport grading pad, steep rocky ridges close enough
    /// to frame the airport valley, organic non-rectangular forest clearing, and 4-layer splatmap math.
    /// </summary>
    public static class LabTerrainMath
    {
        public const float CoreMinX = -655f;
        public const float CoreMaxX = 655f;
        public const float CoreMinZ = -58f;
        public const float CoreMaxZ = 250f;
        private const float GradingBlendMin = 55f;
        private const float GradingBlendMax = 95f;

        public static float SampleWorldHeight(float worldX, float worldZ)
        {
            float baseElevation = LabGridConfig.AirportElevation;

            float macro = Fbm(worldX * 0.00042f + 11.3f, worldZ * 0.00042f + 27.9f, 4);
            float ridge = RidgedFbm(worldX * 0.00060f + 83.4f, worldZ * 0.00060f + 41.6f, 4);
            float secondaryRidge = RidgedFbm(worldX * 0.00125f + 19.2f, worldZ * 0.00125f + 67.4f, 3);
            float medium = Fbm(worldX * 0.0022f + 53.1f, worldZ * 0.0022f + 19.7f, 3);
            float fine = Fbm(worldX * 0.0072f + 101.4f, worldZ * 0.0072f + 77.2f, 2);

            // Bold northern mountain wall starting right behind the apron (visible in views 1, 2 & 3!)
            float northMask = SmoothStep(270f, 1180f, worldZ);
            float northMountain = northMask * (64f + ridge * 88f + secondaryRidge * 38f);

            // Rolling western & eastern ridges framing the valley (approach corridor stays safely clear)
            float approachCorridor = 1f - (1f - SmoothStep(95f, 340f, Mathf.Abs(worldZ))) * 0.72f;
            float westHills = SmoothStep(-440f, -1550f, worldX) * (54f + ridge * 68f) * approachCorridor;
            float eastHills = SmoothStep(480f, 1550f, worldX) * (48f + ridge * 62f) * approachCorridor;

            // Southern undulating valley floor dropping below airport elevation then rising to ridges
            float southDip = SmoothStep(-90f, -560f, worldZ) * (1f - SmoothStep(-780f, -1450f, worldZ)) * -28f;
            float southFarHills = SmoothStep(-850f, -1850f, worldZ) * (42f + ridge * 54f);

            // Sculptural ravine meandering across the southern meadow
            float ravineCenterZ = SampleRavineCenterZ(worldX);
            float distToRavine = Mathf.Abs(worldZ - ravineCenterZ);
            float ravineCarve = (1f - SmoothStep(32f, 200f, distToRavine)) * -14f;

            float rawHills = (macro - 0.45f) * 32f
                + (medium - 0.5f) * 16f
                + (fine - 0.5f) * 3.8f
                + northMountain
                + westHills
                + eastHills
                + southDip
                + southFarHills
                + ravineCarve;

            float strata = Mathf.Sin((baseElevation + rawHills) * 0.16f) * 1.6f * SmoothStep(18f, 65f, rawHills);
            float naturalHeight = baseElevation + rawHills + strata;

            // Peripheral mountain ring beyond ±2,000 m
            float edgeDist = Mathf.Max(
                Mathf.Abs(worldX) - LabGridConfig.HalfMapSizeMeters,
                Mathf.Abs(worldZ) - LabGridConfig.HalfMapSizeMeters
            );
            if (edgeDist > 0f)
            {
                float outerFactor = SmoothStep(0f, 4000f, edgeDist);
                float distantPeaks = RidgedFbm(worldX * 0.00024f + 4.7f, worldZ * 0.00024f + 9.2f, 4);
                naturalHeight += outerFactor * (26f + distantPeaks * 96f);
            }

            // Tight organic grading embankment around the airport plateau
            float coreDist = DistanceToRect(worldX, worldZ, CoreMinX, CoreMaxX, CoreMinZ, CoreMaxZ);
            float edgeWarp = (Fbm(worldX * 0.0040f + 17.3f, worldZ * 0.0040f + 31.8f, 2) - 0.5f) * 30f;
            float blendSpan = Mathf.Lerp(GradingBlendMin, GradingBlendMax, Fbm(worldX * 0.0022f + 9f, worldZ * 0.0022f + 5f, 2));
            float adjustedDist = Mathf.Max(0f, coreDist + edgeWarp * SmoothStep(16f, 60f, coreDist));
            float basinBlend = SmoothStep(0f, blendSpan, adjustedDist);

            // Strictly flat inside infrastructure rectangle (zero bump on runway/taxiway/apron)
            float innerLock = SmoothStep(0f, 18f, coreDist);
            basinBlend *= innerLock;

            float finalHeight = Mathf.Lerp(baseElevation, naturalHeight, basinBlend);
            return Mathf.Clamp(finalHeight, 4f, LabGridConfig.TerrainMaxHeight - 4f);
        }

        public static float SampleRavineCenterZ(float worldX)
        {
            return -520f + Mathf.Sin(worldX * 0.0020f + 0.6f) * 165f + Mathf.Cos(worldX * 0.0009f) * 85f;
        }

        /// <summary>
        /// Dense closed-canopy forest mask with ORGANIC non-rectangular clearing borders around the
        /// airport (never a boxy rectangle!). Steep rocky cliff faces (> 23 deg) stay exposed.
        /// </summary>
        public static float SampleForestDensity(float worldX, float worldZ, float worldHeight, float slopeDegrees)
        {
            if (!IsClearOfAirportInfrastructure(worldX, worldZ, extraMargin: 14f))
            {
                return 0f;
            }

            // Domain warp produces natural winding forest edges & small clearings
            float wx = worldX + (Fbm(worldX * 0.0018f + 3.1f, worldZ * 0.0018f + 9.4f, 2) - 0.5f) * 210f;
            float wz = worldZ + (Fbm(worldX * 0.0018f + 29.7f, worldZ * 0.0018f + 14.2f, 2) - 0.5f) * 210f;

            float clearingNoise = Fbm(wx * 0.00155f + 71.2f, wz * 0.00155f + 18.6f, 3);
            float clearingMask = SmoothStep(0.22f, 0.34f, clearingNoise);

            // Steep rocky cliffs stay exposed so rock_face_03 reads clearly on mountainsides
            float slopeMask = 1f - SmoothStep(21f, 29f, slopeDegrees);

            // Organic wavy perimeter wrapping around the actual airport shape (runway/taxiway/apron)
            float infraDist = SignedDistanceToAirportFootprint(worldX, worldZ);
            float borderNoise = (Fbm(worldX * 0.0052f + 11.4f, worldZ * 0.0052f + 27.8f, 3) - 0.5f) * 76f;
            float wavyDist = infraDist + borderNoise;
            float wallRamp = SmoothStep(16f, 62f, wavyDist);

            // Subtle alpine treeline thinning on highest ridges (> 170 m)
            float alpineMask = 1f - SmoothStep(165f, 225f, worldHeight) * 0.58f;

            return Mathf.Clamp01(Mathf.Lerp(0.80f, 1.0f, clearingNoise) * clearingMask * slopeMask * wallRamp * alpineMask);
        }

        public static bool IsClearOfAirportInfrastructure(float worldX, float worldZ, float extraMargin)
        {
            return SignedDistanceToAirportFootprint(worldX, worldZ) > extraMargin;
        }

        /// <summary>
        /// Tight L-shaped signed distance to actual runway + taxiway + apron footprint
        /// (instead of one giant bounding rectangle!), letting forest wrap naturally into corners.
        /// </summary>
        private static float SignedDistanceToAirportFootprint(float worldX, float worldZ)
        {
            // Runway 09/27 strip
            float dRunway = DistanceToRect(
                worldX, worldZ,
                -LabGridConfig.RunwayLength * 0.5f - 42f,
                LabGridConfig.RunwayLength * 0.5f + 42f,
                LabGridConfig.RunwayCenterZ - LabGridConfig.RunwayWidth * 0.5f - 22f,
                LabGridConfig.RunwayCenterZ + LabGridConfig.RunwayWidth * 0.5f + 22f
            );

            // Taxiway network zone
            float dTaxi = DistanceToRect(
                worldX, worldZ,
                LabGridConfig.WestConnectorX - LabGridConfig.TaxiwayWidth * 0.5f - 16f,
                LabGridConfig.EastConnectorX + LabGridConfig.TaxiwayWidth * 0.5f + 16f,
                LabGridConfig.RunwayCenterZ,
                LabGridConfig.ParallelTaxiwayZ + LabGridConfig.TaxiwayWidth * 0.5f + 16f
            );

            // Apron + service road
            float dApron = DistanceToRect(
                worldX, worldZ,
                LabGridConfig.ApronMinX - 18f,
                LabGridConfig.ApronMaxX + 18f,
                LabGridConfig.ApronMinZ - 16f,
                LabGridConfig.ApronMaxZ + 22f
            );

            return Mathf.Min(dRunway, Mathf.Min(dTaxi, dApron));
        }

        /// <summary>
        /// Normalized 4-layer splat weights:
        /// [0] LushGrass (green living turf — dominates open areas AND stays rich under trees!),
        /// [1] ForestFloor (subtle humus moss blend capped at ~0.34 so forest never reads as bare brown mud!),
        /// [2] CliffRock (exposed rocky faces on slopes > 13.5 deg),
        /// [3] EarthGravel (graded embankment cut/fill edge around plateau).
        /// </summary>
        public static void SampleSplatWeights4(
            float worldX,
            float worldZ,
            float worldHeight,
            float slopeDegrees,
            out float lushGrass,
            out float forestFloor,
            out float cliffRock,
            out float earthGravel)
        {
            float coreDist = DistanceToRect(worldX, worldZ, CoreMinX, CoreMaxX, CoreMinZ, CoreMaxZ);
            float forestDensity = SampleForestDensity(worldX, worldZ, worldHeight, slopeDegrees);
            float gravelNoise = Fbm(worldX * 0.0045f + 41.2f, worldZ * 0.0045f + 63.8f, 2);

            // Rock face clearly exposed on all steeper hillsides & cliff faces (> 13 deg)
            cliffRock = Mathf.Clamp01(SmoothStep(12.5f, 22.0f, slopeDegrees));

            // Cut/fill gravel bank right along the graded plateau embankment
            bool inGradingBand = coreDist >= 2f && coreDist <= 85f;
            float bandMask = inGradingBand
                ? (1f - SmoothStep(40f, 85f, coreDist)) * SmoothStep(3.0f, 9.5f, slopeDegrees)
                : 0f;
            float edgeShoulder = coreDist > 0f && coreDist < 12f ? 0.14f : 0f;
            float dryRockScree = SmoothStep(9.5f, 15.0f, slopeDegrees) * SmoothStep(0.45f, 0.72f, gravelNoise) * 0.38f;
            earthGravel = Mathf.Clamp01(bandMask * 0.85f + edgeShoulder + dryRockScree);

            // Subtle organic humus under trees (capped at 0.34 so forest ground looks verdant, not mud!)
            forestFloor = Mathf.Clamp01(SmoothStep(0.24f, 0.78f, forestDensity) * 0.34f);

            float rock = cliffRock;
            float rem = 1f - rock;

            float gravel = Mathf.Min(rem, earthGravel * (1f - rock * 0.65f));
            rem -= gravel;

            float forest = Mathf.Min(rem, forestFloor * rem);
            rem -= forest;

            lushGrass = Mathf.Max(0f, rem);
            forestFloor = forest;
            earthGravel = gravel;
            cliffRock = rock;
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
