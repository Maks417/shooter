"""Write one weapon's first-person composition into Content/Weapons/<id>.weapon.json (ADR-143, ADR-150).

Sets visual.nearFieldHipBias, visual.hipRotationDegrees and the optional visual.viewPose block by a text edit, so the
rest of the file (number spellings, key order) stays byte-identical, then regenerates the weapon catalogs. Used by the
Unity view-pose editor (Shooter > View Pose Editor) and by hand after a pose sweep.

--licensed merges an object into the weapon's visual.licensedView block (ADR-150): its framing, sight, rail and
foldWithMountedSight keys, one level deep (a framing object updates only the framing keys it names). Only that block is
rewritten; the generator then validates the file, and a rejected change leaves it as it was.

usage: python Tools/set_weapon_view_pose.py <weapon> [--hip-bias x,y,z] [--hip-rotation x,y,z]
                                            [--pose '<json object>' | --clear-pose]
                                            [--licensed '<json object>'] [--no-generate]
"""
from __future__ import annotations

import json
import re
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / "Tools"))
import generate_weapon_catalog as catalog  # noqa: E402


def number(value: float) -> str:
    text = ("%.4f" % float(value)).rstrip("0").rstrip(".")
    return "0" if text in ("-0", "") else text


def array(values, indent: str) -> str:
    inner = indent + "  "
    return "[\n" + ",\n".join(inner + number(v) for v in values) + "\n" + indent + "]"


def pose_block(pose: dict, indent: str) -> str:
    lines = []
    inner = indent + "  "
    for key in catalog.VIEW_POSE_KEYS:
        if key not in pose:
            continue
        value = pose[key]
        if isinstance(value, list):
            text = array(value, inner)
        elif isinstance(value, str):
            text = json.dumps(value)
        else:
            text = number(value)
        lines.append(inner + json.dumps(key) + ": " + text)
    return "{\n" + ",\n".join(lines) + "\n" + indent + "}"


def triple(text: str, name: str) -> list:
    parts = [float(p) for p in text.split(",")]
    if len(parts) != 3:
        raise SystemExit(name + ": expected x,y,z")
    return parts


def validate_pose(text: str) -> None:
    """Checks a --pose object with the generator's own parser and rules before the file is touched."""
    catalog.view_pose(json.loads(text, parse_float=catalog.Literal, parse_int=catalog.Literal), "--pose")


LICENSED_EDITABLE = {"framing", "sight", "rail", "foldWithMountedSight"}
LICENSED_BLOCK = re.compile(r'(\n    "licensedView": )(\{.*?\n    \})', re.S)


def rounded(value):
    if isinstance(value, bool) or not isinstance(value, (int, float)):
        return value
    text = number(value)
    return float(text) if "." in text else int(text)


def licensed(text: str, patch: dict) -> str:
    """Merges <patch> into visual.licensedView and rewrites that block (json indent 2, the format it is written in)."""
    unknown = sorted(set(patch) - LICENSED_EDITABLE)
    if unknown:
        raise SystemExit("--licensed: edits " + ", ".join(sorted(LICENSED_EDITABLE)) + ", not " + ", ".join(unknown))
    found = LICENSED_BLOCK.findall(text)
    if len(found) != 1:
        raise SystemExit("expected one visual.licensedView block")
    block = json.loads(found[0][1])
    for key, value in patch.items():
        if isinstance(value, list):
            value = [rounded(v) for v in value]
        elif isinstance(value, dict):
            value = {k: [rounded(x) for x in v] if isinstance(v, list) else rounded(v) for k, v in value.items()}
            if isinstance(block.get(key), dict):
                value = {**block[key], **value}
        block[key] = value
    body = json.dumps(block, indent=2).replace("\n", "\n    ")
    return LICENSED_BLOCK.sub(lambda m: m.group(1) + body, text, count=1)


def edit(text: str, hip_bias=None, hip_rotation=None, pose=None, clear_pose=False, licensed_patch=None) -> str:
    visual = re.search(r'\n  "visual": \{\n', text)
    if not visual:
        raise SystemExit("no visual block")
    for key, values in (("nearFieldHipBias", hip_bias), ("hipRotationDegrees", hip_rotation)):
        if values is None:
            continue
        pattern = re.compile(r'(\n    "' + key + r'": )\[[^\]]*\]')
        if len(pattern.findall(text)) != 1:
            raise SystemExit("expected one visual." + key)
        text = pattern.sub(lambda m: m.group(1) + array(values, "    "), text)
    if pose is not None or clear_pose:
        text = re.sub(r',\n    "viewPose": \{.*?\n    \}', "", text, flags=re.S)
    if pose:
        anchor = re.compile(r'(\n    "hipRotationDegrees": \[[^\]]*\])')
        text = anchor.sub(lambda m: m.group(1) + ',\n    "viewPose": ' + pose_block(pose, "    "), text, count=1)
    if licensed_patch:
        text = licensed(text, licensed_patch)
    return text


def main(argv) -> int:
    args = argv[1:]
    if not args or args[0].startswith("-"):
        print(__doc__, file=sys.stderr)
        return 2
    weapon, options = args[0], args[1:]
    hip_bias = hip_rotation = pose = licensed_patch = None
    clear_pose = generate = False
    generate = True
    i = 0
    while i < len(options):
        name = options[i]
        if name == "--clear-pose":
            clear_pose = True
            i += 1
            continue
        if name == "--no-generate":
            generate = False
            i += 1
            continue
        if i + 1 >= len(options):
            raise SystemExit(name + ": missing value")
        value = options[i + 1]
        if name == "--hip-bias":
            hip_bias = triple(value, name)
        elif name == "--hip-rotation":
            hip_rotation = triple(value, name)
        elif name == "--licensed":
            licensed_patch = json.loads(value)
            if not isinstance(licensed_patch, dict):
                raise SystemExit("--licensed: expected a JSON object")
        elif name == "--pose":
            pose = json.loads(value)
            validate_pose(value)
        else:
            raise SystemExit("unknown option " + name)
        i += 2
    path = ROOT / catalog.DEFINITIONS / (weapon + ".weapon.json")
    if not path.is_file():
        raise SystemExit("no weapon definition " + str(path))
    before = path.read_text(encoding="utf-8")
    after = edit(before, hip_bias, hip_rotation, pose, clear_pose, licensed_patch)
    json.loads(after)
    if after != before:
        path.write_text(after, encoding="utf-8", newline="\n")
        if licensed_patch:
            # The generator owns the block's rules (named files exist, a rail only with mounted sights, ...): a rejected
            # change is put back before anything is regenerated.
            try:
                catalog.load(ROOT)
            except catalog.DefinitionError as error:
                path.write_text(before, encoding="utf-8", newline="\n")
                print("rejected, file unchanged: " + str(error), file=sys.stderr)
                return 1
        print("updated " + str(path.relative_to(ROOT)).replace("\\", "/"))
    if generate:
        return subprocess.call([sys.executable, str(ROOT / "Tools" / "generate_weapon_catalog.py")], cwd=ROOT)
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv))
