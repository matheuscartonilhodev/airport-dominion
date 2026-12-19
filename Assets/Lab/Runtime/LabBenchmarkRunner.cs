using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using AirportDominion.Lab.UI;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Debug = UnityEngine.Debug;

namespace AirportDominion.Lab
{
    /// <summary>
    /// Optional automated 1080p benchmark runner per docs/VALIDACAO.md.
    /// Active ONLY when the standalone Player is launched with '-benchmark <outputDir>'.
    /// Has zero runtime overhead during normal interactive play.
    /// </summary>
    public sealed class LabBenchmarkRunner : MonoBehaviour
    {
        [Serializable]
        private sealed class BenchmarkEnvironment
        {
            public string timestampUtc;
            public string unityVersion;
            public string qualityLevel;
            public string renderPipelineAsset;
            public float renderScale;
            public int msaaSampleCount;
            public int mainLightShadowmapResolution;
            public float shadowDistance;
            public int shadowCascadeCount;
            public bool dynamicResolution;
            public string upscalingFilter;
            public int vSyncCount;
            public int targetFrameRate;
            public int benchmarkCap;
            public int warmupSeconds;
            public int passSeconds;
            public int passesPerScenario;
            public string processorType;
            public int processorCount;
            public int systemMemorySizeMB;
            public string graphicsDeviceName;
            public string graphicsDeviceType;
            public string graphicsDeviceVersion;
            public int graphicsMemorySizeMB;
            public int screenWidth;
            public int screenHeight;
            public int effectiveRenderWidth;
            public int effectiveRenderHeight;
            public double startupSeconds;
            public int totalVegetationInstances;
            public float totalPavedAreaSqM;
            public int parkingStandCount;
        }

        [Serializable]
        private sealed class PassResult
        {
            public string scenario;
            public int passIndex;
            public int frameCount;
            public double durationSeconds;
            public double avgFps;
            public double avgFrameMs;
            public double p50Ms;
            public double p95Ms;
            public double p99Ms;
            public double maxMs;
            public int spikesOver16_7ms;
            public int spikesOver25ms;
            public int spikesOver33_3ms;
            public double avgCpuMainMs;
            public double p95CpuMainMs;
            public double avgCpuRenderMs;
            public double avgGpuMs;
            public double p95GpuMs;
            public double gpuSampleCoveragePct;
            public int cpuSampleCount;
            public int gpuSampleCount;
            public int gcGen0Delta;
            public int gcGen1Delta;
            public int gcGen2Delta;
            public double workingSetMB;
            public double privateMemoryMB;
            public double unityTotalAllocatedMB;
            public double monoUsedMB;
            public string csvFile;
        }

        [Serializable]
        private sealed class ScenarioAggregate
        {
            public string scenario;
            public int totalFrames;
            public double avgFps;
            public double avgFrameMs;
            public double p50Ms;
            public double p95Ms;
            public double p99Ms;
            public double maxMs;
            public int totalSpikesOver16_7ms;
            public int totalSpikesOver25ms;
            public int totalSpikesOver33_3ms;
            public double avgCpuMainMs;
            public double p95CpuMainMs;
            public double avgCpuRenderMs;
            public double avgGpuMs;
            public double p95GpuMs;
            public double gpuSampleCoveragePct;
            public int totalGcGen0;
            public int totalGcGen1;
            public int totalGcGen2;
            public double peakWorkingSetMB;
            public double peakUnityAllocatedMB;
            public List<PassResult> passes = new List<PassResult>();
        }

        [Serializable]
        private sealed class BenchmarkSummary
        {
            public BenchmarkEnvironment environment;
            public List<ScenarioAggregate> scenarios = new List<ScenarioAggregate>();
            public List<string> capturedOfficialViews = new List<string>();
        }

        private static readonly Vector3[] MovementFocusPoints =
        {
            new Vector3(0f, LabGridConfig.AirportElevation, 70f),
            new Vector3(20f, LabGridConfig.AirportElevation, 95f),
            new Vector3(115f, LabGridConfig.AirportElevation, 180f),
            new Vector3(-180f, LabGridConfig.AirportElevation, 310f),
            new Vector3(-480f, LabGridConfig.AirportElevation, 0f)
        };

        private static readonly float[] MovementOrthoSizes = { 320f, 140f, 58f, 110f, 95f };

        private static readonly Vector3[] ConstructionSweepPoints =
        {
            new Vector3(120f, LabGridConfig.AirportElevation, 185f),
            new Vector3(-20f, LabGridConfig.AirportElevation, 145f),
            new Vector3(-110f, LabGridConfig.AirportElevation, 320f),
            new Vector3(210f, LabGridConfig.AirportElevation, 95f)
        };

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        [StructLayout(LayoutKind.Sequential)]
        private struct PROCESS_MEMORY_COUNTERS_EX
        {
            public uint cb;
            public uint PageFaultCount;
            public UIntPtr PeakWorkingSetSize;
            public UIntPtr WorkingSetSize;
            public UIntPtr QuotaPeakPagedPoolUsage;
            public UIntPtr QuotaPagedPoolUsage;
            public UIntPtr QuotaPeakNonPagedPoolUsage;
            public UIntPtr QuotaNonPagedPoolUsage;
            public UIntPtr PagefileUsage;
            public UIntPtr PeakPagefileUsage;
            public UIntPtr PrivateUsage;
        }

        [DllImport("kernel32.dll")]
        private static extern IntPtr GetCurrentProcess();

        [DllImport("psapi.dll", SetLastError = true)]
        private static extern bool GetProcessMemoryInfo(IntPtr hProcess, out PROCESS_MEMORY_COUNTERS_EX counters, uint size);
#endif

        private readonly FrameTiming[] _timings = new FrameTiming[1];
        private readonly StringBuilder _csvSb = new StringBuilder(262144);
        private string _outputDir;
        private int _benchmarkCap;
        private int _warmupSeconds = 30;
        private int _passSeconds = 60;
        private int _passesPerScenario = 3;
        private bool _captureOfficialViews;
        private BenchmarkSummary _summary;

        private void Start()
        {
            _outputDir = GetArgValue("-benchmark");
            if (string.IsNullOrEmpty(_outputDir))
            {
                enabled = false;
                return;
            }

            _benchmarkCap = ParseIntArg("-benchmarkCap", 0);
            _warmupSeconds = Mathf.Max(1, ParseIntArg("-warmup", 30));
            _passSeconds = Mathf.Max(1, ParseIntArg("-passSeconds", 60));
            _passesPerScenario = Mathf.Max(1, ParseIntArg("-passes", 3));
            _captureOfficialViews = HasFlag("-captureOfficialViews");

            StartCoroutine(RunBenchmarkSequence());
        }

        private IEnumerator RunBenchmarkSequence()
        {
            Directory.CreateDirectory(_outputDir);

            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = _benchmarkCap > 0 ? _benchmarkCap : -1;
            Application.runInBackground = true;

            // Let initial scene/UI/vegetation warm up a few frames before measuring startup
            for (int i = 0; i < 6; i++) yield return null;

            double startupSeconds = 0.0;
            try
            {
                using (Process proc = Process.GetCurrentProcess())
                {
                    startupSeconds = (DateTime.UtcNow - proc.StartTime.ToUniversalTime()).TotalSeconds;
                }
            }
            catch
            {
                startupSeconds = Time.realtimeSinceStartupAsDouble;
            }

            var orthoCam = FindAnyObjectByType<LabOrthographicCamera>();
            var hud = FindAnyObjectByType<LabHudController>();
            var preview = FindAnyObjectByType<LabBuildPreviewController>();
            var metrics = FindAnyObjectByType<LabSceneMetrics>();
            var vegetation = FindAnyObjectByType<LabVegetationInstancer>();

            if (orthoCam == null)
            {
                Debug.LogError("[LabBenchmarkRunner] LabOrthographicCamera not found.");
                Application.Quit(1);
                yield break;
            }

            _summary = new BenchmarkSummary
            {
                environment = CollectEnvironment(startupSeconds, metrics, vegetation)
            };
            SaveSummary();

            Debug.Log(
                $"[LabBenchmarkRunner] Start | Cap={_benchmarkCap} | Warmup={_warmupSeconds}s | " +
                $"Pass={_passSeconds}s x {_passesPerScenario} | Startup={startupSeconds:F2}s | " +
                $"Screen={Screen.width}x{Screen.height} | Effective={_summary.environment.effectiveRenderWidth}x{_summary.environment.effectiveRenderHeight} | " +
                $"MSAA={_summary.environment.msaaSampleCount} | GPU={_summary.environment.graphicsDeviceName}"
            );

            if (_captureOfficialViews)
            {
                yield return CaptureOfficialViews(orthoCam, hud, preview);
                SaveSummary();
            }

            string[] scenarioOrder = { "panorama", "movement", "construction" };
            foreach (string scenario in scenarioOrder)
            {
                ScenarioAggregate agg = new ScenarioAggregate { scenario = scenario };
                _summary.scenarios.Add(agg);

                SetupScenario(scenario, orthoCam, hud, preview, 0f, -1);

                // Warmup (unrecorded) to separate cold shader compilation from measured passes
                Debug.Log($"[LabBenchmarkRunner] Scenario '{scenario}' warmup ({_warmupSeconds}s)...");
                double warmupElapsed = 0.0;
                var warmupSw = Stopwatch.StartNew();
                while (warmupElapsed < _warmupSeconds)
                {
                    warmupElapsed = warmupSw.Elapsed.TotalSeconds;
                    UpdateScenarioState(scenario, orthoCam, hud, preview, warmupElapsed, isWarmup: true, out _);
                    yield return null;
                }
                warmupSw.Stop();

                var allFrameMs = new List<double>(4096);
                var allCpuMainMs = new List<double>(4096);
                var allCpuRenderMs = new List<double>(4096);
                var allGpuMs = new List<double>(4096);

                for (int pass = 1; pass <= _passesPerScenario; pass++)
                {
                    var passOutput = new PassOutput();
                    yield return RunMeasuredPass(scenario, pass, orthoCam, hud, preview, passOutput);

                    PassResult result = passOutput.result;
                    agg.passes.Add(result);
                    allFrameMs.AddRange(passOutput.frameMsList);
                    allCpuMainMs.AddRange(passOutput.cpuMainList);
                    allCpuRenderMs.AddRange(passOutput.cpuRenderList);
                    allGpuMs.AddRange(passOutput.gpuList);

                    agg.totalFrames += result.frameCount;
                    agg.totalSpikesOver16_7ms += result.spikesOver16_7ms;
                    agg.totalSpikesOver25ms += result.spikesOver25ms;
                    agg.totalSpikesOver33_3ms += result.spikesOver33_3ms;
                    agg.totalGcGen0 += result.gcGen0Delta;
                    agg.totalGcGen1 += result.gcGen1Delta;
                    agg.totalGcGen2 += result.gcGen2Delta;
                    agg.peakWorkingSetMB = Math.Max(agg.peakWorkingSetMB, result.workingSetMB);
                    agg.peakUnityAllocatedMB = Math.Max(agg.peakUnityAllocatedMB, result.unityTotalAllocatedMB);

                    SaveSummary();
                }

                FinalizeAggregate(agg, allFrameMs, allCpuMainMs, allCpuRenderMs, allGpuMs);
                SaveSummary();

                Debug.Log(
                    $"[LabBenchmarkRunner] Aggregate '{scenario}': " +
                    $"FPS={agg.avgFps:F2} | p50={agg.p50Ms:F2}ms | p95={agg.p95Ms:F2}ms | p99={agg.p99Ms:F2}ms | max={agg.maxMs:F2}ms | " +
                    $"CPU={agg.avgCpuMainMs:F2}ms | Render={agg.avgCpuRenderMs:F2}ms | GPU={agg.avgGpuMs:F2}ms ({agg.gpuSampleCoveragePct:F0}%) | " +
                    $"GC={agg.totalGcGen0}/{agg.totalGcGen1}/{agg.totalGcGen2} | PeakWS={agg.peakWorkingSetMB:F0}MB"
                );
            }

            // Cleanly clear preview overrides before exit
            preview?.ClearDemoOverride();
            hud?.CancelTool();
            hud?.CloseCatalog();
            hud?.SetHelpVisible(false);

            Debug.Log($"[LabBenchmarkRunner] Finished successfully. Summary: {Path.Combine(_outputDir, "benchmark_summary.json")}");
            yield return new WaitForSecondsRealtime(0.4f);
            Application.Quit(0);
        }

        private IEnumerator CaptureOfficialViews(
            LabOrthographicCamera orthoCam,
            LabHudController hud,
            LabBuildPreviewController preview)
        {
            // View 1: Panorama
            SetupScenario("panorama", orthoCam, hud, preview, 0f, -1);
            yield return new WaitForSecondsRealtime(0.6f);
            yield return CapturePng("official_view1_panorama.png");

            // View 2: Close-up on runway, taxiway, apron and trees
            preview?.ClearDemoOverride();
            hud?.CancelTool();
            hud?.CloseCatalog();
            hud?.SetHelpVisible(false);
            orthoCam.ApplyBookmark(2, instant: true);
            yield return new WaitForSecondsRealtime(0.6f);
            yield return CapturePng("official_view2_closeup.png");

            // View 3: Construction in use (catalog open + 3D thumbnails + valid preview + contextual panel)
            orthoCam.ApplyBookmark(1, instant: true);
            hud?.OpenCategory(LabCatalogCategory.ApronsAndStands);
            hud?.SelectItem("stand_25x30");
            preview?.SetDemoPreviewWorldPosition(new Vector3(120f, LabGridConfig.AirportElevation, 185f));
            yield return new WaitForSecondsRealtime(0.6f);
            yield return CapturePng("official_view3_construction.png");
        }

        private IEnumerator CapturePng(string filename)
        {
            for (int i = 0; i < 4; i++) yield return null;
            yield return new WaitForEndOfFrame();
            string fullPath = Path.Combine(_outputDir, filename);
            ScreenCapture.CaptureScreenshot(fullPath);
            _summary.capturedOfficialViews.Add(filename);
            Debug.Log($"[LabBenchmarkRunner] Captured {fullPath}");
            for (int i = 0; i < 4; i++) yield return null;
        }

        private sealed class PassOutput
        {
            public PassResult result;
            public readonly List<double> frameMsList = new List<double>(4096);
            public readonly List<double> cpuMainList = new List<double>(4096);
            public readonly List<double> cpuRenderList = new List<double>(4096);
            public readonly List<double> gpuList = new List<double>(4096);
        }

        private IEnumerator RunMeasuredPass(
            string scenario,
            int passIndex,
            LabOrthographicCamera orthoCam,
            LabHudController hud,
            LabBuildPreviewController preview,
            PassOutput output)
        {
            List<double> frameMsList = output.frameMsList;
            List<double> cpuMainList = output.cpuMainList;
            List<double> cpuRenderList = output.cpuRenderList;
            List<double> gpuList = output.gpuList;

            _csvSb.Clear();
            _csvSb.AppendLine("frame,frame_ms,cpu_main_ms,cpu_render_ms,gpu_ms,event_tag");

            int gc0Start = GC.CollectionCount(0);
            int gc1Start = GC.CollectionCount(1);
            int gc2Start = GC.CollectionCount(2);

            double elapsed = 0.0;
            int spikes16 = 0;
            int spikes25 = 0;
            int spikes33 = 0;
            int frameIdx = 0;

            // Align stopwatch to start of the first measured frame
            yield return null;
            var passSw = Stopwatch.StartNew();
            double lastElapsed = 0.0;

            while (elapsed < _passSeconds)
            {
                UpdateScenarioState(scenario, orthoCam, hud, preview, elapsed, isWarmup: false, out string eventTag);
                FrameTimingManager.CaptureFrameTimings();

                yield return null;

                elapsed = passSw.Elapsed.TotalSeconds;
                double frameMs = (elapsed - lastElapsed) * 1000.0;
                lastElapsed = elapsed;

                double cpuMain = 0.0;
                double cpuRender = 0.0;
                double gpu = 0.0;

                uint captured = FrameTimingManager.GetLatestTimings(1, _timings);
                if (captured > 0)
                {
                    cpuMain = _timings[0].cpuMainThreadFrameTime;
                    cpuRender = _timings[0].cpuRenderThreadFrameTime;
                    gpu = _timings[0].gpuFrameTime;

                    if (cpuMain > 0.0) cpuMainList.Add(cpuMain);
                    if (cpuRender > 0.0) cpuRenderList.Add(cpuRender);
                    if (gpu > 0.0) gpuList.Add(gpu);
                }

                frameMsList.Add(frameMs);
                if (frameMs > 16.7) spikes16++;
                if (frameMs > 25.0) spikes25++;
                if (frameMs > 33.3) spikes33++;

                _csvSb.Append(frameIdx)
                    .Append(',')
                    .Append(frameMs.ToString("F4", CultureInfo.InvariantCulture))
                    .Append(',')
                    .Append(cpuMain.ToString("F4", CultureInfo.InvariantCulture))
                    .Append(',')
                    .Append(cpuRender.ToString("F4", CultureInfo.InvariantCulture))
                    .Append(',')
                    .Append(gpu.ToString("F4", CultureInfo.InvariantCulture))
                    .Append(',')
                    .AppendLine(eventTag ?? string.Empty);

                frameIdx++;
            }

            passSw.Stop();

            int gc0Delta = GC.CollectionCount(0) - gc0Start;
            int gc1Delta = GC.CollectionCount(1) - gc1Start;
            int gc2Delta = GC.CollectionCount(2) - gc2Start;

            QueryProcessMemoryMB(out double workingSetMB, out double privateMemMB);

            double unityAllocatedMB = Profiler.GetTotalAllocatedMemoryLong() / (1024.0 * 1024.0);
            double monoUsedMB = Profiler.GetMonoUsedSizeLong() / (1024.0 * 1024.0);

            string csvFile = $"{scenario}_pass{passIndex}.csv";
            File.WriteAllText(Path.Combine(_outputDir, csvFile), _csvSb.ToString(), Encoding.UTF8);

            var sortedFrames = new List<double>(frameMsList);
            sortedFrames.Sort();
            var sortedCpuMain = new List<double>(cpuMainList);
            sortedCpuMain.Sort();
            var sortedGpu = new List<double>(gpuList);
            sortedGpu.Sort();

            double avgFrameMs = Mean(frameMsList);
            double avgFps = elapsed > 0.0001 ? frameIdx / elapsed : 0.0;

            PassResult result = new PassResult
            {
                scenario = scenario,
                passIndex = passIndex,
                frameCount = frameIdx,
                durationSeconds = elapsed,
                avgFps = avgFps,
                avgFrameMs = avgFrameMs,
                p50Ms = Percentile(sortedFrames, 0.50),
                p95Ms = Percentile(sortedFrames, 0.95),
                p99Ms = Percentile(sortedFrames, 0.99),
                maxMs = sortedFrames.Count > 0 ? sortedFrames[sortedFrames.Count - 1] : 0.0,
                spikesOver16_7ms = spikes16,
                spikesOver25ms = spikes25,
                spikesOver33_3ms = spikes33,
                avgCpuMainMs = Mean(cpuMainList),
                p95CpuMainMs = Percentile(sortedCpuMain, 0.95),
                avgCpuRenderMs = Mean(cpuRenderList),
                avgGpuMs = Mean(gpuList),
                p95GpuMs = Percentile(sortedGpu, 0.95),
                gpuSampleCoveragePct = frameIdx > 0 ? (gpuList.Count * 100.0) / frameIdx : 0.0,
                cpuSampleCount = cpuMainList.Count,
                gpuSampleCount = gpuList.Count,
                gcGen0Delta = gc0Delta,
                gcGen1Delta = gc1Delta,
                gcGen2Delta = gc2Delta,
                workingSetMB = workingSetMB,
                privateMemoryMB = privateMemMB,
                unityTotalAllocatedMB = unityAllocatedMB,
                monoUsedMB = monoUsedMB,
                csvFile = csvFile
            };
            output.result = result;

            Debug.Log(
                $"[LabBenchmarkRunner] {scenario} pass {passIndex}/{_passesPerScenario}: " +
                $"frames={result.frameCount} | FPS={result.avgFps:F2} | avg={result.avgFrameMs:F2}ms | " +
                $"p50={result.p50Ms:F2}ms | p95={result.p95Ms:F2}ms | p99={result.p99Ms:F2}ms | max={result.maxMs:F2}ms | " +
                $"CPU={result.avgCpuMainMs:F2}ms | Render={result.avgCpuRenderMs:F2}ms | GPU={result.avgGpuMs:F2}ms ({result.gpuSampleCoveragePct:F0}%) | " +
                $"GC={gc0Delta}/{gc1Delta}/{gc2Delta} | WS={workingSetMB:F0}MB"
            );
        }

        private int _lastConstructionCategoryBucket = -1;
        private int _lastConstructionRotBucket = -1;

        private void SetupScenario(
            string scenario,
            LabOrthographicCamera orthoCam,
            LabHudController hud,
            LabBuildPreviewController preview,
            double t,
            int rotBucket)
        {
            _lastConstructionCategoryBucket = -1;
            _lastConstructionRotBucket = rotBucket;

            if (scenario == "panorama")
            {
                preview?.ClearDemoOverride();
                hud?.CancelTool();
                hud?.CloseCatalog();
                hud?.SetHelpVisible(false);
                orthoCam.ApplyBookmark(0, instant: true);
            }
            else if (scenario == "movement")
            {
                preview?.ClearDemoOverride();
                hud?.CancelTool();
                hud?.CloseCatalog();
                hud?.SetHelpVisible(false);
                orthoCam.SetExternalView(new Vector3(0f, LabGridConfig.AirportElevation, 70f), 320f, instant: true);
            }
            else if (scenario == "construction")
            {
                hud?.SetHelpVisible(false);
                orthoCam.ApplyBookmark(1, instant: true);
                hud?.OpenCategory(LabCatalogCategory.ApronsAndStands);
                hud?.SelectItem("stand_25x30");
                preview?.SetDemoPreviewWorldPosition(new Vector3(120f, LabGridConfig.AirportElevation, 185f));
                _lastConstructionCategoryBucket = 0;
            }
        }

        private void UpdateScenarioState(
            string scenario,
            LabOrthographicCamera orthoCam,
            LabHudController hud,
            LabBuildPreviewController preview,
            double elapsedSeconds,
            bool isWarmup,
            out string eventTag)
        {
            eventTag = string.Empty;

            if (scenario == "panorama")
            {
                return;
            }

            if (scenario == "movement")
            {
                // Deterministic 30-second loop panning and zooming across airport, apron, forest ridge and west threshold
                float cycle = (float)((elapsedSeconds % 30.0) / 30.0);
                float scaled = cycle * MovementFocusPoints.Length;
                int i0 = Mathf.FloorToInt(scaled) % MovementFocusPoints.Length;
                int i1 = (i0 + 1) % MovementFocusPoints.Length;
                float u = scaled - Mathf.Floor(scaled);
                float smooth = u * u * (3f - 2f * u);

                Vector3 focus = Vector3.Lerp(MovementFocusPoints[i0], MovementFocusPoints[i1], smooth);
                float size = Mathf.Lerp(MovementOrthoSizes[i0], MovementOrthoSizes[i1], smooth);
                orthoCam.SetExternalView(focus, size, instant: true);
                return;
            }

            if (scenario == "construction")
            {
                // Switch catalog mid-pass (30s) to expose any category/thumbnail-switch spikes
                int catBucket = ((int)(elapsedSeconds / 30.0)) % 2;
                if (catBucket != _lastConstructionCategoryBucket)
                {
                    _lastConstructionCategoryBucket = catBucket;
                    if (catBucket == 0)
                    {
                        hud?.OpenCategory(LabCatalogCategory.ApronsAndStands);
                        hud?.SelectItem("stand_25x30");
                        eventTag = "cat_aprons";
                    }
                    else
                    {
                        hud?.OpenCategory(LabCatalogCategory.Runways);
                        hud?.SelectItem("runway_30");
                        eventTag = "cat_runways";
                    }
                }

                // Sweep preview smoothly along apron -> clearing -> northern forested hill -> south-east taxiway
                float cycle = (float)((elapsedSeconds % 20.0) / 20.0);
                float scaled = cycle * ConstructionSweepPoints.Length;
                int i0 = Mathf.FloorToInt(scaled) % ConstructionSweepPoints.Length;
                int i1 = (i0 + 1) % ConstructionSweepPoints.Length;
                float u = scaled - Mathf.Floor(scaled);
                float smooth = u * u * (3f - 2f * u);
                Vector3 pos = Vector3.Lerp(ConstructionSweepPoints[i0], ConstructionSweepPoints[i1], smooth);

                preview?.SetDemoPreviewWorldPosition(pos);

                int rotBucket = (int)(elapsedSeconds / 10.0);
                if (!isWarmup && rotBucket != _lastConstructionRotBucket)
                {
                    _lastConstructionRotBucket = rotBucket;
                    preview?.RotatePreview90();
                    if (string.IsNullOrEmpty(eventTag)) eventTag = "rotate_90";
                }
            }
        }

        private static void FinalizeAggregate(
            ScenarioAggregate agg,
            List<double> allFrameMs,
            List<double> allCpuMainMs,
            List<double> allCpuRenderMs,
            List<double> allGpuMs)
        {
            double totalDuration = 0.0;
            for (int i = 0; i < agg.passes.Count; i++)
            {
                totalDuration += agg.passes[i].durationSeconds;
            }

            var sortedFrames = new List<double>(allFrameMs);
            sortedFrames.Sort();
            var sortedCpuMain = new List<double>(allCpuMainMs);
            sortedCpuMain.Sort();
            var sortedGpu = new List<double>(allGpuMs);
            sortedGpu.Sort();

            agg.avgFps = totalDuration > 0.0001 ? agg.totalFrames / totalDuration : 0.0;
            agg.avgFrameMs = Mean(allFrameMs);
            agg.p50Ms = Percentile(sortedFrames, 0.50);
            agg.p95Ms = Percentile(sortedFrames, 0.95);
            agg.p99Ms = Percentile(sortedFrames, 0.99);
            agg.maxMs = sortedFrames.Count > 0 ? sortedFrames[sortedFrames.Count - 1] : 0.0;
            agg.avgCpuMainMs = Mean(allCpuMainMs);
            agg.p95CpuMainMs = Percentile(sortedCpuMain, 0.95);
            agg.avgCpuRenderMs = Mean(allCpuRenderMs);
            agg.avgGpuMs = Mean(allGpuMs);
            agg.p95GpuMs = Percentile(sortedGpu, 0.95);
            agg.gpuSampleCoveragePct = agg.totalFrames > 0 ? (allGpuMs.Count * 100.0) / agg.totalFrames : 0.0;
        }

        private BenchmarkEnvironment CollectEnvironment(
            double startupSeconds,
            LabSceneMetrics metrics,
            LabVegetationInstancer vegetation)
        {
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            float renderScale = urp != null ? urp.renderScale : 1f;
            int totalVeg = 0;
            if (vegetation != null && vegetation.VegetationData != null && vegetation.VegetationData.allMatrices != null)
            {
                totalVeg = vegetation.VegetationData.allMatrices.Length;
            }

            return new BenchmarkEnvironment
            {
                timestampUtc = DateTime.UtcNow.ToString("O"),
                unityVersion = Application.unityVersion,
                qualityLevel = QualitySettings.names != null && QualitySettings.GetQualityLevel() < QualitySettings.names.Length
                    ? QualitySettings.names[QualitySettings.GetQualityLevel()]
                    : "unknown",
                renderPipelineAsset = urp != null ? urp.name : (GraphicsSettings.currentRenderPipeline != null ? GraphicsSettings.currentRenderPipeline.name : "none"),
                renderScale = renderScale,
                msaaSampleCount = urp != null ? urp.msaaSampleCount : 0,
                mainLightShadowmapResolution = urp != null ? urp.mainLightShadowmapResolution : 0,
                shadowDistance = urp != null ? urp.shadowDistance : 0f,
                shadowCascadeCount = urp != null ? urp.shadowCascadeCount : 0,
                dynamicResolution = Camera.main != null && Camera.main.allowDynamicResolution,
                upscalingFilter = urp != null
                    ? (Mathf.Approximately(urp.renderScale, 1f) ? "Disabled (RenderScale=100%)" : $"Scaled ({urp.renderScale:F2})")
                    : "none",
                vSyncCount = QualitySettings.vSyncCount,
                targetFrameRate = Application.targetFrameRate,
                benchmarkCap = _benchmarkCap,
                warmupSeconds = _warmupSeconds,
                passSeconds = _passSeconds,
                passesPerScenario = _passesPerScenario,
                processorType = SystemInfo.processorType,
                processorCount = SystemInfo.processorCount,
                systemMemorySizeMB = SystemInfo.systemMemorySize,
                graphicsDeviceName = SystemInfo.graphicsDeviceName,
                graphicsDeviceType = SystemInfo.graphicsDeviceType.ToString(),
                graphicsDeviceVersion = SystemInfo.graphicsDeviceVersion,
                graphicsMemorySizeMB = SystemInfo.graphicsMemorySize,
                screenWidth = Screen.width,
                screenHeight = Screen.height,
                effectiveRenderWidth = Mathf.RoundToInt(Screen.width * renderScale),
                effectiveRenderHeight = Mathf.RoundToInt(Screen.height * renderScale),
                startupSeconds = startupSeconds,
                totalVegetationInstances = totalVeg,
                totalPavedAreaSqM = metrics != null ? metrics.TotalPavedAreaSqM : 0f,
                parkingStandCount = metrics != null ? metrics.ParkingStandCount : 0
            };
        }

        private static void QueryProcessMemoryMB(out double workingSetMB, out double privateMemMB)
        {
            workingSetMB = 0.0;
            privateMemMB = 0.0;
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            try
            {
                PROCESS_MEMORY_COUNTERS_EX pmc = default;
                pmc.cb = (uint)Marshal.SizeOf<PROCESS_MEMORY_COUNTERS_EX>();
                if (GetProcessMemoryInfo(GetCurrentProcess(), out pmc, pmc.cb))
                {
                    workingSetMB = pmc.WorkingSetSize.ToUInt64() / (1024.0 * 1024.0);
                    privateMemMB = pmc.PrivateUsage.ToUInt64() / (1024.0 * 1024.0);
                    return;
                }
            }
            catch
            {
                // Fall back to System.Diagnostics below
            }
#endif
            try
            {
                using (Process proc = Process.GetCurrentProcess())
                {
                    proc.Refresh();
                    workingSetMB = proc.WorkingSet64 / (1024.0 * 1024.0);
                    privateMemMB = proc.PrivateMemorySize64 / (1024.0 * 1024.0);
                }
            }
            catch
            {
                // Leave at 0 if unavailable
            }
        }

        private void SaveSummary()
        {
            if (_summary == null || string.IsNullOrEmpty(_outputDir)) return;
            string json = JsonUtility.ToJson(_summary, true);
            File.WriteAllText(Path.Combine(_outputDir, "benchmark_summary.json"), json, Encoding.UTF8);
        }

        private static double Mean(List<double> values)
        {
            if (values == null || values.Count == 0) return 0.0;
            double sum = 0.0;
            for (int i = 0; i < values.Count; i++) sum += values[i];
            return sum / values.Count;
        }

        private static double Percentile(List<double> sortedValues, double p)
        {
            if (sortedValues == null || sortedValues.Count == 0) return 0.0;
            double idx = (sortedValues.Count - 1) * p;
            int lo = (int)Math.Floor(idx);
            int hi = (int)Math.Ceiling(idx);
            if (lo == hi) return sortedValues[lo];
            return sortedValues[lo] + (sortedValues[hi] - sortedValues[lo]) * (idx - lo);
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

        private static bool HasFlag(string flag)
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                if (string.Equals(args[i], flag, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        private static int ParseIntArg(string flag, int fallback)
        {
            string val = GetArgValue(flag);
            if (!string.IsNullOrEmpty(val) && int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed))
            {
                return parsed;
            }
            return fallback;
        }
    }
}
