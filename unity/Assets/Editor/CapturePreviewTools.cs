// CapturePreviewTools.cs — in-editor preview of CCTV framing and fire/smoke
// particles, without a Play-mode run or a full headless capture.
//
// 1. "View Through Selected CCTV Mount" (Scene view, APPROXIMATE): snaps the
//    Scene view camera to the computed pose/FOV. Fast for a quick look, but
//    the Scene view's window aspect is whatever shape your editor panel is,
//    NOT the fixed 1280x720 (16:9) captures actually render at — edges you
//    see here will not match the real training image. Use it for "is this
//    even pointed the right way", not for judging framing/crops.
// 2. "Drive Capture Camera to Selected CCTV Mount" (Game view, ACCURATE):
//    moves the real captureCamera (read off CctvCameraRandomizer in the
//    Scenario, so it's always the actual camera) to the computed pose/FOV.
//    Set the Game view to a fixed 1280x720 resolution (the Game tab's
//    resolution dropdown -> "+" -> 1280x720) and look at THAT — it's the
//    only view that matches what Perception actually labels. The move is
//    Undo-recorded (Ctrl+Z reverts it) and harmless to real captures either
//    way, since CctvCameraRandomizer recomputes this pose every iteration.
// 3. "Spawn Fire+Smoke At Selected Ignition Point": instantiates temporary
//    copies of FirePlacementRandomizer's actual firePrefab/smokePrefab
//    (read straight off the FixedLengthScenario in the open scene, so it's
//    always the real prefabs, not a guess) at the selected IgnitionPointTag,
//    plays them, and selects the fire object so Unity's built-in particle
//    preview scrubber shows in the Scene view. Scaled randomly within
//    PreviewScaleMin/PreviewScaleMax below (default 2-4x) — a separate,
//    larger range than production's FirePlacementRandomizer.scaleMin/Max
//    (0.4-1x), since that real range is too small to see at a glance in the
//    Scene view. Tweak the two public statics if 2-4x stops being right.
// 4. "Clear Fire+Smoke Preview": destroys every temp preview object this
//    tool created. Nothing it does is saved to the scene file.
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Perception.Randomization.Scenarios;

namespace FireDT
{
    public static class CapturePreviewTools
    {
        const string PreviewNamePrefix = "__CapturePreview_";

        // Preview-only scale range (uniform on all 3 axes) for "Spawn
        // Fire+Smoke At Selected Ignition Point" below. Deliberately NOT the
        // same as FirePlacementRandomizer.scaleMin/scaleMax (0.4-1), which is
        // the real production range used for actual captures/training data —
        // that range makes small, hard-to-see fires in a quick Scene-view
        // preview. These two public statics are free to tweak from the
        // console/another editor script whenever the preview needs to look
        // different; they never affect real captures.
        public static float PreviewScaleMin = 2f;
        public static float PreviewScaleMax = 4f;

        [MenuItem("Tools/Fire-DT/Preview/View Through Selected CCTV Mount (Scene view, approximate)")]
        public static void ViewThroughSelectedMount()
        {
            var mount = Selection.activeGameObject?.GetComponent<CctvMountTag>();
            if (mount == null)
            {
                Debug.LogWarning("[CapturePreviewTools] Select a GameObject with a CctvMountTag first.");
                return;
            }

            var sceneView = SceneView.lastActiveSceneView;
            if (sceneView == null)
            {
                Debug.LogWarning("[CapturePreviewTools] No open Scene view to move.");
                return;
            }

            CctvMountTag.GetEffectivePose(out float height, out float tilt);
            Vector3 camPos = mount.transform.position + Vector3.up * height;
            Quaternion camRot = Quaternion.Euler(tilt, mount.transform.eulerAngles.y, 0f);

            // SceneView.LookAt takes a look-at point + rotation + distance;
            // a near-zero distance puts the Scene view's eye effectively at
            // camPos while keeping the exact rotation.
            const float eyeDistance = 0.05f;
            sceneView.orthographic = false;
            sceneView.LookAt(camPos + camRot * Vector3.forward * eyeDistance, camRot, eyeDistance);

            var settings = sceneView.cameraSettings;
            settings.fieldOfView = CctvMountTag.VerticalFov;
            sceneView.cameraSettings = settings;

            sceneView.Repaint();
            Debug.Log($"[CapturePreviewTools] Scene view now framed as {mount.name}'s CCTV " +
                $"(height={height:F1}m, tilt={tilt:F1}°, FOV={CctvMountTag.VerticalFov}°).");
        }

        [MenuItem("Tools/Fire-DT/Preview/Drive Capture Camera to Selected CCTV Mount (Game view, accurate)")]
        public static void DriveCaptureCameraToSelectedMount()
        {
            var mount = Selection.activeGameObject?.GetComponent<CctvMountTag>();
            if (mount == null)
            {
                Debug.LogWarning("[CapturePreviewTools] Select a GameObject with a CctvMountTag first.");
                return;
            }

            var scenario = Object.FindFirstObjectByType<FixedLengthScenario>();
            var cctvRandomizer = scenario?.randomizers.OfType<CctvCameraRandomizer>().FirstOrDefault();
            var captureCamera = cctvRandomizer?.captureCamera;
            if (captureCamera == null)
            {
                Debug.LogError("[CapturePreviewTools] No CctvCameraRandomizer.captureCamera found in the " +
                    "open scene's Scenario — nothing to drive.");
                return;
            }

            CctvMountTag.GetEffectivePose(out float height, out float tilt);
            Vector3 camPos = mount.transform.position + Vector3.up * height;
            Quaternion camRot = Quaternion.Euler(tilt, mount.transform.eulerAngles.y, 0f);

            Undo.RecordObject(captureCamera.transform, "Preview Capture Camera Pose");
            Undo.RecordObject(captureCamera, "Preview Capture Camera FOV");
            captureCamera.transform.position = camPos;
            captureCamera.transform.rotation = camRot;
            captureCamera.fieldOfView = CctvMountTag.VerticalFov;

            Selection.activeGameObject = captureCamera.gameObject;
            Debug.Log($"[CapturePreviewTools] {captureCamera.name} moved to {mount.name}'s CCTV pose " +
                $"(height={height:F1}m, tilt={tilt:F1}°, FOV={CctvMountTag.VerticalFov}°). " +
                "Open the Game view, set its resolution dropdown to a fixed 1280x720, and look at THAT — " +
                "it's the only view matching what Perception actually labels. Ctrl+Z reverts the move.");
        }

        [MenuItem("Tools/Fire-DT/Preview/Spawn Fire+Smoke At Selected Ignition Point")]
        public static void SpawnFireAtSelectedIgnitionPoint()
        {
            var ignition = Selection.activeGameObject?.GetComponent<IgnitionPointTag>();
            if (ignition == null)
            {
                Debug.LogWarning("[CapturePreviewTools] Select a GameObject with an IgnitionPointTag first.");
                return;
            }

            var scenario = Object.FindFirstObjectByType<FixedLengthScenario>();
            if (scenario == null)
            {
                Debug.LogError("[CapturePreviewTools] No FixedLengthScenario found in the open scene.");
                return;
            }

            var fireRandomizer = scenario.randomizers.OfType<FirePlacementRandomizer>().FirstOrDefault();
            if (fireRandomizer == null || fireRandomizer.firePrefab == null || fireRandomizer.smokePrefab == null)
            {
                Debug.LogError("[CapturePreviewTools] FirePlacementRandomizer (or its fire/smoke prefab) " +
                    "is missing from the Scenario — nothing to preview.");
                return;
            }

            ClearFireSmokePreview(); // one preview at a time, avoid stacking

            var fire = (GameObject)PrefabUtility.InstantiatePrefab(fireRandomizer.firePrefab);
            fire.name = PreviewNamePrefix + "Fire";
            fire.transform.position = ignition.transform.position;
            fire.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            fire.transform.localScale = Vector3.one * Random.Range(PreviewScaleMin, PreviewScaleMax);

            var smoke = (GameObject)PrefabUtility.InstantiatePrefab(fireRandomizer.smokePrefab);
            smoke.name = PreviewNamePrefix + "Smoke";
            smoke.transform.position = ignition.transform.position + Vector3.up * 0.5f;
            smoke.transform.rotation = fire.transform.rotation;
            smoke.transform.localScale = fire.transform.localScale;

            foreach (var ps in fire.GetComponentsInChildren<ParticleSystem>())
                ps.Play();
            foreach (var ps in smoke.GetComponentsInChildren<ParticleSystem>())
                ps.Play();

            Selection.activeGameObject = fire;
            SceneView.lastActiveSceneView?.FrameSelected();

            Debug.Log($"[CapturePreviewTools] Spawned preview fire+smoke at {ignition.name}. " +
                "Scrub/play them in the Scene view like any edit-mode particle system. " +
                "Run 'Clear Fire+Smoke Preview' when done — these are not saved with the scene.");
        }

        [MenuItem("Tools/Fire-DT/Preview/Clear Fire+Smoke Preview")]
        public static void ClearFireSmokePreview()
        {
            var all = Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None);
            int removed = 0;
            foreach (var go in all)
            {
                if (go != null && go.name.StartsWith(PreviewNamePrefix))
                {
                    Object.DestroyImmediate(go);
                    removed++;
                }
            }
            if (removed > 0)
                Debug.Log($"[CapturePreviewTools] Removed {removed} preview object(s).");
        }
    }
}
