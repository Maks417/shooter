#nullable enable
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shooter.Presentation.Rendering
{
    /// <summary>
    /// ADR-135 catalog of the licensed CC0 environment art (Resources/EnvArt/env-art.json beside the hash-pinned files):
    /// PBR surface sets per map material role and an HDRI sky per atmosphere preset. Every entry must load, or the
    /// catalog throws (no silent fallback to the procedural planes or the numeric sky).
    /// </summary>
    public sealed class EnvironmentArtCatalog
    {
        public const string ResourcePath = "EnvArt/env-art";
        public const int SchemaVersion = 1;

        [Serializable] private sealed class SurfaceJson { public string role = "", set = ""; public float tileMeters, smoothness; public bool metalnessMap; public float[] meanLinear = Array.Empty<float>(); }
        [Serializable] private sealed class SkyJson { public string preset = "", file = ""; public float sunU, sunElevation, exposure; public bool sunVisible; }
        [Serializable] private sealed class CatalogJson { public int schemaVersion; public SurfaceJson[] surfaces = Array.Empty<SurfaceJson>(); public SkyJson[] skies = Array.Empty<SkyJson>(); }

        /// <summary>One licensed PBR set (ambientCG 1K): colour (sRGB), OpenGL normal, ambient occlusion, roughness, optional metalness.</summary>
        public sealed class Surface
        {
            public string Role = "", Set = "";
            public Texture2D Color = null!, Normal = null!, Occlusion = null!, Roughness = null!;
            public Texture2D? Metalness;
            /// <summary>World metres one texture repeat covers.</summary>
            public float TileMeters;
            /// <summary>Smoothness scale applied to (1 - roughness map).</summary>
            public float Smoothness;
            /// <summary>Mean linear albedo of the colour map (computed when the set was pinned), for palette-preserving tints.</summary>
            public Color MeanLinear;
        }

        /// <summary>One licensed HDRI sky (Poly Haven 2K pure sky) imported as a glossy-convolved cubemap.</summary>
        public sealed class Sky
        {
            public string Preset = "", File = "";
            public Cubemap Cubemap = null!;
            /// <summary>Equirectangular U (0..1) and elevation (degrees) of the sun in the source image.</summary>
            public float SunU, SunElevation;
            /// <summary>Linear multiplier that brings the sky to the preset's reviewed brightness.</summary>
            public float Exposure;
            /// <summary>The image holds a visible sun disc; the map's light then follows it.</summary>
            public bool SunVisible;
        }

        /// <summary>Map material roles the catalog can replace (ProductMapView names).</summary>
        public static readonly string[] Roles = { "concrete", "trim", "cover", "ground", "asphalt" };

        public IReadOnlyDictionary<string, Surface> Surfaces { get; private set; } = new Dictionary<string, Surface>();
        public IReadOnlyDictionary<string, Sky> Skies { get; private set; } = new Dictionary<string, Sky>();

        private static EnvironmentArtCatalog? cached;

        /// <summary>The shipped catalog, loaded once per process.</summary>
        public static EnvironmentArtCatalog Load()
        {
            if (cached != null) return cached;
            var text = Resources.Load<TextAsset>(ResourcePath)
                ?? throw new InvalidOperationException("ADR-135 environment art catalog missing (Resources/" + ResourcePath + ".json); no procedural fallback.");
            cached = Parse(text.text);
            return cached;
        }

        public static EnvironmentArtCatalog Parse(string json)
        {
            var data = JsonUtility.FromJson<CatalogJson>(json) ?? throw new InvalidOperationException("Malformed environment art catalog.");
            if (data.schemaVersion != SchemaVersion) throw new InvalidOperationException("Unsupported environment art catalog schema " + data.schemaVersion);
            var surfaces = new Dictionary<string, Surface>(StringComparer.Ordinal);
            foreach (var s in data.surfaces)
            {
                if (Array.IndexOf(Roles, s.role) < 0) throw new InvalidOperationException("Unknown environment surface role " + s.role);
                if (!(s.tileMeters > 0f) || !(s.smoothness >= 0f && s.smoothness <= 1f) || s.meanLinear.Length != 3)
                    throw new InvalidOperationException("Invalid environment surface entry " + s.role);
                string prefix = "EnvArt/" + s.set + "/" + s.set + "_1K-JPG_";
                surfaces.Add(s.role, new Surface
                {
                    Role = s.role, Set = s.set, TileMeters = s.tileMeters, Smoothness = s.smoothness,
                    MeanLinear = new Color(s.meanLinear[0], s.meanLinear[1], s.meanLinear[2], 1f),
                    Color = Texture(prefix + "Color"), Normal = Texture(prefix + "NormalGL"),
                    Occlusion = Texture(prefix + "AmbientOcclusion"), Roughness = Texture(prefix + "Roughness"),
                    Metalness = s.metalnessMap ? Texture(prefix + "Metalness") : null
                });
            }
            foreach (string role in Roles)
                if (!surfaces.ContainsKey(role)) throw new InvalidOperationException("Environment art catalog lacks role " + role);
            var skies = new Dictionary<string, Sky>(StringComparer.Ordinal);
            foreach (var s in data.skies)
            {
                if (!(s.exposure > 0f) || s.sunU < 0f || s.sunU > 1f || s.sunElevation < -10f || s.sunElevation > 90f)
                    throw new InvalidOperationException("Invalid environment sky entry " + s.preset);
                var cube = Resources.Load<Cubemap>("EnvArt/Sky/" + s.file)
                    ?? throw new InvalidOperationException("Environment sky cubemap missing: EnvArt/Sky/" + s.file);
                skies.Add(s.preset, new Sky { Preset = s.preset, File = s.file, Cubemap = cube, SunU = s.sunU, SunElevation = s.sunElevation, Exposure = s.exposure, SunVisible = s.sunVisible });
            }
            return new EnvironmentArtCatalog { Surfaces = surfaces, Skies = skies };
        }

        private static Texture2D Texture(string resource) =>
            Resources.Load<Texture2D>(resource) ?? throw new InvalidOperationException("Environment art texture missing: " + resource);

        /// <summary>
        /// World direction toward the sun of a sky image, for the latitude-longitude layout of Unity's cylindrical cubemap
        /// import: the image centre (U = 0.5) is world +Z and U turns toward +X, so the yaw from +Z is (U - 0.5) x 360
        /// degrees. Calibrated with <c>ShooterMapCapture.SunProbe</c>: the Old Town sun (U 0.595) crossed the view centre at
        /// a 33.6 degree heading against 34.2 predicted. The map's light follows this direction, so skybox, reflections and
        /// shadows agree without rotating the sky.
        /// </summary>
        public static Vector3 TowardSun(float sunU, float elevationDegrees)
        {
            float yaw = (sunU - .5f) * 2f * Mathf.PI, elevation = elevationDegrees * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(yaw) * Mathf.Cos(elevation), Mathf.Sin(elevation), Mathf.Cos(yaw) * Mathf.Cos(elevation)).normalized;
        }
    }
}
