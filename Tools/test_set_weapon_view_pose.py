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
    print("set_weapon_view_pose tests passed")
    return 0


if __name__ == "__main__":
    sys.exit(main())
