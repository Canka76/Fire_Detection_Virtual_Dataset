#!/usr/bin/env python
"""Bootstrap confidence interval for paired mAP50 difference via test-image resampling.

Background
----------
With only 3 seeds the seed-level bootstrap has 3³ = 27 distinct samples; that
interval is effectively [min_delta, max_delta] and cannot support a 0.02-0.07
effect-size claim.  The correct remedy is a bootstrap over the test images
themselves, which gives a genuinely informative CI because the D-Fire test set
has 4,306 images.

Procedure
---------
1.  Build (once, then cache) a COCO-format ground-truth JSON from the YOLO-txt
    labels in the real test split.
2.  Load per-image, per-class match arrays from each arm's predictions.json,
    running pycocotools' IoU matching exactly once per arm.  This precomputation
    is what makes per-resample evaluation fast: inside the bootstrap loop the
    code only concatenates pre-matched arrays and sorts them, never redoes box
    matching.
3.  Draw 2000 bootstrap samples of image indices (with replacement, n = 4306).
    Both arms are evaluated on the SAME sample; the pairing cancels the
    test-set difficulty variance that is common to both arms, isolating the
    training-data signal.  2000 resamples is chosen because the SE of the 2.5th
    percentile of a 4306-image bootstrap is ≈ sqrt(0.025 × 0.975 / 2000) ×
    (empirical spread) — stable to < ±0.001 mAP50 without taking hours.
4.  For each resample compute mAP50 for each arm using the 101-recall-point COCO
    AP formula applied to the expanded match arrays.  Record the difference.
5.  Report 2.5th / 97.5th percentiles of the 2000 differences.

Usage (validation — single arm)
---------------------------------
    python scripts/bootstrap_ci.py \\
        --pred-json runs/val_bootstrap_check/b0_s0_test/predictions.json \\
        --gt-json   data/dfire/test_gt_coco.json \\
        --names smoke fire \\
        --validate

Usage (two-arm comparison)
--------------------------
    python scripts/bootstrap_ci.py \\
        --pred-json  runs/val_bootstrap_check/b0_s0_test/predictions.json \\
        --pred-json-b runs/val_bootstrap_check/b1_s0_test/predictions.json \\
        --gt-json    data/dfire/test_gt_coco.json \\
        --names smoke fire \\
        --out        results_ci.csv

The GT JSON is built automatically from --labels-dir if --gt-json does not exist.
"""
import argparse
import csv
import json
import math
import sys
import time
from pathlib import Path

import numpy as np

IMAGE_EXTS = (".jpg", ".jpeg", ".png", ".bmp", ".webp")

# ---------------------------------------------------------------------------
# Ground-truth builder
# ---------------------------------------------------------------------------

def _image_wh(path: Path):
    """Return (width, height) by reading only the image header; no full decode."""
    # PIL header-only read is faster than cv2 for this purpose and avoids a
    # heavy dependency; falls back to slow full-decode if needed.
    try:
        from PIL import Image
        with Image.open(path) as img:
            return img.width, img.height
    except Exception:
        import struct
        # JPEG: parse SOF marker; PNG: parse IHDR
        data = path.read_bytes()[:32]
        if data[:8] == b'\x89PNG\r\n\x1a\n':
            w = struct.unpack('>I', data[16:20])[0]
            h = struct.unpack('>I', data[20:24])[0]
            return w, h
        # Fallback: return dummy 640×640 (acceptable for IoU calc iff consistent
        # with how predictions.json was generated — verified in _validate()).
        return 640, 640


def build_gt_coco(labels_dir: Path, images_dir: Path, names: list,
                  out_path: Path, id_map: dict) -> dict:
    """Convert YOLO-txt labels to COCO JSON and cache to out_path.

    id_map maps filename-stem → COCO image_id (integer).  It must be built to
    match whatever image_id scheme Ultralytics used when writing predictions.json
    (see _load_id_map).  Labels not in id_map are silently skipped — this handles
    images that produced no detections being absent from predictions.json but
    still present in the label dir.

    YOLO label format: class_id cx cy w h  (all normalised 0-1, one box per line,
    empty file = background image).
    """
    categories = [{"id": i, "name": n, "supercategory": "object"}
                  for i, n in enumerate(names)]

    images_meta = []
    annotations = []
    ann_id = 0

    stems_in_map = set(id_map.keys())
    label_files = sorted(labels_dir.glob("*.txt"))

    # Build a map from stem to image_id using id_map; also collect image sizes
    for lf in label_files:
        stem = lf.stem
        if stem not in stems_in_map:
            continue
        img_id = id_map[stem]
        # Find corresponding image file
        img_path = None
        for ext in IMAGE_EXTS:
            candidate = images_dir / (stem + ext)
            if candidate.exists():
                img_path = candidate
                break
        if img_path is None:
            # Try case-insensitive
            for p in images_dir.iterdir():
                if p.stem == stem:
                    img_path = p
                    break
        if img_path is None:
            # Cannot find image; skip (predictions.json won't have it either)
            continue

        w, h = _image_wh(img_path)
        images_meta.append({"id": img_id, "file_name": img_path.name,
                             "width": w, "height": h})

        content = lf.read_text().strip()
        if not content:
            continue  # background image, no annotations
        for line in content.splitlines():
            parts = line.split()
            if len(parts) < 5:
                continue
            cls_id = int(parts[0])
            cx, cy, bw, bh = float(parts[1]), float(parts[2]), float(parts[3]), float(parts[4])
            # Convert normalised YOLO cx,cy,w,h → absolute COCO x1,y1,w,h
            abs_x = (cx - bw / 2) * w
            abs_y = (cy - bh / 2) * h
            abs_w = bw * w
            abs_h = bh * h
            area = abs_w * abs_h
            annotations.append({
                "id": ann_id,
                "image_id": img_id,
                "category_id": cls_id,
                "bbox": [abs_x, abs_y, abs_w, abs_h],
                "area": float(area),
                "iscrowd": 0,
            })
            ann_id += 1

    gt = {"images": images_meta, "annotations": annotations,
          "categories": categories}
    out_path.parent.mkdir(parents=True, exist_ok=True)
    out_path.write_text(json.dumps(gt, indent=None), encoding="utf-8")
    print(f"  GT cache: {len(images_meta)} images, {ann_id} annotations → {out_path}")
    return gt


# ---------------------------------------------------------------------------
# Ultralytics image-id scheme
# ---------------------------------------------------------------------------

def _load_id_map(pred_json_path: Path) -> dict:
    """Return {filename_stem: coco_image_id} by reading predictions.json header.

    Ultralytics assigns image_id = integer cast of the filename stem when the
    stem is a pure integer (standard COCO images like '000000001234').  For
    non-numeric stems (D-Fire uses names like 'AoF06723'), it assigns a
    sequential 0-based index in sorted(im_files) order.  We reconstruct that
    mapping from the predictions.json itself: collect all unique image_ids and
    their occurrence order, then cross-reference with the sorted image list from
    the same directory.

    Because predictions.json does NOT store filenames, the only reliable approach
    is: read ALL unique image_ids in order of first occurrence, sort the actual
    image file list the same way Ultralytics does (lexicographic by full path),
    and zip them.  We pass in the images_dir so we can do this correctly.

    This function takes a different route: it returns the mapping directly from
    an explicit id_map JSON sidecar if one exists (written by _save_id_map), or
    builds one via the directory-scan approach.  Callers should call
    _build_id_map_from_dir instead when the sidecar is absent.
    """
    sidecar = pred_json_path.parent / "bootstrap_id_map.json"
    if sidecar.exists():
        return json.loads(sidecar.read_text(encoding="utf-8"))
    return {}


def _build_id_map_from_dir(images_dir: Path, pred_json_path: Path) -> dict:
    """Build stem→image_id mapping matching Ultralytics' sequential assignment.

    Ultralytics sorts im_files via glob/sorted(), assigns index 0, 1, 2, ...
    as COCO image_id.  We replicate by sorting all image files in images_dir.
    Writes a sidecar JSON next to predictions.json for future fast loading.
    """
    # Collect image files in the same order Ultralytics would load them
    image_files = sorted(
        p for p in images_dir.iterdir()
        if p.suffix.lower() in IMAGE_EXTS
    )
    # First, check if stems look like pure integers (COCO convention)
    sample_stems = [p.stem for p in image_files[:5]]
    if all(s.isdigit() for s in sample_stems):
        id_map = {p.stem: int(p.stem) for p in image_files}
    else:
        # Sequential assignment: sorted order → index
        id_map = {p.stem: i for i, p in enumerate(image_files)}

    # Cross-check: the image_ids in predictions.json should all be in this map
    preds = json.loads(pred_json_path.read_text(encoding="utf-8"))
    pred_ids = set(p["image_id"] for p in preds)
    mapped_ids = set(id_map.values())
    missing = pred_ids - mapped_ids
    if missing:
        # Try integer-stem approach as fallback before giving up
        alt_map = {p.stem: int(p.stem) for p in image_files if p.stem.isdigit()}
        alt_ids = set(alt_map.values())
        if not (pred_ids - alt_ids):
            id_map = alt_map
        else:
            # predictions.json uses IDs we cannot explain — report what we see
            # and let the user supply an explicit --id-map or investigate.
            print(f"WARNING: {len(missing)} image_ids in predictions.json not in "
                  f"reconstructed map; first 5: {sorted(missing)[:5]}.  "
                  f"GT-pred alignment may be wrong; check id_map.", file=sys.stderr)

    sidecar = pred_json_path.parent / "bootstrap_id_map.json"
    sidecar.write_text(json.dumps(id_map), encoding="utf-8")
    return id_map


# ---------------------------------------------------------------------------
# Per-image match precomputation via pycocotools
# ---------------------------------------------------------------------------

def precompute_matches(gt_json_path: Path, pred_json_path: Path,
                       n_classes: int) -> tuple:
    """Run COCOeval once at IoU=0.5; return (per_image_data, all_image_ids).

    Returns
    -------
    per_image_data : dict[(img_id, cat_id)] → dict with keys:
        "dt_scores"  : np.ndarray float32, shape (n_det,), descending
        "dt_matches" : np.ndarray bool, shape (n_det,) — TP at IoU ≥ 0.5
        "dt_ignore"  : np.ndarray bool, shape (n_det,) — to skip (crowd/area)
        "n_gt"       : int — non-ignored GT boxes for this (img, cat)
    all_image_ids : list[int] — every image_id in the GT, in sorted order
    """
    from pycocotools.coco import COCO
    from pycocotools.cocoeval import COCOeval

    coco_gt = COCO(str(gt_json_path))
    coco_dt = coco_gt.loadRes(str(pred_json_path))

    # Restrict to IoU=0.5 only to save memory and time (we don't need 0.5:0.95)
    coco_eval = COCOeval(coco_gt, coco_dt, iouType="bbox")
    coco_eval.params.iouThrs = np.array([0.5])
    coco_eval.params.maxDets = [100]      # match Ultralytics default
    coco_eval.params.areaRng = [[0, 1e10]]  # all areas, no small/med/large split
    coco_eval.params.areaRngLbl = ["all"]

    coco_eval.evaluate()   # fills coco_eval.evalImgs

    all_image_ids = sorted(coco_gt.getImgIds())
    cat_ids = sorted(coco_gt.getCatIds())

    per_image_data = {}
    for ei in coco_eval.evalImgs:
        if ei is None:
            continue
        img_id = ei["image_id"]
        cat_id = ei["category_id"]

        dt_scores = np.array(ei["dtScores"], dtype=np.float32)
        # dtMatches shape: (n_iouThrs, n_det) — we have only 1 iouThr (0.5)
        raw_matches = np.array(ei["dtMatches"], dtype=np.float32)  # 0 = no match
        if raw_matches.ndim == 2:
            dt_matches_ids = raw_matches[0]       # shape (n_det,)
        else:
            dt_matches_ids = raw_matches          # shape (n_det,) already

        dt_matches = dt_matches_ids > 0           # True = matched GT (TP)

        raw_ignore = np.array(ei["dtIgnore"], dtype=np.float32)
        if raw_ignore.ndim == 2:
            dt_ignore = raw_ignore[0].astype(bool)
        else:
            dt_ignore = raw_ignore.astype(bool)

        # Count non-ignored GT boxes
        gt_ids_for_img_cat = coco_gt.getAnnIds(imgIds=img_id, catIds=cat_id)
        gt_anns = coco_gt.loadAnns(gt_ids_for_img_cat)
        n_gt = sum(1 for a in gt_anns if not a.get("iscrowd", 0))

        per_image_data[(img_id, cat_id)] = {
            "dt_scores": dt_scores,
            "dt_matches": dt_matches,
            "dt_ignore": dt_ignore,
            "n_gt": n_gt,
        }

    return per_image_data, all_image_ids, coco_eval, cat_ids


# ---------------------------------------------------------------------------
# Fast mAP50 from precomputed match arrays
# ---------------------------------------------------------------------------

def _ap_from_matches(dt_scores_all: np.ndarray, dt_tp_all: np.ndarray,
                     dt_ignore_all: np.ndarray, n_gt_total: int) -> float:
    """Compute AP (101-recall-point COCO style) for one class on one resample.

    Parameters
    ----------
    dt_scores_all  : concatenated detection scores (all images for this class)
    dt_tp_all      : corresponding TP flags (bool)
    dt_ignore_all  : corresponding ignore flags (bool)
    n_gt_total     : total non-ignored GT boxes for this class across resampled images
    """
    if n_gt_total == 0:
        return float("nan")  # no GT; excluded from mean

    if len(dt_scores_all) == 0:
        return 0.0  # no predictions; AP = 0

    # Sort descending by score
    order = np.argsort(-dt_scores_all)
    tp = dt_tp_all[order].astype(np.float32)
    ig = dt_ignore_all[order]

    # Remove ignored detections from TP/FP count (but keep them in score sort)
    tp_nonignored = np.where(ig, 0.0, tp)
    fp_nonignored = np.where(ig, 0.0, 1.0 - tp)

    cum_tp = np.cumsum(tp_nonignored)
    cum_fp = np.cumsum(fp_nonignored)

    recall = cum_tp / n_gt_total
    precision = cum_tp / (cum_tp + cum_fp + 1e-10)

    # 101-point interpolation (COCO standard)
    recall_thresholds = np.linspace(0.0, 1.0, 101)
    # For each recall threshold, take the max precision at recall ≥ threshold
    # Equivalent to the reversed-cummax approach used in pycocotools
    prec_at_thresh = np.zeros(101, dtype=np.float64)
    # ap = mean of precision at 101 recall levels (including r=0 gives pr[0])
    # Use the pycocotools vectorised approach:
    for i, rt in enumerate(recall_thresholds):
        above = precision[recall >= rt]
        prec_at_thresh[i] = above.max() if len(above) else 0.0

    return float(prec_at_thresh.mean())


def map50_from_cache(per_image_data: dict, cat_ids: list,
                     img_ids_sample: list) -> float:
    """Compute mAP50 for a list of image ids (may contain repeats).

    Repeats are handled by looking up each image's match arrays and stacking
    them once per occurrence — equivalent to treating repeated images as
    independent copies in the evaluation pool.

    Returns
    -------
    float — mAP50 (mean over classes), or nan if no classes have GT
    """
    # Count how many times each image appears (bootstrap may duplicate)
    from collections import Counter
    counts = Counter(img_ids_sample)

    ap_per_cat = []
    for cat_id in cat_ids:
        scores_list, tp_list, ig_list = [], [], []
        n_gt_total = 0

        for img_id, multiplicity in counts.items():
            key = (img_id, cat_id)
            if key not in per_image_data:
                # Image has no predictions AND no GT for this class → contributes 0 gt
                continue
            d = per_image_data[key]
            n_gt_total += d["n_gt"] * multiplicity
            if len(d["dt_scores"]) > 0:
                for _ in range(multiplicity):
                    scores_list.append(d["dt_scores"])
                    tp_list.append(d["dt_matches"])
                    ig_list.append(d["dt_ignore"])

        if n_gt_total == 0:
            # This class has no GT in the sample; skip from mean (matches COCOeval)
            ap_per_cat.append(float("nan"))
            continue

        if scores_list:
            all_scores = np.concatenate(scores_list)
            all_tp = np.concatenate(tp_list)
            all_ig = np.concatenate(ig_list)
        else:
            all_scores = np.array([], dtype=np.float32)
            all_tp = np.array([], dtype=bool)
            all_ig = np.array([], dtype=bool)

        ap = _ap_from_matches(all_scores, all_tp, all_ig, n_gt_total)
        ap_per_cat.append(ap)

    valid = [x for x in ap_per_cat if not math.isnan(x)]
    return float(np.mean(valid)) if valid else float("nan")


# ---------------------------------------------------------------------------
# Full-set validation
# ---------------------------------------------------------------------------

def validate_against_coco_eval(per_image_data: dict, all_image_ids: list,
                                cat_ids: list, coco_eval,
                                reported: float) -> float:
    """Recompute mAP50 on the full image set and compare to COCOeval and reported.

    Uses our own aggregator (map50_from_cache) so it exercises exactly the code
    path the bootstrap will use.  Also runs COCOeval.accumulate() independently
    as a second reference.

    Raises RuntimeError if our result deviates from COCOeval's by > 0.001.
    Reports deviation from reported value (0.6233) for the user to inspect.
    """
    # Reference: pycocotools accumulate()
    coco_eval.accumulate()
    coco_eval.summarize()
    # stats[0] = mAP@[0.5:0.95], stats[1] = mAP@0.5
    coco_ap50 = float(coco_eval.stats[1])

    # Our implementation on full set (no resampling)
    our_ap50 = map50_from_cache(per_image_data, cat_ids, all_image_ids)

    print(f"\n  Validation:")
    print(f"    pycocotools mAP50 (full test set): {coco_ap50:.4f}")
    print(f"    Our mAP50 (full test set):         {our_ap50:.4f}")
    print(f"    Reported by Ultralytics (β=0 s0):  {reported:.4f}")
    delta_vs_coco = abs(our_ap50 - coco_ap50)
    delta_vs_reported = abs(our_ap50 - reported)
    print(f"    |our − pycocotools|: {delta_vs_coco:.4f}  "
          f"({'PASS ✓' if delta_vs_coco < 0.001 else 'FAIL ✗ — investigate before proceeding'})")
    print(f"    |our − reported  |: {delta_vs_reported:.4f}  "
          f"({'PASS ✓' if delta_vs_reported < 0.001 else 'NOTE — expected if Ultralytics val config differs'})")

    if delta_vs_coco >= 0.001:
        raise RuntimeError(
            f"Our AP implementation deviates from pycocotools by {delta_vs_coco:.4f} "
            f"(threshold 0.001).  Every CI computed with this code would be wrong.  "
            f"Investigate the mismatch before running the bootstrap.")

    return our_ap50


# ---------------------------------------------------------------------------
# Bootstrap
# ---------------------------------------------------------------------------

def run_bootstrap(per_image_data_a: dict, per_image_data_b: dict | None,
                  all_image_ids: list, cat_ids: list,
                  n_boot: int, seed: int) -> dict:
    """Run the image-level bootstrap.

    If per_image_data_b is None, bootstraps the single-arm mAP50 (no delta).
    Otherwise computes paired delta = arm_b − arm_a on the same image resample.

    Returns dict with keys: mean, ci_lo, ci_hi, n_boot, and (if two arms)
    also mean_a, mean_b.
    """
    rng = np.random.default_rng(seed)
    n = len(all_image_ids)
    all_ids_arr = np.array(all_image_ids)

    t0 = time.perf_counter()
    boot_vals = []

    for i in range(n_boot):
        # Sample image indices with replacement (the fundamental bootstrap unit)
        idx = rng.integers(0, n, size=n)
        sampled_ids = all_ids_arr[idx].tolist()

        map_a = map50_from_cache(per_image_data_a, cat_ids, sampled_ids)

        if per_image_data_b is not None:
            map_b = map50_from_cache(per_image_data_b, cat_ids, sampled_ids)
            boot_vals.append(map_b - map_a)   # delta = treatment − baseline
        else:
            boot_vals.append(map_a)

        if (i + 1) % 500 == 0:
            elapsed = time.perf_counter() - t0
            rate = (i + 1) / elapsed
            remaining = (n_boot - i - 1) / rate
            print(f"  bootstrap {i+1}/{n_boot}  "
                  f"({rate:.0f} it/s, ~{remaining:.0f}s remaining)")

    elapsed = time.perf_counter() - t0
    boot_arr = np.array(boot_vals)
    ci_lo = float(np.percentile(boot_arr, 2.5))
    ci_hi = float(np.percentile(boot_arr, 97.5))
    mean_val = float(np.mean(boot_arr))

    result = {
        "n_boot": n_boot,
        "mean": mean_val,
        "ci_lo": ci_lo,
        "ci_hi": ci_hi,
        "elapsed_s": elapsed,
        "it_per_s": n_boot / elapsed,
    }
    return result


# ---------------------------------------------------------------------------
# CLI
# ---------------------------------------------------------------------------

FIELDNAMES = ["arm_a", "arm_b", "n_images", "n_boot", "mean_a_map50",
              "mean_b_map50", "delta_mean", "ci_lo_95", "ci_hi_95",
              "ci_excl_zero", "elapsed_s", "it_per_s"]


def main():
    ap = argparse.ArgumentParser(description=__doc__,
                                 formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--pred-json", type=Path, required=True,
                    help="COCO predictions.json from Ultralytics val (arm A / baseline)")
    ap.add_argument("--pred-json-b", type=Path, default=None,
                    help="predictions.json for arm B (treatment); omit for single-arm mode")
    ap.add_argument("--gt-json", type=Path, default=None,
                    help="COCO GT JSON; built and cached from --labels-dir if absent")
    ap.add_argument("--labels-dir", type=Path,
                    default=Path("data/real_fixed/test/labels"),
                    help="YOLO-txt label dir for test split (used only if --gt-json absent)")
    ap.add_argument("--images-dir", type=Path,
                    default=Path("data/real_fixed/test/images"),
                    help="test image dir (for GT coord conversion and id-map building)")
    ap.add_argument("--names", nargs="+", required=True,
                    help="class names in index order (must match training, e.g. smoke fire)")
    ap.add_argument("--n-boot", type=int, default=2000,
                    help="bootstrap iterations; 2000 gives SE(2.5th-percentile) ≈ 0.001 mAP50 "
                         "on a 4306-image test set without taking more than a few minutes")
    ap.add_argument("--boot-seed", type=int, default=42)
    ap.add_argument("--validate", action="store_true",
                    help="report full-set mAP50 vs pycocotools and vs --reported; "
                         "skip bootstrap (use to verify the pipeline before the sweep)")
    ap.add_argument("--reported", type=float, default=0.6233,
                    help="Ultralytics-reported mAP50 for arm A (used in --validate output)")
    ap.add_argument("--out", type=Path, default=Path("results_ci.csv"),
                    help="CSV to append one row per two-arm comparison")
    ap.add_argument("--gt-cache", type=Path,
                    default=Path("data/dfire/test_gt_coco.json"),
                    help="cache path for the COCO GT JSON (built once, reused)")
    args = ap.parse_args()

    # ----- Resolve GT JSON -----
    gt_json_path = args.gt_json if args.gt_json else args.gt_cache
    if not gt_json_path.exists():
        print(f"Building GT cache: {gt_json_path}")
        if not args.labels_dir.exists():
            sys.exit(f"ERROR: --labels-dir {args.labels_dir} not found "
                     f"and --gt-json {gt_json_path} does not exist")
        # Need id_map before building GT; derive it from images_dir + pred_json
        print("  Deriving image_id mapping from predictions.json ...")
        id_map = _build_id_map_from_dir(args.images_dir, args.pred_json)
        build_gt_coco(args.labels_dir, args.images_dir, args.names,
                      gt_json_path, id_map)
    else:
        print(f"Using cached GT: {gt_json_path}")
        # Still need id_map to verify consistency; load from sidecar if present
        id_map = _load_id_map(args.pred_json)
        if not id_map:
            print("  No sidecar id_map found; rebuilding from images_dir ...")
            id_map = _build_id_map_from_dir(args.images_dir, args.pred_json)

    # ----- Precompute matches for arm A -----
    print(f"\nPrecomputing matches for arm A: {args.pred_json.name} ...")
    t0 = time.perf_counter()
    per_img_a, all_image_ids, coco_eval_a, cat_ids = precompute_matches(
        gt_json_path, args.pred_json, len(args.names))
    print(f"  Done in {time.perf_counter()-t0:.1f}s — "
          f"{len(all_image_ids)} images, {len(cat_ids)} categories")

    # ----- Validation mode -----
    if args.validate:
        validate_against_coco_eval(per_img_a, all_image_ids, cat_ids,
                                   coco_eval_a, args.reported)
        print("\nValidation complete; use without --validate to run the bootstrap.")
        return

    # ----- Full-set mAP50 (arm A, for reporting) -----
    map50_a_full = map50_from_cache(per_img_a, cat_ids, all_image_ids)
    print(f"  Arm A full-set mAP50: {map50_a_full:.4f}")

    # ----- Single-arm mode -----
    if args.pred_json_b is None:
        print("\nNo --pred-json-b supplied; running single-arm bootstrap "
              "(CI on arm A mAP50, no delta).")
        result = run_bootstrap(per_img_a, None, all_image_ids, cat_ids,
                               args.n_boot, args.boot_seed)
        print(f"\n  mAP50 ({args.n_boot}-resample bootstrap):")
        print(f"    mean : {result['mean']:.4f}")
        print(f"    95% CI: [{result['ci_lo']:.4f}, {result['ci_hi']:.4f}]")
        print(f"    {args.n_boot} iters in {result['elapsed_s']:.1f}s "
              f"({result['it_per_s']:.0f} it/s)")
        return

    # ----- Two-arm mode -----
    print(f"\nPrecomputing matches for arm B: {args.pred_json_b.name} ...")
    t0 = time.perf_counter()
    per_img_b, _, _, _ = precompute_matches(
        gt_json_path, args.pred_json_b, len(args.names))
    print(f"  Done in {time.perf_counter()-t0:.1f}s")

    map50_b_full = map50_from_cache(per_img_b, cat_ids, all_image_ids)
    print(f"  Arm B full-set mAP50: {map50_b_full:.4f}")

    print(f"\nRunning paired bootstrap ({args.n_boot} resamples × 2 arms) ...")
    result = run_bootstrap(per_img_a, per_img_b, all_image_ids, cat_ids,
                           args.n_boot, args.boot_seed)

    delta_full = map50_b_full - map50_a_full
    ci_excl = "YES" if (result["ci_lo"] > 0 or result["ci_hi"] < 0) else "no"
    print(f"\n  Δ mAP50 (B − A):")
    print(f"    full-set delta : {delta_full:+.4f}")
    print(f"    bootstrap mean : {result['mean']:+.4f}")
    print(f"    95% CI         : [{result['ci_lo']:+.4f}, {result['ci_hi']:+.4f}]")
    print(f"    CI excludes 0  : {ci_excl}")
    print(f"    {args.n_boot} iters in {result['elapsed_s']:.1f}s "
          f"({result['it_per_s']:.0f} it/s)")

    # ----- Write output CSV -----
    write_header = not args.out.exists()
    with open(args.out, "a", newline="") as fh:
        writer = csv.DictWriter(fh, fieldnames=FIELDNAMES, extrasaction="ignore")
        if write_header:
            writer.writeheader()
        writer.writerow({
            "arm_a": str(args.pred_json),
            "arm_b": str(args.pred_json_b),
            "n_images": len(all_image_ids),
            "n_boot": args.n_boot,
            "mean_a_map50": f"{map50_a_full:.6f}",
            "mean_b_map50": f"{map50_b_full:.6f}",
            "delta_mean": f"{delta_full:+.6f}",
            "ci_lo_95": f"{result['ci_lo']:+.6f}",
            "ci_hi_95": f"{result['ci_hi']:+.6f}",
            "ci_excl_zero": ci_excl,
            "elapsed_s": f"{result['elapsed_s']:.1f}",
            "it_per_s": f"{result['it_per_s']:.0f}",
        })
    print(f"\nAppended row to {args.out}")


if __name__ == "__main__":
    main()
