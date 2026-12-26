# Checking the campus accessories

From `unity/`, run the following with Blender 5.3.

```sh
blender -b --factory-startup -t 3 --python-exit-code 1 -P Atelier/blender_accessory_qa.py -- --out Build/AccessoryFits
```

Each model gets front, side and rear PNGs plus a row in `fits.json`. Add
`--turntable` to render eight 45° views and a face close-up instead. Use
`--check-only` for the numerical checks, `--models path/to/LOD0` for a
directory of replacement GLBs and a list such as `cat_snow naiwa_naidan` to
limit the run. GLB and .bytes files use the stems in `BuiltinActorsZh.json`.
The preview imports both props and the actor, then builds approximations of
the procedural accessories with the game dimensions. Rod ends are flat in
the preview. Use the game for animation and final material review.

## Editing the profiles

`Assets/Embodiment/Resources/AccessoryFits.json` keys each entry by actor ID
and the name of the body rig. `ActorArmature` covers the original cast and
`CampusRig` covers the articulated meshes. New body proportions need a
fresh fit. Custom actors, file-backed accessories and unknown rigs keep
their existing definitions.

Distances are fractions of standing height. In Unity actor space, +Y is up
and −Z points through the face. Each `offset` starts at the named socket in
the bind pose. `euler` uses Unity degrees around the actor axes. Measure
the following landmarks in the bind mesh before tuning the angles.

| Field | Socket | Position and size |
| --- | --- | --- |
| hat | HeadTop | Base of the brim between the ears, total hat height |
| glasses | Face | Bridge, distance between lens centers |
| scarf | Neck | Neck center, horizontal diameter of the wrap |
| backpack | Back | Skin at the pouch center, pouch width |
| sign | HandL | Base of the handle, total sign height |
| rightHand | HandR | Lantern grip offset |

The temple tip is relative to the glasses holder. `neckDepth` is the
front-to-back diameter. The pack rises by 2.5% of standing height and
compresses to 58% depth when seated. Set `seatedDepth` to the change in
back depth at that height.

For a soft grip or back, `contact` samples up to four skin influences at
the attachment. Positive weights must sum to one. Omit it to use the
socket directly. The sign rotates around the grip when lifted. Use
`raisedSign` to clear a cheek or ear. The armless silhouettes use
`flank` to keep the handle against their sides. `tailRest` biases a
long tail's resting orientation to clear the torso, sign and pack.

## Review checklist

- **Brim and headphones.** The median distance of 32 trim probes must
  stay within 2.5% of height. Check that the plate clears both ears and
  the tassel hangs outside the band. For custom headphones, inspect both
  earcups and the crown strap through a full turn. The built-in catalog
  has no headphones.
- **Glasses and expressions.** Both temple tips must be within 1.5% of
  height. At rest and at full weight for each available shape key,
  require at least 0.2% clearance behind the lenses and bridge. Review
  the combination of a blink, a side glance and an exaggerated mouth.
- **Signs and backpacks.** The grip must lie within 8% of sign height
  from the hand or flank. The badge interior and cap plate must clear
  the body. Standing and raised back anchors must lie within 0.5% of
  height from the surface. Sit on the club sofa and check the pack,
  charm and tail against the cushion and backrest.
- **Secondary motion.** Walk, stop, jump, turn, then play each of the six
  emotes. Watch both ears, tail, forelock, tassel, scarf ends and charm.
  Each has a bounded swing plane. The solver takes up to twelve 1/120 s
  substeps per frame. Verify that a frame over 100 ms or a teleport over
  half a body height clears residual swing. Unequip, re-equip and change
  actors while a prop loads to check for stale attachments.

The command fails on missing contacts, out-of-tolerance distances and
body vertices inside the plate or badge probes. These checks sample the
bind mesh and individual face targets. The seated back probe uses the
raised contact on that mesh. They do not simulate furniture, combined
expressions or every intermediate animation frame.
