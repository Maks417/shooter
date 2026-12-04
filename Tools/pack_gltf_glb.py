#!/usr/bin/env python3
"""ADR-156: repack a .gltf with external buffers and images into one .glb, byte for byte.

The licensed art importer reads only binary glTF. Poly Haven ships .gltf + .bin + .jpg; this writes one .glb whose
binary chunk is the source buffers followed by the source image files, unchanged, each padded to four bytes. The JSON
is the source JSON with buffer and image URIs replaced by buffer views. Output is deterministic.

    python Tools/pack_gltf_glb.py <source.gltf> <output.glb> [--max-texture <pixels>]

With --max-texture (needs Pillow), an image larger than that on either side is scaled down to it (Lanczos) and
written as JPEG quality 92, or as PNG when it has an alpha channel; smaller images stay byte for byte. That is a
change to the source art, so the pack's notes in Tools/art-sources.json must say so.
"""
import io
import json
import os
import struct
import sys

MIME = {".jpg": "image/jpeg", ".jpeg": "image/jpeg", ".png": "image/png"}


def pack(source: str, output: str, max_texture: int = 0) -> None:
    root = os.path.dirname(os.path.abspath(source))
    with open(source, encoding="utf-8") as handle:
        doc = json.load(handle)

    def read(uri: str) -> bytes:
        if uri.startswith("data:") or "://" in uri or ".." in uri.replace("\\", "/").split("/"):
            raise SystemExit("unsupported uri: " + uri[:60])
        with open(os.path.join(root, uri), "rb") as handle:
            return handle.read()

    blob = bytearray()

    def append(data: bytes) -> int:
        while len(blob) % 4:
            blob.append(0)
        offset = len(blob)
        blob.extend(data)
        return offset

    bases = [append(read(buffer["uri"])) for buffer in doc["buffers"]]
    for view in doc.get("bufferViews", []):
        view["byteOffset"] = view.get("byteOffset", 0) + bases[view["buffer"]]
        view["buffer"] = 0
    for image in doc.get("images", []):
        uri = image.pop("uri")
        data = read(uri)
        mime = MIME[os.path.splitext(uri)[1].lower()]
        if max_texture:
            data, mime = shrink(data, mime, max_texture)
        doc["bufferViews"].append({"buffer": 0, "byteOffset": append(data), "byteLength": len(data)})
        image["bufferView"] = len(doc["bufferViews"]) - 1
        image["mimeType"] = mime
    while len(blob) % 4:
        blob.append(0)
    doc["buffers"] = [{"byteLength": len(blob)}]

    text = json.dumps(doc, separators=(",", ":"), ensure_ascii=False).encode("utf-8")
    text += b" " * (-len(text) % 4)
    total = 12 + 8 + len(text) + 8 + len(blob)
    with open(output, "wb") as handle:
        handle.write(struct.pack("<4sII", b"glTF", 2, total))
        handle.write(struct.pack("<I4s", len(text), b"JSON"))
        handle.write(text)
        handle.write(struct.pack("<I4s", len(blob), b"BIN\0"))
        handle.write(blob)


def shrink(data: bytes, mime: str, limit: int):
    from PIL import Image

    image = Image.open(io.BytesIO(data))
    if max(image.size) <= limit:
        return data, mime
    alpha = image.mode in ("RGBA", "LA", "PA") or "transparency" in image.info
    if alpha and image.convert("RGBA").getchannel("A").getextrema()[0] == 255:
        alpha = False
    scale = limit / max(image.size)
    size = (max(1, round(image.size[0] * scale)), max(1, round(image.size[1] * scale)))
    image = image.convert("RGBA" if alpha else "RGB").resize(size, Image.LANCZOS)
    out = io.BytesIO()
    if alpha:
        image.save(out, "PNG", optimize=True)
        return out.getvalue(), "image/png"
    image.save(out, "JPEG", quality=92, subsampling=0, optimize=True)
    return out.getvalue(), "image/jpeg"


if __name__ == "__main__":
    args = sys.argv[1:]
    limit = 0
    if "--max-texture" in args:
        at = args.index("--max-texture")
        limit = int(args[at + 1])
        del args[at:at + 2]
    if len(args) != 2:
        raise SystemExit(__doc__)
    pack(args[0], args[1], limit)
