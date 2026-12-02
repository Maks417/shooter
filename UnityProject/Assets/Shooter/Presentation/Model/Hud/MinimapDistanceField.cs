#nullable enable
using System;

namespace Shooter.Presentation.Hud
{
    /// <summary>
    /// ADR-132: the minimap's static structures baked once per map into one signed-distance texture (R8, rows bottom-up,
    /// row 0 at the minimum world Z), in the ADR-085 glyph encoding <c>0.5 - distanceTexels / (2 * spread)</c> so the
    /// existing <c>Shooter/UiSdf</c> glyph path draws it with an anti-aliased fill and edge. The HUD then draws the map
    /// as one rotated quad per frame instead of two SDF shapes per box (about 600 immediate draws on a 300-box map).
    /// Boxes are axis-aligned footprints (centre X/Z, size X/Z) in metres; overlapping boxes merge into one outline.
    /// </summary>
    public sealed class MinimapDistanceField
    {
        /// <summary>Texels per metre. The minimap draws about 1.5–2.5 px per metre, so 4 keeps edges sharp at every UI scale.</summary>
        public const float DefaultTexelsPerMeter = 4f;
        /// <summary>Distance spread in texels on each side of an edge (the icon atlas uses 8 at a finer scale).</summary>
        public const int SpreadTexels = 4;
        /// <summary>Upper bound on either side, so a malformed box list cannot allocate an unbounded texture.</summary>
        public const int MaxSide = 2048;

        public int Width { get; }
        public int Height { get; }
        public float MinX { get; }
        public float MinZ { get; }
        public float TexelsPerMeter { get; }
        /// <summary>Row-major R8 distance bytes, row 0 at <see cref="MinZ"/>.</summary>
        public byte[] Pixels { get; }

        private MinimapDistanceField(int width, int height, float minX, float minZ, float texelsPerMeter, byte[] pixels)
        {
            Width = width; Height = height; MinX = minX; MinZ = minZ; TexelsPerMeter = texelsPerMeter; Pixels = pixels;
        }

        public float WidthMeters => Width / TexelsPerMeter;
        public float HeightMeters => Height / TexelsPerMeter;
        public float CenterX => MinX + WidthMeters * .5f;
        public float CenterZ => MinZ + HeightMeters * .5f;

        /// <summary>Encodes a signed distance in texels (negative inside) as one byte.</summary>
        public static byte Encode(float distanceTexels)
        {
            double v = 0.5 - distanceTexels / (2.0 * SpreadTexels);
            return (byte)Math.Round(Math.Max(0.0, Math.Min(1.0, v)) * 255.0);
        }

        /// <summary>
        /// Bakes the union of the footprints. Each box only touches texels within <see cref="SpreadTexels"/> of it, so
        /// the cost is the covered area, not texels × boxes. Returns null when there is no box.
        /// </summary>
        public static MinimapDistanceField? Build(float[] centerX, float[] centerZ, float[] sizeX, float[] sizeZ, float texelsPerMeter = DefaultTexelsPerMeter)
        {
            if (centerX == null || centerZ == null || sizeX == null || sizeZ == null) throw new ArgumentNullException(nameof(centerX));
            int count = centerX.Length;
            if (centerZ.Length != count || sizeX.Length != count || sizeZ.Length != count) throw new ArgumentException("Box arrays differ in length.");
            if (!(texelsPerMeter > 0f) || float.IsInfinity(texelsPerMeter)) throw new ArgumentOutOfRangeException(nameof(texelsPerMeter));
            if (count == 0) return null;
            float minX = float.MaxValue, minZ = float.MaxValue, maxX = float.MinValue, maxZ = float.MinValue;
            for (int i = 0; i < count; i++)
            {
                float hx = Math.Abs(sizeX[i]) * .5f, hz = Math.Abs(sizeZ[i]) * .5f;
                minX = Math.Min(minX, centerX[i] - hx); maxX = Math.Max(maxX, centerX[i] + hx);
                minZ = Math.Min(minZ, centerZ[i] - hz); maxZ = Math.Max(maxZ, centerZ[i] + hz);
            }
            // A border of spread + 1 texels keeps the outer edge's fade inside the texture.
            float border = (SpreadTexels + 1) / texelsPerMeter;
            minX -= border; minZ -= border; maxX += border; maxZ += border;
            int width = (int)Math.Ceiling((maxX - minX) * texelsPerMeter);
            int height = (int)Math.Ceiling((maxZ - minZ) * texelsPerMeter);
            if (width <= 0 || height <= 0 || width > MaxSide || height > MaxSide)
                throw new ArgumentOutOfRangeException(nameof(centerX), "Minimap extent " + width + "x" + height + " texels is outside 1.." + MaxSide + ".");

            var distance = new float[width * height];
            for (int i = 0; i < distance.Length; i++) distance[i] = SpreadTexels + 1;
            for (int b = 0; b < count; b++)
            {
                // Box in texel space.
                float cx = (centerX[b] - minX) * texelsPerMeter, cz = (centerZ[b] - minZ) * texelsPerMeter;
                float hx = Math.Abs(sizeX[b]) * .5f * texelsPerMeter, hz = Math.Abs(sizeZ[b]) * .5f * texelsPerMeter;
                int x0 = Math.Max(0, (int)Math.Floor(cx - hx - SpreadTexels - 1)), x1 = Math.Min(width - 1, (int)Math.Ceiling(cx + hx + SpreadTexels + 1));
                int z0 = Math.Max(0, (int)Math.Floor(cz - hz - SpreadTexels - 1)), z1 = Math.Min(height - 1, (int)Math.Ceiling(cz + hz + SpreadTexels + 1));
                for (int z = z0; z <= z1; z++)
                {
                    float dz = Math.Abs(z + .5f - cz) - hz;
                    int row = z * width;
                    for (int x = x0; x <= x1; x++)
                    {
                        float dx = Math.Abs(x + .5f - cx) - hx;
                        // Exact signed distance to an axis-aligned box.
                        float ox = Math.Max(dx, 0f), oz = Math.Max(dz, 0f);
                        float d = (float)Math.Sqrt(ox * ox + oz * oz) + Math.Min(Math.Max(dx, dz), 0f);
                        if (d < distance[row + x]) distance[row + x] = d;
                    }
                }
            }
            var pixels = new byte[distance.Length];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = Encode(distance[i]);
            return new MinimapDistanceField(width, height, minX, minZ, texelsPerMeter, pixels);
        }

        /// <summary>Decoded signed distance in metres at a world point (tests and diagnostics); outside the texture: the spread.</summary>
        public float DistanceMetersAt(float x, float z)
        {
            int tx = (int)Math.Floor((x - MinX) * TexelsPerMeter), tz = (int)Math.Floor((z - MinZ) * TexelsPerMeter);
            if (tx < 0 || tz < 0 || tx >= Width || tz >= Height) return SpreadTexels / TexelsPerMeter;
            double v = Pixels[tz * Width + tx] / 255.0;
            return (float)((0.5 - v) * 2.0 * SpreadTexels / TexelsPerMeter);
        }
    }
}
