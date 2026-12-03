# Track B — Training & sweep brief (Furkan)

Paste this file into a fresh coding agent with no other context. It is
self-contained for Track B's scope.

---

## Project summary

This is a university research project measuring whether adding Unity-rendered
synthetic fire/smoke images to a fixed real training set (D-Fire, 2,000
images) improves YOLO detection accuracy on a real, held-out test set.
Current state: β=0, seed=0 baseline is measured (mAP50=0.6233, early-stopped
epoch 82/100, produced on Can's GTX 1650). Track B completes the β-sweep
(seeds 1 and 2 at β=0, then all betas and control arms 7 and 10).

## Track B goal

Complete the β-sweep to 3 seeds × 6 β values (arms 1–6) plus control arms 7
and 10. Append one `results.csv` row per run. Deliver `results.csv` to
Track C.

---

## Exclusive files (Track B writes; other tracks do not touch these)

- `scripts/train_sweep.py`
- `scripts/make_mix.py`
- `scripts/prepare_real.py`
- `scripts/fetch_dfire.py`
- `results.csv`

---

## Prerequisites (run once; both scripts are idempotent)

```
python scripts/fetch_dfire.py
python scripts/prepare_real.py
```

`fetch_dfire.py` downloads D-Fire from `Stevebirth/fire-ulm-dfire` on
Hugging Face, verifies SHA-256
`a128a072a0b17dc538c4c6660053fa37a5c29bbf6aef1c3b93885127adf51663`,
extracts to `data/dfire/`, and asserts train=15,499 / val=1,722 / test=4,306.

> **Existing local install (Can's machine only):** The initial session extracted
> the zip into `data/dfire/dfire_yolo/` rather than directly into `data/dfire/`.
> Run `fetch_dfire.py` once — it detects the nested layout, skips the 3 GB
> download, and flattens `dfire_yolo/` up to `data/dfire/{train,val,test,...}`
> automatically. After that, all scripts use `data/dfire/` as the canonical root.
> Fresh installs (Furkan, Dina) always get the flat layout from the first run.

`prepare_real.py` samples 2,000 train + 500 val images from the D-Fire train
split with seed=1337, writes them to `data/real_fixed/`, and prints
`OK: zero hash overlap across train/val/test`. If that assertion does not
print, the data is contaminated — do not train.

---

## Provenance of the existing β=0 seed=0 row

The existing row in `results.csv` was produced on **Can's GTX 1650**.
Furkan re-runs β=0 at seeds 1 and 2 on his machine. The existing seed=0 row
is **kept as-is** — do not delete or overwrite it. The pair (seed=0 on Can's
GTX 1650 vs seeds 1,2 on Furkan's GPU) becomes a free cross-machine
reproducibility check and a data point about GPU-induced variance, which is
scientifically useful. `train_sweep.py` skips any existing `(beta, seed)` row
automatically.

---

## Hardware consistency rule

The entire β-sweep (arms 1–6, β = 0, 0.25, 0.5, 1, 2, 4) must run on
**one machine**. Different GPUs select different cuDNN kernels and can shift
mAP by +0.02 to +0.07, comparable to the effect being measured. If that
single machine changes mid-sweep, record it in `results.csv`'s `host` and
`gpu_name` columns and raise it as a decision before continuing.

**If `VRAM_ABORT_MB = 3950` fires** (train_sweep.py raises RuntimeError after
epoch 1): do NOT lower `batch` for that arm only — a smaller batch on one arm
invalidates the comparison. Escalate before any further run. The whole sweep
may need to move to a different machine.

Control arms 7 and 10 may run on a different machine because they are not
points on the β-curve; `host` and `gpu_name` document which machine ran them.

---

## Commands

### Step 1 — Complete the β=0 arm (3 seeds)

```
python scripts/train_sweep.py \
  --betas 0 \
  --seeds 1 2 \
  --names smoke fire \
  --real-dir data/real_fixed \
  --results results.csv
```

This appends seeds 1 and 2 for β=0. The existing seed=0 row is not touched.

### Step 2 — Run the β-sweep proper (after Track A delivers data/synth/pool/)

```
python scripts/train_sweep.py \
  --betas 0.25 0.5 1 2 4 \
  --seeds 0 1 2 \
  --names smoke fire \
  --real-dir data/real_fixed \
  --synth-dir data/synth/pool \
  --results results.csv
```

`make_mix.py` is called internally for each `(beta, seed)` pair. Any pair
whose row already exists in `results.csv` is silently skipped.

### Step 3 — Arm 7 (classical-augmentation control)

Arm 7 uses 2,000 real images over **200 epochs** (matching total image-passes
at β=1 — 2,000 × 200 = 400k passes = 4,000 synth × 100 epochs). One seed.

```
python scripts/train_sweep.py \
  --betas 0 \
  --seeds 0 \
  --names smoke fire \
  --real-dir data/real_fixed \
  --results results.csv \
  --epochs 200 \
  --arm-override 7
```

(Confirm the exact flag name from `train_sweep.py --help`; adjust if the
implementation uses a different mechanism for arm 7.)

### Step 4 — Arm 10 (YOLO11n cross-check at β=0 and β=1)

```
python scripts/train_sweep.py \
  --betas 0 1 \
  --seeds 0 \
  --names smoke fire \
  --real-dir data/real_fixed \
  --synth-dir data/synth/pool \
  --results results.csv \
  --model yolo11n.pt \
  --arm-override 10
```

---

## Acceptance per run

A run is valid if **all three** conditions hold:
1. A new row appears in `results.csv` with `map50` populated (non-zero).
2. Both `fire_ap50` and `smoke_ap50` are non-zero. A zero means one class
   never trained successfully — that arm's result is invalid.
3. No `VRAM ABORT` message appears in the log. A VRAM abort means the run
   completed under WDDM paging (throughput ~3.6 img/s instead of ~41.5
   img/s) and is not comparable to other arms.

---

## Verification query (run after β=0 arm is complete)

```
python -c "
import csv
r = [x for x in csv.DictReader(open('results.csv')) if x['beta']=='0.0']
print(len(r), [(x['seed'], x['map50'], x['fire_ap50'], x['smoke_ap50']) for x in r])
"
```

Expect: **3 rows** (seeds 0, 1, 2), all four metrics non-zero in each row.
If `std` is 0 across all three seeds for mAP50, the seed is not propagating
to Ultralytics' internal RNG — diagnose before running further arms.

---

## Invariants you must not break

- `imgsz=512`, `batch=16`, `epochs=100`, `patience=20`
- `optimizer=AdamW`, `lr0=0.001667`, `momentum=0.9`
  (pinned in `train_sweep.py` to prevent Ultralytics `auto` switching arms
  6 and 8 to MuSGD — see `notes/methods.md` §5.0)
- Class order passed to train: **`--names smoke fire`** (0=smoke, 1=fire)
- `data/dfire/test` is never touched during training or any decision
- `VRAM_ABORT_MB = 3950` in `train_sweep.py` stays as-is

## Append-only files

`results.csv` is **append-only**. Never edit or delete an existing row.
Merge conflicts: take the union of data rows from both sides.

---

## Interface you consume (A → B)

Track A delivers `data/synth/pool/{images,labels}/` before you run β>0 arms.
See `docs/team-split.md` Interface 1. Do not run β>0 until that pool exists
and its non-empty ratio ≥ 0.95 is confirmed.

## Interface you deliver (B → C)

`results.csv` — append-only, one row per `(beta, seed)`. Track C reads
`map50`, `fire_ap50`, `smoke_ap50`, `seed`, `beta`, and `weights_path`.
See `docs/team-split.md` Interface 2 and 3.

---

## Branch

Work on `track-b-training`. Merge to `master` by pull request.
