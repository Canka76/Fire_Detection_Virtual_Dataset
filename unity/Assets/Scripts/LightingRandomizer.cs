// LightingRandomizer.cs
//
// Each iteration: swap the HDRI skybox texture and rotation, randomize
// ceiling-fixture intensity and colour temperature, and switch a random
// subset of fixtures off.
//
// WHY THIS MATTERS: fixing lighting costs 6.1 AP (73.7→67.6) [L15].
// The literature review ranks this second only to placement.
//
// Material/texture/saturation randomization is handled by Perception's stock
// randomizers (MaterialPropertyRandomizer, HueOffsetRandomizer) — no custom
// code needed there.  See §4 of notes/00-recommendations.md.
using System;
using UnityEngine;
using UnityEngine.Perception.Randomization.Randomizers;

namespace FireDT
{
    [Serializable]
    [AddRandomizerMenu("FireDT/Lighting Randomizer")]
    public class LightingRandomizer : Randomizer
    {
        [Header("HDRI skybox textures (assign the 4 Poly Haven .hdr files)")]
        public Texture[] hdriTextures;

        [Header("Skybox material (uses Shader: Skybox/Panoramic)")]
        public Material skyboxMaterial;

        [Header("Skybox exposure range (EV stops, additive to base)")]
        [Range(-2f, 0f)] public float exposureMin = -1.5f;
        [Range( 0f, 2f)] public float exposureMax =  0.5f;

        [Header("Ceiling light intensity range (URP unitless)")]
        [Range(0.1f, 1f)]  public float intensityMin = 0.2f;
        [Range(1f,  10f)] public float intensityMax = 5.0f;

        [Header("Colour temperature range (Kelvin)")]
        [Range(2700f, 4000f)] public float tempMin = 2800f;
        [Range(4000f, 7000f)] public float tempMax = 6500f;

        [Header("Fraction of fixtures that remain on (0=all off, 1=all on)")]
        [Range(0.3f, 1.0f)] public float onFraction = 0.7f;

        protected override void OnIterationStart()
        {
            // --- HDRI skybox ---
            if (hdriTextures != null && hdriTextures.Length > 0 && skyboxMaterial != null)
            {
                int idx = UnityEngine.Random.Range(0, hdriTextures.Length);
                skyboxMaterial.SetTexture("_MainTex", hdriTextures[idx]);
                skyboxMaterial.SetFloat("_Rotation",
                    UnityEngine.Random.Range(0f, 360f));
                skyboxMaterial.SetFloat("_Exposure",
                    Mathf.Pow(2f, UnityEngine.Random.Range(exposureMin, exposureMax)));
                RenderSettings.skybox = skyboxMaterial;
                DynamicGI.UpdateEnvironment();  // propagate skybox to GI
            }

            // --- Ceiling fixtures ---
            var fixtures = tagManager.Query<CeilingLightTag>();
            foreach (var tag in fixtures)
            {
                var light = tag.GetComponent<Light>();
                if (light == null) continue;

                // On/off: each fixture independently random within the target fraction.
                light.enabled = UnityEngine.Random.value < onFraction;
                if (!light.enabled) continue;

                light.intensity = UnityEngine.Random.Range(intensityMin, intensityMax);
                light.colorTemperature = UnityEngine.Random.Range(tempMin, tempMax);
                light.useColorTemperature = true;
            }
        }
    }
}
