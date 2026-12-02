#nullable enable
using System;
using System.Linq;
using NUnit.Framework;
using Shooter.Contracts;
using Shooter.Game.Contracts;
using Shooter.Generation;
using Shooter.Generation.Environment;
using Shooter.Presentation.Rendering;
using Shooter.Presentation.Rig;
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
                var lifecycle = new Lifecycle();
                var id = new EntityId(7);
                MatchViewSnapshot Snapshot() => new MatchViewSnapshot(1, 10, 10, 53990, GameMatchPhase.Playing, MatchOutcome.None, FinishReason.None, 0, 0,
                    new[] { new ParticipantState(new ParticipantId(1), "Pilot", 1, true, id, new LifeId(1), true, 0, 0, 0) }, 0);
                uint tick = 100;
                byte held = pack.Weapon.Equals(new DefinitionId("weapons/g17")) ? (byte)1 : (byte)0; // the sidearm slot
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
                // ADS: the measured correction lays the bore along the view, so the muzzle comes close to the screen centre.
                Run(pilot, held, true, 30);
                var adsMuzzle = camera.transform.InverseTransformPoint(view.MuzzleWorld);
                float adsAngle = Vector3.Angle(Vector3.forward, adsMuzzle);
                Assert.That(adsAngle, Is.LessThan(8f), $"aimed muzzle {adsAngle:F1} degrees off the view axis");
                if (pack.HidesTriggerArmAtAds) Assert.That(view.Arms.Renderers[0].Any(r => r.enabled), Is.False, "trigger arm hidden at the cheek weld");
                Assert.That(adsAngle, Is.LessThan(hipAngle), "aiming brings the gun onto the view axis");
                Run(pilot, held, false, 20);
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
                }
                Assert.That(furthest, Is.GreaterThan(.05f), "the reload clip moves the magazine off the gun");
                // Another gun hands back to the IK path and restores the default view-model framing.
                Run("mk14", 0, false, 20);
                Assert.That(presentation.LicensedViewModelActive, Is.False);
                Assert.That(ViewModelProjection.ModelFieldOfViewOverride, Is.Null);
                Assert.That(ViewModelProjection.KeepsDollyAtAds, Is.False);
                Assert.That(presentation.FirstPersonArms!.Renderers.Any(r => r.enabled), "the IK arms draw the Mk14");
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
                Assert.That(view.Pack, Is.SameAs(LicensedViewPack.Knife));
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
                Run("mk14", 0, false, 20);
                Assert.That(presentation.LicensedViewModelActive, Is.False);
                Assert.That(presentation.FirstPersonArms!.Renderers.Any(r => r.enabled), "the IK arms draw the Mk14");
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
