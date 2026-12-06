#!/usr/bin/env python
"""Convert Unity Perception SOLO output to YOLO detection .txt labels.

Walks sequence.*/step*.frame_data.json, reads BoundingBox2DAnnotation entries,
converts pixel coords to normalised xywh, optionally dilates boxes (arm 9),
drops degenerate boxes, writes an empty .txt for nuisance frames (no entries),
and asserts that at least --min-nonempty of frames produced a non-empty label.

    python scripts/solo_to_yolo.py --solo-dir data/synth/solo_raw --out-dir data/synth/pool
    python scripts/solo_to_yolo.py --solo-dir data/synth/solo_raw --out-dir data/synth/pool_dilated --dilate 0.10
"""
import argparse
import json
import shutil
import sys
from pathlib import Path

IMAGE_EXTS = (".png", ".jpg", ".jpeg", ".bmp")


def parse_class_map(s):
    """'smoke=0,fire=1' -> {'smoke': 0, 'fire': 1}"""
    result = {}
    for item in s.split(","):
        name, idx = item.strip().split("=")
        result[name.strip()] = int(idx.strip())
    return result


def convert_box(ox, oy, w, h, img_w, img_h, dilate):
    """Pixel origin+dimension -> normalised cxcywh with optional dilation and clamp."""
    cx = (ox + w / 2.0) / img_w
    cy = (oy + h / 2.0) / img_h
    nw = w / img_w
    nh = h / img_h
    if dilate:
        nw *= (1.0 + dilate)
        nh *= (1.0 + dilate)
    # clamp edges then recompute centre so the box stays inside [0,1]
    x0 = max(0.0, cx - nw / 2.0)
    y0 = max(0.0, cy - nh / 2.0)
    x1 = min(1.0, cx + nw / 2.0)
    y1 = min(1.0, cy + nh / 2.0)
    cx = (x0 + x1) / 2.0
    cy = (y0 + y1) / 2.0
    nw = x1 - x0
    nh = y1 - y0
    return cx, cy, nw, nh


def main():
    ap = argparse.ArgumentParser(description=__doc__,
                                 formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--solo-dir", type=Path, required=True,
                    help="SOLO dataset root (contains sequence.*/ subdirs)")
    ap.add_argument("--out-dir", type=Path, required=True,
                    help="output root; images/ and labels/ written here")
    ap.add_argument("--dilate", type=float, default=0.0,
                    help="box expansion factor, e.g. 0.10 adds 10%% to w and h (arm 9)")
    ap.add_argument("--min-size", type=float, default=0.002,
                    help="drop boxes whose clamped w or h < this (normalised)")
    ap.add_argument("--class-map", type=str, default="smoke=0,fire=1",
                    help="comma-separated labelName=classIndex pairs. Default matches "
                         "verified D-Fire convention: class 0=smoke (11,865 boxes), "
                         "class 1=fire (14,692 boxes) — confirmed from "
                         "data/dfire/dfire_yolo/data.yaml and box-count cross-check. "
                         "Wrong order silently trains on swapped classes.")
    ap.add_argument("--min-nonempty", type=float, default=0.95,
                    help="fraction of frames that must carry >=1 box (§5.1 guard)")
    args = ap.parse_args()

    class_map = parse_class_map(args.class_map)

    (args.out_dir / "images").mkdir(parents=True, exist_ok=True)
    (args.out_dir / "labels").mkdir(parents=True, exist_ok=True)

    total, nonempty, dropped_boxes = 0, 0, 0

    for seq_dir in sorted(args.solo_dir.glob("sequence.*")):
        for frame_json in sorted(seq_dir.glob("step*.frame_data.json")):
            frame = json.loads(frame_json.read_text())

            # Locate the image file (may be next to the json)
            img_path = None
            for ext in IMAGE_EXTS:
                candidate = frame_json.with_suffix("").with_suffix(ext)
                if not candidate.exists():
                    # SOLO sometimes stores images in a sibling "RGB" subdir
                    candidate = seq_dir / "RGB" / (frame_json.stem + ext)
                if candidate.exists():
                    img_path = candidate
                    break
            # Try the captures field for image filename
            if img_path is None:
                for cap in frame.get("captures", []):
                    fname = cap.get("filename", "")
                    if any(fname.lower().endswith(e) for e in IMAGE_EXTS):
                        for cand in (seq_dir / fname, args.solo_dir / fname,
                                     frame_json.parent / fname):
                            if cand.exists():
                                img_path = cand
                                break
                    if img_path:
                        break
            if img_path is None:
                print(f"WARNING: no image for {frame_json.name}, skipping")
                continue

            # Find the BoundingBox2DAnnotation entries, with fallback to
            # instance-segmentation image when values are absent (Perception 1.0 / HDRP).
            img_w = img_h = None
            bbox_entries = []
            inst_seg_ann = None
            for cap in frame.get("captures", []):
                if cap.get("type", "").endswith("RGBCamera"):
                    img_w = cap.get("width") or cap.get("imageWidth")
                    img_h = cap.get("height") or cap.get("imageHeight")
                for ann in cap.get("annotations", []):
                    atype = ann.get("@type", "") + ann.get("annotationId", "")
                    if "BoundingBox2D" in atype:
                        for entry in ann.get("values", []):
                            bbox_entries.append(entry)
                    if "InstanceSegmentation" in atype and "instances" in ann:
                        inst_seg_ann = ann

            # Fallback: derive boxes from instance-segmentation mask image
            if not bbox_entries and inst_seg_ann is not None:
                seg_filename = inst_seg_ann.get("filename", "")
                seg_path = seq_dir / seg_filename if seg_filename else None
                if seg_path and seg_path.exists():
                    try:
                        import numpy as _np
                        from PIL import Image as _PILImg
                        seg = _np.array(_PILImg.open(seg_path))
                        for inst in inst_seg_ann["instances"]:
                            r, g, b, _ = inst["color"]
                            mask = (seg[:,:,0]==r) & (seg[:,:,1]==g) & (seg[:,:,2]==b)
                            ys, xs = _np.where(mask)
                            if len(xs) == 0:
                                continue
                            ox, oy = int(xs.min()), int(ys.min())
                            bw = int(xs.max()) - ox + 1
                            bh = int(ys.max()) - oy + 1
                            bbox_entries.append({
                                "labelName": inst["labelName"],
                                "origin": {"x": ox, "y": oy},
                                "dimension": {"x": bw, "y": bh},
                            })
                    except Exception as e:
                        print(f"WARNING: segmentation fallback failed for {frame_json}: {e}")

            if img_w is None or img_h is None:
                # Fall back to actual image dimensions if Pillow is available
                try:
                    from PIL import Image as _Img
                    with _Img.open(img_path) as im:
                        img_w, img_h = im.size
                except Exception:
                    print(f"WARNING: cannot determine image size for {img_path.name}, skipping")
                    continue

            prefix = seq_dir.name.replace(".", "_") + "_"
            stem = prefix + img_path.stem
            dst_img = args.out_dir / "images" / (stem + img_path.suffix)
            dst_lbl = args.out_dir / "labels" / (stem + ".txt")

            if not (dst_img.exists() and dst_img.stat().st_size == img_path.stat().st_size):
                shutil.copy2(img_path, dst_img)

            lines = []
            for entry in bbox_entries:
                label = entry.get("labelName", "")
                if label not in class_map:
                    print(f"WARNING: unknown label '{label}' in {frame_json.name}")
                    continue
                orig = entry.get("origin", [0, 0])
                dim  = entry.get("dimension", [0, 0])
                ox = orig[0] if isinstance(orig, list) else orig.get("x", 0)
                oy = orig[1] if isinstance(orig, list) else orig.get("y", 0)
                bw = dim[0]  if isinstance(dim,  list) else dim.get("x",  0)
                bh = dim[1]  if isinstance(dim,  list) else dim.get("y",  0)
                cx, cy, nw, nh = convert_box(ox, oy, bw, bh, img_w, img_h, args.dilate)
                if nw < args.min_size or nh < args.min_size:
                    dropped_boxes += 1
                    continue
                lines.append(f"{class_map[label]} {cx:.6f} {cy:.6f} {nw:.6f} {nh:.6f}")

            # Empty .txt = nuisance frame; never skip it (§5.1 mitigation)
            dst_lbl.write_text("\n".join(lines) + ("\n" if lines else ""))
            total += 1
            if lines:
                nonempty += 1

    if total == 0:
        sys.exit("ERROR: no frames processed — check --solo-dir path and SOLO layout")

    ratio = nonempty / total
    print(f"frames: {total}  non-empty: {nonempty}  empty: {total - nonempty}  "
          f"dropped_boxes: {dropped_boxes}  dilate: {args.dilate:g}")
    print(f"non-empty ratio: {ratio:.3f} (threshold {args.min_nonempty:.2f})")

    # §5.1 guard: fail loudly before 8,000 frames are processed
    assert ratio >= args.min_nonempty, (
        f"FAIL: only {ratio:.1%} of {total} frames have >=1 box "
        f"(threshold {args.min_nonempty:.0%}). "
        "Check that fire uses a Shuriken ParticleSystem, not VFX Graph (trap 5.1).")
    print("OK: non-empty ratio meets threshold")


if __name__ == "__main__":
    main()
