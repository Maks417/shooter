#nullable enable
using System;
using System.Collections.Generic;
using Shooter.Contracts;
using Shooter.Generation;

namespace Shooter.Generation.Environment
{
    /// <summary>
    /// ADR-157: which surface a site building's walls and pitched roof carry in the map-aware solids
    /// (<see cref="MapSolidsMesh.Build(CompoundPlan, string)"/>). A pure function of the building and the map id, so
    /// the plan, collision and every package schema are unchanged; only material slots and wall UVs differ.
    /// </summary>
    public static class BuildingSurfaces
    {
        public const string OldTownMapId = "training-compound";

        /// <summary>Thickest box still read as a wall, sill or lintel (site walls are 0.4 m).</summary>
        public const float MaxWallThickness = 0.61f;

        /// <summary>
        /// A structural box thin enough across to be a wall segment rather than a floor or roof slab, or (ADR-158) the
        /// low cover-tagged sill under a ground-floor window.
        /// </summary>
        public static bool IsWall(CollisionBox box) =>
            (box.SurfaceTag == ArenaBoxBuilder.TagSolid || CoverPropDressing.IsWindowSill(box))
            && Math.Min(box.Size.X, box.Size.Z) <= MaxWallThickness && box.Size.Y >= 0.3f;

        /// <summary>The site building whose footprint holds the box centre, or null.</summary>
        public static SiteBuilding? BuildingAt(SiteLayout site, CollisionBox box)
        {
            if (site == null) throw new ArgumentNullException(nameof(site));
            const float e = 0.01f;
            for (int i = 0; i < site.Buildings.Count; i++)
            {
                var r = site.Buildings[i].Footprint;
                if (box.Center.X >= r.MinX - e && box.Center.X <= r.MaxX + e && box.Center.Z >= r.MinZ - e && box.Center.Z <= r.MaxZ + e)
                    return site.Buildings[i];
            }
            return null;
        }

        /// <summary>
        /// Wall surface by building kind. Shops alternate brick and plaster by a hash of the name; a mirrored twin
        /// (name with a trailing apostrophe) matches its original, so both teams see the same street.
        /// </summary>
        public static MapSolidsMaterialRole WallRole(SiteBuilding building, string mapId)
        {
            if (building == null) throw new ArgumentNullException(nameof(building));
            bool oldTown = string.Equals(mapId, OldTownMapId, StringComparison.Ordinal);
            switch (building.Kind)
            {
                case SiteBuildingKind.House:
                case SiteBuildingKind.Inn:
                case SiteBuildingKind.Office:
                case SiteBuildingKind.ControlRoom:
                    return MapSolidsMaterialRole.PlasterWall;
                case SiteBuildingKind.Shop:
                    return (NameHash(building.Name) & 1u) == 0u ? MapSolidsMaterialRole.BrickWall : MapSolidsMaterialRole.PlasterWall;
                case SiteBuildingKind.TownHall:
                case SiteBuildingKind.Warehouse:
                case SiteBuildingKind.Customs:
                case SiteBuildingKind.PumpHouse:
                    return MapSolidsMaterialRole.BrickWall;
                case SiteBuildingKind.Shed:
                case SiteBuildingKind.LoadingRack:
                    return oldTown ? MapSolidsMaterialRole.BrickWall : MapSolidsMaterialRole.CorrugatedSteel;
                default:
                    return MapSolidsMaterialRole.StructureConcrete; // church and gatehouse stay stone/concrete
            }
        }

        /// <summary>Pitched-roof surface: sheet steel on the oil depot, clay tiles elsewhere.</summary>
        public static MapSolidsMaterialRole RoofRole(SiteBuilding building, string mapId)
        {
            if (building == null) throw new ArgumentNullException(nameof(building));
            return string.Equals(mapId, OilDepotDressing.MapId, StringComparison.Ordinal)
                ? MapSolidsMaterialRole.CorrugatedSteel : MapSolidsMaterialRole.RoofTiles;
        }

        private static uint NameHash(string name)
        {
            uint hash = 2166136261u;
            for (int i = 0; i < name.Length; i++)
            {
                if (name[i] == '\'') continue;
                hash = (hash ^ name[i]) * 16777619u;
            }
            return hash;
        }

        /// <summary>
        /// A box whose four side faces all carry U along the wall and V up. <see cref="PrimitiveGeometry.Box"/> lays the
        /// X-facing sides with U up, which turns brick courses and steel ribs on their side.
        /// </summary>
        public static MeshData UprightBox(Float3 size, float bevelMeters = 0f)
            => Retexture(PrimitiveGeometry.Box(size, bevelMeters, 1), 0, true, false);

        /// <summary>
        /// ADR-158: a door leaf or shutter lying on a wall, its boards running up. The plank set's boards run along U,
        /// so the two broad faces carry U up; on a wall along Z the box generator already lays them that way.
        /// </summary>
        public static MeshData PlankBox(Float3 size, bool wallAlongX)
            => wallAlongX ? Retexture(PrimitiveGeometry.Box(size), 2, true, false) : PrimitiveGeometry.Box(size);

        /// <summary>
        /// A roof slab whose top and bottom faces carry U along the ridge and V across the slope.
        /// <paramref name="flipV"/> reverses V, so both slopes of a roof can run the same way from eave to ridge.
        /// </summary>
        public static MeshData RoofSlab(Float3 size, bool ridgeAlongX, bool flipV)
            => Retexture(PrimitiveGeometry.Box(size), 1, ridgeAlongX, flipV);

        /// <summary>
        /// Swaps and/or reverses the UV axes of the two faces of one box axis and rebuilds their tangents. The box
        /// generator emits its faces in order (axis 0, 1, 2; negative side first) with equal vertex counts.
        /// </summary>
        private static MeshData Retexture(MeshData box, int axis, bool swap, bool flipV)
        {
            if (!swap && !flipV) return box;
            int perFace = box.Positions.Count / 6;
            if (perFace * 6 != box.Positions.Count) throw new InvalidOperationException("Box face layout changed.");
            int u = (axis + 1) % 3, v = (axis + 2) % 3;
            var uv = new List<Float2>(box.Uv);
            var tangents = new List<Float4>(box.Tangents);
            for (int side = 0; side < 2; side++)
            {
                int first = (axis * 2 + side) * perFace;
                for (int i = first; i < first + perFace; i++)
                {
                    Float2 t = box.Uv[i];
                    float newU = swap ? t.Y : t.X, newV = swap ? t.X : t.Y;
                    uv[i] = new Float2(newU, flipV ? -newV : newV);
                    Float3 normal = box.Normals[i];
                    Float3 basis = GeometryMath.Axis(swap ? v : u, 1);
                    Float3 tangent = GeometryMath.Normalize(GeometryMath.Sub(basis, GeometryMath.Scale(normal, GeometryMath.Dot(normal, basis))));
                    float w = box.Tangents[i].W;
                    if (swap) w = -w;
                    if (flipV) w = -w;
                    tangents[i] = new Float4(tangent.X, tangent.Y, tangent.Z, w);
                }
            }
            return new MeshData(box.Positions, box.Normals, tangents, uv, box.Indices, box.Submeshes);
        }
    }
}
