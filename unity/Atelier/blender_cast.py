"""Author the 12 in-house quad characters. See CastTopology.md for usage.

Run in a fresh background Blender process. Outputs stay in --out, including
a layered .blend for the model archive. No in-place changes to Unity assets.
"""
from __future__ import annotations

import argparse
import json
import sys
from pathlib import Path

import bpy
import numpy as np

ATELIER = Path(__file__).resolve().parent
sys.path.insert(0, str(ATELIER))
from blender_polish_actor import (
    _apply_yaw_and_normalize_bounds,
    _build_armature_and_weights,
    _count_triangles,
    _create_sockets,
)
from cast_paint import atlas, surface_regions
from cast_topology import CAST, Cage

RESOURCES = ATELIER.parent / "Assets/Embodiment/Resources"
BUDGETS = ((8000, 12000), (4000, 6000), (0, 2000))


def _material(cage):
    title = f"{cage.name}.LOD{cage.lod}"
    pixels = atlas(cage)
    image = bpy.data.images.new(title + ".BaseColor", len(pixels), len(pixels), alpha=False)
    image.pixels.foreach_set(pixels.ravel())
    image.update()
    image.pack()
    mat = bpy.data.materials.new(title + ".Vinyl")
    mat.use_nodes = True
    tree = mat.node_tree
    color = tree.nodes.new("ShaderNodeTexImage")
    color.image = image
    color.location = (-640, 320)
    shader = tree.nodes.get("Principled BSDF")
    shader.inputs["Roughness"].default_value = .4
    tree.links.new(color.outputs["Color"], shader.inputs["Base Color"])
    return mat


def _mesh(cage, height):
    name = f"{cage.name}.LOD{cage.lod}"
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(cage.points * height, [], cage.faces)
    mesh.update()
    if mesh.validate():
        raise ValueError(f"{name}: invalid cage")
    mesh.polygons.foreach_set("use_smooth", np.ones(len(mesh.polygons), dtype=bool))
    uv = mesh.uv_layers.new(name="Vinyl")
    texels = np.concatenate(cage.uv).astype(np.float32)
    uv.uv.foreach_set("vector", texels.ravel())
    # Derive the editable seam flags from the two loops of each edge.
    edges = {}
    for poly in mesh.polygons:
        for i, j in zip(poly.loop_indices, [*poly.loop_indices[1:], poly.loop_start]):
            edge = mesh.loops[i].edge_index
            if edge in edges:
                a, b = edges[edge]
                if not (np.array_equal(texels[a], texels[j]) and np.array_equal(texels[b], texels[i])):
                    mesh.edges[edge].use_seam = True
            else:
                edges[edge] = (i, j)
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.scene.collection.objects.link(obj)
    labels = sorted(set(cage.parts))
    attr = mesh.attributes.new("rig_part", "INT", "POINT")
    attr.data.foreach_set("value", np.array([labels.index(p) for p in cage.parts], np.int32))
    obj["rig_parts"] = json.dumps(labels)
    obj["rig_pivots"] = json.dumps({k: (np.asarray(v)*height).tolist() for k, v in cage.pivots.items()})
    mesh.materials.append(_material(cage))
    return obj


def _legacy(obj, name, kind, height, rig):
    """Keep the previous export path available in checkouts without actor_rig."""
    points = np.array([v.co[:] for v in obj.data.vertices])
    args = {"height": height, "half_w": max(abs(points[:, 0])), "half_d": max(abs(points[:, 1])),
                "front_sign": 1.}
    arm = _build_armature_and_weights(obj, points, kind=kind, **args)
    if rig is None:
        _create_sockets(arm, points, **args)
        return arm
    obj.parent = rig
    obj.modifiers["ActorSkin"].object = rig
    bpy.data.objects.remove(arm, do_unlink=True)
    return rig


def _check(obj, height, lod):
    mesh = obj.data
    low, high = BUDGETS[lod]
    count = _count_triangles(mesh)
    if not low <= count <= high:
        raise ValueError(f"{obj.name}: {count} triangles outside [{low}, {high}]")
    # Run the same bounds pass as the raw asset polisher on a copy. Do not
    # centre the actual body on an asymmetric tail or flower.
    check = bpy.data.objects.new("Bounds", mesh.copy())
    try:
        verts, _, _ = _apply_yaw_and_normalize_bounds(check, yaw_deg=0, target_height_m=height)
        if abs(verts[:, 2].min()) > 1e-6 or abs(verts[:, 2].max()-height) > 1e-6:
            raise ValueError("Ground or height error")
    finally:
        copy = check.data
        bpy.data.objects.remove(check)
        bpy.data.meshes.remove(copy)
    return count


def _export(out, mesh, rig):
    out.parent.mkdir(parents=True, exist_ok=True)
    bpy.ops.object.select_all(action="DESELECT")
    for obj in [mesh, rig, *(s for s in rig.children if s.type == "EMPTY")]:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = mesh
    result = bpy.ops.export_scene.gltf(
        filepath=str(out), export_format="GLB", export_yup=True, use_selection=True,
        export_animations=False, export_skins=True, export_morph=True,
        export_morph_normal=True, export_try_sparse_sk=True, export_image_format="AUTO",
    )
    if "FINISHED" not in result:
        raise RuntimeError(f"Export failed: {out}")


def build(name, height, out, *, articulated=False, before_export=None):
    """Return per-LOD counts. The optional callback can add keys before export."""
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.unit_settings.system = "METRIC"
    kind = "naiwa" if name.startswith("naiwa_") else "cat"
    rig, counts = None, []
    for lod in range(3):
        cage = Cage(name, lod)
        obj = _mesh(cage, height)
        count = _check(obj, height, lod)
        if lod == 0:
            high = bpy.data.objects.new(name + ".High", obj.data.copy())
            high.data.name = high.name
            layer = bpy.data.collections.new("High")
            bpy.context.scene.collection.children.link(layer)
            layer.objects.link(high)
            subdiv = high.modifiers.new("Sculpt surface", type="SUBSURF")
            subdiv.levels = subdiv.render_levels = 2
            subdiv.uv_smooth = "PRESERVE_BOUNDARIES"
            layer.hide_render = layer.hide_viewport = True
        if articulated:
            from actor_rig import bind_actor
            rig = bind_actor(obj, kind=kind, height=height, profile=name, armature=rig)
        else:
            rig = _legacy(obj, name, kind, height, rig)
        if before_export is not None:
            before_export(obj, cage, height)
        path = out / f"LOD{lod}" / (name + ".glb")
        _export(path, obj, rig)
        print(f"[CAST] {obj.name}: {count} tris, {path.stat().st_size} bytes")
        obj.hide_set(lod > 0)
        obj.hide_render = lod > 0
        counts.append(count)

    face = bpy.data.objects["Socket_Face"].matrix_world.translation
    back = bpy.data.objects["Socket_Back"].matrix_world.translation
    if face.y <= back.y or face.y <= 0:
        raise ValueError(f"{name}: expected Blender +Y, Unity -Z")
    bpy.context.view_layer.objects.active = bpy.data.objects[name + ".LOD0"]
    region_file = out / (name + ".regions.json")
    region_file.write_text(json.dumps(surface_regions(name), indent=2) + "\n", encoding="utf-8")
    bpy.ops.wm.save_as_mainfile(filepath=str(out / (name + ".blend")), compress=True)
    return counts


def main(argv, *, before_export=None):
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--out", type=Path, required=True)
    parser.add_argument("--articulated", action="store_true", help="Use actor_rig's calibrated joints")
    parser.add_argument("--replace", action="store_true", help="Rebuild existing masters in the output folder")
    parser.add_argument("names", nargs="*", help="Actor slugs. Omit for the entire cast.")
    args = parser.parse_args(argv)
    names = args.names or list(CAST)
    catalog = json.loads((RESOURCES / "BuiltinActorsZh.json").read_text(encoding="utf-8"))
    heights = {Path(row["resourceGlbPath"]).name: row["targetHeight"] for row in catalog["actors"]}
    folder = args.out.resolve()
    for name in names:
        if name not in CAST or name not in heights:
            parser.error(f"Unknown cast profile {name!r}")
        if (folder / (name + ".blend")).exists() and not args.replace:
            parser.error(f"Refusing to overwrite {name}.blend without --replace")
    if not bpy.app.background:
        parser.error("Use a fresh background Blender process")
    folder.mkdir(parents=True, exist_ok=True)
    for name in names:
        build(name, heights[name], folder, articulated=args.articulated, before_export=before_export)


if __name__ == "__main__":
    main(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
