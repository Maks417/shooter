#nullable enable
using System;
using Xunit;
using Shooter.Contracts;
using Shooter.Presentation.View;

namespace Shooter.Simulation.Tests.View
{
    /// <summary>ADR-143 authored first-person view poses (support-hand frame, authored weapon rows) and motion layers.</summary>
    public sealed class FirstPersonViewPoseTests
    {
        private static float Dot(Float3 a, Float3 b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;
        private static float Length(Float3 v) => (float)Math.Sqrt(Dot(v, v));

        [Theory]
        [InlineData(FirstPersonSupportWrap.Under, 0f, 0f)]
        [InlineData(FirstPersonSupportWrap.Under, 36f, 25f)]
        [InlineData(FirstPersonSupportWrap.Over, 145f, 15f)]
        [InlineData(FirstPersonSupportWrap.Over, -90f, -30f)]
        public void SupportFrameIsOrthonormalAndTheBackIsAcrossTheBore(FirstPersonSupportWrap wrap, float roll, float lean)
        {
            var (fingers, back) = new FirstPersonViewPose(wrap, roll, lean).SupportFrame();
            Assert.Equal(1f, Length(fingers), 4);
            Assert.Equal(1f, Length(back), 4);
            Assert.Equal(0f, Dot(fingers, back), 4);
            Assert.Equal(0f, back.Z, 6);
            Assert.Equal((float)Math.Sin(lean * Math.PI / 180), fingers.Z, 4);
        }

        [Fact]
        public void RollTurnsTheBackAroundTheBoreAndTheWrapPicksTheFingerDirection()
        {
            // Roll 0: palm up under the handguard, back down; under-wrap fingers run to the right (far) side.
            var (fingers, back) = new FirstPersonViewPose(FirstPersonSupportWrap.Under, 0f, 0f).SupportFrame();
            Assert.Equal(-1f, back.Y, 5);
            Assert.Equal(1f, fingers.X, 5);
            // Roll 135 over-wrap: back up and to the left (toward the view), fingers over the top toward the right.
            (fingers, back) = new FirstPersonViewPose(FirstPersonSupportWrap.Over, 135f, 0f).SupportFrame();
            Assert.True(back.X < -.6f && back.Y > .6f);
            Assert.True(fingers.X > .6f && fingers.Y > .6f);
            // The same roll under-wrapped sends the fingers the other way round.
            var (under, _) = new FirstPersonViewPose(FirstPersonSupportWrap.Under, 135f, 0f).SupportFrame();
            Assert.Equal(-fingers.X, under.X, 5);
            Assert.Equal(-fingers.Y, under.Y, 5);
        }

        [Fact]
        public void DefaultsKeepTheAdr142PoseAndRejectOutOfRangeValues()
        {
            var pose = FirstPersonViewPose.Default;
            Assert.Equal(FirstPersonSupportWrap.Under, pose.SupportWrap);
            Assert.Equal(FirstPersonViewPose.DefaultSupportShoulder, pose.SupportShoulder);
            Assert.Equal(FirstPersonViewPose.DefaultTriggerElbowPole, pose.TriggerElbowPole);
            Assert.Equal(pose, new FirstPersonViewPose(FirstPersonSupportWrap.Under));
            // ADR-142's support hand: fingers (.65, -.38, .35) normalised, back rolled about 31 degrees off straight down.
            var (fingers, back) = pose.SupportFrame();
            Assert.True(Dot(fingers, new Float3(.783f, -.458f, .422f)) > .999f);
            Assert.True(Dot(back, new Float3(-.526f, -.849f, .052f)) > .995f);
            // Unauthored rows (the legacy slot defaults) get the real default, not a zeroed struct.
            Assert.Equal(pose, WeaponVisualProfiles.Require(new DefinitionId("weapons/rifle")).ViewPose);
            Assert.Throws<ArgumentOutOfRangeException>(() => new FirstPersonViewPose(supportRollDegrees: 181f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new FirstPersonViewPose(supportLeanDegrees: float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => new FirstPersonViewPose(supportSlideMeters: .31f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new FirstPersonViewPose(supportElbowDegrees: 50f));
            Assert.Equal(FirstPersonViewPose.DefaultElbowDegrees, pose.TriggerElbowDegrees);
        }

        /// <summary>
        /// ADR-143 reference composition: every loadout long gun holds the handguard overhand from its top-left (the
        /// back of the support hand toward the view), canted and with the arms coming in from the lower corners;
        /// pistols keep the two-hand cup with the shoulders low.
        /// </summary>
        [Theory]
        [InlineData("weapons/ak47")]
        [InlineData("weapons/ak102")]
        [InlineData("weapons/m4a1")]
        [InlineData("weapons/m16")]
        [InlineData("weapons/mk16")]
        [InlineData("weapons/mk14")]
        [InlineData("weapons/m870")]
        [InlineData("weapons/m24")]
        [InlineData("weapons/mtac338")]
        public void LoadoutLongGunsUseTheAuthoredOverhandGrip(string id)
        {
            var profile = WeaponVisualProfiles.Require(new DefinitionId(id));
            var pose = profile.ViewPose;
            Assert.Equal(FirstPersonSupportWrap.Over, pose.SupportWrap);
            var (_, back) = pose.SupportFrame();
            Assert.True(back.X < -.3f && back.Y > .5f, id + " support back faces up and left, toward the eye");
            Assert.True(Math.Abs(profile.HipRotationDegrees.Z) >= 10f, id + " is canted at the hip");
            // ADR-146: the support shoulder sits low and forward, below the view, so the arm rises from the bottom edge
            // with a bent elbow instead of reaching nearly straight from behind the eye.
            Assert.True(pose.SupportShoulder.X < 0f && pose.SupportShoulder.Y < -.5f && pose.SupportShoulder.Z > .1f, id + " support arm rises from below the view");
            Assert.True(pose.SupportElbowDegrees <= 130f, id + " support elbow stays bent");
            Assert.True(pose.TriggerShoulder.X > .3f && pose.TriggerShoulder.Y < -.45f, id + " trigger arm stays in the lower right");
        }

        [Fact]
        public void StrafingLeansTheGunAndAdsRemovesIt()
        {
            var pose = new FirstPersonLocomotionPose();
            var right = new FirstPersonLocomotionInput(false, true, false, false, 0f, 0f, 4f, lateralSpeed: 5f);
            for (int i = 0; i < 60; i++) pose.Step(right, 1f / 60f, 0f, false, 0f, 0f);
            Assert.True(pose.StrafeBlend > .95f);
            Assert.True(pose.RotationDegrees(0, 0f, false).Z < -FirstPersonLocomotionPose.StrafeRollDegrees * .9f, "moving right rolls the top of the gun right");
            Assert.Equal(0f, pose.RotationDegrees(0, 1f, false).Z, 5);
            var left = new FirstPersonLocomotionInput(false, true, false, false, 0f, 0f, 4f, lateralSpeed: -9f);
            for (int i = 0; i < 90; i++) pose.Step(left, 1f / 60f, 0f, false, 0f, 0f);
            Assert.True(pose.StrafeBlend < -.95f, "clamped to full lean");
            Assert.Equal(0f, pose.RotationDegrees(0, 0f, true).Z);
        }

        [Fact]
        public void AWallInFrontLowersTheGunUntilItIsClear()
        {
            Assert.Equal(0f, FirstPersonLocomotionPose.WallTarget(float.PositiveInfinity));
            Assert.Equal(0f, FirstPersonLocomotionPose.WallTarget(FirstPersonLocomotionPose.WallStartMeters));
            Assert.Equal(1f, FirstPersonLocomotionPose.WallTarget(FirstPersonLocomotionPose.WallFullMeters));
            Assert.Equal(1f, FirstPersonLocomotionPose.WallTarget(.05f));
            var pose = new FirstPersonLocomotionPose();
            var blocked = new FirstPersonLocomotionInput(false, true, false, false, 0f, 0f, 0f, clearanceMeters: .3f);
            for (int i = 0; i < 40; i++) pose.Step(blocked, 1f / 60f, 0f, false, 0f, 0f);
            Assert.True(pose.WallBlend > .95f);
            Assert.True(pose.RotationDegrees(0, 0f, false).X > 20f, "muzzle down");
            Assert.True(pose.PositionOffset(0, 0f, false).Y < -.04f && pose.PositionOffset(0, 0f, false).Z < -.05f, "pulled down and back");
            Assert.Equal(0f, pose.RotationDegrees(0, 1f, false).X, 4);
            // ADR-147: the wall terms alone, so a licensed reload can take them back out.
            Assert.True(pose.WallRotationDegrees(0f, false).X > 20f && pose.WallPositionOffset(0f, false).Y < -.04f);
            Assert.Equal(0f, pose.WallRotationDegrees(1f, false).X, 4);
            var clear = new FirstPersonLocomotionInput(false, true, false, false, 0f, 0f, 0f);
            for (int i = 0; i < 90; i++) pose.Step(clear, 1f / 60f, 0f, false, 0f, 0f);
            Assert.Equal(0f, pose.WallBlend);
            pose.Step(blocked, 1f / 60f, 0f, false, 0f, 0f);
            pose.Reset();
            Assert.Equal(0f, pose.WallBlend);
            Assert.Equal(0f, pose.StrafeBlend);
        }

        [Theory]
        [InlineData("weapons/g17")]
        [InlineData("weapons/golden-eagle")]
        public void LoadoutPistolsBringBothArmsUpFromBelow(string id)
        {
            var pose = WeaponVisualProfiles.Require(new DefinitionId(id)).ViewPose;
            Assert.True(pose.SupportShoulder.Y < -.5f && pose.TriggerShoulder.Y < -.5f);
            Assert.True(pose.SupportElbowPole.Y < -.7f && pose.TriggerElbowPole.Y < -.7f);
        }
    }
}
