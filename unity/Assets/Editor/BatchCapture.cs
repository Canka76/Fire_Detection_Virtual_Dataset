// BatchCapture.cs — batch-mode entry points for pilot and full captures.
//
// Editor play-mode (isPlaying=true) in -batchmode does not render frames;
// PerceptionCamera requires a rendered frame per step.  Use BuildAndCapture
// which builds a temporary standalone player and runs it — the standalone
// game loop renders every frame even when launched headlessly.
//
// Fire-mode pilot (200 frames):
//   Unity.exe -batchmode -quit -projectPath <proj> -logFile <log>
//             -executeMethod FireDT.BatchCapture.BuildAndRunFireCapture
//
// Full 8,000-frame fire run:
//   -executeMethod FireDT.BatchCapture.BuildAndRunFireCaptureFull
//
// Nuisance run (1,000 frames):
//   -executeMethod FireDT.BatchCapture.BuildAndRunNuisanceCapture
//
// The standalone player exits when FixedLengthScenario.OnComplete fires.
// SOLO output goes to the same %USERPROFILE%/AppData/LocalLow/<company>/<product>/
// path as interactive play-mode runs.  Locate it from the player log line
// "Dataset will be generated at" or search for solo/ under LocalLow/FireDT.
//
// How it survives the domain reload:
//   Setting EditorApplication.isPlaying = true triggers a domain reload before
//   play mode actually starts.  [InitializeOnLoad] on CaptureExitWatcher
//   re-registers the playModeStateChanged callback after every reload, so the
//   exit hook is in place when play mode eventually ends.

using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Perception.Randomization.Scenarios;

namespace FireDT
{
    // ── exit watcher (survives domain reload via [InitializeOnLoad]) ──────────

    [InitializeOnLoad]
    static class CaptureExitWatcher
    {
        // Key written to EditorPrefs before isPlaying = true so we know
        // a capture is in flight after the domain reload.
        const string k_InFlightKey = "FireDT.BatchCapture.InFlight";

        static CaptureExitWatcher()
        {
            // Re-register on every domain reload.
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.ExitingPlayMode)
                return;

            // Only act if a capture was actually in flight.
            if (!EditorPrefs.GetBool(k_InFlightKey, false))
                return;

            EditorPrefs.DeleteKey(k_InFlightKey);
            Debug.Log("[BatchCapture] Play mode ended — scenario complete. Exiting.");
            EditorApplication.Exit(0);
        }

        internal static void MarkInFlight()
            => EditorPrefs.SetBool(k_InFlightKey, true);
    }

    // ── public API ────────────────────────────────────────────────────────────

    public static class BatchCapture
    {
        const string ScenePath = "Assets/Scenes/IndustrialFire/IndustrialFire.unity";

        /// Pilot: 200 fire frames.  NuisanceRandomizer stays disabled.
        public static void RunFireCapture()
            => StartCapture(iterationCount: 200, fireMode: true);

        /// Full run: 8,000 fire frames.
        public static void RunFireCaptureFull()
            => StartCapture(iterationCount: 8000, fireMode: true);

        /// Nuisance run: 1,000 negative frames (no Labeling components active).
        public static void RunNuisanceCapture()
            => StartCapture(iterationCount: 1000, fireMode: false);

        // ── implementation ────────────────────────────────────────────────────

        static void StartCapture(int iterationCount, bool fireMode)
        {
            Debug.Log($"[BatchCapture] mode={(fireMode ? "fire" : "nuisance")} " +
                      $"iterations={iterationCount}");

            // Open the scene synchronously.
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                Debug.LogError("[BatchCapture] Scene not found: " + ScenePath +
                    "  — run FireDT.BuildScene.Build first.");
                EditorApplication.Exit(1);
                return;
            }

            // Find the FixedLengthScenario and patch iteration count + mode.
            var scenario = UnityEngine.Object.FindObjectOfType<FixedLengthScenario>();
            if (scenario == null)
            {
                Debug.LogError("[BatchCapture] No FixedLengthScenario found in scene.");
                EditorApplication.Exit(1);
                return;
            }

            int validationErrors = CaptureSceneValidator.RunValidation(out var validationLog);
            foreach (var line in validationLog) Debug.Log(line);
            if (validationErrors > 0)
            {
                Debug.LogError($"[BatchCapture] Aborting: CaptureSceneValidator found " +
                    $"{validationErrors} error(s) — fix the scene before capturing " +
                    "(see fire-visibility-gate-failure.md).");
                EditorApplication.Exit(1);
                return;
            }

            scenario.constants.iterationCount = iterationCount;

            foreach (var r in scenario.randomizers)
            {
                if (r is FirePlacementRandomizer) r.enabled =  fireMode;
                if (r is NuisanceRandomizer)      r.enabled = !fireMode;
            }

            Debug.Log($"[BatchCapture] Scenario configured. " +
                      $"iterationCount={iterationCount}. Entering play mode.");

            // Mark in-flight BEFORE isPlaying = true; the domain reload that
            // follows would wipe static state but EditorPrefs persists.
            CaptureExitWatcher.MarkInFlight();

            EditorApplication.isPlaying = true;
            // Execution continues asynchronously after the domain reload.
            // CaptureExitWatcher.OnPlayModeStateChanged handles exit.
        }
    }

    // ── standalone build+run (the only approach that gets rendered frames) ───

    public static class BuildAndCapture
    {
        const string ScenePath = "Assets/Scenes/IndustrialFire/IndustrialFire.unity";
        // Temporary build dir; excluded by .gitignore (unity/Build/)
        const string BuildDir  = "Build/Capture";
        const string ExeName   = "FireDTCapture.exe";

        public static void BuildAndRunFireCapture()     => BuildAndRun(200,  true);
        public static void BuildAndRunFireCaptureFull() => BuildAndRun(8000, true);
        public static void BuildAndRunNuisanceCapture() => BuildAndRun(1000, false);

        static void BuildAndRun(int iterationCount, bool fireMode)
        {
            // ── 1. Configure the scenario in the scene asset ──────────────────
            var scene = EditorSceneManager.OpenScene(ScenePath,
                                                     OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                Debug.LogError("[BuildAndCapture] Scene not found: " + ScenePath);
                EditorApplication.Exit(1); return;
            }

            var scenario = UnityEngine.Object.FindObjectOfType<FixedLengthScenario>();
            if (scenario == null)
            {
                Debug.LogError("[BuildAndCapture] No FixedLengthScenario in scene.");
                EditorApplication.Exit(1); return;
            }

            int validationErrors = CaptureSceneValidator.RunValidation(out var validationLog);
            foreach (var line in validationLog) Debug.Log(line);
            if (validationErrors > 0)
            {
                Debug.LogError($"[BuildAndCapture] Aborting: CaptureSceneValidator found " +
                    $"{validationErrors} error(s) — fix the scene before capturing " +
                    "(see fire-visibility-gate-failure.md).");
                EditorApplication.Exit(1); return;
            }

            scenario.constants.iterationCount = iterationCount;
            foreach (var r in scenario.randomizers)
            {
                if (r is FirePlacementRandomizer) r.enabled =  fireMode;
                if (r is NuisanceRandomizer)      r.enabled = !fireMode;
            }
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[BuildAndCapture] Scene patched: mode={(fireMode?"fire":"nuisance")} " +
                      $"iterations={iterationCount}");

            // ── 2. Build standalone player ────────────────────────────────────
            var buildPath = Path.Combine(
                Path.GetDirectoryName(Application.dataPath), BuildDir, ExeName);
            Directory.CreateDirectory(Path.GetDirectoryName(buildPath));

            var opts = new BuildPlayerOptions
            {
                scenes           = new[] { ScenePath },
                locationPathName = buildPath,
                target           = BuildTarget.StandaloneWindows64,
                options          = BuildOptions.Development,
            };
            var report = BuildPipeline.BuildPlayer(opts);
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
            {
                Debug.LogError("[BuildAndCapture] Build FAILED: " + report.summary.result);
                EditorApplication.Exit(1); return;
            }
            Debug.Log("[BuildAndCapture] Build succeeded: " + buildPath);

            // ── 3. Launch the player; it exits when the scenario completes ────
            var proc = new System.Diagnostics.Process();
            proc.StartInfo = new System.Diagnostics.ProcessStartInfo
            {
                FileName  = buildPath,
                // -batchmode: no window; -screen-width/height forces a non-zero
                // render target so PerceptionCamera can schedule frame captures.
                // Without explicit dimensions batchmode sets Screen size to 0×0
                // and PerceptionCamera skips every capture.
                Arguments = "-batchmode -screen-width 1280 -screen-height 720",
                UseShellExecute = false,
            };
            proc.Start();
            Debug.Log($"[BuildAndCapture] Player launched (PID {proc.Id}). " +
                      "Waiting for completion...");
            proc.WaitForExit();
            int code = proc.ExitCode;
            Debug.Log($"[BuildAndCapture] Player exited with code {code}.");
            EditorApplication.Exit(code);
        }
    }
}
