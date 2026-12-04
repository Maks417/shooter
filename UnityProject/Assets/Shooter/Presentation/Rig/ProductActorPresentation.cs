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
    public sealed partial class ProductActorPresentation : MonoBehaviour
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
        // ADR-106: the coarsest-allowed authored body LOD of the bound quality tier; distance picks from there.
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
        private WeaponSockets? motionRecipe;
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
        private Transform? triggerHand;
        private Transform? supportHand;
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
        private int boundHandIndex = -1;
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
            var collimator = WeaponSightMounts.EyeFor(mountKind, "collimator");
            return new Vector3(0f, collimator.Y - CollimatorEyeAboveRail, collimator.Z + CollimatorEyeBehindRail);
        }

        /// <summary>
        /// ADR-153: a mounted sight's eye on a mount kind, in the procedural gun's weapon space: a licensed optic's own eye
        /// on that kind's rail, else the ADR-107 sight's.
        /// </summary>
        private static Vector3 MountedSightEye(string mountKind, string sight)
        {
            var licensed = LicensedSights.ForSight(sight);
            return licensed != null ? ProceduralRail(mountKind) + V(licensed.Eye) : V(WeaponSightMounts.EyeFor(mountKind, sight));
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
            motionRecipe = WeaponMeshCatalog.Require(WeaponVisualProfiles.MeshKeyRifle).Sockets
                ?? throw new InvalidOperationException("The rifle definition must name its sockets.");

            localWeapon = new GameObject("Local FP weapon").transform;
            localWeapon.SetParent(fpsCamera!.transform, false);
            localWeapon.gameObject.AddComponent<MeshFilter>();
            localWeapon.gameObject.AddComponent<MeshRenderer>();
            localMagazineFilter = CreateWeaponChild(localWeapon, "FP magazine", out localMagazine);
            localFreshMagazineFilter = CreateWeaponChild(localWeapon, "FP fresh magazine", out localFreshMagazine);
            localFreshMagazine.gameObject.SetActive(false);
            localCycleFilter = CreateWeaponChild(localWeapon, "FP cycle", out localCycle);
            localSightFilter = CreateWeaponChild(localWeapon, "FP sight", out localSight);
            Transform CreateHand(string name, int handIndex)
            {
                var hand = new GameObject(name).transform;
                hand.SetParent(localWeapon, false);
                for (int j = 0; j < FirstPersonHandRig.JointCount; j++)
                {
                    var bone = new GameObject("FP joint " + j).transform;
                    bone.SetParent(hand, false); handBones[handIndex][j] = bone;
                }
                return hand;
            }
            triggerHand = CreateHand("FP trigger hand rig", 0);
            supportHand = CreateHand("FP support hand rig", 1);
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
            contactMesh=null;contactMaterial=null;weaponMeshes.Clear();sightMeshes.Clear();weaponPalettes.Clear();licensedPropPalettes.Clear();licensedSightArt.Clear();
            weaponMaterials=Array.Empty<Material>();team1Palette=null;team2Palette=null;boundHandIndex=-1;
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
                bodyBaseLod = soldierLod;
                weaponMeshes.Clear();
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
                    // ADR-152/153, ADR-160: a licensed model draws every gun, the knife and the grenade in every hand,
                    // dropped and in flight, with its own pinned textures, and traces the HUD and kill-feed icon. A gun
                    // brings its own magazine and cycle part.
                    var licensedProp = LicensedProps.ForMeshKey(source.MeshKey)
                        ?? throw new InvalidOperationException("No licensed model is defined for weapon mesh key " + source.MeshKey + ".");
                    var licensedArt = LicensedPropMesh.Load(licensedProp, value => owned.Add(value));
                    set.Held = set.Local = licensedArt.Mesh;
                    licensedPropPalettes[licensedArt.Mesh] = licensedArt.Materials;
                    if (licensedArt.Magazine != null) { set.Magazine = licensedArt.Magazine; licensedPropPalettes[licensedArt.Magazine] = licensedArt.MagazineMaterials!; }
                    if (licensedArt.Cycle != null) { set.Cycle = licensedArt.Cycle; licensedPropPalettes[licensedArt.Cycle] = licensedArt.CycleMaterials!; }
                    var silhouetteParts = new List<MeshData> { licensedArt.Silhouette };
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
                            if (licensedProp.Rail is Float3 rail) sightData = Shifted(sightData, V(rail) - ProceduralRail(factory.MountKind));
                            silhouetteParts.Add(sightData);
                        }
                        break;
                    }
                    // ADR-085: HUD weapon icons are traced from these same meshes.
                    silhouettes.Add(new WeaponSilhouetteSource(source.MeshKey, WeaponSilhouetteSource.SpanFor(source.MeshKey), silhouetteParts));
                    if (licensedProp.IsGun)
                    {
                        // ADR-153: the licensed gun's own points replace the recipe's sockets: the trigger hand keeps the
                        // recipe grip (the model is placed so its pistol grip sits there), the rest come from the definition.
                        var trigger = source.Sockets != null ? source.Sockets.Grip : default;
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
                    weaponMeshes[source.MeshKey] = set;
                    yield return 0;
                }
                Shooter.Presentation.Session.UiIconAtlas.RegisterWeapons(silhouettes);
                for (byte slot = 0; slot < 4; slot++)
                    for (int hand = 0; hand < 2; hand++)
                        handSkeletons[slot * 2 + hand] = MapVisualClosure.DecodeFirstPersonHandSkeleton(visuals, slot, hand == 1);
                boundHandIndex = -1;
                yield return 0;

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
                if (skinCatalog == null) skinCatalog = SoldierSkinCatalog.Load();

                Material NearFieldSurface(string path, string label) => Shooter.Presentation.Rendering.ProductSurfaceMaterial.Create(
                    shader, MapVisualClosure.DecodeMapMaterial(visuals, path),
                    MapVisualClosure.DecodeMapMaterial(visuals, MapVisualClosure.MaterialCompanionPath(path, "normal")),
                    MapVisualClosure.DecodeMapMaterial(visuals, MapVisualClosure.MaterialCompanionPath(path, "mask")),
                    label, 1f / FirstPersonSurfaceBaker.TileMeters, value => owned.Add(value));
                rifleMetal = NearFieldSurface(MapVisualClosure.FirstPersonSurfacePaths[0], "Product coated weapon metal");
                yield return 0;
                riflePolymer = NearFieldSurface(MapVisualClosure.FirstPersonSurfacePaths[1], "Product stippled polymer");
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

                weaponPalettes.Clear();
                visualsBound = true;complete=true;
                ApplyLocalWeaponVisual(WeaponVisualProfiles.DefaultIdForSlot(ProductAuthorityActionView.RifleSlot), ProductAuthorityActionView.RifleSlot);
                Debug.Log("SHOOTER_PRODUCT_ACTOR_VIEW packaged visuals ready profile=" + visuals.Profile +
                          " soldierLod=" + soldierLod + " weaponLod=" + weaponLod);
                // Prepare every skin variant during the load. A variant is picked per life, so a variant first seen on
                // a mid-match respawn otherwise ran its whole mesh preparation (bake, smoothing, normals) in a match frame.
                if (!showcase && skinCatalog != null)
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
            finally { if(!complete&&epoch==packagedBindEpoch){visualsBound=false;weaponMeshes.Clear();} }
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
                // ADR-129: the licensed arms are solved onto the hand skeleton, which is never drawn itself.
                bool licensedArms = EnsureFirstPersonArms(human);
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
