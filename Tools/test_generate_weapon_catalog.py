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
        self.assertEqual(20, len(written))  # ten generated files (T195 glyphs, shot voices; ADR-150 licensed packs, skins; ADR-152 props) and .meta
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
        self.assertIn('WeaponMeshSource.Prop("knife")', meshes)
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
        self.assertEqual(1, packs.count("spareMagazineBone"))
        self.assertIn("supportOffsetAtAds: new Float3(0f, -0.03f, 0f)", packs)
        self.assertEqual(1, packs.count("supportOffsetAtAds"))
        self.assertNotIn("golden-eagle", packs)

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
        # ADR-150: the Golden Eagle's gold slot wears the pinned ambientCG set.
        gen.run(self.repo.root, check=False)
        skins = (self.repo.root / gen.SKINS_OUT).read_text(encoding="utf-8")
        self.assertIn('new WeaponSkinSlot(6, "WeaponSkinArt/Metal048A/Metal048A_1K-JPG", tileMeters: 0.25f', skins)
        self.assertIn('("golden-eagle", "gold-plate")', skins)

    def test_skin_textures_must_be_pinned(self):
        self.skin(lambda d: d["slots"]["gold"].update(textures="WeaponSkinArt/Metal999/Metal999_1K-JPG"))
        self.rejects("_Color.jpg must be exactly one pinned file")

    def test_skin_slot_and_reference_are_validated(self):
        self.skin(lambda d: d["slots"].update(glass=d["slots"]["gold"]))
        self.rejects("slots.glass: expected one of")
        self.repo.close()
        self.repo = SyntheticRepo()
        self.repo.edit("golden-eagle.weapon.json", lambda d: d["visual"].update(skin="chrome"))
        self.rejects("visual.skin: expected one of")

    def test_one_mesh_one_skin(self):
        doc = json.loads(self.repo.path("golden-eagle.weapon.json").read_text(encoding="utf-8"))
        doc["id"] = "weapons/plain-eagle"
        doc["order"] = 99
        doc["displayLabel"] = "Plain Eagle"
        del doc["visual"]["skin"]
        self.repo.write_raw("plain-eagle.weapon.json", json.dumps(doc, indent=2) + "\n")
        self.rejects("wears a different skin")

    def test_licensed_prop_is_generated_from_the_definition(self):
        # ADR-152: the RGD-5 replaces the packaged grenade mesh; numbers keep their source text.
        gen.run(self.repo.root, check=False)
        props = (self.repo.root / gen.PROPS_OUT).read_text(encoding="utf-8")
        self.assertIn('new LicensedPropDefinition("grenade", "WeaponArt/rgd5", "rgd-5_grenade",', props)
        self.assertIn("origin: new Float3(0.001f, 0.52f, 0.046f), scale: 0.105f, rotationDegrees: new Float3(0f, 0f, 0f))", props)
        self.assertEqual(1, props.count("new LicensedPropDefinition("))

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

    def test_licensed_prop_only_replaces_a_built_in_prop(self):
        def give(d):
            d["visual"]["licensedProp"] = {"resource": "WeaponArt/rgd5", "model": "rgd-5_grenade", "origin": [0, 0, 0], "scale": 1}
        self.repo.edit("m4a1.weapon.json", give)
        self.rejects("only a built-in prop")

    def test_licensed_prop_takes_no_skin(self):
        self.repo.edit("grenade.weapon.json", lambda d: d["visual"].update(skin="gold-plate"))
        self.rejects("not a skin")

    def test_meta_guid_is_stable_and_unique(self):
        guids = {gen.meta_for(p) for p in (gen.CATALOG_OUT, gen.PROFILES_OUT, gen.MESHES_OUT)}
        self.assertEqual(3, len(guids))
        self.assertEqual(gen.meta_for(gen.CATALOG_OUT), gen.meta_for(gen.CATALOG_OUT))


if __name__ == "__main__":
    unittest.main(verbosity=1)
