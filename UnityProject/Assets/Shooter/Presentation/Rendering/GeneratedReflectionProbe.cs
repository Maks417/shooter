#nullable enable
using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace Shooter.Presentation
{
    /// <summary>One-shot reflection probe for ~10m diagnostic galleries. Bake/refresh once on setup, never per frame.</summary>
    public sealed class GeneratedReflectionProbe : IDisposable
    {
        public const float DefaultBoxSizeMeters = 12f;
        public const float DefaultIntensity = 1f;
        public const int DefaultResolution = 128;
        /// <summary>ADR-106: the product map probe renders at 256 px (rendered once at map install).</summary>
        public const int ProductMapResolution = 256;
        /// <summary>Product map outdoor probe: larger capture volume for arena compounds; bake once, never per frame.</summary>
        public const float ProductMapBoxSizeMeters = 48f;
        /// <summary>Product maps: slightly hotter probe so metal cover and asphalt specular read without HDR.</summary>
        public const float ProductMapIntensity = 1.28f;

        private GameObject? root;
        private ReflectionProbe? probe;
        private bool disposed;

        public ReflectionProbe? Probe => probe;
        public bool BakeRan { get; private set; }
        public int BakeId { get; private set; } = -1;

        public static GeneratedReflectionProbe Apply(Transform parent) =>
            Apply(parent, DefaultBoxSizeMeters, DefaultIntensity, DefaultResolution);

        public static GeneratedReflectionProbe Apply(Transform parent, float boxSizeMeters, float intensity, int resolution)
        {
            Validate(boxSizeMeters, intensity, resolution);
            var owned = new GeneratedReflectionProbe();
            try
            {
                owned.Initialize(parent, boxSizeMeters, intensity, resolution);
                return owned;
            }
            catch
            {
                owned.Dispose();
                throw;
            }
        }

        private void Initialize(Transform parent, float boxSizeMeters, float intensity, int resolution)
        {
            root = new GameObject("Generated reflection probe");
            if (parent != null) root.transform.SetParent(parent, false);
            root.transform.localPosition = new Vector3(0f, 1.5f, 0f);

            probe = root.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing;
            probe.importance = 1;
            probe.intensity = intensity;
            probe.boxProjection = false;
            probe.size = new Vector3(boxSizeMeters, boxSizeMeters * .5f, boxSizeMeters);
            probe.center = Vector3.zero;
            probe.nearClipPlane = .1f;
            probe.farClipPlane = Mathf.Max(boxSizeMeters * 1.25f, 20f);
            probe.clearFlags = ReflectionProbeClearFlags.Skybox;
            probe.cullingMask = ~0;
            probe.resolution = resolution;
            probe.hdr = false;
            probe.shadowDistance = 0f;

            // One-shot capture for the diagnostic scene; callers must not RenderProbe every frame.
            BakeId = probe.RenderProbe();
            BakeRan = BakeId >= 0;
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            probe = null;
            if (root != null)
            {
                if (Application.isPlaying) UnityEngine.Object.Destroy(root);
                else UnityEngine.Object.DestroyImmediate(root);
            }
            root = null;
            BakeRan = false;
            BakeId = -1;
        }

        /// <summary>
        /// ADR-134 (Balanced/High): four box-projected probes, one per quadrant of the playable frame, rendered once at
        /// map install and blended by the pipeline. Reflections then come from the nearby walls instead of one capture
        /// at the map centre or the sky. They take precedence over the central probe inside their boxes.
        /// </summary>
        public static GeneratedReflectionProbe[] ApplyQuadrants(Transform parent, Vector2 halfExtent, float heightMeters, float intensity, int resolution)
        {
            Validate(Mathf.Min(64f, Mathf.Max(halfExtent.x, halfExtent.y)), intensity, resolution);
            var probes = new GeneratedReflectionProbe[4];
            try
            {
                for (int q = 0; q < 4; q++)
                {
                    float sx = (q & 1) == 0 ? -1f : 1f, sz = (q & 2) == 0 ? -1f : 1f;
                    // Each box covers its quadrant plus 15 % overlap toward the centre, so the blend has a seam band.
                    var size = new Vector3(halfExtent.x * 1.15f, heightMeters, halfExtent.y * 1.15f);
                    var centre = new Vector3(sx * halfExtent.x * .5f, 1.5f, sz * halfExtent.y * .5f);
                    var owned = new GeneratedReflectionProbe();
                    probes[q] = owned;
                    owned.InitializeBox(parent, "Quadrant reflection probe " + q, centre, size, intensity, resolution);
                }
                return probes;
            }
            catch
            {
                foreach (var p in probes) p?.Dispose();
                throw;
            }
        }

        private void InitializeBox(Transform parent, string name, Vector3 position, Vector3 size, float intensity, int resolution)
        {
            root = new GameObject(name);
            if (parent != null) root.transform.SetParent(parent, false);
            root.transform.localPosition = position;
            probe = root.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing;
            probe.importance = 2;
            probe.intensity = intensity;
            probe.boxProjection = true;
            probe.size = size;
            // Box centre at mid-height of the capture volume, the capture point at eye height.
            probe.center = new Vector3(0f, size.y * .5f - 1.5f, 0f);
            probe.blendDistance = 3f;
            probe.nearClipPlane = .1f;
            probe.farClipPlane = Mathf.Max(size.x, size.z) * 1.5f;
            probe.clearFlags = ReflectionProbeClearFlags.Skybox;
            probe.cullingMask = ~0;
            probe.resolution = resolution;
            probe.hdr = false;
            probe.shadowDistance = 0f;
            BakeId = probe.RenderProbe();
            BakeRan = BakeId >= 0;
        }

        public static void Validate(float boxSizeMeters, float intensity, int resolution)
        {
            if (!Finite(boxSizeMeters) || boxSizeMeters < 1f || boxSizeMeters > 64f)
                throw new ArgumentOutOfRangeException(nameof(boxSizeMeters), "Box size must be finite in [1,64] meters.");
            if (!Finite(intensity) || intensity < 0f || intensity > 8f)
                throw new ArgumentOutOfRangeException(nameof(intensity), "Intensity must be finite in [0,8].");
            if (resolution != 16 && resolution != 32 && resolution != 64 && resolution != 128 && resolution != 256)
                throw new ArgumentOutOfRangeException(nameof(resolution), "Resolution must be 16/32/64/128/256.");
        }

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
