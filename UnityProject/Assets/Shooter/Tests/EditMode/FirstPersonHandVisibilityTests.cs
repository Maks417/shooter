#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shooter.Contracts;
using Shooter.Game.Contracts;
using Shooter.Generation;
using Shooter.Generation.Environment;
using Shooter.Presentation.Rendering;
using Shooter.Presentation.Rig;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;
using EntityId = Shooter.Contracts.EntityId;

namespace Shooter.Tests
{
    /// <summary>
    /// ADR-142/143: both first-person hands must show on every loadout weapon at hip. The view is rendered through the real
    /// MapSurface path (view-model projection included) with the arms in a flat test green, then again with one hand
    /// collapsed onto its wrist; the green pixels that disappear are the hand area the player actually sees, after the
    /// gun and the forearm occlude it. The ADR-129 support grip, hidden under the handguard and behind its own forearm,
    /// showed almost none.
    /// </summary>
    public sealed class FirstPersonHandVisibilityTests
    {
        // ADR-145: these tests measure the IK first-person path; the licensed AK pilot is tested on its own.
        private bool licensedViewModels;
        [SetUp] public void UseIkPath() { licensedViewModels = ProductActorPresentation.UseLicensedViewModels; ProductActorPresentation.UseLicensedViewModels = false; }
        [TearDown] public void RestoreLicensedViewModels() => ProductActorPresentation.UseLicensedViewModels = licensedViewModels;

        private const int Width = 640, Height = 360;
        /// <summary>
        /// Minimum visible hand area, as a fraction of the 640 x 360 view. The ADR-129 long-gun support hand showed
        /// 0.15-0.25 %, the ADR-142 pose 0.28-0.36 %, the ADR-143 overhand grip 0.43-0.60 % and the ADR-144 licensed glove
        /// 1.5-2.3 % (sidearm support 1.1 %, trigger hands 2.0-6.6 %). ADR-153: on this IK fallback (a weapon with its own
        /// pack draws the pack instead) the G17's licensed grip panels cover more of the trigger glove: 1.48 %.
        /// </summary>
        public const float MinLongGunSupport = .012f, MinPistolSupport = .008f, MinTrigger = .014f;
        /// <summary>ADR-143: cosine between a long gun's support-hand back and the direction to the eye.</summary>
        public const float MinSupportBackFacing = .1f;
        /// <summary>ADR-146: the most open a long gun's support elbow may be (inner angle; ADR-129 to 145 held 152).</summary>
        public const float MaxSupportElbowDegrees = 130f;

        private sealed class Lifecycle : IActorLifecycle, Shooter.Game.Session.IActorStateReader
        {
            public ActorLifecycleState State;
            public int ActiveActorCount => 1;
            public EntityId SpawnLife(ParticipantId p, LifeId l, Float3 f, float y, byte t) => default;
            public void DespawnLife(EntityId e) { }
            public void ResetLife(EntityId e, Float3 f, float y) { }
            public bool TryGetActorState(EntityId e, out ActorLifecycleState state) { state = State; return e.Equals(State.EntityId); }
        }

        [Test]
        public void ViewModelKeepsTheReferenceFramingAtThePivotAtAnyFov()
        {
            // Screen position (tan units of the world camera, scaled to the reference FOV) of a pivot-depth point.
            float Framing(float worldFov, float x)
            {
                var p = ViewModelProjection.Parameters(worldFov, 0f);
                float ndc = p.x * x / (ViewModelProjection.PivotMeters + p.y) / Mathf.Tan(worldFov * .5f * Mathf.Deg2Rad);
                return ndc;
            }
            Assert.That(Framing(100f, .1f), Is.EqualTo(Framing(80f, .1f)).Within(1e-5f), "Same framing at FOV 100 and 80");
            Assert.That(Framing(70f, .1f), Is.EqualTo(Framing(80f, .1f)).Within(1e-5f));
            var ads = ViewModelProjection.Parameters(90f, 1f);
            Assert.That(ads.x, Is.EqualTo(1f).Within(1e-6f)); Assert.That(ads.y, Is.EqualTo(0f).Within(1e-6f));
            // Near parts are drawn smaller than plain perspective would: 15 cm from the eye vs the pivot.
            var hip = ViewModelProjection.Parameters(80f, 0f);
            float near = hip.x / (.15f + hip.y), pivot = hip.x / (ViewModelProjection.PivotMeters + hip.y);
            Assert.That(near / pivot, Is.LessThan(ViewModelProjection.PivotMeters / .15f * .75f));
            // Apparent(): a world point that the normal projection draws where the view-model projection draws the original.
            var eye = new GameObject("Eye").AddComponent<Camera>();
            try
            {
                ViewModelProjection.Apply(eye, 80f, 0f);
                var point = new Vector3(.12f, -.08f, .3f);
                var seen = eye.transform.InverseTransformPoint(ViewModelProjection.Apparent(eye.transform.TransformPoint(point)));
                Assert.That(seen.z, Is.EqualTo(point.z).Within(1e-5f), "same depth");
                Assert.That(seen.x / seen.z, Is.EqualTo(hip.x * point.x / (point.z + hip.y)).Within(1e-5f));
                Assert.That(seen.y / seen.z, Is.EqualTo(hip.x * point.y / (point.z + hip.y)).Within(1e-5f));
            }
            finally { ViewModelProjection.Disable(); Object.DestroyImmediate(eye.gameObject); }
        }

        [Test]
        public void BothHandsShowOnEveryLoadoutWeaponAtHip()
        {
            var root = new GameObject("FP hand visibility");
            int previousQuality = QualitySettings.GetQualityLevel();
            var previousAmbientMode = RenderSettings.ambientMode; var previousAmbient = RenderSettings.ambientLight;
            var owned = new List<Object>();
            var results = new List<string>();
            var failures = new List<string>();
            try
            {
                QualitySettings.SetQualityLevel(0, false);
                RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = new Color(.5f, .5f, .5f);
                var camera = new GameObject("View").AddComponent<Camera>(); camera.transform.SetParent(root.transform, false);
                camera.fieldOfView = 80; camera.nearClipPlane = .05f; camera.farClipPlane = 10;
                camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.5f, .1f, .5f);
                var light = new GameObject("Headlight").AddComponent<Light>(); light.transform.SetParent(root.transform, false);
                light.type = LightType.Directional; light.intensity = 1.2f; light.transform.rotation = Quaternion.Euler(20, 10, 0);
                ViewModelProjection.Apply(camera, 80f, 0f);
                var hash = ContentIdentity.Hash(System.Text.Encoding.ASCII.GetBytes("fp-hand-visibility"));
                var visuals = PackagedVisualPayloads.FromBuild(MapPackageBuilder.Build("training-compound", "low", hash));
                var presentation = ProductActorPresentation.Create(root.transform, camera); presentation.BindPackagedVisuals(visuals);
                var lifecycle = new Lifecycle();
                var green = new Material(Shader.Find("Shooter/MapSurface")) { name = "Hand visibility green" }; owned.Add(green);
                green.SetColor("_BaseColor", new Color(0f, 1f, 0f)); green.SetFloat("_Smoothness", 0f); green.SetFloat("_Metallic", 0f);
                ulong entity = 100;
                foreach (var (weapon, slot) in new[] { ("ak47", (byte)0), ("m4a1", (byte)0), ("mk14", (byte)0), ("m870", (byte)0), ("g17", (byte)1), ("golden-eagle", (byte)1) })
                {
                    var id = new EntityId(++entity);
                    lifecycle.State = new ActorLifecycleState(id, 1, true, 100, default, 0, 0, slot, 7, 35, WeaponAction.Ready, new DefinitionId("weapons/" + weapon));
                    var snapshot = new MatchViewSnapshot(1, 10, 10, 53990, GameMatchPhase.Playing, MatchOutcome.None, FinishReason.None, 0, 0,
                        new[] { new ParticipantState(new ParticipantId(1), "Visibility", 1, true, id, new LifeId((uint)entity), true, 0, 0, 0) }, 0);
                    for (int settle = 0; settle < 10; settle++)
                        presentation.Sync(snapshot, lifecycle, null, 0, id, false, .1f, Array.Empty<CombatEvent>(), (uint)(400 + settle));
                    var arms = presentation.FirstPersonArms ?? throw new AssertionException("No first-person arms for " + weapon);
                    Assert.That(arms.HasFirstPersonSkin, "ADR-144: the licensed glove-and-sleeve arms draw the first-person view");
                    if (slot == 0)
                    {
                        // ADR-143: the overhand support grip turns the back of the hand toward the eye (ADR-142's palm-up
                        // grip turned it down and away).
                        var held = camera.transform.Cast<Transform>().First(t => t.name.StartsWith("Local FP") && t.gameObject.activeSelf);
                        var (_, back) = Shooter.Presentation.View.WeaponVisualProfiles.Require(new DefinitionId("weapons/" + weapon)).ViewPose.SupportFrame();
                        float facing = Vector3.Dot(held.TransformDirection(new Vector3(back.X, back.Y, back.Z)).normalized,
                            (camera.transform.position - arms.ArmWrist(1)).normalized);
                        results.Add($"{weapon} supportBackFacing={facing:F2}");
                        if (facing < MinSupportBackFacing) failures.Add(weapon + " support hand turns its back away from the view " + facing.ToString("F2"));
                        // ADR-146: the support arm bends at the elbow instead of reaching nearly straight from behind the eye.
                        float elbow = arms.ArmElbowDegrees(1);
                        results.Add($"{weapon} supportElbow={elbow:F0}");
                        if (elbow > MaxSupportElbowDegrees) failures.Add(weapon + " support elbow nearly straight " + elbow.ToString("F0"));
                    }
                    var originals = arms.Renderers.ToDictionary(r => r, r => r.sharedMaterials);
                    try
                    {
                        foreach (var r in arms.Renderers) r.sharedMaterials = Enumerable.Repeat(green, r.sharedMaterials.Length).ToArray();
                        bool[] all = GreenMask(camera, owned);
                        int[] visible = new int[2];
                        for (int side = 0; side < 2; side++)
                        {
                            arms.CollapseFirstPersonHand(side);
                            bool[] without = GreenMask(camera, owned);
                            for (int i = 0; i < all.Length; i++) if (all[i] && !without[i]) visible[side]++;
                            presentation.Sync(snapshot, lifecycle, null, 0, id, false, .1f, Array.Empty<CombatEvent>(), (uint)(420 + side));
                        }
                        float trigger = visible[0] / (float)(Width * Height), support = visible[1] / (float)(Width * Height);
                        results.Add($"{weapon} trigger={visible[0]}px ({trigger:P2}) support={visible[1]}px ({support:P2})");
                        if (trigger < MinTrigger) failures.Add(weapon + " trigger hand " + trigger.ToString("P2"));
                        if (support < (slot == 0 ? MinLongGunSupport : MinPistolSupport)) failures.Add(weapon + " support hand " + support.ToString("P2"));
                    }
                    finally { foreach (var pair in originals) pair.Key.sharedMaterials = pair.Value; }
                }
            }
            finally
            {
                foreach (var o in owned) if (o != null) Object.DestroyImmediate(o);
                Object.DestroyImmediate(root);
                ViewModelProjection.Disable();
                QualitySettings.SetQualityLevel(previousQuality, false);
                RenderSettings.ambientMode = previousAmbientMode; RenderSettings.ambientLight = previousAmbient;
            }
            Debug.Log("SHOOTER_FP_HAND_VISIBILITY " + string.Join("; ", results));
            Assert.That(failures, Is.Empty, "Hands hidden: " + string.Join(", ", failures) + " | " + string.Join("; ", results));
        }

        /// <summary>
        /// Renders the camera (skinned meshes baked first: synchronous editor renders can keep stale skin matrices) and
        /// marks the pixels where the test green shows.
        /// </summary>
        private static bool[] GreenMask(Camera camera, List<Object> owned)
        {
            var sources = camera.GetComponentsInChildren<SkinnedMeshRenderer>().Where(r => r.enabled).ToArray();
            var proxies = new List<GameObject>(); var meshes = new List<Mesh>();
            var target = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear); target.Create();
            var prior = RenderTexture.active; Texture2D? pixels = null;
            try
            {
                foreach (var source in sources)
                {
                    var mesh = new Mesh(); source.BakeMesh(mesh); meshes.Add(mesh);
                    var proxy = new GameObject("Baked hand"); proxy.transform.SetPositionAndRotation(source.transform.position, source.transform.rotation); proxies.Add(proxy);
                    proxy.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var renderer = proxy.AddComponent<MeshRenderer>(); renderer.sharedMaterials = source.sharedMaterials;
                    renderer.SetShaderUserValue(source.GetShaderUserValue());
                    source.enabled = false;
                }
                var request = new UniversalRenderPipeline.SingleCameraRequest { destination = target };
                RenderPipeline.SubmitRenderRequest(camera, request); RenderPipeline.SubmitRenderRequest(camera, request);
                RenderTexture.active = target; pixels = new Texture2D(Width, Height, TextureFormat.RGBA32, false, true);
                pixels.ReadPixels(new Rect(0, 0, Width, Height), 0, 0); pixels.Apply();
                var data = pixels.GetPixels32();
                var mask = new bool[data.Length];
                for (int i = 0; i < data.Length; i++) mask[i] = data[i].g > 50 && data[i].g > data[i].r * 2 && data[i].g > data[i].b * 2;
                return mask;
            }
            finally
            {
                RenderTexture.active = prior; target.Release(); Object.DestroyImmediate(target);
                if (pixels != null) Object.DestroyImmediate(pixels);
                foreach (var source in sources) source.enabled = true;
                foreach (var proxy in proxies) Object.DestroyImmediate(proxy);
                foreach (var mesh in meshes) Object.DestroyImmediate(mesh);
            }
        }
    }
}
