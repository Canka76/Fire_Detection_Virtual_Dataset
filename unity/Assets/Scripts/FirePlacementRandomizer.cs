// FirePlacementRandomizer.cs
//
// Each iteration: pick a random IgnitionPoint, teleport the fire+smoke
// Shuriken particle system there, randomize its scale and emission rate.
//
// WHY THIS MATTERS: context-aware placement (near real ignition sources) vs
// uniform-random placement measured AP 52.2 vs 24.0 on KITTI Hard [L10].
// This is the single highest-impact DR technique in the literature review.
//
// SHURIKEN ONLY — VFX Graph is invisible to Perception's segmentation pass.
// See §5.1 of notes/00-recommendations.md.
using System;
using UnityEngine;
using UnityEngine.Perception.Randomization.Randomizers;

namespace FireDT
{
    [Serializable]
    [AddRandomizerMenu("FireDT/Fire Placement Randomizer")]
    public class FirePlacementRandomizer : Randomizer
    {
        [Tooltip("Shuriken ParticleSystem GameObject for fire (Labeling component required).")]
        public GameObject firePrefab;

        [Tooltip("Shuriken ParticleSystem GameObject for smoke (Labeling component required).")]
        public GameObject smokePrefab;

        [Header("Scale range (1 = scene default; controls plume height)")]
        [Range(0.4f, 1.0f)] public float scaleMin = 0.5f;
        [Range(1.0f, 3.0f)] public float scaleMax = 2.0f;

        [Header("Fire emission rate range (particles / second)")]
        [Range(5f, 50f)] public float emissionMin = 15f;
        [Range(50f, 200f)] public float emissionMax = 100f;

        GameObject _fire;
        GameObject _smoke;

        /// The ignition point chosen this iteration. CctvCameraRandomizer
        /// reads this (it runs after FirePlacementRandomizer in the
        /// Scenario's randomizer list — see BuildScene.cs) to pick a camera
        /// mount that can actually see this point, instead of sampling mount
        /// and ignition point independently. See
        /// fire-visibility-gate-failure.md for why that mattered.
        public IgnitionPointTag CurrentIgnitionPoint { get; private set; }

        // Instantiate prefabs once at scenario start and keep them alive.
        // Repositioning per-frame is cheaper than Instantiate/Destroy.
        protected override void OnScenarioStart()
        {
            _fire  = UnityEngine.Object.Instantiate(firePrefab);
            _smoke = UnityEngine.Object.Instantiate(smokePrefab);
        }

        protected override void OnIterationStart()
        {
            // Choose a random ignition point from all tagged transforms.
            var points = tagManager.Query<IgnitionPointTag>();
            var list = new System.Collections.Generic.List<IgnitionPointTag>(points);
            if (list.Count == 0)
            {
                Debug.LogError("FirePlacementRandomizer: no IgnitionPointTag found in scene.");
                CurrentIgnitionPoint = null;
                return;
            }
            var chosen = list[UnityEngine.Random.Range(0, list.Count)];
            CurrentIgnitionPoint = chosen;

            // Teleport fire and smoke to the chosen point.
            _fire.transform.position  = chosen.transform.position;
            _smoke.transform.position = chosen.transform.position + Vector3.up * 0.5f;

            // Randomize yaw so the plume faces a different direction each frame.
            float yaw = UnityEngine.Random.Range(0f, 360f);
            _fire.transform.rotation  = Quaternion.Euler(0f, yaw, 0f);
            _smoke.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            // Randomize scale (plume height proxy). CctvCameraRandomizer
            // multiplies this by a distance-compensation factor once it
            // knows this iteration's camera-to-fire distance — see
            // ApplyDistanceCompensation below.
            float scale = UnityEngine.Random.Range(scaleMin, scaleMax);
            _fire.transform.localScale  = Vector3.one * scale;
            _smoke.transform.localScale = Vector3.one * scale;

            // Randomize fire emission rate via the ParticleSystem emission module.
            var ps = _fire.GetComponent<ParticleSystem>();
            if (ps != null)
            {
                var em = ps.emission;
                em.rateOverTime = new ParticleSystem.MinMaxCurve(
                    UnityEngine.Random.Range(emissionMin, emissionMax));
            }

            // Restart both particle systems so the new parameters take effect
            // at the first rendered frame of this iteration.
            _fire.GetComponent<ParticleSystem>()?.Play();
            _smoke.GetComponent<ParticleSystem>()?.Play();
        }

        /// Called by CctvCameraRandomizer, after it positions the camera this
        /// iteration, once the camera-to-fire distance is known. Multiplies
        /// the scale already applied above so the fire/smoke's apparent
        /// screen-space footprint stays roughly constant across the full
        /// height/tilt/mount-distance range instead of shrinking with
        /// distance — fixes the "62% of boxes cover <1% of frame area"
        /// symptom in fire-visibility-gate-failure.md.
        /// factor = actualDistance / referenceDistance: >1 scales up (far
        /// mount), <1 scales down (close mount).
        public void ApplyDistanceCompensation(float factor)
        {
            if (_fire == null || _smoke == null) return;
            _fire.transform.localScale  *= factor;
            _smoke.transform.localScale *= factor;
        }


        protected override void OnScenarioComplete()
        {
            if (_fire  != null) UnityEngine.Object.Destroy(_fire);
            if (_smoke != null) UnityEngine.Object.Destroy(_smoke);
        }
    }
}
