#nullable enable
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shooter.Build;
using Shooter.Contracts;
using Shooter.Generation;
using Shooter.Generation.Environment;
using Shooter.Generation.Icons;
using Shooter.Presentation.Rig;
using Shooter.Presentation.Session;
using Shooter.Presentation.View;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Shooter.Tests
{
    /// <summary>ADR-152: the licensed RGD-5 (Trip, CC-BY-4.0) draws the grenade wherever the packaged prop did.</summary>
    public sealed class LicensedPropTests
    {
        private const string GrenadePath = "Assets/Shooter/Art/Weapons/trip-rgd5/Resources/WeaponArt/rgd5/rgd-5_grenade.glb";

        [Test]
        public void ImportsTheRgd5AsOneStaticMeshWithAPackedMask()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(GrenadePath);
            Assert.That(prefab, Is.Not.Null, "imported main object");
            Assert.That(Resources.Load<GameObject>(LicensedProps.ForMeshKey("grenade")!.ModelPath), Is.SameAs(prefab));
            Assert.That(prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true), Is.Empty);
            var renderer = prefab.GetComponentsInChildren<MeshRenderer>(true).Single();
            var mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
            Assert.That(mesh.triangles.Length / 3, Is.EqualTo(3764));
            Assert.That(mesh.isReadable, "the prop bake reads the mesh");
            var material = renderer.sharedMaterial;
            Assert.That(material.shader.name, Is.EqualTo("Shooter/MapSurface"));
            Assert.That(material.IsKeywordEnabled("_NORMALMAP"));
            Assert.That(material.IsKeywordEnabled("_METALLICSPECGLOSSMAP"), "painted body and bare fuse differ per texel");
            var albedo = (Texture2D)material.GetTexture("_BaseMap");
            var mask = (Texture2D)material.GetTexture("_MetallicGlossMap");
            Assert.That(albedo.isDataSRGB, Is.True);
            Assert.That(albedo.width, Is.EqualTo(1024), "the 1K download");
            Assert.That(mask.isDataSRGB, Is.False);
            Assert.That(((Texture2D)material.GetTexture("_BumpMap")).isDataSRGB, Is.False);
            foreach (var texture in new[] { albedo, mask })
            {
                Assert.That(texture.format, Is.EqualTo(TextureFormat.BC7));
                Assert.That(texture.mipmapLimitGroup, Is.EqualTo(EnvironmentArtPostprocessor.MipmapLimitGroup));
            }
        }

        [Test]
        public void AFlatMetallicRoughnessMapOnlyScalesTheFactors()
        {
            var flat = new Texture2D(8, 8, TextureFormat.RGBA32, false, true);
            var varied = new Texture2D(8, 8, TextureFormat.RGBA32, false, true);
            var pixels = new Color32[64];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(255, 120, 10, 255);
            flat.SetPixels32(pixels); flat.Apply();
            for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(255, 120, (byte)(i < 32 ? 0 : 255), 255);
            varied.SetPixels32(pixels); varied.Apply();
            try
            {
                Assert.That(GlbArtImporter.PackedMask(flat.EncodeToPNG(), 1f, 1f, "flat"), Is.Null);
                var mask = GlbArtImporter.PackedMask(varied.EncodeToPNG(), 1f, 1f, "varied");
                Assert.That(mask, Is.Not.Null);
                Assert.That(mask!.isDataSRGB, Is.False);
                Object.DestroyImmediate(mask);
            }
            finally { Object.DestroyImmediate(flat); Object.DestroyImmediate(varied); }
        }

        [Test]
        public void TheBakedRgd5SitsInTheGrenadePropFrame()
        {
            var owned = new List<Object>();
            try
            {
                var prop = LicensedPropMesh.Load(LicensedProps.ForMeshKey("grenade")!, owned.Add);
                Assert.That(owned, Does.Contain(prop.Mesh));
                var vertices = prop.Mesh.vertices;
                // Body centred on the origin and 58 mm across (LoadoutPropGeometry's grenade frame, ADR-111).
                var waist = vertices.Where(v => Mathf.Abs(v.y) < .004f && v.x < .028f).ToArray();
                Assert.That(waist.Length, Is.GreaterThan(8));
                float minZ = waist.Min(v => v.z), maxZ = waist.Max(v => v.z);
                Assert.That(maxZ - minZ, Is.EqualTo(.058f).Within(.004f), "body diameter");
                Assert.That((maxZ + minZ) * .5f, Is.EqualTo(0f).Within(.003f), "body centred in z");
                Assert.That(waist.Min(v => v.x), Is.EqualTo(-.029f).Within(.004f), "body centred in x");
                // Fuse up (+Y), much further from the centre than the body's base; spoon down the +X side.
                var bounds = prop.Mesh.bounds;
                Assert.That(bounds.max.y, Is.GreaterThan(.07f).And.LessThan(.11f));
                Assert.That(bounds.min.y, Is.LessThan(-.035f).And.GreaterThan(-.055f));
                Assert.That(bounds.max.x, Is.GreaterThan(-bounds.min.x + .002f), "spoon on +X");
                Assert.That(prop.Materials.Single().shader.name, Is.EqualTo("Shooter/MapSurface"));
                Assert.That(prop.Mesh.normals.All(n => Mathf.Abs(n.magnitude - 1f) < 1e-3f));
            }
            finally { foreach (var o in owned) Object.DestroyImmediate(o); }
        }

        [Test]
        public void TheHudIconTracesTheRgd5InProfile()
        {
            var owned = new List<Object>();
            try
            {
                var prop = LicensedPropMesh.Load(LicensedProps.ForMeshKey("grenade")!, owned.Add);
                // The trace draws +Z right and +Y up: the prop's +X (spoon) side faces right, the fuse stays up.
                var trace = prop.Silhouette;
                var baked = prop.Mesh.vertices;
                Assert.That(trace.Positions.Count, Is.EqualTo(baked.Length));
                for (int i = 0; i < baked.Length; i += 97)
                {
                    Assert.That(trace.Positions[i].Z, Is.EqualTo(baked[i].x));
                    Assert.That(trace.Positions[i].Y, Is.EqualTo(baked[i].y));
                }
                var atlas = IconAtlas.Build(IconLibrary.All, new[] { new WeaponSilhouetteSource("grenade", WeaponSilhouetteSource.SpanFor("grenade"), new[] { trace }) });
                Assert.That(atlas.TryGet(WeaponSilhouetteSource.IconName("grenade"), out var e), Is.True);
                int minX = int.MaxValue, maxX = -1, minY = int.MaxValue, maxY = -1;
                var rowMin = new int[e.Height]; var rowMax = new int[e.Height];
                for (int y = 0; y < e.Height; y++) { rowMin[y] = int.MaxValue; rowMax[y] = -1; }
                for (int y = 0; y < e.Height; y++)
                    for (int x = 0; x < e.Width; x++)
                    {
                        if (atlas.Pixels[(e.Y + y) * atlas.Width + e.X + x] < 128) continue;
                        minX = Mathf.Min(minX, x); maxX = Mathf.Max(maxX, x); minY = Mathf.Min(minY, y); maxY = Mathf.Max(maxY, y);
                        rowMin[y] = Mathf.Min(rowMin[y], x); rowMax[y] = Mathf.Max(rowMax[y], x);
                    }
                string? dump = System.Environment.GetEnvironmentVariable("SHOOTER_ICON_DUMP");
                if (!string.IsNullOrEmpty(dump))
                {
                    System.IO.Directory.CreateDirectory(dump);
                    var tile = new Texture2D(e.Width, e.Height, TextureFormat.RGBA32, false, true);
                    var px = new Color32[e.Width * e.Height];
                    for (int y = 0; y < e.Height; y++)
                        for (int x = 0; x < e.Width; x++)
                        {
                            byte v = atlas.Pixels[(e.Y + y) * atlas.Width + e.X + x];
                            byte ink = v >= 128 ? (byte)255 : (byte)0;
                            px[(e.Height - 1 - y) * e.Width + x] = new Color32(ink, v, v, 255);
                        }
                    tile.SetPixels32(px); tile.Apply();
                    System.IO.File.WriteAllBytes(System.IO.Path.Combine(dump, "weapon.grenade.png"), tile.EncodeToPNG());
                    Object.DestroyImmediate(tile);
                }
                Assert.That(maxY - minY, Is.GreaterThan(maxX - minX), "taller than wide: fuse over the egg body");
                Assert.That(maxY - minY, Is.GreaterThan(e.Height * 3 / 4), "fitted to the cell");
                // The pull ring hangs right of the fuse: the upper rows reach further right than the fuse alone.
                int top = minY + 2, ring = minY + (maxY - minY) / 4;
                Assert.That(rowMax[ring] - rowMax[top], Is.GreaterThan(4), "ring right of the fuse");
                Assert.That(rowMin[ring], Is.GreaterThanOrEqualTo(rowMin[top] - 1), "nothing left of the fuse");
            }
            finally { foreach (var o in owned) Object.DestroyImmediate(o); }
        }

        [Test]
        public void ThePackWeaponsBakeIntoTheirRecipeFrame()
        {
            // ADR-153: a fromView model is its own first-person pack at rest, placed so third-person hands, sockets and
            // the recipe shoulder line still fit: the pistol grip where the recipe's is, the muzzle near the recipe's.
            var owned = new List<Object>();
            try
            {
                var baked = LicensedProps.All.Where(p => p.FromView.HasValue).ToArray();
                Assert.That(baked.Select(p => p.MeshKey), Is.EquivalentTo(new[] { "ak47", "m4a1", "g17", "knife", "rifle", "rifle-carbine", "pistol" }));
                foreach (var definition in baked)
                {
                    var art = LicensedPropMesh.Load(definition, owned.Add);
                    var bounds = art.Mesh.bounds;
                    Assert.That(art.Materials, Is.Not.Empty, definition.MeshKey);
                    if (!definition.IsGun)
                    {
                        Assert.That(bounds.max.z, Is.GreaterThan(.12f), "blade forward");
                        Assert.That(bounds.min.z, Is.LessThan(-.04f), "handle behind the grip");
                        continue;
                    }
                    // ADR-160: the legacy test guns borrow the M4 and G17 packs with those guns' placement; only a
                    // weapon baking its own pack is held against its own recipe frame.
                    if (definition.MeshKey == "rifle" || definition.MeshKey == "rifle-carbine" || definition.MeshKey == "pistol") continue;
                    var source = WeaponMeshCatalog.All.Single(s => s.MeshKey == definition.MeshKey);
                    var sockets = WeaponGeometry.Sockets(source.Recipe!);
                    var procedural = WeaponGeometry.Build(source.Recipe!).Lods[0];
                    var trigger = sockets.Single(s => s.Id == "right-hand-grip").Position;
                    var (want, _, _) = AuthoredHandGrip.MeasurePistolGrip(procedural, trigger);
                    var (have, _, _) = AuthoredHandGrip.MeasurePistolGrip(art.Body, trigger);
                    Assert.That(Distance(want, have), Is.LessThan(.015f), $"{definition.MeshKey} pistol grip ({have.X:F3},{have.Y:F3},{have.Z:F3}) vs ({want.X:F3},{want.Y:F3},{want.Z:F3})");
                    var muzzle = sockets.Single(s => s.Id == "muzzle").Position;
                    Assert.That(Distance(muzzle, art.Muzzle), Is.LessThan(.08f), definition.MeshKey + " muzzle");
                    Assert.That(art.Magazine, Is.Not.Null, definition.MeshKey + " magazine part");
                    Assert.That(art.Magazine!.bounds.center.y, Is.LessThan(bounds.center.y), definition.MeshKey + " magazine below");
                    Assert.That(definition.SightEye!.Value.Y, Is.GreaterThan(art.Muzzle.Y - .01f), definition.MeshKey + " eye over the bore");
                }
            }
            finally { foreach (var o in owned) Object.DestroyImmediate(o); }
        }

        private static float Distance(Float3 a, Float3 b) =>
            Mathf.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y) + (a.Z - b.Z) * (a.Z - b.Z));

        [Test]
        public void HandsAndFlightDrawTheLicensedGrenade()
        {
            var root = new GameObject("Licensed prop test");
            try
            {
                var camera = new GameObject("View").AddComponent<Camera>(); camera.transform.SetParent(root.transform, false);
                var presentation = ProductActorPresentation.Create(root.transform, camera);
                presentation.BindPackagedVisuals(PackagedVisualPayloads.FromBuild(MapPackageBuilder.Build("training-compound", "low",
                    ContentIdentity.Hash(System.Text.Encoding.ASCII.GetBytes("licensed-prop")))));
                Assert.That(presentation.TryGetPropVisual("grenade", out var mesh, out var materials), Is.True);
                Assert.That(mesh!.name, Does.StartWith("Licensed prop grenade"));
                var imported = AssetDatabase.LoadAssetAtPath<GameObject>(GrenadePath).GetComponentInChildren<MeshRenderer>().sharedMaterial;
                Assert.That(materials, Is.EqualTo(new[] { imported }), "the RGD-5's own pinned textures, no packaged palette");
                Assert.That(presentation.WeaponPaletteFor("grenade"), Is.EqualTo(new[] { imported }));
                // ADR-153: the knife and the pack guns draw their own licensed packs in every hand, dropped and as icons.
                foreach (var prop in LicensedProps.All)
                {
                    Assert.That(presentation.TryGetPropVisual(prop.MeshKey, out var held, out var palette), Is.True, prop.MeshKey);
                    Assert.That(held!.name, Does.StartWith("Licensed prop " + prop.MeshKey), prop.MeshKey);
                    Assert.That(palette, Has.Length.EqualTo(held.subMeshCount), prop.MeshKey);
                    var traced = UiIconAtlas.RegisteredWeapons!.Single(w => w.MeshKey == prop.MeshKey);
                    // The icon traces the body with its magazine and cycle parts.
                    Assert.That(traced.Meshes.Sum(m => m.Positions.Count), Is.GreaterThanOrEqualTo(held.vertexCount), prop.MeshKey + " icon");
                }
                // The HUD and kill-feed icon is traced from the RGD-5 too.
                var icon = UiIconAtlas.RegisteredWeapons!.Single(w => w.MeshKey == "grenade");
                Assert.That(icon.Meshes.Single().Positions.Count, Is.EqualTo(mesh.vertexCount));
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
