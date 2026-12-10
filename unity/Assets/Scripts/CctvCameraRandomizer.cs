// CctvCameraRandomizer.cs
//
// Each iteration: pick a random CctvMount, place the camera there,
// apply a small yaw jitter, and set a random tilt within the CCTV range.
//
// Fixed-mount CCTV parameters from [TD Part J]:
//   Height:  4–5 m above floor
//   Tilt:    15–30° downward (pitch = positive in Unity; +X rotates forward/down)
//   Yaw:     ±10° jitter from the mount's facing direction
//   FOV:     54° vertical (matches 4 mm lens on 1/2.8" sensor at 16:9)
//
// The camera itself must carry a PerceptionCamera component with:
//   - BoundingBox2DLabeler  (outputs SOLO BoundingBox2DAnnotation)
//   - InstanceSegmentationLabeler
// Both configured with the same LabelingConfiguration asset.
using System;
using UnityEngine;
using UnityEngine.Perception.Randomization.Randomizers;

namespace FireDT
{
    [Serializable]
    [AddRandomizerMenu("FireDT/CCTV Camera Randomizer")]
    public class CctvCameraRandomizer : Randomizer
    {
        [Tooltip("The Camera + PerceptionCamera GameObject to reposition.")]
        public Camera captureCamera;

        [Header("Height above mount origin (metres)")]
        // Range widened beyond the [TD Part J] 4-5m default span: the scene's
        // actual working randomizer instance uses heightMin=8/heightMax=12 —
        // Unity's RangeDrawer silently clamps out-of-range serialized values
        // back to the attribute's bounds the first time the Inspector draws
        // them, which would have corrupted that instance. Defaults below are
        // unchanged (still the TD Part J spec for a brand-new randomizer).
        [Range(4f, 12f)] public float heightMin = 4.0f;
        [Range(4f, 12f)] public float heightMax = 5.0f;

        [Header("Downward tilt range (degrees below horizontal)")]
        // Same reasoning: actual instance uses tiltMin=20/tiltMax=40.
        [Range(15f, 40f)] public float tiltMin = 15f;
        [Range(20f, 40f)] public float tiltMax = 30f;

        [Header("Yaw jitter (degrees either side of mount facing)")]
        [Range(0f, 10f)] public float yawJitter = 10f;

        // FOV is fixed at 54° vertical — matching industrial CCTV [TD Part J].
        // Do NOT expose this as a slider; a variable FOV would change the
        // effective resolution of small fire plumes across arms.
        const float VerticalFov = 54f;

        protected override void OnScenarioStart()
        {
            if (captureCamera != null)
                captureCamera.fieldOfView = VerticalFov;
        }

        protected override void OnIterationStart()
        {
            if (captureCamera == null) return;

            // Choose a random CCTV mount.
            var mounts = tagManager.Query<CctvMountTag>();
            var list = new System.Collections.Generic.List<CctvMountTag>(mounts);
            if (list.Count == 0)
            {
                Debug.LogError("CctvCameraRandomizer: no CctvMountTag found in scene.");
                return;
            }
            var mount = list[UnityEngine.Random.Range(0, list.Count)];

            // Height: place camera above the mount's local origin.
            float height = UnityEngine.Random.Range(heightMin, heightMax);
            captureCamera.transform.position = mount.transform.position + Vector3.up * height;

            // Yaw: mount facing + random jitter.
            float mountYaw = mount.transform.eulerAngles.y;
            float yaw = mountYaw + UnityEngine.Random.Range(-yawJitter, yawJitter);

            // Tilt: pitch downward (positive X rotation looks down in Unity;
            // e.g. a first-person pitch clamp of [-90,90] has +90 = straight down).
            float pitch = UnityEngine.Random.Range(tiltMin, tiltMax);

            captureCamera.transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
        }
    }
}
