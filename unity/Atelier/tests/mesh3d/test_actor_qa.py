"""Exercise the public headless character gate with a throwaway rig."""
from __future__ import annotations

import json
import shutil
import struct
import subprocess
from pathlib import Path

import pytest

ATELIER = Path(__file__).resolve().parents[2]
BLENDER = shutil.which("blender")
pytestmark = pytest.mark.skipif(not BLENDER, reason="Blender 5.3 is required")


def _run(*args, success=True):
    result = subprocess.run(
        [BLENDER, "-b", "--factory-startup", "-t", "2", "--python-exit-code", "1", *map(str, args)],
        check=False, capture_output=True, text=True, encoding="utf-8", errors="replace", timeout=120,
    )
    assert result.returncode == (0 if success else 1), result.stdout + result.stderr


@pytest.fixture(scope="module")
def actor(tmp_path_factory):
    folder = tmp_path_factory.mktemp("actor")
    raw, output = folder / "raw.glb", folder / "proof.glb"
    _run("--python-expr", f"""
import bpy
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.mesh.primitive_uv_sphere_add(segments=32, ring_count=34)
bpy.ops.export_scene.gltf(filepath={str(raw)!r}, export_format="GLB")
""")
    _run("-P", ATELIER / "blender_polish_actor.py", "--", "--input", raw, "--output", output,
         "--kind", "naiwa", "--height", "0.9", "--max-tris", "3000")
    return output


def _check(folder, *args, success=True):
    _run("-P", ATELIER / "blender_actor_qa.py", "--", "--out", folder, *args, success=success)
    return json.loads((folder / "report.json").read_text(encoding="utf-8"))["assets"]


def test_qa_preserves_uv_splits_renders_and_measures(actor, tmp_path):
    original = actor.read_bytes()
    row, = _check(tmp_path, actor, "--samples", "1", "--benchmark")
    assert not row["defects"] and not row["issues"]
    assert row["metrics"]["triangles"] == 2112
    assert row["benchmark"]["source"]["pose_ms"] > 0
    assert (tmp_path / row["sheet"]).read_bytes().startswith(b"\x89PNG\r\n\x1a\n")
    assert actor.read_bytes() == original
    after = tmp_path / "after"
    _check(after, actor, "--before", tmp_path / "report.json", "--check-only")
    assert "| proof | before |" in (after / "benchmark.md").read_text(encoding="utf-8")


def test_qa_lod_budget_and_invalid_file(actor, tmp_path):
    row, = _check(tmp_path, "--check-only", "--platform", "webgl", "--lod", "2", actor, success=False)
    assert "triangles 2112 > 2000" in row["issues"][0]
    row, = _check(tmp_path, "--check-only", "--report-only", "--lod", "2", actor)
    assert row["issues"]
    broken = tmp_path / "truncated.bytes"
    broken.write_bytes(actor.read_bytes()[:20])
    bad, good = _check(tmp_path, "--report-only", "--check-only", broken, actor, success=False)
    assert "error" in bad and not good["defects"]


def _split(actor):
    glb = actor.read_bytes()
    length, = struct.unpack_from("<I", glb, 12)
    return json.loads(glb[20:20 + length]), bytearray(glb[28 + length:])


def _write(path, doc, data):
    body = json.dumps(doc).encode()
    body += b" " * (-len(body) % 4)
    path.write_bytes(struct.pack("<4sIII4s", b"glTF", 2, 28 + len(body) + len(data), len(body), b"JSON")
                     + body + struct.pack("<I4s", len(data), b"BIN\0") + data)


def test_qa_distinct_mesh_nodes_have_independent_local_topology(actor, tmp_path):
    doc, data = _split(actor)
    doc["scenes"][0]["nodes"].append(len(doc["nodes"]))
    doc["nodes"].append({"name": "Separate", "mesh": 0, "translation": [2, 0, 0]})
    pair = tmp_path / "pair.glb"
    _write(pair, doc, data)
    row, = _check(tmp_path, "--check-only", pair)
    assert row["metrics"]["draws"] == 2
    assert not row["defects"]


def test_qa_reads_raw_weights_detects_winding_and_missing_socket(actor, tmp_path):
    doc, data = _split(actor)
    prim = doc["meshes"][0]["primitives"][0]
    attrs = prim["attributes"]
    attrs["JOINTS_1"] = attrs["JOINTS_0"]
    attrs["WEIGHTS_1"] = attrs["WEIGHTS_0"]
    view = doc["bufferViews"][doc["accessors"][prim["indices"]]["bufferView"]]
    offset = view["byteOffset"]
    a, b, c = struct.unpack_from("<3H", data, offset)
    struct.pack_into("<6H", data, offset, a, c, b, a, a, c)
    for node in doc["nodes"]:
        if node["name"] == "ArmL":
            node["translation"] = [0, 0, 0]
        if node["name"] == "Socket_Neck":
            node["name"] = "Missing"
        if node["name"] == "Socket_Face":
            node["translation"][2] = 1.0
        if node["name"] == "ActorArmature":
            node["translation"] = [0, 0.02, 0]
    corrupt = tmp_path / "corrupt.bytes"
    _write(corrupt, doc, data)
    row, = _check(tmp_path, "--check-only", corrupt, success=False)
    assert {"zero_area_triangles", "flipped_normals", "inconsistent_winding", "non_manifold_edges",
            "zero_length_links", "over_four_weights", "invalid_weight_sums"} <= row["defects"].keys()
    assert "missing Socket_Neck" in row["issues"]
    assert any("min Y" in message for message in row["issues"])
    assert any("Unity -Z" in message for message in row["issues"])


def test_qa_distinguishes_floating_fragment_from_attached_detail():
    _run("--python-expr", f"""
import bpy, sys
import numpy as np
sys.path.insert(0, {str(ATELIER)!r})
from mesh3d.actor_checks import _topology
bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=4)
mesh = bpy.context.object.data
xyz = np.array([v.co[:] for v in mesh.vertices])
faces = np.array([p.vertices[:] for p in mesh.polygons])
detail = np.array([[-.03, -.03, 0], [.03, -.03, 0], [0, .03, 0], [0, 0, .08]])
both = np.vstack((faces, len(xyz) + np.array([[0, 2, 1], [0, 1, 3], [1, 2, 3], [2, 0, 3]])))
assert _topology(np.vstack((xyz, detail + [0, 0, 1.5])), both)["floating_fragments"] == 1
assert not any(_topology(np.vstack((xyz, detail + [0, 0, .95])), both).values())
assert _topology(xyz, faces[:, ::-1])["inward_shells"] == 1
""")
