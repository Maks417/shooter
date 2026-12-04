#nullable enable
using System;
using System.Collections.Generic;
using Shooter.Contracts;
using Shooter.Generation.Environment;

namespace Shooter.Generation
{
    /// <summary>
    /// ADR-107, ADR-160: the two rail-mounted sights no licensed model draws yet, the open reflex collimator and the
    /// back-up iron sights, built from code in each long gun's weapon space (+Z along the bore, +Y up, origin at the
    /// trigger-hand grip). Which sights exist, where their line of sight sits and which have a mesh is data
    /// (<see cref="WeaponSightMounts"/>, from Content/Sights/mounts.json); scopes are licensed models.
    /// Material slots: 0 coated metal, 1 polymer, 2 machined steel, 3 recess/rubber, 11 clear sight glass (ADR-115).
    /// The meshes are pinned by hash in SightGeometryTests: a change here is a visible change.
    /// </summary>
    public static class WeaponSights
    {
        public const string GeneratorId = "geometry.weapon-sight";
        public const string GeneratorVersion = "1.1.0";
        public const int LodCount = 4;

        private const ushort Metal = 0, Polymer = 1, Steel = 2, Recess = 3, Glass = 11;
        /// <summary>Collimator dot height above its rail (metres).</summary>
        private const float CollimatorEyeHeight = .032f;
        private static readonly Quat ZToX = new Quat(0, .70710677f, 0, .70710677f);

        /// <summary>Packaged mesh key of <paramref name="sight"/> on <paramref name="kind"/>: <c>sight-&lt;sight&gt;-&lt;kind&gt;</c>.</summary>
        public static string MeshKey(string sight, string kind) => "sight-" + sight + "-" + kind;

        /// <summary>True for the sights this file builds (the others are licensed models).</summary>
        public static bool IsGenerated(string sight) => sight == "irons" || sight == "collimator";

        /// <summary>
        /// Sight rail (y top, z centre) of each long-gun archetype. AR, DMR, SCAR, pump and bolt guns use their own top
        /// rail; the AK carries a dust-cover rail adapter that ends ahead of its rear sight leaf.
        /// </summary>
        internal static (float y, float z) Rail(string kind) => kind switch
        {
            "ak" => (.123f, .05f),
            "ar" => (.118f, .075f),
            "dmr" => (.124f, .14f),
            "scar" => (.120f, .075f),
            "pump" => (.112f, .05f),
            "bolt" => (.107f, .04f),
            _ => throw new ArgumentException("Kind takes no mounted sight: " + kind, nameof(kind))
        };

        /// <summary>LOD0..3 in the gun's weapon space; compile-time only (players load packaged bytes).</summary>
        public static MeshData[] BuildLods(string kind, string sight)
        {
            if (!WeaponSightMounts.IsMountKind(kind)) throw new ArgumentException("Kind takes no mounted sight: " + kind, nameof(kind));
            if (!IsGenerated(sight)) throw new ArgumentException("No generated mesh for sight: " + sight, nameof(sight));
            if (!WeaponSightMounts.HasMesh(kind, sight)) throw new ArgumentException("The " + kind + " " + sight + " are part of the body.", nameof(sight));
            var lods = new MeshData[LodCount];
            for (int i = 0; i < LodCount; i++) lods[i] = new Builder(kind, i).Sight(sight);
            return lods;
        }

        private sealed class Builder
        {
            private readonly string kind;
            private readonly MeshAssembly a = new MeshAssembly();
            private readonly int arc, edge, radial;
            private const ushort metal = Metal;
            private readonly bool detail, fine;

            public Builder(string kind, int lod)
            {
                this.kind = kind;
                arc = new[] { 4, 2, 1, 1 }[lod];
                edge = new[] { 2, 1, 0, 0 }[lod];
                radial = new[] { 32, 16, 10, 6 }[lod];
                detail = lod < 2; fine = lod == 0;
            }


            public MeshData Sight(string sight)
            {
                var rail = WeaponSights.Rail(kind);
                if (kind == "ak") AkRailAdapter(rail.y);
                if (sight == "collimator") Collimator(rail.y, rail.z - .02f);
                else if (kind == "ar")
                {
                    // The AR rear-sight block as a rail part.
                    Slab(metal, 0, .022f, .002f, -.026f, .111f, .003f, .006f, .111f, .003f, .004f, .136f, .004f, -.024f, .136f, .004f);
                    if (detail) Plate(Recess, 0, .023f, -.015f, -.009f, .128f, .132f, .0015f);
                }
                else if (kind == "dmr" || kind == "scar") BackUpIrons(rail.y, -.05f, .33f);
                else if (kind == "pump") GhostRing(rail.y);
                else BackUpIrons(.1115f, -.06f, .15f);
                return a.Build();
            }


            /// <summary>Side-view outline given as (z, y, fillet) triples, extruded across X and centred on <paramref name="x"/>.</summary>
            private void Slab(ushort material, float x, float width, float roll, params float[] zyr)
            {
                if (zyr.Length % 3 != 0) throw new ArgumentException("Slab corners are (z, y, radius) triples.");
                var corners = new ProfileCorner[zyr.Length / 3];
                for (int i = 0; i < corners.Length; i++) corners[i] = new ProfileCorner(zyr[3 * i], zyr[3 * i + 1], zyr[3 * i + 2]);
                a.Add(ShapeKit.Slab(corners, width, roll, arc, edge), new Float3(x, 0, 0), Quat.Identity, material);
            }

            private void Plate(ushort material, float x, float width, float z0, float z1, float y0, float y1, float radius)
            {
                // Fillets never take more than a third of the short side, so the rounded rectangle keeps clean flats.
                radius = Math.Min(radius, .3f * Math.Min(z1 - z0, y1 - y0));
                Slab(material, x, width, Math.Min(Math.Min(.0008f, width * .3f), radius * .9f), z0, y0, radius, z1, y0, radius, z1, y1, radius, z0, y1, radius);
            }

            /// <summary>Turned part around the bore-parallel axis through (x, y); (radius, z) pairs from rear to front.</summary>
            private void Turn(ushort material, float x, float y, int segments, params float[] rz)
                => a.Add(ShapeKit.Lathe(Profile(rz), segments), new Float3(x, y, 0), Quat.Identity, material);

            private void TurnAbout(ushort material, Float3 origin, Quat rotation, int segments, params float[] rz)
                => a.Add(ShapeKit.Lathe(Profile(rz), segments), origin, rotation, material);

            private static Float2[] Profile(float[] rz)
            {
                var profile = new Float2[rz.Length / 2];
                for (int i = 0; i < profile.Length; i++) profile[i] = new Float2(rz[2 * i], rz[2 * i + 1]);
                return profile;
            }

            private void RailTeeth(float z0, float z1, float top, float width, float pitch)
            {
                if (!detail) return;
                float step = fine ? pitch : pitch * 2;
                for (float z = z0; z + .0052f <= z1; z += step)
                    Slab(metal, 0, width, .0006f, z, top - .0005f, .0007f, z + .0052f, top - .0005f, .0007f, z + .0052f, top + .0050f, .0009f, z, top + .0050f, .0009f);
            }

            /// <summary>Dust-cover rail adapter: a low railed plate clamped on the AK top cover ahead of the rear sight leaf.</summary>
            private void AkRailAdapter(float top)
            {
                Slab(metal, 0, .026f, .002f, -.045f, .1085f, .003f, .165f, .1085f, .003f, .165f, top - .005f, .002f, -.045f, top - .005f, .002f);
                Slab(metal, 0, .020f, .0015f, -.040f, top - .006f, .0016f, .160f, top - .006f, .0016f, .160f, top, .0016f, -.040f, top, .0016f);
                RailTeeth(-.036f, .156f, top - .0005f, .019f, .010f);
                if (detail)
                    for (int side = -1; side <= 1; side += 2)
                        Plate(Steel, side * .0136f, .0016f, .055f, .075f, .1080f, .1150f, .0015f);
            }

            /// <summary>
            /// ADR-115 open reflex collimator: a low box base clamped on the rail carries a thin rounded-rectangle window
            /// frame, leaning back slightly, with one clear glass pane (slot <see cref="Glass"/>) the eye looks through. The
            /// dot (a screen overlay) sits <see cref="CollimatorEyeHeight"/> above the rail, in the middle of
            /// the pane. Nothing opaque crosses the line of sight.
            /// </summary>
            private void Collimator(float railY, float railZ)
            {
                float cy = railY + CollimatorEyeHeight;
                float rear = railZ - .026f, front = railZ + .022f, top = railY + .016f;
                // Window: half width/height to the frame tube's centreline, corner radius, tube radius, lean (top rearward).
                const float hw = .0165f, hh = .0125f, corner = .0060f, tube = .0016f, lean = 8f;
                float zc = railZ + .011f;
                double t = lean * Math.PI / 180;
                float cos = (float)Math.Cos(t), sin = (float)Math.Sin(t);
                // Base: clamp and a box housing with a chamfered nose and a sloped rear.
                Slab(metal, 0, .028f, .002f, rear, railY + .001f, .002f, front, railY + .001f, .002f, front, top - .006f, .003f,
                    front - .006f, top, .003f, rear + .008f, top, .003f, rear, top - .004f, .003f);
                // Frame foot: a full-width plinth joining the lower frame rail to the base.
                float footY = cy - hh * cos;
                float footZ = zc + hh * sin;
                Slab(metal, 0, 2 * hw + .002f, .0008f, footZ - .0060f, top - .002f, .0012f, footZ + .0060f, top - .002f, .0012f,
                    footZ + .0040f, footY + .0010f, .0012f, footZ - .0040f, footY + .0010f, .0012f);
                // Frame: a round-section tube swept round the rounded rectangle.
                int k = radial >= 32 ? 6 : radial >= 16 ? 4 : radial >= 10 ? 2 : 1;
                var loop = new List<Float3>();
                void Corner(float cx, float cv, double from)
                {
                    for (int i = 0; i <= k; i++)
                    {
                        double ang = from + (Math.PI / 2) * i / k;
                        float x = cx + corner * (float)Math.Cos(ang), v = cv + corner * (float)Math.Sin(ang);
                        loop.Add(new Float3(x, cy + v * cos, zc - v * sin));
                    }
                }
                Corner(hw - corner, hh - corner, 0);
                Corner(-hw + corner, hh - corner, Math.PI / 2);
                Corner(-hw + corner, -hh + corner, Math.PI);
                Corner(hw - corner, -hh + corner, 1.5 * Math.PI);
                a.Add(ShapeKit.ClosedTube(loop, tube, new Float3(0, 0, 1), Math.Max(6, radial / 3)), new Float3(0, 0, 0), Quat.Identity, metal);
                // Glass pane seated inside the frame tube, in the lean plane; local A = X, B = up, thickness along the bore.
                float gw = hw - tube * .6f, gh = hh - tube * .6f, gr = corner - tube * .6f;
                var pane = ShapeKit.Slab(new[]
                {
                    new ProfileCorner(-gw, -gh, gr), new ProfileCorner(gw, -gh, gr), new ProfileCorner(gw, gh, gr), new ProfileCorner(-gw, gh, gr)
                }, .0010f, 0, Math.Max(2, arc * 2), 0);
                a.Add(pane, new Float3(0, cy, zc), LeanedZToX(-lean), Glass);
                if (detail)
                {
                    // Dot emitter at the rear of the base, aimed at the pane.
                    Slab(metal, 0, .010f, .001f, rear + .005f, top - .001f, .001f, rear + .017f, top - .001f, .001f, rear + .015f, top + .005f, .002f,
                        rear + .007f, top + .005f, .002f);
                    Plate(Recess, 0, .004f, rear + .0155f, rear + .0165f, top + .001f, top + .004f, .0005f);
                    // Brightness buttons on the right, battery cap on the left, clamp cross-bolt.
                    for (int i = 0; i < 2; i++)
                        TurnAbout(Polymer, new Float3(.014f, railY + .010f, rear + .011f + i * .010f), ZToX, Math.Max(8, radial / 2),
                            .0030f, -.0005f, .0030f, .0018f, .0024f, .0024f);
                    TurnAbout(metal, new Float3(-.014f, railY + .010f, rear + .016f), new Quat(0, -.70710677f, 0, .70710677f), Math.Max(10, radial / 2),
                        .0055f, -.0005f, .0055f, .0020f, .0048f, .0028f);
                    Plate(Steel, .0145f, .0020f, front - .012f, front - .004f, railY + .003f, railY + .008f, .0015f);
                }
            }

            /// <summary><see cref="ZToX"/> followed by a pitch of <paramref name="degrees"/> about +X (negative tips the top rearward).</summary>
            private static Quat LeanedZToX(float degrees)
            {
                double h = degrees * Math.PI / 360;
                float x = (float)Math.Sin(h), w = (float)Math.Cos(h), s = .70710677f;
                // (x,0,0,w) * (0,s,0,s)
                return new Quat(x * s, w * s, x * s, w * s);
            }

            /// <summary>Flip-up rear aperture and front post pair on the top rail (DMR and bolt-action irons).</summary>
            private void BackUpIrons(float railTop, float rearZ, float frontZ)
            {
                float line = railTop + .018f;
                // Rear: clamp, upright and an aperture ring.
                Slab(metal, 0, .022f, .002f, rearZ - .012f, railTop, .002f, rearZ + .014f, railTop, .002f, rearZ + .014f, railTop + .006f, .002f, rearZ - .012f, railTop + .006f, .002f);
                Slab(metal, 0, .016f, .0015f, rearZ - .004f, railTop + .005f, .002f, rearZ + .004f, railTop + .005f, .002f, rearZ + .003f, line + .006f, .002f, rearZ - .003f, line + .006f, .002f);
                TurnAbout(Steel, new Float3(0, line, rearZ), Quat.Identity, Math.Max(10, radial / 2), .0050f, -.0025f, .0050f, .0025f);
                // Front: clamp, protective ears and the post.
                Slab(metal, 0, .020f, .002f, frontZ - .012f, railTop, .002f, frontZ + .012f, railTop, .002f, frontZ + .012f, railTop + .006f, .002f, frontZ - .012f, railTop + .006f, .002f);
                for (int side = -1; side <= 1; side += 2)
                    Slab(metal, side * .0060f, .0025f, .0006f, frontZ - .005f, railTop + .005f, .0015f, frontZ + .005f, railTop + .005f, .0015f, frontZ + .004f, line + .004f, .0015f, frontZ - .004f, line + .004f, .0015f);
                Slab(Steel, 0, .0022f, .0005f, frontZ - .0015f, railTop + .005f, .0006f, frontZ + .0015f, railTop + .005f, .0006f, frontZ + .0010f, line, .0006f, frontZ - .0010f, line, .0006f);
            }

            /// <summary>
            /// ADR-118 M870 ghost-ring irons: a protected aperture on the receiver rail and a tall blade clamped on the
            /// barrel, both on the line <see cref="WeaponSightMounts.EyeFor"/> reports (rail + 18 mm).
            /// </summary>
            private void GhostRing(float railTop)
            {
                float line = railTop + .018f, rearZ = -.035f, frontZ = .520f, barrelTop = .078f + .0112f;
                Slab(metal, 0, .022f, .002f, rearZ - .014f, railTop, .002f, rearZ + .014f, railTop, .002f, rearZ + .014f, railTop + .006f, .002f, rearZ - .014f, railTop + .006f, .002f);
                for (int side = -1; side <= 1; side += 2)
                    Slab(metal, side * .0105f, .0030f, .0006f, rearZ - .006f, railTop + .005f, .0015f, rearZ + .006f, railTop + .005f, .0015f, rearZ + .004f, line + .009f, .002f, rearZ - .004f, line + .009f, .002f);
                TurnAbout(Steel, new Float3(0, line, rearZ), Quat.Identity, Math.Max(10, radial / 2), .0065f, -.0020f, .0065f, .0020f);
                // Front: barrel clamp, then the blade with its protective wings.
                Turn(metal, 0, .078f, radial, .0135f, frontZ - .010f, .0135f, frontZ + .010f);
                Slab(metal, 0, .008f, .001f, frontZ - .008f, barrelTop, .002f, frontZ + .008f, barrelTop, .002f, frontZ + .004f, line - .004f, .002f, frontZ - .004f, line - .004f, .002f);
                for (int side = -1; side <= 1; side += 2)
                    Slab(metal, side * .0070f, .0025f, .0006f, frontZ - .006f, barrelTop + .006f, .0015f, frontZ + .006f, barrelTop + .006f, .0015f, frontZ + .004f, line + .003f, .0015f, frontZ - .004f, line + .003f, .0015f);
                Slab(Steel, 0, .0024f, .0005f, frontZ - .0015f, line - .006f, .0006f, frontZ + .0015f, line - .006f, .0006f, frontZ + .0010f, line, .0006f, frontZ - .0010f, line, .0006f);
            }
        }
    }
}
