using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using Shooter.Content;
using Shooter.Contracts;
using Shooter.Generation;
using Shooter.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Debug = UnityEngine.Debug;
using EntityId = Shooter.Contracts.EntityId;

public static class ShooterFeatureBuild
{
    internal sealed class HandCaptureLifecycle : Shooter.Game.Contracts.IActorLifecycle, Shooter.Game.Session.IActorStateReader
    {
        public Shooter.Game.Contracts.ActorLifecycleState State;
        public int ActiveActorCount=>1;
        public EntityId SpawnLife(Shooter.Game.Contracts.ParticipantId p,Shooter.Game.Contracts.LifeId l,Float3 f,float y,byte t)=>default;
        public void DespawnLife(EntityId e) { }
        public void ResetLife(EntityId e,Float3 f,float y) { }
        public bool TryGetActorState(EntityId e,out Shooter.Game.Contracts.ActorLifecycleState state) { state=State;return e.Equals(State.EntityId); }
    }
    public static void CaptureHandling() => Guard(() =>
    {
        ShooterBuild.CheckToolchain();
        string output=Path.GetFullPath(ShooterBuild.Argument("-shooterCaptureRoot")); RequireArtifacts(output); Directory.CreateDirectory(output);
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single); QualitySettings.SetQualityLevel(0,true);
        var root=new GameObject("Handling source diagnostic");
        GeneratedSky sky=null;
        try
        {
            var camera=new GameObject("Diagnostic camera").AddComponent<Camera>(); camera.transform.SetParent(root.transform,false);
            // The product camera: default hip FOV 80 (vertical), near plane 0.05 (ProductSessionView).
            camera.fieldOfView=80; camera.nearClipPlane=.05f; camera.farClipPlane=10;
            Shooter.Presentation.Rendering.ViewModelProjection.Apply(camera,80f,0f); // ADR-142: the product's view-model projection
            camera.clearFlags=CameraClearFlags.SolidColor; camera.backgroundColor=new Color(.16f,.20f,.25f);
            var key=new GameObject("Diagnostic sun").AddComponent<Light>(); key.transform.SetParent(root.transform,false);
            key.type=LightType.Directional;key.intensity=1.5f;key.color=new Color(1,.94f,.84f);key.transform.rotation=Quaternion.Euler(44,-32,0);
            sky=GeneratedSky.Apply(root.transform,false);
            var hash=new ContentId(ShooterBuild.HashFile(ShooterBuild.LockPath));
            var payloads=Shooter.Generation.Environment.PackagedVisualPayloads.FromBuild(Shooter.Generation.Environment.MapPackageBuilder.Build("training-compound","low",hash));
            var presentation=Shooter.Presentation.Rig.ProductActorPresentation.Create(root.transform,camera); presentation.BindPackagedVisuals(payloads);
            var lifecycle=new HandCaptureLifecycle();
            for(byte slot=0;slot<4;slot++)
            {
                var id=new EntityId((ulong)slot+1);
                lifecycle.State=new Shooter.Game.Contracts.ActorLifecycleState(id,1,true,100,default,0,0,slot,30,90);
                var snapshot=new Shooter.Game.Contracts.MatchViewSnapshot(1,10,10,53990,Shooter.Game.Contracts.GameMatchPhase.Playing,
                    Shooter.Game.Contracts.MatchOutcome.None,Shooter.Game.Contracts.FinishReason.None,0,0,
                    new[]{new Shooter.Game.Contracts.ParticipantState(new Shooter.Game.Contracts.ParticipantId(1),"Diagnostic",1,true,id,new Shooter.Game.Contracts.LifeId((uint)slot+1),true,0,0,0)},0);
                presentation.Sync(snapshot,lifecycle,null,0,id,true,0,Array.Empty<CombatEvent>(),10);
                string name=new[]{"rifle","pistol","knife","grenade"}[slot];
                RenderHandPose(camera,Path.Combine(output,name+"-ready.png"));
                // ADR-129 review: the same pose from beside and below the view, to judge arm placement and grips.
                RenderHandPose(camera,Path.Combine(output,name+"-ready-side.png"),new Vector3(-.75f,-.05f,.45f));
                RenderHandPose(camera,Path.Combine(output,name+"-ready-right.png"),new Vector3(.75f,-.15f,.45f));
                if(slot<2)RenderHandPose(camera,Path.Combine(output,name+"-grip.png"),new Vector3(.42f,-.2f,.32f),new Vector3(.06f,-.2f,.34f));
                if(slot>=2)
                {
                    // ADR-111: one-handed knife/grenade rest after the aim blend and idle layers settle (no aim held).
                    for(int settle=0;settle<8;settle++) presentation.Sync(snapshot,lifecycle,null,0,id,false,.1f,Array.Empty<CombatEvent>(),(uint)(11+settle));
                    RenderHandPose(camera,Path.Combine(output,name+"-hold.png"));
                }
                if(slot<2)
                {
                    var reload=new CombatEvent(new EventId(1,10,id,1),CombatEventKind.ReloadStarted,id,default,new ActionPayload(slot,10,110));
                    presentation.Sync(snapshot,lifecycle,null,0,id,true,0,new[]{reload},24); RenderHandPose(camera,Path.Combine(output,name+"-reach.png"));
                    presentation.Sync(snapshot,lifecycle,null,0,id,true,0,Array.Empty<CombatEvent>(),52); RenderHandPose(camera,Path.Combine(output,name+"-extract.png"));
                    presentation.Sync(snapshot,lifecycle,null,0,id,true,0,Array.Empty<CombatEvent>(),86); RenderHandPose(camera,Path.Combine(output,name+"-seat.png"));
                    presentation.Sync(snapshot,lifecycle,null,0,id,true,0,Array.Empty<CombatEvent>(),110);
                    // ADR-099 empty reload: the fresh magazine on its way up, then the bolt-catch press / slide release.
                    lifecycle.State=new Shooter.Game.Contracts.ActorLifecycleState(id,1,true,100,default,0,0,slot,0,90);
                    var empty=new CombatEvent(new EventId(1,120,id,2),CombatEventKind.ReloadStarted,id,default,new ActionPayload(slot,120,220));
                    presentation.Sync(snapshot,lifecycle,null,0,id,true,0,new[]{empty},176); RenderHandPose(camera,Path.Combine(output,name+"-fresh.png"));
                    presentation.Sync(snapshot,lifecycle,null,0,id,true,0,Array.Empty<CombatEvent>(),199); RenderHandPose(camera,Path.Combine(output,name+"-release.png"));
                    presentation.Sync(snapshot,lifecycle,null,0,id,true,0,Array.Empty<CombatEvent>(),220);
                    // Sprint carry (FirstPersonLocomotionPose), settled, from the view and from the right.
                    lifecycle.State=new Shooter.Game.Contracts.ActorLifecycleState(id,1,true,100,default,0,0,slot,30,90);
                    Func<EntityId,Shooter.Game.Session.LocalMovementView?> sprinting=_=>new Shooter.Game.Session.LocalMovementView(Stance.Standing,1.6f,false,1f,6f,2f,true);
                    for(int step=0;step<12;step++) presentation.Sync(snapshot,lifecycle,null,0,id,false,.05f,Array.Empty<CombatEvent>(),(uint)(260+step),sprinting);
                    RenderHandPose(camera,Path.Combine(output,name+"-sprint.png"));
                    RenderHandPose(camera,Path.Combine(output,name+"-sprint-right.png"),new Vector3(.75f,-.15f,.45f));
                    for(int step=0;step<12;step++) presentation.Sync(snapshot,lifecycle,null,0,id,false,.05f,Array.Empty<CombatEvent>(),(uint)(280+step));
                }
                else if(slot==2)
                {
                    var swing=new CombatEvent(new EventId(1,20,id,1),CombatEventKind.ShotAccepted,id,default,
                        new ShotPayload(new DefinitionId("weapons/knife"),1,default,new Float3(0,0,1),1,1));
                    presentation.Sync(snapshot,lifecycle,null,0,id,false,0,new[]{swing},20);
                    presentation.Sync(snapshot,lifecycle,null,0,id,false,.12f,Array.Empty<CombatEvent>(),27); RenderHandPose(camera,Path.Combine(output,"knife-slash.png"));
                }
                else
                {
                    lifecycle.State=new Shooter.Game.Contracts.ActorLifecycleState(id,1,true,100,default,0,0,slot,1,0,WeaponAction.Cooking);
                    presentation.Sync(snapshot,lifecycle,null,0,id,false,.14f,Array.Empty<CombatEvent>(),20); RenderHandPose(camera,Path.Combine(output,"grenade-pin.png"));
                    presentation.Sync(snapshot,lifecycle,null,0,id,false,.5f,Array.Empty<CombatEvent>(),50);
                    lifecycle.State=new Shooter.Game.Contracts.ActorLifecycleState(id,1,true,100,default,0,0,0,30,90,WeaponAction.Equipping);
                    var spawn=new CombatEvent(new EventId(1,60,id,1),CombatEventKind.ProjectileSpawned,id,default,
                        new ProjectilePayload(new EntityId(400),new Float3(0,1,0),new Float3(0,2,10),new DefinitionId("weapons/grenade")));
                    presentation.Sync(snapshot,lifecycle,null,0,id,false,0,new[]{spawn},60);
                    presentation.Sync(snapshot,lifecycle,null,0,id,false,.06f,Array.Empty<CombatEvent>(),64); RenderHandPose(camera,Path.Combine(output,"grenade-throw.png"));
                }
            }
            // The loadout sidearms (the legacy slot-1 pistol above is not what players carry).
            ulong loadoutEntity=10;
            foreach(var (sidearm,loadoutSlot) in new[]{("ak47",(byte)0),("m4a1",(byte)0),("mk14",(byte)0),("m870",(byte)0),("g17",(byte)1),("golden-eagle",(byte)1)})
            {
                var id=new EntityId(++loadoutEntity);
                lifecycle.State=new Shooter.Game.Contracts.ActorLifecycleState(id,1,true,100,default,0,0,loadoutSlot,7,35,WeaponAction.Ready,new DefinitionId("weapons/"+sidearm));
                var snapshot=new Shooter.Game.Contracts.MatchViewSnapshot(1,10,10,53990,Shooter.Game.Contracts.GameMatchPhase.Playing,
                    Shooter.Game.Contracts.MatchOutcome.None,Shooter.Game.Contracts.FinishReason.None,0,0,
                    new[]{new Shooter.Game.Contracts.ParticipantState(new Shooter.Game.Contracts.ParticipantId(1),"Diagnostic",1,true,id,new Shooter.Game.Contracts.LifeId(20+(uint)sidearm.Length),true,0,0,0)},0);
                for(int settle=0;settle<10;settle++) presentation.Sync(snapshot,lifecycle,null,0,id,false,.1f,Array.Empty<CombatEvent>(),(uint)(400+settle));
                RenderHandPose(camera,Path.Combine(output,sidearm+"-ready.png"));
                // ADR-142: the same view at the widest hip FOV setting; the view model should look the same.
                camera.fieldOfView=100; Shooter.Presentation.Rendering.ViewModelProjection.Apply(camera,100f,0f);
                RenderHandPose(camera,Path.Combine(output,sidearm+"-ready-fov100.png"));
                camera.fieldOfView=80; Shooter.Presentation.Rendering.ViewModelProjection.Apply(camera,80f,0f);
                RenderHandPose(camera,Path.Combine(output,sidearm+"-ready-right.png"),new Vector3(.75f,-.15f,.45f));
                foreach(var r in camera.GetComponentsInChildren<Renderer>().Where(r=>r.enabled&&r.gameObject.activeInHierarchy))
                {
                    var b=r.bounds; var c=camera.transform.InverseTransformPoint(b.center);
                    Debug.Log($"SHOOTER_FP_BOUNDS {sidearm} {r.name} centre=({c.x:F3},{c.y:F3},{c.z:F3}) size={b.size.magnitude:F3}");
                }
                var fpArms=presentation.FirstPersonArms!;
                Vector3 trig=camera.transform.InverseTransformPoint(fpArms.ArmWrist(0)), sup=camera.transform.InverseTransformPoint(fpArms.ArmWrist(1));
                var held=camera.transform.Cast<Transform>().First(t=>t.name.StartsWith("Local FP")&&t.gameObject.activeSelf);
                Debug.Log($"SHOOTER_FP_ARMS {sidearm} wristError=({fpArms.ArmWristError[0]*1000:F0},{fpArms.ArmWristError[1]*1000:F0}) mm trigger=({trig.x:F3},{trig.y:F3},{trig.z:F3}) support=({sup.x:F3},{sup.y:F3},{sup.z:F3}) supportTips={fpArms.SupportFingertipGap(held.forward)*1000:F0}mm supportPalm={fpArms.SupportPalmGap(held.forward)*1000:F0}mm radius={fpArms.SupportGripRadius*1000:F0}mm");
                RenderHandPose(camera,Path.Combine(output,sidearm+"-grip.png"),new Vector3(.42f,-.2f,.32f),new Vector3(.06f,-.2f,.34f));
                RenderHandPose(camera,Path.Combine(output,sidearm+"-under.png"),new Vector3(-.3f,-.45f,.5f),new Vector3(.05f,-.12f,.45f));
                var reload=new CombatEvent(new EventId(1,410,id,1),CombatEventKind.ReloadStarted,id,default,new ActionPayload(loadoutSlot,410,510));
                presentation.Sync(snapshot,lifecycle,null,0,id,false,.016f,new[]{reload},411);
                foreach(int beat in new[]{10,20,30,45,58,75,90})
                {
                    presentation.Sync(snapshot,lifecycle,null,0,id,false,.016f,Array.Empty<CombatEvent>(),(uint)(410+beat));
                    RenderHandPose(camera,Path.Combine(output,$"{sidearm}-reload-{beat:00}.png"));
                }
                presentation.Sync(snapshot,lifecycle,null,0,id,false,.016f,Array.Empty<CombatEvent>(),520);
                // Empty reload: the overhand slide rack after the seat.
                lifecycle.State=new Shooter.Game.Contracts.ActorLifecycleState(id,1,true,100,default,0,0,loadoutSlot,0,35,WeaponAction.Ready,new DefinitionId("weapons/"+sidearm));
                var empty=new CombatEvent(new EventId(1,530,id,2),CombatEventKind.ReloadStarted,id,default,new ActionPayload(loadoutSlot,530,630));
                presentation.Sync(snapshot,lifecycle,null,0,id,false,.016f,new[]{empty},531);
                foreach(int beat in new[]{72,76,80})
                {
                    presentation.Sync(snapshot,lifecycle,null,0,id,false,.016f,Array.Empty<CombatEvent>(),(uint)(530+beat));
                    RenderHandPose(camera,Path.Combine(output,$"{sidearm}-rack-{beat:00}.png"));
                }
                presentation.Sync(snapshot,lifecycle,null,0,id,false,.016f,Array.Empty<CombatEvent>(),640);
            }
            File.WriteAllText(Path.Combine(output,"scope.txt"),"Editor packaged Low visual diagnostic; fixed camera and copied authority/action fixtures, no gameplay acceptance. licensed weapon models / ADR-099 choreography");
            Debug.Log("SHOOTER_HANDLING_CAPTURE files=29");
        }
        finally { sky?.Dispose(); UnityEngine.Object.DestroyImmediate(root); }
    });

    /// <summary>ADR-143 view-pose editor: the hand-pose render into a texture instead of a file.</summary>
    internal static void RenderHandPoseInto(Camera camera,RenderTexture target)=>
        RenderHandPose(camera,null,null,null,target);

    internal static void RenderHandPose(Camera camera,string path,Vector3? sideOffset=null,Vector3? sideFocus=null,RenderTexture into=null)
    {
        // Synchronous Editor render requests can retain skin matrices from the previous pose.
        // Bake the actual current bones, as the soldier diagnostic already does.
        // Only what is drawn: hidden gloves (ADR-129 licensed arms) and a hidden support arm stay hidden.
        var sources=camera.GetComponentsInChildren<SkinnedMeshRenderer>().Where(r=>r.enabled).ToArray();
        var proxies=new List<GameObject>();var meshes=new List<Mesh>();
        try
        {
            foreach(var source in sources)
            {
                // BakeMesh without scale is in the renderer's rotated, unscaled frame: imported bodies carry FBX scale 100.
                var mesh=new Mesh();source.BakeMesh(mesh);meshes.Add(mesh);
                var proxy=new GameObject("Baked diagnostic hand");proxy.transform.SetPositionAndRotation(source.transform.position,source.transform.rotation);proxies.Add(proxy);
                proxy.AddComponent<MeshFilter>().sharedMesh=mesh;
                var renderer=proxy.AddComponent<MeshRenderer>();renderer.sharedMaterials=source.sharedMaterials;renderer.shadowCastingMode=source.shadowCastingMode;
                renderer.SetShaderUserValue(source.GetShaderUserValue()); // ADR-142: keeps the view-model flag
                source.enabled=false;
            }
            if(sideOffset.HasValue)
            {
                // A second camera beside the view, looking at the view model; the view camera is drawn as nothing.
                var side=new GameObject("Side review camera").AddComponent<Camera>();
                try
                {
                    side.CopyFrom(camera);side.nearClipPlane=.01f;side.fieldOfView=45;
                    var focus=camera.transform.TransformPoint(sideFocus??new Vector3(.05f,-.15f,.3f));
                    side.transform.position=camera.transform.TransformPoint(sideOffset.Value);side.transform.LookAt(focus,camera.transform.up);
                    // ADR-142: review cameras beside the view see the view model's true shape, without its projection.
                    Shooter.Presentation.Rendering.ViewModelProjection.Disable();
                    try { Render(side,path); }
                    finally { Shooter.Presentation.Rendering.ViewModelProjection.Apply(camera,camera.fieldOfView,0f); }
                }
                finally{UnityEngine.Object.DestroyImmediate(side.gameObject);}
            }
            else if(into!=null)
            {
                var request=new UniversalRenderPipeline.SingleCameraRequest{destination=into};
                RenderPipeline.SubmitRenderRequest(camera,request);RenderPipeline.SubmitRenderRequest(camera,request);
            }
            else Render(camera,path);
        }
        finally
        {
            foreach(var source in sources)source.enabled=true;
            foreach(var proxy in proxies)UnityEngine.Object.DestroyImmediate(proxy);
            foreach(var mesh in meshes)UnityEngine.Object.DestroyImmediate(mesh);
        }
    }

    internal static void Render(Camera camera, string path)
    {
        var target = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); target.Create();
        var prior = RenderTexture.active; Texture2D pixels = null;
        try
        {
            var request = new UniversalRenderPipeline.SingleCameraRequest { destination = target };
            RenderPipeline.SubmitRenderRequest(camera, request); RenderPipeline.SubmitRenderRequest(camera, request);
            RenderTexture.active = target; pixels = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            pixels.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); pixels.Apply();
            var colors = pixels.GetPixels32(); int pink = 0;
            foreach (var c in colors) if (c.r > 220 && c.b > 220 && c.g < 40) pink++;
            if (pink > colors.Length / 100) throw new InvalidOperationException("Magenta shader error detected in capture.");
            File.WriteAllBytes(path, pixels.EncodeToPNG());
        }
        finally { RenderTexture.active = prior; if (pixels != null) UnityEngine.Object.DestroyImmediate(pixels); target.Release(); UnityEngine.Object.DestroyImmediate(target); }
    }
    private static string CacheRoot() { string path = Path.GetFullPath(ShooterBuild.Argument("-shooterCacheRoot")); RequireArtifacts(path); return path; }
    private static void RequireArtifacts(string path)
    { if (!path.StartsWith(Path.Combine(ShooterBuild.RepositoryRoot, "Artifacts") + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) throw new ArgumentException("Output must stay under repository Artifacts."); }
    private static void Guard(Action body) { try { body(); } catch (Exception error) { Debug.LogError("SHOOTER_FAILURE: " + error); EditorApplication.Exit(1); } }
}
