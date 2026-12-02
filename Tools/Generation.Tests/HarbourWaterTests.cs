#nullable enable
using System.Linq;
using Shooter.Generation.Environment;
using Xunit;

namespace Shooter.Generation.Tests
{
    public sealed class HarbourWaterTests
    {
        [Fact]
        public void Only_the_harbour_solids_carry_a_flat_water_submesh_beyond_the_quay()
        {
            // ADR-141: the water beyond Harbour's quay is its own material slot, not depot-blue paint.
            foreach (var mapId in new[] { "training-compound", "depot-yard", "oil-depot" })
            {
                var mesh = MapSolidsMesh.Build(ProductMapPlanner.Generate(mapId), mapId);
                var water = mesh.Submeshes.Where(s => s.MaterialSlot == (ushort)MapSolidsMaterialRole.Water).ToList();
                if (mapId != "depot-yard") { Assert.Empty(water); continue; }
                var part = Assert.Single(water);
                Assert.Equal(36u, part.IndexCount); // one box: 12 triangles
                float minY = float.MaxValue, maxY = float.MinValue, maxZ = float.MinValue, minZ = float.MaxValue, minX = float.MaxValue, maxX = float.MinValue;
                for (uint i = part.FirstIndex; i < part.FirstIndex + part.IndexCount; i++)
                {
                    var p = mesh.Positions[(int)mesh.Indices[(int)i]];
                    minY = System.Math.Min(minY, p.Y); maxY = System.Math.Max(maxY, p.Y);
                    minZ = System.Math.Min(minZ, p.Z); maxZ = System.Math.Max(maxZ, p.Z);
                    minX = System.Math.Min(minX, p.X); maxX = System.Math.Max(maxX, p.X);
                }
                Assert.InRange(maxY, 0.075f, 0.085f);         // top above the 0.03 m presentation yard pad, which hid it
                Assert.InRange(maxY - minY, 0.09f, 0.11f);    // the 0.1 m slab
                Assert.Equal(70f, System.Math.Min(maxX - minX, maxZ - minZ), 2); // 70 m of open water out from the quay
            }
        }
    }
}
