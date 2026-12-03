#!/usr/bin/env python
"""Evaluate a checkpoint over unlabelled negatives; every detection = false positive.

Runs model.predict() over --neg-dir.  There are no labels and no annotations;
every box the model emits is by construction a false positive.  Reports total
detections, detections per image, and per-class counts.  Appends one row per
run to --out for aggregation across β arms.

Also writes a per-detection CSV (--det-out / hardneg_detections_<tag>.csv) with
one row per bounding box plus one row per image that produced zero detections,
so both the numerator and denominator of the false-positive rate are recoverable
from the file alone.

    python scripts/eval_hardneg.py --weights runs/train/b1.0_s0/weights/best.pt \\
        --neg-dir data/negatives --names smoke fire --tag b1s0
"""
import argparse
import csv
import datetime
import re
import sys
from pathlib import Path

IMAGE_EXTS = (".jpg", ".jpeg", ".png", ".bmp")


def category_from_filename(name: str) -> str:
    """Extract nuisance category from filename prefix (e.g. 'welding_033_...' -> 'welding')."""
    m = re.match(r'^([a-z_]+?)_\d{3}_', name)
    return m.group(1) if m else "unknown"


def main():
    ap = argparse.ArgumentParser(description=__doc__,
                                 formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--weights", type=Path, required=True)
    ap.add_argument("--neg-dir", type=Path, required=True,
                    help="folder of unlabelled negative images; no annotations expected")
    ap.add_argument("--names", nargs="+", required=True,
                    help="class names in index order (must match training)")
    ap.add_argument("--imgsz", type=int, default=512)
    ap.add_argument("--conf", type=float, default=0.25)
    ap.add_argument("--out", type=Path, default=Path("hardneg.csv"),
                    help="aggregate CSV; one row appended per run (never overwritten)")
    ap.add_argument("--tag", default="",
                    help="short label embedded in the per-detection filename, "
                         "e.g. 'b0s0_147' or 'b0s0_222'.  Defaults to a timestamp.")
    ap.add_argument("--det-out", type=Path, default=None,
                    help="explicit path for per-detection CSV; overrides --tag naming")
    args = ap.parse_args()

    images = sorted(p for p in args.neg_dir.iterdir()
                    if p.suffix.lower() in IMAGE_EXTS)
    if not images:
        sys.exit(f"ERROR: no images found in {args.neg_dir}")

    # Resolve per-detection output path
    ts = datetime.datetime.now().isoformat(timespec="seconds").replace(":", "")
    tag = args.tag if args.tag else ts
    if args.det_out:
        det_path = args.det_out
    else:
        det_path = args.out.parent / f"hardneg_detections_{tag}.csv"

    from ultralytics import YOLO
    model = YOLO(str(args.weights))

    per_class = {i: 0 for i in range(len(args.names))}
    total_dets = 0
    images_with_dets = 0
    detection_rows = []   # one row per box; images with zero dets also recorded

    for result in model.predict(
        source=[str(p) for p in images],
        imgsz=args.imgsz,
        conf=args.conf,
        stream=True,
        verbose=False,
    ):
        fname = Path(result.path).name
        cat = category_from_filename(fname)
        n = len(result.boxes)
        total_dets += n
        if n:
            images_with_dets += 1
        if n == 0:
            # Record one row so the denominator is reconstructable
            detection_rows.append({
                "image_filename": fname,
                "category": cat,
                "class_name": "",
                "confidence": "",
                "x1": "", "y1": "", "x2": "", "y2": "",
                "n_detections_in_image": 0,
                "tag": tag,
                "weights": str(args.weights),
            })
        for box in result.boxes:
            cls_idx = int(box.cls)
            conf_val = float(box.conf)
            per_class[cls_idx] = per_class.get(cls_idx, 0) + 1
            x1, y1, x2, y2 = box.xyxy[0].tolist()
            detection_rows.append({
                "image_filename": fname,
                "category": cat,
                "class_name": args.names[cls_idx] if cls_idx < len(args.names) else str(cls_idx),
                "confidence": f"{conf_val:.4f}",
                "x1": f"{x1:.1f}", "y1": f"{y1:.1f}",
                "x2": f"{x2:.1f}", "y2": f"{y2:.1f}",
                "n_detections_in_image": n,
                "tag": tag,
                "weights": str(args.weights),
            })

    n_imgs = len(images)
    dpi = total_dets / n_imgs if n_imgs else 0.0
    print(f"images: {n_imgs}  detections: {total_dets}  "
          f"det/img: {dpi:.3f}  images_with_det: {images_with_dets}")
    for i, name in enumerate(args.names):
        print(f"  class {i} ({name}): {per_class.get(i, 0)} detections")

    # --- Aggregate row (existing format; never altered) ---
    write_header = not args.out.exists()
    with open(args.out, "a", newline="") as fh:
        base_fields = ["weights", "neg_dir", "n_images", "n_detections",
                       "det_per_image", "images_with_det", "conf", "imgsz", "timestamp"]
        class_fields = [f"cls_{n}" for n in args.names]
        writer = csv.DictWriter(fh, fieldnames=base_fields + class_fields,
                                extrasaction="ignore")
        if write_header:
            writer.writeheader()
        row = {
            "weights": str(args.weights), "neg_dir": str(args.neg_dir),
            "n_images": n_imgs, "n_detections": total_dets,
            "det_per_image": f"{dpi:.4f}", "images_with_det": images_with_dets,
            "conf": args.conf, "imgsz": args.imgsz,
            "timestamp": datetime.datetime.now().isoformat(timespec="seconds"),
        }
        for i, name in enumerate(args.names):
            row[f"cls_{name}"] = per_class.get(i, 0)
        writer.writerow(row)
    print(f"appended aggregate row to {args.out}")

    # --- Per-detection CSV ---
    det_fields = ["image_filename", "category", "class_name", "confidence",
                  "x1", "y1", "x2", "y2", "n_detections_in_image", "tag", "weights"]
    with open(det_path, "w", newline="", encoding="utf-8") as fh:
        writer = csv.DictWriter(fh, fieldnames=det_fields)
        writer.writeheader()
        writer.writerows(detection_rows)
    print(f"wrote {len(detection_rows)} rows ({n_imgs} images, "
          f"{total_dets} detections + {n_imgs - images_with_dets} zero-det rows) "
          f"to {det_path}")


if __name__ == "__main__":
    main()
