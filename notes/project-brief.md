# Project Brief — Early Fire Detection System by Using Automatic Synthetic Dataset Generation Model Based on Digital Twins

## One-paragraph summary

A small university team will build a Unity-based synthetic data generation pipeline for industrial fire and smoke detection. The pipeline renders labeled RGB images from a generic virtual industrial environment (factory floor / warehouse aesthetic) using domain randomization, then combines those images with a real public fire/smoke dataset to train a YOLO detector. The core research question is whether adding synthetic images to a fixed real training set improves detection accuracy on a held-out real test set. The paper will report results across a sweep of synthetic-to-real ratios and compare against a real-data-only baseline.

---

## Research question and hypothesis

**Research question:** Does augmenting a fixed real-image training set with synthetically generated fire/smoke images improve YOLO detection accuracy on a held-out real-world test set?

**H1 (primary):** Adding synthetic fire/smoke images to the fixed real training set will improve the chosen metric on the held-out real test set relative to the real-data-only baseline.
*Falsified if:* no synthetic volume tested produces a meaningful improvement over the baseline.

**H2 (secondary — descriptive):** The improvement is non-monotonic in synthetic volume: there exists a finite optimum beyond which additional synthetic data stops helping or hurts, as the model begins fitting rendering artifacts rather than real fire appearance. Note that *locating that optimum is itself a publishable result*. H2 failing — i.e., improvement keeps rising across the full sweep — is also an interesting and reportable outcome, not a failure.

H1 is the paper's primary claim. H2 is a characterisation of the augmentation curve and does not gate the paper's conclusion.

---

## Scope — in

- Single-frame RGB fire and smoke detection (two separate classes: `fire`, `smoke`).
- Unity synthetic scene: generic industrial interior (factory floor, warehouse, storage facility aesthetic) assembled from free, open-licensed assets. Domain randomization over lighting, fire/smoke intensity, camera pose within fixed CCTV-style mount positions.
- Real data: one or more public fire/smoke detection datasets (see § Data plan).
- Training augmentation sweep: fixed real set + increasing proportions of synthetic images.
- YOLO detector (**TBD** version — see § Open decisions) fine-tuned from COCO-pretrained weights; identical starting weights for every experimental condition. (Training from scratch is not realistic at this dataset scale and is not in scope — see § Open decisions if the team wishes to revisit.)
- Evaluation on a held-out real-image test set only.
- Output: trained model weights, per-experiment metrics table, and a research paper.

---

## Scope — out

| Exclusion | Reason |
|---|---|
| Multi-frame / temporal / video detection | Combining single-frame and multi-frame contributions would constitute two separate papers' worth of work in one project. Deliberate cut, not an oversight. |
| Thermal, depth, or non-RGB sensors | Increases hardware cost and dataset complexity; RGB CCTV is the dominant deployment modality. |
| Drone or handheld camera viewpoints | Scope is fixed CCTV surveillance; moving platforms introduce motion blur and pose variation orthogonal to the research question. |
| Replicating a specific real building | No target facility; would require proprietary floor plans and site access. |
| Staging real fires for ground-truth capture | Safety and resource constraints make this impossible. |
| Paid assets or commercial tools | Zero budget. All assets and software must be free and open-licensed. |
| Plugin architectures, config systems, or speculative abstractions | Code must remain simple enough for every team member to fully explain. |

---

## Domain and application rationale

Target environment: **industrial areas** — factory floors, warehouses, chemical plants, storage facilities.

Rationale: Industrial fires can escalate from ignition to uncontrollable spread in seconds due to high fuel loads, compressed gases, and flammable materials. The reaction-time window for suppression or evacuation is narrow, making early automated detection directly valuable. CCTV infrastructure is already standard in these facilities, so a vision-based system requires no additional sensor deployment. This domain also provides visual diversity (machinery occlusion, variable lighting, steam/dust that can be confused with smoke) that makes the detection problem non-trivial and research-worthy.

---

## Data plan

### Real data
- Source: one or more public, freely licensed fire/smoke detection datasets. **TBD** — dataset selection is being researched separately (peer `lit-scout` / `repo-scout`). Candidates must include both `fire` and `smoke` annotations and must be redistributable for research.
- Split: a portion of the real dataset is reserved as a **held-out test set before any training begins** and never used for augmentation decisions.
- Remaining real images form the **fixed real training set** used as the baseline across all experiments.

### Synthetic data
- Generated in Unity from a generic industrial interior scene.
- Automatic generation: script drives randomization of fire/smoke particle parameters, lighting, and camera pose; exports annotated frames with bounding boxes in YOLO label format.
- Assets: free and open-licensed only (Unity Asset Store free tier, open-source asset packs, Sketchfab CC0).
- Volume: **TBD** — determined empirically during the sweep; upper bound constrained by workstation render time (see § Constraints).

### Combination
Training sets are formed as: `real_train + N × synthetic`, where N varies across the experimental sweep. The real training portion is held constant across all conditions so that any performance change is attributable solely to the synthetic augmentation.

---

## Experimental design

**What is held fixed across all runs:**
- Real training images (identical split, identical augmentation pipeline).
- Held-out real test set (never touched until final evaluation).
- YOLO architecture and hyperparameters (same config for all runs).
- Hardware and the identical *set* of random seeds (each condition runs with the same seeds; the number of seeds per condition is **TBD** — see § Open decisions).

**What varies:**
- Number (or ratio) of synthetic images added to the training set.
  - Minimum: 0 (baseline — real only).
  - Intermediate steps: **TBD** (e.g., 25 %, 50 %, 100 %, 200 %, … of real training set size).
  - Maximum: a mix where synthetic images constitute the majority of the training set (team intent: final mix is predominantly synthetic).

**Evaluation:**
- All models evaluated on the same held-out real test set.
- Metrics recorded per run: **TBD** (see § Success criteria).
- Comparison: each augmented model vs. real-only baseline; trend across the sweep.

---

## Success criteria

**Target:** approximately **90 % accuracy**.

**Critical open question — metric choice (must be resolved before writing results):**
The 90 % figure means very different things depending on which metric is used:

| Metric | What it measures | Published range on comparable datasets |
|---|---|---|
| mAP@50 | Mean average precision at IoU 0.50 | **TBD** — to be filled from the literature review |
| mAP@50-95 | Mean AP averaged over IoU 0.50–0.95 | **TBD** — to be filled from the literature review |
| Precision | Of all fire/smoke predictions, fraction correct | **TBD** — to be filled from the literature review |
| Recall | Of all real fire/smoke instances, fraction found | **TBD** — to be filled from the literature review |

**Decision required:** the team must (a) choose the primary metric before training begins, (b) justify the choice in the paper, and (c) calibrate the 90 % target against what comparable published work reports on comparable datasets. The target may be revised once literature benchmarks are known.

---

## Constraints

| Constraint | Detail |
|---|---|
| **Time** | A few weeks; university team project timeline. |
| **Budget** | Zero. No paid assets, APIs, cloud compute, or software licenses. |
| **Hardware** | One workstation. Specs **TBD** — being probed separately; will determine maximum synthetic generation throughput and training time per run. |
| **Camera / sensor** | RGB only. Fixed CCTV-style viewpoints. Resolution and frame rate **TBD** — being researched separately; target is to match typical industrial surveillance camera specs. |
| **Code simplicity** | Every component must be explainable by any team member. No plugin architectures, no configuration systems designed for imagined future needs, no clever abstractions. Prefer obvious and boring over general and clever. |
| **Open-source only** | Unity (free tier), Python, Ultralytics YOLO, standard CV libraries. All dataset licenses must permit research use. |

---

## Open decisions

Track these to closure before finalizing the paper.

- [ ] **Metric:** Which primary metric does the 90 % target refer to? (mAP@50, mAP@50-95, precision, recall, or F1?) Decide before training.
- [ ] **YOLO version:** Which Ultralytics YOLO version will be used? **TBD** — research separately; pin the exact version in the paper.
- [ ] **Real dataset(s):** Which public dataset(s) will be used? **TBD** — verify licenses, annotation quality, and class coverage (fire + smoke both needed).
- [ ] **Camera specs:** What resolution and frame rate will synthetic renders target? **TBD** — match to typical industrial CCTV specs once researched.
- [ ] **Workstation specs:** CPU, GPU, RAM. **TBD** — determines render throughput and training time estimates.
- [ ] **Synthetic volume sweep steps:** What exact ratios / absolute counts to test? Decide after baseline training time is known.
- [ ] **Train/val/test split ratios:** Exact proportions for the real dataset split.
- [ ] **Terminology:** "Digital twin" vs. "parameterised virtual environment" — see § Terminology risk below.
- [ ] **Baseline augmentation policy:** Standard YOLO augmentations (flip, HSV, mosaic) — will these be applied to real images only, synthetic only, or both? Must be consistent across all runs.
- [ ] **Fire/smoke asset sources:** Confirm open licenses for all Unity particle systems and 3D assets used.
- [ ] **Training initialisation:** Default is fine-tuning from COCO-pretrained weights with identical starting weights for every condition. Revisit only if a principled reason emerges.
- [ ] **Seeds per condition:** How many independent training runs per synthetic volume level? 3 is the common minimum for reporting mean ± std. Each additional seed multiplies total training time — budget this explicitly against the few-weeks timeline before committing.

---

## Terminology risk: "digital twin"

The paper title uses "digital twin," but the system does not replicate a specific real facility. No floor plans, sensor feeds, or operational data from a real building are involved. The environment is a **generic industrial scene** assembled from available assets with domain randomization.

**Risk:** reviewers familiar with digital twin literature (which typically implies a live, bidirectionally synchronized model of a specific physical system) may challenge the terminology.

**Options — the team must choose one before writing the paper:**

1. **Retain "digital twin"** and frame it loosely as a virtual replica of a *class* of industrial environments rather than a specific building. Acknowledge the limitation explicitly.
2. **Reframe as "parameterised virtual industrial environment"** or "synthetic data generation via virtual environment." More defensible; less eye-catching.
3. **Hybrid:** use "digital twin-inspired" or "digital twin-based methodology" in the title/abstract, with a clear caveat in the methodology section.

This is a terminology decision, not a technical one. It affects how the contribution is positioned and how it will be received. **Resolve before drafting the paper.**
