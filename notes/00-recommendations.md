# Recommendations — Decisions, Not Options

> **Status:** decision document. Supersedes the TBDs in `project-brief.md`. Written against
> `project-brief.md`, `literature-review.md` (47 sources), `tooling-and-datasets.md` (Parts A–K).
>
> **Citation convention:** `[Lx]` = numbered source in `literature-review.md`; `[LR §x]` = section of the
> literature review; `[TD Part x]` = part of the tooling-and-datasets report; `[PB]` = project brief.
> `[JUDGMENT]` = my reasoning, not a sourced fact. Every number below traces to one of those three files.
>
> **Hardware note:** Part F of `tooling-and-datasets.md` now contains **measured** numbers from the
> project workstation `[TD Part F]`. All GPU-hour figures in §3 derive from the measured **16.0 img/s**
> throughput (YOLO26n, batch=16, imgsz=512, confirmed by wall-clock benchmark `[TD Part F2]`).

---

## 1. The collision, and three ways out

### The problem, in three sentences

The team's working title — "Early Fire Detection System by Using Automatic Synthetic Dataset Generation
Model Based on Digital Twins" — is **verbatim the title of a published, open-access, English-language
paper**: Kim, Lam, Lee & Ok, *Applied Sciences* 14(5):1801, 2024, DOI 10.3390/app14051801 `[L1]`, with a
2023 Korean-language precursor by the same group establishing priority `[L2]`. That paper builds the same
artefact the brief describes: Unity3D particle fire composited onto RGB-D captures of 43 real indoor rooms,
~600,000 synthetic images, YOLOv4, AP 0.909 `[L1, LR §1]`. The **system** contribution is gone and cannot
be recovered by changing the detector version or the room; what survives is everything Kim et al. did
*not* measure — they train at a single fixed ~91 % synthetic ratio, evaluate on a test set that is itself
largely virtual (a limitation they state explicitly), report no mAP50-95, no real-only held-out
benchmark, and no augmentation sweep `[LR Closest prior work]`.

### Option A — The augmentation-volume curve (pure measurement paper)

- **Title:** *How Much Synthetic Fire Is Enough? An Augmentation-Volume Study of Virtually Generated
  Industrial Fire and Smoke Imagery for YOLO Detection*
- **Claim:** For a fixed real training set, detection accuracy on a **real-only** held-out test set is a
  concave function of added synthetic volume β, and we locate the saturation knee for industrial
  fire/smoke with YOLO, with ≥3 seeds and bootstrap confidence intervals.
- **Why not already done:** Kim et al. `[L1]` use one ratio on a virtual test set. SYN-FIRE `[L4]` has a
  genuine β sweep (0.1→1.0) but for **U-Net++ segmentation**, not detection, and reports Dice not mAP.
  Ji et al. `[L6]` sweep added volume (+600/1200/1800/2400/3000 on 3,000 fixed real) but with
  **generative** images, no 3D engine, and only one seed. The literature review's verdict: *"nobody has
  published an augmentation volume curve for YOLO-based detection in an industrial setting, evaluated on
  a clean real test set, with statistical power (multiple seeds)"* `[LR Novelty gap]`.
- **New work required:** Unity generator + ~18 training runs + statistics. Conceptually nothing new.
- **Incrementalism risk: HIGH.** The review itself warns: *"The finding 'adding synthetic data helps' is
  established… What you should NOT frame as your contribution"* `[LR §2]`. A reviewer says: SYN-FIRE did
  this for segmentation, Vanherle `[L14]` did it for industrial metal parts, Burdorf `[L13]` for
  pedestrians — you changed the task and re-ran it. `[JUDGMENT]` Worse, the deliverable is a *number*
  (the knee), and with 3 seeds on a nano-scale model the seed variance may be comparable to the effect,
  leaving the headline as "we could not resolve the knee."

### Option B — The industrial hard-negative benchmark

- **Title:** *Steam, Sparks and Strobes: Characterising Industrial Nuisance Sources as False Positives
  for Vision-Based Fire and Smoke Detection*
- **Claim:** Industrial nuisance sources — steam plumes, welding arcs and spark showers, warning
  strobes, forklift headlights, orange hi-vis clothing — are a systematic and previously unquantified
  false-positive source for YOLO fire/smoke detectors, and synthetic hard negatives rendered at matched
  CCTV viewpoints reduce that false-positive rate without costing recall.
- **Why not already done:** This is the review's strongest "nobody has done this" finding. Verbatim:
  *"No vision-based or machine-learning paper has studied steam-vs-smoke discrimination in industrial
  settings"* `[LR §D]`; on welding: *"No published CV paper characterises welding arcs as a
  false-positive source for fire detection. This is a gap"* `[LR §D]`; hi-vis clothing, beacons and
  forklift lamps are *"not mentioned in fetched literature"* `[LR §D]`. Existing hard-negative sets are
  the **wrong** confusers: D-Fire's 9,838 negatives are sunsets and non-fire scenes `[TD Part C]`, and
  FireAndSmoke's `other` class is *"bonfire glows, reflections, vehicle headlights, emergency lights…
  public electronic screens"* `[L23, LR §D]` — street-level and wildland confusers, not plant-floor ones.
  The only steam literature is physical sensor design (NFPA SUPDET nuisance-aerosol work) `[L44]`.
- **New work required:** A nuisance randomizer in the Unity scene and a real nuisance test set.
  `[JUDGMENT]` The decisive economics: **hard negatives need no annotation at all.** Every image in the
  set contains no fire and no smoke, so the ground truth is the empty label file and the metric is a
  count of detections. This is the cheapest novel contribution available to this team — contrast
  SYN-FIRE's report that *"Preparing just 40 real images took about three days"* `[L4, LR §B]`.
- **Incrementalism risk: LOW** (genuinely unstudied). **But a different risk is HIGH:** it reads as a
  dataset/benchmark paper with no method, and it needs real steam/welding/strobe images under a usable
  licence to be credible — a sourcing dependency the team does not control. `[JUDGMENT]`

### Option C — Both, on one axis (RECOMMENDED)

- **Title:** *How Much Synthetic Fire Is Enough? Augmentation-Volume Curves and an Industrial
  Hard-Negative Evaluation for Single-Frame Fire and Smoke Detection*
  (subtitle for the proposal: *a parameterised virtual industrial environment, not a digital twin*)
- **Claim, one sentence:** **As synthetic volume increases over a fixed real training set, detection
  accuracy on a real-only held-out test set and robustness to industrial nuisance sources (steam,
  welding sparks, strobes) saturate at *different* synthetic volumes, so the volume that maximises mAP
  is not the volume that should be deployed.**
- **Why not already done:** the union of A and B above; additionally no paper reports both curves on the
  same models.
- **New work required:** exactly Option A's work, plus ~60 lines of C# for the nuisance randomizer, one
  ~50-line evaluation script, and a few hundred licence-checked real nuisance images.
- **Incrementalism risk: LOW-MODERATE.** The combined paper cannot be dismissed as "a sweep", because
  the second curve has no prior art to be incremental to.

### Decision: take Option C

**Is the augmentation curve strong enough to carry a paper alone? No.** `[JUDGMENT]` The review's own
framing is that the measurement contribution is *unclaimed* `[LR §2]` — unclaimed is not the same as
*load-bearing*. Three things undercut it as a sole contribution: (i) the phenomenon is established across
four other domains `[L4][L6][L13][L14]`, so only the *number* is new; (ii) the number is fragile — at 3
seeds on YOLO11n the knee may not be resolvable, and the review notes Ji et al. needed bootstrap CIs to
make a +0.065 mAP50 effect stand up `[L6]`; (iii) the residual-risk paragraph in the review is explicit
that the Dong-A group *"explicitly names YOLOv8 and moving cameras as their declared next step"*
`[LR Novelty gap]` — a 12-month window in which the obvious follow-up could be scooped by the people who
already own the title.

**Why pairing wins, concretely:** `[JUDGMENT]` the hard-negative arm costs **≈ 0 additional GPU-hours**.
It is evaluated by running checkpoints you have already trained over an unlabelled folder of negatives —
no extra training runs, no annotation. For roughly 110 lines of extra code it converts a parameter sweep
into a paper with a claim no one can call derivative, and it supplies the result the sweep alone cannot:
a *deployment* recommendation rather than a curve. It also de-risks the whole project, because the two
contributions fail independently — if H1 is falsified and no β helps mAP (`[PB]` permits this), the
nuisance characterisation still stands as a publishable negative-plus-positive result.

**Two bindings that come with this decision:**

1. **Drop "digital twin" from the title and abstract.** Use "parameterised virtual industrial
   environment". The system has no bi-directional data transfer, which both Grieves/NASA-derived
   definitions and Fuller et al. require `[L31][L32, LR §4]`; a scene that only emits training images is
   *technically a digital shadow* `[LR §4]`. The brief lists this as an open terminology decision with
   three options `[PB § Terminology risk]` — take option 2, with one sentence in related work noting the
   digital-twin framing used by `[L1]`. `[JUDGMENT]` Keeping the term buys a head-on comparison with the
   paper that already owns the phrase in this exact application; dropping it costs a buzzword and
   removes the single easiest reviewer objection.
2. **Cite Kim et al. `[L1]` in the introduction as the closest prior work and state the delta in the
   abstract.** Do not let a reviewer discover it. `[JUDGMENT]`

---

## 2. The accuracy target, settled

**First, a terminology correction that must happen before the proposal is submitted:** "90 % accuracy"
is not a detection metric. Accuracy is a classification metric; detection is reported as mAP. The brief
flags this as a critical open question `[PB § Success criteria]`. Here is the closure.

**Write this in the proposal:**

> Primary metric: **mAP@50 on the official D-Fire test split (real images only)**, reported for `fire`
> and `smoke` separately and as the class mean. Secondary metrics: mAP@50-95, per-class precision and
> recall. Primary target: **≥ 0.75 mAP@50 for the real-only baseline**, and the paper's headline result
> is **Δ mAP@50 over that baseline as a function of synthetic volume, with 95 % bootstrap confidence
> intervals.**

**Why those numbers, from the literature table `[LR §A]`:**

| Reference point | Value | Source |
|---|---|---|
| Best mAP50 by **any** YOLO on D-Fire (21,527 imgs) | **0.804** (YOLOv7x) | `[L22]` |
| YOLOv11x on D-Fire | 0.780 | `[L21]` |
| ESFD-YOLOv8n on D-Fire | 0.794 | `[L24]` |
| Best mAP50-95 **anywhere in the fire literature** | **0.709** (YOLOv11x, 11,667-img set) | `[L21]` |
| 0.926 mAP50 | only on the non-reproducible 11,667-img curated set | `[L25]` |
| 0.911 / 0.956 mAP50 | only on a 5,002-image self-made factory set | `[L47]` |

**The three statements the team must internalise:**

1. **90 % mAP50 on D-Fire is not achievable** — SOTA is 80.4 % `[L22, LR §A]`. Our detector is
   YOLO11**n** (nano), chosen because it is the only scale that trains comfortably at batch 16 / 640 px
   on 4 GB VRAM `[TD Part F]`; every D-Fire number above comes from **x-scale** models. `[JUDGMENT]` A
   nano model on a 2,000-image real subset will land *below* 0.78, which is why the floor is set at 0.75
   and not higher. Treat 0.75 as a projection to be revised after the week-2 baseline, not a promise.
2. **90 % mAP50-95 has been achieved by nobody in fire detection** `[LR §A]`. Never write it. No
   fire-detection paper in the review reports mAP50-95 on D-Fire at all, so **report it, do not target
   it** — and interpret the mAP50 → mAP50-95 gap as partly an artefact of annotation tightness (§5.2).
3. **90 % mAP50 is reachable only by overfitting a small self-made set** `[LR §A]`, and *"a reviewer who
   knows D-Fire will dismiss it"* `[LR §A]`. Chasing 90 % actively damages the paper.

**What to promise instead of a bare "90 %" — three concrete deliverables:** `[JUDGMENT]`, anchored to
the effect sizes in the review:

- **Δ mAP@50 of +0.02 to +0.07 at the best β**, with a 95 % bootstrap CI excluding zero. Anchors:
  Ji et al. +0.065 mAP50, CI [0.037, 0.090] `[L6]`; Vanherle AP 77.4 → 80.13 `[L14]`; FireFly mAP50
  0.70 → 0.76 `[L3]`; SYN-FIRE Dice +2.06–16.09 % `[L4]`.
- **A data-efficiency statement:** match the full-real baseline using substantially less real data —
  the review's own recommended framing is *"matches or improves over the real-only baseline with 50–80 %
  less real data"* `[LR TL;DR 9]`, consistent with Burdorf's *"up to 70 % real-data saving"* `[L13]`.
- **A false-positive reduction on the industrial nuisance set**, reported as detections per negative
  image. There is no baseline to beat because no one has measured it `[LR §D]` — the first number is
  the contribution. Note that no standardised false-alarm-rate metric exists in this literature and
  precision serves as the inverse-FPR proxy `[LR §7]`.

**Falsification stays as written in the brief** `[PB]`: H1 falsified if no β beats baseline meaningfully;
H2 (non-monotonicity) is descriptive and does not gate the paper.

---

## 3. The experiment matrix, sized to the hardware

### Fixed parameters (identical in every run — deviation voids the comparison)

| Detector | **YOLO26n** (primary), COCO-pretrained, backbone **not frozen** | Measured fastest and safest on this GPU: 2,980 MB VRAM at batch=16/imgsz=512 vs YOLO11n's 4,004 MB `[TD Part F F1]`; freezing costs 11.7 AP `[L15, LR §3]`. YOLO11n runs as cross-check arm 10. |
| Package | `ultralytics 8.4.216`, pinned | `[TD Part F]` (measured version) |
| Image size | **512 × 512** | Only VRAM-safe option at batch=16: 2,980 MB (coco128) / **3,854 MB measured peak on real D-Fire data**, with 242 MB headroom vs 4,682 MB overflow at 640 `[TD Part F F1/F6]`. Also closer to deployment reality: Part J records 640×480 as the common industrial CCTV sub-stream used for AI processing — 512 is a tighter match than 640 `[TD Part J]`. |
| Batch | **16** | Maximum batch that fits with headroom; 1.0 s/batch on coco128; **41.5 img/s measured on real D-Fire data** `[TD Part F F6]` |
| Epochs | **100**, `patience=20` early stopping | Restored from 60: β=0 seed=0 at 60 epochs took best.pt at epoch 59/60 — cap was binding and would inflate apparent synthetic benefit. At **41.5 img/s** measured throughput the full 25-run matrix is ≈70 h (was 109 h projected), comfortably within 11-night budget. |
| Seeds | **3 for the β sweep (arms 1–6); 1 for all control arms** | 3 seeds required for the main curve CI `[LR §7]`; controls are diagnostic, not curve arms — see seed-allocation rationale in Compute budget below. |
| Built-in augmentation | Ultralytics defaults, **unchanged**, applied to real and synthetic alike | closes the brief's open decision `[PB]`; any per-source difference confounds β |
| Test set | **D-Fire official test split, real only, untouched until final eval** | `[TD Part C]` contamination recommendation |

### Dataset sizes

| Split | Size | Composition |
|---|---|---|
| **Fixed real train** | **N_r = 2,000** | sampled, seed-fixed, from D-Fire's published **train** split (D-Fire has 11,689 labelled images in total `[TD Part C]`, so this is a deliberate sub-sample) |
| Real val | 500 | disjoint sample from the same train split; never the test split |
| **Real test** | D-Fire official test split | real only, fixed, never touched for any decision |
| Synthetic pool | 8,000 rendered frames | = β_max × N_r |
| Synthetic nuisance pool | ~1,000 frames | steam / sparks / strobes, **empty label files** |
| Real nuisance test set | 200–400 images | CC-licensed industrial steam, welding, strobe imagery; verified fire-free; no boxes needed |

**Why N_r = 2,000 and not the whole D-Fire train split** — three reasons align: `[JUDGMENT]`
(i) **scientific**: augmentation gains are largest where real data is scarcest — SYN-FIRE measured
+13.87 % Dice on BoWFire's 226 images versus +3.26 % on FireBot's 12,000 `[L4, LR §2a]`, so a 17k-image
real set would likely show no measurable effect at all and falsify H1 for the wrong reason;
(ii) **hardware**: a 17k-image fixed set multiplied across 6 β levels × 3 seeds does not fit the
timeline; (iii) **honesty to the motivation**: the tooling report's conservative estimate of truly
industrial bbox-annotated CCTV images across *all* accessible datasets is **< 2,000** `[TD Part I]`, so
a 2,000-image real budget *is* the real-world industrial regime, not an artificial handicap.

### The conditions

| # | Arm | Train composition | Seeds | Epochs |
|---|---|---|---|---|
| 1 | **β = 0** — real-only baseline | 2,000 real | **3** | **100** |
| 2 | β = 0.25 | 2,000 real + 500 synth | **3** | 100 |
| 3 | β = 0.5 | 2,000 real + 1,000 synth | **3** | 100 |
| 4 | β = 1.0 | 2,000 real + 2,000 synth | **3** | 100 |
| 5 | β = 2.0 | 2,000 real + 4,000 synth | **3** | 100 |
| 6 | β = 4.0 | 2,000 real + 8,000 synth | **3** | 100 |
| 7 | **Classical-augmentation control** | 2,000 real, standard aug, **200** epochs | 1 | **200** |
| 8 | **Synthetic-only** | 0 real + 8,000 synth | 1 | 100 |
| 9 | **Alpha-tightness ablation** — dilated (+10 %) boxes at β = 1 | 4,000 imgs | 1 | 100 |
| 10 | **YOLO11n@512 cross-check** at β = 0 and β = 1 | 2,000 / 4,000 imgs | 1 | 100 |
| — | **Hard-negative evaluation** on every arm 1–6 checkpoint | no training | — | — |

β levels follow the review's recommendation `[LR §C]`. **Seed allocation rationale:** `[JUDGMENT]`
arms 1–6 form the publishable curve and must carry bootstrap CIs (3 seeds required `[LR §7]`); arms
7–10 are diagnostic controls whose purpose is binary (shows whether a mechanism is present), which one
seed establishes adequately. The user-directive to keep 3 seeds on the β sweep is non-negotiable
`[LR §7]`; dropping below 3 there would invalidate the CI claim in §2.

**Arm 7 redesign:** The redesign matches *total images seen* vs arm 4 (β=1). With 100-epoch standard:
2,000 real × **200** epochs = 400k image-passes = 4,000 synth × 100 epochs. This costs 2.7 h (1 seed),
is clean to describe, and answers the same question: *is the β=1 gain from extra diversity or just
extra gradient steps?* (Previously 120 epochs at the 60-epoch standard; updated proportionally.)

**β=4.0 retained:** saturation across all surveyed domains sits at β ≈ 1×–4× `[LR §2b]`. Cutting β=4
removes the right edge of the curve and prevents observing the decline. At 20.1 h (the largest single
arm) it is affordable within the 7-night budget.

### Compute budget (measured **41.5 img/s** on real D-Fire data `[TD Part F F6]`)

**Arithmetic:** epoch time = N_images ÷ 41.5 img/s. Measured β=0: 2,000 images, 60 epochs in 0.908 h.
The coco128-derived 16.0 img/s figure was 2.6× too pessimistic; see Part F F6 for the explanation.

| Arm | Dataset size | Epochs | Seeds | GPU-hours |
|---|---|---|---|---|
| β=0 (baseline) | 2,000 | 100 | 3 | **4.0 h** |
| β=0.25 | 2,500 | 100 | 3 | **5.0 h** |
| β=0.5 | 3,000 | 100 | 3 | **6.0 h** |
| β=1.0 | 4,000 | 100 | 3 | **8.0 h** |
| β=2.0 | 6,000 | 100 | 3 | **12.1 h** |
| β=4.0 | 10,000 | 100 | 3 | **20.1 h** |
| Arm 7 classical-aug ctrl | 2,000 | 200 | 1 | **2.7 h** |
| Arm 8 synthetic-only | 8,000 | 100 | 1 | **5.4 h** |
| Arm 9 alpha-tightness | 4,000 | 100 | 1 | **2.7 h** |
| Arm 10 YOLO11n cross-check | 2,000 + 4,000 | 100 | 1 | **4.0 h** |
| Hard-negative evaluation | — | — | — | ~0 (inference) |
| **TOTAL (25 training runs)** | | | | **≈ 70 h** |

**→ 7 nights at 10 h/night. Fits weeks 2–4 with margin for re-runs.**

Longest single run: β=4, seed 0 → 10,000 ÷ 41.5 × 100 = 24,096 s = **6.7 h** — one overnight slot.

**What was sacrificed:** arm 7 reduced to 1 seed (from 3); arms 8, 9, 10 reduced to 1 seed each.
**What was not cut:** 3 seeds on the β sweep; β=4.0; the hard-negative evaluation; 100 epochs.
**Epochs restored from 60 to 100:** β=0 seed=0 at 60 epochs took best.pt at epoch 59/60; cap
was binding and would have inflated apparent synthetic benefit (see `results_discarded.csv`).

**Rendering and storage** (estimates, `[TD Part F F5]`): ~9,000 frames at 1–5 fps = 0.5–2.5 h; at
1280×720 PNG, ~15 GB — well within 680 GB free `[TD Part F]`. Not a constraint.
---

## 4. The pipeline, as a file list

**Design rule, from `[PB]`:** no plugin architectures, no config systems, no speculative abstractions.
Every file below is something one student reads top-to-bottom in a viva. Total: **4 C# scripts (~220
lines), 6 Python scripts (~370 lines), 1 Unity scene.** Arguments are `argparse` flags, state is the
filesystem, results are one CSV.

### Unity side

| File | Lines | Purpose | Why it must exist |
|---|---|---|---|
| `unity/Assets/Scenes/IndustrialFire.unity` | — | **One** HDRP industrial interior: Kenney CC0 modular walls/racks/conveyors, Poly Haven CC0 indoor HDRI, AmbientCG CC0 concrete/metal textures `[TD Part G]`. Contains ~6 pre-placed `CctvMount` transforms and ~8 `IgnitionPoint` transforms. | The scene is the asset. One scene, because scene count is not a variable under study; HDRP is required (Perception 1.0 removed URP support) and its heavier rendering cost on a GTX 1650 is a recorded constraint, not a reason for a second scene. |
| `FirePlacementRandomizer.cs` | ~70 | Each frame, pick a random `IgnitionPoint` (electrical panel, pallet stack, conveyor motor, waste bin, machine housing), move the Shuriken fire+smoke prefab there, randomize scale / emission rate / plume height. | **Highest measured impact of any technique in the review.** Structured (context-aware) placement vs uniform random: AP 52.2 vs 24.0 on KITTI Hard `[L10, LR §3]`. Review's instruction: *"place fire near plausible ignition sources (shelf, panel, machinery) — not at random screen coordinates"* `[LR §3]`. |
| `LightingRandomizer.cs` | ~50 | Randomize HDRI rotation and exposure, ceiling-fixture intensity and colour temperature, and switch random subsets of fixtures off. | **#2 measured factor.** Fixing lighting costs 6.1 AP (73.7 → 67.6) `[L15, LR §3]`; the review ranks lighting first among randomizers after placement. |
| `CctvCameraRandomizer.cs` | ~40 | Pick a random `CctvMount`, jitter yaw ±10°, tilt within 15–30°, height 4–5 m, FOV 54° vertical. | Implements the locked CCTV viewpoint constraint `[PB]` with the exact parameters in `[TD Part J]`. A stock free-camera randomizer would violate the fixed-mount scope. |
| `NuisanceRandomizer.cs` | ~60 | Nuisance mode: white non-emissive steam plumes, welding spark bursts + arc flash light, strobing orange beacon, forklift lamp sweep. **Emits no labels.** | The entire second contribution `[LR §D]`. Separate from the fire randomizer because these frames must be guaranteed label-free. |

**Material/texture/saturation randomization uses Perception's stock randomizers — no custom code.**
Saturation randomization has the single largest ablation effect in SDR `[L10, LR §3]`, and the stock
component covers it. `[JUDGMENT]` Writing our own would be pure duplication.

### Python side

| File | Lines | Purpose | Why it must exist |
|---|---|---|---|
| `scripts/solo_to_yolo.py` | ~80 | Convert Perception SOLO output → YOLO `.txt`. `--dilate 0.10` expands boxes for arm 9. Writes empty `.txt` for nuisance frames. Drops degenerate boxes. **Asserts** that ≥95 % of fire-mode frames produced at least one box. | Perception emits SOLO, Ultralytics eats YOLO `[TD Part A]`. The assertion is the early-warning system for the VFX-Graph labeling trap (§5.1) — it fails loudly on frame 200 instead of silently on frame 8,000. |
| `scripts/prepare_real.py` | ~70 | Fetch/verify D-Fire, sample the fixed 2,000-image train set and 500-image val set with a hard-coded seed, copy the official test split untouched, write `manifest.csv` with a SHA-1 per file, and **assert zero hash overlap across splits**. | Makes the "fixed real set" reproducible and is the contamination audit (§5.3). |
| `scripts/make_mix.py` | ~50 | Given `--beta` and `--seed`, build `datasets/run_b{beta}_s{seed}/` by copying the fixed real set plus a seeded sample from the synthetic pool, and write its `data.yaml`. | The one place where the independent variable is set. Deliberately dumb: copies files, writes YAML, exits. |
| `scripts/train_sweep.py` | ~60 | Loop over `(beta, seed)` pairs, call `YOLO("yolo11n.pt").train(...)`, then `.val()` on the real test split, append one row to `results.csv`. | The whole sweep. `[JUDGMENT]` A loop and a CSV append — this is what a framework would have been. |
| `scripts/eval_hardneg.py` | ~50 | Run a checkpoint over a folder of negatives at conf 0.25; every detection is by construction a false positive; report detections per image and per class. | The second contribution's measurement. Cheap because negatives need no labels. |
| `scripts/make_table.py` | ~60 | Read `results.csv`, group by arm, emit mean ± std, paired bootstrap 95 % CI vs β = 0, write `results.md` + a matplotlib β-vs-mAP curve with error bars. | Produces the paper's two tables and two figures. Bootstrap CIs are required `[L6, LR §C]`. |

### Considered and rejected — the YAGNI list

| Rejected | Why |
|---|---|
| A randomizer plugin registry / scriptable config assets | 4 randomizers, each read top-to-bottom. A registry adds indirection with zero capability. `[PB]` forbids it. |
| YAML/Hydra config framework for the sweep | Two variables (β, seed). `argparse` is the config system. |
| Custom `Dataset` / `Trainer` / model-wrapper classes | Ultralytics already has them. Wrapping them makes the code *harder* to explain in a viva. |
| MLflow / Weights & Biases / DVC | `results.csv` plus Ultralytics' own `runs/` directory. Zero budget, zero accounts, zero setup. |
| Docker / conda-lock / CI | One machine, one `pip install ultralytics` pinned to 8.4.215 `[TD Part K]`. |
| A second Unity scene, or HDRP | HDRP is now required: Perception 1.0 removed URP support (CHANGELOG.md line 96; PerceptionCamera.cs:375). The choice is HDRP or no labels. Heavier rendering on a GTX 1650 is a measured constraint (record actual fps from the pilot); it is not a reason to downgrade Perception. |
| VFX Graph fire | *"Completely invisible to Perception's segmentation pass"* `[TD Part E]`. Non-negotiable. |
| FDS → VDB physically-correct fire | VDB loaders are paid and require custom engineering; *"Not recommended for a student semester project"* `[TD Part B]`. |
| SynthDet as a starting template | Archived Dec 2024, last real commit 2021, hardcoded for groceries `[TD Part A]`. |
| Omniverse Replicator / BlenderProc / UnrealCV | Not Unity-native; and Replicator *"cannot auto-annotate physics particles"* — SYN-FIRE needed human-in-the-loop labeling because of it `[L4, TD Part A]`. |
| Unit tests for the sampler | The hash-manifest assertion in `prepare_real.py` *is* the test, and it tests the thing that would actually hurt (leakage). |
| Temporal / tracking / video export | Explicitly out of scope `[PB]`; would require frame rate, contiguous clips and track IDs `[LR §6]`. |
| A live inference demo / web app | AGPL network-copyleft exposure for no scientific gain (§5.4). |

---

## 5. Known traps

**5.1 — VFX Graph is invisible to Unity Perception.** `VisualEffectRenderer` renders via
`DrawProceduralIndirect`/GPU compute and *"do not appear in a `RendererListDesc` iterator"*; official
docs list labeling support only for MeshRenderers, SkinnedMeshRenderers and partially Terrains
`[TD Part E]`. Any fire rendered with VFX Graph contributes **zero** labels — the pipeline would silently
produce thousands of images with empty annotations. *Mitigation:* use **Shuriken `ParticleSystem`** with
Unity Labs CC0 flipbooks `[TD Part H]`, which *is* enumerated by the override-material pass
`[TD Part B/E]`; and the ≥95 % non-empty assertion in `solo_to_yolo.py` makes failure loud at pilot
scale. Verify on a 200-frame pilot in week 1 before rendering 8,000.

**5.2 — Alpha-threshold annotation tightness (the confound that could explain your whole result).**
`InstanceIdChannel.Execute()` clips pixels below `perceptionCamera.alphaThreshold`; it is binary
clipping, not blending, so *"soft fire/smoke halos below the threshold are clipped → the segmentation
mask is smaller than the visual extent"* `[TD Part E]`. Real annotators drew boxes around the visible
plume. Synthetic labels are therefore **systematically tighter** than real ones, which deflates IoU on
the real test set for reasons that have nothing to do with the domain gap `[TD Part E, LR §E]`; the
review found **no published work** characterising this for fire/smoke `[LR §E]`. *Mitigation:* report
`alphaThreshold` as a hyperparameter; run arm 9 (tight vs +10 % dilated boxes, everything else
identical); report mAP50 (tolerant) alongside mAP50-95 (tightness-sensitive) and interpret the gap
`[LR §E]`. Foreground this as an analysed threat to validity, not a footnote — the review calls that a
methodological differentiator `[LR Novelty gap]`.

**5.3 — D-Fire / HPWREN test contamination.** D-Fire includes HPWREN-sourced images prefixed
`PublicDataset`, and the AI-For-Mankind HPWREN set (737 images) comes from the same camera network;
D-Fire's README does not confirm that HPWREN images are confined to one split, and frame-level overlap
is UNVERIFIED without manual hashing `[TD Part C]`. *Mitigation:* exactly as the report recommends —
**use D-Fire's own test split as the fixed benchmark and treat AI-For-Mankind as training data only,
never as an independent test set** `[TD Part C]`. `prepare_real.py` writes a SHA-1 manifest and asserts
no hash appears in two splits; if FASDD_CV is added for training `[TD Part C]`, hash it against the test
split too.

**5.4 — AGPL-3.0.** YOLOv5/v8/v10/v11/v12/26 are all AGPL-3.0 `[TD Part D/K]`. For a university paper
with code release this is **acceptable** provided training code and weights are released under
AGPL-3.0 `[TD Part D]`. Two live hazards: serving inference over a network triggers network copyleft
`[TD Part D]`, and any spin-out requires a paid Enterprise licence (~$1k–$10k/yr) `[TD Part D]`.
*Mitigation:* declare AGPL-3.0 in a licensing paragraph `[TD Part D]`; build **no** networked demo; if
the supervisor signals commercialisation intent, switch to RT-DETR or RF-DETR (both Apache-2.0)
`[TD Part D/K]` — a decision that must be made **before** training, not after (§7).

**5.5 — Unity Perception is discontinued.** README: *"This project has been discontinued and is no
longer supported by Unity"*; compatibility 2021.3/2022.3 LTS, 2023+ untested; some randomizers break in
HDRP `[TD Part A]`. The tooling report names this the **single biggest risk** `[TD § Single Biggest
Risk]`. *Mitigation:* pin **Unity 2022.3 LTS**, freeze the Perception package version, commit the
`manifest.json` lock, and do not upgrade mid-project `[TD Part A, § Recommended Stack]`.

**5.6 — 4 GB VRAM: the safe boundary is narrower than the coco128 estimate.** coco128-measured VRAM:
YOLO26n at batch=16/imgsz=512 → 2,980 MB (1,116 MB headroom); but on the **real D-Fire dataset** the
measured first-epoch peak was **3,854 MB — only 242 MB headroom** `[TD Part F F6]`.  YOLO26n at
batch=16/imgsz=640 → 4,682 MB (overflows; WDDM pages silently — see §5.12) `[TD Part F F1]`.
The β=0 baseline at 41.5 img/s confirms no paging occurred, so batch=16/imgsz=512 is safe on this
machine with the D-Fire resolution distribution.  An **abort rule is enforced in code:** after the
first training epoch of every arm, `train_sweep.py` queries nvidia-smi and raises `RuntimeError`
if peak VRAM exceeds **3,950 MB** — stopping the arm immediately rather than letting it run for
10 h at 3.6 img/s.  If the abort fires: drop to batch=8/imgsz=512 (2,430 MB on coco128
`[TD Part F F1]`) and **re-run ALL already-completed arms at batch=8** — mixing batch sizes
across conditions invalidates the comparison.

**5.7 — Asset and dataset licence traps.** The CostiCatargiu FireAndSmoke repo has **no LICENSE file —
all-rights-reserved by default** `[TD Part C/I]`; AI-For-Mankind is CC BY-NC-SA 4.0 (non-commercial)
`[TD Part C]`; Quixel Megascans and Unity Asset Store files **cannot be redistributed in a public repo**
even though generated images can `[TD Part G]`. *Mitigation:* build the scene from the
*"minimum viable stack (fully open, redistributable)"* — Kenney CC0 + Poly Haven CC0 + AmbientCG CC0
`[TD Part G]` — and keep Megascans/Asset-Store files out of the repo via `.gitignore`. Base real data on
D-Fire (CC0) `[TD Part C]`. Record every asset's licence in a `CREDITS.md` as you add it, not at the end.

**5.8 — "Digital twin" terminology.** Covered in §1; resolved by dropping the term
`[PB § Terminology risk, LR §4]`.

**5.9 — Fire and smoke behave differently; never report only the mean.** Per-class recall diverges
sharply — flame ~0.68 vs smoke ~0.47 in `[L6]`, and reviewers require per-class breakdown `[LR §7]`.
D-Fire's own composition is lopsided (1,164 fire-only vs 5,867 smoke-only images) `[TD Part C]`.
*Mitigation:* every table reports `fire` and `smoke` separately. `[JUDGMENT]` Expect the synthetic
benefit to show up asymmetrically; that asymmetry is a result, not noise.

**5.10 — One scene means limited geometric diversity.** All domain-randomization literature uses diverse
backgrounds; the review's open question 6 asks whether a single-scene generator saturates at a *lower*
β or needs a *higher* one to compensate `[LR Open questions]`. *Mitigation:* reshuffle prop layout, HDRI
and textures per frame to maximise within-scene variety, and state single-scene geometry explicitly as
a limitation. `[JUDGMENT]` Do not fix it by building more scenes — it is a bounded limitation, and the
β-saturation question it raises is itself reportable.

**5.11 — Synthetic smoke may *increase* steam false positives.** `[JUDGMENT]` White Shuriken smoke
billboards and steam plumes are near-identical in RGB; training on more synthetic smoke could plausibly
make the detector *more* steam-trigger-happy. This must be **measured, not assumed** — and if the two
curves in §1 Option C diverge in that direction, that is the paper's most interesting finding, not a
failure. `eval_hardneg.py` on every β checkpoint is what detects it.

**5.12 — WDDM silent VRAM paging is a silent performance trap.** `[TD Part F F1/F2]` At imgsz=640/batch=16
YOLO26n uses 4,682 MB — 586 MB over the physical 4,096 MB. Windows WDDM does not raise an OOM error; it
silently pages overflow to system RAM and continues training at **4.5× slower throughput** (36 s/epoch
vs 8 s/epoch at imgsz=512 `[TD Part F F2]`). A team member who changes imgsz back to 640 "because the
papers use 640" will lose most of the week's GPU capacity with no error message and no obvious cause.
*Mitigation:* the fixed parameters in §3 set imgsz=512 and must not be changed without re-profiling on
coco128 (not coco8 — coco8 VRAM readings are worthless: 1,225 MB reported for a config that actually
consumes 4,682 MB `[TD Part F F1]`). Treat "it appears to work" as the danger signal, not the all-clear.

---

## 6. Week-by-week plan (5 weeks)

**Week 1 — Generator up, labels proven.**
Assemble the scene from CC0 assets `[TD Part G]`; pin Unity 2022.3 LTS + Perception `[TD Part A]`; write
the four C# randomizers and `solo_to_yolo.py`; render a **200-frame pilot**; eyeball 20 overlaid boxes.
In parallel (CPU, no GPU contention): `prepare_real.py`, D-Fire download, hash manifest.

> **Gate G1 (end of week 1): do ≥95 % of fire-mode pilot frames carry a non-empty, visually sane box?**
> **No →** the labeling path is broken (almost certainly trap 5.1). Switch fire to a Shader-Graph
> material on a quad `MeshRenderer`, which Perception labels cleanly `[TD Part B/E]`. If that also
> fails by day 10, **reposition to Option B** — the hard-negative paper needs no synthetic *positive*
> labels at all and can run on real data alone. Do not spend week 2 debugging a renderer.

**Week 2 — Baseline and the full render.**
Train arm 1 (β = 0, 3 seeds); **record measured seconds-per-epoch and update §3**; render the full 8,000
fire/smoke frames plus ~1,000 nuisance frames (0.5–2.6 h `[TD Part F]`); begin assembling the real
nuisance test set (licence-checked steam / welding / strobe images, fire-free).

> **Gate G2 (end of week 2): is the real-only baseline ≥ 0.70 mAP@50 on the D-Fire test split?**
> **No (< 0.60) →** the data pipeline is wrong, not the science — class mapping, letterboxing, or split
> leakage. Debug before spending a single GPU-hour on the sweep. A broken baseline makes all 29 runs
> worthless.

**Week 3 — The sweep (the GPU-heavy week).**
Arms 2–6: β = 0.25 → 4.0, 3 seeds each, ~15–31 GPU-h of overnight and daytime runs. Run
`eval_hardneg.py` on each checkpoint as it finishes (free).

> **★ DECISION GATE G3 (end of week 3) — the continue-vs-change-course gate.**
> **Does any β give Δ mAP@50 ≥ +0.01 over baseline with a 95 % bootstrap CI excluding zero?**
> - **Yes → continue as planned.** Week 4 runs the controls; the paper is Option C as designed.
> - **No → change course, do not extend the sweep.** H1 is falsified, which `[PB]` explicitly permits as
>   a reportable outcome. Re-weight the paper onto the hard-negative contribution (which does not depend
>   on H1), keep the null curve as a reported result with its CIs, and reallocate week 4's GPU-hours
>   from arm 7 to enlarging the nuisance evaluation. `[JUDGMENT]` A well-powered null result with 3 seeds
>   and bootstrap CIs in a domain where everyone assumes synthetic data helps is publishable; a
>   desperately extended sweep is not.

**Week 4 — Controls and the second contribution.**
Arms 7–10 (classical-aug matched-steps, synthetic-only, alpha-dilate ablation, YOLO26n); finish the real
nuisance set; run the full hard-negative evaluation across all checkpoints; build both curves.

**Week 5 — Write.**
`make_table.py` → tables and figures; draft with Kim et al. `[L1]` positioned in the introduction; the
limitations section covers traps 5.2, 5.5, 5.10 and single-frame scope; temporal work gets **one
sentence** `[LR §6, PB]`. Add the cost-accounting table the review says is persuasive — SYN-FIRE's
*"Preparing just 40 real images took about three days"* versus one working day for two synthetic scenes
`[L4, LR §7]`.

---

## 7. Open questions for the supervisor

1. **Title and terminology.** We recommend dropping "digital twin" for "parameterised virtual industrial
   environment" (§1). This changes how the project is pitched and may conflict with how it was
   registered or approved. **Confirm or overrule.**
2. **Is a null result acceptable?** Gate G3 may falsify H1. The brief allows it `[PB]`; we need explicit
   confirmation that a well-powered null plus the nuisance contribution satisfies the assessment
   criteria, because that answer changes week 4's plan.
3. **Licence posture: is AGPL-3.0 code release acceptable, and is there any commercialisation intent?**
   If a spin-out is conceivable, we must switch to RT-DETR/RF-DETR (Apache-2.0) **before** training, not
   after `[TD Part D/K]`.
4. **Target venue and deadline.** This sets whether we run 3 seeds or 5 (`[L13]` uses 5 repeats) and
   whether week 5 is enough writing time.
5. **Is D-Fire acceptable as the real benchmark** given that no public industrial-CCTV fire dataset
   exists `[TD Part I]`, or should we spend ~1 week manually filtering an industrial subset — at the
   cost of a smaller, non-standard test set that no one can compare against?
6. **May we assemble a real nuisance test set from CC-licensed web imagery** (steam vents, welding,
   strobes)? Some candidate sources are CC BY-NC-SA `[TD Part C]`. Any ethics or provenance approval
   needed, and is NC-licensed imagery acceptable for a research-only evaluation set?
7. **Should the ~600k-image scale of Kim et al. `[L1]` be addressed head-on?** We render ~9,000 frames.
   Our defence is that the DR literature shows saturation at ~10k images with a pretrained backbone
   `[L15, LR §3]`, so 600k is not a bar we need to clear — but the supervisor should know we are
   choosing not to compete on volume.
