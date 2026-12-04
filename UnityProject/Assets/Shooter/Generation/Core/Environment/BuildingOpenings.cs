#nullable enable
using System;
using System.Collections.Generic;
using Shooter.Contracts;
using Shooter.Generation;

namespace Shooter.Generation.Environment
{
    /// <summary>One door or window opening in a site-building wall, found from the wall's lintel and sill boxes.</summary>
    public readonly struct WallOpening
    {
        public WallOpening(SiteBuilding building, Float3 center, float width, float bottom, float top, float thickness, bool alongX, int outward)
        {
            Building = building; Center = center; Width = width; Bottom = bottom; Top = top; Thickness = thickness; AlongX = alongX; Outward = outward;
        }
        public SiteBuilding Building { get; }
        /// <summary>Centre of the hole: on the wall's centre line, halfway between <see cref="Bottom"/> and <see cref="Top"/>.</summary>
        public Float3 Center { get; }
        public float Width { get; }
        public float Bottom { get; }
        public float Top { get; }
        public float Thickness { get; }
        /// <summary>The wall runs along X (its faces look along Z).</summary>
        public bool AlongX { get; }
        /// <summary>+1 or -1: the side of the wall that faces outdoors, along Z for an X wall and along X for a Z wall; 0 for an interior partition.</summary>
        public int Outward { get; }
        public bool GroundDoor => Bottom <= 0.01f;
        /// <summary>A window: it starts above the floor and is too low to walk through.</summary>
        public bool Window => !GroundDoor && Top - Bottom < 1.9f;
    }

    /// <summary>
    /// ADR-158: finds the door and window openings of site buildings and dresses them with casings, sill boards,
    /// shutters and door leaves in the map-aware solids. Everything drawn lies on the wall faces beside or around an
    /// opening, never inside it, so what is drawn never narrows what a player or a bullet passes through. Collision,
    /// navigation and the plan are unchanged.
    /// </summary>
    public static class BuildingOpenings
    {
        public const float CasingWidth = 0.12f, CasingProud = 0.04f, LeafThickness = 0.05f, LeafGap = 0.03f;

        private static bool Same(float a, float b) => Math.Abs(a - b) <= 0.011f;

        /// <summary>Openings in a stable order (the order of their lintel boxes in the plan).</summary>
        public static List<WallOpening> Find(CompoundPlan plan)
        {
            if (plan == null) throw new ArgumentNullException(nameof(plan));
            var result = new List<WallOpening>();
            var site = plan.Site;
            if (site == null) return result;
            var buildings = new Dictionary<string, SiteBuilding>(StringComparer.Ordinal);
            for (int i = 0; i < site.Buildings.Count; i++) buildings[site.Buildings[i].Name] = site.Buildings[i];
            var walls = new List<CollisionBox>();
            var hosts = new List<SiteBuilding>();
            for (int i = 0; i < plan.CollisionBoxes.Count; i++)
            {
                var box = plan.CollisionBoxes[i];
                if (site.TryGetBox(box.StableId, out var info) && info.Role == SiteRole.Wall && info.HostKind == SiteHostKind.Building
                    && buildings.TryGetValue(info.Host, out var host) && Math.Min(box.Size.X, box.Size.Z) <= BuildingSurfaces.MaxWallThickness)
                { walls.Add(box); hosts.Add(host); }
            }
            for (int i = 0; i < walls.Count; i++)
            {
                var lintel = walls[i];
                float lintelBottom = lintel.Center.Y - lintel.Size.Y * 0.5f;
                bool alongX = lintel.Size.X >= lintel.Size.Z;
                float width = alongX ? lintel.Size.X : lintel.Size.Z, thickness = alongX ? lintel.Size.Z : lintel.Size.X;
                // A lintel hangs over its opening; a wall segment stands on the ground or on a floor.
                if (lintelBottom < 1.5f || width > 4.5f) continue;
                float bottom = 0f; bool blocked = false;
                for (int j = 0; j < walls.Count; j++)
                {
                    if (j == i) continue;
                    var below = walls[j];
                    if (!Same(below.Center.X, lintel.Center.X) || !Same(below.Center.Z, lintel.Center.Z)) continue;
                    if (!Same(below.Size.X, lintel.Size.X) || !Same(below.Size.Z, lintel.Size.Z)) continue;
                    float top = below.Center.Y + below.Size.Y * 0.5f;
                    if (top > lintelBottom + 0.01f) continue; // a box above this lintel
                    if (top >= lintelBottom - 0.3f) blocked = true; // closed: no hole between the two
                    bottom = Math.Max(bottom, top);
                }
                if (blocked) continue;
                // A hole that another box stands in (the pillar of a window above lapping a door) gets no joinery.
                // A neighbouring wall may lap a jamb by up to 0.3 m.
                float holeY = (bottom + lintelBottom) * 0.5f, holeHeight = lintelBottom - bottom, clear = width - 0.6f;
                bool obstructed = clear <= 0f;
                for (int j = 0; j < plan.CollisionBoxes.Count && !obstructed; j++)
                {
                    var other = plan.CollisionBoxes[j];
                    obstructed = Math.Abs(other.Center.X - lintel.Center.X) < (other.Size.X + (alongX ? clear : thickness)) * 0.5f - 0.02f
                        && Math.Abs(other.Center.Y - holeY) < (other.Size.Y + holeHeight) * 0.5f - 0.02f
                        && Math.Abs(other.Center.Z - lintel.Center.Z) < (other.Size.Z + (alongX ? thickness : clear)) * 0.5f - 0.02f;
                }
                if (obstructed) continue;
                var r = hosts[i].Footprint;
                float line = alongX ? lintel.Center.Z : lintel.Center.X;
                float low = alongX ? r.MinZ : r.MinX, high = alongX ? r.MaxZ : r.MaxX;
                int outward = Math.Abs(line - low) <= thickness ? -1 : Math.Abs(line - high) <= thickness ? 1 : 0;
                result.Add(new WallOpening(hosts[i], new Float3(lintel.Center.X, (bottom + lintelBottom) * 0.5f, lintel.Center.Z),
                    width, bottom, lintelBottom, thickness, alongX, outward));
            }
            return result;
        }

        /// <summary>Wooden joinery on brick, plaster and stone buildings off the oil depot; painted steel elsewhere.</summary>
        public static bool Wooden(SiteBuilding building, string mapId) =>
            !string.Equals(mapId, OilDepotDressing.MapId, StringComparison.Ordinal)
            && BuildingSurfaces.WallRole(building, mapId) != MapSolidsMaterialRole.CorrugatedSteel;

        /// <summary>Appends the joinery of every opening; returns how many shutter or door leaves were hung.</summary>
        public static int Append(MeshAssembly mesh, CompoundPlan plan, string mapId)
        {
            if (mesh == null) throw new ArgumentNullException(nameof(mesh));
            var openings = Find(plan);
            int leaves = 0;
            for (int i = 0; i < openings.Count; i++)
            {
                var o = openings[i];
                bool wood = Wooden(o.Building, mapId);
                var frame = wood ? MapSolidsMaterialRole.Woodwork : MapSolidsMaterialRole.MetalCover;
                var leaf = wood ? MapSolidsMaterialRole.Woodwork : MapSolidsMaterialRole.OxidePaint;
                for (int side = -1; side <= 1; side += 2)
                {
                    // Casing on both faces: jambs, head and, for a window, a sill board.
                    float casingTop = o.Top + CasingWidth;
                    foreach (int end in new[] { -1, 1 })
                        Add(mesh, o, side, end * (o.Width + CasingWidth) * 0.5f, (o.Bottom + casingTop) * 0.5f, CasingWidth, casingTop - o.Bottom, CasingProud, 0f, frame, false);
                    Add(mesh, o, side, 0f, o.Top + CasingWidth * 0.5f, o.Width, CasingWidth, CasingProud, 0f, frame, false);
                    if (!o.GroundDoor)
                        Add(mesh, o, side, 0f, o.Bottom - 0.03f, o.Width + 2f * CasingWidth + 0.1f, 0.06f, CasingProud + 0.06f, 0f, frame, false);
                    if (side != o.Outward) continue;
                    // Outdoors: a pair of open shutters or door leaves folded back flat against the wall.
                    bool shutters = o.Window && wood, doors = o.GroundDoor;
                    if (!shutters && !doors) continue;
                    float leafWidth = o.Width * 0.5f, height = o.Top - o.Bottom - (doors ? 0.04f : 0f);
                    float reach = o.Width * 0.5f + CasingWidth + leafWidth * 0.5f;
                    float y = doors ? 0.02f + height * 0.5f : (o.Bottom + o.Top) * 0.5f;
                    if (!Free(plan, openings, i, side, -reach, y, leafWidth, height) || !Free(plan, openings, i, side, reach, y, leafWidth, height)) continue;
                    foreach (int end in new[] { -1, 1 })
                    {
                        Add(mesh, o, side, end * reach, y, leafWidth - 0.02f, height, LeafThickness, LeafGap, leaf, true);
                        leaves++;
                    }
                }
            }
            return leaves;
        }

        /// <summary>World centre and size of a slab lying on one face of the opening's wall.</summary>
        private static void Slab(WallOpening o, int side, float along, float y, float run, float height, float depth, float gap, out Float3 center, out Float3 size)
        {
            float off = side * (o.Thickness * 0.5f + gap + depth * 0.5f);
            center = o.AlongX ? new Float3(o.Center.X + along, y, o.Center.Z + off) : new Float3(o.Center.X + off, y, o.Center.Z + along);
            size = o.AlongX ? new Float3(run, height, depth) : new Float3(depth, height, run);
        }

        private static void Add(MeshAssembly mesh, WallOpening o, int side, float along, float y, float run, float height, float depth, float gap,
            MapSolidsMaterialRole role, bool planks)
        {
            // Casings sink a centimetre into the wall so no face is coplanar with it; leaves stand clear of it.
            float sink = gap > 0f ? 0f : 0.01f;
            Slab(o, side, along, y, run, height, depth + sink, gap - sink, out var center, out var size);
            var box = planks ? BuildingSurfaces.PlankBox(size, o.AlongX) : BuildingSurfaces.UprightBox(size);
            mesh.Add(box, center, Quat.Identity, (ushort)role);
        }

        /// <summary>True when a leaf beside opening <paramref name="index"/> meets no other opening and no collision box.</summary>
        private static bool Free(CompoundPlan plan, List<WallOpening> openings, int index, int side, float along, float y, float run, float height)
        {
            var o = openings[index];
            Slab(o, side, along, y, run, height, LeafThickness, LeafGap, out var c, out var s);
            float lo = (o.AlongX ? c.X : c.Z) - run * 0.5f, hi = lo + run;
            var r = o.Building.Footprint;
            if (lo < (o.AlongX ? r.MinX : r.MinZ) || hi > (o.AlongX ? r.MaxX : r.MaxZ)) return false;
            for (int i = 0; i < openings.Count; i++)
            {
                var other = openings[i];
                if (i == index || other.AlongX != o.AlongX) continue;
                if (Math.Abs((o.AlongX ? other.Center.Z : other.Center.X) - (o.AlongX ? o.Center.Z : o.Center.X)) > o.Thickness) continue;
                if (other.Top <= y - height * 0.5f || other.Bottom >= y + height * 0.5f) continue;
                float a = (o.AlongX ? other.Center.X : other.Center.Z), half = other.Width * 0.5f + CasingWidth;
                if (a + half > lo && a - half < hi) return false;
            }
            const float e = 0.005f;
            for (int i = 0; i < plan.CollisionBoxes.Count; i++)
            {
                var b = plan.CollisionBoxes[i];
                if (Math.Abs(b.Center.X - c.X) < (b.Size.X + s.X) * 0.5f - e && Math.Abs(b.Center.Y - c.Y) < (b.Size.Y + s.Y) * 0.5f - e
                    && Math.Abs(b.Center.Z - c.Z) < (b.Size.Z + s.Z) * 0.5f - e) return false;
            }
            return true;
        }
    }
}
