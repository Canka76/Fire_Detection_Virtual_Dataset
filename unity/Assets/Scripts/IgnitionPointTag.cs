// IgnitionPointTag.cs — attach to every IgnitionPoint transform in the scene.
// FirePlacementRandomizer queries all objects carrying this tag to pick where
// the fire appears each frame.  No logic here; the tag is the data.
using UnityEngine;
using UnityEngine.Perception.Randomization.Randomizers;

namespace FireDT
{
    [AddComponentMenu("FireDT/Ignition Point Tag")]
    public class IgnitionPointTag : RandomizerTag { }
}
