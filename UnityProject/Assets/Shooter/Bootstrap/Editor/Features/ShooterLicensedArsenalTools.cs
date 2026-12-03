#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Shooter.Contracts;
using Shooter.Generation;
using Shooter.Generation.Environment;
using Shooter.Presentation.Rig;
using Shooter.Presentation.View;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Debug = UnityEngine.Debug;
using EntityId = Shooter.Contracts.EntityId;

/// <summary>
/// ADR-153 licensed arsenal review (-shooterCaptureRoot &lt;dir&gt; [-shooterWeapon &lt;name&gt;]). For every gun and the
/// knife it writes:
/// <list type="bullet">
/// <item>a survey of the weapon's licensed first-person pack at rest (when it has one): a proposed weapon-space
/// placement (bore along +Z from the authored sight line, pistol grip top at the recipe's right-hand grip) with the support
/// palm, sight eye and rail carried into weapon space, as a <c>visual.licensedProp</c> block (survey.json);</item>
/// <item>side and top renders of the baked licensed model (the definition's, else the proposed one) over the packaged
/// procedural gun, with markers at the recipe sockets (yellow), the licensed points (cyan) and the measured grips
/// (magenta).</item>
/// </list>
/// </summary>
public static class ShooterLicensedArsenalCapture
{
    private const int Width = 1600, Height = 800;

    public static void Capture()
    {
        try
        {
            ShooterBuild.CheckToolchain();
            string output = Path.GetFullPath(ShooterBuild.Argument("-shooterCaptureRoot")); Directory.CreateDirectory(output);
            string only = ShooterBuild.Argument("-shooterWeapon", "");
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            string describe = ShooterBuild.Argument("-shooterDescribe", "");
            if (describe.Length > 0)
            {
                foreach (var path in describe.Split(',')) Describe(path);
                EditorApplication.Exit(0);
                return;
            }
            var owned = new List<UnityEngine.Object>();
            var stage = new GameObject("Licensed arsenal review");
            var survey = new StringBuilder("{\n");
            bool firstSurvey = true;
            try
            {
                var sun = new GameObject("Sun").AddComponent<Light>(); sun.transform.SetParent(stage.transform, false);
                sun.type = LightType.Directional; sun.intensity = 1.4f; sun.transform.rotation = Quaternion.Euler(35, -60, 0);
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = new Color(.55f, .57f, .6f);
                var camera = new GameObject("Review camera").AddComponent<Camera>(); camera.transform.SetParent(stage.transform, false);
                camera.orthographic = true; camera.nearClipPlane = .01f; camera.farClipPlane = 10f;
                camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.82f, .84f, .86f);
                var unlit = Shader.Find("Universal Render Pipeline/Unlit") ?? throw new InvalidOperationException("URP Unlit shader missing.");
                var lit = Shader.Find("Universal Render Pipeline/Lit") ?? throw new InvalidOperationException("URP Lit shader missing.");
                Material Flat(Shader shader, Color c) { var m = new Material(shader); m.SetColor("_BaseColor", c); owned.Add(m); return m; }
                var ghostMaterial = Flat(lit, new Color(.85f, .55f, .2f));
                var socketMaterial = Flat(unlit, Color.yellow); var pointMaterial = Flat(unlit, Color.cyan); var gripMaterial = Flat(unlit, Color.magenta);

                var weapons = WeaponVisualProfiles.All.Where(p => p.Family != WeaponVisualFamily.Throwable).Select(p => p.DefinitionId)
                    .Where(id => id.ToString().EndsWith("/" + only, StringComparison.Ordinal) || only.Length == 0).Distinct().ToArray();
                foreach (var weapon in weapons)
                {
                    var profile = WeaponVisualProfiles.Resolve(weapon, 0);
                    string name = weapon.ToString().Substring("weapons/".Length);
                    var source = WeaponMeshCatalog.All.FirstOrDefault(s => s.MeshKey == profile.MeshAssetKey);
                    var recipeSockets = source?.Recipe != null ? WeaponGeometry.Sockets(source.Recipe).ToDictionary(s => s.Id, s => SocketPoint(s)) : new Dictionary<string, Vector3>();
                    var view = LicensedViewDefinitions.For(weapon);
                    LicensedPropDefinition? proposal = null;
                    var existing = LicensedProps.ForMeshKey(profile.MeshAssetKey);
                    if (existing?.ModelPath != null && existing.IsGun && source?.Recipe != null)
                    {
                        proposal = SurveyStatic(name, existing, recipeSockets, WeaponGeometry.Build(source.Recipe).Lods[0], owned, out string json);
                        survey.Append(firstSurvey ? "" : ",\n").Append("  \"").Append(weapon).Append("\": ").Append(json);
                        firstSurvey = false;
                    }
                    else if (view != null && view.Gun == null)
                    {
                        proposal = Survey(weapon, view, profile.MeshAssetKey, recipeSockets,
                            source?.Recipe != null ? WeaponGeometry.Build(source.Recipe).Lods[0] : null, profile.Family == WeaponVisualFamily.PrimaryGun, owned, out string json);
                        survey.Append(firstSurvey ? "" : ",\n").Append("  \"").Append(weapon).Append("\": ").Append(json);
                        firstSurvey = false;
                    }
                    var definition = proposal ?? LicensedProps.ForMeshKey(profile.MeshAssetKey);
                    var root = new GameObject("Review " + name); root.transform.SetParent(stage.transform, false);
                    var licensed = new GameObject("Licensed"); licensed.transform.SetParent(root.transform, false);
                    var ghost = new GameObject("Procedural"); ghost.transform.SetParent(root.transform, false);
                    var markers = new GameObject("Markers"); markers.transform.SetParent(root.transform, false);
                    Bounds bounds = new Bounds(Vector3.zero, Vector3.one * .1f);
                    if (definition != null)
                    {
                        var art = LicensedPropMesh.Load(definition, owned.Add);
                        Draw(licensed.transform, art.Mesh, art.Materials);
                        if (art.Magazine != null) Draw(licensed.transform, art.Magazine, art.MagazineMaterials!);
                        if (art.Cycle != null) Draw(licensed.transform, art.Cycle, art.CycleMaterials!);
                        bounds = art.Mesh.bounds;
                        if (definition.IsGun)
                        {
                            Marker(markers.transform, V(definition.Support!.Value), pointMaterial, .012f);
                            Marker(markers.transform, V(definition.SightEye!.Value), pointMaterial, .012f);
                            if (definition.Rail is Float3 rail) Marker(markers.transform, V(rail), pointMaterial, .012f);
                            Marker(markers.transform, V(art.Muzzle), pointMaterial, .012f);
                            var trigger = recipeSockets.TryGetValue("right-hand-grip", out var t) ? t : Vector3.zero;
                            var (top, up, radius) = AuthoredHandGrip.MeasurePistolGrip(art.Body, F(trigger));
                            Marker(markers.transform, V(top), gripMaterial, .01f);
                            Marker(markers.transform, V(top) - V(up) * .08f, gripMaterial, .01f);
                            var (axis, half) = AuthoredHandGrip.MeasureHandguard(art.Body, definition.Support!.Value, art.CycleData);
                            Marker(markers.transform, V(axis), gripMaterial, Mathf.Max(.006f, half));
                        }
                    }
                    if (source?.Recipe != null)
                    {
                        var build = WeaponGeometry.Build(source.Recipe);
                        Draw(ghost.transform, Upload(build.Lods[0], owned), new[] { ghostMaterial });
                        Draw(ghost.transform, Upload(build.Magazine, owned), new[] { ghostMaterial });
                        foreach (var socket in recipeSockets) Marker(markers.transform, socket.Value, socketMaterial, .01f);
                        if (definition == null) bounds = Upload(build.Lods[0], owned).bounds;
                    }
                    var center = bounds.center; float span = Mathf.Max(bounds.size.z, bounds.size.y * 2f) * .6f + .05f;
                    foreach (var (label, direction, up) in new[] { ("side", Vector3.right, Vector3.up), ("top", Vector3.up, Vector3.forward) })
                    {
                        camera.orthographicSize = span * .5f * Height / (float)Width * 2f;
                        camera.transform.SetPositionAndRotation(center + direction * 2f, Quaternion.LookRotation(-direction, up));
                        licensed.SetActive(true); ghost.SetActive(false);
                        var a = Grab(camera);
                        licensed.SetActive(false); ghost.SetActive(true);
                        var b = Grab(camera);
                        licensed.SetActive(true);
                        var both = Grab(camera);
                        var overlay = new Texture2D(Width, Height * 2, TextureFormat.RGB24, false);
                        overlay.SetPixels(0, Height, Width, Height, Blend(a, b));
                        overlay.SetPixels(0, 0, Width, Height, both.GetPixels());
                        overlay.Apply();
                        File.WriteAllBytes(Path.Combine(output, name + "-" + label + ".png"), overlay.EncodeToPNG());
                        foreach (var tex in new[] { a, b, both, overlay }) UnityEngine.Object.DestroyImmediate(tex);
                    }
                    UnityEngine.Object.DestroyImmediate(root);
                    Debug.Log("SHOOTER_ARSENAL_CAPTURE " + name + " licensed=" + (definition != null));
                }
                survey.Append("\n}\n");
                File.WriteAllText(Path.Combine(output, "survey.json"), survey.ToString());
            }
            finally
            {
                foreach (var o in owned) if (o != null) UnityEngine.Object.DestroyImmediate(o);
                UnityEngine.Object.DestroyImmediate(stage);
            }
            EditorApplication.Exit(0);
        }
        catch (Exception error) { Debug.LogError("SHOOTER_FAILURE: " + error); EditorApplication.Exit(1); }
    }

    /// <summary>
    /// The pack at rest: bore from the authored sight line (the knife: from the right hand to the blade tip), up from the
    /// pack camera, the grip top from the right hand (between the wrist and the index and little knuckles, centred on
    /// the bore plane) placed on the recipe's right-hand grip.
    /// </summary>
    private static LicensedPropDefinition Survey(DefinitionId weapon, LicensedViewDefinition view, string meshKey,
        Dictionary<string, Vector3> recipe, MeshData? procedural, bool rifle, List<UnityEngine.Object> owned, out string json)
    {
        var holder = new GameObject("Survey " + weapon);
        try
        {
            using var rig = LicensedWeaponRig.Load(view.Resource, view.Model, holder.transform, owned.Add, view.Slots, view.CameraBone, view.ClipFolder);
            rig.Sample(view.ClipFor(LicensedClipRole.Idle), 0f);
            var bone = rig.Bone(view.WeaponBone) ?? throw new InvalidOperationException("no weapon bone " + view.WeaponBone);
            Vector3 Local(Vector3 world) => Quaternion.Inverse(bone.rotation) * (world - bone.position);
            Vector3 LocalDir(Vector3 world) => Quaternion.Inverse(bone.rotation) * world;
            Vector3 Joint(string? n) => n != null && rig.Bone(n) is Transform t ? Local(t.position) : throw new InvalidOperationException("no bone " + n);
            var right = LicensedArmBones.For(view.ArmRig, "R"); var left = LicensedArmBones.For(view.ArmRig, "L");
            Vector3 Palm(LicensedArmBones arm) => (Joint(arm.Hand) * 2f + Joint(arm.Digits[1][0]) + Joint(arm.Digits[4][0])) / 4f;
            var grip = Palm(right); var support = Palm(left);
            Vector3 bore;
            if (view.Sight is LicensedSightLine sight) bore = (V(sight.Front) - V(sight.Rear)).normalized;
            else
            {
                // The knife: the farthest drawn vertex from the grip is the blade tip.
                var tip = grip; float far = 0f;
                foreach (var r in rig.Renderers)
                {
                    var mesh = new Mesh();
                    if (r is SkinnedMeshRenderer s) { s.BakeMesh(mesh, false); foreach (var v in mesh.vertices) Consider(Local(r.transform.position + r.transform.rotation * v)); }
                    else foreach (var v in r.GetComponent<MeshFilter>().sharedMesh.vertices) Consider(Local(r.transform.TransformPoint(v)));
                    UnityEngine.Object.DestroyImmediate(mesh);
                }
                void Consider(Vector3 p) { float d = (p - grip).sqrMagnitude; if (d > far) { far = d; tip = p; } }
                bore = (tip - grip).normalized;
            }
            var camera = rig.CameraBone ?? rig.Root.transform;
            var up = Vector3.ProjectOnPlane(LocalDir(camera.up), bore).normalized;
            // weapon = R · (bone − origin): R turns the bore onto +Z and the view up onto +Y.
            var R = Quaternion.Inverse(Quaternion.LookRotation(bore, up));
            var gw = R * grip; var gripOnPlane = Quaternion.Inverse(R) * new Vector3(0f, gw.y, gw.z);
            var target = recipe.TryGetValue("right-hand-grip", out var g) ? g : Vector3.zero;
            // The palm centre sits ~3 cm under the grip top the recipe socket marks.
            var origin = gripOnPlane - Quaternion.Inverse(R) * (target + (view.Sight.HasValue ? new Vector3(0f, -.03f, 0f) : Vector3.zero));
            bool gun = view.Sight.HasValue;
            var euler = R.eulerAngles; Vector3 Signed(Vector3 e) => new Vector3(Wrap(e.x), Wrap(e.y), Wrap(e.z));
            var rotation = Signed(euler);
            float scale = 1f;
            LicensedPropMesh Trial() => LicensedPropMesh.Load(new LicensedPropDefinition(meshKey, null, null, F(origin), scale, F(rotation), fromView: weapon,
                support: default(Float3), sightEye: default(Float3)), owned.Add);
            if (gun && procedural != null)
            {
                // A first-person pack may draw its gun larger than life (the pistol pack's is about twice): scale it to the
                // recipe's length, butt (or slide back) to muzzle, when the two differ by more than 30 % (a rifle stock may differ less).
                float proceduralRear = float.MaxValue;
                foreach (var p in procedural.Positions) proceduralRear = Mathf.Min(proceduralRear, p.Z);
                var first = Trial();
                float ratio = (recipe["muzzle"].z - proceduralRear) / (first.Muzzle.Z - first.Mesh.bounds.min.z);
                if (Mathf.Abs(ratio - 1f) > .3f) scale = (float)Math.Round(ratio, 3);
                // Put the licensed pistol grip where the procedural one is: both measured the same way (ADR-129 slices).
                var (want, _, _) = AuthoredHandGrip.MeasurePistolGrip(procedural, F(target));
                for (int pass = 0; pass < 12; pass++)
                {
                    var (have, _, _) = AuthoredHandGrip.MeasurePistolGrip(Trial().Body, F(target));
                    var delta = new Vector3(0f, have.Y - want.Y, have.Z - want.Z);
                    origin += Quaternion.Inverse(R) * delta / scale;
                    if (delta.magnitude < .001f) break;
                }
            }
            Vector3 W(Vector3 p) => R * (p - origin) * scale;
            // Third person wraps only a rifle's handguard; a sidearm keeps the recipe's support point by its aligned grip.
            var supportW = !gun ? Vector3.zero : rifle ? W(support) : recipe["left-hand-grip"]; supportW.x = 0f;
            Vector3? eye = null, rail = null;
            if (view.Sight is LicensedSightLine s2) eye = W(V(s2.Rear)) - Vector3.forward * s2.EyeReliefMeters;
            if (view.Rail is Float3 r2) rail = W(V(r2));
            var text = new StringBuilder("{ \"fromView\": true, ");
            text.Append("\"origin\": ").Append(J(origin)).Append(", \"scale\": ").Append(scale.ToString("0.###", CultureInfo.InvariantCulture))
                .Append(", \"rotationDegrees\": ").Append(J(rotation));
            if (gun) text.Append(", \"support\": ").Append(J(supportW)).Append(", \"sightEye\": ").Append(J(eye!.Value));
            if (rail.HasValue) text.Append(", \"rail\": ").Append(J(rail.Value));
            text.Append(" }");
            json = text.ToString();
            return new LicensedPropDefinition(meshKey, null, null, F(origin), scale, F(rotation), fromView: weapon,
                support: gun ? F(supportW) : (Float3?)null, sightEye: gun ? F(eye!.Value) : (Float3?)null, rail: rail.HasValue ? F(rail.Value) : (Float3?)null);
        }
        finally { UnityEngine.Object.DestroyImmediate(holder); }
    }

    /// <summary>
    /// ADR-153 static model at its definition's (real-world) scale: centred on the bore plane at the muzzle, its bore at
    /// the recipe muzzle's height, its pistol grip axis where the procedural one is (both measured the same way), the
    /// support point at the recipe's left-hand-grip station just above the handguard's bottom. Logs a top/bottom profile along the bore
    /// (SHOOTER_ARSENAL_PROFILE) for placing the sight line and rail by hand.
    /// </summary>
    private static LicensedPropDefinition SurveyStatic(string name, LicensedPropDefinition d, Dictionary<string, Vector3> recipe, MeshData procedural,
        List<UnityEngine.Object> owned, out string json)
    {
        var R = Quaternion.Euler(V(d.RotationDegrees));
        var origin = V(d.Origin); float scale = d.Scale;
        LicensedPropDefinition With(Vector3 o, float s, Vector3? support = null) => new LicensedPropDefinition(d.MeshKey, d.Resource, d.Model, F(o), s,
            d.RotationDegrees, support: support.HasValue ? F(support.Value) : d.Support, sightEye: d.SightEye, rail: d.Rail, magazine: d.Magazine,
            cycle: d.Cycle, slots: d.Slots.ToArray(), hide: d.Hide, finish: d.Finishes.ToArray());
        LicensedPropMesh Trial() => LicensedPropMesh.Load(With(origin, scale), owned.Add);
        var target = recipe["right-hand-grip"];
        var (want, _, _) = AuthoredHandGrip.MeasurePistolGrip(procedural, F(target));
        for (int pass = 0; pass < 16; pass++)
        {
            var art = Trial();
            var (have, _, _) = pass < 2 ? (F(target), default(Float3), 0f) : AuthoredHandGrip.MeasurePistolGrip(art.Body, F(target));
            // MeasurePistolGrip gives the socket back when it finds no grip: keep the definition's origin along the bore then.
            bool found = pass >= 2 && !(have.X == target.x && have.Y == target.y && have.Z == target.z);
            if (pass >= 2 && !found) Debug.LogWarning("SHOOTER_ARSENAL_PROFILE " + name + ": no pistol grip below the origin; z kept");
            var delta = new Vector3(art.Muzzle.X, art.Muzzle.Y - recipe["muzzle"].y, found ? have.Z - want.Z : 0f);
            origin += Quaternion.Inverse(R) * delta / scale;
            if (pass >= 2 && delta.magnitude < .0005f) break;
        }
        var final = Trial();
        var parts = new[] { final.Body, final.CycleData, final.MagazineData };
        var (gripTop, _, _) = AuthoredHandGrip.MeasurePistolGrip(final.Body, F(target));
        var log = new StringBuilder("SHOOTER_ARSENAL_PROFILE " + name + " scale=" + scale.ToString("0.#####", CultureInfo.InvariantCulture)
            + " muzzle=" + J(V(final.Muzzle)) + " rear=" + Math.Round(final.Mesh.bounds.min.z, 4).ToString(CultureInfo.InvariantCulture)
            + " grip=" + J(V(gripTop)) + " wantGrip=" + J(V(want)));
        foreach (var socket in recipe) log.Append("\n  socket ").Append(socket.Key).Append(' ').Append(J(socket.Value));
        if (final.Magazine != null) log.Append("\n  magazine ").Append(J(final.Magazine.bounds.min)).Append(' ').Append(J(final.Magazine.bounds.max));
        if (final.Cycle != null) log.Append("\n  cycle ").Append(J(final.Cycle.bounds.min)).Append(' ').Append(J(final.Cycle.bounds.max));
        (float top, float bottom) Station(float z, float halfWidth)
        {
            // Slices, not vertices: a low-poly barrel has vertices only at its ends.
            float top = float.MinValue, bottom = float.MaxValue;
            var cut = new List<Float3>();
            foreach (var data in parts) if (data != null) AuthoredHandGrip.Slice(data, 2, z, cut);
            foreach (var p in cut) if (Mathf.Abs(p.X) <= halfWidth) { top = Mathf.Max(top, p.Y); bottom = Mathf.Min(bottom, p.Y); }
            return (top, bottom);
        }
        for (float z = Mathf.Floor(final.Mesh.bounds.min.z * 100f) / 100f; z <= final.Muzzle.Z + .005f; z += .01f)
        {
            var (top, bottom) = Station(z, .012f);
            var (_, wideBottom) = Station(z, .04f);
            if (top < bottom) continue;
            log.Append("\n  z ").Append(z.ToString("0.00", CultureInfo.InvariantCulture)).Append(" top ").Append(top.ToString("0.0000", CultureInfo.InvariantCulture))
                .Append(" bottom ").Append(wideBottom.ToString("0.0000", CultureInfo.InvariantCulture));
        }
        Debug.Log(log.ToString());
        var lh = recipe["left-hand-grip"];
        var (_, under) = Station(lh.z, .04f);
        var supportPoint = new Vector3(0f, under + .01f, lh.z);
        json = "{ \"origin\": " + J(origin) + ", \"scale\": " + scale.ToString("0.#####", CultureInfo.InvariantCulture) + ", \"support\": " + J(supportPoint) + " }";
        return With(origin, scale, supportPoint);
    }

    /// <summary>Logs a Resources model's renderers: node path, materials and bounds in the model root's frame.</summary>
    private static void Describe(string path)
    {
        var prefab = Resources.Load<GameObject>(path) ?? throw new InvalidOperationException("no model " + path);
        foreach (var renderer in prefab.GetComponentsInChildren<Renderer>(true))
        {
            Mesh? mesh = renderer is SkinnedMeshRenderer s ? s.sharedMesh : renderer.GetComponent<MeshFilter>()?.sharedMesh;
            if (mesh == null) continue;
            var m = Matrix4x4.identity; string node = "";
            for (var t = renderer.transform; t != null && t != prefab.transform; t = t.parent)
            { m = Matrix4x4.TRS(t.localPosition, t.localRotation, t.localScale) * m; node = t.name + "/" + node; }
            var b = new Bounds(m.MultiplyPoint3x4(mesh.vertices[0]), Vector3.zero);
            foreach (var v in mesh.vertices) b.Encapsulate(m.MultiplyPoint3x4(v));
            Debug.Log("SHOOTER_ARSENAL_DESCRIBE " + path + " node=" + node + " tris=" + mesh.triangles.Length / 3 + " materials="
                + string.Join("|", renderer.sharedMaterials.Select(x => x != null ? x.name : "null")) + " min=" + J(b.min) + " max=" + J(b.max));
        }
    }

    private static float Wrap(float degrees) { degrees %= 360f; if (degrees > 180f) degrees -= 360f; if (degrees < -180f) degrees += 360f; return (float)Math.Round(degrees, 2); }
    private static string J(Vector3 v) => string.Format(CultureInfo.InvariantCulture, "[{0}, {1}, {2}]", Math.Round(v.x, 4), Math.Round(v.y, 4), Math.Round(v.z, 4));
    private static Vector3 V(Float3 f) => new Vector3(f.X, f.Y, f.Z);
    private static Float3 F(Vector3 v) => new Float3(v.x, v.y, v.z);
    private static Vector3 SocketPoint(WeaponSocket s) => new Vector3(s.Position.X, s.Position.Y, s.Position.Z);

    private static void Draw(Transform parent, Mesh mesh, Material[] materials)
    {
        var go = new GameObject(mesh.name); go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterials = materials;
    }

    private static void Marker(Transform parent, Vector3 at, Material material, float radius)
    {
        var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        UnityEngine.Object.DestroyImmediate(sphere.GetComponent<Collider>());
        sphere.transform.SetParent(parent, false); sphere.transform.localPosition = at; sphere.transform.localScale = Vector3.one * radius * 2f;
        sphere.GetComponent<MeshRenderer>().sharedMaterial = material;
    }

    private static Mesh Upload(MeshData data, List<UnityEngine.Object> owned)
    {
        var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        mesh.SetVertices(data.Positions.Select(p => new Vector3(p.X, p.Y, p.Z)).ToList());
        mesh.SetNormals(data.Normals.Select(p => new Vector3(p.X, p.Y, p.Z)).ToList());
        mesh.SetTriangles(data.Indices.Select(i => (int)i).ToList(), 0);
        mesh.RecalculateBounds();
        owned.Add(mesh);
        return mesh;
    }

    /// <summary>
    /// ADR-153 third-person review (-shooterCaptureRoot &lt;dir&gt; [-shooterWeapon &lt;name&gt;]): a remote soldier holds each
    /// gun and the knife through the product presentation (the bound packaged visuals with the licensed weapon models),
    /// settled at rest, seen from its right side and from three-quarter front. Diagnostic only.
    /// </summary>
    public static void CaptureThirdPerson()
    {
        try
        {
            ShooterBuild.CheckToolchain();
            string output = Path.GetFullPath(ShooterBuild.Argument("-shooterCaptureRoot")); Directory.CreateDirectory(output);
            string only = ShooterBuild.Argument("-shooterWeapon", "");
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var stage = new GameObject("Licensed third-person review");
            try
            {
                var sun = new GameObject("Sun").AddComponent<Light>(); sun.transform.SetParent(stage.transform, false);
                sun.type = LightType.Directional; sun.intensity = 1.4f; sun.transform.rotation = Quaternion.Euler(40f, -60f, 0f);
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = new Color(.55f, .57f, .6f);
                var camera = new GameObject("Review camera").AddComponent<Camera>(); camera.transform.SetParent(stage.transform, false);
                camera.fieldOfView = 30f; camera.nearClipPlane = .05f; camera.farClipPlane = 50f;
                camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.82f, .84f, .86f);
                var hash = new ContentId(ShooterBuild.HashFile(ShooterBuild.LockPath));
                var presentation = ProductActorPresentation.Create(stage.transform, camera);
                presentation.BindPackagedVisuals(PackagedVisualPayloads.FromBuild(MapPackageBuilder.Build("training-compound", "low", hash)));
                var lifecycle = new ShooterFeatureBuild.HandCaptureLifecycle();
                ulong entity = 100; uint tick = 10;
                var weapons = WeaponVisualProfiles.All.Where(p => p.Family != WeaponVisualFamily.Throwable).Select(p => p.DefinitionId)
                    .Where(id => id.ToString().EndsWith("/" + only, StringComparison.Ordinal) || only.Length == 0).Distinct().ToArray();
                foreach (var weapon in weapons)
                {
                    var profile = WeaponVisualProfiles.Require(weapon);
                    string name = weapon.ToString().Substring("weapons/".Length);
                    byte slot = profile.Family == WeaponVisualFamily.Sidearm ? (byte)1 : profile.Family == WeaponVisualFamily.Melee ? (byte)2 : (byte)0;
                    var id = new EntityId(++entity);
                    lifecycle.State = new Shooter.Game.Contracts.ActorLifecycleState(id, 1, true, 100, default, 0, 0, slot, 7, 35, WeaponAction.Ready, weapon);
                    var snapshot = new Shooter.Game.Contracts.MatchViewSnapshot(1, 10, 10, 53990, Shooter.Game.Contracts.GameMatchPhase.Playing,
                        Shooter.Game.Contracts.MatchOutcome.None, Shooter.Game.Contracts.FinishReason.None, 0, 0,
                        new[] { new Shooter.Game.Contracts.ParticipantState(new Shooter.Game.Contracts.ParticipantId(2), "Bot", 1, false, id,
                            new Shooter.Game.Contracts.LifeId((uint)entity), true, 0, 0, 0) }, 0);
                    // No local human: the soldier is drawn as everyone else sees it.
                    for (int i = 0; i < 40; i++) presentation.Sync(snapshot, lifecycle, null, 0, default, false, 1f / 60f, Array.Empty<CombatEvent>(), tick++);
                    var held = stage.GetComponentsInChildren<MeshRenderer>(true).FirstOrDefault(r => r.name.StartsWith("Held ", StringComparison.Ordinal)
                        && r.transform.parent != null && r.transform.parent.name == "Actor " + id.Value);
                    string mesh = held != null ? held.GetComponent<MeshFilter>().sharedMesh.name : "none";
                    Debug.Log("SHOOTER_ARSENAL_THIRD_PERSON " + name + " held=" + mesh);
                    var views = new (string label, Vector3 eye)[] { ("side", new Vector3(2.6f, 1.25f, .35f)), ("front", new Vector3(1.4f, 1.45f, 2.2f)) };
                    foreach (var (label, eye) in views)
                    {
                        camera.transform.position = eye; camera.transform.LookAt(new Vector3(0f, 1.15f, .3f));
                        var shot = Grab(camera);
                        File.WriteAllBytes(Path.Combine(output, "tp-" + name + "-" + label + ".png"), shot.EncodeToPNG());
                        UnityEngine.Object.DestroyImmediate(shot);
                    }
                    presentation.ClearAll();
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(stage); }
            EditorApplication.Exit(0);
        }
        catch (Exception error) { Debug.LogError("SHOOTER_FAILURE: " + error); EditorApplication.Exit(1); }
    }

    private static Texture2D Grab(Camera camera)
    {
        var target = RenderTexture.GetTemporary(Width, Height, 24, RenderTextureFormat.ARGB32);
        target.antiAliasing = 4;
        camera.targetTexture = target; camera.aspect = Width / (float)Height;
        camera.Render();
        var previous = RenderTexture.active; RenderTexture.active = target;
        var texture = new Texture2D(Width, Height, TextureFormat.RGB24, false);
        texture.ReadPixels(new Rect(0, 0, Width, Height), 0, 0); texture.Apply();
        RenderTexture.active = previous; camera.targetTexture = null; RenderTexture.ReleaseTemporary(target);
        return texture;
    }

    private static Color[] Blend(Texture2D a, Texture2D b)
    {
        var pa = a.GetPixels(); var pb = b.GetPixels();
        for (int i = 0; i < pa.Length; i++) pa[i] = Color.Lerp(pa[i], pb[i], .5f);
        return pa;
    }
}
