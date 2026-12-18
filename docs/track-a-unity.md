# Track A — Synthetic generator brief (Can)

Paste this file into a fresh coding agent with no other context. It is
self-contained for Track A's scope.

---

## Project summary

This is a university research project measuring whether adding Unity-rendered
synthetic fire/smoke images to a fixed real training set (D-Fire, 2,000
images) improves YOLO detection accuracy on a real, held-out test set, and
whether synthetic nuisance frames (steam, sparks, strobes) reduce false alarms
on industrial scenes. Current state: β=0 baseline measured (mAP50=0.6233).
The Unity synthetic branch is blocked on the HDRP migration described below.

## Track A goal

Migrate the Unity project from URP to HDRP so Unity Perception 1.0.0-preview.1
compiles and labels correctly, run a 200-frame pilot that passes the ≥0.95
non-empty-label gate, then render 8,000 fire/smoke + 1,000 nuisance frames to
`data/synth/pool/`.

---

## Exclusive files (Track A writes; other tracks do not touch these)

- `unity/**` (all Unity project files)
- `scripts/solo_to_yolo.py`
- `scripts/fetch_assets.py`
- `assets/CREDITS.md`

---

## Why HDRP is now required

Unity Perception 1.0.0-preview.1 removed URP support. `PerceptionCamera.cs`
line 375 calls `CheckHdrp()` unconditionally from `Awake()`; the method body
is `#if !HDRP_PRESENT → Debug.LogError(...); Application.Quit(-1); #endif`.
The package CHANGELOG confirms "URP support removed." The Unity project
currently pins `com.unity.render-pipelines.universal: 14.0.11` in
`unity/Packages/manifest.json`. **The choice is HDRP or no labels.**

---

## Tasks (numbered — do in order; each gate must pass before the next task)

### Task 1 — Swap the render-pipeline package

**File:** `unity/Packages/manifest.json`

Replace:
```
"com.unity.render-pipelines.universal": "14.0.11"
```
with:
```
"com.unity.render-pipelines.high-definition": "14.0.11"
```
Keep every other entry intact, including:
- `"com.unity.modules.animation": "1.0.0"`
- `"com.unity.modules.imageconversion": "1.0.0"`
- `"com.unity.modules.particlesystem": "1.0.0"`

Each of those modules was added to fix a specific compile error; removing one
reintroduces it.

**Acceptance:** `python -m json.tool unity/Packages/manifest.json` exits 0
and `grep "render-pipelines" unity/Packages/manifest.json` shows only the
high-definition entry.

### Task 2 — Rewrite the pipeline setup in BuildScene.cs

**File:** `unity/Assets/Editor/BuildScene.cs`

Change `using UnityEngine.Rendering.Universal;` (line ~21) to
`using UnityEngine.Rendering.HighDefinition;`.

Rename constants at lines ~37-38:
- `HdrpAssetPath = "Assets/HDRPAsset.asset"` (drop the separate renderer-data
  asset path; HDRP has no equivalent of `UniversalRendererData`).

Replace `SetUpURP()` (~line 193) with `SetUpHDRP()` that creates an
`HDRenderPipelineAsset` via
`ScriptableObject.CreateInstance<HDRenderPipelineAsset>()`, assigns it to
`GraphicsSettings.defaultRenderPipeline` and `QualitySettings.renderPipeline`,
and saves it to `HdrpAssetPath` with `AssetDatabase.CreateAsset()`. Update
the call site at line ~58.

**GlobalSettings fallback:** If `HDRenderPipelineGlobalSettings.Ensure()` is
not accessible from an editor script in 14.0.11, do not force it from code.
Instead, after the first editor open, run
`Window → Rendering → HDRP Wizard → Fix All` once manually and commit the
generated `Assets/HDRPDefaultResources/` so neither Furkan nor Dina ever
repeats that manual step.

**Acceptance:** `python -m py_compile` is not applicable to C#, but the
Unity Editor console must show zero compile errors after the editor opens.

### Task 3 — Run HDRP Wizard after first editor open

1. Open Unity Editor 2022.3.56f1 on the project.
2. Go to `Window → Rendering → HDRP Wizard`.
3. Click **Fix All**.
4. Commit the generated assets (typically `Assets/HDRPDefaultResources/`).

This step is required once only. Committing the generated assets means
Furkan and Dina never need to repeat it on their machines.

**Acceptance:** The HDRP Wizard "Fix All" button is greyed out / all items
green after the step completes.

### Task 4 — Convert materials to HDRP

Kenney and Poly Haven materials were authored for URP/built-in and render
magenta under HDRP.

Go to `Edit → Rendering → Materials → Convert All Built-in Materials to HDRP`.
(Confirm the exact menu path in your installed 2022.3.56f1 editor; the path
above is the standard one for 14.x.)

**Acceptance:** No magenta or pink objects visible in the scene when Play mode
is entered. If the upgrader leaves any material unusable, assign an HDRP/Lit
material directly in `BuildScene.cs` using the Poly Haven/AmbientCG texture
maps (the maps are pipeline-independent; only the material assets are not).

### Task 5 — Check BatchCapture.cs for URP references

**File:** `unity/Assets/Editor/BatchCapture.cs` (~134 lines)

Inspect every `using` statement and every API call for URP-specific
references (`UniversalRenderPipeline`, `UniversalRenderPipelineAsset`,
`UniversalAdditionalCameraData`, etc.). Replace any found with the HDRP
equivalents. If none are present, record "no URP references found in
BatchCapture.cs" in the commit message.

### Task 6 — Build scene in batch mode

The batch-mode build command is in `unity/README.md`. Run it and check the
Editor log for compile errors. Fix any errors before proceeding.

### Task 7 — Run the 200-frame pilot

Use `BuildAndCapture` — it builds a temporary standalone player and runs it.
The editor's play mode in `-batchmode` does not render frames; the standalone
player does.

```
Unity.exe -batchmode -quit \
  -projectPath H:\GitRepos\fire-dt-research\unity \
  -executeMethod FireDT.BuildAndCapture.BuildAndRunFireCapture \
  -logFile H:\GitRepos\fire-dt-research\unity_pilot.log
```

SOLO output: `C:\Users\<username>\AppData\LocalLow\FireDT\FireDT\solo\`
Confirm from the player log (search `"Dataset will be generated"`).
**Record the resolved path in `unity/README.md`.**

Run conversion:

```
python scripts/solo_to_yolo.py \
  --solo-dir "C:\Users\<username>\AppData\LocalLow\FireDT\FireDT\solo" \
  --out-dir data/synth/pilot \
  --class-map "smoke=0,fire=1" \
  --min-nonempty 0.95
```


**Acceptance gate (must pass before Task 8):**
```
# 1. Expect 200 label files
ls data/synth/pilot/labels | wc -l

# 2. Only class IDs 0 and 1
awk '{print $1}' data/synth/pilot/labels/*.txt | sort | uniq -c

# 3. All box coordinates in valid range (must print nothing)
awk '{if($2<0||$2>1||$3<0||$3>1||$4<=0||$5<=0) print FILENAME": "$0}' \
    data/synth/pilot/labels/*.txt | head
```
Check 1 must return 200. Check 2 must show only 0 and 1. Check 3 must print
nothing. The `--min-nonempty 0.95` flag also fires inside `solo_to_yolo.py`
itself — a gate failure there must be diagnosed and fixed, never relaxed.

**Hardware note — HDRP on a GTX 1650 (4 GB VRAM):** HDRP is heavier than
URP. If the 1280×720 offline render exceeds VRAM, reduce render resolution
and record the value used. The resolution is a recorded parameter; do not
switch render pipeline again.

**VFX Graph — do not use:** fire and smoke are Shuriken `ParticleSystem`
components with `Labeling` components. VFX Graph output is invisible to
Perception's segmentation pass and silently produces zero labels. A code
comment in `FirePlacementRandomizer.cs` states this. If the pilot fails the
0.95 gate, check that VFX Graph has not been introduced anywhere.

**Mount/ignition-point co-visibility — already fixed, verify it stays fixed:**
`CctvCameraRandomizer` and `FirePlacementRandomizer` used to pick a camera
mount and a fire ignition point independently and uniformly at random. With
only a partial visibility relation between the ~6 mounts and ~8 ignition
points (`CaptureSceneValidator` only guarantees every mount sees >=1 point
and every point is seen by >=1 mount, not an all-pairs relation), this
produced empty-label frames whenever the random pair was mutually invisible
— measured at 85.1% non-empty (201-frame pilot, 2026-12-18), well under the
0.95 gate. Root cause and fix are written up in
`fire-visibility-gate-failure.md`. The fix: `VisibilityGraph` (shared,
non-editor-only) computes which mounts see which ignition points once per
scenario; `CctvCameraRandomizer` now samples its mount only from the set
visible to whichever ignition point `FirePlacementRandomizer` already chose
that iteration, and `BatchCapture` now aborts the run if
`CaptureSceneValidator` reports any error instead of only warning. If the
pilot ever fails the 0.95 gate again, check this coupling first, not just
the VFX Graph trap above.

**Follow-up (2026-12-18): the coupling fix alone wasn't enough.** Re-running
the pilot after the fix above only got non-empty frames to 91.5% (184/201),
not 95%. The remaining empty frames clustered on exactly 2 of 7 mounts — the
2 with `frustumFar: 40` (double the usual 18–20), i.e. mounts whose range had
already been widened per the `frustumFar` tooltip's documented workaround
for "a mount that's correctly aimed but simply far from its target."
`VisibilityGraph`'s check originally tested only one *averaged* camera pose
(midpoint height/tilt) per mount; for a mount with an inflated `frustumFar`,
an ignition point near the edge of its very wide cone can pass that single
averaged-pose test while most of `CctvCameraRandomizer`'s actual randomized
height/tilt/yaw draws for that mount point the camera somewhere else
entirely — confirmed by the captured frames: totally unrelated parts of the
scene, zero labeled pixels, not a "fire slightly out of frame" near-miss.
Fixed by testing visibility at every corner of the actual randomized pose
envelope (`CctvMountTag.GetEffectivePoseRange` /
`VisibilityGraph.IsVisible`), not just the midpoint. This is strictly
stricter: if `Validate Capture Scene` now reports either of those 2 mounts
"sees 0 ignition points," that's real — it means their height/tilt range (or
position) needs to change, a `frustumFar` bump alone cannot fix it.

### Task 8 — Render the full pool (only after Task 7 gate passes)

1. Set Scenario Total Iterations = 8,000 for fire/smoke mode.
2. Run. Record **actual frames per second** (measure wall clock vs frame
   count; the project budget rests on an unmeasured 2–5 fps estimate).
3. Record the `alphaThreshold` value actually used (planned value is 0.1 per
   `unity/README.md` §8.1 — confirm it was not changed).
4. Output must land in `data/synth/pool/{images,labels}/`.
5. Set Total Iterations = 1,000, enable Nuisance Randomizer, disable Fire
   Placement Randomizer. Run nuisance frames. These produce empty `.txt` label
   files by design (nuisance objects carry no `Labeling` component).

**Acceptance:** `data/synth/pool/images/` has ≥9,000 files; every image has
a matching `.txt` label file; running `solo_to_yolo.py` over the pool with
`--min-nonempty 0.95` passes (the nuisance frames do not count toward the
non-empty ratio because they are excluded from that check by design).

---

## Invariants you must not break

- `imgsz=512`, `batch=16`, `epochs=100`, `patience=20`
- `optimizer=AdamW`, `lr0=0.001667`, `momentum=0.9`
- Class order: **0 = smoke, 1 = fire**

Your immediate invariant: **`--min-nonempty 0.95`** in `solo_to_yolo.py`
stays at 0.95. A failing gate means the labelling pipeline is broken, not
that the threshold is wrong.

---

## Interface you deliver (A → B)

You deliver `data/synth/pool/{images,labels}/` to Track B. See
`docs/team-split.md` Interface 1 for the exact format. Summary:
- `data/synth/pool/images/` — PNG frames
- `data/synth/pool/labels/` — YOLO `.txt`, one per frame, empty for nuisance
- Class 0=smoke, 1=fire; normalised `cx cy w h` in `[0,1]`
- Delivery: zip + `solo_to_yolo.py` console output showing non-empty ratio

---

## Branch

Work on `track-a-unity`. Merge to `master` by pull request.
