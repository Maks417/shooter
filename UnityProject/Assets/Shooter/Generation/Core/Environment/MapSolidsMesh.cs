#nullable enable
using System;
using System.Collections.Generic;
using Shooter.Contracts;

namespace Shooter.Generation.Environment
{
    /// <summary>
    /// T079-A: packaged map solids split by material role (structure/concrete, metal/cover, trim).
    /// Submesh MaterialSlot values match <see cref="MapSolidsMaterialRole"/>; empty roles are omitted.
    /// </summary>
    public enum MapSolidsMaterialRole : ushort
    {
        StructureConcrete = 0,
        MetalCover = 1,
        Trim = 2,
        DepotBlue = 3,
        OxidePaint = 4,
        Foundation = 5,
        /// <summary>Oil-depot white tank enamel (OilDepotDressing).</summary>
        TankWhite = 6,
        /// <summary>Oil-depot safety-yellow rails, ladders and gantry steel.</summary>
        SafetyYellow = 7,
        /// <summary>ADR-141: open water beyond a quay (Harbour); drawn with the Shooter/Water shader.</summary>
        Water = 8,
        /// <summary>ADR-157: brick building walls (<see cref="BuildingSurfaces"/>).</summary>
        BrickWall = 9,
        /// <summary>ADR-157: painted-plaster building walls.</summary>
        PlasterWall = 10,
        /// <summary>ADR-157: corrugated sheet steel on industrial sheds and oil-depot roofs.</summary>
        CorrugatedSteel = 11,
        /// <summary>ADR-157: clay roof tiles on pitched roofs.</summary>
        RoofTiles = 12,
        /// <summary>ADR-158: wooden door leaves, shutters and casings (<see cref="BuildingOpenings"/>).</summary>
        Woodwork = 13
    }

    /// <summary>Builds the combined map-solids mesh with metric UVs and role submeshes.</summary>
    public static class MapSolidsMesh
    {
        public const int MaxVisualVertices = 180000;

        public static bool IsCargoContainer(CollisionBox box) => box.Gameplay &&
            Math.Abs(box.Size.X - 6f) < .01f && Math.Abs(box.Size.Z - 2.5f) < .01f &&
            (Math.Abs(box.Size.Y - 2.6f) < .01f || Math.Abs(box.Size.Y - 5.2f) < .01f);

        /// <summary>
        /// Classifies a collision box into a packaged material role without mutating gameplay identity.
        /// Cover proxies / TagCover / cover-size heuristic → metal; thin non-gameplay architecture → trim;
        /// roofs and bulk structure (gameplay or visual) → concrete.
        /// </summary>
        public static ushort Classify(CollisionBox box, ISet<ulong>? coverStableIds = null)
        {
            if (IsCargoContainer(box))
                return (ushort)(Math.Abs(box.Center.X) < 25f ? MapSolidsMaterialRole.DepotBlue : MapSolidsMaterialRole.OxidePaint);
            if (box.SurfaceTag == ArenaBoxBuilder.TagCover) return (ushort)MapSolidsMaterialRole.MetalCover;
            if (coverStableIds != null && coverStableIds.Contains(box.StableId))
                return (ushort)MapSolidsMaterialRole.MetalCover;
            if (LooksLikeMetalCover(box)) return (ushort)MapSolidsMaterialRole.MetalCover;
            if (!box.Gameplay)
            {
                if (LooksLikeMetalProp(box)) return (ushort)MapSolidsMaterialRole.MetalCover;
                if (LooksLikeTrim(box)) return (ushort)MapSolidsMaterialRole.Trim;
                return (ushort)MapSolidsMaterialRole.StructureConcrete;
            }
            return (ushort)MapSolidsMaterialRole.StructureConcrete;
        }

        /// <summary>Same cover-size heuristic ProductMapView uses for metal overlays (presentation parity).</summary>
        public static bool LooksLikeMetalCover(CollisionBox box)
        {
            return box.Size.Y <= 1.6f && box.Size.Y >= 0.8f
                && box.Size.X <= 4f && box.Size.Z <= 4f
                && box.Size.X >= 0.6f && box.Size.Z >= 0.6f;
        }

        /// <summary>Thin rails, posts, and lamp stems that should read as metal on the baked solids mesh.</summary>
        public static bool LooksLikeMetalProp(CollisionBox box)
        {
            float minHoriz = Math.Min(box.Size.X, box.Size.Z);
            float maxHoriz = Math.Max(box.Size.X, box.Size.Z);
            // Tall thin posts / lamp stems.
            if (box.Size.Y >= 1.8f && minHoriz <= 0.35f && maxHoriz <= 0.45f) return true;
            // Low rails / corner castings / fence stubs (thin in one horizontal axis, short height).
            if (box.Size.Y <= 0.35f && minHoriz <= 0.22f && maxHoriz >= 0.4f) return true;
            return false;
        }

        /// <summary>Door/window frames, baseboards, curbs, and similar plaster-scale bands.</summary>
        public static bool LooksLikeTrim(CollisionBox box)
        {
            float minHoriz = Math.Min(box.Size.X, box.Size.Z);
            float maxHoriz = Math.Max(box.Size.X, box.Size.Z);
            if (box.Size.Y <= 0.45f && minHoriz <= 0.45f) return true;
            if (box.Size.Y <= 2.6f && minHoriz <= 0.18f && maxHoriz <= 4.5f) return true;
            return false;
        }

        public static HashSet<ulong> CoverStableIds(CompoundPlan plan)
        {
            if (plan == null) throw new ArgumentNullException(nameof(plan));
            var ids = new HashSet<ulong>();
            for (int i = 0; i < plan.Covers.Count; i++)
                ids.Add(plan.Covers[i].StableId);
            return ids;
        }

        /// <summary>
        /// Emits every collision box (gameplay + visual) so roofs/trim remain visible.
        /// Collision SGAF still filters gameplay-only elsewhere. UVs stay metric via PrimitiveGeometry.Box.
        /// </summary>
        public static MeshData Build(CompoundPlan plan) => Build(plan, null);

        /// <summary>
        /// Map-aware overload: arena features (vehicles, rolling stock, sandbags, fences) are drawn by
        /// <see cref="ArenaFeatureDressing"/> instead of their envelope box; <c>oil-depot</c> also replaces its square
        /// tank drums with round shells and appends <see cref="OilDepotDressing"/>. Collision boxes are never changed.
        /// </summary>
        public static MeshData Build(CompoundPlan plan, string? mapId)
        {
            if (plan == null) throw new ArgumentNullException(nameof(plan));
            bool oil = string.Equals(mapId, OilDepotDressing.MapId, StringComparison.Ordinal) && plan.Arena != null;
            if (plan.CollisionBoxes.Count == 0)
                return PrimitiveGeometry.Box(new Float3(1f, 1f, 1f), 0f, 1);

            var coverIds = CoverStableIds(plan);
            var assembly = new MeshAssembly();
            // ADR-157: the map-aware build dresses site-building walls and roofs in their own surfaces.
            SiteLayout? site = mapId != null ? plan.Site : null;
            for (int i = 0; i < plan.CollisionBoxes.Count; i++)
            {
                CollisionBox box = plan.CollisionBoxes[i];
                if (oil && OilDepotDressing.ReplacedByDressing(box)) continue;
                if (ArenaFeatureDressing.ReplacedByDressing(box, plan.Features)) continue;
                // ADR-156: licensed props (crates, bags, barrels, containers) are drawn by presentation instead.
                if (mapId != null && CoverPropDressing.Replaces(box)) continue;
                ushort slot = Classify(box, coverIds);
                bool dressedWall = false;
                // ADR-158: a window sill is cover by tag but part of its wall by look.
                bool sill = site != null && CoverPropDressing.IsWindowSill(box);
                if (site != null && (sill || slot == (ushort)MapSolidsMaterialRole.StructureConcrete) && BuildingSurfaces.IsWall(box)
                    && BuildingSurfaces.BuildingAt(site, box) is SiteBuilding building)
                {
                    slot = (ushort)BuildingSurfaces.WallRole(building, mapId!);
                    dressedWall = slot != (ushort)MapSolidsMaterialRole.StructureConcrete;
                }
                else if (sill) slot = (ushort)MapSolidsMaterialRole.StructureConcrete;
                // Small physical edge radii catch directional light instead of a razor-sharp blockout edge.
                float minimum = Math.Min(box.Size.X, Math.Min(box.Size.Y, box.Size.Z));
                float bevel = box.Gameplay && minimum >= .3f ? .015f : 0f;
                var local = dressedWall ? BuildingSurfaces.UprightBox(box.Size, bevel) : PrimitiveGeometry.Box(box.Size, bevel, 1);
                assembly.Add(local, box.Center, Quat.Identity, slot);
                if (IsCargoContainer(box)) AddCargoDetails(assembly, box);
                else if (box.Gameplay && box.Size.Y >= 2.35f &&
                    Math.Min(box.Size.X, box.Size.Z) <= 2.01f && Math.Max(box.Size.X, box.Size.Z) >= 3f)
                    AddWallDetails(assembly, box, joints: !dressedWall);
            }
            ArenaFeatureDressing.Append(assembly, plan.Features, licensedVehicles: mapId != null);
            if (plan.Site != null) SiteDressing.Append(assembly, plan, mapId);
            if (site != null) BuildingOpenings.Append(assembly, plan, mapId!);
            if (oil) OilDepotDressing.Append(assembly, plan);
            if (assembly.VertexCount > MaxVisualVertices)
                throw new InvalidOperationException("Architectural mesh exceeds the reviewed visual vertex budget.");
            return assembly.Build();
        }

        private static void Box(MeshAssembly mesh, Float3 center, Float3 size, MapSolidsMaterialRole role)
            => mesh.Add(PrimitiveGeometry.Box(size), center, Quat.Identity, (ushort)role);

        private static void AddWallDetails(MeshAssembly mesh, CollisionBox box, bool joints = true)
        {
            bool alongX = box.Size.X >= box.Size.Z;
            float length = alongX ? box.Size.X : box.Size.Z;
            float thickness = alongX ? box.Size.Z : box.Size.X;
            float foot = box.Center.Y - box.Size.Y * .5f;
            // Contacting bands extend only centimetres from the authoritative wall, never across openings.
            Float3 Dimensions(float run, float height, float depth) => alongX ? new Float3(run, height, depth) : new Float3(depth, height, run);
            Float3 At(float run, float height) => alongX ? new Float3(box.Center.X + run, height, box.Center.Z) : new Float3(box.Center.X, height, box.Center.Z + run);
            // ADR-103 depth-fight rule: every contacting detail face is separated from the wall (and from other details)
            // by at least MinDetailSeparation, so no two coplanar faces fight at distance or under scope magnification.
            const float sep = MinDetailSeparation;
            const float endRun = .11f;
            // Foundation band stops short of the end protections; its faces sit 12 mm proud of the wall.
            float bandRun = Math.Max(.5f, length - 2f * (endRun + .01f));
            Box(mesh, At(0, foot + .22f), Dimensions(bandRun, .44f, thickness + .024f), MapSolidsMaterialRole.Foundation);
            // Top trim caps the wall: its top sits above the wall top and its ends overhang the end protections.
            float trimHeight = .13f + sep;
            Box(mesh, At(0, foot + box.Size.Y + sep - trimHeight * .5f), Dimensions(length + 4f * sep, trimHeight, thickness + .05f), MapSolidsMaterialRole.Trim);
            int panels = Math.Max(1, (int)Math.Ceiling(length / 3.2f));
            float jointBottom = foot + .44f, jointTop = foot + box.Size.Y - .13f;
            // ADR-157: brick, plaster and sheet-steel walls have no concrete panel joints.
            for (int i = 1; joints && i < panels && jointTop > jointBottom + .1f; i++)
            {
                float run = -length * .5f + length * i / panels;
                // Narrow expansion joints run between band and trim so they never share a plane with either.
                Box(mesh, At(run, (jointBottom + jointTop) * .5f), Dimensions(.025f, jointTop - jointBottom, thickness + .02f), MapSolidsMaterialRole.Foundation);
            }
            // Wall-end protection wraps the end face: its outer face sits proud of the wall end, never coplanar with it.
            foreach (float end in new[] { -1f, 1f })
                Box(mesh, At(end * (length * .5f - endRun * .5f + sep), foot + box.Size.Y * .5f - .03f), Dimensions(endRun, box.Size.Y - .2f, thickness + .03f), MapSolidsMaterialRole.Trim);
        }

        /// <summary>ADR-103: minimum gap between any two parallel detail faces (metres).</summary>
        public const float MinDetailSeparation = .008f;

        private static void AddCargoDetails(MeshAssembly mesh, CollisionBox box)
        {
            var c = box.Center;
            float foot = c.Y - box.Size.Y * .5f;
            int tiers = box.Size.Y > 3f ? 2 : 1;
            for (int tier = 0; tier < tiers; tier++)
            {
                float y = foot + tier * 2.6f;
                foreach (float side in new[] { -1f, 1f })
                {
                    // Long corrugated steel sides, with clear top/bottom perimeter rails.
                    for (int rib = 0; rib < 11; rib++)
                        Box(mesh, new Float3(c.X - 2.7f + rib * .54f, y + 1.3f, c.Z + side * 1.26f),
                            new Float3(.055f, 2.32f, .035f), MapSolidsMaterialRole.MetalCover);
                    foreach (float height in new[] { .09f, 2.51f })
                        Box(mesh, new Float3(c.X, y + height, c.Z + side * 1.26f), new Float3(5.94f, .13f, .05f), MapSolidsMaterialRole.MetalCover);
                    // Door seam and locking bars on the short ends.
                    Box(mesh, new Float3(c.X + side * 3.007f, y + 1.3f, c.Z), new Float3(.025f, 2.4f, .035f), MapSolidsMaterialRole.Foundation);
                    foreach (float door in new[] { -.62f, .62f })
                    {
                        Box(mesh, new Float3(c.X + side * 3.018f, y + 1.3f, c.Z + door), new Float3(.04f, 2.24f, .045f), MapSolidsMaterialRole.MetalCover);
                        Box(mesh, new Float3(c.X + side * 3.028f, y + 1.04f, c.Z + door + .12f), new Float3(.045f, .055f, .28f), MapSolidsMaterialRole.MetalCover);
                    }
                }
            }
        }
    }
}
