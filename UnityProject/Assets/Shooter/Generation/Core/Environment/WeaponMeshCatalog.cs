#nullable enable
using System;
using System.Collections.Generic;
using Shooter.Contracts;

namespace Shooter.Generation.Environment
{
    /// <summary>
    /// One weapon mesh key, the visual profile <c>MeshAssetKey</c> (ADR-078). Guns, the knife and the grenade are
    /// licensed models (ADR-160) and carry no packaged mesh; a rail-mounted sight is packaged while it is generated
    /// (<see cref="WeaponSights"/>).
    /// </summary>
    public sealed class WeaponMeshSource
    {
        private WeaponMeshSource(string meshKey, bool gun, string? sight, string? mountKind, WeaponSockets? sockets, bool licensedModel)
        {
            if (string.IsNullOrEmpty(meshKey)) throw new ArgumentException("Mesh key required.", nameof(meshKey));
            MeshKey = meshKey; IsGun = gun; Sight = sight; MountKind = mountKind; Sockets = sockets; HasLicensedModel = licensedModel;
        }

        public string MeshKey { get; }

        /// <summary>A licensed model draws this key everywhere, so no generated mesh is packaged for it.</summary>
        public bool HasLicensedModel { get; }

        /// <summary>True when the weapon package carries generated meshes for this key (a generated sight).</summary>
        public bool Packaged => !HasLicensedModel;

        /// <summary>The gun's hand, shoulder, eye and muzzle points from its definition; null for props and sights.</summary>
        public WeaponSockets? Sockets { get; }

        /// <summary>ADR-107 rail-mounted sight name (<c>collimator</c>, <c>scope2</c>…); null for guns and props.</summary>
        public string? Sight { get; }

        /// <summary>ADR-107 archetype whose rail the sight is built for; null for guns and props.</summary>
        public string? MountKind { get; }

        public bool IsGun { get; }
        public bool IsSight => Sight != null;
        public bool IsProp => !IsGun && !IsSight;

        /// <summary>ADR-107: a sight keyed <c>sight-&lt;sight&gt;-&lt;kind&gt;</c>, in that gun's weapon space.</summary>
        internal static WeaponMeshSource MountedSight(string sight, string mountKind, bool licensedModel = false)
        {
            if (!WeaponSightMounts.IsSight(sight)) throw new ArgumentOutOfRangeException(nameof(sight), sight, "Unknown mounted sight.");
            if (!WeaponSightMounts.IsMountKind(mountKind) || !WeaponSightMounts.HasMesh(mountKind, sight))
                throw new ArgumentOutOfRangeException(nameof(mountKind), mountKind, "Sight has no mesh on this archetype.");
            if (!licensedModel && !WeaponSights.IsGenerated(sight))
                throw new ArgumentOutOfRangeException(nameof(sight), sight, "Sight needs a licensed model (Content/Sights).");
            return new WeaponMeshSource(WeaponSights.MeshKey(sight, mountKind), false, sight, mountKind, null, licensedModel);
        }

        /// <summary>Compile-time sight geometry (package builder, tests); shipping players load packaged bytes.</summary>
        public MeshData BuildSightLod(int lod)
        {
            if (!IsSight || !Packaged) throw new InvalidOperationException("Not a generated sight: " + MeshKey);
            return WeaponSights.BuildLods(MountKind!, Sight!)[lod];
        }

        internal static WeaponMeshSource Gun(string meshKey, WeaponSockets sockets) =>
            new WeaponMeshSource(meshKey, true, null, null, sockets ?? throw new ArgumentNullException(nameof(sockets)), true);

        internal static WeaponMeshSource Prop(string meshKey)
        {
            if (meshKey != "knife" && meshKey != "grenade")
                throw new ArgumentOutOfRangeException(nameof(meshKey), meshKey, "Not a built-in prop key.");
            return new WeaponMeshSource(meshKey, false, null, null, null, true);
        }
    }

    /// <summary>
    /// Weapon mesh keys and the meshes published in the shared weapon package (ADR-078). Rows are generated from
    /// <c>Content/Weapons/*.weapon.json</c>; packaged paths follow <c>mesh-&lt;key&gt;-lod&lt;n&gt;.bin</c>.
    /// </summary>
    public static partial class WeaponMeshCatalog
    {
        public const int LodCount = 4;

        private static readonly WeaponMeshSource[] Sources = CreateGeneratedSources();
        private static readonly Dictionary<string, WeaponMeshSource> ByKey = Index(Sources);

        public static ContentId SightFingerprint => GeneratorFingerprint.Compute(WeaponSights.GeneratorId, WeaponSights.GeneratorVersion);

        public static IReadOnlyList<WeaponMeshSource> All => Sources;

        public static bool TryGet(string meshKey, out WeaponMeshSource source)
        {
            source = null!;
            return meshKey != null && ByKey.TryGetValue(meshKey, out source!);
        }

        public static WeaponMeshSource Require(string meshKey)
        {
            if (!TryGet(meshKey, out var source))
                throw new ArgumentOutOfRangeException(nameof(meshKey), meshKey, "Unknown weapon mesh asset key.");
            return source;
        }

        public static string LodPath(string meshKey, int lod)
        {
            if (lod < 0 || lod >= LodCount) throw new ArgumentOutOfRangeException(nameof(lod));
            return "mesh-" + Require(meshKey).MeshKey + "-lod" + lod + ".bin";
        }

        public static string[] LodPaths(string meshKey)
        {
            var paths = new string[LodCount];
            for (int lod = 0; lod < LodCount; lod++) paths[lod] = LodPath(meshKey, lod);
            return paths;
        }

        /// <summary>Every payload path the weapon package must hold, in catalog order (keys drawn by a licensed model hold none).</summary>
        public static IReadOnlyList<string> RequiredPaths()
        {
            var list = new List<string>();
            foreach (var source in Sources)
                if (source.Packaged) list.AddRange(LodPaths(source.MeshKey));
            return list;
        }

        private static Dictionary<string, WeaponMeshSource> Index(WeaponMeshSource[] sources)
        {
            var byKey = new Dictionary<string, WeaponMeshSource>(StringComparer.Ordinal);
            foreach (var source in sources) byKey.Add(source.MeshKey, source);
            return byKey;
        }
    }
}
