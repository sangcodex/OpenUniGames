"""Rebuild the six playable paper readers with Blender's Python.

Run from Atelier with Python + bpy, or Blender in background mode. A name after
'--' restricts the run to selected club members. See Readers.md for binding.
"""
from pathlib import Path
import sys

sys.path.insert(0, str(Path(__file__).resolve().parent))
import reader_lion, reader_deer, reader_lotus, reader_fox, reader_panda, reader_pilot

READERS = dict(Lion=reader_lion, Deer=reader_deer, Lotus=reader_lotus,
               Fox=reader_fox, Panda=reader_panda, Pilot=reader_pilot)

if __name__ == '__main__':
    requested = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    for name in requested or READERS:
        READERS[name].make()
