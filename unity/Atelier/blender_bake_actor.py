"""Bake one actor atlas and a linear four-channel surface mask in headless Blender.

Run from unity/ with Blender 5.3. See Atelier/ActorBaking.md for the UV and material contract.
"""

from __future__ import annotations

import argparse
import json
import math
import sys
import tempfile
from pathlib import Path

import bpy
import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parent))
from mesh3d.surface import (
    apply_regions,
    bleed_indices,
    embed_mask,
    extend,
    pack_mask,
    reduce_mask,
    srgb,
    surface_for,
    tangent_rgb,
)


def parse_args(argv: list[str]) -> argparse.Namespace:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--input", required=True, type=Path, help="Low .blend, .glb or .bytes")
    parser.add_argument("--output", required=True, type=Path, help="Output directory")
    parser.add_argument("--low-object", help="Target mesh name in a multi-mesh .blend")
    parser.add_argument("--high", type=Path, help="Aligned reference .blend, .glb or .bytes")
    parser.add_argument("--high-object", help="Reference mesh in --high or the low .blend")
    parser.add_argument("--cage-object", help="Custom projection cage mesh in the low .blend")
    parser.add_argument("--cage", type=float, help="Automatic cage offset as a fraction of actor height")
    parser.add_argument("--uv", choices=("keep", "seams", "project"), default="keep")
    parser.add_argument("--size", type=int, choices=(128, 256, 512, 1024, 2048), default=1024)
    parser.add_argument("--padding", type=int, help="Bleed in pixels (default 8 at 1K)")
    parser.add_argument("--samples", type=int, default=32, help="Rays per AO and thickness probe")
    parser.add_argument("--mask-only", action="store_true", help="Emit just the UV0 mask and report")
    parser.add_argument("--embed-mask", action="store_true", help="Also include packed RGBA as glTF occlusion")
    parser.add_argument("--keep-color", action="store_true", help="Reuse the original UV0 base texture")
    parser.add_argument("--mask-size", type=int, help="Linear downsample after bleed, e.g. 256")
    parser.add_argument("--regions", type=Path, help="UV0 material rectangles in JSON")
    parser.add_argument("--strict", action="store_true", help="Require non-overlapping charts, gutters and cage coverage")
    opts = parser.parse_args(argv)
    if (opts.mask_only or opts.keep_color or opts.regions) and opts.uv != "keep":
        parser.error("Existing maps and regions require --uv keep")
    if opts.mask_only and (opts.keep_color or opts.embed_mask):
        parser.error("--mask-only never writes a GLB")
    if opts.mask_size is None:
        opts.mask_size = opts.size
    if opts.mask_size < 64 or opts.size % opts.mask_size:
        parser.error("--mask-size must evenly divide --size and be at least 64")
    if opts.cage_object and opts.cage is not None:
        parser.error("Choose a custom cage or an automatic offset")
    if opts.cage is not None and not 0.0 < opts.cage <= 0.10:
        parser.error("--cage must be in (0, 0.10]")
    if opts.padding is None:
        opts.padding = max(2, opts.size // 128)
    if not 1 <= opts.padding <= opts.size // 16 or not 1 <= opts.samples <= 128:
        parser.error("Use 1..size/16 padding pixels and 1..128 samples")
    if opts.strict and opts.padding * opts.mask_size < opts.size:
        parser.error("Downsampling would leave less than one pixel of bleed on the mask")
    destination = opts.output / (opts.input.stem + ".glb")
    if destination.resolve() in {p.resolve() for p in (opts.input, opts.high) if p}:
        parser.error("The output directory would overwrite a source mesh")
    return opts


def load_file(path: Path) -> dict:
    if not path.is_file():
        raise FileNotFoundError(path)
    if path.suffix.lower() in {".glb", ".bytes"}:
        before = set(bpy.context.scene.objects)
        bpy.ops.import_scene.gltf(filepath=str(path.resolve()), merge_vertices=True, disable_bone_shape=True)
        objects = {o.name: o for o in bpy.context.scene.objects if o not in before}
    elif path.suffix.lower() == ".blend":
        with bpy.data.libraries.load(str(path.resolve())) as (src, dst):
            names = list(src.objects)
            dst.objects = names.copy()
        objects = {name: obj for name, obj in zip(names, dst.objects) if obj}
        for obj in objects.values():
            bpy.context.scene.collection.objects.link(obj)
    else:
        raise ValueError(f"Expected a .blend, .glb or .bytes file, got {path}")
    for obj in objects.values():
        if obj.type == "ARMATURE":
            obj.data.pose_position = "REST"
    bpy.context.view_layer.update()
    return objects


def get_mesh(objects: dict, name: str | None, role: str):
    matches = [obj for key, obj in objects.items() if obj.type == "MESH" and (name is None or key == name)]
    if len(matches) != 1 or not matches[0].data.polygons:
        raise ValueError(f"Expected one non-empty {role} mesh, specify --{role}-object")
    obj = matches[0]
    obj.hide_set(False)
    obj.hide_viewport = obj.hide_select = obj.hide_render = False
    if obj.data.shape_keys:
        # Pin Basis locally, even when an artist saved a non-zero expression mix.
        # Morph data and authored default weights remain intact for glTF export.
        obj.active_shape_key_index = 0
        obj.show_only_shape_key = True
        bpy.context.view_layer.update()
    return obj


def copy_mesh(obj, name: str):
    clone = bpy.data.objects.new(name, obj.data.copy())
    clone.matrix_world = obj.matrix_world.copy()
    bpy.context.scene.collection.objects.link(clone)
    # A copied Basis would overwrite the extruded cage at depsgraph evaluation.
    clone.shape_key_clear()
    return clone


def array(items, attribute: str, width: int, dtype=np.float32) -> np.ndarray:
    values = np.empty(len(items) * width, dtype=dtype)
    items.foreach_get(attribute, values)
    return values.reshape(-1, width)


def make_cage(low, source: dict, opts, distance: float):
    if opts.cage_object:
        cage = get_mesh(source, opts.cage_object, "cage")
        if cage == low or len(low.data.vertices) != len(cage.data.vertices) or not np.array_equal(
            array(cage.data.loops, "vertex_index", 1, np.int32),
            array(low.data.loops, "vertex_index", 1, np.int32),
        ) or not np.array_equal(
            array(cage.data.polygons, "loop_total", 1, np.int32),
            array(low.data.polygons, "loop_total", 1, np.int32),
        ) or any(m.show_render for m in cage.modifiers):
            raise ValueError("Cage must be a separate copy of the low mesh with unchanged corner order")
        return cage
    cage = copy_mesh(low, "ProjectionCage")
    co = array(low.data.vertices, "co", 3)
    n = array(low.data.vertices, "normal", 3)
    # UV splits and hard edges must not tear the projection cage apart.
    _, index = np.unique(co, axis=0, return_inverse=True)
    index = index.ravel()
    normals = np.zeros_like(n)
    np.add.at(normals, index, n)
    n = normals[index]
    n /= np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-9)
    scale = np.asarray(low.matrix_world.to_scale())
    if not np.allclose(scale, scale[0]) or scale[0] <= 0:
        raise ValueError("Apply non-uniform or negative scales before baking")
    cage.data.vertices.foreach_set("co", (co + n * float(distance / scale[0])).ravel())
    cage.data.update()
    return cage


def activate(obj) -> None:
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj


def write_image(path: Path, data: np.ndarray, *, color: bool = False):
    height, width, channels = data.shape
    image = bpy.data.images.new(path.stem, width, height, alpha=channels == 4, is_data=not color)
    image.colorspace_settings.name = "sRGB" if color else "Non-Color"
    image.alpha_mode = "CHANNEL_PACKED"
    rgba = np.ones((height, width, 4), dtype=np.float32)
    rgba[..., :channels] = data
    image.pixels.foreach_set(rgba.ravel())
    image.update()
    image.filepath_raw = str(path)
    image.file_format = "PNG"
    image.save()
    return image


def link_or_copy(tree, src, dst) -> None:
    if src.is_linked:
        tree.links.new(src.links[0].from_socket, dst)
    else:
        dst.default_value = src.default_value


def emission_pass(high, mode: str, height: float, samples: int) -> None:
    for mat in set(high.data.materials):
        if not mat or not mat.node_tree:
            raise ValueError("Each source slot needs a Principled BSDF material")
        tree = mat.node_tree
        bsdf = next((node for node in tree.nodes if node.type == "BSDF_PRINCIPLED"), None)
        if not bsdf:
            raise ValueError(f"{mat.name}: expected a Principled BSDF")
        out = tree.get_output_node("CYCLES")
        emit = tree.nodes.new("ShaderNodeEmission")
        tree.links.new(emit.outputs[0], out.inputs["Surface"])
        if mode == "color":
            base = bsdf.inputs["Base Color"]
            colors = high.data.color_attributes.active_color
            if not base.is_linked and colors:
                vertex = tree.nodes.new("ShaderNodeVertexColor")
                vertex.layer_name = colors.name
                tree.links.new(vertex.outputs["Color"], emit.inputs["Color"])
            else:
                link_or_copy(tree, base, emit.inputs["Color"])
            continue

        rgb = tree.nodes.new("ShaderNodeCombineColor")
        tree.links.new(rgb.outputs[0], emit.inputs["Color"])
        if mode == "surface":
            profile = surface_for(mat.name, mat.get("oc_surface"))
            if profile:
                rgb.inputs[0].default_value, rgb.inputs[1].default_value = profile
            else:
                link_or_copy(tree, bsdf.inputs["Roughness"], rgb.inputs[0])
                rgb.inputs[1].default_value = 0.8
            link_or_copy(tree, bsdf.inputs["Metallic"], rgb.inputs[2])
        else:
            geom = tree.nodes.new("ShaderNodeNewGeometry")
            tree.links.new(geom.outputs["Pointiness"], rgb.inputs[1])
            for channel, distance in ((0, 0.12), (2, 0.065)):
                probe = tree.nodes.new("ShaderNodeAmbientOcclusion")
                probe.samples = samples
                probe.only_local = True
                probe.inside = channel == 2
                probe.inputs["Distance"].default_value = height * distance
                tree.links.new(probe.outputs["AO"], rgb.inputs[channel])


def bake(low, high, cage, opts, distance: float) -> dict:
    size = opts.size
    target = bpy.data.materials.new("Vinyl")
    low.data.materials.clear()
    low.data.materials.append(target)
    node = target.node_tree.nodes.new("ShaderNodeTexImage")
    target.node_tree.nodes.active = node
    activate(low)
    high.select_set(True)
    bpy.context.view_layer.update()
    maps = {}
    modes = [] if opts.mask_only else ["normal"]
    if not (opts.mask_only or opts.keep_color):
        modes.append("color")
    modes.extend(("surface", "geometry", "coverage"))
    for mode in modes:
        if mode == "coverage":
            # Record the low UV footprint independently of high-poly ray hits.
            high.select_set(False)
        elif mode != "normal":
            emission_pass(high, mode, low.dimensions.z, opts.samples)
        image = bpy.data.images.new(mode, size, size, alpha=True, float_buffer=True, is_data=True)
        node.image = image
        bpy.ops.object.bake(
            type="NORMAL" if mode == "normal" else "EMIT",
            use_selected_to_active=mode != "coverage", use_cage=mode != "coverage",
            cage_object=cage.name if mode != "coverage" else "",
            normal_space="TANGENT", normal_r="POS_X", normal_g="POS_Y", normal_b="POS_Z",
            max_ray_distance=distance, margin=0, use_clear=True, uv_layer=low.data.uv_layers[0].name,
        )
        pixels = np.empty(size * size * 4, dtype=np.float32)
        image.pixels.foreach_get(pixels)
        if not np.isfinite(pixels).all():
            raise ValueError(f"{mode}: non-finite bake samples")
        pixels = pixels.reshape(size, size, 4)
        maps[mode] = pixels[..., 3] > 0.5 if mode == "coverage" else pixels
        bpy.data.images.remove(image)
    target.node_tree.nodes.remove(node)
    return maps


def original_color(low):
    if len(low.data.materials) != 1:
        raise ValueError("--keep-color requires a single material")
    tree = low.data.materials[0].node_tree
    bsdf = next(node for node in tree.nodes if node.type == "BSDF_PRINCIPLED")
    base = bsdf.inputs["Base Color"]
    if not base.is_linked or base.links[0].from_node.type != "TEX_IMAGE":
        raise ValueError("--keep-color needs a direct base texture without color transforms")
    tex = base.links[0].from_node
    if tex.inputs["Vector"].is_linked or not tex.image or tex.image.colorspace_settings.name != "sRGB":
        raise ValueError("--keep-color needs an untransformed sRGB image on UV0")
    return tex.image


def export_actor(path: Path, low, source, color, normal) -> None:
    tree = low.data.materials[0].node_tree
    bsdf = next(node for node in tree.nodes if node.type == "BSDF_PRINCIPLED")
    bsdf.inputs["Roughness"].default_value = 0.40
    albedo = tree.nodes.new("ShaderNodeTexImage")
    albedo.image = color
    tree.links.new(albedo.outputs["Color"], bsdf.inputs["Base Color"])
    bump = tree.nodes.new("ShaderNodeTexImage")
    bump.image = normal
    transform = tree.nodes.new("ShaderNodeNormalMap")
    tree.links.new(bump.outputs["Color"], transform.inputs["Color"])
    tree.links.new(transform.outputs["Normal"], bsdf.inputs["Normal"])

    activate(low)
    low.show_only_shape_key = False
    rig = low.find_armature()
    if rig:
        rig.select_set(True)
    for obj in source.values():
        if obj.type == "EMPTY" and obj.name.startswith("Socket_") and obj.parent in (low, rig):
            obj.select_set(True)
    bpy.ops.export_scene.gltf(
        filepath=str(path), export_format="GLB", use_selection=True,
        export_texcoords=True, export_tangents=True, export_yup=True, export_skins=True,
        export_animations=False, export_morph=True, export_morph_normal=True,
        export_try_sparse_sk=True, export_vertex_color="NONE", export_all_vertex_colors=False,
    )


def edit_uv(obj, operation) -> None:
    activate(obj)
    bpy.context.scene.tool_settings.use_uv_select_sync = True
    bpy.ops.object.mode_set(mode="EDIT")
    try:
        bpy.ops.mesh.select_mode(type="FACE")
        bpy.ops.mesh.select_all(action="SELECT")
        operation()
    finally:
        bpy.ops.object.mode_set(mode="OBJECT")


def visible_front(mesh) -> np.ndarray:
    centers = array(mesh.polygons, "center", 3)
    lo = centers.min(axis=0)
    extent = np.maximum(centers.max(axis=0) - lo, 1e-6)
    x, _, z = ((centers - lo) / extent).T
    y_normal = array(mesh.polygons, "normal", 3)[:, 1]
    return (np.abs(x - 0.5) < 0.35) & (z > 0.25) & (y_normal > 0.45)


def project_proxy(low):
    # Legacy GLBs split vertices at normal/UV boundaries. Unwrap a temporary welded
    # copy and return exactly one UV per original corner, without changing the skin.
    co = array(low.data.vertices, "co", 3)
    vertices, ids = np.unique(co, axis=0, return_inverse=True)
    corners = ids.ravel()[array(low.data.loops, "vertex_index", 1, np.int32).ravel()]
    faces = [corners[p.loop_start:p.loop_start + p.loop_total].tolist() for p in low.data.polygons]
    mesh = bpy.data.meshes.new("UnwrapProxy")
    mesh.from_pydata(vertices.tolist(), [], faces)
    mesh.update()
    if mesh.validate() or len(mesh.loops) != len(low.data.loops):
        raise ValueError("Invalid topology after welding. Supply a clean low mesh.")
    obj = bpy.data.objects.new(mesh.name, mesh)
    bpy.context.scene.collection.objects.link(obj)

    def project():
        # Limit diffusion on coarse meshes where hundreds of iterations can
        # collapse the entire proxy to a point before Smart UV runs.
        bpy.ops.mesh.vertices_smooth(factor=0.25, repeat=min(200, 1 + len(vertices) // 32))
        bpy.ops.uv.smart_project(angle_limit=math.radians(70), island_margin=0.001, correct_aspect=False)

    edit_uv(obj, project)
    mesh.vertices.foreach_set("co", vertices.ravel())
    mesh.update()
    return obj


def make_atlas(low, opts) -> None:
    from bpy_extras.mesh_utils import mesh_linked_uv_islands

    if not low.data.uv_layers:
        low.data.uv_layers.new(name="Vinyl")
    if opts.uv == "seams":
        if not any(e.use_seam for e in low.data.edges):
            raise ValueError("Mark seams on the authoring mesh before --uv seams")
        obj = low
        edit_uv(obj, lambda: bpy.ops.uv.unwrap(method="ANGLE_BASED", correct_aspect=False))
    else:
        obj = project_proxy(low)

    mesh = obj.data
    edit_uv(obj, lambda: bpy.ops.uv.select_overlap(extend=False))
    overlap = [p for p in mesh.polygons if p.select]
    if overlap:
        if opts.uv == "seams":
            raise ValueError(f"{len(overlap)} overlapping UV faces. Review the seam cuts.")
        # Detach overlapping projected triangles before scaling and repacking.
        uv = array(mesh.uv_layers[0].uv, "vector", 2)
        for k, polygon in enumerate(overlap):
            uv[list(polygon.loop_indices)] += (k + 1) * 0.0002
        mesh.uv_layers[0].uv.foreach_set("vector", uv.ravel())
    edit_uv(obj, bpy.ops.uv.average_islands_scale)
    uv = array(mesh.uv_layers[0].uv, "vector", 2)
    front = visible_front(mesh)
    area = array(mesh.polygons, "area", 1).ravel()
    for faces in mesh_linked_uv_islands(mesh):
        fraction = np.average(front[faces], weights=np.maximum(1e-12, area[faces]))
        loops = [i for f in faces for i in mesh.polygons[f].loop_indices]
        uv[loops] += 0.45 * fraction * (uv[loops] - uv[loops].mean(axis=0))
    mesh.uv_layers[0].uv.foreach_set("vector", uv.ravel())
    edit_uv(obj, lambda: bpy.ops.uv.pack_islands(
        margin_method="FRACTION", margin=(opts.padding + 1) / opts.size,
        shape_method="AABB", rotate=True, rotate_method="CARDINAL",
    ))
    if obj != low:
        uv = array(mesh.uv_layers[0].uv, "vector", 2)
        low.data.uv_layers[0].uv.foreach_set("vector", uv.ravel())
        bpy.data.objects.remove(obj, do_unlink=True)
        bpy.data.meshes.remove(mesh)
    low.data.update()


def uv_stats(mesh, size: int) -> dict:
    from bpy_extras.mesh_utils import mesh_linked_uv_islands

    if not mesh.uv_layers:
        return {}
    mesh.calc_loop_triangles()
    uv = array(mesh.uv_layers[0].uv, "vector", 2)
    if not np.isfinite(uv).all():
        raise ValueError("UV0 has non-finite coordinates")
    triangles = uv[array(mesh.loop_triangles, "loops", 3, np.int32)]
    a, b = triangles[:, 1] - triangles[:, 0], triangles[:, 2] - triangles[:, 0]
    area = 0.5 * np.abs(a[:, 0] * b[:, 1] - a[:, 1] * b[:, 0])
    world = array(mesh.loop_triangles, "area", 1).ravel()
    front = visible_front(mesh)[array(mesh.loop_triangles, "polygon_index", 1, np.int32).ravel()]
    ratio = None
    if front.any() and (~front).any() and world[front].sum() and area[~front].sum():
        ratio = math.sqrt((area[front].sum() / world[front].sum()) * (world[~front].sum() / area[~front].sum()))
    charts = mesh_linked_uv_islands(mesh)
    # A conservative gutter bound for rectangular atlas cells. With irregular
    # nesting this may be zero even if the actual chart silhouettes don't touch.
    bounds = []
    for faces in charts:
        points = uv[[i for f in faces for i in mesh.polygons[f].loop_indices]]
        bounds.append((points.min(axis=0), points.max(axis=0)))
    boxes = np.asarray(bounds)
    gap = 1.0
    for i, (lo, hi) in enumerate(boxes[:-1]):
        others = boxes[i + 1:]
        separation = np.maximum(others[:, 0] - hi, lo - others[:, 1])
        gap = min(gap, float(separation.max(axis=1).min()))
        if gap <= 0:
            break
    return {
        "charts": len(charts),
        "box_gap_pixels": round(max(0, gap) * size, 3) if len(charts) > 1 else None,
        "front_density_ratio": round(ratio, 3) if ratio is not None else None,
        "collapsed_triangles": int((area < 1e-10).sum()),
        "edge_pixels": round(float(min(uv.min(), 1 - uv.max()) * size), 3),
        "triangle_area": round(float(area.sum()), 5),
    }


def run(opts, directory: Path) -> None:
    if not bpy.app.background:
        raise RuntimeError("Use a fresh Blender background process")
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.device = "CPU"
    scene.cycles.samples = 1
    scene.cycles.use_denoising = False
    source = load_file(opts.input)
    low = get_mesh(source, opts.low_object, "low")
    if low.data.uv_layers:
        low.data.uv_layers.active_index = 0
        low.data.uv_layers[0].active_render = True
    if any(m.type != "ARMATURE" and m.show_render for m in low.modifiers):
        raise ValueError("Apply low-poly geometry modifiers before baking")
    if not math.isfinite(low.dimensions.z) or low.dimensions.z <= 0:
        raise ValueError("Expected a standing mesh in Blender +Z up, +Y forward")
    if opts.high or opts.high_object:
        high = get_mesh(load_file(opts.high) if opts.high else source, opts.high_object, "high")
        if high is low:
            raise ValueError("Choose separate low and high objects")
    else:
        high = copy_mesh(low, "Reference")
    if not high.data.materials:
        high.data.materials.append(bpy.data.materials.new("Vinyl"))
    if low.data == high.data:
        low.data = low.data.copy()
    distance = low.dimensions.z * (opts.cage or (0.003 if opts.high or opts.high_object else 0.001))
    cage = make_cage(low, source, opts, distance)
    if high == cage:
        raise ValueError("Reference and cage must be different objects")
    if opts.cage_object:
        def points(obj):
            return np.array([obj.matrix_world @ v.co for v in obj.data.vertices])

        distance = float(np.max(np.linalg.norm(points(cage) - points(low), axis=1)))
        if distance <= 0:
            raise ValueError("The custom cage has no offset from the low mesh")

    name = opts.input.stem
    before = uv_stats(low.data, opts.size)
    if opts.uv != "keep":
        make_atlas(low, opts)
    after = uv_stats(low.data, opts.size) if opts.uv != "keep" else before.copy()
    if not after or after["edge_pixels"] < -0.001:
        raise ValueError("Expected UV0 entirely within [0,1]. Supply seams or use --uv project.")
    edit_uv(low, lambda: bpy.ops.uv.select_overlap(extend=False))
    after["overlapping_faces"] = sum(1 for p in low.data.polygons if p.select)
    gap = after["box_gap_pixels"]
    if opts.strict and (
        after["collapsed_triangles"] or after["overlapping_faces"]
        or after["edge_pixels"] + 0.001 < opts.padding
        or (gap is not None and gap + 0.001 < 2 * opts.padding)
    ):
        raise ValueError(f"Invalid atlas for {opts.padding}px padding: {after}")
    original = original_color(low) if opts.keep_color else None
    maps = bake(low, high, cage, opts, distance * 2.5)
    covered = maps["geometry"][..., 3] > 0.5
    donors = bleed_indices(covered, opts.padding)
    footprint = maps["coverage"]
    missed = int((footprint & ~covered).sum())
    unfilled = int((footprint & (donors < 0)).sum())
    if opts.strict and (unfilled or missed > 0.01 * footprint.sum()):
        raise ValueError(f"{missed} projection misses ({unfilled} beyond bleed). Check the cage.")
    if opts.regions:
        apply_regions(maps["surface"], json.loads(opts.regions.read_text(encoding="utf-8")))
    mask = pack_mask(maps["geometry"], maps["surface"])
    padded = extend(mask, donors, (1.0, 0.4, 0.5, 0.0))
    mask_path = directory / f"{name}_mask.png"
    write_image(mask_path, reduce_mask(padded, opts.mask_size))
    report = {
        "actor": name, "size": opts.size, "mask_size": opts.mask_size, "padding": opts.padding,
        "cage_offset": round(distance, 6), "uv_before": before, "uv_after": after,
        "covered_fraction": round(float(covered.mean()), 6),
        "uv_texels": int(footprint.sum()), "missed": missed, "unfilled": unfilled,
        "mask_mean": np.mean(mask[covered], axis=0, dtype=np.float64).round(4).tolist(),
    }
    if not opts.mask_only:
        normal = tangent_rgb(maps["normal"][..., :3])
        report["backfacing_texels"] = int(np.sum(covered & (maps["normal"][..., 2] <= 0.5)))
        base_image = original
        if not original:
            color = srgb(maps["color"][..., :3])
            base_image = write_image(directory / f"{name}_base.png", extend(color, donors, (0.5,) * 3), color=True)
        normal_image = write_image(directory / f"{name}_normal.png", extend(normal, donors, (0.5, 0.5, 1.0)))
        model_path = directory / f"{name}.glb"
        export_actor(model_path, low, source, base_image, normal_image)
        if opts.embed_mask:
            model_path.write_bytes(embed_mask(model_path.read_bytes(), mask_path.read_bytes()))
    (directory / f"{name}_bake.json").write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
    print(json.dumps(report))


def main() -> None:
    opts = parse_args(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
    opts.output.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(dir=opts.output.resolve()) as temp:
        run(opts, Path(temp))
        for result in Path(temp).iterdir():
            result.replace(opts.output / result.name)


if __name__ == "__main__":
    main()
