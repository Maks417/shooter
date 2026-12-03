"""Regression tests for Tools/set_weapon_view_pose.py (ADR-143). Run: python Tools/test_set_weapon_view_pose.py"""
import json
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import set_weapon_view_pose as tool  # noqa: E402

SOURCE = """{
  "id": "weapons/x",
  "visual": {
    "nearFieldScale": 1.12,
    "nearFieldHipBias": [
      0.08,
      -0.01,
      -0.1
    ],
    "hipRotationDegrees": [
      0,
      -12,
      -5
    ],
    "optic": "Irons"
  },
  "audio": {
    "pitch": 0.90
  }
}
"""


def check(condition, message):
    if not condition:
        raise AssertionError(message)


def main() -> int:
    pose = {"supportWrap": "Over", "supportRollDegrees": 135, "supportShoulder": [-0.2, -0.38, 0.05]}
    out = tool.edit(SOURCE, [0.1, -0.02, -0.08], [0, -10, -15], pose)
    doc = json.loads(out)
    check(doc["visual"]["nearFieldHipBias"] == [0.1, -0.02, -0.08], "hip bias")
    check(doc["visual"]["hipRotationDegrees"] == [0, -10, -15], "hip rotation")
    check(doc["visual"]["viewPose"] == pose, "pose written")
    check(list(doc["visual"])[3] == "viewPose", "pose follows hipRotationDegrees")
    check('"pitch": 0.90' in out, "untouched numbers keep their spelling")
    again = tool.edit(out, pose={"supportLeanDegrees": 20})
    check(json.loads(again)["visual"]["viewPose"] == {"supportLeanDegrees": 20}, "pose replaced, not duplicated")
    check(again.count('"viewPose"') == 1, "single pose block")
    cleared = tool.edit(again, clear_pose=True)
    check("viewPose" not in cleared, "pose cleared")
    check(tool.edit(SOURCE) == SOURCE, "no-op keeps bytes")
    check(tool.number(-0.0) == "0" and tool.number(0.12345) == "0.1235" and tool.number(15) == "15", "number spelling")
    tool.validate_pose('{"supportWrap": "Over", "supportRollDegrees": 145, "supportSlideMeters": -0.07, "supportShoulder": [-0.3, -0.4, 0]}')
    try:
        tool.validate_pose('{"supportRollDegrees": 200}')
        raise AssertionError("out-of-range roll accepted")
    except tool.catalog.DefinitionError:
        pass
    try:
        tool.catalog.view_pose({"supportWrap": "Sideways"}, "t")
        raise AssertionError("bad wrap accepted")
    except tool.catalog.DefinitionError:
        pass
    # ADR-150: the licensed pack block is merged one level deep and only that block is rewritten.
    for weapon in ("ak47", "m4a1", "g17", "knife"):
        real = (tool.ROOT / tool.catalog.DEFINITIONS / (weapon + ".weapon.json")).read_text(encoding="utf-8")
        check(tool.edit(real, licensed_patch={"framing": {}}) == real, weapon + ": a no-op licensed merge keeps bytes")
    real = (tool.ROOT / tool.catalog.DEFINITIONS / "m4a1.weapon.json").read_text(encoding="utf-8")
    out = tool.edit(real, licensed_patch={"framing": {"modelFovDegrees": 60.0, "hipOffset": [0.1, -0.051234, 0.0]},
                                          "sight": {"eyeReliefMeters": 0.1}, "rail": [0.0, 0.05, 0.031]})
    lv = json.loads(out)["visual"]["licensedView"]
    check(lv["framing"]["modelFovDegrees"] == 60 and lv["framing"]["hipOffset"] == [0.1, -0.0512, 0], "framing merged and rounded")
    check(lv["framing"]["hideTriggerArmAtAds"] is True and lv["framing"]["upperArmFrom"] == 0.85, "unnamed framing keys kept")
    check(lv["sight"]["eyeReliefMeters"] == 0.1 and lv["sight"]["front"] == [-0.0034, 0.087, 0.345], "sight merged")
    check(lv["rail"] == [0, 0.05, 0.031], "rail replaced")
    head = real.split('"licensedView"')[0]
    check(out.startswith(head) and out.endswith(real.split('"audio"')[1]), "text outside the block is untouched")
    try:
        tool.edit(real, licensed_patch={"resource": "WeaponArt/x"})
        raise AssertionError("resource edit accepted")
    except SystemExit:
        pass
    print("set_weapon_view_pose tests passed")
    return 0


if __name__ == "__main__":
    sys.exit(main())
