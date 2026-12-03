#nullable enable
using System;
using System.Collections.Generic;
using Shooter.Contracts;

namespace Shooter.Presentation.View
{
    /// <summary>
    /// ADR-152: a licensed static model (a pinned .glb under <c>Art/Weapons/&lt;pack&gt;/Resources/&lt;Resource&gt;</c>)
    /// drawn in place of a built-in prop's packaged mesh wherever that mesh is drawn: in the first-person hand, in
    /// third-person hands and in flight. It is placed in the prop's own space (for the grenade: body centred on the
    /// origin, fuse up +Y, spoon on +X; <c>LoadoutPropGeometry</c>) as
    /// <c>prop = R(RotationDegrees) · Scale · (model − Origin)</c>, where <c>model</c> is the imported model's root space.
    /// From <c>visual.licensedProp</c> in the weapon definition (generated, ADR-077).
    /// </summary>
    public sealed class LicensedPropDefinition
    {
        public string MeshKey { get; }
        /// <summary>Resources folder of the pinned model, e.g. <c>WeaponArt/rgd5</c>.</summary>
        public string Resource { get; }
        /// <summary>The .glb file name without its extension.</summary>
        public string Model { get; }
        /// <summary>The model-space point that becomes the prop origin.</summary>
        public Float3 Origin { get; }
        /// <summary>Uniform scale from model units to metres.</summary>
        public float Scale { get; }
        /// <summary>Unity Euler angles (degrees) turning the scaled model into prop space.</summary>
        public Float3 RotationDegrees { get; }

        public LicensedPropDefinition(string meshKey, string resource, string model, Float3 origin, float scale, Float3 rotationDegrees)
        {
            if (string.IsNullOrEmpty(meshKey)) throw new ArgumentException("ADR-152: a licensed prop needs its mesh key.", nameof(meshKey));
            if (string.IsNullOrEmpty(resource)) throw new ArgumentException("ADR-152: a licensed prop needs its resource folder.", nameof(resource));
            if (string.IsNullOrEmpty(model)) throw new ArgumentException("ADR-152: a licensed prop needs its model.", nameof(model));
            if (!(scale > 0f) || float.IsInfinity(scale)) throw new ArgumentOutOfRangeException(nameof(scale), "ADR-152: scale must be positive.");
            MeshKey = meshKey; Resource = resource; Model = model; Origin = origin; Scale = scale; RotationDegrees = rotationDegrees;
        }

        /// <summary>The Resources path of the model's imported prefab.</summary>
        public string ModelPath => Resource + "/" + Model;
    }

    public static partial class LicensedProps
    {
        public static readonly IReadOnlyList<LicensedPropDefinition> All = CreateGeneratedProps();

        /// <summary>The licensed model drawn for the packaged prop mesh <paramref name="meshKey"/>, or null.</summary>
        public static LicensedPropDefinition? ForMeshKey(string meshKey)
        {
            for (int i = 0; i < All.Count; i++)
                if (string.Equals(All[i].MeshKey, meshKey, StringComparison.Ordinal)) return All[i];
            return null;
        }
    }
}
