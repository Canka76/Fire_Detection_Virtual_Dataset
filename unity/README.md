# Unity Synthetic-Data Generator — Setup and Capture Guide

> **GPU WARNING — read before opening Unity.**
> A training run may be using the GPU. Opening Unity in Play mode or triggering
> any rendering before the training run finishes will degrade both processes.
> Do every setup step in this guide while Unity is **in Edit mode** (not playing).
> Only press Play after you are told the GPU is free.

---

## 1. The Unity-version situation — what you must know first

### What is installed on this machine

**No Unity Editor is installed.** Unity Hub is present at
`C:\ProgramsCan\Unity Hub\`, but the Hub's editor registry
(`%AppData%\UnityHub\editors-v2.json`) contains a single stale entry pointing
to a path that does not exist on disk:

```
version : 6000.7.0a2 (Unity 6.7 Alpha)
path    : C:\ProgramsCan\Unity\Hub\Editor\6000.7.0a2\Editor\Unity.exe  ← MISSING
```

The `C:\ProgramsCan\Unity\Hub\Editor\` directory does not exist. Three other
Unity projects in this workspace (`Summer`, `ULUJAM26`, `RPG_Experience_VR`)
target **Unity 6000.0.71f1** (Unity 6 LTS stable); `milfoy-ui` targets the
alpha. Neither editor binary exists on disk. **You are starting from scratch.**

### What Perception needs

Unity Perception officially supports **Unity 2021.3 LTS** and **Unity 2022.3 LTS**.
The package is discontinued upstream (last release v1.0.0, Oct 2022); Unity 6
is untested and known to have breaking changes in some randomizers.

### Your three options, with realistic costs

| Option | What to do | Cost | Risk |
|---|---|---|---|
| **A — Install 2022.3 LTS (recommended)** | In Unity Hub: *Installs → Add → Archive*, select **2022.3.x LTS**, add "High Definition Render Pipeline" module. Download ≈ 1.4 GB, install time 15–30 min on a fast connection. | ~30 min one-time | Lowest: Perception 1.0.0 is tested here |
| **B — Try Perception on Unity 6000.0.71f1** | Install 6000.0.71f1 via Hub (same machine already has three projects on it). Perception's git `main` branch receives occasional Unity-6 patches; install via git URL and test on a 200-frame pilot first. | ~15 min | Medium: `BoundingBox2DLabeler` and `RandomizerTagManager` have known Unity-6 breakages in some builds; failure is *silent* (empty annotations) |
| **C — Hand-rolled labeller, no Perception** | Replace Perception with a ~180-line `OnPostRender` script that projects each `IgnitionPointTag` transform's bounding sphere into screen space and writes YOLO `.txt` directly. Works on any Unity version. See §6 below for the exact approach. | ~3 h coding + testing | Zero install risk; trades Perception's instance-seg labeler for a simpler box-only approximation |

**Unless Perception on Unity 6 is validated on a 200-frame pilot (annotation rate ≥ 95 %) before the full 8,000-frame render, use Option A.** Option B's risk is not "it crashes" — it is "it silently produces empty labels for 8,000 frames."

---

## 2. Install Unity 2022.3 LTS and set up the project

### 2.1 Install the editor

1. Open **Unity Hub** (start menu or `C:\ProgramsCan\Unity Hub\Unity Hub.exe`).
2. Click **Installs** in the left panel → **Install Editor** button.
3. Switch to the **Archive** tab, find **Unity 2022.3.x LTS** (pick the highest
   patch, e.g. 2022.3.56f1), click **Install**.
4. In the module picker, check **Windows Build Support (IL2CPP)** (required for
   standalone builds). You do NOT need Android, WebGL, or documentation.
   The base editor + Windows IL2CPP ≈ 1.4 GB download.
5. Wait for the installation to complete (progress shown in the Installs panel).

### 2.2 Open the project

1. In Unity Hub, click **Projects → Open → Add project from disk**.
2. Navigate to `H:\GitRepos\fire-dt-research\unity\` and click **Add Project**.
3. The Hub will warn the project has no `ProjectVersion.txt`. When prompted to
   select an editor, choose **2022.3.x LTS**.
4. Unity will create `ProjectSettings/ProjectVersion.txt` and import all assets.
   This takes 2–5 minutes on first open. Watch the progress bar at the bottom.

---

## 3. Configure HDRP

This project must use **High Definition Render Pipeline (HDRP)**. Perception
1.0 removed URP support (`CHANGELOG.md` line 96); `PerceptionCamera.Awake()`
calls `Application.Quit(-1)` unconditionally without `HDRP_PRESENT`
(`PerceptionCamera.cs:375`). HDRP or no labels — there is no other option.

1. Add `"com.unity.render-pipelines.high-definition": "14.0.11"` to
   `manifest.json` (not URP) — the swap is already done in
   `unity/Packages/manifest.json`.
2. After the first editor open, run
   **Window → Rendering → HDRP Wizard → Fix All** once.
3. The pre-existing `URPAsset.asset`, `URPRenderer.asset`, and
   `UniversalRenderPipelineGlobalSettings.asset` files are superseded by the
   HDRP assets the editor generates on first open — do not delete them
   manually, the editor handles them.

## 4. Install Unity Perception

### 4.1 Add the package

1. Go to **Window → Package Manager**.
2. Click the **+** button (top-left) → **Add package from git URL**.
3. Enter exactly:
   ```
   https://github.com/Unity-Technologies/com.unity.perception.git?path=/com.unity.perception#v1.0.0
   ```
4. Click **Add**. Unity downloads and compiles the package (1–2 minutes).
5. If Unity reports a Newtonsoft.Json dependency error, also add:
   ```
   com.unity.nuget.newtonsoft-json
   ```
   via **Add package by name** in the Package Manager.

### 4.2 Verify the install

Go to **Edit → Project Settings → Perception**. If the panel opens, the package
is installed. If the menu entry is missing, the package failed to compile — check
the Console for errors before proceeding.

---

## 5. Create the LabelingConfiguration asset

Perception needs a shared asset that maps prefab names to label strings.

1. Right-click in the **Project** window → **Create → Perception → Label Config →
   Id Label Config**.
2. Name it `FireSmokeLabelConfig` and save to `Assets/`.
3. Click **+** to add entries: add label `fire` and label `smoke`.
4. Leave numeric IDs at their defaults (0, 1).

---

## 6. Build the fire and smoke prefabs

You need two Shuriken-based prefabs: one for fire, one for smoke. Each must
carry a `Labeling` component referencing `FireSmokeLabelConfig`.

### 6.1 Fire prefab

1. **GameObject → Effects → Particle System**. Rename to `FireParticle`.
2. In the Particle System inspector:
   - **Main module**: Duration 5, Looping ✓, Start Lifetime 1–2, Start Speed 0.5–2,
     Start Size 0.5–1.5, Gravity 0.
   - **Emission**: Rate over Time = 50 (FirePlacementRandomizer overrides this).
   - **Shape**: Cone, Angle 10, Radius 0.3.
   - **Renderer**: set Material to a Particles/Standard Unlit material.
   - **Renderer → Render Mode**: Billboard.
   - **Texture Sheet Animation**: Enable, set **Tiles X = 16**, **Tiles Y = 4**
     (matches `Flame02_16x4.tga`). Assign `assets/unity-labs-flipbooks/Flame02/Flame02_16x4.tga`
     as the texture. Set **Animation = Whole Sheet**, **Frame over Time** = random.
3. Add a **Labeling** component (Add Component → Perception → Labeling).
4. Click **Add** in the Labeling inspector, choose `FireSmokeLabelConfig`,
   select label `fire`.
5. Drag `FireParticle` from the Hierarchy into `Assets/Prefabs/` to create
   `FireParticle.prefab`. Delete it from the Hierarchy.

### 6.2 Smoke prefab

Same steps as fire, with:
- Flipbook: `WispySmoke01_8x8.tga`, **Tiles X = 8**, **Tiles Y = 8**.
- Start Lifetime 3–6, Start Speed 0.2–0.5, Start Size 1–3.
- Label: `smoke`.
- Name: `SmokeParticle.prefab`.

### 6.3 Steam prefab (nuisance — NO Labeling)

Same procedure but:
- Flipbook: `WispySmoke01_8x8.tga` (or `WispySmoke02`), Tiles 8×8.
- Renderer material: white unlit, no emissive.
- **Do NOT add a Labeling component.**
- Name: `SteamParticle.prefab`.

### 6.4 Sparks prefab (nuisance — NO Labeling)

- **Shape**: Hemisphere, Radius 0.1.
- Start Speed 2–8, Start Lifetime 0.2–0.5, Start Size 0.05–0.2.
- Renderer material: a bright white/yellow unlit material.
- **Do NOT add a Labeling component.**
- Name: `SparksParticle.prefab`.

---

## 7. Build the IndustrialFire scene

Create a new HDRP scene: **File → New Scene → Basic (HDRP)**. Save as
`Assets/Scenes/IndustrialFire.unity`.

### 7.1 Factory floor layout

1. Import the Kenney factory-kit FBX models: drag the `assets/kenney/factory-kit/`
   folder into `Assets/Models/` in the Project window (or use
   **Assets → Import Package → Custom Package** if you have a `.unitypackage`).
2. Build a floor: use a Plane or Quad scaled to roughly 20×30 m. Assign the
   `concrete_floor_worn_001` PBR material (Poly Haven — `assets/polyhaven/textures/`).
3. Add walls: Kenney `wall_straight.fbx` tiled around the perimeter.
4. Populate the interior with Kenney kit pieces. The scene needs
   **~8 IgnitionPoint anchors** at plausible fire-start locations; place them near:
   - An electrical panel (use `panel.fbx` or similar)
   - A pallet stack (use `pallet.fbx` × 3–4)
   - A conveyor motor (use `conveyor.fbx`)
   - A waste bin (use `barrel.fbx`)
   - A machine housing (use `machine.fbx` or `generator.fbx`)
   For each, create an empty **GameObject → Create Empty**, name it
   `IgnitionPoint_ElecPanel` (etc.), position it at floor level touching the
   object, and add the **FireDT/Ignition Point Tag** component.
5. Add **~6 CctvMount anchors**: empty GameObjects on the walls at 4–5 m height,
   facing inward. Add the **FireDT/CCTV Mount Tag** component.
6. Add **~8 ceiling lights**: use a **Spot Light** or **Point Light** at the
   ceiling for each. Add the **FireDT/Ceiling Light Tag** component to each.

### 7.2 Skybox (HDRI)

1. Create a new material: **Assets → Create → Material**. Name `HdriSkybox`.
2. Shader: **Skybox → Panoramic**.
3. Assign `empty_warehouse_01_2k.hdr` as the texture (you can swap at runtime —
   LightingRandomizer picks from all four).
4. **Window → Rendering → Lighting → Environment tab** → drag `HdriSkybox`
   into **Skybox Material**.

### 7.3 Nuisance lights

For the nuisance scenario, add two extra lights to the scene:
- An orange **Point Light** named `BeaconLight` (colour orange, range 5 m).
- A yellow **Spot Light** named `ForkLiftLight` (angle 30°, range 20 m), positioned
  near the floor centre.
Both remain off during fire captures; NuisanceRandomizer activates them.

---

## 8. Set up the Perception Scenario

### 8.1 Add a Perception Camera

1. Select the main Camera in the Hierarchy.
2. **Add Component → Perception → Perception Camera**.
3. **Add Component → Perception → Labelers → Bounding Box 2D Labeler**.
   Set its Label Config to `FireSmokeLabelConfig`.
4. Set `alphaThreshold` = 0.1 (note: §5.2 of `notes/00-recommendations.md`
   explains why this threshold is an analysed threat to validity; record it).
5. Set **Camera Resolution** to **1280 × 720** in the Game window
   (Window → Layouts; or set via the PerceptionCamera's Output settings).
6. Set Camera **Field of View** to 54° (vertical). The CctvCameraRandomizer
   enforces this in `OnScenarioStart`, but set it now as the default too.

### 8.2 Add the Fixed-Length Scenario

1. **Add Component → Perception → Fixed Length Scenario** on the Camera (or
   on a separate empty GameObject).
2. Set **Total Iterations** to **200** for the pilot run (increase to 8,000 for
   the full render).
3. Set **Frames per Iteration** to **1**.

### 8.3 Add randomizers (fire mode)

In the Fixed Length Scenario inspector, click **Add Randomizer** and add:
1. **FireDT/Fire Placement Randomizer**
   - Assign `FireParticle.prefab` → Fire Prefab
   - Assign `SmokeParticle.prefab` → Smoke Prefab
2. **FireDT/Lighting Randomizer**
   - Assign the 4 `.hdr` files from `assets/polyhaven/hdri/` to HDRI Textures
   - Assign the `HdriSkybox` material to Skybox Material
3. **FireDT/CCTV Camera Randomizer**
   - Assign the main Camera to Capture Camera
4. **Perception/Texture Randomizer** (stock — from Perception package)
5. **Perception/Hue Offset Randomizer** (stock — from Perception package)

### 8.4 Nuisance mode (separate run)

For the ~1,000 nuisance frames:
1. **Disable** Fire Placement Randomizer (uncheck the enabled box in its header).
2. **Enable** FireDT/Nuisance Randomizer.
   - Assign `SteamParticle.prefab` → Steam Prefab
   - Assign `SparksParticle.prefab` → Sparks Prefab
   - Assign `BeaconLight` → Beacon Light
   - Assign `ForkLiftLight` → Fork Lift Light
3. Set Scenario **Total Iterations** to 1,000.
4. Run (see §9) — output images will have empty SOLO annotations because no
   Labeling components are present on the nuisance GameObjects.

---

## 9. Run a pilot capture — GPU must be free first

> **Stop here until you are told the training run is finished and the GPU is free.**

1. In Unity, make sure the Game window is set to **1280 × 720** resolution.
2. Press **Play**. Unity begins iterating the scenario.
3. Output is written to the platform's persistent data path:
   - Windows: `C:\Users\Win11\AppData\LocalLow\DefaultCompany\<ProjectName>\`
   - Within that: `PerceptionOutput\<timestamp>\Dataset<uuid>\`
   - The `<company>`/`<product>` segments and the `Dataset<uuid>` suffix
     differ per machine and per run — do not guess them. Resolve the exact
     path from the Console log line emitted by `DatasetCapture` at scenario
     start (search for `Dataset will be generated` or `Perception dataset`),
     and record the resolved path here once the pilot has run:
     `<RESOLVED PATH — fill in after first pilot run>`.
4. After the pilot (200 frames) completes, the scenario ends and Unity stops
   playing automatically.
5. **Pilot validation (run before the full 8,000-frame render):**
   ```
   python scripts/solo_to_yolo.py --input <PerceptionOutput path> --output datasets/pilot/
   ```
   The script asserts that ≥ 95 % of fire-mode frames contain at least one
   bounding box. If the assertion fails, the Labeling component is misconfigured
   or VFX Graph has crept in — do not proceed to 8,000 frames.

---

## 10. Flipbook reference (Texture Sheet Animation settings)

| Prefab | TGA file | Tiles X | Tiles Y | Frames |
|---|---|---|---|---|
| Fire | `Flame02_16x4.tga` | 16 | 4 | 64 |
| Smoke | `WispySmoke01_8x8.tga` | 8 | 8 | 64 |
| Steam | `WispySmoke02_8x8.tga` | 8 | 8 | 64 |
| Sparks | — (no sheet, just particles) | — | — | — |

---

## 11. What is not automated

This guide is entirely manual. The following cannot be automated without a
command-line Unity batch mode (which requires an Editor installation first):

- Scene `.unity` file creation (must be done in the Unity Editor)
- Prefab creation and Labeling component attachment
- Asset import and material assignment
- Package installation

If a Dockerfile or batch-mode headless render is set up later, the equivalent
Unity batch command would be:
```
Unity.exe -batchmode -nographics -projectPath H:\GitRepos\fire-dt-research\unity \
  -executeMethod FireDT.BatchCapture.RunFireCapture -logFile capture.log -quit
```
This requires a static `BatchCapture.RunFireCapture()` Editor method (not yet
written) that starts the scenario and waits for completion. Write it only if
interactive capture proves impractical.

---

## 12. Known issues and verification status

| Issue | Status |
|---|---|
| None of the scripts have been compiled | **Unverified** — no Unity Editor was available to compile. Code has been reviewed against Perception's public source (`Randomizer.cs`, `RandomizerTag.cs`) for API correctness. |
| Annotation rate on Unity 6 | **Unknown** — the Perception pipeline on Unity 6 has not been tested. Use 2022.3 LTS. |
| VFX Graph particle systems | **Forbidden** — `VisualEffectRenderer` is invisible to Perception's segmentation pass. All particle systems in this project use Shuriken (`ParticleSystem` component) only. |
| alpha threshold tightness | **Analysed, not measured** — see §5.2 of `notes/00-recommendations.md` and arm 9 of the experiment matrix. |
