"""Shared protocols, immutable value objects, and domain exceptions for the mesh3d pipeline.

Provider adapters (``hunyuan``), headless Blender execution (``polish``), and DIY
bundle assembly (``diy_pack``) depend exclusively on this contract module so any
collaborator can be swapped without modifying sibling implementations.
"""
from __future__ import annotations

from collections.abc import Mapping, Sequence
from dataclasses import dataclass
import math
from pathlib import Path
import re
from typing import Protocol, runtime_checkable

ALLOWED_VIEW_TYPES: frozenset[str] = frozenset(
    {
        "front",
        "left",
        "right",
        "back",
        "left_front",
        "right_front",
        "top",
        "bottom",
    }
)
ALLOWED_POLISH_KINDS: frozenset[str] = frozenset({"naiwa", "cat", "prop"})
SLUG_PATTERN: re.Pattern[str] = re.compile(r"^[a-z0-9_-]{2,32}$")
_MIN_TRIANGLES = 4


def _require_file_path(value: Path, field_name: str) -> Path:
    raw_text = str(value).strip()
    if not raw_text:
        raise ValueError(f"{field_name} is required")
    path = Path(value)
    if not path.name:
        raise ValueError(f"{field_name} must name a concrete path")
    return path


class MeshGenerationError(RuntimeError):
    """Domain failure raised when 3D generation, polishing, or packaging fails safely.

    Messages attached to this exception are sanitized by callers so API keys and
    authorization headers never appear in logs or tracebacks.

    Example::

        from mesh3d.base import MeshGenerationError

        err = MeshGenerationError("Hunyuan3D job timed out after 420.0s")
        print(isinstance(err, RuntimeError))
    """


@dataclass(frozen=True, slots=True, kw_only=True)
class ViewImage:
    """Single reference view image for multi-view 3D generation.

    Example::

        from pathlib import Path
        from mesh3d.base import ViewImage

        front = ViewImage(view_type="front", image_path=Path("naiwa_front.png"))
        print(front.view_type, front.image_path.name)
    """

    view_type: str
    image_path: Path

    def __post_init__(self) -> None:
        normalized_view = self.view_type.strip().lower()
        if normalized_view not in ALLOWED_VIEW_TYPES:
            raise ValueError(f"Unsupported view_type: {self.view_type!r}")
        object.__setattr__(self, "view_type", normalized_view)
        object.__setattr__(
            self,
            "image_path",
            _require_file_path(self.image_path, "image_path"),
        )


@dataclass(frozen=True, slots=True, kw_only=True)
class GeneratedMesh:
    """Downloaded raw 3D generation result with optional preview and provider payload.

    Example::

        from pathlib import Path
        from mesh3d.base import GeneratedMesh

        result = GeneratedMesh(
            job_id="job-1001",
            glb_path=Path("/tmp/naiwa.glb"),
            preview_path=None,
            raw={"Response": {"JobId": "job-1001", "Status": "DONE"}},
        )
        print(result.job_id)
    """

    job_id: str
    glb_path: Path
    preview_path: Path | None = None
    raw: object = None

    def __post_init__(self) -> None:
        cleaned_job_id = self.job_id.strip()
        if not cleaned_job_id:
            raise ValueError("job_id is required")
        object.__setattr__(self, "job_id", cleaned_job_id)
        object.__setattr__(
            self,
            "glb_path",
            _require_file_path(self.glb_path, "glb_path"),
        )
        if self.preview_path is not None:
            object.__setattr__(
                self,
                "preview_path",
                _require_file_path(self.preview_path, "preview_path"),
            )


@dataclass(frozen=True, slots=True, kw_only=True)
class PolishSpec:
    """Target geometry, orientation, and rig parameters for headless Blender polishing.

    Example::

        from mesh3d.base import PolishSpec

        spec = PolishSpec(
            kind="naiwa",
            target_height_m=0.92,
            max_triangles=16_000,
            face_negative_z=True,
        )
        print(spec.kind, spec.target_height_m)
    """

    kind: str
    target_height_m: float
    max_triangles: int
    face_negative_z: bool = True
    yaw_deg: float | None = None

    def __post_init__(self) -> None:
        normalized_kind = self.kind.strip().lower()
        if normalized_kind not in ALLOWED_POLISH_KINDS:
            raise ValueError(
                f"Unsupported kind {self.kind!r}; expected one of {sorted(ALLOWED_POLISH_KINDS)}"
            )
        if (
            isinstance(self.target_height_m, bool)
            or not math.isfinite(self.target_height_m)
            or self.target_height_m <= 0.0
        ):
            raise ValueError("target_height_m must be a finite positive number")
        if isinstance(self.max_triangles, bool) or self.max_triangles < _MIN_TRIANGLES:
            raise ValueError(f"max_triangles must be at least {_MIN_TRIANGLES}")
        if not isinstance(self.face_negative_z, bool):
            raise ValueError("face_negative_z must be a bool")
        if self.yaw_deg is not None and (
            isinstance(self.yaw_deg, bool) or not math.isfinite(self.yaw_deg)
        ):
            raise ValueError("yaw_deg must be finite when specified")
        object.__setattr__(self, "kind", normalized_kind)
        object.__setattr__(self, "target_height_m", float(self.target_height_m))


@dataclass(frozen=True, slots=True, kw_only=True)
class DiyPackageResult:
    """Completed DIY asset bundle containing a validated manifest and binary GLB.

    Example::

        from pathlib import Path
        from mesh3d.base import DiyPackageResult

        pkg = DiyPackageResult(
            slug="naiwa_classic",
            package_dir=Path("/tmp/DIY/Avatars/naiwa_classic"),
            manifest_path=Path("/tmp/DIY/Avatars/naiwa_classic/manifest.json"),
            glb_path=Path("/tmp/DIY/Avatars/naiwa_classic/model.glb"),
        )
        print(pkg.slug)
    """

    slug: str
    package_dir: Path
    manifest_path: Path
    glb_path: Path

    def __post_init__(self) -> None:
        if not SLUG_PATTERN.fullmatch(self.slug):
            raise ValueError(
                f"Invalid slug {self.slug!r}; must match {SLUG_PATTERN.pattern}"
            )
        object.__setattr__(
            self,
            "package_dir",
            _require_file_path(self.package_dir, "package_dir"),
        )
        object.__setattr__(
            self,
            "manifest_path",
            _require_file_path(self.manifest_path, "manifest_path"),
        )
        object.__setattr__(
            self,
            "glb_path",
            _require_file_path(self.glb_path, "glb_path"),
        )


@runtime_checkable
class AsyncHttpTransport(Protocol):
    """Narrow async HTTP transport for JSON RPC calls and binary artifact downloads."""

    async def post_json(
        self,
        url: str,
        payload: Mapping[str, object],
        *,
        headers: Mapping[str, str],
        timeout_s: float,
    ) -> Mapping[str, object]: ...

    async def download_file(
        self,
        url: str,
        destination: Path,
        *,
        timeout_s: float,
    ) -> Path: ...


@runtime_checkable
class MeshGenerator(Protocol):
    """Pluggable async 3D mesh generation collaborator."""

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
    ) -> GeneratedMesh: ...


@runtime_checkable
class MeshPolisher(Protocol):
    """Pluggable async mesh cleanup, normalization, and rigging collaborator."""

    async def polish(
        self,
        *,
        input_glb: Path,
        output_glb: Path,
        spec: PolishSpec,
    ) -> Path: ...
