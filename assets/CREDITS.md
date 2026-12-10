# Asset Credits
Generated: 2026-11-23. Sections 1–5 are CC0, verified at time of download.
Section 6 is a Unity Asset Store pack under the Asset Store Standard EULA, not
CC0 — it is not redistributed through this repository.

---

## 1 · Unity Labs VFX Flipbook Sheets

**Source:** Unity Labs Paris, via `unity3d.com/files/labs/downloads/vfx/assets01/`  
**Author:** Unity Labs Paris (Houdini-authored simulations)  
**Licence:** CC0 1.0 Universal — https://creativecommons.org/publicdomain/zero/1.0/  
**Blog post:** https://unity.com/blog/engine-platform/free-vfx-image-sequences-flipbooks  
**Direct base URL:** `https://unity3d.com/files/labs/downloads/vfx/assets01/`  
**Retrieved:** 2026-11-23  

### How to use in Shuriken
In the Particle System's **Texture Sheet Animation** module:
- Set **Tiles X** and **Tiles Y** to the grid values listed below.
- Use the TGA file (not EXR) unless your Unity version and project support HDR EXR imports.
- **Fire sheets:** prefer Flame02 or Flame03 for plume fire; FireBall01/02 for ignition events.
- **Smoke sheets:** WispySmoke01–03 for billowing column smoke; DiscSmoke01 for rising disc-puff smoke.

### Downloaded files

| File | Path | Pixel dimensions | Tile grid (X×Y) | Frames | Format | Size |
|---|---|---|---|---|---|---|
| Flame02 | `unity-labs-flipbooks/Flame02/Flame02_16x4.tga` | 2048×1024 | 16×4 | 64 | TGA (also EXR) | 8.0 MB |
| Flame03 | `unity-labs-flipbooks/Flame03/Flame03_16x4.tga` | 1024×512 | 16×4 | 64 | TGA (also EXR+temp) | 2.0 MB |
| FireBall01 | `unity-labs-flipbooks/FireBall01/FireBall01_8x8.tga` | 1024×1024 | 8×8 | 64 | TGA (also EXR+temp) | 3.0 MB |
| FireBall02 | `unity-labs-flipbooks/FireBall02/FireBall02_8x8.tga` | 1024×1024 | 8×8 | 64 | TGA (also EXR+temp) | 3.0 MB |
| WispySmoke01 | `unity-labs-flipbooks/WispySmoke01/WispySmoke01_8x8.tga` | 1024×1024 | 8×8 | 64 | TGA (also EXR) | 4.0 MB |
| WispySmoke02 | `unity-labs-flipbooks/WispySmoke02/WispySmoke02_8x8.tga` | 1024×1024 | 8×8 | 64 | TGA (also EXR) | 4.0 MB |
| WispySmoke03 | `unity-labs-flipbooks/WispySmoke03/WispySmoke03_8x8.tga` | 1024×1024 | 8×8 | 64 | TGA (also EXR) | 4.0 MB |
| DiscSmoke01 | `unity-labs-flipbooks/DiscSmoke01/DiscSmoke01_16x4.tga` | 2048×1024 | 16×4 | 64 | TGA (also EXR) | 8.0 MB |

**Note on temperature variants:** FireBall01/02 and Flame03 include an additional `*-temperature_*.exr` file (heat-map / temperature channel). The plain TGA is the colour/alpha sheet used for visible rendering; the temperature EXR is for shader-based thermal effects. Use the plain TGA for Shuriken billboards.

**Note on EXR support:** EXR flipbooks require Unity 5.5 or newer and the VFX Toolbox Image Sequencer for import. TGA files work in all Unity versions without special tooling.

---

## 2 · Poly Haven — HDRIs

**Source:** Poly Haven — https://polyhaven.com/  
**Licence:** CC0 1.0 Universal — https://polyhaven.com/license  
**Retrieved:** 2026-11-23  
**Resolution:** 2k HDR (`.hdr` format, compatible with Unity's skybox/HDRI baker)

| File | Path | Authors | URL |
|---|---|---|---|
| Empty Warehouse 01 | `polyhaven/hdri/empty_warehouse_01_2k.hdr` | Sergej Majboroda | https://polyhaven.com/a/empty_warehouse_01 |
| Hangar Interior | `polyhaven/hdri/hangar_interior_2k.hdr` | Dimitrios Savva (photo), Jarod Guest (processing) | https://polyhaven.com/a/hangar_interior |
| Machine Shop 01 | `polyhaven/hdri/machine_shop_01_2k.hdr` | Sergej Majboroda | https://polyhaven.com/a/machine_shop_01 |
| Industrial Workshop Foundry | `polyhaven/hdri/industrial_workshop_foundry_2k.hdr` | Dimitrios Savva (photo), Jarod Guest (processing) | https://polyhaven.com/a/industrial_workshop_foundry |

---

## 3 · Poly Haven — Textures

**Source:** Poly Haven — https://polyhaven.com/  
**Licence:** CC0 1.0 Universal — https://polyhaven.com/license  
**Retrieved:** 2026-11-23  
**Resolution:** 2k JPG, 4 maps per set: Diffuse (`_diff`), Normal GL (`_nor_gl`), ARM/ORM (`_arm`), Displacement (`_disp`)  
**ARM map convention:** R=Ambient Occlusion, G=Roughness, B=Metalness (Unity URP/HDRP Mask Map channel order differs — remap in importer)

| Slug | Display name | Authors | URL | Use in scene |
|---|---|---|---|---|
| `concrete_floor_worn_001` | Concrete Floor Worn 001 | Dimitrios Savva (photo), Rico Cilliers (processing) | https://polyhaven.com/a/concrete_floor_worn_001 | Main factory floor |
| `rusty_metal_02` | Rusty Metal 02 | Rob Tuytel | https://polyhaven.com/a/rusty_metal_02 | Walls, beams, structural steel |
| `rusty_metal_grid` | Rusty Metal Grid | Amal Kumar | https://polyhaven.com/a/rusty_metal_grid | Mezzanine grating, walkways |
| `rusty_metal_sheet` | Rusty Metal Sheet | Amal Kumar | https://polyhaven.com/a/rusty_metal_sheet | Corrugated wall cladding |
| `metal_plate` | Metal Plate | Rob Tuytel | https://polyhaven.com/a/metal_plate | General metal surfaces |
| `concrete_wall_006` | Concrete Wall 006 | Dario Barresi (processing), Charlotte Baglioni (photo) | https://polyhaven.com/a/concrete_wall_006 | Interior concrete walls |
| `gravel` | Gravel | Dimitrios Savva | https://polyhaven.com/a/gravel | Floor areas / exterior ground |
| `worn_concrete_floor` | Worn Concrete Floor | Dimitrios Savva | https://polyhaven.com/a/worn_concrete_floor | Secondary floor variant |

---

## 4 · AmbientCG — Textures

**Source:** AmbientCG — https://ambientcg.com/  
**Licence:** CC0 1.0 Universal — https://ambientcg.com/info#license  
**Retrieved:** 2026-11-23  
**Resolution:** 2k JPG, maps vary by asset (Color, NormalGL, NormalDX, Roughness, Metalness, AO, Displacement)  
**Author:** AmbientCG (Lennart Demes) for all assets  

| Asset ID | Display name | URL | Use in scene |
|---|---|---|---|
| `DiamondPlate008C` | Diamond Plate 008 C | https://ambientcg.com/view?id=DiamondPlate008C | Industrial checker-plate floor sections |
| `Metal032` | Metal 032 | https://ambientcg.com/view?id=Metal032 | Painted metal wall panels |
| `Concrete049` | Concrete 049 | https://ambientcg.com/view?id=Concrete049 | Stained/dirty concrete floor variant |
| `Concrete034` | Concrete 034 | https://ambientcg.com/view?id=Concrete034 | Painted concrete wall variant |

---

## 5 · Kenney — 3D Modular Kits

**Source:** Kenney — https://kenney.nl/  
**Licence:** CC0 1.0 Universal — confirmed in `License.txt` in each kit  
**Author:** Kenney (Kenney Vleugels)  
**Retrieved:** 2026-11-23  

### Notes on the "Industrial/Conveyor Kit" mentioned in earlier notes
No asset named "Industrial/Conveyor Kit" exists on kenney.nl. The two available kits with industrial/factory relevance are `factory-kit` and `city-kit-industrial`, both listed below.

| Kit | Path | Models | URL | Contents |
|---|---|---|---|---|
| Factory Kit (v3.0) | `kenney/factory-kit/` | 143 unique models × 3 formats (OBJ/GLB/FBX) = 429 files | https://kenney.nl/assets/factory-kit | Factory machinery, conveyor belts, pipes, barrels, crates, storage racks, industrial equipment |
| City Kit Industrial | `kenney/city-kit-industrial/` | 37 unique models × 3 formats (OBJ/GLB/FBX) = 111 files | https://kenney.nl/assets/city-kit-industrial | Industrial building facades, walls, roofing, loading bays, exterior industrial structures |

---

## 6 · Unity Asset Store — Industrial environment pack

**Source:** Unity Asset Store — "RPG/FPS Game Assets for PC/Mobile (Industrial
Set)" by Dmitrii Kutsenko —
https://assetstore.unity.com/publishers/26189
**Licence:** Unity Asset Store Standard EULA (free to acquire, **not** CC0).
Redistribution of the asset files is not permitted, so the pack is listed in
`.gitignore` and is **not** committed.
**Exact package version:** [TBD] — the import leaves no version manifest in the
project; recover it from the Asset Store "My Assets" entry.
**Import path:** `unity/Assets/RPG_FPS_game_assets_industrial/`
**Size on disk:** 459 MB

### How to restore it

Acquire the package with the project's Unity account, then import it through
**Window → Package Manager → My Assets** into `unity/Assets/`, keeping the
default folder name. The materials ship as Built-in-pipeline materials and must
be converted for HDRP — `unity/Assets/Editor/UpgradeIndustrialPackMaterials.cs`
does that conversion.

### Why the scene needs it

`unity/Assets/Scenes/IndustrialFire/IndustrialFire.unity` references meshes and
materials from this pack by GUID. Without the import the scene opens with
missing references, so a fresh clone must restore the pack before capturing.

| Folder | Contents |
|---|---|
| `Barrels`, `Boxes`, `Containers`, `Dumpsters` | Industrial props and clutter |
| `Buildings`, `Fences`, `Roads` | Modular structures and ground |
| `Oil_tanks`, `Other_props` | Large tanks, pipework, misc. props |
| `Map_v1`, `Map_v2` | Prebuilt showcase maps (incl. baked lightmaps) |
| `Particles`, `Textures` | Pack-supplied particle systems and texture sets |

---

## Summary

| Source | Files | Total size (approx) |
|---|---|---|
| Unity Labs flipbooks | 8 TGA + 8 EXR (16 sheets, 8 packs) | 43 MB |
| Poly Haven HDRIs | 4 × `.hdr` | 26 MB |
| Poly Haven textures | 32 × `.jpg` (8 sets × 4 maps) | 70 MB |
| AmbientCG textures | 24 × `.jpg` (4 sets × 5–8 maps) | 83 MB |
| Kenney 3D kits | 180 unique models (143 + 37), each in OBJ/GLB/FBX | 10 MB |
| **Total** | | **≈ 323 MB on disk** |
