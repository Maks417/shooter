#nullable enable
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shooter.Build;
using Shooter.Contracts;
using Shooter.Generation;
using Shooter.Generation.Environment;
using Shooter.Presentation.Rig;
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
                // The knife keeps its packaged mesh and palette.
                Assert.That(presentation.TryGetPropVisual("knife", out var knife, out _), Is.True);
                Assert.That(knife!.name, Does.Not.StartWith("Licensed prop"));
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
