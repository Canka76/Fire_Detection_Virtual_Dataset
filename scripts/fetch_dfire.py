#!/usr/bin/env python
"""Download and verify the D-Fire dataset from its Hugging Face mirror.

Why this mirror: notes/dfire-inventory.md documents a six-route audit.
OneDrive requires a Microsoft account (403), Kaggle requires credentials
(401/404), GitHub/Zenodo/figshare/ScienceDB/Roboflow have no key-free
programmatic route, and two other HF mirrors (badsaarow/d-fire,
hanvithSai/gavin-dfire-raw) ship train/test only with no val split.
`Stevebirth/fire-ulm-dfire` is the only route with the full train/val/test
split, a published SHA-256, and no auth wall.

    python scripts/fetch_dfire.py --out data/dfire

Idempotent: re-running skips the download if the archive already exists
and its hash verifies.
"""
import argparse
import hashlib
import sys
import urllib.request
import zipfile
from pathlib import Path

URL = ("https://huggingface.co/datasets/Stevebirth/fire-ulm-dfire/"
       "resolve/main/dfire_yolo_20261016.zip")
ARCHIVE_NAME = "dfire_yolo_20261016.zip"
SHA256 = "a128a072a0b17dc538c4c6660053fa37a5c29bbf6aef1c3b93885127adf51663"
EXPECTED_COUNTS = {"train": 15499, "val": 1722, "test": 4306}
IMAGE_EXTS = (".jpg", ".jpeg", ".png", ".bmp")


def sha256_of(path):
    h = hashlib.sha256()
    with open(path, "rb") as fh:
        for chunk in iter(lambda: fh.read(1 << 20), b""):
            h.update(chunk)
    return h.hexdigest()


def download(url, dest):
    """Streamed download with a simple progress print; resumable only by rerun."""
    dest.parent.mkdir(parents=True, exist_ok=True)
    req = urllib.request.Request(url, headers={"User-Agent": "fire-dt-research/0.1"})
    with urllib.request.urlopen(req, timeout=60) as resp, open(dest, "wb") as fh:
        total = int(resp.headers.get("Content-Length", 0))
        read = 0
        while True:
            chunk = resp.read(1 << 20)
            if not chunk:
                break
            fh.write(chunk)
            read += len(chunk)
            if total:
                print(f"\r  {read / 1e6:,.1f} / {total / 1e6:,.1f} MB", end="", flush=True)
    print()


def extract(archive, out_dir):
    with zipfile.ZipFile(archive) as zf:
        zf.extractall(out_dir)


def find_dataset_root(out_dir):
    """Locate the extracted dataset root by finding data.yaml under out_dir.

    The archive extracts into a subdirectory (e.g. dfire_yolo/); searching
    for data.yaml rather than hardcoding that name tolerates a renamed
    extraction folder.
    """
    hits = list(out_dir.rglob("data.yaml"))
    if not hits:
        sys.exit(f"ERROR: no data.yaml found anywhere under {out_dir} after extraction")
    return hits[0].parent


def flatten_to(src, dst):
    """Move everything from src/ into dst/ so splits live directly under dst.

    The HF zip extracts into dfire_yolo/ (or a similarly named subfolder).
    Canonical layout after fetch: data/dfire/{train,val,test,data.yaml,...}.
    This matches prepare_real.py's default --dfire-root data/dfire and the
    path documented in the track briefs.

    Idempotent: existing destinations are left in place (they were already
    moved on a prior run).
    """
    import shutil
    for item in list(src.iterdir()):
        dst_item = dst / item.name
        if dst_item.exists():
            # Already moved on a previous run; remove the duplicate from src.
            if item.is_dir():
                shutil.rmtree(item)
            else:
                item.unlink()
        else:
            item.rename(dst_item)
    # src should now be empty; remove it.
    try:
        src.rmdir()
    except OSError:
        pass  # not empty (unexpected extra files); leave for inspection


def count_images(split_dir):
    img_dir = split_dir / "images"
    if not img_dir.is_dir():
        return None
    return sum(1 for p in img_dir.iterdir() if p.suffix.lower() in IMAGE_EXTS)


def parse_class_names(data_yaml):
    """Minimal YAML parse: only the `names:` block of this specific file shape.

    Avoids a PyYAML dependency for a two-line lookup; data.yaml's format is
    fixed and documented in notes/dfire-inventory.md.
    """
    names = {}
    in_names = False
    for line in data_yaml.read_text().splitlines():
        stripped = line.strip()
        if stripped.startswith("names:"):
            in_names = True
            continue
        if in_names:
            if not line.startswith((" ", "\t")) or not stripped:
                break
            if ":" in stripped:
                idx, _, name = stripped.partition(":")
                names[int(idx.strip())] = name.strip()
    return names


def assert_dataset(root):
    """Verify split counts and class order; exit non-zero naming the failure."""
    for split, expected in EXPECTED_COUNTS.items():
        actual = count_images(root / split)
        if actual is None:
            sys.exit(f"ERROR: {split} split has no images/ directory under {root}")
        if actual != expected:
            sys.exit(f"ERROR: {split} split has {actual} images, expected {expected}")

    data_yaml = root / "data.yaml"
    if not data_yaml.is_file():
        sys.exit(f"ERROR: {data_yaml} not found")
    names = parse_class_names(data_yaml)
    if names.get(0) != "smoke" or names.get(1) != "fire":
        sys.exit(f"ERROR: class order mismatch in {data_yaml}: expected "
                 f"{{0: 'smoke', 1: 'fire'}}, found {names}")

    total = sum(EXPECTED_COUNTS.values())
    print(f"OK: train={EXPECTED_COUNTS['train']} val={EXPECTED_COUNTS['val']} "
          f"test={EXPECTED_COUNTS['test']} total={total}, class order "
          f"0=smoke 1=fire confirmed in {data_yaml}")


def main():
    ap = argparse.ArgumentParser(description=__doc__,
                                 formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--out", type=Path, default=Path("data/dfire"),
                     help="directory to download the archive into and extract under")
    ap.add_argument("--skip-verify", action="store_true",
                     help="skip the SHA-256 check (resumed runs only)")
    args = ap.parse_args()

    archive = args.out / ARCHIVE_NAME
    if archive.is_file() and (args.skip_verify or sha256_of(archive) == SHA256):
        print(f"{archive} already present and verified; skipping download")
    else:
        print(f"Downloading {URL}")
        download(URL, archive)
        if not args.skip_verify:
            digest = sha256_of(archive)
            if digest != SHA256:
                sys.exit(f"ERROR: SHA-256 mismatch for {archive}: got {digest}, "
                         f"expected {SHA256}")
            print("SHA-256 verified")
    # This handles both re-runs after a successful fetch and the existing
    # local installation where data/dfire/dfire_yolo/ was flattened manually.
    if (args.out / "data.yaml").is_file():
        print(f"Dataset already extracted flat at {args.out}; skipping extraction")
    else:
        print(f"Extracting {archive} -> {args.out}")
        extract(archive, args.out)
        root = find_dataset_root(args.out)
        if root != args.out:
            # Archive extracted into a subfolder (e.g. dfire_yolo/); lift splits
            # up to --out so the canonical path is data/dfire/{train,val,test}.
            print(f"Flattening {root} -> {args.out}")
            flatten_to(root, args.out)

    assert_dataset(args.out)

if __name__ == "__main__":
    main()
