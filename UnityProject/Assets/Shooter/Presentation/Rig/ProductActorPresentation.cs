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
    /// <summary>
    /// Authority-bound procedural soldiers/weapons for the product client.
    /// Consumes ActiveWeaponSlot and combat Reload/Shot events; never infers reload from ammo drop.
    /// </summary>
    public sealed class ProductActorPresentation : MonoBehaviour
    {
        private const int RightHandJoint = 14;

        private sealed class Avatar
        {
            public EntityId EntityId;
            public int BodyLod = -1;
            public byte Team;
            public bool Corpse;
            public byte WeaponSlot;
            public DefinitionId WeaponDefinition;
            public Transform Root = null!;
            public Transform Weapon = null!;
            public Transform[] Bones = null!;
            public SkinnedMeshRenderer? Body;
            /// <summary>ADR-124 licensed authored body; null when the generated body renders (diagnostics only).</summary>
            public AuthoredSoldierBody? Authored;
            public MeshRenderer WeaponRenderer = null!;
            public MeshFilter WeaponFilter = null!;
            public Transform? MagazinePart;
            public MeshFilter? MagazineFilter;
            public MeshRenderer? MagazineRenderer;
            public Transform? CyclePart;
            public MeshFilter? CycleFilter;
            public MeshRenderer? CycleRenderer;
            /// <summary>ADR-107 sight mounted on the held primary (invalid: none / factory sight).</summary>
            public DefinitionId Sight;
            public Transform? SightPart;
            public MeshFilter? SightFilter;
            public MeshRenderer? SightRenderer;
            public float CycleOpen;
            /// <summary>ADR-111 third-person knife cut / grenade throw overlay clocks (seconds since start; &lt;0 idle).</summary>
            public float MeleeSeconds = -1f;
            public float ThrowSeconds = -1f;
            public uint MeleeSwings;
            public SoldierMotion Motion = null!;
            public Float3 PreviousFeet;
            /// <summary>Cosmetic root blend target; authority feet stay on PreviousFeet / LastFeet.</summary>
            public Float3 DisplayedFeet;
            public double Distance;
            public ushort PreviousHealth = 100;
            public float ReloadPhase = -1f;
            public float DeathPhase = -1f;
            public bool DeathCollapseActive;
            /// <summary>Shadow mode last applied: -1 unknown, 0 cast and draw, 1 shadows only (ADR-132: set on change only).</summary>
            public sbyte ShadowModeApplied = -1;
            public bool HasPrevious;
            /// <summary>ADR-100 travel heading, airborne, landing and slide blends for the cosmetic legs.</summary>
            public readonly ThirdPersonLocomotionBlend Locomotion = new ThirdPersonLocomotionBlend();
            // T062 review metrics (read-only presentation; does not change authority or generator sources).
            public float LastArmBodyClearance;
            public float LastEyeSightLineError;
            public float LastLeftGripError;
            public float LastRightGripError;
            public float LastPlantSlide;
            public float LastStockError;
            public float LastAimPitch;
            public Float3 LastRightEye;
            public Float3 LastWeaponPosition;
            public Float3 LastSightWorld;
            public Float3 LastFeet;
            public bool HasReviewMetrics;
            public GameObject? Contact;
            /// <summary>Frames this soldier was skipped because nothing drew it; the next full pose resets gait contacts.</summary>
            public int CulledFrames;
            /// <summary>ADR-154: frame time of the poses a distant soldier skipped; the next pose advances its clips by it.</summary>
            public float DeferredSeconds;
            /// <summary>A corpse whose collapse and death clip have finished: its last pose is final.</summary>
            public bool Settled;
            /// <summary>Ambient visibility last written to this soldier's property blocks (NaN: never).</summary>
            public float AppliedAmbient = float.NaN;
        }

        private const float AmbientEpsilon = .004f;

        /// <summary>Cosmetic foot support: installed collision boxes first, then the actor's own feet height. A jump,
        /// ledge or map-edge step with no box under the foot must never throw out of Sync (that aborted the local
        /// weapon update and left ADS/scope state stale).</summary>
        private sealed class FallbackGround : ISoldierGround
        {
            public ISoldierGround? Primary;
            public float Height;
            public bool TrySample(float x, float z, out float y)
            {
                if (Primary != null && Primary.TrySample(x, z, out y) && !float.IsNaN(y) && !float.IsInfinity(y)) return true;
                y = Height;
                return true;
            }
        }
        private readonly FallbackGround footGround = new FallbackGround();

        public CollisionSoldierGround? CollisionGround { get; set; }
        public Func<Float3,float>? AmbientVisibility { get; set; }
        private int packagedBindEpoch;
        private Mesh? contactMesh;private Material? contactMaterial;
        private Renderer[] localLitRenderers=Array.Empty<Renderer>();
        private int localLitHierarchyCount = -1;
        private readonly Dictionary<ulong, Avatar> avatars = new Dictionary<ulong, Avatar>();
        private readonly ProductActorBinder binder = new ProductActorBinder();
        private readonly ProductAuthorityActionView actions = new ProductAuthorityActionView();
        private readonly List<ActorLifecycleState> livingScratch = new List<ActorLifecycleState>(16);
        private readonly List<ActorLifecycleState> corpseScratch = new List<ActorLifecycleState>(4);
        private readonly List<EntityId> spawnScratch = new List<EntityId>(16);
        private readonly List<EntityId> despawnScratch = new List<EntityId>(16);
        private readonly List<EntityId> corpseEnsureScratch = new List<EntityId>(4);
        private readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>();
        private Mesh? bodyMesh;
        // ADR-106: every packaged soldier LOD at or coarser than the tier's own, chosen per avatar by camera distance.
        private readonly Mesh?[] bodyLods = new Mesh?[3];
        private int bodyBaseLod;
        /// <summary>Uploaded packaged weapon meshes keyed by visual profile MeshAssetKey (ADR-078).</summary>
        private sealed class WeaponMeshSet
        {
            public Mesh? Held, Local, Magazine, Cycle;
            public Float3 SightSocket;
            public Float3 MuzzleSocket;
            public Float3 SupportSocket;
            public bool HasSupportSocket;
            /// <summary>ADR-129 handguard cylinder (axis point and radius) at the support socket, from the gun's own LOD0 vertices.</summary>
            public Float3 SupportAxis;
            public float SupportRadius = AuthoredHandGrip.DefaultRadius;
            public Float3 TriggerSocket;
            public bool HasTriggerSocket;
            /// <summary>ADR-129 pistol grip from the gun's own vertices: axis point under the receiver, axis up the grip, half width.</summary>
            public Float3 TriggerGripTop, TriggerGripUp = new Float3(0, 1, 0);
            public float TriggerGripRadius = .017f;
            /// <summary>ADR-153: a licensed gun model's rail minus the procedural rail, so packaged ADR-107 sights sit on it.</summary>
            public Vector3 RailOffset;
            /// <summary>ADR-153: the gun is drawn by a licensed model (its sight eye always overrides the recipe's).</summary>
            public bool Licensed;
        }
        private readonly Dictionary<string, WeaponMeshSet> weaponMeshes = new Dictionary<string, WeaponMeshSet>(StringComparer.Ordinal);
        /// <summary>ADR-107 rail-mounted sight meshes by key (<c>sight-&lt;sight&gt;-&lt;kind&gt;</c>): world LOD and arm's-length LOD0.</summary>
        private readonly Dictionary<string, (Mesh held, Mesh local)> sightMeshes = new Dictionary<string, (Mesh held, Mesh local)>(StringComparer.Ordinal);
        private Transform? localSight;
        private MeshFilter? localSightFilter;
        private DefinitionId localVisibleSight;
        private Material[]? team1Palette;
        private Material[]? team2Palette;
        // ADR-124 authored soldier bodies: catalog, per-variant prototypes, restyled materials and gear palettes.
        /// <summary>True for the product: licensed authored bodies. False renders the generated soldier (diagnostics).</summary>
        public bool UseAuthoredBodies { get; set; } = true;

        /// <summary>
        /// Product play only: a living remote soldier whose body is outside the view frustum and whose sun shadow cannot
        /// fall into it skips the full pose (gait solve, semantic bones, clip graph, IK, fingers, gear) and carries its
        /// last pose with its root (ADR-131, ADR-132). A soldier seen only through its shadow is posed every other frame.
        /// A settled corpse is not posed again. Off by default so tests and tools without a rendering camera pose every
        /// avatar every frame.
        /// </summary>
        public bool CullHiddenPoses { get; set; }

        /// <summary>ADR-132: soldiers this close to the camera are always posed (the weapon can reach into view).</summary>
        public const float AlwaysPoseMeters = 4f;
        /// <summary>ADR-132: the longest sun shadow a standing soldier is assumed to cast, measured on flat ground.</summary>
        public const float MaxShadowReachMeters = 14f;
        private readonly Plane[] viewFrustum = new Plane[6];
        private bool viewFrustumReady;
        private Vector3 viewEye;
        private Vector3 shadowReach;
        private bool shadowReachValid;
        private uint poseFrame;
        private readonly List<EntityId> pendingSpawns = new List<EntityId>();
        /// <summary>
        /// ADR-154: main-thread time per frame for building new soldier bodies; the rest wait for the next frame
        /// (at least one is built per frame). 0 builds every pending body at once (tests, menu showcase).
        /// </summary>
        public double SpawnBudgetMilliseconds { get; set; }
        /// <summary>Diagnostics: living soldiers still waiting for their body.</summary>
        public int PendingSpawnCount => pendingSpawns.Count;

        /// <summary>
        /// ADR-154: soldiers in view beyond <see cref="HalfPoseRateMeters"/> are posed every second frame and beyond
        /// <see cref="ThirdPoseRateMeters"/> every third, staggered by entity. A skipped frame still moves the body to
        /// its feet; the next pose advances its clips by the skipped time. Off while the local player aims (a magnified
        /// view brings far soldiers close). Requires <see cref="CullHiddenPoses"/>.
        /// </summary>
        public bool PoseRateByDistance { get; set; }
        public const float HalfPoseRateMeters = 25f;
        public const float ThirdPoseRateMeters = 60f;
        /// <summary>Diagnostics: soldiers in view whose pose was deferred by distance in the last Sync.</summary>
        public int LastDeferredPoseCount { get; private set; }

        /// <summary>Frames between full poses of a living soldier in view at <paramref name="distanceMeters"/> (1: every frame).</summary>
        public static int PoseInterval(float distanceMeters, bool aiming) =>
            aiming || !(distanceMeters > HalfPoseRateMeters) ? 1 : distanceMeters > ThirdPoseRateMeters ? 3 : 2;

        /// <summary>Diagnostics: avatars whose full pose was skipped in the last Sync.</summary>
        public int LastCulledPoseCount { get; private set; }
        /// <summary>Diagnostics: soldiers and corpses that got the full pose in the last Sync.</summary>
        public int LastFullPoseCount { get; private set; }
        private SoldierSkinCatalog? skinCatalog;
        private Shader? surfaceShader;
        private readonly Dictionary<string, AuthoredSoldierBody.Prototype> skinPrototypes = new Dictionary<string, AuthoredSoldierBody.Prototype>(StringComparer.Ordinal);
        /// <summary>Objects the prototypes own; kept for the presentation's lifetime (ADR-133), destroyed in OnDestroy.</summary>
        private readonly List<UnityEngine.Object> prototypeOwned = new List<UnityEngine.Object>();
        private readonly Dictionary<(Material, Texture?), Material> restyledMaterials = new Dictionary<(Material, Texture?), Material>();
        private Material[]? team1Gear, team2Gear, team1Paint, team2Paint;
        // Solid team kit for authored flat-colour packs, whose UVs cannot carry the camo texture: uniform, webbing.
        private Material[]? team1Solid, team2Solid;
        private Material? rifleMetal;
        private Material? riflePolymer;
        private Material[] weaponMaterials = Array.Empty<Material>();
        private readonly Dictionary<Mesh, Material[]> weaponPalettes = new Dictionary<Mesh, Material[]>();
        /// <summary>ADR-152: licensed prop meshes (the RGD-5) and their own imported materials; not a packaged palette.</summary>
        private readonly Dictionary<Mesh, Material[]> licensedPropPalettes = new Dictionary<Mesh, Material[]>();
        /// <summary>ADR-153: licensed optic models baked once per bind, in rail space, by sight definition id.</summary>
        private readonly Dictionary<string, LicensedPropMesh> licensedSightArt = new Dictionary<string, LicensedPropMesh>(StringComparer.Ordinal);
        /// <summary>ADR-150: the packaged mesh key of every uploaded gun mesh (held, local, magazine, cycle), for its skin.</summary>
        private readonly Dictionary<Mesh, string> weaponMeshKeys = new Dictionary<Mesh, string>();
        /// <summary>ADR-150: one material per (skin, palette slot), shared by every mesh that wears the skin.</summary>
        private readonly Dictionary<(string skin, int slot), Material> skinMaterials = new Dictionary<(string, int), Material>();
        private WeaponRecipe? motionRecipe;
        private DefinitionId localVisibleWeaponId;
        /// <summary>Last gun seen in each slot this life: random loadouts mean a slot no longer implies a weapon (ADR-102).</summary>
        private readonly DefinitionId[] localSlotWeaponIds = new DefinitionId[4];
        private EntityId localHuman;
        private Camera? fpsCamera;
        private Transform? localWeapon;
        private Transform? localMagazine;
        private MeshFilter? localMagazineFilter;
        /// <summary>Second magazine carried up from the belt during a reload (ADR-099).</summary>
        private Transform? localFreshMagazine;
        private MeshFilter? localFreshMagazineFilter;
        private Transform? localCycle;
        private MeshFilter? localCycleFilter;
        private SkinnedMeshRenderer? triggerHand;
        private SkinnedMeshRenderer? supportHand;
        // ADR-129: licensed first-person arms cut from the local player's own authored body (replace the gloves above,
        // whose hidden fp.hand.v2 bones stay the wrist, reach and elbow targets).
        private AuthoredSoldierBody? fpArms;
        private GameObject? fpArmsRoot;
        private string? fpArmsKey;
        private readonly float[] fpSupportCurls = new float[12];
        /// <summary>ADR-143 live tuning of one weapon's first-person composition (the view-pose editor).</summary>
        public readonly struct ViewTuning
        {
            public readonly Float3 HipBias, HipRotationDegrees;
            public readonly FirstPersonViewPose Pose;
            public ViewTuning(Float3 hipBias, Float3 hipRotationDegrees, FirstPersonViewPose pose)
            { HipBias = hipBias; HipRotationDegrees = hipRotationDegrees; Pose = pose; }
        }
        /// <summary>
        /// ADR-143 editor hook: when set and it returns a value for the shown weapon, that weapon's hip bias, hip rotation
        /// (cant) and authored pose replace the definition's. Null in the product.
        /// </summary>
        public static Func<DefinitionId, ViewTuning?>? ViewTuningOverride { get; set; }
        /// <summary>
        /// ADR-145: licensed first-person view models (the AK pilot) replace the procedural gun and the IK arms for the
        /// weapons they support. Tests of the IK path turn this off.
        /// </summary>
        public static bool UseLicensedViewModels { get; set; } = true;
        private readonly Dictionary<DefinitionId, LicensedViewModel> licensedViews = new Dictionary<DefinitionId, LicensedViewModel>();
        private LicensedViewModel? licensedView;
        private bool localShotPulse;
        /// <summary>True while a licensed view model draws the local first-person weapon (ADR-145).</summary>
        public bool LicensedViewModelActive => licensedView != null && licensedView.Rig.Root.activeInHierarchy;
        /// <summary>The licensed view model now drawn, or null.</summary>
        public LicensedViewModel? LicensedView => LicensedViewModelActive ? licensedView : null;
        private const float GrenadeGripRadius = .03f;
        /// <summary>The licensed first-person arms, when the authored bodies drive the view model (review and tests).</summary>
        public AuthoredSoldierBody? FirstPersonArms => fpArms;
        private Shooter.Presentation.Fx.KnifeBladeTrail? bladeTrail;
        private Shooter.Presentation.Fx.GrenadeArcPresenter? grenadeArc;
        private static readonly Vector3 KnifeEdgeBase = new Vector3(0f, -.004f, .035f);
        private static readonly Vector3 KnifeEdgeTip = new Vector3(0f, .004f, .158f);
        private readonly Mesh?[] firstPersonHandMeshes = new Mesh?[8];
        private Material[]? firstPersonHandMaterials;
        private readonly SkeletonData?[] handSkeletons = new SkeletonData?[8];
        private readonly Transform[][] handBones = { new Transform[FirstPersonHandRig.JointCount], new Transform[FirstPersonHandRig.JointCount] };
        private readonly ProceduralViewModel localView = new ProceduralViewModel();
        private readonly FirstPersonHandling localHandling = new FirstPersonHandling();
        private readonly FirstPersonLocomotionPose localLocomotion = new FirstPersonLocomotionPose();
        private bool hasLookSample;
        private float lastLookYaw;
        private float lastLookPitch;
        private float localAdsPresentation;
        private byte localVisibleWeaponSlot;
        private EntityId localViewHuman;
        private bool ready;
        private bool visualsBound;
        private bool localWeaponScopeHidden;
        private string reviewMapId = "";
        private string reviewProfile = "";
        private uint reviewTick;
        private float aggregateMinArmClearance = float.MaxValue;
        private float aggregateMaxEyeSightError;
        private int reviewSampleCount;
        private ActorLifecycleState[]? showcaseStates;

        public int LiveAvatarCount
        {
            get
            {
                int n = 0;
                foreach (var pair in avatars)
                    if (!pair.Value.Corpse) n++;
                return n;
            }
        }

        public float AggregateMinArmBodyClearanceMeters =>
            reviewSampleCount == 0 ? float.NaN : aggregateMinArmClearance;
        public float AggregateMaxEyeSightLineErrorMeters => aggregateMaxEyeSightError;
        public int ReviewSampleCount => reviewSampleCount;
        /// <summary>Equip-gated ADS blend for the local FP weapon (presentation FOV/optic).</summary>
        public float LocalAdsPresentationBlend => localAdsPresentation;
        /// <summary>Mesh slot currently shown for the local FP weapon (lags desired mid-switch).</summary>
        public byte LocalVisibleWeaponSlot => localVisibleWeaponSlot;
        /// <summary>DefinitionId for the mesh currently shown (ADR-072).</summary>
        public DefinitionId LocalVisibleWeaponId => localVisibleWeaponId;
        /// <summary>ADR-107 sight mounted on the shown weapon (invalid when it carries its factory sight or none).</summary>
        public DefinitionId LocalVisibleSight => localVisibleSight;
        /// <summary>Presentation profile of the shown weapon through its mounted sight (optic mode and ADS field of view).</summary>
        public WeaponVisualProfile LocalVisibleProfile =>
            Sighted(WeaponVisualProfiles.Resolve(localVisibleWeaponId, localVisibleWeaponSlot), localVisibleSight).WithHandling(LocalHandling);

        /// <summary>ADR-108: the local player's career handling buffs (recoil, reload, equip); identity when none.</summary>
        public WeaponHandlingScale LocalHandling { get; set; }

        /// <summary>ADR-107: reads the sight on an actor's primary from the session (read-only; null = factory sights).</summary>
        public Func<EntityId, DefinitionId>? SightReader { get; set; }

        private DefinitionId SightOf(EntityId entity, byte slot) =>
            slot == ProductAuthorityActionView.RifleSlot && SightReader != null ? SightReader(entity) : default;

        /// <summary>The profile ADS presents with: the gun's own row, its optic taken from the mounted sight when known.</summary>
        public static WeaponVisualProfile Sighted(in WeaponVisualProfile profile, DefinitionId sight) =>
            sight.IsValid ? WeaponSightChoices.Apply(profile, sight) : profile;

        /// <summary>The sight a gun actually carries: <paramref name="sight"/> when allowed, else its factory sight.</summary>
        private static DefinitionId EffectiveSight(DefinitionId weapon, DefinitionId sight, out WeaponSightChoice? choice)
        {
            if (!WeaponSightChoices.TryGet(weapon, out var found)) { choice = null; return default; }
            choice = found;
            return found.Allows(sight) ? sight : found.Default;
        }

        private Mesh? SightMeshFor(DefinitionId weapon, DefinitionId sight, bool local)
        {
            var effective = EffectiveSight(weapon, sight, out var choice);
            string? key = choice?.MeshKeyFor(effective);
            if (key == null || !sightMeshes.TryGetValue(key, out var meshes)) return null;
            return local ? meshes.local : meshes.held;
        }

        /// <summary>
        /// ADR-107 collimator eye height above its rail and behind the rail centre (metres). The rail itself is internal to
        /// the generator (feature-locked), so a licensed mount recovers it from the public collimator eye.
        /// </summary>
        internal const float CollimatorEyeAboveRail = .032f, CollimatorEyeBehindRail = .02f;

        /// <summary>ADR-107 sight rail centre top of a mount kind, in the procedural gun's weapon space.</summary>
        public static Vector3 ProceduralRail(string mountKind)
        {
            var collimator = WeaponSights.EyeFor(mountKind, "collimator");
            return new Vector3(0f, collimator.Y - CollimatorEyeAboveRail, collimator.Z + CollimatorEyeBehindRail);
        }

        /// <summary>
        /// ADR-153: a mounted sight's eye on a mount kind, in the procedural gun's weapon space: a licensed optic's own eye
        /// on that kind's rail, else the ADR-107 sight's.
        /// </summary>
        private static Vector3 MountedSightEye(string mountKind, string sight)
        {
            var licensed = LicensedSights.ForSight(sight);
            return licensed != null ? ProceduralRail(mountKind) + V(licensed.Eye) : V(WeaponSights.EyeFor(mountKind, sight));
        }

        /// <summary>ADR-153: the licensed optic model for <paramref name="sight"/>, baked once per bind (rail space), or null.</summary>
        private LicensedPropMesh? LicensedSightArt(string? sight)
        {
            var definition = sight == null ? null : LicensedSights.ForSight(sight);
            if (definition == null) return null;
            if (!licensedSightArt.TryGetValue(definition.Id, out var art))
                licensedSightArt[definition.Id] = art = LicensedPropMesh.Load(definition.Model, value => owned.Add(value));
            return art;
        }

        /// <summary>ADR-153: an owned copy of <paramref name="source"/> moved by <paramref name="offset"/> (an optic onto a rail).</summary>
        private Mesh RailShifted(Mesh source, Vector3 offset)
        {
            var mesh = Own(UnityEngine.Object.Instantiate(source));
            mesh.name = source.name + " on rail";
            var vertices = mesh.vertices;
            for (int i = 0; i < vertices.Length; i++) vertices[i] += offset;
            mesh.vertices = vertices;
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>ADR-150: the mounted sight a licensed gun draws on its rail, or null for its own irons.</summary>
        private LicensedMountedSight? LicensedSightFor(DefinitionId weapon, DefinitionId sight)
        {
            var effective = EffectiveSight(weapon, sight, out var choice);
            if (choice == null || effective.Equals(WeaponSightChoices.IronsId) || !WeaponSightChoices.TryGetSight(effective, out var optic)) return null;
            string? key = choice.MeshKeyFor(effective);
            if (key == null || !sightMeshes.TryGetValue(key, out var meshes)) return null;
            return new LicensedMountedSight(key, meshes.local, WeaponPalette(meshes.local), ProceduralRail(choice.MountKind),
                MountedSightEye(choice.MountKind, optic.Name));
        }

        /// <summary>Line of sight in weapon space through the mounted sight (ADR-107), else the gun's own sight-eye socket.</summary>
        private Float3 SightEyeFor(in WeaponVisualProfile profile, DefinitionId sight)
        {
            var effective = EffectiveSight(profile.DefinitionId, sight, out var choice);
            weaponMeshes.TryGetValue(profile.MeshAssetKey, out var set);
            bool licensed = set != null && set.Licensed;
            // ADR-153: a licensed gun aims its irons along its own sight eye.
            if (licensed && (choice == null || effective.Equals(WeaponSightChoices.IronsId))) return set!.SightSocket;
            if (choice != null && WeaponSightChoices.TryGetSight(effective, out var optic))
            {
                var eyeAt = MountedSightEye(choice.MountKind, optic.Name);
                var eye = new Float3(eyeAt.x, eyeAt.y, eyeAt.z);
                // ADR-153: a licensed gun carries the mounted sight on its own rail.
                var shift = licensed ? set!.RailOffset : Vector3.zero;
                return new Float3(eye.X + shift.x, eye.Y + shift.y, eye.Z + shift.z);
            }
            return SightSocketForProfile(profile);
        }

        public int CorpseAvatarCount
        {
            get
            {
                int n = 0;
                foreach (var pair in avatars)
                    if (pair.Value.Corpse) n++;
                return n;
            }
        }

        public int HandleCount => avatars.Count;
        public ProductActorBinder Binder => binder;
        public ProductAuthorityActionView Actions => actions;
        public bool VisualsBound => visualsBound;

        public static ProductActorPresentation Create(Transform parent, Camera fpsCamera)
        {
            var root = new GameObject("Product actor presentation").AddComponent<ProductActorPresentation>();
            root.transform.SetParent(parent, false);
            root.fpsCamera = fpsCamera ?? throw new ArgumentNullException(nameof(fpsCamera));
            root.InitializeShared();
            return root;
        }

        private void InitializeShared()
        {
            var shader = Shader.Find("Shooter/MapSurface");
            if (shader == null || !shader.isSupported)
                throw new InvalidOperationException("Required locked URP Lit shader missing; no art fallback.");

            // Recipe for soldier motion sockets only — no WeaponGeometry mesh generation on the product path.
            motionRecipe = WeaponMeshCatalog.Require(WeaponVisualProfiles.MeshKeyRifle).Recipe
                ?? throw new InvalidOperationException("Rifle mesh source must be recipe-backed.");

            localWeapon = new GameObject("Local FP weapon").transform;
            localWeapon.SetParent(fpsCamera!.transform, false);
            localWeapon.gameObject.AddComponent<MeshFilter>();
            localWeapon.gameObject.AddComponent<MeshRenderer>();
            localMagazineFilter = CreateWeaponChild(localWeapon, "FP magazine", out localMagazine);
            localFreshMagazineFilter = CreateWeaponChild(localWeapon, "FP fresh magazine", out localFreshMagazine);
            localFreshMagazine.gameObject.SetActive(false);
            localCycleFilter = CreateWeaponChild(localWeapon, "FP cycle", out localCycle);
            localSightFilter = CreateWeaponChild(localWeapon, "FP sight", out localSight);
            SkinnedMeshRenderer CreateHand(string name, int handIndex)
            {
                var hand = new GameObject(name);
                hand.transform.SetParent(localWeapon, false);
                var renderer = hand.AddComponent<SkinnedMeshRenderer>();
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.quality = SkinQuality.Bone2;
                renderer.updateWhenOffscreen = true;
                renderer.localBounds = new Bounds(new Vector3(0,-.1f,.1f),Vector3.one*1.2f);
                for (int j=0;j<FirstPersonHandRig.JointCount;j++)
                {
                    var bone = new GameObject("FP joint " + j).transform;
                    bone.SetParent(hand.transform,false); handBones[handIndex][j]=bone;
                }
                renderer.bones = handBones[handIndex]; renderer.rootBone=handBones[handIndex][0];
                return renderer;
            }
            triggerHand = CreateHand("FP trigger glove and sleeve",0);
            supportHand = CreateHand("FP support glove and sleeve",1);
            localWeapon.localPosition = new Vector3(0.08f, -0.10f, 0.40f);
            localWeapon.localRotation = Quaternion.identity;
            localWeapon.gameObject.SetActive(false);
            localLitRenderers=localWeapon.GetComponentsInChildren<Renderer>(true); localLitHierarchyCount=localWeapon.hierarchyCount;
            ready = true;
            visualsBound = false;
            Debug.Log("SHOOTER_PRODUCT_ACTOR_VIEW awaiting packaged visuals");
        }

        /// <summary>
        /// Upload verified packaged soldier/rifle/pistol meshes and materials. Missing deps fail recoverably; no generation fallback.
        /// </summary>
        public void BindPackagedVisuals(PackagedVisualPayloads visuals, bool showcase = false)
        {foreach(var step in BindPackagedVisualSteps(visuals,showcase)) { }}
        public IEnumerable<int> BindPackagedVisualSteps(PackagedVisualPayloads visuals, bool showcase = false)
        {
            int epoch=++packagedBindEpoch;
            // Unbind before destroying: the bind yields across frames, and a Sync/avatar/weapon apply in that window
            // would otherwise cache the new weapon meshes against destroyed materials (magenta for the session).
            visualsBound=false;
            ClearAll();
            foreach(var value in owned)DestroyObject(value);owned.Clear();
            bodyMesh=null;Array.Clear(bodyLods,0,bodyLods.Length);contactMesh=null;contactMaterial=null;weaponMeshes.Clear();sightMeshes.Clear();weaponPalettes.Clear();licensedPropPalettes.Clear();licensedSightArt.Clear();weaponMeshKeys.Clear();skinMaterials.Clear();
            weaponMaterials=Array.Empty<Material>();team1Palette=null;team2Palette=null;firstPersonHandMaterials=null;
            // ADR-133: authored-variant prototypes depend only on the licensed models, not on the packaged visuals, so
            // they survive a rebind (menu -> match -> menu); only the first-person arm cuts, owned per bind, are dropped.
            foreach(var prototype in skinPrototypes.Values)prototype.ArmMeshes.Clear();
            restyledMaterials.Clear();team1Gear=null;team2Gear=null;team1Paint=null;team2Paint=null;team1Solid=null;team2Solid=null;surfaceShader=null;
            if (visuals == null) throw new ArgumentNullException(nameof(visuals));
            var shader = Shader.Find("Shooter/MapSurface");
            if (shader == null || !shader.isSupported)
                throw new InvalidOperationException("Required locked URP Lit shader missing; no art fallback.");

            bool complete=false;
            try
            {
                var shaderRoot = MapJsonValue.Parse(visuals.Bytes(MapVisualClosure.ShaderPath(visuals.Profile))).Object;
                if (shaderRoot["unityShader"].String != "Universal Render Pipeline/Lit" ||
                    shaderRoot["shaderException"].String != "procedural-urp-lit-v1")
                    throw new InvalidOperationException("Packaged shader provenance rejected.");

                var skeleton = MapVisualClosure.DecodeSoldierSkeleton(visuals);
                if (skeleton.Joints.Count != SoldierSkeleton.JointCount)
                    throw new InvalidOperationException("Packaged soldier skeleton joint count mismatch.");
                byte[] expected = GeometryCodec.EncodeSkeleton(SoldierSkeleton.Definition);
                byte[] actual = GeometryCodec.EncodeSkeleton(skeleton);
                if (expected.Length != actual.Length)
                    throw new InvalidOperationException("Packaged soldier skeleton identity mismatch.");
                for (int i = 0; i < expected.Length; i++)
                    if (expected[i] != actual[i])
                        throw new InvalidOperationException("Packaged soldier skeleton identity mismatch.");

                int soldierLod = showcase ? 0 : MapVisualClosure.SoldierLodIndex(visuals.Profile);
                int weaponLod = showcase ? 0 : MapVisualClosure.WeaponLodIndex(visuals.Profile);
                bodyMesh = Own(Upload(MapVisualClosure.DecodeSoldierLod(visuals, soldierLod), true));
                Array.Clear(bodyLods, 0, bodyLods.Length); bodyBaseLod = soldierLod; bodyLods[soldierLod] = bodyMesh;
                if (!showcase)
                    for (int lod = soldierLod + 1; lod < bodyLods.Length; lod++)
                    { bodyLods[lod] = Own(Upload(MapVisualClosure.DecodeSoldierLod(visuals, lod), true)); yield return 0; }
                weaponMeshes.Clear();
                weaponMeshKeys.Clear();
                var silhouettes = new List<WeaponSilhouetteSource>();
                sightMeshes.Clear();
                foreach (var source in WeaponMeshCatalog.All)
                {
                    if (source.IsSight)
                    {
                        // ADR-153: a licensed optic model sits on this mount kind's rail in every hand, dropped and in icons.
                        var licensedSight = LicensedSightArt(source.Sight);
                        if (licensedSight != null)
                        {
                            var onRail = RailShifted(licensedSight.Mesh, ProceduralRail(source.MountKind!));
                            licensedPropPalettes[onRail] = licensedSight.Materials;
                            sightMeshes[source.MeshKey] = (onRail, onRail);
                            continue;
                        }
                        // ADR-107: sights parent to the gun at its origin; same LOD policy as the gun meshes.
                        var heldSight = MapVisualClosure.DecodeWeaponLod(visuals, source.MeshKey, weaponLod);
                        Mesh held = Own(Upload(heldSight, false));
                        Mesh near = weaponLod == 0 ? held : Own(Upload(MapVisualClosure.DecodeWeaponLod(visuals, source.MeshKey, 0), false));
                        sightMeshes[source.MeshKey] = (held, near);
                        yield return 0;
                        continue;
                    }
                    var set = new WeaponMeshSet();
                    var heldData = MapVisualClosure.DecodeWeaponLod(visuals, source.MeshKey, weaponLod);
                    // The camera sees equipment at arm's length even on Low. Keep world LOD
                    // scalability without replacing the player's sights/grips with distant proxies.
                    var localData = weaponLod == 0 ? heldData : MapVisualClosure.DecodeWeaponLod(visuals, source.MeshKey, 0);
                    var licensedProp = LicensedProps.ForMeshKey(source.MeshKey);
                    MeshData iconData = localData;
                    LicensedPropMesh? licensedArt = null;
                    if (licensedProp != null)
                    {
                        // ADR-152/153: a licensed model draws the weapon in every hand, dropped and in flight, with its own
                        // pinned textures, and traces the HUD and kill-feed icon. A gun brings its own magazine and cycle part.
                        var art = licensedArt = LicensedPropMesh.Load(licensedProp, value => owned.Add(value));
                        set.Held = set.Local = art.Mesh;
                        licensedPropPalettes[art.Mesh] = art.Materials;
                        if (art.Magazine != null) { set.Magazine = art.Magazine; licensedPropPalettes[art.Magazine] = art.MagazineMaterials!; }
                        if (art.Cycle != null) { set.Cycle = art.Cycle; licensedPropPalettes[art.Cycle] = art.CycleMaterials!; }
                        iconData = art.Silhouette;
                    }
                    else
                    {
                        set.Held = Own(Upload(heldData, false));
                        set.Local = weaponLod == 0 ? set.Held : Own(Upload(localData, false));
                    }
                    var silhouetteParts = new List<MeshData> { iconData };
                    MeshData? cycle = null;
                    if (licensedArt == null)
                    {
                        var magazine = MapVisualClosure.DecodeWeaponMagazine(visuals, source.MeshKey);
                        if (magazine != null) { set.Magazine = Own(Upload(magazine, false)); silhouetteParts.Add(magazine); }
                        cycle = MapVisualClosure.DecodeWeaponCycle(visuals, source.MeshKey);
                        if (cycle != null) { set.Cycle = Own(Upload(cycle, false)); silhouetteParts.Add(cycle); }
                    }
                    // ADR-107: a gun's icon includes its factory sight, decoded straight from the package.
                    foreach (var row in WeaponVisualProfiles.All)
                    {
                        if (row.MeshAssetKey != source.MeshKey || !WeaponSightChoices.TryGet(row.DefinitionId, out var factory)) continue;
                        string? sightKey = factory.MeshKeyFor(factory.Default);
                        if (sightKey != null)
                        {
                            var sightSource = WeaponMeshCatalog.Require(sightKey);
                            var licensedSightModel = LicensedSightArt(sightSource.Sight);
                            var sightData = licensedSightModel != null
                                ? Shifted(licensedSightModel.Body, ProceduralRail(sightSource.MountKind!))
                                : MapVisualClosure.DecodeWeaponLod(visuals, sightKey, 0);
                            // ADR-153: on a licensed gun the factory sight sits on the licensed rail.
                            if (licensedProp?.Rail is Float3 rail) sightData = Shifted(sightData, V(rail) - ProceduralRail(factory.MountKind));
                            silhouetteParts.Add(sightData);
                        }
                        break;
                    }
                    // ADR-085: HUD weapon icons are traced from these same packaged LOD0 meshes.
                    silhouettes.Add(new WeaponSilhouetteSource(source.MeshKey, WeaponSilhouetteSource.SpanFor(source.MeshKey), silhouetteParts));
                    if (licensedProp != null && licensedProp.IsGun && licensedArt != null)
                    {
                        // ADR-153: the licensed gun's own points replace the recipe's sockets: the trigger hand keeps the
                        // recipe grip (the model is placed so its pistol grip sits there), the rest come from the definition.
                        var trigger = source.Recipe != null ? FindSocket(WeaponGeometry.Sockets(source.Recipe), "right-hand-grip") : default;
                        set.Licensed = true;
                        set.SightSocket = licensedProp.SightEye!.Value; set.MuzzleSocket = licensedArt.Muzzle;
                        set.SupportSocket = licensedProp.Support!.Value; set.HasSupportSocket = true;
                        (set.SupportAxis, set.SupportRadius) = AuthoredHandGrip.MeasureHandguard(licensedArt.Body, set.SupportSocket, licensedArt.CycleData);
                        set.TriggerSocket = trigger; set.HasTriggerSocket = true;
                        (set.TriggerGripTop, set.TriggerGripUp, set.TriggerGripRadius) = AuthoredHandGrip.MeasurePistolGrip(licensedArt.Body, set.TriggerSocket);
                        foreach (var row in WeaponVisualProfiles.All)
                            if (row.MeshAssetKey == source.MeshKey && WeaponSightChoices.TryGet(row.DefinitionId, out var mount) && licensedProp.Rail is Float3 r)
                            { set.RailOffset = V(r) - ProceduralRail(mount.MountKind); break; }
                    }
                    else if (source.Recipe != null) { var sockets = WeaponGeometry.Sockets(source.Recipe); set.SightSocket = FindSocket(sockets, "sight-eye"); set.MuzzleSocket = FindSocket(sockets, "muzzle"); set.SupportSocket = FindSocket(sockets, "left-hand-grip"); set.HasSupportSocket = true; (set.SupportAxis, set.SupportRadius) = AuthoredHandGrip.MeasureHandguard(localData, set.SupportSocket, cycle); set.TriggerSocket = FindSocket(sockets, "right-hand-grip"); set.HasTriggerSocket = true; (set.TriggerGripTop, set.TriggerGripUp, set.TriggerGripRadius) = AuthoredHandGrip.MeasurePistolGrip(localData, set.TriggerSocket);  }
                    weaponMeshes[source.MeshKey] = set;
                    foreach (var part in new[] { set.Held, set.Local, set.Magazine, set.Cycle })
                        if (part != null) weaponMeshKeys[part] = source.MeshKey;
                    yield return 0;
                }
                Shooter.Presentation.Session.UiIconAtlas.RegisterWeapons(silhouettes);
                for (byte slot = 0; slot < 4; slot++)
                    for (int hand = 0; hand < 2; hand++)
                    {
                        var cameraSkeleton = MapVisualClosure.DecodeFirstPersonHandSkeleton(visuals,slot,hand==1);
                        handSkeletons[slot*2+hand]=cameraSkeleton;
                        firstPersonHandMeshes[slot*2+hand]=Own(Upload(MapVisualClosure.DecodeFirstPersonHand(visuals,slot,hand==1),false,cameraSkeleton));
                        yield return 0;
                    }


                team1Palette = new[]
                {
                    FromPackaged(shader, visuals, MapVisualClosure.SoldierMaterialPaths[0], "Team1 uniform"),
                    FromPackaged(shader, visuals, MapVisualClosure.SoldierMaterialPaths[1], "Team1 gear"),
                    FromPackaged(shader, visuals, MapVisualClosure.SoldierMaterialPaths[2], "Team1 skin"),
                    FromPackaged(shader, visuals, MapVisualClosure.SoldierMaterialPaths[3], "Team1 goggles", 0.3f, 0.55f),
                    FromPackaged(shader,visuals,MapVisualClosure.SoldierBandPath(1),"Team1 armband"),
                    FromPackaged(shader,visuals,MapVisualClosure.SoldierPatchPath(1),"Team1 shoulder patch")
                };
                yield return 0;
                team2Palette = new[]
                {
                    FromPackaged(shader, visuals, MapVisualClosure.SoldierMaterialPaths[4], "Team2 uniform"),
                    FromPackaged(shader, visuals, MapVisualClosure.SoldierMaterialPaths[5], "Team2 gear"),
                    FromPackaged(shader, visuals, MapVisualClosure.SoldierMaterialPaths[6], "Team2 skin"),
                    FromPackaged(shader, visuals, MapVisualClosure.SoldierMaterialPaths[7], "Team2 goggles", 0.3f, 0.55f),
                    FromPackaged(shader,visuals,MapVisualClosure.SoldierBandPath(2),"Team2 armband"),
                    FromPackaged(shader,visuals,MapVisualClosure.SoldierPatchPath(2),"Team2 shoulder patch")
                };
                yield return 0;
                // Presentation-only numeric polish: team kits must read in sun/shade without touching generators.
                ApplyPresentationSoldierPalette(team1Palette, team1: true);
                ApplyPresentationSoldierPalette(team2Palette, team1: false);
                // ADR-124: gear slots 0 cover, 1 webbing, 2 lens, 3 hardware reuse the team kit materials.
                team1Gear = new[] { team1Palette[0], team1Palette[1], team1Palette[3], team1Palette[1] };
                team2Gear = new[] { team2Palette[0], team2Palette[1], team2Palette[3], team2Palette[1] };
                // Painted base bodies: uniform, gloves, boots.
                team1Paint = new[] { team1Palette[0], team1Palette[1], team1Palette[1] };
                team2Paint = new[] { team2Palette[0], team2Palette[1], team2Palette[1] };
                // Lighter than the camo kit's average so a uniform read survives shade: olive-slate allies, desert enemies.
                Material Solid(string label, Color color, float smoothness) { var m = Own(new Material(shader) { name = label }); SetLit(m, color, 0f, smoothness); return m; }
                team1Solid = new[] { Solid("Team1 authored uniform", new Color(.46f, .54f, .45f), .26f), Solid("Team1 authored webbing", new Color(.22f, .27f, .25f), .34f) };
                team2Solid = new[] { Solid("Team2 authored uniform", new Color(.86f, .72f, .52f), .24f), Solid("Team2 authored webbing", new Color(.36f, .26f, .17f), .30f) };
                surfaceShader = shader;
                if (UseAuthoredBodies && skinCatalog == null) skinCatalog = SoldierSkinCatalog.Load();

                Material NearFieldSurface(string path, string label) => Shooter.Presentation.Rendering.ProductSurfaceMaterial.Create(
                    shader, MapVisualClosure.DecodeMapMaterial(visuals, path),
                    MapVisualClosure.DecodeMapMaterial(visuals, MapVisualClosure.MaterialCompanionPath(path, "normal")),
                    MapVisualClosure.DecodeMapMaterial(visuals, MapVisualClosure.MaterialCompanionPath(path, "mask")),
                    label, 1f / FirstPersonSurfaceBaker.TileMeters, value => owned.Add(value));
                rifleMetal = NearFieldSurface(MapVisualClosure.FirstPersonSurfacePaths[0], "Product coated weapon metal");
                yield return 0;
                riflePolymer = NearFieldSurface(MapVisualClosure.FirstPersonSurfacePaths[1], "Product stippled polymer");
                yield return 0;
                var sleeve = NearFieldSurface(MapVisualClosure.FirstPersonSurfacePaths[2], "Product woven sleeve");
                yield return 0;
                var glove = NearFieldSurface(MapVisualClosure.FirstPersonSurfacePaths[3], "Product glove grain");
                yield return 0;
                weaponMaterials = Shooter.Presentation.Rendering.ProductSurfaceMaterial.WeaponFinishes(
                    rifleMetal, riflePolymer,
                    NearFieldSurface(MapVisualClosure.FirstPersonSurfacePaths[4], "Machined steel bevels and fasteners"),
                    NearFieldSurface(MapVisualClosure.FirstPersonSurfacePaths[5], "Weapon recesses and rubber"),
                    NearFieldSurface(MapVisualClosure.FirstPersonSurfacePaths[6], "Olive enamel grenade shell"),
                    NearFieldSurface(MapVisualClosure.FirstPersonSurfacePaths[FirstPersonSurfaceBaker.BladeSteel], "Brushed blade steel"),
                    NearFieldSurface(MapVisualClosure.FirstPersonSurfacePaths[FirstPersonSurfaceBaker.BladeEdge], "Polished edge grind"),
                    NearFieldSurface(MapVisualClosure.FirstPersonSurfacePaths[FirstPersonSurfaceBaker.GrenadePaint], "Olive grenade enamel"),
                    value => owned.Add(value));
                firstPersonHandMaterials = new[] { sleeve, glove, riflePolymer };

                weaponPalettes.Clear();
                skinMaterials.Clear();
                visualsBound = true;complete=true;
                // ADR-150: skinned palettes (and their texture loads) are built here, not on a gun's first draw mid-match.
                foreach (var worn in weaponMeshKeys.ToArray())
                    if (WeaponSkins.ForMeshKey(worn.Value) != null) WeaponPalette(worn.Key);
                ApplyLocalWeaponVisual(WeaponVisualProfiles.DefaultIdForSlot(ProductAuthorityActionView.RifleSlot), ProductAuthorityActionView.RifleSlot);
                Debug.Log("SHOOTER_PRODUCT_ACTOR_VIEW packaged visuals ready profile=" + visuals.Profile +
                          " soldierLod=" + soldierLod + " weaponLod=" + weaponLod);
                // Prepare every skin variant during the load. A variant is picked per life, so a variant first seen on
                // a mid-match respawn otherwise ran its whole mesh preparation (bake, smoothing, normals) in a match frame.
                if (UseAuthoredBodies && !showcase && skinCatalog != null)
                {
                    var variants = skinCatalog.Variants;
                    for (int v = 0; v < variants.Count; v++)
                    {
                        if (epoch != packagedBindEpoch) yield break;
                        SkinPrototypeFor(skinCatalog, variants[v]);
                        yield return 0;
                    }
                }
            }
            finally { if(!complete&&epoch==packagedBindEpoch){visualsBound=false;bodyMesh=null;Array.Clear(bodyLods,0,bodyLods.Length);weaponMeshes.Clear();} }
        }

        public void ClearAll()
        {
            binder.Clear();
            pendingSpawns.Clear();
            actions.Clear();
            localView.ResetForLife();
            localHandling.Reset(ProductAuthorityActionView.RifleSlot);
            localViewHuman = default;
            foreach (var pair in avatars)
            {
                pair.Value.Authored?.Dispose();
                if (pair.Value.Root != null) DestroyObject(pair.Value.Root.gameObject);
            }
            avatars.Clear();
            ClearParkedAvatars();
            DisposeFirstPersonArms();
            foreach (var view in licensedViews.Values) view.Dispose();
            licensedViews.Clear(); licensedView = null;
            ClearDroppedWeapons();
            if (localWeapon != null) localWeapon.gameObject.SetActive(false);
            aggregateMinArmClearance = float.MaxValue;
            aggregateMaxEyeSightError = 0f;
            reviewSampleCount = 0;
            showcaseStates = null;
        }

        /// <summary>Three cosmetic stage actors. These IDs never enter a session, collider, hit registry or authority.</summary>
        public void BindMenuShowcase(PackagedVisualPayloads visuals)
        {
            ClearAll();
            BindPackagedVisuals(visuals, showcase: true);
            showcaseStates = new[]
            {
                new ActorLifecycleState(new EntityId(1), 1, true, 100, new Float3(1.25f, 0, .3f), -2.45f, -.14f, 0, 30, 90),
                new ActorLifecycleState(new EntityId(2), 1, true, 100, new Float3(-.25f, 0, 3.2f), -2.95f, -.06f, 0, 30, 90),
                new ActorLifecycleState(new EntityId(3), 1, true, 100, new Float3(3.2f, 0, 4.8f), -2.4f, -.1f, 0, 30, 90)
            };
            // Menu showcase reuses the same Team1 presentation polish applied in BindPackagedVisuals.
            for (int i = 0; i < showcaseStates.Length; i++) CreateAvatar(showcaseStates[i], false);
        }

        public void TickMenuShowcase(float seconds)
        {
            if (showcaseStates == null) return;
            for (int i = 0; i < showcaseStates.Length; i++)
            {
                var state = showcaseStates[i];
                if (avatars.TryGetValue(state.EntityId.Value, out var avatar)) PoseAvatar(avatar, state, seconds, 0);
            }
        }

        public void SetReviewContext(string mapId, string profile, uint completedTick)
        {
            reviewMapId = mapId ?? "";
            reviewProfile = profile ?? "";
            reviewTick = completedTick;
        }

        /// <summary>Collect live product pose overlay samples for T062 inventory/capture. Does not mutate authority.</summary>
        public int CollectReviewSamples(List<ProductVisualReviewSample> destination)
        {
            if (destination == null) throw new ArgumentNullException(nameof(destination));
            destination.Clear();
            foreach (var pair in avatars)
            {
                var avatar = pair.Value;
                if (!avatar.HasReviewMetrics) continue;
                destination.Add(new ProductVisualReviewSample(
                    avatar.EntityId.Value,
                    avatar.Team,
                    !avatar.Corpse,
                    avatar.Corpse,
                    avatar.LastArmBodyClearance,
                    avatar.LastEyeSightLineError,
                    avatar.LastLeftGripError,
                    avatar.LastRightGripError,
                    avatar.LastPlantSlide,
                    avatar.LastStockError,
                    avatar.ReloadPhase,
                    avatar.LastAimPitch,
                    avatar.LastFeet,
                    avatar.LastRightEye,
                    avatar.LastWeaponPosition,
                    avatar.LastSightWorld,
                    reviewTick,
                    reviewMapId,
                    reviewProfile));
            }
            return destination.Count;
        }

        public void Sync(
            MatchViewSnapshot? snapshot,
            IActorStateReader? lifecycle,
            Func<int, ActorLifecycleState>? tryCorpse,
            int corpseCount,
            EntityId humanEntity,
            bool aimHeld,
            float dtSeconds,
            IReadOnlyList<CombatEvent>? combatEvents = null,
            uint completedTick = 0,
            Func<EntityId, LocalMovementView?>? movementView = null,
            bool reducedMotion = false)
        {
            if (!ready || !visualsBound) return;
            localHuman = humanEntity;
            localShotPulse = false;
            livingScratch.Clear();
            corpseScratch.Clear();

            if (combatEvents != null)
            {
                actions.ApplyEvents(combatEvents);
                for (int i = 0; i < combatEvents.Count; i++)
                {
                    var ev = combatEvents[i];
                    if (ev.Kind == CombatEventKind.ProjectileSpawned && avatars.TryGetValue(ev.Instigator.Value, out var thrower))
                        thrower.ThrowSeconds = 0f;
                    if (ev.Kind != CombatEventKind.ShotAccepted) continue;
                    if (ev.Instigator.Equals(humanEntity)) localShotPulse = true; // ADR-145 fire clip
                    if (!avatars.TryGetValue(ev.Instigator.Value, out var shooter)) continue;
                    if (ProductAuthorityActionView.IsKnifeSlot(shooter.WeaponSlot)) { shooter.MeleeSeconds = 0f; shooter.MeleeSwings++; }
                    if (FirstPersonWeaponMechanics.HasCyclePart(shooter.WeaponSlot))
                        shooter.CycleOpen = Mathf.Max(shooter.CycleOpen, FirstPersonWeaponMechanics.CycleImpulse);
                }
            }

            if (snapshot != null && lifecycle != null)
            {
                for (int i = 0; i < snapshot.Participants.Count; i++)
                {
                    var p = snapshot.Participants[i];
                    if (!p.Alive || !p.EntityId.IsValid) continue;
                    if (!lifecycle.TryGetActorState(p.EntityId, out var state) || !state.Alive) continue;
                    livingScratch.Add(state);
                    actions.SyncLifecycle(state.EntityId, state.ActiveWeaponSlot, state.Alive);
                    actions.ReconcileReload(state.EntityId, state.WeaponAction, completedTick);
                }
            }

            if (tryCorpse != null)
            {
                for (int i = 0; i < corpseCount && i < ProductActorBinder.MaxCosmeticCorpses; i++)
                {
                    var state = tryCorpse(i);
                    if (state.EntityId.IsValid)
                    {
                        corpseScratch.Add(state);
                        actions.SyncLifecycle(state.EntityId, state.ActiveWeaponSlot, false);
                    }
                }
            }

            binder.Reconcile(livingScratch, corpseScratch, spawnScratch, despawnScratch, corpseEnsureScratch);

            for (int i = 0; i < despawnScratch.Count; i++)
                DestroyAvatar(despawnScratch[i]);
            // ADR-154: new bodies are built within a per-frame time budget (a match start built every soldier on its
            // first frame, 0.97-1.0 s). The local player comes first; pooled respawns are cheap and never wait.
            for (int i = 0; i < spawnScratch.Count; i++)
            {
                if (spawnScratch[i].Equals(humanEntity)) pendingSpawns.Insert(0, spawnScratch[i]);
                else pendingSpawns.Add(spawnScratch[i]);
            }
            if (pendingSpawns.Count > 0)
            {
                long spawnStart = System.Diagnostics.Stopwatch.GetTimestamp();
                int taken = 0;
                for (; taken < pendingSpawns.Count; taken++)
                {
                    if (taken > 0 && SpawnBudgetMilliseconds > 0
                        && (System.Diagnostics.Stopwatch.GetTimestamp() - spawnStart) * 1000.0 / System.Diagnostics.Stopwatch.Frequency >= SpawnBudgetMilliseconds)
                        break;
                    ActorLifecycleState state = default;
                    for (int j = 0; j < livingScratch.Count; j++)
                        if (livingScratch[j].EntityId.Equals(pendingSpawns[taken])) { state = livingScratch[j]; break; }
                    // No longer living: dropped; the binder reports it again when it next lives.
                    if (state.EntityId.IsValid) CreateAvatar(state, false);
                }
                pendingSpawns.RemoveRange(0, taken);
            }
            for (int i = 0; i < corpseEnsureScratch.Count; i++)
            {
                if (avatars.TryGetValue(corpseEnsureScratch[i].Value, out var existing))
                {
                    existing.Corpse = true;
                    if (!existing.DeathCollapseActive)
                    {
                        existing.DeathCollapseActive = true;
                        existing.DeathPhase = 0f;
                    }
                    actions.SyncLifecycle(existing.EntityId, existing.WeaponSlot, false);
                    continue;
                }
                ActorLifecycleState state = default;
                for (int j = 0; j < corpseScratch.Count; j++)
                    if (corpseScratch[j].EntityId.Equals(corpseEnsureScratch[i])) { state = corpseScratch[j]; break; }
                if (state.EntityId.IsValid) CreateAvatar(state, true);
            }

            LastCulledPoseCount = 0;
            LastFullPoseCount = 0;
            LastDeferredPoseCount = 0;
            PrepareRelevance();
            poseFrame++;
            foreach (var pair in avatars)
            {
                var avatar = pair.Value;
                ActorLifecycleState state = default;
                bool found = false;
                if (!avatar.Corpse)
                {
                    for (int i = 0; i < livingScratch.Count; i++)
                        if (livingScratch[i].EntityId.Equals(avatar.EntityId)) { state = livingScratch[i]; found = true; break; }
                }
                else
                {
                    for (int i = 0; i < corpseScratch.Count; i++)
                        if (corpseScratch[i].EntityId.Equals(avatar.EntityId)) { state = corpseScratch[i]; found = true; break; }
                }
                if (!found) continue;
                var avatarMovement = movementView?.Invoke(avatar.EntityId);
                if (CullHiddenPoses && SkipHiddenPose(avatar, state, dtSeconds, completedTick, avatarMovement))
                {
                    LastCulledPoseCount++;
                    continue;
                }
                if (DeferDistantPose(avatar, state, dtSeconds, completedTick, avatarMovement))
                {
                    LastDeferredPoseCount++;
                    continue;
                }
                PoseAvatar(avatar, state, dtSeconds, completedTick, avatarMovement);
                LastFullPoseCount++;
            }

            ActorLifecycleState human = default;
            bool showLocalWeapon = humanEntity.IsValid
                && lifecycle != null
                && lifecycle.TryGetActorState(humanEntity, out human)
                && human.Alive;
            if (localWeapon != null) localWeapon.gameObject.SetActive(showLocalWeapon);
            localWeaponScopeHidden = false;
            if (showLocalWeapon)
            {
                float visibility=AmbientVisibility?.Invoke(human.Feet)??1f;foreach(var renderer in localLitRenderers)ApplyAmbient(renderer,visibility,true);
                byte slot = human.ActiveWeaponSlot;
                DefinitionId weaponId = human.ActiveWeaponDefinition.IsValid
                    ? human.ActiveWeaponDefinition
                    : WeaponVisualProfiles.DefaultIdForSlot(slot);
                if (!localViewHuman.Equals(human.EntityId)) Array.Clear(localSlotWeaponIds, 0, localSlotWeaponIds.Length);
                if (slot < localSlotWeaponIds.Length && weaponId.IsValid) localSlotWeaponIds[slot] = weaponId;
                if (!localViewHuman.Equals(human.EntityId))
                {
                    localView.ResetForLife(slot);
                    localHandling.Reset(slot);
                    localLocomotion.Reset();
                    hasLookSample = false;
                    localViewHuman = human.EntityId;
                }
                actions.SyncLifecycle(human.EntityId, slot, true);
                localView.SetActiveWeaponSlot(slot);
                localView.SetCooking(human.WeaponAction == WeaponAction.Cooking);
                // A reload lowers the sights (presentation only): scoped ADS hides the rifle mesh, which would
                // otherwise make the reload invisible.
                bool viewAim = FirstPersonHandling.ViewAimTarget(aimHeld, actions.IsReloading(human.EntityId),
                    human.WeaponAction == WeaponAction.Reloading, slot);
                var activeProfile = Sighted(WeaponVisualProfiles.Resolve(weaponId, slot), SightOf(human.EntityId, slot)).WithHandling(LocalHandling);
                localView.ApplyProfile(activeProfile);
                if (combatEvents != null)
                    localView.ConsumeEvents(combatEvents, human.EntityId, viewAim, dtSeconds);
                else
                    localView.TickAim(viewAim, dtSeconds);
                // Authority wins over an older action event on a switch/cancel frame.
                localView.SetActiveWeaponSlot(slot);
                localView.SetCooking(human.WeaponAction == WeaponAction.Cooking);
                var pose = localView.Pose;
                var movement = movementView?.Invoke(human.EntityId);
                // ADR-099: the switch fills the incoming weapon's authoritative equip window; a throw follow-through
                // holds the outgoing grenade on screen until the hand has left the view.
                localHandling.Step(human.Feet, slot, dtSeconds, movement.HasValue && movement.Value.Sliding, reducedMotion,
                    activeProfile.EquipSeconds, holdOutgoing: localView.Throwing);
                // Mesh follows the holster→draw visible slot so the outgoing gun finishes tucking first.
                byte shown = localHandling.VisibleWeaponSlot;
                // Mid-switch keeps the outgoing slot's last known id (each life draws its own guns).
                DefinitionId shownId = shown == slot
                    ? weaponId
                    : shown < localSlotWeaponIds.Length && localSlotWeaponIds[shown].IsValid
                        ? localSlotWeaponIds[shown]
                        : WeaponVisualProfiles.DefaultIdForSlot(shown);
                localHandling.VisibleWeaponId = shownId;
                localVisibleWeaponSlot = shown;
                localVisibleWeaponId = shownId;
                DefinitionId shownSight = SightOf(human.EntityId, shown);
                localVisibleSight = shownSight;
                var profile = Sighted(WeaponVisualProfiles.Resolve(shownId, shown), shownSight).WithHandling(LocalHandling);
                ApplyLocalWeaponVisual(shownId, shown, shownSight);
                float reload = localHandling.IsSwitching ? -1f : actions.ReloadPhaseAtTick(human.EntityId, completedTick);
                float recoilEnergy = Math.Abs(pose.RecoilPitch) + Math.Abs(pose.RecoilYaw);
                // Ammo refills only at ReloadCompleted, so an empty magazine marks an empty reload for its whole window.
                bool magazineEmpty = human.Magazine == 0 && shown == slot;
                float adsPresent = FirstPersonHandling.AdsPresentationBlend(pose.AdsBlend, localHandling.EquipBlend);
                localAdsPresentation = adsPresent;
                var reloadPose = FirstPersonReloadChoreography.Evaluate(profile, reload, magazineEmpty,
                    profile.ReloadSeconds, reducedMotion);
                var offset = localHandling.PositionOffset(adsPresent, reload, reducedMotion, recoilEnergy, magazineEmpty);
                var rotation = localHandling.RotationDegrees(adsPresent, reload, reducedMotion, recoilEnergy, magazineEmpty);
                var specialPos = localView.SpecialActionPosition(reducedMotion);
                var specialRot = localView.SpecialActionRotation(reducedMotion);
                var kick = localView.EquipmentKickMeters(reducedMotion);

                // Movement layers: sprint carry, jump lift / landing dip, crouch tuck, slide tilt and look inertia.
                float lookYawDelta = 0f, lookPitchDelta = 0f;
                if (fpsCamera != null)
                {
                    Vector3 forward = fpsCamera.transform.forward;
                    float lookYaw = Mathf.Atan2(forward.x, forward.z);
                    float lookPitch = -Mathf.Asin(Mathf.Clamp(forward.y, -1f, 1f));
                    if (hasLookSample)
                    {
                        lookYawDelta = Mathf.DeltaAngle(lastLookYaw * Mathf.Rad2Deg, lookYaw * Mathf.Rad2Deg) * Mathf.Deg2Rad;
                        lookPitchDelta = lookPitch - lastLookPitch;
                    }
                    lastLookYaw = lookYaw;
                    lastLookPitch = lookPitch;
                    hasLookSample = true;
                }
                // ADR-143: sideways speed for the strafe lean, and free distance along the view (map collision, layer 8)
                // to lower the gun at a wall.
                float lateral = 0f, clearance = float.PositiveInfinity;
                if (fpsCamera != null)
                {
                    var eye = fpsCamera.transform;
                    if (movement.HasValue)
                        lateral = movement.Value.VelocityXMetersPerSecond * eye.right.x + movement.Value.VelocityZMetersPerSecond * eye.right.z;
                    if (Physics.Raycast(eye.position, eye.forward, out var wallHit, FirstPersonLocomotionPose.WallStartMeters + .05f,
                            1 << 8, QueryTriggerInteraction.Ignore))
                        clearance = wallHit.distance;
                }
                var locomotionInput = movement.HasValue
                    ? new FirstPersonLocomotionInput(movement.Value.Sprinting, movement.Value.Grounded,
                        movement.Value.Stance == Stance.Crouching, movement.Value.Sliding,
                        movement.Value.VerticalSpeedMetersPerSecond, movement.Value.LocomotionDistanceMeters,
                        movement.Value.HorizontalSpeedMetersPerSecond, lateral, clearance)
                    : new FirstPersonLocomotionInput(false, true, false, false, 0f, 0f, 0f, 0f, clearance);
                bool busy = reload > 0f || localHandling.IsSwitching || localView.Throwing || localView.Cooking
                    || localView.MeleePhase01 > 0f || localView.BoltCycling || recoilEnergy > 0.02f;
                localLocomotion.Step(locomotionInput, dtSeconds, adsPresent, busy, lookYawDelta, lookPitchDelta);
                var moveOffset = localLocomotion.PositionOffset(shown, adsPresent, reducedMotion);
                var moveRotation = localLocomotion.RotationDegrees(shown, adsPresent, reducedMotion);

                Float3 sight = SightEyeFor(profile, shownSight);
                float scale = FirstPersonHandling.NearFieldScale(profile);
                var tuning = ViewTuningOverride?.Invoke(profile.DefinitionId);
                Float3 hipBias = tuning?.HipBias ?? FirstPersonHandling.NearFieldHipBias(profile);
                Vector3 hip = new Vector3(pose.RightHand.X, pose.RightHand.Y, pose.RightHand.Z);
                // Keep the stock behind the receiver clear of the camera near plane. These
                // camera-local offsets affect presentation only; ballistic origin stays authoritative.
                // Stronger near-field hip so rifle/pistol read with Bodycam mass without breaking ADS truth.
                hip += new Vector3(hipBias.X, hipBias.Y, hipBias.Z);
                // Scale the sight socket with near-field mass so TransformPoint still lands on the camera ray.
                Vector3 aligned = new Vector3(-sight.X * scale, -sight.Y * scale, hip.z);
                localWeapon.localScale = new Vector3(scale, scale, scale);
                // ADR-143: the gun travels to the sight on the same ease as the FOV and the view-model projection.
                float adsEase = AdsOpticVisual.OpticStrength(adsPresent);
                localWeapon.localPosition = Vector3.Lerp(hip, aligned, adsEase) + V(offset) + V(kick) + V(specialPos)
                    + V(moveOffset);
                float rotKick = FirstPersonHandling.RecoilRotationScale(adsPresent, reducedMotion);
                var composition = FirstPersonHandling.HipRotationDegrees(profile, adsEase);
                if (tuning.HasValue)
                {
                    float hipShare = 1f - adsEase;
                    var tuned = tuning.Value.HipRotationDegrees;
                    composition = new Float3(tuned.X * hipShare, tuned.Y * hipShare, tuned.Z * hipShare);
                }
                localWeapon.localRotation = Quaternion.Euler(
                    rotation.X + composition.X + specialRot.X + moveRotation.X + pose.RecoilPitch * Mathf.Rad2Deg * rotKick,
                    rotation.Y + composition.Y + specialRot.Y + moveRotation.Y + pose.RecoilYaw * Mathf.Rad2Deg * rotKick,
                    rotation.Z + composition.Z + specialRot.Z + moveRotation.Z);
                bool gun = FirstPersonWeaponMechanics.HasMagazinePart(profile);
                // Bolt/slide: reload choreography wins, then lock-back on an empty magazine, then the shot cycle.
                float cycle = reloadPose.CycleOverride01 >= 0f ? reloadPose.CycleOverride01
                    : gun && magazineEmpty ? 1f : localView.CycleOpen01;
                float trigger = gun && reload <= 0f ? localView.CycleOpen01 : 0f;
                PoseLocalHands(profile, shown, reloadPose, localView.SpecialSupportWrist, localView.SpecialSupportOpen, trigger);
                // ADR-111: one-handed knife; the grenade rests in the throwing hand and the support hand appears for the pin.
                bool supportVisible = FirstPersonSpecialActions.SupportHandVisible(shown, localView.Cooking, localView.CookSeconds);
                // ADR-129: the licensed arms replace the procedural gloves, whose hidden bones remain the targets.
                bool licensedArms = UseAuthoredBodies && EnsureFirstPersonArms(human);
                triggerHand!.enabled = !licensedArms;
                supportHand!.enabled = supportVisible && !licensedArms;
                if (licensedArms)
                {
                    PoseFirstPersonArms(profile, shown, reloadPose, localView.SpecialSupportWrist, localView.SpecialSupportOpen, trigger, supportVisible);
                    foreach (var renderer in fpArms!.Renderers) ApplyAmbient(renderer, visibility, true);
                }
                StepBladeTrail(shown, reducedMotion, dtSeconds);
                StepGrenadeArc(ProductAuthorityActionView.IsGrenadeSlot(shown) && localView.Cooking && !localView.Throwing,
                    profile.FuseSeconds - localView.CookSeconds);
                PoseLocalMechanicalParts(profile, reloadPose, cycle, reducedMotion);
                // Full scoped ADS uses the analytic scope overlay — hide the near-field mesh so the lens stays clean.
                // A released grenade hides only the prop; the hands finish the follow-through.
                var weaponRenderer = localWeapon.GetComponent<MeshRenderer>();
                weaponRenderer.enabled = !(ProductAuthorityActionView.IsGrenadeSlot(shown) && localView.HideHeldGrenade(human.Magazine));
                if (AdsOpticVisual.HideRifleViewModel(profile, adsPresent))
                {
                    localWeapon.gameObject.SetActive(false);
                    // Still posed on the sight line: the muzzle flash anchors to it so it shows in the scope lens.
                    localWeaponScopeHidden = true;
                }
                // The renderer set changes only when the weapon hierarchy does; rescanning it every frame allocated an array per frame.
                if (localWeapon.hierarchyCount != localLitHierarchyCount)
                {
                    localLitHierarchyCount = localWeapon.hierarchyCount;
                    localLitRenderers = localWeapon.GetComponentsInChildren<Renderer>(true);
                }
                // ADR-145: a licensed view model (the AK pilot) draws the gun and plays its own clips; JUST's arms ride its
                // arm bones. The procedural gun and the IK arms keep running underneath (sockets, metrics) but are hidden.
                bool licensedPilot = licensedArms && UseLicensedViewModels && fpsCamera != null && LicensedViewModel.Supports(profile.DefinitionId)
                    && localWeapon.gameObject.activeSelf;
                if (licensedPilot)
                {
                    var pack = LicensedViewPack.For(profile.DefinitionId)!;
                    if (!licensedViews.TryGetValue(pack.Weapon, out var created))
                    {
                        created = new LicensedViewModel(pack, fpsCamera!.transform,
                            Resources.Load<GameObject>(FirstPersonSkinFollower.SkinResource) ?? throw new InvalidOperationException("ADR-145: arms art missing."),
                            value => owned.Add(value));
                        licensedViews[pack.Weapon] = created;
                    }
                    if (licensedView != null && licensedView != created) licensedView.SetActive(false);
                    licensedView = created;
                    licensedView.SetActive(true);
                    // ADR-150: the mounted sight (collimator, scope) on the licensed rail; the gun's own irons otherwise.
                    licensedView.SetMountedSight(LicensedSightFor(profile.DefinitionId, shownSight));
                    float sprintBlend = localLocomotion.SprintBlend, hipShare = 1f - Mathf.Clamp01(adsPresent);
                    // A pack with its own run takes the procedural sprint carry back out of the locomotion layer.
                    float carryShare = pack.HasRun ? 1f : 0f;
                    var carryPosition = V(FirstPersonLocomotionPose.SprintCarryPosition(shown)) * carryShare;
                    var carryRotation = V(FirstPersonLocomotionPose.SprintCarryRotation(shown)) * carryShare;
                    var layerOffset = V(kick) + V(moveOffset) - carryPosition * sprintBlend;
                    var layerRotation = Quaternion.Euler(
                        moveRotation.X - carryRotation.x * sprintBlend * hipShare + pose.RecoilPitch * Mathf.Rad2Deg * rotKick,
                        moveRotation.Y - carryRotation.y * sprintBlend * hipShare + pose.RecoilYaw * Mathf.Rad2Deg * rotKick,
                        moveRotation.Z - carryRotation.z * sprintBlend * hipShare);
                    licensedView.Step(new LicensedViewInput(dtSeconds, adsPresent, locomotionInput.HorizontalSpeed, sprintBlend,
                        localHandling.IsSwitching ? -1f : reload, localHandling.EquipBlend, localHandling.IsSwitching, localShotPulse, magazineEmpty),
                        fpsCamera!.transform, layerOffset, layerRotation,
                        V(localLocomotion.WallPositionOffset(adsPresent, reducedMotion)), V(localLocomotion.WallRotationDegrees(adsPresent, reducedMotion)));
                    var licensedRenderers = licensedView.Renderers;
                    for (int r = 0; r < licensedRenderers.Count; r++) ApplyAmbient(licensedRenderers[r], visibility, true);
                    ApplyAmbient(licensedView.MountRenderer, visibility, true);
                    fpArms?.SetArmVisible(0, false); fpArms?.SetArmVisible(1, false);
                    foreach (var renderer in localLitRenderers) renderer.enabled = false;
                }
                else licensedView?.SetActive(false);
                Shooter.Presentation.Rendering.ViewModelProjection.SetModelFieldOfView(licensedPilot ? licensedView!.Pack.ViewModelFieldOfView : (float?)null, licensedPilot);
            }
            else if (localViewHuman.IsValid)
            {
                grenadeArc?.Step(false, default, default, default, default, 0f, 0f);
                localView.ResetForLife();
                localHandling.Reset(ProductAuthorityActionView.RifleSlot);
                localLocomotion.Reset();
                hasLookSample = false;
                localAdsPresentation = 0f;
                localVisibleWeaponSlot = ProductAuthorityActionView.RifleSlot;
                localVisibleSight = default;
                localViewHuman = default;
            }

            // ADR-129: the licensed arms show exactly when the view model does (alive, not hidden by a scope).
            if (fpArmsRoot != null) fpArmsRoot.SetActive(localWeapon != null && localWeapon.gameObject.activeSelf);
            RefreshReviewAggregates();
        }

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

        private void RefreshReviewAggregates()
        {
            aggregateMinArmClearance = float.MaxValue;
            aggregateMaxEyeSightError = 0f;
            reviewSampleCount = 0;
            foreach (var pair in avatars)
            {
                var avatar = pair.Value;
                if (!avatar.HasReviewMetrics || avatar.Corpse) continue;
                aggregateMinArmClearance = Mathf.Min(aggregateMinArmClearance, avatar.LastArmBodyClearance);
                aggregateMaxEyeSightError = Mathf.Max(aggregateMaxEyeSightError, avatar.LastEyeSightLineError);
                reviewSampleCount++;
            }
            if (reviewSampleCount == 0) aggregateMinArmClearance = float.NaN;
        }

        private void CreateAvatar(ActorLifecycleState state, bool corpse)
        {
            if (avatars.ContainsKey(state.EntityId.Value)) return;
            if (!visualsBound || motionRecipe == null || bodyMesh == null || weaponMeshes.Count == 0) return;

            byte slot = state.ActiveWeaponSlot;
            actions.SyncLifecycle(state.EntityId, slot, state.Alive && !corpse);
            if (TryReuseParked(state, corpse, slot)) return;
            var avatar = new Avatar
            {
                EntityId = state.EntityId,
                Team = state.Team,
                Corpse = corpse,
                WeaponSlot = slot,
                DeathCollapseActive = corpse,
                DeathPhase = corpse ? 0f : -1f,
                Root = new GameObject("Actor " + state.EntityId.Value).transform,
                Bones = new Transform[SoldierSkeleton.JointCount],
                // ADR-095 v6 shooting posture (rifle-validated sockets; per-profile sockets follow via SetVisualWeapon).
                Motion = new SoldierMotion(motionRecipe,new ShootingPosture()),
                PreviousFeet = state.Feet,
                DisplayedFeet = state.Feet,
                PreviousHealth = state.Health
            };
            avatar.Root.SetParent(transform, false);
            var skeleton = SoldierSkeleton.Definition;
            // ADR-124: the semantic bones stay (unrendered under an authored body) as the SoldierMotion upper-body task.
            for (int j = 0; j < SoldierSkeleton.JointCount; j++)
            {
                var definition = skeleton.Joints[j];
                var bone = new GameObject(SoldierSkeleton.Names[j]).transform;
                avatar.Bones[j] = bone;
                bone.SetParent(definition.ParentId == ushort.MaxValue ? avatar.Root : avatar.Bones[definition.ParentId], false);
                bone.localPosition = V(definition.LocalBindPosition);
                bone.localRotation = Quaternion.identity;
            }

            if (UseAuthoredBodies)
                avatar.Authored = CreateAuthoredBody(avatar.Root, state.EntityId.Value, state.Team);
            else
            {
                avatar.Body = avatar.Root.gameObject.AddComponent<SkinnedMeshRenderer>();
                avatar.Body.sharedMesh = bodyMesh;
                avatar.Body.bones = avatar.Bones;
                avatar.Body.rootBone = avatar.Bones[0];
                avatar.Body.sharedMaterials = state.Team == 1 ? team1Palette : team2Palette;
                avatar.Body.quality = SkinQuality.Bone4;
                avatar.Body.updateWhenOffscreen = true;
                avatar.Body.localBounds = new Bounds(new Vector3(0, 1, 0), new Vector3(4, 4, 4));
            }

            avatar.Weapon = new GameObject("Held weapon").transform;
            avatar.Weapon.SetParent(avatar.Root, false);
            avatar.WeaponFilter = avatar.Weapon.gameObject.AddComponent<MeshFilter>();
            avatar.WeaponRenderer = avatar.Weapon.gameObject.AddComponent<MeshRenderer>();
            avatar.MagazineFilter = CreateWeaponChild(avatar.Weapon, "Held magazine", out avatar.MagazinePart);
            avatar.MagazineRenderer = avatar.MagazinePart!.GetComponent<MeshRenderer>();
            avatar.CycleFilter = CreateWeaponChild(avatar.Weapon, "Held cycle", out avatar.CyclePart);
            avatar.CycleRenderer = avatar.CyclePart!.GetComponent<MeshRenderer>();
            avatar.SightFilter = CreateWeaponChild(avatar.Weapon, "Held sight", out avatar.SightPart);
            avatar.SightRenderer = avatar.SightPart!.GetComponent<MeshRenderer>();
            avatar.Sight = SightOf(state.EntityId, slot);
            DefinitionId createId = state.ActiveWeaponDefinition.IsValid
                ? state.ActiveWeaponDefinition
                : WeaponVisualProfiles.DefaultIdForSlot(slot);
            avatar.WeaponDefinition = createId;
            ApplyHeldWeaponVisual(avatar, createId, slot);
            ApplyLocalHumanShadowMode(avatar, state.EntityId.Equals(localHuman) && !corpse && state.Alive);

            avatars[state.EntityId.Value] = avatar;
            PoseAvatar(avatar, state, 0f, 0u);
        }

        /// <summary>
        /// ADR-106 distance LOD (presentation only): finest packaged LOD within 15 m, the next to 40 m, the coarsest
        /// beyond, never finer than the tier's own LOD; 1.5 m hysteresis keeps meshes from flickering at the boundary.
        /// </summary>
        private void SelectBodyLod(Avatar avatar)
        {
            float distance = fpsCamera != null ? Vector3.Distance(fpsCamera.transform.position, avatar.Root.position) : 0f;
            if (avatar.Authored != null)
            {
                int was = avatar.BodyLod < 0 ? bodyBaseLod : avatar.BodyLod;
                const float hysteresis = 1.5f;
                int tier = distance > 40f + (was >= 2 ? -hysteresis : hysteresis) ? 2 : distance > 15f + (was >= 1 ? -hysteresis : hysteresis) ? 1 : 0;
                avatar.BodyLod = Mathf.Max(tier, bodyBaseLod);
                avatar.Authored.SetLod(avatar.BodyLod);
                return;
            }
            if (avatar.Body == null || bodyLods[bodyBaseLod] == null) return;
            int current = avatar.BodyLod < 0 ? bodyBaseLod : avatar.BodyLod;
            float bias = 1.5f;
            int wanted = distance > 40f + (current >= 2 ? -bias : bias) ? 2 : distance > 15f + (current >= 1 ? -bias : bias) ? 1 : 0;
            wanted = Mathf.Clamp(wanted, bodyBaseLod, bodyLods.Length - 1);
            while (wanted > bodyBaseLod && bodyLods[wanted] == null) wanted--;
            if (wanted == avatar.BodyLod) return;
            avatar.BodyLod = wanted;
            avatar.Body.sharedMesh = bodyLods[wanted];
        }

        private void PoseAvatar(Avatar avatar, ActorLifecycleState state, float dtSeconds, uint completedTick, LocalMovementView? movement = null)
        {
            // ADR-154: frameSeconds steps what a deferred frame also stepped (root blend, reload clock); dtSeconds, which
            // includes the deferred frames, steps everything only a full pose advances (clips, gait, overlays).
            float frameSeconds = dtSeconds;
            dtSeconds += avatar.DeferredSeconds;
            avatar.DeferredSeconds = 0f;
            float speed = 0f;
            if (avatar.HasPrevious && !avatar.Corpse && state.Alive)
            {
                float dx = state.Feet.X - avatar.PreviousFeet.X;
                float dy = state.Feet.Y - avatar.PreviousFeet.Y;
                float dz = state.Feet.Z - avatar.PreviousFeet.Z;
                float dist = Mathf.Sqrt(dx * dx + dy * dy + dz * dz);
                avatar.Distance += dist;
                if (frameSeconds > 1e-4f) speed = Mathf.Clamp(dist / frameSeconds, 0f, 5.5f);
            }

            // Prefer authoritative motor speed/distance when the session view is available (stable gait).
            float slide = 0f;
            bool crouching = false;
            var locomotion = avatar.Locomotion;
            if (movement.HasValue && !avatar.Corpse && state.Alive)
            {
                var m = movement.Value;
                speed = Mathf.Clamp(m.HorizontalSpeedMetersPerSecond, 0f, 5.5f);
                avatar.Distance = m.LocomotionDistanceMeters;
                crouching = m.Stance == Stance.Crouching && !m.Sliding;
                // ADR-100: travel heading (side-steps/backpedal), airborne tuck, landing dip and eased slide.
                locomotion.Step(dtSeconds, true, m.Grounded, m.VerticalSpeedMetersPerSecond,
                    m.VelocityXMetersPerSecond, m.VelocityZMetersPerSecond, m.Sliding);
                slide = locomotion.Slide;
            }
            else
                locomotion.Reset();

            byte slot = state.ActiveWeaponSlot;
            DefinitionId weaponId = state.ActiveWeaponDefinition.IsValid
                ? state.ActiveWeaponDefinition
                : WeaponVisualProfiles.DefaultIdForSlot(slot);
            var heldProfile = WeaponVisualProfiles.Resolve(weaponId, slot);
            actions.SyncLifecycle(state.EntityId, slot, state.Alive && !avatar.Corpse);
            // A corpse keeps the sight it died with; the retired actor no longer reports one.
            DefinitionId heldSight = avatar.Corpse || !state.Alive ? avatar.Sight : SightOf(state.EntityId, slot);
            if (slot != avatar.WeaponSlot || !avatar.WeaponDefinition.Equals(weaponId) || !avatar.Sight.Equals(heldSight))
            {
                avatar.WeaponSlot = slot;
                avatar.WeaponDefinition = weaponId;
                avatar.Sight = heldSight;
                ApplyHeldWeaponVisual(avatar, weaponId, slot);
            }

            // Authority ReloadStarted/Completed only — never magazine decrease.
            if (!avatar.Corpse && state.Alive)
                avatar.ReloadPhase = actions.ResolveReloadPhase(state.EntityId, completedTick, frameSeconds);
            else
            {
                avatar.ReloadPhase = -1f;
                actions.SyncLifecycle(state.EntityId, slot, false);
            }
            // World cycle follows the same cosmetic close rate as the local FP spring.
            if (!avatar.Corpse && state.Alive && FirstPersonWeaponMechanics.HasCyclePart(heldProfile))
                avatar.CycleOpen = Mathf.MoveTowards(avatar.CycleOpen, 0f, dtSeconds / 0.09f);
            else
                avatar.CycleOpen = 0f;

            bool dying = avatar.Corpse || !state.Alive;
            if (dying)
            {
                if (!avatar.DeathCollapseActive)
                {
                    avatar.DeathCollapseActive = true;
                    avatar.DeathPhase = 0f;
                }
                else
                    avatar.DeathPhase = Mathf.Min(1f, avatar.DeathPhase + dtSeconds / SoldierMotion.DeathCollapseDurationSeconds);
                speed = 0f;
                slide = 0f;
            }

            // Reset only on first living pose or the first death-collapse frame (clears gait contacts).
            // A soldier that was skipped while hidden also resets: its old foot plants are no longer under it.
            bool reset = !avatar.HasPrevious || (dying && avatar.DeathPhase <= 1e-4f) || avatar.CulledFrames > 0;
            avatar.CulledFrames = 0;
            float yaw = state.AimYaw;
            float pitch = dying
                ? 0f
                : Mathf.Clamp(state.AimPitch, -SoldierMotion.MaxAimPitchRadians, SoldierMotion.MaxAimPitchRadians);
            float aimYaw = Mathf.Clamp(0f, -SoldierMotion.MaxAimYawRadians, SoldierMotion.MaxAimYawRadians);

            // Cosmetic root blend toward authoritative feet (hit capsules stay tick-snapped). ADR-112: the displayed root
            // first advances by the authoritative horizontal velocity, so a moving body no longer trails its hit
            // capsules by speed/18 m (0.3 m at sprint); the blend then only removes the per-tick stair-step.
            Float3 displayFeet = BlendDisplayedFeet(avatar, state, frameSeconds, movement, dying);
            avatar.DisplayedFeet = displayFeet;

            var input = new SoldierMotionInput(
                displayFeet,
                yaw,
                avatar.Distance,
                dying ? 0f : speed,
                crouching ? 1f : 0f,
                aimYaw,
                pitch,
                avatar.ReloadPhase,
                reset,
                dying ? avatar.DeathPhase : -1f,
                slide,
                dying ? float.NaN : locomotion.HeadingRadians,
                dying ? 0f : locomotion.Airborne,
                Mathf.Clamp(movement.HasValue ? movement.Value.VerticalSpeedMetersPerSecond : 0f, -30f, 30f),
                dying ? -1f : locomotion.Land);
            avatar.Root.position = V(displayFeet);
            SelectBodyLod(avatar);
            float visibility=AmbientVisibility?.Invoke(displayFeet)??1f;
            // Property blocks persist on the renderers across mesh, material and LOD swaps, so they are rewritten only
            // when this soldier's ambient value moves (it was a get/set round trip per renderer per frame).
            bool ambientDirty = !(Mathf.Abs(visibility - avatar.AppliedAmbient) < AmbientEpsilon);
            if (ambientDirty)
            {
                ApplyAmbient(avatar.Body,visibility);ApplyAmbient(avatar.WeaponRenderer,visibility);ApplyAmbient(avatar.MagazineRenderer,visibility);ApplyAmbient(avatar.CycleRenderer,visibility);ApplyAmbient(avatar.SightRenderer,visibility);
            }
            if(avatar.Contact==null)avatar.Contact=CreateContact(avatar.Root);
            avatar.Contact.SetActive(QualitySettings.GetQualityLevel()==0&&!dying);
            avatar.Contact.transform.position=V(new Float3(displayFeet.X,displayFeet.Y+.025f,displayFeet.Z));
            if(CollisionGround!=null)CollisionGround.ReferenceHeight=state.Feet.Y;
            footGround.Primary = CollisionGround;
            footGround.Height = state.Feet.Y;
            var pose = avatar.Motion.Evaluate(input, footGround);
            for (int j = 0; j < SoldierSkeleton.JointCount; j++)
                avatar.Bones[j].SetPositionAndRotation(V(pose.WorldPositions[j]), Q(pose.WorldRotations[j]));

            Float3 weaponPosition = pose.WeaponPosition;
            Quat weaponRotation = pose.WeaponRotation;
            if (heldProfile.Family != WeaponVisualFamily.PrimaryGun && !avatar.Corpse && state.Alive)
                weaponPosition = pose.WorldPositions[RightHandJoint];
            ApplyThirdPersonActionOverlay(avatar, slot, state.WeaponAction == WeaponAction.Cooking, dtSeconds, ref weaponPosition, ref weaponRotation);
            if (avatar.Authored != null)
            {
                // ADR-124: clips drive legs/hips/spine; the solved upper body and the weapon ride the authored chest.
                // ADR-129: world travel; the body measures it against its own (bladed) facing, not the aim.
                float travelYaw = dying ? float.NaN : locomotion.HeadingRadians;
                Vector3 shifted = V(weaponPosition);
                var grip = avatar.MeleeSeconds >= 0f || avatar.ThrowSeconds >= 0f ? SoldierGrip.None
                    : heldProfile.Family == WeaponVisualFamily.PrimaryGun ? SoldierGrip.Rifle
                    : heldProfile.Family == WeaponVisualFamily.Sidearm ? SoldierGrip.Pistol : SoldierGrip.None;
                // ADR-129: off a reload, the support palm wraps the held gun's own handguard socket.
                var support = grip == SoldierGrip.Rifle && avatar.ReloadPhase < 0f && weaponMeshes.TryGetValue(heldProfile.MeshAssetKey, out var heldSet) && heldSet.HasSupportSocket
                    ? new SupportSocket(V(heldSet.SupportAxis), heldSet.SupportRadius) : default;
                avatar.Authored.Pose(dtSeconds, dying ? 0f : speed, travelYaw, crouching || slide > .5f ? 1f : 0f, dying ? 0f : locomotion.Airborne, dying,
                    avatar.Bones, ref shifted, Q(weaponRotation), grip, support);
                weaponPosition = new Float3(shifted.x, shifted.y, shifted.z);
                if (ambientDirty)
                {
                    var authoredRenderers = avatar.Authored.Renderers;
                    for (int r = 0; r < authoredRenderers.Count; r++) ApplyAmbient(authoredRenderers[r], visibility);
                }
            }
            if (ambientDirty) avatar.AppliedAmbient = visibility;

            avatar.Weapon.SetPositionAndRotation(V(weaponPosition), Q(weaponRotation));
            avatar.Weapon.gameObject.SetActive(!avatar.Corpse && state.Alive);
            PoseHeldMechanicalParts(avatar, heldProfile, state.Magazine == 0);
            // Respawn / corpse flip keeps local FP body+weapon ShadowsOnly; applied only when the wanted mode changes.
            ApplyLocalHumanShadowMode(avatar, state.EntityId.Equals(localHuman) && !avatar.Corpse && state.Alive);

            Float3 sightLocal = SightEyeFor(heldProfile, avatar.Sight);
            avatar.LastArmBodyClearance = pose.ArmBodyClearanceMeters;
            avatar.LastEyeSightLineError = pose.EyeSightLineErrorMeters;
            avatar.LastLeftGripError = pose.LeftGripError;
            avatar.LastRightGripError = pose.RightGripError;
            avatar.LastPlantSlide = pose.PlantSlide;
            avatar.LastStockError = pose.RightStockErrorMeters;
            avatar.LastAimPitch = pitch;
            avatar.LastRightEye = pose.RightEyePosition;
            avatar.LastWeaponPosition = weaponPosition;
            Vector3 sightWorld = V(weaponPosition) + Q(weaponRotation) * V(sightLocal);
            avatar.LastSightWorld = new Float3(sightWorld.x, sightWorld.y, sightWorld.z);
            avatar.LastFeet = state.Feet;
            avatar.HasReviewMetrics = true;

            avatar.PreviousFeet = state.Feet;
            avatar.PreviousHealth = state.Health;
            avatar.HasPrevious = true;
            if (avatar.Authored != null && avatar.Team != state.Team)
            {
                var variant = avatar.Authored.Shape.Variant; byte team = state.Team;
                avatar.Authored.SetMaterials(m => RestyleAuthored(m, team, variant), (team == 1 ? team1Gear : team2Gear)!, (team == 1 ? team1Paint : team2Paint)!);
            }
            avatar.Team = state.Team;
            if (avatar.Body != null)
                avatar.Body.sharedMaterials = state.Team == 1 ? team1Palette : team2Palette;
            if (dying && avatar.DeathPhase >= 1f && (avatar.Authored == null || avatar.Authored.DeathSettled))
                avatar.Settled = true;
        }

        /// <summary>
        /// Cosmetic root for this frame: the displayed feet advance by the authoritative horizontal velocity, blend toward
        /// the authoritative feet and never drift more than a sprint tick away from them (teleports, stops).
        /// </summary>
        private static Float3 BlendDisplayedFeet(Avatar avatar, in ActorLifecycleState state, float dtSeconds, LocalMovementView? movement, bool dying)
        {
            Float3 displayFeet = state.Feet;
            if (avatar.HasPrevious && !dying && dtSeconds > 1e-4f)
            {
                Float3 from = avatar.DisplayedFeet;
                if (movement.HasValue)
                {
                    var mv = movement.Value;
                    from = new Float3(from.X + mv.VelocityXMetersPerSecond * dtSeconds, from.Y, from.Z + mv.VelocityZMetersPerSecond * dtSeconds);
                }
                float blend = Mathf.Clamp01(dtSeconds * 18f);
                displayFeet = new Float3(
                    Mathf.Lerp(from.X, state.Feet.X, blend),
                    Mathf.Lerp(from.Y, state.Feet.Y, blend),
                    Mathf.Lerp(from.Z, state.Feet.Z, blend));
                float ex = displayFeet.X - state.Feet.X, ez = displayFeet.Z - state.Feet.Z;
                float err = Mathf.Sqrt(ex * ex + ez * ez);
                const float maxError = 0.25f;
                if (err > maxError)
                    displayFeet = new Float3(state.Feet.X + ex * maxError / err, displayFeet.Y, state.Feet.Z + ez * maxError / err);
            }
            return displayFeet;
        }

        /// <summary>
        /// ADR-154 <see cref="PoseRateByDistance"/>: true when this living soldier in view is far enough to skip this
        /// frame's pose. Its root (and so its bones, weapon and gear) still follows the displayed feet, and the skipped
        /// time is kept for the next pose. A soldier that was hidden last frame, the local player and the dying are
        /// never deferred.
        /// </summary>
        private bool DeferDistantPose(Avatar avatar, in ActorLifecycleState state, float dtSeconds, uint completedTick, LocalMovementView? movement)
        {
            if (!PoseRateByDistance || !viewFrustumReady || avatar.Corpse || !state.Alive) return false;
            if (!avatar.HasPrevious || avatar.CulledFrames > 0 || avatar.EntityId.Equals(localHuman)) return false;
            // A weapon, slot or sight change is applied by the full pose; do not hold the old gun for a frame.
            if (state.ActiveWeaponSlot != avatar.WeaponSlot) return false;
            float distance = Vector3.Distance(viewEye, avatar.Root.position);
            int interval = PoseInterval(distance, localAdsPresentation > .3f);
            if (interval <= 1 || (poseFrame + (uint)avatar.EntityId.Value) % (uint)interval == 0) return false;

            float dt = float.IsFinite(dtSeconds) && dtSeconds > 0f ? dtSeconds : 0f;
            avatar.DeferredSeconds = Mathf.Min(avatar.DeferredSeconds + dt, .25f);
            if (!movement.HasValue)
            {
                float dx = state.Feet.X - avatar.PreviousFeet.X, dy = state.Feet.Y - avatar.PreviousFeet.Y, dz = state.Feet.Z - avatar.PreviousFeet.Z;
                avatar.Distance += Mathf.Sqrt(dx * dx + dy * dy + dz * dz);
            }
            var displayFeet = BlendDisplayedFeet(avatar, state, dt, movement, false);
            avatar.DisplayedFeet = displayFeet;
            avatar.Root.position = V(displayFeet);
            actions.SyncLifecycle(state.EntityId, state.ActiveWeaponSlot, true);
            avatar.ReloadPhase = actions.ResolveReloadPhase(state.EntityId, completedTick, dt);
            avatar.LastFeet = state.Feet;
            avatar.PreviousFeet = state.Feet;
            avatar.PreviousHealth = state.Health;
            return true;
        }

        /// <summary>
        /// <see cref="CullHiddenPoses"/>: true when this frame's full pose can be skipped. A settled corpse keeps its final
        /// pose. A living remote soldier that nothing drew last frame (Renderer.isVisible also counts shadow casting) only
        /// moves its root to the authoritative feet; its bones, weapon and gear are children of the root and follow it,
        /// so its bounds stay where it is and it is posed again on the frame it comes into view. The local player's own
        /// body (shadow-only) is always posed.
        /// </summary>
        private bool SkipHiddenPose(Avatar avatar, in ActorLifecycleState state, float dtSeconds, uint completedTick, LocalMovementView? movement)
        {
            bool dying = avatar.Corpse || !state.Alive;
            if (dying) return avatar.Settled;
            if (!avatar.HasPrevious || avatar.EntityId.Equals(localHuman)) return false;
            if (viewFrustumReady)
            {
                var relevance = PoseRelevance(avatar.Root.position);
                if (relevance == PoseNeed.InView) return false;
                // Shadow-only soldiers alternate frames by entity, so the cost halves and the shadow still moves.
                if (relevance == PoseNeed.ShadowOnly && ((poseFrame + (uint)avatar.EntityId.Value) & 1u) == 0) return false;
            }
            else if (AvatarDrawn(avatar)) return false;

            if (movement.HasValue)
                avatar.Distance = movement.Value.LocomotionDistanceMeters;
            else
            {
                float dx = state.Feet.X - avatar.PreviousFeet.X, dy = state.Feet.Y - avatar.PreviousFeet.Y, dz = state.Feet.Z - avatar.PreviousFeet.Z;
                avatar.Distance += Mathf.Sqrt(dx * dx + dy * dy + dz * dz);
            }
            avatar.DisplayedFeet = state.Feet;
            avatar.Root.position = V(state.Feet);
            actions.SyncLifecycle(state.EntityId, state.ActiveWeaponSlot, true);
            avatar.ReloadPhase = actions.ResolveReloadPhase(state.EntityId, completedTick, dtSeconds);
            avatar.LastFeet = state.Feet;
            avatar.PreviousFeet = state.Feet;
            avatar.PreviousHealth = state.Health;
            avatar.CulledFrames++;
            return true;
        }

        /// <summary>What a remote soldier's pose is needed for this frame (ADR-132).</summary>
        public enum PoseNeed : byte { Hidden, ShadowOnly, InView }

        // A soldier's posed body fits this box around its feet (crouch, sprint lean, a raised rifle, a falling corpse).
        private static readonly Vector3 PoseBoxCenter = new Vector3(0f, .95f, 0f);
        private static readonly Vector3 PoseBoxSize = new Vector3(2.4f, 2.3f, 2.4f);

        private void PrepareRelevance()
        {
            viewFrustumReady = false;
            if (!CullHiddenPoses || fpsCamera == null || !fpsCamera.isActiveAndEnabled) return;
            GeometryUtility.CalculateFrustumPlanes(fpsCamera, viewFrustum);
            viewEye = fpsCamera.transform.position;
            viewFrustumReady = true;
            var sun = RenderSettings.sun;
            shadowReachValid = sun != null && sun.isActiveAndEnabled && sun.shadows != LightShadows.None;
            if (!shadowReachValid) return;
            shadowReach = ShadowReach(sun!.transform.forward, PoseBoxSize.y, MaxShadowReachMeters);
        }

        /// <summary>
        /// Horizontal ground offset of the shadow tip of something <paramref name="height"/> tall under a light shining
        /// along <paramref name="lightForward"/>, clamped to <paramref name="maxReach"/> (a low sun's long shadows).
        /// </summary>
        public static Vector3 ShadowReach(Vector3 lightForward, float height, float maxReach)
        {
            float down = -lightForward.y;
            var flat = new Vector3(lightForward.x, 0f, lightForward.z);
            if (flat.sqrMagnitude < 1e-8f) return Vector3.zero;
            float length = down > 1e-3f ? height * flat.magnitude / down : maxReach;
            return flat.normalized * Mathf.Min(length, maxReach);
        }

        /// <summary>
        /// Frustum test of a soldier standing at <paramref name="feet"/>: its body box in view, else the box swept along
        /// its sun shadow in view (the shadow can still fall on screen), else hidden. Pure geometry; no renderer state,
        /// so a soldier behind the camera no longer counts as drawn just because it was rendered into a shadow cascade.
        /// </summary>
        public static PoseNeed Relevance(Plane[] frustum, Vector3 eye, Vector3 feet, Vector3 shadowReach, bool shadows)
        {
            var center = feet + PoseBoxCenter;
            if ((center - eye).sqrMagnitude <= AlwaysPoseMeters * AlwaysPoseMeters) return PoseNeed.InView;
            var body = new Bounds(center, PoseBoxSize);
            if (GeometryUtility.TestPlanesAABB(frustum, body)) return PoseNeed.InView;
            if (!shadows) return PoseNeed.Hidden;
            var swept = body;
            swept.Encapsulate(new Bounds(feet + shadowReach + new Vector3(0f, .2f, 0f), new Vector3(PoseBoxSize.x, .4f, PoseBoxSize.z)));
            return GeometryUtility.TestPlanesAABB(frustum, swept) ? PoseNeed.ShadowOnly : PoseNeed.Hidden;
        }

        private PoseNeed PoseRelevance(Vector3 feet) => Relevance(viewFrustum, viewEye, feet, shadowReach, shadowReachValid);

        private static bool AvatarDrawn(Avatar avatar)
        {
            if (avatar.Authored != null && avatar.Authored.AnyRendererVisible) return true;
            if (avatar.Body != null && avatar.Body.isVisible) return true;
            return avatar.WeaponRenderer != null && avatar.WeaponRenderer.enabled && avatar.WeaponRenderer.isVisible;
        }

        private void ApplyHeldWeaponVisual(Avatar avatar, DefinitionId weaponId, byte slot)
        {
            avatar.ShadowModeApplied = -1;
            var profile = WeaponVisualProfiles.Resolve(weaponId, slot);
            var meshDefinition=WeaponMeshCatalog.Require(profile.MeshAssetKey);
            // ADR-107: the head solves onto the mounted sight's line, not the bare rail.
            bool licensedGun = weaponMeshes.TryGetValue(profile.MeshAssetKey, out var heldSet) && heldSet.Licensed;
            if(meshDefinition.Recipe!=null)avatar.Motion.SetVisualWeapon(meshDefinition.Recipe,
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
                int index = slot * 2;
                if (triggerHand.sharedMesh != firstPersonHandMeshes[index])
                {
                    triggerHand.sharedMesh = firstPersonHandMeshes[index];
                    supportHand.sharedMesh = firstPersonHandMeshes[index + 1];
                    triggerHand.sharedMaterials = firstPersonHandMaterials;
                    supportHand.sharedMaterials = firstPersonHandMaterials;
                    for (int hand=0;hand<2;hand++)
                    {
                        var skeleton=handSkeletons[index+hand]!;
                        for(int j=0;j<FirstPersonHandRig.JointCount;j++)
                        {
                            var definition=skeleton.Joints[j]; var bone=handBones[hand][j];
                            bone.SetParent(definition.ParentId==ushort.MaxValue ? (hand==0?triggerHand.transform:supportHand.transform) : handBones[hand][definition.ParentId],false);
                            bone.localPosition=V(definition.LocalBindPosition); bone.localRotation=Q(definition.LocalBindRotation);
                        }
                    }
                }
                // ADR-102: the hand meshes are baked per slot for the classic rifle (handguard grip at z 340 mm) and
                // pistol; each gun moves the support hand onto its own left-hand-grip socket.
                supportHand.transform.localPosition = V(SupportHandShift(profile, slot));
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

        private static Float3 FindSocket(FrozenList<WeaponSocket> sockets, string id)
        {
            for (int i = 0; i < sockets.Count; i++)
                if (sockets[i].Id == id) return sockets[i].Position;
            return default;
        }

        private void DestroyAvatar(EntityId id)
        {
            if (!avatars.TryGetValue(id.Value, out var avatar)) return;
            avatars.Remove(id.Value);
            actions.Forget(id);
            if (CanPark(avatar))
            {
                // ADR-132: a corpse evicted for its owner's respawn is parked and reused by the next CreateAvatar.
                if (parkedAvatars.TryGetValue(id.Value, out var stale)) DisposeAvatarObjects(stale);
                avatar.Root.gameObject.SetActive(false);
                parkedAvatars[id.Value] = avatar;
                return;
            }
            DisposeAvatarObjects(avatar);
        }

        // ---- ADR-132 avatar pool: one parked body per entity, reused when that entity respawns on the same team ----

        private readonly Dictionary<ulong, Avatar> parkedAvatars = new Dictionary<ulong, Avatar>();

        /// <summary>Diagnostics and tests: avatars reused from the pool since the last ClearAll.</summary>
        public int ReusedAvatarCount { get; private set; }
        /// <summary>Diagnostics and tests: bodies currently parked.</summary>
        public int ParkedAvatarCount => parkedAvatars.Count;

        private bool CanPark(Avatar avatar) =>
            UseAuthoredBodies && avatar.Root != null && avatar.Authored != null && !avatar.Authored.IsFirstPersonArms &&
            !avatar.EntityId.Equals(localHuman);

        private static void DisposeAvatarObjects(Avatar avatar)
        {
            avatar.Authored?.Dispose();
            if (avatar.Root != null) DestroyObject(avatar.Root.gameObject);
        }

        private void ClearParkedAvatars()
        {
            foreach (var pair in parkedAvatars) DisposeAvatarObjects(pair.Value);
            parkedAvatars.Clear();
            ReusedAvatarCount = 0;
        }

        /// <summary>
        /// Builds a fresh per-life <see cref="Avatar"/> around a parked body's objects: the root, semantic bones,
        /// authored body (reset to its built state), held-weapon parts and contact quad. Every per-life field (motion,
        /// feet, health, death, review metrics, culling) starts exactly as a newly created avatar's.
        /// </summary>
        private bool TryReuseParked(ActorLifecycleState state, bool corpse, byte slot)
        {
            if (!parkedAvatars.TryGetValue(state.EntityId.Value, out var old)) return false;
            parkedAvatars.Remove(state.EntityId.Value);
            if (old.Team != state.Team || !CanPark(old) || motionRecipe == null)
            {
                DisposeAvatarObjects(old);
                return false;
            }
            var avatar = new Avatar
            {
                EntityId = state.EntityId,
                Team = state.Team,
                Corpse = corpse,
                WeaponSlot = slot,
                DeathCollapseActive = corpse,
                DeathPhase = corpse ? 0f : -1f,
                Root = old.Root,
                Bones = old.Bones,
                Body = old.Body,
                Authored = old.Authored,
                Weapon = old.Weapon,
                WeaponFilter = old.WeaponFilter,
                WeaponRenderer = old.WeaponRenderer,
                MagazinePart = old.MagazinePart,
                MagazineFilter = old.MagazineFilter,
                MagazineRenderer = old.MagazineRenderer,
                CyclePart = old.CyclePart,
                CycleFilter = old.CycleFilter,
                CycleRenderer = old.CycleRenderer,
                SightPart = old.SightPart,
                SightFilter = old.SightFilter,
                SightRenderer = old.SightRenderer,
                Contact = old.Contact,
                Motion = new SoldierMotion(motionRecipe, new ShootingPosture()),
                PreviousFeet = state.Feet,
                DisplayedFeet = state.Feet,
                PreviousHealth = state.Health
            };
            var skeleton = SoldierSkeleton.Definition;
            for (int j = 0; j < SoldierSkeleton.JointCount; j++)
            {
                avatar.Bones[j].localPosition = V(skeleton.Joints[j].LocalBindPosition);
                avatar.Bones[j].localRotation = Quaternion.identity;
            }
            avatar.Root.localPosition = Vector3.zero;
            avatar.Root.localRotation = Quaternion.identity;
            avatar.Authored!.ResetForRespawn();
            avatar.Weapon.localPosition = Vector3.zero;
            avatar.Weapon.localRotation = Quaternion.identity;
            avatar.Root.gameObject.SetActive(true);
            avatar.Sight = SightOf(state.EntityId, slot);
            DefinitionId createId = state.ActiveWeaponDefinition.IsValid
                ? state.ActiveWeaponDefinition
                : WeaponVisualProfiles.DefaultIdForSlot(slot);
            avatar.WeaponDefinition = createId;
            ApplyHeldWeaponVisual(avatar, createId, slot);
            ApplyLocalHumanShadowMode(avatar, false);
            avatars[state.EntityId.Value] = avatar;
            ReusedAvatarCount++;
            PoseAvatar(avatar, state, 0f, 0u);
            return true;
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
            // ADR-150: a skinned gun's slots take the skin's pinned texture sets (first and third person alike).
            var skin = weaponMeshKeys.TryGetValue(mesh, out var meshKey) ? WeaponSkins.ForMeshKey(meshKey) : null;
            if (skin != null)
                foreach (var slot in skin.Slots)
                {
                    if (slot.Slot >= palette.Length) continue;
                    if (!skinMaterials.TryGetValue((skin.Id, slot.Slot), out var dressed))
                    {
                        dressed = Shooter.Presentation.Rendering.ProductSurfaceMaterial.CreateWeaponSkin(
                            surfaceShader ?? throw new InvalidOperationException("Weapon skin requested before the surface shader is bound."),
                            slot, palette[slot.Slot].name + " skin " + skin.Id, value => owned.Add(value));
                        skinMaterials.Add((skin.Id, slot.Slot), dressed);
                    }
                    palette[slot.Slot] = dressed;
                }
            weaponPalettes.Add(mesh, palette);
            return palette;
        }

        /// <summary>ADR-150 review and tests: the materials a packaged weapon mesh is drawn with (its skin applied).</summary>
        public Material[] WeaponPaletteFor(string meshKey) =>
            weaponMeshes.TryGetValue(meshKey, out var set) ? WeaponPalette(set.Local ?? set.Held) : Array.Empty<Material>();

        private Mesh Upload(MeshData data, bool skin, SkeletonData? handSkeleton = null)
        {
            var mesh = Own(new Mesh { name = skin ? "Product soldier" : "Product weapon" });
            mesh.vertices = data.Positions.Select(V).ToArray();
            mesh.normals = data.Normals.Select(V).ToArray();
            mesh.tangents = data.Tangents.Select(t => new Vector4(t.X, t.Y, t.Z, t.W)).ToArray();
            mesh.uv = data.Uv.Select(t => new Vector2(t.X, t.Y)).ToArray();
            mesh.subMeshCount = data.Submeshes.Max(s => (int)s.MaterialSlot) + 1;
            for (int i = 0; i < data.Submeshes.Count; i++)
            {
                var sub = data.Submeshes[i];
                mesh.SetIndices(
                    data.Indices.Skip((int)sub.FirstIndex).Take((int)sub.IndexCount).Select(v => (int)v).ToArray(),
                    MeshTopology.Triangles,
                    sub.MaterialSlot);
            }
            if (skin || handSkeleton != null)
            {
                if (data.Joints == null || data.Weights == null)
                    throw new InvalidOperationException("Soldier mesh missing skin weights.");
                var weights = new BoneWeight[data.Positions.Count];
                for (int i = 0; i < weights.Length; i++)
                {
                    var j = data.Joints[i];
                    var w = data.Weights[i];
                    weights[i] = new BoneWeight
                    {
                        boneIndex0 = j.X, boneIndex1 = j.Y, boneIndex2 = j.Z, boneIndex3 = j.W,
                        weight0 = w.X, weight1 = w.Y, weight2 = w.Z, weight3 = w.W
                    };
                }
                mesh.boneWeights = weights;
                if(handSkeleton!=null)
                {
                    var positions=new Vector3[handSkeleton.Joints.Count];
                    for(int j=0;j<positions.Length;j++)
                    { var definition=handSkeleton.Joints[j]; positions[j]=V(definition.LocalBindPosition)+(definition.ParentId==ushort.MaxValue?Vector3.zero:positions[definition.ParentId]); }
                    mesh.bindposes=positions.Select(position=>Matrix4x4.TRS(position,Quaternion.identity,Vector3.one).inverse).ToArray();
                }
                else mesh.bindposes = Enumerable.Range(0, SoldierSkeleton.JointCount)
                    .Select(j => Matrix4x4.TRS(V(SoldierSkeleton.BindPositions[j]), Quaternion.identity, Vector3.one).inverse)
                    .ToArray();
            }
            mesh.RecalculateBounds();
            mesh.UploadMeshData(true);
            return mesh;
        }

        private AuthoredSoldierBody.Prototype SkinPrototypeFor(SoldierSkinCatalog catalog, SoldierSkinCatalog.Variant variant)
        {
            if (!skinPrototypes.TryGetValue(variant.Id, out var shape))
                skinPrototypes[variant.Id] = shape = AuthoredSoldierBody.Prepare(catalog, variant,
                    mesh => { var uploaded = Upload(mesh, false); prototypeOwned.Add(uploaded); return uploaded; }, value => prototypeOwned.Add(value));
            return shape;
        }

        /// <summary>ADR-124: one authored body for an actor, its variant picked deterministically within the team.</summary>
        private AuthoredSoldierBody CreateAuthoredBody(Transform root, ulong entityId, byte team)
        {
            var catalog = skinCatalog ?? throw new InvalidOperationException("ADR-124 soldier skin catalog not bound; no generated-body fallback.");
            var variant = catalog.Pick(entityId, team);
            var shape = SkinPrototypeFor(catalog, variant);
            return new AuthoredSoldierBody(catalog, shape, root, entityId, m => RestyleAuthored(m, team, variant), (team == 1 ? team1Gear : team2Gear)!, (team == 1 ? team1Paint : team2Paint)!);
        }

        /// <summary>
        /// ADR-124: uniform materials wear the team kit; every other authored material is rebuilt on the locked
        /// MapSurface shader from its own texture (skin materials take the variant's skin-tone texture) and colour, so
        /// actor ambient, fog and quality tiers stay one lighting model.
        /// </summary>
        private Material RestyleAuthored(Material source, byte team, SoldierSkinCatalog.Variant variant)
        {
            var palette = (team == 1 ? team1Palette : team2Palette)!;
            if (source == null) return palette[0];
            string name = source.name.Replace(" (Instance)", string.Empty);
            var solid = (team == 1 ? team1Solid : team2Solid)!;
            if (variant.UniformMaterials.Any(p => AuthoredSoldierBody.Matches(name, p))) return solid[0];
            if (variant.GearMaterials.Any(p => AuthoredSoldierBody.Matches(name, p))) return solid[1];
            Texture? skinTexture = variant.SkinMaterials.Any(p => AuthoredSoldierBody.Matches(name, p)) ? variant.SkinTexture : null;
            // ADR-159: a variant may wear another colour map on an authored material (the second team's camouflage).
            if (variant.BaseMaps.TryGetValue(name, out var baseMap)) skinTexture = baseMap;
            if (restyledMaterials.TryGetValue((source, skinTexture), out var cached)) return cached;
            var material = Own(new Material(surfaceShader!) { name = "Authored " + name });
            var texture = skinTexture != null ? skinTexture : source.HasProperty("_BaseMap") ? source.GetTexture("_BaseMap") : source.mainTexture;
            if (texture != null) material.SetTexture("_BaseMap", texture);
            var color = source.HasProperty("_BaseColor") ? source.GetColor("_BaseColor") : source.HasProperty("_Color") ? source.color : Color.white;
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_Smoothness", .25f);
            // ADR-159: an authored normal map carries over (cloth folds, pouches, helmet cover).
            var normal = source.HasProperty("_BumpMap") ? source.GetTexture("_BumpMap") : null;
            if (normal != null) { material.SetTexture("_BumpMap", normal); material.SetFloat("_BumpScale", 1f); material.EnableKeyword("_NORMALMAP"); }
            if (variant.DoubleSided) material.SetFloat("_Cull", (float)UnityEngine.Rendering.CullMode.Off);
            restyledMaterials[(source, skinTexture)] = material;
            return material;
        }

        /// <summary>
        /// ADR-132: the actor ambient travels in the renderer's shader user value (unity_RendererUserValue) instead of a
        /// MaterialPropertyBlock, so soldier, weapon and arm renderers stay on the SRP Batcher. Bit 31 marks an actor
        /// (MapSurface then skips the map AO volume and its surface detail); the low 16 bits carry the visibility.
        /// </summary>
        public static uint EncodeActorAmbient(float visibility) =>
            0x80000000u | (uint)Mathf.RoundToInt(Mathf.Clamp01(float.IsNaN(visibility) ? 1f : visibility) * 65535f);

        private static void ApplyAmbient(Renderer? renderer,float visibility,bool viewModel=false)
        {
            if(renderer==null)return;
            // The user value is declared on each renderer type, not on Renderer. ADR-142: first-person renderers also
            // carry the view-model bit, which gives them the view-model projection.
            uint value=EncodeActorAmbient(visibility);
            if(viewModel)value=Shooter.Presentation.Rendering.ViewModelProjection.Flag(value);
            if(renderer is SkinnedMeshRenderer skinned)skinned.SetShaderUserValue(value);
            else if(renderer is MeshRenderer mesh)mesh.SetShaderUserValue(value);
        }
        private GameObject CreateContact(Transform parent)
        {
            if(contactMesh==null)
            {
                contactMesh=Own(new Mesh{name="Numeric contact footprint"});contactMesh.vertices=new[]{new Vector3(-.42f,0,-.34f),new Vector3(-.42f,0,.34f),new Vector3(.42f,0,.34f),new Vector3(.42f,0,-.34f)};
                contactMesh.uv=new[]{new Vector2(0,0),new Vector2(0,1),new Vector2(1,1),new Vector2(1,0)};contactMesh.normals=new[]{Vector3.up,Vector3.up,Vector3.up,Vector3.up};contactMesh.tangents=new[]{new Vector4(1,0,0,1),new Vector4(1,0,0,1),new Vector4(1,0,0,1),new Vector4(1,0,0,1)};contactMesh.triangles=new[]{0,1,2,0,2,3};contactMesh.RecalculateBounds();
                contactMaterial=Own(new Material(Shader.Find("Shooter/ContactShadow")??throw new InvalidOperationException("Contact shadow shader missing.")));
            }
            var go=new GameObject("Low contact shadow"){layer=11};go.transform.SetParent(parent,false);go.AddComponent<MeshFilter>().sharedMesh=contactMesh;var renderer=go.AddComponent<MeshRenderer>();renderer.sharedMaterial=contactMaterial;renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;return go;
        }

        private Material FromPackaged(
            Shader shader,
            PackagedVisualPayloads visuals,
            string path,
            string label,
            float metallic = 0f,
            float smoothness = 0.2f)
        {
            var data = MapVisualClosure.DecodeMapMaterial(visuals, path);
            if(data.Width>1)
            {
                MaterialData? Companion(string plane)
                {
                    string companion=MapVisualClosure.MaterialCompanionPath(path,plane);
                    return visuals.Has(companion)?MapVisualClosure.DecodeMapMaterial(visuals,companion):null;
                }
                return ProductSurfaceMaterial.Create(shader,data,Companion("normal"),Companion("mask"),label,label.Contains("uniform")?4f:1f,value=>owned.Add(value),metallic,smoothness);
            }
            var material = Own(new Material(shader) { name = label });
            var mip0 = data.MipBytes[0];
            material.SetColor("_BaseColor", new Color(mip0[0] / 255f, mip0[1] / 255f, mip0[2] / 255f, mip0[3] / 255f));
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Smoothness", smoothness);
            return material;
        }

        /// <summary>
        /// Presentation-only kit accents after packaged load. Ally cyan-leaning olive/slate vs
        /// enemy coral-leaning desert/ochre; skin stays believable. Not solid flat blue.
        /// Does not change mesh topology, sockets, or generator recipes.
        /// </summary>
        private static void ApplyPresentationSoldierPalette(Material[] palette, bool team1)
        {
            if (palette == null || palette.Length < 4) return;
            if (team1)
            {
                // Olive/slate field kit with a cool cyan lean — readable allies without monochrome blue.
                SetLit(palette[0], new Color(.38f,.44f,.38f), 0.05f, 0.28f); // uniform
                SetLit(palette[1], new Color(0.10f, 0.14f, 0.15f), 0.28f, 0.40f); // gear / straps
                SetLit(palette[2], new Color(0.52f, 0.38f, 0.28f), 0f, 0.36f);    // skin
                SetLit(palette[3], new Color(0.08f, 0.18f, 0.20f), 0.58f, 0.76f); // goggles
            }
            else
            {
                // Desert/ochre opposing kit with coral warmth — readable enemies in sun and shade.
                SetLit(palette[0], new Color(1f,.85f,.65f), 0.05f, 0.26f); // uniform
                SetLit(palette[1], new Color(0.16f, 0.10f, 0.07f), 0.24f, 0.34f); // gear
                SetLit(palette[2], new Color(0.50f, 0.36f, 0.26f), 0f, 0.34f);    // skin
                SetLit(palette[3], new Color(0.20f, 0.09f, 0.06f), 0.52f, 0.70f); // goggles
            }
        }

        private static void SetLit(Material material, Color baseColor, float metallic, float smoothness)
        {
            material.SetColor("_BaseColor", baseColor);
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Smoothness", smoothness);
        }

        private static void ApplyLocalHumanShadowMode(Avatar avatar, bool shadowsOnly)
        {
            sbyte wanted = shadowsOnly ? (sbyte)1 : (sbyte)0;
            if (avatar.ShadowModeApplied == wanted) return;
            avatar.ShadowModeApplied = wanted;
            var mode = shadowsOnly
                ? UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly
                : UnityEngine.Rendering.ShadowCastingMode.On;
            if (avatar.Body != null) avatar.Body.shadowCastingMode = mode;
            avatar.Authored?.SetShadowMode(mode);
            if (avatar.WeaponRenderer != null) avatar.WeaponRenderer.shadowCastingMode = mode;
            if (avatar.MagazineRenderer != null) avatar.MagazineRenderer.shadowCastingMode = mode;
            if (avatar.CycleRenderer != null) avatar.CycleRenderer.shadowCastingMode = mode;
            if (avatar.SightRenderer != null) avatar.SightRenderer.shadowCastingMode = mode;
        }

        private static Vector3 V(Float3 v) => new Vector3(v.X, v.Y, v.Z);
        private static Quaternion Q(Quat q) => new Quaternion(q.X, q.Y, q.Z, q.W);

        private T Own<T>(T value) where T : UnityEngine.Object
        {
            owned.Add(value);
            return value;
        }

        private static void DestroyObject(UnityEngine.Object value)
        {
            if (Application.isPlaying) Destroy(value);
            else DestroyImmediate(value);
        }

        private void StepBladeTrail(byte shown, bool reducedMotion, float dtSeconds)
        {
            if (localWeapon == null) return;
            float strength = ProductAuthorityActionView.IsKnifeSlot(shown) && !reducedMotion
                ? FirstPersonSpecialActions.BladeTrailStrength(localView.MeleePhase01, localView.MeleeIsStab)
                : 0f;
            if (bladeTrail == null)
            {
                if (strength <= 0f || localWeapon.parent == null) return;
                bladeTrail = new Shooter.Presentation.Fx.KnifeBladeTrail(localWeapon.parent, localWeapon.gameObject.layer);
            }
            Vector3 edgeBase = localWeapon.TransformPoint(KnifeEdgeBase), edgeTip = localWeapon.TransformPoint(KnifeEdgeTip);
            var licensed = LicensedView;
            if (licensed != null)
            {
                // ADR-149: the licensed knife's measured tip, and a point a third of the way back toward its grip bone.
                edgeTip = licensed.MuzzleWorld;
                edgeBase = Vector3.Lerp(edgeTip, licensed.WeaponBone.position, .35f);
            }
            bladeTrail.Step(Shooter.Presentation.Rendering.ViewModelProjection.Apparent(edgeBase),
                Shooter.Presentation.Rendering.ViewModelProjection.Apparent(edgeTip), strength, dtSeconds); // ADR-142
        }

        private const int ChestJoint = 4, RightUpperArmJoint = 12;

        /// <summary>
        /// ADR-111: knife cut and overhand throw for other players, layered on the solved pose by swinging the right
        /// arm (upper arm, forearm, hand) and the held prop about the shoulder. Presentation only.
        /// </summary>
        private void ApplyThirdPersonActionOverlay(Avatar avatar, byte slot, bool cooking, float dtSeconds, ref Float3 weaponPosition, ref Quat weaponRotation)
        {
            float dt = float.IsFinite(dtSeconds) && dtSeconds > 0f ? dtSeconds : 0f;
            Quaternion swing = Quaternion.identity;
            var chest = avatar.Bones[ChestJoint].rotation;
            Vector3 up = chest * Vector3.up, right = chest * Vector3.right;
            if (avatar.MeleeSeconds >= 0f)
            {
                float t = avatar.MeleeSeconds / FirstPersonSpecialActions.MeleeDurationSeconds;
                avatar.MeleeSeconds += dt;
                if (t >= 1f || !ProductAuthorityActionView.IsKnifeSlot(slot)) avatar.MeleeSeconds = -1f;
                else
                {
                    float side = (avatar.MeleeSwings & 1u) == 1u ? 1f : -1f;
                    // Cock out and up, then cut across the body and recover.
                    float yaw = t < .15f ? Mathf.Lerp(0f, 40f, t / .15f)
                        : t < .40f ? Mathf.Lerp(40f, -70f, Mathf.SmoothStep(0f, 1f, (t - .15f) / .25f))
                        : Mathf.Lerp(-70f, 0f, Mathf.SmoothStep(0f, 1f, (t - .40f) / .60f));
                    float lift = Mathf.Sin(Mathf.Clamp01(t / .4f) * Mathf.PI) * -25f;
                    swing = Quaternion.AngleAxis(yaw * side, up) * Quaternion.AngleAxis(lift, right);
                }
            }
            else if (avatar.ThrowSeconds >= 0f)
            {
                const float duration = .45f;
                float t = avatar.ThrowSeconds / duration;
                avatar.ThrowSeconds += dt;
                if (t >= 1f) avatar.ThrowSeconds = -1f;
                else
                {
                    // Overhand: arm swings from behind the head forward and down through the release.
                    float pitch = t < .45f ? Mathf.Lerp(-120f, 30f, Mathf.SmoothStep(0f, 1f, t / .45f))
                        : Mathf.Lerp(30f, 0f, Mathf.SmoothStep(0f, 1f, (t - .45f) / .55f));
                    swing = Quaternion.AngleAxis(pitch, right);
                }
            }
            else if (ProductAuthorityActionView.IsGrenadeSlot(slot) && cooking)
            {
                // Cooking: the grenade arm is cocked back behind the head, ready to throw.
                swing = Quaternion.AngleAxis(-120f, right);
            }
            if (swing == Quaternion.identity) return;
            Vector3 pivot = avatar.Bones[RightUpperArmJoint].position;
            for (int j = RightUpperArmJoint; j <= RightHandJoint; j++)
            {
                var bone = avatar.Bones[j];
                bone.SetPositionAndRotation(pivot + swing * (bone.position - pivot), swing * bone.rotation);
            }
            var wp = pivot + swing * (V(weaponPosition) - pivot);
            var wr = swing * Q(weaponRotation);
            weaponPosition = new Float3(wp.x, wp.y, wp.z);
            weaponRotation = new Quat(wr.x, wr.y, wr.z, wr.w);
        }

        private void StepGrenadeArc(bool cooking, float fuseSecondsLeft)
        {
            if (fpsCamera == null) return;
            if (grenadeArc == null)
            {
                if (!cooking) return;
                grenadeArc = new Shooter.Presentation.Fx.GrenadeArcPresenter(transform, Shooter.Presentation.Fx.AnalyticFxPresenter.VisualLayer);
            }
            var cam = fpsCamera.transform;
            grenadeArc.Step(cooking, cam.position, cam.forward, cam.right, cam.up, fuseSecondsLeft, Time.unscaledTime);
        }

        private void OnDestroy()
        {
            ClearAll();
            grenadeArc?.Dispose();
            grenadeArc = null;
            bladeTrail?.Dispose();
            bladeTrail = null;
            if (localWeapon != null) DestroyObject(localWeapon.gameObject);
            for (int i = 0; i < owned.Count; i++)
                if (owned[i] != null) DestroyObject(owned[i]);
            owned.Clear();
            skinPrototypes.Clear();
            for (int i = 0; i < prototypeOwned.Count; i++)
                if (prototypeOwned[i] != null) DestroyObject(prototypeOwned[i]);
            prototypeOwned.Clear();
        }
    }
}
