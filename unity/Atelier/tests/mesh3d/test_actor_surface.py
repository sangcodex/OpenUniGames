"""Actor surface map tests, including an asymmetric +Y normal and a real cage bake."""

import json
import shutil
import struct
import subprocess
import textwrap
from pathlib import Path

import pytest

np = pytest.importorskip("numpy")
from mesh3d.surface import (
    MASK_NAME,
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


def test_bleed_stops_at_gutter_and_never_wraps():
    coverage = np.zeros((5, 6), bool)
    coverage[0, 0] = coverage[2, 3] = True
    source = np.zeros((5, 6, 4))
    source[0, 0] = [1.0, 0.72, 0.5, 0.0]
    source[2, 3] = [0.2, 0.18, 0.5, 1.0]
    filled = extend(source, bleed_indices(coverage, 1), (1, 1, 1, 1))
    assert np.array_equal(filled[1, 1], source[0, 0])
    assert np.array_equal(filled[2, 3], source[2, 3])
    assert np.array_equal(filled[2, 2], source[2, 3])
    assert np.all(filled[-1] == 1) and np.all(filled[:, -1] == 1)
    with pytest.raises(ValueError):
        bleed_indices(np.zeros_like(coverage), 3)


def test_gltf_orientation_and_srgb_transfer():
    raw = np.array([[0.5, 0.9, 0.8], [0.5, 0.5, 0.1], [0.5, 0.5, 0.5]])
    normals = tangent_rgb(raw) * 2 - 1
    np.testing.assert_allclose(normals, [[0, 0.8, 0.6], [0, 0, 1], [0, 0, 1]])
    np.testing.assert_allclose(srgb(np.array([0, 0.18, 1])), [0, 0.46135613, 1], atol=1e-6)


def test_thin_and_thick_materials_pack_as_linear_data():
    geometry = np.array([[1, 0.5, 0], [0.8, 0.52, 1], [0, 0.45, 0]])
    profiles = np.array([[0.4, 0.9, 0], [0.5, 0.9, 0], [0.2, 0.9, 1]])
    np.testing.assert_allclose(pack_mask(geometry, profiles), [
        [1, 0.4, 0.5, 0.9], [0.8, 0.5, 0.62, 0.18], [0, 0.2, 0.2, 0],
    ])
    assert surface_for("Vinyl.LOD0", "cloth") == surface_for("Ribbed_Cloth")
    assert surface_for("Metal.001") != surface_for("Vinyl")
    assert surface_for("eyesight") is None
    with pytest.raises(ValueError):
        surface_for("Lamp", "misspelled")


def test_atlas_regions_are_bottom_left_and_downsample_independent_channels():
    attrs = np.zeros((4, 4, 3))
    apply_regions(attrs, {"size": 8, "regions": [["skin", 0, 0, 8, 8], ["metal", 4, 0, 8, 4]]})
    np.testing.assert_allclose(attrs[0, 3], [0.22, 0.0, 1.0])
    np.testing.assert_allclose(attrs[3, 3], [0.38, 1.0, 0.0])
    with pytest.raises(ValueError):
        apply_regions(attrs, {"size": 8, "regions": [["eye", -1, 1, 3, 4]]})
    rgba = np.zeros((4, 4, 4))
    rgba[0, 1] = [1, 0, 0, 0]
    rgba[1, 1] = [0, 1, 1, 1]
    np.testing.assert_allclose(reduce_mask(rgba, 2)[0, 0], [0.25, 0.25, 0.25, 0.25])
    with pytest.raises(ValueError):
        reduce_mask(rgba, 3)


def test_broken_export_cannot_be_repacked():
    with pytest.raises(ValueError, match="RGBA"):
        embed_mask(b"", b"JPEG")
    with pytest.raises(ValueError, match="GLB"):
        embed_mask(b"bad", b"\x89PNG\r\n\x1a\n" + bytes(16) + b"\x08\x06")


@pytest.mark.skipif(shutil.which("blender") is None, reason="Blender 5.3 required")
def test_cage_sign_gutters_morph_and_embedded_mask(tmp_path):
    # A planar low mesh with U pointing left, V up and its normal towards +Y.
    # The tilted reference normal must therefore increase the green channel.
    atelier = Path(__file__).resolve().parents[2]
    case = tmp_path / "case.py"
    case.write_text(textwrap.dedent("""
        import bpy, sys
        from pathlib import Path
        sys.path.insert(0, sys.argv[-1])
        import blender_bake_actor as actor

        folder = Path(__file__).parent
        bpy.ops.wm.read_factory_settings(use_empty=True)
        for name, slope, inset in [("Low", 0, 0), ("High", -0.12, 0), ("Cage", 0, 0.09)]:
            mesh = bpy.data.meshes.new(name)
            xyz = [(0.5 - u, inset + (v - 0.5) * slope, v) for u, v in [(0, 0), (1, 0), (1, 1), (0, 1)]]
            mesh.from_pydata(xyz, [], [(0, 1, 2, 3)])
            uv = mesh.uv_layers.new(name="Vinyl")
            uv.uv.foreach_set("vector", [0.125, 0.125, 0.875, 0.125, 0.875, 0.875, 0.125, 0.875])
            mesh.materials.append(bpy.data.materials.new("Cloth"))
            obj = bpy.data.objects.new(name, mesh)
            bpy.context.scene.collection.objects.link(obj)
            if name == "Low":
                obj.shape_key_add(name="Basis", from_mix=False)
                blink = obj.shape_key_add(name="Blink_L", from_mix=False)
                blink.data[0].co.y = 0.2
                blink.value = 1.0
        path = folder / "test.blend"
        bpy.ops.wm.save_as_mainfile(filepath=str(path))
        args = ["--input", str(path), "--output", str(folder), "--low-object", "Low",
                "--high-object", "High", "--embed-mask", "--size", "128", "--samples", "2", "--strict"]
        for cage in (["--cage", "0.09"], ["--cage-object", "Cage"]):
            actor.run(actor.parse_args(args + cage), folder)
            image = bpy.data.images.load(str(folder / "test_normal.png"))
            image.colorspace_settings.name = "Non-Color"
            offset = 4 * (64 * 128 + 64)
            r, g, b = image.pixels[offset:offset+3]
            assert abs(r - 0.5) < 0.01 and 0.54 < g < 0.58 and b > 0.98, (r, g, b)

        # Smoke-test both re-atlas paths. A cube cut at every edge gives us a
        # known upper bound on the number of islands and an easy packing job.
        bpy.ops.mesh.primitive_cube_add(calc_uvs=False)
        cube = bpy.context.object
        for edge in cube.data.edges:
            edge.use_seam = True
        for mode in ("seams", "project"):
            actor.make_atlas(cube, actor.parse_args(args + ["--uv", mode]))
            stats = actor.uv_stats(cube.data, 128)
            assert stats["collapsed_triangles"] == 0 and stats["edge_pixels"] >= 2, stats
            assert stats["charts"] == 6 and stats["box_gap_pixels"] >= 4, stats
        try:
            actor.make_cage(cube, {"Low": bpy.data.objects["Low"]},
                            actor.parse_args(args + ["--cage-object", "Low"]), 0)
        except ValueError as exc:
            assert "corner order" in str(exc)
        else:
            raise AssertionError("mismatched cage accepted")
    """), encoding="utf-8")
    subprocess.run([
        shutil.which("blender"), "-b", "-t", "3", "--factory-startup", "--disable-autoexec",
        "--python-exit-code", "1", "-P", str(case), "--", str(atelier),
    ], check=True, timeout=120)
    report = json.loads((tmp_path / "test_bake.json").read_text())
    assert report["uv_texels"] > 9000 and report["unfilled"] == 0
    assert report["mask_mean"][1] == pytest.approx(0.78)
    blob = (tmp_path / "test.glb").read_bytes()
    assert struct.unpack_from("<I", blob, 8)[0] == len(blob)
    end = 20 + struct.unpack_from("<I", blob, 12)[0]
    doc = json.loads(blob[20:end])
    assert doc["meshes"][0]["extras"]["targetNames"] == ["Blink_L"]
    texture = doc["textures"][doc["materials"][0]["occlusionTexture"]["index"]]
    assert texture["name"] == MASK_NAME
    view = doc["bufferViews"][doc["images"][texture["source"]]["bufferView"]]
    start = end + 8 + view["byteOffset"]
    assert start % 4 == 0 and len(blob) % 4 == 0
    assert blob[start:start + view["byteLength"]] == (tmp_path / "test_mask.png").read_bytes()
    with pytest.raises(ValueError):
        embed_mask(blob, (tmp_path / "test_mask.png").read_bytes())
