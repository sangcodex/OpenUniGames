"""Read-only checks for the shipped character GLB profile, run inside Blender 5.3."""
from __future__ import annotations

from collections import Counter
from pathlib import Path

import bpy
import numpy as np
from io_scene_gltf2.io.imp.gltf2_io_binary import BinaryData
from io_scene_gltf2.io.imp.gltf2_io_gltf import glTFImporter
from mathutils.bvhtree import BVHTree

from .actor_sheet import LEGACY, points

# Per LOD: triangles, primitives per visible pass, maximum texture side, KiB on disk.
BUDGETS = {
    "desktop": ((12000, 4, 2048, 3072), (6000, 2, 1024, 1536), (2000, 1, 512, 512)),
    "webgl": ((12000, 2, 1024, 2048), (6000, 2, 512, 1024), (2000, 1, 256, 384)),
}
SOCKETS = ("HeadTop", "Face", "Back", "Neck", "HandL", "HandR")


def _topology(positions, triangles):
    """Weld positions only for topology. UV and hard normal splits are legitimate."""
    xyz, lookup = np.unique(positions, axis=0, return_inverse=True)
    faces = lookup.ravel()[triangles]
    a, b, c = xyz[faces].transpose(1, 0, 2)
    cross = np.cross(b - a, c - a)
    scale = np.linalg.norm(np.ptp(xyz, axis=0))
    zero = np.linalg.norm(cross, axis=1) <= scale**2 * 1e-12
    edges = np.concatenate((faces[:, [0, 1]], faces[:, [1, 2]], faces[:, [2, 0]]))
    pairs, ids, counts = np.unique(np.sort(edges, axis=1), axis=0,
                                   return_inverse=True, return_counts=True)
    winding = np.bincount(ids.ravel(), np.sign(edges[:, 0] - edges[:, 1]))

    # Connected-component labels by iterative minimum propagation along edges.
    root = np.arange(len(xyz))
    while True:
        old = root.copy()
        labels = root[pairs].min(axis=1)
        np.minimum.at(root, pairs[:, 0], labels)
        np.minimum.at(root, pairs[:, 1], labels)
        root = root[root]
        if np.array_equal(old, root):
            break
    _, shell, sizes = np.unique(root[faces[:, 0]], return_inverse=True, return_counts=True)
    shell = shell.ravel()
    signed_volumes = np.bincount(shell, np.einsum("ij,ij->i", a, cross))
    tiny = sizes < 0.005 * len(faces)
    if np.any(tiny):
        # Separately closed details (e.g. eyes) may intersect an attached shell.
        # Also allow a small detail attached through a chain of other details.
        tree = BVHTree.FromPolygons(xyz.tolist(), faces.tolist(), all_triangles=True)
        links = {(shell[i], shell[j]) for i, j in tree.overlap(tree) if shell[i] != shell[j]}
        while links:
            attached = {i for i, j in links if tiny[i] and not tiny[j]}
            if not attached:
                break
            tiny[list(attached)] = False
    return {
        "zero_area_triangles": int(zero.sum()),
        "non_manifold_edges": int((counts != 2).sum()),
        "inconsistent_winding": int(((counts == 2) & (winding != 0)).sum()),
        "inward_shells": int((signed_volumes < 0).sum()),
        "floating_fragments": int(tiny.sum()),
    }


def _primitive(attrs, triangles, morphs, joint_count):
    count = len(attrs["POSITION"])
    if triangles.min() < 0 or triangles.max() >= count:
        raise ValueError("Triangle index out of range")
    if any(len(array) != count or not np.isfinite(array).all()
           for array in [*attrs.values(), *morphs]):
        raise ValueError("Inconsistent or non-finite vertex data")
    rows = np.column_stack([*attrs.values(), *morphs])
    errors = Counter(duplicate_vertices=count - len(np.unique(rows, axis=0)))
    errors["unused_vertices"] = count - len(np.unique(triangles))

    a, b, c = attrs["POSITION"][triangles].transpose(1, 0, 2)
    cross = np.cross(b - a, c - a)
    normal = attrs["NORMAL"]
    errors["invalid_normals"] = int((abs(np.linalg.norm(normal, axis=1) - 1) > 0.01).sum())
    # At hard corners one smoothed normal can legitimately point away from a face.
    dots = np.einsum("ij,ikj->ik", cross, normal[triangles])
    errors["flipped_normals"] = int((dots.max(axis=1) < 0).sum())

    if joint_count:
        keys = sorted(key for key in attrs if key.startswith("WEIGHTS_"))
        if keys != [f"WEIGHTS_{i}" for i in range(len(keys))] or not keys:
            raise ValueError("Skinned primitive requires contiguous WEIGHTS_n attributes")
        weights = np.column_stack([attrs[k] for k in keys])
        joints = np.column_stack([attrs[k.replace("WEIGHTS", "JOINTS")] for k in keys])
        errors["invalid_joint_indices"] = int(((joints >= joint_count) | (joints < 0)).any(axis=1).sum())
        errors["over_four_weights"] = int(((weights > 0).sum(axis=1) > 4).sum())
        errors["invalid_weight_sums"] = int(((abs(weights.sum(axis=1) - 1) > 0.001)
                                             | (weights < 0).any(axis=1)).sum())
    return errors


def read_glb(path: Path):
    """Use Blender's importer for sparse, interleaved and normalized accessors."""
    gltf = glTFImporter(str(path), {"import_user_extensions": []})
    try:
        gltf.read()
        gltf.checks()
    finally:
        # Each importer adds global console handlers, including each timing run.
        gltf.log.flush()
    return gltf


def check_payload(path: Path):
    """Inspect native accessors before Blender can repair zero weights or discard vertices."""
    gltf = read_glb(path)
    data = gltf.data
    if gltf.glb_buffer is None or any(item.uri is not None
                                     for item in [*(data.buffers or []), *(data.images or [])]):
        raise ValueError("Character delivery requires a self-contained binary GLB")
    if any(img.mime_type not in ("image/png", "image/jpeg") for img in data.images or []):
        raise ValueError("Only embedded PNG and JPEG are in the runtime profile")
    if set(data.extensions_used or []) & {
        "KHR_draco_mesh_compression", "EXT_meshopt_compression", "KHR_meshopt_compression",
    }:
        raise ValueError("Compressed geometry is benchmark-only until player decoders are installed")
    errors = Counter()
    # The Blender importer can reconstruct a missing segment from inverse bind
    # matrices, masking a collapsed link in the hierarchy read by glTFast.
    for skin in data.skins or []:
        joint_ids = set(skin.joints)
        for parent in joint_ids:
            for index in joint_ids.intersection(data.nodes[parent].children or []):
                child = data.nodes[index]
                offset = child.matrix[12:15] if child.matrix else child.translation or [0, 0, 0]
                if np.linalg.norm(offset) < 1e-6:
                    errors["zero_length_links"] += 1
    metrics = {"bytes": path.stat().st_size, "triangles": 0, "vertices": 0, "draws": 0}
    for node in data.nodes:
        if node.mesh is None:
            continue
        # A material boundary can split a shell into multiple primitives.
        # Different mesh nodes, however, have independent local coordinates.
        positions, faces = [], []
        offset = 0
        joints = data.skins[node.skin].joints if node.skin is not None else []
        for prim in data.meshes[node.mesh].primitives:
            if prim.mode not in (None, 4):
                raise ValueError("Expected triangle primitives")
            attrs = {k: BinaryData.decode_accessor(gltf, v) for k, v in prim.attributes.items()}
            morphs = [BinaryData.decode_accessor(gltf, v)
                      for target in prim.targets or [] for v in target.values()]
            idx = (np.arange(len(attrs["POSITION"])) if prim.indices is None
                   else BinaryData.decode_accessor(gltf, prim.indices))
            tris = idx.astype(np.int64).reshape(-1, 3)
            errors.update(_primitive(attrs, tris, morphs, len(joints)))
            positions.append(attrs["POSITION"].astype(np.float64))
            faces.append(tris + offset)
            offset += len(attrs["POSITION"])
        errors.update(_topology(np.concatenate(positions), np.concatenate(faces)))
        metrics["draws"] += len(faces)
        metrics["triangles"] += sum(map(len, faces))
        metrics["vertices"] += offset
    if not metrics["draws"]:
        raise ValueError("No meshes found")
    return metrics, {k: n for k, n in errors.items() if n}


def check_scene(metrics, platform, lod):
    """Check the imported skeleton, markers and unit scale in bind pose."""
    issues = []
    objects = bpy.context.scene.objects
    meshes = [o for o in objects if o.type == "MESH"]
    rigs = [o for o in objects if o.type == "ARMATURE"]
    if len(rigs) != 1 or not any(mesh.find_armature() == rigs[0] for mesh in meshes):
        raise ValueError("Expected one rig with a skinned character")
    rig = rigs[0]
    bones = rig.data.bones
    for name in ("Head", "Hips", "Chest", *LEGACY):
        if name not in bones and LEGACY.get(name, "") not in bones:
            issues.append("missing joint " + name)
    for bone in bones:
        if bone.parent and (bone.head_local - bone.parent.head_local).length < 1e-6:
            issues.append("zero-length bind link to " + bone.name)
    markers = {}
    for name in SOCKETS:
        obj = objects.get("Socket_" + name)
        if obj is None:
            issues.append("missing Socket_" + name)
        else:
            markers[name] = obj.matrix_world.translation
    # Blender +Y -> glTF -Z -> Unity -Z. glTFast mirrors X.
    if "Face" in markers and "Back" in markers:
        front = markers["Face"] - markers["Back"]
        if front.y <= abs(front.x):
            issues.append("expected Face ahead of Back along Unity -Z")
    if "HandL" in markers and "HandR" in markers and markers["HandL"].x >= markers["HandR"].x:
        issues.append("reversed hand markers")

    coords = points(meshes)
    if not np.isfinite(coords).all():
        raise ValueError("Non-finite world coordinates")
    metrics.update(joints=len(bones), min_y_m=float(coords[:, 2].min()),
                   height_m=float(np.ptp(coords[:, 2])),
                   texture_px=max((max(img.size) for img in bpy.data.images if img.type == "IMAGE"), default=0))
    if abs(metrics["min_y_m"]) > 0.001:
        issues.append(f"min Y {metrics['min_y_m']:.6f} m exceeds 1 mm tolerance")
    triangles, draws, side, kib = BUDGETS[platform][lod]
    for key, limit in (("triangles", triangles), ("draws", draws), ("texture_px", side), ("bytes", kib * 1024)):
        if metrics[key] > limit:
            issues.append(f"{key} {metrics[key]} > {limit} ({platform} LOD{lod})")
    return issues
