# Actor UVs and surface bakes

Run from `unity/` with Blender 5.3. Both commands below use Blender's bundled Python, NumPy and Cycles CPU. Keep working files outside `Assets/`. Each run reads the original files into a fresh background scene and writes results to a separate directory.

## Prepare the low mesh

Use one opaque, standing mesh in Blender +Z up, +Y forward, at rest. Apply scales and geometry modifiers on the low mesh. Keep the armature modifier. On the aligned high mesh, keep the subdivision and sculpt detail and use Principled BSDF materials. Inspect ear, hand and leg clearances in the neutral pose.

- Hide seams behind the ears, under arms, along the inner legs and down the center back. Keep the eyes, cheeks and chest uninterrupted. Avoid stacked or mirrored islands. Give the face and chest extra area and check a square grid for stretch.
- Use `--uv keep` for an authored UV0 atlas. At 1024² reserve 8 px around the outside and at least 16 px between cells, including on painted color maps. The baker dilates the maps it generates. `--keep-color` requires the original texture to have its own bleed.
- Use `--uv seams` to unwrap marked edges, scale and repack islands. `--uv project` is a recovery option for fragmented GLBs. It projects a temporary welded copy and transfers UVs by corner, preserving skinning. Both modes increase texel density on front-facing central islands. Review seam placement before accepting a new layout.
- `--strict` rejects collapsed or overlapping UVs, tight gutters, less than one pixel of bleed on the reduced mask, more than 1% missed projection rays or any gaps beyond the bleed distance. The gutter check uses conservative island bounding boxes. Inspect interlocking charts manually or separate their cells.

## Bake an authored master

```sh
blender -b -t 3 --factory-startup --disable-autoexec --python-exit-code 1 \
  -P Atelier/blender_bake_actor.py -- \
  --input Masters/naiwa_classic.blend --low-object naiwa_classic.LOD0 \
  --high-object naiwa_classic.High --uv keep --keep-color --cage 0.003 \
  --regions Masters/classic-regions.json --size 1024 --mask-size 256 \
  --samples 32 --embed-mask --strict --output Build/ActorBakes
```

The cage offset is a fraction of actor height. Check `missed`, `unfilled` and `backfacing_texels` in `<actor>_bake.json`. If opposite surfaces bleed through, decrease the offset or replace `--cage` with `--cage-object <name>`. Sculpt that separate low-mesh copy around the high surface without changing vertex or face order. Use `--high <file>` for a separate aligned reference. With no reference the tool samples the existing mesh, which cannot supply missing sculpt detail.

`--keep-color` preserves a single, directly linked sRGB image on UV0. Omit it to bake the reference base color or active vertex colors into `<actor>_base.png`. The new GLB contains the low mesh, tangent frame, skin, morphs, attached `Socket_` empties and one material. Animations stay in the source. The RGB normal is also written to `<actor>_normal.png`. Treat it as linear tangent-space **OpenGL +Y** and use `_NormalIsRgb = 1` on VinylSurface. No green-channel flip is needed.

## Surface mask

`<actor>_mask.png` is linear RGBA8. Disable sRGB, transparency processing and normal-map unpacking for this image. All four channels are independent. `--embed-mask` also stores the exact PNG as a glTF `occlusionTexture` named `OpenCampus.Surface.v1`. Standard viewers can use R alone. Only read GBA for this named layout.

| Channel | Meaning |
| --- | --- |
| R | Ambient openness from an outward probe over 12% of actor height. White is open. |
| G | Perceptual roughness from the material or atlas profile. Higher gives broader highlights. |
| B | Signed curvature from Cycles Pointiness, centered at 0.5 with convex edges brighter. |
| A | Warm light response. An inward probe over 6.5% of height emphasizes thin regions. The material profile limits the response and suppresses it on metal. |

Tag a reference material with the string property `oc_surface` or include a whole word in its name. Profiles are `vinyl`, `skin`, `fur`, `cloth`, `fabric`, `sole`, `leather`, `metal`, `glass`, `eye`, `hair` and `mouth`. Untagged materials use Principled roughness and metallic inputs.

For a single painted material, `--regions` can override these profiles in existing atlas cells. In `Masters/classic-regions.json` use `[profile, left, bottom, right, top]` in reference pixels from the lower left, with exclusive upper limits. Later rows win. This example assumes a body at left and the eyes in the bottom right.

```json
{
  "size": 1024,
  "regions": [
    ["vinyl", 0, 0, 1024, 1024],
    ["eye", 640, 0, 1024, 192],
    ["mouth", 640, 192, 832, 320],
    ["sole", 640, 544, 1024, 570],
    ["skin", 640, 736, 1024, 896]
  ]
}
```

For a quick inspection of an existing actor, generate only a sidecar mask and UV report. Check the reported UV defects before using it. To try a new layout instead, replace `--uv keep --mask-only` with `--uv project --strict`.

```sh
blender -b -t 3 --factory-startup --disable-autoexec --python-exit-code 1 \
  -P Atelier/blender_bake_actor.py -- \
  --input Assets/Embodiment/Resources/Models3D/naiwa_classic.bytes \
  --uv keep --mask-only --size 512 --output Build/ActorBakes/Preview
```

## Compare the family

Pick a flat, unshaded skin or fur patch away from features on each approved color atlas. Record the Blender UV and target sRGB hex in `Masters/swatches.json`, for example `{"naiwa_classic":[0.279785,0.830566,"F3AF37"],"cat_snow":[0.312988,0.879395,"FFF7F1"]}`. Update coordinates after repacking.

```sh
blender -b -t 3 --factory-startup --disable-autoexec --python-exit-code 1 \
  -P Atelier/blender_actor_palette.py -- --out Build/Palette --samples 24 \
  --reference Masters/swatches.json Build/ActorBakes/naiwa_classic.glb Build/ActorBakes/cat_snow.glb
```

`palette.png` compares soft white key, side and back lights against 18% gray with the Standard transform. These are Cycles renders of the glTF materials. `swatches.json` compares 3×3 medians in the unlit color textures and records relative luminance, saturation and maximum absolute channel error. The command fails above `--tolerance` (default 5 byte levels). Omit `--reference` for a visual sheet alone. Before shipping, rotate each actor through a full turn under raking light and check face close-ups, extreme bends and distant mip levels for seams, dark spots or color fringes.

Run `python -m pytest -q tests/mesh3d/test_actor_surface.py` from `unity/Atelier/` with NumPy and pytest installed. Put `blender` on PATH to include the high-to-low projection, signed normal, UV, morph and GLB checks.
