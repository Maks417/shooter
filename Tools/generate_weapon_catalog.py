"""Generate the frozen in-process weapon catalogs from Content/Weapons/*.weapon.json (ADR-077).

One definition file per weapon holds its combat stats, visual/handling profile, audio voice and kill-feed glyph.
This script validates every file and writes ten C# files:

  UnityProject/Assets/Shooter/Simulation/Combat/WeaponCatalog.g.cs              (combat rows, Simulation)
  UnityProject/Assets/Shooter/Simulation/Combat/SightCatalog.g.cs               (ADR-107 sight options, Simulation)
  UnityProject/Assets/Shooter/Presentation/Model/View/WeaponVisualProfiles.g.cs (presentation rows)
  UnityProject/Assets/Shooter/Presentation/Model/View/WeaponSightChoices.g.cs   (ADR-107 sight options, presentation)
  UnityProject/Assets/Shooter/Generation/Core/Environment/WeaponMeshCatalog.g.cs (meshes for the weapon package, ADR-078;
                                                                                  ADR-107 rail-mounted sight meshes)
  UnityProject/Assets/Shooter/Presentation/Model/Hud/KillFeedGlyphs.g.cs        (T195 kill-feed icon names, fallback
                                                                                  silhouettes and the review gallery)
  UnityProject/Assets/Shooter/Presentation/Model/Audio/Runtime/WeaponShotVoices.g.cs (T195 gun-report voices and the
                                                                                  interim derivation of named reports)
  UnityProject/Assets/Shooter/Presentation/Model/View/LicensedViewDefinitions.g.cs (ADR-150 licensed first-person packs)
  UnityProject/Assets/Shooter/Presentation/Model/View/WeaponSkins.g.cs           (ADR-150 weapon skins from
                                                                                  Content/WeaponSkins/*.skin.json)
  UnityProject/Assets/Shooter/Presentation/Model/View/LicensedProps.g.cs         (ADR-152 licensed models that replace
                                                                                  a built-in prop mesh)

The catalogs stay compiled C# (ADR-072 forbids runtime JSON combat tables). Numbers are emitted with the exact
literal text from the JSON file, so the generated expressions are bit-identical to hand-written ones.

Usage:
  python Tools/generate_weapon_catalog.py           # validate and (re)write the generated files and their .meta
  python Tools/generate_weapon_catalog.py --check   # validate and fail if the generated files are stale
"""
import hashlib
import json
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
DEFINITIONS = Path("Content/Weapons")
ASSETS = Path("UnityProject/Assets/Shooter")
CATALOG_OUT = ASSETS / "Simulation/Combat/WeaponCatalog.g.cs"
PROFILES_OUT = ASSETS / "Presentation/Model/View/WeaponVisualProfiles.g.cs"
MESHES_OUT = ASSETS / "Generation/Core/Environment/WeaponMeshCatalog.g.cs"
MOUNTS_OUT = ASSETS / "Generation/Core/Environment/WeaponSightMounts.g.cs"
# ADR-160: sight rail data per mount kind (the line of sight of each mounted sight, in the gun's weapon space).
MOUNTS = Path("Content/Sights/mounts.json")
MOUNTS_SCHEMA_ID = "shooter.sight-mounts.v1"
# ADR-160: weapon-space points of a gun (visual.sockets); the shoulder exists only on a long gun.
SOCKET_REQUIRED = ["grip", "support", "magazine", "sightEye", "muzzle"]
SOCKET_OPTIONAL = ["shoulder"]
SIGHTS_OUT = ASSETS / "Simulation/Combat/SightCatalog.g.cs"
SIGHT_CHOICES_OUT = ASSETS / "Presentation/Model/View/WeaponSightChoices.g.cs"
GLYPHS_OUT = ASSETS / "Presentation/Model/Hud/KillFeedGlyphs.g.cs"
SHOT_VOICES_OUT = ASSETS / "Presentation/Model/Audio/Runtime/WeaponShotVoices.g.cs"
LICENSED_OUT = ASSETS / "Presentation/Model/View/LicensedViewDefinitions.g.cs"
SKINS_OUT = ASSETS / "Presentation/Model/View/WeaponSkins.g.cs"
PROPS_OUT = ASSETS / "Presentation/Model/View/LicensedProps.g.cs"
# ADR-150 weapon skins: named texture sets for weapon palette slots (ProductSurfaceMaterial.WeaponFinishes order).
SKINS = Path("Content/WeaponSkins")
SKIN_SCHEMA_ID = "shooter.weapon-skin.v1"
# ADR-153: licensed optic models (Content/Sights/<id>.sight.json), placed in rail space.
SIGHT_DEFINITIONS = Path("Content/Sights")
SIGHT_SCHEMA_ID = "shooter.licensed-sight.v1"
SKIN_SLOTS = ["coated", "polymer", "steel", "recess", "enamel", "wood", "gold", "blade", "bladeEdge", "grenadePaint", "markingBand"]
SKIN_TEXTURES_PATTERN = re.compile(r"^WeaponSkinArt/[A-Za-z0-9_.\-]+/[A-Za-z0-9_.\-]+$")
# ADR-145/150: licensed first-person packs live under Art/Weapons/<pack>/Resources/<resource>/ (ADR-124 art track).
WEAPON_ART = ASSETS / "Art/Weapons"
# T195: fallback kill-feed silhouette when the mesh-traced icon is unavailable; defaults by family.
SILHOUETTES = ["Rifle", "Carbine", "Pistol", "Knife", "Grenade"]
DEFAULT_SILHOUETTE = {"PrimaryGun": "Rifle", "Sidearm": "Pistol", "Melee": "Knife", "Throwable": "Grenade"}
GUN_FAMILIES = {"PrimaryGun", "Sidearm"}
# Shipped recorded reports a named gun's interim voice may be derived from (CombatAudioBankBaker.DerivedFrom).
DERIVE_SOURCES = {"RifleShot", "PistolShot"}
FEATURE_RECIPES = ASSETS / "Generation/FeatureRecipes"
SCHEMA_ID = "shooter.weapon.v1"
# Mesh keys built by LoadoutPropGeometry instead of a geometry.weapon recipe (no magazine or cycle part).
PROP_MESH_KEYS = {"knife", "grenade"}
# ADR-107 rail-mounted sights (loadout order) and the optic mode each one presents with.
SIGHT_OPTICS = {"irons": "Irons", "collimator": "Collimator", "scope2": "ScopedPip", "scope4": "ScopedPip", "scope8": "ScopedPip"}
SIGHT_ORDER = ["irons", "collimator", "scope2", "scope4", "scope8"]
# geometry.weapon 1.4.0 bare-rail bodies take a separate sight; these archetypes have a rail.
MOUNT_VERSIONS = {"1.4.0", "1.5.0"}  # ADR-107 bare-rail bodies; ADR-118 adds 1.5.0 and its kinds
MOUNT_KINDS = {"ak", "ar", "dmr", "bolt", "scar", "pump"}

# Enum names are read from the C# sources so the generator can never drift from the code it feeds.
ENUM_SOURCES = {
    "FireMode": ASSETS / "Simulation/Combat/WeaponDefinition.cs",
    "WeaponFamily": ASSETS / "Simulation/Combat/WeaponCatalog.cs",
    "WeaponOpticMode": ASSETS / "Presentation/Model/View/WeaponVisualProfiles.cs",
    "SynthVoiceKind": ASSETS / "Presentation/Model/Audio/Runtime/SynthAudioMixer.cs",
    "KillFeedWeapon": ASSETS / "Presentation/Model/Hud/KillFeedText.cs",
    "WeaponHandlingStyle": ASSETS / "Presentation/Model/View/WeaponVisualProfiles.cs",
}

ID_PATTERN = re.compile(r"^weapons/[a-z0-9]+(?:-[a-z0-9]+)*$")
KEY_PATTERN = re.compile(r"^[a-z0-9]+(?:-[a-z0-9]+)*$")
LABEL_PATTERN = re.compile(r"^[A-Za-z0-9 .\-]{1,24}$")
NUMBER_PATTERN = re.compile(r"^-?(?:0|[1-9][0-9]*)(?:\.[0-9]+)?$")

TOP_KEYS = {"schemaId", "id", "order", "displayLabel", "family", "combat", "visual", "audio", "hud"}
COMBAT_REQUIRED = ["fireMode", "fireIntervalTicks", "reloadTicks", "equipTicks", "magazineSize", "reserveCapacity",
                   "baseDamage", "hipSpreadDegrees", "adsSpreadDegrees", "recoilPitchDegrees", "recoilYawHalfDegrees"]

VISUAL_REQUIRED = ["meshKey", "optic", "magazineCycle", "nearFieldScale", "nearFieldHipBias", "hipRotationDegrees",
                   "cycleTravelMeters"]
VISUAL_OPTIONAL = {"geometryRecipe", "geometryParts", "muzzleFx", "adsSeconds",
                   # ADR-160: hand, shoulder, eye and muzzle points of a gun, in weapon space (metres).
                   "sockets",
                   # ADR-102: handling choreography, magnified-optic FOV and muzzle flash size.
                   "handlingStyle", "adsFovDegrees", "muzzleFlashScale", "muzzleFlashSideJets",
                   # ADR-107: rail-mounted sight choices {"default": name, "allowed": [names]}.
                   "sights",
                   # ADR-143: authored first-person support grip and arm placement.
                   "viewPose",
                   # ADR-150: a licensed first-person pack (art, bones, clips, textures, framing, sight line, rail).
                   "licensedView",
                   # ADR-150: a weapon skin (Content/WeaponSkins/<name>.skin.json) its packaged mesh wears.
                   "skin",
                   # ADR-152: a licensed static model drawn in place of a built-in prop mesh (the grenade).
                   "licensedProp"}
VIEW_POSE_KEYS = ["supportWrap", "supportRollDegrees", "supportLeanDegrees", "supportSlideMeters", "supportRadiusMeters", "supportThumbOpenDegrees", "supportElbowDegrees", "triggerElbowDegrees",
                  "supportShoulder", "supportElbowPole", "triggerShoulder", "triggerElbowPole"]
VIEW_POSE_WRAPS = {"Under", "Over"}
# ADR-082 geometry.weapon 1.1.0 numeric rifle parts (millimetres or counts).
GEOMETRY_PART_NUMBERS = ["handguardFrontMm", "barrelFrontMm", "topRailTeeth", "gasBlockZMm", "gasTubeZMm",
                         "gasTubeLengthMm", "frontSightZMm"]
FAMILY_FIRE_MODES = {
    "PrimaryGun": {"Automatic", "SemiAutomatic", "Burst"},
    "Sidearm": {"Automatic", "SemiAutomatic"},
    "Melee": {"Melee"},
    "Throwable": {"Throwable"},
}

HEADER = "// <auto-generated>\n// Generated by Tools/generate_weapon_catalog.py from Content/Weapons/*.weapon.json (ADR-077).\n// Do not edit by hand: change the definition file and rerun the generator.\n// </auto-generated>\n"
META_TEMPLATE = ("fileFormatVersion: 2\nguid: {guid}\nMonoImporter:\n  externalObjects: {{}}\n  serializedVersion: 2\n"
                 "  defaultReferences: []\n  executionOrder: 0\n  icon: {{instanceID: 0}}\n  userData: \n"
                 "  assetBundleName: \n  assetBundleVariant: \n")


class DefinitionError(ValueError):
    pass


# Optional combat fields fall back to the WeaponDefinition constructor defaults (COMBAT_OPTIONAL below).
class Literal(str):
    """A JSON number kept as its exact source text."""


COMBAT_OPTIONAL = {"maxRangeMeters": Literal("300"), "fuseTicks": Literal("0"),
                   "throwSpeedMetersPerSecond": Literal("0"), "blastRadiusMeters": Literal("0"),
                   "consumesAmmo": True, "allowsSprintFire": False,
                   # ADR-102 handling: burst cadence, range falloff, move speed and random-loadout weight.
                   "burstCount": Literal("0"), "burstIntervalTicks": Literal("0"),
                   "falloffStartMeters": Literal("0"), "falloffEndMeters": Literal("0"), "falloffMinScale": Literal("1"),
                   "moveSpeedScale": Literal("1"), "spawnWeight": Literal("1"),
                   # ADR-118: shotgun pellets per shot, their cone, and shell-by-shell reloading.
                   "pelletCount": Literal("1"), "pelletSpreadDegrees": Literal("0"), "reloadPerRound": False,
                   # ADR-125: every hit takes the target's remaining health (bolt-action snipers).
                   "lethalOnHit": False}


def enum_members(root: Path, name: str) -> set:
    text = (root / ENUM_SOURCES[name]).read_text(encoding="utf-8")
    match = re.search(r"\benum\s+" + name + r"\b\s*(?::\s*\w+)?\s*\{([^}]*)\}", text)
    if not match:
        raise DefinitionError("enum " + name + " not found in " + str(ENUM_SOURCES[name]))
    body = re.sub(r"//[^\n]*", "", match.group(1))
    return {part.split("=")[0].strip() for part in body.split(",") if part.strip()}


def parse(text: str, where: str):
    def no_duplicates(pairs):
        seen = {}
        for key, value in pairs:
            if key in seen:
                raise DefinitionError(where + ": duplicate key " + key)
            seen[key] = value
        return seen

    try:
        return json.loads(text, object_pairs_hook=no_duplicates, parse_float=Literal, parse_int=Literal)
    except json.JSONDecodeError as error:
        raise DefinitionError(where + ": invalid JSON: " + str(error)) from error


def keys(obj, where, required, optional=()):
    if not isinstance(obj, dict):
        raise DefinitionError(where + ": expected an object")
    missing = [k for k in required if k not in obj]
    unknown = sorted(set(obj) - set(required) - set(optional))
    if missing:
        raise DefinitionError(where + ": missing " + ", ".join(missing))
    if unknown:
        raise DefinitionError(where + ": unknown " + ", ".join(unknown))


def number(value, where, minimum=0.0, maximum=None, integer=False):
    if isinstance(value, bool) or not isinstance(value, Literal):
        raise DefinitionError(where + ": expected a number")
    if not NUMBER_PATTERN.match(value) or (integer and "." in value):
        raise DefinitionError(where + ": expected " + ("an integer" if integer else "a plain decimal") + ", got " + value)
    parsed = float(value)
    if parsed < minimum or (maximum is not None and parsed > maximum):
        raise DefinitionError(where + ": " + value + " is outside [" + str(minimum) + ", " + str(maximum) + "]")
    return value


def boolean(value, where):
    if not isinstance(value, bool):
        raise DefinitionError(where + ": expected true or false")
    return value


def choice(value, where, allowed):
    if not isinstance(value, str) or value not in allowed:
        raise DefinitionError(where + ": expected one of " + ", ".join(sorted(allowed)))
    return value


def vector(value, where, limit):
    if not isinstance(value, list) or len(value) != 3:
        raise DefinitionError(where + ": expected [x, y, z]")
    return [number(x, where, minimum=-limit, maximum=limit) for x in value]


def view_pose(value, where):
    """ADR-143 optional first-person pose; absent keys keep the FirstPersonViewPose defaults."""
    if value is None:
        return None
    if not isinstance(value, dict):
        raise DefinitionError(where + ": expected an object")
    keys(value, where, [], VIEW_POSE_KEYS)
    pose = {}
    if "supportWrap" in value:
        pose["supportWrap"] = choice(value["supportWrap"], where + ".supportWrap", VIEW_POSE_WRAPS)
    if "supportRollDegrees" in value:
        pose["supportRollDegrees"] = number(value["supportRollDegrees"], where + ".supportRollDegrees", minimum=-180, maximum=180)
    if "supportLeanDegrees" in value:
        pose["supportLeanDegrees"] = number(value["supportLeanDegrees"], where + ".supportLeanDegrees", minimum=-80, maximum=80)
    if "supportSlideMeters" in value:
        pose["supportSlideMeters"] = number(value["supportSlideMeters"], where + ".supportSlideMeters", minimum=-0.3, maximum=0.3)
    for name in ("supportElbowDegrees", "triggerElbowDegrees"):
        if name in value:
            pose[name] = number(value[name], where + "." + name, minimum=60, maximum=175)
    if "supportThumbOpenDegrees" in value:
        pose["supportThumbOpenDegrees"] = number(value["supportThumbOpenDegrees"], where + ".supportThumbOpenDegrees", minimum=-45, maximum=180)
    if "supportRadiusMeters" in value:
        pose["supportRadiusMeters"] = number(value["supportRadiusMeters"], where + ".supportRadiusMeters", minimum=0, maximum=0.08)
    for name in ("supportShoulder", "supportElbowPole", "triggerShoulder", "triggerElbowPole"):
        if name in value:
            pose[name] = vector(value[name], where + "." + name, 1)
    return pose


# ADR-150 licensed first-person packs: the arm bone-name presets, the clip roles (LicensedClipRole order) and the blocks.
LICENSED_ARM_RIGS = {"rigify": "Rigify", "mixamo": "Mixamo", "c4d-arms": "C4dArms"}
LICENSED_CLIP_ROLES = ["idle", "walk", "run", "idleAim", "walkAim", "fire", "aimFire", "reload", "reloadEmpty", "equip"]
LICENSED_CLIPS_REQUIRED = ["idle", "fire", "reload", "equip"]
LICENSED_KEYS = ["resource", "model", "armRig", "bones", "clips", "slots", "framing"]
LICENSED_OPTIONAL = ["clipFolder", "alternateFire", "sight", "rail", "foldWithMountedSight", "gun"]
# ADR-153: a donor view (rigFrom) takes these from the donor pack; it names only its framing, sight, fold and gun.
LICENSED_DONOR_KEYS = ["rigFrom", "sight"]
LICENSED_DONOR_OPTIONAL = ["framing", "foldWithMountedSight", "gun"]
LICENSED_GUN_OPTIONAL = ["origin", "scale", "rotationDegrees", "cycleBone"]
LICENSED_FRAMING = ["hipOffset", "hipEulerDegrees", "modelFovDegrees", "upperArmFrom"]
LICENSED_FRAMING_OPTIONAL = ["actionOffset", "hideTriggerArmAtAds", "supportOffsetAtAds"]
LICENSED_SLOT_OPTIONAL = ["normal", "mask", "metallic", "smoothness"]
RESOURCE_PATTERN = re.compile(r"^WeaponArt/[a-z0-9]+(?:-[a-z0-9]+)*$")
NAME_PATTERN = re.compile(r"^[A-Za-z0-9_.\-]{1,64}$")


def name(value, where):
    if not isinstance(value, str) or not NAME_PATTERN.match(value):
        raise DefinitionError(where + ": expected a 1-64 character name of letters, digits, '_', '.' or '-'")
    return value


# ADR-153: model node names as their authors wrote them ("scarlstd pistol grip_4", "55645 ar15 30rnd mag (steel)_17").
NODE_PATTERN = re.compile(r"^[A-Za-z0-9_.\-() ]{1,64}$")


def node_name(value, where):
    if not isinstance(value, str) or not NODE_PATTERN.match(value) or value != value.strip():
        raise DefinitionError(where + ": expected a 1-64 character node name of letters, digits, spaces, '_', '.', '-' or parentheses")
    return value


def art_folder(root: Path, resource: str, where: str) -> Path:
    """The one pinned pack folder that serves Resources path <resource> (ADR-124: art lives under Art/Weapons only)."""
    matches = sorted(p for p in (root / WEAPON_ART).glob("*/Resources/" + resource) if p.is_dir())
    if len(matches) != 1:
        raise DefinitionError(where + ": " + resource + " must be exactly one folder under " + WEAPON_ART.as_posix()
                              + "/*/Resources (found " + str(len(matches)) + ")")
    return matches[0]


def art_stems(folder: Path) -> set:
    return {p.stem for p in folder.iterdir() if p.is_file() and p.suffix != ".meta"}


def licensed_slots(slots_spec, where, stems, resource, allow_empty=False):
    """ADR-150 material slot -> pinned textures (file stems in the art folder)."""
    if not isinstance(slots_spec, dict) or (not slots_spec and not allow_empty):
        raise DefinitionError(where + ": expected an object of material slot -> textures")
    slots = []
    for slot in sorted(slots_spec):
        s = where + "." + slot
        name(slot, s)
        spec = slots_spec[slot]
        keys(spec, s, ["albedo"], LICENSED_SLOT_OPTIONAL)
        textures = {}
        for key in ("albedo", "normal", "mask"):
            if key in spec:
                textures[key] = name(spec[key], s + "." + key)
                if textures[key] not in stems:
                    raise DefinitionError(s + "." + key + ": texture " + textures[key] + " not found in " + resource)
        if "mask" in spec and ("metallic" in spec or "smoothness" in spec):
            raise DefinitionError(s + ": metallic and smoothness are the factors for a slot without a mask")
        slots.append({"slot": slot, "albedo": textures["albedo"], "normal": textures.get("normal"), "mask": textures.get("mask"),
                      "metallic": number(spec.get("metallic", Literal("0")), s + ".metallic", maximum=1),
                      "smoothness": number(spec.get("smoothness", Literal("0.4")), s + ".smoothness", maximum=1)})
    return slots


def gun_mount(value, where):
    """ADR-153: where the held licensed gun's weapon space lies in the pack's weapon-bone frame (licensedProp placement form)."""
    keys(value, where, [], LICENSED_GUN_OPTIONAL)
    result = {"origin": None, "scale": None, "rotationDegrees": None, "cycleBone": None}
    if "origin" in value:
        result["origin"] = vector(value["origin"], where + ".origin", 100)
    if "scale" in value:
        result["scale"] = number(value["scale"], where + ".scale", maximum=100)
        if float(result["scale"]) <= 0:
            raise DefinitionError(where + ".scale: must be above 0")
    if "rotationDegrees" in value:
        result["rotationDegrees"] = vector(value["rotationDegrees"], where + ".rotationDegrees", 180)
    if "cycleBone" in value:
        result["cycleBone"] = name(value["cycleBone"], where + ".cycleBone")
    return result


def licensed_framing(framing, where):
    f_ = where + "."
    keys(framing, where, LICENSED_FRAMING, LICENSED_FRAMING_OPTIONAL)
    return {
        "hipOffset": vector(framing["hipOffset"], f_ + "hipOffset", 1),
        "hipEulerDegrees": vector(framing["hipEulerDegrees"], f_ + "hipEulerDegrees", 180),
        "modelFovDegrees": number(framing["modelFovDegrees"], f_ + "modelFovDegrees", minimum=20, maximum=100),
        "upperArmFrom": number(framing["upperArmFrom"], f_ + "upperArmFrom", maximum=1),
        "actionOffset": vector(framing["actionOffset"], f_ + "actionOffset", 1) if "actionOffset" in framing else None,
        "hideTriggerArmAtAds": boolean(framing.get("hideTriggerArmAtAds", False), f_ + "hideTriggerArmAtAds"),
        # ADR-150: view-frame shift (x right, y up, z forward) of the drawn support arm at full ADS (a clip whose hand covers the post).
        "supportOffsetAtAds": vector(framing["supportOffsetAtAds"], f_ + "supportOffsetAtAds", 0.08)
        if "supportOffsetAtAds" in framing else None,
    }


def licensed_sight_and_fold(value, where, family, result):
    if "sight" in value:
        if family == "Melee":
            raise DefinitionError(where + ".sight: the knife has no sights (aiming keeps its hold)")
        sight = value["sight"]
        keys(sight, where + ".sight", ["rear", "front", "eyeReliefMeters"])
        rear = vector(sight["rear"], where + ".sight.rear", 1)
        front = vector(sight["front"], where + ".sight.front", 1)
        if sum((float(a) - float(b)) ** 2 for a, b in zip(rear, front)) < 0.05 ** 2:
            raise DefinitionError(where + ".sight: rear and front must be at least 5 cm apart")
        result["sight"] = {"rear": rear, "front": front,
                           "eyeReliefMeters": number(sight["eyeReliefMeters"], where + ".sight.eyeReliefMeters", minimum=0.02, maximum=0.6)}
    elif family != "Melee":
        raise DefinitionError(where + ".sight: required for a gun (the rear and front iron sight points ADS lays along the view)")
    if "foldWithMountedSight" in value:
        fold = value["foldWithMountedSight"]
        keys(fold, where + ".foldWithMountedSight", ["min", "max"])
        low = vector(fold["min"], where + ".foldWithMountedSight.min", 1)
        high = vector(fold["max"], where + ".foldWithMountedSight.max", 1)
        if any(float(a) >= float(b) for a, b in zip(low, high)):
            raise DefinitionError(where + ".foldWithMountedSight: min must be below max on every axis")
        result["fold"] = {"min": low, "max": high}


def licensed_view(root: Path, value, where, family, sights):
    """ADR-150 optional licensed first-person pack; every named file must exist in the pinned pack folder."""
    if value is None:
        return None
    if family not in ("PrimaryGun", "Sidearm", "Melee"):
        raise DefinitionError(where + ": only guns and the knife take a licensed pack")
    if "rigFrom" in value:
        # ADR-153: the donor pack's rig, bones and clips hold this weapon's licensed gun (resolved in load()).
        keys(value, where, LICENSED_DONOR_KEYS, LICENSED_DONOR_OPTIONAL)
        if family == "Melee":
            raise DefinitionError(where + ".rigFrom: only a gun is held by a donor pack")
        donor = value["rigFrom"]
        if not isinstance(donor, str) or not ID_PATTERN.match(donor):
            raise DefinitionError(where + ".rigFrom: expected weapons/<kebab-name>")
        result = {"rigFrom": donor, "where": where, "sight": None, "rail": None, "fold": None, "slots": [],
                  "framing": licensed_framing(value["framing"], where + ".framing") if "framing" in value else None,
                  "gun": gun_mount(value.get("gun", {}), where + ".gun")}
        licensed_sight_and_fold(value, where, family, result)
        return result
    keys(value, where, LICENSED_KEYS, LICENSED_OPTIONAL)
    resource = value["resource"]
    if not isinstance(resource, str) or not RESOURCE_PATTERN.match(resource):
        raise DefinitionError(where + ".resource: expected WeaponArt/<kebab-name>")
    folder = art_folder(root, resource, where + ".resource")
    stems = art_stems(folder)
    model = name(value["model"], where + ".model")
    if not (folder / (model + ".fbx")).is_file():
        raise DefinitionError(where + ".model: " + model + ".fbx not found in " + resource)
    clip_folder = value.get("clipFolder", "")
    if clip_folder != "":
        name(clip_folder, where + ".clipFolder")
        if not (folder / clip_folder).is_dir():
            raise DefinitionError(where + ".clipFolder: " + clip_folder + " not found in " + resource)
    rig = LICENSED_ARM_RIGS[choice(value["armRig"], where + ".armRig", set(LICENSED_ARM_RIGS))]
    bones = value["bones"]
    # ADR-150: spareMagazine is the joint of a second magazine the reload clip brings in; it draws only while a reload plays.
    keys(bones, where + ".bones", ["camera", "weapon", "magazine"], ["spareMagazine"])
    bones = {k: name(bones[k], where + ".bones." + k) for k in ("camera", "weapon", "magazine", "spareMagazine") if k in bones}
    if bones.get("spareMagazine") in (bones["camera"], bones["weapon"], bones["magazine"]):
        raise DefinitionError(where + ".bones.spareMagazine: must be its own joint, not the camera, weapon or magazine bone")
    clips = value["clips"]
    keys(clips, where + ".clips", LICENSED_CLIPS_REQUIRED, set(LICENSED_CLIP_ROLES) - set(LICENSED_CLIPS_REQUIRED))
    clips = {role: name(clips[role], where + ".clips." + role) for role in LICENSED_CLIP_ROLES if role in clips}
    alternate = name(value["alternateFire"], where + ".alternateFire") if "alternateFire" in value else None
    gun = None
    if "gun" in value:
        # ADR-153: the pack's hands hold this weapon's licensed gun; the pack's own gun slots are not drawn.
        if family == "Melee":
            raise DefinitionError(where + ".gun: only a gun holds a licensed gun model")
        gun = gun_mount(value["gun"], where + ".gun")
        for key in ("origin", "scale"):
            if gun[key] is None:
                raise DefinitionError(where + ".gun." + key + ": required (where the gun lies in the pack's weapon bone frame)")
        if gun["cycleBone"] in (bones["camera"], bones["magazine"]):
            raise DefinitionError(where + ".gun.cycleBone: the cycle part rides its own joint or the weapon bone")
    slots = licensed_slots(value["slots"], where + ".slots", stems, resource, allow_empty=gun is not None)
    result = {
        "resource": resource, "model": model, "clipFolder": clip_folder, "armRig": rig, "bones": bones, "clips": clips,
        "alternateFire": alternate, "slots": slots, "framing": licensed_framing(value["framing"], where + ".framing"),
        "sight": None, "rail": None, "fold": None, "gun": gun, "where": where,
    }
    licensed_sight_and_fold(value, where, family, result)
    mounts = sights is not None and any(n != "irons" for n in sights["allowed"])
    if gun is not None:
        # The rail is the licensed gun's own (visual.licensedProp.rail, weapon space).
        if "rail" in value:
            raise DefinitionError(where + ".rail: a held licensed gun takes its rail from visual.licensedProp")
    elif "rail" in value:
        if not mounts:
            raise DefinitionError(where + ".rail: only a gun whose visual.sights allows a mounted sight has a rail")
        result["rail"] = vector(value["rail"], where + ".rail", 1)
    elif mounts:
        raise DefinitionError(where + ".rail: required when visual.sights allows a mounted sight")
    if result["fold"] is not None and gun is None and result["rail"] is None:
        raise DefinitionError(where + ".foldWithMountedSight: needs a rail")
    return result


LICENSED_PROP_KEYS = ["origin", "scale"]
LICENSED_PROP_OPTIONAL = ["resource", "model", "fromView", "rotationDegrees", "support", "sightEye", "rail", "magazine", "cycle", "slots", "hide", "finish"]
# ADR-153: keys only a gun's licensed model takes (the grip, sight and rail points third-person hands and sights use).
LICENSED_PROP_GUN_ONLY = ["support", "sightEye", "rail", "magazine", "cycle"]


def part_selector(value, where):
    """ADR-153: the nodes (by name) or the weapon-space box (by triangle centre) that make up a detachable part."""
    # A part is named nodes, a weapon-space box (triangle centres), or both (a stand node and a loose round).
    move = None
    if isinstance(value, dict) and "move" in value:
        # ADR-153: a part modelled out of place (the Orsis file's magazine lies beside the gun) is moved as one piece.
        if where.endswith(".hide"):
            raise DefinitionError(where + ".move: a hidden part is not drawn")
        keys(value["move"], where + ".move", ["from", "to"], ["rotationDegrees"])
        move = {"from": vector(value["move"]["from"], where + ".move.from", 2), "to": vector(value["move"]["to"], where + ".move.to", 2),
                "rotationDegrees": vector(value["move"].get("rotationDegrees", [Literal("0"), Literal("0"), Literal("0")]),
                                          where + ".move.rotationDegrees", 180)}
        value = {k: v for k, v in value.items() if k != "move"}
    if not isinstance(value, dict) or not value or any(k not in ("nodes", "box") for k in value):
        raise DefinitionError(where + ": expected {\"nodes\": [...]} and/or {\"box\": {\"min\": [...], \"max\": [...]}}")
    result = {}
    if "nodes" in value:
        nodes = value["nodes"]
        if not isinstance(nodes, list) or not nodes:
            raise DefinitionError(where + ".nodes: expected a non-empty list of node names")
        names = [node_name(n, where + ".nodes[" + str(i) + "]") for i, n in enumerate(nodes)]
        if len(set(names)) != len(names):
            raise DefinitionError(where + ".nodes: duplicate node")
        result["nodes"] = names
        if move is not None:
            result["move"] = move
        if "box" not in value:
            return result
    box = value["box"]
    keys(box, where + ".box", ["min", "max"])
    low = vector(box["min"], where + ".box.min", 2)
    high = vector(box["max"], where + ".box.max", 2)
    if any(float(a) >= float(b) for a, b in zip(low, high)):
        raise DefinitionError(where + ".box: min must be below max on every axis")
    result["box"] = {"min": low, "max": high}
    if move is not None:
        result["move"] = move
    return result


def licensed_finish(finish, where):
    """ADR-153: per-material finish of a .glb model: tint multiplies its base colour; metallic and smoothness replace its own."""
    if not isinstance(finish, dict) or not finish:
        raise DefinitionError(where + ": expected an object of material name -> {tint, metallic, smoothness}")
    result = []
    for material in sorted(finish):
        f = where + "." + material
        node_name(material, f)
        keys(finish[material], f, [], ["tint", "metallic", "smoothness"])
        if not finish[material]:
            raise DefinitionError(f + ": names no change")
        entry = {"material": material, "tint": None, "metallic": None, "smoothness": None}
        if "tint" in finish[material]:
            entry["tint"] = vector(finish[material]["tint"], f + ".tint", 4)
            if any(float(c) < 0 for c in entry["tint"]):
                raise DefinitionError(f + ".tint: must not be negative")
        for key in ("metallic", "smoothness"):
            if key in finish[material]:
                entry[key] = number(finish[material][key], f + "." + key, maximum=1)
        result.append(entry)
    return result


def load_sights(root: Path) -> list:
    """
    ADR-153 licensed optic models: Content/Sights/<id>.sight.json names the mounted sights (collimator, scope2, scope4,
    scope8) it draws and a pinned .glb placed in rail space: the origin is the model point that sits on the rail's top
    centre, +Z forward, up +Y, metres (prop = R(rotationDegrees) * scale * (model - origin)). The eye is the rail-space
    point the sight is looked through (its ocular), which replaces the procedural sight's eye on every mount.
    """
    sights, taken = [], {}
    for path in sorted((root / SIGHT_DEFINITIONS).glob("*.sight.json")):
        where = path.relative_to(root).as_posix()
        raw = path.read_bytes()
        if b"\r" in raw:
            raise DefinitionError(where + ": expected LF line endings")
        doc = parse(raw.decode("utf-8"), where)
        keys(doc, where, ["schemaId", "id", "sights", "licensedProp"])
        if doc["schemaId"] != SIGHT_SCHEMA_ID:
            raise DefinitionError(where + ": schemaId must be " + SIGHT_SCHEMA_ID)
        sight_id = doc["id"]
        if not isinstance(sight_id, str) or not KEY_PATTERN.match(sight_id) or path.name != sight_id + ".sight.json":
            raise DefinitionError(where + ": id must be a kebab-case key matching the file name")
        names = doc["sights"]
        if not isinstance(names, list) or not names:
            raise DefinitionError(where + ".sights: expected a non-empty list of mounted sights")
        for i, n in enumerate(names):
            choice(n, where + ".sights[" + str(i) + "]", set(SIGHT_ORDER) - {"irons"})
            if n in taken:
                raise DefinitionError(where + ".sights: " + n + " is already drawn by " + taken[n])
            taken[n] = where
        if names != sorted(names, key=SIGHT_ORDER.index):
            raise DefinitionError(where + ".sights: list sights in loadout order (" + ", ".join(SIGHT_ORDER) + ")")
        lp, w = doc["licensedProp"], where + ".licensedProp"
        keys(lp, w, ["resource", "model", "origin", "scale", "eye"], ["rotationDegrees", "finish", "hide"])
        resource = lp["resource"]
        if not isinstance(resource, str) or not RESOURCE_PATTERN.match(resource):
            raise DefinitionError(w + ".resource: expected WeaponArt/<kebab-name>")
        folder = art_folder(root, resource, w + ".resource")
        model = name(lp["model"], w + ".model")
        if not (folder / (model + ".glb")).is_file():
            raise DefinitionError(w + ".model: " + model + ".glb not found in " + resource)
        scale = number(lp["scale"], w + ".scale", maximum=100)
        if float(scale) <= 0:
            raise DefinitionError(w + ".scale: must be above 0")
        sights.append({"id": sight_id, "source": where, "sights": list(names), "resource": resource, "model": model,
                       "origin": vector(lp["origin"], w + ".origin", 100), "scale": scale,
                       "rotationDegrees": vector(lp.get("rotationDegrees", [Literal("0"), Literal("0"), Literal("0")]),
                                                 w + ".rotationDegrees", 180),
                       "eye": vector(lp["eye"], w + ".eye", 1),
                       "finish": licensed_finish(lp["finish"], w + ".finish") if "finish" in lp else [],
                       "hide": part_selector(lp["hide"], w + ".hide") if "hide" in lp else None})
    return sights


def licensed_prop(root: Path, value, where, mesh_key, family, sights, own_view):
    """
    ADR-152/153 optional licensed model drawn in place of the packaged mesh wherever it is drawn (first-person fallback,
    third-person hands, dropped, icons): prop = R(rotationDegrees) * scale * (model - origin). The model is a pinned .glb
    (resource, model) or, with fromView, the weapon's own licensed first-person pack baked at rest in its weapon bone's
    frame. A gun also names the weapon-space support point, sight eye and (when it mounts sights) rail.
    """
    if value is None:
        return None
    keys(value, where, LICENSED_PROP_KEYS, LICENSED_PROP_OPTIONAL)
    gun = family in GUN_FAMILIES
    if not gun and mesh_key not in PROP_MESH_KEYS:
        raise DefinitionError(where + ": only a gun or a built-in prop (" + ", ".join(sorted(PROP_MESH_KEYS)) + ") takes a licensed model")
    # ADR-160: fromView may name another weapon ("weapons/<id>") whose pack is baked for this key (the legacy test guns).
    from_view_of = value.get("fromView") if isinstance(value.get("fromView"), str) else None
    if from_view_of is not None and not re.match(r"^weapons/[a-z0-9]+(-[a-z0-9]+)*$", from_view_of):
        raise DefinitionError(where + ".fromView: expected true or weapons/<kebab-name>")
    from_view = True if from_view_of is not None else boolean(value.get("fromView", False), where + ".fromView")
    slots = []
    if from_view:
        if "resource" in value or "model" in value or "slots" in value:
            raise DefinitionError(where + ": fromView bakes a licensed pack; it takes no resource, model or slots")
        if from_view_of is None and (own_view is None or "rigFrom" in own_view or "gun" in own_view):
            raise DefinitionError(where + ".fromView: needs the weapon's own visual.licensedView pack (not a held gun)")
        resource = model = None
    else:
        for key in ("resource", "model"):
            if key not in value:
                raise DefinitionError(where + "." + key + ": required unless fromView")
        resource = value["resource"]
        if not isinstance(resource, str) or not RESOURCE_PATTERN.match(resource):
            raise DefinitionError(where + ".resource: expected WeaponArt/<kebab-name>")
        folder = art_folder(root, resource, where + ".resource")
        model = name(value["model"], where + ".model")
        # ADR-153: a .glb brings its materials; a .fbx with loose textures names its slots, as a licensed pack does.
        if (folder / (model + ".glb")).is_file():
            if "slots" in value:
                raise DefinitionError(where + ".slots: a .glb model brings its own materials")
        elif (folder / (model + ".fbx")).is_file():
            if "slots" not in value:
                raise DefinitionError(where + ".slots: required for a .fbx model (its material slots and pinned textures)")
            slots = licensed_slots(value["slots"], where + ".slots", art_stems(folder), resource)
        else:
            raise DefinitionError(where + ".model: " + model + ".glb not found in " + resource)
    scale = number(value["scale"], where + ".scale", maximum=100)
    if float(scale) <= 0:
        raise DefinitionError(where + ".scale: must be above 0")
    result = {"resource": resource, "model": model, "fromView": from_view, "fromViewOf": from_view_of,
              "origin": vector(value["origin"], where + ".origin", 100),
              "scale": scale,
              "rotationDegrees": vector(value.get("rotationDegrees", [Literal("0"), Literal("0"), Literal("0")]),
                                        where + ".rotationDegrees", 180),
              "support": None, "sightEye": None, "rail": None, "magazine": None, "cycle": None, "slots": slots, "hide": None,
              "finish": []}
    # ADR-153: a .glb material's surface changed by name (the Golden Eagle's gold over a Desert Eagle; a flat-colour
    # finish that reads too glossy): tint multiplies its base colour; metallic and smoothness replace its own.
    if "finish" in value:
        if from_view or slots:
            raise DefinitionError(where + ".finish: only a .glb model's own materials take a finish (a pack or .fbx names its slots)")
        result["finish"] = licensed_finish(value["finish"], where + ".finish")
    # ADR-153: parts of a static model that are not drawn at all (a loose cartridge, a spare magazine, a built-in scope
    # the game's own sights replace).
    if "hide" in value:
        if from_view:
            raise DefinitionError(where + ".hide: a pack draws only its listed gun slots (fromView)")
        result["hide"] = part_selector(value["hide"], where + ".hide")
    if not gun:
        extra = [k for k in LICENSED_PROP_GUN_ONLY if k in value]
        if extra:
            raise DefinitionError(where + "." + extra[0] + ": only a gun's licensed model names grip, sight and rail points")
        return result
    for key in ("support", "sightEye"):
        if key not in value:
            raise DefinitionError(where + "." + key + ": required for a gun (third-person support hand and sight eye)")
        result[key] = vector(value[key], where + "." + key, 1.5)
    mounts = sights is not None and any(n != "irons" for n in sights["allowed"])
    if "rail" in value:
        if not mounts:
            raise DefinitionError(where + ".rail: only a gun whose visual.sights allows a mounted sight has a rail")
        result["rail"] = vector(value["rail"], where + ".rail", 1.5)
    elif mounts:
        raise DefinitionError(where + ".rail: required when visual.sights allows a mounted sight")
    for key in ("magazine", "cycle"):
        if key in value:
            if from_view:
                raise DefinitionError(where + "." + key + ": a pack's parts follow its own bones (fromView)")
            result[key] = part_selector(value[key], where + "." + key)
    return result


def load_skins(root: Path) -> dict:
    """ADR-150 skins by id; every texture file a slot names must be pinned under Art/Weapons/*/Resources."""
    skins = {}
    for path in sorted((root / SKINS).glob("*.skin.json")):
        where = str(path.relative_to(root)).replace("\\", "/")
        raw = path.read_bytes()
        if b"\r" in raw:
            raise DefinitionError(where + ": expected LF line endings")
        doc = parse(raw.decode("utf-8"), where)
        keys(doc, where, ["schemaId", "id", "slots"])
        if doc["schemaId"] != SKIN_SCHEMA_ID:
            raise DefinitionError(where + ": schemaId must be " + SKIN_SCHEMA_ID)
        skin_id = doc["id"]
        if not isinstance(skin_id, str) or not KEY_PATTERN.match(skin_id) or path.name != skin_id + ".skin.json":
            raise DefinitionError(where + ": id must be a kebab-case key matching the file name")
        slots_spec = doc["slots"]
        if not isinstance(slots_spec, dict) or not slots_spec:
            raise DefinitionError(where + ".slots: expected an object of palette slot -> texture set")
        slots = []
        for slot_name in sorted(slots_spec, key=lambda n: SKIN_SLOTS.index(n) if n in SKIN_SLOTS else -1):
            s = where + ".slots." + str(slot_name)
            choice(slot_name, s, set(SKIN_SLOTS))
            spec = slots_spec[slot_name]
            keys(spec, s, ["textures", "tileMeters"], ["tint", "smoothness", "bumpScale"])
            textures = spec["textures"]
            if not isinstance(textures, str) or not SKIN_TEXTURES_PATTERN.match(textures):
                raise DefinitionError(s + ".textures: expected WeaponSkinArt/<set>/<file prefix>")
            for suffix in ("_Color", "_NormalGL", "_Roughness"):
                found = sorted((root / WEAPON_ART).glob("*/Resources/" + textures + suffix + ".jpg"))
                if len(found) != 1:
                    raise DefinitionError(s + ".textures: " + textures + suffix + ".jpg must be exactly one pinned file under "
                                          + WEAPON_ART.as_posix() + "/*/Resources (found " + str(len(found)) + ")")
            slots.append({"slot": SKIN_SLOTS.index(slot_name), "textures": textures,
                          "tileMeters": number(spec["tileMeters"], s + ".tileMeters", minimum=0.01, maximum=10),
                          "tint": vector(spec.get("tint", [Literal("1"), Literal("1"), Literal("1")]), s + ".tint", 4),
                          "smoothness": number(spec.get("smoothness", Literal("1")), s + ".smoothness", maximum=1),
                          "bumpScale": number(spec.get("bumpScale", Literal("1")), s + ".bumpScale", maximum=4)})
            if any(float(x) < 0 for x in slots[-1]["tint"]):
                raise DefinitionError(s + ".tint: expected non-negative multipliers")
        skins[skin_id] = {"source": where, "id": skin_id, "slots": slots}
    return skins


def adsfov(value, where):
    text = number(value, where, maximum=80)
    if float(text) != 0 and float(text) < 5:
        raise DefinitionError(where + ": 0 (optic default) or 5..80 degrees")
    return text


def validate(root: Path, path: Path, doc, enums, skins=None) -> dict:
    skins = skins or {}
    where = str(path.relative_to(root)).replace("\\", "/")
    keys(doc, where, sorted(TOP_KEYS))
    if doc["schemaId"] != SCHEMA_ID:
        raise DefinitionError(where + ": schemaId must be " + SCHEMA_ID)
    weapon_id = doc["id"]
    if not isinstance(weapon_id, str) or not ID_PATTERN.match(weapon_id):
        raise DefinitionError(where + ": id must match weapons/<kebab-name>")
    if path.name != weapon_id.split("/", 1)[1] + ".weapon.json":
        raise DefinitionError(where + ": file name must be " + weapon_id.split("/", 1)[1] + ".weapon.json")
    order = int(number(doc["order"], where + ".order", maximum=255, integer=True))
    label = doc["displayLabel"]
    if not isinstance(label, str) or not LABEL_PATTERN.match(label):
        raise DefinitionError(where + ".displayLabel: 1-24 ASCII letters, digits, spaces, '.' or '-'")
    family = choice(doc["family"], where + ".family", enums["WeaponFamily"])

    combat = doc["combat"]
    keys(combat, where + ".combat", COMBAT_REQUIRED, COMBAT_OPTIONAL)
    c = where + ".combat."
    fire_mode = choice(combat["fireMode"], c + "fireMode", enums["FireMode"])
    if fire_mode not in FAMILY_FIRE_MODES.get(family, set()):
        raise DefinitionError(c + "fireMode: " + fire_mode + " is not valid for family " + family)
    fields = {"fireMode": fire_mode}
    for name in ("fireIntervalTicks", "reloadTicks", "equipTicks", "fuseTicks"):
        fields[name] = number(combat.get(name, COMBAT_OPTIONAL.get(name)), c + name, maximum=4294967295, integer=True)
    fields["magazineSize"] = number(combat["magazineSize"], c + "magazineSize", minimum=1, maximum=65535, integer=True)
    for name in ("reserveCapacity", "baseDamage"):
        fields[name] = number(combat[name], c + name, maximum=65535, integer=True)
    for name in ("hipSpreadDegrees", "adsSpreadDegrees", "recoilPitchDegrees", "recoilYawHalfDegrees"):
        fields[name] = number(combat[name], c + name, maximum=45)
    for name in ("maxRangeMeters", "throwSpeedMetersPerSecond", "blastRadiusMeters"):
        fields[name] = number(combat.get(name, COMBAT_OPTIONAL[name]), c + name, maximum=10000)
    for name in ("consumesAmmo", "allowsSprintFire"):
        fields[name] = boolean(combat.get(name, COMBAT_OPTIONAL[name]), c + name)
    fields["burstCount"] = number(combat.get("burstCount", COMBAT_OPTIONAL["burstCount"]), c + "burstCount", maximum=8, integer=True)
    fields["burstIntervalTicks"] = number(combat.get("burstIntervalTicks", COMBAT_OPTIONAL["burstIntervalTicks"]),
                                          c + "burstIntervalTicks", maximum=60, integer=True)
    for name in ("falloffStartMeters", "falloffEndMeters"):
        fields[name] = number(combat.get(name, COMBAT_OPTIONAL[name]), c + name, maximum=1000)
    fields["falloffMinScale"] = number(combat.get("falloffMinScale", COMBAT_OPTIONAL["falloffMinScale"]), c + "falloffMinScale",
                                       minimum=0.1, maximum=1)
    fields["moveSpeedScale"] = number(combat.get("moveSpeedScale", COMBAT_OPTIONAL["moveSpeedScale"]), c + "moveSpeedScale",
                                      minimum=0.5, maximum=1.2)
    fields["spawnWeight"] = number(combat.get("spawnWeight", COMBAT_OPTIONAL["spawnWeight"]), c + "spawnWeight",
                                   maximum=1000, integer=True)
    fields["pelletCount"] = number(combat.get("pelletCount", COMBAT_OPTIONAL["pelletCount"]), c + "pelletCount",
                                   minimum=1, maximum=16, integer=True)
    fields["pelletSpreadDegrees"] = number(combat.get("pelletSpreadDegrees", COMBAT_OPTIONAL["pelletSpreadDegrees"]),
                                           c + "pelletSpreadDegrees", maximum=15)
    fields["reloadPerRound"] = boolean(combat.get("reloadPerRound", COMBAT_OPTIONAL["reloadPerRound"]), c + "reloadPerRound")
    if int(fields["pelletCount"]) > 1 and (float(fields["pelletSpreadDegrees"]) <= 0 or fire_mode != "SemiAutomatic"):
        raise DefinitionError(c + "pelletCount > 1 needs pelletSpreadDegrees > 0 and fireMode SemiAutomatic")
    if int(fields["pelletCount"]) == 1 and float(fields["pelletSpreadDegrees"]) != 0:
        raise DefinitionError(c + "pelletSpreadDegrees is only valid with pelletCount > 1")
    if fields["reloadPerRound"] and family not in ("PrimaryGun", "Sidearm"):
        raise DefinitionError(c + "reloadPerRound is only valid for guns")
    fields["lethalOnHit"] = boolean(combat.get("lethalOnHit", COMBAT_OPTIONAL["lethalOnHit"]), c + "lethalOnHit")
    if fields["lethalOnHit"] and (family not in ("PrimaryGun", "Sidearm") or int(fields["pelletCount"]) != 1):
        raise DefinitionError(c + "lethalOnHit is only valid for single-projectile guns")
    if fire_mode == "Burst" and (int(fields["burstCount"]) < 2 or int(fields["burstIntervalTicks"]) < 1):
        raise DefinitionError(c + "Burst needs burstCount >= 2 and burstIntervalTicks >= 1")
    if fire_mode != "Burst" and int(fields["burstCount"]) != 0:
        raise DefinitionError(c + "burstCount is only valid for fireMode Burst")
    if float(fields["falloffStartMeters"]) > 0 and float(fields["falloffEndMeters"]) <= float(fields["falloffStartMeters"]):
        raise DefinitionError(c + "falloffEndMeters must be greater than falloffStartMeters")
    if family in ("PrimaryGun", "Sidearm") and int(fields["fireIntervalTicks"]) < 1:
        raise DefinitionError(c + "fireIntervalTicks: guns need at least 1 tick between shots")
    if family == "Throwable" and (int(fields["fuseTicks"]) < 1 or float(fields["blastRadiusMeters"]) <= 0):
        raise DefinitionError(c + "throwables need fuseTicks >= 1 and blastRadiusMeters > 0")

    visual = doc["visual"]
    keys(visual, where + ".visual", VISUAL_REQUIRED, VISUAL_OPTIONAL)
    v = where + ".visual."
    mesh_key = visual["meshKey"]
    if not isinstance(mesh_key, str) or not KEY_PATTERN.match(mesh_key):
        raise DefinitionError(v + "meshKey: expected a kebab-case key")
    optic = choice(visual["optic"], v + "optic", enums["WeaponOpticMode"])
    magazine_cycle = boolean(visual["magazineCycle"], v + "magazineCycle")
    if family in ("Melee", "Throwable") and (optic != "None" or magazine_cycle):
        raise DefinitionError(v + family + " weapons need optic None and magazineCycle false")
    muzzle_fx = visual.get("muzzleFx", "pistol" if family == "Sidearm" else "none" if family in ("Melee", "Throwable") else "rifle")
    if muzzle_fx not in {"none", "rifle", "pistol", "carbine"}:
        raise DefinitionError(v + "muzzleFx: unknown profile")
    recipe_source = None
    recipe_version = recipe_kind = None
    if "geometryRecipe" in visual and "geometryParts" in visual:
        raise DefinitionError(v + "use geometryRecipe or geometryParts, not both")
    if "geometryParts" in visual:
        # ADR-082: inline geometry.weapon 1.1.0 rifle parts; the C# recipe parser enforces every range.
        if mesh_key in PROP_MESH_KEYS:
            raise DefinitionError(v + "meshKey: " + mesh_key + " is reserved for the built-in prop")
        if family not in ("PrimaryGun", "Sidearm"):
            raise DefinitionError(v + "geometryParts: only guns have rifle parts")
        parts = visual["geometryParts"]
        keys(parts, v + "geometryParts", GEOMETRY_PART_NUMBERS + ["stock", "optic"])
        resolved = {name: int(number(parts[name], v + "geometryParts." + name, maximum=1000, integer=True))
                    for name in GEOMETRY_PART_NUMBERS}
        resolved["stock"] = choice(parts["stock"], v + "geometryParts.stock", {"fixed", "none"})
        resolved["optic"] = choice(parts["optic"], v + "geometryParts.optic", {"compact", "none"})
        if resolved["optic"] == "none" and optic == "ScopedPip":
            raise DefinitionError(v + "optic: ScopedPip needs geometryParts.optic compact")
        recipe = {"schemaId": "shooter.recipe.weapon.v1", "recipeId": weapon_id, "generatorId": "geometry.weapon",
                  "generatorVersion": "1.1.0", "seed": "460072030",
                  "parameters": {"kind": "rifle", "parts": {k: resolved[k] for k in sorted(resolved)}}, "dependencies": []}
        recipe_source = json.dumps(recipe, separators=(",", ":"), ensure_ascii=True)
    elif "geometryRecipe" not in visual:
        if mesh_key not in PROP_MESH_KEYS:
            raise DefinitionError(v + "geometryRecipe or geometryParts: required unless meshKey is a built-in prop ("
                                  + ", ".join(sorted(PROP_MESH_KEYS)) + ")")
        if magazine_cycle:
            raise DefinitionError(v + "magazineCycle: prop meshes have no magazine or cycle part")
    else:
        if mesh_key in PROP_MESH_KEYS:
            raise DefinitionError(v + "meshKey: " + mesh_key + " is reserved for the built-in prop")
        recipe_name = visual["geometryRecipe"]
        if not isinstance(recipe_name, str) or not KEY_PATTERN.match(recipe_name):
            raise DefinitionError(v + "geometryRecipe: expected a recipe file stem")
        recipe_path = root / FEATURE_RECIPES / (recipe_name + ".json")
        if not recipe_path.is_file():
            raise DefinitionError(v + "geometryRecipe: " + str(FEATURE_RECIPES / (recipe_name + ".json")) + " not found")
        recipe = json.loads(recipe_path.read_text(encoding="utf-8"))
        if recipe.get("generatorId") != "geometry.weapon":
            raise DefinitionError(v + "geometryRecipe: " + recipe_name + " is not a geometry.weapon recipe")
        recipe_source = json.dumps(recipe, separators=(",", ":"), ensure_ascii=True)
        recipe_version = recipe.get("generatorVersion")
        recipe_kind = recipe.get("parameters", {}).get("kind")

    sockets = None
    if family in GUN_FAMILIES:
        if "sockets" not in visual:
            raise DefinitionError(v + "sockets: required for a gun (grip, support, magazine, sightEye, muzzle; shoulder on a long gun)")
        keys(visual["sockets"], v + "sockets", SOCKET_REQUIRED, SOCKET_OPTIONAL)
        sockets = {name: vector(value, v + "sockets." + name, 2) for name, value in visual["sockets"].items()}
        if family == "PrimaryGun" and "shoulder" not in sockets:
            raise DefinitionError(v + "sockets.shoulder: required for a primary gun")
    elif "sockets" in visual:
        raise DefinitionError(v + "sockets: only guns have sockets")

    sights = None
    mounted = "geometryRecipe" in visual and recipe_version in MOUNT_VERSIONS and recipe_kind in MOUNT_KINDS
    if "sights" in visual:
        if not mounted or family != "PrimaryGun":
            raise DefinitionError(v + "sights: only primary guns built from a geometry.weapon 1.4.0/1.5.0"
                                  + " rail recipe take mounted sights")
        spec = visual["sights"]
        keys(spec, v + "sights", ["mountKind", "default", "allowed"])
        if spec["mountKind"] != recipe_kind:
            raise DefinitionError(v + "sights.mountKind: the geometry recipe is a " + str(recipe_kind) + " body")
        allowed = spec["allowed"]
        if not isinstance(allowed, list) or not allowed:
            raise DefinitionError(v + "sights.allowed: expected a non-empty list")
        for i, name in enumerate(allowed):
            choice(name, v + "sights.allowed[" + str(i) + "]", set(SIGHT_OPTICS))
        if len(set(allowed)) != len(allowed):
            raise DefinitionError(v + "sights.allowed: duplicate sight")
        if allowed != sorted(allowed, key=SIGHT_ORDER.index):
            raise DefinitionError(v + "sights.allowed: list sights in loadout order (" + ", ".join(SIGHT_ORDER) + ")")
        default = choice(spec["default"], v + "sights.default", set(allowed))
        if optic != SIGHT_OPTICS[default]:
            raise DefinitionError(v + "optic: the default sight " + default + " presents as " + SIGHT_OPTICS[default])
        sights = {"kind": recipe_kind, "default": default, "allowed": list(allowed)}
    elif mounted:
        raise DefinitionError(v + "sights: required for a geometry.weapon 1.4.0/1.5.0 rail recipe")

    audio = doc["audio"]
    keys(audio, where + ".audio", ["shot"], ["derive"])
    derive = None
    if "derive" in audio:
        d = audio["derive"]
        keys(d, where + ".audio.derive", ["from", "pitch", "gain"])
        if family not in GUN_FAMILIES:
            raise DefinitionError(where + ".audio.derive: only gun reports are derived")
        derive = {"from": choice(d["from"], where + ".audio.derive.from", DERIVE_SOURCES),
                  "pitch": number(d["pitch"], where + ".audio.derive.pitch", minimum=0.25, maximum=4),
                  "gain": number(d["gain"], where + ".audio.derive.gain", minimum=0.1, maximum=2)}
    hud = doc["hud"]
    keys(hud, where + ".hud", ["killFeedGlyph"], ["silhouette"])
    glyph = choice(hud["killFeedGlyph"], where + ".hud.killFeedGlyph", enums["KillFeedWeapon"] - {"None"})
    silhouette = choice(hud.get("silhouette", DEFAULT_SILHOUETTE[family]), where + ".hud.silhouette", set(SILHOUETTES))

    licensed = licensed_view(root, visual.get("licensedView"), v + "licensedView", family, sights)
    prop = licensed_prop(root, visual.get("licensedProp"), v + "licensedProp", mesh_key, family, sights, visual.get("licensedView"))
    if licensed is not None and (licensed.get("gun") is not None or "rigFrom" in licensed):
        # ADR-153: a held gun is this weapon's own static licensed model; its rail is the model's.
        if prop is None or prop["fromView"]:
            raise DefinitionError(v + "licensedView: a held licensed gun needs this weapon's own static visual.licensedProp model")
        licensed["rail"] = prop["rail"]
        if licensed["fold"] is not None and prop["rail"] is None:
            raise DefinitionError(v + "licensedView.foldWithMountedSight: needs a rail")
    return {
        "source": where, "id": weapon_id, "order": order, "label": label, "family": family, "combat": fields,
        "meshKey": mesh_key, "optic": optic, "magazineCycle": magazine_cycle,
        "nearFieldScale": number(visual["nearFieldScale"], v + "nearFieldScale", minimum=0.1, maximum=4),
        "nearFieldHipBias": vector(visual["nearFieldHipBias"], v + "nearFieldHipBias", 1),
        "hipRotationDegrees": vector(visual["hipRotationDegrees"], v + "hipRotationDegrees", 180),
        "muzzleFx": muzzle_fx,
        "cycleTravelMeters": number(visual["cycleTravelMeters"], v + "cycleTravelMeters", maximum=0.5),
        # ADR-099: cosmetic ADS raise time; the C# default is 0.15 s.
        "adsSeconds": number(visual.get("adsSeconds", Literal("0.15")), v + "adsSeconds", minimum=0.05, maximum=1),
        "handlingStyle": choice(visual.get("handlingStyle", "Auto"), v + "handlingStyle", enums["WeaponHandlingStyle"]),
        "adsFovDegrees": adsfov(visual.get("adsFovDegrees", Literal("0")), v + "adsFovDegrees"),
        "muzzleFlashScale": number(visual.get("muzzleFlashScale", Literal("-1")), v + "muzzleFlashScale", minimum=-1, maximum=2.5)
        if "muzzleFlashScale" not in visual else number(visual["muzzleFlashScale"], v + "muzzleFlashScale", minimum=0, maximum=2.5),
        "muzzleFlashSideJets": boolean(visual.get("muzzleFlashSideJets", False), v + "muzzleFlashSideJets"),
        "shotVoice": choice(audio["shot"], where + ".audio.shot", enums["SynthVoiceKind"]),
        "shotDerive": derive,
        "glyph": glyph,
        "silhouette": silhouette,
        "recipeSource": recipe_source,
        "sockets": sockets,
        "sights": sights,
        "viewPose": view_pose(visual.get("viewPose"), v + "viewPose"),
        "licensedView": licensed,
        "skin": None if "skin" not in visual else choice(visual["skin"], v + "skin", set(skins)),
        "licensedProp": prop,
    }


DONOR_COPIED = ("resource", "model", "clipFolder", "armRig", "bones", "clips", "alternateFire")


def resolve_donors(weapons):
    """
    ADR-153: a donor view (rigFrom) copies the donor pack's art, rig, bones and clips, draws none of its slots, and holds
    this weapon's licensed gun where the donor's own baked gun (its fromView licensedProp) lies; framing defaults to the
    donor's. Donors are packs of their own: no chains.
    """
    by_id = {w["id"]: w for w in weapons}
    for w in weapons:
        lv = w["licensedView"]
        if lv is None or "rigFrom" not in lv:
            continue
        where = lv["where"] + ".rigFrom"
        donor = by_id.get(lv["rigFrom"])
        if donor is None:
            raise DefinitionError(where + ": no weapon " + lv["rigFrom"])
        dv = donor["licensedView"]
        if dv is None or "rigFrom" in dv or dv.get("gun") is not None:
            raise DefinitionError(where + ": " + lv["rigFrom"] + " has no licensed pack of its own (no chains)")
        if donor["family"] not in GUN_FAMILIES:
            raise DefinitionError(where + ": the donor must be a gun")
        dp = donor["licensedProp"]
        if dp is None or not dp["fromView"] or dp["fromViewOf"] is not None:
            raise DefinitionError(where + ": the donor needs its baked visual.licensedProp (fromView) placement")
        resolved = {k: dv[k] for k in DONOR_COPIED}
        gun = lv["gun"]
        for key in ("origin", "scale", "rotationDegrees"):
            if gun[key] is None:
                gun[key] = dp[key]
        resolved.update({"slots": [], "framing": lv["framing"] or dv["framing"], "sight": lv["sight"], "rail": lv["rail"],
                         "fold": lv["fold"], "gun": gun, "rigFrom": lv["rigFrom"], "where": lv["where"]})
        w["licensedView"] = resolved


def load(root: Path) -> list:
    enums = {name: enum_members(root, name) for name in ENUM_SOURCES}
    skins = load_skins(root)
    files = sorted((root / DEFINITIONS).glob("*.weapon.json"))
    if not files:
        raise DefinitionError("no weapon definitions under " + str(DEFINITIONS))
    weapons = []
    for path in files:
        raw = path.read_bytes()
        if b"\r" in raw:
            raise DefinitionError(str(path.relative_to(root)) + ": expected LF line endings")
        weapons.append(validate(root, path, parse(raw.decode("utf-8"), str(path.relative_to(root))), enums, skins))
    for attr in ("id", "order"):
        seen = {}
        for weapon in weapons:
            if weapon[attr] in seen:
                raise DefinitionError(weapon["source"] + ": " + attr + " also used by " + seen[weapon[attr]])
            seen[weapon[attr]] = weapon["source"]
    meshes = {}
    for weapon in weapons:
        previous = meshes.setdefault(weapon["meshKey"], weapon)
        if previous["recipeSource"] != weapon["recipeSource"]:
            raise DefinitionError(weapon["source"] + ": meshKey " + weapon["meshKey"] + " is built from a different recipe in "
                                  + previous["source"])
        if previous["sockets"] != weapon["sockets"]:
            raise DefinitionError(weapon["source"] + ": meshKey " + weapon["meshKey"] + " has different sockets in " + previous["source"])
        if previous["skin"] != weapon["skin"]:
            # ADR-150: a skin dresses the packaged mesh, so every weapon drawn with one mesh wears the same skin.
            raise DefinitionError(weapon["source"] + ": meshKey " + weapon["meshKey"] + " wears a different skin in " + previous["source"])
        if previous["licensedProp"] != weapon["licensedProp"]:
            # ADR-152: the licensed model replaces the packaged mesh, so every weapon drawn with it names the same one.
            raise DefinitionError(weapon["source"] + ": meshKey " + weapon["meshKey"] + " has a different licensedProp in " + previous["source"])
        if weapon["licensedProp"] is not None and weapon["skin"] is not None:
            raise DefinitionError(weapon["source"] + ": a licensed prop model wears its own textures, not a skin")
    resolve_donors(weapons)
    by_id = {w["id"]: w for w in weapons}
    for weapon in weapons:
        lp = weapon["licensedProp"]
        if lp is None or lp["fromViewOf"] is None:
            continue
        donor = by_id.get(lp["fromViewOf"])
        dv = None if donor is None else donor["licensedView"]
        if dv is None or "rigFrom" in dv or dv.get("gun") is not None or lp["fromViewOf"] == weapon["id"]:
            raise DefinitionError(weapon["source"] + ".visual.licensedProp.fromView: " + lp["fromViewOf"] + " is not another weapon with a licensed pack of its own")
    families = {w["family"] for w in weapons}
    for required in sorted(FAMILY_FIRE_MODES):
        if required not in families:
            raise DefinitionError("catalog needs at least one " + required + " weapon")
    return sorted(weapons, key=lambda w: w["order"])


def f(value: str) -> str:
    return value + "f"


def deg(value: str) -> str:
    return "Deg(" + f(value) + ")"


def b(value: bool) -> str:
    return "true" if value else "false"


def float3(values) -> str:
    return "new Float3(" + ", ".join(f(x) for x in values) + ")"


def pellet_args(c) -> str:
    """ADR-118 fields, emitted only when they differ from the constructor defaults (older rows stay byte-identical)."""
    if c["pelletCount"] == "1" and not c["reloadPerRound"]:
        return ""
    return (",\n                    pelletCount: " + c["pelletCount"] + ", pelletSpreadRadians: " + deg(c["pelletSpreadDegrees"])
            + ", reloadPerRound: " + b(c["reloadPerRound"]))


def lethal_args(c) -> str:
    """ADR-125 field, emitted only when set (other rows stay byte-identical)."""
    return ", lethalOnHit: true" if c["lethalOnHit"] else ""


def render_catalog(weapons) -> str:
    rows = []
    for w in weapons:
        c = w["combat"]
        rows.append(
            "            // " + w["source"] + "\n"
            "            new WeaponCatalogEntry(\n"
            "                new WeaponDefinition(\n"
            "                    new DefinitionId(\"" + w["id"] + "\"), FireMode." + c["fireMode"] + ",\n"
            "                    fireIntervalTicks: " + c["fireIntervalTicks"] + ", reloadTicks: " + c["reloadTicks"]
            + ", equipTicks: " + c["equipTicks"] + ",\n"
            "                    magazineSize: " + c["magazineSize"] + ", reserveCapacity: " + c["reserveCapacity"]
            + ", baseDamage: " + c["baseDamage"] + ",\n"
            "                    hipSpreadRadians: " + deg(c["hipSpreadDegrees"]) + ", adsSpreadRadians: "
            + deg(c["adsSpreadDegrees"]) + ",\n"
            "                    recoilPitchRadians: " + deg(c["recoilPitchDegrees"]) + ", recoilYawHalfRadians: "
            + deg(c["recoilYawHalfDegrees"]) + ",\n"
            "                    maxRangeMeters: " + f(c["maxRangeMeters"]) + ", fuseTicks: " + c["fuseTicks"]
            + ", throwSpeedMetersPerSecond: " + f(c["throwSpeedMetersPerSecond"]) + ",\n"
            "                    blastRadiusMeters: " + f(c["blastRadiusMeters"]) + ", consumesAmmo: " + b(c["consumesAmmo"])
            + ", allowsSprintFire: " + b(c["allowsSprintFire"]) + ",\n"
            "                    burstCount: " + c["burstCount"] + ", burstIntervalTicks: " + c["burstIntervalTicks"]
            + ", falloffStartMeters: " + f(c["falloffStartMeters"]) + ", falloffEndMeters: " + f(c["falloffEndMeters"])
            + ",\n"
            "                    falloffMinScale: " + f(c["falloffMinScale"]) + ", moveSpeedScale: " + f(c["moveSpeedScale"])
            + ", spawnWeight: " + c["spawnWeight"] + pellet_args(c) + lethal_args(c) + "),\n"
            "                WeaponFamily." + w["family"] + ", \"" + w["id"] + "\")")
    return (HEADER + "#nullable enable\nusing Shooter.Contracts;\n\nnamespace Shooter.Simulation.Combat\n{\n"
            "    public static partial class WeaponCatalog\n    {\n"
            "        private static WeaponCatalogEntry[] CreateGeneratedEntries() => new[]\n        {\n"
            + ",\n".join(rows) + "\n        };\n    }\n}\n")


def view_pose_arg(pose) -> str:
    """ADR-143: emitted only when the definition authors a pose, so older rows stay byte-identical."""
    if pose is None:
        return ""
    args = []
    for name in VIEW_POSE_KEYS:
        if name not in pose:
            continue
        value = pose[name]
        if name == "supportWrap":
            args.append("supportWrap: FirstPersonSupportWrap." + value)
        elif isinstance(value, list):
            args.append(name + ": " + float3(value))
        else:
            args.append(name + ": " + f(value))
    return ",\n                viewPose: new FirstPersonViewPose(" + ", ".join(args) + ")"


def render_profiles(weapons) -> str:
    rows = []
    for w in weapons:
        rows.append(
            "            // " + w["source"] + "\n"
            "            new WeaponVisualProfile(\n"
            "                new DefinitionId(\"" + w["id"] + "\"), WeaponVisualFamily." + w["family"] + ", \""
            + w["meshKey"] + "\",\n"
            "                WeaponOpticMode." + w["optic"] + ", hasMagazineCycle: " + b(w["magazineCycle"])
            + ", shotVoice: SynthVoiceKind." + w["shotVoice"] + ", killFeedGlyph: KillFeedWeapon." + w["glyph"] + ",\n"
            "                nearFieldScale: " + f(w["nearFieldScale"]) + ", nearFieldHipBias: " + float3(w["nearFieldHipBias"])
            + ",\n"
            "                hipRotationDegrees: " + float3(w["hipRotationDegrees"]) + ", cycleTravelMeters: "
            + f(w["cycleTravelMeters"]) + ", displayLabel: \"" + w["label"] + "\", muzzleFx: \"" + w["muzzleFx"] + "\",\n"
            "                recoilPitchDegrees: " + f(w["combat"]["recoilPitchDegrees"]) + ", recoilYawHalfDegrees: "
            + f(w["combat"]["recoilYawHalfDegrees"]) + ",\n"
            "                equipTicks: " + w["combat"]["equipTicks"] + ", fireIntervalTicks: "
            + w["combat"]["fireIntervalTicks"] + ", reloadTicks: " + w["combat"]["reloadTicks"] + ", fuseTicks: "
            + w["combat"]["fuseTicks"] + ", adsSeconds: " + f(w["adsSeconds"]) + ",\n"
            "                handlingStyle: WeaponHandlingStyle." + w["handlingStyle"] + ", adsFovDegrees: " + f(w["adsFovDegrees"])
            + ", muzzleFlashScale: " + f(w["muzzleFlashScale"]) + ", muzzleFlashSideJets: " + b(w["muzzleFlashSideJets"])
            + view_pose_arg(w["viewPose"]) + ")")
    return (HEADER + "#nullable enable\nusing Shooter.Contracts;\nusing Shooter.Presentation.Audio;\n"
            "using Shooter.Presentation.Hud;\n\nnamespace Shooter.Presentation.View\n{\n"
            "    public static partial class WeaponVisualProfiles\n    {\n"
            "        private static WeaponVisualProfile[] CreateGeneratedProfiles() => new[]\n        {\n"
            + ",\n".join(rows) + "\n        };\n    }\n}\n")


def sight_id(name: str) -> str:
    return "new DefinitionId(\"sights/" + name + "\")"


def render_sight_rows(weapons, row_type) -> str:
    rows = []
    for w in weapons:
        if w["sights"] is None:
            continue
        sight = w["sights"]
        rows.append("            // " + w["source"] + "\n"
                    "            new " + row_type + "(new DefinitionId(\"" + w["id"] + "\"), \"" + sight["kind"] + "\", "
                    + sight_id(sight["default"]) + ",\n"
                    "                new[] { " + ", ".join(sight_id(n) for n in sight["allowed"]) + " })")
    return ",\n".join(rows)


def render_sights(weapons) -> str:
    return (HEADER + "#nullable enable\nusing Shooter.Contracts;\n\nnamespace Shooter.Simulation.Combat\n{\n"
            "    public static partial class SightCatalog\n    {\n"
            "        private static WeaponSightOptions[] CreateGeneratedOptions() => new[]\n        {\n"
            + render_sight_rows(weapons, "WeaponSightOptions") + "\n        };\n    }\n}\n")


def render_sight_choices(weapons) -> str:
    return (HEADER + "#nullable enable\nusing Shooter.Contracts;\n\nnamespace Shooter.Presentation.View\n{\n"
            "    public static partial class WeaponSightChoices\n    {\n"
            "        private static WeaponSightChoice[] CreateGeneratedChoices() => new[]\n        {\n"
            + render_sight_rows(weapons, "WeaponSightChoice") + "\n        };\n    }\n}\n")


def csharp_string(value: str) -> str:
    return '"' + value.replace("\\", "\\\\").replace('"', '\\"') + '"'


def render_sockets(sockets) -> str:
    text = "new WeaponSockets(" + ", ".join(name + ": " + float3(sockets[name]) for name in SOCKET_REQUIRED)
    if "shoulder" in sockets:
        text += ", shoulder: " + float3(sockets["shoulder"])
    return text + ")"


def load_mounts(root: Path) -> dict:
    """ADR-160: Content/Sights/mounts.json, the eye of every mounted sight on every mount kind and whether it has a mesh."""
    path = root / MOUNTS
    where = str(MOUNTS)
    if not path.is_file():
        raise DefinitionError(where + ": not found")
    raw = path.read_bytes()
    if b"\r" in raw:
        raise DefinitionError(where + ": expected LF line endings")
    doc = parse(raw.decode("utf-8"), where)
    keys(doc, where, ["schemaId", "sights", "kinds"])
    if doc["schemaId"] != MOUNTS_SCHEMA_ID:
        raise DefinitionError(where + ".schemaId: expected " + MOUNTS_SCHEMA_ID)
    if doc["sights"] != SIGHT_ORDER:
        raise DefinitionError(where + ".sights: expected " + ", ".join(SIGHT_ORDER))
    if not isinstance(doc["kinds"], dict) or set(doc["kinds"]) != MOUNT_KINDS:
        raise DefinitionError(where + ".kinds: expected exactly " + ", ".join(sorted(MOUNT_KINDS)))
    kinds = {}
    for kind, rows in doc["kinds"].items():
        keys(rows, where + ".kinds." + kind, SIGHT_ORDER)
        kinds[kind] = {}
        for sight in SIGHT_ORDER:
            row_where = where + ".kinds." + kind + "." + sight
            keys(rows[sight], row_where, ["eye", "mesh"])
            kinds[kind][sight] = {"eye": vector(rows[sight]["eye"], row_where + ".eye", 2), "mesh": boolean(rows[sight]["mesh"], row_where + ".mesh")}
    return kinds


def render_mounts(mounts) -> str:
    rows = []
    for kind in mounts:
        for sight in SIGHT_ORDER:
            row = mounts[kind][sight]
            rows.append("            [\"" + kind + "/" + sight + "\"] = (" + float3(row["eye"]) + ", " + b(row["mesh"]) + ")")
    return (HEADER + "#nullable enable\nusing System.Collections.Generic;\nusing Shooter.Contracts;\n\n"
            "namespace Shooter.Generation.Environment\n{\n    public static partial class WeaponSightMounts\n    {\n"
            "        private static readonly string[] GeneratedSights = { " + ", ".join('"' + n + '"' for n in SIGHT_ORDER) + " };\n"
            "        private static readonly string[] GeneratedKinds = { " + ", ".join('"' + k + '"' for k in mounts) + " };\n\n"
            "        private static Dictionary<string, (Float3 eye, bool mesh)> CreateGeneratedRows() => new Dictionary<string, (Float3 eye, bool mesh)>\n        {\n"
            + ",\n".join(rows) + "\n        };\n    }\n}\n")


def render_meshes(weapons, sights=()) -> str:
    # ADR-160: a key a licensed model draws (ADR-152/153) is flagged so the weapon package carries no generated mesh for it.
    licensed_sights = {name for sight in sights for name in sight["sights"]}
    rows, seen = [], set()
    for w in weapons:
        if w["meshKey"] in seen:
            continue
        seen.add(w["meshKey"])
        if w["recipeSource"] is None:
            rows.append("            // " + w["source"] + "\n"
                        "            WeaponMeshSource.Prop(\"" + w["meshKey"] + "\""
                        + (", licensedModel: true" if w["licensedProp"] is not None else "") + ")")
        else:
            rows.append("            // " + w["source"] + "\n"
                        "            WeaponMeshSource.FromRecipe(\"" + w["meshKey"] + "\",\n"
                        "                " + csharp_string(w["recipeSource"]) + ",\n"
                        "                " + render_sockets(w["sockets"])
                        + (", licensedModel: true" if w["licensedProp"] is not None else "") + ")")
    # ADR-107: one mesh set per (sight, archetype) any gun allows; AK irons are part of the body.
    for w in weapons:
        if w["sights"] is None:
            continue
        kind = w["sights"]["kind"]
        for name in w["sights"]["allowed"]:
            key = "sight-" + name + "-" + kind
            if (kind == "ak" and name == "irons") or key in seen:
                continue
            seen.add(key)
            rows.append("            // ADR-107 " + name + " on the " + kind + " rail (" + w["source"] + ")\n"
                        "            WeaponMeshSource.MountedSight(\"" + name + "\", \"" + kind + "\""
                        + (", licensedModel: true" if name in licensed_sights else "") + ")")
    return (HEADER + "#nullable enable\nusing Shooter.Contracts;\n\nnamespace Shooter.Generation.Environment\n{\n"
            "    public static partial class WeaponMeshCatalog\n    {\n"
            "        private static WeaponMeshSource[] CreateGeneratedSources() => new[]\n        {\n"
            + ",\n".join(rows) + "\n        };\n    }\n}\n")


FAMILY_RANK = {"PrimaryGun": 0, "Sidearm": 1, "Melee": 2, "Throwable": 3}
# Generic glyphs shared by the legacy test guns; the review gallery shows the named guns, knife and grenade.
GENERIC_GLYPHS = {"Rifle", "Carbine", "Pistol"}


def glyph_rows(weapons) -> list:
    """One row per kill-feed glyph: the first weapon (by order) that uses it names the icon and silhouette."""
    rows, seen = [], {}
    for w in weapons:
        g = w["glyph"]
        if g in seen:
            first = seen[g]
            if first["silhouette"] != w["silhouette"]:
                raise DefinitionError(w["source"] + ": glyph " + g + " already uses silhouette " + first["silhouette"])
            continue
        seen[g] = w
        rows.append(w)
    return rows


def render_glyphs(weapons) -> str:
    rows = glyph_rows(weapons)
    icons = "".join("            KillFeedWeapon." + w["glyph"] + " => \"weapon." + w["meshKey"] + "\",\n" for w in rows)
    shapes = "".join("            KillFeedWeapon." + w["glyph"] + " => KillFeedSilhouette." + w["silhouette"] + ",\n" for w in rows)
    gallery = [w for w in sorted(rows, key=lambda w: (FAMILY_RANK[w["family"]], w["order"])) if w["glyph"] not in GENERIC_GLYPHS]
    return (HEADER + "#nullable enable\n\nnamespace Shooter.Presentation.Hud\n{\n"
            "    /// <summary>Analytic fallback shape class for a kill-feed glyph when its mesh-traced icon is unavailable.</summary>\n"
            "    public enum KillFeedSilhouette : byte\n    {\n"
            + ",\n".join("        " + name for name in SILHOUETTES) + "\n    }\n\n"
            "    /// <summary>Per-glyph kill-feed data generated from Content/Weapons (T195): no per-gun switch edits.</summary>\n"
            "    public static class KillFeedGlyphs\n    {\n"
            "        /// <summary>ADR-085 atlas name of the mesh-traced silhouette.</summary>\n"
            "        public static string IconName(KillFeedWeapon weapon) => weapon switch\n        {\n"
            + icons + "            _ => \"weapon.rifle\"\n        };\n\n"
            "        public static KillFeedSilhouette Silhouette(KillFeedWeapon weapon) => weapon switch\n        {\n"
            + shapes + "            _ => KillFeedSilhouette.Rifle\n        };\n\n"
            "        /// <summary>Named guns, then knife and grenade, for the HUD review gallery.</summary>\n"
            "        public static readonly KillFeedWeapon[] Gallery =\n        {\n"
            + ",\n".join("            KillFeedWeapon." + w["glyph"] for w in gallery) + "\n        };\n    }\n}\n")


def render_shot_voices(weapons) -> str:
    voices, derived, seen = [], [], set()
    for w in weapons:
        if w["family"] not in GUN_FAMILIES or w["shotVoice"] in seen:
            continue
        seen.add(w["shotVoice"])
        voices.append(w)
        if w["shotDerive"] is not None:
            derived.append(w)
    cases = "".join("                case SynthVoiceKind." + w["shotVoice"] + ":\n" for w in voices)
    derive_rows = "".join(
        "                SynthVoiceKind." + w["shotVoice"] + " => (SynthVoiceKind." + w["shotDerive"]["from"] + ", "
        + f(w["shotDerive"]["pitch"]) + ", " + f(w["shotDerive"]["gain"]) + "),\n" for w in derived)
    return (HEADER + "#nullable enable\n\nnamespace Shooter.Presentation.Audio\n{\n"
            "    /// <summary>Gun-report voices generated from Content/Weapons (T195): no per-gun mixer or baker edits.</summary>\n"
            "    public static class WeaponShotVoices\n    {\n"
            "        /// <summary>Every primary/sidearm report voice named by a weapon definition.</summary>\n"
            "        public static bool IsWeaponShot(SynthVoiceKind kind)\n        {\n"
            "            switch (kind)\n            {\n" + cases
            + "                    return true;\n                default:\n                    return false;\n            }\n        }\n\n"
            "        /// <summary>Interim derivation of a named report (audio.derive): source take, varispeed and gain.</summary>\n"
            "        public static bool TryGetDerivation(SynthVoiceKind kind, out SynthVoiceKind source, out float pitch, out float gain)\n"
            "        {\n            (source, pitch, gain) = kind switch\n            {\n" + derive_rows
            + "                _ => (default(SynthVoiceKind), 1f, 1f)\n            };\n"
            "            return source != default(SynthVoiceKind);\n        }\n    }\n}\n")


def nullable(text):
    return "null" if text is None else csharp_string(text)


def render_licensed(weapons) -> str:
    rows = []
    for w in weapons:
        lv = w["licensedView"]
        if lv is None:
            continue
        clips = ", ".join(nullable(lv["clips"].get(role)) for role in LICENSED_CLIP_ROLES)
        fr = lv["framing"]
        slots = ",\n".join(
            "                    new LicensedSlotTextures(" + csharp_string(s["slot"]) + ", " + csharp_string(s["albedo"]) + ", "
            + nullable(s["normal"]) + ", " + nullable(s["mask"]) + ", " + f(s["metallic"]) + ", " + f(s["smoothness"]) + ")"
            for s in lv["slots"])
        extra = []
        if lv["alternateFire"] is not None:
            extra.append("alternateFire: " + csharp_string(lv["alternateFire"]))
        if "spareMagazine" in lv["bones"]:
            extra.append("spareMagazineBone: " + csharp_string(lv["bones"]["spareMagazine"]))
        if fr["actionOffset"] is not None:
            extra.append("actionOffset: " + float3(fr["actionOffset"]))
        if fr["supportOffsetAtAds"] is not None:
            extra.append("supportOffsetAtAds: " + float3(fr["supportOffsetAtAds"]))
        if fr["hideTriggerArmAtAds"]:
            extra.append("hidesTriggerArmAtAds: true")
        if lv["sight"] is not None:
            s = lv["sight"]
            extra.append("sight: new LicensedSightLine(" + float3(s["rear"]) + ", " + float3(s["front"]) + ", "
                         + f(s["eyeReliefMeters"]) + ")")
        if lv["rail"] is not None:
            extra.append("rail: " + float3(lv["rail"]))
        if lv["fold"] is not None:
            extra.append("foldMin: " + float3(lv["fold"]["min"]) + ", foldMax: " + float3(lv["fold"]["max"]))
        gun = lv.get("gun")
        if gun is not None:
            rotation = gun["rotationDegrees"] or [Literal("0"), Literal("0"), Literal("0")]
            extra.append("gun: new LicensedGunMount(" + csharp_string(w["meshKey"]) + ", origin: " + float3(gun["origin"]) + ", scale: "
                         + f(gun["scale"]) + ", rotationDegrees: " + float3(rotation)
                         + (", cycleBone: " + csharp_string(gun["cycleBone"]) if gun["cycleBone"] is not None else "") + ")")
        slot_block = ("new[]\n                {\n" + slots + "\n                }") if slots else "System.Array.Empty<LicensedSlotTextures>()"
        rows.append(
            "            // " + w["source"] + "\n"
            "            new LicensedViewDefinition(new DefinitionId(\"" + w["id"] + "\"), " + csharp_string(lv["resource"]) + ", "
            + csharp_string(lv["model"]) + ", " + csharp_string(lv["clipFolder"]) + ", LicensedArmRig." + lv["armRig"] + ",\n"
            "                " + csharp_string(lv["bones"]["camera"]) + ", " + csharp_string(lv["bones"]["weapon"]) + ", "
            + csharp_string(lv["bones"]["magazine"]) + ",\n"
            "                new string?[] { " + clips + " },\n"
            "                " + slot_block + ",\n"
            "                hipOffset: " + float3(fr["hipOffset"]) + ", hipEulerDegrees: " + float3(fr["hipEulerDegrees"])
            + ", modelFovDegrees: " + f(fr["modelFovDegrees"]) + ", upperArmFrom: " + f(fr["upperArmFrom"])
            + "".join(",\n                " + e for e in extra) + ")")
    return (HEADER + "#nullable enable\nusing Shooter.Contracts;\n\nnamespace Shooter.Presentation.View\n{\n"
            "    public static partial class LicensedViewDefinitions\n    {\n"
            "        private static LicensedViewDefinition[] CreateGeneratedDefinitions() => new LicensedViewDefinition[]\n        {\n"
            + ",\n".join(rows) + ("\n" if rows else "") + "        };\n    }\n}\n")


def render_skins(weapons, skins) -> str:
    rows = []
    for skin_id in sorted(skins):
        skin = skins[skin_id]
        slots = ",\n".join(
            "                    new WeaponSkinSlot(" + str(s["slot"]) + ", " + csharp_string(s["textures"]) + ", tileMeters: "
            + f(s["tileMeters"]) + ", tint: " + float3(s["tint"]) + ", smoothness: " + f(s["smoothness"]) + ", bumpScale: "
            + f(s["bumpScale"]) + ")" for s in skin["slots"])
        rows.append("            // " + skin["source"] + "\n"
                    "            new WeaponSkinDefinition(" + csharp_string(skin_id) + ", new[]\n                {\n" + slots
                    + "\n                })")
    worn, seen = [], set()
    for w in weapons:
        if w["skin"] is not None and w["meshKey"] not in seen:
            seen.add(w["meshKey"])
            worn.append("            // " + w["source"] + "\n            (" + csharp_string(w["meshKey"]) + ", " + csharp_string(w["skin"]) + ")")
    return (HEADER + "#nullable enable\nusing Shooter.Contracts;\n\nnamespace Shooter.Presentation.View\n{\n"
            "    public static partial class WeaponSkins\n    {\n"
            "        private static WeaponSkinDefinition[] CreateGeneratedSkins() => new WeaponSkinDefinition[]\n        {\n"
            + ",\n".join(rows) + ("\n" if rows else "") + "        };\n\n"
            "        private static (string meshKey, string skin)[] CreateGeneratedMeshSkins() => new (string meshKey, string skin)[]\n"
            "        {\n" + ",\n".join(worn) + ("\n" if worn else "") + "        };\n    }\n}\n")


def render_finish(finish) -> str:
    return "finish: new[]\n                {\n" + ",\n".join(
        "                    new LicensedFinish(" + csharp_string(e["material"]) + ", "
        + ("new Float3(" + ", ".join(f(c) for c in e["tint"]) + ")" if e["tint"] is not None else "null") + ", "
        + (f(e["metallic"]) if e["metallic"] is not None else "null") + ", "
        + (f(e["smoothness"]) if e["smoothness"] is not None else "null") + ")"
        for e in finish) + "\n                }"


def render_part(part) -> str:
    if "nodes" in part and "box" in part:
        text = ("LicensedPartSelector.NodesAndBox(" + float3(part["box"]["min"]) + ", " + float3(part["box"]["max"]) + ", "
                + ", ".join(csharp_string(n) for n in part["nodes"]) + ")")
    elif "nodes" in part:
        text = "LicensedPartSelector.Nodes(" + ", ".join(csharp_string(n) for n in part["nodes"]) + ")"
    else:
        text = "LicensedPartSelector.Box(" + float3(part["box"]["min"]) + ", " + float3(part["box"]["max"]) + ")"
    if "move" in part:
        text += ".Moved(" + float3(part["move"]["from"]) + ", " + float3(part["move"]["to"]) + ", " + float3(part["move"]["rotationDegrees"]) + ")"
    return text


def render_licensed_sight_rows(sights) -> list:
    rows = []
    for d in sights:
        extra = [render_finish(d["finish"])] if d["finish"] else []
        if d["hide"] is not None:
            extra.append("hide: " + render_part(d["hide"]))
        rows.append("            // " + d["source"] + "\n"
                    "            new LicensedSightDefinition(" + csharp_string(d["id"]) + ", new[] { "
                    + ", ".join(csharp_string(n) for n in d["sights"]) + " }, " + float3(d["eye"]) + ",\n"
                    "                new LicensedPropDefinition(" + csharp_string("sight-" + d["id"]) + ", " + csharp_string(d["resource"]) + ", "
                    + csharp_string(d["model"]) + ",\n                origin: " + float3(d["origin"]) + ", scale: " + f(d["scale"])
                    + ", rotationDegrees: " + float3(d["rotationDegrees"]) + "".join(",\n                " + e for e in extra) + "))")
    return rows


def render_props(weapons, sights=()) -> str:
    rows, seen = [], set()
    sight_rows = render_licensed_sight_rows(sights)
    for w in weapons:
        lp = w["licensedProp"]
        if lp is None or w["meshKey"] in seen:
            continue
        seen.add(w["meshKey"])
        extra = []
        if lp["fromView"]:
            extra.append("fromView: new DefinitionId(\"" + (lp["fromViewOf"] or w["id"]) + "\")")
        for key in ("support", "sightEye", "rail"):
            if lp[key] is not None:
                extra.append(key + ": " + float3(lp[key]))
        if lp["slots"]:
            extra.append("slots: new[]\n                {\n" + ",\n".join(
                "                    new LicensedSlotTextures(" + csharp_string(t["slot"]) + ", " + csharp_string(t["albedo"]) + ", "
                + nullable(t["normal"]) + ", " + nullable(t["mask"]) + ", " + f(t["metallic"]) + ", " + f(t["smoothness"]) + ")"
                for t in lp["slots"]) + "\n                }")
        if lp["finish"]:
            extra.append(render_finish(lp["finish"]))
        for key in ("magazine", "cycle", "hide"):
            if lp[key] is not None:
                extra.append(key + ": " + render_part(lp[key]))
        rows.append("            // " + w["source"] + "\n"
                    "            new LicensedPropDefinition(" + csharp_string(w["meshKey"]) + ", " + nullable(lp["resource"]) + ", "
                    + nullable(lp["model"]) + ",\n                origin: " + float3(lp["origin"]) + ", scale: " + f(lp["scale"])
                    + ", rotationDegrees: " + float3(lp["rotationDegrees"]) + "".join(",\n                " + e for e in extra) + ")")
    return (HEADER + "#nullable enable\nusing Shooter.Contracts;\n\nnamespace Shooter.Presentation.View\n{\n"
            "    public static partial class LicensedProps\n    {\n"
            "        private static LicensedPropDefinition[] CreateGeneratedProps() => new LicensedPropDefinition[]\n        {\n"
            + ",\n".join(rows) + ("\n" if rows else "") + "        };\n    }\n\n"
            "    public static partial class LicensedSights\n    {\n"
            "        private static LicensedSightDefinition[] CreateGeneratedSights() => new LicensedSightDefinition[]\n        {\n"
            + ",\n".join(sight_rows) + ("\n" if sight_rows else "") + "        };\n    }\n}\n")


def meta_for(relative: Path) -> str:
    guid = hashlib.md5(("shooter.weapon-catalog:" + relative.as_posix()).encode("ascii")).hexdigest()
    return META_TEMPLATE.format(guid=guid)


def outputs(root: Path) -> dict:
    weapons = load(root)
    result = {}
    for relative, text in ((CATALOG_OUT, render_catalog(weapons)), (PROFILES_OUT, render_profiles(weapons)),
                           (MESHES_OUT, render_meshes(weapons, load_sights(root))), (MOUNTS_OUT, render_mounts(load_mounts(root))), (SIGHTS_OUT, render_sights(weapons)),
                           (SIGHT_CHOICES_OUT, render_sight_choices(weapons)), (GLYPHS_OUT, render_glyphs(weapons)),
                           (SHOT_VOICES_OUT, render_shot_voices(weapons)), (LICENSED_OUT, render_licensed(weapons)),
                           (SKINS_OUT, render_skins(weapons, load_skins(root))), (PROPS_OUT, render_props(weapons, load_sights(root)))):
        result[relative] = text
        result[Path(str(relative) + ".meta")] = meta_for(relative)
    return result


def run(root: Path, check: bool) -> list:
    """Returns the stale paths (check) or the written paths (write)."""
    changed = []
    for relative, text in outputs(root).items():
        target = root / relative
        current = target.read_bytes().decode("utf-8") if target.is_file() else None
        if current == text:
            continue
        changed.append(relative.as_posix())
        if not check:
            target.write_bytes(text.encode("utf-8"))
    return changed


def main(argv) -> int:
    check = "--check" in argv[1:]
    unknown = [a for a in argv[1:] if a != "--check"]
    if unknown:
        print("usage: python Tools/generate_weapon_catalog.py [--check]", file=sys.stderr)
        return 2
    try:
        changed = run(ROOT, check)
    except DefinitionError as error:
        print("weapon definitions invalid: " + str(error), file=sys.stderr)
        return 1
    if check:
        if changed:
            print("generated weapon catalogs are stale; run python Tools/generate_weapon_catalog.py:", file=sys.stderr)
            for path in changed:
                print("  " + path, file=sys.stderr)
            return 1
        print("weapon catalogs up to date")
        return 0
    print("wrote " + str(len(changed)) + " file(s)" + ("".join("\n  " + p for p in changed)))
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv))
