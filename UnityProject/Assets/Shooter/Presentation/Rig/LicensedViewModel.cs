#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Shooter.Contracts;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Shooter.Presentation.Rig
{
    /// <summary>Per-frame inputs of the licensed first-person view model (copied from the game's local view state).</summary>
    public readonly struct LicensedViewInput
    {
        public readonly float Dt, Ads, Speed, Sprint, ReloadPhase, EquipBlend;
        public readonly bool Shot, Switching;
        public LicensedViewInput(float dt, float ads, float speed, float sprint, float reloadPhase, float equipBlend, bool switching, bool shot)
        { Dt = dt; Ads = ads; Speed = speed; Sprint = sprint; ReloadPhase = reloadPhase; EquipBlend = equipBlend; Switching = switching; Shot = shot; }
    }

    /// <summary>
    /// ADR-145: a licensed first-person weapon pack (the AK pilot) playing its own authored clips from the game's state,
    /// with JUST's glove-and-sleeve arms riding the pack's arm bones. Cosmetic and camera-local: it never moves the
    /// camera or the aim.
    /// <list type="bullet">
    /// <item>Clips mix through a Playables graph that is evaluated by hand: idle, walk and run by speed; hip or aimed by
    /// the ADS blend; reload and equip at the game's own progress (the clip is time-scaled to the authoritative window);
    /// a fire clip restarted on each local shot.</item>
    /// <item>The pack's camera bone is locked to the game camera every frame (position and view), so aimed clips keep
    /// their sights on the camera ray and the authored camera motion turns into gun motion against a steady eye.</item>
    /// <item>The game's cosmetic layers (look lag, wall lowering, landing, recoil spring) are applied on top as a
    /// camera-local transform of the whole rig.</item>
    /// </list>
    /// </summary>
    public sealed class LicensedViewModel : IDisposable
    {
        public static readonly DefinitionId AkPilotWeapon = new DefinitionId("weapons/ak47");
        public static bool Supports(DefinitionId weapon) => weapon.Equals(AkPilotWeapon);
        /// <summary>
        /// Camera-local hip framing added to the pack's own at the hip (fades out at ADS): the pack's idle holds the gun
        /// low for its own camera. Review hooks; the product values are the defaults.
        /// </summary>
        public static Vector3 HipOffset { get; set; } = DefaultHipOffset;
        public static Vector3 HipEulerDegrees { get; set; } = DefaultHipEulerDegrees;
        public static readonly Vector3 DefaultHipOffset = new Vector3(.02f, .05f, -.05f), DefaultHipEulerDegrees = new Vector3(-3f, -9f, -6f);
        /// <summary>
        /// Framing FOV of the pack's view model (vertical degrees): it was authored for a narrower first-person view than
        /// the game's 80, so it is drawn magnified through the view-model projection (the world FOV is unchanged).
        /// </summary>
        public static float ViewModelFieldOfView { get; set; } = DefaultViewModelFieldOfView;
        public const float DefaultViewModelFieldOfView = 62f;
        /// <summary>The pack's shoulders sit beside the eye: only the outer part of the skin's upper arm is drawn.</summary>
        public static float UpperArmFrom { get; set; } = .5f;

        private static readonly string[] ClipOrder = { "AK_Idle", "AK_Walk", "AK_Run", "AK_Idle_Aim", "AK_Walk_Aim", "AK_Fire", "AK_Aim_Fire", "AK_Reload", "AK_Equip" };
        private const int Idle = 0, Walk = 1, Run = 2, IdleAim = 3, WalkAim = 4, Fire = 5, AimFire = 6, Reload = 7, Equip = 8;

        public LicensedWeaponRig Rig { get; }
        public FirstPersonSkinFollower Arms { get; }
        /// <summary>Every drawn renderer: the gun and both skin arms (fixed after construction; no per-frame allocation).</summary>
        public IReadOnlyList<Renderer> Renderers => renderers;
        private readonly List<Renderer> renderers = new List<Renderer>();
        private readonly float[] weights = new float[ClipOrder.Length];
        private readonly Transform holder;
        private PlayableGraph graph;
        private AnimationMixerPlayable mixer;
        private readonly AnimationClipPlayable[] playables;
        private readonly float[] lengths;
        private readonly Quaternion viewToBone;
        private readonly Transform weaponBone;
        private readonly Vector3 muzzleLocal;
        /// <summary>Eye-space correction that puts the aimed clip's sight line on the camera ray (applied by the ADS blend).</summary>
        private readonly Quaternion adsRotation = Quaternion.identity;
        private readonly Vector3 adsOffset;
        public float AdsCorrectionDegrees => Quaternion.Angle(Quaternion.identity, adsRotation);
        public Vector3 AdsCorrectionOffset => adsOffset;
        private float loopTime, fireTime = 99f, actionWeight;
        private bool fireAimed;

        public LicensedViewModel(Transform camera, GameObject armsPrefab, Action<UnityEngine.Object> own)
        {
            holder = new GameObject("Licensed view model").transform;
            holder.SetParent(camera, false);
            Rig = LicensedWeaponRig.Load(LicensedWeaponRig.AkPilot, "RIG_UE5_Comando", holder, own);
            foreach (var name in ClipOrder) if (!Rig.Clips.ContainsKey(name)) throw new InvalidOperationException("ADR-145: AK pilot clip missing: " + name);
            Rig.Sample("AK_Idle", 0f);
            var root = Rig.Root.transform;
            var cameraBone = Rig.CameraBone ?? throw new InvalidOperationException("ADR-145: AK pilot has no camera bone.");
            // The pack's character faces its root +Z; the camera bone's view in its own frame, measured at rest.
            viewToBone = Quaternion.Inverse(cameraBone.rotation) * Quaternion.LookRotation(root.forward, root.up);
            weaponBone = Rig.Bone("DEF-Weapon") ?? throw new InvalidOperationException("ADR-145: AK pilot has no DEF-Weapon bone.");
            muzzleLocal = MeasureMuzzle(root.forward, root.up, out var boreLocal, out var frontSightLocal);
            // ADS: the pack's camera bone is not on the sight line. In the aimed clip, find the bore and the front sight in
            // the eye's frame and record the eye-space turn and shift that lay the bore along the view with the post on it.
            Rig.Sample("AK_Idle_Aim", 0f);
            var eye = Quaternion.Inverse(cameraBone.rotation * viewToBone);
            var boreEye = eye * (weaponBone.rotation * boreLocal);
            var frontEye = eye * (weaponBone.TransformPoint(frontSightLocal) - cameraBone.position);
            adsRotation = Quaternion.FromToRotation(boreEye, Vector3.forward);
            var turned = adsRotation * frontEye;
            adsOffset = new Vector3(-turned.x, -turned.y, 0f);
            Rig.Sample("AK_Idle", 0f);
            Arms = new FirstPersonSkinFollower(armsPrefab, holder, root, new[] { DriverArm("R"), DriverArm("L") }, own, null, UpperArmFrom);
            graph = PlayableGraph.Create("ADR-145 AK pilot");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            // Unity's fake null defeats "??" on components.
            var animator = Rig.Root.GetComponent<Animator>();
            if (animator == null) animator = Rig.Root.AddComponent<Animator>();
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var output = AnimationPlayableOutput.Create(graph, "fp", animator);
            mixer = AnimationMixerPlayable.Create(graph, ClipOrder.Length);
            playables = new AnimationClipPlayable[ClipOrder.Length];
            lengths = new float[ClipOrder.Length];
            for (int i = 0; i < ClipOrder.Length; i++)
            {
                var clip = Rig.Clips[ClipOrder[i]];
                playables[i] = AnimationClipPlayable.Create(graph, clip);
                playables[i].SetApplyFootIK(false);
                playables[i].Pause();
                lengths[i] = Mathf.Max(clip.length, 1e-3f);
                graph.Connect(playables[i], 0, mixer, i);
            }
            output.SetSourcePlayable(mixer);
            mixer.SetInputWeight(Idle, 1f);
            graph.Evaluate(0f);
            renderers.AddRange(Rig.Renderers);
            renderers.AddRange(Arms.Renderers[0]);
            renderers.AddRange(Arms.Renderers[1]);
        }

        private FirstPersonSkinFollower.Arm DriverArm(string s)
        {
            Transform B(string name) => Rig.Bone(name) ?? throw new InvalidOperationException("ADR-145: AK pilot bone missing: " + name);
            Transform[] Digit(string d) => new[] { B($"DEF-{d}.01.{s}"), B($"DEF-{d}.02.{s}"), B($"DEF-{d}.03.{s}") };
            return new FirstPersonSkinFollower.Arm(B("DEF-upper_arm." + s), B("DEF-forearm." + s), B("DEF-hand." + s),
                new[] { Digit("thumb"), Digit("f_index"), Digit("f_middle"), Digit("f_ring"), Digit("f_pinky") });
        }

        /// <summary>
        /// The gun's muzzle in the weapon bone's frame (the centre of its vertices furthest along the bore at rest), the
        /// bore direction and the front sight (the highest vertex within 15 cm behind the muzzle).
        /// </summary>
        private Vector3 MeasureMuzzle(Vector3 bore, Vector3 up, out Vector3 boreLocal, out Vector3 frontSightLocal)
        {
            boreLocal = Quaternion.Inverse(weaponBone.rotation) * bore;
            frontSightLocal = Vector3.zero;
            var points = new List<Vector3>();
            foreach (var r in Rig.Renderers.OfType<SkinnedMeshRenderer>())
            {
                var baked = new Mesh();
                r.BakeMesh(baked, true);
                foreach (var v in baked.vertices) points.Add(r.transform.TransformPoint(v));
                UnityEngine.Object.DestroyImmediate(baked);
            }
            if (points.Count == 0) return Vector3.zero;
            float far = points.Max(p => Vector3.Dot(p, bore));
            var tip = points.Where(p => Vector3.Dot(p, bore) > far - .01f).ToList();
            var centre = tip.Aggregate(Vector3.zero, (a, p) => a + p) / tip.Count;
            var front = points.Where(p => Vector3.Dot(p, bore) > far - .15f).OrderByDescending(p => Vector3.Dot(p, up)).First();
            frontSightLocal = weaponBone.InverseTransformPoint(front);
            return weaponBone.InverseTransformPoint(centre);
        }

        public Vector3 MuzzleWorld => weaponBone.TransformPoint(muzzleLocal);

        /// <summary>Plays one frame and places the rig: the camera bone on <paramref name="camera"/>, then the cosmetic
        /// layers (<paramref name="layerOffset"/> metres, <paramref name="layerRotation"/>) in the camera's frame.</summary>
        public void Step(in LicensedViewInput input, Transform camera, Vector3 layerOffset, Quaternion layerRotation)
        {
            float dt = Mathf.Max(0f, input.Dt);
            float ads = Mathf.Clamp01(input.Ads);
            float walk = Mathf.Clamp01(input.Speed / 3.5f), run = Mathf.Clamp01(input.Sprint) * (1f - ads);
            loopTime += dt;
            if (input.Shot) { fireTime = 0f; fireAimed = ads > .5f; } else fireTime += dt;
            Array.Clear(weights, 0, weights.Length);
            // Held states: idle and walk at the hip and aimed, run when sprinting.
            weights[Idle] = (1f - ads) * (1f - walk) * (1f - run);
            weights[Walk] = (1f - ads) * walk * (1f - run);
            weights[Run] = run;
            weights[IdleAim] = ads * (1f - walk);
            weights[WalkAim] = ads * walk;
            Set(Idle, loopTime); Set(Walk, loopTime); Set(Run, loopTime); Set(IdleAim, loopTime); Set(WalkAim, loopTime);
            // Actions override the held states: equip, then reload, then the fire one-shot.
            float target = 0f; int action = -1; float actionTime = 0f;
            if (input.Switching) { action = Equip; actionTime = Mathf.Clamp01(input.EquipBlend) * lengths[Equip]; target = 1f; }
            else if (input.ReloadPhase >= 0f) { action = Reload; actionTime = Mathf.Clamp01(input.ReloadPhase) * lengths[Reload]; target = 1f; }
            else if (fireTime < lengths[Fire]) { action = fireAimed ? AimFire : Fire; actionTime = fireTime; target = 1f; }
            actionWeight = target > actionWeight ? Mathf.MoveTowards(actionWeight, target, dt / .06f) : Mathf.MoveTowards(actionWeight, target, dt / .15f);
            if (action >= 0)
            {
                Set(action, actionTime);
                for (int i = 0; i < weights.Length; i++) weights[i] *= 1f - actionWeight;
                weights[action] += actionWeight;
            }
            for (int i = 0; i < weights.Length; i++) mixer.SetInputWeight(i, weights[i]);
            graph.Evaluate(0f);
            // Lock the pack's camera bone to the game camera, then apply the cosmetic layers in the camera frame.
            var root = Rig.Root.transform;
            var cameraBone = Rig.CameraBone!;
            var boneRelative = Quaternion.Inverse(root.rotation) * cameraBone.rotation;
            var bonePosition = root.InverseTransformPoint(cameraBone.position);
            float hip = 1f - ads;
            layerOffset += HipOffset * hip + adsOffset * ads;
            layerRotation *= Quaternion.Euler(HipEulerDegrees * hip) * Quaternion.Slerp(Quaternion.identity, adsRotation, ads);
            var view = camera.rotation * layerRotation;
            var rootRotation = view * Quaternion.Inverse(viewToBone) * Quaternion.Inverse(boneRelative);
            root.rotation = rootRotation;
            root.position = camera.position + camera.rotation * layerOffset - rootRotation * Vector3.Scale(bonePosition, root.lossyScale);
            Arms.SyncAll();
        }

        private void Set(int index, float time)
        {
            float length = lengths[index];
            float t = index <= WalkAim ? Mathf.Repeat(time, length) : Mathf.Clamp(time, 0f, length - 1e-3f);
            playables[index].SetTime(t);
        }

        public void SetActive(bool active) => holder.gameObject.SetActive(active);

        public void Dispose()
        {
            if (graph.IsValid()) graph.Destroy();
            Rig.Dispose();
            if (holder != null) { if (Application.isPlaying) UnityEngine.Object.Destroy(holder.gameObject); else UnityEngine.Object.DestroyImmediate(holder.gameObject); }
        }
    }
}
