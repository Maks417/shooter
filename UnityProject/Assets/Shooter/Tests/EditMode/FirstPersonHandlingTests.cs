#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shooter.Contracts;
using Shooter.Game.Contracts;
using Shooter.Generation;
using Shooter.Generation.Environment;
using Shooter.Presentation.Rig;
using Shooter.Presentation.View;
using UnityEngine;
using EntityId = Shooter.Contracts.EntityId;

namespace Shooter.Tests
{
    public sealed class FirstPersonHandlingTests
    {
        // ADR-145: these tests measure the IK first-person path; the licensed AK pilot is tested on its own.
        private bool licensedViewModels;
        [SetUp] public void UseIkPath() { licensedViewModels = ProductActorPresentation.UseLicensedViewModels; ProductActorPresentation.UseLicensedViewModels = false; }
        [TearDown] public void RestoreLicensedViewModels() => ProductActorPresentation.UseLicensedViewModels = licensedViewModels;

        private static CombatEvent Shot(EntityId entity) => new CombatEvent(
            new EventId(1, 1, entity, 1), CombatEventKind.ShotAccepted, entity, default,
            new ShotPayload(new DefinitionId("weapons/rifle"), 1, default, new Float3(0, 0, 1), 1, 1));

        [Test]
        public void RecoilDecayIsFrameRateIndependentAndPauseDoesNotChangeVelocity()
        {
            var fine = new ProceduralViewModel();
            var coarse = new ProceduralViewModel();
            var id = new EntityId(1);
            fine.ConsumeEvents(new[] { Shot(id) }, id, false, 0f);
            coarse.ConsumeEvents(new[] { Shot(id) }, id, false, 0f);
            for (int i = 0; i < 40; i++) fine.TickAim(false, 0f);
            for (int i = 0; i < 60; i++) fine.TickAim(false, 1f / 60f);
            coarse.TickAim(false, 1f);
            Assert.That(fine.Pose.RecoilPitch, Is.EqualTo(coarse.Pose.RecoilPitch).Within(1e-6f));
            coarse.TickAim(false, 30f);
            Assert.That(Math.Abs(coarse.Pose.RecoilPitch), Is.LessThan(1e-5f));
        }

        [Test]
        public void ReloadAndEquipReturnToRestAndReducedMotionSuppressesGait()
        {
            var handling = new FirstPersonHandling();
            handling.Reset(0);
            handling.Step(default, 0, 1f / 60f, false);
            for (int i = 1; i < 10; i++) handling.Step(new Float3(i * .05f, 0, 0), 0, 1f / 60f, false);
            Assert.That(handling.PositionOffset(0, -1, false).X, Is.Not.EqualTo(0f));
            Assert.That(handling.PositionOffset(0, -1, true).X, Is.EqualTo(0f));
            Assert.That(handling.PositionOffset(1, -1, false).X, Is.EqualTo(0f));
            // ADR-129: the reload lift cancels most of the choreography's drop, so the well stays in view.
            Assert.That(handling.PositionOffset(0, .5f, true).Y, Is.GreaterThan(-.02f));
            Assert.That(handling.PositionOffset(0, 1, true).Y, Is.EqualTo(0f).Within(1e-7f));
            handling.Step(default, 1, 0f, false);
            Assert.That(handling.VisibleWeaponSlot, Is.EqualTo(0));
            handling.Step(default, 1, FirstPersonHandling.HolsterSeconds, false);
            Assert.That(handling.VisibleWeaponSlot, Is.EqualTo(1));
            Assert.That(handling.EquipBlend, Is.EqualTo(0f));
            Assert.That(handling.PositionOffset(0, -1, true).Y, Is.LessThan(-.1f));
            handling.Step(default, 1, FirstPersonHandling.DrawSeconds + 0.02f, false);
            Assert.That(handling.PositionOffset(0, -1, true).Y, Is.EqualTo(0f));
            Assert.That(handling.EquipBlend, Is.EqualTo(1f));
        }

        [Test]
        public void TeleportAndSlideAreNotFootstepsAndResetRemovesMotionHistory()
        {
            var handling = new FirstPersonHandling();
            handling.Reset(0);
            handling.Step(default, 0, .016f, false);
            handling.Step(new Float3(20, 0, 0), 0, .016f, false);
            Assert.That(Math.Abs(handling.PositionOffset(0, -1, false).X), Is.LessThan(0.0025f));
            handling.Step(new Float3(20.1f, 0, 0), 0, .016f, true);
            Assert.That(Math.Abs(handling.PositionOffset(0, -1, false).X), Is.LessThan(0.0025f));
            handling.Step(new Float3(20.2f, 0, 0), 0, .016f, false);
            handling.Reset(0);
            Assert.That(handling.PositionOffset(0, -1, false).Y, Is.EqualTo(0f));
            Assert.That(handling.SwayBlend, Is.EqualTo(0f));
        }

        [Test]
        public void SwitchCancelsOldReloadAndResetRemovesShotResidue()
        {
            var view = new ProceduralViewModel();
            var id = new EntityId(1);
            view.ConsumeEvents(new[] { new CombatEvent(new EventId(1, 0, id, 0),
                CombatEventKind.ReloadStarted, id, default, new ActionPayload(0, 0, 144)) }, id, false, .5f);
            view.SetActiveWeaponSlot(1);
            Assert.That(view.ReloadPhase, Is.EqualTo(0f));
            view.ConsumeEvents(new[] { Shot(id) }, id, false, .016f);
            view.ResetForLife(1);
            Assert.That(view.Pose.RecoilPitch, Is.EqualTo(0f));
            Assert.That(view.ConsumedEventCount, Is.EqualTo(0));
            Assert.That(view.EquipmentKickMeters(false).Z, Is.EqualTo(0f));
        }

        [Test]
        public void MagazineTravelAndRecoilKickRespectAdsAndEmptyHooks()
        {
            Assert.That(FirstPersonMagazineTravel.Offset(FirstPersonMagazineTravel.RemoveEnd, true, false).Y,
                Is.LessThan(FirstPersonMagazineTravel.Offset(FirstPersonMagazineTravel.RemoveEnd, false, false).Y));
            Assert.That(FirstPersonHandling.EquipmentRecoilKick(0.25f, 0.1f, 1f, false).X, Is.EqualTo(0f));
            Assert.That(FirstPersonHandling.RecoilRotationScale(1f, false), Is.EqualTo(0f));
            Assert.That(FirstPersonHandling.EquipmentRecoilKick(0.25f, 0.1f, 0f, true).Z, Is.EqualTo(0f));
        }

        [Test]
        public void IdleSwayClearsOnLifeResetAndReducedMotion()
        {
            var handling = new FirstPersonHandling();
            handling.Reset(0);
            for (int i = 0; i < 90; i++)
                handling.Step(default, 0, 1f / 60f, false);
            Assert.That(handling.SwayBlend, Is.GreaterThan(0.5f));
            Assert.That(handling.PositionOffset(0f, -1f, true).X, Is.EqualTo(0f));
            handling.Reset(0);
            Assert.That(handling.SwayBlend, Is.EqualTo(0f));
        }

        [Test]
        public void CameraBobIsSuppressedByReducedMotionAndAds()
        {
            var bob = new FirstPersonCameraBob();
            bob.Step(default, 1f / 60f, false);
            for (int i = 1; i < 12; i++)
                bob.Step(new Float3(i * 0.05f, 0, 0), 1f / 60f, false);
            Assert.That(bob.MovementBlend, Is.GreaterThan(0.2f));
            Assert.That(Math.Abs(bob.LocalOffsetMeters(0f, false, true).Y), Is.GreaterThan(0f));
            Assert.That(bob.LocalOffsetMeters(0f, true, true).X, Is.EqualTo(0f));
            Assert.That(bob.RollDegrees(1f, false, true), Is.EqualTo(0f));
            bob.Reset();
            Assert.That(bob.MovementBlend, Is.EqualTo(0f));
        }

        [Test]
        public void HitFeedbackUsesAuthorityDamageTargetsOnly()
        {
            var local = new EntityId(3);
            Assert.That(FirstPersonHitFeedback.IsDamageTaken(CombatEventKind.DamageApplied, local, local), Is.True);
            Assert.That(FirstPersonHitFeedback.IsDamageDealt(CombatEventKind.DamageApplied, local, local), Is.True);
            Assert.That(FirstPersonHitFeedback.IsDamageTaken(CombatEventKind.ShotAccepted, local, local), Is.False);
            Assert.That(FirstPersonHitFeedback.HitMarkerAlpha(0f), Is.EqualTo(0f));
            Assert.That(FirstPersonHitFeedback.DamageShakeMeters(0.2f, true, false), Is.EqualTo(0f));
        }

        [Test]
        public void LocalShotOverlayIgnoresBotAndInvalidInstigators()
        {
            var local = new EntityId(3);
            var bot = new EntityId(9);
            Assert.That(FirstPersonHitFeedback.IsLocalShot(CombatEventKind.ShotAccepted, local, local), Is.True);
            Assert.That(FirstPersonHitFeedback.IsLocalShot(CombatEventKind.ShotAccepted, bot, local), Is.False);
            Assert.That(FirstPersonHitFeedback.IsLocalShot(CombatEventKind.ShotAccepted, default, local), Is.False);
            Assert.That(FirstPersonHitFeedback.IsLocalShot(CombatEventKind.Impact, local, local), Is.False);
            Assert.That(FirstPersonHitFeedback.IsLocalShot(CombatEventKind.ShotAccepted, local, default), Is.False);
        }

        private sealed class Lifecycle : IActorLifecycle, Shooter.Game.Session.IActorStateReader
        {
            public ActorLifecycleState State;
            public int ActiveActorCount => 1;
            public EntityId SpawnLife(ParticipantId participant, LifeId life, Float3 feet, float yaw, byte team) => default;
            public void DespawnLife(EntityId entity) { }
            public void ResetLife(EntityId entity, Float3 feet, float yaw) { }
            public bool TryGetActorState(EntityId entity, out ActorLifecycleState state) { state = State; return entity.Equals(State.EntityId); }
        }

        [Test]
        public void ReloadArticulatesFingersAndStretchesSleeveWithoutMovingElbow()
        {
            var root=new GameObject("Articulated reload test");
            try
            {
                var camera=new GameObject("Camera").AddComponent<Camera>(); camera.transform.SetParent(root.transform);
                var presentation=ProductActorPresentation.Create(root.transform,camera);
                var visuals=PackagedVisualPayloads.FromBuild(MapPackageBuilder.Build("training-compound","low",
                    ContentIdentity.Hash(System.Text.Encoding.ASCII.GetBytes("hand-motion"))));
                presentation.BindPackagedVisuals(visuals);
                var id=new EntityId(1);
                var lifecycle=new Lifecycle { State=new ActorLifecycleState(id,1,true,100,default,0,0,0,30,90) };
                var snapshot=new MatchViewSnapshot(1,10,10,53990,GameMatchPhase.Playing,MatchOutcome.None,FinishReason.None,0,0,
                    new[]{new ParticipantState(new ParticipantId(1),"Human",1,true,id,new LifeId(1),true,0,0,0)},0);
                presentation.Sync(snapshot,lifecycle,null,0,id,false,.016f,Array.Empty<CombatEvent>(),10);
                // ADR-129: the hand skeleton is not drawn; the licensed arms are solved onto its joints.
                var hand=camera.transform.Find("Local FP rifle/FP support hand rig");
                Transform Bone(int j)=>hand.GetComponentsInChildren<Transform>(true).First(t=>t.name=="FP joint "+j);
                var elbow=Bone(1).localPosition; var wrist=Bone(2).localPosition;
                var reload=new CombatEvent(new EventId(1,10,id,1),CombatEventKind.ReloadStarted,id,default,new ActionPayload(0,10,110));
                presentation.Sync(snapshot,lifecycle,null,0,id,false,.016f,new[]{reload},24);
                Assert.That(Bone(1).localPosition,Is.EqualTo(elbow));
                Assert.That(Vector3.Distance(Bone(2).localPosition,wrist),Is.GreaterThan(.02f));
                Assert.That(Quaternion.Angle(Bone(3).localRotation,Quaternion.identity),Is.GreaterThan(20));
                // ADR-102: the support hand rig sits on the licensed model's handguard point and stays there through the reload.
                var support=LicensedProps.ForMeshKey("rifle")!.Support!.Value;
                var onGrip=new Vector3(support.X,support.Y-.010f,support.Z-.340f);
                Assert.That(Vector3.Distance(hand.localPosition,onGrip),Is.LessThan(1e-5f),"The entire forearm must not be translated by the reload.");
                presentation.Sync(snapshot,lifecycle,null,0,id,false,.016f,Array.Empty<CombatEvent>(),110);
                Assert.That(Bone(2).localPosition,Is.EqualTo(wrist));
                Assert.That(Quaternion.Angle(Bone(3).localRotation,Quaternion.identity),Is.LessThan(.001f));
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        [Test]
        public void ReloadDropsTheOldMagazineAndSeatsAFreshOneFromTheBelt()
        {
            // ADR-099: mid-reload the packaged magazine has fallen away and a second copy rides in the support hand.
            var root=new GameObject("Fresh magazine reload test");
            try
            {
                var camera=new GameObject("Camera").AddComponent<Camera>(); camera.transform.SetParent(root.transform);
                var presentation=ProductActorPresentation.Create(root.transform,camera);
                var visuals=PackagedVisualPayloads.FromBuild(MapPackageBuilder.Build("training-compound","low",
                    ContentIdentity.Hash(System.Text.Encoding.ASCII.GetBytes("fresh-magazine"))));
                presentation.BindPackagedVisuals(visuals);
                var id=new EntityId(1);
                var lifecycle=new Lifecycle { State=new ActorLifecycleState(id,1,true,100,default,0,0,0,30,90) };
                var snapshot=new MatchViewSnapshot(1,10,10,53990,GameMatchPhase.Playing,MatchOutcome.None,FinishReason.None,0,0,
                    new[]{new ParticipantState(new ParticipantId(1),"Human",1,true,id,new LifeId(1),true,0,0,0)},0);
                presentation.Sync(snapshot,lifecycle,null,0,id,false,.016f,Array.Empty<CombatEvent>(),10);
                var weapon=camera.transform.Find("Local FP rifle");
                var magazine=weapon.Find("FP magazine"); var fresh=weapon.Find("FP fresh magazine");
                Assert.That(fresh,Is.Not.Null);
                Assert.That(fresh.gameObject.activeSelf,Is.False);
                Assert.That(fresh.GetComponent<MeshFilter>().sharedMesh,Is.SameAs(magazine.GetComponent<MeshFilter>().sharedMesh));
                var reload=new CombatEvent(new EventId(1,10,id,1),CombatEventKind.ReloadStarted,id,default,new ActionPayload(0,10,110));
                presentation.Sync(snapshot,lifecycle,null,0,id,false,.016f,new[]{reload},65);
                Assert.That(magazine.gameObject.activeSelf,Is.False,"The dropped magazine has left the view.");
                Assert.That(fresh.gameObject.activeSelf,Is.True,"A fresh magazine is on its way up to the well.");
                Assert.That(fresh.localPosition.y,Is.LessThan(-.01f));
                presentation.Sync(snapshot,lifecycle,null,0,id,false,.016f,Array.Empty<CombatEvent>(),110);
                Assert.That(magazine.gameObject.activeSelf,Is.True);
                Assert.That(magazine.localPosition,Is.EqualTo(Vector3.zero));
                Assert.That(fresh.gameObject.activeSelf,Is.False);
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        [Test]
        public void EveryLoadoutSlotKeepsSemanticMaterialsAndHidesAbsentMovingParts()
        {
            var root = new GameObject("Arsenal slot test");
            try
            {
                var camera = new GameObject("Camera").AddComponent<Camera>(); camera.transform.SetParent(root.transform);
                var presentation = ProductActorPresentation.Create(root.transform, camera);
                var visuals = PackagedVisualPayloads.FromBuild(MapPackageBuilder.Build("training-compound", "low",
                    ContentIdentity.Hash(System.Text.Encoding.ASCII.GetBytes("arsenal-slots"))));
                presentation.BindPackagedVisuals(visuals);
                var lifecycle = new Lifecycle();
                for (byte slot = 0; slot < 4; slot++)
                {
                    var id = new EntityId((ulong)slot + 1);
                    lifecycle.State = new ActorLifecycleState(id, 1, true, 100, default, 0, 0, slot, 30, 90);
                    var snapshot = new MatchViewSnapshot(1, 10, 10, 53990, GameMatchPhase.Playing,
                        MatchOutcome.None, FinishReason.None, 0, 0, new[] {
                            new ParticipantState(new ParticipantId(1), "Human", 1, true, id, new LifeId((uint)slot + 1), true, 0, 0, 0) }, 0);
                    presentation.Sync(snapshot, lifecycle, null, 0, id, true, .3f, Array.Empty<CombatEvent>(), 10);
                    string[] names = { "Local FP rifle", "Local FP pistol", "Local FP knife", "Local FP grenade" };
                    var weapon = camera.transform.Find(names[slot]);
                    if(slot==0)
                        Assert.That(camera.transform.InverseTransformPoint(weapon.TransformPoint(new Vector3(0,.06f,-.32f))).z,
                            Is.LessThan(camera.nearClipPlane),"Rifle stock butt must not dominate the first-person frame.");
                    var mesh = weapon.GetComponent<MeshFilter>().sharedMesh;
                    var materials = weapon.GetComponent<MeshRenderer>().sharedMaterials;
                    Assert.That(materials.Length, Is.EqualTo(mesh.subMeshCount), "Extra materials would redraw the last submesh.");
                    // ADR-153: the knife is its own licensed pack baked at rest, drawn with the pack's pinned textures.
                    if (slot == 2) Assert.That(mesh.name, Does.StartWith("Licensed prop knife"));
                    // ADR-152: the grenade is the licensed RGD-5, drawn with its own pinned textures.
                    if (slot == 3) Assert.That(mesh.name, Does.StartWith("Licensed prop grenade"));
                    if (slot == 3) Assert.That(materials.Single().IsKeywordEnabled("_METALLICSPECGLOSSMAP"), "RGD-5 packed mask, not the packaged enamel");
                    Assert.That(weapon.Find("FP magazine").gameObject.activeSelf, Is.EqualTo(slot < 2));
                    Assert.That(weapon.Find("FP cycle").gameObject.activeSelf, Is.EqualTo(slot < 2));
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        /// <summary>
        /// ADR-129: with the authored bodies on, the view model draws the local player's own licensed arms (cut to the
        /// arms, no shadows) instead of the packaged gloves; both wrists reach their grips on every slot, the support arm
        /// follows the packaged hand's visibility, and session teardown removes them.
        /// </summary>
        [Test]
        public void LicensedArmsReplaceTheGlovesAndReachEveryGrip()
        {
            var root = new GameObject("Licensed first-person arms test");
            try
            {
                var camera = new GameObject("Camera").AddComponent<Camera>();
                camera.transform.SetParent(root.transform);
                camera.nearClipPlane = .05f; // the product camera's (ProductSessionView)
                var presentation = ProductActorPresentation.Create(root.transform, camera);
                presentation.BindPackagedVisuals(PackagedVisualPayloads.FromBuild(MapPackageBuilder.Build("training-compound", "low",
                    ContentIdentity.Hash(System.Text.Encoding.ASCII.GetBytes("fp-licensed-arms")))));
                var lifecycle = new Lifecycle();
                for (byte slot = 0; slot < 4; slot++)
                {
                    var id = new EntityId((ulong)slot + 1);
                    lifecycle.State = new ActorLifecycleState(id, 1, true, 100, default, 0, 0, slot, 30, 90);
                    var snapshot = new MatchViewSnapshot(1, 10, 10, 53990, GameMatchPhase.Playing, MatchOutcome.None, FinishReason.None, 0, 0,
                        new[] { new ParticipantState(new ParticipantId(1), "Human", 1, true, id, new LifeId((uint)slot + 1), true, 0, 0, 0) }, 0);
                    presentation.Sync(snapshot, lifecycle, null, 0, id, false, .016f, Array.Empty<CombatEvent>(), 10);
                    var arms = presentation.FirstPersonArms;
                    Assert.That(arms, Is.Not.Null, "slot " + slot + ": licensed arms missing");
                    Assert.That(arms!.IsFirstPersonArms, Is.True);
                    Assert.That(camera.GetComponentsInChildren<SkinnedMeshRenderer>(true).Any(r => r.name.Contains("hand rig")), Is.False,
                        "slot " + slot + ": the hand skeleton must not be drawn");
                    var drawn = arms.Renderers.OfType<SkinnedMeshRenderer>().ToList();
                    Assert.That(drawn.Count, Is.GreaterThanOrEqualTo(2));
                    Assert.That(drawn.All(r => r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.Off), Is.True);
                    Assert.That(arms.Renderers.OfType<MeshRenderer>(), Is.Empty, "generated gear must not reach the view model");
                    Assert.That(arms.ArmWristError[0], Is.LessThan(.015f), "slot " + slot + ": trigger wrist off its grip");
                    if (slot < 2) Assert.That(arms.ArmWristError[1], Is.LessThan(.015f), "slot " + slot + ": support wrist off its grip");
                    for (int side = 0; side < 2; side++)
                    {
                        var wrist = camera.transform.InverseTransformPoint(arms.ArmWrist(side));
                        if (side == 1 && slot >= 2) continue;
                        Assert.That(wrist.z, Is.GreaterThan(camera.nearClipPlane), $"slot {slot} side {side}: wrist behind the near plane");
                    }
                    bool supportShown = drawn.Where(r => r.name.Contains("FP left arm")).All(r => r.enabled);
                    Assert.That(supportShown, Is.EqualTo(slot < 2), "slot " + slot + ": support arm visibility");
                }
                presentation.ClearAll();
                Assert.That(presentation.FirstPersonArms, Is.Null);
                Assert.That(camera.transform.Find("FP licensed arms"), Is.Null, "teardown must remove the licensed arms");
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        /// <summary>
        /// ADR-129 follow-up (owner review of the real client): through the sprint carry and every beat of a reload
        /// both licensed hands stay on their targets, and the reload brings the gun's well and the support hand onto
        /// the screen of the product camera (hip FOV 80, 16:9) instead of below its edge.
        /// </summary>
        [Test]
        public void LicensedArmsHoldTheGunThroughSprintAndReload()
        {
            var root = new GameObject("Licensed arms sprint and reload test");
            try
            {
                var camera = new GameObject("Camera").AddComponent<Camera>();
                camera.transform.SetParent(root.transform);
                camera.nearClipPlane = .05f; camera.fieldOfView = 80f; camera.aspect = 16f / 9f;
                var presentation = ProductActorPresentation.Create(root.transform, camera);
                presentation.BindPackagedVisuals(PackagedVisualPayloads.FromBuild(MapPackageBuilder.Build("training-compound", "low",
                    ContentIdentity.Hash(System.Text.Encoding.ASCII.GetBytes("fp-arms-sprint-reload")))));
                var lifecycle = new Lifecycle();
                Func<EntityId, Shooter.Game.Session.LocalMovementView?> sprinting = _ => new Shooter.Game.Session.LocalMovementView(Stance.Standing, 1.6f, false, 1f, 6f, 2f, true);
                for (byte slot = 0; slot < 2; slot++)
                {
                    var id = new EntityId((ulong)slot + 1);
                    // The sidearm players carry (the legacy slot-1 pistol is hidden from the Armory).
                    var weapon = slot == 1 ? new DefinitionId("weapons/g17") : default;
                    lifecycle.State = new ActorLifecycleState(id, 1, true, 100, default, 0, 0, slot, 30, 90, WeaponAction.Ready, weapon);
                    var snapshot = new MatchViewSnapshot(1, 10, 10, 53990, GameMatchPhase.Playing, MatchOutcome.None, FinishReason.None, 0, 0,
                        new[] { new ParticipantState(new ParticipantId(1), "Human", 1, true, id, new LifeId((uint)slot + 1), true, 0, 0, 0) }, 0);
                    presentation.Sync(snapshot, lifecycle, null, 0, id, false, .016f, Array.Empty<CombatEvent>(), 10);
                    for (int step = 0; step < 12; step++)
                    {
                        presentation.Sync(snapshot, lifecycle, null, 0, id, false, .05f, Array.Empty<CombatEvent>(), (uint)(11 + step), sprinting);
                        var arms = presentation.FirstPersonArms!;
                        Assert.That(arms.ArmWristError[0], Is.LessThan(.015f), $"slot {slot} sprint step {step}: trigger wrist off the grip");
                        Assert.That(arms.ArmWristError[1], Is.LessThan(.015f), $"slot {slot} sprint step {step}: support wrist off the gun");
                    }
                    for (int step = 0; step < 12; step++) presentation.Sync(snapshot, lifecycle, null, 0, id, false, .05f, Array.Empty<CombatEvent>(), (uint)(30 + step));
                    var reload = new CombatEvent(new EventId(1, 50, id, 1), CombatEventKind.ReloadStarted, id, default, new ActionPayload(slot, 50, 150));
                    presentation.Sync(snapshot, lifecycle, null, 0, id, false, .016f, new[] { reload }, 50);
                    for (uint tick = 52; tick < 150; tick += 4)
                    {
                        presentation.Sync(snapshot, lifecycle, null, 0, id, false, .016f, Array.Empty<CombatEvent>(), tick);
                        var arms = presentation.FirstPersonArms!;
                        Assert.That(arms.ArmWristError[0], Is.LessThan(.015f), $"slot {slot} reload tick {tick}: trigger wrist off the grip");
                        Assert.That(arms.ArmWristError[1], Is.LessThan(.015f), $"slot {slot} reload tick {tick}: support wrist off its reach");
                        Assert.That(camera.transform.InverseTransformPoint(arms.ArmWrist(0)).z, Is.GreaterThan(camera.nearClipPlane));
                    }
                    // Seat beat (rifle .66, pistol .58 of the window): the support hand is on screen at the well.
                    presentation.Sync(snapshot, lifecycle, null, 0, id, false, .016f, Array.Empty<CombatEvent>(), slot == 0 ? 116u : 108u);
                    var seat = camera.WorldToViewportPoint(presentation.FirstPersonArms!.ArmWrist(1));
                    Assert.That(seat.x, Is.InRange(0f, 1f), $"slot {slot}: support hand off screen at the seat ({seat})");
                    Assert.That(seat.y, Is.InRange(0f, 1f), $"slot {slot}: support hand off screen at the seat ({seat})");
                    presentation.Sync(snapshot, lifecycle, null, 0, id, false, .016f, Array.Empty<CombatEvent>(), 160);
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        /// <summary>
        /// ADR-129 (owner review: the AK's support hand hung open under the handguard). On every loadout long gun the
        /// first-person support palm lies on the gun's own handguard, measured from its triangles (not the 25 mm fallback
        /// round the socket, which sits under the handguard), and the fingertips close round it.
        /// </summary>
        [Test]
        public void LicensedSupportHandWrapsEveryLoadoutHandguard()
        {
            var root = new GameObject("Licensed support hand loadout test");
            try
            {
                var camera = new GameObject("Camera").AddComponent<Camera>();
                camera.transform.SetParent(root.transform);
                camera.nearClipPlane = .05f; camera.fieldOfView = 80f; camera.aspect = 16f / 9f;
                var presentation = ProductActorPresentation.Create(root.transform, camera);
                presentation.BindPackagedVisuals(PackagedVisualPayloads.FromBuild(MapPackageBuilder.Build("training-compound", "low",
                    ContentIdentity.Hash(System.Text.Encoding.ASCII.GetBytes("fp-support-loadout")))));
                var lifecycle = new Lifecycle();
                ulong entity = 0;
                foreach (var profile in WeaponVisualProfiles.All.Where(p => p.Family == WeaponVisualFamily.PrimaryGun && !p.DefinitionId.ToString().StartsWith("weapons/rifle")))
                {
                    var id = new EntityId(++entity);
                    lifecycle.State = new ActorLifecycleState(id, 1, true, 100, default, 0, 0, 0, 30, 90, WeaponAction.Ready, profile.DefinitionId);
                    var snapshot = new MatchViewSnapshot(1, 10, 10, 53990, GameMatchPhase.Playing, MatchOutcome.None, FinishReason.None, 0, 0,
                        new[] { new ParticipantState(new ParticipantId(1), "Human", 1, true, id, new LifeId((uint)entity), true, 0, 0, 0) }, 0);
                    for (int settle = 0; settle < 6; settle++) presentation.Sync(snapshot, lifecycle, null, 0, id, false, .1f, Array.Empty<CombatEvent>(), (uint)(10 + settle));
                    var arms = presentation.FirstPersonArms!;
                    var held = camera.transform.Cast<Transform>().First(t => t.name.StartsWith("Local FP") && t.gameObject.activeSelf);
                    string name = profile.DefinitionId.ToString();
                    Assert.That(arms.SupportGripSocket.HasValue, Is.True, name + ": support hand not on the handguard");
                    Assert.That(arms.ArmWristError[1], Is.LessThan(.015f), name + ": support wrist off its target");
                    float tips = arms.SupportFingertipGap(held.forward), palm = arms.SupportPalmGap(held.forward);
                    Assert.That(tips, Is.LessThan(.02f), $"{name}: fingertips {tips:F3} m off the handguard (r {arms.SupportGripRadius:F3})");
                    Assert.That(palm, Is.InRange(-.01f, .01f), $"{name}: palm {palm:F3} m off the handguard");
                    // ADR-144: the drawn glove's padded palm and cuff may sink a little into the handguard, never float.
                    float skinPalm = arms.SupportSkinPalmGap(held.forward);
                    Assert.That(skinPalm, Is.InRange(-.025f, .01f), $"{name}: glove palm {skinPalm:F3} m off the handguard");
                    var licensed = LicensedProps.ForMeshKey(profile.MeshAssetKey);
                    if (licensed != null && licensed.IsGun)
                    {
                        // ADR-153: a licensed gun's handguard is measured on its baked model. The fallback returns the raw
                        // support point; a real handguard can measure close to the 25 mm fallback radius (the Mk 14's does).
                        var owned = new List<UnityEngine.Object>();
                        try
                        {
                            var art = LicensedPropMesh.Load(licensed, owned.Add);
                            var support = licensed.Support!.Value;
                            var (axis, _) = AuthoredHandGrip.MeasureHandguard(art.Body, support, art.CycleData);
                            Assert.That(axis.X == support.X && axis.Y == support.Y && axis.Z == support.Z, Is.False,
                                name + ": handguard not measured (fallback)");
                        }
                        finally { foreach (var o in owned) if (o != null) UnityEngine.Object.DestroyImmediate(o); }
                    }
                    else
                        // The fallback cylinder (25 mm at the near-field scale) means the handguard was not found.
                        Assert.That(Math.Abs(arms.SupportGripRadius - AuthoredHandGrip.DefaultRadius * held.lossyScale.x), Is.GreaterThan(.0005f),
                            name + ": handguard not measured (fallback radius)");
                }
                Assert.That(entity, Is.GreaterThanOrEqualTo(5));
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        [Test]
        public void PackagedRifleAndPistolSightsAlignWithCameraRayAndNewLifeClearsKick()
        {
            var root = new GameObject("FirstPersonHandlingTest");
            try
            {
                var camera = new GameObject("Camera").AddComponent<Camera>();
                camera.transform.SetParent(root.transform);
                camera.nearClipPlane = .1f; // FoundationView's near plane; a default camera's 0.3 m is beyond the M4's eye relief
                var presentation = ProductActorPresentation.Create(root.transform, camera);
                var hash = ContentIdentity.Hash(System.Text.Encoding.ASCII.GetBytes("fp-handling-test"));
                var visuals = PackagedVisualPayloads.FromBuild(MapPackageBuilder.Build("training-compound", "low", hash));
                presentation.BindPackagedVisuals(visuals);
                var lifecycle = new Lifecycle();
                for (byte slot = 0; slot < 2; slot++)
                {
                    var id = new EntityId((ulong)slot + 1);
                    lifecycle.State = new ActorLifecycleState(id, 1, true, 100, default, 0, 0, slot, 30, 90);
                    var snapshot = new MatchViewSnapshot(1, 10, 10, 53990, GameMatchPhase.Playing,
                        MatchOutcome.None, FinishReason.None, 0, 0, new[] {
                            new ParticipantState(new ParticipantId(1), "Human", 1, true, id, new LifeId((uint)slot + 1), true, 0, 0, 0) }, 0);
                    presentation.Sync(snapshot, lifecycle, null, 0, id, true, .3f, Array.Empty<CombatEvent>(), 10);
                    var weapon = camera.transform.Find(slot == 0 ? "Local FP rifle" : "Local FP pistol");
                    // ADR-160: the legacy test guns draw the licensed M4 and G17 models; nothing generated is packaged for them.
                    Assert.That(weapon.GetComponent<MeshFilter>().sharedMesh.vertexCount, Is.GreaterThan(500),
                        "The first-person weapon must be the full licensed model on Low.");
                    Assert.That(WeaponMeshCatalog.Require(slot == 0 ? "rifle" : "pistol").Packaged, Is.False);
                    float scale = FirstPersonHandling.NearFieldScale(slot);
                    Assert.That(weapon.localScale.x, Is.EqualTo(scale).Within(1e-5f));
                    // The eye lies on the licensed model's own sight line (ADR-153), not the retired recipe's.
                    var sightEye = LicensedProps.ForMeshKey(slot == 0 ? "rifle" : "pistol")!.SightEye!.Value;
                    Vector3 sight = new Vector3(sightEye.X, sightEye.Y, sightEye.Z);
                    Vector3 eye = camera.transform.InverseTransformPoint(weapon.TransformPoint(sight));
                    Assert.That(eye.x, Is.EqualTo(0f).Within(.00001f));
                    Assert.That(eye.y, Is.EqualTo(0f).Within(.00001f));
                    Assert.That(eye.z, Is.GreaterThan(camera.nearClipPlane));
                    Assert.That(weapon.localRotation, Is.EqualTo(Quaternion.identity));
                    foreach (bool support in new[] { false, true })
                    {
                        var hand = weapon.Find(support ? "FP support hand rig" : "FP trigger hand rig");
                        Assert.That(hand, Is.Not.Null);
                        Assert.That(hand.GetComponent<Renderer>(), Is.Null, "ADR-160: the hand skeleton is an IK target, not a drawn glove.");
                        // ADR-102: the trigger rig stays at the grip; the support rig moves from the retired recipe's
                        // bind point onto the licensed model's support point.
                        var grip = LicensedProps.ForMeshKey(slot == 0 ? "rifle" : "pistol")!.Support!.Value;
                        var bind = slot == 0 ? new Vector3(0f, .010f, .340f) : new Vector3(-.022f, 0f, -.005f);
                        var expected = support ? new Vector3(grip.X, grip.Y, grip.Z) - bind : Vector3.zero;
                        Assert.That(Vector3.Distance(hand.localPosition, expected), Is.LessThan(1e-5f), "New lives/weapon slots start at the model's grip.");
                    }
                }
                presentation.ClearAll();
                Assert.That(camera.GetComponentsInChildren<MeshRenderer>().Length, Is.Zero,
                    "Inactive local weapon must hide every glove/sleeve on session teardown.");
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }
    }
}
