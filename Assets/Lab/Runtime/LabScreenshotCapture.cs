using System;
using System.Collections;
using System.IO;
using AirportDominion.Lab.UI;
using UnityEngine;

namespace AirportDominion.Lab
{
    /// <summary>
    /// Optional automated 1080p capture helper, active ONLY when the standalone Player
    /// is launched with '-captureViews <outputFolder>'. Does nothing during normal play.
    /// Captures 4 HUD + preview states for visual review.
    /// </summary>
    public sealed class LabScreenshotCapture : MonoBehaviour
    {
        private void Start()
        {
            string outDir = GetArgValue("-captureViews");
            if (string.IsNullOrEmpty(outDir))
            {
                return;
            }

            StartCoroutine(CaptureSequence(outDir));
        }

        private IEnumerator CaptureSequence(string outputDirectory)
        {
            Directory.CreateDirectory(outputDirectory);

            var orthoCam = FindAnyObjectByType<LabOrthographicCamera>();
            var hud = FindAnyObjectByType<LabHudController>();
            var preview = FindAnyObjectByType<LabBuildPreviewController>();

            if (orthoCam == null)
            {
                Debug.LogError("[LabScreenshotCapture] LabOrthographicCamera not found.");
                Application.Quit(1);
                yield break;
            }

            // Allow shaders, instanced vegetation, RenderTexture thumbnails, and UI layout to warm up
            for (int i = 0; i < 10; i++) yield return null;

            // 1) Panorama with clean collapsed HUD
            hud?.CancelTool();
            hud?.CloseCatalog();
            hud?.SetHelpVisible(false);
            preview?.ClearDemoOverride();
            orthoCam.ApplyBookmark(0, instant: true);
            yield return WaitAndCapture(outputDirectory, "view1_panorama_hud.png");

            // 2) Aprons & Stands catalog open (3D thumbnails) + valid green 25x30 m stand preview on apron
            orthoCam.ApplyBookmark(1, instant: true);
            hud?.OpenCategory(LabCatalogCategory.ApronsAndStands);
            hud?.SelectItem("stand_25x30");
            preview?.SetDemoPreviewWorldPosition(new Vector3(120f, LabGridConfig.AirportElevation, 185f));
            yield return WaitAndCapture(outputDirectory, "view2_catalog_valid_preview.png");

            // 3) Runways catalog open (3D thumbnails) + invalid red preview on northern steep hill
            //    positioned clearly right of the left contextual panel
            orthoCam.ApplyBookmark(1, instant: true);
            hud?.OpenCategory(LabCatalogCategory.Runways);
            hud?.SelectItem("runway_30");
            preview?.SetDemoPreviewWorldPosition(new Vector3(-65f, LabGridConfig.AirportElevation, 295f));
            yield return WaitAndCapture(outputDirectory, "view3_runway_invalid_preview.png");

            // 4) Apron detail + Help overlay (F1) open, catalog closed
            preview?.ClearDemoOverride();
            hud?.CancelTool();
            hud?.CloseCatalog();
            hud?.SetHelpVisible(true);
            orthoCam.ApplyBookmark(2, instant: true);
            yield return WaitAndCapture(outputDirectory, "view4_help_overlay.png");

            yield return new WaitForSecondsRealtime(0.6f);
            Application.Quit(0);
        }

        private IEnumerator WaitAndCapture(string dir, string filename)
        {
            // Allow 140ms USS transitions and layout/render passes to finish completely
            yield return new WaitForSecondsRealtime(0.32f);
            for (int f = 0; f < 4; f++) yield return null;
            yield return new WaitForEndOfFrame();
            string fullPath = Path.Combine(dir, filename);
            ScreenCapture.CaptureScreenshot(fullPath);
            Debug.Log($"[LabScreenshotCapture] Saved {fullPath}");
            for (int f = 0; f < 4; f++) yield return null;
        }

        private static string GetArgValue(string flag)
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (string.Equals(args[i], flag, StringComparison.OrdinalIgnoreCase))
                {
                    return args[i + 1];
                }
            }
            return null;
        }
    }
}
