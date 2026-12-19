using System;
using AirportDominion.Core.Grid;
using UnityEngine;

namespace AirportDominion.Core.Construction
{
    /// <summary>
    /// Authoritative construction and deforestation rules matching Godot config/construction_rules.tres (fff44a9),
    /// extended with the owner-approved dedicated paid Deforestation ("Desmatar") mechanic.
    /// </summary>
    [Serializable]
    public sealed class ConstructionRulesData
    {
        [Header("Economy")]
        public long initialBalance = 2_000_000;
        public int runwayCostPerSqM = 55;
        public int taxiwayCostPerSqM = 36;
        public int apronCostPerSqM = 30;
        public int standCost = 12_500;
        public float demolitionRefundRatio = 0f;

        [Header("Deforestation (Dedicated Paid Tool)")]
        public bool requiresClearedLandToBuild = true;
        public int clearingCostPerCell = 350; // 5 x 5 m cell = 14 cr/m² (provisional)
        public int sectorSizeCells = WorldGrid.DefaultSectorSizeCells;

        [Header("Dimensions (in 5 m cells)")]
        public int[] runwayWidthsCells = { 4, 6, 9 };          // 20, 30, 45 m
        public Vector2Int runwayLengthCells = new Vector2Int(30, 600); // 150..3000 m
        public int[] taxiwayWidthsCells = { 3, 5, 7 };         // 15, 25, 35 m
        public Vector2Int taxiwayLengthCells = new Vector2Int(2, 400); // 10..2000 m
        public Vector2Int apronSideCells = new Vector2Int(4, 200);     // 20..1000 m
        public Vector2Int standSizeCells = new Vector2Int(5, 6);       // 25 x 30 m

        [Header("Maximum Slope (%)")]
        public float runwayMaxGradePercent = 2.5f;
        public float taxiwayMaxGradePercent = 4.0f;
        public float apronMaxGradePercent = 2.5f;
        public float standMaxGradePercent = 2.0f;

        public static ConstructionRulesData CreateDefault()
        {
            return new ConstructionRulesData();
        }
    }
}
