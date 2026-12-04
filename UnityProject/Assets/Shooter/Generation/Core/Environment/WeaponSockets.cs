#nullable enable
using System;
using System.Collections.Generic;
using Shooter.Contracts;

namespace Shooter.Generation.Environment
{
    /// <summary>
    /// Weapon-space points (metres) the hands, shoulder, eye and muzzle effects use, written in
    /// <c>Content/Weapons/&lt;id&gt;.weapon.json</c> under <c>visual.sockets</c> (ADR-160). The trigger grip is the weapon
    /// origin by convention, so a model is placed with its pistol grip there.
    /// </summary>
    public sealed class WeaponSockets
    {
        public WeaponSockets(Float3 grip, Float3 support, Float3 magazine, Float3 sightEye, Float3 muzzle, Float3? shoulder = null)
        {
            Grip = grip; Support = support; Magazine = magazine; SightEye = sightEye; Muzzle = muzzle; Shoulder = shoulder;
        }

        /// <summary>Trigger-hand grip.</summary>
        public Float3 Grip { get; }
        /// <summary>Support-hand grip (handguard, or the pistol's two-hand hold).</summary>
        public Float3 Support { get; }
        /// <summary>Where the support hand takes the magazine during a reload.</summary>
        public Float3 Magazine { get; }
        /// <summary>The body's own line of sight (a mounted sight replaces it, ADR-107).</summary>
        public Float3 SightEye { get; }
        public Float3 Muzzle { get; }
        /// <summary>Stock contact point; null for a handgun.</summary>
        public Float3? Shoulder { get; }

        /// <summary>A shouldered gun: third-person soldier motion needs one for its base posture.</summary>
        public bool IsLongGun => Shoulder.HasValue;
    }

    /// <summary>
    /// ADR-107 sight rail data per mount kind, generated from <c>Content/Sights/mounts.json</c> (ADR-160): the line of
    /// sight of every rail-mounted sight in the gun's weapon space, and whether the sight has a mesh of its own.
    /// </summary>
    public static partial class WeaponSightMounts
    {
        private static readonly Dictionary<string, (Float3 eye, bool mesh)> Rows = CreateGeneratedRows();

        /// <summary>Every rail-mounted sight, in loadout order.</summary>
        public static IReadOnlyList<string> Sights => GeneratedSights;

        public static bool IsSight(string? sight) => sight != null && Array.IndexOf(GeneratedSights, sight) >= 0;

        public static bool IsMountKind(string? kind) => kind != null && Array.IndexOf(GeneratedKinds, kind) >= 0;

        /// <summary>False when the sight is part of the gun body (AK iron sights).</summary>
        public static bool HasMesh(string kind, string sight) => Row(kind, sight).mesh;

        /// <summary>Line of sight in the gun's weapon space (metres).</summary>
        public static Float3 EyeFor(string kind, string sight) => Row(kind, sight).eye;

        private static (Float3 eye, bool mesh) Row(string kind, string sight) =>
            Rows.TryGetValue(kind + "/" + sight, out var row) ? row
                : throw new ArgumentException("No sight mount row for " + sight + " on " + kind + ".");
    }
}
