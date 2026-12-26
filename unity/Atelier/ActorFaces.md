# Native face animation

Each cast mesh carries one neutral basis and 14 sparse glTF targets. The eye and lip loops share the face surface. The render path uses the original skin and material. `NaiwaFaceDriver` resolves the imported names once and reads the last full-weight frame for each shape. The project's glTFast adds frames at 1.0. Other importers can use 100.

| Channel | Operation |
|---|---|
| Blink_L, Blink_R | Close over 65 ms, hold 30 ms, reopen over 115 ms. Stagger the eyes by 8 ms and vary the rest interval per instance. |
| SideGlance, BellyLaugh, MartialFocus, ShockPanic, WinkTongue, PuffedAngry | Follow the existing emote or photo override. Smooth the active expression and fade the others out. |
| Smile | `actor.SetSmile(amount)` supplies a neutral smile intensity. |
| MouthOpen | `actor.SetMouthOpen(amount)` accepts a local 0–1 voice envelope. Send zero when speech ends. No microphone, recording or voice service is started. |
| LookLeft, LookRight, LookUp, LookDown | Call `actor.SetGazeTarget(worldPoint, influence)` on each active interaction frame. Photo mode has priority for subjects in the camera mask. |

Set a mood through the existing `SetExpressionOverride` API. Pass null to hand control back to emotes. At full intensity the expression owns the lids and lips, including the wink. Blinks, iris motion and speech share only the remaining weight in each affected region. All targets are clamped, and the mixer uses unscaled time so the face can animate while photo mode freezes locomotion. The head adds at most 8° yaw and 5° pitch to a fresh pose. A new body pose supersedes the previous gaze offset.

The original Naiwa overlay remains available to older models. DIY actors without a complete native set can use the face socket fallback. Its backing is transparent on unfamiliar skin tones. This does not infer the position of individual eyes on an arbitrary imported head.

## Rebuild and verify

Run from `unity/`. Authoring requires the matching editable cages (`blender_cast.py`) and `--articulated` uses `actor_rig.py`. The checker can load an already exported GLB or GLB stored as `.bytes`. Add `--render` with the actor QA tools installed to generate front, diagonal, profile and ±30° pitch sheets.

```sh
blender -b --factory-startup -t 4 --python-exit-code 1 -P Atelier/blender_cast_faces.py -- \
  --out Build/Faces --articulated naiwa_classic cat_snow
blender -b --factory-startup -t 4 --python-exit-code 1 -P Atelier/blender_check_faces.py -- \
  --out Build/FaceProof --render Build/Faces/LOD0/*.glb
```

The generator relaxes the inner rings with the outer rim fixed. For a given triangle, the projected signed area of a convex mixture with weights `w` is `wᵀAw`. Each diagonal element is the signed area of one pose. The remaining coefficients account for mixing the two edge vectors from different poses. A positive lower bound on every coefficient suffices to rule out a reversal throughout that blend. Test both possible splits of each editable quad against the rest normal and front plane. Recheck the exported triangles after the Blender import. This catches local folds only. Inspect contacts and shading in the rendered views.

From `unity/Atelier`, run `python -m pytest -q tests/mesh3d/test_cast_faces.py` with NumPy. With the cages installed it checks all 36 levels, including disjoint speech and blink support. The Unity community audit also exercises reversed shape order, 1 and 100 frame scales, incomplete sets, gaze on a frozen pose and simultaneous emote, blink and speech input.
