#!/usr/bin/env python
"""Train YOLO over (beta, seed) pairs and append rows to results.csv.

Loops over every combination of --betas and --seeds; calls make_mix.py via
subprocess to build the dataset dir, then trains and validates on the real
test split.  Skips a (beta, seed) pair if a row already exists (idempotent).
CSV is flushed after every row so a crash loses at most one overnight run.

FIXED CONFIG (§3, trap 5.12):  model=yolo26n.pt  imgsz=512  batch=16
  Do not change imgsz or batch without re-profiling on coco128 — at imgsz=640
  YOLO26n uses 4,682 MB VRAM, overflows 4 GB, and WDDM pages silently.

    python scripts/train_sweep.py --data-root datasets --names smoke fire
"""
import argparse
import csv
import datetime
import os
import platform
import re
import subprocess
import sys
from pathlib import Path

FIELDNAMES = [
    "arm", "beta", "seed", "model", "imgsz", "batch", "epochs", "patience",
    "map50", "map50_95", "fire_p", "fire_r", "fire_ap50",
    "smoke_p", "smoke_r", "smoke_ap50",
    "precision", "recall",
    "weights_path", "run_dir", "timestamp",
    "host", "gpu_name",
]
# NOTE — hardware consistency rule:
# Every arm of the β-sweep (β = 0, 0.25, 0.5, 1, 2, 4; arms 1–6) MUST run on one
# machine. cuDNN kernel selection differs by GPU and shifts mAP by 0.02–0.07,
# an amount comparable to the synthetic-augmentation effect being measured.
# Control arms 7–10 may run on different hardware because they are not
# points on the β-curve.

BETA_TO_ARM = {0.0: 1, 0.25: 2, 0.5: 3, 1.0: 4, 2.0: 5, 4.0: 6}
# Physical VRAM limit on the project GPU is 4,096 MB.  Measured first-epoch peak
# on the real D-Fire dataset (2,000 images, batch=16, imgsz=512) was 3,854 MB —
# 874 MB more than the coco128 estimate (2,980 MB) used in the original §3 budget.
# Abort if any arm's first epoch exceeds this threshold: WDDM paging degrades
# throughput from ~41 img/s to ~3.6 img/s silently, with no error message.
VRAM_ABORT_MB = 3950  # 4,096 − 146 margin; 96 MB above the measured baseline peak


def _vram_abort_callback(trainer):
    """After epoch 0 (first epoch), check nvidia-smi VRAM usage.

    Raises RuntimeError if usage exceeds VRAM_ABORT_MB.  A silent 4.5× slowdown
    produces valid-looking metrics that are incomparable to arms that ran at full
    speed — worse than a clean crash.  Called via model.add_callback() before
    model.train() so every arm is guarded without changing the training call.
    """
    if trainer.epoch != 0:
        return
    try:
        out = subprocess.check_output(
            ["nvidia-smi", "--query-gpu=memory.used", "--format=csv,noheader,nounits"],
            text=True).strip().split("\n")[0].strip()
        mb = int(out)
        print(f"VRAM check after epoch 1: {mb} MB  (abort threshold: {VRAM_ABORT_MB} MB)")
        if mb > VRAM_ABORT_MB:
            raise RuntimeError(
                f"VRAM ABORT: {mb} MB exceeds {VRAM_ABORT_MB} MB threshold "
                f"(physical 4,096 MB; β=0 baseline peak was 3,854 MB). "
                f"WDDM would page silently and slow training to ~3.6 img/s. "
                f"Stop, reduce batch from {trainer.args.batch} to 8, re-profile "
                f"on coco128, then re-run ALL arms at the new batch size — "
                f"mixing batch sizes across arms invalidates the comparison.")
    except FileNotFoundError:
        print("WARNING: nvidia-smi not found; VRAM abort check skipped")



def already_done(results_csv, beta, seed, model):
    """Return True if this (beta, seed, model) row already exists."""
    if not results_csv.exists():
        return False
    with open(results_csv, newline="") as fh:
        for row in csv.DictReader(fh):
            if (float(row["beta"]) == beta and int(row["seed"]) == seed
                    and row["model"] == model):
                return True
    return False


def run_make_mix(args, beta, seed):
    cmd = [
        sys.executable, str(Path(__file__).parent / "make_mix.py"),
        "--beta", str(beta),
        "--seed", str(seed),
        "--real-dir", str(args.real_dir),
        "--synth-dir", str(args.synth_dir),
        "--out-root", str(args.data_root),
        "--names", *args.names,
    ]
    subprocess.run(cmd, check=True)


def val_metrics(val_result, names):
    """Extract per-class and overall metrics from an Ultralytics val result."""
    metrics = {}
    try:
        # overall
        metrics["map50"] = float(val_result.box.map50)
        metrics["map50_95"] = float(val_result.box.map)
        metrics["precision"] = float(val_result.box.mp)
        metrics["recall"] = float(val_result.box.mr)
        # per-class: Ultralytics stores class-indexed arrays
        for i, name in enumerate(names):
            try:
                metrics[f"{name}_p"] = float(val_result.box.p[i])
                metrics[f"{name}_r"] = float(val_result.box.r[i])
                metrics[f"{name}_ap50"] = float(val_result.box.ap50[i])
            except (IndexError, AttributeError):
                metrics[f"{name}_p"] = metrics[f"{name}_r"] = metrics[f"{name}_ap50"] = ""
    except AttributeError as exc:
        print(f"WARNING: could not parse val metrics ({exc}); writing empty cells")
    return metrics


def main():
    ap = argparse.ArgumentParser(description=__doc__,
                                 formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--betas", type=float, nargs="+", default=[0, 0.25, 0.5, 1.0, 2.0, 4.0])
    ap.add_argument("--seeds", type=int, nargs="+", default=[0, 1, 2])
    ap.add_argument("--model", default="yolo26n.pt",
                    help="Ultralytics model name; fixed param — do not change to 11n "
                         "without re-profiling VRAM (trap 5.12)")
    # imgsz and batch are explicit args so they appear in every saved row.
    # Defaults are the VRAM-safe values from §3; changing them is a code change,
    # not a silent runtime default reverting to 640 (trap 5.12).
    ap.add_argument("--imgsz", type=int, default=512)
    ap.add_argument("--batch", type=int, default=16)
    ap.add_argument("--epochs", type=int, default=100,
                    help="Restored from 60 to 100: β=0 baseline hit best.pt at epoch 59/60; "
                         "cap was binding and would inflate apparent synthetic benefit. "
                         "Must be identical across ALL arms — mixing epoch counts invalidates comparison.")
    ap.add_argument("--patience", type=int, default=20)
    ap.add_argument("--data-root", type=Path, default=Path("datasets"),
                    help="root under which make_mix.py writes run_b*_s*/ dirs")
    ap.add_argument("--real-dir", type=Path, default=Path("data/real_fixed"))
    ap.add_argument("--synth-dir", type=Path, default=Path("data/synth/pool"))
    ap.add_argument("--project", type=Path, default=Path("runs/train"))
    ap.add_argument("--results", type=Path, default=Path("results.csv"))
    ap.add_argument("--names", nargs="+", required=True,
                    help="class names in index order — MUST match the real labels; "
                         "see notes/dfire-inventory.md before setting")
    ap.add_argument("--dry-run", action="store_true",
                    help="print what would run without calling Ultralytics")
    args = ap.parse_args()

    if args.imgsz != 512:
        print(f"WARNING: imgsz={args.imgsz}, not 512. At batch={args.batch} "
              f"YOLO26n needs 4,682 MB at imgsz=640, overflowing 4 GB VRAM. "
              f"Re-profile on coco128 before training (trap 5.12).")

    write_header = not args.results.exists()
    args.results.parent.mkdir(parents=True, exist_ok=True)
    csv_fh = open(args.results, "a", newline="")
    writer = csv.DictWriter(csv_fh, fieldnames=FIELDNAMES, extrasaction="ignore")
    if write_header:
        writer.writeheader()
        csv_fh.flush()

    if not args.dry_run:
        import torch
        from ultralytics import YOLO

    for beta in args.betas:
        for seed in args.seeds:
            if already_done(args.results, beta, seed, args.model):
                print(f"SKIP beta={beta:g} seed={seed} — row already in {args.results}")
                continue
            tag = f"beta={beta:g} seed={seed}"
            if args.dry_run:
                print(f"DRY-RUN: would train {tag} model={args.model} "
                      f"imgsz={args.imgsz} batch={args.batch} epochs={args.epochs}")
                continue

            data_yaml = args.data_root / f"run_b{beta:g}_s{seed}" / "data.yaml"

            # Pre-flight check: if a run dir was built by a previous make_mix.py call
            # (possibly with different --names), catch the mismatch NOW before run_make_mix
            # overwrites the yaml and before the GPU is touched.  run_make_mix always
            # rewrites the yaml with whatever names it receives, so a post-write check
            # can never see a mismatch — the evidence is gone by then.
            def _check_yaml_names(yaml_path, expected, label):
                txt = yaml_path.read_text()
                m = re.search(r"^names:\s*\[(.+)\]", txt, re.MULTILINE)
                assert m, (f"{yaml_path} has no 'names: [...]' line "
                           f"({label}) — make_mix.py format changed?")
                found = [n.strip() for n in m.group(1).split(",")]
                assert found == expected, (
                    f"--names mismatch ({label}): train_sweep got {expected} "
                    f"but {yaml_path} has {found}. "
                    f"Delete the run dir and re-run, or fix --names.")

            if data_yaml.exists():
                _check_yaml_names(data_yaml, args.names, "pre-existing")

            run_make_mix(args, beta, seed)
            _check_yaml_names(data_yaml, args.names, "post-make_mix")  # format guard

            run_name = f"b{beta:g}_s{seed}"
            arm = BETA_TO_ARM.get(beta, 0)
            model = YOLO(args.model)
            model.add_callback("on_train_epoch_end", _vram_abort_callback)
            # seed governs both the synthetic data sample (via make_mix.py above) and
            # Ultralytics' own weight init, augmentation sampling, and dataloader shuffle.
            # Without this, β=0 produces three bit-identical runs (no synthetic pool means
            # make_mix.py's random.sample is never called), so σ_baseline = 0 and every
            # paired bootstrap CI is artificially narrow.
            train_result = model.train(
                data=str(data_yaml),
                epochs=args.epochs,
                patience=args.patience,
                imgsz=args.imgsz,       # explicit: never falls through to Ultralytics' 640 default
                batch=args.batch,       # explicit: same reason
                seed=seed,              # one seed governs data sample + training randomness
                deterministic=True,     # make a given seed exactly reproducible
                # Ultralytics' optimizer="auto" switches from AdamW to MuSGD when
                # iterations exceed 10,000 (ceil(n_images/64)*epochs).  Arms 6 and 8
                # cross that threshold, so without pinning they would train under a
                # different optimiser than the rest of the matrix.  The values below
                # reproduce the measured β=0 baseline exactly (confirmed from its log).
                optimizer="AdamW",      # pin: prevent auto-switch to MuSGD on large arms
                lr0=0.001667,           # AdamW lr_fit at 2 000-image baseline (trap: auto varies)
                momentum=0.9,           # matches β=0 baseline; keep constant across all arms
                project=str(Path(args.project).resolve()),  # absolute path; prevents Ultralytics
                name=run_name,                              # prepending its own runs/detect/ prefix
                workers=0,              # pin: disables pin_memory thread entirely; avoids
                                        # CUDA resource-already-mapped when Unity is open
                verbose=False,
            )
            best_weights = Path(train_result.save_dir) / "weights" / "best.pt"
            val_result = YOLO(str(best_weights)).val(
                data=str(data_yaml),
                split="test",
                imgsz=args.imgsz,
                batch=args.batch,
            )
            metrics = val_metrics(val_result, args.names)
            row = {
                "arm": arm, "beta": beta, "seed": seed,
                "model": args.model,
                "imgsz": args.imgsz, "batch": args.batch,
                "epochs": args.epochs, "patience": args.patience,
                "weights_path": str(best_weights),
                "run_dir": str(train_result.save_dir),
                "timestamp": datetime.datetime.now().isoformat(timespec="seconds"),
                "host": platform.node(),
                "gpu_name": torch.cuda.get_device_name(0) if torch.cuda.is_available() else "cpu",
            }
            row.update(metrics)
            writer.writerow(row)
            csv_fh.flush()
            print(f"DONE {tag}  mAP50={metrics.get('map50', '?'):.4f}")

    csv_fh.close()


if __name__ == "__main__":
    main()
