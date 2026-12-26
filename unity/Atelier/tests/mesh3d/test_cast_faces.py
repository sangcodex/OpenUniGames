"""Check the expression contract and protect continuous blends."""
from __future__ import annotations

import re
from pathlib import Path

import pytest

np = pytest.importorskip("numpy")
from blender_cast_faces import EYES, _areas

ATELIER = Path(__file__).resolve().parents[2]


def test_authoring_and_runtime_share_the_same_names():
    path = ATELIER.parent / "Assets/Embodiment/NaiwaFaceMotion.cs"
    source = path.read_text(encoding="utf-8")
    names = source.split("string[] Names =", 1)[1].split("};", 1)[0]
    assert re.findall(r'"(\w+)"', names) == list(EYES)
    assert len(EYES) == 14


def test_mixed_coefficients_detect_folded_transition_between_valid_poses():
    # The second pose rotates 180 degrees and stretches along a single axis.
    # Both endpoints are front-facing. Halfway along the blend the face vanishes.
    rest = np.array([[0., 0., 0.], [1., 0., 0.], [0., 1., 0.]])
    tri = np.array([[0, 1, 2]])
    axes = np.array([[[0., 0., 1.]]])
    other = rest * [-1., -2., 1.]
    matrix = _areas(np.stack((rest, other)), tri, axes)[0, 0]
    np.testing.assert_allclose(matrix, [[1., -1.5], [-1.5, 2.]])
    assert np.all(matrix.diagonal() > 0)
    assert matrix[0, 1] < 0
    for t in (0., .25, .5, .6, 1.):
        blend = np.array([1-t, t])
        a, b, c = rest*(1-t) + other*t
        assert blend @ matrix @ blend == pytest.approx(np.cross(b-a, c-a)[2])


def test_all_available_cast_shapes_and_mixtures():
    # The authored cages ship with the topology contribution.
    topology = pytest.importorskip("cast_topology")
    from blender_cast_faces import _constraints, shapes

    for slug in topology.CAST:
        for lod in range(3):
            cage = topology.Cage(slug, lod)
            before = cage.points.copy()
            poses = shapes(cage)
            np.testing.assert_array_equal(cage.points, before)
            assert list(poses) == list(EYES)
            changes = {name: np.linalg.norm(p-before, axis=1) > 1e-6 for name, p in poses.items()}
            assert all(mask.any() for mask in changes.values())
            # Blink and speech use separate budgets. Don't let their support
            # regions overlap, even when the two eyes are blinking together.
            left, right, lips = (changes[k] for k in ("Blink_L", "Blink_R", "MouthOpen"))
            assert not (left & right).any()
            assert not ((left | right) & lips).any()
            for key in ("LookLeft", "LookRight", "LookUp", "LookDown"):
                assert not (changes[key] & lips).any()
            tri, axes, area, _ = _constraints(cage)
            matrix = _areas(np.stack([before, *poses.values()]), tri, axes)
            assert np.min(matrix/area[:, :, None, None]) > .01, (slug, lod)
