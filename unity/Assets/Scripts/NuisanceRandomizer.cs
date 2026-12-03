// NuisanceRandomizer.cs
//
// Generates hard-negative frames: steam plumes, welding spark bursts, a
// strobing orange beacon and a forklift headlamp sweep.  NONE of these
// objects carry a Labeling component, so every image produced when this
// randomizer is active has an empty label file — the ground truth is "no
// fire, no smoke".
//
// WHY THIS MATTERS: industrial nuisance sources are the strongest
// false-positive source for plant-floor fire detectors; no prior CV paper
// characterises them [LR §D].  This is the second contribution.
//
// USAGE: in your Scenario, enable NuisanceRandomizer + CctvCameraRandomizer.
// Disable FirePlacementRandomizer.  Those two states produce separate folders:
//   fire_frames/   — positive images with SOLO bounding-box annotations
//   nuisance_frames/ — negative images, empty .txt labels after conversion
using System;
using UnityEngine;
using UnityEngine.Perception.Randomization.Randomizers;

namespace FireDT
{
    [Serializable]
    [AddRandomizerMenu("FireDT/Nuisance Randomizer")]
    public class NuisanceRandomizer : Randomizer
    {
        [Header("Shuriken prefabs — must NOT have a Labeling component")]
        [Tooltip("White/grey steam plume. Shuriken only; no Labeling component.")]
        public GameObject steamPrefab;

        [Tooltip("Welding spark shower. Shuriken only; no Labeling component.")]
        public GameObject sparksPrefab;

        [Header("Pre-placed scene lights (assign in Inspector)")]
        [Tooltip("Orange rotating beacon light already in the scene.")]
        public Light beaconLight;

        [Tooltip("Forklift headlamp spotlight already in the scene.")]
        public Light forkLiftLight;

        [Header("Forklift lamp sweep area (floor centre and half-extents, metres)")]
        public Vector3 forkLiftZoneCentre = new Vector3(0f, 0.5f, 0f);
        public Vector3 forkLiftZoneHalfExtents = new Vector3(8f, 0f, 8f);

        GameObject _steam;
        GameObject _sparks;

        // Instantiate nuisance particle systems once; reposition each iteration.
        protected override void OnScenarioStart()
        {
            if (steamPrefab  != null) _steam  = UnityEngine.Object.Instantiate(steamPrefab);
            if (sparksPrefab != null) _sparks = UnityEngine.Object.Instantiate(sparksPrefab);
        }

        protected override void OnIterationStart()
        {
            var points = new System.Collections.Generic.List<IgnitionPointTag>(
                tagManager.Query<IgnitionPointTag>());

            // --- Steam plume at a random ignition point ---
            if (_steam != null && points.Count > 0)
            {
                var pt = points[UnityEngine.Random.Range(0, points.Count)];
                _steam.transform.position = pt.transform.position;
                _steam.GetComponent<ParticleSystem>()?.Play();
            }

            // --- Welding sparks at a different random ignition point ---
            if (_sparks != null && points.Count > 0)
            {
                var pt = points[UnityEngine.Random.Range(0, points.Count)];
                _sparks.transform.position = pt.transform.position;
                var ps = _sparks.GetComponent<ParticleSystem>();
                if (ps != null)
                {
                    var em = ps.emission;
                    em.rateOverTime = new ParticleSystem.MinMaxCurve(
                        UnityEngine.Random.Range(80f, 300f));
                    ps.Play();
                }
            }

            // --- Strobing orange beacon: random on/off and intensity burst ---
            if (beaconLight != null)
            {
                beaconLight.enabled   = UnityEngine.Random.value > 0.3f;
                beaconLight.intensity = UnityEngine.Random.Range(2f, 12f);
                beaconLight.color     = new Color(1f, 0.45f, 0f); // fixed orange
            }

            // --- Forklift headlamp: random position within floor zone, random yaw ---
            if (forkLiftLight != null)
            {
                float rx = UnityEngine.Random.Range(-1f, 1f) * forkLiftZoneHalfExtents.x;
                float rz = UnityEngine.Random.Range(-1f, 1f) * forkLiftZoneHalfExtents.z;
                forkLiftLight.transform.position = forkLiftZoneCentre + new Vector3(rx, 0f, rz);
                forkLiftLight.transform.rotation = Quaternion.Euler(
                    UnityEngine.Random.Range(5f, 20f),
                    UnityEngine.Random.Range(0f, 360f),
                    0f);
                forkLiftLight.intensity = UnityEngine.Random.Range(3f, 15f);
            }
        }

        protected override void OnScenarioComplete()
        {
            if (_steam  != null) UnityEngine.Object.Destroy(_steam);
            if (_sparks != null) UnityEngine.Object.Destroy(_sparks);
        }
    }
}
