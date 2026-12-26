# Local avatar import

Put a binary glTF 2.0 file (`.glb` or `.vrm`) and a manifest in a single DIY avatar directory. Keep every texture and buffer embedded. The package scan shows errors and compatibility warnings in Workshop diagnostics. The loader revalidates the bytes it actually reads and denies external resource requests.

## Input contract

- Supply one embedded buffer, triangle lists, finite float positions, PNG or JPEG textures and at most four skin influences per vertex. The default DIY limits are 32 MiB per file and 65,000 triangles. The geometry reader also bounds JSON to 4 MiB and decoded accessor data to 16,777,216 components.
- `DiyGlbLoader.TryValidateAvatar(bytes, out report, maxTriangles)` is the strict check for generated avatars. A zero-area triangle fails it. For manual imports only, coincident positions with distinct indices are tolerated up to 0.5% of each primitive. Diagnostics count these faces. Repeated indices, excessive degeneracy, invalid references, non-finite data and missing standing height fail both checks.
- Start upright on +Y. The left and right arm or leg joints establish the heading. VRM indices take precedence over node names. Without usable lateral joints, the [VRM conventions](https://vrm.dev/en/vrm1/changed/) give −Z for 0.x and +Z for 1.0. Generic glTF uses +Z as the source front. Static geometry alone cannot identify a face. Use the manifest’s `yawDegrees` to adjust an unconventional front.
- Raised T and A arms relax to 58° below horizontal before measuring the posed mesh. Naturally lowered arms stay in place. The import transform centers X/Z, places the soles at Y = 0 and scales uniformly to the requested height. No source file is rewritten.
- `ImportedAvatarRig` on the loaded root exposes `Bones`, `Report`, `HasExpressions` and `ApplyExpression(mood, blink)`. It maps [VRM preset morphs](https://github.com/vrm-c/vrm-specification/blob/master/specification/VRMC_vrm-1.0/expressions.md) by node and target index. VRM 0 percentages convert to glTFast's 0–1 range. Spring roots (0.x) and joints (1.0) retain settings in `Report.Springs`. Spring simulation, custom expressions and material animation are outside this importer. Vinyl approximates transparent, unlit and MToon surfaces.
- Playback uses campus locomotion and synthesized sockets. A static mesh or unrecognized skeleton gets fallback motion. Imported animation clips, cameras and lights stay disabled.

## Reproduce the checks

Run from `unity/` with Python 3.10+, NumPy and the project's Unity Editor. Use a fresh directory outside `Assets`. The async Editor check exits after the loader finishes, so omit `-quit`.

```sh
fixtures="$(mktemp -d)"
python3 Atelier/avatar_fixtures.py "$fixtures"
"$Unity" -batchmode -nographics -projectPath "$PWD" -executeMethod AvatarImportAudit.Check -avatarFixtures "$fixtures" -logFile -
```

The generator writes original skinned mannequins with an off-center or rescaled second example per family. VRM cases deliberately reuse joint names. The checks also exercise a static package, the manual pole allowance, binary blink overrides and 26 malformed files. They require no uploads or third-party models.

## Fixture matrix

These measurements come from the managed preflight, glTFast schema and project C# rig and locomotion code on .NET transform and renderer shims. The Editor command above exercises native glTFast instantiation and Unity mesh baking separately.

| Fixture | Source height | Source floor | Yaw correction | Final height (m) | Morph binds | Spring entries | File bytes |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| vrm0_0 | 1.759 | 0 | 0° | 1.60000 | 4 | 1 | 335,660 |
| vrm0_1 | 1.31925 | −0.1575 | 0° | 1.60000 | 4 | 1 | 335,700 |
| vrm1_0 | 1.759 | 0 | 180° | 1.60000 | 4 | 2 | 335,408 |
| vrm1_1 | 1.31925 | −0.1575 | 180° | 1.60000 | 4 | 2 | 335,452 |
| mixamo_0 | 1.759 | 0 | 180° | 1.60000 | 0 | 0 | 201,660 |
| mixamo_1 | 175.9 | −21 | −90° | 1.60000 | 0 | 0 | 201,672 |
| rigify_0 | 1.759 | 0 | 180° | 1.60000 | 0 | 0 | 201,552 |
| rigify_1 | 0.01759 | −0.0021 | 145° | 1.59999 | 0 | 0 | 201,960 |

All eight retained 5,376 triangles and their original file sizes. Each mapped 18 bones, synthesized six sockets once and completed 120 finite frames spanning idle, walking and sitting. The largest absolute sole offset was below 0.004 mm. These tests use a synthetic rig with one joint per vertex. Check a licensed production model in campus exploration, photo mode and ClubStudio before release.
