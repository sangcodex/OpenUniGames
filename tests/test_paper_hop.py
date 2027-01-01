import unittest

from unity_checks import EDITOR, PLAYER, UnityChecks


class PaperHopTest(UnityChecks):
    @unittest.skipUnless(EDITOR.is_file(), "Set UNITY to the matching editor executable")
    def test_01_motion(self):
        self.check_editor("PaperHopAudit.Check", "HOP verified")

    @unittest.skipUnless(PLAYER.is_file(), "Build the Bind.Profile player or set HOP_PLAYER")
    def test_02_gate(self):
        rows = self.run_game(PLAYER, "hop", trace="motion.csv")
        east = [r for r in rows if r["aiming"] == "True" and r["keys"] == "Space+D"]
        self.assertTrue(east)
        self.assertEqual({r["x"] for r in east}, {rows[0]["x"]})
        self.assertGreater(max(float(r["x"]) for r in rows) - float(rows[0]["x"]), 5)
        meeting = next(r for r in rows if r["together"] == "True")
        self.assertEqual(meeting["keys"], "")
        self.assertAlmostEqual(float(meeting["x"]), float(rows[0]["x"]), delta=.03)

    @unittest.skipUnless(PLAYER.is_file(), "Build the Bind.Profile player or set HOP_PLAYER")
    def test_03_lake(self):
        rows = self.run_game(PLAYER, "hop-lake", trace="motion.csv")
        shore = float(rows[0]["z"])
        wet = [r for r in rows if r["water"] == "True"]
        self.assertTrue(wet)
        self.assertGreater(max(float(r["z"]) for r in rows) - shore, 6)
        self.assertLess(abs(float(rows[-1]["z"]) - shore), 1)
        for row in wet:
            gap = float(row["dryZ"]) - shore
            self.assertTrue(abs(gap) < .01 or gap > 6, row)

    @unittest.skipUnless(PLAYER.is_file(), "Build the Bind.Profile player or set HOP_PLAYER")
    def test_04_two_fingers(self):
        log = self.run_game(PLAYER, "hop-touch")
        self.assertIn("PROOF passed separate silhouettes on a stationary jump", log)
        self.assertIn("PROOF passed touch flight range", log)
        self.assertIn("PROOF passed touch pause remains accessible", log)


if __name__ == "__main__":
    unittest.main()
