using System;
using System.Linq;
using System.Security.Cryptography;
using Shooter.Contracts;
using Shooter.Generation;
using Xunit;

/// <summary>ADR-133: deterministic BC1/BC3/BC5 block encoder for packaged map surfaces.</summary>
public sealed class BlockCompressionTests
{
    private static MaterialData Plane(int size, string format, Func<int, int, int, byte> texel)
    {
        var mips = new System.Collections.Generic.List<byte[]>();
        for (int s = size; ; s = Math.Max(1, s / 2))
        {
            var bytes = new byte[s * s * 4];
            for (int y = 0; y < s; y++) for (int x = 0; x < s; x++) for (int c = 0; c < 4; c++)
                bytes[(y * s + x) * 4 + c] = texel(x * size / s, y * size / s, c);
            mips.Add(bytes);
            if (s == 1) break;
        }
        return new MaterialData((ushort)size, (ushort)size, format, mips);
    }

    private static byte Smooth(int x, int y, int c) =>
        c == 3 ? (byte)255 : (byte)(40 + (x * 3 + y * 2 + c * 37) % 180);

    [Fact]
    public void Bc1_round_trip_stays_close_on_smooth_colour()
    {
        var source = Plane(64, "rgba8-srgb", Smooth);
        var packed = BlockCompression.Compress(source, BlockCompression.Bc1Srgb);
        Assert.Equal(7, packed.MipBytes.Count);
        Assert.Equal(16 * 16 * 8, packed.MipBytes[0].Count);
        Assert.Equal(8, packed.MipBytes[6].Count); // 1x1 level is one padded block
        var decoded = BlockCompression.DecodeMip(BlockCompression.Bc1Srgb, packed.MipBytes[0], 64, 64);
        double mean = Enumerable.Range(0, 64 * 64 * 4).Where(i => i % 4 != 3).Average(i => Math.Abs(decoded[i] - source.MipBytes[0][i]));
        Assert.True(mean < 6.0, "BC1 mean abs error " + mean);
        Assert.All(Enumerable.Range(0, 64 * 64), i => Assert.Equal(255, decoded[i * 4 + 3]));
    }

    [Fact]
    public void Bc4_channels_are_within_one_palette_step()
    {
        var source = Plane(32, "rgba8-linear", (x, y, c) => c == 3 ? (byte)(255 - x * 7) : (byte)(x * 7 + y));
        var packed = BlockCompression.Compress(source, BlockCompression.Bc3Linear);
        var decoded = BlockCompression.DecodeMip(BlockCompression.Bc3Linear, packed.MipBytes[0], 32, 32);
        for (int i = 0; i < 32 * 32; i++)
            Assert.InRange(Math.Abs(decoded[i * 4 + 3] - source.MipBytes[0][i * 4 + 3]), 0, 4);
        var bc5 = BlockCompression.Compress(source, BlockCompression.Bc5Linear);
        var normal = BlockCompression.DecodeMip(BlockCompression.Bc5Linear, bc5.MipBytes[0], 32, 32);
        for (int i = 0; i < 32 * 32; i++)
            for (int c = 0; c < 2; c++) Assert.InRange(Math.Abs(normal[i * 4 + c] - source.MipBytes[0][i * 4 + c]), 0, 4);
    }

    [Fact]
    public void Flat_blocks_decode_exactly_to_their_quantised_colour()
    {
        var source = Plane(8, "rgba8-srgb", (x, y, c) => c == 3 ? (byte)255 : (byte)(c == 0 ? 200 : c == 1 ? 100 : 50));
        var decoded = BlockCompression.DecodeMip(BlockCompression.Bc1Srgb, BlockCompression.Compress(source, BlockCompression.Bc1Srgb).MipBytes[0], 8, 8);
        Assert.InRange(decoded[0], 197, 203); Assert.InRange(decoded[1], 98, 102); Assert.InRange(decoded[2], 47, 53);
        Assert.True(Enumerable.Range(0, 64).All(i => decoded[i * 4] == decoded[0] && decoded[i * 4 + 1] == decoded[1]));
    }

    [Fact]
    public void Lit_mask_moves_roughness_into_smoothness_alpha()
    {
        var mask = new MaterialData(1, 1, "rgba8-linear", new[] { new byte[] { 10, 200, 60, 255 } });
        var lit = BlockCompression.LitMask(mask);
        Assert.Equal(new byte[] { 10, 200, 0, 195 }, lit.MipBytes[0].ToArray());
    }

    [Fact]
    public void Wrong_source_space_or_size_is_rejected()
    {
        var linear = Plane(8, "rgba8-linear", Smooth);
        Assert.Throws<ArgumentException>(() => BlockCompression.Compress(linear, BlockCompression.Bc1Srgb));
        Assert.Throws<ArgumentOutOfRangeException>(() => BlockCompression.Compress(linear, "bc7-linear"));
        Assert.Throws<ArgumentException>(() => BlockCompression.DecodeMip(BlockCompression.Bc1Srgb, new byte[7], 4, 4));
    }

    [Fact]
    public void Encoding_is_bit_identical_golden()
    {
        // Pinned output: any encoder change must be deliberate (it changes every published map surface).
        var albedo = BlockCompression.Compress(Plane(64, "rgba8-srgb", Smooth), BlockCompression.Bc1Srgb);
        var mask = BlockCompression.Compress(Plane(64, "rgba8-linear", Smooth), BlockCompression.Bc3Linear);
        var normal = BlockCompression.Compress(Plane(64, "rgba8-linear", Smooth), BlockCompression.Bc5Linear);
        using var sha = SHA256.Create();
        string Hash(MaterialData d) => Convert.ToHexString(sha.ComputeHash(d.MipBytes.SelectMany(m => m).ToArray())).ToLowerInvariant();
        Assert.Equal(Golden.Bc1, Hash(albedo));
        Assert.Equal(Golden.Bc3, Hash(mask));
        Assert.Equal(Golden.Bc5, Hash(normal));
    }

    private static class Golden
    {
        public const string Bc1 = "11b56d6c6cd336eae32ea87677d2f807722af895213bd841c2f9be7e0e080a8c";
        public const string Bc3 = "295978e8812a07d88106aedc43bf6dfb6a717b01c60710aac1d95fd7050de3b4";
        public const string Bc5 = "296d0cb647ebef68f5d0b99eb81da7e267d3edb11f5a56ad0d6f2314429348bd";
    }

    [Fact]
    public void Codec_round_trips_block_planes_and_rejects_bad_sizes()
    {
        var packed = BlockCompression.Compress(Plane(16, "rgba8-srgb", Smooth), BlockCompression.Bc1Srgb);
        var decoded = GeometryCodec.DecodeMaterial(GeometryCodec.EncodeMaterial(packed));
        Assert.Equal(BlockCompression.Bc1Srgb, decoded.ChannelFormat);
        Assert.Equal(packed.MipBytes.Select(m => m.ToArray()), decoded.MipBytes.Select(m => m.ToArray()));
        var truncated = new MaterialData(16, 16, BlockCompression.Bc1Srgb, packed.MipBytes.Select((m, i) => i == 0 ? m.Take(m.Count - 8).ToArray() : m.ToArray()).ToArray());
        Assert.ThrowsAny<Exception>(() => GeometryCodec.EncodeMaterial(truncated));
    }
}
