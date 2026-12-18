// CaptureSceneValidator.cs — pre-flight check for the currently open scene,
// run by hand (Tools/Fire-DT/Validate Capture Scene), headlessly via
// -executeMethod FireDT.CaptureSceneValidator.ValidateFromCommandLine before
// committing to an 8,000-frame BuildAndRunFireCaptureFull render, and
// automatically by BatchCapture before every capture run (fire or nuisance),
// which now aborts if this reports any error.
//
// Catches exactly the renders that burn GPU time for nothing:
//   - a CctvMountTag whose frustum sees zero IgnitionPointTags
//   - an IgnitionPointTag that no mount can see
//   - a scene with too few mounts/ignition points to avoid near-duplicate
//     viewpoints (README §7.1 target: ~6 mounts / ~8 ignition points, enforced
//     here as a hard floor of 6 / 5)
//
// The frustum/occlusion test itself lives in VisibilityGraph (Assets/Scripts,
// no UnityEditor dependency) so this validator and CctvCameraRandomizer's
// runtime mount selection can never silently disagree about what "visible"
// means. That disagreement is exactly what caused the bug described in
// fire-visibility-gate-failure.md: a scene could pass this validator (every
// mount sees >=1 point, every point seen by >=1 mount) while a
// uniformly-random (mount, point) pair sampled at runtime still had a
// meaningful chance of being mutually invisible, because this check never
// constrained per-iteration sampling — it only warned at authoring time. It
// now does constrain sampling, via VisibilityGraph.
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace FireDT
{
    public static class CaptureSceneValidator
    {
        const int MinMounts = 6;
        const int MinIgnitionPoints = 5;

        [MenuItem("Tools/Fire-DT/Validate Capture Scene")]
        public static void Validate()
        {
            int errors = RunValidation(out var lines);
            foreach (var line in lines) Debug.Log(line);
            if (errors == 0)
                Debug.Log("[CaptureSceneValidator] VALIDATOR: 0 errors");
            else
                Debug.LogError($"[CaptureSceneValidator] VALIDATOR: {errors} errors");
        }

        /// Headless entry point: -executeMethod FireDT.CaptureSceneValidator.ValidateFromCommandLine
        /// Exits the batch process with a nonzero code if any error is found.
        public static void ValidateFromCommandLine()
        {
            int errors = RunValidation(out var lines);
            foreach (var line in lines) Debug.Log(line);
            Debug.Log($"[CaptureSceneValidator] VALIDATOR: {errors} errors");
            EditorApplication.Exit(errors == 0 ? 0 : 1);
        }

        /// Core check, exposed so an editor test can call it against a
        /// throwaway scene without going through the menu/CLI entry points.
        public static int RunValidation(out List<string> logLines)
        {
            logLines = new List<string>();
            int errors = 0;

            var mounts = Object.FindObjectsByType<CctvMountTag>(FindObjectsSortMode.None);
            var ignitions = Object.FindObjectsByType<IgnitionPointTag>(FindObjectsSortMode.None);

            if (mounts.Length == 0)
            {
                logLines.Add("[CaptureSceneValidator] ERROR: no CctvMountTag found in scene.");
                errors++;
            }
            if (ignitions.Length == 0)
            {
                logLines.Add("[CaptureSceneValidator] ERROR: no IgnitionPointTag found in scene.");
                errors++;
            }
            if (mounts.Length < MinMounts)
            {
                logLines.Add($"[CaptureSceneValidator] ERROR: only {mounts.Length} CctvMountTag(s), " +
                              $"need at least {MinMounts} (README §7.1 floor).");
                errors++;
            }
            if (ignitions.Length < MinIgnitionPoints)
            {
                logLines.Add($"[CaptureSceneValidator] ERROR: only {ignitions.Length} IgnitionPointTag(s), " +
                              $"need at least {MinIgnitionPoints} (README §7.1 floor).");
                errors++;
            }

            if (mounts.Length == 0 || ignitions.Length == 0)
                return errors;

            var mountToIgnitions = VisibilityGraph.BuildMountToIgnitions(mounts, ignitions);
            var seenByAnyMount = new HashSet<IgnitionPointTag>();

            foreach (var mount in mounts)
            {
                var visible = mountToIgnitions[mount];
                foreach (var ignition in visible)
                    seenByAnyMount.Add(ignition);

                logLines.Add($"[CaptureSceneValidator] {mount.name}: sees {visible.Count} ignition point(s)");
                if (visible.Count == 0)
                {
                    logLines.Add($"[CaptureSceneValidator] ERROR: {mount.name} sees 0 ignition points.");
                    errors++;
                }
            }

            foreach (var ignition in ignitions)
            {
                if (!seenByAnyMount.Contains(ignition))
                {
                    logLines.Add($"[CaptureSceneValidator] ERROR: {ignition.name} is seen by 0 mounts.");
                    errors++;
                }
            }

            return errors;
        }
    }
}
