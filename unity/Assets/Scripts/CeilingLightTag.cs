// CeilingLightTag.cs — attach to every ceiling-fixture Light in the scene.
// LightingRandomizer queries these to vary intensity, colour temperature,
// and on/off state each frame.
using UnityEngine;
using UnityEngine.Perception.Randomization.Randomizers;

namespace FireDT
{
    [AddComponentMenu("FireDT/Ceiling Light Tag")]
    public class CeilingLightTag : RandomizerTag { }
}
