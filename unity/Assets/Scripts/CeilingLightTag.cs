// CeilingLightTag.cs — attach to every ceiling-fixture Light in the scene.
// LightingRandomizer queries these to vary intensity, colour temperature,
// and on/off state each frame.
using UnityEngine;
using UnityEngine.Perception.Randomization.Randomizers;

namespace FireDT
{
    [AddComponentMenu("FireDT/Ceiling Light Tag")]
    public class CeilingLightTag : RandomizerTag
    {
#if UNITY_EDITOR
        // Smaller than IgnitionPointTag.GizmoRadius (0.4) so the two are
        // distinguishable at a glance when the Scene view is zoomed out.
        const float GizmoRadius = 0.2f;

        void OnDrawGizmos()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, GizmoRadius);
        }
#endif
    }
}
