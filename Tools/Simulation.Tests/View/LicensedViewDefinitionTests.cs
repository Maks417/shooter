#nullable enable
using System;
using System.Linq;
using Shooter.Contracts;
using Shooter.Presentation.View;
using Xunit;

namespace Shooter.Simulation.Tests.View
{
    /// <summary>ADR-150: licensed first-person packs come from Content/Weapons (visual.licensedView) through the generator.</summary>
    public sealed class LicensedViewDefinitionTests
    {
        private static LicensedViewDefinition Get(string weapon) =>
            LicensedViewDefinitions.For(new DefinitionId("weapons/" + weapon)) ?? throw new InvalidOperationException(weapon + " has no licensed pack");

        [Fact]
        public void The_licensed_weapons_are_generated_once_each()
        {
            // ADR-145..150 packs of their own; ADR-153 guns held by a donor pack's rig.
            Assert.Equal(new[] { "weapons/ak102", "weapons/ak47", "weapons/g17", "weapons/golden-eagle", "weapons/knife", "weapons/m16",
                    "weapons/m24", "weapons/m4a1", "weapons/m870", "weapons/mk14", "weapons/mk16", "weapons/mtac338" },
                LicensedViewDefinitions.All.Select(d => d.Weapon.ToString()).OrderBy(s => s, StringComparer.Ordinal).ToArray());
            Assert.Null(LicensedViewDefinitions.For(new DefinitionId("weapons/rifle")));
        }

        [Fact]
        public void Every_pack_has_its_core_clips_and_guns_have_a_sight_line()
        {
            foreach (var d in LicensedViewDefinitions.All)
            {
                foreach (var role in new[] { LicensedClipRole.Idle, LicensedClipRole.Fire, LicensedClipRole.Reload, LicensedClipRole.Equip })
                    Assert.NotNull(d.Clips[(int)role]);
                for (int r = 0; r < (int)LicensedClipRole.Count; r++) Assert.False(string.IsNullOrEmpty(d.ClipFor((LicensedClipRole)r)));
                // A pack draws its own gun's slots; a donor view draws none of them and holds its own gun.
                Assert.Equal(d.Gun == null, d.Slots.Count > 0);
                Assert.StartsWith("WeaponArt/", d.Resource);
            }
            Assert.False(Get("knife").Aims);
            foreach (var gun in new[] { "ak47", "m4a1", "g17" })
            {
                var sight = Get(gun).Sight!.Value;
                double dx = sight.Front.X - sight.Rear.X, dy = sight.Front.Y - sight.Rear.Y, dz = sight.Front.Z - sight.Rear.Z;
                Assert.True(Math.Sqrt(dx * dx + dy * dy + dz * dz) > .15, gun + " sight radius");
            }
        }

        [Fact]
        public void Rifles_that_take_mounted_sights_have_a_rail_and_the_pistol_does_not()
        {
            Assert.NotNull(Get("ak47").Rail);
            Assert.NotNull(Get("m4a1").Rail);
            Assert.NotNull(Get("m4a1").FoldMin);
            Assert.Null(Get("g17").Rail);
            Assert.True(Get("m4a1").HidesTriggerArmAtAds);
            // ADR-150: the M4's spare magazine (parked behind the gun) is named so it hides outside reloads.
            Assert.Equal("Mag2_j", Get("m4a1").SpareMagazineBone);
            Assert.Null(Get("ak47").SpareMagazineBone);
            // ADR-150: the AK's support hand drops 3 cm (view frame) at ADS to clear the front post; the others keep theirs.
            Assert.Equal(-0.03f, Get("ak47").SupportOffsetAtAds.Y);
            Assert.Equal(0d, Get("m4a1").SupportOffsetAtAds.LengthSquared);
            Assert.Equal("Slash3", Get("knife").AlternateFire);
            // Roles a pack lacks fall back: the M4 has no walk or aimed clips.
            Assert.Equal("Idle", Get("m4a1").ClipFor(LicensedClipRole.WalkAim));
            Assert.Equal("Fire", Get("m4a1").ClipFor(LicensedClipRole.AimFire));
            Assert.Equal("Reload", Get("g17").ClipFor(LicensedClipRole.ReloadEmpty));
        }

        [Theory]
        [InlineData(LicensedArmRig.Rigify, "L", "DEF-upper_arm.L", "DEF-forearm.L", "DEF-hand.L", "DEF-f_index.02.L")]
        [InlineData(LicensedArmRig.Mixamo, "R", "RightArm", "RightForeArm", "RightHand", "RightHandIndex2")]
        [InlineData(LicensedArmRig.C4dArms, "R", "R_arm", "R_elbow", "R_wrist", "R_point2")]
        public void Arm_rig_presets_name_the_bones_the_sleeves_ride(LicensedArmRig rig, string side, string upper, string lower, string hand, string index2)
        {
            var bones = LicensedArmBones.For(rig, side);
            Assert.Equal(upper, bones.Upper);
            Assert.Equal(lower, bones.Lower);
            Assert.Equal(hand, bones.Hand);
            Assert.Equal(5, bones.Digits.Length);
            Assert.All(bones.Digits, d => Assert.Equal(3, d.Length));
            Assert.Equal(index2, bones.Digits[1][1]);
            Assert.Throws<ArgumentException>(() => LicensedArmBones.For(rig, "X"));
        }

        [Fact]
        public void A_definition_rejects_missing_core_clips_and_a_rail_without_a_sight()
        {
            var slots = new[] { new LicensedSlotTextures("s", "a", null, null) };
            var clips = new string?[(int)LicensedClipRole.Count];
            Assert.Throws<ArgumentException>(() => new LicensedViewDefinition(new DefinitionId("weapons/x"), "WeaponArt/x", "m", "", LicensedArmRig.Rigify,
                "c", "w", "m", clips, slots, default, default, 60f, .5f));
            clips[(int)LicensedClipRole.Idle] = clips[(int)LicensedClipRole.Fire] = clips[(int)LicensedClipRole.Reload] = clips[(int)LicensedClipRole.Equip] = "a";
            Assert.Throws<ArgumentException>(() => new LicensedViewDefinition(new DefinitionId("weapons/x"), "WeaponArt/x", "m", "", LicensedArmRig.Rigify,
                "c", "w", "m", clips, slots, default, default, 60f, .5f, rail: new Float3(0f, 0f, 0f)));
            Assert.Throws<ArgumentException>(() => new LicensedViewDefinition(new DefinitionId("weapons/x"), "WeaponArt/x", "m", "", LicensedArmRig.Rigify,
                "c", "w", "m", clips, Array.Empty<LicensedSlotTextures>(), default, default, 60f, .5f));
            Assert.Throws<ArgumentException>(() => new LicensedViewDefinition(new DefinitionId("weapons/x"), "WeaponArt/x", "m", "", LicensedArmRig.Rigify,
                "c", "w", "mag", clips, slots, default, default, 60f, .5f, spareMagazineBone: "mag"));
        }
    }
}
