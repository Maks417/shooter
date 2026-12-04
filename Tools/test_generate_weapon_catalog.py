"""Regression tests for Tools/generate_weapon_catalog.py (ADR-077). Run: python Tools/test_generate_weapon_catalog.py"""
import json
import shutil
import sys
import tempfile
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import generate_weapon_catalog as gen  # noqa: E402

REPO = gen.ROOT


class SyntheticRepo:
    """Copies only what the generator reads: definitions, enum sources and feature recipes."""

    def __init__(self):
        self.dir = tempfile.TemporaryDirectory()
        self.root = Path(self.dir.name)
        shutil.copytree(REPO / gen.DEFINITIONS, self.root / gen.DEFINITIONS)
        shutil.copytree(REPO / gen.SKINS, self.root / gen.SKINS)
        shutil.copytree(REPO / gen.SIGHT_DEFINITIONS, self.root / gen.SIGHT_DEFINITIONS)
        shutil.copytree(REPO / gen.FEATURE_RECIPES, self.root / gen.FEATURE_RECIPES)
        for source in gen.ENUM_SOURCES.values():
            (self.root / source).parent.mkdir(parents=True, exist_ok=True)
            shutil.copyfile(REPO / source, self.root / source)
        for out in (gen.CATALOG_OUT, gen.PROFILES_OUT, gen.MESHES_OUT):
            (self.root / out).parent.mkdir(parents=True, exist_ok=True)
        # ADR-150: the licensed packs' file names (empty stand-ins; the generator only checks that named files exist).
        for source in (REPO / gen.WEAPON_ART).rglob("*"):
            target = self.root / source.relative_to(REPO)
            if source.is_dir():
                target.mkdir(parents=True, exist_ok=True)
            elif source.suffix != ".meta":
                target.parent.mkdir(parents=True, exist_ok=True)
                target.write_bytes(b"")

    def path(self, name):
        return self.root / gen.DEFINITIONS / name

    def edit(self, name, change):
        doc = json.loads(self.path(name).read_text(encoding="utf-8"))
        change(doc)
        self.path(name).write_bytes((json.dumps(doc, indent=2) + "\n").encode("utf-8"))

    def write_raw(self, name, text):
        self.path(name).write_bytes(text.encode("utf-8"))

    def close(self):
        self.dir.cleanup()


class GeneratorTests(unittest.TestCase):
    def setUp(self):
        self.repo = SyntheticRepo()

    def tearDown(self):
        self.repo.close()

    def rejects(self, fragment):
        with self.assertRaises(gen.DefinitionError) as caught:
            gen.run(self.repo.root, check=False)
        self.assertIn(fragment, str(caught.exception))

    def test_committed_outputs_are_current(self):
        self.assertEqual([], gen.run(REPO, check=True))

    def test_write_then_check_is_clean_and_deterministic(self):
        written = gen.run(self.repo.root, check=False)
        self.assertEqual(22, len(written))  # eleven generated files (T195 glyphs, shot voices; ADR-150 licensed packs, skins; ADR-152 props; ADR-160 sight mounts) and .meta
        self.assertEqual([], gen.run(self.repo.root, check=True))
        first = (self.repo.root / gen.CATALOG_OUT).read_bytes()
        gen.run(self.repo.root, check=False)
        self.assertEqual(first, (self.repo.root / gen.CATALOG_OUT).read_bytes())
        self.assertNotIn(b"\r", first)

    def test_check_reports_stale_output(self):
        gen.run(self.repo.root, check=False)
        self.repo.edit("rifle.weapon.json", lambda d: d["combat"].update(baseDamage=31))
        self.assertIn(gen.CATALOG_OUT.as_posix(), gen.run(self.repo.root, check=True))

    def test_new_weapon_is_one_file(self):
        doc = json.loads(self.repo.path("rifle.weapon.json").read_text(encoding="utf-8"))
        doc["id"] = "weapons/dmr"
        doc["order"] = 20
        doc["displayLabel"] = "DMR"
        doc["combat"]["fireMode"] = "SemiAutomatic"
        self.repo.write_raw("dmr.weapon.json", json.dumps(doc, indent=2) + "\n")
        gen.run(self.repo.root, check=False)
        catalog = (self.repo.root / gen.CATALOG_OUT).read_text(encoding="utf-8")
        profiles = (self.repo.root / gen.PROFILES_OUT).read_text(encoding="utf-8")
        self.assertIn('new DefinitionId("weapons/dmr"), FireMode.SemiAutomatic', catalog)
        self.assertTrue(catalog.rindex("weapons/dmr") > catalog.rindex("weapons/grenade"))
        self.assertIn('displayLabel: "DMR"', profiles)

    def test_literal_text_is_preserved(self):
        gen.run(self.repo.root, check=False)
        catalog = (self.repo.root / gen.CATALOG_OUT).read_text(encoding="utf-8")
        self.assertIn("recoilPitchRadians: Deg(0.40f)", catalog)
        self.assertIn("hipSpreadRadians: Deg(1.0f)", catalog)

    def test_presentation_timing_copies_combat_ticks_and_optional_ads_seconds(self):
        # ADR-099: first-person choreography is timed by the same definition file.
        self.repo.edit("pistol.weapon.json", lambda d: d["visual"].update(adsSeconds=0.2))
        gen.run(self.repo.root, check=False)
        profiles = (self.repo.root / gen.PROFILES_OUT).read_text(encoding="utf-8")
        self.assertIn("equipTicks: 18, fireIntervalTicks: 10, reloadTicks: 108, fuseTicks: 0, adsSeconds: 0.2f", profiles)
        self.assertIn("equipTicks: 24, fireIntervalTicks: 6, reloadTicks: 144, fuseTicks: 0, adsSeconds: 0.15f", profiles)
        self.assertIn("fuseTicks: 120", profiles)
        self.repo.edit("pistol.weapon.json", lambda d: d["visual"].update(adsSeconds=0.01))
        self.rejects("adsSeconds")

    def test_pellets_and_shell_reload(self):
        # ADR-118: pellets need a cone and semi-automatic fire; defaults leave existing rows byte-identical.
        gen.run(self.repo.root, check=False)
        # Only the shipped M870 row carries the ADR-118 fields.
        self.assertEqual(1, (self.repo.root / gen.CATALOG_OUT).read_text(encoding="utf-8").count("pelletCount"))
        self.repo.edit("pistol.weapon.json", lambda d: d["combat"].update(pelletCount=8))
        self.rejects("pelletCount > 1 needs pelletSpreadDegrees")
        self.repo.edit("pistol.weapon.json", lambda d: d["combat"].update(pelletSpreadDegrees=2.6, reloadPerRound=True))
        gen.run(self.repo.root, check=False)
        catalog = (self.repo.root / gen.CATALOG_OUT).read_text(encoding="utf-8")
        self.assertEqual(2, catalog.count("pelletCount: 8, pelletSpreadRadians: Deg(2.6f), reloadPerRound: true"))
        self.repo.edit("rifle.weapon.json", lambda d: d["combat"].update(pelletCount=4, pelletSpreadDegrees=2))
        self.rejects("fireMode SemiAutomatic")
        self.repo.edit("rifle.weapon.json", lambda d: d["combat"].update(pelletCount=1, pelletSpreadDegrees=2))
        self.rejects("only valid with pelletCount > 1")
        self.repo.edit("rifle.weapon.json", lambda d: d["combat"].update(pelletCount=17, pelletSpreadDegrees=0))
        self.rejects("pelletCount")

    def test_lethal_on_hit(self):
        # ADR-125: only single-projectile guns may be lethal on hit; unset rows stay byte-identical.
        gen.run(self.repo.root, check=False)
        catalog = (self.repo.root / gen.CATALOG_OUT).read_text(encoding="utf-8")
        self.assertEqual(2, catalog.count("lethalOnHit: true"))  # the shipped M24 and M-TAC 338
        self.assertNotIn("lethalOnHit: false", catalog)
        self.repo.edit("pistol.weapon.json", lambda d: d["combat"].update(lethalOnHit=True))
        gen.run(self.repo.root, check=False)
        self.assertEqual(3, (self.repo.root / gen.CATALOG_OUT).read_text(encoding="utf-8").count("lethalOnHit: true"))
        self.repo.edit("pistol.weapon.json", lambda d: d["combat"].update(lethalOnHit=1))
        self.rejects("lethalOnHit: expected true or false")
        self.repo.edit("pistol.weapon.json", lambda d: d["combat"].update(lethalOnHit=True, pelletCount=8, pelletSpreadDegrees=2))
        self.rejects("lethalOnHit is only valid for single-projectile guns")
        self.repo.edit("pistol.weapon.json", lambda d: d["combat"].update(lethalOnHit=False, pelletCount=1, pelletSpreadDegrees=0))
        self.repo.edit("knife.weapon.json", lambda d: d["combat"].update(lethalOnHit=True))
        self.rejects("lethalOnHit is only valid for single-projectile guns")

    def test_unknown_and_missing_fields(self):
        self.repo.edit("rifle.weapon.json", lambda d: d["combat"].update(damage=5))
        self.rejects("unknown damage")
        self.repo.edit("rifle.weapon.json", lambda d: (d["combat"].pop("damage"), d["visual"].pop("optic")))
        self.rejects("missing optic")

    def test_fire_mode_must_suit_family(self):
        self.repo.edit("knife.weapon.json", lambda d: d["combat"].update(fireMode="Automatic"))
        self.rejects("not valid for family Melee")

    def test_enum_values_come_from_csharp(self):
        self.repo.edit("rifle.weapon.json", lambda d: d["audio"].update(shot="LaserShot"))
        self.rejects("audio.shot")
        self.repo.edit("rifle.weapon.json", lambda d: (d["audio"].update(shot="RifleShot"),
                                                       d["hud"].update(killFeedGlyph="None")))
        self.rejects("killFeedGlyph")

    def test_duplicate_order_and_keys(self):
        self.repo.edit("pistol.weapon.json", lambda d: d.update(order=0))
        self.rejects("order also used by")
        text = self.repo.path("knife.weapon.json").read_text(encoding="utf-8")
        self.repo.edit("pistol.weapon.json", lambda d: d.update(order=2))
        self.repo.write_raw("knife.weapon.json", text.replace('"order": 3,', '"order": 3,\n  "order": 7,'))
        self.rejects("duplicate key order")

    def test_file_name_must_match_id(self):
        self.repo.edit("pistol.weapon.json", lambda d: d.update(id="weapons/handgun"))
        self.rejects("file name must be handgun.weapon.json")

    def test_numbers_are_plain_and_bounded(self):
        self.repo.edit("rifle.weapon.json", lambda d: d["combat"].update(magazineSize=0))
        self.rejects("magazineSize")
        text = self.repo.path("pistol.weapon.json").read_text(encoding="utf-8")
        self.repo.edit("rifle.weapon.json", lambda d: d["combat"].update(magazineSize=30))
        self.repo.write_raw("pistol.weapon.json", text.replace('"hipSpreadDegrees": 1.5', '"hipSpreadDegrees": 1.5e0'))
        self.rejects("plain decimal")
        self.repo.write_raw("pistol.weapon.json", text.replace('"reloadTicks": 108', '"reloadTicks": 108.0'))
        self.rejects("integer")

    def test_geometry_recipe_must_exist_and_be_a_weapon_recipe(self):
        self.repo.edit("pistol.weapon.json", lambda d: d["visual"].update(geometryRecipe="missing"))
        self.rejects("not found")
        self.repo.edit("pistol.weapon.json", lambda d: d["visual"].update(geometryRecipe="metal"))
        self.rejects("not a geometry.weapon recipe")

    def test_one_mesh_key_one_recipe(self):
        self.repo.edit("pistol.weapon.json", lambda d: d["visual"].update(meshKey="rifle"))
        self.rejects("meshKey rifle is built from a different recipe")

    def test_new_weapon_can_reuse_existing_geometry(self):
        doc = json.loads(self.repo.path("rifle-carbine.weapon.json").read_text(encoding="utf-8"))
        doc.update(id="weapons/smg", order=20, displayLabel="SMG")
        self.repo.write_raw("smg.weapon.json", json.dumps(doc, indent=2) + "\n")
        gen.run(self.repo.root, check=False)
        meshes = (self.repo.root / gen.MESHES_OUT).read_text(encoding="utf-8")
        self.assertEqual(1, meshes.count('WeaponMeshSource.FromRecipe("rifle-carbine"'))

    def test_props_and_recipes_are_exclusive(self):
        self.repo.edit("knife.weapon.json", lambda d: d["visual"].update(meshKey="machete"))
        self.rejects("required unless meshKey is a built-in prop")
        self.repo.edit("knife.weapon.json", lambda d: d["visual"].update(meshKey="knife", magazineCycle=True))
        self.rejects("optic None and magazineCycle false")
        self.repo.edit("knife.weapon.json", lambda d: d["visual"].update(magazineCycle=False))
        self.repo.edit("pistol.weapon.json", lambda d: d["visual"].update(meshKey="grenade"))
        self.rejects("reserved for the built-in prop")

    def test_inline_geometry_parts_make_a_new_shape_from_one_file(self):
        doc = json.loads(self.repo.path("rifle-carbine.weapon.json").read_text(encoding="utf-8"))
        doc.update(id="weapons/pdw", order=20, displayLabel="PDW")
        del doc["visual"]["geometryRecipe"]
        doc["visual"]["meshKey"] = "pdw"
        doc["visual"]["optic"] = "Irons"
        doc["visual"]["geometryParts"] = {"handguardFrontMm": 320, "barrelFrontMm": 430, "topRailTeeth": 8,
                                          "gasBlockZMm": 320, "gasTubeZMm": 280, "gasTubeLengthMm": 60,
                                          "frontSightZMm": 330, "stock": "none", "optic": "none"}
        self.repo.write_raw("pdw.weapon.json", json.dumps(doc, indent=2) + "\n")
        gen.run(self.repo.root, check=False)
        meshes = (self.repo.root / gen.MESHES_OUT).read_text(encoding="utf-8")
        self.assertIn('WeaponMeshSource.FromRecipe("pdw"', meshes)
        self.assertIn('\\"generatorVersion\\":\\"1.1.0\\"', meshes)
        self.assertIn('\\"barrelFrontMm\\":430', meshes)

    def test_geometry_parts_validation(self):
        self.repo.edit("rifle.weapon.json", lambda d: d["visual"].update(geometryParts={}))
        self.rejects("not both")
        def scoped_without_optic(d):
            del d["visual"]["geometryRecipe"]
            d["visual"]["geometryParts"] = {"handguardFrontMm": 380, "barrelFrontMm": 520, "topRailTeeth": 10,
                                            "gasBlockZMm": 360, "gasTubeZMm": 300, "gasTubeLengthMm": 80,
                                            "frontSightZMm": 400, "stock": "fixed", "optic": "none"}
        self.repo.edit("rifle.weapon.json", scoped_without_optic)
        self.rejects("ScopedPip needs geometryParts.optic compact")

    def test_mesh_catalog_embeds_compact_recipes(self):
        gen.run(self.repo.root, check=False)
        meshes = (self.repo.root / gen.MESHES_OUT).read_text(encoding="utf-8")
        self.assertIn('WeaponMeshSource.Prop("knife", licensedModel: true)', meshes)
        self.assertIn('\\"silhouette\\":\\"carbine\\"', meshes)

    def test_kill_feed_glyph_data_is_generated(self):
        gen.run(self.repo.root, check=False)
        glyphs = (self.repo.root / gen.GLYPHS_OUT).read_text(encoding="utf-8")
        self.assertIn('KillFeedWeapon.M870 => "weapon.m870"', glyphs)
        self.assertIn("KillFeedWeapon.M4a1 => KillFeedSilhouette.Carbine", glyphs)
        self.assertIn("KillFeedWeapon.G17 => KillFeedSilhouette.Pistol", glyphs)
        gallery = glyphs[glyphs.index("Gallery"):]
        self.assertNotIn("KillFeedWeapon.Rifle", gallery)
        self.assertLess(gallery.index("KillFeedWeapon.M870"), gallery.index("KillFeedWeapon.G17"))
        self.assertLess(gallery.index("KillFeedWeapon.G17"), gallery.index("KillFeedWeapon.Knife"))

    def test_silhouette_must_be_known_and_consistent_per_glyph(self):
        self.repo.edit("ak47.weapon.json", lambda d: d["hud"].update(silhouette="Shotgun"))
        self.rejects("hud.silhouette")
        self.repo.edit("ak47.weapon.json", lambda d: d["hud"].update(silhouette="Rifle"))
        self.repo.edit("rifle-carbine.weapon.json", lambda d: d["hud"].update(killFeedGlyph="Rifle"))
        self.rejects("already uses silhouette")

    def test_shot_voices_and_derivations_are_generated(self):
        gen.run(self.repo.root, check=False)
        voices = (self.repo.root / gen.SHOT_VOICES_OUT).read_text(encoding="utf-8")
        self.assertIn("case SynthVoiceKind.M870Shot:", voices)
        self.assertNotIn("case SynthVoiceKind.KnifeSwing:", voices)
        self.assertIn("SynthVoiceKind.M870Shot => (SynthVoiceKind.RifleShot, 0.66f, 1.00f)", voices)
        self.assertIn("SynthVoiceKind.EagleShot => (SynthVoiceKind.PistolShot, 0.74f, 1.00f)", voices)

    def test_shot_derivation_is_validated(self):
        self.repo.edit("knife.weapon.json", lambda d: d["audio"].update(derive={"from": "RifleShot", "pitch": 1, "gain": 1}))
        self.rejects("only gun reports are derived")
        self.repo.edit("knife.weapon.json", lambda d: d["audio"].pop("derive"))
        self.repo.edit("m870.weapon.json", lambda d: d["audio"]["derive"].update({"from": "KnifeSwing"}))
        self.rejects("audio.derive.from")

    def test_melee_cannot_have_optic(self):
        self.repo.edit("knife.weapon.json", lambda d: d["visual"].update(optic="Irons"))
        self.rejects("optic None")

    def test_every_family_required(self):
        self.repo.path("grenade.weapon.json").unlink()
        self.rejects("at least one Throwable")

    def test_crlf_rejected(self):
        text = self.repo.path("rifle.weapon.json").read_text(encoding="utf-8")
        self.repo.write_raw("rifle.weapon.json", text.replace("\n", "\r\n"))
        self.rejects("LF line endings")

    def test_licensed_view_is_generated_from_the_definition(self):
        # ADR-150: a licensed first-person pack is data in the weapon file; numbers keep their source text.
        gen.run(self.repo.root, check=False)
        packs = (self.repo.root / gen.LICENSED_OUT).read_text(encoding="utf-8")
        self.assertIn('new LicensedViewDefinition(new DefinitionId("weapons/m4a1"), "WeaponArt/m4-pilot", "M4", "", LicensedArmRig.Mixamo', packs)
        self.assertIn('new string?[] { "Idle", null, null, null, null, "Fire", null, "Reload", "Reload_Empty", "Draw" }', packs)
        self.assertIn('new LicensedSlotTextures("M4_D", "M4_D", "M4_N", null, 0.15f, 0.35f)', packs)
        self.assertIn("rail: new Float3(-0.0034f, 0.0506f, 0.03f)", packs)
        self.assertIn('alternateFire: "Slash3"', packs)
        self.assertIn('spareMagazineBone: "Mag2_j"', packs)
        # ADR-153: a donor view copies its donor pack's bones and framing (the M4's spare magazine, the AK's ADS support).
        donors = [json.loads(f.read_text(encoding="utf-8"))["visual"].get("licensedView", {}).get("rigFrom")
                  for f in (REPO / gen.DEFINITIONS).glob("*.weapon.json")]
        self.assertEqual(1 + donors.count("weapons/m4a1"), packs.count("spareMagazineBone"))
        self.assertIn("supportOffsetAtAds: new Float3(0f, -0.03f, 0f)", packs)
        self.assertEqual(1 + donors.count("weapons/ak47"), packs.count("supportOffsetAtAds"))
        # ADR-153: the Golden Eagle is a gold-finished Desert Eagle held by the G17 pack.
        self.assertIn('new DefinitionId("weapons/golden-eagle")', packs)

    def licensed(self, weapon, change):
        self.repo.edit(weapon + ".weapon.json", lambda d: change(d["visual"]["licensedView"]))

    def test_licensed_view_files_must_exist(self):
        self.licensed("m4a1", lambda lv: lv.update(resource="WeaponArt/no-such-pack"))
        self.rejects("must be exactly one folder")

    def test_licensed_view_model_and_textures_must_exist(self):
        self.licensed("m4a1", lambda lv: lv.update(model="M5"))
        self.rejects("M5.fbx not found")
        self.repo.close()
        self.repo = SyntheticRepo()
        self.licensed("m4a1", lambda lv: lv["slots"]["M4_D"].update(normal="M4_Normal"))
        self.rejects("texture M4_Normal not found")

    def test_licensed_view_rig_and_clips_are_validated(self):
        self.licensed("ak47", lambda lv: lv.update(armRig="blender"))
        self.rejects("armRig: expected one of")
        self.repo.close()
        self.repo = SyntheticRepo()
        self.licensed("ak47", lambda lv: lv["clips"].pop("equip"))
        self.rejects("clips: missing equip")
        self.repo.close()
        self.repo = SyntheticRepo()
        self.licensed("ak47", lambda lv: lv["clips"].update(sprint="AK_Run"))
        self.rejects("clips: unknown sprint")

    def test_licensed_guns_need_a_sight_line_and_a_rail_for_mounted_sights(self):
        self.licensed("g17", lambda lv: lv.pop("sight"))
        self.rejects("sight: required for a gun")
        self.repo.close()
        self.repo = SyntheticRepo()
        self.licensed("ak47", lambda lv: lv.pop("rail"))
        self.rejects("rail: required when visual.sights allows a mounted sight")
        self.repo.close()
        self.repo = SyntheticRepo()
        self.licensed("g17", lambda lv: lv.update(rail=[0, 0, 0]))
        self.rejects("rail: only a gun whose visual.sights allows")
        self.repo.close()
        self.repo = SyntheticRepo()
        self.licensed("knife", lambda lv: lv.update(sight={"rear": [0, 0, 0], "front": [0, 0, 0.2], "eyeReliefMeters": 0.2}))
        self.rejects("the knife has no sights")
        self.repo.close()
        self.repo = SyntheticRepo()
        self.licensed("m4a1", lambda lv: lv["sight"].update(front=lv["sight"]["rear"]))
        self.rejects("at least 5 cm apart")

    def test_licensed_support_offset_is_a_small_view_shift(self):
        # ADR-150: the AK's support hand drops 3 cm at ADS to clear the front post; larger shifts are refused.
        self.licensed("ak47", lambda lv: lv["framing"].update(supportOffsetAtAds=[0, -0.2, 0]))
        self.rejects("supportOffsetAtAds")
        self.repo.close()
        self.repo = SyntheticRepo()
        self.licensed("ak47", lambda lv: lv["framing"].update(supportOffsetAtAds=[0, -0.03]))
        self.rejects("supportOffsetAtAds: expected [x, y, z]")

    def test_licensed_spare_magazine_is_its_own_joint(self):
        # ADR-150: the M4's second magazine hides outside reloads; it cannot be the seated magazine or a placement bone.
        self.licensed("m4a1", lambda lv: lv["bones"].update(spareMagazine="Mag1_j"))
        self.rejects("spareMagazine: must be its own joint")
        self.repo.close()
        self.repo = SyntheticRepo()
        self.licensed("m4a1", lambda lv: lv["bones"].update(spare="Mag2_j"))
        self.rejects("bones: unknown spare")

    def test_licensed_fold_box_needs_ordered_corners(self):
        self.licensed("m4a1", lambda lv: lv["foldWithMountedSight"].update(min=[0.1, 0.1, 0.1]))
        self.rejects("min must be below max")

    def skin(self, change):
        path = self.repo.root / gen.SKINS / "gold-plate.skin.json"
        doc = json.loads(path.read_text(encoding="utf-8"))
        change(doc)
        path.write_bytes((json.dumps(doc, indent=2) + "\n").encode("utf-8"))

    def test_skin_is_generated_per_mesh(self):
        # ADR-150: a skin's slots wear its pinned ambientCG set. ADR-153: no committed weapon wears one (the Golden
        # Eagle is a licensed model with a gold finish), so the procedural pistol borrows it here.
        gen.run(self.repo.root, check=False)
        skins = (self.repo.root / gen.SKINS_OUT).read_text(encoding="utf-8")
        self.assertIn('new WeaponSkinSlot(6, "WeaponSkinArt/Metal048A/Metal048A_1K-JPG", tileMeters: 0.25f', skins)
        self.assertNotIn('", "gold-plate")', skins)
        self.repo.edit("pistol.weapon.json", lambda d: (d["visual"].pop("licensedProp"), d["visual"].update(skin="gold-plate")))
        gen.run(self.repo.root, check=False)
        skins = (self.repo.root / gen.SKINS_OUT).read_text(encoding="utf-8")
        self.assertIn('("pistol", "gold-plate")', skins)

    def test_skin_textures_must_be_pinned(self):
        self.skin(lambda d: d["slots"]["gold"].update(textures="WeaponSkinArt/Metal999/Metal999_1K-JPG"))
        self.rejects("_Color.jpg must be exactly one pinned file")

    def test_skin_slot_and_reference_are_validated(self):
        self.skin(lambda d: d["slots"].update(glass=d["slots"]["gold"]))
        self.rejects("slots.glass: expected one of")
        self.repo.close()
        self.repo = SyntheticRepo()
        self.repo.edit("pistol.weapon.json", lambda d: d["visual"].update(skin="chrome"))
        self.rejects("visual.skin: expected one of")

    def test_one_mesh_one_skin(self):
        self.repo.edit("pistol.weapon.json", lambda d: (d["visual"].pop("licensedProp"), d["visual"].update(skin="gold-plate")))
        doc = json.loads(self.repo.path("pistol.weapon.json").read_text(encoding="utf-8"))
        doc["id"] = "weapons/plain-pistol"
        doc["order"] = 99
        doc["displayLabel"] = "Plain Pistol"
        del doc["visual"]["skin"]
        self.repo.write_raw("plain-pistol.weapon.json", json.dumps(doc, indent=2) + "\n")
        self.rejects("wears a different skin")

    def test_licensed_prop_is_generated_from_the_definition(self):
        # ADR-152: the RGD-5 replaces the packaged grenade mesh; numbers keep their source text.
        gen.run(self.repo.root, check=False)
        props = (self.repo.root / gen.PROPS_OUT).read_text(encoding="utf-8")
        self.assertIn('new LicensedPropDefinition("grenade", "WeaponArt/rgd5", "rgd-5_grenade",', props)
        self.assertIn("origin: new Float3(0.001f, 0.52f, 0.046f), scale: 0.105f, rotationDegrees: new Float3(0f, 0f, 0f))", props)
        # ADR-153: each pack weapon bakes its own pack for every other view; every other gun names its pinned model.
        drawn = [f for f in (REPO / gen.DEFINITIONS).glob("*.weapon.json")
                 if "licensedProp" in json.loads(f.read_text(encoding="utf-8"))["visual"]]
        sights = list((REPO / gen.SIGHT_DEFINITIONS).glob("*.sight.json"))
        self.assertEqual(len(drawn) + len(sights), props.count("new LicensedPropDefinition("))
        self.assertIn('fromView: new DefinitionId("weapons/ak47")', props)

    def prop(self, change):
        self.repo.edit("grenade.weapon.json", lambda d: change(d["visual"]["licensedProp"]))

    def test_licensed_prop_model_must_exist_and_scale_be_positive(self):
        self.prop(lambda lp: lp.update(model="f1_grenade"))
        self.rejects("f1_grenade.glb not found in WeaponArt/rgd5")
        for bad, fragment in ((0, "must be above 0"), (-1, "is outside")):
            self.repo.close()
            self.repo = SyntheticRepo()
            self.prop(lambda lp: lp.update(scale=bad))
            self.rejects(fragment)
        self.repo.close()
        self.repo = SyntheticRepo()
        self.prop(lambda lp: lp.update(rotationDegrees=[0, 270, 0]))
        self.rejects("rotationDegrees")

    GUN_MODEL = {"resource": "WeaponArt/rgd5", "model": "rgd-5_grenade", "origin": [0, 0, 0], "scale": 1,
                 "support": [0, 0.03, 0.3], "sightEye": [0, 0.09, -0.2], "rail": [0, 0.07, 0.05]}

    def gun_model(self, file, **changes):
        def give(d):
            lp = dict(self.GUN_MODEL)
            lp.update(changes)
            for key in [k for k, v in lp.items() if v is None]:
                del lp[key]
            d["visual"]["licensedProp"] = lp
        self.repo.edit(file, give)

    def test_licensed_gun_model_is_generated_with_its_points_and_parts(self):
        # ADR-153: a static licensed gun names its support, sight eye, rail and detachable parts in weapon space.
        self.gun_model("m16.weapon.json", magazine={"nodes": ["Magazine"]},
                       cycle={"box": {"min": [-0.02, 0.0, -0.1], "max": [0.02, 0.05, 0.05]}})
        gen.run(self.repo.root, check=False)
        props = (self.repo.root / gen.PROPS_OUT).read_text(encoding="utf-8")
        self.assertIn('new LicensedPropDefinition("m16", "WeaponArt/rgd5", "rgd-5_grenade",', props)
        self.assertIn("support: new Float3(0f, 0.03f, 0.3f)", props)
        self.assertIn("sightEye: new Float3(0f, 0.09f, -0.2f)", props)
        self.assertIn("rail: new Float3(0f, 0.07f, 0.05f)", props)
        self.assertIn('magazine: LicensedPartSelector.Nodes("Magazine")', props)
        self.assertIn("cycle: LicensedPartSelector.Box(new Float3(-0.02f, 0.0f, -0.1f), new Float3(0.02f, 0.05f, 0.05f))", props)

    def test_licensed_gun_model_needs_its_points(self):
        for missing in ("support", "sightEye", "rail"):
            self.repo.close()
            self.repo = SyntheticRepo()
            self.gun_model("m16.weapon.json", **{missing: None})
            self.rejects("licensedProp." + missing + ": required")

    def test_licensed_gun_rail_only_where_sights_mount(self):
        self.gun_model("g17.weapon.json")
        self.rejects("licensedProp.rail: only a gun whose visual.sights allows a mounted sight")

    def test_licensed_part_selectors_are_validated(self):
        for part, fragment in (({"nodes": []}, "non-empty list"), ({"nodes": ["A"], "box": {}}, "missing min, max"), ({}, "expected"),
                               ({"box": {"min": [0, 0, 0], "max": [0, 1, 1]}}, "min must be below max")):
            self.repo.close()
            self.repo = SyntheticRepo()
            self.gun_model("m16.weapon.json", magazine=part)
            self.rejects(fragment)

    def test_licensed_part_can_take_nodes_and_a_box_and_move(self):
        # ADR-153: the Orsis magazine is cut by a box and moved under the receiver; its stand is a node plus a box.
        self.gun_model("m16.weapon.json",
                       magazine={"box": {"min": [-0.02, -0.1, 0.0], "max": [0.02, 0.0, 0.1]},
                                 "move": {"from": [0, -0.05, 0.05], "to": [0, -0.04, 0.06], "rotationDegrees": [0, 0, -10]}},
                       hide={"nodes": ["Stand"], "box": {"min": [-0.1, -0.2, 0.3], "max": [0.1, -0.1, 0.4]}})
        gen.run(self.repo.root, check=False)
        props = (self.repo.root / gen.PROPS_OUT).read_text(encoding="utf-8")
        self.assertIn("magazine: LicensedPartSelector.Box(new Float3(-0.02f, -0.1f, 0.0f), new Float3(0.02f, 0.0f, 0.1f))"
                      ".Moved(new Float3(0f, -0.05f, 0.05f), new Float3(0f, -0.04f, 0.06f), new Float3(0f, 0f, -10f))", props)
        self.assertIn('hide: LicensedPartSelector.NodesAndBox(new Float3(-0.1f, -0.2f, 0.3f), new Float3(0.1f, -0.1f, 0.4f), "Stand")', props)

    def test_licensed_part_move_is_validated(self):
        self.gun_model("m16.weapon.json", hide={"nodes": ["Stand"], "move": {"from": [0, 0, 0], "to": [0, 0, 0]}})
        self.rejects("a hidden part is not drawn")

    def sight_file(self, change):
        path = self.repo.root / gen.SIGHT_DEFINITIONS / "leupold-vx6.sight.json"
        doc = json.loads(path.read_text(encoding="utf-8"))
        change(doc)
        path.write_bytes((json.dumps(doc, indent=2) + "\n").encode("utf-8"))

    def test_licensed_sight_is_generated_from_its_file(self):
        # ADR-153: Content/Sights names the mounted sights a licensed optic draws, placed in rail space.
        gen.run(self.repo.root, check=False)
        props = (self.repo.root / gen.PROPS_OUT).read_text(encoding="utf-8")
        self.assertIn('new LicensedSightDefinition("leupold-vx6", new[] { "scope2", "scope4", "scope8" }, new Float3(0f, 0.05f, -0.0957f),', props)
        self.assertIn('new LicensedPropDefinition("sight-leupold-vx6", "WeaponArt/leupold-vx6",', props)

    def test_licensed_sight_rules(self):
        for change, fragment in (
                (lambda d: d.update(sights=["irons"]), "sights[0]: expected one of"),
                (lambda d: d.update(sights=["scope8", "scope2"]), "list sights in loadout order"),
                (lambda d: d.update(sights=[]), "expected a non-empty list"),
                (lambda d: d.update(id="other"), "matching the file name"),
                (lambda d: d["licensedProp"].update(model="missing"), "missing.glb not found"),
                (lambda d: d["licensedProp"].update(scale=0), "must be above 0"),
                (lambda d: d["licensedProp"].pop("eye"), "eye")):
            self.repo.close()
            self.repo = SyntheticRepo()
            self.sight_file(change)
            self.rejects(fragment)

    def test_a_mounted_sight_has_one_licensed_model(self):
        path = self.repo.root / gen.SIGHT_DEFINITIONS / "leupold-vx6.sight.json"
        doc = json.loads(path.read_text(encoding="utf-8"))
        doc["id"] = "second-scope"
        doc["sights"] = ["scope8"]
        (path.parent / "second-scope.sight.json").write_bytes((json.dumps(doc, indent=2) + "\n").encode("utf-8"))
        self.rejects("scope8 is already drawn by")

    def test_licensed_model_from_view_bakes_the_own_pack(self):
        # ADR-153: the AK-47's world model is its own first-person pack, baked at rest.
        self.gun_model("ak47.weapon.json", resource=None, model=None, fromView=True)
        gen.run(self.repo.root, check=False)
        props = (self.repo.root / gen.PROPS_OUT).read_text(encoding="utf-8")
        self.assertIn('new LicensedPropDefinition("ak47", null, null,', props)
        self.assertIn('fromView: new DefinitionId("weapons/ak47")', props)

    def test_licensed_model_can_bake_another_weapons_pack(self):
        # ADR-160: the legacy test guns draw the M4 and G17 packs instead of a generated mesh.
        gen.run(self.repo.root, check=False)
        props = (self.repo.root / gen.PROPS_OUT).read_text(encoding="utf-8")
        self.assertIn('new LicensedPropDefinition("rifle", null, null,', props)
        self.assertEqual(3, props.count('fromView: new DefinitionId("weapons/m4a1")'))
        self.repo.edit("rifle.weapon.json", lambda d: d["visual"]["licensedProp"].update(fromView="weapons/m16"))
        self.rejects("is not another weapon with a licensed pack of its own")
        self.repo.edit("rifle.weapon.json", lambda d: d["visual"]["licensedProp"].update(fromView="M4"))
        self.rejects("expected true or weapons/<kebab-name>")

    def test_licensed_model_from_view_rules(self):
        self.gun_model("m16.weapon.json", resource=None, model=None, fromView=True)
        self.rejects("fromView: needs the weapon's own visual.licensedView pack")
        self.repo.close()
        self.repo = SyntheticRepo()
        self.gun_model("ak47.weapon.json", fromView=True)
        self.rejects("takes no resource, model or slots")
        self.repo.close()
        self.repo = SyntheticRepo()
        self.gun_model("ak47.weapon.json", resource=None, model=None, fromView=True, magazine={"nodes": ["M"]})
        self.rejects("follow its own bones")
        self.repo.close()
        self.repo = SyntheticRepo()
        self.gun_model("m16.weapon.json", resource=None)
        self.rejects("resource: required unless fromView")

    DONOR_SIGHT = {"rear": [0, 0.08, -0.06], "front": [0, 0.08, 0.4], "eyeReliefMeters": 0.09}

    def donor(self, file, view):
        self.repo.edit(file, lambda d: d["visual"].update(licensedView=view))

    def test_donor_view_copies_the_donor_pack_and_holds_its_gun(self):
        # ADR-153: the M16's licensed gun rides the M4 pack's rig and clips, placed where the M4's own baked gun lies.
        self.gun_model("m16.weapon.json")
        self.donor("m16.weapon.json", {"rigFrom": "weapons/m4a1", "sight": self.DONOR_SIGHT})
        gen.run(self.repo.root, check=False)
        packs = (self.repo.root / gen.LICENSED_OUT).read_text(encoding="utf-8")
        start = packs.index('new LicensedViewDefinition(new DefinitionId("weapons/m16")')
        m16 = packs[start:].split("// Content/Weapons/")[0]
        self.assertIn('"WeaponArt/m4-pilot", "M4", "", LicensedArmRig.Mixamo', m16)
        self.assertIn("System.Array.Empty<LicensedSlotTextures>()", m16)
        m4 = json.loads((REPO / gen.DEFINITIONS / "m4a1.weapon.json").read_text(encoding="utf-8"))["visual"]["licensedProp"]
        self.assertIn('gun: new LicensedGunMount("m16", origin: ' + gen.float3([gen.Literal(json.dumps(v)) for v in m4["origin"]]), m16)
        self.assertIn("rail: new Float3(0f, 0.07f, 0.05f)", m16)  # the licensed gun's own rail (weapon space)

    def test_donor_view_rules(self):
        cases = [
            ({"rigFrom": "weapons/no-such"}, "no weapon weapons/no-such"),
            ({"rigFrom": "weapons/rifle"}, "has no licensed pack of its own"),
            ({"rigFrom": "weapons/knife"}, "the donor must be a gun"),
            ({"rigFrom": "weapons/m4a1", "slots": {}}, "unknown slots"),
        ]
        for view, fragment in cases:
            self.repo.close()
            self.repo = SyntheticRepo()
            self.gun_model("m16.weapon.json")
            view = dict(view)
            view.setdefault("sight", self.DONOR_SIGHT)
            self.donor("m16.weapon.json", view)
            self.rejects(fragment)
        # No chains: a donor view cannot itself be a donor.
        self.repo.close()
        self.repo = SyntheticRepo()
        self.gun_model("m16.weapon.json")
        self.donor("m16.weapon.json", {"rigFrom": "weapons/m4a1", "sight": self.DONOR_SIGHT})
        self.repo.edit("mk16.weapon.json", lambda d: d["visual"].update(licensedProp=dict(self.GUN_MODEL)))
        self.donor("mk16.weapon.json", {"rigFrom": "weapons/m16", "sight": self.DONOR_SIGHT})
        self.rejects("no chains")
        # A held gun is the weapon's own static model.
        self.repo.close()
        self.repo = SyntheticRepo()
        self.repo.edit("m16.weapon.json", lambda d: d["visual"].pop("licensedProp", None))
        self.donor("m16.weapon.json", {"rigFrom": "weapons/m4a1", "sight": self.DONOR_SIGHT})
        self.rejects("needs this weapon's own static visual.licensedProp model")

    def test_own_pack_can_hold_a_licensed_gun(self):
        m4 = json.loads((REPO / gen.DEFINITIONS / "m4a1.weapon.json").read_text(encoding="utf-8"))["visual"]["licensedView"]
        view = dict(m4)
        del view["rail"]
        view["slots"] = {}
        view["gun"] = {"origin": [0, -0.05, -0.04], "scale": 1, "cycleBone": "Bolt"}
        self.gun_model("m16.weapon.json")
        self.donor("m16.weapon.json", view)
        gen.run(self.repo.root, check=False)
        packs = (self.repo.root / gen.LICENSED_OUT).read_text(encoding="utf-8")
        self.assertIn('gun: new LicensedGunMount("m16", origin: new Float3(0f, -0.05f, -0.04f), scale: 1f, '
                      'rotationDegrees: new Float3(0f, 0f, 0f), cycleBone: "Bolt")', packs)
        view["rail"] = [0, 0.1, 0]
        self.donor("m16.weapon.json", view)
        self.rejects("takes its rail from visual.licensedProp")
        del view["rail"]
        del view["gun"]["origin"]
        self.donor("m16.weapon.json", view)
        self.rejects("gun.origin: required")

    def test_fbx_model_names_its_slots(self):
        self.gun_model("m16.weapon.json", resource="WeaponArt/m4-pilot", model="M4")
        self.rejects("slots: required for a .fbx model")
        self.gun_model("m16.weapon.json", resource="WeaponArt/m4-pilot", model="M4", slots={"M4_D": {"albedo": "M4_D", "normal": "M4_N"}})
        gen.run(self.repo.root, check=False)
        props = (self.repo.root / gen.PROPS_OUT).read_text(encoding="utf-8")
        self.assertIn('new LicensedSlotTextures("M4_D", "M4_D", "M4_N", null, 0f, 0.4f)', props)
        self.gun_model("m16.weapon.json", slots={"M": {"albedo": "M4_D"}})
        self.rejects("a .glb model brings its own materials")

    def test_licensed_prop_points_only_on_guns(self):
        self.prop(lambda lp: lp.update(support=[0, 0, 0]))
        self.rejects("only a gun's licensed model names grip")

    def test_licensed_prop_takes_no_skin(self):
        self.repo.edit("grenade.weapon.json", lambda d: d["visual"].update(skin="gold-plate"))
        self.rejects("not a skin")

    def test_meta_guid_is_stable_and_unique(self):
        guids = {gen.meta_for(p) for p in (gen.CATALOG_OUT, gen.PROFILES_OUT, gen.MESHES_OUT)}
        self.assertEqual(3, len(guids))
        self.assertEqual(gen.meta_for(gen.CATALOG_OUT), gen.meta_for(gen.CATALOG_OUT))


if __name__ == "__main__":
    unittest.main(verbosity=1)
