// UpgradeIndustrialPackMaterials.cs — one-click fix for the magenta materials
// in the imported Assets/RPG_FPS_game_assets_industrial pack.
//
// WHY MAGENTA: the project runs HDRP (unity/Packages/manifest.json), and HDRP
// cannot render materials whose shader isn't an HDRP shader. Measured (not
// assumed) shader breakdown across the pack's 43 materials, logged by this
// script before touching anything:
//   36  Mobile/Diffuse                              (texture + tint only)
//    2  Mobile/Particles/Additive / Legacy .../Multiply   (particle shaders)
//    2  Skybox/Cubemap                              (sky, not a surface mat)
//    1  Legacy Shaders/Transparent/Cutout/Diffuse    (alpha-tested)
//    2  already HDRP-compatible
//
// FIX, per shader family:
//   - Mobile/Diffuse, Legacy .../Cutout/Diffuse: reassigned to HDRP/Lit here,
//     mapping _MainTex->_BaseColorMap and _Color->_BaseColor (the only two
//     properties these shaders actually used), then HDMaterial.ValidateMaterial
//     to set up HDRP's required keywords/passes — a raw
//     `material.shader = Shader.Find("HDRP/Lit")` leaves the material in an
//     invalid state (stale keywords/passes) and still renders wrong.
//   - Particle shaders: HDRP dropped particle shaders outright (HDRP docs,
//     "Upgrading Materials" limitations). Needs importing the "Particle
//     System Shader Samples" sample from the HDRP package once via Package
//     Manager, then manual reassignment — not scriptable from here.
//   - Skybox/Cubemap: not a surface material; sky in HDRP comes from a
//     Volume + HDRI Sky/Physically Based Sky override, which needs an
//     equirectangular texture, not the Cubemap these materials reference.
//     Flagged, not auto-fixed.
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace FireDT
{
    public static class UpgradeIndustrialPackMaterials
    {
        const string PackRoot = "Assets/RPG_FPS_game_assets_industrial";

        [MenuItem("Tools/Fire-DT/Upgrade Industrial Pack Materials to HDRP")]
        public static void Upgrade()
        {
            var materials = FindPackMaterials();
            if (materials.Count == 0)
            {
                Debug.LogWarning($"[UpgradeIndustrialPackMaterials] No materials found under {PackRoot}.");
                return;
            }

            Debug.Log("[UpgradeIndustrialPackMaterials] Shaders before conversion:\n" + ShaderBreakdown(materials));

            var converted = 0;
            var particleShader = new List<string>();
            var skyboxMaterial = new List<string>();
            var failed = new List<string>();

            foreach (var mat in materials)
            {
                if (mat == null || mat.shader == null) continue;
                string shaderName = mat.shader.name;

                if (shaderName.StartsWith("HDRP/"))
                {
                    converted++;
                    continue;
                }

                if (shaderName == "Mobile/Diffuse" ||
                    shaderName == "Legacy Shaders/Transparent/Cutout/Diffuse")
                {
                    if (ConvertDiffuseLikeToHdrpLit(mat, cutout: shaderName.Contains("Cutout")))
                        converted++;
                    else
                        failed.Add($"{AssetDatabase.GetAssetPath(mat)}  (shader: {shaderName})");
                    continue;
                }

                if (shaderName.Contains("Particles"))
                {
                    particleShader.Add($"{AssetDatabase.GetAssetPath(mat)}  (shader: {shaderName})");
                    continue;
                }

                if (shaderName.StartsWith("Skybox/"))
                {
                    skyboxMaterial.Add($"{AssetDatabase.GetAssetPath(mat)}  (shader: {shaderName})");
                    continue;
                }

                failed.Add($"{AssetDatabase.GetAssetPath(mat)}  (shader: {shaderName}, unhandled)");
            }

            AssetDatabase.SaveAssets();

            Debug.Log($"[UpgradeIndustrialPackMaterials] Converted {converted}/{materials.Count} materials to HDRP shaders.");
            Debug.Log("[UpgradeIndustrialPackMaterials] Shaders after conversion:\n" + ShaderBreakdown(materials));

            if (particleShader.Count > 0)
                Debug.LogWarning("[UpgradeIndustrialPackMaterials] " + particleShader.Count +
                    " particle material(s) need the HDRP package's \"Particle System Shader Samples\" " +
                    "sample imported (Package Manager > High Definition RP > Samples) before manual " +
                    "reassignment:\n" + string.Join("\n", particleShader));

            if (skyboxMaterial.Count > 0)
                Debug.LogWarning("[UpgradeIndustrialPackMaterials] " + skyboxMaterial.Count +
                    " skybox material(s) are not fixable as materials — set up sky via " +
                    "GameObject > Volume > Sky and Fog Global Volume with an equirectangular HDRI " +
                    "instead:\n" + string.Join("\n", skyboxMaterial));

            if (failed.Count > 0)
                Debug.LogError("[UpgradeIndustrialPackMaterials] " + failed.Count +
                    " material(s) could not be converted automatically:\n" + string.Join("\n", failed));
        }

        static bool ConvertDiffuseLikeToHdrpLit(Material mat, bool cutout)
        {
            var mainTex = mat.HasProperty("_MainTex") ? mat.GetTexture("_MainTex") : null;
            var mainTexOffset = mat.HasProperty("_MainTex") ? mat.GetTextureOffset("_MainTex") : Vector2.zero;
            var mainTexScale = mat.HasProperty("_MainTex") ? mat.GetTextureScale("_MainTex") : Vector2.one;
            var tint = mat.HasProperty("_Color") ? mat.GetColor("_Color") : Color.white;
            float cutoff = mat.HasProperty("_Cutoff") ? mat.GetFloat("_Cutoff") : 0.5f;

            var hdrpLit = Shader.Find("HDRP/Lit");
            if (hdrpLit == null)
            {
                Debug.LogError("[UpgradeIndustrialPackMaterials] Shader 'HDRP/Lit' not found.");
                return false;
            }

            mat.shader = hdrpLit;
            if (mat.HasProperty("_BaseColorMap"))
            {
                mat.SetTexture("_BaseColorMap", mainTex);
                mat.SetTextureOffset("_BaseColorMap", mainTexOffset);
                mat.SetTextureScale("_BaseColorMap", mainTexScale);
            }
            if (mat.HasProperty("_BaseColor"))
                mat.SetColor("_BaseColor", tint);

            if (cutout)
            {
                HDMaterial.SetAlphaClipping(mat, true);
                HDMaterial.SetAlphaCutoff(mat, cutoff);
            }

            bool valid = HDMaterial.ValidateMaterial(mat);
            if (!valid)
            {
                Debug.LogError($"[UpgradeIndustrialPackMaterials] HDMaterial.ValidateMaterial rejected " +
                    $"{AssetDatabase.GetAssetPath(mat)} — shader assignment may not have taken.");
                return false;
            }

            EditorUtility.SetDirty(mat);
            return true;
        }

        static List<Material> FindPackMaterials()
        {
            var guids = AssetDatabase.FindAssets("t:Material", new[] { PackRoot });
            var result = new List<Material>();
            foreach (var guid in guids)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat != null) result.Add(mat);
            }
            return result;
        }

        static string ShaderBreakdown(List<Material> materials)
        {
            return string.Join("\n", materials
                .Where(m => m != null && m.shader != null)
                .GroupBy(m => m.shader.name)
                .OrderByDescending(g => g.Count())
                .Select(g => $"  {g.Count(),3}  {g.Key}"));
        }
    }
}
