// VisibilityGraph.cs — single source of truth for "can this CCTV mount see
// this ignition point" (frustum test + line-of-sight occlusion check).
//
// Used by:
//   - CaptureSceneValidator (Editor): authoring-time check that every mount
//     sees >=1 ignition point and vice versa.
//   - CctvCameraRandomizer (runtime): constrains per-iteration mount
//     selection to mounts that actually see the ignition point
//     FirePlacementRandomizer chose that same iteration.
//
// Before this fix the two randomizers sampled independently, so a
// mount/ignition pair could be (and ~15% of the time was) mutually
// invisible, producing an empty-label frame. See
// fire-visibility-gate-failure.md for the root-cause writeup.
//
// IMPORTANT: "visible" means visible across the *entire* randomized pose
// envelope (height/tilt/yaw range CctvCameraRandomizer actually samples
// from), not just at one representative/average pose. Testing only the
// midpoint pose let a mount with an inflated frustumFar (bumped up because
// it's genuinely far from its target) pass the "sees this point" check at
// that one pose while most of its actual randomized per-iteration draws
// pointed the camera somewhere else entirely — a second, subtler cause of
// the same empty-frame symptom, found after the first (mount/ignition
// decoupling) fix only got the non-empty ratio from 85.1% to 91.5%. See the
// "still 8.5% empty" follow-up in fire-visibility-gate-failure.md.
//
// Deliberately has NO UnityEditor dependency so it can run in a built
// standalone player (BuildAndCapture), not just inside the Editor.
using System.Collections.Generic;
using UnityEngine;

namespace FireDT
{
    public static class VisibilityGraph
    {
        // Half-extent of the AABB used to represent an ignition point for the
        // frustum test. Matches IgnitionPointTag's gizmo radius — kept here as
        // the single source of truth; the gizmo references this constant.
        public const float IgnitionBoundsExtent = 0.4f;

        /// Builds the view-frustum planes for the given explicit camera pose
        /// at this mount (without requiring a live Camera component on the
        /// mount).
        public static Plane[] BuildFrustumPlanes(CctvMountTag mount, float height, float tilt, float yaw)
        {
            Vector3 camPos = mount.transform.position + Vector3.up * height;
            Quaternion camRot = Quaternion.Euler(tilt, yaw, 0f);

            // Unity's view space is left-handed (camera looks down -Z) while
            // Transform-derived matrices are right-handed (forward = +Z);
            // Camera.worldToCameraMatrix reconciles this with a Z-flip
            // (Scale(1,1,-1) * worldToLocalMatrix) — without it this frustum
            // points behind the mount instead of in front of it.
            Matrix4x4 zFlip = Matrix4x4.Scale(new Vector3(1f, 1f, -1f));
            Matrix4x4 view = zFlip * Matrix4x4.TRS(camPos, camRot, Vector3.one).inverse;
            Matrix4x4 proj = Matrix4x4.Perspective(
                CctvMountTag.VerticalFov, CctvMountTag.AspectRatio,
                CctvMountTag.FrustumNear, mount.frustumFar);
            return GeometryUtility.CalculateFrustumPlanes(proj * view);
        }

        /// True only if `mount` sees `ignition` (frustum contains it, nothing
        /// occludes the line of sight) at EVERY corner of the
        /// height/tilt/yaw-jitter box CctvCameraRandomizer actually samples
        /// from each iteration — not just at the box's midpoint. A pair that
        /// only passes at the midpoint is not safe to hand to the runtime
        /// randomizer: most of its actual random draws would miss.
        public static bool IsVisible(CctvMountTag mount, IgnitionPointTag ignition)
        {
            CctvMountTag.GetEffectivePoseRange(
                out float heightMin, out float heightMax,
                out float tiltMin, out float tiltMax, out float yawJitter);
            float baseYaw = mount.transform.eulerAngles.y;
            var bounds = new Bounds(ignition.transform.position,
                Vector3.one * (IgnitionBoundsExtent * 2f));

            foreach (var height in new[] { heightMin, heightMax })
            {
                Vector3 camPos = mount.transform.position + Vector3.up * height;
                if (Physics.Linecast(camPos, ignition.transform.position))
                    return false; // occluded at this height, regardless of tilt/yaw

                foreach (var tilt in new[] { tiltMin, tiltMax })
                foreach (var yawOffset in new[] { -yawJitter, yawJitter })
                {
                    var planes = BuildFrustumPlanes(mount, height, tilt, baseYaw + yawOffset);
                    if (!GeometryUtility.TestPlanesAABB(planes, bounds))
                        return false; // out of frame at this pose corner
                }
            }
            return true;
        }

        /// mount -> list of ignition points that mount reliably sees across
        /// its full randomized pose envelope. Scene geometry is static during
        /// a run, so this only needs to be computed once per scenario, not
        /// once per iteration.
        public static Dictionary<CctvMountTag, List<IgnitionPointTag>> BuildMountToIgnitions(
            IReadOnlyList<CctvMountTag> mounts, IReadOnlyList<IgnitionPointTag> ignitions)
        {
            var map = new Dictionary<CctvMountTag, List<IgnitionPointTag>>();
            foreach (var mount in mounts)
            {
                var visible = new List<IgnitionPointTag>();
                foreach (var ignition in ignitions)
                    if (IsVisible(mount, ignition))
                        visible.Add(ignition);
                map[mount] = visible;
            }
            return map;
        }

        /// Inverts a mount->ignitions map into ignition->mounts, without
        /// re-running any frustum/occlusion tests.
        public static Dictionary<IgnitionPointTag, List<CctvMountTag>> Invert(
            IReadOnlyDictionary<CctvMountTag, List<IgnitionPointTag>> mountToIgnitions)
        {
            var map = new Dictionary<IgnitionPointTag, List<CctvMountTag>>();
            foreach (var kvp in mountToIgnitions)
            {
                foreach (var ignition in kvp.Value)
                {
                    if (!map.TryGetValue(ignition, out var mounts))
                        map[ignition] = mounts = new List<CctvMountTag>();
                    mounts.Add(kvp.Key);
                }
            }
            return map;
        }
    }
}
