#nullable enable
using UnityEngine;

namespace Shooter.Presentation.Rendering
{
    /// <summary>
    /// ADR-142: the first-person view-model projection (ShooterViewModel.hlsl). Renderers flagged with
    /// <see cref="UserValueBit"/> are drawn through a view-space "dolly zoom": pushed <see cref="DollyMeters"/> further
    /// away and scaled on screen by k = [tan(world FOV / 2) / tan(<see cref="FieldOfViewDegrees"/> / 2)] x
    /// (<see cref="PivotMeters"/> + dolly) / <see cref="PivotMeters"/>. Parts at the pivot depth keep exactly the framing they
    /// have at the reference FOV (the reviewed default) at every world FOV setting, and nearer parts (the forearms at the
    /// lens) are drawn smaller instead of ballooning. Depth is (near + dz) / (depth + dz): the near plane clips where the
    /// unmoved geometry crosses it, and the view model tests as if close to the lens, so walls no longer cut through the
    /// gun. ADS blends k and dz to the identity, so sights and scopes keep their ADS framing.
    /// </summary>
    public static class ViewModelProjection
    {
        /// <summary>Bit of the renderer user value that marks a first-person renderer (bit 31 marks an actor).</summary>
        public const uint UserValueBit = 0x40000000u;
        /// <summary>Reference field of view whose framing the view model keeps (vertical degrees; the default hip FOV).</summary>
        public const float FieldOfViewDegrees = 80f;
        /// <summary>Depth whose framing the dolly keeps (metres): about the receiver and hands.</summary>
        public const float PivotMeters = .40f;
        /// <summary>How far the view model is pushed back (metres); the screen scale compensates at the pivot.</summary>
        public const float DollyMeters = .15f;

        private static readonly int GlobalId = Shader.PropertyToID("_ShooterViewModel");

        /// <summary>Current screen scale k (1 = identity).</summary>
        public static float Scale { get; private set; } = 1f;
        /// <summary>Current push (metres).</summary>
        public static float Push { get; private set; }
        private static Transform? eye;
        private static float lastWorld = FieldOfViewDegrees, lastAds;
        /// <summary>
        /// ADR-145: the framing FOV of the view model now shown, when it is not <see cref="FieldOfViewDegrees"/>: a
        /// licensed view model authored for a narrower first-person view (set by the presentation while it shows).
        /// </summary>
        public static float? ModelFieldOfViewOverride { get; private set; }
        /// <summary>
        /// ADR-147: the dolly stays on at ADS (instead of blending to the identity). The dolly scales about the view axis,
        /// so a sight on the axis stays on it, and parts at the lens (a licensed pack's stock and trigger arm under the
        /// eye) draw smaller and further instead of being cut by the near plane.
        /// </summary>
        public static bool KeepsDollyAtAds { get; private set; }

        /// <summary>Sets or clears the model framing FOV (and whether the dolly stays on at ADS) and re-applies the
        /// projection to the last view camera.</summary>
        public static void SetModelFieldOfView(float? degrees, bool keepDollyAtAds = false)
        {
            if (ModelFieldOfViewOverride == degrees && KeepsDollyAtAds == keepDollyAtAds) return;
            ModelFieldOfViewOverride = degrees;
            KeepsDollyAtAds = keepDollyAtAds;
            if (eye != null) Shader.SetGlobalVector(GlobalId, Store(Parameters(lastWorld, lastAds)));
        }

        private static Vector4 Store(Vector2 p) { Scale = p.x; Push = p.y; return new Vector4(Scale, Push, 0f, 0f); }

        /// <summary>The (k, dz) pair for a world FOV and an ADS blend (0 hip, 1 full ADS).</summary>
        public static Vector2 Parameters(float worldFovDegrees, float adsBlend)
        {
            float world = Mathf.Clamp(worldFovDegrees, 1f, 179f) * .5f * Mathf.Deg2Rad, model = (ModelFieldOfViewOverride ?? FieldOfViewDegrees) * .5f * Mathf.Deg2Rad;
            float ads = KeepsDollyAtAds ? 0f : Mathf.Clamp01(adsBlend);
            float hipScale = Mathf.Tan(world) / Mathf.Tan(model) * (PivotMeters + DollyMeters) / PivotMeters;
            return new Vector2(Mathf.Lerp(hipScale, 1f, ads), Mathf.Lerp(DollyMeters, 0f, ads));
        }

        /// <summary>Sets the projection for this frame's view camera (call after its field of view is set).</summary>
        public static void Apply(Camera camera, float worldFovDegrees, float adsBlend)
        {
            lastWorld = worldFovDegrees; lastAds = adsBlend;
            eye = camera != null ? camera.transform : null;
            Shader.SetGlobalVector(GlobalId, Store(Parameters(worldFovDegrees, adsBlend)));
        }

        /// <summary>Turns the projection off (identity), for tools and cameras other than the view camera.</summary>
        public static void Disable()
        {
            Scale = 1f; Push = 0f;
            Shader.SetGlobalVector(GlobalId, new Vector4(1f, 0f, 0f, 0f));
        }

        /// <summary>
        /// Where a view-model point appears to the world camera: a world position, at the point's own depth, that the
        /// normal projection draws where the view-model projection draws <paramref name="world"/>. Effects spawned at a
        /// view-model point (muzzle flash, tracer start, blade trail, grenade arc) use it so they stay on the gun.
        /// </summary>
        public static Vector3 Apparent(Vector3 world)
        {
            if (eye == null || (Mathf.Approximately(Scale, 1f) && Push == 0f)) return world;
            Vector3 v = eye.InverseTransformPoint(world);
            if (v.z <= 1e-4f) return world;
            float depth = v.z, pushed = v.z + Push;
            // Same screen position as (k x, k y, z + dz), moved back along its ray to the original depth.
            float f = Scale * depth / pushed;
            return eye.TransformPoint(new Vector3(v.x * f, v.y * f, depth));
        }

        /// <summary>The renderer user value with the view-model bit set.</summary>
        public static uint Flag(uint userValue) => userValue | UserValueBit;
    }
}
