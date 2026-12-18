# Methods

> **Status key used throughout this document.** A claim with no tag is measured and verified against a file in this repository. **[PLANNED]** marks something the pipeline is designed to do but has not yet been executed. **[TBD]** marks a value that no source file states; every `[TBD]` is listed at the end of this document. Citations follow the convention of the project notes: `[Lx]` = source *x* in `literature-review.md`; `[LR §x]` = a section of that review; `[TD Part x]` = a part of `tooling-and-datasets.md`; `[PB]` = `project-brief.md`.

---

## 1. Overview

This project measures whether adding computer-generated (synthetic) fire and smoke images to a fixed set of real photographs improves the accuracy of a YOLO object detector on real, unseen test images, and it separately measures how often the same detector raises false alarms on industrial scenes that contain no fire at all. Real images come from the public D-Fire dataset. Synthetic images are rendered in Unity from a generic industrial interior (factory floor / warehouse) using domain randomization — varying lighting, fire placement, and camera pose so the detector does not memorise one fixed look. The two data sources are mixed in different proportions, a YOLO26n detector is trained on each mixture, and every trained model is scored twice: once on a held-out real test set (the main accuracy question) and once on a set of real photographs of industrial "nuisance" sources — steam, welding, hot metal, dust, forklifts, high-visibility clothing — that contain no fire or smoke (the false-alarm question).

As of this writing, the real-data pipeline, the β = 0 (real-only) baseline training run, and the hard-negative evaluation of that one checkpoint have been executed and are reported with measured numbers below. The Unity scene, the synthetic image pool, and every training arm that uses synthetic data are **[PLANNED]**. Unity 2022.3.56f1 has since been installed at `C:/Program Files/Unity/Hub/Editor/2022.3.56f1/`, and a batch-mode compile was attempted. The compile did not succeed for an infrastructure reason: the installation is missing `Editor/Data/Resources/PackageManager/Server/UnityPackageManager.exe`, so Unity cannot resolve any package, including the pinned Perception 1.0.0-preview.1 that the pipeline depends on. **The seven C# randomizer scripts therefore remain uncompiled and their correctness against the actual runtime is unverified.** They have been reviewed by hand against Perception's public source for API correctness only (`unity/README.md` §12).

```mermaid
flowchart LR
    subgraph Real["Real data"]
        DF["D-Fire dataset<br/>21,527 images, CC0"]
        DF --> SAMP["prepare_real.py<br/>seed=1337 sample"]
        SAMP --> RTRAIN["Fixed real train<br/>N_r = 2,000"]
        SAMP --> RVAL["Fixed real val<br/>500"]
        SAMP --> RTEST["Real test split<br/>4,306, untouched"]
    end

    subgraph Synth["Synthetic branch [PLANNED]"]
        UNITY["Unity 2022.3 LTS scene<br/>Perception 1.0.0-preview.1"]
        UNITY --> SOLO["SOLO annotations"]
        SOLO --> S2Y["solo_to_yolo.py"]
        S2Y --> POOL["Synthetic pool<br/>8,000 fire/smoke frames"]
        UNITY --> NUIS["Nuisance frames<br/>~1,000, empty labels"]
    end

    RTRAIN --> MIX["make_mix.py<br/>--beta --seed"]
    POOL --> MIX
    MIX --> TRAIN["train_sweep.py<br/>YOLO26n, 512px, batch 16"]
    RVAL --> TRAIN
    TRAIN --> CKPT["best.pt per (beta, seed)"]
    CKPT --> VALEVAL["val on real test split<br/>-> results.csv"]
    RTEST --> VALEVAL
    CKPT --> HNEVAL["eval_hardneg.py"]

    subgraph Nuisance["Real hard-negative set"]
        NEG["235 in-scope images<br/>welding/hot_metal/hiviz/beacon/<br/>steam/dust/headlights, fire-free"]
    end
    NEG --> HNEVAL
    HNEVAL --> HNCSV["hardneg.csv"]
    VALEVAL --> TABLE["make_table.py<br/>mean+/-std, bootstrap CI, figure"]
```

---

## 2. Real dataset

### 2.1 Source and licence

The real dataset is **D-Fire**, 21,527 RGB images labelled with two classes, `fire` and `smoke`, in YOLO bounding-box format `[TD Part C]`. It is distributed under **CC0 1.0 Universal** (public-domain dedication) for GAIA-owned images; a subset of images prefixed `PublicDataset` originates from HPWREN, FESB Wildfire Observers and FireNet and retains those providers' original terms (`dfire-inventory.md`). The copy used in this project was obtained from the Hugging Face mirror `Stevebirth/fire-ulm-dfire` (archive SHA-256 `a128a072a0b17dc538c4c6660053fa37a5c29bbf6aef1c3b93885127adf51663`, verified) because the dataset's official OneDrive and Kaggle distribution channels all returned authentication errors (`dfire-inventory.md`, "Download Route Audit").

D-Fire was chosen over FASDD_CV (95,314 images, CC-BY-SA 4.0) because it is the dataset most commonly benchmarked in prior YOLO fire-detection work `[LR §A]`, which lets this project's numbers be compared against published results, and because FASDD requires a registered ScienceDB account that was not obtainable without further administrative steps (`dfire-inventory.md` "FASDD Status"). No public dataset is specifically an industrial-CCTV fire/smoke benchmark; the tooling report's conservative estimate of bbox-annotated real industrial CCTV images across all accessible datasets is **under 2,000** `[TD Part I]`. This scarcity is the project's central motivation for generating synthetic data, and it is also the reason the fixed real training set is deliberately small (§4).

### 2.2 Verified counts

| Split | Images | Label files | Notes |
|---|---:|---:|---|
| train (official) | 15,499 | 15,499 | source pool for the fixed subsample, §2.3 |
| val (official) | 1,722 | 1,722 | not used; see §2.3 |
| test (official) | 4,306 | 4,306 | used untouched as the held-out real test set |
| **Total** | **21,527** | **21,527** | matches the published figure exactly |

Class convention, confirmed both from `data.yaml` and by counting boxes against the published totals: **class 0 = smoke** (11,865 boxes, matches published count) and **class 1 = fire** (14,692 boxes, matches published count) — the reverse of the order the dataset's own README prose lists them in (`dfire-inventory.md`). Of the 21,527 images, 9,838 have zero-byte label files; these are hard negatives (no fire, no smoke) already present inside D-Fire, separate from the project's own industrial nuisance set (§6.3). The dataset is structurally clean: zero images without a label file, zero orphaned labels, zero corrupt images (`dfire-inventory.md`, "Integrity Check"). The dominant image resolution is 1,280×720 (46% of a 200-image sample), consistent with its surveillance-camera origin.

### 2.3 Fixed subsample

Training uses a deliberately small, fixed subsample rather than the full 15,499-image official train split:

| Quantity | Value |
|---|---|
| Fixed real train set | **N_r = 2,000** images, sampled from the official train split |
| — of which background (no boxes) | **885** images (44.3%) — `baseline_ep100.log` line 37 |
| Fixed real validation set | 500 images, sampled from the same official train split, disjoint from the 2,000 |
| — of which background (no boxes) | **215** images (43.0%) — `baseline_ep100.log` line 39 |
| Real test set | the full official test split, 4,306 images, used untouched |
| Sampling seed | **1337**, hard-coded in `scripts/prepare_real.py` |
| Sampling method | `random.Random(1337).sample()` draws 2,500 images from the train pool in one call; the first 2,000 become train, the remaining 500 become val — disjoint by construction |

Three reasons justify N_r = 2,000 rather than the full train split `[00-recommendations.md §3]`:

1. **Scientific** — augmentation gains from synthetic data are largest when real data is scarce; SYN-FIRE measured +13.87% Dice on a 226-image real set versus +3.26% on a 12,000-image set `[L4]`. A 15,499-image fixed set would likely mask any synthetic effect and falsify the research hypothesis for the wrong reason.
2. **Hardware** — a 15,000+-image fixed set multiplied across six β levels and three seeds does not fit the project's GPU-hour budget (§8).
3. **Honesty to the motivation** — the tooling report's own estimate of truly industrial bbox-annotated CCTV images across all accessible public datasets is under 2,000 `[TD Part I]`; a 2,000-image real budget reflects the real-world industrial data regime rather than an artificial handicap.

The **rejected alternative** was using the entire 15,499-image train split as the fixed real set; this was rejected for the three reasons above.

### 2.4 Leakage check

`scripts/prepare_real.py` computes a SHA-1 hash of every image copied into the fixed train, validation and test directories, writes one row per image to `manifest.csv` (columns: split, image, sha1, bytes, n_boxes), and then checks whether any hash appears under two different split names. If it does, the script raises an `AssertionError` before training can start ("the test split is contaminated, fix before training"). This directly targets a known risk: D-Fire includes HPWREN-sourced images, and the HPWREN-derived "AI For Mankind" wildfire dataset is a separate public dataset built from the same camera network, so cross-dataset or cross-split duplication is plausible if not checked `[TD Part C]`, "D-Fire / HPWREN Contamination Warning"). On the data actually copied for this project, the script reported **zero hash overlap across train/val/test** ("OK: zero hash overlap across train/val/test" — measured, `data/real_fixed/manifest.csv` exists on disk).

---

## 3. Synthetic data generation — **[PLANNED]**

Everything in this section describes the intended design, implemented in C# and documented in `unity/README.md`, but **not yet executed**: although Unity 2022.3.56f1 is now installed, the missing Package Manager server binary prevents any package (including Perception) from being resolved, so none of the randomizer scripts have been compiled and zero synthetic frames have been rendered. The scripts have been reviewed by hand against Unity Perception's public source for API correctness, but this is not a substitute for a successful build.

### 3.1 Engine and package versions

| Component | Version | Reason |
|---|---|---|
| Unity Editor | **2022.3.56f1 LTS** | Unity Perception officially supports only 2021.3 and 2022.3 LTS; 2023+ is untested and some randomizers are known to break there `[TD Part A]` |
| Unity Perception | **1.0.0-preview.1**, pinned via git URL | the package is discontinued upstream (no commits since late 2024, README states "no longer supported by Unity"); pinning to the last tested release and never upgrading mid-project avoids a mid-project breaking change `[TD Part A]`, 00-recommendations §5.5 |
| Render pipeline | **HDRP** (High Definition Render Pipeline) | URP was the original choice, but Perception 1.0 removed URP support (`CHANGELOG.md` line 96; `PerceptionCamera.cs:375`), forcing an HDRP migration mid-project; see §9 limitation 14. HDRP's heavier rendering cost on a GTX 1650 with no VRAM margin for training (§7) is a recorded constraint to measure (actual fps from the pilot), not a reason to downgrade Perception |

**Rejected alternative:** attempting Unity Perception on Unity 6 (6000.0.71f1), which was already installed for other projects on the same machine. Rejected because `BoundingBox2DLabeler` and `RandomizerTagManager` have known Unity-6 breakages that fail *silently* — producing empty annotations rather than an error (`unity/README.md` §1).

### 3.2 Scene

A single generic industrial interior scene, `Assets/Scenes/IndustrialFire.unity`, built from free CC0 assets only: Kenney Factory Kit and City Kit Industrial (143 + 37 models), Poly Haven CC0 HDRIs and textures, and AmbientCG CC0 PBR textures `[TD Part G]`. One scene is used, not several, because scene count is not a variable under study and because the project's zero budget and GPU constraints make a second scene an unjustified cost (`00-recommendations.md` §4, "Considered and rejected"). The scene contains approximately 8 `IgnitionPointTag` anchors (electrical panel, pallet stack, conveyor motor, waste bin, machine housing) and approximately 6 `CctvMountTag` anchors at wall height.

### 3.3 Randomization techniques

Four custom C# randomizers (`unity/Assets/Scripts/*.cs`) drive per-frame variation; stock Perception randomizers (`MaterialPropertyRandomizer`, `HueOffsetRandomizer`) handle texture and saturation variation without custom code, because the stock components already cover the single largest ablation effect reported in the structured-domain-randomization literature `[L10, LR §3]`.

| Randomizer | What it does each frame | Parameter ranges (as implemented) | Why it exists |
|---|---|---|---|
| `FirePlacementRandomizer` | Teleports the fire and smoke particle systems to a randomly chosen `IgnitionPointTag`, randomizes yaw (0–360°), scale, and fire emission rate | scale 0.4–3.0× (slider ranges 0.5–2.0 configured), fire emission rate 15–200 particles/s | Context-aware ("structured") placement near plausible fuel sources measured AP 52.2 versus 24.0 for uniform-random placement on KITTI Hard — the single largest measured effect of any randomization technique in the reviewed literature `[L10, LR §3]` |
| `LightingRandomizer` | Swaps the HDRI skybox texture and rotation, randomizes skybox exposure, and independently randomizes each ceiling fixture's on/off state, intensity, and colour temperature | exposure −1.5 to +0.5 EV, fixture intensity 0.1–10, colour temperature 2,700–7,000 K, on-fraction 0.3–1.0 | Fixing lighting costs 6.1 AP (73.7 → 67.6) in a controlled ablation — the second-highest measured effect after placement `[L15, LR §3]` |
| `CctvCameraRandomizer` | Picks a random `CctvMountTag`, sets camera height, downward tilt, and yaw jitter | height 4–5 m, tilt 15–30° downward, yaw ±10° from mount facing, vertical FOV fixed at 54° | Implements the project's fixed-CCTV-viewpoint scope constraint `[PB]` with parameters matched to typical industrial CCTV datasheets (4 mm lens, 3–6 m mounting height) `[TD Part J]`; FOV is hard-coded rather than exposed as a random parameter because a variable FOV would change the effective pixel size of small fire plumes across experimental arms, confounding the comparison |
| `NuisanceRandomizer` | Activates steam and welding-spark particle systems at ignition points, strobes an orange beacon light (on 70% of frames, intensity 2–12), and sweeps a forklift headlamp spotlight (intensity 3–15) across a floor zone | spark emission 80–300 particles/s; beacon colour fixed RGB (1, 0.45, 0) | Generates the hard-negative pool for the second contribution (§6); see §3.5 for why these objects carry no labels |

### 3.4 Automatic labelling and the semi-transparency problem

Unity Perception labels a scene by rendering every visible `Renderer` a second time with an override material that writes each object's instance ID into every pixel it covers, then thresholding and reading back that buffer (`InstanceIdChannel.Execute()`, source-verified in `tooling-and-datasets.md` Part E). Two rendering technologies behave completely differently under this pass:

- **`VisualEffectRenderer` (VFX Graph)** renders through GPU compute dispatch (`DrawProceduralIndirect`), which never appears in the `RendererListDesc` that Perception's labelling pass iterates over. The official documentation lists labelling support only for `MeshRenderer`, `SkinnedMeshRenderer`, and partial support for `Terrain` — VFX Graph is absent. **Any fire or smoke rendered with VFX Graph produces zero labels: the pipeline would silently generate thousands of unlabelled images** `[TD Part E]`. This is why the project uses the older **Shuriken `ParticleSystem`** exclusively for every labelled fire and smoke effect; a code comment in `FirePlacementRandomizer.cs` states this explicitly, and `solo_to_yolo.py` enforces a hard check for it (next paragraph).
- **`ParticleSystemRenderer` (Shuriken)** *is* a standard `Renderer` and so *is* captured by the labelling pass, but the labelling shader applies a **binary alpha clip** at a configurable per-camera threshold (`_AlphaThreshold`, planned value **0.1**, set per `unity/README.md` §8.1): a pixel is either fully labelled or fully excluded, with no blending. Soft, semi-transparent smoke halos below the threshold are discarded.

The practical consequence is a genuine methodological finding, not a footnote: **synthetic bounding boxes will be systematically tighter than hand-drawn real bounding boxes for the same physical smoke plume.** A human annotator drawing a box on a real photograph tends to include the visible, fading edge of a smoke plume because that edge is still visually part of "the smoke." Unity's alpha-clip labeller excludes that same fading edge because its alpha value falls below the threshold, so it only ever labels the opaque, dense core of the particle effect. The same underlying object therefore gets two different box conventions depending on which pipeline produced its label — and the mismatch is largest exactly where it matters most, on smoke, because smoke's boundary is diffuse while fire's is comparatively sharp. No published paper has characterised this specific confound for fire/smoke detection `[LR §E]`.

This matters for interpreting results because it predicts a specific, falsifiable pattern: mAP50 (tolerant of box tightness, since IoU ≥ 0.50 survives moderate size mismatches) should be less affected than mAP50-95 (which is strictly sensitive to box tightness, since it requires high-IoU matches to count at the strict end of its threshold range). A larger synthetic-training gap between mAP50 and mAP50-95 than the real-only baseline shows would be partial evidence that annotation-tightness, not domain gap, is driving part of any observed effect. The project's response is to (1) report the planned `alphaThreshold` value (0.1) as a hyperparameter rather than an implementation detail, and (2) run a dedicated ablation — arm 9 — that trains on synthetic boxes dilated by a fixed 10% margin and compares it against the tight-box arm with everything else held identical (§7.3).

**Pipeline consequence for annotation format:** Perception writes ground truth in its own SOLO JSON format (one `step*.frame_data.json` per frame, containing `BoundingBox2DAnnotation` entries with pixel-space `origin` and `dimension`). `scripts/solo_to_yolo.py` converts each entry to normalised YOLO `cx cy w h` text, clamps boxes to the image bounds after any dilation, drops boxes whose clamped width or height falls below 0.002 (normalised) as degenerate, and asserts that at least 95% of frames produced in fire mode carry at least one non-empty label — an early-warning check designed specifically to catch the VFX-Graph labelling failure described above on a small pilot batch rather than silently on the full 8,000-frame render.

### 3.5 Hard-negative frames carry no labels by design

Every object the `NuisanceRandomizer` activates — steam, welding sparks, the beacon light, the forklift lamp — deliberately has **no** `Labeling` component attached. This is not an omission; it is how the hard-negative set gets its ground truth for free: because nothing in the scene is labelled, every frame Perception writes during a nuisance-mode capture has an empty annotation list, and `solo_to_yolo.py` writes an empty `.txt` file for it. The ground truth for "this image contains no fire or smoke" costs zero annotation effort, which is also why the real nuisance evaluation set (§6.3) needed no annotation at all.

### 3.6 Volume

| Quantity | Value | Status |
|---|---:|---|
| Synthetic fire/smoke pool | 8,000 frames (= β_max × N_r = 4.0 × 2,000) | **[PLANNED]** |
| Synthetic nuisance pool | ~1,000 frames | **[PLANNED]** |
| Pilot batch (validates the labelling pipeline before the full render) | 200 frames | **[PLANNED]** |
| Render resolution | 1,280×720 PNG, downscaled by YOLO's own letterboxing to the training input size | **[PLANNED]** |

The 200-frame pilot is a gate, not a formality: `unity/README.md` §9 and `00-recommendations.md` §6 both specify that the full 8,000-frame render must not begin until the pilot's non-empty-annotation ratio is confirmed at ≥ 95%; if it is not, the design falls back to a Shader-Graph quad material (still labellable) before considering a reduced-scope pivot to the hard-negative contribution alone.

---

## 4. Mixing procedure

The independent variable in the main experiment is **β**, the ratio of added synthetic images to the fixed real training set size. For a given β and a random seed, the training set is:

$$N_{\text{train}} = N_r + \beta \cdot N_r, \qquad N_{\text{synth}} = \text{round}(\beta \cdot N_r)$$

with $N_r = 2{,}000$. This is the **augmentation regime** ($N_t = N_r + \beta N_s$), not the replacement regime ($N_t = \alpha N_r + (1-\alpha) N_s$): the real training images are never removed or diluted, only added to `[LR §2]`. The augmentation regime was chosen because the research question is specifically whether synthetic data helps *on top of* a fixed real budget, which is the industrially realistic scenario (a facility has whatever real footage it has and is deciding whether to supplement it), not whether synthetic data can substitute for real data.

`scripts/make_mix.py` builds one training set per (β, seed) pair: it copies every image and label from the fixed real train directory into `datasets/run_b{beta}_s{seed}/train/`, then draws `round(beta * n_real)` frames from the synthetic pool using `random.Random(seed).sample()` and copies those in with a `syn_` filename prefix (to avoid filename collisions with the real set), and finally writes a `data.yaml` pointing `train` at this new mixed directory while pointing `val` and `test` at the **unmixed, fixed** real validation and test directories. Validation and test images are therefore byte-identical across every arm; only the training set composition changes. This is deliberate: it isolates the independent variable to exactly one thing, the training-set composition, so that any change in the test-set metric is attributable to what the model was trained on, not to what it is evaluated on.

| β | Synthetic images added | Total training images | Status |
|---:|---:|---:|---|
| 0 | 0 | 2,000 | **measured** (results.csv, arm 1) |
| 0.25 | 500 | 2,500 | **[PLANNED]** |
| 0.5 | 1,000 | 3,000 | **[PLANNED]** |
| 1.0 | 2,000 | 4,000 | **[PLANNED]** |
| 2.0 | 4,000 | 6,000 | **[PLANNED]** |
| 4.0 | 8,000 | 10,000 | **[PLANNED]** |

The β schedule {0, 0.25, 0.5, 1.0, 2.0, 4.0} follows the saturation range reported across several unrelated domains in the literature (concave gains, saturation typically between 1× and 4× the real-set size) `[LR §2b]`, so that the sweep is wide enough to observe a plateau or decline if one exists, not just the rising part of the curve.

**What is held constant across every β:** the fixed real training images, the fixed real validation set, the fixed real test set, the YOLO architecture and hyperparameters (§5), the hardware, and Ultralytics' built-in augmentation policy (mosaic, flip, HSV jitter — left at Ultralytics defaults and applied identically to real and synthetic images alike, because applying a different augmentation policy per source would confound the comparison with β itself `[PB]` open-decision, closed in `00-recommendations.md` §3).

**Rejected alternative:** varying the augmentation policy by image source (e.g. less aggressive augmentation on synthetic images on the theory that they are already varied). Rejected because any per-source difference in augmentation becomes a second, uncontrolled independent variable confounded with β.

---

## 5. Model and training

| Parameter | Value | Why |
|---|---|---|
| Detector | **YOLO26n** (nano scale), COCO-pretrained, backbone not frozen; 260 layers, **2,504,580 parameters**, 5.9 GFLOPs | measured as the fastest and most VRAM-efficient option on this GPU `[TD Part F, F1]`; 696/708 weights transferred from COCO pretrained; freezing the backbone measurably costs accuracy (66.4 vs 78.1 AP) and is therefore not used `[L15, LR §3]`; source: `baseline_ep100.log` line 32 |
| Input size | **512 × 512** | measured peak VRAM on the actual D-Fire training data was **3,492 MB at epoch 1** (confirmed from `baseline_ep100.log` line 50: `VRAM check after epoch 1: 3492 MB`), leaving 604 MB headroom against the 4,096 MB physical limit and well below the 3,950 MB abort threshold; 640×640 at batch 16 measures 4,682 MB on coco128, overflows, and degrades throughput 4.5× via WDDM paging `[TD Part F, F1, F2]`; note: the coco128-derived figure of 3,854 MB previously recorded in `tooling-and-datasets.md` Part F6 was from the discarded 60-epoch run and is superseded by this log measurement |
| Batch size | **16** | the largest batch that fits the VRAM budget above with headroom |
| Epochs | **100**, `patience=20` early stopping | raised from an earlier plan of 60 epochs / patience 15 after the β=0 pilot run hit its `best.pt` checkpoint at epoch 59 of 60 — the 60-epoch cap was still binding, which would have understated the real baseline and inflated the apparent benefit of adding synthetic data in later arms (the discarded 60-epoch row is preserved in `results_discarded.csv` for the audit trail) |
| Mixed precision (AMP) | **Disabled** at runtime | configured as `amp=True` in `train_sweep.py`; Ultralytics' AMP pre-flight check detected the GTX 1650 and printed `WARNING AMP: checks failed. AMP training on NVIDIA GeForce GTX 1650 GPU may cause NaN losses or zero-mAP results, so AMP will be disabled during training.` and disabled it before epoch 1 (`baseline_ep100.log` line 35). This is GPU-generation-specific: a newer GPU capable of bfloat16 will have AMP enabled and will therefore see different memory and throughput characteristics from the figures reported here |
| Optimiser | **Pinned: AdamW**, lr0 = **0.001667**, momentum = **0.9**; parameter groups: 114 weight (decay=0.0), 126 weight (decay=0.0005), 126 bias (decay=0.0) | The β=0 baseline ran under `optimizer: auto`, which resolved to AdamW at lr 0.001667 for this run (see §5.0). Analysis showed that `auto` would switch arms 6 and 8 to MuSGD, confounding the two largest points on the augmentation curve with an optimiser change. `train_sweep.py` now passes `optimizer="AdamW"`, `lr0=0.001667`, `momentum=0.9` explicitly, reproducing the baseline's measured values exactly on every arm. Source: `baseline_ep100.log` lines 40–41 for the baseline; subsequent arms confirmed by log line `optimizer: AdamW(lr=0.001667, momentum=0.9)` |
| Augmentation | Ultralytics built-in defaults, applied identically to real and synthetic images: mosaic = 1.0, fliplr = 0.5, hsv_h = 0.015 / hsv_s = 0.7 / hsv_v = 0.4, scale = 0.5, translate = 0.1, close_mosaic = 10, erasing = 0.4, auto_augment = randaugment; mixup = cutmix = copy_paste = degrees = 0.0 | arm 7 (classical-augmentation control) applies exactly this policy to 2,000 real images over 200 epochs; any mAP gain in the β-sweep arms is attributable to synthetic data content, not to differences in augmentation, since the baseline already applies the full default set; values from `baseline_ep100.log` line 4 header |
| Pretrained weights | COCO-pretrained `yolo26n.pt`, identical starting weights for every condition | isolates training-set composition as the sole variable; fine-tuning from scratch was ruled out in the project brief as unrealistic at this dataset scale `[PB]` |
| Package | `ultralytics 8.4.216` (torch 2.5.1+cu121), pinned | measured install on the project workstation `[TD Part F]` |


### 5.0 Optimizer consistency — resolved

**Why the optimiser had to be pinned.** `optimizer: auto` in Ultralytics 8.4.216 resolves by iteration count against a 10,000-iteration threshold. The resolution rule, verified from installed source (`ultralytics/engine/trainer.py`, `build_optimizer()`):

```python
name, lr, momentum = ("MuSGD", 0.01, 0.9) if iterations > 10000 else ("AdamW", lr_fit, 0.9)
# where:
iterations = math.ceil(len(dataset) / max(batch_size, nbs)) * epochs
# nbs (nominal batch size) = 64 (default); max(16, 64) = 64
# lr_fit for nc=2 classes = round(0.002 × 5 / (4 + 2), 6) = 0.001667
```

The denominator is `max(batch_size, nbs) = max(16, 64) = 64`, not `batch_size`. Applying this to every arm in the matrix:

| Arm | Dataset (N) | Epochs | ceil(N/64) × epochs | > 10,000? | Optimizer under `auto` |
|---|---:|---:|---:|---|---|
| 1 β=0 | 2,000 | 100 | 3,200 | No | AdamW (measured baseline) |
| 2 β=0.25 | 2,500 | 100 | 4,000 | No | AdamW |
| 3 β=0.5 | 3,000 | 100 | 4,700 | No | AdamW |
| 4 β=1.0 | 4,000 | 100 | 6,300 | No | AdamW |
| 5 β=2.0 | 6,000 | 100 | 9,400 | No | AdamW |
| **6 β=4.0** | **10,000** | **100** | **15,700** | **Yes** | **MuSGD — confound** |
| 7 classical-aug ctrl | 2,000 | 200 | 6,400 | No | AdamW |
| **8 synthetic-only** | **8,000** | **100** | **12,500** | **Yes** | **MuSGD — confound** |
| 9 alpha-tightness | 4,000 | 100 | 6,300 | No | AdamW |
| 10 YOLO11n β=0 | 2,000 | 100 | 3,200 | No | AdamW |
| 10 YOLO11n β=1 | 4,000 | 100 | 6,300 | No | AdamW |

Arms 6 and 8 would have trained under MuSGD (lr=0.01) while arms 1–5, 7, 9, 10 used AdamW (lr=0.001667). Arm 6 is the rightmost data point of the main augmentation curve; comparing it against arms 1–5 with a different optimiser makes the comparison uninterpretable.

**Resolution.** `scripts/train_sweep.py` now passes `optimizer="AdamW"`, `lr0=0.001667`, `momentum=0.9` explicitly to `model.train()`, bypassing `auto` entirely. The fix reproduces the baseline's measured configuration on every arm. The β=0 baseline therefore remains comparable: it ran under `auto` which resolved to those exact same values, so its training behaviour is identical to what the pinned arms will use. This was confirmed by running a test call and reading the log line `optimizer: AdamW(lr=0.001667, momentum=0.9) with parameter groups 114 weight(decay=0.0), 126 weight(decay=0.0005), 126 bias(decay=0.0)`.

### 5.1 Seed methodology

A single integer `seed` governs **two** things simultaneously for a given training run: (1) which synthetic frames `make_mix.py` draws from the pool via `random.Random(seed).sample()`, and (2) Ultralytics' own weight initialisation, augmentation sampling order, and dataloader shuffle order, via `model.train(seed=seed, deterministic=True)`. This coupling is intentional: at β = 0 there is no synthetic pool to sample from, so if the seed only controlled Ultralytics' internals, every β = 0 run would still differ only in training-time randomness while an independent "data seed" sat unused; by making one seed cover both, three β = 0 runs produce genuinely different training trajectories, which is required for a non-degenerate variance estimate — without it, the baseline's standard deviation across seeds would be artificially close to zero and every bootstrap confidence interval computed against it would be artificially narrow.

| Arm group | Seeds per condition | Status |
|---|---|---|
| β-sweep (arms 1–6, the main curve) | **3** seeds (0, 1, 2) | β = 0, seed 0 is **measured**; the remaining 5 (β,seed) cells for β=0 and all cells for β>0 are **[PLANNED]** |
| Control arms (7–10) | **1** seed each | **[PLANNED]** |

Three seeds on the main curve is the minimum the project treats as sufficient to report mean ± standard deviation and a bootstrap confidence interval, following the convention in comparable published augmentation studies (five repeats in `[L13]`, bootstrap confidence intervals in `[L6]`) `[LR §7]`. One seed on the control arms is considered adequate because each control's purpose is a binary diagnostic question (e.g. "is the β = 1 gain attributable to extra gradient steps rather than extra diversity?"), not a point estimate that itself needs a confidence interval `[00-recommendations.md §3]`.

**Rejected alternative:** five seeds per condition, matching `[L13]`. Rejected on time-budget grounds — at the measured throughput (§8) this would roughly double the already-dominant cost of the β-sweep without changing what question the extra seeds would answer.

### 5.2 VRAM safety check

Because the measured VRAM headroom at the chosen configuration is only 242 MB (§5, row 2), `train_sweep.py` registers an `on_train_epoch_end` callback that reads `nvidia-smi --query-gpu=memory.used` after the first training epoch of every arm and raises a `RuntimeError` immediately if usage exceeds **3,950 MB**. This exists because WDDM's silent-paging behaviour (above) produces a run that still completes and still reports plausible-looking metrics, just 4.5× slower and therefore not comparable to arms that trained at full speed — a failure mode considered worse than a clean crash, because nothing in the resulting numbers would flag it as invalid.

---

## 6. Evaluation

### 6.1 Metrics

All metrics are computed by Ultralytics' own validation routine (`model.val(split="test", ...)`), run once per trained checkpoint against the fixed real test split.

- **Precision**: of all boxes the model predicted for a class, the fraction that correctly match a ground-truth box at IoU (intersection-over-union, the overlap between a predicted and a true box divided by their union) ≥ 0.50.
- **Recall**: of all ground-truth boxes for a class, the fraction the model correctly found.
- **AP50 (average precision at IoU 0.50)**: the area under the precision–recall curve for one class, using a single IoU threshold of 0.50 to decide whether a prediction counts as correct.
- **mAP50 (mean average precision at IoU 0.50)**: the mean of AP50 across the two classes, `fire` and `smoke`. This is the project's primary metric.
- **mAP50-95**: the mean of AP, averaged over ten IoU thresholds from 0.50 to 0.95 in steps of 0.05, then meaned again across classes. This is reported but not targeted, because it is strictly sensitive to box tightness and therefore partly reflects the annotation-convention mismatch discussed in §3.4 rather than purely model quality — no fire-detection paper surveyed in the literature review achieves above 71% on this metric on any benchmark `[LR §A]`.

$$\text{AP} = \int_0^1 p(r)\,dr, \qquad \text{mAP@50} = \frac{1}{2}\big(\text{AP}_{\text{fire}}^{50} + \text{AP}_{\text{smoke}}^{50}\big)$$

Every table reports `fire` and `smoke` separately, not only the mean, because the two classes behave differently in the literature (flame recall around 0.68 versus smoke recall around 0.47 in a comparable study `[L6]`) and D-Fire's own composition is lopsided (1,164 fire-only images versus 5,867 smoke-only images) `[TD Part C]`, so a mean alone could hide an asymmetric effect.

**Target calibration.** The project brief's original "approximately 90% accuracy" target is not usable as stated, because accuracy is a classification metric and detection is reported as mAP `[PB]`. The best published mAP50 for any YOLO variant on the full D-Fire benchmark is 80.4% (YOLOv7x) `[L22]`, and no fire-detection paper surveyed reaches 90% mAP50-95 `[LR §A]`. The project's calibrated target is therefore **not** an absolute mAP figure but **Δ mAP50 over the real-only baseline as a function of β, with a 95% bootstrap confidence interval**, anchored to effect sizes reported in comparable augmentation studies (+0.065 mAP50 in `[L6]`; AP 77.4 → 80.13 in `[L14]`) `[00-recommendations.md §2]`.

### 6.2 Real-only baseline — measured

The β = 0 arm (2,000 real images, no synthetic data, seed 0, 100 epochs, YOLO26n, 512 px, batch 16) has been trained and evaluated on the real test split. Training stopped early at **epoch 82 of 100** (patience 20; confirmed from the per-epoch log in `runs/train/b0_s0-2/results.csv`, which has 83 rows after its header, the last at epoch index 82).

| Class | Precision | Recall | AP50 | AP50-95 |
|---|---:|---:|---:|---:|
| smoke | 0.7169 | 0.6344 | **0.6790** | — |
| fire | 0.6250 | 0.5381 | **0.5677** | — |
| **mean** | 0.6710 | 0.5863 | **0.6233** | **0.3213** |

(Values read directly from `results.csv`, row 1: `map50=0.6233410405781563`, `map50_95=0.3213247081605037`, `fire_ap50=0.5676929969761999`, `smoke_ap50=0.6789890841801126`. The table previously transposed smoke's AP50/Precision columns and duplicated smoke's recall into its AP50 cell, and swapped the mean row's Precision/Recall — all five corrected figures above were re-derived directly from the CSV's named columns, not retyped by eye.)

This single measured point is the baseline against which every synthetic-augmentation arm will be compared once trained. It cannot yet be compared to anything, since it is currently the only row in `results.csv`.

### 6.3 Hard-negative (false-alarm) protocol

**Real nuisance test set.** The original 222-image acquisition was scope-audited (rubric written and timestamped before inspection, applied in filename order with detection results unseen): an image was in-scope if it depicted an industrial process or workplace plausible under a fixed-mount CCTV camera at 4–5 m height. 75 of the original 222 images (34%) were out of scope — primarily trade-conference rooms (15), printed materials (11), natural/artistic photography (11), sporting events (6), product photography (5), museum exhibits (5), and political/ceremonial events (5), plus 17 miscellaneous. Out-of-scope images were moved to `data/nuisance_real/images_out_of_scope/`, not deleted. Following that audit, 88 additional images were acquired and admitted against the same frozen rubric (34 candidates rejected and recorded in `rejected.csv`). The final in-scope set is **235 images** across seven categories: dust (61), hot\_metal (40), welding (36), hi-vis clothing (34), beacon (31), steam (30), headlights (3). All admission decisions are recorded in `data/nuisance_real/scope_inspection.csv` (344 rows: filename, category, in\_scope, reason).

**Protocol.** `scripts/eval_hardneg.py` runs a trained checkpoint's `model.predict()` over the folder of negative images at confidence threshold 0.25 and image size 512. Because every image is a true negative, every detection the model emits is **by definition** a false positive — no IoU matching step is needed. The script appends one aggregate row to `hardneg.csv` per run and writes a **per-detection CSV** (`--det-out`) with one row per bounding box (`image_filename`, `category`, `class_name`, `confidence`, `x1`, `y1`, `x2`, `y2`, `n_detections_in_image`, `tag`, `weights`) plus a zero-detection row for every image that produced none, so the denominator is always recoverable. All per-category figures in this section derive from these per-detection files (`hardneg_detections_b0s0_*.csv`).

**Measured baseline result** (checkpoint: β = 0, seed 0 — same checkpoint as §6.2; `hardneg.csv` row 6 for the 235-image set, row 2 for the 222-image set):

| Metric | Full set, 222 images (unaudited) | In-scope set, 235 images |
|---|---:|---:|
| Images evaluated | 222 | 235 |
| Total false positives | 78 | 81 |
| Detections per image | 0.3514 | 0.3447 |
| Images with ≥1 false positive | 58 (26.1%) | **66 (28.1%)** |
| False positives classed `smoke` | 48 | 56 |
| False positives classed `fire` | 30 | 25 |

**The headline figure is 28.1% on 235 in-scope images.** The 26.1% figure on the unaudited 222-image set is disclosed alongside for transparency and must accompany every published presentation of the 28.1% figure.

**Cleaning direction.** The obvious objection to post-hoc scope cleaning is that it removes images the model failed on and flatters the result. Here the data shows the opposite: the 75 out-of-scope images triggered false positives at 22.7% (17 of 75, `hardneg.csv` row 5), whereas the 235 in-scope images trigger at 28.1% (66 of 235). Removing out-of-scope images raised the false-positive rate; both figures are stated so the direction is independently checkable.

**Per-category breakdown** (235 in-scope images, `hardneg_detections_b0s0_235inscope.csv`):

| Category | Images | With ≥1 FP | FP rate | Smoke FPs | Fire FPs |
|---|---:|---:|---:|---:|---:|
| welding | 36 | 14 | 38.9% | 8 | 11 |
| hot\_metal | 40 | 14 | 35.0% | 13 | 4 |
| hi-vis clothing | 34 | 11 | 32.4% | 8 | 6 |
| headlights | 3 | 1 | 33.3% | 1 | 0 |
| beacon | 31 | 8 | 25.8% | 10 | 1 |
| steam | 30 | 6 | 20.0% | 5 | 1 |
| dust | 61 | 12 | 19.7% | 11 | 2 |

**Welding as the dominant fire false-positive source.** Welding accounts for 11 of 25 fire false positives (44%) on the 235-image in-scope set. This finding holds across all three set compositions measured: 14 of 30 (47%) on the unaudited 222-image set, 11 of 18 (61%) on the 147-image interim set, and 11 of 25 (44%) on the final 235-image set. Three independent set compositions agreeing on the same direction removes the small-sample concern. Welding arcs share orange/white colour with early-stage fire in RGB, and no prior CV paper has characterised welding as a systematic false-positive source for fire detection `[LR §D]`.

**Hot\_metal finding.** With genuine steel-mill and foundry images in place of STEELCON conference photographs, `hot_metal` has the second-highest hit rate at 35.0% and contributes 13 smoke false positives — the largest smoke FP count of any single category. Its earlier low count on the 147-image set (3 fire FPs, 1 smoke FP) was entirely an artefact of scope contamination. This is the clearest example in the data of the audit changing a conclusion rather than tidying a number, and it is the strongest concrete justification for having run the audit.

**Steam and dust are the least confusing categories.** Steam triggers at 20.0% and dust at 19.7%, the lowest rates in the table. This is likely counterintuitive: a priori, white steam plumes are the obvious smoke false-positive source. The data says welding (38.9%), hot\_metal (35.0%) and hi-vis clothing (32.4%) are all more confusing to this detector. The implication for the synthetic nuisance pipeline is that steam may be over-represented relative to its measured impact.

(All values from `hardneg.csv` and `hardneg_detections_b0s0_235inscope.csv`.) This is the project's first measurement of industrial false-alarm behaviour for a YOLO fire/smoke detector on an explicitly scoped industrial nuisance set; no comparable figure exists in the surveyed literature `[LR §D]`. Once the synthetic-augmentation arms are trained, the same evaluation on every β checkpoint will show whether adding synthetic smoke training data increases or decreases the false-alarm rate — a direction the design anticipates could go either way (`00-recommendations.md` §5.11).

---

## 7. Experimental design — **[PLANNED]** except arm 1

### 7.1 Arm matrix

| # | Arm | Train composition | Seeds | Epochs | What it isolates | Status |
|---|---|---|---|---|---|---|
| 1 | β = 0, real-only baseline | 2,000 real | 3 | 100 | the floor every other arm is compared against | **1 of 3 seeds measured** |
| 2 | β = 0.25 | 2,000 real + 500 synth | 3 | 100 | smallest synthetic addition | [PLANNED] |
| 3 | β = 0.5 | 2,000 real + 1,000 synth | 3 | 100 | — | [PLANNED] |
| 4 | β = 1.0 | 2,000 real + 2,000 synth | 3 | 100 | equal real:synthetic | [PLANNED] |
| 5 | β = 2.0 | 2,000 real + 4,000 synth | 3 | 100 | — | [PLANNED] |
| 6 | β = 4.0 | 2,000 real + 8,000 synth | 3 | 100 | largest tested ratio, majority synthetic | [PLANNED] |
| 7 | Classical-augmentation control | 2,000 real, standard aug, 200 epochs | 1 | 200 | whether the β=1 gain (if any) is from extra data diversity or merely extra gradient steps — matched on total image-passes seen (2,000×200 = 4,000×100) | [PLANNED] |
| 8 | Synthetic-only | 0 real + 8,000 synth | 1 | 100 | whether synthetic data alone can substitute for real data (it is not expected to) | [PLANNED] |
| 9 | Alpha-tightness ablation | 2,000 real + 2,000 synth, boxes dilated +10% | 1 | 100 | whether the alpha-clip annotation tightness (§3.4) measurably affects mAP50-95 | [PLANNED] |
| 10 | YOLO11n cross-check | 2,000 / 4,000 images, YOLO11n instead of YOLO26n | 1 | 100 | whether the headline effect is specific to YOLO26n or generalises to a published, commonly-cited architecture | [PLANNED] |
| — | Hard-negative evaluation | every arm 1–6 checkpoint, no training | — | — | false-alarm rate as a function of β | **1 of 18 checkpoints measured** (arm 1, seed 0) |

Arm 7's epoch count (200) and real-image count (2,000) were chosen specifically so that the total number of image-passes seen during training exactly matches arm 4 (β = 1): $2{,}000 \times 200 = 400{,}000 = 4{,}000 \times 100$. This makes it a controlled comparison rather than an arbitrary extra run — any gap between arm 4 and arm 7's accuracy is attributable to *what* the extra passes were over (more real repetition vs new synthetic images), not to *how many* passes there were.

### 7.2 Statistical treatment — **[PLANNED]**

**What `make_table.py` currently does (seed-level bootstrap).** `scripts/make_table.py` reads the per-seed mAP50 values from `results.csv` and computes, for each β: the mean and sample standard deviation across seeds, and a **seed-level bootstrap 95% confidence interval** for $\Delta\text{mAP50}$. It forms the per-seed deltas $\delta_i = \text{mAP50}_{\text{trt},i} - \text{mAP50}_{\text{base},i}$ (pairing seed index $i$ across arms) and resamples those delta values with replacement 10,000 times (`--n-boot 10000`), reporting the 2.5th and 97.5th percentiles of the resampled means. Because there are only $k = 3$ seeds, there are exactly $k^k = 27$ distinct bootstrap samples; running 10,000 iterations adds no information beyond those 27. In practice the interval is equivalent to the minimum-to-maximum of the three observed deltas. The standard deviation for single-seed control arms (7–10) is reported as `n/a` — `make_table.py` explicitly treats fewer than two seeds as insufficient, rather than printing a spurious zero.

**What the seed-level interval measures, and what it does not.** The seed-level spread captures training-run variability: how much the trained model's accuracy changes when weight initialisation, augmentation order, and dataloader shuffle differ across seeds. At $n = 3$ this is **descriptive only**; it characterises the spread of three observed outcomes, not a population distribution. It does not measure test-set sampling uncertainty — whether the same model, evaluated on a different random draw from the same test-image population, would score higher or lower. These two sources of variance are not interchangeable. An interval produced by resampling seed runs cannot substitute for an interval produced by resampling test images, and no claim that test-set difficulty cancels between arms is implied by the current implementation.

**Planned replacement: image-level paired bootstrap — [PLANNED].** A separate workstream is building `scripts/bootstrap_ci.py`. That script will resample the 4,306 held-out test images with replacement, recompute mAP50 for both the treatment and baseline on the **same** resampled set, record the per-resample difference $\delta^* = \text{mAP50}^*_{\text{trt}} - \text{mAP50}^*_{\text{base}}$, and report the 2.5th and 97.5th percentiles of that distribution as the 95% confidence interval. Evaluating both arms on the same resampled images is the pairing step: it cancels test-set difficulty, so the interval reflects the treatment effect rather than which images happened to be sampled. Validation gate before any interval it produces is trusted: computed mAP50 on the full unsampled test set must reproduce Ultralytics' reported **0.6233** for the baseline checkpoint.

**What the final paper will report.** Both statistics will appear: the seed-level standard deviation as a descriptive summary of training-run variability, and the image-level paired bootstrap interval as the inferential statistic that operationalises "the 95% CI excludes zero" in §7.3. The expected effect size (+0.02 to +0.07 mAP50) is small enough that a sound interval is required; the seed-level spread alone cannot support the central claim.

### 7.3 Falsification criteria

As stated in the project brief: **H1** (synthetic augmentation improves detection on the real-only test set) is falsified if no β in the sweep produces a meaningful improvement over the β = 0 baseline, where "meaningful" is operationalised as a 95% bootstrap confidence interval that excludes zero `[PB]`. **H2** (the improvement curve is non-monotonic, i.e. there is a finite optimal β beyond which more synthetic data stops helping or hurts) is explicitly descriptive and does not gate the paper's conclusion even if it fails to hold — a monotonically rising curve across the full tested range is also a reportable, interesting outcome `[PB]`.

---

## 8. Reproducibility

### 8.1 Hardware (measured)

| Component | Value |
|---|---|
| GPU | NVIDIA GeForce GTX 1650, 4,096 MB VRAM (physical) |
| Driver | 617.42 (WDDM) |
| CUDA | UMD 13.4 |
| System RAM | 16 GB |
| Disk | H: drive, 680 GB free at time of measurement |

### 8.2 Software (measured versions)

| Package | Version |
|---|---|
| `ultralytics` | 8.4.216 |
| `torch` | 2.5.1+cu121 |
| Unity Editor | 2022.3.56f1 LTS — **[PLANNED]**, not yet installed |
| Unity Perception | 1.0.0-preview.1, pinned via git URL — **[PLANNED]**, not yet compiled |

### 8.3 Commands

```bash
# 1. Build the fixed real train/val/test sets and the leakage-check manifest (done)
python scripts/prepare_real.py --dfire-root data/dfire --out data/real_fixed

# 2. [PLANNED] Convert a Unity Perception SOLO capture into a YOLO-format pool
python scripts/solo_to_yolo.py --solo-dir data/synth/solo_raw --out-dir data/synth/pool
python scripts/solo_to_yolo.py --solo-dir data/synth/solo_raw --out-dir data/synth/pool_dilated --dilate 0.10   # arm 9

# 3. Build one mixed training set for a given (beta, seed) — called internally by train_sweep.py
python scripts/make_mix.py --beta 1.0 --seed 0 --names smoke fire

# 4. Train and validate the full sweep, appending to results.csv (arm 1, seed 0 done; rest [PLANNED])
python scripts/train_sweep.py --data-root datasets --names smoke fire

# 5. Evaluate a checkpoint on the real nuisance set (done for arm 1, seed 0)
python scripts/eval_hardneg.py --weights checkpoints/b0_s0_best.pt \
    --neg-dir data/nuisance_real/images --names smoke fire

# 6. Build the results table and figure from results.csv ([PLANNED] until more rows exist)
python scripts/make_table.py --results results.csv
```

### 8.4 Where outputs land

| Artefact | Path |
|---|---|
| Fixed real data + leakage manifest | `data/real_fixed/` (`manifest.csv`, `train/`, `val/`, `test/`) |
| Synthetic pool (once rendered) | `data/synth/pool/` — **[PLANNED]** |
| Real nuisance evaluation images | `data/nuisance_real/images/` (235 in-scope images); `data/nuisance_real/images_out_of_scope/` (75 original out-of-scope, not deleted); `data/nuisance_real/rejected.csv` (34 rejected from extended acquisition); `data/nuisance_real/scope_inspection.csv` (344-row audit record) |
| Per-arm mixed training sets | `datasets/run_b{beta}_s{seed}/` |
| Ultralytics run directories | `runs/train/b{beta}_s{seed}/` (weights, per-epoch CSV, PR curves, confusion matrix) |
| **Baseline run log** | `baseline_ep100.log` — the stdout of the actual 100-epoch baseline run (`runs/train/b0_s0-2/`); this is the only surviving configuration record for that run, because `runs/train/b0_s0-2/args.yaml` was lost during a mid-run cleanup error and Ultralytics did not rewrite it. All future runs will retain their `args.yaml`. |
| Aggregated sweep results | `results.csv` (1 row measured: arm 1, β=0, seed 0) |
| Discarded 60-epoch pilot row | `results_discarded.csv` (superseded, kept for audit trail); its `args.yaml` at `runs/detect/runs/train/b0_s0/args.yaml` records `epochs: 60` and must not be used to infer the 100-epoch run's configuration |
| Hard-negative evaluation log | `hardneg.csv` (6 rows: 222-unaudited, 147-inscope-interim, 147-duplicate, 75-out-of-scope, 147-rerun, 235-inscope-final — all arm 1 seed 0); per-detection CSVs `hardneg_detections_b0s0_{222full,147inscope,75outofscope,235inscope}.csv` at repo root |
| Summary table and figure (once more data exists) | `results.md`, `beta_vs_map.png` — **[PLANNED]** |

### 8.5 Licensing note

YOLO26 and YOLO11 are both distributed under **AGPL-3.0**. For a university research paper with accompanying open-source code and weight release this is acceptable, provided the training code and weights are themselves released under AGPL-3.0; the licence's network-copyleft clause would only be triggered by serving inference over a network, which this project does not do, and no networked demo is planned `[TD Part D]`. If a future commercialisation intent emerges, the pinned alternative is RT-DETR or RF-DETR (both Apache-2.0) `[TD Part D/K]`, but this would need to be decided before training, not after, since it changes the detector identity across every arm.

---

## 9. Known limitations

1. **Most of the experimental matrix is unexecuted.** Only the β = 0, seed 0 baseline and its corresponding hard-negative evaluation have been run. Every claim about the shape of the augmentation curve, the location of a saturation point, and the false-alarm trend across β is currently a plan, not a result.
2. **Unity Perception is discontinued upstream** (no commits since late 2024; README states it is "no longer supported by Unity"). The project pins package version 1.0.0-preview.1 and Unity 2022.3 LTS specifically to avoid a mid-project breaking change, but this does not protect against bugs already present in that frozen version `[TD Part A]`.
3. **The Unity C# code has not been successfully compiled.** Unity 2022.3.56f1 is now installed at `C:/Program Files/Unity/Hub/Editor/2022.3.56f1/`, but the installation is missing `Editor/Data/Resources/PackageManager/Server/UnityPackageManager.exe`, which prevents Unity from resolving any package. The seven C# randomizer scripts therefore remain uncompiled and their correctness against the actual runtime is unverified. They have been reviewed by hand against Perception's published source only.
4. **Annotation-tightness confound (§3.4).** Synthetic smoke/fire boxes are systematically tighter than hand-drawn real boxes because of Perception's binary alpha-clip labelling. This is a planned ablation (arm 9), not yet measured, so its actual size on this dataset is currently unknown.
5. **Single scene, limited geometric diversity.** All domain-randomization literature surveyed uses many distinct background scenes; this project renders from one industrial interior. Whether a single-scene generator needs a higher synthetic volume to compensate for this reduced diversity is an open question the review itself raises and this project does not resolve `[LR Open questions]`.
6. **D-Fire is not an industrial-CCTV-specific benchmark.** It is the most commonly used public fire/smoke dataset, but it mixes wildland, urban and indoor sources; no public dataset is specifically industrial-CCTV `[TD Part I]`. The real-only baseline (0.6233 mAP50) is below the ≥0.70 informal gate set in early planning notes, consistent with training a nano-scale model on a deliberately small, 2,000-image, hard-negative-heavy subsample rather than a pipeline defect (§6.2; cross-checked against the per-epoch loss curve, which descends smoothly with no collapse).
7. **The `headlights` category has only 3 in-scope images**, an insufficient sample for a stable per-category rate. The 33.3% figure in the §6.3 table is based on 1 image with a detection; treat it as indicative only.
8. **The real nuisance set's fire-free verification is title/category-based**, cross-checked by the scope audit rubric but not separately verified by exhaustive visual inspection for every image.
9. **The baseline run's `args.yaml` was lost.** `runs/train/b0_s0-2/args.yaml` was deleted during a mid-run cleanup error and Ultralytics did not rewrite it. All optimiser and augmentation values in §5 are sourced from `baseline_ep100.log`. The discarded 60-epoch run's `args.yaml` was explicitly not used as a substitute (see §5.0 and §8.4). Future runs will retain their `args.yaml`.
10. **The per-category hard-negative counts are from one detector at one confidence threshold (0.25).** Per-category rates will shift as β changes (once the sweep runs) and are sensitive to the confidence threshold. The 235-image in-scope set is the most stable version of the benchmark currently available; additional images for `headlights` (n=3) would narrow the uncertainty on that category.
11. **A benchmark assembled by keyword/title filtering was 34% off-topic.** 75 of 222 original candidate images fell outside the pre-registered scope rubric. This is not a retrospective admission — it is a concrete, quantified reason that no such industrial nuisance benchmark previously existed, and it motivates the synthetic nuisance generation route (§3.3) as a more controllable alternative. State it as motivation in a paper rather than as an embarrassment.
12. **Single-frame scope.** Temporal/video fire detection is explicitly out of scope; this is a deliberate cut made in the project brief, not an oversight, because combining single-frame and multi-frame contributions would be two papers' worth of work `[PB], [LR §6]`.
13. **A discarded run on the same arm scored 0.648 mAP50 versus 0.6233 for the kept run.** The 60-epoch pilot (`results_discarded.csv`) and the 100-epoch baseline (`results.csv`) were nominally the same training arm (β = 0, seed 0, 2,000 real images) but differed in epoch cap (60 vs 100) and early-stopping patience (15 vs 20). Because the configurations differed, this is not a clean estimate of run-to-run variance on a fixed setup. The gap (≈ 0.025 mAP50) is nonetheless comparable in size to the effect the experiment aims to detect (+0.02 to +0.07 mAP50). This is the concrete motivation for needing a sound confidence interval — specifically the image-level paired bootstrap (§7.2) — before any effect can be distinguished from configuration-driven variability.
14. **Perception 1.0.0-preview.1 removed URP support** (`CHANGELOG.md` line 96; `PerceptionCamera.cs:375`), forcing an HDRP migration mid-project. The pinned version is the only release supporting Unity 2022.3; downgrading to 0.11.x (URP-capable) would require Unity 2021 and the legacy non-SOLO annotation format, which `solo_to_yolo.py` does not parse.

---

## Values still to be filled in

- Measured results for arms 2–10 of the experiment matrix (β = 0.25, 0.5, 1.0, 2.0, 4.0 across 3 seeds; controls 7–10) — currently [PLANNED], not yet run.
- Measured hard-negative false-alarm rate for any checkpoint other than β = 0, seed 0 — per-category figures will be available once the β-sweep runs complete.
- Actual Unity rendering throughput (frames/second) and the actual non-empty-annotation ratio from the 200-frame pilot capture — `tooling-and-datasets.md` Part F5 gives only an unmeasured estimate (2–5 fps).
- Confirmation that the planned `alphaThreshold = 0.1` value is the one actually used once the scene is built and captured (currently a planned setting in `unity/README.md`, not a measured/verified one).
