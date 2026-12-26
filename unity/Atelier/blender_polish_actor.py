"""Headless Blender 5.3 actor cleanup, orientation, decimation, rigging and socket builder.

Coordinate System & Unity ``glTFast`` Orientation Proof:
1. Standard glTF 2.0 (including raw Hunyuan 3D ``.glb`` output) defines ``+Y`` up and
   ``+Z`` as character front.
2. Blender's glTF importer/exporter (``export_yup=True``) maps Blender ``(x_b, y_b, z_b)``
   to glTF ``(x_g, y_g, z_g) = (x_b, z_b, -y_b)``. Consequently, a raw glTF ``+Z`` front
   imports into Blender facing ``-Y`` ``(0, -1, 0)`` with ``+Z`` up.
3. Unity ``com.unity.cloud.gltfast`` v6.22 converts right-handed glTF ``(x_g, y_g, z_g)``
   into left-handed Unity coordinates by negating X only: ``(x_u, y_u, z_u) = (-x_g, y_g, z_g)``
   (verified in ``GLTFast.CachedFunction`` and ``NodeExtension``). Thus glTF ``+Z`` becomes
   Unity ``+Z``, and glTF ``-Z`` becomes Unity ``-Z``.
4. OpenCampus ``ExploreWalker`` treats Unity local ``-Z`` ``(0, 0, -1)`` as the character's
   front face (``course = Atan2(-travel.x, -travel.z)``), ``+Y`` as up, and ``+X`` as the
   character's anatomical left.
5. Therefore, rotating a standard glTF/Hunyuan character by ``--yaw-deg 180.0`` (default when
   ``--face-negative-z`` is enabled) around Blender ``+Z`` orients its front toward Blender
   ``+Y`` -> glTF ``-Z`` -> Unity local ``-Z`` ``(0, 0, -1)``. In that post-rotation Blender
   frame, the character's anatomical left (``LeftUpperArm``, ``LeftUpperLeg``, ``EarL``, ``Socket_HandL``) lies
   on Blender ``-X`` -> glTF ``-X`` -> Unity ``+X``, and anatomical right lies on Blender
   ``+X`` -> glTF ``+X`` -> Unity ``-X``.

Invocation::

    blender -b --factory-startup --python-exit-code 1 -P Atelier/blender_polish_actor.py -- \
        --input /tmp/raw.glb --output /tmp/out.glb --kind naiwa --height 0.92 --max-tris 16000
"""
from __future__ import annotations

import argparse
import math
import sys
from pathlib import Path

import bmesh
import bpy
import numpy as np
from mathutils import Matrix, Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))
from actor_rig import PROFILES, bind_actor

_ISLAND_FRACTION_THRESHOLD = 0.005
_MAX_SKIN_INFLUENCES = 4
_MIN_WEIGHT_EPSILON = 1e-4
_HELPER_COLLECTION_NAME = "glTF_not_exported"


def _parse_args(argv: list[str]) -> argparse.Namespace:
    script_args = argv[argv.index("--") + 1 :] if "--" in argv else []
    parser = argparse.ArgumentParser(
        description="Polish, normalize, decimate, rig, and socket a 3D GLB asset for OpenCampus."
    )
    parser.add_argument("--input", type=Path, required=True, help="Source .glb file path")
    parser.add_argument("--output", type=Path, required=True, help="Destination .glb file path")
    parser.add_argument(
        "--kind",
        choices=("naiwa", "cat", "prop"),
        required=True,
        help="Asset archetype controlling armature bones and socket generation",
    )
    parser.add_argument(
        "--rig-profile",
        choices=sorted(PROFILES),
        help="Preview an original fused sculpt with calibrated cast landmarks. See ActorRig.md.",
    )
    parser.add_argument(
        "--height",
        type=float,
        required=True,
        help="Normalized vertical Y height in meters in the exported glTF/Unity space",
    )
    parser.add_argument(
        "--max-tris",
        type=int,
        required=True,
        help="Maximum triangle budget; DECIMATE runs only when triangle count exceeds this cap",
    )
    parser.add_argument(
        "--face-negative-z",
        action=argparse.BooleanOptionalAction,
        default=True,
        help="Target Unity local -Z as character front (default: True)",
    )
    parser.add_argument(
        "--yaw-deg",
        type=float,
        default=None,
        help="Yaw rotation in degrees around vertical up axis (defaults to 180.0 when --face-negative-z else 0.0)",
    )
    parser.add_argument(
        "--max-tex-size",
        type=int,
        default=1024,
        help="Maximum embedded texture dimension in pixels (0 disables downscaling)",
    )
    parser.add_argument(
        "--drop-metallic-roughness",
        action=argparse.BooleanOptionalAction,
        default=False,
        help="Detach metallic-roughness texture map when target shader uses uniform satin roughness",
    )
    parser.add_argument(
        "--bisect-bottom-frac",
        type=float,
        default=0.0,
        help="Optional fraction [0.0, 0.45] of raw Z height to slice off bottom pedestal/coaster",
    )
    args = parser.parse_args(script_args)

    if args.rig_profile:
        expected = "naiwa" if args.rig_profile.startswith("naiwa_") else "cat"
        if args.kind != expected:
            raise ValueError(f"{args.rig_profile} requires --kind {expected}")
    if not args.input.is_file():
        raise FileNotFoundError(f"Input GLB not found: {args.input}")
    if not math.isfinite(args.height) or args.height <= 0.0:
        raise ValueError(f"--height must be positive and finite, got {args.height}")
    if args.max_tris < 4:
        raise ValueError(f"--max-tris must be >= 4, got {args.max_tris}")
    if args.yaw_deg is not None and not math.isfinite(args.yaw_deg):
        raise ValueError(f"--yaw-deg must be finite, got {args.yaw_deg}")
    if args.max_tex_size < 0:
        raise ValueError(f"--max-tex-size must be >= 0, got {args.max_tex_size}")
    if not (0.0 <= args.bisect_bottom_frac <= 0.45):
        raise ValueError(f"--bisect-bottom-frac must be in [0.0, 0.45], got {args.bisect_bottom_frac}")
    return args


def _collect_imported_meshes() -> list[bpy.types.Object]:
    helper_objects: set[str] = set()
    helper_col = bpy.data.collections.get(_HELPER_COLLECTION_NAME)
    if helper_col is not None:
        helper_objects = {obj.name for obj in helper_col.all_objects}

    meshes: list[bpy.types.Object] = []
    for obj in list(bpy.context.scene.objects):
        if obj.name in helper_objects:
            continue
        if obj.type == "MESH" and obj.data is not None and len(obj.data.vertices) > 0:
            meshes.append(obj)
    return meshes


def _import_and_join_meshes(input_path: Path) -> bpy.types.Object:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.unit_settings.system = "METRIC"
    bpy.ops.import_scene.gltf(filepath=str(input_path))

    mesh_objects = _collect_imported_meshes()
    if not mesh_objects:
        raise RuntimeError(f"Imported GLB contains no non-empty mesh objects: {input_path}")

    for obj in mesh_objects:
        world_matrix = obj.matrix_world.copy()
        obj.parent = None
        obj.matrix_world = world_matrix
        for mod in list(obj.modifiers):
            if mod.type == "ARMATURE":
                obj.modifiers.remove(mod)
        obj.vertex_groups.clear()

    keep_names = {obj.name for obj in mesh_objects}
    for obj in list(bpy.data.objects):
        if obj.name not in keep_names:
            bpy.data.objects.remove(obj, do_unlink=True)
    helper_col = bpy.data.collections.get(_HELPER_COLLECTION_NAME)
    if helper_col is not None:
        bpy.data.collections.remove(helper_col)

    bpy.ops.object.select_all(action="DESELECT")
    for obj in mesh_objects:
        if obj.name not in bpy.context.scene.collection.objects:
            bpy.context.scene.collection.objects.link(obj)
        obj.select_set(True)
    bpy.context.view_layer.objects.active = mesh_objects[0]

    if len(mesh_objects) > 1:
        bpy.ops.object.join()

    joined = bpy.context.view_layer.objects.active
    if joined is None or joined.type != "MESH":
        raise RuntimeError("Failed to join imported mesh objects")
    joined.name = "ActorMesh"
    joined.data.name = "ActorMesh"
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    return joined


def _weld_and_purge_loose_geometry(mesh_obj: bpy.types.Object, *, weld: bool) -> None:
    mesh = mesh_obj.data
    if len(mesh.vertices) == 0:
        return
    bm = bmesh.new()
    bm.from_mesh(mesh)
    if weld:
        bmesh.ops.remove_doubles(bm, verts=list(bm.verts), dist=1e-5)
    loose_edges = [edge for edge in bm.edges if not edge.link_faces]
    if loose_edges:
        bmesh.ops.delete(bm, geom=loose_edges, context="EDGES")
    loose_verts = [vert for vert in bm.verts if not vert.link_faces]
    if loose_verts:
        bmesh.ops.delete(bm, geom=loose_verts, context="VERTS")
    bm.normal_update()
    bm.to_mesh(mesh)
    bm.free()
    mesh.update()


def _prune_tiny_floating_islands(mesh_obj: bpy.types.Object) -> int:
    mesh = mesh_obj.data
    total_verts = len(mesh.vertices)
    if total_verts == 0:
        raise RuntimeError("Mesh has zero vertices before island cleanup")

    coords = np.empty(total_verts * 3, dtype=np.float64)
    mesh.vertices.foreach_get("co", coords)
    coords_3d = coords.reshape((total_verts, 3))
    vmin = coords_3d.min(axis=0)
    vmax = coords_3d.max(axis=0)
    overall_diag = float(np.linalg.norm(vmax - vmin))
    if overall_diag <= 1e-9:
        return 0

    # Group coincident 3D vertex positions so flat-shaded split normals and UV seams
    # stay unified as a single geometric surface while genuine floating islands separate.
    weld_eps = max(overall_diag * 1e-5, 1e-7)
    quantized = np.round((coords_3d - vmin) / weld_eps).astype(np.int64)
    _, pos_ids = np.unique(quantized, axis=0, return_inverse=True)
    num_unique_pos = int(pos_ids.max()) + 1

    parent = list(range(num_unique_pos))

    def _find(node: int) -> int:
        while parent[node] != node:
            parent[node] = parent[parent[node]]
            node = parent[node]
        return node

    num_edges = len(mesh.edges)
    if num_edges > 0:
        edge_verts = np.empty(num_edges * 2, dtype=np.int32)
        mesh.edges.foreach_get("vertices", edge_verts)
        pos_u = pos_ids[edge_verts[0::2]].tolist()
        pos_v = pos_ids[edge_verts[1::2]].tolist()
        for pu, pv in zip(pos_u, pos_v):
            ru = _find(pu)
            rv = _find(pv)
            if ru != rv:
                parent[rv] = ru

    components_by_root: dict[int, list[int]] = {}
    for vert_idx, pid in enumerate(pos_ids.tolist()):
        root = _find(pid)
        components_by_root.setdefault(root, []).append(vert_idx)

    components = list(components_by_root.values())
    if len(components) <= 1:
        return 0

    largest_idx = max(range(len(components)), key=lambda idx: len(components[idx]))
    debris_indices: list[int] = []
    removed_islands = 0
    for idx, comp in enumerate(components):
        if idx == largest_idx:
            continue
        comp_pts = coords_3d[comp]
        comp_diag = float(np.linalg.norm(comp_pts.max(axis=0) - comp_pts.min(axis=0)))
        too_few_verts = len(comp) < (_ISLAND_FRACTION_THRESHOLD * total_verts)
        too_small_diag = comp_diag < (_ISLAND_FRACTION_THRESHOLD * overall_diag)
        if too_few_verts or too_small_diag:
            debris_indices.extend(comp)
            removed_islands += 1

    if debris_indices:
        bm = bmesh.new()
        bm.from_mesh(mesh)
        bm.verts.ensure_lookup_table()
        debris_verts = [bm.verts[i] for i in debris_indices]
        bmesh.ops.delete(bm, geom=debris_verts, context="VERTS")
        bm.normal_update()
        bm.to_mesh(mesh)
        bm.free()
        mesh.update()

    return removed_islands


def _read_vertices_np(mesh: bpy.types.Mesh) -> np.ndarray:
    count = len(mesh.vertices)
    if count == 0:
        raise RuntimeError("Mesh became empty during processing")
    buf = np.empty(count * 3, dtype=np.float64)
    mesh.vertices.foreach_get("co", buf)
    return buf.reshape((count, 3))


def _apply_yaw_and_normalize_bounds(
    mesh_obj: bpy.types.Object,
    *,
    yaw_deg: float,
    target_height_m: float,
) -> tuple[np.ndarray, float, float]:
    mesh = mesh_obj.data
    if abs(yaw_deg) > 1e-9:
        mesh.transform(Matrix.Rotation(math.radians(yaw_deg), 4, "Z"))

    verts = _read_vertices_np(mesh)
    vmin = verts.min(axis=0)
    vmax = verts.max(axis=0)
    raw_height = float(vmax[2] - vmin[2])
    if raw_height <= 1e-9:
        raise RuntimeError(f"Mesh vertical extent is degenerate ({raw_height})")

    scale = target_height_m / raw_height
    center_x = 0.5 * float(vmin[0] + vmax[0])
    center_y = 0.5 * float(vmin[1] + vmax[1])
    min_z = float(vmin[2])

    normalized = np.empty_like(verts)
    normalized[:, 0] = (verts[:, 0] - center_x) * scale
    normalized[:, 1] = (verts[:, 1] - center_y) * scale
    normalized[:, 2] = (verts[:, 2] - min_z) * scale
    normalized[:, 2] -= float(normalized[:, 2].min())

    mesh.vertices.foreach_set("co", normalized.astype(np.float32).ravel())
    mesh.update()
    mesh_obj.matrix_world = Matrix.Identity(4)

    final_verts = _read_vertices_np(mesh)
    fmin = final_verts.min(axis=0)
    fmax = final_verts.max(axis=0)
    half_w = max(float(fmax[0]), float(-fmin[0]), 0.05 * target_height_m)
    half_d = max(float(fmax[1]), float(-fmin[1]), 0.05 * target_height_m)
    return final_verts, half_w, half_d


def _count_triangles(mesh: bpy.types.Mesh) -> int:
    mesh.calc_loop_triangles()
    return len(mesh.loop_triangles)


def _decimate_if_needed(mesh_obj: bpy.types.Object, *, max_tris: int) -> tuple[int, int]:
    mesh = mesh_obj.data
    initial_tris = _count_triangles(mesh)
    if initial_tris <= max_tris:
        return initial_tris, initial_tris

    bpy.ops.object.select_all(action="DESELECT")
    mesh_obj.select_set(True)
    bpy.context.view_layer.objects.active = mesh_obj

    safety_factors = (0.985, 0.95, 0.90)
    current_tris = initial_tris
    for factor in safety_factors:
        if current_tris <= max_tris:
            break
        ratio = max(0.001, min(1.0, (max_tris * factor) / current_tris))
        modifier = mesh_obj.modifiers.new(name="PolishDecimate", type="DECIMATE")
        modifier.decimate_type = "COLLAPSE"
        modifier.ratio = ratio
        modifier.use_collapse_triangulate = True
        modifier.delimit = {"UV"}
        bpy.ops.object.modifier_apply(modifier=modifier.name)
        current_tris = _count_triangles(mesh_obj.data)

    return initial_tris, current_tris


def _bone_specs_for_kind(
    *,
    kind: str,
    height: float,
    half_w: float,
    half_d: float,
    front_sign: float,
) -> list[tuple[str, str | None, tuple[float, float, float], tuple[float, float, float]]]:
    left_x = -front_sign
    right_x = front_sign
    h = height

    specs: list[
        tuple[str, str | None, tuple[float, float, float], tuple[float, float, float]]
    ] = [
        ("Root", None, (0.0, 0.0, 0.0), (0.0, 0.0, 0.12 * h)),
        ("Hips", "Root", (0.0, 0.0, 0.22 * h), (0.0, 0.0, 0.34 * h)),
        ("Belly", "Hips", (0.0, 0.0, 0.34 * h), (0.0, 0.0, 0.50 * h)),
        ("Chest", "Belly", (0.0, 0.0, 0.50 * h), (0.0, 0.0, 0.64 * h)),
        ("Head", "Chest", (0.0, 0.0, 0.64 * h), (0.0, 0.0, 0.90 * h)),
        (
            "ArmL",
            "Chest",
            (left_x * 0.44 * half_w, 0.0, 0.58 * h),
            (left_x * 0.88 * half_w, front_sign * 0.06 * half_d, 0.42 * h),
        ),
        (
            "ArmR",
            "Chest",
            (right_x * 0.44 * half_w, 0.0, 0.58 * h),
            (right_x * 0.88 * half_w, front_sign * 0.06 * half_d, 0.42 * h),
        ),
        (
            "LegL",
            "Hips",
            (left_x * 0.32 * half_w, 0.0, 0.22 * h),
            (left_x * 0.34 * half_w, 0.0, 0.02 * h),
        ),
        (
            "LegR",
            "Hips",
            (right_x * 0.32 * half_w, 0.0, 0.22 * h),
            (right_x * 0.34 * half_w, 0.0, 0.02 * h),
        ),
    ]
    if kind == "cat":
        specs.extend(
            [
                (
                    "Tail",
                    "Hips",
                    (0.0, -front_sign * 0.44 * half_d, 0.24 * h),
                    (0.0, -front_sign * 0.94 * half_d, 0.36 * h),
                ),
                (
                    "EarL",
                    "Head",
                    (left_x * 0.40 * half_w, 0.0, 0.86 * h),
                    (left_x * 0.54 * half_w, 0.0, 0.99 * h),
                ),
                (
                    "EarR",
                    "Head",
                    (right_x * 0.40 * half_w, 0.0, 0.86 * h),
                    (right_x * 0.54 * half_w, 0.0, 0.99 * h),
                ),
            ]
        )
    return specs


def _segment_distance_sq(
    points: np.ndarray,
    seg_a: np.ndarray,
    seg_b: np.ndarray,
) -> np.ndarray:
    ab = seg_b - seg_a
    ab_len_sq = float(np.dot(ab, ab))
    if ab_len_sq <= 1e-12:
        diff = points - seg_a
        return np.einsum("ij,ij->i", diff, diff)
    t = np.clip(((points - seg_a) @ ab) / ab_len_sq, 0.0, 1.0)
    proj = seg_a + np.outer(t, ab)
    diff = points - proj
    return np.einsum("ij,ij->i", diff, diff)


def _compute_analytic_weights(
    verts: np.ndarray,
    bone_specs: list[
        tuple[str, str | None, tuple[float, float, float], tuple[float, float, float]]
    ],
    *,
    kind: str,
    height: float,
    half_w: float,
    half_d: float,
    front_sign: float,
) -> tuple[list[str], np.ndarray]:
    deform_specs = [spec for spec in bone_specs if spec[0] != "Root"]
    deform_names = [spec[0] for spec in deform_specs]

    n_verts = len(verts)
    n_bones = len(deform_specs)
    weights = np.zeros((n_verts, n_bones), dtype=np.float64)

    left_x = -front_sign
    right_x = front_sign
    x = verts[:, 0]
    y = verts[:, 1]
    z_norm = np.clip(verts[:, 2] / height, 0.0, 1.0)

    sigma_map: dict[str, float] = {
        "Hips": 0.16 * height,
        "Belly": 0.18 * height,
        "Chest": 0.17 * height,
        "Head": 0.24 * height,
        "ArmL": 0.13 * height,
        "ArmR": 0.13 * height,
        "LegL": 0.13 * height,
        "LegR": 0.13 * height,
        "Tail": 0.12 * height,
        "EarL": 0.10 * height,
        "EarR": 0.10 * height,
    }

    for col, (name, _parent, head_pt, tail_pt) in enumerate(deform_specs):
        seg_a = np.asarray(head_pt, dtype=np.float64)
        seg_b = np.asarray(tail_pt, dtype=np.float64)
        dist_sq = _segment_distance_sq(verts, seg_a, seg_b)
        sigma = max(sigma_map.get(name, 0.15 * height), 1e-4)
        kernel = np.exp(-0.5 * dist_sq / (sigma * sigma)) + (
            1e-3 / (1.0 + dist_sq / (sigma * sigma))
        )

        if name == "ArmL":
            side_gate = 1.0 / (
                1.0 + np.exp(-((left_x * x) - 0.36 * half_w) / (0.08 * half_w))
            )
            band_gate = np.exp(-0.5 * ((z_norm - 0.49) / 0.14) ** 2)
            kernel *= side_gate * band_gate
        elif name == "ArmR":
            side_gate = 1.0 / (
                1.0 + np.exp(-((right_x * x) - 0.36 * half_w) / (0.08 * half_w))
            )
            band_gate = np.exp(-0.5 * ((z_norm - 0.49) / 0.14) ** 2)
            kernel *= side_gate * band_gate
        elif name == "LegL":
            side_gate = 1.0 / (1.0 + np.exp(-(left_x * x) / (0.06 * half_w)))
            low_gate = 1.0 / (1.0 + np.exp((z_norm - 0.24) / 0.045))
            kernel *= side_gate * low_gate
        elif name == "LegR":
            side_gate = 1.0 / (1.0 + np.exp(-(right_x * x) / (0.06 * half_w)))
            low_gate = 1.0 / (1.0 + np.exp((z_norm - 0.24) / 0.045))
            kernel *= side_gate * low_gate
        elif name == "Head":
            head_gate = 1.0 / (1.0 + np.exp(-(z_norm - 0.61) / 0.05))
            kernel *= 1.35 * head_gate
        elif name == "Tail" and kind == "cat":
            back_gate = 1.0 / (
                1.0 + np.exp(-((-front_sign * y) - 0.38 * half_d) / (0.08 * half_d))
            )
            band_gate = np.exp(-0.5 * ((z_norm - 0.30) / 0.14) ** 2)
            kernel *= 1.6 * back_gate * band_gate
        elif name == "EarL" and kind == "cat":
            top_gate = 1.0 / (1.0 + np.exp(-(z_norm - 0.86) / 0.035))
            side_gate = 1.0 / (
                1.0 + np.exp(-((left_x * x) - 0.22 * half_w) / (0.07 * half_w))
            )
            kernel *= 1.5 * top_gate * side_gate
        elif name == "EarR" and kind == "cat":
            top_gate = 1.0 / (1.0 + np.exp(-(z_norm - 0.86) / 0.035))
            side_gate = 1.0 / (
                1.0 + np.exp(-((right_x * x) - 0.22 * half_w) / (0.07 * half_w))
            )
            kernel *= 1.5 * top_gate * side_gate

        weights[:, col] = kernel

    if n_bones > _MAX_SKIN_INFLUENCES:
        keep_idx = np.argpartition(weights, -_MAX_SKIN_INFLUENCES, axis=1)[
            :, -_MAX_SKIN_INFLUENCES:
        ]
        trimmed = np.zeros_like(weights)
        rows = np.arange(n_verts)[:, None]
        trimmed[rows, keep_idx] = weights[rows, keep_idx]
        weights = trimmed

    weights[weights < _MIN_WEIGHT_EPSILON] = 0.0
    row_sums = weights.sum(axis=1, keepdims=True)
    zero_rows = (row_sums[:, 0] <= 0.0) | ~np.isfinite(row_sums[:, 0])
    if np.any(zero_rows):
        hips_col = deform_names.index("Hips")
        weights[zero_rows, :] = 0.0
        weights[zero_rows, hips_col] = 1.0
        row_sums = weights.sum(axis=1, keepdims=True)

    weights /= row_sums
    return deform_names, weights


def _build_armature_and_weights(
    mesh_obj: bpy.types.Object,
    verts: np.ndarray,
    *,
    kind: str,
    height: float,
    half_w: float,
    half_d: float,
    front_sign: float,
) -> bpy.types.Object:
    bone_specs = _bone_specs_for_kind(
        kind=kind,
        height=height,
        half_w=half_w,
        half_d=half_d,
        front_sign=front_sign,
    )

    arm_data = bpy.data.armatures.new("ActorArmature")
    arm_obj = bpy.data.objects.new("ActorArmature", arm_data)
    bpy.context.scene.collection.objects.link(arm_obj)
    bpy.ops.object.select_all(action="DESELECT")
    arm_obj.select_set(True)
    bpy.context.view_layer.objects.active = arm_obj

    bpy.ops.object.mode_set(mode="EDIT")
    created_bones: dict[str, bpy.types.EditBone] = {}
    for bone_name, parent_name, head_pt, tail_pt in bone_specs:
        ebone = arm_data.edit_bones.new(bone_name)
        ebone.head = Vector(head_pt)
        ebone.tail = Vector(tail_pt)
        ebone.use_connect = False
        if parent_name is not None:
            ebone.parent = created_bones[parent_name]
        created_bones[bone_name] = ebone
    bpy.ops.object.mode_set(mode="OBJECT")

    mesh_obj.vertex_groups.clear()
    vgroups: dict[str, bpy.types.VertexGroup] = {
        spec[0]: mesh_obj.vertex_groups.new(name=spec[0]) for spec in bone_specs
    }

    deform_names, weights = _compute_analytic_weights(
        verts,
        bone_specs,
        kind=kind,
        height=height,
        half_w=half_w,
        half_d=half_d,
        front_sign=front_sign,
    )

    for col, bone_name in enumerate(deform_names):
        vg = vgroups[bone_name]
        col_weights = weights[:, col]
        nonzero_indices = np.flatnonzero(col_weights > 0.0)
        for vert_idx in nonzero_indices.tolist():
            vg.add([vert_idx], float(col_weights[vert_idx]), "REPLACE")

    mesh_obj.parent = arm_obj
    mesh_obj.matrix_parent_inverse = arm_obj.matrix_world.inverted()
    arm_mod = mesh_obj.modifiers.new(name="ActorSkin", type="ARMATURE")
    arm_mod.object = arm_obj
    arm_mod.use_vertex_groups = True
    return arm_obj


def _compute_socket_targets(
    verts: np.ndarray,
    *,
    height: float,
    half_w: float,
    half_d: float,
    front_sign: float,
) -> list[tuple[str, str, tuple[float, float, float]]]:
    left_x = -front_sign
    right_x = front_sign
    x = verts[:, 0]
    y = verts[:, 1]
    z = verts[:, 2]

    face_mask = (z >= 0.66 * height) & (z <= 0.86 * height) & (np.abs(x) <= 0.36 * half_w)
    if np.any(face_mask):
        face_front = float(np.max(front_sign * y[face_mask]))
    else:
        face_front = 0.82 * half_d

    back_mask = (z >= 0.36 * height) & (z <= 0.60 * height) & (np.abs(x) <= 0.36 * half_w)
    if np.any(back_mask):
        back_depth = float(np.max(-front_sign * y[back_mask]))
    else:
        back_depth = 0.82 * half_d

    def _hand_spot(side_sign: float) -> tuple[float, float, float]:
        arm_mask = (
            (z >= 0.30 * height)
            & (z <= 0.64 * height)
            & ((side_sign * x) >= 0.58 * half_w)
        )
        if np.count_nonzero(arm_mask) >= 4:
            arm_pts = verts[arm_mask]
            reach = side_sign * arm_pts[:, 0]
            threshold = float(np.quantile(reach, 0.82))
            tip_pts = arm_pts[reach >= threshold]
            centroid = tip_pts.mean(axis=0)
            return (float(centroid[0]), float(centroid[1]), float(centroid[2]))
        return (
            side_sign * 0.88 * half_w,
            front_sign * 0.08 * half_d,
            0.42 * height,
        )

    return [
        ("Socket_HeadTop", "Head", (0.0, 0.0, 0.995 * height)),
        (
            "Socket_Face",
            "Head",
            (0.0, front_sign * (face_front + 0.012 * height), 0.76 * height),
        ),
        (
            "Socket_Neck",
            "Chest",
            (0.0, front_sign * 0.14 * half_d, 0.61 * height),
        ),
        (
            "Socket_Back",
            "Chest",
            (0.0, -front_sign * (back_depth + 0.012 * height), 0.49 * height),
        ),
        ("Socket_HandL", "ArmL", _hand_spot(left_x)),
        ("Socket_HandR", "ArmR", _hand_spot(right_x)),
    ]


def _create_sockets(
    arm_obj: bpy.types.Object,
    verts: np.ndarray,
    *,
    height: float,
    half_w: float,
    half_d: float,
    front_sign: float,
) -> list[bpy.types.Object]:
    targets = _compute_socket_targets(
        verts,
        height=height,
        half_w=half_w,
        half_d=half_d,
        front_sign=front_sign,
    )
    sockets: list[bpy.types.Object] = []
    for socket_name, bone_name, world_pos in targets:
        empty = bpy.data.objects.new(socket_name, None)
        empty.empty_display_type = "PLAIN_AXES"
        empty.empty_display_size = 0.04 * height
        bpy.context.scene.collection.objects.link(empty)

        bone = arm_obj.data.bones[bone_name]
        bone_tail_matrix = (
            arm_obj.matrix_world
            @ Matrix.Translation(bone.tail_local - bone.head_local)
            @ bone.matrix_local
        )
        empty.parent = arm_obj
        empty.parent_type = "BONE"
        empty.parent_bone = bone_name
        empty.matrix_parent_inverse = bone_tail_matrix.inverted()
        empty.matrix_world = Matrix.Translation(Vector(world_pos))
        sockets.append(empty)

    bpy.context.view_layer.update()
    return sockets


def _bisect_bottom_pedestal(mesh_obj: bpy.types.Object, *, frac: float) -> None:
    if frac <= 0.0:
        return
    verts = _read_vertices_np(mesh_obj.data)
    z_min = float(verts[:, 2].min())
    z_max = float(verts[:, 2].max())
    cut_z = z_min + frac * (z_max - z_min)

    bm = bmesh.new()
    bm.from_mesh(mesh_obj.data)
    geom = list(bm.verts) + list(bm.edges) + list(bm.faces)
    res = bmesh.ops.bisect_plane(
        bm,
        geom=geom,
        dist=1e-5,
        plane_co=Vector((0.0, 0.0, cut_z)),
        plane_no=Vector((0.0, 0.0, 1.0)),
        clear_inner=True,
        clear_outer=False,
    )
    cut_edges = [ele for ele in res.get("geom_cut", []) if isinstance(ele, bmesh.types.BMEdge)]
    if cut_edges:
        bmesh.ops.holes_fill(bm, edges=cut_edges, sides=0)
    bm.normal_update()
    bm.to_mesh(mesh_obj.data)
    bm.free()
    mesh_obj.data.update()


def _optimize_textures_and_shading(
    mesh_obj: bpy.types.Object,
    *,
    max_tex_size: int,
    drop_metallic_roughness: bool,
) -> None:
    mesh = mesh_obj.data
    if hasattr(mesh, "has_custom_normals") and mesh.has_custom_normals:
        bpy.ops.object.select_all(action="DESELECT")
        mesh_obj.select_set(True)
        bpy.context.view_layer.objects.active = mesh_obj
        bpy.ops.mesh.customdata_custom_splitnormals_clear()
    for poly in mesh.polygons:
        poly.use_smooth = True
    mesh.update()

    # Apply area-weighted smooth normals so curved vinyl silhouettes shade without flat facets.
    bpy.ops.object.select_all(action="DESELECT")
    mesh_obj.select_set(True)
    bpy.context.view_layer.objects.active = mesh_obj
    wn_mod = mesh_obj.modifiers.new(name="SmoothWeightedNormal", type="WEIGHTED_NORMAL")
    wn_mod.keep_sharp = False
    bpy.ops.object.modifier_apply(modifier=wn_mod.name)

    normal_images: set[str] = set()
    for mat in mesh.materials:
        if mat is None or not mat.use_nodes or mat.node_tree is None:
            continue
        tree = mat.node_tree
        for node in tree.nodes:
            if node.type == "NORMAL_MAP":
                color_sock = node.inputs.get("Color")
                if color_sock is not None:
                    for link in color_sock.links:
                        if link.from_node.type == "TEX_IMAGE" and link.from_node.image is not None:
                            normal_images.add(link.from_node.image.name)

    if drop_metallic_roughness:
        for mat in mesh.materials:
            if mat is None or not mat.use_nodes or mat.node_tree is None:
                continue
            tree = mat.node_tree
            bsdf = next((n for n in tree.nodes if n.type == "BSDF_PRINCIPLED"), None)
            if bsdf is None:
                continue
            for sock_name in ("Metallic", "Roughness"):
                sock = bsdf.inputs.get(sock_name)
                if sock is not None:
                    for link in list(sock.links):
                        tree.links.remove(link)
            rough_sock = bsdf.inputs.get("Roughness")
            if rough_sock is not None:
                rough_sock.default_value = 0.40
            metal_sock = bsdf.inputs.get("Metallic")
            if metal_sock is not None:
                metal_sock.default_value = 0.0

    if max_tex_size > 0:
        for img in list(bpy.data.images):
            w, h = img.size[0], img.size[1]
            if w <= 0 or h <= 0:
                continue
            if w > max_tex_size or h > max_tex_size:
                scale = max_tex_size / float(max(w, h))
                new_w = max(4, int(round(w * scale)))
                new_h = max(4, int(round(h * scale)))
                img.scale(new_w, new_h)
                img.pack()
            if img.name in normal_images:
                img.file_format = "PNG"
                img.pack()


def _export_glb(output_path: Path) -> None:
    output_path.parent.mkdir(parents=True, exist_ok=True)
    bpy.ops.export_scene.gltf(
        filepath=str(output_path),
        export_format="GLB",
        export_yup=True,
        export_skins=True,
        export_extras=False,
        export_image_format="AUTO",
        export_jpeg_quality=94,
    )


def main(argv: list[str] | None = None) -> int:
    args = _parse_args(sys.argv if argv is None else argv)
    effective_yaw = (
        args.yaw_deg
        if args.yaw_deg is not None
        else (180.0 if args.face_negative_z else 0.0)
    )
    front_sign = 1.0 if args.face_negative_z else -1.0

    mesh_obj = _import_and_join_meshes(args.input)
    _weld_and_purge_loose_geometry(mesh_obj, weld=False)
    if args.bisect_bottom_frac > 0.0:
        _bisect_bottom_pedestal(mesh_obj, frac=args.bisect_bottom_frac)
    removed_islands = _prune_tiny_floating_islands(mesh_obj)

    _apply_yaw_and_normalize_bounds(
        mesh_obj,
        yaw_deg=effective_yaw,
        target_height_m=args.height,
    )
    if _count_triangles(mesh_obj.data) > args.max_tris:
        _weld_and_purge_loose_geometry(mesh_obj, weld=True)
    initial_tris, final_tris = _decimate_if_needed(mesh_obj, max_tris=args.max_tris)
    _weld_and_purge_loose_geometry(mesh_obj, weld=False)

    verts, half_w, half_d = _apply_yaw_and_normalize_bounds(
        mesh_obj,
        yaw_deg=0.0,
        target_height_m=args.height,
    )
    _optimize_textures_and_shading(
        mesh_obj,
        max_tex_size=args.max_tex_size,
        drop_metallic_roughness=args.drop_metallic_roughness,
    )

    if args.rig_profile:
        bind_actor(mesh_obj, kind=args.kind, height=args.height, front_sign=front_sign,
                   profile=args.rig_profile)
    elif args.kind in {"naiwa", "cat"}:
        # Unprofiled DIY models keep the original single-segment fallback.
        arm_obj = _build_armature_and_weights(
            mesh_obj,
            verts,
            kind=args.kind,
            height=args.height,
            half_w=half_w,
            half_d=half_d,
            front_sign=front_sign,
        )
        _create_sockets(
            arm_obj,
            verts,
            height=args.height,
            half_w=half_w,
            half_d=half_d,
            front_sign=front_sign,
        )

    _export_glb(args.output)
    print(
        f"[POLISH_OK] kind={args.kind} removed_islands={removed_islands} "
        f"tris={initial_tris}->{final_tris} height={args.height:.4f} yaw={effective_yaw:.1f} "
        f"out={args.output}"
    )
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
