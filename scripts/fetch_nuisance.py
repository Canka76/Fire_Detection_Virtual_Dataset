#!/usr/bin/env python
"""Replay manifest.csv to re-download the nuisance-image benchmark set.

manifest.csv records every admitted image with its source URL and licence.
scope_inspection.csv records whether each image is in-scope (real industrial
scene) or out-of-scope (illustration, poster, etc.).

    python scripts/fetch_nuisance.py --dry-run
    python scripts/fetch_nuisance.py

Images classified in_scope==yes go to  --out-dir/images/
Images classified in_scope!=yes go to  --out-dir/images_out_of_scope/

Idempotent: existing files at the destination are skipped.  Run again after
a partial download to continue without re-downloading completed files.

The Wikimedia-compliant User-Agent string is mandatory; a default Python UA is
throttled by Wikimedia and was the original acquisition failure (the acquire
step had to be restarted three times before the UA was pinned).
"""
import argparse
import csv
import sys
import time
import urllib.error
import urllib.request
from pathlib import Path

# Same UA string used in scripts/acquire_nuisance.py — must not diverge.
UA = "FireDTResearch/0.1 (academic; contact: github.com/fire-dt-research)"

IMAGE_EXTS = {".jpg", ".jpeg", ".png", ".gif", ".tif", ".tiff", ".webp"}


def load_manifest(manifest_path):
    """Return list of dicts from manifest.csv; exit if file is missing or malformed."""
    rows = []
    with open(manifest_path, newline="", encoding="utf-8") as fh:
        reader = csv.DictReader(fh)
        required = {"filename", "image_url", "licence"}
        missing_cols = required - set(reader.fieldnames or [])
        if missing_cols:
            sys.exit(f"ERROR: manifest.csv is missing columns: {missing_cols}")
        for i, row in enumerate(reader, start=2):
            if not row.get("licence", "").strip():
                sys.exit(
                    f"ERROR: manifest.csv row {i} ({row.get('filename','?')}) "
                    f"has an empty licence field — cannot legally use this image"
                )
            rows.append(row)
    return rows


def load_scope(scope_path):
    """Return dict of filename -> in_scope ('yes'/'no') from scope_inspection.csv."""
    scope = {}
    with open(scope_path, newline="", encoding="utf-8") as fh:
        reader = csv.DictReader(fh)
        for row in reader:
            scope[row["filename"]] = row.get("in_scope", "no").strip().lower()
    return scope


def download_image(url, dest_path, retries=3):
    """Download one image with retries and Wikimedia-compliant UA."""
    req = urllib.request.Request(url, headers={"User-Agent": UA})
    for attempt in range(retries):
        try:
            with urllib.request.urlopen(req, timeout=30) as resp, \
                    open(dest_path, "wb") as fh:
                while True:
                    chunk = resp.read(1 << 16)
                    if not chunk:
                        break
                    fh.write(chunk)
            return True
        except urllib.error.HTTPError as e:
            if e.code in (429, 503):
                wait = 2 ** attempt * 5
                print(f"  rate-limited ({e.code}); waiting {wait}s …")
                time.sleep(wait)
            else:
                print(f"  HTTP {e.code} for {url}")
                return False
        except Exception as e:
            if attempt < retries - 1:
                time.sleep(2 ** attempt)
            else:
                print(f"  failed ({e.__class__.__name__}: {e}) for {url}")
                return False
    return False


def main():
    ap = argparse.ArgumentParser(description=__doc__,
                                 formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--manifest", type=Path,
                     default=Path("data/nuisance_real/manifest.csv"),
                     help="manifest CSV with one row per admitted image")
    ap.add_argument("--scope", type=Path,
                     default=Path("data/nuisance_real/scope_inspection.csv"),
                     help="scope inspection CSV mapping filename to in_scope flag")
    ap.add_argument("--out-dir", type=Path,
                     default=Path("data/nuisance_real"),
                     help="root directory; images/ and images_out_of_scope/ written here")
    ap.add_argument("--dry-run", action="store_true",
                     help="print classified counts and planned destinations; no downloads")
    args = ap.parse_args()

    rows = load_manifest(args.manifest)
    scope = load_scope(args.scope)

    # Classify each manifest row by scope flag.
    in_scope_rows = [r for r in rows if scope.get(r["filename"], "no") == "yes"]
    out_of_scope_rows = [r for r in rows if scope.get(r["filename"], "no") != "yes"]

    # Destinations
    dest_in = args.out_dir / "images"
    dest_out = args.out_dir / "images_out_of_scope"

    print(f"Manifest rows : {len(rows)}")
    print(f"  in_scope==yes : {len(in_scope_rows):>4}  -> {dest_in}")
    print(f"  in_scope!=yes : {len(out_of_scope_rows):>4}  -> {dest_out}")

    if args.dry_run:
        print("Dry run — no files written.")
        return

    dest_in.mkdir(parents=True, exist_ok=True)
    dest_out.mkdir(parents=True, exist_ok=True)

    errors = []
    for row, dest_dir in [(r, dest_in) for r in in_scope_rows] + \
                         [(r, dest_out) for r in out_of_scope_rows]:
        fname = row["filename"]
        dest_path = dest_dir / fname
        if dest_path.exists():
            continue
        url = row.get("image_url", "").strip()
        if not url:
            errors.append(f"{fname}: no image_url in manifest")
            continue
        ok = download_image(url, dest_path)
        if not ok:
            errors.append(f"{fname}: download failed ({url})")
        else:
            time.sleep(0.3)  # Wikimedia polite-crawl rate: ≥ 0.3 s between requests

    # Verification: count on-disk files and compare to expected.
    actual_in = sum(1 for p in dest_in.iterdir()
                    if p.suffix.lower() in IMAGE_EXTS) if dest_in.is_dir() else 0
    actual_out = sum(1 for p in dest_out.iterdir()
                     if p.suffix.lower() in IMAGE_EXTS) if dest_out.is_dir() else 0

    ok = True
    if actual_in != len(in_scope_rows):
        print(f"WARNING: images/ has {actual_in} files, expected {len(in_scope_rows)}")
        ok = False
    if actual_out != len(out_of_scope_rows):
        print(f"WARNING: images_out_of_scope/ has {actual_out} files, "
              f"expected {len(out_of_scope_rows)}")
        ok = False

    if errors:
        print(f"\n{len(errors)} download error(s):")
        for e in errors:
            print(f"  {e}")
        ok = False

    if ok:
        print(f"OK: {actual_in} in-scope + {actual_out} out-of-scope images on disk")
    else:
        sys.exit(1)


if __name__ == "__main__":
    main()
