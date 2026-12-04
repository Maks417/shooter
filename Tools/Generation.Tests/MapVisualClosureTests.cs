using System;
using System.IO;
using System.Threading;
using Shooter.Contracts;
using Shooter.Generation;
using Shooter.Generation.Environment;
using Xunit;

[Collection("NativeNavProvider")]
public sealed class MapVisualClosureTests : IDisposable
{
    [Theory]
    [InlineData((byte)0,false)] [InlineData((byte)0,true)]
    [InlineData((byte)1,false)] [InlineData((byte)1,true)]
    [InlineData((byte)2,false)] [InlineData((byte)2,true)]
    [InlineData((byte)3,false)] [InlineData((byte)3,true)]
    public void HandSkeletonsAreDeterministic(byte slot,bool support)
    {
        var rig=new FirstPersonHandRig(slot,support);
        Assert.Equal(FirstPersonHandRig.JointCount,rig.Skeleton.Joints.Count);
        Assert.Equal(GeometryCodec.EncodeSkeleton(rig.Skeleton),GeometryCodec.EncodeSkeleton(new FirstPersonHandRig(slot,support).Skeleton));
    }
    [Fact]
    public void ReloadFingerReleaseHasContinuousReachAndReseatWindows()
    {
        Assert.Equal(0,FirstPersonHandRig.OpenForReload(-1));
        Assert.Equal(0,FirstPersonHandRig.OpenForReload(0));
        Assert.Equal(0,FirstPersonHandRig.OpenForReload(1));
        Assert.True(FirstPersonHandRig.OpenForReload(.14f)>.9f);
        Assert.Equal(0,FirstPersonHandRig.OpenForReload(.5f));
        Assert.True(FirstPersonHandRig.OpenForReload(.86f)>.9f);
        float previous=0;
        for(int i=0;i<=1000;i++)
        { float next=FirstPersonHandRig.OpenForReload(i/1000f); Assert.InRange(next,0,1); Assert.InRange(Math.Abs(next-previous),0,.03f); previous=next; }
        Assert.Throws<ArgumentOutOfRangeException>(()=>new FirstPersonHandRig(4,false));
        Assert.Throws<ArgumentOutOfRangeException>(()=>FirstPersonHandRig.OpenForReload(float.NaN));
    }

    private readonly string root = Path.Combine(Path.GetTempPath(), "shooter-map-visual-" + Guid.NewGuid().ToString("N"));
    private readonly ContentId toolchain = ContentIdentity.Hash(System.Text.Encoding.ASCII.GetBytes("map-visual-closure-test-toolchain"));

    public void Dispose()
    {
        if (Directory.Exists(root)) Directory.Delete(root, true);
    }

    [Fact]
    public void VisualPackageIncludesSoldierWeaponLodsAndProvenance()
    {
        var package = MapPackageBuilder.Build("depot-yard", "low", toolchain);
        Assert.Equal(460072031UL, package.Seed);
        foreach (string role in new[] { "collision", "navigation", "metadata", "mesh", "material", "skeleton", "shader", "font" })
            Assert.Contains(package.Dependencies, d => d.Role == role);

        var payloads = PackagedVisualPayloads.FromBuild(package);
        Assert.Equal("depot-yard", payloads.MapId);
        Assert.Equal("low", payloads.Profile);
        foreach (string path in MapVisualClosure.RequiredPaths("low"))
            Assert.True(payloads.Has(path), path);
        foreach (string path in MapVisualClosure.MapMaterialPaths)
        {
            Assert.Equal(256, MapVisualClosure.DecodeMapMaterial(payloads, path).Width); // ADR-106 Low surface
            Assert.True(payloads.Has(MapVisualClosure.MaterialCompanionPath(path, "normal")));
            Assert.True(payloads.Has(MapVisualClosure.MaterialCompanionPath(path, "mask")));
        }

        var skeleton = MapVisualClosure.DecodeSoldierSkeleton(payloads);
        Assert.Equal(SoldierSkeleton.JointCount, skeleton.Joints.Count);
        Assert.True(skeleton.Joints.Count > 1);

        Assert.True(payloads.HasWeapons);
        foreach (var source in WeaponMeshCatalog.All)
        {
            // ADR-160: a key a licensed model draws carries no generated mesh in the package.
            if (!source.Packaged)
            {
                Assert.Throws<InvalidOperationException>(() => MapVisualClosure.DecodeWeaponLod(payloads, source.MeshKey, 0));
                Assert.False(payloads.Has(WeaponMeshCatalog.LodPath(source.MeshKey, 0)));
                continue;
            }
            Assert.True(MapVisualClosure.DecodeWeaponLod(payloads, source.MeshKey, 0).Positions.Count > 0);
        }
        for (byte slot = 0; slot < 4; slot++)
            foreach (bool support in new[] { false, true })
            {
                // ADR-160: only the undrawn hand skeleton is packaged; the licensed arms are solved onto it.
                var handSkeleton = MapVisualClosure.DecodeFirstPersonHandSkeleton(payloads, slot, support);
                Assert.Equal(FirstPersonHandRig.JointCount, handSkeleton.Joints.Count);
                Assert.Equal(GeometryCodec.EncodeSkeleton(new FirstPersonHandRig(slot, support).Skeleton), GeometryCodec.EncodeSkeleton(handSkeleton));
            }
        Assert.False(payloads.Has("mesh-soldier-lod0.bin"));
        Assert.False(payloads.Has("mesh-fp-rifle-trigger-hand.bin"));

        var shader = MapJsonValue.Parse(payloads.Bytes(MapVisualClosure.ShaderPath("low"))).Object;
        Assert.Equal("procedural-urp-lit-v1", shader["shaderException"].String);
        Assert.Equal("Universal Render Pipeline/Lit", shader["unityShader"].String);
        Assert.True(shader["retainedByPlayer"].Boolean);
        var font = MapJsonValue.Parse(payloads.Bytes(MapVisualClosure.FontPath)).Object;
        Assert.Equal("ui-typeface-bank-v1", font["fontException"].String);
        Assert.True(font["retainedByPlayer"].Boolean);
    }

    [Theory]
    [InlineData("skeleton-soldier.bin")]
    [InlineData("skeleton-fp-rifle-trigger-hand.bin")]
    public void VisualPackageCorruptDependencyFailsClosed(string dependencyPath)
    {
        Assert.Equal(ErrorCode.None, MapPackagePublisher.Publish(root, toolchain, new[] { "training-compound" }, new[] { "low" }, false, CancellationToken.None).Error);
        var package = MapPackageBuilder.Build("training-compound", "low", toolchain);
        string dir = MapPackagePublisher.PackageDirectory(root, package.PackageRootHash);
        string soldier = Path.Combine(dir, dependencyPath);
        byte[] corrupt = { 9, 9, 9, 9 };
        File.WriteAllBytes(soldier, corrupt);
        Assert.False(MapVisualClosure.TryLoadFromPackageDirectory(dir, package.PackageRootHash, toolchain, out _, out string diagnostic));
        Assert.Contains("hash", diagnostic, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(corrupt, File.ReadAllBytes(soldier));
    }
}
