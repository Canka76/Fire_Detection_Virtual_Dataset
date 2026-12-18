// CctvCameraRandomizer.cs
//
// Each iteration: pick a CctvMount that can actually see this iteration's
// ignition point (FirePlacementRandomizer chooses the ignition point first —
// it runs earlier in the Scenario's randomizer list, see BuildScene.cs),
// place the camera there, apply a small yaw jitter, and set a random tilt
// within the CCTV range. Also applies a distance-compensation factor to the
// fire/smoke scale so apparent screen-space size doesn't shrink with
// distance.
//
// Before this fix, mount and ignition point were sampled independently,
// which produced empty frames whenever the random pair happened to be
// mutually invisible — see fire-visibility-gate-failure.md.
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
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Perception.Randomization.Randomizers;
using UnityEngine.Perception.Randomization.Scenarios;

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

        [Header("Distance-aware fire/smoke scale compensation")]
        [Tooltip("Reference camera-to-fire distance (metres) that " +
            "FirePlacementRandomizer's scaleMin/scaleMax range was tuned for. " +
            "Fire/smoke scale is multiplied by (actual distance / this " +
            "reference) so apparent screen-space footprint stays roughly " +
            "constant across the full height/tilt/mount range instead of " +
            "shrinking with distance. Set to the mean camera-to-fire distance " +
            "measured for a mutually-visible mount/ignition pair in this scene.")]
        public float referenceDistance = 8f;

        // FOV is fixed at 54° vertical — matching industrial CCTV [TD Part J].
        // Do NOT expose this as a slider; a variable FOV would change the
        // effective resolution of small fire plumes across arms.
        const float VerticalFov = 54f;

        FirePlacementRandomizer _firePlacementRandomizer;
        bool _lookedUpFirePlacementRandomizer;
        Dictionary<IgnitionPointTag, List<CctvMountTag>> _ignitionToMounts;

        protected override void OnScenarioStart()
        {
            if (captureCamera != null)
                captureCamera.fieldOfView = VerticalFov;
        }

        protected override void OnIterationStart()
        {
            if (captureCamera == null) return;

            EnsureLookups();

            var mount = PickMount(out var ignition);
            if (mount == null) return;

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

            // Distance-aware scale compensation: the ignition point's position
            // (and ours, just computed above) are both known now, so the
            // camera-to-fire distance can be fed back to FirePlacementRandomizer.
            if (ignition != null)
            {
                float distance = Vector3.Distance(
                    captureCamera.transform.position, ignition.transform.position);
                _firePlacementRandomizer.ApplyDistanceCompensation(distance / referenceDistance);
            }
        }

        void EnsureLookups()
        {
            if (!_lookedUpFirePlacementRandomizer)
            {
                var scenario = UnityEngine.Object.FindFirstObjectByType<FixedLengthScenario>();
                _firePlacementRandomizer = scenario?.randomizers
                    .OfType<FirePlacementRandomizer>().FirstOrDefault();
                _lookedUpFirePlacementRandomizer = true;
            }

            if (_ignitionToMounts == null)
            {
                var mounts = new List<CctvMountTag>(tagManager.Query<CctvMountTag>());
                var ignitions = new List<IgnitionPointTag>(tagManager.Query<IgnitionPointTag>());
                _ignitionToMounts = VisibilityGraph.Invert(
                    VisibilityGraph.BuildMountToIgnitions(mounts, ignitions));
            }
        }

        /// Picks this iteration's camera mount. When FirePlacementRandomizer
        /// is active (fire mode — it ran earlier this iteration and already
        /// chose an ignition point), restrict the pick to mounts that
        /// actually see that point. In nuisance mode (FirePlacementRandomizer
        /// disabled, no fire ever present) fall back to a uniformly random
        /// mount, as before.
        CctvMountTag PickMount(out IgnitionPointTag ignition)
        {
            ignition = null;

            var mounts = new List<CctvMountTag>(tagManager.Query<CctvMountTag>());
            if (mounts.Count == 0)
            {
                Debug.LogError("CctvCameraRandomizer: no CctvMountTag found in scene.");
                return null;
            }

            bool fireModeActive = _firePlacementRandomizer != null && _firePlacementRandomizer.enabled;
            if (!fireModeActive)
                return mounts[UnityEngine.Random.Range(0, mounts.Count)];

            ignition = _firePlacementRandomizer.CurrentIgnitionPoint;
            if (ignition != null &&
                _ignitionToMounts.TryGetValue(ignition, out var visibleMounts) &&
                visibleMounts.Count > 0)
            {
                return visibleMounts[UnityEngine.Random.Range(0, visibleMounts.Count)];
            }

            // Should not happen if CaptureSceneValidator passed (every
            // ignition point must be seen by >=1 mount) — fall back and warn
            // loudly rather than silently reproducing the empty-frame bug.
            Debug.LogWarning($"CctvCameraRandomizer: no mount sees " +
                $"{(ignition != null ? ignition.name : "<null ignition point>")}; " +
                "falling back to a uniformly random mount for this iteration " +
                "(this frame will likely come out empty). Re-run " +
                "CaptureSceneValidator — it should have caught this at authoring time.");
            return mounts[UnityEngine.Random.Range(0, mounts.Count)];
        }
    }
}
