#!/usr/bin/env python
"""Re-download CC0 assets from URLs recorded in assets/CREDITS.md.

CREDITS.md is the single source of truth; this script parses it and derives
every download target from it.  A second hardcoded asset list would drift —
see assets/CREDITS.md for the rationale behind each asset.

    python scripts/fetch_assets.py --dry-run      # print inventory, no network
    python scripts/fetch_assets.py                # download everything

Final pass: every path referenced in CREDITS.md is verified to exist on disk.

Sections with page-only URLs (Poly Haven textures/HDRIs, AmbientCG, Kenney)
use their respective public APIs or known direct-download conventions.  If an
asset cannot be recovered, the script prints MISSING rather than silently
succeeding, so CREDITS.md can be updated to match what was actually fetched.
"""
import argparse
import io
import json
import re
import sys
import time
import urllib.error
import urllib.parse
import urllib.request
import zipfile
from pathlib import Path

# ---------------------------------------------------------------------------
# Markdown parser — extracts numbered sections and their tables
# ---------------------------------------------------------------------------

SECTION_RE = re.compile(r"^## (\d+)\s+[·•]\s+(.+)$")
TABLE_SEP_RE = re.compile(r"^\|[\s\-:|]+\|")
TABLE_ROW_RE = re.compile(r"^\|(.+)\|$")
KEYVAL_RE = re.compile(r"^\*\*([^*:]+?):\*\*\s+(.+)$")


def _split_cells(line):
    return [c.strip().strip("`") for c in line.strip().strip("|").split("|")]


def _parse_table(lines, start):
    """Parse one markdown table starting at `start` (the header row).

    Returns (rows_as_dicts, next_line_index).
    """
    headers = _split_cells(lines[start])
    # skip separator line
    i = start + 2
    rows = []
    while i < len(lines):
        m = TABLE_ROW_RE.match(lines[i])
        if not m:
            break
        cells = _split_cells(lines[i])
        if len(cells) != len(headers):
            # pad or truncate to match (trailing summary rows can be short)
            cells = (cells + [""] * len(headers))[: len(headers)]
        rows.append(dict(zip(headers, cells)))
        i += 1
    return rows, i


def parse_credits(credits_path):
    """Return a list of asset entry dicts parsed from CREDITS.md.

    Each entry contains the original table row dict plus:
      _section_num, _section_name, _base_url (key-value metadata from prose)

    Fails loudly if a table row cannot be matched to expected columns for its
    section — unparsed_lines are collected and reported before exiting.
    """
    text = Path(credits_path).read_text(encoding="utf-8")
    lines = text.splitlines()

    entries = []
    unparsed = []
    current_section = None
    section_meta = {}  # key-value pairs from prose lines (e.g. Direct base URL)
    i = 0
    while i < len(lines):
        line = lines[i]

        # New numbered section — flush previous
        m = SECTION_RE.match(line)
        if m:
            current_section = (int(m.group(1)), m.group(2).strip())
            section_meta = {}
            i += 1
            continue
        # Non-numbered ## heading (e.g. ## Summary) — stop collecting entries
        if re.match(r"^##\s+\S", line) and not m:
            current_section = None
            i += 1
            continue

        # Key-value prose metadata (e.g. **Direct base URL:** `https://...`)
        if current_section:
            kv = KEYVAL_RE.match(line)
            if kv:
                section_meta[kv.group(1).strip()] = (
                    kv.group(2).strip().strip("`").rstrip("/")
                )

        # Table header row (followed by separator on next line)
        if current_section and TABLE_ROW_RE.match(line):
            next_line = lines[i + 1] if i + 1 < len(lines) else ""
            if TABLE_SEP_RE.match(next_line):
                rows, i = _parse_table(lines, i)
                for row in rows:
                    entry = dict(row)
                    entry["_section_num"] = current_section[0]
                    entry["_section_name"] = current_section[1]
                    entry["_meta"] = dict(section_meta)
                    entries.append(entry)
                continue

        i += 1

    # Validate: each section must have at least one entry with a recognisable
    # destination path or ID; collect failures without aborting immediately.
    for entry in entries:
        if not _resolve_dest_path(entry, check_only=True):
            unparsed.append(entry)

    if unparsed:
        print("ERROR: the following CREDITS.md rows could not be resolved to a "
              "destination path — update parse_credits() or CREDITS.md:", file=sys.stderr)
        for e in unparsed:
            print(f"  section={e['_section_num']} row={e}", file=sys.stderr)
        sys.exit(1)

    return entries


# ---------------------------------------------------------------------------
# Download URL + destination path resolvers (one per section type)
# ---------------------------------------------------------------------------

POLYHAVEN_API = "https://api.polyhaven.com"
AMBIENTCG_API = "https://ambientcg.com/api/v2"
FLIPBOOK_BASE_KEY = "Direct base URL"


def _slug_from_polyhaven_url(url):
    """Extract slug from https://polyhaven.com/a/<slug>."""
    m = re.search(r"/a/([^/\s?]+)", url)
    return m.group(1) if m else None


def _resolve_dest_path(entry, check_only=False):
    """Return the relative-to-assets destination path string, or None if
    this entry cannot be resolved.  Used both for validation and runtime.
    """
    sec = entry["_section_num"]
    # Section 1 — Unity Labs flipbooks: Path column is relative to assets/
    if sec == 1 and "Path" in entry and entry["Path"]:
        return entry["Path"]
    # Section 2 — Poly Haven HDRIs: Path column present
    if sec == 2 and "Path" in entry and entry["Path"]:
        return entry["Path"]
    # Section 3 — Poly Haven textures: Slug column; path is polyhaven/<slug>/
    if sec == 3 and ("Slug" in entry and entry["Slug"]):
        return f"polyhaven/textures/{entry['Slug']}/"
    # Section 4 — AmbientCG: Asset ID column; path is ambientcg/<id>/
    if sec == 4 and ("Asset ID" in entry and entry["Asset ID"]):
        return f"ambientcg/{entry['Asset ID']}/"
    # Section 5 — Kenney kits: Path column (directory)
    if sec == 5 and "Path" in entry and entry["Path"]:
        return entry["Path"]
    return None


def _download_url_for(entry):
    """Return the direct download URL (or None if only a page URL is available)
    and a list of (relative_dest_path, download_url) pairs.

    For multi-file assets (Poly Haven textures, AmbientCG), returns multiple
    pairs — one per file.  For single-file assets returns one pair.

    For Kenney kits, returns a page URL tagged 'manual' because Kenney does
    not expose a stable programmatic zip URL.
    """
    sec = entry["_section_num"]
    dest = _resolve_dest_path(entry)

    if sec == 1:
        # Reconstruct direct URL from base URL + path suffix after first component
        base = entry["_meta"].get(FLIPBOOK_BASE_KEY, "")
        path = entry["Path"]
        # Strip top-level asset namespace dir (unity-labs-flipbooks/) from path
        # to get the URL path segment: e.g. Flame02/Flame02_16x4.tga
        parts = Path(path).parts
        url_suffix = "/".join(parts[1:]) if len(parts) > 1 else parts[0]
        url = f"{base}/{url_suffix}" if base else None
        return [(dest, url)] if url else []

    if sec == 2:
        # Poly Haven HDRI: query API for 2k hdr download link
        url_col = entry.get("URL", "")
        slug = _slug_from_polyhaven_url(url_col)
        if not slug:
            return []
        api_url = f"{POLYHAVEN_API}/files/{slug}"
        return [(dest, f"{api_url}#2k-hdr-download")]  # resolved at runtime

    if sec == 3:
        # Poly Haven texture set: 4 maps per slug, 2k jpg
        url_col = entry.get("URL", "")
        slug = _slug_from_polyhaven_url(url_col)
        if not slug:
            return []
        api_url = f"{POLYHAVEN_API}/files/{slug}"
        return [(dest, f"{api_url}#2k-jpg-maps-download")]

    if sec == 4:
        # AmbientCG: direct zip download via their documented API
        asset_id = entry.get("Asset ID", "")
        if not asset_id:
            return []
        zip_url = f"https://ambientcg.com/get?file={asset_id}_2K-JPG.zip"
        return [(dest, zip_url)]

    if sec == 5:
        # Kenney: page URL only; zip URLs require page-scraping
        url_col = entry.get("URL", "")
        return [(dest, f"MANUAL:{url_col}")]

    return []


# ---------------------------------------------------------------------------
# Network helpers
# ---------------------------------------------------------------------------

UA = "FireDTResearch/0.1 (academic; contact: github.com/fire-dt-research)"


def _get_json(url, retries=3):
    req = urllib.request.Request(url, headers={"User-Agent": UA})
    for attempt in range(retries):
        try:
            with urllib.request.urlopen(req, timeout=20) as r:
                return json.loads(r.read())
        except Exception as e:
            if attempt == retries - 1:
                raise
            time.sleep(2 ** attempt)


def _download_file(url, dest_path, retries=3):
    dest_path = Path(dest_path)
    dest_path.parent.mkdir(parents=True, exist_ok=True)
    req = urllib.request.Request(url, headers={"User-Agent": UA})
    for attempt in range(retries):
        try:
            with urllib.request.urlopen(req, timeout=60) as r, \
                    open(dest_path, "wb") as fh:
                while True:
                    chunk = r.read(1 << 20)
                    if not chunk:
                        break
                    fh.write(chunk)
            return True
        except urllib.error.HTTPError as e:
            print(f"  HTTP {e.code} for {url}")
            if e.code < 500:
                return False
        except Exception as e:
            if attempt == retries - 1:
                return False
            time.sleep(2 ** attempt)
    return False


def _download_and_unzip(url, dest_dir):
    dest_dir = Path(dest_dir)
    dest_dir.mkdir(parents=True, exist_ok=True)
    buf = io.BytesIO()
    req = urllib.request.Request(url, headers={"User-Agent": UA})
    with urllib.request.urlopen(req, timeout=120) as r:
        while True:
            chunk = r.read(1 << 20)
            if not chunk:
                break
            buf.write(chunk)
    buf.seek(0)
    with zipfile.ZipFile(buf) as zf:
        zf.extractall(dest_dir)


def _resolve_polyhaven_hdri(slug, dest_path, out_dir):
    """Download a 2k HDR file for a Poly Haven HDRI asset."""
    files_data = _get_json(f"{POLYHAVEN_API}/files/{slug}")
    hdri = files_data.get("hdri", {})
    info = hdri.get("2k", {}).get("hdr", {})
    url = info.get("url")
    if not url:
        print(f"  WARNING: no 2k hdr URL for {slug} from Poly Haven API")
        return False
    return _download_file(url, out_dir / dest_path)


def _resolve_polyhaven_textures(slug, dest_dir_rel, out_dir):
    """Download all 2k JPG map files for a Poly Haven texture slug."""
    files_data = _get_json(f"{POLYHAVEN_API}/files/{slug}")
    textures = files_data.get("blend", {}) or files_data
    dest = out_dir / dest_dir_rel
    dest.mkdir(parents=True, exist_ok=True)
    ok = True
    for map_key in ("diffuse", "nor_gl", "arm", "displacement",
                    "diff", "rough", "metal", "ao"):
        info = (files_data.get(map_key, {}) or {}).get("2k", {}).get("jpg", {})
        url = info.get("url") if info else None
        if url:
            fname = url.split("/")[-1].split("?")[0]
            _download_file(url, dest / fname)
    return ok


# ---------------------------------------------------------------------------
# Main
# ---------------------------------------------------------------------------

def download_entry(entry, out_dir, dry_run):
    sec = entry["_section_num"]
    pairs = _download_url_for(entry)
    if not pairs:
        print(f"  WARNING: no download mapping for section {sec} row: {entry}")
        return

    for dest_rel, url in pairs:
        label = entry.get("File") or entry.get("Slug") or entry.get("Asset ID") or \
                entry.get("Kit") or dest_rel
        if url and url.startswith("MANUAL:"):
            page = url[len("MANUAL:"):]
            print(f"  MANUAL DOWNLOAD REQUIRED: {label}  page={page}  dest={dest_rel}")
            continue

        if url and "#" in url and "api.polyhaven.com" in url:
            # Poly Haven API resolution (not a direct link)
            slug = _slug_from_polyhaven_url(
                entry.get("URL", "") or url
            ) or dest_rel
            if dry_run:
                print(f"  [DRY] {label}  slug={slug}  dest={dest_rel}  (via Poly Haven API)")
            else:
                if sec == 2:
                    _resolve_polyhaven_hdri(slug, dest_rel, out_dir)
                else:
                    _resolve_polyhaven_textures(slug, dest_rel, out_dir)
            continue

        if dry_run:
            print(f"  [DRY] {label}  url={url}  dest={dest_rel}")
        else:
            abs_dest = out_dir / dest_rel
            if abs_dest.exists():
                print(f"  skip (exists): {dest_rel}")
            else:
                print(f"  downloading: {label}")
                if abs_dest.suffix == "" or abs_dest.suffix in (".zip",):
                    # directory target → download and unzip
                    _download_and_unzip(url, abs_dest.parent / Path(dest_rel).name)
                else:
                    _download_file(url, abs_dest)


def verify_paths(entries, out_dir):
    """Final pass: every CREDITS.md path must exist on disk."""
    missing = []
    for entry in entries:
        dest = _resolve_dest_path(entry)
        if dest:
            p = out_dir / dest
            if not p.exists():
                missing.append(dest)
    if missing:
        print(f"\nMISSING ({len(missing)} paths from CREDITS.md not on disk):")
        for p in missing:
            print(f"  {p}")
    else:
        print(f"\nOK: all {len(entries)} CREDITS.md paths present on disk")
    return not missing


def main():
    ap = argparse.ArgumentParser(description=__doc__,
                                 formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--credits", type=Path, default=Path("assets/CREDITS.md"),
                     help="path to CREDITS.md (source of truth)")
    ap.add_argument("--out", type=Path, default=Path("assets"),
                     help="root directory to write assets into")
    ap.add_argument("--dry-run", action="store_true",
                     help="print parsed inventory and skip all network calls")
    args = ap.parse_args()

    entries = parse_credits(args.credits)
    print(f"Parsed {len(entries)} asset entries from {args.credits}")

    for entry in entries:
        download_entry(entry, args.out, args.dry_run)

    if not args.dry_run:
        verify_paths(entries, args.out)


if __name__ == "__main__":
    main()
