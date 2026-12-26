"""Blender-only microbenchmarks. All alternative exports are temporary."""
from __future__ import annotations

from pathlib import Path
from statistics import median
from tempfile import TemporaryDirectory
from time import perf_counter

import bpy
from io_scene_gltf2.io.imp.gltf2_io_binary import BinaryData

from .actor_checks import read_glb
from .actor_sheet import pose, stress_poses


def load_actor(path):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    start = perf_counter()
    result = bpy.ops.import_scene.gltf(filepath=str(path), disable_bone_shape=True)
    if "FINISHED" not in result:
        raise ValueError("Blender could not import the GLB")
    bpy.context.view_layer.update()
    return 1000 * (perf_counter() - start)


def _elapsed_decode(path, extension):
    # Use Blender's actual decoder, with fresh accessors and no decoded buffers.
    from io_scene_gltf2.blender.imp.draco_compression_extension import decode_primitive
    gltf = read_glb(path)
    if extension not in (gltf.data.extensions_required or []):
        raise RuntimeError("Exporter did not produce " + extension)
    start = perf_counter()
    if extension == "KHR_draco_mesh_compression":
        for mesh in gltf.data.meshes:
            for primitive in mesh.primitives:
                if extension in (primitive.extensions or {}):
                    decode_primitive(gltf, primitive)
                    if gltf.data.accessors[primitive.indices].buffer_view is None:
                        raise RuntimeError("Draco did not decode the indices")
    else:
        for i, view in enumerate(gltf.data.buffer_views):
            if extension in (view.extensions or {}):
                BinaryData.get_buffer_view(gltf, i)
    return 1000 * (perf_counter() - start)


def _measure(path: Path, extension=None):
    load_actor(path)  # Warm import.
    loads = [load_actor(path) for _ in range(5)]
    meshes = [o for o in bpy.context.scene.objects if o.type == "MESH"]
    rig = next(o for o in bpy.context.scene.objects if o.type == "ARMATURE")
    poses = stress_poses(meshes)
    frames = []
    for i in range(36):
        start = perf_counter()
        pose(rig, poses[i % len(poses)][2])
        frames.append(1000 * (perf_counter() - start))
    pose(rig)
    result = {
        "bytes": path.stat().st_size,
        "triangles": sum(len(o.data.loop_triangles) for o in meshes),
        "import_ms": round(median(loads), 3),
        "pose_ms": round(median(frames[4:]), 3),
    }
    if extension:
        times = [_elapsed_decode(path, extension) for _ in range(12)]
        result["decode_ms"] = round(median(times[1:]), 3)
    return result


def benchmark(path: Path, codecs: bool):
    results = {"source": _measure(path)}
    if not codecs:
        return results
    # Use one shared re-export as the control: importing and exporting can
    # change vertex splits and JSON size even with the codec disabled.
    variants = {
        "plain": {},
        "KHR_draco_mesh_compression": {
            "export_draco_mesh_compression_enable": True, "export_draco_mesh_compression_level": 6,
            "export_draco_position_quantization": 14, "export_draco_normal_quantization": 10,
            "export_draco_texcoord_quantization": 12, "export_draco_generic_quantization": 12,
        },
        "EXT_meshopt_compression": {
            "export_meshopt_compression_enable": True, "export_meshopt_extension": "EXT_meshopt_compression",
        },
    }
    with TemporaryDirectory(prefix="actor-codecs-") as tmp:
        for name, opts in variants.items():
            bpy.ops.export_scene.gltf(filepath=str(Path(tmp) / (name + ".glb")), export_format="GLB",
                                      export_animations=False, export_yup=True, **opts)
        for name in variants:
            file = Path(tmp) / (name + ".glb")
            results[name] = _measure(file, name if name != "plain" else None)
            if results[name]["triangles"] != results["source"]["triangles"]:
                raise RuntimeError(f"Triangle count changed in {name} round trip")
    return results


def table(rows, previous):
    lines = ["| File | Variant | Bytes | Tris | Import ms | CPU pose ms | Decode ms |",
             "| --- | --- | ---: | ---: | ---: | ---: | ---: |"]
    for row in rows:
        if "benchmark" not in row:
            continue
        stem = Path(row["file"]).stem
        variants = {}
        if stem in previous:
            variants["before"] = previous[stem]
        variants.update(row["benchmark"])
        for variant, result in variants.items():
            lines.append(f"| {stem} | {variant} | {result['bytes']} | {result['triangles']} | "
                         f"{result['import_ms']} | {result['pose_ms']} | {result.get('decode_ms', '—')} |")
    return "\n".join(lines) + "\n"
