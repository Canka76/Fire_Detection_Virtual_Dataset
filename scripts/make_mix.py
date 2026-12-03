#!/usr/bin/env python
"""Build one training set: the fixed real set + beta x N_real synthetic frames.

This is the only place the independent variable is set.  It copies files and
writes a data.yaml, nothing else.  Val and test are referenced in place from
the fixed real set so they are byte-identical in every arm.

    python scripts/make_mix.py --beta 1.0 --seed 0 --names smoke fire
"""
import argparse
import random
import shutil
import sys
from pathlib import Path

IMAGE_EXTS = (".jpg", ".jpeg", ".png", ".bmp")


def list_pairs(split_dir):
    img_dir, lbl_dir = split_dir / "images", split_dir / "labels"
    if not img_dir.is_dir():
        sys.exit(f"ERROR: {img_dir} does not exist")
    pairs = []
    for img in sorted(p for p in img_dir.iterdir() if p.suffix.lower() in IMAGE_EXTS):
        lbl = lbl_dir / (img.stem + ".txt")
        if not lbl.is_file():
            sys.exit(f"ERROR: no label for {img}")
        pairs.append((img, lbl))
    return pairs


def copy_pairs(pairs, dst, prefix=""):
    (dst / "images").mkdir(parents=True, exist_ok=True)
    (dst / "labels").mkdir(parents=True, exist_ok=True)
    for img, lbl in pairs:
        for src, out in ((img, dst / "images" / (prefix + img.name)),
                         (lbl, dst / "labels" / (prefix + lbl.name))):
            if out.exists() and out.stat().st_size == src.stat().st_size:
                continue
            shutil.copy2(src, out)


def main():
    ap = argparse.ArgumentParser(description=__doc__,
                                 formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--beta", type=float, required=True,
                    help="synthetic:real ratio; n_synth = round(beta * n_real)")
    ap.add_argument("--seed", type=int, required=True, help="which synthetic sample")
    ap.add_argument("--real-dir", type=Path, default=Path("data/real_fixed"))
    ap.add_argument("--synth-dir", type=Path, default=Path("data/synth/pool"))
    ap.add_argument("--out-root", type=Path, default=Path("datasets"))
    ap.add_argument("--names", nargs="+", required=True,
                    help="class names in index order — must match the real labels "
                         "(see notes/dfire-inventory.md); do not guess")
    ap.add_argument("--no-real", action="store_true",
                    help="arm 8: synthetic-only, drop the real training images")
    args = ap.parse_args()

    real_train = [] if args.no_real else list_pairs(args.real_dir / "train")
    n_real = len(list_pairs(args.real_dir / "train"))
    n_synth = round(args.beta * n_real)

    synth = []
    if n_synth:
        pool = list_pairs(args.synth_dir)
        if len(pool) < n_synth:
            sys.exit(f"ERROR: synthetic pool has {len(pool)} frames, beta={args.beta} "
                     f"needs {n_synth}")
        synth = random.Random(args.seed).sample(pool, n_synth)

    run = args.out_root / f"run_b{args.beta:g}_s{args.seed}"
    copy_pairs(real_train, run / "train")
    copy_pairs(synth, run / "train", prefix="syn_")  # prefix: real/synth names can collide

    yaml = run / "data.yaml"
    yaml.write_text(
        f"# beta={args.beta:g} seed={args.seed}: {len(real_train)} real + {n_synth} synthetic\n"
        f"train: {(run / 'train' / 'images').resolve().as_posix()}\n"
        f"val: {(args.real_dir / 'val' / 'images').resolve().as_posix()}\n"
        f"test: {(args.real_dir / 'test' / 'images').resolve().as_posix()}\n"
        f"nc: {len(args.names)}\n"
        f"names: [{', '.join(args.names)}]\n")
    print(f"{run}: {len(real_train)} real + {n_synth} synthetic = "
          f"{len(real_train) + n_synth} train images")
    print(f"wrote {yaml}")


if __name__ == "__main__":
    main()
