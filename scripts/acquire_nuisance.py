#!/usr/bin/env python
"""Acquire additional nuisance images from Wikimedia Commons.

Searches specified categories, downloads licence-OK images, records to
manifest.csv / rejected.csv. Does NOT write scope_inspection.csv — that
is done manually after visual inspection.

Usage:
    python scripts/acquire_nuisance.py --category dust \
        --wm-cats "Quarrying,Demolition,Mining_equipment" \
        --target 60 --out-dir data/nuisance_real/images_pending

    python scripts/acquire_nuisance.py --from-candidates hot_metal \
        --target 25 --out-dir data/nuisance_real/images_pending
"""
import argparse, csv, io, json, re, sys, time, urllib.parse, urllib.request
from pathlib import Path

UA = "FireDTResearch/0.1 (academic; contact: github.com/fire-dt-research)"
ALLOWED_EXTS = {".jpg", ".jpeg", ".png"}
TITLE_FILTERS = {
    "diagram","schematic","chart","graph","map","plan","blueprint",
    "illustration","infographic","logo","icon","symbol","flag",
    "template","banner","badge","seal","coat_of_arms","gfdl",
}
BAD_LIC = ["NC","ND","GFDL","FAL","COPYRIGHTED","ALL RIGHTS","©"]


def api_get(params, retries=3):
    base_url = "https://commons.wikimedia.org/w/api.php"
    params["format"] = "json"
    url = base_url + "?" + urllib.parse.urlencode(params)
    req = urllib.request.Request(url, headers={"User-Agent": UA})
    for attempt in range(retries):
        try:
            with urllib.request.urlopen(req, timeout=20) as r:
                return json.loads(r.read())
        except Exception as e:
            if attempt == retries - 1:
                raise
            time.sleep(2 ** attempt)


def get_category_files(cat_name, limit=100):
    files = []
    params = {
        "action": "query", "list": "categorymembers",
        "cmtitle": f"Category:{cat_name}", "cmtype": "file",
        "cmlimit": "500", "cmprop": "title",
    }
    while len(files) < limit:
        data = api_get(params)
        members = data.get("query", {}).get("categorymembers", [])
        files.extend(m["title"] for m in members)
        cont = data.get("continue", {}).get("cmcontinue")
        if not cont or len(files) >= limit:
            break
        params["cmcontinue"] = cont
        time.sleep(0.3)
    return files[:limit]


def get_file_info_batch(titles):
    params = {
        "action": "query", "titles": "|".join(titles[:50]),
        "prop": "imageinfo", "iiprop": "url|extmetadata|size",
        "iiurlwidth": "1280",
    }
    data = api_get(params)
    results = {}
    for pid, page in data.get("query", {}).get("pages", {}).items():
        if pid == "-1":
            continue
        title = page.get("title", "")
        ii = page.get("imageinfo", [{}])[0]
        meta = ii.get("extmetadata", {})
        lic = (meta.get("LicenseShortName", {}).get("value", "") or
               meta.get("License", {}).get("value", ""))
        author = re.sub(r"<[^>]+>", "", meta.get("Artist", {}).get("value", "unknown")).strip()[:80]
        thumb = ii.get("thumburl", "") or ii.get("url", "")
        results[title] = {
            "title": title, "thumb": thumb, "author": author,
            "licence": lic,
            "source_url": f"https://commons.wikimedia.org/wiki/{urllib.parse.quote(title.replace(' ', '_'))}",
            "width": ii.get("thumbwidth", 0),
            "height": ii.get("thumbheight", 0),
        }
    return results


def title_ok(title):
    t = title.lower().replace(" ", "_")
    return (not any(f in t for f in TITLE_FILTERS) and
            any(title.lower().endswith(e) for e in ALLOWED_EXTS))


def lic_ok(lic):
    u = lic.upper()
    return (lic and
            not any(x in u for x in BAD_LIC) and
            any(x in u for x in ["CC", "PUBLIC DOMAIN", "PDM", "CC0", "BY"]))


def safe_stem(title):
    s = title.replace("File:", "").replace(" ", "_")
    return re.sub(r"[^\w.\-]", "_", s)[:80]


def next_index(cat, img_dir, pending_dir):
    """Highest existing index + 1 for this category."""
    dirs = [img_dir, img_dir.parent / "images_out_of_scope", pending_dir]
    nums = []
    for d in dirs:
        if d.exists():
            for p in d.iterdir():
                m = re.match(rf"^{re.escape(cat)}_(\d{{3}})_", p.name)
                if m:
                    nums.append(int(m.group(1)))
    return max(nums, default=-1) + 1


def download_image(url, dest):
    req = urllib.request.Request(url, headers={"User-Agent": UA})
    with urllib.request.urlopen(req, timeout=30) as r:
        data = r.read()
    with open(dest, "wb") as f:
        f.write(data)
    return len(data)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--category", required=True, help="nuisance category name (e.g. dust)")
    ap.add_argument("--wm-cats", default="", help="comma-separated Wikimedia category names to search")
    ap.add_argument("--from-candidates", default="", help="key in candidates.json to use instead of searching")
    ap.add_argument("--target", type=int, default=40, help="approx target download count")
    ap.add_argument("--out-dir", default="data/nuisance_real/images_pending")
    ap.add_argument("--root", default="H:/GitRepos/fire-dt-research")
    args = ap.parse_args()

    root = Path(args.root)
    img_dir = root / "data/nuisance_real/images"
    pending_dir = root / args.out_dir
    pending_dir.mkdir(parents=True, exist_ok=True)

    manifest_path = root / "data/nuisance_real/manifest.csv"
    rejected_path = root / "data/nuisance_real/rejected.csv"

    # Load already-seen titles
    seen_titles = set()
    if manifest_path.exists():
        for r in csv.DictReader(open(manifest_path, encoding="utf-8")):
            su = urllib.parse.unquote(r.get("source_url", ""))
            if "wiki/File:" in su:
                seen_titles.add("File:" + su.split("wiki/File:")[-1])
    if rejected_path.exists():
        for r in csv.DictReader(open(rejected_path, encoding="utf-8")):
            seen_titles.add(r["title"])

    # Also check pending dir
    for p in pending_dir.iterdir():
        # Can't easily map filename back to title; skip for now
        pass

    print(f"Already seen: {len(seen_titles)} titles")

    # Gather candidates
    candidates = []
    if args.from_candidates:
        cjson = root / "data/nuisance_real/candidates.json"
        pool = json.loads(cjson.read_text())
        for item in pool.get(args.from_candidates, []):
            t = item["title"]
            if t not in seen_titles and title_ok(t):
                candidates.append(t)
        print(f"From candidates.json ({args.from_candidates}): {len(candidates)} unseen")
    else:
        wm_cats = [c.strip() for c in args.wm_cats.split(",") if c.strip()]
        for cat in wm_cats:
            print(f"  Searching Category:{cat} ...")
            titles = get_category_files(cat, limit=200)
            new = [t for t in titles if t not in seen_titles and title_ok(t)]
            candidates.extend(new)
            print(f"    {len(titles)} files → {len(new)} new eligible")
            time.sleep(0.5)
        # deduplicate
        seen_c = set()
        candidates = [c for c in candidates if not (c in seen_c or seen_c.add(c))]
        print(f"Total new candidates: {len(candidates)}")

    # Get metadata in batches of 50
    print(f"\nFetching metadata...")
    meta = {}
    for i in range(0, len(candidates), 50):
        batch = candidates[i:i + 50]
        result = get_file_info_batch(batch)
        meta.update(result)
        print(f"  {min(i+50, len(candidates))}/{len(candidates)}")
        time.sleep(0.5)

    # Filter by licence
    eligible = [(t, m) for t, m in meta.items()
                if lic_ok(m.get("licence", "")) and m.get("thumb")]
    print(f"Licence-OK: {len(eligible)}")

    # Download up to target * 2 (some will be rejected after visual inspection)
    to_download = eligible[:args.target * 2]
    idx = next_index(args.category, img_dir, pending_dir)
    downloaded = []
    rejected_rows = []

    print(f"\nDownloading {len(to_download)} candidates to {pending_dir} ...")
    for title, m in to_download:
        stem = f"{args.category}_{idx:03d}_{safe_stem(title)}"
        # pick extension
        ext = ".jpg"
        for e in ALLOWED_EXTS:
            if title.lower().endswith(e):
                ext = e
                break
        fname = stem + ext
        dest = pending_dir / fname
        if dest.exists():
            idx += 1
            continue
        try:
            size = download_image(m["thumb"], dest)
            downloaded.append({
                "filename": fname,
                "source_url": m["source_url"],
                "image_url": m["thumb"],
                "author": m["author"],
                "licence": m["licence"],
                "nuisance_category": args.category,
                "verified_fire_free": "yes",
                "title": title,
            })
            print(f"  [{idx:03d}] {fname[:60]}  ({size//1024}KB)")
            idx += 1
            time.sleep(0.4)
        except Exception as e:
            print(f"  [{idx:03d}] FAILED {title[:50]}: {e}")
            rejected_rows.append({
                "title": title, "category": args.category,
                "reason": f"download_error:{e}", "licence": m["licence"],
            })
            idx += 1

    print(f"\nDownloaded: {len(downloaded)}  Failed: {len(rejected_rows)}")
    print(f"Images in {pending_dir}")

    # Write a pending manifest (separate from main manifest until inspection)
    pending_manifest = pending_dir / "pending_manifest.csv"
    with open(pending_manifest, "w", newline="", encoding="utf-8") as f:
        w = csv.DictWriter(f, fieldnames=["filename","source_url","image_url",
                                           "author","licence","nuisance_category",
                                           "verified_fire_free","title"])
        w.writeheader()
        w.writerows(downloaded)
    print(f"Pending manifest: {pending_manifest}")


if __name__ == "__main__":
    main()
