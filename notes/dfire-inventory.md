# D-Fire Dataset Inventory
Generated: 2026-11-23

---

## Status: **OBTAINED AND VERIFIED**

Downloaded from Hugging Face: `Stevebirth/fire-ulm-dfire`  
Archive: `dfire_yolo_20261016.zip` — 3,135,725,922 bytes (≈ 2.92 GiB)  
SHA-256: `a128a072a0b17dc538c4c6660053fa37a5c29bbf6aef1c3b93885127adf51663` — **verified**  
Dataset root on disk: `H:\GitRepos\fire-dt-research\data\dfire\dfire_yolo\`

---

## Download Route Audit

All six mirror families were attempted; results below.

| Route | Outcome |
|---|---|
| **OneDrive flat images+labels** (`1drv.ms/u/…`) | HTTP 403 Forbidden after redirect — requires Microsoft account; not scriptable |
| **OneDrive pre-split train/val/test** (`1drv.ms/f/…`) | HTTP 403 — same; folder-share links require auth |
| **Kaggle CLI** (`sayedgamal99/smoke-fire-detection-yolo`) | `kaggle` v2.2.5 installed; `~/.kaggle/kaggle.json` absent; API returns 401 |
| **Kaggle direct API** (`/api/v1/datasets/download/sayedgamal99/…` and `shubhamkarande13/d-fire`) | HTTP 404 — no credential-free endpoint |
| **GitHub releases** | None; repo contains only README / LICENSE / utils |
| **Zenodo** (`q=D-Fire+fire+smoke`) | No matching record; closest hit (22841226) is an unrelated 12k-image dataset |
| **figshare** | No matching record |
| **HuggingFace `badsaarow/d-fire`** | Public (302 → CDN); contains individual LFS image files + parquet shards; train/test only, no val split — not used |
| **HuggingFace `hanvithSai/gavin-dfire-raw`** | Public (302 → CDN); `train.tar` (2.6 GB) + `test.tar` (640 MB) — train/test only, no val split — not used |
| **HuggingFace `Stevebirth/fire-ulm-dfire`** ✅ | Public; 3.1 GB zip; full train/val/test split; SHA-256 published and verified; CC0-1.0 — **used** |
| **`pedbrgs/Fire-Detection` repo** | References D-Fire back to official OneDrive; no data bundled |
| **ScienceDB FASDD** (doi:10.57760/sciencedb.j00104.00103) | Download URL requires registered account (`username=javayzy@cnic.cn` embedded) — not usable without account |
| **Roboflow Universe** | Returns JS-rendered pages; no key-free programmatic zip export found |

---

## Directory Layout

```
H:\GitRepos\fire-dt-research\data\dfire\
├── dfire_yolo_20261016.zip          ← original archive (keep for re-extraction)
└── dfire_yolo\                      ← dataset root; point all scripts here
    ├── data.yaml                    ← YOLO dataset config
    ├── README.md                    ← provenance card
    ├── file_manifest.json           ← per-file SHA-256 manifest (from mirror)
    ├── train\
    │   ├── images\                  ← 15,499 JPEG files (.jpg)
    │   └── labels\                  ← 15,499 YOLO .txt files (empty = hard negative)
    ├── val\
    │   ├── images\                  ← 1,722 JPEG files (.jpg)
    │   └── labels\                  ← 1,722 YOLO .txt files
    └── test\
        ├── images\                  ← 4,306 JPEG files (.jpg)
        └── labels\                  ← 4,306 YOLO .txt files
```

**File extensions present:** `.jpg` only (images); `.txt` (labels).  
No `.png` files found in this archive.

**YOLO `data.yaml` content:**
```yaml
train: train/images
val: val/images
test: test/images
names:
  0: smoke
  1: fire
```

---

## Class Index Convention

**Confirmed from `data.yaml` and from actual label files:**

| Class ID | Class name |
|---|---|
| **0** | **smoke** |
| **1** | **fire** |

This is the reverse of naive alphabetical order and the reverse of what the D-Fire README table lists classes in (the README lists fire first in prose but does not assign integer IDs). The integer assignment is confirmed by counting boxes and comparing to published figures: class 0 yields 11,865 boxes (matches published smoke count), class 1 yields 14,692 boxes (matches published fire count).

---

## Verified Counts vs Published Figures

Verified by enumerating all files and parsing all label text. Counts are exact.

### By split (on-disk)

| Split | Images | Label files |
|---|---:|---:|
| train | 15,499 | 15,499 |
| val | 1,722 | 1,722 |
| test | 4,306 | 4,306 |
| **Total** | **21,527** | **21,527** |

### Image totals vs published

| Metric | Published | On-disk | Match? |
|---|---:|---:|---|
| Total images | 21,527 | 21,527 | ✅ |
| Hard-negative images (empty label files) | ~9,838 | 9,838 | ✅ |
| Class 0 (smoke) bounding boxes | 11,865 | 11,865 | ✅ |
| Class 1 (fire) bounding boxes | 14,692 | 14,692 | ✅ |

**All published figures match on-disk counts exactly. No discrepancies.**

### Note on "empty" label files
The 9,838 hard-negative images have label files that exist on disk but are **zero bytes** (not files containing whitespace). These are `zblbl` entries: file size = 0. There are no non-zero-length files whose text content is empty.

---

## Integrity Check

| Check | Count |
|---|---|
| Images without a label file | 0 |
| Label files without a matching image | 0 |
| Zero-byte image files | 0 |
| Zero-byte label files (hard negatives) | 9,838 |
| Unreadable images (parse failure, corrupt header) | 0 |

**Dataset is structurally clean. No orphaned files, no corrupt images.**

---

## Image Resolution Distribution

Sampled 200 images at random across all three splits (200 readable, 0 unreadable).

| Stat | Width (px) | Height (px) |
|---|---:|---:|
| Minimum | 198 | 183 |
| Maximum | 3,500 | 2,333 |
| Median | 1,280 | 720 |

Most common resolutions (sample of 200):

| Resolution (W×H) | Count in sample | Approx % |
|---|---:|---:|
| 1280×720 | 92 | 46% |
| 640×360 | 30 | 15% |
| 640×352 | 6 | 3% |
| 480×360 | 6 | 3% |
| 800×450 | 4 | 2% |
| 1920×1080 | 4 | 2% |
| 1024×768 | 3 | 2% |
| 640×480 | 3 | 2% |
| 540×360 | 3 | 2% |
| 198×360 | 2 | 1% |
| (other) | 47 | 24% |

**Dominant resolution is 1280×720** (surveillance-camera 720p), consistent with the dataset's stated origin. The dataset is highly mixed; a YOLO trainer must letterbox/scale to a fixed imgsz. At imgsz=512, images will be downscaled; no upscaling needed for the majority.

---

## Absolute Paths for Scripts

| Item | Absolute path |
|---|---|
| Dataset root | `H:\GitRepos\fire-dt-research\data\dfire\dfire_yolo` |
| YOLO data.yaml | `H:\GitRepos\fire-dt-research\data\dfire\dfire_yolo\data.yaml` |
| Train images | `H:\GitRepos\fire-dt-research\data\dfire\dfire_yolo\train\images` |
| Train labels | `H:\GitRepos\fire-dt-research\data\dfire\dfire_yolo\train\labels` |
| Val images | `H:\GitRepos\fire-dt-research\data\dfire\dfire_yolo\val\images` |
| Val labels | `H:\GitRepos\fire-dt-research\data\dfire\dfire_yolo\val\labels` |
| Test images | `H:\GitRepos\fire-dt-research\data\dfire\dfire_yolo\test\images` |
| Test labels | `H:\GitRepos\fire-dt-research\data\dfire\dfire_yolo\test\labels` |
| Original archive | `H:\GitRepos\fire-dt-research\data\dfire\dfire_yolo_20261016.zip` |

**Use `val\` not `valid\`** — the split folder is named `val`.

---

## Provenance and Licensing Notes

- **Source:** `Stevebirth/fire-ulm-dfire` on Hugging Face — a frozen research copy of the D-Fire dataset preserving the official train/val/test split.
- **License:** CC0 1.0 Universal (public domain dedication) for GAIA-owned images.
- **Third-party images:** Files prefixed `PublicDataset` come from HPWREN (UC San Diego), FESB Wildfire Observers (Croatia), and FireNet. These retain their original terms. Check before commercial use; cite the original providers.
- **Required citation:** Pedro Vinícius Almeida Borges de Venâncio, Adriano Chaves Lisboa, Adriano Vilela Barbosa. "An automatic fire detection system based on deep convolutional neural networks for low-power, resource-constrained devices." *Neural Computing and Applications*, 2022.
- **Mirror note:** The archive README notes two validation images (WEB07541.jpg, WEB07557.jpg) were restored by an upstream loader and are frozen at their current bytes. No other modifications to image or label bytes are claimed.

---

## FASDD Status

FASDD (doi:10.57760/sciencedb.j00104.00103) requires a registered ScienceDB account to download. The API endpoint embeds `username=javayzy@cnic.cn` and returns a fileId-gated URL. **Not obtainable without account registration.** This is noted for follow-up if FASDD is needed.
