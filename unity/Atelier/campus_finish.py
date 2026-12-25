"""Trim coplanar inlays on the visiting paper campuses.

Run from the Unity project after making the paper parts in Blender.
    blender -b --factory-startup --python-exit-code 1 -P Atelier/campus_finish.py -- JiaogongHalls TongluHalls
Use the existing FOLDBOOK_DIECUT path for Shapely. The Xiasha masters are
outside this operation. Re-run the generators to obtain the untrimmed cuts.
"""
from __future__ import annotations

from pathlib import Path
import sys

import bpy
import numpy as np

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
from trimming import export, laminated, process


def fixed_parts() -> tuple[int, float]:
    """Fit an upper storey or insert in its own building without welding parts."""
    changes, area = 0, 0.
    for obj in list(bpy.context.scene.objects):
        if obj.parent or obj.type != "MESH" or obj.data.users != 1:
            continue
        leaves = [leaf for leaf in obj.children if leaf.type == "MESH" and
                  leaf.data.users == 1 and not leaf.modifiers and not leaf.animation_data]
        if not leaves:
            continue
        group = [obj.data] + [leaf.data for leaf in leaves]
        frames = {leaf.data.name: np.asarray(leaf.matrix_local, "f8") for leaf in leaves}
        frames[obj.data.name] = np.eye(4)
        edits, removed = laminated(group, frames)
        area += removed
        for mesh in group:
            changes += process(mesh, edits)[0]
    return changes, area


def finish(name: str) -> None:
    if name not in {"JiaogongHalls", "TongluHalls", "JiaogongGardens", "TongluGardens",
                    "GdutDxcHalls", "GdutDxcGardens", "YnuChenggongHalls", "YnuChenggongGardens",
                    "ScutDxcHalls", "ScutDxcGardens",
                    "ScutGzicHalls", "ScutGzicGardens", "GdutLongdongHalls", "GdutLongdongGardens",
                    "GdutJieyangHalls", "GdutJieyangGardens", "GdutDongfengHalls", "GdutDongfengGardens",
                    "YnuDongluHalls", "YnuDongluGardens",
                    "GdufeGzHalls", "GdufeGzGardens",
                    "GdufeFsHalls", "GdufeFsGardens",
                    "XisuChanganHalls", "XisuChanganGardens",
                    "XisuYantaHalls", "XisuYantaGardens"}:
        raise ValueError(name)
    model = HERE / "Models" / (name + ".blend")
    bpy.ops.wm.open_mainfile(filepath=str(model), load_ui=False)
    bpy.context.view_layer.update()
    count, area = 0, 0.
    # Bevel cuts can leave tiny coplanar triangles on the opposite rim.
    # Reseat these once after cutting the slopes.
    for sloping in (False, True, False):
        for mesh in list(bpy.data.meshes):
            if not mesh.users or not mesh.polygons:
                continue
            changed, removed = process(mesh, {}, glazing=True, bevels=sloping, lettering=mesh.name == "WestGate")
            count += changed
            area += removed
    if name.endswith("Halls"):
        changed, removed = fixed_parts()
        count += changed
        area += removed
    if count:
        bpy.context.preferences.filepaths.save_version = 0
        bpy.ops.wm.save_as_mainfile(filepath=str(model), compress=True)
        export(HERE / "Exports" / (name + ".folio"))
    print("FITTED", name, count, round(area, 6), flush=True)


if __name__ == "__main__":
    for master in sys.argv[sys.argv.index("--") + 1:]:
        finish(master)
