"""Unit, boundary, fail-closed, and headless Blender 5.3 integration tests for polish and diy_pack."""
from __future__ import annotations

import asyncio
from collections.abc import Sequence
import json
from pathlib import Path
import shutil
import struct
import subprocess
import sys

import pytest

from mesh3d import (
    BlenderMeshPolisher,
    DiyPackageResult,
    DiyPackager,
    GeneratedMesh,
    MeshGenerationError,
    MeshGenerator,
    MeshPolisher,
    PolishSpec,
    ViewImage,
)


def _build_minimal_glb(extra_padding: int = 0) -> bytes:
    payload = b'{"asset":{"version":"2.0"}}' + (b" " * (1 + extra_padding))
    while len(payload) % 4 != 0:
        payload += b" "
    total_len = 12 + 8 + len(payload)
    return (
        struct.pack("<4sII", b"glTF", 2, total_len)
        + struct.pack("<I4s", len(payload), b"JSON")
        + payload
    )


class StubPolisher:
    def __init__(self) -> None:
        self.calls: list[tuple[Path, Path, PolishSpec]] = []

    async def polish(
        self,
        *,
        input_glb: Path,
        output_glb: Path,
        spec: PolishSpec,
    ) -> Path:
        self.calls.append((input_glb, output_glb, spec))
        output_glb.parent.mkdir(parents=True, exist_ok=True)
        output_glb.write_bytes(_build_minimal_glb(extra_padding=16))
        return output_glb


class StubGenerator:
    def __init__(self, *, with_preview: bool = True) -> None:
        self._with_preview = with_preview

    async def generate(
        self,
        *,
        output_dir: Path,
        slug: str = "model",
        prompt: str | None = None,
        image_path: Path | None = None,
        views: Sequence[ViewImage] = (),
        enable_pbr: bool = True,
        **overrides: object,
    ) -> GeneratedMesh:
        output_dir.mkdir(parents=True, exist_ok=True)
        glb_path = output_dir / f"{slug}.glb"
        glb_path.write_bytes(_build_minimal_glb())
        preview: Path | None = None
        if self._with_preview:
            preview = output_dir / f"{slug}_preview.png"
            preview.write_bytes(b"\x89PNG\r\n\x1a\npreview")
        return GeneratedMesh(
            job_id="stub-job-1",
            glb_path=glb_path,
            preview_path=preview,
            raw={"prompt": prompt, "enable_pbr": enable_pbr, **overrides},
        )


# ---------------------------------------------------------------------------
# 1. Unit tests
# ---------------------------------------------------------------------------


def test_diy_packager_writes_manifest_and_model_glb_without_polisher(
    tmp_path: Path,
) -> None:
    async def _scenario() -> None:
        raw_glb = tmp_path / "source.glb"
        raw_glb.write_bytes(_build_minimal_glb())

        packager = DiyPackager()
        spec = PolishSpec(kind="naiwa", target_height_m=0.92, max_triangles=16_000)
        result = await packager.pack_glb(
            source_glb=raw_glb,
            output_dir=tmp_path / "Avatars",
            slug="naiwa_hoodie",
            display_name="Hoodie Naiwa",
            subtitle="Vinyl 3D Naiwa",
            spec=spec,
            slot="Face",
            scale=1.0,
            accent_hex="#23252a",
            polish=False,
        )

        assert isinstance(result, DiyPackageResult)
        assert result.slug == "naiwa_hoodie"
        assert result.package_dir == tmp_path / "Avatars" / "naiwa_hoodie"
        assert result.glb_path == result.package_dir / "model.glb"
        assert result.manifest_path == result.package_dir / "manifest.json"
        assert result.glb_path.read_bytes() == _build_minimal_glb()

        manifest = json.loads(result.manifest_path.read_text(encoding="utf-8"))
        assert manifest == {
            "schemaVersion": 1,
            "slug": "naiwa_hoodie",
            "kind": "naiwa",
            "displayName": "Hoodie Naiwa",
            "subtitle": "Vinyl 3D Naiwa",
            "glbFile": "model.glb",
            "targetHeightMeters": 0.92,
            "maxTriangles": 16_000,
            "locomotion": "BipedWaddle",
            "locomotionProfile": "biped_waddle",
            "slot": "Face",
            "scale": 1.0,
            "accentHex": "23252A",
        }

    asyncio.run(_scenario())


def test_diy_packager_generate_and_pack_with_collaborators(tmp_path: Path) -> None:
    async def _scenario() -> None:
        polisher = StubPolisher()
        generator = StubGenerator(with_preview=True)
        assert isinstance(polisher, MeshPolisher)
        assert isinstance(generator, MeshGenerator)

        packager = DiyPackager(polisher=polisher, generator=generator)
        spec = PolishSpec(kind="cat", target_height_m=0.68, max_triangles=12_000)
        result = await packager.generate_and_pack(
            output_dir=tmp_path / "Avatars",
            slug="cat_camellia",
            display_name="Camellia Cat",
            spec=spec,
            prompt="white vinyl cat",
        )

        assert len(polisher.calls) == 1
        assert result.glb_path.is_file()
        assert (result.package_dir / "preview.png").is_file()
        manifest = json.loads(result.manifest_path.read_text(encoding="utf-8"))
        assert manifest["localOnly"] is True
        assert manifest["locomotion"] == "StylizedCat"
        assert manifest["locomotionProfile"] == "quadruped_cat"

    asyncio.run(_scenario())


# ---------------------------------------------------------------------------
# 2. Boundary validation tests
# ---------------------------------------------------------------------------


def test_polish_spec_and_package_result_boundary_validation(tmp_path: Path) -> None:
    with pytest.raises(ValueError, match="Unsupported kind"):
        PolishSpec(kind="dragon", target_height_m=1.0, max_triangles=1000)

    with pytest.raises(ValueError, match="target_height_m"):
        PolishSpec(kind="naiwa", target_height_m=0.0, max_triangles=1000)

    with pytest.raises(ValueError, match="max_triangles"):
        PolishSpec(kind="naiwa", target_height_m=0.9, max_triangles=3)

    with pytest.raises(ValueError, match="Invalid slug"):
        DiyPackageResult(
            slug="UPPERCASE",
            package_dir=tmp_path / "pkg",
            manifest_path=tmp_path / "pkg" / "manifest.json",
            glb_path=tmp_path / "pkg" / "model.glb",
        )

    with pytest.raises(ValueError, match="blender_executable"):
        BlenderMeshPolisher(blender_executable="   ")

    with pytest.raises(FileNotFoundError):
        BlenderMeshPolisher(script_path=tmp_path / "nonexistent_script.py")

    with pytest.raises(ValueError, match="timeout_s"):
        BlenderMeshPolisher(timeout_s=0.0)


@pytest.mark.parametrize(
    ("pack_kwargs", "expected_match"),
    [
        ({"slug": "../escape"}, "Invalid slug"),
        ({"slug": "a"}, "Invalid slug"),
        ({"display_name": "   "}, "display_name"),
        ({"display_name": "X" * 21}, "display_name"),
        ({"subtitle": ""}, "subtitle"),
        ({"subtitle": "Y" * 25}, "subtitle"),
        ({"slot": "LeftEar"}, "Unsupported slot"),
        ({"scale": -1.0}, "scale"),
        ({"accent_hex": "GGGGGG"}, "accent_hex"),
    ],
)
def test_diy_packager_manifest_field_boundaries(
    tmp_path: Path,
    pack_kwargs: dict[str, object],
    expected_match: str,
) -> None:
    async def _scenario() -> None:
        raw_glb = tmp_path / "ok.glb"
        raw_glb.write_bytes(_build_minimal_glb())
        packager = DiyPackager()
        defaults: dict[str, object] = {
            "source_glb": raw_glb,
            "output_dir": tmp_path / "Out",
            "slug": "valid_slug",
            "display_name": "Valid Name",
            "subtitle": "Valid Subtitle",
            "spec": PolishSpec(kind="prop", target_height_m=0.5, max_triangles=4000),
            "polish": False,
        }
        defaults.update(pack_kwargs)
        with pytest.raises(ValueError, match=expected_match):
            await packager.pack_glb(**defaults)  # type: ignore[arg-type]

    asyncio.run(_scenario())


def test_diy_packager_height_bounds(tmp_path: Path) -> None:
    async def _scenario() -> None:
        raw_glb = tmp_path / "ok.glb"
        raw_glb.write_bytes(_build_minimal_glb())
        packager = DiyPackager()
        with pytest.raises(ValueError, match="target_height_m"):
            await packager.pack_glb(
                source_glb=raw_glb,
                output_dir=tmp_path / "Out",
                slug="too_tall",
                display_name="Too Tall",
                spec=PolishSpec(kind="naiwa", target_height_m=3.2, max_triangles=8000),
                polish=False,
            )

    asyncio.run(_scenario())


# ---------------------------------------------------------------------------
# 3. Fail-closed & Headless Blender 5.3 integration tests
# ---------------------------------------------------------------------------


def test_fail_closed_on_missing_collaborators_and_corrupt_glb(tmp_path: Path) -> None:
    async def _scenario() -> None:
        raw_glb = tmp_path / "valid.glb"
        raw_glb.write_bytes(_build_minimal_glb())
        spec = PolishSpec(kind="naiwa", target_height_m=0.92, max_triangles=8000)

        packager_no_deps = DiyPackager()
        with pytest.raises(MeshGenerationError, match="requires a MeshPolisher"):
            await packager_no_deps.pack_glb(
                source_glb=raw_glb,
                output_dir=tmp_path / "Out",
                slug="needs_polish",
                display_name="Needs Polish",
                spec=spec,
                polish=True,
            )

        with pytest.raises(MeshGenerationError, match="requires a MeshGenerator"):
            await packager_no_deps.generate_and_pack(
                output_dir=tmp_path / "Out",
                slug="needs_gen",
                display_name="Needs Gen",
                spec=spec,
                prompt="naiwa",
            )

        bad_magic = tmp_path / "bad_magic.glb"
        bad_magic.write_bytes(b"NOTG" + b"\x00" * 20)
        with pytest.raises(MeshGenerationError, match="Invalid binary GLB header"):
            await packager_no_deps.pack_glb(
                source_glb=bad_magic,
                output_dir=tmp_path / "Out",
                slug="bad_magic",
                display_name="Bad Magic",
                spec=spec,
                polish=False,
            )

        bad_length = tmp_path / "bad_len.glb"
        bad_length.write_bytes(struct.pack("<4sII", b"glTF", 2, 9999) + b"1234")
        with pytest.raises(MeshGenerationError, match="declared byte length"):
            await packager_no_deps.pack_glb(
                source_glb=bad_length,
                output_dir=tmp_path / "Out",
                slug="bad_len",
                display_name="Bad Len",
                spec=spec,
                polish=False,
            )

        tiny_cap = DiyPackager(max_file_bytes=16)
        with pytest.raises(MeshGenerationError, match="exceeds limit"):
            await tiny_cap.pack_glb(
                source_glb=raw_glb,
                output_dir=tmp_path / "Out",
                slug="oversized",
                display_name="Oversized",
                spec=spec,
                polish=False,
            )

    asyncio.run(_scenario())


def test_polisher_fail_closed_on_missing_binary_and_timeout(tmp_path: Path, monkeypatch) -> None:
    async def _scenario() -> None:
        raw_glb = tmp_path / "valid.glb"
        raw_glb.write_bytes(_build_minimal_glb())
        spec = PolishSpec(kind="prop", target_height_m=0.5, max_triangles=2000)

        missing_exec = BlenderMeshPolisher(blender_executable="/nonexistent/blender-bin")
        with pytest.raises(MeshGenerationError, match="Unable to launch Blender"):
            await missing_exec.polish(
                input_glb=raw_glb,
                output_glb=tmp_path / "out.glb",
                spec=spec,
            )

        # Keep a real, killable subprocess on Windows as well as POSIX.
        spawn = asyncio.create_subprocess_exec

        async def slow_blender(*args, **kwargs):
            return await spawn(sys.executable, "-c", "import time; time.sleep(10)", **kwargs)

        monkeypatch.setattr(asyncio, "create_subprocess_exec", slow_blender)
        timed_polisher = BlenderMeshPolisher(timeout_s=0.06)
        with pytest.raises(MeshGenerationError, match="timed out"):
            await timed_polisher.polish(
                input_glb=raw_glb,
                output_glb=tmp_path / "never.glb",
                spec=spec,
            )
        assert not (tmp_path / "never.glb").exists()

    asyncio.run(_scenario())


@pytest.mark.skipif(shutil.which("blender") is None, reason="Blender CLI is required")
def test_headless_blender_polish_rig_decimate_sockets_and_reimport(
    tmp_path: Path,
) -> None:
    async def _scenario() -> None:
        blender_bin = shutil.which("blender")
        assert blender_bin is not None

        raw_glb = tmp_path / "procedural_raw.glb"
        build_raw_expr = f"""
import bpy
bpy.ops.wm.read_factory_settings(use_empty=True)

bpy.ops.mesh.primitive_uv_sphere_add(segments=48, ring_count=32, radius=0.8, location=(1.2, -0.5, 2.5))
body = bpy.context.active_object
body.name = "RawBody"

bpy.ops.mesh.primitive_uv_sphere_add(segments=16, ring_count=12, radius=0.22, location=(1.95, -0.5, 2.55))
arm_l = bpy.context.active_object
arm_l.name = "RawArmA"

bpy.ops.mesh.primitive_uv_sphere_add(segments=16, ring_count=12, radius=0.22, location=(0.45, -0.5, 2.55))
arm_r = bpy.context.active_object
arm_r.name = "RawArmB"

bpy.ops.mesh.primitive_cone_add(vertices=16, radius1=0.15, depth=0.6, location=(1.2, -1.45, 2.8))
nose = bpy.context.active_object
nose.rotation_euler = (1.5707963, 0.0, 0.0)

bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1, radius=0.002, location=(1.2, -0.5, 5.0))
debris = bpy.context.active_object
debris.name = "TinyDebris"

mat = bpy.data.materials.new(name="ToyVinylPBR")
bsdf = mat.node_tree.nodes["Principled BSDF"]
img = bpy.data.images.new("BaseTex", width=8, height=8)
img.pixels[:] = [0.95, 0.78, 0.22, 1.0] * 64
tex_node = mat.node_tree.nodes.new("ShaderNodeTexImage")
tex_node.image = img
mat.node_tree.links.new(tex_node.outputs["Color"], bsdf.inputs["Base Color"])
bsdf.inputs["Roughness"].default_value = 0.36

for obj in (body, arm_l, arm_r, nose, debris):
    obj.data.materials.append(mat)

bpy.ops.export_scene.gltf(filepath={str(raw_glb)!r}, export_format="GLB", export_yup=True)
"""
        subprocess.run(
            [
                blender_bin,
                "-b",
                "--factory-startup",
                "--python-exit-code",
                "1",
                "--python-expr",
                build_raw_expr,
            ],
            check=True,
            capture_output=True,
            text=True,
        )
        assert raw_glb.is_file()

        polisher = BlenderMeshPolisher(blender_executable=blender_bin, timeout_s=120.0)
        packager = DiyPackager(polisher=polisher)

        naiwa_pkg = await packager.pack_glb(
            source_glb=raw_glb,
            output_dir=tmp_path / "DIY" / "Avatars",
            slug="naiwa_test",
            display_name="Naiwa Test",
            spec=PolishSpec(kind="naiwa", target_height_m=0.92, max_triangles=700),
            polish=True,
        )
        cat_glb = await polisher.polish(
            input_glb=raw_glb,
            output_glb=tmp_path / "cat_polished.glb",
            spec=PolishSpec(kind="cat", target_height_m=0.68, max_triangles=750),
        )
        prop_glb = await polisher.polish(
            input_glb=raw_glb,
            output_glb=tmp_path / "prop_polished.glb",
            spec=PolishSpec(kind="prop", target_height_m=0.45, max_triangles=99_999),
        )

        inspect_report = tmp_path / "inspect.json"
        inspect_expr = f"""
import json, bpy, numpy as np

def inspect_glb(path):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=path)
    helper = bpy.data.collections.get("glTF_not_exported")
    helper_names = {{o.name for o in helper.all_objects}} if helper else set()
    meshes = [o for o in bpy.context.scene.objects if o.type == "MESH" and o.name not in helper_names]
    arms = [o for o in bpy.context.scene.objects if o.type == "ARMATURE"]
    empties = {{o.name: list(o.matrix_world.translation) for o in bpy.context.scene.objects if o.type == "EMPTY"}}
    assert len(meshes) == 1
    mobj = meshes[0]
    mobj.data.calc_loop_triangles()
    verts = np.array([tuple(mobj.matrix_world @ v.co) for v in mobj.data.vertices])
    vmin = verts.min(axis=0).tolist()
    vmax = verts.max(axis=0).tolist()
    weight_sums = [sum(g.weight for g in v.groups) for v in mobj.data.vertices]
    has_tex = any(
        any(n.type == "TEX_IMAGE" for n in mat.node_tree.nodes)
        for mat in mobj.data.materials if mat and mat.node_tree
    )
    bones = sorted(arms[0].data.bones.keys()) if arms else []
    return {{
        "tris": len(mobj.data.loop_triangles),
        "vmin": vmin,
        "vmax": vmax,
        "bones": bones,
        "sockets": empties,
        "min_w_sum": min(weight_sums) if weight_sums else 0.0,
        "max_w_sum": max(weight_sums) if weight_sums else 0.0,
        "has_tex": has_tex,
    }}

report = {{
    "naiwa": inspect_glb({str(naiwa_pkg.glb_path)!r}),
    "cat": inspect_glb({str(cat_glb)!r}),
    "prop": inspect_glb({str(prop_glb)!r}),
}}
with open({str(inspect_report)!r}, "w", encoding="utf-8") as fh:
    json.dump(report, fh)
"""
        subprocess.run(
            [
                blender_bin,
                "-b",
                "--factory-startup",
                "--python-exit-code",
                "1",
                "--python-expr",
                inspect_expr,
            ],
            check=True,
            capture_output=True,
            text=True,
        )
        report = json.loads(inspect_report.read_text(encoding="utf-8"))

        naiwa = report["naiwa"]
        assert naiwa["tris"] <= 700
        assert naiwa["has_tex"] is True
        assert abs(naiwa["vmin"][2] - 0.0) < 1e-3
        assert abs((naiwa["vmax"][2] - naiwa["vmin"][2]) - 0.92) < 2e-3
        assert abs(0.5 * (naiwa["vmin"][0] + naiwa["vmax"][0])) < 2e-3
        assert abs(0.5 * (naiwa["vmin"][1] + naiwa["vmax"][1])) < 2e-3
        assert naiwa["bones"] == sorted(
            ["Root", "Hips", "Belly", "Chest", "Head", "ArmL", "ArmR", "LegL", "LegR"]
        )
        assert sorted(naiwa["sockets"].keys()) == sorted(
            [
                "Socket_HeadTop",
                "Socket_Face",
                "Socket_Neck",
                "Socket_Back",
                "Socket_HandL",
                "Socket_HandR",
            ]
        )
        assert naiwa["sockets"]["Socket_Face"][1] > 0.0
        assert naiwa["sockets"]["Socket_Back"][1] < 0.0
        assert naiwa["sockets"]["Socket_HandL"][0] < 0.0
        assert naiwa["sockets"]["Socket_HandR"][0] > 0.0
        assert abs(naiwa["min_w_sum"] - 1.0) < 1e-2
        assert abs(naiwa["max_w_sum"] - 1.0) < 1e-2

        cat = report["cat"]
        assert cat["tris"] <= 750
        assert abs((cat["vmax"][2] - cat["vmin"][2]) - 0.68) < 2e-3
        assert cat["bones"] == sorted(
            [
                "Root",
                "Hips",
                "Belly",
                "Chest",
                "Head",
                "ArmL",
                "ArmR",
                "LegL",
                "LegR",
                "Tail",
                "EarL",
                "EarR",
            ]
        )
        assert len(cat["sockets"]) == 6

        prop = report["prop"]
        assert prop["tris"] > 1500
        assert prop["bones"] == []
        assert prop["sockets"] == {}
        assert abs(prop["vmin"][2] - 0.0) < 1e-3
        assert abs((prop["vmax"][2] - prop["vmin"][2]) - 0.45) < 2e-3

    asyncio.run(_scenario())
