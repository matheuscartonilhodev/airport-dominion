using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace AirportDominion.Lab.Editor
{
    /// <summary>
    /// Generates substitutable demonstration prefabs for the runway (1,200 x 30 m),
    /// taxiway network (with holding lines), concrete apron, and 25 x 30 m parking stands,
    /// then instantiates them aligned to the 5 m grid on the airport plateau.
    /// </summary>
    public static class LabInfrastructureBuilder
    {
        private const string PrefabsRoot = "Assets/Lab/Prefabs";
        private const string MeshesRoot = "Assets/Lab/Generated/Meshes";

        private const float PavementTopY = 0.12f;
        private const float PavementBottomY = -0.10f;
        private const float ShoulderTopY = 0.095f;
        private const float MarkingOffsetY = 0.03f;

        public static void BuildAllInfrastructure(
            Transform parent,
            LabMaterialFactory.LabMaterialSet materials,
            LabSceneMetrics metrics)
        {
            EnsureFolder(PrefabsRoot);
            EnsureFolder(MeshesRoot);

            GameObject runwayPrefab = BuildRunwayPrefab(materials);
            GameObject taxiwayPrefab = BuildTaxiwayNetworkPrefab(materials);
            GameObject apronPrefab = BuildApronPrefab(materials);
            GameObject standPrefab = BuildParkingStandPrefab(materials);

            AssetDatabase.SaveAssets();

            float y = LabGridConfig.AirportElevation;

            InstantiateLinkedPrefab(runwayPrefab, parent, "Runway_09_27", new Vector3(0f, y, LabGridConfig.RunwayCenterZ));
            InstantiateLinkedPrefab(taxiwayPrefab, parent, "Taxiway_Network", new Vector3(0f, y, 0f));

            float apronCenterX = (LabGridConfig.ApronMinX + LabGridConfig.ApronMaxX) * 0.5f;
            float apronCenterZ = (LabGridConfig.ApronMinZ + LabGridConfig.ApronMaxZ) * 0.5f;
            InstantiateLinkedPrefab(apronPrefab, parent, "Apron_Main", new Vector3(apronCenterX, y, apronCenterZ));

            var standsRoot = new GameObject("ParkingStands");
            standsRoot.transform.SetParent(parent, false);
            for (int i = 0; i < LabGridConfig.StandCenterXs.Length; i++)
            {
                Vector3 pos = new Vector3(
                    LabGridConfig.StandCenterXs[i],
                    y + PavementTopY,
                    LabGridConfig.StandCenterZ
                );
                InstantiateLinkedPrefab(standPrefab, standsRoot.transform, $"ParkingStand_0{i + 1}", pos);
            }

            if (metrics != null)
            {
                float runwayArea = LabGridConfig.RunwayLength * LabGridConfig.RunwayWidth;
                float parallelLen = (LabGridConfig.EastConnectorX - LabGridConfig.WestConnectorX) + LabGridConfig.TaxiwayWidth;
                float connLen = (LabGridConfig.ParallelTaxiwayZ - LabGridConfig.TaxiwayWidth * 0.5f) - (LabGridConfig.RunwayWidth * 0.5f);
                float apronConnLen = LabGridConfig.ApronMinZ - (LabGridConfig.ParallelTaxiwayZ + LabGridConfig.TaxiwayWidth * 0.5f);
                float taxiwayArea = (parallelLen + connLen * 2f + apronConnLen) * LabGridConfig.TaxiwayWidth;
                float apronArea = (LabGridConfig.ApronMaxX - LabGridConfig.ApronMinX) * (LabGridConfig.ApronMaxZ - LabGridConfig.ApronMinZ);
                metrics.SetMetrics(runwayArea, taxiwayArea, apronArea, LabGridConfig.StandCenterXs.Length);
            }
        }

        private static GameObject BuildRunwayPrefab(LabMaterialFactory.LabMaterialSet materials)
        {
            float len = LabGridConfig.RunwayLength;
            float width = LabGridConfig.RunwayWidth;
            float halfLen = len * 0.5f;
            float halfW = width * 0.5f;
            float shoulder = LabGridConfig.RunwayShoulderWidth;

            Mesh surfaceMesh = LabMeshPrimitives.SaveOrUpdateMeshAsset(
                MeshesRoot + "/Mesh_RunwaySurface.asset",
                LabMeshPrimitives.CreateMetricSlabMesh(
                    "Mesh_RunwaySurface",
                    new[] { new LabMeshPrimitives.RectSpec(0f, 0f, len, width) },
                    PavementTopY,
                    PavementBottomY,
                    14f
                )
            );

            Mesh shoulderMesh = LabMeshPrimitives.SaveOrUpdateMeshAsset(
                MeshesRoot + "/Mesh_RunwayShoulders.asset",
                LabMeshPrimitives.CreateMetricSlabMesh(
                    "Mesh_RunwayShoulders",
                    new[]
                    {
                        new LabMeshPrimitives.RectSpec(0f, halfW + shoulder * 0.5f, len + 12f, shoulder),
                        new LabMeshPrimitives.RectSpec(0f, -(halfW + shoulder * 0.5f), len + 12f, shoulder)
                    },
                    ShoulderTopY,
                    PavementBottomY,
                    14f
                )
            );

            var whiteRects = new List<LabMeshPrimitives.RectSpec>();

            // Continuous runway edge stripes
            float edgeZ = halfW - 0.85f;
            whiteRects.Add(new LabMeshPrimitives.RectSpec(0f, edgeZ, len - 8f, 0.7f));
            whiteRects.Add(new LabMeshPrimitives.RectSpec(0f, -edgeZ, len - 8f, 0.7f));

            // Threshold piano keys at West (09) and East (27) ends
            AddThresholdBars(whiteRects, -halfLen + 22f);
            AddThresholdBars(whiteRects, halfLen - 22f);

            // Runway numbers: "09" at West, "27" at East
            AddRunwayDigits(whiteRects, -halfLen + 58f, '0', '9', rotatedEast: false);
            AddRunwayDigits(whiteRects, halfLen - 58f, '2', '7', rotatedEast: true);

            // Aiming point markers (300 m from each threshold)
            AddPairedBars(whiteRects, -halfLen + 280f, 45f, 4.2f, 7.2f);
            AddPairedBars(whiteRects, halfLen - 280f, 45f, 4.2f, 7.2f);

            // Touchdown zone markers (150 m and 430 m from each threshold)
            AddPairedBars(whiteRects, -halfLen + 150f, 22f, 1.8f, 7.2f);
            AddPairedBars(whiteRects, halfLen - 150f, 22f, 1.8f, 7.2f);
            AddPairedBars(whiteRects, -halfLen + 420f, 22f, 1.8f, 7.2f);
            AddPairedBars(whiteRects, halfLen - 420f, 22f, 1.8f, 7.2f);

            // Dashed centerline (30 m dash, 20 m gap)
            for (float x = -halfLen + 95f; x <= halfLen - 95f; x += 50f)
            {
                whiteRects.Add(new LabMeshPrimitives.RectSpec(x, 0f, 30f, 0.85f));
            }

            Mesh markingsMesh = LabMeshPrimitives.SaveOrUpdateMeshAsset(
                MeshesRoot + "/Mesh_RunwayMarkingsWhite.asset",
                LabMeshPrimitives.CreateFlatMarkingsMesh(
                    "Mesh_RunwayMarkingsWhite",
                    whiteRects,
                    PavementTopY + MarkingOffsetY
                )
            );

            // Subtle tire-rubber touchdown zones near both ends (09 and 27)
            var rubberRects = new[]
            {
                new LabMeshPrimitives.RectSpec(-halfLen + 230f, 0f, 220f, width * 0.72f),
                new LabMeshPrimitives.RectSpec(halfLen - 230f, 0f, 220f, width * 0.72f)
            };
            Mesh rubberMesh = LabMeshPrimitives.SaveOrUpdateMeshAsset(
                MeshesRoot + "/Mesh_RunwayRubber.asset",
                LabMeshPrimitives.CreateFlatMarkingsMesh(
                    "Mesh_RunwayRubber",
                    rubberRects,
                    PavementTopY + MarkingOffsetY + 0.008f
                )
            );

            var root = new GameObject("PF_Runway_1200x30");
            AddMeshChild(root.transform, "RunwayAsphalt", surfaceMesh, materials.RunwayAsphaltMaterial, true);
            AddMeshChild(root.transform, "RunwayShoulders", shoulderMesh, materials.ShoulderAsphaltMaterial, true);
            AddMeshChild(root.transform, "RunwayMarkings", markingsMesh, materials.MarkingWhiteMaterial, false);
            AddMeshChild(root.transform, "RunwayTouchdownRubber", rubberMesh, materials.RunwayRubberMaterial, false);

            return SaveAsPrefab(root, PrefabsRoot + "/PF_Runway_1200x30.prefab");
        }

        private static GameObject BuildTaxiwayNetworkPrefab(LabMaterialFactory.LabMaterialSet materials)
        {
            float tw = LabGridConfig.TaxiwayWidth;
            float halfTw = tw * 0.5f;
            float parZ = LabGridConfig.ParallelTaxiwayZ;
            float westX = LabGridConfig.WestConnectorX;
            float eastX = LabGridConfig.EastConnectorX;
            float apronX = LabGridConfig.ApronConnectorX;
            float runwayNorthEdge = LabGridConfig.RunwayWidth * 0.5f;

            float parMinX = westX - halfTw;
            float parMaxX = eastX + halfTw;
            float parCenterX = (parMinX + parMaxX) * 0.5f;
            float parLen = parMaxX - parMinX;

            float connMinZ = runwayNorthEdge;
            float connMaxZ = parZ - halfTw;
            float connCenterZ = (connMinZ + connMaxZ) * 0.5f;
            float connLen = connMaxZ - connMinZ;

            float apronConnMinZ = parZ + halfTw;
            float apronConnMaxZ = LabGridConfig.ApronMinZ;
            float apronConnCenterZ = (apronConnMinZ + apronConnMaxZ) * 0.5f;
            float apronConnLen = apronConnMaxZ - apronConnMinZ;

            var slabs = new[]
            {
                new LabMeshPrimitives.RectSpec(parCenterX, parZ, parLen, tw),
                new LabMeshPrimitives.RectSpec(westX, connCenterZ, tw, connLen),
                new LabMeshPrimitives.RectSpec(eastX, connCenterZ, tw, connLen),
                new LabMeshPrimitives.RectSpec(apronX, apronConnCenterZ, tw, apronConnLen)
            };

            Mesh surfaceMesh = LabMeshPrimitives.SaveOrUpdateMeshAsset(
                MeshesRoot + "/Mesh_TaxiwaySurface.asset",
                LabMeshPrimitives.CreateMetricSlabMesh(
                    "Mesh_TaxiwaySurface",
                    slabs,
                    PavementTopY - 0.005f,
                    PavementBottomY,
                    12f
                )
            );

            var yellowRects = new List<LabMeshPrimitives.RectSpec>();

            // Continuous yellow taxiway centerlines
            yellowRects.Add(new LabMeshPrimitives.RectSpec((westX + eastX) * 0.5f, parZ, eastX - westX, 0.45f));
            yellowRects.Add(new LabMeshPrimitives.RectSpec(westX, (runwayNorthEdge + parZ) * 0.5f, 0.45f, parZ - runwayNorthEdge));
            yellowRects.Add(new LabMeshPrimitives.RectSpec(eastX, (runwayNorthEdge + parZ) * 0.5f, 0.45f, parZ - runwayNorthEdge));
            yellowRects.Add(new LabMeshPrimitives.RectSpec(apronX, (parZ + LabGridConfig.ApronMinZ) * 0.5f, 0.45f, LabGridConfig.ApronMinZ - parZ));

            // Taxiway outer edge stripes on parallel section
            float edgeInset = halfTw - 0.75f;
            yellowRects.Add(new LabMeshPrimitives.RectSpec(parCenterX, parZ + edgeInset, parLen - 2f, 0.35f));
            yellowRects.Add(new LabMeshPrimitives.RectSpec(parCenterX, parZ - edgeInset, parLen - 2f, 0.35f));

            // Runway Holding Position markings (ICAO Pattern A: 2 solid + 2 dashed bars)
            float holdZ = runwayNorthEdge + 36f;
            AddHoldingPositionMarkings(yellowRects, westX, holdZ, tw - 2.4f);
            AddHoldingPositionMarkings(yellowRects, eastX, holdZ, tw - 2.4f);

            Mesh markingsMesh = LabMeshPrimitives.SaveOrUpdateMeshAsset(
                MeshesRoot + "/Mesh_TaxiwayMarkingsYellow.asset",
                LabMeshPrimitives.CreateFlatMarkingsMesh(
                    "Mesh_TaxiwayMarkingsYellow",
                    yellowRects,
                    PavementTopY + MarkingOffsetY - 0.004f
                )
            );

            var root = new GameObject("PF_Taxiway_Network");
            AddMeshChild(root.transform, "TaxiwayAsphalt", surfaceMesh, materials.TaxiwayAsphaltMaterial, true);
            AddMeshChild(root.transform, "TaxiwayMarkings", markingsMesh, materials.MarkingYellowMaterial, false);

            return SaveAsPrefab(root, PrefabsRoot + "/PF_Taxiway_Network.prefab");
        }

        private static GameObject BuildApronPrefab(LabMaterialFactory.LabMaterialSet materials)
        {
            float sizeX = LabGridConfig.ApronMaxX - LabGridConfig.ApronMinX;
            float sizeZ = LabGridConfig.ApronMaxZ - LabGridConfig.ApronMinZ;
            float halfX = sizeX * 0.5f;
            float halfZ = sizeZ * 0.5f;

            Mesh slabMesh = LabMeshPrimitives.SaveOrUpdateMeshAsset(
                MeshesRoot + "/Mesh_ApronConcrete.asset",
                LabMeshPrimitives.CreateMetricSlabMesh(
                    "Mesh_ApronConcrete",
                    new[] { new LabMeshPrimitives.RectSpec(0f, 0f, sizeX, sizeZ) },
                    PavementTopY,
                    PavementBottomY,
                    8f
                )
            );

            // Ground service road corridor along north apron edge
            float roadWidth = 9f;
            float roadCenterZ = halfZ - roadWidth * 0.5f - 1.5f;
            Mesh serviceRoadMesh = LabMeshPrimitives.SaveOrUpdateMeshAsset(
                MeshesRoot + "/Mesh_ApronServiceRoad.asset",
                LabMeshPrimitives.CreateFlatMarkingsMesh(
                    "Mesh_ApronServiceRoad",
                    new[] { new LabMeshPrimitives.RectSpec(0f, roadCenterZ, sizeX - 4f, roadWidth) },
                    PavementTopY + 0.014f
                )
            );

            // Yellow perimeter border + taxilane guideline along south edge of apron
            float taxilaneZ = -halfZ + 14f;
            var yellowRects = new List<LabMeshPrimitives.RectSpec>
            {
                new LabMeshPrimitives.RectSpec(0f, -halfZ + 1.2f, sizeX - 2.4f, 0.4f),
                new LabMeshPrimitives.RectSpec(-halfX + 1.2f, 0f, 0.4f, sizeZ - 2.4f),
                new LabMeshPrimitives.RectSpec(halfX - 1.2f, 0f, 0.4f, sizeZ - 2.4f),
                new LabMeshPrimitives.RectSpec(0f, taxilaneZ, sizeX - 28f, 0.45f)
            };

            Mesh yellowMesh = LabMeshPrimitives.SaveOrUpdateMeshAsset(
                MeshesRoot + "/Mesh_ApronMarkingsYellow.asset",
                LabMeshPrimitives.CreateFlatMarkingsMesh(
                    "Mesh_ApronMarkingsYellow",
                    yellowRects,
                    PavementTopY + MarkingOffsetY
                )
            );

            // White service road borders and dashed center line
            var whiteRects = new List<LabMeshPrimitives.RectSpec>
            {
                new LabMeshPrimitives.RectSpec(0f, roadCenterZ + roadWidth * 0.5f - 0.2f, sizeX - 4f, 0.3f),
                new LabMeshPrimitives.RectSpec(0f, roadCenterZ - roadWidth * 0.5f + 0.2f, sizeX - 4f, 0.3f)
            };
            for (float x = -halfX + 8f; x <= halfX - 8f; x += 8f)
            {
                whiteRects.Add(new LabMeshPrimitives.RectSpec(x, roadCenterZ, 4f, 0.22f));
            }

            Mesh whiteMesh = LabMeshPrimitives.SaveOrUpdateMeshAsset(
                MeshesRoot + "/Mesh_ApronServiceRoadMarkings.asset",
                LabMeshPrimitives.CreateFlatMarkingsMesh(
                    "Mesh_ApronServiceRoadMarkings",
                    whiteRects,
                    PavementTopY + MarkingOffsetY + 0.005f
                )
            );

            var root = new GameObject("PF_Apron_Demo");
            AddMeshChild(root.transform, "ApronConcrete", slabMesh, materials.ApronConcreteMaterial, true);
            AddMeshChild(root.transform, "ServiceRoad", serviceRoadMesh, materials.ServiceDarkMaterial, false);
            AddMeshChild(root.transform, "ApronYellowMarkings", yellowMesh, materials.MarkingYellowMaterial, false);
            AddMeshChild(root.transform, "ServiceRoadMarkings", whiteMesh, materials.MarkingWhiteMaterial, false);

            return SaveAsPrefab(root, PrefabsRoot + "/PF_Apron_Demo.prefab");
        }

        private static GameObject BuildParkingStandPrefab(LabMaterialFactory.LabMaterialSet materials)
        {
            float w = LabGridConfig.StandWidth;   // 25 m
            float d = LabGridConfig.StandDepth;   // 30 m
            float halfW = w * 0.5f;
            float halfD = d * 0.5f;

            // Safety clearance envelope (functional red border on sides and back, open toward taxilane)
            var redRects = new List<LabMeshPrimitives.RectSpec>
            {
                new LabMeshPrimitives.RectSpec(-halfW + 0.25f, 0f, 0.35f, d),
                new LabMeshPrimitives.RectSpec(halfW - 0.25f, 0f, 0.35f, d),
                new LabMeshPrimitives.RectSpec(0f, halfD - 0.25f, w, 0.35f)
            };

            // Yellow nose-wheel lead-in line + aircraft stop bar (T-bar) + entry ticks
            var yellowRects = new List<LabMeshPrimitives.RectSpec>
            {
                new LabMeshPrimitives.RectSpec(0f, -6f, 0.42f, d + 12f),      // Lead-in extending down to taxilane
                new LabMeshPrimitives.RectSpec(0f, halfD - 6.5f, 4.2f, 0.55f), // Primary nose-gear stop bar
                new LabMeshPrimitives.RectSpec(0f, halfD - 9.5f, 2.8f, 0.35f), // Secondary stop reference
                new LabMeshPrimitives.RectSpec(-3.5f, -halfD + 0.3f, 2.5f, 0.3f),
                new LabMeshPrimitives.RectSpec(3.5f, -halfD + 0.3f, 2.5f, 0.3f)
            };

            // White ground-service equipment (GSE) staging bay to starboard side
            float gseX = halfW - 3.6f;
            float gseZ = halfD - 6.5f;
            float gseW = 4.2f;
            float gseD = 8.4f;
            var whiteRects = new List<LabMeshPrimitives.RectSpec>
            {
                new LabMeshPrimitives.RectSpec(gseX, gseZ + gseD * 0.5f, gseW, 0.25f),
                new LabMeshPrimitives.RectSpec(gseX, gseZ - gseD * 0.5f, gseW, 0.25f),
                new LabMeshPrimitives.RectSpec(gseX - gseW * 0.5f, gseZ, 0.25f, gseD),
                new LabMeshPrimitives.RectSpec(gseX + gseW * 0.5f, gseZ, 0.25f, gseD)
            };

            Mesh redMesh = LabMeshPrimitives.SaveOrUpdateMeshAsset(
                MeshesRoot + "/Mesh_StandRedSafety.asset",
                LabMeshPrimitives.CreateFlatMarkingsMesh("Mesh_StandRedSafety", redRects, MarkingOffsetY + 0.008f)
            );
            Mesh yellowMesh = LabMeshPrimitives.SaveOrUpdateMeshAsset(
                MeshesRoot + "/Mesh_StandYellowLeadIn.asset",
                LabMeshPrimitives.CreateFlatMarkingsMesh("Mesh_StandYellowLeadIn", yellowRects, MarkingOffsetY + 0.012f)
            );
            Mesh whiteMesh = LabMeshPrimitives.SaveOrUpdateMeshAsset(
                MeshesRoot + "/Mesh_StandWhiteGSE.asset",
                LabMeshPrimitives.CreateFlatMarkingsMesh("Mesh_StandWhiteGSE", whiteRects, MarkingOffsetY + 0.010f)
            );

            var root = new GameObject("PF_ParkingStand_25x30");
            AddMeshChild(root.transform, "SafetyEnvelope", redMesh, materials.MarkingRedMaterial, false);
            AddMeshChild(root.transform, "LeadInAndStopBar", yellowMesh, materials.MarkingYellowMaterial, false);
            AddMeshChild(root.transform, "GSEStagingBay", whiteMesh, materials.MarkingWhiteMaterial, false);

            return SaveAsPrefab(root, PrefabsRoot + "/PF_ParkingStand_25x30.prefab");
        }

        private static void AddThresholdBars(List<LabMeshPrimitives.RectSpec> rects, float centerX)
        {
            float[] zOffsets = { -11.5f, -8.5f, -5.5f, -2.5f, 2.5f, 5.5f, 8.5f, 11.5f };
            foreach (float z in zOffsets)
            {
                rects.Add(new LabMeshPrimitives.RectSpec(centerX, z, 28f, 1.45f));
            }
        }

        private static void AddPairedBars(
            List<LabMeshPrimitives.RectSpec> rects,
            float centerX,
            float lengthX,
            float widthZ,
            float lateralOffsetZ)
        {
            rects.Add(new LabMeshPrimitives.RectSpec(centerX, lateralOffsetZ, lengthX, widthZ));
            rects.Add(new LabMeshPrimitives.RectSpec(centerX, -lateralOffsetZ, lengthX, widthZ));
        }

        private static void AddHoldingPositionMarkings(
            List<LabMeshPrimitives.RectSpec> rects,
            float centerX,
            float holdZ,
            float spanX)
        {
            // Two solid lines on the taxiway (north) side
            rects.Add(new LabMeshPrimitives.RectSpec(centerX, holdZ + 0.75f, spanX, 0.30f));
            rects.Add(new LabMeshPrimitives.RectSpec(centerX, holdZ + 0.25f, spanX, 0.30f));

            // Two dashed lines on the runway (south) side
            float minX = centerX - spanX * 0.5f + 1.0f;
            float maxX = centerX + spanX * 0.5f - 1.0f;
            for (float x = minX; x <= maxX; x += 2.2f)
            {
                rects.Add(new LabMeshPrimitives.RectSpec(x, holdZ - 0.25f, 1.15f, 0.30f));
                rects.Add(new LabMeshPrimitives.RectSpec(x, holdZ - 0.75f, 1.15f, 0.30f));
            }
        }

        private static void AddRunwayDigits(
            List<LabMeshPrimitives.RectSpec> rects,
            float centerX,
            char firstDigit,
            char secondDigit,
            bool rotatedEast)
        {
            // Digits read upright when approaching from threshold along runway axis:
            // Heading +X (09): pilot's left is +Z, right is -Z.
            // Heading -X (27): pilot's left is -Z, right is +Z.
            float zFirst = rotatedEast ? -4.2f : 4.2f;
            float zSecond = rotatedEast ? 4.2f : -4.2f;
            AddSevenSegmentDigit(rects, centerX, zFirst, firstDigit, rotatedEast);
            AddSevenSegmentDigit(rects, centerX, zSecond, secondDigit, rotatedEast);
        }

        private static void AddSevenSegmentDigit(
            List<LabMeshPrimitives.RectSpec> rects,
            float cx,
            float cz,
            char digit,
            bool flipped)
        {
            // Digit size: 14 m along runway (X), 5.6 m across runway (Z), stroke 1.15 m
            float dir = flipped ? -1f : 1f;
            float halfLen = 6.5f;
            float halfWid = 2.4f;
            float stroke = 1.15f;

            // Segments: top (+X*dir), mid (0), bot (-X*dir), left (+Z*dir), right (-Z*dir)
            bool top = digit == '0' || digit == '2' || digit == '7' || digit == '9';
            bool mid = digit == '2' || digit == '9';
            bool bot = digit == '0' || digit == '2' || digit == '9';
            bool topLeft = digit == '0' || digit == '9';
            bool topRight = digit == '0' || digit == '2' || digit == '7' || digit == '9';
            bool botLeft = digit == '0' || digit == '2';
            bool botRight = digit == '0' || digit == '7' || digit == '9';

            float leftZ = cz + halfWid * dir;
            float rightZ = cz - halfWid * dir;
            float topX = cx + halfLen * dir;
            float botX = cx - halfLen * dir;
            float upperMidX = cx + halfLen * 0.5f * dir;
            float lowerMidX = cx - halfLen * 0.5f * dir;

            if (top) rects.Add(new LabMeshPrimitives.RectSpec(topX, cz, stroke, halfWid * 2f + stroke));
            if (mid) rects.Add(new LabMeshPrimitives.RectSpec(cx, cz, stroke, halfWid * 2f + stroke));
            if (bot) rects.Add(new LabMeshPrimitives.RectSpec(botX, cz, stroke, halfWid * 2f + stroke));
            if (topLeft) rects.Add(new LabMeshPrimitives.RectSpec(upperMidX, leftZ, halfLen + stroke, stroke));
            if (topRight) rects.Add(new LabMeshPrimitives.RectSpec(upperMidX, rightZ, halfLen + stroke, stroke));
            if (botLeft) rects.Add(new LabMeshPrimitives.RectSpec(lowerMidX, leftZ, halfLen + stroke, stroke));
            if (botRight) rects.Add(new LabMeshPrimitives.RectSpec(lowerMidX, rightZ, halfLen + stroke, stroke));
        }

        private static void AddMeshChild(
            Transform parent,
            string name,
            Mesh mesh,
            Material material,
            bool receiveAndCastShadows)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.isStatic = true;

            var filter = go.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;

            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = receiveAndCastShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            renderer.receiveShadows = true;
        }

        private static GameObject SaveAsPrefab(GameObject tempRoot, string prefabPath)
        {
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(tempRoot, prefabPath);
            Object.DestroyImmediate(tempRoot);
            return prefab;
        }

        private static GameObject InstantiateLinkedPrefab(
            GameObject prefab,
            Transform parent,
            string instanceName,
            Vector3 position)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            instance.name = instanceName;
            instance.transform.position = position;
            instance.transform.rotation = Quaternion.identity;
            return instance;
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
