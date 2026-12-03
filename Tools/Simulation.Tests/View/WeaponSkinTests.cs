#nullable enable
using System;
using Shooter.Contracts;
using Shooter.Presentation.View;
using Xunit;

namespace Shooter.Simulation.Tests.View
{
    /// <summary>ADR-150: weapon skins come from Content/WeaponSkins and dress packaged weapon meshes by mesh key.</summary>
    public sealed class WeaponSkinTests
    {
        [Fact]
        public void The_gold_plate_skin_keeps_its_pinned_set_but_no_weapon_mesh_wears_it()
        {
            // ADR-150 skin data stays; ADR-153 draws the Golden Eagle as a gold-finished licensed Desert Eagle instead.
            var skin = WeaponSkins.Get("gold-plate");
            Assert.NotNull(skin);
            Assert.True(skin!.TryGetSlot(6, out var gold));
            Assert.Equal("WeaponSkinArt/Metal048A/Metal048A_1K-JPG_Color", gold.ColorTexture);
            Assert.Equal("WeaponSkinArt/Metal048A/Metal048A_1K-JPG_NormalGL", gold.NormalTexture);
            Assert.Equal("WeaponSkinArt/Metal048A/Metal048A_1K-JPG_Roughness", gold.MaskTexture);
            Assert.False(skin.TryGetSlot(0, out _));
            Assert.Null(WeaponSkins.ForMeshKey("golden-eagle"));
            Assert.Null(WeaponSkins.ForMeshKey("ak47"));
        }

        [Fact]
        public void A_skin_rejects_a_slot_listed_twice_and_bad_tiling()
        {
            var slot = new WeaponSkinSlot(6, "WeaponSkinArt/x/y", .25f, new Float3(1f, 1f, 1f), 1f, 1f);
            Assert.Throws<ArgumentException>(() => new WeaponSkinDefinition("twice", new[] { slot, slot }));
            Assert.Throws<ArgumentException>(() => new WeaponSkinDefinition("none", Array.Empty<WeaponSkinSlot>()));
            Assert.Throws<ArgumentOutOfRangeException>(() => new WeaponSkinSlot(6, "WeaponSkinArt/x/y", 0f, new Float3(1f, 1f, 1f), 1f, 1f));
        }
    }
}
