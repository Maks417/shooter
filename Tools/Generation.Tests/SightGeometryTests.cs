using System;
using System.IO;
using System.Linq;
using System.Text;
using Shooter.Contracts;
using Shooter.Generation;
using Shooter.Generation.Environment;
using Xunit;
using Xunit.Abstractions;

/// <summary>ADR-107, ADR-160: the generated rail-mounted sights (collimator and back-up irons), built in each long gun's weapon space.</summary>
public sealed class SightGeometryTests
{
    private readonly ITestOutputHelper output;
    public SightGeometryTests(ITestOutputHelper output) { this.output = output; }

    public static TheoryData<string, string> Mounts()
    {
        var data = new TheoryData<string, string>();
        foreach (string kind in new[] { "ak", "ar", "dmr", "bolt", "scar", "pump" })
            foreach (string sight in WeaponSightMounts.Sights)
                if (WeaponSights.IsGenerated(sight) && WeaponSightMounts.HasMesh(kind, sight)) data.Add(kind, sight);
        return data;
    }

    [Theory, MemberData(nameof(Mounts))]
    public void Sight_lods_are_valid_and_cheaper(string kind, string sight)
    {
        var lods = WeaponSights.BuildLods(kind, sight);
        Assert.Equal(4, lods.Length);
        int previous = int.MaxValue;
        for (int i = 0; i < 4; i++)
        {
            int triangles = lods[i].Indices.Count / 3;
            output.WriteLine(sight + "@" + kind + " lod" + i + ": " + triangles + " triangles");
            Assert.InRange(triangles, 1, 9000);
            Assert.True(triangles <= previous, sight + "@" + kind + " lod" + i + " is not cheaper");
            previous = triangles;
            MeshValidation.Check(lods[i], false);
            GeometryCodec.DecodeMesh(GeometryCodec.EncodeMesh(lods[i]));
            Assert.All(lods[i].Submeshes, s => Assert.True(s.MaterialSlot <= 3 || s.MaterialSlot == 11));
        }
    }

    [Theory, MemberData(nameof(Mounts))]
    public void Line_of_sight_runs_above_the_rail_through_the_sight(string kind, string sight)
    {
        var eye = WeaponSightMounts.EyeFor(kind, sight);
        var mesh = WeaponSights.BuildLods(kind, sight)[0];
        float top = mesh.Positions.Max(p => p.Y), bottom = mesh.Positions.Min(p => p.Y);
        Assert.Equal(0f, eye.X);
        // The eye line passes through the sight's own height band (a tube, aperture or prism), never above it.
        Assert.InRange(eye.Y, bottom, top);
        Assert.True(eye.Y > .11f, sight + "@" + kind + " eye sits below the receiver top");
    }

    [Fact]
    public void M16_prism_keeps_its_1_3_0_line_of_sight()
    {
        // The 1.3.0 M16 sight-eye socket was (0, 153, -10) mm; the reusable prism on the AR rail lands there too.
        var eye = WeaponSightMounts.EyeFor("ar", "scope2");
        Assert.Equal(.153f, eye.Y, 3);
        Assert.Equal(-.010f, eye.Z, 3);
    }

    [Fact]
    public void Collimator_sits_no_higher_than_the_prism_on_every_rail()
    {
        foreach (string kind in new[] { "ak", "ar", "dmr", "bolt", "scar", "pump" })
            Assert.True(WeaponSightMounts.EyeFor(kind, "collimator").Y < WeaponSightMounts.EyeFor(kind, "scope2").Y + .0001f, kind);
    }

    [Theory]
    [InlineData("ak")]
    [InlineData("ar")]
    [InlineData("dmr")]
    [InlineData("bolt")]
    [InlineData("scar")]
    [InlineData("pump")]
    public void Collimator_eye_line_passes_only_through_clear_glass(string kind)
    {
        // ADR-115: the reflex window is open; the only surface on the line of sight is the slot-11 glass pane.
        var eye = WeaponSightMounts.EyeFor(kind, "collimator");
        foreach (var mesh in WeaponSights.BuildLods(kind, "collimator"))
        {
            int glassHits = 0;
            foreach (var sub in mesh.Submeshes)
                for (int i = (int)sub.FirstIndex; i < sub.FirstIndex + sub.IndexCount; i += 3)
                {
                    var p0 = mesh.Positions[(int)mesh.Indices[i]];
                    var p1 = mesh.Positions[(int)mesh.Indices[i + 1]];
                    var p2 = mesh.Positions[(int)mesh.Indices[i + 2]];
                    if (!RayHits(eye.X, eye.Y, p0, p1, p2)) continue;
                    Assert.True(sub.MaterialSlot == 11, kind + ": slot " + sub.MaterialSlot + " blocks the collimator window");
                    glassHits++;
                }
            Assert.True(glassHits > 0, kind + ": no glass pane on the line of sight");
        }
    }

    /// <summary>Whether the bore-parallel line through (x, y) crosses triangle p0 p1 p2 (2D point-in-triangle in XY).</summary>
    private static bool RayHits(float x, float y, Float3 p0, Float3 p1, Float3 p2)
    {
        double D(Float3 a, Float3 b) => (b.X - a.X) * (y - a.Y) - (b.Y - a.Y) * (x - a.X);
        double d0 = D(p0, p1), d1 = D(p1, p2), d2 = D(p2, p0);
        bool neg = d0 < 0 || d1 < 0 || d2 < 0, pos = d0 > 0 || d1 > 0 || d2 > 0;
        return !(neg && pos) && (d0 != 0 || d1 != 0 || d2 != 0);
    }

    [Fact]
    public void Ak_irons_are_part_of_the_body_and_other_sights_bring_a_rail_adapter()
    {
        Assert.False(WeaponSightMounts.HasMesh("ak", "irons"));
        Assert.Throws<ArgumentException>(() => WeaponSights.BuildLods("ak", "irons"));
        // The adapter plate sits on the top cover and stops ahead of the rear sight leaf (z .18).
        var collimator = WeaponSights.BuildLods("ak", "collimator")[0];
        Assert.True(collimator.Positions.Min(p => p.Y) >= .108f);
        Assert.True(collimator.Positions.Max(p => p.Z) < .18f);
    }

    [Fact]
    public void Weapon_package_catalog_holds_every_allowed_sight_mesh()
    {
        var sights = WeaponMeshCatalog.All.Where(s => s.IsSight).Select(s => s.MeshKey).ToArray();
        output.WriteLine(string.Join(", ", sights));
        foreach (string kind in new[] { "ar", "dmr", "bolt" })
            foreach (string sight in new[] { "irons", "collimator", "scope2" })
                Assert.Contains(WeaponSights.MeshKey(sight, kind), sights);
        Assert.Contains("sight-collimator-ak", sights);
        Assert.Contains("sight-scope2-ak", sights);
        Assert.Contains("sight-scope4-dmr", sights);
        Assert.Contains("sight-scope8-bolt", sights);
        Assert.DoesNotContain("sight-irons-ak", sights);
        var source = WeaponMeshCatalog.Require("sight-collimator-ar");
        Assert.False(source.IsProp);
        Assert.True(source.Packaged);
        Assert.False(WeaponMeshCatalog.Require("sight-scope2-ar").Packaged);
        Assert.Equal("mesh-sight-collimator-ar-lod0.bin", WeaponMeshCatalog.LodPath("sight-collimator-ar", 0));
    }

    /// <summary>
    /// SHA-256 of the four encoded LODs of each generated sight. These are the meshes 0.3.x shipped; the sight code was
    /// lifted out of the retired gun generator unchanged (ADR-160). A new hash is a visible change: review it in play.
    /// </summary>
    private static readonly System.Collections.Generic.Dictionary<string, string> Golden = new System.Collections.Generic.Dictionary<string, string>
    {
        ["collimator-ak"] = "e355db6ef39adb930a35d31b3c1c0bcb6bc1e7b731eea0760965d7b88f0bbd46",
        ["irons-ar"] = "992c09baf0aeb1e82129b09b461da6e0bf2ed7bf803ec67e8e19a53817fc3808",
        ["collimator-ar"] = "5a1c3d78788668b8dd752cd155a8b835324f1f485dd56fef9fa87b7a5e1e29fd",
        ["irons-dmr"] = "a8f6be46fabe02912be45b3ff9c5fc7838764cfa478f7189215ad12e6cefc43a",
        ["collimator-dmr"] = "445f93a5c0c866df3a9fdd1131386bd10aca8b90c1ac299e6e9433cf569f7d02",
        ["irons-bolt"] = "1b2825dc34ba0fc4b0122fd64f901d86b7b46375483ba8566f78a4cb39a6d77d",
        ["collimator-bolt"] = "a9b3b933162047e578fe63d404f1b91100dd57b308380efcc9ae73314de3b035",
        ["irons-scar"] = "f99f4acb72f41cd8c4b362cd9f6560d9eea40e4ef8d9cdb0270b9fac6d85fd6e",
        ["collimator-scar"] = "9bd7d400bd0d47026651df1a0f55fa4cb6e35d353b346e310449611a0be07b70",
        ["irons-pump"] = "ae41d3a712e150729408c6f7ece5861dbfd0eaca8897f210565a41326a5afc17",
        ["collimator-pump"] = "84ffe1b673fb313e62f9673921cc29284baa2ddeae2b0dcd1ce4d17b1f295602",
    };

    [Theory, MemberData(nameof(Mounts))]
    public void Sight_meshes_are_the_shipped_ones(string kind, string sight)
    {
        using var bytes = new MemoryStream();
        foreach (var lod in WeaponSights.BuildLods(kind, sight)) { var b = GeometryCodec.EncodeMesh(lod); bytes.Write(b, 0, b.Length); }
        string hash = string.Concat(System.Security.Cryptography.SHA256.HashData(bytes.ToArray()).Select(x => x.ToString("x2")));
        Assert.Equal(Golden[sight + "-" + kind], hash);
    }

    [Fact]
    public void Scopes_have_no_generated_mesh()
    {
        Assert.Throws<ArgumentException>(() => WeaponSights.BuildLods("ar", "scope2"));
        Assert.Throws<ArgumentException>(() => WeaponSights.BuildLods("pistol", "collimator"));
    }
}
