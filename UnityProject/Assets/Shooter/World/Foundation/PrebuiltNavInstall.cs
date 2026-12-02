#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using Shooter.Contracts;
using Shooter.Generation;
using Shooter.Generation.Environment;
using UnityEngine;
using UnityEngine.AI;

namespace Shooter.World
{
    /// <summary>
    /// ADR-133: install NavMeshData built by the native content stage from each map's NVB1 bake with the exact runtime
    /// install settings, shipped beside the map packages as one asset bundle (<c>nav-install/nav-install.bundle</c>)
    /// and a manifest that pins the bundle hash and, per map, the NVB1 blob hash it was built from. NVB1 stays the
    /// authoritative navigation (ADR-035); this is a hash-pinned derived cache. A missing, stale or mismatched cache is
    /// reported and the install is built at runtime as before, so a content-only update can never install a navmesh
    /// that differs from its package.
    /// </summary>
    public static class PrebuiltNavInstall
    {
        public const string DirectoryName = "nav-install";
        public const string ManifestName = "nav-install.json";
        public const string BundleName = "nav-install.bundle";
        public const string Schema = "shooter.nav-install.v1";

        private sealed class Entry { public string Asset = ""; public string BlobSha256 = ""; }

        private static string? openedRoot;
        private static AssetBundle? bundle;
        private static Dictionary<string, Entry>? entries;
        private static string openFailure = "";

        /// <summary>The prebuilt NavMeshData for <paramref name="mapId"/> when the cache under <paramref name="cacheRoot"/>
        /// was built from exactly <paramref name="navBlobHash"/>; otherwise false with the reason.</summary>
        public static bool TryGet(string? cacheRoot, string mapId, ContentId navBlobHash, out NavMeshData? data, out string reason)
        {
            data = null;
            if (string.IsNullOrEmpty(cacheRoot)) { reason = "no-cache-root"; return false; }
            if (!Open(cacheRoot!)) { reason = openFailure; return false; }
            if (!entries!.TryGetValue(mapId, out var entry)) { reason = "map-not-prebuilt"; return false; }
            if (!string.Equals(entry.BlobSha256, navBlobHash.ToString(), StringComparison.Ordinal)) { reason = "stale-bake"; return false; }
            data = bundle!.LoadAsset<NavMeshData>(entry.Asset);
            if (data == null) { reason = "asset-missing"; return false; }
            reason = "ok";
            return true;
        }

        private static bool Open(string cacheRoot)
        {
            string root = Path.GetFullPath(cacheRoot);
            if (string.Equals(openedRoot, root, StringComparison.OrdinalIgnoreCase)) return entries != null;
            Close();
            openedRoot = root;
            string directory = Path.Combine(root, DirectoryName);
            string manifestPath = Path.Combine(directory, ManifestName), bundlePath = Path.Combine(directory, BundleName);
            try
            {
                if (!File.Exists(manifestPath) || !File.Exists(bundlePath)) { openFailure = "not-shipped"; return false; }
                var manifest = MapJsonValue.Parse(File.ReadAllBytes(manifestPath)).Object;
                if (manifest["schema"].String != Schema) { openFailure = "manifest-schema"; return false; }
                if (manifest["unityVersion"].String != Application.unityVersion) { openFailure = "unity-version"; return false; }
                if (ContentIdentity.Hash(File.ReadAllBytes(bundlePath)).ToString() != manifest["bundleSha256"].String) { openFailure = "bundle-hash"; return false; }
                var map = new Dictionary<string, Entry>(StringComparer.Ordinal);
                foreach (var row in manifest["maps"].Array)
                {
                    var o = row.Object;
                    map[o["mapId"].String] = new Entry { Asset = o["asset"].String, BlobSha256 = o["navBlobSha256"].String };
                }
                bundle = AssetBundle.LoadFromFile(bundlePath);
                if (bundle == null) { openFailure = "bundle-load"; return false; }
                entries = map;
                return true;
            }
            catch (Exception e)
            {
                openFailure = "manifest-invalid:" + e.GetType().Name;
                Close();
                openedRoot = root;
                return false;
            }
        }

        /// <summary>Unloads the bundle (tests; a player keeps it for the process lifetime).</summary>
        public static void Close()
        {
            if (bundle != null) bundle.Unload(true);
            bundle = null;
            entries = null;
            openedRoot = null;
        }
    }
}
