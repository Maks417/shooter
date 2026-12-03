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
using Shooter.Presentation.View;
using UnityEngine;
using Object = UnityEngine.Object;
using EntityId = Shooter.Contracts.EntityId;

namespace Shooter.Tests
{
    /// <summary>ADR-145/147/148/149: licensed packs (AK, M4, G17, knife) replace the procedural first-person gun and play their own clips.</summary>
    public sealed class LicensedViewModelTests
    {
        private sealed class Lifecycle : IActorLifecycle, Shooter.Game.Session.IActorStateReader
        {
            public ActorLifecycleState State;
            public int ActiveActorCount => 1;
            public EntityId SpawnLife(ParticipantId p, LifeId l, Float3 f, float y, byte t) => default;
            public void DespawnLife(EntityId e) { }
            public void ResetLife(EntityId e, Float3 f, float y) { }
            public bool TryGetActorState(EntityId e, out ActorLifecycleState state) { state = State; return e.Equals(State.EntityId); }
        }

        [TestCase("ak47")]
        [TestCase("m4a1")]
        [TestCase("g17")]
        // ADR-153: static licensed guns held by a donor pack's rig.
        [TestCase("ak102")]
        [TestCase("m16")]
        [TestCase("mk16")]
        [TestCase("mk14")]
        [TestCase("m24")]
        [TestCase("m870")]
        [TestCase("mtac338")]
        [TestCase("golden-eagle")]
        public void LicensedPackDrawsItsGunPlaysItsClipsAndHandsBackToTheIkPath(string pilot)
        {
            var pack = LicensedViewPack.For(new DefinitionId("weapons/" + pilot))!;
            Assert.That(ProductActorPresentation.UseLicensedViewModels, Is.True, "the pilot is on in the product");
            var root = new GameObject("AK pilot test");
            try
            {
                var camera = new GameObject("View").AddComponent<Camera>(); camera.transform.SetParent(root.transform, false);
                camera.fieldOfView = 80; camera.nearClipPlane = .05f; camera.farClipPlane = 10;
                ViewModelProjection.Apply(camera, 80f, 0f);
                var presentation = ProductActorPresentation.Create(root.transform, camera);
                presentation.BindPackagedVisuals(PackagedVisualPayloads.FromBuild(MapPackageBuilder.Build("training-compound", "low",
                    ContentIdentity.Hash(System.Text.Encoding.ASCII.GetBytes("ak-pilot")))));
                // ADR-153: the iron sight line is under test; a gun whose factory sight is an optic carries its irons here.
                presentation.SightReader = _ => new DefinitionId("sights/irons");
                var lifecycle = new Lifecycle();
                var id = new EntityId(7);
                MatchViewSnapshot Snapshot() => new MatchViewSnapshot(1, 10, 10, 53990, GameMatchPhase.Playing, MatchOutcome.None, FinishReason.None, 0, 0,
                    new[] { new ParticipantState(new ParticipantId(1), "Pilot", 1, true, id, new LifeId(1), true, 0, 0, 0) }, 0);
                uint tick = 100;
                byte held = WeaponVisualProfiles.Require(pack.Weapon).Family == WeaponVisualFamily.Sidearm ? (byte)1 : (byte)0; // the sidearm slot
                void Run(string weapon, byte slot, bool aim, int frames, params CombatEvent[] events)
                {
                    lifecycle.State = new ActorLifecycleState(id, 1, true, 100, default, 0, 0, slot, 30, 90, WeaponAction.Ready, new DefinitionId("weapons/" + weapon));
                    for (int i = 0; i < frames; i++)
                        presentation.Sync(Snapshot(), lifecycle, null, 0, id, aim, .05f, i == 0 ? events : Array.Empty<CombatEvent>(), tick++);
                }
                Run(pilot, held, false, 20);
                Assert.That(presentation.LicensedViewModelActive, Is.True, pilot + " shows its licensed view model");
                var view = presentation.LicensedView!;
                Assert.That(view.Renderers.All(r => r.enabled), "licensed gun and arms drawn");
                Assert.That(view.Renderers.OfType<SkinnedMeshRenderer>().All(r => (r.GetShaderUserValue() & ViewModelProjection.UserValueBit) != 0),
                    "licensed renderers take the view-model projection");
                Assert.That(presentation.FirstPersonArms!.Renderers.Any(r => r.enabled), Is.False, "the IK arms are hidden");
                var procedural = camera.transform.Cast<Transform>().First(t => t.name.StartsWith("Local FP"));
                Assert.That(procedural.GetComponentsInChildren<Renderer>().Any(r => r.enabled), Is.False, "the procedural gun is hidden");
                Assert.That(view.Pack, Is.SameAs(pack));
                Assert.That(ViewModelProjection.ModelFieldOfViewOverride, Is.EqualTo(pack.ViewModelFieldOfView));
                Assert.That(ViewModelProjection.KeepsDollyAtAds, Is.True);
                // Muzzle effects anchor on the licensed gun, ahead of the eye and right of the view centre at the hip.
                Assert.That(presentation.TryGetMuzzleWorld(id, out var muzzle), Is.True);
                var hipMuzzle = camera.transform.InverseTransformPoint(new Vector3(muzzle.X, muzzle.Y, muzzle.Z));
                Assert.That(hipMuzzle.z, Is.GreaterThan(.3f), "muzzle ahead of the eye");
                float hipAngle = Vector3.Angle(Vector3.forward, hipMuzzle);
                // ADS (ADR-150): the authored sight line lies along the view with the rear sight at the eye relief, so the
                // rear notch or aperture and the front post both sit on the screen centre, through the idle-aim clip's sway.
                Run(pilot, held, true, 30);
                var adsMuzzle = camera.transform.InverseTransformPoint(view.MuzzleWorld);
                float adsAngle = Vector3.Angle(Vector3.forward, adsMuzzle);
                Assert.That(adsAngle, Is.LessThan(8f), $"aimed muzzle {adsAngle:F1} degrees off the view axis");
                Assert.That(view.MountRenderer == null || !view.MountRenderer.enabled, "no mounted sight with the factory irons");
                var rear = camera.transform.InverseTransformPoint(view.WeaponBone.TransformPoint(view.AimRearLocal));
                var front = camera.transform.InverseTransformPoint(view.WeaponBone.TransformPoint(view.AimRearLocal + view.AimDirectionLocal));
                // Within half a millimetre of the axis (the sway left 1-4 mm before the correction followed it).
                Assert.That(new Vector2(rear.x, rear.y).magnitude, Is.LessThan(.0005f), $"rear sight {rear.x * 1000f:F2},{rear.y * 1000f:F2} mm off the view axis");
                Assert.That(new Vector2(front.x, front.y).magnitude, Is.LessThan(.0005f), $"front sight {front.x * 1000f:F2},{front.y * 1000f:F2} mm off the view axis");
                for (int at = 0; at < 4; at++)
                {
                    Run(pilot, held, true, 7);
                    rear = camera.transform.InverseTransformPoint(view.WeaponBone.TransformPoint(view.AimRearLocal));
                    front = camera.transform.InverseTransformPoint(view.WeaponBone.TransformPoint(view.AimRearLocal + view.AimDirectionLocal));
                    Assert.That(Mathf.Max(new Vector2(rear.x, rear.y).magnitude, new Vector2(front.x, front.y).magnitude), Is.LessThan(.0005f),
                        $"sights off the axis later in the aimed clip: rear {rear * 1000f} front {front * 1000f} mm");
                }
                Assert.That(rear.z, Is.EqualTo(pack.EyeRelief).Within(.03f), "rear sight at the pack's eye relief");
                Assert.That(front.z, Is.GreaterThan(rear.z + .15f), "front post ahead of the rear sight");
                if (pack.HidesTriggerArmAtAds) Assert.That(view.Arms.Renderers[0].Any(r => r.enabled), Is.False, "trigger arm hidden at the cheek weld");
                Assert.That(view.SupportSide, Is.EqualTo(1), "the .L arm holds the gun furthest forward in every pack");
                // ADR-150: no drawn hand rises over the sight line ahead of the rear sight near the view axis (the AK's
                // support hand wrapped over the handguard and covered the front post).
                for (int side = 0; side < 2; side++)
                {
                    if (!view.Arms.Renderers[side].Any(r => r.enabled)) continue;
                    float over = HandElevationDegrees(view.Arms.Renderers[side], camera.transform, rear.z, 2f);
                    Debug.Log($"ADR-150 {pilot} hand {side} highest near the axis: {over:F2} deg");
                    Assert.That(over, Is.LessThan(-.5f), $"{pilot} hand {side} reaches {over:F2} degrees against the sight line near the front post");
                }
                // ADR-153: a short gun on a donor rig (the AK-102) holds its muzzle within a few degrees of the axis at the
                // hip already; its tall iron line then aims the bore about 5 degrees under the view (the sights are checked above).
                Assert.That(adsAngle, Is.LessThan(Math.Max(hipAngle, 6f)), "aiming brings the gun onto the view axis");
                Run(pilot, held, false, 20);
                // ADR-150: a pack's spare magazine (the M4's, parked behind the gun) is hidden at rest and drawn by the reload.
                Assert.That(view.SpareMagazineDrawn, Is.False, "no spare magazine floats by the gun at rest");
                bool spareSeen = false;
                // Reload: the clip takes the magazine off the gun mid-way.
                var weaponBone = view.WeaponBone; var magazine = view.MagazineBone!;
                float seated = weaponBone.InverseTransformPoint(magazine.position).magnitude * weaponBone.lossyScale.x;
                var reload = new CombatEvent(new EventId(1, tick, id, 1), CombatEventKind.ReloadStarted, id, default, new ActionPayload(held, tick, tick + 150));
                lifecycle.State = new ActorLifecycleState(id, 1, true, 100, default, 0, 0, held, 30, 90, WeaponAction.Reloading, new DefinitionId("weapons/" + pilot));
                float furthest = 0f;
                for (int i = 0; i < 150; i++)
                {
                    presentation.Sync(Snapshot(), lifecycle, null, 0, id, false, 1f / 60f, i == 0 ? new[] { reload } : Array.Empty<CombatEvent>(), tick++);
                    furthest = Mathf.Max(furthest, Mathf.Abs(weaponBone.InverseTransformPoint(magazine.position).magnitude * weaponBone.lossyScale.x - seated));
                    spareSeen |= view.SpareMagazineDrawn;
                }
                Assert.That(spareSeen, Is.EqualTo(pack.SpareMagazineBone != null), "the spare magazine draws during the reload exactly when the pack has one");
                Assert.That(furthest, Is.GreaterThan(.05f), "the reload clip moves the magazine off the gun");
                // Another gun hands back to the IK path and restores the default view-model framing (ADR-153: every
                // product gun is licensed; the weight-0 legacy rifle and pistol still take the IK path).
                Run("rifle", 0, false, 20);
                Assert.That(presentation.LicensedViewModelActive, Is.False);
                Assert.That(ViewModelProjection.ModelFieldOfViewOverride, Is.Null);
                Assert.That(ViewModelProjection.KeepsDollyAtAds, Is.False);
                Assert.That(presentation.FirstPersonArms!.IsArmVisible(0) && presentation.FirstPersonArms.IsArmVisible(1), "both IK arms draw the procedural legacy rifle");
                // ADR-150: the trigger arm comes back after a licensed pack on every IK weapon (the grenade showed no hands).
                Run(pilot, held, false, 10);
                Run("pistol", 1, false, 20);
                Assert.That(presentation.FirstPersonArms!.IsArmVisible(0), "the IK trigger arm draws the legacy pistol after " + pilot);
                Run(pilot, held, false, 10);
                Run("grenade", 3, false, 20);
                Assert.That(presentation.LicensedViewModelActive, Is.False);
                Assert.That(presentation.FirstPersonArms!.IsArmVisible(0), "the grenade sits in a drawn hand after " + pilot);
                presentation.ClearAll();
                Assert.That(presentation.LicensedView, Is.Null, "teardown releases the licensed view model");
            }
            finally
            {
                ViewModelProjection.SetModelFieldOfView(null);
                ViewModelProjection.Disable();
                Object.DestroyImmediate(root);
            }
        }

        /// <summary>
        /// ADR-150: the highest elevation (degrees, against the view axis) of a drawn arm's vertices ahead of
        /// <paramref name="fromDepth"/> and within <paramref name="window"/> degrees left or right of the axis.
        /// </summary>
        private static float HandElevationDegrees(IReadOnlyList<SkinnedMeshRenderer> arm, Transform camera, float fromDepth, float window)
        {
            float highest = -90f;
            var baked = new Mesh();
            try
            {
                foreach (var r in arm)
                {
                    // Unscaled bake: vertices in the renderer's rotated frame, in world units. Each drawn arm keeps the
                    // whole skin's vertex buffer and only its own triangles, so only vertices its triangles use count.
                    r.BakeMesh(baked, false);
                    var vertices = baked.vertices;
                    foreach (int index in r.sharedMesh.triangles.Distinct())
                    {
                        var v = vertices[index];
                        var p = camera.InverseTransformPoint(r.transform.position + r.transform.rotation * v);
                        if (p.z <= fromDepth || Mathf.Abs(Mathf.Atan2(p.x, p.z)) * Mathf.Rad2Deg > window) continue;
                        highest = Mathf.Max(highest, Mathf.Atan2(p.y, p.z) * Mathf.Rad2Deg);
                    }
                }
            }
            finally { Object.DestroyImmediate(baked); }
            return highest;
        }

        /// <summary>
        /// ADR-150: a mounted collimator draws on the licensed rifle's rail and ADS looks through it at the mounted-sight eye
        /// relief; the M4's fixed rear aperture folds away under it; back on irons the mount hides and the irons return.
        /// </summary>
        [TestCase("ak47")]
        [TestCase("m4a1")]
        // ADR-153: donor guns carry the mounted sight on their own licensed rail.
        [TestCase("ak102")]
        [TestCase("m16")]
        [TestCase("mk16")]
        [TestCase("mk14")]
        [TestCase("m24")]
        [TestCase("m870")]
        [TestCase("mtac338")]
        public void MountedSightDrawsOnTheLicensedRailAndAimsThroughIt(string rifle)
        {
            var pack = LicensedViewPack.For(new DefinitionId("weapons/" + rifle))!;
            var root = new GameObject("Licensed mount test");
            try
            {
                var camera = new GameObject("View").AddComponent<Camera>(); camera.transform.SetParent(root.transform, false);
                camera.fieldOfView = 80; camera.nearClipPlane = .05f; camera.farClipPlane = 10;
                ViewModelProjection.Apply(camera, 80f, 0f);
                var presentation = ProductActorPresentation.Create(root.transform, camera);
                presentation.BindPackagedVisuals(PackagedVisualPayloads.FromBuild(MapPackageBuilder.Build("training-compound", "low",
                    ContentIdentity.Hash(System.Text.Encoding.ASCII.GetBytes("licensed-mount")))));
                var lifecycle = new Lifecycle();
                var id = new EntityId(7);
                var snapshot = new MatchViewSnapshot(1, 10, 10, 53990, GameMatchPhase.Playing, MatchOutcome.None, FinishReason.None, 0, 0,
                    new[] { new ParticipantState(new ParticipantId(1), "Mount", 1, true, id, new LifeId(1), true, 0, 0, 0) }, 0);
                uint tick = 100;
                var sight = new DefinitionId("sights/collimator");
                presentation.SightReader = _ => sight;
                void Run(bool aim, int frames)
                {
                    lifecycle.State = new ActorLifecycleState(id, 1, true, 100, default, 0, 0, 0, 30, 90, WeaponAction.Ready, pack.Weapon);
                    for (int i = 0; i < frames; i++) presentation.Sync(snapshot, lifecycle, null, 0, id, aim, .05f, Array.Empty<CombatEvent>(), tick++);
                }
                Run(false, 20);
                var view = presentation.LicensedView ?? throw new AssertionException("no licensed view for " + rifle);
                Assert.That(view.MountRenderer, Is.Not.Null, rifle + " has a sight rail");
                Assert.That(view.MountRenderer!.enabled, "the collimator draws on the licensed rail");
                Assert.That(view.MountRenderer.GetComponent<MeshFilter>().sharedMesh, Is.Not.Null);
                Assert.That((view.MountRenderer.GetShaderUserValue() & ViewModelProjection.UserValueBit) != 0, "the mounted sight takes the view-model projection");
                int Triangles() => view.Rig.Renderers.Sum(r => (r is SkinnedMeshRenderer s ? s.sharedMesh : r.GetComponent<MeshFilter>().sharedMesh).triangles.Length);
                int foldedTriangles = Triangles();
                Run(true, 30);
                var eye = camera.transform.InverseTransformPoint(view.WeaponBone.TransformPoint(view.AimRearLocal));
                Assert.That(Vector3.Angle(Vector3.forward, eye), Is.LessThan(1.5f), $"collimator eye {eye} off the view axis");
                Assert.That(eye.z, Is.EqualTo(LicensedViewPack.MountedSightEyeRelief).Within(.03f), "collimator at the mounted-sight eye relief");
                var glass = camera.transform.InverseTransformPoint(view.MountRenderer.bounds.center);
                Assert.That(Mathf.Abs(glass.x), Is.LessThan(.03f), "the collimator sits over the view axis");
                // Back to the irons.
                presentation.SightReader = _ => new DefinitionId("sights/irons");
                Run(false, 10);
                Assert.That(view.MountRenderer.enabled, Is.False, "irons hide the mount");
                if (pack.FoldedWithMountedSight != null) Assert.That(Triangles(), Is.GreaterThan(foldedTriangles), "the fixed rear sight unfolds with the irons");
                presentation.ClearAll();
            }
            finally
            {
                ViewModelProjection.SetModelFieldOfView(null);
                ViewModelProjection.Disable();
                Object.DestroyImmediate(root);
            }
        }

        /// <summary>
        /// ADR-150: every material a licensed pack keeps is built from its pinned textures (a mapping that silently missed
        /// would hide the part), and the mounted-sight rail recovered from the collimator eye matches the generator's own.
        /// </summary>
        [Test]
        public void LicensedPacksBuildTheirMaterialsFromTheirTexturesAndTheRailMatchesTheGenerator()
        {
            var root = new GameObject("Licensed materials test");
            var owned = new System.Collections.Generic.List<Object>();
            try
            {
                foreach (var pack in LicensedViewPack.All)
                {
                    var rig = LicensedWeaponRig.Load(pack.Resource, pack.Model, root.transform, owned.Add, pack.Slots, pack.CameraBone, pack.ClipFolder);
                    try
                    {
                        // ADR-153: a donor view draws none of its donor pack's gun; its own licensed prop is attached later.
                        if (pack.Definition.Gun != null) Assert.That(rig.Renderers, Is.Empty, pack.Weapon + " hides the donor pack's gun");
                        else Assert.That(rig.Renderers, Is.Not.Empty, pack.Weapon + " draws a gun");
                        var materials = rig.Renderers.SelectMany(r => r.sharedMaterials).Distinct().ToArray();
                        Assert.That(materials.All(m => m.GetTexture("_BaseMap") != null), pack.Weapon + " every drawn material has its colour map");
                        // ADR-150: every slot the definition lists is drawn with exactly the textures it names.
                        foreach (var slot in pack.Slots)
                        {
                            var material = materials.Single(m => m.name == slot.Slot + " (ADR-145)");
                            Assert.That(material.GetTexture("_BaseMap").name, Is.EqualTo(slot.Albedo), pack.Weapon + " " + slot.Slot + " colour map");
                            Assert.That(material.GetTexture("_BumpMap")?.name, Is.EqualTo(slot.Normal), pack.Weapon + " " + slot.Slot + " normal map");
                            Assert.That(material.GetTexture("_MetallicGlossMap")?.name, Is.EqualTo(slot.Mask), pack.Weapon + " " + slot.Slot + " mask");
                        }
                        // Every clip the definition names is in the pack.
                        foreach (var clip in pack.Definition.Clips.Append(pack.AlternateFire).Where(c => c != null))
                            Assert.That(rig.Clips.ContainsKey(clip!), pack.Weapon + " has clip " + clip);
                    }
                    finally { rig.Dispose(); }
                }
                var mountRail = typeof(Shooter.Generation.WeaponSights).Assembly.GetType("Shooter.Generation.ArsenalGeometry")!
                    .GetMethod("MountRail", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)!;
                foreach (var kind in new[] { "ak", "ar", "dmr", "bolt", "scar", "pump" })
                {
                    var (y, z) = ((float, float))mountRail.Invoke(null, new object[] { kind })!;
                    var rail = ProductActorPresentation.ProceduralRail(kind);
                    Assert.That(rail.y, Is.EqualTo(y).Within(.0011f), kind + " rail height");
                    Assert.That(rail.z, Is.EqualTo(z).Within(.0011f), kind + " rail centre");
                }
            }
            finally
            {
                foreach (var o in owned) if (o != null) Object.DestroyImmediate(o);
                Object.DestroyImmediate(root);
            }
        }

        /// <summary>ADR-149: the licensed knife keeps its hold when aiming and alternates two cuts.</summary>
        [Test]
        public void LicensedKnifeKeepsItsHoldWhenAimingAndAlternatesTwoCuts()
        {
            var root = new GameObject("Knife pilot test");
            try
            {
                var camera = new GameObject("View").AddComponent<Camera>(); camera.transform.SetParent(root.transform, false);
                camera.fieldOfView = 80; camera.nearClipPlane = .05f; camera.farClipPlane = 10;
                ViewModelProjection.Apply(camera, 80f, 0f);
                var presentation = ProductActorPresentation.Create(root.transform, camera);
                presentation.BindPackagedVisuals(PackagedVisualPayloads.FromBuild(MapPackageBuilder.Build("training-compound", "low",
                    ContentIdentity.Hash(System.Text.Encoding.ASCII.GetBytes("knife-pilot")))));
                var lifecycle = new Lifecycle();
                var id = new EntityId(7);
                MatchViewSnapshot Snapshot() => new MatchViewSnapshot(1, 10, 10, 53990, GameMatchPhase.Playing, MatchOutcome.None, FinishReason.None, 0, 0,
                    new[] { new ParticipantState(new ParticipantId(1), "Pilot", 1, true, id, new LifeId(1), true, 0, 0, 0) }, 0);
                uint tick = 100;
                ushort ordinal = 0;
                void Run(string weapon, byte slot, bool aim, int frames, bool shoot = false)
                {
                    lifecycle.State = new ActorLifecycleState(id, 1, true, 100, default, 0, 0, slot, 1, 0, WeaponAction.Ready, new DefinitionId("weapons/" + weapon));
                    var shot = shoot
                        ? new[] { new CombatEvent(new EventId(1, tick, id, ++ordinal), CombatEventKind.ShotAccepted, id, default,
                            new ShotPayload(new DefinitionId("weapons/" + weapon), 1, default, new Float3(0, 0, 1), 1, 1)) }
                        : Array.Empty<CombatEvent>();
                    for (int i = 0; i < frames; i++)
                        presentation.Sync(Snapshot(), lifecycle, null, 0, id, aim, 1f / 60f, i == 0 ? shot : Array.Empty<CombatEvent>(), tick++);
                }
                Run("knife", 2, false, 40);
                Assert.That(presentation.LicensedViewModelActive, Is.True, "the knife shows its licensed view model");
                var view = presentation.LicensedView!;
                Assert.That(view.Pack, Is.SameAs(LicensedViewPack.For(new DefinitionId("weapons/knife"))));
                Assert.That(view.Renderers.All(r => r.enabled), "licensed knife and arms drawn");
                Assert.That(presentation.FirstPersonArms!.Renderers.Any(r => r.enabled), Is.False, "the IK arms are hidden");
                var procedural = camera.transform.Cast<Transform>().First(t => t.name.StartsWith("Local FP"));
                Assert.That(procedural.GetComponentsInChildren<Renderer>().Any(r => r.enabled), Is.False, "the procedural knife is hidden");
                Vector3 Knife() => camera.transform.InverseTransformPoint(view.WeaponBone.position);
                var rest = Knife();
                Assert.That(rest.z, Is.GreaterThan(.2f), "the knife is held ahead of the eye");
                // Aiming has no sights to bring up: the hold stays where it is.
                Run("knife", 2, true, 40);
                Assert.That(Vector3.Distance(Knife(), rest), Is.LessThan(.01f), "aiming keeps the knife's hold");
                Run("knife", 2, false, 40);
                // Two swings play two different cuts, each moving the knife well off its hold.
                Run("knife", 2, false, 12, shoot: true);
                var first = Knife();
                Run("knife", 2, false, 60);
                Run("knife", 2, false, 12, shoot: true);
                var second = Knife();
                Assert.That(Vector3.Distance(first, rest), Is.GreaterThan(.1f), "the first cut moves the knife");
                Assert.That(Vector3.Distance(second, rest), Is.GreaterThan(.1f), "the second cut moves the knife");
                Assert.That(Vector3.Distance(first, second), Is.GreaterThan(.03f), "consecutive swings play different cuts");
                // Another weapon hands back to the IK path.
                Run("rifle", 0, false, 20);
                Assert.That(presentation.LicensedViewModelActive, Is.False);
                Assert.That(presentation.FirstPersonArms!.Renderers.Any(r => r.enabled), "the IK arms draw the procedural legacy rifle");
                presentation.ClearAll();
            }
            finally
            {
                ViewModelProjection.SetModelFieldOfView(null);
                ViewModelProjection.Disable();
                Object.DestroyImmediate(root);
            }
        }
    }
}
