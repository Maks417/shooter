#nullable enable
using System;
using System.Collections.Generic;
using Shooter.Contracts;

namespace Shooter.Presentation.View
{
    /// <summary>
    /// ADR-153: the triangles of a licensed static model that form a part drawn on its own (the magazine, which reloads
    /// carry, or the bolt, slide or pump the cycle motion moves): the named model nodes, or every triangle whose centre
    /// lies in a box in the weapon's own space.
    /// </summary>
    public sealed class LicensedPartSelector
    {
        public IReadOnlyList<string> NodeNames { get; }
        public Float3 BoxMin { get; }
        public Float3 BoxMax { get; }
        public bool ByNodes => NodeNames.Count > 0;
        /// <summary>The part also (or only) takes the triangles whose centre lies in the weapon-space box.</summary>
        public bool HasBox { get; }

        private LicensedPartSelector(string[] nodes, Float3 min, Float3 max, bool box) { NodeNames = nodes; BoxMin = min; BoxMax = max; HasBox = box; }

        public static LicensedPartSelector Nodes(params string[] names)
        {
            if (names == null || names.Length == 0) throw new ArgumentException("ADR-153: a node selector needs at least one node.", nameof(names));
            foreach (var n in names) if (string.IsNullOrEmpty(n)) throw new ArgumentException("ADR-153: empty node name.", nameof(names));
            return new LicensedPartSelector((string[])names.Clone(), default, default, false);
        }

        public static LicensedPartSelector Box(Float3 min, Float3 max)
        {
            if (!(min.X < max.X && min.Y < max.Y && min.Z < max.Z))
                throw new ArgumentException("ADR-153: a box selector's min must be below its max on every axis.");
            return new LicensedPartSelector(Array.Empty<string>(), min, max, true);
        }

        /// <summary>ADR-153: named nodes plus the triangles of any other node inside a box (a stand node and a loose round).</summary>
        public static LicensedPartSelector NodesAndBox(Float3 min, Float3 max, params string[] names)
        {
            Nodes(names); var box = Box(min, max); // validates both halves
            return new LicensedPartSelector((string[])names.Clone(), box.BoxMin, box.BoxMax, true);
        }

        /// <summary>ADR-153: a rigid correction of a part modelled out of place (the Orsis file's magazine lies beside the gun).</summary>
        public LicensedPartMove? Move { get; private set; }

        /// <summary>A copy whose baked part is moved: the point <paramref name="from"/> goes to <paramref name="to"/>, turned by
        /// <paramref name="rotationDegrees"/> (Unity Euler order) about it. Weapon space, metres.</summary>
        public LicensedPartSelector Moved(Float3 from, Float3 to, Float3 rotationDegrees)
        {
            var copy = new LicensedPartSelector((string[])((string[])NodeNames).Clone(), BoxMin, BoxMax, HasBox);
            copy.Move = new LicensedPartMove(from, to, rotationDegrees);
            return copy;
        }

        public bool Contains(Float3 p) => p.X >= BoxMin.X && p.X <= BoxMax.X && p.Y >= BoxMin.Y && p.Y <= BoxMax.Y && p.Z >= BoxMin.Z && p.Z <= BoxMax.Z;
    }

    /// <summary>ADR-153: a part's rigid correction: <c>p' = To + R(RotationDegrees) · (p − From)</c>.</summary>
    public sealed class LicensedPartMove
    {
        public Float3 From { get; }
        public Float3 To { get; }
        public Float3 RotationDegrees { get; }
        public LicensedPartMove(Float3 from, Float3 to, Float3 rotationDegrees) { From = from; To = to; RotationDegrees = rotationDegrees; }
    }

    /// <summary>
    /// ADR-153: a .glb material's surface changed by name: <see cref="Tint"/> multiplies its base colour (the Golden
    /// Eagle's gold over a Desert Eagle), <see cref="Metallic"/> and <see cref="Smoothness"/> replace its own.
    /// </summary>
    public sealed class LicensedFinish
    {
        public string Material { get; }
        public Float3? Tint { get; }
        public float? Metallic { get; }
        public float? Smoothness { get; }

        public LicensedFinish(string material, Float3? tint, float? metallic, float? smoothness)
        {
            if (string.IsNullOrEmpty(material)) throw new ArgumentException("ADR-153: a finish names its material.", nameof(material));
            if (!tint.HasValue && !metallic.HasValue && !smoothness.HasValue) throw new ArgumentException("ADR-153: a finish changes something.");
            if (tint is Float3 t && (t.X < 0f || t.Y < 0f || t.Z < 0f)) throw new ArgumentOutOfRangeException(nameof(tint));
            if (metallic is float m && !(m >= 0f && m <= 1f)) throw new ArgumentOutOfRangeException(nameof(metallic));
            if (smoothness is float s && !(s >= 0f && s <= 1f)) throw new ArgumentOutOfRangeException(nameof(smoothness));
            Material = material; Tint = tint; Metallic = metallic; Smoothness = smoothness;
        }
    }

    /// <summary>
    /// ADR-152/153: a licensed model drawn in place of a packaged weapon mesh wherever that mesh is drawn: in the
    /// first-person hand, in third-person hands, dropped, in flight and in the HUD and kill-feed icons. It is a pinned
    /// .glb under <c>Art/Weapons/&lt;pack&gt;/Resources/&lt;Resource&gt;</c>, or (<see cref="FromView"/>) the weapon's own
    /// licensed first-person pack baked at rest in its weapon bone's frame. It is placed in the packaged mesh's own space
    /// (a gun: pistol grip near the origin, bore along +Z, up +Y, metres; the grenade: body centred, fuse up +Y) as
    /// <c>prop = R(RotationDegrees) · Scale · (model − Origin)</c>. A gun also carries the weapon-space points the
    /// packaged recipe's sockets gave: the support hand, the sight eye and the rail a mounted sight sits on.
    /// From <c>visual.licensedProp</c> in the weapon definition (generated, ADR-077).
    /// </summary>
    public sealed class LicensedPropDefinition
    {
        public string MeshKey { get; }
        /// <summary>Resources folder of the pinned model, e.g. <c>WeaponArt/rgd5</c>; null when <see cref="FromView"/>.</summary>
        public string? Resource { get; }
        /// <summary>The .glb file name without its extension; null when <see cref="FromView"/>.</summary>
        public string? Model { get; }
        /// <summary>ADR-153: the weapon whose licensed first-person pack is baked as the model, or null.</summary>
        public DefinitionId? FromView { get; }
        /// <summary>The model-space point that becomes the prop origin.</summary>
        public Float3 Origin { get; }
        /// <summary>Uniform scale from model units to metres.</summary>
        public float Scale { get; }
        /// <summary>Unity Euler angles (degrees) turning the scaled model into prop space.</summary>
        public Float3 RotationDegrees { get; }
        /// <summary>ADR-153 gun: the handguard point the support palm wraps (weapon space); null for props.</summary>
        public Float3? Support { get; }
        /// <summary>ADR-153 gun: the eye point behind the irons that a third-person head lines up with.</summary>
        public Float3? SightEye { get; }
        /// <summary>ADR-153 gun: the centre top of the rail a mounted sight sits on; null when no sight mounts.</summary>
        public Float3? Rail { get; }
        /// <summary>ADR-153: the magazine part of a static model; a fromView pack uses its magazine bone.</summary>
        public LicensedPartSelector? Magazine { get; }
        /// <summary>ADR-153: the bolt, slide or pump the cycle motion moves, or null.</summary>
        public LicensedPartSelector? Cycle { get; }
        /// <summary>ADR-153: parts of a static model that are not drawn (a loose cartridge, a spare magazine, a built-in scope).</summary>
        public LicensedPartSelector? Hide { get; }
        /// <summary>ADR-153: surface changes to a .glb model's own materials, by name; empty otherwise.</summary>
        public IReadOnlyList<LicensedFinish> Finishes { get; }
        /// <summary>
        /// ADR-153: a model shipped as .fbx with loose textures names its material slots and their pinned textures (as a
        /// licensed pack does); empty for a .glb, whose materials come with it.
        /// </summary>
        public IReadOnlyList<LicensedSlotTextures> Slots { get; }

        public LicensedPropDefinition(string meshKey, string? resource, string? model, Float3 origin, float scale, Float3 rotationDegrees,
            DefinitionId? fromView = null, Float3? support = null, Float3? sightEye = null, Float3? rail = null,
            LicensedPartSelector? magazine = null, LicensedPartSelector? cycle = null, LicensedSlotTextures[]? slots = null,
            LicensedPartSelector? hide = null, LicensedFinish[]? finish = null)
        {
            if (string.IsNullOrEmpty(meshKey)) throw new ArgumentException("ADR-152: a licensed prop needs its mesh key.", nameof(meshKey));
            if (fromView.HasValue)
            {
                if (resource != null || model != null) throw new ArgumentException("ADR-153: a fromView model takes no resource or model.");
                if (magazine != null || cycle != null || hide != null) throw new ArgumentException("ADR-153: a fromView model's parts follow its pack's bones.");
            }
            else
            {
                if (string.IsNullOrEmpty(resource)) throw new ArgumentException("ADR-152: a licensed prop needs its resource folder.", nameof(resource));
                if (string.IsNullOrEmpty(model)) throw new ArgumentException("ADR-152: a licensed prop needs its model.", nameof(model));
            }
            if (!(scale > 0f) || float.IsInfinity(scale)) throw new ArgumentOutOfRangeException(nameof(scale), "ADR-152: scale must be positive.");
            if (support.HasValue != sightEye.HasValue) throw new ArgumentException("ADR-153: a gun model names both its support point and its sight eye.");
            if (rail.HasValue && !support.HasValue) throw new ArgumentException("ADR-153: only a gun model has a rail.", nameof(rail));
            if (finish != null && finish.Length > 0 && (fromView.HasValue || (slots != null && slots.Length > 0)))
                throw new ArgumentException("ADR-153: only a .glb model's own materials take a finish.", nameof(finish));
            if (slots != null && slots.Length > 0 && fromView.HasValue) throw new ArgumentException("ADR-153: a fromView model draws its pack's slots.", nameof(slots));
            MeshKey = meshKey; Resource = resource; Model = model; FromView = fromView; Origin = origin; Scale = scale; RotationDegrees = rotationDegrees;
            Support = support; SightEye = sightEye; Rail = rail; Magazine = magazine; Cycle = cycle; Hide = hide;
            Finishes = finish != null ? (LicensedFinish[])finish.Clone() : Array.Empty<LicensedFinish>();
            Slots = slots != null ? (LicensedSlotTextures[])slots.Clone() : Array.Empty<LicensedSlotTextures>();
        }

        /// <summary>True for a gun model (it names the grip and sight points third-person hands use).</summary>
        public bool IsGun => Support.HasValue;

        /// <summary>The Resources path of the model's imported prefab; null when <see cref="FromView"/>.</summary>
        public string? ModelPath => Resource == null ? null : Resource + "/" + Model;
    }

    public static partial class LicensedProps
    {
        public static readonly IReadOnlyList<LicensedPropDefinition> All = CreateGeneratedProps();

        /// <summary>The licensed model drawn for the packaged mesh <paramref name="meshKey"/>, or null.</summary>
        public static LicensedPropDefinition? ForMeshKey(string meshKey)
        {
            for (int i = 0; i < All.Count; i++)
                if (string.Equals(All[i].MeshKey, meshKey, StringComparison.Ordinal)) return All[i];
            return null;
        }
    }

    /// <summary>
    /// ADR-153: a licensed optic model drawn in place of the packaged ADR-107 sight meshes of <see cref="Sights"/> on every
    /// mount. <see cref="Model"/> is placed in rail space: origin on the rail's top centre, +Z forward, up +Y, metres; the
    /// game adds each mount kind's procedural rail (and a licensed gun's rail offset). <see cref="Eye"/> is the rail-space
    /// point the sight is looked through, which replaces the procedural sight's eye.
    /// </summary>
    public sealed class LicensedSightDefinition
    {
        public string Id { get; }
        public IReadOnlyList<string> Sights { get; }
        public Float3 Eye { get; }
        public LicensedPropDefinition Model { get; }

        public LicensedSightDefinition(string id, string[] sights, Float3 eye, LicensedPropDefinition model)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentException("ADR-153: a licensed sight needs an id.", nameof(id));
            if (sights == null || sights.Length == 0) throw new ArgumentException("ADR-153: a licensed sight draws at least one sight.", nameof(sights));
            if (model == null) throw new ArgumentNullException(nameof(model));
            if (model.ModelPath == null || model.IsGun) throw new ArgumentException("ADR-153: a licensed sight is a pinned static model.", nameof(model));
            Id = id; Sights = (string[])sights.Clone(); Eye = eye; Model = model;
        }
    }

    public static partial class LicensedSights
    {
        public static readonly IReadOnlyList<LicensedSightDefinition> All = CreateGeneratedSights();

        /// <summary>The licensed model drawn for the mounted sight <paramref name="sight"/> (scope8, ...), or null.</summary>
        public static LicensedSightDefinition? ForSight(string sight)
        {
            for (int i = 0; i < All.Count; i++)
                for (int j = 0; j < All[i].Sights.Count; j++)
                    if (string.Equals(All[i].Sights[j], sight, StringComparison.Ordinal)) return All[i];
            return null;
        }
    }
}
