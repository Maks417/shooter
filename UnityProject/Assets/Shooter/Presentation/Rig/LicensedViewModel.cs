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
        public readonly bool Shot, Switching, Empty;
        public LicensedViewInput(float dt, float ads, float speed, float sprint, float reloadPhase, float equipBlend, bool switching, bool shot, bool empty = false)
        { Dt = dt; Ads = ads; Speed = speed; Sprint = sprint; ReloadPhase = reloadPhase; EquipBlend = equipBlend; Switching = switching; Shot = shot; Empty = empty; }
    }

    /// <summary>Clip roles a licensed pack can fill; a missing role plays its fallback (see <see cref="LicensedViewPack"/>).</summary>
    public enum LicensedClipRole { Idle, Walk, Run, IdleAim, WalkAim, Fire, AimFire, Reload, ReloadEmpty, Equip, Count }

    /// <summary>
    /// ADR-145/147: one licensed first-person weapon pack: where it lives, which clip fills each role, its bone names,
    /// material textures and framing. The framing fields are review hooks (the pose sweep edits them); the product values
    /// are the initial ones.
    /// </summary>
    public sealed class LicensedViewPack
    {
        public DefinitionId Weapon { get; }
        public string Resource { get; }
        public string Model { get; }
        public string ClipFolder { get; }
        public string CameraBone { get; }
        public string WeaponBone { get; }
        public string MagazineBone { get; }
        public IReadOnlyDictionary<string, LicensedWeaponRig.SlotTextures>? Slots { get; }
        public string?[] Clips { get; }
        /// <summary>Bone names of one arm ("L" or "R"): upper arm, forearm, hand, then three joints per digit (thumb … little).</summary>
        public Func<string, (string upper, string lower, string hand, string[][] digits)> ArmBones { get; }
        public Vector3 HipOffset { get; set; }
        public Vector3 HipEulerDegrees { get; set; }
        public float ViewModelFieldOfView { get; set; }
        /// <summary>Camera-local shift added at full ADS (eye relief: a pack whose aimed pose sits the stock at the lens).</summary>
        public Vector3 AdsOffset { get; set; }
        public float UpperArmFrom { get; }
        public readonly Vector3 DefaultHipOffset, DefaultHipEulerDegrees;
        public readonly float DefaultViewModelFieldOfView;
        public Vector3 DefaultAdsOffset { get; private set; }
        /// <summary>Camera-local shift blended in while a reload or equip clip plays (a pack framed closer than its own eye,
        /// whose reload lifts the gun to the face, would otherwise reach the lens).</summary>
        public Vector3 ActionOffset { get; set; }
        public Vector3 DefaultActionOffset { get; private set; }
        /// <summary>
        /// The trigger arm is hidden once aiming passes 60 %: in this pack's cheek weld the forearm runs under the stock a
        /// few centimetres below the eye, where the licensed sleeve (bulkier than the pack's own arm) would reach the lens.
        /// </summary>
        public bool HidesTriggerArmAtAds { get; private set; }
        public LicensedViewPack HidingTriggerArmAtAds() { HidesTriggerArmAtAds = true; return this; }
        public bool HasRun => Clips[(int)LicensedClipRole.Run] != null;
        /// <summary>ADR-149: a second hip fire clip played on every other shot (the knife alternates two cuts).</summary>
        public string? AlternateFire { get; private set; }
        public LicensedViewPack WithAlternateFire(string clip) { AlternateFire = clip; return this; }
        /// <summary>ADR-149: a pack with no sights (the knife) keeps its hold when aiming: no ADS blend or sight correction.</summary>
        public bool Aims { get; private set; } = true;
        public LicensedViewPack WithoutAds() { Aims = false; return this; }

        public LicensedViewPack(DefinitionId weapon, string resource, string model, string clipFolder, string cameraBone, string weaponBone, string magazineBone,
            IReadOnlyDictionary<string, LicensedWeaponRig.SlotTextures>? slots, string?[] clips,
            Func<string, (string, string, string, string[][])> armBones, Vector3 hipOffset, Vector3 hipEuler, float viewModelFov, float upperArmFrom)
        {
            if (clips.Length != (int)LicensedClipRole.Count || clips[(int)LicensedClipRole.Idle] == null || clips[(int)LicensedClipRole.Fire] == null
                || clips[(int)LicensedClipRole.Reload] == null || clips[(int)LicensedClipRole.Equip] == null)
                throw new ArgumentException("A licensed pack needs at least idle, fire, reload and equip clips.");
            Weapon = weapon; Resource = resource; Model = model; ClipFolder = clipFolder; CameraBone = cameraBone; WeaponBone = weaponBone;
            MagazineBone = magazineBone; Slots = slots; Clips = clips; ArmBones = armBones; UpperArmFrom = upperArmFrom;
            HipOffset = DefaultHipOffset = hipOffset; HipEulerDegrees = DefaultHipEulerDegrees = hipEuler;
            ViewModelFieldOfView = DefaultViewModelFieldOfView = viewModelFov;
        }

        public void ResetFraming() { HipOffset = DefaultHipOffset; HipEulerDegrees = DefaultHipEulerDegrees; ViewModelFieldOfView = DefaultViewModelFieldOfView; AdsOffset = DefaultAdsOffset; ActionOffset = DefaultActionOffset; }

        public LicensedViewPack WithAdsOffset(Vector3 offset) { AdsOffset = DefaultAdsOffset = offset; return this; }
        public LicensedViewPack WithActionOffset(Vector3 offset) { ActionOffset = DefaultActionOffset = offset; return this; }

        /// <summary>The role that plays when <paramref name="role"/> has no clip.</summary>
        public static LicensedClipRole Fallback(LicensedClipRole role) => role switch
        {
            LicensedClipRole.Walk => LicensedClipRole.Idle,
            LicensedClipRole.Run => LicensedClipRole.Idle,
            LicensedClipRole.IdleAim => LicensedClipRole.Idle,
            LicensedClipRole.WalkAim => LicensedClipRole.IdleAim,
            LicensedClipRole.AimFire => LicensedClipRole.Fire,
            LicensedClipRole.ReloadEmpty => LicensedClipRole.Reload,
            _ => role,
        };

        public string ClipFor(LicensedClipRole role)
        {
            while (Clips[(int)role] == null) role = Fallback(role);
            return Clips[(int)role]!;
        }

        /// <summary>ADR-145: DuqueCD7's "FPS Character Animation Pack Ak-47" (Rigify, 11 clips).</summary>
        public static readonly LicensedViewPack Ak47 = new LicensedViewPack(new DefinitionId("weapons/ak47"), LicensedWeaponRig.AkPilot,
            "RIG_UE5_Comando", "animations", "Camera", "DEF-Weapon", "Magazine", null,
            new string?[] { "AK_Idle", "AK_Walk", "AK_Run", "AK_Idle_Aim", "AK_Walk_Aim", "AK_Fire", "AK_Aim_Fire", "AK_Reload", null, "AK_Equip" },
            s =>
            {
                string[] Digit(string d) => new[] { $"DEF-{d}.01.{s}", $"DEF-{d}.02.{s}", $"DEF-{d}.03.{s}" };
                return ("DEF-upper_arm." + s, "DEF-forearm." + s, "DEF-hand." + s,
                    new[] { Digit("thumb"), Digit("f_index"), Digit("f_middle"), Digit("f_ring"), Digit("f_pinky") });
            },
            new Vector3(.02f, .05f, -.05f), new Vector3(-3f, -9f, -6f), 62f, .5f);

        /// <summary>ADR-147: BarcodeGames' "M4 – FPS Weapon Animations Pack (v.1)" (Mixamo-style arms, 6 takes in one file).</summary>
        public static readonly LicensedViewPack M4a1 = new LicensedViewPack(new DefinitionId("weapons/m4a1"), LicensedWeaponRig.M4Pilot,
            "M4", "", "FPS_Camera", "Main_j", "Mag1_j",
            new Dictionary<string, LicensedWeaponRig.SlotTextures>(StringComparer.Ordinal)
            {
                ["M4_D"] = new LicensedWeaponRig.SlotTextures("M4_D", "M4_N", null, .55f, .42f),
                ["Bullet5_56x45mm_D"] = new LicensedWeaponRig.SlotTextures("Bullet5.56x45mm_D", "Bullet5.56x45mm_N", null, .8f, .55f),
            },
            new string?[] { "Idle", null, null, null, null, "Fire", null, "Reload", "Reload_Empty", "Draw" },
            s =>
            {
                string side = s == "L" ? "Left" : "Right";
                string[] Digit(string d) => new[] { $"{side}Hand{d}1", $"{side}Hand{d}2", $"{side}Hand{d}3" };
                return (side + "Arm", side + "ForeArm", side + "Hand",
                    new[] { Digit("Thumb"), Digit("Index"), Digit("Middle"), Digit("Ring"), Digit("Pinky") });
            },
            // The pack's idle is a shouldered aim: the hip offset carries the gun low right, ADS adds 6 cm of eye relief,
            // and only the elbow end of the upper arms is drawn (the trigger upper arm passes the eye at the cheek weld).
            new Vector3(.12f, -.05f, .02f), new Vector3(-2f, -10f, -8f), 62f, .85f).WithAdsOffset(new Vector3(0f, 0f, .06f)).HidingTriggerArmAtAds();

        /// <summary>ADR-148: DuqueCD7's "FPS Character Animation Pack Pistol" (the AK pack's Rigify rig, 11 clips) on the G17.</summary>
        public static readonly LicensedViewPack G17 = new LicensedViewPack(new DefinitionId("weapons/g17"), LicensedWeaponRig.PistolPilot,
            "RIG_UE5_Comando", "animations", "DEF-spine.006", "DEF_Cuerpo", "DEF_Cargador",
            new Dictionary<string, LicensedWeaponRig.SlotTextures>(StringComparer.Ordinal)
            {
                ["HIpistol"] = new LicensedWeaponRig.SlotTextures("HIpistolColor", "HIpistolNormal", "HIpistolRoughness"),
            },
            // Its run carries the pistol below the frame (seen in the client recording), so sprinting keeps the procedural carry.
            new string?[] { "Idle", "Walk", null, "Aim_Idle", "Aim_Walk", "Fire", "Aim_Fire", "Reload", null, "Equip" },
            Ak47.ArmBones,
            // No eye bone: its CB-Head is a control parked a metre ahead of the gun, so the head joint (at the neck) stands
            // in. The rig comes 36 cm back toward the eye and sits low right with the slide canted 10 degrees; ADS brings the
            // sights 46 cm closer than the neck, and the reload and draw (which lift the gun to the face) step back out.
            new Vector3(.12f, .06f, -.36f), new Vector3(-8f, -6f, -10f), 56f, .5f)
            .WithAdsOffset(new Vector3(0f, 0f, -.46f)).WithActionOffset(new Vector3(-.06f, -.12f, .42f));

        /// <summary>ADR-149: DJMaesen's "knife Animated" (Cinema 4D arms rig, one take) on the knife.</summary>
        public static readonly LicensedViewPack Knife = new LicensedViewPack(new DefinitionId("weapons/knife"), LicensedWeaponRig.KnifePilot,
            "knife-arms", "", "root", "knife", "knife",
            new Dictionary<string, LicensedWeaponRig.SlotTextures>(StringComparer.Ordinal)
            {
                ["knife"] = new LicensedWeaponRig.SlotTextures("knifeColor", "knifeNormal", "knifeRoughness"),
            },
            // No reload (the knife never reloads; the role needs a clip) and no aimed clips (aiming keeps the hold).
            new string?[] { "Idle", null, null, null, null, "Slash1", null, "Idle", null, "Draw" },
            s =>
            {
                string[] Digit(string d) => new[] { $"{s}_{d}1", $"{s}_{d}2", $"{s}_{d}3" };
                return (s + "_arm", s + "_elbow", s + "_wrist", new[] { Digit("thumb"), Digit("point"), Digit("middle"), Digit("ring"), Digit("pink") });
            },
            // Its root (the eye here) sits at shoulder depth, so the rig drops 10 cm and turns 6 degrees in, and only the elbow
            // end of the upper arms is drawn (the right shoulder would fill the lower right).
            new Vector3(.05f, -.10f, .02f), new Vector3(0f, -6f, -6f), 56f, .8f).WithAlternateFire("Slash3").WithoutAds();

        public static readonly LicensedViewPack[] All = { Ak47, M4a1, G17, Knife };
        public static LicensedViewPack? For(DefinitionId weapon) => All.FirstOrDefault(p => p.Weapon.Equals(weapon));
    }

    /// <summary>
    /// ADR-145/147: a licensed first-person weapon pack playing its own authored clips from the game's state, with JUST's
    /// glove-and-sleeve arms riding the pack's arm bones. Cosmetic and camera-local: it never moves the camera or the aim.
    /// <list type="bullet">
    /// <item>Clips mix through a Playables graph evaluated by hand: idle, walk and run by speed; hip or aimed by the ADS
    /// blend; reload (or the empty reload) and equip at the game's own progress (time-scaled to the authoritative window);
    /// a fire clip restarted on each local shot. Roles a pack lacks play their fallback.</item>
    /// <item>The pack's camera bone is locked to the game camera every frame, so the authored camera motion turns into gun
    /// motion against a steady eye. An ADS correction measured from the gun mesh lays the aimed bore along the view.</item>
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
        private readonly Quaternion adsRotation = Quaternion.identity;
        private readonly Vector3 adsOffset;
        public float AdsCorrectionDegrees => Quaternion.Angle(Quaternion.identity, adsRotation);
        public Vector3 AdsCorrectionOffset => adsOffset;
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
            foreach (var clip in pack.Clips.Append(pack.AlternateFire))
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
            var root = Rig.Root.transform;
            var cameraBone = Rig.CameraBone ?? throw new InvalidOperationException("ADR-145: " + pack.Weapon + " has no camera bone " + pack.CameraBone);
            // The pack's character faces its root +Z; the camera bone's view in its own frame, measured at rest.
            viewToBone = Quaternion.Inverse(cameraBone.rotation) * Quaternion.LookRotation(root.forward, root.up);
            weaponBone = Rig.Bone(pack.WeaponBone) ?? throw new InvalidOperationException("ADR-145: " + pack.Weapon + " has no weapon bone " + pack.WeaponBone);
            muzzleLocal = MeasureMuzzle(root.forward, root.up, out var boreLocal, out var frontSightLocal);
            // ADS: the pack's camera bone is not on the sight line. In the aimed clip (or the idle when there is none), find
            // the bore and the front sight in the eye's frame and record the turn and shift that lay the bore along the view
            // with the post on it.
            PoseAt(LicensedClipRole.IdleAim);
            var eye = Quaternion.Inverse(cameraBone.rotation * viewToBone);
            if (pack.Aims)
            {
                var boreEye = eye * (weaponBone.rotation * boreLocal);
                var frontEye = eye * (weaponBone.TransformPoint(frontSightLocal) - cameraBone.position);
                adsRotation = Quaternion.FromToRotation(boreEye, Vector3.forward);
                var turned = adsRotation * frontEye;
                adsOffset = new Vector3(-turned.x, -turned.y, 0f);
            }
            PoseAt(LicensedClipRole.Idle);
            Arms = new FirstPersonSkinFollower(armsPrefab, holder, root, new[] { DriverArm("R"), DriverArm("L") }, own, null, pack.UpperArmFrom);
            PoseAt(LicensedClipRole.Idle);
            renderers.AddRange(Rig.Renderers);
            renderers.AddRange(Arms.Renderers[0]);
            renderers.AddRange(Arms.Renderers[1]);
        }

        /// <summary>Poses the rig at the start of one role's clip through the graph (measurements; any rig pose).</summary>
        private void PoseAt(LicensedClipRole role)
        {
            int index = input[(int)role];
            for (int i = 0; i < playables.Length; i++) mixer.SetInputWeight(i, i == index ? 1f : 0f);
            playables[index].SetTime(0);
            graph.Evaluate(0f);
        }

        private FirstPersonSkinFollower.Arm DriverArm(string s)
        {
            Transform B(string name) => Rig.Bone(name) ?? throw new InvalidOperationException("ADR-145: " + Pack.Weapon + " bone missing: " + name);
            var (upper, lower, hand, digits) = Pack.ArmBones(s);
            return new FirstPersonSkinFollower.Arm(B(upper), B(lower), B(hand), digits.Select(d => d.Select(B).ToArray()).ToArray());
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
            var front = points.Where(p => Vector3.Dot(p, bore) > far - .15f).OrderByDescending(p => Vector3.Dot(p, up)).First();
            frontSightLocal = weaponBone.InverseTransformPoint(front);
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
            layerOffset += Pack.HipOffset * hip + (adsOffset + Pack.AdsOffset) * ads + Pack.ActionOffset * (handsBusy ? actionWeight : 0f);
            layerRotation *= Quaternion.Euler(Pack.HipEulerDegrees * hip) * Quaternion.Slerp(Quaternion.identity, adsRotation, ads);
            var view = camera.rotation * layerRotation;
            var rootRotation = view * Quaternion.Inverse(viewToBone) * Quaternion.Inverse(boneRelative);
            root.rotation = rootRotation;
            root.position = camera.position + camera.rotation * layerOffset - rootRotation * Vector3.Scale(bonePosition, root.lossyScale);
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
