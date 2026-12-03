// CaptureShaderStripper.cs — strips unused HDRP shader variants from the
// capture player build to fit within the 4 GB VRAM / limited RAM budget on
// the GTX 1650.
//
// The scene uses HDRP Forward rendering (HDRPAsset.supportedLitShaderMode=1)
// with Shuriken particle systems.  At least 90 % of the HDRP internal/hidden
// shader variants (deferred lighting, volumetric, path-tracing, ray-tracing,
// XR, terrain, Decal, cloth, hair, eye sub-surface, etc.) are dead code for
// this workload and can be stripped unconditionally.
//
// IPreprocessShaders runs during BuildPipeline.BuildPlayer; it has no effect
// on the editor's Play mode.

using System.Collections.Generic;
using UnityEditor.Build;
using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.Rendering;

namespace FireDT
{
    /// <summary>
    /// Strip shader variants that are never used by the synthetic capture scene.
    /// </summary>
    public class CaptureShaderStripper : IPreprocessShaders
    {
        // Higher priority = runs first (default is 0).
        public int callbackOrder => 100;

        // Hidden/internal HDRP shaders that are entirely unused in the capture
        // scene.  Stripping by name is robust to variant-count changes.
        static readonly HashSet<string> s_StripNames = new HashSet<string>
        {
            // Deferred path — we use Forward only
            "Hidden/HDRP/Deferred",
            "Hidden/HDRP/DeferredTile",
            // Ray-tracing and path-tracing
            "Hidden/HDRP/RaytracingIndirect",
            "Hidden/HDRP/RaytracingGBuffer",
            "Hidden/HDRP/RaytracingLightCluster",
            "Hidden/HDRP/RaytracingReflections",
            "Hidden/HDRP/RaytracingAreaShadow",
            "Hidden/HDRP/RaytracingSubSurface",
            "Hidden/HDRP/PathTracing",
            // XR / VR
            "Hidden/HDRP/XROcclusionMesh",
            // Terrain
            "HDRP/TerrainLit",
            "Hidden/HDRP/TerrainLit_Basemap",
            // Water — not in scene
            "HDRP/Water",
            "Hidden/HDRP/WaterLine",
            "Hidden/HDRP/WaterCaustics",
            // Decal — not in scene
            "HDRP/Decal",
            "Hidden/HDRP/DecalAtlasAccumulation",
        };

        public void OnProcessShader(Shader shader, ShaderSnippetData snippet,
                                    IList<ShaderCompilerData> data)
        {
            if (s_StripNames.Contains(shader.name))
            {
                data.Clear();   // strip every variant of this shader
            }
        }
    }
}
