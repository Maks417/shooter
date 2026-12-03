#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Shooter.Presentation.Rig
{
    /// <summary>
    /// ADR-144/145: the licensed glove-and-sleeve arms (JUST, CC-BY) drawn on any driver skeleton. The driver rig is not
    /// drawn; its arm, hand and finger bones are matched to the skin's by role:
    /// <list type="bullet">
    /// <item>both skeletons are put in one semantic T-pose (arms along ±X of <c>frame</c>, palm down by the little-to-index
    /// knuckle line, fingers straight, thumb forward and out) to record a rotation offset per bone;</item>
    /// <item>after every driver pose, <see cref="Sync"/> gives each skin bone its driver's position and the driver's
    /// rotation times that offset; the skin hand takes the driver's hand scale and an optional palm-depth offset;</item>
    /// <item>the skin's meshes are split per side (forearm, hand and upper arm, with the shoulder carried rigidly by
    /// the upper arm), so one side can hide.</item>
    /// </list>
    /// Drivers: the first-person soldier rig (ADR-144, IK guns) and licensed weapon packs' animated arms (ADR-145).
    /// </summary>
    public sealed class FirstPersonSkinFollower
    {
        /// <summary>One arm of a skeleton: upper arm, forearm, hand and the joints of thumb, index, middle, ring, little.</summary>
        public readonly struct Arm
        {
            public readonly Transform Upper, Lower, Hand;
            public readonly Transform[][] Digits;
            public Arm(Transform upper, Transform lower, Transform hand, Transform[][] digits)
            {
                if (digits.Length != 5 || digits.Any(d => d.Length == 0)) throw new ArgumentException("Five digits with at least one joint each.");
                Upper = upper; Lower = lower; Hand = hand; Digits = digits;
            }
        }

        /// <summary>Resources path of the licensed first-person arms (JUST "Hand With Gloves", CC-BY 4.0).</summary>
        public const string SkinResource = "SoldierArt/FirstPersonArms/hand_with_gloves";

        public GameObject Instance { get; }
        /// <summary>Drawn renderers per side (0 = right/trigger, 1 = left/support).</summary>
        public IReadOnlyList<SkinnedMeshRenderer>[] Renderers => renderers;
        private readonly List<SkinnedMeshRenderer>[] renderers = { new List<SkinnedMeshRenderer>(), new List<SkinnedMeshRenderer>() };
        private readonly List<(Transform driver, Transform skin, Quaternion offset)>[] pairs =
            { new List<(Transform, Transform, Quaternion)>(), new List<(Transform, Transform, Quaternion)>() };
        private readonly Arm[] skinArms = new Arm[2];
        private readonly (Transform? shoulder, Quaternion offset)[] shoulders = new (Transform?, Quaternion)[2];
        private readonly float[] handRatio = new float[2], driverHandScale = new float[2];
        private readonly Vector3[] palmShift = new Vector3[2];
        private readonly Vector3[] sideOffset = new Vector3[2];

        /// <summary>ADR-150: a world-space shift of one whole drawn arm (shoulder to fingertips), applied by <see cref="Sync"/>.</summary>
        public void SetOffset(int side, Vector3 world) => sideOffset[side] = world;

        public Transform Hand(int side) => skinArms[side].Hand;

        /// <param name="frame">Transform whose axes define the semantic T-pose (the driver's facing).</param>
        /// <param name="driverSurfaces">The driver's own hand meshes per side, to match palm depth (optional).</param>
        public FirstPersonSkinFollower(GameObject prefab, Transform parent, Transform frame, Arm[] drivers, Action<UnityEngine.Object> own,
            IReadOnlyList<SkinnedMeshRenderer>[]? driverSurfaces = null, float upperArmFrom = 0f)
        {
            if (drivers.Length != 2) throw new ArgumentException("Two driver arms.");
            Instance = UnityEngine.Object.Instantiate(prefab, parent, false);
            Instance.name = "FP licensed arms skin";
            Instance.transform.localPosition = Vector3.zero; Instance.transform.localRotation = Quaternion.identity; Instance.transform.localScale = Vector3.one;
            var named = new Dictionary<string, Transform>(StringComparer.Ordinal);
            foreach (var t in Instance.GetComponentsInChildren<Transform>(true)) named[t.name] = t;
            Transform Find(string prefix) => named.Values.FirstOrDefault(t => t.name.StartsWith(prefix, StringComparison.Ordinal) && IsNumberedSuffix(t.name, prefix))
                ?? throw new InvalidOperationException("ADR-144: first-person skin bone missing: " + prefix);
            for (int side = 0; side < 2; side++)
            {
                string s = side == 1 ? "L" : "R";
                var digits = new[] { "thumb", "index", "middle", "ring", "pink" }.Select(d => Chain(Find(d + "_L." + s), d + "_L.")).ToArray();
                skinArms[side] = new Arm(Find("upperarm_L." + s), Find("lowerarm_L." + s), Find("hand_L." + s), digits);
            }
            // Same arm length: the skin is scaled to the driver's shoulder-to-wrist length.
            SemanticTPose(frame, drivers); SemanticTPose(frame, skinArms);
            float driverLength = ArmLength(drivers[0]), skinLength = ArmLength(skinArms[0]);
            if (skinLength < 1e-5f) throw new InvalidOperationException("ADR-144: degenerate first-person skin arm.");
            Instance.transform.localScale = Vector3.one * (driverLength / skinLength);
            SemanticTPose(frame, skinArms);
            for (int side = 0; side < 2; side++)
            {
                var d = drivers[side]; var k = skinArms[side];
                var list = pairs[side];
                void Pair(Transform driver, Transform skin) => list.Add((driver, skin, Quaternion.Inverse(driver.rotation) * skin.rotation));
                Pair(d.Upper, k.Upper); Pair(d.Lower, k.Lower); Pair(d.Hand, k.Hand);
                // The sleeve's shoulder part rides with the upper arm as one rigid piece, so the sleeve has no open end.
                var shoulder = k.Upper.parent;
                if (shoulder != null && shoulder.name.StartsWith("shoulder_", StringComparison.Ordinal))
                    shoulders[side] = (shoulder, Quaternion.Inverse(d.Upper.rotation) * shoulder.rotation);
                for (int digit = 0; digit < 5; digit++)
                    for (int j = 0; j < d.Digits[digit].Length && j < k.Digits[digit].Length; j++) Pair(d.Digits[digit][j], k.Digits[digit][j]);
                float driverPalm = Vector3.Distance(d.Hand.position, d.Digits[2][0].position);
                float skinPalm = Vector3.Distance(k.Hand.position, k.Digits[2][0].position);
                handRatio[side] = skinPalm > 1e-6f ? driverPalm / skinPalm : 1f;
                driverHandScale[side] = d.Hand.localScale.x;
            }
            foreach (var source in Instance.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                for (int side = 0; side < 2; side++)
                {
                    var mesh = CutSide(source, skinArms[side].Upper, skinArms[side].Lower, shoulders[side].shoulder, upperArmFrom, own);
                    if (mesh == null) continue;
                    var go = new GameObject(source.name + (side == 1 ? " (FP left arm)" : " (FP right arm)"));
                    go.transform.SetParent(source.transform.parent, false);
                    go.transform.localPosition = source.transform.localPosition; go.transform.localRotation = source.transform.localRotation; go.transform.localScale = source.transform.localScale;
                    var copy = go.AddComponent<SkinnedMeshRenderer>();
                    copy.sharedMesh = mesh; copy.bones = source.bones; copy.rootBone = source.rootBone;
                    copy.sharedMaterials = source.sharedMaterials; copy.updateWhenOffscreen = true; copy.quality = SkinQuality.Bone4;
                    copy.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; copy.receiveShadows = false;
                    renderers[side].Add(copy);
                }
                source.enabled = false;
            }
            if (renderers[0].Count == 0 || renderers[1].Count == 0) throw new InvalidOperationException("ADR-144: the first-person skin has no arm triangles on one side.");
            if (driverSurfaces != null)
            {
                // Palm depth: both rigs are still in the T-pose (palm down), so compare how far below each hand bone its
                // palm surface reaches and lift the skin hand by the difference.
                var palmDown = -frame.TransformDirection(Vector3.up).normalized;
                for (int side = 0; side < 2; side++)
                {
                    float driverDepth = PalmDepth(driverSurfaces[side], drivers[side].Hand, palmDown);
                    float skinDepth = PalmDepth(renderers[side], skinArms[side].Hand, palmDown);
                    if (float.IsNaN(driverDepth) || float.IsNaN(skinDepth)) continue;
                    palmShift[side] = Quaternion.Inverse(drivers[side].Hand.rotation) * (-palmDown * (skinDepth - driverDepth));
                }
            }
        }

        /// <summary>Copies the driver's current pose of one side onto the skin.</summary>
        public void Sync(int side)
        {
            var list = pairs[side];
            // The palm shift moves the hand and its fingers together (the arm bones come first in the list).
            Vector3 shift = sideOffset[side];
            var (shoulder, shoulderOffset) = shoulders[side];
            if (shoulder != null && list.Count > 0)
            {
                var (upperDriver, upperSkin, _) = list[0];
                shoulder.rotation = upperDriver.rotation * shoulderOffset;
                shoulder.position = upperDriver.position + sideOffset[side] - shoulder.TransformVector(upperSkin.localPosition);
            }
            for (int i = 0; i < list.Count; i++)
            {
                var (driver, skin, offset) = list[i];
                skin.SetPositionAndRotation(driver.position + shift, driver.rotation * offset);
                if (skin == skinArms[side].Hand)
                {
                    // The hand follows the driver's hand scale (first-person hand scale, review collapse).
                    float ratio = driverHandScale[side] > 1e-6f ? driver.localScale.x / driverHandScale[side] : 1f;
                    shift = sideOffset[side] + driver.rotation * palmShift[side] * ratio;
                    skin.position = driver.position + shift;
                    skin.localScale = Vector3.one * (handRatio[side] * ratio);
                }
            }
        }

        public void SyncAll() { Sync(0); Sync(1); }

        public void SetVisible(int side, bool visible) { foreach (var r in renderers[side]) r.enabled = visible; }

        private static bool IsNumberedSuffix(string name, string prefix)
        {
            // glTF exporters append "_<node index>" to bone names ("hand_L.L_25"); ".001"-style segments are other bones.
            if (name.Length <= prefix.Length + 1 || name[prefix.Length] != '_') return false;
            for (int i = prefix.Length + 1; i < name.Length; i++) if (!char.IsDigit(name[i])) return false;
            return true;
        }

        /// <summary>A finger's joints from its base, following the first child of the same digit.</summary>
        public static Transform[] Chain(Transform start, string digitPrefix)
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

        private static float ArmLength(Arm arm) =>
            Vector3.Distance(arm.Upper.position, arm.Lower.position) + Vector3.Distance(arm.Lower.position, arm.Hand.position);

        /// <summary>
        /// Puts both arms of a skeleton in the semantic T-pose in <paramref name="frame"/>: arms along ±X (left −X), palm
        /// down with the knuckle line toward +Z, the four fingers straight along the arm and the thumb toward +Z and out.
        /// </summary>
        public static void SemanticTPose(Transform frame, Arm[] arms)
        {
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
                Aim(a.Upper, a.Lower.position, x);
                Aim(a.Lower, a.Hand.position, x);
                Aim(a.Hand, a.Digits[2][0].position, x);
                // Palm down: the knuckle line from the little finger to the index finger points forward (+Z).
                var roll = Vector3.ProjectOnPlane(a.Digits[1][0].position - a.Digits[4][0].position, x);
                if (roll.sqrMagnitude > 1e-12f) a.Hand.rotation = Quaternion.FromToRotation(roll, forward) * a.Hand.rotation;
                var thumb = (x * .6f + forward * .8f).normalized;
                for (int digit = 0; digit < 5; digit++)
                {
                    var chain = a.Digits[digit];
                    for (int j = 0; j + 1 < chain.Length && j < 3; j++) Aim(chain[j], chain[j + 1].position, digit == 0 ? thumb : x);
                }
            }
        }

        /// <summary>Deepest reach of a hand's palm below its bone along <paramref name="down"/> (hand-dominated vertices).</summary>
        private static float PalmDepth(IEnumerable<SkinnedMeshRenderer> surfaces, Transform hand, Vector3 down)
        {
            float deepest = float.NaN;
            foreach (var smr in surfaces)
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
                if (Application.isPlaying) UnityEngine.Object.Destroy(baked); else UnityEngine.Object.DestroyImmediate(baked);
            }
            return deepest;
        }

        /// <summary>
        /// One side of a skin mesh: triangles whose vertices all belong to that arm (shoulder, upper arm from
        /// <paramref name="upperArmFrom"/>, forearm and hand), with under 10 % weight anywhere else.
        /// </summary>
        private static Mesh? CutSide(SkinnedMeshRenderer smr, Transform upperBone, Transform lowerBone, Transform? shoulderBone, float upperArmFrom,
            Action<UnityEngine.Object> own)
        {
            var mesh = smr.sharedMesh; var bonesOf = smr.bones;
            if (mesh == null || !mesh.isReadable) throw new InvalidOperationException("ADR-144: first-person skin mesh must be readable.");
            var binds = mesh.bindposes; var weights = mesh.boneWeights;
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
                if (bonesOf[w.boneIndex0] != upperBone) { keep[i] = true; continue; } // forearm, hand, or the carried shoulder
                var along = elbow - shoulder;
                keep[i] = along.sqrMagnitude < 1e-12f || Vector3.Dot(vertices[i] - shoulder, along) / along.sqrMagnitude >= upperArmFrom;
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
