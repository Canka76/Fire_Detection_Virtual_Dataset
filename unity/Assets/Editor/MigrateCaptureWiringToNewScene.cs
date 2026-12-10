// MigrateCaptureWiringToNewScene.cs — one-click clone of the working
// capture machinery (FixedLengthScenario + PerceptionCamera + Camera +
// FirePlacementRandomizer/LightingRandomizer/CctvCameraRandomizer/
// NuisanceRandomizer) from the old IndustrialFire.unity into whatever scene
// is currently open (the new authored map).
//
// Everything lives on ONE GameObject ("MainCamera") in the old scene,
// including a self-referencing CctvCameraRandomizer.captureCamera field
// that points back at the same GameObject's Camera component — cloning it
// as a single unit via Object.Instantiate preserves that internal reference
// correctly with zero manual rewiring. firePrefab/smokePrefab/idLabelConfig
// references are asset GUIDs, unaffected by which scene the clone lands in.
//
// Source: Assets/Scenes/_OldSource/_OldIndustrialFireSource.unity — a
// restored copy of the git-committed old scene, opened additively, read,
// then closed and deleted. It is scratch; nothing here is meant to persist.
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Perception.Randomization.Scenarios;

namespace FireDT
{
    public static class MigrateCaptureWiringToNewScene
    {
        const string OldScenePath = "Assets/Scenes/_OldSource/_OldIndustrialFireSource.unity";
        const string SourceObjectName = "MainCamera";

        [MenuItem("Tools/Fire-DT/Migrate Capture Wiring Into Open Scene")]
        public static void Migrate()
        {
            var targetScene = EditorSceneManager.GetActiveScene();

            if (Object.FindFirstObjectByType<FixedLengthScenario>() != null)
            {
                Debug.LogError("[MigrateCaptureWiring] The open scene already has a " +
                    "FixedLengthScenario — aborting to avoid a duplicate. Remove the existing " +
                    "one first if you really want to replace it.");
                return;
            }

            if (!System.IO.File.Exists(OldScenePath))
            {
                Debug.LogError($"[MigrateCaptureWiring] {OldScenePath} not found. " +
                    "It should have been restored from git before this tool was added — ask for it again.");
                return;
            }

            var oldScene = EditorSceneManager.OpenScene(OldScenePath, OpenSceneMode.Additive);
            GameObject source = null;
            foreach (var root in oldScene.GetRootGameObjects())
            {
                if (root.name == SourceObjectName) { source = root; break; }
                var child = root.transform.Find(SourceObjectName);
                if (child != null) { source = child.gameObject; break; }
            }

            if (source == null)
            {
                Debug.LogError($"[MigrateCaptureWiring] Could not find '{SourceObjectName}' in {OldScenePath}.");
                EditorSceneManager.CloseScene(oldScene, true);
                return;
            }

            var clone = (GameObject)Object.Instantiate(source);
            clone.name = SourceObjectName;
            SceneManager.MoveGameObjectToScene(clone, targetScene);

            EditorSceneManager.CloseScene(oldScene, true);
            AssetDatabase.DeleteAsset(OldScenePath);
            AssetDatabase.DeleteAsset("Assets/Scenes/_OldSource");

            EditorSceneManager.MarkSceneDirty(targetScene);
            Selection.activeGameObject = clone;

            var scenarioOnClone = clone.GetComponent<FixedLengthScenario>();
            var cctv = scenarioOnClone?.randomizers.OfType<CctvCameraRandomizer>().FirstOrDefault();
            string poseNote = cctv != null
                ? $"heightMin={cctv.heightMin} heightMax={cctv.heightMax} tiltMin={cctv.tiltMin} tiltMax={cctv.tiltMax}"
                : "(CctvCameraRandomizer not found after clone — unexpected)";

            Debug.Log("[MigrateCaptureWiring] Cloned FixedLengthScenario + PerceptionCamera + " +
                "Camera + all 4 randomizers into the open scene as 'MainCamera'. " +
                "firePrefab/smokePrefab/idLabelConfig references are asset GUIDs and need no rewiring. " +
                $"NOTE: this instance's actual CCTV pose range is {poseNote} — if that differs from " +
                "4-5m/15-30 deg (the component's class defaults, used by the gizmos/validator/preview " +
                "tools built earlier), save this scene then flag it so those tools' hardcoded constants " +
                "get corrected to match.");
        }
    }
}
