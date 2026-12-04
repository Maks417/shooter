using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Shooter.Contracts;
using Shooter.Generation;
using Shooter.Generation.Environment;
using Shooter.Presentation.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Debug = UnityEngine.Debug;

/// <summary>
/// ADR-134/135 editor review diagnostic: installs each product map's packaged visuals through the real
/// <see cref="ProductMapView"/> (sky, sun, ambient, probes, decals, map surfaces) with the product post-processing,
/// and renders fixed viewpoints at Low and High. No soldiers, effects or HUD; the packages are built in the editor
/// (Mono), so this is review evidence only, never packaged-player look or visual acceptance.
/// </summary>
public static class ShooterMapCapture
{
    [Serializable] public sealed class Proof
    {
        public string result = "Verified", scope = "ADR-134/135 map look editor diagnostic; not packaged-player look or visual acceptance";
        public string[] captures; public string[] maps;
    }

    /// <summary>Eye-height views from the first spawn slot of each team toward the map centre, a view along the sun
    /// light from above the centre (the sky's sun must sit near the image centre), and an elevated overview.</summary>
    private static List<(string name, Vector3 eye, Vector3 target)> Views(byte[] metadata, Light sun)
    {
        var views = new List<(string, Vector3, Vector3)>();
        var root = MapJsonValue.Parse(metadata).Object;
        foreach (byte team in new byte[] { 1, 2 })
            foreach (var slot in root["spawnSlots"].Array)
            {
                var v = slot.Object;
                if (v["team"].Int32 != team) continue;
                var xyz = v["positionMeters"].Array;
                var feet = new Vector3((float)xyz[0].Number, (float)xyz[1].Number, (float)xyz[2].Number);
                var eye = feet + new Vector3(0f, 1.7f, 0f);
                views.Add(("team" + team, eye, new Vector3(0f, 1.6f, 0f)));
                break;
            }
        // Elevated over the centre so walls never block the sky toward the sun.
        var high = new Vector3(0f, 30f, 0f);
        views.Add(("sun", high, high - sun.transform.forward * 50f));
        views.Add(("overview", new Vector3(38f, 24f, -46f), Vector3.zero));
        // ADR-140: a low grazing view across the open ground outside the town, where texture repetition shows most.
        views.Add(("ground", new Vector3(-20f, 3f, -118f), new Vector3(40f, 0f, -96f)));
        // ADR-141: from above Harbour's quay (west side) out across the water; elsewhere out over the western apron.
        views.Add(("west", new Vector3(-28f, 16f, -30f), new Vector3(-80f, 0f, 5f)));
        return views;
    }

    /// <summary>ADR-156: a close eye-height view of the first object drawn as each licensed prop kind.</summary>
    private static List<(string name, Vector3 eye, Vector3 target)> PropViews(List<CollisionBox> boxes, MapPresentationFeatures.Decoded features)
    {
        var views = new List<(string, Vector3, Vector3)>();
        var seen = new HashSet<CoverPropKind>();
        var dressed = new HashSet<ulong>(features.DressedBoxIds);
        void Add(CoverPropKind kind, Vector3 target, float reach)
        {
            if (!seen.Add(kind)) return;
            // The eye of eight around the object whose line of sight crosses the fewest other boxes.
            Vector3 best = default; int bestHits = int.MaxValue;
            for (int step = 0; step < 8; step++)
            {
                float angle = (step * 45f + 22.5f) * Mathf.Deg2Rad;
                var eye = new Vector3(target.x + Mathf.Sin(angle) * reach, 1.7f, target.z + Mathf.Cos(angle) * reach);
                int hits = 0;
                foreach (var box in boxes)
                {
                    var bounds = new Bounds(new Vector3(box.Center.X, box.Center.Y, box.Center.Z), new Vector3(box.Size.X, box.Size.Y, box.Size.Z));
                    if (bounds.Contains(target)) continue;
                    var ray = new Ray(eye, (target - eye).normalized);
                    if (bounds.Contains(eye) || (bounds.IntersectRay(ray, out float distance) && distance < (target - eye).magnitude)) hits++;
                }
                if (hits < bestHits) { bestHits = hits; best = eye; }
            }
            views.Add(("prop-" + ProductMapProps.ModelFor(kind), best, target));
        }
        foreach (var box in boxes)
            if (ProductMapProps.Draws(box, dressed))
                Add(CoverPropDressing.KindFor(box), new Vector3(box.Center.X, box.Center.Y, box.Center.Z), 2.4f + Mathf.Max(box.Size.X, box.Size.Z) * 0.6f);
        foreach (var vehicle in features.Vehicles)
            if (CoverPropDressing.LicensedVehicle(vehicle.Kind))
                Add(CoverPropDressing.Vehicle(vehicle.Kind, vehicle.Center, vehicle.Size, vehicle.Facing).Kind, new Vector3(vehicle.Center.X, vehicle.Center.Y, vehicle.Center.Z), 7f);
        return views;
    }

    /// <summary>ADR-158: an outdoor eye-height view of one door and one window per map, the least obstructed of each.</summary>
    private static List<(string name, Vector3 eye, Vector3 target)> OpeningViews(List<CollisionBox> boxes, string mapId)
    {
        var views = new List<(string, Vector3, Vector3)>();
        var openings = BuildingOpenings.Find(ProductMapPlanner.Generate(mapId));
        foreach (bool window in new[] { false, true })
        {
            Vector3 bestEye = default, bestTarget = default; int bestHits = int.MaxValue;
            foreach (var o in openings)
            {
                if (o.Outward == 0 || (window ? !o.Window : !o.GroundDoor)) continue;
                var target = new Vector3(o.Center.X, o.Center.Y, o.Center.Z);
                var normal = o.AlongX ? new Vector3(0f, 0f, o.Outward) : new Vector3(o.Outward, 0f, 0f);
                var along = o.AlongX ? Vector3.right : Vector3.forward;
                var eye = target + normal * 4.5f + along * 2.2f; eye.y = 1.7f;
                int hits = 0;
                foreach (var box in boxes)
                {
                    var bounds = new Bounds(new Vector3(box.Center.X, box.Center.Y, box.Center.Z), new Vector3(box.Size.X, box.Size.Y, box.Size.Z));
                    var ray = new Ray(eye, (target - eye).normalized);
                    if (bounds.Contains(eye) || (bounds.IntersectRay(ray, out float distance) && distance < (target - eye).magnitude - 0.5f)) hits++;
                }
                if (hits < bestHits) { bestHits = hits; bestEye = eye; bestTarget = target; }
            }
            if (bestHits != int.MaxValue) views.Add((window ? "opening-window" : "opening-door", bestEye, bestTarget));
        }
        return views;
    }

    public static void Capture() => Guard(() =>
    {
        ShooterBuild.CheckToolchain();
        string output = Path.GetFullPath(ShooterBuild.Argument("-shooterCaptureRoot"));
        if (!output.StartsWith(Path.Combine(ShooterBuild.RepositoryRoot, "Artifacts") + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Output must stay under repository Artifacts.");
        Directory.CreateDirectory(output);
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var captures = new List<string>();
        var proof = new Proof { maps = new[] { "training-compound", "depot-yard", "oil-depot" } };
        var camera = new GameObject("Map capture camera").AddComponent<Camera>();
        camera.fieldOfView = 70f; camera.nearClipPlane = .05f; camera.farClipPlane = 400f;
        camera.clearFlags = CameraClearFlags.Skybox;
        var sun = new GameObject("Product sun").AddComponent<Light>();
        sun.type = LightType.Directional; sun.shadows = LightShadows.Soft; sun.shadowStrength = .92f;
        RenderSettings.sun = sun;
        ProductPostProcessing.Attach(camera);
        var hash = ContentIdentity.Hash(Encoding.ASCII.GetBytes("map-capture"));
        foreach (var (level, label) in new[] { (0, "low"), (2, "high") })
        {
            QualitySettings.SetQualityLevel(level, true);
            ProductPostProcessing.Apply(level);
            foreach (string mapId in proof.maps)
            {
                var package = MapPackageBuilder.Build(mapId, label, hash);
                var visuals = PackagedVisualPayloads.FromBuild(package);
                var boxes = new List<CollisionBox>();
                foreach (var box in package.Plan.CollisionBoxes) if (box.Gameplay) boxes.Add(box);
                var view = ProductMapView.Create(null);
                try
                {
                    view.Install(boxes, package.MetadataBytes, mapId, visuals);
                    LogSolidsProbes(view, mapId, label);
                    var views = Views(package.MetadataBytes, sun);
                    views.AddRange(PropViews(boxes, ProductMapView.PublishedFeatures(visuals, mapId)));
                    views.AddRange(OpeningViews(boxes, mapId));
                    foreach (var (name, eye, target) in views)
                    {
                        camera.transform.position = eye; camera.transform.LookAt(target);
                        string path = Path.Combine(output, $"{label}-{mapId}-{name}.png");
                        ShooterFeatureBuild.Render(camera, path);
                        captures.Add(path);
                        LogMapDraws(view, camera, mapId, label, name);
                    }
                }
                finally { UnityEngine.Object.DestroyImmediate(view.gameObject); }
            }
        }
        proof.captures = captures.ToArray();
        ShooterBuild.WriteJson(ShooterBuild.Argument("-shooterReport"), proof);
        Debug.Log("SHOOTER_MAP_CAPTURE files=" + captures.Count);
    });

    /// <summary>
    /// ADR-138 diagnostic: the map renderers (solids, ground, apron, cover overlays) whose bounds the camera frustum
    /// includes, with their submesh draws and triangles. Editor geometry only; not a player draw-call measurement.
    /// </summary>
    private static void LogMapDraws(ProductMapView view, Camera camera, string mapId, string tier, string shot)
    {
        var planes = GeometryUtility.CalculateFrustumPlanes(camera);
        int renderers = 0, draws = 0, solidsDraws = 0; long triangles = 0;
        foreach (var renderer in view.GetComponentsInChildren<MeshRenderer>())
        {
            if (!GeometryUtility.TestPlanesAABB(planes, renderer.bounds)) continue;
            var mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
            renderers++; draws += mesh.subMeshCount;
            if (renderer.transform.parent != null && renderer.transform.parent.name == "Product map solids") solidsDraws += mesh.subMeshCount;
            for (int s = 0; s < mesh.subMeshCount; s++) triangles += mesh.GetIndexCount(s) / 3;
        }
        Debug.Log($"SHOOTER_MAP_CAPTURE_DRAWS map={mapId} tier={tier} shot={shot} renderers={renderers} draws={draws} solidsDraws={solidsDraws} triangles={triangles}");
    }

    /// <summary>ADR-138 diagnostic: the reflection probes Unity blends for each map solids renderer, with their weights.</summary>
    private static void LogSolidsProbes(ProductMapView view, string mapId, string tier)
    {
        var blend = new List<UnityEngine.Rendering.ReflectionProbeBlendInfo>();
        var solids = view.transform.Find("Product map solids");
        if (solids == null) return;
        foreach (var renderer in solids.GetComponentsInChildren<MeshRenderer>())
        {
            renderer.GetClosestReflectionProbes(blend);
            var parts = new List<string>();
            foreach (var info in blend)
            {
                var p = info.probe.transform.position;
                parts.Add($"({p.x:0},{p.z:0})x{info.weight:0.00}");
            }
            var b = renderer.bounds;
            Debug.Log($"SHOOTER_MAP_CAPTURE_PROBES map={mapId} tier={tier} renderer={renderer.name} x=[{b.min.x:0.0},{b.max.x:0.0}] z=[{b.min.z:0.0},{b.max.z:0.0}] probes={string.Join(" ", parts)}");
        }
    }

    /// <summary>
    /// Calibration diagnostic for the licensed sky layout: renders 8 headings at the catalog sun elevation from above the
    /// centre of each map and logs where the brightest pixel falls, so the sun azimuth convention can be checked.
    /// </summary>
    public static void SunProbe() => Guard(() =>
    {
        ShooterBuild.CheckToolchain();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var camera = new GameObject("Sun probe camera").AddComponent<Camera>();
        camera.fieldOfView = 60f; camera.nearClipPlane = .05f; camera.farClipPlane = 400f; camera.clearFlags = CameraClearFlags.Skybox;
        var sun = new GameObject("Product sun").AddComponent<Light>(); sun.type = LightType.Directional; RenderSettings.sun = sun;
        ProductPostProcessing.Attach(camera);
        QualitySettings.SetQualityLevel(0, true); ProductPostProcessing.Apply(0);
        var hash = ContentIdentity.Hash(Encoding.ASCII.GetBytes("sun-probe"));
        var catalog = EnvironmentArtCatalog.Load();
        string mapId = "training-compound";
        var package = MapPackageBuilder.Build(mapId, "low", hash);
        var boxes = new List<CollisionBox>(); foreach (var box in package.Plan.CollisionBoxes) if (box.Gameplay) boxes.Add(box);
        var view = ProductMapView.Create(null);
        try
        {
            view.Install(boxes, package.MetadataBytes, mapId, PackagedVisualPayloads.FromBuild(package));
            var sky = catalog.Skies["compound"];
            // Only the sun disc (tens of thousands times the sky) stays visible at this exposure.
            RenderSettings.skybox.SetFloat("_Exposure", .0004f);
            var target = new RenderTexture(320, 320, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); target.Create();
            var pixels = new Texture2D(320, 320, TextureFormat.RGB24, false);
            Vector3 expected = EnvironmentArtCatalog.TowardSun(sky.SunU, sky.SunElevation);
            float expectedYaw = Mathf.Atan2(expected.x, expected.z) * Mathf.Rad2Deg;
            for (int step = 0; step < 16; step++)
            {
                float yaw = step * 22.5f;
                camera.transform.position = new Vector3(0f, 60f, 0f);
                camera.transform.rotation = Quaternion.Euler(-sky.SunElevation, yaw, 0f);
                var request = new UnityEngine.Rendering.Universal.UniversalRenderPipeline.SingleCameraRequest { destination = target };
                UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(camera, request);
                RenderTexture.active = target; pixels.ReadPixels(new Rect(0, 0, 320, 320), 0, 0); pixels.Apply(); RenderTexture.active = null;
                var c = pixels.GetPixels32(); int best = 0, bx = 0, by = 0; long sum = 0;
                for (int i = 0; i < c.Length; i++) { int l = c[i].r + c[i].g + c[i].b; sum += l; if (l > best) { best = l; bx = i % 320; by = i / 320; } }
                Debug.Log($"SHOOTER_SUN_PROBE yaw={yaw} brightest={best} at={bx},{by} mean={sum / c.Length} expectedYaw={expectedYaw:0.0}");
            }
        }
        finally { UnityEngine.Object.DestroyImmediate(view.gameObject); }
    });

    private static void Guard(Action body) { try { body(); } catch (Exception error) { Debug.LogError("SHOOTER_FAILURE: " + error); EditorApplication.Exit(1); } }
}
