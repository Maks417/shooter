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
        public const string FirstPersonSkinResource = "SoldierArt/FirstPersonArms/hand_with_gloves";

        /// <summary>
        /// Fraction along the skin's upper arm from which its triangles are kept: all of it, so the sleeve runs on past
        /// the lens instead of ending in an open cut in the lower corners.
        /// </summary>
        public const float FirstPersonSkinUpperArmFrom = 0f;

        private GameObject? fpSkin;
        private readonly List<(Transform driver, Transform skin, Quaternion offset)>[] fpSkinBones =
            { new List<(Transform, Transform, Quaternion)>(), new List<(Transform, Transform, Quaternion)>() };
        private readonly Transform?[] fpSkinHand = new Transform?[2];
        private readonly float[] fpSkinHandRatio = new float[2];
        private readonly float[] fpDriverHandScale = new float[2];
        /// <summary>Per side, in the driver hand's frame: how far the skin hand and fingers sit back from the driver's
        /// joints so the glove's padded palm rests where the driver's palm was measured.</summary>
        private readonly Vector3[] fpSkinPalmShift = new Vector3[2];
        /// <summary>The body's own (hidden) cut arms: the grip measurement still reads the driver hand from them.</summary>
        private readonly List<SkinnedMeshRenderer> fpDriverRenderers = new List<SkinnedMeshRenderer>();
        /// <summary>The skin's shoulder bone per side, carried rigidly with the driver's upper arm (rotation offset).</summary>
        private readonly (Transform? shoulder, Quaternion offset)[] fpSkinShoulder = new (Transform?, Quaternion)[2];

        /// <summary>True when a licensed first-person arms skin draws the arms (the body's own arm cut is hidden).</summary>
        public bool HasFirstPersonSkin => fpSkin != null;

        /// <summary>
        /// ADR-144: draws these first-person arms with a dedicated licensed model instead of the body's own cut arms.
        /// <para>The body's rig stays the driver: grips, IK, finger curls, hand measurement and the visibility review all
        /// keep working on it. The skin is instanced under the body and scaled to the same arm length. Its bones are
        /// matched by name: the upper arm, forearm and hand, and the first three joints of each finger (the thumb from
        /// its base).</para>
        /// <para>Both skeletons are put in the same semantic T-pose once (arms along ±X, palm down, thumb forward,
        /// fingers straight) to record a rotation offset per bone. After every pose each skin bone takes its driver's
        /// position and the driver's rotation times that offset, and the skin hand takes the driver's hand scale.</para>
        /// <para>The skin's meshes are split per side, keeping the forearm, hand and outer upper arm, so the support arm
        /// can still hide.</para>
        /// </summary>
        public void AdoptFirstPersonSkin(GameObject prefab, Action<UnityEngine.Object> own)
        {
            if (!IsFirstPersonArms) throw new InvalidOperationException("Not first-person arms.");
            if (fpSkin != null) return;
            var root = Instance.transform;
            fpSkin = UnityEngine.Object.Instantiate(prefab, root, false);
            fpSkin.name = "FP licensed arms skin";
            fpSkin.transform.localPosition = Vector3.zero; fpSkin.transform.localRotation = Quaternion.identity; fpSkin.transform.localScale = Vector3.one;
            var named = new Dictionary<string, Transform>(StringComparer.Ordinal);
            foreach (var t in fpSkin.GetComponentsInChildren<Transform>(true)) named[t.name] = t;
            Transform Find(string prefix) => named.Values.FirstOrDefault(t => t.name.StartsWith(prefix, StringComparison.Ordinal) && IsNumberedSuffix(t.name, prefix))
                ?? throw new InvalidOperationException("ADR-144: first-person skin bone missing: " + prefix);

            var sides = new (Transform upper, Transform lower, Transform hand, Transform[][] digits)[2];
            var drivers = new (Transform upper, Transform lower, Transform hand, Transform[][] digits)[2];
            for (int side = 0; side < 2; side++)
            {
                string s = side == 1 ? "L" : "R";
                var hand = Find("hand_L." + s);
                var digits = new[] { "thumb", "index", "middle", "ring", "pink" }
                    .Select(d => Chain(Find(d + "_L." + s), d + "_L.")).ToArray();
                sides[side] = (Find("upperarm_L." + s), Find("lowerarm_L." + s), hand, digits);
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
                drivers[side] = (bones[upper]!, bones[upper + 1]!, bones[upper + 2]!, fingerBones);
            }
            // Same arm length: the skin is scaled to the driver's shoulder-to-wrist length.
            SemanticTPose(drivers); SemanticTPose(sides);
            float driverLength = ArmLength(drivers[0]), skinLength = ArmLength(sides[0]);
            if (skinLength < 1e-5f) throw new InvalidOperationException("ADR-144: degenerate first-person skin arm.");
            fpSkin.transform.localScale = Vector3.one * (driverLength / skinLength);
            SemanticTPose(sides);
            for (int side = 0; side < 2; side++)
            {
                var d = drivers[side]; var k = sides[side];
                var list = fpSkinBones[side];
                void Pair(Transform driver, Transform skin) => list.Add((driver, skin, Quaternion.Inverse(driver.rotation) * skin.rotation));
                Pair(d.upper, k.upper); Pair(d.lower, k.lower); Pair(d.hand, k.hand);
                // The sleeve's shoulder part rides with the upper arm as one rigid piece, so the sleeve has no open end.
                var shoulder = k.upper.parent;
                if (shoulder != null && shoulder.name.StartsWith("shoulder_", StringComparison.Ordinal))
                    fpSkinShoulder[side] = (shoulder, Quaternion.Inverse(d.upper.rotation) * shoulder.rotation);
                for (int digit = 0; digit < 5; digit++)
                    for (int j = 0; j < d.digits[digit].Length && j < k.digits[digit].Length; j++) Pair(d.digits[digit][j], k.digits[digit][j]);
                fpSkinHand[side] = k.hand;
                float driverPalm = Vector3.Distance(d.hand.position, d.digits[2][0].position);
                float skinPalm = Vector3.Distance(k.hand.position, k.digits[2][0].position);
                fpSkinHandRatio[side] = skinPalm > 1e-6f ? driverPalm / skinPalm : 1f;
                fpDriverHandScale[side] = d.hand.localScale.x;
            }
            // Split each skinned mesh per side; the body's own arm cut is hidden and replaced.
            var cuts = new List<SkinnedMeshRenderer>[] { new List<SkinnedMeshRenderer>(), new List<SkinnedMeshRenderer>() };
            foreach (var source in fpSkin.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                for (int side = 0; side < 2; side++)
                {
                    var mesh = CutSkinSide(source, sides[side].upper, sides[side].lower, fpSkinShoulder[side].shoulder, own);
                    if (mesh == null) continue;
                    var go = new GameObject(source.name + (side == 1 ? " (FP left arm)" : " (FP right arm)"));
                    go.transform.SetParent(source.transform.parent, false);
                    go.transform.localPosition = source.transform.localPosition; go.transform.localRotation = source.transform.localRotation; go.transform.localScale = source.transform.localScale;
                    var copy = go.AddComponent<SkinnedMeshRenderer>();
                    copy.sharedMesh = mesh; copy.bones = source.bones; copy.rootBone = source.rootBone;
                    copy.sharedMaterials = source.sharedMaterials; copy.updateWhenOffscreen = true; copy.quality = SkinQuality.Bone4;
                    copy.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; copy.receiveShadows = false;
                    cuts[side].Add(copy);
                }
                source.enabled = false;
            }
            if (cuts[0].Count == 0 || cuts[1].Count == 0) throw new InvalidOperationException("ADR-144: the first-person skin has no arm triangles on one side.");
            // Palm depth: both rigs are still in the T-pose (palm down), so compare how far below each hand bone its palm
            // surface reaches and lift the skin hand by the difference.
            var palmDown = -Instance.transform.TransformDirection(Vector3.up).normalized;
            for (int side = 0; side < 2; side++)
            {
                float driverDepth = PalmDepth(armRenderers[side], drivers[side].hand, palmDown);
                float skinDepth = PalmDepth(cuts[side], sides[side].hand, palmDown);
                if (float.IsNaN(driverDepth) || float.IsNaN(skinDepth)) continue;
                fpSkinPalmShift[side] = Quaternion.Inverse(drivers[side].hand.rotation) * (-palmDown * (skinDepth - driverDepth));
            }
            for (int side = 0; side < 2; side++)
            {
                foreach (var old in armRenderers[side])
                {
                    fpDriverRenderers.Add(old);
                    old.enabled = false; renderers.Remove(old); skinned.Remove(old);
                    authoredMaterials.Remove(old); paintedSkin.Remove(old);
                }
                armRenderers[side].Clear();
                foreach (var r in cuts[side]) { armRenderers[side].Add(r); renderers.Add(r); skinned.Add(r); }
            }
        }

        /// <summary>Deepest reach of a hand's palm below its bone along <paramref name="down"/> (hand-dominated vertices).</summary>
        private static float PalmDepth(IEnumerable<SkinnedMeshRenderer> renderers, Transform hand, Vector3 down)
        {
            float deepest = float.NaN;
            foreach (var smr in renderers)
            {
                if (smr.sharedMesh == null) continue;
                int index = Array.IndexOf(smr.bones, hand);
                if (index < 0) continue;
                var baked = new Mesh();
                smr.BakeMesh(baked, false);
                var vertices = baked.vertices; var weights = smr.sharedMesh.boneWeights;
                for (int i = 0; i < vertices.Length && i < weights.Length; i++)
                {
                    if (weights[i].boneIndex0 != index || weights[i].weight0 < .5f) continue;
                    float depth = Vector3.Dot(smr.transform.position + smr.transform.rotation * vertices[i] - hand.position, down);
                    if (float.IsNaN(deepest) || depth > deepest) deepest = depth;
                }
                Kill(baked);
            }
            return deepest;
        }

        private static bool IsNumberedSuffix(string name, string prefix)
        {
            // glTF exporters append "_<node index>" to bone names ("hand_L.L_25"); ".001"-style segments are other bones.
            if (name.Length <= prefix.Length + 1 || name[prefix.Length] != '_') return false;
            for (int i = prefix.Length + 1; i < name.Length; i++) if (!char.IsDigit(name[i])) return false;
            return true;
        }

        /// <summary>A finger's joints from its base, following the first child of the same digit.</summary>
        private static Transform[] Chain(Transform start, string digitPrefix)
        {
            var chain = new List<Transform> { start };
            var current = start;
            while (true)
            {
                Transform? next = null;
                for (int i = 0; i < current.childCount; i++)
                    if (current.GetChild(i).name.StartsWith(digitPrefix, StringComparison.Ordinal)) { next = current.GetChild(i); break; }
                if (next == null) break;
                chain.Add(next); current = next;
            }
            return chain.ToArray();
        }

        private static float ArmLength((Transform upper, Transform lower, Transform hand, Transform[][] digits) arm) =>
            Vector3.Distance(arm.upper.position, arm.lower.position) + Vector3.Distance(arm.lower.position, arm.hand.position);

        /// <summary>
        /// Puts both arms of a skeleton in the semantic T-pose in its parent's frame: arms along ±X (left −X), palm down
        /// with the thumb toward +Z, the four fingers straight along the arm and the thumb straight toward +Z and out.
        /// </summary>
        private void SemanticTPose((Transform upper, Transform lower, Transform hand, Transform[][] digits)[] arms)
        {
            var frame = Instance.transform;
            Vector3 W(Vector3 local) => frame.TransformDirection(local).normalized;
            void Aim(Transform bone, Vector3 child, Vector3 direction)
            {
                var current = child - bone.position;
                if (current.sqrMagnitude < 1e-12f) return;
                bone.rotation = Quaternion.FromToRotation(current, direction) * bone.rotation;
            }
            for (int side = 0; side < 2; side++)
            {
                var a = arms[side];
                var x = W(new Vector3(side == 1 ? -1f : 1f, 0f, 0f));
                var forward = W(Vector3.forward);
                Aim(a.upper, a.lower.position, x);
                Aim(a.lower, a.hand.position, x);
                Aim(a.hand, a.digits[2][0].position, x);
                // Palm down: the knuckle line from the little finger to the index finger points forward (+Z).
                var roll = Vector3.ProjectOnPlane(a.digits[1][0].position - a.digits[4][0].position, x);
                if (roll.sqrMagnitude > 1e-12f) a.hand.rotation = Quaternion.FromToRotation(roll, forward) * a.hand.rotation;
                var thumb = (x * .6f + forward * .8f).normalized;
                for (int digit = 0; digit < 5; digit++)
                {
                    var chain = a.digits[digit];
                    for (int j = 0; j + 1 < chain.Length && j < 3; j++) Aim(chain[j], chain[j + 1].position, digit == 0 ? thumb : x);
                }
            }
        }

        /// <summary>Copies the driver rig's pose of one side onto the licensed skin (after every first-person pose).</summary>
        private void SyncFirstPersonSkin(int side)
        {
            if (fpSkin == null) return;
            var list = fpSkinBones[side];
            // The palm shift moves the hand and its fingers together (the arm bones come first in the list).
            Vector3 shift = Vector3.zero;
            var (shoulder, shoulderOffset) = fpSkinShoulder[side];
            if (shoulder != null && list.Count > 0)
            {
                var (upperDriver, upperSkin, _) = list[0];
                shoulder.rotation = upperDriver.rotation * shoulderOffset;
                shoulder.position = upperDriver.position - shoulder.TransformVector(upperSkin.localPosition);
            }
            for (int i = 0; i < list.Count; i++)
            {
                var (driver, skin, offset) = list[i];
                skin.SetPositionAndRotation(driver.position + shift, driver.rotation * offset);
                if (skin == fpSkinHand[side])
                {
                    shift = driver.rotation * fpSkinPalmShift[side] * (driver.localScale.x / Math.Max(fpDriverHandScale[side], 1e-6f));
                    skin.position = driver.position + shift;
                    // The hand follows the driver's hand scale (first-person hand scale, review collapse).
                    float ratio = fpDriverHandScale[side] > 1e-6f ? driver.localScale.x / fpDriverHandScale[side] : 1f;
                    skin.localScale = Vector3.one * (fpSkinHandRatio[side] * ratio);
                }
            }
        }

        /// <summary>
        /// One side of a skin mesh: triangles whose vertices all belong to that arm, from the forearm down plus the upper
        /// arm beyond <see cref="FirstPersonSkinUpperArmFrom"/>, with under 10 % weight anywhere else (the shoulders and
        /// body are not driven).
        /// </summary>
        private static Mesh? CutSkinSide(SkinnedMeshRenderer smr, Transform upperBone, Transform lowerBone, Transform? shoulderBone, Action<UnityEngine.Object> own)
        {
            var mesh = smr.sharedMesh; var bonesOf = smr.bones; var binds = mesh.bindposes;
            if (mesh == null || !mesh.isReadable) throw new InvalidOperationException("ADR-144: first-person skin mesh must be readable.");
            var weights = mesh.boneWeights;
            int upperIndex = Array.IndexOf(bonesOf, upperBone), lowerIndex = Array.IndexOf(bonesOf, lowerBone);
            if (upperIndex < 0 || lowerIndex < 0) return null;
            Vector3 Joint(int index) => binds[index].inverse.MultiplyPoint3x4(Vector3.zero);
            Vector3 shoulder = Joint(upperIndex), elbow = Joint(lowerIndex);
            var vertices = mesh.vertices;
            var keep = new bool[vertices.Length];
            bool Arm(int index) { var b = index >= 0 && index < bonesOf.Length ? bonesOf[index] : null; return b != null && (b == shoulderBone || b == upperBone || b == lowerBone || b.IsChildOf(lowerBone)); }
            for (int i = 0; i < vertices.Length; i++)
            {
                var w = weights[i];
                float outside = (Arm(w.boneIndex0) ? 0f : w.weight0) + (Arm(w.boneIndex1) ? 0f : w.weight1) + (Arm(w.boneIndex2) ? 0f : w.weight2) + (Arm(w.boneIndex3) ? 0f : w.weight3);
                if (outside > .1f) continue;
                int dominant = w.boneIndex0;
                if (bonesOf[dominant] != upperBone) { keep[i] = true; continue; } // forearm, hand, or the carried shoulder
                var along = elbow - shoulder;
                keep[i] = along.sqrMagnitude < 1e-12f || Vector3.Dot(vertices[i] - shoulder, along) / along.sqrMagnitude >= FirstPersonSkinUpperArmFrom;
            }
            var cut = UnityEngine.Object.Instantiate(mesh);
            cut.name = mesh.name + (upperBone.name.Contains(".L") ? " (ADR-144 left arm)" : " (ADR-144 right arm)");
            int kept = 0;
            for (int sub = 0; sub < mesh.subMeshCount; sub++)
            {
                var source = mesh.GetTriangles(sub);
                var triangles = new List<int>(source.Length / 2);
                for (int t = 0; t + 2 < source.Length; t += 3)
                    if (keep[source[t]] && keep[source[t + 1]] && keep[source[t + 2]]) { triangles.Add(source[t]); triangles.Add(source[t + 1]); triangles.Add(source[t + 2]); }
                cut.SetTriangles(triangles, sub, false);
                kept += triangles.Count;
            }
            if (kept == 0) { UnityEngine.Object.DestroyImmediate(cut); return null; }
            cut.RecalculateBounds();
            own(cut);
            return cut;
        }
    }
}
