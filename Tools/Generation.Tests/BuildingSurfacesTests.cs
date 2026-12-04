#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Shooter.Contracts;
using Shooter.Generation.Environment;
using Xunit;

namespace Shooter.Generation.Tests
{
    /// <summary>ADR-157: building walls and pitched roofs carry their own surfaces in the map-aware solids.</summary>
    public sealed class BuildingSurfacesTests
    {
        private static readonly string[] Maps = { "training-compound", "depot-yard", "oil-depot" };
        private const ushort Brick = (ushort)MapSolidsMaterialRole.BrickWall, Plaster = (ushort)MapSolidsMaterialRole.PlasterWall,
            Steel = (ushort)MapSolidsMaterialRole.CorrugatedSteel, Tiles = (ushort)MapSolidsMaterialRole.RoofTiles;

        private static HashSet<ushort> Slots(MeshData mesh) => new HashSet<ushort>(mesh.Submeshes.Select(s => s.MaterialSlot));

        [Trait("Speed", "Slow")]
        [Fact]
        public void Each_map_carries_its_building_surfaces_and_the_map_agnostic_build_carries_none()
        {
            foreach (var mapId in Maps)
            {
                var plan = ProductMapPlanner.Generate(mapId);
                var slots = Slots(MapSolidsMesh.Build(plan, mapId));
                Assert.Contains(Brick, slots);
                Assert.Contains(Plaster, slots);
                if (mapId == "training-compound") Assert.DoesNotContain(Steel, slots); else Assert.Contains(Steel, slots);
                if (mapId == "oil-depot") Assert.DoesNotContain(Tiles, slots); else Assert.Contains(Tiles, slots);
                var plain = Slots(MapSolidsMesh.Build(plan));
                Assert.All(new[] { Brick, Plaster, Steel, Tiles }, slot => Assert.DoesNotContain(slot, plain));
            }
        }

        [Trait("Speed", "Slow")]
        [Fact]
        public void Dressed_walls_keep_every_vertex_position_of_the_plain_build()
        {
            // Only slots and UVs change; the one geometry difference is that dressed walls drop their expansion joints.
            foreach (var mapId in Maps)
            {
                var plan = ProductMapPlanner.Generate(mapId);
                var dressed = MapSolidsMesh.Build(plan, mapId);
                var set = new HashSet<(float, float, float)>(dressed.Positions.Select(p => (p.X, p.Y, p.Z)));
                foreach (var box in plan.CollisionBoxes.Where(b => BuildingSurfaces.IsWall(b) && BuildingSurfaces.BuildingAt(plan.Site!, b) != null))
                {
                    float least = Math.Min(box.Size.X, Math.Min(box.Size.Y, box.Size.Z));
                    var local = BuildingSurfaces.UprightBox(box.Size, box.Gameplay && least >= 0.3f ? 0.015f : 0f);
                    foreach (var p in local.Positions)
                        Assert.True(set.Contains((p.X + box.Center.X, p.Y + box.Center.Y, p.Z + box.Center.Z)), mapId + " wall " + box.StableId);
                }
            }
        }

        [Fact]
        public void A_mirrored_twin_wears_the_same_walls_and_roof_as_its_original()
        {
            foreach (var mapId in Maps)
            {
                var site = ProductMapPlanner.Generate(mapId).Site!;
                var byName = site.Buildings.ToDictionary(b => b.Name);
                int twins = 0;
                foreach (var b in site.Buildings)
                {
                    if (!byName.TryGetValue(b.Name + "'", out var twin)) continue;
                    twins++;
                    Assert.Equal(BuildingSurfaces.WallRole(b, mapId), BuildingSurfaces.WallRole(twin, mapId));
                    Assert.Equal(BuildingSurfaces.RoofRole(b, mapId), BuildingSurfaces.RoofRole(twin, mapId));
                }
                Assert.True(twins > 0);
            }
        }

        [Fact]
        public void Old_town_mixes_brick_and_plaster_and_industrial_sheds_are_sheet_steel()
        {
            var town = ProductMapPlanner.Generate("training-compound").Site!;
            var roles = town.Buildings.Select(b => BuildingSurfaces.WallRole(b, "training-compound")).ToList();
            Assert.True(roles.Count(r => r == MapSolidsMaterialRole.BrickWall) >= 4);
            Assert.True(roles.Count(r => r == MapSolidsMaterialRole.PlasterWall) >= 4);
            Assert.DoesNotContain(MapSolidsMaterialRole.CorrugatedSteel, roles);
            var harbour = ProductMapPlanner.Generate("depot-yard").Site!;
            Assert.All(harbour.Buildings.Where(b => b.Kind == SiteBuildingKind.Shed),
                b => Assert.Equal(MapSolidsMaterialRole.CorrugatedSteel, BuildingSurfaces.WallRole(b, "depot-yard")));
        }

        [Theory]
        [InlineData(0f)]
        [InlineData(0.015f)]
        public void Upright_box_runs_u_along_every_side_face_and_v_up(float bevel)
        {
            var size = new Float3(0.4f, 5f, 8f);
            var box = BuildingSurfaces.UprightBox(size, bevel);
            int sides = 0;
            for (int i = 0; i < box.Positions.Count; i++)
            {
                var n = box.Normals[i]; var p = box.Positions[i]; var t = box.Tangents[i];
                if (Math.Abs(n.X) > 0.99f)
                {
                    sides++;
                    Assert.Equal(p.Z + size.Z * 0.5f, box.Uv[i].X, 4);
                    Assert.Equal(p.Y + size.Y * 0.5f, box.Uv[i].Y, 4);
                    Assert.Equal(1f, t.Z, 3);
                    // Bitangent = cross(normal, tangent) * w must point up, where V grows.
                    Assert.Equal(1f, -n.X * t.Z * t.W, 3);
                }
                else if (Math.Abs(n.Z) > 0.99f)
                {
                    Assert.Equal(p.X + size.X * 0.5f, box.Uv[i].X, 4);
                    Assert.Equal(p.Y + size.Y * 0.5f, box.Uv[i].Y, 4);
                }
            }
            Assert.True(sides >= 8);
        }

        [Fact]
        public void Roof_slab_runs_u_along_the_ridge_and_can_reverse_v()
        {
            var alongX = new Float3(10f, 0.16f, 4f);
            var slab = BuildingSurfaces.RoofSlab(alongX, ridgeAlongX: true, flipV: false);
            var flipped = BuildingSurfaces.RoofSlab(alongX, ridgeAlongX: true, flipV: true);
            var alongZ = BuildingSurfaces.RoofSlab(new Float3(4f, 0.16f, 10f), ridgeAlongX: false, flipV: false);
            int tops = 0;
            for (int i = 0; i < slab.Positions.Count; i++)
            {
                if (slab.Normals[i].Y < 0.99f) continue;
                tops++;
                Assert.Equal(slab.Positions[i].X + 5f, slab.Uv[i].X, 4);
                Assert.Equal(slab.Positions[i].Z + 2f, slab.Uv[i].Y, 4);
                Assert.Equal(-slab.Uv[i].Y, flipped.Uv[i].Y, 4);
                Assert.Equal(-slab.Tangents[i].W, flipped.Tangents[i].W, 4);
                Assert.Equal(alongZ.Positions[i].Z + 5f, alongZ.Uv[i].X, 4);
                Assert.Equal(alongZ.Positions[i].X + 2f, alongZ.Uv[i].Y, 4);
            }
            Assert.Equal(4, tops);
        }
    }
}
