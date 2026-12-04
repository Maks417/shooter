#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Shooter.Contracts;
using Shooter.Game.Contracts;
using Shooter.Game.Session;
using Shooter.Generation;
using Shooter.Generation.Environment;
using Shooter.Presentation.View;
using Shooter.Generation.Icons;
using Shooter.Presentation.Rendering;
using UnityEngine;
using EntityId = Shooter.Contracts.EntityId;

namespace Shooter.Presentation.Rig
{
    /// <summary>Third-person avatars: creation, posing, relevance, parking and reuse.</summary>
    public sealed partial class ProductActorPresentation
    {
        private void CreateAvatar(ActorLifecycleState state, bool corpse)
        {
            if (avatars.ContainsKey(state.EntityId.Value)) return;
            if (!visualsBound || motionRecipe == null || weaponMeshes.Count == 0) return;

            byte slot = state.ActiveWeaponSlot;
            actions.SyncLifecycle(state.EntityId, slot, state.Alive && !corpse);
            if (TryReuseParked(state, corpse, slot)) return;
            var avatar = new Avatar
            {
                EntityId = state.EntityId,
                Team = state.Team,
                Corpse = corpse,
                WeaponSlot = slot,
                DeathCollapseActive = corpse,
                DeathPhase = corpse ? 0f : -1f,
                Root = new GameObject("Actor " + state.EntityId.Value).transform,
                Bones = new Transform[SoldierSkeleton.JointCount],
                // ADR-095 v6 shooting posture (rifle-validated sockets; per-profile sockets follow via SetVisualWeapon).
                Motion = new SoldierMotion(motionRecipe,new ShootingPosture()),
                PreviousFeet = state.Feet,
                DisplayedFeet = state.Feet,
                PreviousHealth = state.Health
            };
            avatar.Root.SetParent(transform, false);
            var skeleton = SoldierSkeleton.Definition;
            // ADR-124: the semantic bones stay (unrendered under an authored body) as the SoldierMotion upper-body task.
            for (int j = 0; j < SoldierSkeleton.JointCount; j++)
            {
                var definition = skeleton.Joints[j];
                var bone = new GameObject(SoldierSkeleton.Names[j]).transform;
                avatar.Bones[j] = bone;
                bone.SetParent(definition.ParentId == ushort.MaxValue ? avatar.Root : avatar.Bones[definition.ParentId], false);
                bone.localPosition = V(definition.LocalBindPosition);
                bone.localRotation = Quaternion.identity;
            }

            avatar.Authored = CreateAuthoredBody(avatar.Root, state.EntityId.Value, state.Team);

            avatar.Weapon = new GameObject("Held weapon").transform;
            avatar.Weapon.SetParent(avatar.Root, false);
            avatar.WeaponFilter = avatar.Weapon.gameObject.AddComponent<MeshFilter>();
            avatar.WeaponRenderer = avatar.Weapon.gameObject.AddComponent<MeshRenderer>();
            avatar.MagazineFilter = CreateWeaponChild(avatar.Weapon, "Held magazine", out avatar.MagazinePart);
            avatar.MagazineRenderer = avatar.MagazinePart!.GetComponent<MeshRenderer>();
            avatar.CycleFilter = CreateWeaponChild(avatar.Weapon, "Held cycle", out avatar.CyclePart);
            avatar.CycleRenderer = avatar.CyclePart!.GetComponent<MeshRenderer>();
            avatar.SightFilter = CreateWeaponChild(avatar.Weapon, "Held sight", out avatar.SightPart);
            avatar.SightRenderer = avatar.SightPart!.GetComponent<MeshRenderer>();
            avatar.Sight = SightOf(state.EntityId, slot);
            DefinitionId createId = state.ActiveWeaponDefinition.IsValid
                ? state.ActiveWeaponDefinition
                : WeaponVisualProfiles.DefaultIdForSlot(slot);
            avatar.WeaponDefinition = createId;
            ApplyHeldWeaponVisual(avatar, createId, slot);
            ApplyLocalHumanShadowMode(avatar, state.EntityId.Equals(localHuman) && !corpse && state.Alive);

            avatars[state.EntityId.Value] = avatar;
            PoseAvatar(avatar, state, 0f, 0u);
        }

        /// <summary>
        /// ADR-106 distance LOD (presentation only): finest packaged LOD within 15 m, the next to 40 m, the coarsest
        /// beyond, never finer than the tier's own LOD; 1.5 m hysteresis keeps meshes from flickering at the boundary.
        /// </summary>
        private void SelectBodyLod(Avatar avatar)
        {
            float distance = fpsCamera != null ? Vector3.Distance(fpsCamera.transform.position, avatar.Root.position) : 0f;
            if (avatar.Authored != null)
            {
                int was = avatar.BodyLod < 0 ? bodyBaseLod : avatar.BodyLod;
                const float hysteresis = 1.5f;
                int tier = distance > 40f + (was >= 2 ? -hysteresis : hysteresis) ? 2 : distance > 15f + (was >= 1 ? -hysteresis : hysteresis) ? 1 : 0;
                avatar.BodyLod = Mathf.Max(tier, bodyBaseLod);
                avatar.Authored.SetLod(avatar.BodyLod);
                return;
            }
        }

        private void PoseAvatar(Avatar avatar, ActorLifecycleState state, float dtSeconds, uint completedTick, LocalMovementView? movement = null)
        {
            // ADR-154: frameSeconds steps what a deferred frame also stepped (root blend, reload clock); dtSeconds, which
            // includes the deferred frames, steps everything only a full pose advances (clips, gait, overlays).
            float frameSeconds = dtSeconds;
            dtSeconds += avatar.DeferredSeconds;
            avatar.DeferredSeconds = 0f;
            float speed = 0f;
            if (avatar.HasPrevious && !avatar.Corpse && state.Alive)
            {
                float dx = state.Feet.X - avatar.PreviousFeet.X;
                float dy = state.Feet.Y - avatar.PreviousFeet.Y;
                float dz = state.Feet.Z - avatar.PreviousFeet.Z;
                float dist = Mathf.Sqrt(dx * dx + dy * dy + dz * dz);
                avatar.Distance += dist;
                if (frameSeconds > 1e-4f) speed = Mathf.Clamp(dist / frameSeconds, 0f, 5.5f);
            }

            // Prefer authoritative motor speed/distance when the session view is available (stable gait).
            float slide = 0f;
            bool crouching = false;
            var locomotion = avatar.Locomotion;
            if (movement.HasValue && !avatar.Corpse && state.Alive)
            {
                var m = movement.Value;
                speed = Mathf.Clamp(m.HorizontalSpeedMetersPerSecond, 0f, 5.5f);
                avatar.Distance = m.LocomotionDistanceMeters;
                crouching = m.Stance == Stance.Crouching && !m.Sliding;
                // ADR-100: travel heading (side-steps/backpedal), airborne tuck, landing dip and eased slide.
                locomotion.Step(dtSeconds, true, m.Grounded, m.VerticalSpeedMetersPerSecond,
                    m.VelocityXMetersPerSecond, m.VelocityZMetersPerSecond, m.Sliding);
                slide = locomotion.Slide;
            }
            else
                locomotion.Reset();

            byte slot = state.ActiveWeaponSlot;
            DefinitionId weaponId = state.ActiveWeaponDefinition.IsValid
                ? state.ActiveWeaponDefinition
                : WeaponVisualProfiles.DefaultIdForSlot(slot);
            var heldProfile = WeaponVisualProfiles.Resolve(weaponId, slot);
            actions.SyncLifecycle(state.EntityId, slot, state.Alive && !avatar.Corpse);
            // A corpse keeps the sight it died with; the retired actor no longer reports one.
            DefinitionId heldSight = avatar.Corpse || !state.Alive ? avatar.Sight : SightOf(state.EntityId, slot);
            if (slot != avatar.WeaponSlot || !avatar.WeaponDefinition.Equals(weaponId) || !avatar.Sight.Equals(heldSight))
            {
                avatar.WeaponSlot = slot;
                avatar.WeaponDefinition = weaponId;
                avatar.Sight = heldSight;
                ApplyHeldWeaponVisual(avatar, weaponId, slot);
            }

            // Authority ReloadStarted/Completed only — never magazine decrease.
            if (!avatar.Corpse && state.Alive)
                avatar.ReloadPhase = actions.ResolveReloadPhase(state.EntityId, completedTick, frameSeconds);
            else
            {
                avatar.ReloadPhase = -1f;
                actions.SyncLifecycle(state.EntityId, slot, false);
            }
            // World cycle follows the same cosmetic close rate as the local FP spring.
            if (!avatar.Corpse && state.Alive && FirstPersonWeaponMechanics.HasCyclePart(heldProfile))
                avatar.CycleOpen = Mathf.MoveTowards(avatar.CycleOpen, 0f, dtSeconds / 0.09f);
            else
                avatar.CycleOpen = 0f;

            bool dying = avatar.Corpse || !state.Alive;
            if (dying)
            {
                if (!avatar.DeathCollapseActive)
                {
                    avatar.DeathCollapseActive = true;
                    avatar.DeathPhase = 0f;
                }
                else
                    avatar.DeathPhase = Mathf.Min(1f, avatar.DeathPhase + dtSeconds / SoldierMotion.DeathCollapseDurationSeconds);
                speed = 0f;
                slide = 0f;
            }

            // Reset only on first living pose or the first death-collapse frame (clears gait contacts).
            // A soldier that was skipped while hidden also resets: its old foot plants are no longer under it.
            bool reset = !avatar.HasPrevious || (dying && avatar.DeathPhase <= 1e-4f) || avatar.CulledFrames > 0;
            avatar.CulledFrames = 0;
            float yaw = state.AimYaw;
            float pitch = dying
                ? 0f
                : Mathf.Clamp(state.AimPitch, -SoldierMotion.MaxAimPitchRadians, SoldierMotion.MaxAimPitchRadians);
            float aimYaw = Mathf.Clamp(0f, -SoldierMotion.MaxAimYawRadians, SoldierMotion.MaxAimYawRadians);

            // Cosmetic root blend toward authoritative feet (hit capsules stay tick-snapped). ADR-112: the displayed root
            // first advances by the authoritative horizontal velocity, so a moving body no longer trails its hit
            // capsules by speed/18 m (0.3 m at sprint); the blend then only removes the per-tick stair-step.
            Float3 displayFeet = BlendDisplayedFeet(avatar, state, frameSeconds, movement, dying);
            avatar.DisplayedFeet = displayFeet;

            var input = new SoldierMotionInput(
                displayFeet,
                yaw,
                avatar.Distance,
                dying ? 0f : speed,
                crouching ? 1f : 0f,
                aimYaw,
                pitch,
                avatar.ReloadPhase,
                reset,
                dying ? avatar.DeathPhase : -1f,
                slide,
                dying ? float.NaN : locomotion.HeadingRadians,
                dying ? 0f : locomotion.Airborne,
                Mathf.Clamp(movement.HasValue ? movement.Value.VerticalSpeedMetersPerSecond : 0f, -30f, 30f),
                dying ? -1f : locomotion.Land);
            avatar.Root.position = V(displayFeet);
            SelectBodyLod(avatar);
            float visibility=AmbientVisibility?.Invoke(displayFeet)??1f;
            // Property blocks persist on the renderers across mesh, material and LOD swaps, so they are rewritten only
            // when this soldier's ambient value moves (it was a get/set round trip per renderer per frame).
            bool ambientDirty = !(Mathf.Abs(visibility - avatar.AppliedAmbient) < AmbientEpsilon);
            if (ambientDirty)
            {
                ApplyAmbient(avatar.WeaponRenderer,visibility);ApplyAmbient(avatar.MagazineRenderer,visibility);ApplyAmbient(avatar.CycleRenderer,visibility);ApplyAmbient(avatar.SightRenderer,visibility);
            }
            if(avatar.Contact==null)avatar.Contact=CreateContact(avatar.Root);
            avatar.Contact.SetActive(QualitySettings.GetQualityLevel()==0&&!dying);
            avatar.Contact.transform.position=V(new Float3(displayFeet.X,displayFeet.Y+.025f,displayFeet.Z));
            if(CollisionGround!=null)CollisionGround.ReferenceHeight=state.Feet.Y;
            footGround.Primary = CollisionGround;
            footGround.Height = state.Feet.Y;
            var pose = avatar.Motion.Evaluate(input, footGround);
            for (int j = 0; j < SoldierSkeleton.JointCount; j++)
                avatar.Bones[j].SetPositionAndRotation(V(pose.WorldPositions[j]), Q(pose.WorldRotations[j]));

            Float3 weaponPosition = pose.WeaponPosition;
            Quat weaponRotation = pose.WeaponRotation;
            if (heldProfile.Family != WeaponVisualFamily.PrimaryGun && !avatar.Corpse && state.Alive)
                weaponPosition = pose.WorldPositions[RightHandJoint];
            ApplyThirdPersonActionOverlay(avatar, slot, state.WeaponAction == WeaponAction.Cooking, dtSeconds, ref weaponPosition, ref weaponRotation);
            if (avatar.Authored != null)
            {
                // ADR-124: clips drive legs/hips/spine; the solved upper body and the weapon ride the authored chest.
                // ADR-129: world travel; the body measures it against its own (bladed) facing, not the aim.
                float travelYaw = dying ? float.NaN : locomotion.HeadingRadians;
                Vector3 shifted = V(weaponPosition);
                var grip = avatar.MeleeSeconds >= 0f || avatar.ThrowSeconds >= 0f ? SoldierGrip.None
                    : heldProfile.Family == WeaponVisualFamily.PrimaryGun ? SoldierGrip.Rifle
                    : heldProfile.Family == WeaponVisualFamily.Sidearm ? SoldierGrip.Pistol : SoldierGrip.None;
                // ADR-129: off a reload, the support palm wraps the held gun's own handguard socket.
                var support = grip == SoldierGrip.Rifle && avatar.ReloadPhase < 0f && weaponMeshes.TryGetValue(heldProfile.MeshAssetKey, out var heldSet) && heldSet.HasSupportSocket
                    ? new SupportSocket(V(heldSet.SupportAxis), heldSet.SupportRadius) : default;
                avatar.Authored.Pose(dtSeconds, dying ? 0f : speed, travelYaw, crouching || slide > .5f ? 1f : 0f, dying ? 0f : locomotion.Airborne, dying,
                    avatar.Bones, ref shifted, Q(weaponRotation), grip, support);
                weaponPosition = new Float3(shifted.x, shifted.y, shifted.z);
                if (ambientDirty)
                {
                    var authoredRenderers = avatar.Authored.Renderers;
                    for (int r = 0; r < authoredRenderers.Count; r++) ApplyAmbient(authoredRenderers[r], visibility);
                }
            }
            if (ambientDirty) avatar.AppliedAmbient = visibility;

            avatar.Weapon.SetPositionAndRotation(V(weaponPosition), Q(weaponRotation));
            avatar.Weapon.gameObject.SetActive(!avatar.Corpse && state.Alive);
            PoseHeldMechanicalParts(avatar, heldProfile, state.Magazine == 0);
            // Respawn / corpse flip keeps local FP body+weapon ShadowsOnly; applied only when the wanted mode changes.
            ApplyLocalHumanShadowMode(avatar, state.EntityId.Equals(localHuman) && !avatar.Corpse && state.Alive);

            Float3 sightLocal = SightEyeFor(heldProfile, avatar.Sight);
            avatar.LastArmBodyClearance = pose.ArmBodyClearanceMeters;
            avatar.LastEyeSightLineError = pose.EyeSightLineErrorMeters;
            avatar.LastLeftGripError = pose.LeftGripError;
            avatar.LastRightGripError = pose.RightGripError;
            avatar.LastPlantSlide = pose.PlantSlide;
            avatar.LastStockError = pose.RightStockErrorMeters;
            avatar.LastAimPitch = pitch;
            avatar.LastRightEye = pose.RightEyePosition;
            avatar.LastWeaponPosition = weaponPosition;
            Vector3 sightWorld = V(weaponPosition) + Q(weaponRotation) * V(sightLocal);
            avatar.LastSightWorld = new Float3(sightWorld.x, sightWorld.y, sightWorld.z);
            avatar.LastFeet = state.Feet;
            avatar.HasReviewMetrics = true;

            avatar.PreviousFeet = state.Feet;
            avatar.PreviousHealth = state.Health;
            avatar.HasPrevious = true;
            if (avatar.Authored != null && avatar.Team != state.Team)
            {
                var variant = avatar.Authored.Shape.Variant; byte team = state.Team;
                avatar.Authored.SetMaterials(m => RestyleAuthored(m, team, variant), (team == 1 ? team1Gear : team2Gear)!, (team == 1 ? team1Paint : team2Paint)!);
            }
            avatar.Team = state.Team;
            if (dying && avatar.DeathPhase >= 1f && (avatar.Authored == null || avatar.Authored.DeathSettled))
                avatar.Settled = true;
        }

        /// <summary>
        /// Cosmetic root for this frame: the displayed feet advance by the authoritative horizontal velocity, blend toward
        /// the authoritative feet and never drift more than a sprint tick away from them (teleports, stops).
        /// </summary>
        private static Float3 BlendDisplayedFeet(Avatar avatar, in ActorLifecycleState state, float dtSeconds, LocalMovementView? movement, bool dying)
        {
            Float3 displayFeet = state.Feet;
            if (avatar.HasPrevious && !dying && dtSeconds > 1e-4f)
            {
                Float3 from = avatar.DisplayedFeet;
                if (movement.HasValue)
                {
                    var mv = movement.Value;
                    from = new Float3(from.X + mv.VelocityXMetersPerSecond * dtSeconds, from.Y, from.Z + mv.VelocityZMetersPerSecond * dtSeconds);
                }
                float blend = Mathf.Clamp01(dtSeconds * 18f);
                displayFeet = new Float3(
                    Mathf.Lerp(from.X, state.Feet.X, blend),
                    Mathf.Lerp(from.Y, state.Feet.Y, blend),
                    Mathf.Lerp(from.Z, state.Feet.Z, blend));
                float ex = displayFeet.X - state.Feet.X, ez = displayFeet.Z - state.Feet.Z;
                float err = Mathf.Sqrt(ex * ex + ez * ez);
                const float maxError = 0.25f;
                if (err > maxError)
                    displayFeet = new Float3(state.Feet.X + ex * maxError / err, displayFeet.Y, state.Feet.Z + ez * maxError / err);
            }
            return displayFeet;
        }

        /// <summary>
        /// ADR-154 <see cref="PoseRateByDistance"/>: true when this living soldier in view is far enough to skip this
        /// frame's pose. Its root (and so its bones, weapon and gear) still follows the displayed feet, and the skipped
        /// time is kept for the next pose. A soldier that was hidden last frame, the local player and the dying are
        /// never deferred.
        /// </summary>
        private bool DeferDistantPose(Avatar avatar, in ActorLifecycleState state, float dtSeconds, uint completedTick, LocalMovementView? movement)
        {
            if (!PoseRateByDistance || !viewFrustumReady || avatar.Corpse || !state.Alive) return false;
            if (!avatar.HasPrevious || avatar.CulledFrames > 0 || avatar.EntityId.Equals(localHuman)) return false;
            // A weapon, slot or sight change is applied by the full pose; do not hold the old gun for a frame.
            if (state.ActiveWeaponSlot != avatar.WeaponSlot) return false;
            float distance = Vector3.Distance(viewEye, avatar.Root.position);
            int interval = PoseInterval(distance, localAdsPresentation > .3f);
            if (interval <= 1 || (poseFrame + (uint)avatar.EntityId.Value) % (uint)interval == 0) return false;

            float dt = float.IsFinite(dtSeconds) && dtSeconds > 0f ? dtSeconds : 0f;
            avatar.DeferredSeconds = Mathf.Min(avatar.DeferredSeconds + dt, .25f);
            if (!movement.HasValue)
            {
                float dx = state.Feet.X - avatar.PreviousFeet.X, dy = state.Feet.Y - avatar.PreviousFeet.Y, dz = state.Feet.Z - avatar.PreviousFeet.Z;
                avatar.Distance += Mathf.Sqrt(dx * dx + dy * dy + dz * dz);
            }
            var displayFeet = BlendDisplayedFeet(avatar, state, dt, movement, false);
            avatar.DisplayedFeet = displayFeet;
            avatar.Root.position = V(displayFeet);
            actions.SyncLifecycle(state.EntityId, state.ActiveWeaponSlot, true);
            avatar.ReloadPhase = actions.ResolveReloadPhase(state.EntityId, completedTick, dt);
            avatar.LastFeet = state.Feet;
            avatar.PreviousFeet = state.Feet;
            avatar.PreviousHealth = state.Health;
            return true;
        }

        /// <summary>
        /// <see cref="CullHiddenPoses"/>: true when this frame's full pose can be skipped. A settled corpse keeps its final
        /// pose. A living remote soldier that nothing drew last frame (Renderer.isVisible also counts shadow casting) only
        /// moves its root to the authoritative feet; its bones, weapon and gear are children of the root and follow it,
        /// so its bounds stay where it is and it is posed again on the frame it comes into view. The local player's own
        /// body (shadow-only) is always posed.
        /// </summary>
        private bool SkipHiddenPose(Avatar avatar, in ActorLifecycleState state, float dtSeconds, uint completedTick, LocalMovementView? movement)
        {
            bool dying = avatar.Corpse || !state.Alive;
            if (dying) return avatar.Settled;
            if (!avatar.HasPrevious || avatar.EntityId.Equals(localHuman)) return false;
            if (viewFrustumReady)
            {
                var relevance = PoseRelevance(avatar.Root.position);
                if (relevance == PoseNeed.InView) return false;
                // Shadow-only soldiers alternate frames by entity, so the cost halves and the shadow still moves.
                if (relevance == PoseNeed.ShadowOnly && ((poseFrame + (uint)avatar.EntityId.Value) & 1u) == 0) return false;
            }
            else if (AvatarDrawn(avatar)) return false;

            if (movement.HasValue)
                avatar.Distance = movement.Value.LocomotionDistanceMeters;
            else
            {
                float dx = state.Feet.X - avatar.PreviousFeet.X, dy = state.Feet.Y - avatar.PreviousFeet.Y, dz = state.Feet.Z - avatar.PreviousFeet.Z;
                avatar.Distance += Mathf.Sqrt(dx * dx + dy * dy + dz * dz);
            }
            avatar.DisplayedFeet = state.Feet;
            avatar.Root.position = V(state.Feet);
            actions.SyncLifecycle(state.EntityId, state.ActiveWeaponSlot, true);
            avatar.ReloadPhase = actions.ResolveReloadPhase(state.EntityId, completedTick, dtSeconds);
            avatar.LastFeet = state.Feet;
            avatar.PreviousFeet = state.Feet;
            avatar.PreviousHealth = state.Health;
            avatar.CulledFrames++;
            return true;
        }

        /// <summary>What a remote soldier's pose is needed for this frame (ADR-132).</summary>
        public enum PoseNeed : byte { Hidden, ShadowOnly, InView }

        // A soldier's posed body fits this box around its feet (crouch, sprint lean, a raised rifle, a falling corpse).
        private static readonly Vector3 PoseBoxCenter = new Vector3(0f, .95f, 0f);
        private static readonly Vector3 PoseBoxSize = new Vector3(2.4f, 2.3f, 2.4f);

        private void PrepareRelevance()
        {
            viewFrustumReady = false;
            if (!CullHiddenPoses || fpsCamera == null || !fpsCamera.isActiveAndEnabled) return;
            GeometryUtility.CalculateFrustumPlanes(fpsCamera, viewFrustum);
            viewEye = fpsCamera.transform.position;
            viewFrustumReady = true;
            var sun = RenderSettings.sun;
            shadowReachValid = sun != null && sun.isActiveAndEnabled && sun.shadows != LightShadows.None;
            if (!shadowReachValid) return;
            shadowReach = ShadowReach(sun!.transform.forward, PoseBoxSize.y, MaxShadowReachMeters);
        }

        /// <summary>
        /// Horizontal ground offset of the shadow tip of something <paramref name="height"/> tall under a light shining
        /// along <paramref name="lightForward"/>, clamped to <paramref name="maxReach"/> (a low sun's long shadows).
        /// </summary>
        public static Vector3 ShadowReach(Vector3 lightForward, float height, float maxReach)
        {
            float down = -lightForward.y;
            var flat = new Vector3(lightForward.x, 0f, lightForward.z);
            if (flat.sqrMagnitude < 1e-8f) return Vector3.zero;
            float length = down > 1e-3f ? height * flat.magnitude / down : maxReach;
            return flat.normalized * Mathf.Min(length, maxReach);
        }

        /// <summary>
        /// Frustum test of a soldier standing at <paramref name="feet"/>: its body box in view, else the box swept along
        /// its sun shadow in view (the shadow can still fall on screen), else hidden. Pure geometry; no renderer state,
        /// so a soldier behind the camera no longer counts as drawn just because it was rendered into a shadow cascade.
        /// </summary>
        public static PoseNeed Relevance(Plane[] frustum, Vector3 eye, Vector3 feet, Vector3 shadowReach, bool shadows)
        {
            var center = feet + PoseBoxCenter;
            if ((center - eye).sqrMagnitude <= AlwaysPoseMeters * AlwaysPoseMeters) return PoseNeed.InView;
            var body = new Bounds(center, PoseBoxSize);
            if (GeometryUtility.TestPlanesAABB(frustum, body)) return PoseNeed.InView;
            if (!shadows) return PoseNeed.Hidden;
            var swept = body;
            swept.Encapsulate(new Bounds(feet + shadowReach + new Vector3(0f, .2f, 0f), new Vector3(PoseBoxSize.x, .4f, PoseBoxSize.z)));
            return GeometryUtility.TestPlanesAABB(frustum, swept) ? PoseNeed.ShadowOnly : PoseNeed.Hidden;
        }

        private PoseNeed PoseRelevance(Vector3 feet) => Relevance(viewFrustum, viewEye, feet, shadowReach, shadowReachValid);

        private static bool AvatarDrawn(Avatar avatar)
        {
            if (avatar.Authored != null && avatar.Authored.AnyRendererVisible) return true;
            return avatar.WeaponRenderer != null && avatar.WeaponRenderer.enabled && avatar.WeaponRenderer.isVisible;
        }

        private void DestroyAvatar(EntityId id)
        {
            if (!avatars.TryGetValue(id.Value, out var avatar)) return;
            avatars.Remove(id.Value);
            actions.Forget(id);
            if (CanPark(avatar))
            {
                // ADR-132: a corpse evicted for its owner's respawn is parked and reused by the next CreateAvatar.
                if (parkedAvatars.TryGetValue(id.Value, out var stale)) DisposeAvatarObjects(stale);
                avatar.Root.gameObject.SetActive(false);
                parkedAvatars[id.Value] = avatar;
                return;
            }
            DisposeAvatarObjects(avatar);
        }

        // ---- ADR-132 avatar pool: one parked body per entity, reused when that entity respawns on the same team ----

        private readonly Dictionary<ulong, Avatar> parkedAvatars = new Dictionary<ulong, Avatar>();

        /// <summary>Diagnostics and tests: avatars reused from the pool since the last ClearAll.</summary>
        public int ReusedAvatarCount { get; private set; }
        /// <summary>Diagnostics and tests: bodies currently parked.</summary>
        public int ParkedAvatarCount => parkedAvatars.Count;

        private bool CanPark(Avatar avatar) =>
            avatar.Root != null && avatar.Authored != null && !avatar.Authored.IsFirstPersonArms &&
            !avatar.EntityId.Equals(localHuman);

        private static void DisposeAvatarObjects(Avatar avatar)
        {
            avatar.Authored?.Dispose();
            if (avatar.Root != null) DestroyObject(avatar.Root.gameObject);
        }

        private void ClearParkedAvatars()
        {
            foreach (var pair in parkedAvatars) DisposeAvatarObjects(pair.Value);
            parkedAvatars.Clear();
            ReusedAvatarCount = 0;
        }

        /// <summary>
        /// Builds a fresh per-life <see cref="Avatar"/> around a parked body's objects: the root, semantic bones,
        /// authored body (reset to its built state), held-weapon parts and contact quad. Every per-life field (motion,
        /// feet, health, death, review metrics, culling) starts exactly as a newly created avatar's.
        /// </summary>
        private bool TryReuseParked(ActorLifecycleState state, bool corpse, byte slot)
        {
            if (!parkedAvatars.TryGetValue(state.EntityId.Value, out var old)) return false;
            parkedAvatars.Remove(state.EntityId.Value);
            if (old.Team != state.Team || !CanPark(old) || motionRecipe == null)
            {
                DisposeAvatarObjects(old);
                return false;
            }
            var avatar = new Avatar
            {
                EntityId = state.EntityId,
                Team = state.Team,
                Corpse = corpse,
                WeaponSlot = slot,
                DeathCollapseActive = corpse,
                DeathPhase = corpse ? 0f : -1f,
                Root = old.Root,
                Bones = old.Bones,
                Authored = old.Authored,
                Weapon = old.Weapon,
                WeaponFilter = old.WeaponFilter,
                WeaponRenderer = old.WeaponRenderer,
                MagazinePart = old.MagazinePart,
                MagazineFilter = old.MagazineFilter,
                MagazineRenderer = old.MagazineRenderer,
                CyclePart = old.CyclePart,
                CycleFilter = old.CycleFilter,
                CycleRenderer = old.CycleRenderer,
                SightPart = old.SightPart,
                SightFilter = old.SightFilter,
                SightRenderer = old.SightRenderer,
                Contact = old.Contact,
                Motion = new SoldierMotion(motionRecipe, new ShootingPosture()),
                PreviousFeet = state.Feet,
                DisplayedFeet = state.Feet,
                PreviousHealth = state.Health
            };
            var skeleton = SoldierSkeleton.Definition;
            for (int j = 0; j < SoldierSkeleton.JointCount; j++)
            {
                avatar.Bones[j].localPosition = V(skeleton.Joints[j].LocalBindPosition);
                avatar.Bones[j].localRotation = Quaternion.identity;
            }
            avatar.Root.localPosition = Vector3.zero;
            avatar.Root.localRotation = Quaternion.identity;
            avatar.Authored!.ResetForRespawn();
            avatar.Weapon.localPosition = Vector3.zero;
            avatar.Weapon.localRotation = Quaternion.identity;
            avatar.Root.gameObject.SetActive(true);
            avatar.Sight = SightOf(state.EntityId, slot);
            DefinitionId createId = state.ActiveWeaponDefinition.IsValid
                ? state.ActiveWeaponDefinition
                : WeaponVisualProfiles.DefaultIdForSlot(slot);
            avatar.WeaponDefinition = createId;
            ApplyHeldWeaponVisual(avatar, createId, slot);
            ApplyLocalHumanShadowMode(avatar, false);
            avatars[state.EntityId.Value] = avatar;
            ReusedAvatarCount++;
            PoseAvatar(avatar, state, 0f, 0u);
            return true;
        }
    }
}
