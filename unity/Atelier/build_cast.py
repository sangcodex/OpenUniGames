"""Build editable masters and portable GLBs outside Unity's Assets folder."""
from __future__ import annotations

import argparse
import json
import struct
import subprocess
from pathlib import Path

from cast_profiles import CAST

ATELIER = Path(__file__).resolve().parent


def scene_roots(payload: bytes) -> bytes:
    """Lift the skinned mesh out of the identity armature node in our static GLB.

    glTF ignores inherited transforms on a skinned mesh. Keep the armature
    hierarchy intact for the mapper. Preserve the BIN chunk, node IDs and
    inverse bind matrices byte for byte. Reject any unexpected rig layout.
    """
    if len(payload) < 28 or payload[:12] != struct.pack("<4sII", b"glTF", 2, len(payload)):
        raise ValueError("Expected a GLB 2.0 file")
    size, tag = struct.unpack_from("<I4s", payload, 12)
    if tag != b"JSON" or 28+size > len(payload) or size % 4:
        raise ValueError("Invalid GLB JSON")
    doc = json.loads(payload[20:20+size])
    if doc.get("animations") or len(doc["scenes"]) != 1:
        raise ValueError("Expected a single rest-pose scene")
    nodes = doc["nodes"]
    roots = doc["scenes"][0]["nodes"]
    meshes = [i for i, node in enumerate(nodes) if "skin" in node]
    if len(meshes) != 1:
        raise ValueError("Expected one skinned cast mesh")
    mesh = meshes[0]
    if mesh in roots:
        return payload
    parents = [i for i, node in enumerate(nodes) if mesh in node.get("children", [])]
    if len(parents) != 1 or parents != roots:
        raise ValueError("Unexpected armature hierarchy")
    rig = nodes[parents[0]]
    if set(rig) - {"name", "children"} or set(nodes[mesh]) - {"name", "mesh", "skin"}:
        raise ValueError("Apply transforms on the mesh and armature before export")
    rig["children"].remove(mesh)
    roots.append(mesh)
    meta = json.dumps(doc, separators=(",", ":"), ensure_ascii=False).encode()
    meta += b" " * (-len(meta) % 4)
    binary = payload[20+size:]
    return (struct.pack("<4sIII4s", b"glTF", 2, 20 + len(meta) + len(binary), len(meta), b"JSON")
            + meta + binary)


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--blender", default="blender", help="Path to Blender 5.3")
    parser.add_argument("--out", type=Path, required=True, help="New output folder")
    parser.add_argument("--production", action="store_true", help="Include articulated rig, faces and bakes")
    parser.add_argument("actors", nargs="*", help="Defaults to all twelve profiles")
    args = parser.parse_args(argv)
    names = args.actors or list(CAST)
    if len(set(names)) != len(names) or set(names) - CAST.keys():
        parser.error(f"Choose distinct actor names from {', '.join(CAST)}")
    if args.production:
        for script in ("actor_rig.py", "blender_cast_faces.py", "blender_bake_actor.py"):
            if not (ATELIER / script).is_file():
                parser.error(f"Missing production tool {script}. See CastTopology.md")
    out = args.out.resolve()
    if out.exists():
        parser.error("Use a new directory to protect earlier masters")
    out.mkdir(parents=True)
    masters = out / "Masters"

    def blender(script, *params):
        subprocess.run([args.blender, "-b", "-t", "4", "--factory-startup", "--disable-autoexec",
                        "--python-exit-code", "1", "-P", ATELIER / script, "--", *params], check=True)

    if args.production:
        blender("blender_cast_faces.py", "--out", masters, "--articulated", *names)
    else:
        blender("blender_cast.py", "--out", masters, *names)
    for name in names:
        if args.production:
            blender("blender_bake_actor.py", "--input", masters / f"{name}.blend",
                    "--low-object", f"{name}.LOD0", "--high-object", f"{name}.High",
                    "--output", out / "Bakes", "--uv", "keep", "--keep-color",
                    "--size", "1024", "--mask-size", "256", "--samples", "32", "--cage", ".003",
                    "--regions", masters / f"{name}.regions.json", "--embed-mask", "--strict")
        for lod in range(3):
            folder = f"LOD{lod}"
            source = out / "Bakes" if args.production and lod == 0 else masters / folder
            target = out / folder / f"{name}.glb"
            target.parent.mkdir(exist_ok=True)
            target.write_bytes(scene_roots((source / target.name).read_bytes()))


if __name__ == "__main__":
    main()
