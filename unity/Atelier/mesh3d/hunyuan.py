"""Async Tencent Cloud AI3D (Hunyuan 3D) client and stdlib urllib HTTP transport.

This module implements submission, rate-limit backoff, status polling, and artifact
downloading against Tencent Cloud AI3D compatible gateways while guaranteeing that
API credentials never leak into error messages or object representations.
"""
from __future__ import annotations

import asyncio
import base64
import json
import math
import time
import urllib.error
import urllib.parse
import urllib.request
from collections.abc import Mapping, Sequence
from contextlib import suppress
from pathlib import Path

from .base import (
    SLUG_PATTERN,
    AsyncHttpTransport,
    GeneratedMesh,
    MeshGenerationError,
    ViewImage,
)

_ALLOWED_SCHEMES: frozenset[str] = frozenset({"http", "https"})
_RETRYABLE_CODE_TOKENS: tuple[str, ...] = ("LimitExceeded", "JobNumExceed")
_MAX_BACKOFF_MULTIPLIER = 4.0
_REQUEST_TIMEOUT_CAP_S = 60.0
_MAX_GLB_DOWNLOAD_BYTES = 32 * 1024 * 1024
_MAX_PREVIEW_DOWNLOAD_BYTES = 12 * 1024 * 1024
_DOWNLOAD_CHUNK_BYTES = 65536
_USER_AGENT = "opencompus-mesh3d/0.1"


def _validate_http_url(url: str, field_name: str) -> str:
    cleaned = url.strip()
    if not cleaned:
        raise ValueError(f"{field_name} is required")
    parsed = urllib.parse.urlsplit(cleaned)
    if parsed.scheme.lower() not in _ALLOWED_SCHEMES or not parsed.netloc:
        raise ValueError(f"{field_name} must be an absolute http(s) URL")
    if (
        not parsed.hostname or parsed.username is not None or parsed.password is not None
        or parsed.fragment or (field_name == "base_url" and "?" in cleaned)
        or "\\" in cleaned or any(ord(c) < 33 or ord(c) == 127 for c in cleaned)
    ):
        raise ValueError(f"{field_name} contains an invalid host, credentials, or URL component")
    if parsed.scheme == "http" and parsed.hostname not in {"localhost", "127.0.0.1", "::1"}:
        raise ValueError(f"{field_name} must use HTTPS outside loopback")
    return cleaned.rstrip("/")


def _validate_endpoint_path(path: str, field_name: str) -> str:
    cleaned = path.strip()
    if not cleaned or not cleaned.startswith("/"):
        raise ValueError(f"{field_name} must start with '/'")
    if any(ch in cleaned for ch in ("\r", "\n", " ")):
        raise ValueError(f"{field_name} contains invalid whitespace characters")
    if cleaned.startswith("//") or any(c in cleaned for c in ("..", "?", "#", "\\")):
        raise ValueError(f"{field_name} must be a relative endpoint path")
    return cleaned


class _NoRedirect(urllib.request.HTTPRedirectHandler):
    """Never forward an authorized request to a different destination."""

    def redirect_request(self, req, fp, code, msg, headers, newurl):
        return None


def _sanitize_detail(detail: str, api_key: str) -> str:
    sanitized = detail
    secrets = [api_key]
    if api_key.lower().startswith("bearer "):
        raw_token = api_key[7:].strip()
        if raw_token:
            secrets.append(raw_token)
    for token in secrets:
        if token:
            sanitized = sanitized.replace(token, "[REDACTED]")
    return sanitized


def _extract_response_body(
    envelope: Mapping[str, object],
     stage: str,
) -> Mapping[str, object]:
    body = envelope.get("Response")
    if not isinstance(body, Mapping):
        raise MeshGenerationError(
            f"Hunyuan3D {stage} returned malformed envelope without Response object"
        )
    return body


def _extract_error(body: Mapping[str, object], api_key: str) -> tuple[str, str] | None:
    error_obj = body.get("Error")
    if not isinstance(error_obj, Mapping):
        return None
    raw_code = error_obj.get("Code")
    if raw_code is None or not str(raw_code).strip():
        return None
    code = _sanitize_detail(str(raw_code).strip(), api_key)
    raw_msg = error_obj.get("Message", "")
    message = _sanitize_detail(str(raw_msg).strip(), api_key)
    return code, message


def _is_retryable_error_code(code: str) -> bool:
    return any(token in code for token in _RETRYABLE_CODE_TOKENS)


class UrllibHttpTransport:
    """Zero-dependency async HTTP transport wrapping ``urllib.request`` in worker threads.

    Example::

        import asyncio
        from mesh3d.hunyuan import UrllibHttpTransport

        async def main() -> None:
            transport = UrllibHttpTransport()
            print(isinstance(transport, UrllibHttpTransport))

        asyncio.run(main())
    """

    def __init__(self, *, user_agent: str = _USER_AGENT) -> None:
        cleaned_agent = user_agent.strip()
        if not cleaned_agent:
            raise ValueError("user_agent is required")
        self._user_agent = cleaned_agent

    async def post_json(
        self,
        url: str,
        payload: Mapping[str, object],
        *,
        headers: Mapping[str, str],
        timeout_s: float,
    ) -> Mapping[str, object]:
        _validate_http_url(url, "url")
        if not math.isfinite(timeout_s) or timeout_s <= 0.0:
            raise ValueError("timeout_s must be finite and positive")
        secret = headers.get("Authorization", "")
        async with asyncio.timeout(timeout_s + 5.0):
            return await asyncio.to_thread(
                self._post_json_sync,
                url,
                payload,
                headers,
                timeout_s,
                secret,
            )

    async def download_file(
        self,
        url: str,
        destination: Path,
        *,
        timeout_s: float,
        max_bytes: int = _MAX_GLB_DOWNLOAD_BYTES,
    ) -> Path:
        _validate_http_url(url, "url")
        if not math.isfinite(timeout_s) or timeout_s <= 0.0:
            raise ValueError("timeout_s must be finite and positive")
        if max_bytes <= 0:
            raise ValueError("max_bytes must be positive")
        async with asyncio.timeout(timeout_s + 5.0):
            return await asyncio.to_thread(
                self._download_file_sync,
                url,
                destination,
                timeout_s,
                max_bytes,
            )

    def _post_json_sync(
        self,
        url: str,
        payload: Mapping[str, object],
        headers: Mapping[str, str],
        timeout_s: float,
        secret: str,
    ) -> Mapping[str, object]:
        body_bytes = json.dumps(dict(payload)).encode("utf-8")
        merged_headers = {
            "Content-Type": "application/json",
            "User-Agent": self._user_agent,
            **dict(headers),
        }
        request = urllib.request.Request(
            url,
            data=body_bytes,
            method="POST",
            headers=merged_headers,
        )
        try:
            with urllib.request.build_opener(_NoRedirect).open(request, timeout=timeout_s) as response:
                raw_text = response.read().decode("utf-8", "replace")
        except urllib.error.HTTPError as exc:
            err_body = ""
            with suppress(Exception):
                err_body = exc.read().decode("utf-8", "replace")
            detail = _sanitize_detail(err_body or str(exc.reason), secret)
            raise MeshGenerationError(
                f"HTTP {exc.code} from {urllib.parse.urlsplit(url).path}: {detail}"
            ) from exc
        except (urllib.error.URLError, TimeoutError, OSError) as exc:
            detail = _sanitize_detail(str(exc), secret)
            raise MeshGenerationError(f"Network request failed: {detail}") from exc

        try:
            decoded: object = json.loads(raw_text)
        except json.JSONDecodeError as exc:
            raise MeshGenerationError("Invalid JSON payload returned by server") from exc

        if not isinstance(decoded, Mapping):
            raise MeshGenerationError("Expected top-level JSON object from server")
        return decoded

    def _download_file_sync(
        self,
        url: str,
        destination: Path,
        timeout_s: float,
        max_bytes: int = _MAX_GLB_DOWNLOAD_BYTES,
    ) -> Path:
        destination.parent.mkdir(parents=True, exist_ok=True)
        temp_path = destination.with_name(f".{destination.name}.part")
        request = urllib.request.Request(
            url,
            method="GET",
            headers={"User-Agent": self._user_agent},
        )
        try:
            total = 0
            with urllib.request.build_opener(_NoRedirect).open(request, timeout=timeout_s) as response:
                content_length = response.headers.get("Content-Length") if response.headers else None
                if content_length is not None:
                    with suppress(ValueError):
                        if int(content_length) > max_bytes:
                            raise MeshGenerationError(
                                f"Artifact {destination.name} exceeds limit ({max_bytes} bytes)"
                            )
                with temp_path.open("wb") as handle:
                    while True:
                        chunk = response.read(_DOWNLOAD_CHUNK_BYTES)
                        if not chunk:
                            break
                        total += len(chunk)
                        if total > max_bytes:
                            raise MeshGenerationError(
                                f"Artifact {destination.name} exceeds limit ({max_bytes} bytes)"
                            )
                        handle.write(chunk)
            if total == 0:
                raise MeshGenerationError(f"Downloaded empty artifact for {destination.name}")
            temp_path.replace(destination)
            return destination
        except MeshGenerationError:
            with suppress(OSError):
                temp_path.unlink()
            raise
        except (urllib.error.HTTPError, urllib.error.URLError, TimeoutError, OSError) as exc:
            with suppress(OSError):
                temp_path.unlink()
            raise MeshGenerationError(
                f"Failed to download {destination.name}: {exc}"
            ) from exc


class Hunyuan3DClient:
    """Submit and poll Tencent Cloud AI3D (Hunyuan 3D) generation jobs asynchronously.

    Supports text prompts, single reference images, and multi-view turnaround sets
    using the PascalCase AI3D payload contract (``ImageBase64``, ``MultiViewImages``,
    ``Prompt``, ``EnablePBR``), automatic backoff when ``Response.Error.Code`` contains
    ``LimitExceeded`` or ``JobNumExceed``, and monotonic deadline enforcement.

    Example::

        import asyncio
        import os
        from pathlib import Path
        from mesh3d import Hunyuan3DClient

        async def main() -> None:
            client = Hunyuan3DClient(
                base_url=os.environ["HUNYUAN_3D_BASE_URL"],
                api_key=os.environ["HUNYUAN_3D_API_KEY"],
            )
            # Ask the user first. Their key, prompt and original images go to this gateway.
            result = await client.generate(
                confirm_upload=True,
                prompt="3D vinyl toy naiwa standing upright in symmetric A-pose",
                output_dir=Path("/tmp/hunyuan_example"),
                slug="naiwa_demo",
            )
            print(result.job_id, result.glb_path.exists())

        asyncio.run(main())
    """

    def __init__(
        self,
        *,
        base_url: str,
        api_key: str,
        submit_path: str = "/v1/ai3d/submit",
        query_path: str = "/v1/ai3d/query",
        poll_interval_s: float = 8.0,
        job_timeout_s: float = 420.0,
        transport: AsyncHttpTransport | None = None,
        **options: object,
    ) -> None:
        self._base_url = _validate_http_url(base_url, "base_url")
        cleaned_key = api_key.strip()
        if not cleaned_key:
            raise ValueError("api_key is required")
        if any(ch in cleaned_key for ch in ("\r", "\n")):
            raise ValueError("api_key must not contain newline characters")
        if cleaned_key.lower() == "bearer" or any(ord(ch) < 32 or ord(ch) == 127 for ch in api_key):
            raise ValueError("api_key is missing or contains control characters")
        if "confirm_upload" in options:
            raise ValueError("confirm_upload is only valid for an individual generation")
        self._api_key = cleaned_key
        self._submit_path = _validate_endpoint_path(submit_path, "submit_path")
        self._query_path = _validate_endpoint_path(query_path, "query_path")

        if (
            isinstance(poll_interval_s, bool)
            or not math.isfinite(poll_interval_s)
            or poll_interval_s <= 0.0
        ):
            raise ValueError("poll_interval_s must be finite and positive")
        if (
            isinstance(job_timeout_s, bool)
            or not math.isfinite(job_timeout_s)
            or job_timeout_s <= 0.0
        ):
            raise ValueError("job_timeout_s must be finite and positive")

        if transport is not None and not isinstance(transport, AsyncHttpTransport):
            raise TypeError("transport must satisfy AsyncHttpTransport")

        self._poll_interval_s = float(poll_interval_s)
        self._job_timeout_s = float(job_timeout_s)
        self._transport: AsyncHttpTransport = (
            transport if transport is not None else UrllibHttpTransport()
        )
        self.options: dict[str, object] = dict(options)

    def __repr__(self) -> str:
        return (
            f"Hunyuan3DClient(base_url={self._base_url!r}, "
            f"submit_path={self._submit_path!r}, query_path={self._query_path!r})"
        )

    async def generate(
        self,
        *,
        output_dir: Path,
        slug: str = "model",
        prompt: str | None = None,
        image_path: Path | None = None,
        views: Sequence[ViewImage] = (),
        enable_pbr: bool = True,
        confirm_upload: bool = False,
        **overrides: object,
    ) -> GeneratedMesh:
        """Set confirm_upload=True only after explicit consent for this prompt and these files."""
        if confirm_upload is not True:
            raise MeshGenerationError(
                "Explicit upload confirmation is required for each generation. No request was sent."
            )
        if not SLUG_PATTERN.fullmatch(slug):
            raise ValueError(f"Invalid slug {slug!r}; must match {SLUG_PATTERN.pattern}")
        if not str(output_dir).strip():
            raise ValueError("output_dir is required")

        payload = await self._build_submit_payload(
            prompt=prompt,
            image_path=image_path,
            views=views,
            enable_pbr=enable_pbr,
            overrides=overrides,
        )
        deadline = time.monotonic() + self._job_timeout_s
        job_id = await self._submit_with_backoff(payload=payload, deadline=deadline)
        return await self._poll_and_download(
            job_id=job_id,
            output_dir=Path(output_dir),
            slug=slug,
            deadline=deadline,
        )

    async def _build_submit_payload(
        self,
        *,
        prompt: str | None,
        image_path: Path | None,
        views: Sequence[ViewImage],
        enable_pbr: bool,
        overrides: Mapping[str, object],
    ) -> dict[str, object]:
        cleaned_prompt = prompt.strip() if prompt is not None else ""
        if prompt is not None and not cleaned_prompt:
            raise ValueError("prompt must not be empty when provided")

        primary_image = Path(image_path) if image_path is not None else None
        auxiliary_views: list[ViewImage] = []
        for view in views:
            if not isinstance(view, ViewImage):
                raise TypeError("views elements must be ViewImage instances")
            if view.view_type == "front" and primary_image is None:
                primary_image = view.image_path
            else:
                auxiliary_views.append(view)

        if primary_image is None and auxiliary_views:
            raise ValueError(
                "A front ViewImage or primary image_path is required when multi-view images are supplied"
            )
        if primary_image is None and not cleaned_prompt:
            raise ValueError("At least one of prompt, image_path, or views is required")

        payload: dict[str, object] = {
            **self.options,
            "EnablePBR": bool(enable_pbr),
        }
        if cleaned_prompt:
            payload["Prompt"] = cleaned_prompt
        if primary_image is not None:
            payload["ImageBase64"] = await self._encode_image_base64(primary_image)
        if auxiliary_views:
            encoded_views = await asyncio.gather(
                *(self._encode_view_entry(view) for view in auxiliary_views)
            )
            payload["MultiViewImages"] = list(encoded_views)

        payload.update(overrides)
        return payload

    async def _encode_view_entry(self, view: ViewImage) -> dict[str, str]:
        encoded = await self._encode_image_base64(view.image_path)
        return {
            "ViewType": view.view_type,
            "ViewImageBase64": encoded,
        }

    async def _encode_image_base64(self, path: Path) -> str:
        def _read_and_encode(target: Path) -> str:
            if not target.is_file():
                raise FileNotFoundError(f"Reference image does not exist: {target}")
            raw_bytes = target.read_bytes()
            if not raw_bytes:
                raise ValueError(f"Reference image is empty: {target}")
            return base64.b64encode(raw_bytes).decode("ascii")

        return await asyncio.to_thread(_read_and_encode, path)

    def _auth_headers(self) -> dict[str, str]:
        return {"Authorization": self._api_key}

    def _step_timeout(self, deadline: float) -> float:
        remaining = deadline - time.monotonic()
        if remaining <= 0.0:
            raise MeshGenerationError(
                f"Hunyuan3D job timed out after {self._job_timeout_s:.1f}s"
            )
        return min(_REQUEST_TIMEOUT_CAP_S, remaining)

    def _backoff_delay(self, attempt: int, deadline: float, last_code: str) -> float:
        remaining = deadline - time.monotonic()
        if remaining <= 0.0:
            raise MeshGenerationError(
                f"Hunyuan3D job timed out after {self._job_timeout_s:.1f}s while retrying {last_code}"
            )
        multiplier = min(2.0**attempt, _MAX_BACKOFF_MULTIPLIER)
        return min(self._poll_interval_s * multiplier, remaining)

    async def _post_sanitized(
        self,
        url: str,
        payload: Mapping[str, object],
        timeout_s: float,
    ) -> Mapping[str, object]:
        try:
            return await self._transport.post_json(
                url,
                payload,
                headers=self._auth_headers(),
                timeout_s=timeout_s,
            )
        except MeshGenerationError as exc:
            sanitized = _sanitize_detail(str(exc), self._api_key)
            if sanitized != str(exc):
                raise MeshGenerationError(sanitized) from None
            raise
        except Exception as exc:  # noqa: BLE001 - sanitize exceptions from caller-supplied transports.
            detail = _sanitize_detail(str(exc), self._api_key)
            raise MeshGenerationError(f"Transport post_json failed: {detail}") from None

    async def _download_sanitized(
        self,
        url: str,
        destination: Path,
        timeout_s: float,
        max_bytes: int = _MAX_GLB_DOWNLOAD_BYTES,
    ) -> Path:
        try:
            if isinstance(self._transport, UrllibHttpTransport):
                return await self._transport.download_file(
                    url,
                    destination,
                    timeout_s=timeout_s,
                    max_bytes=max_bytes,
                )
            return await self._transport.download_file(
                url,
                destination,
                timeout_s=timeout_s,
            )
        except MeshGenerationError as exc:
            sanitized = _sanitize_detail(str(exc), self._api_key)
            if sanitized != str(exc):
                raise MeshGenerationError(sanitized) from None
            raise
        except Exception as exc:  # noqa: BLE001 - sanitize exceptions from caller-supplied transports.
            detail = _sanitize_detail(str(exc), self._api_key)
            raise MeshGenerationError(
                f"Transport download_file failed for {destination.name}: {detail}"
            ) from None

    async def _submit_with_backoff(
        self,
        *,
        payload: Mapping[str, object],
        deadline: float,
    ) -> str:
        submit_url = f"{self._base_url}{self._submit_path}"
        contains_images = "ImageBase64" in payload or "MultiViewImages" in payload
        attempt = 0
        while True:
            timeout_s = self._step_timeout(deadline)
            envelope = await self._post_sanitized(submit_url, payload, timeout_s)
            body = _extract_response_body(envelope, "submit")
            error = _extract_error(body, self._api_key)
            if error is not None:
                code, message = error
                if not contains_images and _is_retryable_error_code(code):
                    delay = self._backoff_delay(attempt, deadline, code)
                    attempt += 1
                    await asyncio.sleep(delay)
                    continue
                raise MeshGenerationError(f"Hunyuan3D submit failed ({code}): {message}")

            job_id = str(body.get("JobId", "")).strip()
            if not job_id:
                raise MeshGenerationError("Hunyuan3D submit response missing Response.JobId")
            return job_id

    async def _poll_and_download(
        self,
        *,
        job_id: str,
        output_dir: Path,
        slug: str,
        deadline: float,
    ) -> GeneratedMesh:
        query_url = f"{self._base_url}{self._query_path}"
        backoff_attempt = 0
        while True:
            timeout_s = self._step_timeout(deadline)
            envelope = await self._post_sanitized(query_url, {"JobId": job_id}, timeout_s)
            body = _extract_response_body(envelope, "query")
            error = _extract_error(body, self._api_key)
            if error is not None:
                code, message = error
                if _is_retryable_error_code(code):
                    delay = self._backoff_delay(backoff_attempt, deadline, code)
                    backoff_attempt += 1
                    await asyncio.sleep(delay)
                    continue
                raise MeshGenerationError(
                    f"Hunyuan3D query failed for job {job_id} ({code}): {message}"
                )
            backoff_attempt = 0

            status = str(body.get("Status", "")).strip().upper()
            if status in {"WAIT", "RUN"}:
                remaining = deadline - time.monotonic()
                if remaining <= 0.0:
                    raise MeshGenerationError(
                        f"Hunyuan3D job {job_id} timed out after {self._job_timeout_s:.1f}s (last status: {status})"
                    )
                await asyncio.sleep(min(self._poll_interval_s, remaining))
                continue

            if status == "FAIL":
                err_code = _sanitize_detail(
                    str(body.get("ErrorCode", "FAIL")).strip() or "FAIL",
                    self._api_key,
                )
                err_msg = _sanitize_detail(
                    str(body.get("ErrorMessage", "Job failed on remote worker")).strip(),
                    self._api_key,
                )
                raise MeshGenerationError(
                    f"Hunyuan3D job {job_id} failed ({err_code}): {err_msg}"
                )

            if status != "DONE":
                raise MeshGenerationError(
                    f"Hunyuan3D job {job_id} returned unexpected status {status!r}"
                )

            glb_url, preview_url = self._select_glb_artifact(job_id, body)
            await asyncio.to_thread(output_dir.mkdir, parents=True, exist_ok=True)
            glb_dest = output_dir / f"{slug}.glb"
            dl_timeout = self._step_timeout(deadline)
            glb_path = await self._download_sanitized(glb_url, glb_dest, dl_timeout)

            preview_path: Path | None = None
            if preview_url:
                preview_dest = output_dir / f"{slug}_preview.png"
                preview_timeout = self._step_timeout(deadline)
                preview_path = await self._download_sanitized(
                    preview_url,
                    preview_dest,
                    preview_timeout,
                    max_bytes=_MAX_PREVIEW_DOWNLOAD_BYTES,
                )

            return GeneratedMesh(
                job_id=job_id,
                glb_path=glb_path,
                preview_path=preview_path,
                raw=envelope,
            )

    def _select_glb_artifact(
        self,
        job_id: str,
        body: Mapping[str, object],
    ) -> tuple[str, str]:
        files = body.get("ResultFile3Ds")
        if not isinstance(files, Sequence) or isinstance(files, (str, bytes)):
            raise MeshGenerationError(
                f"Hunyuan3D job {job_id} completed without ResultFile3Ds list"
            )
        fallback_preview = ""
        for entry in files:
            if not isinstance(entry, Mapping):
                continue
            entry_preview = str(entry.get("PreviewImageUrl", "")).strip()
            if entry_preview and not fallback_preview:
                fallback_preview = entry_preview
            file_type = str(entry.get("Type", "")).strip().upper()
            file_url = str(entry.get("Url", "")).strip()
            if file_type == "GLB" and file_url:
                preview_out = entry_preview or fallback_preview
                try:
                    _validate_http_url(file_url, "glb_url")
                    if preview_out:
                        _validate_http_url(preview_out, "preview_url")
                except ValueError as exc:
                    raise MeshGenerationError(f"Hunyuan3D job {job_id} returned invalid artifact URL: {exc}") from exc
                return file_url, preview_out

        raise MeshGenerationError(
            f"Hunyuan3D job {job_id} completed without a GLB entry in ResultFile3Ds"
        )
