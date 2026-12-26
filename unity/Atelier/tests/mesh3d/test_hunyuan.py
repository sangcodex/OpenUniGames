"""Unit, boundary, and fail-closed tests for mesh3d.base and mesh3d.hunyuan."""
from __future__ import annotations

import asyncio
import base64
import json
import struct
import threading
from collections.abc import Mapping
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path

import pytest
from mesh3d import (
    AsyncHttpTransport,
    GeneratedMesh,
    Hunyuan3DClient,
    MeshGenerationError,
    UrllibHttpTransport,
    ViewImage,
)


def _sample_glb_bytes() -> bytes:
    json_chunk = b'{"asset":{"version":"2.0"}} '
    total_len = 12 + 8 + len(json_chunk)
    return (
        struct.pack("<4sII", b"glTF", 2, total_len)
        + struct.pack("<I4s", len(json_chunk), b"JSON")
        + json_chunk
    )


class RecordingTransport:
    """In-memory AsyncHttpTransport recording every call for deterministic assertions."""

    def __init__(
        self,
        responses: list[Mapping[str, object] | Exception],
        downloads: dict[str, bytes | Exception] | None = None,
    ) -> None:
        self._responses = list(responses)
        self._downloads = dict(downloads or {})
        self.posts: list[tuple[str, dict[str, object], dict[str, str], float]] = []
        self.downloaded_urls: list[str] = []

    async def post_json(
        self,
        url: str,
        payload: Mapping[str, object],
        *,
        headers: Mapping[str, str],
        timeout_s: float,
    ) -> Mapping[str, object]:
        self.posts.append((url, dict(payload), dict(headers), timeout_s))
        if not self._responses:
            raise AssertionError(f"Unexpected post_json call to {url}")
        item = self._responses.pop(0)
        if isinstance(item, Exception):
            raise item
        return item

    async def download_file(
        self,
        url: str,
        destination: Path,
        *,
        timeout_s: float,
    ) -> Path:
        assert timeout_s > 0.0
        self.downloaded_urls.append(url)
        outcome = self._downloads.get(url, _sample_glb_bytes())
        if isinstance(outcome, Exception):
            raise outcome
        destination.parent.mkdir(parents=True, exist_ok=True)
        destination.write_bytes(outcome)
        return destination


# ---------------------------------------------------------------------------
# 1. Unit tests
# ---------------------------------------------------------------------------


def test_protocol_and_value_objects_normalize_cleanly(tmp_path: Path) -> None:
    assert isinstance(UrllibHttpTransport(), AsyncHttpTransport)
    assert isinstance(RecordingTransport([]), AsyncHttpTransport)

    view = ViewImage(view_type="  FRONT ", image_path=tmp_path / "front.png")
    assert view.view_type == "front"
    assert view.image_path.name == "front.png"

    mesh = GeneratedMesh(
        job_id="  job-42 ",
        glb_path=tmp_path / "naiwa.glb",
        preview_path=tmp_path / "preview.png",
        raw={"ok": True},
    )
    assert mesh.job_id == "job-42"
    assert mesh.preview_path == tmp_path / "preview.png"


def test_prompt_generation_polls_wait_run_done_and_downloads_artifacts(
    tmp_path: Path,
) -> None:
    async def _scenario() -> None:
        glb_url = "https://cdn.example.invalid/out/naiwa.glb"
        preview_url = "https://cdn.example.invalid/out/naiwa.png"
        transport = RecordingTransport(
            responses=[
                {"Response": {"JobId": "job-9001"}},
                {"Response": {"Status": "WAIT"}},
                {"Response": {"Status": "RUN"}},
                {
                    "Response": {
                        "Status": "DONE",
                        "ResultFile3Ds": [
                            {
                                "Type": "OBJ",
                                "Url": "https://cdn.example.invalid/out/naiwa.obj",
                            },
                            {
                                "Type": "glb",
                                "Url": glb_url,
                                "PreviewImageUrl": preview_url,
                            },
                        ],
                    }
                },
            ],
            downloads={
                glb_url: _sample_glb_bytes(),
                preview_url: b"\x89PNG\r\n\x1a\npreview",
            },
        )

        client = Hunyuan3DClient(
            base_url="https://ai3d.example.invalid/",
            api_key="sk-test-secret-credential-001",
            poll_interval_s=0.005,
            job_timeout_s=5.0,
            transport=transport,
            FaceCount=40_000,
        )
        assert "sk-test-secret-credential-001" not in repr(client)

        result = await client.generate(
            confirm_upload=True,
            output_dir=tmp_path / "generated",
            slug="naiwa_classic",
            prompt="  3D vinyl naiwa character  ",
            enable_pbr=True,
            GenerateType="Normal",
        )

        assert result.job_id == "job-9001"
        assert result.glb_path == tmp_path / "generated" / "naiwa_classic.glb"
        assert result.glb_path.read_bytes() == _sample_glb_bytes()
        assert result.preview_path == tmp_path / "generated" / "naiwa_classic_preview.png"
        assert result.preview_path.read_bytes().startswith(b"\x89PNG")

        submit_url, submit_payload, submit_headers, _ = transport.posts[0]
        assert submit_url == "https://ai3d.example.invalid/v1/ai3d/submit"
        assert submit_headers["Authorization"] == "sk-test-secret-credential-001"
        assert submit_payload == {
            "FaceCount": 40_000,
            "EnablePBR": True,
            "Prompt": "3D vinyl naiwa character",
            "GenerateType": "Normal",
        }
        query_url, query_payload, _, _ = transport.posts[1]
        assert query_url == "https://ai3d.example.invalid/v1/ai3d/query"
        assert query_payload == {"JobId": "job-9001"}

    asyncio.run(_scenario())


def test_multiview_payload_encodes_front_and_auxiliary_views(tmp_path: Path) -> None:
    async def _scenario() -> None:
        front_file = tmp_path / "front.png"
        left_file = tmp_path / "left.png"
        back_file = tmp_path / "back.png"
        front_file.write_bytes(b"front-bytes")
        left_file.write_bytes(b"left-bytes")
        back_file.write_bytes(b"back-bytes")

        transport = RecordingTransport(
            responses=[
                {"Response": {"JobId": "job-mv-1"}},
                {
                    "Response": {
                        "Status": "DONE",
                        "ResultFile3Ds": [
                            {"Type": "GLB", "Url": "https://cdn.example.invalid/mv.glb"}
                        ],
                    }
                },
            ]
        )
        client = Hunyuan3DClient(
            base_url="https://ai3d.example.invalid",
            api_key="sk-mv-secret",
            poll_interval_s=0.005,
            job_timeout_s=5.0,
            transport=transport,
        )

        result = await client.generate(
            confirm_upload=True,
            output_dir=tmp_path / "mv_out",
            slug="naiwa_views",
            views=[
                ViewImage(view_type="front", image_path=front_file),
                ViewImage(view_type="left", image_path=left_file),
                ViewImage(view_type="back", image_path=back_file),
            ],
            enable_pbr=False,
        )

        assert result.preview_path is None
        _, payload, _, _ = transport.posts[0]
        assert payload["EnablePBR"] is False
        assert payload["ImageBase64"] == base64.b64encode(b"front-bytes").decode("ascii")
        assert payload["MultiViewImages"] == [
            {
                "ViewType": "left",
                "ViewImageBase64": base64.b64encode(b"left-bytes").decode("ascii"),
            },
            {
                "ViewType": "back",
                "ViewImageBase64": base64.b64encode(b"back-bytes").decode("ascii"),
            },
        ]

    asyncio.run(_scenario())


def test_automatic_retry_backoff_on_limit_exceeded_and_job_num_exceed(
    tmp_path: Path,
) -> None:
    async def _scenario() -> None:
        transport = RecordingTransport(
            responses=[
                {
                    "Response": {
                        "Error": {
                            "Code": "RequestLimitExceeded.JobNumExceed",
                            "Message": "Concurrent job quota reached",
                        }
                    }
                },
                {
                    "Response": {
                        "Error": {
                            "Code": "LimitExceeded",
                            "Message": "Rate limit reached",
                        }
                    }
                },
                {"Response": {"JobId": "job-retry-ok"}},
                {
                    "Response": {
                        "Error": {
                            "Code": "RequestLimitExceeded",
                            "Message": "Query QPS throttled",
                        }
                    }
                },
                {
                    "Response": {
                        "Status": "DONE",
                        "ResultFile3Ds": [
                            {"Type": "GLB", "Url": "https://cdn.example.invalid/ok.glb"}
                        ],
                    }
                },
            ]
        )
        client = Hunyuan3DClient(
            base_url="https://ai3d.example.invalid",
            api_key="sk-backoff-secret",
            poll_interval_s=0.004,
            job_timeout_s=5.0,
            transport=transport,
        )

        result = await client.generate(
            confirm_upload=True,
            output_dir=tmp_path / "retry_out",
            slug="cat_orange",
            prompt="chubby orange cat",
        )
        assert result.job_id == "job-retry-ok"
        assert len(transport.posts) == 5

    asyncio.run(_scenario())


# ---------------------------------------------------------------------------
# 2. Boundary validation tests
# ---------------------------------------------------------------------------


@pytest.mark.parametrize(
    ("kwargs", "exc_type"),
    [
        ({"base_url": "", "api_key": "sk-ok"}, ValueError),
        ({"base_url": "ftp://bad.example.com", "api_key": "sk-ok"}, ValueError),
        ({"base_url": "not-a-url", "api_key": "sk-ok"}, ValueError),
        ({"base_url": "https://ok.example.com", "api_key": "   "}, ValueError),
        ({"base_url": "https://ok.example.com", "api_key": "sk-bad\nheader"}, ValueError),
        (
            {
                "base_url": "https://ok.example.com",
                "api_key": "sk-ok",
                "submit_path": "v1/no-leading-slash",
            },
            ValueError,
        ),
        (
            {
                "base_url": "https://ok.example.com",
                "api_key": "sk-ok",
                "query_path": "/v1/bad space",
            },
            ValueError,
        ),
        (
            {
                "base_url": "https://ok.example.com",
                "api_key": "sk-ok",
                "poll_interval_s": 0.0,
            },
            ValueError,
        ),
        (
            {
                "base_url": "https://ok.example.com",
                "api_key": "sk-ok",
                "poll_interval_s": True,
            },
            ValueError,
        ),
        (
            {
                "base_url": "https://ok.example.com",
                "api_key": "sk-ok",
                "job_timeout_s": -5.0,
            },
            ValueError,
        ),
        (
            {
                "base_url": "https://ok.example.com",
                "api_key": "sk-ok",
                "transport": object(),
            },
            TypeError,
        ),
    ],
)
def test_client_constructor_boundary_validation(
    kwargs: dict[str, object],
    exc_type: type[Exception],
) -> None:
    with pytest.raises(exc_type):
        Hunyuan3DClient(**kwargs)  # type: ignore[arg-type]


def test_generate_input_boundary_validation(tmp_path: Path) -> None:
    async def _scenario() -> None:
        client = Hunyuan3DClient(
            base_url="https://ai3d.example.invalid",
            api_key="sk-boundary",
            transport=RecordingTransport([]),
        )

        with pytest.raises(ValueError, match="Invalid slug"):
            await client.generate(confirm_upload=True, output_dir=tmp_path, slug="../bad", prompt="cat")

        with pytest.raises(ValueError, match="At least one"):
            await client.generate(confirm_upload=True, output_dir=tmp_path, slug="valid_slug")

        with pytest.raises(ValueError, match="prompt must not be empty"):
            await client.generate(confirm_upload=True, output_dir=tmp_path, slug="valid_slug", prompt="   ")

        side_img = tmp_path / "left.png"
        side_img.write_bytes(b"img")
        with pytest.raises(ValueError, match="front ViewImage"):
            await client.generate(
                confirm_upload=True,
                output_dir=tmp_path,
                slug="valid_slug",
                views=[ViewImage(view_type="left", image_path=side_img)],
            )

        empty_img = tmp_path / "empty.png"
        empty_img.write_bytes(b"")
        with pytest.raises(ValueError, match="empty"):
            await client.generate(
                confirm_upload=True,
                output_dir=tmp_path,
                slug="valid_slug",
                image_path=empty_img,
            )

        with pytest.raises(FileNotFoundError):
            await client.generate(
                confirm_upload=True,
                output_dir=tmp_path,
                slug="valid_slug",
                image_path=tmp_path / "missing.png",
            )

        with pytest.raises(ValueError, match="Unsupported view_type"):
            ViewImage(view_type="diagonal_back", image_path=side_img)

    asyncio.run(_scenario())


# ---------------------------------------------------------------------------
# 3. Integration & Fail-closed tests (including credential leak prevention)
# ---------------------------------------------------------------------------


def test_fail_closed_sanitizes_api_key_on_remote_errors(tmp_path: Path) -> None:
    async def _scenario() -> None:
        secret = "Bearer sk-ultra-sensitive-token-998877"
        raw_token = "sk-ultra-sensitive-token-998877"

        transport = RecordingTransport(
            responses=[
                {
                    "Response": {
                        "Error": {
                            "Code": "AuthFailure.InvalidAuthorization",
                            "Message": f"Rejected key {raw_token} (header {secret})",
                        }
                    }
                }
            ]
        )
        client = Hunyuan3DClient(
            base_url="https://ai3d.example.invalid",
            api_key=secret,
            poll_interval_s=0.005,
            job_timeout_s=2.0,
            transport=transport,
        )

        with pytest.raises(MeshGenerationError) as exc_info:
            await client.generate(confirm_upload=True, output_dir=tmp_path, slug="cat_teal", prompt="jade cat")

        message = str(exc_info.value)
        assert raw_token not in message
        assert secret not in message
        assert "[REDACTED]" in message

    asyncio.run(_scenario())


def test_fail_closed_on_job_fail_missing_glb_and_timeout(tmp_path: Path) -> None:
    async def _scenario() -> None:
        fail_transport = RecordingTransport(
            responses=[
                {"Response": {"JobId": "job-fail-1"}},
                {
                    "Response": {
                        "Status": "FAIL",
                        "ErrorCode": "FailedOperation.GenerateFailed",
                        "ErrorMessage": "Mesh reconstruction diverged",
                    }
                },
            ]
        )
        fail_client = Hunyuan3DClient(
            base_url="https://ai3d.example.invalid",
            api_key="sk-fail-test",
            poll_interval_s=0.005,
            job_timeout_s=2.0,
            transport=fail_transport,
        )
        with pytest.raises(MeshGenerationError, match="FailedOperation.GenerateFailed"):
            await fail_client.generate(confirm_upload=True, output_dir=tmp_path, slug="bad_job", prompt="cat")

        no_glb_transport = RecordingTransport(
            responses=[
                {"Response": {"JobId": "job-noglb-1"}},
                {
                    "Response": {
                        "Status": "DONE",
                        "ResultFile3Ds": [
                            {
                                "Type": "OBJ",
                                "Url": "https://cdn.example.invalid/only.obj",
                            }
                        ],
                    }
                },
            ]
        )
        no_glb_client = Hunyuan3DClient(
            base_url="https://ai3d.example.invalid",
            api_key="sk-noglb-test",
            poll_interval_s=0.005,
            job_timeout_s=2.0,
            transport=no_glb_transport,
        )
        with pytest.raises(MeshGenerationError, match="without a GLB"):
            await no_glb_client.generate(confirm_upload=True, output_dir=tmp_path, slug="no_glb", prompt="cat")

        endless_responses: list[Mapping[str, object] | Exception] = [
            {"Response": {"JobId": "job-timeout-1"}},
            *([{"Response": {"Status": "RUN"}}] * 30),
        ]
        timeout_client = Hunyuan3DClient(
            base_url="https://ai3d.example.invalid",
            api_key="sk-timeout-test",
            poll_interval_s=0.015,
            job_timeout_s=0.04,
            transport=RecordingTransport(endless_responses),
        )
        with pytest.raises(MeshGenerationError, match="timed out"):
            await timeout_client.generate(
                confirm_upload=True,
                output_dir=tmp_path,
                slug="slow_job",
                prompt="cat",
            )

    asyncio.run(_scenario())


def test_urllib_transport_end_to_end_over_local_http_server(
    tmp_path: Path,
    monkeypatch: pytest.MonkeyPatch,
) -> None:
    monkeypatch.setenv("NO_PROXY", "127.0.0.1,localhost")
    monkeypatch.setenv("no_proxy", "127.0.0.1,localhost")

    secret_key = "sk-live-local-http-secret-5544"
    glb_payload = _sample_glb_bytes()

    class LocalAi3dHandler(BaseHTTPRequestHandler):
        def do_POST(self) -> None:
            length = int(self.headers.get("Content-Length", "0"))
            body = json.loads(self.rfile.read(length).decode("utf-8"))
            auth = self.headers.get("Authorization", "")
            if self.path == "/v1/ai3d/submit":
                if body.get("Prompt") == "trigger-500":
                    err_bytes = f"upstream rejected {auth}".encode()
                    self.send_response(500)
                    self.send_header("Content-Type", "text/plain")
                    self.send_header("Content-Length", str(len(err_bytes)))
                    self.end_headers()
                    self.wfile.write(err_bytes)
                    return
                resp = {"Response": {"JobId": "local-job-7"}}
            else:
                host, port = self.server.server_address[:2]
                resp = {
                    "Response": {
                        "Status": "DONE",
                        "ResultFile3Ds": [
                            {
                                "Type": "GLB",
                                "Url": f"http://{host}:{port}/artifact.glb",
                            }
                        ],
                    }
                }
            encoded = json.dumps(resp).encode("utf-8")
            self.send_response(200)
            self.send_header("Content-Type", "application/json")
            self.send_header("Content-Length", str(len(encoded)))
            self.end_headers()
            self.wfile.write(encoded)

        def do_GET(self) -> None:
            self.send_response(200)
            self.send_header("Content-Type", "model/gltf-binary")
            self.send_header("Content-Length", str(len(glb_payload)))
            self.end_headers()
            self.wfile.write(glb_payload)

        def log_message(self, format: str, *args: object) -> None:
            return

    async def _scenario() -> None:
        server = ThreadingHTTPServer(("127.0.0.1", 0), LocalAi3dHandler)
        thread = threading.Thread(target=server.serve_forever, daemon=True)
        thread.start()
        host, port = server.server_address[:2]
        try:
            client = Hunyuan3DClient(
                base_url=f"http://{host}:{port}",
                api_key=secret_key,
                poll_interval_s=0.01,
                job_timeout_s=5.0,
            )
            mesh = await client.generate(
                confirm_upload=True,
                output_dir=tmp_path / "http_ok",
                slug="prop_mortarboard",
                prompt="matte black mortarboard cap",
            )
            assert mesh.glb_path.read_bytes() == glb_payload

            with pytest.raises(MeshGenerationError) as exc_info:
                await client.generate(
                    confirm_upload=True,
                    output_dir=tmp_path / "http_err",
                    slug="prop_err",
                    prompt="trigger-500",
                )
            assert secret_key not in str(exc_info.value)
            assert "[REDACTED]" in str(exc_info.value)
        finally:
            server.shutdown()
            server.server_close()
            thread.join(timeout=2.0)

    asyncio.run(_scenario())


def test_generate_requires_fresh_explicit_consent(tmp_path: Path) -> None:
    transport = RecordingTransport([{"Response": {"Error": {"Code": "LimitExceeded"}}}])
    kwargs = {"base_url": "https://gateway.invalid", "api_key": "test", "transport": transport}
    with pytest.raises(ValueError, match="individual generation"):
        Hunyuan3DClient(confirm_upload=True, **kwargs)
    client = Hunyuan3DClient(**kwargs)
    for value in (False, None, "true", 1):
        with pytest.raises(MeshGenerationError, match="confirmation"):
            asyncio.run(client.generate(
                output_dir=tmp_path,
                image_path=tmp_path / "never-read.png",
                confirm_upload=value,
            ))
    assert not transport.posts
    assert not transport.downloaded_urls
    image = tmp_path / "test.png"
    image.write_bytes(b"synthetic")
    with pytest.raises(MeshGenerationError, match="LimitExceeded"):
        asyncio.run(client.generate(output_dir=tmp_path, image_path=image, confirm_upload=True))
    with pytest.raises(MeshGenerationError, match="confirmation"):
        asyncio.run(client.generate(output_dir=tmp_path, prompt="second"))
    assert len(transport.posts) == 1
    assert "confirm_upload" not in transport.posts[0][1]


@pytest.mark.parametrize("option", ["--image", "--view", "--prompt"])
def test_cli_declines_online_generation_by_default(
    option: str, tmp_path: Path, monkeypatch: pytest.MonkeyPatch, capsys: pytest.CaptureFixture[str],
) -> None:
    from mesh3d.diy_pack import _run_cli

    monkeypatch.setenv("HUNYUAN_3D_BASE_URL", "https://gateway.invalid")
    monkeypatch.setenv("HUNYUAN_3D_API_KEY", "sentinel-do-not-print")
    monkeypatch.setattr(Hunyuan3DClient, "generate", lambda *a, **kw: pytest.fail("unexpected call"))
    with pytest.raises(SystemExit) as error:
        asyncio.run(_run_cli(["--slug", "photo", "--output-dir", str(tmp_path), option, "private"]))
    message = capsys.readouterr().err
    assert error.value.code == 2 and "--confirm-upload" in message
    assert "sentinel-do-not-print" not in message and "private" not in message
    assert not list(tmp_path.iterdir())


@pytest.mark.parametrize("bad", [
    "http://remote.invalid", "https://name:token@example.invalid",
    "https://example.invalid?secret=1", "https://example.invalid#private",
])
def test_unreviewable_origins_rejected(bad: str) -> None:
    with pytest.raises(ValueError):
        Hunyuan3DClient(base_url=bad, api_key="test")
