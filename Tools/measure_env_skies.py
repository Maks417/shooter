#!/usr/bin/env python3
"""ADR-137: measure the pinned ADR-135 HDRI skies for the map ambient light and fog.

For each sky in the environment-art catalog this reads the hash-pinned Radiance .hdr (lat-long, row 0 = zenith,
image centre = world +Z, U toward +X; the ADR-135 calibration) and records in the catalog:

- ``skyCells``: the upper hemisphere as SKY_BANDS elevation bands x SKY_AZIMUTHS azimuth cells of mean linear RGB,
  band-major from the horizon up, each cell weighted by solid angle. Texel luminance is first clamped to
  SUN_CLAMP x the upper-hemisphere median, so a visible sun disc (already the map's directional light) does not
  enter the ambient twice.
- ``horizonLinear``: mean linear RGB of the clamped 0..HORIZON_DEGREES band, the colour distant fog fades into.
- ``sunFraction``: share of the unclamped horizontal irradiance of the upper hemisphere that arrives within
  SUN_CONE_DEGREES of the brightest texel. Clear skies are high, overcast skies are low.

Values are raw image radiance (before the catalog exposure). Usage:
  python Tools/measure_env_skies.py           # verify the catalog holds the measured values
  python Tools/measure_env_skies.py --write   # deliberately rewrite the measured fields
"""
from __future__ import annotations

import argparse
import hashlib
import json
import math
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
CATALOG = ROOT / "UnityProject/Assets/Shooter/Art/Environment/Resources/EnvArt/env-art.json"
SKY_DIR = ROOT / "UnityProject/Assets/Shooter/Art/Environment/polyhaven/Resources/EnvArt/Sky"
ART_SOURCES = ROOT / "Tools/art-sources.json"

SKY_BANDS = 6
SKY_AZIMUTHS = 16
SUN_CLAMP = 16.0
HORIZON_DEGREES = 6.0
SUN_CONE_DEGREES = 8.0
DIGITS = 5


def read_hdr(path: Path) -> tuple[int, int, list[float]]:
    """Decodes a Radiance RGBE file (new-style RLE scanlines) into a flat linear RGB float list."""
    data = path.read_bytes()
    pos = 0
    header_end = data.index(b"\n\n")
    header = data[:header_end].decode("ascii", "replace").splitlines()
    if not header or not header[0].startswith("#?"):
        raise ValueError(f"{path.name}: not a Radiance file")
    exposure = 1.0
    for line in header:
        if line.startswith("FORMAT=") and line != "FORMAT=32-bit_rle_rgbe":
            raise ValueError(f"{path.name}: unsupported {line}")
        if line.startswith("EXPOSURE="):
            exposure *= float(line.split("=", 1)[1])
    pos = header_end + 2
    eol = data.index(b"\n", pos)
    size = data[pos:eol].decode("ascii").split()
    if len(size) != 4 or size[0] != "-Y" or size[2] != "+X":
        raise ValueError(f"{path.name}: unsupported resolution line {size}")
    height, width = int(size[1]), int(size[3])
    pos = eol + 1
    out = [0.0] * (width * height * 3)
    scan = [bytearray(width) for _ in range(4)]
    for y in range(height):
        if data[pos] != 2 or data[pos + 1] != 2 or ((data[pos + 2] << 8) | data[pos + 3]) != width:
            raise ValueError(f"{path.name}: scanline {y} is not new-style RLE")
        pos += 4
        for channel in range(4):
            row = scan[channel]
            x = 0
            while x < width:
                count = data[pos]
                pos += 1
                if count > 128:
                    count -= 128
                    row[x:x + count] = bytes([data[pos]]) * count
                    pos += 1
                else:
                    row[x:x + count] = data[pos:pos + count]
                    pos += count
                x += count
            if x != width:
                raise ValueError(f"{path.name}: scanline {y} overran")
        r, g, b, e = scan
        base = y * width * 3
        for x in range(width):
            if e[x]:
                f = math.ldexp(1.0, e[x] - 136) / exposure
                out[base + 3 * x] = (r[x] + 0.5) * f
                out[base + 3 * x + 1] = (g[x] + 0.5) * f
                out[base + 3 * x + 2] = (b[x] + 0.5) * f
    return width, height, out


def luminance(r: float, g: float, b: float) -> float:
    return 0.2126 * r + 0.7152 * g + 0.0722 * b


def direction(u: float, elevation_deg: float) -> tuple[float, float, float]:
    """World direction of an image texel (matches EnvironmentArtCatalog.TowardSun)."""
    azimuth = (u - 0.5) * 2.0 * math.pi
    el = math.radians(elevation_deg)
    return (math.sin(azimuth) * math.cos(el), math.sin(el), math.cos(azimuth) * math.cos(el))


def measure(path: Path) -> dict:
    width, height, rgb = read_hdr(path)
    upper_rows = height // 2
    lum = []
    for y in range(upper_rows):
        base = y * width * 3
        for x in range(width):
            i = base + 3 * x
            lum.append(luminance(rgb[i], rgb[i + 1], rgb[i + 2]))
    median = sorted(lum)[len(lum) // 2]
    cap = SUN_CLAMP * median
    peak_index = max(range(len(lum)), key=lum.__getitem__)
    peak_u = ((peak_index % width) + 0.5) / width
    peak_el = 90.0 - 180.0 * ((peak_index // width) + 0.5) / height
    peak_dir = direction(peak_u, peak_el)
    cone = math.cos(math.radians(SUN_CONE_DEGREES))

    cells = [[0.0, 0.0, 0.0, 0.0] for _ in range(SKY_BANDS * SKY_AZIMUTHS)]
    horizon = [0.0, 0.0, 0.0, 0.0]
    irradiance_total = 0.0
    irradiance_sun = 0.0
    band_height = 90.0 / SKY_BANDS
    for y in range(upper_rows):
        el = 90.0 - 180.0 * (y + 0.5) / height
        weight = math.cos(math.radians(el))  # lat-long texel solid angle
        sin_el = math.sin(math.radians(el))
        band = min(SKY_BANDS - 1, int(el / band_height))
        base = y * width * 3
        row_lum = y * width
        for x in range(width):
            i = base + 3 * x
            r, g, b = rgb[i], rgb[i + 1], rgb[i + 2]
            l = lum[row_lum + x]
            irradiance = l * weight * sin_el
            irradiance_total += irradiance
            u = (x + 0.5) / width
            d = direction(u, el)
            if d[0] * peak_dir[0] + d[1] * peak_dir[1] + d[2] * peak_dir[2] >= cone:
                irradiance_sun += irradiance
            if l > cap:
                s = cap / l
                r, g, b = r * s, g * s, b * s
            cell = cells[band * SKY_AZIMUTHS + min(SKY_AZIMUTHS - 1, int(u * SKY_AZIMUTHS))]
            cell[0] += r * weight
            cell[1] += g * weight
            cell[2] += b * weight
            cell[3] += weight
            if el < HORIZON_DEGREES:
                horizon[0] += r * weight
                horizon[1] += g * weight
                horizon[2] += b * weight
                horizon[3] += weight
    flat = []
    for cell in cells:
        flat.extend(round(c / cell[3], DIGITS) for c in cell[:3])
    return {
        "skyCells": flat,
        "horizonLinear": [round(c / horizon[3], DIGITS) for c in horizon[:3]],
        "sunFraction": round(irradiance_sun / irradiance_total, 4),
        "_peak": (round(peak_u, 4), round(peak_el, 2)),
        "_median": median,
    }


def pinned_hashes() -> dict[str, str]:
    sources = json.loads(ART_SOURCES.read_text(encoding="utf-8"))
    return {entry["path"]: entry["sha256"] for entry in sources["files"]}


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--write", action="store_true", help="rewrite the measured fields in the catalog")
    args = parser.parse_args()
    catalog = json.loads(CATALOG.read_text(encoding="utf-8"))
    pins = pinned_hashes()
    errors = []
    for sky in catalog["skies"]:
        path = SKY_DIR / (sky["file"] + ".hdr")
        relative = path.relative_to(ROOT).as_posix()
        digest = hashlib.sha256(path.read_bytes()).hexdigest()
        if pins.get(relative) != digest:
            errors.append(f"{relative}: not the pinned file")
            continue
        measured = measure(path)
        print(f"{sky['preset']}: peak u={measured['_peak'][0]} el={measured['_peak'][1]} median={measured['_median']:.4g} "
              f"sunFraction={measured['sunFraction']} horizon={measured['horizonLinear']}")
        for key in ("skyCells", "horizonLinear", "sunFraction"):
            if args.write:
                sky[key] = measured[key]
            elif sky.get(key) != measured[key]:
                errors.append(f"{sky['preset']}: catalog {key} differs from the measurement (run with --write deliberately)")
    if args.write and not errors:
        CATALOG.write_text(json.dumps(catalog, indent=2) + "\n", encoding="utf-8", newline="\n")
        print(f"Wrote {CATALOG.relative_to(ROOT).as_posix()}")
    for error in errors:
        print("FAIL: " + error, file=sys.stderr)
    if not errors and not args.write:
        print("PASS: catalog sky measurements match the pinned HDRIs")
    return 1 if errors else 0


if __name__ == "__main__":
    sys.exit(main())
