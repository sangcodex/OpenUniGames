"""Cut, ink and rig the optional 3D Ajian. The Student paper master stays independent."""

import argparse
import sys
from math import cos, radians, sin
from pathlib import Path

import bpy
import numpy as np
from mathutils import Matrix, Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))
from craft import Book
from reader_stock import (
    PAPER,
    SIDES,
    barrel,
    boot,
    cut,
    dot,
    fold,
    frame,
    light,
    rings,
    shell,
    sleeve,
)

INK = "202941"
JADE = "189f91"
DARK = "146776"
GOLD = "ffcc63"
OCHRE = "e79233"
CREAM = "fff4cf"
RED = "ed5031"
HAIR = "48313a"
COPPER = "7d4941"
NAVY = "233c5d"
BLUE = "386787"
SKIN = "ffd4a5"


def portrait(p):
    frame(p, (0, 719, 16))
    shell(p, [(-94, 242, 185, 13), (-27, 258, 203, 16),
              (108, 236, 184, 15), (188, 179, 150, 16), (223, 98, 94, 21), (236, 43, 48, 14)],
          [HAIR, "583644", HAIR, "39293b", HAIR], n=18, flute=.07)
    shell(p, [(-192, 180, 145, -19), (-162, 209, 173, -12),
              (-102, 226, 188, 0), (24, 211, 169, 7)],
          [SKIN, "f6bb95", "d98d6b"], n=18, flute=.02)
    for s in SIDES:
        shell(p, [(-112, 28, 37, -49, 226*s), (-92, 47, 54, -46, 226*s),
                  (-49, 46, 55, -46, 226*s), (-18, 25, 34, -44, 226*s)],
              [SKIN, SKIN, "d98d6b"], n=12)
        dot(p, 235*s, -51, -116, 16, "ec9176", h=25, d=12)
        fold(p, [(152*s, 98, -196), (180*s, 87, -190), (218*s, 71, -138),
                 (221*s, 7, -142), (197*s, -56, -157), (171*s, 13, -197)],
             (191*s, 29, -201), HAIR, COPPER, 25)
        dot(p, 129*s, -68, -197, 31, "f38d79", h=15, d=10)
        dot(p, 80*s, -4, -201, 24, INK, h=35, d=16, n=16)
        dot(p, 80*s-6, 8, -205, 8, PAPER, h=10, d=6)
        dot(p, 80*s+7, -19, -204, 4, "95c9d1", d=5, n=8)
        cut(p, [(50, 44), (72, 55), (99, 55), (111, 46), (86, 45), (57, 38)],
            -198, 11, HAIR, s=s)
    cut(p, [(-34, -84), (-8, -93), (7, -94), (31, -82), (34, -89),
            (12, -104), (-11, -104), (-35, -92)], -199, 13, "953f44")
    for i, x in enumerate(range(-135, 136, 54)):
        height = 101-.08*x
        fold(p, [(x-37, height, -192), (x+40, height, -194), (x-18, height-39+i%3*5, -207)],
             (x-3, height-14, -216), HAIR, COPPER if i%2 else "603847", 20)

    # The crown leans to one side. Its peak has a central band between two bevels.
    frame(p, (0, 855, 12), (0, 0, -5))
    barrel(p, [(-47, 246, 197), (-28, 266, 212), (3, 265, 216), (18, 270, 219),
               (47, 289, 229, -8, 6), (100, 260, 203, -20, 18),
               (144, 129, 108, -47, 18), (152, 73, 72, -50, 18)],
           [NAVY, NAVY, GOLD, "284b70", BLUE, "417998", BLUE], n=16, flute=.09)
    visor = [(-225, -99), (-188, -190), (-133, -256), (-65, -287),
             (0, -294), (65, -287), (133, -256), (188, -190), (225, -99)]
    rings(p, [[(x*k, y, (z+98)*k-98) for x, z in visor]
              for y, k in [(-54, .95), (-48, 1), (-38, 1.01), (-30, 1), (-23, .94)]],
          [NAVY, BLUE, NAVY, "315f88"])
    shell(p, [(-250, 36, 36, 43), (-244, 43, 43, 43), (-205, 43, 43, 43)],
          [GOLD, OCHRE], n=10)
    cut(p, [(0, 67), (17, 45), (0, 20), (-17, 45)], -254, 9, CREAM)
    frame(p, (0, 855, 12), (0, 180, 5))
    cut(p, [(-82, -11), (-74, 17), (72, 17), (81, -11), (59, -22), (-59, -22)],
        -221, 29, NAVY)
    dot(p, 0, -1, -229, 21, GOLD, d=14, n=8)
    frame(p, (149, 911, -134))
    p.rod((0, 0, 0), (17, 100, -11), 11, COPPER, top=7)
    fold(p, [(10, 72, -8), (-104, 80, -6), (-144, 164, -24), (-21, 137, -63)],
         (-28, 108, -53), GOLD, OCHRE, 16, bevel=5)
    fold(p, [(11, 73, -10), (53, 170, -67), (173, 189, -18), (132, 93, -1)],
         (68, 119, -55), CREAM, GOLD, 16, bevel=5)


def coat(p):
    frame(p, (0, 374, 0))
    barrel(p, [(-179, 174, 136), (-161, 201, 165), (-136, 204, 168),
               (-40, 181, 144), (57, 148, 130), (108, 138, 110), (149, 90, 75)],
           [INK, GOLD, DARK, JADE, JADE, DARK], n=14, flute=.07)
    barrel(p, [(86, 129, 111), (97, 157, 130), (107, 162, 135), (118, 159, 132),
               (135, 100, 93), (192, 76, 68)], [DARK, RED, GOLD, RED, SKIN], n=14)
    for s in SIDES:
        fold(p, [(4*s, 77, -128), (99*s, 103, -91), (128*s, 55, -81), (58*s, 13, -124)],
             (71*s, 63, -144), CREAM, GOLD, 15)
    dot(p, 0, 60, -145, 34, OCHRE, d=38, n=10)
    dot(p, 0, 60, -150, 26, GOLD, d=10, n=10)
    dot(p, 0, 60, -154, 14, RED, d=8, n=8)
    for i in range(6):
        angle = 30 + i*60
        frame(p, (161*sin(radians(angle)), 392, 135*cos(radians(angle))), (0, angle, 0))
        # Local +Z faces outwards from the centre of the coat.
        fold(p, [(-70, 0, 0), (71, 0, 0), (116, -160, 57),
                 (0, -208, 86), (-115, -160, 57)], (0, -117, 77),
             "32b5a4" if i%2 else "26858b", JADE, 14)
        fold(p, [(0, -17, 22), (96, -153, 78), (0, -194, 102)],
             (24, -140, 98), "87d4b1", JADE, 8)
        p.rod((-95, -153, 78), (0, -190, 103), 6, GOLD, n=6)
    frame(p, (0, 374, 0))
    p.rod((-36, -118, -173), (14, 38, -134), 7, GOLD)
    for y in (17, -28, -73):
        dot(p, 6+y*.33, y, -162+y*.2, 11, OCHRE, d=43, n=8)


def patterns():
    book = Book("Ajian")
    portrait(book.part("Head"))
    coat(book.part("Coat"))
    for s, side in [(1, "Left"), (-1, "Right")]:
        cloth = book.part(side + "Sleeve")
        frame(cloth, (140*s, 433, 0))
        sleeve(cloth, (108*s, -129, -62), JADE, DARK, GOLD)
        palm = book.part(side + "Hand")
        frame(palm, (273*s, 259, -86))
        shell(palm, [(-51, 33, 31, -5), (-29, 55, 51, 0), (24, 56, 53, 1), (49, 29, 31, 2)],
              [CREAM, CREAM, "e5bc7a"], n=10)
        dot(palm, -34*s, 9, -53, 24, light(CREAM), h=25, d=40, n=10)
        shin = book.part(side + "Shin")
        frame(shin, (92*s, 60, 0))
        barrel(shin, [(0, 46, 43), (68, 50, 47), (92, 53, 51), (122, 54, 53), (213, 63, 59)],
               [CREAM, GOLD, CREAM, "f1e3be"], n=10)
        shoe = book.part(side + "Foot")
        frame(shoe, (92*s, 0, 0))
        boot(shoe, NAVY, RED)
    return book.parts


def ink(mesh, colors):
    # The runtime samples BaseColorTexture, not Card's per-corner Pigment attribute.
    # One palette page gives all the folded faces the same subtle paper grain.
    palette = {rgb: i for i, rgb in enumerate(dict.fromkeys(colors))}
    if len(palette) > 256:
        raise ValueError("Ajian palette exceeds 16 x 16 cells")
    swatches = np.ones((256, 4), dtype=np.float32)
    swatches[:len(palette)] = np.asarray(list(palette), dtype=np.float32) / 255
    pixels = swatches.reshape(16, 16, 4).repeat(16, axis=0).repeat(16, axis=1)
    pixels[:, :, :3] *= np.random.default_rng(28).uniform(.96, 1.04, (256, 256, 1))
    page = bpy.data.images.new("Card", width=256, height=256, alpha=False)
    page.pixels.foreach_set(pixels.clip(0, 1).ravel())
    page.pack()
    uv = mesh.uv_layers.new(name="Grain")
    for poly, color in zip(mesh.polygons, colors, strict=True):
        cell = palette[color]
        axes = np.argsort(np.abs(poly.normal))[:2]
        points = np.array([mesh.vertices[i].co for i in poly.vertices])[:, axes]
        coords = .5 + (points-points.mean(0)) * (.46 / np.ptp(points, axis=0).max())
        for loop, point in zip(poly.loop_indices, coords, strict=True):
            uv.data[loop].uv = (point + (cell % 16, cell // 16)) / 16
    paper = bpy.data.materials.new("Printed card")
    tree = paper.node_tree
    surface = next(node for node in tree.nodes if node.type == "BSDF_PRINCIPLED")
    surface.inputs["Roughness"].default_value = .82
    texture = tree.nodes.new("ShaderNodeTexImage")
    texture.image = page
    tree.links.new(texture.outputs["Color"], surface.inputs["Base Color"])
    mesh.materials.append(paper)


def skeleton():
    armature = bpy.data.armatures.new("Paper hinges")
    rig = bpy.data.objects.new("AjianRig", armature)
    bpy.context.scene.collection.objects.link(rig)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode="EDIT")

    def bone(name, parent, start, end):
        joint = armature.edit_bones.new(name)
        joint.head = Vector(start) * .001
        joint.tail = Vector(end) * .001
        if parent:
            joint.parent = armature.edit_bones[parent]

    bone("Root", None, (0, 0, 0), (0, 0, 100))
    bone("Hips", "Root", (0, 0, 265), (0, 0, 343))
    bone("Spine", "Hips", (0, 0, 343), (0, 0, 422))
    bone("Chest", "Spine", (0, 0, 422), (0, 0, 500))
    bone("Neck", "Chest", (0, 0, 500), (0, -16, 560))
    bone("Head", "Neck", (0, -16, 560), (0, -16, 902))
    for s, side in [(-1, "Left"), (1, "Right")]:
        elbow, wrist = (201*s, 28, 370), (251*s, 64, 299)
        bone(side+"UpperArm", "Chest", (140*s, 0, 433), elbow)
        bone(side+"LowerArm", side+"UpperArm", elbow, wrist)
        bone(side+"Hand", side+"LowerArm", wrist, (289*s, 98, 228))
        knee, ankle = (92*s, 9, 165), (92*s, 0, 82)
        bone(side+"UpperLeg", "Hips", (92*s, 0, 257), knee)
        bone(side+"LowerLeg", side+"UpperLeg", knee, ankle)
        bone(side+"Foot", side+"LowerLeg", ankle, (92*s, 114, 35))
    bpy.ops.object.mode_set(mode="OBJECT")
    for name, parent, xyz in [
        ("HeadTop", "Head", (0, -14, 1016)), ("Face", "Head", (0, 189, 715)),
        ("Neck", "Neck", (0, 0, 475)), ("Back", "Chest", (0, -174, 357)),
        ("HandL", "LeftHand", (-273, 86, 259)), ("HandR", "RightHand", (273, 86, 259)),
    ]:
        marker = bpy.data.objects.new("Socket_"+name, None)
        bpy.context.scene.collection.objects.link(marker)
        marker.parent = rig
        marker.parent_type = "BONE"
        marker.parent_bone = parent
        bpy.context.view_layer.update()
        marker.matrix_world = Matrix.Translation(Vector(xyz)*.001)
    return rig


def weights(part, pos):
    # Rigid cap, boots and mittens. Blend only at cloth and leg hinges.
    x, y, z = pos
    if part == "Coat":
        return ("Hips", "Spine", (z-.27)/.08) if z < .35 else ("Spine", "Chest", (z-.35)/.07)
    if part.endswith("Shin"):
        side = part.removesuffix("Shin")
        return side+"LowerLeg", side+"UpperLeg", (z-.126)/.072
    if part.endswith("Sleeve"):
        side = part.removesuffix("Sleeve")
        along = (abs(x)-.14)*.108 + (.433-z)*.129 + y*.062
        return side+"UpperArm", side+"LowerArm", (along-.009)/.015
    return part, part, 0


def export(path):
    if not bpy.app.background:
        raise RuntimeError("Use a fresh background process for the paper portrait")
    path.parent.mkdir(parents=True, exist_ok=True)
    parts = patterns()
    data = bpy.data.meshes.new("Ajian")
    points, faces, colors = [], [], []
    for p in parts:
        base = len(points)
        # Rotate the paper master 180 degrees. glTFast mirrors X on import.
        points.extend((-x, -y, z) for x, y, z in p.vertices)
        faces.extend([i+base for i in face] for face in p.faces)
        colors.extend(p.shades)
    data.from_pydata(points, [], faces)
    data.update()
    ink(data, colors)
    rig = skeleton()
    mesh = bpy.data.objects.new("Ajian", data)
    bpy.context.scene.collection.objects.link(mesh)
    # Export both the mesh and its driver at scene root. The armature
    # modifier references the only skeleton in this fresh scene.
    mesh.modifiers.new("Hinges", "ARMATURE").object = rig
    groups = {b.name: mesh.vertex_groups.new(name=b.name) for b in rig.data.bones}
    index = 0
    for p in parts:
        for _ in p.vertices:
            a, b, t = weights(p.name, points[index])
            t = min(1, max(0, t))
            if t < 1:
                groups[a].add([index], 1-t, "REPLACE")
            if t > 0:
                groups[b].add([index], t, "REPLACE")
            index += 1
    bpy.context.view_layer.update()
    bpy.ops.export_scene.gltf(filepath=str(path), export_format="GLB", export_animations=False,
                              export_skins=True, export_image_format="AUTO")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--out", type=Path, required=True)
    args = parser.parse_args(sys.argv[sys.argv.index("--") + 1:])
    export(args.out.resolve())
