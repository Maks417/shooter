#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Shooter.Contracts;

namespace Shooter.Generation.Environment
{
    /// <summary>ADR-035 shipping navigation adapter blob: unity.navmesh.bake.v1 / NVB1 triangulation.</summary>
    public static class UnityNavMeshBakeCodec
    {
        public const string AdapterFormat = "unity.navmesh.bake.v1";
        public const uint AdapterVersion = 1;
        public const uint Magic = 0x3142564E; // 'NVB1' little-endian

        public readonly struct Polygon
        {
            public readonly uint[] Indices;
            public readonly ushort Area;
            public readonly byte Flags;
            public Polygon(uint[] indices, ushort area, byte flags)
            {
                if (indices == null || indices.Length < 3 || indices.Length > 6) throw new ArgumentOutOfRangeException(nameof(indices));
                Indices = indices; Area = area; Flags = flags;
            }
        }

        public sealed class Bake
        {
            public IReadOnlyList<Float3> Vertices { get; }
            public IReadOnlyList<Polygon> Polygons { get; }
            public Float3 BoundsMin { get; }
            public Float3 BoundsMax { get; }
            public Bake(IReadOnlyList<Float3> vertices, IReadOnlyList<Polygon> polygons, Float3 boundsMin, Float3 boundsMax)
            {
                Vertices = vertices ?? throw new ArgumentNullException(nameof(vertices));
                Polygons = polygons ?? throw new ArgumentNullException(nameof(polygons));
                BoundsMin = boundsMin; BoundsMax = boundsMax;
            }
        }

        public static byte[] Encode(Bake bake)
        {
            if (bake == null) throw new ArgumentNullException(nameof(bake));
            if (bake.Vertices.Count == 0 || bake.Polygons.Count == 0) throw new ArgumentException("Bake requires vertices and polygons.");
            using var ms = new MemoryStream();
            using var w = new BinaryWriter(ms, Encoding.UTF8, true);
            w.Write(Magic);
            w.Write((uint)bake.Vertices.Count);
            for (int i = 0; i < bake.Vertices.Count; i++)
            {
                var v = bake.Vertices[i];
                RequireFinite(v);
                w.Write(v.X); w.Write(v.Y); w.Write(v.Z);
            }
            w.Write((uint)bake.Polygons.Count);
            for (int i = 0; i < bake.Polygons.Count; i++)
            {
                var poly = bake.Polygons[i];
                w.Write((byte)poly.Indices.Length);
                for (int j = 0; j < poly.Indices.Length; j++)
                {
                    if (poly.Indices[j] >= (uint)bake.Vertices.Count) throw new ArgumentOutOfRangeException(nameof(bake), "Polygon index out of range.");
                    w.Write(poly.Indices[j]);
                }
                w.Write(poly.Area);
                w.Write(poly.Flags);
            }
            RequireFinite(bake.BoundsMin); RequireFinite(bake.BoundsMax);
            w.Write(bake.BoundsMin.X); w.Write(bake.BoundsMin.Y); w.Write(bake.BoundsMin.Z);
            w.Write(bake.BoundsMax.X); w.Write(bake.BoundsMax.Y); w.Write(bake.BoundsMax.Z);
            byte[] bytes = ms.ToArray();
            Decode(bytes);
            return bytes;
        }

        public static Bake Decode(ReadOnlySpan<byte> blob)
        {
            if (blob.Length < 16) throw new FormatException("NVB1 blob truncated.");
            var r = new BinaryReader(new MemoryStream(blob.ToArray()), Encoding.UTF8, true);
            if (r.ReadUInt32() != Magic) throw new FormatException("Expected NVB1 magic.");
            int vertexCount = checked((int)r.ReadUInt32());
            if (vertexCount <= 0 || vertexCount > 1_000_000) throw new FormatException("Invalid vertex count.");
            var vertices = new Float3[vertexCount];
            for (int i = 0; i < vertexCount; i++)
            {
                var v = new Float3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                RequireFinite(v);
                vertices[i] = v;
            }
            int polyCount = checked((int)r.ReadUInt32());
            if (polyCount <= 0 || polyCount > 1_000_000) throw new FormatException("Invalid polygon count.");
            var polys = new Polygon[polyCount];
            for (int i = 0; i < polyCount; i++)
            {
                int indexCount = r.ReadByte();
                if (indexCount < 3 || indexCount > 6) throw new FormatException("Polygon index count must be 3..6.");
                var indices = new uint[indexCount];
                for (int j = 0; j < indexCount; j++)
                {
                    indices[j] = r.ReadUInt32();
                    if (indices[j] >= (uint)vertexCount) throw new FormatException("Polygon index out of range.");
                }
                ushort area = r.ReadUInt16();
                byte flags = r.ReadByte();
                polys[i] = new Polygon(indices, area, flags);
            }
            var min = new Float3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
            var max = new Float3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
            RequireFinite(min); RequireFinite(max);
            if (r.BaseStream.Position != r.BaseStream.Length) throw new FormatException("NVB1 blob has trailing bytes.");
            return new Bake(vertices, polys, min, max);
        }

        /// <summary>
        /// Software triangulation over free cells for pure-test / non-Unity package publication only.
        /// Must never be labeled as a completed native Unity bake in shipping provenance.
        /// </summary>
        public static Bake BuildWalkableGrid(IReadOnlyList<CollisionBox> boxes, float halfExtent, float cellSize, float clearance)
        {
            if (boxes == null) throw new ArgumentNullException(nameof(boxes));
            if (halfExtent <= 0 || cellSize < 1f || clearance <= 0) throw new ArgumentOutOfRangeException(nameof(halfExtent));
            var vertices = new List<Float3>();
            var polys = new List<Polygon>();
            int cells = (int)MathF.Floor((halfExtent * 2f) / cellSize);
            if (cells < 2) cells = 2;
            float origin = -halfExtent;
            var heights = new List<float>(8);
            float yMin = 0f, yMax = 4f;
            for (int z = 0; z < cells; z++)
            {
                for (int x = 0; x < cells; x++)
                {
                    float cx = origin + (x + 0.5f) * cellSize;
                    float cz = origin + (z + 0.5f) * cellSize;
                    CompoundConnectivity.CollectStandHeights(boxes, cx, cz, clearance, heights);
                    float x0 = origin + x * cellSize, x1 = x0 + cellSize;
                    float z0 = origin + z * cellSize, z1 = z0 + cellSize;
                    for (int h = 0; h < heights.Count; h++)
                    {
                        float y = heights[h];
                        if (CompoundConnectivity.IsBlockedAt(boxes, cx, cz, clearance, y, CompoundConnectivity.AgentHeightMeters))
                            continue;
                        uint baseIndex = (uint)vertices.Count;
                        vertices.Add(new Float3(x0, y, z0));
                        vertices.Add(new Float3(x1, y, z0));
                        vertices.Add(new Float3(x1, y, z1));
                        vertices.Add(new Float3(x0, y, z1));
                        polys.Add(new Polygon(new[] { baseIndex, baseIndex + 1, baseIndex + 2, baseIndex + 3 }, 1, 0));
                        if (y < yMin) yMin = y;
                        if (y > yMax) yMax = y;
                    }
                }
            }
            if (vertices.Count == 0) throw new InvalidOperationException("No walkable cells for nav bake.");
            var min = new Float3(-halfExtent, Math.Min(-1f, yMin - 1f), -halfExtent);
            var max = new Float3(halfExtent, Math.Max(4f, yMax + 1f), halfExtent);
            return new Bake(vertices, polys, min, max);
        }

        /// <summary>
        /// Fan-triangulates every polygon and emits each triangle wound so its Unity (clockwise-from-above) front face
        /// points +Y, regardless of the stored polygon winding. Native NavMesh triangulation is clockwise from above while
        /// the software grid is counter-clockwise; a fixed winding would leave one of them facing down, which NavMesh
        /// building treats as non-walkable (empty NavMesh). Degenerate (zero-area) triangles are skipped.
        /// </summary>
        public static int[] BuildUpFacingTriangleIndices(Bake bake)
        {
            if (bake == null) throw new ArgumentNullException(nameof(bake));
            var indices = new List<int>(bake.Polygons.Count * 6);
            for (int p = 0; p < bake.Polygons.Count; p++)
            {
                var poly = bake.Polygons[p].Indices;
                for (int i = 1; i + 1 < poly.Length; i++)
                {
                    var a = bake.Vertices[(int)poly[0]];
                    var b = bake.Vertices[(int)poly[i]];
                    var c = bake.Vertices[(int)poly[i + 1]];
                    // y component of cross(b - a, c - a); > 0 means the clockwise-from-above front face points up.
                    float crossY = (b.Z - a.Z) * (c.X - a.X) - (b.X - a.X) * (c.Z - a.Z);
                    if (crossY > 0f)
                    {
                        indices.Add((int)poly[0]); indices.Add((int)poly[i]); indices.Add((int)poly[i + 1]);
                    }
                    else if (crossY < 0f)
                    {
                        indices.Add((int)poly[0]); indices.Add((int)poly[i + 1]); indices.Add((int)poly[i]);
                    }
                }
            }
            return indices.ToArray();
        }

        /// <summary>True when the XZ point lies inside any bake polygon (Y ignored for containment).</summary>
        public static bool ContainsPointXZ(Bake bake, float x, float z)
        {
            if (bake == null) throw new ArgumentNullException(nameof(bake));
            for (int i = 0; i < bake.Polygons.Count; i++)
            {
                if (PointInPolygonXZ(bake, bake.Polygons[i], x, z)) return true;
            }
            return false;
        }

        /// <summary>
        /// Polygon-graph path over an installed NVB1 bake. Used by pure tests and as the runtime solver
        /// when querying packaged triangulation corners without re-baking against collision.
        /// </summary>
        public static bool TryFindPath(Bake bake, Float3 start, Float3 goal, List<Float3> corners)
            => TryFindPath(bake, start, goal, corners, GridMaxSnapMeters);

        /// <summary>Snap reach for the coarse software grid (one 8 m cell plus margin); generation-side validation only.</summary>
        public const float GridMaxSnapMeters = 8.1f;
        /// <summary>
        /// ADR-114: runtime fallback snap reach. A start or goal farther than this from the published surface (inside a
        /// building, behind a wall) is unreachable instead of being pulled across the wall onto the nearest polygon.
        /// </summary>
        public const float RuntimeMaxSnapMeters = 1.5f;

        public static bool TryFindPath(Bake bake, Float3 start, Float3 goal, List<Float3> corners, float maxSnapMeters)
        {
            if (bake == null) throw new ArgumentNullException(nameof(bake));
            if (corners == null) throw new ArgumentNullException(nameof(corners));
            if (!(maxSnapMeters >= 0f)) throw new ArgumentOutOfRangeException(nameof(maxSnapMeters));
            corners.Clear();
            var cache = SearchCacheFor(bake);
            // One search at a time per bake: the scratch arrays are shared (runtime calls are main-thread only).
            lock (cache)
            {
                if (!TryNearestPolygon(bake, cache, start.X, start.Z, maxSnapMeters, out int startPoly, out Float3 startPoint)) return false;
                if (!TryNearestPolygon(bake, cache, goal.X, goal.Z, maxSnapMeters, out int goalPoly, out Float3 goalPoint)) return false;
                if (startPoly == goalPoly)
                {
                    corners.Add(startPoint);
                    if (DistanceXZ(startPoint, goalPoint) > 1e-4f) corners.Add(goalPoint);
                    return true;
                }
                if (!cache.Search(startPoly, goalPoly)) return false;

                // The came-from chain runs goal -> start; collect it in the reusable buffer, then emit it reversed.
                var chain = cache.Chain;
                chain.Clear();
                for (int p = goalPoly; p >= 0; p = cache.CameFrom(p))
                {
                    chain.Add(p);
                    if (p == startPoly) break;
                }
                if (chain.Count == 0 || chain[chain.Count - 1] != startPoly) return false;

                corners.Add(startPoint);
                for (int i = chain.Count - 2; i >= 1; i--)
                    corners.Add(cache.Centers[chain[i]]);
                if (DistanceXZ(corners[corners.Count - 1], goalPoint) > 1e-4f)
                    corners.Add(goalPoint);
                return corners.Count >= 1;
            }
        }

        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Bake, SearchCache> SearchCaches =
            new System.Runtime.CompilerServices.ConditionalWeakTable<Bake, SearchCache>();

        private static SearchCache SearchCacheFor(Bake bake)
        {
            lock (SearchCaches)
            {
                if (SearchCaches.TryGetValue(bake, out var cached)) return cached;
                var built = new SearchCache(bake, BuildAdjacency(bake));
                SearchCaches.Add(bake, built);
                return built;
            }
        }

        /// <summary>
        /// Per-bake derived data and scratch for the packaged-graph A*: polygon centers and XZ bounds computed once,
        /// visit-stamped score arrays (no per-search clearing or allocation) and a binary-heap open set with lazy
        /// deletion. A node is pushed again when its score improves, and a popped entry whose score is stale is
        /// skipped, which matches the earlier linear open list that re-read scores on every scan.
        /// </summary>
        private sealed class SearchCache
        {
            public readonly List<int>[] Adjacency;
            public readonly Float3[] Centers;
            public readonly float[] MinX, MaxX, MinZ, MaxZ;
            public readonly List<int> Chain = new List<int>(64);
            private readonly int[] came;
            private readonly float[] gScore;
            private readonly int[] stamp;
            private int generation;
            private HeapEntry[] heap = new HeapEntry[256];
            private int heapCount;

            private struct HeapEntry
            {
                public float F;
                public float G;
                public int Node;
            }

            public SearchCache(Bake bake, List<int>[] adjacency)
            {
                Adjacency = adjacency;
                int n = bake.Polygons.Count;
                Centers = new Float3[n];
                MinX = new float[n]; MaxX = new float[n]; MinZ = new float[n]; MaxZ = new float[n];
                for (int p = 0; p < n; p++)
                {
                    var poly = bake.Polygons[p];
                    Centers[p] = PolygonCenter(bake, poly);
                    float minX = float.PositiveInfinity, maxX = float.NegativeInfinity, minZ = float.PositiveInfinity, maxZ = float.NegativeInfinity;
                    for (int i = 0; i < poly.Indices.Length; i++)
                    {
                        var v = bake.Vertices[(int)poly.Indices[i]];
                        if (v.X < minX) minX = v.X;
                        if (v.X > maxX) maxX = v.X;
                        if (v.Z < minZ) minZ = v.Z;
                        if (v.Z > maxZ) maxZ = v.Z;
                    }
                    MinX[p] = minX; MaxX[p] = maxX; MinZ[p] = minZ; MaxZ[p] = maxZ;
                }
                came = new int[n];
                gScore = new float[n];
                stamp = new int[n];
            }

            public int CameFrom(int node) => stamp[node] == generation ? came[node] : -1;

            private float G(int node) => stamp[node] == generation ? gScore[node] : float.PositiveInfinity;

            private void SetG(int node, float g, int from)
            {
                stamp[node] = generation;
                gScore[node] = g;
                came[node] = from;
            }

            public bool Search(int startPoly, int goalPoly)
            {
                if (++generation == int.MaxValue)
                {
                    Array.Clear(stamp, 0, stamp.Length);
                    generation = 1;
                }
                heapCount = 0;
                int polyCount = Centers.Length;
                Float3 goalCenter = Centers[goalPoly];
                SetG(startPoly, 0f, -1);
                Push(DistanceXZ(Centers[startPoly], goalCenter), 0f, startPoly);
                long guard = 0, guardLimit = (long)polyCount * polyCount + 8;
                while (heapCount > 0)
                {
                    var top = Pop();
                    int current = top.Node;
                    if (top.G > G(current)) continue; // superseded by a cheaper push
                    if (++guard > guardLimit) return false;
                    if (current == goalPoly) return true;
                    float currentG = top.G;
                    Float3 currentCenter = Centers[current];
                    var neighbors = Adjacency[current];
                    for (int i = 0; i < neighbors.Count; i++)
                    {
                        int next = neighbors[i];
                        float step = DistanceXZ(currentCenter, Centers[next]);
                        float tentative = currentG + Math.Max(step, 1e-4f);
                        if (tentative >= G(next)) continue;
                        SetG(next, tentative, current);
                        Push(tentative + DistanceXZ(Centers[next], goalCenter), tentative, next);
                    }
                }
                return false;
            }

            private void Push(float f, float g, int node)
            {
                if (heapCount == heap.Length) Array.Resize(ref heap, heap.Length * 2);
                int i = heapCount++;
                while (i > 0)
                {
                    int parent = (i - 1) >> 1;
                    if (heap[parent].F <= f) break;
                    heap[i] = heap[parent];
                    i = parent;
                }
                heap[i] = new HeapEntry { F = f, G = g, Node = node };
            }

            private HeapEntry Pop()
            {
                var top = heap[0];
                var last = heap[--heapCount];
                int i = 0;
                while (true)
                {
                    int child = 2 * i + 1;
                    if (child >= heapCount) break;
                    if (child + 1 < heapCount && heap[child + 1].F < heap[child].F) child++;
                    if (heap[child].F >= last.F) break;
                    heap[i] = heap[child];
                    i = child;
                }
                if (heapCount > 0) heap[i] = last;
                return top;
            }
        }

        /// <summary>Evenly thins a corner list to at most <paramref name="maxCorners"/> entries, keeping first and last.</summary>
        public static void DecimateCorners(List<Float3> corners, int maxCorners)
        {
            if (corners == null) throw new ArgumentNullException(nameof(corners));
            if (maxCorners < 2) throw new ArgumentOutOfRangeException(nameof(maxCorners));
            if (corners.Count <= maxCorners) return;
            var kept = new List<Float3>(maxCorners);
            int last = corners.Count - 1;
            for (int i = 0; i < maxCorners; i++)
                kept.Add(corners[(int)((long)i * last / (maxCorners - 1))]);
            corners.Clear();
            corners.AddRange(kept);
        }

        /// <summary>
        /// Greedy string pull: from each kept corner, skip ahead to the farthest later corner whose straight shortcut is
        /// clear. Without a clearance query nothing is skipped. Corners beyond <paramref name="maxCorners"/> are dropped
        /// (a shorter, wall-safe partial route) instead of being evenly decimated across walls.
        /// </summary>
        public static void ThinVisibleCorners(List<Float3> corners, int maxCorners, Func<Float3, Float3, bool>? shortcutClear)
        {
            if (corners == null) throw new ArgumentNullException(nameof(corners));
            if (maxCorners < 2) throw new ArgumentOutOfRangeException(nameof(maxCorners));
            if (corners.Count <= 2 && corners.Count <= maxCorners) return;
            var kept = new List<Float3>(Math.Min(corners.Count, maxCorners)) { corners[0] };
            int anchor = 0;
            while (anchor < corners.Count - 1 && kept.Count < maxCorners)
            {
                int next = anchor + 1;
                if (shortcutClear != null)
                {
                    for (int j = corners.Count - 1; j > anchor + 1; j--)
                    {
                        if (shortcutClear(corners[anchor], corners[j])) { next = j; break; }
                    }
                }
                kept.Add(corners[next]);
                anchor = next;
            }
            corners.Clear();
            corners.AddRange(kept);
        }

        private static List<int>[] BuildAdjacency(Bake bake)
        {
            int n = bake.Polygons.Count;
            var adj = new List<int>[n];
            for (int i = 0; i < n; i++) adj[i] = new List<int>(4);
            // Index-shared edges (native Unity triangulation) plus geometric edges (software grid cells).
            var indexEdges = new Dictionary<(uint, uint), int>();
            var geoEdges = new Dictionary<(long, long, long, long), int>();
            for (int p = 0; p < n; p++)
            {
                var poly = bake.Polygons[p];
                int count = poly.Indices.Length;
                for (int i = 0; i < count; i++)
                {
                    uint ia = poly.Indices[i];
                    uint ib = poly.Indices[(i + 1) % count];
                    var indexKey = ia < ib ? (ia, ib) : (ib, ia);
                    if (indexEdges.TryGetValue(indexKey, out int indexOther))
                        Link(adj, p, indexOther);
                    else indexEdges[indexKey] = p;

                    var va = bake.Vertices[(int)ia];
                    var vb = bake.Vertices[(int)ib];
                    var geoKey = EdgeKey(va, vb);
                    if (geoEdges.TryGetValue(geoKey, out int geoOther))
                        Link(adj, p, geoOther);
                    else geoEdges[geoKey] = p;
                }
            }
            return adj;
        }

        private static void Link(List<int>[] adj, int a, int b)
        {
            if (a == b) return;
            if (!adj[a].Contains(b)) adj[a].Add(b);
            if (!adj[b].Contains(a)) adj[b].Add(a);
        }

        private static (long, long, long, long) EdgeKey(Float3 a, Float3 b)
        {
            long ax = Quantize(a.X), az = Quantize(a.Z), bx = Quantize(b.X), bz = Quantize(b.Z);
            if (ax < bx || (ax == bx && az <= bz)) return (ax, az, bx, bz);
            return (bx, bz, ax, az);
        }

        private static long Quantize(float v) => (long)MathF.Round(v * 1000f);

        private static bool TryNearestPolygon(Bake bake, SearchCache cache, float x, float z, float maxSnapMeters, out int polyIndex, out Float3 point)
        {
            polyIndex = -1;
            point = default;
            float best = float.PositiveInfinity;
            const float containSlack = 1e-3f;
            for (int i = 0; i < bake.Polygons.Count; i++)
            {
                // The XZ bounds distance is a lower bound on the distance to any point of the polygon, so a polygon whose
                // bounds are not closer than the current best cannot win (same first-index tie-break as the full scan).
                float dx = x < cache.MinX[i] ? cache.MinX[i] - x : x > cache.MaxX[i] ? x - cache.MaxX[i] : 0f;
                float dz = z < cache.MinZ[i] ? cache.MinZ[i] - z : z > cache.MaxZ[i] ? z - cache.MaxZ[i] : 0f;
                bool maybeInside = dx <= containSlack && dz <= containSlack;
                float boundsDistance = MathF.Sqrt(dx * dx + dz * dz);
                if (!maybeInside && boundsDistance >= best) continue;
                var poly = bake.Polygons[i];
                if (maybeInside && PointInPolygonXZ(bake, poly, x, z))
                {
                    polyIndex = i;
                    point = new Float3(x, cache.Centers[i].Y, z);
                    return true;
                }
                if (boundsDistance >= best) continue;
                Float3 closest = ClosestPointOnPolygonXZ(bake, poly, x, z);
                float d = DistanceXZ(closest, new Float3(x, 0f, z));
                if (d < best)
                {
                    best = d;
                    polyIndex = i;
                    point = closest;
                }
            }
            // Snap onto the bake surface; keep holes larger than this threshold blocked.
            return polyIndex >= 0 && best <= maxSnapMeters;
        }

        private static Float3 ClosestPointOnPolygonXZ(Bake bake, Polygon poly, float x, float z)
        {
            Float3 center = PolygonCenter(bake, poly);
            float best = DistanceXZ(center, new Float3(x, 0f, z));
            Float3 bestPoint = center;
            int count = poly.Indices.Length;
            for (int i = 0; i < count; i++)
            {
                var a = bake.Vertices[(int)poly.Indices[i]];
                var b = bake.Vertices[(int)poly.Indices[(i + 1) % count]];
                Float3 c = ClosestPointOnSegmentXZ(a, b, x, z);
                float d = DistanceXZ(c, new Float3(x, 0f, z));
                if (d < best)
                {
                    best = d;
                    bestPoint = c;
                }
            }
            return bestPoint;
        }

        private static Float3 ClosestPointOnSegmentXZ(Float3 a, Float3 b, float x, float z)
        {
            float abx = b.X - a.X, abz = b.Z - a.Z;
            float len2 = abx * abx + abz * abz;
            if (len2 < 1e-10f) return a;
            float t = ((x - a.X) * abx + (z - a.Z) * abz) / len2;
            if (t < 0f) t = 0f;
            else if (t > 1f) t = 1f;
            return new Float3(a.X + abx * t, a.Y + (b.Y - a.Y) * t, a.Z + abz * t);
        }

        private static bool PointInPolygonXZ(Bake bake, Polygon poly, float x, float z)
        {
            bool inside = false;
            int count = poly.Indices.Length;
            for (int i = 0, j = count - 1; i < count; j = i++)
            {
                var vi = bake.Vertices[(int)poly.Indices[i]];
                var vj = bake.Vertices[(int)poly.Indices[j]];
                if (((vi.Z > z) != (vj.Z > z)) &&
                    (x < (vj.X - vi.X) * (z - vi.Z) / (vj.Z - vi.Z + 1e-12f) + vi.X))
                    inside = !inside;
            }
            return inside;
        }

        private static Float3 PolygonCenter(Bake bake, Polygon poly)
        {
            float x = 0f, y = 0f, z = 0f;
            for (int i = 0; i < poly.Indices.Length; i++)
            {
                var v = bake.Vertices[(int)poly.Indices[i]];
                x += v.X; y += v.Y; z += v.Z;
            }
            float inv = 1f / poly.Indices.Length;
            return new Float3(x * inv, y * inv, z * inv);
        }

        private static float DistanceXZ(Float3 a, Float3 b)
        {
            float dx = a.X - b.X, dz = a.Z - b.Z;
            return MathF.Sqrt(dx * dx + dz * dz);
        }

        private static void RequireFinite(Float3 v)
        {
            if (float.IsNaN(v.X) || float.IsNaN(v.Y) || float.IsNaN(v.Z) ||
                float.IsInfinity(v.X) || float.IsInfinity(v.Y) || float.IsInfinity(v.Z))
                throw new FormatException("Non-finite navigation vertex.");
        }
    }
}
