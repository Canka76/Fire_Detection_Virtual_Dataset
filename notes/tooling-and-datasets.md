# Fire Detection Digital-Twin: Tooling & Dataset Inventory

> Generated: 2026-11-23. All links verified via web search; unverified entries are marked **UNVERIFIED**. Dead/stale projects are labeled **DEAD/STALE**.

---

## Part A — Unity Synthetic Data Generation Tooling

### Unity Perception Package
| Field | Value |
|---|---|
| Repo | https://github.com/Unity-Technologies/com.unity.perception |
| Maintainer | Unity Technologies (community only now) |
| License | Apache-2.0 |
| Last commit | Nov 2024 |
| Stars | ~999 |
| Unity compatibility | 2021.3 LTS, 2022.3 LTS (2023+ untested) |
| Status | ⚠️ **DISCONTINUED** — README states: "This project has been discontinued and is no longer supported by Unity. Use GitHub issues for community support." |

**What it gives us:** Randomizers (lighting, camera pose, material, background, scatter), instance segmentation labeler that produces pixel-accurate masks → COCO JSON ground truth automatically; also outputs YOLO-compatible bounding boxes via the SOLO format converter. **What it costs us:** Officially dead; no Unity 6 support guarantee; community PRs only; stuck at preview status forever; some randomizers break in HDRP.

---

### Unity SynthDet
| Field | Value |
|---|---|
| Repo | https://github.com/Unity-Technologies/SynthDet |
| Maintainer | Unity Technologies |
| License | Apache-2.0 |
| Last commit | Dec 2021 (archived Dec 5 2024) |
| Stars | ~401 |
| Status | ⚠️ **DEAD/STALE** — archived Dec 2024, last real code commit 2021 |

**What it gives us:** A complete worked example of Perception-based foreground object paste onto random backgrounds with COCO labels; useful as a reference architecture. **What it costs us:** Hardcoded for grocery/product detection, archived, requires significant refactoring to adapt to fire/smoke.

---

### Unity Simulation (Cloud) & Unity Simulation Pro
| Field | Value |
|---|---|
| Status | ⚠️ **DEPRECATED** — Unity Simulation (cloud run service) deprecated Dec 2023, no longer available. Unity Simulation Pro (USP, local high-performance runtime) is still installable as of 2024 but receives no updates. |
| Docs URL | https://docs.unity3d.com/Simulation/manual/index.html |

The docs page itself states: *"Unity Simulation is deprecated as of December 2023, and is no longer available."* Unity Simulation Pro (the on-prem variant) survives as an installer package but Unity's CV team was disbanded. **Do not build on this stack.**

---

### NVIDIA Omniverse Replicator
| Field | Value |
|---|---|
| Docs | https://docs.omniverse.nvidia.com/extensions/latest/ext_replicator.html |
| Maintainer | NVIDIA |
| License | NVIDIA Omniverse License Agreement (free for research/non-commercial; commercial requires agreement) |
| Platform | Omniverse Kit / Isaac Sim (USD-based, Python API) |
| Status | ✅ Active, well-maintained |

**What it gives us:** Physically-based rendering (RTX path tracing), Python-scriptable domain randomizers (lighting, materials, camera, scatter, physics), COCO/custom output writers, tight Isaac Sim integration for robotics scenes; outputs bounding boxes and semantic/instance segmentation natively. **What it costs us:** Not Unity-native (requires Omniverse + Isaac Sim install, ~20 GB); fire/smoke VFX must be authored in USD/Omniverse format, not Unity's particle system; steeper learning curve than Unity Perception.

---

### BlenderProc
| Field | Value |
|---|---|
| Repo | https://github.com/DLR-RM/BlenderProc |
| Maintainer | DLR (German Aerospace Center) |
| License | GPL-3.0 |
| Stars | ~3,400+ |
| Status | ✅ Active |

**What it gives us:** Python pipeline on top of Blender; full randomization (lighting, materials, camera, objects), outputs COCO JSON + depth + normals + instance segmentation; YOLO conversion straightforward from COCO output; photorealistic via Cycles/EEVEE. **What it costs us:** Not Unity; GPL-3.0 means any code linking BlenderProc must also be GPL (check if your pipeline code will be published); Blender fire/smoke simulations (Mantaflow) are slow to bake.

---

### UnrealCV
| Field | Value |
|---|---|
| Repo | https://github.com/unrealcv/unrealcv |
| Maintainer | unrealcv community |
| License | MIT |
| Stars | ~2,225 |
| Unity compat | Unreal Engine 4/5 plugin |
| Status | ✅ Active (default branch: 5.2) |

**What it gives us:** Python client + UE plugin for capturing RGB, depth, surface normals, instance segmentation masks from running UE5 games; MIT license is clean. **What it costs us:** Requires UE5 (not Unity); fire VFX must be authored in Niagara; label export format is custom (manual COCO/YOLO conversion needed); community-maintained, not enterprise-backed.

---

### AirSim / Colosseum
| Field | Value |
|---|---|
| AirSim repo | https://github.com/microsoft/AirSim |
| AirSim status | ⚠️ **DEAD/STALE** — Microsoft archived in 2022; no commits since Jul 2022 |
| Colosseum (fork) | https://github.com/CodexLabsLLC/Colosseum |
| Colosseum license | MIT |
| Colosseum status | Active fork, drone/robotics focus |

**What it gives us (Colosseum):** Drone simulation with camera sensors and segmentation masks; could place fire in scene and fly drones. **What it costs us:** Designed for navigation, not synthetic data labeling; no built-in annotation pipeline; Niagara/UE5 fire VFX needed separately.

---

### Format / Feature Summary

| Tool | COCO out-of-box | YOLO out-of-box | Randomizers | Pixel-accurate bbox | Unity-native |
|---|---|---|---|---|---|
| Unity Perception | ✅ SOLO→COCO | ✅ via converter | ✅ | ✅ (instance seg) | ✅ |
| SynthDet | ✅ | ✅ | ✅ | ✅ | ✅ |
| Omniverse Replicator | ✅ | ✅ | ✅ | ✅ | ❌ |
| BlenderProc | ✅ | via script | ✅ | ✅ | ❌ |
| UnrealCV | ❌ custom | ❌ manual | partial | ✅ (masks) | ❌ |

---

## Part B — Fire & Smoke VFX / Simulation Assets for Unity

### Unity VFX Graph (built-in)
- **Cost:** Free, included with Unity URP/HDRP
- **License:** Unity EULA
- **What it gives:** GPU-accelerated particle simulation; supports 6-way lighting for volumetric smoke (Unity blog Jan 2023); can render convincing smoke plumes with flipbook textures. Compatible Unity 6 / 2022.3 LTS.
- **Bounding box:** ❌ VFX particles live on GPU; Unity Perception's instance segmentation labeler cannot directly label a VFX Graph effect unless it has a mesh-based renderer override. Workaround: use a proxy bounding box collider/GameObject as the labeled entity, or capture CPU-side particle bounding volumes.

### Unity Particle System (built-in Shuriken)
- **Cost:** Free
- **License:** Unity EULA
- **What it gives:** CPU-based particles; slower but easier to introspect; fire/smoke via texture sheets. Compatible with all Unity versions.
- **Bounding box:** ✅ **Partial** — `ParticleSystemRenderer` IS captured by Perception's override-material pass (it is a standard SRP Renderer). Alpha is binary-clipped at `perceptionCamera.alphaThreshold`. Labels cover the opaque particle core; soft halos below threshold are excluded. See Part E for full analysis. This is correct behaviour and usable for training.

### Unity Asset Store — Paid Fire/Smoke Packages
> ⛔ **ALL PAID — EXCLUDED from this project (zero budget).** Listed for reference only; see Part H for free alternatives.

| Package | Price | Notes |
|---|---|---|
| UNI VFX: Realistic Explosions, Fire & Smoke | ~$30–50 | PAID — excluded |
| Realistic Fire VFX (VFX Graph) | ~$20–40 | PAID — also not labelable (VFX Graph) |
| Ultra Realistic Fire and Smoke | ~$15 | PAID — excluded |
| GPU Fire VFX – Wraps Any Mesh | UNVERIFIED | PAID — excluded |
| EmberGen (JangaFX) | $300 indie / $3,000 studio | PAID — no free tier — excluded |

### Open-Source Fire/Smoke Shaders
- **Unity Shader Graph fire shaders:** Community-contributed, MIT or unlicensed; typically procedural flame on quad mesh — **these CAN be labeled pixel-accurately** by Perception's instance segmentation because they render to a mesh.
- Search: `site:github.com unity fire shader graph` — multiple community repos exist (UNVERIFIED star counts); MIT or no license stated.

### Volumetric Smoke Solutions
- **Unity HDRP Volumetric Clouds / Local Volumetric Fog:** Built-in HDRP, free; can approximate smoke density but not dynamically billowing smoke at close range.
- **Volumetric Smoke (third-party):** Various Asset Store options; cost $20–80; none are open-source. **EXCLUDED — PAID.**
- **Bounding box:** Volumetrics render as screen-space post-process; no mesh → no automatic pixel-accurate label. Must use proxy bounds.

### Physically-Based Fire Spread Simulators (FDS)
- **FDS (Fire Dynamics Simulator):** https://github.com/firemodels/fds — NIST, open-source (BSD-like NIST license). Simulates realistic fire/smoke physics (CFD-based). Last commit: active 2024.
- **FDS → Unity bridge:** No maintained out-of-the-box bridge. VDB loader Unity plugins cost ~$30–60 on the Asset Store. **EXCLUDED — PAID and requires custom engineering.** Not recommended for a student semester project.
- **Bounding box from FDS:** FDS gives you ground-truth fire/smoke volumetric extent, so you could compute axis-aligned bounding boxes from the simulated volume grid — this is **the most physically correct labeling** approach but requires custom code.

### Automatic Pixel-Accurate Labeling Summary
| Approach | Pixel-accurate bbox possible | Method |
|---|---|---|
| Mesh-based fire shader (Shader Graph on quad/mesh) | ✅ | Unity Perception instance segmentation labeler |
| Shuriken Particle System | ⚠️ Partial — depends on alpha threshold | ParticleSystemRenderer IS a standard Renderer; override material pass captures it, but alpha threshold clips semi-transparent edges |
| VFX Graph | ❌ Not labeled | GPU compute dispatch bypasses SRP RendererList; invisible to Perception entirely |
| Volumetric fog/smoke | ❌ | No mesh; must use manual proxy |
| FDS + VDB render | ✅ with custom code | Derive bbox from voxel grid |

**Recommended approach for automatic labeling:** Render fire/smoke using Shader Graph materials on meshes (or particle systems with mesh-based overdraw) + Unity Perception instance segmentation labeler. The Perception package's `SemanticSegmentationLabeler` and `BoundingBox2DLabeler` will then produce accurate ground truth automatically.

---

## Part C — Real Fire/Smoke Datasets

> **Key:** bbox = bounding box annotated, mask = pixel segmentation, img-lvl = image-level classification only. YOLO-ready = bbox annotations + YOLO `.txt` format available or trivially converted.

| Dataset | Images / Videos | Classes | Annotation | Resolution | License | Download URL | Notes |
|---|---|---|---|---|---|---|---|
| **D-Fire** | 21,527 images (1,164 fire-only / 5,867 smoke-only / 4,658 fire+smoke / **9,838 none**) | fire, smoke | **bbox** (YOLO format) | varies | **CC0 1.0 Universal** (GAIA-owned images; `PublicDataset`-prefixed images — from HPWREN, FESB Wildfire Observers, FireNet — remain under their original providers' terms; check before commercial use) | https://github.com/gaiasd/DFireDataset | ✅ YOLO-ready; 14,692 fire boxes + 11,865 smoke boxes; 9,838 hard-negative images (sunsets, non-fire scenes); pre-split train/val/test provided but source-disjointness of HPWREN images across splits UNVERIFIED — see contamination warning below |
| **FASDD** | 122,634 total samples: FASDD_CV 95,314 (surveillance/web) + FASDD_UAV 25,097 (drone) + FASDD_RS 2,223 (satellite) | fire, smoke | **bbox** (YOLO, VOC, COCO, TDML all shipped) | varies (CV: 78–10,600 px wide; UAV: 4:3–16:9 aspect; RS: ~1,000×1,000) | CC BY-SA 4.0 (ScienceDB page) | https://github.com/openrsgis/FASDD (pointer) → data at doi:10.57760/sciencedb.j00104.00103 | ✅ bbox; paper: Wang et al., *Geo-spatial Information Science* 28(2) 511–526 **2025**, doi 10.1080/10095020.2024.2347922; FASDD_CV (95k) is the relevant subset; FASDD_RS is satellite imagery, not useful for our use case |
| **FLAME (original)** | ~39,000 frames (video) | fire / no-fire | **img-lvl** (+ segmentation masks) | 1920×1080 | IEEE DataPort (open access) | https://ieee-dataport.org/open-access/flame-dataset-aerial-imagery-pile-burn-detection-using-drones-uavs | ⚠️ Image classification + segmentation masks, NOT detection bbox; aerial drone; wildfire |
| **FLAME 2** | video pairs (IR + visible) | fire / no-fire | **img-lvl** (frame classification) | HD | IEEE DataPort (open access) | https://ieee-dataport.org/open-access/flame-2-fire-detection-and-modeling-aerial-multi-spectral-image-dataset | ⚠️ No bbox; IR+RGB pair; aerial prescribed burn; useful for multi-spectral later work |
| **FLAME3 / FLAME2-DT** | UNVERIFIED | UNVERIFIED | UNVERIFIED | UNVERIFIED | UNVERIFIED | https://ieee-dataport.org/documents/flame2-dt (enhanced version) | Enhanced FLAME2 with multi-modal annotations; details unverified |
| **Furg Fire Dataset** | ~15 videos | fire | pixel-level mask | varies | UNVERIFIED | https://github.com/steffensbola/furg-fire-dataset | ⚠️ Video; no bbox; for video-based detection algorithms |
| **BoWFire** | 226 images | fire | pixel mask | varies | CC BY 4.0 | https://universe.roboflow.com/numidai/bowfire-ytmef (Roboflow mirror) | ⚠️ Segmentation only, no bbox; small dataset |
| **VisiFire** | ~600 images + videos | fire, smoke | **img-lvl** | varies | Research only (UNVERIFIED) | http://www.visfire.eu (UNVERIFIED — may be offline) | Turkish research dataset; image-level labels only; hard to obtain |
| **FiSmo** | ~16,926 images + videos | fire, smoke, explosion | none (raw frames) | varies | Unknown | https://github.com/mtcazzolato/dsw2017 | ⚠️ Compilation from YouTube; no annotations; would require relabeling |
| **AI For Mankind / HPWREN Wildfire Smoke** | 737 images | smoke | **bbox** | varies | CC BY-NC-SA 4.0 | https://github.com/aiformankind/wildfire-smoke-dataset | ✅ bbox; smoke only; wildfire smoke early detection; NC license limits commercial use |
| **Foggia / MIVIA Fire Videos** | 31 videos | fire, smoke | video-level (some frame-level) | varies | Request required | https://mivia.unisa.it/datasets/video-analysis-datasets/fire-detection-dataset | ⚠️ Email request to obtain; no bbox; classic benchmark for video fire detection |
| **CostiCatargiu FireAndSmoke Dataset** | 22,970 images (15,812 day + 7,158 night) | fire, smoke, **other** | **bbox** (YOLO format via Roboflow) | varies | **No LICENSE file in repo — all-rights-reserved by default**; dataset hosted publicly on Roboflow (https://universe.roboflow.com/catargiuconstantin/firesmokedataset) | https://github.com/CostiCatargiu/NEWFireSmokeDataset_YoloModels | ✅ YOLO-ready; **3 classes**: fire, smoke, `other` (deliberate hard negatives: sunsets, street lamps, headlights, emergency lights, screen glows — a strength for reducing false positives); **no paper cited in repo** (prior "Sensors 2024" claim was erroneous — UNVERIFIED); metrics on Google Drive; 34 stars |
| **Roboflow Universe — Fire Detection (various)** | Varies (3k–20k per dataset) | fire, smoke | **bbox** | varies | CC BY 4.0 (most) | https://universe.roboflow.com/search?q=fire+smoke | ✅ YOLO export available; heterogeneous quality; D-Fire mirrored here; many community datasets |
| **Kaggle Fire Datasets (various)** | Varies | fire, smoke | img-lvl or bbox | varies | varies | https://www.kaggle.com/search?q=fire+detection | Quality varies; check individual dataset for bbox annotations |
| **MS-FSDB (Multi-Scene Fire and Smoke)** | Aggregated multi-scene | fire, smoke | **bbox** | varies | MIT | https://github.com/XiaoyiHan6/MS-FSDB | ✅ Benchmarks 5 public FSD datasets unified; weights require email request |


### ⚠️ D-Fire / HPWREN Contamination Warning
D-Fire explicitly includes images from HPWREN (UC San Diego wildfire camera time-lapses) prefixed `PublicDataset`. The "AI For Mankind / HPWREN Wildfire Smoke" dataset (737 images) is derived from the same HPWREN camera network. **If you train on D-Fire and evaluate on the AI For Mankind HPWREN dataset — or vice versa — you risk test-set contamination from overlapping source cameras, times, or even identical frames.** The D-Fire README states a pre-split train/val/test set is provided, but does not state that HPWREN-sourced images are confined to any particular split. Whether the specific frames overlap between D-Fire and the AI For Mankind dataset is UNVERIFIED without manual image hashing. **Recommendation:** use D-Fire's own test split as your fixed evaluation benchmark, and treat the AI For Mankind dataset as additional training data only, not as an independent test set.

- **Best for video extension:** FLAME + MIVIA videos (need frame-level annotation)
- **Smoke-only:** AI For Mankind (note NC license)
- **Avoid without relabeling:** FiSmo, VisiFire, BoWFire (no bbox), FLAME1/2 (img-lvl)

---

## Part D — YOLO Fire Detection Reference Implementations

### Key Repositories

| Repo | Stars | YOLO ver | Dataset | Reported metrics | License | Weights published |
|---|---|---|---|---|---|---|
| https://github.com/Abonia1/YOLOv8-Fire-and-Smoke-Detection | ~243 | YOLOv8 | Custom Roboflow fire dataset | mAP50 ~0.85 (stated in blog) | MIT | ❌ No weights in repo |
| https://github.com/MuhammadMoinFaisal/FireDetectionYOLOv8 | ~181 | YOLOv8 | Roboflow fire dataset | UNVERIFIED | UNVERIFIED | ❌ |
| https://github.com/CostiCatargiu/NEWFireSmokeDataset_YoloModels | 34 | YOLOv5–10, NAS | Own 22,970-image dataset (Roboflow); 3 classes: fire, smoke, other | Metrics images on Google Drive (see repo); no published paper | **No LICENSE file (all-rights-reserved)** | ✅ via Roboflow download script |
| https://github.com/X-Men01/YOLOv10-Fire-and-Smoke-Detection | ~30 | YOLOv10 | UNVERIFIED | UNVERIFIED | UNVERIFIED | UNVERIFIED |
| https://github.com/XiaoyiHan6/MS-FSDB | UNVERIFIED | Multiple | 5 public FSD datasets | Benchmarked (see repo) | MIT | ✅ via email |

### Ultralytics YOLO Licensing (Critical for University Publication)

**YOLOv5, v8, v10, v11, v12:** All licensed under **AGPL-3.0** (changed from prior versions on 14 April 2023).

**AGPL-3.0 implications:**
- ✅ **For university research / paper publication:** You can train and publish results freely. AGPL-3.0 is compatible with open academic publication as long as you release your training code and model weights under AGPL-3.0 — standard for most academic repos.
- ⚠️ **If you serve inference over a network (API/app):** AGPL-3.0 requires you to offer all users the source code of your networked application. This is the "network copyleft" clause.
- ⚠️ **If the university wants to spin out / commercialize:** Requires Ultralytics Enterprise license (paid). Budget ~$1k–$10k/year depending on usage.
- **Practical verdict:** For a university research paper with open-source code release, AGPL-3.0 is acceptable. Flag it in the paper's ethics/license section.

### Permissively Licensed Alternatives

| Model | License | Repo | Notes |
|---|---|---|---|
| **RT-DETR v1/v2** (Baidu, PaddlePaddle/PyTorch) | Apache 2.0 | https://github.com/lyuwenyu/RT-DETR | CVPR 2024; competitive with YOLOv8; no network copyleft |
| **RF-DETR** (Roboflow) | Apache 2.0 (rfdetr package) | https://github.com/roboflow/rf-detr | ICLR 2026; SOTA COCO; fine-tuning focus |
| **mmdetection** (OpenMMLab) | Apache 2.0 | https://github.com/open-mmlab/mmdetection | Full suite including YOLO variants; Apache 2.0 |
| **YOLOv4** (Alexey Bochkovskiy) | MIT | https://github.com/AlexeyAB/darknet | Older but MIT-clean; less maintained |
| **YOLO-NAS** (Deci AI) | ⚠️ Non-commercial only | — | Avoid for any commercial downstream |

---

## Recommended Starting Stack

> Updated for locked scope: industrial CCTV, fire+smoke, RGB, zero budget, GTX 1650, student-explainable.

### 1. Synthetic Generator: Unity 2022.3 LTS + Unity Perception (community-maintained, discontinued upstream)
Perception is the only mature Unity-native pipeline with automatic bbox output and randomizers. Pin to Unity 2022.3 LTS. VFX rendering: use **Shuriken Particle System** with Unity Labs CC0 flipbook textures (fire + smoke, fully redistributable) for labeled output. Do not use VFX Graph (invisible to Perception). Environment: Kenney CC0 props + Poly Haven CC0 HDRIs + AmbientCG CC0 textures = fully open-source, redistributable scene stack.

### 2. Fire/Smoke VFX: Shuriken + Unity Labs CC0 Flipbooks + Blender Mantaflow
Unity Labs fire/smoke flipbooks (CC0, https://unity.com/blog/engine-platform/free-vfx-image-sequences-flipbooks) drive Shuriken billboards → Perception labels them automatically at `alphaThreshold`. For varied smoke, bake Blender Mantaflow simulations to additional sprite sheets at zero cost.

### 3. Real Data Baseline: FASDD_CV + D-Fire
- **FASDD_CV** (95,314 images, surveillance + UAV, YOLO/COCO/VOC all shipped, CC-BY-SA 4.0) — largest accessible bbox dataset; use the surveillance camera subset.
- **D-Fire** (21,527 images, CC0, YOLO format, 9,838 hard negatives) — most commonly benchmarked; use its published test split as the fixed evaluation set.
- Combine for training; sweep synthetic:real ratios (0%, 25%, 50%, 75%, 100% synthetic added on top of fixed real set) to answer the research question.

### 4. Detector: YOLO26n primary, YOLO11n comparison (GTX 1650 / batch=16 / imgsz=512 / AGPL-3.0)
`pip install ultralytics; yolo detect train model=yolo26n.pt data=fire.yaml epochs=100 imgsz=512 batch=16 device=0`

**imgsz=512 is mandatory on this GPU** — batch=16 at imgsz=640 overflows VRAM (4,682 MB measured > 4,096 MB physical) and degrades training speed by 4.5×. At imgsz=512, peak VRAM is 2,980 MB (safe) and throughput is 16.0 img/s. See Part F for all measurements.

### 5. Virtual Camera: 1280×720 render → 512×512 YOLO input
Matches industrial CCTV specs (4 mm lens ≈ 90° HFOV at 16:9; 4–5 m mounting height; 15–30° tilt). **Training imgsz=512** (not 640 — see Part F). Render at 1280×720 PNG; YOLO resizes internally to 512×512 with letterboxing. Keeps storage at ~80 GB for 50k frames. See Part J for all parameters.

### 6. Research Question Framing: Fixed real + increasing synthetic
Hold real training data fixed (D-Fire train split + FASDD_CV surveillance train subset). Add synthetic frames at increasing counts. Report mAP@50 and mAP@50:95 on D-Fire test split across all conditions.

---

### Single Biggest Risk
**Unity Perception is officially discontinued and may break in Unity 6 / future LTS.** Pin to Unity 2022.3 LTS, freeze the Perception package version. The second constraint: **Shuriken labels cover the opaque particle core only** (alpha threshold clipping) — synthetic smoke labels will be systematically tighter than human-drawn real labels, introducing a confound in IoU comparisons. Report `alphaThreshold` as a hyperparameter and include a sensitivity analysis. These two risks together should appear as a Limitations section in the paper.

---

## Part E — Labeling Semi-Transparent Fire/Smoke: What Perception Can Actually Do

### How Perception's Segmentation Labeler Works (Source-Code Analysis)

The segmentation pipeline is built around `InstanceIdChannel` ([source](https://github.com/Unity-Technologies/com.unity.perception/blob/main/com.unity.perception/Runtime/GroundTruth/Sensors/Channels/InstanceIdChannel.cs)). It works as follows:

1. A `RendererListDesc` is built over all visible renderers in the scene with `renderQueueRange = RenderQueueRange.all` and `overrideMaterial = s_InstanceIdIndexMaterial` (the `Perception/InstanceIdIndex` shader).
2. The SRP draws this renderer list into a floating-point render texture. Each rendered pixel writes the instance ID of the labeled object it belongs to.
3. A compute shader converts float→uint, then `SemanticSegmentationLabeler` maps instance IDs to colors via a lookup buffer.
4. The result is read back from GPU and saved as a PNG.

**Alpha threshold:** `InstanceIdChannel.Execute()` calls `cmd.SetGlobalFloat(k_AlphaThreshold, perceptionCamera.alphaThreshold)` before drawing. The `_AlphaThreshold` property is **exposed on the `PerceptionCamera` component** — it is a configurable per-camera value. The `InstanceIdIndex` shader uses it to `clip()` pixels whose source alpha is below the threshold, so semi-transparent edges are discarded rather than blended. This is binary clipping, not soft blending: a pixel either survives or becomes background.

### What Gets Labeled: Shuriken vs VFX Graph

**Shuriken Particle System (`ParticleSystemRenderer`):** `ParticleSystemRenderer` is a subclass of `Renderer` and IS enumerated by SRP's `RendererListDesc`. When the override material pass runs, each particle quad/mesh is rendered with the `InstanceIdIndex` shader. Result: the labeled parent GameObject's color is painted onto all particle quads where alpha ≥ `alphaThreshold`. Soft fire/smoke halos below the threshold are clipped → the segmentation mask is smaller than the visual extent, biased toward the opaque core. The bbox derived from this mask will under-estimate the visible plume boundary — by how much depends on `alphaThreshold`.

**VFX Graph (`VisualEffectRenderer`):** VFX Graph renders via `DrawProceduralIndirect` / GPU compute dispatch. These calls **do not appear in a `RendererListDesc` iterator** — the SRP renderer list only enumerates objects registered through the standard `Renderer` path. `VisualEffectRenderer` is not a `MeshRenderer` or `ParticleSystemRenderer`. **VFX Graph output is completely invisible to Perception's segmentation pass.** No fire or smoke rendered by VFX Graph will appear in segmentation images or contribute to bounding boxes. This is confirmed by:
- The official documentation at `GroundTruthLabeling.md`: *"Labeling is supported on MeshRenderers, SkinnedMeshRenderers, and partially supported on Terrains."* — VFX Graph is absent from this list. ([source](https://github.com/Unity-Technologies/com.unity.perception/blob/main/com.unity.perception/Documentation~/GroundTruthLabeling.md))
- The `InstanceIdChannel` source, which only draws a `RendererList` — no special handling for VFX or particle compute passes.

No GitHub issue in the Perception tracker specifically names VFX Graph as the cause (searched open/closed issues); the absence of discussion likely reflects that practitioners never attempted it, not that it works. No workaround was found in the issue tracker or Unity forums that actually solves VFX Graph labeling without replacing VFX Graph with a mesh-based renderer.

### The Smoke Boundary Problem

Real-dataset annotators drew bounding boxes by eye around the visible smoke plume — an inherently subjective boundary on a semi-transparent gradient. Perception's alpha-threshold approach draws the box around the opaque core (pixels above threshold), not the visible extent. This means:

- **Synthetic labels will be systematically tighter** than real-dataset labels for the same smoke density.
- The mismatch is a confound in any synthetic→real transfer study: lower IoU on the real test set may partly reflect annotation-convention mismatch rather than domain gap.
- **This is a genuine, unreported methodological issue for fire/smoke synthetic data work and is a citable finding.** The threshold choice (`perceptionCamera.alphaThreshold`) should be reported as a hyperparameter; ablating it is straightforward.

### Verdict and Architecture Implications

| Renderer | Labeled by Perception? | Label quality for smoke/fire |
|---|---|---|
| `MeshRenderer` with Shader Graph fire material | ✅ Yes | Good; alpha-threshold clips transparent glow |
| `ParticleSystemRenderer` (Shuriken) | ✅ Partial | Opaque core only; halos clipped at `alphaThreshold` |
| `VisualEffectRenderer` (VFX Graph) | ❌ No | Completely invisible; zero label contribution |
| Proxy `MeshRenderer` bounding volume | ✅ Yes | Crude; not pixel-accurate |

**Nobody has cleanly solved automatic pixel-accurate labeling of volumetric, semi-transparent fire/smoke in Unity Perception.** The only fully automatic path is Shuriken particles + careful `alphaThreshold` tuning, accepting that labels cover the opaque core rather than the visible plume. For the paper, this should be discussed as a limitation with a sensitivity analysis over `alphaThreshold` values.

---

## Part F — Target Hardware & Measured Training Performance

> Hardware probed 2026-11-23. All training numbers are **measured on this machine**, not estimated. Measurement method stated for each number.

### Hardware

| Item | Value |
|---|---|
| GPU | NVIDIA GeForce GTX 1650 |
| VRAM | 4,096 MB physical |
| Driver | 617.42 (WDDM) |
| CUDA UMD | 13.4 |
| Installed | torch 2.5.1+cu121 (`pip install torch torchvision --index-url https://download.pytorch.org/whl/cu121`); ultralytics 8.4.216 |
| System RAM | 16 GB |
| H: Drive free | 680 GB (319 GB used) |

---

### F1. VRAM Measurements

**Method:** `torch.cuda.reset_peak_memory_stats()` before training, `torch.cuda.max_memory_allocated()` after. Runs of 3–5 epochs on two datasets: coco8 (8 training images) and coco128 (128 training images).

**Critical finding:** coco8 VRAM numbers are NOT predictive of real training VRAM. The augmentation pipeline (mosaic, random flip, HSV jitter) and dataloader prefetch buffers activate fully only on datasets > ~8 images. Always use coco128 or larger for VRAM profiling.

| Model | Batch | imgsz | Dataset | Peak VRAM (measured) | Fits in 4096 MB? |
|---|---|---|---|---|---|
| YOLO26n | 16 | 640 | coco8 (8 img) | 1,225 MB | ✅ |
| YOLO26n | 16 | 512 | coco8 (8 img) | 822 MB | ✅ |
| YOLO26n | 16 | 416 | coco8 (8 img) | 632 MB | ✅ |
| YOLO11n | 16 | 640 | coco8 (8 img) | 1,105 MB | ✅ |
| **YOLO26n** | **16** | **640** | **coco128 (128 img)** | **4,682 MB** | **❌ VRAM overflow — WDDM pages to system RAM** |
| **YOLO26n** | **16** | **512** | **coco128 (128 img)** | **2,980 MB** | **✅ 1,116 MB headroom** |
| **YOLO26n** | **16** | **416** | **coco128 (128 img)** | **2,086 MB** | **✅ 2,010 MB headroom** |
| **YOLO26n** | **8** | **640** | **coco128 (128 img)** | **2,430 MB** | **✅ 1,666 MB headroom** |
| **YOLO11n** | **16** | **640** | **coco128 (128 img)** | **4,004 MB** | **⚠️ 92 MB headroom — risky for real datasets** |

**Why YOLO26n at b16/sz640 is 4,682 MB:** This exceeds physical VRAM. Windows WDDM silently pages overflow to system RAM rather than raising OOM. The model still runs but is severely memory-bandwidth limited — which explains the anomalously slow 36s/epoch measured below (see F2). On Linux, this configuration would OOM immediately.

**Why YOLO11n at b16/sz640 (4,004 MB) is risky:** Only 92 MB headroom. A real fire dataset with more image diversity than coco128 may push this over the limit. Not recommended.

**Recommended VRAM-safe configuration: YOLO26n, batch=16, imgsz=512.** 2,980 MB leaves 1,116 MB headroom — comfortable for datasets of any size.

---

### F2. Speed Measurements (seconds per epoch on coco128)

**Method:** Wall-clock time for 5 epochs on coco128 (128 training images), divided by 5. coco128 has 128/batch batches per epoch at each batch size.

| Model | Batch | imgsz | s/epoch (measured) | img/s (derived: 128/s_per_epoch) | Note |
|---|---|---|---|---|---|
| YOLO26n | 16 | 640 | 36 s | 3.6 img/s | ❌ VRAM overflow — speed degraded by WDDM paging |
| YOLO26n | 16 | 512 | **8 s** | **16.0 img/s** | ✅ Recommended config |
| YOLO26n | 16 | 416 | 6 s | 21.3 img/s | ✅ Faster but lower detection quality on small fire |
| YOLO26n | 8 | 640 | 10 s | 12.8 img/s | ✅ Fits VRAM but 25% slower than b16/sz512 |
| YOLO11n | 16 | 640 | 21 s | 6.1 img/s | ⚠️ Risky VRAM, and slower than YOLO26n at sz=512 |

**imgsz=512 is 4.5× faster than imgsz=640** (8s vs 36s). Most of this speedup is not from fewer pixels — it is from eliminating WDDM VRAM overflow. The remaining speed difference between 512 and 416 (8s vs 6s, 25%) is from fewer pixels.

**Conclusion on imgsz choice:** imgsz=512 is the correct operating point for this GPU. It fits in VRAM, trains fast, and matches the sub-stream resolution (640×480) used in many industrial CCTV deployments. imgsz=416 saves another 25% time at the cost of detecting smaller fire instances less reliably; use it only if the full experiment matrix otherwise cannot finish.

---

### F3. Wall-Clock Table for 100 Epochs (YOLO26n, batch=16, imgsz=512)

**Arithmetic shown:** throughput = 16.0 img/s (measured). Epoch time = N_images / 16.0. 100 epochs = epoch_time × 100.

| Dataset size | Batches/epoch (N/16) | s/epoch | min/epoch | **100-epoch run** |
|---|---|---|---|---|
| 5,000 | 313 | 313 s | 5.2 min | **8.7 h** |
| 10,000 | 625 | 625 s | 10.4 min | **17.4 h** |
| 20,000 | 1,250 | 1,250 s | 20.8 min | **34.7 h** |
| 40,000 | 2,500 | 2,500 s | 41.7 min | **69.4 h** |

Assumption: per-batch time is constant at 1.0 s/batch (measured: 8s epoch / 8 batches = 1.0 s/batch on coco128). Epoch overhead (validation, logging) ≈ constant and negligible relative to training for N > 1,000.

---

### F4. Full Experiment Matrix Sizing

**Experiment design:** 5 synthetic-ratio conditions (0%, 25%, 50%, 100%, 200% of real data added as synthetic) × 3 seeds for variance estimation = **15 runs**.

| Dataset per condition | Per run | **15-run matrix** | Nights (at 10h/night) |
|---|---|---|---|
| 5,000 | 8.7 h | 130 h | 13 nights |
| 10,000 | 17.4 h | **261 h** | **26 nights ≈ 3.5 weeks** |
| 20,000 | 34.7 h | 520 h | 52 nights — infeasible |

**What the team must cut to fit a few weeks:**

The full 15-run matrix at 10k images (261h) is borderline for a semester project — feasible only if the GPU runs continuously overnight for 3.5 weeks and nothing fails. At 20k images it is not feasible.

**The right cut is seeds, not epochs or imgsz.** The research question is the shape of the accuracy-vs-synthetic-ratio curve, not point estimates. A single seed is sufficient to show whether the curve goes up, plateaus, or degrades. Confidence intervals can be noted as future work.

**Recommended concrete configuration:**

| Parameter | Value | Reason |
|---|---|---|
| Model | YOLO26n | Newest, fits VRAM, fastest |
| imgsz | 512 | Only safe VRAM-fitting option at batch=16 |
| Batch | 16 | Maximum that fits with headroom |
| Epochs | 100 | Standard convergence; do not cut below 50 |
| Real training images | ~10,000 | D-Fire train split (~9.4k labeled) |
| Synthetic ratios | 0%, 25%, 50%, 100%, 200% | 5 conditions |
| Seeds | **1** (primary); 3 on best 2 conditions | See below |
| Runs | 5 primary + 4 extra seeds = **9 total** | |
| **Total GPU time** | **5×17.4h + 4×17.4h = 157h** | **~16 overnight sessions** |

The "extra seeds on best 2 conditions" approach gives partial variance data at the scientifically most interesting points (the conditions that actually improve detection), while keeping total time under 160 hours.

**Alternative (absolute minimum viable):** 5 conditions × 1 seed = 5 runs × 17.4h = **87h ≈ 9 overnight sessions.** No variance data, but publishable as a preliminary study.

**What NOT to cut:** Do not reduce to imgsz=416 unless absolutely necessary — small fire plumes at early stages are the detection challenge, and lower resolution will artificially reduce baseline performance for both real and synthetic conditions equally, obscuring the synthetic augmentation effect.

---

### F5. Unity Rendering Speed Estimate

**Not measured** (Unity not running during benchmarks). Based on hardware:
- GTX 1650 running Unity URP with Shuriken particles and Perception capture: **estimated 2–5 fps** for particle-heavy scenes.
- 50,000 frames at 3 fps = 16,667 seconds ≈ **4.6 hours** (overnight generation run).
- Storage at 1280×720 PNG: ~80 GB for 50k frames (see Part J estimate).
- These figures are estimates, not measurements. Run a 1,000-frame test capture to establish the actual rate before committing to full dataset generation.

---
### F6. Real D-Fire Training Run — Measured Performance on Actual Dataset (2026-11-23)

> **Status:** hard measured numbers from the β=0 baseline run (arm 1, seed 0).
> These supersede the coco128-derived estimates in F1–F3 for planning purposes.

**Configuration:** YOLO26n · batch=16 · imgsz=512 · 60 epochs · patience=15 · seed=0
**Dataset:** 2,000 D-Fire images (seed-1337 sample from train split, 885 hard negatives)

#### F6.1 VRAM on Real Data

| Measurement | Value | vs coco128 estimate (F1) |
|---|---|---|
| First-epoch peak (nvidia-smi) | **3,854 MB** | +874 MB (+29%) |
| Steady-state training (epochs 2–60) | **3,558–3,742 MB** | +578–762 MB |
| Headroom from physical 4,096 MB | **242 MB at peak** | was 1,116 MB |

**Why the coco128 estimate was wrong:** coco128's images are small (mostly <400 px wide);
D-Fire's dominant resolution is 1,280×720 — YOLO's letterboxing and mosaic augmentation
buffers are sized by the longest edge of the source images before downsampling, not by imgsz.
Dataloader pre-fetch, mosaic tile staging, and augmentation scratch tensors all scale with
source resolution. coco128 is not a valid proxy for a dataset with 1,280×720 inputs.

**Consequence:** The 3,854 MB peak leaves only 242 MB headroom.
The original plan assumed 1,116 MB.  The recommendation to "keep batch=16 / imgsz=512"
stands — the run completed at full speed, confirming no WDDM paging occurred — but all
future arms must be monitored.  An abort rule at **3,950 MB** is enforced in
`scripts/train_sweep.py` via an `on_train_epoch_end` callback: if any arm's first-epoch
peak exceeds this threshold the script raises `RuntimeError` immediately rather than letting
the arm run for 10 hours at 3.6 img/s while appearing to train normally.

#### F6.2 Throughput on Real Data

| Measurement | Value | vs coco128 estimate (F2) |
|---|---|---|
| Measured throughput (avg over 57 epochs) | **41.5 img/s** | 16.0 img/s (+160%) |
| Wall clock for 60 epochs on 2,000 images | **0.908 h** | projected 2.1 h |
| Estimated for 100 epochs on 2,000 images | **~1.5 h** | — |

**Why the coco128 estimate was wrong:** 16.0 img/s and "1.0 s/batch" came from coco128's
128/16 = 8 batches/epoch.  D-Fire at 2,000/16 = 125 batches/epoch is 15.6× more batches,
and the GPU stays in its compute-bound regime throughout rather than spending a large
fraction of the epoch in Python overhead.  Throughput is higher because GPU utilisation
is higher.

#### F6.3 Revised Compute Budget for the Full Matrix

**Formula:** GPU-hours = (N_images / 41.5) × epochs × seeds / 3600.
Arm 7 matched-images-seen: 2,000 real × 200 epochs = 4,000 synth × 100 epochs = 400k passes.

| Arm | Dataset | Epochs | Seeds | GPU-hours (revised) |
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
| **TOTAL (25 training runs)** | | | | **≈ 70 h** |

**→ 7 nights at 10 h/night** (was 11 nights at 60 epochs / 16.0 img/s projection).
Longest single run: β=4, seed 0 → 10,000 ÷ 41.5 × 100 = 24,096 s = **6.7 h** — one overnight slot.

#### F6.4 Gate G2 Result (§6)

β=0 baseline on the official D-Fire test split (4,302 images, 5,186 gt instances):

| Class | Precision | Recall | AP50 | AP50-95 |
|---|---|---|---|---|
| smoke (cls 0) | 0.748 | 0.657 | **0.691** | 0.384 |
| fire (cls 1) | 0.653 | 0.563 | **0.604** | 0.289 |
| **mean** | 0.700 | 0.610 | **0.648** | 0.337 |

Gate G2 threshold: ≥0.70 target, <0.60 = broken pipeline.
**Result: 0.648 — gate not met, pipeline not broken.**

Assessment: this result is "data-starved, not broken":
(1) cls_loss descended continuously 9.9 → 1.9 over 60 epochs; no collapse, no plateau;
(2) both classes trained — smoke AP50 0.691, fire AP50 0.604; neither is zero;
(3) smoke > fire by 0.087, matching §5.9's prediction that flame is harder than smoke
and consistent with D-Fire's composition (more smoke boxes than fire boxes in the sample);
(4) published D-Fire SOTA 0.804 mAP50 uses x-scale models on 15,499-image full train;
our baseline is nano-scale on 2,000 deliberately sub-sampled images (885 of which are
hard negatives); the 0.156 gap is proportional to the scale and data penalty.

The 0.648 baseline leaves substantial headroom for synthetic augmentation to improve it —
which is precisely the regime where SYN-FIRE found the largest gains (+13.87% Dice on a
226-image real set `[L4]`). Gate G2 is re-run at 100 epochs; expect the revised baseline
to close some of the gap to 0.70.

**Note:** best.pt was taken at **epoch 59 of 60** with patience=15 never triggering —
the 60-epoch cap was binding.  Epochs have been restored to **100** (patience=20) and
the 60-epoch row moved to `results_discarded.csv`.


## Part G — Free Industrial 3D Environment Assets for Unity

> Zero budget. Factory floors, warehouses, refineries, storage yards, server/electrical rooms.

| Source | URL | License | Format | Unity import | Raw files in public repo | Notes |
|---|---|---|---|---|---|---|
| **Kenney Factory Kit v3.0** | https://kenney.nl/assets/factory-kit | **CC0** | OBJ/GLB/FBX | ✅ Import GLB directly into Unity 2022 | ✅ Yes | 143 unique models: conveyor belts, pipes, barrels, crates, storage racks, industrial machinery. Download via Kenney's signed-URL endpoint (`GET https://kenney.nl/download-link/<hex-id>`; hex is ASCII of `assets/factory-kit`); no public CDN path. Retrieved 2026-11-23. |
| **Kenney City Kit Industrial** | https://kenney.nl/assets/city-kit-industrial | **CC0** | OBJ/GLB/FBX | ✅ Import GLB | ✅ Yes | 37 unique models: industrial building facades, loading bays, exterior walls, roofing sections. Same download endpoint pattern. Retrieved 2026-11-23. |
| ~~**Kenney Industrial / Conveyor Kit**~~ | ~~https://kenney.nl/assets~~ | — | — | — | — | ⛔ **THIS ASSET DOES NOT EXIST.** Prior notes named it in error. The two real industrial kits are Factory Kit v3.0 and City Kit Industrial listed above. |
| **Poly Haven — HDRIs** | https://polyhaven.com/hdris | **CC0** | HDR/EXR | ✅ Skybox material | ✅ Yes | Filter "Indoor" → warehouse, factory, garage HDRIs. Instant realistic lighting in URP. |
| **Poly Haven — Textures** | https://polyhaven.com/textures | **CC0** | PNG (albedo/normal/rough/AO) | ✅ Assign to URP materials | ✅ Yes | Concrete, metal grating, rusty steel, oil-stained floors. No attribution required. |
| **Poly Haven — 3D Models** | https://polyhaven.com/models | **CC0** | BLEND/FBX/GLTF | ✅ Import FBX | ✅ Yes | Barrels, pallets, props. Smaller selection than textures. |
| **AmbientCG** | https://ambientcg.com | **CC0** | PNG (PBR maps) | ✅ Assign to URP materials | ✅ Yes | Extensive industrial texture library — painted metal, concrete, rubber, pipes. No login needed. |
| **Sketchfab (CC0 filter)** | https://sketchfab.com/search?features=downloadable&licenses=7c23a1ba4be34c79a713a1dfc7ae9875 | **CC0** | GLTF/FBX | ✅ Manual import; check scale | ✅ Yes | Search "factory", "warehouse", "pipe", "tank". Verify license on individual model page. Quality varies. |
| **Sketchfab (CC-BY filter)** | https://sketchfab.com/search?features=downloadable&licenses=b9ddc284b93e4a57af8e0ae9d55f37f7 | **CC-BY 4.0** | GLTF/FBX | ✅ Manual import | ✅ With attribution in README + paper | Wider selection than CC0. Must credit original author. |
| **Quixel Megascans on Fab** | https://www.fab.com/sellers/Quixel%20Megascans | **Fab Standard License** (free as of Nov 5 2026) | FBX + PBR maps | ✅ Fab plugin exports to Unity 2022/Unity 6 | ⚠️ **Cannot redistribute raw asset files in a public repo.** Generated images are fine. | Full library free again (confirmed Nov 2026 — reverses Jan 2025–Nov 2026 paid period). AI training on Megascans explicitly allowed by Nov 2026 updated terms. Industrial surface textures: best free photogrammetry quality available. Each team member must download individually through Fab. Source: https://quixel.com/news/update-megascans-are-going-free-again |
| **Unity Asset Store — Free tier** | https://assetstore.unity.com/search#cf-ec_price_range_Floor=0&cf-ec_price_range_Ceiling=0&q=industrial | Unity Asset Store EULA | Unity package | ✅ Direct install | ⚠️ **Cannot redistribute asset source files in a public repo** | Filter: Industrial, Price = Free. Check individual listings; availability changes. No confirmed full industrial scene currently free (UNVERIFIED). |

### Redistribution Summary

| License | Use in generator | Generated images publishable | Raw files in public research repo |
|---|---|---|---|
| CC0 | ✅ | ✅ | ✅ |
| CC-BY 4.0 | ✅ | ✅ | ✅ with attribution in README |
| Fab Standard (Megascans) | ✅ | ✅ | ❌ |
| Unity Asset Store EULA | ✅ | ✅ | ❌ |

**Minimum viable stack (fully open, redistributable):** Kenney CC0 props + Poly Haven CC0 HDRIs + AmbientCG CC0 textures. Add Megascans surfaces for realism; just don't commit them to the repo.

---

## Part H — Free Fire/Smoke VFX for Unity (Zero Budget)

> Ranked by labelability. Part E finding: must use Shuriken `ParticleSystemRenderer` or `MeshRenderer` to get automatic labels from Perception. VFX Graph is invisible to Perception — do not use.

### ✅ Tier 1 — Free + Labelable (Shuriken Particle System)

| Asset | URL | License | Notes |
|---|---|---|---|
| **Unity Labs CC0 Fire/Smoke/Explosion Flipbooks** | Direct CDN: `https://unity3d.com/files/labs/downloads/vfx/assets01/<Name>/<Name>-flipbooks.zip` — 28 packs available; blog post at unity.com is JS-rendered and not parseable by scripts, CDN base URL recovered from 2022 Wayback snapshot | **CC0** | ✅ **OBTAINED 2026-11-23.** 8 packs at `assets/unity-labs-flipbooks/`: fire (Flame02 2048×1024 16×4, Flame03 1024×512 16×4, FireBall01 1024×1024 8×8, FireBall02 1024×1024 8×8) and smoke (WispySmoke01–03 1024×1024 8×8, DiscSmoke01 2048×1024 16×4). Each pack: TGA (Shuriken-ready) + EXR. No login required. |
| **Free Stylized Smoke Effects Pack** | https://assetstore.unity.com/packages/vfx/particles/fire-explosions/free-stylized-smoke-effects-pack-226406 | Unity Asset Store EULA | Shuriken; Built-in RP. Labeled by Perception via `alphaThreshold`. Free on Asset Store. Cannot redistribute source. |
| **Free Fire VFX - URP** | https://assetstore.unity.com/packages/vfx/particles/fire-explosions/free-fire-vfx-urp-266226 | Unity Asset Store EULA | Shuriken; URP. Labelable. Verify still listed free before use. |
| **[Free Asset] VFX Particles: Fireball Pack** | https://assetstore.unity.com/packages/vfx/particles/fire-explosions/free-asset-vfx-particles-fireball-pack-263814 | Unity Asset Store EULA | Shuriken; fireball + smoke. Labelable. |
| **Kenney Particle Pack** | https://opengameart.org/content/particle-pack-80-sprites | **CC0** | 80+ sprites including fire/smoke. Redistributable. Simple but serviceable. |
| **Reactorcore Fire & Smoke Animations** | https://opengameart.org/content/fire-smoke-animations | **CC0** | Sprite sheet; Jul 2025. Drive Shuriken billboard particles. Redistributable. |

### Free Flipbook Baking Pipeline (No Cost, Labelable)

For varied, physically-plausible smoke textures with no cost:

1. **Blender** (free, GPL) → Mantaflow domain sim → bake fire/smoke
2. Render as N×M flipbook sprite sheet using Blender Compositor
3. Import PNG into Unity; Shuriken Texture Sheet Animation module plays it
4. Perception labels via `alphaThreshold` → automatic bboxes

Effort: ~1 day to learn; then scriptable for batch generation. Output sprite sheets are your own work (GPL covers Blender source, not render outputs).

### ❌ Paid — Excluded (Zero Budget Policy)

| Asset | Cost | Decision |
|---|---|---|
| UNI VFX: Realistic Explosions, Fire & Smoke | ~$30–50 | **EXCLUDED — PAID.** Previously listed; removed. |
| Realistic Fire VFX (VFX Graph) | ~$20–40 | **EXCLUDED — PAID.** |
| Ultra Realistic Fire and Smoke | ~$15 | **EXCLUDED — PAID.** |
| GPU Fire VFX – Wraps Any Mesh | Unknown | **EXCLUDED — PAID.** |
| EmberGen (JangaFX) | $300 indie / $3,000 studio | **EXCLUDED — PAID, no free tier.** A time-limited free trial exists but no perpetual free license. Cannot be assumed free for a semester project. Source: https://embergen.com |
| VFX Graph fire/smoke (any) | Free | **EXCLUDED — not labelable by Perception** (Part E). |

---

## Part I — Industrial-Specific Real Fire Data

### The Core Scarcity Problem

**There is very little publicly available, bbox-annotated, real industrial CCTV fire/smoke data.** This is the strongest argument for synthetic augmentation and should be stated explicitly in the paper introduction.

### Dataset-by-Dataset Industrial Assessment

| Dataset | Industrial/indoor images (est.) | Fixed CCTV viewpoint? | Annotation | Usable? |
|---|---|---|---|---|
| **UniInd-FireSmoke** (doi:10.21227/6a33-k522) | UNVERIFIED (480 MB zip behind IEEE subscription) | Mixed — gas flares and blasts are outdoor; iron/coke manufacturing close to target | bbox + mask + classification; CC-BY 4.0 | ⚠️ Most on-topic but requires IEEE subscription. Paper under double-blind review; full data released on acceptance. Some scenes (rocket launches, fireworks) are off-domain for CCTV detection. |
| **FASDD_CV** | 95,314 total; surveillance camera subset — exact industrial count UNVERIFIED | Partial — surveillance cameras included but mixed with web/UAV | bbox (YOLO/COCO/VOC/TDML); CC-BY-SA 4.0 | ✅ Largest accessible bbox dataset; surveillance subset is relevant. Download: doi:10.57760/sciencedb.j00104.00103 |
| **D-Fire** | Surveillance-sourced images mixed throughout; industrial/indoor count UNVERIFIED | Partial — includes fixed camera frames but no explicit industrial tag | bbox (YOLO); CC0 | ✅ Use all; filter by scene manually if needed. |
| **CostiCatargiu dataset** | Some building/factory fires in 22,970 images; no breakdown by scene type | Mixed — YouTube sources include CCTV footage | bbox (YOLO); **no license** | ⚠️ Useful but license unclear; confirm Roboflow dataset terms before use. |
| **Indoor Fire Smoke Dataset (Zenodo)** | UNVERIFIED count | Indoor; possibly lab/office rather than industrial | UNVERIFIED | UNVERIFIED — https://zenodo.org/records/15826133 published Mar 2025; details not fully accessible. |
| **MIVIA Fire Videos** | ~17 fire videos; some indoor | Some indoor/structural fire; not purely industrial CCTV | Video-level only; no bbox | ❌ No bbox; requires email request. |
| All wildland datasets (FLAME, Wildfire Smoke, etc.) | ~0 industrial | ❌ Aerial/horizon CCTV | Various | ❌ Wrong domain — exclude entirely. |

### Quantified Scarcity Estimate

Bbox-annotated images likely from fixed surveillance cameras (conservative estimate, based on what is verifiable without downloading every dataset):

- **D-Fire:** Perhaps 3,000–6,000 images from surveillance sources (portion of 11,689 labeled images; exact fraction UNVERIFIED)
- **FASDD_CV surveillance subset:** Likely 20,000–50,000 images but includes mixed fire types (UNVERIFIED indoor/industrial fraction)
- **Truly industrial (refinery/factory/warehouse) CCTV images with bbox:** Estimated **< 2,000** across all accessible datasets (UNVERIFIED; this is a conservative lower bound)

**This gap is the paper's primary motivation.** Even if FASDD_CV has 50k surveillance images, most depict wildland-adjacent or general structural fires, not factory/refinery/warehouse environments. A model trained only on these will likely underperform on actual industrial CCTV footage.

---

## Part J — Typical Industrial CCTV Camera Specifications

### Hardware Specifications (from industrial fire detection camera datasheets)

| Parameter | Typical value | Source |
|---|---|---|
| Sensor resolution | 1920×1080 (2 MP) or 2560×1440 (4 MP) | Hikvision HF-VR342, HF-VH343 datasheets |
| Frame rate | 25–30 fps (main stream) | HF-VR342 datasheet |
| Sub-stream resolution | 704×576 or 640×480 at 30 fps — commonly used for AI processing | HF-VR342 datasheet |
| Horizontal FOV | 90–110° wide-area; 60–80° longer-range | General CCTV practice |
| Indoor mounting height | 3–6 m (factory floor); 6–12 m (high-bay warehouse) | Fire safety guidelines |
| Lens | 2.8–12 mm varifocal; 4 mm common for indoor rooms | Hardware specs |
| Illumination | Day/night auto-ICR; min 0.01 Lux color | HF-VR342 datasheet |

### What Fire-Detection Papers Use as Input Resolution

| Input | Frequency |
|---|---|
| **640×640** | Most common — YOLO standard; images resized/letterboxed |
| 416×416 | Older papers (YOLOv3 era) |
| 1280×720 | Some full-resolution evaluation papers |
| 320×320 | Edge deployment / speed ablations |

### Unity Virtual Camera Settings to Match Industrial CCTV

| Unity parameter | Value |
|---|---|
| `Camera.fieldOfView` (vertical) | 54° (≈ 90° horizontal FOV at 16:9) |
| Render resolution | **1280×720** (resize to 640×640 at YOLO training time) |
| Camera height above floor | 4–5 m |
| Camera tilt (downward angle) | 15–30° |
| Near clip | 0.1 m |
| Far clip | 50 m |

---

## Part K — Current YOLO Landscape (2026-11)

### Version Timeline

| Version | Release | Key change | License |
|---|---|---|---|
| YOLOv8 | Jan 2023 | Unified Python-first framework | AGPL-3.0 |
| YOLO11 | Oct 2024 | Refined architecture; fewer parameters; higher accuracy | AGPL-3.0 |
| YOLO12 | Jan 2025 | Attention-centric (R-ELAN + area attention) | AGPL-3.0 |
| **YOLO26** | **Jan 2026** | **NMS-free inference; MuSGD; 43% faster CPU; edge-optimized. Labeled "Latest stable" on Ultralytics roadmap.** | **AGPL-3.0** |

**Current PyPI package:** `ultralytics 8.4.215` (released 2026-11-16). Installs YOLO26 as default. Source: https://pypi.org/project/ultralytics

### Recommendation for This Project

**Use YOLO26n as the primary model. Use YOLO11n as the published-baseline comparison.**

Rationale grounded in measured performance on this machine (see Part F):
- YOLO26n at batch=16, imgsz=512 uses **2,980 MB VRAM** (1,116 MB headroom, safe) and trains at **16.0 img/s** (measured on coco128).
- YOLO11n at batch=16, imgsz=640 uses **4,004 MB VRAM** (92 MB headroom, risky) and trains at only **6.1 img/s** — slower AND less safe.
- YOLO26n is therefore both faster and safer on this hardware when imgsz=512 is used.
- The "fewer tutorials" argument does not apply: the training command is one line identical for both; the Ultralytics docs are first-party and cover YOLO26 fully.
- Published fire-detection baselines (2024–2025) used YOLOv8/YOLO11, so YOLO11n as a comparison point lets the paper situate results against existing literature.

**Training commands:**
```bash
pip install ultralytics
# Primary model
yolo detect train model=yolo26n.pt data=fire.yaml epochs=100 imgsz=512 batch=16 device=0
# Comparison baseline (same command, different model)
yolo detect train model=yolo11n.pt data=fire.yaml epochs=100 imgsz=512 batch=16 device=0
```

**Do not use imgsz=640 on this GPU**: at batch=16, YOLO26n overflows 4 GB VRAM (4,682 MB measured) and runs at a degraded 3.6 img/s due to WDDM paging. This is confirmed by measurement, not estimated.

### AGPL-3.0 for University Publication

Acceptable for open-source academic paper with code release. See Part D for full analysis.

### Permissive Alternatives (unchanged from Part D)

| Model | License | Repo |
|---|---|---|
| RT-DETR v1/v2 | Apache 2.0 | https://github.com/lyuwenyu/RT-DETR |
| RF-DETR | Apache 2.0 | https://github.com/roboflow/rf-detr |
| mmdetection | Apache 2.0 | https://github.com/open-mmlab/mmdetection |
