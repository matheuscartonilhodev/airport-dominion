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
                    "Panorama do vale com montanhas e floresta fechada",
                    new Vector3(0f, y, 220f),
                    610f
                ),
                new LabCameraBookmark(
                    "runway_forest",
                    "Pista, taxiway, talude e muralha de floresta",
                    new Vector3(-20f, y, 115f),
                    155f
                ),
                new LabCameraBookmark(
                    "apron_stands",
                    "Detalhe do pátio, 3 vagas e borda da mata",
                    new Vector3(115f, y, 195f),
                    78f
                )
            };
        }
    }
}
