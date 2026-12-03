# Team split and track interfaces

This document is the ownership map and the three cross-track interfaces.
Every interface is stated with its exact format so neither side needs to guess.

## Ownership table

| Track | Owner | Owns (exclusive write) |
|---|---|---|
| A — Synthetic generator | Can | `unity/**`, `scripts/solo_to_yolo.py`, `scripts/fetch_assets.py`, `assets/CREDITS.md` |
| B — Training & sweep | Furkan | `scripts/train_sweep.py`, `scripts/make_mix.py`, `scripts/prepare_real.py`, `scripts/fetch_dfire.py`, `results.csv` |
| C — Statistics & benchmark | Dina | `scripts/bootstrap_ci.py`, `scripts/make_table.py`, `scripts/eval_hardneg.py`, `scripts/acquire_nuisance.py`, `scripts/fetch_nuisance.py`, `hardneg*.csv`, `notes/**` |

A track does not edit another track's files. Cross-track changes are
raised as issues addressed to the owning track, never made silently.

---

## Interface 1 — A → B: Synthetic pool

**Who:** Can (Track A) delivers; Furkan (Track B) consumes.

**Where:** `data/synth/pool/{images,labels}/`

This exact path is the default of `scripts/make_mix.py --synth-dir` and
`scripts/train_sweep.py --synth-dir`. Do not use any other path.

**Format:**
- One PNG image per frame in `data/synth/pool/images/`
- One matching `.txt` label file per image in `data/synth/pool/labels/`
- Class IDs: **0 = smoke, 1 = fire** (must match the class order invariant)
- Label format: YOLO normalised `cx cy w h`, all values in `[0, 1]`
- Nuisance frames: empty `.txt` file (zero bytes), not absent

**Delivery:** a zip of `data/synth/pool/` plus the console output of
`scripts/solo_to_yolo.py` showing the non-empty-label ratio. The ratio
must be ≥ 0.95 — if it is not, the pool is not ready. Do not share a pool
that failed this gate.

---

## Interface 2 — B → C: results.csv

**Who:** Furkan (Track B) appends; Dina (Track C) reads.

**File:** `results.csv` (append-only)

**Columns (23 total after Step 4 provenance additions):**

```
arm, beta, seed, model, imgsz, batch, epochs, patience,
map50, map50_95, fire_p, fire_r, fire_ap50,
smoke_p, smoke_r, smoke_ap50, precision, recall,
weights_path, run_dir, timestamp, host, gpu_name
```

One row per `(beta, seed)` pair. `train_sweep.py` skips any pair that
already exists, so reruns are idempotent and do not duplicate rows.

Dina reads `map50`, `fire_ap50`, `smoke_ap50`, `seed`, and `beta` columns.
She reads `weights_path` as the pointer to the checkpoint for
`eval_hardneg.py` and `bootstrap_ci.py`.

**Merge conflicts** on `results.csv` are resolved by taking the union of
data rows from both sides — never by discarding one side.

---

## Interface 3 — B → C: Checkpoints

**Who:** Furkan (Track B) produces; Dina (Track C) consumes for inference.

**Pointer:** `weights_path` column in `results.csv`. Dina reads that path
to locate the checkpoint for each row.

**Rule:** The team runs on separate machines. The person who trains a
checkpoint runs the GPU step locally and **commits only the resulting
`results.csv` row** — the weights file stays on that person's machine.
If cross-machine checkpoint access is needed, use the shared Drive, not
git (a sweep's worth of weights far exceeds the 100 MB per-file git limit).

The one exception: `checkpoints/b0_s0_best.pt` (5.2 MB, committed) is the
tracked canonical copy of the β=0 seed=0 baseline. It is the input for
Track C's bootstrap validation step.
