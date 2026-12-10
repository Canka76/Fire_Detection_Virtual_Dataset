// CaptureSceneValidator.cs — pre-flight check for the currently open scene,
// run by hand (Tools/Fire-DT/Validate Capture Scene) or headlessly via
// -executeMethod FireDT.CaptureSceneValidator.ValidateFromCommandLine before
// committing to an 8,000-frame BuildAndRunFireCaptureFull render.
//
// Catches exactly the renders that burn GPU time for nothing:
//   - a CctvMountTag whose frustum sees zero IgnitionPointTags
//   - an IgnitionPointTag that no mount can see
//   - a scene with too few mounts/ignition points to avoid near-duplicate
//     viewpoints (README §7.1 target: ~6 mounts / ~8 ignition points, enforced
//     here as a hard floor of 6 / 5)
//
// Advisory only: does not block Play or the build pipeline by itself. Its
// console/log output is what the user checks before running a full capture.
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace FireDT
{
    public static class CaptureSceneValidator
    {
        const int MinMounts = 6;
        const int MinIgnitionPoints = 5;
        const float IgnitionBoundsExtent = 0.4f; // matches IgnitionPointTag.GizmoRadius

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

            var seenByAnyMount = new HashSet<IgnitionPointTag>();

            foreach (var mount in mounts)
            {
                var planes = BuildFrustumPlanes(mount);
                int seenCount = 0;

                foreach (var ignition in ignitions)
                {
                    var bounds = new Bounds(ignition.transform.position,
                        Vector3.one * (IgnitionBoundsExtent * 2f));
                    if (!GeometryUtility.TestPlanesAABB(planes, bounds))
                        continue;

                    CctvMountTag.GetEffectivePose(out float occlusionHeight, out _);
                    Vector3 camPos = mount.transform.position + Vector3.up * occlusionHeight;
                    bool occluded = Physics.Linecast(camPos, ignition.transform.position);
                    if (occluded)
                        continue;

                    seenCount++;
                    seenByAnyMount.Add(ignition);
                }

                logLines.Add($"[CaptureSceneValidator] {mount.name}: sees {seenCount} ignition point(s)");
                if (seenCount == 0)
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

        static Plane[] BuildFrustumPlanes(CctvMountTag mount)
        {
            CctvMountTag.GetEffectivePose(out float height, out float tilt);
            Vector3 camPos = mount.transform.position + Vector3.up * height;
            Quaternion camRot = Quaternion.Euler(tilt, mount.transform.eulerAngles.y, 0f);

            // Build the frustum with a scratch Matrix4x4 the same way
            // Camera.CalculateFrustumPlanes would, without requiring a live
            // Camera component on the mount (mounts are plain transforms).
            // Unity's view space is left-handed (camera looks down -Z) while
            // Transform-derived matrices are right-handed (forward = +Z);
            // Camera.worldToCameraMatrix reconciles this with a Z-flip
            // (Scale(1,1,-1) * worldToLocalMatrix) — without it this frustum
            // points behind the mount instead of in front of it.
            Matrix4x4 zFlip = Matrix4x4.Scale(new Vector3(1f, 1f, -1f));
            Matrix4x4 view = zFlip * Matrix4x4.TRS(camPos, camRot, Vector3.one).inverse;
            Matrix4x4 proj = Matrix4x4.Perspective(
                CctvMountTag.VerticalFov, 1280f / 720f, 0.3f, mount.frustumFar);
            return GeometryUtility.CalculateFrustumPlanes(proj * view);
        }
    }
}
