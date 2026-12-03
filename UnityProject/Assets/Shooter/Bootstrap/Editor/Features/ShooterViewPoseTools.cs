#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Shooter.Contracts;
using Shooter.Generation;
using Shooter.Presentation;
using Shooter.Presentation.Rig;
using Shooter.Presentation.View;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Debug = UnityEngine.Debug;
using EntityId = Shooter.Contracts.EntityId;

/// <summary>
/// ADR-143 first-person view-pose tooling: one staged first-person view (the CaptureHandling setup), a batch sweep that
/// renders many candidate compositions in one Editor session, and a live editor window that saves into the weapon
/// definition (Tools/set_weapon_view_pose.py).
/// </summary>
internal sealed class ShooterViewPoseStage : IDisposable
{
    private readonly GameObject root;
    private readonly GeneratedSky? sky;
    private readonly ProductActorPresentation presentation;
    private readonly ShooterFeatureBuild.HandCaptureLifecycle lifecycle = new ShooterFeatureBuild.HandCaptureLifecycle();
    private ulong entity = 100;
    private uint tick = 1000;
    private EntityId shown;
    private Shooter.Game.Contracts.MatchViewSnapshot? snapshot;
    public Camera Camera { get; }
    public float Fov { get; private set; } = 80f;
    /// <summary>The licensed view model now drawn, or null (ADR-150 sight picker).</summary>
    public LicensedViewModel? LicensedView => presentation.LicensedView;

    public ShooterViewPoseStage()
    {
        root = new GameObject("View pose stage") { hideFlags = HideFlags.DontSave };
        Camera = new GameObject("View pose camera").AddComponent<Camera>(); Camera.transform.SetParent(root.transform, false);
        Camera.nearClipPlane = .05f; Camera.farClipPlane = 10;
        Camera.clearFlags = CameraClearFlags.SolidColor; Camera.backgroundColor = new Color(.16f, .20f, .25f);
        SetFov(80f);
        var key = new GameObject("View pose sun").AddComponent<Light>(); key.transform.SetParent(root.transform, false);
        key.type = LightType.Directional; key.intensity = 1.5f; key.color = new Color(1, .94f, .84f); key.transform.rotation = Quaternion.Euler(44, -32, 0);
        sky = GeneratedSky.Apply(root.transform, false);
        var hash = new ContentId(ShooterBuild.HashFile(ShooterBuild.LockPath));
        var payloads = Shooter.Generation.Environment.PackagedVisualPayloads.FromBuild(Shooter.Generation.Environment.MapPackageBuilder.Build("training-compound", "low", hash));
        presentation = ProductActorPresentation.Create(root.transform, Camera); presentation.BindPackagedVisuals(payloads);
    }

    public void SetFov(float fov)
    {
        Fov = fov; Camera.fieldOfView = fov;
        Shooter.Presentation.Rendering.ViewModelProjection.Apply(Camera, fov, 0f);
    }

    /// <summary>Shows a weapon (its id without "weapons/") held at the hip or aimed, settled.</summary>
    public void Show(string weapon, bool ads)
    {
        var definition = new DefinitionId("weapons/" + weapon);
        var profile = WeaponVisualProfiles.Require(definition);
        byte slot = profile.Family == WeaponVisualFamily.Sidearm ? (byte)1 : profile.Family == WeaponVisualFamily.Melee ? (byte)2
            : profile.Family == WeaponVisualFamily.Throwable ? (byte)3 : (byte)0;
        var id = new EntityId(++entity);
        shown = id;
        lifecycle.State = new Shooter.Game.Contracts.ActorLifecycleState(id, 1, true, 100, default, 0, 0, slot, 7, 35, WeaponAction.Ready, definition);
        snapshot = new Shooter.Game.Contracts.MatchViewSnapshot(1, 10, 10, 53990, Shooter.Game.Contracts.GameMatchPhase.Playing,
            Shooter.Game.Contracts.MatchOutcome.None, Shooter.Game.Contracts.FinishReason.None, 0, 0,
            new[] { new Shooter.Game.Contracts.ParticipantState(new Shooter.Game.Contracts.ParticipantId(1), "Diagnostic", 1, true, id, new Shooter.Game.Contracts.LifeId((uint)entity), true, 0, 0, 0) }, 0);
        Settle(ads, 14);
    }

    /// <summary>Re-poses the shown weapon (after a tuning change) without respawning it.</summary>
    /// <summary>The sight the shown rifle carries (the armory choice in the game); null for the factory sight.</summary>
    public void SetSight(string? sight) =>
        presentation.SightReader = sight == null ? null : (Func<EntityId, DefinitionId>)(_ => new DefinitionId("sights/" + sight));

    /// <summary>Game-like frames: 60 Hz steps.</summary>
    public void SettleRealtime(bool ads, int frames)
    {
        if (snapshot == null) return;
        for (int i = 0; i < frames; i++)
            presentation.Sync(snapshot, lifecycle, null, 0, shown, ads, 1f / 60f, Array.Empty<CombatEvent>(), tick++);
    }

    /// <summary>Starts a 150-tick reload and plays it at 60 Hz up to <paramref name="fraction"/> of its window.</summary>
    public void Reload(float fraction)
    {
        if (snapshot == null) return;
        var state = lifecycle.State;
        var reload = new CombatEvent(new EventId(1, tick, shown, 1), CombatEventKind.ReloadStarted, shown, default, new ActionPayload(state.ActiveWeaponSlot, tick, tick + 150));
        lifecycle.State = new Shooter.Game.Contracts.ActorLifecycleState(shown, 1, true, 100, default, 0, 0, state.ActiveWeaponSlot, 30, 90, WeaponAction.Reloading, state.ActiveWeaponDefinition);
        int frames = (int)(150 * fraction);
        for (int i = 0; i < frames; i++)
            presentation.Sync(snapshot, lifecycle, null, 0, shown, false, 1f / 60f, i == 0 ? new[] { reload } : Array.Empty<CombatEvent>(), tick++);
    }

    /// <summary>Review: every licensed rig bone's furthest move from where it sits on the gun body, over a reload.</summary>
    public string ReloadBoneScan()
    {
        var view = presentation.LicensedView;
        if (view == null || snapshot == null) return "";
        var bones = view.Rig.Root.GetComponentsInChildren<Transform>();
        Vector3 Local(Transform t) => view.WeaponBone.InverseTransformPoint(t.position) * view.WeaponBone.lossyScale.x;
        var start = bones.Select(Local).ToArray();
        var furthest = new float[bones.Length];
        var state = lifecycle.State;
        var reload = new CombatEvent(new EventId(1, tick, shown, 1), CombatEventKind.ReloadStarted, shown, default, new ActionPayload(state.ActiveWeaponSlot, tick, tick + 150));
        lifecycle.State = new Shooter.Game.Contracts.ActorLifecycleState(shown, 1, true, 100, default, 0, 0, state.ActiveWeaponSlot, 30, 90, WeaponAction.Reloading, state.ActiveWeaponDefinition);
        for (int i = 0; i < 150; i++)
        {
            presentation.Sync(snapshot, lifecycle, null, 0, shown, false, 1f / 60f, i == 0 ? new[] { reload } : Array.Empty<CombatEvent>(), tick++);
            for (int b = 0; b < bones.Length; b++) furthest[b] = Mathf.Max(furthest[b], (Local(bones[b]) - start[b]).magnitude);
        }
        return string.Join(" ", Enumerable.Range(0, bones.Length).Where(b => !bones[b].name.StartsWith("DEF-") && !bones[b].name.StartsWith("ORG-"))
            .Select(b => string.Format(CultureInfo.InvariantCulture, "{0}:{1:F3}", bones[b].name, furthest[b])));
    }

    /// <summary>Review: <paramref name="shots"/> accepted shots (one every 24 ticks), then plays the last up to <paramref name="seconds"/>.</summary>
    public void Shoot(int shots, float seconds)
    {
        if (snapshot == null) return;
        for (int s = 0; s < shots; s++)
        {
            var shot = new CombatEvent(new EventId(1, tick, shown, (ushort)(s + 1)), CombatEventKind.ShotAccepted, shown, default,
                new ShotPayload(lifecycle.State.ActiveWeaponDefinition, 1, default, new Float3(0, 0, 1), 1, 1));
            int frames = s == shots - 1 ? Mathf.RoundToInt(seconds * 60f) : 24;
            for (int i = 0; i < frames; i++)
                presentation.Sync(snapshot, lifecycle, null, 0, shown, false, 1f / 60f, i == 0 ? new[] { shot } : Array.Empty<CombatEvent>(), tick++);
        }
    }

    public void Settle(bool ads, int frames = 3)
    {
        if (snapshot == null) return;
        for (int i = 0; i < frames; i++)
            presentation.Sync(snapshot, lifecycle, null, 0, shown, ads, .1f, Array.Empty<CombatEvent>(), tick++);
    }

    /// <summary>ADR-147 review: the licensed view model's muzzle and gun bounds in the camera frame, when one is drawn.</summary>
    public string LicensedProbe()
    {
        var view = presentation.LicensedView;
        if (view == null) return "";
        var muzzle = Camera.transform.InverseTransformPoint(view.MuzzleWorld);
        var text = new StringBuilder(string.Format(CultureInfo.InvariantCulture, " licensedMuzzle=({0:F3},{1:F3},{2:F3})", muzzle.x, muzzle.y, muzzle.z));
        foreach (var r in view.Rig.Renderers)
        {
            var c = Camera.transform.InverseTransformPoint(r.bounds.center);
            text.Append(string.Format(CultureInfo.InvariantCulture, " [{0} c=({1:F2},{2:F2},{3:F2}) size={4:F2}]", r.name, c.x, c.y, c.z, r.bounds.size.magnitude));
        }
        var weapon = Camera.transform.InverseTransformPoint(view.WeaponBone.position);
        text.Append(string.Format(CultureInfo.InvariantCulture, " weaponBone=({0:F2},{1:F2},{2:F2})", weapon.x, weapon.y, weapon.z));
        if (view.MagazineBone != null)
        {
            var mag = Camera.transform.InverseTransformPoint(view.MagazineBone.position);
            text.Append(string.Format(CultureInfo.InvariantCulture, " magazine=({0:F3},{1:F3},{2:F3})", mag.x, mag.y, mag.z));
        }
        return text.ToString();
    }

    public FirstPersonArmsProbe Probe()
    {
        var arms = presentation.FirstPersonArms!;
        var held = Camera.transform.Cast<Transform>().First(t => t.name.StartsWith("Local FP") && t.gameObject.activeSelf);
        Vector3 trig = Camera.transform.InverseTransformPoint(arms.ArmWrist(0)), sup = Camera.transform.InverseTransformPoint(arms.ArmWrist(1));
        var elbow = Camera.transform.InverseTransformPoint(arms.ArmElbow(1));
        return new FirstPersonArmsProbe(arms.ArmWristError[0], arms.ArmWristError[1], trig, sup,
            arms.SupportFingertipGap(held.forward), arms.SupportPalmGap(held.forward), arms.SupportGripRadius,
            arms.ArmElbowDegrees(1), arms.ArmElbowDegrees(0), elbow);
    }

    public void Dispose()
    {
        ProductActorPresentation.ViewTuningOverride = null;
        sky?.Dispose();
        UnityEngine.Object.DestroyImmediate(root);
    }
}

internal readonly struct FirstPersonArmsProbe
{
    public readonly float TriggerError, SupportError, TipGap, PalmGap, Radius, SupportElbow, TriggerElbow;
    public readonly Vector3 SupportElbowAt;
    public readonly Vector3 Trigger, Support;
    public FirstPersonArmsProbe(float triggerError, float supportError, Vector3 trigger, Vector3 support, float tipGap, float palmGap, float radius,
        float supportElbow, float triggerElbow, Vector3 supportElbowAt)
    { TriggerError = triggerError; SupportError = supportError; Trigger = trigger; Support = support; TipGap = tipGap; PalmGap = palmGap; Radius = radius;
      SupportElbow = supportElbow; TriggerElbow = triggerElbow; SupportElbowAt = supportElbowAt; }
    public override string ToString() => string.Format(CultureInfo.InvariantCulture,
        "wristError=({0:F0},{1:F0}) mm trigger=({2:F3},{3:F3},{4:F3}) support=({5:F3},{6:F3},{7:F3}) supportTips={8:F0}mm supportPalm={9:F0}mm radius={10:F0}mm elbows=support {11:F0} trigger {12:F0} deg supportElbowAt=({13:F2},{14:F2},{15:F2})",
        TriggerError * 1000, SupportError * 1000, Trigger.x, Trigger.y, Trigger.z, Support.x, Support.y, Support.z, TipGap * 1000, PalmGap * 1000, Radius * 1000,
        SupportElbow, TriggerElbow, SupportElbowAt.x, SupportElbowAt.y, SupportElbowAt.z);
}

/// <summary>One weapon's editable first-person composition.</summary>
internal sealed class ViewPoseDraft
{
    public string Weapon = "ak47";
    public Vector3 HipBias, HipRotation;
    public FirstPersonSupportWrap Wrap;
    public float Roll, Lean, Slide, Radius, Thumb = FirstPersonViewPose.DefaultSupportThumbOpenDegrees,
        SupportElbow = FirstPersonViewPose.DefaultElbowDegrees, TriggerElbow = FirstPersonViewPose.DefaultElbowDegrees;
    public Vector3 SupportShoulder, SupportPole, TriggerShoulder, TriggerPole;

    public static ViewPoseDraft From(string weapon)
    {
        var profile = WeaponVisualProfiles.Require(new DefinitionId("weapons/" + weapon));
        var pose = profile.ViewPose;
        return new ViewPoseDraft
        {
            Weapon = weapon, HipBias = V(profile.NearFieldHipBias), HipRotation = V(profile.HipRotationDegrees),
            Wrap = pose.SupportWrap, Roll = pose.SupportRollDegrees, Lean = pose.SupportLeanDegrees, Slide = pose.SupportSlideMeters, Radius = pose.SupportRadiusMeters, Thumb = pose.SupportThumbOpenDegrees, SupportElbow = pose.SupportElbowDegrees, TriggerElbow = pose.TriggerElbowDegrees,
            SupportShoulder = V(pose.SupportShoulder), SupportPole = V(pose.SupportElbowPole),
            TriggerShoulder = V(pose.TriggerShoulder), TriggerPole = V(pose.TriggerElbowPole),
        };
    }

    public FirstPersonViewPose Pose => new FirstPersonViewPose(Wrap, Roll, Lean, Slide, Radius, Thumb, SupportElbow, TriggerElbow, F(SupportShoulder), F(SupportPole), F(TriggerShoulder), F(TriggerPole));
    public ProductActorPresentation.ViewTuning Tuning => new ProductActorPresentation.ViewTuning(F(HipBias), F(HipRotation), Pose);

    /// <summary>Applies "key=value" overrides of the sweep format (vectors as x,y,z).</summary>
    public void Apply(string key, string value)
    {
        switch (key)
        {
            case "bias": HipBias = Vec(value); break;
            case "rot": HipRotation = Vec(value); break;
            case "wrap": Wrap = (FirstPersonSupportWrap)Enum.Parse(typeof(FirstPersonSupportWrap), value, false); break;
            case "roll": Roll = Num(value); break;
            case "lean": Lean = Num(value); break;
            case "slide": Slide = Num(value); break;
            case "radius": Radius = Num(value); break;
            case "thumb": Thumb = Num(value); break;
            case "sElbow": SupportElbow = Num(value); break;
            case "tElbow": TriggerElbow = Num(value); break;
            case "sShoulder": SupportShoulder = Vec(value); break;
            case "sPole": SupportPole = Vec(value); break;
            case "tShoulder": TriggerShoulder = Vec(value); break;
            case "tPole": TriggerPole = Vec(value); break;
            default: throw new FormatException("unknown pose key " + key);
        }
    }

    /// <summary>The viewPose JSON for Tools/set_weapon_view_pose.py (only the keys that differ from the defaults).</summary>
    public string PoseJson()
    {
        var d = FirstPersonViewPose.Default;
        var parts = new List<string>();
        if (Wrap != d.SupportWrap) parts.Add("\"supportWrap\":\"" + Wrap + "\"");
        if (!Mathf.Approximately(Roll, d.SupportRollDegrees)) parts.Add("\"supportRollDegrees\":" + Num(Roll));
        if (!Mathf.Approximately(Lean, d.SupportLeanDegrees)) parts.Add("\"supportLeanDegrees\":" + Num(Lean));
        if (!Mathf.Approximately(Slide, d.SupportSlideMeters)) parts.Add("\"supportSlideMeters\":" + Num(Slide));
        if (Radius > 0f) parts.Add("\"supportRadiusMeters\":" + Num(Radius));
        if (!Mathf.Approximately(Thumb, d.SupportThumbOpenDegrees)) parts.Add("\"supportThumbOpenDegrees\":" + Num(Thumb));
        if (!Mathf.Approximately(SupportElbow, d.SupportElbowDegrees)) parts.Add("\"supportElbowDegrees\":" + Num(SupportElbow));
        if (!Mathf.Approximately(TriggerElbow, d.TriggerElbowDegrees)) parts.Add("\"triggerElbowDegrees\":" + Num(TriggerElbow));
        void Vector(string name, Vector3 v, Float3 def) { if ((v - V(def)).sqrMagnitude > 1e-8f) parts.Add("\"" + name + "\":[" + Num(v.x) + "," + Num(v.y) + "," + Num(v.z) + "]"); }
        Vector("supportShoulder", SupportShoulder, d.SupportShoulder);
        Vector("supportElbowPole", SupportPole, d.SupportElbowPole);
        Vector("triggerShoulder", TriggerShoulder, d.TriggerShoulder);
        Vector("triggerElbowPole", TriggerPole, d.TriggerElbowPole);
        return "{" + string.Join(",", parts) + "}";
    }

    public string Triple(Vector3 v) => Num(v.x) + "," + Num(v.y) + "," + Num(v.z);
    private static string Num(float v) => Math.Round(v, 4).ToString("0.####", CultureInfo.InvariantCulture);
    private static float Num(string v) => float.Parse(v, NumberStyles.Float, CultureInfo.InvariantCulture);
    private static Vector3 Vec(string v) { var p = v.Split(','); if (p.Length != 3) throw new FormatException("expected x,y,z: " + v); return new Vector3(Num(p[0]), Num(p[1]), Num(p[2])); }
    private static Vector3 V(Float3 v) => new Vector3(v.X, v.Y, v.Z);
    private static Float3 F(Vector3 v) => new Float3(v.x, v.y, v.z);
}

public static class ShooterViewPoseSweep
{
    private static Vector3 ParseVector(string text)
    {
        var p = text.Split(',');
        float F(string v) => float.Parse(v, NumberStyles.Float, CultureInfo.InvariantCulture);
        return new Vector3(F(p[0]), F(p[1]), F(p[2]));
    }

    /// <summary>
    /// ADR-143 batch pose sweep: -shooterPoseSweep &lt;file&gt; -shooterCaptureRoot &lt;dir&gt;. Each non-comment line is
    /// "name weapon [key=value ...] [views=view,right,under,ads,fov100]"; unspecified keys keep the weapon's current pose.
    /// </summary>
    public static void Capture()
    {
        try
        {
            ShooterBuild.CheckToolchain();
            string output = Path.GetFullPath(ShooterBuild.Argument("-shooterCaptureRoot")); Directory.CreateDirectory(output);
            var lines = File.ReadAllLines(Path.GetFullPath(ShooterBuild.Argument("-shooterPoseSweep")))
                .Select(l => l.Trim()).Where(l => l.Length > 0 && !l.StartsWith("#")).ToArray();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); QualitySettings.SetQualityLevel(0, true);
            using var stage = new ShooterViewPoseStage();
            var log = new StringBuilder();
            foreach (var line in lines)
            {
                var tokens = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
                string name = tokens[0], weapon = tokens[1];
                var draft = ViewPoseDraft.From(weapon);
                string[] views = { "view" };
                bool native = false;
                foreach (var licensed in LicensedViewPack.All) licensed.ResetFraming();
                stage.SetSight(null);
                foreach (var token in tokens.Skip(2))
                {
                    if (token == "native") { native = true; continue; } // the definition's own pose, no override
                    if (token.StartsWith("sight=", StringComparison.Ordinal)) { stage.SetSight(token.Substring(6)); continue; }
                    // ADR-145 licensed view model hip framing.
                    var licensedPack = LicensedViewPack.For(new DefinitionId("weapons/" + weapon));
                    if (licensedPack != null && token.StartsWith("lbias=", StringComparison.Ordinal)) { licensedPack.HipOffset = ParseVector(token.Substring(6)); continue; }
                    if (licensedPack != null && token.StartsWith("lrot=", StringComparison.Ordinal)) { licensedPack.HipEulerDegrees = ParseVector(token.Substring(5)); continue; }
                    if (licensedPack != null && token.StartsWith("lrelief=", StringComparison.Ordinal)) { licensedPack.EyeRelief = float.Parse(token.Substring(8), NumberStyles.Float, CultureInfo.InvariantCulture); continue; }
                    if (licensedPack != null && token.StartsWith("lact=", StringComparison.Ordinal)) { licensedPack.ActionOffset = ParseVector(token.Substring(5)); continue; }
                    if (licensedPack != null && token.StartsWith("lsupport=", StringComparison.Ordinal)) { licensedPack.SupportOffsetAtAds = ParseVector(token.Substring(9)); continue; }
                    // ADR-150: the iron sight line and the rail (weapon bone frame, metres).
                    if (licensedPack != null && token.StartsWith("lrear=", StringComparison.Ordinal)) { licensedPack.SightRear = ParseVector(token.Substring(6)); continue; }
                    if (licensedPack != null && token.StartsWith("lfront=", StringComparison.Ordinal)) { licensedPack.SightFront = ParseVector(token.Substring(7)); continue; }
                    if (licensedPack != null && token.StartsWith("lrail=", StringComparison.Ordinal)) { licensedPack.Rail = ParseVector(token.Substring(6)); continue; }
                    if (licensedPack != null && token.StartsWith("vfov=", StringComparison.Ordinal)) { licensedPack.ViewModelFieldOfView = float.Parse(token.Substring(5), NumberStyles.Float, CultureInfo.InvariantCulture); continue; }
                    int eq = token.IndexOf('=');
                    if (eq <= 0) throw new FormatException("expected key=value: " + token);
                    string key = token.Substring(0, eq), value = token.Substring(eq + 1);
                    if (key == "views") views = value.Split(',');
                    else draft.Apply(key, value);
                }
                var tuning = draft.Tuning;
                var id = new DefinitionId("weapons/" + weapon);
                ProductActorPresentation.ViewTuningOverride = native ? null : d => d.Equals(id) ? tuning : (ProductActorPresentation.ViewTuning?)null;
                stage.SetFov(80f);
                stage.Show(weapon, false);
                string probe = stage.Probe().ToString() + stage.LicensedProbe();
                foreach (var view in views)
                {
                    string path = Path.Combine(output, name + "-" + view + ".png");
                    switch (view)
                    {
                        case "view": ShooterFeatureBuild.RenderHandPose(stage.Camera, path); break;
                        case "right": ShooterFeatureBuild.RenderHandPose(stage.Camera, path, new Vector3(.75f, -.15f, .45f)); break;
                        case "under": ShooterFeatureBuild.RenderHandPose(stage.Camera, path, new Vector3(-.3f, -.45f, .5f), new Vector3(.05f, -.12f, .45f)); break;
                        case "grip": ShooterFeatureBuild.RenderHandPose(stage.Camera, path, new Vector3(.42f, -.2f, .32f), new Vector3(.06f, -.2f, .34f)); break;
                        case "fov100": stage.SetFov(100f); stage.Settle(false); ShooterFeatureBuild.RenderHandPose(stage.Camera, path); stage.SetFov(80f); stage.Settle(false); break;
                        case "ads": stage.Settle(true, 12); ShooterFeatureBuild.RenderHandPose(stage.Camera, path); stage.Settle(false, 12); break;
                        case "adsrt": stage.SettleRealtime(true, 60); ShooterFeatureBuild.RenderHandPose(stage.Camera, path); stage.SettleRealtime(false, 60); break;
                        case "bonescan": Debug.Log("SHOOTER_RELOAD_BONES " + name + " " + stage.ReloadBoneScan()); stage.Show(weapon, false); break;
                        case "cut1a": stage.Shoot(1, .2f); ShooterFeatureBuild.RenderHandPose(stage.Camera, path); stage.Show(weapon, false); break;
                        case "cut1b": stage.Shoot(1, .35f); ShooterFeatureBuild.RenderHandPose(stage.Camera, path); stage.Show(weapon, false); break;
                        case "cut2a": stage.Shoot(2, .2f); ShooterFeatureBuild.RenderHandPose(stage.Camera, path); stage.Show(weapon, false); break;
                        case "cut2b": stage.Shoot(2, .35f); ShooterFeatureBuild.RenderHandPose(stage.Camera, path); stage.Show(weapon, false); break;
                        case "reload30": stage.Reload(.3f); ShooterFeatureBuild.RenderHandPose(stage.Camera, path); stage.Show(weapon, false); break;
                        case "reload60": stage.Reload(.6f); ShooterFeatureBuild.RenderHandPose(stage.Camera, path); stage.Show(weapon, false); break;
                        case "adsright": stage.Settle(true, 12); ShooterFeatureBuild.RenderHandPose(stage.Camera, path, new Vector3(.75f, -.15f, .45f), new Vector3(0f, -.08f, .25f)); stage.Settle(false, 12); break;
                        case "adsleft": stage.Settle(true, 12); ShooterFeatureBuild.RenderHandPose(stage.Camera, path, new Vector3(-.75f, .05f, .2f), new Vector3(0f, -.05f, .15f)); stage.Settle(false, 12); break;
                        default: throw new FormatException("unknown view " + view);
                    }
                }
                Debug.Log("SHOOTER_POSE_SWEEP " + name + " " + probe);
                log.AppendLine(name + " " + line.Substring(line.IndexOf(weapon, StringComparison.Ordinal)) + " | " + probe);
            }
            File.WriteAllText(Path.Combine(output, "sweep.txt"), log.ToString());
            foreach (var licensed in LicensedViewPack.All) licensed.ResetFraming();
            Debug.Log("SHOOTER_POSE_SWEEP_DONE variants=" + lines.Length);
        }
        catch (Exception error) { Debug.LogError("SHOOTER_FAILURE: " + error); EditorApplication.Exit(1); }
    }
}

/// <summary>ADR-143 live first-person pose editor (Shooter > View Pose Editor).</summary>
public sealed class ShooterViewPoseWindow : EditorWindow
{
    private static readonly string[] Weapons = { "ak47", "ak102", "m4a1", "m16", "mk16", "mk14", "m870", "m24", "mtac338", "g17", "golden-eagle" };
    private ShooterViewPoseStage? stage;
    private ViewPoseDraft draft = ViewPoseDraft.From("ak47");
    private RenderTexture? target;
    private int weaponIndex;
    private bool ads, wide;
    private string status = "";
    private Vector2 scroll;

    [MenuItem("Shooter/View Pose Editor")]
    public static void Open() => GetWindow<ShooterViewPoseWindow>("View Pose");

    private void OnDisable()
    {
        stage?.Dispose(); stage = null;
        if (target != null) { target.Release(); DestroyImmediate(target); target = null; }
    }

    private void OnGUI()
    {
        if (stage == null)
        {
            EditorGUILayout.HelpBox("The editor opens a new empty scene and stages the first-person view of one weapon (the CaptureHandling setup). Changes apply live; Save writes the weapon definition and regenerates the catalogs.", MessageType.Info);
            if (GUILayout.Button("Start") && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                stage = new ShooterViewPoseStage();
                Load(Weapons[weaponIndex]);
            }
            return;
        }
        EditorGUILayout.BeginHorizontal();
        scroll = EditorGUILayout.BeginScrollView(scroll, GUILayout.Width(340));
        EditorGUI.BeginChangeCheck();
        int pick = EditorGUILayout.Popup("Weapon", weaponIndex, Weapons);
        if (pick != weaponIndex) { weaponIndex = pick; Load(Weapons[pick]); }
        ads = EditorGUILayout.Toggle("Aim (ADS)", ads);
        wide = EditorGUILayout.Toggle("FOV 100", wide);
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Weapon at the hip (camera local)", EditorStyles.boldLabel);
        draft.HipBias = EditorGUILayout.Vector3Field("Offset (m)", draft.HipBias);
        draft.HipRotation.x = EditorGUILayout.Slider("Pitch", draft.HipRotation.x, -30, 30);
        draft.HipRotation.y = EditorGUILayout.Slider("Yaw", draft.HipRotation.y, -30, 30);
        draft.HipRotation.z = EditorGUILayout.Slider("Cant (roll)", draft.HipRotation.z, -40, 40);
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Support hand", EditorStyles.boldLabel);
        draft.Wrap = (FirstPersonSupportWrap)EditorGUILayout.EnumPopup("Wrap", draft.Wrap);
        draft.Roll = EditorGUILayout.Slider("Roll around bore", draft.Roll, -180, 180);
        draft.Lean = EditorGUILayout.Slider("Finger lean", draft.Lean, -80, 80);
        draft.Slide = EditorGUILayout.Slider("Slide along bore (m)", draft.Slide, -.3f, .3f);
        draft.Radius = EditorGUILayout.Slider("Handguard radius (0 = measured)", draft.Radius, 0f, .08f);
        draft.Thumb = EditorGUILayout.Slider("Thumb opening", draft.Thumb, -45f, 180f);
        draft.SupportElbow = EditorGUILayout.Slider("Support elbow max (deg)", draft.SupportElbow, 60f, 175f);
        draft.TriggerElbow = EditorGUILayout.Slider("Trigger elbow max (deg)", draft.TriggerElbow, 60f, 175f);
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Arms (camera local, m)", EditorStyles.boldLabel);
        draft.SupportShoulder = EditorGUILayout.Vector3Field("Support shoulder", draft.SupportShoulder);
        draft.SupportPole = EditorGUILayout.Vector3Field("Support elbow pole", draft.SupportPole);
        draft.TriggerShoulder = EditorGUILayout.Vector3Field("Trigger shoulder", draft.TriggerShoulder);
        draft.TriggerPole = EditorGUILayout.Vector3Field("Trigger elbow pole", draft.TriggerPole);
        var pack = LicensedViewPack.For(new DefinitionId("weapons/" + draft.Weapon));
        if (pack != null) LicensedPackFields(pack);
        bool changed = EditorGUI.EndChangeCheck();
        EditorGUILayout.Space();
        if (GUILayout.Button("Revert to saved")) { pack?.ResetFraming(); Load(draft.Weapon); changed = true; }
        if (GUILayout.Button("Save to weapon definition")) Save();
        if (pack != null && GUILayout.Button("Save licensed pack to weapon definition")) SaveLicensed(pack);
        if (GUILayout.Button("Copy sweep line")) EditorGUIUtility.systemCopyBuffer = SweepLine();
        EditorGUILayout.HelpBox(status, MessageType.None);
        EditorGUILayout.EndScrollView();
        if (changed) Refresh();
        var rect = GUILayoutUtility.GetRect(320, 180, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
        float h = rect.width * 9f / 16f; if (h > rect.height) { rect.width = rect.height * 16f / 9f; } else rect.height = h;
        if (target != null) GUI.DrawTexture(rect, target, ScaleMode.ScaleToFit, false);
        if (pack != null && ads)
        {
            // ADR-150 sight picker: the view axis. Aimed, the rear and front sight (or the mounted sight's eye line) sit on it.
            var centre = rect.center;
            EditorGUI.DrawRect(new Rect(centre.x - 12f, centre.y, 24f, 1f), new Color(0f, 1f, .4f, .8f));
            EditorGUI.DrawRect(new Rect(centre.x, centre.y - 12f, 1f, 24f), new Color(0f, 1f, .4f, .8f));
        }
        EditorGUILayout.EndHorizontal();
    }

    /// <summary>ADR-150: the licensed pack's framing, iron sight line and rail (weapon bone frame, metres), edited live.</summary>
    private static void LicensedPackFields(LicensedViewPack pack)
    {
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Licensed pack (" + pack.Resource + ")", EditorStyles.boldLabel);
        pack.HipOffset = EditorGUILayout.Vector3Field("Hip offset (m)", pack.HipOffset);
        pack.HipEulerDegrees = EditorGUILayout.Vector3Field("Hip rotation (deg)", pack.HipEulerDegrees);
        pack.ViewModelFieldOfView = EditorGUILayout.Slider("Model FOV", pack.ViewModelFieldOfView, 20f, 100f);
        pack.ActionOffset = EditorGUILayout.Vector3Field("Reload/equip offset (m)", pack.ActionOffset);
        pack.SupportOffsetAtAds = EditorGUILayout.Vector3Field("Support arm at ADS (m, view)", pack.SupportOffsetAtAds);
        if (!pack.Aims) return;
        EditorGUILayout.LabelField("Sight line (weapon bone frame, m)", EditorStyles.miniBoldLabel);
        pack.SightRear = EditorGUILayout.Vector3Field("Rear sight", pack.SightRear);
        pack.SightFront = EditorGUILayout.Vector3Field("Front sight", pack.SightFront);
        pack.EyeRelief = EditorGUILayout.Slider("Eye relief (m)", pack.EyeRelief, .02f, .6f);
        if (pack.Rail is Vector3 rail) pack.Rail = EditorGUILayout.Vector3Field("Rail (mounted sights)", rail);
    }

    /// <summary>The aimed sight line's angle off the view axis (degrees) and the rear point's depth, for the status line.</summary>
    private string SightReadout()
    {
        var view = stage?.LicensedView;
        if (view == null || !view.Pack.Aims || !ads) return "";
        var cam = stage!.Camera.transform;
        var rear = cam.InverseTransformPoint(view.WeaponBone.TransformPoint(view.AimRearLocal));
        var front = cam.InverseTransformPoint(view.WeaponBone.TransformPoint(view.AimRearLocal + view.AimDirectionLocal));
        float Off(Vector3 p) => Mathf.Atan2(new Vector2(p.x, p.y).magnitude, p.z) * Mathf.Rad2Deg;
        return string.Format(CultureInfo.InvariantCulture, "\nsight: rear {0:F2} deg off axis at {1:F3} m, front {2:F2} deg at {3:F3} m",
            Off(rear), rear.z, Off(front), front.z);
    }

    private static string Json(Vector3 v) => string.Format(CultureInfo.InvariantCulture, "[{0:0.####},{1:0.####},{2:0.####}]", v.x, v.y, v.z);
    private static string Json(float f) => f.ToString("0.####", CultureInfo.InvariantCulture);

    private void SaveLicensed(LicensedViewPack pack)
    {
        var json = new StringBuilder("{\"framing\":{\"hipOffset\":" + Json(pack.HipOffset) + ",\"hipEulerDegrees\":" + Json(pack.HipEulerDegrees)
            + ",\"modelFovDegrees\":" + Json(pack.ViewModelFieldOfView));
        if (pack.ActionOffset != Vector3.zero || pack.Definition.ActionOffset.LengthSquared > 0) json.Append(",\"actionOffset\":" + Json(pack.ActionOffset));
        if (pack.SupportOffsetAtAds != Vector3.zero || pack.Definition.SupportOffsetAtAds.LengthSquared > 0) json.Append(",\"supportOffsetAtAds\":" + Json(pack.SupportOffsetAtAds));
        json.Append('}');
        if (pack.Aims)
            json.Append(",\"sight\":{\"rear\":" + Json(pack.SightRear) + ",\"front\":" + Json(pack.SightFront) + ",\"eyeReliefMeters\":" + Json(pack.EyeRelief) + "}");
        if (pack.Rail is Vector3 rail) json.Append(",\"rail\":" + Json(rail));
        json.Append('}');
        RunSetter(new[] { "Tools/set_weapon_view_pose.py", draft.Weapon, "--licensed", json.ToString() });
    }

    private void Load(string weapon)
    {
        draft = ViewPoseDraft.From(weapon);
        stage!.Show(weapon, ads);
        Refresh();
    }

    private void Refresh()
    {
        if (stage == null) return;
        var tuning = draft.Tuning;
        var id = new DefinitionId("weapons/" + draft.Weapon);
        ProductActorPresentation.ViewTuningOverride = d => d.Equals(id) ? tuning : (ProductActorPresentation.ViewTuning?)null;
        stage.SetFov(wide ? 100f : 80f);
        stage.LicensedView?.RetuneSight();
        stage.Settle(ads, 6);
        status = stage.Probe().ToString() + SightReadout();
        if (target == null) { target = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); target.Create(); }
        ShooterFeatureBuild.RenderHandPoseInto(stage.Camera, target);
        Repaint();
    }

    private string SweepLine() =>
        "candidate " + draft.Weapon + " bias=" + draft.Triple(draft.HipBias) + " rot=" + draft.Triple(draft.HipRotation)
        + " wrap=" + draft.Wrap + " roll=" + draft.Roll.ToString("0.##", CultureInfo.InvariantCulture)
        + " lean=" + draft.Lean.ToString("0.##", CultureInfo.InvariantCulture) + " slide=" + draft.Slide.ToString("0.###", CultureInfo.InvariantCulture)
        + " radius=" + draft.Radius.ToString("0.###", CultureInfo.InvariantCulture) + " thumb=" + draft.Thumb.ToString("0.#", CultureInfo.InvariantCulture)
        + " sShoulder=" + draft.Triple(draft.SupportShoulder) + " sPole=" + draft.Triple(draft.SupportPole)
        + " tShoulder=" + draft.Triple(draft.TriggerShoulder) + " tPole=" + draft.Triple(draft.TriggerPole);

    private void Save() => RunSetter(new[] { "Tools/set_weapon_view_pose.py", draft.Weapon, "--hip-bias", draft.Triple(draft.HipBias),
        "--hip-rotation", draft.Triple(draft.HipRotation), "--pose", draft.PoseJson() });

    private void RunSetter(string[] arguments)
    {
        string repo = Path.GetFullPath(Path.Combine(Application.dataPath, "../.."));
        string args = string.Join(" ", arguments.Select(Quote));
        var start = new System.Diagnostics.ProcessStartInfo("python", args)
        {
            WorkingDirectory = repo, UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true,
        };
        using var process = System.Diagnostics.Process.Start(start)!;
        string text = process.StandardOutput.ReadToEnd() + process.StandardError.ReadToEnd();
        process.WaitForExit();
        status = (process.ExitCode == 0 ? "Saved. " : "Save failed. ") + text.Trim();
        if (process.ExitCode == 0) AssetDatabase.Refresh();
    }

    // Windows command-line quoting for one argument (no trailing backslashes occur in these values).
    private static string Quote(string arg) => "\"" + arg.Replace("\"", "\\\"") + "\"";
}

/// <summary>
/// ADR-145 review: renders every clip of a licensed first-person weapon pack from the pack's own camera bone, at five
/// points through each clip, plus a side view (-shooterCaptureRoot &lt;dir&gt;). The pack is drawn as imported (gun only,
/// MapSurface materials), before any integration with the game's view model.
/// </summary>
public static class ShooterWeaponArtCapture
{
    public static void Capture()
    {
        try
        {
            ShooterBuild.CheckToolchain();
            string output = Path.GetFullPath(ShooterBuild.Argument("-shooterCaptureRoot")); Directory.CreateDirectory(output);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); QualitySettings.SetQualityLevel(0, true);
            var stage = new GameObject("Weapon art review");
            GeneratedSky? sky = null;
            var owned = new List<UnityEngine.Object>();
            try
            {
                var key = new GameObject("Sun").AddComponent<Light>(); key.transform.SetParent(stage.transform, false);
                key.type = LightType.Directional; key.intensity = 1.5f; key.color = new Color(1, .94f, .84f); key.transform.rotation = Quaternion.Euler(44, -32, 0);
                sky = GeneratedSky.Apply(stage.transform, false);
                string only = ShooterBuild.Argument("-shooterWeaponPack");
                var pack = LicensedViewPack.All.First(p => p.Weapon.ToString().EndsWith("/" + only, StringComparison.Ordinal));
                var rig = LicensedWeaponRig.Load(pack.Resource, pack.Model, stage.transform, owned.Add, pack.Slots, pack.CameraBone, pack.ClipFolder);
                foreach (var r in rig.Renderers)
                    if (r is SkinnedMeshRenderer s) s.SetShaderUserValue(0x8000FFFFu); else if (r is MeshRenderer m) m.SetShaderUserValue(0x8000FFFFu);
                var camera = new GameObject("Pack camera").AddComponent<Camera>(); camera.transform.SetParent(stage.transform, false);
                camera.fieldOfView = 80f; camera.nearClipPlane = .03f; camera.farClipPlane = 20f;
                camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.16f, .20f, .25f);
                var log = new StringBuilder();
                log.AppendLine("bones camera=" + (rig.CameraBone != null) + " clips=" + string.Join(",", rig.Clips.Keys.OrderBy(k => k)));
                if (rig.CameraBone != null)
                {
                    rig.Sample(pack.ClipFor(LicensedClipRole.Idle), 0f);
                    var cb = rig.CameraBone!; var wb = rig.Bone(pack.WeaponBone) ?? rig.Root.transform;
                    var bounds = rig.Renderers[0].bounds;
                    log.AppendLine(string.Format(CultureInfo.InvariantCulture, "camera pos={0} fwd={1} up={2} right={3} lossy={4} | weapon pos={5} | gun bounds c={6} size={7} | rootScale={8}",
                        cb.position.ToString("F3"), cb.forward.ToString("F2"), cb.up.ToString("F2"), cb.right.ToString("F2"), cb.lossyScale.ToString("F3"),
                        wb.position.ToString("F3"), bounds.center.ToString("F3"), bounds.size.ToString("F3"), rig.Root.transform.lossyScale.ToString("F3")));
                }
                // The pack's character faces +Z: the camera bone's view, in its own frame, measured once at rest.
                rig.Sample(pack.ClipFor(LicensedClipRole.Idle), 0f);
                var restBone = rig.CameraBone ?? rig.Root.transform;
                Vector3 viewLocal = Quaternion.Inverse(restBone.rotation) * rig.Root.transform.forward, upLocal = Quaternion.Inverse(restBone.rotation) * rig.Root.transform.up;
                foreach (var pair in rig.Clips.OrderBy(p => p.Key, StringComparer.Ordinal))
                {
                    var clip = pair.Value;
                    log.AppendLine(string.Format(CultureInfo.InvariantCulture, "{0} length={1:F2}s fps={2} loop={3}", clip.name, clip.length, clip.frameRate, clip.isLooping));
                    // Short clips in five steps; a long single take (the knife pack) every 0.25 s.
                    int steps = Mathf.Clamp(Mathf.CeilToInt(clip.length / .25f), 5, 40);
                    for (int k = 0; k < steps; k++)
                    {
                        float t = clip.length * k / steps;
                        rig.Sample(pair.Key, t);
                        var bone = rig.CameraBone ?? rig.Root.transform;
                        camera.transform.SetPositionAndRotation(bone.position, Quaternion.LookRotation(bone.rotation * viewLocal, bone.rotation * upLocal));
                        ShooterFeatureBuild.Render(camera, Path.Combine(output, $"{pair.Key}-{k}.png"));
                    }
                    // Motion trace (camera-bone frame, every clip frame): the weapon bone and both wrists, for splitting long takes.
                    var traced = new[] { rig.Bone(pack.WeaponBone), rig.Bone(pack.ArmBones("R").Hand), rig.Bone(pack.ArmBones("L").Hand) };
                    int frames = Mathf.RoundToInt(clip.length * clip.frameRate);
                    for (int f = 0; f <= frames; f++)
                    {
                        rig.Sample(pair.Key, f / clip.frameRate);
                        var eye = rig.CameraBone ?? rig.Root.transform;
                        log.Append("trace ").Append(pair.Key).Append(' ').Append(f.ToString(CultureInfo.InvariantCulture));
                        foreach (var tb in traced)
                        {
                            if (tb == null) { log.Append(" -"); continue; }
                            var q = eye.InverseTransformPoint(tb.position); var fw = eye.InverseTransformDirection(tb.forward);
                            log.Append(string.Format(CultureInfo.InvariantCulture, " ({0:F3},{1:F3},{2:F3}|{3:F2},{4:F2},{5:F2})", q.x, q.y, q.z, fw.x, fw.y, fw.z));
                        }
                        log.AppendLine();
                    }
                    rig.Sample(pair.Key, 0f);
                    var cameraBone = rig.CameraBone ?? rig.Root.transform;
                    var weapon = rig.Bone(pack.WeaponBone) ?? rig.Root.transform;
                    var side = rig.Root.transform;
                    camera.transform.position = cameraBone.position + side.right * .7f - side.up * .1f + side.forward * .2f;
                    camera.transform.LookAt(weapon.position, side.up);
                    ShooterFeatureBuild.Render(camera, Path.Combine(output, $"{pair.Key}-side.png"));
                }
                rig.Sample(pack.ClipFor(LicensedClipRole.Idle), 0f);
                foreach (var t in rig.Root.GetComponentsInChildren<Transform>())
                {
                    var p = rig.Root.transform.InverseTransformPoint(t.position);
                    log.AppendLine(string.Format(CultureInfo.InvariantCulture, "bone {0} parent={1} pos=({2:F3},{3:F3},{4:F3}) fwd={5} up={6}",
                        t.name, t.parent != null ? t.parent.name : "-", p.x, p.y, p.z, t.forward.ToString("F2"), t.up.ToString("F2")));
                }
                File.WriteAllText(Path.Combine(output, "clips.txt"), log.ToString());
                Debug.Log("SHOOTER_WEAPON_ART " + log.ToString().Replace("\n", " | "));
            }
            finally
            {
                sky?.Dispose();
                foreach (var o in owned) if (o != null) UnityEngine.Object.DestroyImmediate(o);
                UnityEngine.Object.DestroyImmediate(stage);
            }
        }
        catch (Exception error) { Debug.LogError("SHOOTER_FAILURE: " + error); EditorApplication.Exit(1); }
    }
}

/// <summary>
/// ADR-150 sight survey: for every aiming licensed pack, the gun's vertices in the weapon bone's frame (metres, bone
/// rotation, no scale) and the aimed eye in the same frame, written as CSV under -shooterCaptureRoot. The authored
/// sight points (rear notch or aperture, front post tip) and the optic rail are read off these surveys.
/// </summary>
public static class ShooterLicensedSightSurvey
{
    public static void Dump()
    {
        try
        {
            ShooterBuild.CheckToolchain();
            string output = Path.GetFullPath(ShooterBuild.Argument("-shooterCaptureRoot")); Directory.CreateDirectory(output);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); QualitySettings.SetQualityLevel(0, true);
            using var stage = new ShooterViewPoseStage();
            foreach (var pack in LicensedViewPack.All.Where(p => p.Aims))
            {
                string weapon = pack.Weapon.ToString().Substring("weapons/".Length);
                stage.Show(weapon, true);
                var view = stage.LicensedView ?? throw new InvalidOperationException("no licensed view for " + weapon);
                var bone = view.WeaponBone;
                Vector3 Local(Vector3 world) => Quaternion.Inverse(bone.rotation) * (world - bone.position);
                var text = new StringBuilder("renderer,x,y,z\n");
                foreach (var r in view.Rig.Renderers)
                {
                    Vector3[] vertices;
                    if (r is SkinnedMeshRenderer skinned)
                    {
                        var baked = new Mesh(); skinned.BakeMesh(baked, false);
                        vertices = baked.vertices.Select(v => r.transform.position + r.transform.rotation * v).ToArray();
                        UnityEngine.Object.DestroyImmediate(baked);
                    }
                    else vertices = r.GetComponent<MeshFilter>().sharedMesh.vertices.Select(r.transform.TransformPoint).ToArray();
                    foreach (var v in vertices.Select(Local))
                        text.Append(string.Format(CultureInfo.InvariantCulture, "{0},{1:F5},{2:F5},{3:F5}\n", r.name, v.x, v.y, v.z));
                }
                File.WriteAllText(Path.Combine(output, weapon + "-vertices.csv"), text.ToString());
                var eye = Local(stage.Camera.transform.position);
                var forward = Quaternion.Inverse(bone.rotation) * stage.Camera.transform.forward;
                var up = Quaternion.Inverse(bone.rotation) * stage.Camera.transform.up;
                var muzzle = Local(view.MuzzleWorld);
                // The aimed sight line in the camera's frame: rear and front should sit on the view axis.
                var rear = stage.Camera.transform.InverseTransformPoint(bone.TransformPoint(view.AimRearLocal));
                var front = stage.Camera.transform.InverseTransformPoint(bone.TransformPoint(view.AimRearLocal + view.AimDirectionLocal));
                string line = string.Format(CultureInfo.InvariantCulture,
                    "{0} eye=({1:F4},{2:F4},{3:F4}) forward=({4:F4},{5:F4},{6:F4}) up=({7:F4},{8:F4},{9:F4}) muzzle=({10:F4},{11:F4},{12:F4}) boneScale={13:F4} rearCam=({14:F4},{15:F4},{16:F4}) frontCam=({17:F4},{18:F4},{19:F4})",
                    weapon, eye.x, eye.y, eye.z, forward.x, forward.y, forward.z, up.x, up.y, up.z, muzzle.x, muzzle.y, muzzle.z, bone.lossyScale.x,
                    rear.x, rear.y, rear.z, front.x, front.y, front.z);
                File.AppendAllText(Path.Combine(output, "survey.txt"), line + "\n");
                ShooterFeatureBuild.RenderHandPose(stage.Camera, Path.Combine(output, weapon + "-ads.png"));
                Debug.Log("SHOOTER_SIGHT_SURVEY " + line);
            }
        }
        catch (Exception error) { Debug.LogError("SHOOTER_FAILURE: " + error); EditorApplication.Exit(1); }
    }
}
