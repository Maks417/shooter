#nullable enable
using System;
using System.Collections.Generic;
using Shooter.Contracts;

namespace Shooter.Presentation.View
{
    /// <summary>
    /// ADR-138: splits the packaged map solids mesh into four renderers along the world X = 0 and Z = 0 lines, the same
    /// lines that divide the ADR-134 quadrant reflection probes. Forward rendering blends at most two probes per renderer,
    /// chosen from its bounds, so one map-wide renderer blended the same two captures on every wall. Triangles that cross
    /// a line are clipped at it (long wall faces are single triangles), so each quadrant's bounds stay inside its quadrant:
    /// it overlaps its own probe and can be frustum- and shadow-cascade-culled on its own. Clipped vertices interpolate
    /// position, normal, tangent and UV linearly (map solids are flat-faced boxes); winding, material slots and submesh
    /// order are kept, and a quadrant omits submeshes it has no triangles for. Presentation-only: content and collision
    /// are unchanged.
    /// </summary>
    public static class MapSolidsQuadrants
    {
        /// <summary>Quadrant order: south-west, south-east, north-west, north-east (bit 0 = east, bit 1 = north).</summary>
        public static readonly string[] Names = { "SW", "SE", "NW", "NE" };

        /// <summary>Clipped pieces with less area than this (square metres) are dropped as slivers.</summary>
        public const double MinPieceArea = 1e-6;

        /// <summary>Quadrant of a point: east when X &gt;= 0, north when Z &gt;= 0.</summary>
        public static int QuadrantOf(Float3 p) => (p.Z >= 0f ? 2 : 0) + (p.X >= 0f ? 1 : 0);

        private struct Vertex
        {
            public Float3 P, N; public Float4 T; public Float2 Uv; public int Source;
        }

        private sealed class Builder
        {
            public readonly List<Float3> Positions = new List<Float3>(), Normals = new List<Float3>();
            public readonly List<Float4> Tangents = new List<Float4>(); public readonly List<Float2> Uv = new List<Float2>();
            public readonly List<uint> Indices = new List<uint>(); public readonly List<Submesh> Submeshes = new List<Submesh>();
            public readonly Dictionary<int, uint> Shared = new Dictionary<int, uint>();
            public int SubmeshStart;

            public void Add(Vertex v)
            {
                // Unclipped source vertices stay shared; clipped ones are new.
                if (v.Source >= 0 && Shared.TryGetValue(v.Source, out uint existing)) { Indices.Add(existing); return; }
                uint index = (uint)Positions.Count;
                Positions.Add(v.P); Normals.Add(v.N); Tangents.Add(v.T); Uv.Add(v.Uv);
                if (v.Source >= 0) Shared.Add(v.Source, index);
                Indices.Add(index);
            }
        }

        /// <summary>Four meshes indexed like <see cref="Names"/>; an entry is null when its quadrant has no triangles.</summary>
        public static MeshData?[] Split(MeshData mesh)
        {
            if (mesh == null) throw new ArgumentNullException(nameof(mesh));
            if (mesh.Joints != null) throw new ArgumentException("Map solids are static; skinned meshes are not split.", nameof(mesh));
            var builders = new Builder[4];
            for (int q = 0; q < 4; q++) builders[q] = new Builder();
            var triangle = new Vertex[3];
            var west = new List<Vertex>(6); var east = new List<Vertex>(6); var south = new List<Vertex>(8); var north = new List<Vertex>(8);
            foreach (var part in mesh.Submeshes)
            {
                foreach (var b in builders) b.SubmeshStart = b.Indices.Count;
                for (uint i = part.FirstIndex; i < part.FirstIndex + part.IndexCount; i += 3)
                {
                    for (int k = 0; k < 3; k++)
                    {
                        int s = (int)mesh.Indices[(int)i + k];
                        triangle[k] = new Vertex { P = mesh.Positions[s], N = mesh.Normals[s], T = mesh.Tangents[s], Uv = mesh.Uv[s], Source = s };
                    }
                    Clip(triangle, true, west, east);
                    for (int side = 0; side < 2; side++)
                    {
                        Clip(side == 0 ? west : east, false, south, north);
                        Emit(builders[side], south);
                        Emit(builders[2 + side], north);
                    }
                }
                foreach (var b in builders)
                    if (b.Indices.Count > b.SubmeshStart)
                        b.Submeshes.Add(new Submesh((uint)b.SubmeshStart, (uint)(b.Indices.Count - b.SubmeshStart), part.MaterialSlot));
            }
            var result = new MeshData?[4];
            for (int q = 0; q < 4; q++)
            {
                var b = builders[q];
                if (b.Indices.Count > 0) result[q] = new MeshData(b.Positions, b.Normals, b.Tangents, b.Uv, b.Indices, b.Submeshes);
            }
            return result;
        }

        /// <summary>Splits a convex polygon at X = 0 (<paramref name="alongX"/>) or Z = 0 into its negative and non-negative sides.</summary>
        private static void Clip(IReadOnlyList<Vertex> polygon, bool alongX, List<Vertex> negative, List<Vertex> positive)
        {
            negative.Clear(); positive.Clear();
            int count = polygon.Count;
            for (int i = 0; i < count; i++)
            {
                Vertex a = polygon[i], b = polygon[(i + 1) % count];
                float da = alongX ? a.P.X : a.P.Z, db = alongX ? b.P.X : b.P.Z;
                bool aPositive = da >= 0f, bPositive = db >= 0f;
                (aPositive ? positive : negative).Add(a);
                if (aPositive != bPositive)
                {
                    // Cut from a canonical end, so two triangles sharing this edge (walked in opposite directions)
                    // produce bit-identical vertices and no crack opens along the line.
                    bool swap = Before(b.P, a.P);
                    Vertex lo = swap ? b : a, hi = swap ? a : b;
                    float dlo = swap ? db : da, dhi = swap ? da : db;
                    var cut = Lerp(lo, hi, dlo / (dlo - dhi));
                    if (alongX) cut.P = new Float3(0f, cut.P.Y, cut.P.Z); else cut.P = new Float3(cut.P.X, cut.P.Y, 0f);
                    negative.Add(cut); positive.Add(cut);
                }
            }
        }

        private static bool Before(Float3 a, Float3 b) =>
            a.X != b.X ? a.X < b.X : a.Y != b.Y ? a.Y < b.Y : a.Z < b.Z;

        private static Vertex Lerp(Vertex a, Vertex b, float t)
        {
            static float L(float x, float y, float f) => x + (y - x) * f;
            var n = Normalize(new Float3(L(a.N.X, b.N.X, t), L(a.N.Y, b.N.Y, t), L(a.N.Z, b.N.Z, t)), a.N);
            var tx = Normalize(new Float3(L(a.T.X, b.T.X, t), L(a.T.Y, b.T.Y, t), L(a.T.Z, b.T.Z, t)), new Float3(a.T.X, a.T.Y, a.T.Z));
            return new Vertex
            {
                P = new Float3(L(a.P.X, b.P.X, t), L(a.P.Y, b.P.Y, t), L(a.P.Z, b.P.Z, t)), N = n,
                T = new Float4(tx.X, tx.Y, tx.Z, a.T.W), Uv = new Float2(L(a.Uv.X, b.Uv.X, t), L(a.Uv.Y, b.Uv.Y, t)), Source = -1
            };
        }

        private static Float3 Normalize(Float3 v, Float3 fallback)
        {
            double length = Math.Sqrt((double)v.X * v.X + (double)v.Y * v.Y + (double)v.Z * v.Z);
            return length > 1e-12 ? new Float3((float)(v.X / length), (float)(v.Y / length), (float)(v.Z / length)) : fallback;
        }

        /// <summary>Fan-triangulates a convex polygon (winding kept), dropping slivers.</summary>
        private static void Emit(Builder builder, List<Vertex> polygon)
        {
            for (int i = 1; i + 1 < polygon.Count; i++)
            {
                if (Area(polygon[0].P, polygon[i].P, polygon[i + 1].P) < MinPieceArea) continue;
                builder.Add(polygon[0]); builder.Add(polygon[i]); builder.Add(polygon[i + 1]);
            }
        }

        /// <summary>Triangle area in square metres.</summary>
        public static double Area(Float3 a, Float3 b, Float3 c)
        {
            double ux = (double)b.X - a.X, uy = (double)b.Y - a.Y, uz = (double)b.Z - a.Z;
            double vx = (double)c.X - a.X, vy = (double)c.Y - a.Y, vz = (double)c.Z - a.Z;
            double cx = uy * vz - uz * vy, cy = uz * vx - ux * vz, cz = ux * vy - uy * vx;
            return .5 * Math.Sqrt(cx * cx + cy * cy + cz * cz);
        }
    }
}
