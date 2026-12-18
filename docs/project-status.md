# Project status and team handoff

## What we are testing

Does adding Unity-generated fire and smoke images to a fixed real D-Fire training set improve YOLO detection on real images? The primary metric is **mAP50**. A separate hard-negative benchmark measures false alarms on real scenes without fire. Here, β is the number of synthetic training images per real training image: β=0 is real-only; β=0.5 adds 1,000 synthetic images to 2,000 real images.

## Work completed

- **Real-data pipeline:** The fixed D-Fire split uses seed 1337: 2,000 training and 500 validation images. Historical runs use YOLO26n. The official D-Fire test split is not a training or tuning set. See the [training brief](track-b-training.md) for setup and pinned settings.
- **Unity capture:** The HDRP migration, scene reorganization, and capture preview and validation tools landed in commit `800ec3e`. The existing [IndustrialFire scene](../unity/Assets/Scenes/IndustrialFire/IndustrialFire.unity) is a starting point. The local `data/synth/pool` inspected for this handoff contains 2,001 PNGs and 2,001 matching label files, 2,000 of them non-empty. This is a local file count, not the original conversion log or evidence that the three new scene exports exist.
- **Training:** [results.csv](../results.csv) records two real-only runs and two β=0.5 runs. Neither mixture run beats its same-seed baseline on mAP50. Seed 1 improves on mAP50–95, but that is not the primary success metric. These runs are historical evidence, not a controlled comparison of the new scenes.

| Seed | Real-only mAP50 | β=0.5 mAP50 | Δ mAP50 (mixture − real-only) |
|---|---:|---:|---:|
| 0 | 0.6233 | 0.6139 | −0.0094 |
| 1 | 0.6418 | 0.6360 | −0.0058 |

- **False alarms:** At confidence 0.25, the seed-0 real-only model raised at least one false alarm on **28.1%** of the audited in-scope images (66/235; 81 detections). The secondary unaudited 222-image result was **26.1%** (58/222). See [hardneg.csv](../hardneg.csv), lines 6 and 2.

## New workloads: all three build, capture, and train

| Member | Own Unity scene and synthetic export | Additional responsibility |
|---|---|---|
| Can | **Outdoor loading bay:** daylight, varied camera distances, cluttered backgrounds | Maintain the shared Unity capture pipeline, integrate scene changes, and help verify exports |
| Dina | **Warehouse:** small, distant smoke and low-light views | Compare validation deltas; validate the bootstrap and report finalist accuracy and false alarms |
| Furkan | **Machine bay:** visible flame, dense smoke, partial occlusion | Coordinate the validation-only training procedure and run the official matched comparison |

Each person builds their own scene, captures and converts its output, and trains a model locally with that export. Deliver the scene, a versioned dataset with at least 1,000 usable image/label pairs for the first round, the conversion log showing **≥95% non-empty labels**, and the matched training results. Keep `0 = smoke, 1 = fire` and share large datasets and checkpoints outside Git. Existing ownership and handoffs remain in the [team split](team-split.md).

## Remaining work and order

1. **Prepare the first parallel round.** Can shares the working capture setup. Furkan provides a common validation-only procedure with the original training settings and VRAM gate intact. Do not run `train_sweep.py` as-is for exploration: it automatically scores the test split.
2. **Capture and screen on real validation.** Can, Dina, and Furkan each train β=0.5 and β=0 at seed 0 on the same GPU for their pair. Record the scene and export version, β, seed, hardware, validation mAP50, and checkpoint paths outside the official results file. Compare the change from each member's own baseline, not raw cross-GPU scores. If no candidate improves, revise scenes, try pooled data, or change β using validation results only.
3. **Freeze and confirm.** Once a candidate improves on validation, freeze the scene export(s), sampled pool, and β before opening the test set. Furkan runs both arms on one machine at seeds 0, 1, and 2, then evaluates on the held-out test. Store the full matched confirmation in a separate versioned results file so historical `(β, seed)` rows remain unchanged and are not mixed into the new comparison.
4. **Quantify the effect and finish the planned study.** Dina checks that `bootstrap_ci.py --validate` reproduces the canonical 0.6233 mAP50 to three decimals before trusting intervals. Report per-seed deltas, their mean and spread, and the paired image-level 95% interval. A positive mean is a measured gain; claim a supported improvement only if the paired interval is wholly above zero. Report a null or uncertain result as such and don't pick a new finalist using test scores. The full β sweep and controls in the [training brief](track-b-training.md), plus nuisance benchmark coverage and the finalist false-alarm check in the [statistics brief](track-c-stats.md), remain separate from this first confirmation milestone.
