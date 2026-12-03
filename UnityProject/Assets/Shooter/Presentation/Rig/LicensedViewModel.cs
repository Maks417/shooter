#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Shooter.Contracts;
using Shooter.Presentation.View;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Shooter.Presentation.Rig
{
    /// <summary>Per-frame inputs of the licensed first-person view model (copied from the game's local view state).</summary>
    public readonly struct LicensedViewInput
    {
        public readonly float Dt, Ads, Speed, Sprint, ReloadPhase, EquipBlend;
        public readonly bool Shot, Switching, Empty;
        public LicensedViewInput(float dt, float ads, float speed, float sprint, float reloadPhase, float equipBlend, bool switching, bool shot, bool empty = false)
        { Dt = dt; Ads = ads; Speed = speed; Sprint = sprint; ReloadPhase = reloadPhase; EquipBlend = equipBlend; Switching = switching; Shot = shot; Empty = empty; }
    }

    /// <summary>
    /// ADR-145/150: one licensed first-person weapon pack, built from its generated <see cref="LicensedViewDefinition"/>
    /// (the weapon definition's <c>visual.licensedView</c> block). The framing, sight and rail fields are review hooks the
    /// pose sweep and the View Pose Editor edit live; the definition holds the product values.
    /// </summary>
    public sealed class LicensedViewPack
    {
        public LicensedViewDefinition Definition { get; }
        public DefinitionId Weapon => Definition.Weapon;
        public string Resource => Definition.Resource;
        public string Model => Definition.Model;
        public string ClipFolder => Definition.ClipFolder;
        public string CameraBone => Definition.CameraBone;
        public string WeaponBone => Definition.WeaponBone;
        public string MagazineBone => Definition.MagazineBone;
        public string? SpareMagazineBone => Definition.SpareMagazineBone;
        public IReadOnlyList<LicensedSlotTextures> Slots => Definition.Slots;
        /// <summary>Bone names of one arm ("L" or "R") under the pack's arm rig: JUST's sleeves ride these.</summary>
        public LicensedArmBones ArmBones(string side) => LicensedArmBones.For(Definition.ArmRig, side);
        public float UpperArmFrom => Definition.UpperArmFrom;
        public bool HidesTriggerArmAtAds => Definition.HidesTriggerArmAtAds;
        public bool HasRun => Definition.Clips[(int)LicensedClipRole.Run] != null;
        /// <summary>ADR-149: a second hip fire clip played on every other shot (the knife alternates two cuts).</summary>
        public string? AlternateFire => Definition.AlternateFire;
        /// <summary>ADR-149: a pack with no sights (the knife) keeps its hold when aiming: no ADS blend or sight correction.</summary>
        public bool Aims => Definition.Aims;
        public bool HasSight => Definition.Aims;
        /// <summary>ADR-150: eye relief through a mounted collimator or scope (the dot housing a hand's width ahead of the eye).</summary>
        public const float MountedSightEyeRelief = .14f;
        /// <summary>
        /// ADR-150: a box (weapon bone frame, metres) of fixed iron sights that fold away while a mounted sight shows:
        /// triangles wholly inside it are not drawn (the M4's rear aperture would otherwise stand in the collimator window).
        /// </summary>
        public Bounds? FoldedWithMountedSight { get; }

        public Vector3 HipOffset { get; set; }
        public Vector3 HipEulerDegrees { get; set; }
        public float ViewModelFieldOfView { get; set; }
        /// <summary>Camera-local shift blended in while a reload or equip clip plays (a pack framed closer than its own eye,
        /// whose reload lifts the gun to the face, would otherwise reach the lens).</summary>
        public Vector3 ActionOffset { get; set; }
        /// <summary>ADR-150: view-frame shift (metres; x right, y up, z forward) of the drawn support arm at full ADS, so its hand clears the sights.</summary>
        public Vector3 SupportOffsetAtAds { get; set; }
        /// <summary>
        /// ADR-150: eye relief at full ADS through the gun's irons: the distance (metres) from the eye to the authored rear
        /// sight point along the view.
        /// </summary>
        public float EyeRelief { get; set; }
        /// <summary>
        /// ADR-150: the gun's own iron sight line (rear notch or aperture centre, front post tip) in the weapon bone's frame:
        /// bone rotation, metres at the pack's import scale. ADS lays rear-to-front along the view with the rear point on the
        /// camera ray.
        /// </summary>
        public Vector3 SightRear { get; set; }
        public Vector3 SightFront { get; set; }
        /// <summary>
        /// ADR-150: the point (weapon bone frame, metres) that takes the procedural rail's centre top, so the same packaged
        /// ADR-107 collimator and scopes mount on the licensed gun. Null: the gun always aims through its irons.
        /// </summary>
        public Vector3? Rail { get; set; }

        public LicensedViewPack(LicensedViewDefinition definition)
        {
            Definition = definition ?? throw new ArgumentNullException(nameof(definition));
            if (definition.Gun is LicensedGunMount gun)
            {
                var o = gun.Origin; var r = gun.RotationDegrees;
                BoneFromWeapon = (Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(r.X, r.Y, r.Z), Vector3.one * gun.Scale)
                    * Matrix4x4.Translate(new Vector3(-o.X, -o.Y, -o.Z))).inverse;
            }
            if (definition.FoldMin.HasValue && definition.FoldMax.HasValue)
            {
                // A held gun's fold box is in its weapon space: the bone-frame box bounds its eight corners.
                var low = V(definition.FoldMin.Value); var high = V(definition.FoldMax.Value);
                var box = new Bounds(BoneFromWeapon.MultiplyPoint3x4(low), Vector3.zero);
                for (int c = 1; c < 8; c++)
                    box.Encapsulate(BoneFromWeapon.MultiplyPoint3x4(new Vector3((c & 1) != 0 ? high.x : low.x, (c & 2) != 0 ? high.y : low.y, (c & 4) != 0 ? high.z : low.z)));
                FoldedWithMountedSight = box;
            }
            ResetFraming();
        }

        /// <summary>
        /// ADR-153: a held licensed gun's weapon space (metres) to the pack's weapon-bone frame (bone rotation, metres);
        /// identity for a pack drawing its own gun, whose sight, rail and fold box are given in the bone frame already.
        /// </summary>
        public Matrix4x4 BoneFromWeapon { get; } = Matrix4x4.identity;

        private static Vector3 V(Float3 f) => new Vector3(f.X, f.Y, f.Z);

        /// <summary>Back to the definition's values (the sweep and the editor change the live ones).</summary>
        public void ResetFraming()
        {
            var d = Definition;
            HipOffset = V(d.HipOffset); HipEulerDegrees = V(d.HipEulerDegrees); ViewModelFieldOfView = d.ModelFovDegrees;
            ActionOffset = V(d.ActionOffset); SupportOffsetAtAds = V(d.SupportOffsetAtAds);
            EyeRelief = d.Sight?.EyeReliefMeters ?? 0f;
            SightRear = d.Sight.HasValue ? BoneFromWeapon.MultiplyPoint3x4(V(d.Sight.Value.Rear)) : Vector3.zero;
            SightFront = d.Sight.HasValue ? BoneFromWeapon.MultiplyPoint3x4(V(d.Sight.Value.Front)) : Vector3.zero;
            Rail = d.Rail.HasValue ? BoneFromWeapon.MultiplyPoint3x4(V(d.Rail.Value)) : (Vector3?)null;
        }

        /// <summary>The role that plays when <paramref name="role"/> has no clip.</summary>
        public static LicensedClipRole Fallback(LicensedClipRole role) => LicensedViewDefinition.Fallback(role);
        public string ClipFor(LicensedClipRole role) => Definition.ClipFor(role);

        /// <summary>One adapter per generated definition (Content/Weapons/*.weapon.json, visual.licensedView).</summary>
        public static readonly LicensedViewPack[] All = LicensedViewDefinitions.All.Select(d => new LicensedViewPack(d)).ToArray();
        public static LicensedViewPack? For(DefinitionId weapon) => All.FirstOrDefault(p => p.Weapon.Equals(weapon));
    }

    /// <summary>
    /// ADR-150: an ADR-107 mounted sight for a licensed gun: its packaged mesh and palette, the procedural rail's centre
    /// top and the sight's eye point (both in the procedural gun's weapon space, metres). <see cref="Key"/> names the
    /// mesh, so the view rebuilds its aim only when the sight changes.
    /// </summary>
    public readonly struct LicensedMountedSight
    {
        public readonly string Key;
        public readonly Mesh Mesh;
        public readonly Material[] Materials;
        public readonly Vector3 Rail, Eye;
        public LicensedMountedSight(string key, Mesh mesh, Material[] materials, Vector3 rail, Vector3 eye)
        { Key = key; Mesh = mesh; Materials = materials; Rail = rail; Eye = eye; }
    }

    /// <summary>
    /// ADR-145/147: a licensed first-person weapon pack playing its own authored clips from the game's state, with JUST's
    /// glove-and-sleeve arms riding the pack's arm bones. Cosmetic and camera-local: it never moves the camera or the aim.
    /// <list type="bullet">
    /// <item>Clips mix through a Playables graph evaluated by hand: idle, walk and run by speed; hip or aimed by the ADS
    /// blend; reload (or the empty reload) and equip at the game's own progress (time-scaled to the authoritative window);
    /// a fire clip restarted on each local shot. Roles a pack lacks play their fallback.</item>
    /// <item>The pack's camera bone is locked to the game camera every frame, so the authored camera motion turns into gun
    /// motion against a steady eye. At ADS the authored sight line (irons, or a mounted ADR-107 sight on the rail) is laid
    /// along the view with its rear point on the camera ray (ADR-150).</item>
    /// <item>The game's cosmetic layers (look lag, wall lowering, landing, recoil spring) are applied on top as a
    /// camera-local transform of the whole rig.</item>
    /// </list>
    /// </summary>
    public sealed class LicensedViewModel : IDisposable
    {
        public static bool Supports(DefinitionId weapon) => LicensedViewPack.For(weapon) != null;
        /// <summary>Share of the game's wall lowering a licensed view model takes back out at rest (ADR-147).</summary>
        public const float WallLoweringRemoved = .5f;

        public LicensedViewPack Pack { get; }
        public LicensedWeaponRig Rig { get; }
        public FirstPersonSkinFollower Arms { get; }
        /// <summary>Every drawn renderer: the gun and both skin arms (fixed after construction; no per-frame allocation).</summary>
        public IReadOnlyList<Renderer> Renderers => renderers;
        private readonly List<Renderer> renderers = new List<Renderer>();
        private readonly Transform holder;
        private PlayableGraph graph;
        private AnimationMixerPlayable mixer;
        /// <summary>Per role: its playable input (shared when roles fall back to the same clip).</summary>
        private readonly int[] input = new int[(int)LicensedClipRole.Count];
        private readonly AnimationClipPlayable[] playables;
        private readonly float[] lengths, weights;
        private readonly bool[] loops;
        private readonly Quaternion viewToBone;
        private readonly Transform weaponBone;
        private readonly Vector3 muzzleLocal;
        /// <summary>Eye-space correction that puts the aimed clip's sight line on the camera ray (applied by the ADS blend).</summary>
        private Quaternion adsRotation = Quaternion.identity;
        private Vector3 adsOffset;
        public float AdsCorrectionDegrees => Quaternion.Angle(Quaternion.identity, adsRotation);
        public Vector3 AdsCorrectionOffset => adsOffset;
        /// <summary>ADR-150: weapon-bone local space to the eye's frame in the aimed clip (where the correction is measured).</summary>
        private Matrix4x4 aimEyeFromBone;
        /// <summary>
        /// ADR-150: that matrix sampled over the aimed clip's loop. The clip's breathing sway moved the sights a few millimetres
        /// off the view axis at rest; the correction now follows the sampled pose at the clip's current time.
        /// </summary>
        private readonly Matrix4x4[] aimSway = new Matrix4x4[AimSwaySamples];
        private const int AimSwaySamples = 64;
        /// <summary>ADR-150: the irons' rear point and rear-to-front direction, weapon-bone local.</summary>
        private Vector3 ironsRear, ironsDirection;
        /// <summary>ADR-150: the mounted sight's frame (procedural weapon space, world metres) on the licensed rail, or null.</summary>
        private readonly Transform? mount;
        private readonly MeshFilter? mountFilter;
        private Vector3 railLocal;
        private string? mountedKey;
        private LicensedMountedSight? lastSight;
        private Vector3 mountUp;
        /// <summary>ADR-150: renderers whose fixed irons fold while a mounted sight shows: their full and folded meshes.</summary>
        private readonly List<(Renderer renderer, Mesh full, Mesh folded)> folding = new List<(Renderer, Mesh, Mesh)>();
        /// <summary>ADR-150: the mounted sight's renderer (drawn only while a mounted sight shows), or null without a rail.</summary>
        public MeshRenderer? MountRenderer { get; }
        /// <summary>ADR-150: the sight the view now aims through, weapon-bone local: its rear point and direction.</summary>
        public Vector3 AimRearLocal { get; private set; }
        public Vector3 AimDirectionLocal { get; private set; }
        /// <summary>ADR-150: depth of the aimed rear point after the turn (the eye relief takes it to the pack's distance).</summary>
        private float aimRearDepth;
        private bool aimThroughMount;
        /// <summary>ADR-150: the spare magazine's renderers (parked behind the gun in the pack), drawn only during a reload.</summary>
        private readonly Renderer[] spareMagazine = Array.Empty<Renderer>();
        /// <summary>ADR-150: the drawn arm (0: the rig's .R arm, 1: its .L arm) whose hand holds the gun furthest forward.</summary>
        public int SupportSide { get; }
        public bool SpareMagazineDrawn => spareMagazine.Length > 0 && !spareMagazine[0].forceRenderingOff;
        private float loopTime, fireTime = 99f, actionWeight;
        private bool fireAimed;
        private uint shots;
        private readonly int alternateFire;

        public LicensedViewModel(LicensedViewPack pack, Transform camera, GameObject armsPrefab, Action<UnityEngine.Object> own)
        {
            Pack = pack;
            holder = new GameObject("Licensed view model " + pack.Weapon).transform;
            holder.SetParent(camera, false);
            Rig = LicensedWeaponRig.Load(pack.Resource, pack.Model, holder, own, pack.Slots, pack.CameraBone, pack.ClipFolder);
            foreach (var clip in pack.Definition.Clips.Append(pack.AlternateFire))
            {
                if (clip != null && !Rig.Clips.ContainsKey(clip)) throw new InvalidOperationException("ADR-145: " + pack.Weapon + " clip missing: " + clip);
            }
            // The graph is built first: measurements pose the rig through it, which works in players as well as the
            // editor (AnimationClip.SampleAnimation does not pose these clips at runtime).
            graph = PlayableGraph.Create("ADR-145 " + pack.Weapon);
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            // Unity's fake null defeats "??" on components.
            var animator = Rig.Root.GetComponent<Animator>();
            if (animator == null) animator = Rig.Root.AddComponent<Animator>();
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var output = AnimationPlayableOutput.Create(graph, "fp", animator);
            var distinct = new List<string>();
            for (int role = 0; role < (int)LicensedClipRole.Count; role++)
            {
                string clip = pack.ClipFor((LicensedClipRole)role);
                int index = distinct.IndexOf(clip);
                if (index < 0) { index = distinct.Count; distinct.Add(clip); }
                input[role] = index;
            }
            alternateFire = -1;
            if (pack.AlternateFire != null)
            {
                alternateFire = distinct.IndexOf(pack.AlternateFire);
                if (alternateFire < 0) { alternateFire = distinct.Count; distinct.Add(pack.AlternateFire); }
            }
            mixer = AnimationMixerPlayable.Create(graph, distinct.Count);
            playables = new AnimationClipPlayable[distinct.Count];
            lengths = new float[distinct.Count];
            weights = new float[distinct.Count];
            loops = new bool[distinct.Count];
            for (int i = 0; i < distinct.Count; i++)
            {
                var clip = Rig.Clips[distinct[i]];
                playables[i] = AnimationClipPlayable.Create(graph, clip);
                playables[i].SetApplyFootIK(false);
                playables[i].Pause();
                lengths[i] = Mathf.Max(clip.length, 1e-3f);
                graph.Connect(playables[i], 0, mixer, i);
            }
            foreach (var held in new[] { LicensedClipRole.Idle, LicensedClipRole.Walk, LicensedClipRole.Run, LicensedClipRole.IdleAim, LicensedClipRole.WalkAim })
                loops[input[(int)held]] = true;
            output.SetSourcePlayable(mixer);

            PoseAt(LicensedClipRole.Idle);
            if (pack.Definition.Gun is LicensedGunMount gun)
            {
                // ADR-153: the pack's own gun is not drawn (no slots); its hands hold the weapon's licensed static model.
                var model = LicensedProps.ForMeshKey(gun.MeshKey) ?? throw new InvalidOperationException("ADR-153: " + pack.Weapon + " holds " + gun.MeshKey + ", which has no licensed model.");
                Rig.AttachGun(LicensedPropMesh.Load(model, own), gun, pack.WeaponBone, pack.MagazineBone, pack.SpareMagazineBone);
            }
            var root = Rig.Root.transform;
            var cameraBone = Rig.CameraBone ?? throw new InvalidOperationException("ADR-145: " + pack.Weapon + " has no camera bone " + pack.CameraBone);
            // The pack's character faces its root +Z; the camera bone's view in its own frame, measured at rest.
            viewToBone = Quaternion.Inverse(cameraBone.rotation) * Quaternion.LookRotation(root.forward, root.up);
            weaponBone = Rig.Bone(pack.WeaponBone) ?? throw new InvalidOperationException("ADR-145: " + pack.Weapon + " has no weapon bone " + pack.WeaponBone);
            muzzleLocal = MeasureMuzzle(root.forward);
            if (pack.SpareMagazineBone != null)
            {
                var spare = Rig.Bone(pack.SpareMagazineBone) ?? throw new InvalidOperationException("ADR-150: " + pack.Weapon + " has no spare magazine joint " + pack.SpareMagazineBone);
                spareMagazine = Rig.Renderers.Where(r => r.transform.IsChildOf(spare)).ToArray();
                if (spareMagazine.Length == 0) throw new InvalidOperationException("ADR-150: " + pack.Weapon + " draws nothing under " + pack.SpareMagazineBone);
                foreach (var r in spareMagazine) r.forceRenderingOff = true;
            }
            // ADS (ADR-150): the pack's camera bone is not on the sight line. In the aimed clip (or the idle when there is
            // none) the authored sight line is taken into the eye's frame; the turn and shift that lay it along the view
            // with its rear point on the camera ray are applied by the ADS blend.
            int aim = input[(int)LicensedClipRole.IdleAim];
            for (int k = AimSwaySamples - 1; k >= 0; k--)
            {
                // Last sample first: the pose left behind is the clip's start, where the mount is laid out.
                PoseAt(LicensedClipRole.IdleAim, lengths[aim] * k / AimSwaySamples);
                var eye = Quaternion.Inverse(cameraBone.rotation * viewToBone);
                aimSway[k] = Matrix4x4.Rotate(eye) * Matrix4x4.Translate(-cameraBone.position) * weaponBone.localToWorldMatrix;
            }
            aimEyeFromBone = aimSway[0];
            if (pack.Aims)
            {
                if (!pack.HasSight) throw new InvalidOperationException("ADR-150: " + pack.Weapon + " aims but has no authored sight line.");
                ironsRear = BoneLocal(pack.SightRear);
                ironsDirection = BoneLocal(pack.SightFront) - ironsRear;
                AimAlong(ironsRear, ironsDirection);
                if (pack.Rail is Vector3 rail)
                {
                    // The mount's frame is the procedural gun's weapon space at world scale: forward along the sight line,
                    // up as the eye's up in the aimed clip.
                    mountUp = weaponBone.InverseTransformDirection(cameraBone.rotation * viewToBone * Vector3.up);
                    railLocal = BoneLocal(rail);
                    mount = new GameObject("ADR-150 sight mount").transform;
                    mount.SetParent(weaponBone, false);
                    mount.localRotation = Quaternion.LookRotation(ironsDirection, Vector3.ProjectOnPlane(mountUp, ironsDirection));
                    mount.localScale = Vector3.one / weaponBone.lossyScale.x;
                    var sight = new GameObject("Mounted sight");
                    sight.transform.SetParent(mount, false);
                    mountFilter = sight.AddComponent<MeshFilter>();
                    MountRenderer = sight.AddComponent<MeshRenderer>();
                    MountRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    MountRenderer.enabled = false;
                    if (pack.FoldedWithMountedSight is Bounds fold) BuildFolded(fold, own);
                }
            }
            // The support arm is the one whose hand sits further along the gun in the aimed clip (packs name it either side).
            PoseAt(LicensedClipRole.IdleAim);
            float Reach(string side) => Vector3.Dot(weaponBone.InverseTransformPoint(Rig.Bone(pack.ArmBones(side).Hand)!.position), ironsDirection.sqrMagnitude > 0f ? ironsDirection.normalized : Vector3.forward);
            SupportSide = Reach("L") >= Reach("R") ? 1 : 0;
            PoseAt(LicensedClipRole.Idle);
            Arms = new FirstPersonSkinFollower(armsPrefab, holder, root, new[] { DriverArm("R"), DriverArm("L") }, own, null, pack.UpperArmFrom);
            PoseAt(LicensedClipRole.Idle);
            renderers.AddRange(Rig.Renderers);
            renderers.AddRange(Arms.Renderers[0]);
            renderers.AddRange(Arms.Renderers[1]);
        }

        /// <summary>Poses the rig at the start of one role's clip through the graph (measurements; any rig pose).</summary>
        private void PoseAt(LicensedClipRole role, float time = 0f)
        {
            int index = input[(int)role];
            for (int i = 0; i < playables.Length; i++) mixer.SetInputWeight(i, i == index ? 1f : 0f);
            playables[index].SetTime(time);
            graph.Evaluate(0f);
        }

        private FirstPersonSkinFollower.Arm DriverArm(string s)
        {
            Transform B(string name) => Rig.Bone(name) ?? throw new InvalidOperationException("ADR-145: " + Pack.Weapon + " bone missing: " + name);
            var bones = Pack.ArmBones(s);
            return new FirstPersonSkinFollower.Arm(B(bones.Upper), B(bones.Lower), B(bones.Hand), bones.Digits.Select(d => d.Select(B).ToArray()).ToArray());
        }

        /// <summary>A point given in metres in the weapon bone's frame (bone rotation), in the bone's local units.</summary>
        private Vector3 BoneLocal(Vector3 metres) => weaponBone.InverseTransformPoint(weaponBone.position + weaponBone.rotation * metres);

        /// <summary>
        /// ADR-150 editor hook: re-reads the pack's sight line and rail (the View Pose Editor moves them live) and aims again
        /// through the irons or the sight now mounted.
        /// </summary>
        public void RetuneSight()
        {
            if (!Pack.Aims) return;
            ironsRear = BoneLocal(Pack.SightRear);
            ironsDirection = BoneLocal(Pack.SightFront) - ironsRear;
            if (mount != null && Pack.Rail is Vector3 rail)
            {
                railLocal = BoneLocal(rail);
                mount.localRotation = Quaternion.LookRotation(ironsDirection, Vector3.ProjectOnPlane(mountUp, ironsDirection));
            }
            mountedKey = "(retune)"; // never a mesh key: the next call always applies
            SetMountedSight(lastSight);
        }

        /// <summary>ADR-150: records the turn and shift that lay a sight line (weapon-bone local) along the aimed view.</summary>
        private void AimAlong(Vector3 rearLocal, Vector3 directionLocal)
        {
            AimRearLocal = rearLocal; AimDirectionLocal = directionLocal;
            Correct();
        }

        /// <summary>
        /// ADR-150: lays the aimed sight line along the view for the aimed clip's pose at <paramref name="time"/>, standing
        /// still; walking keeps the clip's start (its bob stays visible while moving aimed).
        /// </summary>
        private void FollowAimSway(float time, float walk)
        {
            float phase = Mathf.Repeat(time, lengths[input[(int)LicensedClipRole.IdleAim]]) / lengths[input[(int)LicensedClipRole.IdleAim]] * AimSwaySamples;
            int k = Mathf.FloorToInt(phase) % AimSwaySamples;
            var swaying = Lerp(aimSway[k], aimSway[(k + 1) % AimSwaySamples], phase - Mathf.Floor(phase));
            aimEyeFromBone = Lerp(swaying, aimSway[0], walk);
            Correct();
        }

        /// <summary>Entry-wise blend of two nearby rigid transforms (adjacent samples differ by a tiny turn).</summary>
        private static Matrix4x4 Lerp(Matrix4x4 a, Matrix4x4 b, float t)
        {
            var m = new Matrix4x4();
            for (int i = 0; i < 16; i++) m[i] = a[i] + (b[i] - a[i]) * t;
            return m;
        }

        private void Correct()
        {
            var rearLocal = AimRearLocal; var directionLocal = AimDirectionLocal;
            var rearEye = aimEyeFromBone.MultiplyPoint3x4(rearLocal);
            var directionEye = aimEyeFromBone.MultiplyVector(directionLocal).normalized;
            adsRotation = Quaternion.FromToRotation(directionEye, Vector3.forward);
            var turned = adsRotation * rearEye;
            adsOffset = new Vector3(-turned.x, -turned.y, 0f);
            aimRearDepth = turned.z;
        }

        /// <summary>
        /// ADR-150: draws an ADR-107 mounted sight on the licensed rail and aims through it, or (null) hides it and aims
        /// through the gun's own irons. <paramref name="sight"/> is in the procedural gun's weapon space, whose rail centre
        /// top lands on the pack's rail point. A pack with no rail keeps its irons.
        /// </summary>
        public void SetMountedSight(in LicensedMountedSight? sight)
        {
            if (!Pack.Aims) return;
            lastSight = sight;
            string? key = mount != null && sight.HasValue ? sight.Value.Key : null;
            if (key == mountedKey) return;
            mountedKey = key;
            if (key == null || mount == null)
            {
                if (MountRenderer != null) MountRenderer.enabled = false;
                aimThroughMount = false;
                Fold(false);
                AimAlong(ironsRear, ironsDirection);
                return;
            }
            var s = sight!.Value;
            float scale = mount.localScale.x;
            mount.localPosition = railLocal - mount.localRotation * (s.Rail * scale);
            mountFilter!.sharedMesh = s.Mesh;
            MountRenderer!.sharedMaterials = s.Materials;
            MountRenderer.enabled = true;
            aimThroughMount = true;
            Fold(true);
            AimAlong(mount.localPosition + mount.localRotation * (s.Eye * scale), ironsDirection);
        }

        /// <summary>ADR-150: per gun renderer, a mesh copy without the triangles wholly inside <paramref name="box"/>.</summary>
        private void BuildFolded(Bounds box, Action<UnityEngine.Object> own)
        {
            foreach (var r in Rig.Renderers)
            {
                Mesh? mesh = r is SkinnedMeshRenderer skinned ? skinned.sharedMesh : r.GetComponent<MeshFilter>()?.sharedMesh;
                if (mesh == null) continue;
                Vector3[] world;
                if (r is SkinnedMeshRenderer s)
                {
                    var baked = new Mesh(); s.BakeMesh(baked, false);
                    world = baked.vertices.Select(v => r.transform.position + r.transform.rotation * v).ToArray();
                    UnityEngine.Object.DestroyImmediate(baked);
                }
                else world = mesh.vertices.Select(r.transform.TransformPoint).ToArray();
                var inside = world.Select(w => box.Contains(Quaternion.Inverse(weaponBone.rotation) * (w - weaponBone.position))).ToArray();
                if (!inside.Any(i => i)) continue;
                var folded = UnityEngine.Object.Instantiate(mesh);
                folded.name = mesh.name + " (ADR-150 irons folded)";
                for (int sub = 0; sub < mesh.subMeshCount; sub++)
                {
                    var triangles = mesh.GetTriangles(sub);
                    var kept = new List<int>(triangles.Length);
                    for (int t = 0; t < triangles.Length; t += 3)
                        if (!(inside[triangles[t]] && inside[triangles[t + 1]] && inside[triangles[t + 2]]))
                        { kept.Add(triangles[t]); kept.Add(triangles[t + 1]); kept.Add(triangles[t + 2]); }
                    folded.SetTriangles(kept, sub, false);
                }
                own(folded);
                folding.Add((r, mesh, folded));
            }
        }

        private void Fold(bool folded)
        {
            foreach (var (renderer, full, fold) in folding)
            {
                var mesh = folded ? fold : full;
                if (renderer is SkinnedMeshRenderer skinned) skinned.sharedMesh = mesh; else renderer.GetComponent<MeshFilter>().sharedMesh = mesh;
            }
        }

        /// <summary>The gun's muzzle in the weapon bone's frame: the centre of its vertices furthest along the bore at rest.</summary>
        private Vector3 MeasureMuzzle(Vector3 bore)
        {
            var points = new List<Vector3>();
            foreach (var r in Rig.Renderers)
            {
                if (r is SkinnedMeshRenderer skinned)
                {
                    var baked = new Mesh();
                    // Unscaled bake: vertices in the renderer's rotated frame, already in world units (FBX scales stay out).
                    skinned.BakeMesh(baked, false);
                    foreach (var v in baked.vertices) points.Add(r.transform.position + r.transform.rotation * v);
                    UnityEngine.Object.DestroyImmediate(baked);
                }
                else if (r.TryGetComponent<MeshFilter>(out var filter) && filter.sharedMesh != null)
                {
                    // Rigid parts parented to the gun's joints (the M4 pack).
                    foreach (var v in filter.sharedMesh.vertices) points.Add(r.transform.TransformPoint(v));
                }
            }
            if (points.Count == 0) throw new InvalidOperationException("ADR-145: " + Pack.Weapon + " gun has no measurable vertices.");
            float far = points.Max(p => Vector3.Dot(p, bore));
            var tip = points.Where(p => Vector3.Dot(p, bore) > far - .01f).ToList();
            var centre = tip.Aggregate(Vector3.zero, (a, p) => a + p) / tip.Count;
            return weaponBone.InverseTransformPoint(centre);
        }

        public Vector3 MuzzleWorld => weaponBone.TransformPoint(muzzleLocal);
        public Transform? MagazineBone => Rig.Bone(Pack.MagazineBone);
        public Transform WeaponBone => weaponBone;

        /// <summary>Plays one frame and places the rig: the camera bone on <paramref name="camera"/>, then the cosmetic
        /// layers (<paramref name="layerOffset"/> metres, <paramref name="layerRotation"/>) in the camera's frame.</summary>
        /// <param name="wallOffset">The wall-lowering part of <paramref name="layerOffset"/>, and <paramref name="wallEuler"/> of the
        /// rotation: taken back out while a reload or equip clip plays, so the action stays in view at a wall.</param>
        public void Step(in LicensedViewInput input, Transform camera, Vector3 layerOffset, Quaternion layerRotation,
            Vector3 wallOffset = default, Vector3 wallEuler = default)
        {
            float dt = Mathf.Max(0f, input.Dt);
            float ads = Pack.Aims ? Mathf.Clamp01(input.Ads) : 0f;
            float walk = Mathf.Clamp01(input.Speed / 3.5f), run = Mathf.Clamp01(input.Sprint) * (1f - ads);
            loopTime += dt;
            if (input.Shot) { fireTime = 0f; fireAimed = ads > .5f; shots++; } else fireTime += dt;
            Array.Clear(weights, 0, weights.Length);
            // Held states: idle and walk at the hip and aimed, run when sprinting.
            Add(LicensedClipRole.Idle, (1f - ads) * (1f - walk) * (1f - run));
            Add(LicensedClipRole.Walk, (1f - ads) * walk * (1f - run));
            Add(LicensedClipRole.Run, run);
            Add(LicensedClipRole.IdleAim, ads * (1f - walk));
            Add(LicensedClipRole.WalkAim, ads * walk);
            for (int i = 0; i < playables.Length; i++) if (loops[i]) Set(i, loopTime);
            // Actions override the held states: equip, then reload, then the fire one-shot.
            float target = 0f; int action = -1; float actionTime = 0f;
            int equip = this.input[(int)LicensedClipRole.Equip], fire = this.input[(int)(fireAimed ? LicensedClipRole.AimFire : LicensedClipRole.Fire)];
            // Every other hip shot plays the alternate clip (the first shot plays the main one).
            if (alternateFire >= 0 && !fireAimed && (shots & 1u) == 0u && shots > 0u) fire = alternateFire;
            int reload = this.input[(int)(input.Empty ? LicensedClipRole.ReloadEmpty : LicensedClipRole.Reload)];
            if (input.Switching) { action = equip; actionTime = Mathf.Clamp01(input.EquipBlend) * lengths[equip]; target = 1f; }
            else if (input.ReloadPhase >= 0f) { action = reload; actionTime = Mathf.Clamp01(input.ReloadPhase) * lengths[reload]; target = 1f; }
            else if (fireTime < lengths[fire]) { action = fire; actionTime = fireTime; target = 1f; }
            actionWeight = target > actionWeight ? Mathf.MoveTowards(actionWeight, target, dt / .06f) : Mathf.MoveTowards(actionWeight, target, dt / .15f);
            if (action >= 0)
            {
                Set(action, actionTime);
                for (int i = 0; i < weights.Length; i++) weights[i] *= 1f - actionWeight;
                weights[action] += actionWeight;
            }
            for (int i = 0; i < weights.Length; i++) mixer.SetInputWeight(i, weights[i]);
            // The wall lowering was tuned for the procedural guns. A licensed gun sits lower and magnified, so it keeps
            // half of it (the full drop takes it off the screen), and none while its hands are busy (reload, equip).
            bool handsBusy = action == equip || action == reload;
            bool spareShown = action == reload && actionWeight > 0f;
            foreach (var r in spareMagazine) r.forceRenderingOff = !spareShown;
            float wallRemoved = Mathf.Max(WallLoweringRemoved, handsBusy ? actionWeight : 0f);
            layerOffset -= wallOffset * wallRemoved;
            layerRotation *= Quaternion.Euler(-wallEuler * wallRemoved);
            graph.Evaluate(0f);
            // Lock the pack's camera bone to the game camera, then apply the cosmetic layers in the camera frame.
            var root = Rig.Root.transform;
            var cameraBone = Rig.CameraBone!;
            var boneRelative = Quaternion.Inverse(root.rotation) * cameraBone.rotation;
            var bonePosition = root.InverseTransformPoint(cameraBone.position);
            float hip = 1f - ads;
            // ADR-150: the aimed rear sight point sits on the camera ray at the eye relief, through the clip's sway.
            if (Pack.Aims && ads > 0f) FollowAimSway(loopTime, walk);
            var aimed = adsOffset;
            if (Pack.Aims) aimed.z = (aimThroughMount ? LicensedViewPack.MountedSightEyeRelief : Pack.EyeRelief) - aimRearDepth;
            layerOffset += Pack.HipOffset * hip + aimed * ads + Pack.ActionOffset * (handsBusy ? actionWeight : 0f);
            layerRotation *= Quaternion.Euler(Pack.HipEulerDegrees * hip) * Quaternion.Slerp(Quaternion.identity, adsRotation, ads);
            var view = camera.rotation * layerRotation;
            var rootRotation = view * Quaternion.Inverse(viewToBone) * Quaternion.Inverse(boneRelative);
            root.rotation = rootRotation;
            root.position = camera.position + camera.rotation * layerOffset - rootRotation * Vector3.Scale(bonePosition, root.lossyScale);
            // ADR-150: a clip whose support hand wraps over the handguard would cover the front post; at ADS the drawn arm
            // shifts by the pack's offset (the arm skin moves as one piece; the pack's own bones are untouched).
            Arms.SetOffset(SupportSide, camera.rotation * (Pack.SupportOffsetAtAds * ads));
            Arms.SyncAll();
            Arms.SetVisible(0, !(Pack.HidesTriggerArmAtAds && ads > .6f));
        }

        private void Add(LicensedClipRole role, float weight) => weights[input[(int)role]] += weight;

        private void Set(int index, float time)
        {
            float length = lengths[index];
            float t = loops[index] ? Mathf.Repeat(time, length) : Mathf.Clamp(time, 0f, length - 1e-3f);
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
