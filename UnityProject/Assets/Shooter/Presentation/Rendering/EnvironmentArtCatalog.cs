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

        [Serializable] private sealed class SurfaceJson { public string role = "", set = ""; public float tileMeters, tileMetersV, smoothness; public bool metalnessMap; public float[] meanLinear = Array.Empty<float>(); }
        [Serializable] private sealed class SkyJson
        {
            public string preset = "", file = ""; public float sunU, sunElevation, exposure, sunFraction; public bool sunVisible;
            public float[] skyCells = Array.Empty<float>(), horizonLinear = Array.Empty<float>();
        }

        /// <summary>ADR-137 measured upper-hemisphere grid (<c>Tools/measure_env_skies.py</c>): elevation bands x azimuth cells.</summary>
        public const int SkyBands = 6, SkyAzimuths = 16;
        [Serializable] private sealed class CatalogJson { public int schemaVersion; public SurfaceJson[] surfaces = Array.Empty<SurfaceJson>(); public SkyJson[] skies = Array.Empty<SkyJson>(); }

        /// <summary>
        /// One licensed PBR set (ambientCG 1K): colour (sRGB), OpenGL normal, and (ADR-139) the URP Lit mask packed at
        /// import from the set's occlusion, roughness and optional metalness files (R metallic, G occlusion, A smoothness).
        /// </summary>
        public sealed class Surface
        {
            public string Role = "", Set = "";
            public Texture2D Color = null!, Normal = null!, Mask = null!;
            /// <summary>The set has a metalness map (packed into <see cref="Mask"/> red); otherwise red is 0.</summary>
            public bool Metallic;
            /// <summary>World metres one texture repeat covers along U.</summary>
            public float TileMeters;
            /// <summary>ADR-157: world metres one repeat covers along V (equal to <see cref="TileMeters"/> for square sets).</summary>
            public float TileMetersV;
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
            /// <summary>
            /// ADR-137: mean raw linear radiance (before <see cref="Exposure"/>) of the upper hemisphere, band-major from the
            /// horizon up, <see cref="SkyBands"/> x <see cref="SkyAzimuths"/> RGB cells, with the sun disc clamped out.
            /// </summary>
            public float[] SkyCells = Array.Empty<float>();
            /// <summary>ADR-137: mean raw linear radiance of the 0-6 degree horizon band, the colour distant fog fades into.</summary>
            public Color HorizonLinear;
            /// <summary>ADR-137: share of the sky's horizontal irradiance arriving from within 8 degrees of its brightest point.</summary>
            public float SunFraction;

            /// <summary>Raw linear radiance toward <paramref name="direction"/> (upper hemisphere; below it, the horizon band).</summary>
            public Color Radiance(Vector3 direction)
            {
                if (direction.sqrMagnitude < 1e-12f) return HorizonLinear;
                direction.Normalize();
                float elevation = Mathf.Asin(Mathf.Clamp(direction.y, -1f, 1f)) * Mathf.Rad2Deg;
                if (elevation <= 0f) return HorizonLinear;
                float u = Mathf.Atan2(direction.x, direction.z) / (2f * Mathf.PI) + .5f;
                float band = Mathf.Clamp(elevation / (90f / SkyBands) - .5f, 0f, SkyBands - 1);
                float azimuth = u * SkyAzimuths - .5f;
                int b0 = Mathf.FloorToInt(band), b1 = Mathf.Min(b0 + 1, SkyBands - 1);
                int a0 = Mathf.FloorToInt(azimuth);
                float tb = band - b0, ta = azimuth - a0;
                int Wrap(int a) => ((a % SkyAzimuths) + SkyAzimuths) % SkyAzimuths;
                Color Cell(int b, int a) { int i = (b * SkyAzimuths + Wrap(a)) * 3; return new Color(SkyCells[i], SkyCells[i + 1], SkyCells[i + 2], 1f); }
                return Color.Lerp(Color.Lerp(Cell(b0, a0), Cell(b0, a0 + 1), ta), Color.Lerp(Cell(b1, a0), Cell(b1, a0 + 1), ta), tb);
            }
        }

        /// <summary>Map material roles the catalog can replace (ProductMapView names).</summary>
        public static readonly string[] Roles = { "concrete", "trim", "cover", "ground", "asphalt", "brick", "plaster", "steel", "rooftile", "wood" };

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
                if (!(s.tileMeters > 0f) || s.tileMetersV < 0f || !(s.smoothness >= 0f && s.smoothness <= 1f) || s.meanLinear.Length != 3)
                    throw new InvalidOperationException("Invalid environment surface entry " + s.role);
                string prefix = "EnvArt/" + s.set + "/" + s.set + "_1K-JPG_";
                surfaces.Add(s.role, new Surface
                {
                    Role = s.role, Set = s.set, TileMeters = s.tileMeters, TileMetersV = s.tileMetersV > 0f ? s.tileMetersV : s.tileMeters, Smoothness = s.smoothness,
                    MeanLinear = new Color(s.meanLinear[0], s.meanLinear[1], s.meanLinear[2], 1f),
                    // ADR-139: the roughness file imports as the packed Lit mask (EnvironmentArtPostprocessor).
                    Color = Texture(prefix + "Color"), Normal = Texture(prefix + "NormalGL"), Mask = Texture(prefix + "Roughness"),
                    Metallic = s.metalnessMap
                });
            }
            foreach (string role in Roles)
                if (!surfaces.ContainsKey(role)) throw new InvalidOperationException("Environment art catalog lacks role " + role);
            var skies = new Dictionary<string, Sky>(StringComparer.Ordinal);
            foreach (var s in data.skies)
            {
                if (!(s.exposure > 0f) || s.sunU < 0f || s.sunU > 1f || s.sunElevation < -10f || s.sunElevation > 90f)
                    throw new InvalidOperationException("Invalid environment sky entry " + s.preset);
                if (s.skyCells.Length != SkyBands * SkyAzimuths * 3 || s.horizonLinear.Length != 3 || !(s.sunFraction >= 0f && s.sunFraction <= 1f)
                    || Array.Exists(s.skyCells, v => !(v >= 0f) || float.IsInfinity(v)) || Array.Exists(s.horizonLinear, v => !(v >= 0f) || float.IsInfinity(v)))
                    throw new InvalidOperationException("Environment sky " + s.preset + " lacks its ADR-137 measurement (run Tools/measure_env_skies.py --write).");
                var cube = Resources.Load<Cubemap>("EnvArt/Sky/" + s.file)
                    ?? throw new InvalidOperationException("Environment sky cubemap missing: EnvArt/Sky/" + s.file);
                skies.Add(s.preset, new Sky
                {
                    Preset = s.preset, File = s.file, Cubemap = cube, SunU = s.sunU, SunElevation = s.sunElevation, Exposure = s.exposure, SunVisible = s.sunVisible,
                    SkyCells = s.skyCells, HorizonLinear = new Color(s.horizonLinear[0], s.horizonLinear[1], s.horizonLinear[2], 1f), SunFraction = s.sunFraction
                });
            }
            return new EnvironmentArtCatalog { Surfaces = surfaces, Skies = skies };
        }

        /// <summary>
        /// ADR-139: sets every surface texture's anisotropic level (the tier's <c>PostProcessingTier.AnisoLevel</c>: 2 on
        /// Low, where per-texture anisotropy applies; Balanced/High force their own minimum).
        /// </summary>
        public void ApplyAnisotropy(int level)
        {
            foreach (var surface in Surfaces.Values)
            {
                surface.Color.anisoLevel = level; surface.Normal.anisoLevel = level; surface.Mask.anisoLevel = level;
            }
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
