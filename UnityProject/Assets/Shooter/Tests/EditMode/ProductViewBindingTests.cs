#nullable enable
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
using Shooter.Presentation.Session;
using UnityEngine;
using EntityId = Shooter.Contracts.EntityId;

namespace Shooter.Tests
{
    /// <summary>T056/T067/T068 EditMode: packaged map/actor visuals, binder policy, authority weapon/action views.</summary>
    public sealed class ProductViewBindingTests
    {
        [Test]
        public void AudioOcclusionUsesOnlyMapCollisionAndHasABoundedProbeBudget()
        {
            var root = new GameObject("Audio occlusion integration");
            var wall = new GameObject("Authoritative map wall") { layer = 8 };
            wall.transform.position = new Vector3(0, 1.5f, 5);
            wall.AddComponent<BoxCollider>().size = new Vector3(4, 3, 1);
            try
            {
                var view = root.AddComponent<ProductSessionView>();
                var router = view.Audio;
                var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
                var update = typeof(ProductSessionView).GetMethod("UpdateAudioAcoustics", flags)!;
                Physics.SyncTransforms();
                update.Invoke(view, new object[] { router, default(Float3) });
                Assert.That(router.ObstructionProbe!(new Float3(0, 1.35f, 0), new Float3(0, 1.35f, 10)), Is.EqualTo(1f));
                wall.layer = 11; // Cosmetic geometry must not change hearing.
                Physics.SyncTransforms();
                Assert.That(router.ObstructionProbe!(new Float3(0, 1.35f, 0), new Float3(0.6f, 1.35f, 10)), Is.Zero);
                for (int i = 0; i < 30; i++)
                    router.ObstructionProbe!(new Float3(0, 1.35f, 0), new Float3(i + 1, 1.35f, 12));
                Assert.That((int)typeof(ProductSessionView).GetField("audioProbesRemaining", flags)!.GetValue(view)!, Is.Zero);
            }
            finally
            {
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(wall);
            }
        }

        private sealed class FakeLifecycle : IActorLifecycle, Shooter.Game.Session.IActorStateReader
        {
            private readonly Dictionary<ulong, ActorLifecycleState> states = new Dictionary<ulong, ActorLifecycleState>();
            public int ActiveActorCount => states.Count;
            public EntityId SpawnLife(ParticipantId participant, LifeId life, Float3 feet, float yaw, byte team) => default;
            public void DespawnLife(EntityId entity) => states.Remove(entity.Value);
            public void ResetLife(EntityId entity, Float3 feet, float yaw) { }
            public bool TryGetActorState(EntityId entity, out ActorLifecycleState state) =>
                states.TryGetValue(entity.Value, out state);
            public void Set(ActorLifecycleState state) => states[state.EntityId.Value] = state;
        }

        [Test]
        public void ProductMapView_InstallsPackagedSolidsAndClearsWithoutLeavingRenderers()
        {
            var toolchain = ContentIdentity.Hash(System.Text.Encoding.ASCII.GetBytes("product-view-binding-test"));
            var package = MapPackageBuilder.Build("training-compound", "low", toolchain);
            var visuals = PackagedVisualPayloads.FromBuild(package);
            var boxes = new List<CollisionBox>
            {
                new CollisionBox(1001, 2001, 1, new Float3(0, 1, 0), new Float3(2, 2, 2), true),
                new CollisionBox(1002, 2002, 2, new Float3(4, 0.6f, 0), new Float3(1.2f, 1.2f, 1.2f), true)
            };
            var root = new GameObject("ProductViewBindingTests");
            try
            {
                var view = ProductMapView.Create(root.transform);
                view.Install(boxes, null, "training-compound", visuals);
                Assert.That(view.IsInstalled, Is.True);
                Assert.That(view.VisualsBound, Is.True);
                Assert.That(view.SolidCount, Is.EqualTo(2));
                Assert.That(view.GetComponentsInChildren<MeshRenderer>().Length, Is.GreaterThan(0));
                view.ClearVisuals();
                Assert.That(view.IsInstalled, Is.False);
                Assert.That(view.SolidCount, Is.EqualTo(0));
                Assert.That(view.GetComponentsInChildren<MeshRenderer>().Length, Is.EqualTo(0));
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void ProductMapView_SplitsSolidsIntoProbeQuadrantsOnlyWhereTheTierHasQuadrantProbes()
        {
            // ADR-138: Balanced/High draw the solids as four quadrant renderers, each inside its quadrant and blending its
            // own quadrant probe first; Low (one central probe) keeps one renderer. The flat apron and yard cast no shadow.
            var toolchain = ContentIdentity.Hash(System.Text.Encoding.ASCII.GetBytes("product-view-quadrants"));
            var visuals = PackagedVisualPayloads.FromBuild(MapPackageBuilder.Build("training-compound", "high", toolchain));
            var boxes = new List<CollisionBox> { new CollisionBox(1001, 2001, 1, new Float3(0, 1, 0), new Float3(2, 2, 2), true) };
            int previous = QualitySettings.GetQualityLevel();
            var root = new GameObject("ProductViewQuadrants");
            try
            {
                foreach (int level in new[] { 0, 2 })
                {
                    QualitySettings.SetQualityLevel(level, false);
                    var view = ProductMapView.Create(root.transform);
                    view.Install(boxes, null, "training-compound", visuals);
                    var renderers = view.transform.Find("Product map solids").GetComponentsInChildren<MeshRenderer>();
                    if (level == 0)
                    {
                        Assert.That(renderers.Length, Is.EqualTo(1));
                        Assert.That(view.QuadrantProbeCount, Is.Zero);
                    }
                    else
                    {
                        Assert.That(renderers.Length, Is.EqualTo(4));
                        Assert.That(view.QuadrantProbeCount, Is.EqualTo(4));
                        var blend = new List<UnityEngine.Rendering.ReflectionProbeBlendInfo>();
                        foreach (var renderer in renderers)
                        {
                            Bounds b = renderer.bounds;
                            bool east = renderer.name.EndsWith("E", System.StringComparison.Ordinal), north = renderer.name.Contains(" N");
                            Assert.That(east ? b.min.x >= -1e-3f : b.max.x <= 1e-3f, Is.True, renderer.name + " stays on its X side");
                            Assert.That(north ? b.min.z >= -1e-3f : b.max.z <= 1e-3f, Is.True, renderer.name + " stays on its Z side");
                            renderer.GetClosestReflectionProbes(blend);
                            Assert.That(blend.Count, Is.GreaterThan(0), renderer.name);
                            Vector3 first = blend[0].probe.transform.position;
                            Assert.That(first.x > 0f, Is.EqualTo(east), renderer.name + " blends its own quadrant probe first");
                            Assert.That(first.z > 0f, Is.EqualTo(north), renderer.name + " blends its own quadrant probe first");
                            Assert.That(blend[0].weight, Is.GreaterThan(.75f), renderer.name);
                        }
                    }
                    Assert.That(view.transform.Find("Product ground").GetComponent<MeshRenderer>().shadowCastingMode, Is.EqualTo(UnityEngine.Rendering.ShadowCastingMode.Off));
                    Assert.That(Shader.GetGlobalFloat(ProductMapView.AntiTilingProperty), Is.EqualTo(1f), "ADR-140: product maps turn anti-tiling on");
                    Object.DestroyImmediate(view.gameObject);
                }
            }
            finally
            {
                QualitySettings.SetQualityLevel(previous, false);
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void ProductMapView_RejectsEmptyPackageSolids()
        {
            var toolchain = ContentIdentity.Hash(System.Text.Encoding.ASCII.GetBytes("product-view-binding-empty"));
            var visuals = PackagedVisualPayloads.FromBuild(MapPackageBuilder.Build("training-compound", "low", toolchain));
            var root = new GameObject("ProductViewBindingEmpty");
            try
            {
                var view = ProductMapView.Create(root.transform);
                Assert.Throws<System.InvalidOperationException>(() =>
                    view.Install(new List<CollisionBox>(), null, "training-compound", visuals));
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void ProductActorBinder_RepeatedReconcileDoesNotLeakHandles()
        {
            var binder = new ProductActorBinder();
            var spawn = new List<EntityId>();
            var despawn = new List<EntityId>();
            var corpses = new List<EntityId>();
            var living = new[]
            {
                new ActorLifecycleState(new EntityId(1), 1, true, 100, new Float3(0, 0, 0), 0, 0, 0, 30, 90),
                new ActorLifecycleState(new EntityId(2), 2, true, 100, new Float3(1, 0, 0), 0, 0, 0, 30, 90)
            };
            for (int i = 0; i < 20; i++)
            {
                binder.Reconcile(living, System.Array.Empty<ActorLifecycleState>(), spawn, despawn, corpses);
                if (i == 0) Assert.That(spawn.Count, Is.EqualTo(2));
                else Assert.That(spawn.Count, Is.EqualTo(0));
                Assert.That(binder.LiveHandleCount, Is.EqualTo(2));
            }
            binder.Clear();
            Assert.That(binder.LiveHandleCount, Is.EqualTo(0));
        }

        [Test]
        public void ProductActorPresentation_ConsumesActiveWeaponSlotAndReloadEventsNotAmmoDrop()
        {
            var toolchain = ContentIdentity.Hash(System.Text.Encoding.ASCII.GetBytes("product-actor-authority-view"));
            var visuals = PackagedVisualPayloads.FromBuild(MapPackageBuilder.Build("training-compound", "low", toolchain));
            var root = new GameObject("ProductActorAuthorityView");
            var cameraGo = new GameObject("Cam");
            cameraGo.transform.SetParent(root.transform, false);
            var camera = cameraGo.AddComponent<Camera>();
            try
            {
                var presentation = ProductActorPresentation.Create(root.transform, camera);
                presentation.BindPackagedVisuals(visuals);
                Assert.That(presentation.VisualsBound, Is.True);
                Assert.That(camera.transform.Find("Local FP rifle").GetComponent<MeshFilter>().sharedMesh, Is.Not.Null,
                    "The first cold bind must assign the first-person weapon, before any slot switch.");

                var lifecycle = new FakeLifecycle();
                var human = new EntityId(42);
                lifecycle.Set(new ActorLifecycleState(human, 1, true, 100, new Float3(0, 0, 0), 0, 0, 0, 30, 90));
                var snap = new MatchViewSnapshot(
                    1, 10, 10, 53990, GameMatchPhase.Playing, MatchOutcome.None, FinishReason.None, 0, 0,
                    new[]
                    {
                        new ParticipantState(new ParticipantId(1), "human", 1, true, human, new LifeId(1), true, 0, 0, 0)
                    },
                    0);

                presentation.Sync(snap, lifecycle, null, 0, human, false, 1f / 60f, null, 10);
                Assert.That(presentation.LiveAvatarCount, Is.EqualTo(1));
                Assert.That(presentation.Actions.IsRifle(human), Is.True);
                // ADR-124: the authored body renders on children of the actor root.
                var localBody = System.Array.FindAll(root.GetComponentsInChildren<SkinnedMeshRenderer>(true),r=>r.enabled&&r.GetComponentsInParent<Transform>(true).Any(t=>t.name.StartsWith("Actor ")));
                Assert.That(localBody.Length, Is.GreaterThan(0));
                Assert.That(localBody[0].shadowCastingMode, Is.EqualTo(UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly),
                    "Local human world body must cast ShadowsOnly while the FP viewmodel is shown.");
                var heldWeapons = root.GetComponentsInChildren<MeshRenderer>(true);
                bool sawHeldShadowsOnly = false;
                for (int i = 0; i < heldWeapons.Length; i++)
                {
                    if (heldWeapons[i].gameObject.name.StartsWith("Held ", System.StringComparison.Ordinal) &&
                        heldWeapons[i].shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly)
                        sawHeldShadowsOnly = true;
                }
                Assert.That(sawHeldShadowsOnly, Is.True, "Local human world weapon must also be ShadowsOnly.");

                // ADR-159 presentation kit: Team1 wears the licensed woodland colour maps untinted, with their normal maps.
                var team1Mats = localBody.SelectMany(r => r.sharedMaterials).ToArray();
                Assert.That(team1Mats.Length, Is.GreaterThanOrEqualTo(1));
                var bodyMaterial = team1Mats.First(m => m.name == "Authored sfop_body");
                Assert.That(bodyMaterial.GetTexture("_BaseMap").name, Is.EqualTo("sfop_body_color"));
                Assert.That(bodyMaterial.GetTexture("_BumpMap").name, Is.EqualTo("sfop_body_normal"));
                Color uniform = bodyMaterial.GetColor("_BaseColor");
                Assert.That(uniform.r, Is.GreaterThan(0.99f)); Assert.That(uniform.g, Is.GreaterThan(0.99f)); Assert.That(uniform.b, Is.GreaterThan(0.99f));
                var fpWeapon = camera.transform.Find("Local FP rifle").GetComponent<MeshRenderer>();
                Assert.That(fpWeapon.sharedMaterials.Length, Is.GreaterThanOrEqualTo(2));
                Assert.That(fpWeapon.sharedMaterials[0].GetFloat("_Metallic"), Is.GreaterThan(0.7f));
                foreach (var material in fpWeapon.sharedMaterials)
                {
                    Assert.That(material.GetTexture("_BaseMap").width, Is.EqualTo(128));
                    Assert.That(material.GetTexture("_BumpMap"), Is.Not.Null);
                    Assert.That(material.GetTexture("_MetallicGlossMap"), Is.SameAs(material.GetTexture("_OcclusionMap")));
                    Assert.That(material.GetFloat("_Smoothness"), Is.EqualTo(1f), "Spatial mask owns the finish, not a flat fallback scalar.");
                    Assert.That(material.IsKeywordEnabled("_NORMALMAP"), Is.True);
                }

                lifecycle.Set(new ActorLifecycleState(human, 1, true, 100, new Float3(0, 0, 0), 0, 0, 0, 29, 90));
                presentation.Sync(snap, lifecycle, null, 0, human, false, 1f / 60f, System.Array.Empty<CombatEvent>(), 11);
                Assert.That(presentation.Actions.IsReloading(human), Is.False);

                var reload = new CombatEvent(
                    new EventId(1, 12, human, 1),
                    CombatEventKind.ReloadStarted,
                    human,
                    default,
                    new ActionPayload(0, 12, 156));
                presentation.Sync(snap, lifecycle, null, 0, human, false, 1f / 60f, new[] { reload }, 12);
                Assert.That(presentation.Actions.IsReloading(human), Is.True);

                lifecycle.Set(new ActorLifecycleState(human, 1, true, 100, new Float3(0, 0, 0), 0, 0, 1, 15, 45));
                presentation.Sync(snap, lifecycle, null, 0, human, false, 1f / 60f, System.Array.Empty<CombatEvent>(), 13);
                Assert.That(presentation.Actions.IsPistol(human), Is.True);

                var replacement = new EntityId(43);
                lifecycle.DespawnLife(human);
                lifecycle.Set(new ActorLifecycleState(replacement, 1, true, 100, new Float3(1, 0, 0), 0, 0, 0, 30, 90));
                var snap2 = new MatchViewSnapshot(
                    1, 14, 14, 53986, GameMatchPhase.Playing, MatchOutcome.None, FinishReason.None, 0, 0,
                    new[]
                    {
                        new ParticipantState(new ParticipantId(1), "human", 1, true, replacement, new LifeId(2), true, 0, 1, 0)
                    },
                    0);
                presentation.Sync(
                    snap2,
                    lifecycle,
                    _ => new ActorLifecycleState(human, 1, false, 0, new Float3(0, 0, 0), 0, 0, 0, 0, 0),
                    1,
                    replacement,
                    false,
                    1f / 60f,
                    System.Array.Empty<CombatEvent>(),
                    14);
                Assert.That(presentation.LiveAvatarCount, Is.EqualTo(1));
                Assert.That(presentation.CorpseAvatarCount, Is.EqualTo(1));
                Assert.That(presentation.Actions.IsRifle(replacement), Is.True);
                Assert.That(presentation.Actions.IsReloading(human), Is.False);
                var afterRespawn = root.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                // ADR-124: an authored body has several skinned renderers (body, eyes, brows); count actors, not renderers.
                int shadowsOnlyBodies = afterRespawn
                    .Where(r => r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly)
                    .Select(r => r.GetComponentsInParent<Transform>(true).FirstOrDefault(t => t.name.StartsWith("Actor ")))
                    .Distinct().Count();
                Assert.That(shadowsOnlyBodies, Is.EqualTo(1),
                    "After respawn, only the new local living body stays ShadowsOnly (corpse renders normally).");

                presentation.ClearAll();
                Assert.That(presentation.HandleCount, Is.EqualTo(0));
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static MeshRenderer? FindHeldWeaponRenderer(Transform searchRoot, EntityId entity)
        {
            string actorName = "Actor " + entity.Value;
            foreach (var renderer in searchRoot.GetComponentsInChildren<MeshRenderer>(true))
            {
                var parent = renderer.transform.parent;
                if (parent != null && parent.name == actorName && renderer.name.StartsWith("Held "))
                    return renderer;
            }
            return null;
        }

        [Test]
        public void ProductActorPresentation_LocalHumanHeldWeaponOnlyCastsShadowsWhileBotWeaponStaysVisible()
        {
            var toolchain = ContentIdentity.Hash(System.Text.Encoding.ASCII.GetBytes("product-actor-local-weapon-hidden"));
            var visuals = PackagedVisualPayloads.FromBuild(MapPackageBuilder.Build("training-compound", "low", toolchain));
            var root = new GameObject("ProductActorLocalWeaponHidden");
            var cameraGo = new GameObject("Cam");
            cameraGo.transform.SetParent(root.transform, false);
            var camera = cameraGo.AddComponent<Camera>();
            try
            {
                var presentation = ProductActorPresentation.Create(root.transform, camera);
                presentation.BindPackagedVisuals(visuals);
                Assert.That(presentation.VisualsBound, Is.True);

                var lifecycle = new FakeLifecycle();
                var human = new EntityId(42);
                var bot = new EntityId(50);
                lifecycle.Set(new ActorLifecycleState(human, 1, true, 100, new Float3(0, 0, 0), 0, 0, 0, 30, 90));
                lifecycle.Set(new ActorLifecycleState(bot, 2, true, 100, new Float3(3, 0, 0), 0, 0, 0, 30, 90));
                var snap = new MatchViewSnapshot(
                    1, 10, 10, 53990, GameMatchPhase.Playing, MatchOutcome.None, FinishReason.None, 0, 0,
                    new[]
                    {
                        new ParticipantState(new ParticipantId(1), "human", 1, true, human, new LifeId(1), true, 0, 0, 0),
                        new ParticipantState(new ParticipantId(2), "bot", 2, true, bot, new LifeId(2), true, 0, 0, 0)
                    },
                    0);

                presentation.Sync(snap, lifecycle, null, 0, human, false, 1f / 60f, null, 10);
                Assert.That(presentation.LiveAvatarCount, Is.EqualTo(2));
                Assert.That(camera.transform.Find("Local FP rifle").gameObject.activeInHierarchy, Is.True);

                var humanWeapon = FindHeldWeaponRenderer(root.transform, human);
                var botWeapon = FindHeldWeaponRenderer(root.transform, bot);
                Assert.That(humanWeapon, Is.Not.Null, "Local human world avatar must have a held weapon renderer.");
                Assert.That(botWeapon, Is.Not.Null, "Bot avatar must have a held weapon renderer.");
                Assert.That(humanWeapon!.shadowCastingMode, Is.EqualTo(UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly),
                    "The local world rifle must not render beside the first-person viewmodel.");
                Assert.That(botWeapon!.shadowCastingMode, Is.EqualTo(UnityEngine.Rendering.ShadowCastingMode.On));

                // Pistol swap replaces the mesh/materials; the shadow-only mode must survive it.
                lifecycle.Set(new ActorLifecycleState(human, 1, true, 100, new Float3(0, 0, 0), 0, 0, 1, 15, 45));
                presentation.Sync(snap, lifecycle, null, 0, human, false, 1f / 60f, System.Array.Empty<CombatEvent>(), 11);
                Assert.That(presentation.Actions.IsPistol(human), Is.True);
                Assert.That(FindHeldWeaponRenderer(root.transform, human)!.shadowCastingMode,
                    Is.EqualTo(UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly));

                presentation.ClearAll();
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void MenuStageRendersPackagedSoldiersAndMapCardsWithoutGameplayObjects()
        {
            var hash = ContentIdentity.Hash(System.Text.Encoding.ASCII.GetBytes("menu-stage-review"));
            var visuals = new[]
            {
                PackagedVisualPayloads.FromBuild(MapPackageBuilder.Build("training-compound", "low", hash)),
                PackagedVisualPayloads.FromBuild(MapPackageBuilder.Build("depot-yard", "low", hash)),
                PackagedVisualPayloads.FromBuild(MapPackageBuilder.Build("oil-depot", "low", hash))
            };
            var root = new GameObject("MenuStageReview");
            var previous = RenderTexture.active;
            var texture = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            try
            {
                var scene = root.AddComponent<ProductMenuScene>();
                scene.BindVerified(visuals);
                Assert.That(scene.IsReady, Is.True);
                Assert.That(scene.ShowcaseActorCount, Is.EqualTo(3));
                Assert.That(scene.MapCard("training-compound"), Is.Not.Null);
                Assert.That(scene.MapCard("depot-yard"), Is.Not.Null);
                Assert.That(scene.MapCard("oil-depot"), Is.Not.Null);
                Assert.That(root.GetComponentsInChildren<Collider>().Length, Is.Zero);
                Assert.That(root.GetComponentsInChildren<Rigidbody>().Length, Is.Zero);
                string directory = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath,
                    "../../Artifacts/t074-visual-review/editor-" + System.DateTime.UtcNow.ToString("yyyyMMddTHHmmssfffZ")));
                System.IO.Directory.CreateDirectory(directory);
                RenderTexture.active = (RenderTexture)scene.Frame!;
                texture.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                texture.Apply();
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(directory, "staging-area.png"), ImageConversion.EncodeToPNG(texture));
                TestContext.Progress.WriteLine("SHOOTER_MENU_REVIEW_CAPTURE " + directory);
            }
            finally
            {
                RenderTexture.active = previous;
                Object.DestroyImmediate(texture);
                Object.DestroyImmediate(root);
            }
        }
    }
}
