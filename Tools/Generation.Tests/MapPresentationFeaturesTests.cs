using System.Linq;
using Shooter.Contracts;
using Shooter.Generation;
using Shooter.Generation.Environment;
using Xunit;

/// <summary>ADR-133: the visual-features sidecar holds exactly what presentation used to derive from the planner.</summary>
[Collection("NativeNavProvider")]
public sealed class MapPresentationFeaturesTests
{
    private static readonly ContentId Toolchain = ContentIdentity.Hash(System.Text.Encoding.ASCII.GetBytes("visual-features-test"));

    [Theory]
    [InlineData("training-compound")]
    [InlineData("depot-yard")]
    [InlineData("oil-depot")]
    public void Sidecar_matches_the_planner_derivation_on_the_installed_boxes(string mapId)
    {
        var package = MapPackageBuilder.Build(mapId, "low", Toolchain);
        var payloads = PackagedVisualPayloads.FromBuild(package);
        var decoded = MapPresentationFeatures.Decode(payloads.Bytes(MapPresentationFeatures.Path), mapId);

        // The former runtime rule, applied to the plan's boxes.
        var plan = ProductMapPlanner.Generate(mapId);
        bool oil = mapId == OilDepotDressing.MapId && plan.Arena != null;
        var expected = plan.CollisionBoxes
            .Where(b => ArenaFeatureDressing.ReplacedByDressing(b, plan.Features) || (oil && OilDepotDressing.ReplacedByDressing(b)))
            .Select(b => b.StableId).OrderBy(id => id).ToArray();
        Assert.Equal(expected, decoded.DressedBoxIds.ToArray());

        var vehicles = plan.Features.Where(f => MapPresentationFeatures.IsVehicle(f.Kind)).ToArray();
        Assert.Equal(vehicles.Length, decoded.Vehicles.Count);
        for (int i = 0; i < vehicles.Length; i++)
        {
            Assert.Equal(vehicles[i].Kind, decoded.Vehicles[i].Kind);
            Assert.Equal(vehicles[i].Center, decoded.Vehicles[i].Center);
            Assert.Equal(vehicles[i].Size, decoded.Vehicles[i].Size);
            Assert.Equal(vehicles[i].Facing, decoded.Vehicles[i].Facing);
        }
    }

    [Fact]
    public void Decode_rejects_another_maps_features()
    {
        var plan = ProductMapPlanner.Generate("training-compound");
        var bytes = MapPresentationFeatures.Encode("training-compound", plan);
        Assert.Throws<System.FormatException>(() => MapPresentationFeatures.Decode(bytes, "oil-depot"));
    }
}
