"""Regression tests for Tools/generate_prop_catalog.py (ADR-160). Run: python Tools/test_generate_prop_catalog.py"""
import json
import sys
import tempfile
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import generate_prop_catalog as gen  # noqa: E402

REPO = Path(__file__).resolve().parents[1]


class SyntheticRepo:
    """Copies what the generator reads: the definition, the feature-kind enum and the prop file names (empty stand-ins)."""

    def __init__(self):
        self.dir = tempfile.TemporaryDirectory()
        self.root = Path(self.dir.name)
        for relative in (gen.DEFINITION, gen.FEATURE_KINDS):
            (self.root / relative).parent.mkdir(parents=True, exist_ok=True)
            (self.root / relative).write_bytes((REPO / relative).read_bytes())
        for source in (REPO / gen.ART).glob("*/Resources/EnvArt/props/*.glb"):
            self.add_model(source.parent.parent.parent.parent.name, source.stem)

    def add_model(self, pack, model):
        target = self.root / gen.ART / pack / "Resources/EnvArt/props" / (model + ".glb")
        target.parent.mkdir(parents=True, exist_ok=True)
        target.write_bytes(b"")

    def edit(self, change):
        path = self.root / gen.DEFINITION
        doc = json.loads(path.read_text(encoding="utf-8"))
        change(doc)
        path.write_bytes(json.dumps(doc, indent=2).encode("utf-8"))

    def close(self):
        self.dir.cleanup()


class GeneratePropCatalogTests(unittest.TestCase):
    def setUp(self):
        self.repo = SyntheticRepo()
        self.addCleanup(self.repo.close)

    def fails(self, change, text):
        self.repo.edit(change)
        with self.assertRaises(gen.DefinitionError) as raised:
            gen.outputs(self.repo.root)
        self.assertIn(text, str(raised.exception))

    def test_committed_output_is_current(self):
        self.assertEqual([], gen.run(REPO, True))

    def test_check_reports_without_writing_then_write_makes_it_current(self):
        self.assertEqual(2, len(gen.run(self.repo.root, True)))
        self.assertFalse((self.repo.root / gen.OUT).exists())
        self.assertEqual(2, len(gen.run(self.repo.root, False)))
        self.assertEqual([], gen.run(self.repo.root, True))
        self.assertEqual((REPO / gen.OUT).read_bytes(), (self.repo.root / gen.OUT).read_bytes())

    def test_a_new_cover_row_is_appended_to_the_choice_order(self):
        self.repo.add_model("new-pack", "oil_drum")
        self.repo.edit(lambda d: d["cover"].append({"id": "oil-drum", "model": "oil_drum", "layout": "barrels", "size": [0.6, 0.9, 0.6],
                                                    "metal": True, "skipNodes": ["Lid"]}))
        text = gen.outputs(self.repo.root)[gen.OUT]
        rows = [line for line in text.splitlines() if "CoverPropLayout.Stack" in line or "CoverPropLayout.Barrels" in line]
        self.assertEqual(5, len(rows))
        self.assertIn('"oil-drum", "oil_drum", CoverPropLayout.Barrels, new Float3(0.6f, 0.9f, 0.6f), metal: true', rows[4])
        self.assertIn('skipNodes: new[] { "Lid" }', rows[4])

    def test_a_vehicle_kind_can_gain_a_model(self):
        self.repo.add_model("new-pack", "boxcar")
        self.repo.edit(lambda d: d["vehicles"].update({"Boxcar": {"id": "boxcar", "model": "boxcar", "turnDegrees": -90}}))
        self.assertIn('[ArenaFeatureKind.Boxcar] = new CoverPropModel("boxcar", "boxcar", CoverPropLayout.Vehicle', gen.outputs(self.repo.root)[gen.OUT])

    def test_model_file_must_be_pinned_exactly_once(self):
        self.fails(lambda d: d["cover"][0].update({"model": "missing_crate"}), "missing_crate.glb must be exactly one pinned file")
        self.repo.add_model("second-pack", "barrel_01")
        with self.assertRaises(gen.DefinitionError):
            gen.outputs(self.repo.root)

    def test_bad_rows_are_rejected(self):
        cases = [
            (lambda d: d["cover"][0].update({"colour": "red"}), "unknown key"),
            (lambda d: d["cover"][0].pop("size"), "size: required"),
            (lambda d: d["cover"][0].update({"layout": "pile"}), "layout: expected"),
            (lambda d: d["cover"][2].update({"size": [0.5, 0.9, 0.6]}), "[diameter, height, diameter]"),
            (lambda d: d["cover"][1].update({"id": "wooden-crate"}), "used twice"),
            (lambda d: d["cover"][0].update({"metal": "yes"}), "metal: expected"),
            (lambda d: d["cover"][0].update({"fileScale": 0}), "fileScale: expected a number"),
            (lambda d: d.update({"cover": []}), "at least one cover model"),
            (lambda d: d["vehicles"].update({"Hovercraft": {"id": "hover", "model": "ural_4320"}}), "not an ArenaFeatureKind"),
            (lambda d: d["container"].update({"layout": "stack"}), "unknown key"),
            (lambda d: d.update({"schemaId": "other"}), "schemaId"),
        ]
        for change, text in cases:
            with self.subTest(text=text):
                repo = SyntheticRepo()
                self.addCleanup(repo.close)
                self.repo = repo
                self.fails(change, text)


if __name__ == "__main__":
    unittest.main()
