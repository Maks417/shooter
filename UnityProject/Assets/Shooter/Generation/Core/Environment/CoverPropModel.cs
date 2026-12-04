#nullable enable
using System;
using System.Collections.Generic;
using Shooter.Contracts;

namespace Shooter.Generation.Environment
{
    /// <summary>How a prop model is laid out in the box it replaces.</summary>
    public enum CoverPropLayout
    {
        /// <summary>Layers of box-like props tiling a cover block.</summary>
        Stack = 1,
        /// <summary>Upright props on a grid inside a cover block.</summary>
        Barrels = 2,
        /// <summary>One model per 2.6 m of a cargo-container box.</summary>
        Container = 3,
        /// <summary>One model filling a parked vehicle feature's envelope.</summary>
        Vehicle = 4
    }

    /// <summary>
    /// ADR-156, ADR-160: one licensed map prop model, a row of Content/Props/cover-props.json. The file is
    /// Resources "EnvArt/props/<see cref="ModelName"/>".
    /// </summary>
    public sealed class CoverPropModel
    {
        public string Id { get; }
        public string ModelName { get; }
        public CoverPropLayout Layout { get; }
        /// <summary>Stack and barrel models: the size in metres (X, Y, Z; long axis Z) the model is drawn at before it is fitted to its cell.</summary>
        public Float3 Size { get; }
        /// <summary>Bullet impacts on the replaced box sound and spark as metal.</summary>
        public bool Metal { get; }
        /// <summary>Alternate stack items face the other way.</summary>
        public bool FlipLayers { get; }
        /// <summary>Degrees about the vertical that bring the model's long axis onto +Z with its front at +Z.</summary>
        public float TurnDegrees { get; }
        /// <summary><see cref="Size"/> is this many times the size the file measures.</summary>
        public float FileScale { get; }
        /// <summary>Scene nodes left out (a loose extra part), by name.</summary>
        public IReadOnlyList<string> SkipNodes { get; }

        public CoverPropModel(string id, string modelName, CoverPropLayout layout, Float3 size, bool metal, bool flipLayers, float turnDegrees, float fileScale, string[] skipNodes)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentException("A prop model needs an id.", nameof(id));
            if (string.IsNullOrEmpty(modelName)) throw new ArgumentException("A prop model needs a file name.", nameof(modelName));
            bool sized = layout == CoverPropLayout.Stack || layout == CoverPropLayout.Barrels;
            if (sized && (size.X <= 0f || size.Y <= 0f || size.Z <= 0f)) throw new ArgumentOutOfRangeException(nameof(size));
            if (fileScale <= 0f) throw new ArgumentOutOfRangeException(nameof(fileScale));
            Id = id; ModelName = modelName; Layout = layout; Size = size; Metal = metal; FlipLayers = flipLayers;
            TurnDegrees = turnDegrees; FileScale = fileScale; SkipNodes = skipNodes ?? throw new ArgumentNullException(nameof(skipNodes));
        }

        public override string ToString() => Id;
    }

    /// <summary>
    /// The map prop models, generated from Content/Props/cover-props.json by Tools/generate_prop_catalog.py. Adding a
    /// model is a row in that file; nothing here or in presentation names a model.
    /// </summary>
    public static partial class CoverPropCatalog
    {
        private static readonly CoverPropModel[] CoverModels = CreateGeneratedCover();
        private static readonly Dictionary<ArenaFeatureKind, CoverPropModel> Vehicles = CreateGeneratedVehicles();

        /// <summary>Block cover models in choice order: a block draws row (hash of its stable id) % count.</summary>
        public static IReadOnlyList<CoverPropModel> Cover => CoverModels;

        /// <summary>The cargo-container model.</summary>
        public static CoverPropModel Container { get; } = CreateGeneratedContainer();

        /// <summary>The licensed model of a vehicle feature kind; false when the kind keeps its code-drawn dressing.</summary>
        public static bool TryGetVehicle(ArenaFeatureKind kind, out CoverPropModel model) => Vehicles.TryGetValue(kind, out model!);

        /// <summary>Every model: cover, the container, then vehicles in feature-kind order.</summary>
        public static IEnumerable<CoverPropModel> All
        {
            get
            {
                foreach (var model in CoverModels) yield return model;
                yield return Container;
                var kinds = new List<ArenaFeatureKind>(Vehicles.Keys);
                kinds.Sort();
                foreach (var kind in kinds) yield return Vehicles[kind];
            }
        }
    }
}
