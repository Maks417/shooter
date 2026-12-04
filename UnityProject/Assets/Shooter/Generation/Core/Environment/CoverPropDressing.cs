#nullable enable
using System;
using System.Collections.Generic;
using Shooter.Contracts;

namespace Shooter.Generation.Environment
{
    /// <summary>ADR-156: licensed models that stand in for cover, containers and parked vehicles.</summary>
    public enum CoverPropKind
    {
        WoodenCrate = 1,
        CementBag = 2,
        BarrelA = 3,
        BarrelB = 4,
        /// <summary>A concrete road barrier in place of a thin cover slab.</summary>
        Barrier = 5,
        /// <summary>A 20 ft shipping container (one per 2.6 m of a cargo-container box).</summary>
        Container = 6,
        /// <summary>A parked truck feature (placed by presentation from the package's vehicle list).</summary>
        Truck = 7,
        /// <summary>A parked trailer feature.</summary>
        Trailer = 8,
        /// <summary>A parked fuel tanker feature.</summary>
        Tanker = 9
    }

    /// <summary>
    /// One prop of a dressed cover block: the model fills the box <see cref="Size"/> (model X, Y, Z; the model's long
    /// horizontal axis is Z) centred on <see cref="Center"/> and turned <see cref="YawDegrees"/> about the vertical.
    /// </summary>
    public readonly struct CoverProp
    {
        public CoverPropKind Kind { get; }
        public Float3 Center { get; }
        public Float3 Size { get; }
        public float YawDegrees { get; }
        public CoverProp(CoverPropKind kind, Float3 center, Float3 size, float yawDegrees)
        {
            if (size.X <= 0f || size.Y <= 0f || size.Z <= 0f) throw new ArgumentOutOfRangeException(nameof(size));
            Kind = kind; Center = center; Size = size; YawDegrees = yawDegrees;
        }
    }

    /// <summary>
    /// ADR-156: block-shaped ground cover is drawn as a stack of crates, a stack of cement bags or a cluster of barrels
    /// instead of a plain box; a thin cover slab as a concrete barrier; a cargo-container box as shipping containers. The props tile the collision box exactly (barrels stand inside it), so what a player sees
    /// is what stops a bullet. The choice is a pure function of the box, so the packaged solids (which omit these boxes)
    /// and the presentation (which draws the props) agree without a package field. A box that arena or Oil Depot
    /// dressing already draws keeps that dressing: the generator checks it first, and presentation reads the package's
    /// dressed-box list. Collision is never changed.
    /// </summary>
    public static class CoverPropDressing
    {
        /// <summary>Nominal model sizes in metres (X, Y, Z), as the pinned files measure.</summary>
        public const float CrateX = 0.53f, CrateY = 0.465f, CrateZ = 1.166f;
        /// <summary>The bag is drawn 1.35 times its file size (a large sack), which keeps a stack to a few dozen bags.</summary>
        public const float BagX = 0.625f, BagY = 0.243f, BagZ = 0.944f;
        public const float BarrelADiameter = 0.565f, BarrelAHeight = 0.88f;
        public const float BarrelBDiameter = 0.636f, BarrelBHeight = 0.93f;
        /// <summary>Each prop is drawn this much smaller than its cell, so neighbours show a seam instead of one face.</summary>
        public const float Seam = 0.985f;

        /// <summary>True for a gameplay cover block standing on the ground that crates, bags or barrels replace.</summary>
        public static bool IsBlock(CollisionBox box)
        {
            if (!box.Gameplay || box.SurfaceTag != ArenaBoxBuilder.TagCover) return false;
            float baseY = box.Center.Y - box.Size.Y * 0.5f;
            float shortSide = Math.Min(box.Size.X, box.Size.Z), longSide = Math.Max(box.Size.X, box.Size.Z);
            return Math.Abs(baseY) <= 0.05f && box.Size.Y >= 0.9f && box.Size.Y <= 1.4f && shortSide >= 1f && longSide <= 4f;
        }

        /// <summary>True for a thin gameplay cover slab on the ground that a concrete barrier replaces.</summary>
        public static bool IsBarrier(CollisionBox box)
        {
            if (!box.Gameplay || box.SurfaceTag != ArenaBoxBuilder.TagCover) return false;
            float baseY = box.Center.Y - box.Size.Y * 0.5f;
            float shortSide = Math.Min(box.Size.X, box.Size.Z), longSide = Math.Max(box.Size.X, box.Size.Z);
            return Math.Abs(baseY) <= 0.05f && box.Size.Y >= 0.9f && box.Size.Y <= 1.3f && shortSide >= 0.3f && shortSide <= 0.6f && longSide >= 1.2f && longSide <= 2.4f;
        }

        /// <summary>True for a box that licensed props draw instead of the packaged solids.</summary>
        public static bool Replaces(CollisionBox box) => IsBlock(box) || IsBarrier(box) || MapSolidsMesh.IsCargoContainer(box);

        /// <summary>The prop kind of a replaced box.</summary>
        public static CoverPropKind KindFor(CollisionBox box)
        {
            if (MapSolidsMesh.IsCargoContainer(box)) return CoverPropKind.Container;
            if (IsBarrier(box)) return CoverPropKind.Barrier;
            switch ((int)(Mix(box.StableId) & 3UL))
            {
                case 0: return CoverPropKind.WoodenCrate;
                case 1: return CoverPropKind.CementBag;
                case 2: return CoverPropKind.BarrelA;
                default: return CoverPropKind.BarrelB;
            }
        }

        /// <summary>True for the feature kinds a licensed vehicle model draws instead of the code-drawn dressing.</summary>
        public static bool LicensedVehicle(ArenaFeatureKind kind) => kind == ArenaFeatureKind.Truck || kind == ArenaFeatureKind.Trailer || kind == ArenaFeatureKind.Tanker;

        /// <summary>
        /// A licensed vehicle filling a vehicle feature's envelope: the model's long axis (Z, front at +Z) lies on the
        /// envelope's long axis with its front at the feature's facing end.
        /// </summary>
        public static CoverProp Vehicle(ArenaFeatureKind kind, Float3 center, Float3 size, float facing)
        {
            if (!LicensedVehicle(kind)) throw new ArgumentOutOfRangeException(nameof(kind));
            bool alongX = size.X >= size.Z;
            float yaw = (alongX ? 90f : 0f) + (facing >= 0f ? 0f : 180f);
            return new CoverProp(kind == ArenaFeatureKind.Truck ? CoverPropKind.Truck : kind == ArenaFeatureKind.Trailer ? CoverPropKind.Trailer : CoverPropKind.Tanker, center,
                new Float3(alongX ? size.Z : size.X, size.Y, alongX ? size.X : size.Z), yaw);
        }

        /// <summary>The props of a replaced box, in a stable order. Empty when <see cref="Replaces"/> is false.</summary>
        public static List<CoverProp> Layout(CollisionBox box)
        {
            var props = new List<CoverProp>();
            if (!Replaces(box)) return props;
            var kind = KindFor(box);
            bool alongX = box.Size.X >= box.Size.Z;
            switch (kind)
            {
                case CoverPropKind.Barrier:
                    props.Add(new CoverProp(kind, box.Center, new Float3(alongX ? box.Size.Z : box.Size.X, box.Size.Y, alongX ? box.Size.X : box.Size.Z),
                        (alongX ? 90f : 0f) + ((Mix(box.StableId) & 4UL) != 0UL ? 180f : 0f)));
                    break;
                case CoverPropKind.Container:
                    int count = Count(box.Size.Y, 2.6f);
                    for (int level = 0; level < count; level++)
                        props.Add(new CoverProp(kind, new Float3(box.Center.X, box.Center.Y - box.Size.Y * 0.5f + box.Size.Y / count * (level + 0.5f), box.Center.Z),
                            new Float3(alongX ? box.Size.Z : box.Size.X, box.Size.Y / count, alongX ? box.Size.X : box.Size.Z),
                            (alongX ? 90f : 0f) + (((Mix(box.StableId) >> level) & 4UL) != 0UL ? 180f : 0f)));
                    break;
                case CoverPropKind.WoodenCrate: Stack(props, box, kind, CrateX, CrateY, CrateZ, flipLayers: false); break;
                case CoverPropKind.CementBag: Stack(props, box, kind, BagX, BagY, BagZ, flipLayers: true); break;
                case CoverPropKind.BarrelA: Barrels(props, box, kind, BarrelADiameter, BarrelAHeight); break;
                default: Barrels(props, box, kind, BarrelBDiameter, BarrelBHeight); break;
            }
            return props;
        }

        private static int Count(float length, float unit) => Math.Max(1, (int)Math.Round(length / unit, MidpointRounding.AwayFromZero));

        /// <summary>Layers of box-like props tiling the block.</summary>
        private static void Stack(List<CoverProp> props, CollisionBox box, CoverPropKind kind, float x, float y, float z, bool flipLayers)
        {
            bool alongX = box.Size.X >= box.Size.Z;
            float length = alongX ? box.Size.X : box.Size.Z, width = alongX ? box.Size.Z : box.Size.X;
            int layers = Count(box.Size.Y, y);
            float scale = box.Size.Y / (layers * y);
            // The prop's long axis lies across the block or along it, whichever stretches the prop less.
            int acrossAlong = Count(length, x * scale), acrossWide = Count(width, z * scale);
            int lengthAlong = Count(length, z * scale), lengthWide = Count(width, x * scale);
            bool across = Stretch(length / acrossAlong / x, width / acrossWide / z, scale) <= Stretch(length / lengthAlong / z, width / lengthWide / x, scale);
            int alongCount = across ? acrossAlong : lengthAlong, acrossCount = across ? acrossWide : lengthWide;
            float cellLength = length / alongCount, cellWidth = width / acrossCount, cellHeight = box.Size.Y / layers;
            float baseY = box.Center.Y - box.Size.Y * 0.5f;
            // Model Z is its long axis. World yaw 0 keeps model Z on world Z.
            bool modelZOnWorldX = across ? !alongX : alongX;
            for (int layer = 0; layer < layers; layer++)
                for (int a = 0; a < alongCount; a++)
                    for (int c = 0; c < acrossCount; c++)
                    {
                        float u = -length * 0.5f + cellLength * (a + 0.5f), v = -width * 0.5f + cellWidth * (c + 0.5f);
                        var center = new Float3(box.Center.X + (alongX ? u : v), baseY + cellHeight * (layer + 0.5f), box.Center.Z + (alongX ? v : u));
                        float sizeZ = (across ? cellWidth : cellLength) * Seam, sizeX = (across ? cellLength : cellWidth) * Seam;
                        float yaw = (modelZOnWorldX ? 90f : 0f) + (flipLayers && ((layer + a + c) & 1) == 1 ? 180f : 0f);
                        props.Add(new CoverProp(kind, center, new Float3(sizeX, cellHeight, sizeZ), yaw));
                    }
        }

        private static float Stretch(float a, float b, float c) => Math.Max(a, Math.Max(b, c)) / Math.Min(a, Math.Min(b, c));

        /// <summary>Upright barrels on a grid, scaled together to the block's height; each stands inside its cell.</summary>
        private static void Barrels(List<CoverProp> props, CollisionBox box, CoverPropKind kind, float diameter, float height)
        {
            float scale = box.Size.Y / height;
            int countX = Count(box.Size.X, diameter * scale), countZ = Count(box.Size.Z, diameter * scale);
            float cellX = box.Size.X / countX, cellZ = box.Size.Z / countZ;
            float across = Math.Min(cellX, cellZ) * Seam;
            ulong hash = Mix(box.StableId);
            for (int ix = 0; ix < countX; ix++)
                for (int iz = 0; iz < countZ; iz++)
                {
                    hash = Mix(hash + 0x9E3779B97F4A7C15UL);
                    var center = new Float3(box.Center.X - box.Size.X * 0.5f + cellX * (ix + 0.5f), box.Center.Y, box.Center.Z - box.Size.Z * 0.5f + cellZ * (iz + 0.5f));
                    props.Add(new CoverProp(kind, center, new Float3(across, box.Size.Y, across), (float)(hash % 12UL) * 30f));
                }
        }

        private static ulong Mix(ulong value)
        {
            unchecked
            {
                value += 0x9E3779B97F4A7C15UL;
                value = (value ^ (value >> 30)) * 0xBF58476D1CE4E5B9UL;
                value = (value ^ (value >> 27)) * 0x94D049BB133111EBUL;
                return value ^ (value >> 31);
            }
        }
    }
}
