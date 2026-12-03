// CctvMountTag.cs — attach to every CctvMount transform in the scene.
// CctvCameraRandomizer queries these to pick the camera's mounting position
// each frame.  No logic here.
using UnityEngine;
using UnityEngine.Perception.Randomization.Randomizers;

namespace FireDT
{
    [AddComponentMenu("FireDT/CCTV Mount Tag")]
    public class CctvMountTag : RandomizerTag { }
}
