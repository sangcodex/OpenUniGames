# Checking VinylSurface

Use the same camera, pose, exposure and color space when comparing materials. On the built-in forward renderer, VinylSurface keeps the base, additive and shadow-caster passes. There is no outline pass or new shader keyword. One optional surface fetch per lit pass shares UV0 with the albedo and normal but has its own scale and offset.

## Material inputs

| `_SurfaceLayout` | Source | Data used |
| --- | --- | --- |
| 0 | Missing or unsupported texture | Uniform `_Roughness` and `_Subsurface` |
| 1 | glTF occlusion | R, blended using glTF strength |
| 2 | RGBA glTF occlusion texture named `OpenCampus.Surface.v1` | R ambient openness, G absolute roughness, B curvature centered at 0.5, A thin-surface response scaled by `_Subsurface` |
| 3 | glTF metallic-roughness alone or sharing the untransformed occlusion texture | G multiplied by the glTF roughness factor. R contributes only with shared occlusion |

For manual assignment, use a **linear** RGBA image with transparency processing disabled. Alpha controls warm wrap independently of RGB. Set `_OcclusionStrength` to zero for a metallic-roughness map without occlusion. Runtime glTF RGB normals remain OpenGL +Y. For separate, conflicting data maps, the loader favors occlusion and falls back to scalar roughness. Unsupported rotated or secondary UV mappings and sRGB decoding of data maps in a Linear project are skipped.

`_PaperEdge` is opt-in. Compare 0 and 1 against a brick or tree backdrop. It darkens a narrow band inside the silhouette using the existing view angle. A soft contact mesh places the strongest opacity at about 15% of standing height on either side of the center. It shares one mesh and material across actors and retains jump, riding and paper-doll visibility rules.

## Review checklist

1. Compare a pale and a dark actor at noon, sunset, evening and in ClubStudio. Verify warm ears under a backlight, soft skin, broad cloth highlights and narrower hard-accessory highlights. Check exposed cheeks and white bellies for clipping. Walk into and out of the room with a second camera outside to verify the room-local lighting resets.
2. Load an older GLB with no occlusion and a glTF file containing ordinary AO. Confirm uniform shading on the former and that changing GBA on the latter has no effect. Rotate the light across a normal-map seam and check both faces of a thin ear.
3. Run `Letter.CheckCommunity` with a fresh QA profile as described in [Delivery.md](Delivery.md). For the shader pass check, omit `-nographics` so the Editor can synchronously compile the three passes. Headless runs still check the defaults and imported shader errors.
4. Build the desktop Metal and WebGL players with the respective target modules and inspect each shader compiler log. In the Frame Debugger check the packed map binding, independent texture transforms, additive light range and unchanged pass count.
