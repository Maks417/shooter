#nullable enable
using System.Collections.Generic;
using NUnit.Framework;
using Shooter.Contracts;
using Shooter.Game.Contracts;
using Shooter.Generation;
using Shooter.Generation.Environment;
using Shooter.Presentation.Rendering;
using Shooter.Presentation.Rig;
using UnityEngine;
using EntityId = Shooter.Contracts.EntityId;

namespace Shooter.Tests
{
    /// <summary>ADR-132 frame cost: soldier pose relevance, actor ambient encoding, avatar pool reuse.</summary>
    public sealed class FrameCostTests
    {
        private sealed class Reader : Shooter.Game.Session.IActorStateReader
        {
            public readonly Dictionary<ulong, ActorLifecycleState> States = new Dictionary<ulong, ActorLifecycleState>();
            public bool TryGetActorState(EntityId entity, out ActorLifecycleState state) => States.TryGetValue(entity.Value, out state);
        }

        private static Plane[] ForwardFrustum(out Vector3 eye)
        {
            var go = new GameObject("Frustum camera");
            try
            {
                var camera = go.AddComponent<Camera>();
                camera.fieldOfView = 70f; camera.nearClipPlane = .1f; camera.farClipPlane = 400f; camera.aspect = 16f / 9f;
                go.transform.SetPositionAndRotation(new Vector3(0f, 1.6f, 0f), Quaternion.identity);
                eye = go.transform.position;
                return GeometryUtility.CalculateFrustumPlanes(camera);
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void PoseRelevanceSeparatesViewShadowAndHidden()
        {
            var planes = ForwardFrustum(out var eye);
            var towardView = new Vector3(0f, 0f, ProductActorPresentation.MaxShadowReachMeters);
            var awayFromView = -towardView;
            Assert.That(ProductActorPresentation.Relevance(planes, eye, new Vector3(0f, 0f, 20f), awayFromView, true),
                Is.EqualTo(ProductActorPresentation.PoseNeed.InView));
            // Behind the camera: only its shadow, when the sun throws it forward, can reach the screen.
            Assert.That(ProductActorPresentation.Relevance(planes, eye, new Vector3(0f, 0f, -12f), towardView, true),
                Is.EqualTo(ProductActorPresentation.PoseNeed.ShadowOnly));
            Assert.That(ProductActorPresentation.Relevance(planes, eye, new Vector3(0f, 0f, -12f), awayFromView, true),
                Is.EqualTo(ProductActorPresentation.PoseNeed.Hidden));
            Assert.That(ProductActorPresentation.Relevance(planes, eye, new Vector3(0f, 0f, -12f), towardView, false),
                Is.EqualTo(ProductActorPresentation.PoseNeed.Hidden), "No sun shadow: a soldier behind the camera is hidden.");
            // Right behind the player: the weapon can reach into view, so it is always posed.
            Assert.That(ProductActorPresentation.Relevance(planes, eye, new Vector3(0f, 0f, -2f), awayFromView, true),
                Is.EqualTo(ProductActorPresentation.PoseNeed.InView));
        }

        [Test]
        public void DistantSoldiersInViewArePosedLessOftenUnlessAiming()
        {
            // ADR-154: every frame up close, every second frame past 25 m, every third past 60 m.
            Assert.That(ProductActorPresentation.PoseInterval(0f, false), Is.EqualTo(1));
            Assert.That(ProductActorPresentation.PoseInterval(ProductActorPresentation.HalfPoseRateMeters, false), Is.EqualTo(1));
            Assert.That(ProductActorPresentation.PoseInterval(ProductActorPresentation.HalfPoseRateMeters + .1f, false), Is.EqualTo(2));
            Assert.That(ProductActorPresentation.PoseInterval(ProductActorPresentation.ThirdPoseRateMeters, false), Is.EqualTo(2));
            Assert.That(ProductActorPresentation.PoseInterval(ProductActorPresentation.ThirdPoseRateMeters + .1f, false), Is.EqualTo(3));
            // A magnified view brings far soldiers close: aiming poses everyone in view every frame.
            Assert.That(ProductActorPresentation.PoseInterval(200f, true), Is.EqualTo(1));
            Assert.That(ProductActorPresentation.PoseInterval(float.NaN, false), Is.EqualTo(1));
        }

        [Test]
        public void ShadowReachFollowsSunElevationAndIsClamped()
        {
            Assert.That(ProductActorPresentation.ShadowReach(Vector3.down, 2f, 14f).magnitude, Is.EqualTo(0f).Within(1e-5f));
            var fortyFive = new Vector3(0f, -1f, 1f).normalized;
            Assert.That(ProductActorPresentation.ShadowReach(fortyFive, 2f, 14f).z, Is.EqualTo(2f).Within(1e-4f));
            var lowSun = new Vector3(0f, -.05f, 1f).normalized;
            Assert.That(ProductActorPresentation.ShadowReach(lowSun, 2f, 14f).magnitude, Is.EqualTo(14f).Within(1e-4f));
        }

        [Test]
        public void ActorAmbientEncodesTheActorBitAndSixteenBitVisibility()
        {
            Assert.That(ProductActorPresentation.EncodeActorAmbient(1f), Is.EqualTo(0x8000FFFFu));
            Assert.That(ProductActorPresentation.EncodeActorAmbient(0f), Is.EqualTo(0x80000000u));
            Assert.That(ProductActorPresentation.EncodeActorAmbient(.5f) & 0xFFFFu, Is.EqualTo(32768u).Within(1u));
            Assert.That(ProductActorPresentation.EncodeActorAmbient(float.NaN), Is.EqualTo(0x8000FFFFu));
            Assert.That(ProductActorPresentation.EncodeActorAmbient(3f), Is.EqualTo(0x8000FFFFu));
        }

        [Test]
        public void RespawnReusesTheParkedBodyWithFreshPerLifeState()
        {
            var toolchain = ContentIdentity.Hash(System.Text.Encoding.ASCII.GetBytes("frame-cost-avatar-pool"));
            var visuals = PackagedVisualPayloads.FromBuild(MapPackageBuilder.Build("training-compound", "low", toolchain));
            var root = new GameObject("FrameCostAvatarPool");
            var camera = new GameObject("Cam").AddComponent<Camera>();
            camera.transform.SetParent(root.transform, false);
            try
            {
                var presentation = ProductActorPresentation.Create(root.transform, camera);
                presentation.BindPackagedVisuals(visuals);
                var reader = new Reader();
                var human = new EntityId(42);
                var bot = new EntityId(7);
                reader.States[human.Value] = new ActorLifecycleState(human, 1, true, 100, new Float3(0, 0, 0), 0, 0, 0, 30, 90);
                reader.States[bot.Value] = new ActorLifecycleState(bot, 2, true, 100, new Float3(6, 0, 6), 0, 0, 0, 30, 90);
                MatchViewSnapshot Snap(bool botAlive) => new MatchViewSnapshot(
                    1, 10, 10, 53990, GameMatchPhase.Playing, MatchOutcome.None, FinishReason.None, 0, 0,
                    new[]
                    {
                        new ParticipantState(new ParticipantId(1), "human", 1, true, human, new LifeId(1), true, 0, 0, 0),
                        new ParticipantState(new ParticipantId(2), "bot", 2, false, bot, new LifeId(1), botAlive, 0, 0, 0)
                    },
                    0);

                presentation.Sync(Snap(true), reader, null, 0, human, false, 1f / 60f, null, 10);
                Assert.That(presentation.LiveAvatarCount, Is.EqualTo(2));
                Transform? firstBody = null;
                foreach (var t in root.GetComponentsInChildren<Transform>(true)) if (t.name == "Actor 7") firstBody = t;
                Assert.That(firstBody, Is.Not.Null);

                presentation.Sync(Snap(false), reader, null, 0, human, false, 1f / 60f, null, 11);
                Assert.That(presentation.ParkedAvatarCount, Is.EqualTo(1), "The removed bot's body is parked, not destroyed.");
                Assert.That(firstBody!.gameObject.activeSelf, Is.False);

                reader.States[bot.Value] = new ActorLifecycleState(bot, 2, true, 100, new Float3(-6, 0, 3), 0, 0, 0, 30, 90);
                presentation.Sync(Snap(true), reader, null, 0, human, false, 1f / 60f, null, 12);
                Assert.That(presentation.ReusedAvatarCount, Is.EqualTo(1));
                Assert.That(presentation.ParkedAvatarCount, Is.Zero);
                Assert.That(presentation.LiveAvatarCount, Is.EqualTo(2));
                Assert.That(firstBody.gameObject.activeSelf, Is.True, "The same body comes back for the respawn.");
                Assert.That(Vector3.Distance(firstBody.position, new Vector3(-6, 0, 3)), Is.LessThan(.5f),
                    "The reused body starts at the new life's feet, not where it died.");

                presentation.ClearAll();
                Assert.That(presentation.ParkedAvatarCount, Is.Zero);
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
