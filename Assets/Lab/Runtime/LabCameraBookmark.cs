using System;
using UnityEngine;

namespace AirportDominion.Lab
{
    [Serializable]
    public struct LabCameraBookmark
    {
        public string id;
        public string label;
        public Vector3 focusPoint;
        public float orthographicSize;

        public LabCameraBookmark(string id, string label, Vector3 focusPoint, float orthographicSize)
        {
            this.id = id;
            this.label = label;
            this.focusPoint = focusPoint;
            this.orthographicSize = orthographicSize;
        }

        public static LabCameraBookmark[] CreateDefaultBookmarks()
        {
            float y = LabGridConfig.AirportElevation;
            return new[]
            {
                new LabCameraBookmark(
                    "overview",
                    "Panorama ortográfico (4 x 4 km)",
                    new Vector3(0f, y, 40f),
                    560f
                ),
                new LabCameraBookmark(
                    "runway_apron",
                    "Aproximação pista, taxiway e pátio",
                    new Vector3(20f, y, 85f),
                    135f
                ),
                new LabCameraBookmark(
                    "apron_stands",
                    "Detalhe do pátio e 3 vagas",
                    new Vector3(120f, y, 175f),
                    52f
                )
            };
        }
    }
}
