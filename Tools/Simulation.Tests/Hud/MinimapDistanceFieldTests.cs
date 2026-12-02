#nullable enable
using System;
using Shooter.Presentation.Hud;
using Xunit;

namespace Shooter.Simulation.Tests.Hud
{
    public sealed class MinimapDistanceFieldTests
    {
        [Fact]
        public void Inside_is_negative_outside_positive_and_edges_sit_at_mid_grey()
        {
            // One 4 x 2 m box centred at (10, -3).
            var field = MinimapDistanceField.Build(new[] { 10f }, new[] { -3f }, new[] { 4f }, new[] { 2f })!;
            Assert.True(field.DistanceMetersAt(10f, -3f) < -.5f);   // centre: about 1 m inside the short side
            Assert.True(field.DistanceMetersAt(13f, -3f) > .5f);    // 1 m beyond the +X face
            Assert.InRange(field.DistanceMetersAt(12.01f, -3f), -.2f, .2f);
            Assert.InRange((int)MinimapDistanceField.Encode(0f), 127, 128);
            Assert.Equal(255, MinimapDistanceField.Encode(-MinimapDistanceField.SpreadTexels));
            Assert.Equal(0, MinimapDistanceField.Encode(MinimapDistanceField.SpreadTexels));
        }

        [Fact]
        public void Extent_covers_every_box_with_a_spread_border_and_row_zero_is_minimum_z()
        {
            var field = MinimapDistanceField.Build(new[] { 0f, 20f }, new[] { 0f, 30f }, new[] { 2f, 2f }, new[] { 2f, 2f })!;
            float border = (MinimapDistanceField.SpreadTexels + 1) / MinimapDistanceField.DefaultTexelsPerMeter;
            Assert.Equal(-1f - border, field.MinX, 3);
            Assert.Equal(-1f - border, field.MinZ, 3);
            Assert.True(field.WidthMeters >= 22f + 2 * border - 1e-3f);
            Assert.True(field.HeightMeters >= 32f + 2 * border - 1e-3f);
            Assert.Equal(field.Width * field.Height, field.Pixels.Length);
            // The low-Z box is in the bottom rows, the high-Z box in the top rows.
            Assert.True(field.DistanceMetersAt(0f, 0f) < 0f);
            Assert.True(field.DistanceMetersAt(20f, 30f) < 0f);
            int lowRow = (int)((0f - field.MinZ) * field.TexelsPerMeter), lowCol = (int)((0f - field.MinX) * field.TexelsPerMeter);
            Assert.True(field.Pixels[lowRow * field.Width + lowCol] > 128);
        }

        [Fact]
        public void Overlapping_boxes_merge_into_one_union()
        {
            var field = MinimapDistanceField.Build(new[] { 0f, 1.5f }, new[] { 0f, 0f }, new[] { 2f, 2f }, new[] { 2f, 2f })!;
            // The shared interior seam is inside both: no outline is drawn there.
            Assert.True(field.DistanceMetersAt(.75f, 0f) < -.25f);
        }

        [Fact]
        public void Empty_input_gives_no_texture_and_bad_input_is_rejected()
        {
            Assert.Null(MinimapDistanceField.Build(Array.Empty<float>(), Array.Empty<float>(), Array.Empty<float>(), Array.Empty<float>()));
            Assert.Throws<ArgumentException>(() => MinimapDistanceField.Build(new[] { 0f }, Array.Empty<float>(), new[] { 1f }, new[] { 1f }));
            Assert.Throws<ArgumentOutOfRangeException>(() => MinimapDistanceField.Build(new[] { 0f, 2000f }, new[] { 0f, 0f }, new[] { 1f, 1f }, new[] { 1f, 1f }));
        }
    }
}
