"""Async orchestrator driving headless Blender 5.3 actor cleanup, normalization, and rigging.

This module wraps ``blender_polish_actor.py`` via ``asyncio.create_subprocess_exec``
with explicit timeouts, subprocess termination on cancellation, and binary GLB
magic-header verification on the emitted artifact.
"""
from __future__ import annotations

import asyncio
from contextlib import suppress
import math
from pathlib import Path
import struct

from .base import MeshGenerationError, PolishSpec

_GLB_HEADER_STRUCT = struct.Struct("<4sII")
_GLB_MAGIC = b"glTF"
_GLB_VERSION = 2
_DEFAULT_SCRIPT_PATH = Path(__file__).resolve().parent.parent / "blender_polish_actor.py"


def _verify_glb_file(path: Path) -> None:
    if not path.is_file():
        raise MeshGenerationError(f"Polished GLB file was not created: {path}")
    size = path.stat().st_size
    if size < _GLB_HEADER_STRUCT.size:
        raise MeshGenerationError(
            f"Polished GLB file is truncated ({size} bytes): {path.name}"
        )
    with path.open("rb") as handle:
        header = handle.read(_GLB_HEADER_STRUCT.size)
    magic, version, declared_length = _GLB_HEADER_STRUCT.unpack(header)
    if magic != _GLB_MAGIC or version != _GLB_VERSION:
        raise MeshGenerationError(
            f"Polished GLB has invalid header (magic={magic!r}, version={version}): {path.name}"
        )
    if declared_length != size:
        raise MeshGenerationError(
            f"Polished GLB declared length {declared_length} != actual size {size}: {path.name}"
        )


class BlenderMeshPolisher:
    """Run headless Blender 5.3 asynchronously to clean, normalize, decimate, and rig a GLB.

    Example::

        import asyncio
        from mesh3d import BlenderMeshPolisher, PolishSpec

        async def main() -> None:
            polisher = BlenderMeshPolisher(blender_executable="blender")
            spec = PolishSpec(kind="naiwa", target_height_m=0.92, max_triangles=16_000)
            print(polisher.script_path.name, spec.kind)

        asyncio.run(main())
    """

    def __init__(
        self,
        *,
        blender_executable: str | Path = "blender",
        script_path: Path | None = None,
        timeout_s: float = 300.0,
    ) -> None:
        exec_text = str(blender_executable).strip()
        if not exec_text:
            raise ValueError("blender_executable is required")
        resolved_script = (
            Path(script_path).resolve()
            if script_path is not None
            else _DEFAULT_SCRIPT_PATH
        )
        if not resolved_script.is_file():
            raise FileNotFoundError(
                f"Blender polish script does not exist: {resolved_script}"
            )
        if isinstance(timeout_s, bool) or not math.isfinite(timeout_s) or timeout_s <= 0.0:
            raise ValueError("timeout_s must be finite and positive")

        self._blender_executable = exec_text
        self._script_path = resolved_script
        self._timeout_s = float(timeout_s)

    @property
    def script_path(self) -> Path:
        return self._script_path

    async def polish(
        self,
        *,
        input_glb: Path,
        output_glb: Path,
        spec: PolishSpec,
    ) -> Path:
        if not isinstance(spec, PolishSpec):
            raise TypeError("spec must be a PolishSpec instance")
        src = Path(input_glb)
        dst = Path(output_glb)
        if not str(input_glb).strip() or not src.is_file():
            raise FileNotFoundError(f"Input GLB does not exist: {src}")
        if not str(output_glb).strip() or not dst.name:
            raise ValueError("output_glb must name a destination GLB file")

        await asyncio.to_thread(dst.parent.mkdir, parents=True, exist_ok=True)
        yaw_deg = (
            spec.yaw_deg
            if spec.yaw_deg is not None
            else (180.0 if spec.face_negative_z else 0.0)
        )
        face_flag = (
            "--face-negative-z" if spec.face_negative_z else "--no-face-negative-z"
        )
        cmd = [
            self._blender_executable,
            "-b",
            "--factory-startup",
            "--python-exit-code",
            "1",
            "-P",
            str(self._script_path),
            "--",
            "--input",
            str(src),
            "--output",
            str(dst),
            "--kind",
            spec.kind,
            "--height",
            f"{spec.target_height_m:.6f}",
            "--max-tris",
            str(spec.max_triangles),
            "--yaw-deg",
            f"{yaw_deg:.6f}",
            face_flag,
        ]

        try:
            process = await asyncio.create_subprocess_exec(
                *cmd,
                stdout=asyncio.subprocess.PIPE,
                stderr=asyncio.subprocess.PIPE,
            )
        except OSError as exc:
            raise MeshGenerationError(
                f"Unable to launch Blender executable {self._blender_executable!r}: {exc}"
            ) from exc

        try:
            async with asyncio.timeout(self._timeout_s):
                stdout_bytes, stderr_bytes = await process.communicate()
        except TimeoutError as exc:
            await self._terminate_process(process, dst)
            raise MeshGenerationError(
                f"Blender polish timed out after {self._timeout_s:.1f}s for {src.name}"
            ) from exc
        except asyncio.CancelledError:
            await self._terminate_process(process, dst)
            raise

        if process.returncode != 0:
            with suppress(OSError):
                dst.unlink()
            stderr_tail = stderr_bytes.decode("utf-8", "replace").strip()
            stdout_tail = stdout_bytes.decode("utf-8", "replace").strip()
            detail = stderr_tail or stdout_tail or "unknown Blender error"
            tail_lines = "\n".join(detail.splitlines()[-12:])
            raise MeshGenerationError(
                f"Blender polish exited with code {process.returncode}: {tail_lines}"
            )

        await asyncio.to_thread(_verify_glb_file, dst)
        return dst

    async def _terminate_process(
        self,
        process: asyncio.subprocess.Process,
        partial_output: Path,
    ) -> None:
        if process.returncode is None:
            with suppress(ProcessLookupError):
                process.kill()
            with suppress(Exception):
                await process.wait()
        with suppress(OSError):
            partial_output.unlink()
