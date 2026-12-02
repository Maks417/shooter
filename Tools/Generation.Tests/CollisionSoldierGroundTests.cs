using System;
using Shooter.Contracts;
using Shooter.Generation;
using Shooter.Generation.Environment;
using Xunit;

/// <summary>ADR-133: the gridded soldier ground returns exactly what the former all-box scan returned.</summary>
public sealed class CollisionSoldierGroundTests
{
    private static bool BruteForce(CollisionBox[] boxes, float reference, float x, float z, out float y)
    {
        y = float.MinValue;
        if (Math.Abs(x) <= CompoundPlan.MapHalfExtent && Math.Abs(z) <= CompoundPlan.MapHalfExtent && reference >= -.05f && reference <= .4f) y = 0;
        foreach (var box in boxes)
        {
            if (!box.Gameplay) continue;
            if (Math.Abs(x - box.Center.X) > box.Size.X * .5f || Math.Abs(z - box.Center.Z) > box.Size.Z * .5f) continue;
            float top = box.Center.Y + box.Size.Y * .5f;
            if (top <= reference + .25f && top >= reference - .5f && top > y) y = top;
        }
        return y != float.MinValue;
    }

    [Theory]
    [InlineData("training-compound")]
    [InlineData("depot-yard")]
    [InlineData("oil-depot")]
    public void Grid_matches_the_full_scan_on_real_maps(string mapId)
    {
        var boxes = ProductMapPlanner.Generate(mapId).CollisionBoxes;
        var array = new CollisionBox[boxes.Count];
        for (int i = 0; i < array.Length; i++) array[i] = boxes[i];
        var ground = new CollisionSoldierGround(array);
        var random = new Random(1234);
        foreach (float reference in new[] { 0f, .3f, 1.2f, 3.1f, 6f })
        {
            ground.ReferenceHeight = reference;
            for (int i = 0; i < 4000; i++)
            {
                float x = (float)(random.NextDouble() * 140 - 70), z = (float)(random.NextDouble() * 140 - 70);
                // Also probe exact cell and box edges.
                if (i % 10 == 0) { x = (float)Math.Round(x / 4f) * 4f; z = (float)Math.Round(z); }
                bool a = ground.TrySample(x, z, out float ya), b = BruteForce(array, reference, x, z, out float yb);
                Assert.Equal(b, a);
                Assert.Equal(yb, ya);
            }
            foreach (var box in array)
            {
                float ex = box.Center.X + box.Size.X * .5f, ez = box.Center.Z - box.Size.Z * .5f;
                bool a = ground.TrySample(ex, ez, out float ya), b = BruteForce(array, reference, ex, ez, out float yb);
                Assert.Equal(b, a); Assert.Equal(yb, ya);
            }
        }
    }
}
