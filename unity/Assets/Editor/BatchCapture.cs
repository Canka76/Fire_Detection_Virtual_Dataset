// BatchCapture.cs
// BatchCapture.cs: no URP coupling found — this file controls play-mode and
// scenario lifecycle only, independent of render pipeline.
//
//
// Batch-mode entry point for headless pilot and full captures.
//
// Fire-mode (200-frame pilot):
//   Unity.exe -batchmode
//             -logFile H:\...\unity_pilot.log
//             -projectPath H:\GitRepos\fire-dt-research\unity
//             -executeMethod FireDT.BatchCapture.RunFireCapture
//
// Full 8,000-frame fire run:
//   -executeMethod FireDT.BatchCapture.RunFireCaptureFull
//
// Nuisance run (1,000 frames):
//   -executeMethod FireDT.BatchCapture.RunNuisanceCapture
//
// IMPORTANT: do NOT pass -nographics for capture runs — that flag prevents
// the renderer from producing pixels.  -nographics is only safe for compile-only
// checks.  Also do NOT pass -quit — Unity must stay alive until the scenario
// finishes; this script calls EditorApplication.Exit(0) on completion.
//
// How it survives the domain reload:
//   Setting EditorApplication.isPlaying = true triggers a domain reload before
//   play mode actually starts.  [InitializeOnLoad] on CaptureExitWatcher
//   re-registers the playModeStateChanged callback after every reload, so the
//   exit hook is in place when play mode eventually ends.

using System;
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
        const string ScenePath = "Assets/Scenes/IndustrialFire.unity";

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
}
