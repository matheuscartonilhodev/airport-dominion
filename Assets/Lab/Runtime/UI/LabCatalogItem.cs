using System;
using UnityEngine;

namespace AirportDominion.Lab.UI
{
    public enum LabCatalogCategory
    {
        Runways = 0,
        Taxiways = 1,
        ApronsAndStands = 2
    }

    public enum LabThumbnailKind
    {
        Runway30 = 0,
        Runway20 = 1,
        Taxiway25 = 2,
        Taxiway15 = 3,
        Apron = 4,
        ParkingStand = 5
    }

    [Serializable]
    public sealed class LabCatalogItem
    {
        public string id;
        public LabCatalogCategory category;
        public string displayName;
        public string dimensionsLabel;
        public string costLabel;
        public float previewSizeX;
        public float previewSizeZ;
        public float maxSlopePercent;
        public int costPerSqM;
        public int flatCost;
        public bool isFlatCost;
        public LabThumbnailKind thumbnailKind;
        public string description;

        public float AreaSqM => previewSizeX * previewSizeZ;
        public int ProvisionalCost => isFlatCost ? flatCost : Mathf.RoundToInt(AreaSqM * costPerSqM);

        public static string GetCategoryTitle(LabCatalogCategory category)
        {
            return category switch
            {
                LabCatalogCategory.Runways => "PISTAS",
                LabCatalogCategory.Taxiways => "TAXIWAYS",
                LabCatalogCategory.ApronsAndStands => "PÁTIOS E VAGAS",
                _ => "CATÁLOGO"
            };
        }

        public static LabCatalogItem[] CreateDemoCatalog()
        {
            return new[]
            {
                new LabCatalogItem
                {
                    id = "runway_30",
                    category = LabCatalogCategory.Runways,
                    displayName = "Pista Regional 30 m",
                    dimensionsLabel = "120 × 30 m",
                    costLabel = "55 cr/m²",
                    previewSizeX = 120f,
                    previewSizeZ = 30f,
                    maxSlopePercent = 2.5f,
                    costPerSqM = 55,
                    isFlatCost = false,
                    thumbnailKind = LabThumbnailKind.Runway30,
                    description = "Trecho amostral com acostamento e sinalização ICAO."
                },
                new LabCatalogItem
                {
                    id = "runway_20",
                    category = LabCatalogCategory.Runways,
                    displayName = "Pista Executiva 20 m",
                    dimensionsLabel = "90 × 20 m",
                    costLabel = "55 cr/m²",
                    previewSizeX = 90f,
                    previewSizeZ = 20f,
                    maxSlopePercent = 2.5f,
                    costPerSqM = 55,
                    isFlatCost = false,
                    thumbnailKind = LabThumbnailKind.Runway20,
                    description = "Faixa compacta para aviação geral e regional leve."
                },
                new LabCatalogItem
                {
                    id = "taxiway_25",
                    category = LabCatalogCategory.Taxiways,
                    displayName = "Taxiway Padrão 25 m",
                    dimensionsLabel = "50 × 25 m",
                    costLabel = "36 cr/m²",
                    previewSizeX = 50f,
                    previewSizeZ = 25f,
                    maxSlopePercent = 4.0f,
                    costPerSqM = 36,
                    isFlatCost = false,
                    thumbnailKind = LabThumbnailKind.Taxiway25,
                    description = "Trecho padrão com eixo amarelo e faixa de espera."
                },
                new LabCatalogItem
                {
                    id = "taxiway_15",
                    category = LabCatalogCategory.Taxiways,
                    displayName = "Taxiway Auxiliar 15 m",
                    dimensionsLabel = "40 × 15 m",
                    costLabel = "36 cr/m²",
                    previewSizeX = 40f,
                    previewSizeZ = 15f,
                    maxSlopePercent = 4.0f,
                    costPerSqM = 36,
                    isFlatCost = false,
                    thumbnailKind = LabThumbnailKind.Taxiway15,
                    description = "Conexão leve para pátios secundários e hangares."
                },
                new LabCatalogItem
                {
                    id = "apron_concrete",
                    category = LabCatalogCategory.ApronsAndStands,
                    displayName = "Pátio de Concreto",
                    dimensionsLabel = "60 × 45 m",
                    costLabel = "30 cr/m²",
                    previewSizeX = 60f,
                    previewSizeZ = 45f,
                    maxSlopePercent = 2.5f,
                    costPerSqM = 30,
                    isFlatCost = false,
                    thumbnailKind = LabThumbnailKind.Apron,
                    description = "Lajes de concreto com guia de taxilane."
                },
                new LabCatalogItem
                {
                    id = "stand_25x30",
                    category = LabCatalogCategory.ApronsAndStands,
                    displayName = "Vaga Padrão 25×30 m",
                    dimensionsLabel = "25 × 30 m",
                    costLabel = "12.500 cr",
                    previewSizeX = 25f,
                    previewSizeZ = 30f,
                    maxSlopePercent = 2.0f,
                    flatCost = 12500,
                    isFlatCost = true,
                    thumbnailKind = LabThumbnailKind.ParkingStand,
                    description = "Envelope de segurança, guia de nariz e área GSE."
                }
            };
        }
    }
}
