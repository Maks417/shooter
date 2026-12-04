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
        public void The_grenade_is_a_pinned_model_and_the_pack_weapons_bake_their_own_packs()
        {
            var grenade = LicensedProps.ForMeshKey(WeaponVisualProfiles.MeshKeyGrenade)!;
            Assert.Equal("WeaponArt/rgd5/rgd-5_grenade", grenade.ModelPath);
            Assert.False(grenade.IsGun);
            // ADR-153: a weapon with its own licensed first-person pack draws that pack's gun in every other view too; a
            // gun held by a donor pack's rig is its own pinned static model, the same one first person attaches.
            foreach (var view in LicensedViewDefinitions.All)
            {
                var profile = WeaponVisualProfiles.Require(view.Weapon);
                var prop = LicensedProps.ForMeshKey(profile.MeshAssetKey);
                Assert.NotNull(prop);
                Assert.Equal(profile.Family != WeaponVisualFamily.Melee, prop!.IsGun);
                if (view.Gun == null) Assert.Equal(view.Weapon, prop.FromView!.Value);
                else
                {
                    Assert.Equal(profile.MeshAssetKey, view.Gun.MeshKey);
                    Assert.Null(prop.FromView);
                    Assert.NotNull(prop.ModelPath);
                    Assert.Empty(view.Slots);
                }
            }
            // ADR-160: the legacy test guns have no pack of their own and bake the M4 and G17 packs.
            Assert.Equal(new DefinitionId("weapons/m4a1"), LicensedProps.ForMeshKey("rifle")!.FromView);
            Assert.Equal(new DefinitionId("weapons/m4a1"), LicensedProps.ForMeshKey("rifle-carbine")!.FromView);
            Assert.Equal(new DefinitionId("weapons/g17"), LicensedProps.ForMeshKey("pistol")!.FromView);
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

        [Fact]
        public void A_from_view_model_bakes_its_pack_and_takes_no_file_or_parts()
        {
            var ak = new DefinitionId("weapons/ak47");
            var baked = new LicensedPropDefinition("ak47", null, null, default, 1f, default, fromView: ak,
                support: new Float3(0f, .03f, .3f), sightEye: new Float3(0f, .09f, -.2f));
            Assert.Equal(ak, baked.FromView!.Value);
            Assert.Null(baked.ModelPath);
            Assert.True(baked.IsGun);
            Assert.Throws<ArgumentException>(() => new LicensedPropDefinition("ak47", "WeaponArt/x", "m", default, 1f, default, fromView: ak));
            Assert.Throws<ArgumentException>(() => new LicensedPropDefinition("ak47", null, null, default, 1f, default, fromView: ak,
                magazine: LicensedPartSelector.Nodes("Magazine")));
            Assert.Throws<ArgumentException>(() => new LicensedPropDefinition("ak47", null, null, default, 1f, default));
        }

        [Fact]
        public void A_gun_model_names_its_support_and_sight_eye_together()
        {
            Assert.Throws<ArgumentException>(() => new LicensedPropDefinition("m16", "WeaponArt/x", "m", default, 1f, default,
                support: new Float3(0f, 0f, .3f)));
            Assert.Throws<ArgumentException>(() => new LicensedPropDefinition("grenade", "WeaponArt/x", "m", default, 1f, default,
                rail: new Float3(0f, .07f, 0f)));
        }

        [Fact]
        public void Part_selectors_take_nodes_or_an_ordered_box()
        {
            var nodes = LicensedPartSelector.Nodes("Magazine", "Mag_Spring");
            Assert.True(nodes.ByNodes);
            Assert.Equal(2, nodes.NodeNames.Count);
            var box = LicensedPartSelector.Box(new Float3(-.02f, -.15f, .05f), new Float3(.02f, 0f, .15f));
            Assert.False(box.ByNodes);
            Assert.True(box.Contains(new Float3(0f, -.1f, .1f)));
            Assert.False(box.Contains(new Float3(0f, .01f, .1f)));
            Assert.Throws<ArgumentException>(() => LicensedPartSelector.Nodes());
            Assert.Throws<ArgumentException>(() => LicensedPartSelector.Box(new Float3(0f, 0f, 0f), new Float3(1f, 0f, 1f)));
        }

        [Fact]
        public void A_part_can_take_nodes_and_a_box_and_a_rigid_move()
        {
            // ADR-153: the Orsis magazine is cut by a box and moved under the receiver; its stand is a node plus a box.
            var both = LicensedPartSelector.NodesAndBox(new Float3(-.1f, -.2f, .3f), new Float3(.1f, -.1f, .4f), "Stand");
            Assert.True(both.ByNodes);
            Assert.True(both.HasBox);
            Assert.True(both.Contains(new Float3(0f, -.15f, .35f)));
            Assert.Null(both.Move);
            var box = LicensedPartSelector.Box(new Float3(-.02f, -.1f, 0f), new Float3(.02f, 0f, .1f));
            var moved = box.Moved(new Float3(0f, -.05f, .05f), new Float3(0f, -.04f, .06f), new Float3(0f, 0f, -10f));
            Assert.Null(box.Move);
            Assert.Equal(new Float3(0f, -.04f, .06f), moved.Move!.To);
            Assert.Equal(new Float3(0f, 0f, -10f), moved.Move.RotationDegrees);
            Assert.True(moved.HasBox);
            Assert.False(LicensedPartSelector.Nodes("Magazine").HasBox);
        }

        [Fact]
        public void Licensed_scopes_are_drawn_from_one_pinned_model()
        {
            // ADR-153: the 2x, 4x and 8x scopes draw the Leupold VX-6 in rail space; the collimator stays packaged.
            var scope = LicensedSights.ForSight("scope8")!;
            Assert.Equal("leupold-vx6", scope.Id);
            Assert.Same(scope, LicensedSights.ForSight("scope2"));
            Assert.Same(scope, LicensedSights.ForSight("scope4"));
            Assert.Null(LicensedSights.ForSight("collimator"));
            Assert.Null(LicensedSights.ForSight("irons"));
            Assert.False(scope.Model.IsGun);
            Assert.StartsWith("WeaponArt/leupold-vx6/", scope.Model.ModelPath);
            Assert.True(scope.Eye.Y > 0f && scope.Eye.Z < 0f);
            Assert.Single(LicensedSights.All);
        }
    }
}
