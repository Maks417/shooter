#nullable enable
using System;
using System.Collections.Generic;
using Shooter.Contracts;
using Shooter.Generation.Environment;
using Shooter.World.Navigation;
using UnityEngine;
using UnityEngine.AI;

namespace Shooter.World
{
    /// <summary>
    /// Installs a packaged ADR-035 NVB1 triangulation into Unity NavMesh for runtime path queries.
    /// Does not re-bake against collision: the triangulation is the published walkable surface.
    /// </summary>
    public sealed class UnityNavMeshBakeInstaller : IDisposable
    {
        private NavMeshData? data;
        private NavMeshDataInstance instance;
        private bool disposed;
        // ADR-133: a prebuilt NavMeshData belongs to its asset bundle and is never destroyed here.
        private bool ownsData = true;

        /// <summary>True when the installed NavMesh came prebuilt from the content stage instead of a runtime build.</summary>
        public bool Prebuilt => !ownsData;
        private NavMeshPath? nativePath;
        private Vector3[] nativeCornerBuffer = new Vector3[64];

        public UnityNavMeshBakeCodec.Bake Bake { get; }
        public NavSettings Settings { get; }
        public bool IsInstalled => !disposed && instance.valid;

        private UnityNavMeshBakeInstaller(UnityNavMeshBakeCodec.Bake bake, NavSettings settings, NavMeshData data, NavMeshDataInstance instance)
        {
            Bake = bake;
            Settings = settings;
            this.data = data;
            this.instance = instance;
        }

        public static UnityNavMeshBakeInstaller Install(UnityNavMeshBakeCodec.Bake bake, NavSettings settings) =>
            Install(bake, settings, null);

        /// <summary>
        /// ADR-133: installs <paramref name="prebuilt"/> (built in the content stage by <see cref="BuildInstallData"/> from
        /// this same bake, so identical to a runtime build) when supplied, else builds it now. Building takes seconds on
        /// the main thread at the full-map 0.02 m voxel; the prebuilt path only adds the data.
        /// </summary>
        public static UnityNavMeshBakeInstaller Install(UnityNavMeshBakeCodec.Bake bake, NavSettings settings, NavMeshData? prebuilt)
        {
            if (bake == null) throw new ArgumentNullException(nameof(bake));
            if (bake.Polygons.Count == 0) throw new ArgumentException("Bake has no polygons.", nameof(bake));
            bool owns = prebuilt == null;
            NavMeshData data = prebuilt ?? BuildInstallData(bake, settings);
            NavMeshDataInstance instance = NavMesh.AddNavMeshData(data);
            if (!instance.valid)
            {
                if (owns) DestroyNow(data);
                throw new InvalidOperationException("NVB1 NavMesh install failed to add NavMeshData.");
            }
            return new UnityNavMeshBakeInstaller(bake, settings, data, instance) { ownsData = owns };
        }

        private static void DestroyNow(UnityEngine.Object value)
        {
            if (Application.isPlaying) UnityEngine.Object.Destroy(value);
            else UnityEngine.Object.DestroyImmediate(value);
        }

        /// <summary>
        /// The exact runtime install build of an NVB1 bake: the same mesh, settings and bounds whether it runs in the
        /// player or in the content stage that ships it prebuilt (ADR-133). The caller owns the returned data.
        /// </summary>
        public static NavMeshData BuildInstallData(UnityNavMeshBakeCodec.Bake bake, NavSettings settings)
        {
            if (bake == null) throw new ArgumentNullException(nameof(bake));
            var mesh = BuildMesh(bake);
            try
            {
                var sources = new List<NavMeshBuildSource>(1)
                {
                    new NavMeshBuildSource
                    {
                        shape = NavMeshBuildSourceShape.Mesh,
                        sourceObject = mesh,
                        transform = Matrix4x4.identity,
                        area = 0
                    }
                };

                // Triangulation already accounts for agent radius from the publisher bake.
                // Install with a near-zero radius so BuildNavMeshData does not shrink the surface again.
                // ADR-114: copy the built-in agent type (ID 0) like the publisher bake: no transient agent type is registered
                // at runtime, and the area-mask queries below (SamplePosition / CalculatePath / Raycast) target this agent.
                var buildSettings = NavMesh.GetSettingsByID(0);
                buildSettings.agentRadius = 0.05f;
                buildSettings.agentHeight = settings.AgentHeight;
                buildSettings.agentClimb = settings.MaxStep;
                buildSettings.agentSlope = settings.MaxSlopeDegrees;
                // Unity requires voxelSize well below agentRadius; 0.08 with radius 0.05 yields empty NavMeshData.
                buildSettings.overrideVoxelSize = true;
                buildSettings.voxelSize = 0.02f;
                buildSettings.overrideTileSize = true;
                buildSettings.tileSize = 64;

                Vector3 min = new Vector3(bake.BoundsMin.X, SnapHeight(bake.BoundsMin.Y) - InstallHeightQuantum, bake.BoundsMin.Z);
                Vector3 max = new Vector3(bake.BoundsMax.X, SnapHeight(bake.BoundsMax.Y) + InstallHeightQuantum, bake.BoundsMax.Z);
                var bounds = new Bounds((min + max) * 0.5f, (max - min) + Vector3.one * 2f);
                NavMeshData data = NavMeshBuilder.BuildNavMeshData(
                    buildSettings,
                    sources,
                    bounds,
                    Vector3.zero,
                    Quaternion.identity);
                if (data == null) throw new InvalidOperationException("NVB1 NavMesh install failed to build NavMeshData.");
                return data;
            }
            finally
            {
                DestroyNow(mesh);
            }
        }

        public bool TrySamplePosition(Float3 point, float maxDistance, out Float3 sampled)
        {
            sampled = default;
            if (!IsInstalled) return false;
            if (NavMesh.SamplePosition(UnityWorldQueries.V(point), out NavMeshHit hit, maxDistance, NavMesh.AllAreas))
            {
                sampled = UnityWorldQueries.F(hit.position);
                return true;
            }
            return false;
        }

        /// <summary>
        /// Samples the native NavMesh under a path endpoint. Bot combat goals are body points (chest height, 0.8–1.15 m
        /// above the feet) that lie outside a clearance-sized sample sphere. Before this probe, most combat paths missed
        /// the native query and fell back to the slower packaged-graph search (0.3.27 logs: navGoalMiss ≈ navFallbackUsed).
        /// A second sample half an agent height lower reaches the floor under the point without widening the horizontal
        /// reach, so a goal behind a wall still misses.
        /// </summary>
        public bool TrySampleFloor(Float3 point, float maxDistance, out Float3 sampled)
        {
            if (TrySamplePosition(point, maxDistance, out sampled)) return true;
            var lowered = new Float3(point.X, point.Y - Settings.AgentHeight * 0.5f, point.Z);
            if (TrySamplePosition(lowered, maxDistance, out sampled)) return true;
            // ADR-154: 0.3.32/0.3.33 logs still missed 5-20 % of goals (Old Town 636 of 3,105 paths). A goal on a
            // stair, a ramp or beside a ledge has its floor more than one sample sphere below the lowered point. One
            // taller search accepts only a floor under the point and within the same horizontal reach.
            if (!TrySamplePosition(lowered, maxDistance + Settings.AgentHeight, out var wide)) return false;
            float dx = wide.X - point.X, dz = wide.Z - point.Z;
            if (dx * dx + dz * dz > maxDistance * maxDistance || wide.Y > point.Y + 0.05f) return false;
            sampled = wide;
            return true;
        }

        /// <summary>
        /// Truthful native path query. Native PathComplete -> Complete, PathPartial -> Partial (corners to the reachable end),
        /// otherwise Failed. The packaged-graph fallback runs only when <paramref name="allowPackagedFallback"/> is true
        /// (diagnostics) and is reported as FallbackComplete, never as native Complete.
        /// </summary>
        public NavPathOutcome CalculatePath(Float3 start, Float3 goal, List<Float3> corners, bool allowPackagedFallback = false)
        {
            if (corners == null) throw new ArgumentNullException(nameof(corners));
            corners.Clear();
            if (!IsInstalled) return NavPathOutcome.Failed;
            var path = nativePath ??= new NavMeshPath();
            bool ok = NavMesh.CalculatePath(UnityWorldQueries.V(start), UnityWorldQueries.V(goal), NavMesh.AllAreas, path);
            int cornerCount = 0;
            if (ok && path.status != NavMeshPathStatus.PathInvalid)
            {
                // Reused path and corner buffer: path.corners allocates a new array on every read.
                cornerCount = path.GetCornersNonAlloc(nativeCornerBuffer);
                while (cornerCount == nativeCornerBuffer.Length)
                {
                    nativeCornerBuffer = new Vector3[nativeCornerBuffer.Length * 2];
                    cornerCount = path.GetCornersNonAlloc(nativeCornerBuffer);
                }
            }
            if (cornerCount > 0)
            {
                for (int i = 0; i < cornerCount; i++)
                    corners.Add(UnityWorldQueries.F(nativeCornerBuffer[i]));
                return path.status == NavMeshPathStatus.PathComplete ? NavPathOutcome.Complete : NavPathOutcome.Partial;
            }
            if (allowPackagedFallback && TryCalculatePackagedPath(start, goal, corners))
                return NavPathOutcome.FallbackComplete;
            corners.Clear();
            return NavPathOutcome.Failed;
        }

        /// <summary>
        /// Packaged-graph path only (no native query), capped to the contract corner limit. ADR-114: start and goal
        /// snap at most <see cref="UnityNavMeshBakeCodec.RuntimeMaxSnapMeters"/>, and corners are thinned only where
        /// <c>NavMesh.Raycast</c> confirms the shortcut stays on the installed surface (never across a wall). A path
        /// that still exceeds the corner limit is cut short; the bot re-plans from where it ends.
        /// </summary>
        public bool TryCalculatePackagedPath(Float3 start, Float3 goal, List<Float3> corners)
        {
            if (corners == null) throw new ArgumentNullException(nameof(corners));
            corners.Clear();
            if (!UnityNavMeshBakeCodec.TryFindPath(Bake, start, goal, corners, UnityNavMeshBakeCodec.RuntimeMaxSnapMeters) || corners.Count == 0)
            {
                corners.Clear();
                return false;
            }
            UnityNavMeshBakeCodec.ThinVisibleCorners(corners, ContractVersion.MaxPathCorners - 8, IsInstalled ? ShortcutClear : (Func<Float3, Float3, bool>?)null);
            return true;
        }

        private static bool ShortcutClear(Float3 a, Float3 b) =>
            !NavMesh.Raycast(UnityWorldQueries.V(a), UnityWorldQueries.V(b), out _, NavMesh.AllAreas);

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            if (instance.valid) instance.Remove();
            instance = default;
            if (data != null)
            {
                if (ownsData) DestroyNow(data);
                data = null;
            }
        }

        /// <summary>
        /// ADR-114: install heights are snapped to this grid. The packaged triangulation is a zero-thickness surface, and
        /// Unity's rasterizer drops such a surface when it lies between voxel layers: the published ground sits at
        /// y = 0.0133 and only ~1% of the map installed, so every runtime query missed and every bot path came from the
        /// packaged fallback. On the grid the whole surface installs (ProductNavMeshInstallTests). Max shift 2.5 cm.
        /// </summary>
        public const float InstallHeightQuantum = 0.05f;

        public static float SnapHeight(float y) => Mathf.Round(y / InstallHeightQuantum) * InstallHeightQuantum;

        private static Mesh BuildMesh(UnityNavMeshBakeCodec.Bake bake)
        {
            var mesh = new Mesh { name = "NVB1-install" };
            var verts = new Vector3[bake.Vertices.Count];
            for (int i = 0; i < bake.Vertices.Count; i++)
            {
                var v = bake.Vertices[i];
                verts[i] = new Vector3(v.X, SnapHeight(v.Y), v.Z);
            }
            // Winding is chosen per triangle so the surface faces +Y whether the bake is native (clockwise) or software grid (counter-clockwise).
            var indices = new List<int>(UnityNavMeshBakeCodec.BuildUpFacingTriangleIndices(bake));
            mesh.SetVertices(verts);
            mesh.SetTriangles(indices, 0, true);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
