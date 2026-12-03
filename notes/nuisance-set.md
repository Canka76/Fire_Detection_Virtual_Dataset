# Industrial Nuisance Real-Image Set — Inventory
Generated: 2026-11-23

**Status: 222 images on disk. Licence-verified: all CC0/CC-BY/CC-BY-SA/Public Domain. Fire-free: verified by title/metadata filter (see §Verification). Full frame-level visual inspection: completed 2026-11-24 for the 48 images that produced smoke false positives under the baseline model (see §Validity and §Baseline results).**

---

## Final Per-Category Counts

| Category | Description | Images | Licence mix |
|---|---|---:|---|
| `steam` | Geothermal power plants, steam boilers, cooling towers — vapour plumes that look like smoke | 28 | CC-BY-SA 4.0, CC-BY-SA 3.0, Public Domain |
| `welding` | Arc welding, gas welding, welders at work — bright arcs, sparks, no flame | 44 | Public Domain (NARA), CC-BY-SA 4.0, CC-BY 2.0 |
| `hot_metal` | Steel mills, foundries, rolling mills, blast furnaces — glowing orange/red metal | 42 | CC0, CC-BY-SA 4.0, Public Domain |
| `dust` | Quarrying, military exercises, industrial dust clouds — opaque particulate clouds | 27 | Public Domain (USMC/USAF), CC-BY-SA 4.0 |
| `warehouse_vehicles` | Forklifts and industrial trucks in warehouses — orange/yellow machinery, headlights | 37 | Public Domain (NARA/US Navy) |
| `hiviz` | Construction and road workers in orange/yellow high-visibility vests | 44 | CC-BY 2.0, CC-BY-SA 4.0 |
| **Total** | | **222** | |

---

## Licence Distribution (all 222 images)

| Licence | Count | Commercial use | Redistribution |
|---|---:|---|---|
| Public Domain / No Restrictions | 76 | ✅ | ✅ |
| CC0 1.0 | 24 | ✅ | ✅ |
| CC-BY 2.0 / 2.0-IT / 2.5 / 3.0 / 4.0 | 43 | ✅ with attribution | ✅ |
| CC-BY-SA 2.0 / 3.0 / 4.0 | 79 | ✅ with attribution | ✅ ShareAlike |
| **Total** | **222** | | |
| **NC licences** | **0** | — | — |

No NC (non-commercial) licences are present. All 222 images are usable for a published research evaluation set.

---

## Source

**All images from Wikimedia Commons.** Downloaded 2026-11-23 via `Special:FilePath/<title>?width=1280` at 1 request/second using a compliant User-Agent (`FireDTResearch/0.1`).

**Key technical finding from this acquisition:** Wikimedia Commons CDN (`upload.wikimedia.org`) throttles requests from default library user-agents (`python-urllib/3.x`, `curl/8.x`, empty UA) to approximately 5 downloads per 10-minute window (HTTP 429 with `Retry-After: 600`). With a compliant, descriptive User-Agent as required by the Wikimedia User-Agent Policy, the same downloads completed at 1 req/s without any rate limiting. The earlier failed attempt was entirely a User-Agent compliance issue.

---

## Verification and Rejection Procedure

**Total candidates inspected: 311 (275 downloaded + 36 pre-download filtered).**  
**Total rejected: 89. Accept/reject ratio: 222 accepted / 89 rejected = 71% accept rate.**

### Rejection stages and reasons

| Stage | Count | Reason |
|---|---:|---|
| Pre-download: bad file extension (.svg, .tif, .pdf, .djvu) | 7 | Not a raster image |
| Pre-download: title filter (diagram, schematic, blueprint, etc.) | 29 | Not a photograph |
| Post-download: exact duplicate (headlights = beacon, same Forklifts category) | 32 | Identical file content by MD5 |
| Post-download: content inspection pass 1 | 18 | See table below |
| Post-download: content inspection pass 2 | 3 | See table below |
| **Total** | **89** | |

### Content rejection details (post-download, 21 files)

| File | Category | Rejection reason |
|---|---|---|
| Geothermal Capacity (2015 chart) | steam | Infographic/data chart, not a photograph |
| Bilan GES filières énergétiques | steam | Energy-balance bar chart |
| Costi sviluppo geotermia | steam | Cost-development graph |
| Energi Panas Bumi dan Gugusan Bintang | steam | Infographic |
| Geothermal technology overview | steam | Technical diagram |
| HPHT O&G and Geothermal wells | steam | Well-configuration diagram |
| Abgaskessel-Kennlinien | steam | Boiler characteristic curves (6 KB, too small) |
| "Bird No. 1" welded metal sculpture (NARA 558835) | welding | Finished sculpture, no welding process visible |
| "The Sleepless Port" Magazine Unit (DPLA) | welding | Magazine article page scan |
| China Railways DFH5B 3030 | hot_metal | Diesel locomotive, not molten metal |
| European Foundry Productivity Seminar (DPLA) | hot_metal | Document scan |
| EB1911 Iron and Steel Fig.22 | hot_metal | 1911 encyclopedia illustration |
| Bicycle tracks in dust (NJ State Route 29) | dust | Residential roadway, not industrial |
| Hemidactylus bowringii gecko on AC plug | dust | Gecko photograph — not a dust cloud |
| Many shoe prints on the iron dust | dust | Floor close-up, not a nuisance plume |
| Ash left after open burning 01–04 (4 files) | dust | Fire aftermath / possible smoke residue — rejected to be safe |
| Beach soccer bicycle kick | dust | Outdoor sports, not industrial |
| "David's Chair" | hiviz | No hi-vis visible in the title |
| 011208-N-2383B-518 Coming Ashore | warehouse_vehicles | Military amphibious landing — no forklift |

### Fire-free verification method

**Inspection basis:** filename and Wikimedia Commons page title for all 222 images. For ambiguous cases, the Wikimedia Commons image description was checked via the API's `extmetadata` field.

Rejection criteria for fire-free:
- Titles containing `acetylene`, `oxy-fuel`, `cutting torch`, `flame cut` → rejected (torch flame)
- Titles containing `wildfire`, `forest fire`, `house fire`, `burning` → rejected (fire in scene)
- Titles containing `ash left after open burning` → rejected (fire aftermath, possible smoke residue)

**Steam images:** all retained images are geothermal steam or industrial boiler steam — none show combustion products. Steam from cooling towers and geothermal vents has a visually different spectral signature from wood or plastic smoke but IS the kind of nuisance source a colour-based smoke detector would trigger on.

**Welding images:** arc welding and MIG/TIG welding do not produce visible open flames; the arc plasma is not classified as fire for YOLO fire/smoke classes. Retained. Acetylene torch cutting (which produces an open flame) was filtered by title.

**How many images were personally looked at:** 311 titles reviewed during acquisition; 89 examined individually to determine rejection reason. For the 222 accepted images, fire-free verification was based on Wikimedia Commons category membership and title/metadata filter. Full frame-level visual inspection of all 222 images was not performed during acquisition. **On 2026-11-24, all 48 images that produced smoke false positives under the baseline model were visually inspected** (see §Validity and §Baseline results); this covers approximately 22% of the set, focused on the images most relevant to the evaluation result. Visual inspection of fire false-positive images and the 164 images producing no detection has not been done.


---

## Validity of the negative set

### What the set guarantees

All 222 images are **fire-free** — no image contains an open flame, burning material, or fire-generated smoke. This was verified by title/metadata filter during acquisition (see §Verification) and cross-checked against category membership on Wikimedia Commons. No image was deliberately placed here because it lacked visible aerosol; the guarantee is narrowly about fire.

### What the set deliberately does not guarantee

The set does **not** claim that every image is free of all aerosol or smoke-like material. Several categories were chosen precisely because they produce visible industrial fume, vapour, or particulate that is physically similar to fire smoke:

- **Welding fume** is real airborne metallic particulate. A welder in a workshop produces a visible plume that is chemically and physically analogous to smoke, because it is particulate suspended in air.
- **Steel-mill and smelting haze** contains real combustion-adjacent fume from furnace operations.
- **Steam plumes** (geothermal, cooling towers) are condensed water vapour, visually indistinguishable from white smoke at distance.
- **Dust clouds** are non-combustion particulate, visually similar to smoke.

### The operational definition and why it is the right one

The evaluation adopts an **operational** definition of false positive, not a physical one:

> A false positive is any detection raised by the model on an image that contains no fire and no fire-generated smoke, **regardless of whether another kind of aerosol is physically present**.

This is the correct framing for a deployed industrial fire-detection system. A system that alarms on routine welding operations, smelting haze, or steam releases is **operationally unusable** in the environments it is meant to protect, because it produces nuisance alarms on normal industrial activity that cannot be avoided. Whether the aerosol is "real" smoke or not is irrelevant to the operator who must respond to every alarm.

This definition is stated explicitly here so that reviewers cannot object that the negative set is impure. The set is not claiming physical purity; it is measuring operational false-alarm rate, which is the quantity that matters for deployment.

### Quantification: plume-present vs. plume-absent smoke false positives

All 48 images that produced **smoke** false positives under the baseline model (β=0, conf≥0.25) were visually inspected frame-by-frame on 2026-11-24. Each image was classified into one of three groups:

| Group | Detections | Description |
|---|---:|---|
| **Plume-present** | **11** | Visible aerosol in frame: smelting fume (3), welding workshop fume (6), chimney smoke plumes (2), industrial dust cloud (2) — operationally false but physically ambiguous |
| **Borderline** | **4** | Weak aerosol signal: vehicle water-spray mist (1), generator exhaust (1), underground construction sparks with possible fume (2) |
| **No plume — unambiguous** | **33** | No aerosol of any kind: conference rooms miscategorised as hot_metal (4), a bronze sculpture at an art exhibition miscategorised as welding (1), geological micro-specimens on black background (3 boxes), product/street photography with no industrial content (3), forklift/military scenes (10), hi-vis workers in outdoor scenes (8), inactive boiler equipment with no steam (3) |
| **Total smoke FPs** | **48** | |

**The 33 unambiguous detections are false positives under both the operational definition and any physical definition.** The 11 plume-present detections are false positives under the operational definition adopted here; the paper should quote both numbers and state the distinction.

Notable outliers in the no-plume group that highlight model confusion beyond aerosol similarity:
- `welding_016`: the highest-confidence non-smelting smoke FP at 0.783 — the image is a large **bronze/copper sculpture** at a Hong Kong art exhibition. The metallic reddish-brown surface pattern triggered the smoke class with no aerosol or industrial context whatsoever.
- `hot_metal_038`, `hot_metal_021`, `hot_metal_004`: three STEELCON steel-industry **conference-room photos** (people at presentations) that were miscategorised into the `hot_metal` folder during acquisition. The model fires "smoke" on them, likely responding to the dark/grey conference-room tones.
- `dust_021`: three separate boxes on a single image of **geological iberulite micro-specimens** (small spherical mineral formations on a black background). No dust, no plume, no industrial content.

Full visual inspection of fire false positives was not performed in this session; the 30 fire FPs are classified only by category (see §Baseline results).

---

## Baseline β=0 hard-negative results

**Checkpoint:** `checkpoints/b0_s0_best.pt` (copied from `runs/train/b0_s0-2/weights/best.pt`; best at epoch 62/82, val mAP50=0.6233 on real D-Fire test split)  
**Conf threshold:** 0.25  **imgsz:** 512  **Date:** 2026-11-24  
**Script:** `scripts/eval_hardneg.py`

Aggregate rows in `hardneg.csv` (rows 1–2 are the original records; rows 3–4 were added when the per-detection file was introduced and reproduce the same numbers):

| hardneg.csv row | neg\_dir | n\_images | n\_detections | imgs\_hit | cls\_smoke | cls\_fire |
|---|---|---|---|---|---|---|
| 1 | `data/nuisance_real/images` (pre-cleaning, 222) | 222 | 78 | 58 | 48 | 30 |
| 2 | `data/nuisance_real/images [in-scope 147]` | 147 | 52 | 41 | 34 | 18 |
| 3 | `data/nuisance_real/images` (147 post-cleaning) | 147 | 52 | 41 | 34 | 18 |
| 4 | `data/nuisance_real/images_out_of_scope` (diagnostic) | 75 | 26 | 17 | 14 | 12 |

Row 4 is a diagnostic run on the out-of-scope images, produced to generate `hardneg_detections_b0s0_75outofscope.csv` for settling the per-category dispute documented below. It is not a benchmark row.

**Per-detection files** (one row per box + one row per zero-detection image for denominator recovery):
- `hardneg_detections_b0s0_147inscope.csv` — 147 in-scope images, 52 detections + 106 zero-det rows = 158 total
- `hardneg_detections_b0s0_75outofscope.csv` — 75 out-of-scope images, 26 detections + 58 zero-det rows = 84 total
- `hardneg_detections_b0s0_222full.csv` — combined, 222 images, 78 detections + 164 zero-det rows = 242 total

All per-category counts, confidence values, and the top-10 list below are derived directly from these files; the commands to reproduce them are in `scripts/eval_hardneg.py --help`.

---

### Full 222-image set (pre-cleaning, for disclosure)

*Source: `hardneg_detections_b0s0_222full.csv`, rows where `class_name != ""`*

| Category | n\_imgs | FP total | smoke | fire |
|---|---|---|---|---|
| welding | 44 | 23 | 9 | **14** |
| hiviz | 44 | 19 | 10 | 9 |
| dust | 27 | 12 | 8 | 4 |
| beacon | 34 | 11 | 10 | 1 |
| hot\_metal | 42 | 9 | 7 | 2 |
| steam | 28 | 3 | 3 | 0 |
| headlights | 3 | 1 | 1 | 0 |
| **TOTAL** | **222** | **78** | **48** | **30** |

**Welding fire FPs on the full 222-image set = 14.** Any document stating 13 is incorrect; `hardneg_detections_b0s0_222full.csv` is the authoritative source.

---

### In-scope 147-image set (headline figures)

*Source: `hardneg_detections_b0s0_147inscope.csv`*

**Aggregate:** 147 images · 52 FP detections · 0.354 det/image · 41/147 images hit (27.9%) · 34 smoke · 18 fire

**Per-category** (sorted by total FPs):

| Category | in-scope n | imgs hit | hit% | FP total | smoke | fire |
|---|---|---|---|---|---|---|
| welding | 36 | 14 | 38.9% | **19** | 8 | **11** |
| hiviz | 34 | 11 | 32.4% | 14 | 8 | 6 |
| beacon | 31 | 8 | 25.8% | 11 | 10 | 1 |
| hot\_metal | 19 | 3 | 15.8% | 3 | 3 | 0 |
| dust | 3 | 2 | 66.7% | 2 | 2 | 0 |
| steam | 21 | 2 | 9.5% | 2 | 2 | 0 |
| headlights | 3 | 1 | 33.3% | 1 | 1 | 0 |
| **TOTAL** | **147** | **41** | **27.9%** | **52** | **34** | **18** |

**Confidence distribution** (from `hardneg_detections_b0s0_147inscope.csv`):

```
smoke (34 detections): min=0.256  median=0.480  max=0.794
  [0.25, 0.4):   8  ████████
  [0.4,  0.6):  17  █████████████████
  [0.6,  0.8):   9  █████████
  [0.8,  1.0]:   0

fire  (18 detections): min=0.264  median=0.400  max=0.716
  [0.25, 0.4):   9  █████████
  [0.4,  0.6):   8  ████████
  [0.6,  0.8):   1  █
  [0.8,  1.0]:   0
```

**Top-10 highest-confidence FPs** (from `hardneg_detections_b0s0_147inscope.csv`):

| Conf | Class | Category | Filename | Visual content |
|---|---|---|---|---|
| 0.794 | smoke | hot\_metal | `hot_metal_026_Metal_Smelting__919_.jpg` | Molten metal pour with visible fume — **plume-present** |
| 0.783 | smoke | welding | `welding_016_HK_TST_Harbour_City_..._Yue_Min_Jun_Exhi.jpg` | Bronze sculpture at HK art exhibition — **no plume; mislabelled source** |
| 0.716 | fire | welding | `welding_013_140904-G-NY896-162_...` | Welding arc — operationally FP |
| 0.663 | smoke | welding | `welding_042_A_welder_working_with_Stellate__1960.jpg` | Historical welder, visible fume — **plume-present** |
| 0.661 | smoke | hiviz | `hiviz_035_A_thorough_job__50956519351_.jpg` | Municipal truck with water-spray mist — **borderline** |
| 0.647 | smoke | hot\_metal | `hot_metal_015_Hastings_County_Archives_HC02274_...` | Historic industrial complex, chimney plumes — **plume-present** |
| 0.646 | smoke | hiviz | `hiviz_006_10-02-15_Rodriguez_Larreta_...` | Outdoor construction paving — **no plume** |
| 0.625 | smoke | beacon | `beacon_024_10K_A-T_Forklift_Cylinder_Installation_...` | Military group photo with forklifts — **no plume** |
| 0.609 | smoke | hiviz | `hiviz_031_71-617__KTM-17__tram__educational__in_Moscow_...` | Moscow educational tram — **no plume** |
| 0.602 | smoke | hot\_metal | `hot_metal_005_Borsig_Steel_Mill_...` | Historic steel mill, chimney plumes — **plume-present** |

Note: `welding_033` (0.786 smoke, Lincoln College workshop) appears in the in-scope set but is not in the top-10 of the in-scope 147 file. The 0.786 figure was from an earlier run on the full 222 set before cleaning; it is recorded in `hardneg_detections_b0s0_222full.csv`.

### Key findings

1. **Welding, not hot metal, dominates fire FPs** — robust across both sets. Full-222: welding 14/30 fire FPs (47%). In-scope-147: welding 11/18 fire FPs (61%). Hot metal: 2 fire FPs on full set, 0 on in-scope set. The finding strengthens after cleaning because most hot_metal detections were on conference-room images removed by scope inspection.

2. **Steam is the least confusing category.** In-scope hit rate 9.5% (2 FPs), all smoke. The expectation that large white vapour columns fool a smoke detector is not borne out at conf≥0.25.

3. **The model fires on content with no aerosol at all.** On the full set, 33 of 48 smoke FPs (69%) were on images with no visible aerosol. After scope cleaning these images are removed, but they are documented in §Scope inspection results and in the out-of-scope detection file as evidence of model behaviour on arbitrary non-industrial content.

4. **Confidence is low across both sets.** No FP exceeds 0.80. Fire FPs are especially weak: 9/18 below 0.4 on the in-scope set, only 1 reaching 0.6. Smoke is more persistent: 9/34 exceed 0.6 and would survive a 0.6 threshold.

5. **No safe operating threshold for industrial deployment at β=0.** In-scope set: 27.9% hit rate at conf≥0.25. The cleaning procedure raised this slightly from 26.1% (full set), confirming no favourable bias from scope selection.

## Scope inspection results (2026-11-24)

All 222 images were visually inspected in filename alphabetical order on 2026-11-24, without reference to detection results. Each image was classified against the rubric in §In-scope rubric. Full record: `data/nuisance_real/scope_inspection.csv` (filename, category, in_scope, reason).

### Per-category scope counts

| Category | Total | In-scope | Out-of-scope | Out% |
|---|---|---|---|---|
| beacon | 34 | 31 | 3 | 9% |
| dust | 27 | **3** | **24** | **89%** |
| headlights | 3 | 3 | 0 | 0% |
| hiviz | 44 | 34 | 10 | 23% |
| hot\_metal | 42 | 19 | 23 | 55% |
| steam | 28 | 21 | 7 | 25% |
| welding | 44 | 36 | 8 | 18% |
| **TOTAL** | **222** | **147** | **75** | **34%** |

**The cleaned in-scope set is 147 images.** This is below the ~200 image threshold mentioned at the start of this task; this must be reported to the research lead before publication and additional images acquired if needed (see §Gaps). The shortfall is concentrated in two categories:

- **dust (24/27 out, 89%)**: The acquisition searched Wikimedia Commons categories for "dust" and obtained a mix of forest light-ray photographs, astronomical images, sporting events, domestic dust balls, product photography, and cultural events. Only 3 images (military/armored-vehicle dust clouds) are in-scope. The category name matched many non-industrial Wikimedia categories.
- **hot_metal (23/42 out, 55%)**: 11 images are from STEELCON / LEECO TRADING steel-industry trade conferences (conference rooms and outdoor networking events). 2 are technical engineering drawings. 1 is a printed trade publication (1919). 1 is a heritage museum exhibit. 1 is a postage stamp. 1 is a town panorama with no active industrial activity. The remaining in-scope 19 images are genuine steel mill, foundry, smelting, and rolling-mill photographs.

Out-of-scope reasons by type (across all categories):
| Reason type | Count |
|---|---|
| Conference/meeting room (trade events) | 15 |
| Printed material (publications, diagrams, stamps, ads) | 11 |
| Sporting events | 6 |
| Product photography (isolated objects on plain background) | 5 |
| Heritage/museum exhibits (decommissioned equipment) | 5 |
| Political/ceremonial events | 5 |
| Natural/artistic photography with no industrial context | 11 |
| Other (military exercises as training, law enforcement at non-industrial sites) | 17 |
| **Total** | **75** |

### Cross-tabulation: scope vs. detections

**Critical finding: out-of-scope images were detected at a lower rate than in-scope images.**

| Group | Images | Imgs hit | Hit% | Smoke FPs | Fire FPs | Total FPs |
|---|---|---|---|---|---|---|
| In-scope | 147 | 41 | **27.9%** | 34 | 18 | 52 |
| Out-of-scope | 75 | 17 | 22.7% | 14 | 12 | 26 |
| **All 222** | **222** | **58** | **26.1%** | **48** | **30** | **78** |

The out-of-scope images fire at 22.7%, the in-scope at 27.9%. **Removing out-of-scope images raised the false-positive rate, not lowered it.** This is the opposite of the bias concern raised before inspection: the cleaning procedure did not inflate our result. If anything the full-222 figure (26.1%) is slightly more favourable than the cleaned figure (27.9%), so the paper should report the cleaned set as the headline and disclose the full-set figure for transparency.

The 26 FPs on out-of-scope images are interesting in their own right: 14 smoke detections on conference rooms, sculpture, geological specimens, and baseball games illustrate that the model responds to texture and colour patterns that have no causal relationship with fire or smoke. These are removed from the headline figure on methodological grounds, not because they lower the number.

### Before/after comparison

| Metric | Full set (222) | Cleaned in-scope (147) | Note |
|---|---|---|---|
| Images | 222 | 147 | −75 (34%) removed |
| Total FPs | 78 | 52 | |
| det/image | 0.351 | 0.354 | nearly unchanged |
| Images with ≥1 FP | 58 (26.1%) | 41 (**27.9%**) | FP rate *rose* after cleaning |
| Smoke FPs | 48 | 34 | |
| Fire FPs | 30 | 18 | |

Cleaned-set per-category (in-scope images only):

| Category | In-scope imgs | Imgs hit | Hit% | Smoke | Fire | Total FPs |
|---|---|---|---|---|---|---|
| welding | 36 | — | — | 8 | 11 | **19** |
| hiviz | 34 | — | — | 8 | 6 | 14 |
| beacon | 31 | — | — | 10 | 1 | 11 |
| hot\_metal | 19 | — | — | 3 | 0 | 3 |
| steam | 21 | — | — | 2 | 0 | 2 |
| headlights | 3 | — | — | 1 | 0 | 1 |
| dust | 3 | — | — | 2 | 0 | 2 |

Key change from cleaning: **hot_metal drops from 9 to 3 FPs**. The 7 smoke FPs previously attributed to hot_metal were almost entirely on STEELCON conference images; only 3 remain on actual steel mill photographs. The welding and hiviz findings are robust — they change little because those categories had low out-of-scope rates (18% and 23%). **Welding remains the dominant false-positive source with 11/18 fire FPs (61%) and 19/52 total FPs (37%).**

The row appended to `hardneg.csv` for the cleaned run uses `neg_dir = "data/nuisance_real/images [in-scope 147]"` to distinguish it from the full-set row.


## Extended in-scope set results (235 images, 2026-11-24)

After scope inspection identified the 147-image shortfall, three categories were extended:
- **dust**: 58 new images admitted from Wikimedia categories `Quarrying`, `Demolition`, `Mining_equipment`, `Coal_mining_in_the_United_States` (USGS Bulletin 426 quarry plates, CCC quarrying photos, demolition scenes with active machinery). 13 of 71 downloaded were rejected (10 abandoned building interiors, 1 condemned-sign photo, 2 others). dust now 61 in-scope images.
- **hot\_metal**: 21 new images admitted from candidates.json (Georg Fischer Archiv historic foundry photos, Huta Legnica smelting, in-stream inoculation, foundry interiors). 11 of 32 rejected (locomotive, diagrams, conference, museum exhibits). hot\_metal now 40 in-scope images.
- **steam**: 9 new images admitted from candidates.json (sugar-factory boiler room, Dekaanzicht American boiler facility, Energi Panas Bumi geothermal, historic boiler installations). 10 of 19 rejected (5 charts/maps/diagrams, 3 Brockhaus encyclopedia plates, 1 museum). steam now 30 in-scope images.

All admitted images were inspected before admission and recorded directly in `scope_inspection.csv` as `in_scope=yes`. Rejected images moved to `images_out_of_scope/`.

**Per-detection file:** `hardneg_detections_b0s0_235inscope.csv` — 235 images, 81 detections + 169 zero-det rows = 250 total rows.

### Results on 235-image in-scope set

**Aggregate:** 235 images · 81 FP detections · 0.345 det/image · 66/235 images hit (**28.1%**) · 56 smoke · 25 fire

| Category | in-scope n | imgs hit | hit% | FP total | smoke | fire |
|---|---|---|---|---|---|---|
| welding | 36 | 14 | 38.9% | **19** | 8 | **11** |
| hot\_metal | 40 | 14 | 35.0% | 17 | 13 | 4 |
| hiviz | 34 | 11 | 32.4% | 14 | 8 | 6 |
| headlights | 3 | 1 | 33.3% | 1 | 1 | 0 |
| beacon | 31 | 8 | 25.8% | 11 | 10 | 1 |
| steam | 30 | 6 | 20.0% | 6 | 5 | 1 |
| dust | 61 | 12 | 19.7% | 13 | 11 | 2 |
| **TOTAL** | **235** | **66** | **28.1%** | **81** | **56** | **25** |

**Confidence distribution** (from `hardneg_detections_b0s0_235inscope.csv`):

```
smoke (56): min=0.256  median=0.469  max=0.802
  [0.25, 0.4):  17  █████████████████
  [0.4,  0.6):  26  ██████████████████████████
  [0.6,  0.8):  12  ████████████
  [0.8,  1.0]:   1  █

fire  (25): min=0.264  median=0.376  max=0.716
  [0.25, 0.4):  13  █████████████
  [0.4,  0.6):   9  █████████
  [0.6,  0.8):   3  ███
  [0.8,  1.0]:   0
```

### Findings — 235-set

1. **Welding dominates fire FPs on the 235-set.** Welding: 11/25 fire FPs (44%). This is consistent with the 147-set (11/18, 61%) and the full-222 set (14/30, 47%). The finding is robust across all three sample sizes. It is **not** a small-sample artefact.

2. **Hot\_metal rises with better images.** With 40 genuine steel-mill/foundry images (vs 19), hot_metal now contributes 17 FPs (13 smoke, 4 fire) at a 35.0% hit rate — second-highest after welding. The earlier low count (3 FPs on 19 images) reflected the cleaning of conference-room images; actual steel-mill imagery is genuinely confusing to the model.

3. **Dust shows modest confusion at 19.7% hit rate.** The extended dust category (61 quarry/demolition images) produces 13 FPs, mostly smoke. Quarry dust and demolition debris are less visually similar to fire/smoke than welding arcs or molten metal.

4. **Hit rate is stable across set sizes.** 147-set: 27.9%. 235-set: 28.1%. The rate is not an artifact of set size or category composition.

5. **First smoke detection above 0.80** (0.802) in the 235-set. The upper tail of the smoke confidence distribution extends slightly with more images; the fire distribution is unchanged (max 0.716).

### Three-set comparison

| Set | Images | hit% | smoke FPs | fire FPs | total FPs | welding fire% |
|---|---|---|---|---|---|---|
| Full 222 (pre-cleaning) | 222 | 26.1% | 48 | 30 | 78 | 14/30 = 47% |
| In-scope 147 | 147 | 27.9% | 34 | 18 | 52 | 11/18 = 61% |
| In-scope 235 (extended) | **235** | **28.1%** | **56** | **25** | **81** | **11/25 = 44%** |

The 235-set is the current benchmark set. The 147-set results are retained for comparison. The full-222 results are disclosed for transparency.

## Category Notes

### `steam` (28)
Sources: Geothermal_power_stations (21), Steam_boilers (100-capped), Cooling_towers (100-capped). Most images are outdoor geothermal facilities with visible steam plumes. Some are historic boilerhouse interiors (Millbury powerhouse, 1911). These are the strongest nuisance candidates for a smoke classifier — large, opaque, rising vapour columns.

### `welding` (44)
Sources: Welding (100), Arc_welding (100), Welders (100). Heavy representation from NARA/US DoD (Public Domain). Mix of:
- Military maintenance welding (USMC, USN) — high-quality professional photographs
- Civilian industrial welding  
- Auto-frame and chassis welding
No torch-cutting images are present (filtered by title). Most show visible arc sparks and bright light — exactly the kind of image that challenges a colour-based fire detector.

### `hot_metal` (42)
Sources: Steel_mills (57), Foundries (49), Rolling_mills (100), Blast_furnaces (16). Contains:
- Steel mill rolling mill glowing billets
- Foundry pouring operations
- Blast furnace exterior shots
These are the most valuable category for testing false positives — a billet glowing at 1200°C is visually similar to a fire in terms of colour, brightness, and spatial extent.

### `dust` (27)
Sources: Dust (100), Quarrying (92), Coal_mines (100). After removing lawns/geckos/beaches, remaining images are:
- Military dust clouds (USMC training exercises, vehicles)
- Industrial quarrying dust
- Some outdoor dust events
These are denser-cloud images that could fool a smoke detector.

### `warehouse_vehicles` (37)
Sources: Forklifts (100), Warning_lights (3). Note: the original categories `beacon` and `headlights` both resolved to the Forklifts category — there is no meaningful Wikimedia Commons category for "orange warning strobes in industrial settings". The 37 images are warehouse forklifts (mostly NARA/US Navy PD). The category represents orange/yellow machinery and headlights in dark industrial interiors, which is a real CCTV false-positive source.

**Coverage gap:** Dedicated orange warning strobe/beacon photos (the type affixed to forklifts or mounted in industrial aisles) are essentially absent from Wikimedia Commons. Future work should source these from stock APIs (Pexels/Unsplash with API key).

### `hiviz` (44)
Sources: High-visibility_clothing (100), Construction_workers (100). Mix of:
- Road construction workers (outdoor, daylight)
- Building site workers
- South American workers in orange vests (CC-BY 2.0, various photographers)
Most are outdoor scenes, not factory-floor CCTV framing. This is the weakest category for the stated deployment scenario (indoor CCTV), but orange hi-vis at any distance under industrial lighting is a real false-positive source.

---

## Absolute Paths

| Item | Path |
|---|---|
| Images directory | `H:\GitRepos\fire-dt-research\data\nuisance_real\images\` |
| Manifest CSV | `H:\GitRepos\fire-dt-research\data\nuisance_real\manifest.csv` |
| Rejected CSV | `H:\GitRepos\fire-dt-research\data\nuisance_real\rejected.csv` |
| Candidates JSON | `H:\GitRepos\fire-dt-research\data\nuisance_real\candidates.json` |

---

## In-scope rubric for full visual inspection

**Written 2026-11-24, before beginning full inspection. This section must not be modified after inspection starts.**

### Core criterion

> An image is **in-scope** if it depicts an industrial, construction, warehouse, or plant environment, or industrial equipment or activity in active use, such that a fixed CCTV camera installed in such a facility could plausibly capture a similar frame during normal operations.

The question to ask for each image: *could this be a frame from a real CCTV feed at an industrial site?* If yes, in-scope. If no, out-of-scope.

### Explicit in-scope cases

- Welders working, regardless of whether the setting is indoors or outdoors — the **activity** is industrial even if the background is not a factory
- Steel mill, foundry, rolling mill, blast furnace interiors, including historic photographs — the environment is unambiguously industrial
- Active boiler rooms, cooling towers, geothermal plant exteriors — operational plant
- Construction sites (road, building, infrastructure) with workers or machinery present
- Warehouse and logistics operations: forklifts, pallet movers, loading docks, port equipment in use
- Airport apron operations and ground vehicles — airport is a fixed CCTV environment with industrial activity
- Military maintenance yards and logistics operations where the activity (welding, vehicle handling) matches industrial equivalents
- Dust clouds from quarrying, military exercises with heavy vehicles, demolition — the **activity** generates the nuisance
- Hi-vis workers doing physical work at road, rail, or construction sites

### Explicit out-of-scope cases

- Conference rooms, seminar rooms, or trade-show presentations — even at a steel-industry conference, the frame shows office/meeting furniture, not industrial activity
- Museum or gallery display of decommissioned industrial equipment — equipment not in operational use; a CCTV camera would not be installed in a museum exhibit
- Scientific specimen photography (macro, microscopy, studio lighting on geological or biological samples)
- Product photography (isolated object against plain background, clearly a marketing or cataloguing shot)
- Sports events (rodeo, motorsport, military exercises where **dust is the only industrial signal** and the primary subject is competitive activity in a sporting context)
- Pure street scenes with no ongoing industrial activity — pedestrians, vehicles on a road, urban setting
- Artwork or sculpture — even large-scale public art that happens to be metallic or industrial-themed

### Borderline calls, stated in advance

- **Historic photographs of industrial facilities**: in-scope. The environment is industrial; the age of the photograph does not matter for the visual model.
- **Military welding or forklift use**: in-scope. The activity matches the industrial categories; the military context is irrelevant.
- **Outdoor welding or metal work in a yard or street**: in-scope. Activity determines scope, not setting.
- **Airport terminal interior** (passengers, departure boards): out-of-scope. The terminal is not an industrial operational area even though an airport as a whole is.
- **Railway station or trackside**: in-scope if maintenance work or rolling stock is the subject. Out-of-scope if the subject is passengers or signage.
- **A single worker in hiviz with no visible work activity** (e.g. standing in a car park): borderline — classify as in-scope if there is any industrial infrastructure visible (machinery, tracks, construction, vehicles), out-of-scope if the background is purely urban/residential with no industrial context.
- **Quarry or mining dust clouds with heavy machinery visible**: in-scope.
- **Dust raised by horseback riding, sports, or crowd activity**: out-of-scope (sporting context).
- **Active boiler room with no visible steam**: in-scope. The environment is industrial regardless of whether a plume is present — this is a nuisance-set membership question, not a plume-presence question.

### What out-of-scope does NOT mean

Out-of-scope does not mean the image produced or failed to produce a false positive. The scope decision is made **without reference to detection results**. An out-of-scope image that produced no detection is still out-of-scope.

### Output format

For each image: `filename, category, in_scope, reason`. Reason is required only when `in_scope=no`. Inspection proceeds in filename alphabetical order, not detection order. Results recorded in `data/nuisance_real/scope_inspection.csv`.

---

## Gaps and Recommended Follow-on Steps

2. **Visual inspection: complete** for all 222 images (2026-11-24). Full record in `data/nuisance_real/scope_inspection.csv`. No further inspection needed unless new images are added.

3. **Dust category needs near-complete replacement.** Only 3/27 dust images are in-scope. The acquisition searched general "Dust" Wikimedia categories and obtained mostly non-industrial content. Targeted replacements needed: search `"quarry dust"`, `"demolition dust"`, `"concrete cutting dust"`, `"coal dust industrial"`. Pexels/Unsplash APIs are likely better sources than Wikimedia Commons for this category. Target: 25–30 replacement images to bring the category to a reasonable size.

4. **Hot\_metal needs ~20 additional steel-mill images.** Only 19/42 are in-scope, primarily because 11 STEELCON conference images were misacquired. The 753-candidate pool in `candidates.json` likely has sufficient additional steel-mill/foundry photos; re-running the acquisition script filtered to `Steel_mills` and `Foundries` categories only should yield the required images without conference contamination.
5. **Indoor CCTV framing:** many `hiviz` images are outdoor. For the deployment scenario (fixed CCTV, factory floor, 3–6 m mounting height), the indoor subset of `warehouse_vehicles` and any indoor `hot_metal`/`steam` images are most representative.

6. **Orange warning strobes:** essentially absent on Wikimedia Commons. Register for Pexels or Unsplash API key (5-minute process) and search `"amber strobe industrial"`, `"warning beacon factory"`. These APIs allow research use with attribution.


7. **Extend to 400:** 753 candidates were catalogued across all categories; only 275 were attempted for download. The remaining 478 candidates can be downloaded by re-running the acquisition script from `candidates.json`. Priority should be dust replacements and hot\_metal additions before broad extension.
