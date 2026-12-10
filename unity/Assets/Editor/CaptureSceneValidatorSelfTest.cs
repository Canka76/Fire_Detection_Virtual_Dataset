// CaptureSceneValidatorSelfTest.cs — proves CaptureSceneValidator.cs compiles
// and behaves correctly without needing the Editor closed or a second Unity
// instance. Runs entirely inside your currently open scene: creates 6
// CctvMountTag + 6 IgnitionPointTag temp GameObjects, validates (expect 0
// errors), rotates one mount 180°, validates again (expect that mount named
// as seeing 0), then destroys every temp object it created — nothing is
// saved to disk and your scene's real content is untouched either way.
//
// CAVEAT: Phase 1 uses Physics.Linecast for occlusion, same as the real
// validator. If your currently open scene already has collidable geometry
// sitting directly between a temp mount and its temp target, Phase 1 could
// fail for a scene-content reason unrelated to the validator itself — if
// that happens, note what's in the way rather than treating it as a bug.
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace FireDT
{
    public static class CaptureSceneValidatorSelfTest
    {
        [MenuItem("Tools/Fire-DT/Self-Test Capture Validator")]
        public static void RunSelfTest()
        {
            var temp = new List<GameObject>();
            bool phase1Pass = false;
            bool phase2Pass = false;
            List<string> phase1Log = new List<string>();
            List<string> phase2Log = new List<string>();
            int phase1Errors = -1;
            int phase2Errors = -1;

            try
            {
                var mounts = new List<GameObject>();
                for (int i = 0; i < 6; i++)
                {
                    float yaw = i * 60f;
                    var go = new GameObject($"SelfTest_Mount_{i}");
                    go.transform.position = new Vector3(i * 15f, 0f, 0f); // widely spaced: no cross-visibility
                    go.transform.eulerAngles = new Vector3(0f, yaw, 0f);
                    go.AddComponent<CctvMountTag>();
                    mounts.Add(go);
                    temp.Add(go);
                }

                // One dedicated ignition point dead-center in each mount's
                // frustum, computed with the same height/tilt math the
                // validator and gizmo use — guarantees it starts inside the
                // frustum without hand-tuned coordinates.
                for (int i = 0; i < mounts.Count; i++)
                {
                    var mountT = mounts[i].transform;
                    CctvMountTag.GetEffectivePose(out float height, out float tilt);
                    Vector3 camPos = mountT.position + Vector3.up * height;
                    Quaternion camRot = Quaternion.Euler(tilt, mountT.eulerAngles.y, 0f);
                    Vector3 target = camPos + camRot * Vector3.forward * 5f;

                    var go = new GameObject($"SelfTest_Ignition_{i}");
                    go.transform.position = target;
                    go.AddComponent<IgnitionPointTag>();
                    temp.Add(go);
                }

                // ── Phase 1: well-aimed scene, expect 0 errors AMONG OUR OWN
                // temp objects. RunValidation scans the whole open scene, so
                // its raw error count/log also reflects whatever real
                // CctvMountTag/IgnitionPointTag content already exists there
                // (e.g. a mount genuinely misaimed in your authored level) —
                // that's surfaced in the full log below for visibility, but
                // PASS/FAIL here is judged only on lines mentioning our own
                // "SelfTest_" objects, so pre-existing scene issues can't
                // cause a false self-test failure (or mask a real one).
                phase1Errors = CaptureSceneValidator.RunValidation(out phase1Log);
                bool anySelfTestErrorPhase1 = phase1Log.Any(l =>
                    l.Contains("ERROR") && l.Contains("SelfTest_"));
                phase1Pass = !anySelfTestErrorPhase1;

                // ── Phase 2: rotate mount 0 away from its target ───────────
                mounts[0].transform.Rotate(0f, 180f, 0f, Space.World);
                phase2Errors = CaptureSceneValidator.RunValidation(out phase2Log);
                bool mountFlagged = phase2Log.Any(l =>
                    l.Contains("SelfTest_Mount_0") && l.Contains("sees 0 ignition point"));
                phase2Pass = mountFlagged;
            }
            finally
            {
                foreach (var go in temp)
                    if (go != null) Object.DestroyImmediate(go);
            }

            Debug.Log($"[SelfTest] Phase 1 (our 6 temp mounts/6 temp ignition points, well-aimed): " +
                $"{phase1Errors} total error(s) in the whole open scene, 0 of ours = {phase1Pass} " +
                $"— {(phase1Pass ? "PASS" : "FAIL")}\n" +
                "(errors below NOT mentioning 'SelfTest_' are pre-existing issues in your real scene, " +
                "not a self-test failure — see them called out separately if any)\n" +
                string.Join("\n", phase1Log));

            Debug.Log($"[SelfTest] Phase 2 (mount 0 rotated 180°): " +
                $"SelfTest_Mount_0 flagged as seeing 0 ignition points = " +
                $"{phase2Log.Any(l => l.Contains("SelfTest_Mount_0") && l.Contains("sees 0 ignition point"))} " +
                $"— {(phase2Pass ? "PASS" : "FAIL")}\n" +
                string.Join("\n", phase2Log));

            var realSceneErrors = phase1Log
                .Where(l => l.Contains("ERROR") && !l.Contains("SelfTest_"))
                .ToList();
            if (realSceneErrors.Count > 0)
                Debug.LogWarning("[SelfTest] " + realSceneErrors.Count +
                    " pre-existing error(s) found in your real scene content (unrelated to this " +
                    "self-test's own pass/fail) — worth fixing before capture:\n" +
                    string.Join("\n", realSceneErrors));

            if (phase1Pass && phase2Pass)
                Debug.Log("[SelfTest] OVERALL: PASS");
            else
                Debug.LogError("[SelfTest] OVERALL: FAIL — see phase logs above.");
        }
    }
}
