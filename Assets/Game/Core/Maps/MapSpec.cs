using System;
using AirportDominion.Core.Grid;
using UnityEngine;

namespace AirportDominion.Core.Maps
{
    /// <summary>
    /// Immutable authoring definition for a fixed playable map in the Airport Dominion catalog.
    /// Matches the 3 maps preserved in the Godot reference (fff44a9): Planície, Vale, Colinas.
    /// </summary>
    [Serializable]
    public sealed class MapSpec
    {
        public string id;
        public string title;
        public string description;
        public MapProfileKind profile;
        public int terrainSeed;
        public Vector2Int mapCells;

        public MapSpec(
            string id,
            string title,
            string description,
            MapProfileKind profile,
            int terrainSeed,
            Vector2Int mapCells)
        {
            this.id = id;
            this.title = title;
            this.description = description;
            this.profile = profile;
            this.terrainSeed = terrainSeed;
            this.mapCells = mapCells;
        }

        public static MapSpec[] CreateDefaultCatalog()
        {
            var defaultSize = new Vector2Int(WorldGrid.DefaultMapCells, WorldGrid.DefaultMapCells);
            return new[]
            {
                new MapSpec(
                    "planicie",
                    "Planície",
                    "Área predominantemente plana cercada por bosques densos e ondulações suaves nas bordas.",
                    MapProfileKind.Plain,
                    4137,
                    defaultSize
                ),
                new MapSpec(
                    "vale",
                    "Vale",
                    "Platô central amplo cercado por relevo montanhoso e floresta fechada.",
                    MapProfileKind.Valley,
                    27419,
                    defaultSize
                ),
                new MapSpec(
                    "colinas",
                    "Colinas",
                    "Relevo moderado e recortado com uma faixa plana para expansão inicial.",
                    MapProfileKind.Hills,
                    -9876,
                    defaultSize
                )
            };
        }
    }
}
