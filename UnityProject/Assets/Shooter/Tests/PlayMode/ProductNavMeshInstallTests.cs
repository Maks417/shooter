#nullable enable
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using Shooter.Content.Maps;
using Shooter.Contracts;
using Shooter.Game.Contracts;
using Shooter.Generation;
using Shooter.Generation.Environment;
using Shooter.World;
using Shooter.World.Navigation;
using UnityEngine;
using UnityEngine.AI;

namespace Shooter.Tests
{
    /// <summary>
    /// ADR-114: the published native bake of every product map installs into Unity NavMesh whole. Before, only a few
    /// hundred triangles survived the install, so every runtime query missed and bots ran on the packaged fallback.
    /// </summary>
    public sealed class ProductNavMeshInstallTests
    {
        public static IEnumerable<string> ProductMaps() => MapRegistry.MapIds;

        /// <summary>ADR-133: the shipped prebuilt install data triangulates exactly like a runtime build of the same bake.</summary>
        [Test]
        public void PrebuiltInstallDataMatchesARuntimeBuild()
        {
            const string mapId = "training-compound";
            var bake = LoadBake(mapId, out var cache);
            var blobHash = ContentIdentity.Hash(UnityNavMeshBakeCodec.Encode(bake));
            if (!PrebuiltNavInstall.TryGet(cache, mapId, blobHash, out var prebuilt, out string reason))
                Assert.Inconclusive("no prebuilt nav-install for this cache: " + reason);
            NavMesh.RemoveAllNavMeshData();
            string fromBundle, fromRuntime;
            using (var install = UnityNavMeshBakeInstaller.Install(bake, NavSettings.SliceDefault, prebuilt))
            {
                Assert.That(install.Prebuilt, Is.True);
                fromBundle = TriangulationHash();
            }
            using (var install = UnityNavMeshBakeInstaller.Install(bake, NavSettings.SliceDefault))
            {
                Assert.That(install.Prebuilt, Is.False);
                fromRuntime = TriangulationHash();
            }
            Assert.That(fromBundle, Is.EqualTo(fromRuntime));
            Assert.That(PrebuiltNavInstall.TryGet(cache, mapId, ContentIdentity.Hash(new byte[] { 1 }), out _, out string stale), Is.False);
            Assert.That(stale, Is.EqualTo("stale-bake"));
        }

        private static string TriangulationHash()
        {
            var tri = NavMesh.CalculateTriangulation();
            var bytes = new byte[tri.vertices.Length * 12 + tri.indices.Length * 4];
            int at = 0;
            foreach (var v in tri.vertices)
            {
                System.Buffer.BlockCopy(System.BitConverter.GetBytes(v.x), 0, bytes, at, 4);
                System.Buffer.BlockCopy(System.BitConverter.GetBytes(v.y), 0, bytes, at + 4, 4);
                System.Buffer.BlockCopy(System.BitConverter.GetBytes(v.z), 0, bytes, at + 8, 4);
                at += 12;
            }
            System.Buffer.BlockCopy(tri.indices, 0, bytes, at, tri.indices.Length * 4);
            return ContentIdentity.Hash(bytes).ToString();
        }

        [TestCaseSource(nameof(ProductMaps))]
        public void PublishedBakeInstallsWholeAndAnswersQueriesOnItsPolygons(string mapId)
        {
            var bake = LoadBake(mapId);
            NavMesh.RemoveAllNavMeshData();
            using var install = UnityNavMeshBakeInstaller.Install(bake, NavSettings.SliceDefault);
            var tri = NavMesh.CalculateTriangulation();
            int probes = 0, hits = 0;
            string firstMiss = "none";
            for (int p = 0; p < bake.Polygons.Count; p += 7)
            {
                var centre = Centre(bake, p);
                probes++;
                if (install.TrySamplePosition(centre, 0.5f, out _)) hits++;
                else if (firstMiss == "none") firstMiss = centre.ToString();
            }
            string summary = mapId + " bakePolygons=" + bake.Polygons.Count + " installedTriangles=" + tri.indices.Length / 3 +
                             " samples=" + hits + "/" + probes + " firstMiss=" + firstMiss;
            TestContext.WriteLine("SHOOTER_NAV_INSTALL " + summary);
            Assert.That(hits, Is.GreaterThanOrEqualTo(probes * 95 / 100), summary);
        }

        /// <summary>
        /// Bot combat goals are chest points (feet + 1.15 m). The plain clearance-radius sample misses them, which sent most
        /// combat paths to the packaged fallback; the floor probe must resolve them on the native surface.
        /// </summary>
        [TestCaseSource(nameof(ProductMaps))]
        public void ChestHeightGoalsSnapToTheNativeFloor(string mapId)
        {
            var bake = LoadBake(mapId);
            NavMesh.RemoveAllNavMeshData();
            var settings = NavSettings.SliceDefault;
            using var install = UnityNavMeshBakeInstaller.Install(bake, settings);
            float radius = settings.RequiredClearance * 2f;
            int probes = 0, plainHits = 0, floorHits = 0;
            for (int p = 0; p < bake.Polygons.Count; p += 7)
            {
                var c = Centre(bake, p);
                var chest = new Float3(c.X, c.Y + 1.15f, c.Z);
                probes++;
                if (install.TrySamplePosition(chest, radius, out _)) plainHits++;
                if (install.TrySampleFloor(chest, radius, out var floor) && System.Math.Abs(floor.Y - c.Y) < 0.5f) floorHits++;
            }
            string summary = mapId + " probes=" + probes + " plainHits=" + plainHits + " floorHits=" + floorHits;
            TestContext.WriteLine("SHOOTER_NAV_CHEST_GOALS " + summary);
            Assert.That(floorHits, Is.GreaterThanOrEqualTo(probes * 95 / 100), summary);
        }

        private static Float3 Centre(UnityNavMeshBakeCodec.Bake bake, int p)
        {
            var poly = bake.Polygons[p].Indices;
            float x = 0, y = 0, z = 0;
            foreach (uint i in poly) { x += bake.Vertices[(int)i].X; y += bake.Vertices[(int)i].Y; z += bake.Vertices[(int)i].Z; }
            return new Float3(x / poly.Length, y / poly.Length, z / poly.Length);
        }

        private static UnityNavMeshBakeCodec.Bake LoadBake(string mapId) => LoadBake(mapId, out _);

        private static UnityNavMeshBakeCodec.Bake LoadBake(string mapId, out string cacheRoot)
        {
            string root = Path.GetFullPath(Path.Combine(Application.dataPath, "..", ".."));
            string lockPath = Path.Combine(root, "toolchain-lock.json");
            string cache = Path.Combine(root, "Artifacts", "map-packages-native");
            if (!File.Exists(Path.Combine(cache, "catalog.json"))) cache = Path.Combine(root, "Artifacts", "map-packages");
            if (!File.Exists(lockPath) || !Directory.Exists(cache)) Assert.Inconclusive("no map package cache");
            var toolchain = ContentIdentity.Hash(File.ReadAllBytes(lockPath));
            Assert.That(StaticMapCatalog.TryLoadPublished(cache, toolchain, out var catalog, out string diag), Is.True, diag);
            cacheRoot = cache;
            var store = new VerifiedMapPackageStore(cache, toolchain, catalog.GameplayRootHashes,
                catalog.LowVisualRootHashes, catalog.BalancedVisualRootHashes, catalog.HighVisualRootHashes);
            var key = new MapId(mapId);
            Assert.That(catalog.TryGet(key, out var entry), Is.True);
            Assert.That(store.TryLoadGameplay(key, entry.GameplayRootHash, out var published, out string loadDiag), Is.True, loadDiag);
            var fingerprint = GeneratorFingerprint.Compute(MapRecipe.GeneratorIdFor(mapId), MapRecipe.GeneratorVersion);
            var packageToolchain = new ContentId(JsonValue.Parse(published.PackageRootBytes).Object["toolchainHash"].String);
            var navigation = GeometryCodec.DecodeNavigation(ArtifactCodec.Decode(published.NavigationSgaf, ContentKind.Navigation, fingerprint, packageToolchain));
            return UnityNavMeshBakeCodec.Decode(navigation.Blob);
        }
    }
}
