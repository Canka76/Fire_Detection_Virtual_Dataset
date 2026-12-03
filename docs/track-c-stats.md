# Track C — Statistics & benchmark brief (Dina)

Paste this file into a fresh coding agent with no other context. It is
self-contained for Track C's scope.

---

## Project summary

This is a university research project measuring whether adding Unity-rendered
synthetic fire/smoke images to a fixed real training set (D-Fire, 2,000
images) improves YOLO detection accuracy on a real, held-out test set, and
whether false alarms on industrial nuisance scenes decrease with synthetic
hard-negative training. Current state: β=0 baseline measured
(mAP50=0.6233, mAP50-95=0.3213, epoch 82/100). Hard-negative benchmark:
28.1% (66/235 in-scope images produce ≥1 false positive at conf=0.25),
81 total detections. Track C validates the statistical pipeline, closes a
benchmark coverage gap, and keeps `notes/methods.md` current as measurements
arrive.

## Track C goal

1. Validate `bootstrap_ci.py` against the existing checkpoint.
2. Close the `headlights` coverage gap (n=3 → n≥30).
3. Keep `notes/methods.md` current as Track A and B deliver measurements.

---

## Exclusive files (Track C writes; other tracks do not touch these)

- `scripts/bootstrap_ci.py`
- `scripts/make_table.py`
- `scripts/eval_hardneg.py`
- `scripts/acquire_nuisance.py`
- `scripts/fetch_nuisance.py`
- `hardneg*.csv`
- `notes/**`

---

## Task 1 — Generate predictions.json from the baseline checkpoint

The checkpoint to use is `checkpoints/b0_s0_best.pt` (the tracked canonical
copy of the β=0 seed=0 baseline — do NOT use the path inside `runs/`).

Run Ultralytics val with JSON output on the D-Fire test split:

```python
from ultralytics import YOLO
model = YOLO("checkpoints/b0_s0_best.pt")
metrics = model.val(
    data="<path to D-Fire data.yaml pointing test at data/dfire/test>",
    split="test",
    imgsz=512,
    batch=16,
    save_json=True,
)
# predictions.json is written alongside the val run directory
```

Locate the resulting `predictions.json` in the `runs/val/` output. Record
the path; it is the input to Task 2.

---

## Task 2 — Validate bootstrap_ci.py (gate: must reproduce 0.6233)

```
python scripts/bootstrap_ci.py \
  --validate \
  --pred-json <predictions.json> \
  --labels-dir data/dfire/test/labels \
  --images-dir data/dfire/test/images \
  --names smoke fire \
  --reported 0.6233
```

**Gate:** The script must report agreement with 0.6233 to three decimals.
If it does not, the script's metric computation differs from Ultralytics'
and every interval it would produce is wrong. **Diagnose the mismatch and
fix it; do not proceed until the gate passes.**

After the gate passes, also note wall time for 2,000 resamples. It must be
in the range of minutes, not hours — if it is not, the implementation has
a performance problem worth fixing before the full sweep is in.

---

## Task 3 — Produce bootstrap CIs once β=0 arm has 3 seeds

After Track B completes β=0 at seeds 0, 1, 2 and commits their
`results.csv` rows, run the full table:

```
python scripts/make_table.py \
  --results results.csv \
  --out-md results.md \
  --out-fig beta_vs_map.png
```

**Gate:** `results.md` must show a **numeric** `mAP50 mean ± std` for β=0
(not `n/a`) now that three seeds exist. A std of 0.0000 means the seed is
not propagating to Ultralytics' internal RNG — flag this to Track B.

To add image-level CI from `bootstrap_ci.py` output once pairs of arms
have been run:

```
python scripts/make_table.py \
  --results results.csv \
  --out-md results.md \
  --out-fig beta_vs_map.png \
  --ci-csv results_ci.csv
```

---

## Task 4 — Close the headlights coverage gap

`headlights` currently has n=3 in the 235-image in-scope benchmark, which
is too few for a per-category false-positive rate.

Extend it to n≥30 using the existing rubric. The rubric is in
`notes/nuisance-set.md` — apply it exactly as written, frozen, before
inspecting any detection results. Do not modify the rubric.

```
python scripts/acquire_nuisance.py \
  --category headlights \
  --wm-cats <Wikimedia categories — check notes/nuisance-set.md for the original category strings> \
  --target 30
```

Apply the in-scope rubric from `notes/nuisance-set.md` to every candidate
image before admission. Record the admission decision for each image in
`data/nuisance_real/scope_inspection.csv` (follow the existing format).
Admitted images go to `data/nuisance_real/images/` (in-scope) or
`data/nuisance_real/images_out_of_scope/` (out-of-scope); update
`data/nuisance_real/manifest.csv` with one row per admitted image.

Re-run eval on the extended set:

```
python scripts/eval_hardneg.py \
  --weights checkpoints/b0_s0_best.pt \
  --neg-dir data/nuisance_real/images \
  --conf 0.25 \
  --imgsz 512 \
  --det-out hardneg_detections_extended.csv
```

**Append** the new aggregate row to `hardneg.csv` (append-only — do not
modify or remove any existing row).

---

## Task 5 — Keep notes/methods.md current

As Track A and Track B produce measurements:

- Replace every `[PLANNED]` tag with the measured value and its source
  (log line, CSV row, or timestamp).
- Correct URP references in `notes/methods.md` §3 and §8:
  the document currently describes a URP project and a Perception version
  that in fact requires HDRP. After Track A completes the HDRP migration,
  these are factual errors. Replace them with the HDRP design that is
  actually in use.

**Status-tag rule:** never promote `[PLANNED]` to untagged without the
measurement in hand. If the measurement is on a machine you cannot access
directly (e.g. a training checkpoint on Furkan's GPU), wait for the
`results.csv` row to be committed before updating the document.

---

## Acceptance gates per task

| Task | Gate |
|---|---|
| Task 2 | `bootstrap_ci.py --validate` prints agreement with 0.6233 to 3 decimals |
| Task 3 | `results.md` shows numeric std for β=0 (not `n/a`) after 3 seeds |
| Task 4 | `headlights` count in extended `hardneg.csv` row ≥ 30; new row appended, no existing rows modified |
| Task 5 | `grep -ri "URP" notes/` returns only entries that describe the removed-URP finding; no surviving instruction to build a URP scene |

---

## Invariants you must not break

- `imgsz=512`, `batch=16`, `epochs=100`, `patience=20`
- `optimizer=AdamW`, `lr0=0.001667`, `momentum=0.9`
- Class order: **0 = smoke, 1 = fire**
- `hardneg.csv` is **append-only** — never modify or delete an existing row
- The in-scope rubric in `notes/nuisance-set.md` is **frozen** — do not
  modify it, even if admitting more images would be convenient
- `--validate` gate in `bootstrap_ci.py` stays as-is — it catches metric
  computation drift; a failing gate means the code is wrong

---

## Interface you consume (B → C)

`results.csv` — append-only, one row per `(beta, seed)` with `map50`,
`fire_ap50`, `smoke_ap50`, `weights_path`. See `docs/team-split.md`
Interface 2 and 3. For cross-machine checkpoints, `weights_path` points to
the local path on Track B's machine; use `checkpoints/b0_s0_best.pt` for
the baseline (the one file that is tracked in git).

---

## Branch

Work on `track-c-stats`. Merge to `master` by pull request.
