#nullable enable
using System;
using System.Collections.Generic;
using Shooter.Contracts;

namespace Shooter.Presentation.View
{
    /// <summary>Clip roles a licensed pack can fill; a missing role plays its fallback (<see cref="LicensedViewDefinition.Fallback"/>).</summary>
    public enum LicensedClipRole { Idle, Walk, Run, IdleAim, WalkAim, Fire, AimFire, Reload, ReloadEmpty, Equip, Count }

    /// <summary>
    /// ADR-150: bone-name convention of a pack's arms, which JUST's first-person sleeves ride (FirstPersonSkinFollower).
    /// The only per-pack hand data: every licensed weapon shares the same pair of hands.
    /// </summary>
    public enum LicensedArmRig : byte
    {
        /// <summary>Blender Rigify deform bones (<c>DEF-upper_arm.L</c>, <c>DEF-f_index.01.L</c>): DuqueCD7's packs.</summary>
        Rigify,
        /// <summary>Mixamo-style names (<c>LeftArm</c>, <c>LeftHandIndex1</c>): BarcodeGames' M4 pack.</summary>
        Mixamo,
        /// <summary>The Cinema 4D arms rig of DJMaesen's knife (<c>L_arm</c>, <c>L_point1</c>).</summary>
        C4dArms,
    }

    /// <summary>One arm's bone names: upper arm, forearm, hand, then three joints per digit (thumb, index, middle, ring, little).</summary>
    public readonly struct LicensedArmBones
    {
        public string Upper { get; }
        public string Lower { get; }
        public string Hand { get; }
        public string[][] Digits { get; }
        private LicensedArmBones(string upper, string lower, string hand, string[][] digits)
        { Upper = upper; Lower = lower; Hand = hand; Digits = digits; }

        /// <summary>The bones of the left (<paramref name="side"/> "L") or right ("R") arm under <paramref name="rig"/>'s naming.</summary>
        public static LicensedArmBones For(LicensedArmRig rig, string side)
        {
            if (side != "L" && side != "R") throw new ArgumentException("Side is L or R.", nameof(side));
            switch (rig)
            {
                case LicensedArmRig.Rigify:
                {
                    string[] Digit(string d) => new[] { "DEF-" + d + ".01." + side, "DEF-" + d + ".02." + side, "DEF-" + d + ".03." + side };
                    return new LicensedArmBones("DEF-upper_arm." + side, "DEF-forearm." + side, "DEF-hand." + side,
                        new[] { Digit("thumb"), Digit("f_index"), Digit("f_middle"), Digit("f_ring"), Digit("f_pinky") });
                }
                case LicensedArmRig.Mixamo:
                {
                    string s = side == "L" ? "Left" : "Right";
                    string[] Digit(string d) => new[] { s + "Hand" + d + "1", s + "Hand" + d + "2", s + "Hand" + d + "3" };
                    return new LicensedArmBones(s + "Arm", s + "ForeArm", s + "Hand",
                        new[] { Digit("Thumb"), Digit("Index"), Digit("Middle"), Digit("Ring"), Digit("Pinky") });
                }
                case LicensedArmRig.C4dArms:
                {
                    string[] Digit(string d) => new[] { side + "_" + d + "1", side + "_" + d + "2", side + "_" + d + "3" };
                    return new LicensedArmBones(side + "_arm", side + "_elbow", side + "_wrist",
                        new[] { Digit("thumb"), Digit("point"), Digit("middle"), Digit("ring"), Digit("pink") });
                }
                default:
                    throw new ArgumentOutOfRangeException(nameof(rig));
            }
        }
    }

    /// <summary>
    /// A drawn material slot of a licensed pack and the pinned textures (file stems in the pack's resource folder) its
    /// material is built from. A null mask uses the metallic and smoothness factors.
    /// </summary>
    public readonly struct LicensedSlotTextures
    {
        public string Slot { get; }
        public string Albedo { get; }
        public string? Normal { get; }
        public string? Mask { get; }
        public float Metallic { get; }
        public float Smoothness { get; }
        public LicensedSlotTextures(string slot, string albedo, string? normal, string? mask, float metallic = 0f, float smoothness = .4f)
        {
            Slot = slot ?? throw new ArgumentNullException(nameof(slot)); Albedo = albedo ?? throw new ArgumentNullException(nameof(albedo));
            Normal = normal; Mask = mask; Metallic = metallic; Smoothness = smoothness;
        }
    }

    /// <summary>ADR-150: the gun's own iron sight line in the weapon bone's frame (metres) and the eye relief behind its rear point.</summary>
    public readonly struct LicensedSightLine
    {
        public Float3 Rear { get; }
        public Float3 Front { get; }
        public float EyeReliefMeters { get; }
        public LicensedSightLine(Float3 rear, Float3 front, float eyeReliefMeters)
        {
            if (!(eyeReliefMeters > 0f)) throw new ArgumentOutOfRangeException(nameof(eyeReliefMeters));
            Rear = rear; Front = front; EyeReliefMeters = eyeReliefMeters;
        }
    }

    /// <summary>
    /// ADR-153: a licensed static gun model (the weapon's <see cref="LicensedPropDefinition"/>, by mesh key) held by a pack's
    /// hands in place of the pack's own gun: where the gun's weapon space (pistol grip at the origin, bore +Z, up +Y,
    /// metres) lies in the pack's weapon-bone frame, as <c>weapon = R(RotationDegrees) · Scale · (bone − Origin)</c> (the
    /// placement form of <see cref="LicensedPropDefinition"/>). A donor view (<c>rigFrom</c>) takes the donor pack's own
    /// baked placement, so the attached gun's grip lands where the donor gun's grip was.
    /// </summary>
    public sealed class LicensedGunMount
    {
        public string MeshKey { get; }
        public Float3 Origin { get; }
        public float Scale { get; }
        public Float3 RotationDegrees { get; }
        /// <summary>The pack joint that carries the gun's cycle part (bolt, slide, pump), or null: it rides the weapon bone.</summary>
        public string? CycleBone { get; }

        public LicensedGunMount(string meshKey, Float3 origin, float scale, Float3 rotationDegrees, string? cycleBone = null)
        {
            if (string.IsNullOrEmpty(meshKey)) throw new ArgumentException("ADR-153: a mounted gun names its licensed model's mesh key.", nameof(meshKey));
            if (!(scale > 0f) || float.IsInfinity(scale)) throw new ArgumentOutOfRangeException(nameof(scale), "ADR-153: scale must be positive.");
            if (cycleBone != null && cycleBone.Length == 0) throw new ArgumentException("ADR-153: empty cycle bone.", nameof(cycleBone));
            MeshKey = meshKey; Origin = origin; Scale = scale; RotationDegrees = rotationDegrees; CycleBone = cycleBone;
        }
    }

    /// <summary>
    /// ADR-145/150: one licensed first-person weapon pack as data, generated from the weapon definition's
    /// <c>visual.licensedView</c> block (Tools/generate_weapon_catalog.py): where its art lives, its bones and clips, the
    /// textures of its drawn slots, its framing, its iron sight line and the rail point an ADR-107 sight mounts on.
    /// </summary>
    public sealed class LicensedViewDefinition
    {
        public DefinitionId Weapon { get; }
        /// <summary>Resources path of the pack folder (<c>WeaponArt/&lt;pack&gt;</c>).</summary>
        public string Resource { get; }
        public string Model { get; }
        /// <summary>Sub-folder holding the clip files; empty when the clips are takes inside the model file.</summary>
        public string ClipFolder { get; }
        public LicensedArmRig ArmRig { get; }
        public string CameraBone { get; }
        public string WeaponBone { get; }
        public string MagazineBone { get; }
        /// <summary>ADR-150: joint of a spare magazine the reload clip brings in, hidden outside reloads; null when none.</summary>
        public string? SpareMagazineBone { get; }
        /// <summary>Clip name per <see cref="LicensedClipRole"/> (null: the role plays its fallback).</summary>
        public IReadOnlyList<string?> Clips { get; }
        /// <summary>ADR-149: a second hip fire clip played on every other shot (the knife alternates two cuts).</summary>
        public string? AlternateFire { get; }
        public IReadOnlyList<LicensedSlotTextures> Slots { get; }
        public Float3 HipOffset { get; }
        public Float3 HipEulerDegrees { get; }
        public float ModelFovDegrees { get; }
        /// <summary>Share of the upper arm drawn, from the shoulder (0 draws all of it).</summary>
        public float UpperArmFrom { get; }
        public Float3 ActionOffset { get; }
        public bool HidesTriggerArmAtAds { get; }
        /// <summary>ADR-150: shift (view frame at full ADS, metres: x right, y up, z forward) of the drawn support arm, so its hand clears the sights.</summary>
        public Float3 SupportOffsetAtAds { get; }
        /// <summary>Null: the pack has no sights and keeps its hold when aiming (the knife).</summary>
        public LicensedSightLine? Sight { get; }
        /// <summary>Weapon-bone point that takes the procedural rail's centre top; null when no sight mounts.</summary>
        public Float3? Rail { get; }
        /// <summary>Box (weapon bone frame) of fixed irons that fold away while a mounted sight shows.</summary>
        public Float3? FoldMin { get; }
        public Float3? FoldMax { get; }
        /// <summary>
        /// ADR-153: the licensed gun the pack's hands hold in place of its own (whose slots are then not drawn), or null.
        /// With a gun, <see cref="Sight"/>, <see cref="Rail"/> and the fold box are in the gun's weapon space (metres).
        /// </summary>
        public LicensedGunMount? Gun { get; }

        public LicensedViewDefinition(DefinitionId weapon, string resource, string model, string clipFolder, LicensedArmRig armRig,
            string cameraBone, string weaponBone, string magazineBone, string?[] clips, LicensedSlotTextures[] slots,
            Float3 hipOffset, Float3 hipEulerDegrees, float modelFovDegrees, float upperArmFrom,
            string? alternateFire = null, Float3 actionOffset = default, bool hidesTriggerArmAtAds = false,
            LicensedSightLine? sight = null, Float3? rail = null, Float3? foldMin = null, Float3? foldMax = null,
            string? spareMagazineBone = null, Float3 supportOffsetAtAds = default, LicensedGunMount? gun = null)
        {
            if (!weapon.IsValid) throw new ArgumentException("Weapon id required.", nameof(weapon));
            if (clips == null || clips.Length != (int)LicensedClipRole.Count || clips[(int)LicensedClipRole.Idle] == null
                || clips[(int)LicensedClipRole.Fire] == null || clips[(int)LicensedClipRole.Reload] == null || clips[(int)LicensedClipRole.Equip] == null)
                throw new ArgumentException("A licensed pack needs at least idle, fire, reload and equip clips.", nameof(clips));
            if (slots == null || (slots.Length == 0 && gun == null)) throw new ArgumentException("A licensed pack draws at least one textured slot or holds a licensed gun.", nameof(slots));
            if (gun != null && gun.CycleBone != null && (gun.CycleBone == cameraBone || gun.CycleBone == magazineBone))
                throw new ArgumentException("ADR-153: the cycle part rides its own joint or the weapon bone.", nameof(gun));
            if (rail.HasValue && !sight.HasValue) throw new ArgumentException("A rail needs the gun's sight line.", nameof(rail));
            if (foldMin.HasValue != foldMax.HasValue || (foldMin.HasValue && !rail.HasValue))
                throw new ArgumentException("A fold box needs both corners and a rail.", nameof(foldMin));
            if (spareMagazineBone != null && (spareMagazineBone.Length == 0 || spareMagazineBone == magazineBone
                || spareMagazineBone == weaponBone || spareMagazineBone == cameraBone))
                throw new ArgumentException("A spare magazine needs its own joint.", nameof(spareMagazineBone));
            Weapon = weapon; Resource = resource; Model = model; ClipFolder = clipFolder ?? ""; ArmRig = armRig;
            CameraBone = cameraBone; WeaponBone = weaponBone; MagazineBone = magazineBone;
            Clips = (string?[])clips.Clone(); AlternateFire = alternateFire; Slots = (LicensedSlotTextures[])slots.Clone();
            HipOffset = hipOffset; HipEulerDegrees = hipEulerDegrees; ModelFovDegrees = modelFovDegrees; UpperArmFrom = upperArmFrom;
            ActionOffset = actionOffset; HidesTriggerArmAtAds = hidesTriggerArmAtAds; Sight = sight; Rail = rail; FoldMin = foldMin; FoldMax = foldMax;
            SpareMagazineBone = spareMagazineBone; SupportOffsetAtAds = supportOffsetAtAds; Gun = gun;
        }

        public bool Aims => Sight.HasValue;

        /// <summary>The role that plays when <paramref name="role"/> has no clip.</summary>
        public static LicensedClipRole Fallback(LicensedClipRole role) => role switch
        {
            LicensedClipRole.Walk => LicensedClipRole.Idle,
            LicensedClipRole.Run => LicensedClipRole.Idle,
            LicensedClipRole.IdleAim => LicensedClipRole.Idle,
            LicensedClipRole.WalkAim => LicensedClipRole.IdleAim,
            LicensedClipRole.AimFire => LicensedClipRole.Fire,
            LicensedClipRole.ReloadEmpty => LicensedClipRole.Reload,
            _ => role,
        };

        public string ClipFor(LicensedClipRole role)
        {
            while (Clips[(int)role] == null) role = Fallback(role);
            return Clips[(int)role]!;
        }
    }

    /// <summary>ADR-150 licensed first-person packs, one per weapon, from <c>LicensedViewDefinitions.g.cs</c>.</summary>
    public static partial class LicensedViewDefinitions
    {
        public static readonly IReadOnlyList<LicensedViewDefinition> All = CreateGeneratedDefinitions();

        public static LicensedViewDefinition? For(DefinitionId weapon)
        {
            for (int i = 0; i < All.Count; i++)
                if (All[i].Weapon.Equals(weapon)) return All[i];
            return null;
        }
    }
}
