// IgnitionPointTag.cs — attach to every IgnitionPoint transform in the scene.
// FirePlacementRandomizer queries all objects carrying this tag to pick where
// the fire appears each frame.  No logic here; the tag is the data.
using UnityEngine;
using UnityEngine.Perception.Randomization.Randomizers;

namespace FireDT
{
    [AddComponentMenu("FireDT/Ignition Point Tag")]
    public class IgnitionPointTag : RandomizerTag
    {
#if UNITY_EDITOR
        /// Radius of the authoring marker, in metres.  Deliberately small and
        /// fixed: it marks the *spot* the plume is teleported to, not the size
        /// of the plume (FirePlacementRandomizer scales that 0.5–2.0× per
        /// iteration, so no single sphere could represent it honestly).
        /// Mirrors VisibilityGraph.IgnitionBoundsExtent, the single source of
        /// truth for the actual frustum/occlusion test bounds, so the gizmo
        /// never silently drifts out of sync with what the validator and
        /// runtime randomizers actually test against.
        public const float GizmoRadius = VisibilityGraph.IgnitionBoundsExtent;

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.5f, 0f);   // orange
            Gizmos.DrawWireSphere(transform.position, GizmoRadius);
        }
#endif
    }
}
