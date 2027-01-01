import unittest

from unity_checks import EDITOR, PLAYER, UnityChecks


class KiteClubTest(UnityChecks):
    @unittest.skipUnless(EDITOR.is_file(), "Set UNITY to the matching editor executable")
    def test_01_rules(self):
        self.check_editor("KiteAudit.Check", "KITE verified")

    @unittest.skipUnless(PLAYER.is_file(), "Build the Bind.Profile player or set HOP_PLAYER")
    def test_02_kite(self):
        rows = self.run_game(PLAYER, "kite", trace="kite.csv")
        self.assertTrue(rows)
        self.assertEqual({r["wind"] for r in rows}, set("0123"))
        self.assertEqual({r["sent"] for r in rows}, set("0134567"))
        self.assertEqual({r["tab"] for r in rows}, {"-1", "0", "1", "2"})
        self.assertEqual({r["chapter"] for r in rows if r["done"] == "True"}, {"0", "1"})
        self.assertEqual(len({(r["footX"], r["footZ"]) for r in rows if r["tab"] != "-1"}), 1)
        self.assertNotEqual(rows[-1]["cuts"], rows[0]["cuts"])
        self.assertTrue(any(r["cuts"] == rows[-1]["cuts"] and r["tab"] == "0" for r in rows))
        self.assertTrue(any(r["key"] == "W" and r["sail"] == "True" for r in rows))
        self.assertEqual(rows[-1]["carried"], "True")
        self.assertTrue(any(r["loop"] == "Ink" and r["sent"] == "3" for r in rows))
        circle = next(r for r in rows if float(r["ring"]) > 0)
        reverse = next(r for r in rows if r["heading"] == "-1")
        self.assertEqual(circle["heading"], "1")
        self.assertGreater(int(reverse["frame"]), int(circle["frame"]))
        self.assertGreater(float(reverse["height"]), 0)
        self.assertLess(abs(float(circle["footZ"]) - float(rows[0]["footZ"])), .7)

    @unittest.skipUnless(PLAYER.is_file(), "Build the Bind.Profile player or set HOP_PLAYER")
    def test_03_touch(self):
        log = self.run_game(PLAYER, "kite-touch", width=1024, height=768)
        for mark in ("touch loop", "swipe transfers ink", "touch brings the kite home"):
            self.assertIn("PROOF passed " + mark, log)

    @unittest.skipUnless(PLAYER.is_file(), "Build the Bind.Profile player or set HOP_PLAYER")
    def test_04_book(self):
        log = self.run_game(PLAYER, "kite-fold")
        for event in ("solved page", "print page", "rewind template"):
            self.assertEqual(log.count("PROOF passed " + event + " "), 8)
        self.assertIn("PROOF passed coasting on key release catches the knot", log)
        self.assertIn("PROOF passed undo during the fold", log)
        self.assertIn("PROOF passed first person stows the sail", log)
        self.assertEqual(log.count("PROOF passed a one-frame drag reaches every cell"), 2)
        self.assertIn("PROOF passed restore mouse settings after the club", log)
        self.assertIn("PROOF passed swipe the stamp in one frame", log)

    @unittest.skipUnless(PLAYER.is_file(), "Build the Bind.Profile player or set HOP_PLAYER")
    def test_05_all_campuses(self):
        log = self.run_game(PLAYER, "kite-tour", timeout=600)
        self.assertEqual(log.count("PROOF passed art travels to "), 15)
        self.assertEqual(log.count("PROOF passed kite returns to "), 16)
        self.assertIn("PROOF passed keep the line stowed for an indoor photo", log)
        self.assertIn("PROOF passed raise the kite again outside", log)


if __name__ == "__main__":
    unittest.main()
