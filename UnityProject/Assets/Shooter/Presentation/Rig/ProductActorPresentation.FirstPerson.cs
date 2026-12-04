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
    /// <summary>The local player's licensed first-person arms.</summary>
    public sealed partial class ProductActorPresentation
    {
        /// <summary>ADR-129: (re)builds the first-person arms from the local player's authored body when its variant or team changes.</summary>
        private bool EnsureFirstPersonArms(ActorLifecycleState human)
        {
            if (fpsCamera == null || !avatars.TryGetValue(human.EntityId.Value, out var avatar) || avatar.Authored == null) return false;
            var shape = avatar.Authored.Shape;
            // ADR-159: the catalog may name a separate body for the arms; the worn body is then third-person only.
            if (skinCatalog!.FirstPersonArms != null) shape = SkinPrototypeFor(skinCatalog, skinCatalog.FirstPersonArms);
            string key = shape.Variant.Id + "/" + human.Team;
            if (fpArms != null && fpArmsKey == key) return true;
            DisposeFirstPersonArms();
            if (shape.LeftHand == null || shape.RightHand == null)
                throw new InvalidOperationException("ADR-129: hands of " + shape.Variant.Id + " not measured; no procedural-glove fallback.");
            byte team = human.Team;
            var variant = shape.Variant;
            fpArmsRoot = new GameObject("FP licensed arms");
            fpArmsRoot.transform.SetParent(fpsCamera.transform, false);
            fpArms = new AuthoredSoldierBody(skinCatalog!, shape, fpArmsRoot.transform, human.EntityId.Value, m => RestyleAuthored(m, team, variant),
                (team == 1 ? team1Gear : team2Gear)!, (team == 1 ? team1Paint : team2Paint)!);
            fpArms.ConvertToFirstPersonArms(value => owned.Add(value));
            // ADR-144: the licensed glove-and-sleeve model draws the arms; the body's rig still drives them.
            var skin = Resources.Load<GameObject>(AuthoredSoldierBody.FirstPersonSkinResource)
                ?? throw new InvalidOperationException("ADR-144: first-person arms art missing: " + AuthoredSoldierBody.FirstPersonSkinResource);
            fpArms.AdoptFirstPersonSkin(skin, value => owned.Add(value));
            fpArmsKey = key;
            return true;
        }

        private void DisposeFirstPersonArms()
        {
            fpArms?.Dispose(); fpArms = null; fpArmsKey = null;
            if (fpArmsRoot != null) DestroyObject(fpArmsRoot);
            fpArmsRoot = null;
        }

        /// <summary>
        /// ADR-129: trigger hand round the gun's pistol grip (or the knife or grenade in the fist), support palm under the
        /// gun's own handguard and wrapped to its radius; reload, pin pull and other support tasks move the wrist with the
        /// fp.hand.v2 reach and open the fingers. Elbows bend toward the rig's elbow binds.
        /// </summary>
        private void PoseFirstPersonArms(in WeaponVisualProfile profile, byte slot, in ReloadPose reloadPose, Float3 specialWrist,
            float specialOpen, float trigger, bool supportVisible)
        {
            var arms = fpArms!; var shape = arms.Shape; var camera = fpsCamera!.transform; var weapon = localWeapon!;
            var view = camera.rotation;
            Vector3 forward = weapon.forward, up = weapon.up, right = weapon.right;
            float scale = weapon.lossyScale.x;
            weaponMeshes.TryGetValue(profile.MeshAssetKey, out var set);
            bool gun = FirstPersonWeaponMechanics.HasMagazinePart(profile);
            // ADR-143: the weapon's authored pose (or the editor's live one) places the shoulders, elbows and support grip.
            var viewPose = ViewTuningOverride?.Invoke(profile.DefinitionId)?.Pose ?? profile.ViewPose;
            Vector3 rightShoulder = camera.TransformPoint(V(viewPose.TriggerShoulder)), leftShoulder = camera.TransformPoint(V(viewPose.SupportShoulder));
            // The arms take the view model's near-field scale, so hand and gun keep their proportions; radii in the
            // curl solve stay unscaled for the same reason.
            arms.BeginFirstPersonPose(view, (rightShoulder + leftShoulder) * .5f, scale);

            // Drawn hands are smaller than the body's (FirstPersonHandScale); radii below are world radii.
            float handScale = scale * AuthoredHandGrip.FirstPersonHandScale;
            var rightHand = shape.RightHand!;
            Quaternion triggerFrame;
            Vector3 triggerWrist;
            float triggerRadius;
            if (slot <= 1 && set != null && set.HasTriggerSocket)
            {
                // Pistol grip: the knuckles stack up the grip's own (raked) axis with the index knuckle just under the
                // receiver, the fingers wrap its front and the index finger lies forward along the trigger guard.
                var gripUp = weapon.TransformDirection(V(set.TriggerGripUp)).normalized;
                var back = Vector3.ProjectOnPlane(right, gripUp).normalized;
                triggerFrame = AuthoredHandGrip.HandFrame(Vector3.Cross(back, gripUp), back, false);
                triggerRadius = set.TriggerGripRadius * scale;
                float indexAbove = (rightHand.Base[0].z - rightHand.Knuckles.z) * handScale;
                var axis = weapon.TransformPoint(V(set.TriggerGripTop)) - gripUp * (indexAbove + .004f * scale);
                triggerWrist = AuthoredHandGrip.SupportWrist(rightHand, triggerFrame, axis, triggerRadius, handScale);
            }
            else if (ProductAuthorityActionView.IsGrenadeSlot(slot))
            {
                // The grenade body is lathed round the prop origin: cradled from below with the palm up, so it shows.
                triggerFrame = AuthoredHandGrip.HandFrame(forward * .6f - right * .4f, right * .5f - up * .8f, false);
                triggerRadius = GrenadeGripRadius * scale;
                triggerWrist = AuthoredHandGrip.SupportWrist(rightHand, triggerFrame, weapon.position, triggerRadius, handScale);
            }
            else
            {
                triggerFrame = AuthoredHandGrip.HandFrame(forward - up * .35f, right, false);
                triggerRadius = .015f * scale;
                triggerWrist = handBones[0][2].position;
            }
            arms.PoseFirstPersonArm(0, view, rightShoulder, triggerWrist, camera.TransformPoint(V(viewPose.TriggerElbowPole)), triggerFrame,
                AuthoredHandGrip.WrapCurls(rightHand, triggerRadius / handScale), gun ? .12f + .3f * trigger : 1f,
                maxElbowDegrees: viewPose.TriggerElbowDegrees);
            // ADR-150: the IK path owns both arms' visibility every frame. A licensed pack hides both while it draws
            // (ADR-145), and the trigger arm was never shown again, so the grenade and the IK guns lost their hands.
            arms.SetArmVisible(0, true);

            float open = gun ? Math.Max(reloadPose.SupportOpen01, specialOpen) : specialOpen;
            Quaternion supportFrame;
            Vector3 supportWrist;
            float supportRadius;
            // Reload reach (ADR-099 choreography): the support hand turns from the handguard to a magazine grab, palm on
            // the magazine's front and fingers round its right side, as far as the wrist has travelled from the handguard.
            float reachLength = new Vector3(reloadPose.SupportWristOffset.X, reloadPose.SupportWristOffset.Y, reloadPose.SupportWristOffset.Z).magnitude;
            float grab = gun ? Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(reachLength / .06f)) : 0f;
            // A reach up over the gun (pistol slide rack, rifle charging handle) takes an overhand grip instead: palm
            // down on the top, fingers round the right side.
            float overhand = Mathf.Clamp01(reloadPose.SupportWristOffset.Y / .04f);
            var magazineFrame = Quaternion.Slerp(AuthoredHandGrip.HandFrame(right * .8f + up * .2f, forward * .6f - up * .6f, true),
                AuthoredHandGrip.HandFrame(right * .9f - up * .3f, up + forward * .2f, true), overhand);
            if (slot == 0 && set != null && set.HasSupportSocket)
            {
                // ADR-142: the ADR-129 palm-up grip rolled 38 degrees out toward the view: the palm lies on the handguard's
                // lower-left and the fingers wrap under to the far side, so the thumb and palm heel show on the near side
                // with the wrist level with the handguard (a larger roll lifts the wrist above it).
                var (fingers, back) = viewPose.SupportFrame();
                supportFrame = Quaternion.Slerp(AuthoredHandGrip.HandFrame(right * fingers.X + up * fingers.Y + forward * fingers.Z,
                    right * back.X + up * back.Y + forward * back.Z, true), magazineFrame, grab);
                supportRadius = (viewPose.SupportRadiusMeters > 0f ? viewPose.SupportRadiusMeters : set.SupportRadius) * scale;
                var reach = new Vector3(reloadPose.SupportWristOffset.X + specialWrist.X, reloadPose.SupportWristOffset.Y + specialWrist.Y,
                    reloadPose.SupportWristOffset.Z + specialWrist.Z);
                var supportAxis = weapon.TransformPoint(V(set.SupportAxis) + Vector3.forward * viewPose.SupportSlideMeters);
                supportWrist = AuthoredHandGrip.SupportWrist(shape.LeftHand!, supportFrame, supportAxis, supportRadius, handScale)
                    + weapon.TransformVector(reach);
                arms.SetFirstPersonSupportGrip(grab < .01f ? supportAxis : (Vector3?)null, supportRadius);
            }
            else
            {
                arms.SetFirstPersonSupportGrip(null, 0f);
                // Pistol cup, grenade pin: the rig wrist already carries the reach.
                supportFrame = Quaternion.Slerp(AuthoredHandGrip.HandFrame(right * .8f + forward * .3f + up * .15f, -up - right * .3f, true), magazineFrame, grab);
                supportRadius = .045f * scale;
                supportWrist = handBones[1][2].position;
            }
            var wrap = AuthoredHandGrip.WrapCurls(shape.LeftHand!, supportRadius / handScale);
            float closed = 1f - .8f * Mathf.Clamp01(open);
            for (int i = 0; i < fpSupportCurls.Length; i++) fpSupportCurls[i] = wrap[i] * closed;
            arms.PoseFirstPersonArm(1, view, leftShoulder, supportWrist, camera.TransformPoint(V(viewPose.SupportElbowPole)), supportFrame, fpSupportCurls,
                supportThumbOpenDegrees: viewPose.SupportThumbOpenDegrees, maxElbowDegrees: viewPose.SupportElbowDegrees);
            arms.SetArmVisible(1, supportVisible);
        }
    }
}
