#nullable enable
using System;
using Shooter.Contracts;

namespace Shooter.Presentation.View
{
    /// <summary>Which way the support fingers wrap the handguard (ADR-143).</summary>
    public enum FirstPersonSupportWrap : byte
    {
        /// <summary>Counter-clockwise seen from behind: from the hand's side under the handguard to the far side.</summary>
        Under = 0,
        /// <summary>Clockwise seen from behind: over the top of the handguard to the far side (C-clamp / overhand).</summary>
        Over = 1,
    }

    /// <summary>
    /// ADR-143 authored first-person pose of one weapon: how the support hand holds the handguard and where the two arms
    /// come from. The weapon's own hip placement stays in <see cref="WeaponVisualProfile.NearFieldHipBias"/> and
    /// <see cref="WeaponVisualProfile.HipRotationDegrees"/> (roll = cant). Defaults reproduce the ADR-142 pose.
    /// <para>The support hand rolls around the bore: <see cref="SupportRollDegrees"/> 0 puts the back of the hand down
    /// (palm up under the handguard), 90 faces it left (side grip), 135 up-left (grip on the top-left, back toward the
    /// view). The palm lies on the handguard opposite its back; the fingers leave along the wrap direction and lean
    /// forward by <see cref="SupportLeanDegrees"/>. Shoulders and elbow poles are camera-local metres.</para>
    /// </summary>
    public readonly struct FirstPersonViewPose : IEquatable<FirstPersonViewPose>
    {
        public static readonly Float3 DefaultTriggerShoulder = new Float3(.24f, -.33f, -.12f);
        public static readonly Float3 DefaultSupportShoulder = new Float3(-.22f, -.4f, .02f);
        public static readonly Float3 DefaultTriggerElbowPole = new Float3(.6f, -.55f, -.05f);
        public static readonly Float3 DefaultSupportElbowPole = new Float3(-.55f, -.6f, .2f);
        public const float DefaultSupportRollDegrees = 31f, DefaultSupportLeanDegrees = 25f, DefaultSupportThumbOpenDegrees = 135f,
            DefaultElbowDegrees = 152f;

        public FirstPersonSupportWrap SupportWrap { get; }
        public float SupportRollDegrees { get; }
        public float SupportLeanDegrees { get; }
        /// <summary>Metres the support hand slides along the bore from the measured handguard point (+ = toward the muzzle).</summary>
        public float SupportSlideMeters { get; }
        /// <summary>
        /// Handguard radius (metres, unscaled weapon units) the support palm rests on; 0 keeps the radius measured from
        /// the mesh. Some meshes measure wide at the grip point (the AK-102's gas block), which floats an overhand grip.
        /// </summary>
        public float SupportRadiusMeters { get; }
        /// <summary>
        /// ADR-144: how far the support thumb opens away from the palm, in degrees over its three joints. 135 (the default)
        /// lays it along the handguard in the palm-up grip; an overhand grip needs less so it does not stand up.
        /// </summary>
        public float SupportThumbOpenDegrees { get; }
        /// <summary>
        /// ADR-146: the most open each elbow may be (inner angle, 180 = straight). When the grip is out of the arm's reach
        /// from its shoulder, the shoulder is drawn toward the hand only until the elbow bends this much. 152 is the
        /// ADR-129 behaviour (97 % of full reach), which left every support arm nearly straight.
        /// </summary>
        public float SupportElbowDegrees { get; }
        public float TriggerElbowDegrees { get; }
        public Float3 SupportShoulder { get; }
        public Float3 SupportElbowPole { get; }
        public Float3 TriggerShoulder { get; }
        public Float3 TriggerElbowPole { get; }

        public FirstPersonViewPose(
            FirstPersonSupportWrap supportWrap = FirstPersonSupportWrap.Under,
            float supportRollDegrees = DefaultSupportRollDegrees,
            float supportLeanDegrees = DefaultSupportLeanDegrees,
            float supportSlideMeters = 0f,
            float supportRadiusMeters = 0f,
            float supportThumbOpenDegrees = DefaultSupportThumbOpenDegrees,
            float supportElbowDegrees = DefaultElbowDegrees,
            float triggerElbowDegrees = DefaultElbowDegrees,
            Float3? supportShoulder = null,
            Float3? supportElbowPole = null,
            Float3? triggerShoulder = null,
            Float3? triggerElbowPole = null)
        {
            if (!float.IsFinite(supportRollDegrees) || supportRollDegrees < -180f || supportRollDegrees > 180f)
                throw new ArgumentOutOfRangeException(nameof(supportRollDegrees));
            if (!float.IsFinite(supportLeanDegrees) || Math.Abs(supportLeanDegrees) > 80f) throw new ArgumentOutOfRangeException(nameof(supportLeanDegrees));
            if (!float.IsFinite(supportSlideMeters) || Math.Abs(supportSlideMeters) > .3f) throw new ArgumentOutOfRangeException(nameof(supportSlideMeters));
            if (!float.IsFinite(supportRadiusMeters) || supportRadiusMeters < 0f || supportRadiusMeters > .08f) throw new ArgumentOutOfRangeException(nameof(supportRadiusMeters));
            if (!float.IsFinite(supportThumbOpenDegrees) || supportThumbOpenDegrees < -45f || supportThumbOpenDegrees > 180f) throw new ArgumentOutOfRangeException(nameof(supportThumbOpenDegrees));
            if (!float.IsFinite(supportElbowDegrees) || supportElbowDegrees < 60f || supportElbowDegrees > 175f) throw new ArgumentOutOfRangeException(nameof(supportElbowDegrees));
            if (!float.IsFinite(triggerElbowDegrees) || triggerElbowDegrees < 60f || triggerElbowDegrees > 175f) throw new ArgumentOutOfRangeException(nameof(triggerElbowDegrees));
            SupportWrap = supportWrap;
            SupportRollDegrees = supportRollDegrees;
            SupportLeanDegrees = supportLeanDegrees;
            SupportSlideMeters = supportSlideMeters;
            SupportRadiusMeters = supportRadiusMeters;
            SupportThumbOpenDegrees = supportThumbOpenDegrees;
            SupportElbowDegrees = supportElbowDegrees;
            TriggerElbowDegrees = triggerElbowDegrees;
            SupportShoulder = supportShoulder ?? DefaultSupportShoulder;
            SupportElbowPole = supportElbowPole ?? DefaultSupportElbowPole;
            TriggerShoulder = triggerShoulder ?? DefaultTriggerShoulder;
            TriggerElbowPole = triggerElbowPole ?? DefaultTriggerElbowPole;
        }

        /// <summary>The ADR-142 pose (palm-up grip rolled 31 degrees toward the view, fingers leaning 25 toward the muzzle).</summary>
        /// <remarks>Never <c>new FirstPersonViewPose()</c> or <c>default</c>: a struct's parameterless form is all zeros.</remarks>
        public static FirstPersonViewPose Default { get; } = new FirstPersonViewPose(FirstPersonSupportWrap.Under);

        /// <summary>
        /// Support hand directions in weapon space (x right, y up, z toward the muzzle): the fingers' direction and the
        /// back of the hand (unit vectors; the back is perpendicular to the fingers).
        /// </summary>
        public (Float3 Fingers, Float3 Back) SupportFrame()
        {
            double roll = SupportRollDegrees * Math.PI / 180.0, lean = SupportLeanDegrees * Math.PI / 180.0;
            // Back of the hand (and the palm's contact side of the handguard) in the cross-section.
            double bx = -Math.Sin(roll), by = -Math.Cos(roll);
            // Tangent at the contact: counter-clockwise (under) or clockwise (over) seen from behind.
            double tx = SupportWrap == FirstPersonSupportWrap.Under ? -by : by;
            double ty = SupportWrap == FirstPersonSupportWrap.Under ? bx : -bx;
            double c = Math.Cos(lean), s = Math.Sin(lean);
            return (new Float3((float)(tx * c), (float)(ty * c), (float)s), new Float3((float)bx, (float)by, 0f));
        }

        public bool Equals(FirstPersonViewPose other) =>
            SupportWrap == other.SupportWrap && SupportRollDegrees.Equals(other.SupportRollDegrees)
            && SupportLeanDegrees.Equals(other.SupportLeanDegrees) && SupportSlideMeters.Equals(other.SupportSlideMeters)
            && SupportRadiusMeters.Equals(other.SupportRadiusMeters) && SupportThumbOpenDegrees.Equals(other.SupportThumbOpenDegrees)
            && SupportElbowDegrees.Equals(other.SupportElbowDegrees) && TriggerElbowDegrees.Equals(other.TriggerElbowDegrees)
            && SupportShoulder.Equals(other.SupportShoulder) && SupportElbowPole.Equals(other.SupportElbowPole)
            && TriggerShoulder.Equals(other.TriggerShoulder) && TriggerElbowPole.Equals(other.TriggerElbowPole);

        public override bool Equals(object? obj) => obj is FirstPersonViewPose other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(SupportWrap, SupportRollDegrees, SupportLeanDegrees, SupportSlideMeters, SupportShoulder, TriggerShoulder);
    }
}
