#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Shooter.Contracts;
using Shooter.Generation.Environment;
using Shooter.Presentation.View;
using Xunit;

namespace Shooter.Simulation.Tests.View
{
    public sealed class MapSolidsQuadrantsTests
    {
        private static IEnumerable<(Float3 A, Float3 B, Float3 C, ushort Slot)> Triangles(MeshData mesh)
        {
            foreach (var part in mesh.Submeshes)
                for (uint i = part.FirstIndex; i < part.FirstIndex + part.IndexCount; i += 3)
                    yield return (mesh.Positions[(int)mesh.Indices[(int)i]], mesh.Positions[(int)mesh.Indices[(int)i + 1]],
                        mesh.Positions[(int)mesh.Indices[(int)i + 2]], part.MaterialSlot);
        }

        private static Dictionary<ushort, double> AreaBySlot(IEnumerable<MeshData> meshes)
        {
            var area = new Dictionary<ushort, double>();
            foreach (var mesh in meshes)
                foreach (var t in Triangles(mesh))
                    area[t.Slot] = area.GetValueOrDefault(t.Slot) + MapSolidsQuadrants.Area(t.A, t.B, t.C);
            return area;
        }

        private static double FacingY(Float3 a, Float3 b, Float3 c) =>
            ((double)b.Z - a.Z) * ((double)c.X - a.X) - ((double)b.X - a.X) * ((double)c.Z - a.Z);

        private static bool Inside(Float3 p, int quadrant) =>
            ((quadrant & 1) != 0 ? p.X >= 0f : p.X <= 0f) && ((quadrant & 2) != 0 ? p.Z >= 0f : p.Z <= 0f);

        [Theory]
        [InlineData("training-compound")]
        [InlineData("depot-yard")]
        [InlineData("oil-depot")]
        public void Product_maps_split_into_four_tight_quadrants_with_every_surface_kept(string mapId)
        {
            var mesh = MapSolidsMesh.Build(ProductMapPlanner.Generate(mapId), mapId);
            var parts = MapSolidsQuadrants.Split(mesh);
            Assert.Equal(4, parts.Length);
            Assert.All(parts, p => Assert.NotNull(p)); // every product map has buildings in all four quadrants

            // Each piece lies inside its quadrant, so each renderer's bounds stay inside it.
            for (int q = 0; q < 4; q++)
                Assert.All(parts[q]!.Positions, p => Assert.True(Inside(p, q), $"{MapSolidsQuadrants.Names[q]} holds {p.X},{p.Z}"));

            // Surface area per material is unchanged (only sub-micro slivers may drop).
            var before = AreaBySlot(new[] { mesh });
            var after = AreaBySlot(parts.Select(p => p!));
            Assert.Equal(before.Keys.OrderBy(k => k), after.Keys.OrderBy(k => k));
            foreach (var slot in before.Keys) Assert.True(Math.Abs(before[slot] - after[slot]) <= before[slot] * 1e-5 + 1e-3, $"slot {slot}: {before[slot]} vs {after[slot]}");

            // Material slots keep the source order in every quadrant.
            var slotOrder = mesh.Submeshes.Select(s => s.MaterialSlot).ToList();
            foreach (var part in parts)
            {
                var slots = part!.Submeshes.Select(s => s.MaterialSlot).ToList();
                Assert.Equal(slots, slotOrder.Where(slots.Contains).ToList());
            }
        }

        [Fact]
        public void A_triangle_across_both_axes_is_clipped_with_interpolated_attributes()
        {
            // One flat triangle covering the origin, UV = world XZ, normal up, tangent +X.
            var p = new[] { new Float3(-4, 2, -3), new Float3(6, 2, -3), new Float3(1, 2, 5) };
            var mesh = new MeshData(p, p.Select(_ => new Float3(0, 1, 0)).ToArray(), p.Select(_ => new Float4(1, 0, 0, -1)).ToArray(),
                p.Select(v => new Float2(v.X, v.Z)).ToArray(), new uint[] { 0, 2, 1 }, new[] { new Submesh(0, 3, 5) });
            var parts = MapSolidsQuadrants.Split(mesh);
            Assert.All(parts, part => Assert.NotNull(part));
            double total = 0;
            for (int q = 0; q < 4; q++)
            {
                var part = parts[q]!;
                Assert.Equal((ushort)5, part.Submeshes.Single().MaterialSlot);
                for (int i = 0; i < part.Positions.Count; i++)
                {
                    Assert.True(Inside(part.Positions[i], q));
                    Assert.Equal(part.Positions[i].X, part.Uv[i].X, 4);
                    Assert.Equal(part.Positions[i].Z, part.Uv[i].Y, 4);
                    Assert.Equal(new Float3(0, 1, 0), part.Normals[i]);
                    Assert.Equal(-1f, part.Tangents[i].W);
                }
                foreach (var t in Triangles(part))
                {
                    total += MapSolidsQuadrants.Area(t.A, t.B, t.C);
                    // Winding kept: every piece faces the same way as the source triangle (0, 2, 1).
                    Assert.True(FacingY(t.A, t.B, t.C) * FacingY(p[0], p[2], p[1]) > 0, "winding flipped");
                }
            }
            Assert.Equal(MapSolidsQuadrants.Area(p[0], p[1], p[2]), total, 6);
        }

        [Fact]
        public void Neighbouring_triangles_cut_their_shared_edge_at_the_same_point()
        {
            // A quad crossing X = 0 split along its diagonal: both triangles cut the diagonal, walking it in opposite
            // directions; the cut vertices must match exactly so no crack opens along the line.
            var p = new[] { new Float3(-3.3f, 0, 1.7f), new Float3(5.1f, 0, 1.7f), new Float3(5.1f, 7.9f, 1.7f), new Float3(-3.3f, 7.9f, 1.7f) };
            var mesh = new MeshData(p, p.Select(_ => new Float3(0, 0, -1)).ToArray(), p.Select(_ => new Float4(1, 0, 0, 1)).ToArray(),
                p.Select(v => new Float2(v.X, v.Y)).ToArray(), new uint[] { 0, 2, 1, 0, 3, 2 }, new[] { new Submesh(0, 6, 0) });
            var parts = MapSolidsQuadrants.Split(mesh);
            foreach (var part in new[] { parts[2]!, parts[3]! })
            {
                var onLine = part.Positions.Where(v => v.X == 0f).Distinct().ToList();
                // The bottom edge, the diagonal and the top edge each meet X = 0 once: three distinct points, not four.
                Assert.Equal(3, onLine.Count);
            }
            var west = parts[2]!.Positions.Where(v => v.X == 0f).OrderBy(v => v.Y).ToList();
            var east = parts[3]!.Positions.Where(v => v.X == 0f).Distinct().OrderBy(v => v.Y).ToList();
            Assert.Equal(west.Distinct().ToList(), east);
        }

        [Fact]
        public void A_triangle_in_one_quadrant_is_kept_whole_and_the_others_are_null()
        {
            var mesh = new MeshData(
                new[] { new Float3(1, 0, -1), new Float3(2, 0, -1), new Float3(1, 1, -2) },
                new[] { new Float3(0, 1, 0), new Float3(0, 1, 0), new Float3(0, 1, 0) },
                new[] { new Float4(1, 0, 0, 1), new Float4(1, 0, 0, 1), new Float4(1, 0, 0, 1) },
                new[] { new Float2(0, 0), new Float2(1, 0), new Float2(0, 1) },
                new uint[] { 0, 1, 2 },
                new[] { new Submesh(0, 3, 7) });
            var parts = MapSolidsQuadrants.Split(mesh);
            Assert.Null(parts[0]); Assert.Null(parts[2]); Assert.Null(parts[3]);
            Assert.Equal(3, parts[1]!.Positions.Count);
            Assert.Equal(new Float2(1, 0), parts[1]!.Uv[1]);
            Assert.Equal((ushort)7, parts[1]!.Submeshes[0].MaterialSlot);
        }
    }
}
