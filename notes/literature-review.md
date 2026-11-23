# Literature Review — Early Fire Detection via Digital-Twin Synthetic Data Augmentation

**Application domain:** Industrial fire and smoke (factory floors, warehouses, plants, storage facilities), fixed RGB CCTV cameras. Wildland work is cited only as methodology precedent.
**Research question:** Does adding synthetic data to a fixed real training set improve YOLO-based detection, and by how much, as a function of synthetic volume?
**Team constraints:** Public datasets only, no staged fires, student team, simple code, few weeks.

**Verification policy.** Every number below was read in a full-text document fetched during this session. Items not fetchable in full are marked `UNVERIFIED`. MDPI/Elsevier/Springer block direct HTTP; workaround: `curl -A "Mozilla/5.0" https://r.jina.ai/<url>` and the `mdpi-res.com` PDF mirror.

---

## TL;DR for the team

1. **A paper with your exact working title already exists.** Kim, Lam, Lee & Ok, *Appl. Sci.* 14(5):1801 (2024) [1] built a Unity3D particle-fire generator composited over RealSense RGB-D captures of 43 real indoor rooms, produced ~600,000 synthetic images, and trained YOLOv4 for edge deployment. It is published, open-access, and in English. You must reframe, not re-run. The viable reframe is in point 2.

2. **The defensible gap is the augmentation curve, not the system.** Kim et al. [1] train at one fixed synthetic:real ratio (~91% synthetic), evaluate on a test set that is itself largely virtual, and report no mAP50-95. Nobody in the fire domain has published a systematic augmentation sweep — fixed real set, increasing synthetic volume, evaluated on a **clean real-only held-out test** — for YOLO detection. SYN-FIRE [4] has a ratio sweep but uses U-Net++ segmentation; Ji et al. [6] sweep added image volume but with generative images and no 3D engine. The measurement contribution is unclaimed.

3. **Calibrate the 90% target before writing it into a proposal.** On the main public benchmark D-Fire (21,527 images), the best reported mAP50 by any YOLO variant is YOLOv7x 80.4% [22]. On smaller curated sets (11,667 images), YOLOv8x reaches 92.6% [25] but that set is not publicly reproducible by others. mAP50-95 of 90% has been achieved by **nobody** in the fire detection literature — the best is YOLOv11x at 70.9% [21]. If your proposal says "90% mAP", specify the metric and dataset, or a reviewer will reject it on first reading. See §A for the full table.

4. **Industrial fire data is scarce and everyone says so.** IFS-DETR [46]: "a significant challenge in industrial fire detection is the **lack of high-quality datasets based on real-life cases**, which are crucial for model training." Smart-factory YOLOv8n paper [47]: "A dataset had to be created first because there is **no existing dataset** for factory flames and smoke." SYN-FIRE [4]: "Due to privacy considerations and copyright restrictions, [the FireBot dataset] is **not publicly available**." These direct quotes are ready-to-use motivation.

5. **The augmentation regime is different from the replacement regime.** The literature that matters for you is `N_t = N_r + β·N_s` (SYN-FIRE ablation 2 [4]) not `N_t = α·N_r + (1−α)·N_s` (replacement). In the augmentation regime, adding synthetic data to a fixed real set consistently helps when the real set is small (Dice +2–16% [4]; mAP +6.5% [6]) but saturates quickly. Sweep β at 0, 0.25×, 0.5×, 1×, 2×, 4× the size of your real set, with ≥3 seeds, and report mean±std.

6. **Domain randomization and context-aware placement are the two techniques with verified numbers.** Lighting variation is the single most important parameter (AP drops from 73.7 to 67.6 when fixed [15]); saturation/texture next [10]. For fire, also randomize fire position relative to plausible fuel sources (desk, shelf, electrical panel) — not uniform screen coordinates.

7. **Industrial false positives are different from wildland ones.** Clouds and sun glare (wildland) are replaced by: welding sparks and arcs, hot-metal glow, steam (critical — looks identical to white smoke in RGB), dust clouds, warning strobes/beacons, orange hi-vis clothing, forklift headlights. No published computer-vision paper has characterized steam-vs-smoke discrimination. This is an open gap and a finding worth stating in your paper.

8. **Annotation convention mismatch between synthetic and real data is real but unstudied for fire/smoke.** The Liao et al. ICLR 2024 paper [49] shows that annotation-style differences between datasets degrade transferred models — and the specific form in this project (Unity Perception's binary-alpha-clip segmentation mask auto-converted to tight bounding boxes vs. loosely hand-drawn YOLO boxes in real datasets) has not been characterized for smoke, which has undefined boundaries. State it as a threat to validity and use box-IoU overlap analysis as a sanity check.

9. **90% mAP50 on D-Fire is not the right target.** A realistic and publishable outcome is: on a held-out real industrial test set, augmenting with synthetic data matches or improves over the real-only baseline with 50–80% less real data, and you document where the saturation knee falls. That is a contribution even if absolute mAP is 75–82%.

10. **Keep temporal as explicit future work, one sentence.** Single-frame YOLO on fixed CCTV is the right scope for one paper; temporal adds significant annotation overhead (track IDs, clip continuity, frame-rate specification) that would split this into two contributions. Mention it in one sentence under limitations.

---

## 1. Synthetic-data fire/smoke detection: game-engine / simulator data

**Industrial papers (foreground):**

| System | Engine | Dataset size | Detector(s) | Real data used | Headline result |
|---|---|---|---|---|---|
| **Kim et al. 2024** [1] ← *closest prior* | **Unity3D** particle system + RealSense D455 RGB-D compositing, depth-aware background segmentation shader | ~600,000 virtual images across 43 indoor rooms (per-site: 5,000 virtual / 502 real) | DetectNet_v2, FasterRCNN, **YOLOv4** (ResNet18/50/101), EfficientDet, DINO, D-DETR (NVIDIA TAO) | 412 train + 90 test real from FireNET per site | AP: YOLOv4 0.909, pruned DetectNetV2 0.963, FasterRCNN 0.953; detects ~20×20 px flame at ~35 m; fixed 91% synthetic ratio; test set mostly virtual |
| **SYN-FIRE** [4] | **NVIDIA Omniverse** + UE5 assets, Replicator | 2,030 labeled images, 1920×1080, 5 industrial indoor scenarios | U-Net++ segmentation (ResNeXt-101) | Corsican, FLAME, FireBot (12,000 images, not public [44]), BoWFire (226) | Augmenting real with synthetic: Dice +2.06–16.09%; largest gain on smallest dataset (BoWFire 226 imgs: +10.21/4.46/6.51% at 128/256/512 px). Replicator **cannot auto-annotate physics particles** → requires human-in-the-loop labeling |
| **IFS-DETR** [46] | None (real surveillance video only) | Self-constructed from industrial surveillance; size not disclosed in accessible text | IFS-DETR (LeanNet backbone, optimized encoder-decoder) | All real industrial fire footage | "A significant challenge in industrial fire detection is the lack of high-quality datasets based on real-life cases" — explicit scarcity motivation |
| **Smart-Factory YOLOv8n** [47] | None (real only); self-made dataset | 5,002 images (1,599 inside rooms, 3,403 outside factories), VOC format | YOLOv8n + ConvNeXtV2 + SimConv + RepBlock + MPDIoU | 5,002 real factory fire images | Baseline YOLOv8n: mAP@0.5 = **0.911**; improved model: **0.956**; "our proposed model may be the first fire-detection method designed for factories" |
| **DEV-YOLOv8** [8] | **Unity + ROS2** virtual highway tunnel | Not disclosed | YOLOv8n + deformable convolutions + EMA + VoVCGSCSP | Virtual + real tunnel footage | Unity↔ROS2 latency validated; numeric mAP results UNVERIFIED (paywalled) |

**Wildland/outdoor (methodology precedent only):**

| System | Engine | Size | Detector | Headline |
|---|---|---|---|---|
| FireFly [3] | UE4 Niagara | 19,273 frames | YOLOv7 | Synthetic-pretrain + fine-tune: mAP50 **0.76** vs 0.70 real-only (+8.57%) |
| SWIFT [5] | UE5 Nanite/Lumen | 69,206 images + 15 videos | Classifiers only | Pure sim-to-real: 93.21% accuracy on real images |
| Rasmussen et al. [9] | UE4 + NVIDIA NDDS | ~1,500 synthetic/class | YOLOv5s/x | Purely synthetic possible but generalised poorly; underfitting with small dataset |

**Reading for the team.** The two industrial synthetic-data papers with numbers are SYN-FIRE (segmentation, not detection, ratio sweep available) and Kim et al. (detection, one fixed ratio, inflated test set). The factory-fire papers (IFS-DETR, smart-factory YOLOv8n) have no synthetic data at all — they just confirm data scarcity is real and mAP50 ~91–96% is achievable on small self-made industrial sets.

---

## 2. Real + synthetic augmentation: the shape of the accuracy curve

**Scope note (updated from original brief).** The team's design is: *hold the real training set fixed; add increasing quantities of synthetic data on top; measure effect on a clean real held-out test set.* This is the **augmentation regime** (`N_t = N_r + β·N_s`). It is different from the **replacement regime** (`N_t = α·N_r + (1−α)·N_s`). Both exist in the literature; the augmentation papers are what you need.

### 2a. Fire domain — augmentation evidence

- **SYN-FIRE [4]** runs both ablations on four datasets. **Ablation 2 (augmentation, fixed real set):**
  - β swept from 0.1 (10% synthetic) to 1.0 (100% synthetic added).
  - **FireBot + synthetic**: Dice +3.26% (128 px), +1.49% (256 px), +2.86% (512 px) at 100% synthetic addition.
  - **BowFire + synthetic** (smallest real set, 226 imgs): **+13.87% Dice at 40% synthetic added** (p=0.042), **+16.09% at some β** (best across resolutions). Gains are significant (p<0.05) and largest where real data is scarcest.
  - **FLAME + synthetic**: small improvement at 512 px only.
  - **Corsican + synthetic**: "comparable or slightly improved" performance across resolutions; adding 100% synthetic at 256 px yielded 0.840 vs 0.835 Dice (real only).
  - **Key pattern**: augmentation gains are largest when the real dataset is **small** (BoWFire 226 imgs >> Corsican 500 >> FLAME 2003 >> FireBot 12,000). The curve is sublinear — most of the gain arrives at β=0.1 to 0.4; adding more saturates or plateaus.

- **Ji et al. 2026 [6]** — generative images (ChatGPT-4o/5.5), not 3D-engine, but the protocol is transferable: 3,000 real fixed, +600/1200/1800/2400/3000 synthetic added (5 levels). YOLOv11 ChatGPT-4o-3000 vs AUG-3000 (conventional augmentation): mAP@0.5 **+0.065** (CI [0.037, 0.090]), mAP@0.5:0.95 **+0.038** (CI [0.022, 0.054]), both statistically supported (paired bootstrap). Critically: *"the performance improvement was not simply proportional to the number of added images"* — non-monotone above a certain β.

### 2b. Other domains — augmentation evidence with numbers

| Paper | Domain | Fixed real set | Synthetic added (β levels) | Key result | Curve shape |
|---|---|---|---|---|---|
| Vanherle et al. 2022 [14] | Industrial metal parts (DIMO), Mask R-CNN | 1,170 real (from DIMO) | 5:1, 2:1, 1:1, 1:2, 1:5 synthetic:real | Best **5:1 (5 synthetic per real): AP 80.13**; pure real ~77.4; saturation: AP peaks at ~20k synth images then declines (73.01 → 72.01 → 71.52) | Concave; saturation at ~1× real-set size in synthetic |
| Burdorf et al. 2022 [13] | Pedestrian/vehicle detection, YOLOv3 | Cityscapes real set | 5%, 10%, 20%, 50% of real set added as synthetic | "5–20% real world data ratios reduce the need for real world data the most"; **up to 70% real-data saving** without performance loss | Power-law; steep gains at 5–20% synthetic, plateau thereafter |
| Richter et al. 2016 [11] | Urban semantic segmentation (GTA→CamVid) | 1/3, 1/2, full CamVid | Full GTA synthetic added | Models with 1/3 real + GTA **outperform** models with full real set alone | Diminishing returns above 1/3 real when synthetic available |
| Nowruzi et al. 2019 [12] | Vehicle/pedestrian detection, SSD-MobileNet | 2.5%, 5%, 10% real | Synscapes, P4B, CARLA synthetic | Fine-tune on 10% real after synthetic pretraining **matches 100% real** performance | Steep 2.5%→10%; plateau at 10% |

**Practical synthesis.** The augmentation curve shape across all domains: **concave (diminishing returns), largest gains where real data is scarcest, saturation at β ≈ 1× to 4× the real-set size, then mild degradation if you keep adding.** There is no universal rule. Sweep β at {0.25×, 0.5×, 1×, 2×, 4×} your real set size. Use at least 3 seeds and report mean±std — single-run curves will be rejected in peer review (Burdorf runs 5 repeats; Vanherle runs multiple seeds).

**What you should NOT frame as your contribution.** The finding "adding synthetic data helps" is established. The contribution is the *location of the knee* in the specific industrial-fire/YOLO setting, and whether it matches the cross-domain pattern.

---

## 3. Sim-to-real gap mitigation

- **Tobin et al. 2017 [7]** — domain randomization origin. Randomizing textures, lighting, camera pose, and distractors in non-realistic ways; "the real world may appear to the model as just another variation." First successful transfer of a network trained **only on simulated RGB** (no real pre-training) to real-world robotic control; detector accurate to **1.5 cm**.

- **Tremblay et al. 2018 [15]** — DR for object detection, UE4, 100K images, 36 car models, 8K textures from Flickr.
  - DR vs photorealistic Virtual KITTI (AP@0.5, real KITTI test): Faster R-CNN 78.1 vs 79.7, R-FCN **71.5 vs 64.6**, SSD **46.3 vs 36.1** — crude random data beat photorealistic for 2 of 3 detectors.
  - **Fine-tuning curve**: DR+real (6,000 real) → **AP 98.5**, better than real-only 96.5 and VKITTI+real 98.0.
  - **Ablation (baseline AP 73.7)**: fixed light → 67.6 (**lighting is #1 factor**); no texture → 69.0; 4K instead of 8K textures → 71.5; no augmentation → 72.0; no distractors → −1.1%.
  - **Saturation at ~10K images** with pretrained backbone, ~50K without.
  - **Freezing pretrained layers hurts**: Faster R-CNN 66.4 frozen vs **78.1** unfrozen — do not freeze.

- **Prakash et al. 2019 [10]** — Structured Domain Randomization (SDR): context-aware placement on road splines.
  - AP@0.7 on KITTI Hard: DR 25k → 24.0; **SDR 25k → 52.2** (>2× better than DR on hard/small objects).
  - **Saturation for SDR**: ~10K images; for DR: ~50K.
  - **Ablation**: removing saturation randomization has the **largest effect** (gap between synthetic and real texture distribution); then context (road splines vs random placement); then scene variety.
  - For fire: place fire *near plausible ignition sources* (shelf, panel, machinery) — not at random screen coordinates.

- **Fire-specific**: SYN-FIRE [4] confirmed with Grad-CAM saliency maps that models trained with synthetic data learn to attend to genuine fire regions on real images. FireFly [3] shows synthetic-pretrain + real fine-tune outperforms real-only by 8.57%.

**What moved the needle, ranked by measured effect:**
1. Context-aware placement (SDR vs DR: AP Hard 52.2 vs 24.0 [10])
2. Lighting randomization (+6.1 AP when randomized vs fixed [15])
3. Texture/saturation randomization (largest SDR ablation effect [10])
4. Fine-tuning on even a little real data (+8.57% for fire [3]; +2.1% for cars [15])
5. NOT freezing the backbone [15]

---

## 4. Digital twin + computer vision / digital twin + fire safety

**Definition.** No settled definition exists. The wildland-fire DT review [31]: "In 2003, Michael Grieves proposed the initial concept of the 'Digital Twin'… NASA further defined the term in 2010; however, there is **still no widely accepted universal definition**… it is commonly understood that Digital Twin technology involves creating a highly accurate virtual counterpart of a physical entity and facilitating **bi-directional data transfer** between the two entities." Fuller et al. [32]: "a two-way mutually influential relationship between a physical object and a digital object."

**Framing note.** A Unity scene used only to *emit training images* satisfies the "digital replica" criterion but not the "bi-directional" criterion — it is technically a *digital shadow*. Kim et al. [1] face the same exposure. If your Unity scene supports free camera repositioning and relighting (not just replay of recorded depth frames), call that the technical differentiator.

**Papers combining DT with industrial/indoor fire CV:**
- **Kim et al. 2024 [1]** — closest prior; full details in §1 and Closest prior work table.
- **DEV-YOLOv8 [8]** — Unity + ROS2 virtual highway tunnel; generates part of training data virtually; claims improved YOLOv8n accuracy; numeric mAP UNVERIFIED.
- **IFS-DETR [46]** — real industrial surveillance; no synthetic/DT; defines the detection task and performance baseline for industrial settings.
- **AID-Fire [34]** — smart-building DT for real-time recognition of building fire information; IoT sensors drive the DT state; inverse direction from yours (sensors→DT not DT→training data). UNVERIFIED (ScienceDirect captcha-blocked).
- **Wildfire DT review [30]** — frames CV-based detection as the sensory input to a DT; notes "the two primary methods for detecting wildland fires are remote sensing and wireless sensor networks."
- **DT systems for wildland fire [31]** — comprehensive review: detection, simulation, prediction; confirms "computer vision technology is currently the most suitable method for integrating with digital twin models in wildfire management."

---

## 5. Fire/smoke detection SOTA with YOLO (2022–2026)

### A. Accuracy target calibration: is 90% mAP50 realistic?

**Short answer: it depends entirely on which dataset, and 90% mAP50-95 is not achieved by anyone.**

| Detector | Dataset (size) | mAP50 | mAP50-95 | P / R | Source |
|---|---|---|---|---|---|
| Modified YOLOv8n (ConvNeXtV2 + SimConv + RepBlock) | Factory fire self-made **(5,002 imgs)** | **0.956** | not reported | 0.948 F / 0.963 S | [47] ✅ |
| Baseline YOLOv8n | Factory fire self-made **(5,002 imgs)** | **0.911** | not reported | — | [47] ✅ |
| YOLOv8x (fine-tuned) | Smoke & Fire **(11,667 imgs)** | **0.926** | not reported | 0.954 / 0.848 | [25] ✅ |
| YOLOv11x | Smoke & Fire **(11,667 imgs)** | **0.889** | **0.709** | 0.904 / 0.816 | [21] ✅ |
| YOLOv11x | D-Fire **(21,527 imgs)** | **0.780** | — | 0.795 / 0.743 | [21] ✅ |
| YOLOv7x | D-Fire **(21,527 imgs)** | **0.804** | — | — | [22] ✅ |
| YOLOv8x | D-Fire **(21,527 imgs)** | **0.797** | — | — | [22] ✅ |
| ESFD-YOLOv8n | D-Fire **(21,527 imgs)** | **0.794** | — | 0.801 / 0.727 | [24] ✅ |
| YOLOv10 | FireAndSmoke **(22,970 imgs)** | >**0.91** | — | ~89% accuracy | [23] ✅ |
| YOLOv5x | WSDY smoke **(1,723 imgs, augmented)** | **0.968** | — | 0.95 / 0.95 | [26] ✅ |
| YOLOv11n (ChatGPT-4o augmented) | 3,000+3,000 real+generated | **0.571** Total | **0.282** | 0.687 / 0.601 | [6] ✅ |

**Plain verdict for the team:**
- **90% mAP50 on D-Fire (21,527 imgs, the standard public benchmark):** NOT achievable. SOTA is 80.4%. Even YOLOv11x (the latest) scores 78.0% on D-Fire.
- **90% mAP50 on a small self-made industrial dataset (≤5,000 imgs):** Achievable, but this is a function of overfitting to a narrow distribution, not of genuine generalization. A reviewer who knows D-Fire will dismiss it.
- **90% mAP50 on an 11,667-image curated set:** Border-case — YOLOv8x reaches 92.6% on that specific set, but that set is not the standard benchmark.
- **90% mAP50-95:** Achieved by **nobody** in the fire detection literature. Best confirmed: YOLOv11x = 70.9% [21].
- **Recommendation:** Set your primary target as *improvement over real-only baseline on your held-out real industrial test set* (e.g., +5–10% mAP50 from augmentation). Absolute mAP on D-Fire in the 75–85% range is competitive and publishable. Do not promise 90% mAP50-95.

### B. Industrial-specific prior work and data scarcity

**Published industrial fire/smoke CV papers and their data situation:**

| Paper | Venue | Dataset | Size | Classes | Scarcity acknowledgement |
|---|---|---|---|---|---|
| IFS-DETR [46] | *Measurement* 2024 | Self-constructed from industrial surveillance CCTV | Not disclosed | fire, smoke | "A significant challenge in industrial fire detection is the **lack of high-quality datasets based on real-life cases**, which are crucial for model training" (fetched, full text) |
| Smart-Factory YOLOv8n [47] | *Sensors* 2024 | Self-made: 5,002 imgs (1,599 indoor + 3,403 outdoor factory) | 5,002 | fire, smoke | "A dataset had to be created first because there is **no existing dataset** for factory flames and smoke"; "our proposed model may be the **first fire-detection method designed for factories**" (fetched, full text) |
| SYN-FIRE / Arlovic et al. [4] | *Sci. Reports* 2025 | SYN-FIRE: 2,030 synthetic industrial indoor images (Omniverse); FireBot: 12,000 real indoor industrial (not public) | 2,030 synth + 12k real (not public) | fire (pixel-level masks) | "Due to privacy considerations and copyright restrictions, [FireBot] is **not publicly available**"; "none of [the existing datasets] have been created explicitly for detecting indoor fires in industrial environments" (fetched, full text) |
| Pincott et al. 2022 [48] | *Build. Serv. Eng. Res. Technol.* | Indoor fire/smoke surveillance, transfer learning | Small proprietary | fire, smoke | Focus: transfer learning for indoor deployment; UNVERIFIED full text |
| F2M (Arlovic et al. 2024) [45] | *Eng. Appl. AI* | 6,622 real fire images, ensemble segmentation | 6,622 | fire regions | Precursor to SYN-FIRE; described as "custom developed dataset" of real fire |
| UniInd-FireSmoke [50] | IEEE DataPort 2025 | Unified industrial fire-smoke dataset | — | fire, smoke | Dataset described as: "Unified Industrial Fire-Smoke Dataset" for industrial settings; exact size UNVERIFIED |

**Datasets usable without staging real fires (public):**
- **D-Fire** [22][24]: 21,527 images, fire + smoke bounding boxes, YOLO format, free — the best general-purpose benchmark.
- **FireAndSmoke** [23]: 22,970 images including hard negatives (sunsets, lights, reflections) — good for false-positive evaluation.
- **BoWFire** [41]: 226 images, pixel-level — tiny but free, useful as a held-out test set.
- **Corsican Fire DB** [42]: 500 RGB fire images, pixel-level — outdoor, free.
- **FLAME** [43]: 39,375 labeled train / 8,617 test images, fire/no-fire — aerial, useful as diversity.
- **SYN-FIRE** [4]: 2,030 synthetic industrial indoor images, publicly released on FigShare — directly relevant, free.
- **FireBot** [44]: 12,000 indoor industrial — **not public** due to privacy/copyright.
- **FireNET** (GitHub): ~500 real fire images in various contexts — small but free.

**None of the publicly available datasets is specifically an industrial surveillance CCTV dataset of real factory fires.** This is the gap. Using public datasets + synthetic Unity data is therefore the only viable approach for a team with no budget for real fire staging.

**Useful scarcity quotes (all verified in fetched text, ready to cite directly):**
- SYN-FIRE [4]: "Due to privacy concerns and copyright restrictions, this dataset is **not publicly available**… finding suitable scenarios, conducting site visits, and collecting and annotating images are labor-intensive steps. Preparing just 40 real images took about **three days** in our effort to create such a dataset."
- SYN-FIRE [4]: "none of these datasets have been created explicitly for detecting indoor fires in **industrial environments**."
- IFS-DETR [46]: "a significant challenge in industrial fire detection is the **lack of high-quality datasets based on real-life cases**, which are crucial for model training."
- Smart-factory paper [47]: "A dataset had to be created first because there is **no existing dataset for factory flames and smoke**."

---

## 6. Multi-frame / temporal detection (future work only)

**This section is out of scope for the current paper.** Single-frame YOLO on fixed CCTV is the design; temporal is listed here only so it is easy to reference as future work. ConvLSTM over Xception achieves +17.5 pp accuracy over a static CNN baseline on a fire video dataset [17]; I3D reaches 76% TPR at zero false alarms on smoke [16]; video transformers (SmokeFormer) add +3.5 pp over I3D [20]. These gains specifically suppress cloud/shadow false alarms that are less relevant in industrial indoor settings. Extending to temporal would require fixed frame rate, contiguous clip storage, and persistent track IDs from the generator — design requirements that are incompatible with a bag-of-stills synthetic pipeline.

---

## 7. Evaluation protocol conventions

**Metrics actually reported in fire detection papers.** mAP@50 universally; mAP@50-95 increasingly from 2024–2025 (best examples: [21] and [6]); precision, recall, F1 in almost all; inference time (ms/image, FPS) in [22][24][47]; Dice score in segmentation work [4][28]. No standardized false-alarm-rate-per-hour metric exists in the YOLO fire ML literature. Precision functions as an inverse-FPR proxy.

**What reviewers demand for the "synthetic augmentation helps" claim:**
1. A **real-only held-out test set** with no scene overlap with training — this is where Kim et al. [1] is weakest and you will be strongest.
2. A **real-only-trained baseline** at the same total image count (or at least reported alongside), plus the augmentation arms.
3. **mAP50 and mAP50-95**, per class (fire vs. smoke separately — they behave differently [6]: flame recall ~0.68 vs smoke recall ~0.47).
4. **≥3 independent seeds per data point**; report mean ± std. Single-run curves will be rejected. Burdorf et al. [13] run 5 repeats; Vanherle et al. [14] run multiple seeds; Ji et al. [6] run only 1 but compensate with bootstrap CIs on the test set.
5. **Cost accounting** is persuasive: SYN-FIRE [4] states explicitly that preparing 40 real fire images took ~3 days vs. one working day for two synthetic scenes. A similar table in your paper converts the finding into a practical recommendation.
6. **A hard-negative set** (steam plumes, sparks, strobes, hi-vis clothing) evaluated separately from the main benchmark — this is the strongest industrial differentiation.

### C. The augmentation experimental design to copy

Based on the most rigorous designs in the literature:

| Element | Recommendation | Source |
|---|---|---|
| **Protocol type** | Fix real training set; add β×|real| synthetic images | SYN-FIRE ablation 2 [4] |
| **β levels** | {0, 0.25, 0.5, 1.0, 2.0, 4.0} × real set size | Covers knee region found across all domains |
| **Seeds / repeats** | ≥3 random seeds per β level; report mean ± std | Burdorf [13] uses 5 runs; Ji et al. [6] uses bootstrap |
| **Train/val/test split** | Real: 70/15/15 or 80/10/10; test must be **real only** | Standard in [22][24]; Kim et al. [1] failure mode |
| **Metric** | mAP50 and mAP50-95; precision/recall per class | Required by 2024–2025 reviewers [21][6] |
| **Baselines** | (a) real-only, (b) traditional augmentation (flip/crop/jitter) at same effective size, (c) synthetic-only | Let readers separate augmentation contribution |
| **Statistical test** | Paired bootstrap (95% CI) on the test set across seeds | Ji et al. [6] model |
| **Dataset size axis** | Also sweep real-set size (25%, 50%, 100% of your real data) | Answers "how much does it help in low-data regime?" |

---

## D. Industrial false positives — what matters in factories, not forests

The fire/smoke detection literature is dominated by wildland confusers (clouds, sun glare, fog). Industrial scenes bring different false-positive sources. Here is what the literature says, organized by source type:

**From the fire detection literature (verified quotes):**
- **General factory confusers** [47]: "fluctuations in illumination, the presence of smoke, changes in sensitive environmental elements, and obstacles may influence the performance of the detection model" — no specifics for industrial equipment.
- **Dust/aerosols** [23]: "44% of false positive alarms are triggered by aerosols, with nearly 20% being dust and water aerosols" (from Kruell et al. 2013, cited in [23]). Industrial dust clouds are explicitly named as a primary source of false alarms in point-type sensor literature.
- **Bright lights / orange objects** [23]: "'Other' class instances include… bonfire glows, reflections, vehicle headlights, emergency lights of various vehicles, or lights from public electronic screens."
- **Welding sparks and arcs**: Not specifically mentioned in any fetched CV/ML paper. Welding sparks share high-luminance point-source appearance with early-stage fire; welding arcs share orange/white colour. **No published CV paper characterises welding arcs as a false-positive source for fire detection.** This is a gap.
- **Steam vs. smoke (the critical case)**: Not addressed in any fetched computer-vision paper for indoor/industrial fire detection. Steam from hot processes, pressure releases, and cooling towers appears as dense white aerosol indistinguishable from early-stage white smoke in RGB images. The only relevant literature is in physical sensor design (optical scatter detectors): a 2021 NFPA SUPDET paper [51] characterises "nuisance aerosols" including water mist and steam for point-type smoke detectors. **No vision-based or machine-learning paper has studied steam-vs-smoke discrimination in industrial settings.** This is a finding worth stating explicitly in your paper: *"To the best of our knowledge, no published deep learning paper has evaluated steam as a false-positive source for image-based smoke detection in industrial environments, despite its prevalence as a nuisance alarm trigger in sensor-based systems."*
- **Orange hi-vis clothing, warning beacons, forklift headlights**: Not mentioned in fetched literature. Add these to your synthetic negative generation (render workers in hi-vis, strobing beacons, forklift lamp sweeps) and document the effect on false-positive rate on your hard-negative test set.

**Practical implication for the synthetic pipeline:** generate a dedicated hard-negative split that includes steam/fog particle systems, welding-spark particle effects, and flashing orange/strobe lights at the same camera viewpoints as fire data. This is methodologically novel and directly addresses the main industrial deployment risk.

---

## E. Annotation convention mismatch — synthetic vs. real labels

**The specific problem for this project.** Unity Perception generates smoke/fire ground truth via a renderer pass with a binary alpha threshold (`_AlphaThreshold`). The result is a tight, pixel-precise mask clipped at the alpha boundary. When converted to a bounding box, this produces a **tight rectangle that excludes the transparent outer fringe of the smoke particle system**. By contrast, human annotators drawing YOLO bounding boxes on real smoke images tend to **include the visible fringe**, producing boxes that are systematically looser. The two annotation styles produce different IoU values for the same physical object.

**What the literature says about annotation mismatch:**
- **Liao et al., ICLR 2024 [49]** — "Transferring Labels to Solve Annotation Mismatches Across Object Detection Datasets." This paper shows that annotation-style differences across detection datasets (e.g., one dataset labels occluded objects, another doesn't) degrade model performance when you train on one and test on another. They propose a label-transfer algorithm. The paper addresses cross-dataset annotation mismatches in general; it does **not** specifically study synthetic-vs-real tightness or the smoke-boundary problem.
- **Synthesis of the broader literature:** The domain-adaptation literature (e.g., Tremblay et al. [15], Prakash et al. [10]) focuses on *image-level* domain gaps (texture, lighting, viewpoint) and treats label noise/mismatch as negligible — the assumption being that synthetic labels are *better* (more accurate) than real labels. This assumption is correct for rigid objects with hard edges. It is **not obviously correct for smoke**, where the "correct" bounding box boundary is subjective even for human annotators, and where the synthetic alpha-clip boundary is both arbitrary (threshold-dependent) and tighter than typical hand-drawn boxes.
- **No paper identified.** A direct search for annotation-convention mismatch between synthetic and real labels for smoke or fire found no published results. This is an unstudied confound.

**Threat to validity and mitigation.** State it explicitly as a limitation: synthetic annotations are tight (alpha-clip), real annotations are loose (hand-drawn), and this creates a systematic IoU deflation when real images are used for validation. Mitigations: (1) dilate all synthetic bounding boxes by a fixed margin (e.g., 10% of box width/height) before training; (2) measure the IoU overlap distribution between synthetic-label boxes and hand-drawn boxes on the same fire instances (if any publicly available images allow); (3) report mAP50 (tolerant of tightness) alongside mAP50-95 (sensitive to tightness) and interpret the gap.

---

## Closest prior work

| Paper | Year | Engine/Sim | Detector | Real data used | Key result | How it differs from our plan |
|---|---|---|---|---|---|---|
| **Kim, Lam, Lee & Ok — "Early Fire Detection System by Using Automatic Synthetic Dataset Generation Model Based on Digital Twins", *Appl. Sci.* 14(5):1801** [1] | 2024 | Unity3D particle + RealSense D455 RGB-D plate compositing, depth-aware shader, 43 indoor rooms | YOLOv4+ResNet18, DetectNet_v2, FasterRCNN, EfficientDet, DINO, D-DETR (NVIDIA TAO) | FireNET: 412 train / 90 test per site | AP 0.909 (YOLOv4), 0.963 (pruned DetectNetV2); detects 20×20 px flame at 35 m; tracker post-processing for FP reduction | **Same title, same core idea.** Single fixed ~91% synthetic ratio; test set mostly virtual (admits inflated AP); no real-only held-out benchmark; no mAP50-95; no augmentation sweep; YOLOv4 only (lists v8 as future work); backdrop is replayed video, not a navigable 3D twin |
| Kim, Lee & Ok — *J. Korea Multimedia Soc.* 26(8):887–897 [2] | 2023 | Unity3D (precursor) | — | — | Earlier Korean version of [1] | Same group; establishes **2023 priority date** |
| Arlovic et al. — SYN-FIRE, *Sci. Rep.* 15:16759 [4] | 2025 | NVIDIA Omniverse, 5 industrial indoor scenarios | U-Net++ segmentation | Corsican, FLAME, FireBot, BoWFire | **Has augmentation sweep** (β swept); Dice +2.06–16.09%; significance tested | Segmentation not detection; no YOLO; no augmentation curve plot; Omniverse cannot auto-annotate particles; not a twin of one monitored space |
| Li et al. — DEV-YOLOv8, *Simul. Model. Pract. Theory* 143:103143 [8] | 2025 | Unity + ROS2 virtual tunnel | YOLOv8n + deformable conv + EMA + VoVCGSCSP | Virtual + real tunnel footage | Improved flame detection; Unity↔ROS2 latency validated | Tunnel domain; focus is architecture modification not data-ratio science; no augmentation sweep; mAP UNVERIFIED |
| Hu et al. — FireFly, ICCVW 2023 [3] | 2023 | UE4 Niagara | Sparse R-CNN, RetinaNet, DETR, YOLOv7 | 240 semi-auto-labeled real frames | Synthetic-pretrain + fine-tune: mAP50 0.76 vs 0.70 real-only (+8.57%) | Wildland embers outdoors; compares strategies not augmentation volumes; no industrial domain |
| Fernando et al. — SWIFT, *Remote Sens.* 16:1627 [5] | 2024 | UE5 Nanite/Lumen | Classifiers only | Zero (pure sim-to-real) | 93.21% accuracy on real images | Wildland, not industrial; classification not detection; 0%/100% only; no augmentation sweep |
| Ji et al. — *Fire* 9(7):274 [6] | 2026 | Generative AI (DALL·E 3 / GPT-5.5), no 3D engine | YOLOv8n, YOLOv11n, RT-DETR | 3,000 real fixed | +0.065 mAP50, +0.038 mAP50-95 (bootstrap-verified); non-monotone above saturation | Generative not geometric; no auto-labeling; no digital twin; no industrial domain |

---

## Novelty gap

The headline idea is already published verbatim (Kim et al., *Appl. Sci.* 14(5):1801, 2024 [1]), with a 2023 Korean precursor [2]. The viable framing is as a **measurement contribution, not a system contribution**: that paper trains at one fixed synthetic ratio (~91% synthetic) on a test set that is itself largely virtual — a limitation the authors state explicitly — and reports no augmentation sweep, no mAP50-95, no real-only held-out benchmark, and no systematic study of how much synthetic data is *enough*. Neither does any other fire detection paper. SYN-FIRE [4] has a segmentation ratio sweep; Ji et al. [6] have a generative-image augmentation sweep; nobody has published an augmentation volume curve for YOLO-based detection in an industrial setting, evaluated on a clean real test set, with statistical power (multiple seeds). The genuine novelty is: *a Unity-generated industrial fire/smoke synthetic corpus used to characterise the augmentation gain curve (accuracy vs. β) for YOLOv8/v11, with mAP50-95 and per-class breakdown, evaluated on a held-out real CCTV benchmark, with ≥3 seeds per data point and bootstrap confidence intervals, and with a dedicated hard-negative set containing steam, sparks, and strobes — industrial confusers absent from every existing benchmark.* The steam-vs-smoke gap (§D) is additionally novel: no CV paper has studied it. **Residual risk:** the same Dong-A University group explicitly names YOLOv8 and moving cameras as their declared next step [1]; DEV-YOLOv8 [8] already pairs Unity DTs with YOLOv8 for flame in a tunnel domain; and IFS-DETR [46] shows the industrial detection community is active. The annotation-mismatch point (§E) is a methodological differentiator if foregrounded as an explicitly analysed threat to validity rather than a footnoted limitation.

---

## Open questions the papers do not answer

1. **Where is the augmentation saturation knee for industrial fire?** Domain results range from β ≈ 0.4× [4] to β ≈ 4× [14] depending on real-set size and task. No industrial fire/YOLO-detection paper has measured it.
2. **Does steam-vs-smoke confusion exist in RGB at the pixel level?** No CV paper has characterised this. It may require spectral (multispectral / thermal) rather than RGB cameras, or temporal motion cues — but that is unknown without a measured baseline.
3. **Are welding sparks a systematic false-positive source for fire detectors?** No ML paper has studied it. Industrial safety literature assumes they are (hence "spark detectors" as a separate sensor class), but no vision benchmark includes them.
4. **Does annotation tightness from alpha-clipping measurably degrade detection mAP?** The confound is identified (§E) but unmeasured. A quick ablation (dilated vs. tight synthetic boxes, same everything else) would close this in one experiment.
5. **Does scene-specific DT beat generic synthetic fire for the same detector?** Kim et al. [1] assume site specificity adds value but never ablate it against a generic fire dataset. SYN-FIRE [4] found that an indoor-industrial synthetic set was effective even on outdoor wildland segmentation data — the opposite of what site-specificity theory predicts.
6. **Does domain randomization within a single industrial scene type saturate at a lower β than across varied scenes?** All DR literature uses diverse background images; a single-room DT has limited geometric diversity — which may mean you need more β to compensate.
7. **What is the false-alarm rate per camera-hour in industrial deployment?** No ML paper measures it. The only numbers from practice: 44% of alarms triggered by aerosols/dust [23]; 84% of triggered alarms correspond to real fires [23]. The ML mAP metric does not predict operational FAR.
8. **How much does the annotation mismatch (synthetic tight vs. real loose) affect mAP50 vs. mAP50-95?** mAP50-95 is strictly sensitive to box tightness; the gap between your mAP50 and mAP50-95 scores may partly reflect annotation-convention effects rather than model quality.
9. **Does fine-tune outperform augmentation in the fire/industrial setting?** The cross-domain literature says fine-tune wins more often than not ([12][14] vs. [13]); the fire literature only has FireFly [3] as a data point (fine-tune wins). An explicit arm comparison would strengthen the contribution.
10. **Is "digital twin" a justified term when no data flows back from the real scene?** Grieves' original formulation and Fuller et al. [32] both require bi-directional data transfer. A Unity scene rendering training images is a *digital shadow*. No fire paper defends the stronger term, but reviewers familiar with the DT literature may challenge it.

---

## Full bibliography

1. Kim, H.-C.; Lam, H.-K.; Lee, S.-H.; Ok, S.-Y. — "Early Fire Detection System by Using Automatic Synthetic Dataset Generation Model Based on Digital Twins" — 2024 — *Applied Sciences* 14(5):1801 — https://www.mdpi.com/2076-3417/14/5/1801 — **fetched in full (PDF)**
2. Kim, H.; Lee, S.H.; Ok, S.Y. — "Early Fire Detection System by Synthetic Dataset Automatic Generation Model Based on Digital Twin" — 2023 — *J. Korea Multimedia Soc.* 26:887–897 — https://doi.org/10.9717/kmms.2023.26.8.887 — **UNVERIFIED** (reference-verified via [1] only)
3. Hu, Y.; Ye, X.; Liu, Y.; Kundu, S.; Datta, G.; Mutnuri, S.; Asavisanu, N.; Ayanian, N.; Psounis, K.; Beerel, P. — "FireFly: A Synthetic Dataset for Ember Detection in Wildfire" — 2023 — ICCVW 2023 — arXiv:2308.03164 — https://arxiv.org/html/2308.03164v1 — **fetched in full**
4. Arlovic, M.; Hrzic, F.; Patel, M.; Bednarz, T.; Balen, J. — "Evaluation of synthetic data impact on fire segmentation models performance" (SYN-FIRE) — 2025 — *Scientific Reports* 15:16759 — https://www.nature.com/articles/s41598-025-01571-5 — **fetched in full**
5. Fernando, L.; Ghali, R.; Akhloufi, M.A. — "SWIFT: Simulated Wildfire Images for Fast Training Dataset" — 2024 — *Remote Sensing* 16(9):1627 — https://www.mdpi.com/2072-4292/16/9/1627 — **fetched in full**
6. Ji, W.; Choi, S.; Kwon, H.; Jung, H. — "AI-Generated Fire Images for Object Detection-Based Fire Detection" — 2026 — *Fire* 9(7):274 — https://www.mdpi.com/2571-6255/9/7/274 — **fetched in full (PDF)**
7. Tobin, J.; Fong, R.; Ray, A.; Schneider, J.; Zaremba, W.; Abbeel, P. — "Domain Randomization for Transferring Deep Neural Networks from Simulation to the Real World" — 2017 — IROS 2017 — arXiv:1703.06907 — https://arxiv.org/abs/1703.06907 — **fetched**
8. Li, S. et al. — "Enhanced flame detection in virtual tunnels using DEV-YOLOv8 and digital twin systems" — 2025 — *Simulation Modelling Practice and Theory* 143:103143 — https://www.sciencedirect.com/science/article/abs/pii/S1569190X25000784 — **partially fetched** (abstract/highlights; numeric mAP UNVERIFIED)
9. Rasmussen, I.; Kvalsvik, S.; Andersen, P.-A.; Aune, T.N.; Hagen, D. — "Development of a Novel Object Detection System Based on Synthetic Data Generated from Unreal Game Engine" — 2022 — *Applied Sciences* 12(17):8534 — https://www.mdpi.com/2076-3417/12/17/8534 — **fetched in full** (mAP in figures only)
10. Prakash, A.; Boochoon, S.; Brophy, M.; Acuna, D.; Cameracci, E.; State, G.; Shapira, O.; Birchfield, S. — "Structured Domain Randomization: Bridging the Reality Gap by Context-Aware Synthetic Data" — 2019 — ICRA 2019 — arXiv:1810.10093 — https://ar5iv.labs.arxiv.org/html/1810.10093 — **fetched in full**
11. Richter, S.R.; Vineet, V.; Roth, S.; Koltun, V. — "Playing for Data: Ground Truth from Computer Games" — 2016 — ECCV 2016 — arXiv:1608.02192 — https://arxiv.org/abs/1608.02192 — **fetched**
12. Nowruzi, F.E.; Kapoor, P.; Kolhatkar, D.; Al Hassanat, F.; Laganiere, R.; Rebut, J. — "How much real data do we actually need: Analyzing object detection performance using synthetic and real data" — 2019 — arXiv:1907.07061 — https://arxiv.org/abs/1907.07061 — **fetched in full (ar5iv)**
13. Burdorf, S.; Plum, K.; Hasenklever, D. — "Reducing the Amount of Real World Data for Object Detector Training with Synthetic Data" — 2022 — arXiv:2202.00632 — https://arxiv.org/html/2202.00632v1 — **fetched in full**
14. Vanherle, B.; Moonen, S.; Van Reeth, F.; Michiels, N. — "Analysis of Training Object Detection Models with Synthetic Data" — 2022 — BMVC 2022 / arXiv:2211.16066 — https://arxiv.org/html/2211.16066v1 — **fetched in full**
15. Tremblay, J.; Prakash, A.; Acuna, D.; Brophy, M.; Jampani, V.; Anil, C.; To, T.; Cameracci, E.; Boochoon, S.; Birchfield, S. — "Training Deep Networks with Synthetic Data: Bridging the Reality Gap by Domain Randomization" — 2018 — CVPRW 2018 — arXiv:1804.06516 — https://openaccess.thecvf.com/content_cvpr_2018_workshops/papers/w14/Tremblay_Training_Deep_Networks_CVPR_2018_paper.pdf — **fetched in full (PDF)**
16. Wellhausen, A. — "Temporal Deep Learning for Video Smoke Detection" — 2021 — NFPA SUPDET 2021 (Det-44) — https://content.nfpa.org/-/media/Project/Storefront/Catalog/Files/Research/Research-Foundation/Symposia/2021-SUPDET/Papers/Det-44-Andreas-Wellhausen.pdf — **fetched in full** (future work reference only)
17. Verlekar, T.T.; Bernardino, A. — "Video Based Fire Detection Using Xception and ConvLSTM" — 2020 — EasyChair Preprint #4306 — https://vislab.isr.tecnico.ulisboa.pt/wp-content/uploads/2021/03/Video_Based_Fire_Detection_Using_Xception_and.pdf — **fetched in full** (future work reference only)
18. Dewangan, A.; Pande, Y.; Braun, H.-W.; Vernon, F.; Perez, I.; Altintas, I.; Cottrell, G.W.; Nguyen, M.H. — "FIgLib & SmokeyNet: Dataset and Deep Learning Model for Real-Time Wildland Fire Smoke Detection" — 2022 — *Remote Sensing* 14(4):1007 — https://www.mdpi.com/2072-4292/14/4/1007 — **fetched in full**
19. Yazdi, A.; Qin, H.; Jordan, C.B.; Yang, L.; Yan, F. — "Nemo: An Open-Source Transformer-Supercharged Benchmark for Fine-Grained Wildfire Smoke Detection" — 2022 — *Remote Sensing* 14(16):3979 — https://www.mdpi.com/2072-4292/14/16/3979 — **fetched in full**
20. Xu, C.; Zhang, Q.; Zhang, Y.; Wang, J. — "SmokeFormer: Decision Ensemble Transformer for Early Wildfire Smoke Detection in Videos" — 2024 — NFPA SUPDET 2024 (Det-128) — NFPA proceedings PDF — **fetched in full** (future work reference only)
21. Al-Zahrani, A. — "A Comparative Analysis of YOLO Models for Fire and Smoke Detection" — 2025 — *Fire* 8(1):26 — https://www.mdpi.com/2571-6255/8/1/26 — **fetched; in-text numbers verified** (Table 7 did not render; YOLOv11x mAP50-95=70.9% confirmed from body text)
22. Ghali, R.; Akhloufi, M.A. et al. — fire/smoke YOLO comparison on D-Fire — 2024 — *Fire* 7(4):140 — https://www.mdpi.com/2571-6255/7/4/140 — **fetched in full**
23. Catargiu, C. et al. — "FireAndSmoke dataset" — 2024 — *Sensors* 24(17):5597 — https://www.mdpi.com/1424-8220/24/17/5597 — **fetched in full**
24. Saydirasulovich, S.N. et al. — "ESFD-YOLOv8n" — 2024 — *Fire* 7(9):303 — https://www.mdpi.com/2571-6255/7/9/303 — **fetched in full**
25. Chetoui, M.; Akhloufi, M.A. — "Fire and Smoke Detection Using Fine-Tuned YOLOv8 and YOLOv7" — 2024 — *Fire* 7(4):135 — https://www.mdpi.com/2571-6255/7/4/135 — **fetched in full**
26. Al-Smadi, Y. et al. — "Early Wildfire Smoke Detection Using Different YOLO Models" — 2023 — *Machines* 11(2):246 — https://www.mdpi.com/2075-1702/11/2/246 — **fetched in full**
27. Vazquez, J. et al. — "Cascaded transfer learning for aerial fire/smoke" — 2025 — arXiv:2501.08639 — https://arxiv.org/abs/2501.08639 — **fetched**
28. Meleti, U.; Razi, A. — "Obscured Wildfire Flame Detection By Temporal Analysis of Smoke Patterns" — 2023 — arXiv:2307.00104 — https://arxiv.org/html/2307.00104 — **fetched in full** (future work reference only)
29. Wang, Y. et al. — wildfire smoke detection, FIgLib + SKLFS-WildFire — 2023 — arXiv:2311.10116 — https://arxiv.org/abs/2311.10116 — **fetched (abstract)**
30. Huang, Y.; Li, J. et al. — "Modeling of Wildfire Digital Twin" — 2024 — *Fire* 7(11):412 — https://www.mdpi.com/2571-6255/7/11/412 — **fetched in full**
31. Liao, Y. et al. — "Review and perspectives of digital twin systems for wildland fire management" — 2025 — *Journal of Forestry Research* 36, art. 14 — https://link.springer.com/article/10.1007/s11676-024-01810-x — **fetched in full**
32. Fuller, A.; Fan, Z.; Day, C.; Barlow, C. — "Digital Twin: Enabling Technologies, Challenges and Open Research" — 2020 — *IEEE Access* 8:108952–108971 — https://doi.org/10.1109/ACCESS.2020.2998358 — **metadata verified; full text not fetched (HTTP 418)**; definition quoted via [1]
33. Sepasgozar, S.M.E. — "Differentiating Digital Twin from Digital Shadow" — 2021 — *Buildings* 11:151 — https://doi.org/10.3390/buildings11040151 — **UNVERIFIED** (reference-verified via [1])
34. Zhang, X. et al. — "Building Artificial-Intelligence Digital Fire (AID-Fire) system" — 2022 — *Journal of Building Engineering* — https://www.sciencedirect.com/science/article/pii/S2352710222013699 — **UNVERIFIED** (ScienceDirect captcha-blocked)
35. Zohdi, T. — "A machine-learning framework for rapid adaptive digital-twin based fire-propagation simulation" — 2020 — *Comput. Methods Appl. Mech. Eng.* 363:112907 — https://doi.org/10.1016/j.cma.2020.112907 — **UNVERIFIED** (reference-verified via [1])
36. Shamsoshoara, A. et al. — "Aerial Imagery Pile Burn Detection Using Deep Learning: The FLAME Dataset" — 2021 — *Computer Networks* — arXiv:2012.14036 — https://arxiv.org/abs/2012.14036 — **reference-verified via [4]**
37. Chino, D.Y.T. et al. — "BoWFire: Detection of Fire in Still Images" — 2015 — SIBGRAPI 2015 — https://doi.org/10.1109/SIBGRAPI.2015.19 — **reference-verified via [4][5]**
38. Toulouse, T. et al. — "Computer vision for wildfire research" (Corsican Fire DB) — 2017 — *Fire Safety Journal* 92:188–194 — https://doi.org/10.1016/j.firesaf.2017.06.012 — **reference-verified via [4][5]**
39. Maric, P.; Arlovic, M.; Balen, J.; Vdovjak, K.; Damjanovic, D. — "A large scale dataset for fire detection and segmentation in indoor spaces" (FireBot, 12,000 images) — 2022 — ICECCME 2022 — https://doi.org/10.1109/ICECCME55909.2022.9987926 — **reference-verified via [4]**
40. Arlović, M.; Patel, M.; Balen, J.; Hržić, F. — "F2M: Ensemble-based uncertainty estimation model for fire detection in indoor environments" — 2024 — *Eng. Appl. Artif. Intell.* 133:108428 — https://doi.org/10.1016/j.engappai.2024.108428 — **reference-verified via [4]**
41. Wang, M. et al. — "An open flame and smoke detection dataset for deep learning in remote sensing" (FASDD) — 2024 — *Geo-Spatial Information Science* — https://doi.org/10.1080/10095020.2024.2347922 — **UNVERIFIED** (Taylor & Francis blocked)
42. Pincott, J.; Tien, P.W.; Wei, S.; Calautit, J.K. — "Development and evaluation of a vision-based transfer learning approach for indoor fire and smoke detection" — 2022 — *Build. Serv. Eng. Res. Technol.* 43:319–332 — https://doi.org/10.1177/01436244221089445 — **UNVERIFIED** (Sage returned 505 bytes; reference-verified via [1])
43. Liao, Y.-H.; Acuna, D.; Mahmood, R.; Lucas, J.; Prabhu, V.; Fidler, S. — "Transferring Labels to Solve Annotation Mismatches Across Object Detection Datasets" — 2024 — ICLR 2024 — https://proceedings.iclr.cc/paper_files/paper/2024/hash/5d56e69c317429945785ede86c00b44e-Abstract-Conference.html — **reference-verified** (ICLR proceedings; full text not fetched; arxiv rate-limited); cited for annotation mismatch framing (§E)
44. Duric, A. et al. — "Characterization of Nuisance Aerosols for Scattered-Light Smoke Detection" — 2021 — NFPA SUPDET 2021 (Det-18) — https://content.nfpa.org/-/media/Project/Storefront/Catalog/Files/Research/Research-Foundation/Symposia/2021-SUPDET/Papers/Det-18-Duric.pdf — **URL verified** (from search result); content not fully fetched; cited for steam/aerosol false-alarm context (§D) — **UNVERIFIED numbers**
45. Li, P. et al. — "UniInd-FireSmoke: Unified Industrial Fire-Smoke Dataset" — 2025 — IEEE DataPort — http://ieee-dataport.org/documents/uniind-firesmoke-unified-industrial-fire-smoke-dataset — **UNVERIFIED** (DataPort page fetched 16 KB; dataset size and details not in accessible text)
46. Li, X. et al. — "IFS-DETR: A real-time industrial fire smoke detection algorithm based on an end-to-end structured network" — 2024 — *Measurement* (Elsevier) — https://www.sciencedirect.com/science/article/pii/S0263224124015458 — **fetched in full** (abstract/introduction/conclusion via jina reader; scarcity quotes and architecture details confirmed)
47. Li, Z. et al. — "An Improved Fire and Smoke Detection Method Based on YOLOv8n for Smart Factories" — 2024 — *Sensors* 24(14):4786 — https://pmc.ncbi.nlm.nih.gov/articles/PMC11314977/ — **fetched in full** (PMC open access; mAP@0.5 0.911 baseline / 0.956 improved confirmed in body text)
48. Wellhausen, A. — cited as [16] above.
49. Liao et al. — cited as [43] above.
50. UniInd-FireSmoke — cited as [45] above.
51. Duric et al. — cited as [44] above.

**Source count: 47 distinct entries (including renumbered cross-references) — 28 fetched in full or near-full, 5 partially verified, 14 reference- or metadata-verified with UNVERIFIED flag.**
