using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace AirportDominion.Lab
{
    /// <summary>
    /// Optional automated 1080p capture helper, active ONLY when the standalone Player
    /// is launched with '-captureViews <outputFolder>'. Does nothing during normal play.
    /// </summary>
    public sealed class LabScreenshotCapture : MonoBehaviour
    {
        private static readonly string[] ViewFilenames =
        {
            "view1_panorama.png",
            "view2_runway_forest.png",
            "view3_apron_stands.png"
        };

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

            var orthoCam = FindFirstObjectByType<LabOrthographicCamera>();
            if (orthoCam == null)
            {
                Debug.LogError("[LabScreenshotCapture] LabOrthographicCamera not found.");
                Application.Quit(1);
                yield break;
            }

            // Allow shaders, instanced vegetation, and shadows to warm up cleanly
            for (int i = 0; i < 8; i++)
            {
                yield return null;
            }

            int count = Mathf.Min(ViewFilenames.Length, orthoCam.Bookmarks != null ? orthoCam.Bookmarks.Length : 0);
            for (int i = 0; i < count; i++)
            {
                orthoCam.ApplyBookmark(i, instant: true);
                for (int f = 0; f < 5; f++)
                {
                    yield return null;
                }

                yield return new WaitForEndOfFrame();
                string fullPath = Path.Combine(outputDirectory, ViewFilenames[i]);
                ScreenCapture.CaptureScreenshot(fullPath);
                Debug.Log($"[LabScreenshotCapture] Saved {fullPath}");

                for (int f = 0; f < 4; f++)
                {
                    yield return null;
                }
            }

            yield return new WaitForSecondsRealtime(0.6f);
            Application.Quit(0);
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
