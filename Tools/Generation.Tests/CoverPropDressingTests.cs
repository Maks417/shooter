using System;
using System.Linq;
using Shooter.Contracts;
using Shooter.Generation.Environment;
using Xunit;

namespace Shooter.Generation.Tests
{
    /// <summary>ADR-156: block cover is laid out as licensed props inside its own collision box.</summary>
    public sealed class CoverPropDressingTests
    {
        private static readonly string[] Maps = { "depot-yard", "oil-depot", "training-compound" };

        /// <summary>The boxes props draw: block cover no arena or Oil Depot dressing already draws (the presentation rule).</summary>
        private static System.Collections.Generic.List<CollisionBox> Dressed(string mapId, CompoundPlan plan)
        {
            var published = MapPresentationFeatures.DressedBoxIds(mapId, plan);
            return plan.CollisionBoxes.Where(b => CoverPropDressing.IsBlock(b) && !published.Contains(b.StableId)).ToList();
        }

        [Fact]
        public void Every_product_map_dresses_block_cover()
        {
            foreach (string mapId in Maps)
            {
                var plan = ProductMapPlanner.Generate(mapId);
                var dressed = Dressed(mapId, plan);
                Assert.InRange(dressed.Count, 6, 20);
                foreach (var box in dressed)
                {
                    Assert.True(box.Gameplay && box.SurfaceTag == ArenaBoxBuilder.TagCover);
                    Assert.True(Math.Min(box.Size.X, box.Size.Z) >= 1f);
                }
            }
        }

        [Fact]
        public void Props_stay_inside_the_collision_box_and_fill_its_height()
        {
            foreach (string mapId in Maps)
                foreach (var box in Dressed(mapId, ProductMapPlanner.Generate(mapId)))
                {
                    var props = CoverPropDressing.Layout(box);
                    Assert.InRange(props.Count, 1, 48);
                    float top = float.MinValue;
                    foreach (var prop in props)
                    {
                        Assert.Same(CoverPropDressing.ModelFor(box), prop.Model);
                        bool turned = Math.Abs(prop.YawDegrees % 180f - 90f) < 0.01f;
                        bool barrel = prop.Model.Layout == CoverPropLayout.Barrels;
                        float halfX = (barrel ? prop.Size.X : turned ? prop.Size.Z : prop.Size.X) * 0.5f;
                        float halfZ = (barrel ? prop.Size.Z : turned ? prop.Size.X : prop.Size.Z) * 0.5f;
                        Assert.True(prop.Center.X - halfX >= box.Center.X - box.Size.X * 0.5f - 0.001f && prop.Center.X + halfX <= box.Center.X + box.Size.X * 0.5f + 0.001f);
                        Assert.True(prop.Center.Z - halfZ >= box.Center.Z - box.Size.Z * 0.5f - 0.001f && prop.Center.Z + halfZ <= box.Center.Z + box.Size.Z * 0.5f + 0.001f);
                        Assert.True(prop.Center.Y - prop.Size.Y * 0.5f >= box.Center.Y - box.Size.Y * 0.5f - 0.001f);
                        top = Math.Max(top, prop.Center.Y + prop.Size.Y * 0.5f);
                    }
                    Assert.Equal(box.Center.Y + box.Size.Y * 0.5f, top, 3);
                }
        }

        [Fact]
        public void Props_are_stretched_by_at_most_a_third()
        {
            foreach (string mapId in Maps)
                foreach (var box in Dressed(mapId, ProductMapPlanner.Generate(mapId)))
                    foreach (var prop in CoverPropDressing.Layout(box))
                    {
                        float x = prop.Model.Size.X, y = prop.Model.Size.Y, z = prop.Model.Size.Z;
                        float sx = prop.Size.X / x, sy = prop.Size.Y / y, sz = prop.Size.Z / z;
                        float most = Math.Max(sx, Math.Max(sy, sz)), least = Math.Min(sx, Math.Min(sy, sz));
                        Assert.True(most / least <= 1.34f, $"{mapId} {prop.Model} {box.Size.X}x{box.Size.Y}x{box.Size.Z}: {sx:0.00} {sy:0.00} {sz:0.00}");
                    }
        }

        [Fact]
        public void Packaged_solids_omit_the_dressed_boxes_and_the_layout_is_deterministic()
        {
            foreach (string mapId in Maps)
            {
                var plan = ProductMapPlanner.Generate(mapId);
                int plain = MapSolidsMesh.Build(plan).Positions.Count, packaged = MapSolidsMesh.Build(plan, mapId).Positions.Count;
                Assert.NotEqual(plain, packaged);
                var box = Dressed(mapId, plan)[0];
                var a = CoverPropDressing.Layout(box); var b = CoverPropDressing.Layout(box);
                Assert.Equal(a.Count, b.Count);
                for (int i = 0; i < a.Count; i++) { Assert.Equal(a[i].Center.X, b[i].Center.X); Assert.Equal(a[i].YawDegrees, b[i].YawDegrees); }
            }
            Assert.Empty(CoverPropDressing.Layout(new CollisionBox(1, 1, ArenaBoxBuilder.TagCover, new Float3(0f, 0.55f, 0f), new Float3(0.8f, 1.1f, 1.6f), true)));
        }

        [Fact]
        public void Cargo_boxes_become_one_container_per_level_and_window_sills_are_never_props()
        {
            // ADR-158: a thin cover slab is a window sill; it used to be drawn as a concrete barrier.
            var slab = new CollisionBox(7, 7, ArenaBoxBuilder.TagCover, new Float3(3f, 0.55f, 1f), new Float3(1.6f, 1.1f, 0.4f), true);
            Assert.True(CoverPropDressing.IsWindowSill(slab));
            Assert.False(CoverPropDressing.Replaces(slab));
            Assert.Empty(CoverPropDressing.Layout(slab));

            var stacked = new CollisionBox(8, 8, ArenaBoxBuilder.TagSolid, new Float3(-9.2f, 2.6f, -20.5f), new Float3(6f, 5.2f, 2.5f), true);
            Assert.True(MapSolidsMesh.IsCargoContainer(stacked));
            var containers = CoverPropDressing.Layout(stacked);
            Assert.Equal(2, containers.Count);
            Assert.All(containers, c => { Assert.Same(CoverPropCatalog.Container, c.Model); Assert.Equal(2.6f, c.Size.Y, 3); Assert.Equal(6f, c.Size.Z, 3); });
            Assert.Equal(1.3f, containers[0].Center.Y, 3); Assert.Equal(3.9f, containers[1].Center.Y, 3);

            int sills = 0, cargo = 0;
            foreach (string mapId in Maps)
            {
                var plan = ProductMapPlanner.Generate(mapId);
                foreach (var box in plan.CollisionBoxes)
                {
                    if (MapSolidsMesh.IsCargoContainer(box)) cargo++;
                    bool wallCover = box.SurfaceTag == ArenaBoxBuilder.TagCover && plan.Site!.TryGetBox(box.StableId, out var info) && info.Role == SiteRole.Wall;
                    // The shape test presentation uses agrees with the site plan: sill-shaped cover is wall cover and nothing else is.
                    Assert.Equal(wallCover, CoverPropDressing.IsWindowSill(box));
                    if (wallCover) sills++;
                }
            }
            Assert.True(sills >= 20, "sills " + sills);
            Assert.True(cargo >= 4, "containers " + cargo);
        }

        [Fact]
        public void The_catalog_keeps_the_shipped_choice_order_and_every_id_once()
        {
            // Appending a row re-deals which block shows which model; these four in this order are the 0.3.x maps.
            Assert.Equal(new[] { "wooden_crate_02", "cement_bag", "barrel_01", "barrel_03" }, CoverPropCatalog.Cover.Select(m => m.ModelName).Take(4));
            Assert.All(CoverPropCatalog.Cover, m => Assert.True(m.Layout == CoverPropLayout.Stack || m.Layout == CoverPropLayout.Barrels, m.Id));
            Assert.Equal(CoverPropLayout.Container, CoverPropCatalog.Container.Layout);
            Assert.True(CoverPropCatalog.Container.Metal);
            var all = CoverPropCatalog.All.ToList();
            Assert.Equal(all.Count, all.Select(m => m.Id).Distinct().Count());
            foreach (ArenaFeatureKind kind in Enum.GetValues(typeof(ArenaFeatureKind)))
                Assert.Equal(CoverPropCatalog.TryGetVehicle(kind, out var vehicle), CoverPropDressing.LicensedVehicle(kind));
            Assert.True(CoverPropCatalog.TryGetVehicle(ArenaFeatureKind.Trailer, out var trailer) && trailer.TurnDegrees == 90f && trailer.Layout == CoverPropLayout.Vehicle);
        }

        [Fact]
        public void A_licensed_vehicle_fills_its_envelope_front_first_and_is_left_out_of_the_packaged_solids()
        {
            var truck = CoverPropDressing.Vehicle(ArenaFeatureKind.Truck, new Float3(4f, 1.4f, -15f), new Float3(6f, 2.8f, 2.4f), -1f);
            Assert.Equal("ural_4320", truck.Model.ModelName);
            Assert.Equal(2.4f, truck.Size.X, 3); Assert.Equal(6f, truck.Size.Z, 3);
            Assert.Equal(270f, truck.YawDegrees, 3);
            var trailer = CoverPropDressing.Vehicle(ArenaFeatureKind.Trailer, new Float3(0f, 1.3f, 0f), new Float3(2.4f, 2.6f, 6f), 1f);
            Assert.Equal(0f, trailer.YawDegrees, 3);
            Assert.Equal("fuel_truck", CoverPropDressing.Vehicle(ArenaFeatureKind.Tanker, default, new Float3(9f, 3.2f, 2.6f), 1f).Model.ModelName);
            Assert.Throws<ArgumentOutOfRangeException>(() => CoverPropDressing.Vehicle(ArenaFeatureKind.Tank, default, new Float3(1f, 1f, 1f), 1f));

            var plan = ProductMapPlanner.Generate("depot-yard");
            var with = new MeshAssembly(); ArenaFeatureDressing.Append(with, plan.Features);
            var without = new MeshAssembly(); ArenaFeatureDressing.Append(without, plan.Features, licensedVehicles: true);
            Assert.True(without.VertexCount < with.VertexCount);
            Assert.True(without.VertexCount > 0, "cargo and booths are still code-drawn");
        }
    }
}
