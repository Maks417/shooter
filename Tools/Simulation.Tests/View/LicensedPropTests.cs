#nullable enable
using System;
using Shooter.Contracts;
using Shooter.Presentation.View;
using Xunit;

namespace Shooter.Simulation.Tests.View
{
    /// <summary>ADR-152: licensed prop models come from Content/Weapons (visual.licensedProp) through the generator.</summary>
    public sealed class LicensedPropTests
    {
        [Fact]
        public void Only_the_grenade_is_drawn_from_a_licensed_prop_model()
        {
            var grenade = Assert.Single(LicensedProps.All);
            Assert.Same(grenade, LicensedProps.ForMeshKey(WeaponVisualProfiles.MeshKeyGrenade));
            Assert.Null(LicensedProps.ForMeshKey("knife"));
            Assert.Null(LicensedProps.ForMeshKey("rifle"));
            Assert.Equal("WeaponArt/rgd5/rgd-5_grenade", grenade.ModelPath);
        }

        [Fact]
        public void The_rgd5_is_placed_upright_at_its_body_centre_and_real_size()
        {
            var grenade = LicensedProps.ForMeshKey("grenade")!;
            // The imported model is already fuse-up with the spoon on +X, like LoadoutPropGeometry's grenade.
            Assert.Equal(new Float3(0f, 0f, 0f), grenade.RotationDegrees);
            // Its body is 0.55 model units across; the RGD-5's body is 58 mm.
            Assert.InRange(.55f * grenade.Scale, .056f, .060f);
            Assert.InRange(grenade.Origin.Y, .45f, .6f);
        }

        [Fact]
        public void A_definition_rejects_missing_names_and_bad_scale()
        {
            Assert.Throws<ArgumentException>(() => new LicensedPropDefinition("", "WeaponArt/x", "m", default, 1f, default));
            Assert.Throws<ArgumentException>(() => new LicensedPropDefinition("grenade", "", "m", default, 1f, default));
            Assert.Throws<ArgumentException>(() => new LicensedPropDefinition("grenade", "WeaponArt/x", "", default, 1f, default));
            Assert.Throws<ArgumentOutOfRangeException>(() => new LicensedPropDefinition("grenade", "WeaponArt/x", "m", default, 0f, default));
            Assert.Throws<ArgumentOutOfRangeException>(() => new LicensedPropDefinition("grenade", "WeaponArt/x", "m", default, float.NaN, default));
        }
    }
}
