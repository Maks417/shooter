using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using Shooter.Bootstrap.Release;
using Shooter.Content.Maps;
using Shooter.Contracts;
using Shooter.Game.Contracts;
using Shooter.Game.Session;
using Shooter.Generation;
using Shooter.Generation.Environment;
using Shooter.Simulation;
using Shooter.World;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Shooter.Bootstrap
{
    public sealed class FoundationEntry : MonoBehaviour
    {
#if UNITY_SERVER
        public const bool IsServer = true;
#else
        public const bool IsServer = false;
#endif
        private readonly Stopwatch monotonic = new Stopwatch();
        private ISimulation simulation;
        private UnityWorldQueries world;
        private UnityNavigation navigation;
        private FixedTickClock clock;
        private Action<uint> tickAction;
        private Action<FoundationEntry> viewFactory;
        private long previousTimestamp;
        private double smokeSeconds;
        private bool reportedOverload;
        private bool diagnosticMode;
        private OfflineGameSession productSession;
        private CompoundMapRuntime productMap;
        private IMapCatalog? productCatalog;
        private StaticMapCatalog? productStaticCatalog;
        private VerifiedMapPackageStore? productPackageStore;
        private Func<uint, LocalPlayerCommand?> productHumanSampler;
        private bool hasApplicationFocus = true;
        private string contentRecoveryDetail = "";
        public bool Ready { get; private set; }
        public bool Failed { get; private set; }
        public bool ProductMode => !diagnosticMode;
        /// <summary>True when packaged content/toolchain failed before shell; recovery UI owns return path.</summary>
        public bool ContentRecoveryRequired { get; private set; }
        public string ContentRecoveryDetail => contentRecoveryDetail;
        public OfflineGameSession ProductSession => productSession;
        /// <summary>Read-only package-load seam for product presentation (T055/T056). Presentation must not mutate collision.</summary>
        public CompoundMapRuntime? ProductMap => productMap;
        /// <summary>Release catalog for shell setup (T059). Shell owns match Start; Bootstrap only prepares services.</summary>
        public IMapCatalog ProductCatalog =>
            productCatalog ?? throw new InvalidOperationException("Product catalog is only available after verified content load.");
        public double LastElapsedSeconds { get; private set; }
        public double TickDebtSeconds => clock == null ? 0 : clock.DebtSeconds;
        public int LastAdvanceTicks => clock == null ? 0 : clock.LastAdvanceTicks;
        public uint CompletedTicks => clock == null ? 0 : clock.NextTick;
        public long LastStepAllocatedBytes { get; private set; }
        public double LastStepMilliseconds { get; private set; }
        public event Action<uint, double, long> StepCompleted;
        public event Action<Exception> SessionFailed;

        public void InstallView(Action<FoundationEntry> factory)
        {
            if (Ready || viewFactory != null || IsServer) throw new InvalidOperationException("Invalid client composition order");
            viewFactory = factory ?? throw new ArgumentNullException(nameof(factory));
        }

        public void InstallProductHumanSampler(Func<uint, LocalPlayerCommand?> sampler)
        {
            productHumanSampler = sampler ?? throw new ArgumentNullException(nameof(sampler));
        }

        public GameOperationResult PauseProduct()
        {
            if (diagnosticMode || productSession == null)
                return new GameOperationResult(GameErrorCode.Busy, "no-product-session", "No product session is active.");
            var result = productSession.Pause();
            if (result.Succeeded) SuspendProductClock(true);
            return result;
        }

        public GameOperationResult ResumeProduct()
        {
            if (diagnosticMode || productSession == null)
                return new GameOperationResult(GameErrorCode.Busy, "no-product-session", "No product session is active.");
            var result = productSession.Resume();
            if (result.Succeeded) SuspendProductClock(false);
            return result;
        }

        /// <summary>Re-probe packaged content after operator repair without quitting (recovery screen Retry).</summary>
        public bool TryRecoverProductContent(out string diagnostic)
        {
            diagnostic = contentRecoveryDetail;
            if (diagnosticMode) { diagnostic = "diagnostic-mode"; return false; }
            try
            {
                if (!TryBindProductContent(out diagnostic))
                {
                    ContentRecoveryRequired = true;
                    contentRecoveryDetail = diagnostic;
                    return false;
                }
                ContentRecoveryRequired = false;
                contentRecoveryDetail = "";
                diagnostic = "ok";
                return true;
            }
            catch (Exception error)
            {
                ContentRecoveryRequired = true;
                contentRecoveryDetail = error.Message;
                diagnostic = error.Message;
                return false;
            }
        }

        private void Start()
        {
            try
            {
                Physics.simulationMode = SimulationMode.Script;
                hasApplicationFocus = IsServer || Application.isFocused;
                if (IsServer) Application.targetFrameRate = 60;
                smokeSeconds = double.Parse(CommandLine("-shooterSmokeSeconds", "0"), CultureInfo.InvariantCulture);
                if (smokeSeconds < 0 || smokeSeconds > 30 || double.IsNaN(smokeSeconds)) throw new ArgumentException("Invalid smoke duration");
                string benchmarkWorkload = CommandLine("-shooterBenchmark", "");
                bool productTdmBenchmark = ProductTdmWorkloads.IsProductWorkload(benchmarkWorkload);
                diagnosticMode = smokeSeconds > 0 || CommandLine("-shooterDiagnostic", "0") == "1"
                    || CommandLine("-shooterContentGallery", "").Length != 0
                    || CommandLine("-shooterSoldierGallery", "").Length != 0
                    || (benchmarkWorkload.Length != 0 && !productTdmBenchmark);

                if (diagnosticMode) StartDiagnostic();
                else StartProduct();

                // ADR-046: only the normal offline product client recovers from a hitch; diagnostics, benchmarks
                // and failure injection keep the fatal retained-debt overload.
                clock = new FixedTickClock(IsServer, !IsServer && !diagnosticMode && benchmarkWorkload.Length == 0);
                clock.SetSuspended(!CanAdvanceProduct());
                // Measurement-only: the IL2CPP allocation hook re-enters itself when Unity first attaches a native
                // thread (e.g. the audio thread), overflowing that thread's stack. Normal play never installs it.
                if (benchmarkWorkload.Length != 0) AllocationMeter.Initialize();
                tickAction = Step;
                if (!IsServer)
                {
                    if (viewFactory == null) throw new InvalidOperationException("Client presentation factory is missing");
                    viewFactory(this);
                }
                monotonic.Start();
            }
            catch (Exception error) { Fail(error); }
        }

        private void StartDiagnostic()
        {
            CreateSolid("Harness floor", new Vector3(0, -.05f, 0), new Vector3(10, .1f, 10), 1, 100);
            CreateSolid("Harness box", new Vector3(0, .5f, 0), Vector3.one, 2, 101);
            Physics.SyncTransforms();
            world = new UnityWorldQueries(1);
            navigation = new UnityNavigation(1, _ => null);
            simulation = new CombatHarnessSimulation(world);
            CompositionPolicy.RequireReal(world, navigation, simulation);
            Debug.Log("SHOOTER_COMPOSITION mode=diagnostic");
        }

        private void StartProduct()
        {
            if (!TryBindProductContent(out string diagnostic))
            {
                ContentRecoveryRequired = true;
                contentRecoveryDetail = diagnostic;
                Debug.LogWarning("SHOOTER_COMPOSITION mode=product contentRecovery=1 detail=" + diagnostic);
                return;
            }
            ContentRecoveryRequired = false;
            contentRecoveryDetail = "";
            // T059: launch to main menu with no active match. Shell owns BeginLoad/Start/replay.
            Debug.Log("SHOOTER_COMPOSITION mode=product shellOwned=1 phase=Stopped");
        }

        private bool TryBindProductContent(out string diagnostic)
        {
            diagnostic = "ok";
#if UNITY_EDITOR
            bool editor = true;
#else
            bool editor = false;
#endif
            string installRoot = PackagedContentLayout.InstallRootFromDataPath(Application.dataPath, editor);
            string lockDefault = PackagedContentLayout.DefaultToolchainLock(installRoot);
            string lockPath = CommandLine("-shooterToolchainLock", lockDefault);
            lockPath = Path.GetFullPath(lockPath);
            if (!File.Exists(lockPath))
            {
                diagnostic = ReleasePackagePolicy.CorruptContentRecoveryMessage + " Missing toolchain lock: " + lockPath;
                return false;
            }

            var toolchain = ContentIdentity.Hash(File.ReadAllBytes(lockPath));
            string mapDefault = PackagedContentLayout.ResolveMapCache(installRoot, allowEditorArtifactsFallback: editor);
            string mapCache = CommandLine("-shooterMapCache", mapDefault);
            mapCache = Path.GetFullPath(mapCache);
            if (!Directory.Exists(mapCache))
            {
                diagnostic = ReleasePackagePolicy.CorruptContentRecoveryMessage + " Missing map package cache: " + mapCache;
                return false;
            }

            if (!StaticMapCatalog.TryLoadPublished(mapCache, toolchain, out var catalog, out string catalogDiagnostic))
            {
                diagnostic = ReleasePackagePolicy.CorruptContentRecoveryMessage + " Catalog: " + catalogDiagnostic;
                return false;
            }

            // Dispose prior bind when Retry succeeds after a failed first attempt.
            productSession?.Dispose();
            productMap?.Dispose();
            productSession = null!;
            productMap = null!;
            productPackageStore = null;
            productStaticCatalog = null;
            productCatalog = catalog;
            productStaticCatalog = catalog;

            var packageStore = new VerifiedMapPackageStore(
                mapCache,
                toolchain,
                catalog.GameplayRootHashes,
                catalog.LowVisualRootHashes,
                catalog.BalancedVisualRootHashes,
                catalog.HighVisualRootHashes);
            productPackageStore = packageStore;
            productMap = new CompoundMapRuntime(transform, packageStore, id =>
            {
                if (!catalog.TryGet(id, out var catalogEntry)) throw new InvalidOperationException("Unknown map " + id.Value);
                return catalogEntry.GameplayRootHash;
            });
            // Product bots must never idle when a native NavMesh query misses: packaged NVB1 graph answers (counted as FallbackComplete).
            productMap.AllowPackagedPathFallback = true;
            productSession = new OfflineGameSession(catalog, (_, __) => productMap, allowFakeMapRuntime: false);
            CompositionPolicy.RequireReal(productMap);
            return true;
        }

        /// <summary>Load verified visual closure for the active map and quality tier. Never regenerates.</summary>
        public bool TryGetVerifiedVisuals(out PackagedVisualPayloads visuals, out string diagnostic)
        {
            visuals = default!;
            diagnostic = "missing";
            if (productPackageStore == null || productStaticCatalog == null || productMap?.LoadedPackage == null)
            {
                diagnostic = "product-visual-store-missing";
                return false;
            }
            string mapId = productMap.LoadedPackage.Value.MapId;
            if (!productStaticCatalog.TryGet(new MapId(mapId), out var entry))
            {
                diagnostic = "unknown-map";
                return false;
            }
            string profile = QualityTierToVisualProfile(QualitySettings.GetQualityLevel());
            ContentId root = profile == "high" ? entry.HighVisualRootHash
                : profile == "balanced" ? entry.BalancedVisualRootHash
                : entry.LowVisualRootHash;
            return productPackageStore.TryLoadVisual(new MapId(mapId), profile, root, out visuals, out diagnostic);
        }

        /// <summary>Immutable package reads only: safe for the menu IO worker, with no Unity API or live-world access.</summary>
        public bool TryLoadMenuVisuals(MapId map, out PackagedVisualPayloads visuals, out string diagnostic)
        {
            visuals = default!;
            var store = productPackageStore;
            var catalog = productStaticCatalog;
            if (store == null || catalog == null || !catalog.TryGet(map, out var entry))
            {
                diagnostic = "menu-visual-catalog-missing";
                return false;
            }
            return store.TryLoadVisual(map, "low", entry.LowVisualRootHash, out visuals, out diagnostic);
        }

        public static string QualityTierToVisualProfile(int qualityTier) =>
            qualityTier >= 2 ? "high" : qualityTier == 1 ? "balanced" : "low";

        /// <summary>Bind actor feet lookup after a shell-owned map load (T056/T059).</summary>
        public void WireProductMapActors()
        {
            if (productMap == null || productSession == null) return;
            productMap.ActorLocator = id =>
            {
                if (productSession.Lifecycle != null && productSession.Lifecycle.TryGetActorState(id, out var state))
                    return state.Feet;
                return null;
            };
        }

        public static string CommandLine(string name, string fallback)
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++) if (args[i] == name)
            { if (i + 1 >= args.Length) throw new ArgumentException("Missing " + name); return args[i + 1]; }
            return fallback;
        }

        private void CreateSolid(string label, Vector3 position, Vector3 size, ulong stableId, ulong surfaceId)
        {
            var item = new GameObject(label) { layer = 8, isStatic = true };
            item.transform.SetParent(transform, false); item.transform.position = position;
            item.AddComponent<BoxCollider>().size = size;
            item.AddComponent<StableSurface>().Initialize(stableId, surfaceId, 1);
        }

        private void Step(uint tick)
        {
            long before = AllocationMeter.ThreadBytes, start = Stopwatch.GetTimestamp();
            if (diagnosticMode)
            {
                simulation.Step(tick, ReadOnlyMemory<InputCommand>.Empty);
            }
            else
            {
                LocalPlayerCommand? human = productHumanSampler?.Invoke(tick);
                var step = productSession.Step(human?.Command, human?.SlidePressed ?? false, human?.PickupPressed ?? false);
                if (!step.Succeeded && productSession.Phase != GameMatchPhase.Finished)
                    throw new InvalidOperationException("Product step failed: " + step.Diagnostic);
            }
            LastStepAllocatedBytes = before < 0 ? -1 : AllocationMeter.ThreadBytes - before;
            LastStepMilliseconds = (Stopwatch.GetTimestamp() - start) * 1000.0 / Stopwatch.Frequency;
            if (!IsServer && !diagnosticMode && tick % AiSummaryIntervalTicks == 0 && tick != 0) LogAiSummary(tick);
            if (!IsServer && !diagnosticMode && productSession != null && productSession.Phase == GameMatchPhase.Finished
                && !ReferenceEquals(stuckSitesLoggedFor, productSession))
            {
                stuckSitesLoggedFor = productSession;
                LogStuckSites();
            }
            StepCompleted?.Invoke(tick, LastStepMilliseconds, LastStepAllocatedBytes);
        }

        private const uint AiSummaryIntervalTicks = 300;
        private object stuckSitesLoggedFor;

        /// <summary>
        /// Once per finished match: where bots got stuck, as the busiest 4 m cells (x,z of the cell centre and the count),
        /// so a play log points at the map spots to fix rather than only a total.
        /// </summary>
        private void LogStuckSites()
        {
            var ai = productSession?.BotCounters;
            if (ai == null) return;
            const float cell = 4f;
            var counts = new System.Collections.Generic.Dictionary<(int, int), int>();
            foreach (var site in ai.StuckSites)
            {
                var key = ((int)Math.Floor(site.X / cell), (int)Math.Floor(site.Z / cell));
                counts.TryGetValue(key, out int n);
                counts[key] = n + 1;
            }
            var top = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<(int, int), int>>(counts);
            top.Sort((a, b) => b.Value != a.Value ? b.Value.CompareTo(a.Value) : a.Key.CompareTo(b.Key));
            var text = new System.Text.StringBuilder("SHOOTER_AI_STUCK_SITES session=" + productSession.AuthoritySessionId
                + " events=" + ai.StuckEvents + " recorded=" + ai.StuckSites.Count + " cells=" + counts.Count + " top=");
            for (int i = 0; i < top.Count && i < 8; i++)
            {
                if (i > 0) text.Append(';');
                text.Append(((top[i].Key.Item1 + 0.5f) * cell).ToString("0", System.Globalization.CultureInfo.InvariantCulture)).Append(',')
                    .Append(((top[i].Key.Item2 + 0.5f) * cell).ToString("0", System.Globalization.CultureInfo.InvariantCulture)).Append('x').Append(top[i].Value);
            }
            Debug.Log(text.ToString());
        }

        private void LogAiSummary(uint tick)
        {
            var ai = productSession?.BotCounters;
            if (ai == null) return;
            Debug.Log("SHOOTER_AI_SUMMARY tick=" + tick + " pathsCompleted=" + ai.PathsCompleted + " pathsPartial=" + ai.PathsPartial +
                      " pathsFailed=" + ai.PathsFailed + " stuckEvents=" + ai.StuckEvents + " shotsRequested=" + ai.ShotsRequested +
                      " stateChanges=" + ai.StateChanges + (productMap != null ? " " + productMap.NavCounterSummary : ""));
        }

        private void Update()
        {
            if (clock == null || Failed) return;
            try
            {
                if (!Ready)
                {
                    if (!IsServer && monotonic.Elapsed.TotalSeconds < 2) return;
                    Ready = true; monotonic.Restart(); previousTimestamp = 0;
                    Debug.Log(IsServer ? "SHOOTER_READY_SERVER" : "SHOOTER_READY_CLIENT");
                    return;
                }
                long now = monotonic.ElapsedTicks;
                LastElapsedSeconds = (now - previousTimestamp) / (double)Stopwatch.Frequency;
                bool canAdvance = diagnosticMode || CanAdvanceProduct();
                LastElapsedSeconds = clock.SampleActiveElapsed(LastElapsedSeconds, canAdvance);
                if (!canAdvance)
                {
                    LastElapsedSeconds = 0;
                    previousTimestamp = now;
                    return;
                }
                clock.Advance(LastElapsedSeconds, tickAction);
                previousTimestamp = now;
                if (clock.LastDroppedDebtSeconds > 0)
                    Debug.LogWarning("SHOOTER_HITCH elapsed=" + LastElapsedSeconds.ToString("R", CultureInfo.InvariantCulture)
                        + " droppedDebt=" + clock.LastDroppedDebtSeconds.ToString("R", CultureInfo.InvariantCulture)
                        + " serviced=" + clock.LastAdvanceTicks + " nextTick=" + clock.NextTick);
                if (IsServer && clock.Overloaded && !reportedOverload)
                    Debug.LogWarning("SHOOTER_TICK_OVERLOAD debtSeconds=" + clock.DebtSeconds.ToString("R", CultureInfo.InvariantCulture));
                reportedOverload = clock.Overloaded;
                if (clock.Overloaded && !IsServer) throw new InvalidOperationException("Offline tick overload; simulation paused with debt=" + clock.DebtSeconds.ToString("R", CultureInfo.InvariantCulture)
                    + " elapsed=" + LastElapsedSeconds.ToString("R", CultureInfo.InvariantCulture) + " serviced=" + clock.LastAdvanceTicks + " nextTick=" + clock.NextTick);
                if (smokeSeconds > 0 && monotonic.Elapsed.TotalSeconds >= smokeSeconds)
                {
                    if (CompletedTicks < 60) throw new InvalidOperationException("Smoke did not service 60 simulation ticks");
                    Debug.Log("SHOOTER_SMOKE_PASS mode=" + (IsServer ? "Server" : "Client") + " ticks=" + CompletedTicks);
                    Application.Quit(0); enabled = false;
                }
            }
            catch (Exception error) { Fail(error); }
        }

        private bool CanAdvanceProduct()
        {
            return diagnosticMode
                || productSession != null
                && !ContentRecoveryRequired
                && productSession.Phase == GameMatchPhase.Playing
                && productSession.PauseState == SessionPauseState.Running
                && (IsServer || hasApplicationFocus);
        }

        private void SuspendProductClock(bool suspended)
        {
            if (clock != null) clock.SetSuspended(suspended);
            if (monotonic.IsRunning) previousTimestamp = monotonic.ElapsedTicks;
            LastElapsedSeconds = 0;
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            hasApplicationFocus = hasFocus;
            if (diagnosticMode || IsServer || productSession == null) return;
            if (!hasFocus)
            {
                if (productSession.Phase == GameMatchPhase.Playing
                    && productSession.PauseState == SessionPauseState.Running)
                    PauseProduct();
                SuspendProductClock(true);
            }
            else
            {
                // Focus return never auto-resumes: the shell is showing the pause menu for the focus-loss pause, and
                // the player resumes from it (Resume/Escape). Auto-resuming here left the menu up over a running match
                // and made Resume fail with not-paused.
                SuspendProductClock(!CanAdvanceProduct());
            }
        }

        public void Fail(Exception error)
        {
            if (error == null) throw new ArgumentNullException(nameof(error));
            if (Failed) return;
            Failed = true; enabled = false;
            Debug.LogError("SHOOTER_FAILURE: " + error);
            if (SessionFailed != null)
                foreach (Action<Exception> observer in SessionFailed.GetInvocationList())
                    try { observer(error); } catch (Exception cleanup) { Debug.LogError("SHOOTER_CLEANUP_FAILURE: " + cleanup); }
            if (!Application.isEditor) Application.Quit(1);
        }

        private void OnDestroy()
        {
            productSession?.Dispose();
            productMap?.Dispose();
            world?.Dispose();
        }
    }
}
