"""Catalog, pivot and headless contact checks for the built-in cast."""
import json
import shutil
import struct
import subprocess
from pathlib import Path

import pytest

ATELIER = Path(__file__).resolve().parents[2]
RESOURCES = ATELIER.parent / "Assets/Embodiment/Resources"
ACTORS = json.loads((RESOURCES / "BuiltinActorsZh.json").read_text(encoding="utf-8"))["actors"]
CAST = {
    a["id"]: Path(a["resourceGlbPath"]).name
    for a in ACTORS if a["resourceGlbPath"] and a["id"].startswith(("naiwa.", "cat."))
}


def test_profiles_cover_both_rigs_once():
    profiles = json.loads((RESOURCES / "AccessoryFits.json").read_text(encoding="utf-8"))["profiles"]
    expected = {(actor, rig) for actor in CAST for rig in ("ActorArmature", "CampusRig")}
    assert len(profiles) == len(expected)
    assert {(r["id"], r["rig"]) for r in profiles} == expected
    for row in profiles:
        for name in ("hat", "glasses", "scarf", "sign", "backpack"):
            item = row[name]
            assert 0 < item["size"] < 1
            assert all(abs(item["offset"][k]) < 1 for k in "xyz")
            if "contact" in item:
                samples = item["contact"]
                assert 1 <= len(samples) <= 4
                assert all(s["joint"] and s["weight"] > 0 for s in samples)
                assert sum(s["weight"] for s in samples) == pytest.approx(1., abs=1.e-4)
        assert row["temple"]["x"] > row["glasses"]["size"] * .5
        assert 0 < row["neckDepth"] < 1


def test_mortarboard_preserves_independent_tassel_pivot():
    data = (RESOURCES / "Models3D/prop_mortarboard.bytes").read_bytes()
    magic, version, size, length, chunk = struct.unpack_from("<4sIII4s", data)
    assert (magic, version, size, chunk) == (b"glTF", 2, len(data), b"JSON")
    doc = json.loads(data[20:20 + length])
    board, = [n for n in doc["nodes"] if n["name"] == "Mortarboard"]
    tassel, = [doc["nodes"][i] for i in board["children"] if doc["nodes"][i]["name"] == "Tassel"]
    assert board["mesh"] != tassel["mesh"]
    assert tassel["translation"] == pytest.approx([-.2532, .111, .1238], abs=1.e-4)
    triangles = sum(doc["accessors"][p["indices"]]["count"] // 3
                    for mesh in doc["meshes"] for p in mesh["primitives"])
    assert 0 < triangles <= 6400


@pytest.mark.skipif(shutil.which("blender") is None, reason="Blender CLI is required")
def test_shipped_fits_and_face_targets(tmp_path):
    subprocess.run(
        ["blender", "-b", "--factory-startup", "-t", "3", "--python-exit-code", "1",
         "-P", str(ATELIER / "blender_accessory_qa.py"), "--", "--out", str(tmp_path), "--check-only"],
        check=True, timeout=120,
    )
    report = json.loads((tmp_path / "fits.json").read_text(encoding="utf-8"))
    assert set(report) == set(CAST.values())
    for actor, result in report.items():
        assert not result["failures"], actor
        assert result["lens_clearance"] >= .002
        data = (RESOURCES / "Models3D" / (actor + ".bytes")).read_bytes()
        length, = struct.unpack_from("<I", data, 12)
        primitive = json.loads(data[20:20 + length])["meshes"][0]["primitives"][0]
        assert result["expressions_checked"] == len(primitive.get("targets", []))
