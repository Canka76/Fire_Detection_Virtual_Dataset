// BuildScene.cs — invoked via -executeMethod FireDT.BuildScene.Build
//
// Constructs Assets/Scenes/IndustrialFire.unity from code.
// Also creates all required sub-assets: HDRP pipeline, IdLabelConfig,
// four Shuriken prefabs, PBR materials, skybox material.
//
// Entry point:  FireDT.BuildScene.Build
// Scene output: Assets/Scenes/IndustrialFire.unity
//
// alphaThreshold is intentionally NOT set here — it must remain visible and
// adjustable in the Inspector for the arm-9 ablation.  The PerceptionCamera
// default (0.1) is used at runtime unless the researcher changes it.

using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.SceneManagement;
using UnityEngine.Perception.GroundTruth;
using UnityEngine.Perception.GroundTruth.LabelManagement;
using UnityEngine.Perception.GroundTruth.Labelers;
using UnityEngine.Perception.Randomization.Scenarios;

namespace FireDT
{
    public static class BuildScene
    {
        // ── paths ──────────────────────────────────────────────────────────────
        const string ScenePath      = "Assets/Scenes/IndustrialFire.unity";
        const string PrefabDir      = "Assets/Prefabs";
        const string LabelCfgPath   = "Assets/FireSmokeLabelConfig.asset";
        const string SkyboxMatPath  = "Assets/HdriSkybox.mat";
        const string HdrpAssetPath  = "Assets/HDRPAsset.asset";
        const string MatFloorPath   = "Assets/Materials/Mat_Floor.mat";
        const string MatWallPath    = "Assets/Materials/Mat_Wall.mat";
        const string MatMetalPath   = "Assets/Materials/Mat_Metal.mat";
        const string MatParticlePath= "Assets/Materials/Mat_Particle.mat";

        // path to the shared assets folder (two levels above unity/)
        static string AssetsRoot => Path.GetFullPath(
            Path.Combine(Application.dataPath, "../../assets"));

        // ── entry point ────────────────────────────────────────────────────────
        public static void Build()
        {
            Debug.Log("[BuildScene] ── starting ──");
            try
            {
                EnsureDirectories();
                CopyExternalAssets();
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

                SetUpHDRP();
                var labelCfg  = CreateLabelConfig();
                var skyboxMat = CreateSkyboxMaterial();
                var mats      = CreatePbrMaterials();
                var prefabs   = CreateParticlePrefabs(labelCfg);

                BuildAndSaveScene(labelCfg, skyboxMat, mats, prefabs);

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Debug.Log("[BuildScene] ── done ──  scene: " + ScenePath);
            }
            catch (Exception ex)
            {
                Debug.LogError("[BuildScene] FAILED: " + ex);
                // propagate so batch-mode exit code reflects failure
                throw;
            }
        }

        // ── step 1: directories ───────────────────────────────────────────────
        static void EnsureDirectories()
        {
            foreach (var d in new[] {
                "Assets/Scenes", "Assets/Prefabs", "Assets/Materials",
                "Assets/Models/Factory", "Assets/Textures/PolyHaven/HDRI",
                "Assets/Textures/PolyHaven/Surfaces", "Assets/Textures/AmbientCG",
                "Assets/Textures/Flipbooks" })
            {
                if (!AssetDatabase.IsValidFolder(d))
                {
                    var parent = Path.GetDirectoryName(d).Replace('\\', '/');
                    var child  = Path.GetFileName(d);
                    AssetDatabase.CreateFolder(parent, child);
                }
            }
        }

        // ── step 2: copy external assets into Unity project ───────────────────
        static void CopyExternalAssets()
        {
            CopyDir(
                Path.Combine(AssetsRoot, "polyhaven/hdri"),
                "Assets/Textures/PolyHaven/HDRI",
                "*.hdr");
            CopyDir(
                Path.Combine(AssetsRoot, "polyhaven/textures/concrete_floor_worn_001"),
                "Assets/Textures/PolyHaven/Surfaces",
                "*.jpg");
            CopyDir(
                Path.Combine(AssetsRoot, "polyhaven/textures/concrete_wall_006"),
                "Assets/Textures/PolyHaven/Surfaces",
                "*.jpg");
            CopyDir(
                Path.Combine(AssetsRoot, "polyhaven/textures/rusty_metal_02"),
                "Assets/Textures/PolyHaven/Surfaces",
                "*.jpg");
            CopyDir(
                Path.Combine(AssetsRoot, "polyhaven/textures/metal_plate"),
                "Assets/Textures/PolyHaven/Surfaces",
                "*.jpg");
            CopyDir(
                Path.Combine(AssetsRoot, "ambientcg/Metal032"),
                "Assets/Textures/AmbientCG",
                "*.jpg");
            CopyDir(
                Path.Combine(AssetsRoot, "unity-labs-flipbooks/Flame02"),
                "Assets/Textures/Flipbooks",
                "*.tga");
            CopyDir(
                Path.Combine(AssetsRoot, "unity-labs-flipbooks/WispySmoke01"),
                "Assets/Textures/Flipbooks",
                "*.tga");
            CopyDir(
                Path.Combine(AssetsRoot, "unity-labs-flipbooks/WispySmoke02"),
                "Assets/Textures/Flipbooks",
                "*.tga");

            // Kenney factory models — only the ones we place in the scene
            var fbxSrc = Path.Combine(AssetsRoot,
                "kenney/factory-kit/Models/FBX format");
            var fbxDst = "Assets/Models/Factory";
            foreach (var name in new[] {
                "machine.fbx", "machine-fortified.fbx", "machine-bed.fbx",
                "conveyor-long.fbx", "conveyor-long-sides.fbx",
                "hopper-square.fbx", "hopper-round.fbx",
                "box-large.fbx", "box-small.fbx",
                "screen-panel-flat.fbx", "screen-panel-wide.fbx",
                "structure-wall.fbx", "structure-tall.fbx",
                "robot-arm-a.fbx", "robot-arm-b.fbx",
                "crane.fbx" })
            {
                var src = Path.Combine(fbxSrc, name);
                var dst = Path.GetFullPath(Path.Combine(
                    Application.dataPath, "..", fbxDst, name));
                Directory.CreateDirectory(Path.GetDirectoryName(dst));
                if (File.Exists(src) && !File.Exists(dst))
                    File.Copy(src, dst);
            }

            // Copy Kenney colormap texture used by some models
            var cmSrc = Path.Combine(AssetsRoot,
                "kenney/factory-kit/Models/FBX format/../../Models/FBX format/../../../");
            // simpler: find any colormap.png in the factory-kit subtree
            var cmFiles = Directory.GetFiles(
                Path.Combine(AssetsRoot, "kenney/factory-kit"),
                "colormap.png", SearchOption.AllDirectories);
            if (cmFiles.Length > 0)
            {
                var cmDst = Path.Combine(Application.dataPath,
                    "../Assets/Models/Factory/colormap.png");
                if (!File.Exists(cmDst))
                    File.Copy(cmFiles[0], cmDst);
            }
        }

        static void CopyDir(string srcDir, string dstAssetDir, string pattern)
        {
            if (!Directory.Exists(srcDir))
            {
                Debug.LogWarning("[BuildScene] Source dir not found: " + srcDir);
                return;
            }
            var dstFull = Path.Combine(Application.dataPath, "../", dstAssetDir)
                              .Replace('\\', '/');
            Directory.CreateDirectory(dstFull);
            foreach (var file in Directory.GetFiles(srcDir, pattern))
            {
                var dst = Path.Combine(dstFull, Path.GetFileName(file));
                if (!File.Exists(dst))
                    File.Copy(file, dst);
            }
        }

        // ── step 3: create / verify HDRP pipeline asset ───────────────────────
        // Note: Perception 1.0 requires HDRP_PRESENT (defined by the HDRP package).
        // Calling Application.Quit(-1) is unconditional without it (PerceptionCamera.cs:375).
        static void SetUpHDRP()
        {
            // If an HDRP asset already exists and is assigned, leave it alone.
            if (GraphicsSettings.defaultRenderPipeline is HDRenderPipelineAsset)
            {
                Debug.Log("[BuildScene] HDRP already configured — skipping.");
                return;
            }

            var hdrpAsset = ScriptableObject.CreateInstance<HDRenderPipelineAsset>();
            hdrpAsset.name = "HDRPAsset";
            AssetDatabase.CreateAsset(hdrpAsset, HdrpAssetPath);

            GraphicsSettings.defaultRenderPipeline = hdrpAsset;
            // Assign to every quality level so the standalone player uses HDRP
            // regardless of which level it starts on (defaults to 0, not the
            // editor's current level).
            int savedLevel = QualitySettings.GetQualityLevel();
            for (int q = 0; q < QualitySettings.names.Length; q++)
            {
                QualitySettings.SetQualityLevel(q, applyExpensiveChanges: false);
                QualitySettings.renderPipeline = hdrpAsset;
            }
            QualitySettings.SetQualityLevel(savedLevel, applyExpensiveChanges: false);
            EditorUtility.SetDirty(hdrpAsset);

            // HDRenderPipelineGlobalSettings must be initialized by running
            // Window > Rendering > HDRP Wizard > Fix All once after first editor open.
            // Do NOT call any GlobalSettings method here — the public API for creating
            // HDRenderPipelineGlobalSettings from script is not available in 14.0.11.

            Debug.Log("[BuildScene] HDRP pipeline created.");
        }

        // ── step 4: label config ──────────────────────────────────────────────
        static IdLabelConfig CreateLabelConfig()
        {
            var existing = AssetDatabase.LoadAssetAtPath<IdLabelConfig>(LabelCfgPath);
            if (existing != null)
            {
                Debug.Log("[BuildScene] Using existing label config.");
                return existing;
            }

            var cfg = ScriptableObject.CreateInstance<IdLabelConfig>();
            cfg.name = "FireSmokeLabelConfig";

            // Populate via SerializedObject — m_LabelEntries is protected
            var so = new SerializedObject(cfg);
            var entries = so.FindProperty("m_LabelEntries");
            entries.arraySize = 2;

            var e0 = entries.GetArrayElementAtIndex(0);
            e0.FindPropertyRelative("label").stringValue = "fire";
            e0.FindPropertyRelative("id").intValue = 0;

            var e1 = entries.GetArrayElementAtIndex(1);
            e1.FindPropertyRelative("label").stringValue = "smoke";
            e1.FindPropertyRelative("id").intValue = 1;

            so.ApplyModifiedProperties();
            AssetDatabase.CreateAsset(cfg, LabelCfgPath);
            Debug.Log("[BuildScene] IdLabelConfig created: fire=0, smoke=1.");
            return cfg;
        }

        // ── step 5: skybox material ───────────────────────────────────────────
        static Material CreateSkyboxMaterial()
        {
            var existing = AssetDatabase.LoadAssetAtPath<Material>(SkyboxMatPath);
            if (existing != null) return existing;

            var hdr = AssetDatabase.LoadAssetAtPath<Texture>(
                "Assets/Textures/PolyHaven/HDRI/empty_warehouse_01_2k.hdr");

            var shader = Shader.Find("Skybox/Panoramic");
            if (shader == null)
                Debug.LogWarning("[BuildScene] Skybox/Panoramic shader not found.");

            var mat = new Material(shader ?? Shader.Find("Standard"))
            {
                name = "HdriSkybox"
            };
            if (hdr != null) mat.SetTexture("_MainTex", hdr);
            mat.SetFloat("_Rotation", 0f);
            mat.SetFloat("_Exposure", 1f);
            AssetDatabase.CreateAsset(mat, SkyboxMatPath);
            return mat;
        }

        // ── step 6: PBR surface materials ─────────────────────────────────────
        struct Mats
        {
            public Material floor, wall, metal, particle;
        }

        static Mats CreatePbrMaterials()
        {
            var hdrpLit   = Shader.Find("HDRP/Lit");
            var fallback  = Shader.Find("Standard");
            var litShader = hdrpLit ?? fallback;

            var floor  = GetOrCreateMat(MatFloorPath, litShader);
            var wall   = GetOrCreateMat(MatWallPath,  litShader);
            var metal  = GetOrCreateMat(MatMetalPath, litShader);

            ApplyPolyHavenPbr(floor,
                "Assets/Textures/PolyHaven/Surfaces/concrete_floor_worn_001_diff_2k.jpg",
                "Assets/Textures/PolyHaven/Surfaces/concrete_floor_worn_001_nor_gl_2k.jpg",
                "Assets/Textures/PolyHaven/Surfaces/concrete_floor_worn_001_arm_2k.jpg",
                tiling: new Vector2(8, 12));
            ApplyPolyHavenPbr(wall,
                "Assets/Textures/PolyHaven/Surfaces/concrete_wall_006_diff_2k.jpg",
                "Assets/Textures/PolyHaven/Surfaces/concrete_wall_006_nor_gl_2k.jpg",
                "Assets/Textures/PolyHaven/Surfaces/concrete_wall_006_arm_2k.jpg",
                tiling: new Vector2(10, 2));
            ApplyPolyHavenPbr(metal,
                "Assets/Textures/PolyHaven/Surfaces/rusty_metal_02_diff_2k.jpg",
                "Assets/Textures/PolyHaven/Surfaces/rusty_metal_02_nor_gl_2k.jpg",
                "Assets/Textures/PolyHaven/Surfaces/rusty_metal_02_arm_2k.jpg",
                tiling: new Vector2(2, 2));

            // Particle material — HDRP/Unlit for billboards
            var particleShader = Shader.Find("HDRP/Unlit")
                               ?? Shader.Find("Particles/Standard Unlit")
                               ?? fallback;
            var particle = GetOrCreateMat(MatParticlePath, particleShader);
            particle.SetFloat("_Surface", 1);       // transparent
            particle.SetFloat("_Blend", 0);         // Alpha blend
            particle.renderQueue = 3000;
            EditorUtility.SetDirty(particle);

            return new Mats
            {
                floor    = floor,
                wall     = wall,
                metal    = metal,
                particle = particle
            };
        }

        static Material GetOrCreateMat(string path, Shader shader)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;
            var mat = new Material(shader) { name = Path.GetFileNameWithoutExtension(path) };
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        static void ApplyPolyHavenPbr(Material mat, string diff, string nor, string arm,
                                       Vector2 tiling)
        {
            // HDRP/Lit uses _BaseMap / _BumpMap / _MetallicGlossMap
            // PolyHaven ARM = R:AO G:Roughness B:Metalness
            // HDRP Mask Map = R:Metallic G:AO B:Detail A:Smoothness (1-Roughness)
            // For simplicity wire only Albedo + Normal; full PBR would need a custom
            // importer step — roughness/metalness channels differ.
            var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(diff);
            var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(nor);

            if (albedo != null)
            {
                mat.SetTexture("_BaseMap", albedo);
                mat.SetTextureScale("_BaseMap", tiling);
            }
            if (normal != null)
            {
                SetNormalMap(normal);
                mat.SetTexture("_BumpMap", normal);
                mat.SetFloat("_BumpScale", 1f);
                mat.SetTextureScale("_BumpMap", tiling);
            }
            EditorUtility.SetDirty(mat);
        }

        static void SetNormalMap(Texture2D tex)
        {
            var path = AssetDatabase.GetAssetPath(tex);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null && importer.textureType != TextureImporterType.NormalMap)
            {
                importer.textureType = TextureImporterType.NormalMap;
                importer.SaveAndReimport();
            }
        }

        // ── step 7: particle prefabs ──────────────────────────────────────────
        struct Prefabs
        {
            public GameObject fire, smoke, steam, sparks;
        }

        static Prefabs CreateParticlePrefabs(IdLabelConfig labelCfg)
        {
            var flameTex  = AssetDatabase.LoadAssetAtPath<Texture2D>(
                "Assets/Textures/Flipbooks/Flame02_16x4.tga");
            var smoke1Tex = AssetDatabase.LoadAssetAtPath<Texture2D>(
                "Assets/Textures/Flipbooks/WispySmoke01_8x8.tga");
            var smoke2Tex = AssetDatabase.LoadAssetAtPath<Texture2D>(
                "Assets/Textures/Flipbooks/WispySmoke02_8x8.tga");

            var firePrefab   = MakeParticlePrefab("FireParticle",
                flameTex,  tilesX: 16, tilesY: 4,
                labelString: "fire", labelCfg: labelCfg,
                color: new Color(1f, 0.5f, 0.1f, 0.8f),
                startSize: 0.5f, endSize: 1.5f,
                startLifetime: 1.5f, startSpeed: 1.5f,
                emissionRate: 50f, coneAngle: 15f);

            var smokePrefab  = MakeParticlePrefab("SmokeParticle",
                smoke1Tex, tilesX: 8, tilesY: 8,
                labelString: "smoke", labelCfg: labelCfg,
                color: new Color(0.4f, 0.4f, 0.4f, 0.5f),
                startSize: 1.0f, endSize: 3.0f,
                startLifetime: 4.5f, startSpeed: 0.4f,
                emissionRate: 15f, coneAngle: 8f);

            var steamPrefab  = MakeParticlePrefab("SteamParticle",
                smoke2Tex, tilesX: 8, tilesY: 8,
                labelString: null, labelCfg: null,       // NO Labeling — nuisance
                color: new Color(0.9f, 0.9f, 0.9f, 0.4f),
                startSize: 0.8f, endSize: 2.5f,
                startLifetime: 3.5f, startSpeed: 0.6f,
                emissionRate: 20f, coneAngle: 6f);

            var sparksPrefab = MakeSparksParticlePrefab("SparksParticle");

            return new Prefabs
            {
                fire   = firePrefab,
                smoke  = smokePrefab,
                steam  = steamPrefab,
                sparks = sparksPrefab
            };
        }

        static GameObject MakeParticlePrefab(string name, Texture2D flipTex,
            int tilesX, int tilesY,
            string labelString, IdLabelConfig labelCfg,
            Color color, float startSize, float endSize,
            float startLifetime, float startSpeed,
            float emissionRate, float coneAngle)
        {
            var path = $"{PrefabDir}/{name}.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing;

            var go = new GameObject(name);
            var ps = go.AddComponent<ParticleSystem>();

            // ── Main module ──
            var main = ps.main;
            main.duration        = 5f;
            main.loop            = true;
            main.startLifetime   = new ParticleSystem.MinMaxCurve(startLifetime);
            main.startSpeed      = new ParticleSystem.MinMaxCurve(startSpeed * 0.5f, startSpeed * 2f);
            main.startSize       = new ParticleSystem.MinMaxCurve(startSize, endSize);
            main.gravityModifier = new ParticleSystem.MinMaxCurve(0f);
            main.startColor      = new ParticleSystem.MinMaxGradient(color);
            main.maxParticles    = 200;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            // ── Emission module ──
            var emission = ps.emission;
            emission.rateOverTime = new ParticleSystem.MinMaxCurve(emissionRate);

            // ── Shape module ──
            var shape = ps.shape;
            shape.enabled     = true;
            shape.shapeType   = ParticleSystemShapeType.Cone;
            shape.angle       = coneAngle;
            shape.radius      = 0.3f;

            // ── Renderer module ──
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;

            // Create a material for this prefab with the flipbook texture
            if (flipTex != null)
            {
                var matPath  = $"Assets/Materials/Mat_{name}.mat";
                var existing2 = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                Material mat;
                if (existing2 != null)
                {
                    mat = existing2;
                }
                else
                {
                    var shader = Shader.Find("HDRP/Unlit")
                               ?? Shader.Find("Particles/Standard Unlit")
                               ?? Shader.Find("Standard");
                    mat = new Material(shader) { name = $"Mat_{name}" };
                    mat.SetTexture("_BaseMap", flipTex);
                    mat.SetTexture("_MainTex",  flipTex);    // legacy fallback
                    mat.SetFloat("_Surface", 1f);            // transparent
                    mat.SetFloat("_Blend", 0f);              // alpha
                    mat.renderQueue = 3000;
                    AssetDatabase.CreateAsset(mat, matPath);
                }
                renderer.sharedMaterial = mat;
            }

            // ── Texture Sheet Animation ──
            var texSheet = ps.textureSheetAnimation;
            texSheet.enabled       = true;
            texSheet.mode          = ParticleSystemAnimationMode.Grid;
            texSheet.numTilesX     = tilesX;
            texSheet.numTilesY     = tilesY;
            texSheet.animation     = ParticleSystemAnimationType.WholeSheet;
            texSheet.frameOverTime = new ParticleSystem.MinMaxCurve(
                1f,
                new AnimationCurve(
                    new Keyframe(0f, 0f),
                    new Keyframe(1f, 1f)));
            texSheet.startFrame = new ParticleSystem.MinMaxCurve(0f, 1f);

            // ── Labeling component (fire and smoke only) ──
            if (labelString != null && labelCfg != null)
            {
                var labeling = go.AddComponent<Labeling>();
                labeling.labels.Add(labelString);
            }

            // Save as prefab
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            UnityEngine.Object.DestroyImmediate(go);
            Debug.Log($"[BuildScene] Created prefab: {path}  (Labeling: {labelString ?? "none"})");
            return prefab;
        }

        static GameObject MakeSparksParticlePrefab(string name)
        {
            var path = $"{PrefabDir}/{name}.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing;

            var go = new GameObject(name);
            var ps = go.AddComponent<ParticleSystem>();

            var main = ps.main;
            main.duration      = 2f;
            main.loop          = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.2f, 0.6f);
            main.startSpeed    = new ParticleSystem.MinMaxCurve(2f, 8f);
            main.startSize     = new ParticleSystem.MinMaxCurve(0.03f, 0.12f);
            main.startColor    = new ParticleSystem.MinMaxGradient(
                new Color(1f, 0.9f, 0.3f), new Color(1f, 1f, 1f));
            main.gravityModifier = new ParticleSystem.MinMaxCurve(0.8f);

            var emission = ps.emission;
            emission.rateOverTime = new ParticleSystem.MinMaxCurve(100f);

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Hemisphere;
            shape.radius    = 0.1f;

            // No Labeling component — nuisance only

            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            UnityEngine.Object.DestroyImmediate(go);
            Debug.Log($"[BuildScene] Created sparks prefab (no Labeling): {path}");
            return prefab;
        }

        // ── step 8: build and save the scene ──────────────────────────────────
        static void BuildAndSaveScene(IdLabelConfig labelCfg, Material skyboxMat,
                                      Mats mats, Prefabs prefabs)
        {
            var scene = EditorSceneManager.NewScene(
                NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Set skybox
            RenderSettings.skybox = skyboxMat;
            RenderSettings.ambientMode = AmbientMode.Skybox;

            // ── Floor ──────────────────────────────────────────────────────────
            // Unity Plane default = 10x10 at scale 1 → scale (2,1,3) = 20x30 m
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "Floor";
            floor.transform.localScale = new Vector3(2f, 1f, 3f);
            ApplyMat(floor, mats.floor);

            // ── Walls ─────────────────────────────────────────────────────────
            // Factory interior: 20 m x 30 m, 4 m high
            CreateWall("Wall_North", new Vector3(  0, 2,  15), new Vector3(20, 4, 0.3f), mats.wall);
            CreateWall("Wall_South", new Vector3(  0, 2, -15), new Vector3(20, 4, 0.3f), mats.wall);
            CreateWall("Wall_East",  new Vector3( 10, 2,   0), new Vector3(0.3f, 4, 30), mats.wall);
            CreateWall("Wall_West",  new Vector3(-10, 2,   0), new Vector3(0.3f, 4, 30), mats.wall);

            // Ceiling
            var ceil = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ceil.name = "Ceiling";
            ceil.transform.position   = new Vector3(0, 4, 0);
            ceil.transform.localScale = new Vector3(20, 0.2f, 30);
            ApplyMat(ceil, mats.metal);
            // disable ceiling mesh renderer so it doesn't block view
            ceil.GetComponent<MeshRenderer>().enabled = false;

            // ── Props ─────────────────────────────────────────────────────────
            PlaceProp("machine.fbx",             new Vector3( 7, 0, -3), 0f);
            PlaceProp("machine-fortified.fbx",   new Vector3(-3, 0,  5), 90f);
            PlaceProp("machine-bed.fbx",          new Vector3( 5, 0,  2), 180f);
            PlaceProp("conveyor-long.fbx",        new Vector3( 0, 0, -5), 0f);
            PlaceProp("conveyor-long-sides.fbx",  new Vector3( 0, 0, -7), 0f);
            PlaceProp("hopper-square.fbx",        new Vector3(-5, 0,-10), 45f);
            PlaceProp("hopper-round.fbx",         new Vector3( 4, 0,-11), 0f);
            PlaceProp("screen-panel-flat.fbx",    new Vector3(-8, 0, 10), 180f);
            PlaceProp("screen-panel-wide.fbx",    new Vector3(-6, 0, 10), 180f);
            PlaceProp("structure-tall.fbx",       new Vector3(-7, 0,  2), 0f);
            PlaceProp("robot-arm-a.fbx",          new Vector3( 3, 0, 12), 270f);
            // pallet-like boxes stacked near ignition point
            PlaceProp("box-large.fbx",            new Vector3( 6, 0,  8), 0f);
            PlaceProp("box-large.fbx",            new Vector3( 6.8f, 0, 8), 15f);
            PlaceProp("box-small.fbx",            new Vector3( 6, 1, 8), 0f);

            // ── 8 × IgnitionPointTag ──────────────────────────────────────────
            // All at floor level (Y = 0).  FirePlacementRandomizer uses world position
            // directly — the fire prefab is repositioned at runtime.
            var ignPts = new (string name, Vector3 pos)[]
            {
                ("IgnitionPoint_ElecPanel",  new Vector3(-8f,  0f,  10f)),
                ("IgnitionPoint_PalletStack",new Vector3( 6f,  0f,   8f)),
                ("IgnitionPoint_Conveyor",   new Vector3( 0f,  0f,  -6f)),
                ("IgnitionPoint_WasteBin",   new Vector3(-5f,  0f, -10f)),
                ("IgnitionPoint_Machine1",   new Vector3( 7f,  0f,  -3f)),
                ("IgnitionPoint_Machine2",   new Vector3(-3f,  0f,   5f)),
                ("IgnitionPoint_RobotArm",   new Vector3( 3f,  0f,  12f)),
                ("IgnitionPoint_Structure",  new Vector3(-7f,  0f,   2f)),
            };
            foreach (var (n, p) in ignPts)
            {
                var go = new GameObject(n);
                go.transform.position = p;
                go.AddComponent<IgnitionPointTag>();
            }

            // ── 6 × CctvMountTag — at FLOOR LEVEL (Y ≈ 0) ───────────────────
            // The CctvCameraRandomizer adds 4–5 m height at runtime.
            // Mounts authored at wall height would produce cameras at 8–10 m.
            var mounts = new (string name, Vector3 pos, float yaw)[]
            {
                ("CctvMount_NW", new Vector3(-9f, 0f,  12f), 135f),  // faces SE
                ("CctvMount_NE", new Vector3( 9f, 0f,  12f), 225f),  // faces SW
                ("CctvMount_SW", new Vector3(-9f, 0f, -12f),  45f),  // faces NE
                ("CctvMount_SE", new Vector3( 9f, 0f, -12f), 315f),  // faces NW
                ("CctvMount_MW", new Vector3(-9f, 0f,   0f),  90f),  // faces E
                ("CctvMount_ME", new Vector3( 9f, 0f,   0f), 270f),  // faces W
            };
            foreach (var (n, p, yaw) in mounts)
            {
                var go = new GameObject(n);
                go.transform.position = p;
                go.transform.rotation = Quaternion.Euler(0, yaw, 0);
                go.AddComponent<CctvMountTag>();
                if (p.y > 0.5f)
                    Debug.LogWarning($"[BuildScene] CctvMount '{n}' has Y={p.y} > 0.5 m — " +
                        "camera will be placed at 4–5 m above this, reaching 4.5–9.5 m. " +
                        "Mounts should be authored at floor level (Y ≈ 0).");
            }

            // ── 8 × CeilingLightTag + Light ───────────────────────────────────
            int lIdx = 0;
            for (int row = 0; row < 2; row++)
            for (int col = 0; col < 4; col++)
            {
                var go = new GameObject($"CeilingLight_{lIdx++}");
                go.transform.position = new Vector3(
                    -7.5f + col * 5f,
                    5.5f,
                    -11f + row * 22f);
                var light = go.AddComponent<Light>();
                light.type        = LightType.Point;
                light.intensity   = 3f;
                light.range       = 12f;
                light.color       = new Color(1f, 0.95f, 0.85f);
                light.useColorTemperature = true;
                light.colorTemperature    = 4000f;
                go.AddComponent<CeilingLightTag>();
            }

            // ── Nuisance lights (no Labeling, NuisanceRandomizer controls these) ──
            var beaconGo = new GameObject("BeaconLight");
            beaconGo.transform.position = new Vector3(2f, 0.5f, -8f);
            var beaconLight = beaconGo.AddComponent<Light>();
            beaconLight.type      = LightType.Point;
            beaconLight.color     = new Color(1f, 0.45f, 0f);
            beaconLight.range     = 5f;
            beaconLight.intensity = 5f;
            beaconLight.enabled   = false;   // NuisanceRandomizer activates it

            var forkGo = new GameObject("ForkLiftLight");
            forkGo.transform.position = new Vector3(0f, 0.3f, 0f);
            var forkLight = forkGo.AddComponent<Light>();
            forkLight.type             = LightType.Spot;
            forkLight.spotAngle        = 30f;
            forkLight.range            = 20f;
            forkLight.intensity        = 8f;
            forkLight.color            = new Color(1f, 0.95f, 0.7f);
            forkLight.enabled          = false;   // NuisanceRandomizer activates it

            // ── Main Camera with PerceptionCamera ─────────────────────────────
            var camGo = new GameObject("MainCamera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView  = 54f;    // CctvCameraRandomizer enforces this in OnScenarioStart too
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane  = 100f;
            camGo.transform.position = new Vector3(0, 2, -14);
            camGo.transform.rotation = Quaternion.Euler(20, 0, 0);
            // Diagnostic: logs HDRP activity and endCameraRendering callback count.
            // Remove after root cause of 0-capture issue is confirmed.
            camGo.AddComponent<CaptureDebugger>();

            var percCam = camGo.AddComponent<PerceptionCamera>();
            // alphaThreshold intentionally NOT set — left at PerceptionCamera default (0.1)
            // so the researcher can adjust it in Inspector for the arm-9 ablation.
            percCam.captureRgbImages   = true;
            percCam.showVisualizations = false;  // must be false in batchmode standalone

            var bbox2d = new BoundingBox2DLabeler(labelCfg);
            percCam.AddLabeler(bbox2d);

            var instSeg = new InstanceSegmentationLabeler(labelCfg);
            percCam.AddLabeler(instSeg);

            // Mark dirty so labeler list is serialised
            EditorUtility.SetDirty(percCam);

            // ── FixedLengthScenario on Camera ─────────────────────────────────
            var scenario = camGo.AddComponent<FixedLengthScenario>();
            scenario.constants.iterationCount = 200;    // pilot; set to 8000 for full run
            scenario.framesPerIteration       = 1;

            // Add randomizers with prefab / reference assignments
            var fireRand = new FirePlacementRandomizer();
            fireRand.firePrefab   = prefabs.fire;
            fireRand.smokePrefab  = prefabs.smoke;
            fireRand.scaleMin     = 0.5f;
            fireRand.scaleMax     = 2.0f;
            fireRand.emissionMin  = 15f;
            fireRand.emissionMax  = 100f;
            scenario.AddRandomizer(fireRand);

            var lightRand = new LightingRandomizer();
            lightRand.skyboxMaterial = skyboxMat;
            lightRand.hdriTextures   = LoadHdriTextures();
            lightRand.exposureMin    = -1.5f;
            lightRand.exposureMax    =  0.5f;
            lightRand.intensityMin   =  0.2f;
            lightRand.intensityMax   =  5.0f;
            lightRand.tempMin        = 2800f;
            lightRand.tempMax        = 6500f;
            lightRand.onFraction     = 0.7f;
            scenario.AddRandomizer(lightRand);

            var cctvRand = new CctvCameraRandomizer();
            cctvRand.captureCamera = cam;
            cctvRand.heightMin     = 4.0f;
            cctvRand.heightMax     = 5.0f;
            cctvRand.tiltMin       = 15f;
            cctvRand.tiltMax       = 30f;
            cctvRand.yawJitter     = 10f;
            scenario.AddRandomizer(cctvRand);

            var nuisRand = new NuisanceRandomizer();
            nuisRand.steamPrefab              = prefabs.steam;
            nuisRand.sparksPrefab             = prefabs.sparks;
            nuisRand.beaconLight              = beaconLight;
            nuisRand.forkLiftLight            = forkLight;
            nuisRand.forkLiftZoneCentre       = new Vector3(0f, 0.5f, 0f);
            nuisRand.forkLiftZoneHalfExtents  = new Vector3(8f, 0f, 8f);
            // Disabled by default — fire mode is active.
            // For nuisance run: enable this, disable FirePlacementRandomizer.
            nuisRand.enabled = false;
            scenario.AddRandomizer(nuisRand);

            EditorUtility.SetDirty(camGo);

            // ── Directional light ─────────────────────────────────────────────
            var sunGo = new GameObject("Sun");
            var sun = sunGo.AddComponent<Light>();
            sun.type      = LightType.Directional;
            sun.intensity = 0.5f;
            sun.color     = Color.white;
            sunGo.transform.rotation = Quaternion.Euler(50, -30, 0);

            // ── Save scene ────────────────────────────────────────────────────
            EditorSceneManager.SaveScene(scene, ScenePath);
            int objCount = scene.rootCount;
            Debug.Log($"[BuildScene] Scene saved: {ScenePath}  root objects: {objCount}");
        }

        // ── helpers ───────────────────────────────────────────────────────────

        static void CreateWall(string name, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.position   = pos;
            go.transform.localScale = scale;
            ApplyMat(go, mat);
        }

        static void PlaceProp(string fbxName, Vector3 pos, float yaw)
        {
            var assetPath = $"Assets/Models/Factory/{fbxName}";
            var prefab    = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (prefab == null)
            {
                Debug.LogWarning($"[BuildScene] FBX not found (skipping): {assetPath}");
                return;
            }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.name = Path.GetFileNameWithoutExtension(fbxName);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0, yaw, 0);
        }

        static void ApplyMat(GameObject go, Material mat)
        {
            var r = go.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = mat;
        }

        static Texture[] LoadHdriTextures()
        {
            var hdrDir  = "Assets/Textures/PolyHaven/HDRI";
            var guids   = AssetDatabase.FindAssets("t:Texture", new[] { hdrDir });
            var list    = new List<Texture>();
            foreach (var g in guids)
            {
                var t = AssetDatabase.LoadAssetAtPath<Texture>(
                    AssetDatabase.GUIDToAssetPath(g));
                if (t != null) list.Add(t);
            }
            if (list.Count == 0)
                Debug.LogWarning("[BuildScene] No HDRI textures found — LightingRandomizer HDRI array will be empty.");
            return list.ToArray();
        }
    }
}
