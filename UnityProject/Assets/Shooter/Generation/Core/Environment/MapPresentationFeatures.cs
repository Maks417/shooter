#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using Shooter.Contracts;

namespace Shooter.Generation.Environment
{
    /// <summary>
    /// ADR-133: the presentation facts the release player used to re-derive by re-running the map planner from its
    /// seed (which ADR-035 forbids in the player): the collision boxes the arena and Oil Depot dressing replace with
    /// modelled kit, and the plan's vehicles (the ADR-126 burning-wreck candidates). Published once per map package
    /// as <see cref="Path"/> in the visual closure and read back by presentation; gameplay never reads it.
    /// </summary>
    public static class MapPresentationFeatures
    {
        public const string Path = "visual-features.json";
        public const string Schema = "shooter.visual-features.v1";

        public readonly struct Vehicle
        {
            public ArenaFeatureKind Kind { get; }
            public Float3 Center { get; }
            public Float3 Size { get; }
            public float Facing { get; }
            public Vehicle(ArenaFeatureKind kind, Float3 center, Float3 size, float facing)
            {
                Kind = kind; Center = center; Size = size; Facing = facing >= 0f ? 1f : -1f;
            }
        }

        public sealed class Decoded
        {
            public Decoded(IReadOnlyList<ulong> dressedBoxIds, IReadOnlyList<Vehicle> vehicles)
            {
                DressedBoxIds = dressedBoxIds; Vehicles = vehicles;
            }
            /// <summary>Stable ids of collision boxes drawn by the dressing instead of a plain box, ascending.</summary>
            public IReadOnlyList<ulong> DressedBoxIds { get; }
            public IReadOnlyList<Vehicle> Vehicles { get; }
        }

        public static bool IsVehicle(ArenaFeatureKind kind) =>
            kind == ArenaFeatureKind.Truck || kind == ArenaFeatureKind.Tanker || kind == ArenaFeatureKind.Trailer || kind == ArenaFeatureKind.Tank;

        /// <summary>The dressed boxes, by the same rules presentation applied to the installed boxes.</summary>
        public static List<ulong> DressedBoxIds(string mapId, CompoundPlan plan)
        {
            if (plan == null) throw new ArgumentNullException(nameof(plan));
            bool oil = string.Equals(mapId, OilDepotDressing.MapId, StringComparison.Ordinal) && plan.Arena != null;
            var ids = new List<ulong>();
            foreach (var box in plan.CollisionBoxes)
                if (ArenaFeatureDressing.ReplacedByDressing(box, plan.Features) || (oil && OilDepotDressing.ReplacedByDressing(box)))
                    ids.Add(box.StableId);
            ids.Sort();
            return ids;
        }

        public static byte[] Encode(string mapId, CompoundPlan plan)
        {
            var ids = new List<object?>();
            foreach (ulong id in DressedBoxIds(mapId, plan)) ids.Add(id.ToString(CultureInfo.InvariantCulture));
            var vehicles = new List<object?>();
            foreach (var f in plan.Features)
            {
                if (!IsVehicle(f.Kind)) continue;
                vehicles.Add(new Dictionary<string, object?>
                {
                    ["kind"] = f.Kind.ToString(),
                    ["center"] = new object?[] { f.Center.X, f.Center.Y, f.Center.Z },
                    ["size"] = new object?[] { f.Size.X, f.Size.Y, f.Size.Z },
                    ["facing"] = f.Facing
                });
            }
            return MapDocumentJson.EncodeObject(new Dictionary<string, object?>
            {
                ["schema"] = Schema,
                ["mapId"] = mapId,
                ["dressedBoxIds"] = ids,
                ["vehicles"] = vehicles
            });
        }

        public static Decoded Decode(byte[] bytes, string expectedMapId)
        {
            var root = MapJsonValue.Parse(bytes ?? throw new ArgumentNullException(nameof(bytes))).Object;
            if (root["schema"].String != Schema) throw new FormatException("Unexpected visual features schema.");
            if (root["mapId"].String != expectedMapId) throw new FormatException("Visual features belong to another map.");
            var ids = new List<ulong>();
            foreach (var v in root["dressedBoxIds"].Array)
                ids.Add(ulong.Parse(v.String, NumberStyles.None, CultureInfo.InvariantCulture));
            var vehicles = new List<Vehicle>();
            foreach (var v in root["vehicles"].Array)
            {
                var o = v.Object;
                if (!Enum.TryParse(o["kind"].String, false, out ArenaFeatureKind kind) || !IsVehicle(kind))
                    throw new FormatException("Unknown vehicle kind in visual features.");
                vehicles.Add(new Vehicle(kind, Float(o["center"]), Float(o["size"]), (float)o["facing"].Number));
            }
            return new Decoded(ids, vehicles);
        }

        private static Float3 Float(MapJsonValue value)
        {
            var a = value.Array;
            if (a.Count != 3) throw new FormatException("Expected three numbers.");
            return new Float3((float)a[0].Number, (float)a[1].Number, (float)a[2].Number);
        }
    }
}
