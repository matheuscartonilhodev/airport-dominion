using AirportDominion.Core.Grid;
using AirportDominion.Core.Maps;
using NUnit.Framework;
using UnityEngine;

namespace AirportDominion.Tests.EditMode
{
    public sealed class WorldGridTests
    {
        [Test]
        public void DefaultGrid_DimensionsAndBounds_Match4KmMap()
        {
            var grid = new WorldGrid();

            Assert.AreEqual(new Vector2Int(800, 800), grid.Dimensions);
            Assert.AreEqual(new Vector2(4000f, 4000f), grid.ExtentMeters);
            Assert.AreEqual(new Vector2(-2000f, -2000f), grid.BoundsMin);
            Assert.AreEqual(new Vector2(2000f, 2000f), grid.BoundsMax);
        }

        [Test]
        public void CellAt_BoundaryParityWithGodot_ExactBorderMapsToEdgeCell()
        {
            var grid = new WorldGrid();

            Assert.AreEqual(new Vector2Int(0, 0), grid.CellAt(new Vector2(-2000f, -2000f)));
            Assert.AreEqual(new Vector2Int(799, 799), grid.CellAt(new Vector2(2000f, 2000f)));
            Assert.AreEqual(new Vector2Int(400, 400), grid.CellAt(new Vector2(0f, 0f)));
            Assert.AreEqual(WorldGrid.NoCell, grid.CellAt(new Vector2(-2000.01f, 0f)));
            Assert.AreEqual(WorldGrid.NoCell, grid.CellAt(new Vector2(2000.01f, 0f)));
            Assert.AreEqual(WorldGrid.NoCell, grid.CellAt(new Vector2(0f, 2000.01f)));
            Assert.AreEqual(WorldGrid.NoCell, grid.CellAt(new Vector2(float.NaN, 0f)));
        }

        [Test]
        public void CellOriginAndCenter_RoundTripCorrectly()
        {
            var grid = new WorldGrid();
            var cell = new Vector2Int(400, 400);

            Assert.AreEqual(new Vector2(0f, 0f), grid.CellOrigin(cell));
            Assert.AreEqual(new Vector2(2.5f, 2.5f), grid.CellCenter(cell));
            Assert.AreEqual(cell, grid.CellAt(grid.CellCenter(cell)));
        }

        [Test]
        public void GridRect_OverlapAndTouchSemantics_WorkCorrectly()
        {
            var a = new GridRect(10, 10, 4, 4);
            var overlap = new GridRect(12, 12, 4, 4);
            var edgeTouch = new GridRect(14, 10, 2, 4);
            var cornerOnly = new GridRect(14, 14, 2, 2);

            Assert.AreEqual(16, a.CellCount);
            Assert.AreEqual(400f, a.AreaSqM());
            Assert.IsTrue(a.Overlaps(overlap));
            Assert.IsFalse(a.Overlaps(edgeTouch));
            Assert.IsTrue(a.TouchesOrOverlaps(edgeTouch));
            Assert.IsFalse(a.TouchesOrOverlaps(cornerOnly));
            Assert.AreEqual(new GridRect(2, 3, 4, 5), GridRect.FromMinMaxInclusive(new Vector2Int(5, 7), new Vector2Int(2, 3)));
        }

        [Test]
        public void DefaultMapCatalog_HasThreeFixedGodotParityMaps()
        {
            MapSpec[] catalog = MapSpec.CreateDefaultCatalog();

            Assert.AreEqual(3, catalog.Length);
            Assert.AreEqual("planicie", catalog[0].id);
            Assert.AreEqual(4137, catalog[0].terrainSeed);
            Assert.AreEqual(MapProfileKind.Plain, catalog[0].profile);

            Assert.AreEqual("vale", catalog[1].id);
            Assert.AreEqual(27419, catalog[1].terrainSeed);
            Assert.AreEqual(MapProfileKind.Valley, catalog[1].profile);

            Assert.AreEqual("colinas", catalog[2].id);
            Assert.AreEqual(-9876, catalog[2].terrainSeed);
            Assert.AreEqual(MapProfileKind.Hills, catalog[2].profile);

            foreach (MapSpec map in catalog)
            {
                Assert.AreEqual(new Vector2Int(800, 800), map.mapCells);
            }
        }
    }
}
