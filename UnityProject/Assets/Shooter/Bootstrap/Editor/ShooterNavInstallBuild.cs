#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using Shooter.Contracts;
using Shooter.Generation;
using Shooter.Generation.Environment;
using Shooter.World;
using Shooter.World.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// ADR-133: builds each staged map's runtime NavMesh install data with the exact player install code
/// (<see cref="UnityNavMeshBakeInstaller.BuildInstallData"/>), checks that a second build triangulates identically,
/// and packs all maps into one asset bundle plus a manifest that pins the bundle hash and each map's NVB1 blob hash.
/// The bundle is written to <c>&lt;nav stage&gt;/nav-install/</c>; Compile-GameContent copies it beside the published
/// packages and Package-Release ships it. The temporary assets live under a scratch Assets folder that is deleted
/// before this returns, so the project tree is unchanged.
/// </summary>
public static class ShooterNavInstallBuild
{
    private const string ScratchFolder = "Assets/ShooterNavInstallScratch";

    [Serializable] public sealed class MapRow { public string mapId = "", asset = "", navBlobSha256 = ""; public int triangles; public double buildMilliseconds; }
    [Serializable] public sealed class Manifest
    {
        public string schema = PrebuiltNavInstall.Schema, unityVersion = "", bundleSha256 = "";
        public string scope = "ADR-133 derived cache: runtime NavMesh install data built from each map's NVB1 bake; NVB1 stays authoritative";
        public MapRow[] maps = Array.Empty<MapRow>();
    }

    /// <summary>Writes nav-install.bundle and nav-install.json for the given (mapId, NVB1 bytes) pairs.</summary>
    public static Manifest Write(string stageDirectory, IReadOnlyList<KeyValuePair<string, byte[]>> bakes)
    {
        string outDir = Path.Combine(stageDirectory, PrebuiltNavInstall.DirectoryName);
        string bundleBuild = Path.Combine(stageDirectory, "nav-install-build");
        if (Directory.Exists(outDir)) Directory.Delete(outDir, true);
        if (Directory.Exists(bundleBuild)) Directory.Delete(bundleBuild, true);
        Directory.CreateDirectory(outDir);
        Directory.CreateDirectory(bundleBuild);
        if (AssetDatabase.IsValidFolder(ScratchFolder)) AssetDatabase.DeleteAsset(ScratchFolder);
        AssetDatabase.CreateFolder("Assets", "ShooterNavInstallScratch");
        var rows = new List<MapRow>();
        var assetNames = new List<string>();
        try
        {
            var settings = NavSettings.SliceDefault;
            foreach (var pair in bakes)
            {
                var bake = UnityNavMeshBakeCodec.Decode(pair.Value);
                var clock = System.Diagnostics.Stopwatch.StartNew();
                var data = UnityNavMeshBakeInstaller.BuildInstallData(bake, settings);
                double ms = clock.Elapsed.TotalMilliseconds;
                // Repeat-build identity: a second build must triangulate to the same vertices and indices.
                var repeat = UnityNavMeshBakeInstaller.BuildInstallData(bake, settings);
                string first = TriangulationHash(data), second = TriangulationHash(repeat, out int triangles);
                UnityEngine.Object.DestroyImmediate(repeat);
                if (first != second) throw new InvalidOperationException("NavMesh install data for " + pair.Key + " is not reproducible.");
                string assetPath = ScratchFolder + "/" + pair.Key + ".asset";
                data.name = "NavInstall " + pair.Key;
                AssetDatabase.CreateAsset(data, assetPath);
                assetNames.Add(assetPath);
                rows.Add(new MapRow
                {
                    mapId = pair.Key, asset = assetPath.ToLowerInvariant(), navBlobSha256 = ContentIdentity.Hash(pair.Value).ToString(),
                    triangles = triangles, buildMilliseconds = ms
                });
            }
            AssetDatabase.SaveAssets();
            var build = new AssetBundleBuild { assetBundleName = PrebuiltNavInstall.BundleName, assetNames = assetNames.ToArray() };
            var result = BuildPipeline.BuildAssetBundles(bundleBuild, new[] { build },
                BuildAssetBundleOptions.ChunkBasedCompression | BuildAssetBundleOptions.StrictMode,
                BuildTarget.StandaloneWindows64);
            if (result == null) throw new InvalidOperationException("NavMesh install bundle build failed.");
            string built = Path.Combine(bundleBuild, PrebuiltNavInstall.BundleName);
            string bundlePath = Path.Combine(outDir, PrebuiltNavInstall.BundleName);
            File.Copy(built, bundlePath, true);
            var manifest = new Manifest
            {
                unityVersion = Application.unityVersion,
                bundleSha256 = ContentIdentity.Hash(File.ReadAllBytes(bundlePath)).ToString(),
                maps = rows.ToArray()
            };
            File.WriteAllText(Path.Combine(outDir, PrebuiltNavInstall.ManifestName), JsonUtility.ToJson(manifest, true) + "\n");
            Debug.Log("SHOOTER_NAV_INSTALL_PREBUILT maps=" + rows.Count + " bundleBytes=" + new FileInfo(bundlePath).Length);
            return manifest;
        }
        finally
        {
            AssetDatabase.DeleteAsset(ScratchFolder);
            if (File.Exists(ScratchFolder + ".meta")) File.Delete(ScratchFolder + ".meta");
            if (Directory.Exists(bundleBuild)) Directory.Delete(bundleBuild, true);
        }
    }

    private static string TriangulationHash(NavMeshData data) => TriangulationHash(data, out _);

    private static string TriangulationHash(NavMeshData data, out int triangles)
    {
        var instance = NavMesh.AddNavMeshData(data);
        try
        {
            var tri = NavMesh.CalculateTriangulation();
            triangles = tri.indices.Length / 3;
            var bytes = new byte[tri.vertices.Length * 12 + tri.indices.Length * 4];
            int at = 0;
            foreach (var v in tri.vertices)
            {
                Buffer.BlockCopy(BitConverter.GetBytes(v.x), 0, bytes, at, 4); Buffer.BlockCopy(BitConverter.GetBytes(v.y), 0, bytes, at + 4, 4);
                Buffer.BlockCopy(BitConverter.GetBytes(v.z), 0, bytes, at + 8, 4); at += 12;
            }
            Buffer.BlockCopy(tri.indices, 0, bytes, at, tri.indices.Length * 4);
            return ContentIdentity.Hash(bytes).ToString();
        }
        finally { NavMesh.RemoveNavMeshData(instance); }
    }
}
