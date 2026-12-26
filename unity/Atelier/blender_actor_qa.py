"""Check GLB characters and render PR proofs. See ActorQA.md for scope and budgets.

    blender -b --factory-startup --python-exit-code 1 -P Atelier/blender_actor_qa.py -- \
        --out Build/ActorQA --report-only
"""
from __future__ import annotations

import argparse
import json
import sys
import traceback
from pathlib import Path

import bpy

ATELIER = Path(__file__).resolve().parent
sys.path.insert(0, str(ATELIER))
from mesh3d.actor_bench import benchmark, load_actor, table
from mesh3d.actor_checks import BUDGETS, check_payload, check_scene
from mesh3d.actor_sheet import render_sheet


def _actors():
    resources = ATELIER.parent / "Assets/Embodiment/Resources"
    catalog = json.loads((resources / "BuiltinActorsZh.json").read_text(encoding="utf-8"))
    return [(resources / actor["resourceGlbPath"]).with_suffix(".bytes")
            for actor in catalog["actors"] if actor["resourceGlbPath"]]


def _sheet_stats(metrics):
    return {
        "Triangles": f"{metrics['triangles']:,}",
        "Draws per pass (est.)": str(metrics["draws"]),
        "File size": f"{metrics['bytes']:,} bytes",
        "Largest texture side": f"{metrics['texture_px']:,} px",
        "Min Y": f"{metrics['min_y_m'] * 1000:.3f} mm",
        "Joints": str(metrics["joints"]),
    }


def main(argv):
    parser = argparse.ArgumentParser(description="Inspect characters without editing the source assets.")
    parser.add_argument("files", nargs="*", type=Path, help="GLB or .bytes, defaults to all catalog characters")
    parser.add_argument("--out", type=Path, required=True, help="Output folder for report.json and PNGs")
    parser.add_argument("--lod", type=int, choices=range(3), default=0)
    parser.add_argument("--platform", choices=BUDGETS, default="desktop")
    parser.add_argument("--samples", type=int, default=8, help="Cycles samples per pixel")
    parser.add_argument("--check-only", action="store_true", help="Skip rendering")
    parser.add_argument("--report-only", action="store_true", help="Record quality issues without failing the build")
    parser.add_argument("--benchmark", action="store_true", help="Measure CPU import and pose times")
    parser.add_argument("--codecs", action="store_true", help="Also benchmark temporary Draco and Meshopt exports")
    parser.add_argument("--before", type=Path, help="Prior benchmark report.json for a before/after table")
    args = parser.parse_args(argv)
    if not bpy.app.background:
        parser.error("Use a fresh Blender background process. Each import resets the current scene.")
    files = args.files or _actors()
    if any(path.suffix.lower() not in {".glb", ".bytes"} for path in files):
        parser.error("Only .glb and .bytes characters are supported")
    if not files or len({p.stem.casefold() for p in files}) != len(files):
        parser.error("Supply one or more actors with distinct file stems")
    if args.samples <= 0:
        parser.error("--samples must be positive")
    previous = {}
    if args.before:
        try:
            prior = json.loads(args.before.read_text(encoding="utf-8"))
            for row in prior["assets"]:
                source = row.get("benchmark", {}).get("source", {})
                if {"bytes", "triangles", "import_ms", "pose_ms"} <= source.keys():
                    previous[Path(row["file"]).stem] = source
        except (OSError, ValueError, KeyError, AttributeError, TypeError) as exc:
            parser.error(f"Cannot read --before report {args.before}: {exc}")
        missing = [path.stem for path in files if path.stem not in previous]
        if missing:
            parser.error(f"Re-run the old inputs with --benchmark. Missing timings for {', '.join(missing)}")
    args.out.mkdir(parents=True, exist_ok=True)
    report = {"blender": bpy.app.version_string, "lod": args.lod, "platform": args.platform, "assets": []}
    failed = False
    for path in files:
        row = {"file": path.name}
        report["assets"].append(row)
        try:
            metrics, defects = check_payload(path)
            row.update(metrics=metrics, defects=defects)
            load_actor(path)
            issues = check_scene(metrics, args.platform, args.lod)
            row["issues"] = issues
            if not args.check_only:
                sheet = args.out / (path.stem + ".png")
                render_sheet(sheet, _sheet_stats(metrics), args.samples)
                row["sheet"] = sheet.name
            if args.benchmark or args.codecs or args.before:
                row["benchmark"] = benchmark(path, args.codecs)
            if (issues or defects) and not args.report_only:
                failed = True
        except Exception as exc:  # noqa: BLE001
            # Keep the rest of a batch inspectable, but never downgrade an
            # import, render or benchmark error to a pass in --report-only.
            traceback.print_exc()
            row["error"] = f"{type(exc).__name__}: {exc}"
            failed = True
        print("[ACTOR_QA]", json.dumps(row, ensure_ascii=False))
    (args.out / "report.json").write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
    if args.benchmark or args.codecs or args.before:
        (args.out / "benchmark.md").write_text(table(report["assets"], previous), encoding="utf-8")
    if failed:
        raise RuntimeError("Character QA failed. See report.json in the output folder.")


if __name__ == "__main__":
    main(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
