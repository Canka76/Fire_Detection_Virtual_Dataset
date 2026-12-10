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

#if UNITY_EDITOR
        // Fallback only — used when no CctvCameraRandomizer exists yet in the
        // scene (e.g. placing mounts before the Scenario is wired up). Once a
        // live instance exists, GetEffectivePose() reads its actual
        // heightMin/Max/tiltMin/Max instead, so these never need to be kept
        // in sync with whatever height/tilt the instance is actually using.
        public const float HeightMin = 4.0f;
        public const float HeightMax = 5.0f;
        public const float TiltMin = 15f;
        public const float TiltMax = 30f;
        // FOV is a compile-time const on CctvCameraRandomizer too (never a
        // serialized/overridable field there), so no live-instance lookup
        // is needed for it.
        public const float VerticalFov = 54f;
        const float AspectRatio = 1280f / 720f;
        const float FrustumNear = 0.3f;

        /// Effective height/tilt: reads the live CctvCameraRandomizer in the
        /// scene's FixedLengthScenario if one exists, else falls back to the
        /// class constants above.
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
