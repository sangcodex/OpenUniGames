import csv
import os
from pathlib import Path
import subprocess
import unittest
import uuid


PROJECT = Path(__file__).resolve().parents[1] / "unity"
VERSION = (PROJECT / "ProjectSettings/ProjectVersion.txt").read_text().splitlines()[0].split()[-1]
EDITOR = Path(os.getenv("UNITY", f"/Applications/Unity/Hub/Editor/{VERSION}/Unity.app/Contents/MacOS/Unity"))
PLAYER = Path(os.getenv("HOP_PLAYER", PROJECT / "Build/HopTest/OrigamiCampus.app/Contents/MacOS/OrigamiCampus"))


class UnityChecks(unittest.TestCase):
    def run_game(self, executable, name, *args, width=1280, height=720, trace=None, timeout=240):
        profile = "OCCheck" + uuid.uuid4().hex
        output = PROJECT / "Build/Checks" / profile
        output.mkdir(parents=True)
        log = output / "run.log"
        command = [executable, *args, "-foldprofile", profile, "-logFile", log]
        if name:
            command.extend(["-batchmode", "-screen-fullscreen", "0", "-screen-width", str(width),
                            "-screen-height", str(height), "-eveningProof", name, output])
        process = subprocess.run(command, stdout=subprocess.DEVNULL, timeout=timeout)
        self.assertEqual(process.returncode, 0, str(log))
        messages = log.read_text(errors="replace")
        if name:
            self.assertIn("PROOF complete " + name, messages)
        if trace is None:
            return messages
        with (output / trace).open(newline="") as data:
            return list(csv.DictReader(data))

    def check_editor(self, method, marker):
        log = self.run_game(EDITOR, None, "-batchmode", "-nographics", "-projectPath", PROJECT,
                            "-quit", "-executeMethod", method)
        self.assertIn(marker, log)
