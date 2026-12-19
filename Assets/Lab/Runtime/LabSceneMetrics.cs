using UnityEngine;

namespace AirportDominion.Lab
{
    /// <summary>
    /// Stores derived metrics for the demonstration airport layout so HUD panels (Etapa 4)
    /// and benchmark/validation tools (Etapa 5) share one authoritative data source.
    /// </summary>
    public sealed class LabSceneMetrics : MonoBehaviour
    {
        [SerializeField] private float runwayAreaSqM;
        [SerializeField] private float taxiwayAreaSqM;
        [SerializeField] private float apronAreaSqM;
        [SerializeField] private int parkingStandCount;

        public float RunwayAreaSqM => runwayAreaSqM;
        public float TaxiwayAreaSqM => taxiwayAreaSqM;
        public float ApronAreaSqM => apronAreaSqM;
        public float TotalPavedAreaSqM => runwayAreaSqM + taxiwayAreaSqM + apronAreaSqM;
        public int ParkingStandCount => parkingStandCount;

        public void SetMetrics(float runwaySqM, float taxiwaySqM, float apronSqM, int stands)
        {
            runwayAreaSqM = runwaySqM;
            taxiwayAreaSqM = taxiwaySqM;
            apronAreaSqM = apronSqM;
            parkingStandCount = stands;
        }
    }
}
