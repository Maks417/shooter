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
    /// <summary>Held, local and dropped weapon visuals, their meshes, sockets and palettes.</summary>
    public sealed partial class ProductActorPresentation
    {
        private void ApplyHeldWeaponVisual(Avatar avatar, DefinitionId weaponId, byte slot)
        {
            avatar.ShadowModeApplied = -1;
            var profile = WeaponVisualProfiles.Resolve(weaponId, slot);
            var meshDefinition=WeaponMeshCatalog.Require(profile.MeshAssetKey);
            // ADR-107: the head solves onto the mounted sight's line, not the bare rail.
            bool licensedGun = weaponMeshes.TryGetValue(profile.MeshAssetKey, out var heldSet) && heldSet.Licensed;
            if(meshDefinition.Sockets!=null)avatar.Motion.SetVisualWeapon(meshDefinition.Sockets,
                licensedGun||WeaponSightChoices.TryGet(profile.DefinitionId,out _)?SightEyeFor(profile,avatar.Sight):(Float3?)null);
            if (avatar.SightFilter != null && avatar.SightPart != null)
            {
                avatar.SightFilter.sharedMesh = slot == ProductAuthorityActionView.RifleSlot ? SightMeshFor(profile.DefinitionId, avatar.Sight, false) : null;
                if (avatar.SightRenderer != null) avatar.SightRenderer.sharedMaterials = WeaponPalette(avatar.SightFilter.sharedMesh);
                avatar.SightPart.gameObject.SetActive(avatar.SightFilter.sharedMesh != null);
                avatar.SightPart.localPosition = licensedGun ? heldSet!.RailOffset : Vector3.zero;
            }
            avatar.Weapon.name = WeaponDisplayName(profile, false);
            avatar.WeaponFilter.sharedMesh = HeldMeshForProfile(profile);
            avatar.WeaponRenderer.sharedMaterials = WeaponPalette(avatar.WeaponFilter.sharedMesh);
            bool guns = FirstPersonWeaponMechanics.HasMagazinePart(profile);
            if (avatar.MagazineFilter != null && avatar.MagazinePart != null)
            {
                avatar.MagazineFilter.sharedMesh = guns ? HeldMagazineForProfile(profile) : null;
                if (avatar.MagazineRenderer != null)
                    avatar.MagazineRenderer.sharedMaterials = WeaponPalette(avatar.MagazineFilter.sharedMesh);
                avatar.MagazinePart.gameObject.SetActive(guns);
                avatar.MagazinePart.localPosition = Vector3.zero;
            }
            if (avatar.CycleFilter != null && avatar.CyclePart != null)
            {
                avatar.CycleFilter.sharedMesh = guns ? HeldCycleForProfile(profile) : null;
                if (avatar.CycleRenderer != null)
                    avatar.CycleRenderer.sharedMaterials = WeaponPalette(avatar.CycleFilter.sharedMesh);
                avatar.CyclePart.gameObject.SetActive(guns);
                avatar.CyclePart.localPosition = Vector3.zero;
            }
            avatar.CycleOpen = 0f;
        }

        private void ApplyLocalWeaponVisual(DefinitionId weaponId, byte slot, DefinitionId sight = default)
        {
            if (localWeapon == null || !visualsBound) return;
            var profile = WeaponVisualProfiles.Resolve(weaponId, slot);
            localWeapon.name = WeaponDisplayName(profile, true);
            if (localSightFilter != null && localSight != null)
            {
                Mesh? sightMesh = slot == ProductAuthorityActionView.RifleSlot ? SightMeshFor(profile.DefinitionId, sight, true) : null;
                localSightFilter.sharedMesh = sightMesh;
                localSight.GetComponent<MeshRenderer>().sharedMaterials = WeaponPalette(sightMesh);
                localSight.gameObject.SetActive(sightMesh != null);
                localSight.localPosition = Vector3.zero;
            }
            localWeapon.GetComponent<MeshFilter>().sharedMesh = LocalMeshForProfile(profile);
            localWeapon.GetComponent<MeshRenderer>().sharedMaterials = WeaponPalette(localWeapon.GetComponent<MeshFilter>().sharedMesh);
            bool guns = FirstPersonWeaponMechanics.HasMagazinePart(profile);
            if (localMagazineFilter != null && localMagazine != null)
            {
                localMagazineFilter.sharedMesh = guns ? LocalMagazineForProfile(profile) : null;
                localMagazine.GetComponent<MeshRenderer>().sharedMaterials = WeaponPalette(localMagazineFilter!.sharedMesh);
                localMagazine.gameObject.SetActive(guns);
                localMagazine.localPosition = Vector3.zero;
            }
            if (localFreshMagazineFilter != null && localFreshMagazine != null)
            {
                localFreshMagazineFilter.sharedMesh = guns ? LocalMagazineForProfile(profile) : null;
                localFreshMagazine.GetComponent<MeshRenderer>().sharedMaterials = WeaponPalette(localFreshMagazineFilter!.sharedMesh);
                localFreshMagazine.gameObject.SetActive(false);
                localFreshMagazine.localPosition = Vector3.zero;
            }
            if (localCycleFilter != null && localCycle != null)
            {
                localCycleFilter.sharedMesh = guns ? LocalCycleForProfile(profile) : null;
                localCycle.GetComponent<MeshRenderer>().sharedMaterials = WeaponPalette(localCycleFilter!.sharedMesh);
                localCycle.gameObject.SetActive(guns);
                localCycle.localPosition = Vector3.zero;
            }
            if (triggerHand != null && supportHand != null)
            {
                // ADR-129: the hand skeletons are not drawn; their wrists are the targets the licensed arms solve onto.
                int index = slot * 2;
                if (boundHandIndex != index)
                {
                    boundHandIndex = index;
                    for (int hand = 0; hand < 2; hand++)
                    {
                        var skeleton = handSkeletons[index + hand]!;
                        for (int j = 0; j < FirstPersonHandRig.JointCount; j++)
                        {
                            var definition = skeleton.Joints[j]; var bone = handBones[hand][j];
                            bone.SetParent(definition.ParentId == ushort.MaxValue ? (hand == 0 ? triggerHand : supportHand) : handBones[hand][definition.ParentId], false);
                            bone.localPosition = V(definition.LocalBindPosition); bone.localRotation = Q(definition.LocalBindRotation);
                        }
                    }
                }
                // ADR-102: the hand skeletons are baked per slot for the classic rifle (handguard grip at z 340 mm) and
                // pistol; each gun moves the support hand onto its own left-hand-grip socket.
                supportHand.localPosition = V(SupportHandShift(profile, slot));
            }
        }

        private static readonly Float3 RifleSupportBind = new Float3(0f, .010f, .340f);
        private static readonly Float3 PistolSupportBind = new Float3(-.022f, 0f, -.005f);

        private Float3 SupportHandShift(in WeaponVisualProfile profile, byte slot)
        {
            if (slot > 1 || !weaponMeshes.TryGetValue(profile.MeshAssetKey, out var set) || !set.HasSupportSocket) return default;
            var bind = slot == 0 ? RifleSupportBind : PistolSupportBind;
            return new Float3(set.SupportSocket.X - bind.X, set.SupportSocket.Y - bind.Y, set.SupportSocket.Z - bind.Z);
        }

        private void PoseLocalHands(in WeaponVisualProfile profile, byte slot, in ReloadPose reloadPose,
            Float3 specialWrist, float specialOpen, float trigger)
        {
            if(triggerHand==null || supportHand==null) return;
            bool gun=FirstPersonWeaponMechanics.HasMagazinePart(profile);
            // ADR-099: the support hand follows the reload choreography (magazine, belt, bolt catch / slide) or the
            // grenade pin pull; the elbow stays on its bind so the sleeve stretches between them (ADR-069).
            Float3 reach=new Float3(reloadPose.SupportWristOffset.X+specialWrist.X,reloadPose.SupportWristOffset.Y+specialWrist.Y,
                reloadPose.SupportWristOffset.Z+specialWrist.Z);
            float supportOpen=gun ? Math.Max(reloadPose.SupportOpen01, specialOpen) : specialOpen;
            for(int hand=0;hand<2;hand++)
            {
                var skeleton=handSkeletons[slot*2+hand]!;
                float open=hand==1 ? supportOpen : 0;
                for(int j=0;j<FirstPersonHandRig.JointCount;j++)
                {
                    var bone=handBones[hand][j];
                    bone.localPosition=V(skeleton.Joints[j].LocalBindPosition)+(hand==1 && j==2?V(reach):Vector3.zero);
                    bone.localRotation=Q(FirstPersonHandRig.FingerRotation(j,hand==1,open,gun?trigger:0));
                }
            }
        }

        private void PoseLocalMechanicalParts(in WeaponVisualProfile profile, in ReloadPose reloadPose, float cycleOpen, bool reducedMotion)
        {
            bool gun = FirstPersonWeaponMechanics.HasMagazinePart(profile);
            if (localMagazine != null)
            {
                bool show = gun && reloadPose.MagazineVisible;
                localMagazine.gameObject.SetActive(show);
                if (show) localMagazine.localPosition = V(reloadPose.MagazineOffset);
            }
            if (localFreshMagazine != null)
            {
                bool show = gun && reloadPose.FreshMagazineVisible;
                localFreshMagazine.gameObject.SetActive(show);
                if (show) localFreshMagazine.localPosition = V(reloadPose.FreshMagazineOffset);
            }
            if (localCycle != null)
            {
                bool show = FirstPersonWeaponMechanics.HasCyclePart(profile);
                localCycle.gameObject.SetActive(show);
                if (show)
                    localCycle.localPosition = V(FirstPersonWeaponMechanics.CycleOffset(profile, cycleOpen, reducedMotion));
            }
        }

        private void PoseHeldMechanicalParts(Avatar avatar, in WeaponVisualProfile profile, bool magazineEmpty)
        {
            float reload = avatar.ReloadPhase > 0f ? avatar.ReloadPhase : 0f;
            if (avatar.MagazinePart != null)
            {
                bool show = FirstPersonWeaponMechanics.HasMagazinePart(profile) && !avatar.Corpse;
                avatar.MagazinePart.gameObject.SetActive(show);
                if (show)
                    avatar.MagazinePart.localPosition = V(FirstPersonWeaponMechanics.MagazineOffset(reload, magazineEmpty, false));
            }
            if (avatar.CyclePart != null)
            {
                bool show = FirstPersonWeaponMechanics.HasCyclePart(profile) && !avatar.Corpse;
                avatar.CyclePart.gameObject.SetActive(show);
                if (show)
                    avatar.CyclePart.localPosition = V(FirstPersonWeaponMechanics.CycleOffset(profile, avatar.CycleOpen, false));
            }
        }

        // Scene-object names key on the stable MeshAssetKey ("rifle", "rifle-carbine", "pistol", "knife", "grenade"), not on
        // DisplayLabel UI copy. This keeps the pre-ADR-072 hierarchy names that tests and diagnostics Find() by.
        private static string WeaponDisplayName(in WeaponVisualProfile profile, bool local) =>
            (local ? "Local FP " : "Held ") + profile.MeshAssetKey;

        // Unknown mesh keys fall back to the rifle set, as the pre-ADR-078 switches did.
        private WeaponMeshSet? MeshSetForProfile(in WeaponVisualProfile profile) =>
            weaponMeshes.TryGetValue(profile.MeshAssetKey, out var set) ? set
            : weaponMeshes.TryGetValue(WeaponVisualProfiles.MeshKeyRifle, out var rifle) ? rifle : null;

        /// <summary>
        /// World position of the muzzle the viewer sees for <paramref name="instigator"/>: the first-person
        /// view model for the local player, the held weapon otherwise. Presentation-only placement of the
        /// flash; the authoritative shot origin is unchanged.
        /// </summary>
        public bool TryGetMuzzleWorld(EntityId instigator, out Float3 muzzle)
        {
            muzzle = default;
            if (instigator.Equals(localHuman) && LicensedViewModelActive)
            {
                // ADR-145: the licensed gun's own muzzle, where the view-model projection draws it.
                var licensedSeen = Shooter.Presentation.Rendering.ViewModelProjection.Apparent(licensedView!.MuzzleWorld);
                muzzle = new Float3(licensedSeen.x, licensedSeen.y, licensedSeen.z);
                return true;
            }
            if (instigator.Equals(localHuman) && localWeapon != null && (localWeapon.gameObject.activeInHierarchy || localWeaponScopeHidden))
            {
                // ADR-142: the flash sits where the view-model projection draws the muzzle.
                if (!TryMuzzle(localWeapon, localVisibleWeaponId, out muzzle)) return false;
                var seen = Shooter.Presentation.Rendering.ViewModelProjection.Apparent(new Vector3(muzzle.X, muzzle.Y, muzzle.Z));
                muzzle = new Float3(seen.x, seen.y, seen.z);
                return true;
            }
            if (avatars.TryGetValue(instigator.Value, out var avatar) && !avatar.Corpse && avatar.Weapon != null && avatar.Weapon.gameObject.activeInHierarchy)
                return TryMuzzle(avatar.Weapon, avatar.WeaponDefinition, out muzzle);
            return false;
        }

        private bool TryMuzzle(Transform weapon, DefinitionId id, out Float3 muzzle)
        {
            muzzle = default;
            if (!WeaponVisualProfiles.TryGet(id, out var profile) || !weaponMeshes.TryGetValue(profile.MeshAssetKey, out var set)) return false;
            if (set.MuzzleSocket.X == 0 && set.MuzzleSocket.Y == 0 && set.MuzzleSocket.Z == 0) return false;
            // The legacy rifle socket table is shared by the shorter carbine silhouette; never place the flash in
            // the air ahead of a barrel that ends sooner than the socket.
            Vector3 local = V(set.MuzzleSocket);
            var filter = weapon.GetComponent<MeshFilter>();
            if (filter != null && filter.sharedMesh != null) local.z = Mathf.Min(local.z, filter.sharedMesh.bounds.max.z);
            Vector3 world = weapon.TransformPoint(local);
            muzzle = new Float3(world.x, world.y, world.z);
            return true;
        }

        private Float3 SightSocketForProfile(in WeaponVisualProfile profile) =>
            weaponMeshes.TryGetValue(profile.MeshAssetKey, out var set) ? set.SightSocket : default;

        private Mesh? HeldMeshForProfile(in WeaponVisualProfile profile) => MeshSetForProfile(profile)?.Held;
        private Mesh? LocalMeshForProfile(in WeaponVisualProfile profile) => MeshSetForProfile(profile)?.Local;
        private Mesh? HeldMagazineForProfile(in WeaponVisualProfile profile) => MeshSetForProfile(profile)?.Magazine;
        private Mesh? LocalMagazineForProfile(in WeaponVisualProfile profile) => MeshSetForProfile(profile)?.Magazine;
        private Mesh? HeldCycleForProfile(in WeaponVisualProfile profile) => MeshSetForProfile(profile)?.Cycle;
        private Mesh? LocalCycleForProfile(in WeaponVisualProfile profile) => MeshSetForProfile(profile)?.Cycle;

        private static MeshFilter CreateWeaponChild(Transform parent, string name, out Transform child)
        {
            child = new GameObject(name).transform;
            child.SetParent(parent, false);
            var renderer = child.gameObject.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return child.gameObject.AddComponent<MeshFilter>();
        }

        /// <summary>ADR-153: a copy of <paramref name="data"/> moved by <paramref name="offset"/> (icon trace of a sight on a licensed rail).</summary>
        private static MeshData Shifted(MeshData data, Vector3 offset)
        {
            var positions = new Float3[data.Positions.Count];
            for (int i = 0; i < positions.Length; i++) { var p = data.Positions[i]; positions[i] = new Float3(p.X + offset.x, p.Y + offset.y, p.Z + offset.z); }
            return new MeshData(positions, data.Normals, data.Tangents, data.Uv, data.Indices, data.Submeshes);
        }

        private sealed class DroppedWeaponVisual
        {
            public int Id;
            public Transform Root = null!;
            public MeshFilter Filter = null!;
            public MeshRenderer Renderer = null!;
            public MeshFilter SightFilter = null!;
            /// <summary>ADR-153: the gun's magazine, a part of its own (the held mesh leaves it out).</summary>
            public MeshFilter MagazineFilter = null!;
            public Transform SightPart = null!;
        }

        private readonly List<DroppedWeaponVisual> droppedVisuals = new List<DroppedWeaponVisual>();
        /// <summary>Last 3 s of a dropped gun's lifetime blink so the player sees it is about to vanish.</summary>
        public const float DroppedWeaponBlinkSeconds = 3f;

        /// <summary>
        /// ADR-105: shows primaries lying on the floor. Read-only mirror of the session's dropped-weapon list;
        /// uses the same packaged held mesh and palette as the third-person weapon.
        /// </summary>
        public void SyncDroppedWeapons(Func<int, DroppedWeaponView> tryDropped, int count, float timeSeconds)
        {
            if (!ready || !visualsBound) return;
            if (count < 0) count = 0;
            for (int i = 0; i < count; i++)
            {
                var view = tryDropped(i);
                if (!view.IsValid) { count = i; break; }
                if (i == droppedVisuals.Count) droppedVisuals.Add(CreateDroppedVisual(i));
                var visual = droppedVisuals[i];
                if (visual.Id != view.Id || visual.Filter.sharedMesh == null)
                {
                    var profile = WeaponVisualProfiles.Resolve(view.WeaponId, 0);
                    var mesh = HeldMeshForProfile(profile);
                    visual.Filter.sharedMesh = mesh;
                    visual.Renderer.sharedMaterials = WeaponPalette(mesh);
                    // ADR-107: the gun lies on the floor with the sight it carried.
                    var sightMesh = SightMeshFor(profile.DefinitionId, view.SightId, false);
                    visual.SightFilter.sharedMesh = sightMesh;
                    visual.SightPart.GetComponent<MeshRenderer>().sharedMaterials = WeaponPalette(sightMesh);
                    visual.SightPart.gameObject.SetActive(sightMesh != null);
                    var dropSet = MeshSetForProfile(profile);
                    visual.SightPart.localPosition = dropSet != null && dropSet.Licensed ? dropSet.RailOffset : Vector3.zero;
                    var magazine = FirstPersonWeaponMechanics.HasMagazinePart(profile) ? dropSet?.Magazine : null;
                    visual.MagazineFilter.sharedMesh = magazine;
                    visual.MagazineFilter.GetComponent<MeshRenderer>().sharedMaterials = WeaponPalette(magazine);
                    visual.MagazineFilter.gameObject.SetActive(magazine != null);
                    visual.Id = view.Id;
                    // Lying on its side; the yaw varies by drop so several guns never stack identically.
                    float yaw = (view.Id * 137.5f) % 360f;
                    visual.Root.SetPositionAndRotation(
                        new Vector3(view.Position.X, view.Position.Y + 0.05f, view.Position.Z),
                        Quaternion.Euler(0f, yaw, 90f));
                }
                bool blinkOff = view.SecondsRemaining < DroppedWeaponBlinkSeconds && Mathf.FloorToInt(timeSeconds * 6f) % 2 == 1;
                visual.Root.gameObject.SetActive(visual.Filter.sharedMesh != null && !blinkOff);
            }
            for (int i = count; i < droppedVisuals.Count; i++)
            {
                droppedVisuals[i].Id = 0;
                droppedVisuals[i].Root.gameObject.SetActive(false);
            }
        }

        private DroppedWeaponVisual CreateDroppedVisual(int index)
        {
            var root = new GameObject("Dropped weapon " + index).transform;
            root.SetParent(transform, false);
            var renderer = root.gameObject.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            var filter = root.gameObject.AddComponent<MeshFilter>();
            var sightFilter = CreateWeaponChild(root, "Dropped sight", out var sightPart);
            sightPart.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            var magazineFilter = CreateWeaponChild(root, "Dropped magazine", out var magazinePart);
            magazinePart.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            root.gameObject.SetActive(false);
            return new DroppedWeaponVisual { Root = root, Filter = filter, Renderer = renderer, SightFilter = sightFilter, SightPart = sightPart, MagazineFilter = magazineFilter };
        }

        private void ClearDroppedWeapons()
        {
            for (int i = 0; i < droppedVisuals.Count; i++)
                if (droppedVisuals[i].Root != null) DestroyObject(droppedVisuals[i].Root.gameObject);
            droppedVisuals.Clear();
        }

        /// <summary>ADR-111: the packaged held-LOD mesh and finish palette of a prop (e.g. the thrown grenade).</summary>
        public bool TryGetPropVisual(string meshKey, out Mesh? mesh, out Material[] materials)
        {
            mesh = null; materials = Array.Empty<Material>();
            if (!visualsBound || !weaponMeshes.TryGetValue(meshKey, out var set) || set.Held == null) return false;
            mesh = set.Held; materials = WeaponPalette(set.Held);
            return true;
        }

        private Material[] WeaponPalette(Mesh? mesh)
        {
            if (mesh == null) return Array.Empty<Material>();
            if (licensedPropPalettes.TryGetValue(mesh, out var licensed)) return licensed;
            if (!visualsBound) throw new InvalidOperationException("Weapon palette requested before packaged materials are bound.");
            if (weaponPalettes.TryGetValue(mesh, out var palette)) return palette;
            if (mesh.subMeshCount > weaponMaterials.Length) throw new InvalidOperationException("Unknown weapon material slot.");
            palette = weaponMaterials.Take(mesh.subMeshCount).ToArray();
            weaponPalettes.Add(mesh, palette);
            return palette;
        }

        /// <summary>ADR-150 review and tests: the materials a packaged weapon mesh is drawn with.</summary>
        public Material[] WeaponPaletteFor(string meshKey) =>
            weaponMeshes.TryGetValue(meshKey, out var set) ? WeaponPalette(set.Local ?? set.Held) : Array.Empty<Material>();
    }
}
