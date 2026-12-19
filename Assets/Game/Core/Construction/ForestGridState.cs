using System;
using System.Collections.Generic;
using AirportDominion.Core.Grid;
using UnityEngine;

namespace AirportDominion.Core.Construction
{
    public enum ForestClearingFailure
    {
        None = 0,
        InvalidRules = 1,
        OutOfBounds = 2,
        NoForestInArea = 3,
        InsufficientFunds = 4
    }

    public struct ForestClearingProposal
    {
        public bool IsValid;
        public ForestClearingFailure Failure;
        public GridRect Area;
        public int ForestedCellCount;
        public float ClearedAreaSqM;
        public long TotalCost;
        public List<Vector2Int> AffectedSectors;
        public string Message;
    }

    public struct ForestClearingReceipt
    {
        public GridRect Area;
        public int ClearedCellCount;
        public float ClearedAreaSqM;
        public long TotalCost;
        public long RemainingBalance;
        public List<Vector2Int> AffectedSectors;
    }

    /// <summary>
    /// Compact logical occupancy grid tracking which 5 x 5 m cells are forested.
    /// Powers the owner-approved dedicated paid Deforestation ("Desmatar") tool
    /// and notifies GPU-instanced vegetation renderers by 500 m sector.
    /// </summary>
    public sealed class ForestGridState
    {
        private readonly WorldGrid _grid;
        private readonly byte[] _cells;
        private int _totalForestedCells;

        public WorldGrid Grid => _grid;
        public int TotalForestedCells => _totalForestedCells;

        public event Action<ForestClearingReceipt> OnAreaCleared;

        public ForestGridState(WorldGrid grid)
        {
            _grid = grid ?? throw new ArgumentNullException(nameof(grid));
            _cells = new byte[_grid.Dimensions.x * _grid.Dimensions.y];
        }

        public bool HasForest(Vector2Int cell)
        {
            if (!_grid.IsInside(cell)) return false;
            return _cells[Index(cell)] != 0;
        }

        public void SetForested(Vector2Int cell, bool forested)
        {
            if (!_grid.IsInside(cell)) return;
            int idx = Index(cell);
            byte next = forested ? (byte)1 : (byte)0;
            if (_cells[idx] == next) return;
            _cells[idx] = next;
            _totalForestedCells += forested ? 1 : -1;
        }

        public void FillForested(GridRect rect, bool forested)
        {
            if (rect.IsEmpty) return;
            int minX = Mathf.Max(0, rect.MinX);
            int minZ = Mathf.Max(0, rect.MinZ);
            int maxX = Mathf.Min(_grid.Dimensions.x, rect.MaxXExclusive);
            int maxZ = Mathf.Min(_grid.Dimensions.y, rect.MaxZExclusive);
            byte next = forested ? (byte)1 : (byte)0;

            for (int z = minZ; z < maxZ; z++)
            {
                int rowOffset = z * _grid.Dimensions.x;
                for (int x = minX; x < maxX; x++)
                {
                    int idx = rowOffset + x;
                    if (_cells[idx] != next)
                    {
                        _cells[idx] = next;
                        _totalForestedCells += forested ? 1 : -1;
                    }
                }
            }
        }

        public int CountForestedCells(GridRect rect)
        {
            if (rect.IsEmpty) return 0;
            int minX = Mathf.Max(0, rect.MinX);
            int minZ = Mathf.Max(0, rect.MinZ);
            int maxX = Mathf.Min(_grid.Dimensions.x, rect.MaxXExclusive);
            int maxZ = Mathf.Min(_grid.Dimensions.y, rect.MaxZExclusive);
            int count = 0;

            for (int z = minZ; z < maxZ; z++)
            {
                int rowOffset = z * _grid.Dimensions.x;
                for (int x = minX; x < maxX; x++)
                {
                    if (_cells[rowOffset + x] != 0) count++;
                }
            }

            return count;
        }

        public bool IsAreaClearOfForest(GridRect rect)
        {
            return CountForestedCells(rect) == 0;
        }

        public ForestClearingProposal EstimateClearing(GridRect area, ConstructionRulesData rules, long currentBalance)
        {
            var affectedSectors = new List<Vector2Int>();
            if (rules == null || rules.clearingCostPerCell < 0)
            {
                return new ForestClearingProposal
                {
                    IsValid = false,
                    Failure = ForestClearingFailure.InvalidRules,
                    Area = area,
                    AffectedSectors = affectedSectors,
                    Message = "Regras de desmatamento inválidas."
                };
            }

            if (!_grid.IsRectInside(area))
            {
                return new ForestClearingProposal
                {
                    IsValid = false,
                    Failure = ForestClearingFailure.OutOfBounds,
                    Area = area,
                    AffectedSectors = affectedSectors,
                    Message = "Área fora dos limites do mapa."
                };
            }

            int sectorSize = Mathf.Max(1, rules.sectorSizeCells);
            var sectorSet = new HashSet<Vector2Int>();
            int forestedCount = 0;

            for (int z = area.MinZ; z < area.MaxZExclusive; z++)
            {
                int rowOffset = z * _grid.Dimensions.x;
                for (int x = area.MinX; x < area.MaxXExclusive; x++)
                {
                    if (_cells[rowOffset + x] != 0)
                    {
                        forestedCount++;
                        sectorSet.Add(_grid.CellToSector(new Vector2Int(x, z), sectorSize));
                    }
                }
            }

            affectedSectors.AddRange(sectorSet);

            if (forestedCount == 0)
            {
                return new ForestClearingProposal
                {
                    IsValid = false,
                    Failure = ForestClearingFailure.NoForestInArea,
                    Area = area,
                    ForestedCellCount = 0,
                    ClearedAreaSqM = 0f,
                    TotalCost = 0,
                    AffectedSectors = affectedSectors,
                    Message = "Não há vegetação para desmatar nesta área."
                };
            }

            long totalCost = (long)forestedCount * rules.clearingCostPerCell;
            float areaSqM = forestedCount * WorldGrid.CellAreaSqM;

            if (currentBalance < totalCost)
            {
                return new ForestClearingProposal
                {
                    IsValid = false,
                    Failure = ForestClearingFailure.InsufficientFunds,
                    Area = area,
                    ForestedCellCount = forestedCount,
                    ClearedAreaSqM = areaSqM,
                    TotalCost = totalCost,
                    AffectedSectors = affectedSectors,
                    Message = $"Saldo insuficiente para desmatar ({totalCost:N0} cr necessários)."
                };
            }

            return new ForestClearingProposal
            {
                IsValid = true,
                Failure = ForestClearingFailure.None,
                Area = area,
                ForestedCellCount = forestedCount,
                ClearedAreaSqM = areaSqM,
                TotalCost = totalCost,
                AffectedSectors = affectedSectors,
                Message = $"Desmatamento pronto: {forestedCount} células ({areaSqM:N0} m²) · {totalCost:N0} cr."
            };
        }

        public bool ApplyClearing(
            GridRect area,
            ConstructionRulesData rules,
            ref long balance,
            out ForestClearingReceipt receipt,
            out ForestClearingProposal proposal)
        {
            proposal = EstimateClearing(area, rules, balance);
            if (!proposal.IsValid)
            {
                receipt = default;
                return false;
            }

            FillForested(area, false);
            balance -= proposal.TotalCost;

            receipt = new ForestClearingReceipt
            {
                Area = area,
                ClearedCellCount = proposal.ForestedCellCount,
                ClearedAreaSqM = proposal.ClearedAreaSqM,
                TotalCost = proposal.TotalCost,
                RemainingBalance = balance,
                AffectedSectors = proposal.AffectedSectors
            };

            OnAreaCleared?.Invoke(receipt);
            return true;
        }

        private int Index(Vector2Int cell) => cell.y * _grid.Dimensions.x + cell.x;
    }
}
