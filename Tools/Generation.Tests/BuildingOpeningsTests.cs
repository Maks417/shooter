#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Shooter.Contracts;
using Shooter.Generation.Environment;
using Xunit;
using Xunit.Abstractions;

namespace Shooter.Generation.Tests
{
    /// <summary>ADR-158: door and window openings of site buildings and their joinery.</summary>
    public sealed class BuildingOpeningsTests
    {
        private static readonly string[] Maps = { "training-compound", "depot-yard", "oil-depot" };
        private readonly ITestOutputHelper output;
        public BuildingOpeningsTests(ITestOutputHelper output) { this.output = output; }

        [Fact]
        public void Every_map_has_doors_and_windows_and_each_opening_is_an_empty_hole()
        {
            foreach (var mapId in Maps)
            {
                var plan = ProductMapPlanner.Generate(mapId);
                var openings = BuildingOpenings.Find(plan);
                int doors = openings.Count(o => o.GroundDoor), windows = openings.Count(o => o.Window);
                var mesh = MapSolidsMesh.Build(plan, mapId);
                output.WriteLine($"{mapId}: openings={openings.Count} doors={doors} windows={windows} exterior={openings.Count(o => o.Outward != 0)} vertices={mesh.Positions.Count}");
                Assert.True(doors >= 10, mapId + " doors " + doors);
                Assert.True(windows >= 4, mapId + " windows " + windows);
                foreach (var o in openings)
                {
                    Assert.InRange(o.Width, 0.8f, 4.5f);
                    Assert.True(o.Top - o.Bottom >= 1f, mapId + " opening height");
                    Assert.InRange(o.Outward, -1, 1);
                    // No collision box stands in the hole (a neighbouring building's wall may lap a jamb by a quarter metre).
                    float clear = o.Width - 0.6f;
                    var size = o.AlongX ? new Float3(clear, o.Top - o.Bottom, o.Thickness) : new Float3(o.Thickness, o.Top - o.Bottom, clear);
                    foreach (var b in plan.CollisionBoxes)
                        Assert.False(Math.Abs(b.Center.X - o.Center.X) < (b.Size.X + size.X) * 0.5f - 0.02f
                            && Math.Abs(b.Center.Y - o.Center.Y) < (b.Size.Y + size.Y) * 0.5f - 0.02f
                            && Math.Abs(b.Center.Z - o.Center.Z) < (b.Size.Z + size.Z) * 0.5f - 0.02f, mapId + " box " + b.StableId + " in an opening " + (plan.Site!.TryGetBox(b.StableId, out var bi) ? bi.Role + "/" + bi.Host : "?") + $" size {b.Size.X:0.00}x{b.Size.Y:0.00}x{b.Size.Z:0.00} at {b.Center.X:0.0},{b.Center.Y:0.00},{b.Center.Z:0.0} opening {o.Building.Name} w{o.Width:0.0} {o.Bottom:0.00}-{o.Top:0.00} at {o.Center.X:0.0},{o.Center.Z:0.0}");
                }
                // Every ground-floor sill has its window.
                int sills = plan.CollisionBoxes.Count(CoverPropDressing.IsWindowSill);
                Assert.Equal(sills, openings.Count(o => o.Window && Math.Abs(o.Bottom - 1.05f) < 0.01f));
            }
        }

        [Fact]
        public void Joinery_never_enters_an_opening_or_a_collision_box_it_does_not_lie_on()
        {
            foreach (var mapId in Maps)
            {
                var plan = ProductMapPlanner.Generate(mapId);
                var openings = BuildingOpenings.Find(plan);
                var mesh = MapSolidsMesh.Build(plan, mapId);
                var slots = new HashSet<ushort>(mesh.Submeshes.Select(s => s.MaterialSlot));
                if (mapId == "oil-depot") Assert.DoesNotContain((ushort)MapSolidsMaterialRole.Woodwork, slots);
                else Assert.Contains((ushort)MapSolidsMaterialRole.Woodwork, slots);
                if (mapId == "oil-depot") continue;
                var wood = mesh.Submeshes.Single(s => s.MaterialSlot == (ushort)MapSolidsMaterialRole.Woodwork);
                for (uint i = wood.FirstIndex; i < wood.FirstIndex + wood.IndexCount; i++)
                {
                    var p = mesh.Positions[(int)mesh.Indices[(int)i]];
                    foreach (var o in openings)
                    {
                        float along = (o.AlongX ? p.X - o.Center.X : p.Z - o.Center.Z), across = (o.AlongX ? p.Z - o.Center.Z : p.X - o.Center.X);
                        bool inside = Math.Abs(along) < o.Width * 0.5f - 0.001f && p.Y > o.Bottom + 0.001f && p.Y < o.Top - 0.001f
                            && Math.Abs(across) < o.Thickness * 0.5f + 0.2f;
                        Assert.False(inside, mapId + " woodwork vertex inside an opening");
                    }
                }
            }
        }

        [Fact]
        public void Leaves_hang_only_outdoors_and_the_map_agnostic_build_has_no_joinery()
        {
            foreach (var mapId in Maps)
            {
                var plan = ProductMapPlanner.Generate(mapId);
                var assembly = new Shooter.Generation.MeshAssembly();
                int leaves = BuildingOpenings.Append(assembly, plan, mapId);
                output.WriteLine($"{mapId}: leaves={leaves} joineryVertices={assembly.VertexCount}");
                Assert.True(leaves >= 8, mapId + " leaves " + leaves);
                Assert.Equal(0, leaves % 2);
                var plain = MapSolidsMesh.Build(plan);
                Assert.DoesNotContain((ushort)MapSolidsMaterialRole.Woodwork, plain.Submeshes.Select(s => s.MaterialSlot));
                Assert.True(MapSolidsMesh.Build(plan, mapId).Positions.Count - plain.Positions.Count < 60000);
            }
        }

        [Fact]
        public void Plank_box_runs_boards_up_on_both_wall_directions()
        {
            // Boards run along U in the plank set, so U must follow Y on the broad faces.
            foreach (bool alongX in new[] { true, false })
            {
                var size = alongX ? new Float3(1.2f, 2.4f, 0.05f) : new Float3(0.05f, 2.4f, 1.2f);
                var box = BuildingSurfaces.PlankBox(size, alongX);
                int broad = 0;
                for (int i = 0; i < box.Positions.Count; i++)
                {
                    var n = box.Normals[i];
                    if (Math.Abs(alongX ? n.Z : n.X) < 0.99f) continue;
                    broad++;
                    Assert.Equal(box.Positions[i].Y + 1.2f, box.Uv[i].X, 4);
                }
                Assert.Equal(8, broad);
            }
        }
    }
}
