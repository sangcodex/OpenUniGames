# Editable vinyl cast

The seven Naiwa profiles and five resident cats have dedicated surface cages. Their proportions and palettes are authored from the existing public silhouettes. The output is a fresh interpretation of each figure. It does not need an external mesh, an image service or a private repository checkout.

## Build in an empty directory

Run from `unity/` with Python 3.11+ and Blender 5.3.1. Blender supplies NumPy for generation. The first command works with the original armature code. The second produces the variants used to publish the included runtime models and also needs the actor rig, shape-key and bake tools described below.

```sh
python Atelier/build_cast.py --out Build/Cages naiwa_classic cat_snow
python Atelier/build_cast.py --out Build/Cast --production
```

Use `--blender /path/to/blender` if the executable is outside PATH. Pass any subset of the twelve slugs after the options. Each invocation requires a new output directory and leaves Unity resources untouched.

| Output | Use |
|---|---|
| `Masters/<slug>.blend` | Editable rest mesh, three named detail levels on one rig and a separate High collection with a live two-level Subdivision Surface modifier |
| `Masters/<slug>.regions.json` | Material cells in 1024 px reference coordinates, measured from the lower left |
| `Masters/LOD*/` | Original Blender GLBs, before baking or hierarchy cleanup |
| `Bakes/` | Production LOD0 tangent normal, packed mask, coverage statistics and intermediate GLB |
| `LOD0/`, `LOD1/`, `LOD2/` | Final portable GLBs with the skinned mesh and armature at scene root |

Archive the masters and export tools together in the project's private model store. For the current single-resource loader, copy the reviewed LOD0 GLB over its matching `Assets/Embodiment/Resources/Models3D/<slug>.bytes`. Keep the existing name, catalog entry and Unity meta file. The other tiers are export targets for lower budgets. They are not bundled or switched at runtime by this change.

## Editing and review

- Edit `cast_profiles.py` in units of standing height. The actor faces Blender +Y, exported as glTF and Unity −Z. Anatomical left is Blender −X. The catalog supplies the height in metres. Use a fixed centerline even on long-tailed cats.
- `cast_topology.py` samples mirrored meridians, neck courses, shoulders, elbow and wrist rings, hips, knee and ankle rings. The face replaces three rectangular openings with shared eyelid and mouth loops. Keep the support rings when adjusting the eye spacing. The smooth cheek and lip surface stays attached to the head.
- Arms, legs, tails, ears and hair are separate closed vinyl parts within one skinned primitive. Rounded attachment caps allow rotation without exposing holes. Intersections at the sockets are intentional. Inspect the underside of the arms and the tops of the thighs during deep flexion.
- Inspect the editable LOD0 in wire mode before triangulation. Switch visibility to LOD1 or LOD2 in the Outliner to compare. Most faces are quads, with triangles at the poles. LOD0 uses 9,208–11,328 triangles, LOD1 4,090–5,386 and LOD2 1,188–1,796. Each level has one material and a dedicated 1024, 512 or 256 px atlas.
- `cast_paint.py` paints base color from the same profiles, extending the nearest texel across the atlas borders. Keep the face cutouts, sole bands and material regions synchronized. The rear body seam and the front centerline are distinct. Do not mirror the iris highlights.
- `blender_cast.py` checks a copy of each level through the existing polish bounds pass. It also checks face versus back sockets. `build_cast.py` only lifts an identity child of the exported static armature. It keeps the binary data and joint indices intact.

Production uses `actor_rig.py` (#24) for part-based weights, `blender_cast_faces.py` (#25) for 14 shape keys and `blender_bake_actor.py` (#26) with the matching High surface. The first two also operate on LOD1 and LOD2. Baking is limited to LOD0. The adapter in `CreatureLocomotion3D` drives the half-angle support joints after import.

## Verify

Install pytest and NumPy in the test environment. From `unity/Atelier/`, run `python -m pytest -q tests/mesh3d/test_cast_topology.py`. This checks all cages for closed oriented edges, isolated vertices, part size, positive volume, UV winding, face budgets and ground alignment. With Blender on PATH it also exports a test master with all three tiers.

With the QA tools (#31) and articulated rig checker (#24) installed, run these from `unity/`. Repeat with the corresponding folder and `--lod` for each lower tier.

```sh
blender -b --factory-startup -t 4 --python-exit-code 1 -P Atelier/blender_actor_qa.py -- \
  --out Build/Proof --platform webgl --lod 0 --benchmark Build/Cast/LOD0/*.glb
blender -b --factory-startup -t 4 --python-exit-code 1 -P Atelier/blender_check_rig.py -- \
  --out Build/poses-0.json Build/Cast/LOD0/*.glb
```

Review the eight directions, face close-up and extreme poses against the previous build. A geometric or timing report cannot assess the likeness of a new silhouette. Blender import and CPU pose measurements are proxies for asset comparison. Measure the Unity player separately on each target platform.
