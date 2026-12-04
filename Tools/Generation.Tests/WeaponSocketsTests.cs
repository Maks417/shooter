using System.Linq;
using Shooter.Contracts;
using Shooter.Generation;
using Shooter.Generation.Environment;
using Xunit;

/// <summary>
/// ADR-160: weapon points and sight rail data live in the content definitions. While the retired generator is still in
/// the tree these tests pin the moved data to the values it produced; they go when the generator does.
/// </summary>
public sealed class WeaponSocketsTests
{
    private static void Same(Float3 expected, Float3 actual, string what)
    {
        Assert.True(System.Math.Abs(expected.X - actual.X) < 1e-6f && System.Math.Abs(expected.Y - actual.Y) < 1e-6f &&
                    System.Math.Abs(expected.Z - actual.Z) < 1e-6f, what + ": " + expected + " vs " + actual);
    }

    [Fact]
    public void EveryGunDefinitionCarriesTheRecipeSockets()
    {
        int guns = 0;
        foreach (var source in WeaponMeshCatalog.All)
        {
            if (source.Recipe == null) { Assert.Null(source.Sockets); continue; }
            guns++;
            var sockets = source.Sockets!;
            var recipe = WeaponGeometry.Sockets(source.Recipe).ToDictionary(s => s.Id, s => s.Position);
            Same(recipe["right-hand-grip"], sockets.Grip, source.MeshKey + " grip");
            Same(recipe["left-hand-grip"], sockets.Support, source.MeshKey + " support");
            Same(recipe["magazine-grip"], sockets.Magazine, source.MeshKey + " magazine");
            Same(recipe["sight-eye"], sockets.SightEye, source.MeshKey + " sight eye");
            Same(recipe["muzzle"], sockets.Muzzle, source.MeshKey + " muzzle");
            Assert.Equal(recipe.ContainsKey("shoulder"), sockets.Shoulder.HasValue);
            Assert.Equal(source.Recipe.IsLongGun, sockets.IsLongGun);
            if (sockets.Shoulder.HasValue) Same(recipe["shoulder"], sockets.Shoulder.Value, source.MeshKey + " shoulder");
        }
        Assert.True(guns >= 13);
    }

    [Fact]
    public void SightMountTableMatchesTheSightGenerator()
    {
        Assert.Equal(WeaponSights.All, WeaponSightMounts.Sights);
        foreach (string kind in new[] { "ak", "ar", "dmr", "bolt", "scar", "pump" })
        {
            Assert.True(WeaponSightMounts.IsMountKind(kind));
            foreach (string sight in WeaponSights.All)
            {
                Same(WeaponSights.EyeFor(kind, sight), WeaponSightMounts.EyeFor(kind, sight), kind + "/" + sight);
                Assert.Equal(WeaponSights.HasMesh(kind, sight), WeaponSightMounts.HasMesh(kind, sight));
            }
        }
        Assert.False(WeaponSightMounts.IsMountKind("rifle"));
        Assert.False(WeaponSightMounts.IsSight("laser"));
    }
}
