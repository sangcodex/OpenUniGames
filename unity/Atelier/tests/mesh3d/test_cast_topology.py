"""Authoring invariants for all twelve actors and a real standalone export."""
import json
import shutil
import struct
import subprocess
import sys
from collections import Counter
from itertools import pairwise
from pathlib import Path

import pytest
from build_cast import scene_roots
from cast_profiles import CAST

ATELIER = Path(__file__).resolve().parents[2]


@pytest.mark.parametrize("actor", sorted(CAST))
def test_closed_editable_cages(actor):
    np = pytest.importorskip("numpy")
    from cast_topology import Cage

    for lod, (low, high, quad_ratio) in enumerate(((8000, 12000, .9), (4000, 6000, .85), (1, 2000, .75))):
        cage = Cage(actor, lod)
        points = cage.points
        assert np.isfinite(points).all()
        assert (points[:, 2].min(), points[:, 2].max()) == pytest.approx((0., 1.))
        assert len(points) == len(set(map(tuple, points)))
        assert low <= cage.triangles <= high
        assert sum(len(f) == 4 for f in cage.faces) >= quad_ratio*len(cage.faces)
        assert cage.pivots["Socket_Face"][1] > 0 > cage.pivots["Socket_Back"][1]
        assert set(cage.features) == {"EyeL", "EyeR", "Mouth"}
        assert len(cage.features["EyeL"]) == len(cage.features["EyeR"])
        assert len(cage.uv) == len(cage.faces)
        uv = np.concatenate(cage.uv)
        assert np.all((uv >= 8/1024) & (uv <= 1-8/1024))
        # An oriented closed surface uses every edge once in each direction.
        edges = Counter((a, b) for f in cage.faces for a, b in pairwise((*f, f[0])))
        assert all(a != b and count == edges[b, a] == 1 for (a, b), count in edges.items())
        assert len({a for a, _ in edges}) == len(points)
        for start, end in pairwise(cage._starts + [len(cage.faces)]):
            assert end - start >= .005*len(cage.faces)
            tris = [(i, k) for i in range(start, end) for k in range(2, len(cage.faces[i]))]

            def corners(rows, tris=tris):
                return np.asarray([(rows[i][0], rows[i][k-1], rows[i][k]) for i, k in tris])

            a, b, c = points[corners(cage.faces)].transpose(1, 0, 2)
            normal = np.cross(b-a, c-a)
            assert np.min(np.linalg.norm(normal, axis=1)) > 1e-10
            assert np.sum(a*normal) > 0
            a, b, c = corners(cage.uv).transpose(1, 0, 2)
            u, v = b-a, c-a
            area = u[:, 0]*v[:, 1] - v[:, 0]*u[:, 1]
            assert np.all(area > 1e-10) or np.all(area < -1e-10)


def test_refuse_transform_loss():
    doc = {"scenes": [{"nodes": [0]}], "nodes": [
        {"children": [1, 2], "translation": [1, 0, 0]}, {"skin": 0, "mesh": 0}, {"name": "Root"}]}
    data = json.dumps(doc).encode()
    data += b" " * (-len(data) % 4)
    payload = struct.pack("<4sIII4s", b"glTF", 2, len(data)+28, len(data), b"JSON") + data
    with pytest.raises(ValueError, match="Apply transforms"):
        scene_roots(payload + struct.pack("<I4s", 0, b"BIN\0"))


@pytest.mark.skipif(not shutil.which("blender"), reason="Blender 5.3 required")
def test_standalone_build_preserves_masters_and_emits_all_tiers(tmp_path):
    out = tmp_path / "cast"
    cmd = [sys.executable, str(ATELIER / "build_cast.py"), "--out", str(out), "cat_snow"]
    subprocess.run(cmd, check=True, timeout=120)
    assert (out / "Masters/cat_snow.blend").stat().st_size > 1000
    assert (out / "Masters/cat_snow.regions.json").exists()
    for i in range(3):
        data = (out / f"LOD{i}/cat_snow.glb").read_bytes()
        assert scene_roots(data) == data
        doc = json.loads(data[20:20+struct.unpack_from("<I", data, 12)[0]])
        assert len(doc["skins"]) == len(doc["meshes"]) == 1
        assert sum(n["name"].startswith("Socket_") for n in doc["nodes"]) == 6
    assert subprocess.run(cmd, check=False, timeout=10).returncode != 0
