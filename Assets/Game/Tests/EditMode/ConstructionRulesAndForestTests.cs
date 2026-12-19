using AirportDominion.Core.Construction;
using AirportDominion.Core.Grid;
using NUnit.Framework;
using UnityEngine;

namespace AirportDominion.Tests.EditMode
{
    public sealed class ConstructionRulesAndForestTests
    {
        [Test]
        public void DefaultRules_MatchGodotBaselineAndPaidDeforestation()
        {
            ConstructionRulesData rules = ConstructionRulesData.CreateDefault();

            Assert.AreEqual(2_000_000, rules.initialBalance);
            Assert.AreEqual(55, rules.runwayCostPerSqM);
            Assert.AreEqual(36, rules.taxiwayCostPerSqM);
            Assert.AreEqual(30, rules.apronCostPerSqM);
            Assert.AreEqual(12_500, rules.standCost);
            Assert.AreEqual(0f, rules.demolitionRefundRatio);
            Assert.AreEqual(new[] { 4, 6, 9 }, rules.runwayWidthsCells);
            Assert.AreEqual(new[] { 3, 5, 7 }, rules.taxiwayWidthsCells);
            Assert.AreEqual(2.5f, rules.runwayMaxGradePercent);
            Assert.AreEqual(4.0f, rules.taxiwayMaxGradePercent);
            Assert.AreEqual(2.5f, rules.apronMaxGradePercent);
            Assert.AreEqual(2.0f, rules.standMaxGradePercent);

            Assert.IsTrue(rules.requiresClearedLandToBuild);
            Assert.Greater(rules.clearingCostPerCell, 0);
        }

        [Test]
        public void Clearing_ChargesOnlyForestedCells_AndClearsLandAcrossSectors()
        {
            var grid = new WorldGrid(800, 800);
            var forest = new ForestGridState(grid);
            ConstructionRulesData rules = ConstructionRulesData.CreateDefault();
            long balance = rules.initialBalance;

            // Cross sector boundary X=99 -> X=100 (sector 0 to sector 1)
            var selection = new GridRect(98, 50, 4, 2); // 8 cells total
            forest.SetForested(new Vector2Int(98, 50), true);
            forest.SetForested(new Vector2Int(99, 50), true);
            forest.SetForested(new Vector2Int(100, 51), true);
            Assert.AreEqual(3, forest.TotalForestedCells);
            Assert.IsFalse(forest.IsAreaClearOfForest(selection));

            ForestClearingReceipt? eventReceipt = null;
            forest.OnAreaCleared += r => eventReceipt = r;

            bool ok = forest.ApplyClearing(selection, rules, ref balance, out ForestClearingReceipt receipt, out ForestClearingProposal proposal);

            Assert.IsTrue(ok);
            Assert.AreEqual(ForestClearingFailure.None, proposal.Failure);
            Assert.AreEqual(3, receipt.ClearedCellCount);
            Assert.AreEqual(75f, receipt.ClearedAreaSqM);
            Assert.AreEqual(3L * rules.clearingCostPerCell, receipt.TotalCost);
            Assert.AreEqual(rules.initialBalance - 3L * rules.clearingCostPerCell, balance);
            Assert.AreEqual(0, forest.TotalForestedCells);
            Assert.IsTrue(forest.IsAreaClearOfForest(selection));
            Assert.AreEqual(2, receipt.AffectedSectors.Count);
            Assert.IsTrue(eventReceipt.HasValue);
        }

        [Test]
        public void Clearing_AlreadyClearArea_IsRejectedWithoutCharging()
        {
            var grid = new WorldGrid(800, 800);
            var forest = new ForestGridState(grid);
            ConstructionRulesData rules = ConstructionRulesData.CreateDefault();
            long balance = rules.initialBalance;

            bool ok = forest.ApplyClearing(new GridRect(10, 10, 5, 5), rules, ref balance, out _, out ForestClearingProposal proposal);

            Assert.IsFalse(ok);
            Assert.AreEqual(ForestClearingFailure.NoForestInArea, proposal.Failure);
            Assert.AreEqual(0, proposal.TotalCost);
            Assert.AreEqual(rules.initialBalance, balance);
        }

        [Test]
        public void Clearing_InsufficientFunds_DoesNotMutateForestOrBalance()
        {
            var grid = new WorldGrid(800, 800);
            var forest = new ForestGridState(grid);
            ConstructionRulesData rules = ConstructionRulesData.CreateDefault();

            var rect = new GridRect(20, 20, 4, 4); // 16 forested cells
            forest.FillForested(rect, true);
            long balance = rules.clearingCostPerCell * 10L; // Not enough for 16

            bool ok = forest.ApplyClearing(rect, rules, ref balance, out _, out ForestClearingProposal proposal);

            Assert.IsFalse(ok);
            Assert.AreEqual(ForestClearingFailure.InsufficientFunds, proposal.Failure);
            Assert.AreEqual(16L * rules.clearingCostPerCell, proposal.TotalCost);
            Assert.AreEqual(rules.clearingCostPerCell * 10L, balance);
            Assert.AreEqual(16, forest.TotalForestedCells);
        }

        [Test]
        public void Clearing_OutOfBounds_IsRejected()
        {
            var grid = new WorldGrid(800, 800);
            var forest = new ForestGridState(grid);
            ConstructionRulesData rules = ConstructionRulesData.CreateDefault();
            long balance = rules.initialBalance;

            bool ok = forest.ApplyClearing(new GridRect(798, 798, 4, 4), rules, ref balance, out _, out ForestClearingProposal proposal);

            Assert.IsFalse(ok);
            Assert.AreEqual(ForestClearingFailure.OutOfBounds, proposal.Failure);
            Assert.AreEqual(rules.initialBalance, balance);
        }
    }
}
