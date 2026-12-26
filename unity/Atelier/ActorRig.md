# Articulated campus cast

Use Blender 5.3 and an unbound, body-centred mesh with transforms applied. Work in
metres, with the soles at Z = 0, forward along +Y and anatomical left on −X.
The glTF Y-up export faces −Z in Unity. Give each character its own scene so
`CampusRig` and the six `Socket_*` names survive export without suffixes.

## Bind a tagged cage

Add the Atelier directory to Blender's Python path. For each LOD, starting with
the highest resolution, pass the **same** armature back to the binder.

```python
from actor_rig import bind_actor

rig = None
for obj in (lod0, lod1, lod2):
    rig = bind_actor(obj, kind="naiwa", profile="naiwa_classic", height=.92,
                     armature=rig)
```

The binder replaces vertex groups on the input mesh. Save the original before
rebinding a hand-painted asset. Export a single mesh, its armature, and all six
child empties per GLB with skins enabled. Keep the editable groups and constraints
in the Blender master. Blender can rebind from these inputs without the master
being checked into the game repository.

* `rig_part` is an integer point attribute. Each value indexes the JSON list in
  the object's `rig_parts` string property. Valid names are `Head`, `Body`,
  `ArmL`, `ArmR`, `LegL`, `LegR`, `EarL`, `EarR`, `Tail`, `Cowlick`, `Collar`
  and `Tassel`. Touching islands stay independent even at identical coordinates.
* The `rig_pivots` property is a JSON object mapping a joint or socket name to an
  XYZ point in the same space as the mesh. For example,
  `{"LeftLowerArm":[-0.32,0.01,0.43]}` positions the elbow. Optional endpoints
  are `HeadTip`, `LeftHandTip`, `RightHandTip`, `LeftFootTip`, `RightFootTip`,
  `EarLTip`, `EarRTip` and `TailTip`. Place sockets at the grip, crown, face,
  nape and back of the actual surface. Check the extremes of an asymmetric pose.
* Instead of storing metadata, pass `parts=` with one string per vertex and
  `pivots=` with a dictionary of positions. `build_rig` accepts NumPy arrays
  outside Blender. `PROFILES` holds the twelve fallback landmark sets.

## Rig and runtime

`Root → Hips → Spine → Chest → Neck → Head` and the standard left/right
`UpperArm → LowerArm → Hand` and `UpperLeg → LowerLeg → Foot` chains resolve
through `UniversalRigMapper`. The original `ActorArmature` name triggers the
single-segment path. The new armature is named `CampusRig`.

* Each upper and lower limb segment has a sibling named with a `Twist` suffix.
  They share the pivot and parent. Weight gradients transition through these
  halfway rotations at the elbow, shoulder, hip and knee. The toe stays with
  the foot. The strongest four influences are normalized per vertex.
* Blender uses local Copy Location and Copy Rotation constraints. glTF carries
  only the bind frames and skin. `CreatureLocomotion3D` copies each driver's
  full translation and half its rotation delta after posing. This keeps the
  two pivots together even when the seated pose lifts a thigh. Import the runtime change
  alongside the articulated assets for the intended bends. Other armatures
  keep their own animation drivers.
* The independent belly, collar, cowlick, tassel, ears and tail can move without
  scaling the head or moving hands. Only labelled parts use their secondary
  joints. `Socket_HandL/R` inherit from the hands, `Socket_HeadTop` and
  `Socket_Face` from the head, `Socket_Back` from the chest and `Socket_Neck`
  from the neck. Naidou has no arms and Naidan has no limbs. They retain the
  control chains and prop sockets without painting them onto the body.

## Verify the exported skin

Run from `unity` in a fresh Blender process. Use the catalog slug as the
filename for the two characters with intentionally absent limbs.

```sh
blender -b --factory-startup -t 3 --python-exit-code 1 \
  -P Atelier/blender_check_rig.py -- --out Build/poses.json Build/Cast/LOD0/*.glb
```

The checker reimports the actual GLBs, inspects weights, support pivots and socket
parents, then evaluates the skinned vertices in T, A, reach, 120° elbow flexion,
high step, seated, squat, 45° torso twist and look-up poses. A lean or bow
replaces motions of absent limbs. Inspect the rendered surfaces at the shoulder,
inside elbow, groin and knee. The numerical alarms catch gross deformation and
cannot rule out all self-contact.

* The determinant of each blended 3×3 skin matrix estimates local compression.
  A value below 0.5 fails. It does not measure whole-mesh volume.
* Edge lengths divided by their bind lengths catch steep weight changes. The
  checker flags a 99.5th percentile above 3× or a maximum above 6×.
* Run `python -m pytest -q tests/mesh3d/test_actor_rig.py` in Atelier with
  NumPy installed. Put Blender on PATH for the synthetic skin round trip.

## Original sculpt preview

For the pre-cage models already facing −Z, the polisher accepts a calibrated
profile. The following command is for a preview of the original fused sculpt.

```sh
blender -b --factory-startup -t 3 --python-exit-code 1 \
  -P Atelier/blender_polish_actor.py -- --kind naiwa --height .92 --yaw-deg 0 \
  --max-tris 30000 --rig-profile naiwa_classic \
  --input Assets/Embodiment/Resources/Models3D/naiwa_classic.bytes \
  --output Build/preview/naiwa_classic.glb
```

Preview masks use measured contours and surface distance to taper fused
boundaries. Geometry welded across a hand and chest, especially Dapper's crossed
arms, can still stretch under large motions and fail the stress check. Use the
separate, tagged limb cages for final exports. Unprofiled DIY models keep the
existing fallback rig.
