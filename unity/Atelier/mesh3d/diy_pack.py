"""Assemble validated OpenCampus DIY asset packages (``manifest.json`` + ``model.glb``).

``DiyPackager`` coordinates optional 3D generation and Blender polishing via
injected protocol collaborators, validates binary GLB headers and manifest fields
at the boundary, and writes ready-to-load DIY folders for Unity's ``DiyValidator``.
"""
from __future__ import annotations

import argparse
import asyncio
import json
import math
import os
import re
import shutil
import struct
import tempfile
from collections.abc import Sequence
from contextlib import suppress
from pathlib import Path

from .base import (
    SLUG_PATTERN,
    DiyPackageResult,
    MeshGenerationError,
    MeshGenerator,
    MeshPolisher,
    PolishSpec,
    ViewImage,
)

_GLB_HEADER_STRUCT = struct.Struct("<4sII")
_GLB_MAGIC = b"glTF"
_GLB_VERSION = 2
_GLB_FILENAME = "model.glb"
_MANIFEST_FILENAME = "manifest.json"
_MIN_HEIGHT_M = 0.25
_MAX_HEIGHT_M = 2.50
_MAX_DISPLAY_NAME_LEN = 20
_MAX_SUBTITLE_LEN = 24
_MAX_FILE_BYTES = 33_554_432
_ALLOWED_SLOTS: frozenset[str] = frozenset(
    {"HeadTop", "Face", "Neck", "Back", "HandL", "HandR"}
)
_HEX_COLOR_PATTERN: re.Pattern[str] = re.compile(r"^[0-9A-Fa-f]{6}$")

_LOCOMOTION_BY_KIND: dict[str, tuple[str, str]] = {
    "naiwa": ("BipedWaddle", "biped_waddle"),
    "cat": ("StylizedCat", "quadruped_cat"),
    "prop": ("FloatingMascot", "floating_mascot"),
}


def _validate_glb_binary(path: Path, *, max_bytes: int = _MAX_FILE_BYTES) -> int:
    if not path.is_file():
        raise MeshGenerationError(f"GLB file does not exist: {path}")
    size = path.stat().st_size
    if size < _GLB_HEADER_STRUCT.size:
        raise MeshGenerationError(f"GLB file is too small ({size} bytes): {path.name}")
    if size > max_bytes:
        raise MeshGenerationError(
            f"GLB file size {size} bytes exceeds limit {max_bytes} bytes: {path.name}"
        )
    with path.open("rb") as handle:
        header = handle.read(_GLB_HEADER_STRUCT.size)
    magic, version, declared_length = _GLB_HEADER_STRUCT.unpack(header)
    if magic != _GLB_MAGIC or version != _GLB_VERSION:
        raise MeshGenerationError(
            f"Invalid binary GLB header (magic={magic!r}, version={version}) in {path.name}"
        )
    if declared_length != size:
        raise MeshGenerationError(
            f"GLB declared byte length {declared_length} does not match file size {size} in {path.name}"
        )
    return size


class DiyPackager:
    """Package polished 3D GLB models and validated ``manifest.json`` bundles for Unity DIY loading.

    Example::

        import asyncio
        import struct
        import tempfile
        from pathlib import Path
        from mesh3d import DiyPackager, PolishSpec

        async def main() -> None:
            with tempfile.TemporaryDirectory() as tmp:
                root = Path(tmp)
                raw_glb = root / "sample.glb"
                json_chunk = b'{"asset":{"version":"2.0"}}  '
                total_len = 12 + 8 + len(json_chunk)
                raw_glb.write_bytes(
                    struct.pack("<4sII", b"glTF", 2, total_len)
                    + struct.pack("<I4s", len(json_chunk), b"JSON")
                    + json_chunk
                )
                packager = DiyPackager()
                result = await packager.pack_glb(
                    source_glb=raw_glb,
                    output_dir=root / "Avatars",
                    slug="demo_naiwa",
                    display_name="Demo Naiwa",
                    spec=PolishSpec(kind="naiwa", target_height_m=0.92, max_triangles=16_000),
                    polish=False,
                )
                print(result.manifest_path.exists(), result.glb_path.name)

        asyncio.run(main())
    """

    def __init__(
        self,
        *,
        polisher: MeshPolisher | None = None,
        generator: MeshGenerator | None = None,
        max_file_bytes: int = _MAX_FILE_BYTES,
    ) -> None:
        if polisher is not None and not isinstance(polisher, MeshPolisher):
            raise TypeError("polisher must satisfy MeshPolisher")
        if generator is not None and not isinstance(generator, MeshGenerator):
            raise TypeError("generator must satisfy MeshGenerator")
        if isinstance(max_file_bytes, bool) or max_file_bytes < _GLB_HEADER_STRUCT.size:
            raise ValueError("max_file_bytes must be at least 12 bytes")

        self._polisher = polisher
        self._generator = generator
        self._max_file_bytes = max_file_bytes

    async def pack_glb(
        self,
        *,
        source_glb: Path,
        output_dir: Path,
        slug: str,
        display_name: str,
        spec: PolishSpec,
        subtitle: str = "DIY 3D Asset",
        slot: str = "HeadTop",
        scale: float = 1.0,
        accent_hex: str = "F6B93B",
        polish: bool = True,
        local_only: bool = False,
    ) -> DiyPackageResult:
        manifest_payload = self._build_manifest_payload(
            slug=slug,
            display_name=display_name,
            subtitle=subtitle,
            spec=spec,
            slot=slot,
            scale=scale,
            accent_hex=accent_hex,
        )
        if not str(output_dir).strip():
            raise ValueError("output_dir is required")

        if local_only:
            manifest_payload["localOnly"] = True

        src = Path(source_glb)
        await asyncio.to_thread(
            _validate_glb_binary,
            src,
            max_bytes=self._max_file_bytes,
        )

        package_dir = Path(output_dir) / slug
        await asyncio.to_thread(package_dir.mkdir, parents=True, exist_ok=True)
        dest_glb = package_dir / _GLB_FILENAME
        manifest_path = package_dir / _MANIFEST_FILENAME

        if polish:
            if self._polisher is None:
                raise MeshGenerationError(
                    "DiyPackager requires a MeshPolisher instance when polish=True"
                )
            await self._polisher.polish(
                input_glb=src,
                output_glb=dest_glb,
                spec=spec,
            )
        else:
            await asyncio.to_thread(self._copy_atomic, src, dest_glb)

        await asyncio.to_thread(
            _validate_glb_binary,
            dest_glb,
            max_bytes=self._max_file_bytes,
        )
        await asyncio.to_thread(
            self._write_manifest_atomic,
            manifest_path,
            manifest_payload,
        )

        return DiyPackageResult(
            slug=slug,
            package_dir=package_dir,
            manifest_path=manifest_path,
            glb_path=dest_glb,
        )

    async def generate_and_pack(
        self,
        *,
        output_dir: Path,
        slug: str,
        display_name: str,
        spec: PolishSpec,
        prompt: str | None = None,
        image_path: Path | None = None,
        views: Sequence[ViewImage] = (),
        subtitle: str = "DIY 3D Asset",
        slot: str = "HeadTop",
        scale: float = 1.0,
        accent_hex: str = "F6B93B",
        enable_pbr: bool = True,
        work_dir: Path | None = None,
        **generation_overrides: object,
    ) -> DiyPackageResult:
        if self._generator is None:
            raise MeshGenerationError(
                "DiyPackager requires a MeshGenerator instance for generate_and_pack"
            )
        self._build_manifest_payload(
            slug=slug,
            display_name=display_name,
            subtitle=subtitle,
            spec=spec,
            slot=slot,
            scale=scale,
            accent_hex=accent_hex,
        )

        if (Path(output_dir) / slug).exists():
            raise FileExistsError("The package slug already exists. Choose another before uploading.")

        owns_temp = work_dir is None
        staging_dir = (
            Path(tempfile.mkdtemp(prefix=f"mesh3d_{slug}_"))
            if work_dir is None
            else Path(work_dir)
        )
        try:
            generated = await self._generator.generate(
                output_dir=staging_dir,
                slug=slug,
                prompt=prompt,
                image_path=image_path,
                views=views,
                enable_pbr=enable_pbr,
                **generation_overrides,
            )
            result = await self.pack_glb(
                source_glb=generated.glb_path,
                output_dir=output_dir,
                slug=slug,
                display_name=display_name,
                subtitle=subtitle,
                spec=spec,
                slot=slot,
                scale=scale,
                accent_hex=accent_hex,
                polish=self._polisher is not None,
                local_only=True,
            )
            if generated.preview_path is not None and generated.preview_path.is_file():
                await asyncio.to_thread(
                    self._copy_atomic,
                    generated.preview_path,
                    result.package_dir / "preview.png",
                )
            return result
        finally:
            if owns_temp:
                with suppress(OSError):
                    await asyncio.to_thread(shutil.rmtree, staging_dir, True)

    def _build_manifest_payload(
        self,
        *,
        slug: str,
        display_name: str,
        subtitle: str,
        spec: PolishSpec,
        slot: str,
        scale: float,
        accent_hex: str,
    ) -> dict[str, object]:
        if not SLUG_PATTERN.fullmatch(slug):
            raise ValueError(f"Invalid slug {slug!r}; must match {SLUG_PATTERN.pattern}")
        if not isinstance(spec, PolishSpec):
            raise TypeError("spec must be a PolishSpec instance")

        cleaned_name = display_name.strip()
        if not cleaned_name or len(cleaned_name) > _MAX_DISPLAY_NAME_LEN:
            raise ValueError(
                f"display_name must be 1..{_MAX_DISPLAY_NAME_LEN} non-whitespace characters"
            )
        cleaned_subtitle = subtitle.strip()
        if not cleaned_subtitle or len(cleaned_subtitle) > _MAX_SUBTITLE_LEN:
            raise ValueError(
                f"subtitle must be 1..{_MAX_SUBTITLE_LEN} non-whitespace characters"
            )
        if not (_MIN_HEIGHT_M <= spec.target_height_m <= _MAX_HEIGHT_M):
            raise ValueError(
                f"target_height_m {spec.target_height_m} must be within [{_MIN_HEIGHT_M}, {_MAX_HEIGHT_M}]"
            )
        if slot not in _ALLOWED_SLOTS:
            raise ValueError(
                f"Unsupported slot {slot!r}; expected one of {sorted(_ALLOWED_SLOTS)}"
            )
        if isinstance(scale, bool) or not math.isfinite(scale) or scale <= 0.0:
            raise ValueError("scale must be finite and positive")

        cleaned_hex = accent_hex.strip().lstrip("#").upper()
        if not _HEX_COLOR_PATTERN.fullmatch(cleaned_hex):
            raise ValueError("accent_hex must be a 6-digit hexadecimal RGB color")

        locomotion_csharp, locomotion_profile = _LOCOMOTION_BY_KIND[spec.kind]
        return {
            "schemaVersion": 1,
            "slug": slug,
            "kind": spec.kind,
            "displayName": cleaned_name,
            "subtitle": cleaned_subtitle,
            "glbFile": _GLB_FILENAME,
            "targetHeightMeters": round(spec.target_height_m, 4),
            "maxTriangles": spec.max_triangles,
            "locomotion": locomotion_csharp,
            "locomotionProfile": locomotion_profile,
            "slot": slot,
            "scale": round(float(scale), 4),
            "accentHex": cleaned_hex,
        }

    def _copy_atomic(self, src: Path, dst: Path) -> None:
        if src.resolve() == dst.resolve():
            return
        temp_dst = dst.with_name(f".{dst.name}.part")
        try:
            shutil.copyfile(src, temp_dst)
            temp_dst.replace(dst)
        except Exception:
            with suppress(OSError):
                temp_dst.unlink()
            raise

    def _write_manifest_atomic(
        self,
        manifest_path: Path,
        payload: dict[str, object],
    ) -> None:
        temp_path = manifest_path.with_name(f".{manifest_path.name}.part")
        serialized = json.dumps(payload, indent=2, ensure_ascii=False) + "\n"
        try:
            temp_path.write_text(serialized, encoding="utf-8")
            temp_path.replace(manifest_path)
        except Exception:
            with suppress(OSError):
                temp_path.unlink()
            raise


async def _run_cli(argv: Sequence[str] | None = None) -> int:
    from .hunyuan import Hunyuan3DClient
    from .polish import BlenderMeshPolisher

    parser = argparse.ArgumentParser(
        description="Generate and/or polish a 3D GLB into an OpenCampus DIY package."
    )
    parser.add_argument("--slug", required=True, help="Package slug ([a-z0-9_-]{2,32})")
    parser.add_argument("--display-name", default="", help="Display name (1..20 chars)")
    parser.add_argument("--subtitle", default="DIY 3D Asset", help="Subtitle (1..24 chars)")
    parser.add_argument("--kind", choices=("naiwa", "cat", "prop"), default="naiwa")
    parser.add_argument("--height", type=float, default=0.92)
    parser.add_argument("--max-tris", type=int, default=16_000)
    parser.add_argument("--output-dir", type=Path, required=True)
    parser.add_argument("--input-glb", type=Path, default=None)
    parser.add_argument("--prompt", default=None)
    parser.add_argument("--image", type=Path, default=None)
    parser.add_argument(
        "--confirm-upload",
        action="store_true",
        help="Authorize this paid gateway request, including the prompt and original image files with metadata.",
    )
    parser.add_argument(
        "--view",
        action="append",
        default=[],
        help="Repeatable view_type=path pair (e.g. front=front.png)",
    )
    parser.add_argument("--skip-polish", action="store_true")
    args = parser.parse_args(argv)

    display_name = args.display_name.strip() or args.slug[:20]
    spec = PolishSpec(
        kind=args.kind,
        target_height_m=args.height,
        max_triangles=args.max_tris,
    )
    polisher = (
        None
        if args.skip_polish
        else BlenderMeshPolisher(
            blender_executable=os.environ.get("BLENDER_EXECUTABLE", "blender"),
            timeout_s=float(os.environ.get("BLENDER_TIMEOUT_S", "300.0")),
        )
    )

    if args.input_glb is not None:
        packager = DiyPackager(polisher=polisher)
        result = await packager.pack_glb(
            source_glb=args.input_glb,
            output_dir=args.output_dir,
            slug=args.slug,
            display_name=display_name,
            subtitle=args.subtitle,
            spec=spec,
            polish=not args.skip_polish,
        )
    else:
        if not args.confirm_upload:
            parser.error(
                "No upload was sent. Online generation sends your prompt and original reference "
                "files (including metadata) to HUNYUAN_3D_BASE_URL using your own key. Charges "
                "and third-party retention may apply. Review the destination and files, then use "
                "--confirm-upload for this request, or use --input-glb for local packaging."
            )
        parsed_views: list[ViewImage] = []
        for entry in args.view:
            if "=" not in entry:
                raise ValueError(f"Expected view_type=path in --view, got {entry!r}")
            vtype, vpath = entry.split("=", 1)
            parsed_views.append(ViewImage(view_type=vtype, image_path=Path(vpath)))

        client = Hunyuan3DClient(
            base_url=os.environ.get("HUNYUAN_3D_BASE_URL", ""),
            api_key=os.environ.get("HUNYUAN_3D_API_KEY", ""),
            submit_path=os.environ.get("HUNYUAN_3D_SUBMIT_PATH", "/v1/ai3d/submit"),
            query_path=os.environ.get("HUNYUAN_3D_QUERY_PATH", "/v1/ai3d/query"),
            poll_interval_s=float(os.environ.get("HUNYUAN_3D_POLL_INTERVAL_S", "8.0")),
            job_timeout_s=float(os.environ.get("HUNYUAN_3D_JOB_TIMEOUT_S", "420.0")),
        )
        packager = DiyPackager(polisher=polisher, generator=client)
        result = await packager.generate_and_pack(
            output_dir=args.output_dir,
            slug=args.slug,
            display_name=display_name,
            subtitle=args.subtitle,
            spec=spec,
            prompt=args.prompt,
            image_path=args.image,
            views=parsed_views,
            confirm_upload=args.confirm_upload,
        )

    print(
        json.dumps(
            {
                "slug": result.slug,
                "manifest": str(result.manifest_path),
                "glb": str(result.glb_path),
            }
        )
    )
    return 0


if __name__ == "__main__":  # pragma: no cover - CLI entrypoint
    raise SystemExit(asyncio.run(_run_cli()))
