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
                    foreach (var (name, eye, target) in Views(package.MetadataBytes, sun))
                    {
                        camera.transform.position = eye; camera.transform.LookAt(target);
                        string path = Path.Combine(output, $"{label}-{mapId}-{name}.png");
                        ShooterFeatureBuild.Render(camera, path);
                        captures.Add(path);
                    }
                }
                finally { UnityEngine.Object.DestroyImmediate(view.gameObject); }
            }
        }
        proof.captures = captures.ToArray();
        ShooterBuild.WriteJson(ShooterBuild.Argument("-shooterReport"), proof);
        Debug.Log("SHOOTER_MAP_CAPTURE files=" + captures.Count);
    });

    private static void Guard(Action body) { try { body(); } catch (Exception error) { Debug.LogError("SHOOTER_FAILURE: " + error); EditorApplication.Exit(1); } }
}
