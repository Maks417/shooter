#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Shooter.Presentation.Rig
{
    public sealed partial class AuthoredSoldierBody
    {
        // ---- ADR-144 licensed first-person arms skin: a dedicated glove-and-sleeve model drawn on the ADR-129 rig ----

        /// <summary>Resources path of the licensed first-person arms (JUST "Hand With Gloves", CC-BY 4.0).</summary>
        public const string FirstPersonSkinResource = FirstPersonSkinFollower.SkinResource;

        /// <summary>
        /// Fraction along the skin's upper arm from which its triangles are kept: all of it, so the sleeve runs on past
        /// the lens instead of ending in an open cut in the lower corners.
        /// </summary>
        public const float FirstPersonSkinUpperArmFrom = 0f;

        private FirstPersonSkinFollower? fpSkin;
        /// <summary>The body's own (hidden) cut arms: the grip measurement still reads the driver hand from them.</summary>
        private readonly List<SkinnedMeshRenderer> fpDriverRenderers = new List<SkinnedMeshRenderer>();
        private readonly FirstPersonSkinFollower.Arm[] fpDriverArms = new FirstPersonSkinFollower.Arm[2];

        /// <summary>True when a licensed first-person arms skin draws the arms (the body's own arm cut is hidden).</summary>
        public bool HasFirstPersonSkin => fpSkin != null;

        /// <summary>ADR-145: the body rig's arms as a skin driver (0 = right, 1 = left); valid after <see cref="AdoptFirstPersonSkin"/>.</summary>
        public FirstPersonSkinFollower.Arm FirstPersonDriverArm(int side) => fpDriverArms[side];

        /// <summary>
        /// ADR-144: draws these first-person arms with a dedicated licensed model instead of the body's own cut arms. The
        /// body's rig stays the driver (<see cref="FirstPersonSkinFollower"/>): grips, IK, finger curls, hand measurement
        /// and the visibility review all keep working on it.
        /// </summary>
        public void AdoptFirstPersonSkin(GameObject prefab, Action<UnityEngine.Object> own)
        {
            if (!IsFirstPersonArms) throw new InvalidOperationException("Not first-person arms.");
            if (fpSkin != null) return;
            for (int side = 0; side < 2; side++)
            {
                bool left = side == 1;
                int upper = left ? 8 : 12;
                var fingerBones = new Transform[5][];
                for (int digit = 0; digit < 5; digit++)
                {
                    var first = (left ? HumanBodyBones.LeftThumbProximal : HumanBodyBones.RightThumbProximal) + digit * 3;
                    // The driver rig may carry fewer than three joints per digit; only those it has are matched.
                    fingerBones[digit] = Enumerable.Range(0, 3).Select(k => fingers.FirstOrDefault(f => f.bone == first + k).transform)
                        .Where(t => t != null).ToArray();
                    if (fingerBones[digit].Length == 0) throw new InvalidOperationException("ADR-144: driver rig has no " + first + " bone.");
                }
                fpDriverArms[side] = new FirstPersonSkinFollower.Arm(bones[upper]!, bones[upper + 1]!, bones[upper + 2]!, fingerBones);
            }
            fpSkin = new FirstPersonSkinFollower(prefab, Instance.transform, Instance.transform, fpDriverArms, own,
                new IReadOnlyList<SkinnedMeshRenderer>[] { armRenderers[0], armRenderers[1] }, FirstPersonSkinUpperArmFrom);
            for (int side = 0; side < 2; side++)
            {
                foreach (var old in armRenderers[side])
                {
                    fpDriverRenderers.Add(old);
                    old.enabled = false; renderers.Remove(old); skinned.Remove(old);
                    authoredMaterials.Remove(old); paintedSkin.Remove(old);
                }
                armRenderers[side].Clear();
                foreach (var r in fpSkin.Renderers[side]) { armRenderers[side].Add(r); renderers.Add(r); skinned.Add(r); }
            }
        }

        /// <summary>Copies the driver rig's pose of one side onto the licensed skin (after every first-person pose).</summary>
        private void SyncFirstPersonSkin(int side) => fpSkin?.Sync(side);
    }
}
