# AGENTS.md — Shared contract for all coding agents on this repo

Read this file before touching any code in this repository. It is the contract
all three tracks (and their coding agents) operate under. Track-specific
detail lives in `docs/team-split.md` and `docs/track-{a,b,c}-*.md`.

## 1. Project summary

This project measures whether augmenting a fixed real training set (D-Fire,
public fire/smoke dataset) with Unity-generated synthetic fire/smoke images
improves YOLO detection accuracy on a real, held-out test set, and separately
characterises how often the same detector raises false alarms on industrial
scenes containing no fire at all (steam, welding sparks, beacons, headlights,
hi-vis clothing). Work is split three ways: **Track A** builds the Unity
synthetic-image generator, **Track B** runs the training sweep, **Track C**
runs the statistics and the hard-negative benchmark. Current state: the
real-data pipeline and the β=0 (real-only) baseline are measured; the Unity
synthetic branch is blocked on an HDRP migration (Track A); the β-sweep beyond
seed 0 and the bootstrap validation are not yet run.

## 2. Current measured numbers — do not restate without the source

- **Baseline (β=0, seed=0):** mAP50 = **0.6233**, mAP50-95 = **0.3213**.
  Early-stopped at epoch 82/100 (patience=20). Source: `results.csv` row 1,
  `notes/methods.md` §6.2. Checkpoint: `checkpoints/b0_s0_best.pt`.
- **Hard-negative benchmark (same checkpoint, 235 in-scope images):**
  **28.1%** of images (66/235) produce ≥1 false positive at conf=0.25,
  81 total false-positive detections. Source: `hardneg.csv` row 6,
  `notes/methods.md` §6.3. A secondary, unaudited 222-image figure (26.1%)
  exists for transparency and must always accompany the 28.1% figure, never
  replace it.

## 3. Invariants — never change without re-running every arm

These are fixed across the entire experiment matrix. Changing any one of them
invalidates every existing row in `results.csv` and `hardneg.csv` and requires
a full re-run, not a patch:

- `imgsz=512`, `batch=16`, `epochs=100`, `patience=20`
- `optimizer=AdamW`, `lr0=0.001667`, `momentum=0.9` (pinned explicitly in
  `train_sweep.py` to bypass Ultralytics' `optimizer=auto`, which would
  silently switch to MuSGD on arms 6 and 8 — see `notes/methods.md` §5.0)
- Class order: **0 = smoke, 1 = fire**
- Fixed real split: seed **1337**, `N_r = 2,000` train / 500 val, drawn from
  D-Fire's official train split via `scripts/prepare_real.py`
- `data/dfire/test` is **held out** — never trained on, never sampled from,
  never used to make any decision before the final evaluation

## 4. Never weaken a gate to make it pass

Three checks exist specifically to catch silent corruption. A failing gate
means the data or the code is wrong — fix that, never loosen the gate:

- `--min-nonempty 0.95` in `scripts/solo_to_yolo.py` — catches the VFX-Graph /
  mislabelled-particle failure mode where Perception silently emits empty
  annotations.
- `VRAM_ABORT_MB = 3950` in `scripts/train_sweep.py` — catches WDDM silent
  paging, which still produces a plausible-looking but invalid run.
- `--validate` in `scripts/bootstrap_ci.py` — the gate that the script's own
  mAP50 computation reproduces the reported 0.6233 to three decimals before
  any interval from it is trusted.

## 5. Append-only files

`results.csv` and `hardneg.csv` are **append-only**. `train_sweep.py` already
skips any `(beta, seed)` pair whose row already exists, so reruns are
idempotent — never delete or edit an existing row to "fix" it; add a new row
instead. **Merge conflicts on these two files are resolved by taking the
union of data rows from both sides, never by overwriting one side with the
other.**

## 6. Ownership — a track does not edit another track's files

| Track | Owner | Owns (exclusive write) |
|---|---|---|
| A — Synthetic generator | Can | `unity/**`, `scripts/solo_to_yolo.py`, `scripts/fetch_assets.py`, `assets/CREDITS.md` |
| B — Training & sweep | Furkan | `scripts/train_sweep.py`, `scripts/make_mix.py`, `scripts/prepare_real.py`, `scripts/fetch_dfire.py`, `results.csv` |
| C — Statistics & benchmark | Dina | `scripts/bootstrap_ci.py`, `scripts/make_table.py`, `scripts/eval_hardneg.py`, `scripts/acquire_nuisance.py`, `scripts/fetch_nuisance.py`, `hardneg*.csv`, `notes/**` |

`vram_monitor.py` (repo root, not in `scripts/`) is a shared utility owned by
no track; any change to it is cross-track and must be raised, not made
silently.

Cross-track needs (e.g. Track B needing a change to a Track A script) are
raised as an issue addressed to the owning track, never edited directly.

## 7. Status-tag convention

Used throughout `notes/methods.md` and the other notes documents:

- **No tag** — measured, verified against a file in this repository.
- **`[PLANNED]`** — the pipeline is designed to do this but it has not been
  executed yet.
- **`[TBD]`** — a value no source file states.

**Never promote a `[PLANNED]` claim to untagged without the actual
measurement in hand.** Replacing a `[PLANNED]` tag is Track C's job
(`docs/track-c-stats.md` §5) and happens only when a results row or log line
backs it.

## 8. Branching

Each track works on its own branch — `track-a-unity`, `track-b-training`,
`track-c-stats` — merged to `master` by pull request. No direct pushes to
`master`.
