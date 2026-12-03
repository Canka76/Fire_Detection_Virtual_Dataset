#!/usr/bin/env python
"""Build the fixed real train/val sets from D-Fire and audit them for leakage.

Samples N_TRAIN=2000 + N_VAL=500 images from D-Fire's *train* split with a
hard-coded seed, copies the official *test* split untouched, writes a SHA-1
manifest and asserts that no image hash appears in two splits (trap 5.3).

Paths and split directory names are flags because the on-disk layout of the
download is not fixed by this script.  Run it twice: it is idempotent.

    python scripts/prepare_real.py --dfire-root data/dfire --out data/real_fixed
"""
import argparse
import collections
import csv
import hashlib
import random
import shutil
import sys
from pathlib import Path

SEED = 1337  # hard-coded: the fixed real set must be identical for every arm
IMAGE_EXTS = (".jpg", ".jpeg", ".png", ".bmp")


def sha1_of(path):
    h = hashlib.sha1()
    with open(path, "rb") as fh:
        for chunk in iter(lambda: fh.read(1 << 20), b""):
            h.update(chunk)
    return h.hexdigest()


def list_pairs(split_dir, images_dirname, labels_dirname):
    """Every image in the split, paired with its YOLO .txt. Missing label = fatal."""
    img_dir = split_dir / images_dirname
    lbl_dir = split_dir / labels_dirname
    if not img_dir.is_dir() or not lbl_dir.is_dir():
        sys.exit(f"ERROR: expected {img_dir} and {lbl_dir} to exist")
    pairs, missing = [], []
    for img in sorted(p for p in img_dir.iterdir() if p.suffix.lower() in IMAGE_EXTS):
        lbl = lbl_dir / (img.stem + ".txt")
        (pairs if lbl.is_file() else missing).append((img, lbl))
    if missing:
        sys.exit(f"ERROR: {len(missing)} images in {img_dir} have no .txt label "
                 f"(first: {missing[0][0].name}). D-Fire ships an empty .txt for "
                 f"negatives, so this means the download is incomplete.")
    return pairs


def copy_pairs(pairs, dst_split):
    """Copy image+label, skipping files already present at the same size."""
    (dst_split / "images").mkdir(parents=True, exist_ok=True)
    (dst_split / "labels").mkdir(parents=True, exist_ok=True)
    copied = 0
    for img, lbl in pairs:
        for src, dst in ((img, dst_split / "images" / img.name),
                         (lbl, dst_split / "labels" / lbl.name)):
            if dst.exists() and dst.stat().st_size == src.stat().st_size:
                continue
            shutil.copy2(src, dst)  # copy2 keeps 0-byte negative labels as 0-byte
            copied += 1
    return copied


def class_histogram(pairs):
    hist, empty = collections.Counter(), 0
    for _, lbl in pairs:
        rows = [r for r in lbl.read_text().splitlines() if r.strip()]
        if not rows:
            empty += 1
        for r in rows:
            hist[r.split()[0]] += 1
    return hist, empty


def main():
    ap = argparse.ArgumentParser(description=__doc__,
                                 formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--dfire-root", type=Path, default=Path("data/dfire"))
    ap.add_argument("--train-subdir", default="train")
    ap.add_argument("--test-subdir", default="test")
    ap.add_argument("--images-dirname", default="images")
    ap.add_argument("--labels-dirname", default="labels")
    ap.add_argument("--n-train", type=int, default=2000)
    ap.add_argument("--n-val", type=int, default=500)
    ap.add_argument("--seed", type=int, default=SEED)
    ap.add_argument("--out", type=Path, default=Path("data/real_fixed"))
    args = ap.parse_args()

    src_train = list_pairs(args.dfire_root / args.train_subdir,
                           args.images_dirname, args.labels_dirname)
    src_test = list_pairs(args.dfire_root / args.test_subdir,
                          args.images_dirname, args.labels_dirname)
    need = args.n_train + args.n_val
    if len(src_train) < need:
        sys.exit(f"ERROR: D-Fire train split has {len(src_train)} usable images, "
                 f"need {need}")

    # One sample, then slice: train and val are disjoint by construction.
    picked = random.Random(args.seed).sample(src_train, need)
    splits = {"train": picked[:args.n_train],
              "val": picked[args.n_train:],
              "test": src_test}  # official test split, every image, untouched

    for name, pairs in splits.items():
        n = copy_pairs(pairs, args.out / name)
        hist, empty = class_histogram(pairs)
        print(f"{name:5s}: {len(pairs):6d} images  ({empty} with empty labels, "
              f"{n} files copied this run)")
        print(f"       class index histogram: {dict(sorted(hist.items()))}")

    # SHA-1 manifest + contamination audit (trap 5.3).
    seen, overlaps, dup_within = {}, [], 0
    args.out.mkdir(parents=True, exist_ok=True)
    with open(args.out / "manifest.csv", "w", newline="") as fh:
        w = csv.writer(fh)
        w.writerow(["split", "image", "sha1", "bytes", "n_boxes"])
        for name, pairs in splits.items():
            for img, lbl in pairs:
                digest = sha1_of(img)
                w.writerow([name, img.name, digest, img.stat().st_size,
                            len([r for r in lbl.read_text().splitlines() if r.strip()])])
                prev = seen.get(digest)
                if prev is None:
                    seen[digest] = (name, img.name)
                elif prev[0] != name:
                    overlaps.append((digest, prev, (name, img.name)))
                else:
                    dup_within += 1
    print(f"manifest: {args.out / 'manifest.csv'}  ({len(seen)} unique hashes, "
          f"{dup_within} duplicate images within a split)")
    if overlaps:
        for digest, a, b in overlaps[:10]:
            print(f"  LEAK {digest[:12]} {a[0]}/{a[1]} == {b[0]}/{b[1]}")
    assert not overlaps, (f"{len(overlaps)} image hashes appear in two splits — "
                          f"the test split is contaminated, fix before training")
    print("OK: zero hash overlap across train/val/test")


if __name__ == "__main__":
    main()
