#nullable enable
using System;
using System.Collections.Generic;
using Shooter.Contracts;

namespace Shooter.Generation
{
    /// <summary>
    /// ADR-133 compile-time GPU block compression for packaged material planes. Integer-only, so the bytes are identical
    /// on every runtime and can be golden-tested:
    /// <list type="bullet">
    /// <item><c>bc1-srgb</c>: albedo, opaque (BC1 4-colour blocks, sRGB bytes as stored).</item>
    /// <item><c>bc3-linear</c>: mask in Lit layout (R metallic, G occlusion, B 0, A smoothness); BC4 alpha + BC1 colour.</item>
    /// <item><c>bc5-linear</c>: tangent normal X and Y (two BC4 blocks); the shader rebuilds Z.</item>
    /// </list>
    /// Endpoints are the channel bounding box (diagonal chosen by the colour covariance sign, inset by 1/16), indices
    /// are the nearest palette entry. Mips keep the full chain to 1x1; a level smaller than 4x4 is one edge-replicated
    /// block. The source planes stay the rgba8 reference; tests decode and compare.
    /// </summary>
    public static class BlockCompression
    {
        public const string Bc1Srgb = "bc1-srgb";
        public const string Bc3Linear = "bc3-linear";
        public const string Bc5Linear = "bc5-linear";

        public static bool IsBlockFormat(string format) => format == Bc1Srgb || format == Bc3Linear || format == Bc5Linear;
        public static int BlockBytes(string format) => format == Bc1Srgb ? 8 : format == Bc3Linear || format == Bc5Linear ? 16 :
            throw new ArgumentOutOfRangeException(nameof(format));
        public static long MipByteCount(string format, int width, int height) =>
            (long)((width + 3) / 4) * ((height + 3) / 4) * BlockBytes(format);
        /// <summary>True for a block format whose colour space is linear (sampled without sRGB decode).</summary>
        public static bool IsLinear(string format) => format != Bc1Srgb;

        /// <summary>Compresses a complete rgba8 plane. <paramref name="target"/> bc1-srgb needs an rgba8-srgb source;
        /// bc3-linear and bc5-linear need rgba8-linear. The input layout is used as-is (mask conversion is the caller's).</summary>
        public static MaterialData Compress(MaterialData source, string target)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            string want = target == Bc1Srgb ? "rgba8-srgb" : target == Bc3Linear || target == Bc5Linear ? "rgba8-linear" :
                throw new ArgumentOutOfRangeException(nameof(target));
            if (source.ChannelFormat != want) throw new ArgumentException("Source plane must be " + want + " for " + target + ".", nameof(source));
            var mips = new byte[source.MipBytes.Count][];
            int w = source.Width, h = source.Height;
            var block = new byte[64];
            for (int m = 0; m < mips.Length; m++)
            {
                var src = source.MipBytes[m];
                if (src.Count != w * h * 4) throw new ArgumentException("Mip " + m + " is not a full rgba8 level.", nameof(source));
                int bw = (w + 3) / 4, bh = (h + 3) / 4, size = BlockBytes(target);
                var dst = new byte[bw * bh * size];
                for (int by = 0; by < bh; by++)
                for (int bx = 0; bx < bw; bx++)
                {
                    for (int py = 0; py < 4; py++)
                    for (int px = 0; px < 4; px++)
                    {
                        int sx = Math.Min(w - 1, bx * 4 + px), sy = Math.Min(h - 1, by * 4 + py);
                        int s = (sy * w + sx) * 4, d = (py * 4 + px) * 4;
                        block[d] = src[s]; block[d + 1] = src[s + 1]; block[d + 2] = src[s + 2]; block[d + 3] = src[s + 3];
                    }
                    int at = (by * bw + bx) * size;
                    if (target == Bc1Srgb) EncodeColor(block, dst, at);
                    else if (target == Bc3Linear) { EncodeChannel(block, 3, dst, at); EncodeColor(block, dst, at + 8); }
                    else { EncodeChannel(block, 0, dst, at); EncodeChannel(block, 1, dst, at + 8); }
                }
                mips[m] = dst;
                w = Math.Max(1, w / 2); h = Math.Max(1, h / 2);
            }
            return new MaterialData(source.Width, source.Height, target, mips);
        }

        /// <summary>
        /// The packaged mask (R metallic, G occlusion, B roughness) in URP Lit layout (R metallic, G occlusion, B 0,
        /// A smoothness = 255 - roughness), so the player samples it without converting (ADR-133).
        /// </summary>
        public static MaterialData LitMask(MaterialData mask)
        {
            if (mask == null) throw new ArgumentNullException(nameof(mask));
            if (mask.ChannelFormat != "rgba8-linear") throw new ArgumentException("Mask must be rgba8-linear.", nameof(mask));
            var mips = new byte[mask.MipBytes.Count][];
            for (int m = 0; m < mips.Length; m++)
            {
                var src = mask.MipBytes[m];
                var dst = new byte[src.Count];
                for (int i = 0; i < dst.Length; i += 4)
                {
                    dst[i] = src[i]; dst[i + 1] = src[i + 1]; dst[i + 2] = 0; dst[i + 3] = (byte)(255 - src[i + 2]);
                }
                mips[m] = dst;
            }
            return new MaterialData(mask.Width, mask.Height, "rgba8-linear", mips);
        }

        /// <summary>BC1 colour block from 16 RGBA texels (alpha ignored), always 4-colour mode.</summary>
        public static void EncodeColor(byte[] rgba, byte[] dst, int at)
        {
            int minR = 255, minG = 255, minB = 255, maxR = 0, maxG = 0, maxB = 0, sumR = 0, sumG = 0, sumB = 0;
            for (int i = 0; i < 16; i++)
            {
                int r = rgba[i * 4], g = rgba[i * 4 + 1], b = rgba[i * 4 + 2];
                if (r < minR) minR = r; if (r > maxR) maxR = r;
                if (g < minG) minG = g; if (g > maxG) maxG = g;
                if (b < minB) minB = b; if (b > maxB) maxB = b;
                sumR += r; sumG += g; sumB += b;
            }
            // Choose the bounding-box diagonal that follows the colour trend (covariance signs against green, or red
            // when green is flat), so gradients along any diagonal keep their direction.
            int covRG = 0, covBG = 0, covRB = 0;
            for (int i = 0; i < 16; i++)
            {
                int r = rgba[i * 4] * 16 - sumR, g = rgba[i * 4 + 1] * 16 - sumG, b = rgba[i * 4 + 2] * 16 - sumB;
                covRG += Math.Sign(r * g); covBG += Math.Sign(b * g); covRB += Math.Sign(r * b);
            }
            bool greenFlat = maxG == minG;
            if (greenFlat ? covRB < 0 : covRG < 0) { int t = minR; minR = maxR; maxR = t; }
            if (!greenFlat && covBG < 0) { int t = minB; minB = maxB; maxB = t; }
            // Inset the box by 1/16 of its extent: the 2/3 palette points then sit inside the colour cloud.
            int insetR = (maxR - minR) / 16, insetG = (maxG - minG) / 16, insetB = (maxB - minB) / 16;
            int c0 = Pack565(maxR - insetR, maxG - insetG, maxB - insetB);
            int c1 = Pack565(minR + insetR, minG + insetG, minB + insetB);
            uint indices = 0;
            if (c0 == c1)
            {
                // A flat block: equal endpoints decode to 3-colour mode, where index 0 is still colour 0.
            }
            else
            {
                if (c0 < c1) { int t = c0; c0 = c1; c1 = t; }
                Span<int> palette = stackalloc int[12];
                Unpack565(c0, out palette[0], out palette[1], out palette[2]);
                Unpack565(c1, out palette[3], out palette[4], out palette[5]);
                for (int k = 0; k < 3; k++)
                {
                    palette[6 + k] = (2 * palette[k] + palette[3 + k]) / 3;
                    palette[9 + k] = (palette[k] + 2 * palette[3 + k]) / 3;
                }
                for (int i = 0; i < 16; i++)
                {
                    int r = rgba[i * 4], g = rgba[i * 4 + 1], b = rgba[i * 4 + 2], best = 0, bestError = int.MaxValue;
                    for (int p = 0; p < 4; p++)
                    {
                        int dr = r - palette[p * 3], dg = g - palette[p * 3 + 1], db = b - palette[p * 3 + 2];
                        int error = dr * dr + dg * dg + db * db;
                        if (error < bestError) { bestError = error; best = p; }
                    }
                    indices |= (uint)best << (i * 2);
                }
            }
            dst[at] = (byte)c0; dst[at + 1] = (byte)(c0 >> 8);
            dst[at + 2] = (byte)c1; dst[at + 3] = (byte)(c1 >> 8);
            dst[at + 4] = (byte)indices; dst[at + 5] = (byte)(indices >> 8); dst[at + 6] = (byte)(indices >> 16); dst[at + 7] = (byte)(indices >> 24);
        }

        /// <summary>BC4 block (8 bytes) of one channel of 16 RGBA texels, 8-value mode.</summary>
        public static void EncodeChannel(byte[] rgba, int channel, byte[] dst, int at)
        {
            int min = 255, max = 0;
            for (int i = 0; i < 16; i++) { int v = rgba[i * 4 + channel]; if (v < min) min = v; if (v > max) max = v; }
            dst[at] = (byte)max; dst[at + 1] = (byte)min;
            ulong bits = 0;
            if (max != min)
            {
                Span<int> palette = stackalloc int[8];
                palette[0] = max; palette[1] = min;
                for (int k = 1; k <= 6; k++) palette[k + 1] = ((7 - k) * max + k * min) / 7;
                for (int i = 0; i < 16; i++)
                {
                    int v = rgba[i * 4 + channel], best = 0, bestError = int.MaxValue;
                    for (int p = 0; p < 8; p++)
                    {
                        int e = Math.Abs(v - palette[p]);
                        if (e < bestError) { bestError = e; best = p; }
                    }
                    bits |= (ulong)best << (i * 3);
                }
            }
            for (int b = 0; b < 6; b++) dst[at + 2 + b] = (byte)(bits >> (b * 8));
        }

        /// <summary>Decodes one mip of a block plane to rgba8 (tests, diagnostics and the mean-albedo probe). BC5 fills
        /// B with the rebuilt unit Z and A with 255; BC1 alpha is 255.</summary>
        public static byte[] DecodeMip(string format, IReadOnlyList<byte> blocks, int width, int height)
        {
            if (blocks.Count != MipByteCount(format, width, height)) throw new ArgumentException("Block byte count mismatch.", nameof(blocks));
            var rgba = new byte[width * height * 4];
            int bw = (width + 3) / 4, size = BlockBytes(format);
            var texel = new byte[64];
            for (int by = 0; by < (height + 3) / 4; by++)
            for (int bx = 0; bx < bw; bx++)
            {
                int at = (by * bw + bx) * size;
                if (format == Bc1Srgb) { DecodeColor(blocks, at, texel); for (int i = 0; i < 16; i++) texel[i * 4 + 3] = 255; }
                else if (format == Bc3Linear) { DecodeColor(blocks, at + 8, texel); DecodeChannel(blocks, at, texel, 3); }
                else
                {
                    DecodeChannel(blocks, at, texel, 0); DecodeChannel(blocks, at + 8, texel, 1);
                    for (int i = 0; i < 16; i++)
                    {
                        double x = texel[i * 4] / 127.5 - 1.0, y = texel[i * 4 + 1] / 127.5 - 1.0;
                        double z = Math.Sqrt(Math.Max(0.0, 1.0 - x * x - y * y));
                        texel[i * 4 + 2] = (byte)Math.Round((z + 1.0) * 127.5); texel[i * 4 + 3] = 255;
                    }
                }
                for (int py = 0; py < 4; py++)
                for (int px = 0; px < 4; px++)
                {
                    int x = bx * 4 + px, y = by * 4 + py;
                    if (x >= width || y >= height) continue;
                    Buffer.BlockCopy(texel, (py * 4 + px) * 4, rgba, (y * width + x) * 4, 4);
                }
            }
            return rgba;
        }

        private static void DecodeColor(IReadOnlyList<byte> b, int at, byte[] texel)
        {
            int c0 = b[at] | b[at + 1] << 8, c1 = b[at + 2] | b[at + 3] << 8;
            uint indices = (uint)(b[at + 4] | b[at + 5] << 8 | b[at + 6] << 16 | b[at + 7] << 24);
            Span<int> p = stackalloc int[12];
            Unpack565(c0, out p[0], out p[1], out p[2]);
            Unpack565(c1, out p[3], out p[4], out p[5]);
            for (int k = 0; k < 3; k++)
            {
                if (c0 > c1) { p[6 + k] = (2 * p[k] + p[3 + k]) / 3; p[9 + k] = (p[k] + 2 * p[3 + k]) / 3; }
                else { p[6 + k] = (p[k] + p[3 + k]) / 2; p[9 + k] = 0; }
            }
            for (int i = 0; i < 16; i++)
            {
                int s = (int)((indices >> (i * 2)) & 3);
                texel[i * 4] = (byte)p[s * 3]; texel[i * 4 + 1] = (byte)p[s * 3 + 1]; texel[i * 4 + 2] = (byte)p[s * 3 + 2];
            }
        }

        private static void DecodeChannel(IReadOnlyList<byte> b, int at, byte[] texel, int channel)
        {
            int a0 = b[at], a1 = b[at + 1];
            ulong bits = 0;
            for (int i = 0; i < 6; i++) bits |= (ulong)b[at + 2 + i] << (i * 8);
            Span<int> p = stackalloc int[8];
            p[0] = a0; p[1] = a1;
            if (a0 > a1) for (int k = 1; k <= 6; k++) p[k + 1] = ((7 - k) * a0 + k * a1) / 7;
            else { for (int k = 1; k <= 4; k++) p[k + 1] = ((5 - k) * a0 + k * a1) / 5; p[6] = 0; p[7] = 255; }
            for (int i = 0; i < 16; i++) texel[i * 4 + channel] = (byte)p[(int)((bits >> (i * 3)) & 7)];
        }

        private static int Pack565(int r, int g, int b) =>
            ((Clamp(r) * 31 + 127) / 255) << 11 | ((Clamp(g) * 63 + 127) / 255) << 5 | ((Clamp(b) * 31 + 127) / 255);

        private static void Unpack565(int c, out int r, out int g, out int b)
        {
            int r5 = (c >> 11) & 31, g6 = (c >> 5) & 63, b5 = c & 31;
            r = r5 << 3 | r5 >> 2; g = g6 << 2 | g6 >> 4; b = b5 << 3 | b5 >> 2;
        }

        private static int Clamp(int v) => v < 0 ? 0 : v > 255 ? 255 : v;
    }
}
