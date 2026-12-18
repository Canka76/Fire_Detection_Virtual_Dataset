// CctvMountTag.cs — attach to every CctvMount transform in the scene.
// CctvCameraRandomizer queries these to pick the camera's mounting position
// each frame.  No logic here.
using System.Linq;
using UnityEngine;
using UnityEngine.Perception.Randomization.Randomizers;
using UnityEngine.Perception.Randomization.Scenarios;

namespace FireDT
{
    [AddComponentMenu("FireDT/CCTV Mount Tag")]
    public class CctvMountTag : RandomizerTag
    {
        [Tooltip("How far this mount's preview/validation frustum reaches — like a " +
            "Light's Range. Does NOT affect the real render camera's far clip during " +
            "capture (that comes from the camera's own Far Clipping Plane); this is " +
            "purely for the Scene-view gizmo and CaptureSceneValidator's visibility " +
            "check. Raise it per-mount if the validator reports 'sees 0 ignition " +
            "points' for a mount that's correctly aimed but simply far from its target. " +
            "Kept outside the UNITY_EDITOR guard below (unlike the gizmo/validator " +
            "helpers) since it's a real serialized field — guarding it would make the " +
            "editor and player's serialized layout for this component diverge.")]
        public float frustumFar = 20f;

        // Fallback only — used when no CctvCameraRandomizer exists yet in the
        // scene (e.g. placing mounts before the Scenario is wired up). Once a
        // live instance exists, GetEffectivePose()/GetEffectivePoseRange()
        // read its actual height/tilt/yawJitter instead, so these never need
        // to be kept in sync with whatever the instance is actually using.
        public const float HeightMin = 4.0f;
        public const float HeightMax = 5.0f;
        public const float TiltMin = 15f;
        public const float TiltMax = 30f;
        // FOV is a compile-time const on CctvCameraRandomizer too (never a
        // serialized/overridable field there), so no live-instance lookup
        // is needed for it.
        public const float VerticalFov = 54f;
        public const float AspectRatio = 1280f / 720f;
        public const float FrustumNear = 0.3f;

        // These four are consts, not serialized fields, so — unlike
        // frustumFar above — keeping them outside the UNITY_EDITOR guard
        // below does not create any editor/player serialized-layout
        // divergence. They (and GetEffectivePose/GetEffectivePoseRange) must
        // be reachable at runtime: VisibilityGraph calls them from
        // CctvCameraRandomizer in a built standalone player
        // (BuildAndCapture), not just from the Editor gizmo/validator.

        /// Effective height/tilt midpoint: reads the live CctvCameraRandomizer
        /// in the scene's FixedLengthScenario if one exists, else falls back
        /// to the class constants above. Used by the Scene-view gizmo only —
        /// VisibilityGraph uses GetEffectivePoseRange instead (see below).
        public static void GetEffectivePose(out float height, out float tilt)
        {
            var scenario = Object.FindFirstObjectByType<FixedLengthScenario>();
            var cctv = scenario?.randomizers.OfType<CctvCameraRandomizer>().FirstOrDefault();
            if (cctv != null)
            {
                height = (cctv.heightMin + cctv.heightMax) * 0.5f;
                tilt = (cctv.tiltMin + cctv.tiltMax) * 0.5f;
            }
            else
            {
                height = (HeightMin + HeightMax) * 0.5f;
                tilt = (TiltMin + TiltMax) * 0.5f;
            }
        }

        /// Full height/tilt/yaw-jitter range the live CctvCameraRandomizer
        /// actually samples from each iteration (falls back to the class
        /// constants + a 10 deg default jitter if no live instance exists
        /// yet). VisibilityGraph uses this — not the single midpoint pose
        /// from GetEffectivePose — to test whether a mount reliably sees an
        /// ignition point across its *entire* randomized pose envelope, not
        /// just at one representative pose. Testing only the midpoint let a
        /// mount with an inflated frustumFar (needed to see a genuinely
        /// distant point at all) pass the "sees >=1 point" check while most
        /// of its actual randomized draws pointed the camera somewhere else
        /// entirely — see fire-visibility-gate-failure.md, "still 8.5% empty
        /// after the first fix" follow-up.
        public static void GetEffectivePoseRange(
            out float heightMin, out float heightMax,
            out float tiltMin, out float tiltMax, out float yawJitter)
        {
            var scenario = Object.FindFirstObjectByType<FixedLengthScenario>();
            var cctv = scenario?.randomizers.OfType<CctvCameraRandomizer>().FirstOrDefault();
            if (cctv != null)
            {
                heightMin = cctv.heightMin;
                heightMax = cctv.heightMax;
                tiltMin = cctv.tiltMin;
                tiltMax = cctv.tiltMax;
                yawJitter = cctv.yawJitter;
            }
            else
            {
                heightMin = HeightMin;
                heightMax = HeightMax;
                tiltMin = TiltMin;
                tiltMax = TiltMax;
                yawJitter = 10f;
            }
        }

#if UNITY_EDITOR
        void OnDrawGizmos()
        {
            GetEffectivePose(out float height, out float tilt);
            Vector3 camPos = transform.position + Vector3.up * height;
            Quaternion camRot = Quaternion.Euler(tilt, transform.eulerAngles.y, 0f);

            Gizmos.color = Color.cyan;
            Matrix4x4 prevMatrix = Gizmos.matrix;
            Gizmos.matrix = Matrix4x4.TRS(camPos, camRot, Vector3.one);
            Gizmos.DrawFrustum(Vector3.zero, VerticalFov, frustumFar, FrustumNear, AspectRatio);
            Gizmos.matrix = prevMatrix;

            // Small marker at the mount's own transform, since the frustum
            // above is drawn from the camera's computed position, not here.
            Gizmos.DrawWireCube(transform.position, Vector3.one * 0.2f);
        }
#endif
    }
}
